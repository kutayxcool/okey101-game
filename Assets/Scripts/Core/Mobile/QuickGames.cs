using System;

namespace Okey.Core.Mobile
{
    /// <summary>Hızlı mobil oyunların ortak sayıları. Çarpanlar yüzde bir cinsindendir (250 = 2,50 kat), oyunlar %96,5 geri öder.</summary>
    public static class Quick
    {
        public const double Return = SlotGame.Return;
        public const int TopFactor = 500000;               // en çok 5.000 kat
        /// <summary>Kazanma olasılığı verilen bahsin çarpanı; aşağı yuvarlanır.</summary>
        public static int Fair(double chance) => chance <= 0 ? TopFactor : (int)Math.Min(TopFactor, Math.Floor(Return / chance * 100 + 1e-7));
        /// <summary>Yüzde bir katın sent olarak karşılığı: 1 dolarlık bahiste 20 = 20 sent.</summary>
        public static long Prize(int factor, long bet) => bet * factor;
    }

    /// <summary>
    /// Adım adım büyüyen oyunların ortağı: her doğru adım çarpanı yükseltir, istenen an çekilinir, yanlış adım bahsi götürür.
    /// Bütün tuzaklar tur başında yerleşir, sonradan değişmez.
    /// </summary>
    public abstract class StepGame
    {
        public int Step { get; protected set; }
        public bool Lost { get; protected set; }
        public bool Cashed { get; private set; }
        public bool Over => Lost || Cashed;
        public abstract int Steps { get; }
        /// <summary>Verilen adım sayısına ulaşma olasılığı.</summary>
        protected abstract double Reach(int step);
        public int FactorAt(int step) => step <= 0 ? 0 : Quick.Fair(Reach(step));
        public int Factor => Lost ? 0 : FactorAt(Step);
        public int Next => Step < Steps ? FactorAt(Step + 1) : Factor;
        public bool CanCash => !Over && Step > 0;

        /// <summary>Çekilir; çarpanı döndürür.</summary>
        public int Cash() { if (!CanCash) return 0; Cashed = true; return Factor; }

        /// <summary>Doğru adım. Son adımda ya da tavanda kendiliğinden çekilinir.</summary>
        protected void Good() { Step++; if (Step == Steps || Factor >= Quick.TopFactor) Cashed = true; }
    }

    /// <summary>Mayın tarlası: 25 kutuda seçilen sayıda mayın; her elmas çarpanı büyütür.</summary>
    public sealed class MinesGame : StepGame
    {
        public const int Cells = 25;
        public readonly int Mines;
        public readonly bool[] Mine = new bool[Cells], Opened = new bool[Cells];

        public MinesGame(int mines, Luck luck)
        {
            Mines = Math.Max(1, Math.Min(Cells - 1, mines));
            var order = new int[Cells];
            for (int i = 0; i < Cells; i++) order[i] = i;
            luck.Shuffle(order);
            for (int i = 0; i < Mines; i++) Mine[order[i]] = true;
        }

        public override int Steps => Cells - Mines;
        protected override double Reach(int step)
        {
            double p = 1;
            for (int i = 0; i < step; i++) p *= (double)(Cells - Mines - i) / (Cells - i);
            return p;
        }

        /// <summary>Kutuyu açar; mayınsa oyun biter.</summary>
        public bool Open(int cell)
        {
            if (Over || Opened[cell]) return false;
            Opened[cell] = true;
            if (Mine[cell]) { Lost = true; return false; }
            Good();
            return true;
        }
    }

    /// <summary>Yol geçen tavuk: her şeritte aynı olasılıkla araba gelir.</summary>
    public sealed class ChickenGame : StepGame
    {
        public static readonly string[] Names = { "Kolay", "Orta", "Zor", "Çılgın" };
        static readonly int[] lanes = { 24, 22, 20, 15 };
        public static readonly double[] Safe = { .96, .88, .8, .6 };
        public readonly int Level, Crash;                  // Crash: arabanın geldiği şerit (hiç gelmezse şerit sayısı)

