using System;
using System.Collections.Generic;
using Okey.Core.Bot;

namespace Okey.Core.Dama
{
    /// <summary>
    /// Türk Daması yapay zekâsı: Alpha-Beta budamalı Minimax (güç 0..5).
    /// Her turu tam yeme zinciri olarak değerlendirir; taş sayısı, Dama değeri, terfi ilerlemesi ve hareketlilik puanlanır.
    /// </summary>
    public static class DamaBot
    {
        const int WinScore = 100000;
        const int ManValue = 100;
        const int DamaValue = 460;

        static readonly int[] WhiteAdvanceBonus = { 0, 0, 6, 14, 24, 38, 58, 0 };
        static readonly int[] BlackAdvanceBonus = { 0, 58, 38, 24, 14, 6, 0, 0 };
        static readonly int[] ColBonus = { 0, 3, 6, 8, 8, 6, 3, 0 };

        // Güç başına: kaç hamle ileri baktığı, değerlendirme hatası (taş = 100) ve gözden kaçırma olasılığı.
        static readonly (int depth, int noise, double miss)[] Levels =
        {
            (1, 30, .20), (1, 22, .08), (2, 24, .16), (2, 14, .07), (3, 12, .06), (3, 6, .02)
        };

        /// <summary>Oda zorluğunun 0..5 güçteki karşılığı.</summary>
        public static int LevelFor(Difficulty d) => d == Difficulty.Easy ? 0 : d == Difficulty.Hard ? 4 : 2;

        public static DamaTurnMove ChooseMove(DamaGame game, Difficulty difficulty = Difficulty.Normal, Random random = null) =>
            ChooseMove(game, LevelFor(difficulty), random);

        public static DamaTurnMove ChooseMove(DamaGame game, int level, Random random = null)
        {
            if (game == null || game.Stage != DamaStage.Playing) return null;
            var moves = game.GetLegalTurnMoves();
            if (moves.Count == 0) return null;
            if (moves.Count == 1) return moves[0];

            int side = game.Turn;
            var (depth, noise, miss) = Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];
            var board = game.CopyBoard();
            OrderMoves(moves, board, side);

            const int far = int.MaxValue - 1;
            int bestScore = int.MinValue, alpha = -far;
            var best = moves[0];
            foreach (var move in moves)
            {
                var next = ApplyTurnClone(board, side, move);
                // Hata payı olan bot her hamlenin gerçek değerini bilmeli; kusursuz bot aramayı daraltır.
                int score = -Negamax(next, 1 - side, depth, -far, random == null ? -alpha : far, game.MaxCaptureRule, game.OneVsOneDraw, 1);
                if (score > alpha) alpha = score;
                if (random != null)
                {
                    // Gözden kaçırma: rakibin cevabını düşünmeden yalnız kendi hamlesine bakar.
                    if (random.NextDouble() < miss) score = Evaluate(next, side);
                    score = score * 4 + random.Next(-noise * 4, noise * 4 + 4); // eşit hamlelerden rastgele biri
                }
                if (score <= bestScore) continue;
                bestScore = score;
                best = move;
            }
            return best;
        }

        static int Negamax(DamaPiece[] board, int side, int depth, int alpha, int beta, bool maxCapture, bool oneVsOneDraw, int ply)
        {
            int wCount = 0, bCount = 0;
            for (int i = 0; i < DamaGame.Squares; i++)
            {
                if (board[i] > 0) wCount++;
                else if (board[i] < 0) bCount++;
            }
            if (wCount == 0) return side == DamaGame.White ? -(WinScore - ply) : (WinScore - ply);
            if (bCount == 0) return side == DamaGame.Black ? -(WinScore - ply) : (WinScore - ply);
            if (oneVsOneDraw && wCount == 1 && bCount == 1) return 0;

            var moves = DamaGame.GenerateLegalTurnMoves(board, side, maxCapture);
            if (moves.Count == 0) return -(WinScore - ply);

            if (depth <= 0)
                return Evaluate(board, side, moves.Count);

            OrderMoves(moves, board, side);

            int best = int.MinValue + 1;
            for (int i = 0; i < moves.Count; i++)
            {
                var next = ApplyTurnClone(board, side, moves[i]);
                int score = -Negamax(next, 1 - side, depth - 1, -beta, -alpha, maxCapture, oneVsOneDraw, ply + 1);
                if (score > best) best = score;
                if (best > alpha) alpha = best;
                if (alpha >= beta) break;
            }
            return best;
        }

        static DamaPiece[] ApplyTurnClone(DamaPiece[] board, int side, DamaTurnMove move)
        {
            var next = new DamaPiece[DamaGame.Squares];
            Array.Copy(board, next, DamaGame.Squares);
            var piece = next[move.From];
            next[move.From] = DamaPiece.Empty;
            for (int i = 0; i < move.Steps.Count; i++)
            {
                int cap = move.Steps[i].CapturedSq;
                if (cap >= 0) next[cap] = DamaPiece.Empty;
            }
            int endSq = move.To;
            if (!DamaGame.IsDama(piece) && DamaGame.Row(endSq) == DamaGame.PromotionRow(side))
                piece = DamaGame.DamaOf(side);
            next[endSq] = piece;
            return next;
        }

        static void OrderMoves(List<DamaTurnMove> moves, DamaPiece[] board, int side)
        {
            if (moves.Count <= 1) return;
            int promoRow = DamaGame.PromotionRow(side);
            moves.Sort((a, b) => ScoreOrdering(b, board, side, promoRow).CompareTo(ScoreOrdering(a, board, side, promoRow)));
        }

        static int ScoreOrdering(DamaTurnMove m, DamaPiece[] board, int side, int promoRow)
        {
            int s = m.CaptureCount * 200;
            var piece = board[m.From];
            if (!DamaGame.IsDama(piece))
            {
                int tr = DamaGame.Row(m.To);
                if (tr == promoRow) s += 180;
                else s += side == DamaGame.White ? tr * 4 : (7 - tr) * 4;
            }
            else
            {
                s += 20;
            }
            s += ColBonus[DamaGame.Col(m.To)];
            return s;
        }

        public static int Evaluate(DamaPiece[] board, int side, int mobilityHint = 0)
        {
            int score = 0;
            for (int sq = 0; sq < DamaGame.Squares; sq++)
            {
                var p = board[sq];
                if (p == DamaPiece.Empty) continue;
                int r = DamaGame.Row(sq), c = DamaGame.Col(sq);
                switch (p)
                {
                    case DamaPiece.WhiteMan:
                        score += ManValue + WhiteAdvanceBonus[r] + ColBonus[c];
                        break;
                    case DamaPiece.WhiteDama:
                        score += DamaValue + ColBonus[c] * 2;
                        break;
                    case DamaPiece.BlackMan:
                        score -= ManValue + BlackAdvanceBonus[r] + ColBonus[c];
                        break;
                    case DamaPiece.BlackDama:
                        score -= DamaValue + ColBonus[c] * 2;
                        break;
                }
            }
            int signed = side == DamaGame.White ? score : -score;
            return signed + mobilityHint * 3;
        }
    }
}
