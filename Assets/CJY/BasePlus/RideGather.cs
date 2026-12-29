using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 원래 게임은 달팽이를 타면 우클릭이 통째로 막힌다. 탄 채로도 꽃이나 나무토막 같은 재료는 주울 수 있게 한다.
    public class RideGather
    {
        // 안장에 앉으면 재료와 멀어지므로 내려서 주울 때보다 팔이 더 닿는다.
        const float ExtraReach = 1.5f, AimAngle = 55f;

        static readonly FieldInfo Net = typeof(PlayerController).GetField("net", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly Host host;
        readonly PlayerController player;
        readonly PlayerNet net;
        bool held;

        GameManager Game => host.Game;
        bool Riding => Game.CanControl && player.Mount != null;

        public RideGather(Host host)
        {
            this.host = host;
            player = Game.player;
            net = Net?.GetValue(player) as PlayerNet;
            player.input.CatchHeld += Hold;
        }

        public void Dispose()
        {
            if (player != null) player.input.CatchHeld -= Hold;
        }

        void Hold(bool value) => held = value;

        public void Update()
        {
            if (!held || !Riding || net == null || !net.Ready) return;
            var target = Aimed();
            if (target == null) return;
            net.Swing(Game.Workshop.Weapon.interval, () => Take(target));
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
        }

        static void Take(ShrinkableProp target)
        {
            if (target == null || !target.isActiveAndEnabled) return;
            Fx.Flash(target.Center, Palette.Cream, 1.6f, 0.12f);
            target.Shrink();
        }

        /// 손이 닿는 재료 가운데 화면 한가운데에 가장 가까운 것
        ShrinkableProp Aimed()
        {
            var eye = Game.view.transform;
            var here = player.transform.position;
            float reach = Game.Workshop.Weapon.catchReach + ExtraReach, nearest = AimAngle;
            ShrinkableProp best = null;
            foreach (var prop in ShrinkableProp.All)
            {
                if ((prop.transform.position - here).sqrMagnitude > reach * reach) continue;
                float angle = Vector3.Angle(eye.forward, prop.Center - eye.position);
                if (angle >= nearest) continue;
                nearest = angle;
                best = prop;
            }
            return best;
        }

        /// 탄 동안에는 달팽이를 때리거나 잡을 수 없으니, 주울 수 있는 재료만 안내한다.
        public void Late()
        {
            if (!Riding || !Game.ShowHud || Game.NearLandmark != null) return;
            var target = Aimed();
            host.Ui.prompt.text = target != null ? $"우클릭 {target.Label}" : "";
            host.Ui.prompt.color = Palette.Cream;
        }
    }
}
