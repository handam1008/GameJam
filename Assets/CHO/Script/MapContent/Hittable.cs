using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>달팽이가 아니어도 채로 때릴 수 있는 것. 낙엽 더미와 버섯 북이 쓴다.</summary>
    public abstract class Hittable : MonoBehaviour
    {
        static readonly List<Hittable> all = new List<Hittable>();

        public float radius = 1.7f;

        /// <summary>한 번 휘두를 때 이런 것은 가장 가까운 하나만 맞는다</summary>
        protected virtual bool Alone => false;
        /// <summary>지금 때릴 수 있는지. 흩어진 낙엽은 다시 쌓일 때까지 맞지 않는다</summary>
        protected virtual bool Ready => true;

        protected static GameManager Game => GameManager.Instance;

        protected virtual void OnEnable() => all.Add(this);
        protected virtual void OnDisable() => all.Remove(this);

        public abstract void Hit();

        /// <summary>플레이어가 휘두른 자리에 있는 것을 때린다. 하나라도 맞았으면 true</summary>
        public static bool Swing(Vector3 from, Vector3 forward, float reach, float halfAngle)
        {
            Hittable nearest = null;
            float best = float.MaxValue;
            bool any = false;
            foreach (var thing in all.ToArray())
            {
                if (!thing.Ready) continue;
                Vector3 to = thing.transform.position - from;
                if (Mathf.Abs(to.y) > reach + 1f) continue;
                to.y = 0f;
                float far = to.magnitude - thing.radius;
                if (far > reach || far > 0f && Vector3.Angle(forward, to) > halfAngle + 15f) continue;
                if (!thing.Alone) { thing.Hit(); any = true; }
                else if (to.magnitude < best) (nearest, best) = (thing, to.magnitude);
            }
            if (nearest == null) return any;
            nearest.Hit();
            return true;
        }
    }
}
