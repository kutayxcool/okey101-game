using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Party;
using Okey.Game;

namespace Okey.Tests
{
    /// <summary>Eğlence masalarının sunucu tarafı: komutlar ulaşır, gizli bilgi gitmez, ortadaki para eksiksiz dağılır.</summary>
    public class PartyTableTests
    {
        sealed class Output : IMatchOutput
        {
            public float Now { get; set; }
            public Snapshot View;
            public readonly List<string> Notices = new();
            public void Deliver(ulong id, Snapshot state) { if (id == 0) View = state; }
            public void Notify(ulong id, string message) => Notices.Add(message);
            public void Log(string message) { }
            public void Animate(GameEvent action) { }
            public ParlorInfo P => View.parlor;
        }

        static Match Table(Output seen, int game, int stake = 600, int seed = 11)
        {
            var table = new Match(seen, RuleMode.Strict, Difficulty.Easy, new Random(seed), new RoomRules { Game = game, Stake = stake });
            Assert.True(table.Join(0, "A", 0));
            table.Handle(0, new Command { kind = Intent.Start });
            Assert.AreEqual(RoomRules.SeatsFor(game), seen.View.chairs.Count(c => c.name != null));
            return table;
        }

        static void Pass(Output seen, Match table, float seconds, float step = .1f)
        {
            for (float t = 0; t < seconds; t += step) { seen.Now += step; table.Tick(false); }
        }

        static void Send(Match table, Intent kind, int value = 0, int[] ids = null) => table.Handle(0, new Command { kind = kind, value = value, ids = ids });

        // Kasalar yalnız masadakiler arasında el değiştirir.
        static long Money(Output seen) => seen.View.chairs.Where(c => c.name != null).Sum(c => (long)c.wallet) + seen.P.pot;

        [Test]
        public void TombalaPaysRowsAtOnceAndTheRestToTombala()
        {
            var seen = new Output();
            var table = Table(seen, RoomRules.Tombala);
            long all = Money(seen);
            Assert.AreEqual(3600, seen.P.pot);
            Assert.AreEqual(6 * 27, seen.P.card.Length);
            int own = seen.P.card.Take(27).First(x => x > 0);
            Send(table, Intent.PartyMark, own);
            Assert.AreEqual(0, seen.P.marks[Array.IndexOf(seen.P.card, own)], "Çekilmemiş sayı kapanmaz");
            for (int i = 0; i < 6000 && seen.P.winners.Length == 0; i++)
            {
                foreach (int x in seen.P.drawn) { int at = Array.IndexOf(seen.P.card, x, 0, 27); if (at >= 0 && seen.P.marks[at] == 0) Send(table, Intent.PartyMark, x); }
                if (seen.P.scores[0] > seen.P.prizes.Count(p => p >= 0)) Send(table, Intent.PartyClaim);
                Pass(seen, table, .1f);
                Assert.AreEqual(all, Money(seen));
            }
            Assert.AreEqual(1, seen.P.winners.Length);
            Pass(seen, table, 1);                          // tombalanın payı bir sonraki adımda ödenir
            Assert.AreEqual(0, seen.P.pot);
            Assert.True(seen.P.prizes.All(p => p >= 0), "Üç ödül de sahibini bulur");
            var split = TombalaGame.Split(3600);
            for (int s = 0; s < 6; s++)
            {
                int start = s == 0 ? StakeLedger.DefaultStartingWallet : ParlorHost.BotBank;
                int won = Enumerable.Range(0, 3).Where(k => seen.P.prizes[k] == s).Sum(k => split[k]);
                Assert.AreEqual(start - 600 + won, seen.View.chairs[s].wallet, $"Koltuk {s}");
            }
        }

        [Test]
        public void KizmaPlaysToTheEndByCommands()
        {
            var seen = new Output();
            var table = Table(seen, RoomRules.KizmaBirader);
            long all = Money(seen);
            int rolls = 0;
            for (int i = 0; i < 60000 && seen.P.winners.Length == 0; i++)
            {
                if (seen.P.turnSeat == 0)
                {
                    if (seen.P.stage == 0) { Send(table, Intent.DiceRoll); rolls++; }
                    else Send(table, Intent.PartyMove, seen.P.legal[0]);
                }
                else Assert.IsEmpty(seen.P.legal, "Başkasının hamleleri gönderilmez");
                Pass(seen, table, .2f);
            }
            Assert.AreEqual(1, seen.P.winners.Length);
            Assert.Greater(rolls, 3);
            Assert.AreEqual(2, seen.P.scores[seen.P.winners[0]]);
            Assert.AreEqual(all, Money(seen));
        }

