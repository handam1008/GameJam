using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public partial class Creature : Combatant, IShrinkable
    {
        enum Mode { Wild, Ally }

        public const int RideLevel = 8;
        const float LeashDistance = 24f;
        const float HomeReach = 4f, HomeSeconds = 10f, ReengageReach = 8f, ChaseSeconds = 4f, FocusReach = 24f;
        const float FollowFrom = 3.5f, FollowGap = 2.6f, FollowEase = 4f;

        public SpeciesData Species { get; private set; }
        public CreatureInstance Instance { get; private set; }
        public Rank Rank { get; private set; }
        public bool IsGuardian => Rank == Rank.Guardian;
        public bool Covered { get; private set; }
        public bool Ridden { get; private set; }
        public float Girth { get; set; } = 1f;
        public bool OnBoard => Ridden && Species.surfboard != null;
        public float DeckHeight => Species.seat * transform.localScale.y;
        public float SaddleHeight => (Species.seat + 0.18f) * transform.localScale.y;
        public override bool Targetable => base.Targetable && !Covered && !Ridden && isActiveAndEnabled;
        public float CatchChance => CatchOdds.Chance(HpRatio, Rank, GameManager.Instance.Workshop.StrongNetFor(Rank), LevelGap);
        int LevelGap => Level - GameManager.Instance.player.Level;
        public bool KeepsWounds => WildPower.KeepsWounds(Level, GameManager.Instance.player.Level);
        public override bool Evading => mode == Mode.Ally && !GameManager.Instance.CanTakeDamage;
        public bool IsAggressive => mode == Mode.Wild && target != null;

        static readonly Pool<SpeciesData, Creature> pool = new Pool<SpeciesData, Creature>(Build);

        Mode mode;
        Transform model, crown, saddle, cover;
        Combatant target, lastAttacker;
        Vector3 home;
        Vector3 wanderPoint;
        float wanderRadius;
        float wanderWait;
        float attack;
        float attackLeft;
        float punch;
        float stepLeft;
        float size;
        float homeUntil, chased;
        float stride, stepPhase;
        bool alerted, sinks, walking, following;
        System.Action<bool> onRemoved;

        static Creature Build(SpeciesData species)
        {
            var go = new GameObject(species.name);
            var body = go.AddComponent<CharacterController>();
            body.radius = species.radius;
            body.height = Mathf.Max(species.height, species.radius * 2f);
            body.center = Vector3.up * (body.height * 0.5f);
            var c = go.AddComponent<Creature>();
            c.Species = species;
            c.Element = species.element;
            c.model = MeshMerge.Copy(species.model, go.transform).transform;
            c.crown = c.Wear(GameManager.Instance.database.crown, species.height);
            c.saddle = species.surfboard != null
                ? c.Wear(species.surfboard, 0f)
                : c.Wear(GameManager.Instance.database.saddle, species.seat + 0.04f);
            c.flash = go.AddComponent<HitFlash>();
            c.flash.Bind(c.model);
            c.AttachBrain();
            return c;
        }

        Transform Wear(GameObject prefab, float height)
        {
            var t = new GameObject(prefab.name).transform;
            t.SetParent(transform, false);
            t.localPosition = Vector3.up * height;
            MeshMerge.Copy(prefab, t);
            t.gameObject.SetActive(false);
            return t;
        }

        static Creature Create(SpeciesData species, Vector3 position, Rank rank, int level)
        {
            var c = pool.Take(species);
            c.Level = level;
            c.Rank = rank;
            c.size = CreatureInstance.SizeAt(level) * (rank == Rank.Guardian ? species.guardianScale : rank == Rank.Alpha ? 1.7f : 1f);
            c.transform.localScale = Vector3.one * c.size;
            c.gameObject.SetActive(true);
            c.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            c.Teleport(position);
            c.home = c.wanderPoint = position;
            c.sinks = false;
            c.crown.gameObject.SetActive(rank == Rank.Guardian);
            c.saddle.gameObject.SetActive(false);
            c.model.gameObject.SetActive(true);
            c.model.localPosition = Vector3.down * (c.Body.skinWidth / c.size);
            c.model.localRotation = Quaternion.identity;
            Tint.Apply(c.model, null);
            c.target = c.lastAttacker = null;
            c.homeUntil = c.chased = 0f;
            c.Instance = null;
            c.onRemoved = null;
            c.alerted = c.Covered = c.Ridden = false;
            c.ClearSkill();
            c.attackLeft = c.punch = c.wanderWait = c.sinceHit = 0f;
            c.LastHit = float.NegativeInfinity;
            return c;
        }

        public void Release()
        {
            Covered = false;
            if (cover != null) Destroy(cover.gameObject);
            pool.Give(Species, this);
        }

        public static Creature SpawnWild(SpeciesData species, int level, Rank rank, string title, Vector3 position, System.Action<bool> onRemoved)
        {
            var c = Create(species, position, rank, level);
            c.mode = Mode.Wild;
            c.Body.excludeLayers = 0;
            c.Team = Team.Wild;
            c.Label = $"{title}  Lv.{level}";
            c.MaxHp = c.Hp = species.maxHp * CreatureInstance.Power(level) * WildPower.Hp(rank, level);
            c.attack = species.attack * CreatureInstance.Power(level) * WildPower.Attack(rank, level);
            c.skillWait = Random.Range(2f, 4f);
            c.wanderRadius = 6f;
            c.sinks = position.y < WorldLayout.SeabedLevel;
            c.onRemoved = onRemoved;
            c.WakeBrain();
            return c;
        }

        public void Wound(float ratio) => Hp = MaxHp * ratio;

        public static Creature SpawnAlly(CreatureInstance instance, Vivarium vivarium, Vector3 position)
        {
            var c = Create(instance.species, position, Rank.Normal, instance.Level);
            c.mode = Mode.Ally;
            c.Body.excludeLayers = 1 << WorldLayout.ShoreLayer;
            c.Team = Team.Player;
            c.Instance = instance;
            Tint.Apply(c.model, instance);
            c.ReadStats(vivarium);
            c.WakeBrain();
            return c;
        }

        public void ReadStats(Vivarium vivarium)
        {
            Level = Instance.Level;
            Label = Instance.Label;
            size = Instance.Size;
            MaxHp = vivarium.MaxHpOf(Instance);
            Hp = MaxHp * Instance.HpRatio;
            attack = vivarium.AttackOf(Instance);
        }

        public void LevelUp(Vivarium vivarium)
        {
            Instance.HpRatio = 1f;
            ReadStats(vivarium);
            punch = 2.5f;
            Fx.LevelUp(transform.position, Radius * 2f + 0.8f);
            Fx.WorldText(Center + Vector3.up * (1f + size), $"레벨 {Level}", Palette.Gold, 0.16f);
            Sfx.Play(Sound.LevelUp, 0.5f, 0f, 1.3f);
        }

        public void SetRidden(bool ridden)
        {
            StopAllCoroutines();
            dashing = false;
            Ridden = ridden;
            Body.enabled = !ridden;
            saddle.gameObject.SetActive(ridden);
            if (Species.surfboard != null) model.gameObject.SetActive(!ridden);
            target = null;
        }

        void Carried(PlayerController rider)
        {
            transform.SetPositionAndRotation(rider.transform.position, rider.transform.rotation);
            if (OnBoard) return;
            float run = rider.RunBlend;
            float stretch = Mathf.Sin(Time.time * 13f) * run;
            model.localScale = new Vector3(1f - stretch * 0.05f, 1f - stretch * 0.05f, 1f + stretch * 0.12f);
            model.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (Covered) return;
            attackLeft -= Time.deltaTime * (Slowed ? 0.5f : 1f);
            punch = Mathf.MoveTowards(punch, 0f, 4f * Time.deltaTime);
            transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, size * Girth * (Swollen ? 1.5f : 1f), (Species.skill == Skill.Taunt ? 2f : 0.5f) * Time.deltaTime);
            AnimateSkill();
            if (dashing) return;
            if (Ridden) { Carried(GameManager.Instance.player); return; }
            float breathe = Mathf.Sin(Time.time * 2.6f + home.x) * 0.025f;
            model.localScale = new Vector3(1f + punch * 0.22f - breathe, 1f - punch * 0.16f + breathe, 1f + punch * 0.22f - breathe);

            walking = false;
            if (mode == Mode.Wild) UpdateWild(); else UpdateAlly();
            Stride();
            Spin();
        }

        protected override bool Floats => !sinks;

        protected override float SwimSpeed(float lift)
        {
            var player = GameManager.Instance.player;
            return mode == Mode.Ally && player.Submerged
                ? Mathf.Clamp((player.transform.position.y - transform.position.y) * 6f, -3.9f, 3.9f)
                : base.SwimSpeed(lift);
        }

        void UpdateWild()
        {
            if (IsGuardian && Neglected() && HpRatio < 1f && !KeepsWounds) Recover();
            bool tooFar = (Brain == null || !Brain.Busy) && Vector3.Distance(transform.position, home) > LeashDistance;
            if (!Fair(target)) target = null;
            if (tooFar) homeUntil = Time.time + HomeSeconds;
            if (Time.time < homeUntil && !dashing)
            {
                GoHome();
                return;
            }
            if (target == null)
            {
                target = Nearest(transform.position, IsGuardian ? 14f : 8f, c => c.Team == Team.Player);
                if (target != null) GameManager.Instance.Dex.See(Species);
                if (target != null && !alerted)
                {
                    Fx.WorldText(transform.position + Vector3.up * (Species.height * transform.localScale.y + 0.9f), "!", Palette.Danger, 0.22f);
                    if (IsGuardian) { Sfx.Play(Sound.Roar, 0.7f); Feel.Shake(0.4f); }
                }
                alerted = target != null;
            }

            if (Stunned)
            {
                StopCast();
                Move(Vector3.zero);
            }
            else if (Casting) Aim();
            else if (Shelled) Hide();
            else if (target != null) Fight(target);
            else Wander(Species.moveSpeed * 0.4f);
        }

        // 너무 멀리 나오면 제자리에 닿을 때까지 싸우지 않고 돌아간다. 경계에서 덤볐다 물러났다 하지 않는다.
        void GoHome()
        {
            target = lastAttacker = null;
            alerted = false;
            StopCast();
            if (!KeepsWounds) Hp = MaxHp;
            wanderPoint = home;
            if (Stunned) Move(Vector3.zero);
            else Walk(home, Species.moveSpeed);
            Vector3 way = home - transform.position;
            way.y = 0f;
            if (way.magnitude < HomeReach) homeUntil = 0f;
        }

        void Hide()
        {
            Move(Vector3.zero);
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1.15f, 0.72f, 1.15f));
        }

        void UpdateAlly()
        {
            var player = GameManager.Instance.player;
            float playerDistance = Vector3.Distance(transform.position, player.transform.position);
            if (playerDistance > 30f) Teleport(player.transform.position - player.transform.forward * 2f);

            var focus = player.FocusTarget;
            bool provoked = Time.time < provokedUntil && Fair(target);
            if (!provoked) target = focus != null && focus.Targetable && Vector3.Distance(focus.transform.position, player.transform.position) < FocusReach + focus.Radius
                ? focus
                : Nearest(player.transform.position, 14f, c => c is Boss || (c is Creature wild && wild.IsAggressive));

            if (Stunned) Move(Vector3.zero);
            else if (Shelled) Hide();
            else if (target != null) Fight(target);
            else Follow(player.transform.position, playerDistance);
        }

        void Follow(Vector3 destination, float distance)
        {
            following = distance > (following ? FollowGap + 0.1f : FollowFrom);
            if (following) Walk(destination, Mathf.Min(Species.moveSpeed * 1.4f, (distance - FollowGap) * FollowEase));
            else Move(Vector3.zero);
        }

        void Fight(Combatant enemy)
        {
            if (BossSteer(enemy)) return;
            Vector3 to = enemy.transform.position - transform.position;
            to.y = 0f;
            float gap = to.magnitude - Radius - enemy.Radius;
            if (mode == Mode.Wild && BeginCast(enemy, gap)) return;
            chased = gap > Species.attackRange ? chased + Time.deltaTime : 0f;
            if (chased > ChaseSeconds && mode == Mode.Wild) GiveUpChase();
            if (gap > Species.attackRange) { Walk(enemy.transform.position, Species.moveSpeed); return; }

            Face(to);
            Move(Vector3.zero);
            if (attackLeft > 0f) return;
            attackLeft = Species.attackInterval / (Hasted ? 1.6f : 1f);
            punch = 1f;
            Fx.Flash(Center + transform.forward * Radius, ElementChart.Color(Element), 1.1f * transform.localScale.x, 0.14f);
            bool wild = mode == Mode.Wild;
            float lead = wild && Brain != null ? to.magnitude / 17f : 0f;
            Projectile.Launch(this, Center + transform.forward * Radius, enemy.Ahead(lead) - enemy.transform.position + enemy.Center - Center, wild ? 17f : 14f, attack, Element, enemy, turn: wild ? 1.2f : 5f);
        }

        // 한 번 정한 상대는 바꾸지 않는다. 오래 쫓아도 닿지 않을 때만 마지막에 때린 쪽으로 돌아선다.
        void GiveUpChase()
        {
            chased = 0f;
            if (Time.time < provokedUntil || !Fair(lastAttacker)) return;
            target = lastAttacker;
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

        void Stride()
        {
            stride = Mathf.MoveTowards(stride, walking ? 1f : 0f, 5f * Time.deltaTime);
            float stretch = Mathf.Sin(stepPhase) * stride;
            model.localScale = Vector3.Scale(model.localScale, new Vector3(1f - stretch * 0.05f, 1f - stretch * 0.05f, 1f + stretch * 0.12f));
        }

        void Walk(Vector3 destination, float speed)
        {
            Vector3 to = destination - transform.position;
            to.y = 0f;
            Face(to);
            Move(to.normalized * (speed * Pace));
            walking = true;
            stepPhase += speed * 1.7f * Time.deltaTime;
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
            if (Evading) return;
            amount = BossGuard(amount, source);
            base.TakeDamage(Shelled ? amount * 0.2f : Swollen ? amount * 0.5f : amount, element, source);
            // 둘 다 뚜껑을 닫고 있으면 끝없이 되받아치므로 한 번만 돌려준다
            if (Shelled && !IsDown && source != null && !reflecting)
            {
                reflecting = true;
                source.TakeDamage(attack * (mode == Mode.Wild ? 0.4f : 1.5f), Element, this);
                reflecting = false;
                Fx.Ring(Center, Palette.Water, Radius * 3f, 0.3f);
                Sfx.Play(Sound.ShieldBlock, 0.6f);
            }
            punch = 0.7f;
            if (mode == Mode.Ally) Instance.HpRatio = HpRatio;
            if (mode != Mode.Wild || IsDown || source == null || !source.Targetable) return;
            lastAttacker = source;
            if (Time.time < homeUntil)
            {
                if (!KeepsWounds || Vector3.Distance(transform.position, home) > ReengageReach) return;
                homeUntil = 0f;
            }
            if (target == null) target = source;
        }

        protected override void OnDown()
        {
            Sfx.Play(Sound.Faint);
            Fx.Dust(transform.position, 10);
            if (Rank != Rank.Normal) { Feel.HitStop(0.16f); Feel.Shake(0.8f); }
            if (mode == Mode.Ally) GameManager.Instance.OnAllyFainted(this);
            else Die();
        }

        void Die()
        {
            GameManager.Instance.OnWildKilled(this);
            Fx.Burst(Center, ElementChart.Color(Element), 24);
            Fx.Ring(transform.position, Palette.Cream, 2.4f * size, 0.4f);
            onRemoved?.Invoke(false);
            Release();
        }

        public bool CanShrink(out string reason)
        {
            bool tooStrong = LevelGap >= CatchOdds.TooStrong;
            reason = tooStrong ? "레벨이 너무 높아서 잡을 수 없습니다" : null;
            return !tooStrong;
        }

        public void Shrink()
        {
            StopAllCoroutines();
            StopCast();
            dashing = false;
            guardUntil = 0f;
            Body.enabled = true;
            float chance = CatchChance;
            GameManager.Instance.Workshop.Use(GameManager.Instance.Workshop.StrongNetFor(Rank) ? Craft.StrongNet : Craft.Net);
            StartCoroutine(CatchRoutine(chance));
        }

        IEnumerator CatchRoutine(float chance)
        {
            Covered = true;
            target = GameManager.Instance.player;
            alerted = true;
            int held = CatchOdds.ShakesHeld(chance, Random.value);
            float size = transform.localScale.x;
            Vector3 ground = transform.position;
            Quaternion rest = transform.rotation;
            cover = Instantiate(GameManager.Instance.database.netCover, ground, rest).transform;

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
                    Escape(i == CatchOdds.Shakes - 1);
                    yield break;
                }
                Fx.Ring(ground, Palette.Health((i + 1f) / CatchOdds.Shakes), 2f * size, 0.45f);
                Sfx.Play(Sound.Click, 1f, 0f, 0.8f + i * 0.3f);
            }

            yield return new WaitForSeconds(0.12f);
            Fx.Flash(Center, Palette.Gold, 5f * size, 0.25f);
            Fx.Burst(Center, Palette.Gold, 30, 7f);
            Destroy(cover.gameObject);
            Caught();
        }

        void Escape(bool close)
        {
            Destroy(cover.gameObject);
            Covered = false;
            sinceHit = 0f;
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
            var caught = new CreatureInstance
            {
                species = Species,
                growth = CreatureInstance.NewGrowth(Level),
                potential = IsGuardian ? 1.4f : Rank == Rank.Alpha ? 1.25f : Random.Range(0.9f, 1.15f),
                HpRatio = Mathf.Max(0.35f, HpRatio),
                traits = GameManager.Instance.Vivarium.WildTrait()
            };
            bool isNew = GameManager.Instance.Capture(caught, this);
            onRemoved?.Invoke(true);
            Vector3 center = Center;
            Body.enabled = false;
            Fx.ShrinkInto(transform, center, Radius, () =>
            {
                Release();
                GameUI.Instance.ShowCapture(caught, isNew);
            });
        }
    }
}
