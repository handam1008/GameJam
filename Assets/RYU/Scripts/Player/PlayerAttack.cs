using UnityEngine;

namespace TinyWorld
{
    public class PlayerAttack : IInputListener, IControllable
    {
        const float LungeRange = 3f;
        const float ShotSpeed = 30f;

        IAttackInput input;
        IMotor motor;
        IRider rider;
        IStriker striker;
        ISupplies supplies;
        PlayerNet net;
        PlayerAim aim;
        bool held;

        public Combatant Target { get; private set; }

        public void Init(IAttackInput input, IMotor motor, IRider rider, IStriker striker, ISupplies supplies, PlayerNet net, PlayerAim aim)
        {
            this.input = input;
            this.motor = motor;
            this.rider = rider;
            this.striker = striker;
            this.supplies = supplies;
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
            var weapon = supplies.Weapon;
            var aimed = aim.Enemy();
            if (aimed) Target = aimed;
            Vector3 here = motor.transform.position;
            float range = weapon.reach + (weapon.shoots ? 0f : LungeRange);
            var enemy = aimed && Vector3.Distance(aimed.transform.position, here) < range + aimed.Radius ? aimed
                : Combatant.Nearest(here, range, c => c.Team == Team.Wild);
            motor.Face(enemy ? enemy.transform.position - here : aim.Forward, 100f);
            net.Swing(weapon.interval, weapon.shoots ? (System.Action)null : Hit);
            if (weapon.shoots) Shoot(enemy, weapon.reach);
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
        }

        void Shoot(Combatant enemy, float range)
        {
            Vector3 from = motor.Center + motor.transform.forward * 0.8f;
            striker.Shoot(from, enemy != null ? enemy.Center - from : aim.Forward, ShotSpeed, range, enemy);
            Fx.Flash(from, Palette.Cream, 1.6f, 0.12f);
            Fx.Dust(from, 4);
        }

        void Hit()
        {
            var weapon = supplies.Weapon;
            Vector3 forward = motor.transform.forward;
            Fx.Slash(motor.Center, forward, weapon.reach);
            Hittable.Swing(motor.transform.position, forward, weapon.reach, weapon.halfAngle);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                if (i >= Combatant.All.Count) continue;
                var c = Combatant.All[i];
                if (c.Team != Team.Wild || !c.Targetable) continue;
                Vector3 to = c.transform.position - motor.transform.position;
                if (Mathf.Abs(to.y) > weapon.reach + c.Radius) continue;
                to.y = 0f;
                if (to.magnitude > weapon.reach + c.Radius || Vector3.Angle(forward, to) > weapon.halfAngle) continue;
                striker.Strike(c);
            }
        }
    }
}
