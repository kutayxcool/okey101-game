using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public class TestStakeAndSort
    {
        private static readonly Face Wild = new(TileColor.Siyah, 1); // Tile 78 / 79 are jokers
        private static Tile Red(int n, int copy = 0) => new(2 * (n - 1) + copy);
        private static Tile Yellow(int n, int copy = 0) => new(26 + 2 * (n - 1) + copy);
        private static Tile Blue(int n, int copy = 0) => new(52 + 2 * (n - 1) + copy);
        private static Tile Joker(int copy = 0) => new(78 + copy);

        [Test]
        public void BestPairsPairsJokerWithHighestValueUnpairedTile()
        {
            // Natural pair of Red 4s + unpaired singles (2, 7, 13, 5) + 1 Joker.
            // Joker MUST be paired with 13 (highest-value unpaired tile), not 2 or 5!
            var hand = new[]
            {
                Red(2),
                Red(4, 0), Red(4, 1),
                Yellow(5),
                Blue(7),
                Yellow(13),
                Joker(0)
            };

            var pairs = HandPlanner.BestPairs(hand, Wild);
            Assert.AreEqual(2, pairs.Length);

            var jokerPair = pairs.FirstOrDefault(p => p.Contains(Joker(0).Id));
            Assert.NotNull(jokerPair, "Joker should form a pair");
            int partnerId = jokerPair.First(id => id != Joker(0).Id);
            Assert.AreEqual(Yellow(13).Id, partnerId, "Joker must pair with highest-value unpaired tile (13)");
        }

        [Test]
        public void AutoSortPlacesUnmatchedSinglesInAscendingOrder()
        {
            var game = new GameState(42);
            for (int s = 0; s < 4; s++)
            {
                var v = game.View(s);
                foreach (var (groups, layout) in new[]
                {
                    (HandPlanner.PlanHand(v.Hand, v.Okey).Groups, RackLayout.BestMelds(v)),
                    (HandPlanner.BestPairs(v.Hand, v.Okey), RackLayout.Pairs(v))
                })
                {
                    var groupedIds = groups.SelectMany(g => g).ToHashSet();
                    var looseInLayout = layout
                        .Where(id => id >= 0 && !groupedIds.Contains(id))
                        .Select(id => new Tile(id))
                        .ToArray();

                    // All non-joker loose single tiles must be sorted ascending by printed/resolved number.
                    var nonJokerNumbers = looseInLayout
                        .Where(t => !t.IsJoker(v.Okey))
                        .Select(t => t.Resolve(v.Okey).Number)
                        .ToArray();

                    for (int i = 1; i < nonJokerNumbers.Length; i++)
                        Assert.LessOrEqual(nonJokerNumbers[i - 1], nonJokerNumbers[i],
                            "Leftover single tiles must be sorted in ascending numerical order.");
                }
            }
        }

        [Test]
        public void StakeLedgerPaysDistinctFirstAndRefundsSecond()
        {
            // Lowest score wins in Okey 101: seat 2 (1st), seat 0 (2nd), seat 3 (3rd), seat 1 (4th).
            var settlement = StakeLedger.Settle(1000, new[] { 120, 410, -101, 250 }, teams: false);

            Assert.AreEqual(4000, settlement.Pot);
            Assert.AreEqual(4000, settlement.Payouts.Sum());
            Assert.AreEqual(0, settlement.NetChanges.Sum());

            CollectionAssert.AreEqual(new[] { 2, 4, 1, 3 }, settlement.Ranks);
            Assert.AreEqual(3000, settlement.Payouts[2]);  // 1st wins own stake + 3rd & 4th stakes
            Assert.AreEqual(2000, settlement.NetChanges[2]);
            Assert.AreEqual(1000, settlement.Payouts[0]);  // 2nd receives full refund
            Assert.AreEqual(0, settlement.NetChanges[0]);
            Assert.AreEqual(0, settlement.Payouts[3]);     // 3rd forfeits
            Assert.AreEqual(-1000, settlement.NetChanges[3]);
            Assert.AreEqual(0, settlement.Payouts[1]);     // 4th forfeits
            Assert.AreEqual(-1000, settlement.NetChanges[1]);
        }

        [Test]
        public void StakeLedgerConservesPotOnTiesAndTeams()
        {
            // Two-way tie for 1st: seats 0 & 1 split full 4x pot (2000 each), 3rd & 4th forfeit.
            var tieFirst = StakeLedger.Settle(1000, new[] { 50, 50, 200, 300 }, teams: false);
            Assert.AreEqual(4000, tieFirst.Payouts.Sum());
            Assert.AreEqual(2000, tieFirst.Payouts[0]);
            Assert.AreEqual(2000, tieFirst.Payouts[1]);
            Assert.AreEqual(0, tieFirst.Payouts[2]);
            Assert.AreEqual(0, tieFirst.Payouts[3]);

            // Two-way tie for 2nd: 1st keeps 3000, tied 2nds split 1000 refund (500 each).
            var tieSecond = StakeLedger.Settle(1000, new[] { -50, 100, 100, 300 }, teams: false);
            Assert.AreEqual(4000, tieSecond.Payouts.Sum());
            Assert.AreEqual(3000, tieSecond.Payouts[0]);
            Assert.AreEqual(500, tieSecond.Payouts[1]);
            Assert.AreEqual(500, tieSecond.Payouts[2]);
            Assert.AreEqual(0, tieSecond.Payouts[3]);

            // Teams mode: Team A (0,2) beats Team B (1,3).
            var teams = StakeLedger.Settle(1000, new[] { 50, 200, 80, 150 }, teams: true, teamTotals: new[] { 130, 350, 130, 350 });
            Assert.AreEqual(4000, teams.Payouts.Sum());
            Assert.AreEqual(2000, teams.Payouts[0]);
            Assert.AreEqual(2000, teams.Payouts[2]);
            Assert.AreEqual(0, teams.Payouts[1]);
            Assert.AreEqual(0, teams.Payouts[3]);
        }

        [Test]
        public void GameStateDeductsStakesRecordsHistoryAndSettlesWallets()
        {
            var rules = new RoomRules { Rounds = 1, Stake = 1000, Penalties = false };
            var game = new GameState(99, rules);

            // Entry stake deducted from all 4 players at match start.
            var startView = game.View(0);
            for (int s = 0; s < 4; s++)
                Assert.AreEqual(StakeLedger.DefaultStartingWallet - 1000, startView.Seats[s].Wallet);

            // Play until hand ends (deck exhausted).
            for (int step = 0; step < 30 && game.Phase != Phase.HandEnd; step++)
            {
                int turn = game.Turn;
                if (game.Phase == Phase.MustDraw) Assert.True(game.DrawFromStack(turn).Ok);
                if (game.Phase == Phase.HandEnd) break;
                var v = game.View(turn);
                Assert.True(game.Discard(turn, v.Hand.First(t => !t.IsJoker(v.Okey)).Id).Ok);
            }

            Assert.AreEqual(Phase.HandEnd, game.Phase);
            for (int s = 0; s < 4; s++) Assert.True(game.ConfirmEnd(s).Ok);

            var endView = game.View(0);
            Assert.True(endView.MatchOver);
            Assert.AreEqual(1, endView.HandHistory.Length);
            Assert.AreEqual(StakeLedger.DefaultStartingWallet * 4, endView.Seats.Sum(s => s.Wallet));
            Assert.True(endView.Seats.Any(s => s.MatchRank == 1));
        }

        private static GameState ScriptSeat1Turn(int[] seat1Exact21Tiles, int seat0InitialDiscard = 100)
        {
            Assert.AreEqual(21, seat1Exact21Tiles.Length);
            Assert.AreEqual(21, seat1Exact21Tiles.Distinct().Count());
            Assert.False(seat1Exact21Tiles.Contains(102), "102 is reserved as Black 13 indicator");
            Assert.False(seat1Exact21Tiles.Contains(seat0InitialDiscard));

            var deck = Enumerable.Range(0, 106).ToArray();
            var rest = deck.Except(seat1Exact21Tiles.Append(seat0InitialDiscard).Append(102)).ToArray();
            // Seat 0 gets seat0InitialDiscard + 21 filler tiles; Seat 1 gets exact 21 tiles; then stack gets remaining rest.
            var target = new[] { 102, seat0InitialDiscard }
                .Concat(rest.Take(21))
                .Concat(seat1Exact21Tiles)
                .Concat(rest.Skip(21))
                .ToArray();

            var choices = new System.Collections.Generic.Queue<int>();
            choices.Enqueue(3); // dealer = 3 -> seat 0 makes initial discard, then seat 1 draws & plays
            for (int i = 105; i > 0; i--)
            {
                int j = System.Array.IndexOf(deck, target[i]);
                choices.Enqueue(j);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            var game = new GameState(new ScriptedRandom(choices));

            // Sırası olmayan oyuncu yere seremez; 22 taşla başlayan ise ilk atıştan önce de açabilir.
            Assert.IsNull(RackLayout.ArrangedGroups(game.View(1), out var turnErr));
            Assert.IsNotEmpty(turnErr);

            Assert.True(game.Discard(0, seat0InitialDiscard).Ok);
            Assert.True(game.DrawFromStack(1).Ok);
            return game;
        }

        private sealed class ScriptedRandom : System.Random
        {
            private readonly System.Collections.Generic.Queue<int> q;
            public ScriptedRandom(System.Collections.Generic.Queue<int> q) => this.q = q;
            public override int Next(int maxValue) => q.Dequeue();
        }

        [Test]
        public void ArrangedGroupsLayDownOnlyWhatIsArrangedOnTheRack()
        {
            var red = new[] { Red(11, 0), Red(12, 0), Red(13, 0) }.Select(t => t.Id).ToArray();
            var blue = new[] { Blue(10, 0), Blue(11, 0), Blue(12, 0), Blue(13, 0) }.Select(t => t.Id).ToArray();
            var mixed = new[] { Yellow(11, 0), Red(1, 0), Yellow(12, 0), Yellow(13, 0) }.Select(t => t.Id).ToArray();
            var singles = new[] { Red(3, 0), Red(5, 0), Red(7, 0), Yellow(2, 0), Yellow(4, 0), Yellow(6, 0),
                Yellow(8, 0), Blue(1, 0), Blue(3, 0), Blue(5, 0) }.Select(t => t.Id).ToArray();
            var g = ScriptSeat1Turn(red.Concat(blue).Concat(mixed).Concat(singles).ToArray());
            var hand = g.View(1).Hand.Select(t => t.Id).ToList();
            int drawn = hand.Except(red.Concat(blue).Concat(mixed).Concat(singles)).Single();

            var layout = Enumerable.Repeat(-1, 30).ToArray();
            int k = 0;
            foreach (var part in new[] { red, blue, mixed, singles })
            {
                foreach (int id in part) layout[k++] = id;
                k++;
            }
            layout[k + 1] = drawn;
            Assert.True(g.ArrangeRack(1, layout).Ok);

            var groups = RackLayout.ArrangedGroups(g.View(1), out var err);
            Assert.IsNull(err);
            Assert.AreEqual(2, groups.Length);
            CollectionAssert.AreEqual(red, groups[0]);
            CollectionAssert.AreEqual(blue, groups[1]);
        }

        // Taşları verilen parçalar halinde, aralarında boşlukla ıstakaya diz.
        private static int[][] Arrange(GameState g, out string error, params int[][] parts)
        {
            var layout = Enumerable.Repeat(-1, 30).ToArray();
            int k = 0;
            foreach (var part in parts)
            {
                if (k / 15 != (k + part.Length - 1) / 15) k = 15;
                foreach (int id in part) layout[k++] = id;
                k++;
            }
            int free = 29;
            foreach (int id in g.View(1).Hand.Select(t => t.Id).Except(layout).ToArray())
            {
                while (layout[free] >= 0) free--;
                layout[free--] = id;
            }
            var arranged = g.ArrangeRack(1, layout);
            Assert.True(arranged.Ok, arranged.Message);
            return RackLayout.ArrangedGroups(g.View(1), out error);
        }

        [Test]
        public void ArrangedGroupsOpensSeriesAbove101AndEveryPair()
        {
            // 1) Series opening >= 101: Red 11-12-13 (36) + Yellow 11-12-13 (36) + Blue 10-11-12-13 (46) = 118 pts + 11 non-melding singles = 21 tiles (+1 drawn = 22).
            var meldTiles = new[]
            {
                Red(11, 0), Red(12, 0), Red(13, 0),
                Yellow(11, 0), Yellow(12, 0), Yellow(13, 0),
                Blue(10, 0), Blue(11, 0), Blue(12, 0), Blue(13, 0),
                Red(1, 0), Red(3, 0), Red(5, 0), Red(7, 0),
                Yellow(2, 0), Yellow(4, 0), Yellow(6, 0), Yellow(8, 0),
                Blue(1, 0), Blue(3, 0), Blue(5, 0)
            }.Select(t => t.Id).ToArray();

            var g1 = ScriptSeat1Turn(meldTiles);
            var groups = Arrange(g1, out var err1, meldTiles.Take(3).ToArray(), meldTiles.Skip(3).Take(3).ToArray(), meldTiles.Skip(6).Take(4).ToArray());
            Assert.IsNull(err1);
            Assert.NotNull(groups);
            Assert.GreaterOrEqual(groups.Length, 3);
            Assert.True(g1.OpenMelds(1, groups).Ok);
            Assert.AreEqual(Opening.Normal, g1.View(1).Seats[1].Opening);

            // 2) Çiftten açılış: dizili altı çiftin hepsi birden açılır (en az beş yeterli).
            var pairTiles = new[]
            {
                Red(2, 0), Red(2, 1),
                Red(5, 0), Red(5, 1),
                Yellow(7, 0), Yellow(7, 1),
                Blue(9, 0), Blue(9, 1),
                Yellow(12, 0), Joker(0),
                Red(8, 0), Red(8, 1), Red(1, 0), Red(11, 0),
                Yellow(1, 0), Yellow(3, 0), Yellow(5, 0), Yellow(10, 0),
                Blue(1, 0), Blue(4, 0), Blue(6, 0)
            }.Select(t => t.Id).ToArray();

            var g2 = ScriptSeat1Turn(pairTiles);
            var pairGroups = Arrange(g2, out var err2, Enumerable.Range(0, 6).Select(i => pairTiles.Skip(2 * i).Take(2).ToArray()).ToArray());
            Assert.IsNull(err2);
            Assert.NotNull(pairGroups);
            Assert.AreEqual(6, pairGroups.Length);
            Assert.True(g2.OpenMelds(1, pairGroups).Ok);
            Assert.AreEqual(Opening.Pairs, g2.View(1).Seats[1].Opening);

            // 3) Dizili per yoksa anlaşılır Türkçe neden döner.
            // Note: Seat 1 also draws 1 tile from stack (rest[21]), so pick seat0InitialDiscard=98 and keep all singles sparse!
            var lowTiles = new[]
            {
                Red(1, 0), Red(3, 0), Red(5, 0), Red(7, 0), Red(9, 0), Red(11, 0),
                Yellow(2, 0), Yellow(4, 0), Yellow(6, 0), Yellow(8, 0), Yellow(10, 0), Yellow(12, 0),
                Blue(1, 0), Blue(3, 0), Blue(5, 0), Blue(7, 0), Blue(9, 0), Blue(11, 0),
                new Tile(80), new Tile(84), new Tile(88)
            }.Select(t => t.Id).ToArray();
            var g3 = ScriptSeat1Turn(lowTiles);
            Assert.IsNull(Arrange(g3, out var err3));
            StringAssert.Contains("per yok", err3);
        }
    }
}
