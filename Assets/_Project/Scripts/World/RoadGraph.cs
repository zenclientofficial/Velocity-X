using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.World
{
    public enum ZoneId : byte { City = 0, Highway = 1, Coast = 2, Mountain = 3, Industrial = 4 }

    public struct RoadSegment
    {
        public Vector3[] Points;
        public float[] Distances;      // cumulative arc length per point
        public float Length;
        public float Width;
        public int Lanes;
        public float SpeedLimit;       // m/s
        public ZoneId Zone;
        public bool IsTunnel;
        public bool IsRamp;
        public bool IsLoop;
        public Vector3 BoundsCenter;
        public float BoundsRadius;
    }

    public struct RoadSample
    {
        public Vector3 Position;
        public Vector3 Forward;
        public Vector3 Right;
        public float Width;
        public int SegmentIndex;
        public float T;                // 0..1 along segment
    }

    /// <summary>
    /// Deterministic, allocation-light road network for the open world:
    /// highway loop, city avenues, coastal Boulevard, mountain switchbacks, tunnel & jump ramps.
    /// Every world system (streaming, traffic, races, activities, AI) queries this graph.
    /// </summary>
    public sealed class RoadGraph : IService
    {
        private readonly List<RoadSegment> _segments = new List<RoadSegment>(64);
        private readonly int _seed;
        public int Priority => -50;
        public IReadOnlyList<RoadSegment> Segments => _segments;
        public int SegmentCount => _segments.Count;

        public RoadGraph(int seed)
        {
            _seed = seed;
            BuildNetwork();
        }

        public void Initialize() { }
        public void Shutdown() { }

        // -----------------------------------------------------------------
        // Analytic terrain elevation (shared by terrain mesh and road placement)
        // -----------------------------------------------------------------
        public float ElevationAt(float x, float z)
        {
            float mountainMask = MathUtil.SmoothStep(250f, 1450f, x) * MathUtil.SmoothStep(150f, 1250f, z);
            float ridge = MathUtil.Fbm2D(x * 0.0012f, z * 0.0012f, _seed + 31, 3);
            float foothills = mountainMask * (18f + ridge * 95f);
            float coastDip = -MathUtil.SmoothStep(400f, 1600f, -z) * 1.8f;
            float cityFlat = 1f - MathUtil.SmoothStep(500f, 1200f, Mathf.Sqrt(x * x + z * z));
            return (foothills + coastDip) * (1f - cityFlat * 0.92f);
        }

        public static ZoneId ZoneAt(float x, float z)
        {
            if (x > 350f && z > 350f) return ZoneId.Mountain;
            if (z < -650f) return ZoneId.Coast;
            if (x < -650f) return ZoneId.Industrial;
            float r = Mathf.Sqrt(x * x + z * z);
            if (r > 950f) return ZoneId.Highway;
            return ZoneId.City;
        }

        // -----------------------------------------------------------------
        // Queries
        // -----------------------------------------------------------------
        public RoadSample SampleSegment(int segIndex, float t)
        {
            var seg = _segments[MathUtil.ClampInt(segIndex, 0, _segments.Count - 1)];
            t = Mathf.Clamp01(t);
            float target = t * seg.Length;
            int i = 0;
            while (i < seg.Distances.Length - 2 && seg.Distances[i + 1] < target) i++;
            float segLen = Mathf.Max(0.0001f, seg.Distances[i + 1] - seg.Distances[i]);
            float localT = Mathf.Clamp01((target - seg.Distances[i]) / segLen);
            Vector3 pos = Vector3.Lerp(seg.Points[i], seg.Points[i + 1], localT);
            Vector3 dir = (seg.Points[i + 1] - seg.Points[i]);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();
            return new RoadSample
            {
                Position = pos,
                Forward = dir,
                Right = new Vector3(-dir.z, 0f, dir.x),
                Width = seg.Width,
                SegmentIndex = segIndex,
                T = t
            };
        }

        /// <summary>Finds nearest point on the road network without allocating.</summary>
        public RoadSample FindNearest(Vector3 position, out float distance)
        {
            distance = float.MaxValue;
            RoadSample best = default;
            int bestSeg = 0;
            float bestT = 0f;
            float bestSq = float.MaxValue;

            for (int s = 0; s < _segments.Count; s++)
            {
                var seg = _segments[s];
                float dx = position.x - seg.BoundsCenter.x;
                float dz = position.z - seg.BoundsCenter.z;
                float bound = seg.BoundsRadius + 60f;
                if (dx * dx + dz * dz > bound * bound) continue;

                for (int i = 0; i < seg.Points.Length - 1; i++)
                {
                    Vector3 a = seg.Points[i], b = seg.Points[i + 1];
                    float abx = b.x - a.x, abz = b.z - a.z;
                    float lenSq = abx * abx + abz * abz;
                    float t = lenSq > 0.0001f
                        ? Mathf.Clamp01(((position.x - a.x) * abx + (position.z - a.z) * abz) / lenSq)
                        : 0f;
                    float px = a.x + abx * t, pz = a.z + abz * t;
                    float ddx = position.x - px, ddz = position.z - pz;
                    float dSq = ddx * ddx + ddz * ddz;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        bestSeg = s;
                        bestT = (seg.Distances[i] + t * (seg.Distances[i + 1] - seg.Distances[i])) / Mathf.Max(0.001f, seg.Length);
                    }
                }
            }
            distance = Mathf.Sqrt(bestSq);
            best = SampleSegment(bestSeg, bestT);
            return best;
        }

        public float DistanceToNearestRoad(Vector3 position, out float halfWidth, out int segmentIndex)
        {
            RoadSample s = FindNearest(position, out float dist);
            halfWidth = s.Width * 0.5f;
            segmentIndex = s.SegmentIndex;
            return dist;
        }

        public Vector3 GetLanePoint(int segmentIndex, float t, int lane)
        {
            RoadSample s = SampleSegment(segmentIndex, t);
            var seg = _segments[s.SegmentIndex];
            float laneWidth = seg.Width / Mathf.Max(1, seg.Lanes);
            float offset = (lane + 0.5f - seg.Lanes * 0.5f) * laneWidth;
            return s.Position + s.Right * offset + Vector3.up * 0.12f;
        }

        /// <summary>Returns a grid of spawn transforms aligned with the main highway straightaway.</summary>
        public void GetStartGrid(int count, out Vector3[] positions, out Quaternion[] rotations)
        {
            positions = new Vector3[count];
            rotations = new Quaternion[count];
            // Segment 0 is the highway south straightaway.
            RoadSample start = SampleSegment(0, 0.04f);
            for (int i = 0; i < count; i++)
            {
                int row = i / 2;
                int col = i % 2;
                float t = Mathf.Clamp01(0.04f - row * 0.006f);
                RoadSample s = SampleSegment(0, t);
                Vector3 lateral = s.Right * (col == 0 ? -3.2f : 3.2f);
                positions[i] = s.Position + lateral + Vector3.up * 0.25f;
                rotations[i] = Quaternion.LookRotation(s.Forward, Vector3.up);
            }
        }

        public List<Vector3> GenerateCircuitPath(int samplesPerSegment = 8)
        {
            var path = new List<Vector3>(_segments[0].Points.Length * samplesPerSegment);
            for (int i = 0; i < _segments[0].Points.Length; i++)
                path.Add(_segments[0].Points[i] + Vector3.up * 0.15f);
            return path;
        }

        // -----------------------------------------------------------------
        // Deterministic network construction
        // -----------------------------------------------------------------
        private void BuildNetwork()
        {
            _segments.Clear();

            // 1. Highway loop (closed, 4 lanes, ~9km) with tunnel on the east arc.
            var highway = new List<Vector3>(96);
            const int steps = 88;
            for (int i = 0; i <= steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 2f;
                float rx = 1480f + Mathf.Sin(a * 3f) * 120f;
                float rz = 1320f + Mathf.Cos(a * 2f) * 90f;
                float x = Mathf.Cos(a) * rx;
                float z = Mathf.Sin(a) * rz;
                float y = ElevationAt(x, z) + 0.12f;
                highway.Add(new Vector3(x, y, z));
            }
            AddSegment(highway.ToArray(), 22f, 4, 44f, ZoneId.Highway, true, false, false);

            // 2. City avenues: N-S and E-W grid.
            for (int g = -3; g <= 3; g++)
            {
                float c = g * 185f;
                var ns = new List<Vector3>(24);
                var ew = new List<Vector3>(24);
                for (int i = 0; i <= 20; i++)
                {
                    float v = -680f + i * 68f;
                    ns.Add(new Vector3(c, ElevationAt(c, v) + 0.12f, v));
                    ew.Add(new Vector3(v, ElevationAt(v, c) + 0.12f, c));
                }
                AddSegment(ns.ToArray(), 13f, 2, 16f, ZoneId.City, false, false, false);
                AddSegment(ew.ToArray(), 13f, 2, 16f, ZoneId.City, false, false, false);
            }

            // 3. Coastal boulevard (sweeping S-curve with a jump ramp).
            var coast = new List<Vector3>(40);
            for (int i = 0; i <= 36; i++)
            {
                float t = i / 36f;
                float x = Mathf.Lerp(-1250f, 1250f, t);
                float z = -780f - Mathf.Sin(t * Mathf.PI * 2f) * 190f;
                float y = ElevationAt(x, z) + 0.12f;
                coast.Add(new Vector3(x, y, z));
            }
            AddSegment(coast.ToArray(), 16f, 3, 30f, ZoneId.Coast, false, false, false);

            // 4. Mountain switchbacks climbing into the NE ridge.
            var mountain = new List<Vector3>(60);
            for (int i = 0; i <= 56; i++)
            {
                float t = i / 56f;
                float x = 380f + t * 950f + Mathf.Sin(t * Mathf.PI * 6f) * 160f;
                float z = 320f + t * 820f + Mathf.Cos(t * Mathf.PI * 6f) * 140f;
                mountain.Add(new Vector3(x, ElevationAt(x, z) + 0.12f, z));
            }
            AddSegment(mountain.ToArray(), 11f, 2, 22f, ZoneId.Mountain, false, false, false);

            // 5. Industrial connector (west).
            var industrial = new List<Vector3>(30);
            for (int i = 0; i <= 26; i++)
            {
                float t = i / 26f;
                float x = -720f - Mathf.Sin(t * Mathf.PI) * 260f;
                float z = Mathf.Lerp(-620f, 620f, t);
                industrial.Add(new Vector3(x, ElevationAt(x, z) + 0.12f, z));
            }
            AddSegment(industrial.ToArray(), 15f, 2, 24f, ZoneId.Industrial, false, false, false);

            // 6. Dedicated stunt jump ramp near the coast start.
            var ramp = new List<Vector3>(10);
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                float x = -320f + t * 130f;
                float z = -920f;
                float lift = t * t * 9.5f;
                ramp.Add(new Vector3(x, ElevationAt(x, z) + 0.12f + lift, z));
            }
            AddSegment(ramp.ToArray(), 12f, 2, 28f, ZoneId.Coast, false, true, false);

            // 7. Harbor loop (short circuit for sprints / time trials).
            var harbor = new List<Vector3>(48);
            for (int i = 0; i <= 44; i++)
            {
                float a = i / 44f * Mathf.PI * 2f;
                float x = -900f + Mathf.Cos(a) * 340f;
                float z = -420f + Mathf.Sin(a) * 280f;
                harbor.Add(new Vector3(x, ElevationAt(x, z) + 0.12f, z));
            }
            AddSegment(harbor.ToArray(), 14f, 2, 22f, ZoneId.Industrial, false, false, true);
        }

        private void AddSegment(Vector3[] points, float width, int lanes, float speedLimit,
            ZoneId zone, bool isTunnel, bool isRamp, bool isLoop)
        {
            if (points == null || points.Length < 2) return;
            float[] dist = new float[points.Length];
            float total = 0f;
            Vector3 min = points[0], max = points[0];
            for (int i = 0; i < points.Length; i++)
            {
                if (i > 0) total += Vector3.Distance(points[i - 1], points[i]);
                dist[i] = total;
                min = Vector3.Min(min, points[i]);
                max = Vector3.Max(max, points[i]);
            }
            Vector3 center = (min + max) * 0.5f;
            float radius = Vector3.Distance(center, max);
            _segments.Add(new RoadSegment
            {
                Points = points,
                Distances = dist,
                Length = total,
                Width = width,
                Lanes = lanes,
                SpeedLimit = speedLimit,
                Zone = zone,
                IsTunnel = isTunnel,
                IsRamp = isRamp,
                IsLoop = isLoop,
                BoundsCenter = center,
                BoundsRadius = radius
            });
        }
    }
}
