using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 다리, 나무길, 사다리
    static partial class BigMapBuilder
    {
        [Serializable] class WayList { public Way[] ways; public Climb[] ladders; }
        [Serializable] class Way { public bool main; public float length, low; public string region; public int px, py; public float[] pts; }
        [Serializable] class Climb { public string name; public float[] pts; }

        sealed class Timbers
        {
            public string material = "wood", plankA = "B98A5E", plankB = "A87A50", post = "7A5238", rail = "8D6244", rope = "D9C08C", lamp = "FFC03A";
            public bool snow, stone;
        }

        static Timbers TimbersOf(string region)
        {
            switch (region)
            {
                case "swamp": return new Timbers { plankA = "8C7657", plankB = "7A6549", post = "57452F", rail = "66523A", rope = "B9AE7C" };
                case "fire": return new Timbers { plankA = "77697C", plankB = "675A6E", post = "4A3E50", rail = "554759", rope = "8D7F8F", material = "stone", lamp = "FF9A4A" };
                case "mount": return new Timbers { plankA = "A58B74", plankB = "93795F", post = "6D5646", rail = "7F6654", rope = "DCD6E4", snow = true };
                case "pen": return new Timbers { plankA = "A2948C", plankB = "8E8079", post = "675B5B", rail = "786B69", rope = "C3B8A6" };
                case "coral": return new Timbers { plankA = "D6BC95", plankB = "C6A980", post = "98785A", rail = "B08F6B", rope = "F2E3BC" };
                case "desert": return new Timbers { plankA = "C89B66", plankB = "B68852", post = "855E3E", rail = "9C7149", rope = "EBD5A0" };
                default: return new Timbers();
            }
        }

        // 띄엄띄엄 있는 점을 부드럽게 이어 step m마다 다시 뽑는다
        static List<Vector3> Smooth(IList<Vector3> p, float step)
        {
            var fine = new List<Vector3>();
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
                int n = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude / 0.25f));
                for (int k = 0; k < n; k++)
                {
                    float t = (float)k / n;
                    fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }
            fine.Add(p[p.Count - 1]);
            var even = new List<Vector3> { fine[0] };
            float left = step;
            for (int i = 1; i < fine.Count; i++)
            {
                var from = fine[i - 1];
                float length = (fine[i] - from).magnitude, at = left;
                while (at <= length) { even.Add(Vector3.Lerp(from, fine[i], at / Mathf.Max(length, 1e-5f))); at += step; }
                left = at - length;
            }
            if ((even[even.Count - 1] - fine[fine.Count - 1]).magnitude > step * 0.4f) even.Add(fine[fine.Count - 1]);
            return even;
        }

        static float Ground(Vector3 at) => WorldLayout.Height(at.x, at.z);
        static float Floor(Vector3 at) => Mathf.Max(Ground(at), -9f);

        static void Ways()
        {
            var list = JsonUtility.FromJson<WayList>(AssetDatabase.LoadAssetAtPath<TextAsset>(Big.Assets + "/BigMapWays.json").text);
            var root = places;
            int number = 0;
            foreach (var way in list.ways)
            {
                var points = Enumerable.Range(0, way.pts.Length / 3).Select(i => V(way.pts[i * 3], way.pts[i * 3 + 1], way.pts[i * 3 + 2])).ToList();
                string name = $"Way {++number} {way.region} {way.px},{way.py}";
                if (way.region == "earth" && way.main) { LogBridge(name, root, points); continue; }
                bool broken = way.region == "pen" && way.px == 938;
                Walkway(name, root, points, way.main ? 5f : 3.2f, TimbersOf(way.region), broken ? 4.4f : 0f, true, way.region == "swamp" ? 9f : 16f);
            }
            number = 0;
            foreach (var climb in list.ladders) Climbing($"{climb.name} {++number}", root, V(climb.pts[0], climb.pts[1], climb.pts[2]), V(climb.pts[3], climb.pts[4], climb.pts[5]));
        }

        // points: 바닥판 윗면이 지나는 점. gap: 가운데가 끊긴 길이
        static Transform Walkway(string name, Transform parent, List<Vector3> points, float width, Timbers look, float gap = 0f, bool rails = true, float lampEvery = 0f, bool reach = true)
        {
            var origin = points[points.Count / 2];
            var t = Group(name, parent);
            t.SetPositionAndRotation(origin, Quaternion.identity);
            if (reach)
            {
                Vector3 first = Flat(points[1] - points[0]).normalized, last = Flat(points[points.Count - 1] - points[points.Count - 2]).normalized;
                points = points.ToList();
                points.Insert(0, points[0] - first * 1.6f);
                points.Add(points[points.Count - 1] + last * 1.6f);
            }
            var path = Smooth(points, 0.46f);
            int n = path.Count;
            float total = n * 0.46f, arch = total < 34f ? Mathf.Min(total * 0.022f, 0.6f) : 0f;
            float from = path[0].y, to = path[n - 1].y;
            var side = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var along = Flat(path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                side[i] = V(along.z, 0f, -along.x);
                float s = (float)i / (n - 1), y = total < 34f ? Mathf.Lerp(from, to, s) + arch * Mathf.Sin(Mathf.PI * s) : path[i].y;
                y = Mathf.Max(y, Mathf.Max(Ground(path[i]), Mathf.Max(Ground(path[i] + side[i] * width * 0.45f), Ground(path[i] - side[i] * width * 0.45f))) + 0.1f);
                path[i] = V(path[i].x, y, path[i].z);
            }
            for (int pass = 0; pass < 6; pass++)
                for (int i = 1; i < n - 1; i++) path[i] = V(path[i].x, Mathf.Max(path[i].y, (path[i - 1].y + path[i + 1].y) / 2f), path[i].z);
            if (reach) for (int i = 0; i < 4; i++) { path[i] += Vector3.down * (0.16f * (4 - i) / 4f); path[n - 1 - i] += Vector3.down * (0.16f * (4 - i) / 4f); }

            bool Lost(int i) => gap > 0f && Mathf.Abs(i - (n - 1) / 2f) * 0.46f < gap / 2f;
            var kit = new Kit();
            var random = new System.Random(Seed(name));
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Vector3 L(Vector3 world) => world - origin;
            for (int i = 0; i < n; i++)
            {
                if (Lost(i)) continue;
                var along = V(-side[i].z, 0f, side[i].x);
                float rise = (path[Mathf.Min(i + 1, n - 1)].y - path[Mathf.Max(i - 1, 0)].y) / (0.46f * (Mathf.Min(i + 1, n - 1) - Mathf.Max(i - 1, 0)));
                float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, tilt = -Mathf.Atan(rise) * Mathf.Rad2Deg;
                float droop = gap > 0f ? Mathf.Clamp01(1f - (Mathf.Abs(i - (n - 1) / 2f) * 0.46f - gap / 2f) / 1.8f) : 0f;
                kit.Use(look.material).Tint(random.NextDouble() < 0.5 ? look.plankA : look.plankB, R(0.92f, 1.06f));
                kit.Box(L(path[i]) + V(0f, -0.075f + R(-0.012f, 0.012f) - droop * droop * 0.7f, 0f), V(width + R(-0.16f, 0.16f), 0.15f, 0.42f), V(tilt + droop * R(6f, 26f), yaw + R(-1.6f, 1.6f), droop * R(-9f, 9f)), 0.03f);
                if (look.snow && random.NextDouble() < 0.4) kit.Use("paint").Tint("EEF4FC").Box(L(path[i]) + side[i] * R(-width * 0.34f, width * 0.34f) + V(0f, 0.02f, 0f), V(R(0.5f, 1.2f), 0.06f, 0.44f), V(tilt, yaw, 0f), 0.03f);
            }
            // 받침 보와 기둥, 난간
            int every = Mathf.Max(3, Mathf.RoundToInt(2.3f / 0.46f));
            var stands = Enumerable.Range(0, n).Where(i => i % every == 2 && !Lost(i)).ToList();
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use(look.material).Tint(look.rail);
                for (int i = 0; i + 3 < n; i += 3)
                {
                    if (Lost(i) || Lost(i + 3)) continue;
                    kit.Beam(L(path[i] + side[i] * (width * 0.36f * s)) + V(0, -0.26f, 0), L(path[i + 3] + side[i + 3] * (width * 0.36f * s)) + V(0, -0.26f, 0), 0.24f, 0.24f, 0.03f);
                }
                Vector3? before = null;
                float lit = lampEvery * (s > 0 ? 0.5f : 0f);
                foreach (int i in stands)
                {
                    var foot = path[i] + side[i] * ((width / 2f - 0.08f) * s);
                    float ground = Floor(foot), top = rails ? 1.02f : 0.12f;
                    kit.Use(look.material).Tint(look.post, R(0.9f, 1.08f));
                    if (look.material == "stone")
                    {
                        float turn = Mathf.Atan2(side[i].x, side[i].z) * Mathf.Rad2Deg;
                        kit.Box(L(foot + V(0f, top / 2f - 0.35f, 0f)), V(0.42f, top + 0.7f, 0.42f), V(0, turn, 0), 0.05f);
                        // 네 칸마다 바닥까지 내려가는 돌기둥
                        if (s > 0 && stands.IndexOf(i) % 4 == 1)
                        {
                            var under = path[i];
                            float low = Mathf.Min(Floor(under), Mathf.Min(Floor(under + side[i] * width * 0.4f), Floor(under - side[i] * width * 0.4f))) - 1f, tall = under.y - 0.35f - low;
                            kit.Box(L(V(under.x, low + tall / 2f, under.z)), V(1.5f, tall, width * 1.05f), V(0, turn, 0), 0.12f, 0.72f, 0.86f);
                            kit.Tint(look.rail).Box(L(under + V(0f, -0.5f, 0f)), V(1.5f, 0.5f, width * 1.02f), V(0, turn, 0), 0.08f);
                        }
                    }
                    else
                    {
                        float tall = foot.y - ground;
                        int turn_ = stands.IndexOf(i);
                        var seaMouth = P(1115f, 713f); // 바닷가 굴 앞은 기둥을 비운다
                        bool down = tall < 5f || turn_ % 3 == 1 && (new Vector2(foot.x, foot.z) - seaMouth).magnitude > 8.5f;
                        kit.Rod(L(down ? V(foot.x, ground - 0.7f, foot.z) : foot - V(0f, 0.55f, 0f)), L(foot + V(R(-0.03f, 0.03f), top, R(-0.03f, 0.03f))), down && tall >= 5f ? 0.21f : 0.15f, 0.12f, 8);
                        if (down && tall >= 5f)
                        {
                            var other = path[i] - side[i] * ((width / 2f - 0.08f) * s);
                            for (float y = 1.1f; y < tall - 3f; y += 4.4f) if (s > 0 || y > 2f) kit.Beam(L(foot - V(0f, y, 0f)), L(other - V(0f, y + 3.4f, 0f)), 0.13f, 0.16f);
                            foreach (int next in new[] { i - every, i + every }) if (next >= 0 && next < n) kit.Beam(L(foot - V(0f, 2.6f, 0f)), L(path[next] + side[next] * ((width / 2f - 0.08f) * s) - V(0f, 0.4f, 0f)), 0.13f, 0.16f);
                        }
                    }
                    if (look.snow) kit.Use("paint").Tint("EEF4FC").Ball(L(foot + V(0f, top + 0.02f, 0f)), V(0.17f, 0.09f, 0.17f), default, 8, 5);
                    var tip = foot + V(0f, top - 0.14f, 0f);
                    bool cut = before != null && gap > 0f && (before.Value - tip).magnitude > 2.3f * 1.5f;
                    if (rails && before != null && !cut)
                    {
                        kit.Use("paint").Tint(look.rope);
                        kit.Rope(L(before.Value), L(tip), 0.13f, 0.045f, 5);
                        kit.Rope(L(before.Value + V(0f, -0.42f, 0f)), L(tip + V(0f, -0.42f, 0f)), 0.1f, 0.038f, 4);
                    }
                    if (rails && cut) { kit.Use("paint").Tint(look.rope); kit.Rope(L(before.Value), L(before.Value + (tip - before.Value).normalized * 0.8f + V(0f, -1.7f, 0f)), 0f, 0.045f, 3); kit.Rope(L(tip), L(tip + (before.Value - tip).normalized * 0.7f + V(0f, -1.5f, 0f)), 0f, 0.045f, 3); }
                    before = tip;
                    lit += 2.3f;
                    if (lampEvery <= 0f || lit < lampEvery || !rails) continue;
                    lit = 0f;
                    HangLamp(kit, L(foot + V(0f, top, 0f)), look, -side[i] * s);
                    if (random.NextDouble() < 0.6) Lamp(t, L(foot + V(0f, top + 1.1f, 0f)), Big.Hex(look.lamp), 9f, 4.5f);
                }
            }
            kit.Put(name.Replace(",", "_"), t);

            // 걷는 면: 판자마다가 아니라 매끈한 띠 하나로 부딪힌다
            for (int part = 0; part < (gap > 0f ? 2 : 1); part++)
            {
                var strip = Enumerable.Range(0, n).Where(i => !Lost(i) && (gap <= 0f || (part == 0 ? i < n / 2 : i > n / 2))).ToArray();
                var mesh = Big.Mesh(name.Replace(",", "_") + "_Deck" + (part == 0 ? "" : "2"), () => DeckMesh(strip.Select(i => (path[i] - side[i] * (width / 2f), path[i] + side[i] * (width / 2f))).ToArray(), origin));
                Group("Deck", t).gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            return t;
        }

        // 이보다 낮은 다리 밑으로는 지나갈 수 없다. 머리가 판자를 뚫고 나오기 때문이다
        const float Headroom = 3.2f;

        // 걷는 띠의 충돌 모양. 밑이 낮은 곳은 옆면을 땅속까지 내려서 막는다
        static Mesh DeckMesh((Vector3 left, Vector3 right)[] edge, Vector3 origin)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            void Face(int a, int b, int c, int d) => faces.AddRange(new[] { a, b, c, c, b, d });
            float swims = WorldLayout.WaterLevel - 1.2f;
            for (int k = 0; k < edge.Length; k++)
            {
                var (left, right) = edge[k];
                float ground = Mathf.Min(Ground(left), Mathf.Min(Ground(right), Ground((left + right) / 2f))), high = (left.y + right.y) / 2f - 0.35f;
                // 깊은 물 위에서는 헤엄치는 몸만 막고, 그 아래로는 잠수해서 지나갈 수 있다
                float drop = high - Mathf.Max(ground, swims) < Headroom ? Mathf.Max(0.35f, high + 0.35f - Mathf.Max(ground - 0.5f, swims - 2.6f)) : 0.35f;
                foreach (var top in new[] { left, right }) { points.Add(top - origin); points.Add(top - origin + Vector3.down * drop); }
                int b = k * 4, a = b - 4;
                if (k > 0) foreach (var (p, q) in new[] { (0, 2), (2, 3), (3, 1), (1, 0) }) Face(a + p, b + p, a + q, b + q);
            }
            int last = (edge.Length - 1) * 4;
            Face(0, 2, 1, 3);
            Face(last, last + 1, last + 2, last + 3);
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 이미 만든 다리의 충돌 모양만 새로 고친다. 씬은 건드리지 않는다
        [MenuItem("TinyWorld/다리 밑 막기 다시 하기")]
        static void Decks()
        {
            int blocked = 0, all = 0;
            foreach (var deck in UnityEngine.Object.FindObjectsByType<MeshCollider>().Where(c => c.name == "Deck" && c.sharedMesh != null && c.sharedMesh.name.Contains("_Deck") && c.sharedMesh.subMeshCount == 1))
            {
                var mesh = deck.sharedMesh;
                var at = mesh.vertices.Select(deck.transform.TransformPoint).ToArray();
                var origin = deck.transform.position;
                var fresh = DeckMesh(Enumerable.Range(0, at.Length / 4).Select(k => (at[k * 4], at[k * 4 + 2])).ToArray(), origin);
                if (fresh.bounds.size.y > mesh.bounds.size.y + 0.05f) blocked++;
                all++;
                mesh.Clear();
                mesh.SetVertices(fresh.vertices.Select(p => deck.transform.InverseTransformPoint(p + origin)).ToList());
                mesh.SetTriangles(fresh.triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"다리 {all}개 가운데 {blocked}개의 밑을 막았습니다");
        }

        const string SideWay = "Way 14 lake 755,634";

        [MenuItem("TinyWorld/나무길이 만나는 곳 비우기")]
        static void OpenRails()
        {
            Physics.SyncTransforms();
            var solids = UnityEngine.Object.FindObjectsByType<MeshCollider>();
            var decks = solids.Where(c => c.name == "Deck" && (c.transform.parent.name.Contains(" swamp ") || c.transform.parent.name.Contains(" lake ") || c.transform.parent.name.StartsWith("Way Lantern"))).ToArray();
            var floors = decks.Concat(solids.Where(c => c.sharedMesh != null && c.sharedMesh.name == "Lantern Plaza")).ToArray();
            int posts = 0, ropes = 0;
            foreach (var deck in decks)
            {
                var body = deck.transform.parent.Find("Body");
                var mesh = body.GetComponent<MeshFilter>().sharedMesh;
                var points = mesh.vertices.Select(body.TransformPoint).ToArray();
                bool On(MeshCollider floor, Vector3 at) => floor.Raycast(new Ray(at + Vector3.up * 0.3f, Vector3.down), out _, 1.9f);
                bool Blocks(Vector3 at) => floors.Any(f => f != deck && On(f, at) && new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.All(o => On(f, at + o * 0.2f)));

                var pieces = Enumerable.Range(0, mesh.subMeshCount).SelectMany(s => Pieces(mesh.GetTriangles(s), points).Select(q => (part: s, q.faces, q.bounds))).ToList();
                bool Raised(Bounds b) => deck.Raycast(new Ray(V(b.center.x, b.max.y + 0.1f, b.center.z), Vector3.down), out var hit, 60f) && b.max.y - hit.point.y > 0.4f;
                var raised = pieces.Where(q => Raised(q.bounds)).ToList();
                bool Upright(Bounds b) => Mathf.Max(b.size.x, b.size.z) < 0.6f && b.size.y > 1.2f;
                bool Rope(Bounds b) => Mathf.Max(b.size.x, b.size.z) > 1f && b.size.y < 1f;
                var gone = raised.Where(q => Upright(q.bounds) && Blocks(V(q.bounds.center.x, q.bounds.max.y, q.bounds.center.z))).Select(q => V(q.bounds.center.x, q.bounds.max.y, q.bounds.center.z)).ToList();
                bool Lost(int[] faces, Bounds b)
                {
                    if (!Rope(b)) return gone.Any(g => Flat(b.center - g).magnitude < 0.75f);
                    var line = faces.Select(k => points[k]).ToArray();
                    return gone.Any(g => line.Min(k => Flat(k - g).magnitude) < 0.15f) || line.Count(Blocks) > line.Length * 0.25f;
                }
                var cut = raised.Where(q => Lost(q.faces, q.bounds)).ToList();
                if (deck.transform.parent.name == SideWay)
                    cut.AddRange(pieces.Where(q => !raised.Contains(q) && q.bounds.size.y < 0.5f && q.faces.All(k => decks.Any(f => f != deck && On(f, points[k] + Vector3.up * 0.7f)))));
                if (cut.Count == 0) continue;
                posts += gone.Count;
                ropes += cut.Count(q => Rope(q.bounds));
                for (int s = 0; s < mesh.subMeshCount; s++) mesh.SetTriangles(pieces.Where(q => q.part == s && !cut.Contains(q)).SelectMany(q => q.faces).ToArray(), s, false);
                EditorUtility.SetDirty(mesh);
                foreach (var light in deck.transform.parent.GetComponentsInChildren<Light>())
                    if (gone.Any(g => Flat(light.transform.position - g).magnitude < 0.75f)) Debug.Log($"난간과 함께 등이 빠진 자리: {deck.transform.parent.name} {light.transform.position}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"겹친 난간에서 기둥 {posts}개, 밧줄 {ropes}개를 비웠습니다");
        }

        static IEnumerable<(int[] faces, Bounds bounds)> Pieces(int[] faces, Vector3[] points)
        {
            var root = new Dictionary<int, int>();
            int Find(int k)
            {
                if (!root.TryGetValue(k, out int up)) return root[k] = k;
                return up == k ? k : root[k] = Find(up);
            }
            for (int i = 0; i < faces.Length; i += 3) { root[Find(faces[i])] = Find(faces[i + 1]); root[Find(faces[i + 1])] = Find(faces[i + 2]); }
            foreach (var group in Enumerable.Range(0, faces.Length / 3).GroupBy(i => Find(faces[i * 3])))
            {
                var own = group.SelectMany(i => new[] { faces[i * 3], faces[i * 3 + 1], faces[i * 3 + 2] }).ToArray();
                var bounds = new Bounds(points[own[0]], Vector3.zero);
                foreach (int k in own) bounds.Encapsulate(points[k]);
                yield return (own, bounds);
            }
        }

        static Vector3 Flat(Vector3 v) => V(v.x, 0f, v.z);

        static int Seed(string text) => text.Aggregate(17, (sum, c) => unchecked(sum * 31 + c) & 0xFFFFFF);

        static void HangLamp(Kit kit, Vector3 at, Timbers look, Vector3 inward)
        {
            inward = Flat(inward).normalized;
            kit.Use(look.material == "stone" ? "paint" : look.material).Tint(look.post);
            kit.Rod(at + V(0, -0.3f, 0), at + V(0, 1.35f, 0), 0.075f, 0.06f, 7);
            kit.Rod(at + V(0, 1.25f, 0), at + V(0, 1.3f, 0) + inward * 0.5f, 0.05f, 0.045f, 6);
            LampHead(kit, at + V(0, 0.92f, 0) + inward * 0.46f, look.lamp, look.post, 0.17f);
        }

        // 매달린 등: 갓, 빛나는 알, 받침
        static void LampHead(Kit kit, Vector3 at, string glow, string frame, float r)
        {
            kit.Use("glow#" + glow).Ball(at, V(r, r * 1.2f, r), default, 10, 7);
            kit.Use("paint").Tint(frame);
            kit.Lathe(at + V(0, r * 0.95f, 0), 10, new[] { Kit.P(0, 0), Kit.P(r * 1.15f, 0), Kit.P(r * 1.2f, r * 0.12f), Kit.P(r * 0.3f, r * 0.75f), Kit.P(0, r * 0.95f) });
            kit.Lathe(at + V(0, -r * 1.3f, 0), 10, new[] { Kit.P(0, 0), Kit.P(r * 0.62f, 0), Kit.P(r * 0.7f, r * 0.22f), Kit.P(0, r * 0.3f) });
        }

        // 통나무 다리: 윗면을 깎은 큰 나무둥치
        static void LogBridge(string name, Transform parent, List<Vector3> points)
        {
            Vector3 a = points[0], b = points[points.Count - 1], way = Flat(b - a).normalized;
            a -= way * 5.5f; b += way * 5f;
            a.y = Mathf.Max(points[0].y, Ground(points[0])) + 0.1f; b.y = Mathf.Max(points[points.Count - 1].y, Ground(points[points.Count - 1])) + 0.1f;
            var origin = (a + b) / 2f;
            var t = Group(name, parent, origin, Quaternion.LookRotation(b - a).eulerAngles);
            float length = (b - a).magnitude;
            const float r = 3.1f, cut = 1.95f;
            var kit = new Kit();
            kit.Use("wood");
            float Bark(float u, float v) => 1f + 0.035f * Mathf.Sin(u * Mathf.PI * 2f * 11f + Mathf.Sin(v * 9f)) + 0.03f * Mathf.PerlinNoise(u * 9f, v * 14f);
            Vector3 At(float u, float v)
            {
                float angle = u * Mathf.PI * 2f, R = r * Bark(u, v) * Mathf.Lerp(1.08f, 0.94f, v);
                float x = Mathf.Cos(angle) * R, y = Mathf.Sin(angle) * R;
                return V(x, Mathf.Min(y, cut) - cut, (v - 0.5f) * length);
            }
            Color dark = Kit.Hex("6B4A32"), light = Kit.Hex("8A6242"), top = Kit.Hex("D2A671"), moss = Kit.Hex("7E9A48");
            kit.Surface(56, 34, At, (u, v) =>
            {
                float y = Mathf.Sin(u * Mathf.PI * 2f) * r;
                if (y > cut * 0.985f) return Color.Lerp(top, light, 0.35f * Mathf.PerlinNoise(u * 60f, v * 3f) + (Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f)) > 0.72f ? 0.3f : 0f));
                var bark = Color.Lerp(dark, light, Mathf.PerlinNoise(u * 26f, v * 8f));
                return Color.Lerp(bark, moss, Mathf.Clamp01((y - 0.4f) * 0.9f) * Mathf.Clamp01(Mathf.PerlinNoise(u * 14f + 5f, v * 7f) * 2.4f - 0.9f));
            });
            foreach (int e in new[] { -1, 1 })
            {
                float v = e < 0 ? 0f : 1f;
                for (int ring = 4; ring >= 1; ring--)
                {
                    float k = ring / 4f;
                    kit.Tint(ring % 2 == 0 ? "D9B07C" : "B98A58");
                    var outline = Enumerable.Range(0, 28).Select(i => { var p = At(i / 28f, v); return new Vector2(p.x * k, (p.y + cut) * k - cut); }).ToArray();
                    kit.Extrude(V(0, 0, (length / 2f - 0.02f + (4 - ring) * 0.02f) * e), e > 0 ? outline : outline.Select(p => new Vector2(-p.x, p.y)).ToArray(), 0.02f, V(0, e > 0 ? 0 : 180, 0), 0.01f);
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Vector3? before = null;
                for (int i = 0; i < 7; i++)
                {
                    var foot = V(2.15f * s, 0f, Mathf.Lerp(-length / 2f + 3.6f, length / 2f - 3.4f, i / 6f));
                    kit.Use("wood").Tint("7A5238").Rod(foot + V(0, -0.4f, 0), foot + V(0, 1f, 0), 0.13f, 0.11f, 8);
                    if (before != null) kit.Use("paint").Tint("D9C08C").Rope(before.Value, foot + V(0, 0.86f, 0), 0.16f, 0.05f, 6);
                    before = foot + V(0, 0.86f, 0);
                }
                kit.Use("wood").Tint("6B4A32");
                kit.Tube(new[] { V(2.7f * s, -1.4f, -length * 0.2f), V(3.9f * s, -1f, -length * 0.22f), V(4.6f * s, -0.1f, -length * 0.25f) }, q => Mathf.Lerp(0.42f, 0.2f, q), 9);
            }
            var random = new System.Random(4);
            for (int i = 0; i < 7; i++)
            {
                float z = Mathf.Lerp(-length * 0.42f, length * 0.42f, i / 6f), x = (i % 2 == 0 ? 1 : -1) * 2.75f;
                kit.Use("paint").Cap(V(x, -0.9f - (i % 3) * 0.35f, z), 0.55f + 0.12f * (i % 3), 0.32f, i % 2 == 0 ? "E8803C" : "D9543A", "F3E3C2", "FFF0D0", 4, 0.16f, i, 0.1f);
            }
            kit.Put(name.Replace(",", "_"), t, true);
        }

        // 벼랑에 비스듬히 기댄 사다리
        static void Climbing(string name, Transform parent, Vector3 low, Vector3 high)
        {
            var way = Flat(high - low);
            float far = way.magnitude;
            way = way.normalized;
            low.y = Mathf.Max(low.y, -0.5f);
            Vector3 At(float d) { var p = low + way * d; return V(p.x, Ground(p), p.z); }
            float start = 0f, end = far;
            for (float d = -2f; d < far + 2f; d += 0.2f) if (At(d).y < low.y + 0.45f) start = d;
            for (float d = far + 3f; d > start; d -= 0.2f) if (At(d).y > high.y - 0.35f) end = d;
            Vector3 foot = At(start - 0.35f), head = At(end + 0.1f);
            foot.y = Mathf.Max(foot.y, -0.7f);
            var along = head - foot;
            // 불룩한 바위에 파묻히지 않게 바깥으로 민다
            float push = 0f;
            for (float s = 0.05f; s < 1f; s += 0.05f) { var p = Vector3.Lerp(foot, head, s); push = Mathf.Max(push, Ground(p) - p.y); }
            float lean = Mathf.Atan2(Flat(along).magnitude, along.y);
            foot -= way * (push * Mathf.Sin(lean) + 0.22f); head -= way * (push * Mathf.Sin(lean) * 0.4f + 0.12f);
            along = head - foot;
            float length = along.magnitude + 0.9f;
            var turn = Quaternion.LookRotation(way) * Quaternion.Euler(Mathf.Atan2(Flat(along).magnitude, along.y) * Mathf.Rad2Deg, 0f, 0f);
            var t = Group(name, parent, foot, turn.eulerAngles);
            var kit = new Kit();
            kit.Use("wood").Tint("8D6244");
            foreach (int s in new[] { -1, 1 }) kit.Rod(V(0.5f * s, -0.7f, 0f), V(0.46f * s, length, 0f), 0.09f, 0.075f, 8);
            for (float y = 0.1f; y < length - 0.15f; y += 0.42f) kit.Tint(((int)(y * 10f)) % 3 == 0 ? "B98A5E" : "A87A50").Rod(V(-0.56f, y, 0f), V(0.56f, y, 0f), 0.055f, 0.055f, 7);
            kit.Use("paint").Tint("D9C08C");
            foreach (int s in new[] { -1, 1 }) for (float y = 0.5f; y < length; y += 2.1f) kit.Ring(V(0.49f * s, y, 0f), 0.1f, 0.03f, default, 10, 5);
            kit.Put("Climb " + name, t);
            Group("Ladder", t).gameObject.AddComponent<Ladder>().height = length + 0.4f;
        }
    }
}
