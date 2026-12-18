using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Game;

namespace Okey.Tests
{
    public class MatchTests
    {
        sealed class Output : IMatchOutput
        {
            public float Now { get; set; }
            public readonly Dictionary<ulong, Snapshot> views = new();
            public readonly List<EventKind> events = new();
            public readonly List<ulong> errors = new();
            public void Deliver(ulong id, Snapshot state) => views[id] = state;
            public void Notify(ulong id, string message) => errors.Add(id);
            public void Log(string message) { }
            public void Animate(GameEvent action) => events.Add(action.Kind);
        }

        Output output;
        Match match;
        [SetUp]
        public void Connect()
        {
            output = new Output();
            match = new Match(output, RuleMode.Strict, Difficulty.Normal, new Random(1234));
            Assert.True(match.Join(0, "A", 0));
            Assert.True(match.Join(1, "B", 1));
            Assert.False(match.Join(2, "B", 2));
            match.Handle(1, new Command { kind = Intent.Start });
            Assert.False(output.views[0].playing);
            match.Handle(0, new Command { kind = Intent.Start });
            Assert.AreEqual(2, output.views[0].chairs.Count(c => c.bot));
        }

        [Test]
        public void HiddenPicksSelectionsAndRackMoves()
        {
            var first = output.views[0].rack;
            var second = output.views[1].rack;
            Assert.IsEmpty(first.Intersect(second).Where(id => id >= 0));
            match.Handle(1, new Command { kind = Intent.Pick, value = first[0] });
            CollectionAssert.AreEqual(new ulong[] { 1 }, output.errors);
            match.Handle(0, new Command { kind = Intent.Pick, value = first[2] });
            Assert.AreEqual(first[2], output.views[0].held);
            Assert.AreEqual(-1, output.views[1].held);
            Assert.AreEqual(2, output.views[1].chairs[0].heldSlot);
            var ids = new[] { first[2], first[3] };
            match.Handle(0, new Command { kind = Intent.Select, ids = ids });
            Assert.AreEqual(12, output.views[1].chairs[0].selected);
            match.Handle(0, new Command { kind = Intent.MoveRack, value = 28, ids = ids });
            CollectionAssert.AreEqual(ids, output.views[0].rack.Skip(28));
            CollectionAssert.AreEqual(second, output.views[1].rack);
            match.Handle(0, new Command { kind = Intent.Prop, value = 1 });
            match.Handle(0, new Command { kind = Intent.Prop, value = 2 });
            Assert.AreEqual(PropState.TeaMouth, output.views[1].chairs[0].prop);
        }

        [Test]
        public void PropsAreExclusiveAndOnlyValidChangesReachBothPlayers()
        {
            void Send(PropState state, bool accepted = true)
            {
                output.views.Clear();
                match.Handle(1, new Command { kind = Intent.Prop, value = (int)state });
                Assert.AreEqual(accepted ? 2 : 0, output.views.Count);
                foreach (var view in output.views.Values)
                {
                    Assert.AreEqual(state, view.chairs[1].prop);
                    Assert.AreEqual(PropState.Rest, view.chairs[0].prop);
                }
            }

            Send(PropState.TeaMouth, false);
            Send(PropState.TeaHand);
            Send(PropState.CigaretteHand, false);
            Send(PropState.CigaretteMouth, false);
            Send(PropState.Rest);
            Send(PropState.CigaretteHand);
            Send(PropState.CigaretteMouth);
            Send((PropState)99, false);
            Send(PropState.TeaHand, false);
            Send(PropState.CigaretteHand);
            match.Leave(1);
            Assert.AreEqual(PropState.Rest, output.views[0].chairs[1].prop);
        }

