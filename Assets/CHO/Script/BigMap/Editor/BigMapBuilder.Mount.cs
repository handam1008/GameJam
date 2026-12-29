using System.Linq;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;

namespace TinyWorld
{
    // 소라산
    static partial class BigMapBuilder
    {
        const float MountTop = 92f, Merge = 0.84f;

        static float SpiralTop(float s) => s < 2f ? 32f + 20f * s : s < 2f + Merge ? 72f + 20f * (s - 2f) / Merge : MountTop;
        static float SpiralRadius(float s) => (66f - 14f * Mathf.Min(s, 3f)) * U;

        // 나선 벼랑을 감싸는 소라 껍데기. s는 바닥에서부터 감긴 바퀴 수
        static void ShellMountain(Transform root)
        {
            var center = P(250f, 1000f);
            var t = Group("Shell Mountain", root, V(center.x, 0f, center.y));
            const float first = 0.015f, last = 3.8f;
            const int rows = 30;
            float Bottom(float s, Vector3 way, float r)
            {
                if (s >= 1f) return SpiralTop(s - 1f);
                float low = 99f;
                foreach (float d in new[] { 3f, 4.5f }) { var p = V(center.x, 0f, center.y) + way * (r + d); low = Mathf.Min(low, WorldLayout.Height(p.x, p.z)); }
                return low;
            }
            Color cream = Kit.Hex("E6CDB2"), lilac = Kit.Hex("9A82CC"), rose = Kit.Hex("D290A4"), snow = Kit.Hex("EEF4FF"), deep = Kit.Hex("574B88");
            const float ribs = 30f;
            float Rib(float s) => Mathf.Pow(Mathf.Abs(Mathf.Cos(s * Mathf.PI * ribs)), 0.8f);
            Vector3 At(float u, float v)
            {
                float s = Mathf.Lerp(first, last, u), angle = s * Mathf.PI * 2f, r = SpiralRadius(s), top = SpiralTop(s);
                var way = V(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
                float bottom = Bottom(s, way, r), tall = Mathf.Max(top - bottom, 0.4f), size = Mathf.Clamp01(tall / 20f);
                float out_, y;
                if (v < 0.72f)
                {
                    float k = v / 0.72f;
                    y = Mathf.Lerp(bottom - 0.9f, top - 0.5f, k);
                    float rib = Rib(s), shoulder = Mathf.Exp(-Mathf.Pow((k - 0.76f) / 0.13f, 2f));
                    out_ = Mathf.Lerp(3.2f, 0.95f, Mathf.Pow(k, 0.85f)) + (2.1f * Kit.Pow(Mathf.Sin(Mathf.PI * k), 0.8f) + (rib - 0.5f) * 1.25f * Mathf.Sin(Mathf.PI * Mathf.Min(k * 1.15f, 1f)) + rib * shoulder * 1.5f) * size;
                }
                else
                {
                    float k = (v - 0.72f) / 0.28f * 7f;
                    int i = Mathf.Min((int)k, 6);
                    var lip = new[] { new Vector2(0.95f, -0.5f), new Vector2(0.95f, 0.05f), new Vector2(0.55f, 0.42f), new Vector2(-0.2f, 0.52f), new Vector2(-1f, 0.34f), new Vector2(-1.9f, 0.14f), new Vector2(-3f, 0.05f), new Vector2(-3.4f, -0.7f) };
                    var p = Vector2.Lerp(lip[i], lip[i + 1], k - i);
                    float fade = Mathf.Clamp01((3.72f - s) / 0.1f) * Mathf.Clamp01((s - first) / 0.05f);
                    out_ = p.x; y = top + (p.y > 0f ? p.y * fade : p.y);
                }
                return way * (r + out_) + Vector3.up * y;
            }
            var kit = new Kit();
            kit.Use("shell").Surface(1180, rows, At, (u, v) =>
            {
                if (v >= 0.77f) return Color.Lerp(cream, snow, Mathf.Clamp01((v - 0.77f) * 16f));
                float k = v / 0.72f, s = Mathf.Lerp(first, last, u), rib = Rib(s);
                float Band(float at, float wide) => Mathf.Clamp01((wide - Mathf.Abs(k - at)) / 0.025f);
                // 아래는 짙은 보라, 어깨로 갈수록 살구빛. 굵은 띠 하나와 가는 줄 둘
                var paint = Color.Lerp(rose, cream, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.62f, k)));
                paint = Color.Lerp(paint, lilac, Band(0.46f, 0.1f) * 0.85f);
                paint = Color.Lerp(paint, rose, Band(0.65f, 0.022f) * 0.8f);
                paint = Color.Lerp(paint, deep, Band(0.27f, 0.024f) * 0.55f);
                paint = Color.Lerp(paint, cream, Band(0.46f, 0.06f) * Mathf.Clamp01(Mathf.Sin(s * Mathf.PI * ribs * 2f) * 4f - 1.6f) * 0.9f);
                paint *= Mathf.Lerp(0.8f, 1.05f, rib);
                return Color.Lerp(deep, paint, Mathf.Clamp01(0.12f + k * 4.2f));
            }, false, false, 1);
            kit.Put("Shell Mountain", t, true);
        }
    }
}
