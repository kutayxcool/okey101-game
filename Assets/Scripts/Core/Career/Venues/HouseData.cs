using System;

namespace Okey.Core.Career
{
    /// <summary>Kendi kumarhanemizin kaydı: oranlar, ruhsat, rakip ve bu gecenin olayları.</summary>
    [Serializable]
    public sealed class HouseData
    {
        public int edge = 40, slotEdge = 80;               // masa ve makine payı, binde
        public int tier, comps = 1;                        // bahis boyu; ikram
        public float trust = 62;                           // cömertlik namı, 0–100
        public float guests;                               // içerideki misafir
        public long tables, slots;                         // bugün masaların ve makinelerin bıraktığı
        public long best, total;                           // en iyi gün ve açılıştan beri kazanç
        public int nights;
        public HouseStyle look = new HouseStyle();          // kendi çipi, kartı ve logosu
        public int licence;                                // ruhsatın geçerli olduğu son gün
        public int broken;                                 // sabotajla bozulan makine
        // Hileci: masa ve koltuk oturma sırasındaki yeridir (Venue.HouseSeats).
        public int cheatStep, cheatSeat = -1, caught, missed;
        public float cheatAt, cheatEnd;
        public long cheatTook;
        // Hatırlı misafir.
        public int vip = -1, vipStep, vipMood, vipSeen, vipWish = -1, vipDay = -9;
        public float vipAt, vipEnd, vipWishAt;
        public long vipNet;
        // Soygun.
        public int robStep, robDay = -9;
        public bool locked, alarmed;                       // kasa kilitlendi; sessiz alarma basıldı
        public float robAt;
        // Denetim.
        public int auditStep, auditDay = -1, shutDay = -1, stars;
        public float auditAt;
        // Sahne.
        public int act = -1, actDay = -9;
        public int[] acts = new int[0];                    // her gösterinin kaç kez sahnelendiği
        // Rakip kumarhane.
        public float rival = 50;                           // semtteki payı, 0–100
        public bool bought;                                // satın alındı
        public int ad = -1, adDay = -9, rivalMove = -1, rivalDay = -9;
        public string lured = "";                          // rakibin ayartmaya çalıştığı krupiye
        // Oyuncunun krupiyeliği.
        public int shifts, dealt;
    }

    /// <summary>Hatırlı misafir: uydurma bir kumarbaz, sevdiği oyun ve istekleri.</summary>
    public sealed class HouseVip
    {
        public string Name, Job, Hello;
        public int Game, Stake, Face;                      // Game: DecorShop masa sırası; Stake: el başına bahis
        public int[] Likes;                                // HouseVips.Offers sırasıyla sevdikleri
        public string[] Hints;                             // her isteğini anlatan söz

        public static readonly string[] Offers = { "Şampanya", "Türk kahvesi", "Havyarlı tabak", "Özel krupiye", "Sessiz köşe", "Puro" };

