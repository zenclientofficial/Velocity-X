using UnityEngine;
using VelocityX.Core;
using VelocityX.Streaming;
using VelocityX.Vehicle;
using VelocityX.World;

namespace VelocityX.AI
{
    /// <summary>
    /// Pooled traffic vehicle with lane-following, forward collision braking, overtaking
    /// and ground-aligned motion. Kinematic (no Rigidbody) for mobile performance.
    /// </summary>
    public sealed class TrafficVehicle : MonoBehaviour, IPoolable
    {
        private RoadGraph _graph;
        private int _segment;
        private float _t;
        private int _lane;
        private float _direction = 1f;
        private float _speed = 12f;
        private float _targetSpeed = 14f;
        private float _brakeLightTimer;
        private bool _braking;
        private MeshRenderer[] _tailLights;

        public ObjectPool<TrafficVehicle> Pool { get; set; }
        public Vector3 Position => transform.position;
        public float Speed => _speed;
        public int Segment => _segment;
        public float T => _t;

        private void Awake()
        {
            BuildVisual();
            gameObject.layer = GameConstants.LayerTraffic;
            gameObject.tag = GameConstants.TagTraffic;
        }

        private void BuildVisual()
        {
            if (transform.childCount > 0) return;
            float w = 1.85f, l = 4.3f, h = 1.32f;
            AddBox("Body", new Vector3(w, 0.62f, l), new Vector3(0f, 0.62f, 0f),
                MaterialLibrary.Get("TrafficPaint", MaterialLibrary.LitShader, new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.7f));
            AddBox("Cabin", new Vector3(w * 0.82f, 0.52f, l * 0.48f), new Vector3(0f, 1.12f, -0.15f),
                MaterialLibrary.Glass());
            _tailLights = new MeshRenderer[2];
            for (int s = -1; s <= 1; s += 2)
            {
                AddBox("Head_" + s, new Vector3(0.32f, 0.12f, 0.06f), new Vector3(s * 0.62f, 0.62f, l * 0.5f),
                    MaterialLibrary.Headlight());
                _tailLights[s > 0 ? 1 : 0] = AddBox("Tail_" + s, new Vector3(0.34f, 0.12f, 0.06f),
                    new Vector3(s * 0.62f, 0.62f, -l * 0.5f), MaterialLibrary.Taillight(false));
            }
            var wheelMesh = MeshBuilder.CreateWheelMesh(0.32f, 0.22f, 10);
            for (int i = 0; i < 4; i++)
            {
                int sx = i % 2 == 0 ? -1 : 1;
                int sz = i < 2 ? 1 : -1;
                var go = new GameObject("Wheel_" + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(sx * 0.84f, 0.32f, sz * 1.35f);
                go.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Tire();
            }
        }

        private MeshRenderer AddBox(string name, Vector3 size, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = MeshBuilder.CreateBox(size);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return mr;
        }

        public void Configure(RoadGraph graph, int segment, float t, int lane, float direction, float speedLimit)
        {
            _graph = graph;
            _segment = Mathf.Clamp(segment, 0, graph.SegmentCount - 1);
            _t = Mathf.Clamp01(t);
            _lane = lane;
            _direction = direction >= 0f ? 1f : -1f;
            _targetSpeed = Mathf.Clamp(speedLimit * 0.45f * (0.8f + Random.value * 0.4f), 7f, 24f);
            _speed = _targetSpeed * 0.85f;
            UpdateTransform(true);
        }

        public void OnTick(float dt, Vector3 playerPos, TrafficManager manager)
        {
            if (_graph == null) return;
            var seg = _graph.Segments[_segment];
            _t += _direction * (_speed / Mathf.Max(1f, seg.Length)) * dt;
            if (_t > 1f || _t < 0f)
            {
                _t = Mathf.Repeat(_t, 1f);
            }

            Vector3 fwd = transform.forward;
            float blockedDist = manager.BlockedDistance(transform.position, fwd, 26f, this);
            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            float playerDist = player != null && Vector3.Dot(player.transform.position - transform.position, fwd) > 0f
                ? Vector3.Distance(player.transform.position, transform.position) : 999f;

            float stopDist = Mathf.Min(blockedDist, playerDist);
            float desiredSpeed = _targetSpeed;
            if (stopDist < 18f) desiredSpeed *= Mathf.Clamp01((stopDist - 3f) / 15f);
            _braking = desiredSpeed < _speed - 1f;
            _speed = Mathf.MoveTowards(_speed, desiredSpeed, (_braking ? 14f : 4.5f) * dt);

            // Overtake: switch to adjacent lane when blocked and clear.
            if (blockedDist < 12f && seg.Lanes > 2)
            {
                int newLane = Mathf.Clamp(_lane + (_direction > 0 ? 1 : -1), 0, seg.Lanes - 1);
                if (newLane != _lane)
                {
                    Vector3 candidate = _graph.GetLanePoint(_segment, Mathf.Clamp01(_t + 0.01f), newLane);
                    if (manager.BlockedDistance(candidate, fwd, 18f, this) > 18f)
                        _lane = newLane;
                }
            }

            UpdateTransform(false);
            if (_braking)
            {
                _brakeLightTimer = 0.15f;
                Material mat = MaterialLibrary.Taillight(true);
                if (_tailLights != null)
                    for (int i = 0; i < _tailLights.Length; i++)
                        if (_tailLights[i] != null) _tailLights[i].sharedMaterial = mat;
            }
            else if (_brakeLightTimer > 0f)
            {
                _brakeLightTimer -= dt;
                if (_brakeLightTimer <= 0f)
                {
                    Material mat = MaterialLibrary.Taillight(false);
                    if (_tailLights != null)
                        for (int i = 0; i < _tailLights.Length; i++)
                            if (_tailLights[i] != null) _tailLights[i].sharedMaterial = mat;
                }
            }
        }

        private void UpdateTransform(bool snap)
        {
            Vector3 pos = _graph.GetLanePoint(_segment, _t, _lane);
            Vector3 fwd = s.Forward * _direction;
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
            if (snap) transform.SetPositionAndRotation(pos, rot);
            else
            {
                transform.position = Vector3.Lerp(transform.position, pos, 0.35f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 0.12f);
            }
        }

        public void OnAcquired() { _brakeLightTimer = 0f; }
        public void OnReleased()
        {
            _graph = null;
            _braking = false;
            _brakeLightTimer = 0f;
        }
    }
}
