using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 네 마을이 함께 쓰는 것: 초록 달팽이 주민, 종이 등. 버섯마을과 화덕마을에서 할 일도 여기서 놓는다
    static partial class BigMapBuilder
    {
        // ---------- 초록 달팽이 ----------

        // routes의 자리를 천천히 오가는 초록 달팽이를 한 마리씩 둔다. 자리는 town 기준이다
        static void Residents(Transform town, string[] lines, params Vector3[][] routes)
        {
            for (int i = 0; i < routes.Length; i++)
            {
                var route = routes[i];
                var t = Group("초록 달팽이 " + (i + 1), town, route[0], V(0, i * 137f, 0));
                var body = Group("Body", t);
                Set(M.Friend(i % 3 == 2 ? "Leaf" : "Nomal"), body, Vector3.zero, 1.2f + 0.16f * (i * 5 % 4));
                var snail = t.gameObject.AddComponent<Villager>();
                snail.stops = route;
                snail.body = body;
                snail.reach = 3f;
                snail.lines = Enumerable.Range(0, lines.Length).Select(k => lines[(k + i) % lines.Length]).ToArray();
            }
        }

        static Vector3[] Route(Func<float, float, Vector3> at, params (float x, float z)[] stops) => stops.Select(s => at(s.x, s.z)).ToArray();

        // ---------- 종이 등 ----------

        // 살마다 잘록한 둥근 종이 몸의 옆줄. v는 아래에서 위로 0~1
        static Vector2 PaperLine(float v, float r, float half, int ribs, float depth)
        {
            float b = Mathf.Lerp(-0.86f, 0.86f, v), round = Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(b), 2.5f), 0.55f);
            return Kit.P(r * 1.08f * round * (1f - depth * Mathf.Pow(Mathf.Abs(Mathf.Cos(v * ribs * Mathf.PI)), 5f)), b / 0.86f * half);
        }

        // 불이 든 종이. 가운데가 가장 밝고 살 자리는 어둡다
        static void PaperBody(Kit kit, Vector3 at, float r, float half, string glow, int ribs, int around, int fine)
        {
            Color heart = Color.Lerp(Kit.Hex(glow), Kit.Hex("FFFBEA"), 0.72f), rim = Kit.Hex(glow);
            kit.Use("lit#" + glow).Surface(around, ribs * fine, (u, v) => { var p = PaperLine(v, r, half, ribs, 0.075f); float a = u * Mathf.PI * 2f; return at + V(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x); },
                (u, v) => Color.Lerp(heart, rim, Mathf.Pow(Mathf.Abs(v - 0.44f) * 2f, 1.4f)) * (1f - 0.24f * Mathf.Pow(Mathf.Abs(Mathf.Cos(v * ribs * Mathf.PI)), 7f)));
        }

        // 매달린 종이 등: 끝이 말려 올라간 갓, 금테를 두른 둥근 종이 몸, 아래로 늘어진 술. 고리는 위로 r * 1.95에 있다
        static void PaperLamp(Kit kit, Vector3 at, string glow, string frame, float r)
        {
            bool small = r < 0.22f;
            int around = small ? 18 : 36, thin = small ? 6 : 12;
            float half = r * 1.26f;
            PaperBody(kit, at, r, half, glow, small ? 5 : 8, around, small ? 3 : 5);
            kit.Use("paint").Tint(frame).Lathe(at + V(0, half - r * 0.02f, 0), around, new[] { Kit.P(0, 0), Kit.P(r * 0.62f, r * 0.02f), Kit.P(r * 0.98f, -r * 0.03f), Kit.P(r * 1.08f, r * 0.07f), Kit.P(r * 0.74f, r * 0.14f), Kit.P(r * 0.4f, r * 0.32f), Kit.P(r * 0.14f, r * 0.5f), Kit.P(0, r * 0.53f) });
            kit.Lathe(at + V(0, -half, 0), around, new[] { Kit.P(0, -r * 0.2f), Kit.P(r * 0.32f, -r * 0.19f), Kit.P(r * 0.62f, -r * 0.05f), Kit.P(r * 0.68f, r * 0.03f), Kit.P(r * 0.6f, r * 0.08f), Kit.P(0, r * 0.08f) });
            kit.Tint("E9B949").Ring(at + V(0, half + r * 0.06f, 0), r * 1.05f, r * 0.045f, default, around, thin).Ring(at + V(0, -half + r * 0.02f, 0), r * 0.67f, r * 0.045f, default, around, thin);
            kit.Ring(at + V(0, half + r * 0.6f, 0), r * 0.1f, r * 0.035f, V(90, 0, 0), small ? 12 : 20, 6);
            // 술: 금빛 매듭 아래로 모인 실
            var knot = at + V(0, -half - r * 0.3f, 0);
            kit.Ball(knot, r * 0.13f, small ? 10 : 18, small ? 7 : 12);
            Color thread = Color.Lerp(Kit.Hex(glow), Kit.Hex("C8322E"), 0.7f);
            kit.Lathe(knot + V(0, -r * 0.78f, 0), small ? 10 : 20, new[] { Kit.P(0, 0), Kit.P(r * 0.17f, 0), Kit.P(r * 0.15f, r * 0.28f), Kit.P(r * 0.07f, r * 0.62f), Kit.P(r * 0.05f, r * 0.72f), Kit.P(0, r * 0.72f) }, (u, v) => thread * (Mathf.RoundToInt(u * 20f) % 2 == 0 ? 1.08f : 0.82f));
        }

        // 늪 길가의 등불: 이끼 낀 돌 위에서 휘어 나온 나뭇가지 끝에 종이 등이 매달려 있다
        static GameObject PaperPost() => Kit.Model("Lamp Post Swamp", kit =>
        {
            kit.Use("stone").Tint("6F7A70").Drum(V(0, -0.35f, 0), 0.38f, 0.58f, 32, 0.08f, 0.3f);
            kit.Use("wood").Tube(new[] { V(0, 0.1f, 0), V(0.05f, 0.9f, 0.02f), V(-0.04f, 1.8f, 0), V(0.02f, 2.6f, -0.01f), V(0.22f, 3.12f, 0), V(0.55f, 3.34f, 0), V(0.8f, 3.24f, 0), V(0.84f, 3.02f, 0) }, q => Mathf.Lerp(0.13f, 0.04f, q), 20, (u, v) => Color.Lerp(Kit.Hex("4C3A2A"), Kit.Hex("7E6244"), 0.5f + 0.5f * Mathf.Sin(u * 19f + v * 14f)));
            kit.Use("paint").Tint("E9B949").Ring(V(0.05f, 0.95f, 0.02f), 0.13f, 0.03f, default, 30, 8).Ring(V(0f, 2.45f, 0), 0.095f, 0.024f, default, 30, 8);
            for (int i = 0; i < 5; i++) { float a = i * 72f + 20f; kit.Use("paint").Tint("EBDCB0").Rod(Quaternion.Euler(0, a, 0) * V(0, 0.1f, 0.3f), Quaternion.Euler(0, a, 0) * V(0, 0.3f + 0.05f * (i % 3), 0.33f), 0.035f, 0.028f, 12); kit.Use("lit#FFC33E").Cap(Quaternion.Euler(0, a, 0) * V(0, 0.29f + 0.05f * (i % 3), 0.33f), 0.1f + 0.02f * (i % 2), 0.08f, "FFC33E", "FFE9A8", "FF8A36", 5, 0.16f, i + 2, 0.1f); }
            foreach (var (y, yaw) in new[] { (1.35f, 40f), (1.55f, 200f), (2.85f, 120f) }) kit.Within(V(0.01f, y, 0), V(-38f, yaw, 0), Vector3.one, () => Both(kit.Use("paint"), 10, 12, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * 0.11f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), 0.05f * v + x * x * 0.02f, 0.06f + v * 0.32f); }, (u, v) => Color.Lerp(Kit.Hex("4E8A3E"), Kit.Hex("A8DB6A"), v)));
            PaperLamp(kit, V(0.84f, 2.36f, 0), "FFC03A", "5E3C26", 0.34f);
        }, false, t => { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.center = V(0, 1.6f, 0); c.radius = 0.18f; c.height = 3.6f; Lamp(t, V(0.84f, 2.36f, 0), Big.Hex("FFC03A"), 11f, 5f); });

        // ---------- 버섯마을 ----------

        static void MeadowPlay(Transform meadow)
        {
            var town = Group("버섯마을", meadow, V(0, WorldLayout.Height(0f, 0f), 0));
            Vector3 At(float x, float z) => V(x, WorldLayout.Height(x, z) - town.position.y, z);
            Vector3 Plan(float x, float y) { var p = P(x, y); return At(p.x, p.y); }

            // 자리와 방향은 MushroomVillage의 게시판과 같다
            var board = Spot(town, 713.5f, 842.5f, 1.2f);
            Spot<NoticeBoard>(Group("게시판", town, board, V(0, Toward(board, Vector3.zero), 0)), "게시판", V(0, 0.3f, 1.7f), 2.9f);

            // 목장 여물통이 양배추 먹이통이다. 양배추가 있으면 통에 담겨 보인다
            var trough = Group("달팽이 먹이통", town, Spot(town, 727f, 849.4f, 1f));
            var feed = Spot<FeedTrough>(trough, "달팽이 먹이통", V(0, 0.3f, 0.9f), 3.3f);
            var full = Group("Cabbages", trough);
            var head = Kit.Model("Cabbage Head", CabbageShape);
            for (int i = 0; i < 4; i++) Set(head, full, V(-1.05f + i * 0.7f, 0.5f, 0.05f * (i % 2)), 0.8f, i * 80f);
            feed.filled = full.gameObject;

            Residents(town, new[]
            {
                "초록 달팽이: 촌장 집 옆 밭의 양배추가 다 자랐어요!", "초록 달팽이: 게시판에 새 일거리가 붙었던데, 보셨어요?", "초록 달팽이: 다친 달팽이는 쉼터에서 푹 재워 주세요.",
                "초록 달팽이: 잡화점에서 버섯 등을 샀어요. 밤에 아주 예뻐요.", "초록 달팽이: 늪의 뱃사공은 새총을 아주 잘 만든대요.", "초록 달팽이: 오늘도 이슬이 반짝반짝하네요."
            },
                Route(At, (14f, 1.2f), (20f, -1f), (24f, 1.3f)), Route(At, (-15f, -1.2f), (-20f, 1f), (-22.5f, -1.2f)), Route(At, (1f, -13f), (-1.2f, -19f), (1.2f, -23f)),
                Route(At, (-1f, 14f), (1.2f, 21f), (-1.2f, 25f)), Route(At, (31f, -1f), (37f, 1.2f), (34f, -1.3f)), Route(At, (-30f, 1f), (-37f, -1f)),
                Route(At, (1f, 33f), (-1.3f, 40f)), Route(At, (1.3f, -30f), (-1f, -35f)),
                Route(Plan, (667f, 795.6f), (674f, 795.6f), (682f, 795.6f)), Route(Plan, (738f, 857f), (743f, 858.5f)));
        }

        // ---------- 화덕마을 ----------

        static void FireTown(Transform fire)
        {
            var c = P(300f, 592f);
            var town = Group("화덕마을", fire, V(c.x, 0, c.y));
            Vector3 At(float x, float z, float reach) => V(x, WorldLayout.Lowest(new Vector2(c.x + x, c.y + z), reach), z);
            Vector3 On(float x, float z) => At(x, z, 0.3f);
            void Guest(Transform t, string friend, Vector3 at, float yaw, float scale = 1.35f) { var snail = Set(M.Friend(friend), Group("Friend", t, at, V(0, yaw, 0)), Vector3.zero, scale); Wobble(snail, 1.6f, V(0, 0, 1.2f), default, V(-0.012f, 0.022f, -0.012f), default, at.x + t.position.x); }

            // 큰 화덕이 촌장 집이다. 어느 마을에서나 촌장 집에는 왕관이 있다
            var forge = Group("큰 화덕", town, V(0, 16.5f, 43f), V(0, 180f, 0));
            Set(Kit.Model("Forge Crown", kit => Crown(kit, V(0, 10.55f, 5.9f), 1.05f, 1.7f)), forge, Vector3.zero);
            Set(ForgeDoor(), forge, V(8.4f, 0, 7.15f));
            Enter(forge, ForgeRoom(), V(8.4f, 0.4f, 10f));

            var spa = Group("온천", town, At(-56f, 18f, 3f));
            Spot<HotSpringBath>(spa, "온천", V(0, 0.3f, 0), 7.6f);
            Guest(spa, "Fire", V(-1.6f, 0.3f, 1.7f), 150f, 1.2f); Guest(spa, "Nomal", V(1.9f, 0.3f, 1.4f), 215f, 1.1f);

            Smithy(town, At);

            // 동쪽 큰길 노점 셋 가운데 가운데 것이 용암 공방이다
            var craft = Group("용암 공방", town, At(46f, 3.4f, 1.6f), V(0, 184f, 0));
            Guest(craft, "Volcano", V(0, 0.1f, -1.5f), 0f);
            Display(craft, "TinyVolcano", V(-2.45f, 0, 0.7f)); Display(craft, "ObsidianSnail", V(2.45f, 0, 0.7f), 0.85f, 20f);
            var goods = Spot<DecorShop>(craft, "용암 공방", V(0, 0.3f, 2.2f), 3.2f);
            goods.shelf = "용암 공방";
            goods.words = "용암으로 빚은 비바리움 장식이에요. 식혀 두었으니 뜨겁지 않답니다.";

            Residents(town, new[]
            {
                "초록 달팽이: 대장간에서 검은 날에 불이 흐르는 검을 봤어요!", "초록 달팽이: 온천에 몸을 담그면 껍데기까지 노곤해져요.", "초록 달팽이: 큰 화덕 촌장님이 일손을 찾고 계세요.",
                "초록 달팽이: 용암 고리 가까이 가면 뜨거워요. 다리로 건너세요.", "초록 달팽이: 용암 공방의 꼬마 화산, 정말 연기가 나는 것 같죠?"
            },
                Route(On, (9f, 0.5f), (8f, 4.5f), (9.5f, 3f)), Route(On, (-9f, 1f), (-8.5f, 5.5f)), Route(On, (0f, 8.5f), (3.5f, 8f), (-2.5f, 8.8f)), Route(On, (0.5f, -9.5f), (3.6f, -9f)),
                Route(On, (41f, -2f), (47f, -3f), (44f, -1f)), Route(On, (56f, -2f), (50.5f, -3f)), Route(On, (-41f, -2f), (-47f, -3f), (-52f, -1.6f)), Route(On, (6.5f, 29f), (9f, 28f)));
        }

        // 돌 아궁이 위로 좁아지는 갓과 굴뚝
        static void Furnace(Kit kit)
        {
            kit.Use("stone").Tint("3B313A").Box(V(0, 0f, 0), V(2.9f, 1f, 2.4f), default, 0.1f);
            for (int row = 0; row < 2; row++) for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) kit.Use("paint").Block(V(-0.98f + i * 0.65f + (row % 2) * 0.08f, 0.68f + row * 0.36f, 0.9f * s), V(0.6f, 0.34f, 0.5f), new[] { "887680", "6A5B63", "77676F" }[(i + row) % 3], i * 3 + row + s);
            foreach (int s in new[] { -1, 1 }) for (int row = 0; row < 2; row++) for (int i = 0; i < 2; i++) kit.Use("paint").Block(V(1.12f * s, 0.68f + row * 0.36f, -0.3f + i * 0.6f), V(0.5f, 0.34f, 0.56f), new[] { "6A5B63", "887680" }[(i + row) % 2], i * 5 + row * 2 + s + 9);
            kit.Use("bright#FF5A1E").Ball(V(0, 0.98f, 0), V(0.92f, 0.2f, 0.62f), default, 32, 14);
            for (int i = 0; i < 14; i++) { float a = i * 137.5f, r = 0.2f + 0.045f * i; kit.Use(i % 3 == 0 ? "bright#FFB54A" : "paint").Tint(i % 3 == 0 ? "FFFFFF" : "2A2228").Ball(Quaternion.Euler(0, a, 0) * V(0, 1.12f, r * 0.8f), V(0.14f, 0.1f, 0.12f), V(i * 31f, i * 47f, 0), 16, 10); }
            kit.Fire(V(0, 1.12f, 0), 0.75f, 7);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Use("paint").Tint("3A2C34").Rod(V(1.15f * s, 1.2f, 0.95f * e), V(1.1f * s, 2.75f, 0.9f * e), 0.07f, 0.07f, 18);
            kit.Use("paint").Lathe(V(0, 2.65f, 0), 40, new[] { Kit.P(1.62f, 0), Kit.P(1.66f, 0.1f), Kit.P(1.3f, 0.5f), Kit.P(0.72f, 1.05f), Kit.P(0.44f, 1.5f), Kit.P(0.4f, 2.9f), Kit.P(0.5f, 2.98f), Kit.P(0.48f, 3.14f), Kit.P(0.34f, 3.14f), Kit.P(0.32f, 2.6f) }, (u, v) => Color.Lerp(Kit.Hex("8E5A3C"), Kit.Hex("C98A3C"), 0.5f + 0.5f * Mathf.Sin(u * 25f)) * Mathf.Lerp(1f, 0.72f, v));
            kit.Tint("5FA394").Ring(V(0, 2.72f, 0), 1.64f, 0.06f, default, 48, 10).Ring(V(0, 4.2f, 0), 0.45f, 0.05f, default, 36, 10);
        }

        static void Bellows(Kit kit)
        {
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("6E472D").Rod(V(0.36f * s, 0, -0.1f), V(0.3f * s, 0.95f, -0.1f), 0.06f, 0.05f, 16);
            kit.Use("paint").Surface(36, 16, (u, v) => { float a = u * Mathf.PI * 2f, w = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 0.9f, v)) * 0.42f; return V(Mathf.Cos(a) * w, 1.02f + Mathf.Sin(a) * (0.12f + 0.2f * (1f - v)) * (1f + 0.12f * Mathf.Cos(u * 63f)), -0.62f + v * 1.1f); }, (u, v) => Kit.Hex("8E4A3A") * (0.86f + 0.14f * Mathf.Cos(u * 63f)));
            kit.Use("paint").Tint("C98A3C").Rod(V(0, 1.02f, 0.42f), V(0, 1f, 0.95f), 0.09f, 0.05f, 18);
            kit.Use("wood").Tint("8D6244").Rod(V(0, 1.24f, -0.5f), V(0, 1.42f, -1.1f), 0.045f, 0.04f, 14);
        }

        // 모루: 나무 그루 위, 뿔이 한쪽으로 뻗는다
        static void Anvil(Kit kit)
        {
            kit.Use("wood").Tint("7A5238").Lathe(V(0, -0.2f, 0), 32, new[] { Kit.P(0, 0), Kit.P(0.56f, 0), Kit.P(0.47f, 0.25f), Kit.P(0.44f, 0.72f), Kit.P(0.42f, 0.76f), Kit.P(0, 0.76f) }).Tint("C79A68").Drum(V(0, 0.55f, 0), 0.39f, 0.02f, 32, 0.005f);
            kit.Use("paint").Tint("4E4A5A").Box(V(0, 0.65f, 0), V(0.66f, 0.18f, 0.44f), default, 0.05f).Lathe(V(0, 0.72f, 0), 28, new[] { Kit.P(0.26f, 0), Kit.P(0.16f, 0.1f), Kit.P(0.15f, 0.18f), Kit.P(0.24f, 0.28f) }).Box(V(-0.06f, 1.09f, 0), V(0.86f, 0.24f, 0.38f), default, 0.045f);
            kit.Tint("5E5A6C").Tube(new[] { V(0.32f, 1.1f, 0), V(0.56f, 1.12f, 0), V(0.86f, 1.19f, 0) }, q => Mathf.Lerp(0.13f, 0.02f, q), 24);
            kit.Tint("8C8AA0").Box(V(-0.06f, 1.215f, 0), V(0.8f, 0.02f, 0.33f), default, 0.008f);
            // 두드리다 만 붉은 칼날과 망치
            kit.Use("bright#FF7A2A").Box(V(-0.12f, 1.245f, 0.03f), V(0.95f, 0.035f, 0.1f), V(0, 12, 0), 0.014f);
            kit.Use("wood").Tint("A87A50").Rod(V(0.16f, 1.28f, -0.1f), V(0.5f, 1.31f, -0.46f), 0.026f, 0.03f, 14).Use("paint").Tint("6E6A7C").Box(V(0.13f, 1.31f, -0.07f), V(0.13f, 0.14f, 0.27f), V(0, 43, 0), 0.03f);
        }

        // 파수꾼 집 앞마당이 대장간이다: 화덕과 풀무, 모루, 담금질 통, 검 걸이, 돌에 꽂힌 커다란 검
        static void Smithy(Transform town, Func<float, float, float, Vector3> at)
        {
            // 자리와 방향은 FireVillage의 House Guard와 같다
            float x = 34.2f * Mathf.Cos(-159f * Mathf.Deg2Rad), z = 34.2f * Mathf.Sin(-159f * Mathf.Deg2Rad);
            var yard = Group("대장간", town, at(x, z, 2.8f), V(0, Toward(V(x, 0, z), Vector3.zero), 0));
            Set(Kit.Model("Smithy Yard", kit =>
            {
                kit.Within(V(5.7f, 0, 3.4f), 0f, () => Furnace(kit));
                kit.Within(V(3.75f, 0, 4.1f), 90f, () => Bellows(kit));
                kit.Within(V(1.7f, 0, 6.1f), 18f, () => Anvil(kit));
                Barrel(kit, V(3.35f, 0, 6.2f), 0.52f, 0.95f, "7A5A48");
                kit.Use("water#4FB7E0").Drum(V(3.35f, 0.82f, 6.2f), 0.45f, 0.06f, 32, 0.01f);
                // 검 걸이
                kit.Within(V(-2.3f, 0, 6.3f), -14f, () =>
                {
                    foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("6E472D").Rod(V(0.95f * s, -0.1f, 0), V(0.95f * s, 1.5f, 0), 0.075f, 0.06f, 18).Use("paint").Tint("C98A3C").Ball(V(0.95f * s, 1.54f, 0), 0.09f, 20, 14);
                    foreach (float y in new[] { 0.32f, 1.22f }) kit.Use("wood").Tint("8D6244").Beam(V(-1f, y, 0), V(1f, y, 0), 0.1f, 0.12f, 0.03f);
                    foreach (float sx in new[] { -0.55f, 0.05f, 0.6f }) kit.Within(V(sx, 1.78f, 0.14f), V(4f, 0, 180f), Vector3.one * 0.82f, () => SwordShape(kit));
                });
                // 돌에 꽂힌 커다란 검: 멀리서도 대장간인 줄 안다
                kit.Use("paint").Rock(V(-5.4f, 0.1f, 4.6f), V(1.25f, 0.85f, 1.1f), "3A2F38", "8A7680", 14, default, 0.14f, null, 40, 26).Rock(V(-4.4f, 0f, 5.3f), V(0.55f, 0.42f, 0.5f), "3A2F38", "7A6872", 22, default, 0.14f, null, 34, 20);
                kit.Within(V(-5.4f, 5.6f, 4.6f), V(0, 24f, 176f), Vector3.one * 2.7f, () => SwordShape(kit));
            }, true, t =>
            {
                Smoke(t, V(5.7f, 6f, 3.4f), 1.7f, Kit.Hex("A297A8").Alpha(0.4f), 2.4f, 1.3f, V(0.3f, 0.2f, 0.3f));
                Sparks(t, V(5.7f, 1.6f, 3.4f), V(1.2f, 0.5f, 0.9f), Palette.Fire, 7f, 0.09f, 1.2f, 2.2f);
                Lamp(t, V(5.2f, 1.7f, 4.9f), Big.Hex("FF8A2E"), 10f, 7f);
            }), yard, Vector3.zero);
            Enter(yard, SmithyRoom(), V(0, 0.3f, 5.3f), 2.9f);
        }
    }
}
