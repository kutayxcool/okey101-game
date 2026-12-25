using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Sokağa bakan yüz: cephe kaplaması, vitrinler, tabela, kapı; içeriden perdeler.
    internal sealed partial class OwnShop
    {
        const int Out = StreetBuilder.Outside;
        internal AutoDoor Door { get; private set; }
        internal FlipSign Plate { get; private set; }
        readonly List<Light> night = new();       // yalnız karanlıkta yanan dış ışıklar
        readonly List<Light> day = new();         // vitrinlerden giren gün ışığı
        readonly List<(TextMesh text, float shade)> letters = new();

        float FrontFrom => Cafe ? -Wing : Side ? -lot.width / 2 : S - .2f;
        float FrontTo => Cafe ? Wing : R + .2f;

        // ---------- Cephe ----------

        static readonly int[] trims = { 0xa39477, 0xf4eee0, 0, 0xd8ccb4, 0xf0ece0, 0xe0d4bc };

        void Front(Face f)
        {
            int style = Style(DecorFace.Front);
            const DecorFace F = DecorFace.Front;
            var g = f.Root;
            float a = FrontFrom, b = FrontTo, top = Cafe ? 4.42f : Upstairs ? 6.72f : Upper + .02f;
            var (name, tile) = style switch { 0 => ("eski sıva", 2.6f), 2 => ("cephe tahta", 1.1f), 3 => ("taş", 1.7f), 4 => ("çini", 1.0f), 5 => ("tuğla", .86f), _ => ("sıva", 2.6f) };
            var skin = Paint(f, F, name, style == 4 ? 3 : 1).M;
            var trim = style == 2 ? Paint(f, F, "düz", 1, .45f).M : Finish(trims[style], .22f);
            var holes = new List<(float, float, float, float)>(doorAndWindows);
            if (Upstairs) holes.AddRange(upperWindows);
            Wall(g, true, -.01f, a, b, 0, top, .06f, skin, tile, "Cephe", holes.ToArray());
            void Bar(float x0, float x1, float y0, float y1, float proud, Material m) => StreetKit.Piece(g, P(x0, y0, .0f), P(x1, y1, .02f + proud), m, 1.2f, false, "Söve");

            // Su basman, köşe sütunları, saçak pervazı.
            var stone = Finish(style == 2 ? 0x2c241c : 0x5a5248, .2f);
            foreach (var (p0, p1) in new[] { (a, DoorX - .8f), (DoorX + .8f, b) }) Bar(p0, p1, 0, .32f, .03f, stone);
            var pillars = new List<float> { a, b - .26f };
            // Geniş cephede vitrin aralarına ve kapının iki yanına da sütun gelir.
            if (Cafe) { pillars.Add(R - .10f); for (int i = 1; i + 1 < doorAndWindows.Length; i++) pillars.Add((doorAndWindows[i].b + doorAndWindows[i + 1].a) / 2 - .13f); }
            foreach (float x in pillars)
            {
                Bar(x, x + .26f, .32f, top - .1f, .05f, trim);
                Bar(x - .02f, x + .28f, .32f, .46f, .075f, trim);
                Bar(x - .02f, x + .28f, 2.62f, 2.72f, .075f, trim);
            }
            foreach (var (y0, y1, proud) in new[] { (3.40f, 3.46f, .06f), (3.46f, 3.54f, .12f), (3.54f, 3.59f, .16f) }) Bar(a - .04f, b + .04f, y0, y1, proud, trim);
            if (Cafe) Crest(g, trim, pillars);
            // Vitrinlerin ve kapının söveleri.
            foreach (var (h0, h1, lo, hi) in holes)
            {
                bool door = lo < .1f, stoneArch = style is 3 or 5;
                float e = .09f;
                foreach (var (x0, x1) in new[] { (h0 - e, h0), (h1, h1 + e) }) Bar(x0, x1, door ? 0 : lo - .02f, hi, .035f, trim);
                Bar(h0 - e, h1 + e, hi, hi + (stoneArch ? .06f : .055f), .045f, trim);
                if (!door)
                {
                    Bar(h0 - e - .04f, h1 + e + .04f, lo - .08f, lo, .10f, trim);
                    // Vitrin altı tablaları.
                    if (style == 2 && lo < 1)
                    {
                        int n = Mathf.Max(2, Mathf.RoundToInt((h1 - h0) / .8f));
                        for (int i = 0; i < n; i++) Soft(g, P(h0 + (h1 - h0) * (i + .5f) / n, .42f, .028f), P((h1 - h0) / n - .12f, .16f, .03f), .01f, trim);
                    }
                }
                if (stoneArch) Bar((h0 + h1) / 2 - .09f, (h0 + h1) / 2 + .09f, hi - .02f, hi + .09f, .07f, trim);
            }
            if (style == 0)
            {
                // Dökülmüş sıva: altından tuğla görünen yamalar.
                var r = new System.Random(D.shop + 4);
                for (int i = 0; i < 7; i++)
                {
                    float x = Mathf.Lerp(a + .5f, b - .5f, (float)r.NextDouble()), y = i < 4 ? .38f + (float)r.NextDouble() * .15f : Upper - .22f;
                    if (Mathf.Abs(x - DoorX) < 1) continue;
                    StreetKit.Piece(g, P(x - .2f, y - .06f, .0f), P(x + .16f, y + .07f, .0225f), StreetKit.Brick, 1.6f, false, "Dökük sıva");
                }
            }
            // Kapının iki yanında fenerler.
            foreach (float x in new[] { DoorX + 1.02f }) Lantern(g, P(x, 2.16f, .02f));
            if (Side) Lantern(g, P(S - .28f, 2.16f, .02f));
            if (Cafe) { Lantern(g, P(-6.9f, 2.16f, .02f)); Notice(g); }
        }

        // Damın ortasında kabartma alınlık: kuruluş yılı ve iki yanında kıvrımlar.
        void Crest(Transform g, Material trim, List<float> pillars)
        {
            // Sütun aralarında ince çerçeveler.
            var stops = new List<float>(pillars);
            stops.Sort();
            for (int i = 0; i + 1 < stops.Count; i++)
            {
                float x0 = stops[i] + .26f + .16f, x1 = stops[i + 1] - .16f;
                if (x0 < 2.15f && x1 > -2.15f) { if (x1 > 2.15f) x0 = Mathf.Max(x0, 2.2f); else if (x0 < -2.15f) x1 = Mathf.Min(x1, -2.2f); else continue; }
                if (x1 - x0 < .5f) continue;
                const float Lo = 3.74f, Hi = 4.26f, W = .045f;
                foreach (float y in new[] { Lo, Hi - W }) Soft(g, P((x0 + x1) / 2, y + W / 2, .032f), P(x1 - x0, W, .045f), .008f, trim);
                foreach (float x in new[] { x0, x1 - W }) Soft(g, P(x + W / 2, (Lo + Hi) / 2, .032f), P(W, Hi - Lo, .044f), .008f, trim);
                var q = Soft(g, P((x0 + x1) / 2, (Lo + Hi) / 2, .028f), P(.17f, .17f, .04f), .01f, trim);
                q.localEulerAngles = P(0, 0, 45);
            }
            Soft(g, P(0, 4.10f, .05f), P(2.5f, .52f, .10f), .02f, trim);
            Soft(g, P(0, 4.10f, .075f), P(2.3f, .36f, .09f), .012f, Finish(0x4a4236, .25f));
            var tm = StreetKit.Sign(g, "MEYDAN  ·  1928", P(0, 4.10f, .123f), .22f, new Color(.95f, .84f, .58f), 180);
            tm.font = Serif;
            tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(Serif);
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Kıvrım", Tube(Smooth(6, P(s * 1.28f, 3.90f, .06f), P(s * 1.72f, 3.94f, .06f), P(s * 1.98f, 4.12f, .06f), P(s * 1.82f, 4.26f, .06f), P(s * 1.66f, 4.14f, .06f), P(s * 1.78f, 4.06f, .06f)), .035f, 8), trim);
            }
        }

        void Lantern(Transform g, Vector3 at)
        {
            var iron = Finish(0x1c1c1e, .45f, .2f);
            Soft(g, at + P(0, .02f, .012f), P(.09f, .26f, .024f), .008f, iron);
            Put(g, "Kol", Tube(Smooth(5, at + P(0, .06f, .02f), at + P(0, .16f, .09f), at + P(0, .13f, .18f), at + P(0, .06f, .19f)), .009f, 7), iron);
            Put(g, "Şapka", lanternCap = lanternCap ? lanternCap : Turned(new Vector2(0, 60), new Vector2(10, 58), new Vector2(18, 40), new Vector2(82, 0), new Vector2(0, 0)), iron, at + P(0, 0, .19f));
            Put(g, "Cam", lanternGlass = lanternGlass ? lanternGlass : Turned(new Vector2(0, 0), new Vector2(62, 0), new Vector2(48, -150), new Vector2(0, -150)), Dark ? Finish(0xd8d0b8, .8f) : Shapes.Paint(0xffd890, true), at + P(0, 0, .19f));
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0); Line(g, at + P(0, 0, .19f) + q * P(0, 0, .064f), at + P(0, -.15f, .19f) + q * P(0, 0, .05f), .008f, 0x1c1c1e); }
            Disc(g, at + P(0, -.157f, .19f), .11f, .014f, 0x1c1c1e);
        }
        static Mesh lanternCap, lanternGlass;

        // Vitrin camı ve doğraması; taşıyıcıyla birlikte kurulur.
        void Glazing()
        {
            var wood = Finish(0x3c2616, .5f);
            var glass = Bootstrap.Current.glass;
            void Pane(float x0, float x1, float y0, float y1, float rail)
            {
                var g = Root(core, "Vitrin");
                void Bar(float a, float b, float lo, float hi, float z0 = -.17f, float z1 = -.07f) => StreetKit.Piece(g, P(a, lo, z0), P(b, hi, z1), wood, 1, false, "Doğrama");
                const float W = .07f;
                Bar(x0, x0 + W, y0, y1); Bar(x1 - W, x1, y0, y1); Bar(x0, x1, y0, y0 + W); Bar(x0, x1, y1 - W, y1);
                int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 1.35f));
                for (int i = 1; i < n; i++) { float x = Mathf.Lerp(x0, x1, (float)i / n); Bar(x - .025f, x + .025f, y0, y1, -.15f, -.09f); }
                if (rail > 0) Bar(x0, x1, y1 - rail - .025f, y1 - rail + .025f, -.15f, -.09f);
                // İçeride pervaz ve denizlik.
                foreach (var (a, b) in new[] { (x0 - .07f, x0), (x1, x1 + .07f) }) StreetKit.Piece(g, P(a, y0 - .05f, Inner - .022f), P(b, y1 + .07f, Inner + .01f), wood, 1, false, "Pervaz");
                StreetKit.Piece(g, P(x0 - .07f, y1, Inner - .022f), P(x1 + .07f, y1 + .07f, Inner + .01f), wood, 1, false, "Pervaz");
                StreetKit.Piece(g, P(x0 - .10f, y0 - .05f, Inner - .10f), P(x1 + .10f, y0, -.17f), wood, 1, false, "Denizlik");
                foreach (var (a, b) in new[] { (x0 - .002f, x0 + .004f), (x1 - .004f, x1 + .002f) }) StreetKit.Piece(g, P(a, y0, Inner), P(b, y1, -.02f), Finish(0xe6dec8, .2f), 1, false, "Söve içi");
                StreetKit.Piece(g, P(x0, y1 - .004f, Inner), P(x1, y1 + .002f, -.02f), Finish(0xe6dec8, .2f), 1, false, "Söve içi");
                var c = P((x0 + x1) / 2, (y0 + y1) / 2, -.12f);
                if (glass) { var pane = Block(g, c, P(x1 - x0 - W, y1 - y0 - W, .01f), glass, 0x2d3440); moving.Add(pane); }
                StreetKit.Blocker(g, c, P(x1 - x0, y1 - y0, .1f));
            }
            foreach (var (a, b, lo, hi) in doorAndWindows) if (lo > .1f) Pane(a, b, lo, hi, .5f);
            if (Upstairs) foreach (var (a, b, lo, hi) in upperWindows) Pane(a, b, lo, hi, .45f);
            Entry(wood, glass);
        }

        void Entry(Material wood, Material glass)
        {
            var g = Root(core, "Kapı yeri");
            void Bar(float a, float b, float lo, float hi, float z0, float z1, Material m) => StreetKit.Piece(g, P(DoorX + a, lo, z0), P(DoorX + b, hi, z1), m, 1, true, "Kasa");
            foreach (var (a, b) in new[] { (-.8f, -.66f), (.66f, .8f) }) Bar(a, b, 0, 2.6f, -.28f, -.03f, wood);
            Bar(-.8f, .8f, 2.13f, 2.21f, -.28f, -.03f, wood);
            Bar(-.8f, .8f, 2.52f, 2.6f, -.28f, -.03f, wood);
            foreach (float x in new[] { -.22f, .22f }) Bar(x - .02f, x + .02f, 2.2f, 2.53f, -.18f, -.12f, wood);
            if (glass) moving.Add(Block(g, P(DoorX, 2.365f, -.15f), P(1.32f, .32f, .01f), glass, 0x2d3440));
            StreetKit.Piece(g, P(DoorX - .66f, 0, -.28f), P(DoorX + .66f, .012f, .02f), Finish(0xa8843c, .6f, .3f), 1, false, "Eşik");
            foreach (var (a, b) in new[] { (-.87f, -.8f), (.8f, .87f) }) Bar(a, b, 0, 2.67f, Inner - .022f, Inner + .01f, wood);
            Bar(-.87f, .87f, 2.6f, 2.67f, Inner - .022f, Inner + .01f, wood);
            // Paspas.
            Soft(g, P(DoorX, .008f, Inner - .62f), P(1.1f, .014f, .62f), .006f, Finish(0x3a3024, .05f));

            var frame = Group(core, "Kendi kapımız", P(DoorX, 0, -.155f), 180);
            moving.Add(frame);
            Door = frame.gameObject.AddComponent<AutoDoor>();
            Door.Left = Leaf(frame, -1, glass);
            Door.Right = Leaf(frame, 1, glass);

            // Kapının yanındaki levha: iki yüzü "AÇIK" ve "KAPALI".
            var spot = Root(core, "Levha", P(DoorX - .925f, 0, 0));
            moving.Add(spot);
            Plate = spot.gameObject.AddComponent<FlipSign>();
            Plate.Make(new[] { P(0, 1.55f, .075f), P(0, 1.55f, Inner - .05f) });
            Plate.Snap(D.open);
        }

        // Kanat menteşeden (x = ∓.655) ortaya uzanır.
        static Transform Leaf(Transform frame, int side, Material glass)
        {
            var hinge = Root(frame, side < 0 ? "Sol menteşe" : "Sağ menteşe", P(.655f * side, 0, 0));
            var leaf = Root(hinge, "Kanat", P(-.328f * side, 0, 0));
            var wood = Finish(0x4e3018, .55f);
            void Rail(float x, float y, float w, float h) { Soft(leaf, P(x, y, 0), P(w, h, .052f), .008f, wood); }
            Rail(0, .19f, .64f, .36f);
            Rail(0, 2.02f, .64f, .19f);
            Rail(-.277f, 1.14f, .086f, 1.72f);
            Rail(.277f, 1.14f, .086f, 1.72f);
            Rail(0, .98f, .5f, .07f);
            foreach (int z in new[] { -1, 1 })
            {
                Soft(leaf, P(0, .19f, z * .027f), P(.42f, .2f, .012f), .005f, wood);
                Put(leaf, "Kol", Tube(Smooth(4, P(-.277f * side, .86f, z * .026f), P(-.277f * side, .90f, z * .065f), P(-.277f * side, 1.10f, z * .07f), P(-.277f * side, 1.30f, z * .065f), P(-.277f * side, 1.34f, z * .026f)), .011f, 8), Gold);
            }
            Weld(leaf, 0);
            if (glass) Block(leaf, P(0, 1.14f, 0), P(.5f, 1.7f, .008f), glass, 0x2d3440);
            StreetKit.Blocker(leaf, P(0, 1.06f, 0), P(.645f, 2.1f, .05f));
            return hinge;
        }

        // ---------- Tabela ----------

        static Font serif, round;
        internal static Font Serif => serif ? serif : serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Arial" }, 96);
        internal static Font RoundFont => round ? round : round = Font.CreateDynamicFontFromOSFont(new[] { "Arial Rounded MT Bold", "Trebuchet MS", "Arial" }, 96);

        internal static string Loud(string s) => s.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();

        void SignBoard(Face f)
        {
            letters.Clear();
            int style = Style(DecorFace.Sign);
            const DecorFace B = DecorFace.Sign;
            var g = f.Root;
            float a = Cafe ? -4.7f : FrontFrom + .34f, b = Cafe ? 4.7f : Mathf.Min(FrontTo - .34f, a + 9), y = 3.06f, h = .54f, mid = (a + b) / 2, w = b - a;
            string title = Loud(V.Name);
            var ink = Dye.Rgb(Hue2(B));
            void Text(float dx, float dy, float z, float shade, Font font, float alpha = 1)
            {
                var tm = StreetKit.Sign(g, title, P(mid + dx, y + dy, z), .3f, Shade(ink, shade, alpha), 180);
                if (font)
                {
                    tm.font = font;
                    tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
                    tm.fontSize = 96;
                    tm.characterSize = .3f * 10 / 96;
                }
                // Uzun isim tabelaya sığacak kadar daralır.
                var box = tm.GetComponent<MeshRenderer>().bounds.size;
                float wide = Mathf.Max(box.x, box.z); // cephe dünyada X ya da Z boyunca uzanır
                if (wide > w - .5f) tm.characterSize *= (w - .5f) / wide;
                letters.Add((tm, alpha < 1 ? -alpha : shade));
            }
            switch (style)
            {
                case 0:
                {
                    var board = Paint(f, B, "düz", 1, .25f).M;
                    Soft(g, P(mid, y, .06f), P(w, h, .06f), .012f, Finish(0x3a2a1c, .3f));
                    Soft(g, P(mid, y, .078f), P(w - .07f, h - .07f, .04f), .006f, board);
                    Text(.008f, -.010f, .1005f, .25f, Serif);
                    Text(0, 0, .102f, 1, Serif);
                    break;
                }
                case 1:
                {
                    var box = Dark ? Paint(f, B, "düz", 1, .5f) : Paint(f, B, "düz", 1, glow: 1.08f);
                    Soft(g, P(mid, y, .11f), P(w, h, .18f), .02f, Finish(0xb8bec4, .75f, .5f));
                    Soft(g, P(mid, y, .185f), P(w - .06f, h - .06f, .04f), .008f, box.M);
                    Text(0, 0, .2075f, 1, RoundFont);
                    break;
                }
                case 2:
                {
                    var wood = Paint(f, B, "ahşap", 1).M;
                    StreetKit.Piece(g, P(a, y - h / 2, .03f), P(b, y + h / 2, .095f), wood, 1.1f, false, "Oyma pano");
                    foreach (int s in new[] { -1, 1 })
                    {
                        Soft(g, P(mid, y + s * (h / 2 - .015f), .075f), P(w + .03f, .05f, .10f), .016f, wood);
                        Soft(g, P(mid + s * (w / 2 - .015f), y, .075f), P(.05f, h, .10f), .016f, wood);
                        // Uçlarda oyma kıvrımlar.
                        foreach (int t in new[] { -1, 1 })
                            Put(g, "Kıvrım", Tube(Smooth(5, P(mid + s * (w / 2 - .07f), y + t * .02f, .1f), P(mid + s * (w / 2 - .12f), y + t * .14f, .1f), P(mid + s * (w / 2 - .22f), y + t * .15f, .1f), P(mid + s * (w / 2 - .22f), y + t * .07f, .1f), P(mid + s * (w / 2 - .17f), y + t * .08f, .1f)), .012f, 7), Gold);
                    }
                    Text(.010f, -.012f, .0965f, .12f, Serif);
                    Text(-.003f, .004f, .0975f, 1.25f, Serif);
                    Text(0, 0, .0985f, 1, Serif);
                    break;
                }
                case 3:
                {
                    Soft(g, P(mid, y, .06f), P(w, h, .07f), .012f, Paint(f, B, "düz", 1, .6f).M);
                    var tube = Dark ? Paint(f, B, "düz", 2, .6f).M : Paint(f, B, "düz", 2, glow: 1.6f).M;
                    var ring = new List<Vector3>();
                    float hx = w / 2 - .06f, hy = h / 2 - .05f;
                    for (int c = 0; c < 4; c++)
                    {
                        int sx = c is 0 or 3 ? 1 : -1, sy = c < 2 ? 1 : -1;
                        for (int i = 0; i <= 5; i++) { float t = (c * 90 + i * 18) * Mathf.Deg2Rad; ring.Add(P(mid + sx * (hx - .07f) + Mathf.Cos(t) * .07f, y + sy * (hy - .07f) + Mathf.Sin(t) * .07f, .112f)); }
                    }
                    Put(g, "Neon", Tube(ring, .0075f, 7, true), tube);
                    if (!Dark) for (int i = 0; i < 10; i++) { float t = i * 36 * Mathf.Deg2Rad; Text(Mathf.Cos(t) * .016f, Mathf.Sin(t) * .016f, .100f + i * .0002f, 1, RoundFont, .10f); }
                    Text(0, 0, .104f, Dark ? .4f : 1.6f, RoundFont);
                    break;
                }
                default:
                {
                    StreetKit.Piece(g, P(a, y - h / 2, .02f), P(b, y + h / 2, .05f), Paint(f, B, "mermer", 1, .8f).M, 2.2f, false, "Taş pano");
                    for (int i = 0; i < 9; i++) Text(0, 0, .055f + i * .004f, .42f, Serif);
                    Text(0, 0, .0925f, 1.05f, Serif);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = Mathf.Lerp(a + .6f, b - .6f, i / 3f);
                        Put(g, "Pirinç kol", Tube(Smooth(4, P(x, y + h / 2 + .05f, .02f), P(x, y + h / 2 + .12f, .16f), P(x, y + h / 2 + .06f, .28f)), .008f, 7), Gold);
                        Soft(g, P(x, y + h / 2 + .04f, .30f), P(.20f, .05f, .06f), .02f, Gold);
                        Block(g, P(x, y + h / 2 + .013f, .30f), P(.16f, .008f, .04f), Shapes.Paint(0xfff0cc, true), 0xfff0cc);
                    }
                    break;
                }
            }
            NightLights(style, mid, w);
        }

        internal static Color Shade(Color c, float k, float alpha = 1)
        {
            if (k > 1) c = Color.Lerp(c, Color.white, (k - 1) * .75f);
            else c *= k;
            c.a = alpha;
            return c;
        }

        void TintSign()
        {
            var ink = Dye.Rgb(Hue2(DecorFace.Sign));
            foreach (var (text, shade) in letters) if (text) text.color = shade < 0 ? Shade(ink, 1, -shade) : Shade(ink, shade);
            foreach (var l in night) if (l && l.name == "Tabela ışığı" && Style(DecorFace.Sign) == 3) l.color = ink;
        }

        void NightLights(int style, float mid, float w)
        {
            foreach (var l in night) if (l) Destroy(l.gameObject);
            night.Clear();
            if (Dark) return;
            var warm = new Color(1, .82f, .55f);
            void Add(Vector3 at, float power, Color c, float range, string name = "Fener ışığı")
            {
                var l = Lamp(transform, at, power, c, range);
                l.name = name;
                l.enabled = false;
                night.Add(l);
            }
            Add(P(DoorX + 1.0f, 1.9f, .75f), 2.2f, warm, 5.5f);
            if (Side) Add(P(S - .28f, 1.9f, .75f), 1.6f, warm, 5);
            if (Cafe) Add(P(-6.9f, 1.9f, .75f), 1.8f, warm, 5);
            if (style == 0) return;
            foreach (float x in new[] { mid - w * .28f, mid + w * .28f })
                Add(P(x, 3.3f, 1.05f), style == 3 ? 1.9f : 1.5f, style switch { 1 => new Color(1, .97f, .90f), 3 => Dye.Rgb(Hue2(DecorFace.Sign)), _ => warm }, 4.5f, "Tabela ışığı");
        }

        void LateUpdate()
        {
            Turning();
            if (Time.frameCount % 20 == 0) foreach (var b in Bodies) if (b) Sun(b.transform);
            float hour = CareerMode.State != null ? CareerMode.State.Data.minute / 60 % 24 : 12;
            bool dark = hour < 7.2f || hour > 17.2f;
            foreach (var l in night) if (l && l.enabled != dark) l.enabled = dark;
            if (Cafe) { Evening(dark && !Dark); Air(); }
            // Gündüz vitrinlerden gün ışığı girer.
            float sun = Mathf.InverseLerp(6.6f, 9, hour) * Mathf.InverseLerp(18.4f, 16, hour);
            if (day.Count == 0 && doorAndWindows != null)
            {
                void Glow(float x, float y) => day.Add(Lamp(transform, P(x, y, -1.15f), 0, new Color(.86f, .93f, 1), 7));
                if (Cafe) { foreach (var (a, b, lo, _) in doorAndWindows) if (lo > .1f) { day.Add(Lamp(transform, P((a + b) / 2, 1.9f, -1.25f), 0, new Color(.90f, .95f, 1), 6.2f)); } }
                else foreach (var (a, b, lo, _) in doorAndWindows) if (lo > .1f) { Glow(a + (b - a) * .25f, 1.9f); Glow(a + (b - a) * .75f, 1.9f); }
                if (Upstairs) foreach (var (a, b, _, _) in upperWindows) Glow((a + b) / 2, Upper + 1.8f);
            }
            foreach (var l in day) { l.intensity = (Cafe ? 3.1f : 2.3f) * sun; l.enabled = sun > .02f; }
        }

        // Kahvehanenin bahçe ve teras ışıkları ile panosu.
        float noticeAt;
        void Evening(bool lit)
        {
            if (dusk && dusk.gameObject.activeSelf != lit) { dusk.gameObject.SetActive(lit); noon.gameObject.SetActive(!lit); }
            if (Time.time < noticeAt) return;
            noticeAt = Time.time + 1;
            RefreshNotice();
        }

        // Dev ekranlar yayındaki maçı ya da bu akşamın duyurusunu gösterir.
        void Air()
        {
            if (!Match) return;
            var on = V.Airing;
            string title = V.Name.Split(' ')[0].ToUpper(ScreenKit.Turkish), note = "";
            if (on == null)
                foreach (var m in Okey.Core.Career.MatchDay.From(CareerMode.State.Data.day, 1))
                    if (V.HasRight(m.Id) && D.clock < m.Starts) { title = m.Title; note = $"Bu akşam {m.Minute / 60}:{m.Minute % 60:00}, burada"; break; }
            if (note == "" && V.CupPlanned) note = Okey.Core.RoomRules.GameNames[V.D.cup.game] + " turnuvası";
            Match.Show(on, V.GoalsHome, V.GoalsAway, on is { } now ? D.clock - now.Starts : 0, title, note);
        }

        /// <summary>Gol: ekran ve salon sevinir. side 0 ev sahibi, 1 konuk.</summary>
        internal void Cheer(int side)
        {
            if (Match) Match.Score(side == 0);
            if (Life) Life.Cheering = Time.time + 6;
            if (KiraathanePeople.Quiet) return;
            roar ??= KiraathanePeople.Source(Root(Live, "Tribün", P(0, 2, -5)).gameObject, 26);
            roar.PlayOneShot(Resources.Load<AudioClip>("Mekan/gol"), .8f * KiraathanePeople.Volume);
        }
        AudioSource roar;

        /// <summary>Verilen noktadakinin baktığı ekran: aynı kattaki.</summary>
        internal MatchScreen ScreenFor(Vector3 at)
        {
            float y = transform.InverseTransformPoint(at).y;
            foreach (var s in Screens) if (s && Mathf.Abs(s.transform.localPosition.y - y - 1.8f) < 1.8f) return s;
            return null;
        }

        // ---------- Perde ----------

        // Kıvrımlı kumaş: üstü y1'de, x0–x1 arasında; bağ > 0 ise orta yerinden kenara toplanır.
        static Mesh Drape(float x0, float x1, float y0, float y1, int pleats, float amp, float tie = 0, bool right = false, float scallop = 0)
        {
            int nx = pleats * 6, ny = 14;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int side = 0; side < 2; side++)
                for (int j = 0; j <= ny; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = (float)i / nx, k = (float)j / ny, w = x1 - x0;
                        float pull = tie * Mathf.Exp(-Mathf.Pow((k - .62f) / .17f, 2)) + tie * .35f * Mathf.SmoothStep(0, 1, (k - .62f) / .3f), x = right ? x1 - w * (1 - u) * (1 - pull) : x0 + w * u * (1 - pull);
                        float z = amp * (.55f + .45f * k) * Mathf.Sin(u * pleats * 2 * Mathf.PI) + amp * .3f * Mathf.Sin(u * pleats * 4.6f + 1);
                        float y = Mathf.Lerp(y1, y0, k) - (j == ny ? scallop * Mathf.Abs(Mathf.Sin(u * pleats * Mathf.PI)) : 0);
                        v.Add(P(x, y, z));
                        uv.Add(new(u * w * 1.3f / .5f, y / .5f));
                    }
            int row = nx + 1, half = row * (ny + 1);
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * row + i;
                    t.AddRange(new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row });
                    t.AddRange(new[] { half + a, half + a + row, half + a + 1, half + a + 1, half + a + row, half + a + row + 1 });
                }
            var m = new Mesh { name = "Perde" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void Curtains(Face f)
        {
            int style = Style(DecorFace.Curtain);
            if (style == 0) return;
            var cloth = Paint(f, DecorFace.Curtain, style == 5 ? "ahşap" : "kumaş", 1, style == 3 ? .22f : -1).M;
            foreach (var (a, b, lo, hi) in doorAndWindows) if (lo > .1f) Curtain(f.Root, style, cloth, a, b, lo, hi, 0);
            if (Upstairs) foreach (var (a, b, lo, hi) in upperWindows) Curtain(f.Root, style, cloth, a, b, lo, hi, Upper);
        }

        /// <summary>
        /// Bir pencerenin perdesi: camın x aralığı ve yüksekliği (lo, hi), kanatların indiği zemin. Duvarın iç yüzü
        /// z = Inner'dadır, oda −z yönündedir.
        /// </summary>
        internal static void Curtain(Transform g, int style, Material cloth, float a, float b, float lo, float hi, float floor)
        {
            const float Z = Inner - .075f;
            float w = b - a, mid = (a + b) / 2;
            void Rod(float y, float x0, float x1, Material m)
            {
                Put(g, "Korniş", Tube(new[] { P(x0, y, Z), P(x1, y, Z) }, .014f, 8), m);
                foreach (float x in new[] { x0, x1 }) Ball(g, P(x, y, Z), Vector3.one * .05f, 0xb98d45).GetComponent<Renderer>().sharedMaterial = m;
                foreach (float x in new[] { x0 + .1f, x1 - .1f }) Block(g, P(x, y, (Z + Inner) / 2), P(.02f, .02f, Inner - Z), m, 0);
            }
            void Panel(float x0, float x1, float y0, float y1, int pleats, float amp, float tie = 0, bool right = false, float scallop = 0) =>
                Put(g, "Perde", Drape(x0, x1, y0, y1, pleats, amp, tie, right, scallop), cloth, P(0, 0, Z));
            switch (style)
            {
                case 1: // yarım dantel: camın alt yarısı, ince çubukta
                {
                    float y = lo + (hi - lo) * .52f;
                    Rod(y + .03f, a, b, Brass);
                    Panel(a + .03f, b - .03f, lo + .05f, y + .05f, Mathf.RoundToInt(w / .13f), .016f, 0, false, .03f);
                    Panel(a + .03f, b - .03f, hi - .26f, hi + .02f, Mathf.RoundToInt(w / .15f), .016f, 0, false, .04f);
                    Rod(hi + .01f, a, b, Brass);
                    break;
                }
                case 2: // keten: iki yanda düz inen
                    Rod(hi + .13f, a - .16f, b + .16f, Finish(0x4a2c18, .5f));
                    Panel(a - .14f, a + w * .17f, floor + .06f, hi + .12f, 5, .032f);
                    Panel(b - w * .17f, b + .14f, floor + .06f, hi + .12f, 5, .032f);
                    break;
                case 3: // kadife: bağlı kanatlar, üstte altın saçaklı pelmet
                    Panel(a - .16f, a + w * .30f, floor + .04f, hi + .14f, 7, .036f, .62f);
                    Panel(b - w * .30f, b + .16f, floor + .04f, hi + .14f, 7, .036f, .62f, true);
                    for (int i = 0; i < Mathf.Max(2, Mathf.RoundToInt(w / .8f)); i++)
                    {
                        int n = Mathf.Max(2, Mathf.RoundToInt(w / .8f));
                        float x0 = a - .16f + (w + .32f) * i / n, x1 = a - .16f + (w + .32f) * (i + 1) / n;
                        Swag(g, x0, x1, hi + .16f, .30f, Z - .055f, cloth);
                    }
                    StreetKit.Piece(g, P(a - .2f, hi + .13f, Z - .085f), P(b + .2f, hi + .21f, Inner), Finish(0x4a2c18, .5f), 1, false, "Pelmet");
                    Put(g, "Pelmet çıtası", Tube(new[] { P(a - .2f, hi + .125f, Z - .085f), P(b + .2f, hi + .125f, Z - .085f) }, .011f, 7), Gold);
                    foreach (var (x, s) in new[] { (a - .16f + (w * .30f + .16f) * .2f, 1), (b + .16f - (w * .30f + .16f) * .2f, -1) })
                    {
                        float y = Mathf.Lerp(hi + .14f, floor + .04f, .62f);
                        Put(g, "Bağ", Tube(Smooth(4, P(x - s * .13f, y + .10f, Inner - .02f), P(x, y - .01f, Z - .055f), P(x + s * .11f, y + .02f, Z - .03f)), .014f, 7), Gold);
                        Put(g, "Püskül", Turned(new Vector2(0, 0), new Vector2(12, -4), new Vector2(17, -24), new Vector2(10, -34), new Vector2(20, -110), new Vector2(0, -112)), Gold, P(x - s * .06f, y + .02f, Z - .07f));
                    }
                    break;
                case 4: // stor: üçte biri inik
                {
                    float y = Mathf.Lerp(hi, lo, .36f);
                    Put(g, "Rulo", Tube(new[] { P(a + .02f, hi + .0f, Z + .02f), P(b - .02f, hi + .0f, Z + .02f) }, .032f, 10), cloth);
                    StreetKit.Piece(g, P(a + .04f, y, Z - .002f), P(b - .04f, hi, Z + .002f), cloth, .5f, false, "Stor");
                    Soft(g, P(mid, y - .01f, Z), P(w - .08f, .028f, .018f), .007f, Finish(0xe8e2d4, .4f));
                    Line(g, P(b - .16f, y - .02f, Z), P(b - .16f, y - .30f, Z), .004f, 0xe8e2d4);
                    Ball(g, P(b - .16f, y - .31f, Z), P(.022f, .04f, .022f), 0xe8e2d4);
                    break;
                }
                default: // ahşap jaluzi
                {
                    float y0 = Mathf.Lerp(hi, lo, .62f);
                    Soft(g, P(mid, hi, Z + .01f), P(w - .02f, .06f, .055f), .012f, cloth);
                    for (float y = hi - .06f; y > y0; y -= .052f)
                    {
                        var slat = StreetKit.Piece(g, P(a + .03f, y - .002f, Z - .022f), P(b - .03f, y + .002f, Z + .022f), cloth, .7f, false, "Çıta");
                        slat.localEulerAngles = P(24, 0, 0);
                    }
                    Soft(g, P(mid, y0 - .01f, Z), P(w - .05f, .025f, .045f), .008f, cloth);
                    int cords = Mathf.Max(2, Mathf.RoundToInt(w / .9f));
                    for (int i = 0; i < cords; i++) { float x = Mathf.Lerp(a + .22f, b - .22f, cords > 1 ? i / (cords - 1f) : 0); Block(g, P(x, (hi + y0) / 2, Z - .024f), P(.022f, hi - y0, .002f), Finish(0xe0d2b0, .1f), 0); }
                    break;
                }
            }
        }

        // Pelmetten sarkan yarım ay kumaş ve altın saçağı.
        static void Swag(Transform g, float x0, float x1, float y, float drop, float z, Material m)
        {
            const int N = 18, K = 8;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            var hem = new List<Vector3>();
            for (int side = 0; side < 2; side++)
                for (int j = 0; j <= K; j++)
                    for (int i = 0; i <= N; i++)
                    {
                        float u = (float)i / N, k = (float)j / K, sag = 4 * u * (1 - u);
                        var p = P(Mathf.Lerp(x0, x1, u), y - k * (.06f + drop * sag), z - .025f * Mathf.Sin(k * 22) * sag - .02f * k);
                        v.Add(p);
                        uv.Add(new(u * 2, k));
                        if (side == 0 && j == K) hem.Add(p);
                    }
            int row = N + 1, half = row * (K + 1);
            for (int j = 0; j < K; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * row + i;
                    t.AddRange(new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row });
                    t.AddRange(new[] { half + a, half + a + row, half + a + 1, half + a + 1, half + a + row, half + a + row + 1 });
                }
            var mesh = new Mesh { name = "Sarkma" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Put(g, "Sarkma", mesh, m);
            Put(g, "Saçak", Ribbon(hem.ConvertAll(p => p + P(0, -.018f, 0)), P(0, .04f, 0)), Gold);
        }
    }

    // Çift kanatlı kapı: biri yaklaşınca ondan uzağa açılır, geçince kapanır.
    internal sealed class AutoDoor : MonoBehaviour
    {
        internal Transform Left, Right;
        internal readonly List<Transform> Walkers = new();  // müşteri ve işçiler; oyuncu ayrıca sayılır
        float angle, goal, hold;
        AudioSource sound;

        void Update()
        {
            if (HouseHud.Frozen || CareerMode.AtTable) return;
            var player = HouseMode.Walker ? HouseMode.Walker.transform : null;
            float near = float.MaxValue, side = 0;
            void See(Transform t, float reach)
            {
                if (!t) return;
                var p = transform.InverseTransformPoint(t.position);
                if (Mathf.Abs(p.y) > 1.6f || Mathf.Abs(p.x) > .95f || Mathf.Abs(p.z) > reach) return;
                if (Mathf.Abs(p.z) < near) { near = Mathf.Abs(p.z); side = p.z; }
            }
            See(player, 1.35f);
            foreach (var w in Walkers) See(w, 1.25f);
            if (near < float.MaxValue)
            {
                hold = .7f;
                if (goal == 0)
                {
                    goal = side < 0 ? 86 : -86; // +: yerel +Z'ye (içeri)
                    sound ??= HouseSounds.Source(transform);
                    HouseSounds.Play(sound, HouseSounds.Cue.Creak, .16f);
                }
            }
            else if ((hold -= Time.deltaTime) <= 0) goal = 0;
            angle = Mathf.MoveTowards(angle, goal, Time.deltaTime * (goal == 0 ? 95 : 210));
            Left.localRotation = Quaternion.Euler(0, -angle, 0);
            Right.localRotation = Quaternion.Euler(0, angle, 0);
        }
    }

    // Kapıdaki levha: çevrilince öbür yüzü görünür.
    internal sealed class FlipSign : MonoBehaviour
    {
        readonly List<Transform> boards = new();
        float at, goal;

        internal void Make(Vector3[] spots)
        {
            for (int i = 0; i < spots.Length; i++)
            {
                var hang = Root(transform, "Askı", spots[i]);
                hang.localRotation = Quaternion.Euler(0, i == 0 ? 0 : 180, 0);
                Line(hang, new(-.085f, .06f, 0), new(0, .15f, -.02f), .004f, 0xd8c8a0);
                Line(hang, new(.085f, .06f, 0), new(0, .15f, -.02f), .004f, 0xd8c8a0);
                Ball(hang, new(0, .15f, -.02f), Vector3.one * .02f, 0xc8a050);
                var b = Root(hang, "Levha");
                foreach (int s in new[] { -1, 1 })
                {
                    bool open = s > 0;
                    Soft(b, new(0, 0, s * .005f), new(.225f, .125f, .009f), .004f, Finish(open ? 0x1f6a3a : 0xa01c22, .5f));
                    Soft(b, new(0, 0, s * .0075f), new(.205f, .105f, .007f), .003f, Finish(0xf6f0e0, .4f));
                    StreetKit.Sign(b, open ? "AÇIK" : "KAPALI", new(0, 0, s * .0125f), open ? .058f : .046f, open ? new Color(.10f, .38f, .20f) : new Color(.62f, .10f, .12f), open ? 180 : 0);
                }
                boards.Add(b);
            }
        }

        internal void Snap(bool open) { at = goal = open ? 0 : 180; Turn(); }
        internal void Show(bool open) => goal = open ? 0 : 180;
        void Turn() { foreach (var b in boards) b.localRotation = Quaternion.Euler(0, at, 0); }

        void Update()
        {
            if (Mathf.Approximately(at, goal)) return;
            at = Mathf.MoveTowards(at, goal, Time.deltaTime * 420);
            Turn();
        }
    }
}
