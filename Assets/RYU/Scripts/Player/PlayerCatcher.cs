using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class PlayerCatcher : IInputListener, IControllable
    {
        public float catchReach = 5f;

        ICatchInput input;
        IMotor motor;
        IRider rider;
        ISupplies supplies;
        PlayerNet net;
        PlayerAim aim;
        bool held;

        public IShrinkable Aimed => aim.Shrinkable(catchReach);

        public void Init(ICatchInput input, IMotor motor, IRider rider, ISupplies supplies, PlayerNet net, PlayerAim aim)
        {
            this.input = input;
            this.motor = motor;
            this.rider = rider;
            this.supplies = supplies;
            this.net = net;
            this.aim = aim;
        }

        public void Connect() => input.CatchHeld += Hold;
        public void Disconnect() => input.CatchHeld -= Hold;

        public void Control()
        {
            if (held && rider.Mount == null && net.Ready) Swing();
        }

        void Hold(bool value) => held = value;

        void Swing()
        {
            var target = Aimed;
            bool needsNet = target is Creature && !supplies.AnyNet;
            net.Swing(target == null || needsNet ? (Action)null : () => Hit(target));
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
            motor.Face(target != null ? target.Center - motor.Center : aim.Forward, 100f);
            if (needsNet) Refuse("그물이 없습니다. C로 만드세요");
        }

        void Hit(IShrinkable target)
        {
            var behaviour = (MonoBehaviour)target;
            if (behaviour == null || !behaviour.isActiveAndEnabled) return;
            Fx.Flash(target.Center, Palette.Cream, 1.6f, 0.12f);
            if (!target.CanShrink(out string reason))
            {
                Refuse(reason);
                return;
            }
            net.Cover(target as Creature);
            target.Shrink();
        }

        static void Refuse(string reason)
        {
            Sfx.Play(Sound.Deny);
            GameUI.Instance.Toast(reason);
        }
    }
}
