using UnityEngine;
using VelocityX.Core;
using VelocityX.Races;
using VelocityX.Save;

namespace VelocityX.UI
{
    /// <summary>Main menu: free roam, garage, event selection, settings and quit.</summary>
    public sealed class MenuController
    {
        private readonly GameObject _root;
        private readonly GameObject _eventsRoot;

        public GameObject Root => _root;

        public MenuController(Transform parent, SettingsPanel settings)
        {
            _root = UIFactory.Panel(parent, "MainMenu", UIColors.PanelSolid,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform p = _root.transform;

            UIFactory.Label(p, "Title", "VELOCITY X", 96, UIColors.Text, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600, 300), new Vector2(600, 430), true);
            UIFactory.Label(p, "Subtitle", "OPEN WORLD RACING  •  ANDROID URP", 26, UIColors.Accent,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-500, 235), new Vector2(500, 290));

            UIFactory.MakeButton(p, "Play", "FREE ROAM", new Vector2(-360, 80), new Vector2(420, 96),
                () => SceneFlow.Instance?.StartFreeRoam(), UIColors.Accent, 38);
            UIFactory.MakeButton(p, "Garage", "GARAGE", new Vector2(100, 80), new Vector2(420, 96),
                () => SceneFlow.Instance?.OpenGarage(), UIColors.Button, 38);
            UIFactory.MakeButton(p, "Events", "EVENTS", new Vector2(-360, -50), new Vector2(420, 80),
                () => _eventsRoot.SetActive(!_eventsRoot.activeSelf), UIColors.Button, 32);
            UIFactory.MakeButton(p, "Settings", "SETTINGS", new Vector2(100, -50), new Vector2(420, 80),
                () => settings.SetVisible(true), UIColors.Button, 32);
            UIFactory.MakeButton(p, "Quit", "QUIT", new Vector2(-130, -210), new Vector2(280, 70),
                () => GameLoop.QuitGame(), new Color(0.35f, 0.08f, 0.08f, 0.9f), 28);

            _eventsRoot = UIFactory.Panel(p, "EventsList", UIColors.Panel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-700, -390), new Vector2(700, 290));
            BuildEventButtons(_eventsRoot.transform);
            _eventsRoot.SetActive(false);
            SetVisible(false);
        }

        private void BuildEventButtons(Transform parent)
        {
            UIFactory.Label(parent, "EventsTitle", "RACE EVENTS", 34, UIColors.Accent,
                TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(-400, 600), new Vector2(400, 660), true);
            var events = ConfigCatalog.Events;
            if (events == null) return;
            for (int i = 0; i < events.Length; i++)
            {
                var cfg = events[i];
                int row = i / 2, col = i % 2;
                Vector2 pos = new Vector2(col == 0 ? -330f : 330f, 460f - row * 150f);
                string caption = cfg.DisplayName.ToUpperInvariant() + "\n" + cfg.Type.ToString().ToUpperInvariant();
                UIFactory.MakeButton(parent, "Event_" + cfg.EventId, caption,
                    pos, new Vector2(600, 120), () =>
                    {
                        SceneFlow.Instance?.StartFreeRoam();
                        CoroutineRunner.Run(StartAfterLoad(cfg));
                    }, UIColors.Button, 26);
            }
        }

        private System.Collections.IEnumerator StartAfterLoad(RaceEventConfig cfg)
        {
            while (SceneFlow.Instance == null || SceneFlow.Instance.IsTransitioning) yield return null;
            yield return null;
            ServiceLocator.Get<RaceManager>()?.StartEvent(cfg);
        }

        public void SetVisible(bool v)
        {
            _root.SetActive(v);
            if (!v) _eventsRoot.SetActive(false);
        }
    }
}
