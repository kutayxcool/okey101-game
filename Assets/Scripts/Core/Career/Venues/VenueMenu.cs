namespace Okey.Core.Career
{
    /// <summary>Bir siparişin hazırlandığı yer. Dolap, camekân ve tatlı vitrininden herkes alır; mutfak, döner, fırın ve ızgara aşçı ister.</summary>
    public enum Station { Hearth, Fridge, Case, Kitchen, Spit, Hookah, Sweets, Oven, Grill }

    public readonly struct MenuItem
    {
        public readonly string Name;
        public readonly Station At;
        public readonly int Gear;          // gereken donanım (VenueGear.All sırası), -1: baştan var
        public readonly int Cost, Price;   // toptancı fiyatı ve semtin alıştığı satış fiyatı
        public readonly float Minutes;     // işçinin hazırlama süresi
        public readonly int Wish;          // ne kadar istendiği
        public readonly float Hold;        // oyuncunun elle hazırlarken tuşu basılı tuttuğu saniye
        public readonly int Kind;          // hangi mekândan başlayarak satılır (0 kıraathane, 1 kahvehane)

        public MenuItem(string name, Station at, int gear, int cost, int price, float minutes, int wish, float hold, int kind = 0)
        {
            Name = name; At = at; Gear = gear; Cost = cost; Price = price; Minutes = minutes; Wish = wish; Hold = hold; Kind = kind;
        }

        public bool NeedsCook => At is Station.Kitchen or Station.Spit or Station.Oven or Station.Grill;
        public bool NeedsPower => NeedsCook || Gear is VenueGear.Brewer or VenueGear.Juicer;
        /// <summary>Hazır durur: kimse pişirmez, garson raftan alır.</summary>
        public bool OffShelf => At is Station.Fridge or Station.Case or Station.Sweets;
        public bool Hot => At is Station.Hearth or Station.Kitchen or Station.Oven or Station.Grill && Gear != VenueGear.Juicer;
    }

    /// <summary>Kıraathanenin ve kahvehanenin menüsü. Sıra kayıt biçimidir: yeni kalem sona eklenir.</summary>
    public static class VenueMenu
    {
        public const int Tea = 0, Coffee = 1, Oralet = 2, Linden = 3, Salep = 4, Soda = 5, Ayran = 6, Gazoz = 7, Lemonade = 8,
            Simit = 9, Pogaca = 10, Toast = 11, Sucuk = 12, Menemen = 13, Doner = 14, Hookah = 15,
            Baklava = 16, Sutlac = 17, Kunefe = 18, Pide = 19, Lahmacun = 20, Kofte = 21, Breakfast = 22, Filter = 23, Orange = 24;

        public static readonly MenuItem[] All =
        {
            new MenuItem("Çay", Station.Hearth, -1, 5, 25, .7f, 100, .7f),
            new MenuItem("Türk kahvesi", Station.Hearth, -1, 15, 60, 2.4f, 38, 2.0f),
            new MenuItem("Oralet", Station.Hearth, -1, 7, 30, .9f, 18, .9f),
            new MenuItem("Ihlamur", Station.Hearth, -1, 11, 40, 1.4f, 12, 1.2f),
            new MenuItem("Salep", Station.Hearth, VenueGear.Samovar, 24, 80, 1.4f, 20, 1.3f),
            new MenuItem("Soda", Station.Fridge, -1, 13, 35, .4f, 24, .4f),
            new MenuItem("Ayran", Station.Fridge, -1, 13, 35, .4f, 18, .4f),
            new MenuItem("Mahalle gazozu", Station.Fridge, -1, 15, 40, .4f, 20, .4f),
            new MenuItem("Limonata", Station.Fridge, -1, 18, 50, .5f, 12, .5f),
            new MenuItem("Simit", Station.Case, -1, 9, 25, .4f, 30, .4f),
            new MenuItem("Poğaça", Station.Case, -1, 11, 30, .4f, 20, .4f),
            new MenuItem("Tost", Station.Kitchen, VenueGear.ToastPress, 36, 110, 3.4f, 34, 2.6f),
            new MenuItem("Sucuklu yumurta", Station.Kitchen, VenueGear.Stove, 48, 145, 4.2f, 18, 3.0f),
            new MenuItem("Menemen", Station.Kitchen, VenueGear.Stove, 42, 130, 4.6f, 22, 3.2f),
            new MenuItem("Döner", Station.Spit, VenueGear.Doner, 78, 200, 2.8f, 36, 2.4f),
            new MenuItem("Nargile", Station.Hookah, VenueGear.Hookahs, 90, 350, 4.5f, 16, 3.2f),
            new MenuItem("Baklava", Station.Sweets, VenueGear.Sweets, 44, 140, .5f, 30, .5f, 1),
            new MenuItem("Sütlaç", Station.Sweets, VenueGear.Sweets, 30, 95, .5f, 20, .5f, 1),
            new MenuItem("Künefe", Station.Oven, VenueGear.Oven, 56, 180, 4.2f, 22, 2.8f, 1),
            new MenuItem("Kaşarlı pide", Station.Oven, VenueGear.Oven, 58, 185, 4.4f, 24, 3.0f, 1),
            new MenuItem("Lahmacun", Station.Oven, VenueGear.Oven, 38, 125, 3.2f, 28, 2.4f, 1),
            new MenuItem("Köfte ekmek", Station.Grill, VenueGear.Grill, 68, 200, 3.8f, 26, 2.8f, 1),
            new MenuItem("Kahvaltı tabağı", Station.Kitchen, VenueGear.Stove, 72, 220, 3.8f, 20, 2.8f, 1),
            new MenuItem("Filtre kahve", Station.Hearth, VenueGear.Brewer, 18, 80, 1.6f, 26, 1.4f, 1),
            new MenuItem("Portakal suyu", Station.Hearth, VenueGear.Juicer, 28, 90, 1.4f, 18, 1.3f, 1),
        };

        public static int Count => All.Length;
        /// <summary>Bir demlikten çıkan bardak ve çayın bayatlama süresi.</summary>
        public const int PotCups = 24, PotStale = 100;
        public const float BrewMinutes = 5;
    }

    public readonly struct Gear
    {
        public readonly string Name, Note;
        public readonly int Price, Kind;   // Kind: hangi mekândan başlayarak alınır
        public Gear(string name, int price, string note, int kind = 0) { Name = name; Price = price; Note = note; Kind = kind; }
    }

    /// <summary>Mekâna alınan donanım: menüyü açar ya da işi kolaylaştırır. Sıra kayıt biçimidir.</summary>
    public static class VenueGear
    {
        public const int Samovar = 0, ToastPress = 1, Stove = 2, Doner = 3, Hookahs = 4, Screen = 5, Generator = 6, Washer = 7,
            Sweets = 8, Oven = 9, Grill = 10, Brewer = 11, Juicer = 12, Curtain = 13,
            Cameras = 14, Vault = 15, Cocktails = 16, Jackpot = 17, Valet = 18,
            Courier = 19;

        public static readonly Gear[] All =
        {
            new Gear("Salep semaveri", 6000, "Menüye salep gelir"),
            new Gear("Tost makinesi", 8000, "Menüye tost gelir. İşi aşçı ya da sen yaparsın"),
            new Gear("Ocaklı mutfak", 18000, "Menemen ve sucuklu yumurta"),
            new Gear("Döner ocağı", 30000, "Kapıdan kokusu duyulur"),
            new Gear("Nargile takımı", 24000, "Altı nargile, közlük ve marpuçlar"),
            new Gear("Dev ekran", 15000, "Maç gecesi içerisi dolar"),
            new Gear("Jeneratör", 20000, "Elektrik kesilince ışık sönmez"),
            new Gear("Bulaşık makinesi", 12000, "Masalar iki kat hızlı toplanır"),
            new Gear("Tatlı vitrini", 28000, "Baklava ve sütlaç, buz gibi camın arkasında", 1),
            new Gear("Taş fırın", 65000, "Künefe, kaşarlı pide ve lahmacun", 1),
            new Gear("Izgara", 32000, "Köfte ekmek. Dumanı meydana yayılır", 1),
            new Gear("Kahve makinesi", 22000, "Menüye filtre kahve gelir", 1),
            new Gear("Portakal sıkacağı", 9000, "Menüye taze portakal suyu gelir", 1),
            new Gear("Dev perde", 45000, "Maç duvarda oynar, yayın gecesi daha çok insan gelir", 1),
            new Gear("Kamera sistemi", 90000, "Her masa kayıtta. Hileciyi bulmak kolaylaşır, denetimde aranır", 2),
            new Gear("Çelik kasa", 120000, "Soyguncular paranın yarısına ulaşamaz", 2),
            new Gear("Kokteyl barı", 80000, "Misafire kokteyl ve kanepe ikram edilebilir", 2),
            new Gear("Büyük ikramiye ağı", 200000, "Bütün makineler aynı ikramiyeye bağlanır, daha çok oynanır", 2),
            new Gear("Vale ve kırmızı halı", 70000, "Kapıda karşılanan misafir daha çok gelir", 2),
            new Gear("Paket servis takımı", 14000, "Scooter, ısı tutan çanta ve telefon. Mahalle evden sipariş verir"),
        };

        /// <summary>Bu mekânda alınabilen donanım mı?</summary>
        public static bool For(int id, int kind) => kind == (int)VenueKind.Kumarhane ? All[id].Kind == kind : All[id].Kind <= kind;
        public static int CountFor(int kind) { int n = 0; for (int i = 0; i < All.Length; i++) if (For(i, kind)) n++; return n; }
    }

    public enum StaffJob { Hearth, Waiter, Cook, Cashier, Cleaner, Manager, Dealer, Lookout, Guard, Eye, Host, Courier }

    public static class VenueStaff
    {
        public static readonly string[] JobNames = { "Ocakçı", "Garson", "Aşçı", "Kasiyer", "Temizlikçi", "Müdür", "Krupiye", "Gözcü", "Güvenlik", "Kameraman", "Ağırlayan", "Kurye" };
        public static readonly string[] JobNotes =
        {
            "Çayı demler, sıcak içecekleri hazırlar",
            "Siparişi masaya götürür, masayı toplar",
            "Mutfak, döner, fırın ve ızgarayı çevirir",
            "Hesabı kapıda alır, para masada kalmaz",
            "Yerleri süpürür, masaları siler",
            "Stoku tamamlar, olayları çözer, herkesi hızlandırır",
            "İki kumar masasına bakar",
            "Köşede bekler, polisi gelmeden haber verir",
            "Soygunu ve kavgayı önler, hileciyi kapıda tutar",
            "Kamera odasında oturur, hilecinin masasını söyler",
            "Hatırlı misafirin gönlünü hoş tutar",
            "Siparişi paketler, scooterla kapıya götürür"
        };
        /// <summary>İşin bu mekândaki anlatımı; kumarhanede garson ikram taşır, veznedar fiş bozar.</summary>
        public static string NoteFor(StaffJob job, Venue v) => !v.IsHouse ? JobNotes[(int)job] : job switch
        {
            StaffJob.Waiter => "İkram taşır; yirmi iki misafire bir garson gerekir",
            StaffJob.Cashier => "Vezneye bakar; o olmadan salon sensiz dönmez",
            StaffJob.Cleaner => "Salonu süpürür; kir puanı düşürür, denetçi de bakar",
            StaffJob.Manager => "Misafirin keyfini ve güvenliği toparlar",
            _ => JobNotes[(int)job]
        };
        public static readonly string[] LevelNames = { "Çırak", "Kalfa", "Usta", "Baş usta" };
        public static readonly int[] LevelWork = { 0, 150, 500, 1200 };
        public const int PoolSize = 6, MaxSkill = 5, CafeJobs = 6; // sonraki işler yalnız kumar oynanan yerde vardır

        static readonly StaffJob[] house = { StaffJob.Dealer, StaffJob.Waiter, StaffJob.Cashier, StaffJob.Cleaner, StaffJob.Guard, StaffJob.Eye, StaffJob.Host, StaffJob.Manager };
        static readonly StaffJob[] cafe = { StaffJob.Hearth, StaffJob.Waiter, StaffJob.Cook, StaffJob.Cashier, StaffJob.Cleaner, StaffJob.Manager };
        static readonly StaffJob[] den = { StaffJob.Hearth, StaffJob.Waiter, StaffJob.Cook, StaffJob.Cashier, StaffJob.Cleaner, StaffJob.Manager, StaffJob.Dealer, StaffJob.Lookout };
        static readonly StaffJob[] cafePost = With(cafe), denPost = With(den);
        static StaffJob[] With(StaffJob[] jobs) { var all = new StaffJob[jobs.Length + 1]; jobs.CopyTo(all, 0); all[jobs.Length] = StaffJob.Courier; return all; }
        /// <summary>Bu mekânda aranan işler.</summary>
        public static StaffJob[] JobsAt(Venue v) => v.IsHouse ? house : v.HasDen ? v.HasPost ? denPost : den : v.HasPost ? cafePost : cafe;

        internal static readonly string[] Names =
        {
            "Hasan", "Yusuf", "Kemal", "Orhan", "İsmail", "Recep", "Selim", "Ferit", "Tahsin", "Nuri", "Cevat", "Bekir", "Halis", "Sadık", "Ramazan",
            "Adem", "Veli", "Şaban", "Turgut", "İlyas", "Metin", "Cengiz", "Erdal", "Zeki", "Bayram", "Suat", "Hikmet", "Rıfat", "Osman", "Levent"
        };
        // Çıraklıktan başlayan işlerde gençler çalışır; aşçı, ocakçı, müdür ve ağırlayan daha yaşlıdır.
        static readonly string[] lads = { "Efe", "Mert", "Kaan", "Emre", "Berk", "Arda", "Umut", "Eren", "Burak", "Can", "Onur", "Deniz", "Tolga", "Yiğit", "Serkan" };
        static readonly string[] girls = { "Elif", "Zeynep", "Ece", "Derya", "Buse", "Melis", "İrem", "Selin", "Gizem", "Aslı" };
        public static bool Senior(StaffJob job) => job is StaffJob.Hearth or StaffJob.Cook or StaffJob.Manager or StaffJob.Host;
        /// <summary>Çalışan kadın mı? Modeli adından seçilir.</summary>
        public static bool Girl(string name) => System.Array.Exists(girls, g => name.StartsWith(g + " ", System.StringComparison.Ordinal));
        internal static string FirstName(StaffJob job, System.Random luck)
        {
            if (Senior(job)) return Names[luck.Next(Names.Length)];
            int n = luck.Next(lads.Length + girls.Length);
            return n < lads.Length ? lads[n] : girls[n - lads.Length];
        }

        internal static readonly string[] Surnames =
        {
            "Demirel", "Kaplan", "Yıldız", "Şahin", "Korkmaz", "Aydın", "Öztürk", "Polat", "Kılıç", "Aslan", "Doğan", "Koç", "Kurt", "Çelik", "Acar",
            "Tekin", "Güneş", "Bulut", "Taş", "Erdem"
        };

        /// <summary>Çalışanın iş gördükçe geldiği basamak.</summary>
        public static int LevelOf(int work)
        {
            int l = LevelWork.Length - 1;
            while (l > 0 && work < LevelWork[l]) l--;
            return l;
        }
    }
}
