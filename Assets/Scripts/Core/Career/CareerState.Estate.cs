using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Oturulabilen evler. Flat, kariyerin başladığı üçüncü kattır; satılmaz, eşyası orada kalır.</summary>
    public enum HomeKind { Flat, Small, Garden, Villa }

    /// <summary>Emlakçıdan devralınan işyerleri: müdürü işletir, kazancı kasada birikir.</summary>
    public enum FirmKind { Cabs, Station, Gallery }

    [Serializable]
    public sealed class FirmData
    {
        public int kind, level, bought;
        public long till, earned;          // kasada bekleyen ve bugüne kadar toplanan
        public int last;                   // dünkü ciro
        public int trouble, until;         // 0: yok, yoksa arıza + 1 ve kendiliğinden düzeleceği gün
    }

    [Serializable]
    public sealed class EstateData
    {
        public List<int> homes = new List<int>();
        public List<FirmData> firms = new List<FirmData>();
        public int living;                 // HomeKind: sabah gözünü açtığın ev
        public int snack = -1, wash = -1;  // dolaptan yenen ve yıkanılan son gün
        public int party = -99;            // villadaki son davet
    }

    public sealed class HomeSpec
    {
        public readonly string Name, Note;
        public readonly long Price;
        public readonly int Fame, Daily;   // alınca ve her sabah gelen ün
        public readonly RichCity.Place Spot;
        public readonly string[] Perks;
        public HomeSpec(string name, long price, int fame, int daily, RichCity.Place spot, string note, params string[] perks) =>
            (Name, Price, Fame, Daily, Spot, Note, Perks) = (name, price, fame, daily, spot, note, perks);
    }

    public sealed class FirmSpec
    {
        public readonly string Name, Manager, Note, Perk;
        public readonly long Price;
        public readonly int Daily;         // sıradan bir günün kazancı
        public readonly RichCity.Place Spot;
        public readonly string[] Upgrades, Troubles;
        public FirmSpec(string name, string manager, long price, int daily, RichCity.Place spot, string note, string perk, string[] upgrades, string[] troubles) =>
            (Name, Manager, Price, Daily, Spot, Note, Perk, Upgrades, Troubles) = (name, manager, price, daily, spot, note, perk, upgrades, troubles);
    }

    // Emlak: evler (yatılan ev oturulan evdir), satılık işyerleri, kasaları ve arızaları.
    public sealed partial class CareerState
    {
        public const int TillDays = 3;             // kasa bu kadar günlük kazançla dolar, fazlası işlemez
        public const float CourierCut = .10f;      // kasayı telefonla getirtene
        public const int TroubleDays = 3, TroubleOdds = 9; // arıza kendiliğinden bu kadar günde geçer; her sabah yüzde kaç çıkar
        public const int PartyPrice = 8000, PartyFame = 15, PartyDays = 7;
        public const int Agency = 70;              // emlakçı geri alırken yüzde kaç verir

        /// <summary>HomeKind sırası.</summary>
        public static readonly HomeSpec[] Homes =
        {
            new HomeSpec("Eski daire", 0, 0, 0, RichCity.Place.Home, "Üçüncü kat, akan musluk, sağlam komşular. Her şey burada başladı."),
            new HomeSpec("Küçük Ev", 90000, 10, 1, RichCity.Place.Small, "Fener Yolu'nda tek katlı, erik ağaçlı. Sahibi köye dönüyor, eşyası da kalıyor.",
                "Sabah 07.00'de dinlenmiş kalkarsın", "Dolapta her gün bedava bir öğün", "Kapının önünde bir araçlık yer", "Her sabah +1 ün"),
            new HomeSpec("Bahçeli Ev", 450000, 25, 2, RichCity.Place.Garden, "Verandalı, şömineli, bahçesinde hamak. Komşular daha taşınmadan börek getirmiş.",
                "Sabah 07.00'de dinlenmiş kalkarsın", "Dolapta her gün bedava bir öğün", "Garajında üç araçlık yer", "Her sabah +2 ün"),
            new HomeSpec("Boğaz Villası", 3000000, 60, 4, RichCity.Place.Villa, "Sahil Yolu'nun ucunda, havuzu denize bakar. Piyanosu bile akortlu.",
                "Sabah 07.00'de dinlenmiş kalkarsın", "Dolapta her gün bedava bir öğün", "Avlusunda dört araçlık yer", "Haftada bir davet: +15 ün", "Her sabah +4 ün"),
        };

        /// <summary>FirmKind sırası.</summary>
        public static readonly FirmSpec[] Firms =
        {
            new FirmSpec("Taksi Durağı", "Kâhya Rıza", 180000, 4500, RichCity.Place.Cabs, "On iki plaka, bir çardak, hiç susmayan bir telsiz. Yağmurlu günde kasa dolup taşar.",
                "Taksi sana bedava, mesaide durak payı kesilmez", new[] { "Üç yeni plaka", "Telefonla çağrı merkezi" },
                new[] { "Üç taksi aynı gün sanayiye çekildi", "Telsiz bozuldu, şoförler birbirini bulamıyor" }),
            new FirmSpec("Benzinlik", "Pompacı Sefa", 400000, 10500, RichCity.Place.Station, "Dört pompa, bir market, yirmi dört saat açık. Fener Yolu'ndan geçen buraya uğrar.",
                "Kendi depon bedava dolar", new[] { "Araba yıkama", "Markete fırın" },
                new[] { "İki pompa su kaçırıyor, kapandı", "Marketin dolabı bozuldu, içecekler ısındı" }),
            new FirmSpec("Altın Galeri", "Galerici Selin", 900000, 24000, RichCity.Place.Gallery, "Cam salon, döner tablalar, espresso. Hafta sonu müşterisi cüzdanıyla gelir.",
                "Galerideki arabalar sana %15 indirimli", new[] { "Deneme sürüşü pisti", "Yurt dışından siparişler" },
                new[] { "Döner tablanın motoru yandı", "Gümrükte bekleyen arabalar gecikti" }),
        };

        EstateData Estate => Data.estate ??= new EstateData();

        // ---------- Evler ----------

        public bool OwnsHome(HomeKind kind) => kind == HomeKind.Flat || Estate.homes.Contains((int)kind);
        public HomeKind Living => OwnsHome((HomeKind)Estate.living) ? (HomeKind)Estate.living : HomeKind.Flat;
        /// <summary>Uyanılan evin semti: yeni evlerin üçü de Fener tarafındadır.</summary>
        public CareerPlace HomePlace => Living == HomeKind.Flat ? CareerPlace.Home : RichCity.Spots[(int)Homes[(int)Living].Spot].District;

        public bool BuyHome(HomeKind kind, out string why)
        {
            var h = Homes[(int)kind];
            why = !Running ? "Kariyer bitti." : OwnsHome(kind) ? $"{h.Name} zaten senin." : Data.money < h.Price ? $"{h.Name} için {h.Price - Data.money:N0} daha lazım." : null;
            if (why != null) return false;
            Note("Nakit");
            Data.money -= h.Price;
            Note(h.Name);
            Estate.homes.Add((int)kind);
            if ((int)kind > Estate.living) Estate.living = (int)kind;
            AddFame(h.Fame);
            RecordScore();
            return true;
        }

        public bool MoveTo(HomeKind kind)
        {
            if (!OwnsHome(kind) || Living == kind) return false;
            Estate.living = (int)kind;
            return true;
        }

        public static long Resale(HomeKind kind) => Homes[(int)kind].Price * Agency / 100;

        public bool SellHome(HomeKind kind)
        {
            if (!Running || kind == HomeKind.Flat || !Estate.homes.Remove((int)kind)) return false;
            Note("Nakit");
            Data.money += Resale(kind);
            Note("Ev satışı");
            if (Estate.living == (int)kind) Estate.living = 0;
            return true;
        }

        /// <summary>Oturulan evin dolabı: günde bir öğün bedava.</summary>
        public bool SnackReady => Estate.snack != Data.day;
        public bool Snack()
        {
            if (!SnackReady) return false;
            Estate.snack = Data.day;
            Take(40, 25, 0);
            return true;
        }

        /// <summary>Banyo: günde bir kez ayıltır, akşamdan kalmalığı geçirir.</summary>
        public bool WashReady => Estate.wash != Data.day;
        public bool Wash()
        {
            if (!WashReady) return false;
            Estate.wash = Data.day;
            Take(0, 0, -25);
            Needs.hangover = false;
            return true;
        }

        public bool CanParty(out string why)
        {
            int left = Estate.party + PartyDays - Data.day;
            why = !Running || !OwnsHome(HomeKind.Villa) ? "Davet villada verilir."
                : left > 0 ? $"Komşular daha geçen davetin yorgunu. {left} gün sonra."
                : Data.minute < 18 * 60 ? "Davet akşam verilir: 18.00'den sonra."
                : Data.money < PartyPrice ? $"Davet {PartyPrice:N0} tutar." : null;
            return why == null;
        }

        /// <summary>Villada davet: haftada bir, akşam. Saat iki saat ilerler.</summary>
        public bool Party(out string why)
        {
            if (!CanParty(out why)) return false;
            Note("Nakit");
            Data.money -= PartyPrice;
            Note("Villada davet");
            Estate.party = Data.day;
            AddFame(PartyFame);
            Take(50, 40, 0);
            Spent(120);
            return true;
        }

        // ---------- İşyerleri ----------

        public FirmData FirmOf(FirmKind kind) => Estate.firms.Find(f => f.kind == (int)kind);
        public IReadOnlyList<FirmData> OwnFirms => Estate.firms;

        public bool BuyFirm(FirmKind kind, out string why)
        {
            var f = Firms[(int)kind];
            why = !Running ? "Kariyer bitti." : FirmOf(kind) != null ? $"{f.Name} zaten senin." : Data.money < f.Price ? $"{f.Name} için {f.Price - Data.money:N0} daha lazım." : null;
            if (why != null) return false;
            Note("Nakit");
            Data.money -= f.Price;
            Note(f.Name);
            Estate.firms.Add(new FirmData { kind = (int)kind, bought = Data.day });
            AddFame(15 + 10 * (int)kind);
            RecordScore();
            return true;
        }

        /// <summary>Sıradan bir günün kazancı: her geliştirme yüzde otuz ekler.</summary>
        public static int DailyOf(FirmKind kind, int level) => (int)(Firms[(int)kind].Daily * (1 + .3f * level)) / 50 * 50;
        public static long TillLimit(FirmData f) => (long)DailyOf((FirmKind)f.kind, f.level) * TillDays;
        public static long UpgradePrice(FirmData f) => Firms[f.kind].Price / 4;
        public static long Resale(FirmData f) => (Firms[f.kind].Price + UpgradePrice(f) * f.level) * Agency / 100;
        public static int FixPrice(FirmData f) => DailyOf((FirmKind)f.kind, f.level) / 2 / 50 * 50;
        public static string TroubleOf(FirmData f) => f.trouble == 0 ? null : Firms[f.kind].Troubles[(f.trouble - 1) % Firms[f.kind].Troubles.Length];

        /// <summary>O günün işi: yağmurda taksi, hafta sonu galeri kazanır; siste herkes evindedir.</summary>
        public static float Trade(FirmKind kind, int day)
        {
            var sky = CitySkies.Of(day);
            bool weekend = day % 7 >= 5;
            return kind switch
            {
                FirmKind.Cabs => sky == CitySkies.Kind.Rain ? 1.45f : sky == CitySkies.Kind.Fog ? .85f : 1,
                FirmKind.Station => weekend ? 1.2f : sky == CitySkies.Kind.Fog ? .8f : 1,
                _ => weekend ? 1.6f : .85f
            };
        }

        // Her sabah dünkü ciro kasaya girer; dolu kasa fazlasını almaz.
        void EstateMorning()
        {
            foreach (var f in Estate.firms)
            {
                var kind = (FirmKind)f.kind;
                var spec = Firms[f.kind];
                int seed = unchecked(Data.day * 7919 + f.kind * 104729 + (int)(f.earned % 9973));
                var r = new Random(seed);
                if (f.trouble > 0 && Data.day >= f.until) f.trouble = 0;
                float luck = .85f + .3f * (float)r.NextDouble();
                f.last = (int)(DailyOf(kind, f.level) * Trade(kind, Data.day - 1) * luck * (f.trouble > 0 ? .5f : 1)) / 10 * 10;
                bool full = f.till >= TillLimit(f);
                f.till = Math.Min(TillLimit(f), f.till + f.last);
                if (!full && f.till >= TillLimit(f)) Receive(spec.Manager, $"Patron, {spec.Name} kasası doldu: {f.till:N0}. Gel al, fazlasını koyacak yer yok.");
                if (f.trouble == 0 && Data.day > f.bought + 2 && r.Next(100) < TroubleOdds)
                {
                    f.trouble = 1 + r.Next(spec.Troubles.Length);
                    f.until = Data.day + TroubleDays;
                    Receive(spec.Manager, $"Patron, {spec.Troubles[f.trouble - 1]}. {FixPrice(f):N0} verirsen bugün hallederim, yoksa üç gün yarım çalışırız.");
                }
            }
        }

        /// <summary>Kasayı alır. remote: telefonla istenirse yüzde onu yol ve komisyon.</summary>
        public long CollectTill(FirmData f, bool remote)
        {
            if (!Running || f.till <= 0) return 0;
            long pay = remote ? f.till - (long)(f.till * CourierCut) : f.till;
            Note("Nakit");
            Data.money += pay;
            Note(Firms[f.kind].Name + " kasası");
            f.till = 0;
            f.earned += pay;
            return pay;
        }

        public bool FixFirm(FirmData f)
        {
            int price = FixPrice(f);
            if (!Running || f.trouble == 0 || Data.money < price) return false;
            Note("Nakit");
            Data.money -= price;
            Note("Arıza");
            f.trouble = 0;
            return true;
        }

        public bool UpgradeFirm(FirmData f)
        {
            if (!Running || f.level >= Firms[f.kind].Upgrades.Length || Data.money < UpgradePrice(f)) return false;
            Note("Nakit");
            Data.money -= UpgradePrice(f);
            Note(Firms[f.kind].Upgrades[f.level]);
            f.level++;
            return true;
        }

        public bool SellFirm(FirmData f)
        {
            if (!Running || !Estate.firms.Remove(f)) return false;
            Note("Nakit");
            Data.money += Resale(f) + f.till;
            Note("İşyeri satışı");
            return true;
        }

        /// <summary>Evlerin ve işyerlerinin satış değeri.</summary>
        public long EstateWorth
        {
            get
            {
                long n = 0;
                foreach (int h in Estate.homes) n += Resale((HomeKind)h);
                foreach (var f in Estate.firms) n += Resale(f) + f.till;
                return n;
            }
        }

        // Haciz: önce işyeri, sonra ev; borcu kapatan en ucuzu, yoksa en pahalısı. Dönen: alınanın adı.
        string SeizeEstate()
        {
            FirmData firm = null;
            foreach (var f in Estate.firms) if (firm == null || Better(Resale(f) + f.till, Resale(firm) + firm.till)) firm = f;
            if (firm != null) { SellFirm(firm); return Firms[firm.kind].Name; }
            int home = 0;
            foreach (int h in Estate.homes) if (home == 0 || Better(Resale((HomeKind)h), Resale((HomeKind)home))) home = h;
            if (home == 0) return null;
            SellHome((HomeKind)home);
            return Homes[home].Name;

            bool Better(long value, long best) => value >= Data.owed ? best < Data.owed || value < best : best < Data.owed && value > best;
        }

        // ---------- Sahibine kolaylık ----------

        /// <summary>Benzinin litresi: istasyon kendininse bedava.</summary>
        public int Litre => FirmOf(FirmKind.Station) != null ? 0 : LitrePrice;
        /// <summary>Durağın mesaide kestiği pay.</summary>
        public float CabShare => FirmOf(FirmKind.Cabs) != null ? 0 : CabCut;
        /// <summary>Aracın sana fiyatı: galeri kendininse sıfır arabalar yüzde on beş ucuz.</summary>
        public int RidePrice(int model)
        {
            var m = RideModels[model];
            return m.Lux && FirmOf(FirmKind.Gallery) != null ? (int)(m.Price * .85f) / 100 * 100 : m.Price;
        }
    }
}
