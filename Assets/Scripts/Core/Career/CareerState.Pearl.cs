using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Siyah İnci'nin sokaktaki adamı: semtin tezgâhını bekler, yolda mal ister, sıkışınca yumruğunu konuşturur.</summary>
    public readonly struct PearlMan
    {
        public readonly string Name, Line;
        public readonly float X, Z, Yaw;
        public readonly int Style, Hair, Level;   // Level 0–4: yumruğunun sertliği
        public PearlMan(string name, float x, float z, float yaw, int style, int level, string line) { (Name, X, Z, Yaw, Style, Level, Line) = (name, x, z, yaw, style, level, line); Hair = 0; }
    }

    [Serializable]
    public sealed class PearlData
    {
        public int day = -1;                                 // şehre yayıldığı gün (-1: daha yayılmadı)
        public int[] grip = new int[0], shut = new int[0];   // semtteki ağırlığı 0–100; tezgâhı bu güne kadar kapalı
        public int lured;                                    // aklını çeldiği müşteriler, bit bit
        public int tollDay = -1, offerDay = -1, haggleDay = -1;
        public int cut;                                      // anlaşmadaki payı, yüzde; 0: anlaşma yok
        public bool offered, done;                           // masada bekleyen teklif; şehri bıraktı
        public int fights, wins;
        public int snitchDay = -1, grudge;                   // en son ne zaman ihbar edildi; ödenmemiş hınç
        public long paid;                                    // anlaşmayla verilen toplam
    }

    // Siyah İnci şehre yayılır: semtlere tezgâh kurar, müşteri çeler, yolda mal ister, anlaşma teklif eder. Elden satış ve kazanılan
    // yumruk kavgası semtteki ağırlığını kırar; beş semtte de tutunamazsa şehri bırakır.
    public sealed partial class CareerState
    {
        public const int PearlFame = 15, PearlSold = 25, PearlStand = 25, PearlLure = 40, PearlGone = 10, PearlCut = 20, PearlLess = 10, PearlPrize = 25, TollLeast = 4, SnitchGrip = 15;

        /// <summary>Quarter sırasıyla semtlerdeki adamları ve tezgâhlarının yeri.</summary>
        public static readonly PearlMan[] PearlMen =
        {
            new PearlMan("Çakal Nuri", RichCity.Home - 5.3f, 34, 90, 5, 0, "Burası artık İnci'nin sokağı. Sen git evinde kaynat, evinde iç."),
            new PearlMan("Kısa Tayfun", RichCity.HillX - 9, RichCity.HillZ - 5.4f, 0, 6, 1, "Yokuşu çıkan yorulur, yorulan bizden alır. Sen niye çıkıyorsun?"),
            new PearlMan("Kantar Sabri", 82, RichCity.DepotZ - 5.6f, 180, 3, 2, "Tartı bende, söz bende. Malının gramını bile bilirim."),
            new PearlMan("Kadife Ferit", 96, RichCity.South + 5.4f, 180, 4, 4, "Altın Cadde'de iki çeşit esnaf olur: bizimkiler ve gidenler."),
            new PearlMan("Dalga Metin", 26, RichCity.Coast - 5.2f, 0, 1, 3, "Deniz bizim, kordon bizim, martılar bile bizim. Simit atacaksan izin al."),
        };
        static readonly int[] PearlFirst = { 12, 14, 18, 40, 30 };

        PearlData Pearls
        {
            get
            {
                var p = Data.pearl ??= new PearlData();
                Fill(ref p.grip, QuarterCount);
                Fill(ref p.shut, QuarterCount);
                return p;
            }
        }

        public bool PearlOn => Pearls.day >= 0 && !Pearls.done;
        public bool PearlDone => Pearls.done;
        public int Grip(Quarter q) => PearlOn ? Pearls.grip[(int)q] : 0;
        /// <summary>Tezgâhı bugün semtte açık mı?</summary>
        public bool StandOpen(Quarter q) => PearlOn && Pearls.grip[(int)q] >= PearlStand && Pearls.shut[(int)q] < Data.day;
        /// <summary>Tezgâhı devrildiyse yeniden açılacağı gün, değilse 0.</summary>
        public int StandBack(Quarter q) => PearlOn && Pearls.shut[(int)q] >= Data.day ? Pearls.shut[(int)q] + 1 : 0;
        public int PearlWins => Pearls.wins;
        public bool Dealt => PearlOn && Pearls.cut > 0;
        public int DealCut => Dealt ? Pearls.cut : 0;
        public long DealPaid => Pearls.paid;
        public bool PearlOffer => PearlOn && Pearls.offered && !Dealt;

        // Ucuz tezgâhın yanında mal o kadar pahalıya gitmez, satıcı da yavaşlar.
        float PearlWorth(Quarter q) => StandOpen(q) ? 1 - Pearls.grip[(int)q] * .0010f : 1;
        float PearlPace(Quarter q) => StandOpen(q) ? 1 - Pearls.grip[(int)q] * .0035f : 1;

        // Semtte satılan her mal onun ağırlığını kırar.
        void Squeeze(Quarter q, int by)
        {
            if (!PearlOn || by <= 0) return;
            Pearls.grip[(int)q] = Math.Max(0, Pearls.grip[(int)q] - by);
        }

        void PearlMorning()
        {
            var p = Pearls;
            if (p.done) return;
            if (p.day < 0)
            {
                if (Data.fame < PearlFame || HandSold < PearlSold) return;
                p.day = Data.day;
                for (int q = 0; q < QuarterCount; q++) p.grip[q] = PearlFirst[q];
                Receive(Venue.RivalName, "Elden mal satıyormuşsun, kulağımıza geldi. Bu şehirde şeker de bizim, çay da bizim. Tezgâhlar bu sabah açılıyor, haberin olsun.");
                return;
            }
            bool all = true;
            foreach (int g in p.grip) all &= g < PearlGone;
            foreach (var v in Venues) if (v.IsHouse && v.H.bought) all = true;
            if (all) { PearlLeaves(); return; }
            if (Dealt) return;
            for (int q = 0; q < QuarterCount; q++)
            {
                var area = (Quarter)q;
                if (p.shut[q] >= Data.day || Sway(area) >= 75) continue;
                int was = p.grip[q];
                p.grip[q] = Math.Min(100, was + (Turf.busy[q] >= Data.day - 1 ? 2 : 4));
                if (was < PearlStand && p.grip[q] >= PearlStand) Receive(Venue.RivalName, $"{QuarterNames[q]} semtine de tezgâh kurduk. Kolay gelsin demeye uğrarsın artık.");
            }
            var dice = new Random(Data.day * 6271 + 5);
            LureOne(dice);
            if (Data.day >= p.day + 3 && Data.day >= p.offerDay + 5)
            {
                (p.offerDay, p.offered) = (Data.day, true);
                Receive(Venue.RivalName, $"Kavga ikimize de zarar. Satıcılarının topladığının yüzde {PearlCut}'sini ver, yolunu kesmeyelim, müşterine karışmayalım. Tezgâhlardan birine uğra, konuşalım.");
            }
        }

        void PearlLeaves()
        {
            var p = Pearls;
            (p.done, p.lured, p.cut, p.offered) = (true, 0, 0, false);
            AddFame(PearlPrize);
            Receive(Venue.RivalName, $"Tamam, bu şehir senin. Tezgâhları topladık, kimsenin yolunu da kesmeyiz artık. (+{PearlPrize} ün)");
        }

        // ---------- Müşteri çelme ----------

        public bool Lured(int buyer) => PearlOn && (Pearls.lured >> buyer & 1) == 1;
        public int LuredCount => PearlOn ? CountTrips(Pearls.lured) : 0;

        // Her sabah en çok bir müşteri: ağırlığı kırk olan semtte, hatırı altmışın altında olanlardan.
        void LureOne(Random dice)
        {
            if (LuredCount >= 3 || dice.Next(100) >= 45) return;
            var weak = new List<int>();
            for (int i = 0; i < BuyerCount; i++)
                if (Knows(i) && !Lured(i) && Regard(i) < 60 && StandOpen(QuarterOf(i)) && Grip(QuarterOf(i)) >= PearlLure && OrderOf(i) == null) weak.Add(i);
            if (weak.Count == 0) return;
            Lure(weak[dice.Next(weak.Count)]);
        }

        public void Lure(int buyer)
        {
            if (!PearlOn || Lured(buyer)) return;
            Pearls.lured |= 1 << buyer;
            Shoppers.orders.RemoveAll(o => o.buyer == buyer);
            Receive(Buyers[buyer].Name, "Bu aralar Siyah İnci'den alıyorum, kusura bakma. Hem ucuz hem köşe başında. Yeni bir şey yaparsan tattır, bakarız.");
        }

        /// <summary>Çelinen müşteriye bir paket ikram edilir; sever ve dönerse 1, dönmezse 0, verilemezse −1.</summary>
        public int WinBack(int buyer, int recipe, int grade, float roll)
        {
            var p = Carried(recipe, grade);
            if (!Running || p == null || !Lured(buyer) || Patience(buyer) <= 0) return -1;
            float m = Match(buyer, p);
            Learn(buyer, Craft.book[recipe].trips);
            TakeCarried(recipe, grade, 1);
            if (roll >= .45f + m * .8f) { Shoppers.tries[buyer] = 0; return 0; }
            Return(buyer);
            Spread(QuarterOf(buyer), 3);
            return 1;
        }

        void Return(int buyer)
        {
            Pearls.lured &= ~(1 << buyer);
            Warm(buyer, 6);
        }

        // ---------- Yolda mal isteme ----------

        /// <summary>Tezgâhı açık semtte, çantası dolu yürüyenin yolu günde bir kez kesilir.</summary>
        public bool TollDue(Quarter q) => StandOpen(q) && !Dealt && Pearls.tollDay != Data.day && CarryCount >= TollLeast;
        public void TollAsked() => Pearls.tollDay = Data.day;
        /// <summary>İstediği paket: çantanın üçte biri.</summary>
        public int TollPacks => (CarryCount + 2) / 3;
        public int TollPrice
        {
            get
            {
                float worth = 0;
                foreach (var p in Craft.bag) worth += PackPrice(p) * p.count;
                return Math.Max(50, (int)Math.Round(worth * .22f / 10) * 10);
            }
        }
        public int TollOdds => Math.Min(70, 25 + 8 * Title);

        /// <summary>Çantanın üçte birini bırakır: önce en kalabalık mal. Dönen: giden paket.</summary>
        public int GiveToll(Quarter q)
        {
            int left = TollPacks, gone = left;
            while (left > 0 && Craft.bag.Count > 0)
            {
                var most = Craft.bag[0];
                foreach (var p in Craft.bag) if (p.count > most.count) most = p;
                int n = Math.Min(left, Math.Max(1, (most.count + 1) / 2));
                TakeCarried(most.recipe, most.grade, n);
                left -= n;
            }
            Pearls.grip[(int)q] = Math.Min(100, Pearls.grip[(int)q] + 2);
            return gone - left;
        }

        public bool PayToll(Quarter q)
        {
            int price = TollPrice;
            if (!Running || Data.money < price) return false;
            Note("Nakit");
            Data.money -= price;
            Note("Siyah İnci'ye verilen");
            Pearls.grip[(int)q] = Math.Min(100, Pearls.grip[(int)q] + 2);
            return true;
        }

        // ---------- Anlaşma ----------

        public bool CanHaggle => PearlOffer && Pearls.haggleDay != Data.day;
        /// <summary>Anlaşma: satıcıların hesabından pay alır, karşılığında büyümez, yol kesmez, müşteri çelmez.</summary>
        public bool TakeDeal(int cut = PearlCut)
        {
            if (!PearlOffer) return false;
            (Pearls.cut, Pearls.offered) = (cut, false);
            for (int i = 0; i < BuyerCount; i++) if (Lured(i)) Return(i);
            return true;
        }
        /// <summary>Pazarlık: tutarsa pay yarıya iner, tutmazsa teklif masada kalır ama o gün bir daha sorulmaz.</summary>
        public bool Haggle(float roll)
        {
            if (!CanHaggle) return false;
            Pearls.haggleDay = Data.day;
            return roll * 100 < TollOdds && TakeDeal(PearlLess);
        }
        public void RefuseDeal() => Pearls.offered = false;
        public void BreakDeal()
        {
            if (!Dealt) return;
            Pearls.cut = 0;
            Pearls.offerDay = Data.day;
            for (int q = 0; q < QuarterCount; q++) Pearls.grip[q] = Math.Min(100, Pearls.grip[q] + 8);
        }
        long DealShare(long got)
        {
            long cut = got * DealCut / 100;
            Pearls.paid += cut;
            return got - cut;
        }

        // ---------- İhbar ----------

        /// <summary>Onların malı da yasak: günde bir kez, açık bavulun sahibi polisle kaçırılabilir.</summary>
        public bool CanSnitch(Quarter q) => StandOpen(q) && Pearls.snitchDay != Data.day;
        /// <summary>İhbar: satıcı o gün dönmez, semtteki ağırlığı kırılır; anlaşma varsa bozulur ve hınç birikir.</summary>
        public bool Snitch(Quarter q)
        {
            if (!CanSnitch(q)) return false;
            BreakDeal();
            Pearls.snitchDay = Data.day;
            Pearls.grudge = Math.Min(3, Pearls.grudge + 1);
            Pearls.grip[(int)q] = Math.Max(0, Pearls.grip[(int)q] - SnitchGrip);
            Pearls.shut[(int)q] = Data.day;
            return true;
        }
        public int Grudge => PearlOn ? Pearls.grudge : 0;

        // ---------- Yumruk kavgası ----------

        /// <summary>
        /// Kavganın sonu. Kazanınca tezgâh devrilir ve üç gün kapalı kalır, semtteki çelinen müşteriler döner, tezgâhın parası alınır;
        /// kavga geçilmişse kazanç yarıdır, tezgâh ertesi gün açılır. Kaybedince çantanın üçte biri gider.
        /// </summary>
        public (int money, int packs) Brawl(Quarter q, bool won, bool skipped)
        {
            var p = Pearls;
            BreakDeal();
            p.fights++;
            if (!won) return (0, GiveToll(q));
            p.wins++;
            int i = (int)q, loot = (120 + PearlMen[i].Level * 70 + p.grip[i] * 4) / (skipped ? 2 : 1) / 10 * 10;
            p.grip[i] = Math.Max(0, p.grip[i] - (skipped ? 18 : 35));
            p.shut[i] = Data.day + (skipped ? 0 : 2);
            for (int b = 0; b < BuyerCount; b++) if (Lured(b) && QuarterOf(b) == q) Return(b);
            foreach (var v in Venues) if (v.IsHouse) v.H.rival = Math.Max(0, v.H.rival - 3);
            Note("Nakit");
            Data.money += loot;
            Note("Siyah İnci'nin tezgâhı");
            if (!skipped) AddFame(1);
            return (loot, 0);
        }
        /// <summary>Kavgayı geçenin kazanma olasılığı, yüzde.</summary>
        public int BrawlOdds(Quarter q) => Math.Max(30, 70 - PearlMen[(int)q].Level * 9 + Math.Min(12, Pearls.wins * 2));
    }
}
