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

        // HUD, 타깃 표시, 안내 글이 한 프레임에 같은 조준을 여러 번 묻는다.
        // 같은 프레임에 눈과 몸이 그대로이고 고른 대상이 아직 잡을 수 있으면 지난 답을 다시 쓴다.
        struct Ask
        {
            public int frame;
            public float reach;
            public Vector3 eye, face, body;
        }

        Ask enemyAsk = new Ask { frame = -1 }, shrinkAsk = new Ask { frame = -1 };
        Combatant enemyAnswer;
        IShrinkable shrinkAnswer;

        Ask Now(float reach) => new Ask { frame = Time.frameCount, reach = reach, eye = eye.position, face = eye.forward, body = body.position };

        static bool Same(Ask a, Ask b) => a.frame == b.frame && a.reach == b.reach && a.eye == b.eye && a.face == b.face && a.body == b.body;

        static bool StillWild(Combatant c) => c != null && c.isActiveAndEnabled && c.Team == Team.Wild && c.Targetable;

        static bool StillThere(IShrinkable s)
        {
            if (s == null) return true;
            if (!(s is MonoBehaviour m) || m == null || !m.isActiveAndEnabled) return false;
            return !(s is Combatant c) || StillWild(c);
        }

        public Combatant Enemy()
        {
            var now = Now(0f);
            if (Same(now, enemyAsk) && (enemyAnswer is null || StillWild(enemyAnswer))) return enemyAnswer;
            enemyAsk = now;
            return enemyAnswer = FindEnemy();
        }

        public IShrinkable Shrinkable(float reach)
        {
            var now = Now(reach);
            if (Same(now, shrinkAsk) && StillThere(shrinkAnswer)) return shrinkAnswer;
            shrinkAsk = now;
            return shrinkAnswer = FindShrinkable(reach);
        }

        Combatant FindEnemy()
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

        IShrinkable FindShrinkable(float reach)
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
