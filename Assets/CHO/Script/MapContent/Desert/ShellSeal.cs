using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>거대 껍데기 끝의 나선 봉인. 처음 풀 때 나선이 돌며 열리고, 그 뒤로는 바로 결투장에 들어간다.</summary>
    public class ShellSeal : HouseDoor
    {
        const string Key = "나선 봉인";

        [Tooltip("돌아가는 나선")] public Transform spiral;
        public float idleSpin = 14f;

        float speed;
        bool opening;

        static GameManager Game => GameManager.Instance;
        static bool Open => Game.Places[Key] > 0;

        public override string Prompt => opening ? "" : Inside == this ? base.Prompt : Open ? "E 껍데기 안으로 들어가기" : "E 나선 봉인 풀기";

        void Awake() => speed = idleSpin;

        void Update() => spiral.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self);

        public override bool Use()
        {
            if (opening) return true;
            if (Inside == this) return base.Use();
            StartCoroutine(Go());
            return true;
        }

        IEnumerator Go()
        {
            opening = true;
            var friend = Game.Vivarium.Out;
            if (!Open)
            {
                Sfx.Play(Sound.Gate, 0.9f, 0f, 0.6f);
                yield return Ease.Tween(2.2f, t =>
                {
                    speed = Mathf.Lerp(idleSpin, 900f, t * t);
                    spiral.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
                    Feel.Shake(0.05f + 0.12f * t);
                });
                Fx.Ring(spiral.position, Palette.Gold, 9f, 0.8f);
                Fx.Burst(spiral.position + transform.forward, Palette.Gold, 50, 11f);
                Sfx.Play(Sound.Fanfare, 0.7f, 0f);
                GameUI.Instance.Banner("나선 봉인", "껍데기 안쪽 길이 열렸습니다");
                Game.Places[Key] = 1;
                speed = idleSpin;
                spiral.localScale = Vector3.one;
                yield return new WaitForSeconds(0.9f);
            }
            opening = false;
            base.Use();
            // 결투장에서는 데리고 있던 달팽이가 바로 옆에 나온다
            while (Inside != this || !Game.CanControl) yield return null;
            yield return new WaitForSeconds(0.4f);
            if (friend != null && Game.Ally == null && !friend.Fainted && Inside == this) Game.Summon(friend);
        }
    }
}
