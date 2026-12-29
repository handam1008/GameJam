using UnityEngine;

namespace TinyWorld
{
    /// <summary>밭의 양배추 한 포기. 다 자라면 E로 뽑고, 시간이 지나면 작은 싹에서 다시 자란다.</summary>
    public class CabbagePlant : Interactable
    {
        const float GrowSeconds = 100f, Sprout = 0.12f, PopSeconds = 0.35f;

        Vector3 full;
        float grown = 1f, popped = 1f;

        static GameManager Game => GameManager.Instance;

        public override bool Ready => grown >= 1f;
        public override string Prompt => "E 양배추 뽑기";

        void Awake() => full = transform.localScale;

        void Update()
        {
            if (grown >= 1f && popped >= 1f) return;
            if (grown < 1f)
            {
                grown = Mathf.Min(1f, grown + Time.deltaTime / GrowSeconds);
                if (grown >= 1f) popped = 0f;
            }
            else popped = Mathf.Min(1f, popped + Time.deltaTime / PopSeconds);
            // 다 자라는 순간에 한 번 통통 튄다
            float pop = grown >= 1f ? 1f + 0.18f * Mathf.Sin(popped * Mathf.PI) : Mathf.Lerp(Sprout, 0.9f, Mathf.SmoothStep(0f, 1f, grown));
            transform.localScale = full * pop;
        }

        public override void Use()
        {
            if (!Ready) return;
            grown = 0f;
            transform.localScale = full * Sprout;
            Cabbages.Count++;
            var at = transform.position + Vector3.up * 0.6f;
            Fx.Burst(at, Palette.Leaf, 12, 3.5f);
            Fx.Dust(transform.position, 4);
            Fx.WorldText(at + Vector3.up * 0.6f, $"양배추 {Cabbages.Count}", Palette.Leaf, 0.12f);
            Sfx.Play(Sound.Orb, 0.6f, 0.1f);
        }
    }
}
