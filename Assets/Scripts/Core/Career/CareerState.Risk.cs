using System;
using Okey.Core.Casino;

namespace Okey.Core.Career
{
    // Risk - Rich: içeride yalnızca fiş geçer. Fiş veznede bozulur; çıkarken kalan fiş kendiliğinden nakde döner.
    public sealed partial class CareerState
    {
        public const int SuitRent = 2000;                       // kapıdaki vestiyerden bir gecelik takım
        public const long TreatAt = 25000, InviteAt = 60000;     // bir gecede bu kadar kâra ikram ve VIP daveti
        public const int TreatFame = 3, InviteFame = 10;

        public bool InRisk => Place == CareerPlace.RiskRich;
        public long Chips => Data.chips;

        /// <summary>Kumar için harcanabilen para: Risk - Rich'te fiş, başka yerde nakit.</summary>
        public long Purse
        {
            get => Beans ? beans : InRisk ? Data.chips : Data.money;
            private set { if (Beans) beans = value; else if (InRisk) Data.chips = value; else Data.money = value; }
        }

        // ---------- Kapı ----------

        public bool SuitRented => Data.suitNight == Data.day + 1;
        public bool WearsSuit => Owns(CareerGoods.Suit) || SuitRented;

        public bool RentSuit()
        {
            if (!Running || WearsSuit || Data.money < SuitRent) return false;
            Data.money -= SuitRent;
            Note("Takım kirası");
            Data.suitNight = Data.day + 1;
            return true;
        }

        // ---------- Vezne ----------

        public int BuyChips(long amount)
        {
            int n = (int)Math.Max(0, Math.Min(Math.Min(amount, int.MaxValue / 2), Data.money));
            if (!Running || !InRisk) return 0;
            Note("Nakit");
            Data.money -= n;
            Data.chips += n;
            Note("Fiş alımı");
            return n;
        }

        public long CashChips(long amount)
        {
            long n = Math.Max(0, Math.Min(amount, Data.chips));
            Note("Nakit");
            Data.chips -= n;
            Data.money += n;
            Note("Fiş bozumu");
            return n;
        }

        // ---------- Gecenin hesabı ----------

        /// <summary>Bu gece Risk - Rich'te makinelerden ve masalardan net kazanılan.</summary>
        public long RiskNight => Data.riskNight;
        void CountNight(long net) { if (InRisk) Data.riskNight += net; }

        /// <summary>Kazancı eşiği aşan oyuncuya bir kez içki ve meze, sonra VIP daveti gelir. 0: yok, 1: ikram, 2: davet.</summary>
        public int NextTreat()
        {
            if (!InRisk) return 0;
            if (Data.treats < 1 && Data.riskNight >= TreatAt)
            {
                Data.treats = 1;
                AddFame(TreatFame);
                return 1;
            }
            if (!Data.vip && Data.riskNight >= InviteAt)
            {
                Data.vip = true;
                AddFame(InviteFame);
                return 2;
            }
            return 0;
        }

        /// <summary>VIP oda davetle açılır; Efsane'den davet istenmez.</summary>
        public bool CanEnterVip => Data.vip || Title == Titles.Length - 1;

        // ---------- Büyük ikramiye ----------

        internal float Clock24 => Data.day * 1440f + Data.minute;

        /// <summary>Kulede yazan ikramiye. Salon açıkken konukların bahsiyle kendiliğinden büyür.</summary>
        public int JackpotNow => Jackpot.Grow(Data.jackpot, 0, Math.Max(0, Math.Min(540, Clock24 - Data.jackpotAt)));

        /// <summary>Oyuncunun bahsini ikramiyeye ekler; düştüyse ikramiyeyi verir ve baştan başlatır.</summary>
        public int PlayJackpot(int bet, bool hit)
        {
            int pot = Jackpot.Grow(JackpotNow, bet, 0);
            Data.jackpot = hit ? Jackpot.Seed : pot;
            Data.jackpotAt = Clock24;
            if (hit) Do(Deed.Jackpots);
            return hit ? pot : 0;
        }

        // ---------- Krupiyeli kart masaları (bakara, üç kart poker, kart savaşı) ----------

        public static readonly int[] TableBets = { 250, 500, 1000, 2500, 5000, 10000, 25000, 50000 };
        long standStart;
        int standPeak;
        bool standing;

        public void SitAtTable()
        {
            standing = true;
            standStart = Purse;
            standPeak = 0;
        }

        /// <summary>Oturum biter: kârlı kalkan, masalarla ortak günlük sınır içinde ün kazanır.</summary>
        public int LeaveTable(out long net)
        {
            net = standing ? Purse - standStart : 0;
            bool played = standing && standPeak > 0;
            standing = false;
            if (!played) return 0;
            Data.games++;
            if (net > 0) { Data.wins++; BigTable(net, standPeak); }
            else BreakStreak();
            if (net <= 0 || Data.casinoToday >= PaidSessions) return 0;
            Data.casinoToday++;
            return CountFame((int)Math.Min(standPeak, net), 1);
        }

        void EndRiskNight()
        {
            CashChips(Data.chips);
            Data.riskNight = 0;
            Data.treats = 0;
            standing = false;
        }
    }
}
