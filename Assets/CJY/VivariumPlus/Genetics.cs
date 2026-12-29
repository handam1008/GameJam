using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;

namespace VivariumPlus
{
    [Flags]
    public enum Trait { None = 0, Hardy = 1, Busy = 2, Fertile = 4, Big = 8, Shiny = 16 }

    /// <summary>달팽이 한 마리의 유전 정보. CreatureInstance는 RYU 코드라 따로 붙여 둔다.</summary>
    public class Genes
    {
        public Trait traits;
        public Color tint = Color.white;
        public float rest;
        public float busyTime, shinyTime;
    }

    public struct Forecast
    {
        public float quality, seconds, potentialMin, potentialMax, mutation, shiny;
        public SpeciesData[] species;
        public Trait shared, possible;
    }

    public static class Traits
    {
        public static readonly Trait[] All = { Trait.Hardy, Trait.Busy, Trait.Fertile, Trait.Big, Trait.Shiny };

        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.Hardy: return "튼튼";
                case Trait.Busy: return "부지런";
                case Trait.Fertile: return "다산";
                case Trait.Big: return "큰몸집";
                case Trait.Shiny: return "빛남";
                default: return "없음";
            }
        }

        public static string Help(Trait t)
        {
            switch (t)
            {
                case Trait.Hardy: return "회복 2배";
                case Trait.Busy: return "재료 더 모음";
                case Trait.Fertile: return "알이 빨리 깸";
                case Trait.Big: return "체력·공격 증가";
                case Trait.Shiny: return "빛가루를 만듦";
                default: return "";
            }
        }

        public static IEnumerable<Trait> In(Trait set) => All.Where(t => (set & t) != 0);
        public static string List(Trait set) => set == Trait.None ? "없음" : string.Join(", ", In(set).Select(Name));
    }

    /// <summary>교배 규칙. 화면과 씬을 모르는 순수 계산이다.</summary>
    public static class Breeding
    {
        public const int MaxTraits = 2;
        public const float ParentRest = 20f;
        public const float NeedHp = 0.5f;
        public const float InheritOne = 0.5f, InheritBoth = 0.9f;
        const float BigBonus = 0.08f, WildTrait = 0.35f;

        public static Genes Wild(System.Random random)
        {
            var genes = new Genes();
            if (random.NextDouble() < WildTrait) genes.traits = Traits.All[random.Next(Traits.All.Length - 1)];
            return genes;
        }

        /// <summary>교배할 수 없는 이유. 할 수 있으면 null.</summary>
        public static string Blocked(CreatureInstance a, Genes ga, CreatureInstance b, Genes gb, CreatureInstance outside, SpeciesData mix = null)
        {
            if (a == null || b == null || a == b) return "부모 두 마리를 고르세요";
            if (mix == null && a.species != b.species && a.species.element != b.species.element) return "같은 속성 또는 지정된 부모 조합을 고르세요";
            if (a == outside || b == outside) return "밖에 나가 있는 달팽이가 있습니다";
            if (a.HpRatio < NeedHp || b.HpRatio < NeedHp) return "체력이 절반은 넘어야 합니다";
            float rest = Mathf.Max(ga.rest, gb.rest);
            return rest > 0f ? $"쉬는 중입니다 {Mathf.CeilToInt(rest)}초" : null;
        }

        public static Forecast Predict(CreatureInstance a, Genes ga, CreatureInstance b, Genes gb, float quality, SpeciesData mix = null)
        {
            quality = Mathf.Clamp01(quality);
            float mean = (a.potential + b.potential) * 0.5f, best = Mathf.Max(a.potential, b.potential);
            float start = Mathf.Lerp(mean, best, 0.5f + quality * 0.5f);
            var both = ga.traits | gb.traits;
            return new Forecast
            {
                quality = quality,
                seconds = Vivarium.HatchSeconds * Mathf.Lerp(1.3f, 0.7f, quality) * ((both & Trait.Fertile) != 0 ? 0.7f : 1f),
                potentialMin = Mathf.Min(Vivarium.MaxPotential, start * Mathf.Lerp(0.98f, 1.05f, quality)),
                potentialMax = Mathf.Min(Vivarium.MaxPotential, start * Mathf.Lerp(1.06f, 1.15f, quality)),
                mutation = Mathf.Lerp(0.08f, 0.2f, quality),
                shiny = Mathf.Lerp(0.02f, 0.08f, quality),
                species = mix != null ? new[] { mix } : a.species == b.species ? new[] { a.species } : new[] { a.species, b.species },
                shared = ga.traits & gb.traits,
                possible = both
            };
        }

        public static CreatureInstance Child(CreatureInstance a, Genes ga, CreatureInstance b, Genes gb, Forecast f, System.Random random, out Genes genes)
        {
            float Roll() => (float)random.NextDouble();
            genes = new Genes();
            int count = 0;
            // 양쪽이 함께 가진 특성부터 물려받아야 두 칸 제한에 밀리지 않는다.
            foreach (var t in Traits.In(f.possible).OrderByDescending(t => (f.shared & t) != 0).ThenBy(t => random.Next()).ToList())
            {
                if (count >= MaxTraits || Roll() >= ((f.shared & t) != 0 ? InheritBoth : InheritOne)) continue;
                genes.traits |= t;
                count++;
            }
            bool mutated = Roll() < f.mutation;
            if (mutated && count < MaxTraits)
            {
                var held = genes.traits;
                var fresh = Traits.All.Where(t => t != Trait.Shiny && (held & t) == 0).ToArray();
                genes.traits |= fresh[random.Next(fresh.Length)];
                count++;
            }
            if (count < MaxTraits && Roll() < f.shiny) genes.traits |= Trait.Shiny;

            var tint = Color.Lerp(ga.tint, gb.tint, Roll());
            var hue = Color.HSVToRGB(Roll(), 0.55f, 1f);
            genes.tint = Color.Lerp(tint, hue, mutated ? 0.65f : 0.12f);

            float potential = Mathf.Lerp(f.potentialMin, f.potentialMax, Roll());
            if ((genes.traits & Trait.Big) != 0) potential += BigBonus;
            return new CreatureInstance
            {
                species = f.species[random.Next(f.species.Length)],
                potential = Mathf.Min(Vivarium.MaxPotential, potential),
                generation = Mathf.Max(a.generation, b.generation) + 1
            };
        }
    }
}
