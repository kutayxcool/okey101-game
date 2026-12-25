using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;

namespace Okey.Tests
{
    // Kariyer defteri: başarımlar, yetenek ağacı ve borsa.
    public class TestCareerBook
    {
        static CareerState With(long money, params Skill[] skills)
        {
            var c = new CareerState();
            c.Data.money = money;
            foreach (var k in skills) c.Data.skills |= 1 << (int)k;
            return c;
        }

        // ---------- Başarımlar ----------

        [Test]
        public void SixtyBadgesInSixGroupsWithDistinctNames()
        {
            Assert.AreEqual(60, CareerBadges.All.Length);
            Assert.AreEqual(60, CareerBadges.All.Select(b => b.Name).Distinct().Count());
            for (int i = 0; i < 60; i++)
            {
                Assert.AreEqual(i / CareerBadges.PerGroup, CareerBadges.All[i].Group, CareerBadges.All[i].Name);
                Assert.Greater(CareerBadges.All[i].Goal, 0);
                StringAssert.DoesNotEndWith(".", CareerBadges.All[i].Note);
            }
            for (int g = 0; g < CareerBadges.Groups.Length; g++)
                for (int t = 0; t < 3; t++)
                    Assert.IsTrue(CareerBadges.All.Any(b => b.Group == g && b.Tier == t), $"{CareerBadges.Groups[g]} dalında {CareerBadges.Tiers[t]} yok");
        }

        [Test]
        public void NewCareerStartsWithNoBadgeAndZeroSteps()
        {
            var c = new CareerState();
            Assert.IsEmpty(c.NewBadges());
            for (int i = 0; i < CareerBadges.All.Length; i++) Assert.That(c.BadgeStep(i), Is.Zero.Or.LessThan(CareerBadges.All[i].Goal), CareerBadges.All[i].Name);
        }

        [Test]
        public void FirstWinGivesItsBadgeOnceWithFame()
        {
            var c = With(5000);
            Assert.IsTrue(c.Sit(RoomRules.Tavla, 500));
            c.Finish(500);
            int fame = c.Fame;
            var won = c.NewBadges();
            CollectionAssert.AreEqual(new[] { 0 }, won);
            Assert.AreEqual(fame + CareerBadges.TierFame[0], c.Fame);
            Assert.IsEmpty(c.NewBadges(), "aynı başarım ikinci kez verilmez");
            Assert.AreEqual(1, c.WinsAt(RoomRules.Tavla));
            Assert.AreEqual(1, c.BadgeStep(6), "tavlada bir galibiyet sayıldı");
        }

        [Test]
        public void BadgeStaysAfterMoneyIsGone()
        {
            var c = With(10000);
            c.NewBadges();
            Assert.IsTrue(c.HasBadge(10));
            c.Data.money = 0;
            Assert.IsTrue(c.HasBadge(10));
            Assert.AreEqual(CareerBadges.All[10].Goal, c.BadgeStep(10));
        }

        [Test]
        public void ComebackNeedsToFallFirst()
        {
            var c = With(20000);
            Assert.IsFalse(c.NewBadges().Contains(18));
            c.Data.money = 40;
            c.NewBadges();
            c.Data.money = 9999;
            Assert.IsFalse(c.NewBadges().Contains(18));
            c.Data.money = 10000;
            Assert.IsTrue(c.NewBadges().Contains(18));
        }

        [Test]
        public void EarlyPaymentCountsOnlyWhenPaidByHand()
        {
            var c = With(60000);
            for (int i = 0; i < 7; i++) c.Morning();
            Assert.AreEqual(1, c.Data.paidWeeks);
            Assert.AreEqual(0, c.Done(Deed.EarlyPays), "kapıda alınan borç erken sayılmaz");
            c.Pay(CareerState.WeeklyDebt);
            Assert.AreEqual(1, c.Done(Deed.EarlyPays));
            c.Data.owed = 100;
            c.Data.day = 12; // cumartesi, iki gün kaldı
            c.Pay(100);
            Assert.AreEqual(1, c.Done(Deed.EarlyPays));
        }

