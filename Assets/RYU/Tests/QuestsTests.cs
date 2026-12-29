using System.Collections.Generic;
using NUnit.Framework;

namespace TinyWorld
{
    public class QuestsTests
    {
        [Test]
        public void Guardians_ComeInOrderAndGetStronger()
        {
            var beaten = new HashSet<Element>();
            int level = 0;
            foreach (var expected in new[] { Element.Water, Element.Wind, Element.Earth, Element.Fire })
            {
                var next = Quests.NextGuardian(beaten);
                Assert.AreEqual(expected, next);
                Assert.Greater(Quests.GuardianLevel(next), level);
                level = Quests.GuardianLevel(next);
                beaten.Add(next);
            }
            Assert.AreEqual(Element.None, Quests.NextGuardian(beaten));
        }

        [Test]
        public void GuardianBeatenEarly_IsSkipped()
        {
            Assert.AreEqual(Element.Earth, Quests.NextGuardian(new[] { Element.Wind, Element.Water }));
            Assert.AreEqual(Element.Water, Quests.NextGuardian(new[] { Element.Fire }));
        }
    }
}
