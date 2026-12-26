using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;
using VelocityX.World;

namespace VelocityX.Vehicle
{
    /// <summary>
    /// Procedural high-detail vehicle mesh builder + runtime paint/livery customization,
    /// per-vertex mesh denting and glass shatter. No external model assets required;
    /// geometry is generated once per car and shared where possible.
    /// </summary>
    public sealed class VehicleVisual
    {
        private readonly Transform _root;
        private readonly VehicleConfig _cfg;
        private Mesh _bodyMesh;
        private Vector3[] _originalBodyVerts;
        private MeshRenderer _bodyRenderer;
        private Material _paintMaterial;
        private readonly List<MeshRenderer> _glassRenderers = new List<MeshRenderer>(2);
        private readonly List<MeshRenderer> _brakeRenderers = new List<MeshRenderer>(4);
        private Transform[] _wheelTransforms;
        private Transform[] _wheelColliderTransforms;
        private bool[] _wheelDetached;
        private float[] _wheelSpin;
        private float _dentBudget;

        public IReadOnlyList<Transform> WheelVisuals => _wheelTransforms;
        public Transform[] WheelTransformArray => _wheelTransforms;
        public Material PaintMaterial => _paintMaterial;

        public VehicleVisual(Transform root, VehicleConfig cfg)
        {
            _root = root;
            _cfg = cfg;
            Build();
        }

        private void Build()
        {
            float L = _cfg.BodyLength, W = _cfg.BodyWidth, H = _cfg.BodyHeight;
            float wheelR = _cfg.WheelRadius;

            // 1. Main body: lower chassis + tapered hood + cabin as one deformable mesh.
            _bodyMesh = MeshBuilder.CreateCarBodyMesh(L, W, H, wheelR);
            _originalBodyVerts = _bodyMesh.vertices;
            var bodyGo = new GameObject("BodyPaint");
            bodyGo.transform.SetParent(_root, false);
            bodyGo.transform.localPosition = Vector3.zero;
            var mf = bodyGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _bodyMesh;
            _bodyRenderer = bodyGo.AddComponent<MeshRenderer>();
            _paintMaterial = MaterialLibrary.CreateUnique("Paint_" + _cfg.CarId + "_" + _root.GetInstanceID(),
                MaterialLibrary.CarPaintShader, _cfg.DefaultPaint, 0.62f, 0.85f);
            _bodyRenderer.sharedMaterial = _paintMaterial;
            _bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
            _bodyRenderer.receiveShadows = true;

            // 2. Dark lower trim / splitter / side skirts.
            var trim = MeshBuilder.CreateBox(new Vector3(W * 0.98f, 0.22f, L * 0.96f));
            AddPart("LowerTrim", trim, new Vector3(0f, wheelR * 0.55f, 0f), MaterialLibrary.DarkTrim());

            // 3. Front & rear glass (separate meshes so they can shatter independently).
            var frontGlass = MeshBuilder.CreateBox(new Vector3(W * 0.78f, H * 0.34f, L * 0.26f));
            AddGlass("Windshield", frontGlass, new Vector3(0f, wheelR + H * 0.62f, L * 0.11f), new Vector3(-26f, 0f, 0f));
            var rearGlass = MeshBuilder.CreateBox(new Vector3(W * 0.74f, H * 0.30f, L * 0.22f));
            AddGlass("RearGlass", rearGlass, new Vector3(0f, wheelR + H * 0.62f, -L * 0.24f), new Vector3(25f, 0f, 0f));

            // 4. Headlights and taillights.
            for (int side = -1; side <= 1; side += 2)
            {
                AddPart("Headlight_" + side, MeshBuilder.CreateBox(new Vector3(0.36f, 0.14f, 0.08f)),
                    new Vector3(side * W * 0.34f, wheelR + 0.32f, L * 0.495f), MaterialLibrary.Headlight());
                var tail = AddPart("Taillight_" + side, MeshBuilder.CreateBox(new Vector3(0.42f, 0.12f, 0.08f)),
                    new Vector3(side * W * 0.33f, wheelR + 0.34f, -L * 0.495f), MaterialLibrary.Taillight(false));
                _brakeRenderers.Add(tail);
            }

            // 5. Spoiler / wing.
            if (_cfg.SpoilerStyle > 0)
            {
                float wingHeight = _cfg.SpoilerStyle == 2 ? 0.42f : 0.14f;
                AddPart("Wing", MeshBuilder.CreateBox(new Vector3(W * 0.92f, 0.06f, 0.32f)),
                    new Vector3(0f, wheelR + H * 0.52f + wingHeight, -L * 0.44f), MaterialLibrary.DarkTrim());
                for (int side = -1; side <= 1; side += 2)
                    AddPart("WingStrut_" + side, MeshBuilder.CreateBox(new Vector3(0.06f, wingHeight, 0.12f)),
                        new Vector3(side * W * 0.30f, wheelR + H * 0.52f + wingHeight * 0.5f, -L * 0.44f), MaterialLibrary.DarkTrim());
            }

            // 6. Four visual wheel assemblies (tire + alloy rim + brake disc).
            _wheelTransforms = new Transform[VehiclePhysics.WheelCount];
            _wheelSpin = new float[VehiclePhysics.WheelCount];
            _wheelDetached = new bool[VehiclePhysics.WheelCount];
            float halfTrack = _cfg.TrackWidth * 0.5f;
            float halfWheelbase = _cfg.Wheelbase * 0.5f;
            Vector3[] localPositions =
            {
                new Vector3(-halfTrack, wheelR, halfWheelbase),
                new Vector3(halfTrack, wheelR, halfWheelbase),
                new Vector3(-halfTrack, wheelR, -halfWheelbase),
                new Vector3(halfTrack, wheelR, -halfWheelbase)
            };
            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                var wheelRoot = new GameObject("WheelVisual_" + i);
                wheelRoot.transform.SetParent(_root, false);
                wheelRoot.transform.localPosition = localPositions[i];
                wheelRoot.transform.localRotation = Quaternion.Euler(0f, i < 2 ? 0f : 0f, i % 2 == 0 ? -_cfg.CamberAngle : _cfg.CamberAngle);
                AddWheelGeometry(wheelRoot.transform, wheelR, _cfg.WheelWidth);
                _wheelTransforms[i] = wheelRoot.transform;
            }
        }

