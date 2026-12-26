#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using VelocityX.Core;
using VelocityX.Races;
using VelocityX.Save;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// Headless EditMode validation suite executed during CI and by AndroidBuildScript.
    /// Covers config integrity, deterministic world generation, physics/economy invariants,
    /// scene presence, shader presence and mobile settings.
    /// </summary>
    public static class ValidationSuite
    {
        [MenuItem("VelocityX/Run Validation Suite")]
        public static bool RunMenu() => RunAll();

        public static bool RunAll()
        {
            bool ok = true;
            ok &= Check("Config: 4 playable cars", ConfigCatalog.Cars != null && ConfigCatalog.Cars.Length >= 4);
            ok &= Check("Config: 4 upgrade categories", ConfigCatalog.Upgrades != null && ConfigCatalog.Upgrades.Length >= 4);
            ok &= Check("Config: 5 weather presets", ConfigCatalog.Weather != null && ConfigCatalog.Weather.Length >= 5);
            ok &= Check("Config: >= 6 race events", ConfigCatalog.Events != null && ConfigCatalog.Events.Length >= 6);
            ok &= Check("Config: damage profile", ConfigCatalog.DamageProfile != null);
            ok &= Check("Config: audio bank", ConfigCatalog.AudioBank != null);

            if (ConfigCatalog.Cars != null)
            {
                for (int i = 0; i < ConfigCatalog.Cars.Length; i++)
                {
                    var c = ConfigCatalog.Cars[i];
                    ok &= Check($"Car {i} mass/radius/gears valid",
                        c != null && c.Mass > 500f && c.WheelRadius > 0.2f && c.WheelRadius < 0.6f
                        && c.GearRatios != null && c.GearRatios.Length >= 5 && c.PeakTorque > 100f
                        && c.EstimatedTopSpeedKmh > 100f && c.WheelDetachThreshold > c.TireBlowoutThreshold
                        && c.TireBlowoutThreshold > c.TirePunctureThreshold);
                }
            }

            // Determinism check.
            var g1 = new RoadGraph(GameConstants.WorldSeed);
            var g2 = new RoadGraph(GameConstants.WorldSeed);
            bool deterministic = g1.SegmentCount == g2.SegmentCount && g1.SegmentCount >= 15;
            for (int s = 0; s < Mathf.Min(5, g1.SegmentCount) && deterministic; s++)
                deterministic &= Vector3.Distance(g1.SampleSegment(s, 0.37f).Position,
                                                  g2.SampleSegment(s, 0.37f).Position) < 0.001f;
            ok &= Check("RoadGraph deterministic layout", deterministic);
            ok &= Check("RoadGraph has ramp & highway", HasSpecialSegments(g1));

            // Economy invariants.
            int prev = 0;
            bool monotonic = true;
            for (int xp = 0; xp <= 200000; xp += 2500)
            {
                int lvl = EconomySystem.LevelFromXP(xp);
                if (lvl < prev) monotonic = false;
                prev = lvl;
            }
            ok &= Check("Economy level curve monotonic", monotonic && EconomySystem.LevelFromXP(0) == 1);

            // Scene & shader presence.
            string[] scenes = { GameConstants.SceneBoot, GameConstants.SceneMainMenu, GameConstants.SceneWorldCore,
                GameConstants.SceneChunk01, GameConstants.SceneChunk02, GameConstants.SceneGarage };
            for (int i = 0; i < scenes.Length; i++)
                ok &= Check($"Scene {scenes[i]} exists", File.Exists(GameConstants.ScenePath(scenes[i])));

            string[] shaders = { "VelocityX_CarPaint.shader", "VelocityX_Road.shader",
                "VelocityX_SkidDecal.shader", "VelocityX_SimpleLitInstanced.shader" };
            for (int i = 0; i < shaders.Length; i++)
                ok &= Check($"Shader {shaders[i]}", File.Exists("Assets/_Project/Shaders/" + shaders[i]));

            ok &= Check("URP pipelines present",
                File.Exists("Assets/_Project/Settings/Resources/URP/VelocityX_URP_Low.asset")
                || AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(
                    "Assets/_Project/Settings/Resources/URP/VelocityX_URP_High.asset") != null);

            ok &= Check("Android ARM64 + IL2CPP",
                PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64
                && PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP);

            Debug.Log(ok ? "[VX Validate] ALL VALIDATION CHECKS PASSED" : "[VX Validate] VALIDATION FAILED");
            return ok;
        }

        private static bool HasSpecialSegments(RoadGraph g)
        {
            bool ramp = false, highway = false;
            for (int i = 0; i < g.Segments.Count; i++)
            {
                if (g.Segments[i].IsRamp) ramp = true;
                if (g.Segments[i].Zone == ZoneId.Highway) highway = true;
            }
            return ramp && highway;
        }

        private static bool Check(string label, bool passed)
        {
            if (!passed) Debug.LogError("[VX Validate] FAIL: " + label);
            return passed;
        }
    }
}
#endif
