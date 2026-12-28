using System.Linq;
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

        static PlacedProp Prop(Element e)
        {
            var p = ScriptableObject.CreateInstance<PropData>();
            p.element = e; p.bonus = 0.25f;
            return new PlacedProp { data = p };
        }

        static CreatureInstance Grown(SpeciesData species, float potential = 1f) =>
            new CreatureInstance { species = species, potential = potential, growth = CreatureInstance.NewGrowth(Vivarium.BreedLevel) };

        static Vivarium With(params CreatureInstance[] creatures)
        {
            var v = new Vivarium();
            foreach (var c in creatures) v.Add(c);
            return v;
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
        public void GuardianAndProps_StrengthenOnlyMatchingElement()
        {
            var fire = new CreatureInstance { species = Species(Element.Fire) };
            var water = new CreatureInstance { species = Species(Element.Water) };
            var v = With(fire, water);
            v.Blessings.Add(Element.Fire);
            v.Props.Add(Prop(Element.Fire));
            Assert.AreEqual(15.5f * CreatureInstance.Power(1), v.AttackOf(fire), 0.001f);
            Assert.AreEqual(10f * CreatureInstance.Power(1), v.AttackOf(water), 0.001f);
        }

        [Test]
        public void PropBonus_StopsAtLimit()
        {
            var v = new Vivarium();
            for (int i = 0; i < 5; i++) v.Props.Add(Prop(Element.Wind));
            Assert.AreEqual(1.5f, v.BonusFor(Element.Wind), 0.001f);
        }

        [Test]
        public void Add_OverflowGoesToBox()
        {
            var v = new Vivarium();
            var s = Species(Element.Fire);
            for (int i = 0; i < 6; i++) Assert.IsTrue(v.Add(new CreatureInstance { species = s }));
            var extra = new CreatureInstance { species = s };
            Assert.IsFalse(v.Add(extra));
            Assert.AreEqual(6, v.Residents.Count());
            CollectionAssert.AreEqual(new[] { extra }, v.Box);
        }

        [Test]
        public void Withdraw_SwapsWithSlot()
        {
            var a = new CreatureInstance { species = Species(Element.Fire) };
            var b = new CreatureInstance { species = Species(Element.Water) };
            var v = With(a);
            v.Box.Add(b);
            v.Withdraw(b, 0);
            Assert.AreSame(b, v.Slots[0]);
            CollectionAssert.AreEqual(new[] { a }, v.Box);
            v.Withdraw(a, 1);
            Assert.AreSame(a, v.Slots[1]);
            Assert.IsEmpty(v.Box);
        }

        [Test]
        public void Store_FreesSlotAndStopsHealing()
        {
            var a = new CreatureInstance { species = Species(Element.Fire), HpRatio = 0.5f };
            var v = With(a);
            v.Store(0);
            v.Heal(5f);
            Assert.IsNull(v.Slots[0]);
            Assert.AreEqual(0.5f, a.HpRatio, 0.001f);
        }

        [Test]
        public void Breeding_FinishesAfterParentsAreStored()
        {
            var s = Species(Element.Wind);
            var v = With(Grown(s), Grown(s));
            v.StartBreeding(s);
            v.Store(0);
            v.Store(1);
            Assert.IsNotNull(v.TickEggs(Vivarium.HatchSeconds + 1f));
        }

        [Test]
        public void Fainted_RevivesOnlyAfterEnoughHealing()
        {
            var c = new CreatureInstance { species = Species(Element.Fire) };
            var v = With(c);
            c.HpRatio = 0f;
            v.Heal(5f);
            Assert.IsTrue(c.Fainted);
            v.Heal(5f);
            Assert.IsFalse(c.Fainted);
        }

        [Test]
        public void Heal_SkipsCreatureThatIsOut()
        {
            var c = new CreatureInstance { species = Species(Element.Fire), HpRatio = 0.5f };
            var v = With(c);
            v.Out = c;
            v.Heal(5f);
            Assert.AreEqual(0.5f, c.HpRatio, 0.001f);
        }

        [Test]
        public void Breeding_ChildIsStrongerThanBestParent()
        {
            var s = Species(Element.Wind);
            var v = With(Grown(s));
            Assert.IsFalse(v.StartBreeding(s));
            v.Add(Grown(s, 1.2f));
            Assert.IsTrue(v.StartBreeding(s));
            Assert.IsNull(v.TickEggs(Vivarium.HatchSeconds - 1f));
            var child = v.TickEggs(2f).child;
            Assert.AreEqual(1, child.Level);
            Assert.AreEqual(1.32f, child.potential, 0.001f);
            Assert.AreEqual(1, child.generation);
            Assert.AreEqual(3, v.Residents.Count());
        }

        [Test]
        public void Breeding_NeedsTwoGrownParentsAndOneEggPerSpecies()
        {
            var s = Species(Element.Earth);
            var v = With(Grown(s), new CreatureInstance { species = s });
            Assert.IsTrue(v.HasPair(s));
            Assert.IsFalse(v.StartBreeding(s));
            v.Add(Grown(s));
            Assert.IsTrue(v.StartBreeding(s));
            Assert.IsFalse(v.StartBreeding(s));
        }

        [Test]
        public void GainExp_GivesAllToTheOneOutAndPartToOthers()
        {
            var a = new CreatureInstance { species = Species(Element.Fire) };
            var b = new CreatureInstance { species = Species(Element.Water) };
            var v = With(a, b);
            v.Out = a;
            CollectionAssert.AreEqual(new[] { a }, v.GainExp(a.growth.Need));
            Assert.AreEqual(2, a.Level);
            Assert.AreEqual(1, b.Level);
            Assert.Greater(b.growth.Exp, 0);
        }

        [Test]
        public void Size_GrowsWithLevel()
        {
            for (int level = 1; level < CreatureInstance.MaxLevel; level++)
                Assert.Greater(CreatureInstance.SizeAt(level + 1), CreatureInstance.SizeAt(level));
            Assert.Less(CreatureInstance.SizeAt(1), 0.4f);
        }
    }
}
