using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 거목 숲 채우기: 올라갈 수 있는 거목, 도토리 받기, 버섯 북, 통나무 급류, 단풍잎 활강
    static partial class BigMapBuilder
    {
        const float DeckHeight = 13f, NestHeight = 50.4f;
        static readonly Vector2 MotherAt = new Vector2(331f, 21f), DrumAt = new Vector2(311f, -162.5f), YardAt = new Vector2(268.5f, 6f), OakAt = new Vector2(264f, -5f), LogAt = new Vector2(369.5f, 3f);

        static void ForestGames(Transform forest)
        {
            GiantTrees(forest); MotherTree(forest); Acorns(forest); Drums(forest); River(forest);
        }

        static T Game<T>(Transform t, string title, Vector3 step, float reach, string rule, string unit, int[] goals, Mat small, TownPlace.Cost[] bronze, TownPlace.Cost[] silver, TownPlace.Cost[] gold) where T : MiniGame
        {
            var game = Spot<T>(t, title, step, reach);
            game.rule = rule; game.unit = unit; game.goals = goals; game.small = small;
            game.bronze = bronze; game.silver = silver; game.gold = gold;
            return game;
        }

        // 놀이를 지켜보는 달팽이
        static void Watcher(Transform t, string friend, Vector3 at, float yaw, float scale = 1.3f)
        {
            var body = Set(friend == "Apple" ? M.AppleSnail() : M.Friend(friend), Group("Watcher", t, at, V(0, yaw, 0)), Vector3.zero, scale);
            Wobble(body, 2.4f, default, default, V(-0.02f, 0.035f, -0.02f), default, at.x);
        }

        static void Host(Transform parent, string friend, string title, Vector3 at, float yaw, string rule, UnityEngine.Events.UnityAction begin)
        {
            var t = Group(title, parent, at, V(0, yaw, 0));
            Watcher(t, friend, Vector3.zero, 0f);
            var host = Spot<PlayHost>(t, title, V(0, 0.4f, 1.4f), 3.2f);
            host.rule = rule;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(host.begin, begin);
        }

        // ---------- 거목 ----------

        // 줄기와 뿌리만 부딪히고 위쪽 가지는 지나가게 한다
        static Transform GiantTree(string name, Transform parent, Vector2 at, float yaw, float size)
        {
            var t = Group("거목", parent, V(at.x, WorldLayout.Lowest(at, 2.2f * size) - 0.1f, at.y), V(0, yaw, 0));
            FloraBuilder.Plant(name, t, size);
            var filter = t.GetComponentInChildren<MeshFilter>();
            var solid = filter.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh = Big.Mesh("Giant Trunk " + name.Split('/')[0], () =>
            {
                var points = filter.sharedMesh.vertices; var faces = filter.sharedMesh.GetTriangles(0);
                var used = new Dictionary<int, int>(); var kept = new List<Vector3>(); var list = new List<int>();
                for (int i = 0; i < faces.Length; i += 3)
                {
                    if (Mathf.Min(points[faces[i]].y, points[faces[i + 1]].y, points[faces[i + 2]].y) > 6.2f) continue;
                    for (int k = 0; k < 3; k++) { if (!used.TryGetValue(faces[i + k], out int n)) { used[faces[i + k]] = n = kept.Count; kept.Add(points[faces[i + k]]); } list.Add(n); }
                }
                var mesh = new Mesh { vertices = kept.ToArray(), triangles = list.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            });
            return t;
        }

        // 줄기를 감아 오르는 선반 버섯과 매단 등. 나무와 같은 크기 1 기준이라 함께 키운다
        static GameObject GiantDress(int kind) => Kit.Model("Giant Dress " + kind, kit =>
        {
            Vector3 Heart(float y) => kind == 1 ? V(Mathf.Lerp(0.38f, 0.2f, y / 4.6f), 0, 0.22f) : V(-0.22f, 0, 0.36f);
            float Thick(float y) => Mathf.Lerp(1.24f, kind == 1 ? 0.8f : 0.76f, Mathf.Clamp01(y / 4.4f));
            string[] tones = { "E07F2E", "E3B53A", "CF3E32" };
            for (int i = 0; i < 13; i++)
            {
                float y = 0.75f + i * 0.31f, a = i * 52f + kind * 90f, r = 0.24f + 0.05f * (i * 7 % 4);
                kit.Use("paint").Cap(Heart(y) + Quaternion.Euler(0, a, 0) * V(0, 0, Thick(y) + r * 0.25f) + V(0, y, 0), r, r * 0.6f, tones[i % 3], "FFE9C8", "FFF6E2", 5, 0.17f, i + 2, 0.12f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = 40f + i * 120f; var arm = Heart(3.6f) + Quaternion.Euler(0, a, 0) * V(0, 3.9f, Thick(3.6f) - 0.1f); var end = arm + Quaternion.Euler(0, a, 0) * V(0, 0.16f, 0.95f);
                kit.Use("wood").Tint("6E472D").Rod(arm, end, 0.07f, 0.04f, 7).Use("paint").Tint("3E2A1E").Rod(end, end - V(0, 0.34f, 0), 0.012f, 0.012f, 5);
                LampHead(kit, end - V(0, 0.52f, 0), "FFC94A", "5E3C26", 0.13f);
            }
        }, false);

        static void GiantTrees(Transform forest)
        {
            var root = Group("거목들", forest);
            foreach (var (x, z, name, size, yaw) in new[] { (300f, 166f, "Giant_1/Orange", 2f, 40f), (430f, -53f, "Giant_2/Red", 2.2f, 120f), (250f, -163f, "Giant_1/Gold", 1.9f, 210f), (400f, -183f, "Giant_2/Orange", 1.9f, 300f), (350f, 241f, "Giant_2/Red", 1.9f, 80f), (510f, 51f, "Giant_1/Gold", 2f, 160f), (247f, 90f, "Giant_2/Orange", 1.8f, 20f) })
            {
                var t = GiantTree(name, root, new Vector2(x, z), yaw, size);
                Set(GiantDress(name[6] - '0'), t, Vector3.zero, size);
                Sparks(t, V(0, 7f, 0), V(16, 12, 16), Kit.Hex("FFE08A"), 6f, 0.22f, 0.3f, 6f);
            }
        }

        static void MapleLeaf(Kit kit, float size, string tone, string deep) => Both(kit.Use("paint"), 44, 5, (u, v) =>
        {
            float a = Mathf.Lerp(-164f, 164f, u), r = 0.34f;
            foreach (var (at, far, wide) in new[] { (0f, 0.72f, 17f), (-58f, 0.58f, 16f), (58f, 0.58f, 16f), (-118f, 0.36f, 17f), (118f, 0.36f, 17f), (-29f, 0.12f, 6f), (29f, 0.12f, 6f), (-84f, 0.1f, 6f), (84f, 0.1f, 6f) }) r += far * Mathf.Exp(-Mathf.Pow((a - at) / wide, 2f));
            var o = Quaternion.Euler(0, a, 0) * Vector3.forward * (r * v * size);
            return o + V(0, (-0.16f * v * v + 0.05f * Mathf.Cos(a * 6f * Mathf.Deg2Rad) * v) * size, 0);
        }, (u, v) => Color.Lerp(Kit.Hex(deep), Kit.Hex(tone), Mathf.Clamp01(v * 1.3f)));

        static GameObject MapleGlider() => Kit.Model("Maple Glider", kit =>
        {
            MapleLeaf(kit, 2f, "F0782E", "B8361E");
            kit.Use("paint").Tint("8A4A24").Tube(new[] { V(0, -0.02f, 0.9f), V(0, 0.02f, 0), V(0, -0.35f, -0.7f), V(0, -1.05f, -0.45f) }, q => Mathf.Lerp(0.05f, 0.09f, q), 7);
        }, false);

        static GameObject GlideRing() => Kit.Model("Glide Ring", kit =>
        {
            const float R = 4.5f;
            for (int k = 0; k < 2; k++) { float phase = k * Mathf.PI; kit.Use("paint").Tube(Enumerable.Range(0, 73).Select(i => { float a = i / 72f * Mathf.PI * 2f, r = R + 0.13f * Mathf.Sin(a * 9f + phase); return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.13f * Mathf.Cos(a * 9f + phase)); }).ToArray(), q => 0.1f, 6, (u, v) => Kit.Hex("8A5F3D")); }
            for (int i = 0; i < 30; i++) kit.Within(Quaternion.Euler(0, 0, i * 12f) * V(0, R + 0.12f, i % 2 == 0 ? 0.12f : -0.12f), V(i * 47 % 60 - 30f, 0, i * 12f + (i % 2 == 0 ? 30f : -34f)), Vector3.one, () => kit.Within(Vector3.zero, V(-90f, 0, 0), Vector3.one, () => LeafShape(kit, LeafTones[i % 4], 0.95f)));
        }, false);

        static GameObject Ladder(string name, float top) => Kit.Model(name, kit =>
        {
            kit.Use("wood").Tint("7A5238"); foreach (int s in new[] { -1, 1 }) kit.Rod(V(0.42f * s, 0f, 0), V(0.42f * s, top + 1.1f, 0), 0.075f, 0.065f, 7);
            for (float y = 0.4f; y < top + 0.9f; y += 0.46f) kit.Tint("B98A5E").Rod(V(-0.44f, y, 0), V(0.44f, y, 0), 0.05f, 0.05f, 6);
        });

        // 숲에서 가장 큰 나무: 사다리 → 줄기 마루 → 바람 → 꼭대기 → 활강
        static void MotherTree(Transform forest)
        {
            const float size = 2.4f;
            var t = GiantTree("Giant_1/Orange", forest, MotherAt, 90f, size);
            t.name = "가장 큰 거목";
            Set(GiantDress(1), t, Vector3.zero, size);
            const float inner = 2.05f, outer = 5.9f;
            Vector3 heart = V(0.1f, 0, 0.6f);
            Vector3 On(float a, float r, float y) => Quaternion.Euler(0, a, 0) * V(0, 0, r) + V(0, y, 0);
            Set(Kit.Model("Mother Deck", kit =>
            {
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 9f; var face = Quaternion.Euler(0, a, 0);
                    kit.Use("wood").Tint(i % 3 == 0 ? "B98A5E" : i % 3 == 1 ? "A5764B" : "C49A62").Slab(heart + face * V(-0.17f, DeckHeight, inner - 0.3f), heart + face * V(0.17f, DeckHeight, inner - 0.3f), face * V(0.45f, DeckHeight, outer), face * V(-0.45f, DeckHeight, outer), 0.16f);
                }
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f + 22.5f;
                    kit.Tint("6E472D").Rod(heart + On(a, 1.75f, DeckHeight - 3.6f), On(a, 5.1f, DeckHeight - 0.2f), 0.2f, 0.15f, 8);
                }
                foreach (float r in new[] { 3.4f, 5.4f }) kit.Tint("7A5238").Ring(V(0, DeckHeight - 0.25f, 0), r, 0.13f, default, 40, 7);
                // 난간. 사다리가 닿는 쪽만 틔운다
                for (int i = 1; i < 20; i++)
                {
                    float a = 180f + i * 18f; kit.Tint("6E472D").Rod(On(a, 5.75f, DeckHeight), On(a, 5.75f, DeckHeight + 1.1f), 0.08f, 0.07f, 7);
                    if (i < 19) kit.Rope(On(a, 5.75f, DeckHeight + 1.02f), On(a + 18f, 5.75f, DeckHeight + 1.02f), 0.14f, 0.045f);
                    if (i % 3 == 1) { kit.Use("wood").Tint("6E472D").Rod(On(a, 5.75f, DeckHeight + 1f), On(a, 5.75f, DeckHeight + 2.5f), 0.07f, 0.06f, 7); LampHead(kit, On(a, 5.75f, DeckHeight + 2.75f), "FFC94A", "5E3C26", 0.24f); kit.Use("wood"); }
                }
                // 줄기에 낸 둥근 문과 창
                kit.Within(heart + On(62f, 1.84f, DeckHeight + 0.1f), 62f, () => Door(kit, Vector3.zero, 1.25f, 2.1f));
                foreach (var (a, y, r) in new[] { (118f, DeckHeight + 1.9f, 0.5f), (-60f, DeckHeight + 1.6f, 0.55f), (-120f, 7.4f, 0.6f), (30f, 5.6f, 0.65f), (100f, 9.2f, 0.55f) }) RoundWindow(kit, heart + On(a, y > 10f ? 1.94f : 2.06f, y), r, a, "6E472D", "FFC94A");
                Crate(kit, On(-95f, 4.7f, DeckHeight + 0.05f), 0.8f, 20f); Barrel(kit, On(-112f, 4.8f, DeckHeight + 0.05f), 0.42f, 1f, "8D6244");
            }, true, p => { Lamp(p, V(0, DeckHeight + 3f, 3f), Big.Hex("FFC860"), 15f, 9f); Lamp(p, V(0, DeckHeight + 3f, -3f), Big.Hex("FFC860"), 13f, 7f); Sparks(p, V(0, DeckHeight + 5f, 0), V(24, 14, 24), Kit.Hex("FFE08A"), 14f, 0.22f, 0.35f, 7f); }), t, Vector3.zero);
            Set(Ladder("Mother Ladder", DeckHeight), t, V(0, -0.1f, -6.15f));
            Group("Ladder", t, V(0, -0.3f, -6.15f)).gameObject.AddComponent<Ladder>().height = DeckHeight + 1f;
            Box(t, V(0, DeckHeight / 2f - 0.35f, -5.98f), V(1.1f, DeckHeight - 0.3f, 0.1f)); // 사다리 사이로 빠져나가지 않게 한다
            Watcher(t, "Lians", On(-150f, 4.4f, DeckHeight + 0.05f), 30f, 1.2f);

            // 마루에서 꼭대기까지 데려다주는 낙엽 바람
            var lift = Whirl(t, V(0, DeckHeight + 0.15f, 4.1f), 1.7f, NestHeight - DeckHeight + 0.7f, 15f, 12.5f);
            lift.name = "거목 바람";

            var nest = Group("거목 꼭대기", t, V(0, NestHeight, -1.4f));
            Set(Kit.Model("Mother Nest", kit =>
            {
                kit.Use("wood").Tint("6E472D").Rod(V(0, -26f, 1f), V(0, -0.1f, 0), 0.6f, 0.4f, 10);
                for (int i = 0; i < 11; i++) { float x = -3f + i * 0.6f, half = Mathf.Sqrt(3.4f * 3.4f - x * x); kit.Tint(i % 2 == 0 ? "B98A5E" : "A5764B").Box(V(x, 0, 0), V(0.56f, 0.16f, half * 2f), default, 0.03f); }
                foreach (float a in new[] { 0f, 60f, 120f }) kit.Tint("7A5238").Beam(Quaternion.Euler(0, a, 0) * V(0, -0.18f, -3f), Quaternion.Euler(0, a, 0) * V(0, -0.18f, 3f), 0.2f, 0.18f);
                for (int i = 0; i < 40; i++) { float a = i * 37f, r = 3.3f + 0.25f * (i % 3); if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 34f || Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 22f) continue; var at = On(a, r, 0.1f + 0.2f * (i % 4)); kit.Use("paint").Tint(i % 2 == 0 ? "8A5F3D" : "A5764B").Rod(at - Quaternion.Euler(0, a + 90f, 0) * V(0, -0.1f, 1f), at + Quaternion.Euler(0, a + 90f, 0) * V(0, 0.1f, 1f), 0.1f, 0.05f, 6); }
                // 단풍잎 우산과 꽂아 둔 잎
                kit.Use("wood").Tint("6E472D").Rod(V(-1.9f, 0, -1.6f), V(-1.9f, 4f, -1.6f), 0.12f, 0.09f, 8);
                kit.Within(V(-1.9f, 4.05f, -1.6f), V(10f, 30f, 0), Vector3.one, () => MapleLeaf(kit, 2.6f, "F0B43C", "C9502A"));
                foreach (var (z, turn, tone) in new[] { (-0.9f, 10f, "E8603C"), (-0.35f, -14f, "F0B43C") }) kit.Within(V(2.75f, 1.35f, z), V(-80f, 90f + turn, 0), Vector3.one, () => MapleLeaf(kit, 0.95f, tone, "A8361E"));
                LampHead(kit, V(-1.9f, 3.1f, -1.1f), "FFC94A", "5E3C26", 0.26f);
            }, true, p => Lamp(p, V(-1f, 2.6f, 0), Big.Hex("FFC860"), 10f, 7f)), nest, Vector3.zero);
            Chest(nest, "거목 꼭대기 보물", V(-0.7f, 0.08f, -2.1f), 0f, Costs((Mat.Wood, 12), (Mat.Honey, 6), (Mat.Glow, 5)), 3);

            // 활강
            var start = Group("단풍잎 활강", nest, V(2.1f, 0.1f, 0.6f), V(0, -18f, 0));
            var glide = Game<LeafGlide>(start, "단풍잎 활강", V(0, 0.4f, 0), 1.9f, "단풍잎을 들고 뛰어내려 고리를 지나가요.\n보는 쪽으로 날고, 아래를 보면 빨리 내려가요.", "개", new[] { 4, 6, 9 }, Mat.Fiber, Costs((Mat.Fiber, 8)), Costs((Mat.Wood, 8), (Mat.Honey, 4)), Costs((Mat.Glow, 8), (Mat.Pearl, 5)));
            var line = new[] { V(354f, 61f, 30f), V(376f, 58f, 44f), V(394f, 55f, 63f), V(405f, 52f, 84f), V(408f, 49f, 107f), V(403f, 46f, 129f), V(396f, 43f, 149f), V(391f, 40f, 169f), V(393f, 37f, 188f) };
            var ring = GlideRing(); var rings = new List<Transform>(); var lights = new List<GameObject>();
            var course = Group("활강 고리", forest);
            for (int i = 0; i < line.Length; i++)
            {
                Vector3 way = line[Mathf.Min(i + 1, line.Length - 1)] - (i == 0 ? V(331f, 64f, 21f) : line[i - 1]); way.y = 0f;
                var r = Group("고리 " + (i + 1), course, line[i], V(0, Quaternion.LookRotation(way).eulerAngles.y, 0));
                Set(ring, r, Vector3.zero);
                var light = Group("Light", r); Set(Kit.Model("Glide Ring Light", kit => kit.Use("glow#FFE08A").Ring(Vector3.zero, 4.15f, 0.1f, V(90f, 0, 0), 60, 7), false), light, Vector3.zero);
                Sparks(light, Vector3.zero, V(8f, 8f, 1f), Kit.Hex("FFE08A"), 16f, 0.24f, 0.4f, 1.6f);
                rings.Add(r); lights.Add(light.gameObject);
            }
            glide.rings = rings.ToArray(); glide.lights = lights.ToArray();
            glide.top = Group("Top", start, V(0, 0.2f, 0), V(0, -8f, 0));
            glide.leaf = Set(MapleGlider(), Group("Glider", course), Vector3.zero, 1.15f).parent;
            glide.wind = start.gameObject.AddComponent<GlideWind>();

            // 나무 아래 쉼터: 줄기에서 기둥으로 늘어뜨린 등불 줄과 버섯 의자
            Set(Kit.Model("Mother Garden", kit =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = 24f + i * 48f; if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 20f) continue; Vector3 foot = On(a, 13.5f, 0), head = foot + V(0, 3.3f, 0), from = heart + On(a, 1.9f, 7.6f);
                    kit.Use("wood").Tint("7A5238").Rod(foot - V(0, 0.8f, 0), head, 0.15f, 0.11f, 8).Use("paint").Cap(head - V(0, 0.05f, 0), 0.42f, 0.3f, i % 2 == 0 ? "E07F2E" : "CF3E32", "FFE9C8", "FFF6E2", 5, 0.17f, i, 0.12f);
                    kit.Use("wood").Tint("5E3C26").Rope(from, head, 1.5f, 0.035f, 14);
                    for (int k = 1; k < 5; k++) { float q = k / 5f; var at = Vector3.Lerp(from, head, q) - V(0, 1.5f * 4f * q * (1f - q) + 0.34f, 0); LampHead(kit, at, k % 2 == 0 ? "FFC94A" : "FF9A4A", "5E3C26", 0.2f); }
                }
                foreach (var (a, r, s) in new[] { (62f, 9.5f, 1f), (75f, 10.6f, 0.8f), (50f, 11f, 0.9f), (-70f, 9.8f, 1f), (-84f, 10.8f, 0.85f) }) { var at = On(a, r, 0); kit.Use("paint").Tint("F3E6C2").Rod(at - V(0, 0.4f, 0), at + V(0, 0.55f * s, 0), 0.3f * s, 0.24f * s, 10).Cap(at + V(0, 0.45f * s, 0), 0.75f * s, 0.36f * s, "E3B53A", "FFE9C8", "FFF6E2", 7, 0.15f, (int)a + 90, 0.1f); }
                foreach (var (a, r) in new[] { (62f, 10.7f), (-76f, 10.9f) }) { var at = On(a, r, 0) + V(0.4f, 0, 0.9f); kit.Use("wood").Tint("A5764B").Drum(at - V(0, 0.3f, 0), 0.8f, 0.95f, 20, 0.05f).Tint("C49A62").Drum(at + V(0, 0.64f, 0), 0.72f, 0.05f, 20, 0.02f); }
            }, false, p => { Lamp(p, V(8f, 3.6f, 4f), Big.Hex("FFC060"), 14f, 7f); Lamp(p, V(-8f, 3.6f, 3f), Big.Hex("FFC060"), 14f, 7f); }), t, V(0, 0.1f, 0));
            Watcher(t, "Nomal", On(66f, 8.4f, 0.1f), 60f); Watcher(t, "Flower", On(-60f, 9f, 0.1f), 200f, 1.15f);
        }

        // 돌며 솟는 낙엽 바람
        static LeafLift Whirl(Transform parent, Vector3 at, float radius, float height, float speed, float leap)
        {
            var lift = Group("Lift", parent, at).gameObject.AddComponent<LeafLift>();
            lift.radius = radius; lift.height = height; lift.speed = speed; lift.leap = leap;
            float life = height / 7.5f;
            var swirl = LeafSpray(lift.transform, "낙엽", Vector3.zero, life, 0.46f, Mathf.CeilToInt(life * 62f));
            var main = swirl.main;
            main.startSpeed = 0f; main.prewarm = true; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = swirl.emission; emission.rateOverTime = 60f;
            var shape = swirl.shape;
            shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius; shape.radiusThickness = 0.35f; shape.rotation = V(-90f, 0, 0);
            var way = swirl.velocityOverLifetime;
            way.enabled = true; way.space = ParticleSystemSimulationSpace.Local;
            way.x = way.z = 0f; way.y = 7.5f; way.orbitalX = way.orbitalZ = 0f; way.orbitalY = 2.6f;
            return lift;
        }

        // ---------- 도토리 받기 ----------

        static void AcornShape(Kit kit, float r, string body, string cap, bool shine)
        {
            kit.Use(shine ? "bright#" + body : "paint").Tint(body).Lathe(V(0, -r * 1.25f, 0), 18, new[] { Kit.P(0, 0), Kit.P(r * 0.16f, r * 0.1f), Kit.P(r * 0.66f, r * 0.5f), Kit.P(r * 0.9f, r * 1.1f), Kit.P(r * 0.86f, r * 1.6f), Kit.P(0, r * 1.7f) });
            kit.Use("paint").Tint(cap).Lathe(V(0, r * 0.2f, 0), 18, new[] { Kit.P(r * 0.7f, 0), Kit.P(r * 1.06f, r * 0.06f), Kit.P(r * 0.98f, r * 0.42f), Kit.P(r * 0.5f, r * 0.74f), Kit.P(0, r * 0.8f) }, (u, v) => Kit.Hex(cap) * (0.86f + 0.16f * Mathf.Sin(u * 75f + v * 20f)));
            kit.Tint("6E472D").Rod(V(0, r * 0.95f, 0), V(r * 0.14f, r * 1.34f, 0), r * 0.12f, r * 0.1f, 6);
        }

        static void Acorns(Transform forest)
        {
            var root = Group("도토리 마당", forest);
            var oak = GiantTree("Giant_2/Gold", root, OakAt, 200f, 2f);
            Set(GiantDress(2), oak, Vector3.zero, 2f);
            var acorn = Kit.Model("Acorn", kit => AcornShape(kit, 0.36f, "C98A3E", "7A5238", false), false);
            var golden = Kit.Model("Acorn Golden", kit => AcornShape(kit, 0.46f, "FFC83A", "B8781E", true), false);
            var burr = Kit.Model("Chestnut Burr", kit =>
            {
                kit.Use("paint").Tint("7E8A3A").Ball(Vector3.zero, 0.36f, 16, 10);
                for (int i = 0; i < 90; i++) { float y = 1f - (i + 0.5f) / 45f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * 2.39996f; var o = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); kit.Tint(i % 2 == 0 ? "A8B04A" : "8F6A34").Rod(o * 0.32f, o * 0.62f, 0.035f, 0.004f, 4); }
            }, false);
            var mark = Kit.Model("Drop Mark", kit => kit.Use("glow#FFF1C0").Ring(Vector3.zero, 0.8f, 0.05f, default, 32, 5, 0.5f), false);

            var yard = Group("Yard", root, WorldLayout.OnGround(YardAt));
            for (int i = 0; i < 26; i++)
            {
                // 버섯과 돌로 두른 둥근 마당
                float a = i * 360f / 26f; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 7.3f); var at = WorldLayout.OnGround(YardAt + new Vector2(o.x, o.z)) - yard.position;
                if (i % 2 == 0) Set(Kit.Model("Yard Mushroom", kit => { kit.Use("paint").Tint("F3E6C2").Rod(V(0, -0.3f, 0), V(0, 0.42f, 0), 0.13f, 0.1f, 9).Cap(V(0, 0.36f, 0), 0.34f, 0.3f, "E07F2E", "FFE9C8", "FFF6E2", 6, 0.16f, 5, 0.12f); }, false), yard, at, 0.8f + 0.3f * (i % 3), a);
                else Set(Kit.Model("Yard Stone", kit => kit.Use("rock").Tint("B8B0A0").Ball(V(0, 0.08f, 0), V(0.42f, 0.26f, 0.34f), default, 9, 6), false), yard, at, 0.9f + 0.25f * (i % 4), a * 3f);
            }
            // 도토리가 가득한 큰 바구니
            Vector2 side = YardAt + new Vector2(7.2f, 5.6f);
            var spot = Group("도토리 바구니", root, WorldLayout.OnGround(side), V(0, Quaternion.LookRotation(V(YardAt.x - side.x, 0, YardAt.y - side.y)).eulerAngles.y, 0));
            Set(Kit.Model("Acorn Basket", kit =>
            {
                kit.Use("wood").Lathe(V(0, -0.2f, 0), 30, new[] { Kit.P(0, 0), Kit.P(0.95f, 0), Kit.P(1.3f, 1.3f), Kit.P(1.38f, 1.34f), Kit.P(1.36f, 1.5f), Kit.P(1.18f, 1.48f), Kit.P(1.1f, 1.1f), Kit.P(0, 1.05f) }, (u, v) => Kit.Hex("C49A62") * (0.78f + 0.24f * Mathf.Abs(Mathf.Sin(u * 47f + Mathf.Floor(v * 9f) * 1.57f))));
                kit.Tint("8D6244").Tube(Enumerable.Range(0, 17).Select(i => { float a = i / 16f * Mathf.PI; return V(Mathf.Cos(a) * 1.3f, 1.2f + Mathf.Sin(a) * 1.5f, 0); }).ToArray(), q => 0.08f, 7);
                for (int i = 0; i < 17; i++) { float a = i * 137f, r = 0.98f * Mathf.Sqrt(i / 17f); kit.Within(Quaternion.Euler(0, a, 0) * V(0, 1.12f + 0.42f * (1f - r), r), V(i * 53f, a, i * 31f), Vector3.one, () => AcornShape(kit, 0.3f, i % 6 == 2 ? "FFC83A" : "C98A3E", "7A5238", false)); }
                kit.Within(V(-1.9f, 0.34f, 0.5f), V(74f, 40f, 0), Vector3.one, () => AcornShape(kit, 0.34f, "C98A3E", "7A5238", false)).Within(V(1.8f, 0.3f, 0.9f), V(80f, -60f, 0), Vector3.one, () => AcornShape(kit, 0.3f, "D89A4A", "7A5238", false));
            }, true), spot, Vector3.zero);
            Watcher(spot, "Apple", V(-2.7f, 0.05f, -0.5f), 20f);
            var game = Game<AcornCatch>(spot, "도토리 받기", V(0, 0.4f, 2f), 3f, "떨어지는 도토리를 땅에 닿기 전에 몸으로 받아요.\n금빛 도토리는 5개로 치고, 밤송이에 맞으면 3개를 잃어요.", "개", new[] { 12, 22, 34 }, Mat.Honey, Costs((Mat.Honey, 5)), Costs((Mat.Honey, 6), (Mat.Wood, 8)), Costs((Mat.Honey, 8), (Mat.Glow, 6)));
            game.yard = yard; game.kinds = new[] { acorn, golden, burr }; game.mark = mark;
        }

        // ---------- 버섯 북 ----------

        static void Drums(Transform forest)
        {
            var root = Group("버섯 북", forest, WorldLayout.OnGround(DrumAt));
            var game = Game<DrumGame>(root, "버섯 북 따라 치기", V(0, 0.4f, -2.6f), 2.8f, "버섯이 빛나는 차례를 잘 보고, 같은 차례로 때려요.\n한 판을 맞힐 때마다 하나씩 길어져요.", "판", new[] { 2, 4, 7 }, Mat.Wood, Costs((Mat.Wood, 8)), Costs((Mat.Wood, 8), (Mat.Pearl, 4)), Costs((Mat.Glow, 8), (Mat.Pearl, 6)));
            var tones = new[] { ("E8504A", 1f), ("F2A03C", 1.122f), ("F2D24A", 1.26f), ("5FBF72", 1.498f), ("4FA3E0", 1.682f) };
            var drums = new List<MushroomDrum>();
            for (int i = 0; i < tones.Length; i++)
            {
                var (tone, note) = tones[i];
                float a = -78f + i * 39f, tall = 1f + 0.12f * i; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 4.1f); var at = WorldLayout.OnGround(DrumAt + new Vector2(o.x, o.z)) - root.position;
                var t = Group("북 " + (i + 1), root, at, V(0, a, 0));
                var model = Group("Model", t);
                Set(Kit.Model("Mushroom Drum " + i, kit =>
                {
                    kit.Use("paint").Lathe(V(0, -0.3f, 0), 22, new[] { Kit.P(0.62f, 0), Kit.P(0.5f, 0.4f), Kit.P(0.44f, 0.8f * tall), Kit.P(0.56f, 1.02f * tall), Kit.P(0, 1.05f * tall) }, (u, v) => Color.Lerp(Kit.Hex("E6D3A4"), Kit.Hex("FFF6E0"), v));
                    // 북처럼 납작하고 팽팽한 갓
                    kit.Lathe(V(0, 0.68f * tall, 0), 36, new[] { Kit.P(0.4f, 0), Kit.P(1.1f, 0.02f), Kit.P(1.22f, 0.2f), Kit.P(1.12f, 0.42f), Kit.P(0.96f, 0.5f), Kit.P(0, 0.56f) }, (u, v) => v < 0.18f ? Kit.Hex("FFE9C8") : Kit.Hex(tone));
                    kit.Tint("FFF6E2").Ring(V(0, 0.68f * tall + 0.5f, 0), 0.92f, 0.05f, default, 36, 6);
                    for (int k = 0; k < 10; k++) kit.Ball(Quaternion.Euler(0, k * 36f, 0) * V(0, 0.68f * tall + 0.24f, 1.18f), V(0.1f, 0.1f, 0.06f), V(0, k * 36f, 0), 8, 6);
                }, true), model, Vector3.zero);
                var shine = Group("Shine", t);
                Set(Kit.Model("Drum Shine " + i, kit => kit.Use("glow#" + tone).Lathe(V(0, 0.68f * tall, 0), 36, new[] { Kit.P(1.26f, 0.1f), Kit.P(1.3f, 0.2f), Kit.P(1.18f, 0.46f), Kit.P(1f, 0.55f), Kit.P(0, 0.61f) }), false), shine, Vector3.zero);
                Lamp(shine, V(0, 2.2f, 0), Big.Hex(tone), 8f, 12f);
                var drum = t.gameObject.AddComponent<MushroomDrum>();
                drum.game = game; drum.number = i; drum.model = model; drum.shine = shine.gameObject; drum.color = Kit.Hex(tone); drum.note = note; drum.radius = 1.2f;
                drums.Add(drum);
            }
            game.drums = drums.ToArray();
            game.before = Group("Edge", root).gameObject; // 북이 잘 보이게 파란 테두리를 두르지 않는다
            // 지휘하는 달팽이와 둘러앉은 관객
            Set(Kit.Model("Drum Stage", kit =>
            {
                kit.Use("wood").Tint("A5764B").Drum(V(0, -0.4f, 7.2f), 1.3f, 1.2f, 26, 0.08f).Tint("C49A62").Drum(V(0, 0.8f, 7.2f), 1.18f, 0.05f, 26, 0.02f); for (int i = 1; i < 4; i++) kit.Tint("8D6244").Ring(V(0, 0.86f, 7.2f), i * 0.3f, 0.02f, default, 28, 5);
                foreach (var (x, z, yaw) in new[] { (-4.6f, -4.4f, 40f), (4.6f, -4.4f, -40f) }) kit.Within(V(x, 0.25f, z), yaw, () => { kit.Use("paint").Tube(new[] { V(-1.7f, 0, 0), V(1.7f, 0, 0) }, q => 0.42f, 14, (u, v) => Color.Lerp(Kit.Hex("5E3D28"), Kit.Hex("9C6E48"), 0.5f + 0.5f * Mathf.Sin(u * 37f + v * 5f))); foreach (int s in new[] { -1, 1 }) kit.Tint("D9B884").Ball(V(1.7f * s, 0, 0), V(0.05f, 0.4f, 0.4f), default, 14, 8); });
                for (int i = 0; i < 9; i++) { float a = 110f + i * 18f; var at = Quaternion.Euler(0, a, 0) * V(0, 0, 7.6f + 0.5f * (i % 2)); float r = 0.3f + 0.12f * (i % 3); kit.Use("paint").Tint("F3E6C2").Rod(at - V(0, 0.4f, 0), at + V(0, r * 1.5f, 0), r * 0.32f, r * 0.24f, 8).Cap(at + V(0, r * 1.4f, 0), r, r * 0.8f, i % 2 == 0 ? "CF3E32" : "E3B53A", "FFE9C8", "FFF6E2", 6, 0.16f, i + 1, 0.12f); }
            }, true), root, Vector3.zero);
            Watcher(root, "Moon", V(0, 0.86f, 7.2f), 180f, 1f);
            Watcher(root, "Slug", V(-4.6f, 0.62f, -4.4f), 40f, 0.8f); Watcher(root, "Wind", V(4.4f, 0.62f, -4.6f), -40f, 0.8f);
        }

        // ---------- 통나무 급류 ----------

        static GameObject LogBoat() => Kit.Model("Log Boat", kit =>
        {
            kit.Use("paint").Tube(new[] { V(0, 0, -2.7f), V(0, 0.02f, 0), V(0, 0.05f, 2.7f) }, q => 0.62f + 0.03f * Mathf.Sin(q * 30f), 18, (u, v) => Color.Lerp(Kit.Hex("5E3D28"), Kit.Hex("9C6E48"), 0.5f + 0.5f * Mathf.Sin(u * 44f + v * 6f)));
            foreach (int s in new[] { -1, 1 }) { kit.Tint("E0BE88").Ball(V(0, s > 0 ? 0.05f : 0, 2.7f * s), V(0.58f, 0.58f, 0.05f), default, 18, 8); foreach (float r in new[] { 0.2f, 0.38f }) kit.Tint("A5764B").Ring(V(0, s > 0 ? 0.05f : 0, 2.76f * s), r, 0.018f, V(90f, 0, 0), 20, 5); }
            foreach (float z in new[] { -1.5f, 1.5f }) kit.Use("wood").Tint("D9B36A").Ring(V(0, 0, z), 0.66f, 0.06f, V(90f, 0, 0), 26, 6);
            // 옆에 묶은 뜬 통나무와 앞에 단 등
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tube(new[] { V(0.95f * s, -0.12f, -1.5f), V(0.95f * s, -0.12f, 1.5f) }, q => 0.24f, 12, (u, v) => Color.Lerp(Kit.Hex("7A5238"), Kit.Hex("B8875A"), 0.5f + 0.5f * Mathf.Sin(u * 31f)));
            kit.Use("wood").Tint("6E472D").Tube(new[] { V(0, 0.5f, 2.2f), V(0, 1.3f, 2.5f), V(0, 1.5f, 3f) }, q => 0.06f, 7); LampHead(kit, V(0, 1.22f, 3.05f), "FFC94A", "5E3C26", 0.2f);
            kit.Within(V(0, 0.62f, -2.1f), V(-70f, 180f, 0), Vector3.one, () => MapleLeaf(kit, 0.9f, "F0782E", "B8361E"));
        }, false);

        static void River(Transform forest)
        {
            var root = Group("통나무 급류", forest);
            var path = Smooth(new[] { (384.5f, -9f), (385f, -21f), (386.7f, -31f), (389.9f, -43f), (394.1f, -55f), (398.3f, -65f), (404.7f, -77f), (410.5f, -87f), (416.1f, -97f), (421.2f, -109f), (425.2f, -119f), (430.7f, -131f), (436.7f, -141f), (445f, -151f), (452.5f, -158.6f), (462.5f, -165.9f), (472.5f, -171f), (484.5f, -175.3f), (496.5f, -178.8f), (506.5f, -181f), (518.5f, -182.8f) }.Select(q => V(q.Item1, WorldLayout.WaterLevel, q.Item2)).ToArray(), 2f);
            var far = new List<float> { 0f }; for (int i = 1; i < path.Count; i++) far.Add(far[i - 1] + Vector3.Distance(path[i - 1], path[i]));
            float all = far[far.Count - 1];
            (Vector3 at, Vector3 way) On(float d) { int i = Mathf.Clamp(far.FindIndex(q => q >= d), 1, path.Count - 1); return (Vector3.Lerp(path[i - 1], path[i], Mathf.InverseLerp(far[i - 1], far[i], d)), (path[i] - path[i - 1]).normalized); }

            // 타는 곳: 강가 벼랑 위 경사대에 얹은 통나무
            var river = On(2f).at; var ground = WorldLayout.OnGround(LogAt);
            var dock = Group("통나무 타는 곳", root, ground, V(0, Quaternion.LookRotation(V(river.x - ground.x, 0, river.z - ground.z)).eulerAngles.y, 0));
            Set(Kit.Model("Log Ramp", kit =>
            {
                foreach (int s in new[] { -1, 1 }) { kit.Use("wood").Tint("7A5238").Beam(V(0.7f * s, 1.5f, -2.8f), V(0.7f * s, 0.35f, 4.4f), 0.24f, 0.28f); foreach (var (z, y) in new[] { (-2.4f, 1.4f), (0.6f, 0.9f), (3.8f, 0.42f) }) kit.Tint("6E472D").Rod(V(0.7f * s, -0.7f, z), V(0.7f * s, y, z), 0.14f, 0.12f, 8); }
                for (int i = 0; i < 6; i++) { float z = -2.5f + i * 1.3f; kit.Tint("B98A5E").Rod(V(-0.95f, 1.5f - (z + 2.8f) * 0.16f, z), V(0.95f, 1.5f - (z + 2.8f) * 0.16f, z), 0.11f, 0.11f, 8); }
                foreach (int s in new[] { -1, 1 }) { kit.Tint("6E472D").Rod(V(2.1f * s, -0.6f, 3.4f), V(2.1f * s, 3.6f, 3.4f), 0.15f, 0.11f, 8); LampHead(kit, V(2.1f * s, 3.85f, 3.4f), "FFC94A", "5E3C26", 0.26f); }
                kit.Tint("7A5238").Beam(V(-2.5f, 3.35f, 3.4f), V(2.5f, 3.35f, 3.4f), 0.18f, 0.18f); for (int i = 0; i < 13; i++) kit.Within(V(-2.2f + i * 0.37f, 3.3f, 3.4f), V(i % 2 == 0 ? 72f : 104f, i * 19f % 24f - 12f, 0), Vector3.one, () => LeafShape(kit, LeafTones[i % 4], 0.95f));
                // 물보라 모양으로 감긴 난간 장식
                foreach (int s in new[] { -1, 1 }) kit.Use("glow#9FE3F2").Tube(Enumerable.Range(0, 26).Select(i => { float a = i * 0.36f, r = 0.62f - i * 0.021f; return V(s * (2.1f - Mathf.Cos(a) * r * 0.9f), 2.35f + Mathf.Sin(a) * r, 3.42f); }).ToArray(), q => 0.05f, 6);
            }, true, p => Lamp(p, V(0, 3f, 3.6f), Big.Hex("FFC060"), 11f, 7f)), dock, Vector3.zero);
            var waiting = Set(LogBoat(), Group("Waiting Log", dock, V(0, 1.72f, 0.1f), V(9f, 0, 0)), Vector3.zero);
            Watcher(dock, "Water", V(-2.9f, 0.05f, -0.4f), 50f, 1.25f);
            var game = Game<LogRide>(dock, "통나무 급류", V(2f, 0.4f, -0.6f), 3.2f, "통나무를 타고 강을 내려가며 도토리를 모아요.\n좌우로 움직여 바위를 피하고, 스페이스로 가로놓인 통나무를 뛰어넘어요.", "개", new[] { 15, 28, 40 }, Mat.Wood, Costs((Mat.Wood, 8)), Costs((Mat.Wood, 8), (Mat.Water, 6)), Costs((Mat.Pearl, 6), (Mat.Glow, 6)));
            game.before = waiting.gameObject;
            game.river = path.ToArray();
            game.log = Set(LogBoat(), Group("Riding Log", root, path[0]), Vector3.zero).parent;
            game.back = Group("Back", dock, V(2.2f, 0.4f, -2.4f));

            // 강에 놓이는 것들
            var acorn = Kit.Model("River Acorn", kit => { AcornShape(kit, 0.42f, "FFC83A", "B8781E", true); }, false);
            var rocks = Enumerable.Range(0, 2).Select(k => Kit.Model("River Rock " + k, kit => { kit.Use("rock").Spire(V(0, -2.4f, 0), 1.5f, 3.9f + k * 0.5f, 7, 31 + k, "6E6A66", "B8B4A4", 0.2f, V(0, k * 40f, 6f), new[] { 1f, 1f, 0.86f, 0.5f, 0f }); kit.Spire(V(0.9f, -2.2f, 0.4f), 0.8f, 2.9f, 6, 17 + k, "77726C", "A8B48A", 0.2f, V(0, 0, -10f)); kit.Use("glow#E8FBFF").Ring(V(0, 0.06f, 0), 1.55f, 0.07f, default, 26, 5, 0.5f); }, false)).ToArray();
            var beam = Kit.Model("River Beam", kit => { kit.Use("paint").Tube(new[] { V(-6.6f, 0.75f, 0.3f), V(0, 0.22f, 0), V(6.6f, 0.6f, -0.3f) }, q => 0.44f, 14, (u, v) => Color.Lerp(Kit.Hex("5E4A34"), Kit.Hex("8FA05A"), 0.5f + 0.5f * Mathf.Sin(u * 25f + v * 17f))); for (int i = 0; i < 6; i++) kit.Use("paint").Cap(V(-4.6f + i * 1.8f, 0.55f + Mathf.Abs(-4.6f + i * 1.8f) * 0.05f, 0.05f), 0.24f, 0.2f, i % 2 == 0 ? "CF3E32" : "E07F2E", "FFE9C8", "FFF6E2", 5, 0.17f, i, 0.12f); }, false);
            var things = new List<LogRide.Thing>();
            void Put(LogRide.Kind kind, float along, float side, float lift, GameObject model, float yaw = 0f)
            {
                var (at, way) = On(along); var right = Vector3.Cross(Vector3.up, way);
                var body = Set(model, Group(kind.ToString(), root, at + right * side + Vector3.up * lift, V(0, Quaternion.LookRotation(way).eulerAngles.y + yaw, 0)), Vector3.zero);
                if (kind == LogRide.Kind.Acorn) Wobble(body, 2.2f, default, V(0, 0.1f, 0), default, V(0, 90f, 0), along);
                things.Add(new LogRide.Thing { kind = kind, along = along, side = side, lift = lift, body = body.parent });
            }
            int n = 0;
            for (float d = 22f; d < all - 16f; d += 21f, n++)
            {
                int s = n % 2 == 0 ? 1 : -1;
                if (n % 4 == 0) { for (int i = 0; i < 6; i++) Put(LogRide.Kind.Acorn, d + i * 2.7f, s * 2.6f * Mathf.Sin(i * 0.62f), 1f, acorn); Put(LogRide.Kind.Rock, d + 7f, -s * 1.9f, 0f, rocks[0], n * 50f); }
                else if (n % 4 == 1) { Put(LogRide.Kind.Beam, d + 7f, 0f, 0f, beam, n * 7 % 16 - 8f); for (int i = 0; i < 5; i++) Put(LogRide.Kind.Acorn, d + 2.6f + i * 2.2f, 0.5f * s, 1f + 1.7f * Mathf.Sin((i + 0.5f) / 5f * Mathf.PI), acorn); }
                else if (n % 4 == 2) { foreach (int k in new[] { -1, 1 }) Put(LogRide.Kind.Rock, d + 6f, 2.9f * k + 0.4f * s, 0f, rocks[k > 0 ? 1 : 0], n * 30f + k * 60f); for (int i = 0; i < 5; i++) Put(LogRide.Kind.Acorn, d + 1f + i * 2.6f, 0.4f * s, 1f, acorn); }
                else { Put(LogRide.Kind.Rock, d + 5f, 0f, 0f, rocks[1], n * 40f); for (int i = 0; i < 5; i++) Put(LogRide.Kind.Acorn, d + i * 2.6f, 2.7f * s, 1f, acorn); }
            }
            game.things = things.ToArray();
            Debug.Log($"통나무 급류 {all:0}m, 도토리 {things.Count(q => q.kind == LogRide.Kind.Acorn)}개");
        }
    }
}
