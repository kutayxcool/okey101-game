using System;

namespace Okey.Core.Career
{
    // Kahvehanenin altındaki gizli kumar katı. Akşam sekizde açılır; krupiyesi olan masalar döner, her gece polisin
    // ilgisi biraz artar. Baskında masalar zamanında okey masasına çevrilirse hiçbir şey bulunmaz.
    public sealed partial class Venue
    {
        public const int DenGrow = 2, DenOpen = 20 * 60, MaxDenTables = 6, DenSealDays = 2;
        public static readonly string[] DenTiers = { "Küçük bahis", "Orta bahis", "Büyük bahis" };
        public static readonly int[] DenStakes = { 5, 14, 36 };                 // oyuncu başına dakikalık beklenen gelir
        public static readonly int[] DenFines = { 40000, 90000, 200000 };
        static readonly float[] heatRates = { .020f, .045f, .090f };

        const int RaidNone = 0, RaidPlanned = 1, RaidWarned = 2, RaidInside = 3, RaidDone = 4;

        public bool HasDen => D.kind == (int)VenueKind.Kahvehane && Grown(DenGrow);
        public int DenTables { get { int n = 0; foreach (var i in D.decor.items) if (DecorShop.IsGamble(i.id)) n++; return n; } }
        /// <summary>Krupiyesi olan masalar: bir krupiye iki masaya bakar.</summary>
        public int DenServed => Math.Min(DenTables, 2 * Hands(StaffJob.Dealer));
        public bool DenShut => D.denSealed >= S.Data.day;
        public bool DenHours => Minute >= DenOpen && Minute < CloseAt;
        /// <summary>Aşağıda oyun dönüyor.</summary>
        public bool DenRuns => HasDen && D.denOn && DenHours && !DenShut && D.open && !D.denHidden && D.raidStep != RaidInside && DenServed > 0;
        public bool RaidComing => D.raidStep == RaidWarned;
        public bool Raided => D.raidStep == RaidInside;
        /// <summary>Polisin kapıdan girmesine kalan dakika.</summary>
        public float RaidIn => D.raidAt - D.clock;

        public int DenGuests => DenRuns ? (int)Math.Round(DenServed * 4 * DenCrowd) : 0;

        float DenCrowd
        {
            get
            {
                float h = Minute / 60, curve = h < 22 ? .5f + .2f * (h - 20) : h < 25 ? .9f + .05f * (h - 22) : .85f;
                return Math.Min(1, .5f + D.rating / 250 + S.Title * .06f) * curve;
            }
        }

        /// <summary>Bu gece baskın olma olasılığı, yüzde.</summary>
        public int RaidChance => (int)Math.Max(0, Math.Min(70, (D.heat - 10) * .85f));

        /// <summary>Gizli katı çalıştırır ya da kapatır.</summary>
        public bool SwitchDen(bool on, out string reason)
        {
            reason = !on ? null : !HasDen ? "Gizli kat senin değil." : DenShut ? $"Polis aşağıyı mühürledi. {D.denSealed - S.Data.day + 1} gün sonra açılır."
                : DenTables == 0 ? "Önce aşağıya bir kumar masası koy." : !HasJob(StaffJob.Dealer) ? "Masaları çevirecek krupiye lazım." : null;
            if (reason != null) return false;
            D.denOn = on;
            return true;
        }

        public void SetDenTier(int tier) => D.denTier = Math.Max(0, Math.Min(DenStakes.Length - 1, tier));

        /// <summary>Masaları okey masasına çevirir ya da geri döndürür.</summary>
        public bool HideDen(bool hide)
        {
            if (!HasDen || D.raidStep == RaidInside || D.denHidden == hide) return false;
            D.denHidden = hide;
            return true;
        }

