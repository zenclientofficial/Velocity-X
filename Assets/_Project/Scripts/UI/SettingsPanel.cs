using UnityEngine;
using VelocityX.Audio;
using VelocityX.Core;
using VelocityX.Save;

namespace VelocityX.UI
{
    /// <summary>Shared settings panel: quality, audio, steering, assists and telemetry.</summary>
    public sealed class SettingsPanel
    {
        private readonly GameObject _root;
        private readonly Text _qualityText;
        private readonly SaveManager _save;

        public GameObject Root => _root;

        public SettingsPanel(Transform parent, SaveManager save)
        {
            _save = save;
            _root = UIFactory.Panel(parent, "SettingsPanel", UIColors.PanelSolid,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520f, -400f), new Vector2(520f, 400f));
            Transform p = _root.transform;
            UIFactory.Label(p, "Title", "SETTINGS", 40, UIColors.Accent, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(-300, 320), new Vector2(300, 390), true);

            _qualityText = UIFactory.Label(p, "QualityVal", "QUALITY: AUTO", 26, UIColors.Text,
                TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(-250, 230), new Vector2(250, 285), true);
            UIFactory.MakeButton(p, "QualityBtn", "CYCLE QUALITY", new Vector2(270, 258), new Vector2(300, 60),
                () =>
                {
                    var q = ServiceLocator.Get<QualityManager>();
                    q?.CycleTier();
                    _qualityText.text = "QUALITY: " + (q != null ? q.TierName : "AUTO");
                });

            UIFactory.Label(p, "SteerLbl", "STEERING SENSITIVITY", 22, UIColors.Muted,
                TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(-440, 170), new Vector2(-50, 210));
            UIFactory.MakeSlider(p, "SteerSlider", save.Settings.SteeringSensitivity,
                new Vector2(220, 190), new Vector2(390, 40), v =>
                {
                    save.Settings.SteeringSensitivity = v;
                    ApplyInput();
                    save.MarkDirty();
                });

            UIFactory.MakeToggle(p, "Tilt", "TILT STEERING", new Vector2(-230, 100), new Vector2(400, 58),
                save.Settings.TiltSteering, v => { save.Settings.TiltSteering = v; ApplyInput(); save.MarkDirty(); });
            UIFactory.MakeToggle(p, "ABS", "ABS", new Vector2(230, 100), new Vector2(400, 58),
                save.Settings.ABS, v => { save.Settings.ABS = v; ApplyAssists(); save.MarkDirty(); });
            UIFactory.MakeToggle(p, "TCS", "TRACTION CONTROL", new Vector2(-230, 20), new Vector2(400, 58),
                save.Settings.TCS, v => { save.Settings.TCS = v; ApplyAssists(); save.MarkDirty(); });
            UIFactory.MakeToggle(p, "ESP", "STABILITY CONTROL", new Vector2(230, 20), new Vector2(400, 58),
                save.Settings.ESP, v => { save.Settings.ESP = v; ApplyAssists(); save.MarkDirty(); });
            UIFactory.MakeToggle(p, "Auto", "AUTO GEARBOX", new Vector2(-230, -60), new Vector2(400, 58),
                save.Settings.AutoTransmission, v => { save.Settings.AutoTransmission = v; ApplyAssists(); save.MarkDirty(); });
            UIFactory.MakeToggle(p, "Telemetry", "SHOW TELEMETRY", new Vector2(230, -60), new Vector2(400, 58),
                save.Settings.ShowTelemetry, v =>
                {
                    save.Settings.ShowTelemetry = v;
                    UIRoot.Instance?.HUD.SetTelemetry(v);
                    save.MarkDirty();
                });

            UIFactory.Label(p, "MusicLbl", "MUSIC", 22, UIColors.Muted,
                TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(-440, -170), new Vector2(-150, -130));
            UIFactory.MakeSlider(p, "MusicSlider", save.Settings.MusicVolume,
                new Vector2(180, -150), new Vector2(440, 40), v => ServiceLocator.Get<AudioManager>()?.SetGroupVolume(AudioGroup.Music, v));
            UIFactory.Label(p, "SfxLbl", "SFX", 22, UIColors.Muted,
                TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(-440, -240), new Vector2(-150, -200));
            UIFactory.MakeSlider(p, "SfxSlider", save.Settings.SfxVolume,
                new Vector2(180, -220), new Vector2(440, 40), v => ServiceLocator.Get<AudioManager>()?.SetGroupVolume(AudioGroup.SFX, v));

            UIFactory.MakeButton(p, "Back", "BACK", new Vector2(0, -330), new Vector2(260, 66),
                () => SetVisible(false));
            SetVisible(false);
        }

        private static void ApplyInput()
        {
            var s = ServiceLocator.Get<SaveManager>()?.Settings;
            var input = ServiceLocator.Get<InputRouter>();
            if (s != null && input != null)
                input.SetSettings(s.SteeringSensitivity, s.TiltSteering, s.InvertTilt);
        }

        private static void ApplyAssists()
        {
            var player = ServiceLocator.Get<GarageManager>()?.PlayerVehicle;
            player?.ApplyAssists();
        }

        public void SetVisible(bool v) => _root.SetActive(v);
    }
}
