using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    /// <summary>Video slotun simgeleri; sıra resmin hücre sırasıdır. Jöker saçılım dışındakilerin yerine geçer.</summary>
    public enum Gem { Joker, Vapur, Lale, Nazar, Nar, As, Kiz, Vale, Papaz, Fener }

    /// <summary>
    /// Beş makara, üç satır, yirmi çizgi. Üç ve daha çok fener bedava dönüş verir, bedava dönüşte kazanç ikiye katlanır.
    /// Bahis yirmi çizginin toplamıdır. Geri ödeme oranı ReturnRate ile kesin hesaplanır.
    /// </summary>
    public sealed class VideoSlot
    {
        public const int Reels = 5, Rows = 3, FreeFactor = 2;
        public static readonly VideoSlot Bogaz = new VideoSlot();

        /// <summary>Her çizgi beş makaradaki satırdır: 0 üst, 1 orta, 2 alt.</summary>
        public static readonly int[][] Lines =
        {
            new[] { 1, 1, 1, 1, 1 }, new[] { 0, 0, 0, 0, 0 }, new[] { 2, 2, 2, 2, 2 }, new[] { 0, 1, 2, 1, 0 }, new[] { 2, 1, 0, 1, 2 },
            new[] { 1, 0, 0, 0, 1 }, new[] { 1, 2, 2, 2, 1 }, new[] { 0, 0, 1, 2, 2 }, new[] { 2, 2, 1, 0, 0 }, new[] { 1, 2, 1, 0, 1 },
            new[] { 1, 0, 1, 2, 1 }, new[] { 0, 1, 1, 1, 0 }, new[] { 2, 1, 1, 1, 2 }, new[] { 0, 1, 0, 1, 0 }, new[] { 2, 1, 2, 1, 2 },
            new[] { 1, 1, 0, 1, 1 }, new[] { 1, 1, 2, 1, 1 }, new[] { 0, 0, 2, 0, 0 }, new[] { 2, 2, 0, 2, 2 }, new[] { 0, 2, 2, 2, 0 }
        };

        // Çizgi bahsinin katı: üç, dört, beş aynı.
        static readonly int[][] Pay =
        {
            null, new[] { 80, 360, 2000 }, new[] { 50, 220, 1000 }, new[] { 36, 130, 500 }, new[] { 30, 100, 400 },
            new[] { 20, 64, 240 }, new[] { 12, 40, 160 }, new[] { 12, 36, 140 }, new[] { 18, 56, 220 }, null
        };
        public static readonly int[] FreeSpins = { 0, 0, 0, 8, 12, 20 };   // fener sayısına göre
        public static readonly int[] ScatterPay = { 0, 0, 0, 2, 10, 50 };  // toplam bahsin katı

        public readonly Gem[][] Strips = new Gem[Reels][];

        VideoSlot()
        {
            for (int r = 0; r < Reels; r++)
            {
                bool edge = r is 0 or 4;
                var left = new[] { edge ? 0 : 1, 2, 3, edge ? 4 : 3, 4, 4, 5, 5, 4, 1 };
                Strips[r] = Arrange(left, 91 + r * 17);
            }
        }

        // Aynı simge üç satırlık pencereye iki kez girmesin diye en az iki ara verilerek dizilir.
        static Gem[] Arrange(int[] counts, int seed)
        {
            int n = 0;
            foreach (int c in counts) n += c;
            var random = new Random(seed);
            for (; ; )
            {
                var left = (int[])counts.Clone();
                var strip = new Gem[n];
                int at = 0;
                for (; at < n; at++)
                {
                    int total = 0;
                    bool Free(int s) => left[s] > 0 && !(at > 0 && (int)strip[at - 1] == s) && !(at > 1 && (int)strip[at - 2] == s)
                        && !(at == n - 1 && ((int)strip[0] == s || (int)strip[1] == s)) && !(at == n - 2 && (int)strip[0] == s);
                    for (int s = 0; s < left.Length; s++) if (Free(s)) total += left[s] * left[s];
                    if (total == 0) break;
                    int roll = random.Next(total), pick = 0;
                    for (; ; pick++) if (Free(pick) && (roll -= left[pick] * left[pick]) < 0) break;
                    strip[at] = (Gem)pick;
                    left[pick]--;
                }
                if (at == n) return strip;
            }
        }

        public Gem At(int reel, int stop, int row)
        {
            var strip = Strips[reel];
            return strip[((stop + row - 1) % strip.Length + strip.Length) % strip.Length];
        }

        public int[] Spin(Random r)
        {
            var stops = new int[Reels];
            for (int i = 0; i < Reels; i++) stops[i] = r.Next(Strips[i].Length);
            return stops;
        }

        /// <summary>Bir simgenin üç, dört, beş aynı için ödediği kat; ödemeyenlerde null.</summary>
        public static int[] Table(Gem gem) => Pay[(int)gem];

        static int LinePay(Gem a, Gem b, Gem c, Gem d, Gem e, out int count)
        {
            // İlk makarada jöker yoktur; çizginin simgesi ilk makaradakidir.
            count = 1;
            var pay = Pay[(int)a];
            if (pay == null) return 0;
            bool Same(Gem g) => g == a || g == Gem.Joker;
            if (Same(b)) { count = 2; if (Same(c)) { count = 3; if (Same(d)) { count = 4; if (Same(e)) count = 5; } } }
            return count < 3 ? 0 : pay[count - 3];
        }

        public int Scatters(int[] stops)
        {
            int n = 0;
            for (int r = 0; r < Reels; r++)
                for (int row = 0; row < Rows; row++) if (At(r, stops[r], row) == Gem.Fener) n++;
            return n;
        }

        /// <summary>Duruşun kazancı. bet yirmiye tam bölünmelidir. Kazanan çizgiler wins'e yazılır; fener ödemesinin çizgisi -1'dir.</summary>
        public int Score(int[] stops, int bet, bool free, List<ReelWin> wins = null)
        {
            wins?.Clear();
            int total = 0, line = bet / Lines.Length * (free ? FreeFactor : 1);
            for (int l = 0; l < Lines.Length; l++)
            {
                var row = Lines[l];
                int pay = line * LinePay(At(0, stops[0], row[0]), At(1, stops[1], row[1]), At(2, stops[2], row[2]), At(3, stops[3], row[3]), At(4, stops[4], row[4]), out int count);
                if (pay == 0) continue;
                total += pay;
                wins?.Add(new ReelWin(l, count, pay));
            }
            int scatters = Scatters(stops), extra = ScatterPay[scatters] * bet * (free ? FreeFactor : 1);
            if (extra > 0) { total += extra; wins?.Add(new ReelWin(-1, scatters, extra)); }
            return total;
        }

        public double ReturnRate()
        {
            double paid = 0;
            foreach (var a in Strips[0])
            foreach (Gem b in Enum.GetValues(typeof(Gem)))
            foreach (Gem c in Enum.GetValues(typeof(Gem)))
            foreach (Gem d in Enum.GetValues(typeof(Gem)))
            foreach (Gem e in Enum.GetValues(typeof(Gem)))
            {
                int pay = LinePay(a, b, c, d, e, out _);
                if (pay > 0) paid += (double)pay / Strips[0].Length * Share(1, b) * Share(2, c) * Share(3, d) * Share(4, e);
            }
            double free = 0;
            for (int mask = 0; mask < 1 << Reels; mask++)
            {
                double p = 1;
                int n = 0;
                for (int r = 0; r < Reels; r++)
                {
                    double q = Rows * Share(r, Gem.Fener);
                    bool on = (mask >> r & 1) != 0;
                    p *= on ? q : 1 - q;
                    if (on) n++;
                }
                paid += p * ScatterPay[n];
                free += p * FreeSpins[n];
            }
            // Bedava dönüşler de bedava dönüş getirebilir: beklenen sayı free / (1 - free).
            return paid * (1 + FreeFactor * free / (1 - free));
        }

        double Share(int reel, Gem gem)
        {
            int n = 0;
            foreach (var g in Strips[reel]) if (g == gem) n++;
            return (double)n / Strips[reel].Length;
        }
    }
}
