using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Board;

namespace Okey.Tests
{
    public class TestBoard
    {
        static int Sq(string s) => s[0] - 'a' + (s[1] - '1') * 8;

        static void Play(BoardGame g, params string[] moves)
        {
            foreach (var m in moves)
                Assert.IsTrue(g.Move(g.Turn, Sq(m), Sq(m.Substring(2)), m.Length > 4 ? "  nbrq".IndexOf(m[4]) : 0), $"{m}: {g.LastError}");
        }

        // ---------- Satranç ----------

        // Bilinen hamle sayıları: rok, geçerken alma, terfi ve şah kurallarının tamamını denetler.
        [TestCase(ChessBoard.Start, 3, 8902)]
        [TestCase(ChessBoard.Start, 4, 197281)]
        [TestCase("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3, 97862)]
        [TestCase("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43238)]
        [TestCase("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467)]
        [TestCase("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62379)]
        public void ChessMoveCountsMatchKnownPositions(string fen, int depth, long count)
        {
            var b = new ChessBoard(fen);
            ulong key = b.Key;
            Assert.AreEqual(count, b.Perft(depth));
            Assert.AreEqual(key, b.Key, "Geri alma konumu bozmamalı");
        }

        [Test]
        public void ChessScholarsMateEndsTheGame()
        {
            var g = new ChessGame(1); // beyaz 1. koltukta
            Assert.AreEqual(1, g.Turn);
            Assert.IsFalse(g.Move(0, Sq("e7"), Sq("e5")), "Sıra beyazda");
            Assert.IsFalse(g.Move(1, Sq("e2"), Sq("e5")));
            Play(g, "e2e4", "e7e5", "f1c4", "b8c6", "d1h5", "g8f6", "h5f7");
            Assert.IsTrue(g.Over);
            CollectionAssert.AreEqual(new[] { 1 }, g.Winners);
            Assert.AreEqual("Şah mat", g.Ending);
            Assert.IsTrue(g.TakeEvents().Any(e => e.Kind == BoardEventKind.Won));
        }

        [Test]
        public void ChessDrawsShareThePot()
        {
            var stale = new ChessGame(0, "7k/5Q2/8/8/8/8/8/K7 w - - 0 1");
            Play(stale, "f7f8"); // önce şah: mat değil
            Assert.IsTrue(stale.Check);
            stale = new ChessGame(0, "7k/8/8/6Q1/8/8/8/K7 w - - 0 1");
            Play(stale, "g5g6");
            Assert.AreEqual("Pat", stale.Ending);
            CollectionAssert.AreEqual(new[] { 0, 1 }, stale.Winners);

            var repeat = new ChessGame();
            for (int i = 0; i < 2; i++) Play(repeat, "g1f3", "g8f6", "f3g1", "f6g8");
            Assert.IsTrue(repeat.Over, "Üçüncü tekrar");
            Assert.AreEqual(2, repeat.Winners.Length);

            var bare = new ChessGame(0, "7k/6q1/8/8/8/8/1B6/K7 w - - 0 1");
            Play(bare, "b2g7");
            Assert.AreEqual(2, bare.Winners.Length, "Tek fil mat edemez");
        }

        [Test]
        public void ChessPromotionPicksThePiece()
        {
            var g = new ChessGame(0, "8/P6k/8/8/8/8/8/K7 w - - 0 1");
            Assert.AreEqual(4, g.Legal.Count(m => BoardGame.DecodeMove(m).from == Sq("a7")));
            Play(g, "a7a8n");
            Assert.AreEqual(ChessBoard.Knight, g.Cell(Sq("a8")));
            g = new ChessGame(0, "8/P6k/8/8/8/8/8/K7 w - - 0 1");
            Play(g, "a7a8");
            Assert.AreEqual(ChessBoard.Queen, g.Cell(Sq("a8")), "Seçilmezse vezir");
        }

        [Test]
        public void ClockResignAndDrawOffer()
        {
            var g = new ChessGame();
            Assert.IsFalse(g.Spend(599));
            Play(g, "e2e4");
            Assert.IsFalse(g.Spend(599));
            Play(g, "e7e5");
            Assert.IsTrue(g.Spend(2));
            CollectionAssert.AreEqual(new[] { 1 }, g.Winners);

            g = new ChessGame();
            Assert.IsTrue(g.OfferDraw(0));
            Assert.IsFalse(g.OfferDraw(0), "Üst üste önerilmez");
            Assert.IsTrue(g.DeclineDraw(1));
            Assert.IsTrue(g.OfferDraw(1));
            Play(g, "e2e4");
            Assert.AreEqual(-1, g.DrawOffer, "Hamle öneriyi reddeder");
            Assert.IsTrue(g.Resign(1));
            CollectionAssert.AreEqual(new[] { 0 }, g.Winners);

            g = new ChessGame();
            g.OfferDraw(0);
            Assert.IsTrue(g.OfferDraw(1));
            Assert.AreEqual(2, g.Winners.Length);
        }

        [Test]
        public void ChessBotFindsMateAndHangingQueen()
        {
            // Bir hamlede mat.
            int m = ChessBot.Choose(new ChessBoard("6k1/5ppp/8/8/8/8/5PPP/3R2K1 w - - 0 1"), 4, new Random(1));
            Assert.AreEqual(BoardGame.EncodeMove(Sq("d1"), Sq("d8")), m);
            // Bedava vezir.
            m = ChessBot.Choose(new ChessBoard("rnb1kbnr/pppp1ppp/8/4p1q1/4P3/3P4/PPP2PPP/RNBQKBNR w KQkq - 0 1"), 3, new Random(1));
            Assert.AreEqual(BoardGame.EncodeMove(Sq("c1"), Sq("g5")), m);
        }

        [Test]
        public void EasyChessBotSometimesFallsForAGuardedPawn()
        {
            // d5'teki piyonu e6 korur: alan vezirini kaptırır. Kolay rakip arada bu tuzağa düşer, en güçlüsü hiç düşmez.
            int Falls(int level) => Enumerable.Range(0, 60).Count(seed => ChessBot.Choose(new ChessBoard("4k3/8/4p3/3p4/8/8/3Q4/4K3 w - - 0 1"), level, new Random(seed))
                == BoardGame.EncodeMove(Sq("d2"), Sq("d5")));
            Assert.That(Falls(0), Is.InRange(4, 50));
            Assert.AreEqual(0, Falls(5));
        }

        [Test]
        public void StrongChessBotBeatsWeakOne()
        {
            int points = 0;
            for (int i = 0; i < 2; i++)
            {
                var g = new ChessGame(i);
                var r = new Random(5 + i);
                while (!g.Over && g.Plies < 300)
                {
                    int m = ChessBot.Choose(g.Position, g.Turn == 0 ? 4 : 0, r);
                    var (from, to, promote) = BoardGame.DecodeMove(m);
                    Assert.IsTrue(g.Move(g.Turn, from, to, promote), g.LastError);
                }
                if (g.Winners.Length == 1 && g.Winners[0] == 0) points++;
                else Console.WriteLine($"{g.Ending} {g.Plies} {string.Join(",", Enumerable.Range(0, 64).Select(g.Cell))}");
            }
            Assert.AreEqual(2, points);
        }
    }
}
