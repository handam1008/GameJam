using System.Linq;
using NUnit.Framework;
using UnityEditor;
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
            new CreatureInstance { species = species, potential = potential, growth = CreatureInstance.NewGrowth(Breeding.MinLevel) };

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
        [TestCase(Element.Fire, Element.Ice)]
        [TestCase(Element.Ice, Element.Grass)]
        [TestCase(Element.Grass, Element.Water)]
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
            Assert.IsTrue(v.Breed(v.Slots[0], v.Slots[1]));
            v.Store(0);
            v.Store(1);
            Assert.IsNotNull(v.TickEggs(Vivarium.HatchSeconds * 2f));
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
        public void Breeding_FollowsTheForecast()
        {
            var s = Species(Element.Wind);
            CreatureInstance a = Grown(s), b = Grown(s, 1.2f);
            b.generation = 2;
            var v = With(a, b);
            var forecast = v.Predict(a, b);
            Assert.IsTrue(v.Breed(a, b));
            Assert.IsNull(v.TickEggs(forecast.seconds - 1f));
            var child = v.TickEggs(2f).child;
            Assert.AreEqual(1, child.Level);
            Assert.AreEqual(3, child.generation);
            Assert.That(child.potential, Is.InRange(forecast.potentialMin, Vivarium.MaxPotential));
            Assert.AreEqual(3, v.Residents.Count());
        }

        [Test]
        public void Breeding_NeedsTwoHealthyRestedGrownParentsOfOneElement()
        {
            CreatureInstance a = Grown(Species(Element.Earth)), b = Grown(Species(Element.Earth)), other = Grown(Species(Element.Fire));
            var young = new CreatureInstance { species = a.species };
            var v = With(a, b, other, young);
            Assert.IsNull(v.Blocked(a, b));
            Assert.IsNotNull(v.Blocked(a, a));
            Assert.IsNotNull(v.Blocked(a, null));
            Assert.IsNotNull(v.Blocked(a, other));
            Assert.IsNotNull(v.Blocked(a, young));
            v.Out = b;
            Assert.IsNotNull(v.Blocked(a, b));
            v.Out = null;
            b.HpRatio = 0.3f;
            Assert.IsNotNull(v.Blocked(a, b));
            b.HpRatio = 1f;
            Assert.IsTrue(v.Breed(a, b));
            Assert.IsFalse(v.Breed(a, b));
            v.Rest(500f);
            Assert.IsTrue(v.Breed(a, b));
        }

        [TestCase("Ground", "StrongWind", "Quake")]
        [TestCase("Turban", "Turban", "Vroom")]
        [TestCase("Wind", "StrongWind", "Plane")]
        [TestCase("Flower", "Wind", "SpringBreeze")]
        [TestCase("Turbo", "Sun", "Jet")]
        [TestCase("Moon", "Sun", "Shakyamuni")]
        public void ExclusiveMix_HatchesInEitherOrder(string first, string second, string result)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/RYU/Data/GameDatabase.asset");
            var child = db.SpeciesNamed("Snail_" + result);
            Assert.IsTrue(child.notWild && child.notInNest);
            foreach (var order in new[] { (first, second), (second, first) })
            {
                var a = Grown(db.SpeciesNamed("Snail_" + order.Item1));
                var b = Grown(db.SpeciesNamed("Snail_" + order.Item2));
                var home = With(a, b);
                home.Mix = db.MixOf;
                Assert.AreSame(child, home.Predict(a, b).mix);
                Assert.IsNull(home.Blocked(a, b));
                Assert.IsTrue(home.Breed(a, b));
                Assert.AreSame(child, home.TickEggs(home.Eggs.Single().total).child.species);
            }
        }

        [Test]
        public void Breeding_MixGivesItsOwnKind()
        {
            SpeciesData earth = Species(Element.Earth), fire = Species(Element.Fire), child = Species(Element.Fire);
            (earth.name, fire.name, child.name) = ("Earth", "Fire", "Child");
            child.parents = new[] { earth, fire };
            var database = ScriptableObject.CreateInstance<GameDatabase>();
            database.species = new[] { earth, fire, child };
            CreatureInstance a = Grown(fire), b = Grown(earth);
            var v = With(a, b);
            Assert.IsNotNull(v.Blocked(a, b));
            v.Mix = database.MixOf;
            Assert.IsNull(v.Blocked(a, b));
            Assert.IsTrue(v.Breed(a, b));
            Assert.AreEqual(child, v.Eggs[0].child.species);
            Assert.IsNull(database.MixOf(earth, earth));
        }

        [Test]
        public void Breeding_BetterWorldGivesStrongerAndFasterEggs()
        {
            var s = Species(Element.Fire);
            var poor = Breeding.Predict(Grown(s), Grown(s), 0f);
            var rich = Breeding.Predict(Grown(s), Grown(s), 1f);
            Assert.Greater(rich.potentialMin, poor.potentialMin);
            Assert.Less(rich.seconds, poor.seconds);
        }

        [Test]
        public void Breeding_SharedTraitsPassDownMostOften()
        {
            CreatureInstance a = Grown(Species(Element.Fire), 1.2f), b = Grown(Species(Element.Fire), 1.95f);
            a.traits = Trait.Hardy | Trait.Busy;
            b.traits = Trait.Hardy | Trait.Shiny;
            var f = Breeding.Predict(a, b, 0.8f);
            var random = new System.Random(1);
            const int runs = 2000;
            var children = Enumerable.Range(0, runs).Select(_ => Breeding.Child(a, b, f, random)).ToList();
            Assert.IsTrue(children.All(c => Traits.In(c.traits).Count() <= Breeding.MaxTraits));
            Assert.AreEqual(0.9f, children.Count(c => c.Has(Trait.Hardy)) / (float)runs, 0.04f);
            Assert.AreEqual(0.5f, children.Count(c => c.species == a.species) / (float)runs, 0.05f);
            Assert.IsTrue(children.Any(c => c.Has(Trait.Busy)));
        }

        [Test]
        public void HardyTrait_HealsTwiceAsFast()
        {
            CreatureInstance plain = Grown(Species(Element.Fire)), hardy = Grown(Species(Element.Fire));
            hardy.traits = Trait.Hardy;
            plain.HpRatio = hardy.HpRatio = 0.4f;
            With(plain, hardy).Heal(2f);
            Assert.AreEqual((plain.HpRatio - 0.4f) * 2f, hardy.HpRatio - 0.4f, 0.001f);
        }

        [Test]
        public void Decor_OnlyAllowsOverlapAtAnotherHeight()
        {
            var data = ScriptableObject.CreateInstance<PropData>();
            data.model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            data.tankScale = 1f;
            var props = new[] { new PlacedProp { data = data } };
            Assert.IsTrue(Decor.Overlaps(props, data, 0.2f, 0f, 1f, 0f, null));
            Assert.IsFalse(Decor.Overlaps(props, data, 0.2f, 0f, 1f, 0f, props[0]));
            Assert.IsFalse(Decor.Overlaps(props, data, 0.2f, 0f, 1f, 1f, null));
            Assert.IsFalse(Decor.Overlaps(props, data, 2f, 0f, 1f, 0f, null));
            Object.DestroyImmediate(data.model);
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

        [TestCase(10, 20, 0.5f)]
        [TestCase(1, 90, 0.3f)]
        [TestCase(17, 32, 0.4f)]
        [TestCase(40, 20, 1.7f)]
        [TestCase(20, 10, 1.5f)]
        [TestCase(12, 12, 1f)]
        [TestCase(15, 20, 0.75f)]
        public void LevelGap_ChangesDamage(int attacker, int defender, float expected) =>
            Assert.AreEqual(expected, CreatureInstance.Edge(attacker, defender), 0.001f);

        [Test]
        public void Size_GrowsWithLevel()
        {
            for (int level = 1; level < 20; level++)
                Assert.Greater(CreatureInstance.SizeAt(level + 1), CreatureInstance.SizeAt(level));
            Assert.AreEqual(CreatureInstance.SizeAt(20), CreatureInstance.SizeAt(CreatureInstance.MaxLevel));
            Assert.Less(CreatureInstance.SizeAt(1), 0.4f);
        }
    }
}
