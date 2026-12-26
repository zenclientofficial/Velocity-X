using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VelocityX.Core;

namespace VelocityX.UI
{
    /// <summary>Multi-touch steering slider with pointer-captured drag.</summary>
    public sealed class TouchSteerPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public System.Action<float> OnSteer;
        private RectTransform _rt;
        private float _value;

        private void Awake() => _rt = transform as RectTransform;

        public void OnPointerDown(PointerEventData e) => Handle(e);
        public void OnDrag(PointerEventData e) => Handle(e);
        public void OnPointerUp(PointerEventData e) { _value = 0f; OnSteer?.Invoke(0f); }

        private void Handle(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, e.position, e.pressEventCamera, out Vector2 local))
            {
                _value = Mathf.Clamp(local.x / (_rt.rect.width * 0.42f), -1f, 1f);
                OnSteer?.Invoke(_value);
            }
        }
    }

    /// <summary>Multi-touch hold button for pedals, handbrake and nitro.</summary>
    public sealed class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> OnHold;
        private Image _img;
        private Color _base;

        private void Awake()
        {
            _img = GetComponent<Image>();
            if (_img != null) _base = _img.color;
        }

        public void OnPointerDown(PointerEventData e)
        {
            OnHold?.Invoke(true);
            if (_img != null) _img.color = UIColors.Accent;
        }

        public void OnPointerUp(PointerEventData e)
        {
            OnHold?.Invoke(false);
            if (_img != null) _img.color = _base;
        }

        public void OnPointerExit(PointerEventData e) => OnPointerUp(e);
    }

    /// <summary>Momentary button that pulses a flag on and auto-releases after 0.25s.</summary>
    public sealed class TouchPulseButton : MonoBehaviour, IPointerDownHandler
    {
        public System.Action<bool> OnHold;
        private float _releaseAt;

        public void OnPointerDown(PointerEventData e)
        {
            OnHold?.Invoke(true);
            _releaseAt = Time.unscaledTime + 0.25f;
        }

        private void Update()
        {
            if (_releaseAt > 0f && Time.unscaledTime >= _releaseAt)
            {
                _releaseAt = 0f;
                OnHold?.Invoke(false);
            }
        }
    }

    /// <summary>
    /// Responsive mobile touch UI: steering slider, throttle/brake pedals, handbrake,
    /// nitro, rewind, reset, camera and pause. Feeds InputRouter touch channels.
    /// </summary>
    public sealed class TouchControls
    {
        private readonly InputRouter _input;
        private GameObject _root;

        public GameObject Root => _root;

        public TouchControls(InputRouter input, Canvas canvas, bool visible)
        {
            _input = input;
            _root = new GameObject("TouchControls", typeof(RectTransform));
            var rt = _root.transform as RectTransform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Build();
            _root.SetActive(visible);
        }

        private void Build()
        {
            Transform p = _root.transform;
            // Steering pad bottom-left.
            var steer = UIFactory.Panel(p, "SteerPad", new Color(0.08f, 0.12f, 0.18f, 0.45f),
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 60f), new Vector2(520f, 230f));
            var steerHandler = steer.AddComponent<TouchSteerPad>();
            steerHandler.OnSteer = v => _input.TouchSteer = v;
            UIFactory.Label(steer.transform, "SteerLabel", "<    STEER    >", 26, UIColors.Muted,
                TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 40));

            // Pedals bottom-right.
            AddHoldButton(p, "Gas", "GAS", new Vector2(1670f, 155f), new Vector2(190f, 200f),
                v => _input.TouchThrottle = v ? 1f : 0f, new Color(0.08f, 0.48f, 0.28f, 0.88f));
            AddHoldButton(p, "Brake", "BRAKE", new Vector2(1450f, 155f), new Vector2(170f, 200f),
                v => _input.TouchBrake = v ? 1f : 0f, new Color(0.62f, 0.14f, 0.12f, 0.88f));
            AddHoldButton(p, "Handbrake", "DRIFT", new Vector2(1450f, 390f), new Vector2(170f, 90f),
                v => _input.TouchHandbrake = v, UIColors.Button);
            AddHoldButton(p, "Nitro", "NITRO", new Vector2(1670f, 390f), new Vector2(190f, 90f),
                v => _input.TouchNitro = v, new Color(0.06f, 0.35f, 0.52f, 0.9f));

            // Utility row top-right.
            AddPulseButton(p, "BtnRewind", "REWIND", new Vector2(1740f, 940f), new Vector2(160f, 72f),
                v => _input.TouchRewind = v);
            AddPulseButton(p, "BtnReset", "RESET", new Vector2(1550f, 940f), new Vector2(150f, 72f),
                v => _input.TouchReset = v);
            UIFactory.MakeButton(p, "BtnCamera", "CAM", new Vector2(1360f, 940f), new Vector2(130f, 72f),
                () => CameraRig.Active?.CycleMode(), UIColors.Button, 22);
            UIFactory.MakeButton(p, "BtnPause", "II", new Vector2(1210f, 940f), new Vector2(90f, 72f),
                () => GameLoop.SetPaused(true), UIColors.Button, 26);
        }

        private void AddHoldButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size,
            System.Action<bool> hold, Color color)
        {
            var go = UIFactory.Panel(parent, name, color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos - size * 0.5f, pos + size * 0.5f);
            UIFactory.Label(go.transform, "Cap", caption, 28, UIColors.Text, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, Vector2.zero, size, true);
            var btn = go.AddComponent<TouchHoldButton>();
            btn.OnHold = hold;
        }

        private void AddPulseButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size,
            System.Action<bool> pulse)
        {
            var go = UIFactory.Panel(parent, name, UIColors.Button,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos - size * 0.5f, pos + size * 0.5f);
            UIFactory.Label(go.transform, "Cap", caption, 22, UIColors.Text, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, Vector2.zero, size, true);
            var btn = go.AddComponent<TouchPulseButton>();
            btn.OnHold = pulse;
        }

        public void SetVisible(bool visible) => _root?.SetActive(visible);

        public void ResetTouch()
        {
            _input.TouchSteer = 0f;
            _input.TouchThrottle = 0f;
            _input.TouchBrake = 0f;
            _input.TouchHandbrake = false;
            _input.TouchNitro = false;
            _input.TouchRewind = false;
            _input.TouchReset = false;
        }
    }
}
