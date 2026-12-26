using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VelocityX.Core;

namespace VelocityX.Editor
{
    /// <summary>
    /// Automates and validates Unity 6 LTS Stage 0 project setup:
    /// tags, custom physics layers, physics collision matrix, fixed timestep,
    /// Android ARM64/IL2CPP/Vulkan+GLES3 player settings, and URP mobile quality assets.
    /// Safe to run repeatedly (idempotent) via menu or CI batchmode.
    /// </summary>
    public static class ProjectBootstrapValidator
    {
        private const string MenuRoot = "VELOCITY X/Stage 0/";

        [MenuItem(MenuRoot + "Apply All Bootstrap Settings", priority = 1)]
        public static void ApplyAllBootstrapSettings()
        {
            EnsureTagsAndLayers();
            ApplyPhysicsCollisionMatrix();
            ApplyAndroidPlayerSettings();
            EnsureUrpMobileAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VELOCITY X] Stage 0 bootstrap settings applied and saved.");
        }

        [MenuItem(MenuRoot + "Validate Project Configuration", priority = 2)]
        public static bool ValidateProjectConfiguration()
        {
            var issues = new List<string>();

            SerializedObject tagManager = LoadTagManager();
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            var existingTags = new HashSet<string>();
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                existingTags.Add(tagsProp.GetArrayElementAtIndex(i).stringValue);
            }

            foreach (string requiredTag in GameConstants.Tags.RequiredTags)
            {
                if (!existingTags.Contains(requiredTag))
                {
                    issues.Add($"Missing tag: {requiredTag}");
                }
            }

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            foreach ((int index, string name) in GameConstants.Layers.CustomLayers)
            {
                string actual = layersProp.GetArrayElementAtIndex(index).stringValue;
                if (actual != name)
                {
                    issues.Add($"Layer {index} expected '{name}', found '{actual}'");
                }
            }

            foreach ((int layerA, int layerB) in GameConstants.IgnoredCollisionPairs)
            {
                if (!Physics.GetIgnoreLayerCollision(layerA, layerB))
                {
                    issues.Add($"Physics matrix should ignore collision between layers {layerA} and {layerB}");
                }
            }

            if (PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                issues.Add("Android scripting backend must be IL2CPP.");
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                issues.Add("Android target architecture must be ARM64.");
            }

            if (Mathf.Abs(Time.fixedDeltaTime - GameConstants.FixedTimestepSeconds) > 0.0005f)
            {
                issues.Add($"Time.fixedDeltaTime expected {GameConstants.FixedTimestepSeconds:F5}s, found {Time.fixedDeltaTime:F5}s");
            }

            if (issues.Count == 0)
            {
                Debug.Log("[VELOCITY X] Stage 0 validation PASSED with 0 issues.");
                return true;
            }

            Debug.LogError($"[VELOCITY X] Stage 0 validation FAILED ({issues.Count} issues):\n - " + string.Join("\n - ", issues));
            return false;
        }

        public static void EnsureTagsAndLayers()
        {
            SerializedObject tagManager = LoadTagManager();
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            var existingTags = new HashSet<string>();
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                existingTags.Add(tagsProp.GetArrayElementAtIndex(i).stringValue);
            }

            foreach (string requiredTag in GameConstants.Tags.RequiredTags)
            {
                if (existingTags.Contains(requiredTag))
                {
                    continue;
                }

                int insertIdx = tagsProp.arraySize;
                tagsProp.InsertArrayElementAtIndex(insertIdx);
                tagsProp.GetArrayElementAtIndex(insertIdx).stringValue = requiredTag;
            }

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            foreach ((int index, string name) in GameConstants.Layers.CustomLayers)
            {
                if (index < 8 || index >= layersProp.arraySize)
                {
                    Debug.LogError($"[VELOCITY X] Invalid custom layer slot: {index} ({name})");
                    continue;
                }

                SerializedProperty layerElem = layersProp.GetArrayElementAtIndex(index);
                layerElem.stringValue = name;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ApplyPhysicsCollisionMatrix()
        {
            foreach ((int layerA, int layerB) in GameConstants.IgnoredCollisionPairs)
            {
                Physics.IgnoreLayerCollision(layerA, layerB, true);
            }

            // Explicit runtime-friendly physics timing for stable WheelCollider/suspension steps
            Time.fixedDeltaTime = GameConstants.FixedTimestepSeconds;
            Time.maximumDeltaTime = GameConstants.MaxAllowedTimestepSeconds;
            Physics.defaultSolverIterations = 6;
            Physics.defaultSolverVelocityIterations = 2;
            Physics.autoSyncTransforms = false;
            Physics.reuseCollisionCallbacks = true;
        }

        public static void ApplyAndroidPlayerSettings()
        {
            var androidTarget = UnityEditor.Build.NamedBuildTarget.Android;

            PlayerSettings.companyName = "Velocity X Studio";
            PlayerSettings.productName = GameConstants.ProjectName;
            PlayerSettings.bundleVersion = GameConstants.BundleVersion;
            PlayerSettings.SetApplicationIdentifier(androidTarget, GameConstants.ApplicationIdentifier);

            PlayerSettings.SetScriptingBackend(androidTarget, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(androidTarget, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)GameConstants.AndroidMinSdkVersion;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)GameConstants.AndroidTargetSdkVersion;

            // Landscape racing ergonomics
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Vulkan primary, OpenGLES3 fallback for older mid/low-tier Android GPUs
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.MTRendering = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(androidTarget, ManagedStrippingLevel.Minimal);

            // Input System package exclusively
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        public static void EnsureUrpMobileAssets()
        {
            const string settingsDir = "Assets/_Project/Settings";
            if (!AssetDatabase.IsValidFolder(settingsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            }

            CreateOrUpdateUrpAsset($"{settingsDir}/URP_Mobile_Low.asset", 0.75f, 512, 35f, 1, 1, false, false);
            CreateOrUpdateUrpAsset($"{settingsDir}/URP_Mobile_Balanced.asset", 0.90f, 1024, 55f, 2, 2, false, false);
            CreateOrUpdateUrpAsset($"{settingsDir}/URP_Mobile_High.asset", 1.00f, 2048, 85f, 2, 4, true, true);

            var balanced = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{settingsDir}/URP_Mobile_Balanced.asset");
            if (balanced != null)
            {
                GraphicsSettings.defaultRenderPipeline = balanced;
                QualitySettings.renderPipeline = balanced;
            }
        }

        private static void CreateOrUpdateUrpAsset(
            string assetPath,
            float renderScale,
            int shadowResolution,
            float shadowDistance,
            int shadowCascades,
            int msaaSamples,
            bool supportsHdr,
            bool supportsDepthTexture)
        {
            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                    "Assets/_Project/Settings/URP_Mobile_Renderer.asset");
                asset = renderer != null
                    ? UniversalRenderPipelineAsset.Create(renderer)
                    : UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.useSRPBatcher = true;
            asset.renderScale = renderScale;
            asset.supportsHDR = supportsHdr;
            asset.supportsCameraOpaqueTexture = false;
            asset.supportsCameraDepthTexture = supportsDepthTexture;
            asset.msaaSampleCount = msaaSamples;
            asset.mainLightShadowmapResolution = shadowResolution;
            asset.shadowDistance = shadowDistance;
            asset.shadowCascadeCount = shadowCascades;
            asset.maxAdditionalLightsCount = supportsHdr ? 4 : 2;
            EditorUtility.SetDirty(asset);
        }

        private static SerializedObject LoadTagManager()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            return new SerializedObject(assets[0]);
        }
    }
}
