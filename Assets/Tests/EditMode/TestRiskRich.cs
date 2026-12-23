using System;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;

namespace Okey.Tests
{
    public class TestRiskRich
    {
        static CareerState Inside(long money, long chips = 0)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.place = (int)CareerPlace.RiskRich;
            c.Data.minute = 21 * 60;
            c.Data.chips = chips;
            return c;
        }

        [Test]
        public void DoorAsksForSuitMoneyOnceAndHours()
        {
            var c = Inside(120000);
            Assert.IsFalse(c.CanEnterCasino(out var why));
            StringAssert.Contains("Takım", why);
            Assert.IsTrue(c.RentSuit());
            Assert.AreEqual(118000, c.Money);
            Assert.IsFalse(c.RentSuit(), "aynı gece iki kez kiralanmaz");
            Assert.IsTrue(c.EnterCasino());
            c.Data.money = 5000;
            Assert.IsTrue(c.CanEnterCasino(out _), "100.000 yalnızca ilk girişte aranır");
            c.Data.minute = 19 * 60;
            Assert.IsFalse(c.CanEnterCasino(out why));
            StringAssert.Contains("20:00", why);
            c.Morning();
            Assert.IsFalse(c.WearsSuit, "kiralık takım sabah geri gider");
            c.Data.goods.Add(CareerGoods.Suit);
            Assert.IsTrue(c.WearsSuit);
        }

        [Test]
        public void OnlyChipsAreGambledInside()
        {
            var c = Inside(50000);
            Assert.IsFalse(c.PayMachine(1000), "fişsiz oynanmaz");
            Assert.AreEqual(20000, c.BuyChips(20000));
            Assert.AreEqual(30000, c.Money);
            Assert.IsTrue(c.PayMachine(1000));
            c.CollectMachine(1000, 400000); // sent
            Assert.AreEqual(23000, c.Chips);
            Assert.AreEqual(30000, c.Money);
            Assert.AreEqual(3000, c.RiskNight);
            Assert.IsTrue(c.Join(RoomRules.Roulette, CareerVenue.RiskRich));
            c.Track(23000, 5000);
            c.Track(28000, 0);
            c.RoundOver(RoomRules.Roulette);
            c.LeaveCasino(out long net, out bool fled);
            Assert.AreEqual(5000, net);
            Assert.IsFalse(fled);
            Assert.AreEqual(8000, c.RiskNight);
            Assert.AreEqual(28000, c.CashChips(long.MaxValue));
            Assert.AreEqual(58000, c.Money);
            Assert.AreEqual(0, c.BuyChips(-5));
        }

        [Test]
        public void ChipsTurnToCashOnTheWayOut()
        {
            var c = Inside(1000, 40000);
            Assert.IsTrue(c.Ride(CareerPlace.Home));
            Assert.AreEqual(0, c.Chips);
            Assert.AreEqual(41000 - CareerState.BusFare, c.Money);
            c = Inside(1000, 40000);
            c.Morning();
            Assert.AreEqual(41000 + CareerState.DailyMoney, c.Money);
        }

        [Test]
        public void BigWinBringsTreatThenInvitation()
        {
            var c = Inside(0, 100000);
            Assert.IsFalse(c.CanEnterVip);
            c.PayMachine(10000);
            c.CollectMachine(10000, 4000000); // sent
            Assert.AreEqual(1, c.NextTreat());
            Assert.AreEqual(0, c.NextTreat());
            Assert.AreEqual(CareerState.TreatFame, c.Fame);
            c.PayMachine(10000);
            c.CollectMachine(10000, 5000000); // sent
            Assert.AreEqual(2, c.NextTreat());
            Assert.IsTrue(c.CanEnterVip);
            Assert.AreEqual(0, c.NextTreat());
            c.Morning();
            Assert.IsTrue(c.CanEnterVip, "davet kalıcıdır");
            Assert.AreEqual(0, c.RiskNight);
        }

        [Test]
        public void JackpotGrowsAndResets()
        {
            var c = Inside(0, 100000);
            int start = c.JackpotNow;
            Assert.GreaterOrEqual(start, Jackpot.Seed);
            c.PlayJackpot(10000, false);
            Assert.AreEqual(start + 500, c.JackpotNow);
            c.Data.minute += 10;
            Assert.AreEqual(start + 500 + 9000, c.JackpotNow);
            int pot = c.PlayJackpot(10000, true);
            Assert.AreEqual(start + 10000, pot);
            Assert.AreEqual(Jackpot.Seed, c.JackpotNow);
        }

        [Test]
        public void EveryCasinoTableKeepsItsVenueMinimum()
        {
            var c = Inside(0, 100000);
            foreach (var venue in new[] { CareerVenue.Cellar, CareerVenue.RiskRich, CareerVenue.RiskVip })
                foreach (int game in new[] { RoomRules.Blackjack, RoomRules.Roulette, RoomRules.Poker })
                {
                    var rules = c.CasinoRules(game, venue);
                    Assert.AreEqual(c.MinStakeAt(venue), rules.CasinoLimit, venue + " " + game);
                    if (game == RoomRules.Poker) Assert.AreEqual(c.CasinoMinimum(game, venue), new PokerGame(new Random(1), false, Math.Max(20, rules.CasinoLimit / 5)).MinBuyIn);
                }
        }

        [Test]
        public void CardTableSessionCountsFameWithinTheDailyLimit()
        {
            var c = Inside(0, 100000);
            c.SitAtTable();
            Assert.AreEqual(0, c.LeaveTable(out _), "oynamadan kalkan sayılmaz");
            Assert.AreEqual(0, c.Data.games);
            for (int i = 0; i < 4; i++)
            {
                c.SitAtTable();
                c.PayMachine(10000, 2);
                c.CollectMachine(10000, 2000000); // sent
                int fame = c.LeaveTable(out long net);
                Assert.AreEqual(10000, net);
                Assert.AreEqual(i < CareerState.PaidSessions, fame > 0, "oturum " + i);
            }
            Assert.AreEqual(4, c.Data.wins);
        }
    }
}
