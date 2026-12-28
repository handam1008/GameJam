using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    /// 시작할 때 풀과 꽃을 구역별 메시로 만든다. 에셋으로 저장하지 않아 저장소가 커지지 않는다.
    public class GrassField : MonoBehaviour
    {
        public Material material;
        [Tooltip("1제곱미터당 풀 포기 수")] public float density = 2.2f;
        [Tooltip("0보다 크면 필드 대신 이 자리의 원판에만 심는다 (비바리움 안)")] public float discRadius;

        const float ChunkSize = 18f;
        static readonly Color[] Flowers = { Palette.Gold, Palette.Cream, Palette.Magic, Palette.Fire };

        static readonly Color SoftTip = Color.Lerp(Palette.Grass, Palette.GrassTip, 0.6f);

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();
        System.Random random;

        float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

        void Start()
        {
            random = new System.Random(11);
            if (discRadius > 0f)
            {
                BuildDisc();
                return;
            }
            for (float x = -90f; x < 90f; x += ChunkSize)
                for (float z = -80f; z < WorldLayout.GateZ; z += ChunkSize)
                    BuildChunk(x, z);
        }

        void BuildChunk(float x0, float z0)
        {
            vertices.Clear(); normals.Clear(); colors.Clear(); triangles.Clear();
            int count = (int)(ChunkSize * ChunkSize * density);
            for (int i = 0; i < count; i++)
            {
                var p = new Vector2(x0 + Next(0f, ChunkSize), z0 + Next(0f, ChunkSize));
                if (p.y > WorldLayout.GateZ - 3f || WorldLayout.PathDistance(p) < 0.7f) continue;
                float height = WorldLayout.Height(p.x, p.y);
                if (height > 7f) continue;
                float patch = Mathf.PerlinNoise(p.x * 0.09f + 40f, p.y * 0.09f + 40f);
                if (Next(0f, 1f) > patch * 1.7f) continue;

                Color root = Palette.GrassDark, tip = SoftTip;
                float size = Next(0.35f, 0.75f) * (0.6f + patch * 0.7f);
                for (int zone = 0; zone < 4; zone++)
                {
                    if (Vector2.Distance(p, WorldLayout.Zones[zone]) > WorldLayout.ZoneRadius - 1f) continue;
                    var element = WorldLayout.Elements[zone];
                    if (element == Element.Fire && Next(0f, 1f) < 0.75f) { size = 0f; break; }
                    root = Color.Lerp(ElementChart.Color(element), Palette.Ink, 0.35f);
                    tip = Color.Lerp(ElementChart.Color(element), Palette.Cream, 0.2f);
                }
                if (size <= 0f) continue;

                var origin = new Vector3(p.x, height, p.y);
                AddTuft(origin, size, root, tip);
                if (Next(0f, 1f) < 0.035f) AddFlower(origin, size + 0.15f, Flowers[random.Next(Flowers.Length)]);
            }
            Commit();
        }

        void BuildDisc()
        {
            for (int i = 0; i < 520; i++)
            {
                float angle = Next(0f, Mathf.PI * 2f), distance = Mathf.Sqrt(Next(0.02f, 1f)) * discRadius;
                var origin = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                float size = Next(0.25f, 0.6f);
                AddTuft(origin, size, Palette.GrassDark, SoftTip);
                if (i % 9 == 0) AddFlower(origin, size + 0.15f, Flowers[random.Next(Flowers.Length)]);
            }
            Commit();
        }

        void Commit()
        {
            if (vertices.Count == 0) return;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "Grass" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("GrassChunk", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void AddTuft(Vector3 origin, float size, Color root, Color tip)
        {
            for (int blade = 0; blade < 3; blade++)
            {
                float angle = Next(0f, Mathf.PI * 2f);
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var start = origin + new Vector3(Next(-0.14f, 0.14f), 0f, Next(-0.14f, 0.14f));
                float h = size * Next(0.75f, 1.15f);
                AddTriangle(start - side * 0.055f, start + side * 0.055f,
                    start + Vector3.up * h + new Vector3(Next(-0.16f, 0.16f), 0f, Next(-0.16f, 0.16f)), root, tip);
            }
        }

        void AddFlower(Vector3 origin, float height, Color color)
        {
            var top = origin + Vector3.up * height;
            AddTriangle(origin + Vector3.left * 0.025f, origin + Vector3.right * 0.025f, top, Palette.GrassDark, Palette.GrassTip);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f;
                var out1 = new Vector3(Mathf.Cos(a - 0.5f), 0.35f, Mathf.Sin(a - 0.5f)) * 0.14f;
                var out2 = new Vector3(Mathf.Cos(a + 0.5f), 0.35f, Mathf.Sin(a + 0.5f)) * 0.14f;
                AddTriangle(top + out1, top + out2, top, color, Color.Lerp(color, Palette.Gold, 0.5f));
            }
        }

        void AddTriangle(Vector3 a, Vector3 b, Vector3 tip, Color root, Color tipColor)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(tip);
            // 법선을 위로 두면 땅과 같은 밝기가 되어 자연스럽게 이어진다.
            for (int k = 0; k < 3; k++) normals.Add(Vector3.up);
            colors.Add(root); colors.Add(root); colors.Add(tipColor);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }
    }
}
