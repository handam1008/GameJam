using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>물속 고리 길. 차례로 지나면 헤엄이 잠깐 빨라지고 숨이 찬다. 끝까지 지나면 물방울구슬을 준다.</summary>
    public class SwimRings : SeaStream
    {
        const float Between = 9f, PrizeSeconds = 150f, Patience = 60f;

        [Tooltip("지나는 차례대로")] public Transform[] rings = new Transform[0];
        [Tooltip("다음 고리에만 켜지는 빛")] public GameObject[] lights = new GameObject[0];
        [Tooltip("첫 고리 위의 부표")] public GameObject buoy;
        public float radius = 1.9f;
        [Tooltip("빨라지는 속도(m/s)")] public float boost = 8f;
        public float boostSeconds = 3.2f;
        [Tooltip("가장 빠른 기록을 적는 이름")] public string key = "물속 고리";

        int next;
        float left, wait, started, idle;
        bool running;
        double prizeAt;

        void Start()
        {
            buoy.SetActive(false);
            foreach (var ring in rings) ring.gameObject.SetActive(false);
        }

        public void Begin()
        {
            next = 0;
            idle = Patience;
            Show(true);
            Light();
            Sfx.Play(Sound.Water, 0.7f);
            GameUI.Instance.Toast("부표 아래 첫 고리부터 차례로 지나가세요");
        }

        void Show(bool on)
        {
            running = on;
            var all = new[] { buoy.transform }.Concat(rings).ToArray();
            if (on) PopIn.Show(all);
            else PopIn.Hide(all);
        }

        void Light()
        {
            for (int i = 0; i < lights.Length; i++) lights[i].SetActive(i == next);
        }

        protected override Vector3 Flow(Vector3 at)
        {
            if (left <= 0f || !Game.player.Swimming) return Vector3.zero;
            var player = Game.player.transform;
            // 달팽이까지 밀지 않도록 플레이어 자리에서만 민다
            if ((at - player.position).sqrMagnitude > 0.01f) return Vector3.zero;
            return player.forward * (boost * Mathf.Clamp01(left));
        }

        void Update()
        {
            left -= Time.deltaTime;
            wait -= Time.deltaTime;
            if (left > 0f && Random.value < Time.deltaTime * 26f) Fx.Trail(Game.player.Center + Random.insideUnitSphere * 0.7f, Palette.Cream, 0.3f);
            if (!running) return;
            idle -= Time.deltaTime;
            if (idle <= 0f)
            {
                Show(false);
                GameUI.Instance.Toast("시간이 지나 물속 고리가 사라졌습니다");
                return;
            }
            if (next > 0 && wait <= 0f)
            {
                next = 0;
                Light();
            }
            if (!Game.CanControl) return;
            if (Through(next)) Pass();
            // 첫 고리로 돌아오면 언제든 처음부터 다시 잰다
            else if (next > 1 && Through(0))
            {
                next = 0;
                Pass();
            }
        }

        bool Through(int i)
        {
            Vector3 away = rings[i].InverseTransformPoint(Game.player.Center);
            return Mathf.Abs(away.z) < 1.2f && away.x * away.x + away.y * away.y < radius * radius;
        }

        void Pass()
        {
            if (next == 0) started = Time.time;
            Fx.Ring(rings[next].position, Palette.Cream, 3f, 0.5f);
            Fx.Burst(rings[next].position, Palette.Wind, 14, 5f);
            Sfx.Play(Sound.Orb, 0.7f, 0f, 0.8f + next * 0.09f);
            Feel.Kick(5f);
            left = boostSeconds;
            wait = Between;
            idle = Patience;
            next++;
            if (next == rings.Length) Finish();
            else Light();
        }

        void Finish()
        {
            next = 0;
            Show(false);
            int time = Mathf.RoundToInt((Time.time - started) * 10f), best = Game.Places[key];
            bool record = best == 0 || time < best;
            if (record) Game.Places[key] = time;
            string words = $"물속 고리 완주 {time / 10f:0.0}초" + (record ? " 새 기록!" : $" (가장 빠른 기록 {best / 10f:0.0}초)");
            if (Time.timeAsDouble >= prizeAt)
            {
                prizeAt = Time.timeAsDouble + PrizeSeconds;
                Game.Gather(Mat.Pearl, Game.player.Center, 2);
                words += $", {Materials.Name(Mat.Pearl)} 2개";
            }
            GameUI.Instance.Toast(words);
            Fx.Confetti(Game.player.Center, 30);
            Sfx.Play(Sound.Fanfare, 0.7f, 0f);
        }
    }
}
