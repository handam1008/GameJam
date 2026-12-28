using UnityEngine;

namespace TinyWorld
{
    /// 필드 배치. 지형 셰이더, 풀, 씬 생성이 같은 값을 쓴다.
    public static class WorldLayout
    {
        public static readonly Element[] Elements = { Element.Fire, Element.Water, Element.Wind, Element.Earth };
        public static readonly Vector2[] Zones = { new Vector2(-42, 34), new Vector2(42, 34), new Vector2(-42, -34), new Vector2(42, -34) };
        public const float ZoneRadius = 23f;
        public const float BaseRadius = 9f;
        public const float PathWidth = 1.9f;
        public const float GateZ = 76f;
        public static readonly Vector2 Arena = new Vector2(0, 109);

        /// 길 가장자리까지의 거리. 음수면 길 위.
        public static float PathDistance(Vector2 p)
        {
            float d = p.magnitude - BaseRadius;
            foreach (var zone in Zones) d = Mathf.Min(d, Segment(p, zone) - PathWidth);
            return Mathf.Min(d, Segment(p, new Vector2(0, GateZ)) - PathWidth);
        }

        static float Segment(Vector2 p, Vector2 end) =>
            Vector2.Distance(p, end * Mathf.Clamp01(Vector2.Dot(p, end) / end.sqrMagnitude));

        /// 플레이 공간은 평평하고, 바깥으로 갈수록 언덕이 솟는다.
        public static float Height(float x, float z)
        {
            float outside = Mathf.Max(Mathf.Abs(x) - 72f, Mathf.Max(-62f - z, Mathf.Min(Mathf.Abs(x) - 36f, (z - 76f) * 1.6f)));
            outside = Mathf.Max(outside, z - 146f);
            if (outside <= 0f) return 0f;
            float k = Mathf.Clamp01(outside / 34f);
            return k * k * (3f - 2f * k) * (17f + 13f * Mathf.PerlinNoise(x * 0.045f + 9f, z * 0.045f + 5f));
        }
    }
}
