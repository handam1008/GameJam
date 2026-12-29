using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>숨겨 둔 것이 잎을 흩날리며 하나씩 뿅 나타난다. 사라질 때도 잎만 남긴다.</summary>
    public class PopIn : MonoBehaviour
    {
        const float Seconds = 0.5f, Gap = 0.08f;

        Vector3 full;
        float time, pitch;

        /// <summary>차례로 나타나게 하고, 모두 나타날 때까지 걸리는 시간을 돌려준다</summary>
        public static float Show(IReadOnlyList<Transform> things)
        {
            if (things.Count == 0) return 0f;
            for (int i = 0; i < things.Count; i++)
            {
                if (!things[i].TryGetComponent(out PopIn pop)) pop = things[i].gameObject.AddComponent<PopIn>();
                things[i].gameObject.SetActive(true);
                pop.time = -i * Gap;
                pop.pitch = 0.9f + 0.7f * i / things.Count;
                things[i].localScale = pop.full * 0.001f;
                pop.enabled = true;
            }
            return (things.Count - 1) * Gap + Seconds;
        }

        public static void Hide(IReadOnlyList<Transform> things)
        {
            foreach (var thing in things)
            {
                if (!thing.gameObject.activeSelf) continue;
                Puff(thing.position);
                thing.gameObject.SetActive(false);
            }
        }

        static void Puff(Vector3 at)
        {
            Fx.Burst(at + Vector3.up * 0.5f, Palette.Grass, 9, 5f);
            Fx.Dust(at, 3);
        }

        void Awake() => full = transform.localScale;

        void OnDisable() => transform.localScale = full;

        void Update()
        {
            bool waiting = time < 0f;
            time += Time.deltaTime;
            if (time < 0f) return;
            if (waiting || time == Time.deltaTime)
            {
                Puff(transform.position);
                Sfx.Play(Sound.Orb, 0.5f, 0f, pitch);
            }
            float t = Mathf.Clamp01(time / Seconds) - 1f;
            // 조금 커졌다가 제 크기로 돌아온다
            transform.localScale = full * Mathf.Max(0.001f, 1f + 2.7f * t * t * t + 1.7f * t * t);
            if (t >= 0f) enabled = false;
        }
    }
}
