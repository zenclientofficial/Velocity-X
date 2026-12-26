using UnityEngine;
using VelocityX.Core;

namespace VelocityX.World
{
    /// <summary>
    /// Ground / road surface identification. Uses a short raycast against Ground/Road/Prop
    /// layers and falls back to analytic RoadGraph distance when no collider is hit.
    /// </summary>
    public sealed class SurfaceSampler : IService
    {
        private readonly RoadGraph _graph;
        public int Priority => -40;
        public float Wetness { get; set; }

        public SurfaceSampler(RoadGraph graph) => _graph = graph;
        public void Initialize() { }
        public void Shutdown() { }

        public bool Sample(Vector3 position, out byte surface, out float grip, out float rolling, out float punctureRisk)
        {
            bool hitAny = Physics.Raycast(position + Vector3.up * 1.5f, Vector3.down,
                out RaycastHit hit, GameConstants.GroundRayLength + 1.5f, GameConstants.SurfaceLayerMask,
                QueryTriggerInteraction.Ignore);

            if (hitAny && hit.collider != null)
            {
                int layer = hit.collider.gameObject.layer;
                if (layer == GameConstants.LayerRoad)
                {
                    surface = Wetness > 0.45f ? (byte)SurfaceType.Wet : (byte)SurfaceType.Asphalt;
                }
                else if (layer == GameConstants.LayerGround)
                {
                    float h = MathUtil.Fbm2D(hit.point.x * 0.02f, hit.point.z * 0.02f, GameConstants.WorldSeed);
                    surface = (byte)(h > 0.56f ? SurfaceType.Dirt : SurfaceType.Grass);
                }
                else
                {
                    surface = (byte)SurfaceType.Concrete;
                }
            }
            else
            {
                float roadDist = _graph.DistanceToNearestRoad(position, out float halfWidth, out _);
                surface = roadDist <= halfWidth + 1.2f
                    ? (byte)(Wetness > 0.45f ? SurfaceType.Wet : SurfaceType.Asphalt)
                    : (byte)SurfaceType.Grass;
            }

            int idx = Mathf.Clamp(surface, 0, SurfaceDefaults.Grip.Length - 1);
            grip = SurfaceDefaults.GetGrip((byte)idx, surface == (byte)SurfaceType.Wet ? 0f : Wetness);
            rolling = SurfaceDefaults.Rolling[idx];
            punctureRisk = SurfaceDefaults.PunctureRisk[idx];
            return hitAny;
        }

        public float TerrainHeight(float x, float z)
        {
            return _graph.ElevationAt(x, z);
        }

        public float SurfaceDust(byte surface) => SurfaceDefaults.Dust[Mathf.Clamp(surface, 0, SurfaceDefaults.Dust.Length - 1)];
        public string SurfaceName(byte surface) => SurfaceDefaults.Names[Mathf.Clamp(surface, 0, SurfaceDefaults.Names.Length - 1)];
    }
}
