using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public enum ShotKind { Stone, Orb, Wave }

    /// <summary>
    /// 설계도 무기가 날리는 것. 새총 돌은 휘어 날아가 옆 달팽이에게 튕기고,
    /// 마법봉 물방울은 끝까지 따라가 터지고, 검의 불길은 앞에 있는 것을 모두 뚫고 지나간다.
    /// </summary>
    public class WeaponShot : MonoBehaviour
    {
        const float StoneSpeed = 27f, StoneFall = 14f, BounceRange = 8f, BounceLoss = 0.7f;
        const float OrbSpeed = 15f, OrbTurn = 6f, OrbSlow = 2.5f;
        const float WaveSpeed = 22f, WaveWide = 1.7f, WaveSeconds = 0.5f;
        const int Bounces = 2;

        static readonly Pool<GameObject, WeaponShot> pool = new Pool<GameObject, WeaponShot>(prefab => Instantiate(prefab).AddComponent<WeaponShot>());

        readonly List<Combatant> struck = new List<Combatant>();
        ShotKind kind;
        Combatant source, target;
        Weapon weapon;
        GameObject shape;
        Vector3 velocity;
        float damage, life, size;
        int bounces;

        static GameObject ShapeOf(ShotKind kind)
        {
            var goods = VillageGoods.Now;
            var made = goods == null ? null : kind == ShotKind.Stone ? goods.stone : kind == ShotKind.Orb ? goods.orb : goods.wave;
            return made != null ? made : GameManager.Instance.database.cotton;
        }

        public static void Launch(ShotKind kind, Combatant source, Weapon weapon, float damage, Vector3 from, Vector3 direction, Combatant target)
        {
            if (source.Blinded)
            {
                direction = Quaternion.Euler(0f, Random.Range(25f, 50f) * (Random.value < 0.5f ? -1f : 1f), 0f) * direction;
                target = null;
            }
            var prefab = ShapeOf(kind);
            var shot = pool.Take(prefab);
            shot.shape = prefab;
            shot.kind = kind;
            shot.source = source;
            shot.weapon = weapon;
            shot.damage = damage;
            shot.target = target;
            shot.struck.Clear();
            shot.bounces = kind == ShotKind.Stone ? Bounces : 0;
            shot.size = kind == ShotKind.Orb ? 0.2f : 1f;
            shot.transform.position = from;
            if (kind == ShotKind.Stone) shot.Throw(target != null ? target.Center : from + direction.normalized * weapon.reach);
            else
            {
                float speed = kind == ShotKind.Orb ? OrbSpeed : WaveSpeed;
                if (kind == ShotKind.Wave) direction.y = 0f;
                shot.velocity = direction.normalized * speed;
                shot.life = kind == ShotKind.Orb ? weapon.reach * 1.3f / speed : WaveSeconds;
            }
            shot.Turn();
            shot.gameObject.SetActive(true);
        }

        // 떨어지는 만큼 위로 던져 goal에 맞춘다
        void Throw(Vector3 goal)
        {
            Vector3 way = goal - transform.position;
            float seconds = Mathf.Max(0.05f, way.magnitude / StoneSpeed);
            velocity = way / seconds + Vector3.up * (StoneFall * seconds * 0.5f);
            life = seconds + 0.6f;
        }

        void Turn()
        {
            if (kind == ShotKind.Stone) transform.Rotate(540f * Time.deltaTime, 260f * Time.deltaTime, 0f, Space.Self);
            else if (velocity.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(velocity);
            transform.localScale = Vector3.one * size;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { End(null); return; }

            if (kind == ShotKind.Stone) velocity += Vector3.down * (StoneFall * Time.deltaTime);
            if (kind == ShotKind.Orb)
            {
                if (target == null || !target.Targetable) target = Next(transform.position, 7f);
                if (target != null) velocity = Vector3.RotateTowards(velocity, (target.Center - transform.position).normalized * OrbSpeed, OrbTurn * Time.deltaTime, 0f);
                size = Mathf.MoveTowards(size, 1f, 3.5f * Time.deltaTime);
            }
            if (kind == ShotKind.Wave) size = 1f + (WaveSeconds - life) * 1.2f;

            Vector3 from = transform.position, step = velocity * Time.deltaTime;
            float wide = kind == ShotKind.Wave ? WaveWide * size : kind == ShotKind.Orb ? 0.45f : 0.35f;
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                if (i >= Combatant.All.Count) continue;
                var c = Combatant.All[i];
                if (c.Team != Team.Wild || !c.Targetable || struck.Contains(c)) continue;
                if (Away(c.Center, from, from + step) > c.Radius + wide) continue;
                if (kind != ShotKind.Wave) { transform.position = from + step; End(c); return; }
                struck.Add(c);
                c.TakeDamage(damage, weapon.element, source);
            }
            if (step.sqrMagnitude > 0f && Physics.Raycast(from, step, out var wall, step.magnitude, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && wall.collider.GetComponent<Combatant>() == null)
            {
                transform.position = wall.point;
                End(null);
                return;
            }
            transform.position = from + step;
            Turn();
            if (kind == ShotKind.Wave) Fx.Trail(from + Random.insideUnitSphere * wide * 0.6f, Color.Lerp(Palette.Fire, Palette.Gold, Random.value), 0.5f);
            else Fx.Trail(from, kind == ShotKind.Orb ? Color.Lerp(Palette.Water, Palette.Cream, 0.35f) : Palette.Gold, kind == ShotKind.Orb ? 0.4f : 0.18f);
        }

        void End(Combatant hit)
        {
            var at = transform.position;
            if (kind == ShotKind.Orb) { Release(); Pop(at); return; }
            if (hit == null)
            {
                Release();
                Fx.Burst(at, kind == ShotKind.Wave ? Palette.Fire : Palette.Gold, 6, 3.5f);
                return;
            }
            struck.Add(hit);
            float hurt = damage;
            var next = bounces > 0 ? Next(at, BounceRange) : null;
            if (next == null) Release();
            else
            {
                bounces--;
                damage *= BounceLoss;
                target = next;
                transform.position = at + (next.Center - at).normalized * 0.1f;
                Throw(next.Center);
                Fx.Flash(at, Palette.Gold, 1.4f, 0.12f);
            }
            hit.TakeDamage(hurt, weapon.element, source);
        }

        // 물방울이 터지며 둘레를 모두 때리고 느리게 만든다
        void Pop(Vector3 at)
        {
            Fx.Ring(at + Vector3.down * 0.4f, Palette.Water, weapon.splash, 0.45f);
            Fx.Burst(at, Color.Lerp(Palette.Water, Palette.Cream, 0.4f), 16, 6f);
            Fx.Flash(at, Palette.Cream, 2.4f, 0.16f);
            Sfx.Play(Sound.Water, 0.6f, 0.1f, 1.25f);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                if (i >= Combatant.All.Count) continue;
                var c = Combatant.All[i];
                if (c.Team != Team.Wild || !c.Targetable || Vector3.Distance(c.Center, at) > weapon.splash + c.Radius) continue;
                c.Slow(OrbSlow);
                c.TakeDamage(damage, weapon.element, source);
            }
        }

        Combatant Next(Vector3 at, float range) => Combatant.Nearest(at, range, c => c.Team == Team.Wild && !struck.Contains(c));

        void Release() => pool.Give(shape, this);

        static float Away(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + ab * t);
        }
    }
}
