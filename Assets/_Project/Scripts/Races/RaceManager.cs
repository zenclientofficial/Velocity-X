using System;
using System.Collections.Generic;
using UnityEngine;
using VelocityX.AI;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.Races
{
    /// <summary>
    /// Event state machine: countdown, checkpoint sequencing, lap/time tracking,
    /// wrong-way detection, AI racers, position ranking and economy rewards.
    /// </summary>
    public sealed class RaceManager : IService, ServiceLocator.ITickable
    {
        public const byte StateIdle = 0, StateCountdown = 1, StateRunning = 2, StateFinished = 3, StateFailed = 4;

        private readonly RoadGraph _graph;
        private readonly EconomySystem _economy;
        private readonly ActivityManager _activities;
        private readonly GarageManager _garage;
        private readonly List<Checkpoint> _checkpoints = new List<Checkpoint>(16);
        private readonly List<AIRacer> _aiRacers = new List<AIRacer>(6);

        private RaceEventConfig _activeEvent;
        private byte _state = StateIdle;
        private int _nextCheckpoint;
        private float _elapsed;
        private float _countdown = 3.5f;
        private float _wrongWayTimer;
        private bool _wrongWay;
        private bool _worldActive;
        private int _position = 1;
        private float _lastSplit;

        public int Priority => 0;
        public byte State => _state;
        public RaceEventConfig ActiveEvent => _activeEvent;
        public float Elapsed => _elapsed;
        public float Countdown => _countdown;
        public int Position => _position;
        public bool IsActive => _state == StateCountdown || _state == StateRunning;
        public int CheckpointCount => _checkpoints.Count;
        public int NextCheckpoint => _nextCheckpoint;

        public RaceManager(RoadGraph graph, EconomySystem economy, ActivityManager activities, GarageManager garage)
        {
            _graph = graph;
            _economy = economy;
            _activities = activities;
            _garage = garage;
        }

        public void Initialize() { }
        public void Shutdown() => Cleanup();
        public void SetWorldActive(bool active)
        {
            _worldActive = active;
            if (!active) Cleanup();
        }

        public void StartEvent(RaceEventConfig cfg)
        {
            if (cfg == null || !_worldActive) return;
            Cleanup();
            _activeEvent = cfg;
            _state = StateCountdown;
            _countdown = 3.5f;
            _elapsed = 0f;
            _nextCheckpoint = 0;
            _wrongWayTimer = 0f;
            _wrongWay = false;
            _position = 1;

            if (cfg.TimeOfDayOverride >= 0f)
                ServiceLocator.Get<WorldClock>()?.SetTimeOfDay(cfg.TimeOfDayOverride);
            if (cfg.WeatherOverride >= 0f)
                ServiceLocator.Get<WeatherSystem>()?.TransitionToIndex(Mathf.RoundToInt(cfg.WeatherOverride));

            _activities.SetSuspended(true);
            GenerateCheckpoints(cfg);
            PositionPlayerAtStart(cfg);
            SpawnAIRacers(cfg);
            PublishState();
            EventBus.Publish(new ToastEvent { Title = cfg.DisplayName.ToUpperInvariant(), Detail = cfg.Description, Duration = 3f });
        }

        public void AbortEvent()
        {
            if (_state == StateIdle) return;
            _state = StateFailed;
            Cleanup();
            PublishState();
            EventBus.Publish(new ToastEvent { Title = "EVENT ABORTED", Detail = string.Empty, Duration = 1.4f });
        }

        public void OnTick(float dt)
        {
            if (!_worldActive || _activeEvent == null) return;
            var player = _garage.PlayerVehicle;
            if (player == null) return;

            if (_state == StateCountdown)
            {
                _countdown -= dt;
                if (_countdown <= 0f)
                {
                    _state = StateRunning;
                    _elapsed = 0f;
                    PublishState();
                }
                return;
            }
            if (_state != StateRunning) return;

            _elapsed += dt;
            if (_elapsed > _activeEvent.TimeLimit)
            {
                Finish(false, "TIME EXPIRED");
                return;
            }

            // Wrong-way detection relative to current checkpoint direction.
            if (_nextCheckpoint < _checkpoints.Count)
            {
                var cp = _checkpoints[_nextCheckpoint];
                Vector3 toCp = cp.transform.position - player.transform.position;
                float dist = toCp.magnitude;
                float facing = Vector3.Dot(player.transform.forward, cp.GateForward);
                bool ww = dist < 85f && facing < -0.35f && player.SpeedKmh > 12f;
                _wrongWayTimer += dt;
                if (_wrongWayTimer > 0.2f)
                {
                    _wrongWayTimer = 0f;
                    if (ww != _wrongWay)
                    {
                        _wrongWay = ww;
                        EventBus.Publish(new WrongWayEvent { WrongWay = ww });
                    }
                }
            }

            CheckCheckpointProximity(player);
            UpdateRank(player);
        }

        private void CheckCheckpointProximity(VehicleController player)
        {
            if (_nextCheckpoint >= _checkpoints.Count) return;
            Checkpoint cp = _checkpoints[_nextCheckpoint];
            Vector3 to = player.transform.position - cp.transform.position;
            Vector3 local = cp.transform.InverseTransformPoint(player.transform.position);
            bool crossed = Mathf.Abs(local.z) < 6f && Mathf.Abs(local.x) < cp.Width * 0.5f + 3f
                        && Vector3.Dot(player.transform.forward, cp.GateForward) > 0f;
            if (!crossed && to.magnitude > 12f) return;

            cp.Passed = true;
            _lastSplit = _elapsed;
            EventBus.Publish(new CheckpointPassedEvent
            {
                Index = cp.Index,
                Total = _checkpoints.Count,
                Elapsed = _elapsed,
                WrongWay = false
            });
            _nextCheckpoint++;
            EventBus.Publish(new ToastEvent
            {
                Title = $"CHECKPOINT {cp.Index + 1}/{cp.Total}",
                Detail = $"{_elapsed:0.00}s (split {_elapsed - _lastSplit:0.00}s)",
                Duration = 1.1f
            });
            HighlightCurrent();

            if (_nextCheckpoint >= _checkpoints.Count)
                Finish(true, "EVENT COMPLETE");
        }

        private void UpdateRank(VehicleController player)
        {
            int rank = 1;
            for (int i = 0; i < _aiRacers.Count; i++)
                if (_aiRacers[i].Progress > _nextCheckpoint) rank++;
            if (rank != _position)
            {
                _position = rank;
                PublishState();
            }
        }

        private void Finish(bool success, string message)
        {
            if (_state != StateRunning) return;
            _state = success ? StateFinished : StateFailed;
            if (success)
            {
                float timeBonus = Mathf.RoundToInt(Mathf.Max(0f, _activeEvent.TimeLimit - _elapsed) * 8f);
                int posBonus = Mathf.Max(0, 4 - _position) * 1200;
                _economy.Award(_activeEvent.RewardCurrency + timeBonus + posBonus,
                    _activeEvent.RewardXP + posBonus / 2,
                    _activeEvent.RewardReputation, message);
                _economy.RecordEventResult(_activeEvent.EventId, _elapsed, 0f, true);
                VelocityX.Audio.AudioManager.PlayOneShot(VelocityX.Audio.SoundLibrary.Instance.CheckpointChime, 1f);
            }
            else EventBus.Publish(new ToastEvent { Title = "EVENT FAILED", Detail = message, Duration = 2.4f });

            _activities.SetSuspended(false);
            Cleanup();
            PublishState();
        }

        private void HighlightCurrent()
        {
            for (int i = 0; i < _checkpoints.Count; i++)
                _checkpoints[i].SetActiveGate(i == _nextCheckpoint);
        }

        private void GenerateCheckpoints(RaceEventConfig cfg)
        {
            int count = cfg.Type == RaceEventType.Circuit ? 12 : 8;
            float span = Mathf.Clamp(cfg.EndT - cfg.StartT, 0.1f, 0.95f);
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Clamp01(cfg.StartT + span * ((i + 1) / (float)count));
                RoadSample s = _graph.SampleSegment(cfg.SegmentIndex, t);
                var go = new GameObject($"Checkpoint_{i}");
                var cp = go.AddComponent<Checkpoint>();
                cp.Configure(i, count, s.Position, s.Forward, s.Width, cfg.EventId);
                cp.SetActiveGate(i == 0);
                _checkpoints.Add(cp);
            }
        }

        private void PositionPlayerAtStart(RaceEventConfig cfg)
        {
            var player = _garage.PlayerVehicle;
            if (player == null) return;
            RoadSample s = _graph.SampleSegment(cfg.SegmentIndex, cfg.StartT);
            player.Teleport(s.Position + Vector3.up * 0.25f, Quaternion.LookRotation(s.Forward, Vector3.up));
            player.Repair();
            _garage.RememberSafePosition(s.Position + Vector3.up * 0.25f, Quaternion.LookRotation(s.Forward, Vector3.up));
        }

        private void SpawnAIRacers(RaceEventConfig cfg)
        {
            if (!cfg.EnableAI || cfg.AIRacerCount <= 0) return;
            var path = new List<Vector3>(32);
            int steps = 40;
            for (int i = 0; i <= steps; i++)
                path.Add(_graph.SampleSegment(cfg.SegmentIndex,
                    Mathf.Clamp01(cfg.StartT + (cfg.EndT - cfg.StartT) * i / steps)).Position);

            for (int i = 0; i < cfg.AIRacerCount; i++)
            {
                var cfgCar = ConfigCatalog.GetCar((i + 1) % Mathf.Max(1, ConfigCatalog.Cars.Length));
                if (cfgCar == null) continue;
                var go = new GameObject("VX_AIRacer_" + i);
                var racer = go.AddComponent<AIRacer>();
                racer.Initialize(cfgCar, path.ToArray(), 0.5f + i * 0.12f, false, 0.15f);
                _aiRacers.Add(racer);
            }
        }

        private void Cleanup()
        {
            for (int i = 0; i < _checkpoints.Count; i++)
                if (_checkpoints[i] != null) UnityEngine.Object.Destroy(_checkpoints[i].gameObject);
            _checkpoints.Clear();
            for (int i = 0; i < _aiRacers.Count; i++)
                if (_aiRacers[i] != null) UnityEngine.Object.Destroy(_aiRacers[i].gameObject);
            _aiRacers.Clear();
            _activities.SetSuspended(false);
            EventBus.Publish(new WrongWayEvent { WrongWay = false });
        }

        private void PublishState()
        {
            EventBus.Publish(new RaceStateEvent
            {
                State = _state,
                EventName = _activeEvent != null ? _activeEvent.DisplayName : string.Empty,
                TimeRemaining = _activeEvent != null ? Mathf.Max(0f, _activeEvent.TimeLimit - _elapsed) : 0f,
                Position = _position
            });
        }
    }
}