        public static readonly HouseVip[] All =
        {
            new HouseVip { Name = "Armatör Nejat Bey", Job = "On altı geminin sahibi", Hello = "Deniz iyi, şansım da iyi olsun.", Game = DecorShop.Roulette, Stake = 60000, Face = 30, Likes = new[] { 0, 5, 3 },
                Hints = new[] { "Köpüklü bir şey olsa boğazım açılır.", "Gemide duman yasak, burada içebilir miyim?", "Bu krupiyenin eli bana uğursuz geldi." } },
            new HouseVip { Name = "Madam Selin", Job = "Mücevher koleksiyoncusu", Hello = "Işıklar güzel. Bakalım masalar nasıl?", Game = DecorShop.Blackjack, Stake = 45000, Face = 98, Likes = new[] { 2, 4, 0 },
                Hints = new[] { "Akşam yemeğini atladım, ama ağır bir şey istemem.", "Herkes bana bakıyor, rahat edemiyorum.", "Kutlama yapmanın tam zamanı." } },
            new HouseVip { Name = "Pamuk Tüccarı Halil Ağa", Job = "Yedi köyün pamuğu ondan sorulur", Hello = "Bana büyük fiş verin, küçüğü cebimde kayboluyor.", Game = DecorShop.Poker, Stake = 80000, Face = 12, Likes = new[] { 1, 5, 4 },
                Hints = new[] { "Uykum geldi, şöyle köpüklü, sade…", "Tarlada sarardım, burada iyisi vardır.", "Gürültüden kartlarımı göremiyorum." } },
            new HouseVip { Name = "Yazar Leyla Tekin", Job = "Çok satan romanların yazarı", Hello = "Yeni romanım bir kumarhanede geçiyor.", Game = DecorShop.Roulette, Stake = 30000, Face = 146, Likes = new[] { 4, 1, 2 },
                Hints = new[] { "Not almam lazım, burada kendimi duyamıyorum.", "Fincanımı kapatıp falıma bakar mısınız?", "İnce bir şeyler atıştırsam ilham gelir." } },
            new HouseVip { Name = "Prens Orlan", Job = "Uzak bir ülkenin veliahdı", Hello = "Babam bilmesin. Siz de görmediniz.", Game = DecorShop.Blackjack, Stake = 120000, Face = 60, Likes = new[] { 3, 2, 0 },
                Hints = new[] { "Sarayda kartları bana hep aynı kişi dağıtır.", "Yanında küçük siyah taneler olanından…", "Kazandım! Bunu bir kadehle analım." } },
            new HouseVip { Name = "Emekli Albay Şevket", Job = "Hiç blöf yemediğini söyler", Hello = "Yirmi iki sıfır sıfırda mevzideyim.", Game = DecorShop.Poker, Stake = 40000, Face = 36, Likes = new[] { 5, 1, 3 },
                Hints = new[] { "Zafer dumansız olmaz evlat.", "Nöbette ayık kalmak lazım, sert olsun.", "Şu çocuk kartı gösteriyor. Değiştirin." } },
        };
    }

    /// <summary>Sahne gösterisi: bedeli, getirdiği kalabalık ve gereken ün basamağı.</summary>
    public readonly struct HouseAct
    {
        public readonly string Name, Note;
        public readonly int Price, Title;
        public readonly float Pull;
        public HouseAct(string name, int price, float pull, int title, string note) { Name = name; Price = price; Pull = pull; Title = title; Note = note; }

        public static readonly HouseAct[] All =
        {
            new HouseAct("Piyano resitali", 12000, 1.12f, 0, "Kuyruklu piyano ve mum ışığı"),
            new HouseAct("Sihirbaz Mirza", 35000, 1.24f, 0, "Kaybolan kartlar, uçan güvercinler"),
            new HouseAct("Gece Caz Orkestrası", 60000, 1.36f, 1, "Kontrbas, saksafon, davul ve bir solist"),
            new HouseAct("Yakamoz Dans Topluluğu", 95000, 1.50f, 2, "Tüylü yelpazeler ve altı dansçı"),
            new HouseAct("Yıldız Şarkıcı Deniz Ilgaz", 170000, 1.75f, 3, "Biletler bir saatte biter"),
        };
    }

    /// <summary>Rakibe karşı yapılan tanıtım.</summary>
    public readonly struct HouseAd
    {
        public readonly string Name, Note;
        public readonly int Price;
        public readonly float Rival, Pull;                 // rakibin payından götürdüğü; o günün kalabalığı
        public HouseAd(string name, int price, float rival, float pull, string note) { Name = name; Price = price; Rival = rival; Pull = pull; Note = note; }

        public static readonly HouseAd[] All =
        {
            new HouseAd("Işıklı pano", 30000, 4, 1.08f, "Sahil yolundaki dev pano"),
            new HouseAd("Bedava fiş gecesi", 70000, 8, 1.25f, "Kapıda herkese küçük bir fiş kesesi"),
            new HouseAd("Araba çekilişi", 160000, 15, 1.45f, "Salonun ortasında döner tablada bir spor araba"),
        };
    }
}
