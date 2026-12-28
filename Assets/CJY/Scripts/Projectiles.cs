using System.Collections;
using UnityEngine;

namespace TinyPalworld
{
    /// <summary>포획 그물. 맞으면 세 번 흔들린 뒤 성공/실패가 정해집니다.</summary>
    public class NetProjectile : MonoBehaviour
    {
        Creature target;
        Vector3 vel;
        float life = 1.8f;
        bool busy;

        public static void Throw(Vector3 from, Vector3 aim, Creature target)
        {
            var n = new GameObject("Net").AddComponent<NetProjectile>();
            n.transform.position = from;
            n.target = target;
            n.vel = (aim - from).normalized * 24f + Vector3.up * 1.5f;
            Shapes.Part(n.transform, Shape.Sphere, Shapes.Lit("#F5F0E1"), Vector3.zero, Vector3.one * 0.4f);
            for (int i = 0; i < 3; i++)
                Shapes.Part(n.transform, Shape.Cylinder, Shapes.Lit("#E8604C"), Vector3.zero, new Vector3(0.43f, 0.02f, 0.43f), new Vector3(i * 60, 0, i * 60));
        }

        void Update()
        {
            if (busy) return;
            float dt = Time.deltaTime;
            life -= dt;
            if (target && !target.caught) vel = Vector3.RotateTowards(vel, (target.Center - transform.position).normalized * vel.magnitude, 7 * dt, 0);
            else vel += Vector3.down * 9 * dt;
            transform.position += vel * dt;
            transform.Rotate(700 * dt, 300 * dt, 0);
            var hit = Game.I.world.Nearest(transform.position, 4f, c => Vector3.Distance(c.Center, transform.position) < c.pal.species.size * 0.6f + 0.4f);
            if (hit) { StartCoroutine(Catch(hit)); return; }
            if (life <= 0 || transform.position.y < World.Height(transform.position) - 0.2f)
            {
                Burst.Spawn(transform.position, "#F5F0E1", 6, 2);
                Destroy(gameObject);
            }
        }

        IEnumerator Catch(Creature c)
        {
            busy = true;
            c.caught = true;
            float chance = c.CatchChance();
            Sfx.Play("hit");
            var full = c.transform.localScale;
            var center = c.Center;
            var origin = c.transform.position;
            transform.rotation = Quaternion.identity;
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                float k = t / 0.25f;
                c.transform.localScale = full * Mathf.Lerp(1, 0.05f, k);
                c.transform.position = Vector3.Lerp(origin, center, k);
                transform.position = center;
                transform.localScale = Vector3.one * Mathf.Lerp(1, 2.2f, k);
                yield return null;
            }
            bool success = Random.value < chance;
            int shakes = success ? 3 : Random.Range(1, 4);
            for (int i = 0; i < shakes; i++)
            {
                Sfx.Play("shake");
                for (float t = 0; t < 0.38f; t += Time.deltaTime)
                {
                    transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t / 0.38f * Mathf.PI * 2) * 28);
                    yield return null;
                }
            }
            if (success)
            {
                Burst.Spawn(center, "#FFE066", 20, 6);
                Sfx.Play("catch");
                Game.I.CaughtPal(c.pal);
                Game.I.world.RemoveWild(c);
            }
            else
            {
                Burst.Spawn(center, "#F5F0E1", 12);
                Sfx.Play("fail");
                Game.I.ui.Popup(center, "빠져나왔다!", "#FF9C8A");
                c.transform.localScale = full;
                c.transform.position = origin;
                c.caught = false;
                if (c.stun <= 0) c.Provoke(null); else c.stun = Mathf.Max(c.stun, 4);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>원거리 무기의 물방울 탄.</summary>
    public class BubbleShot : MonoBehaviour
    {
        Vector3 vel; float damage, life;

        public static void Fire(Vector3 from, Vector3 aim, WeaponDef w)
        {
            var b = new GameObject("BubbleShot").AddComponent<BubbleShot>();
            b.transform.position = from;
            b.vel = (aim - from).normalized * 34; b.damage = w.damage; b.life = w.range / 34;
            Shapes.Part(b.transform, Shape.Sphere, Shapes.Glass("#5EC8F2", 0.8f), Vector3.zero, Vector3.one * 0.35f);
        }

        void Update()
        {
            transform.position += vel * Time.deltaTime;
            life -= Time.deltaTime;
            var hit = Game.I.world.Nearest(transform.position, 4f, c => c.Alive && Vector3.Distance(c.Center, transform.position) < c.pal.species.size * 0.55f + 0.35f);
            if (hit) Game.I.PlayerHits(hit, damage);
            if (hit || life <= 0 || transform.position.y < World.Height(transform.position))
            {
                Burst.Spawn(transform.position, "#5EC8F2", 5, 2, 0.1f);
                Destroy(gameObject);
            }
        }
    }
}
