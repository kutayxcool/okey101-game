using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>
    /// Oyuncunun krupiyelik vardiyası: altı el. Kartlar açılır ya da top düşer; her misafire doğru ödeme süre bitmeden yapılır.
    /// </summary>
    public sealed class DealerShift
    {
        public const int Rounds = 6, SeatCount = 4;
        public const int Take = 0, Push = 1, Even = 2, ThreeTwo = 3;
        public static readonly string[] CardCalls = { "Kasa alır", "Berabere", "Öde 1 : 1", "Öde 3 : 2" };
        public static readonly string[] WheelCalls = { "Kasa alır", "1 : 1", "2 : 1", "8 : 1", "17 : 1", "35 : 1" };
        static readonly int[] odds = { 0, 1, 2, 8, 17, 35 };
        static readonly string[] names = { "Suna", "Kenan", "Belgin", "Orhan", "Meltem", "Tarık", "Feride", "Cihan", "Nalan", "Rıza", "Jale", "Umut" };

        public sealed class Seat
        {
            public string Name;
            public int Bet;
            public readonly List<int> Cards = new List<int>(); // 0–51: tür * 13 + değer
            public string On;                                  // ruletteki bahsi
            public int Right, Given = -1;                      // doğru cevap ve oyuncunun verdiği
            public int Total => Count(Cards);
            public bool Natural => Cards.Count == 2 && Total == 21;
        }

        public readonly bool Wheel;
        public readonly Seat[] Seats = new Seat[SeatCount];
        public readonly List<int> House = new List<int>();
        public int Number { get; private set; }                // ruletin düştüğü sayı
        public int Round { get; private set; }                 // 1’den başlar
        public int Right { get; private set; }
        public int Wrong { get; private set; }
        public int Streak { get; private set; }
        readonly Random rng;
        readonly int unit;

        /// <summary>tier: masaların bahis boyu; fişlerin büyüklüğünü belirler.</summary>
        public DealerShift(bool wheel, int seed, int tier = 0)
        {
            Wheel = wheel;
            rng = new Random(seed);
            unit = new[] { 50, 200, 1000, 5000 }[Math.Max(0, Math.Min(3, tier))];
            Next();
        }

        public string[] Calls => Wheel ? WheelCalls : CardCalls;
        /// <summary>Bu elde tanınan süre; vardiya ilerledikçe kısalır.</summary>
        public float Seconds => (Wheel ? 24 : 20) - Round * 1.5f;
        public int HouseTotal => Count(House);
        public bool Settled { get { foreach (var s in Seats) if (s.Given == -1) return false; return true; } }
        public bool Over => Round >= Rounds && Settled;
        /// <summary>Sırası gelen misafir; hepsi ödendiyse -1.</summary>
        public int Turn { get { for (int i = 0; i < SeatCount; i++) if (Seats[i].Given == -1) return i; return -1; } }

        public static int Count(IReadOnlyList<int> cards)
        {
            int sum = 0, aces = 0;
            foreach (int c in cards)
            {
                int rank = c % 13 + 1;
                sum += Math.Min(10, rank);
                if (rank == 1) aces++;
            }
            return aces > 0 && sum + 10 <= 21 ? sum + 10 : sum;
        }

        /// <summary>Misafire verilen karar; doğruysa true.</summary>
        public bool Answer(int seat, int call)
        {
            var s = Seats[seat];
            if (s.Given != -1) return false;
            s.Given = call;
            bool right = call == s.Right;
            if (right) { Right++; Streak++; } else { Wrong++; Streak = 0; }
            return right;
        }

        /// <summary>Süre bitti: ödenmeyenler yanlış sayılır.</summary>
        public void TimeOut() { for (int i = 0; i < SeatCount; i++) if (Seats[i].Given == -1) Answer(i, -2 - i); }

        /// <summary>Yeni el; vardiya bittiyse false.</summary>
        public bool Next()
        {
            if (Round > 0 && !Settled || Round >= Rounds) return false;
            Round++;
            House.Clear();
            for (int i = 0; i < SeatCount; i++)
            {
                string name;
                do name = names[rng.Next(names.Length)]; while (Array.Exists(Seats, s => s != null && s.Name == name));
                Seats[i] = new Seat { Name = name, Bet = unit * (1 + rng.Next(8)) };
            }
            if (Wheel) Spin(); else Deal();
            return true;
        }

        void Deal()
        {
            var shoe = new List<int>();
            for (int c = 0; c < 52; c++) shoe.Add(c);
            int Draw() { int k = rng.Next(shoe.Count), c = shoe[k]; shoe.RemoveAt(k); return c; }
            int Pick(Func<int, bool> want) { for (int t = 0; t < 400; t++) { int k = rng.Next(shoe.Count); if (!want(shoe[k] % 13 + 1)) continue; int c = shoe[k]; shoe.RemoveAt(k); return c; } return Draw(); }
            House.Add(Draw());
            House.Add(Draw());
            foreach (var s in Seats)
            {
                if (rng.Next(7) == 0) { s.Cards.Add(Pick(r => r == 1)); s.Cards.Add(Pick(r => r >= 10)); continue; }
                s.Cards.Add(Draw());
                s.Cards.Add(Draw());
                // Kimi temkinli, kimi gözü kara.
                int stop = 14 + rng.Next(5);
                while (s.Total < stop) s.Cards.Add(Draw());
            }
            while (HouseTotal < 17) House.Add(Draw());
            bool natural = House.Count == 2 && HouseTotal == 21;
            foreach (var s in Seats)
                s.Right = s.Total > 21 ? Take
                    : s.Natural ? natural ? Push : ThreeTwo
                    : natural ? Take
                    : HouseTotal > 21 || s.Total > HouseTotal ? Even
                    : s.Total == HouseTotal ? Push : Take;
        }

        static readonly int[] reds = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        public static bool Red(int n) => Array.IndexOf(reds, n) >= 0;

        void Spin()
        {
            Number = rng.Next(37);
            foreach (var s in Seats)
            {
                // Bahislerin yarısından çoğu tutsun ki ödenecek oran bulunsun.
                bool aim = rng.Next(100) < 55 && Number > 0;
                int n = aim ? Number : 1 + rng.Next(36), pays = 0;
                bool hit = false;
                switch (rng.Next(9))
                {
                    case 0: { bool red = aim ? Red(n) : rng.Next(2) == 0; s.On = red ? "Kırmızı" : "Siyah"; hit = Number > 0 && Red(Number) == red; pays = 1; break; }
                    case 1: { bool odd = aim ? n % 2 == 1 : rng.Next(2) == 0; s.On = odd ? "Tek" : "Çift"; hit = Number > 0 && Number % 2 == 1 == odd; pays = 1; break; }
                    case 2: { bool low = aim ? n <= 18 : rng.Next(2) == 0; s.On = low ? "1–18" : "19–36"; hit = Number > 0 && Number <= 18 == low; pays = 1; break; }
                    case 3: { int d = (n - 1) / 12; s.On = new[] { "1. düzine", "2. düzine", "3. düzine" }[d]; hit = Number > 0 && (Number - 1) / 12 == d; pays = 2; break; }
                    case 4: { int c = (n - 1) % 3; s.On = new[] { "1. kolon", "2. kolon", "3. kolon" }[c]; hit = Number > 0 && (Number - 1) % 3 == c; pays = 2; break; }
                    case 5:
                    {
                        // Dört sayının köşesi: sol üst sayı 3’ün katı olamaz ve son sıraya gelemez.
                        int a = n; if (a % 3 == 0) a--; if (a > 33) a -= 3;
                        s.On = $"{a}-{a + 1}-{a + 3}-{a + 4}";
                        hit = Number == a || Number == a + 1 || Number == a + 3 || Number == a + 4;
                        pays = 8;
                        break;
                    }
                    case 6: { int a = n % 3 == 0 ? n - 1 : n; s.On = $"{a}-{a + 1}"; hit = Number == a || Number == a + 1; pays = 17; break; }
                    default: s.On = n.ToString(); hit = Number == n; pays = 35; break;
                }
                s.Right = hit ? Array.IndexOf(odds, pays) : Take;
            }
        }
    }
}
