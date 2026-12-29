using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 땅 위 지역의 랜드마크
    static partial class BigMapBuilder
    {
        static Transform Stand(GameObject prefab, float px, float py, float yaw = 0f, float reach = 0.5f, float scale = 1f, float lift = 0f, string name = null)
        {
            var p = P(px, py);
            var t = Set(prefab, places, V(p.x, WorldLayout.Lowest(p, reach) + lift, p.y), scale, yaw);
            if (name != null) t.name = name;
            return t;
        }

        static void Lands()
        {
            Dew(); Race(); Windmill(); Glider(); VioletCape();
            SwampPlaces(); ForestPlaces(); DesertPlaces(); CoralPlaces(); FirePlaces(); PeninsulaPlaces(); MountPlaces();

            // 갈림길 이정표
            var sign = SignPost(); var snowy = SignPost("B9A58F", "6D5646", true);
            foreach (var (x, y, yaw) in new[] { (730f, 664f, 200f), (496f, 790f, 100f), (870f, 866f, 250f), (664f, 1000f, 20f), (530f, 668f, 150f), (470f, 772f, 120f), (914f, 846f, 260f), (806f, 164f, 230f), (1134f, 250f, 200f), (756f, 650f, 190f) }) Stand(sign, x, y, yaw);
            Stand(snowy, 402, 830, 160f); Stand(snowy, 398, 1010, 250f);
        }

        // ---------- 이슬 초원 ----------

        static GameObject DewDrop(string name, float r, int leaves) => Kit.Model(name, kit =>
        {
            kit.Use("drop").Lathe(V(0, 0.12f, 0), 40, Enumerable.Range(0, 23).Select(i => { float b = i * Mathf.PI / 22f, tip = Mathf.Exp(-Mathf.Pow((Mathf.PI - b) / 0.34f, 2f)); return Kit.P(Mathf.Sin(b) * r * (1f - 0.1f * tip), (1f - Mathf.Cos(b)) * r * 0.93f + tip * r * 0.24f); }).ToArray());
            for (int i = 0; i < leaves; i++)
            {
                float yaw = i * 360f / leaves + 14f * (i % 2);
                kit.Within(Vector3.zero, yaw, () => kit.Use("paint").Surface(8, 12, (u, v) =>
                {
                    float x = (u - 0.5f) * 2f, w = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 1f, v)) * r * 0.62f;
                    return V(x * w, 0.06f + r * 0.5f * Mathf.Sin(v * 2.1f) * (0.3f + 0.2f * (i % 3)) + x * x * r * 0.09f, r * 0.28f + v * r * 1.55f);
                }, (u, v) => Color.Lerp(Kit.Hex("3F8F3F"), Kit.Hex("9BD45A"), v * 0.8f + (i % 2) * 0.16f) * (Mathf.Abs(u - 0.5f) < 0.07f ? 1.16f : 1f), false, false, 1));
            }
        }, false, t => { var c = t.gameObject.AddComponent<SphereCollider>(); c.center = V(0, r * 0.95f, 0); c.radius = r * 0.94f; Sparks(t, V(0, r * 1.2f, 0), V(r * 2.4f, r * 1.6f, r * 2.4f), Kit.Hex("DDFBFF"), 4f, 0.2f, 0.2f, 5f); Poppable(t, name, r, c); });

        // 닿으면 터지는 물은 잎과 따로 둔다
        static void Poppable(Transform t, string name, float r, SphereCollider body)
        {
            var water = Group("Water", t, V(0, 0.12f, 0));
            t.Find("Clear").SetParent(water, true);
            var shine = Group("Shine", water, V(0, -0.12f, 0));
            var kit = new Kit();
            kit.Use("glow#F2FFFF").Ball(V(-r * 0.42f, r * 1.42f, r * 0.62f), V(r * 0.17f, r * 0.11f, r * 0.03f), V(-24, -34, 24), 12, 7).Ball(V(-r * 0.6f, r * 1.12f, r * 0.56f), r * 0.045f, 9, 6);
            kit.Put(name + " Shine", shine, false, false);
            var bead = Group("Bead", t);
            Kit small = new Kit();
            small.Use("drop").Ball(Vector3.zero, 1f, 14, 9);
            small.Put("Dew Bead", bead);
            var one = bead.Find("Bead") ?? bead.GetChild(0);
            one.name = "Bead";
            one.gameObject.SetActive(false);
            var drop = t.gameObject.AddComponent<DewDrop>();
            drop.water = water; drop.body = body; drop.bead = one.GetComponent<MeshRenderer>();
        }

        static (GameObject big, GameObject middle, GameObject small) DewDrops() => (DewDrop("Dew Drop Big", 4.3f, 7), DewDrop("Dew Drop", 2.9f, 6), DewDrop("Dew Drop Small", 1.5f, 5));

        static void Dew()
        {
            var (big, middle, small) = DewDrops();
            Stand(big, 806, 710, 150f, 2f);
            Stand(middle, 790, 706, 40f, 1.5f); Stand(middle, 822, 716, 210f, 1.5f); Stand(middle, 796, 733, 300f, 1.5f); Stand(middle, 812, 692, 90f, 1.5f, 0.9f);
            Stand(small, 773, 718, 0f, 1f); Stand(small, 796, 720, 120f, 1f); Stand(small, 814, 702, 200f, 1f); Stand(small, 830, 704, 80f, 1f, 1.2f); Stand(small, 786, 693, 80f, 1f, 1.2f);
        }

        static void Race()
        {
            var c = P(598, 908);
            var t = Group("달팽이 경주장", places, WorldLayout.OnGround(c));
            float Rx = 29f * U, Ry = 18f * U;
            Vector3 At(float k, float degrees) { float a = degrees * Mathf.Deg2Rad; var p = V(Mathf.Cos(a) * Rx * k, 0, Mathf.Sin(a) * Ry * k); p.y = WorldLayout.Height(c.x + p.x, c.y + p.z) - t.position.y; return p; }
            var kit = new Kit();
            // 안팎 울타리: 줄무늬 통
            foreach (var (k, n) in new[] { (1.27f, 78), (0.735f, 46) })
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    if (k > 1f && Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 5.5f) continue;
                    Vector3 p = At(k, a), q = At(k, a + 360f / n);
                    if (p.y < -1.4f || q.y < -1.4f) continue;
                    kit.Use("wood").Tint("8D6244").Rod(p + V(0, -0.4f, 0), p + V(0, 0.95f, 0), 0.09f, 0.08f, 7);
                    kit.Use("paint").Tint(i % 2 == 0 ? "E8603C" : "FFF6E6").Beam(p + V(0, 0.72f, 0), q + V(0, 0.72f, 0), 0.1f, 0.26f, 0.03f);
                }
            // 출발선 문
            Vector3 left = At(0.72f, -90f), right = At(1.3f, -90f), middle = (left + right) / 2f;
            foreach (var p in new[] { left, right })
            {
                kit.Use("stone").Tint("B4A79B").Drum(p + V(0, -0.5f, 0), 0.75f, 0.9f, 16, 0.08f);
                kit.Use("paint").Tube(new[] { p + V(0, 0.3f, 0), p + V(0, 5.6f, 0) }, q => 0.32f, 14, (u, v) => Kit.Hex(Mathf.FloorToInt((v * 5f + u) * 2f) % 2 == 0 ? "E8483C" : "FFF6E6"));
                kit.Tint("F2C14E").Ball(p + V(0, 5.95f, 0), 0.45f, 14, 9);
            }
            float wide = (left - right).magnitude;
            for (int x = 0; x < 16; x++) for (int y = 0; y < 4; y++) kit.Use("paint").Tint((x + y) % 2 == 0 ? "2E2A38" : "FFFDF4").Box(middle + V(0, 4.55f + y * 0.36f, -wide / 2f + 0.5f + (x + 0.5f) * (wide - 1f) / 16f), V(0.16f, 0.362f, (wide - 1f) / 16f * 1.01f), default, 0f);
            kit.Within(middle + V(0, 6.5f, 0), 90f, () => { SpiralIcon(kit, "E8603C", 0.95f, 2.6f); kit.Use("paint").Tint("FFF1D0").Extrude(V(0, 0, -0.16f), Kit.Disc(1.2f, 28), 0.12f, default, 0.04f, true).Tint("F2C14E").Ring(V(0, 0, -0.1f), 1.22f, 0.13f, V(90, 0, 0), 30, 8); });
            // 관중석
            for (int row = 0; row < 4; row++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = -62f + i * 10.5f; Vector3 p = At(1.5f + row * 0.085f, a), q = At(1.5f + row * 0.085f, a + 10.2f);
                    float y = At(1.5f, a + 5f).y;
                    p.y = q.y = y;
                    kit.Use("wood").Tint((row + i) % 2 == 0 ? "C79A68" : "B58656").Beam(p + V(0, 0.55f + row * 0.55f, 0), q + V(0, 0.55f + row * 0.55f, 0), 1.25f, 0.16f);
                    kit.Tint("8D6244"); foreach (var e in new[] { p, q }) kit.Rod(e + V(0, -0.8f, 0), e + V(0, 0.5f + row * 0.55f, 0), 0.1f, 0.09f, 7);
                }
            }
            // 만국기
            string[] flags = { "E8483C", "F6C445", "4FA35A", "3F7FCB", "D9709C" };
            for (int i = 0; i < 9; i++)
            {
                float a = 20f + i * 40f; if (Mathf.Abs(Mathf.DeltaAngle(a, -90f)) < 12f) continue;
                Vector3 p = At(1.36f, a), q = At(1.36f, a + 40f);
                if (p.y < -1f || q.y < -1f) continue;
                p.y = Mathf.Max(p.y, 0f); q.y = Mathf.Max(q.y, 0f);
                kit.Use("wood").Tint("8D6244").Rod(p + V(0, -0.6f, 0), p + V(0, 4.4f, 0), 0.1f, 0.075f, 8).Rod(q + V(0, -0.6f, 0), q + V(0, 4.4f, 0), 0.1f, 0.075f, 8);
                kit.Use("paint").Tint("F4E7CC").Rope(p + V(0, 4.3f, 0), q + V(0, 4.3f, 0), 0.75f, 0.03f, 12);
                for (int k = 1; k < 13; k++)
                {
                    float s = k / 13f; var at = Vector3.Lerp(p, q, s) + V(0, 4.3f - 3f * s * (1f - s), 0);
                    kit.Within(at, Toward(p, q) + 90f, () => kit.Tint(flags[(k + i) % 5]).Extrude(V(0, -0.02f, -0.015f), new[] { new Vector2(-0.3f, 0), new Vector2(0.3f, 0), new Vector2(0, -0.62f) }, 0.03f, default, 0.005f, true));
                }
            }
            kit.Put("Race Track", t, true);
            Set(M.AppleSnail(), t, At(0.88f, -84f), 1.4f, 90f); Set(M.Friend("Ground"), t, At(1.0f, -83f), 1.4f, 90f); Set(M.Friend("Slug"), t, At(1.12f, -84f), 1.4f, 90f);
        }

        // ---------- 바람개비 언덕 ----------

        // 접은 종이 바람개비 날개
        static void Pinwheel(Kit kit, float r, int blades, string[] tones)
        {
            for (int i = 0; i < blades; i++)
            {
                string tone = tones[i % tones.Length];
                kit.Within(Vector3.zero, V(0, 0, i * 360f / blades), Vector3.one, () =>
                {
                    float w = Mathf.Tan(Mathf.PI / blades) * 1.18f;
                    Vector3 Blade(float u, float v) { float x = v * r * (0.55f + 0.45f * (1f - u)) * (1f - 0.12f * u), y = u * v * r * w * 1.25f; return V(x * 0.98f, y, Mathf.Sin(u * 2.4f) * r * 0.16f * v); }
                    foreach (int face in new[] { 1, -1 })
                        kit.Use("paint").Surface(9, 9, (u, v) => Blade(u, v) + V(0, 0, 0.03f * face), (u, v) => (u > 0.72f ? Color.Lerp(Kit.Hex(tone), Color.white, 0.42f) : Kit.Hex(tone)) * (v < 0.1f ? 0.9f : 1f), false, false, face);
                });
            }
            kit.Tint("FFF6E6").Ball(V(0, 0, r * 0.05f), V(r * 0.1f, r * 0.1f, r * 0.12f), default, 18, 10).Tint("F2C14E").Ball(V(0, 0, r * 0.16f), r * 0.045f, 12, 8);
        }

        static void Windmill()
        {
            string[] tones = { "4F97DC", "F6C338", "E8603C", "63B65A", "F09CB8", "4FBFC4", "F28C3A", "8A6FD0" };
            var body = Kit.Model("Windmill Tower", kit =>
            {
                kit.Use("stone").Tint("B9AFA8").Drum(V(0, -2f, 0), 6.2f, 2.6f, 32, 0.16f).Tint("A79C98").Drum(V(0, 0.5f, 0), 4.9f, 0.7f, 30, 0.12f);
                kit.Use("paint").Lathe(V(0, 1f, 0), 30, new[] { Kit.P(0, 0), Kit.P(3.5f, 0), Kit.P(3.3f, 1f), Kit.P(2.5f, 8f), Kit.P(1.9f, 16f), Kit.P(1.6f, 21f), Kit.P(0, 21.2f) }, (u, v) => (v > 0.62f && v < 0.66f || v > 0.82f && v < 0.86f ? Kit.Hex("63B8B0") : Color.Lerp(Kit.Hex("D9C9A8"), Kit.Hex("FFF6E0"), v * 2.2f)) * (Mathf.RoundToInt(u * 30f) % 3 == 0 ? 0.95f : 1f));
                Door(kit, V(0, 1.1f, 3.3f), 1.7f, 2.9f);
                foreach (var (a, y) in new[] { (0f, 7.6f), (120f, 6f), (-110f, 9f), (0f, 12.6f), (170f, 12f) }) { float r = Mathf.Lerp(3.2f, 1.9f, (y - 1f) / 16f); RoundWindow(kit, Quaternion.Euler(0, a, 0) * V(0, 0, r + 0.05f) + V(0, y, 0), 0.62f, a, "7A4E30", "FFC94A", a == 0f && y < 9f, 4); }
                kit.Use("wood").Tint("E07A4A").Lathe(V(0, 22f, 0), 24, new[] { Kit.P(0, 0), Kit.P(2.5f, 0), Kit.P(2.55f, 0.16f), Kit.P(1.5f, 1.5f), Kit.P(0.14f, 3.2f), Kit.P(0, 3.3f) });
                kit.Tint("8D6244").Rod(V(0, 20f, -1.4f), V(0, 20f, 3.6f), 0.42f, 0.36f, 12);
                for (int i = 0; i < 7; i++) { var o = Quaternion.Euler(0, 180f + (i - 3) * 24f, 0) * V(0, 0, 5.4f); Crate(kit, o, 0.8f + 0.12f * (i % 3), i * 33f, i % 2 == 0 ? "C79A68" : "B58656"); if (i == 5) break; i++; }
            }, true);
            float yaw = Yaw(376, 712, 690, 812);
            var t = Stand(body, 376, 712, yaw, 4f, 1f, 0.3f, "큰 바람개비");
            var wheel = Kit.Model("Windmill Wheel", kit => Pinwheel(kit, 13.4f, 8, tones));
            var hub = Group("Wheel", t, V(0, 20f, 3.9f)); Set(wheel, hub, Vector3.zero);
            Wobble(hub, 0f, default, default, default, V(0, 0, -16f));
            // 길가의 작은 바람개비
            var stick = Kit.Model("Pinwheel Stick", kit => { kit.Use("stone").Tint("B4A79B").Drum(V(0, -0.4f, 0), 0.42f, 0.6f, 12, 0.05f); kit.Use("paint").Tint("FFF6E6").Rod(V(0, 0, 0), V(0, 3.4f, 0), 0.085f, 0.065f, 8); });
            var minis = Enumerable.Range(0, 3).Select(k => Kit.Model("Pinwheel Mini " + k, kit => Pinwheel(kit, 1.35f, 4, tones.Skip(k * 2).Take(2).ToArray()))).ToArray();
            int n = 0;
            foreach (var (x, y) in new[] { (396f, 722f), (356f, 726f), (394f, 698f), (360f, 696f), (414f, 734f), (342f, 706f), (420f, 712f), (384f, 738f) })
            {
                var pole = Stand(stick, x, y, yaw + n * 17f - 50f, 0.3f);
                var top = Group("Wheel", pole, V(0, 3.3f, 0.2f)); Set(minis[n % 3], top, Vector3.zero);
                Wobble(top, 0f, default, default, default, V(0, 0, -70f - n * 9f)); n++;
            }
        }

        static void Glider()
        {
            var deck = Kit.Model("Glider Deck", kit =>
            {
                for (int i = 0; i < 22; i++)
                {
                    float z = -5f + i * 0.5f, y = z < 0f ? 0f : 0.022f * z * z;
                    kit.Use("wood").Tint(i % 2 == 0 ? "C79A68" : "B58656").Box(V(0, 0.42f + y, z), V(5.2f - Mathf.Max(0f, z) * 0.12f, 0.16f, 0.48f), V(-Mathf.Atan(0.044f * Mathf.Max(0f, z)) * Mathf.Rad2Deg, 0, 0), 0.03f);
                }
                kit.Tint("8D6244");
                foreach (int s in new[] { -1, 1 })
                {
                    foreach (float z in new[] { -4.6f, -1.8f, 1.2f, 3.6f }) kit.Rod(V(2.4f * s, -5.5f, z * 0.86f), V(2.3f * s, 0.4f + (z > 0f ? 0.02f * z * z : 0f), z), 0.18f, 0.15f, 8);
                    kit.Beam(V(2.35f * s, -2f, -1.8f), V(2.3f * s, 0.2f, 3.4f), 0.14f, 0.18f);
                    kit.Use("paint").Tint("E8603C").Tube(new[] { V(2.55f * s, 1.35f, -4.8f), V(2.55f * s, 1.35f, 0f), V(2.3f * s, 1.75f, 4.6f) }, q => 0.08f, 7); kit.Use("wood").Tint("8D6244");
                    foreach (float z in new[] { -4.8f, -2.4f, 0f, 2.4f, 4.6f }) kit.Rod(V((z > 3f ? 2.3f : 2.55f) * s, 0.3f + (z > 0f ? 0.022f * z * z : 0f), z), V((z > 3f ? 2.3f : 2.55f) * s, (z > 3f ? 1.75f : z > 0f ? 1.5f : 1.35f), z), 0.07f, 0.06f, 7);
                }
                // 바람 자루
                kit.Use("paint").Tint("FFF6E6").Rod(V(3.7f, -1f, -4.4f), V(3.7f, 6.2f, -4.4f), 0.1f, 0.07f, 8);
                kit.Tube(new[] { V(3.8f, 6f, -4.4f), V(4.9f, 6.1f, -4.1f), V(6f, 5.8f, -3.8f), V(7f, 5.3f, -3.6f) }, q => Mathf.Lerp(0.42f, 0.2f, q), 12, (u, v) => Kit.Hex(Mathf.FloorToInt(v * 5f) % 2 == 0 ? "E8603C" : "FFF6E6"), false);
            }, true);
            var t = Stand(deck, 326, 671, 14f, 3f, 1f, 1.1f, "활공대");
            var glider = Kit.Model("Hang Glider", kit =>
            {
                foreach (int s in new[] { -1, 1 })
                    foreach (int face in new[] { 1, -1 })
                        kit.Use("paint").Surface(8, 10, (u, v) => { float x = v * 3.6f * s, back = Mathf.Lerp(2.1f, 0.5f, v); return V(x, 1.9f + 0.26f * Mathf.Sin(u * Mathf.PI) * (1f - v * 0.5f) - 0.06f * v + 0.012f * face, 1.3f - v * 1.2f - u * back); }, (u, v) => Kit.Hex(Mathf.FloorToInt(v * 5f) % 2 == 0 ? "4FBFC4" : v < 0.2f ? "F6C338" : "FFF6E6"), false, false, face);
                kit.Use("wood").Tint("7A5238").Rod(V(0, 1.92f, 1.4f), V(0, 1.86f, -1f), 0.055f, 0.045f, 6);
                foreach (int s in new[] { -1, 1 }) kit.Rod(V(0, 1.92f, 1.34f), V(3.6f * s, 1.86f, 0.1f), 0.05f, 0.04f, 6).Rod(V(0, 1.9f, 0.3f), V(0.62f * s, 0.3f, 0.4f), 0.04f, 0.04f, 6);
                kit.Rod(V(-0.64f, 0.3f, 0.4f), V(0.64f, 0.3f, 0.4f), 0.045f, 0.045f, 6);
            });
            Set(glider, t, V(0, 0.5f, -2.6f), 1f, 0f);
            Stand(glider, 336, 680, 60f, 1f);
        }

        static void VioletCape()
        {
            var shell = Kit.Model("Violet Shell", kit =>
            {
                kit.Use("shell").Conch(V(0, 4.6f, -5.5f), 7.6f, 17.5f, 4.2f, "8A63D8", "E8D6FF", V(78f, 0, 0), 0.34f, 0.95f, 52, 84);
                // 넓게 벌어진 입구
                kit.Surface(40, 10, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(5.4f, 7.7f, Mathf.Pow(v, 2f)); return V(Mathf.Cos(a) * r * 1.02f, 4.9f + Mathf.Sin(a) * r * 0.98f, -4.6f - v * 3.4f); }, (u, v) => Color.Lerp(Kit.Hex("9C78E2"), Kit.Hex("F3E6FF"), v), true, false, 0);
                kit.Surface(40, 8, (u, v) => { float a = u * Mathf.PI * 2f, r = Mathf.Lerp(7.7f, 3.4f, Mathf.Pow(v, 0.7f)); return V(Mathf.Cos(a) * r, 4.9f + Mathf.Sin(a) * r * 0.96f, -8f + v * 5f); }, (u, v) => Color.Lerp(Kit.Hex("F7DDF2"), Kit.Hex("2E1C4A"), Mathf.Clamp01(v * 1.5f)), true, false, -1);
                kit.Use("paint").Tint("2A1840").Extrude(V(0, 4.9f, -3.1f), Kit.Disc(3.5f, 24), 0.05f, V(0, 180, 0), 0.01f);
                // 보라 거품
                for (int i = 0; i < 16; i++) { float a = i * 41f; kit.Use("bubble").Ball(Quaternion.Euler(0, a, 0) * V(0, 0.4f + (i % 3) * 0.3f, 6.6f + (i % 4) * 0.9f) + V(0, 0, -2f), 0.55f + (i % 4) * 0.22f, 14, 9); }
            }, true, p => { Lamp(p, V(0, 5f, -9f), Big.Hex("C79BFF"), 18f, 7f); Sparks(p, V(0, 5f, 0), V(18, 10, 22), Kit.Hex("DCC4FF"), 8f, 0.26f, 0.35f, 6f); });
            Stand(shell, 229, 725, Yaw(229, 725, 252, 748) + 180f, 3f, 1.15f, -0.5f, "보라고둥 곶");
        }

        // ---------- 안개 늪 ----------

        static void SwampPlaces()
        {
            BossRing("늪 우두머리 둔덕", 474, 908, 13f, Yaw(474, 908, 500, 940), "3E3350", "8E78B8", "B06CFF", "wood", 9, 1f);
            var lamp = LampMushroom("Lamp Mushroom", 3.6f, 5.2f, 2.7f, 8);
            foreach (var place in WorldLayout.Places.Where(q => q.kind == "glow")) { var t = Set(lamp, places, V(place.position.x, WorldLayout.Lowest(place.position, 0.8f) - 0.05f, place.position.y), 1f, place.position.x * 3f); t.name = place.name; }

            var shrine = Kit.Model("Swamp Shrine", kit =>
            {
                kit.Use("stone").Tint("7E8F84").Box(V(0, -0.5f, 0), V(17f, 2.2f, 13f), default, 0.16f).Tint("8FA096").Box(V(0, 0.75f, -0.4f), V(14.6f, 0.5f, 10.6f), default, 0.12f);
                for (int i = 0; i < 4; i++) kit.Tint(i % 2 == 0 ? "8FA096" : "77887E").Box(V(0, 0.75f, 5.4f + i * 1.08f), V(6.4f - i * 0.3f, 0.5f - i * 0.02f, 1.06f), default, 0.06f);
                float[] tall = { 5.4f, 5.4f, 2.2f, 5.4f, 3.4f, 5.4f };
                for (int i = 0; i < 6; i++)
                {
                    float x = (i % 2 == 0 ? -1 : 1) * 5.6f, z = -4.2f + (i / 2) * 3.8f;
                    kit.Tint("9AAAA0").Box(V(x, 1.15f, z), V(1.7f, 0.5f, 1.7f), default, 0.06f);
                    for (int k = 0; k * 0.95f < tall[i]; k++) kit.Tint(k % 2 == 0 ? "A5B4A9" : "8C9C91").Drum(V(x + 0.05f * (k % 3 - 1), 1.38f + k * 0.95f, z), 0.66f, 0.93f, 14, 0.07f);
                    if (tall[i] > 5f) kit.Tint("9AAAA0").Box(V(x, 1.5f + 5.85f, z), V(1.8f, 0.5f, 1.8f), default, 0.06f);
                }
                kit.Tint("8FA096").Box(V(0, 7.95f, -4.2f), V(13.6f, 0.75f, 1.7f), default, 0.1f).Box(V(5.6f, 7.95f, -0.5f), V(1.7f, 0.75f, 7f), V(0, 0, 0), 0.1f);
                kit.Tint("7E8F84").Box(V(-3.4f, 1.3f, 1.6f), V(1.5f, 1.3f, 5.6f), V(8, 38, 6), 0.1f);
                // 달팽이 제단
                kit.Tint("77887E").Drum(V(0, 0.9f, -2.6f), 1.9f, 1f, 22, 0.1f, 1.6f);
                kit.Use("glow#7CF0B0").Conch(V(0, 1.85f, -2.6f), 1.05f, 1.9f, 2.8f, "FFFFFF", "FFFFFF", V(0, 0, 0), 0.3f, 0.85f, 20, 24);
                // 이끼와 덩굴
                for (int i = 0; i < 18; i++) kit.Use("paint").Tint(i % 3 == 0 ? "5E8A44" : "4C7440").Ball(V(-6.8f + (i * 2.31f) % 13.6f, 1.02f, -5f + (i * 3.17f) % 9.6f), V(0.7f, 0.1f, 0.5f) * (0.8f + 0.12f * (i % 4)), V(0, i * 50f, 0), 10, 5);
                foreach (var (x, z, d) in new[] { (-5.6f, -3.5f, 4.6f), (5.2f, -3.5f, 3.4f), (2f, -3.4f, 2.4f), (-2f, -3.4f, 3.1f), (6.3f, 0.6f, 3.8f) }) { kit.Tint("56803F").Tube(new[] { V(x, 8f, z), V(x + 0.15f, 8f - d * 0.5f, z + 0.12f), V(x - 0.05f, 8f - d, z) }, q => 0.07f, 5); for (int k = 1; k < 6; k++) kit.Ball(V(x + 0.1f, 8f - d * k / 5.5f, z + 0.08f), V(0.24f, 0.07f, 0.2f), V(20, k * 80f, 20), 7, 4); }
            }, true, p => { Lamp(p, V(0, 3.6f, -1.6f), Big.Hex("7CF0B0"), 16f, 9f); Sparks(p, V(0, 3f, 0), V(14, 5, 12), Kit.Hex("A8FFCF"), 9f, 0.22f, 0.4f, 6f); });
            var at = P(524, 1119);
            Set(shrine, places, V(at.x, WorldLayout.WaterLevel - 0.72f, at.y)).name = "물에 잠긴 사당";
            var steps = new Kit();
            foreach (var (x, z, r) in new[] { (0.6f, 10.6f, 1.3f), (-0.7f, 13.1f, 1.15f), (0.4f, 15.5f, 1.35f) }) steps.Use("stone").Tint("8FA096").Drum(V(at.x + x, WorldLayout.WaterLevel - 1.6f, at.y + z), r, 1.85f, 16, 0.1f, r * 0.9f);
            steps.Put("Shrine Steps", places, true);
        }

        // ---------- 거목 숲 ----------

        static void ForestPlaces()
        {
            HollowStump();
            var tones = new[] { ("Giant Mushroom Red", "CF3E32", 8.4f, 12.5f, 6.4f), ("Giant Mushroom Orange", "E07F2E", 6.6f, 9f, 5f), ("Giant Mushroom Gold", "D9A433", 5f, 6.4f, 3.8f) };
            var kinds = tones.Select(q => LampMushroom(q.Item1, q.Item3, q.Item4, q.Item5, 13, q.Item2, "FFF4DC", false)).ToArray();
            foreach (var (x, y, k, s) in new[] { (1074f, 648f, 0, 1.1f), (1049f, 644f, 1, 1f), (1094f, 656f, 1, 1.12f), (1060f, 670f, 2, 1.1f), (1079f, 679f, 0, 0.74f), (1068f, 632f, 2, 1.25f), (1088f, 636f, 2, 0.9f), (1046f, 664f, 2, 0.8f) }) Stand(kinds[k], x, y, x * 7f, 2f, s, -0.2f);
            Sparks(places, G(1074, 652, 7f), V(56, 12, 44), Kit.Hex("FFD98A"), 16f, 0.28f, 0.2f, 8f);
            BossRing("숲 수호자 빈터", 1108, 1022, 15f, Yaw(1108, 1022, 1060, 1010), "5E3D26", "C98A3E", "FFB43A", "wood", 10, 1.1f);

            var roots = Kit.Model("Root Cave", kit =>
            {
                var random = new System.Random(6);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                Color dark = Kit.Hex("6B452C"), light = Kit.Hex("B07E50");
                var skin = kit.Use("rock").Cave(4.6f, 4.3f, 2.3f, 9.5f, 6, "7A6858", "B09E86", "8A8A4E", 0.22f, 17);
                var tree = skin(0.5f, 0.34f);
                // 나무 밑동에서 바위를 움켜쥐고 땅까지 흘러내리는 뿌리
                foreach (var (turn, k, fat) in new[] { (0.03f, 0.02f, 0.62f), (0.96f, 0.03f, 0.6f), (0.17f, -0.06f, 0.34f), (0.85f, -0.05f, 0.36f), (0f, 0.3f, 0.52f), (1f, 0.34f, 0.55f), (0.04f, 0.62f, 0.46f), (0.95f, 0.66f, 0.44f), (0.34f, 0.9f, 0.42f), (0.64f, 0.92f, 0.4f) })
                {
                    float phase = turn * 9f + k * 5f, wave = R(-0.03f, 0.03f);
                    var path = Enumerable.Range(0, 19).Select(i =>
                    {
                        float t = i / 18f, bend = Mathf.Sin(t * Mathf.PI * 2f + phase) * 0.018f + Mathf.Sin(t * Mathf.PI) * wave;
                        var p = skin(Mathf.Lerp(0.5f, turn, Mathf.Pow(t, 0.9f)) + bend, Mathf.Lerp(0.34f, k, Mathf.SmoothStep(0f, 1f, t)));
                        var away = V(p.x * 0.8f, p.y * 0.5f + 0.4f, k < 0.2f ? 1.2f : 0.2f).normalized;
                        return p + away * (0.22f + fat * 0.42f) + V(0, (1f - t) * 0.25f - Mathf.Max(0f, t - 0.94f) * 14f, 0);
                    }).ToArray();
                    kit.Use("paint").Tube(path, q => Mathf.Lerp(fat * 1.15f, fat * 0.5f, q) * (1f + 0.09f * Mathf.Sin(q * 21f + phase)), 12, (u, v) => Color.Lerp(dark, light, 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 8f + phase * 1.7f + v * 3f)));
                }
                kit.Use("paint").Lathe(tree + V(0, -0.5f, 0), 18, new[] { Kit.P(2.1f, 0f), Kit.P(1.5f, 0.75f), Kit.P(1.02f, 1.6f), Kit.P(0.72f, 2.9f), Kit.P(0.3f, 3.1f) }, (u, v) => Color.Lerp(dark, light, 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 18f)));
                for (int i = 0; i < 9; i++) { float x = -1.7f + i * 0.43f; kit.Use("paint").Tint(i % 2 == 0 ? "8A5F3D" : "6B4830").Tube(new[] { V(x, 4.5f, 1.5f), V(x + R(-0.12f, 0.12f), 3.7f, 1.7f), V(x + R(-0.2f, 0.2f), 3.3f - R(0f, 0.8f), 1.65f) }, q => Mathf.Lerp(0.1f, 0.03f, q), 6); }
                foreach (var (x, y, z, r) in new[] { (-4.6f, 0f, 4.2f, 0.7f), (-3.9f, 0f, 5.2f, 0.46f), (4.9f, 0f, 4.4f, 0.6f) }) { kit.Use("paint").Tint("EBDCB0").Rod(V(x, -0.6f, z), V(x, 0.8f, z), 0.14f, 0.11f, 8); kit.Use("lit#FFC33E").Cap(V(x, 0.72f, z), r, 0.46f, "FFC33E", "FFE9A8", "FF8A36", 4, 0.16f, 3, 0.1f); }
            }, true, p => { Lamp(p, V(-3.4f, 1.7f, 4.6f), Big.Hex("FFC33E"), 9f, 4f); Lamp(p, V(0, 1.8f, 0.6f), Big.Hex("FF9A3C"), 8f, 3f); });
            foreach (var place in WorldLayout.Places.Where(q => q.kind == "root" && !q.name.StartsWith("바닷가")))
            {
                var t = Group(place.name, places, V(place.position.x, WorldLayout.Lowest(place.position, 1.5f), place.position.y), V(0, place.name.StartsWith("남쪽") ? Yaw(938, 1024, 949, 1011) : Downhill(place.position), 0));
                Set(roots, t, Vector3.zero);
                FloraBuilder.Plant("Oak_3/Orange", Group("Tree", t, V(0f, 6.9f, -1.8f), V(0, place.position.x, 0)), 1.6f);
            }
            // 바닷가 굴: 절벽 밑의 큰 바위 입구
            var sea = Group("바닷가 굴", places, V(P(1115.4f, 713).x, -0.6f, P(1115.4f, 713).y), V(0, 90, 0));
            Set(Kit.Model("Sea Cave", kit =>
            {
                kit.Use("rock").Cave(8.4f, 7.4f, 3.4f, 13.5f, 14, "5F6660", "B3AB92", "7C9456", 0.24f, 19, 6f);
                foreach (var (x, y, z, r) in new[] { (-7.4f, 0f, 5.2f, 2.3f), (7.8f, -0.6f, 4.4f, 2.6f), (-10f, -1f, 1f, 2.8f), (10.4f, -0.8f, 0f, 3f), (-5.6f, -0.8f, 7.6f, 1.3f) }) kit.Spire(V(x, y - 2.4f, z), r, r * 1.5f + 1.6f, 8, (int)(x * 7f + 90f), "56605A", "A9AC90", 0.2f, V(0, x * 20f, 0), new[] { 1f, 1.05f, 0.86f, 0.5f, 0f });
            }, true), sea, Vector3.zero);
            Lamp(sea, V(0, 1.6f, 2.6f), Big.Hex("4FC8C0"), 9f, 2.2f);
        }

        static void HollowStump()
        {
            var stump = Kit.Model("Hollow Stump", kit =>
            {
                const float R = 13.5f, inner = 9.6f, H = 13.5f, half = 13f;
                var doors = new[] { 29f, 116f, 152.4f, 313f, 355f }; // 길이 들어오는 방향(북쪽이 0)
                bool AtDoor(float d, float room) => doors.Any(q => Mathf.Abs(Mathf.DeltaAngle(d, q)) < half + room);
                Color dark = Kit.Hex("5A3A26"), light = Kit.Hex("A87A4E"), moss = Kit.Hex("8C9A48"), cut = Kit.Hex("E6BC86"), inside = Kit.Hex("8F623E");
                float Ridge(float a, float y) => 1f + 0.045f * Mathf.Sin(a * 17f + Mathf.Sin(y * 0.6f) * 0.7f) + 0.012f * Mathf.Sin(a * 41f + y * 0.5f) + 0.22f * Mathf.Exp(-y / 1.7f) + 0.05f * Mathf.Sin(a * 5f + 1f);
                float Top(float a) => H + 1.1f * Mathf.Sin(a * 3f + 0.6f) + 0.7f * Mathf.Sin(a * 7f) + 0.35f * Mathf.Sin(a * 19f);
                Vector3 At(float degrees, float y, float r) { float a = degrees * Mathf.Deg2Rad; return V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }
                Color Bark(float a, float y, float v)
                {
                    float groove = 0.5f + 0.5f * Mathf.Sin(a * 17f + Mathf.Sin(y * 0.6f) * 0.7f), fine = 0.5f + 0.5f * Mathf.Sin(a * 71f + Mathf.Sin(y * 0.9f + a * 5f) * 1.3f);
                    var c = Color.Lerp(dark, light, Mathf.Clamp01(groove * 0.72f + fine * 0.3f));
                    float grown = Mathf.Clamp01((Mathf.PerlinNoise(a * 2.6f + 7f, y * 0.16f + 3f) - 0.56f) * 7f) * Mathf.Clamp01(1.25f - y / H) + Mathf.Clamp01(1f - y / 1.7f) * 0.55f;
                    return Color.Lerp(c, moss * (0.86f + 0.22f * fine), Mathf.Clamp01(grown) * 0.85f);
                }
                void Wall(float from, float to, float low, int around)
                {
                    float centre = (from + to) / 2f;
                    float Low(float d) => low <= 0f ? -1.6f : low + (Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((d - centre) / half, 2f)))) * 2.3f;
                    kit.Use("paint").Surface(around, 30, (u, v) => { float d = Mathf.Lerp(from, to, u), a = d * Mathf.Deg2Rad, y = Mathf.Lerp(Low(d), Top(a), v); return At(d, y, R * Ridge(a, Mathf.Max(y, 0f)) * Mathf.Lerp(1f, 0.93f, Mathf.Clamp01(y / Top(a)))); }, (u, v) => { float d = Mathf.Lerp(from, to, u), a = d * Mathf.Deg2Rad; return Bark(a, Mathf.Lerp(Low(d), Top(a), v), v); }, false, false, 1);
                    kit.Surface(around, 12, (u, v) => { float d = Mathf.Lerp(from, to, u), a = d * Mathf.Deg2Rad; return At(d, Mathf.Lerp(Low(d), Top(a) - 0.3f, v), inner * (1f + 0.02f * Mathf.Sin(a * 23f))); }, (u, v) => inside * (0.75f + 0.35f * Mathf.PerlinNoise(u * around * 0.4f, v * 5f)), false, false, -1);
                    // 자른 면: 나이테
                    kit.Surface(around, 7, (u, v) => { float d = Mathf.Lerp(from, to, u), a = d * Mathf.Deg2Rad; return At(d, Top(a) - 0.3f * (1f - v) + 0.25f * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(inner * (1f + 0.02f * Mathf.Sin(a * 23f)), R * Ridge(a, H) * 0.93f, v)); }, (u, v) => cut * (Mathf.FloorToInt(v * 7f) % 2 == 0 ? 1f : 0.84f), false, false, -1);
                    if (low > 0f) kit.Surface(around, 3, (u, v) => { float d = Mathf.Lerp(from, to, u), a = d * Mathf.Deg2Rad, y = Low(d); return At(d, y, Mathf.Lerp(inner, R * Ridge(a, y), v)); }, (u, v) => inside * 0.7f, false, false, 1);
                }
                for (int n = 0; n < doors.Length; n++)
                {
                    float door = doors[n], next = n + 1 < doors.Length ? doors[n + 1] : doors[0] + 360f, wide = next - door - half * 2f;
                    Wall(door - half, door + half, 4.4f, 20); Wall(door + half, next - half, 0f, Mathf.Max(8, Mathf.RoundToInt(wide * 0.72f)));
                    foreach (int s in new[] { -1, 1 })
                    {
                        kit.Use("paint").Surface(4, 8, (u, v) => { float d = door + half * s, a = d * Mathf.Deg2Rad, y = Mathf.Lerp(-1.6f, 4.5f, v); return At(d, y, Mathf.Lerp(inner, R * Ridge(a, Mathf.Max(0f, y)), u)); }, (u, v) => inside * 0.8f, false, false, s);
                        kit.Use("wood").Tint("6E472D").Tube(new[] { At(door + half * 1.04f * s, -1f, R * 1.15f), At(door + half * 1.04f * s, 2.4f, R * 1.09f), At(door + half * 0.96f * s, 4.8f, R * 1.055f), At(door + half * 0.5f * s, 6.6f, R * 1.05f), At(door, 7.1f, R * 1.05f) }, q => Mathf.Lerp(0.62f, 0.38f, q), 10);
                    }
                }
                // 땅으로 뻗은 뿌리
                for (int i = 0; i < 11; i++)
                {
                    float d = 14f + i * 32.7f, far = 6f + (i * 37 % 5) * 1.3f;
                    if (AtDoor(d, 6f) || AtDoor(d + 7f, 5f)) continue;
                    kit.Use("paint").Tube(Smooth(new[] { At(d, 3.4f, R * 0.98f), At(d + 3f, 1.3f, R * 1.16f), At(d + 7f, 0.35f, R * 1.16f + far * 0.5f), At(d + (i % 2 == 0 ? 15f : 2f), -0.9f, R * 1.16f + far) }, 0.8f), q => Mathf.Lerp(1.5f, 0.3f, Mathf.Pow(q, 0.75f)), 14, (u, v) => Color.Lerp(Color.Lerp(dark, light, 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 10f + v * 2f)), moss, Mathf.Clamp01(Mathf.Sin(u * Mathf.PI * 2f + 1f) * 0.7f - 0.35f + 0.3f * Mathf.Sin(v * 9f + i))));
                }
                // 옆에 돋은 선반 버섯과 불빛 창
                for (int i = 0; i < 14; i++) { float d = 40f + i * 21.7f, y = 2.2f + (i * 53 % 70) * 0.1f, a = d * Mathf.Deg2Rad; if (y < 8.4f && AtDoor(d, 5f)) continue; kit.Use("paint").Cap(At(d, y, R * Ridge(a, y) * 0.965f), 1f + 0.34f * (i % 3), 0.6f, i % 3 == 0 ? "E8803C" : i % 3 == 1 ? "D9543A" : "F2B24A", "F3E3C2", "FFF0D0", 4, 0.16f, i, 0.1f); }
                foreach (var (d, y) in new[] { (66f, 7.6f), (-22f, 9.4f), (134f, 9.2f), (-100f, 7.4f), (196f, 8.2f), (-140f, 8.6f) }) RoundWindow(kit, At(d, y, R * Ridge(d * Mathf.Deg2Rad, y) * 0.965f + 0.12f), 0.85f, d, "6E472D", "FFC94A");
                // 안쪽 마루와 버섯 등
                kit.Use("wood").Tint("B98A5E").Drum(V(0, -0.5f, 0), inner + 0.3f, 0.62f, 40, 0.05f);
                for (int i = 1; i < 6; i++) kit.Tint(i % 2 == 0 ? "A5764B" : "8D6244").Ring(V(0, 0.12f, 0), i * 1.7f, 0.07f, default, 44, 5, 0.5f);
                foreach (var (d, r, z) in new[] { (134f, 8.2f, 1.1f), (186f, 7.6f, 1.5f), (-120f, 7.8f, 1.35f), (-160f, 8.2f, 0.9f), (72f, 8.2f, 1f), (-85f, 8.3f, 1f) }) { var at = At(d, 0f, r); kit.Use("paint").Tint("F3E6C2").Rod(at, at + V(0, 1.7f * z, 0), 0.26f * z, 0.18f * z, 10); kit.Use("lit#FFC33E").Cap(at + V(0, 1.6f * z, 0), 1.15f * z, 0.85f * z, "FFC33E", "FFE9A8", "FF8A36", 6, 0.16f, 4, 0.1f); }
            }, true, p => { Lamp(p, V(0, 5f, 0), Big.Hex("FFC860"), 26f, 14f); Sparks(p, V(0, 6f, 0), V(15, 10, 15), Kit.Hex("FFE08A"), 18f, 0.24f, 0.35f, 7f); Sparks(p, V(0, 15f, 0), V(20, 5, 20), Kit.Hex("FFE08A"), 12f, 0.3f, 0.5f, 7f); });
            Stand(stump, 972, 900, 0f, 6f, 1f, 0f, "속 빈 그루터기");
        }

        // ---------- 껍데기 사막 ----------

        static void DesertPlaces()
        {
            var shell = Kit.Model("Giant Shell Dungeon", kit =>
            {
                const float R0 = 24f, grow = 2.06f, fat = 0.4f, sink = 4.4f, lip = 21f, turns = 3.5f, split = 0.13f;
                float C = R0 * (1f + fat) - sink;
                Color cream = Kit.Hex("FBEBD0"), tan = Kit.Hex("E3B188"), stripe = Kit.Hex("A9553F"), deep = Kit.Hex("5C3040");
                // v: 0은 입구 끝, split까지 곧은 굴, 그 뒤로 감겨 올라간다
                (Vector3 at, Vector3 out_, float r, float wide) Line(float v)
                {
                    if (v < split) { float t = (split - v) / split; return (V(0, C - R0, t * lip), Vector3.down, R0 * fat * (1f + 0.1f * t + 0.24f * t * t * t), 1.06f); }
                    float a = (v - split) / (1f - split) * turns * Mathf.PI * 2f, far = R0 * Mathf.Pow(grow, -a / (Mathf.PI * 2f));
                    var o = V(0, -Mathf.Cos(a), -Mathf.Sin(a));
                    return (V(0, C, 0) + o * far, o, far * fat, Mathf.Lerp(1.06f, 1.95f, Mathf.Clamp01(a / 13f)));
                }
                float Rib(float v) => Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 118f)), 0.7f);
                Vector3 Skin(float u, float v, float inset)
                {
                    var q = Line(v); float a = u * Mathf.PI * 2f, r = q.r * (1f + 0.045f * (Rib(v) - 0.5f)) - inset;
                    return q.at + V(Mathf.Cos(a) * r * q.wide, 0, 0) + q.out_ * Mathf.Sin(a) * r;
                }
                kit.Use("shell").Surface(44, 420, (u, v) => Skin(u, v, 0f), (u, v) =>
                {
                    // 1은 바깥 등, -1은 안쪽 바퀴와 맞닿는 골
                    float k = Mathf.Sin(u * Mathf.PI * 2f);
                    float Band(float at, float wide) => Mathf.Clamp01((wide - Mathf.Abs(k - at)) / 0.09f);
                    var c = Color.Lerp(cream, tan, Mathf.Clamp01(k * 0.8f));
                    c = Color.Lerp(c, stripe, Band(0.24f, 0.17f) * 0.9f);
                    c = Color.Lerp(c, stripe, Band(0.62f, 0.05f) * 0.6f);
                    c = Color.Lerp(c, deep, Mathf.Clamp01((-0.5f - k) * 5f) * (v < split ? 0f : 1f));
                    return c * Mathf.Lerp(0.86f, 1.04f, Rib(v));
                }, true, false, 1);
                kit.Surface(44, 40, (u, v) => Skin(u, v * split * 0.47f, 0.75f), (u, v) => Color.Lerp(Kit.Hex("FFC9B4"), Kit.Hex("2A1426"), Mathf.SmoothStep(0f, 1f, v * 1.12f)), true, false, -1);
                kit.Surface(44, 6, (u, v) => { var q = Line(0f); float a = u * Mathf.PI * 2f, b = v * Mathf.PI, r = q.r - 0.36f + Mathf.Cos(b) * 0.62f; return q.at + V(Mathf.Cos(a) * r * q.wide, 0, Mathf.Sin(b) * 0.9f) + q.out_ * Mathf.Sin(a) * r; }, (u, v) => Kit.Hex("FFF1E2"), true, false, 0);
                // 굴 끝: 빛나는 나선 봉인
                var end = Line(split * 0.44f);
                kit.Within(end.at, 0f, () =>
                {
                    kit.Use("plain").Tint("160B18").Extrude(V(0, 0, -0.4f), Kit.Disc(end.r - 0.3f, 40).Select(q => new Vector2(q.x * 1.05f, q.y)).ToArray(), 0.3f, default, 0.02f);
                    kit.Use("bright#B06CFF").Tube(Enumerable.Range(0, 70).Select(i => { float t = i / 69f, a = t * 3.2f * Mathf.PI * 2f; return V(Mathf.Cos(a), Mathf.Sin(a), 0) * Mathf.Lerp(0.4f, 5.6f, t); }).ToArray(), q => Mathf.Lerp(0.12f, 0.26f, q), 7).Ring(Vector3.zero, 6.7f, 0.22f, V(90, 0, 0), 52, 7);
                });
                foreach (var (x, z, k) in new[] { (-13.6f, 21f, 1f), (13.8f, 20f, 1.15f), (-12.6f, 29f, 0.8f), (12.8f, 28.4f, 0.85f) }) Brazier(kit, V(x, 0, z), 1.6f * k);
            }, true, p => { Lamp(p, V(0, 6f, 19f), Big.Hex("FF9E5A"), 24f, 9f); Lamp(p, V(0, 6f, 15f), Big.Hex("B06CFF"), 13f, 12f); Sparks(p, V(0, 5f, 10f), V(12, 8, 20), Kit.Hex("D9B0FF"), 10f, 0.26f, 0.35f, 6f); });
            {
                // 샛길이 끝나는 곳에 입이 온다
                var p = P(692, 458);
                Set(shell, places, V(p.x, WorldLayout.Height(p.x, p.y), p.y), 1f, Yaw(692, 458, 660, 447)).name = "거대 껍데기 던전";
            }

            var temple = Kit.Model("Sand Temple", kit =>
            {
                kit.Use("stone").Tint("C79B66").Box(V(0, -2.4f, 0), V(26f, 5.6f, 20f), default, 0.2f, 0.97f).Tint("D9AE78").Box(V(0, 0.75f, -0.4f), V(23f, 0.9f, 17f), default, 0.14f);
                for (int i = 0; i < 15; i++) kit.Tint(i % 2 == 0 ? "D9AE78" : "C99F68").Box(V(0, 0.45f - i * 0.25f, 8.6f + i * 0.56f), V(9f, 1.5f, 0.76f), default, 0.05f);
                foreach (int s in new[] { -1, 1 }) kit.Tint("C79B66").Box(V(5.3f * s, -0.9f, 12f), V(1.5f, 3f, 7f), default, 0.12f, 0.9f);
                float[] tall = { 8f, 8f, 8f, 3.2f, 8f, 5.4f, 8f, 8f };
                for (int i = 0; i < 8; i++)
                {
                    float x = (i % 2 == 0 ? -1 : 1) * 8.6f, z = 5.6f - (i / 2) * 4.2f;
                    kit.Tint("C99F68").Box(V(x, 1.5f, z), V(2.4f, 0.7f, 2.4f), default, 0.08f);
                    for (int k = 0; k * 1.25f < tall[i]; k++) kit.Tint(k % 2 == 0 ? "E3BC88" : "D3A873").Drum(V(x + 0.05f * (k % 3 - 1), 1.8f + k * 1.25f, z), 0.98f - k * 0.02f, 1.22f, 16, 0.09f);
                    if (tall[i] > 7f) kit.Tint("C99F68").Box(V(x, 10.6f, z), V(2.5f, 0.8f, 2.5f), default, 0.08f, 1.1f);
                }
                // 앞 들보와 달팽이 장식 박공
                kit.Tint("D9AE78").Box(V(0, 11.6f, 5.6f), V(20.6f, 1.3f, 2.6f), default, 0.12f).Box(V(-8.6f, 11.6f, -1.2f), V(2.6f, 1.3f, 11f), default, 0.12f).Box(V(0, 11.6f, -7f), V(20.6f, 1.3f, 2.6f), default, 0.12f);
                kit.Tint("C99F68").Extrude(V(0, 12.2f, 4.5f), new[] { new Vector2(-10.6f, 0), new Vector2(10.6f, 0), new Vector2(0, 4.6f) }, 2.2f, default, 0.12f, true);
                kit.Within(V(0, 13.7f, 6.72f), 0f, () => SpiralIcon(kit, "8A5A38", 1.25f, 2.6f));
                // 안쪽 방과 문
                kit.Use("stone").Tint("D3A873").Box(V(0, 5.6f, -3.6f), V(12.5f, 8.8f, 7f), default, 0.14f, 0.96f);
                kit.Tint("B58A58").Extrude(V(0, 1.2f, -0.35f), Kit.ArchLine(5f, 6.4f), 0.5f, default, 0.1f);
                kit.Use("paint").Tint("2A1C16").Extrude(V(0, 1.2f, 0.12f), Kit.ArchLine(3.6f, 5.4f), 0.08f, default, 0.01f);
                kit.Use("glow#FFB24A").Ring(V(0, 7.9f, 0.05f), 0.62f, 0.14f, V(90, 0, 0), 22, 7);
                foreach (int s in new[] { -1, 1 })
                {
                    Brazier(kit, V(3.9f * s, 1.2f, 2.4f), 1.5f);
                    // 돌 달팽이 파수꾼
                    kit.Within(V(8.4f * s, -0.4f, 12.6f), 0f, () => { kit.Use("stone").Tint("C99F68").Box(V(0, -0.5f, 0), V(4f, 3f, 5f), default, 0.12f, 0.92f); kit.Tint("E3BC88").Ball(V(0, 1.5f, 0.6f), V(1f, 0.75f, 2.3f), default, 18, 10).Ball(V(0, 2.5f, 2.2f), V(0.72f, 0.95f, 0.66f), default, 14, 9); foreach (int e in new[] { -1, 1 }) kit.Rod(V(0.32f * e, 3.1f, 2.3f), V(0.5f * e, 4.3f, 2.5f), 0.13f, 0.1f, 8).Ball(V(0.5f * e, 4.4f, 2.5f), 0.2f, 9, 6); kit.Conch(V(0, 1.7f, -0.5f), 1.65f, 2.7f, 2.6f, "E3BC88", "A97B4A", V(-26, 0, 0), 0.3f, 0.7f, 26, 26); });
                }
                // 무너진 조각
                kit.Use("stone").Tint("D3A873").Box(V(9.8f, 0.9f, 9.4f), V(1.9f, 1.9f, 2.6f), V(24, 40, 18), 0.1f).Tint("C99F68").Drum(V(-10.8f, -0.4f, 9.8f), 0.95f, 2.4f, 14, 0.08f).Box(V(12.8f, 0f, -2f), V(2.2f, 1.6f, 3.4f), V(10, 70, 24), 0.1f);
            }, true, p => { foreach (int s in new[] { -1, 1 }) Lamp(p, V(3.9f * s, 3.4f, 2.8f), Big.Hex("FF9E4A"), 13f, 7f); });
            Stand(temple, 785.5f, 186.5f, 266f, 3f, 1f, 1.9f, "모래 신전");

            BoneValley();
            BossRing("사막 우두머리 터", 746, 350, 13.5f, Yaw(746, 350, 716, 318), "B07A48", "F0CC94", "FF7A3A", "rock", 9, 1.05f);
            // 조약돌 선착장
            Pier("Pebble Pier", new[] { (712f, 612f), (718f, 607f), (724f, 602.5f) }, 1.1f, "desert");
            Afloat("Boat Sail", 729.5f, 606f, 40f, 1.1f);
        }

        static void BoneValley()
        {
            var t = Group("뼈 골짜기", places);
            var kit = new Kit();
            Color bone = Kit.Hex("F4E8CF"), old = Kit.Hex("C9B28E");
            var spine = Smooth(new[] { (446f, 662f), (460f, 659f), (476f, 663f), (492f, 669f), (508f, 668f), (520f, 662f) }.Select(q => { var g = G(q.Item1, q.Item2); return g; }).ToArray(), 4.6f);
            for (int i = 0; i < spine.Count; i++)
            {
                var along = Flat(spine[Mathf.Min(i + 1, spine.Count - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized; var side = V(along.z, 0, -along.x);
                float k = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.2f, 0.93f, i / (spine.Count - 1f))), wide = 6.6f * k, tall = 9.4f * k;
                float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
                foreach (int s in new[] { -1, 1 })
                {
                    if (i % 7 == 4 && s > 0) continue;
                    float cut = i % 5 == 3 && s < 0 ? 0.62f : 1f;
                    var foot = spine[i] + side * wide * s; float low = WorldLayout.Height(foot.x, foot.z) - spine[i].y;
                    kit.Use("paint").Tube(Smooth(new[] { V(foot.x, spine[i].y + low - 1.2f, foot.z), spine[i] + side * wide * 1.42f * s + V(0, tall * 0.4f, 0), spine[i] + side * wide * 1.12f * s + V(0, tall * 0.84f, 0), spine[i] + side * wide * 0.12f * s + V(0, tall * 1.02f, 0) }.Take(cut < 1f ? 3 : 4).ToArray(), 0.7f), q => Mathf.Lerp(0.62f, 0.42f, q) * (0.6f + 0.5f * k) * (cut < 1f ? 1f : 1f - 0.45f * Mathf.Pow(q, 3f)), 9, (u, v) => Color.Lerp(old, bone, v * 2.2f));
                }
                if (i % 7 != 4) foreach (float d in new[] { 0f, 0.5f }) { var bone_ = spine[i] + V(0, tall * 1.02f, 0) + along * 4.6f * d; if (d > 0f && i + 1 < spine.Count) { float next = 9.4f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.2f, 0.93f, (i + 1f) / (spine.Count - 1f))); bone_ = Vector3.Lerp(spine[i] + V(0, tall * 1.02f, 0), spine[i + 1] + V(0, next * 1.02f, 0), d); } kit.Use("paint").Tint(d > 0f ? "DCCBA8" : "F0E2C6").Ball(bone_, V(0.95f, 0.95f, 1.3f) * (0.55f + 0.5f * k) * (d > 0f ? 0.78f : 1f), V(0, yaw, 0), 14, 9).Lathe(bone_ + V(0, 0.4f * k, 0), 8, new[] { Kit.P(0, 0), Kit.P(0.42f * k, 0), Kit.P(0.12f, 1.9f * k), Kit.P(0, 1.95f * k) }, null, V(-18, yaw, 0)); }
            }
            // 머리뼈
            var head = spine[spine.Count - 1] + V(5.6f, 0, -1.5f); head.y = WorldLayout.Height(head.x, head.z);
            kit.Within(head, 105f, () =>
            {
                kit.Use("paint").Tint("F4E8CF").Ball(V(0, 2.2f, 0), V(2.8f, 2.4f, 3.2f), default, 22, 14).Ball(V(0, 1.5f, 3f), V(1.9f, 1.4f, 2.6f), default, 18, 11);
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Tint("3A2C28").Ball(V(1.35f * s, 2.5f, 2.05f), V(0.85f, 0.8f, 0.8f), default, 14, 9).Ball(V(0.42f * s, 2.1f, 5.1f), V(0.22f, 0.34f, 0.4f), default, 9, 6);
                    kit.Tint("E3D3B0").Tube(Smooth(new[] { V(1.6f * s, 3.9f, -0.6f), V(3.2f * s, 5.4f, -1.2f), V(4f * s, 7.4f, -0.4f), V(3.4f * s, 9f, 1.2f) }, 0.6f), q => Mathf.Lerp(0.62f, 0.12f, q), 10);
                    for (int i = 0; i < 4; i++) kit.Tint("FFF6E0").Lathe(V((1.5f - i * 0.12f) * s, 0.75f, 2f + i * 0.95f), 7, new[] { Kit.P(0, -0.85f), Kit.P(0.24f, 0f), Kit.P(0, 0.12f) });
                }
            });
            kit.Put("Bone Valley", t, true);
        }

        // ---------- 산호 군도 ----------

        static void Afloat(string prefab, float px, float py, float yaw, float scale = 1f)
        {
            var p = P(px, py);
            var t = Group("Boat", places, V(p.x, WorldLayout.WaterLevel + 0.08f, p.y));
            Set(AssetDatabase.LoadAssetAtPath<GameObject>($"{Big.Assets}/Prefabs/{prefab}.prefab"), t, Vector3.zero, scale, yaw);
            Wobble(t, 0.65f, V(1.8f, 0, 2.6f), V(0, 0.06f, 0), default, default, px);
        }

        static void Pier(string name, (float x, float y)[] line, float deck, string look) => Walkway(name, places, line.Select(q => V(P(q.x, q.y).x, deck, P(q.x, q.y).y)).ToList(), 3.2f, TimbersOf(look), 0f, true, 9f, false);

        static void CoralPlaces()
        {
            Kit.Model("Boat Row", kit => { }); // 아래에서 바로 덮어쓰지 않도록 이름만 잡아 둔다
            Rowboat("Rowboat Blue", "4F9BC8", "FFF4DC", false); Rowboat("Boat Sail Pink", "D9708A", "FFF4DC", true, "FFE4EA");
            Afloat("Boat Sail Pink", 880, 524, 120f, 1.15f); Afloat("Rowboat Blue", 1026, 494, 30f, 1.1f);

            var tower = Kit.Model("Rainbow Coral", kit =>
            {
                string[] tones = { "F0506A", "F58A3C", "F7C93E", "5FBF62", "3FA9E0", "5B6FE0", "A65BD8" };
                var random = new System.Random(12);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                kit.Use("rock").Tint("D9BFA0").Ball(V(0, -1.6f, 0), V(8.6f, 3.4f, 8.2f), default, 26, 14);
                void Grow(Vector3 from, Vector3 way, float length, float r, int level, string tone)
                {
                    Vector3 bend = V(R(-0.35f, 0.35f), 0.45f, R(-0.35f, 0.35f)), mid = from + way * length * 0.5f, end = mid + (way + bend).normalized * length * 0.5f;
                    Color c = Kit.Hex(tone), tip = Color.Lerp(c, Color.white, 0.5f);
                    kit.Use("paint").Tube(new[] { from, mid, end }, q => Mathf.Lerp(r, r * 0.7f, q), level < 2 ? 12 : 8, (u, v) => Color.Lerp(c * 0.86f, tip, (level + v) / 4.2f));
                    if (level == 3) { kit.Tint("FFF8F0").Ball(end, r * 1.05f, 9, 6); return; }
                    for (int i = 0; i < (level == 0 ? 3 : 2); i++) Grow(i == 0 ? end : Vector3.Lerp(mid, end, R(0.2f, 0.8f)), (way + V(R(-1f, 1f), R(-0.1f, 0.5f), R(-1f, 1f)) * 0.8f).normalized, length * R(0.6f, 0.8f), r * R(0.6f, 0.74f), level + 1, tone);
                }
                for (int i = 0; i < 7; i++) { float a = i * 360f / 7f; var o = Quaternion.Euler(0, a, 0) * Vector3.forward; Grow(o * 2.6f + V(0, 0.4f, 0), (o * 0.42f + Vector3.up).normalized, 9.4f + (i % 3) * 1.4f, 1.15f, 0, tones[i]); }
                Grow(V(0, 0.6f, 0), Vector3.up, 13.5f, 1.35f, 0, "FF9DB0");
            }, true, p => { Lamp(p, V(0, 9f, 0), Big.Hex("FFD0E0"), 26f, 6f); Sparks(p, V(0, 10f, 0), V(20, 16, 20), Kit.Hex("FFE3F0"), 14f, 0.26f, 0.35f, 7f); });
            Stand(tower, 959, 312, 20f, 3f, 1f, 0.2f, "무지개 산호탑");
            BossRing("산호 바위섬", 866, 410, 11.5f, Yaw(866, 410, 880, 440), "C8506E", "FFC4C8", "FF8FC0", "rock", 8, 0.95f);

            var clam = Kit.Model("Giant Clam", kit =>
            {
                Vector3 Valve(float u, float v, float lift, float inset)
                {
                    float a = Mathf.Lerp(-86f, 86f, u) * Mathf.Deg2Rad, r = 2f * v, wave = v * v * (0.2f * Mathf.Cos(u * Mathf.PI * 12f));
                    return V(Mathf.Sin(a) * (r + wave * 0.4f), lift * (0.95f * Mathf.Sin(v * 2.2f) + wave * 0.6f) - inset * lift, Mathf.Cos(a) * (r + wave) - 0.9f);
                }
                foreach (int s in new[] { 1, -1 })
                    kit.Within(V(0, 0.42f, -0.3f), V(s > 0 ? -44f : 4f, 0, 0), Vector3.one, () =>
                    {
                        kit.Use("shell").Surface(48, 12, (u, v) => Valve(u, v, s, 0f), (u, v) => Color.Lerp(Kit.Hex("9C8FC0"), Kit.Hex("F2DCEB"), v) * (Mathf.Cos(u * Mathf.PI * 12f) > 0f ? 1f : 0.86f), false, false, s);
                        kit.Surface(48, 12, (u, v) => Valve(u, v, s, 0.07f), (u, v) => Color.Lerp(Kit.Hex("FFE8F2"), Kit.Hex("FF9FC4"), v * v), false, false, -s);
                    });
                kit.Use("paint").Tint("F27AA6").Ball(V(0, 0.5f, 0), V(1.2f, 0.2f, 0.85f), default, 16, 8);
                kit.Use("glow#FFF3F6").Ball(V(0, 0.95f, 0.1f), 0.52f, 18, 11);
            }, true, p => Lamp(p, V(0, 1.7f, 0.6f), Big.Hex("FFDDEB"), 7f, 4f));
            int n = 0;
            foreach (var (x, y) in new[] { (906f, 446f), (918f, 452f), (930f, 462f), (936f, 474f), (1012f, 484f), (1036f, 482f), (1040f, 502f), (1016f, 506f), (866f, 70f), (884f, 64f), (894f, 76f), (872f, 56f) }) Stand(clam, x, y, 130f + n++ * 67f, 1f, 1f + 0.14f * (n % 3), -0.12f, "진주조개");
            Stand(Tent("6FC0D8", "FFF8EC"), 804.5f, 169.9f, 60f, 1.4f); Stand(Tent("6FC0D8", "FFF8EC"), 1124, 276, 230f, 1.4f);
        }

        // ---------- 잿불 분지 ----------

        static void FirePlaces()
        {
            var smithy = Kit.Model("Smithy Ruin", kit =>
            {
                kit.Use("stone").Tint("4A3F50").Box(V(0, -0.8f, 0), V(17f, 1.9f, 13f), default, 0.14f);
                for (int i = 0; i < 26; i++) kit.Tint(i % 3 == 0 ? "75667F" : i % 3 == 1 ? "675973" : "806F8A").Box(V(-7.4f + (i % 7) * 2.45f, 0.2f, -5f + (i / 7) * 3.2f), V(2.3f, 0.2f, 3f), default, 0.05f);
                // 무너진 벽
                var random = new System.Random(8);
                void Ruined(Vector3 from, Vector3 to, float high) { int n = Mathf.RoundToInt((to - from).magnitude / 1.15f); float yaw = Toward(from, to); for (int i = 0; i < n; i++) { float h = high * (0.35f + 0.65f * Mathf.PerlinNoise(i * 0.42f + from.x, 3f)); for (int k = 0; k * 0.7f < h; k++) kit.Use("stone").Tint(k % 2 == 0 ? "6B5C76" : "5A4C66").Box(Vector3.Lerp(from, to, (i + (k % 2 == 0 ? 0.5f : 0.35f)) / n) + V(0, 0.45f + k * 0.7f, 0), V(0.95f, 0.68f, 1.12f), V((float)random.NextDouble() * 4f - 2f, yaw + (float)random.NextDouble() * 6f - 3f, 0), 0.07f); } }
                Ruined(V(-7.6f, 0, -5.6f), V(7.6f, 0, -5.6f), 6.2f); Ruined(V(-7.6f, 0, -5.6f), V(-7.6f, 0, 4.6f), 5f); Ruined(V(7.6f, 0, -5.6f), V(7.6f, 0, 0.4f), 3.6f);
                foreach (var (x, z, h) in new[] { (-3.6f, 5.2f, 6.4f), (3.8f, 5.2f, 3.4f), (7.4f, 4.8f, 5.2f) }) for (int k = 0; k * 1.05f < h; k++) kit.Use("stone").Tint(k % 2 == 0 ? "8A7A94" : "77677F").Drum(V(x, 0.3f + k * 1.05f, z), 0.7f, 1.02f, 14, 0.08f);
                // 식은 화로와 큰 모루, 꽂힌 망치
                kit.Tint("5A4C66").Box(V(-3.4f, 1.6f, -3.6f), V(4.4f, 2.8f, 3f), default, 0.12f, 0.86f).Tint("3E3346").Box(V(-3.4f, 4.6f, -4.1f), V(2.2f, 4f, 2f), default, 0.1f, 0.8f);
                kit.Use("bright#FF7A2A").Extrude(V(-3.4f, 0.5f, -2.14f), Kit.ArchLine(2.2f, 1.7f), 0.08f, default, 0.01f);
                kit.Use("wood").Tint("5E4030").Drum(V(2.4f, 0.2f, -1f), 1.3f, 1f, 14, 0.08f);
                kit.Use("paint").Tint("5B5566").Box(V(2.4f, 1.6f, -1f), V(1.1f, 0.8f, 1.8f), default, 0.08f).Box(V(2.4f, 2.3f, -1f), V(1.5f, 0.75f, 3.6f), default, 0.1f).Lathe(V(2.4f, 2.4f, 0.75f), 10, new[] { Kit.P(0, 0), Kit.P(0.42f, 0), Kit.P(0.05f, 1.7f), Kit.P(0, 1.7f) }, null, V(90, 0, 0));
                kit.Within(V(4.9f, 0.2f, 1.6f), V(0, 30, 24), Vector3.one, () => { kit.Use("wood").Tint("7A5238").Rod(V(0, 0, 0), V(0, 5.4f, 0), 0.24f, 0.2f, 10); kit.Use("paint").Tint("8C8598").Box(V(0, 0.8f, 0), V(1.3f, 1.4f, 2.7f), default, 0.12f).Tint("F2A24A").Box(V(0, 0.8f, 0), V(1.36f, 0.3f, 2.76f), default, 0.05f); });
            }, true, p => { Lamp(p, V(-3.4f, 1.8f, -1f), Big.Hex("FF7A2A"), 12f, 8f); Smoke(p, V(-3.4f, 7.2f, -4.1f), 2.6f, Kit.Hex("8D7F94").Alpha(0.4f), 2f, 1.6f, V(0.6f, 0.4f, 0.6f)); });
            Stand(smithy, 158, 494, Yaw(158, 494, 184, 500), 5f, 1f, -0.03f, "대장간 폐허");

            // 검은 유리 동굴
            var glass = Group("검은 유리 동굴", places, V(P(500.6f, 257.6f).x, 22f, P(500.6f, 257.6f).y), V(0, -90f, 0));
            var shards = Kit.Model("Black Glass", kit =>
            {
                var random = new System.Random(2);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                var skin = kit.Use("shell").Cave(6.6f, 6.4f, 2.6f, 12f, 2, "2A2140", "6A599A", null, 0.36f, 13, 4f);
                // 입구를 왕관처럼 두른 흑요석 조각
                for (int i = 0; i < 25; i++)
                {
                    float turn = i / 24f, k = i % 3 == 0 ? 0.02f : i % 3 == 1 ? 0.2f : 0.4f, tall = R(2.6f, 5.4f) * (i % 3 == 0 ? 0.8f : 1.1f), side = (0.5f - turn) * 150f + R(-9f, 9f);
                    kit.Use("shell").Spire(skin(turn, k) - Quaternion.Euler(0, 0, side) * V(0, 1.1f, 0), R(0.55f, 1.1f), tall, 6, i, "1C152B", i % 4 == 0 ? "C0A8FF" : i % 4 == 2 ? "8A74C6" : "66559C", 0.14f, V(i % 3 == 0 ? 26f : R(-6f, 10f), 0, side), new[] { 0.8f, 1f, 0.9f, 0.62f, 0f });
                }
                foreach (int s in new[] { -1, 1 })
                {
                    for (int i = 0; i < 5; i++) kit.Use("shell").Spire(V(s * (6.6f + i * 1.5f), -2.6f, 3.6f - i * 1.3f), R(0.8f, 1.3f), R(4.6f, 7f), 6, i + 60, "1C152B", i % 2 == 0 ? "8A78C8" : "4A3F6E", 0.14f, V(R(-6f, 14f), R(0, 360), -s * R(8f, 24f)), new[] { 0.85f, 1f, 0.9f, 0.66f, 0f });
                    for (int i = 0; i < 4; i++) kit.Use(i % 2 == 0 ? "bright#A78BFF" : "glow#A78BFF").Spire(V(s * (2.6f - i * 0.16f), -0.4f, 1.6f - i * 1.6f), 0.3f, 1.5f - i * 0.12f, 6, i + 30, "FFFFFF", "FFFFFF", 0.1f, V(0, i * 50f, s * 18f), new[] { 0.7f, 1f, 0.8f, 0f });
                }
                kit.Use("bright#FF7A2A").Extrude(V(0, -0.2f, -5.4f), Kit.ArchLine(2.3f, 2.4f), 0.1f, default, 0.02f);
            }, true, p => { Lamp(p, V(0, 2.8f, 1.8f), Big.Hex("A78BFF"), 13f, 9f); Lamp(p, V(0, 1.8f, -3.4f), Big.Hex("FF7A2A"), 10f, 8f); });
            Set(shards, glass, Vector3.zero);
            BossRing("서쪽 벼랑", 146, 381, 12f, Yaw(146, 381, 168, 399), "2C2030", "8A5A9C", "C86CFF", "rock", 8, 1f);
        }

        // ---------- 잊힌 반도 ----------

        static void PeninsulaPlaces()
        {
            var house = Kit.Model("Old Greenhouse", kit =>
            {
                const float W = 13f, L = 24f, wall = 5f, peak = 9.6f;
                kit.Use("stone").Tint("9A929C").Box(V(0, -0.7f, 0), V(W + 1.4f, 1.7f, L + 1.4f), default, 0.12f);
                for (int i = 0; i < 40; i++) kit.Tint(i % 3 == 0 ? "B5ACB4" : i % 3 == 1 ? "A89FA9" : "BEB6BD").Box(V(-5.2f + (i % 5) * 2.6f, 0.2f, -10.4f + (i / 5) * 2.96f), V(2.5f, 0.16f, 2.86f), default, 0.04f);
                var iron = "E9EEF0";
                void Bar(Vector3 a, Vector3 b, float r = 0.12f) => kit.Use("paint").Tint(iron).Beam(a, b, r * 2f, r * 2f, 0.03f);
                Vector3 Side(int s, float z, float k) => k <= 0.5f ? V(W / 2f * s, Mathf.Lerp(0.6f, wall, k * 2f), z) : V(Mathf.Lerp(W / 2f, 0f, (k - 0.5f) * 2f) * s, Mathf.Lerp(wall, peak, (k - 0.5f) * 2f), z);
                int bays = 8;
                var random = new System.Random(21);
                for (int i = 0; i <= bays; i++)
                {
                    float z = -L / 2f + i * L / bays;
                    foreach (int s in new[] { -1, 1 }) { Bar(Side(s, z, 0f), Side(s, z, 0.5f), 0.16f); Bar(Side(s, z, 0.5f), Side(s, z, 1f), 0.14f); }
                    if (i == bays) continue;
                    float m = z + L / bays;
                    foreach (int s in new[] { -1, 1 })
                        foreach (float k in new[] { 0f, 0.25f, 0.5f, 0.75f })
                        {
                            Vector3 a = Side(s, z, k), b = Side(s, m, k), c = Side(s, m, k + 0.25f), d = Side(s, z, k + 0.25f);
                            Bar(a, b, k == 0.5f ? 0.13f : 0.07f);
                            Bar((a + b) / 2f, (c + d) / 2f, 0.05f);
                            if (random.NextDouble() < 0.24) { if (random.NextDouble() < 0.5) continue; c = Vector3.Lerp(b, c, 0.5f); }
                            kit.Use("glass").Surface(1, 1, (u, v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v), null, false, false, s > 0 ? 1 : -1);
                        }
                }
                Bar(V(0, peak, -L / 2f), V(0, peak, L / 2f), 0.18f);
                kit.Use("stone").Tint("A89FA9"); foreach (int s in new[] { -1, 1 }) kit.Box(V(W / 2f * s, 0.4f, 0), V(0.6f, 1.1f, L + 0.3f), default, 0.06f); kit.Box(V(0, 0.4f, -L / 2f), V(W, 1.1f, 0.6f), default, 0.06f); foreach (int s in new[] { -1, 1 }) kit.Box(V(4.3f * s, 0.4f, L / 2f), V(4.4f, 1.1f, 0.6f), default, 0.06f);
                foreach (float z in new[] { -L / 2f, L / 2f })
                {
                    foreach (float x in new[] { -4.4f, -2.1f, 2.1f, 4.4f }) Bar(V(x, 0.6f, z), V(x, wall + (1f - Mathf.Abs(x) / (W / 2f)) * (peak - wall), z), 0.08f);
                    Bar(V(-W / 2f, wall, z), V(W / 2f, wall, z), 0.12f); if (z < 0f) Bar(V(-W / 2f, 2.8f, z), V(W / 2f, 2.8f, z), 0.06f);
                    foreach (var (x0, x1) in new[] { (-6.5f, -4.4f), (-4.4f, -2.1f), (2.1f, 4.4f), (4.4f, 6.5f) }) { if (z > 0f && x0 > 4f) continue; kit.Use("glass").Surface(1, 1, (u, v) => V(Mathf.Lerp(x0, x1, u), Mathf.Lerp(0.9f, wall, v), z), null, false, false, z > 0f ? 1 : -1); }
                }
                kit.Use("paint").Tint(iron).Tube(Enumerable.Range(0, 15).Select(i => { float a = i * Mathf.PI / 14f; return V(Mathf.Cos(a) * 2.1f, 3f + Mathf.Sin(a) * 1.6f, L / 2f); }).ToArray(), q => 0.13f, 8);
                kit.Tint("F2C14E").Ball(V(0, peak + 0.5f, L / 2f), 0.34f, 12, 8).Ball(V(0, peak + 0.5f, -L / 2f), 0.34f, 12, 8);
                // 안쪽 화단
                foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -7.4f, 0f, 7f }) kit.Use("wood").Tint("8D7A6C").Box(V(4.2f * s, 0.5f, z), V(2.6f, 0.9f, 5.4f), default, 0.06f).Use("paint").Tint("5A4438").Box(V(4.2f * s, 0.93f, z), V(2.3f, 0.12f, 5.1f), default, 0.03f);
                string[] caps = { "E8603C", "8A5CC4", "4FBFC4", "F2B24A", "D9709C" };
                for (int i = 0; i < 17; i++) { float s = i % 2 == 0 ? -1f : 1f, z = -9.4f + i * 1.16f, r = 0.5f + (i * 7 % 5) * 0.2f; var at = V(4.2f * s + ((i * 13) % 5 - 2) * 0.34f, 0.95f, z); kit.Use("paint").Tint("F3E6C2").Rod(at, at + V(0, r * 1.7f, 0), r * 0.26f, r * 0.18f, 9); kit.Cap(at + V(0, r * 1.6f, 0), r, r * 0.76f, caps[i % 5], "F3E3C2", "FFF6E2", 5, 0.16f, i, 0.1f); }
            }, true, p => { Lamp(p, V(0, 5f, 0), Big.Hex("FFE9B0"), 20f, 6f); Sparks(p, V(0, 4f, 0), V(11, 6, 20), Kit.Hex("C8FFD8"), 12f, 0.2f, 0.25f, 7f); foreach (var (n, x, z, s) in new[] { ("Fern_1/Fern", 4.2f, -7f, 1.6f), ("Bush_1/Pink", -4.2f, 1.4f, 0.9f), ("Bloom_2/Blue", 4.2f, 0.6f, 1.4f), ("Fern_2/Fern", -4.2f, 7.4f, 1.6f), ("Bloom_2/Red", -4.2f, -6.6f, 1.4f) }) { var g = Group(n.Split('/')[0], p, V(x, 0.95f, z), V(0, x * 40f + z * 9f, 0)); FloraBuilder.Plant(n, g, s); } });
            Stand(house, 1086, 1112, Yaw(1086, 1112, 1040, 1116), 6f, 1f, 0f, "옛 온실");

            var cabin = Kit.Model("Collector Cabin", kit =>
            {
                kit.Use("stone").Tint("8E8690").Box(V(0, -0.8f, 0), V(9.4f, 2.1f, 8f), default, 0.12f);
                for (int i = 0; i < 9; i++) { float y = 0.55f + i * 0.4f; foreach (int s in new[] { -1, 1 }) { kit.Use("wood").Tint(i % 2 == 0 ? "8C7568" : "7B6559").Rod(V(-4.4f, y, 3.3f * s), V(4.4f, y, 3.3f * s), 0.23f, 0.23f, 9).Rod(V(4f * s, y + 0.2f, -3.7f), V(4f * s, y + 0.2f, 3.7f), 0.23f, 0.23f, 9); } }
                foreach (int s in new[] { -1, 1 }) kit.Tint("83706A").Extrude(V(4.02f * s - 0.1f, 4.2f, 0), new[] { new Vector2(-3.4f, 0), new Vector2(3.4f, 0), new Vector2(0, 3f) }, 0.2f, V(0, 90, 0), 0.02f, true);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) kit.Tint(i % 2 == 0 ? "6F7F96" : "62718A").Slab(V(-5f, 3.75f + i * 0.72f, (4.6f - i * 0.92f) * s), V(5f, 3.75f + i * 0.72f, (4.6f - i * 0.92f) * s), V(5f, 4.62f + i * 0.72f, (3.5f - i * 0.92f) * s), V(-5f, 4.62f + i * 0.72f, (3.5f - i * 0.92f) * s), 0.14f);
                kit.Tint("5E5048").Rod(V(-5.2f, 7.5f, 0), V(5.2f, 7.5f, 0), 0.2f, 0.2f, 9);
                Door(kit, V(-1.4f, 0.3f, 3.5f), 1.5f, 2.6f, "7A5A48", "4E3C34"); RoundWindow(kit, V(1.9f, 2.2f, 3.55f), 0.72f, 0f, "4E3C34", "FFC94A", true, 6); RoundWindow(kit, V(4.26f, 2.3f, 0), 0.62f, 90f, "4E3C34", "FFC94A"); RoundWindow(kit, V(-4.26f, 2.3f, 0), 0.62f, -90f, "4E3C34", "FFC94A");
                kit.Use("stone").Tint("8E8690").Box(V(3f, 6.4f, -1.6f), V(1.3f, 4.8f, 1.3f), default, 0.08f, 0.86f);
                // 앞 마루와 표본 유리병
                for (int i = 0; i < 12; i++) kit.Use("wood").Tint(i % 2 == 0 ? "9A8374" : "88715F").Box(V(-4.2f + i * 0.76f, 0.22f, 4.9f), V(0.72f, 0.16f, 2.8f), default, 0.03f);
                foreach (float x in new[] { -4.2f, 4.2f }) kit.Rod(V(x, -0.6f, 6.1f), V(x, 3.6f, 6.1f), 0.13f, 0.11f, 8);
                kit.Tint("62718A").Slab(V(-4.9f, 3.3f, 6.6f), V(4.9f, 3.3f, 6.6f), V(4.9f, 4f, 3.6f), V(-4.9f, 4f, 3.6f), 0.14f);
                Crate(kit, V(3.4f, 0.3f, 4.6f), 0.8f, 12f, "A08876"); Barrel(kit, V(-3.6f, 0.3f, 4.5f), 0.44f, 1.05f, "8A7060");
                foreach (var (x, c) in new[] { (0.9f, "E8603C"), (1.5f, "4F97DC"), (2.1f, "63B65A") }) { kit.Use("paint").Tint(c).Conch(V(x, 0.36f, 5.6f), 0.19f, 0.3f, 2.2f, c, "FFF6E6", default, 0.3f, 0.7f, 14, 12); kit.Use("wood").Tint("C79A68").Drum(V(x, 0.86f, 5.6f), 0.21f, 0.1f, 14, 0.02f); kit.Use("glass").Drum(V(x, 0.3f, 5.6f), 0.26f, 0.58f, 16, 0.04f); }
            }, true, p => { Smoke(p, V(3f, 9.2f, -1.6f), 2.4f, Kit.Hex("B8B0BA").Alpha(0.4f), 2f, 1.3f, V(0.4f, 0.3f, 0.4f)); Lamp(p, V(0, 2.6f, 5f), Big.Hex("FFC860"), 10f, 5f); });
            Stand(cabin, 900, 1137, Yaw(900, 1137, 915, 1129), 4f, 1f, -0.03f, "채집가의 오두막");
            BossRing("반도 우두머리 터", 840, 1126, 13f, Yaw(840, 1126, 870, 1112), "5E5868", "D5CEDC", "E8E0FF", "stone", 9, 1f);

            // 색이 돌아온 땅: 가운데 큰 꽃에서 색이 번진다
            var bloom = Kit.Model("Color Bloom", kit =>
            {
                string[] tones = { "F0506A", "F58A3C", "F7C93E", "5FBF62", "3FA9E0", "8A6BE0" };
                kit.Use("paint").Tint("4F9A48").Tube(new[] { V(0, -0.6f, 0), V(0.2f, 1.8f, 0.1f), V(0, 3.7f, 0) }, q => Mathf.Lerp(0.42f, 0.28f, q), 12);
                for (int i = 0; i < 6; i++) kit.Within(V(0, 0.1f, 0), i * 60f, () => kit.Surface(8, 10, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.08f, 1f, v)) * 0.95f, 0.9f * Mathf.Sin(v * 2.5f) + x * x * 0.14f, 0.2f + v * 3.6f); }, (u, v) => Color.Lerp(Kit.Hex("3F8F3F"), Kit.Hex("A6DC62"), v), false, false, 1));
                foreach (var (y, z, w, tilt, shift) in new[] { (3.6f, 3.7f, 1.55f, 12f, 0f), (3.75f, 2.7f, 1.25f, 40f, 30f) }) for (int i = 0; i < 6; i++) kit.Within(V(0, y, 0), V(-tilt, i * 60f + shift, 0), Vector3.one, () => { foreach (int f in new[] { 1, -1 }) kit.Surface(8, 10, (u, v) => { float x = (u - 0.5f) * 2f; return V(x * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 0.94f, v)) * w, 0.5f * v * v - x * x * 0.2f + 0.02f * f, 0.2f + v * z); }, (u, v) => Color.Lerp(Color.Lerp(Kit.Hex(tones[i]), Color.white, 0.55f), Kit.Hex(tones[i]), v * 1.5f), false, false, f); });
                kit.Use("glow#FFD65A").Ball(V(0, 4.05f, 0), V(0.95f, 0.6f, 0.95f), default, 18, 10);
            }, true, p => { Lamp(p, V(0, 5.6f, 0), Big.Hex("FFE08A"), 22f, 9f); foreach (var (k, i) in new[] { "FF8FA3", "FFD35C", "8FE08A", "7CC4FF", "C79BFF" }.Select((k, i) => (k, i))) Sparks(p, V(0, 4f, 0), V(26, 6, 26), Kit.Hex(k), 4f, 0.34f, 0.35f, 7f); });
            Stand(bloom, 1012, 1122, 0f, 1.4f, 1.15f, 0f, "색이 돌아온 땅");
        }

        // ---------- 소라산 ----------

        static void MountPlaces()
        {
            var peak = Enumerable.Range(0, 3).Select(k => Kit.Model("Ice Peak " + k, kit =>
            {
                kit.Use("shell").Spire(V(0, -3f, 0), 11.5f, 31f, 7, k * 7 + 2, "8FA6DC", "FFFFFF", 0.17f, V(0, k * 40f, 0), new[] { 1f, 0.8f, 0.58f, 0.36f, 0.17f, 0f });
                kit.Spire(V(7.4f, -2.5f, 3.4f), 6.4f, 16f, 6, k * 5 + 9, "93ABDF", "F4F9FF", 0.18f, V(0, 20, -7f)); kit.Spire(V(-6.2f, -2.5f, 5.2f), 5.2f, 12f, 6, k * 3 + 5, "9CB2E4", "F4F9FF", 0.18f, V(6, 70, 6f));
                for (int i = 0; i < 6; i++) { float a = i * 62f + k * 25f; kit.Use("glow#BFE8FF").Spire(Quaternion.Euler(0, a, 0) * V(0, -0.6f, 11f + i % 2 * 1.6f), 0.55f, 2.6f + i % 3, 6, i, "FFFFFF", "FFFFFF", 0.1f, V(12f * (i % 2 == 0 ? 1 : -1), a, 10), new[] { 0.8f, 1f, 0.8f, 0f }); }
            }, true)).ToArray();
            var sizes = new Dictionary<Vector2Int, float> { [new Vector2Int(112, 985)] = 1.1f, [new Vector2Int(86, 1030)] = 1.32f, [new Vector2Int(148, 930)] = 1f, [new Vector2Int(120, 905)] = 0.84f, [new Vector2Int(196, 790)] = 0.84f, [new Vector2Int(350, 960)] = 0.74f, [new Vector2Int(76, 1110)] = 0.96f };
            int n = 0;
            foreach (var (at, size) in sizes) Stand(peak[n % 3], at.x, at.y, n++ * 77f, 6f * size, size, 0f, "얼음 봉우리");

            // 얼어붙은 탐험대
            var frozen = Kit.Model("Frozen Explorer", kit =>
            {
                kit.Use("paint").Tint("C8663C").Lathe(V(0, 0.2f, 0), 14, new[] { Kit.P(0, 0), Kit.P(0.42f, 0), Kit.P(0.46f, 0.6f), Kit.P(0.3f, 1.25f), Kit.P(0, 1.3f) }).Tint("F2C9A0").Ball(V(0, 1.7f, 0), 0.4f, 14, 9).Tint("7A5238").Lathe(V(0, 1.86f, 0), 16, new[] { Kit.P(0, 0), Kit.P(0.7f, 0), Kit.P(0.72f, 0.06f), Kit.P(0.36f, 0.12f), Kit.P(0.32f, 0.4f), Kit.P(0, 0.46f) });
                kit.Tint("F2C9A0"); foreach (int s in new[] { -1, 1 }) kit.Rod(V(0.38f * s, 1.25f, 0), V(0.72f * s, 1.95f, 0.22f), 0.1f, 0.09f, 7);
                kit.Tint("4F8A5A").Box(V(0, 0.95f, -0.46f), V(0.62f, 0.8f, 0.34f), default, 0.08f);
                kit.Use("glass").Spire(V(0, -0.5f, 0), 1.65f, 4f, 7, 4, "FFFFFF", "FFFFFF", 0.1f, default, new[] { 1f, 1f, 0.94f, 0.72f, 0f });
                for (int i = 0; i < 6; i++) kit.Use("shell").Spire(Quaternion.Euler(0, i * 60f, 0) * V(0, -0.5f, 1.55f), 0.55f, 1.5f + 0.4f * (i % 3), 6, i, "9CB8EA", "F4FAFF", 0.14f, V(0, i * 60f, 12f));
            }, true);
            foreach (var (x, y, yaw, s) in new[] { (163f, 869f, 120f, 1.25f), (169f, 866f, 160f, 1.1f), (172f, 878f, 60f, 1.15f), (158f, 877f, 90f, 1.05f) }) Stand(frozen, x, y, yaw, 1f, s, 0f, "얼어붙은 탐험가");
            var tent = Stand(Tent("5F86C8", "F2F7FF"), 160, 862, 150f, 1.5f, 1.3f);
            Stand(Kit.Model("Frozen Flag", kit =>
            {
                kit.Use("wood").Tint("6D5646").Rod(V(0, -0.6f, 0), V(0, 6.2f, 0), 0.12f, 0.08f, 8);
                foreach (int f in new[] { 1, -1 }) kit.Use("paint").Surface(12, 6, (u, v) => V(0.08f + u * 2.5f, 4.4f + v * 1.5f - u * 0.3f, 0.2f * Mathf.Sin(u * 6f) * u + 0.01f * f), (u, v) => Kit.Hex(v > 0.34f && v < 0.66f ? "FFF6E6" : "D9543A"), false, false, f);
                Crate(kit, V(1.6f, 0, -1.2f), 1f, 24f, "9A8478"); Crate(kit, V(2.8f, 0, -0.6f), 0.8f, 60f, "8A7468");
                kit.Use("paint").Tint("F4F9FF").Ball(V(1.6f, 1.02f, -1.2f), V(0.6f, 0.14f, 0.6f), default, 12, 6).Ball(V(2.8f, 0.82f, -0.6f), V(0.48f, 0.12f, 0.48f), default, 12, 6).Ball(V(0, 6.25f, 0), 0.15f, 9, 6);
            }), 167, 874, 200f);

            BossRing("소라산 우두머리 터", 378, 1096, 13f, Yaw(378, 1096, 372, 1066), "5E7FC4", "F2F9FF", "8FD4FF", "shell", 9, 1.05f);
        }
    }
}
