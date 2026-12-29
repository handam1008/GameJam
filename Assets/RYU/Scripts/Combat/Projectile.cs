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
        float life;
        float turn;
        GameObject shape;
        TrailRenderer[] trails;
        ParticleSystem[] halos;
        Light[] lights;

        static readonly Pool<GameObject, Projectile> pool = new Pool<GameObject, Projectile>(Build);

        static Projectile Build(GameObject prefab)
        {
            var p = Instantiate(prefab).AddComponent<Projectile>();
            p.trails = p.GetComponentsInChildren<TrailRenderer>();
            p.halos = p.GetComponentsInChildren<ParticleSystem>();
            p.lights = p.GetComponentsInChildren<Light>();
            return p;
        }

        void Release() => pool.Give(shape, this);

        public static void Launch(Combatant source, Vector3 from, Vector3 direction, float speed, float damage, Element element, Combatant homing = null, GameObject shape = null, float seconds = 3f, float turn = 5f)
        {
            if (source.Blinded) direction = Quaternion.Euler(0f, Random.Range(25f, 50f) * (Random.value < 0.5f ? -1f : 1f), 0f) * direction;
            if (shape == null) shape = GameManager.Instance.database.projectile;
            var p = pool.Take(shape);
            p.shape = shape;
            p.transform.position = from;
            p.gameObject.SetActive(true);
            p.Paint(ElementChart.Color(element));
            p.life = seconds;
            p.source = source;
            p.targetTeam = source.Team == Team.Player ? Team.Wild : Team.Player;
            p.velocity = direction.normalized * speed;
            p.damage = damage;
            p.element = element;
            p.homing = source.Blinded ? null : homing;
            p.turn = turn;
        }

        void Paint(Color color)
        {
            foreach (var trail in trails)
            {
                trail.Clear();
                trail.startColor = color;
                trail.endColor = color.Alpha(0f);
            }
            foreach (var particles in halos)
            {
                var main = particles.main;
                main.startColor = color;
            }
            foreach (var light in lights) light.color = color;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Release(); return; }

            if (homing != null && homing.Targetable)
            {
                Vector3 wanted = (homing.Center - transform.position).normalized * velocity.magnitude;
                velocity = Vector3.RotateTowards(velocity, wanted, turn * Time.deltaTime, 0f);
            }

            Vector3 from = transform.position;
            Vector3 step = velocity * Time.deltaTime;

            foreach (var c in Combatant.All)
            {
                if (c == null || c.Team != targetTeam || !c.Targetable) continue;
                if (DistanceToSegment(c.Center, from, from + step) > c.Radius + HitRadius) continue;
                transform.position = from + step;
                Hit(c);
                return;
            }

            if (Physics.Raycast(from, step, out var hit, step.magnitude, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<Combatant>() == null)
            {
                Hit(null);
                return;
            }
            transform.position = from + step;
        }

        void Hit(Combatant target)
        {
            if (target == null) Fx.Burst(transform.position, ElementChart.Color(element), 7, 4f);
            Release();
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
