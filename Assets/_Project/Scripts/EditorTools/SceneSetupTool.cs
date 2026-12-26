#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VelocityX.Core;
using VelocityX.World;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// Rebuilds all six project scenes deterministically with correct root hosts,
    /// camera rigs, lights, world runtime and physics settings.
    /// </summary>
    public static class SceneSetupTool
    {
        [MenuItem("VelocityX/Rebuild All Scenes")]
        public static void RebuildAll()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            BuildBoot();
            BuildMainMenu();
            BuildWorldCore();
            BuildChunk(GameConstants.SceneChunk01, new Vector3(80f, 0f, 80f));
            BuildChunk(GameConstants.SceneChunk02, new Vector3(240f, 0f, 80f));
            BuildGarage();
            ProjectBootstrap.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[VelocityX.Scenes] All 6 scenes rebuilt.");
        }

        private static Scene NewScene(string name)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            return scene;
        }

        private static void AddCommonBootstrap(bool includeLoop)
        {
            if (includeLoop)
            {
                var loop = new GameObject("VelocityX_GameLoop");
                loop.AddComponent<GameLoop>();
            }
        }

        private static void Save(Scene scene, string name)
        {
            EditorSceneManager.SaveScene(scene, GameConstants.ScenePath(name));
        }

        private static void BuildBoot()
        {
            var s = NewScene(GameConstants.SceneBoot);
            AddCommonBootstrap(true);
            Save(s, GameConstants.SceneBoot);
        }

        private static void BuildMainMenu()
        {
            var s = NewScene(GameConstants.SceneMainMenu);
            AddCommonBootstrap(true);
            AddCamera(new Vector3(0f, 4f, -12f), Quaternion.Euler(8f, 0f, 0f));
            AddSun();
            Save(s, GameConstants.SceneMainMenu);
        }

        private static void BuildWorldCore()
        {
            var s = NewScene(GameConstants.SceneWorldCore);
            AddCommonBootstrap(true);
            var rig = AddCamera(new Vector3(0f, 4f, -10f), Quaternion.identity).gameObject.AddComponent<CameraRig>();
            var sunGo = new GameObject("VelocityX_Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sunGo.AddComponent<DayNightCycle>();
            var world = new GameObject("VelocityX_WorldRuntime");
            var rt = world.AddComponent<WorldRuntime>();
            // Serialize references via editor reflection-free serialized properties.
            var so = new SerializedObject(rt);
            so.FindProperty("_cameraRig").objectReferenceValue = rig;
            so.FindProperty("_dayNightCycle").objectReferenceValue = sunGo.GetComponent<DayNightCycle>();
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(s, GameConstants.SceneWorldCore);
        }

        private static void BuildChunk(string name, Vector3 offset)
        {
            var s = NewScene(name);
            var go = new GameObject("AuthoredChunk_" + name);
            go.transform.position = offset;
            // Authored landmark props / decorative structures are attached under this root.
            var marker = new GameObject("ChunkOrigin");
            marker.transform.SetParent(go.transform, false);
            Save(s, name);
        }

        private static void BuildGarage()
        {
            var s = NewScene(GameConstants.SceneGarage);
            AddCommonBootstrap(true);
            var rig = AddCamera(new Vector3(6f, 2.8f, -7f), Quaternion.Euler(10f, -35f, 0f)).gameObject.AddComponent<CameraRig>();
            AddSun();
            var preview = new GameObject("VelocityX_GaragePreview");
            var rt = preview.AddComponent<WorldRuntime>();
            var so = new SerializedObject(rt);
            so.FindProperty("_isGaragePreview").boolValue = true;
            so.FindProperty("_cameraRig").objectReferenceValue = rig;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(s, GameConstants.SceneGarage);
        }

        private static Camera AddCamera(Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("VelocityX_Camera");
            go.transform.SetPositionAndRotation(pos, rot);
            var cam = go.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 64f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.Skybox;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static Light AddSun()
        {
            var go = new GameObject("VelocityX_Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            go.transform.rotation = Quaternion.Euler(50f, 35f, 0f);
            go.AddComponent<DayNightCycle>();
            return light;
        }
    }
}
#endif
