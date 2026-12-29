using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    public class TankMesh
    {
        readonly Mesh terrain, water, honey, grass;
        readonly GameObject grassObject;
        readonly Renderer terrainView, waterView, honeyView;
        // 물이나 꿀이 하나도 없어 이미 빈 메시면 다시 비우지 않는다.
        bool waterEmpty, honeyEmpty;
        readonly List<Vector3> v = new List<Vector3>(), nrm = new List<Vector3>();
        readonly List<Color> col = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> tri = new List<int>();
        static readonly Color[] TopCol = { Palette.Stone, Color.Lerp(Palette.Wood, Palette.WoodDark, 0.35f), Palette.Path };
        static readonly Color Moss = Palette.Grass;
        static readonly Color DryGrass = Color.Lerp(Palette.GrassTip, Palette.Earth, 0.45f);
        float[] surf = new float[0]; bool[] on = new bool[0];

        public TankMesh(Transform root, Material tMat, Material gMat, Material wMat, Material hMat)
        {
            terrain = Make(root, "Terrain", tMat, true, out terrainView);
            grass = Make(root, "Grass", gMat, false, out _);
            grassObject = root.Find("Grass").gameObject;
            honey = Make(root, "Honey", hMat, false, out honeyView);
            water = Make(root, "Water", wMat, false, out waterView);
        }

        /// 어느 카메라(그림자 포함)에든 이번에 그려졌는지
        public bool Seen => terrainView.isVisible || waterView.isVisible || honeyView.isVisible;

        static Mesh Make(Transform root, string name, Material m, bool shadow, out Renderer view)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            view = r;
            return mesh;
        }

        public void ShowGrass(bool on) => grassObject.SetActive(on);

        void Begin() { v.Clear(); nrm.Clear(); col.Clear(); uv.Clear(); tri.Clear(); }

        void End(Mesh m)
        {
            m.Clear();
            m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
        }

        void Vert(Vector3 p, Vector3 n, Color c, Vector2 u) { v.Add(p); nrm.Add(n); col.Add(c); uv.Add(u); }

        static Vector3 Normal(TankSim s, float[] a, int x, int z)
        {
            int n = s.N, l = Mathf.Max(0, x - 1), r = Mathf.Min(n - 1, x + 1), d = Mathf.Max(0, z - 1), u = Mathf.Min(n - 1, z + 1);
            return new Vector3((a[z * n + l] - a[z * n + r]) / ((r - l) * s.cell), 1, (a[d * n + x] - a[u * n + x]) / ((u - d) * s.cell)).normalized;
        }

        static readonly Vector3[] Sides = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
        static int SideCell(int side, int k, int n) => side == 0 ? k : side == 1 ? k * n + n - 1 : side == 2 ? (n - 1) * n + n - 1 - k : (n - 1 - k) * n;

        public void BuildTerrain(TankSim s)
        {
            Begin();
            int n = s.N;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    var c = TopCol[0] * s.top[0][i] + TopCol[1] * s.top[1][i] + TopCol[2] * s.top[2][i];
                    c = Color.Lerp(c, Moss, s.grass[i] * 0.9f) * (1 - 0.34f * s.wet[i]);
                    c.a = Mathf.Clamp01(s.water[i] / 2f);
                    Vert(new Vector3(s.Pos(x), s.h[i], s.Pos(z)), Normal(s, s.h, x, z), c, Vector2.zero);
                }
            Grid(n);
            for (int side = 0; side < 4; side++)
                for (int k = 0; k < n; k++)
                {
                    int i = SideCell(side, k, n);
                    float px = s.Pos(i % n), pz = s.Pos(i / n), y1 = s.mat[0][i], y2 = y1 + s.mat[1][i], y3 = s.h[i];
                    int b = v.Count;
                    Band(px, pz, 0, y1, TopCol[0] * 0.75f, side); Band(px, pz, y1, y2, TopCol[1] * 0.85f, side); Band(px, pz, y2, y3, TopCol[2] * 0.95f, side);
                    if (k == n - 1) continue;
                    for (int q = 0; q < 6; q += 2) Quad(b + q, b + q + 1, b + q + 6, b + q + 7);
                }
            End(terrain);
        }

        void Band(float x, float z, float y0, float y1, Color c, int side)
        {
            c.a = 0;
            Vert(new Vector3(x, y0, z), Sides[side], c, Vector2.zero);
            Vert(new Vector3(x, y1, z), Sides[side], c, Vector2.zero);
        }

        void Quad(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(c); tri.Add(b); tri.Add(d); }

        void Grid(int n)
        {
            for (int z = 0; z < n - 1; z++)
                for (int x = 0; x < n - 1; x++) Quad(z * n + x, (z + 1) * n + x, z * n + x + 1, (z + 1) * n + x + 1);
        }

        public void BuildLiquids(TankSim s)
        {
            honeyEmpty = Liquid(honey, s, s.honey, null, 0.015f, honeyEmpty);
            waterEmpty = Liquid(water, s, s.water, s.honey, 0.012f, waterEmpty);
        }

        /// 메시가 비었으면 true를 돌려준다.
        bool Liquid(Mesh mesh, TankSim s, float[] depth, float[] under, float min, bool wasEmpty)
        {
            int n = s.N, count = n * n;
            if (surf.Length != count) { surf = new float[count]; on = new bool[count]; }
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                on[i] = depth[i] > min; any |= on[i];
                surf[i] = Mathf.Min(s.h[i] + s.rock[i] + (under != null ? under[i] : 0) + depth[i], s.wall - 0.05f);
            }
            if (!any && wasEmpty) return true;
            Begin();
            if (any)
            {
                for (int z = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        int i = z * n + x;
                        if (on[i]) continue;
                        float sum = 0; int c = 0;
                        for (int dz = -1; dz <= 1; dz++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = x + dx, zz = z + dz;
                                if (xx < 0 || zz < 0 || xx >= n || zz >= n || !on[zz * n + xx]) continue;
                                sum += surf[zz * n + xx]; c++;
                            }
                        surf[i] = Mathf.Min(c > 0 ? sum / c : float.MaxValue, s.h[i] + s.rock[i] - 0.04f);
                    }
                for (int z = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        int i = z * n + x;
                        float speed = under != null ? new Vector2(s.vx[i], s.vz[i]).magnitude : 0;
                        var c = new Color(on[i] ? Mathf.Clamp01(depth[i] / 2f) : 0, Mathf.Clamp01((speed - 1.3f) * 0.6f), 0, 1);
                        Vert(new Vector3(s.Pos(x), surf[i], s.Pos(z)), Normal(s, surf, x, z), c, under != null ? new Vector2(s.vx[i], s.vz[i]) : Vector2.zero);
                    }
                for (int z = 0; z < n - 1; z++)
                    for (int x = 0; x < n - 1; x++)
                    {
                        int i = z * n + x;
                        if (on[i] || on[i + 1] || on[i + n] || on[i + n + 1]) Quad(i, i + n, i + 1, i + n + 1);
                    }
                for (int side = 0; side < 4; side++)
                    for (int k = 0; k < n; k++)
                    {
                        int i = SideCell(side, k, n), b = v.Count;
                        float px = s.Pos(i % n), pz = s.Pos(i / n), y0 = s.h[i] + (under != null ? under[i] : 0);
                        var c = new Color(0.45f, 0, 0, 1);
                        Vert(new Vector3(px, Mathf.Min(y0, surf[i]), pz), Sides[side], c, Vector2.zero);
                        Vert(new Vector3(px, surf[i], pz), Sides[side], c, Vector2.zero);
                        if (k < n - 1 && (on[i] || on[SideCell(side, k + 1, n)])) Quad(b, b + 1, b + 2, b + 3);
                    }
            }
            End(mesh);
            return !any;
        }

        static float Hash(int i) { float f = Mathf.Sin(i * 12.9898f) * 43758.547f; return f - Mathf.Floor(f); }

        public void BuildGrass(TankSim s)
        {
            Begin();
            int n = s.N;
            for (int z = 1; z < n - 1; z++)
                for (int x = 1; x < n - 1; x++)
                {
                    int i = z * n + x;
                    float g = s.grass[i];
                    if (g < 0.06f) continue;
                    var c = Color.Lerp(DryGrass, Palette.Grass, Mathf.Clamp01(s.wet[i] * 2.5f));
                    for (int k = 0; k < 5; k++)
                    {
                        float a = Hash(i * 5 + k), b = Hash(i * 11 + k + 5), ang = a * 6.28f, len = (0.16f + 0.3f * b) * g;
                        var p = new Vector3(s.Pos(x) + (a - 0.5f) * s.cell, 0, s.Pos(z) + (b - 0.5f) * s.cell);
                        p.y = s.Ground(p.x, p.z) - 0.02f;
                        var side = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.035f;
                        var tint = c * (0.8f + 0.35f * b); tint.a = 0;
                        int q = v.Count;
                        Vert(p - side, Vector3.up, tint * 0.75f, Vector2.zero);
                        Vert(p + side, Vector3.up, tint * 0.75f, Vector2.zero);
                        Vert(p + new Vector3(side.z * 2.2f, len, -side.x * 2.2f), Vector3.up, tint * 1.15f, Vector2.up);
                        tri.Add(q); tri.Add(q + 1); tri.Add(q + 2);
                    }
                }
            End(grass);
        }
    }
}
