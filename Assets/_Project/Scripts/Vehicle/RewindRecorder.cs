using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Forza-style time-back rewind. Fixed-size ring buffer of 6 seconds @ 30 Hz
    /// capturing transform, rigidbody velocity, damage and tire state. Zero allocations.
    /// </summary>
    public sealed class RewindRecorder
    {
        private struct Frame
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Velocity;
            public Vector3 AngularVelocity;
            public float Integrity;
            public float EngineHealth;
            public float Nitro;
            public byte Tire0, Tire1, Tire2, Tire3;
        }

        private readonly VehicleController _owner;
        private readonly Frame[] _frames = new Frame[GameConstants.RewindMaxFrames];
        private int _head;
        private int _count;
        private float _recordAccum;
        private float _playAccum;
        private int _playIndex;
        private bool _active;

        public bool IsActive => _active;
        public int BufferedFrames => _count;

        public RewindRecorder(VehicleController owner) => _owner = owner;

        public void OnFixedTick(float dt)
        {
            if (_active) return;
            _recordAccum += dt;
            float interval = 1f / GameConstants.RewindSampleHz;
            if (_recordAccum < interval) return;
            _recordAccum -= interval;
            RecordFrame();
        }

        private void RecordFrame()
        {
            var rb = _owner.Rigidbody;
            var dmg = _owner.Damage;
            var tires = _owner.Tires;
            var phys = _owner.Physics;
            Frame f = default;
            f.Position = _owner.transform.position;
            f.Rotation = _owner.transform.rotation;
            f.Velocity = rb != null ? rb.linearVelocity : Vector3.zero;
            f.AngularVelocity = rb != null ? rb.angularVelocity : Vector3.zero;
            f.Integrity = dmg != null ? dmg.Integrity : 100f;
            f.EngineHealth = dmg != null ? dmg.EngineHealth : 100f;
            f.Nitro = phys != null ? phys.NitroCharge : 100f;
            if (tires != null)
            {
                f.Tire0 = (byte)tires.States[0];
                f.Tire1 = (byte)tires.States[1];
                f.Tire2 = (byte)tires.States[2];
                f.Tire3 = (byte)tires.States[3];
            }
            else
            {
                f.Tire0 = f.Tire1 = f.Tire2 = f.Tire3 = 0;
            }
            _frames[_head] = f;
            _head = (_head + 1) % _frames.Length;
            if (_count < _frames.Length) _count++;
        }

        public void Begin()
        {
            if (_count < 3) return;
            _active = true;
            _playAccum = 0f;
            _playIndex = (_head - 1 + _frames.Length) % _frames.Length;
            EventBus.Publish(new RewindEvent { Active = true, Remaining = _count / (float)GameConstants.RewindSampleHz });
        }

        public void OnTick(float dt, bool hold)
        {
            if (!_active) return;
            if (!hold || _count <= 1)
            {
                Stop();
                return;
            }
            _playAccum += dt;
            float step = 1f / (GameConstants.RewindSampleHz * 2.4f); // 2.4x rewind speed
            int steps = 0;
            while (_playAccum >= step && _count > 1 && steps < 8)
            {
                _playAccum -= step;
                ApplyFrame(_frames[_playIndex]);
                _playIndex = (_playIndex - 1 + _frames.Length) % _frames.Length;
                _count--;
                steps++;
            }
            EventBus.Publish(new RewindEvent { Active = true, Remaining = _count / (float)GameConstants.RewindSampleHz });
        }

        private void ApplyFrame(Frame f)
        {
            var rb = _owner.Rigidbody;
            if (rb != null)
            {
                rb.position = f.Position;
                rb.rotation = f.Rotation;
                rb.linearVelocity = f.Velocity;
                rb.angularVelocity = f.AngularVelocity;
                rb.WakeUp();
            }
            _owner.transform.SetPositionAndRotation(f.Position, f.Rotation);
            if (_owner.Physics != null) _owner.Physics.NitroCharge = f.Nitro;
            _owner.Tires?.RestoreStates(f.Tire0, f.Tire1, f.Tire2, f.Tire3);
            if (_owner.Damage != null) _owner.Damage.RestoreSnapshot(f.Integrity, f.EngineHealth);
            _owner.CameraRig?.SnapToTarget();
        }

        public void Stop()
        {
            if (!_active) return;
            _active = false;
            _count = 0;
            _head = 0;
            EventBus.Publish(new RewindEvent { Active = false, Remaining = 0f });
        }
    }
}
