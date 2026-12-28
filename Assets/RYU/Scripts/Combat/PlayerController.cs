using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    public class PlayerController : Combatant
    {
        public float maxHp = 120f;
        public float moveSpeed = 7f;
        public float dodgeSpeed = 17f;
        public float shotDamage = 8f;
        public float shotInterval = 0.33f;
        public float shrinkRange = 13f;
        public Transform model;
        public Transform staffTip;
        public JarView backJar;
        public ThirdPersonCamera view;

        const float DodgeSeconds = 0.28f;

        /// 최근에 공격했거나 조준 중인 적. 함께 싸우는 생물이 이 적을 노린다.
        public Combatant FocusTarget { get; private set; }

        float shotLeft, dodgeLeft, dodgeCooldown, shrinkLeft;
        Vector3 dodgeDirection;
        float recoil, stepLeft, runBlend, dodgeSpin;

        void Awake()
        {
            Team = Team.Player;
            Label = "마법사";
            MaxHp = Hp = maxHp;
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
        }

        public void HealFull() => Hp = MaxHp;
        public void Heal(float ratio) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * ratio);

        void Update()
        {
            shotLeft -= Time.deltaTime;
            dodgeCooldown -= Time.deltaTime;
            shrinkLeft -= Time.deltaTime;
            Animate();

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!GameManager.Instance.CanControl || keyboard == null || mouse == null)
            {
                Move(Vector3.zero);
                return;
            }

            UpdateMovement(keyboard);
            if (keyboard.eKey.wasPressedThisFrame) { GameManager.Instance.Interact(); return; }
            if (GameManager.Instance.InsideVivarium) return;

            if (mouse.leftButton.isPressed) Shoot();
            if (keyboard.fKey.wasPressedThisFrame) TryShrink();
            if (keyboard.rKey.wasPressedThisFrame) GameManager.Instance.UseAllySkill();
            if (keyboard.qKey.wasPressedThisFrame) GameManager.Instance.RecallAlly();
            for (int i = 0; i < Vivarium.Capacity; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) GameManager.Instance.Summon(i);
        }

        void UpdateMovement(Keyboard keyboard)
        {
            var input = new Vector3(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f), 0f,
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            Vector3 direction = Quaternion.Euler(0f, view.Yaw, 0f) * input.normalized;

            if (keyboard.spaceKey.wasPressedThisFrame && dodgeCooldown <= 0f)
            {
                dodgeDirection = direction.sqrMagnitude > 0f ? direction : transform.forward;
                dodgeLeft = DodgeSeconds;
                dodgeCooldown = 0.8f;
                dodgeSpin = 1f;
                Sfx.Play(Sound.Dodge);
                Fx.Dust(transform.position, 8);
                Feel.Kick(6f);
            }

            if (dodgeLeft > 0f)
            {
                dodgeLeft -= Time.deltaTime;
                Face(dodgeDirection, 30f);
                Move(dodgeDirection * dodgeSpeed);
                Fx.Trail(Center + Vector3.up * Random.Range(-0.6f, 0.6f), Palette.Magic, 0.6f);
                return;
            }
            Face(direction);
            Move(direction * moveSpeed);
        }

        /// 달리기, 숨쉬기, 지팡이 반동, 구르기. 전용 애니메이션이 생기면 이 함수만 바꾸면 된다.
        void Animate()
        {
            Vector3 velocity = Body.velocity;
            velocity.y = 0f;
            runBlend = Mathf.MoveTowards(runBlend, Mathf.Clamp01(velocity.magnitude / moveSpeed), 6f * Time.deltaTime);
            recoil = Mathf.MoveTowards(recoil, 0f, 5f * Time.deltaTime);
            dodgeSpin = Mathf.MoveTowards(dodgeSpin, 0f, 2.8f * Time.deltaTime);
            float cycle = Time.time * 11f;
            float breathe = Mathf.Sin(Time.time * 2.4f) * 0.02f * (1f - runBlend);
            model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(cycle)) * 0.13f * runBlend);
            model.localRotation = Quaternion.Euler(runBlend * 11f - recoil * 13f + Ease.OutCubic(1f - dodgeSpin) * 360f, 0f, Mathf.Sin(cycle) * 4f * runBlend);
            model.localScale = new Vector3(1f - breathe, 1f + breathe, 1f - breathe);
            stepLeft -= Time.deltaTime;
            if (runBlend < 0.5f || stepLeft > 0f || !Body.isGrounded) return;
            stepLeft = 0.29f;
            Fx.Dust(transform.position, 2);
        }

        public void Shoot()
        {
            if (shotLeft > 0f) return;
            shotLeft = shotInterval;

            var enemy = AimedEnemy();
            if (enemy != null) FocusTarget = enemy;
            Vector3 aimPoint = enemy != null ? enemy.Center : view.transform.position + view.transform.forward * 40f;
            Vector3 direction = aimPoint - staffTip.position;
            Face(direction, 100f);
            recoil = 1f;
            Fx.Flash(staffTip.position, Palette.Magic, 1.1f, 0.12f);
            Sfx.Play(Sound.Shoot, 0.55f, 0.12f);
            Projectile.Launch(this, staffTip.position, direction, 26f, shotDamage, Element.None, enemy);
        }

        /// 화면 중앙에 가장 가까운 적
        public Combatant AimedEnemy()
        {
            Combatant best = null;
            float bestAngle = 9f;
            foreach (var c in All)
            {
                if (c.Team != Team.Wild || !c.Targetable) continue;
                if (Vector3.Distance(c.transform.position, transform.position) > 32f) continue;
                float angle = AimAngle(c.Center);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = c;
            }
            return best;
        }

        /// 축소 마법이 향할 대상. 줄일 수 있는 것을 먼저 고른다.
        public IShrinkable AimedShrinkable()
        {
            IShrinkable best = null;
            float bestScore = float.MaxValue;
            foreach (var c in All)
                if (c is IShrinkable s && c.Team == Team.Wild) Consider(s, ref best, ref bestScore);
            foreach (var p in ShrinkableProp.All) Consider(p, ref best, ref bestScore);
            return best;
        }

        void Consider(IShrinkable s, ref IShrinkable best, ref float bestScore)
        {
            float reach = shrinkRange + (s is Combatant c ? c.Radius : 0f);
            if (Vector3.Distance(s.transform.position, transform.position) > reach) return;
            float angle = AimAngle(s.Center);
            if (angle > 20f) return;
            float score = angle + (s.CanShrink(out _) ? 0f : 30f);
            if (score >= bestScore) return;
            bestScore = score;
            best = s;
        }

        float AimAngle(Vector3 point) => Vector3.Angle(view.transform.forward, point - view.transform.position);

        public void TryShrink()
        {
            if (shrinkLeft > 0f) return;
            shrinkLeft = 0.5f;
            var target = AimedShrinkable();
            if (target == null || !target.CanShrink(out _)) Sfx.Play(Sound.Deny);
            if (target == null) { GameUI.Instance.Toast("축소할 대상을 화면 가운데에 두세요"); return; }
            if (!target.CanShrink(out string reason)) { GameUI.Instance.Toast(reason); return; }
            target.Shrink();
        }

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            if (dodgeLeft > 0f || !GameManager.Instance.CanTakeDamage) return;
            base.TakeDamage(amount, element, source);
        }

        protected override void ShowHit(Element element, float multiplier)
        {
            flash.Play();
            Fx.Impact(Center, ElementChart.Color(element), false);
            Sfx.Play(Sound.Hurt);
            Feel.Shake(0.35f);
            GameUI.Instance.HurtFlash();
        }

        protected override void OnDown() => GameManager.Instance.OnPlayerDown();
    }
}
