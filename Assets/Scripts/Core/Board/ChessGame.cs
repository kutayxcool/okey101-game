using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Board
{
    /// <summary>İki koltuklu satranç: rok, geçerken alma, terfi, pat, üç tekrar, elli hamle ve yetersiz taş.</summary>
    public sealed class ChessGame : BoardGame
    {
        readonly ChessBoard board;
        List<int> moves;
        int[] legal;

        public ChessGame(int white = 0, string fen = ChessBoard.Start) : base(white)
        {
            board = new ChessBoard(fen);
            Turn = SeatOf(board.Side);
            Prepare();
        }

        public bool Check { get; private set; }
        /// <summary>Şah çekilen şahın karesi; şah yoksa -1.</summary>
        public int CheckedKing { get; private set; } = -1;
        /// <summary>Bot için geçmişi de taşıyan kopya.</summary>
        public ChessBoard Position => board.Clone();

        public override int Cell(int square) => board.Piece(square);
        public override IReadOnlyList<int> Legal => legal;
        protected override bool CanWin(int seat) => board.HasForce(seat == White ? 1 : -1);

        void Prepare()
        {
            moves = board.LegalMoves();
            legal = moves.Select(m => EncodeMove(ChessBoard.From(m), ChessBoard.To(m), ChessBoard.Promotion(m))).ToArray();
            Check = board.InCheck;
            CheckedKing = -1;
            if (Check)
                for (int s = 0; s < 64; s++) if (board.Piece(s) == ChessBoard.King * board.Side) CheckedKing = s;
        }

        /// <summary>promote: terfide istenen taş (at 2 … vezir 5); 0 verilirse vezir.</summary>
        public override bool Move(int seat, int from, int to, int promote = 0)
        {
            if (Over) return Fail("Oyun bitti.");
            if (seat != Turn) return Fail("Sıra sende değil.");
            int move = 0;
            foreach (int m in moves)
                if (ChessBoard.From(m) == from && ChessBoard.To(m) == to &&
                    (ChessBoard.Promotion(m) == 0 || ChessBoard.Promotion(m) == (promote == 0 ? ChessBoard.Queen : promote))) { move = m; break; }
            if (move == 0) return Fail(Check ? "Şahın tehdit altında: önce onu koru." : "Bu taş oraya gidemez.");

            bool captured = board.Victim(move) > 0;
            board.Make(move);
            Moved(seat, from, to);
            Emit(captured ? BoardEventKind.Captured : BoardEventKind.Moved, seat, $"{SquareName(from)}-{SquareName(to)}");
            if (ChessBoard.Promotion(move) > 0) Emit(BoardEventKind.Promoted, seat, PieceNames[ChessBoard.Promotion(move)] + " çıktı");
            Turn = 1 - seat;
            Prepare();
            if (moves.Count == 0)
            {
                if (Check) Win(seat, "Şah mat");
                else Draw("Pat");
            }
            else if (board.DeadDraw) Draw("İki tarafta da mat edecek taş yok");
            else if (board.Half >= 100) Draw("Elli hamledir taş alınmadı");
            else if (board.Seen() >= 2) Draw("Aynı konum üç kez tekrarlandı");
            else if (Check) Emit(BoardEventKind.Check, seat, "Şah!");
            return true;
        }

        public static readonly string[] PieceNames = { "", "Piyon", "At", "Fil", "Kale", "Vezir", "Şah" };
    }
}
