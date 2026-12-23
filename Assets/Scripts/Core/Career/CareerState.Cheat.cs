using System;

namespace Okey.Core.Career
{
    // Hile: cebe para ve hesaba ün ekler. Denemek ve gezmek içindir; o kariyerin puanı en iyi puana yazılmaz.
    public sealed partial class CareerState
    {
        public const long MostMoney = 1000000000;
        public const int MostFame = 100000;

        public void Cheat(long money, int fame)
        {
            if (!Running || money < 0 || fame < 0 || money == 0 && fame == 0) return;
            Data.cheated = true;
            Note("Nakit");
            Data.money = Math.Max(Data.money, Math.Min(MostMoney, Data.money + money));
            Note("Hile");
            AddFame(Math.Max(0, Math.Min(fame, MostFame - Data.fame)));
        }

        void RecordScore() { if (!Data.cheated) Data.bestScore = Math.Max(Data.bestScore, Score); }
    }
}
