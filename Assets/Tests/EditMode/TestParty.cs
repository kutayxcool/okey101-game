using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Party;

namespace Okey.Tests
{
    // Tombala, Kızma Birader, Blöf, bilek güreşi ve Amiral Battı kuralları.
    public class TestParty
    {
        static bool[] All(int n) => Enumerable.Repeat(true, n).ToArray();
        static List<PartyEventKind> Kinds(PartyGame g) => g.TakeEvents().Select(e => e.Kind).ToList();

        // ---------- Tombala ----------

        [Test]
        public void TombalaCardsHaveFiveNumbersInEveryRow()
        {
            var r = new Random(3);
            for (int k = 0; k < 400; k++)
            {
                var card = TombalaGame.Card(r);
                for (int row = 0; row < 3; row++) Assert.That(card.Skip(row * 9).Take(9).Count(x => x > 0), Is.EqualTo(5));
                Assert.That(card.Where(x => x > 0).Distinct().Count(), Is.EqualTo(15));
                for (int c = 0; c < 9; c++)
                {
                    var col = Enumerable.Range(0, 3).Select(row => card[row * 9 + c]).Where(x => x > 0).ToArray();
                    Assert.That(col, Is.Not.Empty.And.Ordered);
                    foreach (int x in col) Assert.That(TombalaGame.ColumnOf(x), Is.EqualTo(c));
                }
            }
        }

        [Test]
        public void TombalaPrizesGoToTheFirstWhoShouts()
        {
            var g = new TombalaGame(new Random(5), new[] { true, true, false, true, false, false });
            Assert.That(g.Claim(0), Is.False, "boş kartla çinko olmaz");
            Assert.That(g.Muted[0], Is.EqualTo(5));
            var got = new List<int>();
            while (!g.Over)
            {
                Assert.That(g.Draw(), Is.True);
                int number = g.Drawn[^1];
                foreach (int s in new[] { 0, 1, 3 })
                {
                    Assert.That(g.Mark(s, number), Is.EqualTo(g.CardOf(s).Contains(number)));
                    if (!g.CanClaim(s)) continue;
                    int prize = g.NextPrize;
                    Assert.That(g.Claim(s), Is.True);
                    Assert.That(g.Prizes[prize], Is.EqualTo(s));
                    got.Add(s);
                }
            }
            Assert.That(got.Count, Is.EqualTo(3));
            Assert.That(g.Winners, Is.EqualTo(new[] { got[2] }));
            Assert.That(g.FullRows(got[2]), Is.EqualTo(3));
            Assert.That(g.Drawn.Distinct().Count(), Is.EqualTo(g.Drawn.Count), "taş torbaya dönmez");
        }

        [Test]
        public void TombalaRefusesNumbersThatWereNotDrawn()
        {
            var g = new TombalaGame(new Random(9), All(2));
            g.Draw();
            int hidden = g.CardOf(0).First(x => x > 0 && !g.Drawn.Contains(x));
            Assert.That(g.Mark(0, hidden), Is.False);
            Assert.That(g.Mark(0, 0), Is.False);
            Assert.That(TombalaGame.Split(1001).Sum(), Is.EqualTo(1001));
        }

        // ---------- Kızma Birader ----------

        static KizmaGame Kizma(int pawns, params int[] rolls)
        {
            var q = new Queue<int>(rolls);
            return new KizmaGame(() => q.Dequeue(), new Random(1), All(4), pawns, 0);
        }

        [Test]
        public void KizmaNeedsASixToEnterAndGivesThreeTries()
        {
            var g = Kizma(4, 1, 2, 3, 6, 4);
            Assert.That(g.Turn, Is.Zero);
            g.Roll(0); g.Roll(0);
            Assert.That(g.Turn, Is.Zero, "piyonu çıkmayan üç kez atar");
            g.Roll(0);
            Assert.That(g.Turn, Is.EqualTo(1));
            g.Roll(1);
            Assert.That(g.Moves(), Is.EqualTo(new[] { 0 }), "bekleyen piyonlar aynıdır");
            Assert.That(g.Move(1, 0), Is.True);
            Assert.That(g.Turn, Is.EqualTo(1), "altı atan bir daha atar");
            g.Roll(1);
            Assert.That(g.Move(1, 0), Is.True);
            Assert.That(g.PawnsOf(1)[0], Is.EqualTo(4));
            Assert.That(g.Turn, Is.EqualTo(2));
        }

