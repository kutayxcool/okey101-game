using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Sport;

namespace Okey.Tests
{
    public class TestSport
    {
        // ---------- Dart ----------

        static bool Put(DartGame g, int number, int times)
        {
            var (x, y) = number == 0 ? (0, 200) : DartBoard.Middle(number, times);
            return g.Throw(g.Turn, x, y);
        }

        [Test]
        public void EverySliceHasSingleDoubleAndTreble()
        {
            for (int n = 1; n <= 20; n++)
                for (int t = 1; t <= 3; t++)
                {
                    var (x, y) = DartBoard.Middle(n, t);
                    var hit = DartBoard.Hit(x, y);
                    Assert.AreEqual((n, t, n * t), (hit.Number, hit.Times, hit.Points));
                }
            Assert.AreEqual(50, DartBoard.Hit(0, 0).Points);
            Assert.IsTrue(DartBoard.Hit(0, 0).Double);
            Assert.AreEqual(25, DartBoard.Hit(0, 12).Points);
            Assert.AreEqual(20, DartBoard.Hit(0, 60).Points, "20 yukarıda");
            Assert.AreEqual(6, DartBoard.Hit(60, 0).Points, "6 sağda");
            Assert.AreEqual(3, DartBoard.Hit(0, -60).Points, "3 aşağıda");
            Assert.AreEqual(11, DartBoard.Hit(-60, 0).Points, "11 solda");
            Assert.AreEqual(0, DartBoard.Hit(0, 180).Points, "halkanın dışı sayılmaz");
        }

        [Test]
        public void VisitCountsDownAndTurnPasses()
        {
            var g = new DartGame(2);
            for (int i = 0; i < 3; i++) Assert.IsTrue(Put(g, 20, 3));
            Assert.AreEqual(321, g.Score[0]);
            Assert.AreEqual(DartStage.VisitOver, g.Stage);
            Assert.IsTrue(g.TakeEvents().Any(e => e.Kind == DartEventKind.Max));
            Assert.IsFalse(Put(g, 20, 1), "oklar toplanmadan atılmaz");
            Assert.IsTrue(g.Next());
            Assert.AreEqual(1, g.Turn);
            Assert.IsFalse(g.Throw(0, 0, 0), "sırası olmayan atamaz");
            Assert.AreEqual(180, g.Average(0), .01);
        }

