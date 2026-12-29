using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 산호 군도에서 할 일: 번갈아 여는 진주조개와 고리의 큰 조개, 바다나비 여울, 물속 고리
    static partial class BigMapBuilder
    {
        static void CoralPlay(Transform coral)
        {
            GiantClam();
            ClamRing(coral); ButterflyShoal(coral); RingRoad(coral);
        }

        // ---------- 진주조개 ----------

        const float ClamHinge = -1.15f, ClamHeight = 0.62f;

        static Vector3 Valve(float u, float v, float lift, float inset)
        {
            float a = Mathf.Lerp(-86f, 86f, u) * Mathf.Deg2Rad, r = 2f * v, wave = v * v * (0.2f * Mathf.Cos(u * Mathf.PI * 12f));
            // 가장자리가 한 평면에 놓여서 위아래 껍데기가 딱 맞물린다
            return V(Mathf.Sin(a) * (r + wave * 0.4f), lift * ((lift > 0f ? 1.05f : 0.75f) * Mathf.Pow(Mathf.Sin(v * Mathf.PI * 0.999f), 0.85f) * Mathf.Pow(Mathf.Cos(a), 0.45f) - inset) + wave * 0.5f, Mathf.Cos(a) * (r + wave));
        }

        static void HalfClam(Kit kit, int s)
        {
            kit.Use("shell").Surface(48, 14, (u, v) => Valve(u, v, s, 0f), (u, v) => Color.Lerp(Kit.Hex("9C8FC0"), Kit.Hex("F2DCEB"), v) * (Mathf.Cos(u * Mathf.PI * 12f) > 0f ? 1f : 0.86f), false, false, s);
            kit.Surface(48, 14, (u, v) => Valve(u, v, s, 0.07f), (u, v) => Color.Lerp(Kit.Hex("FFE8F2"), Kit.Hex("FF9FC4"), v * v), false, false, -s);
            // 껍데기 테두리
            kit.Use("paint").Tint("FFD3E4").Tube(Enumerable.Range(0, 49).Select(i => Valve(i / 48f, 1f, s, 0.035f)).ToArray(), q => 0.055f, 6);
        }

        static GameObject ClamLid() => Kit.Model("Giant Clam Lid", kit => HalfClam(kit, 1), false);

        static GameObject ClamShell() => Kit.Model("Giant Clam Shell", kit =>
        {
            kit.Within(V(0, ClamHeight, ClamHinge), V(PearlClam.Shut, 0, 0), Vector3.one, () => HalfClam(kit, -1));
            // 껍데기를 채운 속살. 비탈이나 물가에 놓여도 속으로 모래와 물이 비치지 않는다
            kit.Within(V(0, ClamHeight, ClamHinge), V(PearlClam.Shut, 0, 0), Vector3.one, () => Both(kit.Use("paint"), 40, 8, (u, v) =>
            {
                float a = Mathf.Lerp(-86f, 86f, u) * Mathf.Deg2Rad, r = 1.9f * v;
                return V(Mathf.Sin(a) * r, -0.15f + 0.04f * Mathf.Cos(u * Mathf.PI * 24f) * v * v, Mathf.Cos(a) * r);
            }, (u, v) => Color.Lerp(Kit.Hex("F27AA6"), Kit.Hex("C9417F"), v * v)));
        });

        static GameObject ClamPearlModel() => Kit.Model("Giant Clam Pearl", kit => kit.Use("glow#FFF3F6").Ball(Vector3.zero, 0.44f, 20, 12).Use("paint").Tint("FFFFFF").Ball(V(-0.15f, 0.19f, 0.33f), V(0.1f, 0.07f, 0.04f), V(-28f, -24f, 0), 8, 5), false, p => Lamp(p, V(0, 0.7f, 0.5f), Big.Hex("FFDDEB"), 7f, 4f));

        static Transform Lid(Transform t)
        {
            var lid = Group("Lid", t, V(0, ClamHeight, ClamHinge), V(PearlClam.Shut, 0, 0));
            Set(ClamLid(), lid, Vector3.zero);
            return lid;
        }

        // 씬에 놓인 진주조개 열두 개가 함께 쓰는 프리팹
        static GameObject GiantClam()
        {
            GameObject shell = ClamShell(), pearl = ClamPearlModel();
            ClamLid();
            return Big.Prefab("Giant Clam", t =>
            {
                Set(shell, t, Vector3.zero);
                var clam = t.gameObject.AddComponent<PearlClam>();
                clam.lid = Lid(t);
                var at = Group("Pearl", t, V(0, 0.68f, 0));
                Set(pearl, at, Vector3.zero);
                clam.pearl = at.gameObject.AddComponent<ClamPearl>();
                clam.pearl.kind = LandmarkKind.Door;
                clam.pearl.title = "진주조개";
                clam.pearl.point = at;
                clam.pearl.reach = 4f;
                clam.pearl.onMap = false;
                clam.pearl.clam = clam;
            });
        }

        // 고리 가운데의 큰 조개: 둘레 조개 넷을 비우면 열린다
        static void ClamRing(Transform coral)
        {
            var t = Group("큰 진주조개", coral, WorldLayout.OnGround(new Vector2(258f, 407f)) + V(0, -0.1f, 0), V(0, 30f, 0));
            t.localScale = Vector3.one * 2.1f;
            Set(ClamShell(), t, Vector3.zero);
            var ring = t.gameObject.AddComponent<PearlRing>();
            ring.lid = Lid(t);
            var at = Group("Gift", t, V(0, 0.68f, 0));
            ring.gift = at.gameObject.AddComponent<Treasure>();
            ring.gift.kind = LandmarkKind.Chest;
            ring.gift.title = ring.gift.key = "큰 진주조개";
            ring.gift.words = "E 큰 진주 꺼내기";
            ring.gift.point = Group("Step", at, V(0, -0.4f, 1.4f));
            ring.gift.reach = 4f;
            ring.gift.gifts = Costs((Mat.Pearl, 8), (Mat.Glow, 5));
            ring.gift.strongNets = 2;
            ring.gift.before = Set(ClamPearlModel(), at, Vector3.zero).gameObject;
        }

        // ---------- 바다나비 여울 ----------

        static GameObject HopperBody() => Kit.Model("Hopper Body", kit =>
        {
            // 밟는 등: 납작한 고둥 껍데기
            kit.Use("shell").Lathe(Vector3.zero, 36, new[] { Kit.P(0, -0.5f), Kit.P(0.7f, -0.42f), Kit.P(1.15f, -0.12f), Kit.P(1.3f, 0.12f), Kit.P(1.18f, 0.3f), Kit.P(0.7f, 0.38f), Kit.P(0, 0.4f) }, (u, v) => Color.Lerp(Kit.Hex("8E7BE0"), Kit.Hex("FFE9F6"), Mathf.Clamp01(v * 1.5f)) * (Mathf.RoundToInt(u * 36f) % 4 == 0 ? 0.9f : 1f));
            kit.Within(V(0, 0.42f, 0), V(-90f, 0, 0), Vector3.one, () => SpiralIcon(kit, "FF7FB2", 0.85f, 2.4f));
            kit.Use("glow#FFE08A").Ring(V(0, 0.2f, 0), 1.3f, 0.06f, default, 40, 7);
            // 머리
            kit.Use("paint").Tint("FFC9DE").Ball(V(0, 0.05f, 1.45f), V(0.52f, 0.46f, 0.6f), default, 18, 11);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint("FFC9DE").Tube(new[] { V(0.22f * s, 0.4f, 1.6f), V(0.3f * s, 0.75f, 1.75f), V(0.42f * s, 0.98f, 1.78f) }, q => 0.07f - 0.02f * q, 8).Tint("FFFFFF").Ball(V(0.42f * s, 1.04f, 1.8f), 0.16f, 12, 8).Tint("2A2238").Ball(V(0.43f * s, 1.06f, 1.92f), 0.09f, 10, 7);
                kit.Tint("FF8FB4").Ball(V(0.34f * s, 0f, 1.88f), V(0.1f, 0.07f, 0.05f), default, 8, 5);
            }
            // 하늘거리는 꼬리
            foreach (int s in new[] { -1, 0, 1 }) Both(kit.Use("paint"), 5, 10, (u, v) => V(s * (0.3f + 0.35f * v) + (u - 0.5f) * 0.4f * (1f - 0.7f * v), -0.1f + 0.12f * Mathf.Sin(v * 6f + s), -1.1f - v * 1.4f), (u, v) => Color.Lerp(Kit.Hex("FFB3D6"), Kit.Hex("8FE6FF"), v));
        }, false);

        static GameObject HopperWing(int s) => Kit.Model(s > 0 ? "Hopper Wing Left" : "Hopper Wing Right", kit =>
        {
            Vector3 Leaf(float u, float v)
            {
                float x = v * 2.9f, wide = 1.05f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 0.94f, v)), 0.7f);
                return V(x * s, 0.3f * Mathf.Sin(v * 2.4f) + 0.07f * Mathf.Sin(u * 9.4f) * v, (u - 0.42f) * 2f * wide + v * 0.35f);
            }
            Both(kit.Use("paint"), 14, 16, Leaf, (u, v) => Color.Lerp(Color.Lerp(Kit.Hex("F0529C"), Kit.Hex("3FA9F0"), v * 1.2f), Kit.Hex("FFFFFF"), Mathf.Abs(u - 0.5f) > 0.4f || v > 0.93f ? 0.75f : 0f));
            foreach (float u in new[] { 0.22f, 0.5f, 0.78f }) kit.Use("glow#D9F7FF").Tube(Enumerable.Range(0, 13).Select(i => { float v = i / 12f * 0.86f; return Leaf(Mathf.Lerp(0.45f, u, v), v) + V(0, 0.03f, 0); }).ToArray(), q => 0.035f * (1f - 0.6f * q), 5);
        }, false);

        static void ButterflyShoal(Transform coral)
        {
            var shoal = Group("바다나비 여울", coral);
            GameObject body = HopperBody(), left = HopperWing(1), right = HopperWing(-1);
            Vector2 from = new Vector2(197.5f, 514f), to = new Vector2(166.5f, 569f), side = Vector2.Perpendicular((to - from).normalized);
            const int count = 11;
            Vector2 At(float i) { float q = i / (count - 1f); return Vector2.Lerp(from, to, q) + side * (Mathf.Sin(q * Mathf.PI * 2f) * 3.2f); }
            for (int i = 0; i < count; i++)
            {
                Vector2 p = At(i), way = At(i + 0.5f) - At(i - 0.5f);
                var t = Group("바다나비 " + (i + 1), shoal, V(p.x, WorldLayout.WaterLevel + 0.75f, p.y), V(0, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0));
                var hop = t.gameObject.AddComponent<WaterHopper>();
                hop.body = Group("Body", t);
                Set(body, hop.body, Vector3.zero);
                hop.wings = new[] { (left, 1), (right, -1) }.Select(w => { var wing = Group("Wing", hop.body, V(1f * w.Item2, 0.12f, 0.1f)); Set(w.Item1, wing, Vector3.zero); return wing; }).ToArray();
                hop.top = 0.4f;
            }
            Reward(coral, "서쪽 섬 보물", new Vector2(136.5f, 579f), 115f, Costs((Mat.Pearl, 5), (Mat.Honey, 6)), 3);
        }

        static void Reward(Transform parent, string title, Vector2 at, float yaw, TownPlace.Cost[] gifts, int nets)
        {
            var chest = Group(title, parent, WorldLayout.OnGround(at), V(0, yaw, 0));
            var gift = chest.gameObject.AddComponent<Treasure>();
            gift.kind = LandmarkKind.Chest;
            gift.title = gift.key = title;
            gift.point = Group("Step", chest, V(0, 0, 1.6f));
            gift.reach = 2.6f;
            gift.gifts = gifts;
            gift.strongNets = nets;
            gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
            gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
            gift.after.SetActive(false);
            Box(chest, V(0, 0.6f, 0), V(1.8f, 1.5f, 1.4f));
        }

        // ---------- 물속 고리 ----------

        static readonly Vector2[] RingLine = { new Vector2(265, 602), new Vector2(246, 594), new Vector2(224, 590), new Vector2(203, 595), new Vector2(184, 607), new Vector2(172, 625), new Vector2(180, 645), new Vector2(202, 655), new Vector2(226, 656), new Vector2(244, 648) };

        static void SwimHost(SwimRings run) => Host(run.transform, "Water", "물속 고리 헤엄", On(276f, 576f), 60f,
            "부표 아래 첫 고리부터 물속 고리를 차례로 지나가요.\n고리를 지나면 헤엄이 빨라지고 숨이 차요. 가장 빠른 기록에 도전해 보세요.", run.Begin);

        static void RingRoad(Transform coral)
        {
            var hoop = Kit.Model("Swim Ring", kit =>
            {
                kit.Use("paint").Tint("FF8FA8").Ring(Vector3.zero, 1.8f, 0.19f, V(90f, 0, 0), 48, 12);
                for (int i = 0; i < 12; i++)
                {
                    var o = Quaternion.Euler(0, 0, i * 30f) * V(0, 1.8f, 0);
                    if (i % 3 == 0) kit.Within(o, V(0, 0, i * 30f), Vector3.one, () => { foreach (float z in new[] { -0.2f, 0.2f }) for (int k = 0; k < 5; k++) kit.Use("paint").Tint("FFC95E").Rod(V(0, 0, z), Quaternion.Euler(0, 0, k * 72f) * V(0, 0.5f, 0) + V(0, 0, z * 0.8f), 0.15f, 0.06f, 7); });
                    else kit.Use("shell").Tint(i % 3 == 1 ? "FFF1EC" : "BDEBFF").Ball(o, 0.27f, 12, 8);
                }
            }, false);
            var glow = Kit.Model("Swim Ring Light", kit =>
            {
                kit.Use("bright#FFD35C").Ring(Vector3.zero, 1.52f, 0.1f, V(90f, 0, 0), 44, 8);
            }, false, p => Lamp(p, Vector3.zero, Big.Hex("FFE08A"), 9f, 6f));
            var road = Group("물속 고리", coral);
            var run = road.gameObject.AddComponent<SwimRings>();
            run.rings = new Transform[RingLine.Length];
            run.lights = new GameObject[RingLine.Length];
            for (int i = 0; i < RingLine.Length; i++)
            {
                Vector2 p = RingLine[i], way = RingLine[Mathf.Min(i + 1, RingLine.Length - 1)] - RingLine[Mathf.Max(i - 1, 0)];
                float bed = WorldLayout.Lowest(p, 1f);
                if (bed > -3.4f) Debug.LogError($"물속 고리 {i + 1}번 자리가 너무 얕습니다: {bed}");
                var t = Group("고리 " + (i + 1), road, V(p.x, Mathf.Clamp(bed + 2.1f, -3.3f, -2.5f), p.y), V(0, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0));
                Set(hoop, t, Vector3.zero);
                run.rings[i] = t;
                run.lights[i] = Set(glow, t, Vector3.zero).gameObject;
                t.gameObject.AddComponent<AirSpot>().radius = 3.2f;
                Sparks(t, V(0, 1f, 0), V(2.6f, 1.5f, 0.6f), Kit.Hex("DFFBFF"), 2f, 0.16f, 0.6f, 2.2f);
            }

            // 첫 고리 위에 떠 있는 부표: 물 밖에서도 어디서 시작하는지 보인다
            var buoy = Kit.Model("Swim Ring Buoy", kit =>
            {
                kit.Use("paint").Lathe(V(0, -0.5f, 0), 30, new[] { Kit.P(0, 0), Kit.P(0.7f, 0.05f), Kit.P(1f, 0.5f), Kit.P(0.85f, 0.95f), Kit.P(0.3f, 1.25f), Kit.P(0, 1.3f) }, (u, v) => Kit.Hex(Mathf.FloorToInt(u * 8f) % 2 == 0 ? "FF6F7F" : "FFF6E8"));
                kit.Tint("FFF6E8").Rod(V(0, 0.7f, 0), V(0, 1.5f, 0), 0.08f, 0.08f, 8);
                kit.Tint("FF8FA8").Ring(V(0, 2.5f, 0), 0.95f, 0.13f, V(90f, 0, 0), 36, 9);
                kit.Use("bright#FFE08A").Ring(V(0, 2.5f, 0), 0.78f, 0.05f, V(90f, 0, 0), 32, 7).Tube(new[] { V(-0.32f, 2.62f, 0), V(0, 2.26f, 0), V(0.32f, 2.62f, 0) }, q => 0.07f, 7);
            }, false, p => Lamp(p, V(0, 2.5f, 0.4f), Big.Hex("FFE08A"), 7f, 4f));
            var float0 = Set(buoy, Group("부표", coral, V(RingLine[0].x + 1.4f, WorldLayout.WaterLevel, RingLine[0].y + 2.6f), V(0, 215f, 0)), Vector3.zero, 1.15f);
            Wobble(float0, 0.9f, V(3f, 0, 4f), V(0, 0.1f, 0));
            run.buoy = float0.parent.gameObject;
            SwimHost(run);
        }
    }
}
