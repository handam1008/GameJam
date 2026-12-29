using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>네 면에 다른 무늬가 있는 돌기둥. E를 누르면 한 면씩 돈다.</summary>
    public class MirrorPillar : Landmark
    {
        const float TurnSeconds = 0.55f;

        public MirrorPuzzle puzzle;
        [Tooltip("도는 부분")] public Transform stone;
        [Tooltip("맞았을 때 켜지는 빛")] public GameObject lit;
        [Tooltip("처음에 돌아가 있는 칸")] public int start;
        [Tooltip("바닥 무늬와 맞는 칸")] public int answer;

        int step;
        bool turning;

        public bool Right => !turning && step % 4 == answer;
        public override string Prompt => "E 기둥 돌리기";

        void Awake() => Put(start);

        /// <summary>다 푼 모습으로 바로 바꾼다.</summary>
        public void Solve()
        {
            Put(answer);
            lit.SetActive(true);
            enabled = false;
        }

        void Put(int to)
        {
            step = to;
            stone.localRotation = Quaternion.Euler(0f, step * 90f, 0f);
            lit.SetActive(Right);
        }

        public override bool Use()
        {
            if (!turning) StartCoroutine(Turn());
            return true;
        }

        IEnumerator Turn()
        {
            turning = true;
            lit.SetActive(false);
            Sfx.Play(Sound.Gate, 0.35f, 0.04f, 1.3f);
            float from = step * 90f;
            yield return Ease.Tween(TurnSeconds, t => stone.localRotation = Quaternion.Euler(0f, from + 90f * Mathf.SmoothStep(0f, 1f, t), 0f));
            turning = false;
            Put(step + 1);
            Fx.Burst(stone.position + Vector3.up * 1.4f, Palette.Cream, 10, 2.5f);
            if (Right) Sfx.Play(Sound.Orb, 0.7f, 0f, 1.2f);
            puzzle.Check();
        }
    }
}