        private MeshRenderer AddPart(string name, Mesh mesh, Vector3 localPos, Material mat, Vector3 localEuler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            return mr;
        }

        private void AddGlass(string name, Mesh mesh, Vector3 localPos, Vector3 localEuler)
        {
            _glassRenderers.Add(AddPart(name, mesh, localPos, MaterialLibrary.Glass(), localEuler));
        }

        private void AddWheelGeometry(Transform parent, float radius, float width)
        {
            var tire = MeshBuilder.CreateWheelMesh(radius, width, 16);
            var tireGo = new GameObject("Tire");
            tireGo.transform.SetParent(parent, false);
            tireGo.AddComponent<MeshFilter>().sharedMesh = tire;
            var tireMr = tireGo.AddComponent<MeshRenderer>();
            tireMr.sharedMaterial = MaterialLibrary.Tire();
            tireMr.shadowCastingMode = ShadowCastingMode.On;

            var rim = MeshBuilder.CreateWheelMesh(radius * 0.64f, width * 1.04f, 12);
            var rimGo = new GameObject("Rim");
            rimGo.transform.SetParent(parent, false);
            rimGo.AddComponent<MeshFilter>().sharedMesh = rim;
            rimGo.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Rim();

            var disc = MeshBuilder.CreateCylinder(radius * 0.42f, 0.03f, 10);
            var discGo = new GameObject("BrakeDisc");
            discGo.transform.SetParent(parent, false);
            discGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            discGo.AddComponent<MeshFilter>().sharedMesh = disc;
            discGo.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.DarkTrim();
        }

        public void BindWheelColliderTransforms(Transform[] colliderTransforms)
        {
            _wheelColliderTransforms = colliderTransforms;
        }

        public void SyncWheels(WheelCollider[] colliders, bool[] states)
        {
            if (_wheelTransforms == null || colliders == null) return;
            for (int i = 0; i < _wheelTransforms.Length && i < colliders.Length; i++)
            {
                if (states != null && states[i]) continue; // detached: visual hidden, physical wheel in world
                var vis = _wheelTransforms[i];
                var col = colliders[i];
                if (vis == null || col == null) continue;
                col.GetWorldPose(out Vector3 pos, out Quaternion rot);
                vis.SetPositionAndRotation(pos, rot);
            }
        }

        public void SetBrakeLights(bool braking)
        {
            Material mat = MaterialLibrary.Taillight(braking);
            for (int i = 0; i < _brakeRenderers.Count; i++)
                if (_brakeRenderers[i] != null) _brakeRenderers[i].sharedMaterial = mat;
        }

