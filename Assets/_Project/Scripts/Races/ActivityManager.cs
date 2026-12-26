using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.Streaming;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Races
{
    /// <summary>
    /// Forza-style open-world activities: Danger Signs (jump airtime/distance),
    /// Speed Traps and Drift Zones, plus Photo Mode capture and activity rewards.
    /// </summary>
    public sealed class ActivityManager : IService, ServiceLocator.ITickable
    {
        private readonly RoadGraph _graph;
        private readonly EconomySystem _economy;
        private readonly AssetPoolRegistry _pools;
        private readonly List<ActivityZone> _zones = new List<ActivityZone>(16);

        private bool _worldActive;
        private bool _suspended;
        private float _driftAccum;
        private float _speedTrapMax;
        private float _airtime;
        private Vector3 _takeoffPos;
        private bool _wasAirborne;
        private float _photoCooldown;

        public int Priority => -15;
        public int ZoneCount => _zones.Count;

        public ActivityManager(RoadGraph graph, EconomySystem economy, AssetPoolRegistry pools)
        {
            _graph = graph;
            _economy = economy;
            _pools = pools;
        }

        public void Initialize() { }
        public void Shutdown() => ClearZones();
        public void SetWorldActive(bool active)
        {
            _worldActive = active;
            if (active && _zones.Count == 0) BuildActivities();
            if (!active) ClearZones();
        }

        public void SetSuspended(bool suspended) => _suspended = suspended;

        private void ClearZones()
        {
            for (int i = 0; i < _zones.Count; i++)
                if (_zones[i] != null) Object.Destroy(_zones[i].gameObject);
            _zones.Clear();
        }

        private void BuildActivities()
        {
            var segs = _graph.Segments;
            int rampSeg = -1, highwaySeg = -1, coastSeg = -1, mountainSeg = -1, harborSeg = -1;
            for (int i = 0; i < segs.Count; i++)
            {
                if (segs[i].IsRamp) rampSeg = i;
                else if (segs[i].Zone == ZoneId.Highway && highwaySeg < 0) highwaySeg = i;
                else if (segs[i].Zone == ZoneId.Coast && coastSeg < 0) coastSeg = i;
                else if (segs[i].Zone == ZoneId.Mountain && mountainSeg < 0) mountainSeg = i;
                else if (segs[i].Zone == ZoneId.Industrial && segs[i].IsLoop) harborSeg = i;
            }

            if (rampSeg >= 0)
                AddZone("DangerSign_Ramp", ActivityType.DangerSign, rampSeg, 0.92f, 65f, 18f, 30f);
            if (highwaySeg >= 0)
            {
                AddZone("SpeedTrap_Highway", ActivityType.SpeedTrap, highwaySeg, 0.18f, 175f, 14f, 26f);
                AddZone("SpeedTrap_Highway2", ActivityType.SpeedTrap, highwaySeg, 0.62f, 185f, 14f, 26f);
            }
            if (coastSeg >= 0)
            {
                AddZone("SpeedTrap_Coast", ActivityType.SpeedTrap, coastSeg, 0.45f, 140f, 12f, 24f);
                AddZone("DriftZone_Coast", ActivityType.DriftZone, coastSeg, 0.72f, 2200f, 16f, 55f);
            }
            if (mountainSeg >= 0)
            {
                AddZone("DriftZone_Mountain", ActivityType.DriftZone, mountainSeg, 0.38f, 2800f, 12f, 65f);
                AddZone("SpeedTrap_Mountain", ActivityType.SpeedTrap, mountainSeg, 0.8f, 100f, 10f, 20f);
            }
            if (harborSeg >= 0)
            {
                AddZone("DriftZone_Harbor", ActivityType.DriftZone, harborSeg, 0.25f, 2600f, 12f, 60f);
                AddZone("DangerSign_Harbor", ActivityType.DangerSign, harborSeg, 0.75f, 45f, 14f, 26f);
            }
        }

        private void AddZone(string id, ActivityType type, int segment, float t,
            float target, float radius, float length)
        {
            RoadSample s = _graph.SampleSegment(segment, t);
            var go = new GameObject("Activity_" + id);
            var zone = go.AddComponent<ActivityZone>();
            zone.Configure(id, type, s.Position, s.Forward, target, radius, length);
            _zones.Add(zone);
        }

        public void OnTick(float dt)
        {
            if (_photoCooldown > 0f) _photoCooldown -= dt;
            if (!_worldActive || _suspended) return;
            var player = ServiceLocator.Get<GarageManager>()?.PlayerVehicle;
            if (player == null || player.Physics == null) return;

            bool airborne = player.Physics.GroundedWheelCount == 0 && player.SpeedKmh > 25f;
            if (airborne && !_wasAirborne) _takeoffPos = player.transform.position;
            if (airborne) _airtime += dt;

            float speedKmh = player.SpeedKmh;
            for (int i = 0; i < _zones.Count; i++)
            {
                var z = _zones[i];
                if (z.CooldownRemaining > 0f) { z.CooldownRemaining -= dt; continue; }
                bool near = Vector3.Distance(player.transform.position, z.transform.position) < z.Radius + 14f;
                bool inside = near && z.IsPlayerInside;

                if (z.Type == ActivityType.SpeedTrap)
                {
                    if (inside) _speedTrapMax = Mathf.Max(_speedTrapMax, speedKmh);
                    else if (_speedTrapMax > 0f)
                    {
                        if (_speedTrapMax >= z.Target) Award(z, _speedTrapMax, 0f, 0f, $"{_speedTrapMax:0} KM/H");
                        _speedTrapMax = 0f;
                    }
                }
                else if (z.Type == ActivityType.DriftZone)
                {
                    if (inside && player.Physics.IsDrifting) _driftAccum += Mathf.Abs(player.Physics.DriftAngleDeg) * speedKmh * dt * 0.08f;
                    else if (!inside && _driftAccum > 0f)
                    {
                        if (_driftAccum >= z.Target * 0.25f) Award(z, _driftAccum, 0f, 0f, $"{_driftAccum:0} PTS");
                        _driftAccum = 0f;
                    }
                }
                else if (z.Type == ActivityType.DangerSign && !airborne && _wasAirborne && _airtime > 0.4f)
                {
                    if (near)
                    {
                        float dist = MathUtil.MagnitudeXZ(player.transform.position - _takeoffPos);
                        float score = dist * 3f + _airtime * 180f;
                        if (score >= z.Target) Award(z, score, dist, _airtime, $"{dist:0}m  {_airtime:0.0}s AIR");
                    }
                }
            }

            if (!airborne && _wasAirborne) _airtime = 0f;
            _wasAirborne = airborne;
        }

        private void Award(ActivityZone z, float score, float distance, float airtime, string detail)
        {
            int currency = Mathf.RoundToInt(Mathf.Clamp(score * 1.4f, 250f, 6000f));
            int xp = Mathf.RoundToInt(Mathf.Clamp(score * 0.25f, 80f, 1400f));
            _economy.Award(currency, xp, 5, z.Type.ToString().ToUpperInvariant());
            z.CooldownRemaining = 22f;
            EventBus.Publish(new ActivityScoredEvent
            {
                ActivityType = (byte)z.Type,
                Score = score,
                Distance = distance,
                Airtime = airtime
            });
            EventBus.Publish(new ToastEvent { Title = z.Type.ToString().ToUpperInvariant() + " COMPLETE", Detail = detail, Duration = 2.2f });
            VelocityX.Audio.AudioManager.PlayOneShot(VelocityX.Audio.SoundLibrary.Instance.CheckpointChime, 0.85f);
        }

        public int GetZonePositions(Vector3[] buffer, byte[] types)
        {
            int n = 0;
            for (int i = 0; i < _zones.Count && n < buffer.Length; i++)
            {
                buffer[n] = _zones[i].transform.position;
                types[n] = (byte)_zones[i].Type;
                n++;
            }
            return n;
        }

        /// <summary>Captures a photo-mode screenshot into persistent storage.</summary>
        public void CapturePhoto()
        {
            if (_photoCooldown > 0f) return;
            _photoCooldown = 1.5f;
            string dir = System.IO.Path.Combine(Application.persistentDataPath, "Photos");
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, $"velocity_x_{System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.png");
            ScreenCapture.CaptureScreenshot(path);
            ServiceLocator.Get<SaveManager>()?.Profile.PhotosTaken++;
            ServiceLocator.Get<SaveManager>()?.MarkDirty();
            EventBus.Publish(new PhotoCapturedEvent { Path = path });
            EventBus.Publish(new ToastEvent { Title = "PHOTO SAVED", Detail = path, Duration = 2f });
        }
    }
}
