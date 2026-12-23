using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;

namespace Okey.Tests
{
    public class TestCareerCasino
    {
        // Alt katta, akşam 21:00, verilen parayla.
        static CareerState Down(long money, int fame = 300)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.fame = fame;
            c.Data.place = (int)CareerPlace.Beylerbeyi;
            c.Data.minute = 21 * 60;
            c.EnterCellar(new Random(1));
            return c;
        }

        [Test]
        public void CasinoTableNeedsHoursAndMoney()
        {
            var c = Down(3999);
            Assert.IsTrue(c.CanJoin(RoomRules.Blackjack, CareerVenue.Cellar, out _));
            Assert.IsFalse(c.CanJoin(RoomRules.Poker, CareerVenue.Cellar, out _), "Pokere 4.000 gerekir");
            Assert.IsFalse(c.CanJoin(RoomRules.Okey, CareerVenue.Cellar, out _));
            Assert.IsFalse(c.CanJoin(RoomRules.Roulette, CareerVenue.Beylerbeyi, out _), "Üst katta rulet yok");
            c.Data.money = 999;
            Assert.IsFalse(c.CanJoin(RoomRules.Roulette, CareerVenue.Cellar, out _));
            c.Data.money = 5000;
            c.Data.minute = 17 * 60;
            Assert.IsFalse(c.CanJoin(RoomRules.Roulette, CareerVenue.Cellar, out var why));
            StringAssert.Contains("18:00", why);
        }

        [Test]
        public void PokerMinimumMatchesTheTable()
        {
            var c = Down(50000);
            var rules = c.CasinoRules(RoomRules.Poker, CareerVenue.Cellar);
            var table = new PokerGame(new Random(1), rules.PokerTournament, Math.Max(20, rules.CasinoLimit / 5));
            Assert.AreEqual(c.CasinoMinimum(RoomRules.Poker, CareerVenue.Cellar), table.MinBuyIn);
            Assert.AreEqual(1000, c.CasinoRules(RoomRules.Blackjack, CareerVenue.Cellar).CasinoLimit);
            Assert.IsTrue(rules.IsCasino);
        }

        [Test]
        public void SessionTracksMoneyTimeAndFame()
        {
            var c = Down(10000);
            int fame = c.Fame;
            Assert.IsTrue(c.Join(RoomRules.Blackjack, CareerVenue.Cellar));
            Assert.IsFalse(c.CanJoin(RoomRules.Blackjack, CareerVenue.Cellar, out _), "İki masaya oturulmaz");
            Assert.IsFalse(c.Seated);
            c.Track(10000, 5000);
            Assert.AreEqual(5000, c.Money, "Bahisteki para cepte görünmez");
            Assert.IsTrue(c.Seated);
            c.Track(15000, 0);
            c.RoundOver(RoomRules.Blackjack);
            Assert.AreEqual(15000, c.Money);
            Assert.AreEqual("21:03", c.Clock);
            Assert.AreEqual(5000, c.SessionNet);
            int gain = c.LeaveCasino(out long net, out bool fled);
            Assert.IsFalse(fled);
            Assert.AreEqual(5000, net);
            Assert.AreEqual(CareerState.FameFor(5000), gain);
            Assert.AreEqual(fame + gain, c.Fame);
            Assert.AreEqual(1, c.Data.games);
            Assert.AreEqual(1, c.Data.wins);
            Assert.IsFalse(c.AtCasino);
        }

