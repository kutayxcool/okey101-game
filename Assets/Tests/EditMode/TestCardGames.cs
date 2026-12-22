using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Cards;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public class TestCardGames
    {
        readonly Random random = new Random(100);
        // İlk iki koltuğa verilen kartları sabitle, boş yerleri sırayla doldur.
        static int[] Deck(int[] first, int[] second = null, bool twice = false, int top = -1)
        {
            var pool = Enumerable.Range(0, 52).ToList();
            if (twice)
            {
                pool.AddRange(Enumerable.Range(0, 52));
                pool.AddRange(Enumerable.Repeat(52, 4));
            }

            var result = Enumerable.Repeat(-1, pool.Count).ToArray();
            void Put(int i, int c)
            {
                Assert.IsTrue(pool.Remove(c));
                result[i] = c;
            }

            for (int i = 0; i < first.Length; i++)
                Put(4 * i, first[i]);
            if (second != null)
                for (int i = 0; i < second.Length; i++)
                    Put(4 * i + 1, second[i]);
            if (top >= 0)
                Put(28, top);
            int j = 0;
            for (int i = 0; i < result.Length; i++)
                if (result[i] < 0)
                    result[i] = pool[j++];
            return result;
        }

        BatakGame Spades(int[] first, int[] second)
        {
            var g = new BatakGame(random, BatakVariant.KozMaca, 5, _ => Deck(first, second));
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(g.PlaceBid(g.Turn, 1));
            return g;
        }

        [Test]
        public void BatakYukseltme()
        {
            var g = Spades(new[] { 18 }, new[] { 14, 19 });
            Assert.IsTrue(g.Play(1, 18));
            Assert.IsFalse(g.Play(2, 14));
            Assert.IsTrue(g.Play(2, 19));
        }

        [Test]
        public void BatakKozZorunlu()
        {
            var g = Spades(new[] { 14 }, Enumerable.Range(0, 12).Append(26).ToArray());
            Assert.IsTrue(g.Play(1, 14));
            Assert.IsFalse(g.Play(2, 26));
            Assert.IsTrue(g.Play(2, 1));
            Assert.IsTrue(g.TrumpBroken);
        }

        [Test]
        public void BatakSonPas()
        {
            var g = new BatakGame(random, BatakVariant.IhaleliTekli, 5);
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(g.PlaceBid(g.Turn, 0));
            Assert.IsFalse(g.PlaceBid(0, 0));
            Assert.IsTrue(g.PlaceBid(0, 5));
            Assert.AreEqual(BatakStage.ChoosingTrump, g.Stage);
        }

        [Test]
        public void BatakGomme()
        {
            var g = new BatakGame(random, BatakVariant.Gommeli, 5);
            g.PlaceBid(1, 12);
            Assert.AreEqual(16, g.Hand(1).Count);
            Assert.IsFalse(g.Bury(1, new[] { 1, 1, 1, 1 }));
            Assert.IsTrue(g.Bury(1, g.Hand(1).Take(4).ToArray()));
            Assert.AreEqual(4, g.Kitty.Count);
        }

        [Test]
        public void BatakPuan()
        {
            var g = Spades(new[] { 1 }, new[] { 2 });
            while (g.Stage == BatakStage.Playing)
            {
                if (g.TrickComplete)
                    g.CollectTrick();
                else
                    BatakBot.Act(g, g.Turn, Difficulty.Normal, random);
            }

            for (int i = 0; i < 4; i++)
                Assert.AreEqual(g.TricksTaken[i] == 0 ? -1 : g.TricksTaken[i], g.Scores[i]);
        }

        [Test]
        public void KingRifki()
        {
            var g = new KingGame(random, _ => Deck(new[] { 13, 1 }, Enumerable.Range(13, 13).Skip(1).Append(26).ToArray()));
            g.Choose(1, KingContract.Rifki);
            Assert.IsFalse(g.Play(1, 13));
            Assert.IsTrue(g.Play(1, 1));
            Assert.IsFalse(g.Play(2, 26));
            Assert.IsTrue(g.Play(2, 25));
            while (!g.TrickComplete)
                Assert.IsTrue(g.Play(g.Turn, g.LegalPlays(g.Turn)[0]));
            Assert.AreEqual(4, g.Trick.Count);
            Assert.AreEqual(-1, g.Turn);
            int win = g.TrickWinner;
            g.CollectTrick();
            Assert.AreEqual(-320, g.Scores[win]);
            Assert.AreEqual(KingStage.HandOver, g.Stage);
        }

        [Test]
        public void KingKiz()
        {
            var g = new KingGame(random, _ => Deck(new[] { 1 }, Enumerable.Range(13, 13).ToArray()));
            g.Choose(1, KingContract.KizAlmaz);
            g.Play(1, 1);
            CollectionAssert.AreEqual(new[] { 24 }, g.LegalPlays(2));
        }

        [Test]
        public void KingKoz()
        {
            var g = new KingGame(random);
            Assert.IsFalse(g.Choose(1, KingContract.Koz));
            Assert.IsTrue(g.Choose(1, KingContract.Koz, 2));
            Assert.AreEqual(1, g.KozLeft(1));
        }

        [Test]
        public void YediBirikimi()
        {
            var g = new PisYediliGame(random, 4, _ => Deck(new[] { 6 }, new[] { 19 }, top: 1));
            Assert.IsTrue(g.Play(1, 6));
            Assert.IsTrue(g.Play(2, 19));
            Assert.AreEqual(6, g.PendingDraw);
            Assert.IsTrue(g.Draw(3));
            Assert.AreEqual(13, g.Hand(3).Count);
            Assert.AreEqual(0, g.Turn);
        }

        [TestCase(0, true, 3)]
        [TestCase(0, false, 2)]
        [TestCase(7, false, 3)]
        public void PisYediliAtlatanKartlar(int card, bool aceSkips, int next)
        {
            var g = new PisYediliGame(random, 4, _ => Deck(new[] { card, 20 }, top: 1), aceSkips);
            Assert.IsTrue(g.Play(1, card));
            Assert.AreEqual(next, g.Turn);
        }

        // Yerdeki renk elinde yoksa kupa atmak zorunlu; muaflık kaldırıldı.
        [Test]
        public void KingKupaZorunlu()
        {
            var g = new KingGame(random, _ => Deck(new[] { 1 }, Enumerable.Range(24, 13).ToArray()));
            g.Choose(1, KingContract.KupaAlmaz);
            Assert.IsTrue(g.Play(1, 1));
            CollectionAssert.AreEquivalent(new[] { 24, 25 }, g.LegalPlays(2));
        }

        // Deste bitince yerdeki kartlar karılır; hak bitince el kazanansız kapanır ve herkes ceza yazar.
        [Test]
        public void KonkenDesteBitince()
        {
            var g = new KonkenGame(random, 2);
            int reshuffled = 0;
            Assert.IsTrue(g.Discard(g.Turn, g.Hand(g.Turn)[0]));
            for (int i = 0; i < 600 && g.Stage == KonkenStage.Playing; i++)
            {
                bool empty = g.StockCount == 0;
                int top = g.DiscardTop;
                Assert.IsTrue(g.DrawStock(g.Turn));
                if (g.Stage != KonkenStage.Playing) break;
                if (empty)
                {
                    reshuffled++;
                    Assert.Greater(g.StockCount, 40);
                    Assert.AreEqual(top, g.DiscardTop);
                }
                Assert.IsTrue(g.Discard(g.Turn, g.Hand(g.Turn)[0]));
            }
            Assert.AreEqual(KonkenGame.MaxReshuffles, reshuffled);
            Assert.AreEqual(-1, g.HandWinner);
            Assert.True(g.LastHandPenalty.Take(2).All(p => p > 0));
        }

        // Kolay bot elini tartarak ihaleye girer: eskiden ihalelerin %75-97'si batıyordu.
        [TestCase(BatakVariant.IhaleliTekli)]
        [TestCase(BatakVariant.IhaleliEsli)]
        public void KolayBotIhalesiMakul(BatakVariant variant)
        {
            var r = new Random(7);
            int bids = 0, lost = 0;
            for (int m = 0; m < 20; m++)
            {
                var g = new BatakGame(r, variant, 11);
                while (g.Stage != BatakStage.MatchOver)
                {
                    if (g.TrickComplete) g.CollectTrick();
                    else if (g.Stage != BatakStage.HandOver) BatakBot.Act(g, g.Turn, Difficulty.Easy, r);
                    if (g.Stage != BatakStage.HandOver && g.Stage != BatakStage.MatchOver) continue;
                    bids++;
                    if (g.LastHandScores[g.Bidder] < 0) lost++;
                    if (g.Stage == BatakStage.HandOver) g.NextHand();
                }
            }
            Assert.AreEqual(220, bids);
            Assert.Less(lost / (double)bids, .5);
        }

        [Test]
        public void ValeRengi()
        {
            var g = new PisYediliGame(random, 4, _ => Deck(new[] { 10 }, new[] { 40, 14 }, top: 2));
            Assert.IsFalse(g.Play(1, 10));
            Assert.IsTrue(g.Play(1, 10, 3));
            Assert.IsFalse(g.CanPlay(2, 14));
            Assert.IsTrue(g.CanPlay(2, 40));
        }

        [Test]
        public void TekCekis()
        {
            var g = new PisYediliGame(random);
            int c = g.Hand(1)[0];
            Assert.IsTrue(g.Draw(1));
            Assert.IsFalse(g.Draw(1));
            Assert.IsFalse(g.CanPlay(1, c));
            Assert.IsTrue(g.Pass(1));
        }

        [Test]
        public void KonkenAs()
        {
            Assert.IsTrue(KonkenGame.TryMeld(new[] { 0, 1, 2 }, out var low));
            Assert.AreEqual(6, KonkenGame.Value(low));
            Assert.IsTrue(KonkenGame.TryMeld(new[] { 11, 12, 0 }, out var high));
            Assert.AreEqual(31, KonkenGame.Value(high));
            Assert.IsFalse(KonkenGame.TryMeld(new[] { 12, 0, 1 }, out _));
        }

        [Test]
        public void KonkenJoker()
        {
            Assert.IsFalse(KonkenGame.TryMeld(new[] { 52, 52, 52 }, out _));
            Assert.IsTrue(KonkenGame.TryMeld(new[] { 3, 52, 5 }, out var m));
            Assert.AreEqual(4, m.Represents[1]);
            Assert.IsTrue(KonkenGame.CanLayOff(m, 6));
            Assert.IsFalse(KonkenGame.CanLayOff(m, 4));
        }

        [Test]
        public void KonkenAcma()
        {
            var g = new KonkenGame(random, 4, _ => Deck(new[] { 9, 10, 11, 12, 0 }, twice: true));
            Assert.IsFalse(g.Open(1, new List<int[]> { new[] { 9, 10, 11, 12 } }));
            Assert.AreEqual(15, g.Hand(1).Count);
            Assert.IsTrue(g.Open(1, new List<int[]> { new[] { 9, 10, 11, 12, 0 } }));
            Assert.IsTrue(g.Opened[1]);
        }

        [Test]
        public void KonkenYerden()
        {
            var g = new KonkenGame(random, 4, _ => Deck(new[] { 0 }, new[] { 9, 10, 11, 12 }, true));
            Assert.IsTrue(g.Discard(1, 0));
            Assert.IsTrue(g.TakeDiscard(2));
            Assert.IsFalse(g.Discard(2, 9));
            Assert.IsTrue(g.UndoTakeDiscard(2));
            Assert.AreEqual(0, g.DiscardTop);
            Assert.IsTrue(g.TakeDiscard(2));
            Assert.IsTrue(g.Open(2, new List<int[]> { new[] { 9, 10, 11, 12, 0 } }));
            Assert.IsTrue(g.Discard(2, g.Hand(2)[0]));
        }

        [Test]
        public void KonkenPuan()
        {
            var g = new KonkenGame(random, 4, _ => Deck(Enumerable.Range(0, 13).Append(26).ToArray(), twice: true));
            var r = new Random(4);
            for (int i = 0; i < 500 && g.Stage == KonkenStage.Playing; i++)
                KonkenBot.TakeTurn(g, g.Turn, Difficulty.Normal, r);
            Assert.AreEqual(KonkenStage.HandOver, g.Stage);
            Assert.GreaterOrEqual(g.HandWinner, 0);
            Assert.AreEqual(0, g.Penalties[g.HandWinner]);
            Assert.Greater(g.Penalties.Sum(), 0);
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(18)]
        public void BotMaclari(int seed)
        {
            var r = new Random(seed);
            var b = new BatakGame(r, BatakVariant.IhaleliEsli, 5);
            var k = new KingGame(r);
            var p = new PisYediliGame(r);
            var x = new KonkenGame(r);
            for (int i = 0; i < 5000; i++)
            {
                var d = (Difficulty)(i % 3);
                if (b.TrickComplete)
                    b.CollectTrick();
                else if (b.Stage == BatakStage.HandOver)
                    b.NextHand();
                else
                    BatakBot.Act(b, b.Turn, d, r);
                if (k.TrickComplete)
                    k.CollectTrick();
                else if (k.Stage == KingStage.HandOver)
                    k.NextHand();
                else
                    KingBot.Act(k, k.Turn, d, r);
                if (p.Stage == PisStage.HandOver)
                    p.NextHand();
                else if (p.Stage == PisStage.Playing)
                {
                    int s = p.Turn;
                    PisYediliBot.Act(p, s, d, r);
                    if (p.HandWinner >= 0)
                        for (int j = 0; j < 4; j++)
                        {
                            int sum = p.Hand(j).Sum(c => c % 13 == 0 ? 11 : c % 13 == 10 ? 25 : Math.Min(10, c % 13 + 1));
                            Assert.AreEqual(sum * (p.Top % 13 == 10 ? 2 : 1), p.LastHandPenalty[j]);
                        }
                }

                if (x.Stage == KonkenStage.HandOver)
                    x.NextHand();
                else
                    KonkenBot.TakeTurn(x, x.Turn, d, r);
                if (b.Stage == BatakStage.MatchOver && k.Stage == KingStage.MatchOver && p.Stage == PisStage.MatchOver && x.Stage == KonkenStage.MatchOver)
                    break;
            }

            Assert.AreEqual(BatakStage.MatchOver, b.Stage);
            Assert.AreEqual(KingStage.MatchOver, k.Stage);
            Assert.AreEqual(PisStage.MatchOver, p.Stage);
            Assert.AreEqual(KonkenStage.MatchOver, x.Stage);
            Assert.AreEqual(3, p.Eliminated.Count(v => v));
            Assert.AreEqual(3, x.Eliminated.Count(v => v));
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(0, k.CezaLeft(i) + k.KozLeft(i));
                Assert.AreEqual(p.Penalties[i] > 101, p.Eliminated[i]);
            }
        }
    }
}
