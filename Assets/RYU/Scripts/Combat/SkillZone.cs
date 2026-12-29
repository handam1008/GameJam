using UnityEngine;

namespace TinyWorld
{
    public class SkillZone : MonoBehaviour
    {
        const float StatusTick = 0.25f, DamageTick = 1f;

        Skill skill;
        Team targetTeam;
        float radius, damage, left, age, statusLeft, damageLeft;

        public static void Open(Skill skill, Vector3 center, float radius, float seconds, float damage, Team targetTeam)
        {
            var zone = new GameObject("SkillZone").AddComponent<SkillZone>();
            zone.transform.position = center;
            zone.skill = skill;
            zone.targetTeam = targetTeam;
            zone.radius = radius;
            zone.damage = damage;
            zone.left = seconds;
            zone.damageLeft = DamageTick;
            if (skill == Skill.LavaPool) Fx.Puddle(center, radius, Palette.Fire, Palette.Gold, seconds);
            if (skill == Skill.Slime) Fx.Puddle(center, radius, Palette.GrassTip, Palette.Heal, seconds);
            if (skill == Skill.Frost) Fx.Puddle(center, radius, Palette.Ice, Palette.Cream, seconds);
            if (skill == Skill.Gather) Fx.Circle(center, Palette.Magic, radius, seconds);
        }

        void Update()
        {
            age += Time.deltaTime;
            left -= Time.deltaTime;
            if (left <= 0f) { Destroy(gameObject); return; }

            Paint();
            statusLeft -= Time.deltaTime;
            damageLeft -= Time.deltaTime;
            bool touch = statusLeft <= 0f, burn = damageLeft <= 0f && damage > 0f;
            if (touch) statusLeft = StatusTick;
            if (burn) damageLeft = DamageTick;

            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                if (i >= Combatant.All.Count) continue;
                var c = Combatant.All[i];
                if (c.Team != targetTeam || !c.Targetable || c.Evading) continue;
                if (!c.Caught(transform.position, radius)) continue;
                Vector3 to = transform.position - c.transform.position;
                to.y = 0f;
                if (skill == Skill.Gather && !(c is Boss)) c.Push(to, Mathf.Max(0f, to.magnitude - c.Radius) * 5f);
                if (touch && (skill == Skill.Slime || skill == Skill.Frost)) c.Slow(0.6f);
                if (touch && skill == Skill.Sandstorm) c.Blind(1.5f);
                if (burn) c.TakeDamage(damage, skill == Skill.Sandstorm ? Element.Earth : Element.Fire, null);
            }
        }

        void Paint()
        {
            Vector3 center = transform.position;
            switch (skill)
            {
                case Skill.LavaPool:
                    if (Random.value < 14f * Time.deltaTime) Fx.Burst(center + Spot(), Palette.Fire, 4, 4f);
                    break;
                case Skill.Slime:
                    if (Random.value < 2f * radius * Time.deltaTime) Fx.Trail(center + Spot(), Palette.GrassTip, 0.4f);
                    break;
                case Skill.Frost:
                    if (Random.value < 2f * radius * Time.deltaTime) Fx.Trail(center + Spot(), Palette.Ice, 0.4f);
                    break;
                case Skill.Sandstorm:
                    Fx.Swirl(center, radius, 3.5f, age * 9f, Palette.Earth, false);
                    if (Random.value < 5f * Time.deltaTime) Fx.Ring(center + Vector3.up * Random.Range(0f, 2.5f), Palette.Earth, Random.Range(radius * 0.5f, radius), 0.5f);
                    break;
                case Skill.Gather:
                    Fx.Swirl(center, radius, 2.5f, age * 7f, Palette.Magic, true);
                    break;
            }
        }

        Vector3 Spot()
        {
            Vector2 p = Random.insideUnitCircle * radius;
            return new Vector3(p.x, 0.3f, p.y);
        }
    }
}
