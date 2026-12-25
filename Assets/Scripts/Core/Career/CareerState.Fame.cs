using System;

namespace Okey.Core.Career
{
    // Ün, unvanlar ve zar masalarının sınırları.
    public sealed partial class CareerState
    {
        public static readonly string[] Titles = { "Çaylak", "Tanıdık", "Usta", "Kurt", "Efsane" };
        public static readonly int[] TitleFame = { 0, 100, 300, 700, 1500 };
        static readonly int[] DiceCaps = { 2000, 4000, 8000, 15000, 30000 };
        static readonly (int stake, int fame)[] StakeFame = { (50000, 14), (25000, 10), (10000, 7), (5000, 4), (2000, 2) };

        public const int WinFame = 6, StreakFame = 2, MaxStreakFame = 8, FleePenalty = 15;
        public const int DicePerDay = 6;
        public const int CellarTitle = 2; // gizli alt kat "Usta" unvanıyla açılır

        public int Fame => Data.fame;

        public int Title
        {
            get
            {
                int t = Titles.Length - 1;
                while (t > 0 && Data.fame < TitleFame[t]) t--;
                return t;
            }
        }

        public string TitleName => Titles[Title];
        /// <summary>Sıradaki unvan için gereken toplam ün; en üstteyse 0.</summary>
        public int NextTitleFame => Title == Titles.Length - 1 ? 0 : TitleFame[Title + 1];

        /// <summary>Yalnızca şansa dayanan zar oyunları. Tavla beceri ister, sınıra girmez.</summary>
        public static bool IsDice(int game) => game is RoomRules.BuyukZar or RoomRules.Barbut;
        public int DiceLeft => Math.Max(0, DiceLimit - Data.diceToday);
        public int StakeCap(int game) => IsDice(game) ? DiceCaps[Title] * (Has(Skill.DiceFriend) ? 2 : 1) : MaxStake;

        /// <summary>Bu bahsi kazanmanın getireceği ün (seri hariç).</summary>
        public static int FameFor(int stake)
        {
            foreach (var (from, fame) in StakeFame) if (stake >= from) return WinFame + fame;
            return WinFame;
        }

        public void AddFame(int amount)
        {
            Data.fame = Math.Max(0, Data.fame + amount);
            Data.topTitle = Math.Max(Data.topTitle, Title);
        }

        // Soğukkanlı günde bir yenilgiyi yok sayar.
        void BreakStreak()
        {
            if (Data.streak > 0 && Has(Skill.CoolHead) && Data.coolDay != Data.day + 1) Data.coolDay = Data.day + 1;
            else Data.streak = 0;
        }

        // Kaybetmek ünü düşürmez, yalnızca seriyi bozar. Berabere (net 0) seriyi korur.
        int CountFame(int stake, int net)
        {
            if (net < 0) BreakStreak();
            if (net <= 0) return 0;
            Data.streak++;
            Data.bestStreak = Math.Max(Data.bestStreak, Data.streak);
            int gain = TableFame(FameFor(stake) + Math.Min(MaxStreakFame, Math.Max(0, Data.streak - 2) * StreakFame));
            AddFame(gain);
            return gain;
        }
    }
}
