using UnityEngine;
using VelocityX.Core;

namespace VelocityX.World
{
    /// <summary>
    /// Drives the URP directional sun/moon light, sky ambient tint and night window
    /// emissives from WorldClock and WeatherSystem. Baked GI + light probes stay stable
    /// because only sun intensity/color and ambient scale are modulated.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light _sunLight;
        [SerializeField] private float _intensityScale = 1.1f;
        [SerializeField] private Color _dayColor = new Color(1f, 0.95f, 0.86f);
        [SerializeField] private Color _sunsetColor = new Color(1f, 0.55f, 0.32f);
        [SerializeField] private Color _moonColor = new Color(0.45f, 0.58f, 0.85f);

        public Light SunLight => _sunLight;

        private void Awake()
        {
            if (_sunLight == null) _sunLight = GetComponent<Light>();
            if (_sunLight == null)
            {
                var go = new GameObject("SunLight");
                go.transform.SetParent(transform, false);
                _sunLight = go.AddComponent<Light>();
                _sunLight.type = LightType.Directional;
                _sunLight.shadows = LightShadows.Soft;
            }
            _sunLight.type = LightType.Directional;
            _sunLight.shadows = LightShadows.Soft;
            _sunLight.shadowResolution = UnityEngine.Rendering.LightShadowResolution._2048;
            _sunLight.shadowBias = 0.04f;
            _sunLight.shadowNormalBias = 0.35f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        }

        private void LateUpdate()
        {
            var clock = ServiceLocator.Get<WorldClock>();
            var weather = ServiceLocator.Get<WeatherSystem>();
            if (clock == null || _sunLight == null) return;

            float hour = clock.TimeOfDay;
            float angle = (hour - 6f) / 24f * 360f;
            float elevation = Mathf.Sin((hour - 6f) / 24f * Mathf.PI * 2f);
            Quaternion rot = Quaternion.Euler(angle, 35f, 0f);
            _sunLight.transform.rotation = rot;

            float sun01 = Mathf.Clamp01(elevation * 1.6f + 0.35f);
            Color lightColor = elevation < -0.05f ? _moonColor
                : Color.Lerp(_sunsetColor, _dayColor, Mathf.SmoothStep(0.05f, 0.45f, elevation));
            float weatherSun = weather != null ? weather.SunIntensity : 1f;
            _sunLight.color = Color.Lerp(lightColor, new Color(0.62f, 0.66f, 0.72f), weather != null ? weather.RainIntensity * 0.5f : 0f);
            _sunLight.intensity = (elevation < -0.05f ? 0.18f : Mathf.Lerp(0.35f, 1.35f, sun01)) * weatherSun * _intensityScale;

            Color sky = clock.SkyTint();
            if (weather != null) sky = Color.Lerp(sky, weather.SkyColor, 0.45f);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.07f, 0.09f, 0.14f), sky * 0.75f, sun01);
            RenderSettings.ambientIntensity = 1f;

            // Night window glow.
            float night01 = Mathf.Clamp01(1f - sun01 * 1.8f);
            Material win = MaterialLibrary.WindowMaterial(true);
            win.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.48f) * Mathf.Lerp(0.25f, 2.6f, night01));
        }
    }
}
