using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Root runtime driver. Place one instance on the Boot / World_Core bootstrap object.
    /// Owns the fixed timestep accumulator, focus/pause handling and service tick dispatch.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameLoop : MonoBehaviour
    {
        [SerializeField] private bool _autoRegisterServices = true;
        [Header("Diagnostics")]
        [SerializeField] private bool _enableProfiler = true;
        [SerializeField] private float _maxDelta = 0.1f;

        private static GameLoop _instance;
        private float _accumulator;
        private bool _paused;
        private FrameProfiler _profiler;

        public static GameLoop Instance => _instance;
        public static bool IsPaused => _instance != null && _instance._paused;
        public FrameProfiler Profiler => _profiler;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Physics.autoSimulation = false;
            ConfigureRuntimeCollisionMatrix();
            Physics.defaultSolverIterations = 6;
            Physics.defaultSolverVelocityIterations = 2;
            Time.fixedDeltaTime = GameConstants.FixedDelta;

            if (_autoRegisterServices) BootstrapServices();
            ServiceLocator.InitializeAll();
            if (_enableProfiler)
            {
                _profiler = new FrameProfiler();
                ServiceLocator.Register(_profiler);
                ServiceLocator.InitializeAll();
            }
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            VelocityX.UI.UIRoot.EnsureCreated();
        }

        public static void ConfigureRuntimeCollisionMatrix()
        {
            int fx = GameConstants.LayerFx;
            int[] fxIgnore = { GameConstants.LayerDefault, GameConstants.LayerVehicle, GameConstants.LayerTraffic,
                GameConstants.LayerProp, GameConstants.LayerTrigger, fx, GameConstants.LayerGround, GameConstants.LayerRoad };
            for (int i = 0; i < fxIgnore.Length; i++) Physics.IgnoreLayerCollision(fx, fxIgnore[i], true);
            Physics.IgnoreLayerCollision(GameConstants.LayerTraffic, GameConstants.LayerTraffic, true);
            Physics.IgnoreLayerCollision(GameConstants.LayerTrigger, GameConstants.LayerTrigger, true);
            Physics.IgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerRoad, false);
            Physics.IgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerGround, false);
            Physics.IgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerVehicle, false);
            Physics.IgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerTraffic, false);
            Physics.IgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerProp, false);
        }

        /// <summary>Registers all long-lived core services in priority order.</summary>
        private void BootstrapServices()
        {
            var save = new VelocityX.Save.SaveManager();
            var economy = new VelocityX.Save.EconomySystem(save);
            var input = new InputRouter();
            var quality = new QualityManager(save);
            var audio = new VelocityX.Audio.AudioManager(save);
            var clock = new WorldClock();
            var weather = new VelocityX.World.WeatherSystem(clock, quality);
            var graph = new VelocityX.World.RoadGraph(GameConstants.WorldSeed);
            var surface = new VelocityX.World.SurfaceSampler(graph);
            var pools = new VelocityX.Streaming.AssetPoolRegistry(transform);
            var streamer = new VelocityX.World.ChunkStreamer(graph, pools, quality);
            var garage = new VelocityX.Save.GarageManager(save, economy);
            var activities = new VelocityX.Races.ActivityManager(graph, economy, pools);
            var races = new VelocityX.Races.RaceManager(graph, economy, activities, garage);
            var traffic = new VelocityX.AI.TrafficManager(graph, pools, surface, quality);
            var flow = new SceneFlow(quality, save, garage, races, activities, traffic, streamer);

            ServiceLocator.Register(save);
            ServiceLocator.Register(economy);
            ServiceLocator.Register(quality);
            ServiceLocator.Register(input);
            ServiceLocator.Register(audio);
            ServiceLocator.Register(clock);
            ServiceLocator.Register(weather);
            ServiceLocator.Register(graph);
            ServiceLocator.Register(surface);
            ServiceLocator.Register(pools);
            ServiceLocator.Register(streamer);
            ServiceLocator.Register(garage);
            ServiceLocator.Register(activities);
            ServiceLocator.Register(races);
            ServiceLocator.Register(traffic);
            ServiceLocator.Register(flow);
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            // Re-apply quality & physics settings on additive scene load (Unity can reset some globals).
            Time.fixedDeltaTime = GameConstants.FixedDelta;
        }

        private void Update()
        {
            float rawDt = Mathf.Min(Time.unscaledDeltaTime, _maxDelta);
            _profiler?.BeginFrame(rawDt);

            var input = ServiceLocator.Get<InputRouter>();
            if (input != null && input.ConsumePausePressed())
            {
                SetPaused(!_paused);
            }

            if (!_paused)
            {
                float dt = Mathf.Min(Time.deltaTime, _maxDelta);
                float scaled = dt * Time.timeScale;
                _accumulator += scaled;
                int steps = 0;
                while (_accumulator >= GameConstants.FixedDelta && steps < GameConstants.MaxFixedSteps)
                {
                    Physics.Simulate(GameConstants.FixedDelta);
                    ServiceLocator.FixedTick(GameConstants.FixedDelta);
                    _accumulator -= GameConstants.FixedDelta;
                    steps++;
                }
                if (steps == GameConstants.MaxFixedSteps) _accumulator = 0f;
                ServiceLocator.Tick(scaled);
            }
            ServiceLocator.LateTick(rawDt);
            _profiler?.EndFrame();
        }

        public static void SetPaused(bool paused)
        {
            if (_instance == null) return;
            _instance._paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            EventBus.Publish(new ToastEvent { Title = paused ? "PAUSED" : "RESUMED", Detail = string.Empty, Duration = 0.8f });
        }

        public static void QuitGame()
        {
            var save = ServiceLocator.Get<VelocityX.Save.SaveManager>();
            save?.SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) ServiceLocator.Get<VelocityX.Save.SaveManager>()?.SaveNow();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ServiceLocator.Get<VelocityX.Save.SaveManager>()?.SaveNow();
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this)
            {
                ServiceLocator.ShutdownAll();
                _instance = null;
            }
        }
    }
}
