using NUnit.Framework;

namespace TinyWorld.Tests
{
    public class WildPowerTests
    {
        [TestCase(37, 17, true)]
        [TestCase(36, 17, false)]
        [TestCase(5, 30, false)]
        public void FarStrongerFoes_KeepTheirWounds(int level, int player, bool expected) =>
            Assert.AreEqual(expected, WildPower.KeepsWounds(level, player));

        [Test]
        public void Wilds_GetTougherWithLevelAndRank()
        {
            Assert.Greater(WildPower.Hp(Rank.Normal, 25), WildPower.Hp(Rank.Normal, 1));
            Assert.Greater(WildPower.Attack(Rank.Normal, 25), WildPower.Attack(Rank.Normal, 1));
            Assert.Greater(WildPower.Hp(Rank.Alpha, 20), WildPower.Hp(Rank.Normal, 20));
            Assert.Greater(WildPower.Hp(Rank.Guardian, 20), WildPower.Hp(Rank.Alpha, 20));
        }

        // 채집가의 때리기만으로 레벨 30 야생(체력 90, 공격 12)을 잡는 시간과 쓰러지는 시간을 견준다.
        [Test]
        public void Level17_CannotTradeBlowsWithLevel30()
        {
            float swing = (14f + 2f * 16) * 1.3f * CreatureInstance.Edge(17, 30) / 0.45f;
            float hp = 90f * CreatureInstance.Power(30) * WildPower.Hp(Rank.Normal, 30);
            float bite = 12f * CreatureInstance.Power(30) * WildPower.Attack(Rank.Normal, 30) * CreatureInstance.Edge(30, 17) / 1.3f;
            Assert.Greater(hp / swing, (120f + 10f * 16) / bite);
        }
    }
}
