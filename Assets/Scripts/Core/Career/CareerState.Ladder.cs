using System;

namespace Okey.Core.Career
{
    /// <summary>Boş bir beceri masasına çağrılabilen kişi. Style, Outfit ve Hair görünüştür (CareerRegulars ile aynı sıralar).</summary>
    public readonly struct Challenger
    {
        public readonly string Name, Trait, Hello;
        public readonly int Style, Outfit, Hair;
        public Challenger(string name, int style, int outfit, string trait, string hello, int hair = 0)
        {
            Name = name; Style = style; Outfit = outfit; Trait = trait; Hello = hello; Hair = hair;
        }
    }

    /// <summary>Altı beceri oyununun beşer rakibi: çok kolaydan çok zora. Her birinin bahsi sabittir, günde belli sayıda oynar.</summary>
    public static class Challengers
    {
        public const int Levels = 5;
        public static readonly string[] LevelNames = { "Çok kolay", "Kolay", "Orta", "Zor", "Çok zor" };
        public static readonly int[] Games = { RoomRules.Satranc, RoomRules.Dama, RoomRules.Bilardo, RoomRules.Dart, RoomRules.BilekGuresi, RoomRules.AmiralBatti };
        public static readonly int[] Daily = { 3, 3, 2, 2, 1 };       // kişi başına günlük maç
        public static readonly int[] Skills = { 0, 1, 2, 4, 5 };      // RoomRules.Skill
        public static readonly int[] FirstFame = { 1, 2, 4, 7, 12 };  // ilk kez yenmenin ayrıca kazandırdığı ün

        static readonly int[][] stakes =
        {
            new[] { 200, 500, 1500, 4000, 10000 }, new[] { 200, 450, 1200, 3500, 8000 }, new[] { 250, 600, 1800, 4500, 12000 },
            new[] { 200, 550, 1600, 4200, 9000 }, new[] { 150, 400, 1000, 3000, 7500 }, new[] { 200, 500, 1400, 3800, 8500 }
        };

        static readonly Challenger[][] all =
        {
            new[]
            {
                new Challenger("Lise öğrencisi Barış", 2, 1, "Atı nasıl gittiğini yeni öğrendi", "Kitaptan iki açılış ezberledim, üçüncüsüne vaktim olmadı."),
                new Challenger("Kitapçı Sevgi", 0, 4, "Vezirini erken çıkarır", "Düşünürken konuşurum, kusura bakma.", 2),
                new Challenger("Muhasebeci Tarık", 6, 3, "Taş değişmeyi sever, hata bekler", "Rakamlarım kuvvetlidir, taşlarım da fena değil."),
                new Challenger("Doktor Feride", 0, 1, "Üç hamle ilerisini görür", "Nöbetten çıktım ama kafam yerinde.", 3),
                new Challenger("Usta Aram", 4, 2, "Elli yıldır aynı saati kullanır", "Buyur otur. Saatini kur, acele etme.")
            },
            new[]
            {
                new Challenger("Çırak Umut", 7, 0, "Taş yemeyi unutur", "Ustam öğretti ama yarısını kaçırdım."),
                new Challenger("Manav Cevriye", 0, 2, "Hep ileri oynar", "Tezgâhı kapattım, bir el atayım dedim.", 1),
                new Challenger("Minibüsçü Sinan", 3, 5, "Kenardan yürür", "Son sefere yarım saat var, hızlı oyna."),
                new Challenger("Emekli Zabit Fahri", 1, 0, "Damaya çıkmadan rahat etmez", "Tahta bir cephedir evlat."),
                new Challenger("Dede Yakup", 4, 5, "Bir taş verir, üç alır", "Ben bu tahtayı babamdan devraldım.")
            },
            new[]
            {
                new Challenger("Kurye Alp", 2, 3, "Topu görünce gözünü kapatır", "Istakayı doğru tutuyor muyum abi?"),
                new Challenger("Barmen Ceren", 0, 5, "Uzun toplardan korkar", "Molam bitmeden bir parti atalım.", 4),
                new Challenger("Tesisatçı Okan", 3, 1, "Düz topu kaçırmaz", "Boruyu da düz çekerim, topu da."),
                new Challenger("Siyah Tarık", 5, 3, "Masayı arka arkaya temizler", "Bir girdim mi oturmazsın, söyleyeyim."),
                new Challenger("Bilardocu Vedat", 6, 1, "Eski Türkiye ikincisi", "Istakam elli yaşında, elim ondan genç.")
            },
            new[]
            {
                new Challenger("Stajyer Mert", 7, 1, "Okların yarısı duvarda", "Tahtanın neresine atıyorduk?"),
                new Challenger("Grafiker Pelin", 0, 0, "Yirmiyi arar, beşi bulur", "Bir atış yarışalım, kaybeden kahve alır.", 5),
                new Challenger("İtfaiyeci Kerem", 3, 2, "Eli titremez, hesabı şaşar", "Merdiven tepesinden atmaktan kolay."),
                new Challenger("Postacı Nuriye", 0, 3, "Üçlü yirmiyi ezbere bilir", "Yirmi yıldır her kapıyı tutturuyorum.", 2),
                new Challenger("Kaptan Haluk", 6, 0, "Gemide yirmi yıl yalnız dart attı", "Deniz sallarken attım bunları, düz yerde hiç kaçmaz.")
            },
            new[]
            {
                new Challenger("Garson Efe", 2, 2, "Tepsiden başka ağırlık kaldırmaz", "Fazla sıkma abi, akşama servis var."),
                new Challenger("Terzi Yamağı Bora", 7, 3, "Hızlı başlar, çabuk yorulur", "İlk hamlede bitiririm bu işi."),
                new Challenger("Hamal Şükrü", 5, 5, "Sabırla bekler, sonra bastırır", "Sabahtan beri çuval taşıdım, ısındım."),
                new Challenger("Kaynakçı Duygu", 0, 3, "Bileği demir gibi", "Demiri büken, seni de büker.", 3),
                new Challenger("Pehlivan İdris", 5, 4, "Yağlı güreşin eski başaltı", "Elini ver bakalım koçum.")
            },
            new[]
            {
                new Challenger("Balıkçı Çırağı Ege", 2, 4, "Gemilerini yan yana dizer", "Benim filo limanda uyuyor herhâlde."),
                new Challenger("Hemşire Aylin", 0, 1, "Köşelere ateş eder", "Vizite bitti, sıra denizde.", 1),
                new Challenger("Telsizci Cihan", 7, 5, "İsabeti buldu mu bırakmaz", "Koordinat ver, gerisini bana bırak."),
                new Challenger("Dalgıç Selma", 0, 4, "Suyun altını bilir", "Batırdığın gemiyi ben bulurum.", 5),
                new Challenger("Amiral Rauf", 1, 3, "Haritayı aklında tutar", "Kırk yıl köprü üstünde durdum. Ateş serbest!")
            }
        };

