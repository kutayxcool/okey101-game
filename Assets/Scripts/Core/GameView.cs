using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    public enum RuleMode { Strict, Free }
    public enum Phase { MustDraw, MustDiscard, HandEnd }
    public enum Opening { None, Normal, Pairs }
    public enum EventKind
    {
        Deal, Draw, TakeDiscard, Pick, Drop, MoveRack, Open, AddToMeld, Swap,
        Discard, Penalty, Warning, HandEnd, Confirm, Finalized, Error, TakeFromMeld,
        MoveMeld, Emote, Reach, FlickCigarette, Exhale, SmokeRing, TeaServed,
        CardDeal, CardPlayed, CardCaptured, CardPisti, Chat, CasinoCue, ParlorCue, DamaCue, Treat, TreatServed
    }

    public readonly struct Result
    {
        public bool Ok { get; }
        public string Message { get; }
        public bool Warning => Ok && !string.IsNullOrEmpty(Message);
        internal Result(bool ok, string message = "")
        {
            Ok = ok;
            Message = message;
        }
    }

    // Safe for broadcast. Private faces are supplied only by the recipient's snapshot.
    public readonly struct GameEvent
    {
        public EventKind Kind { get; }
        public int Seat { get; }
        public int? TileId { get; }
        public int? MeldIndex { get; }
        public string Message { get; }

        public GameEvent(EventKind kind, int seat, int? tileId = null, int? meldIndex = null, string message = "")
        {
            Kind = kind;
            Seat = seat;
            TileId = tileId;
            MeldIndex = meldIndex;
            Message = message;
        }
    }

    public sealed class SeatView
    {
        public bool[] Occupied { get; internal set; }
        public int Count => Occupied.Count(x => x);
        // Elde kalan taşlar; yalnızca el bitince dolar (ıstakalar çevrilip gösterilir), oyun sürerken boştur.
        public Tile?[] Remains { get; internal set; }
        public bool Holding { get; internal set; }
        public Tile[] Discards { get; internal set; }
        public Opening Opening { get; internal set; }
        public int Penalties { get; internal set; }
        public bool Confirmed { get; internal set; }
        public int TeamTotal { get; internal set; }
        public int Total { get; internal set; }
        public int? HandScore { get; internal set; }
        public int Wallet { get; internal set; }
        public int MatchRank { get; internal set; }
        public int MatchPayout { get; internal set; }
        public int MatchNet { get; internal set; }
    }

    public sealed class GameView
    {
        public int Seat { get; internal set; }
        public RoomRules Rules { get; internal set; }
        public int HandNumber { get; internal set; }
        public bool MatchOver { get; internal set; }
        public int OpenThreshold { get; internal set; }
        public bool MustDrawStack { get; internal set; }
        public int Dealer { get; internal set; }
        public int Turn { get; internal set; }
        public int Next => (Seat + 1) % 4;
        public int Previous => (Seat + 3) % 4;
        public Phase Phase { get; internal set; }
        public RuleMode Mode { get; internal set; }
        public int StackCount { get; internal set; }
        public Tile Indicator { get; internal set; }
        public Face Okey => Indicator.IndicatorOkey();
        public Tile?[] Rack { get; internal set; }
        public IEnumerable<Tile> Hand => Rack.Where(t => t.HasValue).Select(t => t.Value);
        public Tile? Held { get; internal set; }
        public Tile? Taken { get; internal set; }
        // Bu tur masadaki perden alınan ve atıştan önce bir perde kullanılması gereken okey.
        public Tile? MustUseOkey { get; internal set; }
        public SeatView[] Seats { get; internal set; }
        public Meld[] Table { get; internal set; }
        public GameEvent[] DiscardHistory { get; internal set; }
        public int? Finisher { get; internal set; }
        public bool Finalized { get; internal set; }
        public int[][] HandHistory { get; internal set; }
    }
}
