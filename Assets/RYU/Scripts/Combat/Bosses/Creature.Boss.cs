using UnityEngine;

namespace TinyWorld
{
    /// Creature가 BossBrain에게 몸을 빌려주는 부분.
    public partial class Creature
    {
        BossBrain brain;

        public float Power => attack;
        public BossBrain Brain => brain != null && brain.enabled ? brain : null;

        void AttachBrain() => brain = BossBrain.Attach(gameObject, Species);

        /// 야생 수호신과 우두머리만 패턴을 쓴다.
        void WakeBrain()
        {
            if (brain == null) return;
            brain.enabled = mode == Mode.Wild && Rank != Rank.Normal;
            if (brain.enabled) brain.Wake(this);
        }

        bool BossSteer(Combatant enemy) => mode == Mode.Wild && Brain != null && brain.Steer(enemy);

        float BossGuard(float amount, Combatant source) => mode == Mode.Wild && Brain != null ? brain.Guard(amount, source) : amount;

        /// 패턴이 몸을 움직인다. face가 있으면 그쪽을 본다.
        public void Drive(Vector3 velocity, Combatant face)
        {
            if (face != null) Face(face.transform.position - transform.position, 6f);
            else if (velocity.sqrMagnitude > 0.01f) Face(velocity, 10f);
            Move(velocity);
        }

        /// 몸을 부풀렸다 줄인다 (예고, 공격 순간).
        public void Pulse(float amount) => punch = Mathf.Max(punch, amount);

        public void HealBy(float ratio)
        {
            if (KeepsWounds) return;
            Hp = Mathf.Min(MaxHp, Hp + MaxHp * ratio);
            Fx.WorldText(Center + Vector3.up * (Radius + 1f), "체력 회복", Palette.Heal, 0.22f);
        }

        public void TurnTo(Vector3 point) => Face(point - transform.position, 30f);
    }
}