        [Test]
        public void KizmaKicksTheRivalHome()
        {
            // Kısa oyunda birer piyon yolda başlar: 0'ın piyonu on adımda 1'in başlangıcına gelir.
            var g = Kizma(2, 5, 1, 1, 1, 5);
            g.Roll(0); g.Move(0, 0);
            g.Roll(1); g.Move(1, 0);
            g.Roll(2); g.Move(2, 0);
            g.Roll(3); g.Move(3, 0);
            g.TakeEvents();
            g.Roll(0);
            g.Move(0, 0);
            Assert.That(KizmaGame.Cell(0, g.PawnsOf(0)[0]), Is.EqualTo(10));
            Assert.That(Kinds(g), Has.None.EqualTo(PartyEventKind.Kicked), "1'in piyonu bir adım ilerlemişti");
            var h = Kizma(2, 5, 1, 1, 1, 6);
            h.Roll(0); h.Move(0, 0); h.Roll(1); h.Move(1, 0); h.Roll(2); h.Move(2, 0); h.Roll(3); h.Move(3, 0); h.TakeEvents();
            h.Roll(0);
            Assert.That(h.Move(0, 0), Is.True);
            Assert.That(Kinds(h), Does.Contain(PartyEventKind.Kicked));
            Assert.That(h.PawnsOf(1), Is.EqualTo(new[] { KizmaGame.Yard, KizmaGame.Yard }));
            Assert.That(h.Turn, Is.Zero, "altı atmıştı");
        }

        [Test]
        public void KizmaGamesEndAndOnlyFinishedPawnsWin([Values(2, 4)] int pawns)
        {
            var r = new Random(11);
            for (int k = 0; k < 40; k++)
            {
                var g = new KizmaGame(() => r.Next(1, 7), r, new[] { true, k % 2 == 0, true, true }, pawns);
                int steps = 0;
                while (!g.Over && steps++ < 20000)
                {
                    KizmaBot.Act(g, g.Turn, k % 3, r);
                    var on = Enumerable.Range(0, 4).SelectMany(s => g.PawnsOf(s).Select(p => KizmaGame.Cell(s, p))).Where(c => c >= 0).ToArray();
                    Assert.That(on.Distinct().Count(), Is.EqualTo(on.Length), "bir hanede tek piyon durur");
                }
                Assert.That(g.Over, Is.True);
                Assert.That(g.Done(g.Winners[0]), Is.EqualTo(pawns));
            }
        }

        // ---------- Blöf ----------

        [Test]
        public void BlofDealsEveryCardAndKeepsThem()
        {
            foreach (int n in new[] { 2, 3, 4 })
            {
                var r = new Random(n);
                for (int k = 0; k < 60; k++)
                {
                    var g = new BlofGame(r, All(n));
                    int steps = 0, swept = 0, before;
                    while (!g.Over && steps++ < 4000)
                    {
                        before = Total(g);
                        BlofBot.Act(g, g.Turn, k % 3, r);
                        swept += before - Total(g);
                    }
                    Assert.That(g.Over, Is.True);
                    Assert.That(g.Count(g.Winners[0]), Is.Zero, "kazananın eli boştur");
                    Assert.That(Total(g) + swept, Is.EqualTo(52));
                }
            }
            static int Total(BlofGame g) => g.PileCount + Enumerable.Range(0, g.Seats).Sum(g.Count);
        }

        [Test]
        public void BlofCallerTakesThePileWhenTheCardsAreTrue()
        {
            var g = new BlofGame(new Random(4), All(4), 0);
            var hand = g.Hand(0);
            int rank = BlofGame.RankOf(hand[0]);
            Assert.That(g.Lay(0, new[] { hand[0] }, 0), Is.False, "sayı söylenmeden tur açılmaz");
            Assert.That(g.Lay(0, new[] { hand[0] }, rank), Is.True);
            Assert.That(g.Call(0), Is.False);
            Assert.That(g.Call(1), Is.True);
            Assert.That(g.ShownTrue, Is.True);
            Assert.That((g.Count(1), g.PileCount, g.Turn), Is.EqualTo((14, 0, 0)), "doğru söyleyen yeni turu açar");
        }

        [Test]
        public void BlofLiarTakesThePile()
        {
            var g = new BlofGame(new Random(4), All(4), 0);
            var hand = g.Hand(0);
            int lie = Enumerable.Range(1, 13).First(x => x != BlofGame.RankOf(hand[0]));
            g.Lay(0, new[] { hand[0] }, lie);
            g.Lay(1, g.Hand(1).Take(2).ToArray(), 0);
            Assert.That(g.PileCount, Is.EqualTo(3));
            bool honest = g.Rank == lie;
            Assert.That(honest, Is.True, "tur boyunca aynı sayı geçerlidir");
            g.Pass(2); g.Pass(3);
            Assert.That(g.Turn, Is.Zero);
            g.Call(0);
            Assert.That(g.PileCount, Is.Zero);
            Assert.That(g.Shown.Length, Is.EqualTo(2), "yalnız son atılanlar açılır");
        }

