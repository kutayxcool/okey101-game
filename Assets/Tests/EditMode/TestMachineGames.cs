using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Casino;

namespace Okey.Tests
{
    // Risk - Rich'in oyunları: ödemeler ya kesin sayılır ya da bilinen olasılıkla karşılaştırılır.
    public class TestMachineGames
    {
        static double Choose(int n, int k)
        {
            if (k < 0 || k > n) return 0;
            double c = 1;
            for (int i = 1; i <= k; i++) c = c * (n - k + i) / i;
            return c;
        }
        static void Near(double rate, double low, double high, string what) => Assert.That(rate, Is.InRange(low, high), what);

        [Test]
        public void VideoSlotReturnsAboutNinetyFive()
        {
            var slot = VideoSlot.Bogaz;
            Near(slot.ReturnRate(), .94, .96, "video slot");
            foreach (var strip in slot.Strips)
                for (int i = 0; i < strip.Length; i++)
                    Assert.IsTrue(strip[i] != strip[(i + 1) % strip.Length] && strip[i] != strip[(i + 2) % strip.Length], "pencerede iki aynı simge");
            Assert.IsFalse(slot.Strips[0].Contains(Gem.Joker), "ilk makarada jöker yok");
            Assert.AreEqual(VideoSlot.Lines.Length, VideoSlot.Lines.Select(l => string.Join("", l)).Distinct().Count(), "çizgiler ayrı");
        }

        [Test]
        public void VideoSlotPlaysLikeItsRate()
        {
            var slot = VideoSlot.Bogaz;
            var random = new Random(4);
            var wins = new List<ReelWin>();
            long paid = 0;
            const int Rounds = 120000, Bet = 1000;
            for (int i = 0; i < Rounds; i++)
            {
                int free = 0;
                var stops = slot.Spin(random);
                int prize = slot.Score(stops, Bet, false, wins);
                Assert.AreEqual(prize, wins.Sum(w => w.Amount));
                paid += prize;
                free += VideoSlot.FreeSpins[slot.Scatters(stops)];
                while (free-- > 0)
                {
                    stops = slot.Spin(random);
                    paid += slot.Score(stops, Bet, true);
                    free += VideoSlot.FreeSpins[slot.Scatters(stops)];
                }
            }
            Near((double)paid / Rounds / Bet, .88, 1.02, "oynanan video slot");
        }

        [Test]
        public void VideoPokerNamesHandsAndAdviceIsSound()
        {
            int C(string s) { for (int id = 0; id < 52; id++) if (Label(id) == s) return id; throw new ArgumentException(s); }
            string Label(int id) => "..A23456789TJQK"[Cards.Rank(id) + 1] + Cards.Suit(id).ToString();
            int[] Hand(string s) => s.Split(' ').Select(C).ToArray();
            Assert.AreEqual(0, VideoPoker.Row(Hand("T0 J0 Q0 K0 A0")));
            Assert.AreEqual(1, VideoPoker.Row(Hand("50 60 70 80 90")));
            Assert.AreEqual(2, VideoPoker.Row(Hand("50 51 52 53 90")));
            Assert.AreEqual(3, VideoPoker.Row(Hand("50 51 52 93 90")));
            Assert.AreEqual(4, VideoPoker.Row(Hand("20 60 70 80 90")));
            Assert.AreEqual(5, VideoPoker.Row(Hand("51 60 70 80 90")));
            Assert.AreEqual(6, VideoPoker.Row(Hand("50 51 52 A3 90")));
            Assert.AreEqual(7, VideoPoker.Row(Hand("50 51 92 A3 90")));
            Assert.AreEqual(8, VideoPoker.Row(Hand("J0 J1 92 A3 80")));
            Assert.AreEqual(-1, VideoPoker.Row(Hand("T0 T1 92 A3 80")));

            var game = new VideoPoker(new Random(3));
            long paid = 0;
            const int Rounds = 60000;
            for (int i = 0; i < Rounds; i++)
            {
                game.Deal();
                int row = game.Draw(VideoPoker.Advice(game.Hand));
                Assert.AreEqual(5, game.Hand.Distinct().Count());
                if (row >= 0) paid += VideoPoker.Table[row].pay;
            }
            Near((double)paid / Rounds, .84, 1.0, "öneriyle oynanan video poker");
        }

