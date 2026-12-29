using UnityEngine;

namespace TinyWorld
{
    /// <summary>색이 돌아온 땅에 피는 꽃. 스치면 재료를 내주고 한참 뒤에 다시 핀다.</summary>
    public class ColorBlossom : MonoBehaviour
    {
        const float GrowSeconds = 1.1f, RestSeconds = 200f, Touch = 1.5f;

        [Tooltip("가운데에서 이만큼 색이 번지면 핀다")] public float distance;
        [Tooltip("늘 피어 있는 풀꽃")] public Transform bed;
        [Tooltip("재료를 주는 큰 꽃")] public Transform bloom;
        public Color color = Color.white;
        public Mat mat = Mat.Honey;

        float bedGrown, bloomGrown, readyAt;

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            bed.localScale = bloom.localScale = Vector3.zero;
            bed.gameObject.SetActive(false);
            bloom.gameObject.SetActive(false);
        }

        public void Tick(float radius)
        {
            if (radius < distance) return;
            Grow(bed, ref bedGrown);
            if (Time.time < readyAt) return;
            Grow(bloom, ref bloomGrown);
            if (bloomGrown < 1f || !Game.CanControl || (Game.player.transform.position - transform.position).sqrMagnitude > Touch * Touch) return;
            readyAt = Time.time + RestSeconds;
            bloomGrown = 0f;
            bloom.gameObject.SetActive(false);
            var at = transform.position + Vector3.up * 1.2f;
            Fx.Burst(at, color, 22, 5f);
            Fx.WorldText(at + Vector3.up, $"+2 {Materials.Name(mat)}", Materials.Color(mat), 0.12f);
            Sfx.Play(Sound.Orb, 0.6f, 0.1f, 1.3f);
            Game.Gather(mat, at, 2);
        }

        void Grow(Transform part, ref float grown)
        {
            if (grown >= 1f) return;
            if (grown <= 0f)
            {
                part.gameObject.SetActive(true);
                // 멀리서 색이 번질 때 여기저기서 하나씩 피어 보이게 한다
                grown = 0.001f;
                Fx.Burst(transform.position + Vector3.up * 0.5f, color, 8, 3f);
            }
            grown = Mathf.Min(1f, grown + Time.deltaTime / GrowSeconds);
            part.localScale = Vector3.one * Ease.OutBack(grown);
        }
    }
}
