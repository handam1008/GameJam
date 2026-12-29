using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>잿불 화구의 문. 식은 돌 두 개를 끼우면 땅속으로 내려간다.</summary>
    public class CraterGate : Landmark
    {
        const string Key = "화구 문";
        const float Seconds = 3.2f, Depth = 11f;

        [Tooltip("내려가는 문짝")] public Transform door;
        [Tooltip("돌을 끼운 자리에 켜지는 것")] public GameObject[] stones = new GameObject[0];

        bool opening;

        static GameManager Game => GameManager.Instance;

        public override string Prompt => opening ? "" : CoolStone.Count > 0 ? $"E 식은 돌 끼우기 ({CoolStone.Count}/{CoolStone.Needed})" : "E 화구 문 살펴보기";

        void Awake()
        {
            bool open = Game.Places[Key] > 0;
            if (open) Restore();
            door.gameObject.SetActive(!open);
            for (int i = 0; i < stones.Length; i++) stones[i].SetActive(false);
        }

        public override bool Use()
        {
            if (opening) return true;
            int have = CoolStone.Count;
            for (int i = 0; i < stones.Length; i++)
            {
                if (i >= have || stones[i].activeSelf) continue;
                stones[i].SetActive(true);
                Fx.Burst(stones[i].transform.position, Palette.Fire, 24, 6f);
            }
            if (have < CoolStone.Needed)
            {
                Sfx.Play(have > 0 ? Sound.Gate : Sound.Deny, 0.6f);
                GameUI.Instance.Toast(have > 0 ? "홈이 하나 더 비어 있습니다" : "둥근 홈이 두 개 있습니다. 서쪽 대장간과 북동쪽 유리 동굴에 맞는 돌이 있을 것 같습니다");
                return true;
            }
            Game.Places[Key] = 1;
            opening = true;
            StartCoroutine(Open());
            return true;
        }

        IEnumerator Open()
        {
            Sfx.Play(Sound.Slam, 0.7f);
            yield return new WaitForSeconds(0.9f);
            Sfx.Play(Sound.Gate);
            Feel.Shake(0.7f);
            GameUI.Instance.Banner("화구 문이 열렸습니다", "안에서 화산의 수호신이 기다립니다");
            Vector3 closed = door.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Seconds)
            {
                door.position = closed + Vector3.down * (Depth * t * t) + door.right * (0.06f * Mathf.Sin(t * 90f));
                if (Random.value < Time.deltaTime * 30f) Fx.Dust(closed + door.right * Random.Range(-4f, 4f), 4);
                yield return null;
            }
            door.gameObject.SetActive(false);
            Finish();
        }
    }
}
