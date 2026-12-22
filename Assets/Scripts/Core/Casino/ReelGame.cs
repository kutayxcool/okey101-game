using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    /// <summary>Makaralardaki simgeler. Sıra, simge resminin (Resources/Makine) hücre sırasıdır.</summary>
    public enum Reel { Yedi, UcBar, IkiBar, Bar, Can, Kiraz, Limon, Portakal, Erik, Karpuz, Yildiz, Elmas, Tac, Nal, Uzum, Bos }

    /// <summary>Kazanan çizgi: hangi çizgi, kaç makara, kaç katı.</summary>
    public readonly struct ReelWin
    {
        public readonly int Line, Count, Amount;
        public ReelWin(int line, int count, int amount)
        {
            Line = line;
            Count = count;
            Amount = amount;
        }
    }

    /// <summary>
    /// Üç makaralı makineler. Her makara eşit olasılıkla durur; ödemeler geri ödeme oranı %95 olacak biçimde seçilmiştir
    /// (ReturnRate tam sayımla hesaplar). Bahis çizgilere eşit bölünür.
    /// </summary>
    public sealed class ReelGame
    {
        public readonly string Name;
        public readonly Reel[][] Strips;
        public readonly int[][] Lines;                       // her makara için satır: 0 üst, 1 orta, 2 alt
        public readonly (Reel symbol, int pay)[] Triples;     // üç aynı
        public readonly int AnyBar, TwoCherries, OneCherry;   // 0: böyle bir ödeme yok

        ReelGame(string name, Reel[][] strips, int[][] lines, (Reel, int)[] triples, int anyBar, int two, int one)
        {
            Name = name;
            Strips = strips;
            Lines = lines;
            Triples = triples;
            AnyBar = anyBar;
            TwoCherries = two;
            OneCherry = one;
        }

        static bool IsBar(Reel r) => r is Reel.Bar or Reel.IkiBar or Reel.UcBar;

        /// <summary>Bir çizginin, çizgi bahsinin kaç katını ödediği. count: ödemeye katılan makara sayısı.</summary>
        public int Pays(Reel a, Reel b, Reel c, out int count)
        {
            count = 3;
            if (a == b && b == c && a != Reel.Bos)
                foreach (var (symbol, pay) in Triples) if (symbol == a) return pay;
            if (AnyBar > 0 && IsBar(a) && IsBar(b) && IsBar(c)) return AnyBar;
            count = 2;
            if (a == Reel.Kiraz && b == Reel.Kiraz) return TwoCherries;
            count = 1;
            return a == Reel.Kiraz ? OneCherry : 0;
        }

        public Reel At(int reel, int stop, int row)
        {
            var strip = Strips[reel];
            return strip[((stop + row - 1) % strip.Length + strip.Length) % strip.Length];
        }

        /// <summary>Makaraların duracağı yerler; ortadaki satır stop'tadır.</summary>
        public int[] Spin(Random r)
        {
            var stops = new int[Strips.Length];
            for (int i = 0; i < stops.Length; i++) stops[i] = r.Next(Strips[i].Length);
            return stops;
        }

        /// <summary>Duruşun kazancı. bet bütün çizgilerin toplam bahsidir, çizgi sayısına tam bölünmelidir.</summary>
        public int Score(int[] stops, int bet, List<ReelWin> wins = null)
        {
            wins?.Clear();
            int perLine = bet / Lines.Length, total = 0;
            for (int l = 0; l < Lines.Length; l++)
            {
                var row = Lines[l];
                int pay = Pays(At(0, stops[0], row[0]), At(1, stops[1], row[1]), At(2, stops[2], row[2]), out int count) * perLine;
                if (pay == 0) continue;
                total += pay;
                wins?.Add(new ReelWin(l, count, pay));
            }
            return total;
        }

        /// <summary>Uzun vadede geri dönen oran. Çizgilerin olasılığı aynıdır, tek çizgi saymak yeter.</summary>
        public double ReturnRate()
        {
            long paid = 0, all = 0;
            foreach (var a in Strips[0])
                foreach (var b in Strips[1])
                    foreach (var c in Strips[2]) { paid += Pays(a, b, c, out _); all++; }
            return (double)paid / all;
        }

        public double HitRate()
        {
            long hits = 0, all = 0;
            foreach (var a in Strips[0])
                foreach (var b in Strips[1])
                    foreach (var c in Strips[2]) { if (Pays(a, b, c, out _) > 0) hits++; all++; }
            return (double)hits / all;
        }

        // Verilen adetleri, aynı simgeler yan yana gelmeyecek biçimde şeride dizer.
        static Reel[] Strip(int seed, params (Reel symbol, int count)[] parts)
        {
            var bag = new List<Reel>();
            foreach (var (symbol, count) in parts) for (int i = 0; i < count; i++) bag.Add(symbol);
            var r = new Random(seed);
            Reel[] best = null;
            int fewest = int.MaxValue;
            for (int attempt = 0; attempt < 60 && fewest > 0; attempt++)
            {
                var a = bag.ToArray();
                for (int i = a.Length - 1; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
                int touching = 0;
                for (int i = 0; i < a.Length; i++) if (a[i] == a[(i + 1) % a.Length]) touching++;
                if (touching >= fewest) continue;
                fewest = touching;
                best = a;
            }
            return best;
        }

        static readonly int[][] Middle = { new[] { 1, 1, 1 } };
        static readonly int[][] Five = { new[] { 1, 1, 1 }, new[] { 0, 0, 0 }, new[] { 2, 2, 2 }, new[] { 0, 1, 2 }, new[] { 2, 1, 0 } };

        /// <summary>Kollu slot: tek çizgi, yediler, barlar, çan ve kiraz.</summary>
        public static readonly ReelGame Lever = new ReelGame("Kollu Slot", new[]
            {
                Strip(11, (Reel.Yedi, 1), (Reel.UcBar, 2), (Reel.IkiBar, 3), (Reel.Bar, 4), (Reel.Can, 2), (Reel.Kiraz, 4), (Reel.Bos, 6)),
                Strip(12, (Reel.Yedi, 2), (Reel.UcBar, 1), (Reel.IkiBar, 3), (Reel.Bar, 3), (Reel.Can, 3), (Reel.Kiraz, 2), (Reel.Bos, 8)),
                Strip(13, (Reel.Yedi, 1), (Reel.UcBar, 2), (Reel.IkiBar, 3), (Reel.Bar, 4), (Reel.Can, 4), (Reel.Kiraz, 2), (Reel.Bos, 6))
            }, Middle,
            new[] { (Reel.Yedi, 200), (Reel.UcBar, 80), (Reel.IkiBar, 40), (Reel.Bar, 20), (Reel.Can, 18), (Reel.Kiraz, 10) }, 5, 5, 2);

        /// <summary>Meyve makinesi: üç satır, beş çizgi; kazanç kırmızı-siyahla ikiye katlanabilir.</summary>
        public static readonly ReelGame Fruit = new ReelGame("Meyve Makinesi", new[]
            {
                Strip(21, (Reel.Kiraz, 5), (Reel.Limon, 4), (Reel.Portakal, 3), (Reel.Erik, 3), (Reel.Karpuz, 3), (Reel.Yildiz, 1), (Reel.Yedi, 1)),
                Strip(22, (Reel.Kiraz, 3), (Reel.Limon, 5), (Reel.Portakal, 3), (Reel.Erik, 4), (Reel.Karpuz, 2), (Reel.Yildiz, 2), (Reel.Yedi, 1)),
                Strip(23, (Reel.Kiraz, 3), (Reel.Limon, 5), (Reel.Portakal, 3), (Reel.Erik, 4), (Reel.Karpuz, 2), (Reel.Yildiz, 2), (Reel.Yedi, 1))
            }, Five,
            new[] { (Reel.Yedi, 300), (Reel.Yildiz, 150), (Reel.Karpuz, 50), (Reel.Erik, 25), (Reel.Portakal, 15), (Reel.Limon, 15), (Reel.Kiraz, 12) }, 0, 3, 1);

        /// <summary>Büyük ikramiye makinesi. Üç taç bu tabloda yoktur: ikramiyeyi Jackpot sınıfı çeker.</summary>
        public static readonly ReelGame Jackpot = new ReelGame("Büyük İkramiye", new[]
            {
                Strip(31, (Reel.Tac, 1), (Reel.Elmas, 2), (Reel.Yedi, 3), (Reel.Nal, 4), (Reel.Can, 4), (Reel.Kiraz, 4), (Reel.Bos, 6)),
                Strip(32, (Reel.Tac, 1), (Reel.Elmas, 2), (Reel.Yedi, 3), (Reel.Nal, 4), (Reel.Can, 4), (Reel.Kiraz, 4), (Reel.Bos, 6)),
                Strip(33, (Reel.Tac, 1), (Reel.Elmas, 2), (Reel.Yedi, 3), (Reel.Nal, 4), (Reel.Can, 4), (Reel.Kiraz, 4), (Reel.Bos, 6))
            }, Middle,
            new[] { (Reel.Elmas, 200), (Reel.Yedi, 80), (Reel.Nal, 40), (Reel.Can, 23), (Reel.Kiraz, 12) }, 0, 4, 1);
    }
}
