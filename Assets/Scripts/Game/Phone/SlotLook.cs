using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Bir slotun görünüşü: renkleri, kural satırları ve atlasının düzeni.</summary>
    internal sealed class SlotLook
    {
        internal string Accent, Panel, Super;              // Super: satın alma sayfasında süper dönüşün farkı
        internal string[] Rules;
        /// <summary>Değeri büyüdükçe yüzü değişen simge ve basamakları; atlasta her basamağın kendi karesi vardır.</summary>
        internal int Stepped = -1;
        internal int[] Steps = System.Array.Empty<int>();
        /// <summary>Basamaklı simge tek resmin parçalarıdır: hücreler aralıksız çizilir.</summary>
        internal bool Tall;
        internal string Special = "değer taşır", Lock = "Altı küple başlar, küpler kilitlenir.", Refill = "her yeni küp hakları tazeler";
        internal string[] Notes;                           // özel simgelerin açıklaması, sırayla; null: ortak açıklama
        internal bool Centred;                             // değer simgenin ortasına yazılır (ortası boş çizilmiştir)
        internal bool Doubles;                             // kazanç ikiye katlanabilir
        internal string Tints;                             // atlas sırasıyla patlama rengi: karenin baskın rengi
        Color[] made;

        /// <summary>Simgenin atlastaki karesi.</summary>
        internal int Face(int symbol, int value)
        {
            if (Stepped < 0 || symbol < Stepped) return symbol;
            if (symbol > Stepped) return symbol + Steps.Length;
            int tier = 0;
            while (tier < Steps.Length && value >= Steps[tier]) tier++;
            return symbol + tier;
        }

        internal Color Tint(int symbol, int value = 0)
        {
            made ??= System.Array.ConvertAll(Tints.Split(' '), h => ScreenKit.Hex(h));
            int face = Face(symbol, value);
            return face >= 0 && face < made.Length ? made[face] : Color.white;
        }

        internal static SlotLook Of(int game) => all[game];

        static readonly Dictionary<int, SlotLook> all = new()
        {
            // Şeker Yağmuru
            [0] = new SlotLook
            {
                Accent = "FF7AC8", Panel = "4A1260", Super = "Bütün bombalar en az 20 kat",
                Tints = "ED2C49 8C24E1 51D936 298FED E13D33 7B42D8 DE424C 9B40D8 F2C72A FA708B FFD84A",
                Rules = new[]
                {
                    "Aynı simgeden 8 ve daha çoğu ekranda nerede olursa olsun öder; kazananlar patlar, yenileri düşer.",
                    "4 lolipop 10 bedava dönüş verir. Bedava dönüşte gelen şeker bombaları 100 kata kadar çarpan taşır.",
                    "Dönüşün sonunda bombaların toplamı bütün kazancı çarpar. 3 lolipop daha 5 dönüş ekler."
                }
            },
            // Jöle Patlaması
            [1] = new SlotLook
            {
                Accent = "B46AFF", Panel = "2A1060", Super = "Bütün izler 2 kattan başlar",
                Tints = "E13D8C E0862C 813CDC D8323C 883CDA DD662A 57D842 D8593C",
                Rules = new[]
                {
                    "Kenar kenara değen 5 ve daha çok aynı jöle öder ve patlar.",
                    "Patlayan karede iz kalır; aynı kare yine patlarsa çarpan olur ve 128 kata kadar ikiye katlanır.",
                    "3 sakız makinesi 10 bedava dönüş verir. Bedava dönüşte izler hiç silinmez."
                }
            },
            // Şimşek Tanrısı
            [2] = new SlotLook
            {
                Accent = "FFC72B", Panel = "120E3E", Super = "Küreler çok daha sık gelir", Stepped = 10, Steps = new[] { 8, 25, 100 },
                Tints = "FFB827 DB9F28 F0B437 D89A1F EC543A CC7AD8 F2BF31 7ED85F 689DD8 F1E763 82D8F6 97D2D8 D86CB8 F16234",
                Rules = new[]
                {
                    "Aynı simgeden 8 ve daha çoğu nerede olursa olsun öder; kazananlar patlar, yenileri düşer.",
                    "Çarpan küreleri her an gelebilir, 500 kata kadar değer taşır ve kazancı çarpar.",
                    "4 tanrı 15 bedava dönüş verir. Bedava dönüşte kürelerin değeri birikir, bir daha sıfırlanmaz."
                }
            },
            // Firavunun Kitabı
            [3] = new SlotLook
            {
                Accent = "FFB03A", Panel = "2E1806", Super = "Yalnız değerli simgeler seçilir",
                Tints = "F0C859 D89C42 DF834D 60D8B8 E3533C 508BDB BC5ED8 78D869 EC852D F8B14E",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Kitap bütün simgelerin yerine geçer.",
                    "3 kitap 10 bedava dönüş verir ve bir simge seçilir.",
                    "Seçilen simge makaraları boydan boya kaplar ve yan yana olmasa da bütün çizgilerden öder."
                }
            },
            // Büyük Oltacı
            [4] = new SlotLook
            {
                Accent = "6AD0FF", Panel = "0A2E4C", Super = "Ağ 2 kattan başlar", Stepped = 12, Steps = new[] { 5, 15, 50 },
                Tints = "D8845E D89695 5FD873 F65642 D8A15F EE423F 3E89F1 B252F2 4ED875 F58332 E79A29 E74642 A1D972 5288E8 F18554 F7BB4D",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Balıkların üstünde para yazar.",
                    "3 fener 10 bedava dönüş verir. Gelen her balıkçı ekrandaki bütün balıkları toplar.",
                    "Her dördüncü balıkçı 10 dönüş daha verir; ağın çarpanı 2, 3 ve sonunda 10 olur."
                }
            },
            // Patili Mahalle
            [5] = new SlotLook
            {
                Accent = "FF9A4A", Panel = "2C1E48", Super = "Üç kulübe hazır başlar",
                Tints = "DCB873 DCA150 DF6F42 EC847F DF5438 EBDBB5 EC413D 3B87EF AF4DF1 4DD874 F48331 DF7147 D875A7",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. Kulübe jokerdir ve orta üç makarada çıkar.",
                    "Her kulübe çizgisini 2 ya da 3 ile çarpar; aynı çizgideki çarpanlar toplanır.",
                    "3 pati 12 bedava dönüş verir. Bedava dönüşte gelen kulübe sonuna kadar yerinde kalır."
                }
            },
            // Bin Yol Madeni
            [6] = new SlotLook
            {
                Accent = "5AE0FF", Panel = "0C1018", Super = "Çarpan 10'dan başlar",
                Tints = "99D6E8 EA4053 3FDA74 447CEF A64DED EB5236 3D90ED AF4FED 50D86E F3A32C DB3A34 FFC02A",
                Rules = new[]
                {
                    "Her dönüşte makaralar 2 ile 7 satır arasında boy değiştirir: en çok 117.649 yol.",
                    "Soldan bitişik 3 ve daha çok makarada görülen simge öder ve patlar. Dinamit jokerdir.",
                    "4 altın külçe 12 bedava dönüş verir. Her patlama çarpanı bir artırır, çarpan geri dönmez."
                }
            },
            // Altın Küp
            [7] = new SlotLook
            {
                Accent = "FFC72B", Panel = "32081A", Super = "Küpler en az 15 kat",
                Tints = "D85D40 D87F27 8299D8 DD5163 D8BB9B D8524B 5B7FD8 81D89D C374D8 EB822F D8C349 FFC032",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. Altın küplerin üstünde para yazar.",
                    "6 ve daha çok küp yerine kilitlenir ve 3 hak başlar; her yeni küp hakları tazeler.",
                    "Haklar bitince küplerin hepsi ödenir. 15 hücre dolarsa 1.000 katlık büyük ikramiye eklenir."
                }
            },
            // Kanunsuz Kasaba
            [8] = new SlotLook
            {
                Accent = "FF7A3A", Panel = "260F06", Super = "Her dönüşte düello var",
                Tints = "D87653 D85949 D89161 D88851 D88346 E04538 4680D9 B25ED8 77D873 F08830 FF8E34 DCA967 FF5A30",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Düello simgesi makarasını boydan boya joker yapar.",
                    "Düelloyu kazanan kovboyun çarpanı 100 kata kadar çıkar ve o makaradan geçen çizgileri çarpar.",
                    "3 aranıyor afişi 10 bedava dönüş verir; düellolar çok daha sık olur."
                }
            },
            // Alev Meyve
            [9] = new SlotLook
            {
                Accent = "FF5A2A", Panel = "240505", Super = "Her kazanç 10 katına çıkar",
                Tints = "E9402A FFB727 4FD85A 7F4ED8 BE48D8 E6922A EBD82E F03F3E FFD82B",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Eski usul: joker yok.",
                    "3, 4 ve 5 yıldız nerede olursa olsun 2, 10 ve 50 kat öder.",
                    "3 yıldız 15 bedava dönüş de verir; onlarda her kazanç 3 katına çıkar (süperde 10)."
                }
            },
            // Lokum Diyarı
            [10] = new SlotLook
            {
                Accent = "FF9AC8", Panel = "4A1030", Super = "Merdiven 10, 20, 30, 50, 100",
                Tints = "DA9451 D89440 D87B43 DB3D71 9DD84B 4AD8C2 DFA930 D8D0C8 D87E26",
                Rules = new[]
                {
                    "Aynı simgeden 8 ve daha çoğu nerede olursa olsun öder; kazananlar patlar, yenileri düşer.",
                    "Her patlama çarpanı bir basamak çıkarır: 1, 2, 3, 5.",
                    "4 cezve 12 bedava dönüş verir. Bedava dönüşte merdiven 3, 6, 9, 15, 30 olur."
                }
            },
            // Meyve Şenliği
            [11] = new SlotLook
            {
                Accent = "8AE05A", Panel = "143050", Super = "Çarpanlar çok daha sık gelir",
                Tints = "F03045 E5902C 8654D8 68DA3E BB55D8 E9D52D 425DE7 FFC833",
                Rules = new[]
                {
                    "Kenar kenara değen 5 ve daha çok aynı meyve öder ve patlar.",
                    "Bazı meyveler çarpan taşır; aynı kümedeki çarpanlar birbiriyle çarpılır, en çok 256.",
                    "3 altın ananas 10 bedava dönüş verir; çarpanlar 4 katlık ve çok daha sık gelir."
                }
            },
            // Oltacı Açık Denizde
            [24] = new SlotLook
            {
                Accent = "5AC8FF", Panel = "08243E", Super = "Ağ 2 kattan başlar", Stepped = 16, Steps = new[] { 3, 5, 10, 20, 50, 250, 1000 },
                Tints = "D1CAD9 D9994F B05EDD F0AA63 EE5347 D9B88B EE6A59 F99CBE D9CAC3 E75E59 5798E8 B768E5 73D991 F69E48 FFC95A E0A860 A6B9D9 799EDA E87F6C E4B46E 82D9C6 8AA0E0 A579DB FFD04E",
                Rules = new[]
                {
                    "20 çizgi ve dört satır, soldan sağa öder. Sekiz çeşit balığın üstünde 2 kattan 2.500 kata kadar para yazar.",
                    "3 dümen 10 bedava dönüş verir. Gelen her reis ekrandaki bütün balıkları toplar; balık yoksa ağını atıp balık çıkarabilir.",
                    "Her dördüncü reis 10 dönüş daha verir; ağın çarpanı 2, 3 ve sonunda 10 olur."
                }
            },
            // Korsan Koyu
            [25] = new SlotLook
            {
                Accent = "FFB84A", Panel = "2A1408", Super = "İki bayrak hazır başlar, sandıklar iki kat öder", Special = "üçü bir sandık açar",
                Tints = "D9A457 D9826A D9B798 D99952 D98E55 DBA660 E45855 5598E9 B86DEA 6AD98C F09749 FF5A4A FFC04A FFDC90",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. Korsan bayrağı jokerdir.",
                    "3 sandık 10 bedava dönüş verir. Bedava dönüşte gelen bayrak sonuna kadar yerinde kalır.",
                    "Harita parçaları birikir: her üç parça bir sandık açar, sandık 500 kata kadar para ve 2 dönüş verir."
                }
            },
            // Viking Baltası
            [26] = new SlotLook
            {
                Accent = "7AD0FF", Panel = "0E1C34", Super = "Çarpan 5'ten başlar, vikingler daha sık gelir", Stepped = 10, Steps = new[] { 2, 3, 4 }, Tall = true,
                Tints = "B1CBD9 DEB450 D9D796 E07851 D9A75A F97E6F 69EBFA 7AF8A6 E292F1 F7E16D FFC070 FFC070 FFC070 FFC070 FFB890",
                Rules = new[]
                {
                    "20 çizgi ve dört satır, soldan sağa öder. Dev viking orta üç makaraya düşen, boydan boya jokerdir.",
                    "Viking eksik göründüyse baltasıyla makarayı iter; her itiş çarpanı bir artırır.",
                    "3 uzun gemi 8 bedava dönüş verir. Bedava dönüşte çarpan bir daha geri dönmez."
                }
            },
            // Bozkır Sürüsü
            [27] = new SlotLook
            {
                Accent = "FF9A4A", Panel = "30140A", Super = "Jokerler en az 3 kat ve daha sık gelir",
                Tints = "D99D7F E5B84C D9B392 D99970 D9816F DE9E5B EB6155 5695E3 BC70DE 7BD975 F59F48 5ED9D3 FFA04A FFCB5B",
                Rules = new[]
                {
                    "Altı makara, dört satır: 4.096 yol. Soldan bitişik 3 ve daha çok makarada görülen simge öder.",
                    "Bizonlar makaralara sürü hâlinde, üst üste gelir. Gün batımı jokerdir.",
                    "3 madalyon 8 bedava dönüş verir; jokerler 2, 3 ya da 5 çarpan taşır, aynı yoldakiler birbiriyle çarpılır."
                }
            },
            // Elmas Yıldızı
            [28] = new SlotLook
            {
                Accent = "C88AFF", Panel = "1C0E3E", Super = "Çarpan 5'ten başlar, yıldızlar daha sık gelir",
                Tints = "EF5E53 E9B34E 82C3F4 F75661 5F86E3 6DE181 BE6AD9 F7AB4A FFE27A FFC870",
                Rules = new[]
                {
                    "10 çizgi iki yandan da öder: soldan sağa ve sağdan sola.",
                    "Orta üç makaraya düşen yıldız bütün makarasını joker yapar ve ötekiler bedelsiz yeniden döner.",
                    "3 kuyruklu yıldız 10 bedava dönüş verir; bedava dönüşte her yıldız çarpanı bir artırır."
                }
            },
            // Uzay Madencisi
            [29] = new SlotLook
            {
                Accent = "8A9AFF", Panel = "0E0C30", Super = "Çarpan 5'ten başlar, lazerler daha sık gelir", Stepped = 8, Steps = new[] { 2, 3 }, Special = "küme kalmayınca ateşlenir",
                Tints = "E28D5B 8DD95B 4FB4EE 52BDFE E25953 CD5FFD FEC249 FF8A5A F95D9B 66F3E5 F587D2",
                Rules = new[]
                {
                    "Kenar kenara değen 5 ve daha çok aynı simge öder ve patlar.",
                    "Küme kalmayınca tahtadaki lazerler ateşlenir: satırını, sütununu ya da ikisini siler, silinen her taş öder.",
                    "3 roket 10 bedava dönüş verir; bedava dönüşte ateşlenen her lazer çarpanı bir artırır."
                }
            },
            // Zümrüt Ejder
            [30] = new SlotLook
            {
                Accent = "5AF0A0", Panel = "06281E", Super = "Sikkeler en az 10 kat", Stepped = 12, Steps = new[] { 5, 20, 50 }, Lock = "Altı sikkeyle başlar, sikkeler kilitlenir.", Refill = "her yeni sikke hakları tazeler",
                Tints = "B0D978 F98A56 D96F3E D9CEAA FA6D48 C3C3D9 E16452 7BA6D9 CE80D9 93D97F F19D3D C8F0D8 FFB040 FFD25A FF7A5A FF9AC8 6AF0A0",
                Rules = new[]
                {
                    "20 çizgi ve dört satır, soldan sağa öder. İnci jokerdir, altın sikkelerin üstünde para yazar.",
                    "6 ve daha çok sikke yerine kilitlenir ve 3 hak başlar; her yeni simge hakları tazeler.",
                    "Zümrüt ejder gelirse o an görünen bütün değerlerin toplamını taşır. Tahta dolarsa 2.000 kat daha eklenir."
                }
            },
            // Dört Küp Altın
            [34] = new SlotLook
            {
                Accent = "6AE06A", Panel = "0A2E1A", Super = "Yoncalar en az 8 kat", Lock = "Altı yonca altınıyla başlar, altınlar kilitlenir.", Refill = "her yeni simge hakları tazeler",
                Notes = new[] { "joker", "değer taşır", "2, 3 ya da 5 ile katlar", "bütün değerleri toplar", "gizli ödül açar", "üç küpten birine döner" },
                Tints = "DD7646 F4BE4D D8AC4C 5BD870 D8A848 DF615D 5E9AE6 BA75E9 6ED890 EA9B55 66D873 FFC84A B878FF 5AA8FF FF5A5A FFC84A",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. Dört yapraklı yonca jokerdir, yonca altınlarının üstünde para yazar.",
                    "6 ve daha çok yonca altını yerine kilitlenir ve 3 hak başlar; her yeni simge hakları tazeler.",
                    "Mor küp bütün değerleri katlar, mavi küp hepsinin toplamını taşır, kırmızı küp gizli ödül açar, altın küp üçünden birine döner. Tahta dolarsa 3.000 kat eklenir."
                }
            },
            // Yılbaşı Hediyesi
            [35] = new SlotLook
            {
                Accent = "8AD0FF", Panel = "0E1A46", Super = "Bütün makaralar 5 kattan başlar",
                Notes = new[] { "hediyeden çıkan joker", "3 tanesi özelliği açar", "açılınca makara joker olur", "çarpanları ikiye katlar" },
                Tints = "D8565D D89068 D88E5C E1545B DC585E E0605E 609BE5 BA76E9 6ED891 EF9D57 7FC9F2 FFC84A FF5A5A A9E3FD",
                Rules = new[]
                {
                    "15 çizgi ve beş satır, soldan sağa öder. Hediye açılınca bulunduğu yerden en alta kadar joker olur.",
                    "Jokerler hediyenin çarpanını taşır; ekrandaki her Kutup Yıldızı çarpanları ikiye katlar.",
                    "3 kızak çanı 10 bedava dönüş verir. Bedava dönüşte her makaranın çarpanı birikir ve bir daha geri dönmez."
                }
            },
            // Gladyatör ve Goril
            [36] = new SlotLook
            {
                Accent = "FFB04A", Panel = "2A1006", Super = "Üç joker hazır başlar, kapışmalar daha sık olur",
                Notes = new[] { "joker", "3 tanesi özelliği açar", "gladyatör ile goril dövüşür" },
                Tints = "D8A143 C8A0A8 D89C3E D8555F F2C850 DB5D58 5893E1 B46FE6 69D88E E89B56 E7AE50 D8B684 FF9A4A",
                Rules = new[]
                {
                    "15 çizgi ve beş satır, soldan sağa öder. Kapışma simgesi makarasını boydan boya joker yapar.",
                    "Gladyatör kazanırsa makara 100 kata kadar çarpan taşır; goril kazanırsa çarpan küçüktür ama ekrana 5 jokere kadar saçar.",
                    "3 kolezyum 10 bedava dönüş verir. Gorilin saçtığı jokerler bedava dönüşün sonuna kadar yerinde kalır."
                }
            },
            // Acı Biber Fiesta
            [37] = new SlotLook
            {
                Accent = "FF7A3A", Panel = "3A0A24", Super = "Biberler en az 10 kat, iki joker hazır başlar",
                Notes = new[] { "joker", "3 tanesi özelliği açar", "para taşır", "bütün biberleri toplar" },
                Tints = "53AAD8 D88954 DA6B5B 5DD878 D85C5A DE615D 5E9AE5 B26EE2 6BD88F ED9E5A F7CE6B D86159 FF4A3A F2AE4C",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. Acı biberlerin üstünde para yazar.",
                    "Pinyata gelirse kırılır ve ekrandaki bütün biberleri toplar.",
                    "3 fiesta davulu 10 bedava dönüş verir. Biberler ve joker biberler yerinde kalır, pinyata gelene kadar birikir; son dönüşte kalanların hepsi ödenir."
                }
            },
            // Falcı Bacı
            [38] = new SlotLook
            {
                Accent = "D88AFF", Panel = "1E0A3A", Super = "Çarkın çarpanı en az 10",
                Tints = "D8A165 AC82F4 4C62DB 9F76D8 DEAC64 DA6258 5D99E3 AE6BDF 6BD88F E69853 EDA25A FFC85A",
                Rules = new[]
                {
                    "Her dönüşte makaralar 2 ile 8 satır arasında boy değiştirir: en çok 200.704 yol. Kazananlar patlar.",
                    "Kahve fincanı jokerdir; içinde olduğu kazanç ikiye katlanır.",
                    "4 kader çarkı bedava dönüş verir: çark önce dönüş sayısını (5-12), sonra bütün kazançların çarpanını (2-25) belirler."
                }
            },
            // Bilge Tanrıça
            [39] = new SlotLook
            {
                Accent = "8AC8FF", Panel = "0C2A5A", Super = "Bilgelik küreleri çok daha sık gelir",
                Notes = new[] { null, "500 kata kadar çarpar", "her patlamada biri kırılır" },
                Tints = "D89A3C 527BE3 D8AC4B D87E5B 77D86F F96273 5F93F5 61EE8B F2BB59 FFD26A 73C6FB E8DCC0",
                Rules = new[]
                {
                    "Aynı simgeden 8 ve daha çoğu nerede olursa olsun öder; kazananlar patlar, yenileri düşer.",
                    "En üst sıra mermer kapaklarla kapalıdır; her patlama bir kapağı kırar ve yerine simge gelir.",
                    "4 tanrıça 10 bedava dönüş verir. Bilgelik küreleri kazancı çarpar; bedava dönüşte değerleri birikir."
                }
            },
            // Kırk Ateş Yonca
            [40] = new SlotLook
            {
                Accent = "FF6A2A", Panel = "2A0606", Super = "Kart ikramiyesinde kupa ve maça çok daha sık",
                Tints = "F17056 D8A446 6AD875 8651D9 BC53D8 EE944D EFD852 D84A52 6EDD77 FFD24A",
                Rules = new[]
                {
                    "40 çizgi ve dört satır, soldan sağa öder. Ateş yoncası jokerdir ve üst üste gelir.",
                    "3, 4 ve 5 yıldız nerede olursa olsun 2, 10 ve 50 kat öder; 10 bedava dönüş de verir.",
                    "Bedava dönüşün sonunda 12 kapalı kart açılır: üç sinek 15, üç karo 40, üç kupa 120, üç maça 1.000 kat öder."
                }
            },
            // Tiki Adası
            [41] = new SlotLook
            {
                Accent = "5AE0C8", Panel = "0A2A3A", Super = "Üç kapak açık, çarpan 4'ten başlar",
                Notes = new[] { "joker", "3 tanesi özelliği açar", "bedava dönüşte çarpan +1", "bedava dönüşte açılır" },
                Tints = "D8695A 5C8AD8 E65B54 E19C4A D8975D EB5F87 DA615B 5D99E4 B16DE2 6BD88E FF7A3A FFB04A FFC84A D8B073",
                Rules = new[]
                {
                    "Altı makara, 729 yol. Tersine patlama: kazananlar yerinde durur, ötekiler yenilenir; kazanç büyüdükçe sürer.",
                    "En üst sıra bambu kapaklarla kapalıdır. Bedava dönüşte her büyüme bir kapağı sonuna kadar açar: 4.096 yola çıkar.",
                    "3 meşale 8 bedava dönüş verir. Altın maske, dönüşlerin sonuna kadar süren çarpanı bir artırır."
                }
            },
            // Ateş Geçidi
            [42] = new SlotLook
            {
                Accent = "FF7A2A", Panel = "200A1E", Super = "3 kat iki geçit hazır başlar",
                Notes = new[] { "3 tanesi özelliği açar", "atladıkça büyüyen joker" },
                Tints = "FC6C50 F89E3C F89F5B F6B344 83D2FE A5FD8F EB91FE F99645 C87AFF",
                Rules = new[]
                {
                    "Kenar kenara değen 5 ve daha çok aynı simge öder ve patlar; kümenin ardında geçit doğabilir. Geçit jokerdir.",
                    "Kazanca katılan geçit yan hücreye atlar, çarpanı bir büyür. İki geçit buluşursa çarpanları çarpılır, 100 kata kadar.",
                    "3 alev kapısı 10 bedava dönüş verir; bedava dönüşte geçitler sonuna kadar kalır."
                }
            },
            // Delilik Kitabı
            [43] = new SlotLook
            {
                Accent = "B88AFF", Panel = "120A2C", Super = "Bütün kazançlar 3 kat, ilk sayfa hep açık",
                Tints = "83D8C8 D8AA49 ED6774 60D88D 5B93F9 5EEF89 F36978 C67AFE B17BD8 70ECEB",
                Rules = new[]
                {
                    "Kenar kenara değen 4 ve daha çok aynı simge öder ve patlar. Patlayan her simge kitabı doldurur.",
                    "Sayfalar 7, 14, 27 ve 42'de açılır: iki joker, silinen satır ve sütun, jokere dönen simge, dev joker.",
                    "3 kadim mühür 8 bedava dönüş verir; her dönüşte ikiye ikilik dev joker belirir."
                }
            },
            // Kovboy Tilki
            [44] = new SlotLook
            {
                Accent = "FFA04A", Panel = "2A1408", Super = "Bronz para çıkmaz, altıpatlar daha sık gelir",
                Notes = new[] { "joker", "3 tanesi özelliği açar", "üstünde kurşun sayısı yazar", "1-4 kat", "5-20 kat", "25-100 kat", "150-500 kat", "paraları 10 kata kadar katlar", "bütün paraları toplar" },
                Tints = "D89B6C D87866 BBD879 D8AE72 DC655E 5D96E1 AF6CE1 6AD88E E69754 FFD24A FF9A5A C8D0E0 D88A4A D0D8E8 FFC84A 8AD0F2 5ED876 D8A45F",
                Rules = new[]
                {
                    "Kenar kenara değen 5 ve daha çok aynı simge öder ve patlar.",
                    "Kümeler bitince altıpatlar ateşlenir: vurduğu her simge 500 kata kadar para olur. Yonca paraları katlar, kese hepsini toplayıp tabancayı doldurur.",
                    "3 kovboy tilki 8 bedava dönüş verir; altıpatlar çok daha sık gelir, bazen iki tane birden."
                }
            },
            // Yuvarlanan Zarlar
            [45] = new SlotLook
            {
                Accent = "E08AFF", Panel = "2A0A3E", Super = "Her dönüşte iki zar gelir", Stepped = 11, Steps = new[] { 1, 2, 3, 4, 5, 6 },
                Notes = new[] { "3 tanesi özelliği açar", "yuvarlanan joker" },
                Tints = "E55B63 E3BB53 E0B356 D89B4A D84A52 D95D58 5B98E3 B36EE4 6FD891 E99B51 B87AFF FF5A6A E8E4F4 E8E4F4 E8E4F4 E8E4F4 E8E4F4 E8E4F4",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Joker zar orta üç makaraya düşer.",
                    "Zar yerinde yuvarlanır; kaç gelirse çevresindeki o kadar hücre joker olur.",
                    "3 şans yıldızı 8 bedava dönüş verir; bedava dönüşte her çevirmede en az bir zar vardır."
                }
            },
            // Kurt Gecesi
            [46] = new SlotLook
            {
                Accent = "8AB4FF", Panel = "0A1238", Super = "10 dönüş, çarpan 3'ten başlar, dev kurt çok daha sık", Centred = true,
                Notes = new[] { "joker", "3 tanesi özelliği açar", "üstünde kat yazar, kilitlenir" },
                Tints = "D88E68 D8915B D88F5A D87E58 E49867 669EDF BC82E2 7DD8AB E27E91 F9BE5A E48F55 FBE7A6",
                Rules = new[]
                {
                    "20 çizgi, soldan sağa öder. 6 ve daha çok dolunay düşünce dolunay turu başlar: aylar kilitlenir, 3 hakla boş yerler döner.",
                    "Her yeni ay hakları tazeler; sonunda ayların toplamı ödenir. Ekran aylarla dolarsa 1.000 kat eklenir.",
                    "3 kızıl kanyon 8 bedava dönüş verir: orta üç makarayı tek dev simge kaplar. Dev kurt çarpanı bir artırır, çarpan sona kadar kalır."
                }
            },
            // Yirmi Süper Meyve
            [47] = new SlotLook
            {
                Accent = "FF5A3A", Panel = "2E0408", Super = "Kart ikramiyesinde kupa ve maça çok daha sık", Doubles = true,
                Tints = "FB955A D84954 805BD8 B6E059 F8A954 F7EA64 6F5ADD D84A52 EC9052 D8A953",
                Rules = new[]
                {
                    "20 çizgi ve üç satır, soldan sağa öder. Ateşli joker üst üste gelir ve bütün meyvelerin yerine geçer.",
                    "3, 4 ve 5 yıldız nerede olursa olsun 2, 10 ve 50 kat öder; 8 bedava dönüş de verir. Sonunda kart ikramiyesi açılır.",
                    "Her kazancı ikiye katlayabilirsin: kapalı kartın rengini bil, en çok 5 kez."
                }
            },
            // Aztek Taşları
            [48] = new SlotLook
            {
                Accent = "4AE0B8", Panel = "06302E", Super = "Toplam çarpan 20'den başlar", Centred = true,
                Notes = new[] { "joker", "3 tanesi özelliği açar", "ortadaki kazancı çarpar" },
                Tints = "E54D56 5583E9 4FDA7B D8A84C D89E49 D8AA4C B9E25C D89B42 E4A24F 64D8D4",
                Rules = new[]
                {
                    "Üçe üç taş, 5 çizgi. Aynı üç taş bir çizgide yan yana gelince öder.",
                    "Yandaki makaranın orta gözünde duran taş bütün kazancı 15 kata kadar çarpar.",
                    "3 güneş taşı 8 bedava dönüş verir; bedava dönüşte orta gözden geçen çarpanlar toplanır ve sona kadar kalır."
                }
            },
            // Güneş Kitabı
            [49] = new SlotLook
            {
                Accent = "FFC23A", Panel = "2E1404", Super = "Seçilen simge hep değerli dörtlüden", Doubles = true,
                Tints = "D8B181 D8A248 E27D48 D8A746 E07062 609AE8 B67BE6 6BD899 EEAC63 D8A94F",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Güneş kitabı hem joker hem saçılımdır.",
                    "3 kitap 10 bedava dönüş verir; kitap açılır ve bir simge seçilir. O simge düştüğü makarayı boydan boya kaplar.",
                    "Her kazancı ikiye katlayabilirsin: kapalı kartın rengini bil, en çok 5 kez."
                }
            },
            // Yıldız Prensesi
            [50] = new SlotLook
            {
                Accent = "FF9AE8", Panel = "34165E", Super = "Dilek küreleri çok daha sık gelir", Centred = true,
                Notes = new[] { null, "500 kata kadar çarpar" },
                Tints = "D85073 D89D44 F8DA75 D8AB51 F1697C BA6CEE F7E569 5FEE93 63B6FD E382C3 9B6DD8",
                Rules = new[]
                {
                    "Aynı simgeden 8 ve daha çoğu ekranda nerede olursa olsun öder; kazananlar patlar, yenileri düşer.",
                    "Dilek küreleri 2 ile 500 kat arası çarpan taşır; dönüşün sonunda kürelerin toplamı kazancı çarpar.",
                    "4 yıldız prensesi 15 bedava dönüş verir; bedava dönüşte kürelerin değeri toplam çarpanda birikir."
                }
            },
            // Vahşi Altın Kasabası
            [51] = new SlotLook
            {
                Accent = "FFB43A", Panel = "3A1006", Super = "Üç şerif yıldızı hazır başlar",
                Notes = new[] { "2, 3 ya da 5 kat joker", "3 tanesi özelliği açar" },
                Tints = "D89066 D84C53 D8A17C D85760 D8A462 D8956D DD625D 5995E2 B16CE3 6BD88E E89853 D8A851 EEAE60",
                Rules = new[]
                {
                    "Dört satır, 40 çizgi, soldan sağa öder. Şerif yıldızı orta üç makaraya düşen jokerdir; 2, 3 ya da 5 kat taşır.",
                    "Bir çizgide birden çok yıldız varsa çarpanları toplanır.",
                    "3 gün batımı 8 bedava dönüş verir. Gelen her yıldız sona kadar yerinde kalır; iki gün batımı daha 4 dönüş ekler."
                }
            },
            // Ölü ya da Diri
            [52] = new SlotLook
            {
                Accent = "FFB04A", Panel = "220A10", Super = "Seçtiğin bedava dönüşte jokerler çok daha sık gelir",
                Tints = "D8AA4C D8905F D85953 607FD8 ED9560 D8675C 6E9BD8 AD7CD8 85D896 D89457 D9A464 EAA953",
                Rules = new[]
                {
                    "9 çizgi, soldan sağa öder. 3, 4 ve 5 çapraz tüfek nerede olursa olsun 4, 25 ve 1.000 kat öder; 12 bedava dönüş de verir.",
                    "Meyhanede jokerler yapışır, kazanç 2 katıyla ödenir. Tren soygununda her joker çarpanı 1 artırır, 1 dönüş ekler.",
                    "Öğle düellosunda jokerler yapışır; aynı yere yine joker gelince 2, sonra 3 kat olur. Her makarada joker varsa 5 dönüş eklenir."
                }
            },
            // Gece Konağı
            [53] = new SlotLook
            {
                Accent = "C89AFF", Panel = "180A34", Super = "Seçtiğin ev sahibinin gücü iki ile üç katına çıkar",
                Tints = "D8626F D8626D A48CD8 EB5F70 D865C6 D8A749 D85A66 7F7BD8 BC6ED8 71D8B3 D89963 D8505C D8A449",
                Rules = new[]
                {
                    "243 yol: soldan bitişik 3 ve daha çok makarada görülen simge öder. Kızıl ay doğarsa makaralar boydan boya joker olur.",
                    "3 aslan tokmağı konağın kapısını açar, ev sahibini sen seçersin. Leydi hep açıktır; ötekiler bonusa girdikçe açılır.",
                    "Leydi bütün kazançları çarpar, Kont art arda kazandırır; Yarasa Bey ve Gül Hanım simgeleri jokere çevirir."
                }
            },
            // Gök ile Yeraltı
            [54] = new SlotLook
            {
                Accent = "7AC8FF", Panel = "141036", Super = "Seçtiğin tarafta tanrılar çok daha sık çarpışır",
                Notes = new[] { "joker, çarpan taşıyabilir", "3 tanesi özelliği açar", "makarayı jokere çevirir" },
                Tints = "94FBFE FC7653 D8B055 DEB255 D8A23E DF7568 639DE7 AA81E3 75D8AD EFAE61 DAA655 F7AE55 E98147",
                Rules = new[]
                {
                    "Beşe beş alan, soldan sağa öder. Çarpışma simgesi düşen makarada iki tanrı dövüşür, makara kazananın çarpanıyla joker olur.",
                    "Bir çizgide birden çok joker makarası varsa çarpanları toplanır. Gökyüzü en çok 50, yeraltı en çok 200 kat verir.",
                    "3 tanrılar kapısında tarafını seçersin: gökyüzü 12 dönüş, sık çarpışma; yeraltı 10 dönüş, büyük çarpan."
                }
            },
            // Beş Aslan
            [55] = new SlotLook
            {
                Accent = "FFC23A", Panel = "3A0614", Super = "Çarpan 3 katıyla başlar, jokerler daha sık gelir",
                Tints = "E18D46 D84D50 F7C76D 64D8AA DEBAF7 D8625D 569FD8 C07AD8 63D8A3 E0A052 F1B558 F1C066",
                Rules = new[]
                {
                    "Altı makara, 2 ile 7 arası satır: en çok 117.649 yol. Kazanan simgeler patlar, yenileri düşer.",
                    "3 kızıl fener bedava dönüşü açar. Paketini sen seçersin: 20 dönüş küçük, 6 dönüş büyük joker çarpanı demektir.",
                    "Aynı yoldaki jokerlerin çarpanları toplanır. Gizemli paket ötekilerden birini rastgele verir."
                }
            },
            // Zengin Domuzcuk
            [56] = new SlotLook
            {
                Accent = "FF9AC8", Panel = "2A0A3E", Super = "Seçtiğin paketin çarpanı 5 katına çıkar",
                Notes = new[] { "3 kat joker", "3 tanesi özelliği açar" },
                Tints = "E98E9F D8A649 D9565C D89B3B D8B573 D85A72 538ED8 A76DD8 69D8A8 DB9C4F F4B050 F0B455",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Domuz Bey jokerdir, girdiği kazancı 3 katına çıkarır.",
                    "3 para kesesi bedava dönüşü açar. Paketini sen seçersin: 24 dönüş 2 kat, 16 dönüş 3 kat, 12 dönüş 4 kat, 8 dönüş 6 kat.",
                    "Bütün paketlerin ortalaması aynıdır: çok dönüş sakin, az dönüş heyecanlı oynar."
                }
            },
            // Gergedan Ovası
            [57] = new SlotLook
            {
                Accent = "FFB04A", Panel = "34140A", Super = "Çarpan 3 katıyla başlar, jokerler daha sık gelir",
                Tints = "BFC5D8 87A0D8 79D86C BC96D8 F282AB DD765A 61B4D8 C384D8 90D874 EAAC5F ECB256 D89F56",
                Rules = new[]
                {
                    "Altı makara, 2 ile 7 arası satır: en çok 117.649 yol. Kazanan simgeler patlar, yenileri düşer.",
                    "Gergedan sürüsü bir makarayı boydan boya doldurabilir. Savana güneşi jokerdir.",
                    "4 akasya 12 bedava dönüş verir; jokerler 2, 3 ya da 5 kat taşır, aynı yoldakilerin çarpanı toplanır."
                }
            },
            // Aztek Merdiveni
            [58] = new SlotLook
            {
                Accent = "5AE0B0", Panel = "0C2A1E", Super = "Basamaklar 5, 10, 15 ve 25 kat olur",
                Tints = "587ED8 D88D4E D85D60 64D890 8A6AD8 5DC1D8 B1BCD8 D8B371 D89E3F",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Kazanan taşlar patlar, üsttekiler düşer; aynı çevirmede yeni kazançlar gelebilir.",
                    "Art arda her kazanç merdivende bir basamak çıkar: 1, 2, 3 ve 5 kat. Kazanç bitince merdiven başa döner.",
                    "3 Altın Mühür 10 bedava düşüş verir; basamaklar 3, 6, 9 ve 15 kattır."
                }
            },
            // Mücevher Ustası
            [59] = new SlotLook
            {
                Accent = "C89AFF", Panel = "1E0A3E", Super = "Çarpan 5 katıyla başlar",
                Notes = new[] { "joker", "4 tanesi özelliği açar" },
                Tints = "F15768 AB61F2 5690F8 75E2A2 F19852 F6DB59 F583BE DDAC54 D89540",
                Rules = new[]
                {
                    "Sekize sekiz tahta: yan yana ya da alt alta değen en az 5 aynı taş patlar, yenileri düşer.",
                    "Küme kalmayınca usta sürpriz yapabilir: joker yağmuru, ikiz taşlar, dev mücevher, renk değişimi ya da tahtayı süpüren çekiç.",
                    "4 külçe 8 bedava dönüş verir. Patlayan her 40 taş çarpanı 2 artırır ve bir dönüş ekler."
                }
            },
            // Obur Tavşan
            [60] = new SlotLook
            {
                Accent = "FFB84A", Panel = "1E3410", Super = "Tavşan ikiye iki boyunda başlar",
                Notes = new[] { "joker, havuç yer", "3 tanesi özelliği açar", "tavşan yiyince joker olur" },
                Tints = "D85F5B 65D87B D89469 89B8E6 F8D95A E5844F E05151 7DD85C E64F7C F9AA4D ECB951 ED834B",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Tavşan jokerdir; ekranda havuç varsa hepsini yer, yediği yerler joker olur.",
                    "3 ay çiçeği 8 bedava dönüş verir. Tavşan her dönüşte tahtadadır ve yediği havuçlar birikir.",
                    "4, 8, 12 ve 16 havuçta tavşan bir boy büyür, beşe beşe kadar çıkar; her büyüme 3 dönüş ekler."
                }
            },
            // Altın Dokunuş
            [61] = new SlotLook
            {
                Accent = "FFD24A", Panel = "34200A", Super = "İki altın jokerle başlar",
                Notes = new[] { "1, 2 ya da 3 kat joker", "3 tanesi özelliği açar" },
                Tints = "DBB562 D89E41 D89F3F D8AB4C D89D3C D85E62 5A8FD8 AD6DD8 6AD89D D89D56 D8AB4E E5C467",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Altın El jokerdir ve 1, 2 ya da 3 kat taşır; ekrandaki jokerlerin katları toplanır.",
                    "3, 4 ya da 5 hazine kapısı 10, 12 ya da 15 bedava dönüş verir.",
                    "Bedava dönüşte altın el simgelere dokunur. Dokunduğu yer sona kadar altın joker kalır, katı toplama eklenir; en çok 9 altın joker olur."
                }
            },
            // Dev Meyveler
            [62] = new SlotLook
            {
                Accent = "FF6A7A", Panel = "3A0A1E", Super = "Dev meyve üçe üç boyunda başlar",
                Tints = "E25B64 F15160 9350D8 D94D57 EA904E EACC52 715AD8 D84C56 E6B84C E3B956",
                Rules = new[]
                {
                    "15 çizgi, soldan sağa öder. Ana oyunda tahtaya ikiye ikiden dörde dörde tek parça dev meyve inebilir.",
                    "3 çan 9 bedava dönüş verir; her dönüşte bir dev meyve gelir.",
                    "Dev meyve kazandırınca bir boy büyüyebilir, beşe beşe kadar çıkar; her büyüme bir dönüş ekler."
                }
            },
            // Yapışkan İkili
            [63] = new SlotLook
            {
                Accent = "6AF0FF", Panel = "2A0A44", Super = "Çarpan 6 katıyla başlar",
                Tints = "D85572 D8525C E18E40 8559D8 A392D8 4493D8 D89356 F9D062 D89760 74E083 E78457",
                Rules = new[]
                {
                    "10 çizgi, soldan sağa öder. Kazanan simgeler yerine yapışır, ötekiler yeniden döner.",
                    "Yeni eşleşme geldikçe dönüş sürer ve çarpan bir artar; kazanç zincir bitince ödenir.",
                    "3 balon sakız 10 bedava dönüş verir; çarpan dönüşler boyunca sıfırlanmaz, 50 kata kadar çıkar."
                }
            },
            // Para Treni
            [64] = new SlotLook
            {
                Accent = "FFB03A", Panel = "2A1420", Super = "Kondüktör trende başlar, her yeni yükte hepsini toplar",
                Lock = "En az üç dolu vagonla başlar, yükler yerinde kalır.", Refill = "her yeni yük hakları tazeler",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi seferi başlatır", "bahsin katını taşır", "bütün yükleri kendine ekler", "yükünü ötekilere dağıtır", "3 - 6 yükü ikiye katlar", "süper seferde her yeni yükte toplar" },
                Tints = "D8945F D89E7E DD875B D8A17E D86C5D 629BD8 B885D8 81D8A0 D8A153 F1B15B D8A653 D8BB8C D89D49 D8A57F D89A77 D8A957",
                Rules = new[]
                {
                    "Çizgiler soldan sağa öder. 3 ya da daha çok Altın Bilet treni kaldırır: her saçılım dolu bir vagonla başlar.",
                    "Seferde 3 hakkın var. Gelen her yük yerinde kalır ve hakları yeniden üçe tamamlar; boş çevirme bir hak götürür.",
                    "Toplayan bütün yükleri kendine ekler, Katlayan kendi yükünü dağıtır, Nişancı birkaç yükü ikiye katlar. Dolan tren 500 kat ekler."
                }
            },
            // Köpekbalığı Dalışı
            [65] = new SlotLook
            {
                Accent = "3AD0E8", Panel = "041E3A", Super = "Çarpan 5 kattan başlar",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi dalışı başlatır", "her karesi ayrı değer taşır", "hepsinin altından aynı şey çıkar" },
                Tints = "6198DF 7CD8D5 DEA15E A480DE D88441 ECAC45 50D8C9 DF7549 8ADBF8 F9975C D8A74C 6AD8A1",
                Rules = new[]
                {
                    "Çizgiler soldan sağa öder. Yosun bir makarayı kapatır; açılınca hepsinin altından aynı simge ya da altın köpekbalığı çıkar.",
                    "Yosun her çevirmede bir sıra aşağı kayar ve ekrandan çıkana kadar yeni çevirme verir.",
                    "3 su mayını dalışı başlatır: 2. ve 4. makara yosunla dolar. Yosun kaydıkça çarpan 1 artar, yosun bitmeden dalış bitmez."
                }
            },
            // Beyaz Tavşan
            [66] = new SlotLook
            {
                Accent = "FF9AD8", Panel = "2A1048", Super = "Bütün makaralar 6 sırayla başlar",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi özelliği açar", "makarasını bir sıra uzatır" },
                Tints = "D85F63 D88457 C16FDE D8A982 5EA4D8 E4647D 6A9AEF B383E9 70D8A7 F7B361 FBD663 EAC56C EFC17F",
                Rules = new[]
                {
                    "Soldan başlayıp yan yana 3 makarada aynı simge öder; sıranın önemi yok. Makaralar 2 ile 6 sıra arasında değişir.",
                    "Ana oyunda renkli duman tahtaya joker üfleyebilir. 3 cep saati 10 bedava dönüş verir.",
                    "Bedava dönüşte her pasta makarasını bir sıra uzatır ve o boy kalır. 8 sıraya çıkan makara 3 dönüş verir, çarpanı 1 artırır."
                }
            },
            // Rakun Soyguncu
            [67] = new SlotLook
            {
                Accent = "7AE06A", Panel = "141E3A", Super = "6 altın kareyle başlar, altın kareler hiç silinmez", Stepped = 10, Steps = new[] { 5, 25 },
                Notes = new[] { "3 tanesi özelliği açar", "altın kareleri açar", "bahsin katını öder", "yanındaki paraları katlar", "paraları toplar, kareleri yeniden açar" },
                Tints = "D8A34B D84D57 FEF671 659DE7 DB6A67 719BD8 B18CD8 7ED8A6 F9B251 FED557 D8814C 8CABD8 D9A746 5DD875 E0AE4A",
                Rules = new[]
                {
                    "Yan yana ya da alt alta değen en az 5 aynı simge patlar, üsttekiler düşer. Patladıkları kareler altın olur.",
                    "Gökkuşağı gelirse altın kareler açılır: para, komşu paraları katlayan yonca ya da hepsini toplayan çömlek çıkar.",
                    "3 rakun 8 bedava dönüş verir. Bedava dönüşte altın kareler gökkuşağı gelene kadar silinmez, birikir."
                }
            },
            // Yılan Meydanı
            [68] = new SlotLook
            {
                Accent = "8AE04A", Panel = "2E1A0A", Super = "Yılan 6 kare boyuyla başlar",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi özelliği açar", "yılan yutunca uzar" },
                Tints = "8494D8 D8A044 D8A648 D8A346 E78650 D87364 6FA1D8 AD81D8 86D880 E6AD60 F6BB59 DDAB65 F4B84A 65D867",
                Rules = new[]
                {
                    "Çizgiler soldan sağa öder. Ana oyunda bir yılan tahtaya süzülebilir; gövdesinin her karesi jokerdir.",
                    "3 meydan kapısı 8 bedava dönüş verir. Yılan tahtada kalır, her dönüşte 3 kare ilerler ve gövdesi jokerdir.",
                    "Yolundaki fareyi yutan yılan bir kare uzar, en çok 18 kare olur. Her üçüncü fare bir dönüş ekler."
                }
            },
            // Banka Soygunu
            [69] = new SlotLook
            {
                Accent = "FFC84A", Panel = "101A34", Super = "İki makara kasa olarak başlar",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi özelliği açar", "3 tanesi bir makarayı kasa yapar", "hepsi aynı simgeyle açılır" },
                Tints = "D8A988 D89F67 D8826B 60A0E3 D8A94B D86468 6395D8 A17CD8 78D8AF D8A357 F5C36D E6B76A D8A64E D8A647",
                Rules = new[]
                {
                    "4.096 yol: soldan başlayıp yan yana 3 makarada aynı simge öder, sıranın önemi yok.",
                    "Kasa kapıları birlikte açılır ve hepsinin içinden aynı simge çıkar.",
                    "3 banka 10 bedava dönüş verir. Toplanan her 3 külçe bir makarayı sona kadar kasaya çevirir ve 2 dönüş ekler."
                }
            },
            // Arı Kovanı
            [70] = new SlotLook
            {
                Accent = "FFC02A", Panel = "3A1E06", Super = "Üç arı yapışmış olarak başlar",
                Notes = new[] { "joker, 2. makaradan başlar", "3 tanesi özelliği açar" },
                Tints = "E1B34D D88C62 D89852 E8B14B D9545A EA7B5A 69A7EF C484EC 82D873 F3BC5D EBC45E E7B15B",
                Rules = new[]
                {
                    "Çizgiler soldan sağa öder. Ana oyunda kovan patlayıp tahtaya 3 ile 7 arı saçabilir; arılar jokerdir.",
                    "3 kovan 7 bedava dönüş verir. Bedava dönüşte konan her arı özellik bitene kadar yerinde kalır.",
                    "Gelen her arı kovanı doldurur. Beşinci arıda kovandan 3 arı daha çıkar ve bir dönüş eklenir."
                }
            }
        };
    }
}
