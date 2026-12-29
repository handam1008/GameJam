using UnityEngine;

namespace TinyWorld
{
    /// <summary>모래 신전의 문. 평소에는 모래에 묻혀 있고, 폭풍이 부는 동안에만 모래가 걷혀 들어갈 수 있다.</summary>
    public class SandGate : Landmark
    {
        const float Clear = 6f, Cover = 9f, Linger = 14f, Room = 8f;

        public HouseDoor door;
        [Tooltip("문을 덮은 모래")] public Transform mound;
        [Tooltip("묻혀 있는 동안 길을 막는 것")] public Collider plug;
        public ParticleSystem dust;

        float bare, hold;
        bool told;

        static GameManager Game => GameManager.Instance;

        public override string Prompt => bare > 0f ? "" : "E 모래에 묻힌 문 살펴보기";

        public override bool Use()
        {
            if (bare > 0f) return true;
            Sfx.Play(Sound.Deny, 0.6f);
            GameUI.Instance.Toast(SandStorm.Blowing ? "폭풍이 오고 있습니다. 바람이 모래를 걷어 낼 때까지 기다려 보세요" : "모래가 문을 덮고 있습니다. 모래폭풍이 불면 걷힐 것 같습니다");
            return true;
        }

        void Awake() => Look();

        void Update()
        {
            bool windy = SandStorm.Share(mound.position + Vector3.up * 2f) > 0.5f;
            hold = windy ? Linger : hold - Time.deltaTime;
            float gap = Vector3.Distance(Game.player.transform.position, door.transform.position);
            // 안에 들어가 있거나 문 앞에 서 있으면 덮지 않는다
            bool open = windy || hold > 0f || HouseDoor.Inside == door || bare > 0.5f && gap < Room;
            float goal = open && (bare > 0f || windy) ? 1f : 0f;
            if (bare == goal) return;
            bare = Mathf.MoveTowards(bare, goal, Time.deltaTime / (goal > 0f ? Clear : Cover));
            if (goal > 0f && gap < 90f && Random.value < Time.deltaTime * 30f) dust.Emit(3);
            if (goal == 0f) told = false;
            Look();
            if (bare < 1f || told || gap > 70f) return;
            told = true;
            Fx.LevelUp(door.transform.position + door.transform.forward * 1.5f, 2.2f);
            Sfx.Play(Sound.Gate, 0.8f, 0f, 0.8f);
            GameUI.Instance.Banner("모래 신전", "바람이 모래를 걷어 내 문이 드러났습니다");
        }

        void Look()
        {
            float left = 1f - Mathf.SmoothStep(0f, 1f, bare);
            mound.localScale = new Vector3(Mathf.Lerp(1.25f, 1f, left), Mathf.Max(0.001f, left), Mathf.Lerp(1.4f, 1f, left));
            mound.gameObject.SetActive(left > 0.01f);
            plug.enabled = bare < 0.6f;
            // 문 앞에서는 문의 안내가 먼저 뜨게 묻힌 문의 자리를 치운다
            reach = bare < 0.6f ? 4.4f : 0f;
            if (HouseDoor.Inside != door) door.gameObject.SetActive(bare >= 0.6f);
        }
    }
}
