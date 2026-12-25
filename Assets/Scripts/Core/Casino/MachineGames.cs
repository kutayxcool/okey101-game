using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    // Risk - Rich'in makineleri. Her oyunun sonucu burada çekilir, ekran yalnızca o sonucu oynatır.
    // Ödemeler onda bir katlarla yazılır (38 = 3,8 kat); bahis dolar da sent de olabilir, ödeme aynı birimdedir.
    // Oyun, bir dolarlık bahsin küsuratı kaybolmasın diye sentle çağırır (bet × 100).

    /// <summary>Mekanik at yarışı: altı at, her birinin kazanma ihtimali ve ödediği kat.</summary>
    public static class HorseRace
    {
        public static readonly string[] Names = { "Şimşek", "Karayel", "Poyraz", "Lodos", "Yakamoz", "Uğurböceği" };
        public static readonly int[] Chance = { 32, 24, 18, 13, 8, 5 };        // yüzde
        public static readonly int[] Pay = { 30, 40, 53, 73, 119, 190 };

        /// <summary>Bitiş sırası: ilk eleman kazanan atın numarasıdır.</summary>
        public static int[] Run(Random random)
        {
            var left = (int[])Chance.Clone();
            var order = new int[left.Length];
            int total = 100;
            for (int place = 0; place < order.Length; place++)
            {
                int roll = random.Next(total), horse = 0;
                while ((roll -= left[horse]) >= 0) horse++;
                order[place] = horse;
                total -= left[horse];
                left[horse] = 0;
            }
            return order;
        }

        public static int Prize(int horse, int[] order, int bet) => order[0] == horse ? (int)((long)bet * Pay[horse] / 10) : 0;
    }

    /// <summary>Dev çarkıfelek: elli iki dilim, altı çeşit. Dilimin sayısı bahsin kaç katı geri verildiğidir.</summary>
    public static class BigWheel
    {
        public static readonly int[] Pay = { 2, 4, 6, 12, 24, 48 };
        public static readonly int[] Slots = { 25, 12, 8, 4, 2, 1 };
        public static readonly int[] Wheel = Build();

        // Çok olanlar eşit aralıkla dağılır; 2'ler hep araya girer.
        static int[] Build()
        {
            int n = 0;
            foreach (int c in Slots) n += c;
            var wheel = new int[n];
            for (int i = 0; i < n; i++) wheel[i] = -1;
            for (int kind = Slots.Length - 1; kind >= 0; kind--)
                for (int k = 0; k < Slots[kind]; k++)
                {
                    int at = (int)((k + .5) * n / Slots[kind]) % n;
                    while (wheel[at] >= 0) at = (at + 1) % n;
                    wheel[at] = kind;
                }
            return wheel;
        }

        public static int Spin(Random random) => random.Next(Wheel.Length);
        public static int Prize(int kind, int slot, int bet) => Wheel[slot] == kind ? bet * Pay[kind] : 0;
    }

    /// <summary>Plinko: top on iki sıra çividen düşer, her çivide yarı yarıya sağa ya da sola gider.</summary>
    public static class Plinko
    {
        public const int Pegs = 12;
        public static readonly string[] Names = { "Sakin", "Orta", "Cesur" };
        // Yarısı yazılıdır, tablo ortaya göre bakışıktır (yüzde bir kat).
        static readonly int[][] Half =
        {
            new[] { 1000, 300, 160, 140, 110, 90, 50 }, new[] { 3300, 1100, 400, 200, 110, 50, 30 }, new[] { 17000, 2400, 800, 200, 60, 20, 10 }
        };

        public static int PayAt(int risk, int bin) => Half[risk][Math.Min(bin, Pegs - bin)];
        /// <summary>Topun her sırada sağa gidip gitmediği. Düştüğü göz sağa gidiş sayısıdır.</summary>
        public static bool[] Drop(Random random)
        {
            var path = new bool[Pegs];
            for (int i = 0; i < Pegs; i++) path[i] = random.Next(2) == 1;
            return path;
        }
        public static int Bin(bool[] path) { int n = 0; foreach (bool right in path) if (right) n++; return n; }
        public static int Prize(int risk, int bin, int bet) => (int)((long)bet * PayAt(risk, bin) / 100);
    }

    /// <summary>Keno: seksen sayıdan en çok sekizi seçilir, makine yirmi top çeker.</summary>
    public static class Keno
    {
        public const int Numbers = 80, Drawn = 20, MostPicks = 8;
        // [seçilen - 1][tutan]: onda bir kat.
        public static readonly int[][] Pay =
        {
            new[] { 0, 38 }, new[] { 0, 10, 95 }, new[] { 0, 0, 27, 420 }, new[] { 0, 0, 16, 65, 1070 }, new[] { 0, 0, 0, 45, 230, 4500 },
            new[] { 0, 0, 0, 22, 100, 720, 12000 }, new[] { 0, 0, 0, 12, 45, 250, 2700, 36000 }, new[] { 0, 0, 0, 0, 34, 130, 950, 10000, 120000 }
        };

        public static int[] Draw(Random random)
        {
            var balls = new int[Numbers];
            for (int i = 0; i < Numbers; i++) balls[i] = i + 1;
            for (int i = 0; i < Drawn; i++)
            {
                int j = random.Next(i, Numbers);
                (balls[i], balls[j]) = (balls[j], balls[i]);
            }
            Array.Resize(ref balls, Drawn);
            return balls;
        }

        public static int Hits(ICollection<int> picks, int[] drawn) { int n = 0; foreach (int b in drawn) if (picks.Contains(b)) n++; return n; }
        public static long Prize(int picks, int hits, int bet) => picks is < 1 or > MostPicks ? 0 : (long)bet * Pay[picks - 1][hits] / 10;
    }

    /// <summary>Tombala makinesi: on beş sayılık kart, elli beş top. Dolan her sıra çinko, üçü birden tombala.</summary>
    public static class TombalaMachine
    {
        public const int Numbers = 90, Drawn = 55, Rows = 3, PerRow = 5;
        public static readonly int[] Pay = { 0, 25, 150, 8000 };       // dolan sıra sayısına göre onda bir kat

        /// <summary>Gerçek tombala kartı: 3 × 9 göz, sütunlar onluklara ayrılır; boş göz 0'dır.</summary>
        public static int[] Card(Random random)
        {
            for (; ; )
            {
                var card = new int[27];
                var perColumn = new int[9];
                for (int row = 0; row < Rows; row++)
                {
                    var columns = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
                    for (int k = 0; k < PerRow; k++)
                    {
                        int at = random.Next(columns.Count);
                        card[row * 9 + columns[at]] = -1;
                        perColumn[columns[at]]++;
                        columns.RemoveAt(at);
                    }
                }
                if (Array.Exists(perColumn, n => n == 0)) continue;
                for (int c = 0; c < 9; c++)
                {
                    int low = c == 0 ? 1 : c * 10, high = c == 8 ? 90 : c * 10 + 9;
                    var pool = new SortedSet<int>();
                    while (pool.Count < perColumn[c]) pool.Add(random.Next(low, high + 1));
                    var next = pool.GetEnumerator();
                    for (int row = 0; row < Rows; row++)
                        if (card[row * 9 + c] == -1) { next.MoveNext(); card[row * 9 + c] = next.Current; }
                }
                return card;
            }
        }

        public static int[] Draw(Random random)
        {
            var balls = new int[Numbers];
            for (int i = 0; i < Numbers; i++) balls[i] = i + 1;
            for (int i = 0; i < Drawn; i++)
            {
                int j = random.Next(i, Numbers);
                (balls[i], balls[j]) = (balls[j], balls[i]);
            }
            Array.Resize(ref balls, Drawn);
            return balls;
        }

        /// <summary>İlk count top çekildiğinde dolan sıra sayısı.</summary>
        public static int FullRows(int[] card, int[] drawn, int count)
        {
            int full = 0;
            for (int row = 0; row < Rows; row++)
            {
                bool all = true;
                for (int c = 0; c < 9 && all; c++)
                {
                    int number = card[row * 9 + c];
                    if (number > 0 && Array.IndexOf(drawn, number, 0, count) < 0) all = false;
                }
                if (all) full++;
            }
            return full;
        }

        public static int Prize(int rows, int bet) => (int)((long)bet * Pay[rows] / 10);
    }

    /// <summary>Uçak: katsayı büyürken istenen anda inilir. Uçak düşmeden inen o katı alır; x katına varma ihtimali 0,95 / x'tir.</summary>
    public static class CrashGame
    {
        public const float Return = .95f, Highest = 1000;
        /// <summary>Uçağın düşeceği katsayı; 1 ise kalkamadan düşer.</summary>
        public static float Point(Random random)
        {
            double u = 1 - random.NextDouble(); // (0, 1]
            return (float)Math.Min(Highest, Math.Max(1, Math.Floor(Return / u * 100) / 100));
        }
        /// <summary>Kalkıştan seconds sonraki katsayı.</summary>
        public static float At(float seconds) => (float)Math.Floor(Math.Exp(seconds * .11) * 100) / 100;
        public static float Seconds(float factor) => (float)(Math.Log(Math.Max(1, factor)) / .11);
        public static int Prize(float left, float point, int bet) => left <= point && point > 1 ? (int)Math.Min(int.MaxValue, Math.Floor((double)bet * Math.Round(left * 100) / 100)) : 0;
    }

    /// <summary>Kazı kazan: dokuz gözün altında ödüller. Aynı ödülden üç tane çıkarsa o ödül kazanılır.</summary>
    public static class ScratchCard
    {
        public static readonly int[] Prizes = { 1, 2, 5, 10, 25, 100, 500 };   // biletin katı
        public static readonly int[] Odds = { 17000, 10000, 4000, 1200, 500, 80, 11 }; // yüz binde

        /// <summary>Dokuz gözün altındaki kat. Kazanan bilette bir ödülden tam üç, kalanlardan en çok iki tane olur.</summary>
        public static int[] Ticket(Random random)
        {
            int roll = random.Next(100000), win = -1;
            for (int i = 0; i < Odds.Length && win < 0; i++) if ((roll -= Odds[i]) < 0) win = i;
            var cells = new List<int>();
            if (win >= 0) for (int i = 0; i < 3; i++) cells.Add(win);
            var left = new int[Prizes.Length];
            for (int i = 0; i < left.Length; i++) left[i] = i == win ? 0 : 2;
            while (cells.Count < 9)
            {
                int pick = random.Next(Prizes.Length);
                if (left[pick] == 0) continue;
                left[pick]--;
                cells.Add(pick);
            }
            for (int i = 8; i > 0; i--) { int j = random.Next(i + 1); (cells[i], cells[j]) = (cells[j], cells[i]); }
            return cells.ConvertAll(i => Prizes[i]).ToArray();
        }

        public static int Won(int[] ticket)
        {
            foreach (int prize in ticket) if (Array.FindAll(ticket, p => p == prize).Length >= 3) return prize;
            return 0;
        }
    }

    /// <summary>Jeton itici: atılan jeton tepsinin kenarından kaç jeton düşürür. Altın külçe on, elmas yirmi jeton sayılır.</summary>
    public static class CoinPusher
    {
        public static readonly int[] Falls = { 0, 1, 2, 3, 5, 10, 20 };
        public static readonly int[] Odds = { 5355, 2500, 1300, 500, 200, 100, 45 }; // on binde
        public static int Drop(Random random)
        {
            int roll = random.Next(10000), i = 0;
            while ((roll -= Odds[i]) >= 0) i++;
            return Falls[i];
        }
    }

    /// <summary>
    /// Büyük ikramiye kulesi: dört makine aynı ikramiyeye oynar. İkramiye salondakilerin bahsiyle büyür,
    /// bahisle orantılı ihtimalle düşer; gerisi üç makaralı sıradan bir slottur.
    /// </summary>
    public static class Jackpot
    {
        public const int Seed = 750000, Cap = 1250000, Scale = 10000000;
        /// <summary>Makaraların duracağı yer. İkramiye düştüyse üç taç yan yana gelir, düşmediyse hiç gelmez.</summary>
        public static int[] Spin(Random random, int bet, out bool hit)
        {
            var game = ReelGame.Jackpot;
            hit = random.Next(Scale) < bet;
            for (; ; )
            {
                var stops = game.Spin(random);
                if (hit) for (int i = 0; i < stops.Length; i++) stops[i] = Array.IndexOf(game.Strips[i], Reel.Tac);
                else if (Array.TrueForAll(new[] { 0, 1, 2 }, i => game.At(i, stops[i], 1) == Reel.Tac)) continue;
                return stops;
            }
        }
        /// <summary>Oyuncunun bahsinin yüzde beşi, salondakilerin dakikada birkaç bini ikramiyeye eklenir.</summary>
        public static int Grow(int pot, int bet, float minutes) => (int)Math.Min(Cap, Math.Max(Seed, pot) + bet * .05 + minutes * 900);
        /// <summary>İkramiye bu büyüklükteyken makinenin geri ödeme oranı.</summary>
        public static double ReturnRate(int pot) => ReelGame.Jackpot.ReturnRate() + (double)pot / Scale;
    }
}
