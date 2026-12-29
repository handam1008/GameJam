using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    /// <summary>
    /// 땅은 2m 격자라 절벽 한 칸이 길쭉한 삼각형 하나로 늘어난다. 가파른 칸만 잘게 나누고
    /// 가장자리를 고르게 편 뒤 바위처럼 울퉁불퉁하게 밀어낸, 눈에 보이는 메시를 만든다.
    /// 부딪히는 메시는 격자 그대로 둔다.
    /// </summary>
    static class CliffFace
    {
        const float Steep = 7f;     // 이웃 칸과 이만큼 차이 나면 절벽
        const float Finest = 2.1f;  // 절벽 삼각형의 가장 긴 변

        struct Point
        {
            public Vector3 at;
            public Vector2 outward; // 절벽이 바라보는 쪽. 길이는 울퉁불퉁한 세기
            public float share;     // 0 평지, 1 절벽
        }

        static readonly List<Point> points = new List<Point>();
        static readonly List<int> triangles = new List<int>(), kept = new List<int>();
        static readonly Dictionary<long, int> middles = new Dictionary<long, int>();
        static readonly Stack<(int, int, int)> waiting = new Stack<(int, int, int)>();

        /// <summary>절벽이 없는 조각이면 null.</summary>
        public static Mesh Build(int x0, int z0, int nx, int nz, Vector3[] flat)
        {
            points.Clear(); triangles.Clear(); kept.Clear(); middles.Clear();
            // 이웃 조각과 법선이 이어지게 한 칸 넓게 만들고 바깥 칸은 버린다
            int wide = nx + 3;
            bool any = false;
            for (int z = -1; z <= nz + 1; z++)
                for (int x = -1; x <= nx + 1; x++)
                {
                    var point = Grid(x0 + x, z0 + z);
                    any |= point.share > 0f;
                    points.Add(point);
                }
            if (!any) return null;

            for (int z = 0; z < nz + 2; z++)
                for (int x = 0; x < nx + 2; x++)
                {
                    int v = z * wide + x, up = v + wide;
                    bool inside = x > 0 && x <= nx && z > 0 && z <= nz;
                    Split(v, up, v + 1, inside);
                    Split(v + 1, up, up + 1, inside);
                }

            var at = new Vector3[points.Count];
            for (int i = 0; i < at.Length; i++) at[i] = Push(points[i]);
            var sums = new Vector3[at.Length];
            Lean(triangles, at, sums);
            Lean(kept, at, sums);

            // 안쪽에서 쓰는 점만 남긴다
            var place = new int[at.Length];
            var vertices = new List<Vector3>(at.Length);
            var normals = new List<Vector3>(at.Length);
            var shares = new List<Vector2>(at.Length);
            for (int i = 0; i < kept.Count; i++)
            {
                int p = kept[i];
                if (place[p] == 0)
                {
                    vertices.Add(at[p]);
                    int x = p % wide - 1, z = p / wide - 1;
                    bool grid = p < wide * (nz + 3), calm = grid && points[p].share == 0f;
                    normals.Add(calm ? flat[z * (nx + 1) + x] : sums[p].normalized);
                    shares.Add(new Vector2(points[p].share, 0f));
                    place[p] = vertices.Count;
                }
                kept[i] = place[p] - 1;
            }
            var mesh = new Mesh { name = "Ground Face", hideFlags = HideFlags.DontSave, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, shares);
            mesh.SetTriangles(kept, 0);
            return mesh;
        }

        static void Lean(List<int> list, Vector3[] at, Vector3[] sums)
        {
            for (int i = 0; i < list.Count; i += 3)
            {
                int a = list[i], b = list[i + 1], c = list[i + 2];
                var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
                sums[a] += n; sums[b] += n; sums[c] += n;
            }
        }

        static Point Grid(int c, int r)
        {
            float h = WorldLayout.HeightAt(c, r), low = h, high = h;
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    float near = WorldLayout.HeightAt(c + x, r + z);
                    if (near < low) low = near;
                    if (near > high) high = near;
                }
            var point = new Point { at = new Vector3(WorldLayout.Origin.x + c * WorldLayout.Cell, h, WorldLayout.Origin.y + r * WorldLayout.Cell) };
            float span = high - low;
            if (span <= Steep || high < WorldLayout.WaterLevel + 0.5f) return point;

            // 둘레를 뭉갠 높이로 절벽이 바라보는 쪽과 가장자리까지의 거리를 잰다
            float middle = Smooth(c, r);
            var slope = new Vector2(Smooth(c + 1, r) - Smooth(c - 1, r), Smooth(c, r + 1) - Smooth(c, r - 1)) / (2f * WorldLayout.Cell);
            float steep = slope.magnitude;
            if (steep < 0.05f) return point;
            var outward = -slope / steep;
            point.share = Mathf.Clamp01((span - Steep) / 3f);

            // 톱니처럼 들쭉날쭉한 윗변과 아랫변을 매끈한 선 위로 옮긴다
            float side = (h - (low + high) / 2f) / span * 2f;
            if (Mathf.Abs(side) > 0.55f)
            {
                float gap = (middle - (low + high) / 2f) / steep - Mathf.Sign(side) * WorldLayout.Cell * 0.5f;
                var move = outward * Mathf.Clamp(gap, -0.85f, 0.85f) * point.share;
                point.at.x += move.x;
                point.at.z += move.y;
            }
            point.outward = outward * point.share * Mathf.Clamp(span / 11f, 0.35f, 1f) * (side > 0.55f ? 0.55f : 1f);
            return point;
        }

        static float Smooth(int c, int r)
        {
            float sum = 0f;
            for (int z = -2; z <= 2; z++)
                for (int x = -2; x <= 2; x++)
                    sum += WorldLayout.HeightAt(c + x, r + z) * Weight(x) * Weight(z);
            return sum / 256f;
        }

        static float Weight(int step) => step == 0 ? 6f : step == 1 || step == -1 ? 4f : 1f;

        // 긴 변부터 반씩 나눈다. 나눌지는 변만 보고 정하므로 이웃 삼각형과 틈이 생기지 않는다
        static void Split(int a, int b, int c, bool inside)
        {
            var list = inside ? kept : triangles;
            waiting.Push((a, b, c));
            while (waiting.Count > 0)
            {
                (a, b, c) = waiting.Pop();
                float ab = Length(a, b), bc = Length(b, c), ca = Length(c, a);
                if (ab <= Finest && bc <= Finest && ca <= Finest) { list.Add(a); list.Add(b); list.Add(c); }
                else if (ab >= bc && ab >= ca) { int m = Middle(a, b); waiting.Push((a, m, c)); waiting.Push((m, b, c)); }
                else if (bc >= ca) { int m = Middle(b, c); waiting.Push((a, b, m)); waiting.Push((a, m, c)); }
                else { int m = Middle(c, a); waiting.Push((a, b, m)); waiting.Push((m, b, c)); }
            }
        }

        static float Length(int a, int b)
        {
            Point p = points[a], q = points[b];
            if (p.share + q.share <= 0f) return 0f;
            float x = p.at.x - q.at.x, y = p.at.y - q.at.y, z = p.at.z - q.at.z;
            return Mathf.Sqrt(x * x + y * y + z * z);
        }

        static int Middle(int a, int b)
        {
            long key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;
            if (middles.TryGetValue(key, out int index)) return index;
            Point p = points[a], q = points[b];
            points.Add(new Point { at = (p.at + q.at) / 2f, outward = (p.outward + q.outward) / 2f, share = (p.share + q.share) / 2f });
            return middles[key] = points.Count - 1;
        }

        static Vector3 Push(Point p)
        {
            if (p.share <= 0f) return p.at;
            float x = p.at.x, y = p.at.y, z = p.at.z;
            float warp = Mathf.PerlinNoise(x * 0.07f + 40f, z * 0.07f + 90f);
            float broad = Mathf.PerlinNoise(x * 0.13f + y * 0.05f + 300f, z * 0.13f - y * 0.04f + 300f) - 0.5f;
            float rib = Mathf.Abs(Mathf.PerlinNoise((x + z) * 0.27f + y * 0.03f + 500f, (x - z) * 0.27f + y * 0.05f + 500f) - 0.5f) * 2f;
            // 층마다 위쪽이 튀어나오고 아래쪽이 파인 지층
            float layer = y * 0.36f + warp * 3f + broad * 0.8f, step = layer - Mathf.Floor(layer);
            float ledge = step < 0.8f ? step / 0.8f : (1f - step) / 0.2f;
            float chip = Mathf.PerlinNoise(x * 0.8f + y * 0.5f + 700f, z * 0.8f + y * 0.7f + 700f) - 0.5f;
            float push = broad * 1.7f + (rib - 0.4f) * 0.8f + (ledge - 0.5f) * 0.65f + chip * 0.45f;
            return new Vector3(x + p.outward.x * push, y, z + p.outward.y * push);
        }
    }
}
