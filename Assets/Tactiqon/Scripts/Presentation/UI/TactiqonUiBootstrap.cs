using System;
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
            _world = FootballWorldGenerator.Generate(20261212);
            _dataSource = new TactiqonPreviewDataSource();
            CreateMatchPitchPresentation();
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.name = "Tactiqon Runtime Panel Settings";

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
            ShowCareerSetup();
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
            var season = new Label("FOOTBALL MANAGER  •  26/27");
            season.style.fontSize = 10;
            season.style.color = TactiqonUiTheme.Muted;
            header.Add(season);
            _root.Add(header);

            var pageScroll = new ScrollView(ScrollViewMode.Vertical);
            pageScroll.style.flexGrow = 1;
            pageScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _pageHost = pageScroll;
            _root.Add(_pageHost);

            var nav = new VisualElement();
            nav.style.flexDirection = FlexDirection.Row;
            nav.style.justifyContent = Justify.SpaceAround;
            nav.style.alignItems = Align.Stretch;
            nav.style.paddingTop = 7;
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

        private void ShowCareerSetup()
        {
            if (_pageHost == null || _world == null) return;
            _navigation.style.display = DisplayStyle.None;
            _pageHost.Clear();
            _pageHost.Add(TactiqonCareerSetupScreen.Build(_world, StartCareer));
        }

        private void StartCareer(string activeClubId)
        {
            if (_world == null || !_world.TryGetClub(activeClubId, out _))
            {
                Debug.LogError("[Tactiqon] Cannot start a career: selected club does not exist.");
                return;
            }

            var competitions = new WorldCompetitionManager(_world, 1);
            var career = new CareerState("tactiqon_" + Guid.NewGuid().ToString("N"), activeClubId,
                new DateTime(2026, 7, 1));
            _dataSource = new TactiqonCareerUiDataSource(_world, activeClubId, competitions, career);
            _dataSource.AttachMatchPitchPresentation(_matchPitchDriver, _matchPitchTexture);
            _navigation.style.display = DisplayStyle.Flex;
            ShowScreen(TactiqonScreen.Home);
        }

        private void AddNavButton(VisualElement parent, string title, TactiqonScreen screen)
        {
            var button = new Button(() => ShowScreen(screen)) { text = title };
            button.style.flexGrow = 1;
            button.style.minHeight = 52;
            button.style.marginLeft = 2;
            button.style.marginRight = 2;
            button.style.paddingLeft = 3;
            button.style.paddingRight = 3;
            button.style.fontSize = 11;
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
            _dataSource.SetMatchPitchPresentationVisible(screen == TactiqonScreen.Matches &&
                _dataSource.HasMatchPlayback);
            if (_pageHost == null) return;
            _pageHost.Clear();
            _pageHost.Add(TactiqonUiScreenBuilder.Build(screen, _dataSource, ShowScreen));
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