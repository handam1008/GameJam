using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    /// <summary>
    /// 상자, 채집물, 이정표 건물의 모델. 이슬 초원 마을과 같은 나무, 돌, 물감 재질과 같은 나무, 바위 모델을 쓴다.
    /// 크기와 놓이는 자리는 예전 모델과 같다.
    /// </summary>
    static class MeadowProps
    {
        const string Metal = "D9A441", MetalDark = "8A6430", Timber = "7A5233", TimberDark = "5A3A26", Plank = "A8713F";

        static void Put(Transform t, string name, Action<Kit> build)
        {
            var kit = new Kit();
            build(kit);
            kit.Put(name, t);
        }

        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        static Vector3 Around(float degrees, float radius, float y = 0f) => Quaternion.Euler(0f, degrees, 0f) * V(0, y, radius);

        // 초원의 나무와 풀 모델을 원하는 크기로 세운다
        static void Grow(Transform t, string name, float size, Vector3 at = default, float yaw = 0f)
        {
            var bounds = FloraBuilder.KindOf(name).mesh.bounds.size;
            FloraBuilder.Plant(name, t, size / Mathf.Max(bounds.x, bounds.y, bounds.z));
            var plant = t.GetChild(t.childCount - 1);
            plant.localPosition = at;
            plant.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // 가운데가 도톰하고 끝이 뾰족한 잎이나 꽃잎
        static void Blade(Kit kit, Vector3 from, float yaw, float length, float width, float rise, float bend, string low, string high, float thick = 0.12f, int along = 12)
        {
            var spin = Quaternion.Euler(0f, yaw, 0f);
            Color a = Kit.Hex(low), b = Kit.Hex(high);
            Vector3 Spine(float v)
            {
                float angle = (rise - bend * v) * Mathf.Deg2Rad;
                return V(0, Mathf.Sin(angle), Mathf.Cos(angle)) * length * v;
            }
            kit.Surface(12, along, (u, v) =>
            {
                float turn = u * Mathf.PI * 2f, wide = width * 0.5f * (0.16f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.1f + v * 0.9f))), 0.75f)) * (v > 0.97f ? 0.2f : 1f);
                var way = (Spine(Mathf.Min(1f, v + 0.02f)) - Spine(Mathf.Max(0f, v - 0.02f))).normalized;
                var up = Vector3.Cross(way, Vector3.right).normalized;
                if (up.y < 0f && Mathf.Abs(way.y) < 0.98f) up = -up;
                return from + spin * (Spine(v) + Vector3.right * Mathf.Cos(turn) * wide + up * (Mathf.Sin(turn) * wide * thick + Mathf.Cos(turn) * Mathf.Cos(turn) * wide * 0.25f));
            }, (u, v) => Shade(Color.Lerp(a, b, v), 0.94f + 0.1f * Mathf.Cos(u * Mathf.PI * 4f)));
        }

        // ---------- 보물상자 ----------

        // 뚜껑은 몸통 뒤쪽 윗변의 경첩에 매달려 그 축으로 돌아간다
        static readonly Vector3 Hinge = V(0, 0.655f, -0.43f);
        const float LidOpen = -112f;

        public static void Chest(Transform t, bool open)
        {
            Put(t, "Chest Body", ChestBody);
            var lid = Group("Lid", t, Hinge, V(open ? LidOpen : 0f, 0, 0));
            Put(lid, "Chest Lid", ChestLid);
            if (!open) return;
            Put(Group("Loot", t), "Chest Loot", ChestLoot);
            lid.gameObject.AddComponent<TinyWorld.ChestLid>().open = LidOpen;
        }

        static void Strap(Kit kit, Vector3 center, Vector3 size, int rivets, Vector3 way, Vector3 face)
        {
            kit.Use("paint").Tint(Metal).Box(center, size, default, 0.008f);
            for (int i = 0; i < rivets; i++) kit.Tint("F2CE78").Ball(center + way * ((i + 0.5f) / rivets - 0.5f) + face, 0.02f, 10, 6);
        }

        static void ChestBody(Kit kit)
        {
            string[] boards = { "9C673B", "AD7644", "91603A" };
            for (int i = 0; i < 3; i++)
            {
                float y = 0.15f + i * 0.19f;
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Use("wood").Tint(boards[(i + (s + 1) / 2) % 3]).Box(V(0, y, 0.385f * s), V(1.24f, 0.184f, 0.07f), default, 0.014f);
                    kit.Tint(boards[(i + 1) % 3]).Box(V(0.6f * s, y, 0), V(0.07f, 0.184f, 0.72f), default, 0.014f);
                }
            }
            kit.Use("wood").Tint(TimberDark).Box(V(0, 0.08f, 0), V(1.2f, 0.06f, 0.76f), default, 0f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint(TimberDark).Box(V(0, 0.055f, 0.41f * s), V(1.36f, 0.11f, 0.08f), default, 0.02f).Box(V(0.65f * s, 0.055f, 0), V(0.08f, 0.11f, 0.86f), default, 0.02f);
                kit.Tint(Timber).Box(V(0, 0.632f, 0.395f * s), V(1.3f, 0.045f, 0.1f), default, 0.012f).Box(V(0.61f * s, 0.632f, 0), V(0.1f, 0.045f, 0.72f), default, 0.012f);
                foreach (int e in new[] { -1, 1 })
                {
                    // 모서리를 감싼 쇠
                    Strap(kit, V(0.632f * s, 0.34f, 0.355f * e), V(0.028f, 0.56f, 0.13f), 3, V(0, 0.56f, 0), V(0.016f * s, 0, 0));
                    Strap(kit, V(0.58f * s, 0.34f, 0.425f * e), V(0.13f, 0.56f, 0.028f), 3, V(0, 0.56f, 0), V(0, 0, 0.016f * e));
                }
                Strap(kit, V(0.3f * s, 0.34f, 0.425f), V(0.1f, 0.56f, 0.024f), 3, V(0, 0.56f, 0), V(0, 0, 0.014f));
                Strap(kit, V(0.3f * s, 0.34f, -0.425f), V(0.1f, 0.6f, 0.024f), 3, V(0, 0.56f, 0), V(0, 0, -0.014f));
                // 옆 손잡이
                kit.Tint(MetalDark).Ball(V(0.645f * s, 0.43f, 0.1f), 0.032f, 10, 6).Ball(V(0.645f * s, 0.43f, -0.1f), 0.032f, 10, 6);
                kit.Tint(Metal).Tube(Enumerable.Range(0, 11).Select(i => { float a = Mathf.PI * i / 10f; return V((0.655f + 0.045f * Mathf.Sin(a)) * s, 0.43f - 0.1f * Mathf.Sin(a), 0.1f * Mathf.Cos(a)); }).ToArray(), _ => 0.017f, 8);
            }
            // 자물쇠판
            kit.Use("paint").Tint(MetalDark).Box(V(0, 0.47f, 0.428f), V(0.25f, 0.28f, 0.03f), default, 0.02f);
            kit.Tint(Metal).Box(V(0, 0.47f, 0.442f), V(0.2f, 0.23f, 0.03f), default, 0.02f);
            kit.Tint("2E1F18").Ball(V(0, 0.46f, 0.458f), V(0.03f, 0.03f, 0.008f), default, 12, 6).Box(V(0, 0.415f, 0.458f), V(0.022f, 0.07f, 0.012f), default, 0.003f);
            // 경첩의 아래쪽 절반
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint(MetalDark).Rod(Hinge + V(0.3f * s - 0.1f, 0, 0), Hinge + V(0.3f * s - 0.035f, 0, 0), 0.03f, 0.03f, 12);
                kit.Rod(Hinge + V(0.3f * s + 0.035f, 0, 0), Hinge + V(0.3f * s + 0.1f, 0, 0), 0.03f, 0.03f, 12);
            }
        }

        // 경첩이 원점. 앞(+z)으로 0.86만큼 뻗은 둥근 뚜껑
        static void ChestLid(Kit kit)
        {
            const float deep = 0.43f, high = 0.31f, foot = 0.075f;
            Vector3 On(float a, float x, float lift) { float r = a * Mathf.Deg2Rad; return V(x, foot + Mathf.Sin(r) * (high + lift), deep - Mathf.Cos(r) * (deep - 0.01f + lift)); }
            void Arc(float x, float wide, float lift, float thick, int parts, string[] tones)
            {
                for (int i = 0; i < parts; i++)
                {
                    Vector3 a = On(i * 180f / parts, x, lift), b = On((i + 1) * 180f / parts, x, lift), way = b - a;
                    kit.Tint(tones[i % tones.Length]).Box((a + b) / 2f, V(wide, thick, way.magnitude + thick * 0.55f), V(Mathf.Atan2(-way.y, way.z) * Mathf.Rad2Deg, 0, 0), thick * 0.2f);
                }
            }
            kit.Use("wood");
            Arc(0f, 1.24f, -0.03f, 0.06f, 9, new[] { "9C673B", "AD7644", "91603A", "A46D3F" });
            var half = Enumerable.Range(0, 17).Select(i => { float a = Mathf.PI * i / 16f; return new Vector2(Mathf.Cos(a) * (deep - 0.045f), Mathf.Sin(a) * (high - 0.035f)); }).ToArray();
            foreach (float x in new[] { -0.61f, 0.55f }) kit.Tint("8A5B36").Extrude(V(x, foot, deep), half, 0.06f, V(0, 90, 0), 0.006f, true);
            foreach (float z in new[] { 0.04f, 0.82f }) kit.Tint(Timber).Box(V(0, 0.045f, z), V(1.3f, 0.08f, 0.09f), default, 0.014f);
            foreach (int s in new[] { -1, 1 }) kit.Tint(Timber).Box(V(0.6f * s, 0.045f, deep), V(0.1f, 0.08f, 0.72f), default, 0.014f);
            kit.Use("paint");
            foreach (float x in new[] { -0.6f, -0.3f, 0.3f, 0.6f })
            {
                float wide = Mathf.Abs(x) > 0.5f ? 0.09f : 0.1f;
                Arc(x, wide, 0.012f, 0.026f, 18, new[] { Metal });
                foreach (float z in new[] { -0.004f, 0.866f }) kit.Tint(Metal).Box(V(x, 0.045f, z), V(wide, 0.085f, 0.024f), default, 0.006f);
                foreach (float a in new[] { 25f, 60f, 90f, 120f, 155f }) kit.Tint("F2CE78").Ball(On(a, x, 0.026f), 0.02f, 10, 6);
            }
            // 걸쇠와 고리
            kit.Tint(MetalDark).Box(V(0, 0f, 0.884f), V(0.12f, 0.2f, 0.024f), default, 0.012f);
            kit.Tint(Metal).Box(V(0, 0.02f, 0.894f), V(0.085f, 0.14f, 0.02f), default, 0.01f).Ring(V(0, -0.035f, 0.912f), 0.036f, 0.011f, V(90, 0, 0), 18, 8);
            // 경첩의 위쪽 절반: 몸통 쪽 마디 사이에 끼운다
            foreach (int s in new[] { -1, 1 }) kit.Tint(Metal).Rod(V(0.3f * s - 0.034f, 0, 0), V(0.3f * s + 0.034f, 0, 0), 0.034f, 0.034f, 12);
        }

        static void ChestLoot(Kit kit)
        {
            var random = new System.Random(12);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float Heap(float x, float z) => 0.5f + 0.15f * Mathf.Exp(-(x * x * 3.4f + z * z * 6f)) + 0.03f * Mathf.Sin(x * 9f + z * 5f);
            kit.Use("paint").Surface(26, 18, (u, v) => { float x = (u - 0.5f) * 1.14f, z = (v - 0.5f) * 0.7f; return V(x, Heap(x, z), z); }, (u, v) => Shade(Kit.Hex("C98F2E"), 0.75f + 0.35f * Mathf.PerlinNoise(u * 14f, v * 9f)), false, false, 1);
            kit.Use("soft#F4BE45");
            for (int i = 0; i < 74; i++)
            {
                float x = R(-0.52f, 0.52f), z = R(-0.31f, 0.31f);
                kit.Tint(i % 4 == 0 ? "FFE9A8" : "FFFFFF").Lathe(V(x, Heap(x, z) + R(0f, 0.022f), z), 16, new[] { Kit.P(0f, 0f), Kit.P(0.05f, 0f), Kit.P(0.058f, 0.006f), Kit.P(0.058f, 0.013f), Kit.P(0.05f, 0.018f), Kit.P(0.042f, 0.014f), Kit.P(0f, 0.014f) }, null, V(R(-38f, 38f), R(0f, 360f), R(-38f, 38f)));
            }
            var gems = new[] { ("gem#E2455E", "B02742", "FF8A9A"), ("gem#3E9BE0", "2468B0", "A6DCFF"), ("gem#4FBF7C", "2A8A52", "B4F0C4"), ("gem#A86BE8", "7440B4", "DDB8FF") };
            for (int i = 0; i < 8; i++)
            {
                var (skin, low, high) = gems[i % 4];
                float x = -0.44f + i * 0.125f, z = R(-0.2f, 0.24f);
                kit.Use(skin).Crystal(V(x, Heap(x, z) - 0.01f, z), 0.05f, 0.13f, low, high, i + 3, V(R(-50f, 50f), R(0f, 360f), R(-50f, 50f)), 6, 0.55f);
            }
            kit.Use("soft#FFF1E4").Tint("FFFFFF");
            for (int i = 0; i < 13; i++) { float a = i * 0.24f - 1.4f, x = 0.2f + Mathf.Sin(a) * 0.24f, z = 0.05f + Mathf.Cos(a) * 0.2f; kit.Ball(V(x, Heap(x, z) + 0.035f, z), 0.025f, 12, 8); }
        }

        // ---------- 채집물 ----------

        static void Toadstool(Kit kit, Vector3 at, float height, float radius, string cap, int seed, float lean = 0f)
        {
            var top = at + V(lean, height * 0.68f, 0);
            kit.Use("paint").Surface(20, 14, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = radius * (0.3f + 0.16f * Mathf.Pow(1f - v, 2.4f) + 0.03f * Mathf.Sin(v * 9f)) * (1f + 0.03f * Mathf.Sin(a * 5f));
                return Vector3.Lerp(at, top, v) + V(lean * -0.35f * Mathf.Sin(v * Mathf.PI), 0, 0) + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            }, (u, v) => Shade(Color.Lerp(Kit.Hex("D9C6A2"), Kit.Hex("FFF6E4"), Mathf.Min(1f, v * 1.5f)), 0.97f + 0.05f * Mathf.Sin(u * Mathf.PI * 20f)));
            // 자루를 두른 치마
            kit.Lathe(Vector3.Lerp(at, top, 0.72f), 28, new[] { Kit.P(radius * 0.3f, 0.02f * height), Kit.P(radius * 0.56f, -0.06f * height), Kit.P(radius * 0.58f, -0.05f * height), Kit.P(radius * 0.31f, 0.06f * height) }, (u, v) => Shade(Kit.Hex("F6E8CA"), 0.92f + 0.08f * Mathf.Cos(u * Mathf.PI * 28f)));
            kit.Cap(top, radius, height * 0.42f, cap, "F3E3C2", "FFF6E2", 11, 0.17f, seed, 0.14f);
        }

        static void Bloom(Kit kit, Vector3 at, float yaw, float size, string low, string high)
        {
            // 튤립: 꽃잎 여섯 장이 오므린 잔
            var spin = Quaternion.Euler(0f, yaw, 0f);
            var top = at + spin * V(0.03f, 0.6f * size, 0.02f);
            kit.Use("paint").Tint("6E9E46").Tube(Enumerable.Range(0, 9).Select(i => { float v = i / 8f; return Vector3.Lerp(at, top, v) + spin * V(Mathf.Sin(v * Mathf.PI) * -0.03f * size, 0, 0); }).ToArray(), v => 0.022f * size * (1.15f - 0.3f * v), 10);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 3; i++)
                {
                    float turn = yaw + i * 120f + ring * 60f, open = ring == 0 ? 1f : 0.86f;
                    var out_ = Quaternion.Euler(0f, turn, 0f);
                    Color a = Kit.Hex(low), b = Kit.Hex(high);
                    kit.Surface(14, 12, (u, v) =>
                    {
                        float around = u * Mathf.PI * 2f, wide = 0.1f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.08f + v * 0.86f)), 0.6f), far = (0.02f + 0.075f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.05f + v * 0.72f)), 0.8f)) * open;
                        float side = Mathf.Cos(around) * wide, turnIn = side * side * 3.2f;
                        return top + out_ * V(side, v * 0.25f, far - turnIn + Mathf.Sin(around) * 0.012f) * size;
                    }, (u, v) => Shade(Color.Lerp(a, b, Mathf.Pow(v, 0.8f)), 0.92f + 0.12f * Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f))));
                }
            Blade(kit, at, yaw + 40f, 0.46f * size, 0.13f * size, 82f, 34f, "4F8038", "8FBF58");
            Blade(kit, at, yaw + 215f, 0.38f * size, 0.12f * size, 74f, 40f, "4F8038", "8FBF58");
        }

        static void Scallop(Kit kit, Vector3 at, Vector3 euler, float size, string low, string high)
        {
            const int ribs = 11;
            Color a = Kit.Hex(low), b = Kit.Hex(high);
            float Half(float v) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(0.995f, 0.04f + v * 0.72f)), 0.85f);
            Vector3 On(float u, float v, float lift)
            {
                float turn = (u - 0.5f) * 2.5f, rib = Mathf.Abs(Mathf.Cos(u * ribs * Mathf.PI)), r = v * (1f + 0.035f * rib) * size;
                float dome = 0.3f * size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.06f + v * 0.86f)) * Mathf.Cos((u - 0.5f) * 2.7f);
                return V(Mathf.Sin(turn) * r, dome + rib * 0.035f * size * v + lift * size, Mathf.Cos(turn) * r);
            }
            kit.Within(at, euler, Vector3.one, () =>
            {
                kit.Use("shell").Surface(66, 14, (u, v) => On(u, Mathf.Max(0.04f, v), 0f), (u, v) => Shade(Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(v * 15f)), 0.84f + 0.2f * Mathf.Abs(Mathf.Cos(u * ribs * Mathf.PI))), false, false, 1);
                kit.Use("shell").Surface(66, 14, (u, v) => On(u, Mathf.Max(0.04f, v), -0.035f), (u, v) => Color.Lerp(Kit.Hex("FFE3D8"), Kit.Hex("FFF7F0"), v), false, false, -1);
                kit.Surface(66, 1, (u, v) => On(u, 1f, -0.035f * v), (u, v) => Kit.Hex("FFF1E6"), false, false, 1);
                kit.Tint(low).Ball(V(0, 0.03f, 0.02f) * size, V(0.2f, 0.07f, 0.1f) * size, default, 16, 8);
            });
        }

        public static void Nature(string name, Transform t)
        {
            switch (name)
            {
                case "Oak": Grow(t, "Oak_1/Lime", 2.15f); break;
                case "Pine": Grow(t, "Pine_1/Pine", 2.1f); break;
                case "Willow": Grow(t, "Willow_1/Teal", 1.95f); break;
                case "Cactus": Grow(t, "Cactus_1/Cactus", 1.35f); break;
                case "Fern": Grow(t, "Fern_1/Fern", 1.25f); Grow(t, "Fern_2/Fern", 0.95f, V(0.05f, 0.02f, -0.03f), 75f); break;
                case "Reed": Grow(t, "Reed_1/Green", 1.25f); break;
                case "Lily": Grow(t, "Lily_1/Green", 1.35f, V(0, 0.02f, 0)); break;
                case "Weed": Grow(t, "Tuft_1/Teal", 0.66f); Grow(t, "Tuft_2/Teal", 0.5f, V(0.12f, 0, 0.1f), 60f); break;
                case "Coral": Grow(t, "Coral_1/Rose", 0.78f); break;
                case "Log": Grow(t, "Log_1/Moss", 1.3f); break;
                case "Branch": Grow(t, "Branch_1/Oak", 0.95f, V(0, 0.02f, 0)); break;
                case "Daisy": Grow(t, "Bloom_1/White", 0.82f); Grow(t, "Bloom_1/White", 0.6f, V(0.22f, 0, 0.12f), 110f); break;
                case "Bush":
                    Grow(t, "Bush_1/Green", 0.98f);
                    Put(t, "Nature Bush Berries", kit =>
                    {
                        kit.Use("gem#D8354A");
                        for (int i = 0; i < 15; i++)
                        {
                            float a = i * 137.5f, up = 18f + i % 4 * 17f;
                            var way = Quaternion.Euler(-up, a, 0) * Vector3.forward;
                            var at = V(0, 0.28f, 0) + Vector3.Scale(way, V(0.45f, 0.4f, 0.45f));
                            kit.Tint("D8354A").Ball(at, 0.045f, 14, 9).Tint("FFB6B0").Ball(at + V(-0.012f, 0.026f, 0.018f), 0.014f, 8, 5);
                        }
                    });
                    break;
                case "Boulder":
                    FloraBuilder.Boulder("Moss_1", "Moss", t, V(-0.05f, 0.33f, 0), V(0.95f, 0.76f, 0.95f), V(0, 25, 0));
                    FloraBuilder.Boulder("Stone_1", "Moss", t, V(0.42f, 0.13f, 0.3f), V(0.5f, 0.34f, 0.38f), V(0, 70, 0));
                    break;
                case "Tulip":
                    Put(t, "Nature Tulip", kit =>
                    {
                        Bloom(kit, V(-0.2f, 0, 0), 20f, 1f, "D8577E", "FFB2C4");
                        Bloom(kit, V(0.02f, 0, 0.17f), 150f, 0.88f, "E8952E", "FFE07A");
                        Bloom(kit, V(0.21f, 0, -0.03f), 260f, 0.77f, "D8577E", "FFC8D4");
                    });
                    break;
                case "Mushroom":
                    Put(t, "Nature Mushroom", kit => { Toadstool(kit, Vector3.zero, 0.82f, 0.4f, "E0532F", 3, 0.03f); Toadstool(kit, V(0.36f, 0, 0.14f), 0.44f, 0.23f, "EFA83A", 8, 0.04f); Toadstool(kit, V(-0.26f, 0, 0.2f), 0.27f, 0.14f, "E0532F", 5, -0.02f); });
                    break;
                case "Arch":
                    Put(t, "Nature Arch", kit => kit.Use("rock").Surface(26, 52, (u, v) =>
                    {
                        float a = v * Mathf.PI, around = u * Mathf.PI * 2f;
                        var spine = V(Mathf.Cos(a) * 0.65f, 0.06f + Mathf.Sin(a) * 0.98f, 0);
                        var out_ = V(Mathf.Cos(a), Mathf.Sin(a), 0) * Mathf.Cos(around) + V(0, 0, 1) * Mathf.Sin(around);
                        float r = (0.29f - 0.1f * Mathf.Sin(a)) * (1f + 0.55f * KitShapes.Bumps(spine * 2.6f + out_ * 0.8f + V(4, 2, 9)));
                        if (v <= 0f || v >= 1f) r *= 0.2f;
                        var p = spine + out_ * r;
                        p.y = Mathf.Max(p.y, 0f);
                        return p;
                    }, (u, v) =>
                    {
                        float a = v * Mathf.PI, up = Mathf.Sin(a) * Mathf.Cos(u * Mathf.PI * 2f), grain = KitShapes.Bumps(V(u * 6f, v * 9f, 3f));
                        return Color.Lerp(Shade(Kit.Hex("9C968C"), 0.95f + grain * 0.5f), Kit.Hex("7C9E48"), Mathf.Clamp01((up - 0.55f + grain) * 5f));
                    }));
                    break;
                case "Crystal":
                    Put(t, "Nature Crystal", kit =>
                    {
                        kit.Use("rock").Rock(V(0, 0.05f, 0), V(0.4f, 0.14f, 0.36f), "6E6A74", "A8A4AC", 5, default, 0.16f, "7C9E48");
                        kit.Use("gem#A58CF0");
                        kit.Crystal(V(0, 0.06f, 0), 0.115f, 0.92f, "7A5AD0", "E8DCFF", 1);
                        for (int i = 0; i < 6; i++) kit.Crystal(Around(i * 61f + 10f, 0.13f, 0.06f), 0.07f - i % 3 * 0.009f, 0.52f - i % 3 * 0.1f, "7A5AD0", "DCCBFF", i + 2, KitShapes.Lean(Around(i * 61f + 10f, 0.55f + i % 2 * 0.25f, 1f)));
                    });
                    break;
                case "Shell":
                    Put(t, "Nature Shell", kit =>
                    {
                        Scallop(kit, V(0, 0.16f, -0.2f), V(180, 180, 0), 0.46f, "E08A88", "FFC9BE");
                        Scallop(kit, V(0, 0.17f, -0.2f), V(-58, 0, 0), 0.46f, "E08A88", "FFC9BE");
                        kit.Use("soft#FFF4EC").Tint("FFFFFF").Ball(V(0, 0.16f, 0.02f), 0.075f, 20, 14);
                    });
                    break;
                case "SpringStone":
                    Put(t, "Nature Spring", kit =>
                    {
                        kit.Use("rock");
                        for (int i = 0; i < 8; i++) kit.Rock(Around(i * 45f, 0.33f, 0.1f), V(0.17f, 0.15f + i % 3 * 0.025f, 0.13f), "77736E", "ACA79C", i + 4, V(0, i * 45f, 0), 0.14f, i % 2 == 0 ? "7C9E48" : null, 22, 14);
                        kit.Use("gem#58BFE0").Lathe(V(0, 0.12f, 0), 32, new[] { Kit.P(0.3f, 0f), Kit.P(0.28f, 0.03f), Kit.P(0.16f, 0.045f), Kit.P(0.08f, 0.07f), Kit.P(0.03f, 0.13f), Kit.P(0f, 0.15f) }, (u, v) => Color.Lerp(Kit.Hex("3E9CC8"), Kit.Hex("C8F4FF"), v));
                        for (int i = 0; i < 5; i++) kit.Tint("C8F4FF").Ball(Around(i * 72f, 0.1f + i % 2 * 0.05f, 0.27f + i % 3 * 0.03f), 0.022f, 10, 7);
                    });
                    break;
                case "Pearl": Put(t, "Nature Pearl", kit => kit.Use("soft#FFF0EA").Ball(V(0, 0.13f, 0), V(0.13f, 0.13f, 0.13f), default, 28, 20, d => Color.Lerp(Kit.Hex("F2D8E4"), Kit.Hex("FFFFFF"), Mathf.Clamp01(d.y * 0.6f + 0.55f)))); break;
                case "Orb":
                    Put(t, "Nature Orb", kit =>
                    {
                        kit.Use("bright#FFD978").Ball(V(0, 0.17f, 0), V(0.14f, 0.14f, 0.14f), default, 26, 18, d => Color.Lerp(Kit.Hex("FFC04A"), Kit.Hex("FFF6D2"), Mathf.Clamp01(d.y * 0.6f + 0.5f)));
                        for (int i = 0; i < 5; i++) Blade(kit.Use("paint"), V(0, 0.02f, 0), i * 72f, 0.2f, 0.12f, 62f, -34f, "4F8038", "9CC860");
                    });
                    break;
            }
        }

        public static void Mushroom(Transform t) => Put(t, "Meadow Mushroom", kit => Toadstool(kit, Vector3.zero, 1.15f, 0.5f, "E0532F", 4, 0.02f));

        public static void Egg(Transform t) => Put(t, "Meadow Egg", kit =>
        {
            var spots = new[] { V(20, 0, 0.42f), V(-25, 60, 0.34f), V(10, 130, 0.46f), V(-38, 190, 0.38f), V(28, 240, 0.34f), V(-8, 305, 0.42f), V(-58, 30, 0.3f), V(52, 90, 0.3f), V(48, 330, 0.26f) }
                .Select(s => (way: Quaternion.Euler(s.x, s.y, 0) * Vector3.forward, size: s.z)).ToArray();
            kit.Use("shell").Surface(64, 44, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI, y = -Mathf.Cos(b), r = 0.4f * Mathf.Sin(b) * (1f - 0.13f * y);
                return V(Mathf.Sin(a) * r, 0.5f + y * 0.52f, Mathf.Cos(a) * r);
            }, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI;
                var way = V(Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b), Mathf.Cos(a) * Mathf.Sin(b));
                float spot = spots.Max(s => Mathf.Clamp01((s.size * (1f + KitShapes.Bumps(way * 3f + s.way) * 0.5f) - Vector3.Angle(way, s.way) * Mathf.Deg2Rad) * 14f));
                return Color.Lerp(Color.Lerp(Kit.Hex("E6D2B0"), Kit.Hex("FFF8E8"), v), Kit.Hex("F0917E"), spot);
            });
        });

        public static void Lantern(Transform t)
        {
            Put(t, "Meadow Lantern", kit =>
            {
                kit.Use("rock").Rock(V(0, 0.05f, 0), V(0.24f, 0.17f, 0.24f), "77736E", "ACA79C", 7, default, 0.14f, "7C9E48", 24, 14);
                kit.Use("wood").Tint(Timber).Tube(Enumerable.Range(0, 13).Select(i => { float v = i / 12f; return V(Mathf.Sin(v * 5f) * 0.018f, v * 2.42f, Mathf.Cos(v * 4f) * 0.012f); }).ToArray(), v => Mathf.Lerp(0.105f, 0.07f, v), 12);
                kit.Tint(TimberDark).Drum(V(0, 2.38f, 0), 0.105f, 0.1f, 14, 0.03f).Tint(Timber).Ball(V(0, 2.5f, 0), 0.06f, 12, 8);
                kit.Tint(TimberDark).Tube(Enumerable.Range(0, 11).Select(i => { float v = i / 10f; return V(v * 0.62f, 2.24f + Mathf.Sin(v * Mathf.PI * 0.62f) * 0.14f, 0); }).ToArray(), v => Mathf.Lerp(0.055f, 0.034f, v), 10);
                kit.Tube(Enumerable.Range(0, 9).Select(i => { float v = i / 8f; return V(Mathf.Lerp(0.05f, 0.4f, v), Mathf.Lerp(1.92f, 2.33f, v) - Mathf.Sin(v * Mathf.PI) * 0.06f, 0); }).ToArray(), _ => 0.03f, 8);
                kit.Use("paint").Tint(MetalDark);
                foreach (float y in new[] { 1.9f, 2.2f }) kit.Ring(V(0, y, 0), 0.085f, 0.016f, default, 20, 6);
            });
            var lamp = Group("Swing", t, V(0.55f, 2.3f, 0));
            Wobble(lamp, 1.6f, V(0, 0, 7));
            Put(lamp, "Meadow Lantern Lamp", kit =>
            {
                kit.Use("paint").Tint(MetalDark).Ring(V(0, -0.03f, 0), 0.03f, 0.01f, V(90, 0, 0), 14, 6);
                kit.Tint("6A8A4A").Lathe(V(0, -0.27f, 0), 28, new[] { Kit.P(0f, 0.04f), Kit.P(0.2f, 0.02f), Kit.P(0.25f, 0f), Kit.P(0.24f, 0.03f), Kit.P(0.15f, 0.11f), Kit.P(0.08f, 0.19f), Kit.P(0.03f, 0.24f), Kit.P(0f, 0.25f) }, (u, v) => Shade(Color.Lerp(Kit.Hex("B0543A"), Kit.Hex("DB8455"), v), Mathf.RoundToInt(u * 28f) % 4 == 0 ? 0.82f : 1f));
                kit.Use("glow#FFC94A").Tint("FFFFFF").Ball(V(0, -0.4f, 0), V(0.14f, 0.16f, 0.14f), default, 20, 14);
                kit.Use("paint").Tint(MetalDark);
                for (int i = 0; i < 6; i++) { float a = i * 60f; kit.Tube(Enumerable.Range(0, 9).Select(k => { float b = Mathf.PI * (0.1f + 0.8f * k / 8f); return V(0, -0.4f + Mathf.Cos(b) * 0.175f, 0) + Around(a, Mathf.Sin(b) * 0.155f); }).ToArray(), _ => 0.01f, 6); }
                kit.Drum(V(0, -0.6f, 0), 0.115f, 0.05f, 20, 0.015f).Ball(V(0, -0.62f, 0), 0.03f, 10, 6);
            });
        }

        public static void Jar(Transform t, Material glass)
        {
            Put(t, "Meadow Jar", kit =>
            {
                kit.Use("wood").Tint(TimberDark).Drum(V(0, 0.015f, 0), 0.485f, 0.07f, 40, 0.018f);
                kit.Use("paint").Lathe(V(0, 0.07f, 0), 40, new[] { Kit.P(0.46f, 0f), Kit.P(0.42f, 0.03f), Kit.P(0.26f, 0.055f), Kit.P(0f, 0.07f) }, (u, v) => Shade(Kit.Hex("7EA84A"), 0.86f + 0.26f * Mathf.PerlinNoise(u * 22f, v * 8f)));
                kit.Use("paint").Tint(Metal).Ring(V(0, 0.955f, 0), 0.415f, 0.028f, default, 44, 10);
                kit.Use("wood").Tint(Plank).Drum(V(0, 0.99f, 0), 0.4f, 0.15f, 40, 0.03f).Tint(Timber).Drum(V(0, 1.12f, 0), 0.34f, 0.06f, 36, 0.02f);
                kit.Use("paint").Tint(Metal).Lathe(V(0, 1.17f, 0), 20, new[] { Kit.P(0.07f, 0f), Kit.P(0.035f, 0.02f), Kit.P(0.03f, 0.05f), Kit.P(0.065f, 0.09f), Kit.P(0.05f, 0.13f), Kit.P(0f, 0.145f) });
            });
            Part("Jar", t, Vector3.zero, Vector3.one, glass);
        }

        public static void EmptyShells(Transform t, string name, Color color) => Put(t, "Meadow " + name, kit =>
        {
            string Tone(Color c) => ColorUtility.ToHtmlStringRGB(c);
            string main = Tone(color), band = Tone(Shade(Color.Lerp(color, Color.white, 0.55f), 1f));
            kit.Use("shell");
            kit.Conch(V(0, 0.42f, 0), 0.62f, 0.72f, 3.1f, main, band, V(62, 40, 10), 0.24f, 0.8f, 40, 56, 0.86f);
            kit.Conch(V(-0.5f, 0.2f, 0.5f), 0.3f, 1.1f, 5.2f, main, band, V(80, 300, 0), 0.22f, 0.95f, 32, 60);
            kit.Conch(V(0.8f, 0.27f, 0.42f), 0.36f, 0.5f, 3f, main, band, V(70, 130, 0), 0.24f, 0.85f, 34, 46);
            kit.Conch(V(0.25f, 0.15f, 1f), 0.19f, 0.28f, 3f, main, band, V(58, 250, 0), 0.24f, 0.85f, 28, 38);
        });

        // ---------- 이정표 ----------

        // 비늘처럼 겹친 지붕널
        static void Shingles(Kit kit, Vector3 foot, float radius, float height, int rows, string low, string high)
        {
            for (int r = 0; r < rows; r++)
            {
                float a = (float)r / rows, b = (r + 1.35f) / rows;
                float Wide(float v) => radius * Mathf.Pow(1f - Mathf.Min(v, 0.985f), 0.92f) + 0.04f;
                int tiles = Mathf.Max(8, Mathf.RoundToInt(Wide(a) * 9f));
                Color tone = Color.Lerp(Kit.Hex(low), Kit.Hex(high), a);
                float shift = r % 2 * 0.5f;
                kit.Use("paint").Surface(tiles * 6, 4, (u, v) =>
                {
                    float f = u * tiles + shift, scale = 1f - Mathf.Pow(Mathf.Abs((f - Mathf.Floor(f)) * 2f - 1f), 2.6f), turn = u * Mathf.PI * 2f;
                    float level = Mathf.Lerp(a - scale * 0.36f / rows, b, v), wide = Wide(level) + (1f - v) * 0.07f + scale * (1f - v) * 0.02f;
                    return foot + V(Mathf.Sin(turn) * wide, level * height, Mathf.Cos(turn) * wide);
                }, (u, v) =>
                {
                    float f = u * tiles + shift;
                    int id = Mathf.FloorToInt(f) % tiles;
                    float edge = Mathf.Min(f - Mathf.Floor(f), 1f - f + Mathf.Floor(f));
                    return Shade(tone, (0.86f + 0.26f * Mathf.PerlinNoise(id * 1.7f + r * 3.1f, r * 2.3f)) * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(edge * 9f)) * Mathf.Lerp(1.08f, 0.8f, v));
                }, true, false, 1);
            }
        }

        // 둥근 벽을 두른 돌 쌓기
        static void Courses(Kit kit, Vector3 foot, Func<float, float> radius, float height, float row, string low, string high, int seed)
        {
            int rows = Mathf.RoundToInt(height / row);
            Color a = Kit.Hex(low), b = Kit.Hex(high);
            int around = 150;
            kit.Use("stone").Surface(around, rows * 5, (u, v) =>
            {
                var (edge, id) = Brick(u, v);
                float turn = u * Mathf.PI * 2f, r = radius(v) + 0.055f * Mathf.Clamp01(edge * 6f) + (id - 0.5f) * 0.05f + 0.03f * KitShapes.Bumps(V(Mathf.Sin(turn) * 3f, v * height * 1.6f, Mathf.Cos(turn) * 3f));
                return foot + V(Mathf.Sin(turn) * r, v * height, Mathf.Cos(turn) * r);
            }, (u, v) =>
            {
                var (edge, id) = Brick(u, v);
                float grain = KitShapes.Bumps(V(u * 40f, v * 20f, 1f));
                var stone = Shade(Color.Lerp(a, b, id), 0.96f + grain * 0.35f);
                float moss = Mathf.Clamp01((0.2f - v + grain * 0.3f) * 4f);
                return Color.Lerp(Shade(stone, Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(edge * 7f))), Kit.Hex("7C9E48"), moss * 0.75f);
            }, true, false, 1);

            (float edge, float id) Brick(float u, float v)
            {
                float y = Mathf.Min(v * rows, rows - 0.001f), line = Mathf.Floor(y);
                int count = 12;
                float x = u * count + (line % 2f) * 0.5f, cell = Mathf.Floor(x) % count, fx = x - Mathf.Floor(x), fy = y - line;
                float id = Mathf.PerlinNoise(cell * 1.73f + seed + 0.3f, line * 2.31f + 0.7f);
                return (Mathf.Min(Mathf.Min(fx, 1f - fx) * 2.2f, Mathf.Min(fy, 1f - fy)), Mathf.Clamp01(id * 1.5f - 0.25f));
            }
        }

        public const float TowerTop = 8.6f;

        public static GameObject Tower() => Kit.Model("Map Tower", kit =>
        {
            const float top = TowerTop;
            kit.Use("rock");
            for (int i = 0; i < 11; i++) kit.Rock(Around(i * 360f / 11f + 14f, 2.3f, 0.1f), V(0.72f, 0.5f + i % 3 * 0.14f, 0.55f), "77736E", "ACA79C", i + 2, V(0, i * 360f / 11f, 0), 0.14f, "7C9E48", 26, 16);
            Courses(kit, V(0, -0.7f, 0.1f), v => Mathf.Lerp(2.35f, 2.05f, v), 1.8f, 0.45f, "837E78", "B4AEA2", 3);
            kit.Use("stone").Tint("A39D92").Lathe(V(0, 1.06f, 0.1f), 48, new[] { Kit.P(1.7f, 0f), Kit.P(2.16f, 0f), Kit.P(2.2f, 0.06f), Kit.P(2.16f, 0.16f), Kit.P(1.72f, 0.24f) });
            Courses(kit, V(0, 1.2f, 0.1f), v => Mathf.Lerp(1.7f, 1.5f, v) + 0.12f * Mathf.Pow(v, 6f), top - 1.6f, 0.46f, "8E8880", "C4BDAF", 9);
            foreach (float y in new[] { 3.4f, 5.9f })
            {
                kit.Use("wood").Tint(Timber).Lathe(V(0, y, 0.1f), 48, new[] { Kit.P(1.6f, 0f), Kit.P(1.84f, 0f), Kit.P(1.86f, 0.03f), Kit.P(1.86f, 0.19f), Kit.P(1.83f, 0.22f), Kit.P(1.6f, 0.22f) });
                kit.Use("paint").Tint(Metal);
                for (int i = 0; i < 8; i++) kit.Ball(V(0, y + 0.11f, 0.1f) + Around(i * 45f + 22f, 1.87f), 0.045f, 10, 6);
            }
            // 창
            foreach (var (yaw, y) in new[] { (0f, 4.4f), (90f, 5f), (-90f, 4.2f), (30f, 7f) })
                kit.Within(V(0, y, 0.1f), yaw, () =>
                {
                    kit.Use("wood").Tint(TimberDark).Extrude(V(0, 0, 1.4f), Kit.ArchLine(0.72f, 1.02f), 0.36f, default, 0.04f);
                    kit.Use("glow#FFC94A").Tint("FFFFFF").Extrude(V(0, 0.09f, 1.5f), Kit.ArchLine(0.5f, 0.82f), 0.28f, default, 0.01f);
                    kit.Use("wood").Tint(TimberDark).Box(V(0, 0.48f, 1.79f), V(0.05f, 0.8f, 0.04f)).Box(V(0, 0.44f, 1.79f), V(0.5f, 0.05f, 0.04f)).Tint(Timber).Box(V(0, -0.04f, 1.76f), V(0.92f, 0.11f, 0.26f), default, 0.02f);
                });
            // 받침대와 마루
            for (int i = 0; i < 8; i++)
            {
                var way = Quaternion.Euler(0, i * 45f + 22.5f, 0);
                kit.Use("wood").Tint(TimberDark).Beam(V(0, top - 1.45f, 0.1f) + way * V(0, 0, 1.55f), V(0, top - 0.42f, 0.4f) + way * V(0, 0, 2.05f), 0.17f, 0.17f);
            }
            for (int i = 0; i < 12; i++) kit.Use("wood").Tint(i % 3 == 0 ? "9C673B" : i % 3 == 1 ? Plank : "91603A").Box(V(-2.2f + i * 0.4f, top - 0.09f, 0.55f), V(0.385f, 0.17f, 3.9f), default, 0.02f);
            foreach (float z in new[] { -1.3f, 2.4f }) kit.Tint(TimberDark).Box(V(0, top - 0.27f, z), V(4.9f, 0.22f, 0.24f), default, 0.03f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint(TimberDark).Box(V(2.3f * s, top - 0.27f, 0.55f), V(0.24f, 0.2f, 3.9f), default, 0.03f);
                foreach (float z in new[] { -1.55f, 2.3f })
                {
                    kit.Tint(Timber).Box(V(2.2f * s, top + 1.6f, z), V(0.21f, 3.3f, 0.21f), default, 0.035f);
                    kit.Tint(TimberDark).Beam(V(2.2f * s, top + 2.35f, z), V(1.45f * s, top + 3.1f, z), 0.12f, 0.12f);
                }
                foreach (float y in new[] { 0.5f, 0.98f }) kit.Tint(Timber).Box(V(2.2f * s, top + y, 0.37f), V(0.1f, 0.13f, 3.7f), default, 0.02f);
                for (int i = 0; i < 7; i++) kit.Tint(Plank).Box(V(2.2f * s, top + 0.5f, -1.15f + i * 0.5f), V(0.07f, 0.86f, 0.1f), default, 0.015f);
            }
            foreach (float y in new[] { 0.5f, 0.98f }) kit.Tint(Timber).Box(V(0, top + y, 2.3f), V(4.2f, 0.13f, 0.1f), default, 0.02f);
            for (int i = 0; i < 8; i++) kit.Tint(Plank).Box(V(-1.75f + i * 0.5f, top + 0.5f, 2.3f), V(0.1f, 0.86f, 0.07f), default, 0.015f);
            foreach (float z in new[] { -1.55f, 2.3f }) kit.Tint(TimberDark).Box(V(0, top + 3.2f, z), V(4.7f, 0.2f, 0.22f), default, 0.03f);
            foreach (int s in new[] { -1, 1 }) kit.Tint(TimberDark).Box(V(2.2f * s, top + 3.2f, 0.37f), V(0.22f, 0.2f, 4.1f), default, 0.03f);
            // 지붕
            kit.Use("wood").Tint(TimberDark).Lathe(V(0, top + 3.12f, 0.37f), 48, new[] { Kit.P(0f, 0.7f), Kit.P(2.6f, 0.24f), Kit.P(3.3f, 0.02f), Kit.P(3.34f, 0.08f), Kit.P(3.2f, 0.2f) });
            Shingles(kit, V(0, top + 3.2f, 0.37f), 3.35f, 2.7f, 8, "B4503A", "E08A58");
            kit.Use("paint").Tint(Metal).Lathe(V(0, top + 5.72f, 0.37f), 24, new[] { Kit.P(0.2f, 0f), Kit.P(0.22f, 0.08f), Kit.P(0.08f, 0.2f), Kit.P(0.06f, 0.34f), Kit.P(0f, 0.36f) });
            kit.Conch(V(0, top + 6f, 0.37f), 0.26f, 0.62f, 3f, "E8B64C", "FFE9A8", default, 0.22f, 0.85f, 28, 36);
            // 사다리
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(TimberDark).Rod(V(0.42f * s, -0.45f, -1.78f), V(0.42f * s, top + 1.05f, -1.78f), 0.065f, 0.06f, 12);
            for (int i = 0; i < 19; i++) kit.Tint(i % 2 == 0 ? Plank : "9C673B").Rod(V(-0.44f, 0.3f + i * 0.47f, -1.78f), V(0.44f, 0.3f + i * 0.47f, -1.78f), 0.045f, 0.045f, 10);
            foreach (float y in new[] { 2f, 4.6f, 7.2f }) foreach (int s in new[] { -1, 1 }) kit.Tint(TimberDark).Rod(V(0.42f * s, y, -1.78f), V(0.36f * s, y, -1.4f), 0.04f, 0.04f, 8);
        });

        static void Bowl(Kit kit)
        {
            kit.Use("paint");
            for (int i = 0; i < 3; i++) kit.Tint(MetalDark).Tube(new[] { Around(i * 120f, 0.42f, -0.4f), Around(i * 120f, 0.24f, -0.12f), Around(i * 120f, 0.4f, 0.12f) }, _ => 0.04f, 8);
            kit.Lathe(V(0, -0.12f, 0), 32, new[] { Kit.P(0f, 0f), Kit.P(0.22f, 0.02f), Kit.P(0.42f, 0.14f), Kit.P(0.5f, 0.3f), Kit.P(0.54f, 0.31f), Kit.P(0.53f, 0.35f), Kit.P(0.47f, 0.33f), Kit.P(0.38f, 0.2f), Kit.P(0f, 0.12f) }, (u, v) => Shade(Color.Lerp(Kit.Hex(MetalDark), Kit.Hex(Metal), v), 1f));
        }

        static void Coals(Kit kit, string low, string high)
        {
            for (int i = 0; i < 9; i++) kit.Rock(Around(i * 137f, 0.1f + i % 3 * 0.11f, 0.14f + (i % 2) * 0.05f), V(0.13f, 0.1f, 0.12f), low, high, i + 1, V(0, i * 50f, 0), 0.16f, null, 16, 10);
        }

        public static GameObject TowerUnlit() => Kit.Model("Map Tower Bowl", kit => { Bowl(kit); Coals(kit.Use("rock"), "2E2A2C", "5A5254"); });
        public static GameObject TowerLit() => Kit.Model("Map Tower Fire", kit => { Bowl(kit); Coals(kit.Use("bright#FF7A2A"), "C0421C", "FFB04A"); kit.Fire(V(0, 0.14f, 0), 0.62f, 3); });

        public static GameObject Statue() => Kit.Model("Map Statue", kit =>
        {
            Courses(kit, V(0, -0.5f, 0), v => 1.62f, 0.86f, 0.43f, "857F78", "B4AEA2", 5);
            kit.Use("stone").Tint("B4AEA2").Lathe(V(0, 0.34f, 0), 56, new[] { Kit.P(0f, 0f), Kit.P(1.72f, 0f), Kit.P(1.78f, 0.05f), Kit.P(1.76f, 0.14f), Kit.P(1.5f, 0.19f), Kit.P(1.46f, 0.3f), Kit.P(1.38f, 0.36f), Kit.P(0f, 0.37f) });
            for (int i = 0; i < 12; i++) kit.Tint("8E8880").Box(V(0, 0.6f, 0) + Around(i * 30f, 1.43f), V(0.34f, 0.12f, 0.06f), V(0, i * 30f, 0), 0.02f);
            // 돌로 깎은 달팽이 몸: 뒤꿈치에서 배를 지나 목까지
            Color low = Kit.Hex("8A857C"), high = Kit.Hex("BDB6A8"), moss = Kit.Hex("7C9E48");
            var spine = new[] { V(0, 0.78f, -1.5f), V(0, 0.9f, -1f), V(0, 1.02f, -0.35f), V(0, 1.06f, 0.35f), V(0, 1.2f, 0.85f), V(0, 1.62f, 1.12f), V(0, 2.06f, 1.24f), V(0, 2.3f, 1.34f) };
            var wide = new[] { 0.05f, 0.34f, 0.62f, 0.64f, 0.52f, 0.42f, 0.44f, 0.12f };
            var tall = new[] { 0.04f, 0.14f, 0.26f, 0.32f, 0.4f, 0.4f, 0.42f, 0.12f };
            T Along<T>(T[] list, float v, Func<T, T, float, T> mix) { float f = v * (list.Length - 1); int i = Mathf.Min((int)f, list.Length - 2); float k = f - i; return mix(list[i], list[i + 1], k * k * (3f - 2f * k)); }
            Color Stone(Vector3 p, float up) { float g = KitShapes.Bumps(p * 1.7f); return Color.Lerp(Shade(Color.Lerp(low, high, 0.5f + up * 0.4f), 1f + g * 0.4f), moss, Mathf.Clamp01((up - 0.62f + g * 0.9f) * 3f) * 0.8f); }
            kit.Use("stone").Surface(36, 56, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, w = Along(wide, v, Mathf.Lerp), h = Along(tall, v, Mathf.Lerp);
                Vector3 p = Along(spine, v, Vector3.Lerp), way = (Along(spine, Mathf.Min(1f, v + 0.03f), Vector3.Lerp) - Along(spine, Mathf.Max(0f, v - 0.03f), Vector3.Lerp)).normalized, up = Vector3.Cross(way, Vector3.right);
                var q = p + Vector3.right * Mathf.Cos(a) * w + up * Mathf.Sin(a) * h;
                if (v < 0.62f) q.y = Mathf.Max(q.y, 0.7f);
                return q + V(0, 1, 0) * 0.02f * KitShapes.Bumps(q * 3f);
            }, (u, v) => Stone(V(u * 7f, v * 6f, 2f), Mathf.Sin(u * Mathf.PI * 2f)));
            // 발밑의 주름진 치마
            kit.Surface(96, 5, (u, v) => { float a = u * Mathf.PI * 2f, fold = 1f + 0.035f * Mathf.Sin(a * 22f); return V(Mathf.Sin(a) * Mathf.Lerp(0.5f, 0.78f, v) * fold, Mathf.Lerp(0.95f, 0.7f, v), Mathf.Cos(a) * Mathf.Lerp(0.95f, 1.36f, v) * fold - 0.08f); }, (u, v) => Stone(V(u * 9f, v, 7f), 0.3f), true, false, 1);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint("ADA698").Tube(new[] { V(0.2f * s, 2.3f, 1.3f), V(0.29f * s, 2.6f, 1.38f), V(0.36f * s, 2.86f, 1.48f) }, v => Mathf.Lerp(0.1f, 0.075f, v), 14).Ball(V(0.37f * s, 2.92f, 1.5f), 0.14f, 18, 12);
                kit.Tint("6E6A64").Ball(V(0.385f * s, 2.94f, 1.6f), V(0.07f, 0.08f, 0.05f), default, 14, 8);
                kit.Tint("ADA698").Tube(new[] { V(0.13f * s, 1.92f, 1.6f), V(0.17f * s, 1.86f, 1.76f) }, v => 0.055f, 10).Ball(V(0.175f * s, 1.85f, 1.78f), 0.065f, 12, 8);
            }
            kit.Tint("6E6A64").Tube(Enumerable.Range(0, 9).Select(i => { float a = Mathf.Lerp(-0.7f, 0.7f, i / 8f); return V(Mathf.Sin(a) * 0.26f, 2f - Mathf.Cos(a) * 0.08f, 1.52f + Mathf.Cos(a) * 0.15f); }).ToArray(), _ => 0.018f, 6);
            FloraTuft(kit);
        });

        // 받침 틈에 난 풀잎
        static void FloraTuft(Kit kit)
        {
            kit.Use("paint");
            for (int k = 0; k < 7; k++)
                for (int i = 0; i < 5; i++) Blade(kit, Around(k * 51f + i * 4f, 1.62f, -0.05f), k * 51f + i * 37f - 60f, 0.34f + i % 3 * 0.08f, 0.05f, 84f - i * 5f, 26f, "4F8038", "9CC860", 0.2f, 6);
        }

        // 석상 등의 소용돌이 껍데기. 입구는 목 뒤 아래쪽에 붙고, 등을 넘어 한 바퀴씩 감겨 들어간다
        static void Whorl(Kit kit, string skin, string main, string band, string line, string lineTone)
        {
            const float turns = 2.75f, size = 1.18f;
            var middle = V(0, -0.24f, 0);
            Color a = Kit.Hex(main), b = Kit.Hex(band);
            // v: 0 가운데, 1 입구
            float Far(float v) => size * 0.62f * Mathf.Pow(2.2f, (v - 1f) * turns);
            float Fat(float v) => Far(v) * 0.6f;
            Vector3 Out(float v) { float turn = (-0.13f + (1f - v) * turns) * Mathf.PI * 2f; return V(0, Mathf.Sin(turn), Mathf.Cos(turn)); }
            kit.Use(skin).Surface(36, 190, (u, v) =>
            {
                var o = Out(v); float round = u * Mathf.PI * 2f, rib = 1f + 0.022f * Mathf.Sin(v * turns * Mathf.PI * 24f);
                return middle + o * Far(v) + (o * Mathf.Cos(round) + V(1.12f, 0, 0) * Mathf.Sin(round)) * Fat(v) * rib;
            }, (u, v) =>
            {
                float out_ = Mathf.Cos(u * Mathf.PI * 2f), g = KitShapes.Bumps(V(u * 8f, v * 30f, 2f));
                return Shade(Color.Lerp(a, b, Mathf.Clamp01(out_ * 0.6f + 0.35f + g)), Mathf.Lerp(0.5f, 1.06f, Mathf.Clamp01(out_ * 0.7f + 0.72f)) * (0.93f + 0.07f * Mathf.Sin(v * turns * Mathf.PI * 24f)));
            }, true, false, 0);
            // 양옆의 소용돌이 줄
            kit.Use(line).Tint(lineTone);
            foreach (int s in new[] { -1, 1 })
                kit.Tube(Enumerable.Range(0, 120).Select(i => { float v = Mathf.Lerp(0.06f, 0.985f, i / 119f); var o = Out(v); return middle + o * Far(v) + (o * 0.34f + V(1.12f * 0.94f * s, 0, 0)) * Fat(v) * 1.02f; }).ToArray(), q => Mathf.Lerp(0.014f, 0.05f, q), 10);
            // 입구 테두리
            var mouth = middle + Out(1f) * Far(1f); var way = (Out(1f) * Far(1f) - Out(0.99f) * Far(0.99f)).normalized;
            kit.Tint(lineTone).Ring(mouth, Fat(1f) * 1.04f, 0.07f, Quaternion.FromToRotation(Vector3.up, way).eulerAngles, 44, 12);
            kit.Use(skin).Tint(main).Ball(mouth, V(Fat(1f), Fat(1f), 0.12f), Quaternion.LookRotation(way).eulerAngles, 28, 14);
        }

        public static GameObject StatueAsleep() => Kit.Model("Map Statue Shell", kit => Whorl(kit, "stone", "8E887E", "C2BBAD", "stone", "6A665F"));
        public static GameObject StatueAwake(string look, Color color)
        {
            string full = ColorUtility.ToHtmlStringRGB(color), deep = ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.black, 0.3f)), pale = ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.white, 0.3f));
            return Kit.Model("Map Statue Shell " + look, kit => Whorl(kit, "paint", deep, pale, "glow#" + full, "FFFFFF"));
        }

        public static GameObject Nest() => Kit.Model("Map Nest", kit =>
        {
            var random = new System.Random(5);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            kit.Use("paint").Lathe(V(0, 0, 0), 48, new[] { Kit.P(0f, 0.16f), Kit.P(0.9f, 0.18f), Kit.P(1.6f, 0.36f), Kit.P(2.05f, 0.62f), Kit.P(2.3f, 0.5f), Kit.P(2.45f, 0.1f), Kit.P(2.3f, -0.3f) }, (u, v) => Shade(Kit.Hex("A9864C"), 0.72f + 0.5f * Mathf.PerlinNoise(u * 46f, v * 12f)));
            string[] sticks = { "7A5233", "8E643E", "5E4029", "A07A4C" };
            // 엮은 나뭇가지
            for (int i = 0; i < 260; i++)
            {
                float a = R(0f, 360f), level = i / 260f, y = Mathf.Lerp(-0.2f, 0.7f, level) + R(-0.05f, 0.05f);
                float r = (y < 0.1f ? Mathf.Lerp(2.36f, 2.47f, (y + 0.25f) / 0.35f) : y < 0.5f ? Mathf.Lerp(2.47f, 2.33f, (y - 0.1f) / 0.4f) : Mathf.Lerp(2.33f, 1.98f, (y - 0.5f) / 0.2f)) + R(0f, 0.07f), span = R(26f, 52f), rise = R(-0.16f, 0.2f), out_ = R(-0.16f, 0.2f);
                kit.Use("wood").Tint(sticks[i % 4]).Tube(Enumerable.Range(0, 7).Select(k => { float v = k / 6f - 0.5f; return Around(a + v * span, r + out_ * v * 2f + 0.05f * Mathf.Sin(v * 9f + i), y + rise * v); }).ToArray(), v => 0.055f * (1f - 0.55f * Mathf.Abs(v - 0.3f)), 7);
            }
            // 안에 깐 지푸라기
            for (int i = 0; i < 110; i++)
            {
                float a = R(0f, 360f), r = Mathf.Sqrt(R(0.02f, 1f)) * 1.75f, turn = R(0f, 360f), y = 0.2f + 0.3f * Mathf.Pow(r / 1.75f, 3f);
                var at = Around(a, r, y);
                var way = Quaternion.Euler(R(-14f, 6f), turn, 0) * Vector3.forward * R(0.26f, 0.44f);
                kit.Use("paint").Tint(i % 3 == 0 ? "E4C679" : i % 3 == 1 ? "CFA95C" : "F0DA9C").Tube(new[] { at - way, at + V(0, 0.035f, 0), at + way }, v => 0.02f * (1f - 0.6f * Mathf.Abs(v - 0.5f)), 5);
            }
            for (int i = 0; i < 12; i++) Blade(kit.Use("paint"), Around(i * 30f + R(-9f, 9f), 2.05f, 0.58f), i * 30f + R(-50f, 50f), 0.5f, 0.24f, R(4f, 34f), 40f, "5E8E40", "A6CC66");
            for (int i = 0; i < 4; i++) Blade(kit.Use("paint"), Around(i * 95f + 20f, 1.5f, 0.34f), i * 77f, 0.52f, 0.13f, 14f, 24f, "F4E8D4", "FFFFFF");
        });

        // ---------- 야영지 ----------

        public static GameObject Tent() => Kit.Model("Map Tent", kit =>
        {
            const float wide = 2f, high = 2.75f, deep = 2.05f;
            // 앞뒤로 열린 세모 천막. 천은 살짝 늘어진다
            foreach (int s in new[] { -1, 1 })
                foreach (int face in new[] { -1, 1 })
                    kit.Use("paint").Surface(24, 18, (u, v) =>
                    {
                        float z = (u - 0.5f) * 2f * deep, sag = Mathf.Sin(v * Mathf.PI) * 0.16f + Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.08f, flare = Mathf.Pow(1f - v, 3f) * 0.16f;
                        return V(s * ((1f - v) * wide - sag + flare + (face < 0 ? -0.03f : 0f)), v * high + 0.02f - Mathf.Sin(u * Mathf.PI) * 0.07f * v, z + Mathf.Sin(u * 6f * Mathf.PI) * 0.015f);
                    }, (u, v) =>
                    {
                        int stripe = Mathf.FloorToInt(u * 6f);
                        var tone = stripe % 2 == 0 ? Kit.Hex("D9705A") : Kit.Hex("F6E6C8");
                        if (v < 0.07f || Mathf.Abs(u - 0.5f) > 0.475f) tone = Kit.Hex("B5503E");
                        return Shade(tone, (face < 0 ? 0.72f : 1f) * (0.94f + 0.1f * Mathf.PerlinNoise(u * 20f, v * 9f)));
                    }, false, false, face * s > 0 ? 1 : -1);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(Timber).Rod(V((wide + 0.1f) * s, -0.1f, (deep + 0.03f) * e), V(-0.24f * s, high + 0.36f, (deep + 0.03f) * e), 0.075f, 0.06f, 12);
                kit.Use("paint").Tint("E8D9B4").Ring(V(0, high + 0.06f, (deep + 0.03f) * e), 0.1f, 0.03f, V(90, 0, 0), 18, 7).Ring(V(0, high + 0.12f, (deep + 0.03f) * e), 0.1f, 0.03f, V(70, 0, 0), 18, 7);
                foreach (int s in new[] { -1, 1 })
                {
                    kit.Rope(V(0, high + 0.05f, (deep + 0.05f) * e), V(1.25f * s, 0.05f, (deep + 1.3f) * e), 0.06f, 0.018f);
                    kit.Use("wood").Tint(TimberDark).Rod(V(1.22f * s, -0.12f, (deep + 1.24f) * e), V(1.3f * s, 0.24f, (deep + 1.4f) * e), 0.035f, 0.045f, 8);
                    kit.Use("paint").Tint("E8D9B4");
                }
            }
            kit.Use("wood").Tint(TimberDark).Rod(V(0, high + 0.02f, -deep - 0.28f), V(0, high + 0.02f, deep + 0.28f), 0.065f, 0.065f, 12);
            // 안쪽 깔개와 베개
            kit.Use("paint").Tint("7C9A86").Box(V(0, 0.06f, 0), V(2.9f, 0.08f, 3.7f), default, 0.03f).Tint("F6E6C8").Box(V(0, 0.09f, 1.55f), V(2.7f, 0.05f, 0.14f)).Box(V(0, 0.09f, -1.55f), V(2.7f, 0.05f, 0.14f));
            kit.Tint("5F86B4").Ball(V(0.5f, 0.22f, -0.35f), V(0.55f, 0.18f, 1.15f), default, 24, 14).Tint("FFF4E0").Ball(V(0.5f, 0.3f, -1.35f), V(0.46f, 0.17f, 0.27f), default, 22, 12);
        });

        public static GameObject Campfire() => Kit.Model("Map Campfire", kit =>
        {
            kit.Use("rock");
            for (int i = 0; i < 10; i++) kit.Rock(Around(i * 36f, 0.94f, 0.1f), V(0.27f, 0.2f + i % 3 * 0.035f, 0.22f), "726E6A", "A8A298", i + 3, V(0, i * 36f, 0), 0.14f, null, 22, 14);
            kit.Tint("3A3230").Lathe(V(0, 0.02f, 0), 28, new[] { Kit.P(0.85f, 0f), Kit.P(0.5f, 0.05f), Kit.P(0f, 0.07f) });
            for (int i = 0; i < 5; i++)
            {
                kit.Use("wood").Tint(i % 2 == 0 ? "6B4A32" : "4A3426").Rod(Around(i * 72f + 10f, 0.62f, 0.06f), Around(i * 72f + 184f, 0.1f, 0.62f), 0.085f, 0.07f, 12);
                kit.Use("paint").Tint("E2C08E").Drum(Around(i * 72f + 10f, 0.63f, 0.02f), 0.06f, 0.03f, 12, 0.01f);
            }
            kit.Use("bright#FF7A2A");
            for (int i = 0; i < 6; i++) kit.Rock(Around(i * 60f, 0.24f, 0.09f), V(0.1f, 0.06f, 0.09f), "C0421C", "FFB04A", i + 1, default, 0.14f, null, 14, 8);
            kit.Fire(V(0, 0.12f, 0), 0.62f, 4);
        });

        public static GameObject Crate() => Kit.Model("Map Crate", kit =>
        {
            for (int i = 0; i < 4; i++)
            {
                float o = -0.33f + i * 0.22f;
                string tone = new[] { "9C673B", "AD7644", "91603A", "A46D3F" }[i];
                foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint(tone).Box(V(o, 0, 0.42f * s), V(0.212f, 0.84f, 0.05f), default, 0.012f).Box(V(0.42f * s, 0, o), V(0.05f, 0.84f, 0.212f), default, 0.012f);
                kit.Tint(tone).Box(V(o, 0.42f, 0), V(0.212f, 0.05f, 0.88f), default, 0.012f).Box(V(o, -0.42f, 0), V(0.212f, 0.05f, 0.88f), default, 0.012f);
            }
            foreach (int s in new[] { -1, 1 })
                foreach (int e in new[] { -1, 1 })
                {
                    kit.Tint(Timber).Box(V(0.44f * s, 0, 0.44f * e), V(0.11f, 0.94f, 0.11f), default, 0.02f).Box(V(0, 0.43f * s, 0.455f * e), V(0.86f, 0.1f, 0.06f), default, 0.015f).Box(V(0.455f * e, 0.43f * s, 0), V(0.06f, 0.1f, 0.86f), default, 0.015f);
                    kit.Use("paint").Tint(MetalDark).Ball(V(0.44f * s, 0.43f * e, 0.505f), 0.024f, 8, 5).Ball(V(0.44f * s, 0.43f * e, -0.505f), 0.024f, 8, 5);
                    kit.Use("wood");
                }
            foreach (int e in new[] { -1, 1 }) kit.Tint(Timber).Beam(V(-0.36f, -0.36f, 0.455f * e), V(0.36f, 0.36f, 0.455f * e), 0.09f, 0.04f);
        });

        // 모닥불 옆에 앉는 통나무. 길이는 z축
        public static GameObject Seat() => Big.Prefab("Map Log", t =>
        {
            Put(t, "Map Log", kit =>
            {
                Color bark = Kit.Hex("7A5A40"), pale = Kit.Hex("9C7A58"), moss = Kit.Hex("7C9E48");
                kit.Use("wood").Surface(40, 26, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, z = (v - 0.5f) * 2.5f, r = 0.33f + 0.025f * Mathf.Sin(z * 2.3f + 1f) + 0.02f * Mathf.Abs(Mathf.Sin(a * 9f + z * 1.4f)) + 0.03f * KitShapes.Bumps(V(Mathf.Cos(a), Mathf.Sin(a), z) * 1.6f);
                    return V(Mathf.Cos(a) * r, 0.27f + Mathf.Sin(a) * r, z);
                }, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, groove = Mathf.Abs(Mathf.Sin(a * 9f + (v - 0.5f) * 3.5f)), g = KitShapes.Bumps(V(u * 9f, v * 7f, 3f));
                    return Color.Lerp(Color.Lerp(Shade(bark, 0.75f), pale, groove * 0.8f), moss, Mathf.Clamp01((Mathf.Sin(a) - 0.45f + g) * 1.6f) * 0.7f);
                }, true, false, 1);
                foreach (int e in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++) kit.Use("paint").Tint(i % 2 == 0 ? "E2C08E" : "C89E68").Extrude(V(0, 0.27f, (1.245f + i * 0.006f) * e), Kit.Disc(0.335f - i * 0.08f, 36), 0.012f, default, 0.002f);
                kit.Use("wood").Tint("7A5A40").Rod(V(0.2f, 0.42f, 0.5f), V(0.44f, 0.6f, 0.62f), 0.075f, 0.055f, 12);
            });
        });

        public static void Fence(Transform t) => Put(t, "Meadow Fence", kit =>
        {
            for (int i = -1; i <= 1; i++)
            {
                var foot = V(i * 1.7f, -0.35f, 0);
                kit.Use("wood").Tint(i == 0 ? Timber : TimberDark).Rod(foot, foot + V(i * -0.05f, 1.5f, 0.02f), 0.115f, 0.1f, 14);
                kit.Use("paint").Tint("D9B27C").Ball(foot + V(i * -0.05f, 1.5f, 0.02f), V(0.105f, 0.05f, 0.105f), default, 16, 8);
            }
            kit.Use("wood").Tint(Plank).Beam(V(-2.05f, 0.42f, 0.12f), V(2.05f, 0.5f, 0.12f), 0.17f, 0.07f).Tint("9C673B").Beam(V(-2.05f, 0.93f, 0.12f), V(2.05f, 0.88f, 0.12f), 0.17f, 0.07f);
            kit.Use("paint").Tint(MetalDark);
            for (int i = -1; i <= 1; i++) foreach (float y in new[] { 0.46f, 0.905f }) kit.Ball(V(i * 1.7f, y, 0.16f), 0.028f, 8, 5);
        });

        public static void Log(Transform t) => Grow(t, "Log_1/Moss", 2.7f, V(0, -0.35f, 0));

        // ---------- 어항 장식으로 쓰는 큰 물건 ----------

        public static void Prop(Element e, Transform t)
        {
            switch (e)
            {
                case Element.Fire:
                    Put(t, "Meadow Volcano", kit =>
                    {
                        kit.Use("rock").Surface(56, 26, (u, v) =>
                        {
                            float a = u * Mathf.PI * 2f, r = Mathf.Lerp(1.2f, 0.46f, Mathf.Pow(v, 0.62f)), y = v * 1.62f;
                            float bump = KitShapes.Bumps(V(Mathf.Sin(a) * 1.7f, y * 1.4f, Mathf.Cos(a) * 1.7f));
                            r *= 1f + bump * 0.3f;
                            return V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                        }, (u, v) => { float a = u * Mathf.PI * 2f, g = KitShapes.Bumps(V(Mathf.Sin(a) * 2.6f, v * 4f, Mathf.Cos(a) * 2.6f)); return Shade(Color.Lerp(Kit.Hex("4A3E42"), Kit.Hex("86706A"), Mathf.Clamp01(0.45f + g * 1.4f)), 1f); }, true, false, 1);
                        kit.Lathe(V(0, 1.4f, 0), 40, new[] { Kit.P(0.52f, 0.1f), Kit.P(0.5f, 0.24f), Kit.P(0.42f, 0.24f), Kit.P(0.36f, 0.1f) }, (u, v) => Kit.Hex("5A4A4C"));
                        kit.Use("bright#FF7A2A").Lathe(V(0, 1.5f, 0), 32, new[] { Kit.P(0.42f, 0f), Kit.P(0.2f, 0.03f), Kit.P(0f, 0.05f) }, (u, v) => Color.Lerp(Kit.Hex("FF8A3A"), Kit.Hex("FFE08A"), v));
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * 90f + 25f;
                            kit.Tube(Enumerable.Range(0, 11).Select(k => { float v = 1f - k / 10f; return Around(a + Mathf.Sin(v * 7f + i) * 7f, Mathf.Lerp(1.2f, 0.46f, Mathf.Pow(Mathf.Lerp(0.35f, 1f, v), 0.62f)) * 1.02f, Mathf.Lerp(0.35f, 1f, v) * 1.62f); }).ToArray(), v => Mathf.Lerp(0.07f, 0.11f, v), 10);
                        }
                        kit.Use("rock");
                        for (int i = 0; i < 6; i++) kit.Rock(Around(i * 60f, 1.18f, 0.1f), V(0.27f, 0.2f + i % 2 * 0.06f, 0.24f), "4A3E42", "86706A", i + 1, V(0, i * 60f, 0), 0.15f, null, 20, 12);
                    });
                    var fire = Group("Fire", t, V(0, 1.55f, 0));
                    Wobble(fire, 9f, V(0, 0, 4), default, V(0.05f, 0.12f, 0.05f));
                    Put(fire, "Meadow Volcano Fire", kit => kit.Fire(Vector3.zero, 0.5f, 6));
                    break;
                case Element.Water:
                    Put(t, "Meadow Spring", kit =>
                    {
                        kit.Use("rock");
                        for (int i = 0; i < 11; i++) kit.Rock(Around(i * 360f / 11f, 1.1f, 0.14f), V(0.38f, 0.3f + i % 3 * 0.07f, 0.29f), "77736E", "ACA79C", i + 1, V(0, i * 360f / 11f, 0), 0.14f, i % 2 == 0 ? "7C9E48" : null, 24, 14);
                        for (int i = 0; i < 5; i++) kit.Rock(Around(i * 72f + 20f, 0.24f, 0.3f), V(0.24f, 0.3f, 0.22f), "8A857E", "BDB6A8", i + 20, V(0, i * 72f, 0), 0.14f, null, 20, 12);
                        kit.Use("gem#58BFE0").Lathe(V(0, 0.22f, 0), 48, new[] { Kit.P(1.02f, 0f), Kit.P(0.98f, 0.05f), Kit.P(0.5f, 0.07f), Kit.P(0f, 0.08f) }, (u, v) => Color.Lerp(Kit.Hex("3E9CC8"), Kit.Hex("8CDCF0"), v));
                    });
                    foreach (int i in new[] { 0, 1 }) Grow(t, "Lily_1/Green", 0.62f, V(0.55f - i * 1.15f, 0.3f, 0.45f - i * 0.8f), i * 130f);
                    var jet = Group("Jet", t, V(0, 0.55f, 0));
                    Wobble(jet, 5f, default, default, V(0.05f, 0.1f, 0.05f));
                    Put(jet, "Meadow Spring Jet", kit =>
                    {
                        kit.Use("gem#7CD4F0").Lathe(Vector3.zero, 28, new[] { Kit.P(0.12f, 0f), Kit.P(0.08f, 0.3f), Kit.P(0.09f, 0.6f), Kit.P(0.2f, 0.84f), Kit.P(0.3f, 0.84f), Kit.P(0.33f, 0.76f), Kit.P(0.35f, 0.8f), Kit.P(0.3f, 0.93f), Kit.P(0.16f, 0.98f), Kit.P(0f, 0.96f) }, (u, v) => Color.Lerp(Kit.Hex("58BFE0"), Kit.Hex("E4FBFF"), v));
                        for (int i = 0; i < 12; i++) kit.Tint("D8F6FF").Ball(Around(i * 30f, 0.42f + i % 3 * 0.07f, 0.3f + i % 4 * 0.12f), V(0.03f, 0.045f, 0.03f), default, 10, 8);
                    });
                    break;
                case Element.Wind:
                    Grow(t, "Birch_1/Mint", 2.7f, V(0, 0, -0.1f));
                    Put(t, "Meadow Pinwheel Post", kit =>
                    {
                        kit.Use("rock").Rock(V(0, 0.08f, 0.16f), V(0.36f, 0.22f, 0.3f), "8A857E", "BDB6A8", 6, default, 0.14f, "7C9E48");
                        kit.Use("wood").Tint("F0E2C6").Rod(V(0, 0, 0.16f), V(0, 2.5f, 0.16f), 0.09f, 0.06f, 14).Tint(TimberDark).Rod(V(0, 2.5f, 0.08f), V(0, 2.5f, 0.34f), 0.055f, 0.045f, 12);
                    });
                    var spin = Group("Pinwheel", t, V(0, 2.5f, 0.34f));
                    Wobble(spin, 1f, default, default, default, V(0, 0, 110));
                    Put(spin, "Meadow Pinwheel", kit =>
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            Color a = Kit.Hex(i % 2 == 0 ? "3FA98C" : "F2C95E"), b = Kit.Hex(i % 2 == 0 ? "9CEAD0" : "FFF0B8");
                            var turn = Quaternion.Euler(0, 0, i * 60f);
                            foreach (int face in new[] { -1, 1 })
                                kit.Use("paint").Surface(10, 12, (u, v) => turn * V((u - 0.1f) * 0.52f * Mathf.Sin(Mathf.PI * (0.12f + v * 0.8f)), 0.08f + v * 1.02f, u * u * 0.2f * Mathf.Sin(Mathf.PI * v) + 0.03f + face * 0.006f), (u, v) => Color.Lerp(a, b, u * 0.7f + v * 0.3f), false, false, face);
                        }
                        kit.Use("paint").Tint(Metal).Ball(V(0, 0, 0.08f), V(0.14f, 0.14f, 0.1f), default, 20, 12);
                    });
                    break;
                default:
                    Grow(t, "Oak_2/Green", 3.6f);
                    Put(t, "Meadow Apples", kit =>
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            var at = Around(i * 137.5f, 0.95f + i % 3 * 0.14f, 1.7f + i % 4 * 0.3f);
                            kit.Use("gem#D8354A").Tint("D8354A").Ball(at, V(0.13f, 0.12f, 0.13f), default, 18, 12);
                            kit.Use("wood").Tint(TimberDark).Rod(at + V(0, 0.1f, 0), at + V(0.02f, 0.2f, 0), 0.014f, 0.01f, 6);
                        }
                    });
                    break;
            }
        }
    }
}
