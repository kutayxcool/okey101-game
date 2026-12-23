using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // İkinci odadaki masanın üstüne kurulan bilgisayar: geniş ekran, kasa, klavye, fare ve iki hoparlör.
    internal static class HomePc
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static void Build(Transform g)
        {
            // Masanın önü (+Z) sandalyeye bakar.
            var d = Group(g, "Bilgisayar", P(2.59f, .77f, 4), 180);
            Material black = Finish(0x17181c, .55f), grey = Finish(0x3a3d45, .5f), key = Finish(0x26282e, .35f);

            // Ekran: ince çerçeve, metal ayak.
            var m = Root(d, "Ekran", P(-.10f, .335f, -.17f));
            m.localEulerAngles = P(-4, 0, 0);
            Soft(m, default, P(.82f, .47f, .035f), .012f, black, "Çerçeve");
            Soft(m, P(0, 0, -.03f), P(.46f, .26f, .05f), .02f, black, "Sırt");
            var art = new Material(Bootstrap.Current.unlit) { name = "Bilgisayar ekranı", mainTexture = Resources.Load<Texture2D>("Mobil/lobi") };
            art.SetTexture("_BaseMap", art.mainTexture);
            var q = Part(m, PrimitiveType.Quad, P(0, .006f, .0185f), P(.79f, .432f, 1), 0xffffff);
            q.localRotation = Quaternion.Euler(0, 180, 0);
            q.GetComponent<Renderer>().sharedMaterial = art;
            StreetKit.Sign(m, "ŞANS CEBİMDE", P(0, .02f, .0215f), .075f, new Color(1, .86f, .42f), 180);
            Box(m, P(.37f, -.222f, .019f), P(.012f, .005f, .003f), 0x4ae08a, true);
            Soft(d, P(-.10f, .10f, -.21f), P(.06f, .22f, .03f), .008f, grey, "Boyun");
            Soft(d, P(-.10f, .008f, -.18f), P(.30f, .016f, .20f), .007f, grey, "Taban");

            // Klavye: beş sıra tuş, altında ince ışık.
            var k = Group(d, "Klavye", P(-.13f, 0, .13f), 0);
            Soft(k, P(0, .012f, 0), P(.45f, .022f, .155f), .008f, black, "Gövde");
            Box(k, P(0, .004f, .080f), P(.43f, .005f, .003f), 0x8a4dff, true);
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 14; i++)
                {
                    if (row == 4 && i is > 3 and < 9) continue;
                    Soft(k, P(-.202f + i * .0311f, .027f, -.056f + row * .027f), P(.0262f, .010f, .0225f), .003f, key, "Tuş");
                }
            Soft(k, P(-.202f + 6 * .0311f, .027f, -.056f + 4 * .027f), P(.150f, .010f, .0225f), .003f, key, "Boşluk");

            // Fare ve altlığı.
            Soft(d, P(.27f, .003f, .14f), P(.24f, .005f, .20f), .002f, Finish(0x23305a, .1f), "Altlık");
            Put(d, "Fare", Loft((-.055f, .030f, -.018f, .018f, 2.4f), (-.03f, .036f, -.029f, .029f, 2.4f), (.01f, .034f, -.031f, .031f, 2.4f), (.05f, .020f, -.024f, .024f, 2.4f)), black, P(.27f, .012f, .14f), 90);
            Box(d, P(.27f, .0475f, .115f), P(.006f, .004f, .018f), 0x8a4dff, true);

            // Hoparlörler ekranın iki yanında.
            foreach (float x in new[] { -.62f, .42f })
            {
                var s = Group(d, "Hoparlör", P(x, 0, -.16f), x < 0 ? 14 : -14);
                Soft(s, P(0, .105f, 0), P(.095f, .21f, .11f), .012f, black, "Kutu");
                foreach (var (y, r) in new[] { (.145f, .040f), (.070f, .068f) })
                {
                    Disc(s, P(0, y, .056f), r + .008f, .004f, 0x4a4d55).localEulerAngles = P(90, 0, 0);
                    Disc(s, P(0, y, .058f), r, .004f, 0x101114).localEulerAngles = P(90, 0, 0);
                }
            }

            // Kasa masanın yanında yerde durur; camından ışık sızar.
            var t = Group(d, "Kasa", P(-.52f, -.77f, -.06f), 0);
            Soft(t, P(0, .24f, 0), P(.20f, .44f, .44f), .012f, black, "Kutu");
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Disc(t, P(x * .07f, .01f, z * .17f), .03f, .02f, 0x2a2c32);
            Box(t, P(0, .30f, .221f), P(.012f, .26f, .003f), 0x39c6ff, true);
            Disc(t, P(.06f, .42f, .222f), .018f, .004f, 0x4ae08a, true).localEulerAngles = P(90, 0, 0);
            Put(d, "Kablo", Tube(Smooth(6, P(-.10f, .12f, -.24f), P(-.20f, .02f, -.34f), P(-.36f, -.20f, -.385f), P(-.50f, -.42f, -.33f), P(-.52f, -.45f, -.27f)), .006f, 6), black);

            StreetKit.Blocker(d, P(-.10f, .30f, -.18f), P(.84f, .60f, .16f));
            var hit = Root(d, "Bilgisayarı aç", P(-.05f, .26f, .0f)).gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.20f, .60f, .62f);
            hit.isTrigger = true;
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Bilgisayarı aç";
            act.Use = () => g.GetComponentInParent<CareerRunner>().OpenPc();
        }
    }
}
