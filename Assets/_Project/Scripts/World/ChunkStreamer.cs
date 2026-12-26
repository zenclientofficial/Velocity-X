using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;
using VelocityX.Streaming;

namespace VelocityX.World
{
    /// <summary>
    /// Grid-based chunk streaming around the player: procedural chunk generation/teardown,
    /// additive scene loading for authored chunks 01/02, draw-distance budgeting from
    /// QualityManager and floating-origin rebasing.
    /// </summary>
    public sealed class ChunkStreamer : IService, ServiceLocator.ITickable
    {
        private readonly RoadGraph _graph;
        private readonly AssetPoolRegistry _pools;
        private readonly QualityManager _quality;
        private readonly ChunkLoader _sceneLoader = new ChunkLoader();
        private readonly Dictionary<long, WorldChunk> _active = new Dictionary<long, WorldChunk>(64);
        private readonly FloatingOrigin _floatingOrigin = new FloatingOrigin();
        private Transform _worldRoot;
        private int _playerCellX = int.MinValue;
        private int _playerCellZ = int.MinValue;
        private float _recheckTimer;
        private bool _worldActive;

        public int Priority => -10;
        public int ActiveChunkCount => _active.Count;
        public FloatingOrigin FloatingOrigin => _floatingOrigin;
        public static ChunkStreamer Instance => ServiceLocator.Get<ChunkStreamer>();

        public ChunkStreamer(RoadGraph graph, AssetPoolRegistry pools, QualityManager quality)
        {
            _graph = graph;
            _pools = pools;
            _quality = quality;
        }

        public void Initialize()
        {
            var go = new GameObject("VelocityX_WorldRoot");
            _worldRoot = go.transform;
        }

        public void Shutdown()
        {
            var list = new List<WorldChunk>(_active.Values);
            for (int i = 0; i < list.Count; i++) Object.Destroy(list[i].gameObject);
            _active.Clear();
        }

        public void SetWorldActive(bool active)
        {
            _worldActive = active;
            if (!active) return;
            _playerCellX = int.MinValue; // force refresh
        }

        public void OnTick(float dt)
        {
            if (!_worldActive) return;
            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player == null) return;

            _floatingOrigin.CheckAndRebase(player.transform.position, _worldRoot);
            _recheckTimer += dt;
            if (_recheckTimer < 0.25f) return;
            _recheckTimer = 0f;

            Vector3 pos = player.transform.position - _floatingOrigin.Offset;
            int cx = Mathf.FloorToInt(pos.x / GameConstants.ChunkSize);
            int cz = Mathf.FloorToInt(pos.z / GameConstants.ChunkSize);
            if (cx == _playerCellX && cz == _playerCellZ) return;
            _playerCellX = cx;
            _playerCellZ = cz;
            RefreshChunks(cx, cz);
        }

        private void RefreshChunks(int cx, int cz)
        {
            int radius = _quality != null && _quality.CurrentTier == QualityTier.Low
                ? GameConstants.ChunkRadius - 1 : GameConstants.ChunkRadius;

            // Unload out-of-range chunks.
            var toRemove = new List<long>(8);
            foreach (var kv in _active)
            {
                int x = unchecked((int)(kv.Key >> 32));
                int z = unchecked((int)(kv.Key & 0xFFFFFFFF));
                int dx = x - cx, dz = z - cz;
                if (dx * dx + dz * dz > radius * radius + 1) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                long key = toRemove[i];
                var chunk = _active[key];
                chunk.OnReleased();
                Object.Destroy(chunk.gameObject);
                _active.Remove(key);
                UnloadAuthoredSceneFor(chunk.CellX, chunk.CellZ);
            }

            // Build missing chunks in range, closest first.
            var needed = new List<ChunkDescriptor>(32);
            for (int dz = -radius; dz <= radius; dz++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dz * dz > radius * radius + 1) continue;
                int x = cx + dx, z = cz + dz;
                long key = Pack(x, z);
                if (_active.ContainsKey(key)) continue;
                needed.Add(new ChunkDescriptor
                {
                    CellX = x,
                    CellZ = z,
                    AdditiveScene = AuthoredSceneFor(x, z)
                });
            }
            needed.Sort((a, b) => a.DistanceSq(cx, cz).CompareTo(b.DistanceSq(cx, cz)));

            int budget = _quality != null && _quality.CurrentTier == QualityTier.Low ? 2 : 4;
            for (int i = 0; i < needed.Count; i++)
            {
                if (i >= budget) break; // spread generation across frames
                CreateChunk(needed[i]);
            }
            if (needed.Count > budget)
                CoroutineRunner.Run(FinishPendingChunks(needed, budget));
        }

        private System.Collections.IEnumerator FinishPendingChunks(List<ChunkDescriptor> pending, int perFrame)
        {
            for (int start = perFrame; start < pending.Count; start += perFrame)
            {
                yield return null;
                int end = Mathf.Min(pending.Count, start + perFrame);
                for (int i = start; i < end; i++)
                    if (!_active.ContainsKey(Pack(pending[i].CellX, pending[i].CellZ)))
                        CreateChunk(pending[i]);
            }
        }

        private void CreateChunk(ChunkDescriptor desc)
        {
            var go = new GameObject(desc.ToString());
            go.transform.SetParent(_worldRoot, false);
            var chunk = go.AddComponent<WorldChunk>();
            chunk.Configure(desc.CellX, desc.CellZ);
            chunk.transform.position = _floatingOrigin.Offset;
            WorldBuilder.BuildChunk(chunk, _graph, _quality != null ? (int)_quality.CurrentTier : 2);
            _active.Add(Pack(desc.CellX, desc.CellZ), chunk);

            if (!string.IsNullOrEmpty(desc.AdditiveScene))
                _sceneLoader.Enqueue(desc.AdditiveScene, desc.CellX, desc.CellZ,
                    desc.DistanceSq(_playerCellX, _playerCellZ));
        }

        private static string AuthoredSceneFor(int cellX, int cellZ)
        {
            if (cellX == 0 && cellZ == 0) return GameConstants.SceneChunk01;
            if (cellX == 1 && cellZ == 0) return GameConstants.SceneChunk02;
            return null;
        }

        private void UnloadAuthoredSceneFor(int cellX, int cellZ)
        {
            string s = AuthoredSceneFor(cellX, cellZ);
            if (!string.IsNullOrEmpty(s))
            {
                _sceneLoader.Cancel(s);
                var flow = SceneFlow.Instance;
                flow?.UnloadAdditive(s);
            }
        }

        private static long Pack(int x, int z) => ((long)(uint)x << 32) | (uint)z;
    }
}
