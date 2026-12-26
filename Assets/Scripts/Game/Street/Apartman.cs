using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Evimizin apartmanı: daire en üst (3.) katta, altında üç kat ve sokağa inen merdiven boşluğu var.
    // Koordinatlar evin yerel uzayıdır (daire zemini y=0). Merdiven dairenin batısında, cephenin arkasındadır:
    // sahanlık z[.25,1.75], ara sahanlık z[-3.19,-1.99]; doğu kolu ara sahanlığa çıkar, batı kolu üst kata varır.
    internal static class Apartman
    {
        internal const int Below = 3;
        internal const float Pitch = 2.82f, Ground = -Below * Pitch, StreetY = Ground - .14f;
        internal const float Front = -8.5f, South = -3.19f, North = 1.75f;
        internal const int Inside = 9; // merdiven boşluğunun ışık katmanı
        internal const int DoorLayer = 10;
        const float End = 14.13f; // arka odanın dış yüzü
        const float In = -8.35f, Wall = -6.09f, Mid = -1.99f, Edge = .25f, Half = Pitch / 2;
        const float Rise = Pitch / 18, Tread = .28f;
        const float RailX = -7.22f, East = -7.17f, West = -7.27f;
        const int Skin = 0xb8936e, Cream = 0xcbbf9c, Oil = 0x5c7078;
        static Material mosaic;

        internal static float Level(int k) => Ground + k * Pitch;

        internal static void Build(Transform statik, Transform world, HouseLayout d, System.Random r)
        {
            if (!mosaic)
                mosaic = Lit(Tex(256, (x, y) =>
                {
                    // Mozaik (dökme karo): gri zemin içinde irili ufaklı koyu ve açık taş kırıkları.
                    float n = Mathf.PerlinNoise(x * .23f, y * .23f), m = Mathf.PerlinNoise(x * .31f + 40, y * .31f + 9);
                    float g = .50f + .07f * Mathf.PerlinNoise(x * .02f, y * .02f);
                    var c = new Color(g, g * .97f, g * .91f);
                    if (n > .70f) c *= .55f; else if (m > .71f) c = new Color(.72f, .67f, .58f); else if (n < .24f) c = new Color(.46f, .30f, .24f);
                    return c;
                }), .32f);
            var home = Root(statik, "Apartmanımız", -StreetBuilder.Offset);
            var shell = Root(home, "Dış");
            var inside = Root(home, "İç");
            var live = Root(world, "Apartman canlı", -StreetBuilder.Offset);
            Shell(shell, inside, d);
            Facade(shell, live, r);
            for (int k = 0; k < Below; k++) Flight(inside, k);
            Landings(inside);
            Paint(inside, r);
            Doors(inside, live, r);
            Entrance(shell, inside, live, d);
            Junk(inside, live);
            Lamps(live);
            // Dairenin lambaları duvarın arkasındaki merdivene sızmasın (lambaların gölgesi yok);
            // daire kapısı ise iki yüzünden de aydınlansın: içeriden koridorun, dışarıdan sahanlığın lambası.
            var root = d.CeilingRoot.parent;
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                if (!light.transform.IsChildOf(world)) light.Only(light.cullingMask & ~(1 << Inside));
            StreetBuilder.SetLayer(root.Find("Dış kapı"), DoorLayer);
            Roof(d.CeilingRoot);

            d.Shots.Add(("merdiven_ust", new(-8.05f, 1.65f, 1.5f), new(20, 128, 0)));
            d.Shots.Add(("merdiven_asagi", new(-7.81f, Level(2) + 1.62f, 1.1f), new(34, 176, 0)));
            d.Shots.Add(("merdiven_ara", new(-8.05f, Level(1) + Half + 1.6f, -2.95f), new(16, 38, 0)));
            d.Shots.Add(("merdiven_zemin", new(-6.4f, Ground + 1.6f, 1.45f), new(8, 236, 0)));
            d.Shots.Add(("apartman_onu", new(-16.2f, StreetY + 1.75f, -5.4f), new(-19, 62, 0)));
            d.Shots.Add(("salon_manzara", new(-3.35f, 1.62f, -3.75f), new(13, 196, 0)));
            d.Shots.Add(("mutfak_manzara", new(3.95f, 1.62f, -3.75f), new(10, 160, 0)));
            d.Shots.Add(("yatak_manzara", new(-3.1f, 1.62f, 3.75f), new(9, 352, 0)));
        }

        internal static void Layers(Transform statik)
        {
            StreetBuilder.SetLayer(statik.Find("Apartmanımız/İç"), Inside);
        }

        // Merdiven boşluğu (kök uzayında): içerideki ortam ışığı burada da geçerlidir.
        internal static bool Contains(Vector3 p) => p.x > Front && p.x <= -6 && p.z > South && p.z < North && p.y < Pitch;

        // ---------- Kaba yapı ----------

        static void Shell(Transform s, Transform inside, HouseLayout d)
        {
            var skin = Plaster(Skin);
            var cream = Plaster(Cream);
            void Out(Vector3 min, Vector3 max, bool solid = true) => Piece(s, min, max, skin, 3.2f, solid, "Dış sıva");
            // Alt katların gövdesi ve merdivenin iki yanındaki dolu bölümler.
            Out(new(-6.06f, StreetY, -4.6f), new(End, -.12f, 4.6f));
            Out(new(Front, StreetY, -4.6f), new(-6.06f, Pitch, South));
            Out(new(Front, StreetY, North), new(-6.06f, Pitch, 4.6f));
            // Merdivenin cephe duvarı: dışı sıva, içi boya; giriş kapısı ve sahanlık pencereleri açık.
            void Face(float z0, float z1, float y0, float y1)
            {
                Out(new(Front, y0, z0), new(-8.42f, y1, z1));
                for (float y = y0; y < y1 - .01f; y += Pitch)
                    Piece(inside, new(-8.42f, y, z0), new(In, Mathf.Min(y1, y + Pitch), z1), cream, 3.2f, true, "İç duvar");
            }
            Face(South, .4f, StreetY, Pitch);
            Face(1.4f, North, StreetY, Pitch);
            Face(.4f, 1.4f, StreetY, Ground);
            Face(.4f, 1.4f, Ground + 2.15f, Level(1) + 1);
            for (int k = 1; k <= Below; k++) Face(.4f, 1.4f, Level(k) + 2.1f, k < Below ? Level(k + 1) + 1 : Pitch);

            // Dairenin sokağa bakmayan üç dış yüzü (pencere boşluklarıyla).
            // Arka odanın camları dışarıdan aydınlık görünür (BackRoomKit'in pencere yerleri).
            Out(new(End - .03f, -.12f, -4.6f), new(End, Pitch, 4.6f), false);
            foreach (var (side, wins) in new[] { (-1, new[] { (-3.6f, 2f), (3.7f, 1.4f), (8.18f, 1.6f), (11.78f, 1.6f) }), (1, new[] { (-3.4f, 1.6f), (3.1f, 1.4f), (8.58f, 1.6f) }) })
            {
                float a = side < 0 ? -4.6f : 4.57f, b = a + .03f, x = -6.06f;
                foreach (var (c, w) in wins)
                {
                    Out(new(x, -.12f, a), new(c - w / 2, Pitch, b), false);
                    Out(new(c - w / 2, -.12f, a), new(c + w / 2, .9f, b), false);
                    Out(new(c - w / 2, 2.2f, a), new(c + w / 2, Pitch, b), false);
                    Box(s, new(c, .86f, side * 4.675f), new(w + .14f, .06f, .2f), 0xbab3a3);
                    x = c + w / 2;
                }
                Out(new(x, -.12f, a), new(End, Pitch, b), false);
            }

            // İç duvarlar: doğu (daireler), güney ve kuzey yüzleri.
            void In3(Vector3 min, Vector3 max) => Piece(inside, min, max, cream, 3.2f, true, "İç duvar");
            // Kat kat ayrı parçalar: ileri işlemede bir nesneye en çok sekiz ışık vurur, tek parça duvar karanlık kalırdı.
            for (int k = 0; k <= Below; k++)
            {
                float y = Level(k);
                if (k < Below) In3(new(Wall, y, South), new(-6.06f, y + Pitch, North));
                In3(new(In, y, South), new(Wall, y + Pitch, South + .02f));
                In3(new(In, y, North - .02f), new(Wall, y + Pitch, North));
            }
            In3(new(Wall, 0, South), new(-6.06f, Pitch, .4f));
            In3(new(Wall, 0, 1.4f), new(-6.06f, Pitch, North));
            In3(new(Wall, 2.1f, .4f), new(-6.06f, Pitch, 1.4f));
        }

        static void Facade(Transform s, Transform live, System.Random r)
        {
            float Next() => (float)r.NextDouble();
            var f = Group(s, "Cephe", new(Front, 0, 0), -90); // yerel x = dünya z, yerel +Z sokağa
            for (int k = 1; k <= Below; k++) Box(f, new(0, Level(k) - .02f, .04f), new(9.24f, .16f, .1f), Darker(Skin, .86f));
            for (int k = 0; k <= Below; k++)
                foreach (float x in new[] { -3.55f, -1.35f, 3.1f })
                {
                    Window(f, new(x, Level(k) + 1.55f, 0), r, k == 0);
                    if (k is 1 or 2 && x > 0) Balcony(f, new(x, Level(k) - .02f, 0), 2.1f, r);
                    else if (k > 0 && Next() < .3f) Box(f, new(x + 1.02f, Level(k) + 2.25f, .2f), new(.72f, .48f, .3f), 0xd9d6cc);
                }
            // Rutubet ve dökülen sıva: merdiven pencerelerinin sütununa taşmaz.
            for (int i = 0; i < 12; i++)
            {
                float w = .4f + Next() * .9f, lo = i % 3 == 0 ? 1.55f : -4.55f, hi = i % 3 == 0 ? 4.55f : .25f;
                Box(f, new(lo + w / 2 + Next() * (hi - lo - w), StreetY + .9f + Next() * 10, .005f + i * .001f), new(w, w * (.4f + Next()), .01f),
                    Darker(Skin, Next() < .6f ? .76f : 1.12f));
            }
            Box(f, new(-2.12f, StreetY + .3f, .03f), new(4.96f, .6f, .07f), 0x6e5a46);
            Box(f, new(3.02f, StreetY + .3f, .03f), new(3.16f, .6f, .07f), 0x6e5a46);
            // Giriş saçağı ve bina numarası.
            Box(f, new(.9f, Ground + 2.5f, .45f), new(1.7f, .08f, .9f), 0x8e8a84);
            Box(f, new(1.8f, Ground + 1.75f, .015f), new(.24f, .24f, .03f), 0x2a5aa8);
            Sign(live, "7", new(Front - .035f, Ground + 1.75f, 1.8f), .15f, Color.white, 90);
            // Yağmur borusu ve sarkan kablo.
            Disc(f, new(-4.45f, StreetY + 5.6f, .07f), .09f, 11.2f, 0x77736a);
            Line(f, new(1.62f, Ground + 2.6f, .03f), new(1.7f, 2.7f, .03f), .012f, Iron);
            // Sahanlık pencereleri: demir doğrama, biri çatlak, biri yarısı kartonla kapalı.
            for (int k = 1; k <= Below; k++)
            {
                var w = Group(f, "Sahanlık penceresi", new(.9f, Level(k) + 1.55f, -.07f));
                foreach (int i in new[] { -1, 1 })
                {
                    Box(w, new(i * .475f, 0, 0), new(.05f, 1.1f, .06f), 0x8d918c);
                    Box(w, new(0, i * .525f, 0), new(.9f, .05f, .06f), 0x8d918c);
                }
                Box(w, Vector3.zero, new(.035f, 1.0f, .05f), 0x8d918c);
                Box(w, new(0, .18f, 0), new(.9f, .03f, .045f), 0x8d918c);
                if (Bootstrap.Current.glass) Block(w, Vector3.zero, new(.9f, 1, .008f), Bootstrap.Current.glass, 0x293246);
                if (k == 1) Box(w, new(.235f, -.17f, .012f), new(.43f, .66f, .012f), 0x9a7a50);
                if (k == 2) for (int j = 0; j < 5; j++)
                    Line(w, new(-.24f, -.2f, .008f), new(-.24f + .2f * Mathf.Sin(5 * j), -.2f + .28f * Mathf.Cos(5 * j), .008f), .005f, 0xb8c0c4);
                Box(f, new(.9f, Level(k) + .985f, .06f), new(1.1f, .05f, .2f), 0xbab3a3);
                Blocker(f, new(.9f, Level(k) + 1.55f, -.07f), new(1, 1.1f, .06f));
            }
        }

        // ---------- Merdiven ----------

        static void Flight(Transform p, int k)
        {
            float y = Level(k), m = y + Half;
            for (int i = 1; i <= 8; i++)
            {
                // Doğu kolu güneye doğru ara sahanlığa, batı kolu kuzeye doğru üst kata çıkar.
                foreach (bool up in new[] { false, true })
                {
                    float top = (up ? m : y) + i * Rise, bottom = !up && k == 0 ? Ground : top - Rise - .03f;
                    float front = up ? Mid + (i - 1) * Tread - .015f : Edge - (i - 1) * Tread + .015f;
                    float back = up ? Mid + i * Tread : Edge - i * Tread;
                    float x0 = up ? In : East, x1 = up ? West : Wall;
                    Slab(p, new((x0 + x1) / 2, (top + bottom) / 2, (front + back) / 2), new(x1 - x0, top - bottom, Mathf.Abs(front - back)), mosaic, .9f, false, "Basamak");
                    Box(p, new((x0 + x1) / 2, top + .001f, front + (up ? .03f : -.03f)), new(x1 - x0 - .06f, .004f, .025f), 0x4a4640);
                }
            }
            var under = Plaster(Darker(Cream, .92f));
            if (k > 0) Slant(p, East + .008f, Wall, Edge, y - .2f, Mid, y + 8 * Rise - .2f, .2f, under);
            Slant(p, In, West - .008f, Mid, m - .2f, Edge, m + 8 * Rise - .2f, .2f, under);
            // Yürüyüş yüzeyi: basamak burunlarından geçen görünmez rampa (kapsül basamağa takılmaz).
            Ramp(p, (East + Wall) / 2, Edge + Tread, y, Mid, m);
            Ramp(p, (In + West) / 2, Mid - Tread, m, Edge, y + Pitch);
            Rail(p, RailX + .025f, Edge, y + Rise, Mid, m);
            Rail(p, RailX - .025f, Mid, m + Rise, Edge, y + Pitch);
            Box(p, new(RailX, m + .54f, Mid - .035f), new(.07f, 1.08f, .07f), 0x5a4030);
            Box(p, new(RailX, y + .54f, Edge + .035f), new(.07f, 1.08f, .07f), 0x5a4030);
        }

        static void Ramp(Transform p, float x, float z0, float y0, float z1, float y1)
        {
            Vector3 a = new(x, y0, z0), b = new(x, y1, z1);
            var t = Root(p, "Rampa", (a + b) / 2);
            t.localRotation = Quaternion.LookRotation(b - a);
            t.localPosition -= t.localRotation * Vector3.up * .05f;
            t.gameObject.AddComponent<BoxCollider>().size = new(1.08f, .1f, (b - a).magnitude);
        }

        static void Rail(Transform p, float x, float z0, float y0, float z1, float y1)
        {
            var wood = Shapes.Paint(0x6b4630);
            var iron = Shapes.Paint(0x3f4a48);
            Slant(p, x - .022f, x + .022f, z0, y0 + .86f, z1, y1 + .86f, .05f, wood);
            Slant(p, x - .008f, x + .008f, z0, y0 + .1f, z1, y1 + .1f, .02f, iron);
            for (int i = 0; i < 8; i++)
            {
                float t = (i + .5f) / 8;
                Box(p, new(x, Mathf.Lerp(y0, y1, t) + .43f, Mathf.Lerp(z0, z1, t)), new(.014f, .88f, .014f), 0x3f4a48);
            }
        }

        static void Landings(Transform p)
        {
            Piece(p, new(In, Ground - .1f, South), new(-6.06f, Ground, North), mosaic, .9f, true, "Zemin");
            for (int k = 0; k < Below; k++)
            {
                float m = Level(k) + Half, top = Level(k + 1);
                Piece(p, new(In, m - .15f, South), new(-6.06f, m, Mid), mosaic, .9f, true, "Ara sahanlık");
                Piece(p, new(In, top - .15f, Edge), new(k + 1 == Below ? -6 : -6.06f, top, North), mosaic, .9f, true, "Sahanlık");
            }
            // İki kol arasındaki boşluğa düşülmez.
            Blocker(p, new(RailX, (Ground + 1) / 2, (Edge + Mid) / 2), new(.06f, 1 - Ground, Edge - Mid));
            // En üst katta doğu kolu biter: korkuluk.
            float c = (East + Wall) / 2;
            Box(p, new(c, .93f, Edge + .03f), new(1.12f, .05f, .045f), 0x6b4630);
            Box(p, new(c, .11f, Edge + .03f), new(1.12f, .02f, .016f), 0x3f4a48);
            for (int i = 0; i < 9; i++) Box(p, new(East + .06f + i * .125f, .46f, Edge + .03f), new(.014f, .9f, .014f), 0x3f4a48);
            Box(p, new(RailX, .54f, Edge + .035f), new(.07f, 1.08f, .07f), 0x5a4030);
            Blocker(p, new(c, .5f, Edge + .03f), new(1.14f, 1, .06f));
        }

        // Yağlı boya kuşak (merdivenle birlikte yükselir), dökülmüş boya ve kirli el izleri.
        static void Paint(Transform p, System.Random r)
        {
            const float H = 1.15f, T = .005f;
            var oil = Plaster(Oil);
            void Band(Vector3 min, Vector3 max) => Piece(p, min, max, oil, 3.2f, false, "Yağlı boya");
            for (int k = 0; k <= Below; k++)
            {
                float y = Level(k), m = y + Half;
                if (k < Below)
                {
                    Band(new(Wall - T, y, Edge), new(Wall, y + H, North));
                    Slant(p, Wall - T, Wall, Edge, y, Mid, m, H, oil);
                    Band(new(Wall - T, m, South), new(Wall, m + H, Mid));
                    Slant(p, In, In + T, Mid, m, Edge, y + Pitch, H, oil);
                    Band(new(In, m, South), new(In + T, m + H, Mid));
                    Band(new(In, m, South + .02f), new(Wall, m + H, South + .02f + T));
                }
                else
                {
                    Band(new(Wall - T, y, Edge), new(Wall, y + H, .4f));
                    Band(new(Wall - T, y, 1.4f), new(Wall, y + H, North));
                }
                Band(new(In, y, Edge), new(In + T, y + H, .4f));
                Band(new(In, y, 1.4f), new(In + T, y + H, North));
                if (k > 0) Band(new(In, y, .4f), new(In + T, y + .99f, 1.4f));
                Band(new(In, y, North - .02f - T), new(Wall, y + H, North - .02f));
            }
            float Next() => (float)r.NextDouble();
            for (int i = 0; i < 30; i++)
            {
                // Dökülen boya: iç içe geçmiş küçük parçalardan düzensiz öbekler.
                float h = .25f + Next() * 1.9f, y = Level(i % (Below + 1)) + h, along = South + .35f + Next() * 4.1f, across = In + .3f + Next() * 1.6f;
                int c = h < 1.1f ? 0x7f7d6c : 0xa09475;
                for (int j = 0; j < 7; j++)
                {
                    float w = .045f + Next() * .07f, u = (Next() - .5f) * .08f, v = (Next() - .5f) * .16f, t = .008f + j * .0008f;
                    if (i % 2 == 0) Ball(p, new(Wall - T, y + v, along + u), new(t, w * 1.5f, w), c);
                    else Ball(p, new(across + u, y + v, i % 4 == 1 ? South + .02f + T : North - .02f - T), new(w, w * 1.5f, t), c);
                }
            }
        }

        // ---------- Daire kapıları ----------

        static void Doors(Transform p, Transform live, System.Random r)
        {
            float Next() => (float)r.NextDouble();
            void Flat(Vector3 at, float yaw, int color, string no, bool grille, int mat)
            {
                var g = Group(p, "Daire kapısı", at, yaw); // yerel +Z sahanlığa bakar
                foreach (int i in new[] { -1, 1 }) Box(g, new(i * .53f, 1.05f, .03f), new(.09f, 2.1f, .07f), 0x8b7a5e);
                Box(g, new(0, 2.145f, .03f), new(1.17f, .09f, .075f), 0x8b7a5e);
                Box(g, new(0, 1.05f, .015f), new(.97f, 2.1f, .04f), color);
                foreach (float y in new[] { .58f, 1.5f }) Box(g, new(0, y, .038f), new(.68f, .72f, .012f), Darker(color, .84f));
                Box(g, new(.38f, 1.02f, .06f), new(.12f, .032f, .05f), 0xb89a50);
                Disc(g, new(0, 1.6f, .046f), .028f, .012f, 0xb89a50).localEulerAngles = new(90, 0, 0);
                Box(g, new(0, 1.76f, .047f), new(.16f, .09f, .008f), 0xe6dfc8);
                Box(g, new(0, .012f, .42f), new(.68f, .024f, .4f), mat);
                if (grille)
                    for (int i = -3; i <= 3; i++) Box(g, new(i * .14f, 1.05f, .1f), new(.018f, 2.0f, .018f), 0x33383a);
                if (grille)
                    foreach (float y in new[] { .12f, 1.05f, 1.98f }) Box(g, new(0, y, .1f), new(.92f, .03f, .024f), 0x33383a);
                // Kapı önü ayakkabıları.
                int pairs = 1 + r.Next(2);
                for (int i = 0; i < pairs; i++)
                    foreach (int foot in new[] { -1, 1 })
                    {
                        var shoe = Box(g, new(.5f + i * .02f + foot * .06f, .05f, .2f + i * .34f), new(.09f, .07f, .26f), new[] { 0x2a2522, 0x6a4a30, 0x8a2f2a, 0xc8c4b8 }[r.Next(4)]);
                        shoe.localEulerAngles = new(0, Next() * 24 - 12, 0);
                    }
                Sign(live, no, at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.76f, .054f), .06f, new Color(.15f, .12f, .1f), yaw + 180);
            }
            float wall = North - .02f;
            Flat(new(Wall, Level(0), .9f), -90, 0x6a4a32, "1", true, 0x4a5a3a);
            Flat(new(Wall, Level(1), .9f), -90, 0x7a5a3a, "2", false, 0x7a3b2e);
            Flat(new(-7.3f, Level(1), wall), 180, 0x4f5f55, "3", false, 0x57493a);
            Flat(new(Wall, Level(2), .9f), -90, 0x58402e, "4", false, 0x3a4a6a);
            Flat(new(-7.3f, Level(2), wall), 180, 0x6b3a30, "5", true, 0x6a6048);
            Flat(new(-7.3f, 0, wall), 180, 0x5d4c3a, "7", false, 0x4a4438);
            // Bizim kapının dış kasası, paspası, eşiği.
            foreach (float z in new[] { .37f, 1.43f }) Box(p, new(-6.12f, 1.07f, z), new(.07f, 2.14f, .09f), 0x8b7a5e);
            Box(p, new(-6.12f, 2.18f, .9f), new(.075f, .09f, 1.17f), 0x8b7a5e);
            Box(p, new(-6.52f, .012f, .9f), new(.42f, .024f, .7f), 0x6e5238);
            string[] floors = { "ZEMİN", "1. KAT", "2. KAT", "3. KAT" };
            for (int k = 0; k <= Below; k++)
                Sign(live, floors[k], new(-8.05f, Level(k) + 1.75f, wall - .004f), .11f, new Color(.32f, .12f, .1f));
        }

        // ---------- Sokak kapısı ----------

        static void Entrance(Transform shell, Transform inside, Transform live, HouseLayout d)
        {
            const int Metal = 0x3d4a4c;
            foreach (float z in new[] { .37f, 1.43f }) Box(shell, new(Front - .01f, Ground + 1.07f, z), new(.06f, 2.22f, .1f), 0x7d776a);
            Box(shell, new(Front - .01f, Ground + 2.2f, .9f), new(.065f, .11f, 1.18f), 0x7d776a);
            Box(shell, new(-8.44f, Ground + .006f, .9f), new(.16f, .016f, .98f), 0x9a958c);
            // Demir ve buzlu cam kanat: menteşe kuzeyde, içeri açılır, duvara yaslanır.
            var frame = Group(live, "Apartman kapısı", new(-8.43f, Ground, 1.37f), 90);
            var pivot = Root(frame, "Menteşe");
            d.RoomDoors.Add(pivot);
            d.RoomDoorOpenAngles.Add(-90);
            var leaf = Root(pivot, "Kanat", new(.47f, 0, 0));
            foreach (int i in new[] { -1, 1 }) Solid(leaf, new(i * .435f, 1.07f, 0), new(.07f, 2.1f, .05f), Metal);
            Solid(leaf, new(0, .3f, 0), new(.8f, .56f, .04f), Metal);
            Solid(leaf, new(0, 2.08f, 0), new(.8f, .08f, .05f), Metal);
            Solid(leaf, new(0, 1.12f, 0), new(.8f, .06f, .05f), Metal);
            for (int i = -2; i <= 2; i++) Box(leaf, new(i * .14f, 1.32f, .018f), new(.014f, 1.48f, .014f), Metal);
            if (Bootstrap.Current.glass) Block(leaf, new(0, 1.32f, -.006f), new(.8f, 1.48f, .008f), Bootstrap.Current.glass, 0x6a7a78);
            Blocker(leaf, new(0, 1.32f, 0), new(.8f, 1.48f, .03f));
            foreach (int i in new[] { -1, 1 }) Box(leaf, new(.35f, 1.12f, i * .045f), new(.14f, .03f, .04f), 0xb8a060);
            // Zil paneli (dışarıda).
            Box(shell, new(Front - .02f, Ground + 1.4f, 1.62f), new(.04f, .42f, .16f), 0xb9b4a6);
            for (int i = 0; i < 7; i++) Box(shell, new(Front - .044f, Ground + 1.56f - i * .052f, 1.65f), new(.01f, .026f, .03f), 0x4a4a46);
            // Posta kutuları ve elektrik sayaçları (kuzey duvar).
            float wall = North - .025f;
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3(-7.62f + i % 4 * .27f, Ground + 1.52f - i / 4 * .34f, wall - .06f);
                Box(inside, at, new(.25f, .31f, .12f), i == 5 ? 0x8a3a30 : 0x6e7a72);
                Box(inside, at + new Vector3(0, .07f, -.062f), new(.17f, .022f, .006f), 0x1a1c1c);
                if (i % 3 == 1) Box(inside, at + new Vector3(.01f, .11f, -.09f), new(.13f, .09f, .06f), 0xe4dfcf).localEulerAngles = new(24, 0, 6);
                if (i == 5) Box(inside, at + new Vector3(-.12f, -.02f, -.14f), new(.008f, .27f, .2f), 0x8a3a30).localEulerAngles = new(0, 18, 0);
            }
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-7.5f + i * .3f, Ground + 2.12f, wall - .06f);
                Box(inside, at, new(.22f, .3f, .12f), 0x35383a);
                Box(inside, at + new Vector3(0, .04f, -.062f), new(.15f, .1f, .006f), 0xc9cfc6);
            }
            Line(inside, new(-7.5f, Ground + 2.27f, wall - .02f), new(-7.5f, Ground + 2.7f, wall - .02f), .025f, Iron);
        }

        // ---------- Eşya ve kâğıtlar ----------

        static void Junk(Transform p, Transform live)
        {
            // Zemin katta merdiven altı: bozuk bisiklet, bidonlar, koliler.
            Blocker(p, new((In + West) / 2, Ground + .6f, (South - .75f) / 2), new(1.08f, 1.2f, -.75f - South));
            var bike = Group(p, "Eski bisiklet", new(-8.02f, Ground, -1.35f), 4);
            foreach (float z in new[] { -.5f, .5f })
            {
                var wheel = Disc(bike, new(0, .32f, z), .64f, .044f, 0x1d1d1d);
                wheel.localEulerAngles = new(0, 0, 90);
                var hub = Disc(bike, new(0, .32f, z), .54f, .047f, 0x7d7f7c);
                hub.localEulerAngles = new(0, 0, 90);
            }
            Line(bike, new(0, .32f, -.5f), new(0, .78f, -.18f), .035f, 0x8e2f28);
            Line(bike, new(0, .78f, -.18f), new(0, .8f, .36f), .035f, 0x8e2f28);
            Line(bike, new(0, .36f, 0), new(0, .8f, .36f), .035f, 0x8e2f28);
            Line(bike, new(0, .36f, 0), new(0, .88f, -.2f), .035f, 0x8e2f28);
            Line(bike, new(0, .32f, .5f), new(0, 1, .33f), .03f, 0x8e2f28);
            Box(bike, new(0, .91f, -.21f), new(.13f, .05f, .24f), 0x231d1a);
            Line(bike, new(-.24f, 1.01f, .32f), new(.24f, 1.01f, .32f), .028f, 0x6e6e6a);
            Disc(p, new(-7.55f, Ground + .28f, -1.7f), .36f, .56f, 0x2f5f9a);
            Disc(p, new(-7.55f, Ground + .58f, -1.7f), .3f, .05f, 0xc23b2c);
            Box(p, new(-7.6f, Ground + .19f, -2.4f), new(.5f, .38f, .42f), 0xa07c4e).localEulerAngles = new(0, 14, 0);
            Box(p, new(-7.62f, Ground + .52f, -2.42f), new(.4f, .28f, .34f), 0x94714a).localEulerAngles = new(0, -8, 0);
            Box(p, new(-7.5f, Ground + .06f, -1.05f), new(.3f, .12f, .24f), 0x4a4a48).localEulerAngles = new(0, 32, 0);

            // Ara sahanlıklarda ve kapı önlerinde birikenler.
            Ball(p, new(-6.42f, Level(1) + .2f, 1.5f), new(.4f, .42f, .36f), 0x24272a);
            Ball(p, new(-6.42f, Level(1) + .43f, 1.5f), new(.1f, .12f, .1f), 0x24272a);
            foreach (var (x, k, c) in new[] { (-6.45f, 1, 0x8a4a30), (-8.0f, 2, 0x9a5638) })
            {
                float y = Level(k) + Half;
                Disc(p, new(x, y + .14f, -2.95f), .28f, .28f, c);
                Disc(p, new(x, y + .285f, -2.95f), .24f, .01f, 0x3a2a1c);
                for (int i = 0; i < 6; i++)
                    Line(p, new(x, y + .28f, -2.95f), new(x + .2f * Mathf.Sin(i * 1.05f), y + .62f - i % 3 * .1f, -2.95f + .16f * Mathf.Cos(i * 1.05f)), .014f, i % 2 == 0 ? 0x6b5a34 : 0x55602f);
            }
            var bottle = Disc(p, new(-7.95f, Level(2) + Half + .035f, -2.3f), .065f, .2f, 0x4a2f14);
            bottle.localEulerAngles = new(90, 40, 0);
            for (int i = 0; i < 26; i++)
            {
                // İzmaritler: basamak kenarlarında ve sahanlık köşelerinde.
                int k = i % 3;
                float y = i % 2 == 0 ? Level(k) + Half : Level(k + 1);
                float z = i % 2 == 0 ? -3.05f + i * .037f : .4f + i * .045f;
                Box(p, new(-8.25f + i % 7 * .06f, y + .006f, z), new(.008f, .008f, .03f), 0xd6c39a).localEulerAngles = new(0, i * 47, 0);
            }
            foreach (var (x, y, z, a) in new[] { (-7.4f, 0f, 1.35f, 20f), (-7.0f, Ground, .7f, 65f), (-7.6f, Level(1), .8f, -30f), (-6.9f, Level(1) + Half, -2.5f, 12f) })
                Box(p, new(x, y + .003f, z), new(.2f, .003f, .28f), 0xd8d2c0).localEulerAngles = new(0, a, 0);

            void Notice(Vector3 at, float yaw, string text, float w, float h, float size, Color ink)
            {
                var g = Group(p, "İlan", at, yaw);
                Box(g, Vector3.zero, new(w, h, .006f), 0xe9e3d0);
                Sign(live, text, at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, .007f), size, ink, yaw + 180);
            }
            var red = new Color(.62f, .1f, .08f);
            var black = new Color(.12f, .1f, .1f);
            Notice(new(-6.45f, Ground + 1.5f, North - .03f), 180, "AİDATLAR\nÖDENSİN!", .44f, .3f, .07f, red);
            Notice(new(Wall - .008f, Level(1) + Half + 1.55f, -2.6f), -90, "MERDİVENDE\nSİGARA İÇİLMEZ", .56f, .28f, .055f, black);
            Notice(new(Wall - .008f, Level(2) + Half + 1.55f, -2.6f), -90, "SATILIK\nBUZDOLABI", .4f, .28f, .055f, black);
            Notice(new(In + .008f, Level(0) + Half + 1.55f, -2.6f), 90, "ASANSÖR YOK\nKAT 3'E YÜRÜ", .5f, .3f, .055f, red);
        }

        static void Lamps(Transform live)
        {
            var warm = new Color(1, .80f, .54f);
            for (int k = 0; k <= Below; k++)
            {
                float y = Level(k);
                Light light;
                if (k == 0)
                {
                    // Zemin katta titreyen floresan.
                    Box(live, new(-7.2f, y + 2.63f, 1), new(1.1f, .07f, .16f), Iron);
                    var tube = Box(live, new(-7.2f, y + 2.57f, 1), new(1.0f, .05f, .08f), 0xe8ffe7, true);
                    light = Lamp(live, new(-7.2f, y + 2.35f, 1), 2, new Color(.86f, 1, .9f), 4.6f);
                    light.gameObject.AddComponent<HouseFlicker>().Tube = tube;
                }
                else
                {
                    Disc(live, new(-7.2f, y + 2.61f, 1), .012f, .12f, Iron);
                    Disc(live, new(-7.2f, y + 2.53f, 1), .07f, .06f, Wood);
                    Ball(live, new(-7.2f, y + 2.46f, 1), new(.1f, .12f, .1f), 0xffdda0, true);
                    light = Lamp(live, new(-7.2f, y + 2.3f, 1), k == 2 ? 1.3f : 1.7f, warm, 4.6f);
                }
                // Üst iki lamba duvardan dairenin içine sızmasın.
                if (k >= 2) light.Only(1 << Inside | 1 << DoorLayer);
                if (k == Below) continue;
                Ball(live, new(-7.2f, y + Half + 2.62f, -2.6f), new(.16f, .09f, .16f), k == 1 ? 0x8d8674 : 0xffdda0, k != 1);
                if (k == 1) continue; // bu ampul yanık
                light = Lamp(live, new(-7.2f, y + Half + 2.3f, -2.6f), .95f, warm, 3.6f);
                if (k == 2) light.Only(1 << Inside);
            }
        }

        // Çatı, tavanla birlikte kat planında gizlenir.
        static void Roof(Transform ceiling)
        {
            var t = Root(ceiling, "Evimizin çatısı");
            var stair = Root(ceiling, "Merdiven tavanı");
            Piece(stair, new(In, Pitch - .12f, South + .02f), new(-6, Pitch, North - .02f), Plaster(Darker(Cream, .92f)), 3.2f, true, "Tavan");
            var skin = Plaster(Skin);
            Piece(t, new(-8.62f, Pitch, -4.72f), new(End + .12f, Pitch + .13f, 4.72f), Plaster(0x8a7f72), 3, true, "Dam");
            float y0 = Pitch + .13f, y1 = Pitch + .6f;
            Piece(t, new(-8.6f, y0, -4.7f), new(-8.42f, y1, 4.7f), skin, 3.2f, false, "Korkuluk");
            Piece(t, new(End - .08f, y0, -4.7f), new(End + .1f, y1, 4.7f), skin, 3.2f, false, "Korkuluk");
            Piece(t, new(-8.42f, y0, -4.7f), new(End - .08f, y1, -4.52f), skin, 3.2f, false, "Korkuluk");
            Piece(t, new(-8.42f, y0, 4.52f), new(End - .08f, y1, 4.7f), skin, 3.2f, false, "Korkuluk");
            Disc(t, new(-2, y0 + .55f, 1.8f), 1.1f, 1.1f, 0xdedad0);
            Disc(t, new(-.6f, y0 + .5f, 2.2f), 1, 1, 0x4a6f9a);
            Box(t, new(3.2f, y0 + .55f, -1.4f), new(.5f, 1.1f, .5f), Darker(Skin, .65f));
            Line(t, new(-7.9f, y0, -2.5f), new(-7.9f, y0 + 2.3f, -2.5f), .03f, Iron);
            Line(t, new(-7.9f, y0 + 2, -3), new(-7.9f, y0 + 2, -2), .02f, Iron);
            Line(t, new(-7.9f, y0 + 1.75f, -2.9f), new(-7.9f, y0 + 1.75f, -2.1f), .02f, Iron);
            var dish = Disc(t, new(-7.95f, y0 + .75f, 3.2f), .75f, .05f, 0xd8d6d0);
            dish.localEulerAngles = new(62, -60, 0);
            StreetBuilder.SetLayer(t, StreetBuilder.Outside);
            StreetBuilder.SetLayer(stair, Inside);
        }
    }
}
