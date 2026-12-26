using UnityEngine;
using VelocityX.Core;

namespace VelocityX.World
{
    /// <summary>
    /// Dynamic weather state machine (clear, overcast, rain, fog, storm) with smooth
    /// parameter blending, deterministic timed transitions, wet-road grip coupling,
    /// URP fog control and a pooled rain ParticleSystem that follows the player.
    /// </summary>
    public sealed class WeatherSystem : IService, ServiceLocator.ITickable
    {
        private readonly WorldClock _clock;
        private readonly QualityManager _quality;
        private readonly WeatherPreset[] _presets;
        private ParticleSystem _rain;
        private ParticleSystem.EmissionModule _rainEmission;

        private int _currentIndex;
        private int _targetIndex;
        private float _blend = 1f;
        private float _cycleTimer;
        private float _nextCycle = 240f;
        private float _fogDensity, _rainIntensity, _wetness, _sunIntensity;
        private Color _fogColor, _skyColor;

        public int Priority => -45;
        public WeatherPreset Current => _presets != null && _presets.Length > 0 ? _presets[_currentIndex] : null;
        public WeatherType CurrentWeather => Current != null ? Current.Weather : WeatherType.Clear;
        public float RainIntensity => _rainIntensity;
        public float Wetness => _wetness;
        public float FogDensity => _fogDensity;
        public float SunIntensity => _sunIntensity;
        public Color SkyColor => _skyColor;

        public WeatherSystem(WorldClock clock, QualityManager quality)
        {
            _clock = clock;
            _quality = quality;
            _presets = ConfigCatalog.Weather;
            if (_presets != null && _presets.Length > 0)
            {
                _currentIndex = 0;
                _targetIndex = 0;
                _fogDensity = _presets[0].FogDensity;
                _rainIntensity = _presets[0].RainIntensity;
                _wetness = _presets[0].RoadWetness;
                _sunIntensity = _presets[0].SunIntensity;
                _fogColor = _presets[0].FogColor;
                _skyColor = _presets[0].SkyColor;
            }
        }

        public void Initialize()
        {
            var go = new GameObject("VelocityX_Rain");
            _rain = go.AddComponent<ParticleSystem>();
            var main = _rain.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = _quality != null && _quality.CurrentTier == QualityTier.Low ? 160 : 420;
            main.startLifetime = 0.55f;
            main.startSpeed = 18f;
            main.startSize = 0.06f;
            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 18f, 38f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Get("RainDrop", MaterialLibrary.LitShader,
                new Color(0.75f, 0.85f, 1f, 0.45f), 0f, 0.9f);
            _rainEmission = _rain.emission;
            _rainEmission.rateOverTime = 0f;
            _rain.Play();
        }

        public void Shutdown()
        {
            if (_rain != null) Object.Destroy(_rain.gameObject);
        }

        public void OnTick(float dt)
        {
            _cycleTimer += dt;
            if (_cycleTimer >= _nextCycle)
            {
                _cycleTimer = 0f;
                _nextCycle = 210f + Mathf.FloorToInt(MathUtil.Hash01(Time.frameCount, 17, GameConstants.WorldSeed) * 180f);
                TransitionToIndex(ChooseNextWeather());
            }

            if (_blend < 1f && _presets != null && _presets.Length > 0)
            {
                var from = _presets[_currentIndex];
                var to = _presets[_targetIndex];
                float speed = 1f / Mathf.Max(1f, to.TransitionSeconds);
                _blend = Mathf.Min(1f, _blend + dt * speed);
                float t = Mathf.SmoothStep(0f, 1f, _blend);
                _fogDensity = Mathf.Lerp(from.FogDensity, to.FogDensity, t);
                _rainIntensity = Mathf.Lerp(from.RainIntensity, to.RainIntensity, t);
                _wetness = Mathf.Lerp(from.RoadWetness, to.RoadWetness, t);
                _sunIntensity = Mathf.Lerp(from.SunIntensity, to.SunIntensity, t);
                _fogColor = Color.Lerp(from.FogColor, to.FogColor, t);
                _skyColor = Color.Lerp(from.SkyColor, to.SkyColor, t);
                if (_blend >= 1f) _currentIndex = _targetIndex;
                EventBus.Publish(new WeatherChangedEvent { Weather = (byte)CurrentWeather, Blend = t });
            }

            var surfaces = ServiceLocator.Get<SurfaceSampler>();
            if (surfaces != null) surfaces.Wetness = _wetness;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.fogColor = Color.Lerp(_fogColor, _clock != null ? _clock.SkyTint() : _fogColor, 0.35f);

            if (_rain != null)
            {
                var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
                if (player != null) _rain.transform.position = player.transform.position + Vector3.up * 8f;
                int budget = _quality != null ? _quality.ParticleBudget : 96;
                _rainEmission.rateOverTime = _rainIntensity * budget * 2.2f;
            }
        }

        public void TransitionTo(WeatherType type)
        {
            if (_presets == null) return;
            for (int i = 0; i < _presets.Length; i++)
            {
                if (_presets[i].Weather == type)
                {
                    _targetIndex = i;
                    _blend = 0f;
                    EventBus.Publish(new ToastEvent { Title = "WEATHER", Detail = type.ToString().ToUpperInvariant(), Duration = 1.6f });
                    return;
                }
            }
        }

        public void TransitionToIndex(int index)
        {
            if (_presets == null || index < 0 || index >= _presets.Length) return;
            _targetIndex = index;
            _blend = 0f;
            EventBus.Publish(new ToastEvent { Title = "WEATHER", Detail = _presets[index].Weather.ToString().ToUpperInvariant(), Duration = 1.6f });
        }

        private int ChooseNextWeather()
        {
            if (_presets == null || _presets.Length == 0) return 0;
            float total = 0f;
            for (int i = 0; i < _presets.Length; i++) total += Mathf.Max(0.01f, _presets[i].Weight);
            float pick = Mathf.FloorToInt(MathUtil.Hash01(Time.frameCount, _cycleTimer > 0 ? 41 : 23, GameConstants.WorldSeed) * total);
            float acc = 0f;
            for (int i = 0; i < _presets.Length; i++)
            {
                acc += Mathf.Max(0.01f, _presets[i].Weight);
                if (pick < acc) return i;
            }
            return 0;
        }
    }
}
