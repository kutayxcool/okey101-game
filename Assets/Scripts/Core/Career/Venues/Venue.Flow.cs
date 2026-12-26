using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum GuestStep { Walking, Deciding, Waiting, Carried, Having, Done, Angry }
    public enum StaffTask { Idle, Brew, Make, Carry, Clear, Sweep, Calm, Pack, Ride }
    public enum VenueNews { PartyIn, Asked, Served, Angry, Paid, PartyOut, Turned, Brewed, Supplies, LevelUp, Trouble, Over, Closed, Match, Goal, Cup, Star, Den, House, Post, Craft }

    public sealed class Guest
    {
        public int Seat, Face;
        public GuestStep Step;
        public int Item = -1, Rounds, Bill;
        public float Since, Until;       // sipariş verdiği an; sabrının ya da içişinin biteceği an
        public float Mood = 84;
        public int Missed = -1;          // istediği ama bulamadığı kalem
        public bool Stale;               // bayat çay içti
        public float Wait, Smiled;       // sabrının ne kadarı beklemekle geçti; gördüğü güler yüz
        public float Patience => Until - Since;
        public bool Waits => Step is GuestStep.Waiting or GuestStep.Carried;
    }

    /// <summary>Birlikte gelip bir masaya oturan müşteriler.</summary>
    public sealed class Party
    {
        public int Id;
        public VenueTable Table;
        public readonly List<Guest> Guests = new List<Guest>();
        public float Arrives, Leaves;    // masaya vardıkları an; kapıdan çıkacakları an (0: oturuyorlar)
        public bool Fighting, Fought;
        public int Star = -1;            // ünlü müdavim (VenueStars.All sırası)
        public bool Leaving => Leaves > 0;
    }

    public sealed class VenueTable
    {
        public DecorItem Item;
        public Party Guests;
        public bool Dirty;
        public long Cash;                // masada bırakılan hesap
    }

    public sealed class Worker
    {
        public readonly WorkerData Data;
        public StaffTask Task;
        public VenueTable Table;
        public int Item = -1;
        public float From, Until;
        public readonly List<Guest> For = new List<Guest>();
        public DropData Drop;            // kuryenin paketi
        public Worker(WorkerData data) => Data = data;
        public StaffJob Job => (StaffJob)Data.job;
    }

    // İçerideki akış: müşteri gelir, sipariş verir, bekler, içer, öder. İşçiler sırayla iş alır.
    public sealed partial class Venue
    {
        public const float WalkMinutes = 5;             // kapıdan masaya
        const float StepMinutes = .25f;

        readonly List<VenueTable> tables = new List<VenueTable>();
        readonly List<Party> parties = new List<Party>();
        public IReadOnlyList<VenueTable> Tables => tables;
        public IReadOnlyList<Party> Parties => parties;
        /// <summary>Tezgâhta hazır bekleyenler, kalem kalem.</summary>
        public readonly int[] Ready = new int[VenueMenu.Count];
        /// <summary>Oyuncunun elindeki tepsi.</summary>
        public readonly List<int> Tray = new List<int>();
        /// <summary>Oyuncu dükkânın içinde: kendi eliyle çalışabilir, işçi olmasa da kapı açık kalır.</summary>
        public bool Present;
        /// <summary>İşçisiz dükkân, sahibi dışarıdayken en çok bu kadar açık kalır.</summary>
        public const float AwayMinutes = 8;
        float away;
        int nextParty;

        readonly Queue<(VenueNews what, VenueTable table, int amount, string text)> news = new Queue<(VenueNews, VenueTable, int, string)>();
        void Tell(VenueNews what, VenueTable table = null, int amount = 0, string text = null)
        {
            news.Enqueue((what, table, amount, text));
            if (news.Count > 60) news.Dequeue();
        }
        public bool TakeNews(out VenueNews what, out VenueTable table, out int amount, out string text)
        {
            bool any = news.Count > 0;
            (what, table, amount, text) = any ? news.Dequeue() : default;
            return any;
        }

        public void SyncTables()
        {
            for (int i = tables.Count - 1; i >= 0; i--)
                if (!D.decor.items.Contains(tables[i].Item))
                {
                    if (tables[i].Guests != null) parties.Remove(tables[i].Guests);
                    D.till += tables[i].Cash;
                    tables.RemoveAt(i);
                }
            foreach (var item in D.decor.items)
                if (DecorShop.IsTable(item.id) && !tables.Exists(t => t.Item == item)) tables.Add(new VenueTable { Item = item });
        }

        // ---------- Kapı ----------

        public bool Hours => Minute >= OpenAt && Minute < CloseAt;

        public bool Flip(out string reason)
        {
            reason = null;
            if (D.open) { D.open = false; return true; }
            reason = Sealed ? "Kira ödenmeden açamazsın." : !Hours ? "Bu saatte açılmaz. Sabah 08:00'i bekle."
                : IsHouse && ShutToday ? "Denetim kapıyı mühürledi. Yarın sabah açarsın."
                : IsHouse ? GameTables + Machines == 0 ? "Önce bir masa ya da makine koy." : null
                : tables.Count == 0 ? "Önce bir masa koy." : null;
            if (reason != null) return false;
            D.open = true;
            return true;
        }

        // ---------- Zaman ----------

        /// <summary>Benzetimi verilen ana (toplam dakika) kadar yürütür.</summary>
        public void Run(float to)
        {
            if (!Runs) { Watch(to); return; }
            if (to - D.clock > 3 * 1440) D.clock = to - 1440;
            while (D.clock < to)
            {
                float dt = Math.Min(StepMinutes, to - D.clock);
                D.clock += dt;
                Step(dt);
            }
        }

        void Step(float dt)
        {
            for (int i = D.supplies.Count - 1; i >= 0; i--)
            {
                var s = D.supplies[i];
                if (D.clock < s.at) continue;
                D.stock[s.item] = Math.Min(StockCap, D.stock[s.item] + s.count);
                D.supplies.RemoveAt(i);
                Tell(VenueNews.Supplies, null, s.count, VenueMenu.All[s.item].Name);
            }
            if (D.brewAt > 0 && D.clock >= D.brewAt)
            {
                D.brewAt = 0;
                D.potAt = D.clock;
                D.pot = VenueMenu.PotCups;
                Tell(VenueNews.Brewed);
            }
            if (!Hours) { if (parties.Count > 0 || D.post.drops.Count > 0) Empty(); return; }
            away = Present || Company ? 0 : away + dt;
            if (D.open && away > AwayMinutes && !RunsAlone)
            {
                // Başında kimse kalmadı.
                D.open = false;
                Tell(VenueNews.Closed, null, 0, "Başında kimse kalmayınca kepenk indi.");
            }
            if (IsHouse) { HouseStep(dt); return; }
            if (!Ghost) TroubleStep(dt);
            if (D.kind == (int)VenueKind.Kahvehane && !Ghost) { MatchStep(); CupStep(); StarStep(); DenStep(dt); }
            if (D.open)
            {
                if (luck.NextDouble() < Traffic * dt) Arrive();
            }
            for (int i = parties.Count - 1; i >= 0; i--) Step(parties[i], dt);
            if (HasPost || D.post.drops.Count > 0) PostStep(dt);
            foreach (var w in crew) Work(w);
            if (HasJob(StaffJob.Manager)) Manage();
        }

        // Gün bitti ya da kepenk indi: kalanlar hesabını öder, masalar toplanır.
        void Empty()
        {
            PostOver();
            foreach (var p in parties)
            {
                int bill = 0;
                foreach (var g in p.Guests) bill += g.Bill;
                bill = S.Billed(bill);
                D.till += bill;
                D.today.sales += bill;
            }
            parties.Clear();
            foreach (var t in tables) { D.till += t.Cash; t.Cash = 0; t.Guests = null; t.Dirty = false; }
            foreach (var w in crew) Drop(w);
            Tray.Clear();
            Array.Clear(Ready, 0, Ready.Length);
            D.brewAt = 0;
        }

        // ---------- Kalabalık ----------

        static readonly (float hour, float crowd)[] day =
            { (8, .7f), (10, .55f), (12, .85f), (14, .9f), (17, 1.05f), (20, 1.45f), (22.5f, 1.4f), (24.5f, .8f), (26, .3f) };

        static float Crowd(float hour)
        {
            for (int i = 1; i < day.Length; i++)
                if (hour < day[i].hour)
                {
                    float t = (hour - day[i - 1].hour) / (day[i].hour - day[i - 1].hour);
                    return day[i - 1].crowd + (day[i].crowd - day[i - 1].crowd) * Math.Max(0, t);
                }
            return day[day.Length - 1].crowd;
        }

        /// <summary>Menünün zenginliği: 0,6 yalnız birkaç içecek, 1 her şey var.</summary>
        public float Variety
        {
            get
            {
                float have = 0, all = 0;
                for (int i = 0; i < VenueMenu.Count; i++)
                {
                    if (!Sells(i)) continue;
                    all += VenueMenu.All[i].Wish;
                    if (OnMenu(i) && (D.stock[i] > 0 || i == VenueMenu.Tea && D.pot > 0)) have += VenueMenu.All[i].Wish;
                }
                return .6f + .4f * have / all;
            }
        }

        /// <summary>Pahalılığın kalabalığa etkisi: alışılmış fiyatta 1, iki katında onda bir.</summary>
        public static float PriceDraw(float level) => (float)Math.Max(.1, Math.Min(1.3, 1.5 - .5 * Math.Pow(level, 1.7)));

        /// <summary>Dakikada gelen grup sayısı.</summary>
        public float Traffic => Spec.Demand * Shop.Demand * RoomPull * NightPull * Crowd(Minute / 60) * (S.Data.day % 7 >= 5 ? 1.2f : 1) * (.35f + .9f * D.rating / 100)
            * PriceDraw(PriceLevel) * Variety * (1 + .06f * S.Title) * TroubleDraw * ReviewDraw * (Kind == VenueKind.Kiraathane ? S.RivalDraw : 1) / 7.5f;

        int FreeTables { get { int n = 0; foreach (var t in tables) if (t.Guests == null && !t.Dirty) n++; return n; } }

        /// <summary>Müşteriye verilmeyen son masalar: biri yoldaki ünlüye, biri turnuvadaki oyuncunun kendisine ayrılır.</summary>
        public int Reserved => (D.starStep == StarTold && D.clock > D.starAt - StarHold ? 1 : 0) + (CupHolds ? 1 : 0);

        VenueTable FreeTable()
        {
            VenueTable free = null;
            int seen = 0;
            foreach (var t in tables)
                if (t.Guests == null && !t.Dirty && luck.Next(++seen) == 0) free = t;
            return free;
        }

        void Arrive()
        {
            int size = luck.Next(20) switch { < 5 => 1, < 12 => 2, < 15 => 3, _ => 4 };
            var free = FreeTables <= Reserved ? null : FreeTable();
            if (free == null) { D.today.turned++; Tell(VenueNews.Turned); return; }
            Seat(free, size);
        }

        Party Seat(VenueTable free, int size)
        {
            var p = new Party { Id = ++nextParty, Table = free, Arrives = D.clock + WalkMinutes };
            for (int i = 0; i < size; i++)
                p.Guests.Add(new Guest { Seat = size == 2 ? i * 2 : i, Face = luck.Next(1000), Until = p.Arrives + .5f + (float)luck.NextDouble() * 2 });
            free.Guests = p;
            parties.Add(p);
            D.today.guests += size;
            D.dirt = Math.Min(100, D.dirt + size * .22f);
            Tell(VenueNews.PartyIn, free, size);
            return p;
        }

        // ---------- Müşteri ----------

        void Step(Party p, float dt)
        {
            if (p.Leaving)
            {
                if (D.clock >= p.Leaves) { p.Table.Guests = null; parties.Remove(p); }
                return;
            }
            bool all = true;
            foreach (var g in p.Guests)
            {
                switch (g.Step)
                {
                    case GuestStep.Walking:
                        if (D.clock >= p.Arrives) g.Step = GuestStep.Deciding;
                        break;
                    case GuestStep.Deciding:
                        if (D.clock >= g.Until) Ask(p, g);
                        break;
                    case GuestStep.Waiting:
                    case GuestStep.Carried:
                        if (Restless) g.Until -= dt * .5f;
                        if (D.clock >= g.Until) Storm(p, g);
                        break;
                    case GuestStep.Having:
                        if (D.clock < g.Until) break;
                        if (g.Rounds < 3 && luck.Next(100) < 50 && Minute < CloseAt - 40) { g.Step = GuestStep.Deciding; g.Until = D.clock + .5f + (float)luck.NextDouble() * 4; }
                        else g.Step = GuestStep.Done;
                        break;
                }
                all &= g.Step is GuestStep.Done or GuestStep.Angry;
            }
            if (all && !p.Fighting) Depart(p);
        }

        // Sipariş: pahalı ve biten kalem daha az istenir.
        void Ask(Party p, Guest g)
        {
            int pick = p.Star >= 0 ? StarPick(p, g) : Choose(false);
            if (pick < 0) { g.Mood = 0; Storm(p, g); return; }
            if (!Has(pick))
            {
                // Canı onu çekmişti; yok denince başka şey ister, biraz bozulur.
                D.today.missed[pick]++;
                g.Missed = pick;
                g.Mood -= 14;
                pick = Choose(true);
                if (pick < 0) { Storm(p, g); return; }
            }
            g.Item = pick;
            g.Step = GuestStep.Waiting;
            g.Since = D.clock;
            g.Until = D.clock + (VenueMenu.All[pick].NeedsCook ? 20 : 15) + (float)luck.NextDouble() * 5;
            g.Mood -= Math.Max(0, (float)D.price[pick] / VenueMenu.All[pick].Price - 1) * 60;
            Tell(VenueNews.Asked, p.Table, pick);
        }

        public bool Has(int item) => D.stock[item] > 0 || Ready[item] > 0 || item == VenueMenu.Tea && (D.pot > 0 || D.brewAt > 0);

        int Choose(bool stocked)
        {
            float total = 0;
            for (int i = 0; i < VenueMenu.Count; i++) total += Wish(i, stocked);
            if (total <= 0) return -1;
            double at = luck.NextDouble() * total;
            for (int i = 0; i < VenueMenu.Count; i++)
            {
                at -= Wish(i, stocked);
                if (at < 0) return i;
            }
            return VenueMenu.Tea;
        }

        float Wish(int i, bool stocked)
        {
            if (!OnMenu(i) || stocked && !Has(i) || Dark && VenueMenu.All[i].NeedsPower) return 0;
            float level = (float)D.price[i] / VenueMenu.All[i].Price, hour = Minute / 60;
            var at = VenueMenu.All[i].At;
            float when = i == VenueMenu.Breakfast ? hour < 12 ? 2.4f : .3f
                : VenueMenu.All[i].NeedsCook ? hour is > 11.5f and < 14.5f or > 18 and < 21 ? 1.6f : .7f
                : at == Station.Case && hour < 11 ? 2 : at == Station.Sweets && hour > 14 ? 1.4f : 1;
            return VenueMenu.All[i].Wish * when * Math.Max(.08f, 1.7f - .7f * level);
        }

        // Beklemekten bıkan müşteri kalkar, içtiğini öder, puan kırar.
        void Storm(Party p, Guest g)
        {
            g.Step = GuestStep.Angry;
            g.Mood = 0;
            D.today.lost++;
            Rate(0, 2.2f);
            Tell(VenueNews.Angry, p.Table, g.Item);
        }

        void Serve(Party p, Guest g, float smile, bool stale)
        {
            float wait = (D.clock - g.Since) / Math.Max(.1f, g.Patience);
            g.Mood -= Math.Max(0, wait - .4f) * 70;
            if (stale) g.Mood -= 18;
            g.Mood += smile;
            g.Stale |= stale;
            g.Wait = Math.Max(g.Wait, wait);
            g.Smiled = Math.Max(g.Smiled, smile);
            g.Step = GuestStep.Having;
            g.Since = D.clock;                 // bundan sonra içişinin başladığı an
            g.Rounds++;
            g.Bill += D.price[g.Item];
            var it = VenueMenu.All[g.Item];
            g.Until = D.clock + (it.NeedsCook ? 13 : it.At == Station.Hookah ? 28 : 8) + (float)luck.NextDouble() * 7;
            D.today.served++;
            D.today.sold[g.Item]++;
            Tell(VenueNews.Served, p.Table, g.Item);
        }

        void Rate(float score, float weight) => D.rating = Math.Max(0, Math.Min(100, D.rating + (Math.Max(0, Math.Min(100, score)) - D.rating) * .010f * weight));

        void Depart(Party p)
        {
            int bill = 0;
            foreach (var g in p.Guests)
            {
                bill += g.Bill;
                if (g.Step == GuestStep.Done) Rate(g.Mood - Math.Max(0, D.dirt - 20) * .5f, 1);
            }
            bill = S.Billed(bill);
            PartyReview(p);
            if (p.Star >= 0) StarLeaves(p);
            p.Leaves = D.clock + WalkMinutes;
            p.Table.Dirty = true;
            if (HasJob(StaffJob.Cashier)) { bill += bill * 3 / 100; D.till += bill; }
            else p.Table.Cash += bill;
            D.today.sales += bill;
            Tell(VenueNews.PartyOut, p.Table, bill);
            if (!Ghost && CaseCount > 0 && HasCase) for (int i = 0; i < p.Guests.Count && CaseCount > 0; i++) if (luck.NextDouble() < .16) SellCase();
        }

        // ---------- Oyuncunun eli ----------

        public bool PotReady => D.pot > 0;
        public bool Brewing => D.brewAt > 0;
        public bool PotStale => D.pot > 0 && D.clock - D.potAt > VenueMenu.PotStale;

        /// <summary>Yeni demlik koyar. Kalan bayat çay dökülür.</summary>
        public bool Brew(out string reason)
        {
            reason = Brewing ? "Çay zaten demleniyor." : D.pot > VenueMenu.PotCups / 2 && !PotStale ? "Demlikte daha çok çay var." : D.stock[VenueMenu.Tea] == 0 ? "Çay bitti. Toptancıya sipariş ver." : null;
            if (reason != null) return false;
            StartPot(1);
            return true;
        }

        void StartPot(float pace)
        {
            D.pot = 0;
            D.stock[VenueMenu.Tea] = Math.Max(0, D.stock[VenueMenu.Tea] - VenueMenu.PotCups);
            D.brewAt = D.clock + VenueMenu.BrewMinutes / pace;
        }

        public bool CanFill(int item, out string reason)
        {
            reason = !OnMenu(item) ? "Bu menüde yok." : Tray.Count >= TrayRoom ? "Tepsi dolu." : Dark && VenueMenu.All[item].NeedsPower ? "Elektrik yokken olmaz."
                : item == VenueMenu.Tea ? D.pot > 0 ? null : Brewing ? "Çay demleniyor, az kaldı." : "Önce çay demle."
                : D.stock[item] == 0 ? $"{VenueMenu.All[item].Name} bitti. Toptancıya sipariş ver." : null;
            return reason == null;
        }

        /// <summary>Oyuncu bir porsiyon hazırlayıp tepsiye koyar.</summary>
        public bool Fill(int item)
        {
            if (!CanFill(item, out _)) return false;
            if (item == VenueMenu.Tea) D.pot--; else D.stock[item]--;
            Tray.Add(item);
            return true;
        }

        /// <summary>Ocakçının ya da aşçının hazırladığını tezgâhtan alır.</summary>
        public int TakeReady()
        {
            if (Tray.Count >= TrayRoom) return -1;
            // Bekleyen bir müşterinin istediği önce gelir.
            int any = -1;
            for (int i = 0; i < Ready.Length; i++)
                if (Ready[i] > 0) { any = i; if (Asked(i) > 0) break; }
            if (any < 0) return -1;
            Ready[any]--;
            Tray.Add(any);
            return any;
        }

        public void Spill() => Tray.Clear();

        /// <summary>Tepsideki uygun siparişleri masaya bırakır; bırakılan sayısını döndürür.</summary>
        public int Serve(VenueTable t)
        {
            if (t?.Guests == null || t.Guests.Leaving) return 0;
            int n = 0;
            foreach (var g in t.Guests.Guests)
            {
                if (!g.Waits || !Tray.Contains(g.Item)) continue;
                Tray.Remove(g.Item);
                Serve(t.Guests, g, 10, g.Item == VenueMenu.Tea && PotStale);
                n++;
            }
            return n;
        }

        /// <summary>Masayı toplar; masada bırakılan hesap kasaya girer.</summary>
        public long Clear(VenueTable t)
        {
            if (t == null || !t.Dirty && t.Cash == 0) return 0;
            long cash = t.Cash;
            t.Cash = 0;
            t.Dirty = false;
            D.till += cash;
            foreach (var w in crew) if (w.Task == StaffTask.Clear && w.Table == t) Drop(w);
            return cash;
        }

        public const float SweepDirt = 9;
        public bool Sweep()
        {
            if (D.dirt < 1) return false;
            D.dirt = Math.Max(0, D.dirt - SweepDirt);
            return true;
        }

        // ---------- İşçiler ----------

        /// <summary>Verilen kalemi bekleyen (henüz yola çıkmamış) müşteri sayısı.</summary>
        public int Asked(int item)
        {
            int n = 0;
            foreach (var p in parties) if (!p.Leaving) foreach (var g in p.Guests) if (g.Step == GuestStep.Waiting && g.Item == item) n++;
            return n;
        }

        float Pace(Worker w) => (.7f + .15f * w.Data.speed) * (w.Job != StaffJob.Manager && HasJob(StaffJob.Manager) ? 1.1f : 1) * Heart(w.Data);

        void Start(Worker w, StaffTask task, float minutes, VenueTable table = null, int item = -1)
        {
            w.Task = task;
            w.Table = table;
            w.Item = item;
            w.From = D.clock;
            w.Until = D.clock + minutes / Pace(w);
        }

        // Yarım kalan iş: taşınan sipariş tezgâha döner.
        void Drop(Worker w)
        {
            foreach (var g in w.For)
                if (g.Step == GuestStep.Carried) { g.Step = GuestStep.Waiting; Ready[g.Item]++; }
            w.For.Clear();
            DropPost(w);
            w.Task = StaffTask.Idle;
            w.Table = null;
            w.Item = -1;
        }

        void Work(Worker w)
        {
            if (w.Task != StaffTask.Idle)
            {
                if (D.clock < w.Until) return;
                Finish(w);
            }
            if (w.Task == StaffTask.Idle) Pick(w);
        }

        void Finish(Worker w)
        {
            if (w.Task == StaffTask.Pack && w.Drop != null) { RideOut(w); return; }
            switch (w.Task)
            {
                case StaffTask.Make: Ready[w.Item]++; break;
                case StaffTask.Carry:
                    foreach (var g in w.For)
                        if (g.Step == GuestStep.Carried && w.Table.Guests != null) Serve(w.Table.Guests, g, w.Data.smile * 3f, g.Item == VenueMenu.Tea && PotStale);
                        else if (g.Step != GuestStep.Angry) Ready[g.Item]++;
                    w.For.Clear();
                    break;
                case StaffTask.Clear:
                    if (w.Table.Dirty || w.Table.Cash > 0) { D.till += w.Table.Cash; w.Table.Cash = 0; w.Table.Dirty = false; }
                    break;
                case StaffTask.Sweep: D.dirt = Math.Max(0, D.dirt - 12); break;
                case StaffTask.Calm: EndFight(w.Data.name); break;
                case StaffTask.Ride: w.Drop = null; break;
            }
            w.Task = StaffTask.Idle;
            w.Table = null;
            w.Item = -1;
            int level = w.Data.Level;
            w.Data.work++;
            if (w.Data.Level == level) return;
            // Ustalaşan çalışan hızlanır ya da daha güler yüzlü olur, yevmiyesi de artar.
            if (w.Data.speed <= w.Data.smile && w.Data.speed < VenueStaff.MaxSkill || w.Data.smile >= VenueStaff.MaxSkill) w.Data.speed = Math.Min(VenueStaff.MaxSkill, w.Data.speed + 1);
            else w.Data.smile++;
            w.Data.wage = w.Data.wage * 108 / 100;
            string text = $"{w.Data.name} artık {VenueStaff.LevelNames[w.Data.Level].ToLowerInvariant()}. Yevmiyesi {w.Data.wage} oldu.";
            D.today.notes.Add(text);
            Tell(VenueNews.LevelUp, null, w.Data.Level, text);
        }

        void Pick(Worker w)
        {
            switch (w.Job)
            {
                case StaffJob.Hearth:
                    if (D.pot == 0 && !Brewing && D.stock[VenueMenu.Tea] > 0) { StartPot(Pace(w)); Start(w, StaffTask.Brew, .8f); return; }
                    if (MakeNext(w, false)) return;
                    break;
                case StaffJob.Cook:
                    if (MakeNext(w, true)) return;
                    break;
                case StaffJob.Waiter:
                    if (Troubled(VenueTrouble.Fight) && !crew.Exists(o => o.Task == StaffTask.Calm)) { Start(w, StaffTask.Calm, 3); return; }
                    if (CarryNext(w) || ClearNext(w)) return;
                    break;
                case StaffJob.Courier: PackNext(w); break;
                case StaffJob.Cleaner:
                    if (ClearNext(w)) return;
                    if (D.dirt > 12) Start(w, StaffTask.Sweep, 2.4f);
                    break;
                case StaffJob.Manager:
                    if (Troubled(VenueTrouble.Fight) && !crew.Exists(o => o.Task == StaffTask.Calm)) Start(w, StaffTask.Calm, 1.5f);
                    break;
            }
        }

        bool MakeNext(Worker w, bool cook)
        {
            // En uzun bekleyen siparişten başlar; tezgâhta hazırı ya da yapılanı olan kalemi atlar.
            Guest first = null;
            foreach (var p in parties)
                foreach (var g in p.Guests)
                {
                    if (g.Step != GuestStep.Waiting || first != null && g.Since >= first.Since) continue;
                    var it = VenueMenu.All[g.Item];
                    if (it.OffShelf || it.NeedsCook != cook || Dark && it.NeedsPower) continue;
                    if (g.Item == VenueMenu.Tea ? D.pot == 0 : D.stock[g.Item] == 0) continue;
                    int making = Ready[g.Item];
                    foreach (var o in crew) if (o.Task == StaffTask.Make && o.Item == g.Item) making++;
                    if (making >= Asked(g.Item)) continue;
                    first = g;
                }
            if (first == null) return false;
            if (first.Item == VenueMenu.Tea) D.pot--; else D.stock[first.Item]--;
            Start(w, StaffTask.Make, VenueMenu.All[first.Item].Minutes, null, first.Item);
            return true;
        }

        bool Handy(int item) => Ready[item] > 0 || VenueMenu.All[item].OffShelf && D.stock[item] > 0;

        bool CarryNext(Worker w)
        {
            Party to = null;
            float oldest = float.MaxValue;
            foreach (var p in parties)
                foreach (var g in p.Guests)
                    if (g.Step == GuestStep.Waiting && g.Since < oldest && Handy(g.Item)) { oldest = g.Since; to = p; }
            if (to == null) return false;
            foreach (var g in to.Guests)
            {
                if (g.Step != GuestStep.Waiting || !Handy(g.Item) || w.For.Count >= 4) continue;
                if (Ready[g.Item] > 0) Ready[g.Item]--; else D.stock[g.Item]--;
                g.Step = GuestStep.Carried;
                w.For.Add(g);
            }
            Start(w, StaffTask.Carry, 2.8f, to.Table, w.For[0].Item);
            return true;
        }

        bool ClearNext(Worker w)
        {
            foreach (var t in tables)
            {
                if (!t.Dirty || t.Guests != null || crew.Exists(o => o.Task == StaffTask.Clear && o.Table == t)) continue;
                Start(w, StaffTask.Clear, HasGear(VenueGear.Washer) ? .9f : 1.8f, t);
                return true;
            }
            return false;
        }

        // Müdür: azalan kalemi kasadan ya da hesaptan tamamlar.
        void Manage()
        {
            if (D.clock < managed) return;
            managed = D.clock + 10;
            if (Minute > CloseAt - 60) return;
            var list = new List<(int, int)>();
            long price = SupplyFee;
            bool low = false;
            for (int i = 0; i < VenueMenu.Count; i++)
            {
                // Biri azalınca kamyonet boş gelmesin: yarıya inen her kalem birlikte istenir.
                int want = Math.Max(20, 180 * VenueMenu.All[i].Wish / 100 / 10 * 10);
                if (!OnMenu(i) || Held(i) >= want / 2) continue;
                low |= Held(i) < want / 5;
                list.Add((i, want - Held(i)));
                price += SupplyPrice(i, want - Held(i));
            }
            if (!low) return;
            if (S.Data.money < price) EmptyTill();
            Order(list, out _);
        }
        float managed;
    }
}
