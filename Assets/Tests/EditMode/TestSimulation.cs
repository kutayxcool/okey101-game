using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Tests
{
    public class TestSimulation
    {
        [Test]
        public void TwoHundredHands()
        {
            var bots = new[] { new BotPlayer(Difficulty.Easy), new BotPlayer(),
                new BotPlayer(Difficulty.Hard), new BotPlayer(Difficulty.Hard) };
            int finishes = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var game = new GameState(seed);
                int steps = 0;
                while (!game.Finalized)
                {
                    if (++steps > 400) Assert.Fail($"Seed {seed} did not terminate");
                    var state = game.View(game.Turn);
                    int seat = state.Phase == Phase.HandEnd
                        ? Array.FindIndex(state.Seats, p => !p.Confirmed) : state.Turn;
                    var view = seat == state.Turn ? state : game.View(seat);
                    var action = bots[seat].DecideAction(view);
                    if (action.Kind == ActionKind.Discard)
                        // Okey yalnızca bitiş taşı olarak atılır.
                        Assert.True(!new Tile(action.TileId).IsJoker(view.Okey) || view.Hand.Count() == 1);
                    var result = action.Execute(game);
                    if (!result.Ok || result.Warning)
                        Assert.Fail($"{seed}/{steps} {action.Kind} {result.Message}");
                    var after = game.View(seat);
                    int count = 1 + after.StackCount + after.Table.Sum(m => m.Tiles.Count)
                        + after.Seats.Sum(p => p.Count + p.Discards.Length);
                    Assert.AreEqual(106, count);
                }
                if (game.Finisher.HasValue) finishes++;
                var end = game.View(0);
                var visible = end.Table.SelectMany(m => m.Tiles)
                    .Concat(end.Seats.SelectMany(s => s.Discards))
                    .Concat(Enumerable.Range(0, 4).SelectMany(s => game.View(s).Hand))
                    .Append(end.Indicator).ToArray();
                Assert.AreEqual(106 - end.StackCount, visible.Distinct().Count());
            }
            Console.WriteLine($"Finishes: {finishes}");
            Assert.Greater(finishes, 0);
        }
    }
}
