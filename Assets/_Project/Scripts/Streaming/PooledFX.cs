using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Streaming
{
    /// <summary>Lightweight pooled particle/skid/decal primitive with zero per-frame allocations.</summary>
    public sealed class PooledFX : MonoBehaviour, IPoolable
    {
        public enum Kind : byte { Smoke = 0, Spark = 1, Dust = 2, Fire = 3, Nitro = 4, Blowout = 5, Debris = 6 }

        private MeshRenderer _mr;
        private Vector3 _velocity;
        private float _age, _life, _size, _growth;
        private bool _gravity;
        private bool _active;

        private void Awake()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            if (mf.sharedMesh == null) mf.sharedMesh = MeshBuilder.CreateBox(Vector3.one);
            _mr = GetComponent<MeshRenderer>();
            if (_mr == null) _mr = gameObject.AddComponent<MeshRenderer>();
            gameObject.layer = GameConstants.LayerFx;
        }

        public void Configure(Kind kind, Vector3 position, Vector3 velocity, float life,
            float size, float growth, Color color, bool gravity)
        {
            if (_mr == null) Awake();
            transform.SetPositionAndRotation(position, Quaternion.identity);
            _velocity = velocity;
            _life = life;
            _age = 0f;
            _size = size;
            _growth = growth;
            _gravity = gravity;
            _active = true;
            _mr.sharedMaterial = MaterialFor(kind, color);
            transform.localScale = Vector3.one * size;
        }

        private void Update()
        {
            if (!_active) return;
            _age += Time.deltaTime;
            if (_age >= _life)
            {
                _active = false;
                Pool?.Release(this);
                return;
            }
            if (_gravity) _velocity.y += GameConstants.Gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            float t = _age / _life;
            float scale = _size * (1f + _growth * t) * (1f - Mathf.SmoothStep(0.65f, 1f, t));
            transform.localScale = Vector3.one * Mathf.Max(0.001f, scale);
        }

        public ObjectPool<PooledFX> Pool { get; set; }

        public void OnAcquired() { _active = true; _age = 0f; }
        public void OnReleased()
        {
            _active = false;
            _velocity = Vector3.zero;
        }

        private static Material MaterialFor(Kind kind, Color color)
        {
            switch (kind)
            {
                case Kind.Spark: return MaterialLibrary.Spark();
                case Kind.Fire: return MaterialLibrary.Fire();
                case Kind.Nitro: return MaterialLibrary.Get("NitroFx", MaterialLibrary.LitShader, new Color(0.25f, 0.7f, 1f), 0f, 0.2f, true, 10f);
                case Kind.Smoke: return MaterialLibrary.Smoke();
                case Kind.Dust: return MaterialLibrary.Get("Dust", MaterialLibrary.LitShader, new Color(0.55f, 0.45f, 0.33f, 0.5f), 0f, 0.1f);
                case Kind.Blowout: return MaterialLibrary.Smoke();
                default: return MaterialLibrary.DarkTrim();
            }
        }
    }

    public sealed class SkidmarkQuad : MonoBehaviour, IPoolable
    {
        private MeshRenderer _mr;
        private float _age;
        private const float Lifetime = 28f;
        public ObjectPool<SkidmarkQuad> Pool { get; set; }

        private void Awake()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            if (mf.sharedMesh == null) mf.sharedMesh = MeshBuilder.CreateBox(new Vector3(1f, 0.012f, 1f));
            _mr = GetComponent<MeshRenderer>();
            if (_mr == null) _mr = gameObject.AddComponent<MeshRenderer>();
            gameObject.layer = GameConstants.LayerFx;
        }

        public void Configure(Vector3 position, Quaternion rotation, float width, float length)
        {
            if (_mr == null) Awake();
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = new Vector3(width, 1f, length);
            _mr.sharedMaterial = MaterialLibrary.SkidDecal();
            _age = 0f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > Lifetime) Pool?.Release(this);
        }

        public void OnAcquired() { _age = 0f; }
        public void OnReleased() { }
    }
}
