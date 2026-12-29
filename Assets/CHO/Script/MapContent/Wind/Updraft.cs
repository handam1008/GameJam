using UnityEngine;

namespace TinyWorld
{
    /// <summary>절벽 아래에서 솟는 바람. 떨어진 플레이어를 벼랑 위까지 올려 준다.</summary>
    public class Updraft : SeaStream
    {
        public float radius = 3f;
        public float height = 24f;
        public float speed = 12f;
        [Tooltip("꼭대기에서 튀어나오는 힘")] public float leap = 12f;
        [Tooltip("내려 주는 자리")] public Transform land;

        bool carried;
        float drift;

        bool Holds(Vector3 at)
        {
            Vector3 away = at - transform.position;
            return away.y > -3f && away.y < height && away.x * away.x + away.z * away.z < radius * radius;
        }

        void Update()
        {
            var motor = (IMotor)Game.player;
            var at = Game.player.transform.position;
            drift -= Time.deltaTime;
            if (!Game.CanControl) { carried = false; drift = 0f; return; }
            if (Holds(at))
            {
                if (!carried) { Sfx.Play(Sound.Wind, 0.7f, 0f, 1.1f); Feel.Kick(4f); }
                carried = true;
                motor.FallSpeed = 0f;
                Fx.Trail(at + Random.insideUnitSphere, Palette.Wind, 0.4f);
                return;
            }
            if (carried && at.y >= transform.position.y + height)
            {
                motor.FallSpeed = leap;
                drift = 2.2f;
                Fx.Ring(at, Palette.Wind, 4f, 0.7f);
                Sfx.Play(Sound.Wind, 0.8f, 0f, 1.4f);
                Feel.Kick(7f);
            }
            carried = false;
            Vector3 left = land.position - at;
            left.y = 0f;
            if (motor.Grounded || left.sqrMagnitude < 2f) drift = 0f;
        }

        protected override Vector3 Flow(Vector3 at)
        {
            if ((at - Game.player.transform.position).sqrMagnitude > 0.01f || !Game.CanControl) return Vector3.zero;
            if (Holds(at))
            {
                Vector3 middle = transform.position - at;
                return new Vector3(middle.x * 1.5f, speed, middle.z * 1.5f);
            }
            if (drift <= 0f) return Vector3.zero;
            Vector3 way = land.position - at;
            way.y = 0f;
            return Vector3.ClampMagnitude(way * 2f, 14f);
        }
    }
}
