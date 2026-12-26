using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;

namespace VelocityX.UI
{
    /// <summary>In-world pause overlay with resume, repair/reset, settings, photo mode and menu exit.</summary>
    public sealed class PauseMenu
    {
        private readonly GameObject _root;
        public GameObject Root => _root;

        public PauseMenu(Transform parent, SettingsPanel settings)
        {
            _root = UIFactory.Panel(parent, "PauseMenu", UIColors.PanelSolid,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform p = _root.transform;
            UIFactory.Label(p, "Title", "PAUSED", 72, UIColors.Accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-350, 300), new Vector2(350, 400), true);
            UIFactory.MakeButton(p, "Resume", "RESUME", new Vector2(0, 130), new Vector2(420, 86),
                () => GameLoop.SetPaused(false), UIColors.Accent, 34);
            UIFactory.MakeButton(p, "Repair", "REPAIR & RESET CAR", new Vector2(0, 10), new Vector2(420, 76),
                () => { ServiceLocator.Get<GarageManager>()?.RespawnPlayer(); GameLoop.SetPaused(false); }, UIColors.Button, 28);
            UIFactory.MakeButton(p, "Settings", "SETTINGS", new Vector2(0, -105), new Vector2(420, 76),
                () => settings.SetVisible(true), UIColors.Button, 28);
            UIFactory.MakeButton(p, "Photo", "PHOTO MODE", new Vector2(0, -215), new Vector2(420, 76),
                () => { GameLoop.SetPaused(false); SceneFlow.Instance?.SetScreen(GameScreen.Photo); }, UIColors.Button, 28);
            UIFactory.MakeButton(p, "Menu", "MAIN MENU", new Vector2(0, -325), new Vector2(420, 76),
                () => SceneFlow.Instance?.GoToMainMenu(), new Color(0.35f, 0.09f, 0.09f, 0.92f), 28);
            SetVisible(false);
        }

        public void SetVisible(bool v) => _root.SetActive(v);
    }
}
