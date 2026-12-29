using System.Collections.Generic;
using NUnit.Framework;

namespace TinyWorld
{
    public class QuestsTests
    {
        [Test]
        public void Guardians_ComeInOrderAndEachHelpsWithTheNext()
        {
            var beaten = new HashSet<Element>();
            var previous = Element.None;
            int level = 0;
            foreach (var expected in new[] { Element.Water, Element.Fire, Element.Wind, Element.Earth })
            {
                var next = Quests.NextGuardian(beaten);
                Assert.AreEqual(expected, next);
                if (previous != Element.None) Assert.AreEqual(previous, ElementChart.CounterOf(next));
                Assert.Greater(Quests.GuardianLevel(next), level);
                level = Quests.GuardianLevel(next);
                beaten.Add(previous = next);
            }
            Assert.AreEqual(Element.None, Quests.NextGuardian(beaten));
        }

        [Test]
        public void GuardianBeatenEarly_IsSkipped()
        {
            Assert.AreEqual(Element.Wind, Quests.NextGuardian(new[] { Element.Fire, Element.Water }));
            Assert.AreEqual(Element.Water, Quests.NextGuardian(new[] { Element.Fire }));
        }
    }
}
