using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class WildZone : MonoBehaviour
    {
        class Spot
        {
            public PropData prop;
            public Rank rank;
            public float readyAt;
            public Component live;
            public float hpLeft = 1f;
        }

        public static readonly List<WildZone> All = new List<WildZone>();

        const float WakeDistance = 75f;
        const float SleepDistance = 95f;
        const float GuardianReturnSeconds = 600f;

        public SpeciesData[] species;
        public PropData[] props;
        public float radius = 19f;
        public float propRadius = 26f;
        public int creatureCount = 4;
        public float respawnSeconds = 20f;
        public int minLevel = 1;
        public int maxLevel = 3;
        public string alphaName;
        [Tooltip("바다 밑바닥에 산다")] public bool undersea;
        public SpeciesData guardian;
        [System.NonSerialized] public string guardianName;
        public Transform guardianPoint;

        public bool GuardianDefeated => guardian != null && Game.Notes.Has(BeatenKey) && Game.PlayTime < Game.Notes.Read(BeatenKey) + GuardianReturnSeconds;
        string BeatenKey => "beaten." + guardian.element;
        static GameManager Game => GameManager.Instance;

        readonly List<Spot> spots = new List<Spot>();
        bool awake;
        float checkLeft;

        void Awake()
        {
            for (int i = 0; i < creatureCount; i++)
                spots.Add(new Spot { rank = string.IsNullOrEmpty(alphaName) ? Rank.Normal : Rank.Alpha });
            foreach (var prop in props)
                for (int i = 0; i < prop.population; i++) spots.Add(new Spot { prop = prop });
            if (guardian != null) guardianName = $"{Quests.GuardianName(guardian.element)} {guardian.displayName}";
            if (guardian != null) spots.Add(new Spot { rank = Rank.Guardian });
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            if ((checkLeft -= Time.deltaTime) > 0f) return;
            checkLeft = Random.Range(0.4f, 0.6f);
            var player = GameManager.Instance.player.transform.position;
            float distance = Vector3.Distance(player, transform.position) - Mathf.Max(radius, propRadius);
            if (guardian != null) distance = Mathf.Min(distance, Vector3.Distance(player, guardianPoint.position));
            if (awake && distance > SleepDistance) Sleep();
            else if (!awake && distance < WakeDistance) awake = true;
            if (!awake) return;
            foreach (var spot in spots)
                if (spot.live == null && Time.time >= spot.readyAt && (spot.rank != Rank.Guardian || !GuardianDefeated)) Spawn(spot);
        }

        void Sleep()
        {
            awake = false;
            foreach (var spot in spots)
            {
                if (spot.live is Creature creature)
                {
                    GameManager.Instance.player.ForgetTarget(creature);
                    // 훨씬 높은 우두머리와 수호신은 멀리 갔다 와도 깎아 둔 체력 그대로다
                    spot.hpLeft = spot.rank != Rank.Normal && creature.KeepsWounds ? creature.HpRatio : 1f;
                    creature.Release();
                }
                else if (spot.live is ShrinkableProp prop) prop.Release();
                spot.live = null;
            }
        }

        void Spawn(Spot spot)
        {
            if (spot.prop != null)
            {
                spot.live = ShrinkableProp.Spawn(spot.prop, RandomPoint(propRadius), () => Clear(spot, respawnSeconds * 2f));
                return;
            }
            if (spot.rank == Rank.Guardian)
            {
                var king = Creature.SpawnWild(guardian, Quests.GuardianLevel(guardian.element), Rank.Guardian, guardianName, guardianPoint.position, captured =>
                {
                    Game.Notes.Write(BeatenKey, Game.PlayTime);
                    Clear(spot, 0f);
                    GameManager.Instance.OnGuardianDefeated(this);
                });
                king.Wound(spot.hpLeft);
                spot.live = king;
                return;
            }
            bool alpha = spot.rank == Rank.Alpha;
            var game = GameManager.Instance;
            var wild = System.Array.FindAll(species, s => s != null && !s.notWild);
            if (wild.Length == 0) return;
            var kind = game.PickSpecies(wild);
            int level = alpha ? Random.Range(minLevel, maxLevel + 1) : game.PickLevel(kind, this);
            var one = Creature.SpawnWild(kind, level, spot.rank, alpha ? alphaName : kind.displayName,
                RandomPoint(radius), captured => Clear(spot, alpha ? respawnSeconds * 9f : respawnSeconds));
            one.Wound(spot.hpLeft);
            spot.live = one;
        }

        static void Clear(Spot spot, float wait)
        {
            if (spot.live is Creature creature) GameManager.Instance.player.ForgetTarget(creature);
            spot.live = null;
            spot.hpLeft = 1f;
            spot.readyAt = Time.time + wait;
        }

        Vector3 RandomPoint(float range)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector2 offset = Random.insideUnitCircle * range;
                float x = transform.position.x + offset.x, z = transform.position.z + offset.y;
                var surface = WorldLayout.SurfaceAt(x, z);
                if (surface == Surface.Road || surface == Surface.Lava || !(undersea ? WorldLayout.IsSeabed(x, z) : WorldLayout.CanStand(x, z))) continue;
                return WorldLayout.OnGround(new Vector2(x, z), 0.05f);
            }
            return transform.position + Vector3.up * 0.05f;
        }
    }
}
