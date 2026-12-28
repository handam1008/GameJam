using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    public class RegionMood : MonoBehaviour
    {
        [System.Serializable]
        public struct Look
        {
            [Header("해")]
            public Color sun;
            public float sunIntensity;
            [Tooltip("X가 낮을수록 그림자가 길다. Y는 해의 방향")] public Vector2 sunAngle;

            [Header("그림자")]
            [Tooltip("그림자 속에 섞이는 색. 밝을수록 연하고 어두울수록 진하다")] public Color shadow;
            [Tooltip("땅에 지나가는 구름 그림자의 진하기")] [Range(0f, 1f)] public float cloudShadow;

            [Header("안개")]
            public Color fog;
            [Tooltip("X부터 흐려져 Y에서 가장 짙다. Z는 최대 진하기")] public Vector3 fogRange;

            [Header("주변광")]
            public Color ambientSky;
            public Color ambientSide;
            public Color ambientGround;

            public static Look Lerp(Look a, Look b, float t) => new Look
            {
                sun = Color.Lerp(a.sun, b.sun, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                sunAngle = Vector2.Lerp(a.sunAngle, b.sunAngle, t),
                shadow = Color.Lerp(a.shadow, b.shadow, t),
                cloudShadow = Mathf.Lerp(a.cloudShadow, b.cloudShadow, t),
                fog = Color.Lerp(a.fog, b.fog, t),
                fogRange = Vector3.Lerp(a.fogRange, b.fogRange, t),
                ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
                ambientSide = Color.Lerp(a.ambientSide, b.ambientSide, t),
                ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t)
            };
        }

        [Tooltip("WorldLayout의 지역 키")] public string region;
        public Material sky;
        [Tooltip("모든 지역의 볼륨은 같은 항목을 켜 두어야 자연스럽게 섞인다")] public Volume volume;
        public Look look;

        public float Share { get; set; }
    }
}
