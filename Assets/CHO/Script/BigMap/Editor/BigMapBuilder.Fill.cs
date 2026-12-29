using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 마을을 북적거리게 채우는 집과 물건. 자리는 땅, 길, 나무를 재서 고른 것이다
    static partial class BigMapBuilder
    {
        // ---------- 버섯마을 ----------

        static House Cottage(string roof, string shutter, int seed, bool turned = false, float w = 5.6f) => new House
        {
            w = w, d = 5f, stone = 2.6f, timber = 0f, roof = roof, wall = "FFF1D6", beam = "8D6244", shutter = shutter, trim = "7A5238", turned = turned, porch = seed % 2 == 0, seed = seed, chimney = seed % 3 == 0 ? -1 : 1,
            body = "EFE0C0", corner = "B4A79B", foot = "A3988F", bricks = new[] { "D9C7A4", "C9B690", "F7EBD0", "BFAE8E" }
        };

        static GameObject Barn() => Kit.Model("Meadow Barn", kit =>
        {
            const float w = 8.4f, d = 6.6f, h = 3.9f;
            kit.Use("stone").Tint("A3988F").Box(V(0f, -0.5f, 0f), V(w + 0.5f, 1.5f, d + 0.5f), default, 0.1f);
            kit.Use("wood").Tint("B8432E").Box(V(0f, h / 2f + 0.2f, 0f), V(w, h, d), default, 0.04f);
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? w : d, deep = (side % 2 == 0 ? d : w) / 2f;
                kit.Within(Vector3.zero, side * 90f, () =>
                {
                    int n = Mathf.RoundToInt(wide / 0.52f);
                    for (int i = 0; i < n; i++) kit.Use("wood").Tint(i % 3 == 0 ? "C44C36" : i % 3 == 1 ? "B03E2B" : "BC4730").Box(V(-wide / 2f + (i + 0.5f) * wide / n, h / 2f + 0.25f, deep), V(wide / n * 0.94f, h - 0.1f, 0.12f), default, 0.02f);
                    kit.Use("paint").Tint("FFF4DC");
                    foreach (int s in new[] { -1, 1 }) kit.Box(V(s * (wide / 2f - 0.05f), h / 2f + 0.25f, deep + 0.04f), V(0.26f, h, 0.16f), default, 0.02f);
                    kit.Box(V(0f, 0.36f, deep + 0.05f), V(wide, 0.24f, 0.14f), default, 0.02f).Box(V(0f, h + 0.1f, deep + 0.05f), V(wide, 0.24f, 0.14f), default, 0.02f);
                });
            }
            kit.Within(V(0f, h + 0.2f, 0f), 90f, () => { TileRoof(kit, V(0f, -0.28f, 0f), d + 1.5f, w + 1.5f, 4f, "C9A256", 17, "8D6244", 6); GableEnd(kit, Vector3.zero, d / 2f, w, 3.7f, "B8432E", "FFF4DC"); });
            // 큰 문, 다락문, 도르래
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("9A3524").Box(V(s * 0.95f, 1.7f, d / 2f + 0.12f), V(1.8f, 3f, 0.12f), default, 0.03f).Use("paint").Tint("FFF4DC");
                foreach (float y in new[] { 0.3f, 1.7f, 3.1f }) kit.Box(V(s * 0.95f, y, d / 2f + 0.2f), V(1.8f, 0.18f, 0.08f), default, 0.02f);
                foreach (float x in new[] { 0.12f, 1.78f }) kit.Box(V(s * x, 1.7f, d / 2f + 0.2f), V(0.18f, 3f, 0.08f), default, 0.02f);
                kit.Beam(V(s * 0.2f, 0.35f, d / 2f + 0.21f), V(s * 1.7f, 1.65f, d / 2f + 0.21f), 0.07f, 0.16f).Beam(V(s * 1.7f, 1.75f, d / 2f + 0.21f), V(s * 0.2f, 3.05f, d / 2f + 0.21f), 0.07f, 0.16f);
            }
            kit.Use("glow#FFC94A").Box(V(0f, h + 1.4f, d / 2f + 0.02f), V(1.1f, 1.1f, 0.1f), default, 0.02f).Use("paint").Tint("FFF4DC").Box(V(0f, h + 1.4f, d / 2f + 0.1f), V(0.1f, 1.2f, 0.08f), default, 0.01f).Box(V(0f, h + 1.4f, d / 2f + 0.1f), V(1.2f, 0.1f, 0.08f), default, 0.01f);
            foreach (int s in new[] { -1, 1 }) kit.Box(V(s * 0.62f, h + 1.4f, d / 2f + 0.08f), V(0.16f, 1.4f, 0.12f), default, 0.02f).Box(V(0f, h + 1.4f + s * 0.62f, d / 2f + 0.08f), V(1.4f, 0.16f, 0.12f), default, 0.02f);
            Hay(kit, V(3f, 0f, d / 2f + 1.2f), 20f); Hay(kit, V(-3.3f, 0f, d / 2f + 1f), -14f); Barrel(kit, V(-1.9f - 2.7f, 0f, 1.4f), 0.5f, 1.1f);
        }, true);

        static void Hay(Kit kit, Vector3 at, float yaw, float size = 1f) => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint("DDB75A").Box(V(0f, 0.42f, 0f) * size, V(1.5f, 0.84f, 0.95f) * size, default, 0.1f);
            kit.Use("paint").Tint("B5813C"); foreach (float x in new[] { -0.4f, 0.4f }) kit.Box(V(x, 0.42f, 0f) * size, V(0.07f, 0.88f, 0.99f) * size, default, 0.03f);
            for (int i = 0; i < 6; i++) kit.Tint(i % 2 == 0 ? "EBCB74" : "CFA548").Box(V(-0.6f + i * 0.24f, 0.86f, (i * 7 % 5 - 2) * 0.16f) * size, V(0.04f, 0.03f, 0.42f) * size, V(0f, i * 53f, 0f), 0f);
        });

        static GameObject HayPile() => Kit.Model("Meadow Hay", kit => { Hay(kit, V(-0.8f, 0f, 0f), 6f); Hay(kit, V(0.9f, 0f, 0.2f), -10f); Hay(kit, V(0.05f, 0.84f, 0.1f), 20f); kit.Use("wood").Tint("8D6244").Rod(V(1.7f, 0f, -0.9f), V(1.2f, 2f, -0.4f), 0.04f, 0.035f, 6); foreach (int i in new[] { -1, 0, 1 }) kit.Use("paint").Tint("6E6470").Rod(V(1.2f + i * 0.1f, 2f, -0.4f), V(1.12f + i * 0.13f, 2.42f, -0.32f), 0.02f, 0.015f, 5); }, true);

        static GameObject Laundry(string name, string[] cloth) => Kit.Model(name, kit =>
        {
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("8D6244").Rod(V(s * 2.2f, -0.4f, 0f), V(s * 2.2f, 2.3f, 0f), 0.09f, 0.07f, 8).Box(V(s * 2.2f, 2.2f, 0f), V(0.12f, 0.12f, 0.9f), default, 0.02f);
            foreach (float z in new[] { -0.35f, 0.35f })
            {
                kit.Use("paint").Tint("E9DEC4").Tube(Enumerable.Range(0, 9).Select(i => V(-2.2f + i * 0.55f, 2.2f - 0.6f * (i / 8f) * (1f - i / 8f), z)).ToArray(), q => 0.02f, 5);
                for (int i = 0; i < 4; i++)
                {
                    float x = -1.55f + i * 1.02f + z * 0.3f, h = 0.8f + (i * 3 + (z > 0 ? 1 : 0)) % 3 * 0.18f;
                    foreach (int face in new[] { -1, 1 }) kit.Tint(cloth[(i + (z > 0 ? 2 : 0)) % cloth.Length]).Surface(6, 6, (u, v) => V(x + (u - 0.5f) * 0.82f, 2.08f - v * h, z + 0.09f * Mathf.Sin(u * 6f + v * 2f + i) * v), null, false, false, face);
                }
            }
            kit.Use("wood").Tint("B98A5E").Lathe(V(0.6f, 0f, 1.1f), 14, new[] { Kit.P(0f, 0f), Kit.P(0.38f, 0f), Kit.P(0.5f, 0.42f), Kit.P(0.42f, 0.42f), Kit.P(0.34f, 0.2f), Kit.P(0f, 0.2f) });
            kit.Use("paint").Tint("FFFFFF").Ball(V(0.6f, 0.36f, 1.1f), V(0.36f, 0.2f, 0.36f), default, 10, 6);
        }, false, p => Box(p, V(0f, 1.1f, 0f), V(4.6f, 2.2f, 0.8f)));

        static GameObject Hives() => Kit.Model("Bee Hives", kit =>
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.25f;
                kit.Use("wood").Tint("8D6244").Box(V(x, 0.3f, 0f), V(0.95f, 0.14f, 0.95f), default, 0.03f); foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Box(V(x + s * 0.36f, 0.02f, e * 0.36f), V(0.1f, 0.6f, 0.1f), default, 0.01f);
                for (int k = 0; k < 6; k++) { float r = 0.5f * Mathf.Sqrt(1f - k * k / 40f); kit.Use("wood").Tint(k % 2 == 0 ? "E8BE5A" : "D6A845").Ring(V(x, 0.48f + k * 0.17f, 0f), r - 0.06f, 0.12f, default, 18, 7); }
                kit.Tint("E8BE5A").Ball(V(x, 0.86f, 0f), V(0.42f, 0.62f, 0.42f), default, 14, 8).Tint("C99636").Ball(V(x, 1.52f, 0f), 0.1f, 8, 6);
                kit.Use("paint").Tint("4A3122").Extrude(V(x, 0.62f, 0.5f), Kit.Disc(0.11f, 10), 0.06f, default, 0.01f);
            }
        }, false, p => { Box(p, V(0f, 0.8f, 0f), V(3.6f, 1.6f, 1f)); Sparks(p, V(0f, 1.4f, 0.5f), V(3.4f, 0.9f, 1.4f), Kit.Hex("FFC83A"), 5f, 0.09f, 0.3f, 3f); });

        static GameObject HandCart(string name, string load, string body = "B98A5E") => Kit.Model(name, kit =>
        {
            kit.Use("wood").Tint(body).Box(V(0f, 0.82f, 0f), V(1.5f, 0.12f, 2.2f), default, 0.03f);
            foreach (int s in new[] { -1, 1 }) { kit.Box(V(s * 0.74f, 1.06f, 0f), V(0.09f, 0.46f, 2.2f), V(0f, 0f, -s * 9f), 0.02f).Box(V(0f, 1.06f, s * 1.08f), V(1.5f, 0.46f, 0.09f), default, 0.02f); kit.Tint("8D6244").Rod(V(s * 0.5f, 0.8f, 1f), V(s * 0.42f, 1f, 2.5f), 0.06f, 0.05f, 7); }
            kit.Rod(V(-0.5f, 1f, 2.45f), V(0.5f, 1f, 2.45f), 0.05f, 0.05f, 7).Box(V(0f, 0.36f, 0.9f), V(0.1f, 0.8f, 0.1f), default, 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("7A5238").Ring(V(s * 0.9f, 0.58f, -0.3f), 0.54f, 0.07f, V(0f, 0f, 90f), 22, 7);
                for (int i = 0; i < 4; i++) kit.Box(V(s * 0.9f, 0.58f, -0.3f), V(0.07f, 1.05f, 0.08f), V(i * 45f, 0f, 0f), 0.01f);
                kit.Tint("F2C14E").Ball(V(s * 0.96f, 0.58f, -0.3f), 0.12f, 9, 6);
            }
            string[] tones = load == "flowers" ? new[] { "FF8FB0", "FFD35C", "FFFFFF", "C79BFF", "FF7A5C" } : load == "pumpkins" ? new[] { "F28A3A", "E9762A", "F6A24A" } : new[] { "C6E27A", "E8483C", "F28A3A", "7DBB4B" };
            for (int i = 0; i < 20; i++)
            {
                float x = -0.52f + (i % 4) * 0.35f, z = -0.85f + (i / 4) * 0.42f, r = load == "flowers" ? 0.15f : load == "pumpkins" ? 0.25f : 0.21f;
                if (load == "flowers") kit.Use("paint").Tint(i % 2 == 0 ? "5FA24C" : "6DB058").Ball(V(x, 1.18f, z), V(0.24f, 0.2f, 0.24f), default, 8, 5);
                kit.Use("paint").Tint(tones[i * 7 % tones.Length]).Ball(V(x, 1.22f + r * 0.6f + (i % 3) * 0.05f, z), V(r, r * 0.84f, r), default, 9, 6);
            }
        }, true);

        static GameObject FlowerTub(string name, string[] petals, string tub = "B98A5E") => Kit.Model(name, kit =>
        {
            kit.Use("wood").Tint(tub).Lathe(V(0f, -0.2f, 0f), 18, new[] { Kit.P(0f, 0f), Kit.P(1.05f, 0f), Kit.P(1.22f, 0.75f), Kit.P(1.08f, 0.75f), Kit.P(1.04f, 0.6f), Kit.P(0f, 0.62f) });
            kit.Use("paint").Tint("6E6470").Ring(V(0f, 0.12f, 0f), 1.12f, 0.04f, default, 24, 5, 1.5f).Tint("6B4A32").Drum(V(0f, 0.36f, 0f), 1.04f, 0.08f, 18, 0.01f);
            var random = new System.Random(name.Length);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = 0.95f * Mathf.Sqrt((i + 0.5f) / 26f), h = 0.75f + (1f - r) * 0.42f + 0.16f * (float)random.NextDouble();
                kit.Tint(i % 2 == 0 ? "5FA24C" : "77B85A").Ball(V(Mathf.Cos(a) * r, h - 0.22f, Mathf.Sin(a) * r), V(0.22f, 0.2f, 0.22f), default, 7, 5);
                kit.Tint(petals[i % petals.Length]).Ball(V(Mathf.Cos(a) * r * 1.04f, h, Mathf.Sin(a) * r * 1.04f), V(0.17f, 0.12f, 0.17f), default, 8, 5).Tint("FFE08A").Ball(V(Mathf.Cos(a) * r * 1.04f, h + 0.1f, Mathf.Sin(a) * r * 1.04f), 0.06f, 6, 4);
            }
        }, true);

        static GameObject PicnicTable(string name, string cap) => Kit.Model(name, kit =>
        {
            kit.Use("paint").Tint("FFF1D6").Rod(V(0f, -0.3f, 0f), V(0f, 2.7f, 0f), 0.14f, 0.1f, 10);
            kit.Cap(V(0f, 2.55f, 0f), 1.9f, 1.1f, cap, "EFD9A9", "FFF8E6", 9, 0.15f, cap.Length + 3, 0.12f);
            kit.Use("wood").Tint("B98A5E").Drum(V(0f, 0.86f, 0f), 1.05f, 0.14f, 20, 0.04f);
            for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0f, i * 90f + 45f, 0f) * V(0f, 0f, 1.55f); kit.Use("wood").Tint("8D6244").Drum(o + V(0f, -0.1f, 0f), 0.3f, 0.52f, 12, 0.04f, 0.26f).Use("paint").Tint(i % 2 == 0 ? "E8603C" : "F6C445").Ball(o + V(0f, 0.46f, 0f), V(0.32f, 0.1f, 0.32f), default, 12, 6); }
            kit.Use("paint").Tint("FFFDF2").Drum(V(0.4f, 1f, 0.2f), 0.22f, 0.05f, 12, 0.02f).Tint("E9A23A").Ball(V(0.4f, 1.12f, 0.2f), V(0.15f, 0.1f, 0.15f), default, 9, 6).Tint("6FB7EE").Drum(V(-0.35f, 1f, -0.25f), 0.12f, 0.24f, 10, 0.03f);
        }, true);

        static void MeadowFill(Transform t)
        {
            string[] mixed = { "FF8FB0", "FFD35C", "FFFFFF", "C79BFF", "FF7A5C" };
            var kinds = new Dictionary<string, GameObject[]>
            {
                ["A"] = new[] { MushroomHouse("Mushroom Home Yellow", "E8B830", 0.92f, 41), MushroomHouse("Mushroom Home Blue", "4C8FD6", 0.86f, 42), MushroomHouse("Mushroom Home Red", "D9423A", 0.94f, 43), MushroomHouse("Mushroom Home Mint", "4FB59A", 0.88f, 44), MushroomHouse("Mushroom Home Orange", "E8823A", 0.9f, 45), MushroomHouse("Mushroom Home Violet", "9A6AD0", 0.87f, 46) },
                ["B"] = new[] { MushroomHouse("Mushroom Hut Pink", "E07BA6", 0.72f, 51, null, false), MushroomHouse("Mushroom Hut Orange", "F09A3C", 0.7f, 52, null, false), MushroomHouse("Mushroom Hut Green", "6FB04A", 0.74f, 53, null, false), MushroomHouse("Mushroom Hut Sky", "6FB7E6", 0.7f, 54, null, false) },
                ["cot"] = new[] { EmberHouse("Meadow Cottage Straw", Cottage("D9B45C", "5F9A5A", 71)), EmberHouse("Meadow Cottage Red", Cottage("D2604A", "4C8FD6", 72, true, 5.2f)), EmberHouse("Meadow Cottage Blue", Cottage("6C93C4", "E8923A", 73)), EmberHouse("Meadow Cottage Moss", Cottage("8DAA55", "C4553F", 74, false, 6f)) },
                ["barn"] = new[] { Barn() },
                ["stall"] = new[] { Stall("Stall Meadow Blue", "5AA0DC", "FFF4E0"), Stall("Stall Meadow Green", "7DBB5A", "FFF4E0", "A87A50", new[] { "FF8FB0", "FFD35C", "FFFFFF", "C79BFF" }), Stall("Stall Meadow Yellow", "F2B83C", "FFF4E0", "B98A5E", new[] { "E2A95A", "F0CC86", "C98A4A", "FFF1D6" }) },
                ["hay"] = new[] { HayPile() },
                ["wash"] = new[] { Laundry("Laundry A", new[] { "FFFFFF", "F2A0B4", "8FC4EC", "FFE08A" }), Laundry("Laundry B", new[] { "A8D88A", "FFFFFF", "F6B070", "C7B0F0" }) },
                ["bees"] = new[] { Hives() },
                ["cart"] = new[] { HandCart("Cart Flowers", "flowers"), HandCart("Cart Harvest", "greens", "A87A50"), HandCart("Cart Pumpkins", "pumpkins") },
                ["bed"] = new[] { FlowerTub("Flower Tub", mixed), FlowerTub("Flower Tub Pink", new[] { "FF8FB0", "FFC2D4", "FFFFFF" }, "D9B48A"), FlowerTub("Flower Tub Sunny", new[] { "FFD35C", "FF9A4A", "FFF1A8" }, "8D6244") },
                ["table"] = new[] { PicnicTable("Picnic Red", "D9423A"), PicnicTable("Picnic Blue", "4C8FD6") }
            };
            var turn = new Dictionary<string, int>();
            foreach (var (kind, x, y, yaw) in MeadowSpots)
            {
                int k = turn.TryGetValue(kind, out int n) ? n : 0;
                turn[kind] = k + 1;
                bool house = kind == "A" || kind == "B" || kind == "cot" || kind == "barn";
                Set(kinds[kind][k % kinds[kind].Length], t, Spot(t, x, y, house ? 2.4f : 1f, house ? 0.04f : 0f), 1f, yaw + (kind == "cart" ? 70f : kind == "wash" ? 20f : house ? Next(-9f, 9f) : 0f));
            }
            // 길 위의 깃발 줄
            var flags = new Kit();
            string[] tones = { "E8603C", "F6C445", "FFF8E6", "5AA0DC", "7DBB5A", "E07BA6" };
            Vector3 Post(float x, float z) { var w = t.TransformPoint(V(x, 0f, z)); return V(x, t.InverseTransformPoint(V(w.x, WorldLayout.Height(w.x, w.z), w.z)).y, z); }
            void Line(float ax, float az, float bx, float bz)
            {
                Vector3 a = Post(ax, az), b = Post(bx, bz);
                foreach (var p in new[] { a, b }) flags.Use("wood").Tint("A87449").Rod(p + V(0f, -0.5f, 0f), p + V(0f, 4.6f, 0f), 0.11f, 0.075f, 8).Use("paint").Tint("D9423A").Cap(p + V(0f, 4.5f, 0f), 0.3f, 0.24f, "D9423A", "EFD9A9", "FFF8E6", 5, 0.14f, 3);
                Bunting(flags, a + V(0f, 4.45f, 0f), b + V(0f, 4.45f, 0f), 0.4f, tones);
            }
            foreach (float d in new[] { 20f, 29f, 38f, 47f }) { Line(d, -3.9f, d, 3.9f); if (d < 40f) Line(-d, -3.9f, -d, 3.9f); Line(-3.9f, -d, 3.9f, -d); Line(-3.9f, d, 3.9f, d); }
            for (int i = 0; i < 12; i++) { float a = (i * 30f + 15f) * Mathf.Deg2Rad, b = a + 30f * Mathf.Deg2Rad; if (i % 3 != 2) Line(Mathf.Cos(a) * 19.4f, Mathf.Sin(a) * 16.4f, Mathf.Cos(b) * 19.4f, Mathf.Sin(b) * 16.4f); }
            flags.Put("Meadow Flags", Group("Flags", t), true);
        }

        static readonly (string kind, float x, float y, float yaw)[] MeadowSpots =
        {
            ("barn", 709.1f, 848.8f, -91f), ("A", 707.4f, 806.3f, -88f), ("A", 728.9f, 833.1f, 2f), ("A", 692.3f, 842.0f, 89f),
            ("A", 671.4f, 832.2f, 1f), ("A", 737.7f, 817.6f, 180f), ("A", 718.5f, 834.0f, -1f), ("A", 683.3f, 833.0f, 2f),
            ("A", 742.9f, 832.2f, 2f), ("A", 707.2f, 793.5f, -91f), ("A", 691.8f, 852.4f, 89f), ("A", 763.7f, 814.3f, 136f),
            ("cot", 751.8f, 831.6f, -2f), ("cot", 727.4f, 819.1f, -179f), ("cot", 747.3f, 819.3f, 179f), ("cot", 765.5f, 832.7f, 12f),
            ("cot", 736.3f, 838.2f, 1f), ("cot", 713.6f, 799.8f, -90f), ("cot", 758.7f, 837.6f, -1f), ("cot", 713.4f, 857.6f, -91f),
            ("B", 705.7f, 859.4f, -92f), ("B", 756.2f, 819.6f, 177f), ("B", 677.1f, 839.6f, -1f), ("B", 742.5f, 810.6f, -180f),
            ("B", 684.6f, 846.4f, 89f), ("B", 750.9f, 839.7f, 0f), ("B", 761.2f, 806.2f, 135f), ("B", 716.4f, 809.1f, 180f),
            ("B", 743.5f, 840.9f, -1f), ("stall", 723.3f, 828.8f, -2f), ("stall", 677.0f, 821.1f, -178f), ("stall", 669.9f, 821.1f, -177f),
            ("stall", 695.0f, 808.7f, 91f), ("stall", 705.1f, 841.0f, -92f), ("stall", 663.5f, 821.2f, 178f), ("stall", 736.2f, 829.2f, 3f),
            ("hay", 695.2f, 789.1f, 91f), ("hay", 694.6f, 860.0f, 92f), ("hay", 758.2f, 829.7f, 4f), ("hay", 696.1f, 867.5f, 89f),
            ("wash", 709.8f, 838.7f, -92f), ("wash", 706.9f, 777.2f, -82f), ("wash", 690.4f, 811.6f, 90f), ("wash", 712.7f, 814.5f, -179f),
            ("bees", 703.7f, 799.6f, -92f), ("bees", 695.8f, 794.3f, 90f), ("cart", 677.8f, 829.1f, -4f), ("cart", 664.5f, 828.8f, -4f),
            ("cart", 704.1f, 781.3f, -89f), ("cart", 690.6f, 867.5f, 90f), ("cart", 690.1f, 875.0f, 98f), ("bed", 696.6f, 848.0f, 95f),
            ("bed", 664.9f, 834.4f, 0f), ("bed", 710.2f, 780.4f, -72f), ("bed", 689.8f, 862.9f, 89f), ("bed", 713.3f, 869.8f, -103f),
            ("bed", 686.3f, 874.2f, 99f), ("bed", 667.1f, 837.6f, -1f), ("bed", 684.8f, 840.1f, 0f), ("bed", 765.7f, 838.9f, 12f),
            ("bed", 720.9f, 840.7f, -1f), ("table", 761.8f, 821.3f, 149f), ("table", 733.9f, 812.1f, -179f), ("table", 663.4f, 838.8f, 1f),
            ("table", 728.8f, 840.3f, -1f)
        };

        // ---------- 등불마을 ----------

        static GameObject StiltHut(string name, string roof, string wall, int seed, Action<Kit> extra = null) => Kit.Model(name, kit =>
        {
            const float w = 6.2f, d = 6f;
            foreach (float x in new[] { -2.7f, 2.7f }) foreach (float z in new[] { -2.6f, 2.6f }) { kit.Use("wood").Tint("5E4630").Rod(V(x * 1.05f, -5.2f, z * 1.05f), V(x, -0.2f, z), 0.22f, 0.18f, 8); kit.Tint("6E5238").Beam(V(x, -2f, z), V(x * 0.2f, -0.45f, z), 0.12f, 0.15f); }
            kit.Tint("6E5238"); foreach (float z in new[] { -2.6f, 0f, 2.6f }) kit.Box(V(0f, -0.34f, z), V(w, 0.28f, 0.3f));
            for (int i = 0; i < 12; i++) kit.Tint(i % 2 == 0 ? "A2855F" : "8F7452").Box(V(-w / 2f + 0.27f + i * (w - 0.54f) / 11f, -0.1f, 0f), V(0.5f, 0.2f, d + (i * 7 % 3 - 1) * 0.12f), default, 0.03f);
            kit.Within(V(0f, 0f, -0.6f), 0f, () =>
            {
                kit.Use("wood").Tint(wall).Box(V(0f, 1.4f, 0f), V(4.2f, 2.8f, 3.6f), default, 0.05f);
                for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) kit.Tint(wall, 0.86f).Box(V(0f, 0.4f + i * 0.52f, s * 1.81f), V(4.2f, 0.05f, 0.05f), default, 0f).Box(V(s * 2.11f, 0.4f + i * 0.52f, 0f), V(0.05f, 0.05f, 3.6f), default, 0f);
                kit.Tint("6B4A32"); foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) kit.Box(V(2.1f * sx, 1.4f, 1.8f * sz), V(0.26f, 2.9f, 0.26f));
                Door(kit, V(-0.7f, 0f, 1.84f), 1.2f, 2.05f, "7C5236", "4A3122");
                RoundWindow(kit, V(1.15f, 1.5f, 1.84f), 0.5f, 0f, "6B4A32", "FFC94A", true, seed);
                foreach (int s in new[] { -1, 1 }) RoundWindow(kit, V(2.14f * s, 1.5f, 0f), 0.46f, 90f * s, "6B4A32", "FFC94A");
                RoundWindow(kit, V(0f, 1.5f, -1.84f), 0.46f, 180f, "6B4A32", "FFC94A");
                if (seed % 2 == 0) HipRoof(kit, 2.9f, new Vector2(6.4f, 5.8f), new Vector2(0.4f, 0.34f), 3.3f, roof, 6, 0.8f, "wood", "6B4A32");
                else { TileRoof(kit, V(0f, 2.55f, 0f), 6f, 6f, 2.7f, roof, seed, "6B4A32", 5); GableEnd(kit, V(0f, 2.8f, 0f), 2.1f, 3.6f, 1.9f, wall, "6B4A32"); }
                kit.Use("paint").Tint("5E3C26").Rod(V(2.6f, 2.9f, 2.3f), V(2.6f, 2.36f, 2.3f), 0.03f, 0.03f, 5);
                PaperLamp(kit, V(2.6f, 1.86f, 2.3f), seed % 3 == 0 ? "9FE07A" : seed % 3 == 1 ? "FFC03A" : "FF9A4A", "5E3C26", 0.32f);
            });
            kit.Use("wood").Tint("7A5E42");
            foreach (var (a, b) in new[] { (V(-3f, 0f, 2.9f), V(-3f, 0f, -2.9f)), (V(3f, 0f, -2.9f), V(3f, 0f, 2.9f)), (V(-3f, 0f, 2.9f), V(-1.7f, 0f, 2.9f)), (V(3f, 0f, 2.9f), V(1.7f, 0f, 2.9f)) })
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.9f));
                for (int i = 0; i <= n; i++) kit.Rod(Vector3.Lerp(a, b, (float)i / n) + V(0f, -0.3f, 0f), Vector3.Lerp(a, b, (float)i / n) + V(0f, 0.95f, 0f), 0.08f, 0.07f, 7);
                kit.Beam(a + V(0f, 0.9f, 0f), b + V(0f, 0.9f, 0f), 0.1f, 0.1f).Beam(a + V(0f, 0.5f, 0f), b + V(0f, 0.5f, 0f), 0.07f, 0.07f);
            }
            extra?.Invoke(kit);
        }, true);

        // 새 판잣길과 그 옆의 작은 집들
        static void LanternFill(Transform t, float deck, Timbers boards)
        {
            Vector3 World(float x, float y) { var p = P(x, y); return V(p.x, deck, p.y); }
            void Drying(Kit kit)
            {
                kit.Use("wood").Tint("7A5238").Rod(V(-2.7f, 0f, 2.6f), V(-2.7f, 2.1f, 2.6f), 0.06f, 0.05f, 6).Rod(V(-1.2f, 0f, 2.6f), V(-1.2f, 2.1f, 2.6f), 0.06f, 0.05f, 6).Rod(V(-2.9f, 2f, 2.6f), V(-1f, 2f, 2.6f), 0.045f, 0.045f, 6);
                for (int i = 0; i < 5; i++) kit.Use("paint").Tint(i % 2 == 0 ? "C9A27A" : "A9B48A").Ball(V(-2.5f + i * 0.3f, 1.66f, 2.6f), V(0.1f, 0.27f, 0.05f), default, 8, 6);
            }
            void Pots(Kit kit) { Barrel(kit, V(2.5f, 0f, 1.9f), 0.36f, 0.8f, "8A6E4C"); Crate(kit, V(-2.4f, 0f, 1.9f), 0.7f, 12f, "9A7A54"); kit.Use("paint").Tint("9FBF6A").Ball(V(-2.4f, 0.86f, 1.9f), V(0.3f, 0.2f, 0.3f), default, 9, 6); }
            var huts = new[] { StiltHut("Stilt Hut Amber", "C98A3C", "DDC393", 61, Drying), StiltHut("Stilt Hut Violet", "7355A8", "E2C897", 62, Pots), StiltHut("Stilt Hut Teal", "3F8A84", "D6B98A", 63, Pots), StiltHut("Stilt Hut Moss", "7F9F48", "CFAE7E", 64, Drying), StiltHut("Stilt Hut Rust", "B5583F", "E2C897", 65), StiltHut("Stilt Hut Blue", "4F74A8", "DDC393", 66, Drying) };
            void Lane(string name, params (float x, float y)[] line) => Walkway("Way Lantern " + name, t, line.Select(q => World(q.x, q.y)).ToList(), 2.6f, boards, 0f, true, 0f, false);
            int k = 0;
            void Hut(float hx, float hy, float x, float y)
            {
                Vector3 home = World(hx, hy), from = World(x, y), dir = Flat(home - from).normalized;
                Set(huts[k++ % huts.Length], t, t.InverseTransformPoint(home + V(0f, 0.06f, 0f)), 1f, Toward(home, from));
                Walkway($"Way Lantern Hut {hx:0},{hy:0}", t, new List<Vector3> { from, (from + home - dir * 2.8f) / 2f, home - dir * 2.8f }, 2f, boards, 0f, false, 0f, false);
            }
            Lane("North", (636.6f, 1046.4f), (627f, 1043.6f), (616.6f, 1042.4f), (606f, 1044.6f), (598.6f, 1049f), (594.6f, 1053.4f));
            Hut(628.6f, 1036f, 627.6f, 1043.4f); Hut(618f, 1034.8f, 617.4f, 1042.2f); Hut(607f, 1036.6f, 607.6f, 1043.8f); Hut(597.4f, 1041.6f, 601f, 1047f); Hut(627f, 1051f, 627.4f, 1044f);
            Lane("East", (637.4f, 1083f), (637.2f, 1077f), (641f, 1071.6f), (647f, 1068.6f), (651.4f, 1066.6f));
            Hut(629.8f, 1073.6f, 636.8f, 1076.4f); Hut(656.6f, 1064.4f, 651f, 1066.8f); Hut(634.4f, 1067.4f, 640f, 1072.6f);
            Lane("South", (618.4f, 1092.8f), (619f, 1099f), (622.4f, 1104f), (630f, 1106.4f), (637.6f, 1105.6f));
            Hut(611f, 1101.6f, 618.8f, 1099.8f); Hut(626.4f, 1112.4f, 627.6f, 1106f); Hut(637.4f, 1112.6f, 636.6f, 1106f); Hut(644.6f, 1103.4f, 637.4f, 1105.4f);
            Hut(600.6f, 1083f, 601.6f, 1076.4f); Hut(581f, 1059.8f, 583.6f, 1068.6f);

            // 배와 노점, 등불 줄
            GameObject canoe = Rowboat("Boat Swamp A", "7C5B3C", "5E4630", false), canoe2 = Rowboat("Boat Swamp B", "5F7A5A", "44543C", false);
            foreach (var (x, y, yaw, b) in new[] { (611f, 1049f, 70f, 0), (621.6f, 1096f, 20f, 1), (643.6f, 1075f, -50f, 1), (594f, 1071f, 100f, 0), (631f, 1098.6f, 80f, 0) })
            {
                var p = P(x, y);
                var hull = Group("Swamp Boat", t, t.InverseTransformPoint(V(p.x, WorldLayout.WaterLevel + 0.05f, p.y)));
                Set(b == 0 ? canoe : canoe2, hull, Vector3.zero, 0.85f, yaw); Wobble(hull, 0.6f, V(1.4f, 0f, 1.8f), V(0f, 0.04f, 0f));
            }
            var stall = Stall("Stall Swamp", "8FAE5A", "F4E9C8", "7A5E42", new[] { "FFC03A", "9FE07A", "C99BFF", "FF9A4A" });
            foreach (var (x, y, tx, ty) in new[] { (577f, 1063.6f, 577.6f, 1068f), (571.4f, 1062.4f, 572f, 1067f), (662f, 1082f, 661.4f, 1087f), (668f, 1083f, 667.6f, 1088f) }) { var a = Spot(t, x, y, 1.4f); Set(stall, t, a, 1f, Toward(a, Spot(t, tx, ty, 0.5f))); }
            var string_ = new Kit();
            string[] glow = { "FFC03A", "FF9A4A", "9FE07A", "C99BFF" };
            void Lights(float ax, float ay, float bx, float by, float side, int count)
            {
                Vector3 a = World(ax, ay), b = World(bx, by), o = Vector3.Cross(Vector3.up, Flat(b - a).normalized) * side;
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = t.InverseTransformPoint(Vector3.Lerp(a, b, (float)i / count) + o), q = t.InverseTransformPoint(Vector3.Lerp(a, b, (i + 1f) / count) + o);
                    string_.Use("wood").Tint("5E4630").Rod(p + V(0f, -0.4f, 0f), p + V(0f, 3.5f, 0f), 0.09f, 0.07f, 7);
                    if (i == count - 1) string_.Rod(q + V(0f, -0.4f, 0f), q + V(0f, 3.5f, 0f), 0.09f, 0.07f, 7);
                    Vector3 On(float s) => Vector3.Lerp(p, q, s) + V(0f, 3.4f - 2.2f * s * (1f - s), 0f);
                    string_.Use("paint").Tint("4A3A2C").Tube(Enumerable.Range(0, 9).Select(j => On(j / 8f)).ToArray(), _ => 0.025f, 5);
                    for (int j = 1; j < 4; j++) PaperLamp(string_, On(j / 4f) + V(0f, -0.35f, 0f), glow[(i + j) % 4], "5E3C26", 0.17f);
                }
            }
            Lights(588f, 1071.6f, 611f, 1078.6f, 1.75f, 4); Lights(623.6f, 1080.8f, 651f, 1084.8f, 1.75f, 4); Lights(623.4f, 1070f, 636f, 1048f, -1.75f, 4); Lights(634f, 1045.4f, 602f, 1046.2f, 1.45f, 5);
            string_.Put("Lantern Strings", Group("Lantern Strings", t));
        }

        // ---------- 조개 도시 ----------

        static void Valve(Kit kit, float size, string tone, string pale, bool upper) => kit.Within(Vector3.zero, V(upper ? -58f : 0f, 0f, 0f), Vector3.one, () =>
        {
            foreach (int face in new[] { -1, 1 })
                kit.Use("shell").Surface(44, 12, (u, v) =>
                {
                    float a = (u - 0.5f) * 178f * Mathf.Deg2Rad, rib = Mathf.Cos(u * Mathf.PI * 22f), r = size * v * (1f + 0.045f * rib * v), y = size * 0.3f * Mathf.Pow(v, 2.4f) - size * 0.16f * Mathf.Sin(Mathf.PI * v) + 0.05f * size * rib * v * (1f - 0.4f * v);
                    return V(Mathf.Sin(a) * r, (upper ? -y : y) + face * 0.05f, Mathf.Cos(a) * r * 0.92f);
                }, (u, v) => (face > 0) == upper ? Color.Lerp(Kit.Hex(tone), Kit.Hex(pale), 0.5f + 0.5f * Mathf.Sin(v * 19f)) : Color.Lerp(Kit.Hex(pale), Color.white, v * 0.6f), false, false, face);
        });

        // 벌어진 큰 조개 가게
        static GameObject ClamHut(string name, string tone, string pale, string goods) => Kit.Model(name, kit =>
        {
            kit.Use("stone").Tint("D9CDB4").Drum(V(0f, -0.9f, 0f), 2.7f, 1.05f, 26, 0.1f);
            kit.Within(V(0f, 0.55f, -2.2f), 0f, () => { Valve(kit, 4.1f, tone, pale, false); Valve(kit, 4.1f, tone, pale, true); });
            kit.Use("glow#FFF1F4").Ball(V(0f, 1.35f, -0.4f), 0.85f, 20, 12);
            for (int i = 0; i < 9; i++) { float a = (i - 4) * 20f * Mathf.Deg2Rad; kit.Use("paint").Tint(i % 2 == 0 ? goods : "FFF8F0").Ball(V(Mathf.Sin(a) * 1.9f, 0.86f, -0.6f + Mathf.Cos(a) * 1.7f), 0.24f, 10, 7); }
            kit.Use("shell").Tint(pale).Ring(V(0f, 0.6f, -2.2f), 0.42f, 0.2f, V(0f, 0f, 90f), 16, 8);
        }, true);

        static GameObject PearlUrn(string name, string tone) => Kit.Model(name, kit =>
        {
            foreach (var (x, z, s) in new[] { (0f, 0f, 1f), (0.85f, 0.35f, 0.72f), (-0.55f, 0.75f, 0.6f) }) kit.Within(V(x, 0f, z), Vector3.zero, Vector3.one * s, () =>
            {
                kit.Use("stone").Tint(tone).Lathe(V(0f, -0.1f, 0f), 18, new[] { Kit.P(0f, 0f), Kit.P(0.3f, 0f), Kit.P(0.52f, 0.5f), Kit.P(0.46f, 0.95f), Kit.P(0.24f, 1.25f), Kit.P(0.36f, 1.42f), Kit.P(0.28f, 1.42f), Kit.P(0.2f, 1.28f), Kit.P(0f, 1.2f) });
                kit.Use("paint").Tint("F6CE5A").Ring(V(0f, 0.6f, 0f), 0.52f, 0.045f, default, 20, 6).Ring(V(0f, 1.32f, 0f), 0.34f, 0.04f, default, 18, 6).Use("glow#FFF1F4").Ball(V(0f, 1.44f, 0f), 0.22f, 10, 7);
            });
        }, true);

        static void ShellFill(Transform t, GameObject[] coral)
        {
            var kinds = new Dictionary<string, GameObject[]>
            {
                ["big"] = new[] { ShellHouse("Shell Home Sky", "7FB4F0", "E2F0FF", 3.5f, 7.8f, 11), ShellHouse("Shell Home Coral", "FF9A86", "FFE8E0", 3.5f, 8f, 12), ShellHouse("Shell Home Lilac", "C79BF0", "F2E6FF", 3.4f, 7.6f, 13) },
                ["mid"] = new[] { ShellHouse("Shell Hut Gold", "FFD070", "FFF7E0", 2.9f, 6.3f, 14), ShellHouse("Shell Hut Mint", "7FDCC0", "E6FFF6", 2.8f, 6.6f, 15), ShellHouse("Shell Hut Rose", "FF9DB6", "FFE9EF", 2.9f, 6.1f, 16), ShellHouse("Shell Hut Sea", "64B8E0", "DDF4FF", 2.8f, 6.4f, 17) },
                ["clam"] = new[] { ClamHut("Clam Shop Rose", "F0829E", "FFE2E9", "FFD35C"), ClamHut("Clam Shop Teal", "4FB8B0", "DDFCF0", "FF9DB6"), ClamHut("Clam Shop Violet", "9A7FE0", "EFE4FF", "9FDCF2") },
                ["stall"] = new[] { Stall("Stall Shell Mint", "5CCFB0", "FFFDF4", "C9B08A", new[] { "FFF1EC", "FF9DB6", "FFD35C", "9FDCF2" }), Stall("Stall Shell Violet", "A98BE8", "FFFDF4", "C9B08A", new[] { "FFB35C", "FF7A8E", "C79BFF", "FFF1EC" }) },
                ["coral"] = coral, ["urn"] = new[] { PearlUrn("Pearl Urn", "B7C9DA"), PearlUrn("Pearl Urn Rose", "F0C4CC") }
            };
            var turn = new Dictionary<string, int>();
            foreach (var (kind, x, y, yaw) in ShellSpots)
            {
                int k = turn.TryGetValue(kind, out int n) ? n : 0;
                turn[kind] = k + 1;
                Set(kinds[kind][k % kinds[kind].Length], t, Spot(t, x, y, 1f), kind == "coral" ? 0.75f : 1f, yaw + (kind == "coral" ? k * 70f : 0f));
            }
        }

        static readonly (string kind, float x, float y, float yaw)[] ShellSpots =
        {
            ("big", 984.6f, 107.5f, 91f), ("big", 998.7f, 107.3f, -88f), ("big", 982.6f, 76.8f, 157f), ("mid", 997.8f, 91.5f, -90f),
            ("mid", 985.9f, 92.5f, 90f), ("mid", 1013.8f, 88.9f, -115f), ("mid", 1014.7f, 108.1f, -70f), ("mid", 969.6f, 91.1f, 111f),
            ("mid", 1002.0f, 77.5f, -158f), ("mid", 969.1f, 108.8f, 70f), ("mid", 985.6f, 127.4f, 91f), ("clam", 1004.0f, 94.8f, 178f),
            ("clam", 979.3f, 94.5f, -66f), ("clam", 997.4f, 128.6f, -90f), ("clam", 1018.9f, 94.0f, -179f), ("clam", 964.3f, 94.4f, 178f),
            ("stall", 1004.3f, 104.5f, -1f), ("stall", 978.7f, 104.4f, -1f), ("stall", 997.2f, 113.4f, 162f), ("stall", 1009.3f, 113.9f, -50f),
            ("stall", 987.4f, 113.5f, 89f), ("coral", 973.6f, 112.7f, 57f), ("coral", 976.7f, 116.3f, 44f), ("coral", 1019.7f, 105.2f, 3f),
            ("coral", 965.0f, 104.6f, 0f), ("coral", 972.6f, 86.0f, 126f), ("coral", 1009.1f, 117.8f, -41f), ("coral", 977.1f, 79.5f, 142f),
            ("coral", 989.3f, 74.7f, 174f), ("coral", 995.3f, 74.7f, -172f), ("coral", 1014.3f, 113.5f, -60f), ("coral", 1011.3f, 82.8f, -133f),
            ("coral", 973.1f, 81.9f, 133f), ("urn", 1000.9f, 112.8f, 149f), ("urn", 982.6f, 112.4f, -148f), ("urn", 999.0f, 124.8f, -91f),
            ("urn", 1007.2f, 79.8f, -143f), ("urn", 976.0f, 119.3f, 40f), ("urn", 970.2f, 113.8f, 56f), ("urn", 964.3f, 107.6f, 2f),
            ("urn", 992.3f, 74.0f, -179f)
        };
    }
}
