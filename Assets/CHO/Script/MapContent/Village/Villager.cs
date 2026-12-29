using UnityEngine;

namespace TinyWorld
{
    /// <summary>
    /// 마을에 사는 초록 달팽이. 정해진 자리를 천천히 오가다가, 다가가면 돌아보고, E를 누르면 폴짝 뛰며 한마디 한다.
    /// 자리는 마을을 만들 때 땅 높이에 맞춰 정해 둔다.
    /// </summary>
    public class Villager : Interactable
    {
        const float LookRange = 4.5f, Pace = 0.9f, TurnSpeed = 3.5f, HopSeconds = 0.55f, HopHeight = 0.55f;

        [Tooltip("오가는 자리(마을 기준)")] public Vector3[] stops = new Vector3[0];
        [Tooltip("숨 쉬고 폴짝 뛰는 몸")] public Transform body;
        [TextArea] public string[] lines = new string[0];

        int next, said;
        float rest, hop;
        Vector3 size;

        static GameManager Game => GameManager.Instance;

        public override string Prompt => "E 초록 달팽이와 인사하기";

        void Awake()
        {
            size = body.localScale;
            rest = Random.Range(0f, 5f);
            said = Random.Range(0, Mathf.Max(1, lines.Length));
        }

        void Update()
        {
            var toPlayer = Vector3.ProjectOnPlane(Game.player.transform.position - transform.position, Vector3.up);
            // 멀리 있는 달팽이는 쉬게 둔다
            if (toPlayer.sqrMagnitude > 90f * 90f) return;
            float dt = Time.deltaTime;
            bool walking = false;
            if (toPlayer.magnitude < LookRange) Turn(toPlayer, dt);
            else if ((rest -= dt) <= 0f && stops.Length > 1) walking = Walk(dt);

            hop = Mathf.Max(0f, hop - dt / HopSeconds);
            float jump = Mathf.Sin(hop * Mathf.PI), beat = Mathf.Sin(Time.time * (walking ? 6f : 2.4f) + next);
            float squash = beat * (walking ? 0.05f : 0.025f) - jump * 0.12f;
            body.localPosition = Vector3.up * (jump * HopHeight);
            body.localScale = Vector3.Scale(size, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash));
        }

        bool Walk(float dt)
        {
            var goal = stops[next % stops.Length];
            var way = goal - transform.localPosition;
            if (way.magnitude < 0.05f)
            {
                next = (next + 1) % stops.Length;
                rest = Random.Range(2.5f, 7f);
                return false;
            }
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, goal, Pace * dt);
            Turn(transform.parent.TransformDirection(way), dt);
            return true;
        }

        void Turn(Vector3 way, float dt)
        {
            way.y = 0f;
            if (way.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), TurnSpeed * dt);
        }

        public override void Use()
        {
            hop = 1f;
            Sfx.Play(Sound.Jump, 0.45f, 0.1f, 1.5f);
            Fx.Burst(transform.position + Vector3.up * 1.4f, Palette.Leaf, 6, 2f);
            if (lines.Length > 0) GameUI.Instance.Toast(lines[said++ % lines.Length]);
        }
    }
}
