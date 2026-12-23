using UnityEngine;

namespace Okey.Game
{
    /// <summary>Slotların renkleri ve kural satırları (sıra: SlotLibrary).</summary>
    internal static class SlotLook
    {
        internal static readonly string[] Accent = { "FF7AC8", "B46AFF", "FFC72B", "FFB03A", "6AD0FF", "FF9A4A", "5AE0FF", "FFC72B", "FF7A3A", "FF5A2A", "FF9AC8", "8AE05A" };
        internal static readonly string[] Panel = { "4A1260", "2A1060", "120E3E", "2E1806", "0A2E4C", "2C1E48", "0C1018", "32081A", "260F06", "240505", "4A1030", "143050" };

        // Patlama rengi: simgenin baskın rengi.
        static readonly string[] tints =
        {
            "ED2C49 8C24E1 51D936 298FED E13D33 7B42D8 DE424C 9B40D8 F2C72A FA708B FFD84A",
            "E13D8C E0862C 813CDC D8323C 883CDA DD662A 57D842 D8593C",
            "FFB827 DB9F28 F0B437 D89A1F EC543A CC7AD8 F2BF31 7ED85F 689DD8 F1E763 82D8F6 97D2D8 D86CB8 F16234",
            "F0C859 D89C42 DF834D 60D8B8 E3533C 508BDB BC5ED8 78D869 EC852D F8B14E",
            "D8845E D89695 5FD873 F65642 D8A15F EE423F 3E89F1 B252F2 4ED875 F58332 E79A29 E74642 A1D972 5288E8 F18554 F7BB4D",
            "DCB873 DCA150 DF6F42 EC847F DF5438 EBDBB5 EC413D 3B87EF AF4DF1 4DD874 F48331 DF7147 D875A7",
            "99D6E8 EA4053 3FDA74 447CEF A64DED EB5236 3D90ED AF4FED 50D86E F3A32C DB3A34 FFC02A",
            "D85D40 D87F27 8299D8 DD5163 D8BB9B D8524B 5B7FD8 81D89D C374D8 EB822F D8C349 FFC032",
            "D87653 D85949 D89161 D88851 D88346 E04538 4680D9 B25ED8 77D873 F08830 FF8E34 DCA967 FF5A30",
            "E9402A FFB727 4FD85A 7F4ED8 BE48D8 E6922A EBD82E F03F3E FFD82B",
            "DA9451 D89440 D87B43 DB3D71 9DD84B 4AD8C2 DFA930 D8D0C8 D87E26",
            "F03045 E5902C 8654D8 68DA3E BB55D8 E9D52D 425DE7 FFC833"
        };
        static readonly Color[][] made = new Color[12][];
        internal static Color Tint(int game, int symbol)
        {
            made[game] ??= System.Array.ConvertAll(tints[game].Split(' '), h => ScreenKit.Hex(h));
            return symbol >= 0 && symbol < made[game].Length ? made[game][symbol] : Color.white;
        }

