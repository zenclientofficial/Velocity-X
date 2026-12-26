using UnityEngine;
using UnityEngine.UI;
using VelocityX.Core;
using VelocityX.Races;
using VelocityX.Save;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.UI
{
    /// <summary>
    /// Mobile HUD: speedometer, RPM/gear, nitro & damage bars, four tire indicators,
    /// minimap, event banner, wrong-way warning, drift/activity popups and telemetry.
    /// Event-driven with cached strings to avoid per-frame allocations.
    /// </summary>
    public sealed class HUDController
    {
        private readonly GameObject _root;
        private readonly Text _speedText, _gearText, _rpmText, _currencyText, _toastText;
        private readonly Text _wrongWayText, _driftText, _eventText, _telemetryText, _tireText;
        private readonly Image _rpmBar, _nitroBar, _damageBar;
        private readonly Minimap _minimap;
        private float _toastTimer;
        private float _driftTimer;
        private float _wrongWayTimer;
        private string _lastToast = string.Empty;
        private bool _showTelemetry;

        public GameObject Root => _root;
        public bool Visible => _root.activeSelf;

        public HUDController(Canvas canvas, RoadGraph graph, SaveManager save)
        {
            _root = new GameObject("HUD", typeof(RectTransform));
            var rt = _root.transform as RectTransform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Transform p = _root.transform;

            // Top-left economy & level.
            UIFactory.Panel(p, "EconPanel", UIColors.Panel, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(32f, -110f), new Vector2(400f, -32f));
            _currencyText = UIFactory.Label(p, "Currency", "25,000 CR  |  LVL 1", 24, UIColors.Gold,
                TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(46f, -104f), new Vector2(390f, -38f), true);

            // Top-center toast / event banner.
            UIFactory.Panel(p, "BannerPanel", new Color(0.04f, 0.08f, 0.14f, 0.0f),
                new Vector2(0.3f, 1), new Vector2(0.7f, 1), new Vector2(0f, -150f), new Vector2(0f, -90f));
            _toastText = UIFactory.Label(p, "Toast", string.Empty, 32, UIColors.Accent,
                TextAnchor.MiddleCenter, new Vector2(0.3f, 1), new Vector2(0.7f, 1),
                new Vector2(0f, -148f), new Vector2(0f, -92f), true);
            _eventText = UIFactory.Label(p, "EventInfo", string.Empty, 26, UIColors.Text,
                TextAnchor.MiddleCenter, new Vector2(0.3f, 1), new Vector2(0.7f, 1),
                new Vector2(0f, -205f), new Vector2(0f, -155f), true);

            // Minimap top-right.
            var map = UIFactory.Panel(p, "MinimapPanel", UIColors.Panel,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-280f, -280f), new Vector2(-32f, -32f));
            var raw = map.AddComponent<RawImage>();
            raw.rectTransform.offsetMin = Vector2.zero;
            raw.rectTransform.offsetMax = Vector2.zero;
            _minimap = new Minimap(raw);

            // Wrong-way warning center.
            _wrongWayText = UIFactory.Label(p, "WrongWay", "WRONG WAY", 48, UIColors.Danger,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f),
                new Vector2(-360f, -40f), new Vector2(360f, 40f), true);
            _wrongWayText.enabled = false;

            // Bottom-left instrument cluster.
            UIFactory.Panel(p, "Cluster", UIColors.Panel, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(32f, 32f), new Vector2(560f, 260f));
            _speedText = UIFactory.Label(p, "Speed", "0", 76, UIColors.Text,
                TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(50f, 128f), new Vector2(270f, 230f), true);
            UIFactory.Label(p, "Unit", "KM/H", 22, UIColors.Muted, TextAnchor.LowerLeft,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(54f, 96f), new Vector2(190f, 124f));
            _gearText = UIFactory.Label(p, "Gear", "1", 62, UIColors.Accent,
                TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(280f, 145f), new Vector2(370f, 235f), true);
            _rpmText = UIFactory.Label(p, "RPM", "900 RPM", 20, UIColors.Muted,
                TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(50f, 68f), new Vector2(260f, 95f));
            _rpmBar = UIFactory.Bar(p, "RPMBar", UIColors.Accent,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(50f, 48f), new Vector2(520f, 62f));
            _nitroBar = UIFactory.Bar(p, "NitroBar", new Color(0.1f, 0.75f, 1f),
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(50f, 30f), new Vector2(520f, 42f));
            _damageBar = UIFactory.Bar(p, "DamageBar", UIColors.Gold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(50f, 208f), new Vector2(520f, 220f));
            _tireText = UIFactory.Label(p, "Tires", "FL OK  FR OK  RL OK  RR OK", 18, UIColors.Muted,
                TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(50f, 224f), new Vector2(530f, 248f));

            // Drift / activity score center-bottom.
            _driftText = UIFactory.Label(p, "Drift", string.Empty, 34, UIColors.Gold,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f),
                new Vector2(-300f, -35f), new Vector2(300f, 35f), true);

            // Telemetry debug line (toggle in settings).
            _telemetryText = UIFactory.Label(p, "Telemetry", string.Empty, 18, new Color(0.5f, 1f, 0.6f),
                TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(32f, -320f), new Vector2(700f, -280f));
            _telemetryText.enabled = _showTelemetry;

            Subscribe(save);
        }

        private void Subscribe(SaveManager save)
        {
            EventBus.Subscribe<SpeedChangedEvent>(e =>
            {
                _speedText.text = e.SpeedKmh.ToString("0");
                _gearText.text = e.Gear == 0 ? "R" : e.Gear.ToString();
                _rpmText.text = e.Rpm.ToString("0") + " RPM";
                _rpmBar.fillAmount = Mathf.Clamp01(e.Rpm / 7800f);
            });
            EventBus.Subscribe<NitroEvent>(e => _nitroBar.fillAmount = e.Charge);
            EventBus.Subscribe<DamageChangedEvent>(e =>
            {
                _damageBar.fillAmount = Mathf.Clamp01(e.Integrity / 100f);
                _damageBar.color = e.Integrity < 30f ? UIColors.Danger : UIColors.Gold;
            });
            EventBus.Subscribe<CurrencyChangedEvent>(e =>
            {
                _currencyText.text = $"{e.Currency:N0} CR  |  LVL {e.Level}";
            });
            EventBus.Subscribe<ToastEvent>(e =>
            {
                if (e.Duration <= 0.02f || string.IsNullOrEmpty(e.Title)) return;
                _lastToast = string.IsNullOrEmpty(e.Detail) ? e.Title : e.Title + "  •  " + e.Detail;
                _toastText.text = _lastToast;
                _toastTimer = e.Duration;
            });
            EventBus.Subscribe<RaceStateEvent>(e =>
            {
                if (e.State == RaceManager.StateIdle)
                    _eventText.text = string.Empty;
                else if (e.State == RaceManager.StateCountdown)
                    _eventText.text = e.EventName + "  —  GET READY";
                else
                    _eventText.text = $"{e.EventName}  |  P{e.Position}  |  {e.TimeRemaining:0.0}s";
            });
            EventBus.Subscribe<WrongWayEvent>(e =>
            {
                _wrongWayText.enabled = e.WrongWay;
                _wrongWayTimer = e.WrongWay ? 0f : 0.4f;
            });
            EventBus.Subscribe<DriftEvent>(e =>
            {
                if (e.ScoreDelta > 0f)
                {
                    _driftText.text = $"DRIFT  {e.ScoreDelta:0}";
                    _driftTimer = 0.7f;
                }
            });
            EventBus.Subscribe<ActivityScoredEvent>(e =>
            {
                _driftText.text = ((ActivityType)e.ActivityType).ToString().ToUpperInvariant() + "  " + e.Score.ToString("0");
                _driftTimer = 1.6f;
            });
            EventBus.Subscribe<RewindEvent>(e =>
            {
                if (e.Active) _toastText.text = "REWINDING  " + e.Remaining.ToString("0.0") + "s";
                else if (_toastTimer <= 0f) _toastText.text = string.Empty;
            });
            _currencyText.text = $"{save.Profile.Currency:N0} CR  |  LVL {EconomySystem.LevelFromXP(save.Profile.XP)}";
        }

        public void OnTick(float dt, RoadGraph graph, SaveManager save)
        {
            if (!_root.activeSelf) return;
            _minimap.OnTick(dt, graph);
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && !(_wrongWayText.enabled)) _toastText.text = string.Empty;
            }
            if (_driftTimer > 0f)
            {
                _driftTimer -= dt;
                if (_driftTimer <= 0f) _driftText.text = string.Empty;
            }
            if (_showTelemetry)
            {
                var prof = GameLoop.Instance?.Profiler;
                if (prof != null) _telemetryText.text = prof.FormatTelemetry();
            }

            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player != null && player.Tires != null)
            {
                var st = player.Tires.States;
                _tireText.text = $"FL {Short(st[0])}  FR {Short(st[1])}  RL {Short(st[2])}  RR {Short(st[3])}";
                _tireText.color = player.Tires.BlownCount > 0 ? UIColors.Danger : UIColors.Muted;
            }
        }

        private static string Short(TireState s)
        {
            switch (s)
            {
                case TireState.Healthy: return "OK";
                case TireState.Worn: return "WEAR";
                case TireState.Punctured: return "LOW";
                case TireState.Blown: return "BLOW";
                default: return "RIM";
            }
        }

        public void SetVisible(bool visible) => _root.SetActive(visible);
        public void SetTelemetry(bool enabled)
        {
            _showTelemetry = enabled;
            _telemetryText.enabled = enabled;
        }
    }
}
