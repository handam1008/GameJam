using UnityEngine;

namespace TinyWorld
{
    public class ThrownNet : MonoBehaviour
    {
        const float Speed = 26f;

        MonoBehaviour target;
        Vector3 velocity;
        float life = 0.6f;

        public static void Launch(Vector3 from, Vector3 direction, IShrinkable target)
        {
            var net = Instantiate(GameManager.Instance.database.net, from, Quaternion.identity).AddComponent<ThrownNet>();
            net.target = target as MonoBehaviour;
            net.velocity = direction.normalized * Speed;
            net.transform.localScale = Vector3.one * 0.3f;
        }

        void Update()
        {
            life -= Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.3f, life / 0.6f);
            transform.Rotate(0f, 540f * Time.deltaTime, 0f);
            Fx.Trail(transform.position, Palette.Cream, 0.18f);

            if (target != null && target.enabled)
            {
                life = Mathf.Max(life, 0.05f);
                Vector3 center = ((IShrinkable)target).Center;
                transform.position = Vector3.MoveTowards(transform.position, center, Speed * Time.deltaTime);
                if (Vector3.Distance(transform.position, center) < 0.3f) Land((IShrinkable)target);
                return;
            }
            velocity += Vector3.down * (30f * Time.deltaTime);
            transform.position += velocity * Time.deltaTime;
            if (life > 0f && transform.position.y > 0.1f) return;
            Fx.Dust(transform.position, 5);
            Destroy(gameObject);
        }

        void Land(IShrinkable caught)
        {
            if (!caught.CanShrink(out string reason))
            {
                Sfx.Play(Sound.Deny);
                GameUI.Instance.Toast(reason);
                Fx.Burst(transform.position, Palette.Cream, 10, 4f);
                Destroy(gameObject);
                return;
            }
            float size = caught is Combatant c ? c.Radius * 3.4f : 3.2f;
            transform.position = caught.Center;
            transform.localScale = Vector3.one * size;
            transform.SetParent(caught.transform, true);
            enabled = false;
            caught.Shrink();
        }
    }
}
