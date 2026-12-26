using UnityEngine;
using UnityEngine.UI;
using VelocityX.Core;

namespace VelocityX.UI
{
    /// <summary>Fullscreen async loading veil with animated progress bar and driving tips.</summary>
    public sealed class LoadingScreen
    {
        private static readonly string[] Tips =
        {
            "Hold REWIND to undo a crash up to 6 seconds.",
            "Drift to recharge nitro faster.",
            "Use RESET to repair damage and return to the road.",
            "Speed Traps, Drift Zones and Danger Signs pay CR and XP.",
            "Gravel and punctured tires cause blowouts on hard cornering.",
            "Switch cars instantly from the garage or quick-switch."
        };

        private readonly GameObject _root;
        private readonly Image _progress;
        private readonly Text _tip;

        public GameObject Root => _root;

        public LoadingScreen(Transform parent)
        {
            _root = UIFactory.Panel(parent, "LoadingScreen", new Color(0.02f, 0.04f, 0.07f, 0.98f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform p = _root.transform;
            UIFactory.Label(p, "Title", "VELOCITY X", 80, UIColors.Text, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-500, 160), new Vector2(500, 260), true);
            _progress = UIFactory.Bar(p, "Progress", UIColors.Accent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-350, -60), new Vector2(350, -35));
            _tip = UIFactory.Label(p, "Tip", Tips[0], 24, UIColors.Muted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600, -170), new Vector2(600, -110));
            SetVisible(false);
        }

        public void SetProgress(float p01)
        {
            _progress.fillAmount = Mathf.Clamp01(p01);
            _tip.text = Tips[Mathf.Abs(Time.frameCount / 31) % Tips.Length];
        }

        public void SetVisible(bool v) => _root.SetActive(v);
    }
}
