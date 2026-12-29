using UnityEngine;

namespace TinyWorld
{
    /// <summary>그루터기 안의 낙엽 회오리. 들어가면 떠올라 그루터기 위로 튀어나온다.</summary>
    public class LeafLift : MonoBehaviour
    {
        public float radius = 2.2f;
        [Tooltip("회오리의 높이")] public float height = 20f;
        public float speed = 13f;
        [Tooltip("꼭대기에서 튀어나오는 힘")] public float leap = 16f;

        bool carried;

        static GameManager Game => GameManager.Instance;

        void Update()
        {
            if (!Game.CanControl) { carried = false; return; }
            var motor = (IMotor)Game.player;
            var at = Game.player.transform.position;
            Vector3 away = at - transform.position;
            bool wide = away.x * away.x + away.z * away.z < radius * radius;
            if (wide && away.y > -1f && away.y < height)
            {
                if (!carried) { Sfx.Play(Sound.Wind, 0.7f, 0f, 1.1f); Feel.Kick(4f); }
                carried = true;
                motor.FallSpeed = Mathf.Max(motor.FallSpeed, Mathf.MoveTowards(motor.FallSpeed, speed, 90f * Time.deltaTime));
                Fx.Swirl(transform.position + Vector3.up * Mathf.Max(0f, away.y - 1f), radius, 3f, 1f, Palette.Earth, false);
                return;
            }
            if (carried && wide && away.y >= height)
            {
                motor.FallSpeed = leap;
                Fx.Ring(at, Palette.Earth, 4f, 0.7f);
                Sfx.Play(Sound.Wind, 0.8f, 0f, 1.4f);
                Feel.Kick(7f);
            }
            carried = false;
        }
    }
}
