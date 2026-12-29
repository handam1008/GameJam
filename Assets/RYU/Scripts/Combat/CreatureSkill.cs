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

        public float SkillLeft => Instance != null ? Mathf.Max(0f, Instance.skillReady - Time.time) : 0f;
        bool Guarding => Time.time < guardUntil;
        bool Shelled => Guarding && Species.skill == Skill.Shell;
        bool Swollen => Guarding && Species.skill == Skill.Taunt;

        void ClearSkill()
        {
            guardUntil = slimeUntil = provokedUntil = spinLeft = 0f;
            dashing = false;
            ClearStatus();
        }

        public bool UseSkill()
        {
            if (mode != Mode.Ally || IsDown || SkillLeft > 0f || dashing || !Cast()) return false;
            Instance.skillReady = Time.time + Species.skillCooldown;
            punch = 2f;
            Fx.WorldText(Center + Vector3.up * (1f + transform.localScale.y), Species.skillName, Color.Lerp(ElementChart.Color(Element), Palette.Cream, 0.4f), 0.13f);
            Sfx.Play(Sfx.Of(Element));
            Feel.Kick(5f);
            return true;
        }

        bool Cast()
        {
            if (Species.skill == Skill.Heal) return Heal();
            if (Species.skill == Skill.Tailwind) return Tailwind();
            if (target == null || !target.Targetable) return false;
            Vector3 center = target.transform.position;
            switch (Species.skill)
            {
                case Skill.LavaPool:
                    Fx.Skill(Element.Fire, center, 4f);
                    SkillZone.Open(Skill.LavaPool, center, 4f, 5f, attack * 0.7f);
                    DamageArea(center, 4f, attack, Element, Team.Wild, this);
                    return true;
                case Skill.Sandstorm:
                    SkillZone.Open(Skill.Sandstorm, center, 6f, 5f, attack * 0.4f);
                    DamageArea(center, 6f, attack * 0.8f, Element, Team.Wild, this);
                    return true;
                case Skill.Glare: return Glare(center);
                case Skill.Sting: return Sting();
                case Skill.Shell: return Guard(ShellSeconds);
                case Skill.Gather:
                    DamageArea(center, 8f, attack * 1.5f, Element, Team.Wild, this);
                    SkillZone.Open(Skill.Gather, center, 8f, 1.6f, 0f);
                    return true;
                case Skill.Dash:
                    StartCoroutine(Dash());
                    return true;
                case Skill.Swing: return SwingShell(center);
                case Skill.Taunt: return Guard(TauntSeconds);
                case Skill.Snowball: return Blast(center, 3.5f, 1.8f, wild => wild.Slow(4f));
                case Skill.Frost:
                    SkillZone.Open(Skill.Frost, center, 5f, 6f, 0f);
                    return Blast(center, 5f, 1.2f, wild => wild.Stun(1.5f));
                case Skill.Iceberg:
                    Fx.Skill(Element.Ice, center, 6f);
                    return Blast(center, 6f, 3.2f, wild => wild.Stun(2f));
                case Skill.Root:
                    GameManager.Instance.player.Heal(0.15f);
                    return Blast(center, 5f, 1f, wild => wild.Stun(4f));
                case Skill.Spores: return Blast(center, 5.5f, 1.3f, wild => wild.Blind(6f));
                case Skill.Wave: return Blast(center, 6f, 1.8f, wild => wild.Push(wild.transform.position - transform.position, 30f));
                case Skill.Drain: return Drain();
                default:
                    slimeUntil = Time.time + SlimeSeconds;
                    slimeAt = transform.position;
                    SkillZone.Open(Skill.Slime, center, 4.5f, SlimeSeconds, 0f);
                    DamageArea(center, 4.5f, attack * 1.5f, Element, Team.Wild, this);
                    return true;
            }
        }

        bool Blast(Vector3 center, float radius, float power, System.Action<Creature> effect)
        {
            Color color = ElementChart.Color(Element);
            DamageArea(center, radius, attack * power, Element, Team.Wild, this);
            foreach (var wild in WildNear(center, radius)) effect(wild);
            Fx.Circle(center, color, radius, 0.8f);
            Fx.Ring(center, color, radius * 1.4f, 0.5f);
            Fx.Burst(center + Vector3.up, color, 40, 9f);
            Feel.Shake(0.3f);
            return true;
        }

        bool Drain()
        {
            var prey = target;
            Vector3 from = prey.Center;
            float before = prey.Hp;
            prey.TakeDamage(attack * 3.5f, Element, this);
            Hp = Mathf.Min(MaxHp, Hp + (before - prey.Hp) * 0.5f);
            Instance.HpRatio = HpRatio;
            for (float t = 0f; t < 1f; t += 0.05f) Fx.Trail(Vector3.Lerp(from, Center, t), Palette.Water, 0.6f);
            Fx.Ring(transform.position, Palette.Heal, Radius * 3f + 1f, 0.7f);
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
            foreach (var c in new Combatant[] { player, this })
            {
                c.Hasten(HasteSeconds);
                Fx.Ring(c.transform.position, Palette.Wind, 3f, 0.6f);
                Fx.Burst(c.Center, Palette.Wind, 24, 7f);
            }
            return true;
        }

        bool Glare(Vector3 center)
        {
            DamageArea(center, 5f, attack * 1.5f, Element, Team.Wild, this);
            foreach (var wild in WildNear(center, 5f))
            {
                wild.Stun(StunSeconds);
                Fx.WorldText(wild.Center + Vector3.up * wild.transform.localScale.y, "기절", Palette.Gold, 0.15f);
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
            Projectile.Launch(this, from, target.Center - from, 38f, attack * 5f, Element, target);
            return true;
        }

        bool Guard(float seconds)
        {
            guardUntil = Time.time + seconds;
            if (Species.skill == Skill.Taunt) foreach (var wild in WildNear(transform.position, TauntReach)) wild.Provoke(this, seconds);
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
            if (Vector3.Distance(center, transform.position) > SwingReach + target.Radius)
            {
                GameUI.Instance.Toast("적에게 더 가까이 가야 합니다");
                return false;
            }
            spinLeft = SpinSeconds;
            DamageArea(transform.position, SwingReach, attack * 2.6f, Element, Team.Wild, this);
            foreach (var wild in WildNear(transform.position, SwingReach)) wild.Push(wild.transform.position - transform.position, 45f);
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
                if (next.Targetable) next.TakeDamage(attack * 0.8f, Element, this);
            }
            yield return Fly(home);
            Teleport(home);
            dashing = false;
        }

        Combatant NextSting(Combatant first, List<Combatant> stung) =>
            Nearest(transform.position, 10f, c => c.Team == Team.Wild && !stung.Contains(c) && (c == first || (c is Creature wild && wild.IsAggressive)));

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

        static List<Creature> WildNear(Vector3 center, float radius)
        {
            var found = new List<Creature>();
            foreach (var c in All)
                if (c is Creature wild && wild.mode == Mode.Wild && wild.Targetable && Flat(wild.transform.position - center) <= radius + wild.Radius) found.Add(wild);
            return found;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void AnimateSkill()
        {
            if (Hasted && Random.value < 20f * Time.deltaTime)
            {
                Fx.Trail(transform.position + Vector3.up * 0.4f, Palette.Wind, 0.5f);
                Fx.Trail(GameManager.Instance.player.transform.position + Vector3.up * 0.4f, Palette.Wind, 0.5f);
            }
            if (Stunned && Random.value < 40f * Time.deltaTime)
                Fx.Trail(transform.position + Quaternion.Euler(0f, Time.time * 400f, 0f) * Vector3.forward * Radius + Vector3.up * (Species.height * transform.localScale.y + 0.3f), Palette.Gold, 0.7f);
            if (Time.time < slimeUntil && Flat(transform.position - slimeAt) > 1.4f)
            {
                slimeAt = transform.position;
                SkillZone.Open(Skill.Slime, slimeAt, 1.6f, 4f, 0f);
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
