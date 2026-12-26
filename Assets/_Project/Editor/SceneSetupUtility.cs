using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VelocityX.Core;

namespace VelocityX.Editor
{
    /// <summary>
    /// Generates the Stage 0 scene skeleton (Boot, MainMenu, World_Core, World_Chunk_01,
    /// World_Chunk_02, Garage) and registers them in Build Settings in the exact load order.
    /// </summary>
    public static class SceneSetupUtility
    {
        private const string MenuPath = "VELOCITY X/Stage 0/Generate Scene Skeleton";

        [MenuItem(MenuPath, priority = 10)]
        public static void GenerateSceneSkeleton()
        {
            EnsureFolderHierarchy();

            var buildScenes = new List<EditorBuildSettingsScene>();

            foreach (string scenePath in GameConstants.Scenes.BuildOrder)
            {
                if (!File.Exists(scenePath))
                {
                    CreateEmptyConfiguredScene(scenePath);
                }

                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[VELOCITY X] Registered {buildScenes.Count} scenes in Build Settings.");
        }

        private static void CreateEmptyConfiguredScene(string scenePath)
        {
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            switch (sceneName)
            {
                case GameConstants.Scenes.Boot:
                    var bootstrapRoot = new GameObject("[BootSystems]");
                    bootstrapRoot.AddComponent<FrameBudgetMonitor>();
                    break;

                case GameConstants.Scenes.WorldCore:
                    var lighting = new GameObject("Directional Light (Sun)");
                    var lightComp = lighting.AddComponent<Light>();
                    lightComp.type = LightType.Directional;
                    lightComp.intensity = 1.25f;
                    lightComp.shadows = LightShadows.Hard;
                    lighting.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                    break;

                case GameConstants.Scenes.WorldChunk01:
                case GameConstants.Scenes.WorldChunk02:
                    var chunkRoot = new GameObject(sceneName);
                    chunkRoot.tag = GameConstants.Tags.WorldChunkRoot;
                    break;

                default:
                    var camGo = new GameObject("Main Camera");
                    camGo.tag = "MainCamera";
                    var cam = camGo.AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
                    break;
            }

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void EnsureFolderHierarchy()
        {
            string[] folders =
            {
                "Assets/_Project/Scenes",
                "Assets/_Project/Prefabs/Vehicles",
                "Assets/_Project/Prefabs/TrackProps",
                "Assets/_Project/Prefabs/Checkpoints",
                "Assets/_Project/Prefabs/Traffic",
                "Assets/_Project/Prefabs/FX",
                "Assets/_Project/Prefabs/UI",
                "Assets/_Project/Materials",
                "Assets/_Project/Textures",
                "Assets/_Project/ScriptableObjects/Cars",
                "Assets/_Project/ScriptableObjects/Tuning",
                "Assets/_Project/ScriptableObjects/Upgrades",
                "Assets/_Project/ScriptableObjects/Races",
                "Assets/_Project/ScriptableObjects/Audio",
                "Assets/_Project/UI",
                "Assets/_Project/Audio"
            };

            foreach (string folder in folders)
            {
                EnsureFolder(folder);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
