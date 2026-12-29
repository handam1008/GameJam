using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 거울 바다에서 할 일: 조개 도시, 거울 신전 풀이, 궁전 수호신, 큰 샘, 해류, 청자고둥, 바다 동굴
    static partial class BigMapBuilder
    {
        // 지역마다 할 일을 모아 두는 프리팹 하나. Main 씬에 한 번만 놓여 있어서 다시 만들어도 씬은 그대로다
        [MenuItem("TinyWorld/지역 할 일 다시 만들기 (Map Content)")]
        static void MapContent()
        {
            Big.Begin();
            Big.Prefab("Map Content", t => SeaPlay(Group("거울 바다", t)));
            AssetDatabase.SaveAssets();
        }

        static void SeaPlay(Transform sea)
        {
            SeaTown(sea); TemplePuzzle(sea); PalaceGuardian(sea); SeaStreams(sea); ConeSnails(sea); SeaTunnels(sea);
        }

        static SpeciesData Species(string key) => AssetDatabase.LoadAssetAtPath<SpeciesData>($"Assets/RYU/Data/Snail_{key}.asset");
        static PropData Ornament(string key) => AssetDatabase.LoadAssetAtPath<PropData>($"Assets/RYU/Data/Nature_{key}.asset");

        static GameObject ChestModel(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/RYU/Prefabs/{name}.prefab");

        static T Spot<T>(Transform at, string title, Vector3 step, float reach, bool onMap = true) where T : Landmark
        {
            var spot = at.gameObject.AddComponent<T>();
            spot.kind = LandmarkKind.Door;
            spot.title = title;
            spot.point = Group("Step", at, step);
            spot.reach = reach;
            spot.onMap = onMap;
            return spot;
        }

        static TownPlace.Cost[] Costs(params (Mat mat, int count)[] list) => list.Select(c => new TownPlace.Cost { mat = c.mat, count = c.count }).ToArray();

        // ---------- 조개 도시 ----------

        static void SeaTown(Transform sea)
        {
            var c = P(992, 100);
            var town = Group("조개 도시", sea, V(c.x, WorldLayout.Height(c.x, c.y), c.y));
            // 집을 놓은 자리와 방향은 ShellCity와 같다
            Vector3 At(float lx, float ly) => V((lx - 200f) * 0.197f, 0f, (164f - ly) * 0.266f);
            Transform House(string title, float lx, float ly) { var at = At(lx, ly); return Group(title, town, at, V(0, Toward(at, V(at.x * 0.25f, 0, at.z > 0 ? 0f : at.z * 0.55f)), 0)); }
            void Guest(Transform t, string friend, Vector3 at, float yaw) { var snail = Set(M.Friend(friend), Group("Friend", t, at, V(0, yaw, 0)), Vector3.zero, 1.35f); Wobble(snail, 1.6f, V(0, 0, 1.2f), default, V(-0.012f, 0.022f, -0.012f), default, at.x + t.position.x); }
            Home Board(string name, string tone, int cell, float x, float z, params (Vector3, float, float)[] signs) => new Home { prefab = "Sea " + name, tone = tone, cell = cell, sheet = "SeaSigns", plankX = x, plankZ = z, signs = signs };

            var chief = House("촌장 집", 200, 90);
            Boards(Board("Chief", "7E57C2", 0, -4.9f, 7.2f, (V(0, 7.6f, 4.9f), 1.2f, 4.2f)), chief);
            Guest(chief, "Water", V(2.4f, 0, 7.4f), -14f);
            var elder = Spot<SeaChief>(chief, "촌장 집", V(0.6f, 0.3f, 8.4f), 3.4f);
            elder.hole = P(1040, 128);

            var breath = House("숨 공방", 128, 104);
            Boards(Board("Breath", "D9713A", 1, -3f, 5.8f, (V(0, 9.1f, 0), 1f, 4.4f)), breath);
            Guest(breath, "Wind", V(-1.9f, 0, 5.7f), 10f);
            Spot<BreathShop>(breath, "숨 공방", V(0, 0.3f, 6.6f), 3.2f);

            var pearl = House("진주 교환소", 274, 103);
            Boards(Board("Pearl", "C48A1C", 2, 3f, 5.8f, (V(0, 9.1f, 0), 1f, 4.4f)), pearl);
            Guest(pearl, "Nomal", V(1.9f, 0, 5.7f), -10f);
            var bank = Spot<Trader>(pearl, "진주 교환소", V(0, 0.3f, 6.6f), 3.2f);
            bank.words = "물방울구슬 하나면 뭍에서 나는 재료로 바꿔 줄게요.";
            bank.offers = new[] { (Mat.Honey, 2), (Mat.Wood, 4), (Mat.Fiber, 4), (Mat.Stone, 4), (Mat.Glow, 1) }.Select(o => new Trader.Offer { mat = o.Item1, count = o.Item2, costs = Costs((Mat.Pearl, 1)) }).ToArray();

            var rest = House("쉼터", 326, 163);
            Boards(Board("Rest", "D1557A", 3, -2.9f, 5.6f, (V(0, 8.5f, 0), 1f, 3.9f)), rest);
            Guest(rest, "Ground", V(-1.8f, 0, 5.4f), 10f);
            Spot<SnailInn>(rest, "쉼터", V(0, 0.3f, 6.3f), 3.2f);

            Transform Stand(string title, float lx, float ly) { var at = At(lx, ly); return Group(title, town, at, V(0, Toward(at, Vector3.zero), 0)); }
            var market = Stand("조개 시장", 120, 206);
            Boards(Board("Market", "2C8FC0", 4, 0, 0, (V(0, 4.7f, -0.9f), 1.2f, 3.6f)), market, false);
            Guest(market, "Water", V(0, 0.1f, -1.5f), 0f);
            var shells = Spot<Trader>(market, "조개 시장", V(0, 0.3f, 2.2f), 3f);
            shells.words = "바다 밖에서 난 것을 가져오면 물방울구슬로 바꿔 줄게요.";
            shells.offers = new[] { (Mat.Sand, 10), (Mat.Stone, 6), (Mat.Honey, 3) }.Select(o => new Trader.Offer { mat = Mat.Pearl, count = 1, costs = Costs((o.Item1, o.Item2)) }).ToArray();

            var florist = Stand("산호 꽃집", 280, 208);
            Boards(Board("Florist", "D2536B", 5, 0, 0, (V(0, 4.7f, -0.9f), 1.2f, 3.6f)), florist, false);
            Guest(florist, "Nomal", V(0, 0.1f, -1.5f), 0f);
            var flowers = Spot<Trader>(florist, "산호 꽃집", V(0, 0.3f, 2.2f), 3f);
            flowers.words = "비바리움에 놓는 바다 장식이에요. 재료를 주면 바꿔 줄게요.";
            flowers.offers = new[]
            {
                new Trader.Offer { prop = Ornament("Coral"), costs = Costs((Mat.Pearl, 1), (Mat.Sand, 3)) },
                new Trader.Offer { prop = Ornament("Shell"), costs = Costs((Mat.Sand, 4)) },
                new Trader.Offer { prop = Ornament("Weed"), costs = Costs((Mat.Fiber, 3)) }
            };

            var stop = Group("해류 정류장", town, V(0.4f, 0, -26.5f));
            Boards(Board("Stop", "2B7F9E", 6, 0, 0, (V(-5.7f, 2.6f, 0.9f), 1.2f, 3.9f)), stop, false);
            var pole = new Kit();
            pole.Use("wood").Tint("6E472D").Rod(V(-5.7f, -0.5f, 0.9f), V(-5.7f, 2f, 0.9f), 0.2f, 0.17f, 10);
            pole.Put("Sea Stop Post", stop);
            Box(stop, V(-5.7f, 1.4f, 0.9f), V(0.4f, 2.8f, 0.4f));
            var ride = Spot<CurrentStop>(stop, "해류 정류장", V(0, 0.6f, 2.4f), 3.4f);
            Vector3 Pier(float x, float z, float y) => V(x, Mathf.Max(y, WorldLayout.Height(x, z)) + 0.2f, z);
            ride.goals = new[]
            {
                new CurrentStop.Goal { name = "잠수 부두", help = "바다 서쪽. 껍데기 사막 바로 옆이에요", at = Pier(133f, 737f, -9f), yaw = 90f },
                new CurrentStop.Goal { name = "동쪽 부두", help = "바다 동쪽. 거목 숲과 가까워요", at = Pier(470.6f, 655f, 1.3f), yaw = 0f },
                new CurrentStop.Goal { name = "산호 굴", help = "바닷속이에요. 숨을 조심하세요", at = Pier(327.1f, 702f, -99f), yaw = 180f }
            };
        }

        // ---------- 거울 신전 ----------

        // 기둥과 바닥에 똑같이 그리는 무늬. 0 소용돌이, 1 물결, 2 별, 3 달
        static void Mark(Kit kit, int which, float size, string tone)
        {
            if (which == 0) { SpiralIcon(kit, tone, size, 2.2f); return; }
            kit.Use("paint").Tint(tone);
            void Loop(Vector2[] line) => kit.Tube(line.Append(line[0]).Select(p => V(p.x, p.y, 0) * size).ToArray(), q => size * 0.12f, 7);
            if (which == 1) foreach (float y in new[] { -0.55f, 0f, 0.55f }) kit.Tube(Enumerable.Range(0, 21).Select(i => V(i / 10f - 1f, y + 0.2f * Mathf.Sin(i * 0.63f + 0.6f), 0) * size).ToArray(), q => size * 0.12f, 7);
            if (which == 2) Loop(Enumerable.Range(0, 10).Select(i => { float a = i * 36f * Mathf.Deg2Rad, r = i % 2 == 0 ? 1.05f : 0.46f; return new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r); }).ToArray());
            // 바깥 둥근 줄과 안쪽 둥근 줄이 두 끝에서 만나는 초승달
            Vector2 Round(float degrees, float r, float x) => new Vector2(x + r * Mathf.Cos(degrees * Mathf.Deg2Rad), r * Mathf.Sin(degrees * Mathf.Deg2Rad));
            if (which == 3) Loop(Enumerable.Range(0, 17).Select(i => Round(Mathf.Lerp(50f, 310f, i / 16f), 1f, 0f)).Concat(Enumerable.Range(1, 11).Select(i => Round(Mathf.Lerp(278.8f, 81.2f, i / 12f), 0.775f, 0.525f))).ToArray());
        }

        static void TemplePuzzle(Transform sea)
        {
            var p = P(1040, 80);
            var t = Group("거울 신전", sea, V(p.x, WorldLayout.Lowest(p, 4f) + 0.2f, p.y), V(0, 12f, 0));
            var puzzle = t.gameObject.AddComponent<MirrorPuzzle>();

            var stone = Kit.Model("Mirror Pillar", kit =>
            {
                kit.Use("stone").Tint("DCE8F4").Box(V(0, 1.75f, 0), V(1.5f, 2.9f, 1.5f), default, 0.1f).Tint("9FB6CF").Box(V(0, 0.2f, 0), V(1.8f, 0.4f, 1.8f), default, 0.08f).Box(V(0, 3.3f, 0), V(1.8f, 0.35f, 1.8f), default, 0.08f);
                kit.Use("glow#BFEFFF").Conch(V(0, 3.45f, 0), 0.5f, 0.9f, 2.4f, "FFFFFF", "FFFFFF", default, 0.3f, 0.8f, 16, 16);
                for (int f = 0; f < 4; f++) { int mark = f; kit.Within(Vector3.zero, f * 90f, () => kit.Within(V(0, 1.8f, 0.77f), 0f, () => Mark(kit, mark, 0.5f, "1F4F93"))); }
            });
            var lit = Kit.Model("Mirror Pillar Light", kit => kit.Use("bright#FFE08A").Ring(V(0, 0.06f, 0), 1.42f, 0.09f, default, 32, 7), false, q => Lamp(q, V(0, 1.6f, 1.6f), Big.Hex("FFE08A"), 6f, 5f));

            // (놓인 방향, 바닥에 비친 무늬, 처음에 돌아가 있는 칸)
            puzzle.pillars = new[] { (45f, 2, 0), (165f, 0, 3), (285f, 3, 2) }.Select((q, i) =>
            {
                var root = Group("돌리는 기둥 " + (i + 1), t, Quaternion.Euler(0, q.Item1, 0) * V(0, 1.58f, 5.7f), V(0, q.Item1 + 180f, 0));
                Box(root, V(0, 1.8f, 0), V(1.7f, 3.6f, 1.7f));
                // 물에 비친 것처럼 위아래가 뒤집혀 기둥 앞에 눕는다
                var floor = new Kit();
                floor.Within(V(0, 0.03f, 1.95f), V(90, 0, 0), Vector3.one, () => Mark(floor, q.Item2, 0.62f, "3E78B8"));
                floor.Use("paint").Tint("F4F9FF").Ring(V(0, 0.02f, 1.95f), 0.98f, 0.035f, default, 36, 5);
                floor.Put("Mirror Mark " + (i + 1), root, false, false);

                var pillar = Spot<MirrorPillar>(root, "돌리는 기둥", V(0, 0.8f, 1.9f), 2.9f, false);
                pillar.puzzle = puzzle;
                pillar.stone = Set(stone, Group("Stone", root), Vector3.zero).parent;
                pillar.lit = Set(lit, root, Vector3.zero).gameObject;
                pillar.lit.SetActive(false);
                pillar.start = q.Item3;
                pillar.answer = (4 - q.Item2) % 4;
                return pillar;
            }).ToArray();

            // 가운데에서 숨을 쉴 수 있다
            var vent = Group("숨 쉬는 자리", t, V(0, 1.6f, 0));
            vent.gameObject.AddComponent<AirSpot>().radius = 6.5f;
            var hole = new Kit();
            hole.Use("stone").Tint("9FB6CF").Ring(V(0, 0.04f, 0), 0.75f, 0.2f, default, 28, 8).Use("glow#E9FFFF").Drum(V(0, 0f, 0), 0.62f, 0.05f, 24, 0.01f);
            hole.Put("Mirror Vent", vent, false, false);
            Bubbles(vent, V(0, 0.1f, 0), Depth(vent.position), 0.6f, 12f, 0.8f);

            // 안쪽 방으로 가는 문. 두 기둥 사이에 선다
            var gate = Group("안쪽 문", t, Quaternion.Euler(0, 225f, 0) * V(0, 1f, 10.3f), V(0, 45f, 0));
            Set(Kit.Model("Mirror Gate", kit =>
            {
                kit.Use("stone").Tint("BACDE2");
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) kit.Tint(k % 2 == 0 ? "DCE8F4" : "C3D5E8").Box(V(2.05f * s, 0.6f + k * 1.2f, 0), V(1.35f, 1.18f, 1.3f), V(0, (k * 7 % 5 - 2) * 0.8f, 0), 0.08f);
                kit.Tint("D6E3F1").Beam(V(-2.8f, 5.15f, 0), V(2.8f, 5.15f, 0), 1.6f, 0.8f, 0.1f).Tint("9FB6CF").Box(V(0, 0.05f, 0.6f), V(3.2f, 0.35f, 2.4f), default, 0.06f);
                kit.Use("glow#BFEFFF").Conch(V(0, 5.5f, 0), 0.6f, 1.1f, 2.6f, "FFFFFF", "FFFFFF", default, 0.3f, 0.8f, 16, 18);
            }, true), gate, Vector3.zero);
            puzzle.lid = Set(Kit.Model("Mirror Gate Lid", kit =>
            {
                kit.Use("stone").Tint("A9BDD6").Box(V(0, 2.45f, 0), V(2.9f, 4.7f, 0.7f), default, 0.08f);
                foreach (var (which, x, y) in new[] { (2, 0f, 3.6f), (0, -0.62f, 2.1f), (3, 0.62f, 2.1f) }) kit.Within(V(x, y, 0.37f), 0f, () => Mark(kit, which, 0.4f, "1F4F93"));
            }, true), gate, Vector3.zero).gameObject;
            var open = Set(Kit.Model("Mirror Gate Open", kit => kit.Use("glow#8FE6FF").Box(V(0, 2.45f, -0.1f), V(2.85f, 4.65f, 0.12f), default, 0.02f).Use("glow#F0FCFF").Tube(Enumerable.Range(0, 50).Select(i => { float q = i / 49f, w = q * Mathf.PI * 5f; return V(Mathf.Cos(w) * q * 1.25f, 2.45f + Mathf.Sin(w) * q * 1.25f, 0.02f); }).ToArray(), q => 0.03f + 0.05f * q, 6), true, q => Lamp(q, V(0, 2.6f, 1.6f), Big.Hex("8FE6FF"), 11f, 9f)), gate, Vector3.zero);
            Spot<HouseDoor>(open, "거울 방", V(0, 0.5f, 2.6f), 3f, false).room = MirrorRoom().GetComponent<HouseRoom>();
            puzzle.door = open.gameObject;
            puzzle.door.SetActive(false);
        }

        static GameObject MirrorRoom()
        {
            var made = Room("Mirror", "5AA6DC", kit =>
            {
                kit.Use("stone").Tint("9FB6CF").Drum(V(0, 0, -2.6f), 1.9f, 0.3f, 36, 0.06f).Tint("DCE8F4").Drum(V(0, 0.28f, -2.6f), 1.5f, 0.25f, 36, 0.05f);
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Use("stone").Tint("B9CDE4").Drum(V(2.6f * s, 0, -2.4f), 0.5f, 1f, 20, 0.06f, 0.42f);
                    kit.Use("glow#FFF1F4").Ball(V(2.6f * s, 1.45f, -2.4f), 0.46f, 20, 12);
                }
            }, t =>
            {
                var chest = Group("거울 방 보물", t, V(0, 0.52f, -2.6f));
                var gift = chest.gameObject.AddComponent<Treasure>();
                gift.kind = LandmarkKind.Chest;
                gift.title = gift.key = "거울 방 보물";
                gift.point = Group("Step", chest, V(0, 0, 1.6f));
                gift.reach = 2.4f;
                gift.onMap = false;
                gift.gifts = Costs((Mat.Pearl, 6), (Mat.Glow, 4));
                gift.strongNets = 2;
                gift.before = Set(ChestModel("ChestClosed"), chest, Vector3.zero).gameObject;
                gift.after = Set(ChestModel("ChestOpen"), chest, Vector3.zero).gameObject;
                gift.after.SetActive(false);
                Box(t, V(0, 0.6f, -2.6f), V(1.8f, 1.5f, 1.4f));
                Box(t, V(0, 0.1f, -2.6f), V(3.2f, 0.7f, 3.2f), 45f);
                foreach (int s in new[] { -1, 1 }) { Box(t, V(2.6f * s, 0.9f, -2.4f), V(0.9f, 1.8f, 0.9f)); Lamp(t, V(2.4f * s, 1.7f, -1.7f), Big.Hex("CFEFFF"), 5f, 4f); }
                Sparks(t, V(0, 2.2f, 0), V(9, 3.4f, 9), Kit.Hex("DDF7FF"), 9f, 0.12f, 0.2f, 6f);
            }, MirrorShell, "BFE4FF");
            var room = made.GetComponent<HouseRoom>();
            room.light_ = new Color(0.8f, 0.92f, 1f);
            room.above = new Color(0.3f, 0.37f, 0.48f);
            room.around = new Color(0.24f, 0.33f, 0.45f);
            room.below = new Color(0.17f, 0.25f, 0.34f);
            EditorUtility.SetDirty(made);
            return made;
        }

        // 둥근 돌방. 바닥과 벽이 거울이다
        static void MirrorShell(Kit kit)
        {
            kit.Use("stone").Tint("B9CDE4").Drum(V(0, -0.34f, 0), RoomR + 0.2f, 0.34f, 60, 0.02f);
            kit.Use("glow#7CC4EA").Drum(V(0, -0.06f, 0), 4.7f, 0.08f, 60, 0.01f);
            kit.Use("paint").Tint("F4F9FF").Ring(V(0, 0.01f, 0), 4.75f, 0.12f, default, 60, 7, 0.4f);
            foreach (var (x, w) in new[] { (-1.6f, 0.7f), (-0.5f, 0.25f), (1.9f, 0.45f) }) kit.Use("glow#D6F3FF").Box(Quaternion.Euler(0, 35, 0) * V(x, 0, 0) + V(0, 0.022f, 0), V(w, 0.01f, 8f - Mathf.Abs(x) * 1.2f), V(0, 35, 0), 0f);
            kit.Use("paint").Surface(60, 8, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * RoomR, v * (RoomH + 0.1f), Mathf.Cos(a) * RoomR); }, (u, v) => Color.Lerp(Kit.Hex("5F86B8"), Kit.Hex("CFE2F4"), v * 1.2f), true, false, 1);
            for (int i = 0; i < 12; i++)
            {
                if (i == 0) continue;
                kit.Within(Vector3.zero, i * 30f, () =>
                {
                    kit.Use("stone").Tint("DCE8F4").Box(V(0, RoomH / 2f, RoomR - 0.16f), V(0.5f, RoomH, 0.34f), default, 0.05f).Tint("B9CDE4").Box(V(0, 0.16f, RoomR - 0.2f), V(0.72f, 0.32f, 0.5f), default, 0.05f).Box(V(0, RoomH - 0.14f, RoomR - 0.2f), V(0.72f, 0.28f, 0.5f), default, 0.05f);
                });
                if (i == 6) continue;
                // 기둥 사이의 둥근 거울
                kit.Within(Vector3.zero, i * 30f + 15f, () => kit.Within(V(0, 1.95f, RoomR - 0.12f), 180f, () =>
                {
                    kit.Use("glow#BFEFFF").Extrude(Vector3.zero, Kit.Disc(0.82f, 26, 1.35f), 0.04f, default, 0.01f);
                    kit.Use("paint").Tint("F2C14E").Tube(Enumerable.Range(0, 33).Select(k => { float a = k / 32f * Mathf.PI * 2f; return V(Mathf.Cos(a) * 0.84f, Mathf.Sin(a) * 0.84f * 1.35f, 0.04f); }).ToArray(), q => 0.07f, 7);
                }));
            }
            kit.Use("stone").Tint("9FB6CF").Ring(V(0, RoomH, 0), RoomR - 0.05f, 0.2f, default, 60, 8);
            kit.Use("paint").Surface(72, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = RoomR * Mathf.Cos(v * Mathf.PI / 2f); return V(Mathf.Sin(a) * r, RoomH + 2.6f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("7FA3CC"), Kit.Hex("2E4C80"), v), true, false, 1);
            for (int i = 0; i < 34; i++) { float a = i * 2.4f, v = 0.18f + 0.75f * ((i * 7 % 34) / 34f), r = RoomR * Mathf.Cos(v * Mathf.PI / 2f) * 0.97f; kit.Use("glow#E9FBFF").Ball(V(Mathf.Sin(a) * r, RoomH + 2.52f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r), 0.05f + 0.03f * (i % 3), 8, 6); }
            kit.Within(V(0, 0, RoomR + 0.06f), 180f, () =>
            {
                kit.Use("stone").Tint("DCE8F4").Extrude(V(0, 0, 0f), Kit.ArchLine(2.7f, 3.2f), 0.34f, default, 0.06f);
                kit.Use("glow#8FE6FF").Extrude(V(0, 0.02f, 0.3f), Kit.ArchLine(2f, 2.8f), 0.08f, default, 0.02f);
            });
        }

        // ---------- 거울 궁전 ----------

        static void PalaceGuardian(Transform sea)
        {
            var c = P(1112, 88);
            var hall = Group("거울 궁전 수호신전", sea, V(c.x, WorldLayout.Height(c.x, c.y), c.y), V(0, Yaw(1112, 88, 1052, 104), 0));
            var zone = hall.gameObject.AddComponent<WildZone>();
            zone.species = new SpeciesData[0];
            zone.props = new PropData[0];
            zone.creatureCount = 0;
            zone.radius = zone.propRadius = 12f;
            zone.guardian = Species("Water");
            zone.guardianPoint = Group("Guardian", hall, V(0, 1f, -1.5f));

            // 수호신이 떠난 산호 바위섬은 산호 군도 우두머리의 자리다
            var rock = Group("산호 뿔소라", sea, WorldLayout.OnGround(new Vector2(191f, 476f))).gameObject.AddComponent<WildZone>();
            rock.species = new[] { Species("Turban") };
            rock.props = new PropData[0];
            rock.creatureCount = 1;
            rock.radius = 5f;
            rock.alphaName = "산호 뿔소라";
            rock.minLevel = rock.maxLevel = 10;
        }

        // ---------- 물살 ----------

        static void SeaStreams(Transform sea)
        {
            var c = P(968, 152);
            var lift = Group("큰 샘", sea, V(c.x, WorldLayout.Lowest(c, 3f) + 2f, c.y)).gameObject.AddComponent<SpringLift>();
            lift.radius = 4.8f;
            lift.leap = 16f;
            var current = Group("돌아오는 해류", sea).gameObject.AddComponent<SeaCurrent>();
            current.path = CurrentLine(9f).ToArray();
            current.message = "돌아오는 해류를 탔습니다. 서쪽 얕은 바다까지 갑니다";
        }

        // ---------- 청자고둥 모래밭 ----------

        static void ConeSnails(Transform sea)
        {
            var field = Group("숨은 청자고둥", sea);
            var tube = Kit.Model("Cone Siphon", kit =>
            {
                kit.Use("paint").Tube(new[] { V(0, -0.5f, 0), V(0, 0.1f, 0), V(0.05f, 0.65f, 0.04f), V(0, 1.15f, 0) }, q => Mathf.Lerp(0.2f, 0.15f, q), 12, (u, v) => Mathf.FloorToInt(v * 7f) % 2 == 0 ? Kit.Hex("FF8FB4") : Kit.Hex("FFD0DD"));
                kit.Tint("FF6F9C").Ring(V(0, 1.15f, 0), 0.17f, 0.06f, default, 16, 7).Tint("7A2A48").Drum(V(0, 1.1f, 0), 0.13f, 0.03f, 12, 0f);
            }, false);
            var dart = Kit.Model("Cone Dart", kit => kit.Use("paint").Tint("FFF6E2").Rod(V(0, -0.7f, 0), V(0, 0.3f, 0), 0.05f, 0.02f, 7).Use("bright#FF5A8A").Ball(V(0, 0.3f, 0), V(0.09f, 0.17f, 0.09f), default, 9, 7), false);
            var drop = Kit.Model("Cone Pearl", kit => kit.Use("glow#CFF3FF").Ball(Vector3.zero, 0.3f, 18, 11).Use("paint").Tint("FFFFFF").Ball(V(-0.1f, 0.13f, 0.21f), V(0.07f, 0.05f, 0.03f), V(-28, -26, 0), 8, 5), false, q => Lamp(q, V(0, 0.5f, 0), Big.Hex("BFEFFF"), 4f, 4f));
            var bodies = new[] { "D9772E", "B5542E", "8A5CB0" }.Select((tone, k) => Kit.Model("Cone Snail " + k, kit =>
            {
                kit.Use("paint").Tint("FFC2CF").Ball(V(0, 0.16f, 0.35f), V(0.62f, 0.24f, 1.5f), default, 18, 9).Tint("FF9DB6").Ball(V(0, 0.34f, 1.5f), V(0.34f, 0.3f, 0.44f), default, 14, 9);
                foreach (int s in new[] { -1, 1 }) kit.Tint("FFC2CF").Rod(V(0.16f * s, 0.5f, 1.65f), V(0.26f * s, 0.86f, 1.8f), 0.05f, 0.045f, 7).Tint("2A2226").Ball(V(0.26f * s, 0.9f, 1.81f), 0.09f, 9, 7);
                kit.Within(V(0, 0.72f, -0.2f), V(-74f, 0, 0), Vector3.one * 0.42f, () => ConeShape(kit, tone));
            })).ToArray();
            int n = 0;
            foreach (var (x, z) in new[] { (198f, 707f), (213f, 706f), (206f, 712.5f), (191f, 703f), (221f, 702f), (213.5f, 694f), (203f, 720f), (229f, 708.5f) })
            {
                var t = Group("청자고둥 " + (n + 1), field, WorldLayout.OnGround(new Vector2(x, z)), V(0, n * 137f, 0));
                var snail = t.gameObject.AddComponent<ConeSnail>();
                snail.tube = Set(tube, Group("Tube", t, V(0, 0, 1.5f)), Vector3.zero).parent;
                snail.shell = Set(bodies[n % 3], Group("Shell", t, V(0, snail.buried, 0)), Vector3.zero).parent;
                snail.dart = Set(dart, t, V(0, 0.5f, 1.5f));
                var pearl = Group("Pearl", t, V(1.3f, 0.5f, 0.6f));
                Set(drop, pearl, Vector3.zero);
                snail.pearl = pearl.gameObject.AddComponent<ConePearl>();
                snail.pearl.kind = LandmarkKind.Door;
                snail.pearl.title = "물방울구슬";
                snail.pearl.point = pearl;
                snail.pearl.reach = 3f;
                snail.pearl.onMap = false;
                snail.pearl.snail = snail;
                n++;
            }
        }

        // ---------- 숨은 바다 동굴 ----------

        static void SeaTunnels(Transform sea)
        {
            var cave = Kit.Model("Sea Tunnel", kit =>
            {
                kit.Use("rock").Cave(4.8f, 4.3f, 2.1f, 8f, 31, "46567E", "9DB6CE", "7FA6B8", 0.3f, 13, 3f);
                kit.Use("glow#4FC6F0").Extrude(V(0, -0.2f, -2.9f), Kit.ArchLine(4.6f, 4.3f), 0.06f, default, 0.01f);
                kit.Use("glow#CFF8FF").Tube(Enumerable.Range(0, 50).Select(i => { float q = i / 49f, w = q * Mathf.PI * 5f; return V(Mathf.Cos(w) * q * 1.7f, 1.9f + Mathf.Sin(w) * q * 1.7f, -2.78f); }).ToArray(), q => 0.04f + 0.06f * q, 6);
                foreach (var (x, z, r) in new[] { (-4.7f, 1.4f, 1.3f), (4.9f, 1f, 1.5f) }) kit.Use("rock").Spire(V(x, -1.6f, z), r, r * 1.5f + 1.8f, 8, (int)(x * 7f + 90f), "45557C", "9CB4CC", 0.2f, V(0, x * 20f, 0), new[] { 1f, 1.05f, 0.86f, 0.5f, 0f });
            }, true, t => Lamp(t, V(0, 2f, 0.4f), Big.Hex("7FDCFF"), 10f, 8f));
            SeaTunnel Mouth(string title, float x, float z, float yaw, float reach)
            {
                var t = Group(title, sea, V(x, WorldLayout.Lowest(new Vector2(x, z), reach), z), V(0, yaw, 0));
                Set(cave, t, Vector3.zero);
                var mouth = Spot<SeaTunnel>(t, title, V(0, 0.8f, 2.2f), 3.4f, false);
                mouth.arrive = Group("Arrive", t, V(0, 0.8f, 5.2f));
                var w = mouth.arrive.position;
                mouth.arrive.position = V(w.x, WorldLayout.Height(w.x, w.z) + 0.4f, w.z);
                Bubbles(t, V(0, 1f, 0.6f), Mathf.Clamp(Depth(t.position), 1.5f, 14f), 1.4f, 5f, 0.6f);
                return mouth;
            }
            var deep = Mouth("깊은 구멍 바닥", 390.3f, 790.6f, 0f, 1.5f);
            var reef = Mouth("산호 군도 바다 동굴", 264f, 430f, 90f, 2.5f);
            deep.other = reef;
            reef.other = deep;
        }
    }
}
