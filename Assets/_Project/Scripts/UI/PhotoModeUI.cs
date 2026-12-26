using UnityEngine;
using VelocityX.Core;
using VelocityX.Races;

namespace VelocityX.UI
{
    /// <summary>Photo Mode overlay: hides HUD/touch controls, orbit camera hint, capture & exit.</summary>
    public sealed class PhotoModeUI
    {
        private readonly GameObject _root;
        public GameObject Root => _root;

        public PhotoModeUI(Transform parent)
        {
            _root = UIFactory.Panel(parent, "PhotoModeUI", new Color(0, 0, 0, 0),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform p = _root.transform;
            UIFactory.Label(p, "Title", "PHOTO MODE", 40, UIColors.Text, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-350, -140), new Vector2(350, -80), true);
            UIFactory.Label(p, "Hint", "DRAG / GAMEPAD TO ORBIT • C TO SWITCH CAMERA", 22, UIColors.Muted,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-500, -210), new Vector2(500, -160));
            UIFactory.MakeButton(p, "Capture", "CAPTURE PHOTO", new Vector2(-200, -900), new Vector2(340, 82),
                () => ServiceLocator.Get<ActivityManager>()?.CapturePhoto(), UIColors.Accent, 30);
            UIFactory.MakeButton(p, "Exit", "EXIT", new Vector2(200, -900), new Vector2(260, 82),
                () => SceneFlow.Instance?.SetScreen(GameScreen.World), UIColors.Button, 30);
            SetVisible(false);
        }

        public void SetVisible(bool v) => _root.SetActive(v);
    }
}
