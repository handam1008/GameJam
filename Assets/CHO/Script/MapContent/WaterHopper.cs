using UnityEngine;

namespace TinyWorld
{
    /// <summary>수면 위를 나는 큰 바다나비. 밟으면 앞으로 크게 튀어 오르고, 잠깐 내려앉았다가 다시 떠오른다.</summary>
    public class WaterHopper : MonoBehaviour
    {
        [Tooltip("날개 왼쪽, 오른쪽")] public Transform[] wings = new Transform[0];
        [Tooltip("위아래로 움직이는 몸")] public Transform body;
        [Tooltip("밟는 높이")] public float top = 0.35f;
        public float radius = 1.8f;
        [Tooltip("튀어 오르는 힘")] public float leap = 12.8f;

        static int combo;
        static float lastHop;

        float dip, wait, phase;

        static GameManager Game => GameManager.Instance;

        void Awake() => phase = transform.position.x * 0.7f + transform.position.z * 0.3f;

        void Update()
        {
            wait -= Time.deltaTime;
            dip = Mathf.MoveTowards(dip, 0f, 0.8f * Time.deltaTime);
            float beat = Mathf.Sin(Time.time * (dip > 0.05f ? 16f : 5f) + phase);
            body.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 1.3f + phase) * 0.12f - dip, 0f);
            for (int i = 0; i < wings.Length; i++) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * (6f + beat * 17f));
            if (wait > 0f || !Game.CanControl) return;
            var player = Game.player;
            var motor = (IMotor)player;
            if (motor.Swimming || motor.FallSpeed > 0.5f) return;
            Vector3 away = player.transform.position - body.position;
            if (away.y < top - 0.7f || away.y > top + 0.3f || away.x * away.x + away.z * away.z > radius * radius) return;
            Hop(motor);
        }

        void Hop(IMotor motor)
        {
            wait = 0.4f;
            dip = 0.55f;
            motor.FallSpeed = leap;
            combo = Time.time - lastHop < 2.5f ? combo + 1 : 0;
            lastHop = Time.time;
            var water = new Vector3(body.position.x, WorldLayout.WaterLevel + 0.05f, body.position.z);
            Fx.Ring(water, Palette.Cream, 3.4f, 0.6f);
            Fx.Burst(water, Palette.Wind, 12, 4f);
            // 이어서 밟을수록 소리가 높아진다
            Sfx.Play(Sound.Jump, 0.7f, 0f, Mathf.Min(1f + combo * 0.07f, 2f));
            Feel.Kick(4f);
        }
    }
}
