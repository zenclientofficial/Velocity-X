using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Races
{
    public enum ActivityType : byte { DangerSign = 0, SpeedTrap = 1, DriftZone = 2 }

    /// <summary>Open-world activity trigger volume with procedural roadside sign/gantry.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ActivityZone : MonoBehaviour
    {
        public string Id = "activity";
        public ActivityType Type;
        public Vector3 Forward = Vector3.forward;
        public float Target;
        public float Radius = 14f;
        public bool IsPlayerInside;
        public float CooldownRemaining;

        public void Configure(string id, ActivityType type, Vector3 position, Vector3 forward,
            float target, float radius, float length)
        {
            Id = id;
            Type = type;
            Target = target;
            Radius = radius;
            Forward = forward.normalized;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(Forward, Vector3.up));
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(radius * 2f, 8f, length);
            col.center = new Vector3(0f, 4f, 0f);
            gameObject.layer = GameConstants.LayerTrigger;
            BuildVisual(radius, length);
        }

        private void BuildVisual(float radius, float length)
        {
            Color accent = Type == ActivityType.DangerSign ? new Color(1f, 0.45f, 0.05f)
                         : (Type == ActivityType.SpeedTrap ? new Color(0.1f, 0.85f, 1f) : new Color(0.85f, 0.15f, 0.9f));
            Material glow = MaterialLibrary.Get("Activity_" + Type, MaterialLibrary.LitShader, accent, 0f, 0.3f, true, 5f);
            float half = radius * 0.85f;
            AddPart("PostL", new Vector3(0.45f, 6.8f, 0.45f), new Vector3(-half, 3.4f, -length * 0.5f), MaterialLibrary.Concrete());
            AddPart("PostR", new Vector3(0.45f, 6.8f, 0.45f), new Vector3(half, 3.4f, -length * 0.5f), MaterialLibrary.Concrete());
            AddPart("Sign", new Vector3(radius * 1.6f, 1.1f, 0.25f), new Vector3(0f, 6.6f, -length * 0.5f), glow);
        }

        private void AddPart(string name, Vector3 size, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = MeshBuilder.CreateBox(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(GameConstants.TagPlayer)) IsPlayerInside = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(GameConstants.TagPlayer)) IsPlayerInside = false;
        }
    }
}
