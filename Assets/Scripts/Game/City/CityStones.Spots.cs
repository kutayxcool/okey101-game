namespace Okey.Game
{
    // Otuz taşın yerleri: x ve z evin yereli, y sokağın üstü. Yükseklik altındaki yüzeyden bulunur; sıra kayıt biçimidir.
    // Hepsine yürüyerek varıldığını sehir:17 denetler.
    internal sealed partial class CityStones
    {
        internal static readonly (float x, float y, float z, string Hint)[] Spots =
        {
            (-19, .2f, 2.5f, "Kendi sokağında, evinin karşı kaldırımında duvarın dibinde."),
            (-32, .2f, -125, "Veysel Usta'nın arsasında, en arkadaki hurdaların yanında."),
            (-141, .2f, -101, "Bahçe Sokağı'nın ortasında, batı kaldırımında."),
            (-110.5f, .2f, -53.5f, "Çiçek Sokağı'nda, güney kaldırımının duvar dibinde."),
            (-104.5f, .2f, -191, "Çınaraltı Meydanı'nın batı köşesinde."),
            (-80, .2f, -187.5f, "Ulu çınarın arkasında, meydanda."),
            (-45, .2f, -191, "Çınaraltı Meydanı'nın doğu köşesinde."),
            (-71.5f, .2f, 105, "Sahil Yolu'nda, Beylerbeyi Kahvehanesi'nin yanında."),
            (-90, .2f, 95, "Sahil Yolu'nun bittiği yerde, bariyerin dibinde."),
            (-25, .2f, 118, "Beylerbeyi rıhtımının ucunda, su kenarında."),
            (4.5f, .2f, 129, "Balıkçı iskelesinin en ucunda, fenerin altında."),
            (55, .2f, 108, "Kordonda, denize bakan bankların arkasında."),
            (44, .2f, 45, "Fener Burnu'nun bahçesinde, batı çitinin dibinde."),
            (85, .2f, 69.5f, "Fener Burnu'ndaki sarayın yanında, çiçek tarhının ucunda."),
            (-78.9f, 18.6f, -95.8f, "Eski Yokuş'taki Yangın Kulesi'nin en tepesinde."),
            (-69.9f, 3.3f, -77.9f, "Halka Sokağı'nın kuzeyinde, bahçe duvarının dibinde."),
            (145, .2f, 65, "Bahçeli evin arka bahçesinde."),
            (162.4f, .2f, 77.4f, "Boğaz Villası'nın bahçe duvarında."),
            (-27, .2f, 114.7f, "Sahil Parkı'nda, şehrin adını yazan büyük harflerin arkasında."),
            (113, .2f, 5.5f, "Benzinliğin arka köşesinde."),
            (105.5f, .2f, -88, "Sanayi sitesinin avlusunda, tezgâhların yanında."),
            (109, .2f, -54.5f, "Küçük evin arka bahçesinde."),
            (122.5f, .2f, -188.5f, "Altın Galeri'nin salonunda, arka camın önünde."),
            (52, .2f, -156, "Risk - Rich'in kapısının yanında, saksıların arasında."),
            (32, .2f, -76.5f, "Kervan Geçidi'nde, sedirin yanında."),
            (64.9f, .8f, -41.5f, "Kapalı Çarşı'nın ortasındaki şadırvanın kenarında."),
            (77.3f, .2f, -33.7f, "Kuyumcu Narin'in dükkânında, tezgâhın öte yanında."),
            (55.5f, .2f, -5.4f, "Çeşme Avlusu'nun köşesinde."),
            (49, .2f, -109, "Depolar'da, konteynerlerin arasındaki dar geçitte."),
            (70.7f, .2f, -76.6f, "Depo 2'nin içinde, rafların sonunda."),
        };
    }
}
