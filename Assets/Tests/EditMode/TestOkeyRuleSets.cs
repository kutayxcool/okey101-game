using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core;

namespace Okey.Tests
{
    // Kural setleri, süre hamlesi ve destenin bitişi.
    public partial class TestGameState
    {
        [Test]
        public void TimeoutReturnsTakenTileWithoutPenalty()
        {
            var game = Deal(Flatten(Runs(20, 46, 72)), 90);
            Ok(game.TakeDiscard(1));
            Assert.True(game.PlayTimeout(1));
            var v = game.View(1);
            Assert.AreEqual(0, v.Seats[1].Penalties);
            Assert.AreEqual(90, v.Seats[0].Discards.Last().Id);
            Assert.AreEqual(21, v.Hand.Count());
            Assert.AreEqual(1, v.Seats[1].Discards.Length);
            Assert.AreEqual(2, game.Turn);
        }

        [Test]
        public void TimeoutPlaysEveryPhaseToTheEndWithoutPenalty()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var game = new GameState(seed);
                for (int i = 0; i < 60 && game.Phase != Phase.HandEnd; i++) Assert.True(game.PlayTimeout(game.Turn));
                Assert.AreEqual(Phase.HandEnd, game.Phase);
                Assert.True(game.View(0).Seats.All(s => s.Penalties == 0));
            }
        }

        [Test]
        public void FirstPlayerMayOpenBeforeTheFirstDiscard()
        {
            var runs = Runs(20, 46, 72);
            var game = Room(new RoomRules(), Flatten(runs), Array.Empty<int>());
            Ok(game.OpenMelds(0, runs));
            NextTurn(game);
            Assert.AreEqual(1, game.Turn);
        }

        [TestCase(false, 101)]
        [TestCase(true, 0)]
        public void TileForAnyMeldIsChargedOnlyInCommonRules(bool house, int expected)
        {
            var runs = Runs(20, 46, 72);
            var game = Room(new RoomRules { HouseRules = house }, new[] { 100 }, Flatten(runs), new[] { 18 });
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            NextTurn(game);
            Ok(game.DrawFromStack(2));
            // Per 1. koltuğun; atan 2. koltuk, sıradaki 3. koltuk.
            Ok(game.Discard(2, 18));
            Assert.AreEqual(expected, game.View(2).Seats[2].Penalties);
        }

        [TestCase(false, 404)]
        [TestCase(true, 202)]
        public void FinishingWithOkeyDoublesOthers(bool house, int expected)
        {
            var runs = Runs(0, 6, 12, 18, 26, 38, 32);
            var game = Room(new RoomRules { HouseRules = house }, new[] { 0 }, Flatten(runs).Skip(1).Append(78).ToArray());
            Ok(game.Discard(0, 0));
            Ok(game.TakeDiscard(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.Discard(1, 78));
            var v = game.View(1);
            Assert.AreEqual(-202, v.Seats[1].HandScore);
            foreach (int s in new[] { 2, 3 }) Assert.AreEqual(expected, v.Seats[s].HandScore);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OkeyTakenFromMeldMustBeUsedInCommonRules(bool house)
        {
            var runs = Runs(20, 46, 72);
            runs[0][1] = 78;
            var game = Room(new RoomRules { HouseRules = house }, new[] { 100 }, Flatten(runs).Concat(new[] { 22, 2 }).ToArray());
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            Ok(game.AddToMeld(1, 0, 22, swap: true));
            Assert.AreEqual(house ? (int?)null : 78, game.View(1).MustUseOkey?.Id);
            if (!house)
            {
                Reject(game.Discard(1, 2));
                Reject(game.Discard(1, 78));
                Ok(game.AddToMeld(1, 0, 78));
                Assert.Null(game.View(1).MustUseOkey);
            }
            Ok(game.Discard(1, 2));
            Assert.AreEqual(2, game.Turn);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LastDiscardMayStillBeTakenWhenStackIsEmpty(bool take)
        {
            var runs = Runs(20, 46, 72);
            var game = Room(new RoomRules { Penalties = false }, new[] { 100, 18 }, Flatten(runs));
            Ok(game.Discard(0, 100));
            Ok(game.DrawFromStack(1));
            Ok(game.OpenMelds(1, runs));
            while (game.View(0).StackCount > 0)
            {
                int s = game.Turn;
                if (game.Phase == Phase.MustDraw) Ok(game.DrawFromStack(s));
                if (game.View(0).StackCount == 0) break;
                var v = game.View(s);
                Ok(game.Discard(s, v.Hand.First(t => !t.IsJoker(v.Okey) && t.Id != 18).Id));
            }
            Assert.AreEqual(0, game.Turn);
            Ok(game.Discard(0, 18));
            // Taş 1. koltuğun perine işliyor: el bitmez, ona bir hamle daha kalır.
            Assert.AreEqual(Phase.MustDraw, game.Phase);
            Assert.AreEqual(1, game.Turn);
            if (take)
            {
                Ok(game.TakeDiscard(1));
                Ok(game.AddToMeld(1, 0, 18));
                var v = game.View(1);
                Ok(game.Discard(1, v.Hand.First(t => !t.IsJoker(v.Okey)).Id));
            }
            else Ok(game.DrawFromStack(1));
            Assert.AreEqual(Phase.HandEnd, game.Phase);
            Assert.Null(game.Finisher);
        }
    }
}
