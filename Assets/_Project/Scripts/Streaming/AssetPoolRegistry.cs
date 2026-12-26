using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Streaming
{
    /// <summary>
    /// Central runtime pool registry for FX, skidmarks, detached wheels and traffic.
    /// Prefabs are synthesized once at boot so APK contains no redundant binary duplicates.
    /// </summary>
    public sealed class AssetPoolRegistry : IService, ServiceLocator.ITickable
    {
        private readonly Transform _root;
        private ObjectPool<PooledFX> _fxPool;
        private ObjectPool<SkidmarkQuad> _skidPool;
        private ObjectPool<DetachedWheel> _wheelPool;
        private ObjectPool<VelocityX.AI.TrafficVehicle> _trafficPool;
        private float _spawnCooldown;

        public int Priority => -30;
        public Transform ServiceRoot => _root;
        public int ActiveFX => _fxPool != null ? _fxPool.ActiveCount : 0;
        public int ActiveSkidmarks => _skidPool != null ? _skidPool.ActiveCount : 0;
        public int ActiveDetachedWheels => _wheelPool != null ? _wheelPool.ActiveCount : 0;

        public AssetPoolRegistry(Transform parent)
        {
            var go = new GameObject("VelocityX_Pools");
            go.transform.SetParent(parent, false);
            _root = go.transform;
        }

        public void Initialize()
        {
            _fxPool = new ObjectPool<PooledFX>(CreatePrefab<PooledFX>("FX_Prefab"), _root, 64, 320);
            _skidPool = new ObjectPool<SkidmarkQuad>(CreatePrefab<SkidmarkQuad>("Skid_Prefab"), _root, 96, 640);
            _wheelPool = new ObjectPool<DetachedWheel>(CreateDetachedWheelVisuals(CreatePrefab<DetachedWheel>("DetachedWheel_Prefab")), _root, 4, 16);
        }

        private DetachedWheel CreateDetachedWheelVisuals(DetachedWheel prefab)
        {
            var mesh = MeshBuilder.CreateWheelMesh(0.35f, 0.26f, 12);
            var mf = prefab.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = prefab.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Tire();
            prefab.SetReleaseCallback(ReleaseDetachedWheel);
            return prefab;
        }

        private static T CreatePrefab<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.SetActive(false);
            return go.AddComponent<T>();
        }

        public void Shutdown()
        {
            _fxPool?.Clear();
            _skidPool?.Clear();
            _wheelPool?.Clear();
            _trafficPool?.Clear();
        }

        public void OnTick(float dt)
        {
            if (_spawnCooldown > 0f) _spawnCooldown -= dt;
        }

        public PooledFX SpawnFX(PooledFX.Kind kind, Vector3 position, Vector3 velocity,
            float life, float size, float growth, Color color, bool gravity = false)
        {
            if (_spawnCooldown > 0f && kind != PooledFX.Kind.Spark) return null;
            var fx = _fxPool?.Acquire(position, Quaternion.identity);
            if (fx == null) return null;
            fx.Pool = _fxPool;
            fx.Configure(kind, position, velocity, life, size, growth, color, gravity);
            return fx;
        }

        public SkidmarkQuad SpawnSkidmark(Vector3 position, Quaternion rotation, float width, float length)
        {
            var s = _skidPool?.Acquire(position, rotation);
            if (s == null) return null;
            s.Pool = _skidPool;
            s.Configure(position, rotation, width, length);
            return s;
        }

        public DetachedWheel AcquireDetachedWheel(Vector3 position, Quaternion rotation)
        {
            var w = _wheelPool?.Acquire(position, rotation);
            if (w != null) w.SetReleaseCallback(ReleaseDetachedWheel);
            return w;
        }

        public void ReleaseDetachedWheel(DetachedWheel wheel) => _wheelPool?.Release(wheel);
        public void ReleaseAllDetachedWheels() => _wheelPool?.ReleaseAll();

        public void RegisterTrafficPool(ObjectPool<VelocityX.AI.TrafficVehicle> pool) => _trafficPool = pool;
        public VelocityX.AI.TrafficVehicle AcquireTraffic(Vector3 pos, Quaternion rot) => _trafficPool?.Acquire(pos, rot);
        public void ReleaseTraffic(VelocityX.AI.TrafficVehicle car) => _trafficPool?.Release(car);
        public int ActiveTraffic => _trafficPool?.ActiveCount ?? 0;

        public string Telemetry()
            => $"Pools FX:{ActiveFX} Skid:{ActiveSkidmarks} Wheels:{ActiveDetachedWheels} Traffic:{ActiveTraffic}";
    }
}
