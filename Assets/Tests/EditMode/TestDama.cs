using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Bot;
using Okey.Core.Dama;

namespace Okey.Tests
{
    public class TestDama
    {
        static DamaPiece[] EmptyBoard() => new DamaPiece[DamaGame.Squares];
        static int S(int r, int c) => DamaGame.Sq(r, c);

        [Test]
        public void InitialSetupPlaces16PiecesOnRows2And3WithRow1Empty()
        {
            var g = new DamaGame();
            Assert.AreEqual(DamaGame.White, g.Turn, "Beyaz oyuna başlar.");
            Assert.AreEqual(16, g.PieceCount(DamaGame.White));
            Assert.AreEqual(16, g.PieceCount(DamaGame.Black));

            for (int c = 0; c < 8; c++)
            {
                Assert.AreEqual(DamaPiece.Empty, g.At(0, c), "Beyaz arka sırası (1. sıra) boş olmalı.");
                Assert.AreEqual(DamaPiece.WhiteMan, g.At(1, c), "2. sıra Beyaz yoz taş.");
                Assert.AreEqual(DamaPiece.WhiteMan, g.At(2, c), "3. sıra Beyaz yoz taş.");
                Assert.AreEqual(DamaPiece.Empty, g.At(3, c));
                Assert.AreEqual(DamaPiece.Empty, g.At(4, c));
                Assert.AreEqual(DamaPiece.BlackMan, g.At(5, c), "6. sıra Siyah yoz taş.");
                Assert.AreEqual(DamaPiece.BlackMan, g.At(6, c), "7. sıra Siyah yoz taş.");
                Assert.AreEqual(DamaPiece.Empty, g.At(7, c), "Siyah arka sırası (8. sıra) boş olmalı.");
            }
        }

        [Test]
        public void NormalPieceMovesOnlyForwardLeftRightNeverBackwardOrDiagonal()
        {
            var b = EmptyBoard();
            b[S(3, 3)] = DamaPiece.WhiteMan;
            b[S(7, 7)] = DamaPiece.BlackMan;
            b[S(7, 6)] = DamaPiece.BlackMan;
            var g = new DamaGame();
            g.LoadPosition(b, DamaGame.White);

            var targets = g.GetLegalTargets(S(3, 3));
            CollectionAssert.AreEquivalent(new[] { S(4, 3), S(3, 2), S(3, 4) }, targets,
                "Yoz taş yalnızca ileri, sola ve sağa 1 kare yürüyebilir.");
            Assert.False(g.ApplyStep(DamaGame.White, S(3, 3), S(2, 3)), "Geri hareket yasak.");
            Assert.False(g.ApplyStep(DamaGame.White, S(3, 3), S(4, 4)), "Çapraz hareket yasak.");
            Assert.True(g.ApplyStep(DamaGame.White, S(3, 3), S(4, 3)));
            Assert.AreEqual(DamaPiece.WhiteMan, g.At(4, 3));
            Assert.AreEqual(DamaGame.Black, g.Turn);
        }

        [Test]
        public void MandatoryAndMaximumCaptureRuleAcrossPiecesAndPaths()
        {
            var b = EmptyBoard();
            // Taş A (1,1): tek taş yiyebilir (2,1 -> 3,1)
            b[S(1, 1)] = DamaPiece.WhiteMan;
            b[S(2, 1)] = DamaPiece.BlackMan;
            // Taş B (1,5): iki taşlık zorunlu zincir yiyebilir (2,5 -> 3,5, sonra 4,5 -> 5,5)
            b[S(1, 5)] = DamaPiece.WhiteMan;
            b[S(2, 5)] = DamaPiece.BlackMan;
            b[S(4, 5)] = DamaPiece.BlackMan;
            // Fazla siyah taş (1v1 beraberlik olmasın)
            b[S(7, 0)] = DamaPiece.BlackMan;

            var g = new DamaGame(maxCaptureRule: true);
            g.LoadPosition(b, DamaGame.White);

            Assert.True(g.MandatoryCaptureActive);
            CollectionAssert.AreEqual(new[] { S(1, 5) }, g.GetMovableSquares(),
                "Maksimum taş alma kuralı gereği yalnızca 2 taş yiyen (1,5) oynayabilir.");
            Assert.False(g.ApplyStep(DamaGame.White, S(1, 1), S(3, 1)), "Tek taşlık yeme reddedilmeli.");
            Assert.False(g.ApplyStep(DamaGame.White, S(1, 5), S(1, 4)), "Yeme varken sessiz hamle reddedilmeli.");

            // 1. atlayış: anında taş kaldırma + zincir devamı
            Assert.True(g.ApplyStep(DamaGame.White, S(1, 5), S(3, 5)));
            Assert.AreEqual(DamaPiece.Empty, g.At(2, 5), "Atlanan taş anında tahtadan kalkmalı.");
            Assert.AreEqual(DamaGame.White, g.Turn, "Çoklu yeme sürerken sıra değişmemeli.");
            Assert.AreEqual(S(3, 5), g.ChainSquare);

            // 2. atlayış: zincir biter, sıra Siyah'a geçer
            Assert.True(g.ApplyStep(DamaGame.White, S(3, 5), S(5, 5)));
            Assert.AreEqual(DamaPiece.Empty, g.At(4, 5));
            Assert.AreEqual(DamaPiece.WhiteMan, g.At(5, 5));
            Assert.AreEqual(-1, g.ChainSquare);
            Assert.AreEqual(DamaGame.Black, g.Turn);
        }

