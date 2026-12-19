using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public class TestRules
    {
        private static readonly Face Wild = new(TileColor.Siyah, 1);
        private static Tile Red(int n) => new(2 * (n - 1));
        private static Tile Joker => new(78);
        private static Meld Check(params Tile[] tiles) => Meld.Validate(tiles, Wild);

        [Test]
        public void DeckAndStableIds()
        {
            var deck = Tile.Deck();
            CollectionAssert.AreEqual(Enumerable.Range(0, 106), deck.Select(t => t.Id));
            Assert.AreEqual(2, deck.Count(t => t.FakeOkey));
            var faces = deck.Where(t => !t.FakeOkey).GroupBy(t => t.Printed).ToArray();
            Assert.AreEqual(52, faces.Length);
            Assert.True(faces.All(g => g.Count() == 2));
        }

        [Test]
        public void IndicatorAndFake()
        {
            Assert.AreEqual(Wild, new Tile(102).IndicatorOkey());
            Assert.AreEqual(new Face(TileColor.Kirmizi, 8), Red(7).IndicatorOkey());
            Assert.True(Joker.IsJoker(Wild));
            Assert.True(new Tile(79).IsJoker(Wild));
            Assert.False(new Tile(104).IsJoker(Wild));
            Assert.AreEqual(Wild, new Tile(105).Resolve(Wild));
            Assert.AreEqual(1, new Tile(104).Penalty(Wild));
        }

        [Test]
        public void RunsAndWrap()
        {
            var wrap = new[] { Red(12), Red(13), Red(1) };
            Assert.Null(Check(wrap));
            Assert.Null(Check(Red(12), Joker, Red(1)));
            Assert.Null(Check(Red(12), Red(13), Red(1), Joker));
            var high = Check(Red(11), Red(12), Red(13));
            Assert.AreEqual(36, high.Points);
            Assert.Null(high.Extend(Red(1), Wild));
            Assert.IsEmpty(HandPlanner.PlanHand(wrap, Wild).Groups);
            Assert.AreEqual(36, HandPlanner.PlanHand(wrap.Append(Joker), Wild).Points);
            Assert.IsNull(Check(Red(13), Red(1), Red(2)));
            Assert.IsNull(Check(Red(1), Red(2), Red(4)));
            Assert.IsNull(Check(Red(1), Red(2), new Tile(30)));
            Assert.AreEqual(MeldKind.Run, Check(Red(4), Red(2), Red(3)).Kind);
        }

        [Test]
        public void GroupsRequireDistinctColors()
        {
            var group = Check(Red(3), new Tile(30), new Tile(56));
            Assert.AreEqual(MeldKind.Group, group.Kind);
            Assert.IsNull(group.Extend(new Tile(31), Wild));
            var four = group.Extend(new Tile(82), Wild);
            Assert.AreEqual(12, four.Points);
            Assert.IsNull(four.Extend(Joker, Wild));
            Assert.IsNull(Check(Red(3), new Tile(5), new Tile(30)));
        }

        [Test]
        public void PairsAndJokers()
        {
            Assert.AreEqual(MeldKind.Pair, Check(Red(3), new Tile(5)).Kind);
            Assert.AreEqual(22, Check(Red(11), Joker).Points);
            Assert.IsNull(Check(Red(11), new Tile(46)));
            Assert.IsNull(Check(Red(3), Red(3)));
            Assert.AreEqual(30, Check(Red(9), Joker, Red(11)).Points);
            Assert.AreEqual(36, Check(Red(12), Joker, new Tile(48)).Points);
            Assert.AreEqual(39, Check(Red(13), Joker, new Tile(79)).Points);
        }

        [Test]
        public void ExtendBothEndsAndLockJoker()
        {
            var run = Check(Red(4), Joker, Red(6));
            Assert.AreEqual(1, run.SwapIndex(Red(5), Wild));
            Assert.AreEqual(-1, run.SwapIndex(Red(7), Wild));
            Assert.AreEqual(18, run.Extend(Red(3), Wild).Points);
            Assert.AreEqual(22, run.Extend(Red(7), Wild).Points);
            Assert.IsNull(run.Extend(Red(8), Wild));
        }

        [Test]
        public void PlannerFindsDisjointHighScore()
        {
            // The tempting group of tens would break two runs.
            var hand = new[] { Red(9), Red(10), Red(11), new Tile(42), new Tile(44),
                new Tile(46), new Tile(70), new Tile(72), Joker };
            var plan = HandPlanner.PlanHand(hand, Wild);
            Assert.AreEqual(93, plan.Points);
            Assert.AreEqual(9, plan.Groups.SelectMany(g => g).Distinct().Count());
            Assert.AreEqual(plan.Points, plan.Groups.Sum(g => Check(g.Select(i => new Tile(i)).ToArray()).Points));
            Assert.AreEqual(0, HandPlanner.PlanHand(hand, Wild, 104).Points);
        }

        [Test]
        public void PlannerUsesCopiesAndJokersForPairs()
        {
            var pairs = HandPlanner.BestPairs(new[] { Red(1), new Tile(1), Red(2), Red(3),
                Joker, new Tile(79) }, Wild);
            Assert.AreEqual(3, pairs.Length);
            Assert.AreEqual(6, pairs.SelectMany(p => p).Distinct().Count());
        }

        [Test]
        public void DenseTwentyTwoTilePlan()
        {
            var hand = Enumerable.Range(6, 20).Select(i => new Tile(i))
                .Concat(new[] { Joker, new Tile(79) }).ToArray();
            var timer = Stopwatch.StartNew();
            var plan = HandPlanner.PlanHand(hand, Wild);
            timer.Stop();
            System.Console.WriteLine($"Dense plan {timer.Elapsed.TotalMilliseconds:F2} ms");
            Assert.GreaterOrEqual(plan.Points, 170);
            Assert.Less(timer.Elapsed.TotalMilliseconds, 50);
        }

        [Test]
        public void AllScoringModifiers()
        {
            int Score(Opening opening, int penalties = 0, bool win = false, bool last = false,
                bool instant = false, bool pairWinner = false) =>
                Scoring.Score(new[] { Red(8), Joker, new Tile(104) }, Wild,
                    opening, penalties, win, last, instant, pairWinner);
            Assert.AreEqual(-101, Score(Opening.Normal, win: true));
            Assert.AreEqual(-202, Score(Opening.Normal, win: true, last: true));
            Assert.AreEqual(-202, Score(Opening.Normal, win: true, instant: true));
            Assert.AreEqual(-202, Score(Opening.Normal, win: true, instant: true, last: true));
            Assert.AreEqual(202, Score(Opening.None));
            Assert.AreEqual(110, Score(Opening.Normal));
            Assert.AreEqual(422, Score(Opening.Pairs, 101));
            Assert.AreEqual(404, Score(Opening.None, pairWinner: true));
            Assert.AreEqual(440, Score(Opening.Pairs, pairWinner: true));
            Assert.AreEqual(-101, Score(Opening.Pairs, win: true, pairWinner: true));
            Assert.AreEqual(101, Score(Opening.Pairs, 101, win: true, pairWinner: true));
        }
    }
}
