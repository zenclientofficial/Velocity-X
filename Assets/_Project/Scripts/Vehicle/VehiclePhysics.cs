using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.World;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// WheelCollider-based arcade-sim hybrid drivetrain:
    /// torque curve, auto/manual gears, ABS/TCS/ESP, nitro, surface-aware friction,
    /// anti-roll bars, drift detection, aerodynamic drag/downforce, limp mode.
    /// All FixedUpdate work is allocation-free.
    /// </summary>
    public sealed class VehiclePhysics
    {
        public const int WheelCount = 4; // 0 FL, 1 FR, 2 RL, 3 RR

        private readonly VehicleController _owner;
        private readonly VehicleConfig _cfg;
        private readonly Rigidbody _rb;
        private readonly WheelCollider[] _wheels;
        private readonly TireDamage _tires;
        private readonly SurfaceSampler _surfaces;
        private readonly float[] _upgradeMul = { 1f, 1f, 1f, 1f };

        private readonly float[] _wheelGrip = { 1f, 1f, 1f, 1f };
        private readonly byte[] _wheelSurface = new byte[WheelCount];
        private readonly float[] _wheelSlip = new float[WheelCount];
        private readonly bool[] _wheelGrounded = new bool[WheelCount];

        private InputState _input;
        private float _steerAngle;
        private float _rpm;
        private float _shiftTimer;
        private int _gear = 1;
        private float _nitroCharge;
        private bool _nitroActive;
        private float _driftAngle;
        private bool _isDrifting;
        private float _driftScoreAccum;
        private float _telemetryTimer;
        private byte _lastSurface;
        private float _speedMs;
        private float _forwardSpeed;
        private float _lateralSpeed;
        private bool _absEnabled = true;
        private bool _tcsEnabled = true;
        private bool _espEnabled = true;
        private bool _autoTransmission = true;
        private float _mass;

        public float Rpm => _rpm;
        public int Gear => _gear;
        public int GearCount => _cfg.GearRatios != null ? _cfg.GearRatios.Length : 6;
        public float NitroCharge { get => _nitroCharge; set => _nitroCharge = Mathf.Clamp(value, 0f, _cfg.NitroCapacity); }
        public bool NitroActive => _nitroActive;
        public float SpeedKmh => _speedMs * 3.6f;
        public float ForwardSpeed => _forwardSpeed;
        public float DriftAngleDeg => _driftAngle * MathUtil.Rad2Deg;
        public bool IsDrifting => _isDrifting;
        public float DriftScoreAccum => _driftScoreAccum;
        public float SteerAngle => _steerAngle;
        public WheelCollider[] Wheels => _wheels;
        public float[] WheelGrip => _wheelGrip;
        public byte[] WheelSurfaces => _wheelSurface;
        public bool[] WheelGrounded => _wheelGrounded;
        public int GroundedWheelCount
        {
            get { int c = 0; for (int i = 0; i < WheelCount; i++) if (_wheelGrounded[i]) c++; return c; }
        }

        public VehiclePhysics(VehicleController owner, VehicleConfig cfg, Rigidbody rb,
            WheelCollider[] wheels, TireDamage tires, SurfaceSampler surfaces)
        {
            _owner = owner;
            _cfg = cfg;
            _rb = rb;
            _wheels = wheels;
            _tires = tires;
            _surfaces = surfaces;
            _mass = Mathf.Max(400f, cfg.Mass);
            _nitroCharge = cfg.NitroCapacity;
            _rpm = cfg.IdleRpm;
            ConfigureWheelColliders();
            ApplyAssistsFromSettings();
        }

        private void ConfigureWheelColliders()
        {
            for (int i = 0; i < WheelCount && i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                if (w == null) continue;
                w.radius = _cfg.WheelRadius;
                w.width = _cfg.WheelWidth;
                w.suspensionDistance = _cfg.SuspensionTravel;
                w.suspensionSpring = new JointSpring
                {
                    spring = _cfg.SuspensionSpring * (1f + _upgradeMul[(int)UpgradeType.Suspension] * 0.08f),
                    damper = _cfg.SuspensionDamper * (1f + _upgradeMul[(int)UpgradeType.Suspension] * 0.08f),
                    targetPosition = 0.5f
                };
                w.mass = _mass / WheelCount * 0.28f;
                w.center = new Vector3(0f, -0.12f, 0f);
                w.forceAppPointDistance = 0.05f;
                UpdateWheelFriction(i, 1f, 1f);
            }
            CenterOfMassSetup();
        }

        private void CenterOfMassSetup()
        {
            Vector3 com = _rb.centerOfMass;
            com.y = _cfg.CenterOfMassHeight;
            _rb.centerOfMass = com;
        }

        private void UpdateWheelFriction(int i, float surfaceGrip, float tireGripFactor)
        {
            var w = _wheels[i];
            if (w == null) return;
            float upgrade = 1f + _upgradeMul[(int)UpgradeType.Tires] * 0.07f;
            float baseGrip = (i < 2 ? _cfg.FrontGrip : _cfg.RearGrip) * surfaceGrip * tireGripFactor * upgrade;
            float stiffness = Mathf.Clamp(baseGrip, 0.22f, 2.2f);
            w.sidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = _cfg.LateralSlipPeak,
                extremumValue = 1f,
                asymptoteSlip = 0.42f,
                asymptoteValue = _cfg.LateralSlipFalloff,
                stiffness = stiffness
            };
            w.forwardFriction = new WheelFrictionCurve
            {
                extremumSlip = 0.11f,
                extremumValue = 1f,
                asymptoteSlip = 0.48f,
                asymptoteValue = 0.82f,
                stiffness = Mathf.Clamp(stiffness * 0.95f, 0.2f, 2.1f)
            };
        }

        public void ApplyUpgrades(int[] upgrades)
        {
            if (upgrades == null || upgrades.Length < 4) return;
            for (int i = 0; i < 4; i++) _upgradeMul[i] = Mathf.Clamp(upgrades[i], 0, 8);
            ConfigureWheelColliders();
        }

        public void ApplyAssistsFromSettings()
        {
            var s = ServiceLocator.Get<SaveManager>()?.Settings;
            if (s == null) return;
            _absEnabled = s.ABS;
            _tcsEnabled = s.TCS;
            _espEnabled = s.ESP;
            _autoTransmission = s.AutoTransmission;
        }

        public void SetInput(InputState input) => _input = input;

        public void OnFixedTick(float dt)
        {
            Vector3 velocity = _rb.linearVelocity;
            _speedMs = velocity.magnitude;
            Vector3 localVel = _rb.transform.InverseTransformDirection(velocity);
            _forwardSpeed = localVel.z;
            _lateralSpeed = localVel.x;

            float wetness = _surfaces.Wetness;
            int grounded = 0;
            for (int i = 0; i < WheelCount; i++)
            {
                var w = _wheels[i];
                if (w == null) continue;
                bool hasHit = w.GetGroundHit(out WheelHit hit);
                _wheelGrounded[i] = hasHit;
                if (hasHit) grounded++;

                if (hasHit)
                {
                    _surfaces.Sample(hit.point, out byte surface, out float grip, out _, out _);
                    _wheelSurface[i] = surface;
                    _wheelSlip[i] = Mathf.Abs(hit.forwardSlip) + Mathf.Abs(hit.sidewaysSlip);
                }
                else
                {
                    _wheelSurface[i] = (byte)SurfaceType.Grass;
                    _wheelSlip[i] = 0f;
                }

                float tireFactor = _tires.GetGripFactor(i);
                float handbrakePenalty = (_input.Handbrake > 0.1f && i >= 2) ? 0.48f : 1f;
                UpdateWheelFriction(i, hasHit ? grip : 0.15f, tireFactor * handbrakePenalty);
                _wheelGrip[i] = grip * tireFactor;

                if (!hasHit && _tires.IsRimScraping(i))
                {
                    // Rim-on-ground adds drag and sideways slide.
                    w.motorTorque *= 0.4f;
                }
            }

            if (_wheelSurface[0] != _lastSurface)
            {
                _lastSurface = _wheelSurface[0];
                EventBus.Publish(new SurfaceChangedEvent { Surface = _lastSurface });
            }

            // Steering with speed-sensitive lock and ESP counter-steer.
            float speedKmh = _speedMs * 3.6f;
            float speedSteerScale = Mathf.Lerp(1f, 0.36f, Mathf.Clamp01(speedKmh / 210f));
            float targetSteer = _input.Steer * _cfg.MaxSteerAngle * speedSteerScale;
            if (_espEnabled && grounded > 0 && _speedMs > 8f)
                targetSteer -= Mathf.Clamp(_lateralSpeed * 1.7f, -7f, 7f);
            _steerAngle = Mathf.MoveTowards(_steerAngle, targetSteer, _cfg.SteerSpeed * 85f * dt);
            _wheels[0].steerAngle = _steerAngle;
            _wheels[1].steerAngle = _steerAngle;

            UpdateDrivetrain(dt, grounded, wetness);
            UpdateBrakes(grounded);
            UpdateNitro(dt);
            UpdateAerodynamics();
            UpdateAntiRoll();
            UpdateDrift(dt);
            UpdateTelemetry(dt);
        }

        private void UpdateDrivetrain(float dt, int grounded, float wetness)
        {
            if (_shiftTimer > 0f) _shiftTimer -= dt;
            float gearRatio = _cfg.GearRatios[MathUtil.ClampInt(_gear - 1, 0, _cfg.GearRatios.Length - 1)];
            float wheelAngularRpm = 0f;
            int drivenCount = 0;
            for (int i = 0; i < WheelCount; i++)
            {
                if (IsWheelDriven(i))
                {
                    drivenCount++;
                    wheelAngularRpm += Mathf.Abs(_wheels[i].rpm);
                }
            }
            if (drivenCount > 0) wheelAngularRpm /= drivenCount;
            float engineRpmFromWheels = wheelAngularRpm * gearRatio * _cfg.FinalDrive;
            float freeRev = Mathf.Max(_input.Throttle, _input.Nitro > 0.1f ? 1f : 0f) * _cfg.RedlineRpm * 0.42f;
            float targetRpm = Mathf.Max(_cfg.IdleRpm, engineRpmFromWheels, freeRev);
            _rpm = Mathf.Lerp(_rpm, targetRpm, Mathf.Clamp01(dt * 9f));

            if (_autoTransmission && _shiftTimer <= 0f && _input.Throttle > 0.05f)
            {
                if (_rpm > _cfg.ShiftUpRpm && _gear < GearCount) ShiftGear(_gear + 1);
                else if (_rpm < _cfg.ShiftDownRpm && _gear > 1) ShiftGear(_gear - 1);
            }

            float limp = _owner.Damage != null && _owner.Damage.InLimpMode ? 0.35f : 1f;
            float torque01 = _cfg.TorqueCurve.Evaluate(Mathf.Clamp01(_rpm / _cfg.RedlineRpm));
            float engineTorque = torque01 * _cfg.PeakTorque * (1f + _upgradeMul[(int)UpgradeType.Engine] * 0.09f)
                               * gearRatio * _cfg.FinalDrive * _cfg.DrivetrainEfficiency * limp;

            // TCS cuts torque on wheelspin.
            if (_tcsEnabled && grounded > 0)
            {
                float maxSlip = 0f;
                for (int i = 0; i < WheelCount; i++)
                    if (IsWheelDriven(i)) maxSlip = Mathf.Max(maxSlip, _wheelSlip[i]);
                if (maxSlip > 0.32f) engineTorque *= Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((maxSlip - 0.32f) * 2f));
            }

            bool reverse = _input.Brake > 0.2f && _forwardSpeed < 1.5f && _input.Throttle < 0.1f;
            if (reverse) { _gear = 0; engineTorque *= 0.55f; }
            else if (_gear == 0 && _input.Throttle > 0.1f) _gear = 1;

            float drive = reverse ? -_input.Brake : _input.Throttle;
            float torquePerWheel = drive * engineTorque / Mathf.Max(1, drivenCount);
            if (_shiftTimer > 0f) torquePerWheel *= 0.25f;
            if (grounded == 0) torquePerWheel *= 0.15f;

            for (int i = 0; i < WheelCount; i++)
            {
                if (_wheels[i] == null) continue;
                _wheels[i].motorTorque = IsWheelDriven(i) ? torquePerWheel : 0f;
            }

            // ESP yaw stabilizer.
            if (_espEnabled && grounded >= 2 && _speedMs > 10f && Mathf.Abs(_driftAngle) > 0.18f)
            {
                float yawCorrection = -_rb.angularVelocity.y * _mass * 2.2f;
                _rb.AddTorque(Vector3.up * Mathf.Clamp(yawCorrection, -4200f, 4200f), ForceMode.Force);
            }
        }

        private void ShiftGear(int newGear)
        {
            int old = _gear;
            _gear = Mathf.Clamp(newGear, 1, GearCount);
            _shiftTimer = _cfg.ShiftDuration;
            EventBus.Publish(new GearShiftEvent { From = old, To = _gear, Duration = _cfg.ShiftDuration });
        }

        public void ManualShift(int delta)
        {
            _autoTransmission = false;
            ShiftGear(_gear + delta);
        }

        private bool IsWheelDriven(int i)
        {
            return _cfg.Drivetrain == Drivetrain.AWD
                || (_cfg.Drivetrain == Drivetrain.RWD && i >= 2)
                || (_cfg.Drivetrain == Drivetrain.FWD && i < 2);
        }

        private void UpdateBrakes(int grounded)
        {
            float upgrade = 1f + _upgradeMul[(int)UpgradeType.Tires] * 0.07f;
            for (int i = 0; i < WheelCount; i++)
            {
                var w = _wheels[i];
                if (w == null) continue;
                float brake = _input.Brake * _cfg.BrakeTorque * 0.25f * upgrade;
                if (i >= 2) brake += _input.Handbrake * _cfg.HandbrakeTorque * 0.5f;
                if (_absEnabled && _wheelGrounded[i] && _wheelSlip[i] > 0.35f && _input.Brake > 0.2f)
                    brake *= 0.42f;
                w.brakeTorque = brake;
            }
        }

        private void UpdateNitro(float dt)
        {
            bool limp = _owner.Damage != null && _owner.Damage.InLimpMode;
            bool want = _input.Nitro > 0.1f && _input.Throttle > 0.1f && _nitroCharge > 0.5f && !limp;
            _nitroActive = want;
            if (_nitroActive)
            {
                float force = _cfg.NitroForce * (1f + _upgradeMul[(int)UpgradeType.Nitro] * 0.16f);
                _rb.AddForce(_rb.transform.forward * force, ForceMode.Force);
                _nitroCharge = Mathf.Max(0f, _nitroCharge - _cfg.NitroDrainPerSec * dt);
            }
            else
            {
                float regen = _cfg.NitroRegenPerSec + (_isDrifting ? _cfg.NitroDriftRegen : 0f);
                _nitroCharge = Mathf.Min(_cfg.NitroCapacity, _nitroCharge + regen * dt);
            }
            EventBus.Publish(new NitroEvent { Charge = _nitroCharge / _cfg.NitroCapacity, Active = _nitroActive });
        }

        private void UpdateAerodynamics()
        {
            float speed = _speedMs;
            if (speed < 0.1f) return;
            float speedSq = speed * speed;
            float down = _cfg.Downforce * speedSq * 0.0016f;
            _rb.AddForce(-_rb.transform.up * down, ForceMode.Force);
            float drag = _cfg.DragCoefficient * speedSq * 0.42f;
            _rb.AddForce(-_rb.linearVelocity.normalized * drag, ForceMode.Force);
        }

        private void UpdateAntiRoll()
        {
            float bar = _cfg.AntiRollBar * (1f + _upgradeMul[(int)UpgradeType.Suspension] * 0.08f);
            ApplyAntiRoll(_wheels[0], _wheels[1], bar);
            ApplyAntiRoll(_wheels[2], _wheels[3], bar);
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float bar)
        {
            if (left == null || right == null) return;
            float travelL = left.GetSuspensionDistance();
            float travelR = right.GetSuspensionDistance();
            float antiRoll = (travelL - travelR) * bar;
            if (left.GetGroundHit(out _)) _rb.AddForceAtPosition(-_rb.transform.up * antiRoll, left.transform.position, ForceMode.Force);
            if (right.GetGroundHit(out _)) _rb.AddForceAtPosition(_rb.transform.up * antiRoll, right.transform.position, ForceMode.Force);
        }

        private void UpdateDrift(float dt)
        {
            float angle = _speedMs > 5f ? Mathf.Atan2(_lateralSpeed, Mathf.Abs(_forwardSpeed) + 0.5f) : 0f;
            _driftAngle = angle;
            bool drifting = _speedMs > 9f && Mathf.Abs(angle) > 0.19f && GroundedWheelCount >= 2;
            if (drifting)
            {
                float delta = Mathf.Abs(angle) * _speedMs * dt * 1.8f;
                _driftScoreAccum += delta;
            }
            if (drifting != _isDrifting || drifting)
            {
                EventBus.Publish(new DriftEvent
                {
                    Angle = angle * MathUtil.Rad2Deg,
                    ScoreDelta = drifting ? Mathf.Abs(angle) * _speedMs * dt * 12f : 0f,
                    IsDrifting = drifting
                });
            }
            _isDrifting = drifting;
        }

        private void UpdateTelemetry(float dt)
        {
            _telemetryTimer += dt;
            if (_telemetryTimer < 0.08f) return;
            _telemetryTimer = 0f;
            EventBus.Publish(new SpeedChangedEvent
            {
                SpeedKmh = SpeedKmh,
                Rpm = _rpm,
                Gear = _gear
            });
        }

        public void ResetState()
        {
            _gear = 1;
            _rpm = _cfg.IdleRpm;
            _steerAngle = 0f;
            _nitroCharge = _cfg.NitroCapacity;
            _driftAngle = 0f;
            _isDrifting = false;
            _driftScoreAccum = 0f;
        }
    }
}
