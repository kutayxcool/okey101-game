using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public partial class TestGameState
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
            if (game.Phase == Phase.HandEnd) return; // deste bittiyse çekmek eli kapatır
            var v = game.View(s);
            Ok(game.Discard(s, v.Hand.First(t => !t.IsJoker(v.Okey)).Id));
        }

        // İlk üç oyuncunun elini ayır, kalan yerleri kullanılmayan taşlarla doldur.
        private static GameState Room(RoomRules rules, int[] first, int[] second, int[] third = null)
        {
            third ??= Array.Empty<int>();
            var fill = Enumerable.Range(0, 106).Except(first.Concat(second).Concat(third).Append(102));
            var tail = second.Concat(fill.Take(21 - second.Length)).Concat(third).ToArray();
            return new GameState(new DealRandom(first, tail), rules);
        }

        [TestCase(false, false, true, 136)]
        [TestCase(true, false, true, 111)]
        [TestCase(true, true, true, 136)]
        [TestCase(false, false, false, 101)]
        public void OpeningThreshold(bool teams, bool partner, bool doubling, int expected)
        {
            var rules = new RoomRules { Teams = teams, PartnerDoubling = partner, Doubling = doubling };
            var first = Runs(20, 44, 84).Append(new[] { 60, 62, 64, 66 }).ToArray();
            var second = Runs(21, 47, 71, 94);
            var game = Room(rules, new[] { 100 }, Flatten(first), Flatten(second));
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, first));
            Assert.AreEqual(doubling ? 111 : 101, game.OpenThreshold(0));
            Assert.AreEqual(101, game.OpenThreshold(1));
            NextTurn(game);
            Ok(game.DrawFromStack(2));
            if (doubling)
                Assert.AreEqual("Açılış için en az 111 puan gerekli.", game.OpenMelds(2, second.Take(3)).Message);
            Ok(game.OpenMelds(2, second));
            Assert.AreEqual(expected, game.View(0).OpenThreshold);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void BotChecksThresholdBeforeTaking(bool doubling, bool shouldTake)
        {
            var runs = Runs(21, 47, 73);
            int[] hand = Flatten(Runs(20, 46, 72)).Skip(1).Concat(new[] {
                0, 1, 6, 7, 12, 13, 28, 34, 40, 56, 62, 80, 86 }).ToArray();
            var game = Room(new RoomRules { Doubling = doubling }, new[] { 100 },
                Flatten(runs).Append(20).ToArray(), hand);
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.Discard(1, 20));
            Assert.AreEqual(shouldTake, new BotPlayer().ShouldTakeDiscard(game.View(2)));
        }

        [Test]
        public void MustUseTakenBeforeOtherLayoffs()
        {
            var runs = Runs(20, 46, 72);
            var game = Room(new RoomRules { Penalties = false }, new[] { 100, 18 },
                Flatten(runs).Append(44).ToArray());
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.Discard(1, game.View(1).Hand.First(t => t.Id != 44).Id));
            NextTurn(game);
            NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.Discard(0, 18));
            Assert.AreEqual(0, game.View(0).Seats[0].Penalties);
            Ok(game.TakeDiscard(1));
            // Önce soldan alınan taş (18) kullanılmalı; başka taş (44) önce işlenemez.
            Reject(game.AddToMeld(1, 1, 44));
            Ok(game.AddToMeld(1, 0, 18));
            Ok(game.AddToMeld(1, 1, 44));
            Assert.AreEqual(0, game.View(0).Seats[0].Penalties);
        }

        [Test]
        public void ReturnLeftAndDraw()
        {
            var game = Deal(new[] { 20 }, 78);
            Ok(game.TakeDiscard(1));
            Reject(game.Discard(1, 20, 0));
            Reject(game.Discard(1, 78, 2));
            Ok(game.Discard(1, 78, 0));
            var v = game.View(1);
            Assert.Null(v.Taken);
            Assert.AreEqual(78, v.Seats[0].Discards.Last().Id);
            Assert.AreEqual(0, v.Seats[1].Penalties);
            Assert.AreEqual(1, v.Turn);
            Assert.AreEqual(Phase.MustDraw, v.Phase);
            Assert.AreEqual("Geri koyduğun taşı tekrar alamazsın; ortadan çek.", game.TakeDiscard(1).Message);
            Ok(game.DrawFromStack(1));
            Assert.AreEqual(Phase.MustDiscard, game.Phase);
        }

        // Soldan alınan taşla el açılırsa taşı atan, sayısının on katını yazar.
        [TestCase(true, 10)]
        [TestCase(false, 0)]
        public void TakenOpeningPenalty(bool penalties, int expected)
        {
            var pairs = Enumerable.Range(0, 5).Select(i => new[] { 2*i, 2*i+1 }).ToArray();
            var game = Room(new RoomRules { Penalties = penalties, Doubling = true },
                new[] { 0 }, Flatten(pairs).Skip(1).ToArray());
            Ok(game.Discard(0, 0));
            Ok(game.TakeDiscard(1));
            Ok(game.OpenMelds(1, pairs));
            Assert.AreEqual(101, game.OpenThreshold(2));
            Assert.AreEqual(expected, game.View(1).Seats[0].Penalties);
            int events = 0;
            while (game.TryDequeue(out var e))
                if (e.Kind == EventKind.Penalty) { Assert.AreEqual(0, e.Seat); events++; }
            Assert.AreEqual(penalties ? 1 : 0, events);
        }

        [TestCase(2)]
        [TestCase(7)]
        [TestCase(13)]
        public void TakenOpeningPenaltyIsTenTimesTheTile(int number)
        {
            // Kırmızı 1-7 ve 13: hepsi çift, biri soldan gelir.
            int left = 2 * (number - 1);
            var pairs = new[] { 1, 2, 3, 7, 13 }.Select(n => new[] { 2 * (n - 1), 2 * (n - 1) + 1 }).ToArray();
            var game = Room(new RoomRules(), new[] { left }, Flatten(pairs).Where(id => id != left).ToArray());
            Ok(game.Discard(0, left));
            Ok(game.TakeDiscard(1));
            Ok(game.OpenMelds(1, pairs));
            Assert.AreEqual(number * 10, game.View(1).Seats[0].Penalties);
            string said = null;
            while (game.TryDequeue(out var e)) if (e.Kind == EventKind.Penalty) said = e.Message;
            Assert.AreEqual($"Attığın taşla el açıldığı için {number * 10} ceza yedin.", GameState.PenaltyText(said, true, "Ahmet"));
            Assert.AreEqual($"Ahmet, attığı taşla el açıldığı için {number * 10} ceza yedi.", GameState.PenaltyText(said, false, "Ahmet"));
        }

        /// <summary>Perle açan, başkası çiftle açmış olsa bile aynı elde çift ekleyemez.</summary>
        [Test]
        public void RunOpenerCannotAddPairs()
        {
            var runs = Runs(20, 46, 72);
            var pairs = Enumerable.Range(0, 5).Select(i => new[] { 2 * i, 2 * i + 1 }).ToArray();
            var game = Room(new RoomRules(), new[] { 100 }, Flatten(runs).Concat(new[] { 60, 61 }).ToArray(), Flatten(pairs));
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.Discard(1, game.View(1).Hand.First(t => t.Id != 60 && t.Id != 61 && !t.IsJoker(game.Okey)).Id));
            Ok(game.DrawFromStack(2));
            Ok(game.OpenMelds(2, pairs));
            NextTurn(game);
            NextTurn(game);
            NextTurn(game);
            Ok(game.DrawFromStack(1));
            var tried = game.OpenMelds(1, new[] { new[] { 60, 61 } });
            Reject(tried);
            StringAssert.Contains("çift açamazsın", tried.Message);
            Assert.AreEqual(8, game.View(1).Table.Length);
            var bot = new BotPlayer(Difficulty.Hard).DecideAction(game.View(1));
            if (bot.Kind == ActionKind.Open) Assert.True(bot.Groups.All(g => g.Length > 2), "Bot perle açtıktan sonra çift denedi.");
        }

        /// <summary>Masadaki perden alınan okey elde tutulabilir; soldaki atıktan alınan okey ise kullanılmadan tur bitirilemez.</summary>
        [Test]
        public void PickedOkeyMayStayInHand()
        {
            var game = Room(new RoomRules(), new[] { 78 }, new[] { 20 });
            Ok(game.Discard(0, 78));
            Assert.AreEqual(101, game.View(0).Seats[0].Penalties);
            Ok(game.TakeDiscard(1));
            // Soldan alınan okey kullanılmadan atılmaya çalışılırsa hata verir ve sol yığına otomatik iade edilir.
            Reject(game.Discard(1, 20));
            var v = game.View(1);
            Assert.Null(v.Taken);
            Assert.AreEqual(1, v.Turn);
            Assert.AreEqual(Phase.MustDraw, v.Phase);
            Assert.AreEqual(78, v.Seats[0].Discards.Last().Id);

            // Masadaki perden değiştirilerek alınan okey ise elde tutulabilir.
            var runs = Runs(20, 46, 72);
            runs[0][1] = 78;
            var swap = Room(new RoomRules(), new[] { 100 }, Flatten(runs).Concat(new[] { 22, 60 }).ToArray());
            Ok(swap.Discard(0, 100));
            Ok(swap.DrawFromStack(1));
            Ok(swap.OpenMelds(1, runs));
            Ok(swap.AddToMeld(1, 0, 22));
            Ok(swap.Discard(1, 60));
            Assert.True(swap.View(1).Hand.Any(t => t.Id == 78));
            Assert.AreEqual(2, swap.Turn);
        }

        [Test]
        public void UnusedTakenOkeyAutoReturnsToLeftPileWithoutPenalty()
        {
            var game = Room(new RoomRules { Penalties = false }, new[] { 60 }, new[] { 78, 79, 104 });
            Ok(game.Discard(0, 60));
            Ok(game.TakeDiscard(1));
            CollectionAssert.AreEquivalent(new[] { 78, 79 }, BotPlayer.TilesToFlip(game.View(1)));
            // Soldan alınan taşı kullanmadan normal atış yapınca hata döner ve taş otomatik sol yığına geri bırakılır.
            Reject(game.Discard(1, 60));
            var v = game.View(1);
            Assert.Null(v.Taken);
            Assert.AreEqual(1, v.Turn);
            Assert.AreEqual(Phase.MustDraw, v.Phase);
            Assert.True(v.MustDrawStack);
            Assert.AreEqual(60, v.Seats[0].Discards.Last().Id);
            Assert.True(v.Seats.All(s => s.Penalties == 0));
        }

        [TestCase(false, true, 101)]
        [TestCase(true, true, 0)]
        [TestCase(false, false, 0)]
        public void SwapChargesOwner(bool teams, bool penalties, int expected)
        {
            var owned = Runs(20, 46, 72);
            owned[0][1] = 78;
            var other = Runs(21, 47, 73);
            var game = Room(new RoomRules { Teams = teams, Penalties = penalties },
                Flatten(other).Concat(new[] { 100, 22 }).ToArray(), Array.Empty<int>(), Flatten(owned));
            Ok(game.Discard(0, 100));
            NextTurn(game);
            Ok(game.DrawFromStack(2));
            Ok(game.OpenMelds(2, owned));
            NextTurn(game);
            NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.OpenMelds(0, other));
            Ok(game.AddToMeld(0, 0, 22, swap: true));
            Assert.AreEqual(expected, game.View(0).Seats[2].Penalties);
            Assert.AreEqual(0, game.View(0).Seats[0].Penalties);
        }

        [TestCase(true, 404)]
        [TestCase(false, 202)]
        public void MatchLifecycle(bool teams, int total)
        {
            Assert.AreEqual(5, new RoomRules().Rounds);
            Assert.AreEqual(1, new RoomRules { Rounds = 0 }.Rounds);
            Assert.AreEqual(7, new RoomRules { Rounds = 8 }.Rounds);
            var game = new GameState(77, new RoomRules { Teams = teams, Rounds = 2, Penalties = false });
            Reject(game.NewMatch());
            for (int hand = 1; hand <= 2; hand++)
            {
                Assert.AreEqual(hand, game.View(0).HandNumber);
                while (game.Phase != Phase.HandEnd) NextTurn(game);
                Reject(game.ArrangeRack(0, RackLayout.Pairs(game.View(0))));
                for (int i = 0; i < 3; i++) Ok(game.ConfirmEnd(i));
                Assert.False(game.MatchOver);
                Ok(game.ConfirmEnd(3));
                Assert.AreEqual(hand * total, game.TeamTotal(0));
                Assert.AreEqual(hand * total, game.View(1).Seats[0].TeamTotal);
                if (hand == 1) Ok(game.NewHand());
            }
            Assert.True(game.View(0).MatchOver);
            Reject(game.NewHand());
            Ok(game.NewMatch());
            Assert.False(game.MatchOver);
            Assert.AreEqual(1, game.HandNumber);
            Assert.True(game.View(0).Seats.All(s => s.Total == 0));
        }

        [TestCase(1)]
        [TestCase(17)]
        [TestCase(245)]
        public void RackLayouts(int seed)
        {
            var game = new GameState(seed);
            for (int s = 0; s < 4; s++)
            {
                var v = game.View(s);
                var layout = RackLayout.BestMelds(v);
                Assert.AreEqual(HandPlanner.PlanHand(v.Hand, v.Okey).Points,
                    Scoring.RackMeldPoints(layout, v.Okey, out _));
                foreach (var slots in new[] { layout, RackLayout.Pairs(v) })
                {
                    CollectionAssert.AreEquivalent(v.Hand.Select(t => t.Id), slots.Where(id => id >= 0));
                    Ok(game.ArrangeRack(s, slots));
                    CollectionAssert.AreEqual(slots, game.View(s).Rack.Select(t => t?.Id ?? -1));
                }
                Reject(game.ArrangeRack(s, new int[29]));
                layout[Array.IndexOf(layout, -1)] = layout.First(id => id >= 0);
                Reject(game.ArrangeRack(s, layout));
            }
        }

        [Test]
        public void CrowdedRackKeepsPairsTogether()
        {
            var groups = Enumerable.Range(0, 11).Select(i => new[] { 2*i, 2*i+1 }).ToArray();
            var layout = RackLayout.Arrange(groups, Array.Empty<int>());
            CollectionAssert.AreEquivalent(Flatten(groups), layout.Where(id => id >= 0));
            foreach (var pair in groups)
            {
                int start = Array.IndexOf(layout, pair[0]);
                Assert.AreNotEqual(14, start % 15);
                Assert.AreEqual(pair[1], layout[start + 1]);
            }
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
        public void TakenMustBeUsedOrAutoReturned()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs), 90);
            Ok(game.TakeDiscard(1));
            var v = game.View(1);
            Assert.AreEqual(90, v.Taken.Value.Id);
            Assert.IsEmpty(v.Seats[0].Discards);
            Reject(game.OpenMelds(1, runs));
            // Kullanmadan atmaya çalışınca hata verir ve taşı otomatik olarak sol yığına geri bırakır.
            Reject(game.Discard(1, 20));
            v = game.View(1);
            Assert.Null(v.Taken);
            Assert.AreEqual(1, v.Turn);
            Assert.AreEqual(Phase.MustDraw, v.Phase);
            Assert.True(v.MustDrawStack);
            Assert.AreEqual(90, v.Seats[0].Discards.Last().Id);
            Assert.AreEqual(21, v.Hand.Count());
            // Geri konan taşı aynı turda tekrar alamaz, ortadan çekebilir.
            Reject(game.TakeDiscard(1));
            Ok(game.DrawFromStack(1));
            Assert.AreEqual(Phase.MustDiscard, game.Phase);
        }

        [Test]
        public void BotNeverTakesLeftOkeyUnlessItCanOpenOrLayoffImmediately()
        {
            // Seat 1 el açamayan (seri/grup/çift kuramayan) zayıf taşlara sahip; solundan gerçek Okey (78) atılsa bile açamadığı için almamalı.
            // Kırmızı: 1,2,5,9,13 | Sarı: 2,4,6,8,10 | Mavi: 3,7,11,12 | Siyah: 3,4,6,8,10,12 + Sahte Okey (104)
            int[] weakHand = { 0, 2, 8, 16, 24, 28, 32, 36, 40, 44, 56, 64, 72, 74, 82, 84, 88, 92, 96, 100, 104 };
            var game = Deal(weakHand, 78);
            foreach (var diff in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                var bot = new BotPlayer(diff);
                Assert.False(bot.ShouldTakeDiscard(game.View(1)), $"Bot ({diff}) açamadığı halde soldan okey aldı!");
                Assert.AreEqual(ActionKind.Draw, bot.DecideAction(game.View(1)).Kind);
            }

            // Eğer bot soldan aldığı okeyle hemen 101 açabiliyorsa almalı ve hemen açılışta kullanmalı.
            var runs = Runs(20, 46, 72);
            var openable = Flatten(runs).Skip(1).ToArray(); // 20 yerine soldaki okey (78) gelince 101+ açar
            var game2 = Deal(openable, 78);
            var hardBot = new BotPlayer(Difficulty.Hard);
            Assert.True(hardBot.ShouldTakeDiscard(game2.View(1)));
            Ok(game2.TakeDiscard(1));
            var nextAction = hardBot.DecideAction(game2.View(1));
            Assert.AreEqual(ActionKind.Open, nextAction.Kind);
            CollectionAssert.Contains(nextAction.Groups.SelectMany(g => g), 78);
            Ok(nextAction.Execute(game2));
            Assert.Null(game2.View(1).Taken);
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
        public void AtLeastFivePairsAndPairRestriction()
        {
            var pairs = Enumerable.Range(0, 6).Select(i => new[] { 2*i, 2*i+1 }).ToArray();
            var game = Deal(Flatten(pairs).Concat(new[] { 12, 14, 16 }).ToArray());
            Ok(game.DrawFromStack(1));
            Reject(game.OpenMelds(1, pairs.Take(4)));
            Ok(game.OpenMelds(1, pairs));
            Assert.AreEqual(Opening.Pairs, game.View(1).Seats[1].Opening);
            Assert.AreEqual(6, game.View(1).Table.Length);
            Reject(game.OpenMelds(1, Runs(12)));
        }

        [Test]
        public void PairOpenerCanLayoffOntoExistingSeries()
        {
            var runs = Runs(20, 46, 72); // Red 11-12-13, Yellow 11-12-13, Blue 11-12-13 (108 pts)
            var pairs = Enumerable.Range(0, 5).Select(i => new[] { 2 * i, 2 * i + 1 }).ToArray();
            var game = Room(new RoomRules(), new[] { 100 }, Flatten(runs), Flatten(pairs).Concat(new[] { 18 }).ToArray());
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            NextTurn(game);
            Ok(game.DrawFromStack(2));
            Ok(game.OpenMelds(2, pairs));
            Assert.AreEqual(Opening.Pairs, game.View(2).Seats[2].Opening);
            // Laying off Red 10 (id 18) onto seat 1's Red 11-12-13 run (meld 0) must succeed!
            Ok(game.AddToMeld(2, 0, 18));
            Assert.AreEqual(4, game.View(2).Table[0].Tiles.Count);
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
            Ok(game.AddToMeld(1, 1, 78)); // alınan okey aynı turda kullanılır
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
            Assert.False(new BotPlayer(Difficulty.Easy).ShouldTakeDiscard(game.View(1)));
            Assert.True(new BotPlayer().ShouldTakeDiscard(game.View(1)));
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
            // Açmış oyuncu soldan aldığı taşı işlerse turunu normal atışla bitirebilir.
            Ok(game.AddToMeld(1, 0, 18));
            NextTurn(game);
            Assert.AreEqual(2, game.Turn);
        }

        [Test]
        public void UnusableTakenTileAutoReturnsToLeftPileInsteadOfEndingTurn()
        {
            var runs = Runs(20, 46, 72);
            var game = Deal(Flatten(runs), 100, RuleMode.Strict, 0);
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            for (int i = 0; i < 3; i++) NextTurn(game);
            Ok(game.DrawFromStack(0));
            Ok(game.Discard(0, 0));
            Ok(game.TakeDiscard(1));
            // Soldan alınan taş kullanılmadan normal atış denenirse hata döner ve taş otomatik sol yığına geri bırakılır.
            Reject(game.Discard(1, 0));
            Assert.AreEqual(1, game.Turn);
            Assert.AreEqual(Phase.MustDraw, game.Phase);
            Assert.True(game.View(1).MustDrawStack);
            Assert.AreEqual(0, game.View(1).Seats[0].Discards.Last().Id);
            // Oyuncu ortadan çekip kendi atışıyla turu bitirebilir.
            Ok(game.DrawFromStack(1));
            NextTurn(game);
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
            while (game.Phase != Phase.HandEnd) NextTurn(game);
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

        [Test]
        public void FreeModeAllowsUnrestrictedPlayStealingAndCustomPlacement()
        {
            var game = new GameState(42, RuleMode.Free);
            int turn = game.Turn;
            int other = (turn + 2) % 4;
            int stackBefore = game.View(other).StackCount;

            // Out-of-turn player can draw from center stack in Free mode.
            Ok(game.DrawFromStack(other));
            Assert.AreEqual(stackBefore - 1, game.View(other).StackCount);

            // Out-of-turn player can discard 5 tiles to their right pile with zero penalties.
            var discardedIds = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                int id = game.View(other).Hand.First().Id;
                Ok(game.Discard(other, id));
                discardedIds.Add(id);
            }
            Assert.AreEqual(5, game.View(other).Seats[other].Discards.Length);
            Assert.AreEqual(0, game.View(other).Seats[other].Penalties);

            // Pick the exact 3rd tile (index 2) out of the 5 discarded tiles on their own right side!
            int thirdId = discardedIds[2];
            Ok(game.TakeDiscard(other, other, 2));
            Assert.AreEqual(4, game.View(other).Seats[other].Discards.Length);
            Assert.True(game.View(other).Hand.Any(t => t.Id == thirdId));
            Assert.False(game.View(other).Seats[other].Discards.Any(t => t.Id == thirdId));

            // Place a single tile anywhere on the table with custom (x, z) coordinates even out of turn.
            var res = game.OpenMelds(other, new[] { new[] { thirdId } }, new[] { (true, .35f, -.25f) });
            Assert.True(res.Ok);
            var placed = game.View(other).Table.Single();
            Assert.True(placed.HasPosition);
            Assert.AreEqual(.35f, placed.X, .001f);
            Assert.AreEqual(-.25f, placed.Z, .001f);

            // Lay off another tile onto that meld without opening 101 first, then take it back.
            int extraId = game.View(other).Hand.First().Id;
            Ok(game.AddToMeld(other, 0, extraId));
            Assert.AreEqual(2, game.View(other).Table[0].Tiles.Count);
            Ok(game.TakeFromMeld(other, 0, 1));
            Assert.AreEqual(1, game.View(other).Table[0].Tiles.Count);
            Assert.True(game.View(other).Hand.Any(t => t.Id == extraId));
        }

        [Test]
        public void ClassicModeBlocksMiddleDiscardAndTableSteal()
        {
            var game = new GameState(42, RuleMode.Strict);
            int first = game.Turn;
            int next = (first + 1) % 4;
            Ok(game.Discard(first, game.View(first).Hand.First().Id));
            // Classic mode rejects taking from own right pile or non-top index or taking from meld.
            Reject(game.TakeDiscard(next, next, 0));
            Reject(game.TakeFromMeld(next, 0, 0));
            // Classic mode rejects out-of-turn draw.
            Reject(game.DrawFromStack(first));
        }

        [Test]
        public void MoveMeldRespectsOwnershipInClassicAndIsUnrestrictedInFree()
        {
            var runs = Runs(20, 46, 72);
            var classic = Deal(Flatten(runs), 100, RuleMode.Strict);
            Ok(classic.DrawFromStack(1));
            Ok(classic.OpenMelds(1, runs));
            Ok(classic.MoveMeld(1, 0, .25f, -.40f, 1));
            Assert.True(classic.View(1).Table[0].HasPosition);
            Assert.AreEqual(.25f, classic.View(1).Table[0].X, .001f);
            Assert.AreEqual(1, classic.View(1).Table[0].Rotation);
            Ok(classic.MoveMeld(1, 0, .28f, -.38f));
            Assert.AreEqual(1, classic.View(1).Table[0].Rotation);
            Reject(classic.MoveMeld(2, 0, 0f, 0f));

            var free = Deal(Flatten(runs), 100, RuleMode.Free);
            Ok(free.OpenMelds(1, runs, runs.Select(_ => (true, .1f, -.1f, 3))));
            Assert.AreEqual(3, free.View(1).Table[0].Rotation);
            Ok(free.MoveMeld(2, 0, -.50f, .30f, 2));
            Assert.AreEqual(-.50f, free.View(2).Table[0].X, .001f);
            Assert.AreEqual(.30f, free.View(2).Table[0].Z, .001f);
            Assert.AreEqual(2, free.View(2).Table[0].Rotation);
        }

        [Test]
        public void RackMeldPointsCountsOnlyValidSeparatedBlocks()
        {
            var okey = new Face(TileColor.Kirmizi, 4); // Red 3 indicator -> Red 4 okey
            var rack = Enumerable.Repeat(-1, 30).ToArray();
            // Red 8 (14), Red 9 (16), Red 10 (18) separated on bottom row -> 27 pts.
            rack[25] = 14; rack[26] = 16; rack[27] = 18;
            // Random non-meld tiles elsewhere on top row.
            rack[0] = 22; rack[1] = 80; rack[2] = 19;
            Assert.AreEqual(27, Scoring.RackMeldPoints(rack, okey, out int pairs));
            Assert.AreEqual(0, pairs);

            // Placing Yellow 8 (40) right next to Red 8-9-10 with no gap invalidates the whole block -> 0 pts!
            rack[28] = 40;
            Assert.AreEqual(0, Scoring.RackMeldPoints(rack, okey, out _));

            // Lifting Yellow 8 (ignoreSlot = 28) restores 27 pts immediately!
            Assert.AreEqual(27, Scoring.RackMeldPoints(rack, okey, out _, ignoreSlot: 28));
        }

        [Test]
        public void FreeModeAllowsReturningTileToLeftDiscardPileWithoutEndingTurn()
        {
            var game = new GameState(42, RuleMode.Free);
            int first = game.Turn;
            int next = (first + 1) % 4;
            int thrown = game.View(first).Hand.First().Id;
            Ok(game.Discard(first, thrown));
            Assert.AreEqual(next, game.Turn);

            // Next player takes tile from left pile, then puts it back onto the left pile!
            Ok(game.TakeDiscard(next, first, -1));
            Assert.AreEqual(Phase.MustDiscard, game.Phase);
            Ok(game.Discard(next, thrown, first));
            Assert.AreEqual(next, game.Turn);
            Assert.AreEqual(Phase.MustDraw, game.Phase);
            Assert.AreEqual(thrown, game.View(next).Seats[first].Discards.Last().Id);
        }

        [Test]
        public void BotDiscardsLowNonPlayableTileWithoutBreakingMelds()
        {
            // Deal reserves 102 (Black 13) as indicator -> Okey = Black 1 (78/79).
            // Seat 1 hand: Red 1-2-3 meld (0,2,4) + loose dead Yellow 2 (28), Blue 5 (60), Black 12 (100), Blue 13 (76).
            var hand = new[]
            {
                0, 2, 4,        // Red 1-2-3 (valid meld -> must NOT be broken!)
                28,             // Yellow 2 (low loose dead tile -> should be discarded first!)
                60,             // Blue 5 (medium loose tile)
                100, 76,        // Black 12, Blue 13 (high tiles -> must NOT be discarded!)
                16, 40, 68, 92, // Red 9, Yellow 8, Blue 9, Black 8
                12, 36, 64, 88, // Red 7, Yellow 6, Blue 7, Black 6
                20, 46, 72, 96, // Red 11, Yellow 11, Blue 11, Black 10
                24, 10          // Red 13, Red 6
            };
            var game = Deal(hand, 50);
            var bot = new BotPlayer();
            var pick = bot.ChooseDiscard(game.View(1));
            // Must pick low loose Yellow 2 (id 28), never high tiles and never break Red 1-2-3 (0,2,4)!
            Assert.AreEqual(28, pick.Id);

            // If Red 4 (id 6) is an işlek tile (playable onto opened Red 1-2-3),
            // bot must skip Red 4.
            var handWithIslek = new[]
            {
                0, 2, 4,        // Red 1-2-3 (opened on table)
                6,              // Red 4 (işlek onto Red 1-2-3 -> must NOT discard!)
                60,             // Blue 5 (lowest non-işlek loose tile)
                100, 76,        // Black 12, Blue 13 (high -> keep!)
                16, 40, 68, 92,
                12, 36, 64, 88,
                20, 46, 72, 96,
                24, 10
            };
            var gIslek = Deal(handWithIslek, 50, RuleMode.Free);
            Ok(gIslek.OpenMelds(1, new[] { new[] { 0, 2, 4 } }));
            var pick2 = bot.ChooseDiscard(gIslek.View(1));
            Assert.AreNotEqual(6, pick2.Id); // Never throw işlek Red 4!
            // Açtıktan sonra elde kalan her sayı ceza: açılıştan önceki gibi küçük taşı değil, büyüğü atar.
            Assert.GreaterOrEqual(pick2.Resolve(gIslek.Okey).Number, 10);
        }

        [Test]
        public void PlayableDiscardPenaltyAppliesToAnyTableMeldAndEmitsNotification()
        {
            // Seat 1 opens Red 11-12-13 (20,22,24), Yellow 11-12-13 (46,48,50), Blue 11-12-13 (72,74,76).
            // Seat 2 (whose next is seat 3, NOT seat 1) discards Red 10 (18), which is işlek onto seat 1's meld!
            var runs = Runs(20, 46, 72);
            var game = Room(new RoomRules { Penalties = true }, new[] { 100 }, Flatten(runs), new[] { 18 });
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.Discard(1, game.View(1).Hand.First(t => !t.IsJoker(game.Okey)).Id));
            // Drain earlier events
            while (game.TryDequeue(out _)) { }
            Ok(game.DrawFromStack(2));
            Ok(game.Discard(2, 18));
            Assert.AreEqual(101, game.View(2).Seats[2].Penalties);
            bool foundPenalty = false;
            while (game.TryDequeue(out var e))
                if (e.Kind == EventKind.Penalty && e.Seat == 2 && e.Message.Contains("İşlek")) foundPenalty = true;
            Assert.True(foundPenalty, "İşlek taş atıldığında ceza olayı ve bildirimi yayınlanmalı.");
        }

        [Test]
        public void JokerSwapWorksViaNormalLayoffAndThreeTileGroup()
        {
            // Meld 0: Red 11, Joker (78), Red 13 -> Red 12 (22) swaps via normal AddToMeld (swap: false)!
            // Meld 1: Red 10 (18), Yellow 10 (44), Joker (79) -> 3-tile group; Black 10 (96) also swaps!
            var melds = new[]
            {
                new[] { 20, 78, 24 },
                new[] { 18, 44, 79 },
                new[] { 72, 74, 76 }
            };
            var game = Deal(Flatten(melds).Concat(new[] { 22, 96 }).ToArray());
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, melds));
            // Normal layoff (swap: false) automatically swaps Red 12 for Joker 78!
            Ok(game.AddToMeld(1, 0, 22, swap: false));
            Assert.True(game.View(1).Hand.Any(t => t.Id == 78));
            // 3-tile group with Joker 79: Black 10 (96) validly swaps Joker 79 even if Blue 10 was default!
            Ok(game.AddToMeld(1, 1, 96, swap: false));
            Assert.True(game.View(1).Hand.Any(t => t.Id == 79));
        }

        [Test]
        public void AutoLayoffFindsValidExtensionsAndJokerSwaps()
        {
            var runs = Runs(20, 46, 72);
            runs[0][1] = 78; // Joker substituting Red 12
            var game = Deal(Flatten(runs).Concat(new[] { 18, 22 }).ToArray());
            Ok(game.DrawFromStack(1));
            Assert.False(RackLayout.TryFindAutoLayoff(game.View(1), out _, out _, out _));
            Ok(game.OpenMelds(1, runs));
            // First auto-layoff should swap Red 12 (22) for Joker 78!
            Assert.True(RackLayout.TryFindAutoLayoff(game.View(1), out int m1, out int t1, out bool s1));
            Assert.AreEqual(0, m1);
            Assert.AreEqual(22, t1);
            Assert.True(s1);
            Ok(game.AddToMeld(1, m1, t1, swap: s1));
            // Second auto-layoff should extend Red 11-12-13 with Red 10 (18)!
            Assert.True(RackLayout.TryFindAutoLayoff(game.View(1), out int m2, out int t2, out bool s2));
            Assert.AreEqual(0, m2);
            Assert.AreEqual(18, t2);
            Assert.False(s2);
            Ok(game.AddToMeld(1, m2, t2, swap: s2));
        }

        [Test]
        public void EmptyDeckFinalDiscardEndsRoundImmediatelyWithoutBotTake()
        {
            var game = new GameState(77);
            // Exhaust stack down to 1 tile
            while (game.View(game.Turn).StackCount > 1) NextTurn(game);
            int finalSeat = game.Turn;
            Ok(game.DrawFromStack(finalSeat));
            Assert.AreEqual(0, game.View(finalSeat).StackCount);
            Assert.AreEqual(Phase.MustDiscard, game.Phase);
            // Final player discards -> round must end IMMEDIATELY
            int discardId = game.View(finalSeat).Hand.First(t => !t.IsJoker(game.Okey)).Id;
            Ok(game.Discard(finalSeat, discardId));
            Assert.AreEqual(Phase.HandEnd, game.Phase);
            Assert.Null(game.Finisher);
            // Next bot cannot take the discarded tile and must confirm hand end instead
            int nextSeat = (finalSeat + 1) % 4;
            Reject(game.TakeDiscard(nextSeat));
            var botAction = new BotPlayer(Difficulty.Hard).DecideAction(game.View(nextSeat));
            Assert.AreEqual(ActionKind.Confirm, botAction.Kind);
        }

        [Test]
        public void RackSummaryComputesUnmeldedPointsForNormalAndPairs()
        {
            var okey = new Face(TileColor.Kirmizi, 4);
            var rack = Enumerable.Repeat(-1, 30).ToArray();
            // Red 8-9-10 (27 pts) on top row
            rack[0] = 14; rack[1] = 16; rack[2] = 18;
            // Pair of Blue 5 (60, 61) -> 10 pts total
            rack[5] = 60; rack[6] = 61;
            // Loose Black 7 (90) -> 7 pts
            rack[10] = 90;
            Scoring.RackSummary(rack, okey, out int meldPts, out int pairs, out int unmeldedNormal, out int unmeldedPairs);
            Assert.AreEqual(27, meldPts);
            Assert.AreEqual(1, pairs);
            Assert.AreEqual(17, unmeldedNormal); // 5 + 5 + 7
            Assert.AreEqual(34, unmeldedPairs);  // 8 + 9 + 10 + 7
        }

        [Test]
        public void ArrangeBotRackAtEndSortsMeldsCleanly()
        {
            var game = new GameState(77);
            while (game.Phase != Phase.HandEnd) NextTurn(game);
            var before = game.View(1);
            int expectedPoints = HandPlanner.PlanHand(before.Hand, before.Okey).Points;
            game.ArrangeBotRackAtEnd(1);
            var after = game.View(1);
            var ids = after.Rack.Select(t => t?.Id ?? -1).ToArray();
            Assert.AreEqual(expectedPoints, Scoring.RackMeldPoints(ids, after.Okey, out _));
            CollectionAssert.AreEquivalent(before.Hand.Select(t => t.Id), ids.Where(id => id >= 0));
        }
    }
}