        [Test]
        public void TeaLevelSurvivesPausesAndRefillsOnlyAfterSpoonClink()
        {
            void Send(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });
            Send(PropState.TeaHand);
            Send(PropState.TeaMouth);
            output.Now = 3;
            Send(PropState.TeaHand);
            Assert.AreEqual(30, output.views[1].chairs[0].sip);
            output.Now = 6;
            Send(PropState.TeaMouth);
            match.Leave(1);
            output.Now = 8;
            Assert.True(match.Join(3, "B", 1));
            Assert.AreEqual(50, output.views[3].chairs[0].sip);
            output.Now = 30;
            Send(PropState.TeaHand);
            Assert.AreEqual(Chair.Empty, output.views[3].chairs[0].sip);
            // Returning empty glass to saucer keeps it empty until clinking spoon to call çaycı!
            Send(PropState.Rest);
            Assert.AreEqual(Chair.Empty, output.views[3].chairs[0].sip);
            Send(PropState.TeaClink);
            Assert.AreEqual(PropState.TeaClink, output.views[3].chairs[0].prop);
            output.Now = 32;
            match.Tick(false);
            Assert.AreEqual(PropState.Rest, output.views[3].chairs[0].prop);
            Assert.Zero(output.views[3].chairs[0].sip);
        }

        [Test]
        public void RejoinReclaimsSameRack()
        {
            var rack = output.views[1].rack;
            match.Leave(1);
            Assert.True(output.views[0].chairs[1].bot);
            Assert.False(match.Join(2, "C", 0));
            Assert.True(match.Join(3, "B", 2));
            Assert.False(output.views[0].chairs[1].bot);
            Assert.AreEqual(1, output.views[3].me);
            CollectionAssert.AreEqual(rack, output.views[3].rack);
        }

        [Test]
        public void TwoHumansTwoBotsFinishAndRestart()
        {
            var dealer = output.views[0].dealer;
            for (int step = 0; step < 300 && output.views[0].phase != Phase.HandEnd; step++)
            {
                int s = output.views[0].turn;
                if (s < 2)
                {
                    var view = output.views[(ulong)s];
                    if (view.phase == Phase.MustDraw) match.Handle(s, new Command { kind = Intent.DrawStack });
                    int tile = output.views[(ulong)s].rack.First(i => i >= 0);
                    match.Handle(s, new Command { kind = Intent.Pick, value = tile });
                    match.Handle(s, new Command { kind = Intent.Discard });
                }
                output.Now += 2.1f;
                match.Tick(false);
            }
            var end = output.views[0];
            Assert.GreaterOrEqual(end.turns, 4);
            Assert.AreEqual(end.turns, output.events.Count(e => e == EventKind.Discard));
            Assert.AreEqual(end.turns, output.views[1].turns);
            Assert.AreEqual(Phase.HandEnd, end.phase);
            Console.WriteLine($"In-process match: humans=2 bots=2 turns={end.turns} phase={end.phase}");
            match.Tick(false);
            match.Handle(0, new Command { kind = Intent.ConfirmEnd });
            Assert.False(output.views[1].finalized);
            match.Handle(1, new Command { kind = Intent.ConfirmEnd });
            Assert.True(output.views[0].finalized);
            output.Now += 9;
            match.Tick(false);
            Assert.AreEqual(Phase.HandEnd, output.views[0].phase);
            output.Now += 1;
            match.Tick(false);
            Assert.AreEqual((dealer + 1) % 4, output.views[0].dealer);
            Assert.AreEqual(0, output.views[1].turns);
        }

        [Test]
        public void CigaretteBurnsDownThenRefillsFromPackAndLightsWithLighter()
        {
            void Send(PropState state) => match.Handle(0, new Command { kind = Intent.Prop, value = (int)state });

            // Pick up lit cigarette and inhale until it burns out.
            Send(PropState.CigaretteHand);
            Send(PropState.CigaretteMouth);
            output.Now = 3f;
            Send(PropState.CigaretteHand);
            Assert.AreEqual(30, output.views[1].chairs[0].cig);
            Assert.True(output.views[1].chairs[0].cigLit);

            // Inhale remaining length (15s total) -> burns out and automatically stubs out to Rest.
            Send(PropState.CigaretteMouth);
            output.Now = 16f;
            match.Tick(false);
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Assert.AreEqual(Chair.CigEmpty, output.views[1].chairs[0].cig);

            // Cannot pick up finished stub from ashtray.
            output.views.Clear();
            Send(PropState.CigaretteHand);
            Assert.AreEqual(0, output.views.Count);

            // Take fresh unlit cigarette from pack, then light with lighter on side table.
            Send(PropState.CigaretteUnlit);
            Assert.AreEqual(PropState.CigaretteUnlit, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Assert.Zero(output.views[1].chairs[0].cig);

            Send(PropState.CigaretteLighting);
            Assert.AreEqual(PropState.CigaretteLighting, output.views[1].chairs[0].prop);
            output.Now = 17.5f;
            match.Tick(false);
            Assert.AreEqual(PropState.CigaretteHand, output.views[1].chairs[0].prop);
            Assert.True(output.views[1].chairs[0].cigLit);
            Assert.Zero(output.views[1].chairs[0].cig);

            // Q on ashtray stubs it out; fresh lit cig + Q elsewhere flicks it with FlickCigarette event!
            match.Handle(0, new Command { kind = Intent.StubCigarette });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            Send(PropState.CigaretteUnlit);
            Send(PropState.CigaretteLighting);
            output.Now = 19.2f;
            match.Tick(false);
            output.events.Clear();
            match.Handle(0, new Command { kind = Intent.FlickCigarette, value = 120, x = .2f, z = 1.6f });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);
            Assert.False(output.views[1].chairs[0].cigLit);
            CollectionAssert.Contains(output.events, EventKind.FlickCigarette);
        }

