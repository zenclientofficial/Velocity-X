using UnityEngine;

namespace VelocityX.Audio
{
    /// <summary>
    /// Synthesizes all engine, surface, impact and music AudioClips procedurally at boot.
    /// Eliminates binary audio assets while keeping layered, responsive mobile sound.
    /// </summary>
    public sealed class SoundLibrary
    {
        private static SoundLibrary _instance;
        public static SoundLibrary Instance => _instance ??= new SoundLibrary();

        public AudioClip EngineLow { get; }
        public AudioClip EngineMid { get; }
        public AudioClip TurboWhine { get; }
        public AudioClip TireSqueal { get; }
        public AudioClip RimGrind { get; }
        public AudioClip NitroLoop { get; }
        public AudioClip TireBlowout { get; }
        public AudioClip HeavyImpact { get; }
        public AudioClip GlassBreak { get; }
        public AudioClip GearShift { get; }
        public AudioClip Horn { get; }
        public AudioClip CheckpointChime { get; }
        public AudioClip UiClick { get; }
        public AudioClip MusicLoop { get; }
        public AudioClip RainLoop { get; }

        private const int Rate = 22050;

        private SoundLibrary()
        {
            EngineLow = MakeLoop("ENGINE_LOW", 2f, (t, n) =>
                (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.55f
               + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.25f
               + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.12f
               + (n * 2f - 1f) * 0.08f) * 0.8f);
            EngineMid = MakeLoop("ENGINE_MID", 1f, (t, n) =>
                (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.35f
               + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.20f
               + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.12f
               + (n * 2f - 1f) * 0.10f) * 0.7f);
            TurboWhine = MakeLoop("TURBO", 1f, (t, n) =>
                (Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.45f
               + Mathf.Sin(2f * Mathf.PI * 2360f * t) * 0.15f
               + (n * 2f - 1f) * 0.05f) * 0.6f);
            TireSqueal = MakeLoop("TIRE_SQUEAL", 1f, (t, n) =>
                (Mathf.Sin(2f * Mathf.PI * 860f * t) * 0.30f
               + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.22f
               + Mathf.Sin(2f * Mathf.PI * 1740f * t) * 0.12f
               + (n * 2f - 1f) * 0.25f) * 0.65f);
            RimGrind = MakeLoop("RIM_GRIND", 1f, (t, n) =>
                ((n * 2f - 1f) * 0.55f + Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.25f
               + (Mathf.Sin(2f * Mathf.PI * 17f * t) > 0.5f ? 0.35f : 0f)) * 0.6f);
            NitroLoop = MakeLoop("NITRO", 1f, (t, n) =>
                ((n * 2f - 1f) * 0.45f + Mathf.Sin(2f * Mathf.PI * 420f * t) * 0.12f) * 0.7f);
            RainLoop = MakeLoop("RAIN", 2f, (t, n) => (n * 2f - 1f) * 0.22f);

            TireBlowout = MakeOneShot("TIRE_BLOWOUT", 0.65f, (t, n) =>
            {
                float pop = Mathf.Exp(-t * 28f) * (Mathf.Sin(2f * Mathf.PI * 140f * t) + (n * 2f - 1f) * 0.8f);
                float hiss = Mathf.Exp(-t * 5f) * (n * 2f - 1f) * 0.35f;
                return Mathf.Clamp(pop * 0.85f + hiss, -1f, 1f);
            });
            HeavyImpact = MakeOneShot("HEAVY_IMPACT", 0.9f, (t, n) =>
            {
                float boom = Mathf.Exp(-t * 7f) * Mathf.Sin(2f * Mathf.PI * (75f - t * 40f) * t);
                float metal = Mathf.Exp(-t * 14f) * (n * 2f - 1f) * 0.45f;
                return Mathf.Clamp(boom * 0.9f + metal, -1f, 1f);
            });
            GlassBreak = MakeOneShot("GLASS_BREAK", 0.7f, (t, n) =>
                Mathf.Exp(-t * 9f) * ((n * 2f - 1f) * 0.7f + Mathf.Sin(2f * Mathf.PI * 2600f * t) * 0.2f));
            GearShift = MakeOneShot("GEAR_SHIFT", 0.18f, (t, n) =>
                Mathf.Exp(-t * 26f) * (Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.6f + (n * 2f - 1f) * 0.25f));
            Horn = MakeOneShot("HORN", 0.5f, (t, n) =>
                Mathf.Sin(2f * Mathf.PI * 415f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.35f);
            CheckpointChime = MakeOneShot("CHECKPOINT", 0.55f, (t, n) =>
                Mathf.Exp(-t * 5f) * (Mathf.Sin(2f * Mathf.PI * 880f * t) + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.5f) * 0.5f);
            UiClick = MakeOneShot("UI_CLICK", 0.07f, (t, n) =>
                Mathf.Exp(-t * 60f) * Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.4f);

            MusicLoop = MakeLoop("MUSIC", 16f, (t, n) =>
            {
                float pad = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.18f
                          + Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.12f
                          + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.08f;
                float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 1f * t)), 8f)
                            * Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.30f;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
                return (pad * swell + pulse) * 0.65f;
            });
        }

        private delegate float SampleFn(float t, float noise);

        private static AudioClip MakeLoop(string name, float seconds, SampleFn fn)
        {
            int samples = Mathf.RoundToInt(seconds * Rate);
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            float[] data = new float[samples];
            var rng = new System.Random(name.GetHashCode() & 0x7fffffff);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble();
                data[i] = Mathf.Clamp(fn(t, noise), -0.98f, 0.98f);
            }
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeOneShot(string name, float seconds, SampleFn fn)
        {
            int samples = Mathf.RoundToInt(seconds * Rate);
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            float[] data = new float[samples];
            var rng = new System.Random(name.GetHashCode() & 0x7fffffff);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)Rate;
                data[i] = Mathf.Clamp(fn(t, (float)rng.NextDouble()), -0.98f, 0.98f);
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
