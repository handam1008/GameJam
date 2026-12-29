using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public partial class Boss : Combatant, IShrinkable
    {
        public const float CaptureHpRatio = 0.15f;
        const int BossLevel = 100;
        const float VolleyDamage = 75f, RingDamage = 95f, SlamDamage = 230f;
        const float ShotSpeed = 22f, WaveReach = 26f, WaveSeconds = 1.8f, LockSeconds = 0.5f;
        public const string BeatenKey = "beaten.Boss";
        const float ReturnSeconds = 600f;
        static readonly Element[] ShieldOrder = { Element.Fire, Element.Earth };

        public float maxHp = 12000f;
        public float maxShield = 4000f;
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
        public float CatchChance => 1f;
        public bool Away => Game.Notes.Has(BeatenKey) && Game.PlayTime < Game.Notes.Read(BeatenKey) + ReturnSeconds;
        static GameManager Game => GameManager.Instance;

        int shieldIndex;
        int pattern;
        Combatant target;
        float attackLeft;
        Vector3 spawn, size;
        Quaternion facing;
        Transform flapL, flapR;
        Quaternion restL, restR;
        float raise;
        float kneel;
        float shieldHit;
        float stepLeft;
        MaterialPropertyBlock shieldBlock;

        void Start()
        {
            Label = "거대 군소";
            Level = BossLevel;
            Team = Team.Wild;
            spawn = transform.position;
            size = transform.localScale;
            facing = transform.rotation;
            shieldBlock = new MaterialPropertyBlock();
            flash = gameObject.AddComponent<HitFlash>();
            flash.Bind(model);
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "FlapL") { flapL = t; restL = t.localRotation; }
                if (t.name == "FlapR") { flapR = t; restR = t.localRotation; }
            }
            ResetFight();
        }

        public void Refresh()
        {
            if (Away) Engaged = false;
            if (gameObject.activeSelf != Away) return;
            gameObject.SetActive(!Away);
            if (Away) return;
            enabled = true;
            transform.localScale = size;
            transform.rotation = facing;
            ResetFight();
        }

        static bool KeepsWounds => WildPower.KeepsWounds(BossLevel, Game.player.Level);

        void ResetFight()
        {
            Withdraw();
            MaxHp = Hp = maxHp;
            RaiseShield(0);
        }

        void Withdraw()
        {
            StopAllCoroutines();
            Engaged = false;
            target = null;
            sinceHit = 0f;
            Teleport(spawn);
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
            Animate();
            Aura();
            var player = GameManager.Instance.player;
            bool playerInside = !GameManager.Instance.VivariumOpen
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
                }
                return;
            }
            if (!playerInside)
            {
                if (KeepsWounds) Withdraw(); else ResetFight();
                return;
            }
            if (!KeepsWounds && !Weakened && Neglected() && (HpRatio < 1f || ShieldRatio < 1f))
            {
                Recover();
                RaiseShield(0);
            }

            // 세 가지 공격을 한 번씩 할 때까지는 한 상대만 노린다
            if (target == null || !target.Targetable || target.Team != Team.Player) target = Nearest(transform.position, 60f, c => c.Team == Team.Player);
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
            int turn = pattern++;
            if (Finale && turn % 2 == 1) { attackLeft += FinaleMove(target, turn / 2); return; }
            switch (turn % 3)
            {
                case 0: StartCoroutine(Volley(target)); break;
                case 1: StartCoroutine(Ring()); break;
                default:
                    StartCoroutine(Slam(target));
                    target = null;
                    break;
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
            model.localPosition = new Vector3(0f, lift * 0.8f, 0f);
            model.localRotation = Quaternion.Euler(lift * -16f, 0f, kneel * 10f + (Weakened ? Mathf.Sin(Time.time * 5f) * 2.5f : 0f));
            model.localScale = new Vector3(1f, 1f - kneel * 0.18f + idle * 0.02f, 1f);
            if (Weakened && Random.value < 14f * Time.deltaTime) Fx.Trail(Center + Random.onUnitSphere * 2.5f, Palette.Gold, 0.6f);

            shieldBlock.SetFloat("_Hit", shieldHit);
            shieldRenderer.SetPropertyBlock(shieldBlock);
        }

        IEnumerator Volley(Combatant target)
        {
            raise = 0.45f;
            Fx.Flash(Center, ElementChart.Color(Element), 6f, 0.4f);
            Sfx.Play(Sound.Warning, 0.6f);
            yield return new WaitForSeconds(0.45f);
            for (int i = 0; i < 3; i++)
            {
                if (!target.Targetable) yield break;
                float reach = Vector3.Distance(target.Center, Center);
                Vector3 aim = target.Ahead(reach / ShotSpeed) + (target.Center - target.transform.position) - Center;
                Fx.Flash(Center, ElementChart.Color(Element), 4f, 0.2f);
                Sfx.Play(Sfx.Of(Element), 0.6f);
                Projectile.Launch(this, Center, aim, ShotSpeed, VolleyDamage, Element);
                yield return new WaitForSeconds(0.45f);
            }
        }

        IEnumerator Ring()
        {
            var color = ElementChart.Color(Element);
            raise = 0.6f;
            Fx.Warn(transform.position, Radius + 3f, 0.6f, Palette.Danger);
            Sfx.Play(Sound.Warning, 0.8f);
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < (Finale ? 2 : 1); i++)
            {
                StartCoroutine(BossBrain.Wave(this, transform.position, WaveReach, WaveSeconds, RingDamage, Element, color, Palette.Cream));
                Sfx.Play(Sound.Slam);
                Feel.Shake(0.4f);
                yield return new WaitForSeconds(0.7f);
            }
        }

        IEnumerator Slam(Combatant target)
        {
            Vector3 position = Vector3.zero;
            raise = 1.1f;
            Sfx.Play(Sound.Warning, 0.6f);
            for (float t = 0f, mark = 0f; t < 0.7f; t += Time.deltaTime)
            {
                position = target.transform.position;
                position.y = arenaCenter.position.y + 0.05f;
                if (t >= mark)
                {
                    mark += 0.08f;
                    Fx.Circle(position, Palette.Danger.Alpha(0.3f), slamRadius, 0.12f);
                }
                yield return null;
            }
            Fx.Circle(position, Palette.Danger, slamRadius, LockSeconds + 0.1f);
            Fx.Ring(position, Palette.Danger, slamRadius, LockSeconds);
            Sfx.Play(Sound.Warning, 1f, 0f, 1.4f);
            yield return new WaitForSeconds(LockSeconds);
            Fx.Skill(Element, position, slamRadius);
            Fx.Ring(position, Palette.Cream, slamRadius * 2f, 0.7f);
            Fx.Dust(position, 30);
            Sfx.Play(Sound.Slam);
            Feel.Shake(0.9f);
            DamageArea(position, slamRadius, SlamDamage, Element, Team.Player, this);
        }

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            if (!Engaged) return;
            sinceHit = 0f;
            if (HasShield)
            {
                if (element != ElementChart.CounterOf(Element))
                {
                    shieldHit = Mathf.Max(shieldHit, 0.35f);
                    Sfx.Play(Sound.ShieldBlock, 0.6f);
                    return;
                }
                float damage = amount * ElementChart.Strong * EdgeOf(source);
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
                    GameUI.Instance.Banner("보호막이 깨졌습니다", "");
                }
                return;
            }

            float before = Hp;
            float dealt = amount * ElementChart.Multiplier(element, Element) * EdgeOf(source);
            ShowHit(element, ElementChart.Multiplier(element, Element));
            bool secondShieldPending = shieldIndex < ShieldOrder.Length - 1;
            Hp = Mathf.Max(secondShieldPending ? MaxHp * 0.5f : 1f, Hp - dealt);
            if (source is PlayerController) Feel.Knock(transform.position - source.transform.position, 0.15f, 0.05f);
            Fx.DamageText(Center + Vector3.up * 2f, before - Hp, ElementChart.Multiplier(element, Element));

            if (secondShieldPending && HpRatio <= 0.5f)
            {
                RaiseShield(shieldIndex + 1);
                GameUI.Instance.Toast("보호막이 바뀌었습니다");
            }
            else if (Weakened && before / MaxHp > CaptureHpRatio)
            {
                Feel.HitStop(0.2f);
                Feel.Shake(1f);
                GameUI.Instance.Banner("군소가 지쳤습니다", "가까이서 우클릭");
            }
        }

        protected override void OnDown() { }

        public bool CanShrink(out string reason)
        {
            reason = Weakened ? null : HasShield ? "보호막이 잠자리채를 튕겨냅니다" : "군소가 아직 버티고 있습니다";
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
            Fx.ShrinkInto(transform, center, 4f, () =>
            {
                gameObject.SetActive(false);
                game.PlayEnding();
            });
        }
    }
}
