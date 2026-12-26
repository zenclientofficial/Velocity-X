using UnityEngine;
using VelocityX.Audio;
using VelocityX.Core;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Procedural layered engine & surface audio: low rumble, mid harmonics, turbo whine,
    /// tire squeal, rim grind, nitro whoosh and one-shot impact/blowout/shift SFX.
    /// Pitch and gain track RPM/load/slip with zero per-frame allocations.
    /// </summary>
    public sealed class VehicleAudio
    {
        private readonly GameObject _root;
        private AudioSource _engineLow, _engineMid, _engineWhine, _squeal, _grind, _nitro;
        private readonly Save.GameSettings _settings;
        private float _shiftCooldown;

        public VehicleAudio(GameObject root, VehicleConfig cfg, Save.GameSettings settings)
        {
            _root = root;
            _settings = settings;
            var lib = SoundLibrary.Instance;
            _engineLow = AddLoop("EngineLow", lib.EngineLow);
            _engineMid = AddLoop("EngineMid", lib.EngineMid);
            _engineWhine = AddLoop("TurboWhine", lib.TurboWhine);
            _squeal = AddLoop("TireSqueal", lib.TireSqueal);
            _grind = AddLoop("RimGrind", lib.RimGrind);
            _nitro = AddLoop("Nitro", lib.NitroLoop);
            _engineWhine.volume = 0f;
            _squeal.volume = 0f;
            _grind.volume = 0f;
            _nitro.volume = 0f;
        }

        private AudioSource AddLoop(string name, AudioClip clip)
        {
            var go = new GameObject("Audio_" + name);
            go.transform.SetParent(_root.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = clip != null;
            src.playOnAwake = false;
            src.spatialBlend = 0.35f;
            src.maxDistance = 45f;
            src.volume = 0f;
            if (clip != null) src.Play();
            return src;
        }

        public void Update(VehiclePhysics physics, VehicleDamage damage, TireDamage tires,
            InputState input, float dt)
        {
            if (_shiftCooldown > 0f) _shiftCooldown -= dt;
            float vol = _settings != null ? _settings.EngineVolume : 0.8f;
            float sfx = _settings != null ? _settings.SfxVolume : 0.9f;
            float rpm01 = Mathf.Clamp01((physics.Rpm - 900f) / 6800f);
            float load = Mathf.Max(input.Throttle, 0.12f);
            float damagedPitch = damage != null && damage.InLimpMode ? 0.62f : 1f;

            _engineLow.pitch = (0.48f + rpm01 * 1.5f) * damagedPitch;
            _engineLow.volume = vol * (0.22f + load * 0.28f);
            _engineMid.pitch = (0.7f + rpm01 * 2.1f) * damagedPitch;
            _engineMid.volume = vol * (0.08f + load * 0.22f);
            _engineWhine.pitch = 0.8f + rpm01 * 3.2f;
            _engineWhine.volume = vol * Mathf.Clamp01((rpm01 - 0.45f) * 1.5f) * (0.06f + load * 0.12f);

            float slip = 0f;
            bool scraping = false;
            if (tires != null)
            {
                for (int i = 0; i < VehiclePhysics.WheelCount; i++)
                {
                    if (physics.WheelGrounded[i]) slip += Mathf.Abs(physics.Wheels[i].sidewaysSlip);
                    if (tires.IsRimScraping(i) && tires.IsRimTouchingGround(i)) scraping = true;
                }
                slip *= 0.25f;
            }
            _squeal.volume = sfx * Mathf.Clamp01((slip - 0.16f) * 2.5f) * 0.32f;
            _squeal.pitch = 0.85f + slip * 0.5f;
            _grind.volume = scraping ? sfx * 0.35f : 0f;
            _grind.pitch = 0.75f + physics.SpeedKmh / 220f;
            _nitro.volume = physics.NitroActive ? sfx * 0.38f : 0f;
            _nitro.pitch = 0.9f + rpm01 * 0.4f;
        }

        public void PlayTireBlowout() => AudioManager.PlayOneShot(SoundLibrary.Instance.TireBlowout, 1f);
        public void PlayHeavyImpact() => AudioManager.PlayOneShot(SoundLibrary.Instance.HeavyImpact, 1f);
        public void PlayGlassBreak() => AudioManager.PlayOneShot(SoundLibrary.Instance.GlassBreak, 0.8f);
        public void PlayGearShift()
        {
            if (_shiftCooldown > 0f) return;
            _shiftCooldown = 0.14f;
            AudioManager.PlayOneShot(SoundLibrary.Instance.GearShift, 0.4f);
        }
        public void PlayHorn() => AudioManager.PlayOneShot(SoundLibrary.Instance.Horn, 0.6f);

        public void Mute(bool muted)
        {
            _engineLow.mute = muted;
            _engineMid.mute = muted;
            _engineWhine.mute = muted;
            _squeal.mute = muted;
            _grind.mute = muted;
            _nitro.mute = muted;
        }
    }
}