        float denTick;
        void DenStep(float dt)
        {
            if (!HasDen) return;
            if (DenRuns)
            {
                D.heat = Math.Min(100, D.heat + heatRates[D.denTier] * DenServed / 3f * (HasJob(StaffJob.Lookout) ? .7f : 1) * dt);
                if (D.raidStep == RaidNone)
                {
                    bool raid = luck.Next(100) < RaidChance;
                    D.raidStep = raid ? RaidPlanned : RaidDone;
                    if (raid) PlanRaid(40 + luck.Next(200));
                }
                denTick += dt;
                if (denTick >= 1)
                {
                    denTick -= 1;
                    int stake = DenStakes[D.denTier];
                    long win = (long)(DenGuests * stake * (.4 + luck.NextDouble() * 1.2));
                    // Arada bir biri masayı dağıtır.
                    if (luck.Next(1000) < 12) win -= stake * 400;
                    Bank(win);
                }
            }
            switch (D.raidStep)
            {
                case RaidPlanned:
                    if (D.clock < D.raidAt - Warning) return;
                    if (!D.denOn || !D.open) { D.raidStep = RaidDone; return; }
                    D.raidStep = RaidWarned;
                    string who = null;
                    foreach (var w in crew) if (w.Job == StaffJob.Lookout) who = w.Data.name;
                    Tell(VenueNews.Den, null, 1, who == null ? "Kapıda siren var! Masaları gizle!" : $"{who}: Polis meydanda, buraya geliyor. Masaları gizle!");
                    if (!Present)
                    {
                        S.Receive(Name, who == null ? "Polis kapıda!" : $"{who}: Polis geliyor, aşağıyı toplayın.");
                        if (luck.Next(100) < AutoHide) D.denHidden = true;
                    }
                    return;
                case RaidWarned:
                    if (D.clock < D.raidAt) return;
                    D.raidStep = RaidInside;
                    raidEnd = D.clock + 6;
                    Tell(VenueNews.Den, null, 2, "Polis aşağı indi.");
                    return;
                case RaidInside:
                    if (D.clock >= raidEnd) RaidOver();
                    return;
            }
        }
        float raidEnd;

        /// <summary>Bu gece verilen dakika sonra baskın olur (denemelerde de çağrılır).</summary>
        public void PlanRaid(float after)
        {
            D.raidStep = RaidPlanned;
            D.raidAt = Math.Min(D.clock + after, S.Data.day * 1440f + CloseAt - 15);
        }

        // Gözcü on dakikadan uzun süre kazandırır; yoksa siren kapıda duyulur.
        float Warning { get { foreach (var w in crew) if (w.Job == StaffJob.Lookout) return 10 + w.Data.speed; return 5; } }

        /// <summary>Oyuncu yokken aşağıdakilerin masaları zamanında çevirme olasılığı, yüzde.</summary>
        public int AutoHide
        {
            get
            {
                int n = 10;
                foreach (var w in crew) if (w.Job == StaffJob.Lookout) n = Math.Max(n, 40 + w.Data.speed * 9);
                return Math.Min(95, n + (HasJob(StaffJob.Manager) ? 12 : 0));
            }
        }

        void Bank(long win)
        {
            D.today.den += win;
            if (D.till + win >= 0) { D.till += win; return; }
            long rest = win + D.till;
            D.till = 0;
            S.Note("Nakit");
            Book(-Math.Min(S.Data.money, -rest));
            S.Data.money = Math.Max(0, S.Data.money + rest);
            S.Note("Gizli kat");
        }

        void RaidOver()
        {
            D.raidStep = RaidDone;
            string text;
            if (D.denHidden || !D.denOn)
            {
                D.heat = Math.Max(0, D.heat - 35);
                D.denHidden = false;
                S.AddFame(6);
                text = "Polis okey oynayan amcalardan başka bir şey bulamadı. (+6 ün)";
            }
            else
            {
                Fine(DenFines[D.denTier], "Kumar cezası");
                D.denSealed = S.Data.day + DenSealDays;
                D.denOn = false;
                D.heat = 10;
                D.rating = Math.Max(0, D.rating - 6);
                S.AddFame(-8);
                text = $"Polis masaları bastı. Ceza {DenFines[D.denTier]:N0}, aşağısı {DenSealDays + 1} gün mühürlü.";
            }
            Tell(VenueNews.Den, null, 3, text);
            D.today.notes.Add(text);
            if (!Present) S.Receive(Name, text);
        }

        void DenMorning()
        {
            // Gece yarım kalan baskın sabaha kalmaz.
            if (D.raidStep is RaidWarned or RaidInside) RaidOver();
            D.heat = Math.Max(0, D.heat - (D.today.den != 0 ? 14 : 30));
            D.raidStep = RaidNone;
            D.denHidden = false;
        }
    }
}
