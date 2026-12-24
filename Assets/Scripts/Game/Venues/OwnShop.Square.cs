using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    using Plane = DecorSkin.Plane;

    // Kahvehane: meydandaki tek katlı taş bina. Salon kıraathaneyle aynı çerçevededir; önünde bahçe (z 1..6,3),
    // damında camlı merdiven eviyle çıkılan teras, sol duvardaki kitaplığın arkasında gizli kata inen merdiven vardır.
    internal sealed partial class OwnShop
    {
        internal const float Wing = 8, Under = -3.5f, UnderTop = -.6f;
        const float ShaftL = -7.72f, ShaftR = -6.54f, Hatch0 = -7.75f, Hatch1 = -6.85f; // gizli merdiven ve kapısı
        const float Glass0 = 4.55f, Glass1 = 5.95f;                                      // merdiven evinin alçak ve yüksek saçağı
        readonly List<Dye> yard = new();                                                 // bahçe, teras ve gizli katın kendi boyaları
        Transform dusk, noon;                                                            // yalnız karanlıkta / aydınlıkta görünenler
        internal SecretDoor Bookcase { get; private set; }
        TextMesh[] notice;

        Material Own(string pattern, int a, int b = -1, float smooth = -1, float metal = 0, float glow = 0)
        {
            var d = new Dye(pattern, a, b, smooth, metal, glow);
            yard.Add(d);
            return d.M;
        }

        (float, float, float, float)[] Secret => Den ? new[] { (Hatch0, Hatch1, 0f, 2.05f) } : System.Array.Empty<(float, float, float, float)>();

        void Square()
        {
            foreach (var d in yard) d.Free();
            yard.Clear();
            dusk = Root(core, "Akşam ışıkları");
            noon = Root(core, "Gündüz ampulleri");
            moving.Add(dusk);
            moving.Add(noon);
            var plaster = StreetKit.Plaster(lot.color);
            void Mass(float x0, float x1, float y0, float y1, float z0, float z1, bool outside = false)
            {
                var t = StreetKit.Piece(core, P(x0, y0, z0), P(x1, y1, z1), plaster, 3.2f, true, "Gövde");
                if (outside) t.gameObject.Layer(Out);
            }
            Mass(R + Skin, Wing, 0, Upper, -Deep, -.02f, true);
            Mass(S - Skin, R + Skin, 0, Upper, -Deep, Back - Skin);
            if (!Den)
            {
                StreetKit.Piece(core, P(-Wing, -.2f, -Deep), P(Wing, -.03f, -.02f), plaster, 3, true, "Temel");
                Mass(-Wing, S - Skin, 0, Upper, -Deep, -.02f, true);
            }
            else
            {
                StreetKit.Piece(core, P(S - .1f, -.2f, -Deep), P(Wing, -.03f, -.02f), plaster, 3, true, "Temel");
                Mass(-Wing, ShaftL, 0, Upper, -Deep, -.02f, true);
                Mass(ShaftL, S - Skin, 0, Upper, -Deep, -7.92f);
                Mass(ShaftL, S - Skin, 2.3f, Upper, -7.92f, -.02f, true);
                Mass(ShaftL, S - Skin, -.2f, 2.3f, -.33f, -.02f, true);
                Basement();
            }
            var windows = new List<(float, float, float, float)> { (DoorX - .8f, DoorX + .8f, 0, 2.6f) };
            foreach (var (a, b) in DecorPlan.Windows(V.Shop, false)) windows.Add((a, b, .6f, 2.7f));
            doorAndWindows = windows.ToArray();
            Wall(core, true, -.15f, L - Skin, R + Skin, 0, Upper, .22f, plaster, 3.2f, "Ön duvar", doorAndWindows);
            Library();

            // Dam: teras alınınca merdiven boşluğu ve camlı merdiven evi açılır.
            var slab = Finish(0x8a8478, .1f);
            float hole = R - DecorPlan.StairWide - .1f;
            void Deck(float x0, float x1, float z0, float z1) => StreetKit.Piece(core, P(x0, High + .03f, z0), P(x1, Upper - .03f, z1), slab, 2, true, "Dam");
            if (!Terrace) { Deck(-Wing, Wing, -Deep, -.02f); Depot(); }
            else
            {
                Deck(-Wing, hole, -Deep, -.02f);
                Deck(hole, Wing, -Deep, DecorPlan.HallEnd);
                Deck(hole, Wing, -2.2f, -.02f);
                Deck(R + Skin, Wing, DecorPlan.HallEnd, -2.2f);
                Flight(hole);
            }
            // Dam korkuluğu: önde alçak, arkada sarmaşık duvarı kadar yüksek.
            Mass(-Wing, Wing, Upper - .03f, 4.42f, -.34f, -.02f, true);
            foreach (int s in new[] { -1, 1 }) StreetKit.Piece(core, P(s < 0 ? -Wing : Wing - .25f, Upper - .03f, -Deep), P(s < 0 ? .25f - Wing : Wing, 4.42f, -.34f), plaster, 3.2f, true, "Korkuluk");
            StreetKit.Piece(core, P(-Wing, Upper - .03f, -Deep), P(Wing, 4.9f, -11.75f), plaster, 3.2f, true, "Korkuluk");
            foreach (var (x0, x1, z0, z1, y) in new[] { (-8.04f, 8.04f, -.40f, .06f, 4.42f), (-8.04f, -7.70f, -11.75f, -.40f, 4.42f), (7.70f, 8.04f, -11.75f, -.40f, 4.42f), (-8.04f, 8.04f, -12.04f, -11.7f, 4.9f) })
                StreetKit.Piece(core, P(x0, y, z0), P(x1, y + .07f, z1), Finish(0xe6dcc6, .25f), 2, false, "Harpuşta").gameObject.Layer(Out);
            // Teras ve bahçe güneşin altındadır.
            int before = core.childCount;
            if (Terrace) RoofTerrace(hole);
            if (Garden) Yard();
            for (int i = before; i < core.childCount; i++) StreetBuilder.SetLayer(core.GetChild(i), Out);
            Glazing();
        }

        // ---------- Yardımcılar ----------

        // İki yüzü de görünen dörtgenler.
        static Mesh Quads(params Vector3[] corners)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < corners.Length; i += 4)
                for (int side = 0; side < 2; side++)
                {
                    int k = v.Count;
                    for (int c = 0; c < 4; c++) v.Add(corners[i + c]);
                    t.AddRange(side == 0 ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                }
            var m = new Mesh { name = "Levha" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Uzun saksı ve budanmış çit; istenirse aralarında çiçekler.
        void Hedge(Vector3 a, Vector3 b, float wide, float high, System.Random r, int trough = 0x5a3a24, int flower = 0)
        {
            float len = Vector3.Distance(a, b);
            var g = Group(core, "Çit", (a + b) / 2, Mathf.Atan2((b - a).z, (b - a).x) * -Mathf.Rad2Deg);
            var wood = Finish(trough, .3f);
            Soft(g, P(0, .21f, 0), P(len, .40f, wide), .02f, wood);
            foreach (float y in new[] { .10f, .22f, .34f }) foreach (int s in new[] { -1, 1 }) Block(g, P(0, y, s * (wide / 2 + .002f)), P(len - .04f, .008f, .008f), Finish(0x2a1a10, .2f), 0);
            for (float x = -len / 2 + .05f; x <= len / 2; x += Mathf.Max(.8f, len / Mathf.Max(1, Mathf.Round(len / 1.2f))) ) Soft(g, P(Mathf.Min(x, len / 2 - .05f), .22f, 0), P(.07f, .46f, wide + .04f), .012f, wood);
            float top = .42f + high;
            Soft(g, P(0, .40f + high / 2, 0), P(len - .08f, high, wide * .72f), .06f, Finish(0x46703a, .08f));
            int n = Mathf.RoundToInt(len * 26);
            int[] greens = { 0x4c8040, 0x5e9248, 0x3f7038, 0x6fa454 };
            for (int i = 0; i < n; i++)
            {
                float x = ((float)r.NextDouble() - .5f) * (len - .12f), y = .46f + (float)r.NextDouble() * high, z = ((float)r.NextDouble() - .5f) * wide * .74f;
                bool up = r.Next(3) == 0;
                int side = r.Next(2) * 2 - 1;
                DecorKit.Leaf(g, up ? P(x, top - .02f, z) : P(x, y, side * wide * .36f), up ? r.Next(360) : (side > 0 ? 0 : 180) + r.Next(-60, 60), up ? r.Next(-70, -20) : r.Next(-30, 50), .10f, .05f, greens[r.Next(4)], .2f);
                if (flower != 0 && i % 4 == 0) Ball(g, up ? P(x, top + .03f, z) : P(x, y, side * wide * .42f), Vector3.one * (.03f + (float)r.NextDouble() * .025f), i % 8 == 0 ? flower : StreetKit.Darker(flower, 1.25f));
            }
            StreetKit.Blocker(g, P(0, top / 2, 0), P(len, top, wide));
        }

        // Sarmaşık: iki nokta arasında kıvrılan dal, yapraklar ve sarkan salkımlar.
        void Vine(Vector3 a, Vector3 b, float bow, int leaves, System.Random r, int bloom = 0)
        {
            var mid = (a + b) / 2 + Vector3.up * bow + P((float)r.NextDouble() * .2f - .1f, 0, (float)r.NextDouble() * .2f - .1f);
            var path = Smooth(8, a, mid, b);
            Put(core, "Dal", Tube(path, .012f, 5), Finish(0x4a3422, .1f));
            int[] greens = { 0x3f6a2c, 0x527c36, 0x345a28, 0x6a9040 };
            for (int i = 0; i < leaves; i++)
            {
                var p = path[r.Next(path.Count)] + P((float)r.NextDouble() * .24f - .12f, (float)r.NextDouble() * .12f - .05f, (float)r.NextDouble() * .24f - .12f);
                DecorKit.Leaf(core, p, r.Next(360), r.Next(-20, 60), .16f, .085f, greens[r.Next(4)], .3f);
            }
            if (bloom == 0) return;
            for (int i = 0; i < leaves / 9; i++)
            {
                var p = path[r.Next(path.Count)] + P((float)r.NextDouble() * .3f - .15f, -.05f, (float)r.NextDouble() * .3f - .15f);
                for (int k = 0; k < 7; k++)
                {
                    float w = .030f * (1 - k / 8f);
                    for (int c = 0; c < 3; c++) { var q = Quaternion.Euler(0, c * 120 + k * 40, 0) * P(0, 0, w); Ball(core, p + q + P(0, -k * .036f, 0), Vector3.one * (.036f - k * .0025f), k % 2 == 0 ? bloom : StreetKit.Darker(bloom, 1.2f)); }
                }
            }
        }

        // Ampul dizisi: sarkan tel, eşit aralı ampuller. Gündüz sönük cam, karanlıkta ışıklı.
        void Bulbs(Vector3 a, Vector3 b, float sag, int n)
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= 14; i++) { float t = i / 14f; path.Add(Vector3.Lerp(a, b, t) + Vector3.down * (4 * sag * t * (1 - t))); }
            Put(core, "Işık teli", Tube(path, .006f, 5), Finish(0x1a1a1c, .3f));
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * (4 * sag * t * (1 - t));
                Disc(core, p + P(0, -.022f, 0), .026f, .04f, 0x1a1a1c);
                Ball(noon, p + P(0, -.075f, 0), P(.058f, .072f, .058f), 0xe8dcc0).GetComponent<Renderer>().sharedMaterial = Finish(0xf0e2c0, .85f);
                Ball(dusk, p + P(0, -.075f, 0), P(.062f, .076f, .062f), 0xffd890, true);
            }
        }

        Light Glow(Vector3 at, float power, float range, int tint = 0xffcf8e)
        {
            var l = Lamp(dusk, at, power, Dye.Rgb(tint), range);
            return l;
        }

        // ---------- Kitaplık ----------

        // Sol duvardaki eski kitaplık. Gizli kat alındıysa menteşelidir ve arkasında merdiven vardır.
        void Library()
        {
            var hinge = Root(core, "Kitaplık", P(S + .02f, 0, Hatch0 - .11f));
            moving.Add(hinge);
            var g = Group(hinge, "Gövde", P(.17f, 0, .56f), 90);
            var wood = Finish(0x4a2c18, .5f);
            var dark = Finish(0x2c1a10, .4f);
            const float W = 1.12f, H = 2.24f, D = .30f;
            foreach (int s in new[] { -1, 1 }) Soft(g, P(s * (W / 2 - .02f), H / 2, 0), P(.04f, H, D), .006f, wood);
            Block3(g, P(0, H / 2, -D / 2 + .012f), P(W - .04f, H, .024f), dark);
            Soft(g, P(0, H + .02f, .012f), P(W + .08f, .06f, D + .06f), .012f, wood);
            Soft(g, P(0, .06f, .008f), P(W + .02f, .12f, D + .02f), .01f, wood);
            var r = new System.Random(11);
            for (int k = 0; k < 5; k++)
            {
                float y = .16f + k * .41f;
                Block3(g, P(0, y, 0), P(W - .06f, .026f, D - .03f), wood);
                float x = -W / 2 + .05f;
                while (x < W / 2 - .08f)
                {
                    int kind = r.Next(12);
                    if (kind == 0 && k is 2 or 3) { Put(g, "Vazo", DecorKit.VaseMesh, Finish(0x2a6a8a, .8f), P(x + .07f, y + .014f, .02f)).localScale = Vector3.one * 1.3f; x += .15f; continue; }
                    if (kind == 1) { for (int i = 0; i < 3; i++) Soft(g, P(x + .09f, y + .03f + i * .034f, .0f), P(.17f, .032f, .20f), .004f, Finish(books[r.Next(books.Length)], .35f)).localEulerAngles = P(0, r.Next(-8, 8), 0); x += .19f; continue; }
                    float w = .026f + (float)r.NextDouble() * .026f, h = .23f + (float)r.NextDouble() * .1f;
                    var b = Soft(g, P(x + w / 2, y + .013f + h / 2, .01f + (float)r.NextDouble() * .02f), P(w, h, .20f), .004f, Finish(books[r.Next(books.Length)], .35f));
                    if (r.Next(9) == 0) b.localEulerAngles = P(0, 0, 7);
                    foreach (float t in new[] { .2f, .78f }) Block3(g, P(x + w / 2, y + .013f + h * t, .115f), P(w + .0005f, .006f, .012f), Gold);
                    x += w + .003f;
                }
            }
            // Arka yüz: içeriden kapatırken tutulan kol.
            if (Den)
            {
                Soft(g, P(0, H / 2, -D / 2 - .008f), P(W - .1f, H - .1f, .014f), .004f, Finish(0x6a6258, .1f));
                Put(g, "Kol", Tube(Smooth(4, P(.4f, .96f, -D / 2 - .012f), P(.4f, 1.0f, -D / 2 - .06f), P(.4f, 1.16f, -D / 2 - .06f), P(.4f, 1.20f, -D / 2 - .012f)), .011f, 8), Finish(0x1c1c1e, .5f));
            }
            Weld(g, 0);
            StreetKit.Blocker(g, P(0, H / 2, 0), P(W, H, D));
            Bookcase = null;
            if (!Den) return;
            Bookcase = hinge.gameObject.AddComponent<SecretDoor>();
            Bookcase.Bind(g, P(0, H / 2, 0), P(W + .06f, H, D + .16f));
        }
        static readonly int[] books = { 0x7a2a24, 0x24466a, 0x3a5a34, 0x8a6a2a, 0x5a2a4a, 0xc8b48a, 0x2a2a34, 0x9a4a2a };
        static Transform Block3(Transform g, Vector3 c, Vector3 s, Material m) => Block(g, c, s, m, 0xffffff);

        // ---------- Bahçe ----------

        void Yard()
        {
            const float X0 = -6.75f, X1 = 6.95f, Z1 = 6.55f;
            var r = new System.Random(19);
            var stone = Own("taş", 0xb8a888);
            Floor(core, X0 - .2f, X1 + .2f, .02f, Z1 + .2f, .012f, .05f, stone, 1.9f, "Bahçe taşı");
            var edge = Finish(0x8a8070, .2f);
            StreetKit.Piece(core, P(X0 - .26f, -.04f, Z1 + .2f), P(X1 + .26f, .02f, Z1 + .28f), edge, 1.4f, false, "Bahçe kenarı");
            // Çevresi: şimşir çitli saksılar, kapı aralığında gül tırmanan demir kemer.
            float gate0 = DoorX - .82f, gate1 = DoorX + .82f;
            Hedge(P(X0 - .1f, 0, Z1), P(-1.9f, 0, Z1), .40f, .42f, r);
            Hedge(P(-1.6f, 0, Z1), P(gate0 - .12f, 0, Z1), .40f, .42f, r);
            Hedge(P(gate1 + .12f, 0, Z1), P(X1 + .1f, 0, Z1), .40f, .42f, r);
            Hedge(P(X0, 0, 1.3f), P(X0, 0, 3.7f), .36f, .42f, r, flower: 0xd84a6a);
            Hedge(P(X0, 0, 3.9f), P(X0, 0, Z1 - .3f), .36f, .42f, r, flower: 0xd84a6a);
            Hedge(P(X1, 0, 1.3f), P(X1, 0, 3.7f), .36f, .42f, r, flower: 0xe8b03a);
            Hedge(P(X1, 0, 3.9f), P(X1, 0, Z1 - .3f), .36f, .42f, r, flower: 0xe8b03a);
            var iron = Finish(0x1e2422, .45f, .25f);
            foreach (float z in new[] { Z1 - .16f, Z1 + .16f })
            {
                var arch = new List<Vector3> { P(gate0, 0, z), P(gate0, 1.95f, z) };
                for (int i = 1; i < 12; i++) { float t = Mathf.PI * i / 12; arch.Add(P(DoorX - Mathf.Cos(t) * .82f, 1.95f + Mathf.Sin(t) * .62f, z)); }
                arch.Add(P(gate1, 1.95f, z));
                arch.Add(P(gate1, 0, z));
                Put(core, "Kemer", Tube(arch, .018f, 8), iron);
            }
            for (int i = 0; i < 9; i++)
                foreach (float x in new[] { gate0, gate1 }) Line(core, P(x, .2f + i * .21f, Z1 - .16f), P(x, .2f + i * .21f, Z1 + .16f), .012f, 0x1e2422);
            foreach (float x in new[] { gate0, gate1 })
            {
                Vine(P(x, .1f, Z1 - .1f), P(x + (x < DoorX ? .1f : -.1f), 2.1f, Z1 + .08f), 0, 46, r);
                for (int i = 0; i < 9; i++) Rose(P(x + (float)r.NextDouble() * .16f - .08f, .6f + i * .19f, Z1 + (r.Next(2) == 0 ? -.2f : .2f)), r);
                StreetKit.Blocker(core, P(x, 1.1f, Z1), P(.12f, 2.2f, .42f));
            }
            Vine(P(gate0, 2.0f, Z1), P(gate1, 2.0f, Z1), .55f, 60, r);
            for (int i = 0; i < 8; i++) { float t = Mathf.PI * (i + .5f) / 8; Rose(P(DoorX - Mathf.Cos(t) * .84f, 1.98f + Mathf.Sin(t) * .66f, Z1 + (i % 2 == 0 ? -.2f : .2f)), r); }
            // Işık direkleri ve cepheye çekilen diziler.
            var posts = new[] { X0 - .02f, -1.75f, gate0 - .02f, X1 + .02f };
            foreach (float x in posts)
            {
                Disc(core, P(x, 1.55f, Z1), .05f, 3.1f, 0x1e2422);
                Ball(core, P(x, 3.12f, Z1), Vector3.one * .09f, 0xb98d45);
            }
            var hooks = new[] { -7.4f, -2.9f, .44f, 7.4f };
            for (int i = 0; i < posts.Length; i++) Bulbs(P(hooks[i], 3.62f, .1f), P(posts[i], 3.06f, Z1), .38f, 9);
            Bulbs(P(hooks[0], 3.62f, .1f), P(posts[1], 3.06f, Z1), .40f, 11);
            Bulbs(P(hooks[2], 3.62f, .1f), P(posts[3], 3.06f, Z1), .40f, 11);
            for (int i = 0; i + 1 < posts.Length; i++) Bulbs(P(posts[i], 3.06f, Z1), P(posts[i + 1], 3.06f, Z1), .26f, i == 0 ? 9 : 7);
            foreach (var (x, z) in new[] { (-4.4f, 2.3f), (-4.4f, 4.9f), (.4f, 2.3f), (.4f, 4.9f), (4.9f, 3.4f) }) Glow(P(x, 2.55f, z), 2.7f, 6.2f);
        }

        void Rose(Vector3 at, System.Random r)
        {
            int c = new[] { 0xc82a3a, 0xe04a5a, 0xf0d8d0, 0xd83248 }[r.Next(4)];
            Ball(core, at, P(.075f, .06f, .075f), c);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90 + r.Next(40), 0) * P(0, 0, .026f); Ball(core, at + q + P(0, .012f, 0), P(.045f, .05f, .045f), StreetKit.Darker(c, .86f)); }
        }

        // ---------- Teras ----------

        void RoofTerrace(float hole)
        {
            var r = new System.Random(23);
            var teak = Own("cephe tahta", 0xa9825a, -1, .28f);
            const float Y = Upper;
            void Deck(float x0, float x1, float z0, float z1) => Floor(core, x0, x1, z0, z1, Y, .03f, teak, 1.1f, "Teras döşemesi");
            Deck(.25f - Wing, hole, -11.75f, -.34f);
            Deck(hole, Wing - .25f, -11.75f, DecorPlan.HallEnd);
            Deck(hole, Wing - .25f, -2.2f, -.34f);
            Deck(R + .2f, Wing - .25f, DecorPlan.HallEnd, -2.2f);

            // Yanlarda lavanta ve zeytin saksıları, önde korkuluğun üstünde sardunyalar.
            var side = P(0, Y, 0);
            foreach (var (z0, z1) in new[] { (-11.2f, -8.4f), (-8.1f, -5.3f), (-5.0f, -2.2f) })
            {
                Hedge(side + P(-7.35f, 0, z0), side + P(-7.35f, 0, z1), .52f, .30f, r, 0x3a3f42, 0x8a6ac0);
                if (z1 < -5) Hedge(side + P(7.42f, 0, z0), side + P(7.42f, 0, z1), .48f, .30f, r, 0x3a3f42, 0x8a6ac0);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -7.1f + i * 1.42f;
                Soft(core, P(x, 4.60f, -.20f), P(1.0f, .19f, .22f), .02f, Finish(0xa8563a, .2f)).gameObject.Layer(Out);
                for (int k = 0; k < 16; k++)
                {
                    var p = P(x + (float)r.NextDouble() * .92f - .46f, 4.70f + (float)r.NextDouble() * .1f, -.20f + (float)r.NextDouble() * .24f - .12f);
                    DecorKit.Leaf(core, p, r.Next(360), r.Next(-40, 40), .10f, .07f, k % 2 == 0 ? 0x3f6a2c : 0x527c36, .3f);
                    if (k % 2 == 0) Ball(core, p + P(0, .07f, 0), P(.075f, .055f, .075f), new[] { 0xd8323a, 0xe85a6a, 0xf0e4e0 }[i % 3]);
                }
            }
            Tower(hole);
            Pergola(r);

            // Işık dizileri: soldaki direklerden merdiven evine.
            var steel = Finish(0x24282a, .5f, .3f);
            var left = new[] { P(-6.72f, Y + 2.95f, -.75f), P(-6.72f, Y + 2.95f, -5.2f), P(-6.72f, Y + 2.95f, -9.2f) };
            var right = new[] { P(hole - .06f, Glass0 + 1.9f, -2.1f), P(hole - .06f, Glass1 + .55f, -5.9f), P(hole - .06f, Glass1 + .55f, -9.55f) };
            foreach (var p in left) { Put(core, "Direk", Tube(new[] { P(p.x, Y, p.z), p + P(0, .06f, 0) }, .024f, 8), steel); StreetKit.Blocker(core, P(p.x, Y + 1.2f, p.z), P(.1f, 2.4f, .1f)); }
            foreach (var p in right) Put(core, "Direk", Tube(new[] { P(p.x, Y + .9f, p.z), p + P(0, .06f, 0) }, .018f, 8), steel);
            for (int i = 0; i < 3; i++) Bulbs(left[i], right[i], .62f, 15);
            Bulbs(left[0], right[1], .70f, 16);
            Bulbs(left[2], right[1], .70f, 16);
            foreach (float x in new[] { -4.4f, -.4f, 3.4f }) foreach (float z in new[] { -2.6f, -7.0f }) Glow(P(x, Y + 2.35f, z), 2.6f, 6.0f);
            Glow(P(-3.4f, Y + 2.1f, -10.4f), 1.9f, 5);
            Glow(P(1.8f, Y + 2.1f, -10.4f), 1.9f, 5);
            if (V.HasGear(VenueGear.Curtain))
            {
                var wide = MatchScreen.Make(core, P(-1.0f, Y + 1.55f, -11.52f), 0, 3.0f);
                moving.Add(wide.transform);
                Screens.Add(wide);
            }
        }

        // Camlı merdiven evi: alçak duvarın üstünde çelik çerçeve ve eğimli cam çatı; kapısı terasa açılır.
        void Tower(float hole)
        {
            const float Y = Upper, Z0 = -2.1f, Zm = -5.9f, Z1 = -9.62f, D0 = -9.42f, D1 = -8.42f;
            float x0 = hole - .06f, x1 = R + .12f;
            var plaster = StreetKit.Plaster(0xe8dcc4);
            var steel = Finish(0x24282a, .5f, .3f);
            float Roof(float z) => z > Zm ? Mathf.Lerp(Glass0, Glass1, (Z0 - z) / (Z0 - Zm)) : Glass1;
            // Sağ ve arka duvar dolu, solda ve önde alçak.
            StreetKit.Piece(core, P(R + .005f, Y, Z1), P(x1 + .06f, Glass0, Z0 + .06f), plaster, 2.6f, true, "Merdiven evi");
            StreetKit.Piece(core, P(x0 - .06f, Y, Z1 - .12f), P(x1 + .06f, Glass1, Z1), plaster, 2.6f, true, "Merdiven evi");
            StreetKit.Piece(core, P(x0 - .06f, Y, D1), P(x0 + .06f, 4.36f, Z0 + .06f), plaster, 2.6f, true, "Merdiven evi");
            StreetKit.Piece(core, P(x0 - .06f, Y, Z1), P(x0 + .06f, 4.36f, D0), plaster, 2.6f, true, "Merdiven evi");
            StreetKit.Piece(core, P(x0 + .06f, Y, Z0 - .06f), P(R, 4.36f, Z0 + .06f), plaster, 2.6f, true, "Merdiven evi");
            void Post(float x, float z, float lo) => StreetKit.Piece(core, P(x - .03f, lo, z - .03f), P(x + .03f, Roof(z), z + .03f), steel, 1, false, "Çelik");
            foreach (float z in new[] { Z0, -4.0f, Zm, -7.2f, D1, D0, Z1 + .03f }) { Post(x0, z, z == D1 || z == D0 ? Y : 4.36f); if (z != D0) Post(x1, z, Glass0); }
            StreetKit.Piece(core, P(x0 - .03f, Y + 2.12f, D0), P(x0 + .03f, Y + 2.18f, D1), steel, 1, false, "Kapı üstü");
            foreach (float x in new[] { x0, (x0 + x1) / 2, x1 })
                Put(core, "Mertek", Tube(new[] { P(x, Glass0, Z0), P(x, Glass1, Zm), P(x, Glass1, Z1) }, .028f, 6), steel);
            foreach (float z in new[] { Z0, -4.0f, Zm, -7.2f, -8.42f, Z1 + .03f }) Put(core, "Aşık", Tube(new[] { P(x0, Roof(z), z), P(x1, Roof(z), z) }, .02f, 6), steel);
            var glass = Bootstrap.Current.glass;
            if (glass)
            {
                Vector3 S0(float x, float z, float dy = 0) => P(x, Roof(z) + dy, z);
                var pane = Put(core, "Merdiven evi camı", Quads(
                    S0(x0, Z0, .03f), S0(x1, Z0, .03f), S0(x1, Zm, .03f), S0(x0, Zm, .03f), S0(x0, Zm, .03f), S0(x1, Zm, .03f), S0(x1, Z1, .03f), S0(x0, Z1, .03f),
                    P(x0, 4.36f, Z0), S0(x0, Z0), S0(x0, Zm), P(x0, 4.36f, Zm), P(x0, 4.36f, Zm), S0(x0, Zm), S0(x0, D1), P(x0, 4.36f, D1),
                    P(x1, Glass0, Z0), S0(x1, Z0), S0(x1, Zm), P(x1, Glass0, Zm), P(x1, Glass0, Zm), S0(x1, Zm), S0(x1, Z1), P(x1, Glass0, Z1),
                    P(x0, Y + 2.18f, D1), S0(x0, D1), S0(x0, D0), P(x0, Y + 2.18f, D0)), glass);
                moving.Add(pane);
            }
            StreetKit.Blocker(core, P(x0, 5.2f, (Z0 + D1) / 2), P(.1f, 1.7f, Z0 - D1));
            StreetKit.Blocker(core, P(x1, 5.2f, (Z0 + Z1) / 2), P(.1f, 1.5f, Z0 - Z1));
            StreetKit.Blocker(core, P((x0 + x1) / 2, 4.7f, Z0), P(x1 - x0, .8f, .1f));
            // İçeride tek lamba; karanlıkta cam kutu fener gibi görünür.
            var lamp = Lamp(core, P(R - .6f, Glass1 - .3f, -7.4f), 1.9f, new Color(1, .86f, .62f), 5);
            moving.Add(lamp.transform);
            Disc(core, P(R - .6f, Glass1 - .14f, -7.4f), .22f, .05f, 0xf8ecd0, true);
        }

        // Arka duvar boyunca çardak: ileri uzanan ahşap mertekler ve mor salkım.
        void Pergola(System.Random r)
        {
            const float Y = Upper, Top = Upper + 2.6f, Z0 = -11.55f, Z1 = -9.35f;
            var wood = Finish(0x7a5232, .3f);
            foreach (float x in new[] { -6.0f, -2.5f, 1.0f, 4.5f })
            {
                Soft(core, P(x, Y + 1.3f, Z0), P(.13f, 2.6f, .13f), .012f, wood);
                Put(core, "Payanda", Tube(new[] { P(x, Y + 1.7f, Z0 + .05f), P(x, Top - .02f, Z0 + .95f) }, .038f, 6), wood);
                StreetKit.Blocker(core, P(x, Y + 1.3f, Z0), P(.14f, 2.6f, .14f));
            }
            Soft(core, P(-.75f, Top, Z0), P(11.1f, .15f, .10f), .012f, wood);
            Soft(core, P(-.75f, Top, Z0 + .95f), P(11.1f, .13f, .08f), .012f, wood);
            for (int i = 0; i <= 19; i++)
            {
                float x = -6.2f + i * .574f;
                Soft(core, P(x, Top + .11f, (Z0 + Z1) / 2), P(.055f, .11f, Z1 - Z0 + .3f), .01f, wood);
            }
            foreach (float z in new[] { Z0 + .3f, Z0 + 1.2f, Z1 - .15f }) Soft(core, P(-.75f, Top + .185f, z), P(11.2f, .035f, .05f), .008f, wood);
            foreach (float x in new[] { -6.0f, -2.5f, 1.0f, 4.5f }) Vine(P(x + .08f, Y + .05f, Z0 + .08f), P(x + .05f, Top + .1f, Z0 + .1f), .1f, 34, r);
            for (int i = 0; i < 9; i++)
            {
                float x = -6.1f + i * 1.36f;
                Vine(P(x, Top + .2f, Z0 + .05f), P(x + (float)r.NextDouble() * .9f - .3f, Top + .14f, Z1 - .1f), .06f, 34, r, 0x9a7ad0);
            }
        }

        // ---------- Gizli kat ----------

        void Basement()
        {
            const float X0 = -6.25f, X1 = 6.45f, Z0 = -11.5f, Z1 = -.5f, Y = Under, T = UnderTop;
            const float D0 = -1.42f, D1 = -.56f; // merdivenden içeri açılan kapı
            var rough = StreetKit.Brick;
            void Shell(float x0, float x1, float y0, float y1, float z0, float z1, Material m, string name = "Gizli kat") => StreetKit.Piece(core, P(x0, y0, z0), P(x1, y1, z1), m, 1.7f, true, name);
            var fill = Finish(0x4a443c, .1f);
            // Kabuk.
            Shell(-Wing, X1 + .2f, Y - .2f, Y - .03f, -Deep, 0, fill);
            Shell(-Wing, ShaftL, Y, 0, -Deep, 0, rough);
            Shell(ShaftL, X0 - .035f, Y, -.03f, -Deep, -6.72f, rough);
            Shell(X0 - .035f, X1 + .2f, Y, -.2f, -Deep, Z0 - .035f, fill);
            Shell(X0 - .035f, X1 + .2f, Y, -.2f, Z1 + .035f, 0, fill);
            Shell(X1 + .035f, X1 + .2f, Y, -.2f, Z0, Z1, fill);
            Shell(ShaftL, X0 - .035f, Y, 0, -.33f, 0, rough);
            Shell(X0 - .035f, X1 + .2f, T + .04f, -.2f, Z0 - .035f, Z1 + .035f, fill);
            Wall(core, false, (ShaftR + X0 - .035f) / 2, -6.72f, -.33f, Y, -.2f, X0 - .035f - ShaftR, rough, 1.7f, "Ara duvar", (D0, D1, Y, Y + 2.1f));
            // Merdiven boşluğunun üst yarısı: salonla arasındaki duvar ve eğimli tavan.
            Wall(core, false, (ShaftR + S - Skin) / 2, -7.92f, -.33f, -.2f, 2.3f, S - Skin - ShaftR, rough, 1.7f, "Ara duvar", (Hatch0, Hatch1, -.2f, 2.05f));
            StreetKit.Slant(core, ShaftL, ShaftR, -5.0f, 2.26f, -1.3f, -.98f, .10f, rough);
            Shell(ShaftL, ShaftR, -.98f, -.88f, -1.3f, -.33f, rough);
            Stairs(core, ShaftL, ShaftR, -6.7f, 0, -1.45f, Y, 17, Finish(0x6a6258, .15f), Finish(0x565048, .12f));
            Shell(ShaftL, ShaftR, Y - .03f, Y, -1.45f, -.33f, Finish(0x6a6258, .15f));
            Put(core, "Tutamak", Tube(new[] { P(ShaftL + .07f, .92f, -6.9f), P(ShaftL + .07f, Y + .95f, -1.4f) }, .02f, 8), Brass);
            for (int i = 0; i < 4; i++) { float t = (i + .5f) / 4; var p = Vector3.Lerp(P(ShaftL, .92f, -6.9f), P(ShaftL, Y + .95f, -1.4f), t); Line(core, p, p + P(.07f, 0, 0), .014f, 0xb98d45); }
            foreach (var at in new[] { P(ShaftL + .05f, 1.75f, -7.3f), P(ShaftL + .05f, -.35f, -3.6f), P(ShaftL + .05f, -1.45f, -.9f) })
            {
                Soft(core, at, P(.07f, .20f, .12f), .02f, Finish(0x24282a, .5f, .3f));
                Ball(core, at + P(.04f, -.01f, 0), P(.07f, .13f, .08f), 0xff9a4a, true);
                moving.Add(Lamp(core, at + P(.25f, 0, 0), 1.7f, new Color(1, .62f, .34f), 3.8f).transform);
            }

            // Zemin: balıksırtı ceviz ve ortada koyu kırmızı halı.
            Floor(core, X0, X1, Z0, Z1, Y, .03f, Own("balıksırtı", 0x6a4226, -1, .40f), 1.55f, "Gizli zemin");
            Floor(core, ShaftR - .02f, X0 + .01f, D0, D1, Y + .001f, .03f, Finish(0x3a2414, .4f), 1, "Eşik");
            Floor(core, -5.3f, 4.0f, -10.4f, -1.7f, Y + .008f, .008f, Carpet, 1.3f, "Gizli halı");
            foreach (var (a, b) in new[] { (P(-5.3f, Y + .012f, -10.4f), P(4.0f, Y + .012f, -10.4f)), (P(4.0f, Y + .012f, -10.4f), P(4.0f, Y + .012f, -1.7f)), (P(4.0f, Y + .012f, -1.7f), P(-5.3f, Y + .012f, -1.7f)), (P(-5.3f, Y + .012f, -1.7f), P(-5.3f, Y + .012f, -10.4f)) })
                Line(core, a, b, .03f, 0xc89a48);

            // Duvarlar: alt yarısı lake ceviz, üstü damask; araları pirinç çıta.
            var none = System.Array.Empty<(float, float, float, float)>();
            var planes = new[]
            {
                new Plane { AlongX = true, At = Z0, N = 1, From = X0, To = X1, Y0 = Y, Y1 = T, Holes = none },
                new Plane { AlongX = true, At = Z1, N = -1, From = X0, To = X1, Y0 = Y, Y1 = T, Holes = none },
                new Plane { At = X0, N = 1, From = Z0, To = Z1, Y0 = Y, Y1 = T, Holes = new[] { (D0, D1, Y, Y + 2.1f) } },
                new Plane { At = X1, N = -1, From = Z0, To = Z1, Y0 = Y, Y1 = T, Holes = none }
            };
            Material panel = Own("lambri", 0x54301c, -1, .38f), paper = Own("damask", 0x1a5040, 0x2c7a62), rail = Finish(0x3a2212, .4f);
            foreach (var w in planes)
            {
                DecorSkin.Band(core, w, 0, 1.12f, panel, .78f, .01f, "Lambri");
                DecorSkin.Band(core, w, 1.12f, 9, paper, 1.15f, 0, "Damask");
                DecorSkin.Band(core, w, 1.10f, 1.15f, Gold, 1, .03f, "Çıta");
                DecorSkin.Band(core, w, 0, .14f, rail, 1, .026f, "Süpürgelik");
                DecorSkin.Band(core, w, 2.72f, 2.90f, rail, 1, .05f, "Silme");
                DecorSkin.Band(core, w, 2.70f, 2.725f, Gold, 1, .056f, "Çıta");
            }
            // Tavan: kasetli ahşap, altın iç çıtalar.
            Floor(core, X0, X1, Z0, Z1, T + .03f, .03f, Finish(0x3a4a42, .25f), 1, "Gizli tavan");
            const int Nx = 5, Nz = 4;
            float cw = (X1 - X0) / Nx, cd = (Z1 - Z0) / Nz;
            for (int i = 0; i <= Nx; i++) StreetKit.Piece(core, P(X0 + i * cw - .09f, T - .15f, Z0), P(X0 + i * cw + .09f, T + .002f, Z1), rail, 1.4f, false, "Kaset");
            for (int j = 0; j <= Nz; j++) StreetKit.Piece(core, P(X0, T - .14f, Z0 + j * cd - .09f), P(X1, T + .002f, Z0 + j * cd + .09f), rail, 1.4f, false, "Kaset");
            for (int i = 0; i < Nx; i++)
                for (int j = 0; j < Nz; j++)
                {
                    float a = X0 + i * cw + .16f, b = X0 + (i + 1) * cw - .16f, c = Z0 + j * cd + .16f, d = Z0 + (j + 1) * cd - .16f;
                    foreach (var (u, v) in new[] { (P(a, T - .01f, c), P(b, T - .01f, c)), (P(b, T - .01f, c), P(b, T - .01f, d)), (P(b, T - .01f, d), P(a, T - .01f, d)), (P(a, T - .01f, d), P(a, T - .01f, c)) }) Line(core, u, v, .016f, 0xb98d45);
                }
            foreach (var (x, z) in DecorPlan.Pillars) Column(core, P(x, Y, z), .36f, T - Y - .12f, 0xc89a50);
            // Masaların üstüne inen yeşil siperli lambalar.
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    var top = P(X0 + cw * (i * 2 + .5f), T - .01f, Z0 + cd * (j * 2 + 1));
                    if (i == 2 && j == 0) top.z += .2f;
                    var t = Root(core, "Sarkıt");
                    Pendant(t, top, .62f, 0x14523c);
                    moving.Add(Lamp(core, top + P(0, -.92f, 0), 7.0f, new Color(1, .84f, .62f), 7.6f).transform);
                }
            Cage(X1, Z0);
            Reflect(core, P((X0 + X1) / 2, (Y + T) / 2, (Z0 + Z1) / 2), P(X1 - X0, T - Y, Z1 - Z0), new(.16f, .15f, .10f), new(.20f, .20f, .16f), new(.22f, .08f, .06f), new(1, .84f, .58f));
            // Sol duvarda neon: dört kart işareti.
            var red = Own("düz", 0xff3a5a, glow: 2.0f);
            var ice = Own("düz", 0x7ae0ff, glow: 1.8f);
            var wall = Group(core, "Neon", P(X0 + .06f, Y + 2.05f, -6.6f), 90);
            Neon(wall, red, ice);
            moving.Add(Lamp(core, P(X0 + .7f, Y + 2.05f, -6.6f), 1.5f, new Color(1, .36f, .46f), 3.6f).transform);
            // Merdivenin ağzında kadife perde.
            foreach (int s in new[] { -1, 1 })
                Put(core, "Kadife perde", Drape(-.18f, .18f, 0, 2.2f, 4, .03f), Finish(0x6a1420, .2f), P(X0 + .08f, Y + .02f, (D0 + D1) / 2 + s * .52f), 90);
            Put(core, "Korniş", Tube(new[] { P(X0 + .08f, Y + 2.24f, D0 - .3f), P(X0 + .08f, Y + 2.24f, D1 + .03f) }, .016f, 8), Gold);
        }

        // Maça, kupa, karo ve sinek: neon borudan.
        static void Neon(Transform g, Material red, Material ice)
        {
            void Pipe(Material m, float x, params Vector2[] p)
            {
                var path = new List<Vector3>();
                foreach (var q in p) path.Add(P(x + q.x, q.y, 0));
                Put(g, "Neon boru", Tube(Smooth(6, path.ToArray()), .011f, 7), m);
            }
            Soft(g, P(0, 0, -.03f), P(2.5f, .72f, .03f), .012f, Finish(0x0e1012, .7f));
            Pipe(red, .36f, new(0, -.22f), new(-.20f, .02f), new(-.17f, .17f), new(-.06f, .17f), new(0, .07f), new(.06f, .17f), new(.17f, .17f), new(.20f, .02f), new(0, -.22f));
            foreach (var (a, b) in new[] { (new Vector2(0, .22f), new Vector2(.16f, 0)), (new Vector2(.16f, 0), new Vector2(0, -.22f)), (new Vector2(0, -.22f), new Vector2(-.16f, 0)), (new Vector2(-.16f, 0), new Vector2(0, .22f)) })
                Put(g, "Neon boru", Tube(new[] { P(-.36f + a.x, a.y, 0), P(-.36f + b.x, b.y, 0) }, .011f, 7), red);
            Pipe(ice, .98f, new(0, .22f), new(-.19f, 0), new(-.15f, -.11f), new(-.03f, -.08f), new(0, -.06f), new(.03f, -.08f), new(.15f, -.11f), new(.19f, 0), new(0, .22f));
            Pipe(ice, .98f, new(0, -.06f), new(-.02f, -.16f), new(-.07f, -.22f), new(.07f, -.22f), new(.02f, -.16f), new(0, -.06f));
            for (int k = 0; k < 3; k++)
            {
                var c = k == 0 ? P(-.98f, .11f, 0) : P(-.98f + (k == 1 ? -.11f : .11f), -.05f, 0);
                var ring = new List<Vector3>();
                for (int i = 0; i < 20; i++) { float t = i * Mathf.PI / 10; ring.Add(c + P(Mathf.Cos(t) * .085f, Mathf.Sin(t) * .085f, 0)); }
                Put(g, "Neon boru", Tube(ring, .011f, 7, true), ice);
            }
            Pipe(ice, -.98f, new(0, -.04f), new(-.02f, -.16f), new(-.07f, -.22f), new(.07f, -.22f), new(.02f, -.16f), new(0, -.04f));
        }

        // Sağ arka köşe: içki rafları, pirinç ayaklıklı tezgâh ve parmaklıklı fiş kasası.
        void Cage(float x1, float z0)
        {
            const float Y = Under;
            float back = x1 - .32f, z1 = z0 + 2.75f;
            var wood = Finish(0x3a2014, .6f);
            // Raflar.
            StreetKit.Piece(core, P(back, Y, z0 + 1.15f), P(x1, Y + .9f, z1), wood, 1, true, "İçki dolabı");
            StreetKit.Piece(core, P(back - .03f, Y + .9f, z0 + 1.13f), P(x1, Y + .93f, z1 + .02f), Marble, 1.7f, false, "Dolap üstü");
            Block3(core, P(x1 - .012f, Y + 1.62f, (z0 + 1.15f + z1) / 2), P(.01f, 1.3f, z1 - z0 - 1.2f), Finish(0x8a9498, .95f, .7f));
            var r = new System.Random(31);
            int[] glass = { 0x3a1a0c, 0x1c4a2a, 0x8a4a12, 0xc8d4d0, 0x5a1420, 0x2a3a5a, 0xc89030 };
            for (int s = 0; s < 3; s++)
            {
                float y = Y + 1.24f + s * .36f;
                if (s > 0) { StreetKit.Piece(core, P(back + .06f, y - .02f, z0 + 1.2f), P(x1, y, z1 - .05f), wood, 1, false, "Raf"); Block3(core, P(back + .07f, y - .026f, (z0 + 1.2f + z1) / 2), P(.012f, .008f, z1 - z0 - 1.3f), Shapes.Paint(0xffc070, true)); }
                float bottom = s == 0 ? Y + .93f : y;
                for (float z = z0 + 1.28f; z < z1 - .08f; z += .085f)
                    VenueProps.Bottle(core, P(back + .13f + r.Next(3) * .02f, bottom, z), glass[r.Next(glass.Length)], new[] { 0xf0e6cc, 0x1a1a1c, 0xc8a040 }[r.Next(3)], new[] { 0xc8a040, 0x1a1a1c, 0xb01c24 }[r.Next(3)], 1.15f + (float)r.NextDouble() * .3f);
            }
            // Ön tezgâh.
            float cx = x1 - 1.42f;
            StreetKit.Piece(core, P(cx, Y, z0 + 1.15f), P(cx + .42f, Y + 1.03f, z1), wood, 1, true, "İçki tezgâhı");
            StreetKit.Piece(core, P(cx - .06f, Y + 1.03f, z0 + 1.1f), P(cx + .46f, Y + 1.08f, z1 + .05f), Marble, 1.7f, true, "Tezgâh üstü");
            int n = 3;
            for (int i = 0; i < n; i++)
            {
                float w = (z1 - z0 - 1.15f) / n, c = z0 + 1.15f + w * (i + .5f);
                var q = Group(core, "Kapitone", P(cx - .002f, Y + .54f, c), -90);
                Quilt(q, Vector3.zero, 0, w - .06f, .76f, 0x5a1420);
            }
            Put(core, "Ayaklık", Tube(new[] { P(cx - .14f, Y + .2f, z0 + 1.2f), P(cx - .14f, Y + .2f, z1 - .05f) }, .018f, 9), Brass);
            // Fiş kasası.
            StreetKit.Piece(core, P(cx, Y, z0), P(x1, Y + 1.03f, z0 + 1.1f), wood, 1, true, "Fiş kasası");
            StreetKit.Piece(core, P(cx - .05f, Y + 1.03f, z0), P(x1, Y + 1.08f, z0 + 1.12f), Marble, 1.7f, true, "Kasa üstü");
            foreach (var (a, b, along) in new[] { (z0 + .03f, z0 + 1.08f, false), (cx + .06f, x1 - .03f, true) })
            {
                int bars = Mathf.RoundToInt((b - a) / .11f);
                for (int i = 0; i <= bars; i++)
                {
                    float t = Mathf.Lerp(a, b, (float)i / bars);
                    if (!along && i is 4 or 5) continue; // para uzatılan aralık
                    var foot = along ? P(t, Y + 1.08f, z0 + 1.06f) : P(cx + .04f, Y + 1.08f, t);
                    Put(core, "Parmaklık", Tube(new[] { foot, foot + Vector3.up * 1.12f }, .009f, 6), Brass);
                }
                foreach (float y in new[] { 1.62f, 2.2f }) Line(core, along ? P(a, Y + y, z0 + 1.06f) : P(cx + .04f, Y + y, a), along ? P(b, Y + y, z0 + 1.06f) : P(cx + .04f, Y + y, b), .022f, 0xb98d45);
            }
            var plate = Group(core, "Kasa levhası", P(cx + .02f, Y + 2.36f, z0 + .55f), -90);
            Soft(plate, Vector3.zero, P(.72f, .2f, .03f), .01f, Finish(0x5a1420, .5f));
            Soft(plate, P(0, 0, .004f), P(.67f, .15f, .03f), .008f, Finish(0x24100c, .5f));
            StreetKit.Sign(plate, "FİŞ KASASI", P(0, 0, .021f), .085f, new Color(1, .84f, .5f), 180);
            for (int i = 0; i < 5; i++) for (int k = 0; k < 6 + i % 3 * 3; k++) Disc(core, P(cx + .30f + i % 2 * .06f, Y + 1.086f + k * .012f, z0 + .22f + i * .15f), .052f, .011f, new[] { 0xb01c28, 0x1c4a9a, 0x1f6a3c, 0x1a1a1c, 0xd8b050 }[i]);
            moving.Add(Lamp(core, P(x1 - .75f, Y + 2.35f, z0 + 1.7f), 1.7f, new Color(1, .74f, .42f), 3.4f).transform);
        }

        // ---------- Duyuru tahtası ----------

        // Kapının yanındaki camlı pano: bu akşamki maç ve turnuva.
        void Notice(Transform g)
        {
            float x = (R + .2f + Wing) / 2;
            var frame = Finish(0x2a1a10, .5f);
            Soft(g, P(x, 1.62f, .05f), P(1.04f, 1.42f, .07f), .014f, frame);
            Soft(g, P(x, 1.62f, .074f), P(.92f, 1.30f, .04f), .006f, Finish(0x1c2a24, .2f));
            Soft(g, P(x, 2.38f, .10f), P(1.16f, .07f, .18f), .012f, frame);
            notice = new TextMesh[5];
            System.Array.Fill(shrink, 1);
            var gold = new Color(1, .84f, .46f);
            var chalk = new Color(.94f, .93f, .86f);
            for (int i = 0; i < 5; i++) notice[i] = StreetKit.Sign(g, "", P(x, 2.10f - i * .24f, .097f), i % 2 == 0 ? .125f : .10f, i % 2 == 0 ? gold : chalk, 180);
            RefreshNotice();
        }

        void RefreshNotice()
        {
            if (notice == null || !notice[0]) return;
            var lines = new string[] { "", "", "", "", "" };
            int n = 0;
            void Say(string head, string body) { if (n > 3) return; lines[n++] = head; lines[n++] = body; }
            var match = Tonight();
            if (match != null) Say(match, tonight);
            if (V.CupOn || V.CupPlanned) Say(V.CupPlanned ? "TURNUVA 20:00" : "TURNUVA SÜRÜYOR", Okey.Core.RoomRules.GameNames[V.D.cup.game] + (V.D.cup.fee > 0 ? $", {Interface.Cash(V.D.cup.fee)}" : ""));
            if (n == 0) { lines[1] = V.Name.Split(' ')[0].ToUpper(ScreenKit.Turkish); lines[2] = "Çay demli, oyun hazır"; }
            lines[4] = n == 4 ? "" : V.D.open ? "AÇIĞIZ" : "KAPALIYIZ";
            for (int i = 0; i < 5; i++) if (notice[i].text != (lines[i] = Lang.T(lines[i])))
            {
                // Uzun satır panoya sığacak kadar küçülür.
                notice[i].transform.localScale *= 1 / shrink[i];
                notice[i].text = lines[i];
                float w = notice[i].GetComponent<Renderer>().localBounds.size.x * notice[i].transform.localScale.x;
                shrink[i] = w > .84f ? .84f / w : 1;
                notice[i].transform.localScale *= shrink[i];
            }
        }

        readonly float[] shrink = { 1, 1, 1, 1, 1 };
        string tonight;
        string Tonight()
        {
            foreach (var m in MatchDay.From(CareerMode.State.Data.day, 1))
            {
                if (!V.HasRight(m.Id) || D.clock > m.Starts + MatchDay.Length) continue;
                tonight = m.Title;
                return V.Airing != null ? "MAÇ YAYINDA" : $"MAÇ {m.Minute / 60}:{m.Minute % 60:00}";
            }
            return null;
        }
    }

    // Gizli kapı: kitaplık menteşesinden odaya döner. Bir süre kimse yaklaşmazsa kendiliğinden kapanır.
    internal sealed class SecretDoor : MonoBehaviour
    {
        float angle, goal, idle;
        AudioSource sound;
        internal bool Open => goal > 0;
        internal HouseInteractable Act { get; private set; }

        internal void Bind(Transform body, Vector3 center, Vector3 size)
        {
            var box = body.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = center;
            box.size = size;
            Act = body.gameObject.AddComponent<HouseInteractable>();
            Act.DynamicPrompt = () => Open ? "Kitaplığı kapat" : "Kitaplığı çek";
            Act.Use = () => Swing(!Open);
        }

        internal void Swing(bool open)
        {
            goal = open ? 94 : 0;
            idle = 0;
            sound ??= HouseSounds.Source(transform);
            HouseSounds.Play(sound, HouseSounds.Cue.Creak, .34f);
        }

        internal void Snap(bool open) { goal = angle = open ? 94 : 0; transform.localRotation = Quaternion.Euler(0, angle, 0); Physics.SyncTransforms(); }

        void Update()
        {
            if (!Mathf.Approximately(angle, goal))
            {
                angle = Mathf.MoveTowards(angle, goal, Time.deltaTime * (30 + 80 * Mathf.Sin(Mathf.PI * Mathf.Clamp(angle / 94, .08f, .92f))));
                transform.localRotation = Quaternion.Euler(0, angle, 0);
            }
            if (goal == 0 || !HouseMode.Eye || CareerMode.AtTable) return;
            var eye = transform.parent.InverseTransformPoint(HouseMode.Eye.transform.position);
            bool near = (new Vector2(eye.x + 6.4f, eye.z + 7.3f)).magnitude < 2.4f && Mathf.Abs(eye.y - 1.6f) < 1.4f;
            idle = near ? 0 : idle + Time.deltaTime;
            if (idle > 5) Swing(false);
        }
    }
}