        [Test]
        public void DebtsRaidsRidesAndMachinesAreCounted()
        {
            var c = With(50000);
            c.Data.fame = 300;
            c.Data.place = (int)CareerPlace.Beylerbeyi;
            Assert.IsTrue(c.Borrow(4000));
            c.RepayLoan(100000);
            Assert.AreEqual(1, c.Done(Deed.DebtsCleared));
            c.RepayLoan(100000);
            Assert.AreEqual(1, c.Done(Deed.DebtsCleared), "olmayan borç bir daha bitmez");
            Assert.IsTrue(c.TakeCredit(1000));
            c.PayCredit(100000);
            Assert.AreEqual(2, c.Done(Deed.DebtsCleared));
            c.RaidOver(false);
            Assert.AreEqual(1, c.Done(Deed.RaidsEscaped));
            c.PayMachine(100);
            c.CollectMachine(100, 620000);
            Assert.AreEqual(6200, c.Done(Deed.MachineWin));
            Assert.IsTrue(c.Ride(CareerPlace.Home));
            Assert.AreEqual(1, c.Done(Deed.Rides));
            var won = c.NewBadges();
            CollectionAssert.IsSubsetOf(new[] { 19, 50, 55 }, won);
        }

        [Test]
        public void OldSaveWithoutBookFieldsOpens()
        {
            var c = new CareerState(new CareerData { badges = null, deeds = null, gameWins = null, market = null, fame = 700 });
            Assert.AreEqual(3, c.Data.topTitle, "eski kaydın unvanı sayılır");
            Assert.AreEqual(6, c.SkillPoints);
            Assert.AreEqual(CareerState.Shares.Length, c.Market.shares.Count);
            Assert.IsNotEmpty(c.NewBadges());
            var d = new CareerState(new CareerData { badges = new List<int> { 3, 99, -1 }, deeds = new long[2], gameWins = new int[1] });
            CollectionAssert.AreEqual(new[] { 3 }, d.Data.badges);
            Assert.AreEqual(0, d.Done(Deed.RaidsCaught));
            Assert.AreEqual(0, d.WinsAt(RoomRules.Bilardo));
        }

        // ---------- Yetenekler ----------

        [Test]
        public void TreeHasFifteenSkillsAndTheWholeCareerCanBuyThem()
        {
            Assert.AreEqual(15, SkillTree.All.Length);
            Assert.AreEqual(15, Enum.GetValues(typeof(Skill)).Length);
            int cost = SkillTree.All.Sum(k => k.Cost);
            int most = (CareerState.Titles.Length - 1) * CareerState.PointsPerTitle + CareerState.Weeks + CareerBadges.All.Length / CareerState.BadgesPerPoint + CareerState.FinalePoints;
            Assert.AreEqual(cost, most, "bütün kariyer bütün ağaca tam yeter");
        }

        [Test]
        public void LearningNeedsPointsAndTheRowBelow()
        {
            var c = new CareerState();
            Assert.IsFalse(c.Learn(Skill.BluffReader), "puan yok");
            c.AddFame(300); // Usta: 4 puan
            Assert.AreEqual(4, c.SkillPoints);
            Assert.IsFalse(c.Learn(Skill.QuickHands), "önce alt sıra");
            Assert.IsFalse(c.CanLearn(Skill.MasterHand, out var why));
            StringAssert.Contains("Masa", why);
            Assert.IsTrue(c.Learn(Skill.CoolHead));
            Assert.IsFalse(c.Learn(Skill.CoolHead), "iki kez öğrenilmez");
            Assert.IsTrue(c.Learn(Skill.QuickHands));
            Assert.AreEqual(1, c.SkillPoints);
            Assert.IsFalse(c.Learn(Skill.MasterHand), "3 puan ister");
            c.AddFame(-1000);
            Assert.AreEqual(1, c.SkillPoints, "unvan düşse de kazanılan puan kalır");
            Assert.AreEqual(2, c.SkillCount);
        }

