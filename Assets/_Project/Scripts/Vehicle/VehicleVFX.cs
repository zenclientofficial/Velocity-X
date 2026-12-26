using UnityEngine;
using VelocityX.Core;
using VelocityX.Streaming;
using VelocityX.World;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Pooled visual effects: skidmarks, tire smoke, off-road dust, rim-scrape sparks,
    /// nitro flame, blowout burst and engine damage smoke/fire. Respects quality particle budget.
    /// </summary>
    public sealed class VehicleVFX
    {
        private readonly VehicleController _owner;
        private readonly AssetPoolRegistry _pools;
        private readonly VehicleConfig _cfg;
        private readonly Transform[] _wheelVisuals;
        private readonly Vector3[] _lastSkidPos = new Vector3[VehiclePhysics.WheelCount];
        private readonly bool[] _hasLastSkid = new bool[VehiclePhysics.WheelCount];
        private float _emitTimer;
        private float _skidTimer;
        private float _sparkTimer;

        public VehicleVFX(VehicleController owner, VehicleConfig cfg, AssetPoolRegistry pools, Transform[] wheelVisuals)
        {
            _owner = owner;
            _cfg = cfg;
            _pools = pools;
            _wheelVisuals = wheelVisuals;
        }

        public void OnFixedTick(float dt, VehiclePhysics physics, SurfaceSampler surfaces)
        {
            _skidTimer += dt;
            if (_skidTimer < 0.045f) return;
            _skidTimer = 0f;

            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                if (!physics.WheelGrounded[i] || _wheelVisuals[i] == null) { _hasLastSkid[i] = false; continue; }
                var w = physics.Wheels[i];
                bool slip = w != null && (Mathf.Abs(w.sidewaysSlip) > 0.22f || Mathf.Abs(w.forwardSlip) > 0.42f);
                bool rim = _owner.Tires != null && _owner.Tires.IsRimScraping(i);
                if (!slip && !rim) { _hasLastSkid[i] = false; continue; }

                Vector3 pos = _wheelVisuals[i].position - Vector3.up * (_cfg.WheelRadius - 0.02f);
                if (_hasLastSkid[i])
                {
                    float dist = Vector3.Distance(pos, _lastSkidPos[i]);
                    if (dist > 0.12f && dist < 5f)
                    {
                        Vector3 mid = (pos + _lastSkidPos[i]) * 0.5f;
                        Quaternion rot = Quaternion.LookRotation((pos - _lastSkidPos[i]).normalized, Vector3.up);
                        _pools?.SpawnSkidmark(mid + Vector3.up * 0.03f, rot, _cfg.WheelWidth * 0.92f, dist + 0.08f);
                    }
                }
                _lastSkidPos[i] = pos;
                _hasLastSkid[i] = true;
            }
        }

        public void OnTick(float dt, VehiclePhysics physics, SurfaceSampler surfaces)
        {
            _emitTimer += dt;
            if (_emitTimer < 0.035f) return;
            float step = _emitTimer;
            _emitTimer = 0f;
            var quality = ServiceLocator.Get<QualityManager>();
            int budget = quality != null ? quality.ParticleBudget : 96;

            if (_pools == null || _pools.ActiveFX > budget) return;

            Vector3 fwd = _owner.transform.forward;
            Vector3 right = _owner.transform.right;
            float speed = physics.SpeedKmh;

            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                Vector3 wheelPos = _wheelVisuals[i] != null ? _wheelVisuals[i].position : _owner.transform.position;
                bool rim = _owner.Tires != null && _owner.Tires.IsRimScraping(i);
                bool rimTouch = _owner.Tires != null && _owner.Tires.IsRimTouchingGround(i);

                if (rimTouch)
                {
                    _sparkTimer += step;
                    if (_sparkTimer > 0.045f)
                    {
                        _sparkTimer = 0f;
                        Vector3 sparkVel = -fwd * (4f + speed * 0.2f) + Vector3.up * Random.Range(1f, 4f)
                                         + right * Random.Range(-2f, 2f);
                        _pools.SpawnFX(PooledFX.Kind.Spark, wheelPos, sparkVel, 0.35f, 0.07f, -0.5f, Color.yellow, true);
                        _pools.SpawnFX(PooledFX.Kind.Spark, wheelPos, sparkVel * 0.7f, 0.28f, 0.05f, -0.5f, Color.white, true);
                    }
                }

                bool drifting = physics.IsDrifting && physics.WheelGrounded[i];
                byte surface = i < physics.WheelSurfaces.Length ? physics.WheelSurfaces[i] : (byte)SurfaceType.Asphalt;
                float dust = surfaces.SurfaceDust(surface);
                if (drifting || (rim && speed > 8f) || (dust > 0.4f && speed > 25f && physics.WheelGrounded[i]))
                {
                    Color c = drifting || rim ? new Color(0.78f, 0.78f, 0.8f, 0.4f) : new Color(0.55f, 0.44f, 0.32f, 0.4f);
                    _pools.SpawnFX(dust > 0.5f && !drifting ? PooledFX.Kind.Dust : PooledFX.Kind.Smoke,
                        wheelPos - Vector3.up * _cfg.WheelRadius * 0.6f,
                        -fwd * 1.5f + Vector3.up * 1.2f + right * Random.Range(-0.6f, 0.6f),
                        0.75f, 0.28f, 2.2f, c, false);
                }
            }

            if (physics.NitroActive)
            {
                Vector3 nozzle = _owner.transform.position - fwd * (_cfg.BodyLength * 0.5f) + Vector3.up * 0.45f;
                for (int s = -1; s <= 1; s += 2)
                    _pools.SpawnFX(PooledFX.Kind.Nitro, nozzle + right * (s * 0.45f),
                        -fwd * 14f + Vector3.up * 0.4f, 0.22f, 0.22f, 1.6f, new Color(0.3f, 0.72f, 1f), false);
            }

            var dmg = _owner.Damage;
            if (dmg != null)
            {
                Vector3 hood = _owner.transform.position + fwd * (_cfg.BodyLength * 0.35f) + Vector3.up * 1.0f;
                if (dmg.SmokeIntensity > 0.05f && Random.value < dmg.SmokeIntensity)
                    _pools.SpawnFX(PooledFX.Kind.Smoke, hood, Vector3.up * 2.4f - fwd * 2f + right * Random.Range(-0.5f, 0.5f),
                        1.35f, 0.35f, 2.8f, new Color(0.2f, 0.2f, 0.22f, 0.55f), false);
                if (dmg.OnFire)
                    _pools.SpawnFX(PooledFX.Kind.Fire, hood, Vector3.up * 3.2f,
                        0.45f, 0.3f, 1.4f, new Color(1f, 0.45f, 0.08f), false);
            }
        }

        public void TireBlowoutBurst(Vector3 position)
        {
            if (_pools == null) return;
            for (int i = 0; i < 12; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-6f, 6f), Random.Range(2f, 7f), Random.Range(-6f, 6f));
                _pools.SpawnFX(i % 3 == 0 ? PooledFX.Kind.Debris : PooledFX.Kind.Blowout,
                    position, vel, 0.65f, 0.16f, 2.4f, new Color(0.7f, 0.7f, 0.72f, 0.6f), true);
            }
        }
    }
}
