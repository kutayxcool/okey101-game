using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // İki halkanın arasındaki arka geçitler: Kervan Geçidi, çarşının doğu kapısı, Çeşme Avlusu ve Depo Yolu. x evin yerelindeki x'tir.
    internal static partial class CityRoads
    {
        const float BX = RichCity.BazaarX, BZ = RichCity.BazaarZ, DX = RichCity.DepotX, DZ = RichCity.DepotZ;
        // Geçidin kuzeye çıkan kolu üç dirsek yapar: arka apartmanların ve depoların duvarının arasından dolanır.
        const float LaneW = RichCity.Lane - 2.4f, LaneE = RichCity.Lane + 2.4f, Bend1 = -69.2f, Bend0 = -73.6f, MidE = 37.6f, Bend2 = BZ - 9.8f;
        static readonly float BackWall = 34.06f + StreetBuilder.Offset.x, MidW = BackWall, GateW = BackWall;       // arka apartmanların sırtı
        const float P0 = RichCity.PassFrom, P1 = RichCity.PassTo;
        const float RoadW = RichCity.DepotRoad - 3.6f, RoadE = RichCity.DepotRoad + 3.6f;

        static void Lanes(Transform s, Transform lamps, System.Random r)
        {
            void Stone(float x0, float x1, float z0, float z1) => Area(s, x0, x1, z0, z1, Walk, .2f, Pavers, 1.4f, "Geçit");
            // Kervan Geçidi: Bizim Sokak'tan doğuya, sonra çarşının batı kapısına.
            Stone(Hx + 5.44f, LaneE, P0, P1);
            Stone(LaneW, LaneE, P1, Bend1);
            Stone(LaneE, MidE, Bend0, Bend1);
            Stone(MidW, MidE, Bend1, Bend2);
            Stone(GateW, BX - 28, Bend2, BZ + 2.6f);
            // Doğu kapısından Fener Yolu'na.
            Stone(BX + 28, Ex - 5.5f, RichCity.EastFrom, RichCity.EastTo);
            // Güney kapısından depolara, kuzey kapısından avluya.
            Stone(BX - 2.6f, BX + 2.6f, DZ + 18, BZ - 22);
            Stone(BX - 9, BX + 9, BZ + 22, -4.5f);

            // Bahçe duvarları.
            Wall3(s, Hx + 15.4f, LaneE + .2f, P0 - .1f, P0 - .1f, r);
            Wall3(s, Hx + 15.4f, LaneW - .1f, P1 + .1f, P1 + .1f, r);
            Wall3(s, LaneW - .1f, LaneW - .1f, P1 + .1f, Bend1 + .1f, r);
            Wall3(s, LaneW - .1f, MidW, Bend1 + .1f, Bend1 + .1f, r);
            Wall3(s, MidW - .15f, MidW - .15f, Bend1 + .1f, -67.7f, r);
            Wall3(s, MidW - .15f, MidW - .15f, -54.3f, -51.7f, r);
            Wall3(s, LaneE + .2f, LaneE + .2f, P0 - .1f, Bend0 - .1f, r);
            Wall3(s, LaneE + .2f, MidE + .2f, Bend0 - .1f, Bend0 - .1f, r);
            Wall3(s, MidE + .2f, MidE + .2f, Bend0 - .1f, Bend2 + .2f, r);
            Wall3(s, GateW - .2f, BX - 28, BZ + 2.7f, BZ + 2.7f, r);
            Wall3(s, BX + 28, Ex - 15.4f, RichCity.EastFrom - .1f, RichCity.EastFrom - .1f, r);
            Wall3(s, BX + 28, Ex - 15.4f, RichCity.EastTo + .1f, RichCity.EastTo + .1f, r);
            foreach (int k in new[] { -1, 1 }) Wall3(s, BX + k * 2.7f, BX + k * 2.7f, DZ + 18, BZ - 22, r);
            foreach (int k in new[] { -1, 1 }) Wall3(s, BX + k * 9.1f, BX + k * 9.1f, BZ + 21.6f, -4.4f, r);
            Wall3(s, BX - 9.1f, BX + 9.1f, -4.4f, -4.4f, r);

            // Geçidin ağızlarındaki kemerler ve lambalar.
            Arch(s, W(Hx + 15.6f, Walk, (P0 + P1) / 2), 90, P1 - P0, "Kervan Geçidi", "Bizim Sokak'a çıkar", "Kapalı Çarşı");
            Arch(s, W(Ex - 15.6f, Walk, (RichCity.EastFrom + RichCity.EastTo) / 2), -90, RichCity.EastTo - RichCity.EastFrom, "Doğu Geçidi", "Fener Yolu'na çıkar", "Kapalı Çarşı");
            foreach (var (x, z, yaw) in new[] { (12f, P1 - .05f, -90f), (LaneW + .05f, -79f, 0f), (MidE + .05f, -60f, 180f), (BackWall, BZ - 7.4f, 0f), (100f, RichCity.EastTo - .05f, -90f), (BX - 8.95f, -12f, 0f), (BX + 8.95f, -12f, 180f) }) Sconce(s, lamps, W(x, Walk, z), yaw);

            // Kervan Geçidi'nin eşyası: saksılar, sedir, çamaşır ipi, bisikletlik.
            foreach (float z in new[] { -86.5f, -75.5f }) Planter(s, W(LaneW + .55f, Walk, z), r);
            foreach (float z in new[] { -66f, -58.5f, -47f }) Planter(s, W(z > -50 ? GateW + .55f : MidW + .55f, Walk, z), r);
            foreach (float z in new[] { -88f, -80f }) Planter(s, W(LaneE - .5f, Walk, z), r);
            foreach (float z in new[] { -71.4f, -53.4f }) Planter(s, W(MidE - .5f, Walk, z), r);
            Washing(s, W(LaneW, 0, -83), LaneE - LaneW, r);
            Washing(s, W(MidW, 0, -63.5f), MidE - MidW, r);
            Bench3(s, W(LaneE - .52f, Walk, -76.5f), -90);
            Bench3(s, W(MidE - .45f, Walk, -57), -90);
            // Arka apartmanların geçide bakan yüzü: pencereler, borular; duvarda resim.
            foreach (float z in new[] { -65.3f, -61.8f, -58.4f, -55.4f, -49.6f, -46.4f, -42 }) for (int k = 0; k < 4; k++) BackWindow(s, W(BackWall, 1.3f + k * 3.05f + (k == 0 ? 1.2f : 0), z), r);
            foreach (float z in new[] { -67.4f, -53.9f, -47f }) Line(s, W(BackWall + .07f, 0, z), W(BackWall + .07f, 9.2f, z), .11f, 0x6a6e70);
            Mural(s, W(20.6f, 1.36f, P1 + .06f), 180);
            Mural(s, W(22.4f, 1.36f, P0 + .06f), 0);
            Gatelet(s, W(9.6f, Walk, P0 + .06f), 0, 0x2c6a7a);
            Gatelet(s, W(12.6f, Walk, P1 - .06f), 180, 0x8a4a2c);
            Gatelet(s, W(LaneE + .03f, Walk, -84), -90, 0x4a6a3a);
            Way(s, W(Hx + 4.6f, Walk, P1 + 1.6f), 0, ("Kapalı Çarşı", -1));
            Way(s, W(Ex - 4.6f, Walk, RichCity.EastTo + 1.8f), 0, ("Kapalı Çarşı", 1), ("Çeşme Avlusu", 1));
            foreach (float x in new[] { 6.5f, 20f }) Planter(s, W(x, Walk, P0 + .55f), r);
            Bench3(s, W(24, Walk, P0 + .5f), 0);

            // Çeşme Avlusu: çınar, çeşme ve çay masaları. Yazıları güneyden gelen okur.
            Meydan.Linden(s, W(BX + 4.6f, Walk, -10.2f), r);
            Ring3(s, W(BX + 4.6f, Walk, -10.2f), 1.25f);
            var f = Group(s, "Eski çeşme", W(BX - 2.4f, Walk, -4.75f), 180);
            var marble = Finish(0xd8d2c2, .45f);
            Slab(f, P(0, 1.35f, 0), P(3.2f, 2.7f, .45f), marble, 2, true, "Çeşme");
            Soft(f, P(0, 2.82f, .06f), P(3.6f, .26f, .75f), .05f, marble);
            Soft(f, P(0, 3.06f, .02f), P(2.6f, .26f, .60f), .05f, marble);
            Box(f, P(0, 1.55f, .235f), P(1.7f, 1.5f, .02f), 0x2e6f8a);
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) Box(f, P(-.64f + i * .32f, 1.0f + j * .36f, .25f), P(.27f, .31f, .012f), (i + j) % 2 == 0 ? 0xf0ece0 : 0x3a8aa8);
            Disc(f, P(0, 1.10f, .36f), .05f, .20f, 0xc89a3c).localEulerAngles = P(90, 0, 0);
            Slab(f, P(0, .26f, .66f), P(1.9f, .52f, .86f), marble, 1.4f, true, "Kurna");
            Box(f, P(0, .525f, .66f), P(1.6f, .012f, .58f), 0x5aa0b8);
            Sign(f, "SU GİBİ AZİZ OL", P(0, 2.45f, .24f), .19f, Rgb(0x8a6a24), 180);
            Court(s, lamps, r);
            foreach (var (x, z) in new[] { (BX - 5.8f, -14.2f), (BX + 5.4f, -15.6f) })
            {
                Round3(s, W(x, Walk, z));
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120 * Mathf.Deg2Rad;
                    Taburet(s, W(x + Mathf.Sin(a) * .78f, Walk, z + Mathf.Cos(a) * .78f));
                }
            }

            // Depo Yolu: Altın Cadde'den avlunun kapısına.
            float gz0 = DZ - 16.5f, gz1 = DZ - 8.5f;
            Area(s, RoadW, RoadE, Sz + 3.8f, -99, 0, .06f, Asphalt, 5, "Depo Yolu");
            Slab(s, W((RoadW + RoadE) / 2, .118f, Sz + 4.65f), P(RoadE - RoadW, .02f, 1.7f), Asphalt, 4, false, "Giriş");
            Area(s, DX + 33, RoadW, gz0, gz1, 0, .06f, Asphalt, 5, "Depo Yolu");
            for (float z = Sz + 12; z < -112; z += 6) Box(s, W(RichCity.DepotRoad, .004f, z), P(.12f, .006f, 2.6f), 0xd9d3b8);
            Wall3(s, RoadW - .1f, RoadW - .1f, Sz + 6, gz0 - .1f, r, 3);
            Wall3(s, RoadW - 3.2f, RoadW - .1f, gz0 - .1f, gz0 - .1f, r, 3);
            Wall3(s, RoadE + .1f, RoadE + .1f, Sz + 6, -98.9f, r, 3);
            Wall3(s, RoadW - 3.2f, RoadE + .1f, -98.9f, -98.9f, r, 3);
            Wall3(s, RoadW - 3.2f, RoadW - 3.2f, gz1, -98.9f, r, 3);
            foreach (float z in new[] { -138f, -116f }) StreetLamp(s, lamps, W(RoadE - .5f, 0, z), 180, false);
            Way(s, W(RoadW - .8f, Walk, Sz + 4.4f), 90, ("Depolar", -1), ("Kapalı Çarşı", -1));
            // Duvarların arkasında kalan boş toprakta ağaçlar.
            foreach (var (x, z) in new[] { (12f, -101f), (24f, -104f), (40f, -66f), (52f, -69f), (78f, -68f), (90f, -60f), (100f, -52f), (98f, -30f), (84f, -12f), (44f, -10f), (38f, -28f), (92f, 8f), (60f, 6f), (40f, 12f), (76f, 16f), (94f, -126f), (40f, -122f), (60f, -126f), (78f, -120f) })
                Tree(s, W(x, 0, z), r);
        }

        // Avlunun eşyası: taş göbek, çiçekçi ve kitapçı tezgâhları, ikinci ağaç, sedirler, tepede ampul dizileri.
        static void Court(Transform s, Transform lamps, System.Random r)
        {
            var hub = Group(s, "Avlu göbeği", W(BX - .2f, Walk + .004f, -12.4f), 0);
            foreach (var (d, h, c) in new[] { (5.4f, .006f, 0x8a7a62), (5.0f, .010f, 0xcabd9e), (3.5f, .014f, 0x9a5a42), (3.1f, .018f, 0xcabd9e), (1.0f, .022f, 0x3a7a8a) }) Disc(hub, P(0, h / 2, 0), d, h, c);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 * Mathf.Deg2Rad;
                Box(hub, P(Mathf.Sin(a) * 1.02f, .012f, Mathf.Cos(a) * 1.02f), P(.34f, .024f, .98f), i % 2 == 0 ? 0x9a5a42 : 0x5a7a6a).localEulerAngles = P(0, i * 45, 0);
            }
            Tree(s, W(BX - 7.4f, Walk, -17.6f), r);
            Bench3(s, W(BX - 8.35f, Walk, -10.2f), 90);
            Bench3(s, W(BX + 8.35f, Walk, -12.8f), -90);
            foreach (var (x, z) in new[] { (BX - 8.3f, -12.6f), (BX + 8.3f, -10.4f), (BX - 4.9f, -5.4f), (BX + .1f, -5.4f) }) Planter(s, W(x, Walk, z), r);

            // Tezgâh: dört direk, çizgili tente, basamaklı sıra.
            Transform Stall(Vector3 at, float yaw, int a, int b, string name)
            {
                var g = Group(s, name, at, yaw);
                foreach (int k in new[] { -1, 1 }) foreach (float z in new[] { -.55f, .75f }) Line(g, P(k * 1.2f, 0, z), P(k * 1.2f, z > 0 ? 2.12f : 2.5f, z), .05f, 0x6b4428);
                for (int i = 0; i < 8; i++)
                {
                    int c = i % 2 == 0 ? a : b;
                    Box(g, P(-1.19f + i * .34f, 2.34f, .13f), P(.34f, .03f, 1.56f), c).localEulerAngles = P(15.5f, 0, 0);
                    Box(g, P(-1.19f + i * .34f, 2.04f, .885f), P(.34f, .20f, .02f), c);
                }
                for (int i = 0; i < 3; i++) Soft(g, P(0, .18f + i * .24f, .45f - i * .38f), P(2.3f, .36f + i * .48f, .40f), .02f, Finish(0x8a5a34, .25f));
                Blocker(g, P(0, .7f, .1f), P(2.4f, 1.4f, 1.3f));
                return g;
            }
            var flowers = Stall(W(BX - 7.3f, Walk, -6.9f), 125, 0xe4578a, 0xf6efe0, "Çiçekçi tezgâhı");
            int[] tones = { 0xe0507a, 0xf2c14e, 0xffffff, 0xc84a3a, 0x8a5ac8, 0xf08a3a };
            for (int i = 0; i < 3; i++) for (int j = 0; j < 5; j++)
            {
                var at = P(-.92f + j * .46f, .36f + i * .48f, .45f - i * .38f);
                Disc(flowers, at + P(0, .09f, 0), .24f, .18f, (i + j) % 2 == 0 ? 0xb8643c : 0x9aa2a8);
                Ball(flowers, at + P(0, .24f, 0), P(.30f, .20f, .30f), 0x4f8a44);
                for (int k = 0; k < 7; k++) { float a = k * .9f; Ball(flowers, at + P(Mathf.Sin(a) * .10f * (k > 0 ? 1 : 0), .33f + .02f * (k % 3), Mathf.Cos(a) * .10f * (k > 0 ? 1 : 0)), Vector3.one * .095f, tones[(i * 5 + j) % 6]); }
            }
            Sign(flowers, "ÇİÇEK", P(0, 2.04f, .90f), .16f, Rgb(0x7a1e44), 180);
            var books = Stall(W(BX + 7.4f, Walk, -6.4f), -125, 0x2f6a8a, 0xf6efe0, "Kitapçı tezgâhı");
            for (int i = 0; i < 3; i++)
            {
                float x = -1.08f;
                while (x < 1.0f)
                {
                    float w = .045f + .05f * (float)r.NextDouble(), h = .24f + .10f * (float)r.NextDouble();
                    if (r.Next(7) == 0) { Box(books, P(x + .13f, .40f + i * .48f, .45f - i * .38f), P(.26f, .06f, .20f), tones[r.Next(6)]); x += .3f; continue; }
                    var b = Box(books, P(x + w / 2, .36f + i * .48f + h / 2, .45f - i * .38f), P(w, h, .19f), new[] { 0x8a2a24, 0x24506e, 0x2f6a4a, 0xc89a3c, 0x5a3a6a, 0xd8ccb0 }[r.Next(6)]);
                    if (r.Next(6) == 0) b.localEulerAngles = P(0, 0, -7);
                    x += w + .006f;
                }
            }
            Sign(books, "KİTAP", P(0, 2.04f, .90f), .16f, Rgb(0xf6efe0), 180);

            // Ampul dizileri: duvardan duvara, ortada hafif sarkar.
            foreach (var (z0, z1) in new[] { (-8.4f, -12.6f), (-13.2f, -9.0f), (-17.4f, -14.4f) })
            {
                Vector3 a = W(BX - 8.9f, 3.7f, z0), b = W(BX + 8.9f, 3.7f, z1), last = a;
                foreach (var end in new[] { a, b }) Line(s, P(end.x, 2.3f, end.z), end + P(0, .1f, 0), .05f, 0x3a3e42);
                for (int i = 1; i <= 14; i++)
                {
                    float t = i / 14f;
                    var p = Vector3.Lerp(a, b, t) - P(0, 2.4f * t * (1 - t), 0);
                    Line(s, last, p, .014f, 0x26282a);
                    if (i < 14) Ball(s, p - P(0, .07f, 0), P(.10f, .13f, .10f), 0xffd890).GetComponent<Renderer>().sharedMaterial = Paint(new[] { 0xffd890, 0xf2a24e, 0x8ad0c0, 0xe87a8a }[i % 4], true);
                    last = p;
                }
            }
            Lamp(lamps, W(BX, 3.0f, -11.5f), 7, Rgb(0xffcf8a), 14);
        }

        // Taş duvar: üstünde kiremit harpuşta, arada sarmaşık.
        static void Wall3(Transform s, float x0, float x1, float z0, float z1, System.Random r, float high = 2.4f)
        {
            float w = Mathf.Max(.3f, x1 - x0), d = Mathf.Max(.3f, z1 - z0);
            bool along = w > d;
            var mid = W((x0 + x1) / 2, high / 2, (z0 + z1) / 2);
            Slab(s, mid, P(w, high, d), Plaster(0xb8a88e), 2.2f, true, "Bahçe duvarı");
            Blocker(s, mid + P(0, high, 0), P(w, high, d));
            Box(s, mid + P(0, high / 2 + .05f, 0), P(along ? w : .46f, .10f, along ? .46f : d), 0xa85a3c);
            float len = along ? w : d;
            for (float t = 2 + (float)r.NextDouble() * 4; t < len - 1.5f; t += 5 + (float)r.NextDouble() * 7)
                foreach (int side in new[] { -1, 1 })
                {
                    if (r.Next(3) == 0) continue;
                    // Harpuştadan sarkan sarmaşık: üstte sık ve geniş, aşağı indikçe seyrek; duvara yatık yapraklar.
                    float a = -len / 2 + t, wide = .7f + .6f * (float)r.NextDouble(), drop = high * (.5f + .3f * (float)r.NextDouble());
                    for (int i = 0; i < 46; i++)
                    {
                        float v = (float)r.NextDouble(); v *= v;
                        float u = Mathf.Clamp(a + ((float)r.NextDouble() - .5f) * 2 * wide * (1 - v * .7f), -len / 2 + .2f, len / 2 - .2f), y = high / 2 + .06f - v * drop, z = side * (.17f + (v < .06f ? .09f : .03f * (float)r.NextDouble()));
                        float size = .13f + .09f * (float)r.NextDouble();
                        var leaf = Box(s, mid + (along ? P(u, y, z) : P(z, y, u)), along ? P(size, size, .018f) : P(.018f, size, size), new[] { 0x3f6e34, 0x4f843e, 0x5f984a, 0x457a4a }[r.Next(4)]);
                        float roll = 30 + 30 * (float)r.NextDouble(), lean = 24 * ((float)r.NextDouble() - .5f);
                        leaf.localEulerAngles = along ? P(lean, lean, roll) : P(roll, lean, lean);
                    }
                }
        }

        // Geçidin üstündeki taş kemer; yazısı yoldan gelene bakar.
        static void Arch(Transform s, Vector3 at, float yaw, float wide, string title, string line, string front)
        {
            var g = Group(s, "Geçit kemeri", at, yaw);
            var stone = Finish(0xb0a488, .2f);
            foreach (int k in new[] { -1, 1 })
            {
                Slab(g, P(k * (wide / 2 - .28f), 1.6f, 0), P(.56f, 3.2f, .7f), stone, 1.4f, true, "Ayak");
                Soft(g, P(k * (wide / 2 - .28f), 3.24f, 0), P(.74f, .16f, .88f), .03f, stone);
            }
            Soft(g, P(0, 3.72f, 0), P(wide, .82f, .62f), .04f, stone);
            Soft(g, P(0, 4.20f, 0), P(wide + .3f, .16f, .84f), .03f, Finish(0xa85a3c, .2f));
            foreach (int k in new[] { 0, 180 })
            {
                var f = Group(g, "Yazı", P(0, 3.74f, 0), k);
                Soft(f, P(0, 0, .30f), P(wide - .5f, .62f, .06f), .02f, Finish(0x24563a, .4f));
                Sign(f, k == 180 ? front : title, P(0, k == 180 ? 0 : .08f, .335f), k == 180 ? .34f : .26f, Rgb(0xf2d890), 180);
                if (k == 0) Sign(f, line, P(0, -.19f, .335f), .15f, Color.white, 180);
            }
        }

        // Arka cephe penceresi: kasa, perde ya da ışık, denizlik; bazen önünde saksı ya da klima.
        static void BackWindow(Transform s, Vector3 at, System.Random r)
        {
            var g = Group(s, "Arka pencere", at, 90);
            bool lit = r.Next(3) == 0;
            Soft(g, P(0, .62f, .02f), P(1.06f, 1.42f, .08f), .02f, Finish(0xe6dfcf, .3f));
            Box(g, P(0, .62f, .063f), P(.88f, 1.24f, .01f), 0x22303a).GetComponent<Renderer>().sharedMaterial = lit ? Paint(0xf4cf86, true) : Finish(0x22303a, .85f);
            Box(g, P(0, .62f, .072f), P(.05f, 1.24f, .012f), 0xe6dfcf);
            Box(g, P(0, .88f, .072f), P(.88f, .05f, .012f), 0xe6dfcf);
            Soft(g, P(0, -.12f, .08f), P(1.2f, .07f, .24f), .015f, Finish(0xcfc6b2, .3f));
            int extra = r.Next(5);
            if (extra == 0) for (int i = -1; i <= 1; i++) { Box(g, P(i * .3f, .0f, .13f), P(.2f, .16f, .16f), 0xb8643c); Ball(g, P(i * .3f, .16f, .13f), P(.26f, .24f, .24f), i == 0 ? 0xd85a7a : 0x4f8a44); }
            else if (extra == 1) { Soft(g, P(.95f, .1f, .2f), P(.72f, .5f, .3f), .03f, Finish(0xdcdcd6, .3f)); Disc(g, P(.88f, .1f, .355f), .36f, .012f, 0x4a4e52).localEulerAngles = P(90, 0, 0); }
            else if (extra == 2) for (int i = 0; i < 5; i++) Line(g, P(-.36f + i * .18f, .02f, .10f), P(-.36f + i * .18f, 1.22f, .10f), .022f, 0x3a3e42);
        }

        // Bahçe duvarındaki resim: çay bardağı, okey taşları ve Boğaz'da bir vapur. Yazısı duvarın önünden okunur.
        static void Mural(Transform s, Vector3 at, float yaw)
        {
            var g = Group(s, "Duvar resmi", at, yaw);
            void Flat(float x, float y, float z, float w, float h, int rgb, float turn = 0) => Box(g, P(x, y, z), P(w, h, .006f), rgb).localEulerAngles = P(0, 0, turn);
            void Spot(float x, float y, float z, float d, int rgb) => Disc(g, P(x, y, z), d, .006f, rgb).localEulerAngles = P(90, 0, 0);
            Flat(0, 0, .006f, 6.2f, 1.9f, 0x2f8a96);
            Flat(0, -.66f, .013f, 6.2f, .58f, 0x1d5f7c);
            Spot(-2.2f, .45f, .013f, .72f, 0xf6c64a);
            for (int i = 0; i < 6; i++) Flat(-2.6f + i * 1.02f, -.42f, .020f, .62f, .05f, 0x8ad0d8);
            // Vapur.
            Flat(-1.75f, -.28f, .020f, 1.5f, .26f, 0xf4efe2); Flat(-1.75f, -.45f, .020f, 1.36f, .12f, 0x8a2a24); Flat(-1.85f, -.05f, .020f, .96f, .22f, 0xf4efe2); Flat(-1.7f, .2f, .020f, .2f, .34f, 0xf2b82a);
            for (int i = 0; i < 5; i++) Flat(-2.2f + i * .19f, -.05f, .027f, .1f, .1f, 0x24506e);
            // Dört okey taşı.
            foreach (var (x, y, turn, n, c) in new[] { (.25f, .1f, 8f, "7", 0xc8281e), (.92f, .22f, -5f, "7", 0xd8a01c), (1.6f, .06f, 6f, "7", 0x2458b0), (2.28f, .2f, -8f, "7", 0x1c1e22) })
            {
                Flat(x, y, .020f, .56f, .82f, 0xb8ac90, turn);
                Flat(x - .02f, y + .02f, .027f, .54f, .80f, 0xf8f2e0, turn);
                Sign(g, n, P(x - .02f, y + .12f, .033f), .42f, Rgb(c), 180);
                Spot(x - .02f, y - .2f, .034f, .13f, c);
            }
            Sign(g, "KERVAN GEÇİDİ", P(1.25f, -.66f, .021f), .30f, Rgb(0xf8f2e0), 180);
        }

        // Duvardaki ahşap bahçe kapısı; açılmaz.
        static void Gatelet(Transform s, Vector3 at, float yaw, int rgb)
        {
            var g = Group(s, "Bahçe kapısı", at, yaw);
            foreach (int k in new[] { -1, 1 }) Soft(g, P(k * .66f, 1.02f, .06f), P(.18f, 2.04f, .16f), .02f, Finish(0xd8cdb4, .2f));
            Soft(g, P(0, 2.12f, .06f), P(1.6f, .18f, .20f), .02f, Finish(0xd8cdb4, .2f));
            for (int i = 0; i < 5; i++) Soft(g, P(-.46f + i * .23f, 1.0f, .05f), P(.218f, 2.0f, .06f), .008f, Finish(rgb, .25f));
            foreach (float y in new[] { .35f, 1.65f }) Box(g, P(0, y, .086f), P(1.1f, .12f, .02f), 0x3a2c20);
            Disc(g, P(.40f, 1.0f, .10f), .07f, .05f, 0xc89a3c).localEulerAngles = P(90, 0, 0);
            Box(g, P(0, .02f, .22f), P(1.3f, .06f, .4f), 0xb0a488);
        }

        static void Sconce(Transform s, Transform lamps, Vector3 at, float yaw)
        {
            var g = Group(s, "Fener", at, 90 - yaw);
            // Duvar plakası, kıvrık kol ve altı köşeli camlı fener.
            Soft(g, P(0, 2.42f, .02f), P(.13f, .46f, .05f), .015f, Finish(0x26282a, .4f));
            Line(g, P(0, 2.58f, .03f), P(0, 2.70f, .20f), .032f, 0x26282a); Line(g, P(0, 2.70f, .20f), P(0, 2.68f, .36f), .032f, 0x26282a); Line(g, P(0, 2.32f, .03f), P(0, 2.62f, .26f), .022f, 0x26282a);
            Line(g, P(0, 2.68f, .36f), P(0, 2.56f, .36f), .018f, 0x26282a);
            Disc(g, P(0, 2.53f, .36f), .15f, .07f, 0x26282a); Disc(g, P(0, 2.48f, .36f), .30f, .035f, 0x26282a);
            Disc(g, P(0, 2.31f, .36f), .20f, .30f, 0xffd890).GetComponent<Renderer>().sharedMaterial = Paint(0xffd890, true);
            for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Line(g, P(Mathf.Sin(a) * .115f, 2.15f, .36f + Mathf.Cos(a) * .115f), P(Mathf.Sin(a) * .125f, 2.47f, .36f + Mathf.Cos(a) * .125f), .018f, 0x26282a); }
            Disc(g, P(0, 2.14f, .36f), .26f, .035f, 0x26282a); Ball(g, P(0, 2.10f, .36f), Vector3.one * .06f, 0xc89a3c);
            Lamp(lamps, g.localPosition + P(0, 2.2f, 0) + g.localRotation * P(0, 0, .6f), 5, Rgb(0xffc878), 9);
        }

        static void Planter(Transform s, Vector3 at, System.Random r)
        {
            var g = Group(s, "Saksı", at, r.Next(360));
            Disc(g, P(0, .22f, 0), .46f, .44f, r.Next(2) == 0 ? 0xb8643c : 0x4a7f86);
            Ball(g, P(0, .62f, 0), P(.62f, .56f, .62f), 0x4f8a44);
            int tone = new[] { 0xe0507a, 0xf2c14e, 0xffffff, 0xc84a3a }[r.Next(4)];
            for (int i = 0; i < 6; i++) Ball(g, P(.27f * Mathf.Sin(i), .70f + .10f * Mathf.Sin(i * 2.3f), .27f * Mathf.Cos(i)), Vector3.one * .11f, tone);
            Blocker(g, P(0, .45f, 0), P(.5f, .9f, .5f));
        }

        // İki duvar arasında çamaşır ipi.
        internal static void Washing(Transform s, Vector3 at, float wide, System.Random r)
        {
            var g = Group(s, "Çamaşır ipi", at);
            foreach (float x in new[] { 0, wide }) Line(g, P(x, 2.3f, 0), P(x, 3.5f, 0), .05f, 0x5a5e60);
            Vector3 Sag(float t) => P(wide * t, 3.44f - .28f * Mathf.Sin(t * Mathf.PI), 0);
            for (int i = 0; i < 8; i++) Line(g, Sag(i / 8f), Sag((i + 1) / 8f), .016f, 0xe8e6de);
            int[] cloth = { 0xf0ece2, 0x4a7ab8, 0xc84a4a, 0xf2c14e, 0x6aa05a, 0xd88ab0 };
            for (int i = 0; i < 6; i++)
            {
                float t = .12f + i * .15f, h = .55f + .3f * (float)r.NextDouble();
                Box(g, Sag(t) - P(0, h / 2, 0), P(.46f, h, .02f), cloth[r.Next(cloth.Length)]);
            }
        }

        static void Bench3(Transform s, Vector3 at, float yaw)
        {
            var g = Group(s, "Sedir", at, yaw);
            Slab(g, P(0, .22f, 0), P(1.7f, .44f, .5f), Planks, 1, true, "Sedir");
            Soft(g, P(0, .49f, 0), P(1.62f, .10f, .46f), .04f, Finish(0xa8323a, .1f));
            foreach (int k in new[] { -1, 1 }) Soft(g, P(k * .5f, .66f, -.15f), P(.5f, .3f, .14f), .05f, Finish(k < 0 ? 0xd8a83a : 0x2c5a7a, .1f));
        }

        static void Ring3(Transform s, Vector3 at, float half)
        {
            var g = Group(s, "Ağaç sekisi", at);
            for (int i = 0; i < 8; i++)
            {
                var k = Group(g, "Seki", default, i * 45);
                Slab(k, P(0, .21f, half), P(half * .86f, .42f, .42f), Planks, 1, true, "Seki");
            }
        }

        static void Round3(Transform s, Vector3 at)
        {
            var g = Group(s, "Çay masası", at);
            Disc(g, P(0, .02f, 0), .42f, .04f, 0x3a3e44);
            Disc(g, P(0, .36f, 0), .07f, .68f, 0x3a3e44);
            Disc(g, P(0, .72f, 0), .78f, .04f, 0xc8a064);
            Blocker(g, P(0, .4f, 0), P(.6f, .8f, .6f));
            for (int i = 0; i < 2; i++) Disc(g, P(i * .3f - .15f, .765f, .1f), .07f, .05f, 0xb0481c);
        }

        static void Taburet(Transform s, Vector3 at)
        {
            var g = Group(s, "Tabure", at);
            Soft(g, P(0, .40f, 0), P(.36f, .07f, .36f), .03f, Finish(0x9a5a34, .3f));
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Line(g, P(x * .15f, 0, z * .15f), P(x * .12f, .38f, z * .12f), .035f, 0x6a3c22);
            Blocker(g, P(0, .22f, 0), P(.34f, .44f, .34f));
        }
    }
}