        [Test]
        public void TableSkillsChangeTimeFameStreakAndDice()
        {
            var c = With(10000, Skill.QuickHands, Skill.MasterHand, Skill.CoolHead, Skill.DiceFriend);
            float from = c.Data.minute;
            c.Sit(RoomRules.Okey, 1000);
            Assert.AreEqual(from + 90, c.Data.minute);
            c.Refund(RoomRules.Okey);
            Assert.AreEqual(from, c.Data.minute, "açılamayan masa süresini tam geri verir");
            c.Sit(RoomRules.Okey, 1000);
            Assert.AreEqual(CareerState.WinFame * 3 / 2, c.Finish(1000));
            c.Sit(RoomRules.Tavla, 1000); c.Finish(-1000);
            Assert.AreEqual(1, c.Data.streak, "günün ilk yenilgisi seriyi bozmaz");
            c.Sit(RoomRules.Tavla, 1000); c.Finish(-1000);
            Assert.AreEqual(0, c.Data.streak);
            c.Morning();
            c.Sit(RoomRules.Tavla, 100); c.Finish(100);
            c.Sit(RoomRules.Tavla, 100); c.Finish(-100);
            Assert.AreEqual(1, c.Data.streak, "ertesi gün hak yenilenir");
            Assert.AreEqual(CareerState.DicePerDay + CareerState.DiceExtra, c.DiceLeft);
            Assert.AreEqual(2 * With(0).StakeCap(RoomRules.BuyukZar), c.StakeCap(RoomRules.BuyukZar));
        }

        [Test]
        public void PocketSkillsChangePricesAndInterest()
        {
            var c = With(100000, Skill.Haggler, Skill.Thrifty, Skill.BankFriend);
            c.Data.fame = 700;
            int full = CareerGoods.All[CareerGoods.Bed].Price;
            Assert.IsTrue(c.Buy(CareerGoods.Bed, out _));
            Assert.AreEqual(100000 - (full - full / 10), c.Money);
            Assert.Greater(full - full / 10, CareerGoods.SeizeValue(CareerGoods.Bed), "alıp satarak para kazanılmaz");
            long money = c.Money;
            Assert.IsTrue(c.OrderPhone(1));
            Assert.AreEqual(money - 6750, c.Money);
            Assert.AreEqual(1.5, c.CreditCap / (double)WithFame(700).CreditCap, .001);
            Assert.IsTrue(c.TakeCredit(10000));
            Assert.AreEqual(10500, c.Credit);
            money = c.Money;
            Assert.AreEqual(CareerState.DailyMoney + CareerState.ThriftyMoney, c.Morning().Allowance);
            Assert.AreEqual(money + 1500, c.Money);
        }

        static CareerState WithFame(int fame) { var c = new CareerState(); c.Data.fame = fame; return c; }

        [Test]
        public void LifeSkillsChangeRoadsRaidsAndLoans()
        {
            var c = With(100000, Skill.Sleepless, Skill.Local, Skill.Nimble, Skill.GoBetween, Skill.Known);
            c.Data.fame = 300;
            float from = c.Data.minute;
            c.Pass(30);
            Assert.AreEqual(from + 20, c.Data.minute, .01f);
            c.Ride(CareerPlace.Beylerbeyi);
            Assert.AreEqual(100000, c.Money, "otobüs bedava");
            c.Data.minute = 25 * 60;
            Assert.AreEqual(CareerState.TaxiFare / 2, c.RideFare);
            Assert.IsTrue(c.Borrow(10000));
            Assert.AreEqual(11000, c.Loan);
            Assert.AreEqual(5, c.LoanDaysLeft);
            c.Data.money = 10000;
            Assert.AreEqual(1500, c.RaidOver(true));
            Assert.AreEqual((1500, 20), c.RewardOf(CareerQuest.Beat));
            int fame = c.Fame;
            c.Morning();
            Assert.AreEqual(fame + CareerState.KnownFame, c.Fame);
            Assert.AreEqual(CareerState.RegularFame * 3 / 2, c.MeetRegular(0, 500, true, false));
        }

        // ---------- Borsa ----------

