using NUnit.Framework;

namespace TinyWorld
{
    public class CatchOddsTests
    {
        [TestCase(1f, Rank.Normal, 0.1f)]
        [TestCase(0.5f, Rank.Normal, 0.5f)]
        [TestCase(0f, Rank.Normal, 0.9f)]
        [TestCase(1f, Rank.Guardian, 0.05f)]
        [TestCase(0.5f, Rank.Guardian, 0.25f)]
        public void Chance_RisesAsHpFalls(float hpRatio, Rank rank, float expected) =>
            Assert.AreEqual(expected, CatchOdds.Chance(hpRatio, rank), 0.001f);

        [Test]
        public void StrongNet_CatchesBetterButNeverSurely()
        {
            Assert.AreEqual(0.16f, CatchOdds.Chance(1f, Rank.Normal, true), 0.001f);
            Assert.AreEqual(0.95f, CatchOdds.Chance(0f, Rank.Normal, true), 0.001f);
        }

        [TestCase(-5, 0.9f)]
        [TestCase(0, 0.9f)]
        [TestCase(10, 0.45f)]
        [TestCase(20, 0f)]
        [TestCase(50, 0f)]
        public void Chance_FallsWhenTheSnailIsStronger(int gap, float expected) =>
            Assert.AreEqual(expected, CatchOdds.Chance(0f, Rank.Normal, false, gap), 0.001f);

        [TestCase(0f, 3)]
        [TestCase(0.39f, 3)]
        [TestCase(0.41f, 2)]
        [TestCase(0.7f, 1)]
        [TestCase(0.9f, 0)]
        [TestCase(1f, 0)]
        public void ShakesHeld_CloserMissLastsLonger(float roll, int expected) =>
            Assert.AreEqual(expected, CatchOdds.ShakesHeld(0.4f, roll));
    }
}
