using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VelocityX.Core
{
    public enum GameScreen : byte { Boot = 0, MainMenu = 1, World = 2, Garage = 3, Pause = 4, Photo = 5 }

    /// <summary>
    /// Coordinates asynchronous scene transitions, additive chunk scenes, loading progress
    /// and which sub-systems are active per screen.
    /// </summary>
    public sealed class SceneFlow : IService
    {
        private readonly QualityManager _quality;
        private readonly VelocityX.Save.SaveManager _save;
        private readonly VelocityX.Save.GarageManager _garage;
        private readonly VelocityX.Races.RaceManager _races;
        private readonly VelocityX.Races.ActivityManager _activities;
        private readonly VelocityX.AI.TrafficManager _traffic;
        private readonly VelocityX.World.ChunkStreamer _streamer;

        private GameScreen _screen = GameScreen.Boot;
        private bool _transitioning;
        private string _currentScene = GameConstants.SceneBoot;

        public int Priority => 100;
        public GameScreen Screen => _screen;
        public bool IsTransitioning => _transitioning;
        public string CurrentScene => _currentScene;
        public static SceneFlow Instance => ServiceLocator.Get<SceneFlow>();

        public SceneFlow(QualityManager quality, VelocityX.Save.SaveManager save,
            VelocityX.Save.GarageManager garage, VelocityX.Races.RaceManager races,
            VelocityX.Races.ActivityManager activities, VelocityX.AI.TrafficManager traffic,
            VelocityX.World.ChunkStreamer streamer)
        {
            _quality = quality;
            _save = save;
            _garage = garage;
            _races = races;
            _activities = activities;
            _traffic = traffic;
            _streamer = streamer;
        }

        public void Initialize()
        {
            _currentScene = SceneManager.GetActiveScene().name;
            if (_currentScene == GameConstants.SceneBoot) GoToMainMenu();
        }

        public void Shutdown() { }

        public void GoToMainMenu() => LoadScreen(GameScreen.MainMenu, GameConstants.SceneMainMenu);
        public void StartFreeRoam() => LoadScreen(GameScreen.World, GameConstants.SceneWorldCore);
        public void OpenGarage() => LoadScreen(GameScreen.Garage, GameConstants.SceneGarage);

        public void SetScreen(GameScreen screen)
        {
            _screen = screen;
            bool worldActive = screen == GameScreen.World || screen == GameScreen.Photo;
            _races.SetWorldActive(worldActive);
            _activities.SetWorldActive(worldActive);
            _traffic.SetWorldActive(worldActive);
            _streamer.SetWorldActive(worldActive);
            _garage.SetWorldActive(screen == GameScreen.Garage);
            EventBus.Publish(new ToastEvent { Title = screen.ToString(), Detail = string.Empty, Duration = 0.01f });
        }

        public void LoadScreen(GameScreen screen, string sceneName)
        {
            if (_transitioning) return;
            _transitioning = true;
            GameLoop.SetPaused(false);
            CoroutineRunner.Run(LoadRoutine(screen, sceneName));
        }

        private IEnumerator LoadRoutine(GameScreen screen, string sceneName)
        {
            SetScreen(GameScreen.Boot);
            _save.SaveNow();
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            _currentScene = sceneName;
            _quality.ApplyTier(_quality.CurrentTier);
            SetScreen(screen);
            _transitioning = false;
        }

        public void LoadAdditive(string sceneName, Action onComplete = null)
        {
            if (SceneManager.GetSceneByName(sceneName).isLoaded)
            {
                onComplete?.Invoke();
                return;
            }
            CoroutineRunner.Run(LoadAdditiveRoutine(sceneName, onComplete));
        }

        private IEnumerator LoadAdditiveRoutine(string sceneName, Action onComplete)
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (!op.isDone) yield return null;
            onComplete?.Invoke();
        }

        public void UnloadAdditive(string sceneName)
        {
            var scene = SceneManager.GetSceneByName(sceneName);
            if (scene.isLoaded) CoroutineRunner.Run(UnloadRoutine(sceneName));
        }

        private IEnumerator UnloadRoutine(string sceneName)
        {
            AsyncOperation op = SceneManager.UnloadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
        }
    }

    /// <summary>Tiny host coroutine runner living on GameLoop's DontDestroyOnLoad object.</summary>
    public sealed class CoroutineRunner : MonoBehaviour
    {
        private static CoroutineRunner _instance;
        public static CoroutineRunner Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("VelocityX_CoroutineRunner");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _instance = go.AddComponent<CoroutineRunner>();
                }
                return _instance;
            }
        }

        public static Coroutine Run(IEnumerator routine) => Instance.StartCoroutine(routine);
    }
}
