using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>낙엽 더미. 때리거나 구르며 지나가면 흩어지고, 들썩이던 더미에서는 달팽이가 튀어나온다.</summary>
    public class LeafPile : Hittable
    {
        const float Away = 14f, Far = 75f, PileSeconds = 110f, GrowSeconds = 1.2f, SnailChance = 0.55f, FastEnough = 11f;

        static readonly (Mat mat, int count)[] finds = { (Mat.Fiber, 3), (Mat.Wood, 2), (Mat.Honey, 1), (Mat.Glow, 1) };

        public Transform pile;
        public ParticleSystem leaves;
        [Tooltip("숨어 있을 수 있는 달팽이")] public SpeciesData[] species;

        bool snail;
        float growth = 1f, readyAt, stir;
        Creature live;

        protected override bool Ready => growth >= 1f;
        public override void Hit() => Scatter();

        void Awake()
        {
            snail = Random.value < SnailChance;
            stir = Random.Range(0f, 3f);
        }

        void Update()
        {
            Vector3 away = Game.player.transform.position - transform.position;
            float far = away.magnitude;
            if (live != null && far > Far)
            {
                Game.player.ForgetTarget(live);
                live.Release();
                live = null;
            }
            if (growth <= 0f)
            {
                if (Time.time < readyAt || live != null || far < Away) return;
                snail = Random.value < SnailChance;
                pile.gameObject.SetActive(true);
                growth = 0.01f;
            }
            growth = Mathf.Min(1f, growth + Time.deltaTime / GrowSeconds);
            pile.localScale = Vector3.one * Ease.OutBack(growth);
            if (growth < 1f || far > 40f) return;
            Stir(far);
            if (far > radius + 0.6f || !Game.CanControl) return;
            Vector3 speed = ((IMotor)Game.player).Velocity;
            speed.y = 0f;
            if (speed.sqrMagnitude > FastEnough * FastEnough) Scatter();
        }

        // 달팽이가 숨은 더미는 가끔 들썩인다
        void Stir(float far)
        {
            pile.localRotation = Quaternion.identity;
            if (!snail) return;
            stir += Time.deltaTime;
            float t = Mathf.Repeat(stir, 3.2f);
            if (t > 0.7f) return;
            float shake = Mathf.Sin(t / 0.7f * Mathf.PI);
            pile.localScale = new Vector3(1f - 0.05f * shake, 1f + 0.16f * shake, 1f - 0.05f * shake);
            pile.localRotation = Quaternion.Euler(Mathf.Sin(t * 45f) * 4f * shake, 0f, Mathf.Cos(t * 38f) * 5f * shake);
            if (far < 16f && Random.value < Time.deltaTime * 10f) leaves.Emit(1);
        }

        void Scatter()
        {
            if (growth < 1f) return;
            growth = 0f;
            readyAt = Time.time + PileSeconds;
            pile.gameObject.SetActive(false);
            leaves.Emit(46);
            Vector3 at = transform.position + Vector3.up * 0.7f;
            Fx.Dust(transform.position, 10);
            Sfx.Play(Sound.Wind, 0.6f, 0.1f, 1.6f);
            if (snail) Jump(at);
            else
            {
                var find = finds[Random.Range(0, finds.Length)];
                Game.Gather(find.mat, at, find.count);
                Fx.WorldText(at + Vector3.up, $"+{find.count} {Materials.Name(find.mat)}", Materials.Color(find.mat), 0.12f);
            }
        }

        void Jump(Vector3 at)
        {
            var kind = Game.PickSpecies(species);
            var zone = WildZone.All.OrderBy(z => (z.transform.position - at).sqrMagnitude).First();
            live = Creature.SpawnWild(kind, Game.PickLevel(kind, zone), Rank.Normal, kind.displayName, transform.position + Vector3.up * 0.2f, captured =>
            {
                Game.player.ForgetTarget(live);
                live = null;
            });
            ((IMotor)Game.player).Face(at - Game.player.transform.position, 100f);
            Fx.WorldText(at + Vector3.up * 1.6f, "!", Palette.Danger, 0.2f);
            Sfx.Play(Sound.Warning, 0.4f, 0f, 1.5f);
        }
    }
}
