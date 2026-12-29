using UnityEngine;

namespace TinyWorld
{
    /// 보스가 남기는 위험한 자리: 용암 웅덩이, 회오리, 포자 구름, 서리 장판 같은 것.
    /// 주인공 편(주인공과 꺼낸 달팽이)만 다친다. 움직이거나 따라올 수 있다.
    public class BossHazard : MonoBehaviour
    {
        const float Tick = 0.5f;

        Combatant source;
        Element element;
        float radius, left, damagePerTick, tickLeft;
        public Vector3 velocity;
        public Combatant follow;
        public float followTurn = 2f, speed;
        /// 양수면 가운데로 끌어당기고, 음수면 밀어낸다.
        public float pull;
        public float slowSeconds;
        /// 매 프레임 파티클을 뿌린다. 넘겨주는 값은 가운데와 반지름.
        public System.Action<Vector3, float> paint;

        public float Radius => radius;
        public Vector3 Center => transform.position;

        public static BossHazard Open(Combatant source, Vector3 center, float radius, float seconds, float damagePerSecond, Element element)
        {
            var zone = new GameObject("BossHazard").AddComponent<BossHazard>();
            zone.transform.position = center;
            zone.source = source;
            zone.element = element;
            zone.radius = radius;
            zone.left = seconds;
            zone.damagePerTick = damagePerSecond * Tick;
            zone.tickLeft = Tick * 0.5f;
            return zone;
        }

        public void Close() => left = 0f;

        bool Abandoned => source == null || !source.isActiveAndEnabled || source.IsDown || source is Boss { Engaged: false };

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f || GameManager.Instance == null || Abandoned) { Destroy(gameObject); return; }

            if (follow != null && follow.Targetable)
            {
                var want = follow.transform.position - transform.position;
                want.y = 0f;
                if (want.sqrMagnitude > 0.01f && speed > 0f)
                    velocity = Vector3.RotateTowards(velocity.sqrMagnitude > 0.01f ? velocity : want.normalized * speed, want.normalized * speed, followTurn * Time.deltaTime, speed);
            }
            if (velocity != Vector3.zero)
            {
                var at = transform.position + velocity * Time.deltaTime;
                at.y = Mathf.Lerp(at.y, WorldLayout.Height(at.x, at.z), 4f * Time.deltaTime);
                transform.position = at;
            }

            paint?.Invoke(transform.position, radius);

            bool hit = (tickLeft -= Time.deltaTime) <= 0f;
            if (hit) tickLeft = Tick;
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team != Team.Player || !c.Targetable) continue;
                var to = transform.position - c.transform.position;
                to.y = 0f;
                if (to.magnitude > radius + c.Radius) continue;
                if (pull != 0f) c.Push(pull > 0f ? to : -to, Mathf.Abs(pull));
                if (slowSeconds > 0f) c.Slow(slowSeconds);
                if (hit && damagePerTick > 0f && !c.Evading) c.TakeDamage(damagePerTick, element, source);
            }
        }
    }
}
