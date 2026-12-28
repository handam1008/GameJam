using System.Collections.Generic;
using UnityEngine;

namespace TinyPalworld
{
    /// <summary>지형, 환경물, 야생 생물, 바닥 재료를 생성하고 관리합니다.</summary>
    public class World : MonoBehaviour
    {
        public const float Radius = 92f;
        public const float WaterY = -0.5f;
        public const float BaseRadius = 14f; // 시작 지점 주변 안전 지대

        static readonly (Vector2 c, float r)[] Ponds = { (new Vector2(50, -10), 23f), (new Vector2(20, -66), 15f) };

        public readonly List<Creature> wild = new List<Creature>();
        readonly List<(Transform t, Mat mat)> pickups = new List<(Transform, Mat)>();
        public class Nature { public PropDef def; public Transform t; }
        public readonly List<Nature> nature = new List<Nature>();
        readonly List<(float time, System.Action act)> respawns = new List<(float, System.Action)>();
        readonly Dictionary<Material, List<CombineInstance>> batches = new Dictionary<Material, List<CombineInstance>>();

        // ---------- 지형 ----------
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        static float PondDepth(float x, float z)
        {
            float d = 0;
            foreach (var (c, r) in Ponds) d = Mathf.Max(d, 1 - S(r * 0.5f, r, Vector2.Distance(c, new Vector2(x, z))));
            return d;
        }

        public static float Height(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = (Mathf.PerlinNoise(x * 0.03f + 50, z * 0.03f + 50) - 0.45f) * 6f + (Mathf.PerlinNoise(x * 0.12f + 9, z * 0.12f + 9) - 0.5f) * 0.9f;
            h *= S(15, 32, r);
            foreach (var (c, pr) in Ponds) h *= S(pr, pr + 10, Vector2.Distance(c, new Vector2(x, z)));
            return h - PondDepth(x, z) * 3.4f + S(88, 108, r) * 16f;
        }

        public static float Height(Vector3 p) => Height(p.x, p.z);
        public static bool InWater(Vector3 p) => PondDepth(p.x, p.z) > 0.05f && Height(p) < WaterY;

        public static Biome BiomeAt(Vector3 p)
        {
            foreach (var (c, r) in Ponds) if (Vector2.Distance(c, new Vector2(p.x, p.z)) < r + 3) return Biome.Pond;
            if (new Vector2(p.x, p.z).magnitude < 30) return Biome.Meadow;
            if (p.z > Mathf.Abs(p.x) * 0.45f) return Biome.Forest;
            return p.x < 0 ? Biome.Rocky : Biome.Meadow;
        }

        public static Vector3 Ground(Vector3 p) { p.y = Height(p); return p; }

        Vector3 RandomSpot(Biome b, float minFromCenter = 18, bool deep = false)
        {
            for (int i = 0; i < 400; i++)
            {
                var c = Random.insideUnitCircle * (Radius - 6);
                var p = Ground(new Vector3(c.x, 0, c.y));
                if (c.magnitude < minFromCenter || BiomeAt(p) != b) continue;
                if (deep ? p.y > -2.2f : InWater(p)) continue;
                return p;
            }
            return Ground(new Vector3(0, 0, -25));
        }

        public void Build()
        {
            var old = Random.state;
            Random.InitState(20260);
            BuildGround();
            BuildProps();
            foreach (var s in Db.AllSpecies) for (int i = 0; i < s.population; i++) SpawnWild(s);
            for (int i = 0; i < 70; i++) SpawnPickup();
            foreach (var d in Db.Props) for (int i = 0; i < d.population; i++) SpawnNature(d);
            Random.state = old;
        }