        [Test]
        public void BlofPileIsSweptWhenEveryonePasses()
        {
            var g = new BlofGame(new Random(6), All(3), 1);
            int extra = g.PileCount;
            Assert.That(extra, Is.EqualTo(1), "üç kişide bir kart artar");
            g.Lay(1, g.Hand(1).Take(1).ToArray(), 5);
            Assert.That(g.Pass(2), Is.True);
            Assert.That(g.Pass(0), Is.True);
            Assert.That((g.PileCount, g.Turn, g.Opening), Is.EqualTo((0, 1, true)));
            Assert.That(g.Pass(1), Is.False, "turu açan pas geçemez");
        }

        // ---------- Bilek güreşi ----------

        [Test]
        public void ArmWrestlingRewardsGoodTiming()
        {
            var g = new BilekGame(new Random(2));
            Assert.That(g.Push(0, 0), Is.False, "geri sayım bitmeden basılmaz");
            for (int i = 0; i < 80; i++) g.Step(.05);
            Assert.That(g.Push(0, 0), Is.True);
            Assert.That(g.Lean, Is.GreaterThan(10));
            Assert.That(g.Push(0, 0), Is.False, "art arda basılmaz");
            double lean = g.Lean, zone = g.Zone(0);
            Assert.That(zone, Is.LessThan(g.Zone(1)), "her itişte dilim daralır");
            Assert.That(g.Push(1, .9), Is.True);
            Assert.That(g.Lean, Is.EqualTo(lean), "kaçıran itemez");
            Assert.That(g.Power[1], Is.LessThan(1));
        }

        [Test]
        public void ArmWrestlingEndsAndTheStrongerWins()
        {
            var r = new Random(8);
            int wins = 0;
            for (int k = 0; k < 60; k++)
            {
                var g = new BilekGame(r);
                BilekBot a = new BilekBot(3, r), b = new BilekBot(1, r);
                double time = 0;
                while (!g.Over) { g.Step(.05); time += .05; a.Tick(g, 0); b.Tick(g, 1); Assert.That(time, Is.LessThan(150)); }
                Assert.That(g.Won.Max(), Is.EqualTo(BilekGame.Rounds));
                if (g.Winners[0] == 0) wins++;
            }
            Assert.That(wins, Is.GreaterThan(48));
        }

        // ---------- Amiral Battı ----------

        [Test]
        public void FleetsNeverTouch()
        {
            var r = new Random(13);
            for (int k = 0; k < 200; k++)
            {
                var spots = AmiralGame.Shuffle(r);
                Assert.That(AmiralGame.Valid(spots), Is.True);
                Assert.That(Enumerable.Range(0, 5).SelectMany(i => AmiralGame.CellsOf(i, spots[i])).Distinct().Count(), Is.EqualTo(17));
            }
            // 5'li ile 4'lü alt alta: değer.
            Assert.That(AmiralGame.Valid(new[] { 0, 20, 60 * 2, 80 * 2, 99 * 2 }), Is.False);
            Assert.That(AmiralGame.Valid(new[] { 7 * 2, 40 * 2, 60 * 2, 80 * 2, 28 * 2 }), Is.False, "denizden taşar");
        }

        [Test]
        public void ShipsAreHiddenUntilTheySink()
        {
            var g = new AmiralGame(new Random(3));
            // Gemiler yatay: 0, 2, 4, 6, 8. satırların başında.
            var fleet = new[] { 0, 20 * 2, 40 * 2, 60 * 2, 80 * 2 };
            Assert.That(g.Shoot(0, 0), Is.False);
            Assert.That(g.Place(0, fleet) && g.Place(1, fleet), Is.True);
            int s = g.Turn, o = 1 - s;
            Assert.That(g.Face(o), Has.All.Zero, "atılmadan hiçbir şey görünmez");
            Assert.That(g.Shoot(s, 80), Is.True);
            Assert.That((g.Face(o)[80], g.Turn), Is.EqualTo((2, s)), "vuran bir daha atar");
            Assert.That(g.Shoot(s, 81), Is.True);
            Assert.That(g.Face(o)[80], Is.EqualTo(3), "iki hücrelik gemi battı");
            Assert.That(g.Face(o)[70], Is.EqualTo(1), "batan geminin çevresi açılır");
            Assert.That(g.Shoot(s, 70), Is.False);
            Assert.That(g.Shoot(s, 99), Is.True);
            Assert.That(g.Turn, Is.EqualTo(o), "karavana sırayı verir");
            Assert.That((g.Left(o), g.Left(s)), Is.EqualTo((4, 5)));
        }

        [Test]
        public void AdmiralBotsFinishTheGame()
        {
            var r = new Random(21);
            for (int k = 0; k < 30; k++)
            {
                var g = new AmiralGame(r);
                AmiralBot.Act(g, 0, k % 3, r);
                AmiralBot.Act(g, 1, 2, r);
                for (int i = 0; i < 220 && !g.Over; i++) AmiralBot.Act(g, g.Turn, g.Turn == 0 ? k % 3 : 2, r);
                Assert.That(g.Over, Is.True);
                Assert.That(g.Left(1 - g.Winners[0]), Is.Zero);
            }
        }
    }
}
