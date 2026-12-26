using UnityEngine;
using UnityEngine.UI;
using VelocityX.Core;
using VelocityX.World;

namespace VelocityX.UI
{
    /// <summary>
    /// Dynamic minimap rendered into a cached Color32 buffer at 10 Hz (zero allocations).
    /// Shows nearby roads, player heading, traffic and activity zones.
    /// </summary>
    public sealed class Minimap
    {
        private const int Size = 256;
        private const float MetersPerPixel = 3.2f;
        private readonly Texture2D _texture;
        private readonly Color32[] _pixels = new Color32[Size * Size];
        private readonly Color32 _bg = new Color32(10, 16, 24, 235);
        private readonly Color32 _road = new Color32(95, 110, 128, 255);
        private readonly Color32 _player = new Color32(40, 235, 255, 255);
        private readonly Color32 _traffic = new Color32(240, 190, 60, 255);
        private readonly Color32 _activity = new Color32(255, 100, 60, 255);
        private readonly Vector3[] _trafficBuf = new Vector3[48];
        private readonly Vector3[] _zoneBuf = new Vector3[16];
        private readonly byte[] _zoneTypes = new byte[16];
        private float _timer;

        public Texture Texture => _texture;

        public Minimap(RawImage image)
        {
            _texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            image.texture = _texture;
        }

        public void OnTick(float dt, RoadGraph graph)
        {
            _timer += dt;
            if (_timer < 0.1f) return;
            _timer = 0f;
            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player == null || graph == null) return;

            Vector3 p = player.transform.position;
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = _bg;

            float half = Size * 0.5f;
            float cos = Mathf.Cos(-player.transform.eulerAngles.y * MathUtil.Deg2Rad);
            float sin = Mathf.Sin(-player.transform.eulerAngles.y * MathUtil.Deg2Rad);

            var segments = graph.Segments;
            for (int s = 0; s < segments.Count; s++)
            {
                var pts = segments[s].Points;
                for (int i = 0; i < pts.Length - 1; i++)
                    DrawWorldLine(pts[i], pts[i + 1], p, half, cos, sin, _road, segments[s].Width > 15f ? 2 : 1);
            }

            int zc = ServiceLocator.Get<Races.ActivityManager>()?.GetZonePositions(_zoneBuf, _zoneTypes) ?? 0;
            for (int i = 0; i < zc; i++)
                Plot(_zoneBuf[i], p, half, cos, sin, _activity, 3);

            int tc = ServiceLocator.Get<AI.TrafficManager>()?.GetPositions(_trafficBuf) ?? 0;
            for (int i = 0; i < tc; i++)
                Plot(_trafficBuf[i], p, half, cos, sin, _traffic, 2);

            DrawPlayerArrow(half);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
        }

        private void DrawWorldLine(Vector3 a, Vector3 b, Vector3 origin, float half, float cos, float sin,
            Color32 color, int thickness)
        {
            Vector2 pa = ToMap(a, origin, half, cos, sin);
            Vector2 pb = ToMap(b, origin, half, cos, sin);
            float dx = pb.x - pa.x, dy = pb.y - pa.y;
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
            if (steps == 0) steps = 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(pa.x + dx * t);
                int y = Mathf.RoundToInt(pa.y + dy * t);
                for (int ox = 0; ox < thickness; ox++)
                for (int oy = 0; oy < thickness; oy++)
                    SetPixel(x + ox, y + oy, color);
            }
        }

        private void Plot(Vector3 world, Vector3 origin, float half, float cos, float sin, Color32 color, int radius)
        {
            Vector2 m = ToMap(world, origin, half, cos, sin);
            int cx = Mathf.RoundToInt(m.x), cy = Mathf.RoundToInt(m.y);
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) SetPixel(cx + x, cy + y, color);
        }

        private static Vector2 ToMap(Vector3 world, Vector3 origin, float half, float cos, float sin)
        {
            float dx = world.x - origin.x, dz = world.z - origin.z;
            // Heading-up rotation.
            float rx = dx * cos - dz * sin;
            float rz = dx * sin + dz * cos;
            return new Vector2(half + rx / MetersPerPixel, half + rz / MetersPerPixel);
        }

        private void DrawPlayerArrow(float half)
        {
            int cx = (int)half, cy = (int)half;
            for (int y = -6; y <= 7; y++)
            for (int x = -5; x <= 5; x++)
                if (Mathf.Abs(x) <= (y + 7) * 0.4f) SetPixel(cx + x, cy + y, _player);
        }

        private void SetPixel(int x, int y, Color32 c)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;
            _pixels[y * Size + x] = c;
        }
    }
}
