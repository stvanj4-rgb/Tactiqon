using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.UIElements;
using Tactiqon.Application.Career;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;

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
        private readonly Dictionary<TactiqonScreen, Button> _navigationButtons = new Dictionary<TactiqonScreen, Button>();
        private GeneratedFootballWorld _world;
        private Button _saveButton;
        private Label _seasonLabel;
        private CareerState _career;
        private WorldCompetitionManager _competitions;
        private CareerSaveStore _saveStore;
        private const string AutosaveSlot = "career_autosave";
        private const float AutosaveDebounceSeconds = 1.5f;
        private Coroutine _autosaveCoroutine;
        private bool _careerDirty;
        private bool _isSaving;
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
            _panelSettings.referenceResolution = new Vector2Int(720, 1280);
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
                UnityEngine.Debug.LogError("[Tactiqon] Missing runtime theme. Expected Assets/Resources/TactiqonRuntimeTheme.tss.");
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

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea) ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (_root == null) return;
            _lastSafeArea = Screen.safeArea;
            Rect safe = _lastSafeArea;
            // Screen.safeArea is expressed in physical pixels, while UI Toolkit
            // styles use panel units. Convert the insets so they remain correct
            // on both 720p and high-density Android displays.
            float horizontalUnitScale = Screen.width > 0 && _root.resolvedStyle.width > 0
                ? _root.resolvedStyle.width / Screen.width : 1f;
            float verticalUnitScale = Screen.height > 0 && _root.resolvedStyle.height > 0
                ? _root.resolvedStyle.height / Screen.height : horizontalUnitScale;
            _root.style.paddingLeft = safe.xMin * horizontalUnitScale;
            _root.style.paddingRight = Mathf.Max(0, Screen.width - safe.xMax) * horizontalUnitScale;
            _root.style.paddingTop = Mathf.Max(0, Screen.height - safe.yMax) * verticalUnitScale;
            _root.style.paddingBottom = safe.yMin * verticalUnitScale;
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
            _root.RegisterCallback<GeometryChangedEvent>(_ => ApplySafeArea());

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.paddingLeft = 14;
            header.style.paddingRight = 12;
            header.style.paddingTop = 10;
            header.style.paddingBottom = 10;
            header.style.backgroundColor = TactiqonUiTheme.Surface;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = TactiqonUiTheme.Border;
            var brandMark = new VisualElement();
            brandMark.style.width = 38;
            brandMark.style.height = 38;
            brandMark.style.flexShrink = 0;
            brandMark.style.alignItems = Align.Center;
            brandMark.style.justifyContent = Justify.Center;
            brandMark.style.backgroundColor = TactiqonUiTheme.Orange;
            brandMark.style.borderTopLeftRadius = 11;
            brandMark.style.borderTopRightRadius = 11;
            brandMark.style.borderBottomLeftRadius = 11;
            brandMark.style.borderBottomRightRadius = 11;
            var brandInitial = new Label("T");
            brandInitial.style.color = Color.white;
            brandInitial.style.fontSize = 23;
            brandInitial.style.unityFontStyleAndWeight = FontStyle.Bold;
            brandInitial.style.unityTextAlign = TextAnchor.MiddleCenter;
            brandMark.Add(brandInitial);
            header.Add(brandMark);
            var brandDetails = new VisualElement();
            brandDetails.style.marginLeft = 9;
            brandDetails.style.flexShrink = 0;
            var brand = new Label("TACTIQON");
            brand.style.fontSize = 17;
            brand.style.unityFontStyleAndWeight = FontStyle.Bold;
            brand.style.color = TactiqonUiTheme.Text;
            brandDetails.Add(brand);
            var brandCaption = new Label("FOOTBALL MANAGER");
            brandCaption.style.fontSize = 8;
            brandCaption.style.letterSpacing = 1.1f;
            brandCaption.style.color = TactiqonUiTheme.Orange;
            brandCaption.style.unityFontStyleAndWeight = FontStyle.Bold;
            brandDetails.Add(brandCaption);
            header.Add(brandDetails);
            _saveButton = new Button(SaveCurrentCareer) { text = "Uložit" };
            _saveButton.style.display = DisplayStyle.None;
            _saveButton.style.minHeight = 48;
            _saveButton.style.minWidth = 78;
            _saveButton.style.marginLeft = 8;
            _saveButton.style.marginRight = 8;
            _saveButton.style.paddingLeft = 10;
            _saveButton.style.paddingRight = 10;
            _saveButton.style.backgroundColor = TactiqonUiTheme.Orange;
            _saveButton.style.color = Color.white;
            _saveButton.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.Add(_saveButton);
            _seasonLabel = new Label("Bez aktivní kariéry");
            _seasonLabel.style.fontSize = 11;
            _seasonLabel.style.marginLeft = 7;
            _seasonLabel.style.flexGrow = 1;
            _seasonLabel.style.flexShrink = 1;
            _seasonLabel.style.minWidth = 0;
            _seasonLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            _seasonLabel.style.whiteSpace = WhiteSpace.Normal;
            _seasonLabel.style.color = TactiqonUiTheme.Muted;
            header.Add(_seasonLabel);
            _root.Add(header);

            var pageScroll = new ScrollView(ScrollViewMode.Vertical);
            pageScroll.style.flexGrow = 1;
            pageScroll.style.minHeight = 0;
            pageScroll.contentContainer.style.paddingBottom = 18;
            pageScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            pageScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _pageHost = pageScroll;
            _root.Add(_pageHost);

            var nav = new VisualElement();
            nav.style.flexDirection = FlexDirection.Row;
            nav.style.justifyContent = Justify.SpaceAround;
            nav.style.alignItems = Align.Stretch;
            nav.style.paddingTop = 8;
            nav.style.flexShrink = 0;
            nav.style.minHeight = 82;
            nav.style.paddingBottom = 8;
            nav.style.paddingLeft = 5;
            nav.style.paddingRight = 5;
            nav.style.backgroundColor = TactiqonUiTheme.Surface;
            nav.style.borderTopWidth = 1;
            nav.style.borderTopColor = TactiqonUiTheme.Border;
            AddNavButton(nav, "⌂\nDOMŮ", TactiqonScreen.Home);
            AddNavButton(nav, "XI\nTÝM", TactiqonScreen.Squad);
            AddNavButton(nav, "⚽\nZÁPASY", TactiqonScreen.Matches);
            AddNavButton(nav, "⇄\nTRH", TactiqonScreen.Transfers);
            AddNavButton(nav, "•••\nVÍCE", TactiqonScreen.Departments);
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
            var hero = new VisualElement();
            hero.style.backgroundColor = TactiqonUiTheme.SurfaceRaised;
            hero.style.borderTopLeftRadius = 20;
            hero.style.borderTopRightRadius = 20;
            hero.style.borderBottomLeftRadius = 20;
            hero.style.borderBottomRightRadius = 20;
            hero.style.paddingLeft = 18;
            hero.style.paddingRight = 18;
            hero.style.paddingTop = 22;
            hero.style.paddingBottom = 20;
            hero.style.marginTop = 12;
            hero.style.marginBottom = 16;
            hero.style.borderLeftWidth = 3;
            hero.style.borderLeftColor = TactiqonUiTheme.Orange;
            var eyebrow = new Label("VYBUDUJ FOTBALOVOU DYNASTII");
            eyebrow.style.fontSize = 11;
            eyebrow.style.color = TactiqonUiTheme.Orange;
            eyebrow.style.unityFontStyleAndWeight = FontStyle.Bold;
            eyebrow.style.letterSpacing = 1.2f;
            hero.Add(eyebrow);
            var title = new Label("TACTIQON");
            title.style.fontSize = 34;
            title.style.color = TactiqonUiTheme.Text;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginTop = 7;
            title.style.marginBottom = 4;
            hero.Add(title);
            var subtitle = new Label("Tvůj klub. Tvoje rozhodnutí. Tvoje éra.");
            subtitle.style.fontSize = 15;
            subtitle.style.color = TactiqonUiTheme.Muted;
            subtitle.style.whiteSpace = WhiteSpace.Normal;
            hero.Add(subtitle);
            var worldFacts = TactiqonUiTheme.Row();
            worldFacts.style.marginTop = 18;
            var countriesFact = TactiqonUiTheme.StatusChip("5 FIKTIVNÍCH ZEMÍ", TactiqonUiTheme.Blue);
            var clubsFact = TactiqonUiTheme.StatusChip("340 KLUBŮ", TactiqonUiTheme.Orange);
            worldFacts.Add(countriesFact);
            worldFacts.Add(clubsFact);
            hero.Add(worldFacts);
            entry.Add(hero);
            var actions = new VisualElement();
            TactiqonUiTheme.StyleCard(actions);
            actions.Add(TactiqonUiTheme.Heading("Pokračovat ve hře", 19));
            actions.Add(TactiqonUiTheme.MutedLabel("Převezmi klub, buduj kádr a rozhoduj o jeho budoucnosti."));
            if (_saveStore != null && _saveStore.ExistsFull(AutosaveSlot))
                actions.Add(TactiqonUiTheme.ActionButton("Pokračovat v uložené kariéře", ContinueCareer, true));
            actions.Add(TactiqonUiTheme.ActionButton("Začít novou kariéru", BeginNewCareer, true));
            entry.Add(actions);
            var footer = TactiqonUiTheme.MutedLabel("OFFLINE KARIÉRA  •  VÍCE SOUTĚŽÍ  •  DLOUHODOBÝ VÝVOJ");
            footer.style.fontSize = 10;
            footer.style.unityTextAlign = TextAnchor.MiddleCenter;
            footer.style.marginTop = 8;
            entry.Add(footer);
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
                UnityEngine.Debug.LogError("[Tactiqon] Cannot start a career: selected club does not exist.");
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
                UnityEngine.Debug.LogError("[Tactiqon] Saved career could not be restored: " + exception);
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
            _careerDirty = true;
            if (_autosaveCoroutine != null) StopCoroutine(_autosaveCoroutine);
            _autosaveCoroutine = StartCoroutine(SaveAfterInactivity());
        }

        private IEnumerator SaveAfterInactivity()
        {
            yield return new WaitForSecondsRealtime(AutosaveDebounceSeconds);
            _autosaveCoroutine = null;
            SaveCurrentCareerIfDirty();
        }

        private void SaveCurrentCareer()
        {
            SaveCareer(force: true);
        }

        private void SaveCurrentCareerIfDirty()
        {
            SaveCareer(force: false);
        }

        private void SaveCareer(bool force)
        {
            if (_saveStore == null || _career == null || _world == null || _competitions == null ||
                _isSaving || (!force && !_careerDirty))
                return;
            if (_autosaveCoroutine != null)
            {
                StopCoroutine(_autosaveCoroutine);
                _autosaveCoroutine = null;
            }

            _isSaving = true;
            var saveTimer = Stopwatch.StartNew();
            try
            {
                string savePath = _saveStore.SaveFull(_career, _world, _competitions, AutosaveSlot, DateTime.UtcNow,
                    (_dataSource as TactiqonCareerUiDataSource)?.LastClubSeasonReport);
                saveTimer.Stop();
                long saveBytes = new FileInfo(savePath).Length;
                _careerDirty = false;
                UnityEngine.Debug.Log("[Tactiqon][Performance] Career save: " + saveTimer.ElapsedMilliseconds +
                    " ms, " + (saveBytes / 1024) + " KB.");
            }
            catch (Exception exception)
            {
                saveTimer.Stop();
                UnityEngine.Debug.LogError("[Tactiqon] Career autosave failed after " + saveTimer.ElapsedMilliseconds +
                    " ms: " + exception);
            }
            finally
            {
                _isSaving = false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveCurrentCareerIfDirty();
        }

        private void OnApplicationQuit()
        {
            SaveCurrentCareerIfDirty();
        }

        private void AddNavButton(VisualElement parent, string title, TactiqonScreen screen)
        {
            var button = new Button(() => ShowScreen(screen)) { text = title };
            button.style.flexGrow = 1;
            button.style.minHeight = 66;
            button.style.flexBasis = 0;
            button.style.flexShrink = 1;
            button.style.marginLeft = 2;
            button.style.marginRight = 2;
            button.style.paddingLeft = 3;
            button.style.paddingRight = 3;
            button.style.fontSize = 11;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.whiteSpace = WhiteSpace.Normal;
            button.style.color = TactiqonUiTheme.Text;
            button.style.backgroundColor = TactiqonUiTheme.Surface;
            button.style.borderBottomWidth = 3;
            button.style.borderBottomColor = TactiqonUiTheme.Border;
            button.style.borderTopLeftRadius = 10;
            button.style.borderTopRightRadius = 10;
            button.style.borderBottomLeftRadius = 10;
            button.style.borderBottomRightRadius = 10;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            _navigationButtons[screen] = button;
            parent.Add(button);
        }

        private void UpdateNavigationState(TactiqonScreen screen)
        {
            TactiqonScreen selected = screen;
            switch (screen)
            {
                case TactiqonScreen.PlayerDetail:
                case TactiqonScreen.Tactics:
                case TactiqonScreen.Academy:
                case TactiqonScreen.Training:
                case TactiqonScreen.Staff:
                    selected = TactiqonScreen.Squad;
                    break;
                case TactiqonScreen.Scouting:
                case TactiqonScreen.Finances:
                case TactiqonScreen.Competitions:
                case TactiqonScreen.Statistics:
                case TactiqonScreen.Club:
                case TactiqonScreen.Press:
                case TactiqonScreen.Settings:
                case TactiqonScreen.Departments:
                    selected = TactiqonScreen.Departments;
                    break;
            }

            foreach (KeyValuePair<TactiqonScreen, Button> item in _navigationButtons)
            {
                bool active = item.Key == selected;
                item.Value.style.backgroundColor = active
                    ? new Color(TactiqonUiTheme.Orange.r * 0.20f,
                        TactiqonUiTheme.Orange.g * 0.20f,
                        TactiqonUiTheme.Orange.b * 0.20f, 1f)
                    : TactiqonUiTheme.Surface;
                item.Value.style.borderBottomWidth = active ? 3 : 1;
                item.Value.style.borderBottomColor = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Border;
                item.Value.style.color = active ? TactiqonUiTheme.Orange : TactiqonUiTheme.Text;
                item.Value.style.opacity = active ? 1f : 0.88f;
            }
        }

        private void ShowScreen(TactiqonScreen screen)
        {
            _currentScreen = screen;
            UpdateNavigationState(screen);
            if (_seasonLabel != null)
                _seasonLabel.text = _dataSource.SeasonLabel;

            bool showAnimatedPitch = screen == TactiqonScreen.Matches &&
                TactiqonUiPreferences.ShowAnimatedMatchPitch;
            _dataSource.SetMatchPitchPresentationVisible(showAnimatedPitch);
            if (showAnimatedPitch)
                _dataSource.SetMatchPitchCameraMode(TactiqonUiPreferences.DefaultMatchPitchCameraMode);

            if (_pageHost == null) return;
            var buildTimer = Stopwatch.StartNew();
            _pageHost.Clear();
            _pageHost.Add(TactiqonUiScreenBuilder.Build(screen, _dataSource, ShowScreen));
            buildTimer.Stop();
            if (buildTimer.ElapsedMilliseconds >= 80)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] Screen " + screen + " built in " +
                    buildTimer.ElapsedMilliseconds + " ms.");
        }

        private void OnDestroy()
        {
            if (_panelSettings != null) Destroy(_panelSettings);
        }
    }
}