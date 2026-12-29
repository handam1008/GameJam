using UnityEngine;

namespace TinyWorld
{
    /// <summary>활공대 앞의 바람 고리. 활공대에서 뛰면 바람을 타고 날고, 고리를 지날 때마다 떠오른다. 모두 지나면 내려앉는 자리의 상자가 열린다.</summary>
    public class GlideRings : MonoBehaviour
    {
        public const string Key = "활공 고리";
        const float Fall = 2.5f, Forward = 4f, Gravity = 25f, Stray = 40f;

        [Tooltip("지나는 차례대로")] public Transform[] rings = new Transform[0];
        [Tooltip("다음 고리에만 켜지는 빛")] public GameObject[] lights = new GameObject[0];
        public float ringRadius = 3.4f;
        public GlideWind wind;
        [Tooltip("활공대 끝")] public Transform deck;

        int next, score;
        float air;
        bool flying, warned, running;

        static GameManager Game => GameManager.Instance;

        void Start() => Light(rings.Length);

        public void Begin()
        {
            running = true;
            score = 0;
            Light(0);
            PopIn.Show(rings);
            Sfx.Play(Sound.Wind, 0.7f);
            GameUI.Instance.Toast("활공대에서 뛰어 고리를 차례로 지나가세요");
        }

        void End()
        {
            running = false;
            PopIn.Hide(rings);
            Light(rings.Length);
        }

        void Light(int on)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].gameObject.SetActive(i >= on);
                lights[i].SetActive(i == on);
            }
        }

        void Update()
        {
            var player = Game.player;
            var motor = (IMotor)player;
            // 화면을 열어 둔 동안에는 바람만 멎고, 닫으면 이어서 난다
            if (!Game.CanControl) { wind.Push = Vector3.zero; return; }
            float far = Vector3.Distance(player.transform.position, deck.position);
            if (!warned && far < 9f)
            {
                warned = true;
                if (player.Growth.Level < 71) GameUI.Instance.Toast("저 너머 잿불 분지의 달팽이는 레벨 71부터입니다");
            }
            if (!flying)
            {
                if (running && far > Stray)
                {
                    End();
                    GameUI.Instance.Toast("활공대에서 멀어져 바람 고리가 사라졌습니다");
                }
                if (!player.Launched || motor.Grounded || far > 9f) return;
                flying = true;
                next = score = 0;
                air = 0f;
                Sfx.Play(Sound.Wind, 0.7f);
                Feel.Kick(6f);
            }
            air += Time.deltaTime;
            Vector3 way = Quaternion.Euler(0f, Game.view.Yaw, 0f) * Vector3.forward;
            wind.Push = way * Forward;
            if (motor.FallSpeed < -Fall) motor.FallSpeed = -Fall + Gravity * 0.4f * Time.deltaTime;
            if (Random.value < Time.deltaTime * 16f) Fx.Trail(player.Center + Random.insideUnitSphere, Palette.Wind, 0.45f);
            for (int i = next; running && i < rings.Length; i++)
                if (Through(rings[i], player.Center)) { Pass(i, motor); break; }
            if (air > 0.5f && (motor.Grounded || motor.Swimming)) Land();
        }

        bool Through(Transform ring, Vector3 at)
        {
            Vector3 away = ring.InverseTransformPoint(at);
            return Mathf.Abs(away.z) < 1f && away.x * away.x + away.y * away.y < ringRadius * ringRadius;
        }

        void Pass(int i, IMotor motor)
        {
            score++;
            next = i + 1;
            Fx.Ring(rings[i].position, Palette.Gold, 4.4f);
            Fx.Burst(rings[i].position, Palette.Wind, 20, 7f);
            Sfx.Play(Sound.Orb, 0.8f, 0f, 0.9f + i * 0.1f);
            Feel.Kick(5f);
            motor.FallSpeed = 6f;
            Light(next);
        }

        void Land()
        {
            flying = false;
            wind.Push = Vector3.zero;
            if (score == 0) return;
            End();
            if (score < rings.Length) GameUI.Instance.Toast($"바람 고리 {score}/{rings.Length}");
            else if (Game.Places[Key] == 0)
            {
                Game.Places[Key] = 1;
                Sfx.Play(Sound.Fanfare, 0.8f, 0f);
                GameUI.Instance.Banner("바람 고리 모두 통과", "상자를 감싼 바람이 걷혔습니다");
            }
        }
    }
}
