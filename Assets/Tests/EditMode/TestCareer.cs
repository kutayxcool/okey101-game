using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestCareer
    {
        static CareerState With(long money, int day = 0)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            return c;
        }

        [Test]
        public void StartsMondayMorningWithThousandAndFullDebt()
        {
            var c = new CareerState();
            Assert.AreEqual("Pazartesi", c.DayName);
            Assert.AreEqual("08:00", c.Clock);
            Assert.AreEqual(1000, c.Money);
            Assert.AreEqual(25000, c.Owed);
            Assert.AreEqual(1, c.Week);
            Assert.AreEqual(7, c.DaysLeft);
        }

        [Test]
        public void EveryMorningBringsThousandAndIdleWeekLoses()
        {
            var c = new CareerState();
            for (int i = 1; i <= 6; i++)
            {
                var m = c.Morning();
                Assert.AreEqual(1000, m.Allowance);
                Assert.IsFalse(m.DebtDay);
                Assert.AreEqual(1000 + i * 1000, c.Money);
            }
            Assert.AreEqual("Pazar", c.DayName);
            Assert.AreEqual(1, c.DaysLeft);
            var last = c.Morning(); // hiç oynamadan pazartesi: 8.000 yetmez
            Assert.IsTrue(last.DebtDay);
            Assert.AreEqual(CareerPhase.Lost, last.Phase);
            Assert.AreEqual(17000, last.Missing);
            Assert.AreEqual(CareerPhase.Lost, c.Phase);
        }

        [Test]
        public void MondayAllowanceCountsTowardsTheDebt()
        {
            var c = With(24000, 6);
            var m = c.Morning();
            Assert.AreEqual(CareerPhase.Playing, m.Phase);
            Assert.AreEqual(25000, m.Paid);
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(25000, c.Owed, "Yeni haftanın borcu");
            Assert.AreEqual(2, c.Week);

            Assert.AreEqual(CareerPhase.Lost, With(23999, 6).Morning().Phase);
        }

        [Test]
        public void EarlyPaymentIsKeptAndNeverExceedsDebtOrPocket()
        {
            var c = With(10000);
            Assert.AreEqual(4000, c.Pay(4000));
            Assert.AreEqual(21000, c.Owed);
            Assert.AreEqual(6000, c.Pay(50000));
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(15000, c.Owed);
            c.Data.money = 90000;
            Assert.AreEqual(15000, c.Pay(90000));
            Assert.AreEqual(75000, c.Money);
            c.Data.day = 6;
            var m = c.Morning();
            Assert.AreEqual(0, m.Paid);
            Assert.AreEqual(76000, c.Money);
            Assert.AreEqual(1, c.Data.paidWeeks);
        }

        [Test]
        public void FourPaidWeeksWinTheCareer()
        {
            var c = With(200000);
            for (int d = 0; d < 28; d++)
            {
                Assert.AreEqual(CareerPhase.Playing, c.Phase, $"gün {d}");
                c.Morning();
            }
            Assert.AreEqual(CareerPhase.Won, c.Phase);
            Assert.AreEqual(4, c.Data.paidWeeks);
            Assert.AreEqual(200000 + 28000 - 100000, c.Money);
            long before = c.Money;
            c.Morning();
            Assert.AreEqual(before, c.Money, "Biten kariyerde gün dönmez");
        }

        [Test]
        public void SittingTakesStakeAndTimeThenWinPaysNet()
        {
            var c = With(2000);
            Assert.IsTrue(c.Sit(RoomRules.Barbut, 500));
            Assert.AreEqual(1500, c.Money);
            Assert.AreEqual("08:15", c.Clock);
            Assert.IsFalse(c.Sit(RoomRules.Barbut, 500), "Aynı anda iki masa olmaz");
            c.Finish(1500); // 4 kişilik pot: net üç bahis
            Assert.AreEqual(3500, c.Money);
            Assert.AreEqual(1, c.Data.wins);
            c.Finish(1500);
            Assert.AreEqual(3500, c.Money, "Sonuç bir kez işlenir");
        }

        [Test]
        public void LossMarsAndForfeitNeverGoBelowZero()
        {
            var c = With(1200);
            c.Sit(RoomRules.Tavla, 700);
            c.Finish(-1200); // mars: kalan 500 de gitti
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(1200, c.Data.lost);

            c = With(1000);
            c.Sit(RoomRules.Okey, 600);
            c.Forfeit();
            Assert.AreEqual(400, c.Money);
            Assert.IsFalse(c.Seated);

            c = With(1000);
            c.Sit(RoomRules.Okey, 600);
            c.Refund(RoomRules.Okey);
            Assert.AreEqual(1000, c.Money);
            Assert.AreEqual("08:00", c.Clock);
        }

        [Test]
        public void TableIsRefusedWhenPoorClosedOrOver()
        {
            Assert.IsFalse(With(499).CanPlay(RoomRules.Pisti, 500, out _));
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Pisti, 499, out _));
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Pisti, 5001, out _));
            Assert.IsFalse(With(5000).CanPlay(RoomRules.Poker, 500, out _), "Kıraathanede poker masası yok");
            Assert.IsTrue(With(5000).CanPlay(RoomRules.Pisti, 5000, out _));
            var late = With(5000);
            late.Data.minute = CareerState.CloseMinute;
            Assert.IsFalse(late.CanPlay(RoomRules.Pisti, 500, out var why));
            StringAssert.Contains("kapanıyor", why);
        }

        [Test]
        public void ClockWrapsAfterMidnightAndStayingAwakeReachesMorning()
        {
            var c = new CareerState();
            c.Data.minute = 25 * 60 + 5;
            Assert.AreEqual("01:05", c.Clock);
            Assert.IsFalse(c.Pass(60));
            Assert.IsTrue(c.Pass(10000));
            c.Morning();
            Assert.AreEqual("08:00", c.Clock);
            Assert.AreEqual("Salı", c.DayName);
        }

        [Test]
        public void UnfinishedTableIsLostOnReloadAndRulesFitTheTeahouse()
        {
            var c = With(3000);
            c.Sit(RoomRules.Okey, 1000);
            var loaded = new CareerState(c.Data); // uygulama masadayken kapandı
            Assert.IsTrue(loaded.Seated);
            loaded.Forfeit();
            Assert.AreEqual(2000, loaded.Money);

            foreach (int game in new[] { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.BuyukZar, RoomRules.Barbut, RoomRules.Tavla })
            {
                Assert.Greater(CareerState.Duration(game), 0);
                var r = CareerState.RulesFor(game, 750);
                Assert.AreEqual(game, r.Game);
                Assert.AreEqual(750, r.Stake);
            }
        }
    }
}
