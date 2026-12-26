using UnityEngine;
using VelocityX.Core;
using VelocityX.Streaming;
using VelocityX.World;

namespace VelocityX.Vehicle
{
    public enum TireState : byte { Healthy = 0, Worn = 1, Punctured = 2, Blown = 3, Detached = 4 }

    /// <summary>
    /// Per-wheel tire health, heat, puncture, blowout and wheel detachment on extreme impacts.
    /// Blown/missing tires trigger rim-scraping physics and sparks in VehicleVFX.
    /// </summary>
    public sealed class TireDamage
    {
        private readonly VehicleController _owner;
        private readonly VehicleConfig _cfg;
        private readonly WheelCollider[] _wheels;
        private readonly Transform[] _wheelVisuals;
        private readonly AssetPoolRegistry _pools;

        private readonly TireState[] _states = new TireState[VehiclePhysics.WheelCount];
        private readonly float[] _pressure = new float[VehiclePhysics.WheelCount];
        private readonly float[] _heat = new float[VehiclePhysics.WheelCount];
        private readonly float[] _cumulativeDamage = new float[VehiclePhysics.WheelCount];
        private readonly float[] _rimContact = new float[VehiclePhysics.WheelCount];
        private float _publishTimer;

        public TireState[] States => _states;
        public float[] Pressure => _pressure;
        public float[] Heat => _heat;
        public int DetachedCount
        {
            get { int c = 0; for (int i = 0; i < _states.Length; i++) if (_states[i] == TireState.Detached) c++; return c; }
        }
        public int BlownCount
        {
            get { int c = 0; for (int i = 0; i < _states.Length; i++) if (_states[i] >= TireState.Blown) c++; return c; }
        }

        public TireDamage(VehicleController owner, VehicleConfig cfg, WheelCollider[] wheels,
            Transform[] wheelVisuals, AssetPoolRegistry pools)
        {
            _owner = owner;
            _cfg = cfg;
            _wheels = wheels;
            _wheelVisuals = wheelVisuals;
            _pools = pools;
            Repair();
        }

        public float GetGripFactor(int index)
        {
            switch (_states[index])
            {
                case TireState.Healthy: return 1f;
                case TireState.Worn: return 0.88f;
                case TireState.Punctured: return 0.62f;
                case TireState.Blown: return 0.26f;
                case TireState.Detached: return 0.14f;
                default: return 1f;
            }
        }

        public bool IsRimScraping(int index) =>
            _states[index] == TireState.Blown || _states[index] == TireState.Detached;

        public void OnFixedTick(float dt, VehiclePhysics physics, SurfaceSampler surfaces)
        {
            float speed = physics.SpeedKmh / 3.6f;
            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                if (_states[i] == TireState.Detached)
                {
                    _rimContact[i] = CheckRimContact(i) ? 1f : 0f;
                    continue;
                }

                float slip = physics.WheelSurfaces != null && i < physics.WheelSlip.Length ? physics.WheelSlip[i] : 0f;
                byte surface = i < physics.WheelSurfaces.Length ? physics.WheelSurfaces[i] : (byte)SurfaceType.Asphalt;
                float punctureRisk = SurfaceDefaults.PunctureRisk[Mathf.Clamp(surface, 0, SurfaceDefaults.PunctureRisk.Length - 1)];

                float heatGain = (slip * 26f + speed * 0.12f + (physics.IsDrifting ? 5f : 0f)) * dt;
                float heatCool = (3.2f + speed * 0.06f) * dt;
                _heat[i] = Mathf.Clamp(_heat[i] + heatGain - heatCool, 0f, 1f);

                float wear = (slip * 3.5f + _heat[i] * 2.1f + punctureRisk * speed * 0.004f) * dt;
                _cumulativeDamage[i] += wear;
                if (_states[i] == TireState.Healthy && _cumulativeDamage[i] > 180f)
                    SetState(i, TireState.Worn);

                if (_states[i] == TireState.Punctured || _states[i] == TireState.Worn)
                {
                    float leak = _states[i] == TireState.Punctured ? 0.14f : 0.008f;
                    _pressure[i] = Mathf.Max(0f, _pressure[i] - (leak + speed * 0.0006f) * dt);
                    if (_pressure[i] <= 0.55f) Blowout(i);
                }
                else if (_states[i] == TireState.Healthy && _heat[i] > 0.92f && speed > 18f)
                {
                    SetState(i, TireState.Punctured);
                }

                _rimContact[i] = (_states[i] == TireState.Blown && CheckRimContact(i)) ? 1f : 0f;
            }

            _publishTimer += dt;
            if (_publishTimer >= 0.2f)
            {
                _publishTimer = 0f;
                for (int i = 0; i < VehiclePhysics.WheelCount; i++)
                    EventBus.Publish(new TireStateChangedEvent
                    {
                        WheelIndex = i,
                        TireState = (byte)_states[i],
                        Detached = _states[i] == TireState.Detached
                    });
            }
        }

