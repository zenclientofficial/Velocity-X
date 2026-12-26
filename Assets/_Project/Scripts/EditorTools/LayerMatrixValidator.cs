#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// Validates tags, layers and the runtime collision matrix required by vehicle
    /// physics, traffic, FX and trigger systems. Callable from CI batchmode.
    /// </summary>
    public static class LayerMatrixValidator
    {
        [MenuItem("VelocityX/Validate Layer & Physics Matrix")]
        public static bool Validate()
        {
            bool ok = true;
            string[] tags = { GameConstants.TagPlayer, GameConstants.TagVehicle, GameConstants.TagTraffic,
                GameConstants.TagGround, GameConstants.TagRoad, GameConstants.TagCheckpoint,
                GameConstants.TagActivity, GameConstants.TagChunk };
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagList = so.FindProperty("tags");
            if (tagList == null)
            {
                Debug.LogError("[VX Validate] Could not find 'tags' property in TagManager.asset");
                return false;
            }
            for (int i = 0; i < tags.Length; i++)
            {
                bool found = false;
                for (int j = 0; j < tagList.arraySize; j++)
                    if (tagList.GetArrayElementAtIndex(j).stringValue == tags[i]) { found = true; break; }
                if (!found) { Debug.LogError($"[VX Validate] Missing tag: {tags[i]}"); ok = false; }
            }

            string[] layers = { "Ground", "Road", "Vehicle", "Traffic", "Prop", "Trigger", "Fx", "Water", "Chunk" };
            for (int i = 0; i < layers.Length; i++)
                if (LayerMask.NameToLayer(layers[i]) < 0) { Debug.LogError($"[VX Validate] Missing layer: {layers[i]}"); ok = false; }

            // Runtime collision matrix verification (applied by GameLoop on boot).
            int[] fxIgnore = { GameConstants.LayerVehicle, GameConstants.LayerTraffic, GameConstants.LayerProp,
                GameConstants.LayerTrigger, GameConstants.LayerFx, GameConstants.LayerGround, GameConstants.LayerRoad };
            for (int i = 0; i < fxIgnore.Length; i++)
                if (!Physics.GetIgnoreLayerCollision(GameConstants.LayerFx, fxIgnore[i]))
                {
                    Debug.LogWarning($"[VX Validate] FX should ignore layer {fxIgnore[i]}");
                }

            if (Physics.GetIgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerRoad))
            { Debug.LogError("[VX Validate] Vehicle must collide with Road"); ok = false; }
            if (Physics.GetIgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerGround))
            { Debug.LogError("[VX Validate] Vehicle must collide with Ground"); ok = false; }
            if (Physics.GetIgnoreLayerCollision(GameConstants.LayerVehicle, GameConstants.LayerVehicle) == false)
            { Debug.LogWarning("[VX Validate] Vehicle-Vehicle collision enabled (player/traffic impacts)"); }

            Debug.Log(ok ? "[VX Validate] Layer & physics matrix OK" : "[VX Validate] Layer & physics matrix FAILED");
            return ok;
        }
    }
}
#endif
