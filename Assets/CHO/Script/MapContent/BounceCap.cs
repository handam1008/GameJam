using UnityEngine;

namespace TinyWorld
{
    /// <summary>밟으면 크게 튀어 오르는 버섯 갓.</summary>
    public class BounceCap : MonoBehaviour
    {
        public float radius = 5f;
        [Tooltip("이 높이보다 위에 닿아야 튄다")] public float rim = 0.2f;
        public float height = 4f;
        [Tooltip("튀어 오르는 힘")] public float leap = 26f;
        [Tooltip("가운데에서 이만큼은 튀지 않는다")] public float calm;

        static float lastHop;
        static int combo;

        static GameManager Game => GameManager.Instance;

        void Update()
        {
            if (!Game.CanControl) return;
            var motor = (IMotor)Game.player;
            if (!motor.Grounded || motor.FallSpeed > 0.5f) return;
            Vector3 away = Game.player.transform.position - transform.position;
            float flat = away.x * away.x + away.z * away.z;
            if (away.y < rim || away.y > height + 1.2f || flat > radius * radius || flat < calm * calm) return;
            motor.FallSpeed = leap;
            combo = Time.time - lastHop < 4f ? combo + 1 : 0;
            lastHop = Time.time;
            var at = Game.player.transform.position;
            Fx.Ring(at, Palette.Cream, 3f + radius * 0.4f, 0.6f);
            Fx.Burst(at + Vector3.up * 0.3f, Palette.Earth, 18, 6f);
            Sfx.Play(Sound.Jump, 0.8f, 0f, Mathf.Min(0.75f + combo * 0.08f, 1.6f));
            Feel.Kick(6f);
        }
    }
}
