namespace Okey.Core.Career
{
    // Ortak mahallede arkadaşın mekânı: kaydından kurulan görüntüsü. Kapı, eşya ve kadro ev sahibinindir; içerideki
    // müşteri akışı burada kendi başına yürür. Parası, puanı ve olayları sahibinde işler, buradan geri gitmez.
    public sealed partial class Venue
    {
        /// <summary>Görüntü mü? Kimse siparişini beklemekten bıkmaz, olay çıkmaz.</summary>
        public bool Ghost { get; private set; }

        public static Venue Shadow(VenueData data, int day, float minute)
        {
            data.clock = 0; // gölgenin saati bizim saatimizdir
            var town = new CareerState(new CareerData { day = day, minute = minute });
            var v = new Venue(data, town, new System.Random(data.shop * 31 + data.kind * 7 + day)) { Ghost = true, built = (data.gear, data.grown) };
            v.Quiet();
            return v;
        }

        void Quiet()
        {
            D.trouble = D.troubleStep = 0;
            D.starStep = StarGone;
            D.raidStep = RaidDone;
            D.denOn = false;
            D.cup.day = -1;
            D.supplies.Clear();
            D.post.drops.Clear();
            D.gear &= ~(1 << VenueGear.Courier);
            D.brewAt = 0;
            H.cheatStep = H.vipStep = H.robStep = H.auditStep = 0;
            Refill();
        }

        void Refill()
        {
            for (int i = 0; i < D.stock.Length; i++) if (OnMenu(i)) D.stock[i] = StockCap;
            D.dirt = System.Math.Min(D.dirt, 18);
        }

        /// <summary>Sahibinden yeni bilgi geldi: kapı ve kadro yerinde değişir. Yapı ya da eşya değiştiyse doğru döner, mekân yeniden kurulmalıdır.</summary>
        public bool Follow(VenueData now)
        {
            if (now.gear != built.gear || now.grown != built.grown) return true;
            D.open = now.open;
            D.title = now.title;
            D.off = now.off;
            bool same = now.staff.Count == D.staff.Count;
            for (int i = 0; same && i < now.staff.Count; i++) same = now.staff[i].name == D.staff[i].name && now.staff[i].backDay == D.staff[i].backDay;
            if (!same) { D.staff = now.staff; SyncCrew(); }
            return false;
        }
        (int gear, int grown) built;

        /// <summary>Saatimizle birlikte yürür. Gün dönünce masalar boşalır.</summary>
        public void Drift(int day, float minute)
        {
            S.Data.day = day;
            S.Data.minute = minute;
            Present = D.open;
            Refill();
            Run(S.Clock24);
            while (TakeNews(out _, out _, out _, out _)) { }
            // Kadrosu eksik mekânda sahibi servis yapar; burada kendiliğinden gelir.
            foreach (var p in parties)
                foreach (var g in p.Guests)
                    if (g.Step == GuestStep.Waiting && D.clock - g.Since > 5) Serve(p, g, 0, false);
            foreach (var t in tables) if (t.Dirty && !HasJob(StaffJob.Waiter) && !HasJob(StaffJob.Cleaner)) { t.Dirty = false; t.Cash = 0; }
        }
    }
}
