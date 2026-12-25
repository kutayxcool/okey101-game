using System;

namespace Okey.Core.Sport
{
    /// <summary>Tahtaya saplanan bir ok: milimetre olarak yeri, dilimi ve katı.</summary>
    public readonly struct DartHit
    {
        public readonly double X, Y;
        /// <summary>1–20, göbekte 25, tahtanın dışında 0.</summary>
        public readonly int Number;
        /// <summary>1, 2 (dış halka, iç göbek) ya da 3 (iç halka).</summary>
        public readonly int Times;

        public DartHit(double x, double y, int number, int times)
        {
            X = x;
            Y = y;
            Number = number;
            Times = times;
        }

        public int Points => Number * Times;
        public bool Double => Times == 2;
        public string Name => DartBoard.Name(Number, Times);
    }

    /// <summary>
    /// Dart tahtası, milimetre. Orta nokta (0,0), 20 yukarıdadır. Çift ve üçlü halkalar gerçeğinden (8 mm) biraz
    /// geniştir: atış fareyle değil, kayan iki çubuğu durdurarak yapılır.
    /// </summary>
    public static class DartBoard
    {
        public const double InnerBull = 7.5, OuterBull = 17, TrebleIn = 96, TrebleOut = 108, DoubleIn = 158, DoubleOut = 170, Edge = 225;
        public static readonly int[] Order = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };

        public static string Name(int number, int times) =>
            number == 0 ? "Karavana" : number == 25 ? times == 2 ? "Tam göbek" : "Göbek" : times == 3 ? "Üçlü " + number : times == 2 ? "Çift " + number : number.ToString();

        /// <summary>Tabelada yazılan kısa ad: T20, D16, 5, 25, BULL.</summary>
        public static string Short(int number, int times) =>
            number == 0 ? "0" : number == 25 ? times == 2 ? "BULL" : "25" : (times == 3 ? "T" : times == 2 ? "D" : "") + number;

        public static DartHit Hit(double x, double y)
        {
            double r = Math.Sqrt(x * x + y * y);
            if (r <= InnerBull) return new DartHit(x, y, 25, 2);
            if (r <= OuterBull) return new DartHit(x, y, 25, 1);
            if (r > DoubleOut) return new DartHit(x, y, 0, 1);
            double degrees = Math.Atan2(x, y) * 180 / Math.PI; // 0 yukarı, saat yönünde artar
            int slice = (int)Math.Floor((degrees + 369) / 18) % 20;
            int times = r >= DoubleIn ? 2 : r >= TrebleIn && r <= TrebleOut ? 3 : 1;
            return new DartHit(x, y, Order[slice], times);
        }

        /// <summary>Bir dilimin ortası. Teklide iki halka arasındaki geniş alan seçilir.</summary>
        public static (double x, double y) Middle(int number, int times)
        {
            if (number == 25) return times == 2 ? (0, 0) : (0, (InnerBull + OuterBull) / 2);
            double r = times == 3 ? (TrebleIn + TrebleOut) / 2 : times == 2 ? (DoubleIn + DoubleOut) / 2 : (TrebleOut + DoubleIn) / 2;
            double a = Array.IndexOf(Order, number) * 18 * Math.PI / 180;
            return (Math.Sin(a) * r, Math.Cos(a) * r);
        }

        /// <summary>Kalan sayıyı eldeki okla bitiren en rahat yol; yoksa null. Son ok çifttir.</summary>
        public static (int number, int times)[] Checkout(int score, int darts)
        {
            if (score < 2 || darts < 1 || score > 170) return null;
            foreach (int d in Doubles)
                if (Worth(d, 2) == score) return new[] { (d, 2) };
            if (darts < 2) return null;
            foreach (var first in Openers)
            {
                int left = score - Worth(first.number, first.times);
                if (left < 2) continue;
                foreach (int d in Doubles)
                    if (Worth(d, 2) == left) return new[] { first, (d, 2) };
            }
            if (darts < 3) return null;
            foreach (var first in Openers)
            {
                int left = score - Worth(first.number, first.times);
                if (left < 4) continue;
                var rest = Checkout(left, 2);
                if (rest != null && rest.Length == 2) return new[] { first, rest[0], rest[1] };
            }
            return null;
        }

        static int Worth(int number, int times) => number * times;

        // Kaçırınca yarısı da çift kalan sayılar önce gelir.
        static readonly int[] Doubles = { 16, 20, 8, 18, 12, 10, 4, 14, 6, 2, 19, 17, 15, 13, 11, 9, 7, 5, 3, 1, 25 };
        static readonly (int number, int times)[] Openers = BuildOpeners();

        static (int, int)[] BuildOpeners()
        {
            var list = new System.Collections.Generic.List<(int, int)>();
            for (int n = 20; n >= 1; n--) list.Add((n, 1)); // tekliyle hazırlanmak en kolayı
            for (int n = 20; n >= 1; n--) list.Add((n, 3));
            list.Add((25, 1));
            list.Add((25, 2));
            return list.ToArray();
        }
    }
}