        public ChickenGame(int level, Luck luck)
        {
            Level = level;
            while (Crash < lanes[level] && luck.Chance(Safe[level])) Crash++;
        }

        public override int Steps => lanes[Level];
        protected override double Reach(int step) => Math.Pow(Safe[Level], step);
        public bool Go()
        {
            if (Over) return false;
            if (Step == Crash) { Lost = true; return false; }
            Good();
            return true;
        }
    }

    /// <summary>Kule: her katta kapılardan biri ya da birkaçı güvenlidir.</summary>
    public sealed class TowerGame : StepGame
    {
        public const int Floors = 9;
        public static readonly string[] Names = { "Kolay", "Orta", "Zor", "Usta" };
        public static readonly int[] Doors = { 4, 3, 2, 3 }, Sound = { 3, 2, 1, 1 };
        public readonly int Level;
        public readonly bool[][] Safe = new bool[Floors][];
        public readonly int[] Picked = new int[Floors];

        public TowerGame(int level, Luck luck)
        {
            Level = level;
            for (int f = 0; f < Floors; f++)
            {
                Safe[f] = new bool[Doors[level]];
                for (int i = 0; i < Sound[level]; i++) Safe[f][i] = true;
                luck.Shuffle(Safe[f]);
                Picked[f] = -1;
            }
        }

        public override int Steps => Floors;
        protected override double Reach(int step) => Math.Pow((double)Sound[Level] / Doors[Level], step);
        public bool Open(int door)
        {
            if (Over) return false;
            Picked[Step] = door;
            if (!Safe[Step][door]) { Lost = true; return false; }
            Good();
            return true;
        }
    }

    /// <summary>Penaltı: altı köşeden birine vurulur, kaleci zorluğa göre iki ya da üç köşeyi kapatır. Beş gol turu bitirir.</summary>
    public sealed class PenaltyGame : StepGame
    {
        public const int Corners = 6, Shots = 5;
        public static readonly string[] Names = { "Amatör", "Profesyonel", "Efsane" };
        static readonly int[] covers = { 2, 3, 4 };
        readonly Luck luck;
        public readonly int Level;
        public bool[] Covered { get; private set; } = new bool[Corners];

        public PenaltyGame(int level, Luck luck) { Level = level; this.luck = luck; }

        public override int Steps => Shots;
        protected override double Reach(int step) => Math.Pow((double)(Corners - covers[Level]) / Corners, step);
        public bool Shoot(int corner)
        {
            if (Over) return false;
            Covered = new bool[Corners];
            for (int i = 0; i < covers[Level]; i++) Covered[i] = true;
            luck.Shuffle(Covered);
            if (Covered[corner]) { Lost = true; return false; }
            Good();
            return true;
        }
    }

    /// <summary>Yüksek mi alçak mı: sıradaki kart açık karttan yüksek ya da eşit, alçak ya da eşit mi? Uçlarda eşitlik kaybettirir.</summary>
    public sealed class HiLoGame : StepGame
    {
        public const int Ranks = 13, FreeSkips = 3;
        readonly Luck luck;
        double reach = 1;
        public int Card { get; private set; }              // 0-51, Casino.Cards düzeni
        public int Skips { get; private set; } = FreeSkips;

        public HiLoGame(Luck luck) { this.luck = luck; Card = luck.Next(52); }

        static int Rank(int card) => card % 13 + 1;
        public double Chance(bool high)
        {
            int r = Rank(Card);
            return (high ? r == 1 ? 12 : 14 - r : r == 13 ? 12 : r) / (double)Ranks;
        }

        public override int Steps => 60;
        protected override double Reach(int step) => step <= Step ? reach : reach * Math.Max(Chance(true), Chance(false));
        /// <summary>Bu seçim tutarsa çarpanın alacağı değer.</summary>
        public int After(bool high) => Quick.Fair(reach * Chance(high));

