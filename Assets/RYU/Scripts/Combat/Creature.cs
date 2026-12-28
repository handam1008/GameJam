using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class Creature : Combatant, IShrinkable
    {
        enum Mode { Wild, Ally }

        public const float SkillCooldown = 8f;
        const float LeashDistance = 24f;

        public SpeciesData Species { get; private set; }
        public CreatureInstance Instance { get; private set; }
        public bool IsGuardian { get; private set; }
        public float SkillLeft { get; private set; }
        public bool Covered { get; private set; }
        public override bool Targetable => base.Targetable && !Covered;
        public float CatchChance => CatchOdds.Chance(HpRatio, IsGuardian);
        public bool IsAggressive => mode == Mode.Wild && target != null;

        Mode mode;
        Transform model;
        Combatant target;
        Vector3 home;
        Vector3 wanderPoint;
        float wanderRadius;
        float wanderWait;
        float attack;
        float attackLeft;
        float punch;
        float stepLeft;
        bool alerted;
        System.Action<Creature, bool> onRemoved;

        static Creature Create(SpeciesData species, Vector3 position, float scale, string name)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var body = go.AddComponent<CharacterController>();
            body.radius = species.radius;
            body.height = Mathf.Max(species.height, species.radius * 2f);
            body.center = Vector3.up * (body.height * 0.5f);
            var c = go.AddComponent<Creature>();
            c.Species = species;
            c.Element = species.element;
            c.model = Instantiate(species.model, go.transform).transform;
            c.home = c.wanderPoint = position;
            c.flash = go.AddComponent<HitFlash>();
            c.flash.Bind(c.model);
            return c;
        }

        public static Creature SpawnWild(SpeciesData species, Vector3 position, bool guardian, System.Action<Creature, bool> onRemoved)
        {
            var c = Create(species, position, guardian ? 2.6f : 1f, "Wild " + species.name);
            c.mode = Mode.Wild;
            c.Team = Team.Wild;
            c.IsGuardian = guardian;
            c.Label = guardian ? species.displayName + " 수호자" : species.displayName;
            c.MaxHp = c.Hp = species.maxHp * (guardian ? 4f : 1f);
            c.attack = species.attack * (guardian ? 1.4f : 0.7f);
            c.wanderRadius = 6f;
            c.onRemoved = onRemoved;
            return c;
        }

        public static Creature SpawnAlly(CreatureInstance instance, Vivarium vivarium, Vector3 position)
        {
            var c = Create(instance.species, position, 1f, "Ally " + instance.species.name);
            c.mode = Mode.Ally;
            c.Team = Team.Player;
            c.Instance = instance;
            c.Label = instance.Label;
            c.MaxHp = vivarium.MaxHpOf(instance);
            c.Hp = c.MaxHp * instance.HpRatio;
            c.attack = vivarium.AttackOf(instance);
            return c;
        }

        void Update()
        {
            if (Covered) return;
            attackLeft -= Time.deltaTime;
            SkillLeft = Mathf.Max(0f, SkillLeft - Time.deltaTime);
            punch = Mathf.MoveTowards(punch, 0f, 4f * Time.deltaTime);
            float breathe = Mathf.Sin(Time.time * 2.6f + home.x) * 0.025f;
            model.localScale = new Vector3(1f + punch * 0.22f - breathe, 1f - punch * 0.16f + breathe, 1f + punch * 0.22f - breathe);

            if (mode == Mode.Wild) UpdateWild(); else UpdateAlly();
        }

        void UpdateWild()
        {
            bool tooFar = Vector3.Distance(transform.position, home) > LeashDistance;
            if (target != null && (!target.Targetable || tooFar)) target = null;
            if (tooFar)
            {
                Hp = MaxHp;
                wanderPoint = home;
            }
            else if (target == null)
            {
                target = Nearest(transform.position, IsGuardian ? 13f : 8f, c => c.Team == Team.Player);
                if (target != null && !alerted)
                {
                    Fx.WorldText(transform.position + Vector3.up * (Species.height * transform.localScale.y + 0.9f), "!", Palette.Danger, 0.22f);
                    if (IsGuardian) { Sfx.Play(Sound.Roar, 0.7f); Feel.Shake(0.4f); }
                }
                alerted = target != null;
            }

            if (target != null) Fight(target);
            else Wander(Species.moveSpeed * 0.4f);
        }

        void UpdateAlly()
        {
            var player = GameManager.Instance.player;
            float playerDistance = Vector3.Distance(transform.position, player.transform.position);
            if (playerDistance > 30f) Teleport(player.transform.position - player.transform.forward * 2f);

            target = player.FocusTarget != null && player.FocusTarget.Targetable
                ? player.FocusTarget
                : Nearest(player.transform.position, 14f, c => c is Boss || (c is Creature wild && wild.IsAggressive));

            if (target != null) Fight(target);
            else if (playerDistance > 3.5f) Walk(player.transform.position, Species.moveSpeed * 1.4f);
            else Move(Vector3.zero);
        }

        void Fight(Combatant enemy)
        {
            Vector3 to = enemy.transform.position - transform.position;
            to.y = 0f;
            float gap = to.magnitude - Radius - enemy.Radius;
            if (gap > Species.attackRange) { Walk(enemy.transform.position, Species.moveSpeed); return; }

            Face(to);
            Move(Vector3.zero);
            if (attackLeft > 0f) return;
            attackLeft = Species.attackInterval;
            punch = 1f;
            Fx.Flash(Center + transform.forward * Radius, ElementChart.Color(Element), 1.1f * transform.localScale.x, 0.14f);
            Projectile.Launch(this, Center + transform.forward * Radius, enemy.Center - Center, 14f, attack, Element, mode == Mode.Ally ? enemy : null);
        }

        public bool UseSkill()
        {
            if (mode != Mode.Ally || IsDown || SkillLeft > 0f || target == null || !target.Targetable) return false;
            SkillLeft = SkillCooldown;
            punch = 2f;
            Vector3 center = target.transform.position;
            Fx.Skill(Element, center, 4f + target.Radius);
            DamageArea(center, 4f, attack * 3f, Element, Team.Wild, this);
            return true;
        }

        void Wander(float speed)
        {
            Vector3 to = wanderPoint - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.6f) { Walk(wanderPoint, speed); return; }

            Move(Vector3.zero);
            wanderWait -= Time.deltaTime;
            if (wanderWait > 0f) return;
            wanderWait = Random.Range(1f, 3f);
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            wanderPoint = home + new Vector3(offset.x, 0f, offset.y);
        }

        void Walk(Vector3 destination, float speed)
        {
            Vector3 to = destination - transform.position;
            to.y = 0f;
            Face(to);
            Move(to.normalized * speed);
            float stretch = Mathf.Sin(Time.time * speed * 1.7f + home.z);
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1f - stretch * 0.05f, 1f - stretch * 0.05f, 1f + stretch * 0.12f));
            model.localRotation = Quaternion.identity;
            stepLeft -= Time.deltaTime;
            if (stepLeft <= 0f && speed > 3f)
            {
                stepLeft = 0.3f;
                Fx.Dust(transform.position, IsGuardian ? 5 : 1);
            }
            if (target == null && mode != Mode.Ally && Body.velocity.magnitude < speed * 0.2f) wanderPoint = transform.position;
        }

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            if (mode == Mode.Ally && !GameManager.Instance.CanTakeDamage) return;
            base.TakeDamage(amount, element, source);
            punch = 0.7f;
            if (mode == Mode.Ally) Instance.HpRatio = HpRatio;
            if (mode == Mode.Wild && source != null && source.Targetable) target = source;
        }

        protected override void OnDown()
        {
            Sfx.Play(Sound.Faint);
            Fx.Dust(transform.position, 10);
            if (IsGuardian) { Feel.HitStop(0.16f); Feel.Shake(0.8f); }
            if (mode == Mode.Ally) GameManager.Instance.OnAllyFainted(this);
            else Die();
        }

        void Die()
        {
            if (IsGuardian) GameManager.Instance.OnGuardianDefeated(Element);
            GameManager.Instance.OnWildKilled(this);
            Fx.Burst(Center, ElementChart.Color(Element), 24);
            onRemoved?.Invoke(this, false);
            enabled = false;
            Destroy(gameObject);
        }

        public bool CanShrink(out string reason)
        {
            reason = null;
            return true;
        }

        public void Shrink() => StartCoroutine(CatchRoutine());

        IEnumerator CatchRoutine()
        {
            Covered = true;
            target = GameManager.Instance.player;
            alerted = true;
            int held = CatchOdds.ShakesHeld(CatchChance, Random.value);
            float size = transform.localScale.x;
            Vector3 ground = transform.position;
            Quaternion rest = transform.rotation;
            var cover = Instantiate(GameManager.Instance.database.netCover, ground, rest).transform;

            yield return Ease.Tween(0.16f, t =>
            {
                cover.position = ground + Vector3.up * (2f * size * (1f - t * t));
                cover.localScale = Vector3.one * (size * Mathf.Lerp(0.6f, 1f, t));
            });
            Fx.Dust(ground, 12);
            Sfx.Play(Sound.Hit, 0.7f);
            Feel.Kick(-6f);

            for (int i = 0; i < CatchOdds.Shakes; i++)
            {
                yield return new WaitForSeconds(0.2f);
                Sfx.Play(Sound.Dodge, 0.35f);
                Fx.Dust(ground, 3);
                float power = 12f + i * 5f;
                yield return Ease.Tween(i == held ? 0.2f : 0.36f, t =>
                {
                    float sway = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * power;
                    cover.rotation = rest * Quaternion.Euler(0f, 0f, sway);
                    model.localRotation = Quaternion.Euler(0f, sway * 1.5f, -sway);
                });
                if (i == held)
                {
                    Escape(cover, i == CatchOdds.Shakes - 1);
                    yield break;
                }
                Fx.Ring(ground, Palette.Chance((i + 1f) / CatchOdds.Shakes), 2f * size, 0.45f);
                Sfx.Play(Sound.Click, 1f, 0f, 0.8f + i * 0.3f);
            }

            yield return new WaitForSeconds(0.12f);
            Fx.Flash(Center, Palette.Gold, 5f * size, 0.25f);
            Fx.Burst(Center, Palette.Gold, 30, 7f);
            Destroy(cover.gameObject);
            Caught();
        }

        void Escape(Transform cover, bool close)
        {
            Destroy(cover.gameObject);
            Covered = false;
            model.localRotation = Quaternion.identity;
            punch = 2f;
            attackLeft = 0.4f;
            Push(transform.position - target.transform.position, 7f);
            Fx.Burst(Center, Palette.Cream, 26, 9f);
            Fx.Dust(transform.position, 10);
            Fx.WorldText(Center + Vector3.up * transform.localScale.x, close ? "아깝다!" : "놓쳤다!", close ? Palette.Gold : Palette.Danger, 0.16f);
            Sfx.Play(Sound.Deny);
            Feel.Shake(0.3f);
        }

        void Caught()
        {
            if (IsGuardian) GameManager.Instance.OnGuardianDefeated(Element);
            var caught = new CreatureInstance
            {
                species = Species,
                potential = IsGuardian ? 1.4f : Random.Range(0.9f, 1.15f),
                HpRatio = Mathf.Max(0.35f, HpRatio)
            };
            GameManager.Instance.Capture(caught);
            onRemoved?.Invoke(this, true);
            enabled = false;
            Covered = false;
            Vector3 center = Center;
            Body.enabled = false;
            Fx.ShrinkInto(transform, center, Radius, () => GameUI.Instance.ShowCapture(caught));
        }
    }
}
