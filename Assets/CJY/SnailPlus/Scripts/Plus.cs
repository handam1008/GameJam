using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SnailPlus
{
    /// 기존 게임보다 먼저 깨어나 달팽이 이름과 야생 레벨을 바꾸고, 화면 기능들을 돌린다.
    [DefaultExecutionOrder(-200)]
    public class Plus : MonoBehaviour
    {
        const float EasyZone = 2f, HardZone = 12f;

        public SnailPlusConfig config;

        public static SnailPlusConfig Config { get; private set; }
        public static SnailBook Book { get; private set; }

        /// 열려 있는 동안 Tab과 Esc를 대신 받는 화면
        public static System.Action Modal;

        /// 기존 게임이 이번 프레임을 계산하기 전에 할 일
        public static System.Action Early;

        /// 지역에서 넘겨받은 환경물 자리. BasePlus가 대신 심고 거둔다.
        public static readonly List<(Vector3 center, float radius, float regrow, PropData[] props)> Fields = new List<(Vector3, float, float, PropData[])>();

        GameManager game;

        void Awake()
        {
            Config = config;
            Book = null;
            Modal = null;
            Early = null;
            Fields.Clear();
            game = FindAnyObjectByType<GameManager>();
            game.database = Instantiate(game.database);
            game.database.species = game.database.species.Select(Renamed).ToArray();
            foreach (var zone in FindObjectsByType<WildZone>()) Settle(zone);
        }

        /// 원본 데이터는 그대로 두고 사본의 이름, 속성, 설명만 바꾼다.
        SpeciesData Renamed(SpeciesData source)
        {
            var entry = config.EntryOf(source);
            if (entry == null) return source;
            var copy = Instantiate(source);
            copy.name = source.name;
            if (!string.IsNullOrEmpty(entry.displayName)) copy.displayName = entry.displayName;
            if (!string.IsNullOrEmpty(entry.story)) copy.story = entry.story;
            if (entry.element != Element.None) copy.element = entry.element;
            return copy;
        }

        SpeciesData Current(SpeciesData species) => species == null ? null : game.database.SpeciesNamed(species.name);

        void Settle(WildZone zone)
        {
            if (zone.props.Length > 0) Fields.Add((zone.transform.position, zone.propRadius, zone.respawnSeconds * 2f, zone.props));
            zone.props = new PropData[0];
            foreach (var old in zone.species.Append(zone.guardian).Where(s => s != null))
            {
                zone.alphaName = zone.alphaName?.Replace(old.displayName, Current(old).displayName);
                zone.guardianName = zone.guardianName?.Replace(old.displayName, Current(old).displayName);
            }
            zone.guardian = Current(zone.guardian);
            zone.species = zone.species.Select(Current).ToArray();
            if (zone.creatureCount == 0 || !string.IsNullOrEmpty(zone.alphaName)) return;

            var living = Enumerable.Range(0, zone.creatureCount).Select(i => zone.species[i % zone.species.Length]).ToList();

            zone.creatureCount = 0;
            foreach (var group in living.GroupBy(s => s)) Split(zone, group.Key, group.Count());
        }

        /// 레벨 범위는 지역마다 하나뿐이라, 종류마다 같은 자리에 지역을 하나씩 겹쳐 둔다.
        void Split(WildZone zone, SpeciesData species, int count)
        {
            var go = new GameObject($"{zone.name} {species.name}");
            go.SetActive(false);
            go.transform.SetParent(zone.transform, false);
            var own = go.AddComponent<WildZone>();
            own.species = new[] { species };
            own.props = new PropData[0];
            own.radius = zone.radius;
            own.propRadius = zone.propRadius;
            own.respawnSeconds = zone.respawnSeconds;
            own.creatureCount = count;
            (own.minLevel, own.maxLevel) = Levels(config.RuleOf(species), (zone.minLevel + zone.maxLevel) * 0.5f);
            go.SetActive(true);
        }

        /// 등급의 최소~최대 안에서, 어려운 지역일수록 높은 쪽을 쓴다.
        public static (int min, int max) Levels(SnailPlusConfig.RarityRule rule, float zoneLevel)
        {
            float middle = Mathf.Lerp(rule.minLevel, rule.maxLevel, Mathf.InverseLerp(EasyZone, HardZone, zoneLevel));
            float reach = Mathf.Max(1f, (rule.maxLevel - rule.minLevel) * 0.2f);
            return (Mathf.Max(rule.minLevel, Mathf.RoundToInt(middle - reach)), Mathf.Min(rule.maxLevel, Mathf.RoundToInt(middle + reach)));
        }

        void Start()
        {
            Book = new SnailBook(config, game.Vivarium);
            gameObject.AddComponent<PlusLate>().Build(this, game);
        }

        void Update()
        {
            Early?.Invoke();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (Modal != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                game.enabled = false;
                Modal();
            }
        }

        void OnDestroy() => Book?.Write();
        void OnApplicationQuit() => Book?.Write();
    }

    /// 기존 화면이 다 그려진 뒤에 덧입힌다.
    [DefaultExecutionOrder(200)]
    public class PlusLate : MonoBehaviour
    {
        GameManager game;
        FieldScreen field;
        HpBars bars;
        VivariumScreen vivarium;

        public void Build(Plus plus, GameManager game)
        {
            this.game = game;
            field = new FieldScreen(plus, game);
            bars = new HpBars(game);
            vivarium = new VivariumScreen(game);
        }

        void LateUpdate()
        {
            game.enabled = true;
            var bodies = Combatant.All.OfType<Creature>().Select(c => (creature: c, body: SnailBody.Of(c))).ToList();
            Plus.Book.Register(caught => Claim(caught, bodies));
            foreach (var b in bodies) b.body.Tick();
            Plus.Book.Tick(Time.deltaTime);
            field.Tick();
            bars.Tick();
            vivarium.Tick();
        }

        static float? Claim(CreatureInstance caught, List<(Creature creature, SnailBody body)> bodies)
        {
            var match = bodies.Find(b => b.creature.Covered && !b.body.Claimed && b.creature.Species == caught.species && b.creature.Level == caught.Level);
            if (caught.generation > 0 || match.body == null) return null;
            match.body.Claimed = true;
            return match.body.Size;
        }
    }
}
