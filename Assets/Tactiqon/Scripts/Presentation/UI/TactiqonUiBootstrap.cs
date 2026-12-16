using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.UIElements;
using Tactiqon.Application.Career;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Creates a touch-first runtime UI shell when a game scene starts.</summary>
    [DisallowMultipleComponent]
    public sealed class TactiqonUiBootstrap : MonoBehaviour
    {
        private UIDocument _document;
        private PanelSettings _panelSettings;
        private ITactiqonUiDataSource _dataSource;
        private TactiqonScreen _currentScreen = TactiqonScreen.Home;
        private Rect _lastSafeArea;
        private VisualElement _pageHost;
        private VisualElement _root;
        private VisualElement _navigation;
        private GeneratedFootballWorld _world;
        private MatchPitchPresentationDriver _matchPitchDriver;
        private RenderTexture _matchPitchTexture;
        private Button _saveButton;
        private Label _seasonLabel;
        private CareerState _career;
        private WorldCompetitionManager _competitions;
        private CareerSaveStore _saveStore;
        private const string AutosaveSlot = "career_autosave";
        private const float AutosaveDebounceSeconds = 1.5f;
        private Coroutine _autosaveCoroutine;
        private Task<GeneratedFootballWorld> _worldGenerationTask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateRuntimeUi()
        {
            if (FindAnyObjectByType<TactiqonUiBootstrap>() != null) return;
            var host = new GameObject("Tactiqon Runtime UI");
            host.AddComponent<TactiqonUiBootstrap>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _saveStore = new CareerSaveStore(Path.Combine(UnityEngine.Application.persistentDataPath, "TactiqonSaves"));
            _dataSource = new TactiqonPreviewDataSource();
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.name = "Tactiqon Runtime Panel Settings";
            _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _panelSettings.referenceResolution = new Vector2Int(1080, 1920);
            _panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _panelSettings.match = 0.5f;

            // Keep the theme in the root Assets/Resources folder so Unity includes it
            // in both editor play mode and player builds.
            // PanelSettings requires a ThemeStyleSheet (.tss), not a regular USS StyleSheet.
            ThemeStyleSheet runtimeTheme = Resources.Load<ThemeStyleSheet>("TactiqonRuntimeTheme");
            if (runtimeTheme == null)
            {
                foreach (ThemeStyleSheet candidate in Resources.LoadAll<ThemeStyleSheet>(string.Empty))
                {
                    if (candidate != null && candidate.name == "TactiqonRuntimeTheme")
                    {
                        runtimeTheme = candidate;
                        break;
                    }
                }
            }

            if (runtimeTheme == null)
            {
                Debug.LogError("[Tactiqon] Missing runtime theme. Expected Assets/Resources/TactiqonRuntimeTheme.tss.");
                Destroy(_panelSettings);
                enabled = false;
                return;
            }

            _panelSettings.themeStyleSheet = runtimeTheme;
            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = _panelSettings;
            _document.sortingOrder = 100;
            BuildShell();
            ApplySafeArea();
            ShowEntryScreen();
        }

        private void CreateMatchPitchPresentation()
        {
            var pitchRoot = new GameObject("Tactiqon Animated Match Pitch");
            pitchRoot.transform.SetParent(transform, false);
            var pitchView = pitchRoot.AddComponent<MatchPitch2DView>();

            var cameraObject = new GameObject("Tactiqon Match Pitch Camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera pitchCamera = cameraObject.AddComponent<Camera>();
            pitchCamera.clearFlags = CameraClearFlags.SolidColor;
            pitchCamera.backgroundColor = new Color(0.035f, 0.11f, 0.075f, 1f);
            pitchCamera.orthographic = true;
            pitchCamera.nearClipPlane = 0.1f;
            pitchCamera.farClipPlane = 100f;

            _matchPitchTexture = new RenderTexture(1280, 720, 16, RenderTextureFormat.ARGB32);
            _matchPitchTexture.name = "Tactiqon Live Match Pitch";
            _matchPitchTexture.Create();
            pitchCamera.targetTexture = _matchPitchTexture;
            pitchCamera.enabled = false;

            MatchPitchCameraRig cameraRig = cameraObject.AddComponent<MatchPitchCameraRig>();
            _matchPitchDriver = gameObject.AddComponent<MatchPitchPresentationDriver>();
            _matchPitchDriver.Configure(pitchView, cameraRig);
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea) ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (_root == null) return;
            _lastSafeArea = Screen.safeArea;
            Rect safe = _lastSafeArea;
            _root.style.paddingLeft = safe.xMin;
            _root.style.paddingRight = Mathf.Max(0, Screen.width - safe.xMax);
            _root.style.paddingTop = Mathf.Max(0, Screen.height - safe.yMax);
            _root.style.paddingBottom = safe.yMin;
        }

        public void SetDataSource(ITactiqonUiDataSource dataSource)
        {
            _dataSource = dataSource ?? new TactiqonPreviewDataSource();
            ShowScreen(_currentScreen);
        }

        private void BuildShell()
        {
            _root = _document.rootVisualElement;
            _root.style.flexGrow = 1;
            _root.style.backgroundColor = TactiqonUiTheme.Background;
            _root.style.color = TactiqonUiTheme.Text;
            _root.style.flexDirection = FlexDirection.Column;

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.paddingLeft = 18;
            header.style.paddingRight = 18;
            header.style.paddingTop = 14;
            header.style.paddingBottom = 12;
            header.style.backgroundColor = TactiqonUiTheme.Surface;
            var brand = new Label("TACTIQON");
            brand.style.fontSize = 21;
            brand.style.unityFontStyleAndWeight = FontStyle.Bold;
            brand.style.color = TactiqonUiTheme.Orange;
            header.Add(brand);
            _saveButton = new Button(SaveCurrentCareer) { text = "Uložit" };
            _saveButton.style.display = DisplayStyle.None;
            _saveButton.style.minHeight = 34;
            _saveButton.style.marginLeft = 8;
            _saveButton.style.marginRight = 8;
            _saveButton.style.backgroundColor = TactiqonUiTheme.Orange;
            _saveButton.style.color = Color.white;
            header.Add(_saveButton);
            _seasonLabel = new Label("Bez aktivní kariéry");
            _seasonLabel.style.fontSize = 11;
            _seasonLabel.style.flexShrink = 1;
            _seasonLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            _seasonLabel.style.color = TactiqonUiTheme.Muted;
            header.Add(_seasonLabel);
            _root.Add(header);

            var pageScroll = new ScrollView(ScrollViewMode.Vertical);
            pageScroll.style.flexGrow = 1;
            pageScroll.style.minHeight = 0;
            pageScroll.contentContainer.style.paddingBottom = 18;
            pageScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _pageHost = pageScroll;
            _root.Add(_pageHost);

            var nav = new VisualElement();
            nav.style.flexDirection = FlexDirection.Row;
            nav.style.justifyContent = Justify.SpaceAround;
            nav.style.alignItems = Align.Stretch;
            nav.style.paddingTop = 8;
            nav.style.flexShrink = 0;
            nav.style.paddingBottom = 8;
            nav.style.paddingLeft = 4;
            nav.style.paddingRight = 4;
            nav.style.backgroundColor = TactiqonUiTheme.Surface;
            AddNavButton(nav, "Domů", TactiqonScreen.Home);
            AddNavButton(nav, "Tým", TactiqonScreen.Squad);
            AddNavButton(nav, "Zápasy", TactiqonScreen.Matches);
            AddNavButton(nav, "Trh", TactiqonScreen.Transfers);
            AddNavButton(nav, "Více", TactiqonScreen.Departments);
            _navigation = nav;
            _navigation.style.display = DisplayStyle.None;
            _root.Add(_navigation);
        }

        private void ShowEntryScreen()
        {
            if (_pageHost == null) return;
            _navigation.style.display = DisplayStyle.None;
            _saveButton.style.display = DisplayStyle.None;
            _pageHost.Clear();

            var entry = new VisualElement();
            TactiqonUiTheme.StyleScreen(entry);
            entry.Add(TactiqonUiTheme.Heading("TACTIQON", 30));
            entry.Add(TactiqonUiTheme.MutedLabel("Fotbalový svět čeká na tvoje rozhodnutí."));
            if (_saveStore != null && _saveStore.ExistsFull(AutosaveSlot))
                entry.Add(TactiqonUiTheme.ActionButton("Pokračovat v uložené kariéře", ContinueCareer, true));
            entry.Add(TactiqonUiTheme.ActionButton("Začít novou kariéru", BeginNewCareer));
            _pageHost.Add(entry);
        }

        private void BeginNewCareer()
        {
            if (_world != null)
            {
                ShowCareerSetup();
                return;
            }

            _pageHost.Clear();
            var loading = new VisualElement();
            TactiqonUiTheme.StyleScreen(loading);
            loading.Add(TactiqonUiTheme.Heading("Připravuji fotbalový svět…", 23));
            loading.Add(TactiqonUiTheme.MutedLabel("Vytvářím pět zemí, ligy, kluby a hráče. Může to chvíli trvat."));
            _pageHost.Add(loading);
            StartCoroutine(GenerateWorldAndShowCareerSetup());
        }

        private IEnumerator GenerateWorldAndShowCareerSetup()
        {
            yield return null;
            var generationTimer = Stopwatch.StartNew();
            _worldGenerationTask = Task.Run(() => FootballWorldGenerator.Generate(20261212));
            while (!_worldGenerationTask.IsCompleted)
                yield return null;

            generationTimer.Stop();
            if (_worldGenerationTask.IsFaulted)
            {
                UnityEngine.Debug.LogError("[Tactiqon] World generation failed: " + _worldGenerationTask.Exception);
                _worldGenerationTask = null;
                ShowEntryScreen();
                yield break;
            }

            if (_worldGenerationTask.IsCanceled)
            {
                UnityEngine.Debug.LogError("[Tactiqon] World generation was cancelled.");
                _worldGenerationTask = null;
                ShowEntryScreen();
                yield break;
            }

            _world = _worldGenerationTask.Result;
            _worldGenerationTask = null;
            UnityEngine.Debug.Log("[Tactiqon][Performance] World generation (background): " +
                generationTimer.ElapsedMilliseconds + " ms; " + _world.ClubCount + " clubs, " +
                _world.ActivePlayerCount + " active players.");
            ShowCareerSetup();
        }

        private void ShowCareerSetup()
        {
            if (_pageHost == null || _world == null) return;
            _navigation.style.display = DisplayStyle.None;
            _pageHost.Clear();
            Action continueCareer = _saveStore != null && _saveStore.ExistsFull(AutosaveSlot)
                ? (Action)ContinueCareer : null;
            _pageHost.Add(TactiqonCareerSetupScreen.Build(_world, StartCareer, continueCareer));
        }

        private void StartCareer(string activeClubId)
        {
            if (_world == null || !_world.TryGetClub(activeClubId, out _))
            {
                Debug.LogError("[Tactiqon] Cannot start a career: selected club does not exist.");
                return;
            }

            var careerStartTimer = Stopwatch.StartNew();
            _competitions = new WorldCompetitionManager(_world, 1);
            _career = new CareerState("tactiqon_" + Guid.NewGuid().ToString("N"), activeClubId,
                new DateTime(2026, 7, 1));
            var careerDataSource = new TactiqonCareerUiDataSource(_world, activeClubId, _competitions, _career);
            AttachCareerDataSource(careerDataSource);
            _navigation.style.display = DisplayStyle.Flex;
            _saveButton.style.display = DisplayStyle.Flex;
            SaveCurrentCareer();
            careerStartTimer.Stop();
            UnityEngine.Debug.Log("[Tactiqon][Performance] Career initialization (including first save): " +
                careerStartTimer.ElapsedMilliseconds + " ms.");
            ShowScreen(TactiqonScreen.Home);
        }

        private void ContinueCareer()
        {
            var loadTimer = Stopwatch.StartNew();
            try
            {
                CareerSaveEnvelope envelope = _saveStore.LoadFull(AutosaveSlot);
                _world = envelope.RestoreWorld();
                _career = envelope.RestoreCareerState();
                _competitions = envelope.RestoreCompetitions(_world);
                envelope.RestoreTransferMarket(_world);
                var careerDataSource = new TactiqonCareerUiDataSource(
                    _world, _career.ActiveClubId, _competitions, _career,
                    envelope.RestoreLastClubSeasonReport());
                AttachCareerDataSource(careerDataSource);
                _navigation.style.display = DisplayStyle.Flex;
                _saveButton.style.display = DisplayStyle.Flex;
                loadTimer.Stop();
                UnityEngine.Debug.Log("[Tactiqon][Performance] Career load and restore: " + loadTimer.ElapsedMilliseconds + " ms.");
                ShowScreen(TactiqonScreen.Home);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Tactiqon] Saved career could not be restored: " + exception);
                ShowEntryScreen();
            }
        }

        private void AttachCareerDataSource(TactiqonCareerUiDataSource careerDataSource)
        {
            if (careerDataSource == null) throw new ArgumentNullException(nameof(careerDataSource));
            careerDataSource.CareerAdvanced += () =>
            {
                _competitions = careerDataSource.Competitions;
                if (_seasonLabel != null)
                    _seasonLabel.text = careerDataSource.SeasonLabel;
                ScheduleAutosave();
            };
            _dataSource = careerDataSource;
        }

        private void ScheduleAutosave()
        {
            if (_autosaveCoroutine != null) StopCoroutine(_autosaveCoroutine);
            _autosaveCoroutine = StartCoroutine(SaveAfterInactivity());
        }

        private IEnumerator SaveAfterInactivity()
        {
            yield return new WaitForSecondsRealtime(AutosaveDebounceSeconds);
            _autosaveCoroutine = null;
            SaveCurrentCareer();
        }

        private void SaveCurrentCareer()
        {
            if (_saveStore == null || _career == null || _world == null || _competitions == null)
                return;
            if (_autosaveCoroutine != null)
            {
                StopCoroutine(_autosaveCoroutine);
                _autosaveCoroutine = null;
            }
            var saveTimer = Stopwatch.StartNew();
            try
            {
                string savePath = _saveStore.SaveFull(_career, _world, _competitions, AutosaveSlot, DateTime.UtcNow,
                    (_dataSource as TactiqonCareerUiDataSource)?.LastClubSeasonReport);
                saveTimer.Stop();
                long saveBytes = new FileInfo(savePath).Length;
                UnityEngine.Debug.Log("[Tactiqon][Performance] Career save: " + saveTimer.ElapsedMilliseconds +
                    " ms, " + (saveBytes / 1024) + " KB.");
            }
            catch (Exception exception)
            {
                saveTimer.Stop();
                UnityEngine.Debug.LogError("[Tactiqon] Career autosave failed after " + saveTimer.ElapsedMilliseconds +
                    " ms: " + exception);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveCurrentCareer();
        }

        private void OnApplicationQuit()
        {
            SaveCurrentCareer();
        }

        private void AddNavButton(VisualElement parent, string title, TactiqonScreen screen)
        {
            var button = new Button(() => ShowScreen(screen)) { text = title };
            button.style.flexGrow = 1;
            button.style.minHeight = 58;
            button.style.flexBasis = 0;
            button.style.flexShrink = 1;
            button.style.marginLeft = 2;
            button.style.marginRight = 2;
            button.style.paddingLeft = 3;
            button.style.paddingRight = 3;
            button.style.fontSize = 12;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.color = TactiqonUiTheme.Text;
            button.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            button.style.borderTopLeftRadius = 10;
            button.style.borderTopRightRadius = 10;
            button.style.borderBottomLeftRadius = 10;
            button.style.borderBottomRightRadius = 10;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            parent.Add(button);
        }

        private void ShowScreen(TactiqonScreen screen)
        {
            _currentScreen = screen;
            if (_seasonLabel != null)
                _seasonLabel.text = _dataSource.SeasonLabel;

            bool showMatchPresentation = screen == TactiqonScreen.Matches && _dataSource.HasMatchPlayback;
            if (showMatchPresentation) EnsureMatchPitchPresentation();
            _dataSource.SetMatchPitchPresentationVisible(showMatchPresentation);

            if (_pageHost == null) return;
            var buildTimer = Stopwatch.StartNew();
            _pageHost.Clear();
            _pageHost.Add(TactiqonUiScreenBuilder.Build(screen, _dataSource, ShowScreen));
            buildTimer.Stop();
            if (buildTimer.ElapsedMilliseconds >= 80)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Screen " + screen + " built in " +
                    buildTimer.ElapsedMilliseconds + " ms.");
        }

        private void EnsureMatchPitchPresentation()
        {
            if (_matchPitchDriver != null) return;
            CreateMatchPitchPresentation();
            _dataSource.AttachMatchPitchPresentation(_matchPitchDriver, _matchPitchTexture);
        }

        private void OnDestroy()
        {
            if (_panelSettings != null) Destroy(_panelSettings);
            if (_matchPitchTexture != null)
            {
                _matchPitchTexture.Release();
                Destroy(_matchPitchTexture);
            }
        }
    }
}