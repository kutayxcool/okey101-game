using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    // Texas Hold'em el değerlendirme: 5-7 karttan en iyi beşli. Büyük puan daha iyi el.
    // Puan = kategori << 20 | beş kartın sırası (her biri 4 bit, as = 14).
    public static class PokerHand
    {
        public static readonly string[] CategoryNames =
            { "Yüksek Kart", "Per", "Döper", "Üçlü", "Kent", "Renk", "Ful", "Kare", "Sıralı Renk", "Floş Royal" };

        public static int Category(int score) => score >> 20;

        public static string Name(int score)
        {
            int c = Category(score);
            if (c == 8 && ((score >> 16) & 15) == 14) return CategoryNames[9];
            return CategoryNames[c];
        }

        static int High(int id) { int r = Cards.Rank(id); return r == 1 ? 14 : r; }

        public static int Best(IReadOnlyList<int> cards)
        {
            int n = cards.Count;
            if (n < 5) return Partial(cards);
            int best = -1;
            var five = new int[5];
            for (int a = 0; a < n - 4; a++)
            for (int b = a + 1; b < n - 3; b++)
            for (int c = b + 1; c < n - 2; c++)
            for (int d = c + 1; d < n - 1; d++)
            for (int e = d + 1; e < n; e++)
            {
                five[0] = cards[a]; five[1] = cards[b]; five[2] = cards[c]; five[3] = cards[d]; five[4] = cards[e];
                int s = Five(five);
                if (s > best) best = s;
            }
            return best;
        }

        // 5'ten az kart (ön flop gibi): yalnızca per/yüksek kart.
        static int Partial(IReadOnlyList<int> cards)
        {
            var ranks = new List<int>();
            foreach (int id in cards) ranks.Add(High(id));
            ranks.Sort((x, y) => y.CompareTo(x));
            int cat = 0;
            for (int i = 0; i + 1 < ranks.Count; i++)
                if (ranks[i] == ranks[i + 1])
                {
                    cat = 1;
                    int p = ranks[i];
                    ranks.RemoveAt(i); ranks.RemoveAt(i);
                    ranks.Insert(0, p); ranks.Insert(0, p);
                    break;
                }
            return Encode(cat, ranks);
        }

        static int Encode(int category, IList<int> ranks)
        {
            int s = category;
            for (int i = 0; i < 5; i++) s = (s << 4) | (i < ranks.Count ? ranks[i] : 0);
            return s;
        }

        public static int Five(int[] c)
        {
            Span<int> r = stackalloc int[5];
            for (int i = 0; i < 5; i++) r[i] = High(c[i]);
            // Büyükten küçüğe sırala.
            for (int i = 1; i < 5; i++)
            {
                int v = r[i], j = i - 1;
                while (j >= 0 && r[j] < v) { r[j + 1] = r[j]; j--; }
                r[j + 1] = v;
            }
            bool flush = Cards.Suit(c[0]) == Cards.Suit(c[1]) && Cards.Suit(c[0]) == Cards.Suit(c[2])
                && Cards.Suit(c[0]) == Cards.Suit(c[3]) && Cards.Suit(c[0]) == Cards.Suit(c[4]);
            bool distinct = r[0] != r[1] && r[1] != r[2] && r[2] != r[3] && r[3] != r[4];
            int straightHigh = 0;
            if (distinct)
            {
                if (r[0] - r[4] == 4) straightHigh = r[0];
                else if (r[0] == 14 && r[1] == 5 && r[4] == 2) straightHigh = 5; // A-2-3-4-5
            }
            if (straightHigh > 0)
                return Encode(flush ? 8 : 4, new[] { straightHigh, straightHigh - 1, straightHigh - 2, straightHigh - 3, Math.Max(1, straightHigh - 4) });
            if (flush) return Encode(5, new[] { r[0], r[1], r[2], r[3], r[4] });

            // Gruplar: (adet, sıra) büyükten küçüğe.
            var groups = new List<(int count, int rank)>();
            for (int i = 0; i < 5;)
            {
                int j = i;
                while (j < 5 && r[j] == r[i]) j++;
                groups.Add((j - i, r[i]));
                i = j;
            }
            groups.Sort((x, y) => x.count != y.count ? y.count.CompareTo(x.count) : y.rank.CompareTo(x.rank));
            var order = new List<int>();
            foreach (var g in groups)
                for (int k = 0; k < g.count; k++) order.Add(g.rank);
            int cat = groups[0].count switch
            {
                4 => 7,
                3 => groups[1].count == 2 ? 6 : 3,
                2 => groups[1].count == 2 ? 2 : 1,
                _ => 0
            };
            return Encode(cat, order);
        }

        // Ön flop el gücü (0..1): Chen formülüne yakın basit puan.
        public static double Preflop(int a, int b)
        {
            int ha = High(a), hb = High(b);
            if (ha < hb) (ha, hb) = (hb, ha);
            double score = ha switch { 14 => 10, 13 => 8, 12 => 7, 11 => 6, _ => ha / 2.0 };
            if (ha == hb) score = Math.Max(5, score * 2);
            if (Cards.Suit(a) == Cards.Suit(b)) score += 2;
            int gap = ha - hb - 1;
            if (ha != hb)
            {
                score -= gap switch { 0 => 0, 1 => 1, 2 => 2, 3 => 4, _ => 5 };
                if (gap <= 1 && ha < 12) score += 1;
            }
            return Math.Max(0, Math.Min(1, (score + 1) / 21.0));
        }
    }
}
