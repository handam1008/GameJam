using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 할 일이 있는 마을 건물. 팻말 대신 건물 모양만 보고 무엇을 하는 곳인지 알 수 있게 한다.
    // 왕관은 촌장, 잠자는 달팽이는 쉼터처럼 같은 일을 하는 집은 어느 마을에서나 같은 표시를 단다
    static partial class BigMapBuilder
    {
        // 씬은 건드리지 않고 프리팹만 고친다. 이 프리팹을 쓰는 씬에는 저절로 나타난다
        [MenuItem("TinyWorld/마을 건물 모양 다시 만들기")]
        static void Traits()
        {
            Big.Begin();
            ChiefHouse(); NetHouse(); ShopHouse(); RestHouse(); HatcheryHouse(); DressHomes();
            ShellChief(); ShellBreath(); ShellPearl(); ShellRest();
            StiltLantern(); StiltHerb(); StiltChief(); StiltInn(); StiltBoatman();
            AssetDatabase.SaveAssets();
        }

        // ---------- 같이 쓰는 표시 ----------

        static void Both(Kit kit, int across, int along, Func<float, float, Vector3> at, Func<float, float, Color> paint = null, bool loop = false)
        {
            kit.Surface(across, along, at, paint, loop, false, 1);
            kit.Surface(across, along, at, paint, loop, false, -1);
        }

        static void Crown(Kit kit, Vector3 at, float r, float h)
        {
            kit.Use("paint").Tint("F2B731").Lathe(at, 40, new[] { Kit.P(r * 0.9f, 0), Kit.P(r * 1.06f, 0), Kit.P(r * 1.1f, h * 0.05f), Kit.P(r * 1.03f, h * 0.1f), Kit.P(r * 1.03f, h * 0.34f), Kit.P(r * 1.1f, h * 0.38f), Kit.P(r * 1.06f, h * 0.43f), Kit.P(r * 0.92f, h * 0.43f), Kit.P(r * 0.9f, 0) });
            const int n = 8;
            for (int i = 0; i < n; i++)
                kit.Within(at, i * 360f / n, () =>
                {
                    float w = r * 0.42f;
                    kit.Use("paint").Tint("F7C545").Extrude(V(0, h * 0.4f, r * 0.94f), new[] { new Vector2(-w, 0), new Vector2(w, 0), new Vector2(w * 0.42f, h * 0.26f), new Vector2(0, h * 0.6f), new Vector2(-w * 0.42f, h * 0.26f) }, r * 0.1f, default, r * 0.02f, true);
                    kit.Tint("FFE08A").Ball(V(0, h * 1.03f, r * 0.99f), r * 0.12f, 12, 8);
                    kit.Use(i % 2 == 0 ? "bright#F0485E" : "bright#4FB4F0").Ball(V(0, h * 0.22f, r * 1.04f), V(r * 0.12f, r * 0.12f, r * 0.06f), default, 12, 8);
                });
        }

        // 길게 늘어뜨린 깃발. 위 가운데가 기준점이다
        static void Banner(Kit kit, Vector3 at, float yaw, float w, float h, string tone, string trim) => kit.Within(at, yaw, () =>
        {
            kit.Use("wood").Tint("8D6244").Rod(V(-w * 0.62f, 0.06f, 0), V(w * 0.62f, 0.06f, 0), 0.07f, 0.07f, 8);
            kit.Use("paint").Tint("F2C14E"); foreach (int s in new[] { -1, 1 }) kit.Ball(V(w * 0.66f * s, 0.06f, 0), 0.12f, 10, 7);
            Both(kit, 12, 12, (u, v) => V((u - 0.5f) * w, -v * h * (1f - 0.16f * Mathf.Abs(u - 0.5f) * 2f * Mathf.Clamp01(v * 6f - 5f)), 0.05f + 0.07f * Mathf.Sin(v * 6f + u * 2f) * v), (u, v) => Kit.Hex(u < 0.09f || u > 0.91f || v > 0.9f ? trim : tone));
            kit.Within(V(0, -h * 0.44f, 0.16f), 0f, () => kit.Use("paint").Tint(trim).Extrude(V(0, 0, 0), new[] { new Vector2(-0.3f, -0.2f), new Vector2(0.3f, -0.2f), new Vector2(0.36f, 0.24f), new Vector2(0.15f, 0.04f), new Vector2(0, 0.32f), new Vector2(-0.15f, 0.04f), new Vector2(-0.36f, 0.24f) }.Select(p => p * w).ToArray(), 0.04f, default, 0.01f));
        });

        static void Carpet(Kit kit, float from, float to, float w, float y, string tone = "C93A46")
        {
            kit.Use("paint").Tint("F2B731").Box(V(0, y, (from + to) / 2f), V(w, 0.05f, to - from), default, 0.015f).Tint(tone).Box(V(0, y + 0.02f, (from + to) / 2f), V(w * 0.8f, 0.05f, to - from - 0.24f), default, 0.015f);
        }

        // 잠모자를 쓰고 자는 달팽이. 머리가 +z를 본다. 길이는 size의 4.6배쯤이다
        static void SleepySnail(Kit kit, Vector3 at, float yaw, float size, string shell, string band, string body = "F6D9A8", string cap = "5B7FD0") => kit.Within(at, V(0, yaw, 0), Vector3.one * size, () =>
        {
            kit.Use("paint").Tint(body).Tube(new[] { V(0, 0.08f, -2.1f), V(0, 0.24f, -1.4f), V(0, 0.38f, -0.4f), V(0, 0.42f, 0.7f), V(0.04f, 0.5f, 1.5f) }, q => Mathf.Lerp(0.08f, 0.56f, Mathf.Sqrt(q)), 16);
            kit.Ball(V(0.06f, 0.64f, 1.85f), V(0.7f, 0.6f, 0.64f), default, 20, 13);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint("3A2C34").Tube(Enumerable.Range(0, 9).Select(i => { float a = Mathf.PI * i / 8f; return V(0.06f + 0.29f * s + Mathf.Cos(a) * 0.15f, 0.7f - Mathf.Sin(a) * 0.09f, 2.45f - 0.05f * Mathf.Abs(Mathf.Cos(a))); }).ToArray(), q => 0.032f, 6);
                kit.Tint("F59AA6").Ball(V(0.06f + 0.46f * s, 0.5f, 2.31f), V(0.12f, 0.08f, 0.06f), V(0, 30f * s, 0), 10, 6);
                kit.Tint(body).Tube(new[] { V(0.06f + 0.42f * s, 1.02f, 1.95f), V(0.06f + 0.62f * s, 1.26f, 2.05f), V(0.06f + 0.84f * s, 1.1f, 2.2f) }, q => 0.07f, 8).Ball(V(0.06f + 0.86f * s, 1.05f, 2.22f), 0.13f, 10, 7);
                // 양쪽에서 다 보이는 소용돌이 껍데기
                Color a_ = Kit.Hex(shell), b_ = Kit.Hex(band);
                kit.Tube(Enumerable.Range(0, 71).Select(i => { float q = i / 70f, w = q * 2.35f * Mathf.PI * 2f - 0.9f; return V((1f - q) * 0.42f * s, 1.4f + Mathf.Sin(w) * q * 0.98f, -0.4f + Mathf.Cos(w) * q * 0.98f); }).ToArray(), q => 0.13f + 0.36f * q, 14, (u, v) => Color.Lerp(a_, b_, Mathf.Pow(0.5f + 0.5f * Mathf.Sin(v * 62f), 3f) * 0.8f));
            }
            kit.Tint("3A2C34").Tube(new[] { V(0.0f, 0.47f, 2.44f), V(0.06f, 0.44f, 2.46f), V(0.12f, 0.47f, 2.44f) }, q => 0.024f, 5);
            // 잠모자
            Color c = Kit.Hex(cap), w_ = Kit.Hex("FFF6E2");
            kit.Tube(new[] { V(0.06f, 1.02f, 1.72f), V(0.06f, 1.42f, 1.6f), V(-0.2f, 1.78f, 1.3f), V(-0.62f, 1.78f, 1f), V(-0.95f, 1.44f, 0.86f) }, q => Mathf.Lerp(0.56f, 0.09f, Mathf.Pow(q, 0.8f)), 16, (u, v) => Mathf.FloorToInt(v * 9f) % 2 == 0 ? c : w_);
            kit.Tint("FFF6E2").Ring(V(0.06f, 1.04f, 1.74f), 0.52f, 0.13f, V(-8f, 0, 0), 22, 8).Ball(V(-0.98f, 1.3f, 0.85f), 0.2f, 12, 8);
            kit.Use("bubble").Ball(V(0.44f, 0.66f, 2.78f), 0.32f, 16, 11);
        });

        // 조각보 이불. at(u, v)는 이불이 덮는 면이다
        static void Quilt(Kit kit, int nu, int nv, Func<float, float, Vector3> at, params string[] tones)
        {
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int i_ = i, j_ = j;
                    kit.Use("paint").Tint(tones[(i * 2 + j * 3) % tones.Length]).Surface(4, 4, (u, v) =>
                    {
                        Vector3 p = at((i_ + u) / nu, (j_ + v) / nv), a = at((i_ + u) / nu + 0.01f, (j_ + v) / nv), b = at((i_ + u) / nu, (j_ + v) / nv + 0.01f);
                        var n = Vector3.Cross(b - p, a - p).normalized;
                        return p + (n.y < 0f ? -n : n) * (0.05f + 0.13f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI));
                    }, null, false, false, 0);
                }
        }

        static void Pillow(Kit kit, Vector3 at, Vector3 size, float yaw = 0f) => kit.Within(at, yaw, () => { kit.Use("paint").Tint("FFFDF4").Ball(Vector3.zero, size / 2f, default, 18, 10); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) kit.Ball(V(size.x * 0.42f * a, 0, size.z * 0.42f * b), V(size.x * 0.13f, size.y * 0.24f, size.z * 0.13f), default, 10, 6); });

        // 입을 벌린 큰 조개. 앞(+z)으로 벌어진다
        static void Clam(Kit kit, Vector3 at, float size, float open, string dark, string pale, bool lower = true) => kit.Within(at, V(0, 0, 0), Vector3.one * size, () =>
        {
            Vector3 Valve(float u, float v, float lift, float inset)
            {
                float a = Mathf.Lerp(-86f, 86f, u) * Mathf.Deg2Rad, r = 2f * v, wave = v * v * (0.2f * Mathf.Cos(u * Mathf.PI * 12f));
                return V(Mathf.Sin(a) * (r + wave * 0.4f), lift * (0.95f * Mathf.Sin(v * 2.2f) + wave * 0.6f) - inset * lift, Mathf.Cos(a) * (r + wave));
            }
            foreach (int s in lower ? new[] { 1, -1 } : new[] { 1 })
                kit.Within(V(0, 0.8f, -1.1f), V(s > 0 ? -open : 4f, 0, 0), Vector3.one, () =>
                {
                    kit.Use("shell").Surface(48, 12, (u, v) => Valve(u, v, s, 0f), (u, v) => Color.Lerp(Kit.Hex(dark), Kit.Hex(pale), v) * (Mathf.Cos(u * Mathf.PI * 12f) > 0f ? 1f : 0.86f), false, false, s);
                    kit.Surface(48, 12, (u, v) => Valve(u, v, s, 0.07f), (u, v) => Color.Lerp(Kit.Hex("FFE8F2"), Kit.Hex("FF9FC4"), v * v), false, false, -s);
                });
        });

        // 버섯집 갓 위의 한 점. v는 0이 가장자리, 1이 꼭대기
        static Vector3 OnCap(float size, float yaw, float v, float lift = 0f)
        {
            var line = new[] { new Vector2(0.985f, 0.08f), new Vector2(0.93f, 0.26f), new Vector2(0.82f, 0.46f), new Vector2(0.66f, 0.67f), new Vector2(0.46f, 0.85f), new Vector2(0.23f, 0.965f), new Vector2(0f, 1f) };
            float k = Mathf.Clamp01(v) * (line.Length - 1);
            int i = Mathf.Min((int)k, line.Length - 2);
            var p = Vector2.Lerp(line[i], line[i + 1], k - i);
            var n = Vector2.Lerp(new Vector2(1f, 0.15f), new Vector2(0f, 1f), v).normalized * lift;
            return Quaternion.Euler(0, yaw, 0) * V(0, (3.75f * size - 0.12f) + p.y * 4f * size + n.y, p.x * 5.1f * size + n.x);
        }

        // 껍질을 모자처럼 쓰고 알에서 나오는 새끼 달팽이
        static void Hatching(Kit kit, Vector3 at, float size, string tone, string dots, int seed)
        {
            Egg(kit, at, size, tone, dots, true, seed);
        }

        // ---------- 버섯마을 ----------

        static GameObject ChiefHouse() => MushroomHouse("House Chief", "D9423A", 1.45f, 3, kit =>
        {
            // 갓 위에 얹힌 둘째 층과 왕관
            float y = 9.6f;
            kit.Use("paint").Lathe(V(0, y, 0), 28, new[] { Kit.P(2.5f, 0), Kit.P(2.55f, 0.1f), Kit.P(2.2f, 1.6f), Kit.P(2f, 3.4f), Kit.P(0, 3.6f) }, (u, v) => Color.Lerp(Kit.Hex("D9C196"), Kit.Hex("FFF1D6"), v * 2.4f));
            kit.Cap(V(0, y + 3.1f, 0), 4.5f, 3.4f, "D9423A", "EFD9A9", "FFF8E6", 9, 0.16f, 8, 0.13f);
            foreach (float a in new[] { 0f, 90f, 180f, 270f }) RoundWindow(kit, Quaternion.Euler(0, a, 0) * V(0, 0, 2.2f) + V(0, y + 1.9f, 0), 0.62f, a);
            kit.Use("wood").Tint("B98A5E").Ring(V(0, y + 0.35f, 0), 3.35f, 0.16f, default, 36, 7, 0.6f);
            for (int i = 0; i < 18; i++) { var o = Quaternion.Euler(0, i * 20f, 0) * V(0, 0, 3.35f); kit.Rod(V(0, y + 0.2f, 0) + o, V(0, y + 1.2f, 0) + o, 0.07f, 0.06f, 6); }
            kit.Tint("8D6244").Ring(V(0, y + 1.22f, 0), 3.35f, 0.08f, default, 36, 6);
            Crown(kit, V(0, y + 5.1f, 0), 3.15f, 3f);
            // 문 양옆 깃발과 붉은 융단, 사람들을 부르는 큰 나팔
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("8D6244").Rod(V(3.1f * s, -0.4f, 5.6f), V(3.1f * s, 5.3f, 5.6f), 0.13f, 0.1f, 9);
                Banner(kit, V(3.1f * s, 5.1f, 5.76f), 0f, 1.5f, 3.6f, "C93A46", "F2C14E");
                kit.Use("paint").Tint("F2C14E").Ball(V(3.1f * s, 5.5f, 5.6f), 0.24f, 12, 8);
            }
            Carpet(kit, 4.4f, 8.6f, 2.1f, 0.16f);
        });

        static GameObject NetHouse() => MushroomHouse("House Net", "3F7FCB", 1f, 7, kit =>
        {
            // 갓을 통째로 덮은 큰 그물. 가장자리에 찌와 추가 달렸다
            kit.Use("paint").Tint("FFF1CC");
            const int lines = 26;
            Vector3 Hang(float yaw, float k) { var edge = OnCap(1f, yaw, 0f, 0.1f); return Vector3.Lerp(edge, edge + V(0, -1.5f + 0.35f * Mathf.Sin(yaw * 0.12f), 0) - Vector3.Scale(edge, V(0.03f, 0, 0.03f)), k); }
            for (int i = 0; i < lines; i++)
            {
                float yaw = i * 360f / lines;
                kit.Tube(Enumerable.Range(0, 13).Select(k => OnCap(1f, yaw, 1f - k / 12f, 0.1f)).Append(Hang(yaw, 0.5f)).Append(Hang(yaw, 1f)).ToArray(), q => 0.045f, 5);
            }
            foreach (float v in new[] { 0.02f, 0.16f, 0.3f, 0.45f, 0.6f, 0.76f, 0.9f }) kit.Tube(Enumerable.Range(0, 53).Select(i => OnCap(1f, i * 360f / 52f, v, 0.1f)).ToArray(), q => 0.045f, 5);
            foreach (float k in new[] { 0.5f, 1f }) kit.Tube(Enumerable.Range(0, 53).Select(i => Hang(i * 360f / 52f, k)).ToArray(), q => k > 0.9f ? 0.07f : 0.045f, 5);
            for (int i = 0; i < lines; i++) kit.Tint(i % 2 == 0 ? "E8603C" : "FFFDF4").Ball(Hang(i * 360f / lines, 1f), V(0.24f, 0.2f, 0.24f), default, 10, 7);
            // 지붕보다 높은 큰 잠자리채
            kit.Within(V(4.3f, 0, 2.2f), V(-6f, 0, 11f), Vector3.one, () =>
            {
                kit.Use("wood").Tint("B98A5E").Rod(V(0, -0.6f, 0), V(0, 9.6f, 0), 0.19f, 0.14f, 10);
                kit.Use("paint").Tint("E8603C"); for (int i = 0; i < 5; i++) kit.Ring(V(0, 1.2f + i * 0.24f, 0), 0.2f, 0.07f, default, 14, 6);
                kit.Tint("6E472D").Ring(V(0, 11.3f, 0), 1.75f, 0.15f, V(90, 0, 0), 32, 8);
                Vector3 Bag(float u, float v) { float a = u * Mathf.PI * 2f, k = Mathf.Pow(1f - v * 0.97f, 0.55f) * 1.7f; return V(Mathf.Cos(a) * k - v * v * 0.9f, 11.3f + Mathf.Sin(a) * k - v * 1.2f, -v * 3f); }
                kit.Tint("EAF6F0");
                for (int i = 0; i < 18; i++) kit.Tube(Enumerable.Range(0, 9).Select(k => Bag(i / 18f, k / 8f)).ToArray(), q => 0.035f, 5);
                for (int k = 1; k < 7; k++) kit.Tube(Enumerable.Range(0, 25).Select(i => Bag(i / 24f, k / 7f)).ToArray(), q => 0.035f, 5);
            });
            // 실이 감긴 큰 실패
            foreach (var (x, z, tone, k) in new[] { (-3.5f, 3.2f, "F2C14E", 1f), (-4.5f, 1.9f, "E8603C", 0.8f) })
            {
                kit.Use("wood").Tint("A87A50").Drum(V(x, -0.1f, z), 0.85f * k, 0.24f, 20, 0.05f).Drum(V(x, 1.5f * k, z), 0.85f * k, 0.22f, 20, 0.05f).Drum(V(x, 0, z), 0.3f * k, 1.95f * k, 12, 0.03f);
                kit.Use("paint").Tint(tone); for (int i = 0; i < 9; i++) kit.Ring(V(x, 0.24f + i * 0.145f * k, z), 0.52f * k, 0.12f * k, V(i % 2 == 0 ? 3f : -3f, 0, 0), 20, 7);
            }
        });

        static GameObject ShopHouse() => MushroomHouse("House Shop", "E8923A", 1f, 12, kit =>
        {
            // 문을 감싸는 줄무늬 차양과 양쪽 진열대
            kit.Use("paint").Awning(V(0, 3.75f, 2f), 8.4f, 3f, 0.95f, "E8483C", "FFF8E6", 10);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("7A5238").Rod(V(3.95f * s, -0.4f, 4.75f), V(3.95f * s, 2.85f, 4.75f), 0.12f, 0.1f, 9);
                kit.Tint("B98A5E").Box(V(2.75f * s, 0.5f, 4.1f), V(2.2f, 1f, 1.1f), default, 0.05f).Tint("8D6244").Box(V(2.75f * s, 1.05f, 4.1f), V(2.4f, 0.13f, 1.35f), default, 0.03f);
                for (int c = 0; c < 3; c++)
                {
                    float x = 2.75f * s - 0.72f + c * 0.72f;
                    kit.Use("wood").Tint("A67C52").Box(V(x, 1.22f, 4.2f), V(0.64f, 0.22f, 1f), V(16, 0, 0), 0.03f);
                    kit.Use("paint").Tint((s > 0 ? new[] { "E8483C", "F6C445", "7DBB4B" } : new[] { "9FDCF2", "C79BFF", "F28A3A" })[c]);
                    for (int i = 0; i < 6; i++) kit.Ball(V(x - 0.17f + (i % 3) * 0.17f, 1.46f - (i / 3) * 0.1f, 4f + (i / 3) * 0.36f), 0.14f, 9, 6);
                }
            }
            // 갓 위의 큰 바구니. 물건이 넘치게 담겼다
            kit.Within(V(0, 7f, 0), 0f, () =>
            {
                kit.Use("wood").Lathe(V(0, -0.2f, 0), 36, new[] { Kit.P(0, 0.1f), Kit.P(1.9f, 0), Kit.P(2.15f, 0.7f), Kit.P(2.5f, 1.7f), Kit.P(2.32f, 1.72f), Kit.P(2f, 0.8f), Kit.P(0, 0.9f) }, (u, v) => Kit.Hex((Mathf.RoundToInt(u * 36f) + Mathf.FloorToInt(v * 12f)) % 2 == 0 ? "D9A860" : "B9854A"));
                kit.Tint("A2713C").Ring(V(0, 1.55f, 0), 2.45f, 0.19f, default, 36, 8);
                kit.Tube(Enumerable.Range(0, 21).Select(i => { float a = Mathf.PI * i / 20f; return V(Mathf.Cos(a) * 2.42f, 1.5f + Mathf.Sin(a) * 3.6f, 0); }).ToArray(), q => 0.17f, 9);
                kit.Use("paint").Tint("E8483C").Ball(V(-0.95f, 2.2f, 0.95f), V(1f, 0.94f, 1f), default, 20, 13).Tint("6E472D").Rod(V(-0.95f, 3f, 0.95f), V(-0.82f, 3.5f, 0.95f), 0.09f, 0.06f, 7).Tint("6FAE48").Ball(V(-0.5f, 3.35f, 0.98f), V(0.4f, 0.08f, 0.2f), V(0, 0, 20f), 10, 6);
                kit.Conch(V(1.05f, 1.6f, 0.95f), 0.85f, 1.9f, 3f, "7DC4E8", "FFFDF4", V(14f, 0, -16f), 0.3f, 0.85f, 24, 26);
                kit.Tint("FFE29A").Lathe(V(0.15f, 1.5f, -0.9f), 20, new[] { Kit.P(0, 0), Kit.P(0.8f, 0), Kit.P(0.86f, 0.3f), Kit.P(0.86f, 1.5f), Kit.P(0.6f, 1.85f), Kit.P(0.6f, 2.05f), Kit.P(0, 2.05f) }).Tint("C9502A").Drum(V(0.15f, 3.5f, -0.9f), 0.7f, 0.34f, 20, 0.06f);
                kit.Cap(V(-1.25f, 2.3f, -0.7f), 0.95f, 0.8f, "8A5CC4", "EFD9A9", "FFF8E6", 5, 0.16f, 4, 0.12f, V(0, 0, 14f)).Tint("FFF1D6").Rod(V(-1.2f, 1.3f, -0.7f), V(-1.27f, 2.4f, -0.7f), 0.36f, 0.3f, 12);
                kit.Use("wood").Tint("D9C08C"); for (int i = 0; i < 4; i++) kit.Ring(V(0.1f, 2.05f + i * 0.13f, 1.35f), 0.5f, 0.1f, V(74f, 0, 0), 18, 7);
            });
            Crate(kit, V(-4.9f, 0, 2.6f), 0.95f, 14f); Crate(kit, V(-4.7f, 0.95f, 2.5f), 0.7f, -12f, "C79A68");
            Barrel(kit, V(4.9f, 0, 2.5f), 0.5f, 1.2f); Barrel(kit, V(5.3f, 0, 1.4f), 0.46f, 1.1f, "9A6A42");
        });

        static GameObject RestHouse() => MushroomHouse("House Rest", "8A5CC4", 1.08f, 17, kit =>
        {
            // 갓을 침대 삼아 조각보 이불을 덮고 자는 달팽이
            Quilt(kit, 9, 4, (u, v) => OnCap(1.08f, Mathf.Lerp(-96f, 96f, u), Mathf.Lerp(0.03f, 0.8f, v), 0.04f), "F5D9E6", "B79AE8", "FFF4DC", "8FC7EE");
            Pillow(kit, V(2.5f, 8.05f, 0.2f), V(2.3f, 1f, 2.9f), 0f);
            SleepySnail(kit, V(-0.7f, 7.75f, 0f), 90f, 1.55f, "8FC7EE", "FFF4DC");
            // 은은한 초승달 등
            kit.Use("wood").Tint("6E472D").Tube(new[] { V(-4.6f, 5f, -1f), V(-4.9f, 9f, -1f), V(-4.2f, 11.4f, -1f), V(-3f, 11.9f, -1f) }, q => 0.13f, 8);
            kit.Use("bright#FFE08A").Tube(Enumerable.Range(0, 17).Select(i => { float a = Mathf.Lerp(-2.2f, 2.2f, i / 16f); return V(-2.6f - Mathf.Cos(a) * 1f, 10.7f + Mathf.Sin(a) * 1f, -1f); }).ToArray(), q => 0.06f + 0.36f * Mathf.Sin(q * Mathf.PI), 10);
            // 짚자리와 김이 나는 목욕통
            kit.Within(V(-4.7f, 0, 0.6f), -78f, () =>
            {
                kit.Use("wood").Tint("A87A50");
                foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -1.1f, 1.5f }) kit.Rod(V(1.9f * s, -0.4f, z), V(1.9f * s, z < 0 ? 2.9f : 2.25f, z), 0.1f, 0.09f, 8);
                kit.Tint("8A5CC4").Slab(V(-2.35f, 2.15f, 2f), V(2.35f, 2.15f, 2f), V(2.35f, 3.1f, -1.6f), V(-2.35f, 3.1f, -1.6f), 0.14f);
                kit.Use("paint").Tint("E6C56E").Ball(V(-0.75f, 0.1f, 0.1f), V(0.95f, 0.34f, 0.95f), default, 16, 8).Tint("D9B45C").Ball(V(0.95f, 0.08f, -0.1f), V(0.8f, 0.28f, 0.85f), default, 16, 8);
            });
            kit.Use("wood").Tint("B98A5E").Lathe(V(4.2f, -0.2f, 2.8f), 24, new[] { Kit.P(0, 0), Kit.P(1.1f, 0), Kit.P(1.3f, 1.25f), Kit.P(1.14f, 1.27f), Kit.P(1f, 0.85f), Kit.P(0, 0.85f) }, (u, v) => Kit.Hex(Mathf.RoundToInt(u * 24f) % 2 == 0 ? "B98A5E" : "9A6F48"));
            kit.Use("paint").Tint("F2C14E").Ring(V(4.2f, 0.25f, 2.8f), 1.18f, 0.06f, default, 26, 6).Ring(V(4.2f, 0.8f, 2.8f), 1.26f, 0.06f, default, 26, 6);
            kit.Use("water#4FB7E0").Drum(V(4.2f, 0.7f, 2.8f), 1.08f, 0.1f, 20, 0.01f);
            for (int i = 0; i < 7; i++) kit.Use("bubble").Ball(V(4.2f + Mathf.Cos(i * 2.4f) * 0.62f, 0.92f, 2.8f + Mathf.Sin(i * 2.4f) * 0.62f), 0.18f + 0.07f * (i % 3), 10, 7);
        });

        static GameObject HatcheryHouse() => MushroomHouse("House Hatchery", "4FA35A", 1.04f, 23, kit =>
        {
            // 갓 위의 둥지에서 껍질을 쓰고 나오는 새끼 달팽이
            var nest = new System.Random(5);
            kit.Use("wood");
            for (int i = 0; i < 46; i++)
            {
                float a = i * 137.5f, r = 2.35f + 0.55f * (float)nest.NextDouble(), tilt = (float)nest.NextDouble() * 24f - 12f;
                Vector3 c = Quaternion.Euler(0, a, 0) * V(0, 6.75f + (i % 5) * 0.17f, r), d = Quaternion.Euler(tilt, a + 90f + (float)nest.NextDouble() * 26f - 13f, 0) * Vector3.forward * 1.15f;
                kit.Tint(i % 3 == 0 ? "D9B46A" : i % 3 == 1 ? "B98A45" : "E6C987").Rod(c - d, c + d, 0.13f, 0.1f, 6);
            }
            const float R = 2f;
            Vector3 Shell(float u, float b) { float w = Mathf.Sin(b) * R * (1f + 0.14f * Mathf.Cos(b)); return V(Mathf.Cos(u * Mathf.PI * 2f) * w, 6.9f + (1f - Mathf.Cos(b)) * R * 1.28f, Mathf.Sin(u * Mathf.PI * 2f) * w); }
            float Zig(float u) => 1.72f + 0.16f * (Mathf.Abs(Mathf.Repeat(u * 9f, 1f) - 0.5f) * 4f - 1f);
            Color pale = Kit.Hex("FFF6E0"), dot = Kit.Hex("7CC46A");
            kit.Use("paint"); kit.Surface(72, 12, (u, v) => Shell(u, v * Zig(u)), (u, v) => pale, true, false, 0);
            kit.Surface(72, 6, (u, v) => { var p = Shell(u, Mathf.Lerp(1f, Zig(u), v)); return V(p.x * 0.95f, p.y, p.z * 0.95f); }, (u, v) => pale * 0.86f, true, false, -1);
            foreach (var (u, b) in new[] { (0.21f, 1.1f), (0.33f, 1.35f), (0.13f, 1.4f), (0.46f, 1.05f), (0.02f, 1.2f), (0.62f, 1.3f), (0.78f, 1.1f), (0.9f, 1.38f) }) { Vector3 p = Shell(u, b), n = (p - V(0, 9.4f, 0)).normalized; kit.Tint("7CC46A").Ball(p, V(0.34f, 0.07f, 0.34f), Quaternion.FromToRotation(Vector3.up, n).eulerAngles, 12, 6); }
            // 새끼
            kit.Tint("FFD9A0").Ball(V(0, 9.9f, 0.15f), V(1.35f, 1.35f, 1.3f), default, 22, 14);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Tint("FFD9A0").Tube(new[] { V(0.5f * s, 10.9f, 0.6f), V(0.8f * s, 11.9f, 0.85f), V(0.95f * s, 12.5f, 1f) }, q => 0.17f, 9).Tint("FFFFFF").Ball(V(0.97f * s, 12.7f, 1.05f), 0.42f, 14, 9).Tint("2F2633").Ball(V(0.95f * s, 12.7f, 1.36f), V(0.23f, 0.26f, 0.14f), default, 12, 8).Tint("FFFFFF").Ball(V(0.88f * s, 12.82f, 1.48f), 0.07f, 7, 5);
                kit.Tint("F59AA6").Ball(V(0.75f * s, 9.85f, 1.2f), V(0.24f, 0.15f, 0.1f), V(0, 32f * s, 0), 10, 6);
            }
            kit.Tint("8A3F46").Tube(Enumerable.Range(0, 9).Select(i => { float a = Mathf.PI * i / 8f; return V(Mathf.Cos(a) * 0.3f, 10.05f - Mathf.Sin(a) * 0.24f, 1.46f); }).ToArray(), q => 0.06f, 6);
            kit.Within(V(-0.1f, 10.75f, -0.35f), V(-14f, 0, 9f), Vector3.one, () => { kit.Use("paint").Surface(54, 9, (u, v) => { float b = Mathf.Lerp(1.15f + 0.12f * (Mathf.Abs(Mathf.Repeat(u * 9f, 1f) - 0.5f) * 4f - 1f), 0f, v); return V(Mathf.Cos(u * Mathf.PI * 2f) * Mathf.Sin(b) * 1.45f, (Mathf.Cos(b) - 0.42f) * 1.9f, Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Sin(b) * 1.45f); }, (u, v) => pale, true, false, 0); kit.Tint("7CC46A").Ball(V(0.6f, 0.72f, 0.72f), V(0.26f, 0.06f, 0.26f), V(40f, 40f, 0), 10, 6).Ball(V(-0.7f, 0.66f, 0.5f), V(0.22f, 0.06f, 0.22f), V(30f, -50f, 0), 10, 6); });
            // 알을 데우는 등과 둘레의 알
            Egg(kit, V(-4.4f, 0, 2.2f), 1.7f, "FFF4DF", "FF9DB6", true, 1); Egg(kit, V(-5.5f, 0, 0.2f), 1.35f, "E9F6FF", "6FB7EE", true, 2); Egg(kit, V(4.7f, 0, 1.8f), 1.7f, "FFF7D6", "F2A93C", true, 3);
            foreach (var (x, z, s) in new[] { (-4.4f, 2.2f, -1f), (4.7f, 1.8f, 1f) })
            {
                kit.Use("wood").Tint("6E472D").Tube(new[] { V(x + 1.5f * s, -0.4f, z - 0.8f), V(x + 1.6f * s, 2.8f, z - 0.8f), V(x + 0.9f * s, 3.7f, z - 0.3f), V(x, 3.6f, z) }, q => 0.1f, 8);
                kit.Use("paint").Tint("E8603C").Lathe(V(x, 3f, z), 18, new[] { Kit.P(0.78f, 0), Kit.P(0.7f, 0.12f), Kit.P(0.3f, 0.58f), Kit.P(0, 0.64f) });
                kit.Use("bright#FFB24A").Ball(V(x, 3.02f, z), V(0.56f, 0.22f, 0.56f), default, 14, 8);
            }
        });

        // ---------- 조개 도시 ----------

        static GameObject ShellChief() => ShellHouse("Shell Chief", "B48CF0", "EFE4FF", 5.7f, 12.6f, 1, kit =>
        {
            Crown(kit, V(0, 8.6f, 0), 2.35f, 2.3f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("C9B27A").Rod(V(3.7f * s, 0, 6.4f), V(3.7f * s, 5.2f, 6.4f), 0.13f, 0.1f, 8);
                kit.Use("paint").Tint("FFE08A").Ball(V(3.7f * s, 5.4f, 6.4f), 0.24f, 12, 8);
                Banner(kit, V(3.7f * s, 5f, 6.56f), 0f, 1.5f, 3.4f, "7E57C2", "FFE08A");
            }
            Carpet(kit, 6.2f, 9.6f, 2.3f, 0.16f, "7E57C2");
        }, p => Lamp(p, V(0, 3f, 7.4f), Big.Hex("FFD27A"), 12f, 6f));

        static GameObject ShellBreath() => ShellHouse("Shell Breath", "FFA676", "FFE6D2", 4.3f, 6.4f, 2, kit =>
        {
            // 큰 잠수 투구가 지붕이다
            kit.Within(V(0, 5.1f, 0), 0f, () =>
            {
                kit.Use("paint").Lathe(V(0, -0.5f, 0), 36, new[] { Kit.P(0, 0), Kit.P(2.9f, 0), Kit.P(3.05f, 0.22f), Kit.P(2.8f, 0.5f), Kit.P(2.3f, 0.75f), Kit.P(2.2f, 1.1f), Kit.P(0, 1.1f) }, (u, v) => Kit.Hex(v < 0.5f ? "C9783A" : "A85E2C"));
                for (int i = 0; i < 14; i++) kit.Tint("F2C14E").Ball(Quaternion.Euler(0, i * 360f / 14f, 0) * V(0, -0.05f, 2.75f), 0.17f, 9, 6);
                kit.Tint("D98A46").Ball(V(0, 2.6f, 0), V(2.55f, 2.6f, 2.55f), default, 34, 22);
                foreach (var (yaw, r) in new[] { (0f, 1.35f), (82f, 0.92f), (-82f, 0.92f) })
                    kit.Within(V(0, 2.7f, 0), yaw, () =>
                    {
                        float z = Mathf.Sqrt(2.55f * 2.55f - r * r) - 0.1f;
                        kit.Use("paint").Tint("A85E2C").Lathe(V(0, 0, z), 30, new[] { Kit.P(r * 0.8f, 0), Kit.P(r * 1.18f, 0), Kit.P(r * 1.2f, 0.42f), Kit.P(r * 0.98f, 0.5f), Kit.P(r * 0.9f, 0.3f), Kit.P(r * 0.8f, 0) }, null, V(90, 0, 0));
                        kit.Use("glow#8FE0FF").Extrude(V(0, 0, z + 0.05f), Kit.Disc(r * 0.94f, 28), 0.2f, default, 0.03f);
                        kit.Use("paint").Tint("F2C14E"); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; kit.Ball(V(Mathf.Cos(a) * r * 1.09f, Mathf.Sin(a) * r * 1.09f, z + 0.46f), 0.12f, 8, 6); }
                        kit.Tint("A85E2C").Box(V(0, 0, z + 0.42f), V(0.1f, r * 1.8f, 0.08f), default, 0.02f).Box(V(0, 0, z + 0.42f), V(r * 1.8f, 0.1f, 0.08f), default, 0.02f);
                    });
                kit.Use("paint").Tint("A85E2C").Drum(V(0, 5f, 0), 0.62f, 0.5f, 18, 0.06f).Tint("F2C14E").Ring(V(0, 5.5f, 0), 0.5f, 0.12f, default, 18, 7);
            });
            // 투구에서 산소통으로 내려오는 호스
            kit.Use("paint").Tube(new[] { V(-1.6f, 9.2f, -1.4f), V(-4f, 9.4f, -0.6f), V(-5.4f, 6.4f, 1.4f), V(-4.7f, 3.6f, 3.4f) }, q => 0.27f, 10, (u, v) => Kit.Hex(Mathf.FloorToInt(v * 30f) % 2 == 0 ? "3E5C74" : "5B7F9C"));
            for (int i = 0; i < 2; i++)
            {
                float x = -4.7f + i * 1.45f, z = 3.6f + i * 0.9f;
                kit.Tint(i == 0 ? "F2B731" : "E8603C").Lathe(V(x, -0.2f, z), 20, new[] { Kit.P(0, 0), Kit.P(0.62f, 0), Kit.P(0.66f, 0.2f), Kit.P(0.66f, 2.6f), Kit.P(0.5f, 3f), Kit.P(0.2f, 3.2f), Kit.P(0.2f, 3.5f), Kit.P(0, 3.5f) });
                kit.Tint("FFF6E2").Ring(V(x, 0.7f, z), 0.67f, 0.07f, default, 20, 6).Ring(V(x, 2f, z), 0.67f, 0.07f, default, 20, 6).Tint("5B6670").Ring(V(x, 3.4f, z), 0.3f, 0.07f, default, 14, 6);
            }
            foreach (var (x, y, z, r) in new[] { (3.9f, 1.1f, 3.9f, 0.95f), (4.8f, 2.7f, 3f, 0.6f), (3.6f, 3.4f, 4.2f, 0.42f), (4.3f, 4.4f, 3.4f, 0.3f) }) kit.Use("bubble").Ball(V(x, y, z), r, 20, 13);
        }, p => { Lamp(p, V(0, 8f, 4f), Big.Hex("8FE0FF"), 12f, 6f); Ambient(p, V(0, 11.2f, 0), V(0.6f, 0.2f, 0.6f), Color.white, 5f, 0.55f, V(0.1f, 1.6f, 0f), Big.Glow("BubbleDot", 5, 1.2f, Kit.Hex("D8F6FF"), 0.8f), 4f); });

        static GameObject ShellPearl() => ShellHouse("Shell Pearl", "FFC95E", "FFF5D8", 4.3f, 6.2f, 3, kit =>
        {
            // 지붕 위에서 큰 진주를 물고 있는 조개
            Clam(kit, V(0, 3.9f, 0.4f), 1.95f, 52f, "E0A02E", "FFF0C2");
            kit.Use("paint").Tint("F27AA6").Ball(V(0, 5.5f, 0.5f), V(2.5f, 0.42f, 1.9f), default, 20, 9);
            kit.Use("glow#FFF3F6").Ball(V(0, 6.9f, 0.5f), 1.6f, 28, 18);
            kit.Use("paint").Tint("FFFFFF").Ball(V(0.6f, 7.65f, 1.72f), V(0.3f, 0.22f, 0.1f), V(-28, 24, 0), 10, 7);
            // 문 앞까지 늘어뜨린 진주 목걸이
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("stone").Tint("D9CDB4").Drum(V(3.4f * s, -0.4f, 5.6f), 0.6f, 1.2f, 16, 0.06f, 0.42f);
                kit.Use("glow#FFF3F6").Ball(V(3.4f * s, 1.3f, 5.6f), 0.6f, 18, 12);
                Vector3 a = V(2.9f * s, 5.6f, 2.6f), b = V(3.4f * s, 2f, 5.6f);
                for (int i = 0; i <= 15; i++) { float q = i / 15f; kit.Use("paint").Tint(i % 3 == 0 ? "FFD9E6" : "FFFDF6").Ball(Vector3.Lerp(a, b, q) + V(0, -Mathf.Sin(q * Mathf.PI) * 1.1f, 0), 0.17f, 10, 7); }
            }
        }, p => Lamp(p, V(0, 8f, 3.6f), Big.Hex("FFE9F2"), 13f, 6f));

        static GameObject ShellRest() => ShellHouse("Shell Rest", "FF8CA8", "FFE2E9", 4.1f, 5.6f, 5, kit =>
        {
            // 조개 침대에서 자는 달팽이
            Clam(kit, V(0, 3.5f, -0.6f), 2.15f, 84f, "E0587C", "FFE2E9");
            kit.Use("paint").Tint("FFFDF4").Ball(V(0, 5f, 0.1f), V(3.4f, 0.62f, 2.3f), default, 24, 10);
            Pillow(kit, V(2.3f, 5.6f, 0.3f), V(1.8f, 0.9f, 2.4f));
            Quilt(kit, 5, 4, (u, v) => { float x = Mathf.Lerp(-3.5f, -0.9f, u), z = Mathf.Lerp(-1.9f, 2.4f, v); return V(x, 5.72f + 0.45f * Mathf.Exp(-(z - 0.2f) * (z - 0.2f) * 0.9f) * Mathf.InverseLerp(-3.6f, -1.4f, x) - 0.34f * Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 4f), z); }, "9FE3D2", "FFF4DC", "FFB9C9", "BFA8F0");
            SleepySnail(kit, V(-0.45f, 5.35f, 0.2f), 90f, 1.4f, "6FD6B6", "FFFDF4", "F9DDB6", "E0587C");
        }, p => Lamp(p, V(0, 7f, 4f), Big.Hex("FFC9D6"), 11f, 5f));

        // ---------- 등불마을 ----------

        // 집 전체가 커다란 등불이다
        static GameObject StiltLantern() => StiltHouse("Stilt Lantern Shop", "7F9F48", 3, kit =>
        {
            string[] glow = { "FFC03A", "FF9A4A", "9FE07A", "C99BFF" };
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("wood").Tint("5E3C26").Tube(new[] { V(4f * s, 0, 3.6f), V(4f * s, 3.4f, 3.7f), V(3.2f * s, 4.1f, 3.9f) }, q => 0.11f, 8);
                for (int i = 0; i < 2; i++) PaperLamp(kit, V((3.2f - i * 0.2f) * s, 3.4f - i * 1.35f, 3.95f), glow[(i + (s > 0 ? 2 : 0)) % 4], "5E3C26", 0.3f);
                kit.Use("paint").Tint("3E2A1E").Rod(V(3.2f * s, 4.05f, 3.9f), V(3.05f * s, 2f, 3.95f), 0.025f, 0.025f, 5);
            }
        }, kit =>
        {
            kit.Use("wood").Tint("5E3C26").Box(V(0, 3.42f, 0), V(7.6f, 0.34f, 6.6f), default, 0.08f);
            // 살이 층층이 든 커다란 종이 몸을 나무 살 여덟 개가 감싼다
            var heart = V(0, 5.9f, 0);
            PaperBody(kit, heart, 3f, 2.15f, "FFB83E", 9, 64, 6);
            for (int i = 0; i < 8; i++)
            {
                var o = Quaternion.Euler(0, i * 45f + 22.5f, 0);
                kit.Use("paint").Tint("4A2F22").Tube(Enumerable.Range(0, 25).Select(k => { var p = PaperLine(k / 24f, 3f, 2.15f, 1, 0f); return heart + o * V(0, p.y, p.x + 0.05f); }).ToArray(), q => 0.085f, 12);
                kit.Tint("E9B949").Ball(heart + o * V(0, 0, 3.32f), V(0.17f, 0.17f, 0.1f), V(0, i * 45f + 22.5f, 0), 20, 12);
            }
            foreach (int s in new[] { -1, 1 }) kit.Within(heart + V(0, 0, 3.3f * s), s > 0 ? 0f : 180f, () => kit.Use("paint").Tint("8E3A22").Tube(Enumerable.Range(0, 49).Select(i => { float q = i / 48f, a = q * Mathf.PI * 4.8f; return V(Mathf.Cos(a) * q * 0.86f, Mathf.Sin(a) * q * 0.86f, -0.16f * q * q); }).ToArray(), q => 0.05f + 0.03f * q, 10));
            kit.Use("paint").Tint("E9B949").Ring(heart, 3.27f, 0.055f, default, 64, 8);
            kit.Tint("4A2F22");
            kit.Drum(V(0, 3.55f, 0), 2.6f, 0.42f, 32, 0.08f);
            kit.Tint("6B4430").Lathe(V(0, 7.95f, 0), 36, new[] { Kit.P(0, 0), Kit.P(3.5f, -0.1f), Kit.P(3.7f, 0.1f), Kit.P(2.6f, 0.75f), Kit.P(1.2f, 1.5f), Kit.P(0.55f, 2.1f), Kit.P(0, 2.2f) });
            kit.Tint("F2C14E").Ring(V(0, 10.9f, 0), 0.75f, 0.16f, V(90, 0, 0), 26, 8).Drum(V(0, 9.95f, 0), 0.42f, 0.3f, 16, 0.05f);
            // 처마에 줄줄이 매단 작은 등불
            string[] tones = { "FF8A5A", "9FE07A", "FFD35C", "C99BFF", "7CD6F0" };
            for (int i = 0; i < 10; i++) { var o = Quaternion.Euler(0, i * 36f, 0) * V(0, 7.95f, 3.45f); kit.Use("paint").Tint("3E2A1E").Rod(o, o + V(0, -0.5f, 0), 0.025f, 0.025f, 5); PaperLamp(kit, o + V(0, -0.85f, 0), tones[i % 5], "4A2F22", 0.25f); }
        }, p => Lamp(p, V(0, 6f, 4.4f), Big.Hex("FFB43A"), 22f, 9f));

        // 이파리 지붕 위에 초록 약이 끓는 큰 물약병
        static GameObject StiltHerb() => StiltHouse("Stilt Herb House", "6E9A45", 5, kit =>
        {
            kit.Use("wood").Tint("7A5238").Rod(V(2.2f, 2.3f, 3.35f), V(4.2f, 2.3f, 3.35f), 0.05f, 0.05f, 7).Rod(V(4.1f, 0, 3.35f), V(4.1f, 2.4f, 3.35f), 0.07f, 0.06f, 7);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 6; k++) kit.Use("paint").Tint(new[] { "7FA24A", "A98BC9", "E8A33C", "7FA24A" }[i]).Ball(V(2.4f + i * 0.5f + (k % 2 - 0.5f) * 0.12f, 2.15f - k * 0.14f, 3.35f), V(0.15f - k * 0.014f, 0.12f, 0.12f), default, 8, 5);
            // 절구와 공이
            kit.Use("stone").Tint("9AA09A").Lathe(V(-3.2f, 0, 3f), 22, new[] { Kit.P(0, 0), Kit.P(0.55f, 0), Kit.P(0.46f, 0.28f), Kit.P(0.82f, 0.95f), Kit.P(0.7f, 1f), Kit.P(0.42f, 0.55f), Kit.P(0, 0.5f) });
            kit.Use("paint").Tint("6FC04A").Ball(V(-3.2f, 0.72f, 3f), V(0.56f, 0.2f, 0.56f), default, 14, 7);
            kit.Use("wood").Tint("C79A68").Rod(V(-3.35f, 0.7f, 3f), V(-2.5f, 2f, 2.7f), 0.15f, 0.12f, 9);
        }, kit =>
        {
            HipRoof(kit, 3.34f, new Vector2(8.4f, 7.4f), new Vector2(3f, 2.4f), 2.2f, "6E9A45", 5, 0.78f, "wood", "4C6E30");
            // 처마를 덮은 큰 잎과 꽃
            var random = new System.Random(8);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 360f / 26f, r = 3.9f / Mathf.Max(Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad)) * 0.93f, Mathf.Abs(Mathf.Cos(a * Mathf.Deg2Rad)) * 1.05f);
                kit.Within(Quaternion.Euler(0, a, 0) * V(0, 3.62f + (i % 3) * 0.1f, r - 0.6f), V(28f + (float)random.NextDouble() * 20f, a, 0), Vector3.one * (0.85f + 0.3f * (float)random.NextDouble()), () =>
                {
                    Color low = Kit.Hex("4C8439"), high = Kit.Hex(i % 2 == 0 ? "8CC454" : "6FAE48");
                    Both(kit.Use("paint"), 6, 6, (u, v) => V((u - 0.5f) * 1.25f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 1f, v)), 0.16f * Mathf.Sin(v * 3f) - Mathf.Abs(u - 0.5f) * 0.3f, v * 1.7f), (u, v) => Color.Lerp(low, high, v));
                });
                if (i % 5 == 2) { var o = Quaternion.Euler(0, a, 0) * V(0, 3.95f, r - 0.4f); for (int k = 0; k < 5; k++) kit.Use("paint").Tint(i % 2 == 0 ? "F5A3C4" : "FFF1B8").Ball(o + Quaternion.Euler(0, k * 72f, 0) * V(0, 0, 0.24f), V(0.2f, 0.09f, 0.2f), default, 9, 5); kit.Tint("F2B731").Ball(o + V(0, 0.08f, 0), 0.13f, 9, 6); }
            }
            // 물약병
            kit.Within(V(0, 5.5f, 0), 0f, () =>
            {
                kit.Use("wood").Tint("7A5238").Ring(V(0, 0.2f, 0), 1.3f, 0.24f, default, 28, 8);
                kit.Use("glow#6FD860").Lathe(V(0, 0.15f, 0), 34, new[] { Kit.P(0, 0), Kit.P(1.2f, 0.08f), Kit.P(1.95f, 0.8f), Kit.P(2.15f, 1.6f), Kit.P(2.06f, 2.2f), Kit.P(0, 2.2f) });
                kit.Use("paint").Lathe(V(0, 2.3f, 0), 34, new[] { Kit.P(2.04f, 0), Kit.P(1.86f, 0.5f), Kit.P(1.3f, 1.1f), Kit.P(0.76f, 1.5f), Kit.P(0.68f, 2.6f), Kit.P(0.86f, 2.7f), Kit.P(0.86f, 2.95f), Kit.P(0, 2.95f) }, (u, v) => Color.Lerp(Kit.Hex("BFE8C8"), Kit.Hex("F2FFF4"), Mathf.Pow(0.5f + 0.5f * Mathf.Sin(u * 12.5f + 0.6f), 4f)));
                kit.Tint("F6FFF6").Ball(V(-0.95f, 1.75f, 1.86f), V(0.14f, 0.62f, 0.09f), V(0, -27f, 10f), 10, 7);
                kit.Use("paint").Tint("FFF6E2").Ring(V(0, 5.15f, 0), 0.8f, 0.13f, default, 24, 8).Tint("B98A5E").Drum(V(0, 4.9f, 0), 0.62f, 1.05f, 18, 0.1f, 0.72f);
                for (int i = 0; i < 7; i++) kit.Use("glow#C8FF9A").Ball(V(Mathf.Cos(i * 2.4f) * 1.1f, 1.6f + i * 0.13f, Mathf.Sin(i * 2.4f) * 1.1f), 0.2f + 0.06f * (i % 3), 10, 7);
                // 병에 붙은 이파리 무늬
                kit.Within(V(0, 1.5f, 2.22f), V(-4f, 0, 0), Vector3.one, () => { kit.Use("paint").Tint("FFF6E2").Extrude(V(0, 0, 0), Kit.Disc(0.95f, 26), 0.09f, default, 0.02f).Tint("4C8439").Extrude(V(0, 0, 0.08f), Enumerable.Range(0, 20).Select(i => { float q = i / 20f * Mathf.PI * 2f; return new Vector2(Mathf.Sin(q) * 0.36f * (1f + 0.25f * Mathf.Cos(q)), -Mathf.Cos(q) * 0.62f); }).ToArray(), 0.05f, V(0, 0, -24f), 0.01f); });
            });
        }, p => { Lamp(p, V(0, 7.4f, 3.6f), Big.Hex("8CF07A"), 14f, 6f); Smoke(p, V(0, 11.6f, 0), 1.6f, Kit.Hex("A8E88A").Alpha(0.55f), 2.2f, 1.1f, V(0.5f, 0.2f, 0.5f), 4f); });

        static GameObject StiltChief() => StiltHouse("Stilt Chief House", "7355A8", 7, kit =>
        {
            kit.Within(V(0, 0, -0.75f), 0f, () => Crown(kit, V(0, 6.1f, 0), 1.95f, 2f));
            Banner(kit, V(0.05f, 3.1f, 1.92f), 0f, 1.05f, 2.6f, "7355A8", "FFC24A");
            Banner(kit, V(2.6f, 3.1f, 1.92f), 0f, 0.9f, 2.6f, "7355A8", "FFC24A");
            kit.Within(V(-1.35f, 0, 0), 0f, () => Carpet(kit, 1.8f, 4f, 1.6f, 0.04f, "7355A8"));
            foreach (int s in new[] { -1, 1 }) { kit.Use("wood").Tint("8D6244").Rod(V(3.95f * s, 0, 3.55f), V(3.95f * s, 5f, 3.55f), 0.11f, 0.08f, 8); Banner(kit, V(3.95f * s, 4.8f, 3.7f), 0f, 1.2f, 2.4f, "FFC24A", "7355A8"); }
        });

        // 지붕이 침대다
        static GameObject StiltInn() => StiltHouse("Stilt Inn", "7F9F48", 9, null, kit =>
        {
            kit.Use("wood").Tint("7A5238").Box(V(0, 3.5f, 0), V(8.8f, 0.42f, 7f), default, 0.1f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float x in new[] { -4.2f, 4.2f }) { float top = x > 0 ? 7.2f : 5.4f; kit.Use("wood").Tint("6B4A32").Rod(V(x, 3.3f, 3.3f * s), V(x, top, 3.3f * s), 0.24f, 0.2f, 12); kit.Use("paint").Tint("F2C14E").Ball(V(x, top + 0.2f, 3.3f * s), 0.36f, 14, 9); }
            }
            // 머리판과 발판
            kit.Use("wood").Tint("9A6F48").Box(V(4.2f, 5f, 0), V(0.26f, 2.9f, 6.2f), default, 0.06f).Tint("8D6244").Ring(V(4.2f, 6.1f, 0), 1.6f, 0.2f, V(0, 0, 90), 28, 8).Tint("9A6F48").Box(V(-4.2f, 4.5f, 0), V(0.26f, 1.3f, 6.2f), default, 0.06f);
            kit.Use("paint").Tint("FFF9EA").Box(V(0, 4.1f, 0), V(8f, 0.95f, 6.4f), default, 0.3f);
            Pillow(kit, V(2.75f, 4.85f, 0), V(2f, 0.95f, 3.8f));
            Quilt(kit, 6, 9, (u, v) =>
            {
                float x = Mathf.Lerp(-4f, -0.7f, u), k = (v - 0.5f) * 2f, z = Mathf.Clamp(k * 4.1f, -3.3f, 3.3f), over = Mathf.Max(0f, Mathf.Abs(k) * 4.1f - 3.3f);
                return V(x, 4.62f - over * 1.6f + 0.62f * Mathf.Exp(-z * z * 0.5f) * Mathf.InverseLerp(-4f, -1.6f, x), z + Mathf.Sign(k) * over * 0.12f);
            }, "E8A33C", "FFF4DC", "B24A72", "7FB8D8");
            SleepySnail(kit, V(-0.7f, 4.45f, 0), 90f, 1.62f, "B24A72", "FFE29A", "F6D9A8", "4F7FB8");
        }, p => Lamp(p, V(0, 6.4f, 4.4f), Big.Hex("FFC9A0"), 12f, 5f));

        // 뒤집은 배가 지붕이다
        static GameObject StiltBoatman() => StiltHouse("Stilt Boatman", "3F8A84", 13, kit =>
        {
            // 문 위에 엇갈린 노와 난간의 구명환, 닻
            foreach (int s in new[] { -1, 1 })
                kit.Within(V(1.4f * s, 0, 3.95f), V(0, 0, 13f * s), Vector3.one, () => { kit.Use("wood").Tint("D9B380").Rod(V(2.4f * s, -0.3f, 0.12f * s), V(2.4f * s, 5.2f, 0.12f * s), 0.09f, 0.08f, 8).Box(V(2.4f * s, 5.9f, 0.12f * s), V(0.62f, 1.7f, 0.1f), default, 0.04f); kit.Use("paint").Tint("E8603C").Box(V(2.4f * s, 6.35f, 0.12f * s), V(0.64f, 0.5f, 0.12f), default, 0.03f); });
            kit.Within(V(3.1f, 0.6f, 3.95f), 0f, () => { kit.Use("paint").Tint("E8603C").Ring(V(0, 0, 0), 0.52f, 0.16f, V(90, 0, 0), 22, 8).Tint("FFF4DC"); foreach (float a in new[] { 0f, 90f, 180f, 270f }) kit.Box(Quaternion.Euler(0, 0, a) * V(0.52f, 0, 0), V(0.35f, 0.25f, 0.35f), V(0, 0, a), 0.05f); });
            kit.Within(V(-3.2f, 0.1f, 4.1f), V(0, 0, 8f), Vector3.one, () =>
            {
                kit.Use("paint").Tint("4A5560").Rod(V(0, 0, 0), V(0, 2.1f, 0), 0.12f, 0.1f, 9).Rod(V(-0.55f, 1.7f, 0), V(0.55f, 1.7f, 0), 0.08f, 0.08f, 8).Ring(V(0, 2.35f, 0), 0.24f, 0.07f, V(90, 0, 0), 16, 6);
                kit.Tube(Enumerable.Range(0, 13).Select(i => { float a = Mathf.Lerp(200f, 340f, i / 12f) * Mathf.Deg2Rad; return V(Mathf.Cos(a) * 0.95f, 0.95f + Mathf.Sin(a) * 0.95f, 0); }).ToArray(), q => 0.11f, 9);
                foreach (int s in new[] { -1, 1 }) kit.Spire(V(0.9f * s, 0.55f, 0), 0.2f, 0.5f, 6, 3, "4A5560", "5E6B78", 0f, V(0, 0, -24f * s));
            });
        }, kit =>
        {
            HullRoof(kit, 3.3f, 6.1f, 4.5f, 3.9f);
            // 용골 위 작은 등대 등
            kit.Use("paint").Tint("FFF4DC").Drum(V(0, 7f, 0), 0.75f, 1.2f, 20, 0.06f, 0.6f).Tint("E8603C").Ring(V(0, 7.6f, 0), 0.69f, 0.12f, default, 20, 7);
            kit.Use("bright#FFD35C").Drum(V(0, 8.2f, 0), 0.46f, 0.7f, 16, 0.05f);
            kit.Use("paint").Tint("E8603C").Lathe(V(0, 8.9f, 0), 20, new[] { Kit.P(0.8f, 0), Kit.P(0.7f, 0.1f), Kit.P(0.25f, 0.6f), Kit.P(0, 0.75f) });
        }, p => Lamp(p, V(0, 8.6f, 1.4f), Big.Hex("FFD35C"), 14f, 5f));

        static void HullRoof(Kit kit, float y, float L, float B, float H)
        {
            Vector3 Hull(float u, float v, float k)
            {
                float s = v * 2f - 1f, w = B * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(s), 2.6f)), 0.62f) + 0.05f, a = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, u);
                return V(s * L * (1f + 0.07f * (1f - Mathf.Cos(a))), y + (H * Kit.Pow(Mathf.Cos(a), 0.72f) * (1f - 0.5f * Mathf.Pow(Mathf.Abs(s), 3f)) - 0.3f * H * Mathf.Pow(Mathf.Abs(s), 2.4f)) * k, Mathf.Sin(a) * w * k);
            }
            kit.Use("wood").Surface(28, 40, (u, v) => Hull(u, v, 1f), (u, v) => { float side = Mathf.Abs(u - 0.5f) * 2f; return Kit.Hex(side > 0.86f ? "FFF4DC" : side > 0.72f ? "E8603C" : "2F7A86") * (Mathf.RoundToInt(u * 28f) % 2 == 0 ? 1f : 0.88f); }, false, false, 1);
            kit.Tint("5E4630").Surface(16, 24, (u, v) => Hull(u, v, 0.95f), null, false, false, -1);
            foreach (int e in new[] { 0, 1 }) kit.Tint("7A5238").Tube(Enumerable.Range(0, 31).Select(i => Hull(e, i / 30f, 1f)).ToArray(), q => 0.046f * H, 8);
            kit.Tint("7A5238").Tube(Enumerable.Range(0, 31).Select(i => Hull(0.5f, i / 30f, 1.01f)).ToArray(), q => 0.051f * H, 8);
        }

        // ---------- 노점과 탈것 ----------

        // 조개 시장: 물건과 진주를 견주는 큰 저울
        static GameObject MarketScale() => Kit.Model("Sea Market Scale", kit =>
        {
            kit.Use("stone").Tint("CFDCE8").Drum(V(0, -0.3f, -1.5f), 0.85f, 0.7f, 20, 0.08f);
            kit.Use("paint").Tint("F2B731").Rod(V(0, 0.2f, -1.5f), V(0, 6f, -1.5f), 0.2f, 0.15f, 12).Ball(V(0, 6.25f, -1.5f), 0.34f, 14, 9).Ring(V(0, 0.7f, -1.5f), 0.3f, 0.1f, default, 16, 7);
            const float tilt = 7f;
            kit.Within(V(0, 5.75f, -1.5f), V(0, 0, tilt), Vector3.one, () => kit.Use("paint").Tint("F7C545").Rod(V(-3f, 0, 0), V(3f, 0, 0), 0.13f, 0.13f, 10).Ball(Vector3.zero, 0.3f, 14, 9));
            foreach (int s in new[] { -1, 1 })
            {
                var top = V(3f * s * Mathf.Cos(tilt * Mathf.Deg2Rad), 5.75f + 3f * s * Mathf.Sin(tilt * Mathf.Deg2Rad), -1.5f);
                var pan = top + V(0, -2.5f, 0);
                kit.Use("paint").Tint("D9A83A").Ball(top, 0.2f, 10, 7);
                for (int i = 0; i < 3; i++) kit.Rod(top, pan + Quaternion.Euler(0, i * 120f + 30f, 0) * V(0, 0.24f, 1.05f), 0.03f, 0.03f, 5);
                kit.Tint("F2B731").Lathe(pan, 28, new[] { Kit.P(0, 0), Kit.P(0.6f, 0.02f), Kit.P(1.08f, 0.24f), Kit.P(1.14f, 0.32f), Kit.P(1f, 0.28f), Kit.P(0, 0.1f) });
                if (s < 0) for (int i = 0; i < 7; i++) kit.Use(i == 6 ? "glow#FFF3F6" : "paint").Tint(i % 2 == 0 ? "FFE4EC" : "FFFDF6").Ball(pan + (i == 6 ? V(0, 0.95f, 0) : Quaternion.Euler(0, i * 60f, 0) * V(0, 0.42f, 0.55f)), i == 6 ? 0.42f : 0.32f, 14, 9);
                else
                {
                    kit.Use("shell").Conch(pan + V(-0.3f, 0.15f, 0.1f), 0.5f, 1.2f, 3f, "FF9DB6", "FFF1EC", V(0, 0, 18f), 0.3f, 0.85f, 18, 20);
                    kit.Use("paint").Tint("E9CE8E").Ball(pan + V(0.35f, 0.42f, 0.2f), V(0.48f, 0.4f, 0.44f), default, 14, 9).Use("stone").Tint("A79FA8").Ball(pan + V(0.25f, 0.4f, -0.42f), V(0.36f, 0.3f, 0.34f), V(0, 30f, 10f), 9, 6);
                }
            }
        }, true);

        static void Blossom(Kit kit, Vector3 root, Vector3 at, float r, string tone, string deep, string heart)
        {
            kit.Use("paint").Tint("5FAE6A").Tube(new[] { root, Vector3.Lerp(root, at, 0.5f) + V((at.x - root.x) * -0.18f, 0.5f, 0), at }, q => Mathf.Lerp(0.16f, 0.1f, q), 8);
            kit.Within(at, V(52f, Mathf.Atan2(at.x - root.x, 3f) * Mathf.Rad2Deg, 0), Vector3.one * r, () =>
            {
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < 8; i++)
                    {
                        float open = ring == 0 ? 1f : 0.68f;
                        kit.Within(Vector3.zero, i * 45f + ring * 22.5f, () => Both(kit.Use("paint"), 6, 7, (u, v) => V((u - 0.5f) * 0.86f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 0.9f, v)) * open, 0.08f + ring * 0.1f + v * v * (0.34f + ring * 0.3f), v * open), (u, v) => Color.Lerp(Kit.Hex(deep), Kit.Hex(tone), v * 1.3f)));
                    }
                kit.Use("glow#" + heart).Ball(V(0, 0.22f, 0), V(0.26f, 0.2f, 0.26f), default, 14, 8);
            });
        }

        // 산호 꽃집: 조개 꽃병에 꽂은 커다란 꽃다발
        static GameObject FloristBouquet() => Kit.Model("Sea Florist Bouquet", kit =>
        {
            kit.Use("shell").Lathe(V(0, -0.2f, -2f), 36, new[] { Kit.P(0, 0), Kit.P(0.9f, 0), Kit.P(0.7f, 0.4f), Kit.P(1.25f, 1.6f), Kit.P(1.5f, 2.6f), Kit.P(1.34f, 2.62f), Kit.P(0.9f, 2.1f), Kit.P(0, 2f) }, (u, v) => Kit.Hex(Mathf.RoundToInt(u * 36f) % 3 == 0 ? "FFC2D2" : "FFF1F0"));
            Vector3 root = V(0, 2f, -2f);
            Blossom(kit, root, V(0f, 6.9f, -1.5f), 1.7f, "FF86A8", "C93A6A", "FFE08A");
            Blossom(kit, root, V(-2.1f, 5.6f, -1.2f), 1.35f, "FFB35C", "E0662E", "FFF3C2");
            Blossom(kit, root, V(2.1f, 5.7f, -1.2f), 1.35f, "C79BFF", "7E57C2", "FFE08A");
            Blossom(kit, root, V(-1.15f, 4.5f, -0.3f), 0.95f, "FFE4EC", "FF9DB6", "FFD35C");
            Blossom(kit, root, V(1.2f, 4.6f, -0.3f), 0.95f, "9FE3D2", "3FA98A", "FFF3C2");
            Coral(kit, V(-0.7f, 2f, -2.6f), 2.6f, "F0607E", "FFC2CC", 3); Coral(kit, V(0.9f, 2f, -2.6f), 2.4f, "8E6BE0", "DCC9FF", 5);
        }, true);

        // 해류 정류장: 고리 안에서 도는 물살과 사람을 태우는 조개 배
        static GameObject StopSwirl() => Kit.Model("Sea Stop Swirl", kit =>
        {
            for (int arm = 0; arm < 4; arm++)
            {
                kit.Use(arm % 2 == 0 ? "glow#8FE6FF" : "glow#FFFFFF").Tube(Enumerable.Range(0, 25).Select(i => { float q = i / 24f, a = arm * Mathf.PI / 2f + q * 2.6f; return V(Mathf.Cos(a) * (0.35f + q * 2.6f), Mathf.Sin(a) * (0.35f + q * 2.6f), 0.18f - q * 0.1f); }).ToArray(), q => 0.05f + 0.2f * Mathf.Sin(q * Mathf.PI), 8);
                for (int i = 0; i < 3; i++) { float a = arm * Mathf.PI / 2f + 0.7f + i * 0.5f, r = 1.1f + i * 0.7f; kit.Use("bubble").Ball(V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.3f), 0.2f + 0.05f * i, 12, 8); }
            }
        });

        static GameObject StopBoat() => Kit.Model("Sea Stop Boat", kit =>
        {
            Clam(kit, V(0, 0, 0), 0.8f, 74f, "2C8FC0", "DDF6FF");
            kit.Use("paint").Tint("FFF6E2").Ball(V(0, 0.95f, -0.05f), V(1.05f, 0.26f, 0.75f), default, 16, 8);
            foreach (int s in new[] { -1, 1 }) Both(kit.Use("paint"), 6, 6, (u, v) => V((1.35f + v * 1.1f) * s, 0.75f + 0.35f * Mathf.Sin(v * 2.6f), -0.5f + (u - 0.5f) * 0.9f * (1f - 0.6f * v) - v * 0.7f), (u, v) => Color.Lerp(Kit.Hex("F2C14E"), Kit.Hex("FFF1C2"), v));
        }, true);

        // 늪 노점: 큰 버섯 갓이 차양이고, 파는 풀과 버섯이 화분에 자란다
        static GameObject SwampStand() => Kit.Model("Swamp Stand Mushroom", kit =>
        {
            kit.Use("paint").Tube(new[] { V(0, -0.5f, -1.9f), V(0.15f, 1.8f, -1.75f), V(0, 3.9f, -0.5f) }, q => 0.62f - 0.2f * q, 18, (u, v) => Color.Lerp(Kit.Hex("CDB98A"), Kit.Hex("FFF3CF"), v * 1.4f));
            kit.Cap(V(0, 3.75f, -0.1f), 3.5f, 2.5f, "8C5BB8", "FFE9A8", "9FE07A", 13, 0.15f, 6, 0.1f);
            for (int i = 0; i < 9; i++) { var o = Quaternion.Euler(0, i * 40f, 0) * V(0, 3.62f, 3.1f) + V(0, 0, -0.1f); kit.Use("paint").Tint("3E2A1E").Rod(o, o + V(0, -0.4f, 0), 0.02f, 0.02f, 5); PaperLamp(kit, o + V(0, -0.66f, 0), i % 2 == 0 ? "9FE07A" : "FFC03A", "4A2F22", 0.17f); }
            foreach (int s in new[] { -1, 1 })
            {
                kit.Use("stone").Tint("A8694A").Lathe(V(2.7f * s, -0.1f, 0.9f), 18, new[] { Kit.P(0, 0), Kit.P(0.5f, 0), Kit.P(0.7f, 0.8f), Kit.P(0.78f, 0.82f), Kit.P(0.76f, 0.95f), Kit.P(0.6f, 0.9f), Kit.P(0, 0.8f) });
                if (s > 0) for (int i = 0; i < 12; i++) kit.Within(V(2.7f, 0.8f, 0.9f), V(0, i * 137f, 0), Vector3.one, () => Both(kit.Use("paint"), 4, 7, (u, v) => V((u - 0.5f) * 0.42f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, v)), v * (1.5f - v * 0.75f), v * 1.05f), (u, v) => Color.Lerp(Kit.Hex("3F7A3A"), Kit.Hex("9CCB5A"), v)));
                else foreach (var (x, z, h, r) in new[] { (-2.7f, 0.9f, 1.5f, 0.62f), (-3.05f, 1.15f, 0.95f, 0.42f), (-2.35f, 1.15f, 0.75f, 0.36f) }) { kit.Use("paint").Tint("FFF1D6").Rod(V(x, 0.7f, z), V(x, 0.7f + h, z), r * 0.32f, r * 0.24f, 10); kit.Use("lit#FFC33E").Cap(V(x, 0.65f + h, z), r, r * 0.75f, "FFC33E", "FFE9A8", "FF8A36", 5, 0.16f, 3, 0.1f); }
            }
        }, true, p => Lamp(p, V(0, 3.1f, 1.6f), Big.Hex("C8FF9A"), 9f, 4f));

        // 강가 나루: 뱃사공 집처럼 뒤집은 배를 지붕으로 얹은 문
        static GameObject DockGate() => Kit.Model("Swamp Dock Gate", kit =>
        {
            foreach (int s in new[] { -1, 1 }) kit.Use("wood").Tint("7A5238").Rod(V(1.35f * s, -2.4f, 0), V(1.35f * s, 3.2f, 0), 0.16f, 0.13f, 10);
            kit.Tint("8D6244").Beam(V(-1.7f, 3.1f, 0), V(1.7f, 3.1f, 0), 0.2f, 0.22f);
            HullRoof(kit, 3.2f, 2.6f, 1.5f, 1.35f);
            foreach (int s in new[] { -1, 1 }) kit.Within(V(0, 0, 0.24f), V(0, 0, 24f * s), Vector3.one, () => { kit.Use("wood").Tint("D9B380").Rod(V(1.2f * s, 0.4f, 0), V(1.2f * s, 3.4f, 0), 0.06f, 0.05f, 7).Box(V(1.2f * s, 3.9f, 0), V(0.42f, 1.1f, 0.07f), default, 0.03f); });
            kit.Use("paint").Tint("3E2A1E").Rod(V(0, 3f, 0), V(0, 2.75f, 0), 0.03f, 0.03f, 5); PaperLamp(kit, V(0, 2.4f, 0), "FFC03A", "5E3C26", 0.27f);
            kit.Tint("E8603C").Ring(V(-1.35f, 1.2f, 0.22f), 0.4f, 0.12f, V(90, 0, 0), 20, 7);
        }, true, p => Lamp(p, V(0, 2.3f, 0.4f), Big.Hex("FFB43A"), 7f, 4f));
    }
}
