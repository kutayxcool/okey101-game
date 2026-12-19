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
    }
}
