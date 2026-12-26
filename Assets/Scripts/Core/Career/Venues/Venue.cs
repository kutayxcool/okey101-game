using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>
    /// Oyuncunun kendi mekânı: menü, fiyat, stok, donanım, çalışanlar ve büyütme. İçerideki akış
    /// (müşteri, sipariş, işçi) Venue.Flow.cs, olaylar Venue.Trouble.cs içindedir. Oyuncu içeride olsa da olmasa da
    /// aynı benzetim yürür; ekran yalnızca onu gösterir.
    /// </summary>
    public sealed partial class Venue
    {
        public readonly VenueData D;
        readonly CareerState S;
        readonly Random luck;

        public const int StockCap = 300, TrayRoom = 6, SupplyMinutes = 45, SupplyFee = 150, BulkFrom = 100, BulkCut = 10;
        public const int OpenAt = CareerState.WakeMinute, CloseAt = CareerState.CloseMinute;
        public const float FoulDirt = 45;

        public Venue(VenueData data, CareerState owner, Random random)
        {
            D = data;
            S = owner;
            luck = random;
            D.kind = Math.Max(0, Math.Min(VenueSpec.All.Length - 1, D.kind));
            D.shop = Math.Max(0, Math.Min(Spec.Shops.Length - 1, D.shop));
            D.title = Math.Max(0, Math.Min(Spec.Titles.Length - 1, D.title));
            Fit(ref D.price, i => VenueMenu.All[i].Price);
            Fit(ref D.stock, _ => 0);
            Fit(ref D.off, _ => 0);
            D.staff ??= new List<WorkerData>();
            D.pool ??= new List<WorkerData>();
            D.supplies ??= new List<SupplyData>();
            D.tabs ??= new List<TabData>();
            D.rights ??= new List<int>();
            D.cup ??= new CupData();
            D.house ??= new HouseData();
            D.house.look ??= new HouseStyle();
            D.house.look.Mend();
            D.post ??= new PostData();
            D.post.drops ??= new List<DropData>();
            if (!S.Follows) foreach (var d in D.post.drops) if (d.step == (int)DropStep.Packing) d.step = (int)DropStep.Asked; // paketlenirken kapanmış
            D.house.acts ??= new int[0];
            D.house.lured ??= "";
            if (D.cup.playing && !S.Follows) { D.cup.playing = false; D.cup.mine = -1; } // maç ortasında kapanmış
            D.today = Whole(D.today);
            D.last = Whole(D.last);
            D.decor ??= new DecorData();
            DecorShop.Fit(D.decor);
            if (D.clock <= 0) D.clock = S.Clock24;
            D.reviews ??= new List<ReviewData>();
            SyncCrew();
            SyncTables();
        }

        // Eski kayıtta menü kısaysa yeni kalemler kendi başlangıç değeriyle eklenir.
        static void Fit(ref int[] a, Func<int, int> first)
        {
            if (a != null && a.Length == VenueMenu.Count) return;
            var b = new int[VenueMenu.Count];
            for (int i = 0; i < b.Length; i++) b[i] = a != null && i < a.Length ? a[i] : first(i);
            a = b;
        }

        static DayBook Whole(DayBook b)
        {
            b ??= new DayBook();
            Fit(ref b.sold, _ => 0);
            Fit(ref b.missed, _ => 0);
            b.notes ??= new List<string>();
            return b;
        }

        // ---------- Tanım ----------

        public VenueSpec Spec => VenueSpec.All[D.kind];
        public ShopSpec Shop => Spec.Shops[D.shop];
        public VenueKind Kind => (VenueKind)D.kind;
        public string Name => Spec.Titles[D.title];
        public float Stars => D.rating / 20;
        public float Now => D.clock;
        /// <summary>Günün dakikası; gece yarısından sonra artmaya devam eder.</summary>
        public float Minute => D.clock - S.Data.day * 1440f;

        public bool HasGear(int id) => (D.gear >> id & 1) != 0;
        public bool Grown(int id) => (D.grown >> id & 1) != 0;
        public bool OnMenu(int item) => D.off[item] == 0 && Unlocked(item);
        /// <summary>Bu tür bir mekânda satılabilen kalem (donanımı alınmamış olsa da).</summary>
        public bool Sells(int item) => !IsHouse && VenueMenu.All[item].Kind <= D.kind;
        public bool Unlocked(int item) => Sells(item) && (VenueMenu.All[item].Gear < 0 || HasGear(VenueMenu.All[item].Gear));

        public int MaxTables
        {
            get
            {
                int n = Shop.Tables;
                for (int i = 0; i < Spec.Grow.Length; i++) if (Grown(i)) n += Spec.Grow[i].tables;
                return n;
            }
        }

        public int MaxStaff => Spec.Staff + 2 * ((D.grown & 1) + (D.grown >> 1 & 1) + (D.grown >> 2 & 1));

        // ---------- Para ----------

        void Spend(long amount, string what)
        {
            S.Note("Nakit");
            S.Data.money -= amount;
            Book(-amount);
            S.Note(what);
        }

        /// <summary>Kasadaki parayı hesaba geçirir.</summary>
        public long EmptyTill()
        {
            long got = D.till;
            D.till = 0;
            if (got == 0) return 0;
            S.Note("Nakit");
            S.Data.money += got;
            Book(got);
            S.Note(Name);
            return got;
        }

        bool Pay(long price, string what, out string reason)
        {
            reason = S.Data.money < price ? "Paran yetmiyor." : null;
            if (reason != null) return false;
            Spend(price, what);
            return true;
        }

        // ---------- Menü ve fiyat ----------

        public static int TopPrice(int item) => VenueMenu.All[item].Price * 3;

        public void SetPrice(int item, int price) => D.price[item] = Math.Max(VenueMenu.All[item].Cost, Math.Min(TopPrice(item), price));
        public void Offer(int item, bool on) => D.off[item] = on ? 0 : 1;

        /// <summary>Menünün semte göre pahalılığı: 1 alışılmış fiyat, 1,5 yüzde elli pahalı.</summary>
        public float PriceLevel
        {
            get
            {
                float sum = 0, wish = 0;
                for (int i = 0; i < VenueMenu.Count; i++)
                {
                    if (!OnMenu(i)) continue;
                    sum += VenueMenu.All[i].Wish * (float)D.price[i] / VenueMenu.All[i].Price;
                    wish += VenueMenu.All[i].Wish;
                }
                return wish == 0 ? 1 : sum / wish;
            }
        }

        // ---------- Stok ----------

        public int Coming(int item) { int n = 0; foreach (var s in D.supplies) if (s.item == item) n += s.count; return n; }
        /// <summary>Elde olan ve yolda gelen.</summary>
        public int Held(int item) => D.stock[item] + Coming(item);

        public static int SupplyPrice(int item, int count) => VenueMenu.All[item].Cost * count * (count >= BulkFrom ? 100 - BulkCut : 100) / 100;

        /// <summary>Toptancıya sipariş: para hemen gider, kamyonet 45 dakikada getirir. Aynı anda verilen kalemler tek nakliye öder.</summary>
        public bool Order(IReadOnlyList<(int item, int count)> list, out string reason)
        {
            long price = 0;
            foreach (var (item, count) in list)
            {
                if (count <= 0) continue;
                if (Held(item) + count > StockCap) { reason = $"Depoda {VenueMenu.All[item].Name} için yer yok (en çok {StockCap})."; return false; }
                price += SupplyPrice(item, count);
            }
            if (price == 0) { reason = "Bir şey seçmedin."; return false; }
            if (!Pay(price + SupplyFee, "Toptancı", out reason)) return false;
            D.today.spent += price + SupplyFee;
            foreach (var (item, count) in list) if (count > 0) D.supplies.Add(new SupplyData { item = item, count = count, at = D.clock + SupplyMinutes });
            return true;
        }

        /// <summary>Menüdeki her kalemi hedefe tamamlayan sipariş listesi.</summary>
        public List<(int item, int count)> Shortage(int target)
        {
            var list = new List<(int, int)>();
            for (int i = 0; i < VenueMenu.Count; i++)
            {
                if (!OnMenu(i)) continue;
                int want = Math.Min(StockCap, Math.Max(10, target * VenueMenu.All[i].Wish / 100 / 10 * 10)) - Held(i);
                if (want > 0) list.Add((i, (want + 9) / 10 * 10 + Held(i) > StockCap ? want : (want + 9) / 10 * 10));
            }
            return list;
        }

        // ---------- Donanım ve büyütme ----------

        public bool BuyGear(int id, out string reason)
        {
            reason = (uint)id >= VenueGear.All.Length || !VenueGear.For(id, D.kind) ? "Böyle bir donanım yok." : HasGear(id) ? "Bu zaten var." : null;
            if (reason != null || !Pay(VenueGear.All[id].Price, VenueGear.All[id].Name, out reason)) return false;
            D.gear |= 1 << id;
            if (id == VenueGear.Courier && D.poolDay == S.Data.day) D.pool.Add(Seeker(StaffJob.Courier, PostLuck));
            return true;
        }

        public bool Grow(int id, out string reason)
        {
            reason = (uint)id >= Spec.Grow.Length ? "Böyle bir yer yok." : Grown(id) ? "Burası zaten senin." : null;
            if (reason != null || !Pay(Spec.Grow[id].price, Spec.Grow[id].name, out reason)) return false;
            D.grown |= 1 << id;
            if (IsHouse) DecorShop.FurnishWing(D, id);
            return true;
        }

        // ---------- Çalışanlar ----------

        readonly List<Worker> crew = new List<Worker>();
        public IReadOnlyList<Worker> Crew => crew;
        public bool HasJob(StaffJob job) { foreach (var w in crew) if (w.Job == job) return true; return false; }
        int Hands(StaffJob job) { int n = 0; foreach (var w in crew) if (w.Job == job) n++; return n; }

        /// <summary>Oyuncu yokken de dönebilir mi: ocakta ve salonda, kumarhanede masada ve veznede birer kişi gerekir.</summary>
        public bool RunsAlone => IsHouse ? HasJob(StaffJob.Dealer) && HasJob(StaffJob.Cashier) : HasJob(StaffJob.Hearth) && HasJob(StaffJob.Waiter);

        /// <summary>Bugün iş arayanlar; her sabah yenilenir.</summary>
        public IReadOnlyList<WorkerData> Seekers()
        {
            if (D.poolDay == S.Data.day) return D.pool;
            D.poolDay = S.Data.day;
            D.pool.Clear();
            if (IsHouse)
            {
                foreach (var job in new[] { StaffJob.Dealer, StaffJob.Dealer, StaffJob.Dealer, StaffJob.Waiter, StaffJob.Cashier, StaffJob.Guard }) D.pool.Add(Seeker(job));
                var jobs = VenueStaff.JobsAt(this);
                for (int i = 0; i < 4; i++) D.pool.Add(Seeker(jobs[luck.Next(jobs.Length)]));
                return D.pool;
            }
            // Her gün en az bir ocakçı ve bir garson bulunur.
            for (int i = 0; i < VenueStaff.PoolSize; i++) D.pool.Add(Seeker(i switch { 0 => StaffJob.Hearth, 1 => StaffJob.Waiter, _ => (StaffJob)luck.Next(VenueStaff.CafeJobs) }));
            if (HasDen) foreach (var job in new[] { StaffJob.Dealer, StaffJob.Dealer, StaffJob.Lookout }) D.pool.Add(Seeker(job));
            if (HasPost) for (int i = 0; i < 2; i++) D.pool.Add(Seeker(StaffJob.Courier, PostLuck));
            return D.pool;
        }

        WorkerData Seeker(StaffJob job, Random dice = null)
        {
            var luck = dice ?? this.luck;
            int speed = 1 + Math.Min(luck.Next(5), luck.Next(5)), smile = 1 + Math.Min(luck.Next(5), luck.Next(5));
            string name;
            bool taken;
            do
            {
                name = VenueStaff.FirstName(job, luck) + " " + VenueStaff.Surnames[luck.Next(VenueStaff.Surnames.Length)];
                taken = false;
                foreach (var w in D.staff) taken |= w.name == name;
                foreach (var w in D.pool) taken |= w.name == name;
            } while (taken);
            return new WorkerData { name = name, job = (int)job, speed = speed, smile = smile, wage = WageFor(job, speed, smile) + luck.Next(5) * 10 - 20, face = luck.Next(1000) };
        }

        public static int WageFor(StaffJob job, int speed, int smile) =>
            (220 + speed * 110 + smile * 70) * (job switch { StaffJob.Manager => 180, StaffJob.Cook => 125, StaffJob.Cleaner => 75, StaffJob.Cashier => 90, StaffJob.Dealer => 140, StaffJob.Lookout => 85, StaffJob.Guard => 120, StaffJob.Eye => 130, StaffJob.Host => 150, _ => 100 }) / 100 / 10 * 10;

        public bool Hire(WorkerData who, out string reason)
        {
            reason = !D.pool.Contains(who) ? "Bu kişi başka iş bulmuş."
                : D.staff.Count >= MaxStaff ? $"Kadron dolu (en çok {MaxStaff} kişi)."
                : who.job == (int)StaffJob.Manager && HasJob(StaffJob.Manager) ? "Bir müdür yeter." : null;
            if (reason != null) return false;
            D.pool.Remove(who);
            who.since = S.Data.day;
            D.staff.Add(who);
            crew.Add(new Worker(who));
            return true;
        }

        public void Fire(WorkerData who)
        {
            D.staff.Remove(who);
            crew.RemoveAll(w =>
            {
                if (w.Data != who) return false;
                Drop(w);
                return true;
            });
        }

        public int DailyWages { get { int n = 0; foreach (var w in D.staff) n += w.wage; return n; } }

        // ---------- Döşeme ----------

        public bool BuyFace(DecorFace face, int style, out string reason)
        {
            var d = D.decor;
            int f = (int)face;
            reason = null;
            if ((d.owned[f] >> style & 1) == 0)
            {
                var it = DecorShop.Faces[f][style];
                if (!Pay(it.Price, $"{DecorShop.FaceNames[f]}: {it.Name}", out reason)) return false;
                d.owned[f] |= 1 << style;
            }
            if (d.style[f] != style) d.hue[f] = d.hue2[f] = -1;
            d.style[f] = style;
            return true;
        }

        public int TableCount { get { int n = 0; foreach (var i in D.decor.items) if (DecorShop.IsTable(i.id)) n++; return n; } }

        public bool CanBuyDecor(int id, out string reason)
        {
            reason = DecorShop.Items[id].Price == 0 ? "Bu satılmaz."
                : IsHouse && DecorShop.IsGamble(id) && GameTables >= MaxGameTables ? $"Burada en çok {MaxGameTables} masa döner. Yer açmak için büyüt."
                : IsHouse && DecorShop.IsMachine(id) && Machines >= MaxMachines ? $"Buraya en çok {MaxMachines} makine sığar."
                : DecorShop.IsGamble(id) && !HasDen && !IsHouse ? "Bu masa ancak gizli kata konur."
                : DecorShop.IsGamble(id) && !IsHouse && DenTables >= MaxDenTables ? $"Gizli kata en çok {MaxDenTables} masa sığar."
                : DecorShop.IsTable(id) && TableCount >= MaxTables ? $"Buraya en çok {MaxTables} masa sığar. Yer açmak için büyüt."
                : D.decor.items.Count >= (IsHouse ? MaxHouseDecor : MaxDecor) ? "Mekân tıklım tıklım. Önce bir şeyler kaldır."
                : S.Data.money < DecorShop.Items[id].Price ? "Paran yetmiyor." : null;
            return reason == null;
        }

        public const int MaxDecor = 120, MaxHouseDecor = 180;

        /// <summary>Alınan eşya verilen yere konur; yerin uygunluğunu çağıran denetler (DecorPlan.Fits).</summary>
        public bool BuyDecor(DecorItem item, out string reason)
        {
            if (!CanBuyDecor(item.id, out reason) || !Pay(DecorShop.Items[item.id].Price, DecorShop.Items[item.id].Name, out reason)) return false;
            D.decor.items.Add(item);
            SyncTables();
            return true;
        }

        /// <summary>Eşyayı yarı fiyatına geri verir. Müşterisi olan masa kaldırılamaz.</summary>
        public bool SellDecor(DecorItem item, out string reason)
        {
            reason = Busy(item) ? "Bu masada müşteri var." : DecorShop.Items[item.id].Price == 0 ? "Bu bir hatıra, satılmaz. Başka duvara asabilirsin." : null;
            if (reason != null || !D.decor.items.Remove(item)) return false;
            S.Note("Nakit");
            S.Data.money += DecorShop.Resale(item.id);
            Book(DecorShop.Resale(item.id));
            S.Note("Satılan eşya");
            SyncTables();
            return true;
        }

        public bool Busy(DecorItem item) { foreach (var t in tables) if (t.Item == item && t.Guests != null) return true; return false; }

        // ---------- Değer ----------

        /// <summary>Hacizde el konabilecek donanım ve eşyanın yarı değeri.</summary>
        public long SeizeWorth
        {
            get
            {
                long n = 0;
                for (int g = 0; g < VenueGear.All.Length; g++) if (HasGear(g)) n += VenueGear.All[g].Price / 2;
                foreach (var i in D.decor.items) n += DecorShop.Resale(i.id);
                return n;
            }
        }

        /// <summary>Borca karşılık bir parça alır: tek başına yeten en ucuz, yoksa en değerli. Para döner.</summary>
        internal int SeizeOne(long owed, out string name)
        {
            name = null;
            int best = 0, gear = -1;
            DecorItem item = null;
            bool Better(int v) => v > 0 && (best == 0 || (v >= owed ? best < owed || v < best : best < owed && v > best));
            for (int g = 0; g < VenueGear.All.Length; g++)
                if (HasGear(g) && Better(VenueGear.All[g].Price / 2)) { best = VenueGear.All[g].Price / 2; gear = g; }
            foreach (var i in D.decor.items)
                if (Better(DecorShop.Resale(i.id))) { best = DecorShop.Resale(i.id); item = i; gear = -1; }
            if (best == 0) return 0;
            if (item != null)
            {
                name = DecorShop.Items[item.id].Name;
                D.decor.items.Remove(item);
                SyncTables();
            }
            else
            {
                name = VenueGear.All[gear].Name;
                D.gear &= ~(1 << gear);
            }
            return best;
        }

        /// <summary>Mekâna yatırılan para: dükkân, büyütme, donanım ve eşya.</summary>
        public long Worth
        {
            get
            {
                long n = Spec.Price;
                for (int i = 0; i < Spec.Grow.Length; i++) if (Grown(i)) n += Spec.Grow[i].price;
                for (int g = 0; g < VenueGear.All.Length; g++) if (HasGear(g)) n += VenueGear.All[g].Price;
                foreach (var i in D.decor.items) n += DecorShop.Items[i.id].Price;
                return n;
            }
        }

        // ---------- Sabah ----------

        /// <summary>
        /// Günü kapatır: kasa hesaba geçer, yevmiyeler ödenir, pazartesiyse kira ve faturalar kesilir. Parasını
        /// alamayan işçi gider; iki hafta ödenmeyen kira kepengi indirir.
        /// </summary>
        internal void Morning(bool monday)
        {
            Empty();
            NightOver();
            if (IsHouse) HouseMorning();
            long sales = D.today.sales;
            EmptyTill();
            var book = D.today;
            for (int i = D.staff.Count - 1; i >= 0; i--)
            {
                var w = D.staff[i];
                if (w.since == S.Data.day) continue; // bu sabah değil, bugün işe başladı
                if (S.Data.money < w.wage)
                {
                    if (IsHouse) continue; // kumarhanede yevmiye beklenir, kimse kapıyı çarpmaz
                    if (w.bond >= LoyalBond)
                    {
                        Bind(w, -20);
                        book.notes.Add($"{w.name} yevmiyesini alamadı ama seni yarı yolda bırakmadı.");
                        continue;
                    }
                    book.notes.Add($"{w.name} yevmiyesini alamayınca işi bıraktı.");
                    Fire(w);
                    continue;
                }
                Spend(w.wage, "Yevmiyeler");
                book.wages += w.wage;
            }
            if (monday)
            {
                D.rentDue += Shop.Rent + Spec.Bills;
                if (S.Data.money >= D.rentDue)
                {
                    book.notes.Add($"Kira ve faturalar ödendi: {D.rentDue:N0}.");
                    PayRent();
                }
                else if (IsHouse) book.notes.Add("Faturalar kasa dolunca ödenecek.");
                else
                {
                    D.rentLate++;
                    book.notes.Add(Sealed ? "Kira iki haftadır ödenmedi, kepenk indirildi." : "Kiraya para yetmedi. Haftaya da ödenmezse kepenk iner.");
                }
            }
            CollectTabs(book);
            CrewMorning(book);
            ShareOut();
            if (IsHouse) HouseReviews(book.guests);
            D.earned += sales + book.den + book.house + book.slots - book.wages - book.spent - book.fines;
            D.last = book;
            D.today = new DayBook { ratingWas = (int)D.rating };
            D.day = S.Data.day;
            D.pot = 0;
            D.dirt = Math.Max(0, D.dirt - (HasJob(StaffJob.Cleaner) ? 60 : 0));
            if (Sealed || !RunsAlone) D.open = false;
            if (IsHouse) { PlanHouse(); return; }
            PlanTrouble();
            PlanStar();
        }

        /// <summary>Kira iki haftadır ödenmedi: ödenene kadar açılamaz.</summary>
        public bool Sealed => D.rentLate >= 2;

        public bool PayRent()
        {
            if (D.rentDue == 0 || S.Data.money < D.rentDue) return false;
            Spend(D.rentDue, "Dükkân kirası ve faturalar");
            D.rentDue = D.rentLate = 0;
            return true;
        }

        /// <summary>Günün özeti, telefona gelen mesajın metni.</summary>
        public string Report()
        {
            var b = D.last;
            if (b.guests == 0 && b.wages == 0 && b.notes.Count == 0) return null;
            if (IsHouse)
            {
                string night = b.guests == 0 ? "Dün kapı kapalıydı." : $"Dün {b.guests} misafir oynadı. Masalar {b.house:N0}, makineler {b.slots:N0} bıraktı.";
                if (b.wages > 0) night += $" Yevmiyeler {b.wages:N0}.";
                foreach (var n in b.notes) night += " " + n;
                return night;
            }
            string text = b.guests == 0 ? "Dün kimse gelmedi." : $"Dün {b.guests} müşteri geldi, {b.served} sipariş çıktı. Ciro {b.sales:N0}.";
            if (b.lost > 0) text += $" {b.lost} kişi beklemekten kalkıp gitti.";
            if (b.turned > 0) text += $" {b.turned} grup boş masa bulamadı.";
            int worst = -1;
            for (int i = 0; i < b.missed.Length; i++) if (b.missed[i] > 2 && (worst < 0 || b.missed[i] > b.missed[worst])) worst = i;
            if (worst >= 0) text += $" {VenueMenu.All[worst].Name} bittiği için {b.missed[worst]} kişi başka şey istedi.";
            if (b.posts > 0) text += $" Evlere {b.posts} paket gitti.";
            if (b.den != 0) text += b.den > 0 ? $" Gizli kat {b.den:N0} bıraktı." : $" Gizli kat {-b.den:N0} zarar etti.";
            if (b.wages > 0) text += $" Yevmiyeler {b.wages:N0}.";
            foreach (var n in b.notes) text += " " + n;
            return text;
        }
    }
}
