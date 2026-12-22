using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;
using static Okey.Core.Cards.CardRules;

namespace Okey.Core.Cards
{
    public enum CardEventKind
    {
        Dealt,
        Bid,
        Pass,
        Trump,
        Buried,
        Contract,
        Played,
        TrickWon,
        Drew,
        Skipped,
        Reversed,
        SuitChosen,
        Melded,
        LaidOff,
        Discarded,
        TookDiscard,
        HandOver,
        MatchOver,
        Eliminated,
        Error,
        Reshuffled
    }

    public readonly struct CardEvent
    {
        public readonly CardEventKind Kind;
        public readonly int Seat, Card, Value;
        public readonly string Message;
        public CardEvent(CardEventKind kind, int seat, int card = -1, int value = 0, string message = null)
        {
            Kind = kind;
            Seat = seat;
            Card = card;
            Value = value;
            Message = message;
        }
    }

    internal static class CardRules
    {
        internal static int Suit(int c) => c / 13;
        internal static int Rank(int c) => c % 13 + 1;
        internal static int Power(int c) => Rank(c) == 1 ? 14 : Rank(c);
        internal static int BestSuit(IEnumerable<int> h) => Enumerable.Range(0, 4).OrderByDescending(s => h.Where(c => Suit(c) == s).Sum(c => 10 + Math.Max(0, Power(c) - 9))).First();
        internal static T Pick<T>(this IReadOnlyList<T> a, Random r) => a[r.Next(a.Count)];
        internal static void Shuffle(List<int> a, Random r)
        {
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                (a[i], a[j]) = (a[j], a[i]);
            }
        }
    }

    public abstract class CardGame
    {
        readonly Random random;
        readonly Func<int, int[]> deck;
        readonly List<CardEvent> events = new();
        protected readonly List<int>[] hands;
        protected readonly List<int> stock = new();
        public int Players { get; }
        public int Dealer => (HandNumber - 1) % Players;
        public int Turn { get; protected set; }
        public int HandNumber { get; private set; }
        public string LastError { get; private set; }

        public IReadOnlyList<int> Hand(int seat) => hands[seat].AsReadOnly();
        protected CardGame(Random r, int n, Func<int, int[]> source)
        {
            if (n < 2 || n > 4)
                throw new ArgumentOutOfRangeException(nameof(n));
            random = r;
            deck = source;
            Players = n;
            hands = Enumerable.Range(0, n).Select(_ => new List<int>()).ToArray();
        }

        public List<CardEvent> TakeEvents()
        {
            var result = new List<CardEvent>(events);
            events.Clear();
            return result;
        }

        protected void Emit(CardEventKind kind, int seat, int card = -1, int value = 0) => events.Add(new CardEvent(kind, seat, card, value));
        protected bool Fail(string message = "Bu hamle geçersiz.")
        {
            LastError = message;
            events.Add(new CardEvent(CardEventKind.Error, Turn, message: message));
            return false;
        }

        protected void Start(int count, bool twice = false, bool[] eliminated = null)
        {
            HandNumber++;
            LastError = null;
            stock.Clear();
            if (deck != null)
                stock.AddRange(deck(HandNumber));
            else
            {
                stock.AddRange(Enumerable.Range(0, 52));
                if (twice)
                {
                    stock.AddRange(Enumerable.Range(0, 52));
                    stock.AddRange(Enumerable.Repeat(52, 4));
                }

                Shuffle(stock, random);
            }

            foreach (var h in hands)
                h.Clear();
            Turn = (Dealer + 1) % Players;
            while (eliminated != null && eliminated[Turn])
                Turn = (Turn + 1) % Players;
            for (int k = 0; k < count; k++)
                for (int i = 0; i < Players; i++)
                {
                    int s = (Turn + i) % Players;
                    if (eliminated == null || !eliminated[s])
                        Give(s, Pop());
                }

            Emit(CardEventKind.Dealt, Dealer, value: HandNumber);
        }

        protected void Recycle(IEnumerable<int> cards)
        {
            stock.AddRange(cards);
            Shuffle(stock, random);
        }

        protected int Pop()
        {
            int c = stock[0];
            stock.RemoveAt(0);
            return c;
        }

        protected void Give(int s, int c)
        {
            hands[s].Add(c);
            hands[s].Sort((a, b) => (Suit(a) * 16 + Power(a)).CompareTo(Suit(b) * 16 + Power(b)));
        }
    }

    public abstract class TrickGame : CardGame
    {
        readonly List<(int seat, int card)> trick = new();
        readonly HashSet<int> collected = new();
        public int CollectedCount => collected.Count;
        public IReadOnlyList<(int seat, int card)> Trick => trick.AsReadOnly();
        public IReadOnlyList<(int seat, int card)> LastTrick { get; private set; } = Array.Empty<(int, int)>();
        public int Leader { get; protected set; }
        public int LedSuit => trick.Count == 0 ? -1 : Suit(trick[0].card);
        public bool TrickComplete => trick.Count == 4;
        public int TrickWinner => trick.Count == 0 ? -1 : trick.OrderByDescending(t => Strength(t.card)).First().seat;
        public int Trump { get; protected set; }
        public int[] TricksTaken { get; private set; }
        public int[] Scores { get; } = new int[4];
        public int[] Winners { get; private set; } = Array.Empty<int>();
        protected abstract bool Playing { get; }

        protected abstract void FinishTrick(int s);
        protected abstract IEnumerable<int> Allowed(List<int> h);
        protected TrickGame(Random r, Func<int, int[]> deck) : base(r, 4, deck)
        {
        }

        protected void Deal(int count)
        {
            Start(count);
            Leader = Turn;
            Trump = -1;
            TricksTaken = new int[4];
            collected.Clear();
            LastTrick = Array.Empty<(int, int)>();
        }

        protected static IEnumerable<int> Prefer(IEnumerable<int> h, Func<int, bool> test) => h.Any(test) ? h.Where(test) : h;
        protected IEnumerable<int> Follow(List<int> h)
        {
            if (LedSuit < 0)
                return h;
            int suit = h.Any(c => Suit(c) == LedSuit) ? LedSuit : Trump;
            if (suit < 0 || !h.Any(c => Suit(c) == suit))
                return h;
            var same = h.Where(c => Suit(c) == suit);
            if (Trump < 0 || suit != Trump && trick.Any(t => Suit(t.card) == Trump))
                return same;
            int high = trick.Where(t => Suit(t.card) == suit).Select(t => Power(t.card)).DefaultIfEmpty().Max();
            return Prefer(same, c => Power(c) > high);
        }

        public IReadOnlyList<int> LegalPlays(int seat) => Playing && seat >= 0 && Turn == seat ? Allowed(hands[seat]).ToArray() : Array.Empty<int>();
        protected virtual void Observe(int card)
        {
        }

        public bool Play(int seat, int card)
        {
            if (!LegalPlays(seat).Contains(card))
                return Fail();
            Observe(card);
            hands[seat].Remove(card);
            trick.Add((seat, card));
            Emit(CardEventKind.Played, seat, card);
            Turn = TrickComplete ? -1 : (seat + 1) % 4;
            return true;
        }

        public bool CollectTrick()
        {
            if (!TrickComplete)
                return Fail();
            int s = TrickWinner;
            TricksTaken[s]++;
            LastTrick = trick.ToArray();
            foreach (var t in trick)
                collected.Add(t.card);
            trick.Clear();
            Leader = Turn = s;
            Emit(CardEventKind.TrickWon, s);
            FinishTrick(s);
            return true;
        }

        protected bool End(int[] points, int total)
        {
            Turn = -1;
            for (int i = 0; i < 4; i++)
                Scores[i] += points[i];
            Emit(CardEventKind.HandOver, -1);
            if (HandNumber < total)
                return false;
            Winners = Enumerable.Range(0, 4).Where(i => Scores[i] == Scores.Max()).ToArray();
            Emit(CardEventKind.MatchOver, Winners[0]);
            return true;
        }

        internal int Strength(int c) => Power(c) + (Suit(c) == Trump ? 32 : Suit(c) == LedSuit ? 16 : 0);
        internal bool Wins(int c) => trick.All(t => Strength(t.card) < Strength(c));
        internal int Attack(int s, Difficulty d, bool partner = false)
        {
            var a = LegalPlays(s).OrderBy(c => Power(c) + (Suit(c) == Trump ? 16 : 0));
            if (partner)
                return a.First();
            if (d == Difficulty.Hard && LedSuit < 0)
                foreach (int c in a)
                    if (Enumerable.Range(2, 13).All(p => p <= Power(c) || collected.Contains(Suit(c) * 13 + (p == 14 ? 0 : p - 1))))
                        return c;
            return Prefer(a, Wins).First();
        }
    }

    public abstract class EliminationGame : CardGame
    {
        public int StockCount => stock.Count;
        public int[] Penalties { get; }
        public int[] LastHandPenalty { get; private set; }
        public bool[] Eliminated { get; }
        public int Winner { get; private set; } = -1;
        public int HandWinner { get; private set; } = -1;

        protected EliminationGame(Random r, int n, Func<int, int[]> deck) : base(r, n, deck)
        {
            Penalties = new int[n];
            LastHandPenalty = new int[n];
            Eliminated = new bool[n];
        }

        protected int Next(int s, int step = 1)
        {
            do
            {
                s = (s + step + Players) % Players;
            }
            while (Eliminated[s]);
            return s;
        }

        protected void Begin(int count, bool twice = false)
        {
            Start(count, twice, Eliminated);
            HandWinner = -1;
            LastHandPenalty = new int[Players];
        }

        protected bool Finish(int winner, Func<int, int> penalty)
        {
            Turn = -1;
            HandWinner = winner;
            for (int i = 0; i < Players; i++)
            {
                if (Eliminated[i] || i == winner)
                    continue;
                LastHandPenalty[i] = penalty(i);
                Penalties[i] += LastHandPenalty[i];
            }

            // Kazanansız elde herkes ceza yazar; kalanların hepsi 101'i geçerse cezası en az olan masada kalır.
            int survivor = winner >= 0 ? winner : Enumerable.Range(0, Players).Where(i => !Eliminated[i])
                .OrderBy(i => Penalties[i]).ThenBy(i => LastHandPenalty[i]).First();
            for (int i = 0; i < Players; i++)
            {
                if (Eliminated[i] || i == survivor)
                    continue;
                if (Penalties[i] > 101)
                {
                    Eliminated[i] = true;
                    Emit(CardEventKind.Eliminated, i);
                }
            }

            Emit(CardEventKind.HandOver, winner);
            if (Eliminated.Count(x => !x) > 1)
                return false;
            Winner = Array.IndexOf(Eliminated, false);
            Emit(CardEventKind.MatchOver, Winner);
            return true;
        }
    }
}
