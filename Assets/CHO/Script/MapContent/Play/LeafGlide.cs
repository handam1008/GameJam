using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>단풍잎 활강. 거목 꼭대기에서 큰 단풍잎을 들고 뛰어내려 고리를 지난다. 아래를 보면 빨리 내려간다.</summary>
    public class LeafGlide : MiniGame
    {
        const float Fall = 2.3f, Forward = 9.5f, Gravity = 25f;

        [Tooltip("지나는 차례대로")] public Transform[] rings = new Transform[0];
        [Tooltip("다음 고리에만 켜지는 빛")] public GameObject[] lights = new GameObject[0];
        public float ringRadius = 4.4f;
        [Tooltip("출발하는 자리")] public Transform top;
        [Tooltip("머리 위에 드는 단풍잎")] public Transform leaf;
        public GlideWind wind;

        int next, score;
        float air;
        bool flying;

        protected override void Awake()
        {
            base.Awake();
            leaf.gameObject.SetActive(false);
            Light(-1);
        }

        void Light(int on)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].gameObject.SetActive(on >= 0 && i >= on);
                lights[i].SetActive(i == on);
            }
        }

        protected override IEnumerator Ready()
        {
            Game.player.Dismount();
            if (Vector3.Distance(Game.player.transform.position, top.position) > 8f) yield return Game.TravelTo(top.position, top.eulerAngles.y);
            Light(0);
            yield return new WaitForSeconds(PopIn.Show(rings));
        }

        protected override void Begin()
        {
            next = score = 0;
            air = 0f;
            flying = true;
            leaf.gameObject.SetActive(true);
            var motor = (IMotor)Game.player;
            motor.FallSpeed = 9f;
            Sfx.Play(Sound.Wind, 0.8f);
            Feel.Kick(8f);
        }

        protected override void Clear()
        {
            flying = false;
            wind.Push = Vector3.zero;
            leaf.gameObject.SetActive(false);
            PopIn.Hide(rings);
            Light(-1);
        }

        void Update()
        {
            if (!flying) return;
            if (!Game.CanControl)
            {
                wind.Push = Vector3.zero;
                return;
            }
            var player = Game.player;
            var motor = (IMotor)player;
            air += Time.deltaTime;
            Vector3 way = Quaternion.Euler(0f, Game.view.Yaw, 0f) * Vector3.forward;
            // 마지막 고리를 지나면 천천히 멈추며 내려앉는다
            bool over = next >= rings.Length;
            wind.Push = way * (over ? Forward * 0.4f : Forward);
            if (motor.FallSpeed <= 0f)
            {
                // 아래를 볼수록 빨리, 위를 보면 천천히 내려간다
                float want = over ? 7.5f : Fall + Mathf.Clamp((Game.view.Pitch - 16f) * 0.17f, -1.3f, 7f);
                motor.FallSpeed = -want + Gravity * Time.deltaTime;
            }
            Carry(player, way);
            for (int i = next; i < rings.Length; i++)
                if (Through(rings[i], player.Center)) { Pass(i); break; }
            PlayBoard.Show($"{score}/{rings.Length}", "");
            if (air > 1f && (motor.Grounded || motor.Swimming)) Finish(score);
        }

        void Carry(PlayerController player, Vector3 way)
        {
            leaf.position = player.transform.position + Vector3.up * 2.75f;
            leaf.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(-8f + Mathf.Sin(Time.time * 2.2f) * 4f, 0f, Mathf.Sin(Time.time * 1.7f) * 6f);
            if (Random.value < Time.deltaTime * 14f) Fx.Trail(leaf.position + Random.insideUnitSphere, Palette.Cream, 0.35f);
        }

        bool Through(Transform ring, Vector3 at)
        {
            Vector3 away = ring.InverseTransformPoint(at);
            return Mathf.Abs(away.z) < 0.9f && away.x * away.x + away.y * away.y < ringRadius * ringRadius;
        }

        void Pass(int i)
        {
            score++;
            next = i + 1;
            var at = rings[i].position;
            Fx.Ring(at, Palette.Gold, 5f, 0.5f);
            Fx.Burst(at, Palette.Earth, 20, 7f);
            Sfx.Play(Sound.Orb, 0.8f, 0f, 0.9f + i * 0.08f);
            Feel.Kick(5f);
            // 고리를 지나면 바람을 받아 조금 떠오른다
            ((IMotor)Game.player).FallSpeed = 4.5f;
            Light(next);
        }
    }
}
