using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Pisti
{
    // 52'lik deste. Id 0..51: renk = Id / 13 (Maça, Kupa, Karo, Sinek), sayı = Id % 13 + 1 (1 = As, 11 = Vale, 12 = Kız, 13 = Papaz).
    public readonly struct Card : IEquatable<Card>
    {
        public static readonly string[] SuitNames = { "Maça", "Kupa", "Karo", "Sinek" };
        public static readonly string[] SuitSymbols = { "♠", "♥", "♦", "♣" };
        public const int Jack = 11;

        public readonly int Id;
        public Card(int id) { Id = id; }
        public int Suit => Id / 13;
        public int Rank => Id % 13 + 1;
        public bool IsJack => Rank == Jack;
        public bool IsRed => Suit is 1 or 2;
        public static Card Of(int suit, int rank) => new(suit * 13 + rank - 1);

        // As ve Vale 1, Sinek 2'li 2, Karo 10'lu 3 puan.
        public int Points => Rank == 1 || Rank == Jack ? 1 : Suit == 3 && Rank == 2 ? 2 : Suit == 2 && Rank == 10 ? 3 : 0;

        public string RankText => Rank switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => Rank.ToString() };
        public string RankName => Rank switch { 1 => "As", 11 => "Vale", 12 => "Kız", 13 => "Papaz", _ => Rank.ToString() };
        public override string ToString() => SuitNames[Suit] + " " + RankName;
        public bool Equals(Card other) => Id == other.Id;
        public override bool Equals(object obj) => obj is Card c && c.Id == Id;
        public override int GetHashCode() => Id;
    }

    public enum PistiStage { Playing, HandEnd, MatchOver }
    public enum PistiEventKind { Dealt, Played, Captured, Pisti, HandEnd, MatchOver, Error }

    public readonly struct PistiEvent
    {
        public readonly PistiEventKind Kind;
        public readonly int Seat, CardId, Points, Count;
        public readonly string Message;
        public PistiEvent(PistiEventKind kind, int seat, int cardId = -1, int points = 0, int count = 0, string message = null)
        {
            Kind = kind; Seat = seat; CardId = cardId; Points = points; Count = count; Message = message;
        }
    }

    // Bir elin sonunda tarafların aldığı puanların dökümü.
    public sealed class PistiHandResult
    {
        public readonly int[] Cards = new int[2], CardPoints = new int[2], Pistis = new int[2], PistiPoints = new int[2], Majority = new int[2];
        public int Total(int side) => CardPoints[side] + PistiPoints[side] + Majority[side];
    }

    // Pişti: 2 kişi tek tek ya da 4 kişi karşılıklı eşli. Sunucuda çalışır; istemciye View ile özet gider.
    public sealed class PistiGame
    {
        public const int HandSize = 4, MajorityBonus = 3, PistiPoints = 10, JackPistiPoints = 20;
        public static readonly int[] Targets = { 51, 101, 151 };

        readonly Random random;
        readonly Queue<PistiEvent> events = new();
        readonly List<int>[] hands = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToArray();
        readonly List<int> deck = new();
        readonly List<int> pile = new();
        readonly List<int>[] taken = { new(), new() };
        readonly int[] pistis = new int[2], pistiPoints = new int[2];
        readonly int[] capturedBySeat = new int[4];
        readonly int[] totals = new int[2];
        readonly bool[] seen = new bool[52];

        public int[] Players { get; }
        public bool FourPlayers => Players.Length == 4;
        public int Target { get; }
        public int Dealer { get; private set; }
        public int Turn { get; private set; }
        public int HandNumber { get; private set; }
        public int LastCapturer { get; private set; } = -1;
        public int PileFaceDown { get; private set; }
        public PistiStage Stage { get; private set; }
        public int Winner { get; private set; } = -1; // kazanan taraf
        public PistiHandResult LastHand { get; private set; }
        public IReadOnlyList<int> Pile => pile;
        public int DeckCount => deck.Count;
        public int Total(int side) => totals[side];

        public PistiGame(Random random, bool fourPlayers, int target, int dealer = -1, IList<int> fixedDeck = null)
        {
            this.random = random ?? new Random();
            Players = fourPlayers ? new[] { 0, 1, 2, 3 } : new[] { 0, 2 };
            Target = Math.Max(1, target);
            Dealer = dealer >= 0 && Players.Contains(dealer) ? dealer : Players[Players.Length - 1];
            Deal(fixedDeck);
        }

        public int Side(int seat) => Math.Max(0, Array.IndexOf(Players, seat)) % 2;
        public bool Plays(int seat) => Array.IndexOf(Players, seat) >= 0;
        public int Next(int seat) => Players[(Array.IndexOf(Players, seat) + 1) % Players.Length];
        public IReadOnlyList<int> Hand(int seat) => hands[seat];
        public int Captured(int seat) => capturedBySeat[seat];
        public int SideCards(int side) => taken[side].Count;
        public int SidePistis(int side) => pistis[side];
        public bool Seen(int cardId) => seen[cardId];

        public bool TryDequeue(out PistiEvent e)
        {
            if (events.Count > 0) { e = events.Dequeue(); return true; }
            e = default;
            return false;
        }

        // Yeni el: deste karılır, yere 4 kart (üstteki açık), herkese 4 kart.
        public void NewHand()
        {
            if (Stage == PistiStage.MatchOver) return;
            Dealer = Next(Dealer);
            Deal(null);
        }

        // Maç bitince skorları sıfırlayıp yeniden başlar.
        public void NewMatch()
        {
            totals[0] = totals[1] = 0;
            Winner = -1;
            HandNumber = 0;
            Stage = PistiStage.Playing;
            Dealer = Next(Dealer);
            Deal(null);
        }

        void Deal(IList<int> fixedDeck)
        {
            deck.Clear();
            deck.AddRange(fixedDeck ?? Enumerable.Range(0, 52));
            if (fixedDeck == null)
                for (int i = deck.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (deck[i], deck[j]) = (deck[j], deck[i]);
                }
            foreach (var h in hands) h.Clear();
            pile.Clear();
            taken[0].Clear(); taken[1].Clear();
            Array.Clear(pistis, 0, 2);
            Array.Clear(pistiPoints, 0, 2);
            Array.Clear(capturedBySeat, 0, 4);
            Array.Clear(seen, 0, 52);
            LastCapturer = -1;
            HandNumber++;
            Stage = PistiStage.Playing;

            // Yerdeki 4. (açık) kart Vale olamaz: Vale desteye geri karılır.
            for (int i = 0; i < HandSize; i++) pile.Add(Draw());
            int guard = 0;
            while (new Card(pile[HandSize - 1]).IsJack && deck.Count > 0 && guard++ < 52)
            {
                int jack = pile[HandSize - 1];
                pile[HandSize - 1] = Draw();
                deck.Insert(random.Next(deck.Count + 1), jack);
            }
            PileFaceDown = HandSize - 1;
            seen[pile[HandSize - 1]] = true;
            DealRound();
            Turn = Next(Dealer);
        }

        int Draw()
        {
            int id = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);
            return id;
        }

        void DealRound()
        {
            int first = Next(Dealer);
            for (int k = 0; k < HandSize; k++)
            {
                int s = first;
                for (int p = 0; p < Players.Length; p++)
                {
                    if (deck.Count > 0) hands[s].Add(Draw());
                    s = Next(s);
                }
            }
            events.Enqueue(new PistiEvent(PistiEventKind.Dealt, Dealer, count: deck.Count));
        }

        public bool Play(int seat, int cardId)
        {
            if (Stage != PistiStage.Playing) return Fail(seat, "El bitti, yeni el bekleniyor.");
            if (seat != Turn) return Fail(seat, "Sıra sende değil.");
            if (!hands[seat].Remove(cardId)) return Fail(seat, "Bu kart elinde değil.");

            var card = new Card(cardId);
            seen[cardId] = true;
            events.Enqueue(new PistiEvent(PistiEventKind.Played, seat, cardId));
            if (pile.Count > 0)
            {
                var top = new Card(pile[pile.Count - 1]);
                bool match = top.Rank == card.Rank;
                if (match || card.IsJack)
                {
                    bool pisti = match && pile.Count == 1;
                    pile.Add(cardId);
                    int side = Side(seat);
                    if (pisti)
                    {
                        int pts = card.IsJack ? JackPistiPoints : PistiPoints;
                        pistis[side]++;
                        pistiPoints[side] += pts;
                        events.Enqueue(new PistiEvent(PistiEventKind.Pisti, seat, cardId, pts, pile.Count));
                    }
                    else events.Enqueue(new PistiEvent(PistiEventKind.Captured, seat, cardId, pile.Sum(id => new Card(id).Points), pile.Count));
                    Collect(seat);
                    Advance(seat);
                    return true;
                }
            }
            pile.Add(cardId);
            Advance(seat);
            return true;
        }

        void Collect(int seat)
        {
            foreach (int id in pile) seen[id] = true;
            taken[Side(seat)].AddRange(pile);
            capturedBySeat[seat] += pile.Count;
            pile.Clear();
            PileFaceDown = 0;
            LastCapturer = seat;
        }

        void Advance(int seat)
        {
            Turn = Next(seat);
            if (Players.Any(p => hands[p].Count > 0)) return;
            if (deck.Count > 0)
            {
                DealRound();
                Turn = Next(Dealer);
                return;
            }
            // Deste ve eller bitti: yerde kalanlar son alana gider.
            if (pile.Count > 0 && LastCapturer >= 0)
            {
                events.Enqueue(new PistiEvent(PistiEventKind.Captured, LastCapturer, -1, pile.Sum(id => new Card(id).Points), pile.Count));
                Collect(LastCapturer);
            }
            FinishHand();
        }

        void FinishHand()
        {
            var r = new PistiHandResult();
            for (int side = 0; side < 2; side++)
            {
                r.Cards[side] = taken[side].Count;
                r.CardPoints[side] = taken[side].Sum(id => new Card(id).Points);
                r.Pistis[side] = pistis[side];
                r.PistiPoints[side] = pistiPoints[side];
            }
            if (r.Cards[0] != r.Cards[1]) r.Majority[r.Cards[0] > r.Cards[1] ? 0 : 1] = MajorityBonus;
            for (int side = 0; side < 2; side++) totals[side] += r.Total(side);
            LastHand = r;
            Stage = PistiStage.HandEnd;
            events.Enqueue(new PistiEvent(PistiEventKind.HandEnd, -1));
            if ((totals[0] >= Target || totals[1] >= Target) && totals[0] != totals[1])
            {
                Winner = totals[0] > totals[1] ? 0 : 1;
                Stage = PistiStage.MatchOver;
                events.Enqueue(new PistiEvent(PistiEventKind.MatchOver, Winner));
            }
        }

        bool Fail(int seat, string message)
        {
            events.Enqueue(new PistiEvent(PistiEventKind.Error, seat, message: message));
            return false;
        }
    }

    // Bilgisayar oyuncusu: pişti fırsatını kaçırmaz, Valeyi değerli yığına saklar, rakibe pişti verecek kartı atmaz.
    public static class PistiBot
    {
        public static int Choose(PistiGame g, int seat, Random random = null, bool easy = false)
        {
            var hand = g.Hand(seat);
            if (hand.Count == 0) return -1;
            if (easy && random != null && random.Next(3) == 0) return hand[random.Next(hand.Count)];
            var pile = g.Pile;
            if (pile.Count > 0)
            {
                var top = new Card(pile[pile.Count - 1]);
                int value = pile.Sum(id => new Card(id).Points);
                var matches = hand.Where(id => new Card(id).Rank == top.Rank).ToList();
                if (matches.Count > 0)
                {
                    // Eşleşen Vale ancak tek Vale üstüne pişti için ya da başka eşleşen yoksa kullanılır.
                    var plain = matches.Where(id => !new Card(id).IsJack).ToList();
                    if (plain.Count > 0) return plain.OrderByDescending(id => new Card(id).Points).First();
                    return matches[0];
                }
                var jack = hand.Where(id => new Card(id).IsJack).ToList();
                bool lastCards = g.DeckCount == 0 && g.Players.All(p => g.Hand(p).Count <= 1);
                if (jack.Count > 0 && (value >= 2 || pile.Count >= 5 || lastCards || jack.Count == hand.Count)) return jack[0];
            }
            // Atılacak kart: o sayıdan en çok görülmüş (rakibin eşleme ihtimali düşük), puansız, Vale olmayan.
            return hand.OrderBy(id => new Card(id).IsJack ? 1 : 0)
                .ThenByDescending(id => SeenOfRank(g, new Card(id).Rank, hand))
                .ThenBy(id => new Card(id).Points)
                .ThenBy(id => new Card(id).Rank)
                .First();
        }

        static int SeenOfRank(PistiGame g, int rank, IReadOnlyList<int> hand)
        {
            int n = 0;
            for (int suit = 0; suit < 4; suit++)
            {
                int id = Card.Of(suit, rank).Id;
                if (g.Seen(id) || hand.Contains(id)) n++;
            }
            return n;
        }
    }
}
