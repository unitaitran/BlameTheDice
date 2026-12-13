using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Saban.Visuals
{
    /// <summary>
    /// Shared materials for the toy diorama. The base material is an asset in Resources made by the Editor scaffold,
    /// so the URP Lit shader is always included in builds; colours are cached copies of it.
    /// </summary>
    public static class Palette
    {
        private static Material baseMaterial;
        private static readonly Dictionary<Color32, Material> Cache = new Dictionary<Color32, Material>();

        public static Material Base
        {
            get
            {
                if (baseMaterial != null) return baseMaterial;
                baseMaterial = Resources.Load<Material>("SabanLit");
                if (baseMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    baseMaterial = new Material(shader);
                }
                return baseMaterial;
            }
        }

        public static Material Get(Color32 color, float smoothness = 0.12f)
        {
            var key = new Color32(color.r, color.g, color.b, (byte)Mathf.RoundToInt(smoothness * 255));
            if (Cache.TryGetValue(key, out Material material) && material != null) return material;
            material = new Material(Base) { name = $"Toy {color.r},{color.g},{color.b}", color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            material.enableInstancing = true;
            Cache[key] = material;
            return material;
        }

        public static Material Textured(Texture texture, float smoothness = 0.05f)
        {
            var material = new Material(Base) { name = "Textured", color = Color.white, mainTexture = texture };
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            return material;
        }
    }

    /// <summary>
    /// Accumulates faceted low-poly primitives grouped by colour, then emits one mesh per colour. Flat normals give
    /// the chunky painted-toy look; grouping keeps the diorama to a handful of draw calls.
    /// </summary>
    public sealed class MeshBuilder
    {
        private sealed class Part
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        private readonly Dictionary<(Color32, float), Part> parts = new Dictionary<(Color32, float), Part>();
        private Matrix4x4 frame = Matrix4x4.identity;

        /// <summary>Sets a parent transform applied to everything added afterwards (for building posed models).</summary>
        public Matrix4x4 Frame
        {
            get => frame;
            set => frame = value;
        }

        public void Triangle(Color32 color, Vector3 a, Vector3 b, Vector3 c, float smoothness = 0.12f)
        {
            if (!parts.TryGetValue((color, smoothness), out Part part))
                parts[(color, smoothness)] = part = new Part();
            a = frame.MultiplyPoint3x4(a);
            b = frame.MultiplyPoint3x4(b);
            c = frame.MultiplyPoint3x4(c);
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f) return;
            normal.Normalize();
            int index = part.Vertices.Count;
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            part.Uvs.Add(Vector2.zero);
            part.Uvs.Add(Vector2.right);
            part.Uvs.Add(Vector2.up);
            part.Triangles.Add(index);
            part.Triangles.Add(index + 1);
            part.Triangles.Add(index + 2);
        }

        public void Quad(Color32 color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float smoothness = 0.12f)
        {
            Triangle(color, a, b, c, smoothness);
            Triangle(color, a, c, d, smoothness);
        }

        public void Box(Color32 color, Vector3 centre, Vector3 size, Quaternion rotation, float smoothness = 0.12f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => centre + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            Vector3 a = P(-1, -1, -1), b = P(1, -1, -1), c = P(1, -1, 1), d = P(-1, -1, 1);
            Vector3 e = P(-1, 1, -1), f = P(1, 1, -1), g = P(1, 1, 1), k = P(-1, 1, 1);
            Quad(color, e, k, g, f, smoothness); // top
            Quad(color, a, b, c, d, smoothness); // bottom
            Quad(color, a, e, f, b, smoothness); // -z
            Quad(color, c, g, k, d, smoothness); // +z
            Quad(color, d, k, e, a, smoothness); // -x
            Quad(color, b, f, g, c, smoothness); // +x
        }

        public void Box(Color32 color, Vector3 centre, Vector3 size) => Box(color, centre, size, Quaternion.identity);

        /// <summary>Frustum along local +Y from <paramref name="bottom"/>; topRadius 0 makes a cone.</summary>
        public void Cylinder(Color32 color, Vector3 bottom, float bottomRadius, float topRadius, float height, int sides,
            Quaternion rotation, float twist = 0, float smoothness = 0.12f)
        {
            Vector3 up = rotation * Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = twist + i * Mathf.PI * 2 / sides, a1 = twist + (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d0 = rotation * new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                Vector3 d1 = rotation * new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = bottom + d0 * bottomRadius, b1 = bottom + d1 * bottomRadius;
                Vector3 t0 = bottom + up + d0 * topRadius, t1 = bottom + up + d1 * topRadius;
                if (topRadius > 0)
                {
                    Quad(color, b0, t0, t1, b1, smoothness);
                    Triangle(color, bottom + up, t1, t0, smoothness);
                }
                else
                {
                    Triangle(color, b0, bottom + up, b1, smoothness);
                }
                Triangle(color, bottom, b0, b1, smoothness);
            }
        }

        public void Cylinder(Color32 color, Vector3 bottom, float radius, float height, int sides = 8) =>
            Cylinder(color, bottom, radius, radius, height, sides, Quaternion.identity);

        public void Cone(Color32 color, Vector3 bottom, float radius, float height, int sides = 7, float twist = 0) =>
            Cylinder(color, bottom, radius, 0, height, sides, Quaternion.identity, twist);

        private static Vector3[] icoVertices;
        private static int[] icoTriangles;

        /// <summary>Low-poly sphere (once-subdivided icosahedron), scaled per axis and optionally jittered for rocks.</summary>
        public void Sphere(Color32 color, Vector3 centre, Vector3 radii, Quaternion rotation, float jitter = 0,
            int seed = 0, float smoothness = 0.12f)
        {
            if (icoVertices == null) BuildIcosphere();
            var points = new Vector3[icoVertices.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 v = icoVertices[i];
                if (jitter > 0) v *= 1 + jitter * (Hash(i * 7 + seed * 131) - 0.5f) * 2;
                points[i] = centre + rotation * Vector3.Scale(v, radii);
            }
            for (int t = 0; t < icoTriangles.Length; t += 3)
                Triangle(color, points[icoTriangles[t]], points[icoTriangles[t + 1]], points[icoTriangles[t + 2]], smoothness);
        }

        public void Sphere(Color32 color, Vector3 centre, float radius) =>
            Sphere(color, centre, Vector3.one * radius, Quaternion.identity);

        /// <summary>Triangular prism along local X: a house roof or a tent.</summary>
        public void Roof(Color32 color, Vector3 centre, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => centre + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            Vector3 a = P(-1, -1, -1), b = P(1, -1, -1), c = P(1, -1, 1), d = P(-1, -1, 1);
            Vector3 r0 = P(-1, 1, 0), r1 = P(1, 1, 0);
            Quad(color, a, r0, r1, b);
            Quad(color, c, r1, r0, d);
            Triangle(color, d, r0, a);
            Triangle(color, b, r1, c);
        }

        public GameObject Emit(string name, Transform parent, bool castShadows = true)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            foreach (var pair in parts)
            {
                Part part = pair.Value;
                var mesh = new Mesh
                {
                    name = name,
                    indexFormat = part.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.SetVertices(part.Vertices);
                mesh.SetNormals(part.Normals);
                mesh.SetUVs(0, part.Uvs);
                mesh.SetTriangles(part.Triangles, 0);
                mesh.RecalculateBounds();
                var child = new GameObject(name + " part");
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Palette.Get(pair.Key.Item1, pair.Key.Item2);
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            parts.Clear();
            return root;
        }

        public static float Hash(int n)
        {
            unchecked
            {
                uint h = (uint)n * 747796405u + 2891336453u;
                h = ((h >> (int)((h >> 28) + 4)) ^ h) * 277803737u;
                return ((h >> 22) ^ h) / 4294967295f;
            }
        }

        private static void BuildIcosphere()
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var vertices = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < vertices.Count; i++) vertices[i] = vertices[i].normalized;
            var midpoints = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (midpoints.TryGetValue(key, out int index)) return index;
                vertices.Add(((vertices[a] + vertices[b]) * 0.5f).normalized);
                return midpoints[key] = vertices.Count - 1;
            }
            var result = new List<int>();
            for (int f = 0; f < faces.Length; f += 3)
            {
                int a = faces[f], b = faces[f + 1], c = faces[f + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                // Children keep the parent's outward winding.
                result.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            icoVertices = vertices.ToArray();
            icoTriangles = result.ToArray();
        }
    }
}
