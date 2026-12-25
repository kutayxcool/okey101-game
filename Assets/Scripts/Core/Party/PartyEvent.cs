using System;
using System.Collections.Generic;

namespace Okey.Core.Party
{
    public enum PartyEventKind
    {
        Started, Turn,
        Drawn, Marked, FirstRow, SecondRow, Tombala, FalseClaim,    // tombala
        Rolled, Entered, Moved, Kicked, Home, NoMove,               // Kızma Birader
        Laid, Passed, Called, Caught, Honest, Swept, Emptied,       // Blöf
        Pushed, Slipped, RoundWon,                                  // bilek güreşi
        Placed, Hit, Miss, Sunk,                                    // Amiral Battı
        Won
    }

    public readonly struct PartyEvent
    {
        public readonly PartyEventKind Kind;
        public readonly int Seat, A, B;
        public PartyEvent(PartyEventKind kind, int seat, int a = 0, int b = 0) { Kind = kind; Seat = seat; A = a; B = b; }
    }

    /// <summary>Tombala, Kızma Birader, Blöf, bilek güreşi ve Amiral Battı'nın ortak tabanı: olaylar, hata ve kazananlar.</summary>
    public abstract class PartyGame
    {
        readonly List<PartyEvent> events = new List<PartyEvent>();
        protected readonly Random random;
        protected readonly bool[] present;
        public int Seats => present.Length;
        /// <summary>Sırası gelen koltuk; sıra yoksa (herkes aynı anda oynuyorsa) -1.</summary>
        public int Turn { get; protected set; } = -1;
        public bool Over { get; private set; }
        public int[] Winners { get; private set; } = new int[0];
        public string LastError { get; private set; }

        protected PartyGame(Random random, bool[] present)
        {
            this.random = random;
            this.present = (bool[])present.Clone();
        }

        public bool Present(int s) => (uint)s < (uint)present.Length && present[s];

        public List<PartyEvent> TakeEvents()
        {
            var r = new List<PartyEvent>(events);
            events.Clear();
            return r;
        }

        protected void Emit(PartyEventKind kind, int seat, int a = 0, int b = 0) => events.Add(new PartyEvent(kind, seat, a, b));
        protected bool Fail(string why) { LastError = why; return false; }

        protected void Win(params int[] seats)
        {
            Over = true;
            Turn = -1;
            Winners = seats;
            Emit(PartyEventKind.Won, seats.Length > 0 ? seats[0] : -1);
        }

        protected int NextSeat(int s, Func<int, bool> ok = null)
        {
            for (int k = 1; k <= Seats; k++)
            {
                int at = (s + k) % Seats;
                if (Present(at) && (ok == null || ok(at))) return at;
            }
            return -1;
        }
    }
}
