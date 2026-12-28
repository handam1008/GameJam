using UnityEngine;

namespace TinyWorld
{
    public class Projectile : MonoBehaviour
    {
        const float HitRadius = 0.3f;

        Combatant source;
        Team targetTeam;
        Element element;
        Combatant homing;
        Vector3 velocity;
        float damage;
        float life = 3f;

        public static void Launch(Combatant source, Vector3 from, Vector3 direction, float speed, float damage, Element element, Combatant homing = null)
        {
            var go = Instantiate(GameManager.Instance.database.projectile, from, Quaternion.identity);
            Paint(go, ElementChart.Color(element));
            var p = go.AddComponent<Projectile>();
            p.source = source;
            p.targetTeam = source.Team == Team.Player ? Team.Wild : Team.Player;
            p.velocity = direction.normalized * speed;
            p.damage = damage;
            p.element = element;
            p.homing = homing;
        }

        static void Paint(GameObject go, Color color)
        {
            foreach (var trail in go.GetComponentsInChildren<TrailRenderer>())
            {
                trail.startColor = color;
                trail.endColor = color.Alpha(0f);
            }
            foreach (var particles in go.GetComponentsInChildren<ParticleSystem>())
            {
                var main = particles.main;
                main.startColor = color;
            }
            foreach (var light in go.GetComponentsInChildren<Light>()) light.color = color;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }

            if (homing != null && homing.Targetable)
            {
                Vector3 wanted = (homing.Center - transform.position).normalized * velocity.magnitude;
                velocity = Vector3.RotateTowards(velocity, wanted, 5f * Time.deltaTime, 0f);
            }

            Vector3 from = transform.position;
            Vector3 step = velocity * Time.deltaTime;

            foreach (var c in Combatant.All)
            {
                if (c.Team != targetTeam || !c.Targetable) continue;
                if (DistanceToSegment(c.Center, from, from + step) > c.Radius + HitRadius) continue;
                transform.position = from + step;
                Hit(c);
                return;
            }

            if (Physics.Raycast(from, step, out var hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<Combatant>() == null)
            {
                Hit(null);
                return;
            }
            transform.position = from + step;
        }

        void Hit(Combatant target)
        {
            if (target == null) Fx.Burst(transform.position, ElementChart.Color(element), 7, 4f);
            Destroy(gameObject);
            if (target != null) target.TakeDamage(damage, element, source);
        }

        static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + ab * t);
        }
    }
}
