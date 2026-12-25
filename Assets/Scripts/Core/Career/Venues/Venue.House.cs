using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Kendi kumarhanemiz. Müşteri burada sipariş vermez, oynar: masada ya da makinede geçen her dakika kasaya bahsin
    // payı kadar para bırakır. Pay artarsa dakikalık kazanç artar ama cimrilik duyulur, salon boşalır. Kasa hiçbir gün
    // eksiye düşmez, fatura ödenmedi diye kapı mühürlenmez. Gecenin olayları Venue.HouseNights.cs içindedir.
    public sealed partial class Venue
    {
        public const int VipGrow = 0, GalleryGrow = 1, StageGrow = 2;
        public const int EdgeMin = 5, EdgeMax = 150, SlotEdgeMin = 20, SlotEdgeMax = 250, LegalEdge = 80, LegalSlotEdge = 150;
        public const int LicencePrice = 150000, LicenceDays = 14, RepairPrice = 4000;
        public static readonly string[] HouseTiers = { "Halk masaları", "Orta bahis", "Yüksek bahis", "Kraliyet masaları" };
        public static readonly int[] TierRating = { 0, 30, 50, 68 };           // masaya güvenilmesi için gereken puan
        static readonly int[] tierHandle = { 110, 225, 420, 800 };             // oyuncu başına dakikada dönen bahis
        static readonly float[] tierCrowd = { 1, .88f, .68f, .46f };
        static readonly float[] tierSlots = { 1, 1.3f, 1.6f, 1.9f };
        public static readonly string[] CompNames = { "İkram yok", "Çay ve kahve", "Kokteyl ve kanepe" };
        static readonly float[] compCost = { 0, .5f, 1.6f }, compDraw = { .84f, 1, 1.16f };
        const float SlotHandle = 105, HouseCrowd = 74;
        static readonly int[] seatOrder = { 1, 2, 0, 3 };                       // masalar ortadan dolar

        public bool IsHouse => D.kind == (int)VenueKind.Kumarhane;
        public HouseData H => D.house;

        // ---------- Masalar ve makineler ----------

        int Count(Func<int, bool> which) { int n = 0; foreach (var i in D.decor.items) if (which(i.id)) n++; return n; }
        public int GameTables => Count(DecorShop.IsGamble);
        public int Machines => Count(DecorShop.IsMachine);
        public int WorkingMachines => Math.Max(0, Machines - H.broken);
        public int MaxGameTables => 10 + (Grown(VipGrow) ? 4 : 0) + (Grown(GalleryGrow) ? 6 : 0);
        public int MaxMachines => 24 + (Grown(GalleryGrow) ? 12 : 0);
        /// <summary>Krupiyesi olan masalar: bir krupiye iki masaya bakar; oyuncu krupiyeyse bir masa daha döner.</summary>
        public int ServedTables => Math.Min(GameTables, 2 * Hands(StaffJob.Dealer) + (Dealing ? 1 : 0));

        /// <summary>Oturma sırası: krupiyeli masalara önce ikişer, sonra dörder kişi.</summary>
        public List<(DecorItem table, int seat)> HouseSeats()
        {
            var served = new List<DecorItem>();
            foreach (var i in D.decor.items) if (DecorShop.IsGamble(i.id) && served.Count < ServedTables) served.Add(i);
            var list = new List<(DecorItem, int)>();
            for (int k = 0; k < 4; k += 2)
                foreach (var t in served) { list.Add((t, seatOrder[k])); list.Add((t, seatOrder[k + 1])); }
            return list;
        }

        public int TableSeats => ServedTables * 4;
        public int TablePlayers => !HouseRuns ? 0 : (int)Math.Min(TableSeats, H.guests * (WorkingMachines == 0 ? .92f : .60f) + .5f);
        public int SlotPlayers => !HouseRuns ? 0 : (int)Math.Min(WorkingMachines, H.guests * (ServedTables == 0 ? .92f : .32f) + .5f);
        public int Guests => HouseRuns ? (int)Math.Round(H.guests) : 0;
        public bool HouseRuns => IsHouse && D.open && Hours;

        // ---------- Oranlar ----------

        public void SetEdge(int perMille) => H.edge = Math.Max(EdgeMin, Math.Min(EdgeMax, perMille));
        public void SetSlotEdge(int perMille) => H.slotEdge = Math.Max(SlotEdgeMin, Math.Min(SlotEdgeMax, perMille));
        public bool SetTier(int tier, out string reason)
        {
            tier = Math.Max(0, Math.Min(HouseTiers.Length - 1, tier));
            reason = D.rating < TierRating[tier] ? $"Bu masalara oturacak müşteri için {TierRating[tier] / 20f:0.0} puan gerekir." : null;
            if (reason == null) H.tier = tier;
            return reason == null;
        }
        public bool SetComps(int level, out string reason)
        {
            level = Math.Max(0, Math.Min(CompNames.Length - 1, level));
            reason = level == 2 && !HasGear(VenueGear.Cocktails) ? "Kokteyl için önce barı kur." : null;
            if (reason == null) H.comps = level;
            return reason == null;
        }

        /// <summary>Bu oranlarla namın varacağı yer, 0–100.</summary>
        public float FairName => Math.Max(0, Math.Min(100, 100 - Math.Max(0, H.edge - 10) * .72f - Math.Max(0, H.slotEdge - 30) * .34f));
        public string TrustName => H.trust < 20 ? "Soyguncu" : H.trust < 42 ? "Cimri" : H.trust < 66 ? "Hakkaniyetli" : H.trust < 86 ? "Cömert" : "Efsane cömert";
        float TrustDraw => .12f + 1.22f * H.trust / 100;
        float RivalDraw => H.bought ? 1.12f : 1.22f - H.rival / 100 * .55f;
        float AdDraw => H.ad >= 0 && H.adDay == S.Data.day ? HouseAd.All[H.ad].Pull : 1;
        float ServiceLevel { get { float need = Math.Max(1, H.guests / 22); return Math.Min(1, Hands(StaffJob.Waiter) / need); } }

        static readonly (float hour, float crowd)[] nightLife =
            { (8, .10f), (11, .22f), (14, .40f), (17, .55f), (20, .88f), (22, 1.08f), (24, 1.10f), (25, .85f), (26, .55f) };
        static float NightLife(float hour)
        {
            for (int i = 1; i < nightLife.Length; i++)
                if (hour < nightLife[i].hour)
                {
                    float t = (hour - nightLife[i - 1].hour) / (nightLife[i].hour - nightLife[i - 1].hour);
                    return nightLife[i - 1].crowd + (nightLife[i].crowd - nightLife[i - 1].crowd) * Math.Max(0, t);
                }
            return nightLife[nightLife.Length - 1].crowd;
        }

        /// <summary>Kapıdan girmek isteyenler.</summary>
        public float HouseDemand
        {
            get
            {
                float pull = 1;
                for (int i = 0; i < Spec.Pull.Length; i++) if (Grown(i)) pull += Spec.Pull[i];
                return HouseCrowd * NightLife(Minute / 60) * pull * (S.Data.day % 7 >= 4 ? 1.18f : 1) * (.40f + .8f * D.rating / 100) * TrustDraw * RivalDraw * AdDraw * ReviewDraw
                    * ShowDraw * compDraw[H.comps] * tierCrowd[H.tier] * (D.rating < TierRating[H.tier] ? .6f : 1) * (HasGear(VenueGear.Valet) ? 1.07f : 1) * (1 + .05f * S.Title) * BrandDraw;
            }
        }
        /// <summary>Boş yer bulup oynayabilecek kişi; geri kalanlar kapıdan döner.</summary>
        public int HouseRoom => (int)((TableSeats + WorkingMachines) * 1.15f) + 6;

        // ---------- Akış ----------

        float houseTick, houseHour;
        void HouseStep(float dt)
        {
            if (!D.open) { H.guests = 0; HouseNight(dt); return; }
            float want = Math.Min(HouseRoom, HouseDemand);
            float before = H.guests;
            H.guests += (want - H.guests) * Math.Min(1, dt / 14);
            if (H.guests > before) arrivals += H.guests - before;
            arrivals += H.guests * dt / 95;                                     // kalkanların yerine gelenler
            while (arrivals >= 1) { arrivals -= 1; D.today.guests++; }
            D.dirt = Math.Min(100, D.dirt + H.guests * dt * .0040f);
            houseTick += dt;
            while (houseTick >= 1) { houseTick -= 1; HouseMinute(); }
            foreach (var w in crew) if (w.Job == StaffJob.Cleaner) Work(w);
            HouseNight(dt);
        }
        float arrivals;

        void HouseMinute()
        {
            int players = TablePlayers, pulls = SlotPlayers;
            double Swing() => luck.NextDouble() + luck.NextDouble() + luck.NextDouble() - 1.5;   // yaklaşık çan eğrisi, ±1,5
            double handle = tierHandle[H.tier] * (double)players;
            double tables = handle * H.edge / 1000 + tierHandle[H.tier] * Math.Sqrt(players) * 1.05 * Swing();
            double spin = SlotHandle * tierSlots[H.tier] * (HasGear(VenueGear.Jackpot) ? 1.25 : 1) * pulls;
            double slots = spin * H.slotEdge / 1000 + SlotHandle * Math.Sqrt(pulls) * .5 * Swing();
            // Arada bir büyük ikramiye düşer: para gider ama salon ayağa kalkar.
            if (pulls > 0 && luck.Next(9000) < pulls)
            {
                int prize = (int)(SlotHandle * tierSlots[H.tier] * (HasGear(VenueGear.Jackpot) ? 90 : 45));
                slots -= prize;
                H.trust = Math.Min(100, H.trust + 1.5f);
                Tell(VenueNews.House, null, HouseNews.Jackpot, $"Makineler çaldı! Bir misafir {prize:N0} kazandı.");
            }
            slots -= H.guests * compCost[H.comps];
            TakeHouse((long)tables, (long)slots);
            GiftStep();
            if (!Ghost && CaseCount > 0 && HasCase && luck.NextDouble() < H.guests * .0007) SellCase();
            houseHour += 1;
            if (houseHour < 30) return;
            // Yarım saatte bir misafirlerin memnuniyeti puana yansır.
            houseHour = 0;
            float goal = HouseMood;
            D.rating = Math.Max(0, Math.Min(100, D.rating + Math.Max(-1.4f, Math.Min(1.0f, (goal - D.rating) * .06f))));
            float name = FairName;
            H.trust += Math.Max(-1.1f, Math.Min(.42f, (name - H.trust) * .05f));
        }

        /// <summary>Puanın bu düzenle varacağı yer: hizmet, temizlik, güvenlik, ikram ve oranlar.</summary>
        public float HouseMood => Math.Max(5, Math.Min(98, 34 + 20 * ServiceLevel + 10 * (1 - D.dirt / 100) + Math.Min(3, Hands(StaffJob.Guard)) * 3 + H.comps * 5
            + (H.trust - 50) * .28f + (HasJob(StaffJob.Host) ? 5 : 0) + (HasJob(StaffJob.Manager) ? 4 : 0) + (ShowOn ? 6 : 0)
            - (GameTables > ServedTables ? 6 : 0) - (H.guests > HouseRoom * .97f ? 3 : 0)));

        // Kasa gün içinde eksiye düşmez: büyük kayıp o günün kazancıyla sınırlıdır.
        void TakeHouse(long tables, long slots)
        {
            H.tables += tables;
            H.slots += slots;
            D.till += tables + slots;
            if (D.till >= 0) return;
            H.tables -= D.till;
            D.till = 0;
        }

        /// <summary>Bugünün kumar kazancı.</summary>
        public long HouseToday => H.tables + H.slots;

        // ---------- Ruhsat ----------

        public bool Licensed => S.Data.day <= H.licence;
        public int LicenceLeft => Math.Max(0, H.licence - S.Data.day + 1);
        public bool RenewLicence(out string reason)
        {
            reason = LicenceLeft > LicenceDays / 2 ? "Ruhsatın daha yeni." : null;
            if (reason != null || !Pay(LicencePrice, "Kumarhane ruhsatı", out reason)) return false;
            D.today.spent += LicencePrice;
            H.licence = Math.Max(H.licence, S.Data.day - 1) + LicenceDays;
            return true;
        }

        public bool Repair(out string reason)
        {
            reason = H.broken == 0 ? "Bozuk makine yok." : null;
            if (reason != null || !Pay(H.broken * RepairPrice, "Makine tamiri", out reason)) return false;
            H.broken = 0;
            return true;
        }

        // ---------- Oyuncu krupiye ----------

        /// <summary>Oyuncu masanın başında, kart dağıtıyor.</summary>
        public bool Dealing;
        public const int ShiftTip = 220;

        /// <summary>Bir el dağıtıldı. Doğru ödeme bahşiş ve güven getirir, yanlış ödeme kasadan ya da namdan yer.</summary>
        public long DealtHand(int right, int wrong)
        {
            H.dealt++;
            long tip = right * ShiftTip * (1 + H.tier);
            H.trust = Math.Max(0, Math.Min(100, H.trust + right * .12f - wrong * .8f));
            D.rating = Math.Max(0, Math.Min(100, D.rating + right * .10f - wrong * .5f));
            if (H.vipStep == VipHere) H.vipMood = Math.Max(0, Math.Min(100, H.vipMood + right * 2 - wrong * 6));
            if (tip > 0) { S.Note("Nakit"); S.Data.money += tip; S.Note("Bahşiş"); }
            return tip;
        }

        // ---------- Sabah ----------

        void HouseMorning()
        {
            HouseNightOver();
            long won = HouseToday;
            H.nights++;
            H.total += won;
            if (won > H.best)
            {
                H.best = won;
                if (H.nights > 1) D.today.notes.Add("Açıldığından beri en iyi gün!");
            }
            D.today.house = H.tables;
            D.today.slots = H.slots;
            H.tables = H.slots = 0;
            H.guests = 0;
            Dealing = false;
        }

        void PlanHouse()
        {
            if (!Licensed) S.Receive(Name, $"Ruhsatın süresi doldu. Denetim gelirse ceza yazar, yenilemek {LicencePrice:N0}.");
            else if (LicenceLeft == 2) S.Receive(Name, "Ruhsatın iki gün sonra bitiyor.");
            RivalMorning();
            PlanNight();
        }
    }
}