        [Test]
        public void HorsesPayTheirChance()
        {
            Assert.AreEqual(100, HorseRace.Chance.Sum());
            for (int h = 0; h < 6; h++) Near(HorseRace.Chance[h] * HorseRace.Pay[h] / 1000.0, .94, .965, HorseRace.Names[h]);
            var random = new Random(8);
            var first = new int[6];
            for (int i = 0; i < 40000; i++)
            {
                var order = HorseRace.Run(random);
                Assert.AreEqual(6, order.Distinct().Count());
                first[order[0]]++;
            }
            for (int h = 0; h < 6; h++) Near(first[h] / 400.0, HorseRace.Chance[h] - 1.2, HorseRace.Chance[h] + 1.2, "kazanan at");
            Assert.AreEqual(5300, HorseRace.Prize(2, new[] { 2, 0, 1, 3, 4, 5 }, 1000));
            Assert.AreEqual(0, HorseRace.Prize(0, new[] { 2, 0, 1, 3, 4, 5 }, 1000));
        }

        [Test]
        public void WheelSlotsMatchTheTable()
        {
            for (int kind = 0; kind < BigWheel.Pay.Length; kind++)
            {
                Assert.AreEqual(BigWheel.Slots[kind], BigWheel.Wheel.Count(k => k == kind));
                Near((double)BigWheel.Slots[kind] * BigWheel.Pay[kind] / BigWheel.Wheel.Length, .92, .965, "çark " + BigWheel.Pay[kind]);
            }
            int single = Array.IndexOf(BigWheel.Wheel, 5);
            Assert.AreEqual(48000, BigWheel.Prize(5, single, 1000));
            Assert.AreEqual(0, BigWheel.Prize(0, single, 1000));
        }

        [Test]
        public void PlinkoTablesReturnNinetyFive()
        {
            for (int risk = 0; risk < 3; risk++)
            {
                double rate = 0;
                for (int bin = 0; bin <= Plinko.Pegs; bin++) rate += Choose(Plinko.Pegs, bin) * Plinko.PayAt(risk, bin) / 100 / 4096;
                Near(rate, .94, .96, "plinko " + Plinko.Names[risk]);
            }
            Assert.AreEqual(12, Plinko.Bin(Enumerable.Repeat(true, 12).ToArray()));
            Assert.AreEqual(170000, Plinko.Prize(2, 0, 1000));
        }

        [Test]
        public void KenoTablesReturnNinetyFive()
        {
            for (int n = 1; n <= Keno.MostPicks; n++)
            {
                double rate = 0;
                Assert.AreEqual(n + 1, Keno.Pay[n - 1].Length);
                for (int k = 0; k <= n; k++) rate += Choose(n, k) * Choose(80 - n, 20 - k) / Choose(80, 20) * Keno.Pay[n - 1][k] / 10;
                Near(rate, .94, .97, $"keno {n}");
            }
            var drawn = Keno.Draw(new Random(5));
            Assert.AreEqual(20, drawn.Distinct().Count());
            Assert.IsTrue(drawn.All(b => b is >= 1 and <= 80));
            Assert.AreEqual(1, Keno.Hits(new HashSet<int> { drawn[3], drawn[7] == 1 ? 2 : Enumerable.Range(1, 80).First(b => !drawn.Contains(b)) }, drawn));
        }

