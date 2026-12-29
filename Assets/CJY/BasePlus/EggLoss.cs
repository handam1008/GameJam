using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 쓰러지면 메고 있는 비바리움의 알이 모두 깨진다. 거점 책상에 놓아둔 비바리움의 알은 무사하다.
    public class EggLoss
    {
        readonly Host host;
        bool down, lost;

        public EggLoss(Host host) => this.host = host;

        public void Late()
        {
            var player = host.Game.player;
            if (player.IsDown == down) return;
            down = player.IsDown;
            if (down) Break(player);
            else if (lost)
            {
                // 되살아난 다음에 적어 두어야 껐다 켜도 알이 돌아오지 않는다.
                lost = false;
                host.SaveAll();
            }
        }

        void Break(PlayerController player)
        {
            var home = host.Game.Vivarium;
            var tank = host.Game.tank;
            tank.Sync();
            var eggs = home.Eggs.ToArray();
            if (eggs.Length == 0) return;
            lost = true;
            home.Eggs.Clear();
            // 놓인 알의 모습을 치우는 길이 부화뿐이다. 목록을 먼저 비워서 태어나지는 않는다.
            foreach (var egg in eggs) tank.Hatch(egg);
            Fx.Burst(player.Center, Palette.Cream, 26, 3.5f);
            Sfx.Play(Sound.ShieldBreak, 0.8f, 0.05f, 1.35f);
            GameUI.Instance.Toast($"쓰러졌습니다   가지고 있던 알 {eggs.Length}개가 모두 깨졌습니다");
        }
    }
}
