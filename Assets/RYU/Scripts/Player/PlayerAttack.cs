using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class PlayerAttack : IInputListener, IControllable
    {
        const float HalfAngle = 75f;
        const float LungeRange = 3f;

        public float swingReach = 3.4f;

        IAttackInput input;
        IMotor motor;
        IRider rider;
        IStriker striker;
        PlayerNet net;
        PlayerAim aim;
        bool held;

        public Combatant Target { get; private set; }

        public void Init(IAttackInput input, IMotor motor, IRider rider, IStriker striker, PlayerNet net, PlayerAim aim)
        {
            this.input = input;
            this.motor = motor;
            this.rider = rider;
            this.striker = striker;
            this.net = net;
            this.aim = aim;
        }

        public void Connect() => input.AttackHeld += Hold;
        public void Disconnect() => input.AttackHeld -= Hold;

        public void Control()
        {
            if (held && rider.Mount == null && net.Ready) Swing();
        }

        public void Forget(Combatant target)
        {
            if (Target == target) Target = null;
        }

        void Hold(bool value) => held = value;

        void Swing()
        {
            net.Swing(Hit);
            var aimed = aim.Enemy();
            if (aimed != null) Target = aimed;
            Vector3 here = motor.transform.position;
            float range = swingReach + LungeRange;
            var enemy = aimed != null && Vector3.Distance(aimed.transform.position, here) < range + aimed.Radius ? aimed
                : Combatant.Nearest(here, range, c => c.Team == Team.Wild);
            motor.Face(enemy != null ? enemy.transform.position - here : aim.Forward, 100f);
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
        }

        void Hit()
        {
            Vector3 forward = motor.transform.forward;
            Fx.Flash(motor.Center + forward * 1.6f, Palette.Cream, 1.6f, 0.12f);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team != Team.Wild || !c.Targetable) continue;
                Vector3 to = c.transform.position - motor.transform.position;
                to.y = 0f;
                if (to.magnitude > swingReach + c.Radius || Vector3.Angle(forward, to) > HalfAngle) continue;
                striker.Strike(c);
            }
        }
    }
}
