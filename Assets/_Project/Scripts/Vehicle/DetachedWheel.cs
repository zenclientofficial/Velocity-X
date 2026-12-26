using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Pooled rigidbody wheel physically ejected on extreme impacts. Auto-recycles after
    /// settling or timeout so there is no runtime allocation or leak.
    /// </summary>
    public sealed class DetachedWheel : MonoBehaviour, IPoolable
    {
        [SerializeField] private float _lifetime = 14f;
        private Rigidbody _rb;
        private float _age;
        private bool _returned;
        private System.Action<DetachedWheel> _releaseCallback;

        public void SetReleaseCallback(System.Action<DetachedWheel> callback) => _releaseCallback = callback;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 22f;
            _rb.linearDamping = 0.35f;
            _rb.angularDamping = 0.45f;
            _rb.sleepThreshold = 0.15f;
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<SphereCollider>();
                col.radius = 0.35f;
            }
            gameObject.layer = GameConstants.LayerFx;
        }

        public void Launch(Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity)
        {
            transform.SetPositionAndRotation(position, rotation);
            _rb.position = position;
            _rb.rotation = rotation;
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = angularVelocity;
            _rb.WakeUp();
            _age = 0f;
            _returned = false;
        }

        private void FixedUpdate()
        {
            if (!gameObject.activeSelf || _returned) return;
            _age += Time.fixedDeltaTime;
            if (_age > _lifetime || (_age > 3f && _rb.IsSleeping()))
            {
                _returned = true;
                _releaseCallback?.Invoke(this);
            }
        }

        public void OnAcquired() { _age = 0f; _returned = false; }
        public void OnReleased()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.Sleep();
            }
        }
    }
}
