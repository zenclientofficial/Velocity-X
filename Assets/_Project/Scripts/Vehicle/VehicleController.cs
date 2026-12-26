using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.Streaming;
using VelocityX.World;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Vehicle facade coordinating physics, damage, tire blowout/detach, VFX, audio,
    /// rewind and visual updates. Implements IService so GameLoop ticks all vehicles.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class VehicleController : MonoBehaviour, IService,
        ServiceLocator.ITickable, ServiceLocator.IFixedTickable, ServiceLocator.ILateTickable
    {
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private WheelCollider[] _wheelColliders;
        [SerializeField] private Transform[] _wheelColliderTransforms;

        private VehicleConfig _config;
        private VehiclePhysics _physics;
        private VehicleDamage _damage;
        private TireDamage _tires;
        private VehicleVisual _visual;
        private VehicleVFX _vfx;
        private VehicleAudio _audio;
        private RewindRecorder _rewind;
        private InputState _input;
        private bool _isPlayer;
        private bool _registered;
        private int _lastGear;
        private bool _rewinding;
        private readonly bool[] _detachedFlags = new bool[VehiclePhysics.WheelCount];

        public int Priority => 10;
        public VehicleConfig Config => _config;
        public Rigidbody Rigidbody => _rb;
        public VehiclePhysics Physics => _physics;
        public VehicleDamage Damage => _damage;
        public TireDamage Tires => _tires;
        public VehicleVisual Visual => _visual;
        public VehicleVFX VFX => _vfx;
        public VehicleAudio Audio => _audio;
        public RewindRecorder Rewind => _rewind;
        public WheelCollider[] WheelColliders => _wheelColliders;
        public bool IsPlayer => _isPlayer;
        public float SpeedKmh => _physics != null ? _physics.SpeedKmh : 0f;
        public Vector3 Velocity => _rb != null ? _rb.linearVelocity : Vector3.zero;
        public bool IsRewinding => _rewinding;

        public void AttachParts(Rigidbody rb, WheelCollider[] colliders, Transform[] colliderTransforms)
        {
            _rb = rb;
            _wheelColliders = colliders;
            _wheelColliderTransforms = colliderTransforms;
        }

        public void Initialize(VehicleConfig config, CarOwnedState state, bool isPlayer)
        {
            _config = config;
            _isPlayer = isPlayer;
            gameObject.tag = isPlayer ? GameConstants.TagPlayer : GameConstants.TagVehicle;
            gameObject.layer = GameConstants.LayerVehicle;

            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = config.Mass;
            _rb.linearDamping = 0.06f;
            _rb.angularDamping = 0.22f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.centerOfMass = new Vector3(0f, config.CenterOfMassHeight, 0f);

            var surfaces = ServiceLocator.Get<SurfaceSampler>();
            var pools = ServiceLocator.Get<AssetPoolRegistry>();
            var profile = ConfigCatalog.DamageProfile;
            var settings = ServiceLocator.Get<SaveManager>()?.Settings;

            _visual = new VehicleVisual(transform, config);
            _visual.BindWheelColliderTransforms(_wheelColliderTransforms);
            _tires = new TireDamage(this, config, _wheelColliders, _visual.WheelTransformArray, pools);
            _physics = new VehiclePhysics(this, config, _rb, _wheelColliders, _tires, surfaces);
            _damage = new VehicleDamage(this, config, profile, _visual);
            _vfx = new VehicleVFX(this, config, pools, _visual.WheelTransformArray);
            _audio = new VehicleAudio(gameObject, config, settings);
            _rewind = new RewindRecorder(this);

            if (state != null)
            {
                _physics.ApplyUpgrades(state.Upgrades);
                _visual.ApplyPaint(state.PaintIndex, state.LiveryIndex);
            }

            EventBus.Subscribe<GearShiftEvent>(OnGearShift);
            if (!_registered)
            {
                ServiceLocator.Register(this);
                _registered = true;
            }
        }

        public void SetInput(InputState input)
        {
            _input = input;
            if (_physics != null) _physics.SetInput(input);
        }

        public void ApplyUpgrades(int[] upgrades) => _physics?.ApplyUpgrades(upgrades);
        public void ApplyPaint(int paint, int livery) => _visual?.ApplyPaint(paint, livery);
        public void ApplyAssists() => _physics?.ApplyAssistsFromSettings();
        public void CameraShake(float trauma)
        {
            if (_isPlayer) CameraRig.Active?.AddTrauma(trauma);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (_rb != null)
            {
                _rb.position = position;
                _rb.rotation = rotation;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.WakeUp();
            }
            transform.SetPositionAndRotation(position, rotation);
            _physics?.ResetState();
        }

        public void Repair()
        {
            _damage?.Repair();
            _tires?.Repair();
            _physics?.ResetState();
        }

        public void OnFixedTick(float dt)
        {
            if (_rewind != null && _rewind.IsActive) return;
            _physics.SetInput(_input);
            _physics.OnFixedTick(dt);
            _tires?.OnFixedTick(dt, _physics, ServiceLocator.Get<SurfaceSampler>());
            _rewind?.OnFixedTick(dt);
            _vfx?.OnFixedTick(dt, _physics, ServiceLocator.Get<SurfaceSampler>());
            if (_isPlayer && _lastGear != _physics.Gear)
            {
                _lastGear = _physics.Gear;
            }
        }

        public void OnTick(float dt)
        {
            if (_isPlayer)
            {
                _rewinding = _rewind != null && _rewind.IsActive;
                if (!_rewinding)
                {
                    if (_input.Rewind && _rewind != null && _rewind.BufferedFrames > 3)
                        _rewind.Begin();
                }
                else _rewind.OnTick(dt, _input.Rewind);
            }

            _damage?.OnTick(dt);
            if (!_rewinding)
            {
                _vfx?.OnTick(dt, _physics, ServiceLocator.Get<SurfaceSampler>());
                _audio?.Update(_physics, _damage, _tires, _input, dt);
            }
            else _audio?.Mute(true);

            if (_isPlayer)
            {
                var cam = CameraRig.Active;
                if (cam != null)
                {
                    float speed01 = Mathf.Clamp01(SpeedKmh / 240f);
                    cam.SetDynamicState(speed01, _physics != null && _physics.NitroActive ? 1f : 0f);
                    cam.ApplyLook(_input.LookX, _input.LookY, dt);
                }
                if (_input.CameraCycle) cam?.CycleMode();
                if (_input.Horn) _audio?.PlayHorn();
                if (_input.Reset)
                {
                    ServiceLocator.Get<GarageManager>()?.RespawnPlayer();
                    _rewind?.Stop();
                }
            }
        }

        public void OnLateTick(float dt)
        {
            if (_visual != null && _tires != null)
            {
                for (int i = 0; i < _detachedFlags.Length; i++)
                    _detachedFlags[i] = _tires.States[i] == TireState.Detached;
                _visual.SyncWheels(_wheelColliders, _detachedFlags);
            }
            _visual?.SetBrakeLights(_input.Brake > 0.1f || _input.Handbrake > 0.1f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_damage == null) return;
            float impulse = collision.impulse.magnitude;
            if (impulse < 10f)
                impulse = collision.relativeVelocity.magnitude * Mathf.Min(_rb.mass, collision.rigidbody != null ? collision.rigidbody.mass : _rb.mass) * 0.35f;
            if (impulse < 120f) return;
            Vector3 point = collision.contacts != null && collision.contacts.Length > 0
                ? collision.contacts[0].point : transform.position;
            Vector3 normal = collision.contacts != null && collision.contacts.Length > 0
                ? collision.contacts[0].normal : Vector3.up;
            _damage.QueueImpact(impulse, point, -normal);
            if (impulse > 4500f && _isPlayer) _audio?.PlayHeavyImpact();
        }

        private void OnGearShift(GearShiftEvent e)
        {
            if (_isPlayer && e.To > 0) _audio?.PlayGearShift();
        }

        public void Initialize()
        {
            // No-op: Initialize(VehicleConfig,...) is called by VehicleFactory.
        }

        public void Shutdown()
        {
            EventBus.Unsubscribe<GearShiftEvent>(OnGearShift);
            if (_registered)
            {
                ServiceLocator.Unregister(this);
                _registered = false;
            }
            _audio?.Mute(true);
        }

        private void OnDestroy() => Shutdown();
    }
}
