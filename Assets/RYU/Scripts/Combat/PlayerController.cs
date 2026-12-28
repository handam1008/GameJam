using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyWorld
{
    public class PlayerController : Combatant
    {
        public float maxHp = 120f;
        public float moveSpeed = 7f;
        public float dodgeSpeed = 17f;
        public float swingDamage = 14f;
        public float swingInterval = 0.45f;
        public float swingReach = 3.4f;
        public float catchReach = 5f;
        public float hpPerLevel = 10f;
        public float damagePerLevel = 1f;
        public float scoopInterval = 0.4f;
        public Transform model;
        public ThirdPersonCamera view;

        const float DodgeSeconds = 0.28f;
        const float SwingSeconds = 0.32f;
        const float SwingHalfAngle = 75f;

        public Combatant FocusTarget { get; private set; }
        public readonly Growth Growth = new Growth();

        IShrinkable catching;
        Creature covering;
        bool NetBusy => covering != null && covering.Covered;
        float swingLeft, hitLeft, dodgeLeft, dodgeCooldown, scoopLeft;
        Vector3 dodgeDirection;
        float swing, stepLeft, runBlend, dodgeSpin;
        Transform net;
        Quaternion netRest;

        void Awake()
        {
            Team = Team.Player;
            Label = "채집가";
            MaxHp = Hp = maxHp;
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Net") net = t;
            if (net != null) netRest = net.localRotation;
        }

        public void HealFull() => Hp = MaxHp;
        public void Heal(float ratio) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * ratio);

        public bool GainExp(int amount)
        {
            int levels = Growth.Gain(amount);
            if (levels == 0) return false;
            MaxHp += hpPerLevel * levels;
            if (!IsDown) HealFull();
            return true;
        }

        void Update()
        {
            swingLeft -= Time.deltaTime;
            dodgeCooldown -= Time.deltaTime;
            scoopLeft -= Time.deltaTime;
            Animate();
            if (net != null) net.gameObject.SetActive(!NetBusy);
            if (hitLeft > 0f && (hitLeft -= Time.deltaTime) <= 0f)
            {
                if (catching != null) CatchHit(); else SwingHit();
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!GameManager.Instance.CanControl || keyboard == null || mouse == null)
            {
                Move(Vector3.zero);
                return;
            }

            UpdateMovement(keyboard);
            if (keyboard.eKey.isPressed) Scoop();
            if (mouse.rightButton.isPressed) Catch();
            if (mouse.leftButton.isPressed) Swing();
            if (keyboard.rKey.wasPressedThisFrame) GameManager.Instance.UseAllySkill();
            if (keyboard.qKey.wasPressedThisFrame) GameManager.Instance.RecallAlly();
            for (int i = 0; i < Vivarium.Capacity; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) GameManager.Instance.SummonSlot(i);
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

        void Animate()
        {
            Vector3 velocity = Body.velocity;
            velocity.y = 0f;
            runBlend = Mathf.MoveTowards(runBlend, Mathf.Clamp01(velocity.magnitude / moveSpeed), 6f * Time.deltaTime);
            swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime / SwingSeconds);
            float reach = Mathf.Sin(swing * Mathf.PI);
            if (net != null) net.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-95f, 75f, swing) * reach, 0f) * netRest * Quaternion.Euler(reach * 82f, 0f, 0f);
            dodgeSpin = Mathf.MoveTowards(dodgeSpin, 0f, 2.8f * Time.deltaTime);
            float cycle = Time.time * 11f;
            float breathe = Mathf.Sin(Time.time * 2.4f) * 0.02f * (1f - runBlend);
            model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(cycle)) * 0.13f * runBlend);
            model.localRotation = Quaternion.Euler(runBlend * 11f + reach * 9f + Ease.OutCubic(1f - dodgeSpin) * 360f, reach * (swing - 0.5f) * 50f, Mathf.Sin(cycle) * 4f * runBlend);
            model.localScale = new Vector3(1f - breathe, 1f + breathe, 1f - breathe);
            stepLeft -= Time.deltaTime;
            if (runBlend < 0.5f || stepLeft > 0f || !Body.isGrounded) return;
            stepLeft = 0.29f;
            Fx.Dust(transform.position, 2);
        }

        public void Swing()
        {
            if (swingLeft > 0f || NetBusy) return;
            swingLeft = swingInterval;
            swing = 1f;
            hitLeft = SwingSeconds * 0.4f;

            var aimed = AimedEnemy();
            if (aimed != null) FocusTarget = aimed;
            var near = Nearest(transform.position, swingReach + 3f, c => c.Team == Team.Wild);
            var enemy = aimed != null && Vector3.Distance(aimed.transform.position, transform.position) < swingReach + 3f + aimed.Radius ? aimed : near;
            Face(enemy != null ? enemy.transform.position - transform.position : view.transform.forward, 100f);
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
        }

        void SwingHit()
        {
            Fx.Flash(Center + transform.forward * 1.6f, Palette.Cream, 1.6f, 0.12f);
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var c = All[i];
                if (c.Team != Team.Wild || !c.Targetable) continue;
                Vector3 to = c.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > swingReach + c.Radius || Vector3.Angle(transform.forward, to) > SwingHalfAngle) continue;
                c.TakeDamage(swingDamage + damagePerLevel * (Growth.Level - 1), Element.None, this);
            }
        }

        public void Scoop()
        {
            if (scoopLeft > 0f) return;
            scoopLeft = scoopInterval;
            swing = Mathf.Max(swing, 0.6f);
            GameManager.Instance.Scoop(transform.position + transform.forward * 0.8f + Vector3.up * 0.4f);
        }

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

        public IShrinkable AimedShrinkable()
        {
            IShrinkable best = null;
            float bestScore = float.MaxValue;
            foreach (var c in All)
                if (c is IShrinkable s && c.Team == Team.Wild && c.Targetable) Consider(s, ref best, ref bestScore);
            foreach (var p in ShrinkableProp.All) Consider(p, ref best, ref bestScore);
            return best;
        }

        void Consider(IShrinkable s, ref IShrinkable best, ref float bestScore)
        {
            float reach = catchReach + (s is Combatant c ? c.Radius : 0f);
            if (Vector3.Distance(s.transform.position, transform.position) > reach) return;
            float angle = AimAngle(s.Center);
            if (angle > 45f) return;
            float score = angle + (s.CanShrink(out _) ? 0f : 60f);
            if (score >= bestScore) return;
            bestScore = score;
            best = s;
        }

        float AimAngle(Vector3 point) => Vector3.Angle(view.transform.forward, point - view.transform.position);

        public void Catch()
        {
            if (swingLeft > 0f || NetBusy) return;
            swingLeft = swingInterval;
            swing = 1f;
            Sfx.Play(Sound.Dodge, 0.6f, 0.15f);
            var target = AimedShrinkable();
            Face(target != null ? target.Center - Center : view.transform.forward, 100f);
            if (target == null) return;
            catching = target;
            hitLeft = SwingSeconds * 0.4f;
        }

        void CatchHit()
        {
            var target = catching;
            catching = null;
            var behaviour = (MonoBehaviour)target;
            if (behaviour == null || !behaviour.enabled) return;
            Fx.Flash(target.Center, Palette.Cream, 1.6f, 0.12f);
            if (target.CanShrink(out string reason))
            {
                covering = target as Creature;
                target.Shrink();
                return;
            }
            Sfx.Play(Sound.Deny);
            GameUI.Instance.Toast(reason);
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