        public void SetWheelDetached(int index, bool detached)
        {
            if (index < 0 || index >= _wheelDetached.Length) return;
            _wheelDetached[index] = detached;
        }

        public void ApplyPaint(int paintIndex, int liveryIndex)
        {
            if (_paintMaterial == null) return;
            Color color = (_cfg.PaintSwatches != null && _cfg.PaintSwatches.Length > 0)
                ? _cfg.PaintSwatches[Mathf.Abs(paintIndex) % _cfg.PaintSwatches.Length]
                : _cfg.DefaultPaint;
            _paintMaterial.SetColor("_BaseColor", color);
            _paintMaterial.SetColor("_Color", color);
            _paintMaterial.SetFloat("_LiveryStyle", liveryIndex % 4);
            _paintMaterial.SetColor("_AccentColor", Color.Lerp(color, Color.white, 0.65f));
        }

        /// <summary>
        /// Bounded per-frame vertex deformation for realistic dents. Only processes a subset
        /// of vertices within radius and caps work at 120 vertices to protect mobile frame time.
        /// </summary>
        public void Dent(Vector3 worldImpactPoint, float depth, float radius)
        {
            if (_bodyMesh == null || _originalBodyVerts == null) return;
            Vector3 local = _root.InverseTransformPoint(worldImpactPoint);
            Vector3[] verts = _bodyMesh.vertices;
            int processed = 0;
            for (int i = 0; i < verts.Length && processed < 120; i++)
            {
                Vector3 delta = verts[i] - local;
                float d = delta.magnitude;
                if (d > radius) continue;
                float falloff = 1f - d / radius;
                Vector3 inward = (local - verts[i]).normalized;
                if (inward.sqrMagnitude < 0.001f) inward = Vector3.down;
                verts[i] += inward * (depth * falloff * falloff);
                processed++;
            }
            _bodyMesh.vertices = verts;
            _bodyMesh.RecalculateBounds();
        }

        public void ShatterGlass(int glassIndex)
        {
            if (glassIndex < 0 || glassIndex >= _glassRenderers.Count) return;
            _glassRenderers[glassIndex].sharedMaterial = MaterialLibrary.Glass(true);
        }

        public void RestoreGlass()
        {
            for (int i = 0; i < _glassRenderers.Count; i++)
                if (_glassRenderers[i] != null) _glassRenderers[i].sharedMaterial = MaterialLibrary.Glass(false);
            if (_bodyMesh != null && _originalBodyVerts != null)
                _bodyMesh.vertices = _originalBodyVerts;
        }

