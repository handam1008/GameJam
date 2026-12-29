using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    /// <summary>
    /// 씬에 놓이지 않고 게임 중에만 나타나는 것의 모델. 길가의 열매 덤불, 꿀떡, 왕관, 안장, 목화솜.
    /// 크기와 원점은 예전 모델과 같다.
    /// </summary>
    static partial class MeadowProps
    {
        [MenuItem("TinyWorld/열매와 꿀떡, 왕관, 안장 다시 만들기")]
        public static void Goods()
        {
            Big.Begin();
            string root = "Assets/RYU/Prefabs/";
            Big.PrefabAt(root + "Berry.prefab", Berry);
            Big.PrefabAt(root + "Cake.prefab", Cake);
            Big.PrefabAt(root + "Crown.prefab", Crown);
            Big.PrefabAt(root + "Saddle.prefab", Saddle);
            Big.PrefabAt(root + "Weapons/Cotton.prefab", Cotton);
            Big.PrefabAt("Assets/RYU/Models/NatureBush.prefab", t => Nature("Bush", t));
            AssetDatabase.SaveAssets();
        }

        public static void Berry(Transform t) => FruitBush(t, "Meadow Berry", 1.4f, 13, 0.06f);

        // 잎이 실제로 있는 자리를 찾아 그 위에 열매 송이를 단다
        // 풀 위로 솟는 둥근 덤불에 도톰한 잎을 둘러 세우고 잎 사이에 열매 송이를 단다
        static void FruitBush(Transform t, string name, float size, int bunches, float berry)
        {
            var wide = V(0.38f, 0.5f, 0.38f) * size;
            var foot = V(0, 0.12f * size, 0);
            Vector3 Way(int i, int count, float low, float high)
            {
                float up = Mathf.Lerp(low, high, (i + 0.5f) / count), a = i * 137.5f * Mathf.Deg2Rad, flat = Mathf.Sqrt(1f - up * up);
                return V(Mathf.Cos(a) * flat, up, Mathf.Sin(a) * flat);
            }
            Put(t, name, kit =>
            {
                kit.Use("paint").Ball(foot, wide * 0.86f, default, 24, 14, d => Color.Lerp(Kit.Hex("24461F"), Kit.Hex("3E7030"), d.y * 0.5f + 0.5f));
                const int leaves = 84;
                for (int i = 0; i < leaves; i++)
                {
                    var way = Way(i, leaves, -0.12f, 0.98f);
                    kit.Within(foot + Vector3.Scale(way, wide) * 0.84f, KitShapes.Lean(way + Vector3.up * 0.35f), Vector3.one, () => Leaf(kit, Vector3.zero, i * 97f, 0.21f * size, 0.13f * size, 40f + i % 4 * 7f));
                }
                for (int i = 0; i < bunches; i++)
                {
                    var way = Way(i, bunches, 0.12f, 0.9f);
                    Bunch(kit, foot + Vector3.Scale(way, wide) * 1.02f, way, berry * (0.88f + i % 3 * 0.12f), i);
                }
            });
        }

        // 가운데가 접힌 도톰한 잎 하나
        static void Leaf(Kit kit, Vector3 at, float yaw, float length, float width, float rise)
        {
            var spin = Quaternion.Euler(0f, yaw, 0f);
            kit.Surface(6, 5, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, wide = width * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.06f + v * 0.92f)), 0.8f), lift = (rise - v * 34f) * Mathf.Deg2Rad, x = Mathf.Cos(a) * wide;
                return at + spin * V(x, Mathf.Sin(lift) * length * v + Mathf.Abs(x) * 0.4f + Mathf.Sin(a) * wide * 0.1f, Mathf.Cos(lift) * length * v);
            }, (u, v) => Color.Lerp(Kit.Hex("3C7430"), Kit.Hex("92C552"), v * 0.75f + 0.25f * Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f))));
        }

        static void Bunch(Kit kit, Vector3 at, Vector3 way, float berry, int seed)
        {
            kit.Within(at, Quaternion.FromToRotation(Vector3.up, way).eulerAngles, Vector3.one, () =>
            {
                kit.Use("paint");
                for (int i = 0; i < 3; i++) Leaf(kit, Vector3.zero, seed * 50f + i * 120f, berry * 3.1f, berry * 1.8f, 16f);
                kit.Use("gem#C42A40");
                for (int i = 0; i < 3; i++)
                {
                    var p = Around(seed * 50f + 60f + i * 120f, berry * 1.02f, berry * (0.75f + i * 0.22f));
                    kit.Ball(p, V(berry, berry * 1.04f, berry), default, 14, 9, d => Color.Lerp(Kit.Hex("A81E38"), Kit.Hex("F2566A"), Mathf.Clamp01(d.y * 0.55f + 0.5f)));
                }
                kit.Use("paint").Tint("5E2A2E");
                for (int i = 0; i < 3; i++) kit.Ball(Around(seed * 50f + 60f + i * 120f, berry * 1.12f, berry * (1.76f + i * 0.22f)), V(berry * 0.22f, berry * 0.09f, berry * 0.22f), default, 6, 4);
            });
        }

        public static void Cake(Transform t) => Put(t, "Meadow Cake", kit =>
        {
            kit.Use("paint");
            for (int i = 0; i < 3; i++) Blade(kit, Around(i * 120f + 180f, 0.16f, 0.03f), i * 120f, 0.76f, 0.62f, 3f, -8f, "3F7F3A", "93C75A", 0.1f, 18);
            for (int i = 0; i < 3; i++) kit.Tint("B4DA7C").Rod(Around(i * 120f, 0.1f, 0.075f), Around(i * 120f, 0.52f, 0.1f), 0.012f, 0.004f, 8);
            void Rice(Vector3 at, string low, string high, float size = 1f) =>
                kit.Use("soft#FFF6EE").Ball(at, V(0.25f, 0.2f, 0.25f) * size, default, 36, 24, d => Color.Lerp(Kit.Hex(low), Kit.Hex(high), Mathf.Clamp01(d.y * 0.6f + 0.55f)));
            string[] low = { "E8A24A", "E07A8C", "7FA850" }, high = { "FFDC96", "FFB9C2", "BEE08E" };
            for (int i = 0; i < 3; i++) Rice(Around(i * 120f + 60f, 0.262f, 0.26f), low[i], high[i]);
            var top = V(0, 0.56f, 0);
            Rice(top, "F0D8C8", "FFFBF2", 1.02f);
            // 위에서 흘러내린 꿀
            kit.Use("gem#D98A14").Surface(72, 20, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, drip = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(a * 5f + 0.8f * Mathf.Sin(a * 2f)), 2f), down = v * (0.85f + drip * (0.75f + 0.25f * Mathf.Sin(a * 3f + 1f)));
                float thick = 1.02f + 0.075f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(v, 6f))) + 0.03f * drip * Mathf.Sin(v * Mathf.PI);
                return top + Vector3.Scale(V(Mathf.Sin(down) * Mathf.Cos(a), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(a)), V(0.255f, 0.204f, 0.255f)) * thick;
            }, (u, v) => Color.Lerp(Kit.Hex("FFD060"), Kit.Hex("E89A1E"), v));
            kit.Use("paint").Tint("FFF0CC");
            for (int i = 0; i < 9; i++)
            {
                float down = 0.18f + i % 3 * 0.24f;
                var way = Quaternion.Euler(0f, i * 137.5f, 0f) * V(0, Mathf.Cos(down), Mathf.Sin(down));
                kit.Ball(top + Vector3.Scale(way, V(0.255f, 0.204f, 0.255f)) * 1.1f, V(0.011f, 0.007f, 0.02f), V(0, i * 71f, 0), 8, 5);
            }
        });

        public static void Crown(Transform t)
        {
            Wobble(t, 1f, default, V(0, 0.03f, 0), default, V(0, 40, 0));
            Put(t, "Meadow Crown", kit =>
            {
                float Peak(float u) => Mathf.Pow(Mathf.Abs(Mathf.Cos(u * Mathf.PI * 5f)), 2.2f);
                float Wide(float y) => 0.285f + 0.2f * y * y + 0.05f * y;
                kit.Use("paint").Surface(140, 24, (u, v) =>
                {
                    // 띠의 단면을 한 바퀴: 바깥을 올라가 안쪽으로 내려온다
                    float a = u * Mathf.PI * 2f, high = 0.13f + 0.24f * Peak(u), turn = v * Mathf.PI * 2f;
                    float y = 0.03f + (high - 0.03f) * (0.5f - 0.5f * Mathf.Cos(turn)), r = Wide(y) + Mathf.Sin(turn) * 0.017f;
                    return V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                }, (u, v) => Color.Lerp(Kit.Hex("B87A10"), Kit.Hex("FFD23C"), 0.35f + 0.65f * (0.5f - 0.5f * Mathf.Cos(v * Mathf.PI * 2f))), true, true);
                kit.Tint("F0B41E").Ring(V(0, 0.035f, 0), 0.292f, 0.024f, default, 64, 12).Ring(V(0, 0.118f, 0), 0.303f, 0.013f, default, 64, 10);
                for (int i = 0; i < 5; i++)
                {
                    kit.Use("soft#FFF4EC").Tint("FFF8F0").Ball(Around(i * 72f, Wide(0.37f), 0.395f), 0.036f, 20, 14);
                    bool red = i % 2 == 0;
                    kit.Use(red ? "gem#D8354A" : "gem#3E8CD8").Tint(red ? "E8506A" : "6AB4F0").Ball(Around(i * 72f, Wide(0.2f) + 0.016f, 0.2f), V(0.033f, 0.043f, 0.018f), V(0, i * 72f, 0), 18, 12);
                }
                for (int i = 0; i < 20; i++) kit.Use("soft#FFF4EC").Tint("FFF8F0").Ball(Around(i * 18f, 0.309f, 0.077f), 0.013f, 10, 7);
                // 안쪽의 벨벳 모자
                kit.Use("paint").Lathe(V(0, 0.03f, 0), 40, new[] { Kit.P(0.27f, 0f), Kit.P(0.272f, 0.05f), Kit.P(0.25f, 0.1f), Kit.P(0.2f, 0.14f), Kit.P(0.12f, 0.165f), Kit.P(0f, 0.172f) }, (u, v) => Shade(Color.Lerp(Kit.Hex("7E1E34"), Kit.Hex("C24058"), v), 0.94f + 0.08f * Mathf.Cos(u * Mathf.PI * 20f)));
            });
        }

        public static void Saddle(Transform t) => Put(t, "Meadow Saddle", kit =>
        {
            // 등껍데기를 덮는 천. 옆으로 갈수록 늘어진다
            float Drape(float x) => 0.02f - 0.62f * x * x - 0.5f * x * x * x * x;
            Vector3 Cloth(float x, float z) => V(x, Drape(x) - 0.1f * z * z, z);
            kit.Use("paint").Surface(56, 40, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, around = Mathf.Cos(a), side = Mathf.Sign(around) * Mathf.Pow(Mathf.Abs(around), 0.55f) * 0.45f, z = (v - 0.5f) * 0.78f;
                side *= Mathf.Pow(Mathf.Max(0.0001f, 1f - Mathf.Pow(Mathf.Abs(v * 2f - 1f), 8f)), 0.25f);
                return Cloth(side, z) + V(0, Mathf.Sin(a) * 0.022f - 0.03f, 0);
            }, (u, v) =>
            {
                float x = Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2f)), z = Mathf.Abs(v * 2f - 1f);
                return x > 0.86f || z > 0.88f ? Kit.Hex("F2BE34") : Shade(Kit.Hex("C24A3E"), 0.94f + 0.08f * Mathf.Sin(v * 60f));
            });
            // 앞뒤가 솟은 가죽 안장
            kit.Use("paint").Surface(40, 40, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, end = Mathf.Abs(v * 2f - 1f), z = Mathf.Lerp(-0.33f, 0.31f, v);
                float wide = Mathf.Lerp(0.3f, 0.19f, v) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(end, 5f)), 0.5f) + 0.004f, thick = 0.055f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(end, 6f)), 0.5f) + 0.002f;
                float x = Mathf.Cos(a) * wide, up = (v < 0.5f ? 0.2f : 0.13f) * Mathf.Pow(end, 2.6f);
                return V(x, 0.07f + up + Mathf.Sin(a) * thick - x * x * 1.1f, z);
            }, (u, v) => Shade(Color.Lerp(Kit.Hex("6A3C22"), Kit.Hex("B0703E"), 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f)), Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) < 0.3f ? 0.8f : 1f));
            // 앞의 손잡이
            kit.Use("paint").Tint("E6AC22").Tube(new[] { V(0, 0.16f, 0.24f), V(0, 0.23f, 0.27f), V(0, 0.29f, 0.285f) }, v => 0.032f - 0.008f * v, 14).Ball(V(0, 0.32f, 0.29f), V(0.056f, 0.036f, 0.056f), default, 20, 12);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("paint").Tint("5E3620");
                kit.Tube(new[] { V(0.27f * s, 0.02f, 0.03f), V(0.38f * s, -0.07f, 0.03f), V(0.46f * s, -0.2f, 0.03f), V(0.49f * s, -0.36f, 0.03f) }, v => 0.02f, 10);
                kit.Use("paint").Tint("E6AC22").Ball(V(0.425f * s, -0.12f, 0.03f), 0.034f, 14, 10);
                // 등자
                var foot = V(0.49f * s, -0.36f, 0.03f);
                kit.Tube(Enumerable.Range(0, 17).Select(i => { float a = Mathf.Lerp(-0.72f, 0.72f, i / 16f) * Mathf.PI; return foot + V(0, -0.09f + Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.075f); }).ToArray(), v => 0.013f, 10);
                kit.Box(foot + V(0, -0.147f, 0), V(0.07f, 0.02f, 0.13f), default, 0.008f);
                // 천 끝의 방울
                foreach (float z in new[] { -0.34f, 0.34f }) kit.Tint("F2BE34").Ball(Cloth(0.43f * s, z) + V(0, -0.055f, 0), 0.028f, 14, 10);
            }
        });

        // 벌어진 꼬투리에 담긴 목화솜
        public static void Cotton(Transform t) => Put(t, "Meadow Cotton", kit =>
        {
            var tufts = Enumerable.Range(0, 15).Select(i => { float y = 1f - (i + 0.5f) * 2f / 15f, a = i * 2.4f; return V(Mathf.Cos(a) * Mathf.Sqrt(1f - y * y), y, Mathf.Sin(a) * Mathf.Sqrt(1f - y * y)); }).ToArray();
            float Fluff(Vector3 d) => tufts.Max(p => Mathf.Exp((Vector3.Dot(d, p) - 1f) * 7f));
            kit.Use("soft#FFFFFF").Surface(72, 48, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI;
                var d = V(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                return d * (0.115f + 0.085f * Fluff(d) + 0.022f * KitShapes.Bumps(d * 7f));
            }, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI;
                return Color.Lerp(Kit.Hex("D8C8B4"), Kit.Hex("FFFCF4"), Mathf.Clamp01(Fluff(V(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a))) * 1.5f - 0.3f));
            });
            kit.Use("paint");
            for (int i = 0; i < 5; i++) Blade(kit, V(0, -0.2f, 0), i * 72f, 0.24f, 0.13f, 18f, -62f, "5E4026", "A87C4A", 0.16f, 12);
        });
    }
}