        /// <summary>Impact-to-tire propagation called by VehicleDamage on collisions.</summary>
        public void ApplyImpactFromCollision(Vector3 worldPoint, float impulse)
        {
            int closest = ClosestWheel(worldPoint, out float closestDist);
            if (closest < 0 || closestDist > 4.5f) return;

            float resistance = Mathf.Max(0.4f, _cfg.DamageResistance);
            float localImpulse = impulse / resistance;
            _cumulativeDamage[closest] += localImpulse * 0.0035f;

            if (localImpulse >= _cfg.WheelDetachThreshold && _states[closest] != TireState.Detached)
            {
                Detach(closest);
            }
            else if (localImpulse >= _cfg.TireBlowoutThreshold && _states[closest] < TireState.Blown)
            {
                Blowout(closest);
            }
            else if (localImpulse >= _cfg.TirePunctureThreshold && _states[closest] == TireState.Healthy)
            {
                Puncture(closest);
            }
        }

        public void Puncture(int index)
        {
            if (_states[index] != TireState.Healthy) return;
            SetState(index, TireState.Punctured);
            _pressure[index] = 0.82f;
            EventBus.Publish(new ToastEvent { Title = "TIRE PUNCTURE", Detail = "Pressure dropping — reduce speed", Duration = 1.8f });
        }

        public void Blowout(int index)
        {
            if (_states[index] >= TireState.Blown) return;
            SetState(index, TireState.Blown);
            _pressure[index] = 0f;
            Vector3 pos = _wheelVisuals[index] != null ? _wheelVisuals[index].position : _owner.transform.position;
            _owner.VFX?.TireBlowoutBurst(pos);
            _owner.Audio?.PlayTireBlowout();
            _owner.CameraShake(0.35f);
            EventBus.Publish(new WheelBlowoutEvent { WheelIndex = index, Position = pos });
            EventBus.Publish(new ToastEvent { Title = "TIRE BLOWOUT", Detail = "Rim scraping — press RESET to repair", Duration = 2f });
        }

        public void Detach(int index)
        {
            if (_states[index] == TireState.Detached) return;
            SetState(index, TireState.Detached);
            Transform vis = _wheelVisuals[index];
            Vector3 pos = vis != null ? vis.position : _owner.transform.position;
            Quaternion rot = vis != null ? vis.rotation : _owner.transform.rotation;

            if (_wheels[index] != null) _wheels[index].enabled = false;
            if (vis != null) vis.gameObject.SetActive(false);

            var detached = _pools?.AcquireDetachedWheel(pos, rot);
            if (detached != null)
            {
                Vector3 inherit = _owner.Rigidbody != null ? _owner.Rigidbody.linearVelocity : Vector3.zero;
                detached.Launch(pos, rot, inherit + Vector3.up * 3.5f, new Vector3(Random.Range(-14f, 14f), Random.Range(-8f, 8f), Random.Range(-14f, 14f)));
            }
            _owner.VFX?.TireBlowoutBurst(pos);
            _owner.Audio?.PlayTireBlowout();
            _owner.Audio?.PlayHeavyImpact();
            _owner.CameraShake(0.75f);
            EventBus.Publish(new WheelDetachedEvent { WheelIndex = index, Position = pos });
            EventBus.Publish(new ToastEvent { Title = "WHEEL DETACHED", Detail = "Drive on the rim or press RESET", Duration = 2.6f });
        }

        public bool IsRimTouchingGround(int index) => _rimContact[index] > 0.5f;

        private bool CheckRimContact(int index)
        {
            Vector3 origin = _wheelVisuals[index] != null ? _wheelVisuals[index].position : _owner.transform.position;
            return Physics.Raycast(origin + Vector3.up * 0.1f, Vector3.down,
                GameConstants.GroundRayLength, GameConstants.GroundLayerMask, QueryTriggerInteraction.Ignore);
        }

        private int ClosestWheel(Vector3 worldPoint, out float distance)
        {
            int best = -1;
            distance = float.MaxValue;
            for (int i = 0; i < _wheelVisuals.Length; i++)
            {
                if (_wheelVisuals[i] == null) continue;
                float d = Vector3.Distance(worldPoint, _wheelVisuals[i].position);
                if (d < distance) { distance = d; best = i; }
            }
            return best;
        }

        private void SetState(int index, TireState state)
        {
            if (_states[index] == state) return;
            _states[index] = state;
            EventBus.Publish(new TireStateChangedEvent
            {
                WheelIndex = index,
                TireState = (byte)state,
                Detached = state == TireState.Detached
            });
        }

        public void RestoreStates(byte s0, byte s1, byte s2, byte s3)
        {
            byte[] saved = { s0, s1, s2, s3 };
            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                var st = (TireState)Mathf.Clamp(saved[i], 0, 4);
                if (st == TireState.Detached && _states[i] != TireState.Detached) { Detach(i); continue; }
                if (_states[i] == TireState.Detached && st != TireState.Detached)
                {
                    if (_wheels[i] != null) _wheels[i].enabled = true;
                    if (_wheelVisuals[i] != null) _wheelVisuals[i].gameObject.SetActive(true);
                }
                _states[i] = st;
                _pressure[i] = st >= TireState.Blown ? 0f : (st == TireState.Punctured ? 0.7f : 1f);
                _heat[i] = Mathf.Min(_heat[i], 0.4f);
            }
        }

        public void Repair()
        {
            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                _states[i] = TireState.Healthy;
                _pressure[i] = 1f;
                _heat[i] = 0f;
                _cumulativeDamage[i] = 0f;
                _rimContact[i] = 0f;
                if (_wheels[i] != null) _wheels[i].enabled = true;
                if (_wheelVisuals[i] != null) _wheelVisuals[i].gameObject.SetActive(true);
            }
            _pools?.ReleaseAllDetachedWheels();
        }
    }
}
