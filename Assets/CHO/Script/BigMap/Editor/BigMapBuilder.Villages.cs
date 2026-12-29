using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 화덕마을, 등불마을, 조개 도시
    static partial class BigMapBuilder
    {
        static void Smoke(Transform t, Vector3 at, float size, Color color, float rate, float rise, Vector3 area, float life = 6f) =>
            Ambient(t, at, area, color, rate, size, V(0.25f, rise, 0.1f), Big.Glow("Smoke", 0, 1f, Color.white, 0.5f), life);

        static void Sparks(Transform t, Vector3 at, Vector3 area, Color color, float rate, float size, float rise, float life = 6f) =>
            Ambient(t, at, area, color, rate, size, V(0.1f, rise, 0.05f), Big.Glow("Dot", 0, 1.3f, Color.white), life);

        // ---------- 화덕마을 ----------

        // 네모 지붕: 기와를 켜켜이 겹치고 처마 끝을 살짝 벌린다
        static void HipRoof(Kit kit, float y, Vector2 low, Vector2 high, float rise, string tone, int courses = 6, float flare = 0.72f, string material = "wood", string ridge = null)
        {
            kit.Use("wood").Tint("3E3040").Box(V(0, y - 0.05f, 0), V(low.x - 0.25f, 0.26f, low.y - 0.25f), default, 0.05f);
            for (int k = 0; k < courses; k++)
            {
                float a = (float)k / courses, b = (k + 1f) / courses;
                Vector2 A = Vector2.Lerp(low, high, Mathf.Pow(a, flare)) + Vector2.one * (k == 0 ? 0f : 0.22f), C = Vector2.Lerp(low, high, Mathf.Pow(b, flare));
                kit.Use(material).Tint(tone, k % 2 == 0 ? 1.04f : 0.93f).Box(V(0, y + rise * (a + b) / 2f + 0.04f, 0), V(A.x, rise / courses + 0.08f, A.y), default, 0.05f, C.x / A.x, C.y / A.y);
            }
            kit.Use("wood").Tint(ridge ?? "3E3040").Box(V(0, y + rise + 0.12f, 0), V(high.x + 0.24f, 0.24f, high.y + 0.24f), default, 0.06f);
        }

        static GameObject StoneHouse(string name, string roof, float w, float d, float h, int seed, Action<Kit> extra = null, float door = 1.5f, float lift = 0.42f, bool forge = false, Action<Transform> more = null) => Kit.Model(name, kit =>
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            kit.Use("stone").Tint("4A3F50").Box(V(0, -0.85f, 0), V(w + 0.9f, 2.1f, d + 0.9f), default, 0.1f);
            kit.Tint("71627B").Box(V(0, h / 2f + 0.1f, 0), V(w, h, d), default, 0.06f, 0.95f);
            float tall = door * 1.72f;
            // 벽에서 살짝 튀어나온 벽돌
            string[] bricks = { "8B7995", "665870", "7E6D88", "97859F" };
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? w : d, deep = (side % 2 == 0 ? d : w) / 2f;
                kit.Within(Vector3.zero, side * 90f, () =>
                {
                    for (float y = 0.5f; y < h - 0.3f; y += 0.52f)
                        for (float x = -wide / 2f + 0.9f + ((int)(y / 0.52f) % 2) * 0.5f; x < wide / 2f - 0.7f; x += 1.02f)
                        {
                            if (random.NextDouble() > 0.42) continue;
                            if (side == 0 && (Mathf.Abs(x) < door * 0.5f + 0.75f && y < tall + 0.7f || Mathf.Abs(Mathf.Abs(x) - w * 0.34f) < 1.15f && Mathf.Abs(y - h * 0.56f) < 0.95f)) continue;
                            if (side != 0 && Mathf.Abs(x) < 1.1f && Mathf.Abs(y - h * 0.56f) < 0.95f) continue;
                            float slope = Mathf.Lerp(1f, 0.95f, y / h);
                            kit.Use("stone").Tint(bricks[random.Next(4)]).Box(V(x, y + 0.1f, deep * slope + 0.01f), V(R(0.78f, 0.96f), R(0.38f, 0.44f), 0.16f), default, 0.04f);
                        }
                });
            }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                for (int i = 0; i * 0.55f < h - 0.2f; i++)
                {
                    float k = Mathf.Lerp(1f, 0.95f, i * 0.55f / h), a = i % 2 == 0 ? 0.92f : 0.6f, b = i % 2 == 0 ? 0.6f : 0.92f;
                    kit.Use("stone").Tint(i % 2 == 0 ? "564962" : "5F516B").Box(V(x * (w / 2f * k - a / 2f + 0.12f), 0.38f + i * 0.55f, z * (d / 2f * k - b / 2f + 0.12f)), V(a, 0.5f, b), default, 0.05f);
                }
            HipRoof(kit, h + 0.12f, new Vector2(w + 2.1f, d + 2.1f), new Vector2(w * lift, d * 0.2f), h * 0.78f, roof);
            // 문
            if (!forge) Door(kit, V(0, 0.2f, d / 2f + 0.03f), door, tall, "4A3340", "2B2030");
            else
            {
                kit.Use("stone").Tint("4A3F50").Extrude(V(0, 0.1f, d / 2f - 0.3f), Kit.ArchLine(door + 1f, tall + 0.6f), 0.75f, default, 0.1f);
                kit.Use("bright#FF8A2E").Extrude(V(0, 0.2f, d / 2f + 0.3f), Kit.ArchLine(door, tall), 0.17f, default, 0.02f);
                kit.Use("bright#FFC857").Extrude(V(0, 0.2f, d / 2f + 0.42f), Kit.ArchLine(door * 0.6f, tall * 0.62f), 0.07f, default, 0.02f);
            }
            kit.Use("stone").Tint("8C7D95").Box(V(0, -0.1f, d / 2f + 0.95f), V(door * 1.7f, 0.42f, 1f), default, 0.06f).Tint("7C6E86").Box(V(0, -0.22f, d / 2f + 1.75f), V(door * 2.1f, 0.42f, 0.9f), default, 0.06f);
            foreach (int s in new[] { -1, 1 }) RoundWindow(kit, V(w * 0.34f * s, h * 0.56f + 0.1f, d / 2f * 0.973f + 0.06f), 0.56f, 0f, "2B2030", "FFC94A");
            foreach (int s in new[] { -1, 1 }) RoundWindow(kit, V((w / 2f * 0.973f + 0.06f) * s, h * 0.56f + 0.1f, 0), 0.52f, 90f * s, "2B2030", "FFC94A");
            RoundWindow(kit, V(0, h * 0.56f + 0.1f, -d / 2f * 0.973f - 0.06f), 0.52f, 180f, "2B2030", "FFC94A");
            extra?.Invoke(kit);
        }, true, more);

        static void Brazier(Kit kit, Vector3 at, float size = 1f)
        {
            kit.Use("stone").Tint("5A4C62").Drum(at + V(0, -0.3f, 0), 0.4f * size, 0.5f, 10, 0.05f, 0.3f * size);
            kit.Use("paint").Tint("3A2E40").Rod(at + V(0, 0.1f, 0), at + V(0, 0.95f * size, 0), 0.12f * size, 0.1f * size, 8);
            kit.Lathe(at + V(0, 0.9f * size, 0), 14, new[] { Kit.P(0, 0), Kit.P(0.26f * size, 0.02f), Kit.P(0.5f * size, 0.38f * size), Kit.P(0.44f * size, 0.4f * size), Kit.P(0, 0.26f * size) });
            Flame(kit, at + V(0, 1.18f * size, 0), 0.62f * size);
        }

        static void Flame(Kit kit, Vector3 at, float size)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad, r = i == 0 ? 0f : 0.42f * size, h = i == 0 ? 1.7f * size : (1f + 0.25f * (i % 2)) * size;
                kit.Use(i == 0 ? "bright#FFC24A" : "bright#FF7A2A").Lathe(at + V(Mathf.Cos(a) * r, -0.1f * size, Mathf.Sin(a) * r), 9, new[] { Kit.P(0, 0), Kit.P(0.34f * size, h * 0.16f), Kit.P(0.38f * size, h * 0.34f), Kit.P(0.2f * size, h * 0.68f), Kit.P(0, h) });
            }
        }

        static void FireVillage()
        {
            var t = Village("화덕마을", 300, 592, 0f);
            Vector3 At(float x, float y, float reach = 2.5f) => Spot(t, x, y, reach);
            void Put(GameObject prefab, float x, float y, float yaw, float reach = 3f) => Set(prefab, t, At(x, y, reach), 1f, yaw);

            // 큰 화덕: 서쪽에서 들어온 용암으로 쇠를 달군다
            Put(StoneHouse("House Forge", "C94A2E", 12.5f, 9.5f, 5.6f, 3, kit =>
            {
                kit.Within(V(3.9f, 0, -1.6f), 0f, () =>
                {
                    kit.Use("stone").Tint("5C4E66").Box(V(0, 7.6f, 0), V(3.6f, 15.6f, 3.6f), default, 0.12f, 0.66f);
                    for (int i = 0; i < 9; i++) kit.Tint(i % 2 == 0 ? "75667F" : "50435A").Box(V(0, 6.2f + i * 1.02f, 0), V(1f, 0.42f, 1f) * (3.5f - (6.2f + i * 1.02f) * 0.078f), default, 0.06f);
                    kit.Tint("3E3346").Box(V(0, 15.6f, 0), V(3.1f, 0.7f, 3.1f), default, 0.1f);
                    kit.Use("bright#FF7A2A").Box(V(0, 15.95f, 0), V(1.9f, 0.16f, 1.9f), default, 0.02f);
                });
                // 용암이 들어오는 서쪽 아궁이
                kit.Within(V(-6.3f, 0, -0.6f), -90f, () =>
                {
                    kit.Use("stone").Tint("3E3346").Extrude(V(0, -0.4f, -0.5f), Kit.ArchLine(4.6f, 3.5f), 0.9f, default, 0.12f);
                    kit.Use("bright#FF8A2E").Extrude(V(0, -0.4f, 0.32f), Kit.ArchLine(3.4f, 2.7f), 0.12f, default, 0.02f);
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) kit.Use("stone").Tint(i % 2 == 0 ? "5C4E66" : "6B5C75").Box(V(2.35f * s, 0.05f, 1.2f + i * 1.25f), V(0.85f, 1f, 1.2f), V(0, 6f * s * i, 0), 0.1f);
                });
                // 모루, 물통, 집게
                kit.Within(V(3.4f, 0, 7.4f), -20f, () =>
                {
                    kit.Use("wood").Tint("6E472D").Drum(V(0, -0.3f, 0), 0.52f, 0.95f, 12, 0.05f);
                    kit.Use("paint").Tint("5B5566").Box(V(0, 0.76f, 0), V(0.52f, 0.24f, 0.8f)).Box(V(0, 1.02f, 0), V(0.62f, 0.3f, 1.5f), default, 0.06f).Lathe(V(0, 1.06f, 0.74f), 10, new[] { Kit.P(0, 0), Kit.P(0.16f, 0), Kit.P(0.02f, 0.62f), Kit.P(0, 0.62f) }, null, V(90, 0, 0));
                    kit.Use("bright#FF9A3A").Box(V(0.1f, 1.2f, -0.1f), V(0.16f, 0.08f, 0.9f), V(0, 28, 0), 0.02f);
                });
                Barrel(kit, V(5f, 0, 6.6f), 0.55f, 1.15f, "7A5A48");
                kit.Use("water#3E8FB8").Drum(V(5f, 1.02f, 6.6f), 0.46f, 0.08f, 14, 0.01f);
                foreach (float x in new[] { -4.6f, -3.6f, -2.8f }) kit.Use("wood").Tint("7A5238").Rod(V(x, 0.1f, 5.5f), V(x + 0.1f, 2.1f, 4.9f), 0.05f, 0.045f, 6).Use("paint").Tint("8C8598").Box(V(x + 0.1f, 2.15f, 4.9f), V(0.5f, 0.3f, 0.12f), V(-16, 0, 0));
                Sign(kit, V(-5.4f, 0, 7f), 14f, "3E3040", k => { k.Use("bright#FF8A2E").Lathe(V(0, -0.36f, 0.05f), 12, new[] { Kit.P(0, 0), Kit.P(0.26f, 0.1f), Kit.P(0.28f, 0.26f), Kit.P(0.12f, 0.56f), Kit.P(0, 0.8f) }); });
            }, 2.6f, 0.5f, true, p =>
            {
                Smoke(p, V(3.9f, 17.4f, -1.6f), 5.5f, Kit.Hex("8D7F94").Alpha(0.5f), 3.4f, 2.4f, V(1.2f, 0.6f, 1.2f), 8f);
                Sparks(p, V(3.9f, 16.6f, -1.6f), V(1.6f, 0.5f, 1.6f), Palette.Fire, 9f, 0.22f, 2.6f, 4f);
                Sparks(p, V(0, 1.6f, 6f), V(2f, 1.4f, 1f), Palette.Fire, 7f, 0.14f, 1.1f, 3f);
                Lamp(p, V(0, 2.4f, 7.6f), Big.Hex("FF8A2E"), 16f, 11f);
                Lamp(p, V(-9f, 1.6f, -0.6f), Big.Hex("FF6A20"), 12f, 8f);
            }), 300.5f, 565f, 180f, 4f);

            Put(StoneHouse("House Saddle", "A83E62", 8.2f, 6.6f, 4f, 9, kit =>
            {
                kit.Use("stone").Tint("5C4E66").Box(V(-2.4f, 5.7f, -1f), V(1.15f, 3.4f, 1.15f), default, 0.08f, 0.84f).Tint("3E3346").Box(V(-2.4f, 7.4f, -1f), V(1.25f, 0.3f, 1.25f), default, 0.06f);
                Sign(kit, V(3.3f, 0, 5.2f), -12f, "E6C99A", k => k.Use("paint").Tint("A83E62").Surface(10, 6, (u, v) => { float x = (u - 0.5f) * 0.9f; return V(x, -0.1f + 0.9f * x * x + v * 0.12f, 0.02f + 0.16f * Mathf.Sin(v * 3.1f)); }, null, false, false, 0).Tint("6E472D").Ball(V(0.3f, 0.2f, 0.06f), 0.09f, 8, 6).Box(V(0, -0.24f, 0.05f), V(0.09f, 0.4f, 0.05f)));
                // 안장 걸이
                foreach (float x in new[] { -3.2f, -1.9f }) kit.Use("wood").Tint("7A5238").Rod(V(x - 0.4f, 0, 5f), V(x, 0.95f, 5f), 0.07f, 0.06f, 7).Rod(V(x + 0.4f, 0, 5f), V(x, 0.95f, 5f), 0.07f, 0.06f, 7);
                kit.Tint("8D6244").Rod(V(-3.7f, 0.98f, 5f), V(-1.4f, 0.98f, 5f), 0.12f, 0.12f, 9);
            }, 1.5f, 0.42f, false, p =>
            {
                Set(M.Saddle(), p, V(-2.55f, 1.02f, 5f), 1.1f, 90f);
                Smoke(p, V(-2.4f, 8f, -1f), 2.2f, Kit.Hex("A297A8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f));
            }), 270f, 568.4f, 180f);

            Put(StoneHouse("House Cake", "D07F2C", 8.2f, 6.6f, 4f, 15, kit =>
            {
                kit.Use("paint").Awning(V(0, 3.5f, 3.35f), 7.4f, 2f, 0.75f, "F2B33C", "FFF4DC", 8);
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(3.4f * s, 0, 5.2f), V(3.4f * s, 2.8f, 5.2f), 0.08f, 0.07f, 7);
                kit.Tint("8D6244").Box(V(2.7f, 0.5f, 4.5f), V(1.9f, 1f, 0.9f)).Tint("B98A5E").Box(V(2.7f, 1.04f, 4.5f), V(2.1f, 0.12f, 1.1f));
                for (int i = 0; i < 6; i++) kit.Use("paint").Tint(i % 2 == 0 ? "E9A23A" : "F7D98A").Ball(V(2.1f + (i % 3) * 0.6f, 1.2f, 4.3f + (i / 3) * 0.42f), V(0.22f, 0.13f, 0.2f), default, 10, 6).Tint("C06A1E").Ball(V(2.1f + (i % 3) * 0.6f, 1.31f, 4.3f + (i / 3) * 0.42f), V(0.12f, 0.05f, 0.11f), default, 8, 5);
                kit.Use("stone").Tint("5C4E66").Box(V(2.5f, 5.6f, -1f), V(1.05f, 3.2f, 1.05f), default, 0.08f, 0.84f).Tint("3E3346").Box(V(2.5f, 7.2f, -1f), V(1.15f, 0.3f, 1.15f), default, 0.06f);
                Sign(kit, V(-3.6f, 0, 5.8f), 10f, "FFF1D0", k => k.Use("paint").Tint("E9A23A").Ball(V(0, -0.04f, 0.06f), V(0.42f, 0.3f, 0.12f), default, 14, 8).Tint("C06A1E").Ball(V(0, 0.12f, 0.12f), V(0.28f, 0.12f, 0.1f), default, 12, 6).Tint("FFF7DC").Ball(V(-0.1f, 0.18f, 0.2f), V(0.05f, 0.03f, 0.03f), default, 6, 4));
            }, 1.5f, 0.42f, false, p => Smoke(p, V(2.5f, 7.9f, -1f), 2.2f, Kit.Hex("F2EAD8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f))), 327.5f, 566.4f, 180f);

            Put(StoneHouse("House Inn Fire", "D07F2C", 9f, 7f, 4.6f, 21, kit =>
            {
                kit.Use("wood").Tint("8D6244").Box(V(-3f, 0.42f, 4.6f), V(2.2f, 0.12f, 0.7f)).Box(V(-3.8f, 0.2f, 4.6f), V(0.14f, 0.44f, 0.6f)).Box(V(-2.2f, 0.2f, 4.6f), V(0.14f, 0.44f, 0.6f));
                kit.Use("stone").Tint("5C4E66").Box(V(-2.8f, 6.4f, -1.2f), V(1.15f, 3.6f, 1.15f), default, 0.08f, 0.84f);
                Sign(kit, V(3.6f, 0, 5.4f), -12f, "3E3A66", k => { k.Use("glow#FFD35C").Ring(V(0, 0, 0.03f), 0.001f, 0.3f, V(90, 0, 0), 18, 6, 0.2f); k.Use("paint").Tint("3E3A66").Ball(V(0.16f, 0.09f, 0.12f), V(0.26f, 0.26f, 0.06f), default, 14, 7); });
            }, 1.5f, 0.42f, false, p => Smoke(p, V(-2.8f, 8.5f, -1.2f), 2.4f, Kit.Hex("A297A8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f))), 255f, 600.2f, 78f);

            Put(StoneHouse("House Guard", "A83E62", 9f, 7f, 5f, 27, kit =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Use("wood").Tint("3E3040").Rod(V(2.05f * s, 3.9f, 3.6f), V(2.05f * s, 4.5f, 4.7f), 0.07f, 0.055f, 7);
                    kit.Use("paint").Tint("E08A2E").Surface(8, 8, (u, v) => V(2.05f * s + (u - 0.5f) * 0.95f, 4.3f - v * 2f + (v > 0.95f ? Mathf.Abs(u - 0.5f) * 0.7f : 0f), 4.45f + 0.1f * Mathf.Sin(v * 5f)), (u, v) => Kit.Hex(Mathf.Abs(u - 0.5f) < 0.12f || Mathf.Abs(v - 0.4f) < 0.09f ? "FFE9B8" : "C9502E"), false, false, 1);
                    Brazier(kit, V(2.6f * s, 0, 5.4f), 1.1f);
                }
                kit.Use("paint").Tint("8C8598").Extrude(V(0, 3.3f, 3.65f), new[] { new Vector2(-0.55f, 0.5f), new Vector2(0.55f, 0.5f), new Vector2(0.5f, -0.1f), new Vector2(0, -0.7f), new Vector2(-0.5f, -0.1f) }, 0.14f, default, 0.05f).Tint("E08A2E").Ball(V(0, 3.4f, 3.8f), V(0.2f, 0.2f, 0.06f), default, 10, 6);
                foreach (float x in new[] { -4f, -3.7f, -3.4f }) kit.Use("wood").Tint("7A5238").Rod(V(x, 0, 4.4f), V(x + 0.05f, 2.8f, 3.85f), 0.045f, 0.04f, 6).Use("paint").Tint("B9B2C4").Lathe(V(x + 0.05f, 2.75f, 3.86f), 6, new[] { Kit.P(0, 0), Kit.P(0.11f, 0.1f), Kit.P(0, 0.5f) });
            }, 1.7f, 0.42f, false, p => { foreach (int s in new[] { -1, 1 }) Lamp(p, V(2.6f * s, 2.4f, 5.6f), Big.Hex("FF8A2E"), 8f, 4f); }), 341f, 599.4f, -84f);

            GameObject miner = StoneHouse("House Miner Red", "C94A2E", 8f, 6.6f, 3.9f, 33, MinerThings), miner2 = StoneHouse("House Miner Orange", "D07F2C", 7.4f, 6.2f, 3.6f, 39, MinerThings), small = StoneHouse("House Small Magenta", "A83E62", 7f, 6f, 3.5f, 45);
            Put(miner, 258.5f, 625.5f, 12f); Put(miner2, 285f, 626.5f, -4f); Put(small, 347f, 624.5f, -16f);
            Put(StoneHouse("House Fire Rest", "C94A2E", 8.6f, 7f, 4.1f, 51, kit =>
            {
                // 따뜻한 돌자리
                kit.Within(V(6.6f, 0, 1.2f), 0f, () =>
                {
                    kit.Use("stone").Tint("4A3F50").Ring(V(0, 0.05f, 0), 1.7f, 0.34f, default, 20, 7, 0.8f);
                    kit.Use("glow#FF7A2A").Drum(V(0, -0.1f, 0), 1.5f, 0.22f, 18, 0.03f);
                    for (int i = 0; i < 12; i++) kit.Use("stone").Tint(i % 2 == 0 ? "3A2E3C" : "54464E").Ball(V(Mathf.Cos(i * 2.4f) * (0.3f + i * 0.09f), 0.14f, Mathf.Sin(i * 2.4f) * (0.3f + i * 0.09f)), V(0.3f, 0.15f, 0.26f), V(0, i * 40f, 0), 8, 5);
                });
                Sign(kit, V(-3.4f, 0, 5.2f), 10f, "FFE2BE", k => SpiralIcon(k, "C94A2E"));
            }), 324f, 626f, 6f);

            // 용암 시장
            Put(Stall("Stall Fire A", "F27A5C", "FFF4E0", "8A6A5A", new[] { "FF8A3A", "F6C445", "C94A2E", "8D6FB0" }), 270.5f, 593.6f, 172f, 1.6f);
            Put(Stall("Stall Fire B", "F2B33C", "FFF4E0", "8A6A5A", new[] { "E8483C", "FFD35C", "8D6FB0", "F28A3A" }), 280.4f, 598f, 118f, 1.6f);
            Put(Board("Hunt Board", "A77C5C", "5C4038"), 320f, 597f, -86f, 1.4f);
            BigJar(t, At(302, 595, 3f), 3.2f, "8F8096");

            var post = LampPost("Lamp Post Fire", "54465E", "FFA23A");
            foreach (var (x, y) in new[] { (290.4f, 587.2f), (313.4f, 587.2f), (291f, 603.2f), (313.4f, 603.2f), (335f, 590.6f), (262f, 596.4f), (283f, 571.5f), (314f, 571.5f), (276f, 620.5f), (337f, 620.5f), (310f, 621f) }) Set(post, t, At(x, y, 0.4f), 1f);

            // 돌계단과 축대
            Steps(t, "Steps", new[] { (320f, 586f, 570f), (276f, 586f, 570f), (330f, 614f, 600f), (268f, 614f, 600f) });
            Terrace(t, "Terrace High", 241.5f, 340.5f, 575.2f, 579.8f, 19f, new[] { 276f, 320f });
            Terrace(t, "Terrace Low", 242f, 351f, 604.4f, 609f, 15.5f, new[] { 268f, 330f });

            // 온천
            var spa = Kit.Model("Hot Spring", kit =>
            {
                void Pool(Vector3 at, float r, int stones, int seed) => kit.Within(at, 0f, () =>
                {
                    kit.Use("stone").Tint("6C5E76").Lathe(V(0, -1.2f, 0), 34, new[] { Kit.P(r * 1.12f, 0), Kit.P(r * 1.1f, 1.45f), Kit.P(r * 1.02f, 1.62f), Kit.P(r * 0.9f, 1.55f), Kit.P(r * 0.84f, 1.2f) });
                    kit.Use("water#4FD0D4").Drum(V(0, 0.1f, 0), r * 0.92f, 0.2f, 36, 0.02f);
                    var random = new System.Random(seed);
                    for (int i = 0; i < stones; i++) { float a = i * 360f / stones; float z = Mathf.Lerp(0.85f, 1.25f, (float)random.NextDouble()); kit.Use("stone").Tint(i % 3 == 0 ? "B5A7BD" : i % 3 == 1 ? "A093AA" : "8E8199").Ball(Quaternion.Euler(0, a, 0) * V(0, 0.42f, r * 1.04f), V(1.02f, 0.62f, 0.78f) * z, V((float)random.NextDouble() * 16f, a, 0), 12, 8); }
                });
                Pool(V(0, 0, 0), 5.4f, 13, 4);
                Pool(V(5.6f, 0.35f, 6.2f), 3f, 9, 9);
                // 물이 떨어지는 대나무 관과 수건 걸이, 나무 마루
                kit.Use("wood").Tint("8FAE5A").Rod(V(3.7f, 1.7f, 4.7f), V(1.9f, 1.05f, 2.9f), 0.17f, 0.17f, 9);
                kit.Use("water#8FE8EA").Tube(new[] { V(1.9f, 1f, 2.9f), V(1.6f, 0.7f, 2.6f), V(1.5f, 0.2f, 2.5f) }, q => 0.12f, 7);
                kit.Use("wood").Tint("A87A50").Box(V(-5.2f, 0.12f, -4.6f), V(4.6f, 0.24f, 2.6f), V(0, 45, 0), 0.04f);
                kit.Within(V(-6.8f, 0.2f, -3.2f), -45f, () => { foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("6E472D").Rod(V(1.3f * s, 0, 0), V(1.3f * s, 1.7f, 0), 0.07f, 0.06f, 7); kit.Rod(V(-1.5f, 1.62f, 0), V(1.5f, 1.62f, 0), 0.055f, 0.055f, 7); foreach (var (x, c) in new[] { (-0.8f, "FFF7EC"), (0.05f, "FF9D8A"), (0.85f, "9FDCE4") }) kit.Use("paint").Tint(c).Box(V(x, 1.24f, 0.03f), V(0.62f, 0.86f, 0.09f), default, 0.03f); });
            }, true, p => { Smoke(p, V(0, 1.2f, 0), 4.2f, Color.white.Alpha(0.34f), 5f, 1.1f, V(6.5f, 0.3f, 6.5f), 6f); Smoke(p, V(5.6f, 1.4f, 6.2f), 3f, Color.white.Alpha(0.34f), 3f, 1.1f, V(3.4f, 0.3f, 3.4f), 5f); Lamp(p, V(0, 2.5f, 0), Big.Hex("7FE6E6"), 12f, 4f); });
            Set(spa, t, At(358.6f, 571.6f, 3f), 1f, 0f);

            Set(M.VolcanoSnail(), t, At(297f, 623f, 1f), 1.5f, 130f);
            Set(M.VolcanoSnail(), t, At(334f, 628.5f, 1f), 1.35f, 210f);
        }

        static void MinerThings(Kit kit)
        {
            Crate(kit, V(3.4f, 0, 4.3f), 0.9f, 20f, "8A6A5A");
            // 광석 수레
            kit.Within(V(-3.4f, 0, 4.8f), 24f, () =>
            {
                kit.Use("wood").Tint("8A6248").Box(V(0, 0.75f, 0), V(1.3f, 0.7f, 1.9f), default, 0.05f, 1.16f);
                foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Use("paint").Tint("4A3F50").Ring(V(0.72f * s, 0.34f, 0.6f * e), 0.28f, 0.07f, V(0, 0, 90), 14, 6).Tint("8C8598").Ball(V(0.74f * s, 0.34f, 0.6f * e), 0.09f, 7, 5);
                for (int i = 0; i < 8; i++) kit.Use(i % 3 == 0 ? "glow#FF8A3A" : "stone").Tint(i % 3 == 0 ? "FFFFFF" : "5A4C62").Ball(V(-0.35f + (i % 3) * 0.35f, 1.12f + (i / 6) * 0.2f, -0.6f + (i / 3) * 0.55f), V(0.28f, 0.22f, 0.26f), V(i * 30f, i * 50f, 0), 7, 5);
            });
        }

        static void Steps(Transform root, string name, (float x, float low, float high)[] list)
        {
            var kit = new Kit();
            foreach (var (x, low, high) in list)
            {
                Vector2 a = P(x, low), b = P(x, high);
                float length = b.y - a.y;
                int n = Mathf.RoundToInt(length / 0.95f);
                for (int i = 0; i < n; i++)
                {
                    float z = a.y + (i + 0.5f) * length / n, y = WorldLayout.Height(a.x, z);
                    kit.Use("stone").Tint(i % 2 == 0 ? "A093AA" : "91849B").Box(root.InverseTransformPoint(V(a.x, y - 0.12f, z)), V(5.6f, 0.4f, length / n * 1.02f), default, 0.05f);
                }
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < n; i += 2)
                    {
                        float z = a.y + (i + 1f) * length / n, y = Mathf.Max(WorldLayout.Height(a.x, z), WorldLayout.Height(a.x + 3.1f * s, z) - 0.2f);
                        kit.Use("stone").Tint(i % 4 == 0 ? "5F516B" : "6C5E76").Box(root.InverseTransformPoint(V(a.x + 3.15f * s, y + 0.05f, z)), V(0.7f, 1.3f, length / n * 1.96f), default, 0.08f);
                    }
            }
            kit.Put(name, Group(name, root));
        }

        // 계단식 땅의 앞면을 곧은 축대로 마감한다. gaps는 계단 자리
        static void Terrace(Transform root, string name, float x0, float x1, float back, float front, float top, float[] gaps)
        {
            var kit = new Kit();
            var random = new System.Random(name.Length);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float zb = P(0, back).y, zf = P(0, front).y;
            var cuts = new List<float> { x0 };
            foreach (float g in gaps) { cuts.Add(g - 3.05f); cuts.Add(g + 3.05f); }
            cuts.Add(x1);
            var t = Group(name, root);
            for (int c = 0; c < cuts.Count; c += 2)
            {
                float a = P(cuts[c], 0).x, b = P(cuts[c + 1], 0).x;
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2.1f));
                for (int i = 0; i < n; i++)
                {
                    float xa = Mathf.Lerp(a, b, (float)i / n), xb = Mathf.Lerp(a, b, (i + 1f) / n), x = (xa + xb) / 2f, w = xb - xa;
                    float low = Mathf.Min(WorldLayout.Height(x, zf), WorldLayout.Height(x, zf - 1f)) - 0.9f, up = Mathf.Min(top, Mathf.Max(WorldLayout.Height(x, zb + 0.6f), low + 1.3f)) + 0.1f;
                    // 윗면 바닥돌
                    kit.Use("stone").Tint(random.NextDouble() < 0.5 ? "8D7F96" : "80728A").Box(root.InverseTransformPoint(V(x, up - 0.3f, (zb + zf) / 2f + 0.2f)), V(w * 0.99f, 0.6f, zb - zf - 0.4f), default, 0.05f);
                    // 앞면: 어긋나게 쌓은 큰 돌
                    int rows = Mathf.Max(1, Mathf.RoundToInt((up - low - 0.2f) / 0.72f));
                    float h = (up - low - 0.2f) / rows;
                    for (int r = 0; r < rows; r++)
                    {
                        float shift = r % 2 == 0 ? 0f : w * 0.5f;
                        string[] tones = { "5A4C62", "66576F", "4F4258", "6F607A" };
                        kit.Use("stone").Tint(tones[random.Next(4)]).Box(root.InverseTransformPoint(V(x + shift * (i == n - 1 ? 0f : 1f), low + (r + 0.5f) * h, zf + 0.35f + r * 0.05f)), V(w * 0.99f, h * 0.98f, 0.9f + R(-0.08f, 0.08f)), default, 0.09f);
                    }
                    kit.Use("stone").Tint(i % 2 == 0 ? "A093AA" : "91849B").Box(root.InverseTransformPoint(V(x, up + 0.16f, zf + 0.42f)), V(w * 0.97f, 0.5f, 0.85f), default, 0.08f);
                }
            }
            kit.Put(name, t, true);
        }

        // ---------- 등불마을 ----------

        static GameObject StiltHouse(string name, string roof, int seed, Action<Kit> extra = null) => Kit.Model(name, kit =>
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            const float w = 8.6f, d = 7.8f;
            foreach (float x in new[] { -3.7f, 0f, 3.7f }) foreach (float z in new[] { -3.3f, 0f, 3.3f })
            {
                kit.Use("wood").Tint("5E4630", R(0.9f, 1.1f)).Rod(V(x * 1.04f, -5.4f, z * 1.04f), V(x, -0.2f, z), 0.24f, 0.2f, 9);
                if (z > 1f && x < 3f) kit.Tint("6E5238").Beam(V(x, -2.1f, z), V(x + 3.7f, -0.5f, z), 0.12f, 0.16f);
            }
            kit.Tint("6E5238"); foreach (float z in new[] { -3.3f, 0f, 3.3f }) kit.Box(V(0, -0.36f, z), V(w, 0.3f, 0.32f));
            for (int i = 0; i < 17; i++) kit.Tint(i % 2 == 0 ? "A2855F" : "8F7452", R(0.94f, 1.05f)).Box(V(-w / 2f + 0.25f + i * (w - 0.5f) / 16f, -0.1f, 0), V(0.5f, 0.2f, d + R(-0.2f, 0.2f)), default, 0.03f);
            // 벽
            kit.Within(V(0, 0, -0.75f), 0f, () =>
            {
                kit.Use("wood").Tint("E2C897").Box(V(0, 1.6f, 0), V(5.8f, 3.2f, 4.8f), default, 0.05f);
                kit.Tint("6B4A32");
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) kit.Box(V(2.9f * sx, 1.6f, 2.4f * sz), V(0.3f, 3.3f, 0.3f));
                foreach (float y in new[] { 0.12f, 3.14f }) { kit.Box(V(0, y, 2.42f), V(5.9f, 0.24f, 0.16f)).Box(V(0, y, -2.42f), V(5.9f, 0.24f, 0.16f)); foreach (int s in new[] { -1, 1 }) kit.Box(V(2.92f * s, y, 0), V(0.16f, 0.24f, 4.9f)); }
                // 네모 문과 둥근 창
                kit.Tint("4A3122").Box(V(-1.35f, 1.24f, 2.42f), V(1.72f, 2.5f, 0.2f)).Tint("7C5236").Box(V(-1.35f, 1.18f, 2.5f), V(1.4f, 2.28f, 0.16f));
                kit.Use("paint").Tint("5E3C26"); foreach (float x in new[] { -1.82f, -1.35f, -0.88f }) kit.Box(V(x, 1.18f, 2.59f), V(0.035f, 2.2f, 0.02f), default, 0f);
                kit.Tint("F2C14E").Ball(V(-0.82f, 1.12f, 2.63f), 0.08f, 9, 6);
                RoundWindow(kit, V(1.35f, 1.75f, 2.44f), 0.68f, 0f, "6B4A32", "FFC94A", true, seed);
                RoundWindow(kit, V(2.94f, 1.8f, 0), 0.56f, 90f, "6B4A32", "FFC94A"); RoundWindow(kit, V(-2.94f, 1.8f, 0), 0.56f, -90f, "6B4A32", "FFC94A"); RoundWindow(kit, V(0, 1.8f, -2.44f), 0.56f, 180f, "6B4A32", "FFC94A");
                HipRoof(kit, 3.34f, new Vector2(8.4f, 7.4f), new Vector2(0.5f, 0.4f), 3.9f, roof, 7, 0.78f, "wood", "6B4A32");
                kit.Use("paint").Tint("F2C14E").Ball(V(0, 7.62f, 0), 0.2f, 10, 7);
                // 처마에 매단 등불
                kit.Tint("5E3C26").Rod(V(3.7f, 3.36f, 2.9f), V(3.7f, 2.72f, 2.9f), 0.03f, 0.03f, 5);
                LampHead(kit, V(3.7f, 2.3f, 2.9f), "FFC03A", "5E3C26", 0.4f);
            });
            // 난간
            kit.Use("wood").Tint("7A5E42");
            foreach (var (a, b) in new[] { (V(-4.1f, 0, 3.7f), V(-4.1f, 0, -3.7f)), (V(-4.1f, 0, -3.7f), V(4.1f, 0, -3.7f)), (V(4.1f, 0, -3.7f), V(4.1f, 0, 3.7f)), (V(-4.1f, 0, 3.7f), V(-2f, 0, 3.7f)), (V(4.1f, 0, 3.7f), V(2f, 0, 3.7f)) })
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.9f));
                for (int i = 0; i <= n; i++) kit.Rod(Vector3.Lerp(a, b, (float)i / n) + V(0, -0.3f, 0), Vector3.Lerp(a, b, (float)i / n) + V(0, 0.95f, 0), 0.085f, 0.075f, 7);
                kit.Beam(a + V(0, 0.9f, 0), b + V(0, 0.9f, 0), 0.1f, 0.1f).Beam(a + V(0, 0.5f, 0), b + V(0, 0.5f, 0), 0.07f, 0.07f);
            }
            extra?.Invoke(kit);
        }, true, t => Lamp(t, V(3.7f, 2.3f, 2.3f), Big.Hex("FFB43A"), 10f, 5f));

        // 큰 등불버섯. 갓 밑이 밝게 빛난다
        static GameObject LampMushroom(string name, float R, float stem, float height, int dots, string cap = "FFC33E", string dot = "FF8A36", bool lit = true) => Kit.Model(name, kit =>
        {
            float r = R * 0.27f;
            Color low = Kit.Hex("CDB98A"), high = Kit.Hex("FFF3CF");
            kit.Use("paint").Tube(Enumerable.Range(0, 13).Select(i => { float q = i / 12f; return V(Mathf.Sin(q * 2.6f) * R * 0.05f, -0.8f + q * (stem + 1.4f), Mathf.Sin(q * 1.9f + 0.6f) * R * 0.04f - R * 0.022f); }).ToArray(), q => r * (1.25f - 0.62f * Mathf.Pow(q, 0.6f) + 0.22f * Mathf.Exp(-q * 14f)), 22, (u, v) => Color.Lerp(low, high, v * 1.5f) * (Mathf.RoundToInt(u * 22f) % 3 == 0 ? 0.93f : 1f));
            kit.Lathe(V(0, stem * 0.72f, 0), 26, new[] { Kit.P(r * 0.8f, r * 0.1f), Kit.P(r * 1.5f, -r * 0.4f), Kit.P(r * 1.56f, -r * 0.3f), Kit.P(r * 1.1f, r * 0.2f), Kit.P(r * 0.7f, r * 0.45f) }, (u, v) => Kit.Hex("F6E4B4") * (Mathf.RoundToInt(u * 26f) % 2 == 0 ? 1f : 0.9f));
            kit.Use("lit#" + cap).Cap(V(0, stem, 0), R, height, cap, "FFE9A8", dot, dots, 0.13f, 5, 0.1f);
            // 빛나는 주름
            kit.Use("glow#FFC64A");
            for (int i = 0; i < 28; i++) { var o = Quaternion.Euler(0, i * 360f / 28f, 0); kit.Beam(V(0, stem - height * 0.012f, 0) + o * V(0, 0, R * 0.26f), V(0, stem - height * 0.075f, 0) + o * V(0, 0, R * 0.84f), R * 0.03f, height * 0.05f, 0.01f); }
            for (int i = 0; i < 4; i++) { float a = i * 97f + 20f; var at = Quaternion.Euler(0, a, 0) * V(0, 0, r * 1.7f + i % 2 * 0.8f); kit.Use("paint").Tint("EBDCB0").Rod(at + V(0, -0.5f, 0), at + V(0, 0.9f + i * 0.25f, 0), 0.16f, 0.12f, 8); kit.Use("lit#" + cap).Cap(at + V(0, 0.8f + i * 0.25f, 0), 0.62f + 0.12f * (i % 3), 0.5f, cap, "FFE9A8", dot, 4, 0.16f, i + 2, 0.1f); }
        }, true, t => { if (!lit) return; Lamp(t, V(0, stem * 0.8f, 0), Big.Hex("FFC860"), R * 3.4f, 5f + R); Sparks(t, V(0, stem * 0.55f, 0), V(R * 1.6f, stem * 0.7f, R * 1.6f), Kit.Hex("FFD98A"), 5f + R * 0.6f, 0.2f, 0.25f, 7f); });

        static void LanternVillage()
        {
            var t = Village("등불마을", 618, 1064, 0f);
            const float deck = 1.4f;
            Vector3 World(float x, float y) { var p = P(x, y); return V(p.x, deck, p.y); }
            var boards = TimbersOf("swamp");

            Set(LampMushroom("Lamp Mushroom Big", 10.2f, 11.5f, 7.2f, 12), t, Spot(t, 616.5f, 1061f, 2f, -0.1f), 1f, 0f);

            // 집으로 가는 샛길: 마지막 점이 집 마루 앞이다
            void Home(GameObject prefab, float hx, float hy, params (float x, float y)[] path)
            {
                var way = path.Select(q => World(q.x, q.y)).ToList();
                Vector3 home = World(hx, hy), from = way[way.Count - 1], dir = Flat(home - from).normalized;
                Set(prefab, t, t.InverseTransformPoint(home + V(0, 0.06f, 0)), 1f, Toward(home, from));
                way.Add(home - dir * 3.9f);
                Walkway($"Way Lantern {hx:0},{hy:0}", t, way, 2.6f, boards, 0f, true, 0f, false);
            }
            Home(StiltHouse("Stilt Lantern Shop", "7F9F48", 3, kit =>
            {
                for (int i = 0; i < 4; i++) { kit.Use("paint").Tint("5E3C26").Rod(V(-3.6f + i * 0.7f, 2.3f, 3.3f), V(-3.6f + i * 0.7f, 1.95f - (i % 2) * 0.2f, 3.3f), 0.02f, 0.02f, 5); }
                kit.Use("wood").Tint("7A5238").Rod(V(-3.95f, 0, 3.3f), V(-3.95f, 2.4f, 3.3f), 0.07f, 0.06f, 7).Rod(V(-4f, 2.32f, 3.3f), V(-1.2f, 2.32f, 3.3f), 0.055f, 0.055f, 7);
                string[] glow = { "FFC03A", "FF9A4A", "9FE07A", "C99BFF" }; for (int i = 0; i < 4; i++) LampHead(kit, V(-3.6f + i * 0.7f, 1.7f - (i % 2) * 0.2f, 3.3f), glow[i], "5E3C26", 0.2f);
            }), 593.5f, 1057.6f, (609.5f, 1077f), (600.6f, 1066.8f));
            Home(StiltHouse("Stilt Herb House", "B5783F", 5, kit =>
            {
                kit.Use("wood").Tint("7A5238").Rod(V(2.2f, 2.3f, 3.35f), V(4.2f, 2.3f, 3.35f), 0.05f, 0.05f, 7).Rod(V(4.1f, 0, 3.35f), V(4.1f, 2.4f, 3.35f), 0.07f, 0.06f, 7);
                for (int i = 0; i < 4; i++) for (int k = 0; k < 5; k++) kit.Use("paint").Tint(i % 2 == 0 ? "7FA24A" : "A98BC9").Ball(V(2.4f + i * 0.5f + (k % 2 - 0.5f) * 0.12f, 2.15f - k * 0.13f, 3.35f), V(0.12f - k * 0.012f, 0.11f, 0.1f), default, 7, 5);
                foreach (int i in new[] { 0, 1, 2 }) { kit.Use("stone").Tint("A8694A").Lathe(V(-3.4f + i * 0.62f, 0, 3.2f), 12, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.27f, 0.36f), Kit.P(0.2f, 0.36f), Kit.P(0, 0.3f) }); kit.Use("paint").Tint("6FA04A").Ball(V(-3.4f + i * 0.62f, 0.52f, 3.2f), V(0.28f, 0.24f, 0.28f), default, 9, 6); }
            }), 643.4f, 1057.2f, (625.4f, 1067.4f), (636.4f, 1064.4f));
            Home(StiltHouse("Stilt Chief House", "7355A8", 7, kit =>
            {
                kit.Use("wood").Tint("8D6244").Rod(V(-3.4f, 0, -3.2f), V(-3.4f, 8.6f, -3.2f), 0.1f, 0.07f, 8);
                kit.Use("paint").Tint("FFC03A").Surface(10, 6, (u, v) => V(-3.36f + u * 1.7f, 7.2f + v * 1.1f, -3.2f + Mathf.Sin(u * 7f) * 0.13f * u), (u, v) => Kit.Hex(v > 0.35f && v < 0.65f ? "7355A8" : "FFC24A"), false, false, 1);
            }), 586.6f, 1080.2f, (590.2f, 1073f));
            Home(StiltHouse("Stilt Inn", "7F9F48", 9), 648.6f, 1076.2f, (646.4f, 1084.4f));
            Home(StiltHouse("Stilt Herbalist", "B5783F", 11), 602.6f, 1091.6f, (613f, 1080f), (608.6f, 1087f));
            Home(StiltHouse("Stilt Boatman", "3F8A84", 13, kit =>
            {
                kit.Within(V(-3.7f, 0.9f, 3.75f), 0f, () => { kit.Use("paint").Tint("E8603C").Ring(V(0, 0, 0), 0.42f, 0.12f, V(90, 0, 0), 18, 7).Tint("FFF4DC"); foreach (float a in new[] { 0f, 90f, 180f, 270f }) kit.Box(Quaternion.Euler(0, 0, a) * V(0.42f, 0, 0), V(0.27f, 0.2f, 0.27f), V(0, 0, a), 0.04f); });
                foreach (float x in new[] { 2.9f, 3.3f }) kit.Use("wood").Tint("B98A5E").Rod(V(x, 0, 3.4f), V(x + 0.2f, 2.9f, 2f), 0.05f, 0.05f, 6).Box(V(x + 0.23f, 3f, 1.94f), V(0.26f, 0.7f, 0.06f), V(-26, 0, 0));
            }), 634.6f, 1092.6f, (632.6f, 1084.2f));

            // 가운데 마루와 거점 유리병
            var plaza = Kit.Model("Lantern Plaza", kit =>
            {
                for (int i = 0; i < 24; i++) { float x = -5.6f + i * 0.487f, z = Mathf.Sqrt(Mathf.Max(0.4f, 34f - x * x)); kit.Use("wood").Tint(i % 2 == 0 ? "A2855F" : "8F7452").Box(V(x, -0.02f, 0), V(0.48f, 0.2f, z * 2f), default, 0.03f); }
                for (int i = 0; i < 10; i++) { var o = Quaternion.Euler(0, i * 36f, 0) * V(0, 0, 5.1f); kit.Tint("5E4630").Rod(o + V(0, -5f, 0), o + V(0, -0.1f, 0), 0.24f, 0.2f, 9); }
                kit.Tint("6E5238").Ring(V(0, -0.2f, 0), 5.75f, 0.17f, default, 40, 7);
            }, true);
            var hub = World(617.4f, 1080f);
            Set(plaza, t, t.InverseTransformPoint(hub) + V(0, 0.08f, 0), 1f, 0f);
            BigJar(t, t.InverseTransformPoint(hub) + V(0, 0.05f, 0), 2.5f, "8B8378");

            // 나루터와 뗏목
            Walkway("Way Lantern Pier", t, new List<Vector3> { World(617.8f, 1084f), World(618.2f, 1089f), World(618.4f, 1093.4f) }, 3f, boards, 0f, true, 0f, false);
            var raft = Kit.Model("Raft", kit =>
            {
                for (int i = 0; i < 7; i++) kit.Use("wood").Tint(i % 2 == 0 ? "A2855F" : "8A6E4C").Rod(V(-1.5f + i * 0.5f, 0, -2.3f - (i % 2) * 0.15f), V(-1.5f + i * 0.5f, 0, 2.3f + (i % 3) * 0.12f), 0.25f, 0.24f, 10);
                foreach (float z in new[] { -1.6f, 0f, 1.6f }) kit.Tint("6E5238").Box(V(0, 0.24f, z), V(3.4f, 0.12f, 0.24f));
                kit.Tint("5E4630").Rod(V(-1.1f, 0.1f, -1.3f), V(-1.1f, 2.7f, -1.3f), 0.08f, 0.06f, 8).Rod(V(-1.1f, 2.6f, -1.3f), V(-0.5f, 2.65f, -1.3f), 0.05f, 0.045f, 6);
                LampHead(kit, V(-0.55f, 2.25f, -1.3f), "FFC03A", "5E3C26", 0.24f);
                kit.Tint("B98A5E").Rod(V(1f, 0.35f, -2f), V(1.4f, 0.35f, 2.8f), 0.05f, 0.05f, 6);
            }, false, p => Lamp(p, V(-0.5f, 2.4f, -1.2f), Big.Hex("FFB43A"), 7f, 4f));
            var float_ = Group("Raft Float", t, t.InverseTransformPoint(V(P(612.6f, 1092f).x, WorldLayout.WaterLevel + 0.12f, P(612.6f, 1092f).y)));
            Set(raft, float_, Vector3.zero, 1f, 14f); Wobble(float_, 0.6f, V(1.4f, 0, 1.8f), V(0, 0.05f, 0));
            var post = LampPost("Lamp Post Swamp", "4C5A50", "FFC03A", 2.8f);
            foreach (var (x, y) in new[] { (606.4f, 1068f), (625.8f, 1058.4f), (612f, 1053f), (578f, 1064.6f), (655f, 1084.4f), (640.5f, 1031f) }) Set(post, t, Spot(t, x, y, 0.4f), 1f);
        }

        // ---------- 조개 도시 ----------

        static GameObject ShellHouse(string name, string tone, string pale, float r, float h, int seed, Action<Kit> extra = null, Action<Transform> more = null) => Kit.Model(name, kit =>
        {
            kit.Use("stone").Tint("D9CDB4").Drum(V(0, -1f, 0), r * 1.1f, 1.18f, 30, 0.1f);
            kit.Use("shell").Conch(V(0, 0.05f, 0), r, h, 3.25f, tone, pale, V(0, seed * 47f, 0), 0.32f, 0.86f, 44, 60);
            // 문: 껍데기 입구처럼 둥글게 말린 테두리
            float door = Mathf.Lerp(1.5f, 2.2f, Mathf.InverseLerp(3.4f, 5.6f, r)), tall = door * 1.7f, z = r * 0.86f;
            var rim = Kit.ArchLine(door + 0.35f, tall + 0.2f, 14).Skip(1).ToList(); rim.Add(new Vector2(-(door + 0.35f) / 2f, 0f));
            kit.Use("shell").Tint(pale).Extrude(V(0, 0.1f, z - r * 0.35f), Kit.ArchLine(door + 0.6f, tall + 0.34f, 14), r * 0.35f + 0.55f, default, 0.12f);
            kit.Tint(tone).Tube(rim.Select(p => V(p.x, p.y + 0.12f, z + 0.56f)).ToArray(), q => 0.2f, 9);
            kit.Use("glow#FFCB4E").Extrude(V(0, 0.12f, z + 0.5f), Kit.ArchLine(door, tall, 12), 0.09f, default, 0.02f);
            kit.Use("paint").Tint("B9924E").Box(V(0, tall * 0.46f, z + 0.6f), V(0.06f, tall * 0.88f, 0.03f), default, 0f).Box(V(0, tall * 0.5f, z + 0.6f), V(door * 0.94f, 0.06f, 0.03f), default, 0f);
            kit.Use("stone").Tint("CFE0E6").Drum(V(0, -0.5f, z + 1.4f), door * 0.95f, 0.62f, 20, 0.06f);
            // 창
            foreach (var (yaw, y, k) in new[] { (48f, 0.26f, 0.83f), (-52f, 0.3f, 0.8f), (12f, 0.52f, 0.6f), (180f, 0.28f, 0.82f), (128f, 0.5f, 0.6f), (-120f, 0.42f, 0.7f) })
            {
                var o = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                kit.Within(o * r * k + V(0, h * y, 0), yaw, () => { kit.Use("shell").Tint(pale).Lathe(V(0, 0, -0.5f), 16, new[] { Kit.P(0, 0), Kit.P(0.62f, 0), Kit.P(0.64f, 0.8f), Kit.P(0.5f, 0.94f), Kit.P(0, 0.8f) }, null, V(90, 0, 0)); kit.Use("glow#FFCB4E").Extrude(V(0, 0, 0.32f), Kit.Disc(0.42f, 16), 0.12f, default, 0.02f); kit.Use("paint").Tint("B9924E").Ring(V(0, 0, 0.44f), 0.43f, 0.06f, V(90, 0, 0), 18, 6); });
            }
            // 꼭대기 진주
            kit.Use("paint").Tint("FFF8F4").Ball(V(0, h + 0.18f, 0), 0.34f, 14, 9).Tint("F2C14E").Ring(V(0, h - 0.1f, 0), 0.26f, 0.09f, default, 14, 6);
            extra?.Invoke(kit);
        }, true, more);

        static GameObject PearlStand(float size = 1f) => Kit.Model("Pearl Stand", kit =>
        {
            kit.Use("stone").Tint("B7C9DA").Lathe(V(0, -0.4f, 0), 20, new[] { Kit.P(0, 0), Kit.P(1.25f, 0), Kit.P(1.25f, 0.6f), Kit.P(0.82f, 0.95f), Kit.P(0.72f, 1.6f), Kit.P(1.02f, 1.9f), Kit.P(0.9f, 2f), Kit.P(0, 1.86f) });
            for (int i = 0; i < 9; i++) kit.Use("shell").Tint(i % 2 == 0 ? "FFD9E4" : "FFF1EC").Within(V(0, 1.5f, 0), i * 40f, () => kit.Surface(5, 6, (u, v) => V((u - 0.5f) * 0.72f * (0.4f + v), 0.05f + v * 0.85f - v * v * 0.2f, 0.5f + v * 0.62f - (u - 0.5f) * (u - 0.5f) * 0.4f), null, false, false, 1));
            kit.Use("glow#FFF1F4").Ball(V(0, 2.55f, 0), 0.95f, 22, 14);
            kit.Use("paint").Tint("FFFFFF").Ball(V(-0.36f, 2.95f, 0.72f), V(0.17f, 0.13f, 0.07f), V(-28, -26, 0), 9, 6);
        }, true, t => Lamp(t, V(0, 3.4f, 0), Big.Hex("FFE9F2"), 12f, 5f));

        // 공기 방울 천장. 밖에서 헤엄쳐 들어온다
        static void Dome(Transform root, string name, float radius, float height, Vector3 at, string rim = "F4E4EA")
        {
            var t = Group(name, root, at);
            var kit = new Kit();
            kit.Use("bubble").Surface(72, 22, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI / 2f;
                return V(Mathf.Cos(a) * Mathf.Cos(b) * radius, Mathf.Sin(b) * height - 0.3f, Mathf.Sin(a) * Mathf.Cos(b) * radius);
            }, null, true, false, 0);
            int n = Mathf.RoundToInt(radius * 1.55f);
            var random = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n, z = Mathf.Lerp(0.8f, 1.3f, (float)random.NextDouble());
                var o = Quaternion.Euler(0, a, 0) * V(0, 0, radius + 0.1f);
                float ground = root.InverseTransformPoint(V(0, WorldLayout.Height(root.TransformPoint(at + o).x, root.TransformPoint(at + o).z), 0)).y - at.y;
                if (Mathf.Abs(ground) > 3f) ground = Mathf.Clamp(ground, -1f, 3f);
                kit.Use("shell").Tint(i % 4 == 0 ? "FFC9BC" : i % 4 == 2 ? "D9D2F2" : rim).Ball(o + V(0, ground + 0.15f, 0), V(1.05f, 0.62f, 0.8f) * z, V(0, a, (float)random.NextDouble() * 16f - 8f), 12, 8);
            }
            kit.Put(name, t, false, false);
        }

        static void Coral(Kit kit, Vector3 at, float size, string tone, string tip, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Color low = Kit.Hex(tone), high = Kit.Hex(tip);
            void Branch(Vector3 from, Vector3 way, float length, float r, int level)
            {
                Vector3 bend = V(R(-0.3f, 0.3f), 0.3f, R(-0.3f, 0.3f)), mid = from + way * length * 0.5f, end = mid + (way + bend).normalized * length * 0.5f;
                kit.Use("paint").Tube(new[] { from, mid, end }, q => Mathf.Lerp(r, r * 0.72f, q), 8, (u, v) => Color.Lerp(low, high, (level + v) / 3f));
                if (level == 2) return;
                for (int i = 0; i < 2 + level % 2; i++) Branch(i == 0 ? end : Vector3.Lerp(mid, end, 0.4f), (way + V(R(-1f, 1f), R(0f, 0.5f), R(-1f, 1f)) * 0.85f).normalized, length * R(0.55f, 0.78f), r * 0.7f, level + 1);
            }
            for (int i = 0; i < 4; i++) { float a = i * 90f + R(-25f, 25f); Branch(at, (Quaternion.Euler(0, a, 0) * V(0, 1f, i == 0 ? 0.1f : 0.6f)).normalized, size * R(0.5f, 0.75f), size * 0.12f, 0); }
        }

        static GameObject CoralPlant(string name, string tone, string tip, int seed) => Kit.Model(name, kit => Coral(kit, V(0, -0.2f, 0), 2f, tone, tip, seed));

        static void ShellCity()
        {
            var t = Village("조개 도시", 992, 100, WorldLayout.Height(P(992, 100).x, P(992, 100).y));
            Vector3 At(float lx, float ly) => V((lx - 200f) * 0.197f, 0f, (164f - ly) * 0.266f);
            void House(GameObject prefab, float lx, float ly) { var at = At(lx, ly); Set(prefab, t, at, 1f, Toward(at, V(at.x * 0.25f, 0, at.z > 0 ? 0f : at.z * 0.55f))); }

            House(ShellHouse("Shell Chief", "B48CF0", "EFE4FF", 5.7f, 12.6f, 1, kit =>
            {
                foreach (int s in new[] { -1, 1 }) { kit.Use("wood").Tint("C9B27A").Rod(V(3.6f * s, 0, 6.4f), V(3.6f * s, 4.6f, 6.4f), 0.1f, 0.08f, 8); kit.Use("paint").Tint("FFE08A").Ball(V(3.6f * s, 4.75f, 6.4f), 0.18f, 10, 7); kit.Surface(8, 9, (u, v) => V(3.6f * s + 0.1f * s + u * 1.15f * s, 4.4f - v * 2f + (v > 0.95f ? Mathf.Abs(u - 0.5f) * 0.8f : 0f), 6.4f + 0.14f * Mathf.Sin(v * 5f + u * 3f)), (u, v) => Kit.Hex(Mathf.Abs(u - 0.5f) < 0.16f ? "FFF6D8" : "B48CF0"), false, false, 1); }
            }, p => Lamp(p, V(0, 3f, 7.4f), Big.Hex("FFD27A"), 12f, 6f)), 200, 90);
            House(ShellHouse("Shell Breath", "FFA676", "FFE6D2", 4.3f, 9.6f, 2, kit => Sign(kit, V(3f, 0, 5.4f), -14f, "FFF4E8", k => { foreach (var (x, y, r) in new[] { (-0.14f, -0.1f, 0.26f), (0.2f, 0.16f, 0.17f), (-0.05f, 0.34f, 0.11f) }) k.Use("glow#9FE6FF").Ball(V(x, y, 0.08f), V(r, r, 0.08f), default, 14, 8); })), 128, 104);
            House(ShellHouse("Shell Pearl", "FFC95E", "FFF5D8", 4.3f, 9.6f, 3, kit => Sign(kit, V(-3f, 0, 5.4f), 14f, "F4E8F4", k => k.Use("glow#FFF1F4").Ball(V(0, 0.04f, 0.1f), V(0.3f, 0.3f, 0.14f), default, 16, 9).Use("shell").Tint("FF9DB6").Extrude(V(0, -0.36f, 0.02f), Kit.Disc(0.42f, 14, 0.5f), 0.1f, default, 0.03f))), 274, 103);
            House(ShellHouse("Shell Inn", "6FD6B6", "DDFCF0", 4.1f, 9f, 4), 76, 166);
            House(ShellHouse("Shell Rest", "FF8CA8", "FFE2E9", 4.1f, 9f, 5, kit => Sign(kit, V(3f, 0, 5.2f), -14f, "FFF4F6", k => SpiralIcon(k, "4F8FD9"))), 326, 163);
            House(ShellHouse("Shell Fisher A", "FFC95E", "FFF5D8", 3.7f, 8.2f, 6), 140, 252);
            House(ShellHouse("Shell Fisher B", "6FD6B6", "DDFCF0", 3.7f, 8.2f, 7), 264, 252);

            var market = Stall("Stall Shell", "45BFE2", "FFFDF4", "C9B08A", new[] { "FF9DB6", "FFF1EC", "9FDCF2", "FFD35C" });
            var florist = Stall("Stall Coral", "FF86A8", "FFFDF4", "C9B08A", new[] { "FF7A8E", "C79BFF", "FFB35C", "FF9DD0" });
            var a_ = At(120, 206); Set(market, t, a_, 1.15f, Toward(a_, Vector3.zero)); a_ = At(280, 208); Set(florist, t, a_, 1.15f, Toward(a_, Vector3.zero));
            BigJar(t, Vector3.zero, 3.4f, "B7C9DA");
            var pearl = PearlStand(); Set(pearl, t, V(-7.1f, 0, 2.6f), 1f); Set(pearl, t, V(7.1f, 0, 2.6f), 1f);

            // 해류 정류장: 물살이 도는 고리
            var ring = Kit.Model("Current Ring", kit =>
            {
                kit.Use("stone").Tint("B7C9DA").Box(V(0, 0.05f, 0), V(8.4f, 0.7f, 3.4f), default, 0.12f).Tint("CFDCE8").Box(V(0, 0.42f, 0), V(7f, 0.3f, 2.4f), default, 0.08f);
                kit.Use("paint").Tint("F6CE5A").Ring(V(0, 4.1f, 0), 3.5f, 0.42f, V(90, 0, 0), 48, 12);
                for (int i = 0; i < 12; i++) { float q = i * 30f * Mathf.Deg2Rad; kit.Use(i % 3 == 0 ? "glow#8FE6FF" : "paint").Tint(i % 3 == 0 ? "FFFFFF" : "D9A83A").Ball(V(Mathf.Cos(q) * 3.5f, 4.1f + Mathf.Sin(q) * 3.5f, 0), V(0.34f, 0.34f, 0.56f), default, 10, 7); }
                kit.Use("bubble").Extrude(V(0, 4.1f, -0.02f), Kit.Disc(3.2f, 40), 0.04f, default, 0.01f, true);
                kit.Use("glow#DFFBFF").Tube(Enumerable.Range(0, 60).Select(i => { float q = i / 59f, w = q * Mathf.PI * 5.2f; return V(Mathf.Cos(w) * q * 2.9f, 4.1f + Mathf.Sin(w) * q * 2.9f, 0.06f); }).ToArray(), q => 0.05f + 0.09f * q, 6);
            }, false, p => { Lamp(p, V(0, 4f, 1.6f), Big.Hex("8FE6FF"), 13f, 6f); foreach (int s in new[] { -1, 1 }) Box(p, V(3.6f * s, 3.4f, 0), V(1.2f, 6.8f, 1f)); });
            Set(ring, t, V(0.4f, 0f, -26.5f), 1f, 0f);

            // 산호 화단과 물 달팽이
            var beds = new[] { CoralPlant("Coral Bed Pink", "F0607E", "FFC2CC", 3), CoralPlant("Coral Bed Violet", "8E6BE0", "DCC9FF", 5), CoralPlant("Coral Bed Orange", "F28A3A", "FFE0A8", 9) };
            foreach (var (x, z, k, s) in new[] { (-19f, 9f, 0, 1f), (19f, 9f, 1, 1f), (-8.5f, 15.5f, 2, 0.8f), (9.4f, 15.5f, 0, 0.8f), (-26.5f, -11f, 1, 1.15f), (27f, -11f, 2, 1.1f), (-5.6f, -19f, 0, 0.7f), (6.8f, -19f, 1, 0.7f), (-31f, 6f, 2, 1f), (31.5f, 6f, 0, 1.05f), (0f, 31.5f, 1, 1.2f), (-19f, -26f, 0, 1f), (20.5f, -26f, 2, 1f) }) Set(beds[k], t, V(x, 0, z), s, x * 31f);
            Set(M.Friend("Nomal"), t, V(-22.5f, 0, -19f), 1.5f, 40f); Set(M.Friend("Water"), t, V(23.4f, 0, -19f), 1.5f, -50f);
            var lamp = Kit.Model("Shell Lamp", kit =>
            {
                kit.Use("stone").Tint("CFDCE8").Drum(V(0, -0.35f, 0), 0.42f, 0.6f, 14, 0.06f, 0.32f);
                kit.Use("shell").Tint("FFE6DC").Tube(new[] { V(0, 0.1f, 0), V(0.05f, 1.4f, 0), V(0, 2.7f, 0) }, q => Mathf.Lerp(0.15f, 0.1f, q), 9);
                kit.Conch(V(0, 2.62f, 0), 0.5f, 0.9f, 2.2f, "FFC9BC", "FFFFFF", V(180, 0, 0), 0.3f, 0.7f, 16, 14);
                kit.Use("glow#FFE08A").Ball(V(0, 2.95f, 0), 0.36f, 14, 9);
            }, false, p => { var c = p.gameObject.AddComponent<CapsuleCollider>(); c.center = V(0, 1.4f, 0); c.radius = 0.2f; c.height = 3f; Lamp(p, V(0, 3.2f, 0), Big.Hex("FFE08A"), 9f, 4f); });
            foreach (var (x, z) in new[] { (-14f, 2.6f), (-24f, -4f), (-32f, 2.6f), (14f, 2.6f), (24f, -4f), (32f, 2.6f), (2.8f, 12.6f), (-2.8f, 12.6f), (2.8f, -14f), (-2.8f, -14f), (3f, -33f), (-3f, -33f) }) Set(lamp, t, V(x, 0, z), 1f);

            Dome(t, "City Bubble", 38f, 16.4f, Vector3.zero);
            // 길이 방울을 지나는 곳의 조개 문
            var gate = Kit.Model("Shell Gate", kit =>
            {
                var arch = Enumerable.Range(0, 25).Select(i => { float q = i / 24f * Mathf.PI; return V(Mathf.Cos(q) * 3f, Mathf.Sin(q) * 4.6f - 0.3f, 0); }).ToArray();
                kit.Use("shell").Tube(arch, q => 0.42f, 12, (u, v) => Kit.Hex(Mathf.FloorToInt(v * 18f) % 2 == 0 ? "FFD0C4" : "FFF6F0"));
                foreach (int s in new[] { -1, 1 }) kit.Use("stone").Tint("CFDCE8").Drum(V(3f * s, -0.5f, 0), 0.85f, 0.9f, 16, 0.08f);
                for (int i = 0; i < 9; i++) { float q = (i - 4) * 17f; kit.Use("shell").Tint(i % 2 == 0 ? "FFB4C4" : "FFE4EA").Within(V(0, 4.3f, 0), V(0, 0, -q), Vector3.one, () => kit.Surface(4, 5, (u, v) => V((u - 0.5f) * 0.5f * (0.3f + v), v * 1.7f, 0.1f - (u - 0.5f) * (u - 0.5f) * 0.5f), null, false, false, 1).Surface(4, 5, (u, v) => V((u - 0.5f) * 0.5f * (0.3f + v), v * 1.7f, -0.1f + (u - 0.5f) * (u - 0.5f) * 0.5f), null, false, false, -1)); }
                kit.Use("glow#FFF1F4").Ball(V(0, 4.4f, 0), 0.44f, 14, 9);
            }, true);
            Set(gate, t, V(-37.6f, 0, 0), 1f, 90f); Set(gate, t, V(37.6f, 0, 0), 1f, 90f); Set(gate, t, V(0, 0, -37.6f), 1f, 0f);
        }
    }
}