        public bool Guess(bool high)
        {
            if (Over) return false;
            double p = Chance(high);
            int old = Rank(Card);
            Card = luck.Next(52);
            int now = Rank(Card);
            if (high ? old == 1 ? now == 1 : now < old : old == 13 ? now == 13 : now > old) { Lost = true; return false; }
            reach *= p;
            Good();
            return true;
        }

        public bool Skip()
        {
            if (Over || Skips == 0) return false;
            Skips--;
            Card = luck.Next(52);
            return true;
        }
    }

    /// <summary>Uçak: çarpan büyürken inilmesi gerekir. Patlama noktası kalkıştan önce bellidir.</summary>
    public static class PlaneGame
    {
        public static int Point(Luck luck) => (int)Math.Max(100, Math.Min(Quick.TopFactor, Math.Floor(Quick.Return / (1 - luck.Unit()) * 100)));
        public static int At(float seconds) => (int)Math.Min(Quick.TopFactor, Math.Floor(Math.Exp(seconds * .11) * 100));
        public static float Seconds(int factor) => (float)(Math.Log(Math.Max(100, factor) / 100.0) / .11);
        /// <summary>left: çekildiği çarpan (0: çekilmedi).</summary>
        public static long Prize(int left, int point, long bet) => left >= 101 && left <= point ? Quick.Prize(left, bet) : 0;
    }

    /// <summary>Zar: 0,00 ile 99,99 arası bir sayı atılır; seçilen sınırın altı ya da üstü kazanır.</summary>
    public static class DiceGame
    {
        public const int MinChance = 2, MaxChance = 95;
        public static int Factor(int chance) => Quick.Fair(chance / 100.0);
        public static int Roll(Luck luck) => luck.Next(10000);
        public static bool Wins(int roll, int chance, bool under) => under ? roll < chance * 100 : roll >= 10000 - chance * 100;
    }

    /// <summary>Plinko: 8, 12 ya da 16 sıra çivi, üç risk. Top her çivide yarı yarıya sağa ya da sola gider.</summary>
    public static class PlinkoGame
    {
        public static readonly int[] RowChoices = { 8, 12, 16 };
        public static readonly string[] Names = { "Sakin", "Orta", "Cesur" };
        // Kenardan ortaya göz çarpanları; tablo bakışıktır.
        static readonly int[][][] half =
        {
            new[] { new[] { 540, 200, 110, 90, 60 }, new[] { 1250, 300, 140, 60, 40 }, new[] { 2850, 400, 140, 30, 20 } },
            new[] { new[] { 980, 350, 160, 150, 110, 90, 50 }, new[] { 3200, 1100, 400, 190, 120, 50, 30 }, new[] { 16500, 2400, 810, 200, 60, 20, 20 } },
            new[] { new[] { 1600, 900, 250, 140, 130, 130, 110, 90, 50 }, new[] { 10800, 4000, 1000, 480, 330, 140, 90, 50, 30 },
                new[] { 97000, 12800, 2500, 860, 400, 190, 20, 20, 20 } }
        };
        public static int FactorAt(int size, int risk, int bin) => half[size][risk][Math.Min(bin, RowChoices[size] - bin)];
        public static bool[] Drop(int size, Luck luck)
        {
            var path = new bool[RowChoices[size]];
            for (int i = 0; i < path.Length; i++) path[i] = luck.Next(2) == 1;
            return path;
        }
        public static int Bin(bool[] path) { int n = 0; foreach (bool right in path) if (right) n++; return n; }
    }

    /// <summary>Kazı kazan: dokuz kutuda aynı ödülden üç tane çıkarsa o ödül kazanılır.</summary>
    public static class ScratchGame
    {
        public static readonly int[] Prizes = { 1, 2, 5, 10, 25, 100, 1000 };
        static readonly int[] odds = { 15500, 10000, 4000, 1200, 480, 70, 10 }; // yüz binde

