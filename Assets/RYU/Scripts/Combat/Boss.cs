using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 최종 보스. 보호막은 상성이 맞는 생물의 공격으로만 깎인다.
    public class Boss : Combatant, IShrinkable
    {
        public const float CaptureHpRatio = 0.15f;
        static readonly Element[] ShieldOrder = { Element.Fire, Element.Earth };

        public float maxHp = 900f;
        public float maxShield = 250f;
        public float attackInterval = 2.3f;
        public float slamRadius = 6f;
        public Transform arenaCenter;
        public float arenaRadius = 26f;
        public Renderer shieldRenderer;
        public Transform model;

        public float Shield { get; private set; }
        public float ShieldRatio => Shield / maxShield;
        public bool HasShield => Shield > 0f;
        public bool Weakened => !HasShield && shieldIndex == ShieldOrder.Length - 1 && HpRatio <= CaptureHpRatio;
        public bool Engaged { get; private set; }
        public Element ShieldElement => Element;

        int shieldIndex;
        int pattern;
        float attackLeft;
        float shieldHintLeft;
        Vector3 spawn;
        Transform flapL, flapR;
        Quaternion restL, restR;
        float raise;      // 날개막을 펼친 정도 (내려치기 예고)
        float kneel;
        float shieldHit;
        float stepLeft;
        MaterialPropertyBlock shieldBlock;

        void Start()
        {
            Label = "거대 군소";
            Team = Team.Wild;
            spawn = transform.position;
            shieldBlock = new MaterialPropertyBlock();
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
            // 모델에 FlapL, FlapR이 있으면 펄럭인다. 없어도 동작한다.
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "FlapL") { flapL = t; restL = t.localRotation; }
                if (t.name == "FlapR") { flapR = t; restR = t.localRotation; }
            }
            ResetFight();
        }

        void ResetFight()
        {
            StopAllCoroutines();
            Engaged = false;
            MaxHp = Hp = maxHp;
            Teleport(spawn);
            RaiseShield(0);
        }

        void RaiseShield(int index)
        {
            shieldIndex = index;
            Element = ShieldOrder[index];
            Shield = maxShield;
            shieldRenderer.enabled = true;
            Color color = ElementChart.Color(Element);
            shieldRenderer.material.SetColor("_BaseColor", color.Alpha(0.1f));
            shieldRenderer.material.SetColor("_RimColor", color.Bright(1.9f).Alpha(0.85f));
            if (!Engaged) return;
            Fx.Burst(Center, color, 60, 12f);
            Fx.Ring(transform.position, color, 14f, 0.8f);
            Sfx.Play(Sound.Roar);
            Feel.Shake(0.8f);
        }

        void Update()
        {
            shieldHintLeft -= Time.deltaTime;
            Animate();
            var player = GameManager.Instance.player;
            bool playerInside = !GameManager.Instance.InsideVivarium
                && Vector3.Distance(player.transform.position, arenaCenter.position) < arenaRadius;

            if (!Engaged)
            {
                if (playerInside)
                {
                    Engaged = true;
                    attackLeft = 3f;
                    Sfx.Play(Sound.Roar);
                    Feel.Shake(1f);
                    Fx.Ring(transform.position, Palette.Gold, 22f, 1.1f);
                    Fx.Dust(transform.position, 40);
                    GameUI.Instance.Banner("거대 군소", "보랏빛 먹물을 뿜는 바다의 주인");
                    GameUI.Instance.Toast($"보호막은 {ElementChart.Name(ElementChart.CounterOf(Element))} 달팽이로만 깰 수 있습니다!");
                }
                return;
            }
            if (!playerInside) { ResetFight(); return; }

            var target = Nearest(transform.position, 60f, c => c.Team == Team.Player);
            if (target == null || Weakened) { Move(Vector3.zero); return; }

            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            Face(to, 4f);
            bool walking = to.magnitude > 9f;
            Move(walking ? to.normalized * 2.5f : Vector3.zero);
            stepLeft -= Time.deltaTime;
            if (walking && stepLeft <= 0f)
            {
                stepLeft = 0.75f;
                Fx.Dust(transform.position, 12);
                Feel.Shake(0.18f);
                Sfx.Play(Sound.Slam, 0.25f);
            }

            attackLeft -= Time.deltaTime;
            if (attackLeft > 0f) return;
            attackLeft = attackInterval;
            switch (pattern++ % 3)
            {
                case 0: Volley(target); break;
                case 1: Ring(); break;
                default: StartCoroutine(Slam(target.transform.position)); break;
            }
        }

        void Animate()
        {
            raise = Mathf.MoveTowards(raise, 0f, 1.1f * Time.deltaTime);
            kneel = Mathf.MoveTowards(kneel, Weakened ? 1f : 0f, 1.6f * Time.deltaTime);
            shieldHit = Mathf.MoveTowards(shieldHit, 0f, 4f * Time.deltaTime);
            float idle = Mathf.Sin(Time.time * 1.6f);
            float lift = Mathf.Sin(Mathf.Clamp01(raise) * Mathf.PI);
            float open = lift * 55f + idle * 9f;
            if (flapL != null) flapL.localRotation = restL * Quaternion.Euler(0f, 0f, open);
            if (flapR != null) flapR.localRotation = restR * Quaternion.Euler(0f, 0f, -open);
            // 내려치기 전에는 몸을 세우고, 지치면 옆으로 늘어진다.
            model.localPosition = new Vector3(0f, lift * 0.8f, 0f);
            model.localRotation = Quaternion.Euler(lift * -16f, 0f, kneel * 10f + (Weakened ? Mathf.Sin(Time.time * 5f) * 2.5f : 0f));
            model.localScale = new Vector3(1f, 1f - kneel * 0.18f + idle * 0.02f, 1f);
            if (Weakened && Random.value < 14f * Time.deltaTime) Fx.Trail(Center + Random.onUnitSphere * 2.5f, Palette.Gold, 0.6f);

            shieldBlock.SetFloat("_Hit", shieldHit);
            shieldRenderer.SetPropertyBlock(shieldBlock);
        }

        void Volley(Combatant target)
        {
            Vector3 aim = target.Center - Center;
            raise = 0.45f;
            Fx.Flash(Center, ElementChart.Color(Element), 6f, 0.25f);
            Sfx.Play(Sfx.Of(Element), 0.6f);
            for (int i = -1; i <= 1; i++)
                Projectile.Launch(this, Center, Quaternion.Euler(0f, i * 12f, 0f) * aim, 15f, 12f, Element);
        }

        void Ring()
        {
            Vector3 from = transform.position + Vector3.up;
            raise = 0.45f;
            Fx.Ring(from, ElementChart.Color(Element), 8f, 0.5f);
            Fx.Burst(Center + Vector3.up * 1.5f, Palette.Magic, 40, 9f); // 먹물
            Sfx.Play(Sfx.Of(Element), 0.8f);
            Feel.Shake(0.3f);
            for (int i = 0; i < 16; i++)
                Projectile.Launch(this, from, Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, 10f, 10f, Element);
        }

        IEnumerator Slam(Vector3 position)
        {
            position.y = arenaCenter.position.y + 0.05f;
            Fx.Circle(position, Palette.Danger, slamRadius, 1.25f);
            Fx.Ring(position, Palette.Danger, slamRadius, 1.1f);
            Sfx.Play(Sound.Warning);
            raise = 1.1f;
            yield return new WaitForSeconds(1.1f);
            Fx.Skill(Element, position, slamRadius);
            Fx.Ring(position, Palette.Cream, slamRadius * 2f, 0.7f);
            Fx.Dust(position, 30);
            Sfx.Play(Sound.Slam);
            Feel.Shake(0.9f);
            DamageArea(position, slamRadius, 28f, Element, Team.Player, this);
        }

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            if (!Engaged) return;
            if (HasShield)
            {
                if (element != ElementChart.CounterOf(Element))
                {
                    shieldHit = Mathf.Max(shieldHit, 0.35f);
                    Sfx.Play(Sound.ShieldBlock, 0.6f);
                    if (shieldHintLeft > 0f) return;
                    shieldHintLeft = 4f;
                    GameUI.Instance.Toast($"막혔다! {ElementChart.Name(ElementChart.CounterOf(Element))} 달팽이가 필요합니다");
                    return;
                }
                float damage = amount * ElementChart.Strong;
                Shield = Mathf.Max(0f, Shield - damage);
                shieldHit = 1f;
                ShowHit(element, ElementChart.Strong);
                Fx.DamageText(Center + Vector3.up * 2f, damage, ElementChart.Strong);
                if (!HasShield)
                {
                    shieldRenderer.enabled = false;
                    Fx.Burst(Center, ElementChart.Color(Element), 110, 17f);
                    Fx.Ring(transform.position, ElementChart.Color(Element), 18f, 0.9f);
                    Fx.Flash(Center, Palette.Cream, 16f, 0.4f);
                    Sfx.Play(Sound.ShieldBreak, 1f, 0f);
                    Feel.HitStop(0.2f);
                    Feel.Shake(1f);
                    Feel.Kick(9f);
                    GameUI.Instance.Banner("보호막 파괴!", "지금이다, 총공격!");
                }
                return;
            }

            // 그물로만 끝낼 수 있도록 체력은 1 아래로 내려가지 않는다.
            float before = Hp;
            float dealt = amount * ElementChart.Multiplier(element, Element);
            ShowHit(element, ElementChart.Multiplier(element, Element));
            bool secondShieldPending = shieldIndex < ShieldOrder.Length - 1;
            Hp = Mathf.Max(secondShieldPending ? MaxHp * 0.5f : 1f, Hp - dealt);
            Fx.DamageText(Center + Vector3.up * 2f, before - Hp, ElementChart.Multiplier(element, Element));

            if (secondShieldPending && HpRatio <= 0.5f)
            {
                RaiseShield(shieldIndex + 1);
                GameUI.Instance.Toast($"새 보호막! 이번엔 {ElementChart.Name(ElementChart.CounterOf(Element))} 달팽이가 필요합니다");
            }
            else if (Weakened && before / MaxHp > CaptureHpRatio)
            {
                Feel.HitStop(0.2f);
                Feel.Shake(1f);
                GameUI.Instance.Banner("군소가 지쳤다", "우클릭으로 그물을 던지세요!");
            }
        }

        protected override void OnDown() { }

        public bool CanShrink(out string reason)
        {
            reason = Weakened ? null : HasShield ? "보호막이 그물을 튕겨냅니다" : "군소가 아직 버티고 있습니다";
            return Weakened;
        }

        public void Shrink()
        {
            StopAllCoroutines();
            enabled = false;
            Vector3 center = Center;
            Body.enabled = false;
            shieldRenderer.enabled = false;
            var game = GameManager.Instance;
            game.BeginEnding();
            Feel.Shake(1f);
            Fx.ShrinkInto(transform, center, 4f, game.PlayEnding);
        }
    }
}
