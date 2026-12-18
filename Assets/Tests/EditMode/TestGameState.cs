using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public class TestGameState
    {
        // Script the Fisher-Yates choices, keeping the production deal and all 106 physical tiles.
        // Seat 0 starts. Black 13 is the indicator and black 1 (78/79) is wild.
        private sealed class DealRandom : Random
        {
            private readonly Queue<int> choices = new();

            public DealRandom(int[] first, int[] second)
            {
                var deck = Enumerable.Range(0, 106).ToArray();
                var rest = deck.Except(first.Concat(second).Append(102)).ToArray();
                int fill = 22 - first.Length;
                var target = new[] { 102 }.Concat(first).Concat(rest.Take(fill))
                    .Concat(second).Concat(rest.Skip(fill)).ToArray();
                choices.Enqueue(3);
                for (int i = 105; i > 0; i--)
                {
                    int j = Array.IndexOf(deck, target[i]);
                    choices.Enqueue(j);
                    (deck[i], deck[j]) = (deck[j], deck[i]);
                }
            }

            public override int Next(int maxValue) => choices.Dequeue();
        }

        private static GameState Deal(int[] second, int discard = 100, RuleMode mode = RuleMode.Strict,
            params int[] extra)
        {
            var game = new GameState(new DealRandom(extra.Append(discard).ToArray(), second), mode);
            Ok(game.Discard(0, discard));
            return game;
        }

        private static void Ok(Result r) => Assert.True(r.Ok, r.Message);
        private static void Reject(Result r)
        {
            Assert.False(r.Ok);
            Assert.IsNotEmpty(r.Message);
        }

        private static int[][] Runs(params int[] starts) =>
            starts.Select(i => new[] { i, i + 2, i + 4 }).ToArray();

        private static int[] Flatten(int[][] groups) => groups.SelectMany(g => g).ToArray();

        private static void NextTurn(GameState game)
        {
            int s = game.Turn;
            if (game.Phase == Phase.MustDraw) Ok(game.DrawFromStack(s));
            var v = game.View(s);
            Ok(game.Discard(s, v.Hand.First(t => !t.IsJoker(v.Okey)).Id));
        }

        [Test]
        public void SeededDealAndTurnOrder()
        {
            var game = new GameState(123);
            int s = game.Turn;
            var v = game.View(s);
            Assert.AreEqual((v.Dealer + 1) % 4, s);
            Assert.AreEqual(20, v.StackCount);
            CollectionAssert.AreEqual(v.Hand, new GameState(123).View(s).Hand);
            for (int i = 0; i < 4; i++) Assert.AreEqual(i == s ? 22 : 21, v.Seats[i].Count);
            Reject(game.DrawFromStack(s));
            Reject(game.Discard(v.Next, v.Hand.First().Id));
            Reject(game.OpenMelds(s, Runs(0)));
            int id = v.Hand.First().Id;
            Ok(game.Discard(s, id));
            Assert.AreEqual(v.Next, game.Turn);
            Reject(game.Discard(v.Next, id));
            Reject(game.DrawFromStack(s));
            Ok(game.DrawFromStack(v.Next));
            Reject(game.TakeDiscard(v.Next));
            Reject(game.DrawFromStack(v.Next));
        }

        [Test]
        public void RackAndPrivateEvents()
        {
            var game = new GameState(9);
            int s = (game.Turn + 1) % 4;
            var tile = game.View(s).Hand.First();
            Ok(game.Pick(s, tile.Id));
            Assert.AreEqual(tile, game.View(s).Held);
            Assert.Null(game.View(game.Turn).Held);
            Assert.True(game.View(game.Turn).Seats[s].Holding);
            Reject(game.MoveRackTile(s, tile.Id, 2, 0));
            Ok(game.MoveRackTile(s, tile.Id, 1, 14));
            var copy = game.View(s);
            Assert.AreEqual(tile, copy.Rack[29]);
            copy.Rack[29] = null;
            Assert.True(game.View(game.Turn).Seats[s].Occupied[29]);
            NextTurn(game);
            Ok(game.DrawFromStack(s));
            var kinds = new List<EventKind>();
            while (game.TryDequeue(out var e))
            {
                kinds.Add(e.Kind);
                if (e.Kind != EventKind.Discard && e.Kind != EventKind.Deal) Assert.Null(e.TileId);
            }
            CollectionAssert.Contains(kinds, EventKind.Draw);
            CollectionAssert.Contains(kinds, EventKind.Pick);
        }

        [Test]
        public void TakenMustBeUsedOnce()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs), 90);
            Ok(game.TakeDiscard(1));
            var v = game.View(1);
            Assert.AreEqual(90, v.Taken.Value.Id);
            Assert.IsEmpty(v.Seats[0].Discards);
            Reject(game.OpenMelds(1, runs));
            Reject(game.Discard(1, 90));
            Assert.AreEqual(101, game.View(1).Seats[1].Penalties);
            Assert.AreEqual(22, game.View(1).Hand.Count());
            // İkinci denemede ceza tekrar yazılmaz, atışa izin verilir (kilitlenme olmaz).
            Ok(game.Discard(1, 20));
            Assert.AreEqual(101, game.View(1).Seats[1].Penalties);
            Assert.AreEqual(21, game.View(1).Hand.Count());
        }

        [Test]
        public void TakenUsedInOpening()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs).Skip(1).ToArray(), 20);
            Ok(game.TakeDiscard(1));
            Ok(game.OpenMelds(1, runs));
            Assert.Null(game.View(1).Taken);
            NextTurn(game);
        }

        [Test]
        public void BelowThresholdAndAtomicRejection()
        {
            // 36 + 33 + 30 = 99. Replace the last run with 7..10 (34).
            var low = Runs(20, 44, 68);
            var game = Deal(Flatten(low).Concat(new[] { 64, 66 }).ToArray());
            Ok(game.DrawFromStack(1));
            Reject(game.OpenMelds(1, low));
            Reject(game.OpenMelds(1, low.Concat(low)));
            Assert.IsEmpty(game.View(1).Table);
            Assert.AreEqual(22, game.View(1).Hand.Count());
            low[2] = new[] { 64, 66, 68, 70 };
            Ok(game.OpenMelds(1, low));
            Assert.AreEqual(103, game.View(1).Table.Sum(m => m.Points));
        }

        [Test]
        public void Exactly101()
        {
            // 36 + 33 + 28 + 4. The fake okey is the black one.
            var groups = new[] { new[] { 20, 22, 24 }, new[] { 44, 46, 48 },
                new[] { 52, 54, 56, 58, 60, 62, 64 }, new[] { 0, 26, 53, 104 } };
            var game = Deal(Flatten(groups));
            Ok(game.DrawFromStack(1));
            Reject(game.OpenMelds(1, groups.Take(3).Append(new[] { 0, 26, 53 })));
            Ok(game.OpenMelds(1, groups));
            Assert.AreEqual(101, game.View(1).Table.Sum(m => m.Points));
        }

        [Test]
        public void FreeModeWarnsButKeepsOwnershipChecks()
        {
            var game = Deal(new[] { 0, 10, 22 }, 100, RuleMode.Free);
            Ok(game.DrawFromStack(1));
            Reject(game.OpenMelds(1, new[] { new[] { 0, 0 } }));
            var result = game.OpenMelds(1, new[] { new[] { 0, 10, 22 } });
            Assert.True(result.Warning);
            Assert.AreEqual(MeldKind.Invalid, game.View(1).Table.Single().Kind);
            bool warned = false;
            while (game.TryDequeue(out var item)) warned |= item.Kind == EventKind.Warning;
            Assert.True(warned);
        }

        [Test]
        public void ExactlyFivePairsAndPairRestriction()
        {
            var pairs = Enumerable.Range(0, 6).Select(i => new[] { 2*i, 2*i+1 }).ToArray();
            var game = Deal(Flatten(pairs).Concat(new[] { 12, 14, 16 }).ToArray());
            Ok(game.DrawFromStack(1));
            Reject(game.OpenMelds(1, pairs.Take(4)));
            Reject(game.OpenMelds(1, pairs));
            Ok(game.OpenMelds(1, pairs.Take(5)));
            Assert.AreEqual(Opening.Pairs, game.View(1).Seats[1].Opening);
            Reject(game.OpenMelds(1, Runs(12)));
            Ok(game.OpenMelds(1, pairs.Skip(5)));
        }

        [Test]
        public void LayoffAndOkeyExchange()
        {
            var runs = Runs(20, 46, 72);
            runs[0][1] = 78;
            var game = Deal(Flatten(runs).Concat(new[] { 18, 22 }).ToArray());
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Reject(game.AddToMeld(1, 0, 18, swap: true));
            Ok(game.AddToMeld(1, 0, 22, swap: true));
            Assert.True(game.View(1).Hand.Any(t => t.Id == 78));
            Ok(game.AddToMeld(1, 0, 18));
            Assert.AreEqual(46, game.View(1).Table[0].Points);
            NextTurn(game);
            Ok(game.DrawFromStack(2));
            Reject(game.AddToMeld(2, 0, game.View(2).Hand.First().Id));
        }

        [Test]
        public void OkeyPenalty()
        {
            var game = Deal(Array.Empty<int>(), 78);
            Assert.AreEqual(101, game.View(0).Seats[0].Penalties);
        }

        [Test]
        public void NextPlayersMeldPenalty()
        {
            var game = Deal(Flatten(Runs(20, 46, 72)), 100, RuleMode.Strict, 18);
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, Runs(20, 46, 72)));
            for (int i = 0; i < 3; i++) NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.Discard(0, 18));
            Assert.AreEqual(101, game.View(0).Seats[0].Penalties);
        }

        [Test]
        public void FromHandAndFinalDiscard()
        {
            var runs = Runs(0, 6, 12, 18, 26, 32, 38);
            var game = Deal(Flatten(runs));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Assert.AreEqual(Phase.MustDiscard, game.Phase);
            NextTurn(game);
            Assert.AreEqual(Phase.HandEnd, game.Phase);
            Assert.AreEqual(1, game.Finisher);
            Assert.AreEqual(-202, game.View(1).Seats[1].HandScore);
        }

        [Test]
        public void HardBotTakesFifthPairAndOpens()
        {
            int[] hand = { 0, 1, 6, 7, 12, 13, 18, 19, 24, 28, 34, 40, 46,
                56, 62, 68, 74, 80, 86, 92, 98 };
            var game = Deal(hand, 25);
            var hard = new BotPlayer(Difficulty.Hard);
            Assert.False(new BotPlayer().ShouldTakeDiscard(game.View(1)));
            Assert.True(hard.ShouldTakeDiscard(game.View(1)));
            Ok(hard.DecideAction(game.View(1)).Execute(game));
            Ok(hard.DecideAction(game.View(1)).Execute(game));
            Assert.AreEqual(Opening.Pairs, game.View(1).Seats[1].Opening);
            Assert.Null(game.View(1).Taken);
        }

        [Test]
        public void EasyBotWaitsAt108()
        {
            int[] hand = Flatten(Runs(20, 46, 72)).Concat(new[] {
                0, 1, 6, 7, 12, 13, 28, 34, 40, 56, 62, 80 }).ToArray();
            var game = Deal(hand, 86);
            Assert.True(new BotPlayer().ShouldTakeDiscard(Deal(hand.Skip(1).Append(86).ToArray(), 20).View(1)));
            Assert.False(new BotPlayer(Difficulty.Easy).ShouldTakeDiscard(
                Deal(hand.Skip(1).Append(86).ToArray(), 20).View(1)));
            Assert.False(new BotPlayer().ShouldTakeDiscard(game.View(1)));
        }

        [Test]
        public void OpenPlayerMustUseTakenTileBeforeDiscard()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs), 100, RuleMode.Strict, 18);
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            for (int i = 0; i < 3; i++) NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.Discard(0, 18));
            Ok(game.TakeDiscard(1));
            Reject(game.Discard(1, 18));
            Ok(game.AddToMeld(1, 0, 18));
            NextTurn(game);
            Assert.AreEqual(2, game.Turn);
        }

        [Test]
        public void UnusableTakenTileIsChargedOnceThenDiscardAllowed()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs), 100, RuleMode.Strict, 18);
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            for (int i = 0; i < 3; i++) NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.Discard(0, 18));
            Ok(game.TakeDiscard(1));
            Reject(game.Discard(1, 18));
            Assert.AreEqual(101, game.View(1).Seats[1].Penalties);
            Ok(game.Discard(1, 18));
            Assert.AreEqual(101, game.View(1).Seats[1].Penalties);
            Assert.AreEqual(2, game.Turn);
        }

        [Test]
        public void FinalOkeyGetsBonusWithoutOrdinaryDiscardCharge()
        {
            var runs = Runs(0, 6, 12, 18, 26, 38, 32);
            var game = Deal(Flatten(runs).Skip(1).Append(78).ToArray(), 0);
            Ok(game.TakeDiscard(1));
            Ok(game.OpenMelds(1, runs.Take(6)));
            Ok(game.OpenMelds(1, runs.Skip(6)));
            Ok(game.Discard(1, 78));
            Assert.AreEqual(-202, game.View(1).Seats[1].HandScore);
        }

        [Test]
        public void EmptyStackConfirmAndRotate()
        {
            var game = new GameState(77);
            int dealer = game.Dealer;
            Reject(game.ConfirmEnd(0));
            for (int i = 0; i < 21; i++) NextTurn(game);
            Assert.AreEqual(Phase.HandEnd, game.Phase);
            Assert.Null(game.Finisher);
            Assert.AreEqual(0, game.View(0).StackCount);
            for (int i = 0; i < 3; i++) Ok(game.ConfirmEnd(i));
            Reject(game.NewHand());
            Reject(game.ConfirmEnd(2));
            Assert.True(game.View(0).Seats.All(p => p.Total == 0 && p.HandScore == 202));
            Ok(new BotPlayer().DecideAction(game.View(3)).Execute(game));
            Assert.True(game.Finalized);
            Assert.True(game.View(0).Seats.All(p => p.Total == 202));
            Ok(game.NewHand());
            Assert.AreEqual((dealer + 1) % 4, game.Dealer);
            Assert.True(game.View(0).Seats.All(p => !p.Confirmed && p.Total == 202 && p.HandScore == null));
        }
    }
}
