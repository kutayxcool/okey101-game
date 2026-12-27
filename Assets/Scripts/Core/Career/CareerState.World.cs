using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Career
{
    /// <summary>Ortak hesabın bir satırı.</summary>
    [Serializable]
    public sealed class KasaLine { public int day, minute; public string who = "", what = ""; public long amount; }

    // Ortak dünya: kurucunun kariyeri arkadaşlara açılır. Dünyaya ait olan herkes için birdir (TreeSync eşitler), cep ve kişisel
    // işler herkesin kendisinindir. Kendiliğinden yürüyen ortak işleri yalnız kurucu yürütür; onların parası ortak hesapta döner.
    public sealed partial class CareerState
    {
        /// <summary>CareerData'nın bütün oyuncularda aynı tutulan alanları.</summary>
        public static readonly string[] WorldFields =
        {
            "level", "owed", "paidWeeks", "phase", "graceDay", "finaleDay", "fame", "kasa", "kasaBook", "worldDay", "goods", "home", "estate", "rides", "venues", "live",
            "craft", "contraband", "pearl", "bikers", "buyers", "quarters", "rival", "story", "door", "stones"
        };

        const int MostKasaLines = 30;

        /// <summary>Dünya en az bir kez arkadaşlara açıldı: ortak hesap vardır.</summary>
        public bool Joined => !string.IsNullOrEmpty(Data.world);
        /// <summary>Arkadaşının dünyasında: ortak işleri kurucu yürütür.</summary>
        public bool Follows { get; private set; }
        /// <summary>Ortak dünyada, arkadaşlarla birlikte oynanıyor.</summary>
        public bool InWorld { get; private set; }

        // ---------- Açma ve katılma ----------

        /// <summary>Kurucu dünyasını açar. Dünyanın kimliğini döndürür.</summary>
        public string OpenWorld()
        {
            if (!Joined) Data.world = Guid.NewGuid().ToString("N").Substring(0, 12);
            Data.worldDay = Math.Max(Data.worldDay, Data.day);
            Data.incomeDay = Math.Max(Data.incomeDay, Data.day);
            (InTown, InWorld) = (true, true);
            Release();
            return Data.world;
        }

        /// <summary>
        /// Arkadaşın dünyasındaki yerimiz: kendi kaydımız (yoksa yenisi) ve kurucudan gelen ortak hâl. Eşitleyici, kurucuda
        /// bilinen hâlden başlar.
        /// </summary>
        public static CareerState Enter(CareerData card, string world, IEnumerable<string> ours, int day, float minute, out TreeSync sync, out int missed)
        {
            bool newcomer = card == null || card.world != world;
            if (newcomer) card = new CareerData();
            card.world = world;
            var blank = new CareerData();
            foreach (string f in WorldFields) typeof(CareerData).GetField(f).SetValue(card, typeof(CareerData).GetField(f).GetValue(blank));
            sync = new TreeSync(card, WorldFields, true);
            sync.Apply(ours);
            sync.Touched.Clear();
            sync.Rebuilt.Clear();
            var s = new CareerState(card) { InTown = true, InWorld = true, Follows = true };
            s.Release(); // yarım kalan ortaklık teklifi oyun kapanınca düşmüştür
            missed = newcomer ? 0 : Math.Max(0, day - card.day);
            if (missed > 0 && s.Running)
            {
                s.Note("Nakit");
                card.money += (long)s.DailyIncome * missed;
                s.Note("Yokken biriken harçlık");
                if (card.loan > 0) card.loanDay += missed;
            }
            card.day = card.incomeDay = day;
            card.market.day = Math.Max(card.market.day, day - 7);
            while (card.market.day < day) s.MarketDay();
            card.raidDay = -1;
            s.SetClock(minute);
            return s;
        }

        /// <summary>Kurucu dünyasını kapattı ya da biz ayrıldık.</summary>
        void LeaveWorld()
        {
            InWorld = false;
            Shouts.Clear();
            if (!Follows) foreach (var v in Venues) (v.Runs, v.Company) = (true, false);
        }

        /// <summary>Arkadaşlardan değişiklik geldi: veriden kurulan nesneler yenilenir.</summary>
        public void Synced()
        {
            Data.topTitle = Math.Max(Data.topTitle, Title);
            SyncHome();
            if (venues == null) return;
            venues.RemoveAll(v => !Data.venues.Contains(v.D));
            foreach (var d in Data.venues) if (!venues.Exists(v => v.D == d)) venues.Add(new Venue(d, this, venueLuck));
            foreach (var v in venues) v.Recount();
        }

        // ---------- Ortak hesap ----------

        bool ours;
        long oursSeen;
        /// <summary>Ortak işlerden çıkan mesajlar; koşucu öteki oyunculara da yollar.</summary>
        public readonly List<(string from, string text)> Shouts = new List<(string, string)>();

        // Ortak bir iş: önce ortak hesaptan harcar, kazandığını oraya koyar. Hesap yetmezse kurucunun cebi tamamlar.
        void Ours(Action job)
        {
            if (!Joined || ours) { job(); return; }
            Note("Nakit");
            long own = Data.money;
            Data.money = oursSeen = own + Data.kasa;
            ours = true;
            try { job(); }
            finally
            {
                Note("Ortak işler");
                ours = false;
                long left = Data.money - own;
                Data.kasa = Math.Max(0, left);
                Data.money = own + Math.Min(0, left);
                Note("Ortak hesabın eksiği");
            }
        }

        void KasaNote(string what, long change, string who = "")
        {
            if (change == 0) return;
            var book = Data.kasaBook ??= new List<KasaLine>();
            var last = book.Count > 0 ? book[0] : null;
            if (last != null && last.what == what && last.who == who && last.day == Data.day && Math.Sign(last.amount) == Math.Sign(change))
            {
                change += last.amount;
                book.RemoveAt(0);
            }
            book.Insert(0, new KasaLine { day = Data.day, minute = (int)Data.minute, who = who, what = what, amount = change });
            if (book.Count > MostKasaLines) book.RemoveAt(MostKasaLines);
        }

        /// <summary>Haftalık borç için hazır duran para: cep ve ortak hesap.</summary>
        public long Payable => Data.money + (Joined ? Data.kasa : 0);

        public bool Deposit(long amount, string who)
        {
            if (!Joined || amount <= 0 || amount > Data.money || Seated) return false;
            Note("Nakit");
            Data.money -= amount;
            Data.kasa += amount;
            Note("Ortak hesaba yatan");
            KasaNote("yatırdı", amount, who);
            return true;
        }

        public bool Withdraw(long amount, string who)
        {
            if (!Joined || amount <= 0 || amount > Data.kasa || Seated) return false;
            Note("Nakit");
            Data.kasa -= amount;
            Data.money += amount;
            Note("Ortak hesaptan çekilen");
            KasaNote("çekti", -amount, who);
            return true;
        }

        /// <summary>Haftalık borcu ortak hesaptan öder; ödenen tutarı döndürür.</summary>
        public int PayFromKasa(string who)
        {
            if (!Joined || Phase != CareerPhase.Playing) return 0;
            int paid = (int)Math.Max(0, Math.Min(Data.kasa, Data.owed));
            Data.kasa -= paid;
            Data.owed -= paid;
            KasaNote("haftalık borcu ödedi", -paid, who);
            return paid;
        }

        // ---------- Sabah ----------

        MorningReport lastDawn;

        void Income(int day)
        {
            if (Data.incomeDay >= day) return;
            Data.incomeDay = day;
            Note("Nakit");
            Data.money += DailyIncome;
            Note("Günlük para");
        }

        /// <summary>Dünyanın sabahı: mekânlar, satıcılar, işyerleri, rakipler ve haftalık borç. Günde bir kez, yalnız kurucuda.</summary>
        public void WorldMorning(int day)
        {
            if (Follows || !Joined || !Running || Data.worldDay >= day) return;
            Data.worldDay = day;
            Income(day); // borç sorulunca bugünün harçlığı da sayılır
            int was = Data.day;
            float minute = Data.minute;
            Ours(() =>
            {
                Data.day = day - 1;
                CloseVenues(day - 1);
                SellersNight();
                (Data.day, Data.minute) = (day, WakeMinute);
                VenueMorning();
                PlanKnock();
                RivalMorning();
                RidesMorning();
                EstateMorning();
                WorksMorning();
                GardenMorning();
                QuarterMorning();
                PearlMorning();
                BikersMorning();
                int fame = DailyFame;
                AddFame(fame);
                lastDawn = DebtDue ? CollectDebt(fame) : new MorningReport(DailyIncome, false, 0, 0, Phase, null, fame);
                if (lastDawn.DebtDay)
                    Shout("Alacaklı", Phase == CareerPhase.Lost ? $"Bu haftanın borcu ödenemedi, {lastDawn.Missing:N0} eksik kaldı."
                        : $"Haftalık borç alındı: {lastDawn.Paid:N0}." + (lastDawn.Seized.Count + lastDawn.Taken.Count > 0 ? " Para yetmediği için evden ve dükkândan eşya gitti." : ""));
            });
            (Data.day, Data.minute) = (was, minute);
        }

        void Shout(string from, string text) { if (InWorld) Shouts.Add((from, text)); }

        // Kişisel sabah: ortak işler WorldMorning'de görülmüştür.
        MorningReport OwnMorning(bool slept)
        {
            WorldMorning(Data.day + 1);
            if (InCell) slept = false;
            Data.place = (int)HomePlace;
            Data.day++;
            Data.minute = slept && !InWorld && (Living != HomeKind.Flat || Owns(CareerGoods.Bed)) ? RestedMinute : WakeMinute;
            Income(Data.day);
            while (Data.market.day < Data.day) MarketDay();
            if (!slept) Do(Deed.AllNighters);
            TitleMorning();
            OpenMorning();
            NeedsMorning();
            PoliceMorning();
            Data.faced = null;
            Data.diceToday = Data.casinoToday = 0;
            AtCasino = false;
            var d = Follows ? new MorningReport(DailyIncome, false, 0, 0, Phase, null, DailyFame) : lastDawn;
            int lender = Running ? CollectLoan() : -1;
            PhoneMorning();
            return new MorningReport(DailyIncome, d.DebtDay, d.Paid, d.Missing, Phase, d.Seized, d.Fame, lender, d.Taken);
        }
    }
}
