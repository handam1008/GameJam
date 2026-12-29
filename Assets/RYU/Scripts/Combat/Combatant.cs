using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public enum Team { Player, Wild }

    [RequireComponent(typeof(CharacterController))]
    public abstract class Combatant : MonoBehaviour
    {
        public static readonly List<Combatant> All = new List<Combatant>();

        public Team Team { get; protected set; }
        public Element Element { get; protected set; }
        public float MaxHp { get; protected set; }
        public float Hp { get; protected set; }
        public string Label { get; protected set; }
        public int Level { get; protected set; } = 1;

        public bool IsDown => Hp <= 0f;
        public float HpRatio => MaxHp > 0f ? Hp / MaxHp : 0f;
        public virtual bool Targetable => !IsDown;
        /// <summary>구르는 중이거나 화면이 멈춰 있어 피해와 기술 효과를 받지 않는다</summary>
        public virtual bool Evading => false;
        protected virtual bool OverGround => false;
        public float LastHit { get; protected set; } = float.NegativeInfinity;
        public bool InFight => Time.time - LastHit < RecoverSeconds;
        public Vector3 Ahead(float seconds)
        {
            var way = Body.velocity;
            way.y = 0f;
            return transform.position + Vector3.ClampMagnitude(way, LeadSpeed) * seconds;
        }
        public float Radius => Body.radius * transform.localScale.x;
        public Vector3 Center => transform.position + Vector3.up * (Body.height * 0.5f * transform.localScale.y);

        CharacterController body;
        protected CharacterController Body => body != null ? body : body = GetComponent<CharacterController>();
        protected const float Gravity = 25f;
        const float SwimDepth = 0.7f;
        protected const float SubmergedDepth = 1f;
        const float RecoverSeconds = 10f;
        const float DrawnEdge = 0.94f;
        protected virtual float LeadSpeed => 7f;
        protected float sinceHit;
        protected float fallSpeed;
        protected float gravity = Gravity;
        Vector3 push;
        float slowUntil, stunUntil, blindUntil, hasteUntil;
        protected HitFlash flash;

        public bool Stunned => Time.time < stunUntil;
        public bool Slowed => Time.time < slowUntil;
        public bool Blinded => Time.time < blindUntil;
        public bool Hasted => Time.time < hasteUntil;
        protected float Pace => (Slowed ? 0.35f : 1f) * (Hasted ? 1.5f : 1f);

        public void Slow(float seconds) { if (!Evading) slowUntil = Mathf.Max(slowUntil, Time.time + seconds); }
        public void Stun(float seconds) { if (!Evading) stunUntil = Mathf.Max(stunUntil, Time.time + seconds); }
        public void Blind(float seconds) { if (!Evading) blindUntil = Mathf.Max(blindUntil, Time.time + seconds); }
        public void Hasten(float seconds) => hasteUntil = Mathf.Max(hasteUntil, Time.time + seconds);
        protected void ClearStatus() => slowUntil = stunUntil = blindUntil = hasteUntil = 0f;

        public bool Swimming { get; private set; }
        public bool Submerged { get; private set; }
        protected virtual bool Floats => true;
        protected virtual bool Planted => Body.isGrounded;
        protected virtual float FloatHeight => WorldLayout.WaterLevel - Body.height * transform.localScale.y * SwimDepth;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public virtual void TakeDamage(float amount, Element element, Combatant source)
        {
            if (!Targetable) return;
            sinceHit = 0f;
            LastHit = Time.time;
            float multiplier = ElementChart.Multiplier(element, Element);
            float damage = amount * multiplier * EdgeOf(source);
            Hp = Mathf.Max(0f, Hp - damage);
            ShowHit(element, multiplier);
            if (source != null) Push(transform.position - source.transform.position, multiplier > 1f ? 7f : 3f);
            if (source is PlayerController) Feel.Knock(transform.position - source.transform.position, 0.15f, 0.05f);
            Fx.DamageText(Center + Vector3.up, damage, multiplier);
            if (IsDown) OnDown();
        }

        protected float EdgeOf(Combatant source) => source != null ? CreatureInstance.Edge(source.Level, Level) : 1f;

        protected bool Neglected()
        {
            sinceHit += Time.deltaTime;
            return sinceHit >= RecoverSeconds;
        }

        protected void Recover()
        {
            sinceHit = 0f;
            Hp = MaxHp;
            Fx.Ring(transform.position, Palette.Leaf, Radius * 3f, 0.8f);
            Fx.WorldText(Center + Vector3.up * (Radius + 1f), "체력 회복", Palette.Leaf, 0.22f);
        }

        protected abstract void OnDown();

        protected virtual void ShowHit(Element element, float multiplier)
        {
            bool strong = multiplier > 1f;
            if (flash != null) flash.Play();
            Fx.Impact(Center, ElementChart.Color(element), strong);
            Sfx.Play(strong ? Sound.StrongHit : Sound.Hit, strong ? 0.9f : 0.6f);
            if (!strong) return;
            Feel.HitStop(0.07f);
            Feel.Shake(0.15f, Center);
        }

        public void Push(Vector3 direction, float strength)
        {
            if (Evading) return;
            direction.y = 0f;
            push = direction.normalized * strength;
        }

        protected void Move(Vector3 velocity)
        {
            var at = transform.position;
            float lift = FloatHeight - at.y;
            Swimming = Floats && lift > -0.15f && fallSpeed < 4f && WorldLayout.Height(at.x, at.z) < FloatHeight && !AirDome.Holds(at);
            Submerged = Swimming && lift > SubmergedDepth;
            if (Swimming) fallSpeed = Mathf.Lerp(fallSpeed, SwimSpeed(lift), 8f * Time.deltaTime);
            else fallSpeed = Planted && fallSpeed <= 0f ? -2f : fallSpeed - gravity * Time.deltaTime;
            velocity += push;
            push = Vector3.Lerp(push, Vector3.zero, 9f * Time.deltaTime);
            velocity.y = fallSpeed;
            velocity += SeaStream.At(at);
            Body.Move(velocity * Time.deltaTime);
        }

        protected virtual float SwimSpeed(float lift) => Mathf.Clamp(lift * 6f, -3f, 3f);

        protected void Face(Vector3 direction, float speed = 12f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), speed * Time.deltaTime);
        }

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
                if (c == null || !c.isActiveAndEnabled || !c.Targetable || !filter(c)) continue;
                float sqr = (c.transform.position - from).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = c;
            }
            return best;
        }

        public bool Caught(Vector3 center, float radius)
        {
            float distance = new Vector2(transform.position.x - center.x, transform.position.z - center.z).magnitude;
            return Team == Team.Player ? distance <= radius * DrawnEdge && !OverGround : distance <= radius + Radius;
        }

        public static void DamageArea(Vector3 center, float radius, float damage, Element element, Team targetTeam, Combatant source)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                // 한 번에 여럿이 쓰러지면 목록이 짧아진다
                if (i >= All.Count) continue;
                var c = All[i];
                if (c.Team != targetTeam || !c.Targetable) continue;
                if (c.Caught(center, radius)) c.TakeDamage(damage, element, source);
            }
        }
    }
}
