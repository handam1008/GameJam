using UnityEngine;

namespace TinyWorld
{
    /// <summary>큰 샘의 물기둥. 들어가면 빠르게 떠올라 물 위로 튀어나온다.</summary>
    public class SpringLift : SeaStream
    {
        public float radius = 4.6f;
        public float speed = 15f;
        [Tooltip("물 위로 튀어나오는 힘")] public float leap = 13f;

        static float Top => WorldLayout.WaterLevel - 2.4f;
        float carried;

        bool Holds(Vector3 at)
        {
            Vector3 away = at - transform.position;
            return away.y > -1f && at.y < Top && away.x * away.x + away.z * away.z < radius * radius;
        }

        protected override Vector3 Flow(Vector3 at)
        {
            if (!Holds(at)) return Vector3.zero;
            Vector3 middle = transform.position - at;
            return new Vector3(middle.x * 1.4f, speed, middle.z * 1.4f);
        }

        void Update()
        {
            var player = Game.player;
            var at = player.transform.position;
            if (Holds(at))
            {
                if (carried == 0f) { Sfx.Play(Sound.Water, 0.7f, 0f, 0.8f); Feel.Kick(5f); }
                carried += Time.deltaTime;
                Fx.Trail(at + Random.insideUnitSphere * 0.8f, Palette.Cream, 0.4f);
                return;
            }
            // 위로 빠져나왔을 때만 튀어 오른다. 옆으로 나가면 그냥 헤엄친다
            if (carried > 0.25f && at.y >= Top && Game.CanControl)
            {
                ((IMotor)player).FallSpeed = leap;
                var surface = new Vector3(at.x, WorldLayout.WaterLevel, at.z);
                Fx.Burst(surface, Palette.Wind, 26, 7f);
                Fx.Ring(surface, Palette.Cream, 4f, 0.7f);
                Sfx.Play(Sound.Water, 0.9f, 0f, 1.25f);
                Feel.Kick(7f);
            }
            carried = 0f;
        }
    }
}
