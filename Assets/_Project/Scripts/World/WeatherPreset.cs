using UnityEngine;

namespace VelocityX.World
{
    public enum WeatherType : byte { Clear = 0, Overcast = 1, Rain = 2, Fog = 3, Storm = 4 }

    [CreateAssetMenu(fileName = "WeatherPreset", menuName = "VelocityX/Weather Preset")]
    public sealed class WeatherPreset : ScriptableObject
    {
        public string Id = "clear";
        public WeatherType Weather = WeatherType.Clear;
        public float FogDensity = 0.0015f;
        public float Cloudiness = 0.2f;
        public float RainIntensity;
        public float SunIntensity = 1f;
        public float RoadWetness;
        public float WindSpeed = 2f;
        public Color SkyColor = new Color(0.42f, 0.62f, 0.86f);
        public Color FogColor = new Color(0.62f, 0.72f, 0.84f);
        public float TransitionSeconds = 8f;
        public float Weight = 0.55f;
    }
}
