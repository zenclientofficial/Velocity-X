using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VelocityX.Core;
using VelocityX.Streaming;

namespace VelocityX.World
{
    /// <summary>
    /// Deterministic procedural world geometry generator. Builds one chunk at a time from
    /// RoadGraph: road ribbons, lane markings, guardrails, terrain heightfield,
    /// city/industrial buildings with lit windows and landmark arches.
    /// Merged meshes keep draw calls per chunk under ~8 (SRP Batcher + static batching friendly).
    /// </summary>
    public static class WorldBuilder
    {
        private sealed class MeshData
        {
            public readonly List<Vector3> Verts = new List<Vector3>(512);
            public readonly List<Vector2> Uvs = new List<Vector2>(512);
            public readonly List<Color> Colors = new List<Color>(512);
            public readonly List<int> Tris = new List<int>(768);

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Color color)
            {
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
                Uvs.Add(uvA); Uvs.Add(uvB); Uvs.Add(uvC); Uvs.Add(uvD);
                Colors.Add(color); Colors.Add(color); Colors.Add(color); Colors.Add(color);
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
                Tris.Add(i); Tris.Add(i + 2); Tris.Add(i + 3);
            }

            public void AddBox(Vector3 center, Vector3 size, Color color, Color topColor)
            {
                Vector3 h = size * 0.5f;
                Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
                Vector3 p100 = center + new Vector3( h.x, -h.y, -h.z);
                Vector3 p110 = center + new Vector3( h.x,  h.y, -h.z);
                Vector3 p010 = center + new Vector3(-h.x,  h.y, -h.z);
                Vector3 p001 = center + new Vector3(-h.x, -h.y,  h.z);
                Vector3 p101 = center + new Vector3( h.x, -h.y,  h.z);
                Vector3 p111 = center + new Vector3( h.x,  h.y,  h.z);
                Vector3 p011 = center + new Vector3(-h.x,  h.y,  h.z);
                Vector2 uv = new Vector2(1f, 1f);
                AddQuad(p001, p101, p111, p011, uv, uv, uv, uv, color);         // front +Z
                AddQuad(p100, p000, p010, p110, uv, uv, uv, uv, color);         // back -Z
                AddQuad(p101, p001, p000, p100, uv, uv, uv, uv, color * 0.85f); // bottom
                AddQuad(p011, p111, p110, p010, uv, uv, uv, uv, topColor);      // top
                AddQuad(p100, p101, p111, p110, uv, uv, uv, uv, color * 0.9f);  // right
                AddQuad(p001, p000, p010, p011, uv, uv, uv, uv, color * 0.9f);  // left
            }

