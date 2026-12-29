using System.Linq;
using NUnit.Framework;
using TinyWorld;
using UnityEngine;

namespace VivariumPlus
{
    public class BreedingTests
    {
        static SpeciesData Species(Element element)
        {
            var s = ScriptableObject.CreateInstance<SpeciesData>();
            s.element = element;
            return s;
        }

        static CreatureInstance Snail(SpeciesData s, float potential = 1f, int generation = 0) =>
            new CreatureInstance { species = s, potential = potential, generation = generation };

        static string Blocked(CreatureInstance a, CreatureInstance b, CreatureInstance outside = null, float rest = 0f) =>
            Breeding.Blocked(a, new Genes { rest = rest }, b, new Genes(), outside);

        [Test]
        public void SameElementCanBreedEvenAcrossSpecies()
        {
            Assert.IsNull(Blocked(Snail(Species(Element.Fire)), Snail(Species(Element.Fire))));
            Assert.IsNotNull(Blocked(Snail(Species(Element.Fire)), Snail(Species(Element.Water))));
        }

        [Test]
        public void RegisteredMix_OverridesElementAndParentRolls()
        {
            var a = Snail(Species(Element.Grass));
            var b = Snail(Species(Element.Wind));
            var mix = Species(Element.Grass);
            var ga = new Genes();
            var gb = new Genes();
            Assert.IsNull(Breeding.Blocked(a, ga, b, gb, null, mix));
            var forecast = Breeding.Predict(a, ga, b, gb, 0.5f, mix);
            Assert.AreSame(mix, forecast.species.Single());
            Assert.AreSame(mix, Breeding.Child(a, ga, b, gb, forecast, new System.Random(1), out _).species);
        }

        [Test]
        public void TiredHurtOrOutsideParentsAreRefused()
        {
            var s = Species(Element.Fire);
            Snail(s);
            CreatureInstance a = Snail(s), b = Snail(s);
            Assert.IsNotNull(Blocked(a, a));
            Assert.IsNotNull(Blocked(a, b, b));
            Assert.IsNotNull(Blocked(a, b, null, 3f));
            b.HpRatio = 0.3f;
            Assert.IsNotNull(Blocked(a, b));
        }

        [Test]
        public void BetterWorldGivesStrongerAndFasterEggs()
        {
            var s = Species(Element.Fire);
            var poor = Breeding.Predict(Snail(s), new Genes(), Snail(s), new Genes(), 0f);
            var rich = Breeding.Predict(Snail(s), new Genes(), Snail(s), new Genes(), 1f);
            Assert.Greater(rich.potentialMin, poor.potentialMin);
            Assert.Less(rich.seconds, poor.seconds);
        }

        [Test]
        public void ChildrenStayInsideTheForecast()
        {
            SpeciesData s = Species(Element.Fire), t = Species(Element.Fire);
            CreatureInstance a = Snail(s, 1.2f, 1), b = Snail(t, 1.95f, 3);
            var ga = new Genes { traits = Trait.Hardy | Trait.Busy };
            var gb = new Genes { traits = Trait.Hardy | Trait.Shiny };
            var f = Breeding.Predict(a, ga, b, gb, 0.8f);
            var random = new System.Random(1);
            int hardy = 0, busy = 0, first = 0;
            const int runs = 2000;
            for (int i = 0; i < runs; i++)
            {
                var child = Breeding.Child(a, ga, b, gb, f, random, out var g);
                Assert.LessOrEqual(Traits.In(g.traits).Count(), Breeding.MaxTraits);
                Assert.That(child.potential, Is.InRange(f.potentialMin, Vivarium.MaxPotential));
                Assert.AreEqual(4, child.generation);
                if ((g.traits & Trait.Hardy) != 0) hardy++;
                if ((g.traits & Trait.Busy) != 0) busy++;
                if (child.species == s) first++;
            }
            Assert.AreEqual(0.9f, hardy / (float)runs, 0.04f);
            Assert.AreEqual(0.5f, first / (float)runs, 0.05f);
            Assert.Greater(busy, 0);
        }
    }
}
