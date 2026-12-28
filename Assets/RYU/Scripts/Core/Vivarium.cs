using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class CreatureInstance
    {
        public SpeciesData species;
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
        public string Label => generation > 0 ? $"{species.displayName} ({generation + 1}세대)" : species.displayName;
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
        public const float BreedSeconds = 25f;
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

        CreatureInstance egg;

        public IEnumerable<CreatureInstance> Residents => Slots.Where(c => c != null);
        public SpeciesData Breeding => egg?.species;
        public float BreedLeft { get; private set; }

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

        public int CountOf(PropData prop) =>
            prop.fromMaterial ? Mathf.FloorToInt(Mats[(int)prop.material] + 0.001f) : bag.TryGetValue(prop, out int n) ? n : 0;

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

        public float MaxHpOf(CreatureInstance c) => c.species.maxHp * c.potential * BonusFor(c.species.element);
        public float AttackOf(CreatureInstance c) => c.species.attack * c.potential * BonusFor(c.species.element);
        public float Comfort(SpeciesData s) => Mathf.Clamp01(Stats.Of(s.habitat) / s.habitatNeed);

        public void Heal(float seconds)
        {
            foreach (var c in Residents)
                if (c != Out) c.HpRatio += HealPerSecond * seconds;
        }

        public bool CanBreed(SpeciesData species) => egg == null && Residents.Count(c => c.species == species) >= 2;

        public bool StartBreeding(SpeciesData species)
        {
            if (!CanBreed(species)) return false;
            var parents = Residents.Where(c => c.species == species).OrderByDescending(c => c.potential).Take(2).ToList();
            egg = new CreatureInstance
            {
                species = species,
                potential = Mathf.Min(MaxPotential, parents[0].potential * 1.1f),
                generation = parents.Max(p => p.generation) + 1
            };
            BreedLeft = BreedSeconds;
            return true;
        }

        public CreatureInstance TickBreeding(float deltaTime)
        {
            if (egg == null) return null;
            BreedLeft -= deltaTime;
            if (BreedLeft > 0f) return null;
            var child = egg;
            egg = null;
            Add(child);
            return child;
        }
    }
}