        [Test]
        public void ImmediateRemovalAllowsDamaToPassThroughVacatedSquareAndBlocks180Reverse()
        {
            var b = EmptyBoard();
            // Beyaz Dama (0,2): yukarıda (2,2)'deki siyahı yiyip (4,2)'ye inebilir;
            // (4,2)'den sağda (4,4)'ü yiyip (4,5)'e iner (90° dönüş serbest).
            // Ayrıca (0,2) ile (2,2) arasında aşağıda (1,2) yerine (0,2)'de siyah yok,
            // ve geri dönüş yasağını test etmek için (3,2) değil (0,2)'ye siyah koyup Dama'yı (1,2)'ye koyalım:
            // Dama (2,2): yukarı (3,2)'yi yiyip (4,2)'ye iner; aşağıda (1,2)'de siyah olsa bile 180° geri dönüp yiyemez!
            b[S(2, 2)] = DamaPiece.WhiteDama;
            b[S(3, 2)] = DamaPiece.BlackMan;
            b[S(1, 2)] = DamaPiece.BlackMan; // 180° geride — aynı zincirde yenemez!
            b[S(4, 5)] = DamaPiece.BlackMan; // 90° sağda — yenebilir!
            b[S(7, 7)] = DamaPiece.BlackMan; // ekstra siyah

            var g = new DamaGame();
            g.LoadPosition(b, DamaGame.White);

            // 2 taşlık zincir yalnızca yukarı (3,2) -> (4,2) -> sağa (4,5) -> (4,6)/(4,7)
            Assert.True(g.ApplyStep(DamaGame.White, S(2, 2), S(4, 2)));
            Assert.AreEqual(DamaPiece.Empty, g.At(3, 2), "Anında kalkmalı.");
            Assert.AreEqual(S(4, 2), g.ChainSquare);

            // 180° geri dönüşle (1,2)'yi yemek kesinlikle yasak olmalı!
            var nextTargets = g.GetLegalTargets(S(4, 2));
            Assert.False(nextTargets.Contains(S(0, 2)), "Dama çoklu yemede 180° geri dönemez.");
            CollectionAssert.AreEquivalent(new[] { S(4, 6), S(4, 7) }, nextTargets,
                "Dama rakip taşın arkasındaki herhangi bir boş kareye inebilir.");

            Assert.True(g.ApplyStep(DamaGame.White, S(4, 2), S(4, 7)));
            Assert.AreEqual(DamaPiece.Empty, g.At(4, 5));
            Assert.AreEqual(DamaPiece.WhiteDama, g.At(4, 7));
            Assert.AreEqual(DamaGame.Black, g.Turn);
        }

        [Test]
        public void PromotionToDamaGrantsFlyingOrthogonalMovement()
        {
            var b = EmptyBoard();
            b[S(6, 3)] = DamaPiece.WhiteMan;
            b[S(1, 0)] = DamaPiece.BlackMan;
            b[S(1, 7)] = DamaPiece.BlackMan;
            var g = new DamaGame();
            g.LoadPosition(b, DamaGame.White);

            Assert.True(g.ApplyStep(DamaGame.White, S(6, 3), S(7, 3)));
            Assert.AreEqual(DamaPiece.WhiteDama, g.At(7, 3), "8. sıraya ulaşan Beyaz taş Dama olmalı.");

            // Siyah herhangi bir hamle yapsın
            Assert.True(g.ApplyStep(DamaGame.Black, S(1, 0), S(1, 1)));

            // Şimdi Beyaz Dama 4 dik yönde serbestçe uzun mesafe uçabilmeli (örn. (7,3) -> (0,3))
            var damaTargets = g.GetLegalTargets(S(7, 3));
            Assert.Contains(S(0, 3), damaTargets);
            Assert.Contains(S(7, 0), damaTargets);
            Assert.Contains(S(7, 7), damaTargets);
            Assert.True(g.ApplyStep(DamaGame.White, S(7, 3), S(0, 3)));
            Assert.AreEqual(DamaPiece.WhiteDama, g.At(0, 3));
        }

