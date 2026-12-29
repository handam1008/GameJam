using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>다음 모래폭풍까지 남은 시간을 보여 주는 큰 모래시계. 돌리면 폭풍을 바로 부른다.</summary>
    public class Hourglass : Landmark
    {
        [Tooltip("돌아가는 틀")] public Transform frame;
        [Tooltip("위쪽 모래. 목에서부터 찬다")] public Transform upper;
        [Tooltip("아래쪽 모래. 바닥에서부터 쌓인다")] public Transform lower;
        [Tooltip("떨어지는 모래 줄기")] public Transform stream;

        float shown = -1f, spin;
        bool turning, blew;

        public override string Prompt => turning || SandStorm.Blowing ? "" : "E 모래시계 돌리기";

        public override bool Use()
        {
            if (!turning && !SandStorm.Blowing) StartCoroutine(Turn());
            return true;
        }

        IEnumerator Turn()
        {
            turning = true;
            Sfx.Play(Sound.Gate, 0.7f, 0f, 1.3f);
            yield return Ease.Tween(1.6f, t => { frame.localRotation = Quaternion.Euler(0f, 0f, 360f * Mathf.SmoothStep(0f, 1f, t)); Pour(Mathf.Min(shown, 1f - t)); });
            frame.localRotation = Quaternion.identity;
            shown = 0f;
            Pour(0f);
            Fx.Burst(point.position + Vector3.up * 2f, Palette.Gold, 26, 6f);
            Fx.Ring(point.position, Palette.Gold, 6f, 0.9f);
            SandStorm.Call();
            turning = false;
        }

        void Update()
        {
            if (turning) return;
            float left = SandStorm.Left;
            if (shown < 0f) shown = left;
            // 폭풍이 지나가면 저절로 뒤집혀 다시 찬다
            if (blew && !SandStorm.Blowing) spin = 1f;
            blew = SandStorm.Blowing;
            if (spin > 0f)
            {
                spin = Mathf.Max(0f, spin - Time.deltaTime / 1.4f);
                frame.localRotation = Quaternion.Euler(0f, 0f, 180f * (1f - Mathf.SmoothStep(0f, 1f, spin)));
                if (spin <= 0f) { frame.localRotation = Quaternion.identity; shown = left; }
            }
            else shown = Mathf.MoveTowards(shown, left, Time.deltaTime * 0.6f);
            Pour(shown);
        }

        void Pour(float left)
        {
            upper.localScale = Vector3.one * Mathf.Max(0.001f, Mathf.Pow(left, 1f / 3f));
            lower.localScale = new Vector3(1f, Mathf.Max(0.001f, Mathf.Pow(1f - left, 0.6f)), 1f);
            bool runs = left > 0.01f && spin <= 0f && !turning;
            if (stream.gameObject.activeSelf != runs) stream.gameObject.SetActive(runs);
        }
    }
}
