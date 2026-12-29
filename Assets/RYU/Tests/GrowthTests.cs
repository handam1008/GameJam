using NUnit.Framework;

namespace TinyWorld
{
    public class GrowthTests
    {
        [TestCase(20, 1, 20)]
        [TestCase(30, 2, 0)]
        [TestCase(50, 2, 20)]
        [TestCase(75, 3, 5)]
        public void Gain_LevelsUpAndKeepsRest(int exp, int level, int rest)
        {
            var growth = new Growth();

            int levels = growth.Gain(exp);

            Assert.AreEqual(level, growth.Level);
            Assert.AreEqual(level - 1, levels);
            Assert.AreEqual(rest, growth.Exp);
        }

        [TestCase(6, 3, 0f)]
        [TestCase(6, 6, 0f)]
        [TestCase(6, 14, 1.2f)]
        [TestCase(6, 90, 1.5f)]
        public void Bonus_GrowsWithStrongerFoesUpToALimit(int own, int foe, float bonus)
        {
            Assert.AreEqual(bonus, Growth.Bonus(own, foe), 0.001f);
        }
    }
}
