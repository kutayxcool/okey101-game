using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Sanayi sitesinin durağan görünümü.
    internal sealed partial class CityWorks
    {
        const int Iron = 0x303b42, Zinc = 0xb4c1c2, Cream = 0xffedc2, Stripe = 0xffc434;
        const int Pine = 0x134739, Red = 0xbb392c, Oak = 0x875131;

        static void Site(Transform g, Transform night, System.Random r)
        {
            Yard(g, r);
            Gate(g, night);
            Hall(g, night);
            RepairBay(g);
            PaintBay(g);
            GarageBay(g);
            Salvage(g);
            Corner(g, night);
        }

        static void MarkSpace(Transform g, float x, float z, float w, float d, string label)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Box(g, P(x + s * (w - .08f) / 2, .124f, z), P(.08f, .008f, d), Stripe);
                Box(g, P(x, .124f, z + s * (d - .08f) / 2), P(w - .16f, .008f, .08f), Stripe);
            }
            Sign(g, label, P(x, .134f, z), label.Length == 1 ? .8f : .36f, Rgb(Stripe))
                .transform.localEulerAngles = P(90, 180, 0);
        }

        static void Yard(Transform g, System.Random r)
        {
            Slab(g, P(0,.06f,-Deep/2), P(Half*2,.12f,Deep), CityYard.Lot, 3, true, "Beton zemin");
            CityStation.Apron(g, -5.2f, 5.2f);
            CityStation.Stain(g, -7.2f, -5, .76f);
            CityStation.Stain(g, -11, -8, .48f);
            CityStation.Stain(g, 6.7f, -7, .54f);
            MarkSpace(g, 0, -6.4f, 1.8f, 3, "BOYA");
            MarkSpace(g, -9.2f, -6.4f, 1.8f, 3, "TAMİR");
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 13.9f;
                Slab(g, P(x, 1.32f, -4.8875f), P(.2f, 2.4f, 8.975f), Brick, 1.5f, true, "Yan duvar");
                Slab(g, P(x, 1.32f, -13.9125f), P(.2f, 2.4f, 8.175f), Brick, 1.5f, true, "Atölye duvarı");
                Slab(g, P(s * 13.9125f, 2.52f, -9.6f), P(.175f, 4.8f, .45f), Steel, 1, true, "Köşe");
                Box(g, P(x, 2.56f, -4.8875f), P(.2f, .08f, 8.975f), Pine);
            }
            Slab(g, P(0, 1.32f, -17.9f), P(27.6f, 2.4f, .2f), Brick, 1.5f, true, "Arka duvar");
            CityStation.Backdrop(g, Half, Deep, r, false); // arkası Depolar'ın avlusudur
        }

        static void Gate(Transform g, Transform night)
        {
            foreach (int s in new[] { -1, 1 })
            {
                // Dikmenin iç kenarı 5,60, dış kenarı 6,10.
                float x = s * 5.85f;
                Slab(g, P(x, 2.62f, -.25f), P(.5f, 5, .5f), Plaster(0xefe1bb), 2, true, "Kapı ayağı");
                Slab(g, P(s * 10.05f, .57f, -.25f), P(7.9f, .9f, .3f), Brick, 1.5f, true, "Ön duvar");
                Blocker(g, P(s * 10.05f, 1.57f, -.25f), P(7.9f, 1.1f, .08f));
                foreach (float y in new[] { 1.06f, 2.08f })
                    Box(g, P(s * 10.05f, y, -.25f), P(7.9f, .08f, .12f), Pine);
                for (int i = 0; i < 40; i++)
                    Box(g, P(s * (6.2f + .197f * i), 1.57f, -.25f), P(.036f, .94f, .036f), Iron);
                Box(g, P(x, 5.18f, -.25f), P(.6f, .12f, .62f), Cream);
                Box(g, P(x, 3.75f, -.58f), P(.32f, .16f, .16f), Iron);
                Box(g, P(x, 3.64f, -.58f), P(.27f, .06f, .13f), Cream, true);
                Lamp(night, P(x, 3.4f, -.87f), 3.8f, Rgb(Cream), 7);
            }
            Box(g, P(0, 4.62f, -.25f), P(11.2f, 1, .46f), Pine);
            foreach (int s in new[] { -1, 1 })
            {
                float z = -.25f + s * .26f, yaw = s == 1 ? 180 : 0;
                foreach (float y in new[] { 4.16f, 5.08f })
                    Box(g, P(0, y, -.25f + s * .245f), P(11.18f, .055f, .03f), Cream);
                Sign(g, "RICHCITY SANAYİ SİTESİ", P(0, 4.78f, z), .55f, Rgb(Cream), yaw);
                Sign(g, "TAMİR · BOYA · PLAKA · GARAJ", P(0, 4.33f, z), .21f, Rgb(Stripe), yaw);
            }
        }

        static void Hall(Transform g, Transform night)
        {
            var lime = Plaster(0xd6d2bb);
            Slab(g, P(0, 3.72f, -17.9f), P(27.6f, 2.4f, .2f), lime, 2, true, "Arka cephe");
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float x in new[] { 4.7f * s, 13.6f * s })
                {
                    Box(g, P(x, 2.52f, -9.6f), P(.45f, 4.8f, .45f), Iron);
                    Blocker(g, P(x, 2.52f, -9.6f), P(.45f, 4.8f, .45f));
                    for (int i = 0; i < 4; i++)
                        Box(g, P(x, .32f + i * .23f, -9.365f), P(.43f, .105f, .02f), Stripe);
                }
                Slab(g, P(s * 4.7f, 2.52f, -13.8125f), P(.3f, 4.8f, 7.975f), lime, 2, true, "Bölme");
                Slab(g, P(s * 13.9f, 3.72f, -13.9125f), P(.2f, 2.4f, 8.175f), lime, 2, true, "Yan cephe");
                var side = Group(g, "Üst pencereler", P(s * 14, 0, -13.8f), s * 90);
                for (int i = -2; i <= 2; i++)
                {
                    float u = i * 1.35f;
                    Box(side, P(u, 4, .03f), P(1.31f, 1, .06f), Iron);
                    foreach (int k in new[] { -1, 1 })
                        Box(side, P(u + k * .31f, 4, .07f), P(.57f, .86f, .02f), 0x89a5ac);
                }
                Sign(side, "SANAYİ   •   SERVİS", P(0, 3, .025f), .42f, Rgb(0x948c78), 180);
                Disc(side, P(3.68f, 2.52f, .07f), .14f, 4.8f, Zinc);
                foreach (float y in new[] { 1, 3.4f, 4.76f })
                    Disc(side, P(3.68f, y, .07f), .17f, .05f, Iron);
            }
            SawRoof(g);
            Fascia(g, night, -9.15f, 8.45f, "RIFAT USTA", "MOTOR VE OTO TAMİR", 0x162e54, Stripe);
            Fascia(g, night, 0, 8.95f, "BOYA · PLAKA · NEON", "KADİR USTA", 0x45205c, 0x38ffdf);
            Fascia(g, night, 9.15f, 8.45f, "GARAJ", "MOTORUN BURADA BEKLER", 0x282c33, 0xff812b);
        }

        static void SawRoof(Transform g)
        {
            // Üç dişin yan kapakları ve dik ışıklıkları.
            var cap = Prism(new[] { new Vector2(0, 0), new Vector2(.84f, 0), new Vector2(0, 2.8f) }, .12f);
            for (int i = 0; i < 3; i++)
            {
                float z = -18 + i * 2.8f;
                Slant(g, -14, 14, z, 5.76f, z + 2.8f, 4.92f, .1f, Steel);
                foreach (float x in new[] { -13.88f, 14f })
                    Put(g, "Diş kapağı", cap, Siding, P(x, 4.92f, z)).localEulerAngles = P(0, 0, 90);
                Box(g, P(0, 5.332f, z + .025f), P(27.76f, .824f, .05f), 0x65808a);
                for (int k = -6; k <= 6; k++)
                    Box(g, P(k * 2.1f, 5.32f, z + .075f), P(.07f, .8f, .05f), Iron);
            }
            Box(g, P(0, 4.97f, -9.4875f), P(28, .1f, .225f), Iron);
            var baseMesh = Prism(new[] { new Vector2(.145f, -.35f), new Vector2(.16f, -.35f),
                new Vector2(.16f, .35f), new Vector2(-.065f, .35f) }, .7f);
            foreach (float x in new[] { -9.15f, 0, 9.15f })
            {
                var vent = Group(g, "Havalandırma", P(x, 5.44f, -13.8f));
                Slant(vent, -.49f, .49f, -.5f, .15f, .5f, -.15f, .04f, Steel);
                Put(vent, "Baca kaidesi", baseMesh, Steel, P(.35f, 0, 0)).localEulerAngles = P(0, 0, 90);
                Disc(vent, P(0, .45f, 0), .67f, .58f, Zinc);
                for (int j = 0; j < 4; j++)
                    Disc(vent, P(0, .755f + .08f * j, 0), .84f, .03f, Iron);
                for (int j = 0; j < 3; j++)
                    Disc(vent, P(0, .795f + .08f * j, 0), .54f, .05f, 0x19232a);
                Disc(vent, P(0, 1.05f, 0), .94f, .08f, Zinc);
            }
        }

        static void Fascia(Transform g, Transform night, float x, float w, string title, string sub, int bg, int ink)
        {
            Slab(g, P(x, 3.51f, -9.6f), P(w, .92f, .1f), Shutter, 1.5f, false, "Kepenk");
            Box(g, P(x, 3, -9.6f), P(w, .1f, .14f), Iron);
            Box(g, P(x, 4.445f, -9.6f), P(w, .95f, .44f), bg);
            Sign(g, title, P(x, 4.59f, -9.34f), .49f, Rgb(ink), 180);
            Sign(g, sub, P(x, 4.18f, -9.34f), .23f, Rgb(Cream), 180);
            float a = w / 2 - .09f;
            if (x == 0)
                Put(g, "Neon çerçeve", Tube(new[] { P(-a, 4.03f, 0), P(a, 4.03f, 0),
                    P(a, 4.86f, 0), P(-a, 4.86f, 0) }, .028f, 8, true), Paint(ink, true), P(0, 0, -9.352f));
            else foreach (float y in new[] { 4.025f, 4.87f })
                Box(g, P(x, y, -9.36f), P(w - .1f, .05f, .04f), ink);

            Box(g, P(x == 0 ? 0 : x + Mathf.Sign(x) * .175f, 4.82f, -12.4f), P(w + (x == 0 ? .3f : .5f), .2f, .18f), Iron);
            foreach (int s in new[] { -1, 1 })
                Disc(g, P(x + s, 4.51f, -12.4f), .03f, .42f, Zinc);
            Box(g, P(x, 4.24f, -12.4f), P(2.6f, .12f, .36f), Iron);
            Box(g, P(x, 4.15f, -12.4f), P(2.45f, .06f, .29f), 0xf4fbff, true);
            Lamp(night, P(x, 3.91f, -12.4f), 5.5f, Rgb(0xe5f5ff), 9);
        }

        static void TyreAt(Transform g, Vector3 at)
        {
            var path = Arc(Vector3.zero, .264f, 0, 345, 23);
            Put(g, "Lastik", Tube(path, .105f, 12, true), Paint(0x191c20), at);
        }

        static void RepairBay(Transform g)
        {
            var lift = Group(g, "İki direkli lift", P(-9.5f, 0, -13.2f));
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 1.43f;
                Box(lift, P(x, .19f, 0), P(.74f, .14f, .86f), Iron);
                Box(lift, P(x, 1.96f, 0), P(.32f, 3.4f, .38f), 0x265491);
                Box(lift, P(x, 3.72f, 0), P(.36f, .12f, .42f), Stripe);
                Box(lift, P(x, 1.41f, .21f), P(.23f, 1.94f, .04f), Zinc);
                Box(lift, P(s * 1.155f, 1.38f, 0), P(.23f, .26f, .36f), Stripe);
                Box(lift, P(s * .82f, 1.53f, 0), P(.44f, .18f, 3.56f), Iron);
                Box(lift, P(s * .82f, 1.53f, 1.79f), P(.4f, .14f, .02f), Stripe);
            }
            Automobile(lift, P(0, 1.62f, 0), -90, 0x91c7cc, CarStyle.Hatch);
            Blocker(lift, P(0, .87f, 0), P(3.56f, 1.5f, 4));
            Box(lift, P(.43f, .265f, .83f), P(.43f, .29f, .27f), Iron);
            Box(lift, P(.43f, .43f, .83f), P(.45f, .04f, .29f), Red);
            foreach (float x in new[] { .28f, .58f }) Disc(lift, P(x, .48f, .83f), .05f, .06f, Zinc);
            Disc(lift, P(-.34f, .19f, .17f), .68f, .14f, Iron);
            Disc(lift, P(-.34f, .264f, .17f), .59f, .008f, 0x39281e);

            var bench = Group(g, "Usta tezgâhı", P(-9, 0, -17.8f));
            Box(bench, P(0, .56f, .42f), P(3.5f, .88f, .8f), 0x405b65);
            Block(bench, P(0, 1.06f, .45f), P(3.7f, .12f, .9f), Planks, Oak);
            Blocker(bench, P(0, .62f, .45f), P(3.7f, 1, .9f));
            Box(bench, P(0, 1.96f, .05f), P(3.5f, 1.38f, .1f), Iron);
            for (int i = 0; i < 12; i++)
            {
                float x = -1.43f + .26f * i, h = .36f + .045f * (i % 6);
                Box(bench, P(x, 2.26f - h / 2, .125f), P(.052f, h, .05f), Zinc);
                Box(bench, P(x, 2.35f, .13f), P(.135f, .18f, .06f), i < 6 ? Red : Stripe);
                Box(bench, P(x, 2.23f - h, .126f), P(.112f, .06f, .052f), Zinc);
            }
            Disc(bench, P(1.14f, 1.18f, .65f), .39f, .12f, Iron);
            Box(bench, P(1.14f, 1.31f, .65f), P(.48f, .14f, .22f), Red);
            foreach (float x in new[] { 1.02f, 1.26f })
                Box(bench, P(x, 1.46f, .65f), P(.1f, .16f, .27f), Zinc);
            Line(bench, P(1.38f, 1.31f, .65f), P(1.58f, 1.31f, .65f), .045f, Iron);
            Line(bench, P(1.58f, 1.15f, .65f), P(1.58f, 1.47f, .65f), .023f, Zinc);

            var cart = Group(g, "Takım arabası", P(-6.23f, 0, -15.5f), -15);
            foreach (float x in new[] { -.41f, .41f }) foreach (float z in new[] { -.22f, .22f })
                Disc(cart, P(x, .21f, z), .18f, .08f, Iron).localEulerAngles = P(90, 0, 0);
            Box(cart, P(0, .71f, 0), P(1, .82f, .6f), Red);
            for (int i = 0; i < 5; i++)
                Box(cart, P(0, .44f + .15f * i, .325f), P(.85f, .034f, .05f), Zinc);
            Blocker(cart, P(0, .62f, 0), P(1, 1, .66f));

            var rack = Group(g, "Lastik rafı", P(-12.33f, 0, -17.24f));
            foreach (float x in new[] { -1.02f, 1.02f })
                Box(rack, P(x, 1.32f, 0), P(.08f, 2.4f, .92f), Iron);
            foreach (float y in new[] { .26f, 1.04f, 1.82f })
            {
                Box(rack, P(0, y, 0), P(1.96f, .08f, .9f), Zinc);
                foreach (float x in new[] { -.47f, .47f })
                    for (int j = 0; j < 3; j++) TyreAt(rack, P(x, y + .145f + j * .21f, 0));
            }
            Blocker(rack, P(0, 1.32f, 0), P(2.12f, 2.4f, .92f));
            var pump = Group(g, "Kompresör", P(-12.84f, 0, -14));
            foreach (float z in new[] { -.45f, .45f })
                Box(pump, P(0, .22f, z), P(.43f, .2f, .11f), Iron);
            Disc(pump, P(0, .62f, 0), .6f, 1.48f, Red).localEulerAngles = P(90, 0, 0);
            Box(pump, P(0, 1.07f, 0), P(.4f, .3f, .63f), Iron);
            for (int i = -3; i <= 3; i++) Box(pump, P(0, 1.25f, i * .08f), P(.38f, .06f, .04f), Zinc);
            Blocker(pump, P(0, .7f, 0), P(.6f, 1.16f, 1.48f));
        }

        static void PaintBay(Transform g)
        {
            Block(g, P(0, .125f, -13.8f), P(8.94f, .01f, 7.98f), Finish(0xc6cdd0, .85f), 0);
            Put(g, "Tabla çevresi", Tube(Arc(Vector3.zero, 2.5f, 0, 355, 71), .012f, 8, true),
                Paint(0x724490), P(0, .142f, -13.4f));
            int[] tones = { 0xff4242, 0xff9428, 0xffec44, 0x76ff58, 0x28ffdb, 0x269aff, 0xb769ff, 0xff54bb,
                0x902035, 0xc16d39, 0xffcf83, 0x226349, 0x137385, 0x263c78, 0x5a346a, 0xe894a4,
                0x492923, 0x1f2428, 0x71747d, 0xe6eeef };
            foreach (int s in new[] { -1, 1 })
            {
                var wall = Group(g, "Kabin", P(s * 4.55f, 0, -13.8f), -90 * s);
                foreach (float u in new[] { -3.55f, 0, 3.55f })
                {
                    Box(wall, P(u, 1.95f, .04f), P(.17f, 3.38f, .08f), Iron);
                    Put(wall, "Işık", Tube(new[] { P(u, .35f, .13f), P(u, 3.55f, .13f) }, .05f),
                        Paint(0xf4fbff, true));
                }
                Fan(g, s * 1.97f);
                if (s < 0) Samples(wall, tones);
                else Plates(wall);
            }
            var shelf = Group(g, "Boya rafı", P(0, 0, -17.8f));
            for (int row = 0; row < 2; row++)
            {
                float y = .59f + row * .49f;
                Box(shelf, P(0, y, .245f), P(7.6f, .07f, .49f), Iron);
                for (int j = 0; j < 20; j++)
                {
                    float x = (j - 9.5f) * .375f;
                    Disc(shelf, P(x, y + .215f, .25f), .3f, .36f, tones[(j + row * 5) % 20]);
                    Disc(shelf, P(x, y + .41f, .25f), .32f, .03f, Zinc);
                    Box(shelf, P(x, y + .2f, .403f), P(.14f, .08f, .006f), Cream);
                }
            }
            Blocker(shelf, P(0, .81f, .245f), P(7.6f, 1.38f, .49f));
        }

        static void Fan(Transform g, float x)
        {
            var f = Group(g, "Süzgeç", P(x, 2.83f, -17.8f));
            Box(f, P(0, 0, .085f), P(2.28f, 2.28f, .17f), Zinc);
            Disc(f, P(0, 0, .19f), 2.08f, .04f, Iron).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 8; i++)
            {
                var blade = Root(f, "Kanat", P(0, 0, .25f));
                blade.localEulerAngles = P(0, 0, i * 45);
                Box(blade, P(0, .58f, 0), P(.25f, .72f, .08f), 0x71878f);
            }
            Disc(f, P(0, 0, .26f), .54f, .1f, Zinc).localEulerAngles = P(90, 0, 0);
            for (int j = 1; j <= 5; j++)
                Put(f, "Izgara", Tube(Arc(Vector3.zero, j * .2f, 0, 350, 35), .014f, 6, true),
                    Paint(Iron), P(0, 0, .335f)).localEulerAngles = P(90, 0, 0);
            foreach (float u in new[] { -.15f, .15f })
                Box(f, P(u, 0, .363f), P(.028f, 2.18f, .028f), Iron);
        }

        static void Samples(Transform wall, int[] tones)
        {
            foreach (float u in new[] { -1.76f, 1.76f })
                Box(wall, P(u, 1.95f, .05f), P(3, 1.88f, .1f), Iron);
            for (int i = 0; i < 20; i++)
                Box(wall, P(-2.88f + i % 5 * .56f, 1.32f + i / 5 * .42f, .12f),
                    P(.49f, .35f, .04f), tones[i]);
            for (int i = 0; i < 8; i++)
                Put(wall, "Neon örneği", Tube(Arc(Vector3.zero, .27f, 0, 345, 23), .033f, 8, true),
                    Paint(tones[i], true), P(.71f + i % 4 * .7f, 1.55f + i / 4 * .8f, .133f))
                    .localEulerAngles = P(90, 0, 0);
        }

        static void Plates(Transform wall)
        {
            Box(wall, P(-1.76f, 1.97f, .05f), P(2.92f, 2.64f, .1f), Iron);
            string[] names = { "34 RCH 34", "RICHCITY", "34 USTA 1", "KAPTAN" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 2.9f - i * .62f;
                Box(wall, P(-1.76f, y, .125f), P(2.42f, .47f, .05f), 0xffffff);
                Box(wall, P(-2.85f, y, .16f), P(.21f, .45f, .02f), 0x154bb3);
                Sign(wall, names[i], P(-1.65f, y, .17f), .29f, Color.black, 180);
            }
        }

        static void GarageBay(Transform g)
        {
            for (int i = 0; i < 3; i++)
                MarkSpace(g, 6.4f + 2.75f * i, -13.4f, 2.3f, 3.4f, (i + 1).ToString());
            var shelf = Group(g, "Garaj rafı", P(8, 0, -17.8f));
            foreach (float x in new[] { -2.35f, 2.35f })
                Box(shelf, P(x, 1.21f, .34f), P(.09f, 2.18f, .68f), Iron);
            foreach (float y in new[] { .29f, 1.25f, 2.21f })
                Box(shelf, P(0, y, .34f), P(4.61f, .08f, .68f), Zinc);
            Blocker(shelf, P(0, 1.21f, .34f), P(4.79f, 2.18f, .68f));
            int[] colors = { Stripe, Red, 0x2573bc, Pine, Cream, 0xdd6723 };
            for (int i = 0; i < 6; i++)
            {
                float x = -1.9f + i * .76f;
                Box(shelf, P(x, .62f, .33f), P(.46f, .58f, .34f), colors[i]);
                Disc(shelf, P(x + .13f, .95f, .33f), .12f, .08f, Iron);
                Put(shelf, "Bidon sapı", Tube(new[] { P(-.18f, 0, 0), P(-.18f, .11f, 0),
                    P(.015f, .11f, 0), P(.015f, 0, 0) }, .028f), Paint(colors[i]), P(x, .91f, .33f));
                Disc(shelf, P(x, 1.33f, .34f), .37f, .08f, Iron);
                Ball(shelf, P(x, 1.6f, .34f), P(.5f, .46f, .55f), colors[5 - i]);
                Ball(shelf, P(x, 1.61f, .53f), P(.44f, .2f, .24f), 0x15212b);
            }
            var poster = Group(g, "Eski yol afişi", P(12, 2, -17.8f));
            Box(poster, P(0, 0, .02f), P(1.8f, 2.4f, .04f), 0xd7bb86);
            Box(poster, P(0, .06f, .05f), P(1.64f, 1.32f, .02f), Pine);
            Disc(poster, P(0, .16f, .08f), .89f, .04f, 0xec8a41).localEulerAngles = P(90, 0, 0);
            foreach (int s in new[] { -1, 1 })
                Line(poster, P(.08f * s, .12f, .13f), P(.43f * s, -.56f, .13f), .07f, Cream);
            Sign(poster, "SAHİL YOLU", P(0, .93f, .07f), .22f, Rgb(Iron), 180);
            Sign(poster, "YAVAŞ GİT", P(0, -.88f, .07f), .23f, Rgb(Red), 180);

            var keys = Group(g, "Anahtar dolabı", P(4.7f, 1.5f, -9.33f));
            Box(keys, Vector3.zero, P(.5f, .6f, .09f), Iron);
            Box(keys, P(0, 0, .055f), P(.45f, .55f, .02f), Cream);
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * .14f, y = .2f - i / 3 * .25f;
                Line(keys, P(x, y, .065f), P(x, y, .13f), .015f, Iron);
                Put(keys, "Halka", Tube(Arc(Vector3.zero, .031f, 0, 330, 11), .006f, 6, true),
                    Paint(Iron), P(x, y - .025f, .106f)).localEulerAngles = P(90, 0, 0);
                Box(keys, P(x, y - .1f, .106f), P(.064f, .08f, .02f), colors[i]);
                Box(keys, P(x, y - .17f, .106f), P(.021f, .06f, .014f), Zinc);
            }
        }

        static void Salvage(Transform g)
        {
            Automobile(g, P(-9.45f, .12f, -2.36f), 5, 0xd89752, CarStyle.Sedan);
            foreach (float z in new[] { -1.35f, -2.32f, -3.29f })
            {
                for (int j = 0; j < (z == -2.32f ? 6 : 4); j++)
                    TyreAt(g, P(-12.87f, .225f + .21f * j, z));
            }
            Blocker(g, P(-12.87f, .62f, -2.32f), P(.75f, 1, 2.7f));
            for (int i = 0; i < 3; i++)
            {
                float x = -13.03f + i * .8f;
                Disc(g, P(x, .59f, -4.6f), .68f, .94f, i == 1 ? Red : 0x295987);
                foreach (float y in new[] { .32f, .84f, 1.08f })
                    Disc(g, P(x, y, -4.6f), .706f, .04f, Iron);
                Disc(g, P(x + .19f, 1.12f, -4.6f), .103f, .04f, Zinc);
            }
            Blocker(g, P(-12.23f, .62f, -4.6f), P(2.32f, 1, .7f));
            var pile = Group(g, "Hurda", P(-12.39f, 0, -6.52f), 7);
            for (int j = 0; j < 4; j++)
                Box(pile, P(0, .19f + .14f * j, 0), P(1.95f - .13f * j, .14f, 1.26f - .08f * j),
                    j % 2 == 0 ? 0x92472b : 0x635951).localEulerAngles = P(0, j % 2 * 8, 0);
            for (int i = -1; i <= 1; i++)
            {
                Disc(pile, P(0, .81f, i * .27f), .26f, 1.68f, Zinc).localEulerAngles = P(0, 0, 90);
                Disc(pile, P(.846f, .81f, i * .27f), .2f, .012f, Iron).localEulerAngles = P(0, 0, 90);
            }
            Blocker(pile, P(0, .53f, 0), P(1.95f, .82f, 1.26f));
        }

        static void Corner(Transform g, Transform night)
        {
            var c = Group(g, "Çay köşesi", P(10.5f, 0, -4.75f));
            foreach (int s in new[] { -1, 1 })
            {
                foreach (int t in new[] { -1, 1 })
                {
                    var foot = P(2.16f * s, 1.47f, 1.87f * t);
                    Box(c, foot, P(.16f, 2.7f, .16f), Oak);
                    Blocker(c, foot, P(.16f, 2.7f, .16f));
                }
                Box(c, P(0, 2.91f, s * 1.87f), P(4.74f, .18f, .16f), Oak);
                Slant(c, -2.48f, 2.48f, s < 0 ? -2.2f : 0, s < 0 ? 2.94f : 3.49f,
                    s < 0 ? 0 : 2.2f, s < 0 ? 3.49f : 2.94f, .12f, Tint(Siding, 0x337457));
            }
            Box(c, P(0, 3.65f, 0), P(5, .08f, .16f), Pine);
            Disc(c, P(0, 3, 0), .025f, .98f, Iron);
            Disc(c, P(0, 2.45f, 0), .48f, .12f, Red);
            Ball(c, P(0, 2.29f, 0), P(.21f, .2f, .21f), Cream, true);
            Lamp(night, P(10.5f, 2.1f, -4.75f), 2.6f, Rgb(0xffd790), 5.5f);

            Disc(c, P(0, .16f, 0), .65f, .08f, Iron);
            Disc(c, P(0, .49f, 0), .12f, .58f, Iron);
            Disc(c, P(0, .83f, 0), 1.34f, .1f, Oak);
            Blocker(c, P(0, .5f, 0), P(1.2f, .76f, 1.2f));
            for (int i = 0; i < 4; i++)
            {
                var seat = Group(c, "Hasır tabure", Vector3.zero, 90 * i);
                foreach (float x in new[] { -.16f, .16f }) foreach (float z in new[] { .94f, 1.26f })
                    Box(seat, P(x, .315f, z), P(.055f, .39f, .055f), Oak);
                Box(seat, P(0, .546f, 1.1f), P(.45f, .072f, .45f), 0xb58242);
                for (int j = -4; j <= 4; j++)
                    Box(seat, P(j * .048f, .59f, 1.1f), P(.041f, .016f, .43f), j % 2 == 0 ? 0xe6be76 : 0xd5a35e);
                Blocker(seat, P(0, .36f, 1.1f), P(.45f, .48f, .45f));
                Disc(seat, P(0, .89f, .48f), .18f, .02f, Cream);
                Disc(seat, P(0, .93f, .48f), .074f, .06f, 0x9d3918);
                Disc(seat, P(0, .992f, .48f), .064f, .064f, 0x742510);
                Disc(seat, P(0, 1.03f, .48f), .083f, .012f, Cream);
            }
            Disc(c, P(0, 1, 0), .29f, .24f, Zinc);
            Disc(c, P(0, 1.14f, 0), .26f, .04f, Iron);
            Ball(c, P(0, 1.19f, 0), P(.07f, .06f, .07f), Red);
            Put(c, "İbrik", Tube(new[] { P(.14f, .95f, 0), P(.22f, 1, 0), P(.32f, 1.17f, 0) }, .032f), Paint(Zinc));
            Put(c, "Kulp", Tube(new[] { P(-.14f, .94f, 0), P(-.26f, .94f, 0),
                P(-.26f, 1.09f, 0), P(-.14f, 1.09f, 0) }, .024f), Paint(Iron));
            var radio = Group(c, "Radyo", P(.34f, .88f, -.34f), -45);
            Box(radio, P(0, .115f, 0), P(.36f, .23f, .13f), 0x512f21);
            for (int i = 0; i < 6; i++)
                Box(radio, P(-.145f + i * .03f, .115f, .071f), P(.014f, .16f, .012f), Zinc);
            foreach (float y in new[] { .065f, .165f })
                Disc(radio, P(.104f, y, .08f), .074f, .03f, Cream).localEulerAngles = P(90, 0, 0);
            Line(radio, P(.12f, .23f, 0), P(.28f, .58f, 0), .009f, Zinc);

            var tree = Group(g, "Saksıda limon", P(7.05f, 0, -1.85f));
            Disc(tree, P(0, .45f, 0), .78f, .66f, 0xa65435);
            Disc(tree, P(0, .84f, 0), .9f, .12f, 0xca7347);
            Disc(tree, P(0, .91f, 0), .78f, .02f, 0x493226);
            Disc(tree, P(0, 1.52f, 0), .13f, 1.2f, Oak);
            Blocker(tree, P(0, .62f, 0), P(.85f, 1, .85f));
            Ball(tree, P(0, 2.47f, 0), P(1.38f, 1.4f, 1.32f), 0x507d36);
            for (int i = 0; i < 7; i++)
            {
                var branch = Group(tree, "Dal", Vector3.zero, i * 360f / 7);
                float y = 2.2f + .28f * (i % 2);
                Ball(branch, P(0, y, .55f), P(.81f, .91f, .8f), i % 2 == 0 ? 0x609342 : 0x79a643);
                Ball(branch, P(0, y - .19f, .91f), P(.12f, .16f, .12f), Stripe);
            }
        }
    }
}
