using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Casino;

namespace Okey.Tests
{
    public class TestCasino
    {
        const int S = 0, H = 1, D = 2, C = 3;
        static int K(int suit, int rank) => Cards.Of(suit, rank);

        // ---------- Yirmibir ----------

        static Blackjack Table(params int[] order)
        {
            var g = new Blackjack(new Random(1), 100, new Shoe(order));
            for (int s = 0; s < Blackjack.Seats; s++) g.SetBank(s, 10000);
            return g;
        }

        [Test]
        public void HandValueCountsSoftAces()
        {
            Assert.AreEqual((21, true), Blackjack.Value(new[] { K(S, 1), K(H, 13) }));
            Assert.AreEqual((12, false), Blackjack.Value(new[] { K(S, 1), K(H, 1), K(D, 10) }));
            Assert.AreEqual((17, true), Blackjack.Value(new[] { K(S, 1), K(H, 6) }));
            Assert.AreEqual((22, false), Blackjack.Value(new[] { K(S, 13), K(H, 12), K(D, 2) }));
        }

        [Test]
        public void BlackjackPaysThreeToTwo()
        {
            // Dağıtım: oyuncu, krupiye, oyuncu, krupiye.
            var g = Table(K(S, 1), K(H, 9), K(S, 13), K(H, 8));
            Assert.IsTrue(g.PlaceBet(0, 1000));
            Assert.IsTrue(g.Deal());
            Assert.AreEqual(BjStage.Settled, g.Stage, "Blackjack'li tek oyuncu varsa krupiye çekmeden hesaplaşılır");
            Assert.AreEqual(BjOutcome.Blackjack, g.Hands(0)[0].Outcome);
            Assert.AreEqual(1500, g.LastNet(0));
            Assert.AreEqual(11500, g.Bank(0));
        }

        [Test]
        public void DealerStandsOnSoft17AndPlayerWinsWith18()
        {
            var g = Table(K(S, 10), K(H, 1), K(S, 8), K(H, 6), K(C, 2));
            g.PlaceBet(0, 500);
            g.Deal();
            Assert.AreEqual(BjStage.Insurance, g.Stage, "As açık gelince sigorta sorulur");
            g.Insure(0, false);
            Assert.AreEqual(BjStage.Playing, g.Stage);
            g.Stand(0);
            Assert.AreEqual(BjStage.Settled, g.Stage);
            Assert.AreEqual(2, g.Dealer.Count, "Yumuşak 17'de krupiye durur");
            Assert.AreEqual(BjOutcome.Win, g.Hands(0)[0].Outcome);
            Assert.AreEqual(10500, g.Bank(0));
        }

        [Test]
        public void InsurancePaysWhenDealerHasBlackjack()
        {
            var g = Table(K(S, 10), K(H, 1), K(S, 9), K(H, 13));
            g.PlaceBet(0, 1000);
            g.Deal();
            g.Insure(0, true);
            Assert.AreEqual(BjStage.Settled, g.Stage);
            Assert.AreEqual(BjOutcome.Lose, g.Hands(0)[0].Outcome);
            Assert.AreEqual(0, g.LastNet(0), "Sigorta 2:1 kazandırıp ana bahsi karşılar");
        }

        [Test]
        public void DoubleDrawsOneCardAndDoublesBet()
        {
            var g = Table(K(S, 6), K(H, 10), K(S, 5), K(H, 7), K(C, 10));
            g.PlaceBet(0, 1000);
            g.Deal();
            Assert.IsTrue(g.CanDouble(0));
            g.Double(0);
            Assert.AreEqual(BjStage.Settled, g.Stage);
            Assert.AreEqual(21, g.Hands(0)[0].Total);
            Assert.AreEqual(2000, g.Hands(0)[0].Bet);
            Assert.AreEqual(12000, g.Bank(0));
        }

