using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 안개 늪에서 할 일: 등불마을, 물에 잠긴 사당, 꺼진 등불 셋, 등불 길, 자국 쫓는 민달팽이
    static partial class BigMapBuilder
    {
        static readonly (string title, float x, float z)[] DeadLamps = { ("어두운 숲 등불", -22f, -330f), ("웅덩이 사이 등불", -252f, -303f), ("북쪽 늪 등불", -185f, -120f) };

        static void SwampPlay(Transform swamp)
        {
            var shrine = SunkenShrine(swamp);
            shrine.lamps = DeadLamps.Select(q => DeadLamp(swamp, shrine, q.title, q.x, q.z)).ToArray();
            LanternTown(swamp);
            LampRoad(swamp);
            TrailSlugs(swamp);
            Rain(swamp);
            HeldLantern(swamp);
        }

        // 늪 등불을 받으면 옆에서 따라다니는 등
        static void HeldLantern(Transform swamp)
        {
            var held = Group("늪 등불", swamp).gameObject.AddComponent<SwampLantern>();
            held.lantern = Set(Kit.Model("Swamp Lantern", kit =>
            {
                PaperLamp(kit, V(0, 0, 0), "FFC03A", "5E3C26", 0.22f);
            }, false, t => Lamp(t, V(0, 0.1f, 0), Big.Hex("FFC060"), 15f, 7f)), held.transform, Vector3.zero);
            held.lantern.gameObject.SetActive(false);
        }

        // ---------- 비 ----------

        static void Rain(Transform swamp)
        {
            var rain = Group("비", swamp).gameObject.AddComponent<RegionRain>();
            ParticleSystem Make(string name, int most, float life, Material skin)
            {
                var ps = Group(name, rain.transform).gameObject.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.startLifetime = life;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = most;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = skin;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return ps;
            }
            // 빗줄기
            var drops = Make("빗줄기", 2300, 1.1f, Big.Glow("RainDrop", 5, 1.1f, Color.white));
            var fall = drops.main;
            fall.playOnAwake = true;
            fall.startSpeed = 0f;
            fall.startSize = new ParticleSystem.MinMaxCurve(0.034f, 0.07f);
            fall.startColor = Kit.Hex("DDEBF0").Alpha(0.55f);
            var area = drops.shape;
            area.shapeType = ParticleSystemShapeType.Box;
            area.position = V(0, 12f, 0);
            area.scale = V(32f, 5f, 32f);
            var way = drops.velocityOverLifetime;
            way.enabled = true;
            way.space = ParticleSystemSimulationSpace.World;
            way.x = 1.6f;
            way.y = -21f;
            way.z = 0.7f;
            var thin = drops.GetComponent<ParticleSystemRenderer>();
            thin.renderMode = ParticleSystemRenderMode.Stretch;
            thin.velocityScale = 0.06f;
            thin.lengthScale = 1f;
            // 바닥에 번지는 물방울 고리
            var rings = Make("물방울", 160, 0.45f, Big.Glow("RainRing", 1, 1.2f, Color.white));
            var ring = rings.main;
            ring.playOnAwake = false;
            ring.startSpeed = 0f;
            ring.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            ring.startColor = Kit.Hex("DCEFF2").Alpha(0.6f);
            var none = rings.emission;
            none.enabled = false;
            var flat = rings.shape;
            flat.enabled = false;
            var grow = rings.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
            var fade = rings.colorOverLifetime;
            fade.enabled = true;
            var tone = new Gradient();
            tone.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = tone;
            rings.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rain.drops = drops;
            rain.rings = rings;
        }

        // ---------- 등불마을 ----------

        // 뱃사공의 배가 닿는 버섯마을 쪽 강가
        static CurrentStop.Goal ToMeadow() => new CurrentStop.Goal { name = "버섯마을 강가 나루", help = "이슬 초원. 처음 마을 바로 옆이에요", at = WorldLayout.OnGround(new Vector2(-45.5f, -41f)) + V(0, 0.2f, 0), yaw = 90f };

        static void LanternTown(Transform swamp)
        {
            const float deck = 1.46f;
            var c = P(618, 1064);
            var town = Group("등불마을", swamp, V(c.x, 0, c.y));
            Vector3 World(float x, float y) { var p = P(x, y); return V(p.x, deck, p.y); }
            // 집을 놓은 자리와 방향은 LanternVillage와 같다
            Transform House(string title, float hx, float hy, float fx, float fy) => Group(title, town, town.InverseTransformPoint(World(hx, hy)), V(0, Toward(World(hx, hy), World(fx, fy)), 0));
            void Guest(Transform t, string friend, Vector3 at, float yaw, float scale = 1.2f) { var snail = Set(M.Friend(friend), Group("Friend", t, at, V(0, yaw, 0)), Vector3.zero, scale); Wobble(snail, 1.6f, V(0, 0, 1.2f), default, V(-0.012f, 0.022f, -0.012f), default, t.position.x + t.position.z); }
            Vector3 door = V(-1.35f, 0.3f, 3.1f);

            var chief = House("촌장 집", 586.6f, 1080.2f, 590.2f, 1073f);
            Enter(chief, SwampChiefRoom(), door);

            var lantern = House("등불 가게", 593.5f, 1057.6f, 600.6f, 1066.8f);
            Display(lantern, "PaperStand", V(-2.5f, 0, 2.9f)); Display(lantern, "LotusLamp", V(2.5f, 0, 2.9f), 0.9f);
            Enter(lantern, LanternRoom(), door);

            var rest = House("머드 쉼터", 648.6f, 1076.2f, 646.4f, 1084.4f);
            Set(MudTub(), rest, V(2.75f, 0, 2.95f));
            Enter(rest, MudRestRoom(), door);

            var boat = House("뱃사공", 634.6f, 1092.6f, 632.6f, 1084.2f);

            // 노점은 서쪽 길로 들어오는 어귀에 있다
            var at = Spot(town, 577f, 1063.6f, 1.4f);
            var stall = Group("늪 노점", town, at, V(0, Toward(at, Spot(town, 577.6f, 1068f, 0.1f)), 0));
            Set(SwampStand(), stall, Vector3.zero);
            Guest(stall, "Nomal", V(0, 0.1f, -1.5f), 0f, 1.35f);
            var goods = Spot<Trader>(stall, "늪 노점", V(0, 0.3f, 2.2f), 3f);
            goods.words = "늪에서 자란 것들이에요. 비바리움에 놓으면 달팽이가 좋아해요.";
            goods.offers = new[]
            {
                new Trader.Offer { prop = Ornament("Mushroom"), costs = Costs((Mat.Soil, 5)) },
                new Trader.Offer { prop = Ornament("Lily"), costs = Costs((Mat.Water, 4), (Mat.Fiber, 1)) },
                new Trader.Offer { prop = Ornament("Willow"), costs = Costs((Mat.Wood, 5), (Mat.Fiber, 3)) },
                new Trader.Offer { mat = Mat.Glow, count = 1, costs = Costs((Mat.Honey, 2), (Mat.Stone, 3)) }
            };

            // 배: 등불마을 ↔ 버섯마을
            var dock = Group("강가 나루", swamp, V(-51.5f, 0.55f, -41f), V(0, -90, 0));
            Set(Kit.Model("Ferry Pier", kit =>
            {
                for (int i = 0; i < 13; i++) kit.Use("wood").Tint(i % 2 == 0 ? "B98A5E" : "A77B52").Box(V(0, 0, -4.4f + i * 0.5f), V(2.5f, 0.16f, 0.47f), V(0, (i * 7 % 5 - 2) * 0.5f, 0), 0.03f);
                foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { -2.4f, 0f, 1.7f }) kit.Tint("7A5638").Rod(V(1.15f * s, -3.4f, z), V(1.15f * s, z > 1f ? 1.1f : 0.3f, z), 0.13f, 0.11f, 9); kit.Tint("8D6244").Beam(V(1.05f * s, -0.14f, -4.4f), V(1.05f * s, -0.14f, 1.8f), 0.14f, 0.14f); }
            }, true), dock, Vector3.zero);
            Set(DockGate(), dock, V(0, 0, -3.7f));
            var hull = Group("Boat", dock, V(2.4f, WorldLayout.WaterLevel - 0.5f, 0.6f));
            Set(Rowboat("Boat Swamp A", "7C5B3C", "5E4630", false), hull, Vector3.zero, 0.85f, 4f);
            Wobble(hull, 0.6f, V(1.4f, 0f, 1.8f), V(0f, 0.04f, 0f));
            Guest(dock, "Water", V(-0.7f, 0.1f, 1f), 180f);

            Show(boat, SlingModel(), V(-2.85f, 0, 2.9f), 1.5f, "6F7A70", "E9B949", 1.5f);
            Enter(boat, BoatmanRoom(), door);
            var there = Spot<CurrentStop>(dock, "강가 나루", V(0.2f, 0.3f, -0.8f), 3.2f);
            there.words = "마을 사이를 다니는 배예요. 어디로 갈까요?";
            var land = World(632.6f, 1084.2f);
            there.goals = new[] { new CurrentStop.Goal { name = "등불마을", help = "안개 늪. 독웅덩이와 짙은 안개를 조심하세요", at = land + V(0, 0.3f, 0), yaw = Toward(land, World(617.4f, 1080f)) } };

            Vector3 Deck(float x, float y) => town.InverseTransformPoint(World(x, y));
            Vector3 Hub(float degrees, float r) => Deck(617.4f, 1080f) + Quaternion.Euler(0, degrees, 0) * V(0, 0, r);
            Residents(town, new[]
            {
                "초록 달팽이: 등불 가게에서 늪 등불을 그냥 나눠 준대요.", "초록 달팽이: 뱃사공이 만든 새총은 돌이 두 번이나 튀어요!", "초록 달팽이: 머드 쉼터의 진흙은 껍데기에 정말 좋아요.",
                "초록 달팽이: 안개가 짙을 땐 등불을 따라 걸으세요.", "초록 달팽이: 촌장님이 꺼진 등불을 걱정하고 계세요."
            },
                Route(Hub, (20f, 4f), (70f, 4f), (115f, 4f)), Route(Hub, (215f, 4f), (260f, 4f)), Route(Deck, (593f, 1073.7f), (600f, 1075.8f), (606f, 1077.2f)), Route(Deck, (627f, 1081.3f), (634f, 1082.3f), (641f, 1083.4f)),
                Route(Deck, (627f, 1043.6f), (616.6f, 1042.4f), (606f, 1044.6f)), Route(Deck, (619f, 1099f), (622.4f, 1104f), (630f, 1106.4f)), Route(Deck, (626f, 1065.5f), (630f, 1058.5f), (633f, 1053.2f)));
        }

        // 머드 쉼터 앞의 진흙 목욕통
        static GameObject MudTub() => Kit.Model("Mud Tub", kit =>
        {
            for (int i = 0; i < 18; i++) kit.Use("wood").Tint(i % 3 == 0 ? "8A6E4C" : i % 3 == 1 ? "A2855F" : "967A56").Box(Quaternion.Euler(0, i * 20f, 0) * V(0, 0.3f, 0.62f), V(0.215f, 0.62f, 0.07f), V(0, i * 20f, 0), 0.02f);
            foreach (float y in new[] { 0.12f, 0.48f }) kit.Use("paint").Tint("B98A4A").Ring(V(0, y, 0), 0.665f, 0.022f, default, 48, 8);
            kit.Use("paint").Ball(V(0, 0.5f, 0), V(0.6f, 0.07f, 0.6f), default, 40, 12, d => Color.Lerp(Kit.Hex("5E4632"), Kit.Hex("9A7650"), 0.5f + 0.5f * Mathf.Sin(Mathf.Sqrt(d.x * d.x + d.z * d.z) * 14f)));
            foreach (var (x, z, r) in new[] { (0.2f, 0.12f, 0.12f), (-0.24f, 0.2f, 0.08f), (-0.05f, -0.26f, 0.1f), (0.32f, -0.2f, 0.06f) }) kit.Tint("A8845C").Ball(V(x, 0.55f, z), V(r, r * 0.8f, r), default, 22, 14);
        }, true, t => Smoke(t, V(0, 0.8f, 0), 0.8f, Kit.Hex("F2EAD8").Alpha(0.3f), 2f, 0.6f, V(0.5f, 0.1f, 0.5f), 3f));

        // ---------- 물에 잠긴 사당 ----------

        static SwampShrine SunkenShrine(Transform swamp)
        {
            var c = P(524, 1119);
            var t = Group("물에 잠긴 사당", swamp, V(c.x, WorldLayout.WaterLevel - 0.72f, c.y));
            var altar = Group("제단", t);
            var shrine = Spot<SwampShrine>(altar, SwampShrine.Key, V(0, 1.1f, 0f), 2.8f);

            // 물이 빠지는 동안만 보이는 수면
            shrine.water = Part(Big.Mesh("Shrine Pond", () =>
            {
                const int around = 48;
                var mesh = new Mesh();
                mesh.SetVertices(Enumerable.Range(0, around).Select(i => Quaternion.Euler(0, i * 360f / around, 0) * V(0, 0, shrine.radius)).Prepend(Vector3.zero).ToList());
                mesh.SetTriangles(Enumerable.Range(0, around).SelectMany(i => new[] { 0, i + 1, (i + 1) % around + 1 }).ToList(), 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }), t, V(0, 0.72f, 0), Vector3.one, Big.Material("BigSwamp", "BigSwamp", m => m.SetTexture("_WaveMap", Big.Picture("SeaWaves"))));
            shrine.water.name = "Pond";
            shrine.water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // 못 바닥에 선 문. 물이 차 있을 때도 꼭대기는 보인다
            const float gx = -6.1f, gz = 8.6f;
            float bed = WorldLayout.Lowest(new Vector2(c.x + gx, c.y + gz), 1.6f) - t.position.y;
            var gate = Group("물속 문", t, V(gx, bed, gz));
            Set(Kit.Model("Shrine Gate", kit =>
            {
                kit.Use("stone").Tint("6F8076").Box(V(0, 0.02f, 0.7f), V(5.6f, 0.4f, 4.2f), default, 0.08f).Box(V(0, 1.5f, -1.2f), V(4.6f, 3.4f, 1.9f), default, 0.12f);
                foreach (int s in new[] { -1, 1 })
                {
                    for (int k = 0; k < 4; k++) kit.Tint(k % 2 == 0 ? "8FA096" : "7B8C82").Box(V(2.05f * s, 0.55f + k * 0.92f, 0), V(1.3f, 0.9f, 1.4f), V(0, (k * 7 % 5 - 2) * 0.9f, 0), 0.08f);
                    kit.Tint("9AAAA0").Box(V(2.05f * s, 3.9f, 0), V(1.6f, 0.34f, 1.7f), default, 0.06f);
                }
                kit.Tint("8FA096").Beam(V(-3f, 4.4f, 0), V(3f, 4.4f, 0), 1.5f, 0.8f, 0.12f);
                // 불이 하나씩 켜질 자리
                for (int i = 0; i < 3; i++) kit.Tint("5B6A61").Ring(V(-1.3f + i * 1.3f, 4.42f, 0.78f), 0.3f, 0.09f, V(90, 0, 0), 20, 7).Use("paint").Tint("2F3A35").Ball(V(-1.3f + i * 1.3f, 4.42f, 0.74f), V(0.26f, 0.26f, 0.1f), default, 14, 8).Use("stone");
                kit.Use("stone").Tint("9AAAA0").Conch(V(0, 4.75f, 0), 0.62f, 1.15f, 2.6f, "A5B4A9", "77887E", default, 0.3f, 0.8f, 18, 20);
                for (int i = 0; i < 12; i++) kit.Use("paint").Tint(i % 3 == 0 ? "5E8A44" : "4C7440").Ball(V(-2.7f + (i * 1.37f) % 5.4f, 4.82f, -0.5f + (i * 0.61f) % 1.1f), V(0.42f, 0.09f, 0.32f) * (0.8f + 0.14f * (i % 3)), V(0, i * 50f, 0), 10, 5);
                foreach (var (x, d) in new[] { (-2.6f, 2.2f), (-1.9f, 1.2f), (2.3f, 1.7f), (2.8f, 2.6f) }) { kit.Tint("56803F").Tube(new[] { V(x, 4.6f, 0.8f), V(x + 0.08f, 4.6f - d * 0.5f, 0.9f), V(x - 0.04f, 4.6f - d, 0.84f) }, q => 0.05f, 5); for (int k = 1; k < 5; k++) kit.Ball(V(x + 0.05f * (k % 2 * 2 - 1), 4.6f - d * k / 5f, 0.9f), V(0.13f, 0.05f, 0.09f), V(0, k * 70f, 20f), 7, 4); }
            }, true), gate, Vector3.zero);
            var flame = Kit.Model("Shrine Gate Light", kit => kit.Use("bright#FFC860").Ball(Vector3.zero, V(0.25f, 0.25f, 0.14f), default, 16, 9), false, q => Lamp(q, V(0, 0, 0.5f), Big.Hex("FFC860"), 5f, 4f));
            shrine.sockets = Enumerable.Range(0, 3).Select(i => { var lit = Set(flame, gate, V(-1.3f + i * 1.3f, 4.42f, 0.8f)).gameObject; lit.SetActive(false); return lit; }).ToArray();
            shrine.lid = Set(Kit.Model("Shrine Gate Lid", kit =>
            {
                kit.Use("stone").Tint("77887E").Box(V(0, 2.05f, 0), V(2.9f, 3.8f, 0.6f), default, 0.08f);
                kit.Within(V(0, 2.2f, 0.33f), 0f, () => SpiralIcon(kit, "4F6158", 0.85f, 2.4f));
            }, true), gate, Vector3.zero).gameObject;
            var open = Set(Kit.Model("Shrine Gate Open", kit => kit.Use("glow#4FCF9A").Box(V(0, 2.05f, -0.15f), V(2.85f, 3.8f, 0.12f), default, 0.02f).Use("glow#D8FFE9").Tube(Enumerable.Range(0, 50).Select(i => { float q = i / 49f, w = q * Mathf.PI * 5f; return V(Mathf.Cos(w) * q * 1.2f, 2.1f + Mathf.Sin(w) * q * 1.2f, -0.05f); }).ToArray(), q => 0.03f + 0.05f * q, 6), true, q => Lamp(q, V(0, 2f, 1.4f), Big.Hex("7CF0B0"), 9f, 7f)), gate, Vector3.zero);
            Spot<HouseDoor>(open, "사당 안쪽 방", V(0, 0.5f, 2f), 3f, false).room = ShrineRoom().GetComponent<HouseRoom>();
            shrine.door = open.gameObject;
            shrine.door.SetActive(false);

            // 북쪽 물가에서 못 바닥까지 내려가는 돌계단
            Vector3 top = V(gx, 0, 19.4f), low = V(gx, bed + 0.2f, 11.6f);
            top.y = WorldLayout.Height(c.x + top.x, c.y + top.z) - t.position.y + 0.05f;
            var stairs = new Kit();
            int steps = Mathf.CeilToInt((top.y - low.y) / 0.27f);
            for (int i = 0; i <= steps; i++) { var p = Vector3.Lerp(low, top, (float)i / steps); stairs.Use("stone").Tint(i % 2 == 0 ? "8FA096" : "7F9086").Box(p + V((i * 5 % 3 - 1) * 0.05f, -0.75f, 0), V(3.1f, 1.5f, (top.z - low.z) / steps + 0.1f), V(0, (i * 7 % 5 - 2) * 0.6f, 0), 0.05f); }
            stairs.Put("Shrine Stairs", t);
            var slope = top - low;
            var ramp = Group("Ramp", t, (top + low) / 2f, V(-Mathf.Atan2(slope.y, slope.z) * Mathf.Rad2Deg, 0, 0)).gameObject.AddComponent<BoxCollider>();
            ramp.size = V(3.2f, 0.4f, slope.magnitude + 0.5f);
            ramp.center = V(0, -0.16f, 0);
            return shrine;
        }

        static GameObject ShrineRoom()
        {
            var made = Room("Shrine", "4C8A6A", kit =>
            {
                kit.Use("stone").Tint("77887E").Drum(V(0, 0, -2.6f), 2f, 0.3f, 36, 0.06f).Tint("9AAAA0").Drum(V(0, 0.28f, -2.6f), 1.55f, 0.25f, 36, 0.05f);
                foreach (int s in new[] { -1, 1 })
                {
                    // 켜진 돌등
                    kit.Use("stone").Tint("8FA096").Drum(V(2.9f * s, 0, -2.2f), 0.5f, 0.9f, 20, 0.06f, 0.36f).Tint("77887E").Drum(V(2.9f * s, 1.6f, -2.2f), 0.62f, 0.3f, 20, 0.05f, 0.2f);
                    kit.Use("glow#FFC860").Ball(V(2.9f * s, 1.25f, -2.2f), V(0.34f, 0.38f, 0.34f), default, 16, 10);
                }
                // 벽에 새긴 달팽이와 꺼지지 않는 세 불
                Around(kit, 180f, RoomR - 0.3f, () => { kit.Within(V(0, 2.55f, 0), 0f, () => SpiralIcon(kit, "7CF0B0", 0.8f, 2.4f)); for (int i = 0; i < 3; i++) kit.Use("glow#FFC860").Ball(V(-1.5f + i * 1.5f, 3.75f - Mathf.Abs(i - 1) * 0.3f, 0.02f), 0.13f, 12, 8); });
            }, t =>
            {
                var chest = Group("사당 보물", t, V(0, 0.52f, -2.6f));
                var gift = chest.gameObject.AddComponent<Treasure>();
                gift.kind = LandmarkKind.Chest;
                gift.title = gift.key = "사당 안쪽 방 보물";
                gift.point = Group("Step", chest, V(0, 0, 1.6f));
                gift.reach = 2.4f;
                gift.onMap = false;
                gift.gifts = Costs((Mat.Glow, 8), (Mat.Honey, 6));
                gift.strongNets = 3;
                gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
                gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
                gift.after.SetActive(false);
                Box(t, V(0, 0.6f, -2.6f), V(1.8f, 1.5f, 1.4f));
                Box(t, V(0, 0.1f, -2.6f), V(3.2f, 0.7f, 3.2f), 45f);
                foreach (int s in new[] { -1, 1 }) { Box(t, V(2.9f * s, 0.9f, -2.2f), V(0.9f, 1.8f, 0.9f)); Lamp(t, V(2.6f * s, 1.5f, -1.5f), Big.Hex("FFC860"), 5f, 5f); }
                Sparks(t, V(0, 2.2f, 0), V(9, 3.4f, 9), Kit.Hex("A8FFCF"), 9f, 0.12f, 0.2f, 6f);
            }, ShrineShell, "B8FFD8");
            var room = made.GetComponent<HouseRoom>();
            room.light_ = new Color(0.82f, 1f, 0.88f);
            room.above = new Color(0.26f, 0.36f, 0.3f);
            room.around = new Color(0.2f, 0.31f, 0.26f);
            room.below = new Color(0.15f, 0.22f, 0.17f);
            EditorUtility.SetDirty(made);
            return made;
        }

        // 물이 빠진 지 얼마 안 된 둥근 돌방. 바닥 가장자리에 아직 물이 흐른다
        static void ShrineShell(Kit kit)
        {
            kit.Use("stone").Tint("6F8076").Drum(V(0, -0.34f, 0), RoomR + 0.2f, 0.34f, 60, 0.02f);
            for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.6f + 3.1f * Mathf.Sqrt((i + 0.5f) / 14f); kit.Tint(i % 3 == 0 ? "8FA096" : i % 3 == 1 ? "7F9086" : "86978C").Drum(V(Mathf.Sin(a) * r, -0.03f, Mathf.Cos(a) * r), 0.62f, 0.05f, 7, 0.02f); }
            kit.Use("glow#3FA98A").Ring(V(0, -0.01f, 0), 4.45f, 0.24f, default, 60, 6, 0.12f).Use("stone").Tint("5B6A61").Ring(V(0, 0f, 0), 4.12f, 0.08f, default, 60, 6).Ring(V(0, 0f, 0), 4.78f, 0.08f, default, 60, 6);
            kit.Use("stone").Surface(60, 8, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * RoomR, v * (RoomH + 0.1f), Mathf.Cos(a) * RoomR); }, (u, v) => Color.Lerp(Kit.Hex("4E6A56"), Kit.Hex("9AAAA0"), v * 1.3f) * (Mathf.FloorToInt(v * 6f) % 2 == 0 ? 1f : 0.93f), true, false, 1);
            for (int i = 1; i < 12; i++) kit.Within(Vector3.zero, i * 30f, () =>
            {
                kit.Use("stone").Tint("9AAAA0").Box(V(0, RoomH / 2f, RoomR - 0.16f), V(0.6f, RoomH, 0.36f), default, 0.06f).Tint("77887E").Box(V(0, 0.18f, RoomR - 0.2f), V(0.82f, 0.36f, 0.54f), default, 0.05f).Box(V(0, RoomH - 0.16f, RoomR - 0.2f), V(0.82f, 0.32f, 0.54f), default, 0.05f);
                kit.Use("paint").Tint(i % 2 == 0 ? "56803F" : "4C7440").Tube(new[] { V(0.7f, RoomH, RoomR - 0.24f), V(0.76f, RoomH - 0.7f, RoomR - 0.3f), V(0.7f, RoomH - 1.3f - i % 3 * 0.4f, RoomR - 0.26f) }, q => 0.05f, 5);
                for (int k = 1; k < 5; k++) kit.Ball(V(0.72f + 0.07f * (k % 2 * 2 - 1), RoomH - k * 0.32f, RoomR - 0.32f), V(0.14f, 0.05f, 0.1f), V(0, k * 60f, 20f), 7, 4);
            });
            kit.Use("stone").Tint("77887E").Ring(V(0, RoomH, 0), RoomR - 0.05f, 0.2f, default, 60, 8);
            kit.Surface(72, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = RoomR * Mathf.Cos(v * Mathf.PI / 2f); return V(Mathf.Sin(a) * r, RoomH + 2.6f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("7B8C82"), Kit.Hex("33483C"), v), true, false, 1);
            for (int i = 0; i < 22; i++) { float a = i * 2.4f, v = 0.18f + 0.75f * ((i * 7 % 22) / 22f), r = RoomR * Mathf.Cos(v * Mathf.PI / 2f) * 0.97f; kit.Use("glow#C8FF9A").Ball(V(Mathf.Sin(a) * r, RoomH + 2.52f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r), 0.05f + 0.03f * (i % 3), 8, 6); }
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () =>
            {
                kit.Use("stone").Tint("9AAAA0").Extrude(V(0, 0, 0f), Kit.ArchLine(2.7f, 3.2f), 0.34f, default, 0.06f);
                kit.Use("glow#4FCF9A").Extrude(V(0, 0.02f, 0.3f), Kit.ArchLine(2f, 2.8f), 0.08f, default, 0.02f);
            });
        }

        // ---------- 꺼진 등불 ----------

        static SwampLamp DeadLamp(Transform swamp, SwampShrine shrine, string title, float x, float z)
        {
            var stone = Kit.Model("Dead Lamp", kit =>
            {
                kit.Use("stone").Tint("77887E").Drum(V(0, -0.5f, 0), 1.35f, 0.75f, 8, 0.08f).Tint("8FA096").Drum(V(0, 0.24f, 0), 0.95f, 0.3f, 8, 0.06f).Tint("9AAAA0").Drum(V(0, 0.52f, 0), 0.42f, 1.5f, 12, 0.05f, 0.34f);
                kit.Tint("8FA096").Drum(V(0, 2f, 0), 0.9f, 0.3f, 8, 0.06f);
                for (int i = 0; i < 4; i++) kit.Within(Vector3.zero, i * 90f + 45f, () => kit.Tint("9AAAA0").Box(V(0, 2.8f, 0.72f), V(0.26f, 1.1f, 0.26f), default, 0.04f));
                kit.Tint("77887E").Drum(V(0, 3.32f, 0), 1.3f, 0.7f, 8, 0.07f, 0.4f).Conch(V(0, 4f, 0), 0.4f, 0.72f, 2.3f, "A5B4A9", "77887E", default, 0.3f, 0.8f, 16, 16);
                for (int i = 0; i < 7; i++) kit.Use("paint").Tint(i % 2 == 0 ? "5E8A44" : "4C7440").Ball(Quaternion.Euler(0, i * 51f, 0) * V(0, i % 2 == 0 ? 0.3f : 3.72f, i % 2 == 0 ? 1.05f : 0.85f), V(0.34f, 0.1f, 0.26f), V(0, i * 60f, i % 2 == 0 ? 0 : 0), 9, 5);
            }, true);
            var cold = Kit.Model("Dead Lamp Cold", kit => kit.Use("paint").Tint("3B4540").Ball(V(0, 2.7f, 0), V(0.34f, 0.4f, 0.34f), default, 14, 9).Tint("59645D").Ball(V(0, 2.42f, 0), V(0.46f, 0.12f, 0.46f), default, 14, 6));
            var warm = Kit.Model("Dead Lamp Warm", kit =>
            {
                kit.Use("bright#FFC860").Ball(V(0, 2.75f, 0), V(0.42f, 0.52f, 0.42f), default, 18, 11);
                // 멀리서도 보이는 가는 빛줄기
                kit.Use("glow#FFE3A0").Rod(V(0, 4.6f, 0), V(0, 26f, 0), 0.09f, 0.01f, 8);
            }, false, t => { Lamp(t, V(0, 2.8f, 0), Big.Hex("FFC860"), 17f, 9f); Sparks(t, V(0, 2.5f, 0), V(5f, 3f, 5f), Kit.Hex("FFD98A"), 9f, 0.18f, 0.35f, 6f); });

            var at = Group(title, swamp, V(x, WorldLayout.Lowest(new Vector2(x, z), 1.2f), z), V(0, 22.5f, 0));
            Set(stone, at, Vector3.zero);
            var lamp = Spot<SwampLamp>(at, title, V(0, 0.8f, 0), 4.2f);
            lamp.shrine = shrine;
            lamp.before = Set(cold, at, Vector3.zero).gameObject;
            lamp.after = Set(warm, at, Vector3.zero).gameObject;
            lamp.after.SetActive(false);
            return lamp;
        }

        // ---------- 등불 길 ----------

        // 물에서 떨어진 길만 골라 꺼진 등불까지 잇고, 그 길을 따라 작은 등불버섯을 놓는다
        static void LampRoad(Transform swamp)
        {
            var row = Group("등불 길", swamp);
            var small = LampMushroom("Lamp Mushroom Small", 0.62f, 1.15f, 0.5f, 5, lit: false);
            var placed = new List<Vector2>();
            foreach (var (from, to) in new[] { (new Vector2(-52f, -299f), DeadLamps[0]), (new Vector2(-150f, -272f), DeadLamps[1]), (new Vector2(-150f, -272f), DeadLamps[2]) })
            {
                var way = DryWay(from, new Vector2(to.x, to.z));
                float walked = 0f, next = 5f;
                int side = 1;
                for (int i = 1; i < way.Count - 1; i++)
                {
                    walked += (way[i] - way[i - 1]).magnitude;
                    if (walked < next || (way[i] - way[way.Count - 1]).magnitude < 5f) continue;
                    var along = (way[Mathf.Min(i + 2, way.Count - 1)] - way[Mathf.Max(i - 2, 0)]).normalized;
                    var spot = way[i] + new Vector2(along.y, -along.x) * (WorldLayout.SurfaceAt(way[i].x, way[i].y) == Surface.Road ? 5.6f : 1.5f) * side;
                    next = walked + 14f;
                    side = -side;
                    if (Wet(spot, 2f) || WorldLayout.SurfaceAt(spot.x, spot.y) == Surface.Road || placed.Any(p => (p - spot).magnitude < 9f)) continue;
                    placed.Add(spot);
                    Set(small, row, V(spot.x, WorldLayout.Lowest(spot, 0.4f) - 0.05f, spot.y), 1f + 0.16f * (placed.Count % 3 - 1), placed.Count * 77f);
                }
            }
            Debug.Log($"등불 길: 작은 등불버섯 {placed.Count}개");
        }

        static bool Wet(Vector2 at, float around)
        {
            for (int i = 0; i < 9; i++)
            {
                var p = at + (i == 8 ? Vector2.zero : new Vector2(Mathf.Sin(i * Mathf.PI / 4f), Mathf.Cos(i * Mathf.PI / 4f)) * around);
                if (WorldLayout.SurfaceAt(p.x, p.y) == Surface.Water || WorldLayout.Height(p.x, p.y) < WorldLayout.ShoreLimit) return true;
            }
            return false;
        }

        static List<Vector2> DryWay(Vector2 from, Vector2 to)
        {
            const float cell = 2f;
            (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x / cell), Mathf.RoundToInt(p.y / cell));
            Vector2 At((int x, int y) k) => new Vector2(k.x, k.y) * cell;
            var start = Key(from);
            var goal = Key(to);
            var cost = new Dictionary<(int, int), float> { [start] = 0f };
            var back = new Dictionary<(int, int), (int, int)>();
            var open = new SortedSet<(float, int, int)> { (0f, start.Item1, start.Item2) };
            while (open.Count > 0)
            {
                var best = open.Min;
                open.Remove(best);
                var here = (best.Item2, best.Item3);
                if (here == goal) break;
                if (cost.Count > 60000) break;
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var there = (here.Item1 + dx, here.Item2 + dy);
                    Vector2 a = At(here), b = At(there);
                    float climb = Mathf.Abs(WorldLayout.Height(b.x, b.y) - WorldLayout.Height(a.x, a.y));
                    if (Wet(b, 3f) || climb > 1.4f) continue;
                    float total = cost[here] + (b - a).magnitude * (WorldLayout.SurfaceAt(b.x, b.y) == Surface.Road ? 0.55f : Wet(b, 5f) ? 2f : 1f) + climb;
                    if (cost.TryGetValue(there, out float old) && old <= total) continue;
                    cost[there] = total;
                    back[there] = here;
                    open.Add((total + (At(goal) - b).magnitude * 0.55f, there.Item1, there.Item2));
                }
            }
            if (!back.ContainsKey(goal)) { Debug.LogError($"마른 길이 없습니다: {from} → {to}"); return new List<Vector2> { from, to }; }
            var way = new List<Vector2>();
            for (var k = goal; k != start; k = back[k]) way.Add(At(k));
            way.Add(At(start));
            way.Reverse();
            return way;
        }

        // ---------- 자국 쫓는 민달팽이 ----------

        static void TrailSlugs(Transform swamp)
        {
            var kind = Species("Slug");
            foreach (var (x, z, yaw) in new[] { (-191.5f, -215f, 60f), (28.5f, -285f, 200f), (-247.5f, -159f, 130f) })
            {
                if (Wet(new Vector2(x, z), 3f)) Debug.LogError($"민달팽이 자리가 물입니다: {x}, {z}");
                var t = Group("자국 쫓는 민달팽이", swamp, WorldLayout.OnGround(new Vector2(x, z)), V(0, yaw, 0));
                var slug = t.gameObject.AddComponent<TrailSlug>();
                slug.species = kind;
                slug.model = Set(kind.model, Group("Model", t), Vector3.zero, 1.15f).parent;
                foreach (var solid in slug.model.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(solid);
                Prints(t, slug);
            }
        }

        static void Prints(Transform t, TrailSlug slug)
        {
            var marks = Group("Prints", t).gameObject.AddComponent<ParticleSystem>();
            marks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = marks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = 0.85f;
            main.startColor = Kit.Hex("C99BFF").Alpha(0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            var emission = marks.emission;
            emission.enabled = false;
            var shape = marks.shape;
            shape.enabled = false;
            var fade = marks.colorOverLifetime;
            fade.enabled = true;
            var colors = new Gradient();
            colors.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.05f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = colors;
            var skin = marks.GetComponent<ParticleSystemRenderer>();
            skin.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            skin.sharedMaterial = Big.Glow("SlugPrint", 0, 1.6f, Color.white, 0.9f);
            skin.shadowCastingMode = ShadowCastingMode.Off;
            slug.prints = marks;
        }
    }
}
