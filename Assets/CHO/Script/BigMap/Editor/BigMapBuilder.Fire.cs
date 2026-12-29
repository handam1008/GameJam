using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 화산의 용암 물길과 못, 늪 웅덩이의 물, 화산 둘레의 볼거리
    static partial class BigMapBuilder
    {
        [Serializable] class LavaList { public Stream[] rivers; public Pond[] pools; public Bowl crater; public Marsh[] marsh; }
        [Serializable] class Stream { public string name; public float[] x, y, z, w; }
        [Serializable] class Pond { public string name; public float x, y, z; public float[] ox, oz; }
        [Serializable] class Bowl { public float x, y, z, inner, outer; }
        [Serializable] class Marsh { public float y; public int[] i, j; }

        static LavaList lavaList;
        static LavaList LavaPlan => lavaList = JsonUtility.FromJson<LavaList>(AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigLava.json").text);

        static Material LavaSkin => Big.Material("BigLava", "BigLava", m =>
        {
            m.SetTexture("_LavaMap", Big.Tile("BigLava"));
            m.SetTexture("_LavaNormal", Big.Tile("BigLavaNormal"));
        });

        // 용암 면을 모으는 틀. uv는 m, more는 (가장자리까지 m, 가파름, 뜨거움, 강이면 1)
        sealed class LavaSheet
        {
            readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<Vector4> more = new List<Vector4>();
            readonly List<int> faces = new List<int>();

            void Grid(int start, int across, int along, bool loop = false)
            {
                int w = loop ? across : across + 1;
                for (int j = 0; j < along; j++)
                    for (int i = 0; i < across; i++)
                    {
                        int a = start + j * w + i, b = start + j * w + (i + 1) % w, c = a + w, d = b + w;
                        faces.AddRange(new[] { a, c, b, b, c, d });
                    }
            }

            // 흐르는 띠. half: 자리마다 반너비, spill: 둑 속으로 파고드는 여유
            public void Ribbon(IList<Vector3> path, Func<int, float> half, float hot0, float hot1, float spill, int across = 8, float length = 0f)
            {
                int n = path.Count, start = points.Count;
                float run = 0f, total = 0f;
                for (int i = 1; i < n; i++) total += (path[i] - path[i - 1]).magnitude;
                // 가파른 곳은 무늬를 길게 늘인다. 갑자기 바뀌지 않게 앞뒤로 고른다
                float[] raw = Enumerable.Range(0, n).Select(i => Mathf.Clamp01((-(path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized.y - 0.12f) / 0.6f)).ToArray();
                float[] slope = Enumerable.Range(0, n).Select(i => { float sum = 0f; int c = 0; for (int k = Mathf.Max(0, i - 5); k <= Mathf.Min(n - 1, i + 5); k++) { sum += raw[k]; c++; } return sum / c; }).ToArray();
                float stretch = length > 0f ? length / total : 1f;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) run += (path[i] - path[i - 1]).magnitude * (length > 0f ? 1f : Mathf.Lerp(1f, 0.42f, slope[i]));
                    Vector3 way = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, flat = Flat(way);
                    if (flat.sqrMagnitude < 0.01f) flat = Flat(path[n - 1] - path[0]);
                    var side = Vector3.Cross(Vector3.up, flat.normalized);
                    var normal = Vector3.Cross(way, side).normalized;
                    float w = half(i) + spill, steep = slope[i];
                    for (int k = 0; k <= across; k++)
                    {
                        float u = (float)k / across * 2f - 1f;
                        points.Add(path[i] + side * u * w);
                        normals.Add(normal);
                        uvs.Add(new Vector2(u * w, run * stretch));
                        more.Add(new Vector4(half(i) - Mathf.Abs(u) * w, steep, Mathf.Lerp(hot0, hot1, i / (n - 1f)), 1f));
                    }
                }
                Grid(start, across, n - 1);
            }

            // 고인 못. rim: 둘레 점, inner가 있으면 가운데가 빈 고리
            public void Pool(Vector3 middle, Vector2[] rim, float inner, float edgeIn, float edgeOut, float hot, int rings)
            {
                int start = points.Count, n = rim.Length;
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float reach = rim[i].magnitude, r = Mathf.Lerp(inner, reach, (float)j / rings);
                        var p = middle + V(rim[i].x, 0f, rim[i].y) / reach * r;
                        points.Add(p);
                        normals.Add(Vector3.up);
                        uvs.Add(new Vector2(p.x, p.z));
                        more.Add(new Vector4(Mathf.Min(reach - edgeOut - r, inner > 0f ? r - inner - edgeIn : 99f), 0f, hot, 0f));
                    }
                Grid(start, n, rings, true);
            }

            public Mesh Bake()
            {
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    if (Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), normals[a]) < 0f) (faces[i + 1], faces[i + 2]) = (c, b);
                }
                var mesh = new Mesh { indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetUVs(1, more);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            public Transform Put(string name, Transform parent)
            {
                var t = Part(Big.Mesh(name, Bake), parent, Vector3.zero, Vector3.one, LavaSkin);
                t.name = name;
                t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                return t;
            }
        }

        static List<Vector3> Course(Stream s) => Enumerable.Range(0, s.x.Length).Select(i => V(s.x[i], s.y[i], s.z[i])).ToList();

        static void Lava()
        {
            var plan = LavaPlan;
            foreach (var river in plan.rivers)
            {
                var sheet = new LavaSheet();
                var path = Course(river);
                int last = path.Count - 1;
                bool sea = path[last].y < 0f; // 바다에 닿은 끝은 둥글게 식어 간다
                sheet.Ribbon(path, i => !sea || last - i >= 9 ? river.w[i] : river.w[i] * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - (last - i) / 9f, 2f))) - (1.7f * Mathf.Pow(1f - (last - i) / 9f, 3f)), 1f, river.name == "north" ? 0.62f : 0.4f, 1.7f, 10);
                sheet.Put("Lava " + river.name, places);
            }
            var still = new LavaSheet();
            foreach (var pool in plan.pools)
                still.Pool(V(pool.x, pool.y - 0.02f, pool.z), Enumerable.Range(0, pool.ox.Length).Select(i => { var o = new Vector2(pool.ox[i], pool.oz[i]); return o + o.normalized * 1.8f; }).ToArray(), 0f, 0f, 1.8f, pool.name.StartsWith("기생") ? 0.95f : 0.66f, 8);
            still.Put("Lava Pools", places);
            var bowl = plan.crater;
            var lake = new LavaSheet();
            lake.Pool(V(bowl.x, bowl.y, bowl.z), Enumerable.Range(0, 80).Select(i => new Vector2(Mathf.Cos(i * Mathf.PI / 40f), Mathf.Sin(i * Mathf.PI / 40f)) * bowl.outer).ToArray(), bowl.inner, 3.2f, 3.2f, 1f, 12);
            lake.Put("Lava Crater", places);

            // 용암 빛: 물길을 따라 드문드문 놓는다
            foreach (var river in plan.rivers)
                for (int i = 14; i < river.x.Length - 6; i += 46) Lamp(places, V(river.x[i], river.y[i] + 2.6f, river.z[i]), Big.Hex("FF6A20"), 24f, 13f);
            foreach (var pool in plan.pools) Lamp(places, V(pool.x, pool.y + 3f, pool.z), Big.Hex("FF6A20"), 26f, 13f);
            // 불티와 김
            foreach (var pool in plan.pools)
            {
                Sparks(places, V(pool.x, pool.y + 0.6f, pool.z), V(18f, 1f, 18f), Palette.Fire, 5f, 0.2f, 1.7f, 5f);
                Smoke(places, V(pool.x, pool.y + 2f, pool.z), 6f, Kit.Hex("6E6070").Alpha(0.24f), 1.1f, 1.7f, V(12f, 1f, 12f), 9f);
            }
            foreach (var river in plan.rivers)
            {
                int end = river.x.Length - 1;
                if (river.y[end] < 0f) Smoke(places, V(river.x[end - 5], 0.6f, river.z[end - 5]), 9f, Color.white.Alpha(0.42f), 5f, 2.4f, V(13f, 0.6f, 13f), 8f);
            }
        }

        static void SwampWater()
        {
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            var origin = WorldLayout.Origin;
            foreach (var pool in LavaPlan.marsh)
            {
                var index = new Dictionary<(int, int), int>();
                for (int k = 0; k < pool.i.Length; k++) { index[(pool.i[k], pool.j[k])] = vertices.Count; vertices.Add(V(origin.x + pool.i[k] * WorldLayout.Cell, pool.y, origin.y + pool.j[k] * WorldLayout.Cell)); }
                foreach (var pair in index)
                {
                    var (i, j) = pair.Key;
                    if (index.TryGetValue((i + 1, j), out int b) && index.TryGetValue((i, j + 1), out int c) && index.TryGetValue((i + 1, j + 1), out int d)) faces.AddRange(new[] { pair.Value, c, b, b, c, d });
                }
                float x = pool.i.Average(v => (float)v), z = pool.j.Average(v => (float)v);
                Smoke(places, V(origin.x + x * WorldLayout.Cell, pool.y + 0.7f, origin.y + z * WorldLayout.Cell), 7f, Kit.Hex("B9C489").Alpha(0.12f), 1.4f, 0.12f, V(18f, 0.3f, 18f), 9f);
            }
            var water = Part(Big.Mesh("BigSwampWater", () =>
            {
                var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }), places, Vector3.zero, Vector3.one, Big.Material("BigSwamp", "BigSwamp", m => m.SetTexture("_WaveMap", Big.Picture("SeaWaves"))));
            water.name = "Swamp Water";
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // 용암이 솟는 굴 입구: 검은 바위가 둥글게 물길을 감싼다
        static void LavaMouth(string name, Stream river, int seed)
        {
            Vector3 at = V(river.x[0], river.y[0], river.z[0]), way = Flat(V(river.x[6], 0f, river.z[6]) - V(river.x[0], 0f, river.z[0])).normalized;
            var t = Group(name, places, at, V(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f));
            var kit = new Kit();
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float w = river.w[0] + 1.4f;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i <= 10; i++)
                {
                    float a = Mathf.PI * i / 10f, reach = 1f + row * 0.05f;
                    var p = V(Mathf.Cos(a) * w * reach, Mathf.Sin(a) * (w + 0.6f) * reach - 0.8f, 1.2f - row * 2.6f);
                    kit.Use("rock").Tint(row == 0 && i % 3 == 1 ? "4A3A42" : i % 2 == 0 ? "2E262F" : "3A3039").Box(p, V(R(2.4f, 3.3f), R(2f, 2.8f), R(2.8f, 3.6f)), V(R(-14f, 14f), R(-14f, 14f), a * Mathf.Rad2Deg - 90f + R(-10f, 10f)), 0.3f, R(0.7f, 0.92f));
                }
            for (int i = 0; i < 9; i++) kit.Tint(i % 2 == 0 ? "2A222B" : "352B34").Box(V(R(-1.35f, 1.35f) * w, R(-1.6f, 0.4f), R(0.5f, 5f)) + V(Mathf.Sign(i - 4.5f) * w * 0.9f, 0f, 0f), V(R(1.6f, 3f), R(1.6f, 3f), R(1.6f, 3f)), V(R(-30f, 30f), R(0f, 90f), R(-30f, 30f)), 0.25f);
            kit.Use("bright#FF7A2A").Extrude(V(0f, -0.9f, -5.2f), Kit.ArchLine(w * 1.9f, w + 0.9f), 0.3f, default, 0.05f);
            kit.Put(name, t, true);
            Lamp(t, V(0f, 1.6f, 0.5f), Big.Hex("FF7A2A"), 18f, 16f);
            Sparks(t, V(0f, 1f, 3f), V(w * 1.6f, 1.5f, 4f), Palette.Fire, 8f, 0.24f, 2f, 4f);
        }

        static void Volcano()
        {
            var plan = LavaPlan;
            var c = V(plan.crater.x, plan.crater.y, plan.crater.z);
            var pit = Group("잿불 화구", places, c);
            // 멀리서도 보이는 큰 연기 기둥: 아래는 불빛에 붉고 위로 갈수록 잿빛
            Ambient(pit, V(0f, 14f, 0f), V(26f, 6f, 26f), Kit.Hex("B2553A").Alpha(0.34f), 2.4f, 34f, V(0.9f, 6.5f, 0.4f), Big.Glow("Smoke", 4, 1f, Color.white, 0.5f), 9f);
            Ambient(pit, V(6f, 46f, 3f), V(24f, 14f, 24f), Kit.Hex("5B4F5C").Alpha(0.5f), 3.2f, 62f, V(2.4f, 7.5f, 1f), Big.Glow("Smoke", 4, 1f, Color.white, 0.5f), 17f);
            Sparks(pit, V(0f, 4f, 0f), V(66f, 6f, 66f), Palette.Fire, 46f, 0.42f, 4.4f, 8f);
            for (int i = 0; i < 5; i++) { var o = Quaternion.Euler(0f, i * 72f + 54f, 0f) * V(0f, 0f, 29f); Lamp(pit, o + V(0f, 3f, 0f), Big.Hex("FF6A20"), 34f, 20f); }
            BossRing("화산 수호자 섬", 328, 398, 17f, 18f, "2E2430", "7E5A62", "FF6A20", "rock", 10, 1.35f);
            LavaMouth("용암 샘 서쪽", plan.rivers.First(r => r.name == "west"), 5);
            LavaMouth("용암 샘 북동쪽", plan.rivers.First(r => r.name == "north"), 9);

            // 분화구 문: 정상 길 끝의 두 돌기둥
            var gate = P(328f + 47f * Mathf.Cos(-72f * Mathf.Deg2Rad), 398f + 47f * Mathf.Sin(-72f * Mathf.Deg2Rad));
            var posts = Group("분화구 문", places, V(gate.x, WorldLayout.Height(gate.x, gate.y), gate.y), V(0f, 18f, 0f));
            var kit = new Kit();
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 7; i++) kit.Use("stone").Tint(i % 2 == 0 ? "4B3E49" : "5C4C57").Box(V(s * (4.4f - i * 0.12f), 0.3f + i * 1.15f, 0f), V(2.1f - i * 0.12f, 1.2f, 2.1f - i * 0.12f), V(0f, i * 3f * s, 0f), 0.12f);
                kit.Use("rock").Tint("2E262F").Tube(new[] { V(s * 3.7f, 8.2f, 0f), V(s * 4.1f, 10.4f, 0f), V(s * 3f, 12.6f, 0f), V(s * 1.2f, 13.8f, 0f) }, q => Mathf.Lerp(0.85f, 0.06f, q), 9);
                Brazier(kit, V(s * 6.3f, 0f, 2.6f), 1.5f);
            }
            kit.Put("Crater Gate", posts, true);
            foreach (int s in new[] { -1, 1 }) Lamp(posts, V(s * 6.3f, 3.4f, 2.8f), Big.Hex("FF8A2E"), 13f, 9f);
        }
    }
}
