using UnityEngine;
using UnityEngine.UI;
using VelocityX.Core;

namespace VelocityX.UI
{
    public static class UIColors
    {
        public static readonly Color Panel = new Color(0.04f, 0.06f, 0.10f, 0.82f);
        public static readonly Color PanelSolid = new Color(0.05f, 0.07f, 0.12f, 0.96f);
        public static readonly Color Accent = new Color(0.05f, 0.85f, 1f, 1f);
        public static readonly Color Danger = new Color(1f, 0.22f, 0.18f, 1f);
        public static readonly Color Gold = new Color(1f, 0.76f, 0.18f, 1f);
        public static readonly Color Text = new Color(0.96f, 0.98f, 1f, 1f);
        public static readonly Color Muted = new Color(0.62f, 0.70f, 0.78f, 1f);
        public static readonly Color Button = new Color(0.12f, 0.18f, 0.26f, 0.94f);
    }

    /// <summary>
    /// Procedural uGUI construction toolkit. Builds responsive, URP-compatible UI at runtime
    /// without binary prefab/font dependencies; safe-area aware for notched Android devices.
    /// </summary>
    public static class UIFactory
    {
        private static Font _font;
        public static Font Font => _font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var esGo = new GameObject("VelocityX_EventSystem");
                esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
            return canvas;
        }

        public static RectTransform Root(Canvas canvas) => canvas.transform as RectTransform;

        public static GameObject Panel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.transform as RectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.05f && name.Contains("Button") == false;
            return go;
        }

        public static Text Label(Transform parent, string name, string text, int size,
            Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = go.transform as RectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = alignment;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text Label(Transform parent, string name, string text, int size,
            Color color, TextAnchor alignment, Vector2 pos, Vector2 sizeDelta, bool bold = false)
            => Label(parent, name, text, size, color, alignment,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos - sizeDelta * 0.5f, pos + sizeDelta * 0.5f, bold);

        public static Image Bar(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = Panel(parent, name, new Color(0.10f, 0.12f, 0.16f, 0.85f), anchorMin, anchorMax, offsetMin, offsetMax);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var frt = fill.transform as RectTransform;
            frt.SetParent(go.transform, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var img = fill.GetComponent<Image>();
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            go.GetComponent<Image>().raycastTarget = false;
            img.raycastTarget = false;
            return img;
        }

        public static Button MakeButton(Transform parent, string name, string caption,
            Vector2 pos, Vector2 size, System.Action onClick, Color? tint = null, int fontSize = 30)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = go.transform as RectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.color = tint ?? UIColors.Button;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                ServiceLocator.Get<Audio.AudioManager>()?.PlayUiClick();
                onClick?.Invoke();
            });
            Label(go.transform, "Caption", caption, fontSize, UIColors.Text, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, Vector2.zero, size, true);
            return btn;
        }

        public static Toggle MakeToggle(Transform parent, string name, string caption,
            Vector2 pos, Vector2 size, bool initial, System.Action<bool> onChange)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Toggle));
            var rt = go.transform as RectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = img;
            Color on = new Color(0.08f, 0.38f, 0.48f, 0.95f);
            img.color = initial ? on : UIColors.Button;
            toggle.onValueChanged.AddListener(v =>
            {
                img.color = v ? on : UIColors.Button;
                ServiceLocator.Get<Audio.AudioManager>()?.PlayUiClick();
                onChange?.Invoke(v);
            });
            Label(go.transform, "Caption", caption, 24, UIColors.Text, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, Vector2.zero, size, true);
            return toggle;
        }

        public static Slider MakeSlider(Transform parent, string name, float value,
            Vector2 pos, Vector2 size, System.Action<float> onChange)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            var rt = go.transform as RectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return slider;
        }

        public static void SafeAreaInset(RectTransform rt, float pad)
        {
            Rect safe = Screen.safeArea;
            Vector2 scale = new Vector2(Screen.width / Mathf.Max(1f, rt.rect.width), Screen.height / Mathf.Max(1f, rt.rect.height));
            Vector2 min = safe.min * scale;
            Vector2 max = safe.max * scale;
            rt.offsetMin = new Vector2(min.x + pad, min.y + pad);
            rt.offsetMax = new Vector2(-(Screen.width - max.x + pad), -(Screen.height - max.y + pad));
        }
    }
}