        [Test]
        public void TombalaMachineReturnsNinetyFive()
        {
            const int N = TombalaMachine.Numbers, D = TombalaMachine.Drawn;
            double All(int m) => Choose(N - m, D - m) / Choose(N, D);
            double p3 = All(15), p2 = 3 * (All(10) - p3), p1 = 3 * All(5) - 2 * p2 - 3 * p3;
            Near((p1 * TombalaMachine.Pay[1] + p2 * TombalaMachine.Pay[2] + p3 * TombalaMachine.Pay[3]) / 10, .94, .96, "tombala");
            var random = new Random(6);
            for (int i = 0; i < 200; i++)
            {
                var card = TombalaMachine.Card(random);
                var numbers = card.Where(x => x > 0).ToArray();
                Assert.AreEqual(15, numbers.Distinct().Count());
                for (int row = 0; row < 3; row++) Assert.AreEqual(5, card.Skip(row * 9).Take(9).Count(x => x > 0));
                for (int c = 0; c < 9; c++)
                    foreach (int row in new[] { 0, 1, 2 })
                        if (card[row * 9 + c] > 0) Assert.AreEqual(c, Math.Min(8, card[row * 9 + c] / 10), "sütun onluğu");
                Assert.AreEqual(3, TombalaMachine.FullRows(card, numbers, 15));
                Assert.AreEqual(0, TombalaMachine.FullRows(card, numbers, 4));
            }
        }

        [Test]
        public void CrashReturnsTheSameWhereverYouLeave()
        {
            var random = new Random(9);
            var points = Enumerable.Range(0, 300000).Select(_ => CrashGame.Point(random)).ToArray();
            foreach (float at in new[] { 1.2f, 1.5f, 2, 5 })
                Near(points.Average(p => CrashGame.Prize(at, p, 1000) / 1000.0), .93, .97, "uçak " + at);
            Assert.AreEqual(0, CrashGame.Prize(1, 1, 1000), "kalkamadan düşen öder mi");
            Assert.AreEqual(2, CrashGame.At(CrashGame.Seconds(2.001f)), .011);
        }

        [Test]
        public void ScratchTicketsHoldAtMostOnePrize()
        {
            double rate = 0;
            for (int i = 0; i < ScratchCard.Prizes.Length; i++) rate += (double)ScratchCard.Prizes[i] * ScratchCard.Odds[i] / 100000;
            Near(rate, .94, .96, "kazı kazan");
            var random = new Random(2);
            int wins = 0;
            for (int i = 0; i < 20000; i++)
            {
                var ticket = ScratchCard.Ticket(random);
                Assert.AreEqual(9, ticket.Length);
                Assert.IsTrue(ticket.GroupBy(x => x).Count(g => g.Count() >= 3) <= 1);
                if (ScratchCard.Won(ticket) > 0) wins++;
            }
            Near(wins / 200.0, 31.5, 34.1, "kazanan bilet yüzdesi");
        }

        [Test]
        public void PusherAndJackpotReturnNinetyFive()
        {
            Assert.AreEqual(10000, CoinPusher.Odds.Sum());
            Near(CoinPusher.Falls.Zip(CoinPusher.Odds, (f, o) => f * o / 10000.0).Sum(), .94, .96, "jeton itici");
            Near(Jackpot.ReturnRate(Jackpot.Seed), .92, .95, "en küçük ikramiye");
            Near(Jackpot.ReturnRate(Jackpot.Cap), .95, .98, "en büyük ikramiye");
            var random = new Random(1);
            int hits = 0;
            for (int i = 0; i < 40000; i++)
            {
                var stops = Jackpot.Spin(random, 10000, out bool hit);
                bool crowns = Enumerable.Range(0, 3).All(r => ReelGame.Jackpot.At(r, stops[r], 1) == Reel.Tac);
                Assert.AreEqual(hit, crowns);
                if (hit) hits++;
            }
            Assert.That(hits, Is.InRange(20, 65));
            Assert.AreEqual(Jackpot.Cap, Jackpot.Grow(Jackpot.Cap, 10000, 5));
            Assert.AreEqual(Jackpot.Seed + 500, Jackpot.Grow(0, 10000, 0));
        }

