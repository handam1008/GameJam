using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public enum Team { Player, Wild, Neutral }

    /// 체력을 가지고 싸우는 모든 것의 공통 부분.
    [RequireComponent(typeof(CharacterController))]
    public abstract class Combatant : MonoBehaviour
    {
        public static readonly List<Combatant> All = new List<Combatant>();

        public Team Team { get; protected set; }
        public Element Element { get; protected set; }
        public float MaxHp { get; protected set; }
        public float Hp { get; protected set; }
        public string Label { get; protected set; }

        public bool IsDown => Hp <= 0f;
        public float HpRatio => MaxHp > 0f ? Hp / MaxHp : 0f;
        public virtual bool Targetable => !IsDown && Team != Team.Neutral;
        public float Radius => Body.radius * transform.localScale.x;
        public Vector3 Center => transform.position + Vector3.up * (Body.height * 0.5f * transform.localScale.y);

        CharacterController body;
        protected CharacterController Body => body != null ? body : body = GetComponent<CharacterController>();
        float fallSpeed;
        Vector3 push;
        protected HitFlash flash;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public virtual void TakeDamage(float amount, Element element, Combatant source)
        {
            if (!Targetable) return;
            float multiplier = ElementChart.Multiplier(element, Element);
            float damage = amount * multiplier;
            Hp = Mathf.Max(0f, Hp - damage);
            ShowHit(element, multiplier);
            if (source != null) Push(transform.position - source.transform.position, multiplier > 1f ? 7f : 3f);
            Fx.DamageText(Center + Vector3.up, damage, multiplier);
            if (IsDown) OnDown();
        }

        protected abstract void OnDown();

        /// 맞은 순간의 번쩍임, 소리, 순간 정지
        protected virtual void ShowHit(Element element, float multiplier)
        {
            bool strong = multiplier > 1f;
            if (flash != null) flash.Play();
            Fx.Impact(Center, ElementChart.Color(element), strong);
            Sfx.Play(strong ? Sound.StrongHit : Sound.Hit, strong ? 0.9f : 0.6f);
            if (!strong) return;
            Feel.HitStop(0.055f);
            Feel.Shake(0.22f);
        }

        protected void Push(Vector3 direction, float strength)
        {
            direction.y = 0f;
            push = direction.normalized * strength;
        }

        /// 수평 속도로 이동하고 중력을 적용한다.
        protected void Move(Vector3 velocity)
        {
            fallSpeed = Body.isGrounded ? -2f : fallSpeed - 25f * Time.deltaTime;
            velocity += push;
            push = Vector3.Lerp(push, Vector3.zero, 9f * Time.deltaTime);
            velocity.y = fallSpeed;
            Body.Move(velocity * Time.deltaTime);
        }

        protected void Face(Vector3 direction, float speed = 12f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), speed * Time.deltaTime);
        }

        /// CharacterController가 켜진 채로는 transform 이동이 무시될 수 있어 잠시 끈다.
        public void Teleport(Vector3 position)
        {
            Body.enabled = false;
            transform.position = position;
            Body.enabled = true;
            fallSpeed = 0f;
            push = Vector3.zero;
        }

        public static Combatant Nearest(Vector3 from, float range, System.Predicate<Combatant> filter)
        {
            Combatant best = null;
            float bestSqr = range * range;
            foreach (var c in All)
            {
                if (!c.Targetable || !filter(c)) continue;
                float sqr = (c.transform.position - from).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = c;
            }
            return best;
        }

        /// 범위 피해
        public static void DamageArea(Vector3 center, float radius, float damage, Element element, Team targetTeam, Combatant source)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var c = All[i];
                if (c.Team != targetTeam || !c.Targetable) continue;
                Vector3 flat = c.transform.position - center;
                flat.y = 0f;
                if (flat.magnitude <= radius + c.Radius) c.TakeDamage(damage, element, source);
            }
        }
    }
}
