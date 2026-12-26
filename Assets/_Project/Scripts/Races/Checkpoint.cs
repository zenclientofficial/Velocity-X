using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Races
{
    /// <summary>
    /// Race checkpoint gate with procedural arch, ordered index, direction vector and
    /// trigger-based pass notification.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Checkpoint : MonoBehaviour
    {
        public int Index;
        public int Total;
        public Vector3 GateForward = Vector3.forward;
        public float Width = 16f;
        public bool Passed;
        public string EventId;

        private MeshRenderer _strip;

        public void Configure(int index, int total, Vector3 position, Vector3 forward, float width, string eventId)
        {
            Index = index;
            Total = total;
            Width = width;
            EventId = eventId;
            Passed = false;
            GateForward = forward.normalized;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(GateForward, Vector3.up));
            BuildArch();
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(width + 4f, 7f, 2.5f);
            col.center = new Vector3(0f, 3.5f, 0f);
            gameObject.layer = GameConstants.LayerTrigger;
        }

        private void BuildArch()
        {
            for (int c = transform.childCount - 1; c >= 0; c--)
                Object.Destroy(transform.GetChild(c).gameObject);

            float half = Width * 0.5f;
            AddPart("PillarL", new Vector3(0.55f, 7f, 0.55f), new Vector3(-half, 3.5f, 0f), MaterialLibrary.Concrete());
            AddPart("PillarR", new Vector3(0.55f, 7f, 0.55f), new Vector3(half, 3.5f, 0f), MaterialLibrary.Concrete());
            AddPart("Beam", new Vector3(Width + 1f, 0.7f, 0.6f), new Vector3(0f, 7f, 0f), MaterialLibrary.DarkTrim());
            _strip = AddPart("Glow", new Vector3(Width * 0.9f, 0.22f, 0.7f), new Vector3(0f, 6.55f, 0f),
                MaterialLibrary.Get("CheckpointGlow", MaterialLibrary.LitShader, new Color(0.1f, 0.9f, 1f), 0f, 0.2f, true, 6f));
        }

        private MeshRenderer AddPart(string name, Vector3 size, Vector3 localPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = MeshBuilder.CreateBox(size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return mr;
        }

        public void SetActiveGate(bool isCurrent)
        {
            if (_strip == null) return;
            _strip.sharedMaterial = isCurrent
                ? MaterialLibrary.Get("CheckpointGlow", MaterialLibrary.LitShader, new Color(0.1f, 0.9f, 1f), 0f, 0.2f, true, 8f)
                : MaterialLibrary.Get("CheckpointIdle", MaterialLibrary.LitShader, new Color(0.35f, 0.38f, 0.42f), 0f, 0.4f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Passed || !other.CompareTag(GameConstants.TagPlayer)) return;
            Passed = true;
            EventBus.Publish(new CheckpointPassedEvent { Index = Index, Total = Total, Elapsed = 0f, WrongWay = false });
        }
    }
}
