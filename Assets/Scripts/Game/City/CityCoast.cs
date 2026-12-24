using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // RichCity'nin ortak Boğaz'ı: Beylerbeyi ile Fener Burnu aynı denize, aynı karşı kıyıya ve aynı köprüye bakar.
    // Çerçeve: x evin yerelindeki x ile aynıdır, kıyı z = Bosphorus.Shore (Fener Burnu'nun rıhtımı).
    internal static class CityCoast
    {
        internal const float Z = RichCity.Coast + 9.1f - Bosphorus.Shore;
        internal const float Upper = RichCity.Coast + 18.9f - Z;    // Beylerbeyi yalılarının önündeki kıyı daha içeridedir

        internal static Transform Root { get; private set; }
        internal static Transform Lamps { get; private set; }
        internal static Sea Sea { get; private set; }

        internal static void Build(Transform city)
        {
            Root = Shapes.Root(city, "Boğaz", new Vector3(-StreetBuilder.Offset.x, .12f, Z));
            Lamps = Shapes.Root(Root, "Gece ışıkları");
            Sea = Shapes.Root(Root, "Deniz").gameObject.AddComponent<Sea>();
            Sea.Init();
            Bosphorus.OtherSide(Root, Lamps, -270, 290);
            // Köprünün kara ayağı sahil yolunun batı ucundadır; tabliye yolun üstünden geçip sırtlara iner.
            Bosphorus.Bridge(Root, Lamps, new Vector3(-117, 0, 31.5f), new Vector3(-134, 0, 113));
            Ferry.Build(Root);
            StreetBuilder.SetLayer(Root, StreetBuilder.Outside);
        }
    }
}
