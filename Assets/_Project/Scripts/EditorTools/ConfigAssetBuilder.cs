#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VelocityX.Audio;
using VelocityX.Races;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// Converts authoritative JSON configs in Assets/_Project/Config into real
    /// ScriptableObject assets in Resources/ScriptableObjects for Android builds.
    /// </summary>
    public static class ConfigAssetBuilder
    {
        private const string Src = "Assets/_Project/Config";
        private const string Dst = "Assets/_Project/Resources/ScriptableObjects";

        [MenuItem("VelocityX/Rebuild Config ScriptableObjects")]
        public static void BuildAll()
        {
            EnsureFolder(Dst);
            BuildList<VehicleConfig>("cars.json", "Cars");
            BuildList<UpgradeConfig>("upgrades.json", "Upgrades");
            BuildList<WeatherPreset>("weather.json", "Weather");
            BuildList<RaceEventConfig>("events.json", "Events");
            BuildList<SurfaceConfig>("surfaces.json", "Surfaces");
            BuildSingle<DamageProfileConfig>("damage.json", "DamageProfile");
            BuildSingle<AudioBankConfig>("audio.json", "AudioBank");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VelocityX.Config] ScriptableObject assets rebuilt from JSON.");
        }

        private static void BuildList<T>(string fileName, string subFolder) where T : ScriptableObject
        {
            string text = Read(fileName);
            if (string.IsNullOrEmpty(text)) return;
            string folder = Dst + "/" + subFolder;
            EnsureFolder(folder);
            List<string> objects = SplitObjects(text);
            for (int i = 0; i < objects.Count; i++)
            {
                T asset = ScriptableObject.CreateInstance<T>();
                JsonUtility.FromJsonOverwrite(objects[i], asset);
                asset.name = typeof(T).Name + "_" + i.ToString("00");
                string path = $"{folder}/{asset.name}.asset";
                if (AssetDatabase.LoadAssetAtPath<T>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(asset, path);
            }
        }

        private static void BuildSingle<T>(string fileName, string assetName) where T : ScriptableObject
        {
            string text = Read(fileName);
            if (string.IsNullOrEmpty(text)) return;
            T asset = ScriptableObject.CreateInstance<T>();
            JsonUtility.FromJsonOverwrite(text, asset);
            asset.name = assetName;
            string path = $"{Dst}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static string Read(string fileName)
        {
            string path = $"{Src}/{fileName}";
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            }
        }

        private static List<string> SplitObjects(string json)
        {
            var list = new List<string>();
            int start = json.IndexOf('[');
            if (start < 0) return list;
            int depth = 0, objStart = -1;
            bool inStr = false;
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"' && (i == 0 || json[i - 1] != '\\')) inStr = !inStr;
                if (inStr) continue;
                if (c == '{') { if (depth == 0) objStart = i; depth++; }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && objStart >= 0) { list.Add(json.Substring(objStart, i - objStart + 1)); objStart = -1; }
                }
            }
            return list;
        }
    }
}
#endif
