using UnityEngine;

namespace TinyWorld
{
    /// 야생 생물, 함께 싸우는 생물, 비바리움 안에서 사는 생물이 모두 이 컴포넌트를 쓴다.
    public class Creature : Combatant, IShrinkable
    {
        enum Mode { Wild, Ally, Resident }

        public const float CaptureHpRatio = 0.35f;
        public const float SkillCooldown = 8f;
        const float FaintSeconds = 8f;
        const float LeashDistance = 24f;

        public SpeciesData Species { get; private set; }
        public CreatureInstance Instance { get; private set; }
        public bool IsGuardian { get; private set; }
        public float SkillLeft { get; private set; }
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
        float faintLeft;
        float punch;
        float stepLeft;
        bool alerted;
        System.Action<Creature, bool> onRemoved; // bool: 포획되었는지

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

        public static Creature SpawnAlly(CreatureInstance instance, Vivarium jar, Vector3 position)
        {
            var c = Create(instance.species, position, 1f, "Ally " + instance.species.name);
            c.mode = Mode.Ally;
            c.Team = Team.Player;
            c.Instance = instance;
            c.Label = instance.Label;
            c.MaxHp = jar.MaxHpOf(instance);
            c.Hp = c.MaxHp * instance.hpRatio;
            c.attack = jar.AttackOf(instance);
            return c;
        }

        public static Creature SpawnResident(CreatureInstance instance, Vector3 center, Vector3 position, float radius)
        {
            var c = Create(instance.species, position, instance.generation > 0 ? 0.75f : 1f, "Resident " + instance.species.name);
            c.mode = Mode.Resident;
            c.Team = Team.Neutral;
            c.Instance = instance;
            c.Label = instance.Label;
            c.home = center;
            c.wanderRadius = radius;
            c.MaxHp = c.Hp = 1f;
            return c;
        }

        void Update()
        {
            attackLeft -= Time.deltaTime;
            SkillLeft = Mathf.Max(0f, SkillLeft - Time.deltaTime);
            punch = Mathf.MoveTowards(punch, 0f, 4f * Time.deltaTime);
            // 숨쉬기와 공격할 때의 찌그러짐
            float breathe = Mathf.Sin(Time.time * 2.6f + home.x) * 0.025f;
            model.localScale = new Vector3(1f + punch * 0.22f - breathe, 1f - punch * 0.16f + breathe, 1f + punch * 0.22f - breathe);

            if (IsDown) { UpdateFainted(); return; }
            switch (mode)
            {
                case Mode.Wild: UpdateWild(); break;
                case Mode.Ally: UpdateAlly(); break;
                case Mode.Resident: Wander(1.2f); break;
            }
        }

        void UpdateFainted()
        {
            model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0f, 0f, 88f), 9f * Time.deltaTime);
            if (mode == Mode.Wild && Random.value < 6f * Time.deltaTime) Fx.Trail(Center + Vector3.up * Radius, Palette.Gold, 0.3f);
            faintLeft -= Time.deltaTime;
            if (faintLeft > 0f) return;
            Fx.Burst(Center, Palette.Cream, 12);
            onRemoved?.Invoke(this, false);
            Destroy(gameObject);
        }

        void UpdateWild()
        {
            bool tooFar = Vector3.Distance(transform.position, home) > LeashDistance;
            if (target != null && (!target.Targetable || tooFar)) target = null;
            if (tooFar)
            {
                // 쫓다가 너무 멀어지면 포기하고 회복하며 돌아간다.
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

        /// 플레이어가 지시하는 범위 기술 (R)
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
            // 달팽이처럼 늘었다 줄었다 하며 미끄러진다.
            float stretch = Mathf.Sin(Time.time * speed * 1.7f + home.z);
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1f - stretch * 0.05f, 1f - stretch * 0.05f, 1f + stretch * 0.12f));
            model.localRotation = Quaternion.identity;
            stepLeft -= Time.deltaTime;
            if (stepLeft <= 0f && speed > 3f)
            {
                stepLeft = 0.3f;
                Fx.Dust(transform.position, IsGuardian ? 5 : 1);
            }
            // 막혀서 못 가는 배회 지점은 버린다.
            if (target == null && mode != Mode.Ally && Body.velocity.magnitude < speed * 0.2f) wanderPoint = transform.position;
        }

        public override void TakeDamage(float amount, Element element, Combatant source)
        {
            base.TakeDamage(amount, element, source);
            punch = 0.7f;
            if (mode == Mode.Ally) Instance.hpRatio = HpRatio;
            if (mode == Mode.Wild && source != null && source.Targetable) target = source;
        }

        protected override void OnDown()
        {
            faintLeft = FaintSeconds;
            Sfx.Play(Sound.Faint);
            Fx.Dust(transform.position, 10);
            if (IsGuardian) { Feel.HitStop(0.16f); Feel.Shake(0.8f); }
            if (mode == Mode.Ally) GameManager.Instance.OnAllyFainted(this);
            else if (IsGuardian) GameManager.Instance.OnGuardianDefeated(Element);
        }

        public bool CanShrink(out string reason)
        {
            reason = null;
            if (mode != Mode.Wild) reason = "야생 달팽이가 아닙니다";
            else if (HpRatio > CaptureHpRatio) reason = $"아직 너무 강합니다 (체력 {CaptureHpRatio * 100f:0}% 이하로)";
            else if (GameManager.Instance.Carried.IsFull) reason = "비바리움이 가득 찼습니다. 거점에서 정리하세요";
            return reason == null;
        }

        public void Shrink()
        {
            if (IsGuardian && !IsDown) GameManager.Instance.OnGuardianDefeated(Element);
            var caught = new CreatureInstance
            {
                species = Species,
                potential = IsGuardian ? 1.4f : Random.Range(0.9f, 1.15f),
                hpRatio = Mathf.Max(0.35f, HpRatio)
            };
            GameManager.Instance.Capture(caught);
            onRemoved?.Invoke(this, true);
            enabled = false;
            Vector3 center = Center;
            Body.enabled = false;
            Fx.ShrinkInto(transform, center, Radius, () => GameUI.Instance.ShowCapture(caught));
        }
    }
}
