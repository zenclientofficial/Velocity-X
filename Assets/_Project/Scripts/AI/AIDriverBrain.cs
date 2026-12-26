using UnityEngine;
using VelocityX.Core;

namespace VelocityX.AI
{
    public struct AIDriveCommand
    {
        public float Throttle;
        public float Brake;
        public float Steer;
        public float Handbrake;
        public float Nitro;
    }

    /// <summary>
    /// Allocation-free pure-pursuit path follower with curvature-based corner braking,
    /// used by both competitive AI racers and lane-following traffic.
    /// </summary>
    public sealed class AIDriverBrain
    {
        private Vector3[] _path;
        private int _index;
        private float _lookahead = 13f;
        private float _maxSpeed = 42f;
        private float _cornerCaution = 26f;
        private bool _loop;

        public int CurrentIndex => _index;
        public bool Finished => _path != null && !_loop && _index >= _path.Length - 1;

        public void SetPath(Vector3[] path, bool loop, float maxSpeed, float lookahead = 13f, float cornerCaution = 26f)
        {
            _path = path;
            _loop = loop;
            _maxSpeed = maxSpeed;
            _lookahead = lookahead;
            _cornerCaution = cornerCaution;
            _index = 0;
        }

        public void ResetIndex() => _index = 0;

        public AIDriveCommand Evaluate(Vector3 position, Vector3 forward, float speed, float dt, out bool finished)
        {
            finished = false;
            AIDriveCommand cmd = default;
            if (_path == null || _path.Length < 2) return cmd;

            // Advance waypoint index progressively (never scan whole path).
            int maxAdvance = 6;
            while (_index < _path.Length - 1 && maxAdvance-- > 0)
            {
                Vector3 toWp = _path[_index] - position;
                toWp.y = 0f;
                if (toWp.sqrMagnitude < _lookahead * _lookahead || Vector3.Dot(toWp, forward) > 0f && toWp.magnitude < _lookahead * 1.8f)
                    _index++;
                else break;
            }
            if (Finished) { finished = true; cmd.Brake = 1f; return cmd; }
            if (_loop && _index >= _path.Length) _index = 0;

            int targetIdx = Mathf.Min(_index + 2, _path.Length - 1);
            Vector3 target = _path[targetIdx];
            Vector3 toTarget = target - position;
            toTarget.y = 0f;
            float angle = MathUtil.SteerAngleTo(forward, toTarget);
            cmd.Steer = Mathf.Clamp(angle * 2.1f, -1f, 1f);

            // Estimate upcoming curvature from 3 consecutive waypoints.
            float curvature = 0f;
            int c0 = Mathf.Max(0, _index - 1), c1 = Mathf.Min(_path.Length - 2, _index + 2), c2 = Mathf.Min(_path.Length - 1, _index + 4);
            Vector3 d1 = _path[c1] - _path[c0]; d1.y = 0f;
            Vector3 d2 = _path[c2] - _path[c1]; d2.y = 0f;
            if (d1.sqrMagnitude > 0.1f && d2.sqrMagnitude > 0.1f)
                curvature = Mathf.Abs(MathUtil.SteerAngleTo(d1.normalized, d2.normalized));

            float cornerSpeed = _maxSpeed / (1f + curvature * _cornerCaution);
            float targetSpeed = Mathf.Max(7f, cornerSpeed) * (1f - Mathf.Clamp01(Mathf.Abs(angle)) * 0.22f);
            float err = targetSpeed - speed;
            cmd.Throttle = Mathf.Clamp01(err * 0.22f + 0.12f);
            cmd.Brake = Mathf.Clamp01(-err * 0.16f);
            cmd.Handbrake = curvature > 0.65f && speed > 22f ? 0.5f : 0f;
            cmd.Nitro = curvature < 0.06f && err > 6f ? 1f : 0f;
            return cmd;
        }
    }
}
