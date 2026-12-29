using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>매끈하게 깎은 모양들: 수정, 바위, 돌기둥, 다듬은 돌, 불꽃. 면이 각지지 않게 모서리를 둥글린다.</summary>
    static class KitShapes
    {
        static float Noise(Vector3 p) => (Mathf.PerlinNoise(p.x + 31.7f, p.y + 7.3f) + Mathf.PerlinNoise(p.y + 11.1f, p.z + 53.9f) + Mathf.PerlinNoise(p.z + 71.3f, p.x + 19.5f)) / 3f;
        public static float Bumps(Vector3 p) => (Noise(p) - 0.5f) + (Noise(p * 2.3f) - 0.5f) * 0.5f + (Noise(p * 5.1f) - 0.5f) * 0.24f;
        static float Bend(float x, float power) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), power);
        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        // 여러 평면으로 깎은 돌의 겉까지 거리. 모서리는 부드럽게 이어진다
        static Func<Vector3, float> Chisel(int seed, int cuts, float least, float soft)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var normals = new Vector3[cuts];
            var offsets = new float[cuts];
            for (int i = 0; i < cuts; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / cuts, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f + R(-0.5f, 0.5f);
                normals[i] = new Vector3(Mathf.Cos(a) * r, y + R(-0.2f, 0.2f), Mathf.Sin(a) * r).normalized;
                offsets[i] = R(least, 1f);
            }
            return d =>
            {
                float sum = 0f;
                for (int i = 0; i < cuts; i++) { float c = Vector3.Dot(d, normals[i]); if (c > 0.05f) sum += Mathf.Exp(-soft * offsets[i] / c); }
                return sum < 1e-12f ? 1.3f : Mathf.Min(1.3f, -Mathf.Log(sum) / soft);
            };
        }

        public static Kit Crystal(this Kit kit, Vector3 at, float radius, float height, string low, string high, int seed, Vector3 euler = default, int sides = 6, float sharp = 0.66f)
        {
            var random = new System.Random(seed * 7 + 3);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Color deep = Kit.Hex(low), light = Kit.Hex(high);
            float turn = R(0f, 60f), start = 0f;
            var angle = Enumerable.Range(0, sides).Select(i => (i + R(-0.2f, 0.2f)) * 360f / sides + turn).ToArray();
            var wide = Enumerable.Range(0, sides).Select(i => radius * R(0.84f, 1.12f)).ToArray();
            var shoulder = Enumerable.Range(0, sides).Select(i => height * Mathf.Clamp(sharp + R(-0.09f, 0.09f), 0.2f, 0.9f)).ToArray();
            var tip = new Vector3(R(-0.3f, 0.3f) * radius, height, R(-0.3f, 0.3f) * radius);
            Vector3 Corner(int i, float level)
            {
                i %= sides;
                float a = angle[i] * Mathf.Deg2Rad, r = wide[i] * (level < 0.3f ? Mathf.Lerp(0.74f, 1f, level / 0.3f) : Mathf.Lerp(1f, 0.93f, (level - 0.3f) / 0.7f));
                return new Vector3(Mathf.Sin(a) * r, level * shoulder[i], Mathf.Cos(a) * r);
            }
            Color Tone(float y, float side) => Shade(Color.Lerp(deep, light, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(y / height * 1.08f - start))), side);
            const float edge = 0.09f;
            return kit.Within(at, euler, Vector3.one, () =>
            {
                for (int i = 0; i < sides; i++)
                {
                    int n = i + 1;
                    float side = 0.8f + 0.34f * Mathf.Abs(Mathf.Sin(i * 2.1f + seed));
                    Vector3 Wall(float x, float v) => Vector3.LerpUnclamped(Corner(i, v), Corner(n, v), x);
                    Vector3 Peak(float x, float v) => Vector3.Lerp(Wall(x, 1f), tip, v * 0.985f);
                    kit.Surface(1, 4, (u, v) => Wall(Mathf.Lerp(edge, 1f - edge, u), v), (u, v) => Tone(v * height * sharp, side), false, false, 1);
                    kit.Surface(1, 3, (u, v) => Peak(Mathf.Lerp(edge, 1f - edge, u), v), (u, v) => Tone(Mathf.Lerp(height * sharp, height, v), side * 1.12f), false, false, 1);
                    // 빛을 받는 모서리
                    Vector3 Rim(float x, float v, bool top)
                    {
                        int back = (i + sides - 1) % sides;
                        Vector3 a = top ? Vector3.Lerp(Vector3.Lerp(Corner(back, 1f), Corner(i, 1f), 1f - edge), tip, v * 0.985f) : Vector3.Lerp(Corner(back, v), Corner(i, v), 1f - edge);
                        Vector3 b = top ? Peak(edge, v) : Wall(edge, v);
                        Vector3 m = top ? Vector3.Lerp(Corner(i, 1f), tip, v * 0.985f) : Corner(i, v);
                        return x < 0.5f ? Vector3.Lerp(a, Vector3.Lerp((a + b) / 2f, m, 0.6f), x * 2f) : Vector3.Lerp(Vector3.Lerp((a + b) / 2f, m, 0.6f), b, x * 2f - 1f);
                    }
                    kit.Surface(2, 4, (u, v) => Rim(u, v, false), (u, v) => Color.Lerp(Tone(v * height * sharp, 1.2f), light, 0.35f), false, false, 1);
                    kit.Surface(2, 3, (u, v) => Rim(u, v, true), (u, v) => Color.Lerp(Tone(height, 1.2f), Color.white, 0.25f), false, false, 1);
                }
            });
        }

        /// <summary>위쪽(+y)을 way로 돌리는 각</summary>
        public static Vector3 Lean(Vector3 way, float spin = 0f) => (Quaternion.FromToRotation(Vector3.up, way.normalized) * Quaternion.Euler(0f, spin, 0f)).eulerAngles;

        public static Kit Rock(this Kit kit, Vector3 at, Vector3 radius, string low, string high, int seed, Vector3 euler = default, float rough = 0.12f, string cap = null, int around = 34, int rows = 20)
        {
            var cut = Chisel(seed, 15, 0.7f, 13f);
            Color deep = Kit.Hex(low), light = Kit.Hex(high), top = cap == null ? light : Kit.Hex(cap);
            var spin = Quaternion.Euler(euler);
            Vector3 Way(float u, float v) { float a = u * Mathf.PI * 2f, b = v * Mathf.PI; return new Vector3(Mathf.Sin(b) * Mathf.Sin(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)); }
            return kit.Surface(around, rows, (u, v) => { var d = Way(u, v); return at + spin * Vector3.Scale(d * (cut(d) * (1f + Bumps(d * 2.2f + Vector3.one * seed) * rough)), radius); }, (u, v) =>
            {
                var d = Way(u, v);
                float grain = Bumps(d * 4f + Vector3.one * (seed + 9)), up = (spin * d).y;
                var tone = Shade(Color.Lerp(deep, light, Mathf.Clamp01(0.42f + up * 0.45f + grain * 0.9f)), 1f + grain * 0.3f);
                return cap == null ? tone : Color.Lerp(tone, top, Mathf.Clamp01((up - 0.4f + grain * 0.5f) * 5f));
            }, true, false, 1);
        }

        // 층층이 갈라진 바위 기둥
        public static Kit Column(this Kit kit, Vector3 bottom, float height, Func<float, float> radius, string low, string high, int seed, float layer = 2.2f, int around = 40)
        {
            int rows = Mathf.CeilToInt(height / 0.42f);
            Color deep = Kit.Hex(low), light = Kit.Hex(high);
            var random = new System.Random(seed);
            var walls = Enumerable.Range(0, 9).Select(i => (i + (float)random.NextDouble() * 0.7f) * Mathf.PI * 2f / 9f).ToArray();
            float Out(float a, float y)
            {
                float step = y / layer + 0.3f * Mathf.Sin(a * 2f + seed), i = Mathf.Floor(step), f = step - i, sum = 0f;
                for (int k = 0; k < walls.Length; k++)
                {
                    float c = Mathf.Cos(a - walls[k] - 0.16f * Mathf.Sin(i * 1.7f + k));
                    if (c > 0.05f) sum += Mathf.Exp(-12f * (0.86f + 0.14f * Mathf.PerlinNoise(k * 3.1f + seed, i * 0.83f + 4f)) / c);
                }
                float r = Mathf.Min(1.2f, -Mathf.Log(Mathf.Max(sum, 1e-12f)) / 12f), seam = Mathf.Min(f, 1f - f);
                return r * (1f - 0.09f * Mathf.Exp(-seam * seam * 160f)) * (1f + 0.1f * Bumps(new Vector3(Mathf.Cos(a) * 1.6f, y * 0.5f, Mathf.Sin(a) * 1.6f)));
            }
            return kit.Surface(around, rows, (u, v) => { float a = u * Mathf.PI * 2f, y = v * height, r = radius(v) * Out(a, y); return bottom + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = v * height, g = Bumps(new Vector3(Mathf.Cos(a) * 2f, y * 0.7f + seed, Mathf.Sin(a) * 2f)), o = Out(a, y);
                return Shade(Color.Lerp(deep, light, Mathf.Clamp01((o - 0.86f) * 5f + 0.35f + g * 0.6f)), 1f + g * 0.25f);
            }, true, false, 1);
        }

        // 모서리가 닳은 네모난 돌
        public static Kit Block(this Kit kit, Vector3 at, Vector3 size, string tone, int seed, Vector3 euler = default, float soft = 0.34f, float rough = 0.05f, int around = 24, int rows = 14)
        {
            var spin = Quaternion.Euler(euler);
            Color paint = Kit.Hex(tone);
            Vector3 Way(float u, float v)
            {
                float a = u * Mathf.PI * 2f, b = (v - 0.5f) * Mathf.PI, c = Bend(Mathf.Cos(b), soft);
                return new Vector3(c * Bend(Mathf.Sin(a), soft), Bend(Mathf.Sin(b), soft), c * Bend(Mathf.Cos(a), soft));
            }
            return kit.Surface(around, rows, (u, v) => { var d = Way(u, v); return at + spin * Vector3.Scale(d * (1f + Bumps(d * 1.9f + Vector3.one * seed * 1.3f) * rough * 2f), size * 0.5f); }, (u, v) =>
            {
                var d = Way(u, v);
                float g = Bumps(d * 3f + Vector3.one * seed), rim = Mathf.Clamp01((Mathf.Max(Mathf.Abs(d.x) + Mathf.Abs(d.y), Mathf.Max(Mathf.Abs(d.y) + Mathf.Abs(d.z), Mathf.Abs(d.x) + Mathf.Abs(d.z))) - 1.5f) * 2f);
                return Shade(paint, 1f + g * 0.42f + rim * 0.22f);
            }, true, false, 1);
        }

        // 불꽃: 휘어 오르는 불꼬리 여럿
        public static Kit Fire(this Kit kit, Vector3 at, float size, int seed = 1)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            void Tongue(string skin, float turn, float out_, float high, float fat)
            {
                float a = turn * Mathf.Deg2Rad, sway = R(-0.16f, 0.16f), twist = R(0.6f, 1.5f);
                var path = Enumerable.Range(0, 13).Select(i => { float t = i / 12f; return at + new Vector3(Mathf.Cos(a) * out_ * (1f - t * 0.75f) + Mathf.Sin(t * 5f + turn) * sway * t, t * high, Mathf.Sin(a) * out_ * (1f - t * 0.75f) + Mathf.Cos(t * 5f * twist + turn) * sway * t) * size; }).ToArray();
                kit.Use(skin).Tube(path, t => size * fat * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(t * 0.94f + 0.05f, 0f, 1f), 0.55f)), 1.15f) + 0.004f, 12);
            }
            // 불꼬리 사이가 벌어져야 덩어리로 보이지 않는다
            Tongue("bright#FFC24A", 0f, 0f, 1.75f, 0.2f);
            for (int i = 0; i < 3; i++) Tongue("bright#FFC24A", i * 120f + 30f, 0.17f, R(0.8f, 1.15f), 0.13f);
            for (int i = 0; i < 6; i++) Tongue("bright#FF7A2A", i * 60f + R(-12f, 12f), 0.46f, i % 2 == 0 ? R(1.15f, 1.45f) : R(0.6f, 0.85f), R(0.12f, 0.16f));
            return kit;
        }

        // 옆면에 세로 홈을 판 기둥
        public static Kit Fluted(this Kit kit, Vector3 bottom, float radius, float height, string tone, int grooves = 12)
        {
            Color paint = Kit.Hex(tone);
            float Groove(float u) => Mathf.Pow(Mathf.Abs(Mathf.Sin(u * grooves * Mathf.PI)), 0.6f);
            kit.Surface(grooves * 5, 10, (u, v) => { float a = u * Mathf.PI * 2f, r = radius * Mathf.Lerp(1f, 0.84f, v) * (0.9f + 0.1f * Groove(u)); return bottom + new Vector3(Mathf.Sin(a) * r, v * height, Mathf.Cos(a) * r); }, (u, v) => Shade(paint, 0.84f + 0.18f * Groove(u)), true, false, 1);
            foreach (var (y, r, h) in new[] { (0f, 1.34f, 0.2f), (0.17f, 1.18f, 0.13f), (height - 0.14f, 1.02f, 0.14f), (height, 1.3f, 0.24f) })
                kit.Tint(tone).Lathe(bottom + Vector3.up * y, 36, Enumerable.Range(0, 9).Select(i => { float b = (i / 8f - 0.5f) * Mathf.PI; return Kit.P(radius * (r - 0.12f) + Mathf.Cos(b) * radius * 0.12f, h * 0.5f + Mathf.Sin(b) * h * 0.5f); }).Prepend(Kit.P(0f, 0f)).Append(Kit.P(0f, h)).ToArray());
            return kit;
        }
    }
}