        [Test]
        public void SplitMakesTwoHandsAndSplitAcesGetOneCard()
        {
            var g = Table(K(S, 1), K(H, 10), K(D, 1), K(H, 7), K(C, 9), K(S, 13));
            g.PlaceBet(0, 1000);
            g.Deal();
            Assert.IsTrue(g.CanSplit(0));
            g.Split(0);
            Assert.AreEqual(2, g.Hands(0).Count);
            Assert.AreEqual(BjStage.Settled, g.Stage, "Bölünen asların ikisi de tek kart alıp durur");
            Assert.AreEqual(20, g.Hands(0)[0].Total);
            Assert.AreEqual(21, g.Hands(0)[1].Total);
            Assert.AreEqual(BjOutcome.Win, g.Hands(0)[1].Outcome, "Bölmeden sonraki 21 blackjack sayılmaz ama kazanır");
            Assert.AreEqual(12000, g.Bank(0));
        }

        [Test]
        public void BustLosesBeforeDealerPlays()
        {
            var g = Table(K(S, 10), K(H, 10), K(S, 6), K(H, 7), K(C, 9));
            g.PlaceBet(0, 1000);
            g.Deal();
            g.Hit(0);
            Assert.AreEqual(BjStage.Settled, g.Stage);
            Assert.AreEqual(BjOutcome.Bust, g.Hands(0)[0].Outcome);
            Assert.AreEqual(2, g.Dealer.Count, "Herkes batınca krupiye kart çekmez");
            Assert.AreEqual(9000, g.Bank(0));
        }

        [Test]
        public void BotsFinishManyRoundsWithoutLosingChips()
        {
            var r = new Random(7);
            var g = new Blackjack(r, 100);
            for (int s = 0; s < 4; s++) g.SetBank(s, 50000);
            long start = Enumerable.Range(0, 4).Sum(g.Bank);
            long net = 0;
            for (int round = 0; round < 400; round++)
            {
                for (int s = 0; s < 4; s++) g.PlaceBet(s, BlackjackBot.ChooseBet(g, s, r, (Difficulty)(s % 3)));
                Assert.IsTrue(g.Deal());
                int guard = 0;
                while (g.Stage != BjStage.Settled && guard++ < 100)
                {
                    if (g.Stage == BjStage.Insurance)
                    {
                        for (int s = 0; s < 4; s++) if (!g.InsuranceDecided(s)) g.Insure(s, false);
                        continue;
                    }
                    int seat = g.TurnSeat;
                    var m = BlackjackBot.Choose(g, seat, r, (Difficulty)(seat % 3));
                    bool ok = m switch
                    {
                        BlackjackBot.Move.Hit => g.Hit(seat), BlackjackBot.Move.Double => g.Double(seat),
                        BlackjackBot.Move.Split => g.Split(seat), _ => g.Stand(seat)
                    };
                    Assert.IsTrue(ok, m.ToString());
                }
                Assert.AreEqual(BjStage.Settled, g.Stage);
                net += Enumerable.Range(0, 4).Sum(g.LastNet);
                g.NewRound();
            }
            Assert.AreEqual(start + net, Enumerable.Range(0, 4).Sum(g.Bank), "Fişler yalnızca hesaplaşmayla değişir");
        }

        // ---------- Rulet ----------

        [Test]
        public void RouletteCoverAndPayoutsMatchEuropeanTable()
        {
            Assert.AreEqual(35, new RouletteBet(RouletteBetKind.Straight, 17, 100).Multiplier);
            Assert.AreEqual(17, new RouletteBet(RouletteBetKind.Split, 1 * 37 + 2, 100).Multiplier);
            Assert.AreEqual(11, new RouletteBet(RouletteBetKind.Street, 0, 100).Multiplier);
            Assert.AreEqual(11, new RouletteBet(RouletteBetKind.Trio, 1, 100).Multiplier);
            Assert.AreEqual(8, new RouletteBet(RouletteBetKind.Corner, 1, 100).Multiplier);
            Assert.AreEqual(8, new RouletteBet(RouletteBetKind.Corner, 0, 100).Multiplier);
            Assert.AreEqual(5, new RouletteBet(RouletteBetKind.SixLine, 0, 100).Multiplier);
            Assert.AreEqual(2, new RouletteBet(RouletteBetKind.Dozen, 2, 100).Multiplier);
            Assert.AreEqual(2, new RouletteBet(RouletteBetKind.Column, 0, 100).Multiplier);
            Assert.AreEqual(1, new RouletteBet(RouletteBetKind.Red, 0, 100).Multiplier);
            Assert.IsNull(Roulette.Cover(RouletteBetKind.Split, 3 * 37 + 4), "3 ile 4 yan yana değil");
            Assert.IsNull(Roulette.Cover(RouletteBetKind.Corner, 3));
            CollectionAssert.AreEquivalent(new[] { 1, 4, 7, 10, 13, 16, 19, 22, 25, 28, 31, 34 }, Roulette.Cover(RouletteBetKind.Column, 0));
            Assert.AreEqual(18, Roulette.Cover(RouletteBetKind.Red, 0).Length);
            Assert.AreEqual(37, Roulette.WheelOrder.Distinct().Count());
        }