        void BuildGround()
        {
            const int n = 121; const float step = 2f;
            var v = new Vector3[n * n]; var uv = new Vector2[n * n]; var tri = new List<int>();
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float wx = (x - n / 2) * step, wz = (z - n / 2) * step;
                    v[z * n + x] = new Vector3(wx, Height(wx, wz), wz);
                    uv[z * n + x] = new Vector2(x / (n - 1f), z / (n - 1f));
                    if (x == n - 1 || z == n - 1) continue;
                    int i = z * n + x;
                    tri.AddRange(new[] { i, i + n, i + 1, i + 1, i + n, i + n + 1 });
                }
            var mesh = new Mesh { name = "Ground" };
            mesh.vertices = v; mesh.uv = uv; mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();

            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            Color meadow = Shapes.Hex("#86BF58"), forest = Shapes.Hex("#4F8F4A"), rocky = Shapes.Hex("#C9A877"), sand = Shapes.Hex("#E6D3A1"), path = Shapes.Hex("#B9CF7E");
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector3((x / (size - 1f) - 0.5f) * (n - 1) * step, 0, (y / (size - 1f) - 0.5f) * (n - 1) * step);
                    // 경계를 노이즈로 흔들어 자연스럽게
                    var q = p + new Vector3(Mathf.PerlinNoise(p.x * .15f + 7, p.z * .15f) - .5f, 0, Mathf.PerlinNoise(p.x * .15f, p.z * .15f + 7) - .5f) * 14;
                    var b = BiomeAt(q);
                    var c = b == Biome.Forest ? forest : b == Biome.Rocky ? rocky : meadow;
                    if (BiomeAt(p) == Biome.Pond) c = sand;
                    if (new Vector2(q.x, q.z).magnitude < 12) c = path;
                    px[y * size + x] = c * (0.92f + 0.16f * Mathf.PerlinNoise(p.x * 0.5f, p.z * 0.5f));
                    px[y * size + x].a = 1;
                }
            tex.SetPixels(px); tex.Apply();

