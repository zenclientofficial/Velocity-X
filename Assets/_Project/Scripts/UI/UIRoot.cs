using UnityEngine;
using VelocityX.Core;
using VelocityX.Races;
using VelocityX.Save;
using VelocityX.World;

namespace VelocityX.UI
{
    /// <summary>
    /// Single DontDestroyOnLoad UI host created by GameLoop. Instantiates all screens once,
    /// then toggles visibility according to SceneFlow.Screen and pause state.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public sealed class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }
        public HUDController HUD { get; private set; }
        public TouchControls Touch { get; private set; }
        public SettingsPanel Settings { get; private set; }
        public MenuController Menu { get; private set; }
        public GarageUI Garage { get; private set; }
        public PauseMenu Pause { get; private set; }
        public PhotoModeUI Photo { get; private set; }
        public LoadingScreen Loading { get; private set; }

        private bool _pausePanelVisible;
        private float _screenCheck;

        public static UIRoot EnsureCreated()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("VelocityX_UIRoot");
            DontDestroyOnLoad(go);
            return go.AddComponent<UIRoot>();
        }

        private void Awake()
        {
            Instance = this;
            var canvas = UIFactory.CreateCanvas("VelocityX_Canvas");
            var save = ServiceLocator.Get<SaveManager>();
            var economy = ServiceLocator.Get<EconomySystem>();
            var garageMgr = ServiceLocator.Get<GarageManager>();
            var graph = ServiceLocator.Get<RoadGraph>();
            var input = ServiceLocator.Get<InputRouter>();

            Settings = new SettingsPanel(canvas.transform, save);
            Menu = new MenuController(canvas.transform, Settings);
            Garage = new GarageUI(canvas.transform, save, economy, garageMgr);
            Pause = new PauseMenu(canvas.transform, Settings);
            Photo = new PhotoModeUI(canvas.transform);
            Loading = new LoadingScreen(canvas.transform);
            HUD = new HUDController(canvas, graph, save);
            HUD.SetTelemetry(save != null && save.Settings.ShowTelemetry);
            Touch = new TouchControls(input, canvas,
                (input != null && !input.TiltEnabled) && Application.isMobilePlatform);

            EventBus.Subscribe<QualityChangedEvent>(OnQualityChanged);
            ApplyScreen();
        }

        private void OnQualityChanged(QualityChangedEvent e) { }

        private void Update()
        {
            _screenCheck += Time.unscaledDeltaTime;
            if (_screenCheck > 0.15f)
            {
                _screenCheck = 0f;
                ApplyScreen();
            }

            var input = ServiceLocator.Get<InputRouter>();
            if (input != null && input.State.QuickSwitch)
                ServiceLocator.Get<GarageManager>()?.QuickSwitchCar();

            if (input != null && input.State.Photo && SceneFlow.Instance != null)
            {
                SceneFlow.Instance.SetScreen(SceneFlow.Instance.Screen == GameScreen.Photo ? GameScreen.World : GameScreen.Photo);
            }

            bool paused = GameLoop.IsPaused;
            if (SceneFlow.Instance != null && SceneFlow.Instance.Screen == GameScreen.World && paused != _pausePanelVisible)
            {
                _pausePanelVisible = paused;
                Pause.SetVisible(paused);
                Touch.SetVisible(!paused && Application.isMobilePlatform);
                if (!paused) Settings.SetVisible(false);
            }

            HUD.OnTick(Time.unscaledDeltaTime, ServiceLocator.Get<RoadGraph>(), ServiceLocator.Get<SaveManager>());
        }

        private void ApplyScreen()
        {
            var flow = SceneFlow.Instance;
            if (flow == null) return;
            GameScreen screen = flow.Screen;
            string scene = flow.CurrentScene;
            bool worldScene = scene == GameConstants.SceneWorldCore;

            Menu.SetVisible(screen == GameScreen.MainMenu || (!worldScene && scene == GameConstants.SceneMainMenu));
            Garage.SetVisible(screen == GameScreen.Garage || (!worldScene && scene == GameConstants.SceneGarage));
            bool inWorld = worldScene && (screen == GameScreen.World || screen == GameScreen.Photo || screen == GameScreen.Pause);
            HUD.SetVisible(inWorld && screen != GameScreen.Photo);
            Touch.SetVisible(inWorld && screen == GameScreen.World && Application.isMobilePlatform && !GameLoop.IsPaused);
            Photo.SetVisible(inWorld && screen == GameScreen.Photo);
            Pause.SetVisible(inWorld && GameLoop.IsPaused);
            Loading.SetVisible(flow.IsTransitioning);
            if (flow.IsTransitioning) Loading.SetProgress(0.5f);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<QualityChangedEvent>(OnQualityChanged);
            if (Instance == this) Instance = null;
        }
    }
}
