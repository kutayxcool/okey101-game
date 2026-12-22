using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Beylerbeyi'nin gizli alt katı (docs/planlar/2-beylerbeyi-gizli-alt-kat.png). WC'den inen merdiven çelik dolaplı
    // geçide (-3 m), lombozlu kapıdan galeriye, kırmızı merdivenden salona (-6 m) çıkar. Salon x∈[3,18], z∈[0,13].
    internal static partial class Beylerbeyi
    {
        internal const float Gate = -3f, Landing = -4.05f, Deep = -6f, Roofed = -.34f, Belt = -3.02f;
        const float Dais = .26f;                // makine platformlarının yüksekliği
        const int IvoryWall = 0xf1e4c6;

        // Alt katın masaları; oyuncu güneyde (yerel -Z) oturur.
        internal static readonly (int game, Vector2 at, int regular)[] CellarTables =
        {
            (RoomRules.Roulette, new(10.5f, 7.85f), 7),
            (RoomRules.Blackjack, new(7.35f, 10.55f), -1),
            (RoomRules.Poker, new(13.75f, 10.2f), 6),
        };

        internal static CellarLife Cellar(Transform root, HouseLayout d, CareerRunner runner, params GameObject[] above)
        {
            var k = Root(root, "Alt kat");
            Transform statik = Root(k, "Statik"), live = Root(k, "Canlı"), crowd = Root(live, "Kalabalık");
            Corridor(statik, live, d);
            Hall(statik);
            Gallery(statik);
            NorthWall(statik, live);
            Bandstand(statik);
            LenderDen(statik);
            for (int side = -1; side <= 1; side += 2) Platform(statik, side);

            var tables = new List<Transform>();
            foreach (var t in CellarTables)
            {
                var g = Group(live, RoomRules.GameNames[t.game] + " masası", P(t.at.x, Deep, t.at.y));
                var body = Root(g, "Gövde");
                CasinoTable.Decor(body, t.game);
                var yaws = TableLayout.Yaws(t.game);
                var shifts = TableLayout.Shifts(t.game);
                for (int i = 0; i < yaws.Length; i++)
                {
                    var turn = Quaternion.Euler(0, yaws[i], 0);
                    SalonChair(g, shifts[i] + turn * new Vector3(0, 0, -1.87f), yaws[i]);
                }
                Blocker(g, P(0, .5f, 0), t.game == RoomRules.Roulette ? P(3.1f, 1, 1.7f) : t.game == RoomRules.Poker ? P(1.9f, 1, 3.1f) : P(2.5f, 1, 2.0f));
                var hit = g.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = P(0, .7f, 0);
                hit.size = t.game == RoomRules.Poker ? P(3.4f, 1.6f, 4.4f) : P(4.4f, 1.6f, 3.6f);
                tables.Add(g);
                StaticBatchingUtility.Combine(body.gameObject);
            }

            var machines = new List<ReelMachine>();
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 4; i++)
                    machines.Add(ReelMachine.Build(live, runner, CareerVenue.Cellar, d, side == 0 ? ReelGame.Lever : ReelGame.Fruit,
                        P(side == 0 ? 3.52f : 17.60f, Deep + Dais, 5.42f + 1.64f * i), side == 0 ? -90 : 90));

            CellarLights(live);
            Reflect(live, P(10.5f, -3.1f, 6.5f), P(15.4f, 6.2f, 13.4f), new(.66f, .40f, .26f), new(.80f, .70f, .52f), new(.40f, .05f, .05f), new(1, .86f, .58f));
            Reflect(live, P(1.9f, -1.9f, 6.5f), P(2.4f, 2.6f, 13), new(.46f, .40f, .30f), new(.5f, .46f, .38f), new(.24f, .21f, .17f), new(1, .92f, .76f));
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(statik);
            StaticBatchingUtility.Combine(statik.gameObject);

            var life = k.gameObject.AddComponent<CellarLife>();
            life.Init(runner, crowd, live.Find("Işıklar"), new[] { statik.gameObject, live.gameObject }, above, machines);
            life.Porthole = live.Find("Lombozlu kapı/Menteşe");
            life.Escape = live.Find("Kaçış kapısı");
            CellarPeople(life, live, crowd, tables, machines);
            life.Music(Root(live, "Orkestra", P(15.3f, Deep + 1.4f, 1.2f)));
            for (int i = 0; i < CellarTables.Length; i++)
            {
                int index = i;
                var t = CellarTables[i];
                runner.Add(new CareerTable
                {
                    Game = t.game, Venue = CareerVenue.Cellar, Spot = tables[i], Regular = t.regular,
                    At = Offset + P(t.at.x, Deep, t.at.y), Yaw = 0,
                    Clear = seated => tables[index].gameObject.SetActive(!seated)
                });
            }
            return life;
        }

        // ---------- Çelik geçit ----------

        static void Corridor(Transform k, Transform live, HouseLayout d)
        {
            const float High = 2.25f, Top = Gate + High;
            var tile = CreamTile;
            var steel = Steel;
            Floor(k, .62f, 3.02f, 0, 5.5f, Gate, .2f, Tint(Marble, 0xa8a298), 1.6f, "Geçit");
            Floor(k, 1.56f, 3.02f, 5.5f, 13, Gate, .2f, Tint(Marble, 0xa8a298), 1.6f, "Geçit");
            Wall(k, false, 1.575f, 5.44f, 13, Gate, Top, .03f, tile, 1.3f, "Karo", (10.95f, 12.35f, Gate, Top));
            Wall(k, true, .03f, .62f, 3.0f, Gate, Top, .06f, tile, 1.3f, "Karo");
            Wall(k, true, 12.95f, 1.56f, 3.0f, Gate, Top, .06f, tile, 1.3f, "Karo");
            Wall(k, true, 5.47f, .62f, 1.6f, Gate, Top, .06f, tile, 1.3f, "Karo");
            Wall(k, false, .65f, 0, 5.5f, Gate, Top, .06f, tile, 1.3f, "Karo");
            Wall(k, false, 2.98f, 0, 13, Gate, Top, .08f, tile, 1.3f, "Karo", (.45f, 1.55f, Gate, Gate + 2.08f));
            Floor(k, .62f, 3.02f, 0, 5.5f, Top + .08f, .08f, Stucco(0xb8ae98), 2, "Tavan");
            Floor(k, 1.56f, 3.02f, 5.5f, 13, Top + .08f, .08f, Stucco(0xb8ae98), 2, "Tavan");
            // Kapı ağzının üst ve yan kenarları.
            foreach (float z in new[] { 10.93f, 12.37f }) Piece(k, P(1.49f, Gate, z - .03f), P(1.6f, Top, z + .03f), steel, 1, false, "Söve");
            // Soğuk hava deposu gibi görünen dört kapaklı çelik dolap.
            Piece(k, P(.68f, Gate, .95f), P(1.36f, Gate + 2.12f, 5.43f), steel, 1.2f, true, "Dolap");
            for (int i = 0; i < 4; i++)
            {
                float z = 1.51f + i * 1.12f;
                Put(k, "Kapak", Rounded(P(.07f, 1.96f, 1.07f), .02f), steel, P(1.39f, Gate + 1.06f, z));
                Put(k, "Kapak kaşı", Rounded(P(.02f, 1.72f, .84f), .008f), steel, P(1.43f, Gate + 1.06f, z));
                foreach (float y in new[] { .38f, 1.74f })
                {
                    Soft(k, P(1.44f, Gate + y, z - .49f), P(.05f, .16f, .11f), .012f, Finish(0xb9bec2, .85f, .5f), "Menteşe");
                    Disc(k, P(1.47f, Gate + y, z - .53f), .034f, .19f, 0x8d9398);
                }
                Soft(k, P(1.455f, Gate + 1.08f, z + .44f), P(.05f, .30f, .06f), .014f, Finish(0xb9bec2, .85f, .5f), "Mandal");
                Soft(k, P(1.50f, Gate + 1.16f, z + .44f), P(.045f, .05f, .05f), .014f, Finish(0x2a2c30, .5f), "Kol");
                Block(k, P(1.442f, Gate + 1.62f, z), P(.006f, .07f, .2f), Finish(0xe8e2d2, .4f), 0xe8e2d2);
                Sign(k, "DEPO " + (i + 1), P(1.447f, Gate + 1.62f, z), .042f, new Color(.2f, .16f, .14f), -90);
            }
            Block(k, P(1.02f, Gate + 2.17f, 3.19f), P(.72f, .1f, 4.5f), Finish(0x3a3c40, .4f), 0x3a3c40);
            // Tavan armatürleri, boru hattı.
            foreach (float z in new[] { 1.6f, 5.9f, 10.2f })
            {
                Block(k, P(2.25f, Top - .035f, z), P(.24f, .07f, 1.0f), Finish(0xcfcabd, .3f), 0xcfcabd);
                Box(k, P(2.25f, Top - .078f, z), P(.17f, .02f, .92f), 0xfff0d2, true);
                Lamp(live, P(2.2f, Top - .3f, z), 1.9f, new Color(1, .88f, .68f), 4.6f);
            }
            foreach (float x in new[] { 2.72f, 2.82f }) Put(k, "Boru", Tube(new[] { P(x, Top - .09f, .08f), P(x, Top - .09f, 12.9f) }, .028f, 8), x < 2.8f ? Brass : Finish(0x9aa0a4, .6f, .3f));
            Wall(k, P(2.9f, Gate + .04f, 7.3f), P(.04f, .1f, 11.2f), 0x4a4038).GetComponent<Collider>().enabled = false;

            // Lombozlu çelik kapı: galeriye, içeri doğru açılır.
            var frame = Group(live, "Lombozlu kapı", P(3.01f, Gate, 1.0f), 90);
            var metal = Finish(0xa9afb3, .82f, .45f);
            foreach (int s in new[] { -1, 1 }) Block(frame, P(s * .56f, 1.05f, 0), P(.06f, 2.12f, .24f), metal, 0xa9afb3);
            Block(frame, P(0, 2.09f, 0), P(1.16f, .06f, .24f), metal, 0xa9afb3);
            Block(frame, P(0, .006f, 0), P(1.08f, .012f, .24f), metal, 0xa9afb3);
            var hinge = Root(frame, "Menteşe", P(-.53f, 0, 0));
            var leaf = Put(hinge, "Kanat", Rounded(P(1.05f, 2.03f, .05f), .012f), steel, P(.53f, 1.04f, 0));
            leaf.gameObject.AddComponent<BoxCollider>();
            foreach (int s in new[] { -1, 1 })
            {
                var hoop = Put(hinge, "Lomboz", Tube(Arc(Vector3.zero, .165f, 0, 330, 23), .021f, 8, true), Finish(0xc9ced2, .9f, .5f), P(.53f, 1.56f, s * .028f));
                hoop.localEulerAngles = P(90, 0, 0);
                Disc(hinge, P(.53f, 1.56f, s * .026f), .32f, .006f, 0xe9b46a, true).localEulerAngles = P(90, 0, 0);
                for (int b = 0; b < 8; b++) Ball(hinge, P(.53f, 1.56f, s * .046f) + Quaternion.Euler(0, 0, b * 45) * P(.165f, 0, 0), Vector3.one * .018f, 0x8d9398);
                Soft(hinge, P(.96f, 1.02f, s * .06f), P(.035f, .34f, .035f), .012f, Finish(0xc9ced2, .9f, .5f), "Kol");
                foreach (int e in new[] { -1, 1 }) Block(hinge, P(.96f, 1.02f + e * .13f, s * .04f), P(.03f, .03f, .05f), metal, 0xa9afb3);
                Block(hinge, P(.53f, .18f, s * .027f), P(.98f, .28f, .004f), Finish(0x8d9398, .7f, .4f), 0x8d9398);
            }
            d.RoomDoors.Add(hinge);
            d.RoomDoorOpenAngles.Add(-88);
        }

        // ---------- Salonun kabuğu ----------

        static void Hall(Transform k)
        {
            Floor(k, 3.0f, 18, 0, 13, Deep, .2f, Carpet, 2, "Halı");
            var ivory = Stucco(IvoryWall);
            var red = Damask;
            void Both(bool alongX, float at, float a, float b, params (float a, float b, float lo, float hi)[] holes)
            {
                Wall(k, alongX, at, a, b, Deep, Belt, .14f, ivory, 2.4f, "Duvar", holes);
                Wall(k, alongX, at, a, b, Belt, Roofed + .1f, .14f, red, 1.6f, "Kumaş duvar", holes);
            }
            Both(true, -.07f, 3, 18, (12.75f, 14.75f, -2.72f, -.92f), (15.35f, 17.35f, -2.72f, -.92f));
            Both(false, 18.07f, 0, 13);
            Both(false, 3.09f, 0, 13, (.45f, 1.55f, Gate, Gate + 2.08f));
            // Yan duvarlarda üst kat öne çıkar, altında makine nişi kalır; sütunlar bunu taşır.
            foreach (var (x0, x1, z0) in new[] { (3.16f, 3.72f, 2.0f), (17.44f, 18.0f, 0f) })
            {
                Piece(k, P(x0, Belt, z0), P(x1, Belt + .1f, 13), Finish(0xefe4cc, .3f), 2, false, "Alt yüz");
                int parts = 4;
                for (int i = 0; i < parts; i++)
                {
                    float a = Mathf.Lerp(z0, 13, (float)i / parts), b = Mathf.Lerp(z0, 13, (i + 1f) / parts);
                    Piece(k, P(x0, Belt + .1f, a), P(x1, Roofed, b), red, 1.6f, true, "Kumaş duvar");
                }
                float face = x0 < 10 ? x1 : x0, dir = x0 < 10 ? 1 : -1;
                // Altın kornişler ve kumaş panolar arasındaki krem-altın çıtalar.
                foreach (var (y, h, dep) in new[] { (Belt + .06f, .16f, .07f), (Belt + .19f, .05f, .04f), (Roofed - .07f, .14f, .08f) })
                    Piece(k, P(Mathf.Min(face, face + dir * dep), y - h / 2, z0), P(Mathf.Max(face, face + dir * dep), y + h / 2, 13), Gold, 1, false, "Korniş");
                foreach (float z in new[] { 2.35f, 4.42f, 7.88f, 11.36f, 12.72f })
                {
                    Put(k, "Çıta", Rounded(P(.05f, Roofed - Belt - .34f, .30f), .012f), Finish(0xe6d3a6, .4f, .1f), P(face + dir * .012f, (Roofed + Belt) / 2 + .06f, z));
                    foreach (float o in new[] { -.08f, 0, .08f }) Block(k, P(face + dir * .042f, (Roofed + Belt) / 2 + .06f, z + o), P(.012f, Roofed - Belt - .4f, .022f), Gold, 0xd2a142);
                    if (z > 3 || x0 > 10) Column(k, P(x0 < 10 ? 3.42f : 17.74f, Deep, z), .40f, Belt - Deep);
                }
            }
            // Serbest sütunlar tavana kadar çıkar.
            foreach (float x in new[] { 6.6f, 12.62f }) Column(k, P(x, Deep, 2.75f), .46f, Roofed - Deep);

            // Süpürgelik, bel kornişi: kuzey ve güney.
            foreach (var (z, dir, x0, x1) in new[] { (0f, 1, 11.95f, 18f), (0f, 1, 3.2f, 7.1f), (13f, -1, 3.2f, 9.82f), (13f, -1, 11.18f, 18f) })
                Piece(k, P(x0, Deep, Mathf.Min(z, z + dir * .035f)), P(x1, Deep + .16f, Mathf.Max(z, z + dir * .035f)), Gold, 1, false, "Süpürgelik");
            foreach (var (z, dir, x0) in new[] { (0f, 1, 11.95f), (13f, -1, 3.2f) })
            {
                Piece(k, P(x0, Belt - .06f, Mathf.Min(z, z + dir * .08f)), P(18, Belt + .12f, Mathf.Max(z, z + dir * .08f)), Gold, 1, false, "Korniş");
                Piece(k, P(x0, Belt + .16f, Mathf.Min(z, z + dir * .04f)), P(18, Belt + .20f, Mathf.Max(z, z + dir * .04f)), Gold, 1, false, "Korniş");
            }
            foreach (var (z, dir) in new[] { (0f, 1), (13f, -1) })
                Piece(k, P(3.2f, Roofed - .14f, Mathf.Min(z, z + dir * .1f)), P(18, Roofed, Mathf.Max(z, z + dir * .1f)), Gold, 1, false, "Korniş");

            // Kasetli tavan: krem levhalar, altın çıtalar, avizenin göbeği.
            var cream = Stucco(0xf0e6d0);
            Floor(k, 3, 18, 0, 13, Roofed + .1f, .1f, cream, 2.4f, "Tavan");
            var rib = Finish(0xefe2c4, .35f);
            for (int i = 1; i < 10; i++) Piece(k, P(3 + i * 1.5f - .05f, Roofed - .07f, .1f), P(3 + i * 1.5f + .05f, Roofed, 12.9f), rib, 1, false, "Tavan çıtası");
            for (int j = 1; j < 9; j++) Piece(k, P(3.7f, Roofed - .07f, j * 13 / 9f - .05f), P(17.44f, Roofed - .004f, j * 13 / 9f + .05f), rib, 1, false, "Tavan çıtası");
            Put(k, "Göbek", Turned(new Vector2(0, 0), new Vector2(980, 0), new Vector2(950, -40), new Vector2(760, -52), new Vector2(720, -84), new Vector2(360, -70), new Vector2(320, -104), new Vector2(0, -112)), Finish(0xe6cf98, .4f, .12f), P(10.5f, Roofed - .001f, 7.2f));
            Chandelier(k, P(10.5f, Roofed - .1f, 7.2f), 1.62f, 1.18f);
            // Dört köşede küçük avizeler.
            foreach (var (x, z) in new[] { (6.4f, 4.4f), (14.6f, 4.4f), (6.4f, 11.2f), (14.6f, 11.2f) }) Chandelier(k, P(x, Roofed - .02f, z), .72f, .46f, 9);

            // Yan duvarların alt nişlerinde aplikler ve kapitone panolar.
            foreach (float z in new[] { 3.4f, 12.05f })
            {
                Quilt(k, P(17.99f, Deep + 1.5f, z), -90, .72f, 1.16f);
                if (z > 4) Quilt(k, P(3.17f, Deep + 1.5f, z), 90, .72f, 1.16f);
            }
            foreach (float z in new[] { 6.24f, 9.52f })
            {
                Sconce(k, P(3.17f, Deep + 2.45f, z), 90);
                Sconce(k, P(17.99f, Deep + 2.45f, z), -90);
            }
        }

        // ---------- Galeri ve kırmızı merdiven ----------

        static void Gallery(Transform k)
        {
            var ivory = Stucco(IvoryWall);
            var riser = Tint(Carpet, 0xc8c8c8);
            Floor(k, 3.0f, 7.2f, 0, 1.92f, Gate, .18f, Carpet, 2, "Galeri");
            var side = Group(k, "Yan merdiven", P(7.2f, 0, 0), 90); // yerel +Z doğuya, yerel -X kuzeye bakar
            Stairs(side, -1.92f, 0, 0, Gate, 2, Landing, 7, Carpet, riser);
            Floor(k, 9.2f, 11.92f, 0, 1.92f, Landing, .18f, Carpet, 2, "Sahanlık");
            Stairs(k, 9.32f, 11.80f, 1.9f, Landing, 5.2f, Deep, 11, Carpet, riser);
            // Basamak burunlarında altın çıta.
            float run = 3.3f / 11, rise = (Landing - Deep) / 11;
            for (int i = 0; i < 11; i++) Block(k, P(10.56f, Landing - rise * (i + 1) + rise * 0 - .014f, 1.9f + run * i + run + .012f), P(2.46f, .02f, .012f), Gold, 0xd2a142);

            // Merdivenin yanları ve sahanlığın altı kapalıdır.
            Transform Upright(Vector2[] zy, float x, float w, Material m)
            {
                var t = Put(k, "Yan", Prism(zy, w), m, P(x, 0, 0));
                t.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                t.gameObject.AddComponent<MeshCollider>();
                return t;
            }
            foreach (float x in new[] { 9.2f, 11.8f })
            {
                Upright(new Vector2[] { new(1.9f, Deep), new(5.26f, Deep), new(5.26f, Deep + .12f), new(1.9f, Landing + .12f) }, x, .12f, ivory);
                Upright(new Vector2[] { new(1.86f, Landing - .04f), new(5.28f, Deep + .02f), new(5.28f, Deep + .16f), new(1.86f, Landing + .10f) }, x - .012f, .144f, Gold);
            }
            Wall(k, false, 11.86f, 0, 1.92f, Deep, Landing, .12f, ivory, 2.4f, "Sahanlık altı");
            Wall(k, true, 1.86f, 7.2f, 9.2f, Deep, Landing - .1f, .12f, ivory, 2.4f, "Merdiven altı");
            Wall(k, false, 7.2f, 0, 1.86f, Deep, Gate - .1f, .12f, ivory, 2.4f, "Merdiven altı");
            var under = Put(k, "Yan", Prism(new Vector2[] { new(7.2f, Landing - .12f), new(9.2f, Landing - .12f), new(9.2f, Landing), new(7.2f, Gate) }, .12f), ivory, P(0, 0, 1.945f));
            var trim = Put(k, "Yan", Prism(new Vector2[] { new(7.2f, Gate - .15f), new(9.2f, Landing - .15f), new(9.2f, Landing - .01f), new(7.2f, Gate - .01f) }, .13f), Gold, P(0, 0, 1.955f));
            under.localRotation = trim.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back); // çizim düzlemi x-y, kalınlık -z
            Quilt(k, P(8.2f, Deep + .98f, 1.952f), 0, 1.4f, 1.3f);
            Quilt(k, P(11.925f, Deep + .95f, .96f), 90, 1.2f, 1.2f);
            foreach (int s in new[] { -1, 1 }) Block(k, P(s < 0 ? 9.185f : 11.935f, Deep + .62f, 2.85f), P(.012f, .7f, 1.1f), Finish(0x7c1018, .42f), 0x7c1018);
            // Galeri alnı: altın korniş, altında dilimli kadife etek.
            Piece(k, P(3.16f, Gate - .24f, 1.90f), P(7.26f, Gate + .02f, 1.98f), Gold, 1, false, "Alın");
            Put(k, "Etek", Drape(4.0f, .42f, 22, .018f, true), Finish(0x9a121c, .25f), P(5.2f, Gate - .22f, 1.95f));
            foreach (float x in new[] { 3.36f, 7.12f }) Column(k, P(x, Deep, 1.72f), .28f, Gate - .18f - Deep);

            Balustrade(k, P(3.22f, Gate, 1.87f), P(7.2f, Gate, 1.87f));
            Balustrade(k, P(7.2f, Gate, 1.87f), P(9.2f, Landing, 1.87f));
            Balustrade(k, P(9.26f, Landing, 1.95f), P(9.26f, Deep + .12f, 5.2f));
            Balustrade(k, P(11.86f, Landing, 1.95f), P(11.86f, Deep + .12f, 5.2f));
            Balustrade(k, P(11.86f, Landing, .1f), P(11.86f, Landing, 1.95f));
            // Galerinin arka duvarı.
            foreach (float x in new[] { 4.9f, 8.9f }) Quilt(k, P(x, Gate + 1.32f - (x > 7 ? .55f : 0), .005f), 0, 1.6f, 1.05f, 0x8f1a22);
            foreach (float x in new[] { 3.75f, 6.2f, 10.3f }) Sconce(k, P(x, (x > 7 ? Landing : Gate) + 1.62f, .005f), 0);
        }

        // ---------- Kuzey duvarı: kaçış kapısı, çiçekler, fiyonklu localar ----------

        static void NorthWall(Transform k, Transform live)
        {
            var ivory = Stucco(IvoryWall);
            (float a, float b, float lo, float hi)[] holes = { (9.9f, 11.1f, Deep, Deep + 2.16f), (4.4f, 6.6f, -2.72f, -.86f), (9.4f, 11.6f, -2.72f, -.86f), (14.4f, 16.6f, -2.72f, -.86f) };
            Wall(k, true, 13.07f, 3, 18, Deep, Belt, .14f, ivory, 2.4f, "Duvar", holes);
            Wall(k, true, 13.07f, 3, 18, Belt, Roofed + .1f, .14f, Damask, 1.6f, "Kumaş duvar", holes);
            foreach (float x in new[] { 9.42f, 11.58f }) Column(k, P(x, Deep, 12.86f), .42f, Belt - .06f - Deep);
            foreach (float x in new[] { 6.7f, 14.35f }) Column(k, P(x, Deep, 12.92f), .42f, Belt - .06f - Deep);
            foreach (float x in new[] { 5.15f, 8.05f, 12.95f, 16.0f }) Quilt(k, P(x, Deep + 1.55f, 12.995f), 180, 1.1f, 1.5f);
            foreach (float x in new[] { 4.2f, 7.32f, 8.8f, 12.2f, 13.7f, 16.95f }) Sconce(k, P(x, Deep + 2.12f, 12.995f), 180);
            // Localar: kırmızı aydınlık girintiler, korkuluk ve dev fiyonk.
            void Lodge(float x, float w, bool south)
            {
                float z = south ? 0 : 13, dir = south ? -1 : 1, lo = -2.72f, hi = south ? -.92f : -.86f;
                float back = z + dir * .62f, zlo = Mathf.Min(z + dir * .1f, back), zhi = Mathf.Max(z + dir * .1f, back);
                var inside = Damask;
                Piece(k, P(x - w / 2, lo, Mathf.Min(back, back + dir * .06f)), P(x + w / 2, hi, Mathf.Max(back, back + dir * .06f)), inside, 1.2f, false, "Loca arkası");
                foreach (int s in new[] { -1, 1 }) Piece(k, P(x + s * w / 2 - .03f, lo, zlo), P(x + s * w / 2 + .03f, hi, zhi), inside, 1.2f, false, "Loca yanı");
                Piece(k, P(x - w / 2, lo - .04f, zlo), P(x + w / 2, lo, zhi), Carpet, 1.2f, false, "Loca tabanı");
                Piece(k, P(x - w / 2, hi, zlo), P(x + w / 2, hi + .04f, zhi), Finish(0x5a0c12, .3f), 1, false, "Loca tavanı");
                float front = z - dir * .025f;
                foreach (int s in new[] { -1, 1 }) Block(k, P(x + s * (w / 2 + .04f), (lo + hi) / 2, front), P(.1f, hi - lo + .2f, .06f), Gold, 0xd2a142);
                foreach (var (y, h) in new[] { (hi + .05f, .1f), (lo - .05f, .12f) }) Block(k, P(x, y, front), P(w + .18f, h, .06f), Gold, 0xd2a142);
                float yaw = south ? 0 : 180;
                Sconce(k, P(x, hi - .55f, back - dir * .01f), yaw, true);
                Put(k, "Loca perdesi", Drape(w, .30f, 12, .02f, true), Finish(0xa5141e, .3f), P(x, hi, z - dir * .01f));
                Bow(k, P(x, lo + .52f, z - dir * .06f), yaw, .62f);
                Balustrade(k, P(x - w / 2 + .05f, lo - .32f, z + dir * .05f), P(x + w / 2 - .05f, lo - .32f, z + dir * .05f), false);
            }
            foreach (float x in new[] { 5.5f, 10.5f, 15.5f }) Lodge(x, 2.2f, false);
            Lodge(13.75f, 2.0f, true);
            Lodge(16.35f, 2.0f, true);
            foreach (float x in new[] { 8.72f, 12.28f })
            {
                Put(k, "Sepet", Turned(new Vector2(0, 380), new Vector2(205, 380), new Vector2(225, 400), new Vector2(222, 370), new Vector2(165, 0), new Vector2(0, 0)), Finish(0xc7a468, .3f), P(x, Deep, 12.3f));
                Flowers(k, P(x, Deep + .10f, 12.3f), .36f);
                Blocker(k, P(x, Deep + .5f, 12.3f), P(.5f, 1, .5f));
            }

            // Kayıkhaneye açılan çelik kaçış kapısı.
            var door = Group(live, "Kaçış kapısı", P(10.5f, Deep, 13.02f), 180);
            var metal = Finish(0x5d6468, .6f, .3f);
            foreach (int s in new[] { -1, 1 }) Block(door, P(s * .57f, 1.08f, 0), P(.08f, 2.18f, .16f), metal, 0x5d6468);
            Block(door, P(0, 2.13f, 0), P(1.22f, .08f, .16f), metal, 0x5d6468);
            var leaf = Put(door, "Kanat", Rounded(P(1.06f, 2.06f, .06f), .012f), Tint(Steel, 0x8f9aa0), P(0, 1.05f, 0));
            leaf.gameObject.AddComponent<BoxCollider>();
            Soft(door, P(0, 1.02f, .06f), P(.86f, .05f, .05f), .018f, Finish(0xc23a2e, .5f), "Panik kolu");
            foreach (int s in new[] { -1, 1 }) Soft(door, P(s * .43f, 1.02f, .045f), P(.06f, .13f, .05f), .014f, metal, "Yatak");
            Block(door, P(0, 1.62f, .034f), P(.52f, .17f, .006f), Finish(0xefe8d6, .3f), 0xefe8d6);
            Sign(door, "KAYIKHANE", P(0, 1.645f, .04f), .062f, new Color(.62f, .1f, .08f), 180);
            Sign(door, "personel harici girilmez", P(0, 1.578f, .04f), .032f, new Color(.2f, .16f, .14f), 180);
            Box(door, P(0, 2.32f, .02f), P(.42f, .15f, .07f), 0x0f5a34);
            Sign(door, "ÇIKIŞ", P(0, 2.32f, .06f), .085f, new Color(.72f, 1, .82f), 180);
        }

        // ---------- Makine platformu ----------

        // Yarım elips platform; eteği pilili kadife, kenarı altın. side -1 batı, +1 doğu.
        static void Platform(Transform k, int side)
        {
            float x0 = side < 0 ? 3.14f : 18f, dir = -side;
            const float Zc = 7.9f, Rz = 3.62f, Rx = 2.75f;
            var arc = new List<Vector3>();
            var fine = new List<Vector3>();
            for (int i = 0; i <= 40; i++) arc.Add(Point(i * 180f / 40));
            Vector3 Point(float a) => P(x0 + dir * Rx * Mathf.Sin(a * Mathf.Deg2Rad), Deep, Zc - Rz * Mathf.Cos(a * Mathf.Deg2Rad));
            Vector3 Normal(float a) => P(dir * Mathf.Sin(a * Mathf.Deg2Rad) / Rx, 0, -Mathf.Cos(a * Mathf.Deg2Rad) / Rz).normalized;
            var outline = new List<Vector2>();
            foreach (var q in arc) outline.Add(new(q.x, q.z));
            if (side > 0) outline.Reverse();
            var top = Put(k, "Platform", Prism(outline, Dais, 2), Carpet, P(0, Deep, 0));
            top.gameObject.AddComponent<MeshCollider>();
            for (int i = 0; i <= 720; i++)
            {
                float a = i * .25f;
                fine.Add(Point(a) + Normal(a) * (.012f + .014f * Mathf.Sin(i * .9f)) + Vector3.up * (Dais / 2 - .008f));
            }
            Put(k, "Etek", Ribbon(fine, Vector3.up * (Dais - .03f)), Finish(0xa8121c, .28f));
            Put(k, "Kenar", Tube(arc.ConvertAll(q => q + Vector3.up * (Dais - .004f)), .019f, 8), Gold);
            // Basamağa takılmadan çıkılsın: kenarı saran görünmez eğim.
            for (int i = 0; i < 12; i++)
            {
                float a = (i + .5f) * 15;
                Vector3 n = Normal(a), edge = Point(a) + Vector3.up * Dais;
                var slope = Root(k, "Eğim", edge + n * .26f + Vector3.down * Dais / 2);
                slope.localRotation = Quaternion.LookRotation(n * .52f + Vector3.down * Dais);
                var box = slope.gameObject.AddComponent<BoxCollider>();
                box.size = P(Vector3.Distance(Point(a - 7.5f), Point(a + 7.5f)) + .2f, .04f, .60f);
                box.center = P(0, -.02f, 0);
            }
        }

        // ---------- Orkestra ----------

        static void Bandstand(Transform k)
        {
            Piece(k, P(13.0f, Deep, .02f), P(17.6f, Deep + .3f, 2.1f), Tint(Carpet, 0xb0b0b0), 2, true, "Sahne");
            Piece(k, P(12.98f, Deep + .27f, 2.06f), P(17.62f, Deep + .32f, 2.13f), Gold, 1, false, "Sahne kenarı");
            Piece(k, P(12.96f, Deep + .27f, .02f), P(13.03f, Deep + .32f, 2.13f), Gold, 1, false, "Sahne kenarı");
            Put(k, "Sahne eteği", Drape(4.6f, .26f, 46, .012f, false), Finish(0x8a0f18, .25f), P(15.3f, Deep + .28f, 2.115f));
            Put(k, "Sahne perdesi", Drape(4.3f, 2.44f, 24, .05f, false), Finish(0x7a0d15, .22f), P(15.35f, Deep + 2.86f, .12f));
            Put(k, "Perde başı", Drape(4.4f, .42f, 11, .05f, true), Finish(0xb21722, .3f), P(15.35f, Deep + 2.9f, .2f));
            Disc(k, P(15.35f, Deep + 2.9f, .14f), .05f, 4.5f, 0xd2a142).localEulerAngles = P(0, 0, 90);
            // Dik piyano ve taburesi.
            var piano = Group(k, "Piyano", P(17.05f, Deep + .3f, .78f), -90);
            var lacquer = Finish(0x120c0b, .92f);
            Soft(piano, P(0, .62f, -.16f), P(1.36f, 1.24f, .32f), .016f, lacquer, "Kasa");
            Soft(piano, P(0, .70f, .12f), P(1.36f, .07f, .34f), .014f, lacquer, "Klavye tablası");
            Soft(piano, P(0, 1.255f, -.15f), P(1.42f, .035f, .38f), .012f, lacquer, "Kapak");
            foreach (int s in new[] { -1, 1 }) Soft(piano, P(s * .62f, .34f, .2f), P(.07f, .68f, .07f), .02f, lacquer, "Ayak");
            Block(piano, P(0, .742f, .16f), P(1.22f, .016f, .15f), Finish(0xf4efe2, .8f), 0xf4efe2);
            for (int i = 0; i < 35; i++)
            {
                Block(piano, P(-.6f + i * .0353f, .7505f, .16f), P(.0015f, .002f, .15f), Paint(0x55504a), 0x55504a);
                if (i % 7 is 0 or 1 or 3 or 4 or 5) Block(piano, P(-.582f + i * .0353f, .757f, .125f), P(.019f, .016f, .085f), Paint(0x0a0a0a), 0x0a0a0a);
            }
            Block(piano, P(0, 1.02f, .012f), P(.5f, .26f, .008f), Finish(0xf0e8d4, .1f), 0xf0e8d4).localEulerAngles = P(-8, 0, 0);
            Disc(k, P(16.30f, Deep + .3f + .2f, .78f), .34f, .4f, 0x1d1210);
            Soft(k, P(16.30f, Deep + .3f + .43f, .78f), P(.38f, .07f, .38f), .03f, Finish(0x7c1018, .4f), "Tabure");
            foreach (float x in new[] { 13.7f, 14.75f })
            {
                Disc(k, P(x, Deep + .31f, 1.75f), .26f, .02f, 0x1a1a1a);
                Disc(k, P(x, Deep + .92f, 1.75f), .02f, 1.22f, 0x2a2a2a);
                Block(k, P(x, Deep + 1.32f, 1.72f), P(.44f, .30f, .012f), lacquer, 0x120c0b).localEulerAngles = P(-62 + 40, 0, 0);
            }
            Blocker(k, P(17.05f, Deep + 1, .78f), P(.75f, 1.4f, 1.4f));
        }

        // ---------- Tefecinin köşesi ----------

        static void LenderDen(Transform k)
        {
            var wood = Finish(0x3a1d10, .5f);
            // Koyu lambri ve raflar.
            for (int i = 0; i < 6; i++) Put(k, "Lambri", Rounded(P(.60f, 1.9f, .03f), .012f), wood, P(3.55f + i * .64f, Deep + 1.05f, .02f));
            Piece(k, P(3.2f, Deep + 2.0f, .0f), P(7.1f, Deep + 2.06f, .07f), Gold, 1, false, "Lambri başı");
            // Masa: deri tablalı, altın köşeli.
            Soft(k, P(4.95f, Deep + .37f, 1.12f), P(1.62f, .72f, .62f), .02f, wood, "Masa");
            Soft(k, P(4.95f, Deep + .755f, 1.12f), P(1.78f, .05f, .78f), .016f, wood, "Masa tablası");
            Block(k, P(4.95f, Deep + .782f, 1.12f), P(1.34f, .006f, .5f), Finish(0x174a34, .35f), 0x174a34);
            foreach (int s in new[] { -1, 0, 1 }) Quilt(k, P(4.95f + s * .52f, Deep + .38f, 1.432f), 0, .34f, .34f, 0x5a0c12);
            // Üstündekiler: defter, para desteleri, küllük, yeşil lamba, hesap makinesi.
            Block(k, P(4.85f, Deep + .80f, 1.05f), P(.36f, .03f, .26f), Finish(0x5a1418, .4f), 0x5a1418).localEulerAngles = P(0, 6, 0);
            Block(k, P(4.85f, Deep + .817f, 1.05f), P(.33f, .008f, .24f), Paint(0xf1ead6), 0xf1ead6).localEulerAngles = P(0, 6, 0);
            for (int i = 0; i < 7; i++)
            {
                var wad = Group(k, "Deste", P(5.32f + i % 3 * .11f, Deep + .80f + i / 3 * .026f, 1.0f + i % 2 * .03f), i * 23 % 17 - 8);
                Block(wad, P(0, 0, 0), P(.085f, .025f, .17f), Finish(0x7f9b72, .15f), 0x7f9b72);
                Block(wad, P(0, .001f, 0), P(.087f, .026f, .03f), Paint(0xe8e0c6), 0xe8e0c6);
            }
            Disc(k, P(4.45f, Deep + .797f, 1.2f), .15f, .025f, 0x9fb0b8);
            Put(k, "Puro", Tube(new[] { P(4.42f, Deep + .82f, 1.2f), P(4.52f, Deep + .835f, 1.27f) }, .008f, 8), Finish(0x5a3018, .2f));
            Disc(k, P(4.22f, Deep + .80f, 1.0f), .13f, .02f, 0xb98d45);
            Disc(k, P(4.22f, Deep + .93f, 1.0f), .016f, .26f, 0xb98d45);
            Soft(k, P(4.22f, Deep + 1.08f, 1.03f), P(.27f, .07f, .12f), .034f, Finish(0x137044, .85f), "Abajur");
            Block(k, P(4.22f, Deep + 1.045f, 1.03f), P(.2f, .008f, .07f), Paint(0xfff0c0, true), 0xfff0c0);
            // Çelik kasa.
            var safe = Group(k, "Kasa", P(6.5f, Deep, .48f), 0);
            Soft(safe, P(0, .62f, 0), P(.78f, 1.2f, .7f), .03f, Finish(0x23302a, .55f, .2f), "Gövde");
            Soft(safe, P(0, .62f, .345f), P(.64f, 1.04f, .05f), .014f, Finish(0x2c3b34, .6f, .2f), "Kapak");
            var dial = Disc(safe, P(-.08f, .72f, .385f), .15f, .03f, 0xc9ced2);
            dial.localEulerAngles = P(90, 0, 0);
            Put(safe, "Çark", Tube(Arc(Vector3.zero, .085f, 0, 330, 15), .01f, 6, true), Brass, P(.14f, .62f, .40f)).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 3; i++) Block(safe, P(.14f, .62f, .40f), P(.016f, .19f, .014f), Brass, 0xb98d45).localEulerAngles = P(0, 0, i * 60);
            foreach (float y in new[] { .3f, .95f }) Disc(safe, P(-.33f, y, .36f), .035f, .14f, 0x8d9398);
            Blocker(k, P(4.95f, Deep + .5f, 1.12f), P(1.78f, 1, .78f));
            Blocker(k, P(6.5f, Deep + .6f, .48f), P(.8f, 1.2f, .75f));
            Pendant(k, P(4.95f, Gate - .18f, 1.0f), .55f, 0x174a34);
        }

        // ---------- Işıklar ----------

        static void CellarLights(Transform live)
        {
            var g = Root(live, "Işıklar");
            Color crystal = new(1, .86f, .62f), candle = new(1, .72f, .42f), neon = new(.62f, .80f, 1), rose = new(1, .32f, .24f);
            Lamp(g, P(10.5f, -2.75f, 7.2f), 17, crystal, 15).name = "Avize";
            foreach (var (x, z) in new[] { (6.4f, 4.4f), (14.6f, 4.4f), (6.4f, 11.2f), (14.6f, 11.2f) }) Lamp(g, P(x, -1.75f, z), 6.4f, crystal, 9).name = "Küçük avize";
            foreach (float z in new[] { 6.24f, 9.52f })
            {
                Lamp(g, P(3.75f, Deep + 2.45f, z), 1.5f, candle, 4);
                Lamp(g, P(17.4f, Deep + 2.45f, z), 1.5f, candle, 4);
            }
            foreach (float z in new[] { 6.2f, 9.6f })
            {
                Lamp(g, P(4.5f, Deep + 1.7f, z), .8f, neon, 2.8f);
                Lamp(g, P(16.6f, Deep + 1.7f, z), .8f, neon, 2.8f);
            }
            Lamp(g, P(5.0f, Gate + 1.7f, .85f), 3.0f, crystal, 5);
            Lamp(g, P(10.4f, Landing + 1.9f, .9f), 3.2f, crystal, 5.4f);
            foreach (float x in new[] { 5.5f, 10.5f, 15.5f }) Lamp(g, P(x, -1.5f, 13.1f), 1.5f, rose, 2.6f);
            foreach (float x in new[] { 13.75f, 16.35f }) Lamp(g, P(x, -1.5f, -.1f), 1.5f, rose, 2.6f);
            foreach (float x in new[] { 7.4f, 13.6f }) Lamp(g, P(x, Deep + 2.2f, 12.1f), 2.6f, candle, 5);
            Lamp(g, P(15.3f, Deep + 2.5f, 2.2f), 4.2f, crystal, 5.5f);
            Lamp(g, P(4.95f, Deep + 2.1f, 1.3f), 2.6f, new Color(1, .80f, .52f), 4.2f);
        }

        // ---------- İnsanlar ----------

        static void CellarPeople(CellarLife life, Transform live, Transform crowd, List<Transform> tables, List<ReelMachine> machines)
        {
            const int Hat = 0;
            int Look(int outfit, int hair = Hat) => Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair);
            Bystander Person(Transform p, string name, Vector3 at, float yaw, int style, int outfit, int hands, int hair = 0)
            {
                var who = Stand(p, name, at, yaw, style, outfit, hands);
                if (who && hair > 0) { who.Figure.Dress(Look(outfit, hair)); SalonDress.Gown(who, Cosmetics.OutfitColor(outfit)); }
                if (who && name == "Koruma") SalonDress.Shades(who);
                return who;
            }
            // Korumalar: geçitte iki, merdiven başında iki.
            life.DoorGuard = Person(live, "Koruma", P(2.52f, Gate, 3.9f), -14, 6, Cosmetics.BlackSuit, 1);
            Person(live, "Koruma", P(1.98f, Gate, .52f), 55, 6, Cosmetics.BlackSuit, 1);
            Person(crowd, "Koruma", P(8.62f, Deep, 4.35f), 14, 6, Cosmetics.BlackSuit, 1);
            Person(crowd, "Koruma", P(12.5f, Deep, 4.35f), -14, 6, Cosmetics.BlackSuit, 1);
            // Krupiyeler ve masadakiler.
            Transform At(int table) => tables[table];
            Person(At(0), "Krupiye", TableLayout.RouletteDealer, 180, 6, 4, 2);
            Person(At(1), "Krupiye", P(0, 0, TableLayout.HalfMoonChord + .3f), 180, 4, 4, 2);
            var suzan = CareerRegulars.All[7];
            var kenan = CareerRegulars.All[6];
            Gambler.Seat(At(0), 3, suzan.Style, Cosmetics.Of(suzan), 1);
            Gambler.Seat(At(0), 1, 5, Look(3), 2);
            Gambler.Seat(At(0), 4, 2, Look(5, 4), 3);
            Gambler.Seat(At(1), 1, 1, Look(1), 4);
            Gambler.Seat(At(1), 3, 2, Look(2, 4), 5);
            Gambler.Seat(At(2), 3, kenan.Style, Cosmetics.Of(kenan), 6);
            Gambler.Seat(At(2), 1, 7, Look(3), 7);
            Gambler.Seat(At(2), 5, 4, Look(1), 8);
            // Makinelerin başındakiler: bu makineler doludur.
            foreach (var (i, style, look) in new[] { (1, 2, Look(4, 2)), (3, 5, Look(2)), (6, 1, Look(5)) }) machines[i].Occupy(style, look, crowd);
            // Ayaktakiler ikişer ikişer sohbet eder.
            foreach (var (x, z, yaw, style, outfit, hair) in new[]
            {
                (5.75f, 3.75f, 60f, 6, 1, 0), (6.5f, 4.15f, 240f, 2, 4, 5), (15.35f, 3.35f, 120f, 1, 3, 0), (16.05f, 2.95f, 300f, 2, 2, 3),
                (15.9f, 12.1f, 200f, 4, 0, 0), (15.2f, 11.9f, 120f, 2, 4, 1)
            }) Person(crowd, "Misafir", P(x, Deep, z), yaw, style, outfit, 1, hair);
            // Orkestra.
            Musician.Add(Person(crowd, "Kemancı", P(13.7f, Deep + .3f, 1.05f), 12, 2, Cosmetics.WhiteJacket, 0, 1), Musician.Kind.Violin);
            Musician.Add(Person(crowd, "Klarnetçi", P(14.75f, Deep + .3f, 1.0f), 4, 5, Cosmetics.WhiteJacket, 0), Musician.Kind.Clarinet);
            Musician.Add(Person(crowd, "Kontrbasçı", P(15.75f, Deep + .3f, 1.35f), -8, 1, Cosmetics.WhiteJacket, 0), Musician.Kind.Bass);
            Pianist.Seat(crowd, P(16.30f, Deep + .3f, .78f), 90, 6, Look(Cosmetics.WhiteJacket));
            // Tefeci.
            var lender = Person(live, "Tefeci Sabri", P(4.95f, Deep, .5f), 0, 4, Cosmetics.BlackSuit, 2);
            life.Lender = lender;
            if (!lender) return;
            var talk = lender.gameObject.AddComponent<HouseInteractable>();
            talk.DynamicPrompt = () => CareerMode.State.Loan > 0 ? $"Tefeci Sabri: borcun {Interface.Cash(CareerMode.State.Loan)}" : "Tefeci Sabri ile konuş";
            talk.Use = life.Lend;
        }
    }
}
