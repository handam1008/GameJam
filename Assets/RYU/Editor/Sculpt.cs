using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace TinyWorld
{
    static class Sculpt
    {
        public delegate float Field(Vector3 p);
        public delegate Color Paint(Vector3 p);

        public class Clay
        {
            public Field field;
            public Paint paint;
            public Bounds bounds;
            public float cell = 0.014f;
        }

        public static Clay Piece(Vector3 center, Vector3 size, Color color, Field field, float cell = 0.014f) => Piece(center, size, _ => color, field, cell);

        public static Clay Piece(Vector3 center, Vector3 size, Paint paint, Field field, float cell = 0.014f) =>
            new Clay { bounds = new Bounds(center, size), paint = paint, field = field, cell = cell };

        public static float Egg(Vector3 p, Vector3 center, Vector3 radius)
        {
            p -= center;
            var a = new Vector3(p.x / radius.x, p.y / radius.y, p.z / radius.z);
            var b = new Vector3(a.x / radius.x, a.y / radius.y, a.z / radius.z);
            float slope = b.magnitude;
            return slope < 1e-5f ? -Mathf.Min(radius.x, radius.y, radius.z) : a.magnitude * (a.magnitude - 1f) / slope;
        }

        public static float Limb(Vector3 p, Vector3 from, Vector3 to, float start, float end)
        {
            var along = to - from;
            float t = Mathf.Clamp01(Vector3.Dot(p - from, along) / along.sqrMagnitude);
            return (p - from - along * t).magnitude - Mathf.Lerp(start, end, t);
        }

        public static float Ring(Vector3 p, Vector3 center, Vector2 radius, float tube)
        {
            p -= center;
            var flat = new Vector2(p.x / radius.x, p.z / radius.y);
            float reach = flat.magnitude;
            float away = (reach - 1f) * Mathf.Min(radius.x, radius.y);
            return new Vector2(away, p.y).magnitude - tube;
        }

        public static float Slab(Vector3 p, Vector3 center, Vector3 half, float round)
        {
            p -= center;
            var q = new Vector3(Mathf.Abs(p.x) - half.x + round, Mathf.Abs(p.y) - half.y + round, Mathf.Abs(p.z) - half.z + round);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y, q.z), 0f) - round;
        }

        public static float Blend(float a, float b, float soft)
        {
            float h = Mathf.Max(soft - Mathf.Abs(a - b), 0f) / soft;
            return Mathf.Min(a, b) - h * h * soft * 0.25f;
        }

        public static float Carve(float a, float b, float soft) => -Blend(-a, b, soft);

        public static float Smooth(float from, float to, float x)
        {
            x = Mathf.Clamp01((x - from) / (to - from));
            return x * x * (3f - 2f * x);
        }

        public static Vector4[] Curve(int steps, params Vector4[] keys)
        {
            var points = new Vector4[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i * (keys.Length - 1f) / steps;
                int k = Mathf.Min((int)t, keys.Length - 2);
                t -= k;
                Vector4 a = keys[Mathf.Max(k - 1, 0)], b = keys[k], c = keys[k + 1], d = keys[Mathf.Min(k + 2, keys.Length - 1)];
                points[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            }
            return points;
        }

        public static float Along(Vector3 p, Vector4[] curve, out float where)
        {
            float best = float.MaxValue;
            where = 0f;
            for (int i = 0; i < curve.Length - 1; i++)
            {
                Vector3 a = curve[i], along = (Vector3)curve[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude);
                float d = (p - a - along * t).magnitude - Mathf.Lerp(curve[i].w, curve[i + 1].w, t);
                if (d >= best) continue;
                best = d;
                where = (i + t) / (curve.Length - 1);
            }
            return best;
        }

        static Vector3 Slope(Field f, Vector3 p, float e = 0.002f) => new Vector3(
            f(new Vector3(p.x + e, p.y, p.z)) - f(new Vector3(p.x - e, p.y, p.z)),
            f(new Vector3(p.x, p.y + e, p.z)) - f(new Vector3(p.x, p.y - e, p.z)),
            f(new Vector3(p.x, p.y, p.z + e)) - f(new Vector3(p.x, p.y, p.z - e))) / (2f * e);

        public static Mesh Build(params Clay[] pieces)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            foreach (var piece in pieces) Skin(piece, vertices, normals, colors, triangles);
            var mesh = new Mesh();
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Skin(Clay clay, List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles)
        {
            float cell = clay.cell;
            Vector3 origin = clay.bounds.min;
            int nx = Mathf.CeilToInt(clay.bounds.size.x / cell) + 1, ny = Mathf.CeilToInt(clay.bounds.size.y / cell) + 1, nz = Mathf.CeilToInt(clay.bounds.size.z / cell) + 1;
            var grid = new float[nx * ny * nz];
            int At(int x, int y, int z) => x + nx * (y + ny * z);
            Vector3 Point(int x, int y, int z) => origin + new Vector3(x, y, z) * cell;
            Parallel.For(0, nz, z =>
            {
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++) grid[At(x, y, z)] = clay.field(Point(x, y, z));
            });

            var index = new int[grid.Length];
            var points = new List<Vector3>();
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        index[At(x, y, z)] = -1;
                        var sum = Vector3.zero;
                        int hits = 0;
                        for (int axis = 0; axis < 3; axis++)
                            for (int side = 0; side < 4; side++)
                            {
                                int u = side & 1, v = side >> 1;
                                var a = axis == 0 ? new Vector3Int(0, u, v) : axis == 1 ? new Vector3Int(u, 0, v) : new Vector3Int(u, v, 0);
                                var b = a;
                                b[axis] = 1;
                                float da = grid[At(x + a.x, y + a.y, z + a.z)], db = grid[At(x + b.x, y + b.y, z + b.z)];
                                if (da < 0f == db < 0f) continue;
                                sum += Vector3.Lerp(a, b, da / (da - db));
                                hits++;
                            }
                        if (hits == 0) continue;
                        index[At(x, y, z)] = points.Count;
                        points.Add(origin + (new Vector3(x, y, z) + sum / hits) * cell);
                    }

            var placed = points.ToArray();
            var facing = new Vector3[placed.Length];
            var tint = new Color[placed.Length];
            Parallel.For(0, placed.Length, i =>
            {
                var p = placed[i];
                for (int step = 0; step < 4; step++)
                {
                    var g = Slope(clay.field, p);
                    p -= Vector3.ClampMagnitude(g * (clay.field(p) / Mathf.Max(g.sqrMagnitude, 0.05f)), cell * 0.5f);
                }
                if ((p - placed[i]).magnitude < cell * 1.5f) placed[i] = p;
                facing[i] = Slope(clay.field, placed[i], cell * 0.35f).normalized;
                tint[i] = clay.paint(placed[i]).linear;
            });

            int start = vertices.Count;
            vertices.AddRange(placed);
            normals.AddRange(facing);
            colors.AddRange(tint);
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        bool inside = grid[At(x, y, z)] < 0f;
                        if (inside != grid[At(x + 1, y, z)] < 0f) Quad(At(x, y - 1, z - 1), At(x, y, z - 1), At(x, y, z), At(x, y - 1, z), inside);
                        if (inside != grid[At(x, y + 1, z)] < 0f) Quad(At(x - 1, y, z - 1), At(x - 1, y, z), At(x, y, z), At(x, y, z - 1), inside);
                        if (inside != grid[At(x, y, z + 1)] < 0f) Quad(At(x - 1, y - 1, z), At(x, y - 1, z), At(x, y, z), At(x - 1, y, z), inside);
                    }

            void Quad(int a, int b, int c, int d, bool outward)
            {
                int ia = index[a] + start, ib = index[b] + start, ic = index[c] + start, id = index[d] + start;
                if (!outward) (ib, id) = (id, ib);
                triangles.AddRange(new[] { ia, ib, ic, ia, ic, id });
            }
        }

        public static void FrontBackUV(Mesh mesh, float span)
        {
            var vertices = mesh.vertices.ToList();
            var normals = mesh.normals.ToList();
            var colors = mesh.colors.ToList();
            var triangles = mesh.triangles;
            var uv = new Vector2[vertices.Count].ToList();
            var twin = new Dictionary<int, int>();
            Vector2 Map(Vector3 p, bool front) => new Vector2((p.x / span + 0.5f) * 0.5f + (front ? 0f : 0.5f), p.y / span + 0.5f);
            for (int i = 0; i < vertices.Count; i++) uv[i] = Map(vertices[i], true);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                if (vertices[triangles[t]].z + vertices[triangles[t + 1]].z + vertices[triangles[t + 2]].z >= 0f) continue;
                for (int k = 0; k < 3; k++)
                {
                    int v = triangles[t + k];
                    if (!twin.TryGetValue(v, out int copy))
                    {
                        twin[v] = copy = vertices.Count;
                        vertices.Add(vertices[v]);
                        normals.Add(normals[v]);
                        colors.Add(colors[v]);
                        uv.Add(Map(vertices[v], false));
                    }
                    triangles[t + k] = copy;
                }
            }
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
        }
    }
}
