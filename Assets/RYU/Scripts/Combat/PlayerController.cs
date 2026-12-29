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
        public float damagePerLevel = 2f;
        public float jumpSpeed = 9.4f;
        public float rideSpeed = 12.5f;
        public float climbSpeed = 5f;
        public float scoopInterval = 0.4f;
        public Transform model;
        public ThirdPersonCamera view;

        const float DodgeSeconds = 0.28f;
        const float SwingSeconds = 0.32f;
        const float SwingHalfAngle = 75f;
        const float WalkableSlope = 0.62f;
        const float CoyoteSeconds = 0.12f;
        const float SwimScale = 0.6f;

        public Combatant FocusTarget { get; private set; }
        public Growth Growth { get; private set; } = new Growth();

        IShrinkable catching;
        Creature covering;
        public float Attack => swingDamage + damagePerLevel * (Growth.Level - 1);
        bool NetBusy => covering != null && covering.Covered;
        public Creature Mount { get; private set; }
        public float RunBlend => runBlend;
        float airTime, squash, airSpeed;
        Vector3 slope = Vector3.up;
        public bool Grounded => Body.isGrounded;
        bool OnSteep => !Swimming && Body.isGrounded && slope.y < WalkableSlope;
        float swingLeft, hitLeft, dodgeLeft, dodgeCooldown, scoopLeft;
        Vector3 dodgeDirection;
        float swing, stepLeft, runBlend, dodgeSpin, swimBlend;
        Transform net;
        GameObject netRing, netCloth;
        Quaternion netRest;

        void Awake()
        {
            Team = Team.Player;
            Label = "채집가";
            Body.excludeLayers = 1 << WorldLayout.ShoreLayer;
            MaxHp = Hp = maxHp;
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Net") net = t;
            netRest = net.localRotation;
            netRing = net.Find("Torus").gameObject;
            netCloth = net.Find("Cone").gameObject;
        }

        public void Restore(int level, int exp)
        {
            Growth = new Growth(level, Growth.Max, exp);
            MaxHp = Hp = maxHp + hpPerLevel * (level - 1);
        }

        public void HealFull() => Hp = MaxHp;
        public void Heal(float ratio) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * ratio);

        public void Drain(float amount, float floor)
        {
            if (Hp <= MaxHp * floor) return;
            Hp = Mathf.Max(MaxHp * floor, Hp - amount);
            if (IsDown) OnDown();
        }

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
            ShowNet();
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
            if (keyboard.fKey.wasPressedThisFrame) ToggleRide();
            if (keyboard.gKey.wasPressedThisFrame) GameManager.Instance.EatCake();
            if (keyboard.eKey.wasPressedThisFrame && GameManager.Instance.UseLandmark()) scoopLeft = scoopInterval;
            else if (keyboard.eKey.isPressed) Scoop();
            if (Mount == null && mouse.rightButton.isPressed) Catch();
            if (Mount == null && mouse.leftButton.isPressed) Swing();
            if (keyboard.rKey.wasPressedThisFrame) GameManager.Instance.UseAllySkill();
            if (keyboard.qKey.wasPressedThisFrame) GameManager.Instance.RecallAlly();
            for (int i = 0; i < Vivarium.Capacity; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) GameManager.Instance.SummonSlot(i);
        }

        void ShowNet()
        {
            net.gameObject.SetActive(!NetBusy);
            bool any = GameManager.Instance.Workshop.AnyNet;
            netRing.SetActive(any);
            netCloth.SetActive(any);
        }

        void UpdateMovement(Keyboard keyboard)
        {
            var input = new Vector3(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f), 0f,
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            Vector3 direction = Quaternion.Euler(0f, view.Yaw, 0f) * input.normalized;

            if (keyboard.spaceKey.wasPressedThisFrame) Jump();
            if (keyboard.leftShiftKey.wasPressedThisFrame && dodgeCooldown <= 0f && Mount == null)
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
                Fx.Trail(Center + Vector3.up * Random.Range(-0.6f, 0.6f), Palette.Cream, 0.6f);
                return;
            }
            Walk(direction);
        }

        public void Walk(Vector3 direction)
        {
            var ladder = Mount == null ? Ladder.At(transform.position) : null;
            if (ladder != null && Vector3.Dot(direction, ladder.transform.forward) > 0.3f)
            {
                Face(ladder.transform.forward, 20f);
                fallSpeed = 0f;
                airTime = 0f;
                Body.Move((Vector3.up * climbSpeed + ladder.transform.forward * 1.5f) * Time.deltaTime);
                return;
            }
            if (ladder != null && direction == Vector3.zero && !Body.isGrounded && fallSpeed <= 0f)
            {
                fallSpeed = 0f;
                return;
            }
            Face(direction);
            var here = transform.position;
            bool windy = fallSpeed < 0f && WorldLayout.ElementAt(here) == Element.Wind;
            gravity = windy ? Gravity * 0.4f : Gravity;
            float speed = (Mount != null ? rideSpeed : moveSpeed) * GameManager.Instance.Hazards.SpeedScale * Pace * (Swimming ? SwimScale : 1f);
            Vector3 slide = OnSteep ? new Vector3(slope.x, 0f, slope.z).normalized * 7f : Vector3.zero;
            bool swam = Swimming;
            Move(direction * speed + slide);
            if (Swimming)
            {
                if (!swam && airSpeed < -4f) Splash();
                airTime = airSpeed = 0f;
                return;
            }
            Land();
        }

        void Splash()
        {
            var surface = new Vector3(transform.position.x, WorldLayout.WaterLevel, transform.position.z);
            Fx.Burst(surface, Palette.Wind, 18, 5f);
            Fx.Ring(surface, Palette.Cream, 2.4f, 0.6f);
            Sfx.Play(Sound.Water, 0.7f);
        }

        void Land()
        {
            if (Body.isGrounded)
            {
                if (airTime > 0.25f)
                {
                    squash = 1f;
                    Fx.Dust(transform.position, airSpeed < -12f ? 14 : 6);
                    Sfx.Play(Sound.Step, 0.9f);
                    if (airSpeed < -16f) Feel.Shake(0.25f);
                }
                airTime = 0f;
                return;
            }
            airTime += Time.deltaTime;
            airSpeed = fallSpeed;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.05f) slope = hit.normal;
        }

        public void Jump()
        {
            if (!Swimming && (airTime > CoyoteSeconds || OnSteep || fallSpeed > 0f)) return;
            fallSpeed = Mount != null ? jumpSpeed * 1.15f : jumpSpeed;
            airTime = CoyoteSeconds;
            squash = -1f;
            Fx.Dust(transform.position, 5);
            Sfx.Play(Sound.Jump, 0.6f);
        }

        bool AllyNear => GameManager.Instance.Ally != null && Vector3.Distance(GameManager.Instance.Ally.transform.position, transform.position) < 5f;
        public bool CanRide => Mount == null && AllyNear && GameManager.Instance.Ally.Level >= Creature.RideLevel && GameManager.Instance.Workshop.Count(Craft.Saddle) > 0;

        public void ToggleRide()
        {
            if (Mount != null) { Dismount(); return; }
            var ally = GameManager.Instance.Ally;
            if (!AllyNear) return;
            string reason = GameManager.Instance.Workshop.Count(Craft.Saddle) == 0 ? "안장이 없습니다. C로 만드세요"
                : ally.Level < Creature.RideLevel ? $"레벨 {Creature.RideLevel}부터 탈 수 있습니다" : null;
            if (reason != null)
            {
                Sfx.Play(Sound.Deny);
                GameUI.Instance.Toast(reason);
                return;
            }
            Mount = ally;
            ally.SetRidden(true);
            squash = -1f;
            Sfx.Play(Sound.Summon, 0.6f);
            Fx.Ring(transform.position, Palette.Cream, 2.5f);
        }

        public void Dismount()
        {
            if (Mount == null) return;
            Mount.SetRidden(false);
            Mount.Teleport(transform.position + transform.right * 1.6f + Vector3.up * 0.3f);
            Mount = null;
        }

        public void ForgetTarget(Combatant target)
        {
            if (FocusTarget == target) FocusTarget = null;
        }

        void Animate()
        {
            Vector3 velocity = Body.velocity;
            velocity.y = 0f;
            runBlend = Mathf.MoveTowards(runBlend, Mathf.Clamp01(velocity.magnitude / moveSpeed), 6f * Time.deltaTime);
            swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime / SwingSeconds);
            float reach = Mathf.Sin(swing * Mathf.PI);
            net.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-95f, 75f, swing) * reach, 0f) * netRest * Quaternion.Euler(reach * 82f, 0f, 0f);
            dodgeSpin = Mathf.MoveTowards(dodgeSpin, 0f, 2.8f * Time.deltaTime);
            float cycle = Time.time * 11f;
            float breathe = Mathf.Sin(Time.time * 2.4f) * 0.02f * (1f - runBlend);
            squash = Mathf.MoveTowards(squash, 0f, 5f * Time.deltaTime);
            bool riding = Mount != null;
            swimBlend = Mathf.MoveTowards(swimBlend, Swimming && !riding ? Mathf.Clamp01(runBlend * 2f) : 0f, 4f * Time.deltaTime);
            float lift = (riding ? Mount.SaddleHeight - 0.35f : 0f) + swimBlend * 0.85f;
            model.localPosition = Vector3.up * (lift - Body.skinWidth + Mathf.Abs(Mathf.Sin(cycle)) * (riding ? 0.07f : 0.13f) * runBlend) + Vector3.back * (swimBlend * 0.8f);
            model.localRotation = Quaternion.Euler(runBlend * (riding ? 5f : 11f) + swimBlend * 62f + reach * 9f + Ease.OutCubic(1f - dodgeSpin) * 360f, reach * (swing - 0.5f) * 50f, Mathf.Sin(cycle) * 4f * runBlend);
            float press = squash * 0.18f - breathe;
            model.localScale = new Vector3(1f + press, 1f - press, 1f + press);
            stepLeft -= Time.deltaTime;
            if (runBlend < 0.5f || stepLeft > 0f) return;
            if (Swimming)
            {
                stepLeft = 0.45f;
                Fx.Ring(new Vector3(transform.position.x, WorldLayout.WaterLevel, transform.position.z), Palette.Cream.Alpha(0.6f), 1.3f, 0.7f);
                Sfx.Play(Sound.Water, 0.18f, 0.2f);
                return;
            }
            if (!Body.isGrounded) return;
            stepLeft = riding ? 0.2f : 0.29f;
            Fx.Dust(transform.position, riding ? 4 : 2);
            Sfx.Play(Sound.Step, 0.35f, 0.15f);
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
                c.TakeDamage(Attack, Element.None, this);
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
            if (target is Creature && !GameManager.Instance.Workshop.AnyNet)
            {
                Sfx.Play(Sound.Deny);
                GameUI.Instance.Toast("그물이 없습니다. C로 만드세요");
                return;
            }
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
