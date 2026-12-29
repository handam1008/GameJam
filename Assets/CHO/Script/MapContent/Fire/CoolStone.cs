using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>화산에서 난 식은 돌. 깨면 용암 이빨 검의 재료가 나온다. 아직 뜨거우면 몇 번 두드려 식혀야 집을 수 있다.</summary>
    public class CoolStone : Landmark
    {
        public const int Needed = 2;
        const int Rubble = 8, Embers = 3;
        static readonly string[] keys = { "식은 돌 대장간", "식은 돌 동굴" };

        [Tooltip("keys에서 몇 번째 돌인지")] public int number;
        [Tooltip("식히려고 두드리는 횟수")] public int hits;
        [Tooltip("뜨거울 때 겉을 덮은 빛")] public Transform glow;

        int left;

        static GameManager Game => GameManager.Instance;

        public static int Count
        {
            get
            {
                int sum = 0;
                foreach (string key in keys) if (Game.Places[key] > 0) sum++;
                return sum;
            }
        }

        public override string Prompt => left > 0 ? $"E 망치로 두드려 식히기 ({left})" : "E 식은 돌 집기";

        void Awake()
        {
            left = hits;
            if (Game.Places[keys[number]] > 0) Restore();
            if (glow != null) glow.gameObject.SetActive(hits > 0);
        }

        public override bool Use()
        {
            if (left > 0) { Knock(); return true; }
            Game.Places[keys[number]] = 1;
            Finish();
            Game.Vivarium.Give(Mat.Stone, Rubble);
            Game.Vivarium.Give(Mat.Glow, Embers);
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            GameUI.Instance.Banner($"식은 돌 {Count}/{Needed}", $"돌 {Rubble}개와 빛가루 {Embers}개를 얻었습니다. 용암 이빨 검의 재료입니다");
            return true;
        }

        void Knock()
        {
            left--;
            var at = before.transform.position;
            Fx.Burst(at, Palette.Fire, 26, 8f);
            Fx.Flash(at, Palette.Gold, 1.6f);
            Sfx.Play(Sound.StrongHit, 0.8f, 0.05f, 0.8f + 0.12f * (hits - left));
            Feel.Shake(0.18f);
            StopAllCoroutines();
            StartCoroutine(Fade());
        }

        IEnumerator Fade()
        {
            float from = glow.localScale.x, to = left == 0 ? 0.8f : 1f + 0.05f * left / hits;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 4f)
            {
                glow.localScale = Vector3.one * Mathf.Lerp(from * 1.12f, to, t);
                yield return null;
            }
            glow.localScale = Vector3.one * to;
        }
    }
}