        public void ResetDents()
        {
            if (_bodyMesh != null && _originalBodyVerts != null)
            {
                _bodyMesh.vertices = _originalBodyVerts;
                _bodyMesh.RecalculateBounds();
            }
        }
    }

    /// <summary>Procedural primitive mesh generator shared by vehicles, world and props.</summary>
    public static class MeshBuilder
    {
        public static Mesh CreateBox(Vector3 size)
        {
            var m = new Mesh { name = "VX_Box" };
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            Vector3[] v =
            {
                new(-hx,-hy,-hz), new(hx,-hy,-hz), new(hx,hy,-hz), new(-hx,hy,-hz),
                new(-hx,-hy, hz), new(hx,-hy, hz), new(hx,hy, hz), new(-hx,hy, hz)
            };
            int[] t =
            {
                0,2,1, 0,3,2, 4,5,6, 4,6,7,
                0,1,5, 0,5,4, 3,7,6, 3,6,2,
                0,4,7, 0,7,3, 1,2,6, 1,6,5
            };
            m.vertices = v;
            m.triangles = t;
            Vector2[] uv = new Vector2[8];
            for (int i = 0; i < 8; i++) uv[i] = new Vector2(v[i].x / Mathf.Max(0.01f, size.x) + 0.5f, v[i].z / Mathf.Max(0.01f, size.z) + 0.5f);
            m.uv = uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static Mesh CreateCylinder(float radius, float height, int segments)
        {
            var m = new Mesh { name = "VX_Cylinder" };
            Vector3[] verts = new Vector3[(segments + 1) * 2 + 2];
            int[] tris = new int[segments * 6 * 2];
            int vi = 0, ti = 0;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius, z = Mathf.Sin(a) * radius;
                verts[vi++] = new Vector3(x, 0f, z);
                verts[vi++] = new Vector3(x, height, z);
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris[ti++] = b; tris[ti++] = b + 1; tris[ti++] = b + 2;
                tris[ti++] = b + 1; tris[ti++] = b + 3; tris[ti++] = b + 2;
            }
            int topCenter = vi, botCenter = vi + 1;
            verts[topCenter] = new Vector3(0f, height, 0f);
            verts[botCenter] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris[ti++] = topCenter; tris[ti++] = b + 1; tris[ti++] = b + 3;
                tris[ti++] = botCenter; tris[ti++] = b + 2; tris[ti++] = b;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Wheel cylinder whose axis is X (rotates around local X for forward rolling).</summary>
        public static Mesh CreateWheelMesh(float radius, float width, int segments)
            => CreateWheelMeshExact(radius, width, segments);

        private static Mesh CreateWheelMeshExact(float radius, float width, int segments)
        {
            var m = new Mesh { name = "VX_Wheel" };
            Vector3[] verts = new Vector3[(segments + 1) * 2 + 2];
            int[] tris = new int[segments * 12];
            int vi = 0, ti = 0;
            float halfW = width * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float y = Mathf.Cos(a) * radius, z = Mathf.Sin(a) * radius;
                verts[vi++] = new Vector3(-halfW, y, z);
                verts[vi++] = new Vector3(halfW, y, z);
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris[ti++] = b; tris[ti++] = b + 1; tris[ti++] = b + 2;
                tris[ti++] = b + 1; tris[ti++] = b + 3; tris[ti++] = b + 2;
            }
            int leftCenter = vi, rightCenter = vi + 1;
            verts[leftCenter] = new Vector3(-halfW, 0f, 0f);
            verts[rightCenter] = new Vector3(halfW, 0f, 0f);
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris[ti++] = leftCenter; tris[ti++] = b; tris[ti++] = b + 2;
                tris[ti++] = rightCenter; tris[ti++] = b + 1; tris[ti++] = b + 3;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Low-poly sculpted car body with hood slope, cabin taper and wheel arches clearance.</summary>
        public static Mesh CreateCarBodyMesh(float L, float W, float H, float wheelR)
        {
            var m = new Mesh { name = "VX_CarBody" };
            float l = L * 0.5f, w = W * 0.5f;
            float baseY = wheelR * 0.72f;
            float beltY = baseY + H * 0.48f;
            float roofY = baseY + H;
            // Cross-sections along Z: [z, halfWidthBottom, halfWidthTop, bottomY, topY]
            float[,] sections =
            {
                { -l,        w * 0.86f, w * 0.80f, baseY + 0.10f, beltY - 0.06f }, // rear bumper
                { -l * 0.72f,w * 0.98f, w * 0.92f, baseY,         beltY },         // rear deck
                { -l * 0.30f,w,         w * 0.74f, baseY,         roofY },         // cabin rear
                {  l * 0.14f,w,         w * 0.72f, baseY,         roofY },         // cabin front
                {  l * 0.42f,w * 0.97f, w * 0.92f, baseY,         beltY + 0.02f }, // hood
                {  l,        w * 0.84f, w * 0.76f, baseY + 0.06f, beltY - 0.12f }  // nose
            };
            int n = sections.GetLength(0);
            Vector3[] verts = new Vector3[n * 4];
            for (int s = 0; s < n; s++)
            {
                int i = s * 4;
                float z = sections[s, 0], wb = sections[s, 1], wt = sections[s, 2];
                float yb = sections[s, 3], yt = sections[s, 4];
                verts[i]     = new Vector3(-wb, yb, z);
                verts[i + 1] = new Vector3( wb, yb, z);
                verts[i + 2] = new Vector3( wt, yt, z);
                verts[i + 3] = new Vector3(-wt, yt, z);
            }
            var tris = new List<int>(n * 12);
            for (int s = 0; s < n - 1; s++)
            {
                int a = s * 4, b = (s + 1) * 4;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });         // bottom
                tris.AddRange(new[] { a + 3, a + 2, b + 3, a + 2, b + 2, b + 3 }); // top
                tris.AddRange(new[] { a, a + 3, b, a + 3, b + 3, b });         // left
                tris.AddRange(new[] { a + 1, b + 1, a + 2, a + 2, b + 1, b + 2 }); // right
            }
            // Caps
            tris.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            int last = (n - 1) * 4;
            tris.AddRange(new[] { last, last + 2, last + 1, last, last + 3, last + 2 });
            m.vertices = verts;
            m.triangles = tris.ToArray();
            var uv = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++) uv[i] = new Vector2(verts[i].x / W + 0.5f, verts[i].z / L + 0.5f);
            m.uv = uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