            public bool IsEmpty => Verts.Count == 0;

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(Verts);
                m.SetUVs(0, Uvs);
                m.SetColors(Colors);
                m.SetTriangles(Tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        private const float SampleStep = 14f;

        public static void BuildChunk(WorldChunk chunk, RoadGraph graph, int qualityTier)
        {
            chunk.ClearContent();
            float minX = chunk.CellX * GameConstants.ChunkSize;
            float minZ = chunk.CellZ * GameConstants.ChunkSize;
            float maxX = minX + GameConstants.ChunkSize;
            float maxZ = minZ + GameConstants.ChunkSize;
            Transform root = chunk.ContentRoot;

            var terrain = new MeshData();
            var roads = new MeshData();
            var markings = new MeshData();
            var barriers = new MeshData();
            var buildings = new MeshData();
            var windows = new MeshData();

            BuildTerrain(terrain, graph, minX, maxX, minZ, maxZ);
            BuildRoads(roads, markings, barriers, graph, minX, maxX, minZ, maxZ);
            int buildingCount = BuildBuildings(buildings, windows, graph, chunk.CellX, chunk.CellZ, minX, maxX, minZ, maxZ, qualityTier);

            if (!terrain.IsEmpty)
                AddMeshObject(root, chunk, "Terrain", terrain.ToMesh("Terrain_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.Get("TerrainVertex", MaterialLibrary.InstancedShader, Color.white),
                    GameConstants.LayerGround, GameConstants.TagGround, true, true);
            if (!roads.IsEmpty)
                AddMeshObject(root, chunk, "Road", roads.ToMesh("Road_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.Road(), GameConstants.LayerRoad, GameConstants.TagRoad, true, true);
            if (!markings.IsEmpty)
                AddMeshObject(root, chunk, "Markings", markings.ToMesh("Markings_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.LaneMarking(), GameConstants.LayerRoad, GameConstants.TagRoad, false, false);
            if (!barriers.IsEmpty)
                AddMeshObject(root, chunk, "Barriers", barriers.ToMesh("Barriers_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.Concrete(), GameConstants.LayerProp, GameConstants.TagChunk, false, true);
            if (!buildings.IsEmpty)
                AddMeshObject(root, chunk, "Buildings", buildings.ToMesh("Buildings_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.Get("BuildingsVertex", MaterialLibrary.InstancedShader, Color.white),
                    GameConstants.LayerProp, GameConstants.TagChunk, false, true);
            if (!windows.IsEmpty && buildingCount > 0)
                AddMeshObject(root, chunk, "Windows", windows.ToMesh("Windows_" + chunk.CellX + "_" + chunk.CellZ),
                    MaterialLibrary.WindowMaterial(true), GameConstants.LayerProp, GameConstants.TagChunk, false, false);

            SetupLOD(root, chunk);
        }

        private static GameObject AddMeshObject(Transform parent, WorldChunk chunk, string name, Mesh mesh,
            Material mat, int layer, string tag, bool castShadow, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = layer;
            go.tag = tag;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            chunk.RegisterRenderer();
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = false;
            }
            return go;
        }

        private static void SetupLOD(Transform root, WorldChunk chunk)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            if (renderers == null || renderers.Length == 0) return;
            var lodGroup = root.gameObject.AddComponent<LODGroup>();
            var lods = new LOD[1];
            lods[0] = new LOD(0.02f, renderers);
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
        }

        private static void BuildTerrain(MeshData data, RoadGraph graph, float minX, float maxX, float minZ, float maxZ)
        {
            const int grid = 6;
            float step = (maxX - minX) / grid;
            for (int z = 0; z < grid; z++)
            for (int x = 0; x < grid; x++)
            {
                float x0 = minX + x * step, x1 = x0 + step;
                float z0 = minZ + z * step, z1 = z0 + step;
                float y00 = graph.ElevationAt(x0, z0) - 0.06f;
                float y10 = graph.ElevationAt(x1, z0) - 0.06f;
                float y11 = graph.ElevationAt(x1, z1) - 0.06f;
                float y01 = graph.ElevationAt(x0, z1) - 0.06f;
                float n = MathUtil.Fbm2D((x0 + x1) * 0.015f, (z0 + z1) * 0.015f, GameConstants.WorldSeed + 7);
                Color c = Color.Lerp(new Color(0.22f, 0.38f, 0.18f), new Color(0.42f, 0.33f, 0.22f), MathUtil.SmoothStep(0.45f, 0.75f, n));
                if (z1 < -700f) c = Color.Lerp(c, new Color(0.62f, 0.56f, 0.42f), 0.55f); // sand near coast
                data.AddQuad(new Vector3(x0, y01, z1), new Vector3(x1, y11, z1),
                    new Vector3(x1, y10, z0), new Vector3(x0, y00, z0),
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), c);
            }
        }

        private static void BuildRoads(MeshData roads, MeshData markings, MeshData barriers,
            RoadGraph graph, float minX, float maxX, float minZ, float maxZ)
        {
            var segments = graph.Segments;
            for (int s = 0; s < segments.Count; s++)
            {
                var seg = segments[s];
                if (seg.BoundsCenter.x + seg.BoundsRadius < minX || seg.BoundsCenter.x - seg.BoundsRadius > maxX
                    || seg.BoundsCenter.z + seg.BoundsRadius < minZ || seg.BoundsCenter.z - seg.BoundsRadius > maxZ)
                    continue;

                int steps = Mathf.Max(1, Mathf.CeilToInt(seg.Length / SampleStep));
                for (int i = 0; i < steps; i++)
                {
                    RoadSample a = graph.SampleSegment(s, i / (float)steps);
                    RoadSample b = graph.SampleSegment(s, (i + 1) / (float)steps);
                    Vector3 mid = (a.Position + b.Position) * 0.5f;
                    if (mid.x < minX - 20f || mid.x > maxX + 20f || mid.z < minZ - 20f || mid.z > maxZ + 20f)
                        continue;

                    float half = seg.Width * 0.5f;
                    float va = seg.Distances.Length > 1 ? i / (float)steps * seg.Length / 12f : i;
                    float vb = va + Vector3.Distance(a.Position, b.Position) / 12f;
                    Color c = seg.IsRamp ? new Color(0.20f, 0.20f, 0.22f) : new Color(0.17f, 0.175f, 0.185f);
                    roads.AddQuad(a.Position - a.Right * half + Vector3.up * 0.03f,
                                  a.Position + a.Right * half + Vector3.up * 0.03f,
                                  b.Position + b.Right * half + Vector3.up * 0.03f,
                                  b.Position - b.Right * half + Vector3.up * 0.03f,
                                  new Vector2(0, va), new Vector2(1, va), new Vector2(1, vb), new Vector2(0, vb), c);

                    // Dashed center / lane divider markings.
                    if (i % 2 == 0)
                    {
                        float laneW = seg.Width / Mathf.Max(1, seg.Lanes);
                        for (int lane = 1; lane < seg.Lanes; lane++)
                        {
                            float off = (lane - seg.Lanes * 0.5f) * laneW;
                            Vector3 pa = a.Position + a.Right * off + Vector3.up * 0.055f;
                            Vector3 pb = b.Position + b.Right * off + Vector3.up * 0.055f;
                            float dashW = 0.14f;
                            markings.AddQuad(pa - a.Right * dashW, pa + a.Right * dashW,
                                pb + b.Right * dashW, pb - b.Right * dashW,
                                Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Color.white);
                        }
                    }

                    // Guardrails on highway, coast and mountain roads.
                    if (seg.Zone != ZoneId.City && (seg.Width >= 11f))
                    {
                        Vector3 barA = a.Position + a.Right * (half + 0.55f) + Vector3.up * 0.55f;
                        Vector3 barB = b.Position + b.Right * (half + 0.55f) + Vector3.up * 0.55f;
                        Vector3 dir = (barB - barA).normalized;
                        float len = Vector3.Distance(barA, barB);
                        barriers.AddQuad(barA, barB, barB + Vector3.up * 0.75f, barA + Vector3.up * 0.75f,
                            Vector2.zero, new Vector2(len / 8f, 0), new Vector2(len / 8f, 1), new Vector2(0, 1),
                            new Color(0.62f, 0.63f, 0.65f));
                        if (seg.Lanes >= 4)
                        {
                            Vector3 barC = a.Position - a.Right * (half + 0.55f) + Vector3.up * 0.55f;
                            Vector3 barD = b.Position - b.Right * (half + 0.55f) + Vector3.up * 0.55f;
                            barriers.AddQuad(barD, barC, barC + Vector3.up * 0.75f, barD + Vector3.up * 0.75f,
                                Vector2.zero, new Vector2(len / 8f, 0), new Vector2(len / 8f, 1), new Vector2(0, 1),
                                new Color(0.62f, 0.63f, 0.65f));
                        }
                    }
                }
            }
        }

        private static int BuildBuildings(MeshData buildings, MeshData windows, RoadGraph graph,
            int cellX, int cellZ, float minX, float maxX, float minZ, float maxZ, int qualityTier)
        {
            ZoneId zone = RoadGraph.ZoneAt((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
            if (zone != ZoneId.City && zone != ZoneId.Industrial) return 0;
            int maxBuildings = qualityTier <= 0 ? 6 : (zone == ZoneId.City ? 14 : 8);
            int built = 0;
            for (int i = 0; i < maxBuildings * 2 && built < maxBuildings; i++)
            {
                uint h = MathUtil.Hash(cellX * 37 + i, cellZ * 91 + i, GameConstants.WorldSeed);
                float rx = (h & 0xFFFF) / 65535f;
                float rz = ((h >> 16) & 0xFFFF) / 65535f;
                float bx = minX + 12f + rx * (maxX - minX - 24f);
                float bz = minZ + 12f + rz * (maxZ - minZ - 24f);
                float roadDist = graph.DistanceToNearestRoad(new Vector3(bx, 0f, bz), out float halfWidth, out _);
                if (roadDist < halfWidth + 11f) continue;

                float w = 9f + ((h >> 5) & 0xFF) / 255f * 13f;
                float d = 9f + ((h >> 13) & 0xFF) / 255f * 13f;
                float height = zone == ZoneId.City
                    ? 14f + ((h >> 21) & 0xFF) / 255f * 52f
                    : 8f + ((h >> 21) & 0xFF) / 255f * 16f;
                float y = graph.ElevationAt(bx, bz) + height * 0.5f;
                Color[] palette =
                {
                    new Color(0.35f, 0.37f, 0.42f), new Color(0.44f, 0.41f, 0.37f),
                    new Color(0.27f, 0.31f, 0.38f), new Color(0.50f, 0.49f, 0.46f)
                };
                Color col = palette[(int)(h % 4)];
                buildings.AddBox(new Vector3(bx, y, bz), new Vector3(w, height, d), col, col * 1.15f);

                // Emissive window strips on two visible facades (merged into one mesh).
                if (qualityTier >= 1)
                {
                    int floors = Mathf.Min(10, Mathf.FloorToInt(height / 4.2f));
                    Color lit = new Color(1f, 0.84f, 0.55f);
                    for (int f = 1; f < floors; f++)
                    {
                        if (((h >> f) & 1) == 0) continue;
                        float wy = graph.ElevationAt(bx, bz) + f * 4.2f;
                        vecAddWindow(windows, new Vector3(bx, wy, bz + d * 0.5f + 0.03f), w * 0.72f, 1.1f, true, lit);
                        vecAddWindow(windows, new Vector3(bx + w * 0.5f + 0.03f, wy, bz), d * 0.72f, 1.1f, false, lit);
                    }
                }
                built++;
            }
            return built;
        }

        private static void vecAddWindow(MeshData data, Vector3 center, float width, float height, bool alongX, Color color)
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            if (alongX)
                data.AddQuad(center + new Vector3(-hw, -hh, 0), center + new Vector3(hw, -hh, 0),
                    center + new Vector3(hw, hh, 0), center + new Vector3(-hw, hh, 0),
                    Vector2.zero, Vector2.right, Vector2.one, Vector2.up, color);
            else
                data.AddQuad(center + new Vector3(0, -hh, -hw), center + new Vector3(0, -hh, hw),
                    center + new Vector3(0, hh, hw), center + new Vector3(0, hh, -hw),
                    Vector2.zero, Vector2.right, Vector2.one, Vector2.up, color);
        }
    }
}
