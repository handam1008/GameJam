using UnityEngine;

namespace TinyWorld
{
    /// <summary>바람개비 언덕의 돌풍. 일정한 간격으로 불고, 불기 전에 바람개비들이 먼저 바람 쪽으로 돌아선다.</summary>
    public class Gusts : SeaStream
    {
        public const float Rest = 9f, Warn = 3f, Blow = 6f, Round = Rest + Warn + Blow;

        class Wheel { public Transform hub; public Vector3 arm; public float home, angle, spin; public bool big; }

        [Tooltip("부는 쪽 (도). 차례로 돌아간다")] public float[] ways = { 80f, 200f, 320f, 140f, 260f };
        public float strength = 3f;
        [Tooltip("절벽 끝. 여기서는 더 세다")] public Vector3 cape;
        public float capeRadius = 45f, capeStrength = 4.4f;
        [Tooltip("바람 줄기")] public ParticleSystem streaks;

        Wheel[] wheels;
        Vector3 flow;
        float check, turning, power;
        bool sheltered, blown;

        /// <summary>바람의 세기 0~1</summary>
        public static float Power { get; private set; }

        Vector3 Way => Quaternion.Euler(0f, turning, 0f) * Vector3.forward;

        void Start()
        {
            turning = ways[0];
            var found = new System.Collections.Generic.List<Wheel>();
            foreach (var wobble in FindObjectsByType<Wobble>(FindObjectsSortMode.None))
            {
                if (wobble.name != "Wheel") continue;
                var pole = wobble.transform.parent;
                bool big = pole.name == "큰 바람개비";
                if (!big && !pole.name.StartsWith("Pinwheel Stick")) continue;
                wobble.enabled = false;
                found.Add(new Wheel { hub = wobble.transform, arm = wobble.transform.localPosition, home = pole.eulerAngles.y, big = big, angle = pole.eulerAngles.y });
            }
            wheels = found.ToArray();
        }

        void Update()
        {
            float clock = Mathf.Repeat(Time.time, Round * ways.Length);
            int now = (int)(clock / Round);
            float t = clock - now * Round;
            float goal = t > Rest + Warn ? 1f : 0f;
            power = Mathf.MoveTowards(power, goal, Time.deltaTime * (goal > 0f ? 1.6f : 1f));
            Power = power;
            if (power <= 0f && t < Rest) turning = ways[now];
            Turn(ways[now], t > Rest);

            var player = Game.player;
            var at = player.transform.position;
            bool edge = (at - cape).sqrMagnitude < capeRadius * capeRadius;
            bool here = Game.CanControl && HouseDoor.Inside == null && !player.Submerged && (edge || WorldLayout.RegionAt(at.x, at.z).key == "wind");
            if ((check -= Time.deltaTime) <= 0f)
            {
                check = 0.15f;
                sheltered = Physics.Raycast(at + Vector3.up * 1.1f, -Way, 5f, WorldLayout.Solid, QueryTriggerInteraction.Ignore);
            }
            // 가만히 선 사람은 밀지 않는다. 절벽 끝에서는 서 있어도 민다
            Vector3 own = ((IMotor)player).Velocity - flow;
            own.y = 0f;
            bool pushed = here && !sheltered && (edge || !player.Grounded || own.sqrMagnitude > 1f);
            Vector3 want = pushed ? Way * (power * (edge ? capeStrength : strength)) : Vector3.zero;
            flow = Vector3.MoveTowards(flow, want, Time.deltaTime * 14f);
            Show(here, at);
        }

        void Turn(float way, bool soon)
        {
            foreach (var wheel in wheels)
            {
                // 바람개비는 바람이 불어오는 쪽을 본다
                if (soon) wheel.angle = Mathf.LerpAngle(wheel.angle, way + 180f, Time.deltaTime * 1.8f);
                float fast = Mathf.Lerp(wheel.big ? 16f : 70f, wheel.big ? 170f : 620f, soon ? Mathf.Max(0.25f, power) : power);
                wheel.spin -= fast * Time.deltaTime;
                var turn = Quaternion.Euler(0f, wheel.angle - wheel.home, 0f);
                wheel.hub.localPosition = turn * wheel.arm;
                wheel.hub.localRotation = turn * Quaternion.Euler(0f, 0f, wheel.spin);
            }
        }

        void Show(bool here, Vector3 at)
        {
            if (here && power > 0f && !blown) Sfx.Play(Sound.Wind, 0.7f, 0f, 0.8f);
            blown = power > 0f;
            streaks.transform.SetPositionAndRotation(at - Way * 11f + Vector3.up * 3.5f, Quaternion.Euler(0f, turning, 0f));
            var emission = streaks.emission;
            emission.rateOverTime = here ? 60f * power : 0f;
        }

        protected override Vector3 Flow(Vector3 at) => flow != Vector3.zero && (at - Game.player.transform.position).sqrMagnitude < 0.01f ? flow : Vector3.zero;
    }
}
