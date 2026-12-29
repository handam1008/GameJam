using System;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 튜토리얼 1부 조작 편: 둘러보기 → 움직이기 → 뛰기 → 구르기 → 휘두르기 → 지도 열어 보기.
    /// 글로만 알려 주지 않고, 직접 한 번씩 해 봐야 다음으로 넘어간다.
    public class ControlLesson : IDisposable
    {
        public static readonly string[] Titles = { "둘러보기", "움직이기", "뛰어오르기", "구르기", "휘두르기", "지도 보기" };
        static readonly string[] Helps =
        {
            "마우스를 움직이면 주위를 둘러볼 수 있습니다",
            "W A S D로 걸어 보세요",
            "Space를 누르면 뛰어오릅니다",
            "Shift를 누르면 굴러서 공격을 피합니다",
            "마우스 왼쪽 단추로 앞을 때립니다",
            "M을 누르면 지도가 열리고, 다시 누르면 닫힙니다",
        };
        /// 단계마다 채워야 하는 양. 둘러보기는 각도, 움직이기는 미터, 나머지는 횟수
        static readonly float[] Goals = { 120f, 6f, 2f, 1f, 2f, 1f };
        const int Look = 0, Move = 1, Jump = 2, Dodge = 3, Hit = 4, Map = 5;
        const float RestSeconds = 0.6f;

        readonly GameManager game;
        readonly InputReader input;
        float done, rest, yaw;
        Vector3 spot;
        bool mapOpen;

        public int Now { get; private set; }
        public bool Finished { get; private set; }
        /// 이번 단계를 채운 정도. 한 번이면 되는 단계는 비워 둔다.
        public string Progress => Now == Look ? $"{Mathf.Clamp01(done / Goals[Now]) * 100f:0}%" : Goals[Now] <= 1f ? "" : $"{Mathf.Min(Mathf.Floor(done), Goals[Now]):0} / {Goals[Now]:0}{(Now == Move ? "m" : "번")}";
        /// 다 채우고 다음 단계로 넘어가기 직전
        public bool Passed => rest > 0f;
        public string Help => Helps[Now];

        public ControlLesson(GameManager game, bool finished)
        {
            this.game = game;
            Finished = finished;
            input = game.player.input;
            if (finished) return;
            input.JumpPressed += OnJump;
            input.DodgePressed += OnDodge;
            input.AttackHeld += OnHit;
            Forget();
        }

        void OnJump() => Count(Jump);
        void OnDodge() => Count(Dodge);
        void OnHit(bool held) { if (held) Count(Hit); }

        void Count(int step)
        {
            if (Now == step && game.CanControl) done++;
        }

        void Forget() => (yaw, spot) = (game.view.Yaw, game.player.transform.position);

        /// 다른 화면이 열려 있을 때도 매 프레임 부른다. 지도는 열었다가 닫아야 해 본 것으로 친다.
        public void Watch()
        {
            if (Finished) return;
            if (Now == Map && mapOpen && game.CanControl) done++;
            mapOpen = !game.CanControl && game.Page == Page.Map;
            if (!game.CanControl) Forget();
        }

        /// 조작할 수 있을 때만 부른다. 방금 조작 편을 마쳤으면 true
        public bool Tick(float dt)
        {
            if (Finished) return false;
            var here = game.player.transform.position;
            var step = here - spot;
            step.y = 0f;
            if (Now == Look) done += Mathf.Abs(Mathf.DeltaAngle(yaw, game.view.Yaw));
            // 순간 이동한 거리는 세지 않는다.
            if (Now == Move && step.magnitude < 2f) done += step.magnitude;
            Forget();

            if (rest > 0f)
            {
                if ((rest -= dt) > 0f) return false;
                done = rest = 0f;
                if (++Now < Titles.Length) return false;
                Finish();
                return true;
            }
            if (done < Goals[Now]) return false;
            rest = RestSeconds;
            Sfx.Play(Sound.Orb, 0.6f, 0f, 1f + Now * 0.06f);
            return false;
        }

        public void Finish()
        {
            if (Finished) return;
            Finished = true;
            Now = Titles.Length - 1;
            Dispose();
        }

        public void Dispose()
        {
            input.JumpPressed -= OnJump;
            input.DodgePressed -= OnDodge;
            input.AttackHeld -= OnHit;
        }
    }
}