        [Test]
        public void WinByEliminationStalemateAndAutomaticOneVsOneDraw()
        {
            // 1) Rakibin son taşını yiyerek kazanma
            var b1 = EmptyBoard();
            b1[S(3, 3)] = DamaPiece.WhiteMan;
            b1[S(1, 1)] = DamaPiece.WhiteMan;
            b1[S(4, 3)] = DamaPiece.BlackMan;
            var g1 = new DamaGame();
            g1.LoadPosition(b1, DamaGame.White);
            Assert.True(g1.ApplyStep(DamaGame.White, S(3, 3), S(5, 3)));
            Assert.AreEqual(DamaStage.Finished, g1.Stage);
            Assert.AreEqual(DamaGame.White, g1.Winner);
            Assert.AreEqual(DamaEndReason.Elimination, g1.EndReason);

            // 2) 1'e 1 otomatik beraberlik (2 siyah varken biri yenince 1v1 kalır -> anında beraberlik!)
            var b2 = EmptyBoard();
            b2[S(3, 3)] = DamaPiece.WhiteDama;
            b2[S(4, 3)] = DamaPiece.BlackMan;
            b2[S(7, 7)] = DamaPiece.BlackMan;
            var g2 = new DamaGame(oneVsOneDraw: true);
            g2.LoadPosition(b2, DamaGame.White);
            Assert.True(g2.ApplyStep(DamaGame.White, S(3, 3), S(5, 3)));
            Assert.AreEqual(DamaStage.Finished, g2.Stage);
            Assert.AreEqual(-1, g2.Winner);
            Assert.AreEqual(DamaEndReason.OneVsOneDraw, g2.EndReason);

            // 3) Hamle kalmaması (Stalemate) ile kazanma
            var b3 = EmptyBoard();
            // Siyah köşede sıkışmış: (0,0)'da iki siyah taş olsa ama siyahın önü kapalı:
            // (0,0) = BlackMan, (0,1) = BlackMan, (0,2) = WhiteMan, (1,0) = WhiteMan, (1,1) = WhiteMan, (2,0) = WhiteMan
            // Siyah (0,0) aşağı gidemez (tahta sınırı), sola gidemez (sınır), sağda (0,1) kendi taşı.
            // Siyah (0,1) aşağı gidemez, solda (0,0) kendi taşı, sağda (0,2) Beyaz taş ve arkası (0,3) Beyaz taşla kapalı!
            b3[S(0, 0)] = DamaPiece.BlackMan;
            b3[S(0, 1)] = DamaPiece.BlackMan;
            b3[S(0, 2)] = DamaPiece.WhiteMan;
            b3[S(0, 3)] = DamaPiece.WhiteMan;
            b3[S(4, 4)] = DamaPiece.WhiteMan; // Beyaz hamle yapınca sıra Siyah'a geçecek
            var g3 = new DamaGame();
            g3.LoadPosition(b3, DamaGame.White);
            Assert.True(g3.ApplyStep(DamaGame.White, S(4, 4), S(5, 4)));
            Assert.AreEqual(DamaStage.Finished, g3.Stage);
            Assert.AreEqual(DamaGame.White, g3.Winner);
            Assert.AreEqual(DamaEndReason.Stalemate, g3.EndReason);
        }

        [Test]
        public void BotAlphaBetaFindsWinningCaptureAndPlaysLegalMoves()
        {
            var b = EmptyBoard();
            b[S(2, 2)] = DamaPiece.WhiteMan;
            b[S(3, 2)] = DamaPiece.BlackMan;
            b[S(5, 2)] = DamaPiece.BlackMan;
            b[S(7, 7)] = DamaPiece.BlackMan;
            var g = new DamaGame();
            g.LoadPosition(b, DamaGame.White);

            var move = DamaBot.ChooseMove(g, Difficulty.Hard, new Random(42));
            Assert.NotNull(move);
            Assert.AreEqual(2, move.CaptureCount, "Bot 2 taşlık zorunlu zinciri seçmeli.");
            foreach (var step in move.Steps)
                Assert.True(g.ApplyStep(DamaGame.White, step.From, step.To));

            // Standart başlangıçtan birkaç hamle oynat: hızlı ve yasal olmalı
            var full = new DamaGame();
            var rng = new Random(7);
            for (int ply = 0; ply < 16 && full.Stage == DamaStage.Playing; ply++)
            {
                var best = DamaBot.ChooseMove(full, Difficulty.Normal, rng);
                Assert.NotNull(best);
                foreach (var st in best.Steps)
                    Assert.True(full.ApplyStep(full.Turn, st.From, st.To));
            }
            Assert.Greater(full.MoveCount, 0);
        }

        [Test]
        public void StrongerDamaBotWinsButEasyOneIsBeatable()
        {
            // Aynı güçler karşılıklı oynar; usta yeni başlayana karşı maçların çoğunu alır.
            int points = 0;
            const int games = 8;
            for (int i = 0; i < games; i++)
            {
                var g = new DamaGame();
                var r = new Random(40 + i);
                int strong = i % 2, ply = 0;
                while (g.Stage == DamaStage.Playing && ply++ < 200)
                    foreach (var st in DamaBot.ChooseMove(g, g.Turn == strong ? 4 : 0, r).Steps)
                        Assert.True(g.ApplyStep(g.Turn, st.From, st.To));
                points += g.Winner == strong ? 2 : g.Winner < 0 ? 1 : 0;
            }
            Assert.Greater(points, games * 3 / 2);
        }
    }
}
