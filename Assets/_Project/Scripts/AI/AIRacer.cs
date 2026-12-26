using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;

namespace VelocityX.AI
{
    /// <summary>
    /// Competitive AI racer driving the full VehicleController physics stack with
    /// pure-pursuit path following, avoidance, nitro and configurable rubber-banding.
    /// </summary>
    public sealed class AIRacer : MonoBehaviour, IService, ServiceLocator.IFixedTickable
    {
        [SerializeField] private VehicleController _vehicle;
        [SerializeField] private AIDriverBrain _brain;
        private float _rubberBand = 0.15f;
        private float _stuckTimer;
        private Vector3 _lastPos;
        private bool _registered;
        private bool _finished;
        public int Priority => 15;
        public VehicleController Vehicle => _vehicle;
        public bool Finished => _finished;
        public float Progress => _brain != null ? _brain.CurrentIndex : 0f;

        public void Initialize(VehicleConfig config, Vector3[] path, float skill, bool loop, float rubberBand)
        {
            _brain = new AIDriverBrain();
            _brain.SetPath(path, loop, config.EstimatedTopSpeedKmh / 3.6f * (0.72f + skill * 0.22f),
                12f + skill * 6f, 22f);
            _rubberBand = rubberBand;
            _finished = false;
            _vehicle = VehicleFactory.Create(config, path[0], Quaternion.LookRotation((path[1] - path[0]).normalized, Vector3.up), false);
            _lastPos = path[0];
            EventBus.Subscribe<RaceStateEvent>(OnRaceState);
            if (!_registered) { ServiceLocator.Register(this); _registered = true; }
        }

        public void OnFixedTick(float dt)
        {
            if (_vehicle == null || _finished || GameLoop.IsPaused) return;
            AIDriveCommand cmd = _brain.Evaluate(_vehicle.transform.position,
                _vehicle.transform.forward, _vehicle.Physics.ForwardSpeed, dt, out bool done);
            if (done) { _finished = true; return; }

            // Rubber-banding relative to player.
            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player != null && _rubberBand > 0f)
            {
                float gap = Vector3.Distance(_vehicle.transform.position, player.transform.position);
                float maxGap = 110f;
                if (gap > maxGap) cmd.Throttle = Mathf.Clamp01(cmd.Throttle + _rubberBand * gap / maxGap);
                else if (gap < 14f) cmd.Throttle *= 0.88f;
            }

            // Forward obstacle avoidance.
            if (Physics.Raycast(_vehicle.transform.position + Vector3.up * 0.9f,
                _vehicle.transform.forward, out RaycastHit hit, 10f,
                (1 << GameConstants.LayerVehicle) | (1 << GameConstants.LayerTraffic), QueryTriggerInteraction.Ignore))
            {
                cmd.Brake = Mathf.Max(cmd.Brake, 0.65f);
                cmd.Steer += hit.collider.transform.position.x > _vehicle.transform.position.x ? -0.45f : 0.45f;
            }

            _vehicle.SetInput(new InputState
            {
                Throttle = cmd.Throttle,
                Brake = cmd.Brake,
                Steer = Mathf.Clamp(cmd.Steer, -1f, 1f),
                Handbrake = cmd.Handbrake,
                Nitro = cmd.Nitro
            });

            // Stuck recovery.
            float moved = Vector3.Distance(_vehicle.transform.position, _lastPos);
            _stuckTimer = moved < 0.25f ? _stuckTimer + dt : 0f;
            _lastPos = _vehicle.transform.position;
            if (_stuckTimer > 4f)
            {
                _vehicle.Teleport(_vehicle.transform.position + Vector3.up * 1.2f, _vehicle.transform.rotation);
                _stuckTimer = 0f;
            }
        }

        private void OnRaceState(RaceStateEvent e)
        {
            if (e.State == 3) _finished = true; // Finished
        }

        public void Initialize() { }
        public void Shutdown()
        {
            EventBus.Unsubscribe<RaceStateEvent>(OnRaceState);
            if (_registered) { ServiceLocator.Unregister(this); _registered = false; }
        }
        private void OnDestroy() => Shutdown();
    }
}
