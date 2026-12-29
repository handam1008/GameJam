using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 잿불 분지에서 할 일: 화구 문, 식은 돌 둘, 용암 건널목
    static partial class BigMapBuilder
    {
        // 월드 좌표로 잡는 땅 위 자리
        static Vector3 On(float x, float z, float lift = 0f) => WorldLayout.OnGround(new Vector2(x, z), lift);

        static void FirePlay(Transform fire)
        {
            CraterDoor(fire);
            SmithyStone(fire);
            GlassCave(fire);
            LavaCrossing(fire);
        }

        static GameObject CoolStoneModel(string name, string skin, string tone) => Kit.Model(name, kit =>
        {
            kit.Use(skin).Tint(tone).Lathe(V(0, -0.26f, 0), 44, Enumerable.Range(0, 17).Select(i => { float b = (i / 16f - 0.5f) * Mathf.PI, c = Mathf.Pow(Mathf.Cos(b), 0.5f), y = Mathf.Sign(b) * Mathf.Pow(Mathf.Abs(Mathf.Sin(b)), 0.62f); return Kit.P(Mathf.Max(0f, c) * 0.64f, 0.26f + y * 0.26f); }).ToArray());
            kit.Tint(skin == "paint" ? "3E3346" : tone).Ring(V(0, 0, 0), 0.63f, 0.035f, default, 44, 8);
            foreach (int s in new[] { -1, 1 }) kit.Within(V(0, 0.25f * s, 0), V(-90f * s, 0, 0), Vector3.one, () => SpiralIcon(kit, skin == "paint" ? "FFB25A" : tone, 0.36f, 2.4f));
        });

        static void CraterDoor(Transform fire)
        {
            // 정상 길 끝의 두 돌기둥 사이
            var p = P(328f + 47f * Mathf.Cos(-72f * Mathf.Deg2Rad), 398f + 47f * Mathf.Sin(-72f * Mathf.Deg2Rad));
            var t = Group("화구 문", fire, V(p.x, WorldLayout.Height(p.x, p.y), p.y), V(0, 18f, 0));
            var gate = Spot<CraterGate>(t, "화구 문", V(0, 0.3f, 3f), 5f);
            gate.before = Group("Edge", t).gameObject;
            gate.door = Group("Door", t);
            Set(Kit.Model("Crater Door", kit =>
            {
                // 굳은 용암 벽. 갈라진 틈으로 불빛이 샌다
                var random = new System.Random(12);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                kit.Use("paint").Tint("2B222B").Box(V(0, 3.6f, 0), V(7.4f, 9.4f, 0.9f), default, 0.2f, 0.94f);
                kit.Use("glow#FF6A20").Box(V(0, 3.4f, 0), V(7f, 8.6f, 1.1f), default, 0.05f, 0.94f);
                for (int row = 0; row < 6; row++)
                    for (int i = 0; i < 4; i++)
                    {
                        float w = 7.3f / 4f, x = (i - 1.5f) * w + (row % 2) * 0.3f - 0.15f;
                        foreach (int f in new[] { -1, 1 }) kit.Use("paint").Block(V(x, row * 1.42f + 0.1f, 0.56f * f), V(w - R(0.06f, 0.16f), 1.42f - R(0.06f, 0.14f), R(0.55f, 0.8f)), new[] { "4A3C46", "584853", "3E323D" }[(i * 2 + row) % 3], i * 5 + row * 7 + f, V(0, 0, R(-3f, 3f)), 0.3f, 0.07f);
                    }
                foreach (int f in new[] { -1, 1 })
                    foreach (int s in new[] { -1, 1 })
                        kit.Use("paint").Tint("8A7A94").Ring(V(1.55f * s, 3.1f, 1f * f), 0.9f, 0.17f, V(90, 0, 0), 48, 12).Tint("1B141C").Extrude(V(1.55f * s, 3.1f, 0.93f * f), Kit.Disc(0.8f, 48), 0.06f, V(0, f > 0 ? 0 : 180f, 0), 0.01f);
                foreach (int f in new[] { -1, 1 }) kit.Within(V(0, 5.6f, 1.02f * f), f > 0 ? 0f : 180f, () => SpiralIcon(kit, "FFB25A", 1.1f, 2.8f));
            }, false, q => Lamp(q, V(0, 3f, 3f), Big.Hex("FF7A2A"), 13f, 8f)), gate.door, Vector3.zero);
            Box(gate.door, V(0, 4f, 0), V(7.6f, 10f, 1.4f));
            var stone = CoolStoneModel("Cool Stone Lit", "bright#FFB25A", "FFFFFF");
            gate.stones = new[] { -1, 1 }.Select(s => { var one = Group("Stone", gate.door, V(1.55f * s, 3.1f, 1.06f), V(90, 0, 0)); Set(stone, one, Vector3.zero, 1.18f); return one.gameObject; }).ToArray();
            // 돌기둥 옆으로 돌아가지 못하게 잇는 바위
            Set(Kit.Model("Crater Wings", kit =>
            {
                var random = new System.Random(4);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 5; i++) kit.Use("paint").Rock(V(s * (6.2f + i * 1.7f), 1.6f - i * 0.5f, R(-0.6f, 0.4f) - i * 0.35f), V(R(1.5f, 1.9f), 6.2f - i * 0.6f + R(-0.6f, 0.6f), R(1.5f, 2f)), "2A2129", "6A5661", i * 3 + s + 5, V(R(-5f, 5f), R(0, 90), -s * R(0f, 7f)), 0.16f, null, 38, 28);
            }, true), t, Vector3.zero);
        }

        static CoolStone Stone(Transform at, int number, int hits, Vector3 step, float reach)
        {
            var spot = Spot<CoolStone>(at, "식은 돌", step, reach, false);
            spot.number = number;
            spot.hits = hits;
            spot.before = Group("Stone", at).gameObject;
            Set(CoolStoneModel("Cool Stone", "paint", "6A5D70"), spot.before.transform, Vector3.zero);
            if (hits > 0)
            {
                spot.glow = Group("Hot", spot.before.transform);
                Set(CoolStoneModel("Cool Stone Hot", "bright#FF7A2A", "FFFFFF"), spot.glow, Vector3.zero, 1.06f);
                Lamp(spot.glow, V(0, 0.8f, 0.4f), Big.Hex("FF7A2A"), 6f, 5f);
            }
            return spot;
        }

        static void SmithyStone(Transform fire)
        {
            // 폐허의 모루 위
            var t = Beside("대장간 모루", fire, 158, 494, Yaw(158, 494, 184, 500), 5f, -0.03f);
            Stone(Group("모루 위의 돌", t, V(2.4f, 2.93f, -1.1f)), 0, 3, V(-1.9f, -2.5f, 1.2f), 3.4f);
        }

        // ---------- 검은 유리 동굴 ----------

        static void GlassCave(Transform fire)
        {
            var at = P(500.6f, 257.6f);
            var t = Group("유리 동굴 안쪽", fire, V(at.x, 22f, at.y), V(0, -90f, 0));
            var way = Set(Kit.Model("Glass Cave Way", kit =>
            {
                kit.Use("glow#A78BFF").Extrude(V(0, -0.2f, 0), Kit.ArchLine(2.7f, 3.3f), 0.06f, default, 0.01f);
                kit.Use("shell").Tint("1C152B").Extrude(V(0, -0.2f, 0.05f), Kit.ArchLine(2.3f, 3f), 0.06f, default, 0.01f);
                for (int i = 0; i < 3; i++) kit.Use("glow#E6DAFF").Extrude(V(0, 0.5f + i * 0.72f, 0.13f), Kit.Disc(0.2f - i * 0.04f, 4), 0.03f, V(0, 0, 45f), 0.01f);
            }, false, q => Lamp(q, V(0, 1.6f, 1.4f), Big.Hex("A78BFF"), 7f, 6f)), t, V(0, 0, -4.9f));
            var door = Spot<HouseDoor>(way, "검은 유리 동굴 안쪽", V(0, 0.7f, 2.2f), 2.8f);
            door.before = Group("Edge", way).gameObject;
            door.room = GlassRoom().GetComponent<HouseRoom>();
        }

        static void GlassShell(Kit kit)
        {
            // 바닥 아래로 용암이 흐르고, 벽은 깎인 흑요석이다
            kit.Use("paint").Tint("1A1016").Drum(V(0, -0.5f, 0), RoomR + 0.4f, 0.12f, 48, 0.02f);
            foreach (var (z0, z1) in new[] { (2.6f, 6.4f), (-6.4f, -3.9f) })
                kit.Use("paint").Tint("3A2F55").Box(V(0, -0.1f, (z0 + z1) / 2f), V(12.6f, 0.2f, z1 - z0), default, 0.03f);
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("2A2140").Box(V(3.42f * s, -0.12f, -0.65f), V(0.22f, 0.14f, 6.6f), default, 0.03f);
            Vector3 foot_(float a) => Quaternion.Euler(0, a, 0) * V(0, 0, RoomR + 0.2f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f, h = RoomH + 0.6f;
                if (i == 0) { kit.Within(V(0, 0, RoomR + 0.2f), 0f, () => kit.Use("shell").Tint("2C2346").Box(V(0, 3.75f, 0), V(1.9f, 1.3f, 0.5f), default, 0.06f)); continue; }
                kit.Within(Quaternion.Euler(0, a, 0) * V(0, 0, RoomR + 0.2f), a, () => kit.Use("shell").Tint(i % 3 == 0 ? "3A2E5C" : i % 3 == 1 ? "2C2346" : "463968").Box(V(0, h / 2f, 0), V(1.82f, h, 0.5f + 0.16f * (i % 2)), V(0, i % 2 == 0 ? 4f : -4f, 0), 0.06f));
                if (i % 4 == 2 && i != 10 && i != 14)
                {
                    var foot = Quaternion.Euler(0, a, 0);
                    for (int k = 0; k < 6; k++) kit.Use(k % 3 == 0 ? "gem#8A5CFF" : "gem#2A1B55").Crystal(foot * V((k - 2.5f) * 0.3f, -0.15f, RoomR - 0.4f - 0.18f * (k % 2)), 0.13f + 0.07f * (k * 5 % 3), 0.7f + 0.55f * (k * 7 % 4), k % 3 == 0 ? "7A52E6" : "1C152B", k % 3 == 0 ? "F2EAFF" : "9A86DC", i + k * 3, V(-14f + k * 2f, a, (2.5f - k) * -9f), 6, 0.62f);
                }
                if (i % 2 == 1) kit.Within(foot_(a), a, () => kit.Use("glow#6A48D8").Box(V(0.93f, RoomH / 2f + 0.3f, -0.26f), V(0.035f, RoomH + 0.4f, 0.05f), default, 0.012f));
            }
            kit.Use("paint").Surface(48, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = (RoomR + 0.1f) * Mathf.Cos(v * Mathf.PI / 2f); return V(Mathf.Sin(a) * r, RoomH + 0.4f + 2.4f * Mathf.Sin(v * Mathf.PI / 2f), Mathf.Cos(a) * r); }, (u, v) => Color.Lerp(Kit.Hex("3A2E5C"), Kit.Hex("120C1E"), v), true, false, -1);
            kit.Within(V(0, 0, RoomR + 0.02f), 180f, () => kit.Use("paint").Tint("5B4A86").Extrude(V(0, 0, 0f), Kit.ArchLine(2.8f, 3.3f), 0.36f, default, 0.07f).Use("glow#C9B4FF").Extrude(V(0, 0.02f, 0.32f), Kit.ArchLine(2f, 2.8f), 0.08f, default, 0.02f));
        }

        static GameObject GlassRoom()
        {
            const int n = 5;
            const float cell = 1.3f, front = 2.6f, seen = 0.56f;
            var made = Room("Glass Cave", "3A2F55", kit =>
            {
                // 뒷벽의 큰 거울
                kit.Use("paint").Tint("8A78C8").Box(V(0, 2.2f, -5.86f), V(3.5f, 3.5f, 0.2f), default, 0.08f).Tint("0E0A18").Box(V(0, 2.2f, -5.76f), V(3.1f, 3.1f, 0.1f), default, 0.02f);
                for (int i = 0; i < n * n; i++) kit.Use("paint").Tint((i + i / n) % 2 == 0 ? "2A2140" : "221A35").Box(V((i % n - 2) * seen, 0.8f + (n - 0.5f - i / n) * seen, -5.7f), V(seen - 0.06f, seen - 0.06f, 0.03f), default, 0.02f);
                // 돌이 놓인 단
                kit.Use("paint").Tint("5B4A86").Drum(V(0, 0, -4.8f), 0.74f, 0.2f, 40, 0.05f).Tint("7A66B8").Drum(V(0, 0.2f, -4.8f), 0.6f, 0.16f, 40, 0.05f).Tint("C9B4FF").Ring(V(0, 0.2f, -4.8f), 0.66f, 0.025f, default, 40, 6);
                for (int i = 0; i < 7; i++) kit.Use("gem#2A1B55").Crystal(V(0, -0.1f, -4.8f) + Quaternion.Euler(0, 100f + i * 26f, 0) * V(0, 0, 0.95f), 0.12f + 0.04f * (i % 3), 0.6f + 0.25f * (i * 3 % 4), "1C152B", "B79CFF", i + 50, V(12f, 100f + i * 26f, 0), 6, 0.62f);
            }, t =>
            {
                var path = t.gameObject.AddComponent<MirrorPath>();
                path.columns = path.rows = n; path.cell = cell; path.front = front; path.mirrorCell = seen;
                var tile = Kit.Model("Glass Tile", kit => kit.Use("shell").Tint("51437A").Box(V(0, -0.07f, 0), V(cell - 0.08f, 0.14f, cell - 0.08f), default, 0.05f).Tint("6C5C9C").Box(V(0, 0.004f, 0), V(cell - 0.5f, 0.012f, cell - 0.5f), V(0, 45f, 0), 0.004f), false);
                var glint = Kit.Model("Glass Glint", kit => kit.Use("bright#B79CFF").Box(Vector3.zero, V(seen - 0.1f, seen - 0.1f, 0.04f), default, 0.02f), false);
                path.tiles = Enumerable.Range(0, n * n).Select(i => Set(tile, t, V((i % n - 2) * cell, 0, front - (i / n + 0.5f) * cell))).ToArray();
                path.mirror = Group("Mirror", t, V(0, 0.8f, -5.7f));
                path.glints = Enumerable.Range(0, n * n).Select(i => Set(glint, path.mirror, V((i % n - 2) * seen, (n - 0.5f - i / n) * seen, 0.03f)).gameObject).ToArray();
                path.self = Set(Kit.Model("Glass Self", kit => kit.Use("bright#FFC94A").Ball(Vector3.zero, V(0.11f, 0.11f, 0.05f), default, 14, 8), false), t, V(0, 0.8f, -5.6f));
                path.start = Group("Start", t, V(0, 0.05f, 4f));
                Stone(Group("거울 끝의 돌", t, V(0, 0.62f, -4.8f)), 1, 0, V(0, -0.5f, 0.9f), 1.7f);
                var lava = new LavaSheet();
                lava.Pool(V(0, -0.17f, 0), Enumerable.Range(0, 48).Select(i => new Vector2(Mathf.Cos(i * Mathf.PI / 24f), Mathf.Sin(i * Mathf.PI / 24f)) * (RoomR + 0.3f)).ToArray(), 0f, 0f, 0.2f, 1.6f, 8);
                lava.Put("Glass Lava", t);
                Sparks(t, V(0, 0.2f, -0.6f), V(11f, 0.3f, 6f), Palette.Fire, 9f, 0.06f, 0.8f, 3f);
                Lamp(t, V(0, 1.4f, -4.4f), Big.Hex("B79CFF"), 7f, 6f);
                Lamp(t, V(0, 0.5f, -0.6f), Big.Hex("FF6A20"), 7f, 3f);
            }, GlassShell, "C9B4FF");
            var room = made.GetComponent<HouseRoom>();
            room.light_ = new Color(0.8f, 0.74f, 1f);
            room.brightness = 0.55f;
            room.above = new Color(0.3f, 0.26f, 0.42f);
            room.around = new Color(0.28f, 0.22f, 0.36f);
            room.below = new Color(0.32f, 0.16f, 0.14f);
            EditorUtility.SetDirty(made);
            return made;
        }

        // ---------- 용암 건널목 ----------

        static float SlabRim(float a)
        {
            float sum = 0f;
            for (int i = 0; i < 7; i++) { float c = Mathf.Cos(a - i * Mathf.PI * 2f / 7f - 0.3f * Mathf.Sin(i * 2.3f)); if (c > 0.05f) sum += Mathf.Exp(-11f * (1.38f + 0.14f * Mathf.Sin(i * 4.1f)) / c / 1.5f); }
            return Mathf.Min(1.72f, -Mathf.Log(sum) / 11f * 1.5f);
        }

        // 가운데에서 가장자리로 갈라진 금
        static void Cracks(Kit kit, string skin, string tone, float wide, float lift)
        {
            kit.Use(skin).Tint(tone);
            var random = new System.Random(6);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            kit.Within(V(0, lift, 0), Vector3.zero, V(1f, 0.3f, 1f), () =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f + R(-12f, 12f), bend = R(-26f, 26f);
                    Vector3 At(float turn, float r) => Quaternion.Euler(0, turn, 0) * V(0, 0, r);
                    float reach = SlabRim(a * Mathf.Deg2Rad) * 0.93f;
                    var path = Smooth(new[] { At(a, 0.05f), At(a + bend * 0.5f, reach * 0.3f), At(a - bend * 0.35f, reach * 0.56f), At(a + bend * 0.2f, reach * 0.8f), At(a, reach) }, 0.07f);
                    kit.Tube(path, q => wide * (1.15f - q * 0.45f), 8);
                    float side = i % 2 == 0 ? 1f : -1f;
                    kit.Tube(Smooth(new[] { path[path.Count * 2 / 5], At(a + side * 17f, reach * 0.66f), At(a + side * 27f, reach * 0.9f) }, 0.07f), q => wide * (0.8f - q * 0.45f), 8);
                }
            });
        }

        static void LavaCrossing(Transform fire)
        {
            // 화덕마을 위쪽, 두 둑이 모두 낮은 곳
            var way = V(-0.9f, 0, 0.43f).normalized;
            var t = Group("용암 건널목", fire, V(-516f, 9.72f, 336f), V(0, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0));
            var slabs = t.gameObject.AddComponent<LavaSlabs>();
            var slab = Kit.Model("Lava Slab", kit =>
            {
                // 식어 굳은 용암 덩이. 물 밑은 아직 달아 있다
                kit.Use("paint").Surface(56, 24, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, rim = SlabRim(a), g = KitShapes.Bumps(V(Mathf.Cos(a) * v * 3f, 2f, Mathf.Sin(a) * v * 3f));
                    if (v < 0.6f) { float k = v / 0.6f; return V(Mathf.Sin(a) * rim * k * 0.96f, 0.03f * (1f - k * k) + g * 0.07f - 0.05f * Mathf.Pow(k, 8f), Mathf.Cos(a) * rim * k * 0.96f); }
                    float d = (v - 0.6f) / 0.4f, r = rim * (d < 0.25f ? Mathf.Lerp(0.96f, 1.04f, d * 4f) : Mathf.Lerp(1.04f, 0.72f, (d - 0.25f) / 0.75f)) * (1f + 0.06f * KitShapes.Bumps(V(Mathf.Cos(a) * 3f, d * 5f, Mathf.Sin(a) * 3f)));
                    return V(Mathf.Sin(a) * r, -0.05f - Mathf.Pow(d, 1.4f) * 1.7f, Mathf.Cos(a) * r);
                }, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, g = KitShapes.Bumps(V(Mathf.Cos(a) * v * 5f, 7f, Mathf.Sin(a) * v * 5f));
                    var top = Color.Lerp(Kit.Hex("4B3E49"), Kit.Hex("8C7883"), Mathf.Clamp01(0.45f + g * 1.4f));
                    return v < 0.62f ? top : Color.Lerp(Kit.Hex("3B2F38"), Kit.Hex("E8531C"), Mathf.Clamp01((v - 0.68f) * 5f));
                }, true, false, 1);
                Cracks(kit, "paint", "1B1218", 0.045f, 0.012f);
            }, true);
            var hot = Kit.Model("Lava Slab Hot", kit =>
            {
                // 가운데서 번지는 달아오른 금
                Cracks(kit, "bright#FF5A18", "FFFFFF", 0.085f, 0.03f);
                Cracks(kit, "bright#FFD257", "FFFFFF", 0.036f, 0.055f);
                kit.Use("bright#FF7A2A").Tube(Enumerable.Range(0, 73).Select(i => { float a = i * Mathf.PI / 36f, r = SlabRim(a) * 0.97f; return V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); }).ToArray(), q => 0.05f, 8, null, false);
            }, false, q =>
            {
                Decal(q, V(0, 0.07f, 0), 3.5f, Big.Glow("SlabHeat", 0, 1.1f, Kit.Hex("FF6A20"), 0.42f, true)).name = "Heat";
                Decal(q, V(0, 0.075f, 0), 2.1f, Big.Glow("SlabHeatCore", 0, 1f, Kit.Hex("FFB03A"), 0.26f, true)).name = "Core";
            });
            slabs.radius = 1.5f;
            slabs.glows = new[] { (-4.1f, 0.5f), (-1.35f, -0.8f), (1.35f, 0.8f), (4.1f, -0.5f) }.Select((q, i) =>
            {
                var one = Set(slab, t, V(q.Item2, 0, q.Item1), 1f, i * 37f);
                return Set(hot, one, V(0, 0.02f, 0));
            }).ToArray();
            // 양쪽 둑의 화로가 건너는 곳을 알려 준다
            foreach (var (z, x) in new[] { (-7.4f, 2.6f), (-7.4f, -2.6f), (7.4f, 2.6f), (7.4f, -2.6f) })
            {
                var spot = t.TransformPoint(V(x, 0, z));
                Set(Kit.Model("Crossing Brazier", kit => Brazier(kit, Vector3.zero, 0.9f), true, q => Lamp(q, V(0, 2f, 0), Big.Hex("FF8A2E"), 8f, 5f)), fire, On(spot.x, spot.z, -0.1f));
            }
        }
    }
}
