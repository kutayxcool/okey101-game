namespace Okey.Core.Career
{
    /// <summary>Bir siparişin hazırlandığı yer. Dolap ve camekândan herkes alır, mutfak ve döner aşçı ister.</summary>
    public enum Station { Hearth, Fridge, Case, Kitchen, Spit, Hookah }

    public readonly struct MenuItem
    {
        public readonly string Name;
        public readonly Station At;
        public readonly int Gear;          // gereken donanım (VenueGear.All sırası), -1: baştan var
        public readonly int Cost, Price;   // toptancı fiyatı ve semtin alıştığı satış fiyatı
        public readonly float Minutes;     // işçinin hazırlama süresi
        public readonly int Wish;          // ne kadar istendiği
        public readonly float Hold;        // oyuncunun elle hazırlarken tuşu basılı tuttuğu saniye

        public MenuItem(string name, Station at, int gear, int cost, int price, float minutes, int wish, float hold)
        {
            Name = name; At = at; Gear = gear; Cost = cost; Price = price; Minutes = minutes; Wish = wish; Hold = hold;
        }

        public bool NeedsPower => At is Station.Kitchen or Station.Spit;
        public bool NeedsCook => At is Station.Kitchen or Station.Spit;
        public bool Hot => At is Station.Hearth or Station.Kitchen;
    }

    /// <summary>Kıraathanenin menüsü. Sıra kayıt biçimidir: yeni kalem sona eklenir.</summary>
    public static class VenueMenu
    {
        public const int Tea = 0, Coffee = 1, Oralet = 2, Linden = 3, Salep = 4, Soda = 5, Ayran = 6, Gazoz = 7, Lemonade = 8,
            Simit = 9, Pogaca = 10, Toast = 11, Sucuk = 12, Menemen = 13, Doner = 14, Hookah = 15;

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
        };

        public static int Count => All.Length;
        /// <summary>Bir demlikten çıkan bardak ve çayın bayatlama süresi.</summary>
        public const int PotCups = 24, PotStale = 100;
        public const float BrewMinutes = 5;
    }

    public readonly struct Gear
    {
        public readonly string Name, Note;
        public readonly int Price;
        public Gear(string name, int price, string note) { Name = name; Price = price; Note = note; }
    }

    /// <summary>Mekâna alınan donanım: menüyü açar ya da işi kolaylaştırır. Sıra kayıt biçimidir.</summary>
    public static class VenueGear
    {
        public const int Samovar = 0, ToastPress = 1, Stove = 2, Doner = 3, Hookahs = 4, Screen = 5, Generator = 6, Washer = 7;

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
        };
    }

    public enum StaffJob { Hearth, Waiter, Cook, Cashier, Cleaner, Manager }

    public static class VenueStaff
    {
        public static readonly string[] JobNames = { "Ocakçı", "Garson", "Aşçı", "Kasiyer", "Temizlikçi", "Müdür" };
        public static readonly string[] JobNotes =
        {
            "Çayı demler, sıcak içecekleri hazırlar",
            "Siparişi masaya götürür, masayı toplar",
            "Tost, menemen ve döner yapar",
            "Hesabı kapıda alır, para masada kalmaz",
            "Yerleri süpürür, masaları siler",
            "Stoku tamamlar, olayları çözer, herkesi hızlandırır"
        };
        public static readonly string[] LevelNames = { "Çırak", "Kalfa", "Usta", "Baş usta" };
        public static readonly int[] LevelWork = { 0, 150, 500, 1200 };
        public const int PoolSize = 6, MaxSkill = 5;

        internal static readonly string[] Names =
        {
            "Hasan", "Yusuf", "Kemal", "Orhan", "İsmail", "Recep", "Selim", "Ferit", "Tahsin", "Nuri", "Cevat", "Bekir", "Halis", "Sadık", "Ramazan",
            "Adem", "Veli", "Şaban", "Turgut", "İlyas", "Metin", "Cengiz", "Erdal", "Zeki", "Bayram", "Suat", "Hikmet", "Rıfat", "Osman", "Levent"
        };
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