        internal static readonly string[][] Rules =
        {
            new[] { "Aynı simgeden 8 ve daha çoğu ekranda nerede olursa olsun öder; kazananlar patlar, yenileri düşer.", "4 lolipop 10 bedava dönüş verir. Bedava dönüşte gelen şeker bombaları 100 kata kadar çarpan taşır.", "Dönüşün sonunda bombaların toplamı bütün kazancı çarpar. 3 lolipop daha 5 dönüş ekler." },
            new[] { "Kenar kenara değen 5 ve daha çok aynı jöle öder ve patlar.", "Patlayan karede iz kalır; aynı kare yine patlarsa çarpan olur ve 128 kata kadar ikiye katlanır.", "3 sakız makinesi 10 bedava dönüş verir. Bedava dönüşte izler hiç silinmez." },
            new[] { "Aynı simgeden 8 ve daha çoğu nerede olursa olsun öder; kazananlar patlar, yenileri düşer.", "Çarpan küreleri her an gelebilir, 500 kata kadar değer taşır ve kazancı çarpar.", "4 tanrı 15 bedava dönüş verir. Bedava dönüşte kürelerin değeri birikir, bir daha sıfırlanmaz." },
            new[] { "10 çizgi, soldan sağa öder. Kitap bütün simgelerin yerine geçer.", "3 kitap 10 bedava dönüş verir ve bir simge seçilir.", "Seçilen simge makaraları boydan boya kaplar ve yan yana olmasa da bütün çizgilerden öder." },
            new[] { "10 çizgi, soldan sağa öder. Balıkların üstünde para yazar.", "3 fener 10 bedava dönüş verir. Gelen her balıkçı ekrandaki bütün balıkları toplar.", "Her dördüncü balıkçı 10 dönüş daha verir; ağın çarpanı 2, 3 ve sonunda 10 olur." },
            new[] { "20 çizgi, soldan sağa öder. Kulübe jokerdir ve orta üç makarada çıkar.", "Her kulübe çizgisini 2 ya da 3 ile çarpar; aynı çizgideki çarpanlar toplanır.", "3 pati 12 bedava dönüş verir. Bedava dönüşte gelen kulübe sonuna kadar yerinde kalır." },
            new[] { "Her dönüşte makaralar 2 ile 7 satır arasında boy değiştirir: en çok 117.649 yol.", "Soldan bitişik 3 ve daha çok makarada görülen simge öder ve patlar. Dinamit jokerdir.", "4 altın külçe 12 bedava dönüş verir. Her patlama çarpanı bir artırır, çarpan geri dönmez." },
            new[] { "20 çizgi, soldan sağa öder. Altın küplerin üstünde para yazar.", "6 ve daha çok küp yerine kilitlenir ve 3 hak başlar; her yeni küp hakları tazeler.", "Haklar bitince küplerin hepsi ödenir. 15 hücre dolarsa 1.000 katlık büyük ikramiye eklenir." },
            new[] { "15 çizgi, soldan sağa öder. Düello simgesi makarasını boydan boya joker yapar.", "Düelloyu kazanan kovboyun çarpanı 100 kata kadar çıkar ve o makaradan geçen çizgileri çarpar.", "3 aranıyor afişi 10 bedava dönüş verir; düellolar çok daha sık olur." },
            new[] { "10 çizgi, soldan sağa öder. Eski usul: joker yok.", "3, 4 ve 5 yıldız nerede olursa olsun 2, 10 ve 50 kat öder.", "3 yıldız 15 bedava dönüş de verir; onlarda her kazanç 3 katına çıkar (süperde 10)." },
            new[] { "Aynı simgeden 8 ve daha çoğu nerede olursa olsun öder; kazananlar patlar, yenileri düşer.", "Her patlama çarpanı bir basamak çıkarır: 1, 2, 3, 5.", "4 cezve 12 bedava dönüş verir. Bedava dönüşte merdiven 3, 6, 9, 15, 30 olur." },
            new[] { "Kenar kenara değen 5 ve daha çok aynı meyve öder ve patlar.", "Bazı meyveler çarpan taşır; aynı kümedeki çarpanlar birbiriyle çarpılır, en çok 256.", "3 altın ananas 10 bedava dönüş verir; çarpanlar 4 katlık ve çok daha sık gelir." }
        };

        /// <summary>Satın alma sayfasında süper dönüşün farkı.</summary>
        internal static readonly string[] Super =
        {
            "Bütün bombalar en az 20 kat", "Bütün izler 2 kattan başlar", "Küreler çok daha sık gelir", "Yalnız değerli simgeler seçilir", "Ağ 2 kattan başlar", "Üç kulübe hazır başlar",
            "Çarpan 10'dan başlar", "Küpler en az 15 kat", "Her dönüşte düello var", "Her kazanç 10 katına çıkar", "Merdiven 10, 20, 30, 50, 100", "Çarpanlar çok daha sık gelir"
        };
    }
}
