using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// 임시 모델용 도형. 외곽선이 갈라지지 않도록 평균 법선을 UV3에 넣는다. 크기는 대략 1이다.
    public static class MeshFactory
    {
        public static readonly Dictionary<string, Func<Mesh>> All = new Dictionary<string, Func<Mesh>>
        {
            { "Ball", () => Lathe(24, Arc(14, a => new Vector2(Mathf.Sin(a) * 0.5f, -Mathf.Cos(a) * 0.5f))) },
            { "Drop", () => Lathe(24, Arc(20, a => new Vector2(Mathf.Sin(a) * Mathf.Pow(Mathf.Cos(a * 0.5f), 1.5f) * 0.71f, (1f - Mathf.Cos(a)) * 0.5f))) },
            { "Cone", () => Lathe(20, P(0, 0), P(0.44f, 0), P(0.5f, 0.03f), P(0.47f, 0.09f), P(0.27f, 0.5f), P(0.07f, 0.93f), P(0.03f, 0.985f), P(0, 1)) },
            { "Rod", () => Lathe(18, P(0, -0.5f), P(0.42f, -0.5f), P(0.49f, -0.47f), P(0.5f, -0.42f), P(0.5f, 0.42f), P(0.49f, 0.47f), P(0.42f, 0.5f), P(0, 0.5f)) },
            { "Dome", () => Lathe(28, P(0, 0), P(0.4f, 0), P(0.485f, 0.015f), P(0.5f, 0.06f), P(0.47f, 0.18f), P(0.38f, 0.33f), P(0.24f, 0.44f), P(0.1f, 0.49f), P(0, 0.5f)) },
            { "Robe", () => Lathe(24, P(0, 0), P(0.44f, 0), P(0.5f, 0.04f), P(0.47f, 0.12f), P(0.36f, 0.4f), P(0.3f, 0.62f), P(0.31f, 0.78f), P(0.24f, 0.93f), P(0.1f, 1f), P(0, 1f)) },
            { "Hat", () => Bend(Lathe(28, P(0, 0.02f), P(0.3f, 0.02f), P(0.72f, -0.05f), P(0.78f, -0.03f), P(0.76f, 0.01f), P(0.34f, 0.08f), P(0.31f, 0.14f), P(0.23f, 0.45f), P(0.13f, 0.75f), P(0.06f, 0.96f), P(0.02f, 1f), P(0, 1f)), 0.42f) },
            { "Volcano", () => Lathe(9, P(0, 0), P(0.5f, 0), P(0.46f, 0.12f), P(0.34f, 0.42f), P(0.25f, 0.8f), P(0.2f, 0.86f), P(0.16f, 0.8f), P(0, 0.78f)) },
            { "Jar", () => Lathe(32, P(0.3f, 0), P(0.46f, 0.01f), P(0.52f, 0.06f), P(0.53f, 0.2f), P(0.53f, 0.72f), P(0.49f, 0.86f), P(0.39f, 0.95f), P(0.38f, 1.02f), P(0.42f, 1.05f)) },
            { "Tube", () => Lathe(64, P(0.5f, 0), P(0.5f, 0.5f), P(0.5f, 1f)) },
            { "Peak", Peak },
            { "Torus", Torus },
            { "Box", RoundBox },
            { "Rock", () => Rock(3) },
            { "Boulder", () => Rock(8) },
            { "Crystal", Crystal },
            { "Terrain", Terrain },
        };

        static Vector2 P(float r, float y) => new Vector2(r, y);

        static Vector2[] Arc(int steps, Func<float, Vector2> f) =>
            Enumerable.Range(0, steps + 1).Select(i => { var p = f(i * Mathf.PI / steps); return new Vector2(i == 0 || i == steps ? 0f : p.x, p.y); }).ToArray();

        /// 옆모습(반지름, 높이)을 아래에서 위로 주면 돌려서 입체로 만든다.
        static Mesh Lathe(int segments, params Vector2[] profile)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var p in profile)
                for (int s = 0; s < segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x));
                }
            for (int ring = 0; ring < profile.Length - 1; ring++)
                for (int s = 0; s < segments; s++)
                {
                    int a = ring * segments + s, b = ring * segments + (s + 1) % segments, c = a + segments, d = b + segments;
                    if (profile[ring].x > 0f) triangles.AddRange(new[] { a, c, b });
                    if (profile[ring + 1].x > 0f) triangles.AddRange(new[] { b, c, d });
                }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return Finish(mesh, true);
        }

        static Mesh Bend(Mesh mesh, float amount)
        {
            mesh.vertices = mesh.vertices.Select(v => v + new Vector3(0.25f, -0.18f, -1f) * (amount * Mathf.Pow(Mathf.Max(0f, v.y), 2.6f))).ToArray();
            return Finish(mesh, true);
        }

        static Mesh Torus()
        {
            const int around = 32, tube = 10;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < around; i++)
                for (int j = 0; j < tube; j++)
                {
                    float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / tube;
                    float r = 0.45f + Mathf.Cos(b) * 0.05f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * 0.05f, Mathf.Sin(a) * r));
                    int i2 = (i + 1) % around, j2 = (j + 1) % tube;
                    int p = i * tube + j, q = i2 * tube + j, u = i * tube + j2, w = i2 * tube + j2;
                    triangles.AddRange(new[] { p, u, q, q, u, w });
                }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return Finish(mesh, true);
        }

        static Mesh RoundBox()
        {
            const float r = 0.13f;
            float[] steps = { -0.5f, -0.5f + r * 0.3f, -0.5f + r, 0.5f - r, 0.5f - r * 0.3f, 0.5f };
            var faces = new List<Vector3>();
            for (int axis = 0; axis < 3; axis++)
                foreach (float side in new[] { -0.5f, 0.5f })
                    for (int i = 0; i < 5; i++)
                        for (int j = 0; j < 5; j++)
                        {
                            Vector3 At(int u, int v)
                            {
                                var p = Vector3.zero;
                                p[axis] = side; p[(axis + 1) % 3] = steps[u]; p[(axis + 2) % 3] = steps[v];
                                var inner = new Vector3(Mathf.Clamp(p.x, r - 0.5f, 0.5f - r), Mathf.Clamp(p.y, r - 0.5f, 0.5f - r), Mathf.Clamp(p.z, r - 0.5f, 0.5f - r));
                                return inner + (p - inner).normalized * r;
                            }
                            faces.AddRange(new[] { At(i, j), At(i + 1, j), At(i, j + 1), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1) });
                        }
            return FromFaces(faces, Vector3.zero, true);
        }

        static Mesh Rock(int seed)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var points = new[] { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            int[] index = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            Vector3 Bump(Vector3 v)
            {
                v.Normalize();
                float n = Mathf.PerlinNoise(v.x * 1.7f + seed * 3.1f + 9f, v.y * 1.7f + v.z * 2.3f + seed);
                v *= 0.36f + n * 0.26f;
                v.y = Mathf.Max(v.y, -0.32f);
                return v;
            }
            var faces = new List<Vector3>();
            for (int i = 0; i < index.Length; i += 3)
            {
                Vector3 a = points[index[i]], b = points[index[i + 1]], c = points[index[i + 2]];
                Vector3 ab = (a + b) / 2f, bc = (b + c) / 2f, ca = (c + a) / 2f;
                foreach (var v in new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }) faces.Add(Bump(v));
            }
            return FromFaces(faces, Vector3.zero, false);
        }

        static Mesh Crystal()
        {
            var faces = new List<Vector3>();
            var tip = new Vector3(0.05f, 1f, 0.03f);
            Vector3 Ring(int i, float r, float y) => new Vector3(Mathf.Cos(i * Mathf.PI / 3f) * r, y, Mathf.Sin(i * Mathf.PI / 3f) * r);
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = Ring(i, 0.17f, 0f), b = Ring(i + 1, 0.17f, 0f), c = Ring(i, 0.25f, 0.62f), d = Ring(i + 1, 0.25f, 0.62f);
                faces.AddRange(new[] { a, b, c, b, d, c, c, d, tip });
            }
            return FromFaces(faces, Vector3.up * 0.5f, false);
        }

        static Mesh Peak()
        {
            var faces = new List<Vector3>();
            float[] heights = { 0f, 0.3f, 0.62f, 1f }, radii = { 0.5f, 0.34f, 0.15f, 0f };
            Vector3 At(int ring, int i)
            {
                i %= 10;
                float jag = 0.78f + 0.44f * Mathf.PerlinNoise(i * 1.37f + 0.4f, ring * 2.1f + 0.7f);
                float a = (i + ring * 0.5f) * Mathf.PI / 5f;
                return new Vector3(Mathf.Cos(a) * radii[ring] * jag, heights[ring] * (ring == 3 ? 1f : 0.9f + 0.25f * (jag - 1f)), Mathf.Sin(a) * radii[ring] * jag);
            }
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 10; i++)
                {
                    faces.AddRange(new[] { At(ring, i), At(ring, i + 1), At(ring + 1, i) });
                    if (ring < 2) faces.AddRange(new[] { At(ring, i + 1), At(ring + 1, i + 1), At(ring + 1, i) });
                }
            return FromFaces(faces, Vector3.up * 0.2f, false);
        }

        static Mesh Terrain()
        {
            const float step = 4f;
            const int nx = 74, nz = 84;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                {
                    float px = -148f + x * step, pz = -138f + z * step;
                    vertices.Add(new Vector3(px, WorldLayout.Height(px, pz), pz));
                    if (x == nx || z == nz) continue;
                    int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return Finish(mesh, true);
        }

        /// 삼각형 꼭짓점 목록으로 만든다. 바깥을 향하도록 방향을 맞춘다.
        static Mesh FromFaces(List<Vector3> points, Vector3 center, bool smooth)
        {
            var triangles = new List<int>();
            for (int i = 0; i < points.Count; i += 3)
            {
                bool outward = Vector3.Dot(Vector3.Cross(points[i + 1] - points[i], points[i + 2] - points[i]), (points[i] + points[i + 1] + points[i + 2]) / 3f - center) > 0f;
                triangles.AddRange(outward ? new[] { i, i + 1, i + 2 } : new[] { i, i + 2, i + 1 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            Finish(mesh, false);
            if (smooth)
            {
                var averaged = new List<Vector3>();
                mesh.GetUVs(3, averaged);
                mesh.SetNormals(averaged);
            }
            return mesh;
        }

        static Mesh Finish(Mesh mesh, bool shared)
        {
            mesh.RecalculateNormals();
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var sums = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 2000f);
            for (int i = 0; i < vertices.Length; i++)
            {
                sums.TryGetValue(Key(vertices[i]), out var sum);
                sums[Key(vertices[i])] = sum + normals[i];
            }
            var smooth = vertices.Select(v => sums[Key(v)].normalized).ToList();
            // 돌린 도형의 꼭대기처럼 한 점에 모인 꼭짓점도 매끈하게 한다.
            if (shared) mesh.SetNormals(smooth);
            mesh.SetUVs(3, smooth);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