            var go = new GameObject("Ground");
            go.transform.SetParent(transform);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Shapes.Lit("#FFFFFF"));
            mat.SetTexture("_BaseMap", tex);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            foreach (var (c, r) in Ponds)
                Shapes.Part(transform, Shape.Cylinder, Shapes.Glass("#1E9BEA", 0.55f), new Vector3(c.x, WaterY, c.y), new Vector3(r * 2, 0.01f, r * 2), default, "Water");
        }

        // 움직이지 않는 물체는 색깔별 한 메시로 합쳐 드로우콜을 줄임
        void Static(Shape s, string hex, Vector3 pos, Vector3 scale, Quaternion rot, bool glow = false)
        {
            var mat = glow ? Shapes.Glow(hex) : Shapes.Lit(hex);
            if (!batches.TryGetValue(mat, out var list)) batches[mat] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = Shapes.MeshOf(s), transform = Matrix4x4.TRS(pos, rot, scale) });
        }

        void Collide(Vector3 pos, float radius, float height)
        {
            var go = new GameObject("PropCollider");
            go.transform.SetParent(transform);
            go.transform.position = pos + Vector3.up * height * 0.5f;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius; c.height = Mathf.Max(height, radius * 2);
        }

        void BuildProps()
        {
            string[] greens = { "#6FBF4A", "#5AA83F", "#93D45F" };
            for (int i = 0; i < 900; i++)
            {
                var b = i < 380 ? Biome.Meadow : Biome.Forest;
                var p = RandomSpot(b, 15);
                float big = b == Biome.Forest ? Random.Range(1.6f, 4.2f) : Random.Range(0.6f, 1.7f);
                for (int k = 0; k < 4; k++)
                {
                    var o = Random.insideUnitCircle * 0.5f;
                    Static(Shape.Cone, greens[Random.Range(0, 3)], p + new Vector3(o.x, big * 0.42f, o.y), new Vector3(0.22f, big * Random.Range(0.7f, 1.1f), 0.12f),
                        Quaternion.Euler(Random.Range(-16f, 16f), Random.Range(0, 360), Random.Range(-16f, 16f)));
                }
            }
            string[] petals = { "#FF8FA8", "#FFFFFF", "#B79CF2", "#FFC15C" };
            for (int i = 0; i < 80; i++)
            {
                var p = RandomSpot(Biome.Meadow, 16);
                float h = Random.Range(1.4f, 3.6f); var hex = petals[i % 4];
                Static(Shape.Cylinder, "#5E9E45", p + Vector3.up * h * 0.5f, new Vector3(0.1f, h * 0.5f, 0.1f), Quaternion.identity);
                Static(Shape.Sphere, "#FFD84D", p + Vector3.up * (h + 0.05f), new Vector3(0.42f, 0.25f, 0.42f), Quaternion.identity);
                for (int k = 0; k < 6; k++)
                {
                    var q = Quaternion.Euler(0, k * 60, 0);
                    Static(Shape.Sphere, hex, p + Vector3.up * h + q * Vector3.forward * 0.42f, new Vector3(0.36f, 0.1f, 0.6f), q);
                }
            }
            string[] caps = { "#E8604C", "#F2A65A", "#B97FD6" };
            for (int i = 0; i < 34; i++)
            {
                var p = RandomSpot(Biome.Forest, 30);
                float h = Random.Range(2.2f, 7f); var hex = caps[i % 3];
                Static(Shape.Cylinder, "#F5E6CC", p + Vector3.up * h * 0.45f, new Vector3(h * 0.17f, h * 0.5f, h * 0.17f), Quaternion.identity);
                Static(Shape.Sphere, hex, p + Vector3.up * h, new Vector3(h * 0.8f, h * 0.42f, h * 0.8f), Quaternion.identity);
                for (int k = 0; k < 5; k++)
                {
                    var q = Quaternion.Euler(0, k * 72, 0);
                    Static(Shape.Sphere, "#FFF6E5", p + Vector3.up * h * 1.14f + q * Vector3.forward * h * 0.24f, new Vector3(h * 0.13f, h * 0.06f, h * 0.13f), q * Quaternion.Euler(28, 0, 0));
                }
                Collide(p, h * 0.1f, h);
            }
            string[] rocks = { "#A39887", "#8C8578", "#BDAE95" };
            for (int i = 0; i < 60; i++)
            {
                var p = RandomSpot(i < 44 ? Biome.Rocky : Biome.Meadow, 20);
                float s = i < 44 ? Random.Range(1f, 5.5f) : Random.Range(0.5f, 1.6f);
                Static(Shape.Sphere, rocks[i % 3], p + Vector3.up * s * 0.22f, new Vector3(s, s * 0.85f, s * 0.9f), Quaternion.Euler(Random.Range(-15, 15), Random.Range(0, 360), Random.Range(-15, 15)));
                var c = new GameObject("RockCollider");
                c.transform.SetParent(transform);
                c.transform.position = p + Vector3.up * s * 0.2f;
                c.AddComponent<SphereCollider>().radius = s * 0.43f;
            }
            for (int i = 0; i < 26; i++) // 바위 지대의 선인장
            {
                var p = RandomSpot(Biome.Rocky, 30); float h = Random.Range(1.2f, 3f);
                Static(Shape.Capsule, "#5E9E6B", p + Vector3.up * h * 0.45f, new Vector3(h * 0.34f, h * 0.5f, h * 0.34f), Quaternion.identity);
                Static(Shape.Sphere, "#FF8FA8", p + Vector3.up * h * 0.97f, Vector3.one * h * 0.18f, Quaternion.identity);
                Collide(p, h * 0.17f, h);
            }
            foreach (var (c, r) in Ponds) // 연잎과 갈대
                for (int i = 0; i < 26; i++)
                {
                    var a = Random.value * Mathf.PI * 2;
                    if (i < 9)
                    {
                        float d = Random.Range(0.2f, 0.75f) * r, w = Random.Range(1.6f, 3.4f);
                        Static(Shape.Cylinder, "#4FA35B", new Vector3(c.x + Mathf.Cos(a) * d, WaterY + 0.04f, c.y + Mathf.Sin(a) * d), new Vector3(w, 0.03f, w), Quaternion.identity);
                    }
                    else
                    {
                        var p = Ground(new Vector3(c.x + Mathf.Cos(a) * r * 0.97f, 0, c.y + Mathf.Sin(a) * r * 0.97f));
                        float h = Random.Range(2f, 4.5f);
                        Static(Shape.Cylinder, "#7DAA4F", p + Vector3.up * h * 0.5f, new Vector3(0.1f, h * 0.5f, 0.1f), Quaternion.identity);
                        Static(Shape.Capsule, "#8A5A3B", p + Vector3.up * h, new Vector3(0.24f, 0.4f, 0.24f), Quaternion.identity);
                    }
                }
            foreach (var kv in batches)
            {
                var m = new Mesh { name = "Props", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject("Props_" + kv.Key.name);
                go.transform.SetParent(transform);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            batches.Clear();
        }

        // ---------- 생물 ----------
        void SpawnWild(Species s)
        {
            Vector3 p = Vector3.zero;
            for (int i = 0; i < 12; i++)
            {
                p = RandomSpot(s.biome, s.boss ? 62 : s.aggressive ? 34 : 18, s.swims);
                if (!Game.I.player || Vector3.Distance(p, Game.I.player.transform.position) > 28) break;
            }
            float dist = new Vector2(p.x, p.z).magnitude;
            int level = s.boss ? 8 : 1 + Mathf.FloorToInt(dist / 32f) + Random.Range(0, 2);
            wild.Add(Creature.Spawn(new Pal(s, level), p, false));
        }

        public void RemoveWild(Creature c)
        {
            if (!wild.Remove(c)) return;
            var s = c.pal.species;
            respawns.Add((Time.time + (s.boss ? 90 : 20), () => SpawnWild(s)));
            Destroy(c.gameObject);
        }

        public Creature Nearest(Vector3 p, float range, System.Func<Creature, bool> ok = null)
        {
            Creature best = null;
            foreach (var c in wild)
            {
                if (!c || c.caught || (ok != null && !ok(c))) continue;
                float d = Vector3.Distance(p, c.Center);
                if (d < range) { range = d; best = c; }
            }
            return best;
        }

        // ---------- 채집 ----------
        void SpawnNature(PropDef d)
        {
            var p = RandomSpot(d.biome, 13, d.underwater);
            if (d.id == "lily") p.y = WaterY + 0.03f;
            var t = Shapes.Prop(d.id, transform);
            t.position = p;
            t.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            t.localScale = Vector3.one * (d.tree ? Random.Range(1.5f, 2.1f) : Random.Range(1.1f, 1.5f));
            nature.Add(new Nature { def = d, t = t });
        }

        public Nature NearestNature(Vector3 p, Vector3 forward)
        {
            Nature best = null; float bd = 3.4f;
            foreach (var n in nature)
            {
                var to = n.t.position - p;
                if (Mathf.Abs(to.y) > 4) continue;
                to.y = 0;
                float d = to.magnitude + (Vector3.Dot(to.normalized, forward) < 0 ? 1.2f : 0);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        public void Harvest(Nature n)
        {
            nature.Remove(n);
            Burst.Spawn(n.t.position + Vector3.up * 0.6f, "#A9D98C", 14, 4);
            Destroy(n.t.gameObject);
            respawns.Add((Time.time + 60, () => SpawnNature(n.def)));
        }

        /// <summary>발밑에서 퍼 담을 수 있는 재료.</summary>
        public static (Mat mat, int n) GroundMaterial(Vector3 p)
        {
            if (InWater(p)) return (Mat.Water, 5);
            var b = BiomeAt(p);
            return b == Biome.Rocky || b == Biome.Pond ? (Mat.Sand, 3) : (Mat.Soil, 3);
        }

        // ---------- 바닥 재료 ----------
        void SpawnPickup()
        {
            var b = (Biome)Random.Range(0, 3);
            var mat = b == Biome.Meadow ? Mat.Fiber : b == Biome.Forest ? Mat.Wood : Mat.Stone;
            if (b == Biome.Meadow && Random.value < 0.35f) mat = Random.value < 0.5f ? Mat.Wood : Mat.Stone;
            Drop(mat, RandomSpot(b, 13));
        }

        public void Drop(Mat mat, Vector3 p)
        {
            var root = new GameObject("Pickup_" + mat).transform;
            root.SetParent(transform);
            root.position = Ground(p) + Vector3.up * 0.55f;
            var m = Shapes.Glow(Db.MatHex[(int)mat]);
            Shapes.Part(root, mat == Mat.Wood ? Shape.Cylinder : mat == Mat.Fiber ? Shape.Cone : mat == Mat.Soil || mat == Mat.Stone ? Shape.Cube : Shape.Sphere, m, Vector3.zero,
                mat == Mat.Wood ? new Vector3(0.18f, 0.28f, 0.18f) : Vector3.one * 0.42f, new Vector3(20, 0, 20));
            pickups.Add((root, mat));
        }

        void Update()
        {
            var pp = Game.I.player.transform.position;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var (t, mat) = pickups[i];
                t.Rotate(0, 90 * Time.deltaTime, 0, UnityEngine.Space.World);
                var d = pp + Vector3.up * 0.6f - t.position;
                if (d.sqrMagnitude > 9f) continue;
                t.position += d.normalized * 9f * Time.deltaTime;
                if (d.sqrMagnitude > 0.7f) continue;
                Game.I.AddMat(mat, 1, t.position);
                Sfx.Play("pick");
                Destroy(t.gameObject);
                pickups.RemoveAt(i);
                if (pickups.Count < 70) respawns.Add((Time.time + 25, SpawnPickup));
            }
            for (int i = respawns.Count - 1; i >= 0; i--)
                if (Time.time > respawns[i].time) { var a = respawns[i].act; respawns.RemoveAt(i); a(); }
        }
    }
}
