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
            }
        };
    }
}
