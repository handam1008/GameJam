using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class CreatureInstance
    {
        public const int MaxLevel = 99;
        const int FullSizeLevel = 20;
        const float GapLevels = 10f;

        public SpeciesData species;
        public Growth growth = NewGrowth(1);
        public float potential = 1f;
        public int generation;
        public Trait traits;
        public Color tint = Color.white;
        public float rest;
        public float skillReady;
        float hpRatio = 1f;

        public float HpRatio
        {
            get => hpRatio;
            set
            {
                hpRatio = Mathf.Clamp01(value);
                if (hpRatio <= 0f) Fainted = true;
                else if (hpRatio >= Vivarium.ReviveRatio) Fainted = false;
            }
        }

        public bool Fainted { get; private set; }
        public int Level => growth.Level;
        public string Label => $"{species.displayName} Lv.{Level}";
        public bool Has(Trait trait) => (traits & trait) != 0;
        public float Size => SizeAt(Level) * (Has(Trait.Big) ? Traits.BigScale : 1f);

        public static Growth NewGrowth(int level) => new Growth(level, MaxLevel);
        public static float Power(int level) => 0.6f + 0.1f * level;
        public static float SizeAt(int level) => level < 10 ? Mathf.Lerp(0.32f, 1f, (level - 1) / 9f) : 1f + (Mathf.Min(level, FullSizeLevel) - 10) * 0.04f;
        /// 10레벨까지는 빠르게, 그 뒤 20레벨까지는 천천히 벌어진다.
        public static float Edge(int attacker, int defender)
        {
            float gap = (attacker - defender) / GapLevels, size = Mathf.Abs(gap);
            return 1f + Mathf.Sign(gap) * (0.5f * Mathf.Min(size, 1f) + 0.2f * Mathf.Clamp01(size - 1f));
        }
    }

    public class Egg
    {
        public CreatureInstance child;
        public float left = Vivarium.HatchSeconds;
        public float total = Vivarium.HatchSeconds;
        public float Ripe => 1f - Mathf.Clamp01(left / total);
    }

    public class PlacedProp
    {
        public PropData data;
        public float x, z, yaw, lift, scale = 1f, growth = 1f;

        public PlacedProp Copy() => (PlacedProp)MemberwiseClone();
        public float Size => scale * data.tankScale * (data.grows ? Mathf.Lerp(0.45f, 1f, growth) : 1f);
    }

    public struct TankStats
    {
        public float grass, wet, water, sand;
        public int trees, flowers, rocks;

        public float Of(Habitat habitat)
        {
            switch (habitat)
            {
                case Habitat.Grass: return grass;
                case Habitat.Flowers: return flowers;
                case Habitat.WetSoil: return wet;
                case Habitat.Trees: return trees;
                case Habitat.Water: return water;
                case Habitat.Sand: return sand;
                default: return rocks;
            }
        }
    }

    public class Vivarium
    {
        public const int Capacity = 6;
        public const float GuardianBonus = 0.3f;
        public const float MaxPropBonus = 0.5f;
        public const float HatchSeconds = 45f;
        public const int MaxEggs = 3;
        public const float SharedExp = 0.4f;
        public const float MaxPotential = 2f;
        public const float HealPerSecond = 0.035f;
        public const float ReviveRatio = 0.3f;
        public const float GatherSeconds = 12f;

        public readonly CreatureInstance[] Slots = new CreatureInstance[Capacity];
        public readonly List<CreatureInstance> Box = new List<CreatureInstance>();
        public readonly List<PlacedProp> Props = new List<PlacedProp>();
        public readonly HashSet<Element> Blessings = new HashSet<Element>();
        public readonly float[] Mats = new float[Materials.Count];
        readonly Dictionary<PropData, int> bag = new Dictionary<PropData, int>();
        readonly System.Random random = new System.Random();

        public CreatureInstance Out;
        public TankStats Stats;

        public readonly List<Egg> Eggs = new List<Egg>();

        public void Save(SaveData data)
        {
            data.mats = (float[])Mats.Clone();
            data.slots = Slots.Select(c => new SaveData.CreatureRecord(c)).ToArray();
            data.box = Box.Select(c => new SaveData.CreatureRecord(c)).ToArray();
            data.eggs = Eggs.Select(e => new SaveData.EggRecord { child = new SaveData.CreatureRecord(e.child), left = e.left, total = e.total }).ToArray();
            data.placed = Props.Select(p => new SaveData.PlacedRecord { prop = p.data.name, x = p.x, z = p.z, yaw = p.yaw, lift = p.lift, scale = p.scale, growth = p.growth }).ToArray();
            data.bag = bag.Select(b => new SaveData.BagRecord { prop = b.Key.name, count = b.Value }).ToArray();
            data.blessings = Blessings.ToArray();
        }

        public void Load(SaveData data, GameDatabase database)
        {
            Array.Copy(data.mats, Mats, Math.Min(data.mats.Length, Mats.Length));
            for (int i = 0; i < Math.Min(data.slots.Length, Capacity); i++) Slots[i] = data.slots[i].Load(database);
            Box.AddRange(data.box.Select(c => c.Load(database)).Where(c => c != null));
            foreach (var egg in data.eggs)
            {
                var child = egg.child.Load(database);
                if (child != null) Eggs.Add(new Egg { child = child, left = egg.left, total = egg.total > 0f ? egg.total : HatchSeconds });
            }
            foreach (var item in data.bag)
            {
                var prop = database.PropNamed(item.prop);
                if (prop != null) bag[prop] = item.count;
            }
            Blessings.UnionWith(data.blessings);
        }

        public IEnumerable<CreatureInstance> Residents => Slots.Where(c => c != null);

        public bool Add(CreatureInstance creature)
        {
            int free = Array.IndexOf(Slots, null);
            if (free < 0) Box.Add(creature);
            else Slots[free] = creature;
            return free >= 0;
        }

        public void Store(int slot)
        {
            Box.Add(Slots[slot]);
            Slots[slot] = null;
        }

        public void Withdraw(CreatureInstance creature, int slot)
        {
            int index = Box.IndexOf(creature);
            if (Slots[slot] != null) Box[index] = Slots[slot];
            else Box.RemoveAt(index);
            Slots[slot] = creature;
        }

        public int Whole(Mat mat) => Mathf.FloorToInt(Mats[(int)mat] + 0.001f);

        public int CountOf(PropData prop) =>
            prop.fromMaterial ? Whole(prop.material) : bag.TryGetValue(prop, out int n) ? n : 0;

        public void Give(PropData prop, int count)
        {
            if (prop.fromMaterial) Give(prop.material, count);
            else bag[prop] = CountOf(prop) + count;
        }

        public void Give(Mat mat, float amount) => Mats[(int)mat] = Mathf.Max(0f, Mats[(int)mat] + amount);

        public float BonusFor(Element element)
        {
            float placed = Props.Where(p => p.data.element == element).Sum(p => p.data.bonus);
            return 1f + Mathf.Min(MaxPropBonus, placed) + (Blessings.Contains(element) ? GuardianBonus : 0f);
        }

        public float MaxHpOf(CreatureInstance c) => c.species.maxHp * c.potential * CreatureInstance.Power(c.Level) * BonusFor(c.species.element);
        public float AttackOf(CreatureInstance c) => c.species.attack * c.potential * CreatureInstance.Power(c.Level) * BonusFor(c.species.element);
        public static string PotentialText(float potential) => $"{potential * 1000f:0}";
        public float Comfort(SpeciesData s) => Mathf.Clamp01(Stats.Of(s.habitat) / s.habitatNeed);

        public void Heal(float seconds)
        {
            // 매 프레임 불리므로 Residents(LINQ) 대신 칸을 바로 돈다.
            foreach (var c in Slots)
                if (c != null && c != Out) c.HpRatio += HealPerSecond * seconds * (c.Has(Trait.Hardy) ? 2f : 1f);
        }

        public void Rest(float seconds)
        {
            foreach (var c in Slots)
                if (c != null) c.rest = Mathf.Max(0f, c.rest - seconds);
            foreach (var c in Box) c.rest = Mathf.Max(0f, c.rest - seconds);
        }

        public List<CreatureInstance> GainExp(int amount)
        {
            var grown = new List<CreatureInstance>();
            foreach (var c in Residents)
                if (c.growth.Gain(c == Out ? amount : Mathf.RoundToInt(amount * SharedExp)) > 0) grown.Add(c);
            return grown;
        }

        public Func<SpeciesData, SpeciesData, SpeciesData> Mix = (a, b) => null;

        public Trait WildTrait() => Breeding.Wild(random);

        public string Blocked(CreatureInstance a, CreatureInstance b) =>
            Eggs.Count >= MaxEggs ? "알 자리가 가득 찼습니다"
            : a != null && a == Out || b != null && b == Out ? "밖에 나가 있는 달팽이가 있습니다"
            : Breeding.Blocked(a, b, a != null && b != null && Mix(a.species, b.species) != null);

        public Forecast Predict(CreatureInstance a, CreatureInstance b)
        {
            var forecast = Breeding.Predict(a, b, (Comfort(a.species) + Comfort(b.species)) * 0.3f + Decor.Score(this).Total * 0.4f);
            forecast.mix = Mix(a.species, b.species);
            return forecast;
        }

        public bool Breed(CreatureInstance a, CreatureInstance b)
        {
            if (Blocked(a, b) != null) return false;
            var forecast = Predict(a, b);
            a.rest = b.rest = forecast.seconds + Breeding.ParentRest;
            return AddEgg(Breeding.Child(a, b, forecast, random), forecast.seconds);
        }

        public bool AddEgg(CreatureInstance child, float seconds = HatchSeconds)
        {
            if (Eggs.Count >= MaxEggs) return false;
            Eggs.Add(new Egg { child = child, left = seconds, total = seconds });
            return true;
        }

        public Egg TickEggs(float deltaTime)
        {
            foreach (var egg in Eggs) egg.left -= deltaTime;
            var ready = Eggs.Find(e => e.left <= 0f);
            if (ready == null) return null;
            Eggs.Remove(ready);
            Add(ready.child);
            return ready;
        }
    }
}
