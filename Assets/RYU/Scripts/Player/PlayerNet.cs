using System;
using UnityEngine;

namespace TinyWorld
{
    [Serializable]
    public class PlayerNet : ITickable
    {
        const float SwingSeconds = 0.32f;

        public float swingInterval = 0.45f;

        Action onHit;
        Creature covering;
        float wait, hitLeft;

        public float Swinging { get; private set; }
        public bool Covering => covering != null && covering.Covered;
        public bool Ready => wait <= 0f && !Covering;

        public void Swing(Action hit)
        {
            wait = swingInterval;
            Swinging = 1f;
            hitLeft = SwingSeconds * 0.4f;
            onHit = hit;
        }

        public void Dip() => Swinging = Mathf.Max(Swinging, 0.6f);
        public void Cover(Creature creature) => covering = creature;

        public void Tick()
        {
            wait -= Time.deltaTime;
            Swinging = Mathf.MoveTowards(Swinging, 0f, Time.deltaTime / SwingSeconds);
            if (onHit == null || (hitLeft -= Time.deltaTime) > 0f) return;
            var hit = onHit;
            onHit = null;
            hit();
        }
    }
}