        [Test]
        public void OnlyThreeSessionsADayBringFame()
        {
            var c = Down(10000);
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(c.Join(RoomRules.Roulette, CareerVenue.Cellar));
                c.Track(c.Money, 1000);
                c.Track(c.Money + c.Data.pendingStake + 1000, 0);
                c.RoundOver(RoomRules.Roulette);
                int gain = c.LeaveCasino(out _, out _);
                Assert.AreEqual(i < CareerState.PaidSessions, gain > 0, "Oturum " + i);
            }
            c.Morning();
            Assert.AreEqual(0, c.Data.casinoToday);
        }

        [Test]
        public void LeavingWithAnOpenBetIsRunningAway()
        {
            var c = Down(10000);
            c.Join(RoomRules.Poker, CareerVenue.Cellar);
            c.Track(10000, 3000);
            int fame = c.Fame;
            Assert.AreEqual(0, c.LeaveCasino(out long net, out bool fled));
            Assert.IsTrue(fled);
            Assert.AreEqual(-3000, net);
            Assert.AreEqual(7000, c.Money);
            Assert.AreEqual(fame - CareerState.FleePenalty, c.Fame);
            // El arasında kalkmak kaçmak değildir.
            c.Join(RoomRules.Poker, CareerVenue.Cellar);
            fame = c.Fame;
            c.LeaveCasino(out net, out fled);
            Assert.IsFalse(fled);
            Assert.AreEqual(0, net);
            Assert.AreEqual(fame, c.Fame);
        }

        [Test]
        public void ClosingTheGameMidHandForfeitsTheBet()
        {
            var c = Down(10000);
            c.Join(RoomRules.Blackjack, CareerVenue.Cellar);
            c.Track(10000, 4000);
            var loaded = new CareerState(c.Data); // uygulama kapandı, kayıt yeniden açıldı
            Assert.IsTrue(loaded.Seated);
            loaded.Forfeit();
            Assert.AreEqual(6000, loaded.Money);
            Assert.IsFalse(loaded.AtCasino);
        }

        [Test]
        public void MachineTakesTheBetAndAMinute()
        {
            var c = Down(3000);
            Assert.IsTrue(c.PayMachine(1000));
            Assert.AreEqual(2000, c.Money);
            Assert.AreEqual("21:01", c.Clock);
            c.CollectMachine(1000, 500000); // sent
            Assert.AreEqual(7000, c.Money);
            Assert.AreEqual(4000, c.Data.won);
            Assert.IsFalse(c.PayMachine(7001));
            c.Join(RoomRules.Blackjack, CareerVenue.Cellar);
            Assert.IsFalse(c.PayMachine(1000), "Masadayken makine oynanmaz");
        }

        // ---------- Tefeci ----------

        [Test]
        public void LoanGrowsAndIsCollectedAtTheDoor()
        {
            var c = Down(0);
            Assert.IsFalse(c.Borrow(c.LoanCap + 1));
            Assert.IsTrue(c.Borrow(8000));
            Assert.AreEqual(8000, c.Money);
            Assert.AreEqual(10000, c.Loan, "Yüzde 25 faiz");
            Assert.IsFalse(c.Borrow(1000), "Biri kapanmadan ikincisi yok");
            Assert.AreEqual(-1, c.Morning().LoanPaid);
            Assert.AreEqual(-1, c.Morning().LoanPaid);
            Assert.AreEqual(1, c.LoanDaysLeft);
            c.Data.money = 3000;
            var m = c.Morning(); // üçüncü sabah: 4.000 var, 10.000 isterler
            Assert.AreEqual(4000, m.LoanPaid);
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(7500, c.Loan, "Kalan 6.000'e yeniden faiz");
            c.Data.money = 20000;
            Assert.AreEqual(7500, c.Morning().LoanPaid, "Ertesi sabah yine gelirler");
            Assert.AreEqual(0, c.Loan);
            Assert.AreEqual(-1, c.Morning().LoanPaid);
        }

        [Test]
        public void LoanCanBeRepaidEarlyAndWeeklyDebtComesFirst()
        {
            var c = Down(20000);
            c.Borrow(4000);
            Assert.AreEqual(5000, c.RepayLoan(9999));
            Assert.AreEqual(19000, c.Money);

            c = Down(25000);
            c.Data.day = 4;
            c.Borrow(4000); // 7. gün, pazartesi
            c.Morning(); c.Morning();
            c.Data.money = 25500;
            var m = c.Morning(); // 26.500: borç 25.000, tefeciye 1.500 kalır
            Assert.AreEqual(CareerPhase.Playing, m.Phase);
            Assert.AreEqual(25000, m.Paid);
            Assert.AreEqual(1500, m.LoanPaid);
            Assert.AreEqual(CareerState.WithInterest(3500), c.Loan);
        }

        // ---------- Baskın ----------

        [Test]
        public void FirstNightIsSafeAndRaidsComeAboutOneNightInFour()
        {
            int raids = 0;
            var luck = new Random(7);
            for (int i = 0; i < 400; i++)
            {
                var c = Down(10000);
                Assert.AreEqual(0, c.Data.raidMinute, "İlk gece baskın olmaz");
                c.Data.day++;
                c.EnterCellar(luck);
                int planned = c.Data.raidMinute;
                c.EnterCellar(luck);
                Assert.AreEqual(planned, c.Data.raidMinute, "Çıkıp girmek geceyi değiştirmez");
                if (planned == 0) continue;
                raids++;
                Assert.Greater(planned, c.Data.minute);
                Assert.Less(planned, CareerState.ClosingAt(CareerVenue.Cellar));
                Assert.IsFalse(c.RaidDue);
                c.Data.minute = planned;
                Assert.IsTrue(c.RaidDue);
            }
            Assert.That(raids, Is.InRange(70, 130));
        }

        [Test]
        public void RaidFinesAndSealsTheCellarForTheNight()
        {
            var c = Down(20000);
            int fame = c.Fame;
            Assert.AreEqual(6000, c.RaidOver(true));
            Assert.AreEqual(14000, c.Money);
            Assert.AreEqual(fame, c.Fame, "Baskın ünü düşürmez");
            Assert.IsFalse(c.IsOpen(CareerVenue.Cellar));
            StringAssert.Contains("mühür", c.ClosedReason(CareerVenue.Cellar));
            c.Morning();
            c.Data.minute = 21 * 60;
            Assert.IsTrue(c.IsOpen(CareerVenue.Cellar));

            c = Down(1000000);
            Assert.AreEqual(CareerState.RaidFineCap, c.RaidOver(true));
            c = Down(20000);
            Assert.AreEqual(0, c.RaidOver(false));
            Assert.AreEqual(20000, c.Money);
        }
    }

    public class TestReelGame
    {
        /// <summary>Makineler bir dolardan başlar; bir dolarlık bahsin sentleri cepte birikip dolara tamamlanır.</summary>
        [Test]
        public void OneDollarMachineKeepsTheCents()
        {
            Assert.AreEqual(1, CareerState.MachineBets[0]);
            var g = ReelGame.Fruit;
            var r = new Random(9);
            var c = new CareerState();
            c.Data.money = 3000;
            long expected = 300000;
            int part = 0;
            for (int i = 0; i < 2000; i++)
            {
                var stops = g.Spin(r);
                int cents = g.Score(stops, 100);
                Assert.AreEqual(g.Score(stops, 100000), cents * 1000L, "pay bahisten bağımsızdır");
                c.Data.minute = 12 * 60;
                Assert.IsTrue(c.PayMachine(1));
                c.CollectMachine(1, cents);
                expected += cents - 100;
                Assert.AreEqual(expected, c.Money * 100 + c.Data.coins);
                Assert.That(c.Data.coins, Is.InRange(0, 99));
                if (cents % 100 != 0) part++;
            }
            Assert.Greater(part, 50, "küsuratlı ödemeler de denendi");
        }

        static readonly ReelGame[] Games = { ReelGame.Lever, ReelGame.Fruit };

        [Test]
        public void MachinesReturnNinetyFivePercent()
        {
            foreach (var g in Games)
            {
                Assert.That(g.ReturnRate(), Is.InRange(.945, .955), g.Name);
                Assert.That(g.HitRate(), Is.InRange(.2, .3), g.Name);
            }
        }

        [Test]
        public void LongRunMatchesTheCount()
        {
            var r = new Random(42);
            foreach (var g in Games)
            {
                double paid = 0;
                const int n = 400000;
                for (int i = 0; i < n; i++) paid += g.Score(g.Spin(r), 1000);
                Assert.That(paid / n / 1000, Is.InRange(.90, 1.0), g.Name);
            }
        }

        [Test]
        public void EveryBetSplitsEvenlyOverTheLines()
        {
            foreach (var g in Games)
                foreach (int bet in CareerState.MachineBets) Assert.AreEqual(0, bet * 100 % g.Lines.Length, g.Name + " " + bet);
            foreach (int bet in CareerState.MachineBets) Assert.AreEqual(0, bet * 100 % VideoSlot.Lines.Length, "video slot " + bet);
        }

        [Test]
        public void PaysTheRightCombinations()
        {
            var g = ReelGame.Lever;
            Assert.AreEqual(200, g.Pays(Reel.Yedi, Reel.Yedi, Reel.Yedi, out int n));
            Assert.AreEqual(3, n);
            Assert.AreEqual(5, g.Pays(Reel.Bar, Reel.UcBar, Reel.IkiBar, out _), "Karışık bar");
            Assert.AreEqual(5, g.Pays(Reel.Kiraz, Reel.Kiraz, Reel.Bos, out n));
            Assert.AreEqual(2, n);
            Assert.AreEqual(2, g.Pays(Reel.Kiraz, Reel.Bos, Reel.Kiraz, out n));
            Assert.AreEqual(1, n);
            Assert.AreEqual(0, g.Pays(Reel.Bos, Reel.Bos, Reel.Bos, out _));
            Assert.AreEqual(0, g.Pays(Reel.Yedi, Reel.Yedi, Reel.Can, out _));
        }

        [Test]
        public void WinningLinesAddUpAndMatchWhatIsShown()
        {
            var g = ReelGame.Fruit;
            var r = new Random(3);
            var wins = new List<ReelWin>();
            int seen = 0;
            for (int i = 0; i < 3000; i++)
            {
                var stops = g.Spin(r);
                int total = g.Score(stops, 5000, wins);
                Assert.AreEqual(total, wins.Sum(w => w.Amount));
                foreach (var w in wins)
                {
                    var first = g.At(0, stops[0], g.Lines[w.Line][0]);
                    for (int k = 1; k < w.Count; k++) Assert.AreEqual(first, g.At(k, stops[k], g.Lines[w.Line][k]));
                    seen++;
                }
            }
            Assert.Greater(seen, 500);
        }

        [Test]
        public void NeighboursOnTheStripDiffer()
        {
            foreach (var g in Games)
                foreach (var strip in g.Strips)
                    for (int i = 0; i < strip.Length; i++) Assert.AreNotEqual(strip[i], strip[(i + 1) % strip.Length], g.Name);
        }
    }
}