        [Test]
        public void RouletteSettlesBetsAndZeroLosesEvenMoney()
        {
            var g = new Roulette(new Random(1), 100);
            g.SetBank(0, 10000);
            Assert.IsTrue(g.Place(0, new RouletteBet(RouletteBetKind.Straight, 0, 100)));
            Assert.IsTrue(g.Place(0, new RouletteBet(RouletteBetKind.Red, 0, 1000)));
            Assert.IsFalse(g.Place(0, new RouletteBet(RouletteBetKind.Straight, 40, 100)));
            Assert.AreEqual(8900, g.Bank(0));
            g.Spin(0);
            g.Settle();
            Assert.AreEqual(3600, g.LastWin(0));
            Assert.AreEqual(2500, g.LastNet(0));
            Assert.AreEqual(12500, g.Bank(0));
            g.NewRound();
            Assert.IsTrue(g.Repeat(0));
            Assert.AreEqual(1100, g.Staked(0));
            Assert.IsTrue(g.Clear(0));
            Assert.AreEqual(12500, g.Bank(0));
        }

        // ---------- Poker ----------

        static int Score(params int[] cards) => PokerHand.Best(cards);

        [Test]
        public void PokerHandRanksOrderCorrectly()
        {
            int high = Score(K(S, 1), K(H, 9), K(D, 7), K(C, 4), K(S, 2));
            int pair = Score(K(S, 2), K(H, 2), K(D, 7), K(C, 4), K(S, 9));
            int twoPair = Score(K(S, 2), K(H, 2), K(D, 7), K(C, 7), K(S, 9));
            int trips = Score(K(S, 2), K(H, 2), K(D, 2), K(C, 7), K(S, 9));
            int wheel = Score(K(S, 1), K(H, 2), K(D, 3), K(C, 4), K(S, 5));
            int straight = Score(K(S, 6), K(H, 2), K(D, 3), K(C, 4), K(S, 5));
            int flush = Score(K(H, 1), K(H, 9), K(H, 7), K(H, 4), K(H, 2));
            int full = Score(K(S, 2), K(H, 2), K(D, 2), K(C, 7), K(S, 7));
            int quads = Score(K(S, 2), K(H, 2), K(D, 2), K(C, 2), K(S, 7));
            int royal = Score(K(S, 1), K(S, 13), K(S, 12), K(S, 11), K(S, 10));
            var order = new[] { high, pair, twoPair, trips, wheel, straight, flush, full, quads, royal };
            for (int i = 1; i < order.Length; i++) Assert.Greater(order[i], order[i - 1], $"sıra {i}");
            Assert.AreEqual("Floş Royal", PokerHand.Name(royal));
            Assert.AreEqual("Kent", PokerHand.Name(wheel));
            Assert.Greater(Score(K(S, 1), K(H, 1), K(D, 13), K(C, 4), K(S, 3)),
                Score(K(S, 1), K(H, 1), K(D, 12), K(C, 11), K(S, 10)), "Eşit perde yan kart kazanır");
            Assert.AreEqual(full, Score(K(S, 2), K(H, 2), K(D, 2), K(C, 7), K(S, 7), K(H, 5), K(D, 4)), "7 karttan en iyi beşli");
        }

