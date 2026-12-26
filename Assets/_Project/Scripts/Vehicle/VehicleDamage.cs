using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Vehicle
{
    [CreateAssetMenu(fileName = "DamageProfile", menuName = "VelocityX/Damage Profile")]
    public sealed class DamageProfileConfig : ScriptableObject
    {
        public float StructuralDamageScale = 1.35f;
        public float EngineDamageScale = 0.95f;
        public float GlassShatterImpulse = 9000f;
        public float DentIntensity = 0.06f;
        public float SmokeThreshold = 65f;
        public float FireThreshold = 18f;
        public float LimpModeThreshold = 32f;
        public float FireDamagePerSecond = 5f;
        public float RepairCostPerPoint = 85f;
    }

    /// <summary>
    /// Heavy structural damage: impact-scaled integrity & engine health loss, mesh denting,
    /// glass shatter, smoke/fire escalation, limp mode and fire DoT.
    /// </summary>
    public sealed class VehicleDamage
    {
        private readonly VehicleController _owner;
        private readonly VehicleConfig _cfg;
        private readonly DamageProfileConfig _profile;
        private readonly VehicleVisual _visual;

        private float _integrity = 100f;
        private float _engineHealth = 100f;
        private float _smokeIntensity;
        private float _fireIntensity;
        private float _publishTimer;
        private bool _inLimpMode;
        private bool _onFire;
        private bool _glassFrontBroken;
        private bool _glassRearBroken;
        private float _pendingImpulse;
        private Vector3 _pendingPoint;
        private Vector3 _pendingDirection;

        public float Integrity => _integrity;
        public float EngineHealth => _engineHealth;
        public bool InLimpMode => _inLimpMode;
        public bool OnFire => _onFire;
        public float SmokeIntensity => _smokeIntensity;
        public float FireIntensity => _fireIntensity;
        public bool FrontGlassBroken => _glassFrontBroken;
        public bool RearGlassBroken => _glassRearBroken;

        public VehicleDamage(VehicleController owner, VehicleConfig cfg, DamageProfileConfig profile, VehicleVisual visual)
        {
            _owner = owner;
            _cfg = cfg;
            _profile = profile != null ? profile : ScriptableObject.CreateInstance<DamageProfileConfig>();
            _visual = visual;
        }

        /// <summary>Queues an impact for processing on the next tick (collision-safe).</summary>
        public void QueueImpact(float impulse, Vector3 worldPoint, Vector3 direction)
        {
            if (impulse > _pendingImpulse)
            {
                _pendingImpulse = impulse;
                _pendingPoint = worldPoint;
                _pendingDirection = direction;
            }
        }

        public void OnTick(float dt)
        {
            if (_pendingImpulse > 1f)
            {
                ApplyImpactInternal(_pendingImpulse, _pendingPoint, _pendingDirection);
                _pendingImpulse = 0f;
            }

            float smokeTarget = _integrity < _profile.SmokeThreshold
                ? Mathf.Clamp01((_profile.SmokeThreshold - _integrity) / _profile.SmokeThreshold) : 0f;
            _smokeIntensity = Mathf.Lerp(_smokeIntensity, smokeTarget, Mathf.Clamp01(dt * 2.5f));

            bool fire = _integrity < _profile.FireThreshold && _engineHealth < 35f;
            if (fire != _onFire)
            {
                _onFire = fire;
                if (fire) EventBus.Publish(new ToastEvent { Title = "ENGINE FIRE", Detail = "Repair immediately!", Duration = 2.5f });
            }
            _fireIntensity = Mathf.Lerp(_fireIntensity, fire ? 1f : 0f, Mathf.Clamp01(dt * 3f));
            if (fire)
            {
                _integrity = Mathf.Max(0f, _integrity - _profile.FireDamagePerSecond * dt);
                _engineHealth = Mathf.Max(0f, _engineHealth - _profile.FireDamagePerSecond * 0.8f * dt);
            }

            bool limp = _engineHealth < _profile.LimpModeThreshold || _integrity < 15f;
            if (limp != _inLimpMode)
            {
                _inLimpMode = limp;
                if (limp) EventBus.Publish(new ToastEvent { Title = "LIMP MODE", Detail = "Engine damaged — press RESET to repair", Duration = 2.5f });
            }

            _publishTimer += dt;
            if (_publishTimer >= 0.15f)
            {
                _publishTimer = 0f;
                EventBus.Publish(new DamageChangedEvent
                {
                    Integrity = _integrity,
                    EngineHealth = _engineHealth,
                    LimpMode = _inLimpMode
                });
            }
        }

        private void ApplyImpactInternal(float impulse, Vector3 worldPoint, Vector3 direction)
        {
            float severity = impulse / Mathf.Max(500f, _cfg.Mass * 11f) / Mathf.Max(0.4f, _cfg.DamageResistance);
            severity = Mathf.Clamp(severity, 0f, 4f);
            if (severity < 0.05f) return;

            float frontFactor = Vector3.Dot(_owner.transform.forward, direction.normalized) > 0.15f ? 1.4f : 0.7f;
            _integrity = Mathf.Max(0f, _integrity - severity * 14f * _profile.StructuralDamageScale);
            _engineHealth = Mathf.Max(0f, _engineHealth - severity * 11f * _profile.EngineDamageScale * frontFactor);

            EventBus.Publish(new ImpactEvent
            {
                Position = worldPoint,
                Impulse = impulse,
                Severity = severity
            });

            // Mesh denting (vertex displacement) on significant impacts.
            if (severity > 0.22f && _visual != null)
            {
                float depth = Mathf.Clamp(severity * _profile.DentIntensity, 0.01f, 0.32f);
                _visual.Dent(worldPoint, depth, 0.55f + severity * 0.25f);
                _owner.CameraShake(Mathf.Clamp01(severity * 0.5f));
            }

            // Glass shatter.
            if (severity > 0.75f)
            {
                float frontDot = Vector3.Dot(_owner.transform.forward, direction.normalized);
                if (frontDot > 0f && !_glassFrontBroken)
                {
                    _glassFrontBroken = true;
                    _visual?.ShatterGlass(0);
                }
                else if (frontDot <= 0f && !_glassRearBroken)
                {
                    _glassRearBroken = true;
                    _visual?.ShatterGlass(1);
                }
            }

            // Transfer impact to the closest tire(s).
            _owner.Tires?.ApplyImpactFromCollision(worldPoint, impulse);
        }

        public void RestoreSnapshot(float integrity, float engineHealth)
        {
            _integrity = Mathf.Clamp(integrity, 0f, 100f);
            _engineHealth = Mathf.Clamp(engineHealth, 0f, 100f);
            _smokeIntensity = _integrity < _profile.SmokeThreshold ? 0.5f : 0f;
            _inLimpMode = _engineHealth < _profile.LimpModeThreshold;
        }

        public void Repair()
        {
            _integrity = 100f;
            _engineHealth = 100f;
            _smokeIntensity = 0f;
            _fireIntensity = 0f;
            _inLimpMode = false;
            _onFire = false;
            _glassFrontBroken = false;
            _glassRearBroken = false;
            _pendingImpulse = 0f;
            _visual?.ResetDents();
            _visual?.RestoreGlass();
            EventBus.Publish(new DamageChangedEvent { Integrity = 100f, EngineHealth = 100f, LimpMode = false });
        }

        public int ComputeRepairCost()
        {
            int missing = Mathf.RoundToInt((100f - _integrity) + (100f - _engineHealth) * 0.5f);
            return Mathf.RoundToInt(missing * _profile.RepairCostPerPoint);
        }
    }
}
