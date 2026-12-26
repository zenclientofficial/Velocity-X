using UnityEngine;

namespace VelocityX.World
{
    public enum SurfaceType : byte
    {
        Asphalt = 0,
        Concrete = 1,
        Dirt = 2,
        Gravel = 3,
        Wet = 4,
        Rumble = 5,
        Grass = 6
    }

    [CreateAssetMenu(fileName = "SurfaceConfig", menuName = "VelocityX/Surface Config")]
    public sealed class SurfaceConfig : ScriptableObject
    {
        public SurfaceType Type;
        public string DisplayName = "Asphalt";
        public float Grip = 1f;
        public float RollingResistance = 0.018f;
        public float PunctureRisk = 0.1f;
        public float DustAmount = 0f;
        public float SkidSound = 1f;
        public Color Tint = new Color(0.2f, 0.2f, 0.22f);
    }

    public static class SurfaceDefaults
    {
        public static readonly float[] Grip =
            { 1.00f, 0.96f, 0.66f, 0.58f, 0.72f, 0.78f, 0.48f };
        public static readonly float[] Rolling =
            { 0.018f, 0.020f, 0.045f, 0.060f, 0.022f, 0.035f, 0.075f };
        public static readonly float[] PunctureRisk =
            { 0.08f, 0.10f, 0.55f, 0.90f, 0.05f, 0.35f, 0.30f };
        public static readonly float[] Dust =
            { 0.05f, 0.05f, 0.65f, 0.95f, 0.15f, 0.30f, 0.70f };
        public static readonly string[] Names =
            { "ASPHALT", "CONCRETE", "DIRT", "GRAVEL", "WET", "RUMBLE", "GRASS" };

        public static float GetGrip(byte surface, float wetness)
        {
            int i = surface < Grip.Length ? surface : 0;
            return Mathf.Lerp(Grip[i], Grip[(int)SurfaceType.Wet], Mathf.Clamp01(wetness) * 0.7f);
        }
    }
}
