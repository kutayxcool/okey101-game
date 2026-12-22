using System;
using System.Collections.Generic;

namespace Okey.Core.Board
{
    public enum BoardEventKind { Moved, Captured, Check, Promoted, Won, Draw, DrawOffered, DrawDeclined, MatchOver }

    public readonly struct BoardEvent
    {
        public readonly BoardEventKind Kind;
        public readonly int Seat;
        public readonly string Message;

        public BoardEvent(BoardEventKind kind, int seat, string message = "")
        {
            Kind = kind;
            Seat = seat;
            Message = message;
        }
    }

    /// <summary>
    /// İki kişilik tahta oyunu (satranç, dama). Kareler 0..63: a1 = 0, h8 = 63. Beyazı oynayan koltuk
    /// kurulurken verilir; süre kişi başınadır ve sırası gelenden düşer.
    /// </summary>
    public abstract class BoardGame
    {
        public const float ClockSeconds = 600; // kişi başı 10 dakika

        protected BoardGame(int white)
        {
            White = white & 1;
            Turn = White;
        }

        public int White { get; }
        /// <summary>Sırası gelen koltuk; oyun bittiyse -1.</summary>
        public int Turn { get; protected set; }
        public bool Over => Turn < 0;
        /// <summary>Kazanan koltuk; beraberlikte iki koltuk da vardır ve pot paylaşılır.</summary>
        public int[] Winners { get; private set; } = Array.Empty<int>();
        public string Ending { get; private set; } = "";
        public string LastError { get; protected set; } = "";
        public int DrawOffer { get; private set; } = -1;
        public int LastFrom { get; protected set; } = -1;
        public int LastTo { get; protected set; } = -1;
        public int Plies { get; protected set; }
        public readonly float[] Clock = { ClockSeconds, ClockSeconds };

        readonly int[] offeredAt = { -99, -99 };
        List<BoardEvent> events = new();

        public List<BoardEvent> TakeEvents()
        {
            var result = events;
            events = new List<BoardEvent>();
            return result;
        }

        /// <summary>Karedeki taş: artı beyaz, eksi siyah, 0 boş.</summary>
        public abstract int Cell(int square);
        /// <summary>Sırası gelenin yasal hamleleri (EncodeMove).</summary>
        public abstract IReadOnlyList<int> Legal { get; }
        public abstract bool Move(int seat, int from, int to, int promote = 0);
        /// <summary>Bu koltuk tek başına hâlâ kazanabilir mi? Süresi biten rakibe karşı aranır.</summary>
        protected abstract bool CanWin(int seat);

        public static int EncodeMove(int from, int to, int promote = 0) => from | to << 6 | promote << 12;
        public static (int from, int to, int promote) DecodeMove(int move) => (move & 63, move >> 6 & 63, move >> 12 & 7);
        public static string SquareName(int square) => $"{(char)('a' + square % 8)}{square / 8 + 1}";

        protected int SeatOf(int side) => side > 0 ? White : 1 - White;
        protected void Emit(BoardEventKind kind, int seat, string message = "") => events.Add(new BoardEvent(kind, seat, message));

        protected bool Fail(string why)
        {
            LastError = why;
            return false;
        }

        protected void Win(int seat, string how)
        {
            if (Over) return;
            Winners = new[] { seat };
            End(how);
            Emit(BoardEventKind.Won, seat, how);
            Emit(BoardEventKind.MatchOver, seat);
        }

        protected void Draw(string how)
        {
            if (Over) return;
            Winners = new[] { 0, 1 };
            End(how);
            Emit(BoardEventKind.Draw, -1, how);
            Emit(BoardEventKind.MatchOver, -1);
        }

        void End(string how)
        {
            Ending = how;
            Turn = -1;
            DrawOffer = -1;
        }

        /// <summary>Sırası gelenin süresinden düşer. Süresi biten kaybeder; rakibin mat edecek taşı yoksa berabere.</summary>
        /// <returns>Oyun bu çağrıda bitti mi?</returns>
        public bool Spend(float seconds)
        {
            if (Over) return false;
            int seat = Turn;
            Clock[seat] = Math.Max(0, Clock[seat] - seconds);
            if (Clock[seat] > 0) return false;
            if (CanWin(1 - seat)) Win(1 - seat, "Süre bitti");
            else Draw("Süre bitti, kazanacak taş yok");
            return true;
        }

        public bool Resign(int seat)
        {
            if (Over || (seat & 1) != seat) return Fail("Oyun bitti.");
            Win(1 - seat, "Pes etti");
            return true;
        }

        /// <summary>Beraberlik önerir; rakip önermişse kabul eder. Aynı koltuk on hamlede bir önerebilir.</summary>
        public bool OfferDraw(int seat)
        {
            if (Over) return Fail("Oyun bitti.");
            if (DrawOffer == 1 - seat)
            {
                Draw("Anlaşmalı beraberlik");
                return true;
            }
            if (DrawOffer == seat || Plies - offeredAt[seat] < 10) return Fail("Biraz oynadıktan sonra yeniden önerebilirsin.");
            DrawOffer = seat;
            offeredAt[seat] = Plies;
            Emit(BoardEventKind.DrawOffered, seat, "Beraberlik öneriyor");
            return true;
        }

        public bool DeclineDraw(int seat)
        {
            if (DrawOffer != 1 - seat) return Fail("Beraberlik önerisi yok.");
            DrawOffer = -1;
            Emit(BoardEventKind.DrawDeclined, seat, "Devam edelim");
            return true;
        }

        // Öneriye hamleyle karşılık veren oyuncu reddetmiş sayılır.
        protected void Moved(int seat, int from, int to)
        {
            LastFrom = from;
            LastTo = to;
            Plies++;
            if (DrawOffer == 1 - seat) DrawOffer = -1;
        }
    }
}
