using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 비바리움 안의 땅과 물을 보여 주고 고친다.
    public class TerrariumView : MonoBehaviour
    {
        const float Brush = 1.9f, SoilPerSecond = 1.5f, WaterPerSecond = 0.9f, DryDepth = 0.02f;
        static readonly Color Bare = new Color(1.3f, 0.6f, 0.5f); // 풀색에 곱하면 흙색이 된다

        public MeshFilter water;
        public GrassField grass;
        public System.Action SoilChanged;

        public Terrarium Land { get; private set; }

        MeshFilter filter, grassFilter;
        MeshCollider body;
        Mesh groundMesh, waterMesh;
        Vector3[] grassBase;
        float flowLeft, soundLeft;
        bool soilDirty;

        void Awake()
        {
            filter = GetComponent<MeshFilter>();
            body = GetComponent<MeshCollider>();
            filter.sharedMesh = groundMesh = new Mesh { name = "Ground" };
            water.sharedMesh = waterMesh = new Mesh { name = "Water" };
        }

        public void Show(Terrarium land)
        {
            Land = land;
            RefreshSoil();
            FillWater(land, waterMesh);
        }

        /// 화면 가운데가 가리키는 땅
        public bool Aim(Transform eye, out Vector3 point)
        {
            bool hit = body.Raycast(new Ray(eye.position, eye.forward), out var info, 60f);
            point = info.point;
            return hit;
        }

        public void Soil(Vector3 point, bool dig)
        {
            Land.AddSoil(Local(point), Brush, SoilPerSecond * (dig ? -1f : 1f) * Time.deltaTime);
            soilDirty = true;
            Fx.Trail(point + Vector3.up * 0.3f, Palette.Earth, 0.3f);
            Rustle(Sound.Earth);
        }

        public void Water(Vector3 point, bool drain)
        {
            if (!Land.AddWater(Local(point), Brush, WaterPerSecond * (drain ? -1f : 1f) * Time.deltaTime)) GameUI.Instance.Toast("물이 가득 찼습니다. Shift+우클릭으로 빼세요");
            Fx.Trail(point + Vector3.up * 0.6f, Palette.Water, 0.3f);
            Rustle(Sound.Water);
        }

        Vector2 Local(Vector3 point) => new Vector2(point.x - transform.position.x, point.z - transform.position.z);
        public float HeightAt(Vector3 point) => transform.position.y + Land.SoilAt(Local(point));

        void Rustle(Sound sound)
        {
            if (soundLeft > 0f) return;
            soundLeft = 0.45f;
            Sfx.Play(sound, 0.22f, 0.2f);
        }

        void Update()
        {
            soundLeft -= Time.deltaTime;
            if (Land == null || !GameManager.Instance.InsideVivarium) return;
            flowLeft -= Time.deltaTime;
            if (flowLeft > 0f) return;
            flowLeft = 1f / 30f;
            if (soilDirty) RefreshSoil();
            float moved = 0f;
            for (int i = 0; i < 3; i++) moved = Mathf.Max(moved, Land.Flow());
            if (moved > 0.0002f || soilDirty) FillWater(Land, waterMesh);
            soilDirty = false;
        }

        void RefreshSoil()
        {
            FillSoil(Land, groundMesh);
            body.sharedMesh = groundMesh;
            BendGrass();
            SoilChanged?.Invoke();
        }

        /// 풀을 땅 높이에 맞추고, 물속이나 새로 쌓은 흙 위의 풀은 감춘다.
        void BendGrass()
        {
            if (grassFilter == null)
            {
                grassFilter = grass.GetComponentInChildren<MeshFilter>();
                if (grassFilter == null) return;
                grassBase = grassFilter.sharedMesh.vertices;
            }
            var points = (Vector3[])grassBase.Clone();
            for (int i = 0; i < points.Length; i += 3)
            {
                float height = Land.SoilAt(new Vector2(points[i].x, points[i].z));
                bool hidden = Mathf.Abs(height) > 0.12f;
                for (int k = 0; k < 3; k++) points[i + k].y = hidden ? -1.5f : points[i + k].y + height;
            }
            grassFilter.sharedMesh.vertices = points;
        }

        // ── 메시 ─────────────────────────────────────────

        static readonly List<Vector3> vertices = new List<Vector3>();
        static readonly List<Color> colors = new List<Color>();
        static readonly List<int> triangles = new List<int>();

        public static void FillSoil(Terrarium land, Mesh mesh)
        {
            vertices.Clear(); colors.Clear();
            for (int i = 0; i < Terrarium.Size * Terrarium.Size; i++)
            {
                vertices.Add(Round(i, land.Soil(i)));
                colors.Add(Color.Lerp(Color.white, Bare, Mathf.InverseLerp(0.06f, 0.3f, Mathf.Abs(land.Soil(i)))));
            }
            Commit(mesh, i => true);
        }

        public static void FillWater(Terrarium land, Mesh mesh)
        {
            vertices.Clear(); colors.Clear();
            for (int i = 0; i < Terrarium.Size * Terrarium.Size; i++)
            {
                bool wet = land.Water(i) > DryDepth;
                // 마른 칸은 땅 밑으로 내려 물가가 자연스럽게 잘린다.
                vertices.Add(Round(i, land.Soil(i) + (wet ? land.Water(i) : -0.08f)));
                colors.Add(Color.white);
            }
            Commit(mesh, i => land.Water(i) > DryDepth);
        }

        /// 네모난 칸의 가장자리를 유리병에 맞춰 둥글린다.
        static Vector3 Round(int index, float height)
        {
            Vector2 p = Vector2.ClampMagnitude(Terrarium.At(index), Terrarium.Extent - 0.02f);
            return new Vector3(p.x, height, p.y);
        }

        static void Commit(Mesh mesh, System.Predicate<int> shown)
        {
            const int n = Terrarium.Size;
            triangles.Clear();
            for (int y = 0; y < n - 1; y++)
                for (int x = 0; x < n - 1; x++)
                {
                    int a = y * n + x, b = a + 1, c = a + n, d = c + 1;
                    bool inside = Terrarium.At(a).magnitude < Terrarium.Extent || Terrarium.At(b).magnitude < Terrarium.Extent || Terrarium.At(c).magnitude < Terrarium.Extent || Terrarium.At(d).magnitude < Terrarium.Extent;
                    if (!inside || !(shown(a) || shown(b) || shown(c) || shown(d))) continue;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
