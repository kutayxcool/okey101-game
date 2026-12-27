using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // RichCity'nin bağlantı sokakları. Bu dosyada Bizim Sokak'ı Çınaraltı Meydanı'nın caddesine bağlayan iç halka vardır;
    // sahile, Fener Burnu'na ve Risk - Rich'e giden dış halka CityOuter.cs'dedir.
    // Mahallenin uzayında kurulur (StreetBuilder.Offset; yol yüzeyi y=0). Yolların orta çizgisi RichCity'dedir.
    internal static partial class CityRoads
    {
        const float Walk = .12f, Y0 = .061f;
        // Yolların orta çizgileri, mahallenin uzayında.
        static readonly float East = RichCity.Home - StreetBuilder.Offset.x, West = RichCity.West - StreetBuilder.Offset.x;
        const float North = RichCity.North, South = RichCity.South;
        static readonly int[] skins = { 0xd7c7b0, 0xc9b8a3, 0xbfc4c9, 0xd9b1a3, 0xcfb79a, 0xd4c1a8, 0xb9b7b0, 0xd7b46f, 0xd9c2a7, 0xb8c0a8, 0xc8a890 };

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static Transform Build(Transform home, CareerRunner runner)
        {
            Materials();
            var root = Root(home, "RichCity", StreetBuilder.Offset);
            var s = Root(root, "Statik");
            var lamps = Root(root, "Sokak ışıkları");
            var r = new System.Random(1453);

            Floor(s);
            Rows(s, r);
            Furniture(s, lamps, r);
            Plates(s);
            Outer(s, lamps, r);
            CityYard.Build(root, s, lamps, runner);
            CityStation.Build(root, s, lamps, runner);
            CityWorks.Build(root, s, lamps, runner);
            CityHospital.Build(root, s, lamps, runner);
            CityGallery.Build(root, s, lamps, runner);
            CityHarbour.Build(root, s, lamps, runner);
            CityTaxi.Build(root, s, lamps, runner);
            CityEstate.Build(root, s, lamps, runner);
            CityHomes.Build(root, s, lamps, runner);
            CityBazaar.Build(root, s, lamps, runner);
            CityDepots.Build(root, s, lamps, runner);
            CraftPlaces.Build(root, s, lamps, runner);
            CityHill.Build(root, s, lamps, runner);
            CityQuay.Build(root, s, lamps, runner);
            Behind(s);
            foreach (var lamp in lamps.GetComponentsInChildren<Light>()) lamp.Only(lamp.cullingMask & ~(1 << Apartman.Inside));

            StreetBuilder.SetLayer(s, StreetBuilder.Outside);
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(s);
            Weld(s, 26);
            CityRides.Begin(root, runner);
            CityTraffic.Begin(root);
            CityRadio.Begin(root);
            CityJobs.Begin(root, runner);
            CityPolice.Begin(root, runner);
            CityRace.Begin(root, runner);
            CityStones.Begin(root, runner);
            CityBottles.Begin(root, runner);
            CityPets.Begin(root, runner);
            CityBuyers.Begin(root, runner);
            CitySellers.Begin(root, runner);
            CityCrowd.Begin(root);
            CityBins.Build(root);
            CityWatch.Begin(root, runner);
            CityPearl.Begin(root, runner);
            CityFight.Begin(root, runner);
            CityCoach.Begin(root, runner);
            CityBikers.Begin(root, runner);
            CityWeather.Begin(root, runner);
            return root;
        }

        // ---------- Zemin ----------

        static void Floor(Transform s)
        {
            void Field(float x0, float x1, float z0, float z1, float top, float h, Material m, float tile, string name)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 16)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 16));
                float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                        Slab(s, P(x0 + dx * (i + .5f), top - h / 2, z0 + dz * (j + .5f)), P(dx, h, dz), m, tile, true, name);
            }
            // Toprak: mahallenin ve meydanın kendi zeminine bitişik, yolun biraz altında.
            // Meydanın altı boş kalır: kahvehanenin gizli katı oradadır.
            Field(-160, -120.51f, -260, -111.01f, -.08f, .1f, Dirt, 4, "Toprak");
            Field(-24.49f, 60, -260, -111.01f, -.08f, .1f, Dirt, 4, "Toprak");
            Field(-120.5f, -24.5f, -160, -111.01f, -.08f, .1f, Dirt, 4, "Toprak");
            Field(-160, -57.01f, -111, 40, -.08f, .1f, Dirt, 4, "Toprak");
            // Yollar.
            Field(East - 3.5f, East + 3.5f, South + 3.5f, -82, 0, .06f, Asphalt, 5, "Yol");
            Field(West - 3.5f, West + 3.5f, South + 3.5f, North - 3, 0, .06f, Asphalt, 5, "Yol");
            Field(West - 3.5f, -50, North - 3, North + 3, 0, .06f, Asphalt, 5, "Yol");
            Field(West - 3.5f, -120.5f, South - 3.5f, South + 3.5f, 0, .06f, Asphalt, 5, "Yol");
            Field(-24.5f, East + 3.5f, South - 3.5f, South + 3.5f, 0, .06f, Asphalt, 5, "Yol");
            // Kaldırımlar.
            void Side(float x0, float x1, float z0, float z1) => Field(x0, x1, z0, z1, Walk, Walk, Pavers, 1.2f, "Kaldırım");
            Side(East - 5.5f, East - 3.5f, South + 6.8f, -82);
            Side(East + 3.5f, East + 5.44f, South + 5.5f, -82);
            Side(-24.5f, East - 3.5f, South + 3.5f, South + 6.8f);
            Side(West + 3.5f, -120.5f, South + 3.5f, South + 6.8f);
            Side(-24.5f, East + 3.5f, South - 5.7f, South - 3.5f);
            Side(West - 3.5f, -120.5f, South - 5.7f, South - 3.5f);
            Side(West + 3.5f, West + 5.5f, South + 6.8f, North - 5);
            Side(West - 5.5f, West - 3.5f, South - 5.7f, North + 5);
            Side(West - 3.5f, -50, North + 3, North + 5);
            Side(West + 3.5f, -50, North - 5, North - 3);
            // Bordürler.
            void Kerb(float x0, float x1, float z0, float z1) => Box(s, P((x0 + x1) / 2, Y0, (z0 + z1) / 2), P(Mathf.Max(.16f, x1 - x0), .122f, Mathf.Max(.16f, z1 - z0)), 0x9a968e);
            Kerb(East - 3.48f, East - 3.48f, South + 3.5f, -82);
            Kerb(East + 3.48f, East + 3.48f, South + 3.5f, -82);
            Kerb(West - 3.48f, West - 3.48f, South - 3.5f, North + 3);
            Kerb(West + 3.48f, West + 3.48f, South + 3.5f, North - 3);
            foreach (float side in new[] { -3.48f, 3.48f })
            {
                Kerb(-24.5f, side > 0 ? East - 3.56f : East + 3.5f, South + side, South + side);
                Kerb(side > 0 ? West + 3.56f : West - 3.4f, -120.5f, South + side, South + side);
            }
            Kerb(West - 3.4f, -50, North + 2.98f, North + 2.98f);
            Kerb(West + 3.56f, -50, North - 2.98f, North - 2.98f);
            // Orta çizgiler.
            void Dash(float x, float z, bool along) => Box(s, P(x, .004f, z), along ? P(.12f, .006f, 2.6f) : P(2.6f, .006f, .12f), 0xd9d3b8);
            for (float z = -86; z > South + 12; z -= 6) Dash(East, z, true);
            for (float z = North - 12; z > South + 12; z -= 6) Dash(West, z, true);
            for (float x = -54; x > West + 11; x -= 6) Dash(x, North, false);
            // Yaya geçitleri: kavşakların ağzında.
            void Zebra(float x, float z, bool across)
            {
                for (int i = 0; i < 7; i++) Box(s, across ? P(x + (i - 3) * .95f, .005f, z) : P(x, .005f, z + (i - 3) * .95f), across ? P(.5f, .006f, 2.6f) : P(2.6f, .006f, .5f), 0xe2ddcc);
            }
            Zebra(East, South + 6, true);
            Zebra(West, South + 6, true);
            Zebra(West, North - 5.4f, true);
            Zebra(-26.6f, South, false);
            // Rögarlar, yamalar ve su birikintileri.
            foreach (var (x, z) in new[] { (East - .6f, -96f), (East + .8f, -131f), (West + .5f, -70f), (West - .7f, -122f), (-74f, North + .6f), (-104f, North - .5f) })
            {
                Disc(s, P(x, .006f, z), .72f, .012f, 0x2a2b2c);
                Disc(s, P(x, .009f, z), .6f, .01f, 0x3a3b3c);
            }
            foreach (var (x, z, w) in new[] { (East + 2.2f, -104f, 1.4f), (West - 2.1f, -88f, 1.6f), (-88f, North - 1.8f, 1.3f) })
            {
                Box(s, P(x, .003f, z), P(w * 1.3f, .006f, w), 0x1c1d1f).localEulerAngles = P(0, 17, 0);
                Box(s, P(x, .007f, z), P(w, .004f, w * .7f), 0x111214).GetComponent<Renderer>().sharedMaterial = Puddle;
            }
        }

        // ---------- Evler ----------

        static int last = -1;
        static int Skin(System.Random r)
        {
            int c;
            do c = r.Next(skins.Length); while (c == last);
            return skins[last = c];
        }

        static void Rows(Transform s, System.Random r)
        {
            // Bir cephe çizgisi: (sabit eksen, yön, başlangıç, bitiş, ev sayısı). Yön 90: +x'e, -90: -x'e, 0: +z'ye, 180: -z'ye bakar.
            void Row(float line, float yaw, float from, float to, int n, float depth = 10, int most = 5)
            {
                float step = (to - from) / n;
                for (int i = 0; i < n; i++)
                {
                    float mid = from + step * (i + .5f);
                    int floors = Mathf.Min(most, 2 + r.Next(4));
                    bool shop = r.Next(3) == 0;
                    Building(s, "Ev", yaw is 90 or -90 ? P(line, 0, mid) : P(mid, 0, line), yaw, Mathf.Abs(step), depth, floors, Skin(r), r, shop ? Ground.Shop : Ground.Door);
                }
            }
            float e = East, w = West;
            // Bizim Sokak'ın güneyi: batı sırasında Veysel Usta'nın arsası (CityYard) boş bırakılır.
            // Eski Yokuş'un iki ağzı (z -105…-101) açık kalır; doğudakinin yanı duvarlı bir bahçedir.
            Row(e - 5.5f, 90, -82, -101, 2);
            Wall3(s, e - 5.8f, e - 5.8f, CityYard.North, -105.1f, r);
            Gatelet(s, P(e - 5.5f, Walk, -107.6f), 90, 0x8a4a2c);
            Tree(s, P(e - 9.5f, 0, -107.6f), r);
            Row(e - 5.5f, 90, CityYard.South, South + 15.5f, 2);
            Row(e + 5.4f, -90, -82, RichCity.PassTo, 1);         // arası Kervan Geçidi
            Row(e + 5.4f, -90, RichCity.PassFrom, South + 19, 4);
            // Bahçe Sokağı.
            Row(w + 5.5f, -90, North - 15, -101, 3);
            Row(w + 5.5f, -90, -105, South + 15.5f, 4);
            Row(w - 5.5f, 90, South - 5.7f, North + 5, 9);
            // Çiçek Sokağı: tepeden Boğaz görünsün diye alçaktır.
            Row(North + 5, 180, w - 5.5f, -50, 6, most: 3);
            Row(North - 5, 0, w + 15.5f, -45, 5, most: 3);
            // Caddenin güney kaldırımı.
            Row(South - 5.7f, 0, -36.5f, e + 3.5f, 2, 9);
            Row(South - 5.7f, 0, w - 5.5f, -108.6f, 2, 9);
            // Köşe binaları: iki sokağa da pencereleri var.
            Corner(s, r, -28.3f, e - 5.5f, South + 6.5f, South + 15.5f, 4, 0xd9c2a7, east: true, south: true);
            Corner(s, r, w + 5.5f, -118.5f, South + 6.5f, South + 15.5f, 4, 0xbfc4c9, west: true, south: true);
            Corner(s, r, e + 5.4f, e + 15.4f, South + 5.5f, South + 19, 3, 0xd7b46f, west: true, south: true);
            Corner(s, r, w + 5.5f, w + 15.5f, North - 15, North - 5, 3, 0xd9b1a3, west: true, north: true);
        }

        // Gövde tektir; bakan yüzlere ince birer cephe giydirilir.
        static void Corner(Transform s, System.Random r, float x0, float x1, float z0, float z1, int floors, int color, bool north = false, bool south = false, bool east = false, bool west = false)
        {
            const float T = .3f;
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0;
            float top = floors * FloorH + .5f;
            Slab(s, P(cx, top / 2 - .02f, cz), P(w - T * 1.2f, top - .04f, d - T * 1.2f), Plaster(color), 3.2f, true, "Köşe gövdesi");
            void Face(Vector3 at, float yaw, float wide, Ground g) => Building(s, "Köşe", at, yaw, wide, T, floors, color, r, g);
            if (west) Face(P(x0, 0, cz), -90, d, Ground.Door);
            if (east) Face(P(x1, 0, cz), 90, d, Ground.Door);
            if (south) Face(P(cx, 0, z0), 180, w - .02f, Ground.Shop);
            if (north) Face(P(cx, 0, z1), 0, w - .02f, Ground.Shop);
        }

        // ---------- Lambalar, ağaçlar, park etmiş arabalar ----------

        static void Furniture(Transform s, Transform lamps, System.Random r)
        {
            float e = East, w = West;
            for (int i = 0; i < 5; i++) StreetLamp(s, lamps, i % 2 == 0 ? P(e + 3.95f, Walk, -88 - i * 17) : P(e - 3.95f, Walk, i == 1 ? -109.5f : -88 - i * 17), i % 2 == 0 ? 180 : 0, false);
            for (int i = 0; i < 7; i++) StreetLamp(s, lamps, i % 2 == 0 ? P(w + 3.95f, Walk, -62 - i * 15.5f) : P(w - 3.95f, Walk, -62 - i * 15.5f), i % 2 == 0 ? 180 : 0, false);
            for (int i = 0; i < 5; i++) StreetLamp(s, lamps, i % 2 == 0 ? P(-58 - i * 17, Walk, North + 3.45f) : P(-58 - i * 17, Walk, North - 3.45f), i % 2 == 0 ? 90 : 270, false);
            StreetLamp(s, lamps, P(w - 3.95f, Walk, North + 1), 0, false);
            StreetLamp(s, lamps, P(w - 3.95f, Walk, South + 1), 0, false);
            StreetLamp(s, lamps, P(e + 3.0f, Walk, South - 4), 270, false);
            foreach (float z in new[] { -100f, -138f, -149f }) Tree(s, P(e + 4.3f, Walk, z), r);
            foreach (float z in new[] { -90f, -98f, -133f, -145f }) Tree(s, P(e - 4.3f, Walk, z), r);
            // Bahçe Sokağı ağaçlıktır.
            for (float z = -58; z > South + 14; z -= 11) Tree(s, P(w - 4.4f, Walk, z), r);
            for (float z = -66; z > South + 14; z -= 15.5f) Tree(s, P(w + 4.4f, Walk, z), r);
            foreach (float x in new[] { -66f, -82f, -100f, -116f }) Tree(s, P(x, Walk, North + 4), r);
            int[] paint = { 0x9c3a32, 0xd8d6cc, 0x3b6390, 0xc9b48a, 0x4a6a4a, 0x777777, 0x2f3338, 0x7a4a7a };
            CarStyle Style() => r.Next(2) == 0 ? CarStyle.Sedan : CarStyle.Hatch;
            void Parked(float x, float z, float yaw)
            {
                var car = Automobile(s, P(x, 0, z), yaw, paint[r.Next(paint.Length)], Style());
                var hit = car.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, .7f, 0);
                hit.size = P(4.3f, 1.4f, 1.8f);
            }
            foreach (float z in new[] { -101f, -111f, -124f, -143f }) Parked(e + 2.5f, z, 90);
            foreach (float z in new[] { -64f, -76f, -83f, -101f, -114f, -127f, -146f }) Parked(w - 2.5f, z, -90);
            foreach (float x in new[] { -61f, -74f, -95f, -108f }) Parked(x, North + 2.0f, 180);
            Container(s, P(w - 2.8f, 0, -93), 90, r);
            Container(s, P(-86, 0, North + 2.4f), 180, r);
            // Çöpler yalnız kaldırım diplerinde.
            Litter(s, P(e - 4.5f, 0, -118), new(1.4f, 70), 40, r, Walk);
            Litter(s, P(w + 4.5f, 0, -106), new(1.4f, 90), 40, r, Walk);
            Litter(s, P(-88, 0, North - 4), new(70, 1.4f), 40, r, Walk);
        }

        // ---------- Sokak levhaları ----------

        // Köşe direği: üst üste iki emaye levha, her biri kendi sokağına koşut ve iki yüzünden de okunur.
        static void Post(Transform s, float x, float z, string north, int up, string across, int side)
        {
            var g = Group(s, "Sokak levhası", W(x, Walk, z));
            Disc(g, P(0, 1.5f, 0), .07f, 3.0f, 0x4a5058);
            Disc(g, P(0, .06f, 0), .16f, .12f, 0x3a3e44);
            Ball(g, P(0, 3.03f, 0), P(.10f, .10f, .10f), 0x4a5058);
            Blocker(g, P(0, 1, 0), P(.1f, 2, .1f));
            void Plate(float yaw, float y, string name)
            {
                float w = .42f + name.Length * .085f;
                var p = Group(g, "Levha", P(0, y, 0), yaw);
                var mid = P(w / 2 + .05f, 0, 0);
                Soft(p, mid, P(w, .30f, .028f), .01f, Finish(0xf2f2ec, .5f));
                Soft(p, mid, P(w - .05f, .25f, .040f), .01f, Finish(0x1c4a8a, .5f));
                Sign(p, name, mid + P(0, 0, .022f), .15f, Color.white, 180);
                Sign(p, name, mid - P(0, 0, .022f), .15f, Color.white);
            }
            Plate(up > 0 ? -90 : 90, 2.78f, north);
            Plate(side > 0 ? 0 : 180, 2.44f, across);
        }

        // Yön levhası: iki direk üstünde yeşil oklar; dir 1 sağı, -1 solu gösterir.
        static void Way(Transform s, Vector3 at, float yaw, params (string text, int dir)[] rows)
        {
            var g = Group(s, "Yön levhası", at, yaw);
            foreach (int k in new[] { -1, 1 }) Disc(g, P(k * .7f, 1.45f, 0), .06f, 2.9f, 0x8a8e92);
            Blocker(g, P(0, 1, 0), P(1.5f, 2, .12f));
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 2.72f - i * .42f;
                Soft(g, P(0, y, .04f), P(1.9f, .38f, .04f), .015f, Finish(0xf2f2ec, .45f));
                Soft(g, P(0, y, .052f), P(1.84f, .33f, .035f), .012f, Finish(0x1f6a3a, .45f));
                Sign(g, rows[i].dir > 0 ? rows[i].text + "  ›" : "‹  " + rows[i].text, P(0, y, .073f), .15f, Color.white, 180);
            }
        }

        static void Plates(Transform s)
        {
            const float w = RichCity.West;
            Post(s, Hx - 4.6f, South + 4.8f, "BİZİM SOKAK", 1, "ÇINARALTI CADDESİ", -1);
            Post(s, w + 4.6f, South + 4.8f, "BAHÇE SOKAĞI", 1, "ÇINARALTI CADDESİ", 1);
            Post(s, w + 4.6f, North - 4.2f, "BAHÇE SOKAĞI", -1, "ÇİÇEK SOKAĞI", 1);
            Way(s, W(Hx - 4.6f, Walk, -84.6f), 0, ("Çınaraltı Meydanı", 1), ("Veysel Usta", 1));
            Way(s, W(Hx + 4.5f, Walk, South + 8.2f), 0, ("Çınaraltı Meydanı", 1), ("Risk - Rich", -1));
        }

        // ---------- Kapalı yol ----------

        // Sonraki semtlere açılacak bir uç: kırmızı beyaz bariyerler ve levha. Levha yaw yönünden okunur.
        static void RoadWorks(Transform s, Transform lamps, Vector3 at, float yaw, string title, string line)
        {
            var k = Group(s, "Kapalı yol", at, yaw);
            for (int i = 0; i < 4; i++)
            {
                var g = Group(k, "Bariyer", P(-2.7f + i * 1.8f, 0, 0));
                foreach (int e in new[] { -1, 1 })
                {
                    Line(g, P(e * .7f, 0, -.22f), P(e * .7f, 1.0f, 0), .05f, 0x6a6e72);
                    Line(g, P(e * .7f, 0, .22f), P(e * .7f, 1.0f, 0), .05f, 0x6a6e72);
                }
                foreach (float y in new[] { .55f, .92f })
                    for (int j = 0; j < 6; j++) Block(g, P(-.71f + j * .285f, y, .03f), P(.285f, .2f, .035f), Finish(j % 2 == 0 ? 0xd03020 : 0xf2f2ec, .4f), 0);
                Ball(g, P(.6f, 1.12f, 0), P(.13f, .15f, .13f), 0xffa020);
                Ball(lamps, lamps.InverseTransformPoint(g.TransformPoint(P(.6f, 1.12f, 0))), P(.15f, .17f, .15f), 0xffa52c, true);
            }
            Blocker(k, P(0, 1.5f, 0), P(11.4f, 3, .3f));
            var sign = Group(k, "Yol çalışması", P(0, 0, -.9f));
            foreach (int e in new[] { -1, 1 }) Disc(sign, P(e * 1.1f, 1.2f, 0), .07f, 2.4f, 0x6a6e72);
            Soft(sign, P(0, 2.0f, .03f), P(2.7f, 1.0f, .05f), .02f, Finish(0xf2b81c, .4f));
            Sign(sign, title, P(0, 2.2f, .062f), .26f, new Color(.08f, .07f, .05f), 180);
            Sign(sign, line, P(0, 1.8f, .062f), .13f, new Color(.08f, .07f, .05f), 180);
        }
    }
}
