using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    using Plane = DecorSkin.Plane;

    // Oyuncunun kumarhanesi: Fener Burnu'ndaki deniz sarayı. Köken cephenin ortası, +Z meydana bakar. Orta salon iki kat
    // yüksekliğindedir; iki yanda sütunların taşıdığı asma kat, ortada takımyıldızlı kubbe ve altında yakamoz havuzu.
    // Yüzeyler OwnShop'taki gibi ayrı ayrı kurulur: biçim ve renk oyuncunundur, mimari sabittir.
    internal sealed partial class Palace : MonoBehaviour
    {
        internal const float Side = DecorPlan.HouseSide, Back = DecorPlan.HouseBack, Up = DecorPlan.HouseUp, Low = 4.42f, High = 9.2f,
            Edge = DecorPlan.Balcony, Inner = -.30f, Hole = 6.3f, Bridge = -4.0f, VipHigh = 4.0f;
        internal static readonly Vector3 Heart = new(0, 0, -13.5f);           // kubbenin ve havuzun ortası
        const float Skin = .04f;
        internal const int Rose = 0xc98c66, Night = 0x101a3c, Pearl = 0xf0ebe4;

        internal static Palace Current { get; private set; }

        internal Venue V { get; private set; }
        internal VenueData D => V.D;
        internal DecorPlan Plan { get; private set; }
        internal bool Vip { get; private set; }
        internal bool Gallery { get; private set; }
        internal bool Stage { get; private set; }
        internal Transform Live { get; private set; }
        internal Material Cloth { get; private set; }
        internal Material Trim { get; private set; }
        internal PalaceLife Life;
        internal PalaceShow Show;
        internal readonly List<Light> Lamps = new();
        internal readonly List<DecorBody> Bodies = new();
        Transform core, goods;
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static Material RoseGold => Finish(Rose, .66f, .42f);
        static Material Lacquer => Finish(Night, .92f);

        sealed class Face
        {
            public Transform Root;
            public readonly List<(Dye dye, int which)> Paints = new();
        }
        readonly Face[] faces = new Face[DecorShop.FaceCount];

        internal static Palace Open(Venue v)
        {
            var g = Group(Fener.Root, "Kendi kumarhanemiz", Vector3.zero);
            var p = g.gameObject.AddComponent<Palace>();
            p.V = v;
            p.Live = Root(g, "Canlı");
            Current = p;
            p.Rebuild();
            return p;
        }

        internal Vector3 Local(Vector3 p) => transform.InverseTransformPoint(HouseMode.Root.TransformPoint(p));
        internal static bool Holds(Vector3 p) => Current && Current.In(Current.Local(p));
        /// <summary>İçerisi ya da kapının önündeki avlu: patron oradayken olaylar gözünün önünde geçer.</summary>
        internal static bool Grounds(Vector3 p)
        {
            if (!Current) return false;
            var k = Current.Local(p);
            return Current.In(k) || k.y is > -1 and < 12 && Mathf.Abs(k.x) < 28 && k.z is > -36 and < 16;
        }
        internal bool In(Vector3 k) => k.z < -.1f && k.y is > -.5f and < 12 && (Mathf.Abs(k.x) < 17.6f && k.z > -34.6f || Vip && k.x < -17 && k.x > DecorPlan.VipLeft - .3f && k.z < DecorPlan.VipFront + .3f && k.z > DecorPlan.VipBack - .3f);

        /// <summary>Binayı baştan kurar: ilk açılışta, büyüyünce, donanım gelince.</summary>
        internal void Rebuild()
        {
            if (Fener.Closed) Fener.Closed.gameObject.SetActive(false);
            Vip = V.Grown(Venue.VipGrow);
            Gallery = V.Grown(Venue.GalleryGrow);
            Stage = V.Grown(Venue.StageGrow);
            Plan = DecorPlan.Of(D);
            if (core) Destroy(core.gameObject);
            if (night) Destroy(night.gameObject);
            core = Root(transform, "Yapı");
            night = Root(Fener.Lamps, "Saray ışıkları");
            var outer = Root(core, "Dış yapı");
            Moving.Clear();
            Moving.Add(outer);
            Outside(outer, night, Vip);
            WindowGlow(night, Vip);
            Weld(outer, 13);
            StreetBuilder.SetLayer(outer, StreetBuilder.Outside);
            StreetBuilder.SetLayer(night, StreetBuilder.Outside);
            Shell();
            Balcony();
            Dome();
            Pool();
            Cage();
            Booth();
            Cocktails();
            if (Stage) Theatre();
            if (Vip) Wing();
            Doors();
            Weld(core, 5, Moving.ToArray());
            for (int f = 0; f < DecorShop.FaceCount; f++) Build((DecorFace)f);
            Mirror();
            Furnish();
        }
        internal readonly List<Transform> Moving = new();
        Transform night;                                   // yalnız geceleri yanan dış ışıklar

        // ---------- Eşya ----------

        internal void Furnish()
        {
            if (goods) Destroy(goods.gameObject);
            Bodies.Clear();
            goods = Root(transform, "Eşya");
            foreach (var item in D.decor.items) Add(item);
        }

        internal DecorBody Add(DecorItem item)
        {
            var body = DecorBody.Make(goods, item);
            body.transform.localPosition = P(item.x, item.level * Up + item.y, item.z);
            body.transform.localRotation = Quaternion.Euler(0, item.yaw, 0);
            HandmadeCase.Begin(body, V);
            Bodies.Add(body);
            return body;
        }

        internal void Remove(DecorBody body) { Bodies.Remove(body); Destroy(body.gameObject); }

        // ---------- Taşıyıcı ----------

        const float Outer = 18, Behind = -28, Roof = 10.4f;
        static readonly (float, float, float, float)[] none = System.Array.Empty<(float, float, float, float)>();
        (float, float, float, float)[] Door => new[] { (-2.4f, 2.4f, 0f, 3.5f) };
        (float, float, float, float)[] Arch => Vip ? new[] { (DecorPlan.VipDoor - 1.3f, DecorPlan.VipDoor + 1.3f, 0f, 3.4f) } : none;
        (float, float, float, float)[] Opening => Stage ? new[] { (-DecorPlan.StageHalf, DecorPlan.StageHalf, 0f, 6.8f) } : none;

        void Mass(float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool outside = false)
        {
            var t = StreetKit.Piece(core, P(x0, y0, z0), P(x1, y1, z1), m, 3.2f, true, "Gövde");
            if (outside) t.gameObject.Layer(StreetBuilder.Outside);
        }

        void Shell()
        {
            var body = Finish(0x8a8478, .1f);
            StreetKit.Piece(core, P(-Outer, -.4f, Behind), P(Outer, -.03f, -.02f), body, 3, true, "Temel");
            Wall(core, true, -.15f, -Outer, Outer, 0, Roof, .22f, body, 3.2f, "Ön duvar", Door);
            Mass(Side + Skin, Outer, 0, Roof, Behind, -.27f, body);
            // Sol duvar: VIP kanadı açılınca kemerli geçit.
            Wall(core, false, -(Side + Skin + Outer) / 2, Behind, -.27f, 0, Roof, Outer - Side - Skin, body, 3.2f, "Yan duvar", Arch);
            Wall(core, true, (Back - Skin + Behind) / 2, -Side - Skin, Side + Skin, 0, Roof, Back - Skin - Behind, body, 3.2f, "Arka duvar", Opening);

            // Salonun sabit halıları: kapıdan havuza yol, havuzun çevresinde halka.
            foreach (var (x0, x1, z0, z1) in new[] { (-1.5f, 1.5f, -10.1f, -.4f) })
            {
                Floor(core, x0, x1, z0, z1, .014f, .012f, Carpet, 2.2f, "Yol halısı");
                foreach (float x in new[] { x0, x1 }) StreetKit.Piece(core, P(x - .03f, 0, z0), P(x + .03f, .020f, z1), RoseGold, 1, false, "Halı kenarı");
            }
            RiskRich.Round(core, Heart + Vector3.up * .016f, 3.75f, Carpet, 2.2f);
            Put(core, "Bordür", Tube(RiskRich.Hoop(Heart + Vector3.up * .012f, 3.75f), .026f, 6, true), RoseGold);
            // Sütunlar iki kat boyunca yükselir.
            foreach (float z in DecorPlan.HousePillars) foreach (int s in new[] { -1, 1 }) Pillar(P(s * Edge, 0, z), High);
        }

        // Gece mavisi halı: gül altını dalgalar ve serpilmiş yıldızlar.
        static Material carpet;
        internal static Material Carpet => carpet ? carpet : carpet = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float wave = v * 6 + .32f * Mathf.Sin(u * 4 * Mathf.PI) + .10f * Mathf.Sin(u * 10 * Mathf.PI + 1);
            float f = Mathf.Repeat(wave, 1);
            var c = Color.Lerp(new Color(.060f, .095f, .27f), new Color(.105f, .165f, .42f), f);
            if (f < .055f) c = Color.Lerp(c, new Color(.72f, .48f, .34f), .75f);
            else if (f is > .10f and < .125f) c = Color.Lerp(c, new Color(.72f, .48f, .34f), .32f);
            // Her karede bir küçük dört kollu yıldız.
            float sx = Mathf.Repeat(u * 8, 1) - .5f, sy = Mathf.Repeat(v * 6 + .32f * Mathf.Sin((Mathf.Floor(u * 8) + .5f) / 8 * 4 * Mathf.PI), 1) - .56f;
            float star = Mathf.Abs(sx) * Mathf.Abs(sy) * 90 + (Mathf.Abs(sx) + Mathf.Abs(sy)) * 5.2f;
            if (star < .55f) c = new Color(.80f, .62f, .46f);
            return c * (.86f + .14f * Mathf.PerlinNoise(x * .35f, y * .35f));
        }), .06f);

        static Mesh shaft;
        // Beyaz mermer gövdeli, gül altını başlıklı yivli sütun.
        void Pillar(Vector3 foot, float h)
        {
            if (!shaft)
            {
                var o = new List<Vector2>();
                for (int i = 0; i < 96; i++) { float a = i * Mathf.PI / 48, r = .335f - .020f * Mathf.Abs(Mathf.Sin(a * 8)); o.Add(new(r * Mathf.Cos(a), r * Mathf.Sin(a))); }
                shaft = Prism(o, 1);
            }
            var g = Group(core, "Sütun", foot);
            // İki kata bölünür: ileri işlemede her yarısı kendi lambalarını alır.
            foreach (var (y0, y1) in new[] { (.62f, Low + .02f), (Up + .02f, h - .78f) })
            {
                float mid = (y0 + y1) / 2;
                Put(g, "Gövde", shaft, Finish(0xece6dc, .72f), P(0, y0, 0)).localScale = P(1, mid - y0, 1);
                Put(g, "Gövde", shaft, Finish(0xece6dc, .72f), P(0, mid, 0)).localScale = P(1, y1 - mid, 1);
            }
            Put(g, "Kaide", plinth = plinth ? plinth : Turned(new Vector2(0, 640), new Vector2(350, 640), new Vector2(385, 600), new Vector2(350, 555), new Vector2(430, 500), new Vector2(430, 90), new Vector2(480, 70), new Vector2(480, 0), new Vector2(0, 0)), Lacquer);
            foreach (float y in new[] { .52f, .10f }) Put(g, "Halka", Tube(RiskRich.Hoop(P(0, y, 0), y > .3f ? .425f : .475f, 28), .018f, 6, true), RoseGold);
            // Başlık: yaprak dizisi ve kıvrımlı tabla.
            Put(g, "Başlık", capital = capital ? capital : Turned(new Vector2(0, 800), new Vector2(560, 800), new Vector2(560, 720), new Vector2(500, 700), new Vector2(520, 620), new Vector2(400, 380), new Vector2(350, 120), new Vector2(385, 80), new Vector2(350, 30), new Vector2(0, 0)), RoseGold, P(0, h - .80f, 0));
            for (int i = 0; i < 12; i++) DecorKit.Leaf(g, P(0, h - .70f, 0) + Quaternion.Euler(0, i * 30, 0) * P(0, 0, .345f), i * 30, -72, .42f, .17f, 0xe0b48c, .55f);
            StreetKit.Blocker(g, P(0, 1.6f, 0), P(.80f, 3.2f, .80f));
        }
        static Mesh plinth, capital;

        // ---------- Yüzeyler ----------

        int Style(DecorFace f) => D.decor.style[(int)f];
        int Hue(DecorFace f) => DecorShop.HueOf(D.decor, f);
        int Hue2(DecorFace f) => Mathf.Max(0, DecorShop.Hue2Of(D.decor, f));

        Dye Paint(Face f, DecorFace which, string pattern, int channel, float smooth = -1, float metal = 0, float glow = 0)
        {
            int a = Hue(which), b = Hue2(which);
            var dye = new Dye(pattern, OwnShop.First(channel, a, b), OwnShop.Second(channel, a, b), smooth, metal, glow);
            f.Paints.Add((dye, channel));
            return dye;
        }

        internal void Build(DecorFace which)
        {
            ref var f = ref faces[(int)which];
            if (f != null)
            {
                Destroy(f.Root.gameObject);
                foreach (var (dye, _) in f.Paints) dye.Free();
            }
            f = new Face { Root = Root(transform, DecorShop.FaceNames[(int)which]) };
            switch (which)
            {
                case DecorFace.Floor: Ground(f); break;
                case DecorFace.Wall: Walls(f); break;
                case DecorFace.Ceiling: Ceiling(f); break;
                case DecorFace.Lamp: Lighting(f); break;
                case DecorFace.Curtain: Curtains(f); break;
                case DecorFace.Sign: SignBoard(f); break;
                case DecorFace.Front: Front(f); break;
                case DecorFace.Uniform:
                    Cloth = Paint(f, which, "kumaş", 1).M;
                    Trim = RoseGold;
                    if (Life) Life.Redress();
                    return;
            }
            Weld(f.Root, 5);
            if (which is DecorFace.Front or DecorFace.Sign) StreetBuilder.SetLayer(f.Root, StreetBuilder.Outside);
        }

        internal void Recolor(DecorFace which)
        {
            var f = faces[(int)which];
            if (f == null) return;
            int a = Hue(which), b = Hue2(which);
            foreach (var (dye, channel) in f.Paints) dye.Set(OwnShop.First(channel, a, b), OwnShop.Second(channel, a, b));
            if (which == DecorFace.Sign) foreach (var t in letters) if (t) t.color = Dye.Rgb(b);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            foreach (var f in faces) if (f != null) foreach (var (dye, _) in f.Paints) dye.Free();
        }

        void Mirror()
        {
            var g = Root(core, "Yansımalar");
            Color wall = Dye.Rgb(Hue(DecorFace.Wall)) * .6f, up = Dye.Rgb(Hue(DecorFace.Ceiling)) * .8f + new Color(.06f, .05f, .04f), down = Dye.Rgb(Hue(DecorFace.Floor)) * .4f, lamp = new(1, .88f, .70f);
            Reflect(g, P(0, High / 2, Back / 2), P(Side * 2, High, -Back), wall, up, down, lamp);
            if (Vip) Reflect(g, P((DecorPlan.VipLeft - Side) / 2, 2, (DecorPlan.VipFront + DecorPlan.VipBack) / 2), P(11, 4, 12), wall, up, down, lamp);
        }

        void Ground(Face f)
        {
            var (name, tile) = OwnShop.Floors[Style(DecorFace.Floor)];
            var m = Paint(f, DecorFace.Floor, name, 0).M;
            Floor(f.Root, -Side, Side, Back, Inner, 0, .03f, m, tile, "Zemin");
            if (Vip) Floor(f.Root, DecorPlan.VipLeft, -Side, DecorPlan.VipBack, DecorPlan.VipFront, 0, .03f, m, tile, "Zemin");
            foreach (int s in new[] { -1, 1 }) Floor(f.Root, Mathf.Min(s * Edge, s * Side), Mathf.Max(s * Edge, s * Side), Back, Inner, Up, .03f, m, tile, "Zemin");
            Floor(f.Root, -Edge, Edge, Bridge, Inner, Up, .03f, m, tile, "Zemin");
        }

        List<Plane> Planes()
        {
            var list = new List<Plane>();
            void Add(bool alongX, float at, int n, float from, float to, float y0, float y1, (float, float, float, float)[] holes = null) =>
                list.Add(new Plane { AlongX = alongX, At = at, N = n, From = from, To = to, Y0 = y0, Y1 = y1, Holes = holes ?? none });
            foreach (bool upper in new[] { false, true })
            {
                float a = upper ? Up : 0, b = upper ? High : Low;
                Add(false, -Side, 1, Back, Inner, a, b, upper ? null : Arch);
                Add(false, Side, -1, Back, Inner, a, b);
                Add(true, Back, 1, -Side, Side, a, b, Opening);
                Add(true, Inner, -1, -Side, Side, a, b, upper ? null : Door);
            }
            if (!Vip) return list;
            Add(false, DecorPlan.VipLeft, 1, DecorPlan.VipBack, DecorPlan.VipFront, 0, VipHigh);
            Add(true, DecorPlan.VipBack, 1, DecorPlan.VipLeft, -Side - .35f, 0, VipHigh);
            Add(true, DecorPlan.VipFront, -1, DecorPlan.VipLeft, -Side - .35f, 0, VipHigh);
            Add(false, -Side - .35f, -1, DecorPlan.VipBack, DecorPlan.VipFront, 0, VipHigh, Arch);
            return list;
        }

        void Walls(Face f)
        {
            DecorSkin.Walls(f.Root, Style(DecorFace.Wall), Planes(), (pattern, channel, smooth) => Paint(f, DecorFace.Wall, pattern, channel, smooth).M);
            // Duvar dibinde koyu mermer, iki katın arasında ve tavanda gül altını silmeler.
            foreach (var w in Planes())
            {
                float h = w.Y1 - w.Y0;
                DecorSkin.Band(f.Root, w, 0, .20f, Lacquer, 2, .034f, "Mermer süpürgelik");
                DecorSkin.Band(f.Root, w, .20f, .225f, RoseGold, 1, .040f, "Silme");
                foreach (var (y, t, proud) in new[] { (.42f, .05f, .03f), (.16f, .10f, .08f), (.06f, .06f, .14f) }) DecorSkin.Band(f.Root, w, h - y, h - y + t, RoseGold, 1, proud, "Silme");
            }
            // Üst kat duvarında kemer içinde deniz kabuğu aplikler.
            for (float z = -24.2f; z < -2; z += 5.35f) foreach (int s in new[] { -1, 1 }) Shell(f.Root, P(s * (Side - .05f), Up + 2.45f, z), -s * 90);
        }

        // Deniz kabuğu biçimli duvar lambası.
        internal static void Shell(Transform p, Vector3 at, float yaw, float size = 1)
        {
            var g = Group(p, "Kabuk aplik", at, yaw);
            g.localScale = Vector3.one * size;
            for (int i = -4; i <= 4; i++)
            {
                float a = i * 19;
                var rib = Soft(g, Quaternion.Euler(0, 0, -a) * P(0, .24f, .04f), P(.085f, .40f - Mathf.Abs(i) * .018f, .05f), .022f, Shapes.Paint(new[] { 0xd8ab72, 0xc89860, 0xb0804c, 0x966a3c, 0x7c5630 }[Mathf.Abs(i)], true), "Kabuk");
                rib.localRotation = Quaternion.Euler(-14, 0, 0) * Quaternion.Euler(0, 0, -a);
            }
            Ball(g, P(0, .02f, .07f), P(.16f, .13f, .12f), Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
        }

        // ---------- Tavan ----------

        void Ceiling(Face f)
        {
            int style = Style(DecorFace.Ceiling);
            const DecorFace C = DecorFace.Ceiling;
            var g = f.Root;
            var (name, tile) = style switch { 3 => ("teneke", 2.4f), 4 => ("lambri", .84f), _ => ("sıva", 2.6f) };
            var m = Paint(f, C, name, 1, style == 4 ? .74f : .3f, style == 3 ? .25f : 0).M;
            var beam = style == 1 ? Paint(f, C, "ahşap", 2).M : RoseGold;
            // Asma katın altı, köprü altı ve VIP salon.
            void Sheet(float x0, float x1, float z0, float z1, float y) => Floor(g, x0, x1, z0, z1, y + .03f, .03f, m, tile, "Tavan");
            foreach (int s in new[] { -1, 1 }) Sheet(Mathf.Min(s * Edge, s * Side), Mathf.Max(s * Edge, s * Side), Back, Inner, Low);
            Sheet(-Edge, Edge, Bridge, Inner, Low);
            if (Vip) Sheet(DecorPlan.VipLeft, -Side - .35f, DecorPlan.VipBack, DecorPlan.VipFront, VipHigh);
            // Büyük tavan: kubbenin dairesi açık.
            Pierced(g, m, tile, High, Hole, false);
            // Kasetler: iki yönde kiriş ve kesişimlerde rozet.
            void Beam(bool alongX, float at, float a, float b, float y, float w)
            {
                for (float s = a; s < b - .01f; s += 5)
                {
                    float e = Mathf.Min(b, s + 5);
                    StreetKit.Piece(g, alongX ? P(s, y - .16f, at - w) : P(at - w, y - .16f, s), alongX ? P(e, y, at + w) : P(at + w, y, e), m, 2, false, "Kiriş");
                    StreetKit.Piece(g, alongX ? P(s, y - .19f, at - w * .42f) : P(at - w * .42f, y - .19f, s), alongX ? P(e, y - .16f, at + w * .42f) : P(at + w * .42f, y - .16f, e), beam, 1, false, "Kiriş altını");
                }
            }
            for (float x = -13.8f; x < 17; x += 3.45f)
            {
                float off = Mathf.Abs(x), gap = off < Hole + .5f ? Mathf.Sqrt((Hole + .5f) * (Hole + .5f) - off * off) : 0;
                if (gap > 0) { Beam(false, x, Back, Heart.z - gap, High, .13f); Beam(false, x, Heart.z + gap, Inner, High, .13f); }
                else Beam(false, x, Back, Inner, High, .13f);
            }
            for (float z = -24.6f; z < -1; z += 3.7f)
            {
                float off = Mathf.Abs(z - Heart.z), gap = off < Hole + .5f ? Mathf.Sqrt((Hole + .5f) * (Hole + .5f) - off * off) : 0;
                if (gap > 0) { Beam(true, z, -Side, -gap, High, .13f); Beam(true, z, gap, Side, High, .13f); }
                else Beam(true, z, -Side, Side, High, .13f);
                foreach (int s in new[] { -1, 1 }) Beam(true, z, Mathf.Min(s * Edge, s * Side), Mathf.Max(s * Edge, s * Side), Low, .08f);
            }
            // Gömme ışıklar kaset ortalarında.
            foreach (int s in new[] { -1, 1 }) for (float z = -22.75f; z < -5.5f; z += 3.7f) foreach (float x in new[] { 12.2f, 15.4f }) Spot(g, P(s * x, Low, z));
            for (float x = -8.4f; x < 9; x += 2.8f) Spot(g, P(x, Low, -2.2f));
            if (Vip) for (float x = -26.3f; x < -18; x += 2.55f) foreach (float z in new[] { -18.6f, -10.4f }) Spot(g, P(x, VipHigh, z));
        }

        static void Spot(Transform g, Vector3 at)
        {
            Disc(g, at + Vector3.down * .012f, .26f, .024f, Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
            Disc(g, at + Vector3.down * .020f, .19f, .024f, 0xfff0d4, true);
        }

        // Ortası daire biçiminde delik tavan; ışık sınırı aşılmasın diye dilim dilim.
        static void Pierced(Transform g, Material m, float tile, float y, float hole, bool up)
        {
            var angles = new SortedSet<float>();
            for (int i = 0; i < 48; i++) angles.Add(i * 7.5f);
            Vector2 h = new(Heart.x, Heart.z);
            foreach (var c in new[] { new Vector2(-Side, Back), new(Side, Back), new(Side, Inner), new(-Side, Inner) }) angles.Add(Mathf.Repeat(Mathf.Atan2(c.x - h.x, c.y - h.y) * Mathf.Rad2Deg, 360));
            var list = new List<float>(angles);
            Vector2 Dir(float deg) => new(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
            Vector2 Far(float deg)
            {
                var d = Dir(deg);
                float s = 1e9f;
                if (Mathf.Abs(d.x) > 1e-4f) s = Mathf.Min(s, ((d.x > 0 ? Side : -Side) - h.x) / d.x);
                if (Mathf.Abs(d.y) > 1e-4f) s = Mathf.Min(s, ((d.y > 0 ? Inner : Back) - h.y) / d.y);
                return h + d * s;
            }
            const int Rings = 4;
            for (int i = 0; i < list.Count; i++)
            {
                float a = list[i], b = list[(i + 1) % list.Count];
                Vector2 na = h + Dir(a) * hole, nb = h + Dir(b) * hole, fa = Far(a), fb = Far(b);
                for (int r = 0; r < Rings; r++)
                {
                    var v = new List<Vector3>();
                    var uv = new List<Vector2>();
                    foreach (var q in new[] { Vector2.Lerp(na, fa, r / (float)Rings), Vector2.Lerp(na, fa, (r + 1f) / Rings), Vector2.Lerp(nb, fb, (r + 1f) / Rings), Vector2.Lerp(nb, fb, r / (float)Rings) })
                    { v.Add(P(q.x, y, q.y)); uv.Add(q / tile); }
                    var mesh = new Mesh { name = "Tavan" };
                    mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(up ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }, 0);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    Put(g, up ? "Dam" : "Tavan", mesh, m);
                }
            }
        }

        // ---------- Lambalar ----------

        List<(Vector3 top, float drop, bool small)> LampSpots()
        {
            var list = new List<(Vector3, float, bool)>();
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -7.2f, -13.0f, -18.8f, -24.4f }) list.Add((P(s * 13.6f, Low, z), .62f, true));
                foreach (float z in new[] { -6.9f, -20.6f }) list.Add((P(s * 5.6f, High, z), 3.3f, false));
                foreach (float z in new[] { -5.0f, -13.5f, -22.0f }) list.Add((P(s * 13.6f, High, z), 1.5f, false));
                list.Add((P(s * 6.2f, Low, -2.2f), .62f, true));
            }
            list.Add((P(0, High, -23.6f), 3.3f, false));
            if (Vip) foreach (var (x, z) in new[] { (-25.2f, -11.8f), (-25.2f, -17.2f), (-20.4f, -14.5f) }) list.Add((P(x, VipHigh, z), .62f, true));
            return list;
        }

        void Lighting(Face f)
        {
            Lamps.Clear();
            int style = Style(DecorFace.Lamp), n = 0;
            const DecorFace A = DecorFace.Lamp;
            var glow = Shapes.Paint(0xfff0cc, true);
            var metal = style switch
            {
                3 => Paint(f, A, "hasır", 1),
                4 => Paint(f, A, "düz", 1, .85f, 0, 1.25f),
                _ => Paint(f, A, "düz", 1, style == 0 ? .3f : .62f, style is 2 or 5 ? .35f : 0)
            };
            foreach (var (top, drop, small) in LampSpots())
            {
                float k = small ? 1 : 2.1f;
                var g = Root(f.Root, "Lamba", top);
                g.localScale = Vector3.one * k;
                OwnShop.Fixture(g, style, Vector3.zero, drop / k, metal, glow, false, small, n++);
                var tint = Color.Lerp(new Color(1, .86f, .68f), Dye.Rgb(Hue(A)), style == 4 ? .22f : 0);
                float power = (style switch { 0 => 2.8f, 4 => 2.8f, 5 => 3.6f, _ => 3.2f }) * (small ? 1.7f : 4.4f);
                Lamps.Add(Lamp(f.Root, top + P(0, -drop - (small ? .24f : .8f), 0), power, tint, small ? 7.4f : 12));
            }
        }

        // ---------- Perdeler ----------

        void Curtains(Face f)
        {
            int style = Style(DecorFace.Curtain);
            if (style == 0) return;
            var cloth = Paint(f, DecorFace.Curtain, "kumaş", 1).M;
            var g = f.Root;
            // Köprünün altında, girişin iki yanında ve arka duvarda ağır perdeler; üstlerinde saçaklı pelmet.
            void Pair(Vector3 mid, float yaw, float w, float h, float wing)
            {
                var k = Group(g, "Perde", mid, yaw);
                foreach (int s in new[] { -1, 1 }) Put(k, "Kanat", Beylerbeyi.Drape(wing, h - .1f, Mathf.Max(4, Mathf.RoundToInt(wing / .2f)), .07f, false), cloth, P(s * (w / 2 - wing / 2), h, 0));
                Put(k, "Pelmet", Beylerbeyi.Drape(w + .1f, h * .16f, Mathf.Max(4, Mathf.RoundToInt(w / .5f)), .08f, true), cloth, P(0, h + .02f, .06f));
                Put(k, "Korniş", Tube(new[] { P(-w / 2 - .15f, h + .04f, .04f), P(w / 2 + .15f, h + .04f, .04f) }, .035f, 8), RoseGold);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Pair(P(s * 6.4f, 0, Inner - .10f), 180, 3.6f, 3.7f, .8f);
                Pair(P(s * 12.2f, 0, Back + .10f), 0, 6.6f, 4.0f, 1.0f);
            }
            if (!Stage) Pair(P(0, 0, Back + .12f), 0, 13.6f, 6.4f, 2.2f);
            else
            {
                // Sahnenin ağzı: iki yana toplanmış ana perde ve fistolu alınlık.
                var k = Group(g, "Sahne perdesi", P(0, 0, Back - .42f));
                foreach (int s in new[] { -1, 1 }) Put(k, "Kanat", Beylerbeyi.Drape(1.7f, 6.1f, 10, .11f, false), cloth, P(s * (DecorPlan.StageHalf - .85f), 6.75f, 0));
                Put(k, "Alınlık", Beylerbeyi.Drape(DecorPlan.StageHalf * 2, 1.15f, 14, .12f, true), cloth, P(0, 6.82f, .16f));
            }
            if (Vip) Pair(P(-Side + .10f, 0, DecorPlan.VipDoor), 90, 3.3f, 3.6f, .42f);
        }
    }
}
