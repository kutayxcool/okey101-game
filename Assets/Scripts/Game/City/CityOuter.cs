using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // RichCity'nin dış halkası: Bizim Sokak'ın kuzeyi, Sahil Yolu, Fener Yolu ve Altın Cadde. Beylerbeyi, Fener Burnu ve
    // Risk - Rich kendi önlerindeki yolu kendileri kurar; burada aralarındaki parçalar döşenir.
    // Bu dosyada x evin yerelindeki x'tir (RichCity'deki gibi); W onu mahallenin uzayına çevirir.
    internal static partial class CityRoads
    {
        const float Hx = RichCity.Home, Ex = RichCity.East, Cz = RichCity.Coast, Sz = RichCity.South;
        const float RichWest = RichCity.RichX - 9, RichEast = RichCity.RichX + 49.5f;      // kumarhanenin meydanı
        const float FenerWest = RichCity.FenerX - Fener.End, FenerEast = RichCity.FenerX + Fener.End;
        const float KahveEast = RichCity.KahveX + 40, YaliEast = RichCity.KahveX + 31.9f;  // Beylerbeyi'nin yolu ve son yalısı
        const float Quay = Cz + 9, Bank = Cz + 18.7f;                                      // iki kıyı çizgisi: kordon ve yalılar
        const float Park = -22;                                                            // sahil parkının doğu kenarı
        const float Bridge = -111;                                                         // köprünün yolun üstünden geçtiği yer

        static Vector3 W(float x, float y, float z) => new(x - StreetBuilder.Offset.x, y, z);

        static void Outer(Transform s, Transform lamps, System.Random r)
        {
            Ground2(s);
            Houses2(s, r);
            Shore(s, lamps, r);
            Lots(s, r);
            Lanes(s, lamps, r);
            Furniture2(s, lamps, r);
            RoadWorks(s, lamps, W(RichCity.WestEnd + 1.2f, 0, Cz), 90, "KÖPRÜ YOLU", "Karşı kıyı yakında açılıyor");
        }

        // ---------- Zemin ----------

        static void Area(Transform s, float x0, float x1, float z0, float z1, float top, float h, Material m, float tile, string name, bool solid = true)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 16)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 16));
            float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Slab(s, W(x0 + dx * (i + .5f), top - h / 2, z0 + dz * (j + .5f)), P(dx, h, dz), m, tile, solid, name);
        }
        static void Kerb2(Transform s, float x0, float x1, float z0, float z1) =>
            Box(s, W((x0 + x1) / 2, Y0, (z0 + z1) / 2), P(Mathf.Max(.16f, x1 - x0), .122f, Mathf.Max(.16f, z1 - z0)), 0x9a968e);

        static void Ground2(Transform s)
        {
            void Earth(float x0, float x1, float z0, float z1) => Area(s, x0, x1, z0, z1, -.08f, .1f, Dirt, 4, "Toprak");
            void Road(float x0, float x1, float z0, float z1) => Area(s, x0, x1, z0, z1, 0, .06f, Asphalt, 5, "Yol");
            void Side(float x0, float x1, float z0, float z1) => Area(s, x0, x1, z0, z1, Walk, Walk, Pavers, 1.2f, "Kaldırım");
            // Toprak. Beylerbeyi'nin altı boş kalır: kahvehanenin gizli katı oradadır.
            Earth(-172, -59.41f, 40.01f, Cz - 5.6f);
            Earth(-59.4f, FenerWest + .1f, 39.01f, Cz - 5.6f);
            Earth(-172, YaliEast - 53.4f, Cz + 5.3f, Bank);
            Earth(30.61f, 162, -110.99f, FenerZ + .1f);
            Earth(57.61f, 162, -260, -111);
            Earth(FenerEast - .1f, 215, FenerZ + .11f, Quay);
            // Yollar.
            Road(Hx - 3.5f, Hx + 3.5f, 18, Cz - 3.35f);
            Road(KahveEast, FenerWest, Cz - 3.35f, Cz + 3.35f);
            Road(FenerEast, Ex + 3.5f, Cz - 3.4f, Cz + 3.4f);
            Road(Ex - 3.5f, Ex + 3.5f, Sz + 3.8f, Cz - 3.4f);
            Road(Hx + 3.5f, RichCity.RichX - 16, Sz - 3.8f, Sz + 3.8f);
            Road(RichCity.RichX + 56, Ex + 3.5f, Sz - 3.8f, Sz + 3.8f);
            Area(s, -170, RichCity.WestEnd, Cz - 3.25f, Cz + 3.25f, 0, .06f, Asphalt, 5, "Köprü yolu", false);
            // Kaldırımlar.
            Side(Hx - 5.5f, Hx - 3.5f, 18, Cz - 5.6f);
            Side(Hx + 3.5f, Hx + 5.44f, 18, Cz - 5.6f);
            Side(KahveEast, Hx - 3.5f, Cz - 5.6f, Cz - 3.35f);
            Side(Hx + 3.5f, FenerWest, Cz - 5.6f, Cz - 3.35f);
            Side(KahveEast, FenerWest, Cz + 3.35f, Quay);
            Side(FenerEast, Ex - 3.5f, Sz + 5.5f, Cz - 3.4f);
            Side(FenerEast, Ex + 5.5f, Cz + 3.4f, Quay);
            Side(Ex + 3.5f, Ex + 5.5f, Sz - 6.4f, Cz + 3.4f);
            Side(Hx + 3.5f, RichWest, Sz + 3.8f, Sz + 5.5f);
            Side(RichEast, Ex - 3.5f, Sz + 3.8f, Sz + 5.5f);
            Side(Hx + 3.5f, RichCity.RichX - 16, Sz - 6.4f, Sz - 3.8f);
            Side(RichCity.RichX + 56, Ex + 3.5f, Sz - 6.4f, Sz - 3.8f);
            Area(s, -170, RichCity.WestEnd, Cz - 5.55f, Cz - 3.25f, Walk, Walk, Pavers, 1.2f, "Kaldırım", false);
            Area(s, -170, RichCity.WestEnd, Cz + 3.25f, Cz + 5.35f, Walk, Walk, Pavers, 1.2f, "Kaldırım", false);
            // Bordürler.
            Kerb2(s, Hx - 3.48f, Hx - 3.48f, 18, Cz - 3.35f);
            Kerb2(s, Hx + 3.48f, Hx + 3.48f, 18, Cz - 3.35f);
            Kerb2(s, KahveEast, Hx - 3.56f, Cz - 3.33f, Cz - 3.33f);
            Kerb2(s, Hx + 3.56f, FenerWest, Cz - 3.33f, Cz - 3.33f);
            Kerb2(s, KahveEast, FenerWest, Cz + 3.33f, Cz + 3.33f);
            Kerb2(s, FenerEast, Ex - 3.56f, Cz - 3.38f, Cz - 3.38f);
            Kerb2(s, FenerEast, Ex + 3.4f, Cz + 3.38f, Cz + 3.38f);
            Kerb2(s, Ex - 3.48f, Ex - 3.48f, Sz + 3.8f, Cz - 3.4f);
            Kerb2(s, Ex + 3.48f, Ex + 3.48f, Sz - 3.8f, Cz + 3.4f);
            Kerb2(s, Hx + 3.56f, RichCity.RichX - 16, Sz + 3.78f, Sz + 3.78f);
            Kerb2(s, RichCity.RichX + 56, Ex - 3.56f, Sz + 3.78f, Sz + 3.78f);
            Kerb2(s, Hx + 3.5f, RichCity.RichX - 16, Sz - 3.78f, Sz - 3.78f);
            Kerb2(s, RichCity.RichX + 56, Ex + 3.4f, Sz - 3.78f, Sz - 3.78f);
            // Orta çizgiler ve yaya geçitleri.
            void Dash(float x, float z, bool along) => Box(s, W(x, .004f, z), along ? P(.12f, .006f, 2.6f) : P(2.6f, .006f, .12f), 0xd9d3b8);
            for (float z = 22; z < Cz - 11; z += 6) Dash(Hx, z, true);
            for (float z = Sz + 14; z < Cz - 11; z += 6) Dash(Ex, z, true);
            for (float x = Hx + 12; x < RichCity.RichX - 17; x += 6) Dash(x, Sz, false);
            for (float x = RichCity.RichX + 59; x < Ex - 11; x += 6) Dash(x, Sz, false);
            for (float x = -96; x > -168; x -= 6) Dash(x, Cz, false);
            void Zebra(float x, float z, bool across)
            {
                for (int i = 0; i < 7; i++) Box(s, across ? W(x + (i - 3) * .95f, .005f, z) : W(x, .005f, z + (i - 3) * .95f), across ? P(.5f, .006f, 2.6f) : P(2.6f, .006f, .5f), 0xe2ddcc);
            }
            Zebra(Hx, Cz - 7.4f, true);
            Zebra(Hx + 8.6f, Cz, false);
            Zebra(Hx - 8.6f, Cz, false);
            Zebra(Ex, Cz - 7.4f, true);
            Zebra(Ex, Sz + 7.6f, true);
            Zebra(Hx + 7.4f, Sz, false);
            foreach (var (x, z) in new[] { (Hx - .6f, 38f), (Hx + .7f, 71f), (Ex + .5f, 44f), (Ex - .7f, -22f), (Ex + .4f, -98f), (12f, Sz + .6f), (108f, Sz - .5f) })
            {
                Disc(s, W(x, .006f, z), .72f, .012f, 0x2a2b2c);
                Disc(s, W(x, .009f, z), .6f, .01f, 0x3a3b3c);
            }
            foreach (var (x, z, w) in new[] { (Hx + 2.1f, 54f, 1.4f), (Ex - 2.2f, 12f, 1.6f), (Ex - 2.0f, -66f, 1.3f) })
            {
                Box(s, W(x, .003f, z), P(w * 1.3f, .006f, w), 0x1c1d1f).localEulerAngles = P(0, 17, 0);
                Box(s, W(x, .007f, z), P(w, .004f, w * .7f), 0x111214).GetComponent<Renderer>().sharedMaterial = Puddle;
            }
        }
        const float FenerZ = Cz - 33.4f + Fener.Behind;                                               // saray bahçesinin arkası

        // ---------- Evler ----------

        // Boş bırakılan arsalar: buralara RichCity'nin yeni yerleri gelecek. (yolun yanı, baştan, sona, başlık, alt yazı)
        static readonly (int side, float from, float to, string title, string line)[] Plots =
        {
            (-1, RichCity.StationFrom, RichCity.StationTo, null, null), (1, RichCity.ClinicFrom, RichCity.ClinicTo, null, null), (-1, RichCity.WorksFrom, RichCity.WorksTo, null, null),
            (1, RichCity.CabsFrom, RichCity.CabsTo, null, null), (-1, RichCity.EstateFrom, RichCity.EstateTo, null, null), (-1, RichCity.SmallFrom, RichCity.SmallTo, null, null),
            (1, RichCity.GardenFrom, RichCity.GardenTo, null, null), (-1, RichCity.EastFrom, RichCity.EastTo, null, null), (-1, RichCity.SweetFrom, RichCity.SweetTo, null, null)
        };

        static void Houses2(Transform s, System.Random r)
        {
            void Row(float line, float yaw, float from, float to, int n, float depth = 10)
            {
                float step = (to - from) / n;
                for (int i = 0; i < n; i++)
                {
                    float mid = from + step * (i + .5f);
                    Building(s, "Ev", yaw is 90 or -90 ? W(line, 0, mid) : W(mid, 0, line), yaw, Mathf.Abs(step), depth, 2 + r.Next(4), Skin(r), r, r.Next(3) == 0 ? Ground.Shop : Ground.Door);
                }
            }
            void Block(float x0, float x1, float z0, float z1, int floors, int color, bool north = false, bool south = false, bool east = false, bool west = false) =>
                Corner(s, r, x0 - StreetBuilder.Offset.x, x1 - StreetBuilder.Offset.x, z0, z1, floors, color, north, south, east, west);
            // Bizim Sokak'ın kuzeyi.
            Row(Hx - 5.5f, 90, 18, Cz - 15.6f, 5);
            Row(Hx + 5.4f, -90, 18, Cz - 19, 5);
            Block(Hx - 15.5f, Hx - 5.5f, Cz - 15.6f, Cz - 5.6f, 4, 0xc9b8a3, north: true, east: true);
            Block(Hx + 5.4f, FenerWest - .1f, Cz - 19, Cz - 5.6f, 4, 0xe0b8a0, north: true, west: true, east: true);
            // Altın Cadde.
            Row(Sz + 5.5f, 0 + 180, Hx + 15.4f, RichWest - 12.4f, 2);
            Block(RichWest - 12.4f, RichWest, Sz + 5.5f, Sz + 19.5f, 5, 0xc8b088, south: true, east: true);
            Block(RichEast + .1f, RichEast + 11.6f, Sz + 5.5f, Sz + 19.5f, 5, 0xb8bcc4, south: true, west: true);
            // Köşe binasının yanı Depo Yolu'dur.
            Block(Ex - 15.5f, Ex - 5.5f, Sz + 5.5f, Sz + 19.5f, 4, 0xd9b1a3, south: true, east: true);
            Row(Sz - 6.4f, 0, Hx + 3.5f, RichCity.RichX - 16, 3, 9);
            Row(Sz - 6.4f, 0, RichCity.GalleryTo, Ex + 15.5f, 2, 9);
            // Fener Yolu: batı ve doğu sıra, arsaların arası.
            void Along(int side, float from, float to)
            {
                float z = from;
                // Arsalar yol boyunca sıraya konur: aralarına ev, kendilerine boşluk düşer.
                var own = System.Array.FindAll(Plots, o => o.side == side && o.from >= from && o.to <= to);
                System.Array.Sort(own, (a, b) => a.from.CompareTo(b.from));
                foreach (var plot in own) { Fill(z, plot.from); z = plot.to; }
                Fill(z, to);
                void Fill(float a, float b) { if (b - a > 7) Row(Ex + side * 5.5f, side < 0 ? 90 : -90, a, b, Mathf.Max(1, Mathf.RoundToInt((b - a) / 12.6f))); }
            }
            Along(-1, Sz + 19.5f, FenerZ);
            Along(1, Sz - 15.4f, RichCity.VillaFrom);
            // Köşe villanındır; rıhtımın kalanı arkasından başlar.
            Row(Cz + 5.5f, 0, Ex + 37, Ex + 83, 4, 9);
            // Batı ucu: köprü ayağının iki yanında evler, yolun sonunda bir apartman. Buraya girilmez.
            foreach (var (line, yaw) in new[] { (Cz - 5.55f, 0f), (Cz + 5.35f, 180f) })
            {
                Row(line, yaw, RichCity.WestEnd - 1.1f, Bridge + 7.6f, 1);
                Row(line, yaw, Bridge - 9, -168, 4);
            }
            Building(s, "Ev", W(-169, 0, Cz), 90, 34, 9, 5, 0xc9b8a3, r);
            foreach (var (x, z, w, f) in new[] { (-118f, 74f, 13f, 4), (-84f, 66f, 14f, 5), (-128f, 58f, 14f, 3) }) Building(s, "Sırt evi", W(x, 0, z), 0, w, 9, f, Skin(r), r);
        }

        // ---------- Kıyı ----------

        static void Shore(Transform s, Transform lamps, System.Random r)
        {
            var stone = Plaster(0x8b8678);
            var cap = Finish(0xc9c2b2, .25f);
            // Rıhtım duvarı: kordon, park ve iki uçta karanın kenarı.
            void Wall(float x0, float x1, float z0, float z1)
            {
                Slab(s, W((x0 + x1) / 2, -1.5f, (z0 + z1) / 2), P(Mathf.Max(.5f, x1 - x0), 3.1f, Mathf.Max(.5f, z1 - z0)), stone, 2, true, "Rıhtım");
                Block(s, W((x0 + x1) / 2, .10f, (z0 + z1) / 2), P(Mathf.Max(.62f, x1 - x0), .12f, Mathf.Max(.62f, z1 - z0)), cap, 0xc9c2b2);
            }
            Wall(-172, YaliEast - 53.4f, Bank, Bank);
            Wall(YaliEast, Park, Bank, Bank);
            Wall(Park, Park, Quay, Bank + .3f);
            Wall(Park, FenerWest, Quay, Quay);
            Wall(FenerEast, 215, Quay, Quay);
            // Korkuluk: demir baba, üç boru.
            void Rail(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.2f));
                for (int i = 0; i <= n; i++)
                {
                    var q = Vector3.Lerp(a, b, (float)i / n);
                    Disc(s, q + P(0, .5f, 0), .09f, 1.0f, 0x26302e);
                    Ball(s, q + P(0, 1.03f, 0), Vector3.one * .13f, 0x26302e);
                }
                foreach (float y in new[] { .92f, .60f, .28f }) Line(s, a + P(0, y, 0), b + P(0, y, 0), y > .9f ? .055f : .035f, 0x26302e);
                Blocker(s, (a + b) / 2 + P(0, .9f, 0), P(Mathf.Max(.2f, Mathf.Abs(b.x - a.x)), 2.2f, Mathf.Max(.2f, Mathf.Abs(b.z - a.z))));
            }
            Rail(W(YaliEast + .1f, .16f, Bank - .1f), W(Park - .1f, .16f, Bank - .1f));
            Rail(W(Park - .1f, .16f, Bank - .1f), W(Park - .1f, .16f, Quay - .1f));
            Rail(W(FenerEast, .16f, Quay - .1f), W(Ex + 5.6f, .16f, Quay - .1f));
            // Sahil parkı: çimen, ortasından geçen taş yol, çınarlar ve denize dönük banklar.
            float x0 = YaliEast, mid = (x0 + Park) / 2;
            Area(s, x0, Park, Quay, Bank, .10f, .5f, Lawn2, 3, "Park");
            Area(s, KahveEast - 8.1f, KahveEast, Cz + 5.35f, Quay, .10f, .5f, Lawn2, 3, "Park");
            Area(s, mid - 1.1f, mid + 1.1f, Quay, Bank - .3f, .125f, .1f, Pavers, 1.2f, "Park yolu");
            Area(s, x0 + .4f, Park - .4f, Bank - 2.6f, Bank - .3f, .13f, .1f, Pavers, 1.2f, "Park yolu");
            foreach (var (x, z) in new[] { (x0 + 2.6f, Quay + 1.2f), (Park - 2.8f, Quay + 2.4f), (x0 + 3.0f, Cz + 7.2f) }) Meydan.Linden(s, W(x, .1f, z), r);
            foreach (float x in new[] { mid - 5, mid + 5 }) Meydan.Bench(s, W(x, .13f, Bank - 1.7f), 0);
            foreach (float x in new[] { -9.5f, 3.6f }) Meydan.Bench(s, W(x, Walk, Quay - 1.9f), 0);
            Meydan.Bench(s, W(Ex + 1, Walk, Quay - 1.9f), 0);
            var sign = Group(s, "Park levhası", W(mid + 6.4f, Walk, Quay - .5f));
            foreach (int k in new[] { -1, 1 }) Disc(sign, P(k * .8f, .8f, 0), .08f, 1.6f, 0x5a4632);
            Soft(sign, P(0, 1.35f, 0), P(2.0f, .52f, .07f), .02f, Finish(0x24563a, .4f));
            Sign(sign, "SAHİL PARKI", P(0, 1.35f, -.042f), .24f, new Color(.95f, .92f, .82f), 0);
            Sign(sign, "SAHİL PARKI", P(0, 1.35f, .042f), .24f, new Color(.95f, .92f, .82f), 180);
            Blocker(sign, P(0, .8f, 0), P(1.9f, 1.6f, .12f));
        }

        static Material lawn2;
        internal static Material Lawn2 => lawn2 ? lawn2 : lawn2 = Lit(Tex(256, (x, y) =>
        {
            float k = .70f + .30f * Mathf.PerlinNoise(x * .09f, y * .09f) + .18f * Mathf.PerlinNoise(x * .43f, y * .43f) - .10f;
            return new Color(.22f * k, .38f * k, .17f * k);
        }), .05f);

        // ---------- Boş arsalar ----------

        static void Lots(Transform s, System.Random r)
        {
            foreach (var (side, from, to, title, line) in Plots)
            {
                if (title == null) continue; // yeri dolmuş: benzinlik CityStation, sanayi CityWorks
                float x = Ex + side * 5.9f, mid = (from + to) / 2;
                // Oluklu sac çit: sokak boyunca, direkler arkada.
                for (float z = from; z < to - .1f; z += 2)
                {
                    int tone = r.Next(3) == 0 ? 0x7f9088 : r.Next(2) == 0 ? 0x8a9a94 : 0x94a49c;
                    float len = Mathf.Min(2, to - z);
                    var g = Group(s, "Sac çit", W(x, 0, z + len / 2), side < 0 ? 90 : -90);
                    Block(g, P(0, 1.1f, 0), P(len - .02f, 2.1f, .03f), Finish(tone, .35f, .3f), tone);
                    for (float k = -len / 2 + .12f; k < len / 2; k += .24f) Box(g, P(k, 1.1f, .022f), P(.05f, 2.1f, .02f), Darker(tone, .86f));
                    Box(g, P(-len / 2, 1.15f, -.05f), P(.07f, 2.3f, .07f), 0x5a5e60);
                }
                Blocker(s, W(x, 1.3f, mid), P(.2f, 2.8f, to - from));
                // Yeni yerin levhası çitin üstünden görünür.
                var b = Group(s, "Arsa levhası", W(x + side * .5f, 0, mid), side < 0 ? 90 : -90);
                foreach (int k in new[] { -1, 1 }) Block(b, P(k * 2.6f, 2.1f, -.1f), P(.14f, 4.2f, .14f), Finish(0x4a4e52, .4f), 0x4a4e52);
                Soft(b, P(0, 3.35f, 0), P(6.4f, 1.9f, .10f), .03f, Finish(0xf2f0e8, .35f));
                Soft(b, P(0, 3.70f, .03f), P(6.1f, .95f, .08f), .02f, Finish(side < 0 ? 0x1c4a8a : 0xb8322a, .4f));
                Sign(b, title, P(0, 3.70f, .075f), .46f, Color.white, 180);
                Sign(b, line, P(0, 2.82f, .056f), .27f, new Color(.12f, .12f, .14f), 180);
                // Arkada kum, moloz ve birkaç ağaç.
                foreach (float t in new[] { .24f, .7f }) Ball(s, W(x + side * 6, -.4f, Mathf.Lerp(from, to, t)), P(4.6f, 2.6f, 3.8f), t < .5f ? 0xc2a878 : 0x8f8a82);
                Tree(s, W(x + side * 9, 0, mid + 3), r);
            }
        }

        // ---------- Lambalar, ağaçlar, park etmiş arabalar, levhalar ----------

        static void Furniture2(Transform s, Transform lamps, System.Random r)
        {
            // Kuzey güney yolu boyunca: bir doğu, bir batı kaldırımı.
            void Column(float x, float from, float to, float step)
            {
                int i = 0;
                for (float z = from; z < to; z += step, i++) StreetLamp(s, lamps, W(x + (i % 2 == 0 ? 3.95f : -3.95f), Walk, z), i % 2 == 0 ? 180 : 0, false);
            }
            Column(Hx, 27, Cz - 8, 16);
            Column(Ex, Sz + 12, Cz - 6, 18.5f);
            foreach (var (x, z, yaw) in new[] { (KahveEast + 5, Cz + 3.85f, 90f), (-4f, Cz + 3.85f, 90f), (Ex + 3.95f, Cz + 1, 180f), (Hx + 13, Sz + 4.3f, 90f), (RichCity.RichX - 12, Sz - 4.3f, 270f), (Ex - 26.8f, Sz + 4.3f, 90f), (Ex + 3.95f, Sz, 180f), (12.6f, Sz - 4.3f, 270f), (95f, Sz - 4.3f, 270f), (116.5f, Sz - 4.3f, 270f), (-23.2f, Cz + 11.5f, 180f), (-98f, Cz - 3.7f, 270f), (-126f, Cz + 3.7f, 90f) })
                StreetLamp(s, lamps, W(x, Walk, z), yaw, false);
            foreach (float z in new[] { 24f, 48f, 78f }) Tree(s, W(Hx - 4.4f, Walk, z), r);
            foreach (float z in new[] { 36f, 64f }) Tree(s, W(Hx + 4.3f, Walk, z), r);
            // Fener Yolu ağaçlıktır.
            for (float z = Sz + 22; z < Cz - 12; z += 18.5f)
            {
                // Benzinliğin ve sanayinin ağzı açık kalır.
                if (z is not (> RichCity.SweetFrom and < RichCity.StationTo or > RichCity.WorksFrom and < RichCity.WorksTo or > RichCity.SmallFrom and < RichCity.SmallTo or > RichCity.EstateFrom and < RichCity.EstateTo)) Tree(s, W(Ex - 4.4f, Walk, z), r);
                // Doğudaki lambaların arasına düşer; durağın ağzı açık kalır.
                if (z + 13 is not (> RichCity.CabsFrom and < RichCity.CabsTo or > RichCity.GardenFrom and < RichCity.GardenTo or > RichCity.VillaFrom)) Tree(s, W(Ex + 4.4f, Walk, z + 13), r);
            }
            foreach (float x in new[] { 3f, 16f }) Tree(s, W(x, Walk, Sz - 5.0f), r);
            // Köprünün altındaki yamaç.
            foreach (var (x, z) in new[] { (-108f, 88f), (-101f, 78f), (-111f, 66f), (-96f, 84f), (-104f, 56f), (-107f, 111f), (-116f, 113f), (-121f, 86f) }) Tree(s, W(x, 0, z), r);
            int[] paint = { 0x9c3a32, 0xd8d6cc, 0x3b6390, 0xc9b48a, 0x4a6a4a, 0x777777, 0x2f3338, 0x7a4a7a };
            void Parked(float x, float z, float yaw)
            {
                var car = Automobile(s, W(x, 0, z), yaw, paint[r.Next(paint.Length)], r.Next(2) == 0 ? CarStyle.Sedan : CarStyle.Hatch);
                var hit = car.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, .7f, 0);
                hit.size = P(4.3f, 1.4f, 1.8f);
            }
            foreach (float z in new[] { 31f, 57f, 74f }) Parked(Hx + 2.5f, z, 90);
            foreach (float z in new[] { 70f, 52f, 38f, -8f, -34f, -58f, -84f, -112f, -138f }) Parked(Ex + 2.5f, z, 90);
            foreach (float x in new[] { 9f, 17f }) Parked(x, Sz - 2.7f, 180);
            Container(s, W(Hx - 2.8f, 0, 44), 90, r);
            Container(s, W(Ex + 2.8f, 0, -98), -90, r);
            Litter(s, W(Hx - 4.5f, 0, 55), new(1.4f, 70), 26, r, Walk);
            Litter(s, W(Ex + 4.5f, 0, -30), new(1.4f, 230), 60, r, Walk);
            // Levhalar.
            Post(s, Hx - 18.0f + 13.4f, Cz - 5.0f, "BİZİM SOKAK", -1, "SAHİL YOLU", -1);
            Post(s, Ex - 4.6f, Cz - 4.8f, "FENER YOLU", -1, "SAHİL YOLU", -1);
            Post(s, Ex - 4.6f, Sz + 4.9f, "FENER YOLU", 1, "ALTIN CADDE", -1);
            Post(s, Hx + 4.6f, Sz + 4.9f, "BİZİM SOKAK", 1, "ALTIN CADDE", 1);
            Way(s, W(Hx + 4.5f, Walk, 23), 180, ("Fener Burnu", 1), ("Beylerbeyi", -1));
            Way(s, W(Ex + 4.5f, Walk, Sz + 12), 180, ("Fener Burnu", -1), ("Beylerbeyi", -1));
            Way(s, W(Ex - 4.6f, Walk, Cz - 12), 0, ("Risk - Rich", 1), ("Çınaraltı", 1));
        }
    }
}
