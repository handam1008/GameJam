using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public partial class Creature
    {
        const float SwingReach = 5f, TauntReach = 10f;
        const float ShellSeconds = 4.5f, TauntSeconds = 6f, HasteSeconds = 7f, SlimeSeconds = 6f, StunSeconds = 2.5f;
        const float SpinSeconds = 0.5f, DashSeconds = 0.13f;
        const int DashHits = 5;

        float guardUntil, slimeUntil, provokedUntil, spinLeft;
        Vector3 slimeAt;
        bool dashing;
        static bool reflecting;

        // 야생 달팽이는 표시를 먼저 띄우고 잠시 뒤에 기술을 쓴다. 표시 밖으로 나가거나 구르면 피한다.
        const float CastSeconds = 0.9f, SkillReach = 9f, WildHealBelow = 0.6f, WildHeal = 0.2f;
        float skillWait, castLeft;
        Vector3 castAt;
        Skill casting;

        bool Casting => castLeft > 0f;
        Team Foes => Team == Team.Player ? Team.Wild : Team.Player;
        float Might => mode == Mode.Wild ? attack * WildPower.SkillPower : attack;
        bool Instant => Trick == Skill.Heal || Trick == Skill.Tailwind || Trick == Skill.Shell || Trick == Skill.Taunt;

        /// 야생의 회복 달팽이는 다쳤을 때만 회복하고, 평소에는 속성에 맞는 공격 기술을 쓴다.
        Skill Trick => mode == Mode.Ally || Species.skill != Skill.Heal || CanWildHeal ? Species.skill
            : Element == Element.Grass ? Skill.Root : Skill.Wave;
        bool CanWildHeal => !IsGuardian && !KeepsWounds && HpRatio < WildHealBelow;
        string TitleOf(Skill skill) => skill == Species.skill ? Species.skillName : skill == Skill.Root ? "뿌리 묶기" : "물보라";

        static float Area(Skill skill)
        {
            switch (skill)
            {
                case Skill.LavaPool: return 4f;
                case Skill.Sandstorm: case Skill.Wave: case Skill.Iceberg: return 6f;
                case Skill.Gather: return 8f;
                case Skill.Snowball: return 3.5f;
                case Skill.Slime: return 4.5f;
                case Skill.Spores: return 5.5f;
                case Skill.Sting: case Skill.Drain: case Skill.Dash: return 1.6f;
                default: return 5f;
            }
        }

        bool BeginCast(Combatant enemy, float gap)
        {
            // 자기 패턴이 있는 보스는 패턴만 쓴다
            if (Brain != null || skillWait > 0f || gap > (Trick == Skill.Swing ? SwingReach * 0.6f : SkillReach)) return false;
            skillWait = Species.skillCooldown * WildPower.SkillWait(Rank);
            castAt = Trick == Skill.Swing ? transform.position : enemy.transform.position;
            if (Instant) { Perform(Trick); return true; }
            casting = Trick;
            castLeft = CastSeconds;
            Fx.Circle(castAt, Palette.Danger, Area(Trick), CastSeconds);
            Fx.Ring(castAt, Palette.Danger, Area(Trick), CastSeconds);
            Sfx.Play(Sound.Warning, 0.4f, 0f, 1.3f);
            return true;
        }

        void Aim()
        {
            if (casting == Skill.Sting && target != null) castAt = target.transform.position;
            Face(castAt - transform.position);
            Move(Vector3.zero);
            punch = 0.6f + 0.4f * Mathf.Sin(Time.time * 30f);
            if ((castLeft -= Time.deltaTime) > 0f) return;
            castLeft = 0f;
            Perform(casting);
        }

        void StopCast() => castLeft = 0f;

        void Perform(Skill skill)
        {
            string title = TitleOf(skill);
            if (Cast(skill)) Announce(title);
        }

        void Announce(string title)
        {
            punch = 2f;
            Fx.WorldText(Center + Vector3.up * (1f + transform.localScale.y), title, Color.Lerp(ElementChart.Color(Element), Palette.Cream, 0.4f), 0.13f);
            Sfx.Play(Sfx.Of(Element));
        }

        public float SkillLeft => Instance != null ? Mathf.Max(0f, Instance.skillReady - Time.time) : 0f;
        bool Guarding => Time.time < guardUntil;
        bool Shelled => Guarding && Species.skill == Skill.Shell;
        bool Swollen => Guarding && Species.skill == Skill.Taunt;

        void ClearSkill()
        {
            guardUntil = slimeUntil = provokedUntil = spinLeft = 0f;
            skillWait = castLeft = 0f;
            dashing = false;
            ClearStatus();
        }

        public bool UseSkill()
        {
            if (mode != Mode.Ally || IsDown || SkillLeft > 0f || dashing || !Cast(Species.skill)) return false;
            Instance.skillReady = Time.time + Species.skillCooldown;
            Announce(Species.skillName);
            Feel.Kick(5f);
            return true;
        }

        bool Cast(Skill skill)
        {
            if (skill == Skill.Heal) return mode == Mode.Wild ? HealWild() : Heal();
            if (skill == Skill.Tailwind) return Tailwind();
            if (!Fair(target)) return false;
            // 한 상대만 노리는 기술도 표시 밖으로 나가면 빗나간다
            if (mode == Mode.Wild && (skill == Skill.Drain || skill == Skill.Dash) && !target.Caught(castAt, Area(skill))) return false;
            Vector3 center = mode == Mode.Wild ? castAt : target.transform.position;
            switch (skill)
            {
                case Skill.LavaPool:
                    Fx.Skill(Element.Fire, center, 4f);
                    SkillZone.Open(Skill.LavaPool, center, 4f, 5f, Might * 0.7f, Foes);
                    DamageArea(center, 4f, Might, Element, Foes, this);
                    return true;
                case Skill.Sandstorm:
                    SkillZone.Open(Skill.Sandstorm, center, 6f, 5f, Might * 0.4f, Foes);
                    DamageArea(center, 6f, Might * 0.8f, Element, Foes, this);
                    return true;
                case Skill.Glare: return Glare(center);
                case Skill.Sting: return Sting();
                case Skill.Shell: return Guard(ShellSeconds);
                case Skill.Gather:
                    DamageArea(center, 8f, Might * 1.5f, Element, Foes, this);
                    SkillZone.Open(Skill.Gather, center, 8f, 1.6f, 0f, Foes);
                    return true;
                case Skill.Dash:
                    StartCoroutine(Dash());
                    return true;
                case Skill.Swing: return SwingShell(center);
                case Skill.Taunt: return Guard(TauntSeconds);
                case Skill.Snowball: return Blast(center, 3.5f, 1.8f, foe => foe.Slow(foe is PlayerController ? 2f : 4f));
                case Skill.Frost:
                    SkillZone.Open(Skill.Frost, center, 5f, 6f, 0f, Foes);
                    return Blast(center, 5f, 1.2f, foe => Daze(foe, 1.5f));
                case Skill.Iceberg:
                    Fx.Skill(Element.Ice, center, 6f);
                    return Blast(center, 6f, 3.2f, foe => Daze(foe, 2f));
                case Skill.Root:
                    if (mode == Mode.Ally) GameManager.Instance.player.Heal(0.15f);
                    return Blast(center, 5f, 1f, foe => Daze(foe, 4f));
                case Skill.Spores: return Blast(center, 5.5f, 1.3f, foe => foe.Blind(6f));
                case Skill.Wave: return Blast(center, 6f, 1.8f, foe => foe.Push(foe.transform.position - transform.position, 30f));
                case Skill.Drain: return Drain();
                default:
                    slimeUntil = Time.time + SlimeSeconds;
                    slimeAt = transform.position;
                    SkillZone.Open(Skill.Slime, center, 4.5f, SlimeSeconds, 0f, Foes);
                    DamageArea(center, 4.5f, Might * 1.5f, Element, Foes, this);
                    return true;
            }
        }

        bool Blast(Vector3 center, float radius, float power, System.Action<Combatant> effect)
        {
            Color color = ElementChart.Color(Element);
            DamageArea(center, radius, Might * power, Element, Foes, this);
            foreach (var foe in FoesNear(center, radius)) effect(foe);
            Fx.Circle(center, color, radius, 0.8f);
            Fx.Ring(center, color, radius * 1.4f, 0.5f);
            Fx.Burst(center + Vector3.up, color, 40, 9f);
            Feel.Shake(0.3f, center);
            return true;
        }

        bool Drain()
        {
            var prey = target;
            Vector3 from = prey.Center;
            float before = prey.Hp;
            prey.TakeDamage(Might * 3.5f, Element, this);
            if (mode == Mode.Ally || !KeepsWounds) Hp = Mathf.Min(MaxHp, Hp + (before - prey.Hp) * 0.5f);
            if (Instance != null) Instance.HpRatio = HpRatio;
            for (float t = 0f; t < 1f; t += 0.05f) Fx.Trail(Vector3.Lerp(from, Center, t), Palette.Water, 0.6f);
            Fx.Ring(transform.position, Palette.Heal, Radius * 3f + 1f, 0.7f);
            return true;
        }

        bool HealWild()
        {
            Hp = Mathf.Min(MaxHp, Hp + MaxHp * WildHeal);
            Fx.Ring(transform.position, Palette.Heal, Radius * 3f + 1f, 0.7f);
            Fx.Burst(Center, Palette.Heal, 18, 4f);
            return true;
        }

        bool Heal()
        {
            var player = GameManager.Instance.player;
            if (player.HpRatio >= 1f && HpRatio >= 1f)
            {
                GameUI.Instance.Toast("체력이 이미 가득합니다");
                return false;
            }
            player.Heal(0.25f);
            Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.35f);
            Instance.HpRatio = HpRatio;
            foreach (var c in new Combatant[] { player, this })
            {
                Fx.Ring(c.transform.position, Palette.Heal, c.Radius * 3f + 1f, 0.7f);
                Fx.Burst(c.Center, Palette.Heal, 18, 4f);
                Fx.Burst(c.Center, Palette.Water, 14, 6f);
            }
            return true;
        }

        bool Tailwind()
        {
            var player = GameManager.Instance.player;
            foreach (var c in mode == Mode.Ally ? new Combatant[] { player, this } : new Combatant[] { this })
            {
                c.Hasten(HasteSeconds);
                Fx.Ring(c.transform.position, Palette.Wind, 3f, 0.6f);
                Fx.Burst(c.Center, Palette.Wind, 24, 7f);
            }
            return true;
        }

        bool Glare(Vector3 center)
        {
            DamageArea(center, 5f, Might * 1.5f, Element, Foes, this);
            foreach (var foe in FoesNear(center, 5f))
            {
                Daze(foe, StunSeconds);
                Fx.WorldText(foe.Center + Vector3.up * foe.transform.localScale.y, foe is PlayerController ? "느려짐" : "기절", Palette.Gold, 0.15f);
            }
            Fx.Flash(center + Vector3.up, Palette.Gold, 16f, 0.45f);
            Fx.Flash(Center, Palette.Cream, 5f, 0.3f);
            Fx.Ring(center, Palette.Gold, 7f, 0.6f);
            Fx.Burst(center + Vector3.up, Palette.Gold, 60, 13f);
            Feel.Shake(0.3f);
            return true;
        }

        bool Sting()
        {
            Vector3 from = Center + (target.Center - Center).normalized * Radius;
            Face(target.transform.position - transform.position, 100f);
            for (float t = 0f; t < 1f; t += 0.04f) Fx.Trail(Vector3.Lerp(from, target.Center, t), Palette.Magic, 0.4f);
            Fx.Flash(from, Palette.Magic, 2.5f);
            Projectile.Launch(this, from, target.Center - from, mode == Mode.Wild ? 24f : 38f, Might * 5f, Element, target, turn: mode == Mode.Wild ? 1.2f : 5f);
            return true;
        }

        bool Guard(float seconds)
        {
            guardUntil = Time.time + seconds;
            if (Species.skill == Skill.Taunt) foreach (var foe in FoesNear(transform.position, TauntReach)) (foe as Creature)?.Provoke(this, seconds);
            else if (target is Creature enemy) enemy.Provoke(this, seconds);
            Color color = ElementChart.Color(Element);
            Fx.Circle(transform.position, color, Radius * 2.6f, seconds);
            Fx.Ring(transform.position, color, Species.skill == Skill.Taunt ? TauntReach : 3f, 0.6f);
            Fx.Dust(transform.position, 14);
            if (Species.skill == Skill.Taunt) Sfx.Play(Sound.Roar, 0.5f, 0f, 1.4f);
            return true;
        }

        void Provoke(Combatant by, float seconds)
        {
            target = by;
            alerted = true;
            provokedUntil = Time.time + seconds;
            Fx.WorldText(transform.position + Vector3.up * (Species.height * transform.localScale.y + 0.9f), "!", Palette.Danger, 0.22f);
        }

        bool SwingShell(Vector3 center)
        {
            if (mode == Mode.Ally && Vector3.Distance(center, transform.position) > SwingReach + target.Radius)
            {
                if (mode == Mode.Ally) GameUI.Instance.Toast("적에게 더 가까이 가야 합니다");
                return false;
            }
            if (mode == Mode.Ally) center = transform.position;
            spinLeft = SpinSeconds;
            DamageArea(center, SwingReach, Might * 2.6f, Element, Foes, this);
            foreach (var foe in FoesNear(center, SwingReach)) foe.Push(foe.transform.position - center, 45f);
            Fx.Ring(transform.position + Vector3.up * 0.5f, Palette.Earth, SwingReach * 1.2f, 0.45f);
            Fx.Dust(transform.position, 34);
            Sfx.Play(Sound.Slam, 0.6f);
            Feel.Shake(0.6f);
            return true;
        }

        IEnumerator Dash()
        {
            dashing = true;
            Body.enabled = false;
            Vector3 home = transform.position;
            var first = target;
            var stung = new List<Combatant>();
            for (int i = 0; i < DashHits; i++)
            {
                var next = NextSting(first, stung);
                if (next == null) { stung.Clear(); next = NextSting(first, stung); }
                if (next == null) break;
                stung.Add(next);
                Vector3 away = transform.position - next.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                yield return Fly(next.transform.position - Quaternion.Euler(0f, 50f, 0f) * away.normalized * (next.Radius + Radius));
                if (next.Targetable && InDash(next)) next.TakeDamage(Might * 0.8f, Element, this);
            }
            yield return Fly(home);
            Teleport(home);
            dashing = false;
        }

        bool InDash(Combatant c) => mode == Mode.Ally || c.Caught(castAt, Area(Skill.Dash));

        Combatant NextSting(Combatant first, List<Combatant> stung) =>
            Nearest(transform.position, 10f, c => c.Team == Foes && !stung.Contains(c) && InDash(c) && (c == first || mode == Mode.Wild || (c is Creature wild && wild.IsAggressive)));

        IEnumerator Fly(Vector3 to)
        {
            Vector3 from = transform.position;
            Vector3 way = to - from;
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(way);
            for (float t = 0f; t < 1f; t += Time.deltaTime / DashSeconds)
            {
                transform.position = Vector3.Lerp(from, to, t);
                Fx.Trail(Center, Palette.Wind, 0.8f);
                Fx.Trail(Center, Palette.Water, 0.5f);
                yield return null;
            }
            transform.position = to;
        }

        /// 다시 쓰는 몸이라, 기억해 둔 상대가 그 사이 같은 편으로 나타났을 수도 있다.
        bool Fair(Combatant c) => c != null && c.isActiveAndEnabled && c.Targetable && c.Team == Foes;

        /// 군소는 기절, 감속, 밀치기, 도발에 걸리지 않는다.
        List<Combatant> FoesNear(Vector3 center, float radius)
        {
            var found = new List<Combatant>();
            foreach (var c in All)
                if (c.Team == Foes && !(c is Boss) && c.Targetable && !c.Evading && c.Caught(center, radius)) found.Add(c);
            return found;
        }

        /// 채집가는 기절 대신 잠깐 느려진다. 조작을 빼앗지 않는다.
        static void Daze(Combatant foe, float seconds)
        {
            if (foe is PlayerController) foe.Slow(Mathf.Min(seconds, 2f));
            else foe.Stun(seconds);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void AnimateSkill()
        {
            if (!Stunned) skillWait -= Time.deltaTime;
            if (Hasted && Random.value < 20f * Time.deltaTime)
            {
                Fx.Trail(transform.position + Vector3.up * 0.4f, Palette.Wind, 0.5f);
                if (mode == Mode.Ally) Fx.Trail(GameManager.Instance.player.transform.position + Vector3.up * 0.4f, Palette.Wind, 0.5f);
            }
            if (Stunned && Random.value < 40f * Time.deltaTime)
                Fx.Trail(transform.position + Quaternion.Euler(0f, Time.time * 400f, 0f) * Vector3.forward * Radius + Vector3.up * (Species.height * transform.localScale.y + 0.3f), Palette.Gold, 0.7f);
            if (Time.time < slimeUntil && Flat(transform.position - slimeAt) > 1.4f)
            {
                slimeAt = transform.position;
                SkillZone.Open(Skill.Slime, slimeAt, 1.6f, 4f, 0f, Foes);
            }
        }

        void Spin()
        {
            if (spinLeft <= 0f) return;
            spinLeft = Mathf.Max(0f, spinLeft - Time.deltaTime);
            model.localRotation = Quaternion.Euler(0f, spinLeft / SpinSeconds * 720f, 0f);
        }
    }
}
