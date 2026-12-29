using UnityEngine;

namespace TinyWorld
{
    public class PlayerAim
    {
        const float EnemyRange = 32f;
        const float EnemyAngle = 9f;
        const float ShrinkableAngle = 45f;

        readonly Transform body;
        readonly Transform eye;

        public PlayerAim(Transform body, Transform eye)
        {
            this.body = body;
            this.eye = eye;
        }

        public Vector3 Forward => eye.forward;

        public Combatant Enemy()
        {
            Combatant best = null;
            float bestAngle = EnemyAngle;
            foreach (var c in Combatant.All)
            {
                if (c.Team != Team.Wild || !c.Targetable) continue;
                if ((c.transform.position - body.position).sqrMagnitude > EnemyRange * EnemyRange) continue;
                float angle = Angle(c.Center);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = c;
            }
            return best;
        }

        public IShrinkable Shrinkable(float reach)
        {
            IShrinkable best = null;
            float bestScore = float.MaxValue;
            foreach (var c in Combatant.All)
                if (c is IShrinkable s && c.Team == Team.Wild && c.Targetable) Consider(s, reach + c.Radius, ref best, ref bestScore);
            foreach (var p in ShrinkableProp.All) Consider(p, reach, ref best, ref bestScore);
            return best;
        }

        void Consider(IShrinkable s, float reach, ref IShrinkable best, ref float bestScore)
        {
            // 매 프레임 여러 번, 모든 채집물에 불리므로 제곱근 없이 거리를 비교한다.
            if ((s.transform.position - body.position).sqrMagnitude > reach * reach) return;
            float angle = Angle(s.Center);
            if (angle > ShrinkableAngle) return;
            float score = angle + (s.CanShrink(out _) ? 0f : 60f);
            if (score >= bestScore) return;
            bestScore = score;
            best = s;
        }

        float Angle(Vector3 point) => Vector3.Angle(eye.forward, point - eye.position);
    }
}
