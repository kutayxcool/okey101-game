using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Pisti;

namespace Okey.Tests
{
    public class TestPisti
    {
        // Kartlar verilen sırayla çekilir: önce yerdeki 4 kart, sonra dağıtım (sıradaki oyuncudan başlayarak birer birer).
        static int[] Deck(params Card[] drawOrder)
        {
            var first = drawOrder.Select(c => c.Id).ToList();
            var rest = Enumerable.Range(0, 52).Where(id => !first.Contains(id)).ToList();
            first.Reverse();
            return rest.Concat(first).ToArray();
        }

        static Card C(int suit, int rank) => Card.Of(suit, rank);
        const int Spade = 0, Heart = 1, Diamond = 2, Club = 3;

        [Test]
        public void CardPointsMatchKahvehaneRules()
        {
            Assert.AreEqual(52, Enumerable.Range(0, 52).Select(i => new Card(i)).Distinct().Count());
            Assert.AreEqual(13, Enumerable.Range(0, 52).Sum(i => new Card(i).Points), "4 As + 4 Vale + Sinek 2 (2) + Karo 10 (3)");
            Assert.AreEqual(3, C(Diamond, 10).Points);
            Assert.AreEqual(2, C(Club, 2).Points);
            Assert.AreEqual(1, C(Heart, 11).Points);
            Assert.AreEqual(0, C(Spade, 10).Points);
        }

        [Test]
        public void CaptureThenPistiAndJackPisti()
        {
            var deck = Deck(C(Heart, 2), C(Heart, 3), C(Heart, 4), C(Spade, 5),
                C(Heart, 5), C(Club, 7), C(Diamond, 7), C(Heart, 11), C(Spade, 11), C(Club, 8), C(Spade, 9), C(Club, 9));
            var g = new PistiGame(new Random(1), false, 151, fixedDeck: deck);
            Assert.AreEqual(0, g.Turn);
            Assert.AreEqual(3, g.PileFaceDown);
            Assert.False(g.Play(2, C(Club, 7).Id), "Sıra 0'da.");

            Assert.True(g.Play(0, C(Heart, 5).Id));
            Assert.AreEqual(5, g.Captured(0), "Dört kartlık açılış yığını eşleşmeyle alınır ama pişti sayılmaz.");
            Assert.AreEqual(0, g.SidePistis(0));

            Assert.True(g.Play(2, C(Club, 7).Id));
            Assert.True(g.Play(0, C(Diamond, 7).Id));
            Assert.AreEqual(1, g.SidePistis(0));

            Assert.True(g.Play(2, C(Heart, 11).Id));
            Assert.True(g.Play(0, C(Spade, 11).Id));
            Assert.AreEqual(2, g.SidePistis(0), "Tek Vale üstüne Vale: Vale piştisi.");
            Assert.AreEqual(9, g.Captured(0));
            Assert.AreEqual(0, g.Pile.Count);
        }

        [Test]
        public void JackOnSingleCardIsCaptureNotPisti()
        {
            var deck = Deck(C(Heart, 2), C(Heart, 3), C(Heart, 4), C(Spade, 5),
                C(Heart, 5), C(Club, 7), C(Diamond, 11), C(Club, 8));
            var g = new PistiGame(new Random(1), false, 151, fixedDeck: deck);
            g.Play(0, C(Heart, 5).Id);
            g.Play(2, C(Club, 7).Id);
            Assert.True(g.Play(0, C(Diamond, 11).Id));
            Assert.AreEqual(0, g.SidePistis(0));
            Assert.AreEqual(7, g.Captured(0));
        }

        [Test]
        public void OpeningTopCardIsNeverAJack()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var g = new PistiGame(new Random(seed), seed % 2 == 0, 151);
                Assert.False(new Card(g.Pile[3]).IsJack, $"seed {seed}");
                Assert.AreEqual(4, g.Pile.Count);
            }
        }

        [Test]
        public void BotTakesPistiWhenItCan()
        {
            var deck = Deck(C(Heart, 2), C(Heart, 3), C(Heart, 4), C(Spade, 5),
                C(Heart, 5), C(Club, 7), C(Club, 12), C(Club, 8), C(Diamond, 7), C(Spade, 13));
            var g = new PistiGame(new Random(1), false, 151, fixedDeck: deck);
            g.Play(0, C(Heart, 5).Id);
            g.Play(2, C(Club, 7).Id);
            Assert.AreEqual(C(Diamond, 7).Id, PistiBot.Choose(g, 0));
        }

        [TestCase(false, 51)]
        [TestCase(true, 51)]
        [TestCase(false, 151)]
        [TestCase(true, 101)]
        public void BotMatchesFinishWithAllCardsAccounted(bool four, int target)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var random = new Random(seed);
                var g = new PistiGame(random, four, target);
                int hands = 0, guard = 0;
                while (g.Stage != PistiStage.MatchOver)
                {
                    Assert.Less(guard++, 20000, "Maç bitmeli.");
                    if (g.Stage == PistiStage.HandEnd)
                    {
                        Assert.AreEqual(52, g.SideCards(0) + g.SideCards(1), "Bütün kartlar bir tarafa geçmeli.");
                        var r = g.LastHand;
                        Assert.AreEqual(13, r.CardPoints[0] + r.CardPoints[1]);
                        Assert.AreEqual(r.Cards[0] == r.Cards[1] ? 0 : 3, r.Majority[0] + r.Majority[1]);
                        hands++;
                        g.NewHand();
                        continue;
                    }
                    int s = g.Turn;
                    Assert.True(g.Plays(s));
                    Assert.True(g.Play(s, PistiBot.Choose(g, s, random, seed % 3 == 0)));
                }
                Assert.GreaterOrEqual(Math.Max(g.Total(0), g.Total(1)), target);
                Assert.AreNotEqual(g.Total(0), g.Total(1));
                Assert.AreEqual(g.Total(0) > g.Total(1) ? 0 : 1, g.Winner);
                Assert.Greater(hands + 1, 0);
            }
        }
    }
}
