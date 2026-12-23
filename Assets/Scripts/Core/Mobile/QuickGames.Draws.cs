using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>Keno: kırk sayıdan en çok on tanesi seçilir, on top çekilir; tutan sayı kadar ödenir.</summary>
    public static class KenoGame
    {
        public const int Numbers = 40, Balls = 10, MaxPicks = 10;
        public static readonly string[] Names = { "Sakin", "Orta", "Cesur" };
        // risk, seçilen sayı adedi (1-10), tutan sayı: yüzde bir kat
        static readonly int[][][] pays =
        {
            new[]
            {
                new[] { 72, 170 },
                new[] { 0, 163, 580 },
                new[] { 0, 108, 250, 1200 },
                new[] { 0, 82, 160, 480, 2900 },
                new[] { 0, 0, 164, 400, 1550, 11000 },
                new[] { 0, 0, 123, 240, 740, 3550, 33000 },
                new[] { 0, 0, 97, 170, 430, 1600, 9600, 110000 },
                new[] { 0, 0, 82, 130, 280, 870, 4000, 30000, 460000 },
                new[] { 0, 0, 0, 140, 270, 720, 2750, 15000, 150000, 500000 },
                new[] { 0, 0, 0, 110, 200, 460, 1500, 7150, 53000, 500000, 500000 }
            },
            new[]
            {
                new[] { 0, 386 },
                new[] { 0, 144, 710 },
                new[] { 0, 87, 260, 1850 },
                new[] { 0, 0, 206, 850, 8150 },
                new[] { 0, 0, 130, 380, 2100, 26000 },
                new[] { 0, 0, 91, 220, 880, 6400, 100000 },
                new[] { 0, 0, 0, 196, 630, 3300, 31000, 500000 },
                new[] { 0, 0, 0, 140, 360, 1500, 10000, 130000, 500000 },
                new[] { 0, 0, 0, 101, 240, 810, 4300, 39000, 500000, 500000 },
                new[] { 0, 0, 0, 81, 170, 480, 2150, 15000, 190000, 500000, 500000 }
            },
            new[]
            {
                new[] { 0, 386 },
                new[] { 0, 126, 830 },
                new[] { 0, 0, 372, 3750 },
                new[] { 0, 0, 163, 860, 12000 },
                new[] { 0, 0, 0, 466, 3450, 69000 },
                new[] { 0, 0, 0, 236, 1150, 11000, 320000 },
                new[] { 0, 0, 0, 0, 776, 5400, 77000, 500000 },
                new[] { 0, 0, 0, 0, 390, 2000, 19000, 380000, 500000 },
                new[] { 0, 0, 0, 0, 0, 1505, 10000, 130000, 500000, 500000 },
                new[] { 0, 0, 0, 0, 0, 750, 4250, 42000, 500000, 500000, 500000 }
            }
        };
        public static int FactorAt(int risk, int picks, int hits) => pays[risk][picks - 1][hits];

        /// <summary>Çekilen toplar, çıkış sırasıyla (0-39).</summary>
        public static int[] Draw(Luck luck)
        {
            var all = new int[Numbers];
            for (int i = 0; i < Numbers; i++) all[i] = i;
            luck.Shuffle(all);
            var balls = new int[Balls];
            Array.Copy(all, balls, Balls);
            return balls;
        }

        public static int Hits(ICollection<int> picks, int[] balls)
        {
            int n = 0;
            foreach (int b in balls) if (picks.Contains(b)) n++;
            return n;
        }
    }

    /// <summary>
    /// Bardak altı: bardaklar buharın içinde karışır, topun altında olduğu bardak bulunur. Topun yeri seçimden önce bellidir; karışma
    /// gözle izlenemez, sonuç yalnız şanstır.
    /// </summary>
    public sealed class CupsGame : StepGame
    {
        public const int Tours = 8;
        public static readonly string[] Names = { "Kolay", "Orta", "Zor", "Usta" };
        public static readonly int[] Cups = { 3, 3, 4, 5 }, Balls = { 2, 1, 1, 1 };
        readonly Luck luck;
        public readonly int Level;
        /// <summary>Altında top olan bardaklar.</summary>
        public bool[] Full { get; private set; }

        public CupsGame(int level, Luck luck) { Level = level; this.luck = luck; Shuffle(); }

        public override int Steps => Tours;
        protected override double Reach(int step) => Math.Pow((double)Balls[Level] / Cups[Level], step);

        /// <summary>Yeni tur: toplar yeniden gizlenir.</summary>
        public void Shuffle()
        {
            Full = new bool[Cups[Level]];
            for (int i = 0; i < Balls[Level]; i++) Full[i] = true;
            luck.Shuffle(Full);
        }

        public bool Lift(int cup)
        {
            if (Over) return false;
            if (!Full[cup]) { Lost = true; return false; }
            Good();
            return true;
        }
    }

    /// <summary>
    /// At yarışı: altı at, her yarışta yeniden kurulan güçler. Birinciliğe, ilk ikiye ve sırasız ikiliye oynanır; oranlar atın gerçek
    /// kazanma olasılığından hesaplanır, her bahsin geri ödemesi aynıdır.
    /// </summary>
    public sealed class RaceGame
    {
        public const int Horses = 6;
        public static readonly string[] Names =
        {
            "Fırtına Kızı", "Kara Şimşek", "Poyraz", "Altın Nal", "Deli Rüzgâr", "Sabah Yıldızı", "Yıldırım Bey", "Kestane", "Gökçe", "Bulut", "Mavi Duman", "Zeybek",
            "Toroslu", "Küheylan", "Karayel", "Pamuk", "Tayfun", "Nazlı", "Akıncı", "Ceylan", "Kır Çiçeği", "Paşa", "Uçarı", "Lodos"
        };
        public readonly int[] Name = new int[Horses];
        readonly double[] power = new double[Horses];      // birinci gelme olasılığı

        public RaceGame(Luck luck)
        {
            var names = new int[Names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = i;
            luck.Shuffle(names);
            double sum = 0;
            for (int i = 0; i < Horses; i++) { Name[i] = names[i]; sum += power[i] = .25 + Math.Pow(luck.Unit(), 1.7) * 2; }
            for (int i = 0; i < Horses; i++) power[i] /= sum;
        }

        public double Win(int horse) => power[horse];
        /// <summary>a birinci, b ikinci.</summary>
        double Exact(int a, int b) => power[a] * power[b] / (1 - power[a]);
        public double Pair(int a, int b) => Exact(a, b) + Exact(b, a);
        public double Place(int horse)
        {
            double p = power[horse];
            for (int i = 0; i < Horses; i++) if (i != horse) p += Exact(i, horse);
            return p;
        }

        // Bahis yerleri: 0-5 birinci, 6-11 ilk iki, 12-26 ikililer.
        public const int Pairs = 15, Spots = Horses * 2 + Pairs;
        static readonly (int, int)[] pairs = AllPairs();
        static (int, int)[] AllPairs()
        {
            var all = new (int, int)[Pairs];
            for (int a = 0, n = 0; a < Horses; a++) for (int b = a + 1; b < Horses; b++) all[n++] = (a, b);
            return all;
        }
        public static (int a, int b) PairOf(int spot) => pairs[spot - Horses * 2];
        public double Chance(int spot) => spot < Horses ? Win(spot) : spot < Horses * 2 ? Place(spot - Horses) : Pair(PairOf(spot).a, PairOf(spot).b);
        public int Factor(int spot) => Quick.Fair(Chance(spot));

        /// <summary>Varış sırası: her basamak, kalanların gücüyle orantılı seçilir.</summary>
        public int[] Run(Luck luck)
        {
            var order = new int[Horses];
            var gone = new bool[Horses];
            double left = 1;
            for (int place = 0; place < Horses; place++)
            {
                double u = luck.Unit() * left;
                int pick = -1;
                for (int i = 0; i < Horses; i++)
                {
                    if (gone[i]) continue;
                    pick = i;
                    if ((u -= power[i]) < 0) break;
                }
                gone[pick] = true;
                left -= power[pick];
                order[place] = pick;
            }
            return order;
        }

        public static bool Hits(int spot, int[] order)
        {
            if (spot < Horses) return order[0] == spot;
            if (spot < Horses * 2) return order[0] == spot - Horses || order[1] == spot - Horses;
            var (a, b) = PairOf(spot);
            return order[0] == a && order[1] == b || order[0] == b && order[1] == a;
        }

        /// <summary>Yerlere konan bahislerin (dolar) toplam geri dönüşü, sent olarak.</summary>
        public long Prize(int[] order, long[] bets)
        {
            long sum = 0;
            for (int s = 0; s < Spots; s++) if (bets[s] > 0 && Hits(s, order)) sum += Quick.Prize(Factor(s), bets[s]);
            return sum;
        }
    }
}
