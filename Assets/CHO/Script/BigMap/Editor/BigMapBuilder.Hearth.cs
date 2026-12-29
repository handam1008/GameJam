using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using M = TinyWorld.PlaceholderModels;

namespace TinyWorld
{
    // 화덕마을: 화산 기슭의 대장장이 마을. 원형 광장을 용암 고리가 두르고, 북쪽은 두 단으로 올라간다
    static partial class BigMapBuilder
    {
        // ---------- 집을 이루는 부분 ----------

        // 여러 장씩 겹친 기와 지붕. 용마루는 x 방향이고 처마 끝이 살짝 들린다
        static void TileRoof(Kit kit, Vector3 at, float length, float depth, float rise, string tone, int seed, string trim = "3A2E38", int courses = 6)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Vector3 On(float u, float v, float s, float lift) => at + V(u * length / 2f, rise * Mathf.Pow(v, 1.22f) + 0.16f * (1f - v) * (1f - v) - 0.10f * rise * 0.3f * (1f - u * u) * v + lift, s * depth / 2f * (1f - v));
            int across = Mathf.Max(3, Mathf.RoundToInt(length / 1.5f));
            foreach (int s in new[] { -1, 1 })
                for (int k = 0; k < courses; k++)
                    for (int i = 0; i < across; i++)
                    {
                        float shift = k % 2 == 0 ? 0f : 0.5f, a = Mathf.Max(0f, (i + shift - 0.5f * (k % 2)) / across), b = (i + 1f) / across;
                        float u0 = a * 2f - 1f, u1 = b * 2f - 1f, v0 = (float)k / courses - (k == 0 ? 0f : 0.05f), v1 = (k + 1f) / courses, low = 0.10f + R(0f, 0.05f);
                        kit.Use("wood").Tint(tone, R(0.84f, 1.12f) * (k == 0 ? 0.92f : 1f)).Slab(On(u0 + 0.008f, v0, s, low), On(u1 - 0.008f, v0, s, low), On(u1 - 0.008f, v1, s, 0.03f), On(u0 + 0.008f, v1, s, 0.03f), 0.13f, 0.03f);
                    }
            // 용마루, 박공널, 끝장식
            for (int i = 0; i < across + 1; i++) { float u = (i + 0.5f) / (across + 1) * 2f - 1f; kit.Use("wood").Tint(trim, i % 2 == 0 ? 1.15f : 0.9f).Box(On(u, 1f, 1, 0.12f), V(length / (across + 1) * 1.02f, 0.3f, 0.46f), default, 0.08f); }
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++) kit.Use("wood").Tint(trim).Beam(On(e * 0.995f, k / 3f, s, -0.06f), On(e * 0.995f, (k + 1) / 3f, s, -0.06f), 0.16f, 0.34f, 0.04f);
                kit.Tube(new[] { On(e, 1f, 1, 0.1f), On(e, 1f, 1, 0.42f) + V(e * 0.2f, 0, 0), On(e, 1f, 1, 0.9f) + V(e * 0.16f, 0, 0), On(e, 1f, 1, 1.12f) - V(e * 0.12f, 0, 0) }, q => Mathf.Lerp(0.15f, 0.03f, q), 7);
            }
        }

        // 지붕 옆면의 세모 벽
        static void GableEnd(Kit kit, Vector3 at, float half, float width, float rise, string wall, string beam)
        {
            foreach (int e in new[] { -1, 1 })
            {
                kit.Use("paint").Tint(wall).Extrude(at + V(e * (half - 0.22f), 0f, 0f), new[] { new Vector2(-width / 2f, 0f), new Vector2(width / 2f, 0f), new Vector2(0f, rise * 0.93f) }, 0.22f, V(0f, 90f * e, 0f), 0.01f, true);
                kit.Use("wood").Tint(beam).Box(at + V(e * (half + 0.03f), 0.12f, 0f), V(0.16f, 0.26f, width * 0.98f), default, 0.03f).Box(at + V(e * (half + 0.03f), rise * 0.42f, 0f), V(0.14f, rise * 0.84f, 0.2f), default, 0.03f);
                foreach (int s in new[] { -1, 1 }) kit.Beam(at + V(e * (half + 0.03f), 0.2f, s * width * 0.3f), at + V(e * (half + 0.03f), rise * 0.5f, s * 0.08f), 0.13f, 0.17f, 0.03f);
            }
        }

        // 돌벽: 튀어나온 벽돌과 모서리 돌. open(면 번호, 옆 위치, 높이)이 참인 자리는 비운다
        static void Masonry(Kit kit, float y0, float w, float h, float d, int seed, Func<int, float, float, bool> open = null, string body = "5E5059", string[] bricks = null, float density = 0.42f, string corner = null)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            bricks = bricks ?? new[] { "77676F", "54474F", "6A5B63", "887680" };
            kit.Use("stone").Tint(body).Box(V(0f, y0 + h / 2f, 0f), V(w, h, d), default, 0.05f);
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? w : d, deep = (side % 2 == 0 ? d : w) / 2f;
                int f = side;
                kit.Within(Vector3.zero, side * 90f, () =>
                {
                    int rows = Mathf.Max(1, Mathf.FloorToInt(h / 0.46f));
                    for (int r = 0; r < rows; r++)
                        for (float x = -wide / 2f + 0.8f + (r % 2) * 0.42f; x < wide / 2f - 0.6f; x += 0.88f)
                        {
                            float y = (r + 0.5f) * h / rows;
                            if (random.NextDouble() > density || open != null && open(f, x, y0 + y)) continue;
                            kit.Use("stone").Tint(bricks[random.Next(bricks.Length)]).Box(V(x, y0 + y, deep + 0.01f), V(R(0.66f, 0.84f), R(0.33f, 0.4f), 0.14f), V(0f, 0f, R(-2f, 2f)), 0.035f);
                        }
                });
            }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                for (int i = 0; i * 0.5f < h - 0.1f; i++)
                {
                    float a = i % 2 == 0 ? 0.8f : 0.52f, b = i % 2 == 0 ? 0.52f : 0.8f;
                    kit.Use("stone").Tint(corner ?? (i % 2 == 0 ? "433741" : "4E414B"), i % 2 == 0 ? 0.94f : 1.04f).Box(V(x * (w / 2f - a / 2f + 0.09f), y0 + 0.25f + i * 0.5f, z * (d / 2f - b / 2f + 0.09f)), V(a, 0.46f, b), default, 0.045f);
                }
        }

        // 회벽과 나무 뼈대
        static void Timbered(Kit kit, float y0, float w, float h, float d, string wall, string beam, int seed)
        {
            kit.Use("paint").Tint(wall).Box(V(0f, y0 + h / 2f, 0f), V(w, h, d), default, 0.04f);
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? w : d, deep = (side % 2 == 0 ? d : w) / 2f + 0.02f;
                kit.Within(V(0f, y0, 0f), side * 90f, () =>
                {
                    kit.Use("wood").Tint(beam).Box(V(0f, 0.14f, deep), V(wide + 0.2f, 0.28f, 0.2f), default, 0.03f).Box(V(0f, h - 0.13f, deep), V(wide + 0.2f, 0.26f, 0.2f), default, 0.03f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        kit.Box(V(s * (wide / 2f - 0.02f), h / 2f, deep), V(0.28f, h, 0.22f), default, 0.03f);
                        kit.Box(V(s * wide * 0.27f, h / 2f, deep), V(0.18f, h - 0.3f, 0.16f), default, 0.03f);
                        kit.Beam(V(s * (wide / 2f - 0.16f), 0.3f, deep), V(s * wide * 0.29f, h - 0.3f, deep), 0.12f, 0.17f, 0.03f);
                    }
                });
            }
            // 아래층 위로 내민 도리 끝
            int n = Mathf.Max(3, Mathf.RoundToInt(w / 1.1f));
            for (int i = 0; i < n; i++) foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(beam, 0.86f).Box(V(Mathf.Lerp(-w / 2f + 0.3f, w / 2f - 0.3f, i / (n - 1f)), y0 - 0.12f, s * (d / 2f - 0.02f)), V(0.22f, 0.24f, 0.5f), default, 0.03f);
        }

        // 네모 창: 창살, 덧문, 창턱 화분
        static void Pane(Kit kit, Vector3 at, float w, float h, float yaw, string frame = "3A2A2E", string shutter = null, bool box = false, int seed = 1, string glow = "FFB84A") => kit.Within(at, yaw, () =>
        {
            kit.Use("glow#" + glow).Box(V(0f, 0f, 0.02f), V(w, h, 0.08f), default, 0.01f);
            kit.Use("wood").Tint(frame);
            foreach (int s in new[] { -1, 1 }) { kit.Box(V(s * (w / 2f + 0.06f), 0f, 0.07f), V(0.15f, h + 0.26f, 0.2f), default, 0.03f); kit.Box(V(0f, s * (h / 2f + 0.06f), 0.07f), V(w + 0.26f, 0.15f, 0.2f), default, 0.03f); }
            kit.Box(V(0f, 0f, 0.07f), V(0.07f, h, 0.09f), default, 0.015f).Box(V(0f, h * 0.12f, 0.07f), V(w, 0.07f, 0.09f), default, 0.015f).Box(V(0f, -h / 2f - 0.15f, 0.16f), V(w + 0.5f, 0.12f, 0.4f), default, 0.03f);
            if (shutter != null)
                foreach (int s in new[] { -1, 1 }) kit.Within(V(s * (w / 2f + 0.14f), 0f, 0.1f), s * 16f, () =>
                {
                    kit.Use("wood").Tint(shutter).Box(V(s * w * 0.27f, 0f, 0.03f), V(w * 0.52f, h + 0.12f, 0.08f), default, 0.02f).Tint(shutter, 0.72f);
                    foreach (int e in new[] { -1, 1 }) kit.Box(V(s * w * 0.27f, e * h * 0.3f, 0.08f), V(w * 0.48f, 0.1f, 0.05f), default, 0.02f);
                });
            if (!box) return;
            var random = new System.Random(seed);
            kit.Use("wood").Tint("5A3D33").Box(V(0f, -h / 2f - 0.34f, 0.3f), V(w + 0.3f, 0.3f, 0.34f), default, 0.04f);
            for (int i = 0; i < 6; i++) { float x = Mathf.Lerp(-w / 2f, w / 2f, i / 5f); kit.Use("paint").Tint(i % 2 == 0 ? "6D7A3C" : "58692F").Ball(V(x, -h / 2f - 0.14f, 0.32f), V(0.17f, 0.15f, 0.17f), default, 7, 5).Tint(i % 3 == 0 ? "FFC24A" : i % 3 == 1 ? "FF7A3C" : "E8503C").Ball(V(x + 0.05f, -h / 2f - 0.02f + 0.06f * (float)random.NextDouble(), 0.38f), 0.085f, 6, 4); }
        });

        static void Chimney(Kit kit, Vector3 at, float height, float size, bool hot = true)
        {
            kit.Use("stone").Tint("5A4C55").Box(at + V(0f, height / 2f, 0f), V(size, height, size), default, 0.06f, 0.9f);
            for (int i = 0; i < Mathf.FloorToInt(height / 0.62f); i++) kit.Tint(i % 2 == 0 ? "6E5E67" : "493D46").Box(at + V((i % 2 - 0.5f) * 0.1f, 0.35f + i * 0.62f, (i % 3 - 1f) * 0.05f), V(size * (0.99f - i * 0.62f / height * 0.09f) + 0.06f, 0.34f, size * (0.99f - i * 0.62f / height * 0.09f) + 0.06f), default, 0.05f);
            kit.Tint("382D36").Box(at + V(0f, height + 0.08f, 0f), V(size * 1.22f, 0.34f, size * 1.22f), default, 0.06f);
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("A5583A").Lathe(at + V(s * size * 0.24f, height + 0.2f, 0f), 9, new[] { Kit.P(0f, 0f), Kit.P(size * 0.2f, 0f), Kit.P(size * 0.15f, 0.62f), Kit.P(size * 0.19f, 0.7f), Kit.P(size * 0.1f, 0.7f), Kit.P(0f, 0.6f) });
            if (hot) foreach (int s in new[] { -1, 1 }) kit.Use("bright#FF7A2A").Drum(at + V(s * size * 0.24f, height + 0.84f, 0f), size * 0.12f, 0.06f, 8, 0.01f);
        }

        static void HangLamp(Kit kit, Vector3 at, float yaw = 0f, float size = 1f) => kit.Within(at, yaw, () =>
        {
            kit.Use("paint").Tint("2E252C").Rod(V(0f, 0f, 0f), V(0f, 0.06f, 0.62f * size), 0.045f, 0.04f, 6).Rod(V(0f, -0.4f, 0f), V(0f, 0.02f, 0.4f * size), 0.03f, 0.03f, 5).Rod(V(0f, 0.04f, 0.58f * size), V(0f, -0.16f, 0.58f * size), 0.02f, 0.02f, 5);
            kit.Lathe(V(0f, -0.24f, 0.58f * size), 8, new[] { Kit.P(0.22f * size, 0f), Kit.P(0.05f, 0.2f * size), Kit.P(0f, 0.22f * size) }).Drum(V(0f, -0.62f * size - 0.1f, 0.58f * size), 0.15f * size, 0.06f, 8, 0.01f);
            kit.Use("bright#FFA63A").Drum(V(0f, -0.56f * size - 0.1f, 0.58f * size), 0.125f * size, 0.34f * size, 8, 0.02f);
        });

        sealed class House
        {
            public float w = 6f, d = 5.2f, stone = 2.7f, timber = 2.3f, jut = 0.35f, door = 1.25f;
            public string roof = "C4552F", wall = "E3C79E", beam = "4A3230", shutter = "9A3F33", trim = "3A2E38";
            public string body = "5E5059", corner, foot = "3B313A";
            public string[] bricks;
            public bool turned, dormer, porch, flowers = true;
            public int chimney = 1, courses = 6, seed = 1;
        }

        // 화덕마을 살림집: 돌로 쌓은 아래층, 나무 뼈대에 회벽을 바른 위층, 구릿빛 기와
        static GameObject EmberHouse(string name, House h, Action<Kit> extra = null, Action<Transform> more = null) => Kit.Model(name, kit =>
        {
            float front = h.d / 2f, tall = h.door * 1.75f, top = h.stone + h.timber, W = h.w + (h.timber > 0f ? h.jut * 2f : 0f), D = h.d + (h.timber > 0f ? h.jut * 2f : 0f);
            float ridge = (h.turned ? W : D) * 0.5f * 1.12f + 0.4f;
            kit.Use("stone").Tint(h.foot).Box(V(0f, -0.7f, 0f), V(h.w + 0.7f, 1.9f, h.d + 0.7f), default, 0.1f);
            bool Open(int side, float x, float y) => side == 0 && Mathf.Abs(x) < h.door * 0.5f + 0.6f && y < tall + 0.6f || side == 0 && Mathf.Abs(Mathf.Abs(x) - h.w * 0.33f) < 0.8f && Mathf.Abs(y - 1.65f) < 0.8f || side != 0 && Mathf.Abs(x) < 0.85f && Mathf.Abs(y - 1.65f) < 0.8f;
            Masonry(kit, 0.1f, h.w, h.stone, h.d, h.seed, Open, h.body, h.bricks, 0.42f, h.corner);
            if (h.timber > 0f)
            {
                kit.Within(V(0f, h.stone + 0.1f, 0f), 0f, () => Timbered(kit, 0f, W, h.timber, D, h.wall, h.beam, h.seed));
                float y = h.stone + 0.1f + h.timber * 0.52f;
                int n = h.w > 6.8f ? 3 : 2;
                for (int i = 0; i < n; i++) { float x = n == 2 ? (i - 0.5f) * W * 0.0f + (i == 0 ? -1 : 1) * W * 0.135f * 1.02f : (i - 1) * W * 0.27f; if (n == 2 && i == 1) break; Pane(kit, V(n == 2 ? 0f : (i == 1 ? 0f : x * 1.42f), y, D / 2f + 0.06f), n == 2 ? W * 0.36f : W * 0.17f, h.timber * 0.5f, 0f, h.trim, n == 2 ? h.shutter : null, h.flowers, h.seed + i); }
                Pane(kit, V(0f, y, -D / 2f - 0.06f), W * 0.3f, h.timber * 0.46f, 180f, h.trim, h.shutter);
                foreach (int s in new[] { -1, 1 }) Pane(kit, V(s * (W / 2f + 0.06f), y, 0f), D * 0.3f, h.timber * 0.46f, 90f * s, h.trim, null);
            }
            kit.Within(V(0f, top + 0.1f, 0f), h.turned ? 90f : 0f, () =>
            {
                float along = h.turned ? D : W, deep = h.turned ? W : D;
                TileRoof(kit, V(0f, -0.28f, 0f), along + 1.3f, deep + 1.5f, ridge + 0.36f, h.roof, h.seed + 5, h.trim, h.courses);
                GableEnd(kit, V(0f, 0f, 0f), along / 2f, deep, ridge, h.timber > 0f || h.bricks != null ? h.wall : "6A5B63", h.beam);
                if (h.dormer)
                    foreach (int s in new[] { 1 }) kit.Within(V(along * -0.18f, ridge * 0.34f, s * deep * 0.24f), 0f, () =>
                    {
                        kit.Use("paint").Tint(h.wall).Box(V(0f, 0.55f, 0.2f), V(1.5f, 1.3f, 1.7f), default, 0.04f);
                        Pane(kit, V(0f, 0.55f, 1.08f), 0.8f, 0.8f, 0f, h.trim);
                        kit.Within(V(0f, 1.12f, 0.2f), 90f, () => TileRoof(kit, V(-0.1f, 0f, 0f), 2.4f, 2.3f, 0.95f, h.roof, h.seed + 9, h.trim, 3));
                    });
            });
            // 문, 계단, 문등
            Door(kit, V(0f, 0.16f, front + 0.03f), h.door, tall, "7A3A2A", "2E2229");
            kit.Use("stone").Tint("8B7A80").Box(V(0f, -0.08f, front + 0.7f), V(h.door * 1.8f, 0.4f, 0.9f), default, 0.06f).Tint("75666D").Box(V(0f, -0.24f, front + 1.35f), V(h.door * 2.2f, 0.4f, 0.8f), default, 0.06f);
            HangLamp(kit, V(h.door * 0.5f + 0.62f, tall + 0.35f, front + 0.02f), 0f, 1.05f);
            foreach (int s in new[] { -1, 1 }) Pane(kit, V(s * h.w * 0.33f, 1.65f, front + 0.05f), 0.86f, 1f, 0f, h.trim, h.w > 5.6f ? h.shutter : null, false);
            foreach (int s in new[] { -1, 1 }) Pane(kit, V(s * (h.w / 2f + 0.05f), 1.65f, 0f), 0.86f, 1f, 90f * s, h.trim);
            if (h.porch)
            {
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(h.beam).Box(V(s * (h.door * 0.5f + 0.75f), 1.35f, front + 1.5f), V(0.2f, 2.8f, 0.2f), default, 0.03f);
                kit.Within(V(0f, tall + 0.62f, front + 0.85f), 90f, () => TileRoof(kit, V(-0.1f, 0f, 0f), 2.4f, h.door + 2.6f, 0.95f, h.roof, h.seed + 13, h.trim, 3));
            }
            if (h.chimney != 0) Chimney(kit, V(h.chimney * W * 0.28f, top - 0.2f, -D * 0.2f), ridge + 1.5f, 1f);
            extra?.Invoke(kit);
        }, true, more);

        // ---------- 화덕마을의 물건 ----------

        // 병 모양 벽돌 가마
        static GameObject Kiln(string name, float size, int seed, bool smoke) => Kit.Model(name, kit => kit.Within(Vector3.zero, Vector3.zero, Vector3.one * size, () =>
        {
            var random = new System.Random(seed);
            kit.Use("stone").Tint("3B313A").Drum(V(0f, -0.9f, 0f), 3.7f, 1.2f, 26, 0.1f);
            var shape = new[] { Kit.P(3.1f, 0.2f), Kit.P(3.25f, 1.4f), Kit.P(3.2f, 2.8f), Kit.P(2.8f, 4.3f), Kit.P(2.1f, 5.8f), Kit.P(1.45f, 7.2f), Kit.P(1.12f, 8.6f), Kit.P(1.05f, 9.7f), Kit.P(1.3f, 10f), Kit.P(1.3f, 10.35f), Kit.P(0.85f, 10.4f), Kit.P(0.8f, 9.9f) };
            float At(float y) { for (int i = 1; i < shape.Length - 3; i++) if (y <= shape[i].y) return Mathf.Lerp(shape[i - 1].x, shape[i].x, (y - shape[i - 1].y) / (shape[i].y - shape[i - 1].y)); return 1.05f; }
            kit.Use("stone").Tint("8A4C3A").Lathe(Vector3.zero, 26, shape, null, default, 40f);
            // 줄눈처럼 어긋난 벽돌
            for (float y = 0.5f; y < 9.5f; y += 0.42f)
            {
                float r = At(y), lean = Mathf.Atan2(At(y + 0.3f) - At(y - 0.3f), 0.6f) * Mathf.Rad2Deg;
                int n = Mathf.RoundToInt(r * 6.283f / 0.92f);
                for (int i = 0; i < n; i++)
                {
                    if (random.NextDouble() > 0.38) continue;
                    float a = (i + (Mathf.RoundToInt(y / 0.42f) % 2) * 0.5f) * 360f / n;
                    if (y < 2.9f && Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 26f) continue;
                    kit.Tint(new[] { "A65E45", "6F3B30", "B87052", "7E4637" }[random.Next(4)]).Box(Quaternion.Euler(0f, a, 0f) * V(0f, 0f, r + 0.02f) + V(0f, y, 0f), V(0.78f, 0.32f, 0.16f), V(lean, a, 0f), 0.04f);
                }
            }
            foreach (float y in new[] { 3.1f, 5.1f, 7.6f }) kit.Use("paint").Tint("3A2F36").Ring(V(0f, y, 0f), At(y) + 0.05f, 0.09f, default, 28, 6, 1.6f);
            kit.Use("stone").Tint("3B313A").Extrude(V(0f, 0.1f, 2.7f), Kit.ArchLine(2.5f, 2.7f), 0.75f, default, 0.1f);
            kit.Use("bright#FF7A2A").Extrude(V(0f, 0.2f, 3.4f), Kit.ArchLine(1.7f, 2.1f), 0.1f, default, 0.02f).Use("bright#FFC857").Extrude(V(0f, 0.2f, 3.48f), Kit.ArchLine(1f, 1.3f), 0.06f, default, 0.02f);
            for (int i = 0; i < 5; i++) kit.Use("paint").Tint("2E252C").Rod(V(-0.7f + i * 0.35f, 0.2f, 3.6f), V(-0.7f + i * 0.35f, 1.9f - Mathf.Abs(i - 2) * 0.2f, 3.6f), 0.045f, 0.045f, 5);
            for (int i = 0; i < 9; i++) kit.Use("wood").Tint(i % 2 == 0 ? "7A5238" : "926748").Rod(V(3f + (i % 3) * 0.02f, 0.1f + (i / 3) * 0.3f, 1.8f + (i % 3) * 0.32f + (i / 3) * 0.16f), V(4.5f, 0.1f + (i / 3) * 0.3f, 1.8f + (i % 3) * 0.32f + (i / 3) * 0.16f), 0.15f, 0.15f, 7);
        }), true, p =>
        {
            if (!smoke) return;
            Smoke(p, V(0f, 11.2f * size, 0f), 3.4f, Kit.Hex("8D7F88").Alpha(0.42f), 2f, 2f, V(0.8f, 0.4f, 0.8f), 7f);
            Lamp(p, V(0f, 1.6f, 4.6f * size), Big.Hex("FF8A2E"), 9f, 6f);
        });

        // 북쪽 단 위의 큰 화덕: 위로는 화산에서 온 용암을 받고 앞으로 쏟아낸다
        static GameObject GreatForge() => Kit.Model("Great Forge", kit =>
        {
            kit.Use("stone").Tint("3B313A").Box(V(0f, -0.6f, 0f), V(20.5f, 2f, 14.4f), default, 0.16f).Tint("4B3F49").Box(V(0f, 0.55f, 0f), V(18.4f, 0.7f, 12.6f), default, 0.12f);
            Masonry(kit, 0.6f, 17f, 8.2f, 11f, 71, (side, x, y) => side == 0 && Mathf.Abs(x) < 4.6f && y < 7.8f, "54474F", null, 0.5f);
            // 허리띠와 처마 돌
            foreach (float y in new[] { 4.6f, 8.7f }) kit.Use("stone").Tint("3B313A").Box(V(0f, y, 0f), V(17.7f, 0.5f, 11.7f), default, 0.1f);
            // 거대한 아궁이
            kit.Tint("2E262D").Extrude(V(0f, 0.4f, 4.6f), Kit.ArchLine(7.4f, 6.6f, 16), 1.5f, default, 0.14f);
            for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI / 16f; kit.Use("stone").Tint(i == 8 ? "C77B45" : i % 2 == 0 ? "86757C" : "6A5B63").Box(V(Mathf.Cos(a) * 3.55f, 0.4f + 2.9f + Mathf.Sin(a) * 3.55f, 6.15f), V(1f, i == 8 ? 1.3f : 0.78f, 0.7f), V(0f, 0f, a * Mathf.Rad2Deg), 0.07f); }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) kit.Tint(i % 2 == 0 ? "86757C" : "6A5B63").Box(V(s * 3.6f, 0.75f + i * 0.72f, 6.15f), V(1.05f, 0.7f, 0.72f), default, 0.07f);
            kit.Use("bright#D8481A").Extrude(V(0f, 0.4f, 6.02f), Kit.ArchLine(6.1f, 5.95f, 16), 0.1f, default, 0.02f).Use("bright#FF7A2A").Extrude(V(0f, 0.4f, 6.1f), Kit.ArchLine(4.6f, 4.7f, 14), 0.08f, default, 0.02f).Use("bright#FFC857").Extrude(V(0f, 0.4f, 6.16f), Kit.ArchLine(2.9f, 3.2f, 12), 0.06f, default, 0.02f);
            // 들어 올린 쇠창살
            for (int i = -3; i <= 3; i++) kit.Use("paint").Tint("2A2228").Box(V(i * 0.8f, 5.1f + (3 - Mathf.Abs(i)) * 0.22f, 6.42f), V(0.16f, 2f, 0.16f), default, 0.02f).Lathe(V(i * 0.8f, 4.1f + (3 - Mathf.Abs(i)) * 0.22f, 6.42f), 6, new[] { Kit.P(0f, -0.4f), Kit.P(0.12f, 0f), Kit.P(0f, 0.05f) });
            kit.Box(V(0f, 5.2f, 6.44f), V(5.6f, 0.2f, 0.2f), default, 0.03f);
            // 달팽이 문장
            kit.Use("stone").Tint("3B313A").Extrude(V(0f, 8.9f, 5.5f), Kit.Disc(1.75f, 24), 0.7f, default, 0.12f).Use("paint").Tint("B5623A").Extrude(V(0f, 8.9f, 6.1f), Kit.Disc(1.5f, 24), 0.18f, default, 0.06f);
            kit.Within(V(0f, 8.9f, 6.36f), 0f, () => kit.Use("bright#FFB54A").Tube(Enumerable.Range(0, 40).Select(i => { float q = i / 39f, a = q * 2.6f * Mathf.PI * 2f, r = 0.08f + 1.05f * q; return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); }).ToArray(), q => Mathf.Lerp(0.07f, 0.13f, q), 7));
            // 앞 모서리의 둥근 탑
            foreach (int s in new[] { -1, 1 }) kit.Within(V(s * 8.4f, 0f, 5.2f), 0f, () =>
            {
                kit.Use("stone").Tint("5E5059").Drum(V(0f, -0.4f, 0f), 2.2f, 10.8f, 18, 0.1f, 1.95f);
                for (int r = 0; r < 20; r++) for (int i = 0; i < 9; i++) if ((r * 7 + i * 5) % 9 < 4) { float a = i * 40f + (r % 2) * 20f; kit.Tint((r + i) % 3 == 0 ? "887680" : (r + i) % 3 == 1 ? "77676F" : "493D46").Box(Quaternion.Euler(0f, a, 0f) * V(0f, 0f, 2.17f - r * 0.012f) + V(0f, 0.3f + r * 0.5f, 0f), V(0.95f, 0.4f, 0.2f), V(0f, a, 0f), 0.05f); }
                foreach (float y in new[] { 4.6f, 10.2f }) kit.Tint("3B313A").Drum(V(0f, y - 0.2f, 0f), 2.4f, 0.5f, 20, 0.08f);
                Pane(kit, V(s * 0.6f, 6.9f, 1.98f), 0.8f, 1.7f, s * 16f, "2E262D");
                Pane(kit, V(0f, 2.6f, 2.12f), 0.7f, 1.3f, 0f, "2E262D");
                for (int k = 0; k < 6; k++) kit.Use("wood").Tint(k % 2 == 0 ? "B5562F" : "9F4928").Lathe(V(0f, 10.5f + k * 0.78f, 0f), 18, new[] { Kit.P(2.95f * (1f - k / 6.3f) + 0.1f, 0f), Kit.P(2.95f * (1f - (k + 1f) / 6.3f), 0.9f), Kit.P(0f, 0.9f) }, null, default, 30f);
                kit.Use("paint").Tint("5FA394").Rod(V(0f, 15f, 0f), V(0f, 16.9f, 0f), 0.12f, 0.04f, 7).Ball(V(0f, 15.5f, 0f), 0.34f, 10, 7);
            });
            // 겹 지붕과 가운데의 불씨 껍데기 굴뚝
            TileRoof(kit, V(0f, 8.9f, 0f), 17.6f, 13.6f, 4.4f, "B5562F", 77, "3A2E38", 7);
            GableEnd(kit, V(0f, 8.9f, 0f), 8.2f, 11.4f, 4.2f, "6A5B63", "3A2A2E");
            kit.Use("stone").Tint("3B313A").Drum(V(0f, 11.4f, 0f), 3.4f, 1.7f, 24, 0.12f);
            kit.Use("shell").Conch(V(0f, 12.9f, 0f), 3.2f, 6.4f, 4.2f, "D2602F", "F2A24A");
            kit.Use("bright#FF7A2A").Ring(V(0f, 13.1f, 0f), 3.22f, 0.12f, default, 36, 6);
            // 뒤쪽 큰 굴뚝 둘
            foreach (int s in new[] { -1, 1 }) kit.Within(V(s * 5.9f, 0f, -3.6f), 0f, () =>
            {
                float high = s < 0 ? 24f : 20.5f;
                kit.Use("stone").Tint("4B3F49").Box(V(0f, high / 2f, 0f), V(3f, high, 3f), default, 0.12f, 0.6f);
                for (int i = 0; i < Mathf.FloorToInt((high - 9f) / 0.9f); i++) { float y = 9.4f + i * 0.9f, k = 3f * Mathf.Lerp(1f, 0.6f, y / high); kit.Tint(i % 2 == 0 ? "66575F" : "3F343D").Box(V(0f, y, 0f), V(k + 0.14f, 0.46f, k + 0.14f), default, 0.07f); }
                kit.Use("paint").Tint("5FA394").Box(V(0f, high - 2.4f, 0f), V(2.35f, 0.3f, 2.35f), default, 0.05f).Use("stone").Tint("2E262D").Box(V(0f, high + 0.1f, 0f), V(2.5f, 0.7f, 2.5f), default, 0.1f).Use("bright#FF6A20").Box(V(0f, high + 0.44f, 0f), V(1.4f, 0.14f, 1.4f), default, 0.02f);
            });
            // 구리관
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("C77B45").Tube(new[] { V(s * 9f, 1f, -1f), V(s * 9.6f, 2.4f, -1.4f), V(s * 9.6f, 6.4f, -2f), V(s * 9f, 8.6f, -2.8f), V(s * 7f, 10.6f, -3.4f) }, q => 0.34f, 10).Tint("5FA394").Ring(V(s * 9.6f, 3f, -1.5f), 0.36f, 0.1f, default, 14, 6).Ring(V(s * 9.6f, 5.8f, -1.9f), 0.36f, 0.1f, default, 14, 6);
            // 풀무 헛간과 기중기
            kit.Within(V(-11.8f, 0f, 0.6f), 0f, () =>
            {
                foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Use("wood").Tint("4A3230").Box(V(s * 2f, 1.5f, e * 2.6f), V(0.34f, 3.4f, 0.34f), default, 0.04f);
                kit.Within(V(0f, 3.1f, 0f), 90f, () => TileRoof(kit, Vector3.zero, 6.8f, 5.6f, 1.5f, "9F4928", 81, "3A2E38", 4));
                for (int k = 0; k < 5; k++) kit.Use(k % 2 == 0 ? "wood" : "paint").Tint(k % 2 == 0 ? "7A5238" : "A5583A").Box(V(0f, 0.5f + k * 0.3f, 0f), V(2.4f - (k % 2) * 0.3f, 0.26f, 3.4f - (k % 2) * 0.3f), V(k * -2.4f, 0f, 0f), 0.05f);
                kit.Use("paint").Tint("5B5560").Lathe(V(1.4f, 0.9f, 0f), 10, new[] { Kit.P(0f, 0f), Kit.P(0.5f, 0f), Kit.P(0.2f, 1.5f), Kit.P(0f, 1.5f) }, null, V(0f, 0f, -90f));
            });
            kit.Within(V(11.4f, 0f, 3.4f), -24f, () =>
            {
                kit.Use("stone").Tint("4B3F49").Drum(V(0f, -0.4f, 0f), 1.2f, 1f, 14, 0.08f);
                kit.Use("wood").Tint("5A3D33").Box(V(0f, 3.4f, 0f), V(0.6f, 6.6f, 0.6f), default, 0.06f).Beam(V(0f, 6.4f, -1.6f), V(0f, 6.7f, 4.6f), 0.42f, 0.5f).Beam(V(0f, 3.6f, 0.2f), V(0f, 6.4f, 2.6f), 0.3f, 0.34f);
                kit.Use("paint").Tint("2A2228").Rod(V(0f, 6.5f, 4.2f), V(0f, 3.1f, 4.2f), 0.05f, 0.05f, 5);
                kit.Lathe(V(0f, 1.6f, 4.2f), 14, new[] { Kit.P(0f, 0f), Kit.P(0.7f, 0.1f), Kit.P(0.95f, 1.3f), Kit.P(0.8f, 1.3f), Kit.P(0.7f, 1.1f), Kit.P(0f, 1.1f) }).Ring(V(0f, 3f, 4.2f), 0.2f, 0.05f, V(90f, 0f, 0f), 10, 5).Use("bright#FFB54A").Drum(V(0f, 2.66f, 4.2f), 0.76f, 0.08f, 14, 0.02f);
                kit.Use("stone").Tint("6A5B63").Box(V(0f, 5.2f, -1.7f), V(1.2f, 1.4f, 1.2f), default, 0.08f);
            });
            // 앞마당의 모루와 연장
            foreach (var (x, z, yaw) in new[] { (-5.8f, 8.6f, 24f), (5.9f, 8.9f, -30f) }) kit.Within(V(x, 0f, z), yaw, () =>
            {
                kit.Use("wood").Tint("6E472D").Drum(V(0f, -0.3f, 0f), 0.56f, 0.95f, 12, 0.05f);
                kit.Use("paint").Tint("5B5560").Box(V(0f, 0.76f, 0f), V(0.52f, 0.24f, 0.8f)).Box(V(0f, 1.02f, 0f), V(0.62f, 0.3f, 1.5f), default, 0.06f).Lathe(V(0f, 1.06f, 0.74f), 10, new[] { Kit.P(0f, 0f), Kit.P(0.16f, 0f), Kit.P(0.02f, 0.62f), Kit.P(0f, 0.62f) }, null, V(90f, 0f, 0f));
                kit.Use("bright#FF9A3A").Box(V(0.1f, 1.2f, -0.1f), V(0.16f, 0.08f, 0.9f), V(0f, 28f, 0f), 0.02f);
                Barrel(kit, V(1.7f, 0f, -0.4f), 0.5f, 1.1f, "7A5A48");
                kit.Use("water#3E8FB8").Drum(V(1.7f, 0.98f, -0.4f), 0.42f, 0.08f, 14, 0.01f);
            });
        }, true, p =>
        {
            Smoke(p, V(0f, 20f, 0f), 5f, Kit.Hex("9A6A5A").Alpha(0.4f), 2.6f, 2.6f, V(1.6f, 0.6f, 1.6f), 8f);
            Smoke(p, V(-5.9f, 25.4f, -3.6f), 6f, Kit.Hex("7E717C").Alpha(0.5f), 3.2f, 3f, V(1f, 0.6f, 1f), 10f);
            Smoke(p, V(5.9f, 21.9f, -3.6f), 5f, Kit.Hex("8D7F88").Alpha(0.45f), 2.6f, 2.8f, V(1f, 0.6f, 1f), 9f);
            Sparks(p, V(0f, 2.4f, 7.6f), V(5f, 2.6f, 2f), Palette.Fire, 14f, 0.16f, 1.6f, 3f);
            Sparks(p, V(-5.9f, 24.8f, -3.6f), V(1.6f, 0.5f, 1.6f), Palette.Fire, 8f, 0.22f, 2.6f, 4f);
            Lamp(p, V(0f, 3f, 9f), Big.Hex("FF7A2A"), 24f, 20f);
        });

        static GameObject EmberTower() => Kit.Model("Ember Tower", kit =>
        {
            kit.Use("stone").Tint("3B313A").Drum(V(0f, -0.8f, 0f), 3.3f, 1.4f, 20, 0.1f).Tint("5E5059").Drum(V(0f, 0.4f, 0f), 2.7f, 10f, 20, 0.08f, 2.2f);
            for (int r = 0; r < 19; r++) for (int i = 0; i < 11; i++) if ((r * 5 + i * 7) % 11 < 5) { float a = i * 360f / 11f + (r % 2) * 16f; kit.Tint((r + i) % 3 == 0 ? "887680" : (r + i) % 3 == 1 ? "77676F" : "493D46").Box(Quaternion.Euler(0f, a, 0f) * V(0f, 0f, 2.69f - r * 0.026f) + V(0f, 0.75f + r * 0.5f, 0f), V(0.96f, 0.4f, 0.2f), V(0f, a, 0f), 0.05f); }
            Door(kit, V(0f, 0.5f, 2.66f), 1.3f, 2.3f, "7A3A2A", "2E2229");
            kit.Use("stone").Tint("8B7A80").Box(V(0f, 0.1f, 3.5f), V(2.4f, 0.5f, 1.2f), default, 0.06f).Box(V(0f, -0.2f, 4.4f), V(2.8f, 0.5f, 1f), default, 0.06f);
            for (int i = 0; i < 12; i++) { float a = i * 30f; kit.Use("wood").Tint("4A3230").Beam(Quaternion.Euler(0f, a, 0f) * V(0f, 0f, 2.2f) + V(0f, 9f, 0f), Quaternion.Euler(0f, a, 0f) * V(0f, 0f, 3.4f) + V(0f, 10.3f, 0f), 0.2f, 0.24f); }
            kit.Tint("7A5238").Drum(V(0f, 10.3f, 0f), 3.7f, 0.3f, 22, 0.05f);
            for (int i = 0; i < 16; i++) { var o = Quaternion.Euler(0f, i * 22.5f, 0f) * V(0f, 0f, 3.45f); kit.Tint("5A3D33").Rod(V(0f, 10.5f, 0f) + o, V(0f, 11.6f, 0f) + o, 0.08f, 0.07f, 6); }
            kit.Ring(V(0f, 11.65f, 0f), 3.45f, 0.1f, default, 32, 6);
            for (int i = 0; i < 6; i++) { var o = Quaternion.Euler(0f, i * 60f + 30f, 0f) * V(0f, 0f, 2.9f); kit.Box(V(0f, 12.1f, 0f) + o, V(0.26f, 3.4f, 0.26f), V(0f, i * 60f + 30f, 0f), 0.04f); }
            for (int k = 0; k < 6; k++) kit.Use("wood").Tint(k % 2 == 0 ? "3F8F86" : "357A73").Lathe(V(0f, 13.7f + k * 0.66f, 0f), 18, new[] { Kit.P(4.1f * (1f - k / 6.3f) + 0.1f, 0f), Kit.P(4.1f * (1f - (k + 1f) / 6.3f), 0.78f), Kit.P(0f, 0.78f) }, null, default, 30f);
            kit.Use("paint").Tint("C77B45").Rod(V(0f, 17.5f, 0f), V(0f, 19.6f, 0f), 0.12f, 0.04f, 7).Ball(V(0f, 18f, 0f), 0.36f, 10, 7);
            Brazier(kit, V(0f, 10.6f, 0f), 1.5f);
            Pane(kit, V(0f, 6.4f, 2.44f), 0.8f, 1.3f, 0f, "2E262D");
            foreach (int s in new[] { -1, 1 }) Pane(kit, V(s * 2.42f, 5f, 0f), 0.8f, 1.3f, 90f * s, "2E262D");
        }, true, p => { Lamp(p, V(0f, 12.4f, 0f), Big.Hex("FF8A2E"), 22f, 14f); Sparks(p, V(0f, 13f, 0f), V(1.4f, 0.6f, 1.4f), Palette.Fire, 5f, 0.18f, 1.6f, 4f); });

        static GameObject EmberGate() => Kit.Model("Ember Gate", kit =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 7; i++) kit.Use("stone").Tint(i % 2 == 0 ? "5E5059" : "4B3F49").Box(V(s * 4.6f, -0.2f + i * 0.96f, 0f), V(1.9f - i * 0.05f, 1f, 1.9f - i * 0.05f), default, 0.1f);
                kit.Tint("3B313A").Box(V(s * 4.6f, 6.4f, 0f), V(2.2f, 0.5f, 2.2f), default, 0.1f);
                Brazier(kit, V(s * 4.6f, 6.8f, 0f), 1.25f);
                HangLamp(kit, V(s * 3.7f, 4.6f, 0f), -90f * s, 1.3f);
                kit.Use("paint").Tint("C4452E").Surface(8, 10, (u, v) => V(s * 4.6f + (u - 0.5f) * 1.1f, 5.7f - v * 3f + (v > 0.95f ? Mathf.Abs(u - 0.5f) * 0.9f : 0f), 1.02f + 0.05f * Mathf.Sin(v * 6f)), (u, v) => Kit.Hex(Mathf.Abs(u - 0.5f) > 0.38f || Mathf.Abs(v - 0.45f) < 0.1f ? "F2B34A" : "B5402C"), false, false, 1);
            }
            kit.Use("wood").Tint("5A3D33").Tube(Enumerable.Range(0, 9).Select(i => { float a = Mathf.PI * i / 8f; return V(Mathf.Cos(a) * 4f, 5.6f + Mathf.Sin(a) * 1.9f, 0f); }).ToArray(), q => 0.34f, 9);
            kit.Use("wood").Tint("4A3230").Box(V(0f, 6.3f, 0.1f), V(4.4f, 1.3f, 0.3f), default, 0.08f).Tint("8A5A3C").Box(V(0f, 6.3f, 0.2f), V(4f, 0.95f, 0.26f), default, 0.05f);
            kit.Tint("8A5A3C").Box(V(0f, 6.3f, 0f), V(4f, 0.95f, 0.26f), default, 0.05f);
            for (int i = 0; i < 3; i++) foreach (int s in new[] { 0, 1 }) kit.Within(V((i - 1) * 1.25f, 6.3f, s == 0 ? 0.36f : -0.16f), 180f * s, () => SpiralIcon(kit, "FFC24A", 0.32f, 2f));
        }, true, p => { foreach (int s in new[] { -1, 1 }) Lamp(p, V(s * 4.6f, 9f, 0.4f), Big.Hex("FF8A2E"), 13f, 8f); });

        // 두 곳 사이에 거는 세모 깃발 줄
        static void Bunting(Kit kit, Vector3 a, Vector3 b, float sag, string[] tones)
        {
            int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / 0.95f));
            Vector3 On(float t) => Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t);
            kit.Use("paint").Tint("D9C08C").Tube(Enumerable.Range(0, 13).Select(i => On(i / 12f)).ToArray(), _ => 0.03f, 5);
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg - 90f;
            for (int i = 1; i < n; i++) kit.Tint(tones[i % tones.Length]).Extrude(On((float)i / n) + V(0f, -0.02f, 0f), new[] { new Vector2(-0.27f, 0f), new Vector2(0.27f, 0f), new Vector2(0f, -0.62f) }, 0.03f, V(0f, yaw, 0f), 0.005f, true);
        }

        static GameObject OreCart(string name, string ore, int seed) => Kit.Model(name, kit =>
        {
            var random = new System.Random(seed);
            foreach (int s in new[] { -1, 1 }) kit.Use("paint").Tint("5B5560").Box(V(s * 0.62f, 0.03f, 0f), V(0.12f, 0.14f, 5.4f), default, 0.02f);
            for (int i = 0; i < 6; i++) kit.Use("wood").Tint("5A3D33").Box(V(0f, -0.04f, -2.3f + i * 0.92f), V(1.9f, 0.12f, 0.3f), default, 0.02f);
            kit.Use("wood").Tint("7A5238").Box(V(0f, 0.98f, 0f), V(1.4f, 0.95f, 2.1f), default, 0.05f, 1.18f);
            foreach (float y in new[] { 0.62f, 1.36f }) kit.Use("paint").Tint("3A2F36").Box(V(0f, y, 0f), V(1.4f + (y - 0.5f) * 0.3f, 0.12f, 2.1f + (y - 0.5f) * 0.42f), default, 0.02f);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Tint("3A2F36").Ring(V(0.66f * s, 0.36f, 0.6f * e), 0.26f, 0.08f, V(0f, 0f, 90f), 14, 6).Tint("8C8598").Ball(V(0.7f * s, 0.36f, 0.6f * e), 0.1f, 7, 5);
            for (int i = 0; i < 12; i++) { float z = Mathf.Lerp(0.24f, 0.42f, (float)random.NextDouble()); kit.Use(i % 3 == 0 ? "glow#" + ore : "stone").Tint(i % 3 == 0 ? "FFFFFF" : i % 3 == 1 ? "4B3F49" : "66575F").Box(V(-0.45f + (i % 3) * 0.45f, 1.5f + (i / 9) * 0.24f, -0.75f + (i / 3 % 3) * 0.72f), V(z, z, z) * 1.5f, V(i * 37f, i * 61f, i * 23f), 0.08f); }
        }, true);

        static GameObject SupplyPile(string name, int seed) => Kit.Model(name, kit =>
        {
            Crate(kit, V(-0.7f, 0f, 0f), 1.05f, 8f, "8A6248"); Crate(kit, V(0.55f, 0f, 0.3f), 0.9f, -20f, "9A7050"); Crate(kit, V(-0.4f, 1.04f, 0.05f), 0.76f, 31f, "7A5640");
            Barrel(kit, V(1.7f, 0f, -0.3f), 0.5f, 1.1f, "7A5A48"); Barrel(kit, V(1.3f, 0f, 1.15f), 0.46f, 1f, "8A6248");
            for (int i = 0; i < 3; i++) kit.Use("paint").Tint(i % 2 == 0 ? "B8936A" : "A5805A").Ball(V(-1.7f + i * 0.35f, 0.3f + (i == 1 ? 0.42f : 0f), 0.75f), V(0.46f, 0.32f, 0.36f), V(0f, i * 40f + seed * 20f, 0f), 11, 7);
        }, true);

        // ---------- 마을을 이루는 큰 틀 ----------

        // 길게 이은 축대. line: 가운데 선, up: 높은 쪽 방향
        static void Rampart(Kit kit, Transform root, List<(Vector2 at, Vector2 up)> line, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float Land(Vector2 p) { var w = root.TransformPoint(V(p.x, 0f, p.y)); return WorldLayout.Height(w.x, w.z); }
            string[] tones = { "5A4B54", "66565F", "4B3F49", "71616A" };
            for (int i = 0; i < line.Count; i++)
            {
                var (p, up) = line[i];
                float low = Mathf.Min(Land(p - up * 2.6f), Land(p - up * 1.6f)), high = Mathf.Max(Land(p + up * 2.4f), Land(p + up * 1.6f));
                if (high - low < 1.3f) continue;
                float yaw = Mathf.Atan2(-up.x, -up.y) * Mathf.Rad2Deg, bottom = low - 0.8f, tall = high - bottom;
                kit.Within(V(p.x, 0f, p.y), yaw, () =>
                {
                    int rows = Mathf.Max(3, Mathf.RoundToInt(tall / 0.7f));
                    float h = tall / rows;
                    for (int r = 0; r < rows; r++)
                        for (int k = 0; k < 2; k++)
                        {
                            float x = (k - 0.5f) * 1.06f + (r % 2 == 0 ? 0f : 0.5f), lean = r * 0.05f;
                            kit.Use("stone").Tint(tones[random.Next(4)]).Box(V(x, bottom + (r + 0.5f) * h, 0.62f - lean), V(1.05f, h * 0.985f, 1.5f + R(-0.07f, 0.07f)), default, 0.07f);
                        }
                    kit.Tint(i % 2 == 0 ? "8B7A80" : "7C6C73").Box(V(0f, high + 0.02f, 0.1f), V(2.12f, 0.34f, 3f), default, 0.06f);
                    kit.Tint("66565F").Box(V(0f, high + 0.55f, 0.95f), V(2.08f, 0.86f, 0.5f), default, 0.06f).Tint("3B313A").Box(V(0f, high + 1.03f, 0.95f), V(2.12f, 0.2f, 0.7f), default, 0.05f);
                    if (i % 4 == 2)
                    {
                        kit.Tint("4B3F49").Box(V(0f, bottom + tall * 0.45f, 1.45f), V(1.3f, tall * 0.9f, 1.1f), default, 0.12f, 0.8f).Box(V(0f, high + 0.75f, 0.95f), V(0.9f, 1.5f, 0.9f), default, 0.08f);
                        kit.Use("bright#FF9A3A").Box(V(0f, high + 1.72f, 0.95f), V(0.4f, 0.42f, 0.4f), default, 0.05f).Use("paint").Tint("2E252C").Box(V(0f, high + 2f, 0.95f), V(0.62f, 0.12f, 0.62f), default, 0.03f);
                    }
                });
            }
        }

        // 용암 물길의 돌 테두리 한 토막
        static void Curb(Kit kit, Vector2 at, float yaw, float length, float ground, int i, float height = 0.8f)
        {
            kit.Within(V(at.x, ground, at.y), yaw, () =>
            {
                kit.Use("stone").Tint(i % 2 == 0 ? "5A4B54" : "4B3F49").Box(V(0f, height / 2f - 0.3f, 0f), V(length * 0.99f, height + 0.4f, 0.62f), default, 0.06f);
                kit.Tint(i % 3 == 0 ? "8B7A80" : "76676E").Box(V(0f, height - 0.02f, 0f), V(length * 0.97f, 0.24f, 0.84f), default, 0.06f);
            });
        }

        // 용암 위의 무지개 돌다리. 앞쪽(+z)으로 건넌다
        static void HumpBridge(Kit kit, Vector3 at, float yaw, float span, float width, float rise) => kit.Within(at, yaw, () =>
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n, z = (t - 0.5f) * span, y = rise * Mathf.Sin(Mathf.PI * t), tilt = -Mathf.Atan(rise * Mathf.PI / span * Mathf.Cos(Mathf.PI * t)) * Mathf.Rad2Deg;
                kit.Use("stone").Tint(i % 2 == 0 ? "8B7A80" : "7C6C73").Box(V(0f, y - 0.12f, z), V(width, 0.36f, span / n * 1.12f), V(tilt, 0f, 0f), 0.05f);
                foreach (int s in new[] { -1, 1 }) kit.Tint(i % 2 == 0 ? "5A4B54" : "4B3F49").Box(V(s * width / 2f, y + 0.3f, z), V(0.42f, 0.75f, span / n * 1.08f), V(tilt, 0f, 0f), 0.05f);
            }
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 })
            {
                kit.Tint("3B313A").Box(V(s * width / 2f, 0.5f, e * span / 2f), V(0.7f, 1.5f, 0.7f), default, 0.08f);
                kit.Use("bright#FF9A3A").Ball(V(s * width / 2f, 1.5f, e * span / 2f), 0.26f, 10, 7).Use("stone");
            }
        });

        // ---------- 마을 짓기 ----------

        static void FireVillage()
        {
            const float plaza = 12.5f, middle = 16.5f;
            var t = Village("화덕마을", 300, 592, 0f);
            Vector3 At(float x, float z, float reach = 2.5f) => V(x, WorldLayout.Lowest(new Vector2(t.position.x + x, t.position.z + z), reach), z);
            Transform Put(GameObject prefab, float x, float z, float yaw, float reach = 2.8f, float scale = 1f) => Set(prefab, t, At(x, z, reach), scale, yaw);
            Transform Face(GameObject prefab, float x, float z, float tx = 0f, float tz = 0f, float turn = 0f, float scale = 1f) => Put(prefab, x, z, Toward(V(x, 0f, z), V(tx, 0f, tz)) + turn, 2.8f, scale);
            Vector2 Arm(float r, float degree) => new Vector2(Mathf.Cos(degree * Mathf.Deg2Rad), Mathf.Sin(degree * Mathf.Deg2Rad)) * r;
            void Ring(GameObject prefab, float r, float degree, float turn = 0f, float scale = 1f) { var p = Arm(r, degree); Face(prefab, p.x, p.y, 0f, 0f, turn, scale); }

            HearthFrame(t, plaza, middle);
            var forge = Set(GreatForge(), t, V(0f, middle, 43f), 1f, 180f);
            Aqueduct(t, V(0f, middle + 6.3f, 48.8f));

            // ----- 이름 있는 집 -----
            var saddle = EmberHouse("House Saddle", new House { w = 7.6f, d = 5.8f, roof = "A23C58", shutter = "7A2F44", dormer = true, seed = 9 }, kit =>
            {
                Sign(kit, V(4.3f, 0f, 4.4f), -12f, "E6C99A", k => k.Use("paint").Tint("A83E62").Surface(10, 6, (u, v) => { float x = (u - 0.5f) * 0.9f; return V(x, -0.1f + 0.9f * x * x + v * 0.12f, 0.02f + 0.16f * Mathf.Sin(v * 3.1f)); }, null, false, false, 0).Tint("6E472D").Ball(V(0.3f, 0.2f, 0.06f), 0.09f, 8, 6).Box(V(0, -0.24f, 0.05f), V(0.09f, 0.4f, 0.05f)));
                foreach (float x in new[] { -3.6f, -2.3f }) kit.Use("wood").Tint("7A5238").Rod(V(x - 0.4f, 0, 4.5f), V(x, 0.95f, 4.5f), 0.07f, 0.06f, 7).Rod(V(x + 0.4f, 0, 4.5f), V(x, 0.95f, 4.5f), 0.07f, 0.06f, 7);
                kit.Tint("8D6244").Rod(V(-4.1f, 0.98f, 4.5f), V(-1.8f, 0.98f, 4.5f), 0.12f, 0.12f, 9);
            }, p => Set(M.Saddle(), p, V(-2.95f, 1.02f, 4.5f), 1.1f, 90f));
            var cake = EmberHouse("House Cake", new House { w = 7.2f, d = 5.8f, roof = "E0A23A", wall = "F3DDB8", shutter = "C4552F", dormer = true, chimney = -1, seed = 15 }, kit =>
            {
                kit.Use("paint").Awning(V(2.2f, 2.95f, 2.95f), 3f, 1.7f, 0.6f, "F2B33C", "FFF4DC", 5);
                kit.Use("wood").Tint("8D6244").Box(V(2.2f, 0.5f, 3.9f), V(2.4f, 1f, 0.8f)).Tint("B98A5E").Box(V(2.2f, 1.04f, 3.9f), V(2.6f, 0.12f, 1f));
                for (int i = 0; i < 8; i++) kit.Use("paint").Tint(i % 2 == 0 ? "E9A23A" : "F7D98A").Ball(V(1.3f + (i % 4) * 0.6f, 1.2f, 3.7f + (i / 4) * 0.42f), V(0.22f, 0.13f, 0.2f), default, 10, 6).Tint("C06A1E").Ball(V(1.3f + (i % 4) * 0.6f, 1.31f, 3.7f + (i / 4) * 0.42f), V(0.12f, 0.05f, 0.11f), default, 8, 5);
                Sign(kit, V(-3.9f, 0, 4.6f), 10f, "FFF1D0", k => k.Use("paint").Tint("E9A23A").Ball(V(0, -0.04f, 0.06f), V(0.42f, 0.3f, 0.12f), default, 14, 8).Tint("C06A1E").Ball(V(0, 0.12f, 0.12f), V(0.28f, 0.12f, 0.1f), default, 12, 6));
            }, p => Smoke(p, V(-2f, 9.6f, -1.2f), 2.2f, Kit.Hex("F2EAD8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f)));
            var inn = EmberHouse("House Inn Fire", new House { w = 9.4f, d = 6.6f, stone = 3f, timber = 2.6f, roof = "D98636", wall = "EBCFA2", shutter = "3F7F78", porch = true, dormer = true, door = 1.5f, courses = 7, seed = 21 }, kit =>
            {
                kit.Use("wood").Tint("8D6244").Box(V(-3.3f, 0.46f, 4.3f), V(2.2f, 0.12f, 0.7f)).Box(V(-4.1f, 0.2f, 4.3f), V(0.14f, 0.5f, 0.6f)).Box(V(-2.5f, 0.2f, 4.3f), V(0.14f, 0.5f, 0.6f));
                Barrel(kit, V(3.4f, 0f, 4.2f), 0.5f, 1.1f, "7A5A48");
                Sign(kit, V(4.9f, 0, 5f), -12f, "3E3A66", k => { k.Use("glow#FFD35C").Ring(V(0, 0, 0.03f), 0.001f, 0.3f, V(90, 0, 0), 18, 6, 0.2f); k.Use("paint").Tint("3E3A66").Ball(V(0.16f, 0.09f, 0.12f), V(0.26f, 0.26f, 0.06f), default, 14, 7); });
            }, p => { Smoke(p, V(2.6f, 11f, -1.4f), 2.4f, Kit.Hex("A297A8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f)); Lamp(p, V(0f, 2.6f, 5.4f), Big.Hex("FFA63A"), 11f, 6f); });
            var guard = EmberHouse("House Guard", new House { w = 8f, d = 6.2f, stone = 3.4f, timber = 2.2f, roof = "4A5570", wall = "C9A98A", beam = "2E252C", shutter = "8A2F2A", door = 1.5f, flowers = false, chimney = -1, seed = 27 }, kit =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Use("paint").Tint("E08A2E").Surface(8, 8, (u, v) => V(2.5f * s + (u - 0.5f) * 0.95f, 5.6f - v * 2.3f + (v > 0.95f ? Mathf.Abs(u - 0.5f) * 0.7f : 0f), 3.72f + 0.1f * Mathf.Sin(v * 5f)), (u, v) => Kit.Hex(Mathf.Abs(u - 0.5f) < 0.12f || Mathf.Abs(v - 0.4f) < 0.09f ? "FFE9B8" : "C9502E"), false, false, 1);
                    Brazier(kit, V(3f * s, 0, 4.9f), 1.1f);
                }
                foreach (float x in new[] { -4.6f, -4.3f, -4f }) kit.Use("wood").Tint("7A5238").Rod(V(x, 0, 3.9f), V(x + 0.05f, 2.8f, 3.2f), 0.045f, 0.04f, 6).Use("paint").Tint("B9B2C4").Lathe(V(x + 0.05f, 2.75f, 3.21f), 6, new[] { Kit.P(0, 0), Kit.P(0.11f, 0.1f), Kit.P(0, 0.5f) });
            });
            void Mine(Kit kit)
            {
                Crate(kit, V(3.5f, 0, 3.6f), 0.9f, 20f, "8A6A5A");
                kit.Use("wood").Tint("7A5238").Rod(V(-3.2f, 0f, 3.9f), V(-2.8f, 1.7f, 3f), 0.06f, 0.05f, 6).Use("paint").Tint("8C8598").Tube(new[] { V(-3.5f, 1.5f, 3.06f), V(-2.8f, 1.82f, 3f), V(-2.1f, 1.5f, 3.06f) }, q => 0.03f + 0.06f * Mathf.Sin(Mathf.PI * q), 6);
            }
            var miner = EmberHouse("House Miner Red", new House { w = 6.6f, d = 5.6f, roof = "C4552F", timber = 0f, stone = 3.1f, porch = true, seed = 33 }, Mine);
            var miner2 = EmberHouse("House Miner Orange", new House { w = 6.2f, d = 5.4f, roof = "D98636", wall = "D9B48A", turned = true, seed = 39 }, Mine);
            var rest = EmberHouse("House Fire Rest", new House { w = 7.4f, d = 5.8f, roof = "C4552F", wall = "F0DDBB", shutter = "A23C58", porch = true, seed = 51 }, kit => Sign(kit, V(-4.2f, 0, 4.4f), 10f, "FFE2BE", k => SpiralIcon(k, "C94A2E")), p => Smoke(p, V(2f, 9.6f, -1.2f), 2.2f, Kit.Hex("A297A8").Alpha(0.4f), 2f, 1.4f, V(0.4f, 0.3f, 0.4f)));

            // ----- 살림집 여덟 가지 -----
            var red = EmberHouse("Ember House Red", new House { seed = 61 });
            var copper = EmberHouse("Ember House Copper", new House { w = 5.2f, d = 5f, timber = 2.6f, roof = "D98636", wall = "F0DDBB", shutter = "3F7F78", turned = true, seed = 62 });
            var rose = EmberHouse("Ember House Rose", new House { w = 7.6f, d = 5.4f, roof = "A23C58", wall = "E9D2B0", shutter = "5E3A4A", dormer = true, chimney = -1, seed = 63 });
            var teal = EmberHouse("Ember House Teal", new House { w = 5.8f, d = 5.2f, roof = "3F8078", wall = "D9B48A", beam = "3A2A2E", shutter = "B5562F", porch = true, seed = 64 });
            var coal = EmberHouse("Ember House Coal", new House { w = 5f, d = 5.4f, roof = "5A4A58", wall = "E8B87A", shutter = "C4552F", turned = true, chimney = -1, seed = 65 });
            var low = EmberHouse("Ember House Low", new House { w = 6.4f, d = 5.6f, timber = 0f, stone = 3f, roof = "B5562F", porch = true, seed = 66 });
            var gold = EmberHouse("Ember House Gold", new House { w = 6.8f, d = 5.2f, roof = "E0A23A", wall = "C98F68", beam = "3A2A2E", shutter = "7A2F2A", dormer = true, seed = 67 });
            var hut = EmberHouse("Ember House Hut", new House { w = 4.8f, d = 4.6f, timber = 0f, stone = 2.8f, roof = "8F3F2C", chimney = -1, seed = 68 });
            var kiln = Kiln("Ember Kiln", 1f, 5, true);

            // 가운데 단: 화덕 양옆과 동쪽 길
            Face(cake, 25.4f, 27.2f); Face(red, 18.6f, 32.4f); Face(saddle, -25.4f, 27.2f); Face(gold, -18.6f, 32.4f);
            Put(inn, 44.5f, 17.6f, 180f); Put(copper, 53.6f, 17.4f, 176f); Put(low, 61f, 15.4f, 188f); Put(teal, -44f, 18f, 178f);
            // 높은 단: 가마와 산비탈 집
            Face(coal, 21.5f, 49.2f, 6f, 0f); Face(rose, -21.5f, 49.2f, -6f, 0f); Face(kiln, 32.6f, 46.4f); Face(kiln, -32.6f, 46.4f);
            Face(miner, 43.6f, 37.4f); Face(miner2, -43.6f, 37.4f); Face(copper, 51.4f, 30.6f); Face(hut, -51.4f, 31f); Face(hut, 58.4f, 27.4f, 20f, 0f);
            // 광장 둘레 집
            Ring(rest, 34f, -20.5f); Ring(copper, 33.5f, -50.5f); Ring(red, 33.7f, -63.5f); Ring(teal, 33.5f, -77f);
            Ring(guard, 34.2f, -159f); Ring(gold, 33.7f, -129.5f); Ring(coal, 33.5f, -116.5f); Ring(rose, 34f, -102f);
            // 바깥 둘레 집
            Ring(low, 46.4f, -27.5f); Ring(gold, 46.4f, -39.5f); Ring(hut, 46f, -51f); Ring(rose, 46.4f, -62.5f); Ring(miner2, 46.4f, -75f);
            Ring(copper, 46.4f, -152.5f); Ring(red, 46.4f, -140.5f); Ring(teal, 46.4f, -128.5f); Ring(low, 46.4f, -116.5f); Ring(miner, 46.4f, -104.5f);
            // 큰길 남쪽 집
            Put(red, 45f, -9.6f, 2f); Put(coal, 53f, -9.8f, -3f); Put(hut, 60.4f, -9.4f, 4f); Put(gold, -45f, -9.6f, -2f); Put(copper, -53f, -9.8f, 3f); Put(hut, -60.4f, -9.4f, -4f);
            Face(teal, 53.4f, -20.6f, 38f, -14f); Face(low, -53.4f, -20.6f, -38f, -14f); Face(red, 47f, -30.4f, 32f, -20f); Face(coal, -47f, -30.4f, -32f, -20f);

            // 문 둘과 남쪽 불탑
            Put(EmberGate(), 58.5f, -2f, 90f, 1f); Put(EmberGate(), -64f, -2f, -90f, 1f);
            Put(EmberTower(), 0f, -52f, 0f);

            // ----- 광장 -----
            var statue = Kit.Model("Ember Monument", kit =>
            {
                kit.Use("stone").Tint("3B313A").Drum(V(0, -0.5f, 0), 4.4f, 0.9f, 30, 0.1f).Tint("75666D").Drum(V(0, 0.4f, 0), 3.6f, 0.45f, 28, 0.08f).Tint("4B3F49").Drum(V(0, 0.8f, 0), 2.5f, 1.7f, 22, 0.12f, 2.1f).Tint("8B7A80").Drum(V(0, 2.5f, 0), 2.6f, 0.35f, 24, 0.08f);
                for (int i = 0; i < 6; i++) kit.Within(Quaternion.Euler(0, i * 60f + 30f, 0) * V(0, 0, 3.9f), i * 60f + 30f, () => { kit.Use("stone").Tint("5A4B54").Box(V(0, 0.85f, 0), V(0.8f, 1f, 0.8f), default, 0.08f).Use("paint").Tint("2E252C").Lathe(V(0, 1.3f, 0), 12, new[] { Kit.P(0, 0), Kit.P(0.2f, 0), Kit.P(0.5f, 0.3f), Kit.P(0.42f, 0.32f), Kit.P(0, 0.2f) }); Flame(kit, V(0, 1.55f, 0), 0.5f); });
                for (int i = 0; i < 12; i++) kit.Use("bright#FF8A2E").Box(Quaternion.Euler(0, i * 30f, 0) * V(0, 1.6f, 2.32f), V(0.3f, 0.7f, 0.12f), V(-13f, i * 30f, 0), 0.03f);
            }, true, p => { Lamp(p, V(0, 5f, 0), Big.Hex("FF8A2E"), 20f, 12f); Sparks(p, V(0, 3f, 0), V(7f, 1f, 7f), Palette.Fire, 6f, 0.14f, 1.2f, 4f); });
            Set(statue, t, V(0f, plaza, 0f));
            Set(M.VolcanoSnail(), t, V(0f, plaza + 2.8f, 0f), 3.6f, 160f);
            BigJar(t, At(-8.6f, -8.2f, 3f), 3.2f, "8F8096");
            Put(Board("Hunt Board", "A77C5C", "5C4038"), 9.4f, -8.6f, -48f, 1.4f);
            GameObject stallA = Stall("Stall Fire A", "F27A5C", "FFF4E0", "8A6A5A", new[] { "FF8A3A", "F6C445", "C94A2E", "8D6FB0" }), stallB = Stall("Stall Fire B", "F2B33C", "FFF4E0", "8A6A5A", new[] { "E8483C", "FFD35C", "8D6FB0", "F28A3A" }), stallC = Stall("Stall Fire C", "4F9C94", "FFF4E0", "6E4A3C", new[] { "8C8598", "C77B45", "5B5560", "FFB54A" });
            Ring(stallA, 13.6f, 38f); Ring(stallC, 13.6f, 66f); Ring(stallB, 13.6f, 114f); Ring(stallA, 13.6f, 142f); Ring(stallB, 13.4f, -62f); Ring(stallC, 13.4f, -118f);
            Put(stallC, 41f, 3.4f, 180f, 1.6f); Put(stallA, 46f, 3.4f, 184f, 1.6f); Put(stallB, 51f, 3.4f, 177f, 1.6f);

            // ----- 거리의 물건 -----
            var lamp = Kit.Model("Ember Lamp", kit =>
            {
                kit.Use("stone").Tint("5A4B54").Drum(V(0, -0.35f, 0), 0.42f, 0.7f, 10, 0.06f, 0.32f);
                kit.Use("paint").Tint("2E252C").Rod(V(0, 0.2f, 0), V(0, 3.2f, 0), 0.1f, 0.075f, 8).Tube(new[] { V(0, 3.1f, 0), V(0, 3.6f, 0.1f), V(0, 3.75f, 0.45f), V(0, 3.6f, 0.75f), V(0, 3.45f, 0.72f) }, q => 0.055f, 7).Ring(V(0, 1.2f, 0), 0.1f, 0.05f, default, 10, 5);
                HangLamp(kit, V(0, 3.7f, 0.14f), 0f, 1.25f);
            });
            GameObject cart = OreCart("Ore Cart Red", "FF7A2A", 3), cart2 = OreCart("Ore Cart Gold", "FFC24A", 8), pile = SupplyPile("Ember Supplies A", 1), pile2 = SupplyPile("Ember Supplies B", 4);
            foreach (float a in new[] { 24f, 156f, -14f, -46f, -72f, -108f, -134f, -166f }) Ring(lamp, 24.4f, a, 180f);
            foreach (var (x, z, yaw) in new[] { (36f, -5.6f, 0f), (49f, 1.8f, 180f), (-37f, -5.6f, 0f), (-49f, -5.6f, 0f), (-57f, -5.6f, 0f), (3.4f, -36f, -90f), (-3.4f, -43f, 90f), (39f, 12f, 0f), (49f, 12f, 0f), (-38.6f, 12.4f, 0f), (26f, 41.4f, 200f), (-26f, 41.4f, 160f), (38.6f, 34f, 230f), (-38.6f, 34f, 130f), (10.6f, 30.6f, 190f), (-10.6f, 30.6f, 170f) }) Put(lamp, x, z, yaw, 0.4f);
            foreach (var (x, z, yaw, k) in new[] { (15f, 40f, 70f, 0), (-16.6f, 41f, 110f, 1), (38.6f, 41.6f, 40f, 0), (-38f, 42.4f, -40f, 1), (57f, 8.8f, 88f, 1), (-7f, -37f, 10f, 0), (29.6f, -44f, 60f, 1), (-38f, -36.6f, 120f, 0) }) Put(k == 0 ? cart : cart2, x, z, yaw, 1.4f);
            foreach (var (x, z, yaw, k) in new[] { (12.6f, 31.6f, 20f, 0), (-12.8f, 32.4f, -20f, 1), (30.6f, 32f, 80f, 1), (38f, 19.6f, 10f, 0), (57.6f, 20.6f, 0f, 1), (39.6f, -11f, 30f, 0), (57f, -12.6f, 60f, 1), (-39.6f, -11f, -30f, 1), (-57f, -12.8f, 0f, 0), (6.6f, -37.4f, 0f, 1), (25.4f, -30.6f, 40f, 0), (-25.8f, -30f, -40f, 1), (38f, -21.6f, 0f, 0), (-38.4f, -21.6f, 0f, 0), (17f, -45f, 0f, 1), (-17f, -45f, 0f, 0), (47.6f, 34f, 0f, 1), (-57f, 26f, 0f, 1), (27f, 47.6f, 0f, 0), (-27f, 47.4f, 0f, 1) }) Put(k == 0 ? pile : pile2, x, z, yaw, 1.2f);
            foreach (var (x, z) in new[] { (3f, -29.6f), (-3f, -29.6f), (3.2f, -46f), (-3.2f, -46f) }) { var kit = new Kit(); Brazier(kit, Vector3.zero, 1.2f); kit.Put("Ember Brazier", Group("Brazier", t, At(x, z, 0.6f)), true); }

            // 깃발 줄: 광장 기둥과 큰길 위
            var flags = new Kit();
            string[] tones = { "E8503C", "F6B73C", "FFF1D0", "4F9C94", "D9708A" };
            float[] poles = { 10f, 40f, 70f, 110f, 140f, 170f, 201f, 243f, 297f, 339f }; // 다리 다섯 곳 앞은 비운다
            for (int i = 0; i < 10; i++)
            {
                var p = Arm(16.3f, poles[i]);
                flags.Use("wood").Tint("5A3D33").Rod(V(p.x, plaza - 0.4f, p.y), V(p.x, plaza + 5.4f, p.y), 0.12f, 0.08f, 8).Use("paint").Tint("C77B45").Ball(V(p.x, plaza + 5.5f, p.y), 0.18f, 8, 6);
                Bunting(flags, V(p.x, plaza + 5.2f, p.y), V(p.x * 0.05f, plaza + 9.4f, p.y * 0.05f), 0.5f, tones);
                var q = Arm(16.3f, poles[(i + 1) % 10]); Bunting(flags, V(p.x, plaza + 5.1f, p.y), V(q.x, plaza + 5.1f, q.y), 0.35f, tones);
            }
            foreach (float x in new[] { 40f, 48.6f, -41f, -49f, -57f })
            {
                foreach (int s in new[] { -1, 1 }) flags.Use("wood").Tint("5A3D33").Rod(V(x, plaza - 0.4f, -2.2f + s * 3.5f), V(x, plaza + 5.2f, -2.2f + s * 3.5f), 0.1f, 0.07f, 7);
                Bunting(flags, V(x, plaza + 5f, -5.7f), V(x, plaza + 5f, 1.3f), 0.35f, tones);
            }
            foreach (var (a, b) in new[] { (V(3.6f, 0, -33f), V(-3.6f, 0, -33f)), (V(3.6f, 0, -40f), V(-3.6f, 0, -40f)) })
            {
                flags.Use("wood").Tint("5A3D33").Rod(a + V(0, plaza - 0.4f, 0), a + V(0, plaza + 5f, 0), 0.1f, 0.07f, 7).Rod(b + V(0, plaza - 0.4f, 0), b + V(0, plaza + 5f, 0), 0.1f, 0.07f, 7);
                Bunting(flags, a + V(0, plaza + 4.8f, 0), b + V(0, plaza + 4.8f, 0), 0.35f, tones);
            }
            flags.Put("Ember Flags", Group("Flags", t), true);

            HotSpring(t, At(-56f, 18f, 3f));
            foreach (var (x, z, yaw, size) in new[] { (28f, -4f, 250f, 1.4f), (-30f, 0f, 80f, 1.3f), (13f, 27.8f, 210f, 1.3f), (4f, -24f, 20f, 1.5f), (47f, -4.4f, 280f, 1.2f), (-46f, 12.6f, 120f, 1.3f) }) Set(M.VolcanoSnail(), t, At(x, z, 0.8f), size, yaw);
        }

        // 축대, 계단, 용암 물길과 다리
        static void HearthFrame(Transform t, float plaza, float middle)
        {
            var line = new List<(Vector2 at, Vector2 up)>();
            bool Gap(Vector2 p) => Mathf.Abs(Mathf.Abs(p.x) - 34f) < 4.1f && (p.y < 20f && p.y > 3f || p.y > 21f && p.y < 39f);
            void Arc(float r, float from, float to, Func<Vector2, bool> skip = null)
            {
                int n = Mathf.RoundToInt((to - from) * Mathf.Deg2Rad * r / 2.1f);
                for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, (i + 0.5f) / n) * Mathf.Deg2Rad; var up = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); if (!Gap(up * r) && (skip == null || !skip(up * r))) line.Add((up * r, up)); }
            }
            void Straight(Vector2 a, Vector2 b, Vector2 up)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.1f));
                for (int i = 0; i < n; i++) { var p = Vector2.Lerp(a, b, (i + 0.5f) / n); if (!Gap(p)) line.Add((p, up)); }
            }
            Arc(25f, 17f, 163f, p => Mathf.Abs(p.x) < 1.9f);
            foreach (int s in new[] { -1, 1 })
            {
                Straight(new Vector2(s * 24.4f, 7f), new Vector2(s * 29.9f, 7f), Vector2.up);
                Straight(new Vector2(s * 38.1f, 7f), new Vector2(s > 0 ? 61.5f : -69f, 7f), Vector2.up);
                Straight(new Vector2(s * 38.1f, 25f), new Vector2(s * 63f, 25f), Vector2.up);
                if (s > 0) Arc(43f, 45f, 71f); else Arc(43f, 109f, 135f);
                Straight(new Vector2(s * 13f, 42f), new Vector2(s * 13f, 54f), new Vector2(s, 0f));
            }
            Straight(new Vector2(-13f, 54f), new Vector2(13f, 54f), Vector2.up);
            foreach (var (x, z0, z1) in new[] { (-34f, 7.2f, 19f), (34f, 7.2f, 19f), (-34f, 25.2f, 37f), (34f, 25.2f, 37f) })
                foreach (int s in new[] { -1, 1 }) for (float z = z0; z < z1; z += 2.1f) line.Add((new Vector2(x + s * 4.6f, z), new Vector2(s, 0f)));
            var walls = new Kit();
            Rampart(walls, t, line, 7);
            walls.Put("Ember Ramparts", Group("Ramparts", t), true);
            float Px(float x) => 300f + x / U; float Py(float z) => 592f - z / U;
            Steps(t, "Ember Steps", new[] { (Px(-34f), Py(5.4f), Py(19f)), (Px(34f), Py(5.4f), Py(19f)), (Px(-34f), Py(23f), Py(37f)), (Px(34f), Py(23f), Py(37f)) });

            // 광장을 두르는 용암 고리
            var kit = new Kit();
            float[] bridges = { -5.7f, 185.7f, -90f, -36f, -144f };
            foreach (float r in new[] { 17.75f, 22.25f })
            {
                int n = Mathf.RoundToInt(r * Mathf.PI * 2f / 1.45f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    var p = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                    if (bridges.Any(b => Mathf.Abs(Mathf.DeltaAngle(a, b)) * Mathf.Deg2Rad * r < 2.6f)) continue;
                    if (r > 20f && (p.x < 0f && Mathf.Abs(p.y - 3f) < 1.5f || p.y > 0f && Mathf.Abs(p.x) < 1.5f)) continue;
                    Curb(kit, p, 90f - a, 1.5f, plaza, i);
                }
            }
            foreach (float b in bridges) { var p = new Vector2(Mathf.Cos(b * Mathf.Deg2Rad), Mathf.Sin(b * Mathf.Deg2Rad)) * 20f; HumpBridge(kit, V(p.x, plaza, p.y), 90f - b, 8.4f, 4.2f, 1.25f); }
            // 서쪽으로 빠지는 물길
            for (int i = 0; i < 32; i++)
            {
                float x = -23.2f - i * 1.5f;
                foreach (int s in new[] { -1, 1 }) if (Mathf.Abs(x + 34f) > 2.8f) Curb(kit, new Vector2(x, 3f + s * 1.65f), 0f, 1.5f, plaza, i);
            }
            HumpBridge(kit, V(-34f, plaza, 3f), 0f, 6.2f, 4.2f, 1.2f);
            // 화덕 앞 물길과 떨어지는 자리의 돌틀
            for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) { float z = 35.2f - i * 1.5f; if (Mathf.Abs(z - 31f) > 2.2f) Curb(kit, new Vector2(s * 1.4f, z), 90f, 1.5f, middle, i); }
            HumpBridge(kit, V(0f, middle, 31f), 90f, 5.8f, 3.6f, 1.15f);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 7; i++) kit.Use("stone").Tint(i % 2 == 0 ? "6A5B63" : "54474F").Box(V(s * (2.2f + 0.05f * (i % 2)), plaza - 0.2f + i * 0.9f, 23.9f), V(1.3f, 0.92f, 2f), default, 0.08f);
            kit.Tint("8B7A80").Box(V(0f, plaza + 6.2f, 23.9f), V(6.4f, 0.7f, 2.2f), default, 0.1f).Tint("3B313A").Extrude(V(0f, plaza + 7.4f, 23.6f), Kit.Disc(1.1f, 20), 0.6f, default, 0.08f);
            kit.Within(V(0f, plaza + 7.4f, 23.54f), 180f, () => kit.Use("bright#FFB54A").Tube(Enumerable.Range(0, 30).Select(i => { float q = i / 29f, a = q * 2.2f * Mathf.PI * 2f, r = 0.06f + 0.74f * q; return V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); }).ToArray(), q => Mathf.Lerp(0.05f, 0.09f, q), 6));
            kit.Put("Ember Canals", Group("Canals", t), true);

            var lava = new LavaSheet();
            lava.Ribbon(Enumerable.Range(0, 97).Select(i => { float a = (-5.7f + i * 3.75f) * Mathf.Deg2Rad; return V(Mathf.Cos(a) * 20f, plaza + 0.42f, Mathf.Sin(a) * 20f); }).ToList(), _ => 1.9f, 0.86f, 0.86f, 0.3f, 6, 126f);
            var river = LavaPlan.rivers.First(r => r.name == "south");
            int end = Enumerable.Range(0, river.x.Length).OrderBy(i => (new Vector2(river.x[i], river.z[i]) - new Vector2(t.position.x - 78f, t.position.z + 3f)).sqrMagnitude).First();
            float into = river.x[end] - t.position.x + river.w[end] * 0.6f, down = river.y[end] + 0.1f;
            var west = Enumerable.Range(0, 34).Select(i => V(-20.4f - i * 1.5f, plaza + 0.4f, 3f)).ToList();
            float edge = west[west.Count - 1].x;
            west.AddRange(new[] { V(edge - 0.7f, plaza + 0.3f, 3f), V(edge - 1.3f, plaza - 0.2f, 3f), V(edge - 1.8f, Mathf.Lerp(plaza, down, 0.5f), 3f), V(edge - 2.3f, down + 0.5f, 3f), V(Mathf.Min(edge - 3.2f, into), down, 3f) });
            lava.Ribbon(west, _ => 1.3f, 0.86f, 0.6f, 0.2f, 5);
            lava.Ribbon(new List<Vector3> { V(0f, middle + 0.9f, 37.2f), V(0f, middle + 0.72f, 36f), V(0f, middle + 0.46f, 35f), V(0f, middle + 0.44f, 33f), V(0f, middle + 0.44f, 31f), V(0f, middle + 0.44f, 29f), V(0f, middle + 0.44f, 27f), V(0f, middle + 0.44f, 25f), V(0f, middle + 0.3f, 24.1f), V(0f, middle - 0.4f, 23.5f), V(0f, plaza + 2.4f, 23.1f), V(0f, plaza + 1.1f, 22.85f), V(0f, plaza + 0.5f, 22.3f), V(0f, plaza + 0.45f, 20.6f) }, _ => 1.05f, 1f, 1f, 0.15f, 5);
            lava.Put("Ember Lava", t);
            foreach (float a in new[] { 30f, 90f, 150f, 215f, 270f, 325f }) Lamp(t, V(Mathf.Cos(a * Mathf.Deg2Rad) * 20f, plaza + 2f, Mathf.Sin(a * Mathf.Deg2Rad) * 20f), Big.Hex("FF6A20"), 13f, 8f);
            Lamp(t, V(-48f, plaza + 2f, 3f), Big.Hex("FF6A20"), 14f, 8f);
            Sparks(t, V(0f, plaza + 1.4f, 22.4f), V(3f, 1.4f, 1.6f), Palette.Fire, 12f, 0.16f, 1.4f, 3f);
        }

        // 화산 비탈의 용암을 큰 화덕까지 나르는 돌다리 물길
        static void Aqueduct(Transform t, Vector3 to)
        {
            var river = LavaPlan.rivers.First(r => r.name == "south");
            int k = Enumerable.Range(0, river.x.Length).OrderBy(i => Mathf.Abs(river.y[i] - (to.y + 4.6f))).First();
            Vector3 from = V(river.x[k], river.y[k] - 0.05f, river.z[k]) - t.position, way = Flat(to - from), along = way.normalized;
            float length = way.magnitude, yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            var kit = new Kit();
            float Y(float s) => Mathf.Lerp(from.y, to.y, s / length);
            float Land(float s) { var w = t.position + from + along * s; return WorldLayout.Height(w.x, w.z); }
            float first = river.w[k] * 0.55f;
            int n = Mathf.RoundToInt((length - first) / 1.5f);
            for (int i = 0; i < n; i++)
            {
                float s = first + (i + 0.5f) * (length - first) / n, y = Y(s);
                kit.Within(V(from.x, 0f, from.z) + along * s, yaw, () =>
                {
                    kit.Use("stone").Tint(i % 2 == 0 ? "5A4B54" : "4B3F49").Box(V(0f, y - 0.62f, 0f), V(3.7f, 0.7f, 1.52f), default, 0.05f);
                    foreach (int e in new[] { -1, 1 }) { kit.Tint(i % 2 == 0 ? "6A5B63" : "5E5059").Box(V(e * 1.5f, y + 0.02f, 0f), V(0.7f, 0.9f, 1.5f), default, 0.06f); kit.Tint(i % 3 == 0 ? "8B7A80" : "76676E").Box(V(e * 1.5f, y + 0.5f, 0f), V(0.95f, 0.22f, 1.48f), default, 0.05f); }
                });
            }
            // 기둥과 아치
            int spans = Mathf.Max(3, Mathf.RoundToInt((length - 8f) / 10.5f));
            float wide = (length - 8f) / spans;
            for (int i = 0; i <= spans; i++)
            {
                float s = 5f + i * wide, land = Land(s), y = Y(s) - 0.95f;
                var w = t.position + from + along * s;
                if (y - land < 1f) continue;
                if (WorldLayout.SurfaceAt(w.x, w.z) == Surface.Road || i == spans) continue;
                kit.Within(V(from.x, 0f, from.z) + along * s, yaw, () =>
                {
                    int rows = Mathf.Max(2, Mathf.RoundToInt((y - land + 1.2f) / 1f));
                    float h = (y - land + 1.2f) / rows;
                    for (int r = 0; r < rows; r++) kit.Use("stone").Tint(r % 2 == 0 ? "5E5059" : "4B3F49").Box(V(0f, land - 1.2f + (r + 0.5f) * h, 0f), V(3f - r * 0.04f, h * 0.985f, 2.1f - r * 0.04f), default, 0.08f);
                    kit.Tint("8B7A80").Box(V(0f, y - 0.1f, 0f), V(3.5f, 0.4f, 2.7f), default, 0.07f);
                });
            }
            for (int i = 0; i < spans; i++)
                for (int c = 0; c < 9; c++)
                {
                    float u = (c + 0.5f) / 9f * 2f - 1f, s = 5f + (i + 0.5f + u * 0.42f) * wide, y = Y(s) - 0.95f, deep = 0.45f + 2.7f * (1f - Mathf.Sqrt(1f - u * u * 0.98f));
                    if (y - deep < Land(s) + 0.4f) continue;
                    kit.Within(V(from.x, 0f, from.z) + along * s, yaw, () => kit.Use("stone").Tint(c % 2 == 0 ? "6A5B63" : "54474F").Box(V(0f, y - deep / 2f, 0f), V(2.9f, deep, wide * 0.86f / 9f), default, 0.05f));
                }
            // 물길 시작의 수문
            kit.Within(V(from.x, from.y, from.z) + along * (first + 1.6f), yaw, () =>
            {
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) kit.Use("stone").Tint(i % 2 == 0 ? "5A4B54" : "433741").Box(V(e * 2.4f, -1.6f + i * 1.1f, 0f), V(1.5f, 1.12f, 1.7f), V(0f, i * 2f, 0f), 0.1f);
                kit.Tint("8B7A80").Box(V(0f, 3.9f, 0f), V(6.4f, 0.6f, 1.9f), default, 0.1f);
                kit.Use("paint").Tint("2E252C").Box(V(0f, 2.5f, 0f), V(3.1f, 2.4f, 0.24f), default, 0.04f).Tint("C77B45").Ring(V(0f, 4.9f, 0f), 0.62f, 0.1f, V(90f, 0f, 0f), 18, 7).Rod(V(-0.6f, 4.9f, 0f), V(0.6f, 4.9f, 0f), 0.05f, 0.05f, 5).Rod(V(0f, 4.3f, 0f), V(0f, 5.5f, 0f), 0.05f, 0.05f, 5);
            });
            kit.Put("Lava Aqueduct", Group("Lava Aqueduct", t), true);
            var lava = new LavaSheet();
            int m = Mathf.RoundToInt(length / 1.2f);
            lava.Ribbon(Enumerable.Range(0, m + 1).Select(i => from + along * (length * i / m) + V(0f, Y(length * i / m) - from.y + 0.12f, 0f)).ToList(), i => i < 3 ? 1.6f : 1.05f, 0.95f, 1f, 0.12f, 5);
            lava.Put("Aqueduct Lava", t);
        }

        [MenuItem("TinyWorld/온천 다시 만들기")]
        static void SpringOnly()
        {
            Big.Begin();
            var t = new GameObject("온천").transform;
            HotSpring(t, Vector3.zero);
            UnityEngine.Object.DestroyImmediate(t.gameObject);
            AssetDatabase.SaveAssets();
        }

        static void HotSpring(Transform t, Vector3 at)
        {
            var spa = Kit.Model("Hot Spring", kit =>
            {
                // 돌을 두른 탕. 바닥에는 납작한 자갈이 깔려 물 밑으로 비친다. rim은 물가 돌의 높이, level은 물 높이
                void Pool(Vector3 p, float r, float floor, float level, int stones, int seed) => kit.Within(p, 0f, () =>
                {
                    var random = new System.Random(seed);
                    float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                    kit.Use("stone").Surface(72, 14, (u, v) => { float a = u * Mathf.PI * 2f, k = r * 1.04f * v; return V(Mathf.Sin(a) * k, floor + (level - floor + 0.05f) * Mathf.Pow(v, 7f), Mathf.Cos(a) * k); }, (u, v) => Color.Lerp(Kit.Hex("5E7472"), Kit.Hex("C9BFAE"), v * v), true, false, 1);
                    for (int i = 0; i < r * r * 2.3f; i++)
                    {
                        float a = i * 137.5f, far = r * 0.86f * Mathf.Sqrt((i + 0.5f) / (r * r * 2.3f)), size = Next(0.2f, 0.46f);
                        kit.Use("shell").Tint(i % 4 == 0 ? "D8CDB8" : i % 4 == 1 ? "9FB0AA" : i % 4 == 2 ? "B8A695" : "7F918E").Ball(Quaternion.Euler(0, a, 0) * V(0, floor + 0.01f, far), V(size, Next(0.05f, 0.1f), size * Next(0.7f, 1f)), V(0, Next(0f, 180f), 0), 20, 9);
                    }
                    kit.Use("spring").Surface(72, 1, (u, v) => { float a = u * Mathf.PI * 2f; return V(Mathf.Sin(a) * r * v, level, Mathf.Cos(a) * r * v); }, null, true, false, 1);
                    for (int i = 0; i < stones; i++)
                    {
                        float a = (i + Next(-0.18f, 0.18f)) * 360f / stones, size = Next(0.86f, 1.22f);
                        string low = i % 3 == 0 ? "6E6169" : i % 3 == 1 ? "5F545C" : "7A6A68", high = i % 3 == 0 ? "C4B7B4" : i % 3 == 1 ? "A99CA0" : "B9A598";
                        kit.Use("stone").Rock(Quaternion.Euler(0, a, 0) * V(0, level * 0.55f, r * 1.05f), V(r * 3.5f / stones, level * 0.5f + 0.2f, 0.62f) * size, low, high, seed * 40 + i, V(Next(-6f, 6f), a, Next(-5f, 5f)), 0.09f, i % 5 == 2 ? "7C9A4E" : null, 30, 20);
                        if (i % 2 == 0) kit.Use("stone").Rock(Quaternion.Euler(0, a + 180f / stones, 0) * V(0, level * 0.2f, r * 1.05f + 0.62f), V(0.42f, 0.34f, 0.36f) * size, low, high, seed * 70 + i, V(0, Next(0f, 180f), 0), 0.12f, null, 22, 14);
                    }
                });
                Pool(V(0, 0, 0), 5.2f, 0.05f, 0.62f, 19, 4);
                Pool(V(5.4f, 0, -4.4f), 2.6f, 0.45f, 1.05f, 12, 9);
                // 탕 안에 솟은 바위. 기대어 쉬기 좋다
                kit.Use("stone").Rock(V(-2.05f, 0.42f, -1.25f), V(0.95f, 0.72f, 0.8f), "5F545C", "C4B7B4", 77, V(4f, 30f, -5f), 0.09f, "7C9A4E", 40, 26).Rock(V(-1.05f, 0.24f, -1.75f), V(0.5f, 0.42f, 0.46f), "6E6169", "B9A598", 78, V(0, 80f, 6f), 0.1f, null, 30, 20);
                // 윗탕의 물이 대나무를 타고 아랫탕으로 떨어진다
                kit.Within(Vector3.zero, 0f, () =>
                {
                    Vector3 from = V(4.35f, 1.62f, -3.55f), to = V(2.55f, 1.3f, -2.1f), along = (to - from).normalized;
                    kit.Use("wood").Tint("9DB45E").Rod(from, to, 0.19f, 0.19f, 28);
                    foreach (float k in new[] { 0.06f, 0.5f, 0.92f }) kit.Tint("7F9648").Tube(new[] { Vector3.Lerp(from, to, k) - along * 0.035f, Vector3.Lerp(from, to, k) + along * 0.035f }, q => 0.21f, 28);
                    kit.Use("paint").Tint("3E4A2C").Tube(new[] { to - along * 0.01f, to + along * 0.012f }, q => 0.15f, 24);
                    foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5638").Rod(V(3.25f, 0.2f, -2.65f) + V(0.62f, 0, 0.78f) * (0.42f * s), V(3.25f, 1.55f, -2.65f) - V(0.62f, 0, 0.78f) * (0.16f * s), 0.06f, 0.05f, 16);
                    var way = V(along.x, 0, along.z).normalized;
                    kit.Use("spring").Tube(Enumerable.Range(0, 12).Select(i => { float q = i / 11f; return to + way * (0.5f * q) + V(0, -0.68f * q * q, 0); }).ToArray(), q => 0.13f + 0.05f * q, 24);
                });
                // 나무 발판
                for (int i = 0; i < 9; i++) kit.Use("wood").Tint(i % 3 == 0 ? "A87A50" : i % 3 == 1 ? "B98A5E" : "9C6F48").Box(V(-3.6f + i * 0.64f, 0.12f, -7.2f), V(0.6f, 0.2f, 2.4f), V(0, (i * 5 % 3 - 1) * 0.5f, 0), 0.035f);
                kit.Within(V(-6.8f, 0.2f, -3.2f), -45f, () =>
                {
                    foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("6E472D").Rod(V(1.3f * s, 0, 0), V(1.3f * s, 1.7f, 0), 0.07f, 0.06f, 18);
                    kit.Rod(V(-1.5f, 1.62f, 0), V(1.5f, 1.62f, 0), 0.055f, 0.055f, 18);
                    foreach (var (x, c) in new[] { (-0.8f, "FFF7EC"), (0.05f, "FF9D8A"), (0.85f, "8FD3E8") }) kit.Use("paint").Tint(c).Box(V(x, 1.2f, 0), V(0.62f, 0.9f, 0.12f), default, 0.03f);
                });
                // 온천 정자
                kit.Within(V(0f, 0f, 0f), 0f, () =>
                {
                    foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) kit.Use("wood").Tint("5A3D33").Box(V(s * 2.6f, 1.7f, 6.4f + e * 1.2f), V(0.26f, 3.6f, 0.26f), default, 0.04f);
                    TileRoof(kit, V(0f, 3.4f, 6.4f), 6.8f, 4.4f, 1.6f, "3F8078", 91, "3A2E38", 4);
                });
            }, true, p => { Smoke(p, V(0, 1.1f, 0), 2.6f, Color.white.Alpha(0.24f), 6f, 0.8f, V(7f, 0.2f, 7f), 5f); Lamp(p, V(0, 2.5f, 0), Big.Hex("7FE6E6"), 12f, 4f); });
            Set(spa, t, at, 1f, 0f);
        }
    }
}
