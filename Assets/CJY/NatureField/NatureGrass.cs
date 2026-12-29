using System.Collections.Generic;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;

namespace NatureField
{
    /// Codex가 배경을 만들 때 쓰던 풀. RYU의 풀이 새 방식으로 바뀌어 예전 것을 CJY에 따로 둔다.
    /// WaterSense가 지역 이름을 잠시 바꾸는 동안(-1~1)을 피해 나중에 돈다.
    [DefaultExecutionOrder(10)]
    public class NatureGrass : MonoBehaviour
    {
        public Material material;
        [Tooltip("1제곱미터당 풀 포기 수")] public float density = 2.2f;

        const float ChunkSize = 20f;
        const float ViewDistance = 85f;
        static readonly Color[] Flowers = { Palette.Gold, Palette.Cream, Palette.Magic, Palette.Fire };

        static readonly Color SoftTip = Color.Lerp(Palette.Grass, Palette.GrassTip, 0.6f);

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> heights = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        readonly List<Vector2> waiting = new List<Vector2>();
        readonly List<(Vector2 center, GameObject chunk)> planted = new List<(Vector2, GameObject)>();
        System.Random random;
        float nextLook;
        float ground;

        float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

        void Start()
        {
            random = new System.Random(11);
            for (float x = WorldLayout.Origin.x; x < WorldLayout.Origin.x + WorldLayout.Size.x; x += ChunkSize)
                for (float z = WorldLayout.Origin.y; z < WorldLayout.Origin.y + WorldLayout.Size.y; z += ChunkSize)
                    waiting.Add(new Vector2(x, z));
            while (BuildNearest()) { }
        }

        void Update()
        {
            BuildNearest();
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.1f;
            var here = PlayerPoint;
            foreach (var (center, chunk) in planted)
            {
                bool near = Vector2.Distance(center, here) < ViewDistance;
                if (chunk.activeSelf != near) chunk.SetActive(near);
            }
        }

        static Vector2 PlayerPoint
        {
            get
            {
                var position = GameManager.Instance.player.transform.position;
                return new Vector2(position.x, position.z);
            }
        }

        bool BuildNearest()
        {
            int best = -1;
            float bestDistance = ViewDistance;
            for (int i = 0; i < waiting.Count; i++)
            {
                float distance = Vector2.Distance(waiting[i] + Vector2.one * ChunkSize * 0.5f, PlayerPoint);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = i;
            }
            if (best < 0) return false;
            var corner = waiting[best];
            waiting.RemoveAt(best);
            BuildChunk(corner.x, corner.y);
            return true;
        }

        static float Cover(string region)
        {
            switch (region)
            {
                case "plain": return 1f;
                case "wind": return 1.1f;
                case "lake": case "pen": return 0.75f;
                case "earth": case "swamp": return 0.5f;
                case "coral": case "mount": return 0.35f;
                default: return 0.04f;
            }
        }

        static Color Tint(string region)
        {
            switch (region)
            {
                case "wind": return Palette.Wind;
                case "lake": case "coral": return Color.Lerp(Palette.Wind, Palette.Grass, 0.5f);
                case "earth": return Palette.Earth;
                case "swamp": case "pen": return Palette.GrassDark;
                case "mount": return Palette.Magic;
                case "fire": return Palette.Fire;
                default: return Palette.Grass;
            }
        }

        void BuildChunk(float x0, float z0)
        {
            vertices.Clear(); normals.Clear(); colors.Clear(); heights.Clear(); triangles.Clear();
            int count = (int)(ChunkSize * ChunkSize * density);
            for (int i = 0; i < count; i++)
            {
                var p = new Vector2(x0 + Next(0f, ChunkSize), z0 + Next(0f, ChunkSize));
                if (WorldLayout.SurfaceAt(p.x, p.y) != Surface.Ground || !WorldLayout.CanStand(p.x, p.y)) continue;
                float height = WorldLayout.Height(p.x, p.y);
                if (height < WorldLayout.WaterLevel + 0.45f) continue;
                float patch = Mathf.PerlinNoise(p.x * 0.09f + 40f, p.y * 0.09f + 40f);
                string region = WorldLayout.RegionAt(p.x, p.y).key;
                if (Next(0f, 1f) > patch * 1.7f * Cover(region)) continue;

                Color root = Palette.GrassDark, tip = SoftTip;
                if (region != "plain")
                {
                    root = Color.Lerp(Tint(region), Palette.Ink, 0.35f);
                    tip = Color.Lerp(Tint(region), Palette.Cream, 0.2f);
                }
                float size = Next(0.35f, 0.75f) * (0.6f + patch * 0.7f);
                var origin = new Vector3(p.x, height, p.y);
                ground = height;
                AddTuft(origin, size, root, tip);
                if (Next(0f, 1f) < 0.035f) AddFlower(origin, size + 0.15f, Flowers[random.Next(Flowers.Length)]);
            }
            Commit(new Vector2(x0, z0) + Vector2.one * ChunkSize * 0.5f);
        }

        void Commit(Vector2 center)
        {
            if (vertices.Count == 0) return;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "Grass" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(4, heights);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("GrassChunk", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            planted.Add((center, go));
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
            for (int k = 0; k < 3; k++) normals.Add(Vector3.up);
            colors.Add(root); colors.Add(root); colors.Add(tipColor);
            heights.Add(new Vector2(a.y - ground, 1f)); heights.Add(new Vector2(b.y - ground, 1f)); heights.Add(new Vector2(tip.y - ground, 1f));
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }
    }
}
