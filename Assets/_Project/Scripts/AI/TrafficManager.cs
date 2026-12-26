using UnityEngine;
using VelocityX.Core;
using VelocityX.Streaming;
using VelocityX.World;

namespace VelocityX.AI
{
    /// <summary>
    /// Pooled ambient traffic density manager. Spawns/despawns cars along road segments
    /// near the player, provides forward-block queries for AI braking/overtaking and
    /// supports floating-origin shifts.
    /// </summary>
    public sealed class TrafficManager : IService, ServiceLocator.ITickable
    {
        private readonly RoadGraph _graph;
        private readonly AssetPoolRegistry _pools;
        private readonly SurfaceSampler _surfaces;
        private readonly QualityManager _quality;
        private readonly TrafficVehicle[] _active = new TrafficVehicle[48];
        private int _count;
        private ObjectPool<TrafficVehicle> _pool;
        private float _spawnTimer;
        private bool _worldActive;

        public int Priority => -5;
        public int ActiveCount => _count;
        public bool IsActive => _worldActive;

        public TrafficManager(RoadGraph graph, AssetPoolRegistry pools, SurfaceSampler surfaces, QualityManager quality)
        {
            _graph = graph;
            _pools = pools;
            _surfaces = surfaces;
            _quality = quality;
        }

        public void Initialize()
        {
            var go = new GameObject("TrafficVehicle_Prefab");
            go.SetActive(false);
            var comp = go.AddComponent<TrafficVehicle>();
            _pool = new ObjectPool<TrafficVehicle>(comp, _pools.ServiceRoot, 8, 48);
            _pools.RegisterTrafficPool(_pool);
        }

        public void Shutdown()
        {
            for (int i = 0; i < _count; i++) _pool?.Release(_active[i]);
            _count = 0;
        }

        public void SetWorldActive(bool active) => _worldActive = active;

        public void OnTick(float dt)
        {
            if (!_worldActive || _pool == null) return;
            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player == null) return;
            Vector3 pos = player.transform.position;

            // Despawn distant traffic.
            for (int i = _count - 1; i >= 0; i--)
            {
                var car = _active[i];
                if (car == null || Vector3.Distance(car.Position, pos) > 260f)
                {
                    _pool.Release(car);
                    _active[i] = _active[_count - 1];
                    _count--;
                }
                else car.OnTick(dt, pos, this);
            }

            int target = TargetCount();
            _spawnTimer += dt;
            if (_spawnTimer < 0.35f || _count >= target) return;
            _spawnTimer = 0f;
            TrySpawnNear(pos);
        }

        private int TargetCount()
        {
            if (_quality == null) return 18;
            switch (_quality.CurrentTier)
            {
                case QualityTier.Low: return 8;
                case QualityTier.Medium: return 16;
                default: return 26;
            }
        }

        private void TrySpawnNear(Vector3 playerPos)
        {
            RoadSample nearest = _graph.FindNearest(playerPos, out _);
            int seg = nearest.SegmentIndex;
            int span = 3;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                int s = MathUtil.ClampInt(seg + Random.Range(-span, span + 1), 0, _graph.SegmentCount - 1);
                float t = Random.value;
                int lanes = _graph.Segments[s].Lanes;
                int lane = Random.Range(0, lanes);
                float dir = lanes >= 4 ? (lane < lanes / 2 ? 1f : -1f) : 1f;
                Vector3 candidate = _graph.GetLanePoint(s, t, lane);
                if (Vector3.Distance(candidate, playerPos) < 32f || Vector3.Distance(candidate, playerPos) > 230f)
                    continue;
                if (BlockedDistance(candidate, _graph.SampleSegment(s, t).Forward * dir, 14f, null) < 14f)
                    continue;

                var car = _pool.Acquire(candidate, Quaternion.identity);
                if (car == null) return;
                car.Pool = _pool;
                car.Configure(_graph, s, t, lane, dir, _graph.Segments[s].SpeedLimit);
                if (_count < _active.Length) _active[_count++] = car;
                else _pool.Release(car);
                return;
            }
        }

        /// <summary>Distance to nearest traffic car ahead along forward, or range if clear.</summary>
        public float BlockedDistance(Vector3 origin, Vector3 forward, float range, TrafficVehicle ignore)
        {
            float best = range;
            for (int i = 0; i < _count; i++)
            {
                var car = _active[i];
                if (car == null || car == ignore) continue;
                Vector3 to = car.Position - origin;
                float along = Vector3.Dot(to, forward);
                if (along < 0f || along >= best) continue;
                Vector3 lateral = to - forward * along;
                if (lateral.sqrMagnitude < 3.2f * 3.2f) best = along;
            }
            return best;
        }

        public int GetPositions(Vector3[] buffer)
        {
            int n = 0;
            for (int i = 0; i < _count && n < buffer.Length; i++)
                if (_active[i] != null) buffer[n++] = _active[i].Position;
            return n;
        }

        public void ApplyOriginShift(Vector3 delta)
        {
            for (int i = 0; i < _count; i++)
                if (_active[i] != null) _active[i].transform.position += delta;
        }
    }
}
