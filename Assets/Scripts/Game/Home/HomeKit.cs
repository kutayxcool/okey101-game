using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Katalogdan alınan eşyaların modelleri. Eski eşyanın durduğu yere kurulur, böylece geçitler ve oturma yerleri değişmez.
    internal static class HomeKit
    {
        const int Walnut = 0x5b3620, Teal = 0x2a5f5c, Mustard = 0xc8912f, Cream = 0xefe6d2, Sage = 0x9db09a;
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Material Timber(int rgb = Walnut) => Finish(rgb, .5f);

        /// <summary>Eşyayı kurar; sonradan bağlanacak oturma yerleri ve kapaklar <paramref name="d"/> içine yazılır.</summary>
        internal static Transform Build(int id, Transform home, HouseLayout old, HouseLayout d)
        {
            var g = Root(home, "Eşya: " + CareerGoods.All[id].Name);
            switch (id)
            {
                case CareerGoods.Walls: HomeClock.Build(g, P(-5.90f, 2.06f, -2.97f)); break;
                case CareerGoods.Wiring: Shades(g, old); break;
                case CareerGoods.Sofa: Lounge(g, old, d); break;
                case CareerGoods.Bed: Bedroom(g, d); break;
                case CareerGoods.Kitchen: Kitchen(g, d); break;
                case CareerGoods.Rug: Textiles(g, old); break;
                case CareerGoods.Tv: Television(g, d); break;
                case CareerGoods.Stereo: HomeStereo.Build(g); break;
                case CareerGoods.Computer: HomePc.Build(g); break;
                case CareerGoods.Suit: SuitOnHook(g); break;
                case CareerGoods.Watch: WatchBox(g); break;
            }
            return g;
        }

        // Görünmeyen katı kutu; oturma yerinin hedefi de olur.
        static Transform Solid(Transform p, Vector3 at, Vector3 size, string name = "Gövde")
        {
            var t = Root(p, name, at);
            t.gameObject.AddComponent<BoxCollider>().size = size;
            return t;
        }

        static Mesh leg, shade, handle;
        static void Leg(Transform p, float x, float z, float h, Material m)
        {
            leg = leg ? leg : Turned(new Vector2(0, 1000), new Vector2(26, 1000), new Vector2(28, 900), new Vector2(17, 30), new Vector2(14, 0), new Vector2(0, 0));
            Put(p, "Ayak", leg, m, P(x, 0, z)).localScale = P(1, h, 1);
        }

        // ---------- Elektrik: abajur başlıkları ----------

        static void Shades(Transform g, HouseLayout old)
        {
            // İçi dışı ayrı yüzlü, aşağıya açılan metal başlık.
            shade = shade ? shade : Lathe(new Vector2(205, 0), new Vector2(200, 20), new Vector2(90, 150), new Vector2(45, 190), new Vector2(20, 200), new Vector2(20, 170), new Vector2(85, 140), new Vector2(195, 4));
            foreach (var bulb in old.Bulbs)
            {
                var at = g.InverseTransformPoint(bulb.position);
                // Gölgesi tavana düşmesin: ampul başlığın içindedir, tavan yine aydınlanır.
                Put(g, "Lamba başlığı", shade, Finish(0x2f6b5e, .6f), at + P(0, -.50f, 0)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Disc(g, at + P(0, -.02f, 0), .12f, .035f, 0xe8e2d2);
            }
        }

        // ---------- Salon: koltuk takımı ----------

        static void Couch(Transform s, float w, int seats, Material cloth, Material seam)
        {
            float inner = w - .40f, one = inner / seats;
            Soft(s, P(0, .235f, .02f), P(w - .06f, .20f, .84f), .05f, cloth, "Şase");
            Soft(s, P(0, .56f, -.37f), P(w - .10f, .78f, .20f), .08f, cloth, "Sırtlık").localEulerAngles = P(-7, 0, 0);
            foreach (int i in new[] { -1, 1 })
            {
                Soft(s, P(i * (w / 2 - .11f), .40f, .02f), P(.20f, .46f, .88f), .085f, cloth, "Kolçak");
                Put(s, "Fitil", Tube(new[] { P(i * (w / 2 - .11f), .615f, -.30f), P(i * (w / 2 - .11f), .625f, .36f), P(i * (w / 2 - .11f), .56f, .455f), P(i * (w / 2 - .11f), .22f, .463f) }, .006f, 6), seam);
                foreach (float z in new[] { -.34f, .36f }) Leg(s, i * (w / 2 - .14f), z, .14f, Timber(0x3a2114));
            }
            for (int i = 0; i < seats; i++)
            {
                float x = -inner / 2 + one * (i + .5f);
                Soft(s, P(x, .415f, .07f), P(one - .012f, .17f, .74f), .065f, cloth, "Minder");
                Soft(s, P(x, .70f, -.225f), P(one - .02f, .44f, .19f), .085f, cloth, "Sırt minderi").localEulerAngles = P(-11, 0, 0);
                Put(s, "Fitil", Tube(new[] { P(x - one / 2 + .05f, .49f, .425f), P(x + one / 2 - .05f, .49f, .425f) }, .005f, 6), seam);
                Ball(s, P(x, .72f, -.128f), P(.026f, .026f, .012f), 0x1d4744);
            }
        }

        static void Lounge(Transform g, HouseLayout old, HouseLayout d)
        {
            Material cloth = Finish(Teal, .20f), seam = Finish(0x1d4744, .3f);
            var tv = g.InverseTransformPoint(old.TvScreen.position);
            var sofa = Group(g, "Kanepe", P(-1.6f, 0, -2.2f), -90);
            Couch(sofa, 2.24f, 2, cloth, seam);
            foreach (var (x, z, yaw, rgb) in new[] { (-.70f, .02f, 16f, Mustard), (.72f, .0f, -20f, Cream), (.50f, .06f, -8f, Mustard) })
                Soft(sofa, P(x, .67f, z), P(.40f, .38f, .13f), .055f, Finish(rgb, .12f), "Kırlent").localEulerAngles = P(-24, yaw, 3);
            Solid(sofa, P(0, .62f, -.36f), P(2.2f, .84f, .24f));
            for (int i = -1; i <= 1; i += 2)
            {
                Solid(sofa, P(i * 1.0f, .42f, .02f), P(.22f, .46f, .88f));
                var cushion = Solid(sofa, P(i * .46f, .28f, .07f), P(.92f, .46f, .76f), "Oturak");
                d.Seats.Add(HouseFurniture.SpotAt(cushion, g.TransformPoint(sofa.localPosition + sofa.localRotation * P(i * .5f, 1.05f, 0)), old.TvScreen.position));
            }
            var arm = Group(g, "Berjer", P(-3.86f, 0, -3.70f), -38);
            Couch(arm, 1.02f, 1, cloth, seam);
            Solid(arm, P(0, .62f, -.36f), P(1.0f, .84f, .24f));
            foreach (int i in new[] { -1, 1 }) Solid(arm, P(i * .40f, .42f, .02f), P(.2f, .46f, .88f));
            var pad = Solid(arm, P(0, .28f, .07f), P(.62f, .46f, .76f), "Oturak");
            d.Seats.Add(HouseFurniture.SpotAt(pad, arm.TransformPoint(0, 1.05f, 0), old.TvScreen.position));

            // Sehpa: üstü eski sehpayla aynı yükseklikte; sigara, küllük ve kumanda yerinde kalır.
            var low = Group(g, "Sehpa", P(-2.5f, 0, -2.2f), 90);
            Soft(low, P(0, .425f, 0), P(1.06f, .05f, .60f), .02f, Timber());
            Soft(low, P(0, .17f, 0), P(.92f, .03f, .46f), .012f, Timber());
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(low, x * .46f, z * .24f, .40f, Timber(0x3a2114));
            for (int i = 0; i < 4; i++) Box(low, P(.16f - i * .012f, .195f + i * .014f, .02f), P(.24f, .013f, .32f), new[] { 0xb8402e, 0x2f5f8a, 0xe4c65a, 0x4a7a4c }[i]).localEulerAngles = P(0, i * 7, 0);
            Solid(low, P(0, .225f, 0), P(1.06f, .449f, .60f));

            // Lambader ve canlı bitki.
            var lamp = Root(g, "Lambader", P(-1.42f, 0, -3.82f));
            Put(lamp, "Gövde", Turned(new Vector2(0, 1520), new Vector2(9, 1520), new Vector2(9, 60), new Vector2(120, 34), new Vector2(140, 0), new Vector2(0, 0)), Brass);
            Put(lamp, "Başlık", Lathe(new Vector2(210, 1420), new Vector2(135, 1720), new Vector2(128, 1720), new Vector2(202, 1420)), Paint(0xf4cf92, true));
            foreach (var (y, r) in new[] { (1.42f, .207f), (1.72f, .132f) }) Put(lamp, "Biye", Tube(Arc(P(0, y, 0), r, 0, 345, 23), .006f, 6, true), Finish(0x9a6a2c, .3f));
            Lamp(lamp, P(0, 1.42f, 0), 1.25f, new Color(1, .82f, .56f), 4.2f);
            Solid(lamp, P(0, .8f, 0), P(.22f, 1.6f, .22f));
            var palm = Root(g, "Salon bitkisi", P(-5.62f, 0, -4.08f));
            palm.localScale = Vector3.one * .74f; // berjerden televizyonu kapatmaz
            RiskRich.Palm(palm, default, 1.35f);
        }

        // ---------- Yatak odası ----------

        static void Bedroom(Transform g, HouseLayout d)
        {
            var bed = Root(g, "Yatak", P(-3, 0, 3.42f));
            Material wood = Timber(), sheet = Finish(0xf4efe4, .1f), quilt = Finish(0x35546e, .14f);
            Soft(bed, P(0, .25f, -.02f), P(1.74f, .20f, 2.02f), .03f, wood, "Karyola");
            Soft(bed, P(0, .62f, .99f), P(1.78f, .90f, .07f), .03f, wood, "Başlık");
            Soft(bed, P(0, .74f, .945f), P(1.56f, .50f, .06f), .028f, Finish(0xb99b6d, .15f), "Kumaş pano");
            for (int i = -1; i <= 1; i++) for (int j = 0; j < 2; j++) Ball(bed, P(i * .48f, .64f + j * .22f, .912f), P(.03f, .03f, .014f), 0x8d744e);
            Soft(bed, P(0, .36f, -1.02f), P(1.74f, .30f, .05f), .02f, wood, "Ayakucu");
            foreach (int x in new[] { -1, 1 }) foreach (float z in new[] { -.92f, .9f }) Leg(bed, x * .80f, z, .16f, Timber(0x3a2114));
            Soft(bed, P(0, .43f, -.02f), P(1.64f, .20f, 1.92f), .06f, sheet, "Yatak");
            Soft(bed, P(0, .515f, -.30f), P(1.72f, .11f, 1.34f), .05f, quilt, "Yorgan");
            Soft(bed, P(0, .575f, .33f), P(1.71f, .035f, .26f), .016f, sheet, "Çarşaf kıvrımı");
            foreach (int x in new[] { -1, 1 }) Soft(bed, P(x * .865f, .43f, -.30f), P(.05f, .27f, 1.32f), .024f, quilt, "Yorgan kenarı");
            Soft(bed, P(0, .583f, -.72f), P(1.74f, .03f, .46f), .014f, Finish(Mustard, .1f), "Battaniye");
            for (int i = -3; i <= 3; i++) Put(bed, "Dikiş", Tube(new[] { P(i * .24f, .572f, -.94f), P(i * .24f, .573f, .19f) }, .004f, 5), Finish(0x28425a, .1f));
            foreach (int x in new[] { -1, 1 })
            {
                Soft(bed, P(x * .40f, .60f, .69f), P(.68f, .15f, .42f), .072f, sheet, "Yastık").localEulerAngles = P(-10, x * 3, 0);
                Soft(bed, P(x * .36f, .69f, .52f), P(.50f, .13f, .32f), .06f, quilt, "Yastık").localEulerAngles = P(-30, -x * 4, 0);
            }
            var mattress = Solid(bed, P(0, .30f, 0), P(1.72f, .56f, 2.04f), "Yatak gövdesi");
            Solid(bed, P(0, .55f, .99f), P(1.78f, 1.06f, .09f));
            d.Beds.Add(HouseFurniture.SpotAt(mattress, g.TransformPoint(-3, 1.28f, 4), g.TransformPoint(-3, 3, 3), "Yatağa uzan"));

            // İki komodin; sağdakinde abajur, soldakinde çalar saat ve kitap.
            foreach (int side in new[] { -1, 1 })
            {
                var n = Root(g, "Komodin", P(-3 + side * 1.20f, 0, 4.12f));
                Soft(n, P(0, .34f, 0), P(.50f, .40f, .42f), .02f, wood);
                Soft(n, P(0, .555f, -.01f), P(.54f, .035f, .46f), .012f, wood);
                foreach (float y in new[] { .25f, .43f })
                {
                    Soft(n, P(0, y, -.212f), P(.44f, .155f, .02f), .008f, Timber(0x6d4228));
                    Ball(n, P(0, y, -.232f), Vector3.one * .026f, 0xd2a142);
                }
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(n, x * .20f, z * .16f, .15f, Timber(0x3a2114));
                Solid(n, P(0, .29f, 0), P(.54f, .58f, .46f));
                if (side > 0)
                {
                    Put(n, "Abajur", Turned(new Vector2(0, 230), new Vector2(10, 230), new Vector2(14, 180), new Vector2(48, 120), new Vector2(52, 70), new Vector2(26, 16), new Vector2(56, 10), new Vector2(56, 0), new Vector2(0, 0)), Finish(Teal, .8f), P(0, .573f, .02f));
                    Put(n, "Başlık", Lathe(new Vector2(135, 760), new Vector2(85, 960), new Vector2(80, 960), new Vector2(129, 760)), Paint(0xf4cf92, true), P(0, 0, .02f));
                    foreach (var (y, r) in new[] { (.76f, .133f), (.96f, .083f) }) Put(n, "Biye", Tube(Arc(P(0, y, .02f), r, 0, 345, 23), .005f, 6, true), Finish(0x9a6a2c, .3f));
                    Lamp(n, P(0, .86f, -.06f), 1.1f, new Color(1, .74f, .44f), 3.2f);
                }
                else
                {
                    Box(n, P(-.08f, .59f, .02f), P(.15f, .03f, .21f), 0x8a2f2a).localEulerAngles = P(0, 14, 0);
                    Disc(n, P(.12f, .635f, -.02f), .11f, .045f, 0xd2a142).localEulerAngles = P(90, 0, 0);
                    Disc(n, P(.12f, .635f, -.045f), .092f, .006f, 0xf7f2e4).localEulerAngles = P(90, 0, 0);
                    Box(n, P(.12f, .648f, -.05f), P(.006f, .034f, .003f), 0x202020);
                    Box(n, P(.132f, .635f, -.05f), P(.026f, .006f, .003f), 0x202020);
                    foreach (int x in new[] { -1, 1 }) Ball(n, P(.12f + x * .034f, .70f, -.02f), P(.044f, .03f, .044f), 0xd2a142);
                }
            }
        }

        // ---------- Mutfak ----------

        static void Kitchen(Transform g, HouseLayout d)
        {
            Material body = Finish(Sage, .35f), door = Finish(0xb3c3ad, .4f), top = Tint(Marble, 0xf4f0e8), chrome = Finish(0xc9ced2, .85f, .6f);
            Transform east = Group(g, "Doğu tezgâhı", P(5.61f, 0, -2.52f), -90), south = Root(g, "Güney tezgâhı", P(3.6f, 0, -4.12f));
            handle = handle ? handle : Tube(Smooth(3, P(-.055f, 0, 0), P(-.052f, 0, .022f), P(0, 0, .027f), P(.052f, 0, .022f), P(.055f, 0, 0)), .005f, 7);

            void Front(Transform t, float x, float y, float w, float h, float z, bool vertical = false)
            {
                Soft(t, P(x, y, z), P(w, h, .022f), .006f, door, "Kapak");
                // Çerçeveli kapak: dört çıta, ortası çukur.
                foreach (int s in new[] { -1, 1 })
                {
                    Soft(t, P(x + s * (w / 2 - .035f), y, z + .012f), P(.07f, h, .016f), .004f, door);
                    if (h > .2f) Soft(t, P(x, y + s * (h / 2 - .035f), z + .012f), P(w - .14f, .07f, .016f), .004f, door);
                }
                var grip = Put(t, "Kulp", handle, Gold, vertical ? P(x + w / 2 - .035f, y - h / 2 + .14f, z + .02f) : P(x, y + (h > .3f ? h / 2 - .035f : 0), z + .02f));
                if (vertical) grip.localEulerAngles = P(0, 0, 90);
            }

            void Run(Transform t, float w, int n, System.Func<int, int> kind) // 0 kapak, 1 çekmeceler, 2 boş (fırın)
            {
                Block(t, P(0, .47f, -.03f), P(w, .74f, .50f), body, Sage);
                Block(t, P(0, .05f, -.06f), P(w - .02f, .10f, .44f), Finish(0x3a3f3a, .3f), 0x3a3f3a);
                Soft(t, P(0, .875f, .005f), P(w + .01f, .05f, .64f), .012f, top, "Mermer tezgâh");
                float one = w / n;
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + one * (i + .5f);
                    if (kind(i) == 0) Front(t, x, .47f, one - .012f, .72f, .232f);
                    else if (kind(i) == 1) for (int j = 0; j < 3; j++) Front(t, x, .23f + j * .24f, one - .012f, .228f, .232f);
                }
                Solid(t, P(0, .45f, 0), P(w, .90f, .62f));
            }

            Run(south, 4.6f, 8, i => i is 1 or 5 ? 1 : 0);
            Run(east, 2.6f, 4, i => i == 2 ? 2 : i == 0 ? 1 : 0);

            // Çini pano: pencerenin iki yanı ve ocağın arkası.
            void Tiles(Transform t, float x, float y, float w, float h, float z)
            {
                var s = StreetKit.Slab(t, P(x, y, z), P(w, h, .012f), Cini, .5f, false, "Çini");
                s.name = "Çini";
            }
            Tiles(south, -1.42f, 1.15f, 1.74f, .5f, -.312f);
            Tiles(south, 1.42f, 1.15f, 1.74f, .5f, -.312f);
            Tiles(east, 0, 1.25f, 2.6f, .7f, -.322f);

            // Evye: çelik çukur ve bulaşıklık.
            Soft(south, P(0, .895f, .0f), P(.80f, .02f, .48f), .008f, chrome, "Evye");
            Block(south, P(-.12f, .902f, .02f), P(.46f, .012f, .36f), Finish(0x6f767a, .7f, .5f), 0x6f767a);
            Disc(south, P(-.12f, .909f, .02f), .05f, .004f, 0x2a2d30);
            for (int i = 0; i < 6; i++)
            {
                Put(south, "Tel", Tube(new[] { P(.52f + i * .055f, .905f, -.15f), P(.52f + i * .055f, 1.0f, -.15f), P(.52f + i * .055f, 1.0f, .13f), P(.52f + i * .055f, .905f, .13f) }, .003f, 5), chrome);
                if (i < 5) Disc(south, P(.548f + i * .055f, 1.03f, -.01f), .23f, .012f, i % 2 == 0 ? 0xf5f1e6 : 0x9fc0cf).localEulerAngles = P(0, 0, 84);
            }
            // Kavanozlar ve meyve tabağı.
            for (int i = 0; i < 3; i++)
            {
                Disc(south, P(-1.10f + i * .16f, .97f, -.12f), .115f, .14f - i * .02f, new[] { 0xc65a2e, 0xe7d9b0, 0x6b4426 }[i]);
                Disc(south, P(-1.10f + i * .16f, 1.05f - i * .01f, -.12f), .12f, .02f, 0xb98d45);
            }
            Put(south, "Kâse", Turned(new Vector2(150, 70), new Vector2(155, 66), new Vector2(110, 18), new Vector2(60, 0), new Vector2(0, 0)), Finish(0x2f6178, .7f), P(1.55f, .90f, .02f));
            for (int i = 0; i < 7; i++) Ball(south, P(1.55f + .065f * Mathf.Cos(i * 1.05f) * (i > 0 ? 1 : 0), .965f + (i == 0 ? .05f : 0), .02f + .065f * Mathf.Sin(i * 1.05f) * (i > 0 ? 1 : 0)), Vector3.one * .082f, i % 3 == 0 ? 0xc0392b : i % 3 == 1 ? 0xe08a1e : 0x7fa23a);

            // Fırınlı ocak ve davlumbaz.
            float sx = -2.6f / 2 + .65f * 2.5f;
            Soft(east, P(sx, .465f, .0f), P(.62f, .86f, .60f), .012f, Finish(0xf1eee6, .75f), "Ocak");
            Block(east, P(sx, .40f, .302f), P(.52f, .40f, .012f), Finish(0x17191c, .9f), 0x17191c);
            Block(east, P(sx, .40f, .309f), P(.42f, .28f, .006f), Paint(0x6b3a16, true), 0x6b3a16);
            Put(east, "Fırın kulpu", Tube(new[] { P(sx - .22f, .64f, .30f), P(sx - .22f, .64f, .34f), P(sx + .22f, .64f, .34f), P(sx + .22f, .64f, .30f) }, .009f, 8), chrome);
            for (int i = 0; i < 5; i++) Disc(east, P(sx - .2f + i * .1f, .76f, .308f), .045f, .03f, 0x24272a).localEulerAngles = P(90, 0, 0);
            Block(east, P(sx, .902f, .0f), P(.62f, .012f, .56f), Finish(0x24272a, .6f), 0x24272a);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            {
                Disc(east, P(sx + x * .15f, .915f, z * .13f), .10f, .014f, 0x101214);
                foreach (int k in new[] { 0, 90 }) Box(east, P(sx + x * .15f, .93f, z * .13f), P(.20f, .008f, .012f), 0x101214).localEulerAngles = P(0, k + 45, 0);
            }
            Teapot(east, P(sx - .15f, .936f, -.13f), chrome);
            Soft(east, P(sx, 1.76f, -.12f), P(.62f, .10f, .40f), .02f, chrome, "Davlumbaz");
            Put(east, "Baca", Loft((-.28f, .19f, -.30f, .30f, 6), (0, .11f, -.12f, .12f, 6)), chrome, P(sx, 2.1f, -.16f)).localEulerAngles = P(0, 0, 90);
            Block(east, P(sx, 2.25f, -.19f), P(.24f, .88f, .22f), chrome, 0xc9ced2);

            // Üst dolaplar: kapakları açılır, içinde tabak ve bardak durur.
            foreach (var (x, w) in new[] { (-.975f, .62f), (-.325f, .62f), (.975f, .62f) })
            {
                var c = Root(east, "Üst dolap", P(x, 1.98f, -.15f));
                Block(c, P(0, 0, -.145f), P(w, .68f, .02f), body, Sage);
                foreach (int s in new[] { -1, 1 })
                {
                    Block(c, P(s * (w / 2 - .01f), 0, 0), P(.02f, .68f, .30f), body, Sage);
                    Block(c, P(0, s * .33f, 0), P(w, .02f, .30f), body, Sage);
                }
                Block(c, P(0, 0, 0), P(w - .04f, .015f, .27f), Finish(0xe4dcc8, .3f), 0xe4dcc8);
                for (int i = 0; i < 4; i++) Disc(c, P(-.13f, .02f + i * .013f, 0), .22f, .010f, i % 2 == 0 ? 0xf5f1e6 : 0x2f6178);
                for (int i = 0; i < 3; i++) Disc(c, P(.12f + i % 2 * .09f, .05f, -.05f + i * .06f), .062f, .085f, 0xd9e6e8);
                for (int i = 0; i < 4; i++) Disc(c, P(-.2f + i * .13f, -.245f, 0), .09f, .14f, new[] { 0xa8402e, 0xd9b45a, 0x4c6b3c, 0x5a3a26 }[i]);
                var pivot = Root(east, "Menteşe", P(x - w / 2, 1.98f, .012f));
                Front(pivot, w / 2, 0, w - .008f, .67f, .0f, true);
                Solid(pivot, P(w / 2, 0, .01f), P(w, .67f, .04f), "Kapak gövdesi");
                Weld(pivot, 0);
                d.CabinetDoors.Add(pivot);
                d.CabinetOpenAngles.Add(-105);
            }
            Solid(east, P(0, 1.98f, -.17f), P(2.6f, .68f, .26f));

            // Kareli örtülü masa ve üç sandalye.
            var table = Root(g, "Yemek masası", P(3.42f, 0, -2.86f));
            Soft(table, P(0, .735f, 0), P(1.12f, .035f, .70f), .012f, Timber());
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(table, x * .48f, z * .28f, .72f, Timber(0x3a2114));
            StreetKit.Slab(table, P(0, .756f, 0), P(1.0f, .006f, .60f), Gingham, .5f, false, "Örtü");
            foreach (int s in new[] { -1, 1 })
            {
                StreetKit.Slab(table, P(0, .70f, s * .355f), P(1.0f, .115f, .006f), Gingham, .5f, false, "Örtü sarkması");
                StreetKit.Slab(table, P(s * .565f, .70f, 0), P(.006f, .115f, .60f), Gingham, .5f, false, "Örtü sarkması");
            }
            Solid(table, P(0, .38f, 0), P(1.12f, .76f, .70f));
            Put(table, "Vazo", Turned(new Vector2(0, 170), new Vector2(26, 170), new Vector2(20, 140), new Vector2(46, 70), new Vector2(38, 10), new Vector2(0, 0)), Finish(Cream, .7f), P(.12f, .76f, .02f));
            for (int i = 0; i < 5; i++)
            {
                var tip = P(.12f + .07f * Mathf.Cos(i * 1.3f), 1.06f + i % 2 * .04f, .02f + .07f * Mathf.Sin(i * 1.3f));
                Put(table, "Sap", Tube(new[] { P(.12f, .90f, .02f), tip }, .004f, 5), Finish(0x4c7a3a, .3f));
                Ball(table, tip, P(.055f, .045f, .055f), i % 2 == 0 ? 0xf2f0e6 : 0xe9b730);
                Ball(table, tip + Vector3.up * .02f, Vector3.one * .02f, 0xd98a1a);
            }
            Thonet(g, P(4.28f, 0, -2.86f), -90, Walnut);
            Thonet(g, P(3.42f, 0, -2.18f), 180, Walnut);
            var chair = Thonet(g, P(2.56f, 0, -2.86f), 90, Walnut);
            var seat = Solid(chair, P(0, .24f, 0), P(.42f, .46f, .42f), "Oturak");
            d.Seats.Add(HouseFurniture.SpotAt(seat, g.TransformPoint(2.59f, 1.10f, -2.86f), g.TransformPoint(3.55f, .85f, -3.0f)));
        }

        static void Teapot(Transform p, Vector3 at, Material metal)
        {
            var t = Root(p, "Çaydanlık", at);
            Put(t, "Alt demlik", Turned(new Vector2(0, 125), new Vector2(60, 125), new Vector2(80, 95), new Vector2(98, 40), new Vector2(92, 0), new Vector2(0, 0)), metal);
            Put(t, "Üst demlik", Turned(new Vector2(0, 245), new Vector2(10, 240), new Vector2(12, 226), new Vector2(46, 218), new Vector2(62, 190), new Vector2(66, 155), new Vector2(52, 126), new Vector2(0, 126)), metal);
            foreach (var (y, r, s) in new[] { (.05f, .095f, 1f), (.16f, .062f, .7f) })
            {
                Put(t, "Emzik", Tube(Smooth(4, P(-r, y, 0), P(-r - .04f * s, y + .02f, 0), P(-r - .06f * s, y + .07f * s, 0)), .011f * s, 7), metal);
                Put(t, "Kulp", Tube(Smooth(4, P(r * .9f, y + .06f * s, 0), P(r + .05f * s, y + .05f * s, 0), P(r + .05f * s, y - .01f, 0), P(r * .95f, y - .015f, 0)), .008f, 7), Finish(0x1c1c1e, .5f));
            }
            Ball(t, P(0, .252f, 0), Vector3.one * .022f, 0x1c1c1e);
        }

        static Material gingham, kilim;
        static Material Gingham => gingham ? gingham : gingham = StreetKit.Lit(StreetKit.Tex(128, (x, y) =>
        {
            int k = (x / 16 % 2) + (y / 16 % 2);
            return Color.Lerp(new Color(.93f, .90f, .84f), new Color(.70f, .12f, .12f), k * .5f) * (.95f + .05f * ((x + y) % 2));
        }), .1f);

        // ---------- Halı ve perdeler ----------

        /// <summary>Uşak halısı: lacivert zemin, kırmızı bordür, ortada madalyon. Doku halının tamamıdır.</summary>
        static Material Kilim => kilim ? kilim : kilim = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = Mathf.Abs(x / 255.5f - 1), v = Mathf.Abs(y / 255.5f - 1);
            Color navy = new(.10f, .16f, .28f), red = new(.52f, .11f, .10f), ivory = new(.84f, .76f, .60f), gold = new(.74f, .54f, .24f);
            float edge = Mathf.Max(u, v);
            Color c;
            if (edge > .965f) c = navy;
            else if (edge > .95f) c = ivory;
            else if (edge > .78f)
            {
                // Bordürde kenar boyunca ilerleyen çiçekler.
                float along = (u > v ? v : u) * 7, across = (edge - .865f) / .085f;
                float a = Mathf.Repeat(along, 1) - .5f, r = Mathf.Sqrt(a * a * 4 + across * across);
                c = r < .28f ? gold : r < .62f + .12f * Mathf.Cos(6 * Mathf.Atan2(across, a * 2)) ? ivory : red;
            }
            else if (edge > .765f) c = ivory;
            else
            {
                float r = Mathf.Sqrt(u * u * 1.5f + v * v), ang = Mathf.Atan2(v, u * 1.22f);
                float medal = .40f + .05f * Mathf.Cos(8 * ang) + .02f * Mathf.Cos(16 * ang);
                c = r < .10f ? ivory : r < .19f ? red : r < .22f ? ivory : r < medal - .05f ? navy * 1.25f : r < medal ? gold : red;
                if (r > .24f && r < medal - .06f && Mathf.Cos(8 * ang) > .55f && Mathf.Cos(r * 58) > .1f) c = ivory;
                float corner = Mathf.Sqrt((.765f - u) * (.765f - u) + (.765f - v) * (.765f - v));
                if (corner < .30f + .03f * Mathf.Cos(10 * Mathf.Atan2(.765f - v, .765f - u))) c = corner < .27f ? navy : gold;
                if (r > medal + .04f && corner > .34f && Mathf.Cos(u * 44) + Mathf.Cos(v * 44) > 1.55f) c = ivory;
            }
            return c * (.86f + .10f * Mathf.PerlinNoise(x * .9f, y * .22f) + (y % 3 == 0 ? .05f : 0));
        }), .04f);

        static void Rug(Transform g, Vector3 at, float yaw, float w, float l, int fringe = 0xe6d9bd)
        {
            var r = Group(g, "Halı", at, yaw);
            var t = Block(r, P(0, .008f, 0), P(w, .014f, l), Kilim, 0x7a1f1c);
            t.name = "Halı yüzü";
            int n = Mathf.RoundToInt(w / .03f);
            for (int i = 0; i < n; i++) foreach (int s in new[] { -1, 1 })
                Box(r, P(-w / 2 + (i + .5f) * w / n, .005f, s * (l / 2 + .035f)), P(.010f, .005f, .07f), fringe).localEulerAngles = P(0, (i * 37 % 11) - 5, 0);
        }

        static void Textiles(Transform g, HouseLayout old)
        {
            Rug(g, P(-3.22f, 0, -2.2f), 0, 2.2f, 3.0f);
            Rug(g, P(-3.0f, 0, 1.98f), 90, .85f, 1.5f);
            Rug(g, P(-1.0f, 0, .90f), 90, .74f, 2.6f);
            int[] cloth = { 0x8f2f2c, Mustard, 0x35546e, Teal };
            for (int i = 0; i < old.Windows.Count; i++)
            {
                var (window, w) = old.Windows[i];
                var c = Root(g, "Perde");
                c.SetPositionAndRotation(window.position, window.rotation);
                var m = Finish(cloth[i % 4], .12f);
                float drop = i is 0 or 3 ? 1.62f : 1.25f, wide = .46f; // mutfakta tezgâhın, yatak odasında başlığın üstünde biter
                foreach (int s in new[] { -1, 1 })
                {
                    Put(c, "Perde kanadı", Beylerbeyi.Drape(wide, drop, 6, .028f, false), m, P(s * (w / 2 + .02f), 2.45f, .15f));
                    // Kanat bağı.
                    Block(c, P(s * (w / 2 + .02f), 1.42f, .15f), P(wide * .98f, .05f, .095f), Finish(0xd2a142, .3f), 0xd2a142);
                    Ball(c, P(s * (w / 2 + .30f), 2.47f, .15f), Vector3.one * .06f, 0xd2a142);
                }
                Put(c, "Farbala", Beylerbeyi.Drape(w + .46f, .24f, Mathf.RoundToInt(w * 5), .022f, true), m, P(0, 2.46f, .19f));
                Put(c, "Korniş", Tube(new[] { P(-w / 2 - .30f, 2.47f, .15f), P(w / 2 + .30f, 2.47f, .15f) }, .014f, 8), Brass);
            }
        }

        // ---------- Televizyon ----------

        // Çerçevenin ön yüzü (televizyonun kendi uzayında z). Görüntü bunun hemen önündedir; kasa değişirse birlikte kayar.
        const float TvFrame = .213f, TvFrameDeep = .03f, TvGlass = TvFrame + TvFrameDeep / 2;
        internal static readonly Vector3 TvScreenAt = new(-5.60f + TvGlass + .001f, 1.005f, -2.2f); // evin uzayında ekranın ortası
        internal static readonly Vector2 TvSize = new(.74f, .555f);

        static void Television(Transform g, HouseLayout d)
        {
            var t = Group(g, "Televizyon", P(-5.60f, 0, -2.2f), 90);
            var wood = Timber();
            // Televizyon dolabı: kapaklar, açık gözde video.
            Soft(t, P(0, .33f, 0), P(1.46f, .40f, .48f), .015f, wood, "Dolap");
            Soft(t, P(0, .55f, 0), P(1.52f, .035f, .52f), .012f, wood, "Dolap üstü");
            foreach (int s in new[] { -1, 1 })
            {
                Soft(t, P(s * .52f, .33f, .238f), P(.38f, .34f, .02f), .008f, Timber(0x6d4228), "Kapak");
                Ball(t, P(s * .36f, .33f, .256f), Vector3.one * .026f, 0xd2a142);
                foreach (int z in new[] { -1, 1 }) Leg(t, s * .66f, z * .18f, .14f, Timber(0x3a2114));
            }
            Block(t, P(0, .33f, .236f), P(.62f, .34f, .012f), Finish(0x15110f, .3f), 0x15110f);
            Soft(t, P(0, .29f, .20f), P(.44f, .09f, .12f), .008f, Finish(0x2a2c30, .6f), "Video");
            Box(t, P(-.08f, .30f, .262f), P(.18f, .022f, .004f), 0x0a0a0a);
            Box(t, P(.13f, .30f, .262f), P(.07f, .024f, .004f), 0x37e07a, true);
            // Televizyon: gri plastik kasa, iki yanında hoparlör ızgarası.
            var body = Finish(0x3a3c42, .55f);
            Soft(t, P(0, 1.0f, .06f), P(1.06f, .78f, .30f), .035f, body, "Kasa");
            Soft(t, P(0, 1.0f, -.13f), P(.80f, .60f, .22f), .07f, body, "Tüp");
            Soft(t, P(0, 1.005f, TvFrame), P(.82f, .64f, TvFrameDeep), .02f, Finish(0x16171a, .75f), "Çerçeve");
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 16; i++) Box(t, P(s * .47f, .74f + i * .034f, .212f), P(.075f, .012f, .008f), 0x1c1d20);
            for (int i = 0; i < 6; i++) Box(t, P(-.16f + i * .05f, .655f, .212f), P(.03f, .014f, .008f), 0xb8bcc2);
            Box(t, P(.27f, .655f, .213f), P(.014f, .014f, .006f), 0xff4030, true);
            Solid(t, P(0, .28f, 0), P(1.52f, .57f, .52f));
            d.TvBody = Solid(t, P(0, 1.0f, .02f), P(1.06f, .80f, .42f), "Televizyon gövdesi");
        }

        // ---------- Giyim ----------

        static void SuitOnHook(Transform g)
        {
            var h = Root(g, "Askıdaki takım", P(-4.15f, 0, 1.60f));
            Material cloth = Finish(0x2b3450, .18f), satin = Finish(0x161b2b, .5f), shirt = Finish(0xf3f0e8, .2f);
            Soft(h, P(0, 1.90f, .0f), P(.30f, .06f, .03f), .012f, Timber(), "Askılık");
            Put(h, "Kanca", Tube(Smooth(4, P(0, 1.88f, .02f), P(0, 1.84f, .06f), P(0, 1.80f, .08f), P(0, 1.76f, .075f)), .006f, 7), Brass);
            Put(h, "Askı", Tube(Smooth(4, P(-.21f, 1.66f, .075f), P(-.10f, 1.715f, .075f), P(0, 1.74f, .075f), P(.10f, 1.715f, .075f), P(.21f, 1.66f, .075f)), .011f, 7), Timber());
            // Ceket: omuzdan ete daralan gövde, iki kol, yakalar.
            Put(h, "Ceket", Loft((-.72f, .085f, -.235f, .235f, 3.2f), (-.40f, .080f, -.205f, .205f, 3), (-.16f, .085f, -.225f, .225f, 2.8f), (-.04f, .072f, -.228f, .228f, 2.6f), (.02f, .040f, -.14f, .14f, 2.4f)), cloth, P(0, 1.66f, .085f)).localEulerAngles = P(0, 0, 90);
            foreach (int s in new[] { -1, 1 })
            {
                Put(h, "Kol", Tube(Smooth(4, P(s * .19f, 1.60f, .085f), P(s * .255f, 1.45f, .09f), P(s * .275f, 1.22f, .10f), P(s * .27f, 1.02f, .105f)), .052f, 10), cloth);
                Box(h, P(s * .27f, 1.018f, .105f), P(.085f, .03f, .085f), 0xf3f0e8);
                // Yaka ve gömlek yakası: önden dikilmiş düz parçalar.
                Flat(h, "Yaka", satin, .172f, s, (.004f, 1.335f), (.052f, 1.40f), (.112f, 1.545f), (.082f, 1.552f), (.098f, 1.600f), (.066f, 1.668f), (.040f, 1.655f), (.034f, 1.52f));
                Flat(h, "Gömlek yakası", shirt, .176f, s, (.006f, 1.622f), (.040f, 1.580f), (.058f, 1.640f), (.036f, 1.672f), (.010f, 1.655f));
            }
            Flat(h, "Gömlek", shirt, .164f, 1, (0, 1.34f), (.062f, 1.52f), (.062f, 1.66f), (-.062f, 1.66f), (-.062f, 1.52f));
            Flat(h, "Kravat", Finish(0x8a1626, .45f), .170f, 1, (0, 1.342f), (.022f, 1.375f), (.013f, 1.615f), (-.013f, 1.615f), (-.022f, 1.375f));
            Flat(h, "Kravat düğümü", Finish(0x8a1626, .45f), .177f, 1, (.013f, 1.612f), (.021f, 1.648f), (-.021f, 1.648f), (-.013f, 1.612f));
            Flat(h, "Cep mendili", shirt, .172f, 1, (.115f, 1.462f), (.165f, 1.470f), (.160f, 1.500f), (.145f, 1.484f), (.132f, 1.505f), (.118f, 1.482f));
            for (int i = 0; i < 2; i++) Ball(h, P(.0f, 1.29f - i * .11f, .172f), P(.022f, .022f, .008f), 0x0a0c12);
            Put(h, "Ceket önü", Tube(new[] { P(.002f, 1.335f, .171f), P(.002f, 1.12f, .171f), P(.02f, .95f, .170f) }, .0025f, 5), satin);
            foreach (int s in new[] { -1, 1 }) Soft(h, P(s * .135f, 1.14f, .168f), P(.10f, .022f, .010f), .004f, satin, "Cep kapağı");
            // Pantolon ceketin altından görünür, ayakkabılar yerde.
            foreach (int s in new[] { -1, 1 })
            {
                Soft(h, P(s * .075f, .72f, .075f), P(.13f, .52f, .05f), .02f, cloth, "Paça");
                Soft(h, P(s * .09f, .045f, .16f), P(.09f, .07f, .27f), .034f, Finish(0x120d0a, .8f), "Ayakkabı");
                Soft(h, P(s * .09f, .085f, .10f), P(.085f, .06f, .13f), .028f, Finish(0x120d0a, .8f), "Ayakkabı");
            }
        }

        // Duvara paralel düz parça: noktalar (x, y), saat yönünün tersine; s = −1 aynadaki eşi.
        static void Flat(Transform p, string name, Material m, float z, int s, params (float x, float y)[] outline)
        {
            var points = new Vector2[outline.Length];
            for (int i = 0; i < points.Length; i++) { var (x, y) = outline[s > 0 ? i : points.Length - 1 - i]; points[i] = new(x * s, -y); }
            System.Array.Reverse(points);
            Put(p, name, Prism(points, .006f), m, P(0, 0, z)).localEulerAngles = P(90, 0, 0);
        }

        static void WatchBox(Transform g)
        {
            // Şifonyerin üstünde açık kadife kutu.
            var b = Group(g, "Saat kutusu", P(-.40f, .99f, 3.36f), -90);
            Soft(b, P(0, .03f, 0), P(.15f, .06f, .13f), .008f, Timber(0x3a1512), "Kutu");
            Soft(b, P(0, .062f, 0), P(.13f, .012f, .11f), .005f, Finish(0x5a0f1a, .05f), "Kadife");
            Soft(b, P(0, .115f, -.075f), P(.15f, .12f, .018f), .007f, Timber(0x3a1512), "Kapak").localEulerAngles = P(-14, 0, 0);
            Soft(b, P(0, .115f, -.064f), P(.13f, .10f, .006f), .003f, Finish(0xf0e6d2, .1f), "Kapak içi").localEulerAngles = P(-14, 0, 0);
            // Kadranı kapağa değil bakana döner; kordon tek tek baklalardan.
            var w = Root(b, "Saat", P(0, .078f, .008f));
            w.localEulerAngles = P(38, 0, 0);
            Soft(w, P(0, .004f, 0), P(.050f, .040f, .066f), .018f, Finish(0x5a0f1a, .05f), "Yastık");
            var gold = Finish(0xe0b040, .85f, .55f);
            for (int i = 0; i < 15; i++)
            {
                float a = Mathf.Lerp(-112, 112, i / 14f) * Mathf.Deg2Rad;
                if (Mathf.Abs(a) < .42f) continue;
                Soft(w, P(0, .002f + .028f * Mathf.Cos(a), .041f * Mathf.Sin(a)), P(.021f - .003f * Mathf.Abs(a), .0045f, .0095f), .0018f, gold, "Bakla").localEulerAngles = P(a * Mathf.Rad2Deg * .9f, 0, 0);
            }
            Disc(w, P(0, .030f, 0), .044f, .010f, 0xe0b040).GetComponent<Renderer>().sharedMaterial = gold;
            Disc(w, P(0, .0358f, 0), .036f, .002f, 0xf7f2e2);
            for (int i = 0; i < 12; i++) Box(w, P(.0150f * Mathf.Sin(i * Mathf.PI / 6), .0370f, .0150f * Mathf.Cos(i * Mathf.PI / 6)), P(.0014f, .0008f, .0036f), 0x8a6a20).localEulerAngles = P(0, i * 30, 0);
            Box(w, P(.0028f, .0373f, .0030f), P(.0020f, .0008f, .0085f), 0x181818).localEulerAngles = P(0, 45, 0);
            Box(w, P(-.0050f, .0373f, .0030f), P(.0015f, .0008f, .0120f), 0x181818).localEulerAngles = P(0, -60, 0);
            Disc(w, P(.0245f, .030f, 0), .006f, .005f, 0xe0b040).localEulerAngles = P(0, 0, 90);
        }
    }

    // Duvar saati: akrep ve yelkovan kariyerin saatini gösterir.
    internal sealed class HomeClock : MonoBehaviour
    {
        Transform hour, minute;

        internal static void Build(Transform g, Vector3 at)
        {
            var c = Group(g, "Duvar saati", at, 90);
            var face = Root(c, "Yüz");
            face.localEulerAngles = new(90, 0, 0);
            Put(face, "Kasa", Lathe(new Vector2(185, 0), new Vector2(190, 12), new Vector2(188, 40), new Vector2(176, 50), new Vector2(166, 46), new Vector2(162, 26), new Vector2(0, 26)), Finish(0x5b3620, .6f));
            Disc(face, new(0, .027f, 0), .325f, .004f, 0xf6f0e0);
            for (int i = 0; i < 60; i++)
            {
                float a = i * 6 * Mathf.Deg2Rad;
                bool big = i % 5 == 0;
                Box(face, new(.145f * Mathf.Sin(a), .0295f, .145f * Mathf.Cos(a)), big ? new(.008f, .002f, .024f) : new(.003f, .002f, .010f), 0x2a1c12).localEulerAngles = new(0, i * 6, 0);
            }
            var clock = c.gameObject.AddComponent<HomeClock>();
            clock.hour = Root(face, "Akrep", new(0, .032f, 0));
            Box(clock.hour, new(0, 0, .036f), new(.011f, .003f, .092f), 0x1a1210);
            clock.minute = Root(face, "Yelkovan", new(0, .036f, 0));
            Box(clock.minute, new(0, 0, .052f), new(.007f, .003f, .132f), 0x1a1210);
            Disc(face, new(0, .038f, 0), .020f, .006f, 0xd2a142);
            Weld(c, 0, clock.hour, clock.minute);
            clock.Update();
        }

        void Update()
        {
            if (!CareerMode.Active) return;
            float m = (float)CareerMode.State.Data.minute;
            hour.localEulerAngles = new(0, m * .5f, 0);
            minute.localEulerAngles = new(0, m * 6, 0);
        }
    }

    // Mutfak musluğu: eskisi damlatır; onarılınca krom musluk açılıp kapanır.
    internal sealed class HomeTap : MonoBehaviour
    {
        Transform drop, stream;
        AudioSource sound;
        HouseLayout layout;
        static AudioClip plink, flow;
        bool open, repaired;
        float fall;

        internal static void Build(Transform p, Vector3 at, HouseLayout d)
        {
            var g = d.Tap = Root(p, "Musluk", at);
            var worn = d.Worn(CareerGoods.Plumbing, Root(g, "Paslı musluk"));
            Line(worn, new(0, .01f, -.24f), new(0, .39f, -.24f), .035f, 0x5b4a3c);
            Line(worn, new(0, .39f, -.24f), new(0, .36f, 0), .035f, 0x5b4a3c);
            Disc(worn, new(.06f, .06f, -.24f), .05f, .02f, 0x7a4a2c);
            var tap = g.gameObject.AddComponent<HomeTap>();
            tap.layout = d;
            tap.drop = Ball(worn, new(0, .34f, .01f), new(.012f, .018f, .012f), 0x9ec4d2);

            var fresh = d.Fresh(CareerGoods.Plumbing, Root(g, "Krom musluk"));
            var chrome = Finish(0xd2d7da, .9f, .7f);
            Put(fresh, "Taban", Turned(new Vector2(0, 60), new Vector2(20, 60), new Vector2(24, 20), new Vector2(34, 0), new Vector2(0, 0)), chrome, new(0, 0, -.22f));
            Put(fresh, "Boru", Tube(Smooth(6, new(0, .05f, -.22f), new(0, .26f, -.22f), new(0, .34f, -.17f), new(0, .35f, -.08f), new(0, .31f, -.02f), new(0, .26f, -.01f)), .013f, 10), chrome);
            foreach (int s in new[] { -1, 1 })
            {
                Put(fresh, "Vana", Turned(new Vector2(0, 46), new Vector2(9, 46), new Vector2(9, 0), new Vector2(0, 0)), chrome, new(s * .09f, 0, -.22f));
                foreach (int k in new[] { 0, 90 }) Box(fresh, new(s * .09f, .05f, -.22f), new(.05f, .01f, .01f), 0xd2d7da).localEulerAngles = new(0, k + 20, 0);
                Ball(fresh, new(s * .09f, .056f, -.22f), new(.016f, .01f, .016f), s < 0 ? 0xc0392b : 0x2f6fb0);
            }
            Weld(fresh, 0);
            if (Bootstrap.Current.glass)
            {
                tap.stream = Disc(fresh, new(0, .135f, -.01f), .014f, .25f, 0xbfe4f2);
                tap.stream.GetComponent<Renderer>().sharedMaterial = Bootstrap.Current.glass;
            }
            else tap.stream = Disc(fresh, new(0, .135f, -.01f), .010f, .25f, 0xbfe4f2);
            tap.stream.gameObject.SetActive(false);
            var hit = fresh.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new(0, .18f, -.12f);
            hit.size = new(.32f, .42f, .34f);
            var act = fresh.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => tap.open ? "Musluğu kapat" : "Musluğu aç";
            act.Use = tap.Turn;
            d.Goods.Add((CareerGoods.Plumbing, own => { tap.repaired = own; if (!own && tap.open) tap.Turn(); }));
            tap.sound = HouseSounds.Source(g);
            tap.sound.maxDistance = 7;
        }

        void Turn()
        {
            open = !open;
            stream.gameObject.SetActive(open);
            if (!open) { sound.Stop(); return; }
            flow = flow ? flow : Noise();
            sound.clip = flow;
            sound.loop = true;
            sound.volume = .16f * Bootstrap.Current.settings.sfxVolume;
            sound.Play();
        }

        void Update()
        {
            if (HouseHud.Frozen || repaired) return;
            // Damla birikir, kopar ve evyeye düşer.
            float was = fall;
            fall = (fall + Time.deltaTime) % 1.9f;
            float swell = Mathf.Clamp01(fall / 1.5f), t = Mathf.Max(0, fall - 1.5f);
            drop.localPosition = new(0, Mathf.Max(.02f, .335f - 4.9f * t * t), .01f);
            drop.localScale = Vector3.one * (.004f + .010f * swell);
            drop.gameObject.SetActive(drop.localPosition.y > .025f);
            if (was < 1.755f && fall >= 1.755f)
            {
                plink = plink ? plink : Plink();
                sound.PlayOneShot(plink, .22f * Bootstrap.Current.settings.sfxVolume);
            }
        }

        static AudioClip Plink()
        {
            const int rate = 22050;
            var data = new float[rate / 6];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, hz = 900 + 700 * t * 6;
                data[i] = Mathf.Sin(2 * Mathf.PI * hz * t) * Mathf.Exp(-t * 42) * Mathf.Clamp01(t * 900) * .6f;
            }
            var c = AudioClip.Create("Damla", data.Length, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip Noise()
        {
            const int rate = 22050;
            var data = new float[rate];
            var r = new System.Random(4);
            float a = 0, b = 0;
            // Son çeyrek baştakiyle kaynaşır: döngü dikişi duyulmaz.
            var raw = new float[rate + rate / 4];
            for (int i = 0; i < raw.Length; i++)
            {
                float w = (float)r.NextDouble() * 2 - 1;
                a += (w - a) * .45f;
                b += (a - b) * .06f;
                raw[i] = (a - b) * .7f;
            }
            for (int i = 0; i < rate; i++)
            {
                float u = Mathf.Clamp01((float)i / (rate / 4));
                data[i] = raw[i] * Mathf.Sqrt(u) + (i < rate / 4 ? raw[rate + i] * Mathf.Sqrt(1 - u) : 0);
            }
            var c = AudioClip.Create("Su", rate, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