        [Test]
        public void RosaryEmoteReachAndMoveMeldWorkOverMatch()
        {
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.RosaryHand });
            Assert.AreEqual(PropState.RosaryHand, output.views[1].chairs[0].prop);
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.RosaryPull });
            Assert.AreEqual(PropState.RosaryPull, output.views[1].chairs[0].prop);
            match.Handle(0, new Command { kind = Intent.Prop, value = (int)PropState.Rest });
            Assert.AreEqual(PropState.Rest, output.views[1].chairs[0].prop);

            output.events.Clear();
            output.Now = 5f;
            match.Handle(0, new Command { kind = Intent.Emote, value = 1 });
            match.Handle(0, new Command { kind = Intent.Reach, x = .6f, z = .7f });
            CollectionAssert.Contains(output.events, EventKind.Emote);
            CollectionAssert.Contains(output.events, EventKind.Reach);

            // Flip a tile face-down on rack (mask synced without leaking tile ID), then flip back face-up.
            int tile = output.views[0].rack[0];
            match.Handle(0, new Command { kind = Intent.FlipTile, value = tile });
            Assert.AreEqual(1, output.views[0].chairs[0].flippedMask & 1);
            Assert.AreEqual(1, output.views[1].chairs[0].flippedMask & 1);
            match.Handle(0, new Command { kind = Intent.FlipTile, value = tile });
            Assert.Zero(output.views[0].chairs[0].flippedMask & 1);
        }

        [Test]
        public void FreeModeMatchSyncsCustomMeldCoordinatesAndDiscardIndex()
        {
            var freeOut = new Output();
            var freeMatch = new Match(freeOut, RuleMode.Free, Difficulty.Normal, new Random(77));
            Assert.True(freeMatch.Join(0, "A", 0));
            Assert.AreEqual(RuleMode.Free, freeOut.views[0].mode);
            freeMatch.Handle(0, new Command { kind = Intent.Start });

            var tile = freeOut.views[0].rack.First(id => id >= 0);
            freeMatch.Handle(0, new Command
            {
                kind = Intent.OpenMelds,
                groups = new[] { new Group { ids = new[] { tile }, hasPos = true, x = .42f, z = -.31f } }
            });
            Assert.AreEqual(1, freeOut.views[0].table.Length);
            Assert.True(freeOut.views[0].table[0].hasPos);
            Assert.AreEqual(.42f, freeOut.views[0].table[0].x, .001f);
            // Holding a tile blocks drawing/taking a second tile until the held tile is dropped.
            int countBefore = freeOut.views[0].count;
            int holdTile = freeOut.views[0].rack.First(id => id >= 0);
            freeMatch.Handle(0, new Command { kind = Intent.Pick, value = holdTile });
            freeMatch.Handle(0, new Command { kind = Intent.DrawStack });
            Assert.AreEqual(countBefore, freeOut.views[0].count);
            freeMatch.Handle(0, new Command { kind = Intent.Drop });
            freeMatch.Handle(0, new Command { kind = Intent.DrawStack });
            Assert.AreEqual(countBefore - 1, freeOut.views[0].count);
        }
    }
}
