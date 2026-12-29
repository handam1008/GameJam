using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>늪의 꺼진 등불. 켜기 전에는 둘레 안개가 짙다. 등불 가게의 등불이 있어야 불을 옮길 수 있다.</summary>
    public class SwampLamp : Landmark
    {
        public static readonly List<SwampLamp> Lamps = new List<SwampLamp>();

        public SwampShrine shrine;
        [Tooltip("안개가 짙은 반지름")] public float thick = 26f;

        static GameManager Game => GameManager.Instance;

        public bool Lit => Game.Places[title] > 0;
        public override string Prompt => SwampLantern.Owned ? "E 등불 켜기" : "E 꺼진 등불 살펴보기";

        void Awake() => Lamps.Add(this);
        void OnDestroy() => Lamps.Remove(this);

        void Start()
        {
            if (Lit) Restore();
            before.SetActive(!Lit);
            after.SetActive(Lit);
        }

        /// <summary>이 자리의 안개가 얼마나 짙은지. 0이면 보통, 1이면 가장 짙다</summary>
        public static float Thick(Vector3 at)
        {
            float most = 0f;
            foreach (var lamp in Lamps)
                if (!lamp.Done) most = Mathf.Max(most, Mathf.InverseLerp(lamp.thick * 1.5f, lamp.thick * 0.6f, Vector3.Distance(at, lamp.transform.position)));
            return most;
        }

        public override bool Use()
        {
            if (!SwampLantern.Owned)
            {
                Sfx.Play(Sound.Deny, 0.6f);
                GameUI.Instance.Toast("불이 필요합니다. 등불마을 등불 가게에서 등불을 얻으세요");
                return true;
            }
            Game.Places[title] = 1;
            Finish();
            shrine.Refresh();
            Fx.Burst(transform.position + Vector3.up * 2f, Palette.Cream, 24, 5f);
            Sfx.Play(Sound.Fanfare, 0.6f, 0f);
            GameUI.Instance.Banner($"꺼진 등불 {shrine.Lit}/{shrine.lamps.Length}", shrine.Lit < shrine.lamps.Length ? "둘레의 안개가 걷힙니다" : "물에 잠긴 사당의 제단으로 가세요");
            return true;
        }
    }
}