        [Test]
        public void MustFinishOnDouble()
        {
            var g = new DartGame(1, 301);
            for (int i = 0; i < 4; i++) { for (int k = 0; k < 3; k++) Put(g, 20, 1); g.Next(); }
            Assert.AreEqual(61, g.Score[0]);
            Put(g, 11, 1); Put(g, 10, 1);
            Assert.AreEqual(40, g.Score[0]);
            Put(g, 20, 1);
            g.Next();
            Assert.AreEqual(20, g.Score[0]);
            Put(g, 20, 1); // çiftsiz sıfır patlar
            Assert.IsTrue(g.Busted);
            Assert.AreEqual(20, g.Score[0]);
            g.Next();
            Put(g, 10, 1); Put(g, 9, 1); // 1 kaldı: patlar, tur başına döner
            Assert.IsTrue(g.Busted);
            Assert.AreEqual(20, g.Score[0]);
            g.Next();
            Put(g, 10, 2);
            Assert.AreEqual(DartStage.MatchOver, g.Stage);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void BullIsADoubleOut()
        {
            var g = new DartGame(1, 301);
            foreach (var (n, t) in new[] { (20, 3), (20, 3), (20, 3), (20, 3), (11, 1) }) { Put(g, n, t); if (g.Stage == DartStage.VisitOver) g.Next(); }
            Assert.AreEqual(50, g.Score[0]);
            Put(g, 25, 2);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void LegsRotateTheStarter()
        {
            var g = new DartGame(2, 301, 2, 1);
            Assert.AreEqual(1, g.Turn);
            void Leg(int winner)
            {
                while (g.Stage != DartStage.MatchOver && !g.LegWon)
                {
                    if (g.Turn == winner)
                    {
                        var road = DartBoard.Checkout(g.Score[g.Turn], g.DartsLeft);
                        if (road != null) Put(g, road[0].number, road[0].times); else Put(g, 20, 3);
                    }
                    else Put(g, 0, 1);
                    if (g.Stage == DartStage.VisitOver && !g.LegWon) g.Next();
                }
            }
            Leg(0);
            Assert.AreEqual(1, g.Legs[0]);
            g.Next();
            Assert.AreEqual(0, g.Turn, "ikinci legi öteki başlatır");
            Assert.AreEqual(301, g.Score[0]);
            Leg(0);
            Assert.AreEqual(0, g.Winner);
        }

        [Test]
        public void CheckoutsReallyFinish()
        {
            for (int score = 2; score <= 170; score++)
                for (int darts = 1; darts <= 3; darts++)
                {
                    var road = DartBoard.Checkout(score, darts);
                    if (road == null) continue;
                    Assert.LessOrEqual(road.Length, darts);
                    Assert.AreEqual(score, road.Sum(r => r.number * r.times));
                    Assert.AreEqual(2, road[^1].times);
                }
            Assert.IsNotNull(DartBoard.Checkout(170, 3));
            foreach (int dead in new[] { 169, 168, 166, 165, 163, 162, 159 }) Assert.IsNull(DartBoard.Checkout(dead, 3), dead.ToString());
        }

        [Test]
        public void StrongerDartBotsScoreMoreAndAlwaysFinish()
        {
            double last = 0;
            for (int level = 0; level <= 5; level++)
            {
                var random = new Random(7 + level);
                double darts = 0;
                const int Games = 60;
                for (int i = 0; i < Games; i++)
                {
                    var g = new DartGame(1);
                    int guard = 0;
                    while (g.Stage != DartStage.MatchOver)
                    {
                        var (x, y) = DartBot.Throw(g, level, random);
                        Assert.IsTrue(g.Throw(0, x, y));
                        if (g.Stage == DartStage.VisitOver) g.Next();
                        Assert.Less(++guard, 900);
                    }
                    darts += g.Thrown[0];
                }
                double average = 501 * 3 * Games / darts;
                Console.WriteLine($"dart botu {level}: üç ok ortalaması {average:0.0}, bitirme {darts / Games:0} ok");
                Assert.Greater(average, last);
                last = average;
            }
        }

        // ---------- Bilardo ----------

        static int[] Only(params (int ball, double x, double y)[] at)
        {
            var xy = Enumerable.Repeat(double.NaN, 32).ToArray();
            foreach (var (ball, x, y) in at) { xy[ball * 2] = x; xy[ball * 2 + 1] = y; }
            return PoolTable.Pack(xy);
        }

        [Test]
        public void SineTableMatchesMath()
        {
            for (int a = 0; a < PoolShot.FullTurn; a += 777)
            {
                var (s, c) = PoolTable.Direction(a);
                Assert.AreEqual(Math.Sin(a / 1000.0 * Math.PI / 180), s, 1e-9);
                Assert.AreEqual(Math.Cos(a / 1000.0 * Math.PI / 180), c, 1e-9);
            }
        }

        [Test]
        public void SameShotGivesSameResult()
        {
            var g = new PoolGame(new Random(3));
            var shot = PoolShot.To(1, .013, .95);
            var a = PoolTable.Run(g.Spec, g.Balls, 0, shot);
            var b = PoolTable.Run(g.Spec, g.Balls, 0, shot, false);
            CollectionAssert.AreEqual(a.Final, b.Final);
            Assert.AreEqual(a.Duration, b.Duration);
            Assert.Greater(a.Moments.Count(m => m.Kind == PoolSound.Ball), 15, "açılışta toplar dağılır");
            Console.WriteLine($"açılış {a.Duration:0.0} sn, {a.Frames.Count} kare, bant {a.Moments.Count(m => m.Kind == PoolSound.Rail)}, giren {string.Join(",", a.Potted)}");
        }

        [Test]
        public void BallsStayOnTheTableAndNeverOverlap()
        {
            var random = new Random(11);
            var spec = PoolSpec.Eight;
            int potted = 0;
            for (int i = 0; i < 120; i++)
            {
                var g = new PoolGame(random);
                var run = PoolTable.Run(spec, g.Balls, 0, PoolShot.To(1, (random.NextDouble() - .5) * .4, .4 + random.NextDouble() * .6, random.NextDouble() * 2 - 1, random.NextDouble() * 2 - 1), false);
                potted += run.Potted.Count;
                Assert.Less(run.Duration, 23);
                for (int p = 0; p < 16; p++)
                {
                    if (!PoolTable.On(run.Final, p)) { Assert.Contains(p, run.Potted); continue; }
                    double x = PoolTable.X(run.Final, p), y = PoolTable.Y(run.Final, p);
                    Assert.LessOrEqual(Math.Abs(x), spec.A + .04, $"{i}/{p}");
                    Assert.LessOrEqual(Math.Abs(y), spec.B + .04, $"{i}/{p}");
                    for (int q = p + 1; q < 16; q++)
                        if (PoolTable.On(run.Final, q))
                            Assert.Greater(Math.Sqrt(Math.Pow(x - PoolTable.X(run.Final, q), 2) + Math.Pow(y - PoolTable.Y(run.Final, q), 2)), 2 * spec.R - .0004);
                }
            }
            Console.WriteLine($"120 açılışta giren top: {potted}");
            Assert.Greater(potted, 20);
        }

        [Test]
        public void StraightShotPotsAndSpinMovesTheCueBall()
        {
            var spec = PoolSpec.Eight;
            var at = Only((0, -.3, 0), (1, 0, 0));
            double Stop(double top)
            {
                var run = PoolTable.Run(spec, at, 0, PoolShot.To(1, 0, .35, 0, top), false);
                Assert.AreEqual(1, run.FirstHit);
                return PoolTable.X(run.Final, 0);
            }
            double draw = Stop(-1), stun = Stop(-.3), follow = Stop(1);
            Console.WriteLine($"çekme {draw:0.00}, durdurma {stun:0.00}, takip {follow:0.00}");
            Assert.Less(draw, -.1);
            Assert.Less(Math.Abs(stun), .25);
            Assert.Greater(follow, .15);
            // Köşeye düz vuruş
            var m = spec.Mouth(5);
            var line = Only((0, m.x - .5, m.y - .5), (1, m.x - .25, m.y - .25));
            CollectionAssert.Contains(PoolTable.Run(spec, line, 0, PoolShot.To(1, 1, .3), false).Potted, 1);
            // Orta deliğe düz vuruş
            var side = Only((0, 0, -.3), (2, 0, 0));
            CollectionAssert.Contains(PoolTable.Run(spec, side, 0, PoolShot.To(0, 1, .25), false).Potted, 2);
        }

        [Test]
        public void SideSpinTurnsTheReboundAngle()
        {
            var at = Only((0, 0, 0));
            double End(double side) => PoolTable.X(PoolTable.Run(PoolSpec.Carom, at, 0, PoolShot.To(0, 1, .22, side), false).Final, 0);
            Assert.AreEqual(0, End(0), .001);
            Assert.Less(End(1) * End(-1), 0, "iki yan falso ters yönlere saptırır");
        }

        static PoolGame With(int[] balls, PoolGroup first, int turn = 0)
        {
            var g = new PoolGame(new Random(5), PoolVariant.EightBall, turn);
            typeof(PoolGame).GetProperty("Balls").SetValue(g, balls);
            typeof(PoolGame).GetField("breaking", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, false);
            typeof(PoolGame).GetProperty("InHand").SetValue(g, false);
            if (first != PoolGroup.Open)
            {
                g.Groups[turn] = first;
                g.Groups[1 - turn] = first == PoolGroup.Solids ? PoolGroup.Stripes : PoolGroup.Solids;
            }
            return g;
        }

        static void Play(PoolGame g, double dx, double dy, double power)
        {
            Assert.IsTrue(g.Shoot(g.Turn, PoolShot.To(dx, dy, power)), g.LastError);
            Assert.AreEqual(PoolStage.Rolling, g.Stage);
            Assert.IsTrue(g.Settle());
        }

        [Test]
        public void FirstPotDecidesTheGroupsAndKeepsTheTurn()
        {
            var g = With(Only((0, 0, -.3), (10, 0, 0), (3, .6, .1), (8, -.6, .1)), PoolGroup.Open);
            Play(g, 0, 1, .25);
            Assert.AreEqual(PoolGroup.Stripes, g.Groups[0]);
            Assert.AreEqual(PoolGroup.Solids, g.Groups[1]);
            Assert.AreEqual(0, g.Turn);
        }

        [Test]
        public void FoulsGiveTheWhiteBallAway()
        {
            // Iska
            var g = With(Only((0, -.5, 0), (3, .6, .3), (10, .5, -.3), (8, .7, 0)), PoolGroup.Solids);
            Play(g, -1, 0, .1);
            Assert.AreEqual("Hiçbir topa değmedi", g.Foul);
            Assert.AreEqual((1, true), (g.Turn, g.InHand));
            Assert.IsFalse(g.Place(1, .6, .3), "topun üstüne konmaz");
            Assert.IsTrue(g.Place(1, 0, .2));
            // Rakibin topuna önce değmek
            g = With(Only((0, 0, 0), (10, .3, 0), (3, -.6, .3), (8, .8, .3)), PoolGroup.Solids);
            Play(g, 1, 0, .3);
            Assert.AreEqual("Önce rakibin topuna değdi", g.Foul);
            // Beyazı sokmak: masaya geri gelir
            g = With(Only((0, 0, .2), (3, -.6, .3), (10, -.7, -.3), (8, .8, .3)), PoolGroup.Solids);
            Play(g, 0, 1, .3);
            Assert.AreEqual("Beyaz deliğe girdi", g.Foul);
            Assert.IsTrue(PoolTable.On(g.Balls, 0));
        }

        [Test]
        public void BlackBallWinsOrLoses()
        {
            var g = With(Only((0, 0, -.3), (8, 0, 0), (10, .6, .1)), PoolGroup.Solids);
            Play(g, 0, 1, .25);
            Assert.AreEqual(0, g.Winner);
            g = With(Only((0, 0, -.3), (8, 0, 0), (3, .6, .1), (10, -.6, .1)), PoolGroup.Solids);
            Play(g, 0, 1, .25);
            Assert.AreEqual(1, g.Winner, "erken siyah kaybettirir");
        }

        [Test]
        public void BreakMustStartBehindTheLine()
        {
            var g = new PoolGame(new Random(1));
            Assert.IsTrue(g.InHand);
            Assert.IsFalse(g.Place(0, 0, 0));
            Assert.IsTrue(g.Place(0, -.7, .1));
            Assert.IsFalse(g.Shoot(1, PoolShot.To(1, 0, .5)));
        }

        [Test]
        public void PoolBotsFinishGamesAndStrongerOnesWin([Values(0, 2, 4)] int weak)
        {
            int wins = 0, shots = 0, games = weak == 4 ? 12 : 20;
            for (int i = 0; i < games; i++)
            {
                var random = new Random(100 * weak + i);
                var g = new PoolGame(random, PoolVariant.EightBall, i & 1);
                int guard = 0;
                while (g.Stage != PoolStage.MatchOver && guard++ < 400)
                {
                    int level = g.Turn == 0 ? weak + 1 : weak;
                    var plan = PoolBot.Choose(g, level, random);
                    if (g.InHand && plan.Placed) Assert.IsTrue(g.Place(g.Turn, plan.X, plan.Y), g.LastError);
                    Assert.IsTrue(g.Shoot(g.Turn, plan.Shot), g.LastError);
                    g.Settle();
                    shots++;
                }
                Assert.AreEqual(PoolStage.MatchOver, g.Stage, "maç bitmedi");
                if (g.Winner == 0) wins++;
            }
            Console.WriteLine($"güç {weak + 1} - {weak}: {wins}/{games}, maç başına {shots / games} vuruş");
            Assert.GreaterOrEqual(wins, games / 2 - 2);
        }

        [Test]
        public void ThreeCushionBotsScore()
        {
            var random = new Random(9);
            var g = new PoolGame(random, PoolVariant.ThreeCushion);
            int shots = 0;
            while (g.Stage != PoolStage.MatchOver && shots < 400)
            {
                Assert.IsTrue(g.Shoot(g.Turn, PoolBot.Choose(g, 3, random).Shot));
                g.Settle();
                shots++;
            }
            Console.WriteLine($"üç bant: {g.Points[0]}-{g.Points[1]}, {shots} vuruş");
            Assert.AreEqual(PoolStage.MatchOver, g.Stage);
        }
    }
}
