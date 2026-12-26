#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VelocityX.Core;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// One-shot / repeatable project bootstrap: URP mobile pipeline assets (Low/Medium/High/Ultra),
    /// Android ARM64 + IL2CPP + Vulkan/GLES3 settings, tags/layers, ASTC texture compression,
    /// SRP Batcher, active input handling and EditorBuildSettings scene list.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        private const string PrefKey = "VelocityX.BootstrapVersion";
        private const int CurrentBootstrapVersion = 1;

        static ProjectBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorPrefs.HasKey(PrefKey) || EditorPrefs.GetInt(PrefKey) < CurrentBootstrapVersion)
                    RunFullBootstrap(false);
            };
        }

        [MenuItem("VelocityX/Bootstrap/Run Full Project Setup")]
        public static void RunFullBootstrapMenu() => RunFullBootstrap(true);

        public static void RunFullBootstrap(bool force)
        {
            if (!force && Application.isPlaying) return;
            CreateURPPipelines();
            ConfigureAndroidSettings();
            ConfigureTagsAndLayers();
            ConfigureTextureCompression();
            ConfigureBuildScenes();
            GraphicsSettings.useScriptableRenderPipelineBatching = true;
            Shader.globalMaximumLOD = 300;
            EditorPrefs.SetInt(PrefKey, CurrentBootstrapVersion);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VelocityX.Bootstrap] Project setup complete (URP mobile, ARM64/IL2CPP, ASTC, SRP Batcher).");
        }

        public static void CreateURPPipelines()
        {
            string dir = "Assets/_Project/Settings/Resources/URP";
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                AssetDatabase.Refresh();
            }
            QualityTier[] tiers = { QualityTier.Low, QualityTier.Medium, QualityTier.High, QualityTier.Ultra };
            float[] scales = { 0.75f, 0.9f, 1f, 1.15f };
            int[] shadowDist = { 35, 60, 95, 130 };
            int[] cascades = { 1, 2, 2, 4 };
            bool[] hdr = { false, true, true, true };

            UniversalRenderPipelineAsset assigned = null;
            for (int i = 0; i < tiers.Length; i++)
            {
                string path = $"{dir}/VelocityX_URP_{tiers[i]}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null)
                {
                    var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    renderer.name = "VelocityX_Renderer_" + tiers[i];
                    AssetDatabase.CreateAsset(renderer, $"{dir}/VelocityX_Renderer_{tiers[i]}.asset");
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    asset.name = "VelocityX_URP_" + tiers[i];
                    AssetDatabase.CreateAsset(asset, path);
                }
                SetField(asset, "m_RenderScale", scales[i]);
                SetField(asset, "m_ShadowDistance", shadowDist[i]);
                SetField(asset, "m_ShadowCascadeCount", cascades[i]);
                SetField(asset, "m_SupportsHDR", hdr[i]);
                SetField(asset, "m_MSAA", i <= 1 ? 1 : 2);
                SetField(asset, "m_MainLightShadowsSupported", true);
                SetField(asset, "m_AdditionalLightsRenderingMode", 0);
                SetField(asset, "m_AdditionalLightsShadowResolutionTier", 0);
                EditorUtility.SetDirty(asset);
                if (tiers[i] == QualityTier.High) assigned = asset;
            }
            if (assigned != null)
            {
                GraphicsSettings.defaultRenderPipeline = assigned;
                for (int q = 0; q < QualitySettings.names.Length; q++)
                    QualitySettings.SetQualityLevel(q, false);
                QualitySettings.renderPipeline = assigned;
            }
        }

        private static void SetField(Object target, string property, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) return;
            switch (value)
            {
                case int v: prop.intValue = v; break;
                case float v: prop.floatValue = v; break;
                case bool v: prop.boolValue = v; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "VelocityX Studios";
            PlayerSettings.productName = GameConstants.GameName;
            PlayerSettings.bundleVersion = GameConstants.Version;
            PlayerSettings.defaultScreenOrientation = ScreenOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.activeInputHandler = 2; // Input System + legacy (gyro)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_1);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.useCustomKeystore = false; // CI injects keystore or uses debug signing
        }

        public static void ConfigureTagsAndLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            string[] tags = { GameConstants.TagPlayer, GameConstants.TagVehicle, GameConstants.TagTraffic,
                GameConstants.TagGround, GameConstants.TagRoad, GameConstants.TagCheckpoint,
                GameConstants.TagActivity, GameConstants.TagChunk };
            var tagList = tagManager.FindProperty("tags");
            if (tagList != null)
            {
                for (int i = 0; i < tags.Length; i++)
                {
                    bool found = false;
                    for (int j = 0; j < tagList.arraySize; j++)
                        if (tagList.GetArrayElementAtIndex(j).stringValue == tags[i]) { found = true; break; }
                    if (!found)
                    {
                        tagList.InsertArrayElementAtIndex(tagList.arraySize);
                        tagList.GetArrayElementAtIndex(tagList.arraySize - 1).stringValue = tags[i];
                    }
                }
            }
            string[] layerNames =
            {
                "Ground", "Road", "Vehicle", "Traffic", "Prop", "Trigger", "Fx", "WaterSurface",
                "Chunk", "LOD1", "LOD2", "Sky", "UI2D", "PostFX", "Rain", "Reserved15"
            };
            var layers = tagManager.FindProperty("layers");
            if (layers != null)
            {
                for (int i = 0; i < layerNames.Length; i++)
                {
                    int idx = GameConstants.LayerGround + i;
                    if (idx < layers.arraySize)
                        layers.GetArrayElementAtIndex(idx).stringValue = layerNames[i];
                }
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ConfigureTextureCompression()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture", new[] { "Assets/_Project/Textures" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.mipmapEnabled = true;
                importer.sRGBTexture = true;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.maxTextureSize = 1024;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        public static void ConfigureBuildScenes()
        {
            string[] names =
            {
                GameConstants.SceneBoot, GameConstants.SceneMainMenu, GameConstants.SceneWorldCore,
                GameConstants.SceneChunk01, GameConstants.SceneChunk02, GameConstants.SceneGarage
            };
            var scenes = new EditorBuildSettingsScene[names.Length];
            for (int i = 0; i < names.Length; i++)
                scenes[i] = new EditorBuildSettingsScene(GameConstants.ScenePath(names[i]), true);
            EditorBuildSettings.scenes = scenes;
        }
    }
}
#endif
