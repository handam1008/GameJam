using System;
using UnityEngine;

namespace TinyWorld
{
    public class PlayerNet : ITickable
    {
        const float SwingSeconds = 0.32f;

        Action onHit;
        Creature covering;
        float wait, hitLeft;

        public float Swinging { get; private set; }
        /// <summary>휘두르는 쪽. 검을 이어 벨 때 번갈아 바뀐다.</summary>
        public float Side { get; private set; } = 1f;
        /// <summary>몸까지 한 바퀴 도는 베기</summary>
        public bool Whirling { get; private set; }
        public bool Covering => covering != null && covering.Covered;
        public bool Ready => wait <= 0f && !Covering;

        public void Swing(float interval, Action hit, float side = 1f, bool whirl = false)
        {
            wait = interval;
            Swinging = 1f;
            Side = side;
            Whirling = whirl;
            hitLeft = SwingSeconds * 0.4f;
            onHit = hit;
        }

        public void Dip() => Swinging = Mathf.Max(Swinging, 0.6f);
        public void Cover(Creature creature) => covering = creature;

        public void Tick()
        {
            wait -= Time.deltaTime;
            Swinging = Mathf.MoveTowards(Swinging, 0f, Time.deltaTime / SwingSeconds);
            if (Swinging <= 0f) Whirling = false;
            if (onHit == null || (hitLeft -= Time.deltaTime) > 0f) return;
            var hit = onHit;
            onHit = null;
            hit();
        }
    }
}
