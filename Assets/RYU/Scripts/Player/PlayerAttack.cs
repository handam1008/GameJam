using UnityEngine;

namespace TinyWorld
{
    public class PlayerAttack : IInputListener, IControllable
    {
        const float LungeRange = 3f;
        const float ShotSpeed = 30f;
        const float ComboSeconds = 1.1f;
        const float CloseReach = 3.4f, CloseAngle = 75f;

        IAttackInput input;
        IMotor motor;
        IRider rider;
        IStriker striker;
        ISupplies supplies;
        PlayerNet net;
        PlayerAim aim;
        bool held;
        int cut;
        float lastCut;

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
            if (weapon.Far && !aimed && Tap(weapon, here)) return;
            float range = weapon.reach + (weapon.Far ? 0f : LungeRange);
            var enemy = aimed && Vector3.Distance(aimed.transform.position, here) < range + aimed.Radius ? aimed
                : Combatant.Nearest(here, range, c => c.Team == Team.Wild);
            motor.Face(enemy ? enemy.transform.position - here : aim.Forward, 100f);
            switch (weapon.style)
            {
                case WeaponStyle.Sling: Sling(weapon, enemy); break;
                case WeaponStyle.Sword: Slash(weapon); break;
                case WeaponStyle.Wand: net.Swing(weapon.interval, () => Cast(weapon, enemy)); break;
                default:
                    net.Swing(weapon.interval, weapon.shoots ? (System.Action)null : () => Hit(weapon, weapon.reach, weapon.halfAngle, 1f));
                    if (weapon.shoots) Shoot(enemy, weapon.reach);
                    break;
            }
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
        }

        // 쏘는 무기를 들었어도 코앞의 버섯 북과 낙엽 더미는 휘둘러 친다
        bool Tap(Weapon weapon, Vector3 here)
        {
            Vector3 forward = Vector3.ProjectOnPlane(aim.Forward, Vector3.up);
            if (!Hittable.Swing(here, forward, CloseReach, CloseAngle)) return false;
            motor.Face(forward, 100f);
            net.Swing(weapon.interval, null);
            Fx.Slash(motor.Center, forward, CloseReach, Palette.Cream);
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
            return true;
        }

        // 새총: 빛나는 돌을 휘어 던진다. 맞은 돌은 옆 달팽이에게 튕긴다.
        void Sling(Weapon weapon, Combatant enemy)
        {
            net.Swing(weapon.interval, null);
            Vector3 from = motor.Center + motor.transform.forward * 0.7f + Vector3.up * 0.25f;
            striker.Launch(ShotKind.Stone, from, aim.Forward, 1f, enemy);
            Fx.Flash(from, Palette.Gold, 1f, 0.1f);
        }

        // 검: 왼쪽, 오른쪽, 그리고 한 바퀴 돌며 불길을 날린다
        void Slash(Weapon weapon)
        {
            cut = Time.time - lastCut < ComboSeconds ? (cut + 1) % 3 : 0;
            lastCut = Time.time;
            if (cut < 2)
            {
                net.Swing(weapon.interval, () => Hit(weapon, weapon.reach, weapon.halfAngle, 1f), cut == 0 ? 1f : -1f);
                return;
            }
            net.Swing(weapon.interval * 1.8f, () =>
            {
                Vector3 forward = motor.transform.forward, flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
                Hit(weapon, weapon.reach + 0.8f, 180f, 1.5f);
                for (int i = 1; i < 3; i++) Fx.Slash(motor.Center, Quaternion.Euler(0f, i * 120f, 0f) * forward, weapon.reach, Palette.Fire);
                Fx.Ring(motor.transform.position, Palette.Fire, weapon.reach, 0.4f);
                striker.Launch(ShotKind.Wave, motor.Center + flat, flat, 0.8f, null);
                Sfx.Play(Sound.Fire, 0.6f, 0.1f, 1.2f);
                Feel.Shake(0.12f);
            }, 1f, true);
            Sfx.Play(Sound.StrongHit, 0.35f, 0.1f, 1.5f);
        }

        // 마법봉: 끝까지 따라가 터지는 물방울을 띄운다
        void Cast(Weapon weapon, Combatant enemy)
        {
            Vector3 from = motor.Center + motor.transform.forward * 0.9f + Vector3.up * 0.7f;
            striker.Launch(ShotKind.Orb, from, enemy != null ? enemy.Center - from : aim.Forward, 1f, enemy);
            Fx.Flash(from, Palette.Water, 1.8f, 0.16f);
            Fx.Ring(motor.transform.position, Palette.Water, 1.4f, 0.35f);
            Sfx.Play(Sound.Beam, 0.4f, 0.08f, 1.3f);
        }

        void Shoot(Combatant enemy, float range)
        {
            Vector3 from = motor.Center + motor.transform.forward * 0.8f;
            striker.Shoot(from, enemy != null ? enemy.Center - from : aim.Forward, ShotSpeed, range, enemy);
            Fx.Flash(from, Palette.Cream, 1.6f, 0.12f);
            Fx.Dust(from, 4);
        }

        void Hit(Weapon weapon, float reach, float halfAngle, float share)
        {
            Vector3 forward = motor.transform.forward;
            Fx.Slash(motor.Center, forward, reach, weapon.style == WeaponStyle.Sword ? Palette.Fire : Palette.Cream);
            Hittable.Swing(motor.transform.position, forward, reach, halfAngle);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                if (i >= Combatant.All.Count) continue;
                var c = Combatant.All[i];
                if (c.Team != Team.Wild || !c.Targetable) continue;
                Vector3 to = c.transform.position - motor.transform.position;
                if (Mathf.Abs(to.y) > reach + c.Radius) continue;
                to.y = 0f;
                if (to.magnitude > reach + c.Radius || Vector3.Angle(forward, to) > halfAngle) continue;
                striker.Strike(c, share);
            }
        }
    }
}
