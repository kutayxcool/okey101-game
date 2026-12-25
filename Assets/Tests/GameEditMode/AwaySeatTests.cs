using System;
using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Game.Tests
{
    // Bağlantısı kopan oyuncunun koltuğu: bekler, sahibine geri verilir, süre dolunca ya da kendi kalkınca bota geçer.
    public class AwaySeatTests
    {
        sealed class Output : IMatchOutput
        {
            public float Now { get; set; } = 1;
            public readonly Dictionary<ulong, Snapshot> Views = new();
            public readonly List<ulong> Dropped = new();
            public void Deliver(ulong id, Snapshot state) => Views[id] = UnityEngine.JsonUtility.FromJson<Snapshot>(UnityEngine.JsonUtility.ToJson(state));
            public void Animate(GameEvent action) { }
            public void Notify(ulong id, string message) { }
            public void Log(string message) { }
            public void Drop(ulong id) => Dropped.Add(id);
        }

        static (Match, Output) Table(int game = RoomRules.Okey, int turn = 0)
        {
            var o = new Output();
            var m = new Match(o, RuleMode.Strict, Difficulty.Normal, new Random(5), new RoomRules { Game = game, TurnSeconds = turn });
            Assert.True(m.Join(0, "Ayla", 0, key: "a"));
            Assert.True(m.Join(1, "Bora", 1, key: "b"));
            m.Handle(0, new Command { kind = Intent.Start });
            Assert.True(o.Views[0].playing);
            return (m, o);
        }

        static Chair Bora(Output o) => Array.Find(o.Views[0].chairs, c => c.name == "Bora");

        [Test]
        public void SeatWaitsAndKeepsTheHand()
        {
            var (m, o) = Table();
            var rack = (int[])o.Views[1].rack.Clone();
            m.Leave(1);
            Assert.False(Bora(o).bot);
            Assert.AreEqual((int)Match.SeatWait, Bora(o).away);
            o.Now += 20;
            m.Tick(false);
            Assert.AreEqual((int)Match.SeatWait - 20, Bora(o).away);
            Assert.True(m.Join(7, "Bora", 1, key: "b"));
            Assert.AreEqual(0, Bora(o).away);
            CollectionAssert.AreEqual(rack, o.Views[7].rack);
        }

        [Test]
        public void BotTakesOverWhenTheWaitEnds()
        {
            var (m, o) = Table();
            m.Leave(1);
            o.Now += Match.SeatWait + .1f;
            m.Tick(false);
            Assert.True(Bora(o).bot);
            Assert.AreEqual(0, Bora(o).away);
            Assert.True(m.Join(9, "Bora", 1, key: "b"), "süre dolsa da geri dönülür");
            Assert.False(Bora(o).bot);
        }

        [Test]
        public void SayingGoodbyeFreesTheSeatAtOnce()
        {
            var (m, o) = Table();
            m.Bye(1);
            m.Leave(1);
            Assert.True(Bora(o).bot);
        }

        [Test]
        public void HostMayStopWaiting()
        {
            var (m, o) = Table();
            m.Leave(1);
            m.Handle(0, new Command { kind = Intent.StopWaiting });
            Assert.True(Bora(o).bot);
        }

        [Test]
        public void StaleConnectionGivesWayOnlyToItsOwner()
        {
            var (m, o) = Table();
            Assert.False(m.Join(5, "Bora", 1, key: "x"));
            Assert.False(m.Join(5, "Bora", 1));
            Assert.True(m.Join(5, "Bora", 1, key: "b"));
            CollectionAssert.AreEqual(new ulong[] { 1 }, o.Dropped);
            m.Leave(1); // eski bağlantının geç gelen kopuşu koltuğu boşaltmaz
            Assert.AreEqual(0, Bora(o).away);
            Assert.False(Bora(o).bot);
        }

        [Test]
        public void SomeoneElseCannotSitWhileTheOwnerIsExpected()
        {
            var (m, o) = Table();
            m.Leave(1);
            Assert.False(m.Join(5, "Bora", 1, key: "x"));
            o.Now += Match.SeatWait + 1;
            m.Tick(false);
            Assert.True(m.Join(5, "Bora", 1, key: "x"));
        }

        [Test]
        public void PatienceRunsOut()
        {
            var (m, o) = Table();
            ulong id = 1;
            int waits = 0;
            for (int i = 0; i < 6; i++)
            {
                m.Leave(id);
                if (Bora(o).bot) break;
                waits++;
                o.Now += Match.SeatWait - 5;
                m.Tick(false);
                id = (ulong)(10 + i);
                Assert.True(m.Join(id, "Bora", 1, key: "b"));
            }
            Assert.AreEqual(3, waits);
        }

        [TestCase(RoomRules.Okey)]
        [TestCase(RoomRules.Pisti)]
        [TestCase(RoomRules.Dama)]
        [TestCase(RoomRules.Batak)]
        [TestCase(RoomRules.Blackjack)]
        public void EveryTableWaitsThenMovesOn(int game)
        {
            var (m, o) = Table(game, 15);
            m.Leave(1);
            Assert.False(Bora(o).bot);
            for (int i = 0; i < 200; i++) { o.Now += .25f; m.Tick(false); }
            Assert.True(Bora(o).bot);
        }
    }
}
