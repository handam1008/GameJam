using NUnit.Framework;

namespace TinyWorld
{
    public class CatchOddsTests
    {
        [TestCase(1f, false, 0.1f)]
        [TestCase(0.5f, false, 0.5f)]
        [TestCase(0f, false, 0.9f)]
        [TestCase(1f, true, 0.05f)]
        [TestCase(0.5f, true, 0.25f)]
        public void Chance_RisesAsHpFalls(float hpRatio, bool guardian, float expected) =>
            Assert.AreEqual(expected, CatchOdds.Chance(hpRatio, guardian), 0.001f);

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
