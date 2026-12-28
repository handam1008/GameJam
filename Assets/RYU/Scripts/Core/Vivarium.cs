using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// 잡은 생물 한 마리의 상태. 체력은 비율로 저장해 비바리움을 옮겨도 그대로 유지된다.
    public class CreatureInstance
    {
        public SpeciesData species;
        public float potential = 1f;
        public int generation;
        public float hpRatio = 1f;

        public bool Fainted => hpRatio <= 0f;
        public string Label => generation > 0 ? $"{species.displayName} ({generation + 1}세대)" : species.displayName;
    }

    /// 비바리움 하나의 규칙: 칸, 강화, 회복, 번식.
    public class Vivarium
    {
        public const int Capacity = 6;
        public const float ThemeBonus = 0.3f;
        public const float BreedSeconds = 25f;
        public const float MaxPotential = 2f;

        public readonly string Name;
        public readonly Element Theme;
        public readonly List<CreatureInstance> Creatures = new List<CreatureInstance>();
        public readonly List<PropData> Props = new List<PropData>();
        public readonly Terrarium Land = new Terrarium();

        public SpeciesData Breeding { get; private set; }
        public float BreedLeft { get; private set; }

        public Vivarium(string name, Element theme)
        {
            Name = name;
            Theme = theme;
        }

        // 알도 한 칸을 차지한다.
        public int Used => Creatures.Count + Props.Count + (Breeding != null ? 1 : 0);
        public bool IsFull => Used >= Capacity;

        public bool TryAdd(CreatureInstance creature)
        {
            if (IsFull) return false;
            Creatures.Add(creature);
            return true;
        }

        public bool TryAdd(PropData prop)
        {
            if (IsFull) return false;
            Props.Add(prop);
            return true;
        }

        public float BonusFor(Element element)
        {
            float bonus = 1f;
            if (Theme != Element.None && Theme == element) bonus += ThemeBonus;
            foreach (var prop in Props)
                if (prop.element == element) bonus += prop.bonus;
            return bonus;
        }

        public float MaxHpOf(CreatureInstance c) => c.species.maxHp * c.potential * BonusFor(c.species.element);
        public float AttackOf(CreatureInstance c) => c.species.attack * c.potential * BonusFor(c.species.element);

        public void Heal(float ratio)
        {
            foreach (var c in Creatures) c.hpRatio = Mathf.Min(1f, c.hpRatio + ratio);
        }

        public bool CanBreed(SpeciesData species) =>
            Breeding == null && !IsFull && Creatures.Count(c => c.species == species) >= 2;

        public bool StartBreeding(SpeciesData species)
        {
            if (!CanBreed(species)) return false;
            Breeding = species;
            BreedLeft = BreedSeconds;
            return true;
        }

        /// 새끼가 태어난 순간에만 그 개체를 돌려준다.
        public CreatureInstance TickBreeding(float deltaTime)
        {
            if (Breeding == null) return null;
            BreedLeft -= deltaTime;
            if (BreedLeft > 0f) return null;

            var species = Breeding;
            Breeding = null;
            var parents = Creatures.Where(c => c.species == species).OrderByDescending(c => c.potential).Take(2).ToList();
            if (parents.Count < 2) return null; // 부모를 옮기면 번식은 취소된다.

            var child = new CreatureInstance
            {
                species = species,
                potential = Mathf.Min(MaxPotential, parents[0].potential * 1.1f),
                generation = parents.Max(p => p.generation) + 1
            };
            Creatures.Add(child);
            return child;
        }
    }
}
