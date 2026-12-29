using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 화산, 바람개비 언덕, 소라산에서 각져 보이던 모델을 매끈하게 다시 빚은 것
    static partial class BigMapBuilder
    {
        // ---------- 검은 유리 동굴 ----------

        static GameObject GlassMouth() => Kit.Model("Black Glass", kit =>
        {
            const float open = 200f;
            float Turn(float u) => Mathf.Lerp(-(open - 180f) / 2f, 180f + (open - 180f) / 2f, u) * Mathf.Deg2Rad;
            // 깎여 나간 유리 결
            float Cut(float a, float z, float size) => size * (Mathf.Abs(Mathf.PerlinNoise(a * 2.6f + 5f, z * 0.55f + 9f) - 0.5f) * 2.2f + Mathf.Abs(Mathf.PerlinNoise(a * 6f + 1f, z * 1.4f + 3f) - 0.5f));
            Color ink = Kit.Hex("140E22"), violet = Kit.Hex("5B4794"), pale = Kit.Hex("A78BFF");
            // 안쪽 굴
            kit.Use("gem#2A1B55").Surface(56, 30, (u, v) =>
            {
                float a = Turn(u), z = Mathf.Lerp(2.4f, -5.3f, v), k = Mathf.Pow(v, 0.8f), c = Cut(a, z, 0.62f);
                return V(Mathf.Cos(a) * (Mathf.Lerp(3.7f, 2.3f, k) - c), Mathf.Sin(a) * (Mathf.Lerp(6.3f, 4.2f, k) - c) - 0.1f, z);
            }, (u, v) => Color.Lerp(Color.Lerp(ink, violet, Cut(Turn(u), Mathf.Lerp(2.4f, -5.3f, v), 1.4f)), pale, Mathf.Clamp01(v - 0.72f) * 0.9f), false, false, 1);
            kit.Tint("1B1430").Extrude(V(0, -0.5f, -5.6f), Kit.ArchLine(5.2f, 5.2f, 22), 0.32f, default, 0.05f);
            // 바깥 테두리: 산비탈 속으로 파묻힌다
            Vector3 Hull(float u, float v)
            {
                float a = Turn(u), c = Cut(a, v * 6f, 1.1f * Mathf.Clamp01(v * 5f));
                return V(Mathf.Cos(a) * (3.7f + v * 5.4f - c), Mathf.Sin(a) * (6.3f + v * 3.4f - c) - 0.1f, 2.4f + 0.9f * Mathf.Sin(Mathf.Min(1f, v * 1.6f) * Mathf.PI) - Mathf.Pow(v, 1.3f) * 8.4f);
            }
            kit.Surface(60, 22, Hull, (u, v) => Color.Lerp(ink, violet, Mathf.Clamp01(0.15f + Cut(Turn(u), v * 6f, 0.9f))), false, false, -1);
            // 입구를 왕관처럼 두른 수정
            var random = new System.Random(5);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            string[] tips = { "9A86DC", "BBA8F4", "7A66B8", "E0D4FF", "8C78C8" };
            foreach (var (count, v, tall, fat, lean) in new[] { (15, 0.1f, 3.2f, 0.52f, 0.5f), (13, 0.3f, 5.2f, 0.86f, 0.16f), (12, 0.56f, 6.6f, 1.08f, -0.1f) })
                for (int i = 0; i < count; i++)
                {
                    float u = (i + 0.5f + R(-0.22f, 0.22f)) / count, a = Turn(u);
                    var way = V(Mathf.Cos(a) + R(-0.12f, 0.12f), Mathf.Sin(a) * 1.15f + 0.12f, lean + R(-0.16f, 0.2f)).normalized;
                    float h = tall * R(0.68f, 1.15f), r = fat * R(0.75f, 1.15f);
                    bool lit = (i * 3 + count) % 5 == 0;
                    kit.Use(lit ? "gem#8A5CFF" : i % 2 == 0 ? "gem#160E2E" : "gem#2A1B55").Crystal(Hull(u, v) - way * h * 0.24f, r, h * 1.24f, lit ? "4A34A0" : i % 3 == 0 ? "1C152B" : "120C1E", lit ? "EFE6FF" : tips[(i * 2 + count) % 5], i + count * 3, KitShapes.Lean(way, i * 40f), 5 + i % 2, R(0.52f, 0.74f));
                }
            // 양옆 땅에서 솟은 수정 무리
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 8; i++)
                {
                    float x = 6.2f + i * 1.15f + R(-0.3f, 0.3f), h = R(2.6f, 6f) * (1f - i * 0.055f);
                    kit.Use(i % 3 == 1 ? "gem#5A3FC0" : "gem#160E2E").Crystal(V(s * x, -1.9f, 3.6f - i * 0.95f + R(-0.7f, 0.7f)), R(0.55f, 1.05f), h + 1.6f, "120C1E", tips[(i + (s > 0 ? 2 : 0)) % 5], i + 90 * s, V(R(-4f, 16f), R(0f, 360f), -s * R(4f, 26f)), 6, R(0.55f, 0.75f));
                }
                // 안쪽 길을 비추는 작은 수정
                for (int i = 0; i < 6; i++)
                    kit.Use("gem#8A5CFF").Crystal(V(s * (2.75f - i * 0.17f), -0.35f, 1.7f - i * 1.15f), 0.2f + 0.05f * (i % 2), 1.35f - i * 0.05f + 0.3f * (i % 2), "7A52E6", "F2EAFF", i + 30, V(R(-8f, 8f), i * 50f, s * R(12f, 24f)), 6, 0.6f).Use("gem#2A1B55");
            }
        }, true, p => { Lamp(p, V(0, 2.8f, 2.2f), Big.Hex("A78BFF"), 16f, 13f); Lamp(p, V(0, 1.8f, -3.2f), Big.Hex("B79CFF"), 10f, 9f); Lamp(p, V(0, 6f, 7f), Big.Hex("8F7BE8"), 20f, 9f); Sparks(p, V(0, 2.6f, 0.6f), V(5f, 4f, 5f), Kit.Hex("D9CCFF"), 7f, 0.12f, 0.35f, 5f); });

        // ---------- 분화구 문기둥 ----------

        static void CraterPosts(Kit kit)
        {
            // 씬에 놓인 문은 재질 차례가 정해져 있다. 그 차례(돌, 바위, 불빛)를 지킨다
            foreach (string skin in new[] { "stone", "rock", "bright#FFC24A", "bright#FF7A2A" }) kit.Use(skin).Tint("2A2129").Ball(V(0, -4f, 0), 0.05f, 6, 4);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 7; i++) kit.Use("paint").Block(V(s * (4.4f - i * 0.12f), 0.35f + i * 1.15f, 0f), V(2.3f - i * 0.12f, 1.2f, 2.3f - i * 0.12f), i % 2 == 0 ? "4E404C" : "625059", i * 3 + s, V(0f, i * 4f * s, 0f), 0.3f, 0.06f);
                var horn = Smooth(new[] { V(s * 3.8f, 7.6f, 0f), V(s * 4.2f, 9.4f, 0f), V(s * 4f, 11.2f, 0f), V(s * 2.9f, 12.8f, 0f), V(s * 1.2f, 13.9f, 0f) }, 0.28f);
                kit.Tube(horn, q => Mathf.Lerp(0.92f, 0.05f, q) * (1f + 0.07f * Mathf.Sin(q * 70f) * (1f - q)), 22, (u, v) => Color.Lerp(Kit.Hex("2A2129"), Kit.Hex("8A6A62"), Mathf.Pow(v, 1.6f)) * (Mathf.Sin(v * 70f) > 0f ? 1f : 0.86f));
                kit.Use("bright#FF7A2A").Ring(V(s * 3.95f, 8.35f, 0f), 0.93f, 0.07f, V(0f, 0f, -s * 10f), 40, 8);
                Brazier(kit, V(s * 6.3f, 0f, 2.6f), 1.5f);
            }
        }

        // ---------- 얼음 봉우리 ----------

        static GameObject IcePeak(int k) => Kit.Model("Ice Peak " + k, kit =>
        {
            Color deep = Kit.Hex("5F86C4"), ice = Kit.Hex("A9C8EE"), snow = Kit.Hex("F7FBFF");
            void Peak(Vector3 at, float wide, float high, int seed, Vector2 lean, int around, int rows)
            {
                float turn = seed * 1.7f;
                // 능선: 아래로 갈수록 갈라져 깊어진다
                float Ridge(float a, float v)
                {
                    float x = a + 0.35f * Mathf.Sin(v * 5f + seed);
                    float big = Mathf.Abs(Mathf.Sin(x * 2.5f + turn)), small = Mathf.Abs(Mathf.Sin(x * 6.5f + turn * 2f + v * 3f));
                    return (big * 0.68f + small * 0.32f) * Mathf.Lerp(0.4f, 0.16f, v);
                }
                Vector3 At(float u, float v)
                {
                    float a = u * Mathf.PI * 2f, r = wide * (Mathf.Pow(1f - v, 0.92f) * (1.12f - Ridge(a, v)) + 0.012f);
                    var dir = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    r *= 1f + 0.12f * KitShapes.Bumps(dir * 2.4f + Vector3.up * (v * 7f + seed));
                    return at + dir * r + V(lean.x * v * v, v * high, lean.y * v * v);
                }
                kit.Use("gem#16324F").Surface(around, rows, At, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, cut = Ridge(a, v) / Mathf.Lerp(0.4f, 0.16f, v), n = KitShapes.Bumps(V(Mathf.Sin(a) * 3f, v * 11f + seed, Mathf.Cos(a) * 3f));
                    var tone = Color.Lerp(ice, deep, Mathf.Clamp01(cut * 1.3f - 0.25f + n * 0.5f));
                    return Color.Lerp(tone, snow, Mathf.Clamp01(((v - 0.34f) * 1.5f + 0.32f - cut * 0.75f + n * 0.9f) * 4f));
                }, true, false, 1);
            }
            Peak(V(0, -3f, 0), 12f, 32f, k * 7 + 2, new Vector2(1.4f - k, 0.8f), 84, 52);
            Peak(V(7.6f, -2.5f, 3.6f), 6.8f, 17f, k * 5 + 9, new Vector2(1.2f, 0.6f), 56, 30);
            Peak(V(-6.4f, -2.5f, 5.4f), 5.6f, 13f, k * 3 + 5, new Vector2(-1f, 0.8f), 52, 26);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 41f + k * 25f;
                kit.Use("gem#2F7FC4").Crystal(Quaternion.Euler(0, a, 0) * V(0, -1f, 11.6f + i % 3 * 1.3f), 0.55f + 0.14f * (i % 3), 3.2f + i % 3 * 1.2f, "5FA4E6", "F2FAFF", i + k * 11, V(14f * (i % 2 == 0 ? 1 : -1), a, 10 - i * 3), 6, 0.64f);
            }
        }, true);

        // ---------- 얼어붙은 탐험대 ----------

        static void FrozenShards(Kit kit, float radius, int count, int seed, float tall = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 360f / count + (i * seed * 17 % 23) - 11f, h = (0.7f + 0.5f * ((i * 5 + seed) % 4)) * tall;
                kit.Use("gem#2F7FC4").Crystal(Quaternion.Euler(0, a, 0) * V(0, -0.45f, radius + 0.1f * (i % 3)), 0.2f + 0.07f * ((i + seed) % 3), h + 0.45f, "6FB0EA", "F6FCFF", i * 3 + seed, V(10f + i % 3 * 7f, a, (i % 2 == 0 ? 1 : -1) * 7f), 6, 0.6f);
            }
        }

        static GameObject FrozenExplorer() => Kit.Model("Frozen Explorer", kit =>
        {
            Color coat = Kit.Hex("D2683A"), coatDark = Kit.Hex("A94A2C"), fur = Kit.Hex("FFF6E6"), skin = Kit.Hex("F2C9A8"), snow = Kit.Hex("F7FBFF");
            void Fluff(Vector3 at, float r, float thick, Vector3 euler = default) { var q = Quaternion.Euler(euler); kit.Use("paint").Surface(44, 10, (u, v) => { float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f, t = thick * (1f + 0.22f * Mathf.Sin(u * 90f) * Mathf.Cos(b * 3f)); return at + q * V(Mathf.Cos(a) * (r + Mathf.Cos(b) * t), Mathf.Sin(b) * t, Mathf.Sin(a) * (r + Mathf.Cos(b) * t)); }, (u, v) => fur * (0.94f + 0.06f * Mathf.Sin(u * 90f)), true, true); }
            foreach (int s in new[] { -1, 1 })
            {
                // 장화와 바지
                kit.Use("paint").Tint("4F6A8C").Tube(new[] { V(0.17f * s, 0.7f, 0), V(0.18f * s, 0.34f, 0) }, q => 0.15f, 16);
                kit.Tint("6B4632").Tube(new[] { V(0.18f * s, 0.42f, 0), V(0.18f * s, 0.12f, 0) }, q => 0.165f, 18).Ball(V(0.19f * s, 0.09f, 0.09f), V(0.17f, 0.12f, 0.25f), default, 20, 12).Tint("3E2A20").Ball(V(0.19f * s, 0.015f, 0.09f), V(0.18f, 0.05f, 0.27f), default, 20, 8);
                Fluff(V(0.18f * s, 0.43f, 0), 0.155f, 0.05f);
            }
            // 누빈 외투
            kit.Use("paint").Surface(40, 30, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.47f, 0.27f, Mathf.Pow(v, 1.25f)) * (1f + 0.045f * Mathf.Abs(Mathf.Sin(v * Mathf.PI * 6f)));
                return V(Mathf.Sin(a) * r, 0.52f + v * 0.82f, Mathf.Cos(a) * r * 0.9f);
            }, (u, v) => Color.Lerp(coatDark, coat, Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 6f)), 0.5f)), true, false, 1);
            Fluff(V(0, 0.53f, 0), 0.44f, 0.065f);
            kit.Tint("5A3A28").Ring(V(0, 0.86f, 0), 0.4f, 0.045f, default, 40, 8, 1.4f).Tint("F2C14E").Ring(V(0, 0.86f, 0.4f), 0.075f, 0.018f, V(90, 0, 0), 20, 6);
            for (int i = 0; i < 3; i++) kit.Tint("F2C14E").Ball(V(0, 1f + i * 0.12f, 0.355f - i * 0.028f), V(0.03f, 0.03f, 0.018f), default, 12, 8);
            // 몸을 감싸안은 팔
            foreach (int s in new[] { -1, 1 })
            {
                var arm = Smooth(new[] { V(0.27f * s, 1.24f, -0.02f), V(0.45f * s, 1.05f, 0.06f), V(0.42f * s, 0.93f, 0.26f), V(0.12f * s, 1f + 0.05f * s, 0.42f) }, 0.05f);
                kit.Use("paint").Tube(arm, q => 0.115f + 0.012f * Mathf.Abs(Mathf.Sin(q * 16f)), 16, (u, v) => Color.Lerp(coatDark, coat, 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(v * 16f))));
                kit.Tint("3F7F86").Ball(V(0.03f * s, 1.015f + 0.055f * s, 0.45f), V(0.12f, 0.1f, 0.085f), V(0, 0, 20f * s), 18, 12).Ball(V(0.07f * s, 1.1f + 0.05f * s, 0.45f), V(0.045f, 0.07f, 0.045f), V(0, 0, -30f * s), 12, 8);
            }
            // 목도리
            kit.Tint("4FBFC4").Ring(V(0, 1.38f, 0.01f), 0.21f, 0.085f, V(6f, 0, 0), 36, 12);
            foreach (int f in new[] { 1, -1 }) kit.Surface(8, 14, (u, v) => V(-0.2f + u * 0.17f - v * 0.1f, 1.36f - v * 0.42f, 0.24f + 0.09f * Mathf.Sin(v * 3f) + 0.012f * f), (u, v) => Kit.Hex(Mathf.FloorToInt(v * 6.99f) % 2 == 0 ? "4FBFC4" : "FFF6E6"), false, false, f);
            // 머리: 눈을 꼭 감고 떤다
            kit.Tint("F2C9A8").Ball(V(0, 1.71f, 0.01f), V(0.34f, 0.31f, 0.31f), default, 32, 20).Ball(V(0, 1.68f, 0.33f), V(0.035f, 0.03f, 0.035f), default, 12, 8);
            kit.Tint("6B4632").Surface(30, 16, (u, v) => { float a = Mathf.Lerp(62f, 298f, u) * Mathf.Deg2Rad, b = Mathf.Lerp(-0.62f, 1.3f, v), r = 1.07f + 0.025f * Mathf.Sin(u * 80f); return V(Mathf.Sin(a) * Mathf.Cos(b) * 0.34f * r, 1.71f + Mathf.Sin(b) * 0.31f * r, 0.01f + Mathf.Cos(a) * Mathf.Cos(b) * 0.31f * r); }, null, false, false, 1);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint("3A2620").Tube(Enumerable.Range(0, 9).Select(i => { float t = i / 8f - 0.5f; return V(0.125f * s + t * 0.12f, 1.715f - 0.03f * (1f - 4f * t * t), 0.299f - 0.05f * Mathf.Abs(t + 0.5f * s)); }).ToArray(), q => 0.013f, 7);
                kit.Tint("F2A08C").Ball(V(0.2f * s, 1.625f, 0.25f), V(0.05f, 0.03f, 0.02f), V(0, 35f * s, 0), 14, 8);
            }
            kit.Tint("8A4A40").Tube(Enumerable.Range(0, 13).Select(i => { float t = i / 12f - 0.5f; return V(t * 0.13f, 1.585f + 0.012f * Mathf.Sin(t * 26f), 0.292f); }).ToArray(), q => 0.011f, 6);
            // 챙이 말린 모자와 고글
            kit.Use("paint").Surface(56, 14, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, side = Mathf.Abs(Mathf.Sin(a)), r = Mathf.Lerp(0.28f, 0.62f, Mathf.Min(v * 2f, 1f)) - Mathf.Max(0f, v - 0.5f) * 0.68f, top = v < 0.5f ? 0.02f : 0f;
                return V(Mathf.Sin(a) * r, 1.86f + top + 0.17f * Mathf.Pow(side, 2f) * Mathf.Pow(r / 0.62f, 2f) - 0.04f * (1f - side) * r, Mathf.Cos(a) * r);
            }, (u, v) => Kit.Hex(v < 0.5f ? "8A5E3E" : "6E4830"), true, false, 0);
            kit.Tint("8A5E3E").Lathe(V(0, 1.86f, 0), 36, new[] { Kit.P(0.31f, 0), Kit.P(0.3f, 0.12f), Kit.P(0.27f, 0.24f), Kit.P(0.22f, 0.29f), Kit.P(0.12f, 0.27f), Kit.P(0, 0.24f) }, null, default, 80f).Tint("3E2A20").Ring(V(0, 1.91f, 0), 0.3f, 0.03f, default, 40, 8, 1.5f);
            foreach (int s in new[] { -1, 1 }) kit.Tint("F2C14E").Ring(V(0.11f * s, 1.97f, 0.29f), 0.085f, 0.022f, V(80f, 8f * s, 0), 24, 8).Use("gem#2F7FC4").Tint("9FD4F6").Ball(V(0.11f * s, 1.97f, 0.285f), V(0.075f, 0.075f, 0.03f), V(-10f, 8f * s, 0), 18, 10).Use("paint");
            // 배낭과 침낭
            kit.Block(V(0, 1.04f, -0.42f), V(0.56f, 0.62f, 0.3f), "4F8A5A", 4, default, 0.4f, 0.02f).Block(V(0, 0.94f, -0.6f), V(0.36f, 0.3f, 0.12f), "3F7449", 6, default, 0.4f, 0.02f);
            kit.Tint("C79A68").Tube(new[] { V(-0.36f, 1.44f, -0.42f), V(0.36f, 1.44f, -0.42f) }, q => 0.13f, 24);
            foreach (int s in new[] { -1, 1 }) kit.Tint("5A3A28").Ring(V(0.2f * s, 1.44f, -0.42f), 0.135f, 0.018f, V(0, 0, 90f), 26, 6).Tube(Smooth(new[] { V(0.2f * s, 1.3f, -0.3f), V(0.22f * s, 1.36f, -0.05f), V(0.23f * s, 1.2f, 0.26f), V(0.27f * s, 0.95f, 0.2f), V(0.24f * s, 0.8f, -0.25f) }, 0.06f), q => 0.028f, 8);
            // 쌓인 눈
            kit.Tint("F7FBFF").Ball(V(0.03f, 2.13f, -0.02f), V(0.2f, 0.07f, 0.19f), default, 22, 10).Ball(V(0.38f, 1.97f, 0.05f), V(0.15f, 0.045f, 0.2f), V(0, 0, 16f), 18, 8).Ball(V(0, 1.58f, -0.43f), V(0.3f, 0.06f, 0.11f), default, 20, 8);
            foreach (int s in new[] { -1, 1 }) kit.Ball(V(0.3f * s, 1.33f, -0.02f), V(0.11f, 0.045f, 0.12f), V(0, 0, -24f * s), 16, 8);
            // 몸을 가둔 얼음과 둘레의 눈
            kit.Use("glass").Crystal(V(0, -0.4f, 0), 1.12f, 3.6f, "FFFFFF", "FFFFFF", 4, default, 8, 0.72f).Crystal(V(0.75f, -0.4f, -0.5f), 0.55f, 2.3f, "FFFFFF", "FFFFFF", 9, V(-6f, 0, -10f), 6, 0.66f);
            kit.Use("paint").Surface(48, 10, (u, v) => { float a = u * Mathf.PI * 2f, r = v * 1.75f * (1f + 0.09f * Mathf.Sin(a * 3f)); return V(Mathf.Sin(a) * r, 0.16f * Mathf.Cos(v * Mathf.PI * 0.5f) * (1f + 0.3f * Mathf.Sin(a * 5f) * v) - 0.02f - v * v * 0.12f, Mathf.Cos(a) * r); }, (u, v) => snow, true, false, 1);
            FrozenShards(kit, 1.2f, 11, 3);
        }, true);
    }
}
