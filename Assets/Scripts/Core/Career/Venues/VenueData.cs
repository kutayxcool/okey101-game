using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum VenueKind { Kiraathane, Kahvehane, Kumarhane }

    [Serializable]
    public sealed class WorkerData
    {
        public string name;
        public int job, speed, smile, wage, work, face;
        public int since;                                  // işe girdiği gün
        public int bond = 50;                              // bağlılık, 0–100
        public int trouble = -1, troubleDay, lastTrouble = -1; // anlatmak istediği dert (CrewTrouble) ve günü
        public int backDay;                                // izindeyse döneceği gün
        public int Level => VenueStaff.LevelOf(work);
    }

    [Serializable]
    public sealed class SupplyData { public int item, count; public float at; }

    [Serializable]
    public sealed class TabData { public string who; public int amount, due; }

    // Bir günün hesabı.
    [Serializable]
    public sealed class DayBook
    {
        public int served, lost, turned, guests;           // verilen sipariş, kızıp kalkan, yer bulamayan, gelen
        public long sales, spent, wages, fines;            // ciro, mal alımı, yevmiye, ceza ve zarar
        public int ratingWas;
        public int[] sold = new int[VenueMenu.Count];
        public int[] missed = new int[VenueMenu.Count];    // stokta yokken sorulan
        public List<string> notes = new List<string>();
        public long den;                                   // gizli katın o geceki kazancı
        public long house, slots;                          // kumarhanede masaların ve makinelerin bıraktığı
        public int posts;                                  // evlere giden paket
        public int crafts; public long crafted;            // vitrinden satılan el emeği ve getirdiği
    }

    [Serializable]
    public sealed class DecorItem
    {
        public int id;                                     // DecorShop.Items sırası
        public int level;                                  // 0 zemin kat, 1 üst kat ya da teras, 2 gizli kat
        public float x, y, z, yaw;                         // mekânın yerelinde
        public int hue = -1, hue2 = -1;                    // 0xRRGGBB, -1: eşyanın kendi rengi
        public int style;                                  // masada sandalye, tabloda resim, halıda desen
    }

    // Yüzeyler: [seçilen biçim, renk, ikinci renk]; sırası DecorShop.Faces ile aynıdır.
    [Serializable]
    public sealed class DecorData
    {
        public int[] style = new int[DecorShop.FaceCount];
        public int[] hue = new int[DecorShop.FaceCount];
        public int[] hue2 = new int[DecorShop.FaceCount];
        public int[] owned = new int[DecorShop.FaceCount];  // alınmış biçimler (bit)
        public int music;
        public List<DecorItem> items = new List<DecorItem>();
        public bool ready;
    }

    // Oyuncunun bir mekânı, kayda yazılan her şeyiyle.
    [Serializable]
    public sealed class VenueData
    {
        public int kind, shop, title;                      // title: seçilen isim
        public float rating = 50;                          // 0–100, beş yıldız üzerinden gösterilir
        public bool open;                                  // kapıdaki levha
        public int gear, grown;                            // bit bit donanım ve büyütmeler
        public int[] price = new int[0], stock = new int[0], off = new int[0]; // off: menüden kaldırılan
        public List<WorkerData> staff = new List<WorkerData>();
        public List<WorkerData> pool = new List<WorkerData>();
        public int poolDay = -1;
        public List<SupplyData> supplies = new List<SupplyData>();
        public List<TabData> tabs = new List<TabData>();
        public long till;
        public int pot; public float potAt, brewAt;        // demlikteki bardak, demlendiği ve demlenmesinin biteceği an
        public float dirt;                                 // 0 tertemiz, 100 leş gibi
        public float clock;                                // benzetimin vardığı an (toplam dakika)
        public int day = -1;                               // today'in günü
        public DayBook today = new DayBook(), last = new DayBook();
        public int rentDue, rentLate;                      // ödenmemiş kira ve kaç haftadır
        public int boughtDay;
        public int trouble, troubleStep, troubleSum;       // bugünün olayı
        public float troubleAt, troubleEnd;
        public string troubleWho = "";
        public int racketDay;                              // haraççıların bir daha gelemeyeceği gün
        public long earned;                                // açıldığından beri kazandırdığı
        public DecorData decor = new DecorData();
        public List<Packs> showcase = new List<Packs>();   // el emeği vitrinindeki mal
        // Kahvehane: yayın hakları, turnuva, ünlü müdavimler ve gizli kat.
        public List<int> rights = new List<int>();         // alınan maç yayınları (MatchDay.Id)
        public CupData cup = new CupData();
        public int stars;                                  // imzalı fotoğrafı duvarda olanlar (bit)
        public int starWho = -1, starStep, starDay = -9;   // bu akşam gelecek ünlü, aşaması, son geldiği gün
        public float starAt, starGlow;                     // geleceği an; geldiği duyulunca süren kalabalığın sonu
        public bool denOn, denHidden;                      // gizli kat çalışıyor; masalar okey masasına dönük
        public int denTier, denSealed = -1;                // bahis boyu; mühürlü olduğu son gün
        public float heat;                                 // polisin ilgisi, 0–100
        public float raidAt; public int raidStep;          // bu geceki baskın
        public HouseData house = new HouseData();          // kumarhane
        public PostData post = new PostData();             // paket servis
        public List<ReviewData> reviews = new List<ReviewData>(); // en yenisi başta
        public int reviewDay = -1;                         // yorumun mesajla haber verildiği son gün
        // Ortak mahalle: ortakların üye sırası ve adları, bölüşülmemiş ortak hesap, ortaklara dağıtılan toplam.
        public List<int> partners = new List<int>();
        public List<string> partnerNames = new List<string>();
        public long common, sharedOut;
    }

    /// <summary>Bir turnuva: sekiz kişi, üç tur. Oyuncu katılırsa sırası 0'dır.</summary>
    [Serializable]
    public sealed class CupData
    {
        public bool playing;                               // oyuncu maçta; kayıt böyle açılırsa maç hükmen kaybedilir
        public int day = -1, game, fee, extra;
        public bool joined, started, over;
        public string[] names = new string[0];
        public int[] skill = new int[0];
        public int[] wins = new int[0];                    // yedi maçın galibi: 0–3 çeyrek, 4–5 yarı, 6 final (-1: oynanmadı)
        public int round;                                  // 0 çeyrek, 1 yarı, 2 final
        public float roundAt;                              // turun başladığı an
        public int mine;                                   // oyuncunun bu turdaki maçı: 0 oynanmadı, 1 kazandı, -1 kaybetti
        public int last = -9;                              // son turnuvanın günü
    }

    /// <summary>Satın alınabilen bir dükkân.</summary>
    public readonly struct ShopSpec
    {
        public readonly string Name, Note;
        public readonly int Rent;          // haftalık kira
        public readonly float Demand;      // yerin işlekliği
        public readonly int Tables;        // zemin kattaki en çok masa
        public readonly float Left, Split, Right; // yan dükkânın sol duvarı, ara duvar ve sağ duvar (cephe ortasına göre)
        public ShopSpec(string name, int rent, float demand, int tables, float left, float split, float right, string note)
        {
            Name = name; Rent = rent; Demand = demand; Tables = tables; Left = left; Split = split; Right = right; Note = note;
        }
    }

    /// <summary>Bir mekân türünün değişmeyen bilgileri.</summary>
    public sealed class VenueSpec
    {
        public string Kind;
        public long Price;
        public ShopSpec[] Shops;
        public string[] Titles;
        public (string name, int price, int tables, string note)[] Grow;
        public int Bills;                  // haftalık elektrik, su ve vergi
        public float Demand = 1;           // semtin kalabalığı
        public int Staff;                  // baştaki kadro sınırı
        public float[] Pull = new float[0]; // büyütmelerin kalabalığa katkısı

        public static readonly VenueSpec[] All =
        {
            new VenueSpec
            {
                Kind = "Kıraathane", Price = 250000, Bills = 1500, Staff = 8,
                Shops = new[]
                {
                    new ShopSpec("Kepenkli dükkân", 4000, 1.0f, 7, -6.8f, -2.4f, 5.3f, "Evine en yakın olanı. Eski manifaturacı, tavanı yüksek."),
                    new ShopSpec("Çiçek'in karşısı", 6000, 1.15f, 7, -7.3f, -2.5f, 5.8f, "Sokağın en işlek yeri. Müşteri çok, kira da."),
                    new ShopSpec("Sokak sonu", 3000, .88f, 9, -8.3f, -2.5f, 6.8f, "En geniş ve en ucuz kiralı. Burayı duyurmak sana kalmış.")
                },
                Titles = new[] { "Demli Köşe Kıraathanesi", "Dostlar Kıraathanesi", "Yedi Bardak Kıraathanesi" },
                Grow = new[]
                {
                    ("Yan dükkân", 90000, 4, "Aradaki duvar kalkar, dört masalık yer açılır"),
                    ("Üst kat", 130000, 6, "Merdiven açılır, altı masalık ikinci kat")
                }
            },
            new VenueSpec
            {
                Kind = "Kahvehane", Price = 1000000, Bills = 4000, Staff = 12, Demand = 1.25f, Pull = new[] { .22f, .28f, 0 },
                Shops = new[] { new ShopSpec("Çınaraltı köşesi", 16000, 1.15f, 12, -6.4f, -6.4f, 6.6f, "Meydanın baş köşesi, çınarın tam karşısı. Yıllardır kapalı duruyordu.") },
                Titles = new[] { "Çınaraltı Kahvehanesi", "Meydan Kahvehanesi", "Yedi Tepe Kahvehanesi" },
                Grow = new[]
                {
                    ("Bahçe", 220000, 8, "Kapının önünde sekiz masalık bahçe, akşam ışıkları yanar"),
                    ("Teras", 280000, 10, "Damda, meydana bakan on masalık çardaklı teras"),
                    ("Gizli kat", 450000, 0, "Kitaplığın arkasından inilir. Kumar döner, polis koklar")
                }
            },
            new VenueSpec
            {
                Kind = "Kumarhane", Price = 5000000, Bills = 45000, Staff = 22, Pull = new[] { .10f, .26f, .10f },
                Shops = new[] { new ShopSpec("Fener Burnu sarayı", 0, 1, 10, -17, -17, 17, "Fenerin yanında eski bir saray. Bina senin olur, kira yok.") },
                Titles = new[] { "Yakamoz Casino", "Altın Fener Casino", "Mavi Saray Casino" },
                Grow = new[]
                {
                    ("VIP salon", 900000, 4, "Yan kanatta dört masalık özel salon. Hatırlı misafirler ancak buraya gelir"),
                    ("Asma kat", 1200000, 6, "İkiz merdivenle çıkılan balkon: altı masa, on iki makine"),
                    ("Büyük sahne", 750000, 0, "Kadife perdeli sahne, her akşam bir gösteri")
                }
            }
        };
    }
}
