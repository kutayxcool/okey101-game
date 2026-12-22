using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    // Bir ya da birkaç 52'lik desteden oluşan kart kutusu. Kart kimlikleri Pişti'deki Card ile aynı (0..51).
    // Kesme kartına gelinince (kalan < CutRemaining) bir sonraki elden önce yeniden karılır.
    public sealed class Shoe
    {
        readonly Random random;
        readonly List<int> cards = new();
        readonly Queue<int> stacked;
        public int Decks { get; }
        public int CutRemaining { get; }
        public int Remaining => stacked != null ? stacked.Count : cards.Count;
        public bool NeedsShuffle => stacked == null && cards.Count < CutRemaining;

        public Shoe(Random random, int decks = 1, int cutRemaining = 0)
        {
            this.random = random ?? new Random();
            Decks = Math.Max(1, decks);
            CutRemaining = Math.Max(0, cutRemaining);
            Shuffle();
        }

        // Testler için: kartlar verilen sırayla çekilir (ilk eleman ilk çekilir).
        public Shoe(IEnumerable<int> order)
        {
            random = new Random(0);
            Decks = 1;
            stacked = new Queue<int>(order);
        }

        public void Shuffle()
        {
            if (stacked != null) return;
            cards.Clear();
            for (int d = 0; d < Decks; d++)
                for (int id = 0; id < 52; id++) cards.Add(id);
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        public int Draw()
        {
            if (stacked != null) return stacked.Count > 0 ? stacked.Dequeue() : 0;
            if (cards.Count == 0) Shuffle();
            int last = cards.Count - 1, id = cards[last];
            cards.RemoveAt(last);
            return id;
        }
    }

    public static class Cards
    {
        public static int Rank(int id) => id % 13 + 1;   // 1 = As … 13 = Papaz
        public static int Suit(int id) => id / 13;       // 0 Maça, 1 Kupa, 2 Karo, 3 Sinek
        public static int Of(int suit, int rank) => suit * 13 + rank - 1;
        public static readonly string[] SuitSymbols = { "♠", "♥", "♦", "♣" };
        public static string RankText(int id) => Rank(id) switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", int r => r.ToString() };
        public static string Text(int id) => id < 0 ? "?" : RankText(id) + SuitSymbols[Suit(id)];
    }
}