        /// <summary>Oyunun kaçıncı sırada olduğu; beceri oyunu değilse -1.</summary>
        public static int Row(int game) => Array.IndexOf(Games, game);
        public static Challenger Of(int game, int level) => all[Row(game)][level];
        /// <summary>Adıyla arar; yoksa null.</summary>
        public static Challenger? Named(string name)
        {
            foreach (var row in all) foreach (var c in row) if (c.Name == name) return c;
            return null;
        }
        public static int StakeOf(int game, int level) => stakes[Row(game)][level];
        internal static int Index(int game, int level) => Row(game) * Levels + level;
        internal const int Count = 6 * Levels;
    }

    // Boş beceri masasında seviyeli rakipler. Şans oyunlarında bahis serbesttir, bu merdiven yoktur.
    public sealed partial class CareerState
    {
        int facing = -1;    // masadaki rakibin sırası (Challengers.Index); masada değilse -1

        /// <summary>Oturulan seviyeli rakip: (oyun, seviye). Yoksa seviye -1.</summary>
        public (int game, int level) Facing => facing < 0 ? (0, -1) : (Challengers.Games[facing / Challengers.Levels], facing % Challengers.Levels);

        static int[] Fit(int[] a, int size) { if (a == null) return new int[size]; if (a.Length != size) Array.Resize(ref a, size); return a; }
        int[] Faced => Data.faced = Fit(Data.faced, Challengers.Count);
        int[] Tamed => Data.tamed = Fit(Data.tamed, Challengers.Count);

        /// <summary>Bu kişiyle bugün kaç maç daha oynanabilir?</summary>
        public int FacesLeft(int game, int level) => Math.Max(0, Challengers.Daily[level] - Faced[Challengers.Index(game, level)]);
        /// <summary>Bu kişi şimdiye kadar kaç kez yenildi?</summary>
        public int TamedCount(int game, int level) => Tamed[Challengers.Index(game, level)];

        public bool CanFace(int game, int level, out string reason, CareerVenue venue)
        {
            int stake = Challengers.StakeOf(game, level);
            if (FacesLeft(game, level) == 0) { reason = $"{Challengers.Of(game, level).Name} bugünlük oynadı. Yarın yine gelir."; return false; }
            if (Data.money < stake) { reason = $"Onunla oynamak {stake:N0} ister."; if (Running && !Seated) return false; }
            return CanPlay(game, stake, out reason, venue, stake);
        }

        /// <summary>Seçilen rakiple masaya oturur; bahis kişinin kendi bahsidir.</summary>
        public bool Face(int game, int level, CareerVenue venue)
        {
            if (!CanFace(game, level, out _, venue) || !Sit(game, Challengers.StakeOf(game, level), venue, Challengers.StakeOf(game, level))) return false;
            facing = Challengers.Index(game, level);
            Faced[facing]++;
            return true;
        }

        // Maç bitti: ilk galibiyet ayrıca ün getirir.
        int FaceOver(bool won)
        {
            int who = facing, first = 0;
            facing = -1;
            if (who < 0 || !won) return 0;
            if (Tamed[who]++ == 0) AddFame(first = Challengers.FirstFame[who % Challengers.Levels]);
            return first;
        }

        void Unface()
        {
            if (facing >= 0) Faced[facing] = Math.Max(0, Faced[facing] - 1);
            facing = -1;
        }
    }
}