        /// <summary>Dokuz kutunun ödül sırası. Kazanan biletlerde bir ödül üç kez, kaybedenlerde hiçbiri üç kez geçmez.</summary>
        public static int[] Ticket(Luck luck)
        {
            int roll = luck.Next(100000), prize = 0;
            while (prize < odds.Length && (roll -= odds[prize]) >= 0) prize++;
            var left = new int[Prizes.Length];
            for (int i = 0; i < left.Length; i++) left[i] = 2;
            var t = new int[9];
            int at = 0;
            if (prize < Prizes.Length) { for (; at < 3; at++) t[at] = prize; left[prize] = 0; }
            for (; at < 9; at++)
            {
                int pick;
                do pick = luck.Next(Prizes.Length); while (left[pick] == 0);
                left[pick]--;
                t[at] = pick;
            }
            luck.Shuffle(t);
            return t;
        }

        /// <summary>Biletin ödül sırası, kazanmadıysa -1.</summary>
        public static int Won(int[] ticket)
        {
            var n = new int[Prizes.Length];
            foreach (int p in ticket) if (++n[p] == 3) return p;
            return -1;
        }
        public static int Factor(int[] ticket) { int w = Won(ticket); return w < 0 ? 0 : Prizes[w] * 100; }
    }

    /// <summary>
    /// Çarkıfelek: 54 dilim. Her turda bir dilim türü güçlenebilir (2-10 kat). Hediye diliminde üç kutudan biri açılır.
    /// Güçlenme olasılıkları her bahsin geri ödemesini aynı orana getirir.
    /// </summary>
    public static class WheelGame
    {
        public const int Slots = 54, Kinds = 7, Gift = 6;
        public static readonly int[] Returns = { 2, 3, 6, 11, 21, 41 };       // bahis dahil geri dönen kat
        public static readonly int[] Counts = { 22, 15, 7, 4, 2, 1, 3 };
        static readonly int[] boosts = { 2, 3, 5, 10 };
        static readonly Odds boostOdds = new Odds(60, 25, 12, 3);
        const double BoostGain = 1.85;                                        // güçlenmenin ortalama fazladan katı
        static readonly int[] gifts = { 10, 12, 15, 20, 25, 50, 100 };
        static readonly Odds giftOdds = new Odds(27, 24, 20, 14, 9, 4.5, 1.5);
        public static readonly int[] Ring = Build();

        // Aynı türler çarkta eşit aralıklarla dağılır.
        static int[] Build()
        {
            var ring = new int[Slots];
            var debt = new double[Kinds];
            for (int i = 0; i < Slots; i++)
            {
                int best = 0;
                for (int k = 0; k < Kinds; k++) { debt[k] += Counts[k] / (double)Slots; if (debt[k] > debt[best]) best = k; }
                ring[i] = best;
                debt[best]--;
            }
            return ring;
        }

        public sealed class Turn
        {
            public int Slot, Boosted = -1, Boost = 1;
            public int[] Gifts;                            // hediye diliminde üç kutu; ilki açılandır
            public int Kind => Ring[Slot];
        }

        public static Turn Spin(Luck luck)
        {
            var t = new Turn { Slot = luck.Next(Slots) };
            double u = luck.Unit();
            for (int k = 0; k < Gift; k++)
            {
                double raw = Returns[k] * Counts[k] / (double)Slots;
                if ((u -= (Quick.Return / raw - 1) / BoostGain) >= 0) continue;
                t.Boosted = k;
                t.Boost = boosts[boostOdds.Pick(luck)];
                break;
            }
            if (t.Kind == Gift) t.Gifts = new[] { gifts[giftOdds.Pick(luck)], gifts[giftOdds.Pick(luck)], gifts[giftOdds.Pick(luck)] };
            return t;
        }

        /// <summary>Türlere konan bahislerin geri dönüşü, sent olarak.</summary>
        public static long Prize(Turn t, long[] bets)
        {
            long bet = bets[t.Kind] * 100;
            return t.Kind == Gift ? bet * t.Gifts[0] : bet * Returns[t.Kind] * (t.Boosted == t.Kind ? t.Boost : 1);
        }
    }
}
