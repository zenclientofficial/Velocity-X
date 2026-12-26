using UnityEngine;

namespace VelocityX.Core
{
    public enum CameraMode : byte { Chase = 0, FarChase = 1, Hood = 2, Orbit = 3, Photo = 4 }

    /// <summary>
    /// Spring-damped chase camera with speed-based FOV kick, nitro punch, impact trauma
    /// shake, collision-clip avoidance, orbit/photo mode and touch/gamepad look.
    /// Zero allocations in Update.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class CameraRig : MonoBehaviour
    {
        [Header("Chase Tuning")]
        [SerializeField] private Vector3 _chaseOffset = new Vector3(0f, 2.35f, -6.2f);
        [SerializeField] private Vector3 _farChaseOffset = new Vector3(0f, 3.6f, -9.0f);
        [SerializeField] private Vector3 _hoodOffset = new Vector3(0f, 1.18f, 0.75f);
        [SerializeField] private float _positionDamping = 9f;
        [SerializeField] private float _rotationDamping = 7f;
        [SerializeField] private float _baseFov = 64f;
        [SerializeField] private float _maxSpeedFovAdd = 16f;
        [SerializeField] private float _nitroFovAdd = 11f;
        [SerializeField] private float _fovDamping = 5f;
        [SerializeField] private float _shakeDecay = 3.2f;
        [SerializeField] private float _shakeAmplitude = 0.35f;
        [SerializeField] private LayerMask _obstacleMask = 1 << GameConstants.LayerGround | 1 << GameConstants.LayerRoad | 1 << GameConstants.LayerProp;

        private Camera _cam;
        private Transform _target;
        private CameraMode _mode = CameraMode.Chase;
        private Vector3 _currentPos;
        private Quaternion _currentRot;
        private float _currentFov;
        private float _trauma;
        private float _shakeSeed;
        private float _orbitYaw;
        private float _orbitPitch = 0.22f;
        private float _orbitDistance = 8f;
        private float _speed01;
        private float _nitro01;
        private readonly Vector3[] _shakeOffset = new Vector3[1];

        public Camera Camera => _cam;
        public CameraMode Mode => _mode;
        public Vector3 CurrentPosition => _currentPos;
        public static CameraRig Active { get; private set; }

        private void Awake()
        {
            Active = this;
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = gameObject.AddComponent<Camera>();
            _cam.fieldOfView = _baseFov;
            _cam.nearClipPlane = 0.25f;
            _cam.farClipPlane = 900f;
            _cam.allowHDR = true;
            _cam.allowMSAA = false; // URP FXAA/SMAA handles AA on mobile
        }

        public void SetTarget(Transform target, bool snap = true)
        {
            _target = target;
            if (target != null && snap) SnapToTarget();
        }

        public void CycleMode()
        {
            int next = ((int)_mode + 1) % 4;
            SetMode((CameraMode)next);
        }

        public void SetMode(CameraMode mode)
        {
            _mode = mode;
            if (mode == CameraMode.Photo)
            {
                _orbitYaw = _target != null ? _target.eulerAngles.y + 180f : 0f;
                _orbitPitch = 0.25f;
                _orbitDistance = 9f;
            }
            EventBus.Publish(new ToastEvent { Title = "CAMERA", Detail = mode.ToString().ToUpperInvariant(), Duration = 0.9f });
        }

        public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        public void ApplyLook(float lookX, float lookY, float dt)
        {
            if (_mode != CameraMode.Orbit && _mode != CameraMode.Photo) return;
            _orbitYaw += lookX * 0.35f;
            _orbitPitch = Mathf.Clamp(_orbitPitch + lookY * 0.18f, -0.15f, 1.1f);
            _orbitDistance = Mathf.Clamp(_orbitDistance - lookX * 0.01f, 4f, 18f);
        }

        public void SetDynamicState(float speed01, float nitro01)
        {
            _speed01 = Mathf.Clamp01(speed01);
            _nitro01 = Mathf.Clamp01(nitro01);
        }

        public void SnapToTarget()
        {
            if (_target == null) return;
            ComputeDesired(out Vector3 pos, out Quaternion rot);
            _currentPos = pos;
            _currentRot = rot;
            transform.SetPositionAndRotation(pos, rot);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            ComputeDesired(out Vector3 desiredPos, out Quaternion desiredRot);

            // Camera obstacle pull-in to prevent clipping into walls/tunnels.
            Vector3 toCam = desiredPos - _target.position;
            float dist = toCam.magnitude;
            if (dist > 0.01f && Physics.Raycast(_target.position + Vector3.up * 1.2f, toCam / dist, out RaycastHit hit, dist, _obstacleMask, QueryTriggerInteraction.Ignore))
            {
                desiredPos = _target.position + Vector3.up * 1.2f + (toCam / dist) * Mathf.Max(0.6f, hit.distance - 0.35f);
            }

            float posLambda = _mode == CameraMode.Hood ? 30f : _positionDamping;
            float rotLambda = _mode == CameraMode.Hood ? 30f : _rotationDamping;
            _currentPos = Vector3.Lerp(_currentPos, desiredPos, 1f - Mathf.Exp(-posLambda * dt));
            _currentRot = Quaternion.Slerp(_currentRot, desiredRot, 1f - Mathf.Exp(-rotLambda * dt));

            // Trauma-squared shake keeps small bumps subtle and big hits punchy.
            _trauma = Mathf.Max(0f, _trauma - _shakeDecay * dt);
            float shake = _trauma * _trauma * _shakeAmplitude;
            if (shake > 0.0001f)
            {
                _shakeSeed += dt * 41f;
                _shakeOffset[0].Set(
                    (Mathf.PerlinNoise(_shakeSeed, 1.7f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(2.3f, _shakeSeed) - 0.5f) * shake,
                    (Mathf.PerlinNoise(_shakeSeed, 9.1f) - 0.5f) * shake * 0.5f);
                _currentPos += _shakeOffset[0];
            }

            float targetFov = _baseFov + _speed01 * _maxSpeedFovAdd + _nitro01 * _nitroFovAdd;
            _currentFov = Mathf.Lerp(_currentFov, targetFov, 1f - Mathf.Exp(-_fovDamping * dt));
            _cam.fieldOfView = _currentFov;
            transform.SetPositionAndRotation(_currentPos, _currentRot);
        }

        private void ComputeDesired(out Vector3 pos, out Quaternion rot)
        {
            Vector3 fwd = _target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            if (_mode == CameraMode.Orbit || _mode == CameraMode.Photo)
            {
                float yaw = _orbitYaw * MathUtil.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(_orbitPitch),
                                          Mathf.Sin(_orbitPitch) + 0.18f,
                                          Mathf.Cos(yaw) * Mathf.Cos(_orbitPitch));
                pos = _target.position + dir.normalized * _orbitDistance;
                rot = Quaternion.LookRotation((_target.position + Vector3.up * 0.9f - pos).normalized, Vector3.up);
                return;
            }

            Vector3 offset = _mode == CameraMode.Hood ? _hoodOffset
                           : (_mode == CameraMode.FarChase ? _farChaseOffset : _chaseOffset);
            offset.z -= _speed01 * 0.75f;
            offset.y += _speed01 * 0.15f;
            pos = _target.position + _target.rotation * offset;
            Vector3 lookPoint = _target.position + Vector3.up * 1.1f + fwd * (5f + _speed01 * 5f);
            rot = Quaternion.LookRotation((lookPoint - pos).normalized, Vector3.up);
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }
    }
}
