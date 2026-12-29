using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    [Flags]
    public enum Trait { None = 0, Hardy = 1, Busy = 2, Fertile = 4, Big = 8, Shiny = 16 }

    public static class Traits
    {
        public const float BigScale = 1.25f;
        public const float BusyGather = 0.7f;
        public const float ShinySeconds = 40f;

        public static readonly Trait[] All = { Trait.Hardy, Trait.Busy, Trait.Fertile, Trait.Big, Trait.Shiny };

        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.Hardy: return "튼튼";
                case Trait.Busy: return "부지런";
                case Trait.Fertile: return "다산";
                case Trait.Big: return "큰몸집";
                default: return "빛남";
            }
        }

        static string Help(Trait t)
        {
            switch (t)
            {
                case Trait.Hardy: return "두 배로 회복";
                case Trait.Busy: return "재료를 더 모음";
                case Trait.Fertile: return "알이 빨리 깸";
                case Trait.Big: return "더 크고 셈";
                default: return "빛가루를 만듦";
            }
        }

        public static IEnumerable<Trait> In(Trait set) => All.Where(t => (set & t) != 0);
        public static string List(Trait set) => string.Join(", ", In(set).Select(Name));
        public static string Explain(Trait set) => string.Join("   ", In(set).Select(t => $"{Name(t)}: {Help(t)}"));
    }

    public struct Forecast
    {
        public float seconds, potentialMin, potentialMax, mutation, shiny;
        public Trait shared, possible;
        public SpeciesData mix;
    }

    public static class Breeding
    {
        public const int MinLevel = 5;
        public const int MaxTraits = 2;
        public const float ParentRest = 20f;
        public const float NeedHp = 0.5f;
        const float InheritOne = 0.5f, InheritBoth = 0.9f;
        const float BigBonus = 0.08f, WildTrait = 0.35f;

        public static Trait Wild(System.Random random) =>
            random.NextDouble() < WildTrait ? Traits.All[random.Next(Traits.All.Length - 1)] : Trait.None;

        public static string Blocked(CreatureInstance a, CreatureInstance b, bool mixes = false)
        {
            if (a == null || b == null || a == b) return "부모 두 마리를 고르세요";
            if (!mixes && a.species.element != b.species.element) return "속성이 같아야 합니다";
            if (a.Level < MinLevel || b.Level < MinLevel) return $"둘 다 레벨 {MinLevel}이 되어야 합니다";
            if (a.HpRatio < NeedHp || b.HpRatio < NeedHp) return "체력이 절반은 넘어야 합니다";
            float rest = Mathf.Max(a.rest, b.rest);
            return rest > 0f ? $"쉬는 중입니다 {Mathf.CeilToInt(rest)}초" : null;
        }

        public static Forecast Predict(CreatureInstance a, CreatureInstance b, float quality)
        {
            quality = Mathf.Clamp01(quality);
            float mean = (a.potential + b.potential) * 0.5f, best = Mathf.Max(a.potential, b.potential);
            float start = Mathf.Lerp(mean, best, 0.5f + quality * 0.5f);
            var both = a.traits | b.traits;
            return new Forecast
            {
                seconds = Vivarium.HatchSeconds * Mathf.Lerp(1.3f, 0.7f, quality) * ((both & Trait.Fertile) != 0 ? 0.7f : 1f),
                potentialMin = Mathf.Min(Vivarium.MaxPotential, start * Mathf.Lerp(0.98f, 1.05f, quality)),
                potentialMax = Mathf.Min(Vivarium.MaxPotential, start * Mathf.Lerp(1.06f, 1.15f, quality)),
                mutation = Mathf.Lerp(0.08f, 0.2f, quality),
                shiny = Mathf.Lerp(0.02f, 0.08f, quality),
                shared = a.traits & b.traits,
                possible = both
            };
        }

        public static CreatureInstance Child(CreatureInstance a, CreatureInstance b, Forecast f, System.Random random)
        {
            float Roll() => (float)random.NextDouble();
            var traits = Trait.None;
            int count = 0;
            foreach (var t in Traits.In(f.possible).OrderByDescending(t => (f.shared & t) != 0).ThenBy(t => random.Next()).ToList())
            {
                if (count >= MaxTraits || Roll() >= ((f.shared & t) != 0 ? InheritBoth : InheritOne)) continue;
                traits |= t;
                count++;
            }
            bool mutated = Roll() < f.mutation;
            if (mutated && count < MaxTraits)
            {
                var fresh = Traits.All.Where(t => t != Trait.Shiny && (traits & t) == 0).ToArray();
                traits |= fresh[random.Next(fresh.Length)];
                count++;
            }
            if (count < MaxTraits && Roll() < f.shiny) traits |= Trait.Shiny;

            var tint = Color.Lerp(a.tint, b.tint, Roll());
            var hue = Color.HSVToRGB(Roll(), 0.55f, 1f);
            float potential = Mathf.Lerp(f.potentialMin, f.potentialMax, Roll()) + ((traits & Trait.Big) != 0 ? BigBonus : 0f);
            return new CreatureInstance
            {
                species = f.mix != null ? f.mix : Roll() < 0.5f ? a.species : b.species,
                potential = Mathf.Min(Vivarium.MaxPotential, potential),
                generation = Mathf.Max(a.generation, b.generation) + 1,
                traits = traits,
                tint = Color.Lerp(tint, hue, mutated ? 0.65f : 0.12f)
            };
        }
    }
}
