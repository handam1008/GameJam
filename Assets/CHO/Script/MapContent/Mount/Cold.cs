using UnityEngine;
using UnityEngine.UI;

namespace TinyWorld
{
    /// <summary>소라산의 추위. 오래 있으면 몸이 얼어 느려진다. 모닥불 곁에서 녹고, 불 달팽이를 꺼내면 얼지 않는다.</summary>
    public class Cold : MonoBehaviour
    {
        const float Freeze = 80f, Thaw = 3f, Fade = 12f, Warmth = 8f, Slow = 0.45f, Top = 88f;

        /// <summary>얼마나 얼었는지 0~1</summary>
        public static float Level { get; private set; }
        /// <summary>느려지는 정도. 1이면 그대로</summary>
        public static float Pace => Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(Slow, 1f, Level));
        public static bool Numb => Level > Slow;

        [Tooltip("모닥불 자리")] public Transform[] fires = new Transform[0];

        RawImage frost;
        bool told;
        float breath;

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            Level = 0f;
            var canvas = new GameObject("Frost", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -50;
            frost = new GameObject("Ice", typeof(RawImage)).GetComponent<RawImage>();
            frost.transform.SetParent(canvas.transform, false);
            frost.rectTransform.anchorMin = Vector2.zero;
            frost.rectTransform.anchorMax = Vector2.one;
            frost.rectTransform.sizeDelta = Vector2.zero;
            frost.raycastTarget = false;
            frost.texture = Ice();
            frost.enabled = false;
        }

        // 화면 가장자리의 성에
        static Texture2D Ice()
        {
            const int w = 256, h = 144;
            var map = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var tones = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs(x / (w - 1f) * 2f - 1f), v = Mathf.Abs(y / (h - 1f) * 2f - 1f);
                    float edge = Mathf.Pow(Mathf.Pow(u, 5f) + Mathf.Pow(v, 5f), 0.2f);
                    float grain = 0f;
                    for (int k = 0; k < 4; k++) grain += (1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.035f * (1 << k) + k * 9f, y * 0.035f * (1 << k)) * 2f - 1f)) / (2 << k);
                    tones[y * w + x] = new Color(0.86f, 0.95f, 1f, Mathf.Clamp01((edge - 0.98f + grain * 0.42f) * 2.6f) * 0.85f);
                }
            map.SetPixels(tones);
            map.Apply();
            return map;
        }

        void OnDestroy() => Level = 0f;

        void Update()
        {
            frost.enabled = Level > 0.05f && Game.CanControl;
            frost.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Level));
            if (!Game.CanControl) return;
            var at = Game.player.transform.position;
            bool cold = at.y < Top && WorldLayout.RegionAt(at.x, at.z).key == "mount";
            bool hot = Game.Ally != null && Game.Ally.Element == Element.Fire;
            bool fire = false;
            foreach (var one in fires) fire |= (one.position - at).sqrMagnitude < Warmth * Warmth;
            float was = Level;
            Level = fire ? Level - Time.deltaTime / Thaw : hot || !cold ? Level - Time.deltaTime / Fade : Level + Time.deltaTime / Freeze;
            Level = Mathf.Clamp01(Level);
            if (fire && was > 0.2f && Random.value < Time.deltaTime * 20f) Fx.Trail(Game.player.Center + Random.insideUnitSphere * 0.7f, Palette.Fire, 0.4f);
            if (fire && was > 0f && Level == 0f) Sfx.Play(Sound.Fire, 0.4f, 0f, 1.2f);
            if (cold && !hot && !fire && (breath -= Time.deltaTime) < 0f)
            {
                breath = Mathf.Lerp(3f, 1.4f, Level);
                for (int i = 0; i < 3; i++) Fx.Trail(Game.player.Center + Game.player.transform.forward * (0.6f + i * 0.2f) + Vector3.up * 0.3f, Palette.Cream, 0.3f + i * 0.1f);
            }
            if (!Numb || told) return;
            told = true;
            GameUI.Instance.Toast("몸이 얼어 느려집니다. 모닥불 곁에서 녹이거나 불 달팽이를 꺼내세요");
        }
    }
}