        [Test]
        public void PokerSidePotGoesToRightPlayers()
        {
            // Sıra: deste karılmadan verilen kartlar. Düğme 0 (ilk el), 3 kişi: SB=1, BB=2. Kartlar 1,2,0,1,2,0 dağıtılır.
            var order = new List<int>
            {
                K(S, 13), K(S, 1), K(H, 2),   // 1. kart: koltuk 1, 2, 0
                K(H, 13), K(H, 1), K(D, 7),   // 2. kart: koltuk 1, 2, 0
                K(C, 3), K(D, 9), K(C, 10), K(D, 12), K(S, 4) // masa
            };
            var g = new PokerGame(new Random(1), false, 20, () => new Shoe(order));
            g.Sit(0, 1000); g.Sit(1, 300); g.Sit(2, 1000);
            Assert.IsTrue(g.StartHand());
            Assert.AreEqual(0, g.Button);
            Assert.AreEqual(0, g.Turn, "Üç kişide ön flopta ilk konuşan düğme");
            Assert.IsTrue(g.Act(0, PokerMove.Raise, 1000));
            Assert.IsTrue(g.Act(1, PokerMove.Call));
            Assert.IsTrue(g.Act(2, PokerMove.Call));
            Assert.AreEqual(PokerStage.HandOver, g.Stage);
            // Koltuk 2: as per; koltuk 1: papaz per; koltuk 0: hiçbir şey.
            Assert.AreEqual(2300, g.Results.First(w => w.Seat == 2).Amount, "Ana pot 300×3 + yan pot 700×2");
            Assert.AreEqual(900 + 1400, g.Seats[2].Stack, "Yan pot (700×2) da koltuk 2'nin");
            Assert.AreEqual(0, g.Seats[1].Stack);
            Assert.AreEqual(0, g.Seats[0].Stack);
            Assert.AreEqual(2300, g.Seats.Sum(s => s.Stack));
        }

        [Test]
        public void PokerFoldAwardsPotAndHeadsUpButtonPostsSmallBlind()
        {
            var g = new PokerGame(new Random(3), false, 20);
            g.Sit(1, 2000); g.Sit(4, 2000);
            g.StartHand();
            Assert.AreEqual(1, g.Button);
            Assert.AreEqual(10, g.Seats[1].Bet, "İki kişide düğme küçük körü koyar");
            Assert.AreEqual(20, g.Seats[4].Bet);
            Assert.AreEqual(1, g.Turn);
            g.Act(1, PokerMove.Fold);
            Assert.AreEqual(PokerStage.HandOver, g.Stage);
            Assert.AreEqual(2010, g.Seats[4].Stack);
        }

        [Test]
        public void PokerBotsPlayTournamentToTheEnd()
        {
            var r = new Random(11);
            var g = new PokerGame(r, true, 20);
            for (int s = 0; s < 6; s++) g.Sit(s, g.BuyIn);
            int total = g.Seats.Sum(s => s.Stack), hands = 0;
            while (g.Stage != PokerStage.Finished && hands < 2000)
            {
                if (!g.StartHand()) break;
                hands++;
                int guard = 0;
                while (g.Betting && guard++ < 400)
                {
                    int seat = g.Turn;
                    var (m, to) = PokerBot.Choose(g, seat, r, (Difficulty)(seat % 3));
                    Assert.IsTrue(g.Act(seat, m, to), $"{m} {to} el {hands}");
                }
                Assert.AreEqual(total, g.Seats.Sum(s => s.Stack), "Fiş korunur");
            }
            Assert.AreEqual(PokerStage.Finished, g.Stage);
            Assert.GreaterOrEqual(g.Winner, 0);
            Assert.AreEqual(total, g.Seats[g.Winner].Stack);
            Assert.AreEqual(1, g.Seats.Count(s => s.Place == 1));
            Assert.IsTrue(g.Seats.All(s => s.Place >= 1 && s.Place <= 6));
            Assert.Greater(g.Level, 0, "Körler zamanla artar");
        }
    }
}
