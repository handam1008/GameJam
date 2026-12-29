using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 쓰러지면 메고 있는 비바리움의 알이 모두 깨진다. 거점 책상에 놓아둔 비바리움의 알은 무사하다.
    public class EggLoss
    {
        readonly Host host;
        bool lost;

        public EggLoss(Host host) => this.host = host;

        /// 깨진 알이 있으면 true
        public bool Break()
        {
            var player = host.Game.player;
            var home = host.Game.Vivarium;
            var tank = host.Game.tank;
            tank.Sync();
            var eggs = home.Eggs.ToArray();
            if (eggs.Length == 0) return false;
            lost = true;
            home.Eggs.Clear();
            // 놓인 알의 모습을 치우는 길이 부화뿐이다. 목록을 먼저 비워서 태어나지는 않는다.
            foreach (var egg in eggs) tank.Hatch(egg);
            Fx.Burst(player.Center, Palette.Cream, 26, 3.5f);
            Sfx.Play(Sound.ShieldBreak, 0.8f, 0.05f, 1.35f);
            return true;
        }

        /// 되살아난 다음에 적어 두어야 껐다 켜도 알이 돌아오지 않는다.
        public void Keep()
        {
            if (!lost) return;
            lost = false;
            host.SaveAll();
        }
    }
}
