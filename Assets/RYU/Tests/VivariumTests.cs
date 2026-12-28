using NUnit.Framework;
using UnityEngine;

namespace TinyWorld
{
    public class VivariumTests
    {
        static SpeciesData Species(Element e)
        {
            var s = ScriptableObject.CreateInstance<SpeciesData>();
            s.element = e; s.maxHp = 100f; s.attack = 10f;
            return s;
        }

        static PropData Prop(Element e)
        {
            var p = ScriptableObject.CreateInstance<PropData>();
            p.element = e; p.bonus = 0.25f;
            return p;
        }

        [TestCase(Element.Water, Element.Fire)]
        [TestCase(Element.Fire, Element.Wind)]
        [TestCase(Element.Wind, Element.Earth)]
        [TestCase(Element.Earth, Element.Water)]
        public void Advantage_IsStrongOneWayAndWeakTheOther(Element winner, Element loser)
        {
            Assert.AreEqual(ElementChart.Strong, ElementChart.Multiplier(winner, loser));
            Assert.AreEqual(ElementChart.Weak, ElementChart.Multiplier(loser, winner));
        }

        [Test]
        public void NeutralAttack_IsAlwaysNormal() => Assert.AreEqual(1f, ElementChart.Multiplier(Element.None, Element.Fire));

        [Test]
        public void ThemeAndProps_StrengthenOnlyMatchingElement()
        {
            var jar = new Vivarium("불", Element.Fire);
            jar.TryAdd(Prop(Element.Fire));
            var fire = new CreatureInstance { species = Species(Element.Fire) };
            var water = new CreatureInstance { species = Species(Element.Water) };
            Assert.AreEqual(15.5f, jar.AttackOf(fire), 0.001f);
            Assert.AreEqual(10f, jar.AttackOf(water), 0.001f);
        }

        [Test]
        public void CreaturesAndProps_ShareSixSlots()
        {
            var jar = new Vivarium("병", Element.None);
            for (int i = 0; i < 3; i++) Assert.IsTrue(jar.TryAdd(Prop(Element.Fire)));
            for (int i = 0; i < 3; i++) Assert.IsTrue(jar.TryAdd(new CreatureInstance { species = Species(Element.Fire) }));
            Assert.IsFalse(jar.TryAdd(Prop(Element.Fire)));
            Assert.IsFalse(jar.TryAdd(new CreatureInstance { species = Species(Element.Fire) }));
        }

        [Test]
        public void Breeding_ChildIsStrongerThanBestParent()
        {
            var s = Species(Element.Wind);
            var jar = new Vivarium("병", Element.None);
            jar.TryAdd(new CreatureInstance { species = s, potential = 1f });
            Assert.IsFalse(jar.StartBreeding(s));
            jar.TryAdd(new CreatureInstance { species = s, potential = 1.2f });
            Assert.IsTrue(jar.StartBreeding(s));
            Assert.AreEqual(3, jar.Used);
            Assert.IsNull(jar.TickBreeding(Vivarium.BreedSeconds - 1f));
            var child = jar.TickBreeding(2f);
            Assert.AreEqual(1.32f, child.potential, 0.001f);
            Assert.AreEqual(1, child.generation);
            Assert.AreEqual(3, jar.Used);
        }

        [Test]
        public void Breeding_CancelsWhenParentLeaves()
        {
            var s = Species(Element.Wind);
            var jar = new Vivarium("병", Element.None);
            jar.TryAdd(new CreatureInstance { species = s });
            jar.TryAdd(new CreatureInstance { species = s });
            jar.StartBreeding(s);
            jar.Creatures.RemoveAt(0);
            Assert.IsNull(jar.TickBreeding(Vivarium.BreedSeconds + 1f));
            Assert.AreEqual(1, jar.Used);
        }
    }
}
