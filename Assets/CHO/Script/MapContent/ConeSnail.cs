using UnityEngine;

namespace TinyWorld
{
    /// <summary>모래에 숨은 청자고둥. 분홍 대롱만 내놓고 있다가 가까이 오면 독침을 쏜다. 쏘고 나면 잠시 몸이 드러난다.</summary>
    public class ConeSnail : MonoBehaviour
    {
        enum State { Hidden, Aim, Strike, Out }

        const float Notice = 3.6f, StrikeReach = 4.4f;
        const float AimSeconds = 0.6f, StrikeSeconds = 0.22f, OutSeconds = 6f, RestSeconds = 14f, PearlSeconds = 150f;

        [Tooltip("모래 위로 보이는 대롱")] public Transform tube;
        [Tooltip("모래 속에 묻힌 몸")] public Transform shell;
        public float buried = -1.6f, raised = 0.15f;
        public Transform dart;
        [Tooltip("드러난 동안에만 주울 수 있는 구슬")] public ConePearl pearl;

        State state;
        float time, rest, height;
        double pearlAt;

        static GameManager Game => GameManager.Instance;
        PlayerController Player => Game.player;
        float Away => Vector3.Distance(Player.Center, tube.position + Vector3.up * 0.6f);

        void Awake()
        {
            height = buried;
            dart.gameObject.SetActive(false);
            pearl.gameObject.SetActive(false);
        }

        void Update()
        {
            time += Time.deltaTime;
            float target = state == State.Out ? raised : buried;
            height = Mathf.MoveTowards(height, target, 3.5f * Time.deltaTime);
            shell.localPosition = new Vector3(shell.localPosition.x, height, shell.localPosition.z);
            shell.gameObject.SetActive(height > buried + 0.01f);

            if (state == State.Hidden) Wait();
            else if (state == State.Aim) Aim();
            else if (state == State.Strike) Strike();
            else if (time > OutSeconds) Hide();
        }

        void Enter(State next)
        {
            state = next;
            time = 0f;
        }

        void Wait()
        {
            float sway = Mathf.Sin(Time.time * 1.7f + transform.position.x) * 9f;
            tube.localRotation = Quaternion.Slerp(tube.localRotation, Quaternion.Euler(16f + sway * 0.4f, 0f, sway), 4f * Time.deltaTime);
            tube.localScale = Vector3.one;
            if (time < rest || !Game.CanControl || Away > Notice) return;
            Sfx.Play(Sound.Warning, 0.5f, 0f, 1.5f);
            Fx.WorldText(tube.position + Vector3.up * 1.8f, "!", Palette.Danger, 0.2f);
            Enter(State.Aim);
        }

        void Aim()
        {
            Vector3 way = Player.Center - tube.position;
            tube.rotation = Quaternion.Slerp(tube.rotation, Quaternion.FromToRotation(Vector3.up, way), 12f * Time.deltaTime);
            tube.localScale = new Vector3(1f, 1f + 0.35f * Mathf.Clamp01(time / AimSeconds), 1f);
            if (time < AimSeconds) return;
            dart.gameObject.SetActive(true);
            dart.position = tube.position;
            dart.rotation = tube.rotation;
            Sfx.Play(Sound.Wind, 0.6f, 0f, 1.7f);
            Enter(State.Strike);
        }

        void Strike()
        {
            dart.position = tube.position + tube.up * (StrikeReach * Mathf.Clamp01(time / StrikeSeconds));
            if (time < StrikeSeconds) return;
            dart.gameObject.SetActive(false);
            // 그 사이에 멀리 피하면 맞지 않는다
            if (Away < StrikeReach && Game.CanTakeDamage)
            {
                Player.TakeDamage(Player.MaxHp * 0.14f, Element.None, null);
                Player.Slow(1.6f);
            }
            Fx.Dust(transform.position, 12);
            pearl.gameObject.SetActive(Time.timeAsDouble >= pearlAt);
            Enter(State.Out);
        }

        public void Taken()
        {
            pearlAt = Time.timeAsDouble + PearlSeconds;
            Hide();
        }

        void Hide()
        {
            pearl.gameObject.SetActive(false);
            Fx.Dust(transform.position, 8);
            rest = RestSeconds;
            Enter(State.Hidden);
        }
    }
}
