using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VelocityX.World
{
    /// <summary>
    /// Central cached material factory. All generated materials are SRP-Batcher compatible
    /// (same shader + shader keywords, per-material constants or per-instance property blocks).
    /// </summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>(64);
        private static Shader _lit, _carPaint, _road, _decal, _instanced;

        public static Shader LitShader => _lit ??= Shader.Find("Universal Render Pipeline/Lit");
        public static Shader CarPaintShader => _carPaint ??= Shader.Find("VelocityX/CarPaint");
        public static Shader RoadShader => _road ??= Shader.Find("VelocityX/Road");
        public static Shader DecalShader => _decal ??= Shader.Find("VelocityX/SkidDecal");
        public static Shader InstancedShader => _instanced ??= Shader.Find("VelocityX/SimpleLitInstanced");

        public static Material Get(string key, Shader shader, Color color, float metallic = 0f,
            float smoothness = 0.5f, bool emission = false, float emissionStrength = 0f)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            Shader sh = shader != null ? shader : LitShader;
            var mat = new Material(sh) { name = "VX_" + key };
            if (sh.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (sh.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (sh.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (sh.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (sh.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                if (sh.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * Mathf.Max(0.1f, emissionStrength));
            }
            mat.enableInstancing = true;
            Cache[key] = mat;
            return mat;
        }

        public static Material CreateUnique(string name, Shader shader, Color color, float metallic = 0f, float smoothness = 0.5f)
        {
            var mat = new Material(shader != null ? shader : LitShader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            return mat;
        }

        public static Material CarPaint(Color color)
        {
            string key = $"Paint_{color.r:F2}_{color.g:F2}_{color.b:F2}";
            return Get(key, CarPaintShader, color, 0.55f, 0.82f);
        }

        public static Material Tire() => Get("TireBlack", LitShader, new Color(0.055f, 0.058f, 0.065f), 0.02f, 0.16f);
        public static Material Rim() => Get("AlloyRim", LitShader, new Color(0.62f, 0.65f, 0.7f), 0.88f, 0.62f);
        public static Material DarkTrim() => Get("DarkTrim", LitShader, new Color(0.08f, 0.09f, 0.11f), 0.15f, 0.4f);
        public static Material Glass(bool broken = false)
            => Get(broken ? "GlassCracked" : "Glass", LitShader,
                broken ? new Color(0.25f, 0.32f, 0.38f, 0.58f) : new Color(0.16f, 0.25f, 0.34f, 0.42f), 0.1f, 0.95f);
        public static Material Headlight() => Get("Headlight", LitShader, new Color(1f, 0.96f, 0.85f), 0.1f, 0.9f, true, 5f);
        public static Material Taillight(bool braking = false)
            => Get(braking ? "BrakeLight" : "TailLight", LitShader,
                new Color(0.85f, 0.04f, 0.03f), 0.1f, 0.6f, true, braking ? 8f : 2.5f);
        public static Material Road() => Get("Asphalt", RoadShader, new Color(0.14f, 0.145f, 0.155f), 0.02f, 0.35f);
        public static Material LaneMarking() => Get("LaneWhite", LitShader, new Color(0.88f, 0.88f, 0.85f), 0f, 0.35f, true, 0.18f);
        public static Material Concrete() => Get("Concrete", LitShader, new Color(0.42f, 0.43f, 0.44f), 0f, 0.3f);
        public static Material Grass() => Get("Grass", LitShader, new Color(0.19f, 0.32f, 0.14f), 0f, 0.12f);
        public static Material Dirt() => Get("Dirt", LitShader, new Color(0.34f, 0.25f, 0.16f), 0f, 0.1f);
        public static Material SkidDecal() => Get("Skid", DecalShader, new Color(0.03f, 0.03f, 0.035f, 0.72f));
        public static Material Spark() => Get("Spark", LitShader, new Color(1f, 0.72f, 0.25f), 0f, 0.2f, true, 12f);
        public static Material Smoke() => Get("Smoke", LitShader, new Color(0.32f, 0.32f, 0.34f, 0.45f), 0f, 0.1f);
        public static Material Fire() => Get("Fire", LitShader, new Color(1f, 0.38f, 0.05f), 0f, 0.1f, true, 10f);

        public static Material Building(int variant)
        {
            Color[] colors =
            {
                new Color(0.36f, 0.38f, 0.42f), new Color(0.46f, 0.42f, 0.37f),
                new Color(0.28f, 0.32f, 0.38f), new Color(0.52f, 0.50f, 0.47f)
            };
            return Get("Building_" + (variant % 4), LitShader, colors[variant % 4], 0.05f, 0.25f);
        }

        public static Material WindowMaterial(bool lit)
            => Get(lit ? "WindowLit" : "WindowDark", LitShader,
                lit ? new Color(1f, 0.82f, 0.48f) : new Color(0.08f, 0.13f, 0.19f), 0.25f, 0.9f, lit, lit ? 2.2f : 0f);

        public static void ClearCache()
        {
            var list = new List<Material>(Cache.Values);
            Cache.Clear();
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && !list[i].name.StartsWith("VX_")) Object.Destroy(list[i]);
        }
    }
}
