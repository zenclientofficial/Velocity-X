using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Streaming
{
    public struct ChunkDescriptor
    {
        public int CellX;
        public int CellZ;
        public string AdditiveScene;
        public Vector3 Center => new Vector3((CellX + 0.5f) * GameConstants.ChunkSize, 0f, (CellZ + 0.5f) * GameConstants.ChunkSize);
        public int DistanceSq(int x, int z)
        {
            int dx = CellX - x, dz = CellZ - z;
            return dx * dx + dz * dz;
        }
        public override string ToString() => $"Chunk[{CellX},{CellZ}]";
    }

    /// <summary>Container for one streamed world cell; owns renderers, colliders and LODs.</summary>
    public sealed class WorldChunk : MonoBehaviour, IPoolable
    {
        public int CellX { get; private set; }
        public int CellZ { get; private set; }
        public int RendererCount { get; private set; }
        public bool IsActive { get; private set; }
        private Transform _contentRoot;

        public void Configure(int cellX, int cellZ)
        {
            CellX = cellX;
            CellZ = cellZ;
            gameObject.name = $"WorldChunk_{cellX}_{cellZ}";
            gameObject.layer = GameConstants.LayerChunk;
            if (_contentRoot == null)
            {
                var go = new GameObject("Content");
                go.transform.SetParent(transform, false);
                _contentRoot = go.transform;
            }
        }

        public Transform ContentRoot => _contentRoot;

        public void ClearContent()
        {
            if (_contentRoot == null) return;
            for (int i = _contentRoot.childCount - 1; i >= 0; i--)
            {
                var child = _contentRoot.GetChild(i).gameObject;
                var mf = child.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
                Object.Destroy(child);
            }
            RendererCount = 0;
        }

        public void RegisterRenderer() => RendererCount++;

        public void SetActiveState(bool active)
        {
            IsActive = active;
            if (_contentRoot != null) _contentRoot.gameObject.SetActive(active);
        }

        public void OnAcquired() { IsActive = true; }
        public void OnReleased() { ClearContent(); IsActive = false; }
    }
}
