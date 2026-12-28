using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class CreatureInstance
    {
        public const int MaxLevel = 20;

        public SpeciesData species;
        public Growth growth = NewGrowth(1);
        public float potential = 1f;
        public int generation;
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

        public static Growth NewGrowth(int level) => new Growth(level, MaxLevel);
        public static float Power(int level) => 0.6f + 0.1f * level;
        public static float SizeAt(int level) => level < 10 ? Mathf.Lerp(0.32f, 1f, (level - 1) / 9f) : 1f + (level - 10) * 0.04f;
    }

    public class Egg
    {
        public CreatureInstance child;
        public float left = Vivarium.HatchSeconds;
        public float Ripe => 1f - Mathf.Clamp01(left / Vivarium.HatchSeconds);
    }

    public class PlacedProp
    {
        public PropData data;
        public float x, z, yaw, scale = 1f, growth = 1f;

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
        public const int BreedLevel = 5;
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

        public CreatureInstance Out;
        public TankStats Stats;

        public readonly List<Egg> Eggs = new List<Egg>();

        public void Save(SaveData data)
        {
            data.mats = (float[])Mats.Clone();
            data.slots = Slots.Select(c => new SaveData.CreatureRecord(c)).ToArray();
            data.box = Box.Select(c => new SaveData.CreatureRecord(c)).ToArray();
            data.eggs = Eggs.Select(e => new SaveData.EggRecord { child = new SaveData.CreatureRecord(e.child), left = e.left }).ToArray();
            data.placed = Props.Select(p => new SaveData.PlacedRecord { prop = p.data.name, x = p.x, z = p.z, yaw = p.yaw, scale = p.scale, growth = p.growth }).ToArray();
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
                if (child != null) Eggs.Add(new Egg { child = child, left = egg.left });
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
        public float Comfort(SpeciesData s) => Mathf.Clamp01(Stats.Of(s.habitat) / s.habitatNeed);

        public void Heal(float seconds)
        {
            foreach (var c in Residents)
                if (c != Out) c.HpRatio += HealPerSecond * seconds;
        }

        public List<CreatureInstance> GainExp(int amount)
        {
            var grown = new List<CreatureInstance>();
            foreach (var c in Residents)
                if (c.growth.Gain(c == Out ? amount : Mathf.RoundToInt(amount * SharedExp)) > 0) grown.Add(c);
            return grown;
        }

        IEnumerable<CreatureInstance> Parents(SpeciesData species) =>
            Residents.Where(c => c.species == species && c.Level >= BreedLevel).OrderByDescending(c => c.potential).Take(2);

        public bool HasPair(SpeciesData species) => Residents.Count(c => c.species == species) >= 2;
        public Egg EggOf(SpeciesData species) => Eggs.Find(e => e.child.species == species);
        public bool CanBreed(SpeciesData species) => EggOf(species) == null && Eggs.Count < MaxEggs && Parents(species).Count() == 2;

        public bool StartBreeding(SpeciesData species)
        {
            if (!CanBreed(species)) return false;
            var parents = Parents(species).ToList();
            return AddEgg(new CreatureInstance
            {
                species = species,
                potential = Mathf.Min(MaxPotential, parents[0].potential * 1.1f),
                generation = parents.Max(p => p.generation) + 1
            });
        }

        public bool AddEgg(CreatureInstance child)
        {
            if (Eggs.Count >= MaxEggs) return false;
            Eggs.Add(new Egg { child = child });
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