        [Test]
        public void MarketOpensWithAMonthOfHistoryAndMovesOncePerDay()
        {
            var c = With(10000);
            Assert.AreEqual(8, CareerState.Shares.Length);
            var before = Enumerable.Range(0, 8).Select(c.PriceOf).ToArray();
            for (int i = 0; i < 8; i++)
            {
                Assert.AreEqual(CareerState.MarketDays, c.Market.shares[i].past.Count);
                Assert.Greater(c.PriceOf(i), 0);
            }
            c.Pass(300);
            CollectionAssert.AreEqual(before, Enumerable.Range(0, 8).Select(c.PriceOf).ToArray(), "gün içinde fiyat oynamaz");
            c.Morning();
            CollectionAssert.AreNotEqual(before, Enumerable.Range(0, 8).Select(c.PriceOf).ToArray());
            Assert.AreEqual(CareerState.MarketDays, c.Market.shares[0].past.Count);
            Assert.AreEqual(before[0], c.Market.shares[0].past[CareerState.MarketDays - 2]);
            Assert.AreEqual(c.Data.day, c.Market.day);
        }

        [Test]
        public void BuyingAndSellingMovesExactMoney()
        {
            var c = With(100000);
            const int share = 2;
            long cost = c.CostOf(share, 100), back = c.SaleOf(share, 100);
            Assert.Less(back, cost, "aynı gün al sat komisyonu yakar");
            Assert.IsTrue(c.BuyShare(share, 100, out _));
            Assert.AreEqual(100000 - cost, c.Money);
            Assert.AreEqual(100, c.Held(share));
            Assert.AreEqual(back - cost, c.OpenGain(share));
            Assert.AreEqual(back, c.MarketWorth);
            long half = c.SellShare(share, 40);
            Assert.AreEqual(60, c.Held(share));
            long rest = c.SellShare(share, 1000);
            Assert.AreEqual(0, c.Held(share));
            Assert.AreEqual(100000 - cost + half + rest, c.Money);
            Assert.AreEqual((half + rest - cost) * 100, c.Market.gained);
            Assert.AreEqual(0, c.SellShare(share, 5));
            Assert.AreEqual(0, c.Market.shares[share].spent);
            Assert.AreEqual(1, c.Done(Deed.ShareBuys));
            Assert.IsTrue(c.NewBadges().Contains(58));
        }

        [Test]
        public void MostSharesRespectsMoneyAndTheCap()
        {
            var c = With(100000000);
            for (int i = 0; i < CareerState.Shares.Length; i++)
            {
                int n = c.MostShares(i);
                Assert.IsFalse(c.BuyShare(i, n + 1, out var why), CareerState.Shares[i].Name);
                StringAssert.Contains("en çok", why);
                Assert.IsTrue(c.BuyShare(i, n, out _));
                Assert.LessOrEqual(c.SaleOf(i, n), CareerState.MostPerShare);
                Assert.AreEqual(0, c.MostShares(i));
            }
            var poor = With(777);
            for (int i = 0; i < CareerState.Shares.Length; i++)
            {
                int n = poor.MostShares(i);
                Assert.LessOrEqual(poor.CostOf(i, n), 777);
                Assert.Greater(poor.CostOf(i, n + 1), 777);
                Assert.IsFalse(poor.BuyShare(i, 0, out _));
            }
        }

        [Test]
        public void DebtSellsSharesBeforeTheBailiff()
        {
            var c = With(60000);
            c.Buy(CareerGoods.Bed, out _);
            c.Data.money = 40000;
            Assert.IsTrue(c.BuyShare(0, c.MostShares(0), out _));
            c.Data.money = 0;
            for (int i = 0; i < 6; i++) c.Morning();
            c.Data.money = 0;
            var m = c.Morning();
            Assert.AreEqual(CareerPhase.Playing, m.Phase);
            Assert.AreEqual(25000, m.Paid);
            Assert.IsEmpty(m.Seized, "yatak yerinde kaldı");
            Assert.IsTrue(c.Owns(CareerGoods.Bed));
            Assert.Greater(c.Held(0), 0, "yalnız gerektiği kadar bozduruldu");
            Assert.IsTrue(c.Phone.messages.Any(x => x.text.Contains("bozduruldu")));
        }

