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
        public void StrongChessBotBeatsWeakOne()
        {
            int points = 0;
            for (int i = 0; i < 2; i++)
            {
                var g = new ChessGame(i);
                var r = new Random(5 + i);
                while (!g.Over && g.Plies < 300)
                {
                    int m = ChessBot.Choose(g.Position, g.Turn == 0 ? 3 : 0, r);
                    var (from, to, promote) = BoardGame.DecodeMove(m);
                    Assert.IsTrue(g.Move(g.Turn, from, to, promote), g.LastError);
                }
                if (g.Winners.Length == 1 && g.Winners[0] == 0) points++;
                else Console.WriteLine($"{g.Ending} {g.Plies} {string.Join(",", Enumerable.Range(0, 64).Select(g.Cell))}");
            }
            Assert.AreEqual(2, points);
        }

        // ---------- Türk daması ----------

        static string[] Names(DamaGame g) => g.Legal.Select(m => BoardGame.DecodeMove(m)).Select(m => BoardGame.SquareName(m.from) + BoardGame.SquareName(m.to)).OrderBy(x => x).ToArray();

        [Test]
        public void DamaOpensWithFrontRowOnly()
        {
            var g = new DamaGame();
            Assert.AreEqual(8, g.Legal.Count, "Önde sekiz taş bir ileri gider; yanlar dolu");
            Assert.AreEqual(1, g.Cell(Sq("a2")));
            Assert.AreEqual(0, g.Cell(Sq("a1")));
            Play(g, "b3b4", "h6h5");
            CollectionAssert.Contains(Names(g), "c3b3", "Yana gidebilir");
            CollectionAssert.DoesNotContain(Names(g), "b4b3", "Geri gidemez");
        }

        [Test]
        public void DamaCaptureIsForcedAndTakesTheMost()
        {
            // b3 bir taş, d3 iki taş alabilir: yalnızca d3 oynanır.
            var g = new DamaGame(0, new DamaBoard("b3 d3 h1", "b4 d4 d6 h8"));
            CollectionAssert.AreEqual(new[] { "d3d5" }, Names(g));
            Assert.IsFalse(g.Move(0, Sq("b3"), Sq("b5")));
            Play(g, "d3d5");
            Assert.AreEqual(0, g.Turn, "Alış sürüyor");
            Assert.AreEqual(Sq("d5"), g.Chain);
            Play(g, "d5d7");
            Assert.AreEqual(1, g.Turn);
            Assert.AreEqual(0, g.Cell(Sq("d4")) + g.Cell(Sq("d6")));
        }

        [Test]
        public void DamaKingFliesAndCannotTurnBack()
        {
            // a1'deki dama a5'i uzaktan alır, a6-a8'e iner.
            var g = new DamaGame(0, new DamaBoard("A1 c1", "a5 h8 g8"));
            CollectionAssert.AreEqual(new[] { "a1a6", "a1a7", "a1a8" }, Names(g));
            // Geri dönüş yasağı: a6'ya inen dama arkasındaki a3'ü alamaz (a3 beyazın önünden geçilmişti).
            var b = new DamaBoard("A4", "a6 a2 h8 g8");
            g = new DamaGame(0, b);
            Play(g, "a4a7");
            Assert.AreEqual(1, g.Turn, "180 derece dönüp a2 alınamaz");
        }

        [Test]
        public void DamaManCrownsAtTheEndOfTheMove()
        {
            var g = new DamaGame(0, new DamaBoard("c6 a1", "c7 e8 h5 h6"));
            Play(g, "c6c8"); // son sıraya alarak girdi; e8'e uzanamaz (d8 boş, e8 bitişik değil)
            Assert.AreEqual(2, g.Cell(Sq("c8")));
            g = new DamaGame(0, new DamaBoard("c6 a1", "c7 d8 h5 h6"));
            Play(g, "c6c8");
            Assert.AreEqual(1, g.Cell(Sq("c8")), "Alış bitmeden dama olmaz");
            Play(g, "c8e8");
            Assert.AreEqual(2, g.Cell(Sq("e8")));
        }

        [Test]
        public void DamaEndings()
        {
            var g = new DamaGame(0, new DamaBoard("A1", "h7"));
            Assert.AreEqual("Damaya karşı tek taş kaldı", g.Ending);
            CollectionAssert.AreEqual(new[] { 0 }, g.Winners);
            g = new DamaGame(0, new DamaBoard("A1", "H7"));
            Assert.AreEqual(2, g.Winners.Length);
            g = new DamaGame(0, new DamaBoard("c3 c4 h1", "c5 h8"));
            Assert.IsFalse(g.Over);
            g = new DamaGame(0, new DamaBoard("b7", "b8", -1)); // siyahın taşı beyazı alır: b8, b7'nin üstünden b6'ya
            CollectionAssert.AreEqual(new[] { "b8b6" }, Names(g));
            Play(g, "b8b6");
            Assert.AreEqual("Taş kalmadı", g.Ending);
        }

        [Test]
        public void DamaBotsFinishAndStrongerWins()
        {
            int wins = 0;
            for (int i = 0; i < 4; i++)
            {
                var g = new DamaGame(i % 2);
                var r = new Random(31 + i);
                while (!g.Over && g.Plies < 400)
                    foreach (int m in DamaBot.Choose(g.Position, g.Turn == 0 ? 3 : 0, r))
                    {
                        var (from, to, _) = BoardGame.DecodeMove(m);
                        Assert.IsTrue(g.Move(g.Turn, from, to), g.LastError);
                    }
                Assert.IsTrue(g.Over, "Oyun bitmeli");
                if (g.Winners.Length == 1 && g.Winners[0] == 0) wins++;
            }
            Assert.GreaterOrEqual(wins, 3);
        }

        [Test]
        public void DamaNeverLeavesTheBoardInAnImpossibleState()
        {
            var r = new Random(7);
            for (int game = 0; game < 40; game++)
            {
                var g = new DamaGame(game % 2);
                int pieces = 32;
                while (!g.Over && g.Plies < 600)
                {
                    int m = g.Legal[r.Next(g.Legal.Count)];
                    var (from, to, _) = BoardGame.DecodeMove(m);
                    Assert.IsTrue(g.Move(g.Turn, from, to));
                    int now = Enumerable.Range(0, 64).Count(s => g.Cell(s) != 0);
                    Assert.That(pieces - now, Is.InRange(0, 1), "Adım başına en çok bir taş kalkar");
                    pieces = now;
                    for (int s = 0; s < 8 && g.Chain < 0; s++)
                        Assert.IsFalse(g.Cell(s) == -1 || g.Cell(56 + s) == 1, "Son sırada taş kalmaz, dama olur");
                }
                Assert.IsTrue(g.Over);
            }
        }
    }
}
