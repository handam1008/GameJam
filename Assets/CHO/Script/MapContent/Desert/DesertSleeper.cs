using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>모래에 묻혀 잠든 큰 사막달팽이. 물 달팽이가 물을 뿌리면 깨어나 둘레를 기어다니며, 곁에 있으면 모래폭풍을 막아 준다.</summary>
    public class DesertSleeper : Landmark
    {
        const string EggKey = "사막달팽이 알";
        const float Deep = 4.3f, Loop = 5.5f, Speed = 0.7f, Shade = 13f, PetSeconds = 240f, Seen = 160f;

        static readonly (Mat mat, int count)[] finds = { (Mat.Stone, 4), (Mat.Sand, 5), (Mat.Honey, 2), (Mat.Glow, 2), (Mat.Water, 3) };

        [Tooltip("달팽이 몸")] public Transform body;
        public GameObject closedEyes, openEyes;
        [Tooltip("잠든 동안 둘레에 쌓인 모래")] public Transform sand;
        public ParticleSystem puff;
        public TownPlace.Cost[] gifts = new TownPlace.Cost[0];
        [Tooltip("셋을 모두 깨우면 주는 알")] public SpeciesData egg;

        Vector2 home;
        float angle, rest, hop, readyAt, breath;
        bool busy;

        static GameManager Game => GameManager.Instance;
        string Key => "깨운 " + title;
        bool Awoken => Game.Places[Key] > 0;
        static DesertSleeper[] Herd => All.OfType<DesertSleeper>().ToArray();
        static bool Wet => Game.Ally != null && Game.Ally.Element == Element.Water;

        public override string Prompt => busy ? "" : Awoken ? "E 사막달팽이 쓰다듬기" : Wet ? "E 물 뿌려 깨우기" : "E 모래에 묻힌 껍데기 살펴보기";

        void Awake()
        {
            home = new Vector2(transform.position.x, transform.position.z);
            Look();
            if (Awoken) { SandStorm.Shelter(point, Shade); Step(0f); }
            else body.localPosition = Vector3.down * Deep;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            SandStorm.Unshelter(point);
        }

        void Look()
        {
            closedEyes.SetActive(!Awoken);
            openEyes.SetActive(Awoken);
            sand.gameObject.SetActive(!Awoken);
        }

        public override bool Use()
        {
            if (busy) return true;
            if (Awoken) Pet();
            else if (Wet) StartCoroutine(Wake());
            else
            {
                Fx.Dust(point.position, 6);
                Sfx.Play(Sound.Deny, 0.5f);
                GameUI.Instance.Toast("커다란 달팽이가 깊이 잠들어 있습니다. 물 달팽이를 꺼내 물을 뿌리면 깰 것 같습니다");
            }
            return true;
        }

        IEnumerator Wake()
        {
            busy = true;
            var top = transform.position + Vector3.up * 1.6f;
            for (int i = 0; i < 3; i++)
            {
                Fx.Skill(Element.Water, top, 3.2f);
                Sfx.Play(Sound.Water, 0.8f, 0.05f, 0.9f + 0.1f * i);
                yield return new WaitForSeconds(0.45f);
            }
            Sfx.Play(Sound.Earth, 1f, 0f, 0.7f);
            float dust = 0f;
            var heap = sand.localScale;
            yield return Ease.Tween(2.6f, t =>
            {
                // 몸을 흔들며 모래 위로 올라온다
                float up = Mathf.SmoothStep(0f, 1f, t);
                body.localPosition = Vector3.down * (Deep * (1f - up));
                body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 26f) * 5f * (1f - t));
                sand.localScale = Vector3.Scale(heap, new Vector3(1f + up * 0.4f, 1f - up * 0.98f, 1f + up * 0.4f));
                Feel.Shake(0.1f);
                if ((dust -= Time.deltaTime) > 0f) return;
                dust = 0.12f;
                puff.Emit(12);
            });
            Game.Places[Key] = 1;
            Look();
            SandStorm.Shelter(point, Shade);
            hop = 1f;
            Fx.LevelUp(transform.position, 3.4f);
            Fx.Confetti(top + Vector3.up * 2f, 40);
            Sfx.Play(Sound.Fanfare, 0.8f, 0f);
            foreach (var gift in gifts) Game.Vivarium.Give(gift.mat, gift.count);
            var herd = Herd;
            GameUI.Instance.Banner($"사막달팽이가 깨어났습니다 ({herd.Count(s => s.Awoken)}/{herd.Length})", "곁에 있으면 모래폭풍을 막아 줍니다");
            yield return new WaitForSeconds(2.8f);
            GameUI.Instance.Toast(string.Join(", ", gifts.Select(g => $"{Materials.Name(g.mat)} {g.count}개")) + "를 얻었습니다");
            busy = false;
            GiveEgg();
        }

        void Pet()
        {
            hop = 1f;
            Fx.Burst(point.position + Vector3.up * 2.4f, Palette.Heal, 16, 4f);
            Sfx.Play(Sound.Eat, 0.6f, 0.05f, 0.7f);
            if (GiveEgg() || Time.time < readyAt) return;
            readyAt = Time.time + PetSeconds;
            var find = finds[Random.Range(0, finds.Length)];
            Game.Gather(find.mat, point.position + Vector3.up, find.count);
            Fx.WorldText(point.position + Vector3.up * 3f, $"+{find.count} {Materials.Name(find.mat)}", Materials.Color(find.mat), 0.14f);
        }

        // 셋을 모두 깨우면 알을 하나 준다. 비바리움에 자리가 없으면 다음에 쓰다듬을 때 준다
        bool GiveEgg()
        {
            if (Game.Places[EggKey] > 0 || !Herd.All(s => s.Awoken)) return false;
            if (!Game.Vivarium.AddEgg(new CreatureInstance { species = egg, potential = 1.25f, traits = Game.Vivarium.WildTrait() }))
            {
                GameUI.Instance.Toast("사막달팽이가 알을 주려고 합니다. 비바리움에 알 자리를 비우고 다시 오세요");
                return true;
            }
            Game.Places[EggKey] = 1;
            Game.tank.Sync();
            GameUI.Instance.Banner("사막달팽이의 선물", $"{egg.displayName} 알을 비바리움에 넣었습니다");
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            return true;
        }

        void Update()
        {
            if (busy || (Game.player.transform.position - transform.position).sqrMagnitude > Seen * Seen) return;
            if (Awoken) { Step(Time.deltaTime); return; }
            // 숨을 쉴 때마다 껍데기가 조금씩 들썩이고 모래가 폴폴 난다
            float t = Mathf.Repeat(Time.time * 0.24f + home.x, 1f);
            body.localPosition = Vector3.down * (Deep - 0.22f * Mathf.Sin(t * Mathf.PI));
            if (t < breath) puff.Emit(5);
            breath = t;
        }

        void Step(float dt)
        {
            rest -= dt;
            hop = Mathf.Max(0f, hop - dt * 1.1f);
            bool still = rest > 0f || (Game.player.transform.position - point.position).sqrMagnitude < 25f;
            if (!still && Random.value < dt * 0.08f) rest = Random.Range(3f, 7f);
            if (!still) angle += Speed / Loop * Mathf.Rad2Deg * dt;
            Vector3 Spot(float a) { var side = Quaternion.Euler(0f, a, 0f) * Vector3.forward * Loop; return WorldLayout.OnGround(home + new Vector2(side.x, side.z)); }
            Vector3 at = Spot(angle), ahead = Spot(angle + 24f), back = Spot(angle - 24f);
            float wave = Mathf.Sin(Time.time * (still ? 1.3f : 2.6f));
            body.position = at + Vector3.up * (Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f)) * 0.7f * hop);
            var goal = Quaternion.LookRotation(ahead - back);
            body.rotation = dt > 0f ? Quaternion.Slerp(body.rotation, goal, 2f * dt) : goal;
            body.localScale = new Vector3(1f - wave * 0.012f, 1f + wave * 0.02f, 1f + wave * 0.018f);
            point.position = at + Vector3.up * 0.6f;
        }
    }
}