        [Test]
        public void BlofHidesHandsAndThePileUntilCalled()
        {
            var seen = new Output();
            var table = Table(seen, RoomRules.Blof);
            long all = Money(seen);
            Assert.AreEqual(13, seen.P.hand.Length);
            Assert.AreEqual(52, seen.P.handCounts.Sum() + seen.P.stock);
            int turns = 0;
            for (int i = 0; i < 40000 && seen.P.winners.Length == 0; i++)
            {
                var p = seen.P;
                Assert.AreEqual(p.handCounts[0], p.hand.Length);
                if (p.stock > 0 && p.caller < 0) Assert.IsEmpty(p.shown, "Kapalı kart görünmez");
                if (p.turnSeat == 0)
                {
                    if (p.rank <= 0) { Send(table, Intent.PartyLay, BlofGame.RankOf(p.hand[0]), new[] { p.hand[0] }); turns++; }
                    else if (i % 3 == 0) { Send(table, Intent.PartyCall); turns++; }
                    else { Send(table, Intent.PartyPass); turns++; }
                }
                Pass(seen, table, .2f);
            }
            Assert.AreEqual(1, seen.P.winners.Length);
            Assert.Greater(turns, 2);
            Assert.AreEqual(all, Money(seen));
        }

        [Test]
        public void ArmWrestlingTakesPressesAndPaysTheWinner()
        {
            var seen = new Output();
            var table = Table(seen, RoomRules.BilekGuresi, 1000);
            float next = 0;
            for (int i = 0; i < 4000 && seen.P.winners.Length == 0; i++)
            {
                if (seen.P.clocks[1] <= 0 && seen.Now >= next) { Send(table, Intent.PartyPush, 0); next = seen.Now + .4f; }
                Pass(seen, table, .05f, .05f);
            }
            CollectionAssert.AreEqual(new[] { 0 }, seen.P.winners, "Hep tam ortada basan kazanır");
            Assert.AreEqual(BilekGame.Rounds, seen.P.scores[0]);
            Assert.AreEqual(StakeLedger.DefaultStartingWallet + 1000, seen.View.chairs[0].wallet);
        }

        [Test]
        public void SeaBattleHidesTheRivalFleetUntilItSinks()
        {
            var seen = new Output();
            var table = Table(seen, RoomRules.AmiralBatti);
            Assert.AreEqual(0, seen.P.stage);
            var bad = new[] { 0, 0, 0, 0, 0 };
            Send(table, Intent.PartyPlace, 0, bad);
            Assert.False(seen.P.ready[0], "Üst üste gemi dizilmez");
            var mine = AmiralGame.Shuffle(new Random(3));
            Send(table, Intent.PartyPlace, 0, mine);
            Assert.True(seen.P.ready[0]);
            CollectionAssert.AreEqual(mine, seen.P.fleet);
            Pass(seen, table, 7);
            Assert.AreEqual(1, seen.P.stage);
            int cell = 0;
            for (int i = 0; i < 40000 && seen.P.winners.Length == 0; i++)
            {
                for (int k = 0; k < 5; k++)
                    Assert.AreEqual(seen.P.wrecks[k] >= 0, seen.P.wrecks[k] >= 0 && seen.P.enemy[seen.P.wrecks[k] / 2] == 3, "Batmayan gemi gönderilmez");
                if (seen.P.turnSeat == 0)
                {
                    while (cell < 99 && seen.P.enemy[cell] != 0) cell++;
                    Send(table, Intent.PartyShoot, cell);
                }
                Pass(seen, table, .2f);
            }
            Assert.AreEqual(1, seen.P.winners.Length);
            Assert.AreEqual(0, seen.P.scores[1 - seen.P.winners[0]]);
            Assert.True(seen.P.wrecks.All(w => w >= 0), "Maç bitince bütün gemiler açılır");
        }
    }
}
