using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Game;

namespace Okey.Tests
{
    // Çay ısmarla: sipariş, teslim, yeme ve hesap.
    public class TreatTests
    {
        sealed class Output : IMatchOutput
        {
            public float Now { get; set; } = 10;
            public readonly Dictionary<ulong, Snapshot> views = new();
            public readonly List<GameEvent> events = new();
            public readonly List<string> notices = new();
            public void Deliver(ulong id, Snapshot state) => views[id] = state;
            public void Notify(ulong id, string message) => notices.Add(message);
            public void Log(string message) { }
            public void Animate(GameEvent action) => events.Add(action);
            public void Drop(ulong id) { }
        }

        Output seen;
        Match match;
        Chair[] Chairs => seen.views[0].chairs;

        void Open(int game = RoomRules.Okey)
        {
            seen = new Output();
            match = new Match(seen, RuleMode.Strict, Difficulty.Normal, new Random(4), new RoomRules { Game = game });
            Assert.True(match.Join(0, "Ali", 0));
            Assert.True(match.Join(1, "Veli", 1));
            match.Handle(0, new Command { kind = Intent.Start });
        }

        void Order(int from, int item, int to) => match.Handle(from, new Command { kind = Intent.Treat, value = item, seat = to });
        int Seat(ulong id) => seen.views[id].me;

        [Test]
        public void CoffeeWaitsForCemalAndIsDrunkInSips()
        {
            Open();
            int me = Seat(0), friend = Seat(1);
            Order(0, 1, friend);
            Assert.AreEqual(2, Chairs[friend].coming);
            Assert.AreEqual(0, Chairs[friend].treat, "Cemal Dayı daha gelmedi");
            match.Handle(0, new Command { kind = Intent.ServeTea, seat = friend, value = -1 });
            Assert.AreEqual(0, Chairs[friend].coming);
            Assert.AreEqual(2, Chairs[friend].treat);
            Assert.AreEqual(2, Chairs[friend].bite);
            Assert.AreEqual("Ali", seen.events.Last(e => e.Kind == EventKind.TreatServed).Message);
            match.Handle(friend, new Command { kind = Intent.Prop, value = (int)PropState.Treat });
            Assert.AreEqual(1, Chairs[friend].bite);
            match.Handle(friend, new Command { kind = Intent.Prop, value = (int)PropState.Treat });
            Assert.AreEqual(1, Chairs[friend].bite, "yudumların arasında nefes payı var");
            seen.Now += Match.BiteGap + .1f;
            match.Handle(friend, new Command { kind = Intent.Prop, value = (int)PropState.Treat });
            Assert.AreEqual(0, Chairs[friend].bite);
            Assert.AreEqual(PropState.Rest, Chairs[friend].prop);
            seen.Now += Match.PlateStay + 1;
            match.Tick(false);
            Assert.AreEqual(0, Chairs[friend].treat, "boş fincan kalkar");
            Assert.AreEqual(0, Chairs[me].treat);
        }

        [Test]
        public void TableTreatReachesEveryoneWithoutCemal()
        {
            Open();
            int me = Seat(0);
            Order(0, 2, -1);
            Assert.AreEqual(3, Chairs.Count(c => c.coming == 3));
            Assert.AreEqual(0, Chairs[me].coming);
            for (int i = 0; i < 80; i++) { seen.Now += 1; match.Tick(false); }
            Assert.AreEqual(0, Chairs.Count(c => c.coming > 0));
            Assert.AreEqual(3, seen.events.Count(e => e.Kind == EventKind.TreatServed));
            Assert.AreEqual(2, Chairs[Seat(1)].bite, "insanın tatlısını kimse yemez");
        }

        [Test]
        public void TeaFillsTheGlassAndBadOrdersAreRefused()
        {
            Open();
            int me = Seat(0), friend = Seat(1);
            Order(0, 0, me);
            Order(0, 9, friend);
            Order(0, -1, friend);
            Assert.AreEqual(0, Chairs.Count(c => c.coming > 0));
            Order(friend, 0, me);
            Order(friend, 1, me);
            Assert.AreEqual(1, Chairs[me].coming, "üst üste sipariş alınmaz");
            Assert.AreEqual(1, seen.notices.Count);
            Chairs[me].sip = 90;
            match.Handle(0, new Command { kind = Intent.ServeTea, seat = me, value = -1 });
            Assert.AreEqual(0, Chairs[me].sip);
            Assert.AreEqual(0, Chairs[me].treat);
        }

        [Test]
        public void CasinoWalletPaysTheBill()
        {
            Open(RoomRules.Blackjack);
            int me = Seat(0);
            int before = Chairs[me].wallet;
            Order(0, 3, Seat(1));
            Assert.AreEqual(before - Treats.All[3].Price, Chairs[me].wallet);
        }
    }
}
