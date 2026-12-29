using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// Generates the flat-shaded meshes used by the courtyard and stores them in one asset file.
    sealed class LowPolyMeshes
    {
        readonly string path;
        readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public LowPolyMeshes(string path)
        {
            this.path = path;
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(path))
                if (item is Mesh mesh) cache[mesh.name] = mesh;
        }

        /// Prism with its base at y = 0. Different radii give a taper.
        public Mesh Prism(int sides, float bottom, float top, float height)
        {
            var t = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i, sides), b = Ring(i + 1, sides);
                Vector3 up = Vector3.up * height;
                Quad(t, a * bottom, a * top + up, b * top + up, b * bottom);
                Tri(t, up, b * top + up, a * top + up);
                Tri(t, Vector3.zero, a * bottom, b * bottom);
            }
            return Store($"Prism {sides} {bottom:0.###} {top:0.###} {height:0.###}", t);
        }

        /// Jittered icosphere of radius ~1 for rocks, leaves, and the brain.
        public Mesh Blob(int seed, float jitter)
        {
            var random = new System.Random(seed);
            var moved = new Dictionary<Vector3, Vector3>();
            Vector3 Jitter(Vector3 p)
            {
                p = p.normalized;
                var key = new Vector3(Mathf.Round(p.x * 100f), Mathf.Round(p.y * 100f), Mathf.Round(p.z * 100f));
                if (!moved.TryGetValue(key, out Vector3 value))
                    moved[key] = value = p * (1f + ((float)random.NextDouble() * 2f - 1f) * jitter);
                return value;
            }

            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] v = { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
                new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var t = new List<Vector3>();
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = v[f[i]].normalized, b = v[f[i + 1]].normalized, c = v[f[i + 2]].normalized;
                Vector3 ab = a + b, bc = b + c, ca = c + a;
                Tri(t, Jitter(a), Jitter(ab), Jitter(ca));
                Tri(t, Jitter(b), Jitter(bc), Jitter(ab));
                Tri(t, Jitter(c), Jitter(ca), Jitter(bc));
                Tri(t, Jitter(ab), Jitter(bc), Jitter(ca));
            }
            return Store($"Blob {seed} {jitter:0.##}", t);
        }

        /// Pie-slice stair step of height 1, sweeping counter-clockwise from +X.
        public Mesh Wedge(float inner, float outer, float degrees)
        {
            var t = new List<Vector3>();
            float r = degrees * Mathf.Deg2Rad;
            Vector3 d0 = Vector3.right, d1 = new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)), up = Vector3.up;
            Vector3 a = d0 * inner, b = d0 * outer, c = d1 * outer, d = d1 * inner;
            Quad(t, a + up, d + up, c + up, b + up);
            Quad(t, a, a + up, b + up, b);
            Quad(t, b, b + up, c + up, c);
            Quad(t, c, c + up, d + up, d);
            Quad(t, d, d + up, a + up, a);
            Quad(t, a, b, c, d);
            return Store($"Wedge {inner:0.##} {outer:0.##} {degrees:0.##}", t);
        }

        /// Clump of grass blades, lit as if facing up so it blends with the ground.
        public Mesh Tuft(int seed)
        {
            var random = new System.Random(seed);
            float R(float min, float max) => min + (float)random.NextDouble() * (max - min);
            var t = new List<Vector3>();
            for (int i = 0; i < 11; i++)
            {
                float angle = R(0f, Mathf.PI * 2f);
                Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 root = new Vector3(R(-0.22f, 0.22f), 0f, R(-0.22f, 0.22f));
                Vector3 tip = root * 2f + new Vector3(R(-0.1f, 0.1f), R(0.35f, 0.75f), R(-0.1f, 0.1f));
                Tri(t, root - side * 0.05f, tip, root + side * 0.05f);
                Tri(t, root + side * 0.05f, tip, root - side * 0.05f);
            }
            Mesh mesh = Store($"Tuft {seed}", t);
            var normals = new Vector3[mesh.vertexCount];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            return mesh;
        }

        static Vector3 Ring(int i, int sides)
        {
            float angle = i * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        static void Tri(List<Vector3> t, Vector3 a, Vector3 b, Vector3 c) { t.Add(a); t.Add(b); t.Add(c); }
        static void Quad(List<Vector3> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(t, a, b, c); Tri(t, a, c, d); }

        Mesh Store(string name, List<Vector3> triangles)
        {
            if (cache.TryGetValue(name, out Mesh existing)) return existing;
            var indices = new int[triangles.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(triangles);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (AssetDatabase.LoadMainAssetAtPath(path) == null) AssetDatabase.CreateAsset(mesh, path);
            else AssetDatabase.AddObjectToAsset(mesh, path);
            cache[name] = mesh;
            return mesh;
        }
    }
}
