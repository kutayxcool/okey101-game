using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestHile
    {
        [Test]
        public void CheatAddsMoneyAndFame()
        {
            var c = new CareerState();
            long money = c.Money;
            c.Cheat(1000000, 0);
            Assert.That((c.Money, c.Fame), Is.EqualTo((money + 1000000, 0)));
            c.Cheat(0, 1500);
            Assert.That(c.Title, Is.EqualTo(CareerState.Titles.Length - 1));
            Assert.That(c.Data.cheated, Is.True);
            Assert.That(c.Phone.lines[0].what, Is.EqualTo("Hile"), "banka dökümünde görünür");
            Assert.That(c.Phone.lines[0].amount, Is.EqualTo(1000000));
        }

        [Test]
        public void CheatHasACeiling()
        {
            var c = new CareerState();
            for (int i = 0; i < 300; i++) c.Cheat(10000000, 1500);
            Assert.That(c.Money, Is.EqualTo(CareerState.MostMoney));
            Assert.That(c.Fame, Is.EqualTo(CareerState.MostFame));
            // Zaten daha zengin olandan para eksilmez.
            c.Data.money = CareerState.MostMoney + 5;
            c.Cheat(10000, 0);
            Assert.That(c.Money, Is.EqualTo(CareerState.MostMoney + 5));
        }

        [Test]
        public void CheatedCareerLeavesTheBestScoreAlone()
        {
            foreach (bool cheat in new[] { false, true })
            {
                var c = new CareerState();
                if (cheat) c.Cheat(1000000, 0);
                else c.Data.money = 1000000;
                for (int week = 0; week < CareerState.Weeks; week++)
                    for (int d = 0; d < 7; d++) c.Morning();
                Assert.That(c.Phase, Is.EqualTo(CareerPhase.Won));
                Assert.That(c.Data.bestScore > 0, Is.EqualTo(!cheat));
            }
        }

        [Test]
        public void EmptyCheatChangesNothing()
        {
            var c = new CareerState();
            c.Cheat(0, 0);
            c.Cheat(-5, 10);
            Assert.That(c.Data.cheated, Is.False);
            Assert.That(c.Fame, Is.Zero);
        }
    }
}
