using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;

namespace VelocityX.Audio
{
    public enum AudioGroup : byte { Master = 0, SFX = 1, Engine = 2, Music = 3, UI = 4 }

    /// <summary>
    /// Central audio mixer facade with group volumes, event ducking, procedural music bed,
    /// rain ambience and pooled one-shot playback.
    /// </summary>
    public sealed class AudioManager : IService, ServiceLocator.ITickable
    {
        private readonly SaveManager _save;
        private AudioSource _musicSource, _rainSource;
        private readonly AudioSource[] _oneShots = new AudioSource[8];
        private int _oneShotIndex;
        private float _duck;
        private float _duckTimer;
        private float _masterVol = 0.85f, _sfxVol = 0.9f, _engineVol = 0.8f, _musicVol = 0.45f;
        private float _rainTarget;

        public int Priority => -65;

        public AudioManager(SaveManager save) => _save = save;

        public void Initialize()
        {
            var root = new GameObject("VelocityX_Audio");
            UnityEngine.Object.DontDestroyOnLoad(root);
            var lib = SoundLibrary.Instance;
            _musicSource = root.AddComponent<AudioSource>();
            _musicSource.clip = lib.MusicLoop;
            _musicSource.loop = true;
            _musicSource.volume = 0f;
            _musicSource.Play();

            _rainSource = root.AddComponent<AudioSource>();
            _rainSource.clip = lib.RainLoop;
            _rainSource.loop = true;
            _rainSource.volume = 0f;
            _rainSource.Play();

            for (int i = 0; i < _oneShots.Length; i++)
            {
                var src = root.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _oneShots[i] = src;
            }
            ApplySettings();
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<ImpactEvent>(OnImpact);
            EventBus.Subscribe<CheckpointPassedEvent>(OnCheckpoint);
        }

        public void Shutdown()
        {
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<ImpactEvent>(OnImpact);
            EventBus.Unsubscribe<CheckpointPassedEvent>(OnCheckpoint);
        }

        public void ApplySettings()
        {
            var s = _save.Settings;
            _masterVol = s.MasterVolume;
            _sfxVol = s.SfxVolume;
            _engineVol = s.EngineVolume;
            _musicVol = s.MusicVolume;
            UpdateMix();
        }

        public void SetGroupVolume(AudioGroup group, float value)
        {
            value = Mathf.Clamp01(value);
            switch (group)
            {
                case AudioGroup.Master: _masterVol = value; break;
                case AudioGroup.SFX: _sfxVol = value; break;
                case AudioGroup.Engine: _engineVol = value; break;
                case AudioGroup.Music: _musicVol = value; break;
            }
            _save.Settings.MasterVolume = _masterVol;
            _save.Settings.SfxVolume = _sfxVol;
            _save.Settings.EngineVolume = _engineVol;
            _save.Settings.MusicVolume = _musicVol;
            _save.MarkDirty();
            UpdateMix();
        }

        public static void PlayOneShot(AudioClip clip, float gain = 1f)
        {
            var mgr = ServiceLocator.Get<AudioManager>();
            if (mgr == null || clip == null) return;
            var src = mgr._oneShots[mgr._oneShotIndex];
            mgr._oneShotIndex = (mgr._oneShotIndex + 1) % mgr._oneShots.Length;
            src.clip = clip;
            src.volume = Mathf.Clamp01(mgr._masterVol * mgr._sfxVol * gain);
            src.Play();
        }

        public void PlayUiClick() => PlayOneShot(SoundLibrary.Instance.UiClick, 0.7f);

        public void Duck(float seconds = 1.2f, float amount = 0.45f)
        {
            _duckTimer = Mathf.Max(_duckTimer, seconds);
            _duck = Mathf.Max(_duck, amount);
        }

        public void OnTick(float dt)
        {
            if (_duckTimer > 0f)
            {
                _duckTimer -= dt;
                if (_duckTimer <= 0f) _duck = 0f;
            }
            else _duck = Mathf.Lerp(_duck, 0f, Mathf.Clamp01(dt * 3f));
            _rainSource.volume = Mathf.Lerp(_rainSource.volume, _rainTarget * _masterVol * 0.35f, Mathf.Clamp01(dt * 1.2f));
            UpdateMix();
        }

        private void UpdateMix()
        {
            if (_musicSource != null)
                _musicSource.volume = _masterVol * _musicVol * (1f - _duck) * 0.55f;
        }

        private void OnWeatherChanged(WeatherChangedEvent e)
        {
            _rainTarget = e.Weather >= 2 ? Mathf.Clamp01(e.Blend) : 0f;
        }

        private void OnImpact(ImpactEvent e)
        {
            if (e.Severity > 0.4f) Duck(0.6f, 0.35f);
        }

        private void OnCheckpoint(CheckpointPassedEvent e)
        {
            PlayOneShot(SoundLibrary.Instance.CheckpointChime, 0.7f);
        }
    }
}