        [Test]
        public void BaccaratFollowsTheThirdCardRules()
        {
            int R(int rank) { for (int id = 0; id < 52; id++) if (Cards.Rank(id) == rank) return id; return -1; }
            Baccarat Play(params int[] ranks) => new Baccarat(ranks.Select(R));
            var natural = Play(4, 2, 5, 3);
            Assert.AreEqual(BaccaratSide.Player, natural.Deal());
            Assert.AreEqual(4, natural.Player.Count + natural.Banker.Count, "dokuzda üçüncü kart yok");
            var three = Play(1, 1, 2, 2, 8, 9); // oyuncu 3 + 8 = 1, banka 3: üçüncü 8 ise çekmez
            Assert.AreEqual(BaccaratSide.Banker, three.Deal());
            Assert.AreEqual(2, three.Banker.Count);
            Assert.AreEqual(1950, Baccarat.Prize(BaccaratSide.Banker, BaccaratSide.Banker, 1000));
            Assert.AreEqual(1000, Baccarat.Prize(BaccaratSide.Player, BaccaratSide.Tie, 1000));
            Assert.AreEqual(9000, Baccarat.Prize(BaccaratSide.Tie, BaccaratSide.Tie, 1000));
            var game = new Baccarat(new Random(12));
            var count = new int[3];
            const int Rounds = 100000;
            for (int i = 0; i < Rounds; i++) count[(int)game.Deal()]++;
            Near(count[0] * 100.0 / Rounds, 44.1, 45.1, "oyuncu");
            Near(count[1] * 100.0 / Rounds, 45.3, 46.4, "banka");
            Near(count[2] * 100.0 / Rounds, 9.1, 9.9, "berabere");
        }

        [Test]
        public void ThreeCardPokerRanksAndPays()
        {
            int C(int rank, int suit) { for (int id = 0; id < 52; id++) if (Cards.Rank(id) == rank && Cards.Suit(id) == suit) return id; return -1; }
            int S(params (int r, int s)[] h) => ThreeCardPoker.Score(h.Select(x => C(x.r, x.s)).ToArray());
            int straightFlush = S((1, 0), (2, 0), (3, 0)), trips = S((2, 0), (2, 1), (2, 2)), straight = S((12, 0), (13, 1), (1, 2)), flush = S((2, 0), (9, 0), (13, 0)),
                pair = S((2, 0), (2, 1), (1, 2)), queen = S((12, 0), (6, 1), (4, 2)), jack = S((11, 0), (10, 1), (8, 2));
            Assert.IsTrue(straightFlush > trips && trips > straight && straight > flush && flush > pair && pair > queen && queen > jack);
            Assert.IsTrue(S((3, 0), (3, 1), (2, 2)) > pair);
            Assert.IsTrue(ThreeCardPoker.Qualifies(queen) && !ThreeCardPoker.Qualifies(jack));
            var game = new ThreeCardPoker(new Random(7));
            double back = 0, put = 0;
            const int Rounds = 200000;
            for (int i = 0; i < Rounds; i++)
            {
                game.Deal();
                put += 1000;
                if (!ThreeCardPoker.ShouldPlay(game.Mine)) continue;
                back += game.Prize(1000) - 1000;
            }
            Near(back / put, .95, .98, "üç kart poker (ilk bahse göre %3,4 kasa payı)");
        }

        [Test]
        public void CardWarFavoursTheHouseSlightly()
        {
            var game = new CardWar(new Random(3));
            double net = 0;
            const int Rounds = 200000;
            int ties = 0;
            for (int i = 0; i < Rounds; i++)
            {
                game.Deal();
                if (!game.Tied) { net += game.Prize(1000) - 1000; continue; }
                ties++;
                net += game.War(1000) - 2000;
            }
            Near(ties * 100.0 / Rounds, 7.1, 7.8, "eşitlik");
            Near(net / Rounds / 1000, -.035, -.015, "kasa payı");
            Assert.AreEqual(500, CardWar.Surrender(1000));
        }
    }
}
