using UnityEngine;

namespace TinyWorld
{
    /// <summary>용암 건널목의 돌판. 식어 있다가 달아오른다. 가운데서부터 붉은빛이 번지면 1초 뒤에 뜨거워진다.</summary>
    public class LavaSlabs : MonoBehaviour
    {
        const float Cool = 3.4f, Warn = 1f, Hot = 2f, Round = Cool + Warn + Hot;
        const float Near = 60f;

        public Transform[] glows = new Transform[0];
        [Tooltip("돌판 반지름")] public float radius = 1.4f;
        [Tooltip("옆 돌판과 어긋나는 시간")] public float gap = 0.85f;
        public float burnPerSecond = 20f;

        float hurt;
        bool[] hot;

        static GameManager Game => GameManager.Instance;

        void Awake() => hot = new bool[glows.Length];

        void Update()
        {
            var player = Game.player;
            var at = player.transform.position;
            if ((at - transform.position).sqrMagnitude > Near * Near) return;
            hurt -= Time.deltaTime;
            bool safe = player.Mount != null && player.Mount.Species.lavaproof;
            for (int i = 0; i < glows.Length; i++)
            {
                float t = Mathf.Repeat(Time.time - i * gap, Round);
                bool burning = t > Cool + Warn;
                float size = t < Cool ? Mathf.Clamp01(1f - t * 2.5f) : Mathf.Clamp01((t - Cool) / Warn);
                glows[i].localScale = new Vector3(size, 1f, size);
                glows[i].gameObject.SetActive(size > 0.01f);
                if (burning && !hot[i])
                {
                    Fx.Burst(glows[i].position, Palette.Fire, 12, 3.5f);
                    if ((at - glows[i].position).sqrMagnitude < 150f) Sfx.Play(Sound.Fire, 0.3f, 0.1f, 1.3f);
                }
                hot[i] = burning;
                Vector3 away = at - glows[i].position;
                if (!burning || safe || !Game.CanControl || away.y < -0.6f || away.y > 0.5f || away.x * away.x + away.z * away.z > radius * radius) continue;
                player.Drain(burnPerSecond * Time.deltaTime, 0f);
                if (hurt > 0f) continue;
                hurt = 0.35f;
                Fx.Burst(at + Vector3.up * 0.3f, Palette.Fire, 10, 4f);
                Sfx.Play(Sound.Hurt, 0.6f);
                GameUI.Instance.HurtFlash(0.45f);
            }
        }
    }
}
