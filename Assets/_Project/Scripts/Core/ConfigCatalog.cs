using System;
using System.Collections.Generic;
using UnityEngine;
using VelocityX.Audio;
using VelocityX.Races;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Core
{
    /// <summary>
    /// Loads all data-driven configs from Resources/ScriptableObjects when built by the
    /// Editor ConfigAssetBuilder, with a JSON fallback in Resources/Config so the game
    /// always boots even before an asset regeneration pass.
    /// </summary>
    public static class ConfigCatalog
    {
        private static bool _loaded;
        private static VehicleConfig[] _cars;
        private static UpgradeConfig[] _upgrades;
        private static DamageProfileConfig _damageProfile;
        private static WeatherPreset[] _weather;
        private static RaceEventConfig[] _events;
        private static SurfaceConfig[] _surfaces;
        private static AudioBankConfig _audioBank;

        public static VehicleConfig[] Cars { get { Ensure(); return _cars; } }
        public static UpgradeConfig[] Upgrades { get { Ensure(); return _upgrades; } }
        public static DamageProfileConfig DamageProfile { get { Ensure(); return _damageProfile; } }
        public static WeatherPreset[] Weather { get { Ensure(); return _weather; } }
        public static RaceEventConfig[] Events { get { Ensure(); return _events; } }
        public static SurfaceConfig[] Surfaces { get { Ensure(); return _surfaces; } }
        public static AudioBankConfig AudioBank { get { Ensure(); return _audioBank; } }

        public static void Preload() => Ensure();

        public static VehicleConfig GetCar(int id)
        {
            var cars = Cars;
            if (cars == null) return null;
            for (int i = 0; i < cars.Length; i++)
                if (cars[i] != null && cars[i].CarId == id) return cars[i];
            return cars.Length > 0 ? cars[0] : null;
        }

        public static UpgradeConfig GetUpgrade(UpgradeType type)
        {
            var ups = Upgrades;
            if (ups == null) return null;
            for (int i = 0; i < ups.Length; i++)
                if (ups[i] != null && ups[i].Type == type) return ups[i];
            return null;
        }

        public static RaceEventConfig GetEvent(string id)
        {
            var evs = Events;
            if (evs == null) return null;
            for (int i = 0; i < evs.Length; i++)
                if (evs[i] != null && evs[i].EventId == id) return evs[i];
            return evs != null && evs.Length > 0 ? evs[0] : null;
        }

        private static void Ensure()
        {
            if (_loaded) return;
            _loaded = true;
            _cars = LoadScriptables<VehicleConfig>("ScriptableObjects/Cars/") ?? LoadJsonList<VehicleConfig>("Config/cars");
            _upgrades = LoadScriptables<UpgradeConfig>("ScriptableObjects/Upgrades/") ?? LoadJsonList<UpgradeConfig>("Config/upgrades");
            _damageProfile = Resources.Load<DamageProfileConfig>("ScriptableObjects/DamageProfile")
                             ?? LoadJsonObject<DamageProfileConfig>("Config/damage");
            _weather = LoadScriptables<WeatherPreset>("ScriptableObjects/Weather/") ?? LoadJsonList<WeatherPreset>("Config/weather");
            _events = LoadScriptables<RaceEventConfig>("ScriptableObjects/Events/") ?? LoadJsonList<RaceEventConfig>("Config/events");
            _surfaces = LoadScriptables<SurfaceConfig>("ScriptableObjects/Surfaces/") ?? LoadJsonList<SurfaceConfig>("Config/surfaces");
            _audioBank = Resources.Load<AudioBankConfig>("ScriptableObjects/AudioBank")
                         ?? LoadJsonObject<AudioBankConfig>("Config/audio");

            if (_damageProfile == null) _damageProfile = ScriptableObject.CreateInstance<DamageProfileConfig>();
            if (_audioBank == null) _audioBank = ScriptableObject.CreateInstance<AudioBankConfig>();
            if (_cars == null || _cars.Length == 0)
                _cars = new[] { CreateFallbackCar() };
            for (int i = 0; i < _cars.Length; i++)
            {
                var c = _cars[i];
                if (c == null) continue;
                // JSON does not serialize AnimationCurve keys reliably; enforce a smooth torque curve.
                c.TorqueCurve = new AnimationCurve(
                    new Keyframe(0f, 0.35f), new Keyframe(0.25f, 0.80f),
                    new Keyframe(0.65f, 1f), new Keyframe(1f, 0.86f));
            }
        }

        private static T[] LoadScriptables<T>(string folder) where T : ScriptableObject
        {
            T[] found = Resources.LoadAll<T>(folder);
            return found != null && found.Length > 0 ? found : null;
        }

        private static T[] LoadJsonList<T>(string resourcePath) where T : ScriptableObject
        {
            var ta = Resources.Load<TextAsset>(resourcePath);
            if (ta == null || string.IsNullOrEmpty(ta.text)) return null;
            List<string> items = SplitJsonArray(ta.text);
            if (items == null || items.Count == 0) return null;
            T[] result = new T[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                result[i] = ScriptableObject.CreateInstance<T>();
                JsonUtility.FromJsonOverwrite(items[i], result[i]);
                result[i].name = typeof(T).Name + "_" + i;
            }
            return result;
        }

        private static T LoadJsonObject<T>(string resourcePath) where T : ScriptableObject
        {
            var ta = Resources.Load<TextAsset>(resourcePath);
            if (ta == null || string.IsNullOrEmpty(ta.text)) return null;
            T result = ScriptableObject.CreateInstance<T>();
            JsonUtility.FromJsonOverwrite(ta.text, result);
            result.name = typeof(T).Name;
            return result;
        }

        /// <summary>Splits a JSON array of objects into individual object strings (no external JSON lib).</summary>
        private static List<string> SplitJsonArray(string text)
        {
            var items = new List<string>();
            int start = text.IndexOf('[');
            if (start < 0) return items;
            int depth = 0;
            bool inString = false;
            int objStart = -1;
            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"' && (i == 0 || text[i - 1] != '\\')) inString = !inString;
                if (inString) continue;
                if (c == '{')
                {
                    if (depth == 0) objStart = i;
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && objStart >= 0)
                    {
                        items.Add(text.Substring(objStart, i - objStart + 1));
                        objStart = -1;
                    }
                }
            }
            return items;
        }

        private static VehicleConfig CreateFallbackCar()
        {
            var c = ScriptableObject.CreateInstance<VehicleConfig>();
            c.name = "FallbackCar";
            c.CarId = 0;
            c.DisplayName = "Velocity GT";
            return c;
        }
    }
}
