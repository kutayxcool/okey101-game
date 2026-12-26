using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum DecorFace { Floor, Wall, Ceiling, Lamp, Curtain, Sign, Front, Uniform }
    public enum DecorMount { Floor, Wall, Rug }
    public enum DecorGroup { Table, Rug, Picture, Ornament, Plant, Light, Seat, Gamble, Machine }

    /// <summary>Yüzeyin bir biçimi. Renkler oyuncu kendi rengini seçene kadar geçerlidir.</summary>
    public readonly struct FaceStyle
    {
        public readonly string Name;
        public readonly int Price, Hue, Hue2;   // Hue2 -1: tek renkli
        public FaceStyle(string name, int price, int hue, int hue2 = -1) { Name = name; Price = price; Hue = hue; Hue2 = hue2; }
    }

    public readonly struct DecorGood
    {
        public readonly string Name;
        public readonly DecorGroup Group;
        public readonly DecorMount Mount;
        public readonly int Price;
        public readonly float Wide, Deep;       // kapladığı yer (duvardakinde en ve boy)
        public readonly int Hue, Hue2;          // -1: boyanmaz
        public readonly int Styles;             // seçilebilen biçim sayısı (en az 1)
        public readonly int Kind;               // hangi mekândan başlayarak satılır (VenueKind)
        public readonly bool Airy;              // yalnız açık havaya konur

        public DecorGood(string name, DecorGroup group, DecorMount mount, int price, float wide, float deep, int hue = -1, int hue2 = -1, int styles = 1, int kind = 0, bool airy = false)
        {
            Name = name; Group = group; Mount = mount; Price = price; Wide = wide; Deep = deep; Hue = hue; Hue2 = hue2; Styles = styles; Kind = kind; Airy = airy;
        }
    }

    /// <summary>
    /// Döşeme kataloğu. Yalnızca görüntüdür: hiçbir eşya müşteriyi, ünü ya da geliri değiştirmez.
    /// Bütün sıralar kayıt biçimidir: yeni biçim ve eşya sona eklenir.
    /// </summary>
    public static class DecorShop
    {
        public const int FaceCount = 8;
        public static readonly string[] FaceNames = { "Zemin", "Duvar", "Tavan", "Lamba", "Perde", "Tabela", "Dış cephe", "İşçi kıyafeti" };
        public static readonly string[] GroupNames = { "Masalar", "Halılar", "Duvar", "Süsler", "Bitkiler", "Işıklar", "Oturma", "Kumar masaları", "Makineler" };

        public static readonly FaceStyle[][] Faces =
        {
            new[]
            {
                new FaceStyle("Eski karo", 0, 0xa89878, 0x6e5a44), new FaceStyle("Ahşap parke", 9000, 0x9a6a3c), new FaceStyle("Dama karo", 7000, 0xeae4d6, 0x2a2c30),
                new FaceStyle("Desenli karo", 12000, 0xe8dcc0, 0x2f5f6e), new FaceStyle("Mermer", 20000, 0xe6e2da, 0xa8a298), new FaceStyle("Balıksırtı parke", 15000, 0xa8743f),
                new FaceStyle("Halıfleks", 5000, 0x6a2430), new FaceStyle("Mozaik", 8000, 0xb9b2a2, 0x5a4a3e)
            },
            new[]
            {
                new FaceStyle("İki renk boya", 0, 0xd8cba6, 0x3e5a48), new FaceStyle("Düz boya", 3000, 0xe6dcc4), new FaceStyle("Ahşap lambri", 11000, 0xe4d8bc, 0x7a4c2a),
                new FaceStyle("Tuğla", 10000, 0xa4543c), new FaceStyle("Çizgili kâğıt", 7000, 0xe2d6b8, 0x8a2f3a), new FaceStyle("Damask kâğıt", 12000, 0x1f5a4a, 0x3f8a72),
                new FaceStyle("Çini", 18000, 0xf0ece0, 0x2456a0), new FaceStyle("Kadife panel", 16000, 0x6a1a2c)
            },
            new[]
            {
                new FaceStyle("Boyalı", 0, 0xd2c8ae), new FaceStyle("Ahşap kiriş", 9000, 0xd8cdb4, 0x5a3a22), new FaceStyle("Kartonpiyer", 12000, 0xf0eadc),
                new FaceStyle("Metal karo", 10000, 0xb8b0a0), new FaceStyle("Lake ahşap", 14000, 0x6a4024)
            },
            new[]
            {
                new FaceStyle("Çıplak ampul", 0, 0x2a2a28), new FaceStyle("Emaye abajur", 3000, 0x1f5a3c), new FaceStyle("Opal küre", 5000, 0xb8924a),
                new FaceStyle("Hasır sarkıt", 4500, 0xb98a4c), new FaceStyle("Osmanlı kandili", 9000, 0x2a7a9a), new FaceStyle("Kristal avize", 25000, 0xd2a142)
            },
            new[]
            {
                new FaceStyle("Perdesiz", 0, 0x000000), new FaceStyle("Yarım dantel", 1500, 0xf2ecdc), new FaceStyle("Keten perde", 3000, 0xc8b48a),
                new FaceStyle("Kadife perde", 8000, 0x7a1c2c), new FaceStyle("Stor", 2500, 0x8a9a7a), new FaceStyle("Ahşap jaluzi", 5000, 0x8a5a30)
            },
            new[]
            {
                new FaceStyle("Boyalı pano", 0, 0x24412f, 0xf4e6b4), new FaceStyle("Işıklı kutu", 6000, 0xf4efe0, 0xb01c24), new FaceStyle("Ahşap oyma", 8000, 0x5a3418, 0xe0b45a),
                new FaceStyle("Neon", 15000, 0x14161c, 0xff4a6a), new FaceStyle("Pirinç harfler", 18000, 0x1a1c20, 0xd8a848)
            },
            new[]
            {
                new FaceStyle("Eski sıva", 0, 0xc7b391), new FaceStyle("Yeni boya", 4000, 0xd8b48a), new FaceStyle("Ahşap cephe", 12000, 0x2f5a4a),
                new FaceStyle("Taş kaplama", 16000, 0xb0a48e), new FaceStyle("Çini cephe", 20000, 0x2a7a8a), new FaceStyle("Tuğla cephe", 11000, 0x9a4e38)
            },
            new[]
            {
                new FaceStyle("Önlük", 0, 0xe8e2d2), new FaceStyle("Yelek", 2500, 0x6a1c28), new FaceStyle("Uzun önlük", 2000, 0x2a3a30),
                new FaceStyle("Papyon ve yelek", 5000, 0x16181e)
            }
        };

        public const int ChairStyles = 5;
        public static readonly string[] ChairNames = { "Ahşap sandalye", "Hasır sandalye", "Thonet", "Döşemeli sandalye", "Metal sandalye" };
        public static readonly string[] PictureNames =
        {
            "Boğaz'da akşam", "Yıldızlı gece", "Lale bahçesi", "Semt haritası", "Çay bardağı", "Nostaljik tramvay", "Deniz feneri", "Çini vazo", "Yelkenli", "Ebru"
        };
        public static readonly string[] RugNames = { "Uşak", "Kilim", "Çizgili", "Düz", "Baklava dilimi", "Osmanlı bahçesi" };
        public static readonly string[] MusicNames = { "Radyo kapalı", "Eski plak", "Boğaz havası", "Yavaş caz", "Kına gecesi", "Gece yolu" };

        public const int CardTable = 0, FirstTables = 5, Blackjack = 35, Roulette = 36, Poker = 37, Barbut = 38, Signed = 39,
            Slot = 45, Wheel = 46, Baccarat = 47, RaffleCar = 53, Showcase = 55,
            Pool = 56, Dartboard = 57, HomePoker = 58, HomeBlackjack = 59, HomeRoulette = 60;

        /// <summary>Mekân katalogunda çıkmayan, yalnız eve alınan eşyanın türü.</summary>
        public const int HomeKindOnly = 9;
        /// <summary>Salona sığmayan, yalnız arka odaya konan masa.</summary>
        public static bool IsBig(int id) => (uint)id < Items.Length && Items[id].Kind == HomeKindOnly;
        /// <summary>Masanın tek oyunu; oyunu oyuncu seçiyorsa -1, masa değilse -2.</summary>
        public static int GameOf(int id) => id switch
        {
            Pool => RoomRules.Bilardo, Dartboard => RoomRules.Dart, HomePoker => RoomRules.Poker, HomeBlackjack => RoomRules.Blackjack, HomeRoulette => RoomRules.Roulette,
            _ => IsTable(id) ? -1 : -2
        };

        public static readonly DecorGood[] Items =
        {
            // Masalar dört sandalyesiyle gelir; ikinci renk sandalyenindir.
            new DecorGood("Çuhalı oyun masası", DecorGroup.Table, DecorMount.Floor, 1500, 2.0f, 2.0f, 0x2f5d3a, 0x7a4a26, ChairStyles),
            new DecorGood("Mermer masa", DecorGroup.Table, DecorMount.Floor, 2600, 2.0f, 2.0f, 0xe4dfd4, 0x5a3420, ChairStyles),
            new DecorGood("Yuvarlak ahşap masa", DecorGroup.Table, DecorMount.Floor, 2000, 2.0f, 2.0f, 0x8a5a30, 0x5a3420, ChairStyles),
            new DecorGood("Formika masa", DecorGroup.Table, DecorMount.Floor, 900, 2.0f, 2.0f, 0xc8d4c8, 0x9aa4a8, ChairStyles),
            new DecorGood("Örtülü masa", DecorGroup.Table, DecorMount.Floor, 1800, 2.0f, 2.0f, 0xb8303a, 0x5a3420, ChairStyles),
            new DecorGood("Büyük halı", DecorGroup.Rug, DecorMount.Rug, 6000, 3.4f, 2.4f, 0x8a1f28, 0xd8b878, 6),
            new DecorGood("Orta halı", DecorGroup.Rug, DecorMount.Rug, 3500, 2.4f, 1.7f, 0x8a1f28, 0xd8b878, 6),
            new DecorGood("Yolluk", DecorGroup.Rug, DecorMount.Rug, 2800, 3.6f, .9f, 0x2f4a6a, 0xd8c8a0, 6),
            new DecorGood("Yuvarlak halı", DecorGroup.Rug, DecorMount.Rug, 4000, 2.4f, 2.4f, 0x2a5a4a, 0xe0c890, 6),
            new DecorGood("Tablo", DecorGroup.Picture, DecorMount.Wall, 1200, .92f, .68f, 0x5a3418, -1, 10),
            new DecorGood("Büyük tablo", DecorGroup.Picture, DecorMount.Wall, 3500, 1.62f, 1.12f, 0xb8923a, -1, 10),
            new DecorGood("Ayna", DecorGroup.Picture, DecorMount.Wall, 1800, .74f, 1.12f, 0xb8923a),
            new DecorGood("Duvar saati", DecorGroup.Picture, DecorMount.Wall, 1500, .36f, .92f, 0x5a3018),
            new DecorGood("Bağlama", DecorGroup.Picture, DecorMount.Wall, 2200, .34f, 1.16f, 0x9a5a24),
            new DecorGood("Nazar boncuğu", DecorGroup.Picture, DecorMount.Wall, 300, .42f, .42f, 0x1a4ab0),
            new DecorGood("Duvar rafı", DecorGroup.Picture, DecorMount.Wall, 1600, 1.1f, .42f, 0x6a4022),
            new DecorGood("Neon çay bardağı", DecorGroup.Light, DecorMount.Wall, 5000, .62f, .82f, 0xff5a3c),
            new DecorGood("Aplik", DecorGroup.Light, DecorMount.Wall, 900, .22f, .40f, 0xb8923a),
            new DecorGood("Lambader", DecorGroup.Light, DecorMount.Floor, 2400, .5f, .5f, 0xd8c090, 0xb8923a),
            new DecorGood("Kauçuk saksısı", DecorGroup.Plant, DecorMount.Floor, 700, .6f, .6f, 0xb86a42),
            new DecorGood("Palmiye", DecorGroup.Plant, DecorMount.Floor, 1600, .9f, .9f, 0xe4ded0),
            new DecorGood("Çiçekli saksı", DecorGroup.Plant, DecorMount.Floor, 500, .5f, .5f, 0x2a6a8a, 0xe0506a),
            new DecorGood("Sarmaşık rafı", DecorGroup.Plant, DecorMount.Floor, 1400, .9f, .36f, 0x5a3a22),
            new DecorGood("Semaver sehpası", DecorGroup.Ornament, DecorMount.Floor, 4500, .7f, .7f, 0xc89a48, 0x6a4022),
            new DecorGood("Gramofon", DecorGroup.Ornament, DecorMount.Floor, 6500, .7f, .7f, 0xc89a48, 0x5a3018),
            new DecorGood("Akvaryum", DecorGroup.Ornament, DecorMount.Floor, 7500, 1.2f, .5f, 0x2a2a2e),
            new DecorGood("Kitaplık", DecorGroup.Ornament, DecorMount.Floor, 3200, 1.1f, .38f, 0x5a3820),
            new DecorGood("Soba", DecorGroup.Ornament, DecorMount.Floor, 2500, .7f, .7f, 0x2a2a2c),
            new DecorGood("Paravan", DecorGroup.Ornament, DecorMount.Floor, 2200, 1.7f, .4f, 0x6a4022, 0xe8dcc0),
            new DecorGood("Vestiyer", DecorGroup.Ornament, DecorMount.Floor, 1100, .6f, .6f, 0x4a2c18),
            new DecorGood("Satranç köşesi", DecorGroup.Ornament, DecorMount.Floor, 3800, .8f, .8f, 0x4a2c18, 0xe4d2a8),
            new DecorGood("Kanepe", DecorGroup.Seat, DecorMount.Floor, 5500, 1.9f, .85f, 0x6a1c28, 0x4a2c18),
            new DecorGood("Berjer", DecorGroup.Seat, DecorMount.Floor, 3200, .85f, .85f, 0x2a5a4a, 0x4a2c18),
            new DecorGood("Sehpa", DecorGroup.Seat, DecorMount.Floor, 900, .6f, .6f, 0x5a3820),
            new DecorGood("Puf", DecorGroup.Seat, DecorMount.Floor, 600, .5f, .5f, 0xb8662a),
            // Kumar masaları yalnız gizli kata konur.
            new DecorGood("Yirmibir masası", DecorGroup.Gamble, DecorMount.Floor, 32000, 2.6f, 2.5f, 0x1f5a3a, 0x4a2414, kind: 1),
            new DecorGood("Rulet masası", DecorGroup.Gamble, DecorMount.Floor, 60000, 3.5f, 2.6f, 0x1f5a3a, 0x4a2414, kind: 1),
            new DecorGood("Poker masası", DecorGroup.Gamble, DecorMount.Floor, 38000, 3.1f, 2.5f, 0x1f4a6a, 0x3a1c12, kind: 1),
            new DecorGood("Barbut masası", DecorGroup.Gamble, DecorMount.Floor, 24000, 2.6f, 2.1f, 0x6a1c28, 0x4a2414, kind: 1),
            // Satılmaz: ünlü müdavimler bırakır.
            new DecorGood("İmzalı fotoğraf", DecorGroup.Picture, DecorMount.Wall, 0, .5f, .64f, 0x1c1814, -1, 6, 1),
            new DecorGood("Ferforje masa", DecorGroup.Table, DecorMount.Floor, 2400, 2.0f, 2.0f, 0xe8e2d4, 0x24282a, ChairStyles, 1),
            new DecorGood("Şemsiyeli masa", DecorGroup.Table, DecorMount.Floor, 3400, 2.2f, 2.2f, 0xb8303a, 0x8a5a30, ChairStyles, 1, true),
            new DecorGood("Bahçe ısıtıcısı", DecorGroup.Light, DecorMount.Floor, 3800, .6f, .6f, 0xb8bcc2, kind: 1, airy: true),
            new DecorGood("Zeytin ağacı", DecorGroup.Plant, DecorMount.Floor, 2600, .9f, .9f, 0xb86a42, kind: 1),
            new DecorGood("Yer feneri", DecorGroup.Light, DecorMount.Floor, 900, .36f, .36f, 0x24282a, kind: 1),
            // Kumarhanenin kendi eşyası.
            new DecorGood("Slot makinesi", DecorGroup.Machine, DecorMount.Floor, 18000, .84f, 1.5f, 0x1c2c6a, 0xd2a142, 4, 2),
            new DecorGood("Talih çarkı", DecorGroup.Gamble, DecorMount.Floor, 45000, 2.8f, 2.6f, 0x16244e, 0xc89048, kind: 2),
            new DecorGood("Bakara masası", DecorGroup.Gamble, DecorMount.Floor, 52000, 3.1f, 2.5f, 0x16305a, 0x4a2414, kind: 2),
            new DecorGood("Kristal fıskiye", DecorGroup.Ornament, DecorMount.Floor, 60000, 2.4f, 2.4f, 0xe8e6e0, 0xc89048, kind: 2),
            new DecorGood("Altın heykel", DecorGroup.Ornament, DecorMount.Floor, 35000, 1.0f, 1.0f, 0xd2a142, 0x14161c, kind: 2),
            new DecorGood("Kadife halat", DecorGroup.Ornament, DecorMount.Floor, 2500, 1.7f, .36f, 0x8a1f38, 0xd2a142, kind: 2),
            new DecorGood("Işıklı kemer", DecorGroup.Light, DecorMount.Floor, 14000, 2.8f, .5f, 0xd2a142, 0xffd890, kind: 2),
            new DecorGood("Neon kartlar", DecorGroup.Light, DecorMount.Wall, 9000, 1.5f, 1.0f, 0xff4a7a, 0x4ad8ff, kind: 2),
            new DecorGood("Döner tablada araba", DecorGroup.Ornament, DecorMount.Floor, 220000, 5.2f, 5.2f, 0xb01828, 0xc89048, kind: 2),
            new DecorGood("Kadife loca koltuğu", DecorGroup.Seat, DecorMount.Floor, 9000, 2.6f, 1.2f, 0x1c2c6a, 0xc89048, kind: 2),
            // Oyuncunun kendi malını satan vitrin.
            new DecorGood("El emeği vitrini", DecorGroup.Ornament, DecorMount.Floor, 1800, 1.24f, .56f, 0x5a3018, 0xc89a48),
            // Yalnız eve, arka odaya: arkadaşlarla eğlencesine oynanan büyük masalar.
            new DecorGood("Bilardo masası", DecorGroup.Table, DecorMount.Floor, 9000, 3.2f, 2.2f, kind: HomeKindOnly),
            new DecorGood("Dart köşesi", DecorGroup.Table, DecorMount.Floor, 1800, 1.3f, 2.9f, kind: HomeKindOnly),
            new DecorGood("Ev tipi poker masası", DecorGroup.Table, DecorMount.Floor, 5500, 3.1f, 2.5f, 0x1f4a6a, 0x3a1c12, kind: HomeKindOnly),
            new DecorGood("Ev tipi yirmibir masası", DecorGroup.Table, DecorMount.Floor, 5000, 2.6f, 2.5f, 0x1f5a3a, 0x4a2414, kind: HomeKindOnly),
            new DecorGood("Ev tipi rulet masası", DecorGroup.Table, DecorMount.Floor, 7500, 3.5f, 2.6f, 0x6a1c28, 0x4a2414, kind: HomeKindOnly),
        };

        public static bool IsTable(int id) => (uint)id < Items.Length && Items[id].Group == DecorGroup.Table;
        public static bool IsGamble(int id) => (uint)id < Items.Length && Items[id].Group == DecorGroup.Gamble;
        public static bool IsMachine(int id) => (uint)id < Items.Length && Items[id].Group == DecorGroup.Machine;
        /// <summary>Katalogda bu tür mekâna gösterilir mi? Kumarhanede kahve masası ve bahçe eşyası satılmaz.</summary>
        public static bool For(int id, int kind) => Items[id].Kind <= kind && Items[id].Price > 0
            && (kind != (int)VenueKind.Kumarhane || Items[id].Group != DecorGroup.Table && !Items[id].Airy && id != Barbut);

        /// <summary>Hazır renkler; yanında serbest renk seçici vardır.</summary>
        public static readonly int[] Swatches =
        {
            0xf4efe2, 0xe0d2ac, 0xc8a878, 0x9a6a3c, 0x5a3420, 0x2a1c14, 0x8a1f28, 0xc83a34, 0xe07a34, 0xe8b83a, 0x7a9a3c, 0x2f6a3c,
            0x1f5a4a, 0x2a8a8a, 0x3a7ac0, 0x24468a, 0x4a3a8a, 0x8a4a9a, 0xd8709a, 0xb8bcc2, 0x6a7078, 0x2c3038, 0x101216, 0xd2a142
        };

        /// <summary>Boş dükkânın ilk hâli: eski boya, beş masa ve bir takvim yerine tablo.</summary>
        internal static void Furnish(DecorData d, IReadOnlyList<(float x, float z)> spots, int kind = 0)
        {
            if (d.ready) return;
            d.ready = true;
            for (int f = 0; f < FaceCount; f++) { d.hue[f] = d.hue2[f] = -1; d.owned[f] = 1; }
            if (kind == (int)VenueKind.Kumarhane)
            {
                // Saraydan kalanlar: mermer zemin, damask duvar, kristal avize. İlk masalar ve bir sıra makine hazırdır.
                void Skin(DecorFace f, int style, int hue = -1, int hue2 = -1) { d.style[(int)f] = style; d.owned[(int)f] |= 1 << style; d.hue[(int)f] = hue; d.hue2[(int)f] = hue2; }
                Skin(DecorFace.Floor, 4, 0x3a4a72, 0xd8bc88); Skin(DecorFace.Wall, 5, 0xe6d6b8, 0xcdae7c); Skin(DecorFace.Ceiling, 2, 0xf0e6d2); Skin(DecorFace.Lamp, 5);
                Skin(DecorFace.Curtain, 3, 0x24367a); Skin(DecorFace.Sign, 4); Skin(DecorFace.Front, 1, 0xf0ebe0); Skin(DecorFace.Uniform, 3);
                void Put(int id, float x, float z, float yaw = 0) => d.items.Add(new DecorItem { id = id, x = x, z = z, yaw = yaw });
                Put(Blackjack, -5.4f, -9.6f, 180); Put(Roulette, 5.4f, -9.6f, 180); Put(Blackjack, -5.4f, -17.4f); Put(Poker, 5.4f, -17.4f);
                Put(Baccarat, -13.4f, -9.6f, 180); Put(Wheel, 12.9f, -23.6f, 180);
                for (int i = 0; i < 8; i++) Put(Slot, -15.9f, -25.2f + i * .9f, 90);
                for (int i = 0; i < 6; i++) Put(Slot, 15.9f, -25.2f + i * .9f, -90);
                Put(20, -3.6f, -4.6f); Put(20, 3.6f, -4.6f); Put(49, -9.2f, -23.9f); Put(49, 9.2f, -23.9f);
                Put(54, -11.6f, -26.2f); Put(50, -3.0f, -7.6f, 90); Put(50, 3.0f, -7.6f, 90);
                return;
            }
            if (kind == (int)VenueKind.Kahvehane)
            {
                // Meydandaki eski kahvehane daha derli topludur: parke, lambri, emaye lamba ve ahşap cephe.
                void Face(DecorFace f, int style) { d.style[(int)f] = style; d.owned[(int)f] |= 1 << style; }
                Face(DecorFace.Floor, 1); Face(DecorFace.Wall, 2); Face(DecorFace.Lamp, 1); Face(DecorFace.Sign, 2); Face(DecorFace.Front, 3);
                for (int i = 0; i < spots.Count; i++) d.items.Add(new DecorItem { id = i % 3 == 1 ? 1 : i % 3 == 2 ? 2 : CardTable, x = spots[i].x, z = spots[i].z, yaw = i * 90 % 180, style = i % 3 == 0 ? 0 : 2 });
                return;
            }
            for (int i = 0; i < spots.Count; i++) d.items.Add(new DecorItem { id = i % 2 == 0 ? 3 : CardTable, x = spots[i].x, z = spots[i].z, yaw = i * 90 % 180 });
        }

        /// <summary>Alınan yeni kat ya da salon döşenmiş teslim edilir; oyuncunun kendi koyduğu eşyaya denk gelen parça atlanır.</summary>
        internal static void FurnishWing(VenueData v, int wing)
        {
            if (v.kind != (int)VenueKind.Kumarhane) return;
            var plan = DecorPlan.Of(v);
            var items = v.decor.items;
            void Put(int id, float x, float z, float yaw = 0, int level = 0, int style = 0)
            {
                var i = new DecorItem { id = id, x = x, z = z, yaw = yaw, level = level, style = style };
                if (plan.Fits(i, items, out _)) items.Add(i);
            }
            if (wing == Venue.VipGrow)
            {
                Put(Poker, -21.6f, -10.9f, 180); Put(Blackjack, -20.5f, -17.4f); Put(Baccarat, -25.2f, -14.5f, -90);
                Put(54, -27.2f, -10.4f, 90); Put(33, -26.0f, -9.3f); Put(18, -18.1f, -9.1f); Put(18, -18.1f, -19.8f); Put(20, -27.3f, -17.6f); Put(24, -22.4f, -19.9f);
            }
            if (wing != Venue.GalleryGrow) return;
            Put(Roulette, -13.9f, -21.6f, -90, 1); Put(Blackjack, -13.9f, -15.6f, -90, 1); Put(Poker, -13.9f, -10.2f, -90, 1); Put(Blackjack, 13.9f, -10.4f, 90, 1);
            for (int i = 0; i < 10; i++) Put(Slot, 15.9f, -25.2f + i * .9f, -90, 1);
            foreach (int s in new[] { -1, 1 })
            {
                Put(54, s * 4.2f, -1.0f, 180, 1); Put(33, s * 2.2f, -1.0f, 0, 1); Put(20, s * 16.3f, -1.0f, 0, 1); Put(18, s * 6.4f, -.6f, 0, 1);
                Put(32, s * 13.2f, -1.2f, 180, 1); Put(32, s * 15.0f, -1.2f, 180, 1); Put(33, s * 14.1f, -1.0f, 0, 1);
            }
        }

        /// <summary>Eşyanın bilgisi; evin kendi parçaları da buradan sorulur.</summary>
        public static DecorGood Of(int id) => HomePieces.Is(id) ? HomePieces.All[id - HomePieces.First].Good : Items[id];

        internal static void Fit(DecorData d, bool home = false)
        {
            static int[] Sized(int[] a, int fill)
            {
                if (a != null && a.Length == FaceCount) return a;
                var b = new int[FaceCount];
                for (int i = 0; i < FaceCount; i++) b[i] = a != null && i < a.Length ? a[i] : fill;
                return b;
            }
            d.style = Sized(d.style, 0);
            d.hue = Sized(d.hue, -1);
            d.hue2 = Sized(d.hue2, -1);
            d.owned = Sized(d.owned, 1);
            d.items ??= new List<DecorItem>();
            d.items.RemoveAll(i => i == null || (uint)i.id >= Items.Length && !(home && HomePieces.Is(i.id)));
            for (int f = 0; f < FaceCount; f++) d.style[f] = Math.Max(0, Math.Min(Faces[f].Length - 1, d.style[f]));
        }

        public static int HueOf(DecorData d, DecorFace f) => d.hue[(int)f] >= 0 ? d.hue[(int)f] : Faces[(int)f][d.style[(int)f]].Hue;
        public static int Hue2Of(DecorData d, DecorFace f) => d.hue2[(int)f] >= 0 ? d.hue2[(int)f] : Faces[(int)f][d.style[(int)f]].Hue2;
        public static int HueOf(DecorItem i) => i.hue >= 0 ? i.hue : Of(i.id).Hue;
        public static int Hue2Of(DecorItem i) => i.hue2 >= 0 ? i.hue2 : Of(i.id).Hue2;
        public static int Resale(int id) => Of(id).Price / 2;
    }
}
