using System.Runtime.CompilerServices;
using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>Allocation-free math helpers used in hot paths.</summary>
    public static class MathUtil
    {
        public const float Epsilon = 1e-5f;
        public const float Rad2Deg = 57.2957795f;
        public const float Deg2Rad = 0.0174532924f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ClampInt(int v, int min, int max) => v < min ? min : (v > max ? max : v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float InverseLerp(float a, float b, float v)
        {
            float d = b - a;
            return Mathf.Abs(d) < Epsilon ? 0f : Clamp01((v - a) / d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float SmoothStep(float a, float b, float v)
        {
            float t = InverseLerp(a, b, v);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Frame-rate independent exponential damping.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Damp(float current, float target, float lambda, float dt)
            => Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float d = target - current;
            return Mathf.Abs(d) <= maxDelta ? target : current + Mathf.Sign(d) * maxDelta;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float WrapAngle(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float WrapAngleSigned(float angle)
        {
            while (angle > Mathf.PI) angle -= Mathf.PI * 2f;
            while (angle < -Mathf.PI) angle += Mathf.PI * 2f;
            return angle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float AngleDelta(float from, float to) => WrapAngle(to - from);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float SqrMagnitudeXZ(Vector3 v) => v.x * v.x + v.z * v.z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float MagnitudeXZ(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 ProjectOnPlaneXZ(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>Deterministic integer hash usable for procedural placement.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint Hash(int x, int z, int seed)
        {
            uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Hash01(int x, int z, int seed) => (Hash(x, z, seed) & 0x00FFFFFF) / 16777216f;

        /// <summary>Deterministic smooth value noise in [0,1] on the XZ plane.</summary>
        public static float ValueNoise2D(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            float ux = fx * fx * (3f - 2f * fx);
            float uz = fz * fz * (3f - 2f * fz);
            float a = Hash01(ix, iz, seed);
            float b = Hash01(ix + 1, iz, seed);
            float c = Hash01(ix, iz + 1, seed);
            float d = Hash01(ix + 1, iz + 1, seed);
            return Lerp(Lerp(a, b, ux), Lerp(c, d, ux), uz);
        }

        public static float Fbm2D(float x, float z, int seed, int octaves = 3)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            float fx = x, fz = z;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise2D(fx, fz, seed + i * 97) * amp;
                norm += amp;
                amp *= 0.5f;
                fx *= 2.03f;
                fz *= 2.03f;
            }
            return sum / norm;
        }

        /// <summary>Signed shortest angle to target, in radians.</summary>
        public static float SteerAngleTo(Vector3 forward, Vector3 toTarget)
        {
            Vector2 a = new Vector2(forward.x, forward.z);
            Vector2 b = new Vector2(toTarget.x, toTarget.z);
            if (a.sqrMagnitude < Epsilon || b.sqrMagnitude < Epsilon) return 0f;
            a.Normalize();
            b.Normalize();
            return Mathf.Atan2(a.x * b.y - a.y * b.x, Vector2.Dot(a, b));
        }
    }
}