        [Test]
        public void PricesStayNearTheirBaseForYears()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                var c = new CareerState(new CareerData { market = new MarketData { seed = seed } });
                c.Data.phase = (int)CareerPhase.Free;
                for (int d = 0; d < 400; d++) c.Morning();
                for (int i = 0; i < CareerState.Shares.Length; i++)
                    Assert.That(c.PriceOf(i) / (double)CareerState.Shares[i].Base, Is.InRange(.35, 2.9), $"{CareerState.Shares[i].Name}, {seed}");
            }
        }

        // Haberi izleyen kazanır ama servet basmaz; haberi izlemeyen, komisyonla kaybeder.
        [TestCase(false, .60, .80)]
        [TestCase(true, .80, .96)]
        public void TipsAreMostlyRight(bool wolf, double least, double most)
        {
            int right = 0, all = 0;
            double gain = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var c = new CareerState(new CareerData { market = new MarketData { seed = seed }, skills = wolf ? 1 << (int)Skill.MarketWolf : 0 });
                c.Data.phase = (int)CareerPhase.Free;
                for (int d = 0; d < 300; d++)
                {
                    int tip = c.Market.tip;
                    bool up = c.Market.up;
                    Assert.IsNotEmpty(c.MarketTip);
                    double was = c.PriceOf(tip);
                    c.Morning();
                    double move = c.PriceOf(tip) / was - 1;
                    all++;
                    if (move > 0 == up) right++;
                    if (up) gain += move;
                }
            }
            Assert.That(right / (double)all, Is.InRange(least, most));
            double each = gain / (all / 2.0);
            Assert.That(each, Is.InRange(.004, .06), "haberli hissenin ortalama günlük getirisi");
        }

        [Test]
        public void ScoreCountsSharesAndTheMarketSurvivesASave()
        {
            var c = With(200000);
            int score = c.Score;
            c.BuyShare(0, c.MostShares(0) / 2, out _);
            Assert.That(c.Score, Is.InRange(score - 40, score), "kâğıda giden para puanda kalır");
            var again = new CareerState(c.Data);
            Assert.AreEqual(c.Held(0), again.Held(0));
            Assert.AreEqual(c.PriceOf(3), again.PriceOf(3));
            Assert.AreEqual(c.MarketTip, again.MarketTip);
        }

        // Blöf Okuma: söylenen, eldeki kâğıda dörtte üç uyar; bilmeyenin masasına hiç gitmez.
        [Test]
        public void TellsMostlyMatchTheHand()
        {
            var c = With(200000);
            Assert.IsFalse(c.CasinoRules(RoomRules.Poker, CareerVenue.Cellar).Tells);
            c.Data.skills |= 1 << (int)Skill.BluffReader;
            Assert.IsTrue(c.CasinoRules(RoomRules.Poker, CareerVenue.Cellar).Tells);

            var r = new Random(5);
            int spoken = 0, right = 0, silent = 0;
            for (int hand = 0; hand < 160; hand++)
            {
                var g = new PokerGame(new Random(hand), false, 20);
                for (int s = 0; s < 4; s++) g.Sit(s, 2000);
                Assert.IsTrue(g.StartHand());
                for (int k = 0; k < 24 && g.Betting && g.Stage != PokerStage.Turn; k++) g.Act(g.Turn, g.CanCheck(g.Turn) ? PokerMove.Check : PokerMove.Call);
                if (!g.Betting) continue;
                int seat = g.Turn, tell = PokerBot.Tell(g, seat, r);
                double real = PokerBot.Equity(g.Board, g.Seats[seat].Hole, 3, 900, r);
                if (tell == 0) { silent++; continue; }
                spoken++;
                if (tell > 0 == real > .48) right++;
            }
            Assert.Greater(spoken, 60);
            Assert.Greater(silent, 5, "orta elde bir şey belli etmez");
            Assert.That(right / (double)spoken, Is.InRange(.62, .88));
        }
    }
}
