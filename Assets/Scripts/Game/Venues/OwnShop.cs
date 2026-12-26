using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    using Plane = DecorSkin.Plane;

    // Oyuncunun kıraathanesi: satın alınan dükkânın kendisi. Yerel çerçeve: köken cephenin ortası, kaldırımın üstü;
    // +Z sokağa, +X sokağın kuzeyine bakar. Salon z[-8,3, -0,3], tezgâh arkası z[-11,7, -8,3].
    // Yüzeyler (zemin, duvar, tavan…) ayrı ayrı kurulur: biçim değişince yalnız o yüzey yenilenir, renk değişince
    // yalnız boyası.
    internal sealed partial class OwnShop : MonoBehaviour
    {
        internal const float High = 3.3f, Upper = 3.5f, Top = 6.5f, Inner = -.30f, Back = -11.7f;
        const float Skin = .04f;                       // taşıyıcı duvar kaplamanın bu kadar gerisinde kalır
        const float Deep = 12;

        internal Venue V { get; private set; }
        internal VenueData D => V.D;
        internal DecorPlan Plan { get; private set; }
        internal bool Side { get; private set; }       // yan dükkân alındı
        internal bool Upstairs { get; private set; }   // üst kat alındı
        internal bool Cafe { get; private set; }       // kahvehane: meydandaki taş bina
        internal bool Garden { get; private set; }
        internal bool Terrace { get; private set; }
        internal bool Den { get; private set; }        // gizli kumar katı
        internal bool Stair => Upstairs || Terrace;    // salondan yukarı merdiven var
        internal float L, S, R, DoorX;                 // salonun sol duvarı, ara duvar, sağ duvar, kapının ortası
        internal Material Cloth { get; private set; }  // işçi kıyafetinin kumaşı ve biyesi
        internal Material Trim { get; private set; }
        internal OwnLife Life;
        internal Transform Live { get; private set; }  // insanlar ve eşyalar
        internal readonly List<Light> Lamps = new();
        (float z, float width, int floors, int color) lot;
        Transform core;
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // Bir yüzeyin kurulu parçaları ve boyaları. which 0: iki renk, 1: yalnız birincisi, 2: yalnız ikincisi.
        sealed class Face
        {
            public Transform Root;
            public readonly List<(Dye dye, int which)> Paints = new();
        }
        readonly Face[] faces = new Face[DecorShop.FaceCount];

        static readonly OwnShop[] all = new OwnShop[VenueSpec.All.Length];
        /// <summary>Bulunulan semtteki mekânımız.</summary>
        internal static OwnShop Current => CareerMode.State == null ? null : all[(int)CareerVenues.KindAt(CareerMode.State.Place)];

        /// <summary>Ev kökünün yerelindeki nokta bulunulan semtteki mekânımızın içinde mi?</summary>
        internal static bool Holds(Vector3 p)
        {
            foreach (var s in standing) if (s && s.In(s.Local(p)) && s.Cafe == (CareerMode.State.Place == CareerPlace.Meydan)) return true;
            return false;
        }
        internal bool Has(Vector3 p) => In(Local(p));
        static readonly List<OwnShop> standing = new();   // bizimki ve ortak mahallede arkadaşlarınki
        internal Vector3 Local(Vector3 p) => transform.InverseTransformPoint(HouseMode.Root.TransformPoint(p));

        bool In(Vector3 k)
        {
            if (!Cafe) return k.z < -.2f && k.z > -Deep && k.x > L - .2f && k.x < R + .2f && k.y > -.5f && k.y < Top;
            if (Mathf.Abs(k.x) > Wing + .1f || k.z < -Deep) return false;
            return k.z < -.2f ? k.y > Under - .5f && k.y < (Terrace ? Upper + 4 : Upper) : Garden && k.z < DecorPlan.GardenTo + .5f && k.y is > -1 and < 4;
        }

        /// <summary>Bahçe ve teras açık havadır, gizli kat kapalı.</summary>
        internal SkyZone Zone(Vector3 k)
        {
            if (Mathf.Abs(k.x) > Wing || k.z > -.15f || k.z < -Deep) return SkyZone.Outside;
            if (k.y < -1.1f) return SkyZone.Sealed;
            if (k.y < 3.4f) return SkyZone.Inside;
            return Terrace && k.x > R - DecorPlan.StairWide - .1f && k.z is > -9.6f and < -2.1f && k.y < Glass1 ? SkyZone.Inside : SkyZone.Outside;
        }

        internal static OwnShop Open(Venue v)
        {
            bool cafe = v.D.kind == (int)VenueKind.Kahvehane;
            var lot = cafe ? (0, Wing * 2, 1, 0xd8c8a8) : StreetBuilder.Lots[v.D.shop];
            var g = cafe ? Group(Meydan.Root, "Kendi kahvehanemiz", Vector3.zero) : Group(HouseMode.Root.Find("Mahalle"), "Kendi mekânımız", new(-6.1f, .12f, lot.Item1), -90);
            var shop = g.gameObject.AddComponent<OwnShop>();
            shop.V = v;
            shop.lot = lot;
            shop.Live = Root(g, "Canlı");
            if (!v.Ghost || !all[v.D.kind]) all[v.D.kind] = shop;
            standing.Add(shop);
            shop.Rebuild();
            return shop;
        }

        /// <summary>Dükkânı baştan kurar (ilk açılışta, büyüyünce ya da donanım gelince).</summary>
        internal void Rebuild()
        {
            Cafe = D.kind == (int)VenueKind.Kahvehane;
            Shutters(false);
            Side = !Cafe && V.Grown(0);
            Upstairs = !Cafe && V.Grown(1);
            Garden = Cafe && V.Grown(0);
            Terrace = Cafe && V.Grown(1);
            Den = V.HasDen;
            Plan = DecorPlan.Of(D);
            S = V.Shop.Split;
            R = V.Shop.Right;
            L = Side ? V.Shop.Left : S;
            DoorX = DecorPlan.DoorX(V.Shop);
            if (core) Destroy(core.gameObject);
            core = Root(transform, "Yapı");
            Structure();
            Bar();
            Weld(core, 4, moving.ToArray());
            for (int f = 0; f < DecorShop.FaceCount; f++) Build((DecorFace)f);
            Mirror();
            Furnish();
        }

        /// <summary>Kepenkli eski dükkân: mekân kurulunca gizlenir, arkadaşınki kapanınca geri gelir.</summary>
        internal void Shutters(bool shown)
        {
            var closed = Cafe ? Meydan.Closed : StreetBuilder.Shops[D.shop];
            if (closed) closed.gameObject.SetActive(shown);
        }

        // ---------- Eşya ----------

        internal readonly List<DecorBody> Bodies = new();
        Transform goods;

        /// <summary>Kayıttaki eşyayı baştan kurar.</summary>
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
            Place(body);
            Sun(body.transform);
            HandmadeCase.Begin(body, V);
            Bodies.Add(body);
            return body;
        }

        /// <summary>Kapının önünde, bahçede ya da terasta duran şey güneş alır, içerideki almaz.</summary>
        internal void Sun(Transform t)
        {
            var p = transform.InverseTransformPoint(t.position);
            int want = p.z > -.02f || Cafe && Terrace && p.y > Upper - .1f ? StreetBuilder.Outside : 0;
            if (t.gameObject.layer != want) StreetBuilder.SetLayer(t, want);
        }

        internal static void Place(DecorBody body)
        {
            var i = body.Item;
            body.transform.localPosition = P(i.x, DecorPlan.Height(i.level) + i.y, i.z);
            body.transform.localRotation = Quaternion.Euler(0, i.yaw, 0);
        }

        internal void Remove(DecorBody body)
        {
            Bodies.Remove(body);
            Destroy(body.gameObject);
        }

        /// <summary>Biçimi değişen eşya yerinde yeniden kurulur.</summary>
        internal DecorBody Renew(DecorBody body)
        {
            var item = body.Item;
            Remove(body);
            return Add(item);
        }

        // ---------- Taşıyıcı: duvar gövdeleri, döşeme, merdiven, komşu parçalar ----------

        readonly List<Transform> moving = new();
        (float a, float b, float lo, float hi)[] doorAndWindows, upperWindows;

        void Structure()
        {
            moving.Clear();
            cold.Clear();
            foreach (var l in day) Destroy(l.gameObject);
            day.Clear();
            Screens.Clear();
            if (Cafe) { Square(); return; }
            float half = lot.width / 2, top = Upstairs ? 6.7f : Upper;
            var plaster = StreetKit.Plaster(lot.color);
            void Mass(float x0, float x1, float y0, float y1, float z0, float z1, bool outside = false)
            {
                var t = StreetKit.Piece(core, P(x0, y0, z0), P(x1, y1, z1), plaster, 3.2f, true, "Gövde");
                if (outside) t.gameObject.Layer(StreetBuilder.Outside);
            }
            StreetKit.Piece(core, P(-half, -.2f, -Deep), P(half, -.03f, -.02f), plaster, 3, true, "Temel");
            // Sağ yan: apartmanın girişi. Sol yan: yan dükkân alınmadıysa kepenkli dükkân.
            Mass(R + Skin, half, 0, top, -Deep, -.02f, true);
            var stoop = new System.Random(7);
            StreetKit.Entrance(core, P((R + .2f + half) / 2, 0, 0), lot.color, stoop, true);
            if (!Side)
            {
                Mass(-half, S - Skin, 0, Upper, -Deep, -.02f, true);
                float w = S - .3f + half, mid = (S - .3f - half) / 2;
                StreetKit.Slab(core, P(mid, 1.25f, .02f), P(w - .3f, 2.5f, .05f), StreetKit.Shutter, 1.5f, false, "Kepenk").gameObject.Layer(StreetBuilder.Outside);
                Box(core, P(mid, 2.62f, .08f), P(w - .2f, .24f, .18f), 0x5a5652).gameObject.Layer(StreetBuilder.Outside);
                Box(core, P(mid, 1.55f, .055f), P(1.25f, .62f, .02f), 0xf0ead8);
                Box(core, P(mid, 1.55f, .062f), P(1.17f, .54f, .012f), 0xb01c20);
                StreetKit.Sign(core, "KİRALIK", P(mid, 1.62f, .075f), .19f, new Color(1, .95f, .82f), 180);
                StreetKit.Sign(core, "yan dükkân", P(mid, 1.42f, .075f), .085f, new Color(1, .9f, .7f), 180);
            }
            else
            {
                Mass(-half, L - Skin, 0, Upper, -Deep, -.02f, true);
                Mass(L - Skin, S - Skin, 0, High, -Deep, DecorPlan.HallEnd - Skin);
                // Kaldırılan duvarın yerinde taşıyıcı kiriş.
                Soft(core, P(S - .1f, High - .13f, (DecorPlan.HallEnd + Inner) / 2), P(.26f, .26f, Inner - DecorPlan.HallEnd), .012f, Finish(0x4a3a2c, .3f));
            }
            Mass(S - Skin, R + Skin, 0, top, -Deep, Back - Skin);
            var windows = new List<(float, float, float, float)> { (DoorX - .8f, DoorX + .8f, 0, 2.6f) };
            foreach (var (a, b) in DecorPlan.Windows(V.Shop, Side)) windows.Add((a, b, .6f, 2.7f));
            doorAndWindows = windows.ToArray();
            Wall(core, true, -.15f, L - Skin, R + Skin, 0, Upper, .22f, plaster, 3.2f, "Ön duvar", doorAndWindows);

            // Katlar arası döşeme: üst kat alınınca merdiven boşluğu açılır.
            var slab = Finish(0x8a8478, .1f);
            float hole = R - DecorPlan.StairWide - .1f;
            void Deck(float x0, float x1, float z0, float z1) => StreetKit.Piece(core, P(x0, High + .03f, z0), P(x1, Upper - .03f, z1), slab, 2, true, "Ara döşeme");
            if (!Upstairs) Deck(-half, half, -Deep, -.02f);
            else
            {
                Deck(-half, hole, -Deep, -.02f);
                Deck(hole, half, -Deep, DecorPlan.HallEnd);
                Deck(hole, half, -2.2f, -.02f);
                upperWindows = System.Array.ConvertAll(DecorPlan.UpperWindows(V.Shop).ToArray(), w => (w.a, w.b, Upper + .8f, Upper + 2.6f));
                Mass(-half, S - Skin, Upper, 6.7f, -Deep, -.02f, true);
                Mass(S - Skin, R + Skin, Upper, 6.7f, -Deep, Back + .1f - Skin);
                Wall(core, true, -.15f, S - Skin, R + Skin, Upper, 6.7f, .22f, plaster, 3.2f, "Ön duvar", upperWindows);
                var r = new System.Random(D.shop);
                for (float x = -half + 1.3f; x < S - .9f; x += 2.5f) StreetKit.Window(core, P(x, Upper + 1.5f, 0), r, false);
                Flight(hole);
            }
            // Üstümüzdeki apartman.
            int floors = Upstairs ? lot.floors - 1 : lot.floors;
            var above = StreetKit.Building(core, "Üst katlar", P(0, 0, 0), 0, lot.width, Deep, floors, lot.color, new System.Random(33 + D.shop), StreetKit.Ground.Skip, top);
            StreetBuilder.SetLayer(above, StreetBuilder.Outside);
            if (!Upstairs) Depot();
            Glazing();
        }

        // Üst kata çıkan merdiven: altı dolap, yanında ahşap korkuluk.
        void Flight(float hole)
        {
            const float Z0 = -2.3f;
            float x0 = R - DecorPlan.StairWide, z1 = DecorPlan.HallEnd;
            var wood = Planks;
            var dark = Finish(0x4a2c18, .5f);
            Stairs(core, x0 + .04f, R, Z0, 0, z1, Upper, 20, wood, Finish(0xe4d8c0, .3f));
            float run = (z1 - Z0) / 20, rise = Upper / 20;
            for (int i = 1; i < 16; i++)
                StreetKit.Piece(core, P(x0, 0, Z0 + run * (i + 1)), P(x0 + .035f, rise * i + .02f, Z0 + run * i), dark, 1, true, "Merdiven altı");
            StreetKit.Piece(core, P(x0, 0, Z0 + run * 16 - .03f), P(R, rise * 15, Z0 + run * 16), dark, 1, true, "Merdiven altı");
            // Dolap kapakları.
            for (int i = 0; i < 3; i++)
            {
                float z = Z0 - 2.0f - i * .98f, h = rise * (6 + i * 3.2f);
                Soft(core, P(x0 - .008f, h / 2 + .06f, z), P(.018f, h, .86f), .006f, Finish(0x5a3820, .5f));
                Ball(core, P(x0 - .026f, h * .62f, z + .32f), Vector3.one * .026f, 0xc8a050);
            }
            // Yan kiriş ve korkuluk: basamak burunlarına paralel.
            Vector3 A = P(x0 + .02f, 0, Z0), B = P(x0 + .02f, Upper, z1);
            StreetKit.Slant(core, x0 - .012f, x0 + .045f, Z0 - .02f, .02f, z1, Upper + .02f - rise, .19f, dark);
            Rail(A + Vector3.up * .12f, B);
            Rail(P(hole, Upper, z1), P(hole, Upper, -2.2f));
            Rail(P(hole, Upper, -2.2f), P(R, Upper, -2.2f));
            // Boşluğun kenarı.
            StreetKit.Piece(core, P(hole - .015f, High - .02f, z1), P(hole + .015f, Upper + .01f, -2.2f), dark, 1, false, "Boşluk kenarı");
            StreetKit.Piece(core, P(hole, High - .02f, -2.215f), P(R, Upper + .01f, -2.185f), dark, 1, false, "Boşluk kenarı");
            StreetKit.Piece(core, P(hole, High - .02f, z1 - .015f), P(R, Upper - .001f, z1 + .015f), dark, 1, false, "Boşluk kenarı");
        }

        void Rail(Vector3 a, Vector3 b)
        {
            var g = Root(core, "Tırabzan");
            Balustrade(g, a, b);
            Swap(g, Gold, Finish(0x4a2c18, .5f));
        }

        static void Swap(Transform g, Material from, Material to)
        {
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == from) r.sharedMaterial = to;
        }

        // Üst kat yokken merdivenin yerinde duran depo.
        void Depot()
        {
            float x0 = R - DecorPlan.StairWide;
            StreetKit.Piece(core, P(x0 + Skin, 0, -7.1f + Skin), P(R + Skin, High, -2.3f - Skin), Finish(0x8a8478, .1f), 2, true, "Depo");
            var wood = Finish(0x5a3820, .5f);
            var g = Group(core, "Depo kapısı", P(x0, 0, -4.6f), -90);
            foreach (int s in new[] { -1, 1 }) Soft(g, P(s * .49f, 1.05f, .012f), P(.09f, 2.14f, .06f), .012f, wood);
            Soft(g, P(0, 2.12f, .012f), P(1.07f, .09f, .06f), .012f, wood);
            Soft(g, P(0, 1.03f, .006f), P(.88f, 2.06f, .03f), .008f, Finish(0x6a4426, .5f));
            foreach (float y in new[] { .55f, 1.5f }) Soft(g, P(0, y, .02f), P(.62f, y > 1 ? .72f : .66f, .016f), .007f, wood);
            Ball(g, P(.34f, 1.02f, .05f), Vector3.one * .045f, 0xc8a050);
            Soft(g, P(0, 1.78f, .034f), P(.36f, .11f, .008f), .003f, Finish(0xb98d45, .6f, .3f));
            StreetKit.Sign(g, "DEPO", P(0, 1.78f, .042f), .07f, new Color(.15f, .09f, .05f), 180);
        }

        // ---------- Yüzeyler ----------

        int Style(DecorFace f) => D.decor.style[(int)f];
        int Hue(DecorFace f) => DecorShop.HueOf(D.decor, f);
        int Hue2(DecorFace f) => Mathf.Max(0, DecorShop.Hue2Of(D.decor, f));

        Dye Paint(Face f, DecorFace which, string pattern, int channel, float smooth = -1, float metal = 0, float glow = 0)
        {
            int a = Hue(which), b = Hue2(which);
            var dye = new Dye(pattern, First(channel, a, b), Second(channel, a, b), smooth, metal, glow);
            f.Paints.Add((dye, channel));
            return dye;
        }

        // 3: açık zemin üstüne birinci renk (çini cephe).
        internal static int First(int channel, int a, int b) => channel switch { 2 => b, 3 => 0xf0ece0, _ => a };
        internal static int Second(int channel, int a, int b) => channel switch { 0 => b, 3 => a, _ => -1 };

        /// <summary>Yüzeyi seçili biçimiyle yeniden kurar.</summary>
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
                    Trim = Finish(0xb8923a, .6f, .3f);
                    if (Life) Life.Redress();
                    return;
            }
            Weld(f.Root, 4);
            if (which is DecorFace.Front or DecorFace.Sign) StreetBuilder.SetLayer(f.Root, StreetBuilder.Outside);
        }

        /// <summary>Yalnız renkleri tazeler.</summary>
        internal void Recolor(DecorFace which)
        {
            var f = faces[(int)which];
            if (f == null) return;
            int a = Hue(which), b = Hue2(which);
            foreach (var (dye, channel) in f.Paints) dye.Set(First(channel, a, b), Second(channel, a, b));
            if (which == DecorFace.Sign) TintSign();
        }

        void OnDestroy()
        {
            if (all[D.kind] == this) all[D.kind] = null;
            standing.Remove(this);
            foreach (var d in yard) d.Free();
            foreach (var f in faces) if (f != null) foreach (var (dye, _) in f.Paints) dye.Free();
        }

        // Odanın yansıması: cilalı zemin ve bardaklar tavanı ve lambaları gösterir.
        void Mirror()
        {
            var g = Root(core, "Yansımalar");
            Color wall = Dye.Rgb(Hue(DecorFace.Wall)) * .55f, up = Dye.Rgb(Hue(DecorFace.Ceiling)) * .75f, down = Dye.Rgb(Hue(DecorFace.Floor)) * .4f, lamp = new(1, .86f, .62f);
            Reflect(g, P((L + R) / 2, High / 2, Back / 2), P(R - L, High, -Back), wall, up, down, lamp);
            if (Upstairs) Reflect(g, P((S + R) / 2, Upper + 1.5f, Back / 2), P(R - S, 3, -Back), wall, up, down, lamp);
        }

        // ---------- Zemin ----------

        internal static readonly (string name, float tile)[] Floors =
        {
            ("karo", 2.4f), ("parke", 1.7f), ("dama", 1.6f), ("desenli", 1.0f), ("mermer", 2.4f), ("balıksırtı", 1.55f), ("halıfleks", .9f), ("mozaik", 1.3f)
        };

        void Ground(Face f)
        {
            var (name, tile) = Floors[Style(DecorFace.Floor)];
            var m = Paint(f, DecorFace.Floor, name, 0).M;
            Floor(f.Root, L, R, DecorPlan.HallEnd, -.03f, 0, .03f, m, tile, "Zemin");
            Floor(f.Root, S, R, Back, DecorPlan.HallEnd, 0, .03f, m, tile, "Zemin");
            if (!Upstairs) return;
            float hole = R - DecorPlan.StairWide - .1f;
            Floor(f.Root, S, hole, Back + .1f, Inner, Upper, .03f, m, tile, "Zemin");
            Floor(f.Root, hole, R, Back + .1f, DecorPlan.HallEnd, Upper, .03f, m, tile, "Zemin");
            Floor(f.Root, hole, R, -2.2f, Inner, Upper, .03f, m, tile, "Zemin");
        }

        // ---------- Duvar ----------

        List<Plane> Planes()
        {
            var none = System.Array.Empty<(float, float, float, float)>();
            var list = new List<Plane>();
            void Add(bool alongX, float at, int n, float from, float to, float y0 = 0, float y1 = High, (float, float, float, float)[] holes = null) =>
                list.Add(new Plane { AlongX = alongX, At = at, N = n, From = from, To = to, Y0 = y0, Y1 = y1, Holes = holes ?? none });
            float end = DecorPlan.HallEnd;
            Add(true, Inner, -1, L, R, 0, High, doorAndWindows);
            Add(false, R, -1, Back, Inner);
            Add(true, Back, 1, S, R);
            if (Side)
            {
                Add(false, L, 1, end, Inner);
                Add(true, end, 1, L, S);
                Add(false, S, 1, Back, end);
            }
            else Add(false, S, 1, Back, Inner, 0, High, Secret);
            if (!Stair)
            {
                float x = R - DecorPlan.StairWide;
                Add(false, x, -1, -7.1f, -2.3f);
                Add(true, -2.3f, 1, x, R);
                Add(true, -7.1f, -1, x, R);
                return list;
            }
            if (Cafe) return list;
            Add(true, Inner, -1, S, R, Upper, Top, upperWindows);
            Add(false, R, -1, Back + .1f, Inner, Upper, Top);
            Add(false, S, 1, Back + .1f, Inner, Upper, Top);
            Add(true, Back + .1f, 1, S, R, Upper, Top);
            return list;
        }

        void Walls(Face f)
        {
            var a = DecorSkin.Walls(f.Root, Style(DecorFace.Wall), Planes(), (pattern, channel, smooth) => Paint(f, DecorFace.Wall, pattern, channel, smooth).M);
            // Merdiven boşluğunda iki katın duvarı arasındaki bant.
            if (Stair) DecorSkin.Band(f.Root, new Plane { At = R, N = -1, From = Back, To = Inner, Y0 = High, Y1 = Upper, Holes = System.Array.Empty<(float, float, float, float)>() }, 0, 1, a, 2.6f, 0, "Ara bant");
        }

        // ---------- Tavan ----------

        void Ceiling(Face f)
        {
            int style = Style(DecorFace.Ceiling);
            const DecorFace C = DecorFace.Ceiling;
            var g = f.Root;
            var (name, tile) = style switch { 3 => ("teneke", 2.4f), 4 => ("lambri", .84f), _ => ("sıva", 2.6f) };
            var m = Paint(f, C, name, 1, style == 4 ? .74f : -1, style == 3 ? .25f : 0).M;
            float hole = R - DecorPlan.StairWide - .1f, end = DecorPlan.HallEnd;
            void Sheet(float x0, float x1, float z0, float z1, float y) => Floor(g, x0, x1, z0, z1, y + .03f, .03f, m, tile, "Tavan");
            if (Side) Sheet(L, S, end, Inner, High);
            if (Stair)
            {
                Sheet(S, hole, Back, Inner, High);
                Sheet(hole, R, Back, end, High);
                Sheet(hole, R, -2.2f, Inner, High);
            }
            else Sheet(S, R, Back, Inner, High);
            if (Upstairs)
            {
                Sheet(S, R, Back + .1f, Inner, Top);
                StreetKit.Piece(core, P(S, Top + .04f, Back), P(R, 6.7f, Inner), Finish(0x8a8478, .1f), 2, true, "Tavan arkası");
            }
            if (style == 1)
            {
                var beam = Paint(f, C, "ahşap", 2).M;
                void Beams(float x0, float x1, float z0, float z1, float y)
                {
                    for (float z = z1 - .55f; z > z0 + .1f; z -= 1.12f)
                        StreetKit.Piece(g, P(x0, y - .17f, z - .075f), P(x1, y + .002f, z + .075f), beam, 1.4f, false, "Kiriş");
                }
                if (Side) Beams(L, S - .24f, end, Inner, High);
                Beams(S, Stair ? hole - .02f : R, Back, Inner, High);
                if (Upstairs) Beams(S, R, Back + .1f, Inner, Top);
            }
            if (style != 2) return;
            // Kartonpiyer: basamaklı pervaz ve lamba göbekleri.
            var clean = System.Array.Empty<(float, float, float, float)>();
            foreach (var w in Planes())
            {
                if (Stair && w.Y0 < 1 && !w.AlongX && w.At == R) continue; // merdiven boşluğu
                var full = w;
                full.Holes = clean;
                float h = w.Y1 - w.Y0;
                DecorSkin.Band(g, full, h - .16f, h, m, 1, .035f, "Pervaz");
                DecorSkin.Band(g, full, h - .11f, h, m, 1, .075f, "Pervaz");
                DecorSkin.Band(g, full, h - .05f, h, m, 1, .13f, "Pervaz");
            }
            foreach (var at in LampSpots())
            {
                Put(g, "Göbek", rose = rose ? rose : Turned(new Vector2(0, 0), new Vector2(330, 0), new Vector2(330, -14), new Vector2(300, -26), new Vector2(262, -20), new Vector2(240, -34), new Vector2(180, -30), new Vector2(150, -48), new Vector2(90, -52), new Vector2(60, -70), new Vector2(0, -72)), m, at);
                for (int i = 0; i < 12; i++) DecorKit.Leaf(g, at + P(0, -.022f, 0), i * 30, 90, .30f, .10f, 0xf0eadc, .02f);
            }
        }
        static Mesh rose;

        // ---------- Lambalar ----------

        // Tavandaki lamba yerleri; ilk dördü salondur.
        List<Vector3> LampSpots()
        {
            var list = new List<Vector3>();
            float w = R - DecorPlan.StairWide - S;
            if (Cafe)
            {
                foreach (float z in new[] { -2.35f, -6.1f }) foreach (float k in new[] { .16f, .5f, .84f }) list.Add(P(S + w * k, High, z));
                foreach (float k in new[] { .13f, .40f, .66f, .90f }) list.Add(P(S + (R - S) * k, High, -10.0f));
                return list;
            }
            foreach (float z in new[] { -2.35f, -6.1f }) foreach (float k in new[] { .25f, .76f }) list.Add(P(S + w * k, High, z));
            if (Side) foreach (float z in new[] { -2.35f, -6.1f }) list.Add(P((L + S) / 2 - .1f, High, z));
            foreach (float k in new[] { .24f, .70f }) list.Add(P(S + (R - S) * k, High, -10.0f));
            if (Upstairs) foreach (float z in new[] { -2.2f, -5.9f, -9.6f }) foreach (float k in new[] { .25f, .76f }) list.Add(P(S + w * k, Top, z));
            return list;
        }

        internal bool Dark { get; private set; }
        /// <summary>Elektrik kesintisi: lambalar söner.</summary>
        internal void Blackout(bool dark)
        {
            if (Dark == dark) return;
            Dark = dark;
            Build(DecorFace.Lamp);
            Build(DecorFace.Sign);
            foreach (var s in Screens) if (s) s.Power(!dark);
            foreach (var r in cold) r.enabled = !dark;
        }

        void Lighting(Face f)
        {
            Lamps.Clear();
            int style = Style(DecorFace.Lamp);
            var g = f.Root;
            const DecorFace A = DecorFace.Lamp;
            var glow = Dark ? Finish(0xcfc8b4, .7f) : Shapes.Paint(0xfff0cc, true);
            Dye metal = style switch
            {
                3 => Paint(f, A, "hasır", 1),
                4 => Dark ? Paint(f, A, "düz", 1, .85f) : Paint(f, A, "düz", 1, glow: 1.25f),
                _ => Paint(f, A, "düz", 1, style == 0 ? .3f : .62f, style is 2 or 5 ? .35f : 0)
            };
            int n = 0;
            foreach (var top in LampSpots())
            {
                float drop = .62f;
                bool bar = top.z < DecorPlan.HallEnd && top.y < Top;
                Fixture(g, style, top, drop, metal, glow, Dark, bar, n);
                if (!Dark)
                {
                    var tint = Color.Lerp(new Color(1, .84f, .62f), Dye.Rgb(Hue(A)), style == 4 ? .22f : 0);
                    float power = style switch { 0 => 2.6f, 4 => 2.6f, 5 => 3.4f, _ => 3.0f };
                    Lamps.Add(Lamp(g, top + P(0, -drop - .22f, 0), power, tint, Cafe ? 5.7f : 6.4f));
                }
                n++;
            }
        }

        /// <summary>Verilen noktadan sarkan tek lamba. small: avize yeri dar.</summary>
        internal static void Fixture(Transform g, int style, Vector3 top, float drop, Dye metal, Material glow, bool dark, bool small, int n)
        {
            switch (style)
            {
                case 0:
                    Disc(g, top + P(0, -.012f, 0), .09f, .024f, 0xd8d2c0);
                    Disc(g, top + P(0, -drop / 2, 0), .010f, drop, 0x1c1a18);
                    Put(g, "Duy", socket = socket ? socket : Turned(new Vector2(0, 62), new Vector2(12, 60), new Vector2(20, 44), new Vector2(20, 4), new Vector2(0, 0)), metal.M, top + P(0, -drop - .06f, 0));
                    Put(g, "Ampul", bulb = bulb ? bulb : Turned(new Vector2(0, 0), new Vector2(15, 0), new Vector2(17, -22), new Vector2(31, -52), new Vector2(31, -72), new Vector2(18, -94), new Vector2(0, -100)), glow, top + P(0, -drop - .06f, 0));
                    break;
                case 1:
                {
                    var t = Root(g, "Sarkıt");
                    Pendant(t, top, drop - .1f, 0x010203);
                    Swap(t, Finish(0x010203, .6f), metal.M);
                    if (dark) { Swap(t, Shapes.Paint(0xf7e6bd, true), Finish(0xe6ddc8, .4f)); Swap(t, Shapes.Paint(0xffefc4, true), glow); }
                    break;
                }
                case 2:
                    Put(g, "Rozet", rosette = rosette ? rosette : Turned(new Vector2(0, 0), new Vector2(70, 0), new Vector2(66, -12), new Vector2(24, -34), new Vector2(0, -36)), metal.M, top);
                    Put(g, "Çubuk", Tube(new[] { top, top + P(0, -drop, 0) }, .009f, 8), metal.M);
                    Put(g, "Yaka", collar = collar ? collar : Turned(new Vector2(0, 60), new Vector2(18, 58), new Vector2(34, 30), new Vector2(58, 10), new Vector2(60, 0), new Vector2(0, 0)), metal.M, top + P(0, -drop - .03f, 0));
                    Ball(g, top + P(0, -drop - .15f, 0), Vector3.one * .27f, 0xfff4dc, true).GetComponent<Renderer>().sharedMaterial = dark ? Finish(0xe8e2d4, .7f) : Shapes.Paint(0xfff0d2, true);
                    break;
                case 3:
                    Disc(g, top + P(0, -.015f, 0), .09f, .03f, 0x3a2a1c);
                    Disc(g, top + P(0, -drop / 2, 0), .012f, drop, 0x2a2018);
                    Put(g, "Sepet", Basket(), metal.M, top + P(0, -drop - .24f, 0));
                    Ball(g, top + P(0, -drop - .12f, 0), Vector3.one * .1f, 0xffefc4, true).GetComponent<Renderer>().sharedMaterial = glow;
                    break;
                case 4:
                {
                    // Cami kandili: üç zincir, geniş ağızlı renkli cam, altın bilezikler.
                    var c = top + P(0, -drop - .16f, 0);
                    Put(g, "Cam", kandil = kandil ? kandil : Lathe(new Vector2(0, -130), new Vector2(26, -128), new Vector2(34, -112), new Vector2(82, -70), new Vector2(104, -20), new Vector2(86, 34), new Vector2(66, 62), new Vector2(98, 118), new Vector2(94, 118), new Vector2(60, 62)), metal.M, c);
                    foreach (var (y, rr) in new[] { (.118f, .098f), (.062f, .068f), (-.02f, .106f), (-.112f, .036f) }) Put(g, "Bilezik", Tube(Arc(c + P(0, y, 0), rr, 0, 345, 23), .006f, 6, true), Gold);
                    for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, i * 120, 0) * P(0, 0, .1f); Line(g, c + P(q.x, .118f, q.z), top + P(0, -.03f, 0), .006f, 0xb98d45); }
                    Put(g, "Rozet", rosette = rosette ? rosette : Turned(new Vector2(0, 0), new Vector2(70, 0), new Vector2(66, -12), new Vector2(24, -34), new Vector2(0, -36)), Gold, top);
                    Line(g, c + P(0, -.13f, 0), c + P(0, -.24f, 0), .010f, 0xb01c24);
                    break;
                }
                default:
                    // Avize ağırdır: iki yerden birine kurulur, ötekinde küçüğü asılır.
                    var chandelier = Root(g, "Avize yeri");
                    Chandelier(chandelier, top, small ? .5f : .72f, small || n % 2 == 1 ? .24f : .42f, 5 + n);
                    Swap(chandelier, Gold, metal.M);
                    if (dark) { Swap(chandelier, Shapes.Paint(0xfff0cc, true), glow); Swap(chandelier, Shapes.Paint(0xfff3d6, true), Finish(0xf6ead4, .96f, .15f)); }
                    break;
            }
        }
        static Mesh socket, bulb, rosette, collar, kandil, basket;

        // Hasır sarkıt: örgü dokusu çevreye sarılsın diye elle dokulanır.
        static Mesh Basket()
        {
            if (basket) return basket;
            const int Sides = 28;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            var profile = new[] { (.04f, .24f), (.13f, .215f), (.20f, .15f), (.235f, .07f), (.225f, 0f) };
            for (int side = 0; side < 2; side++)
                for (int j = 0; j < profile.Length; j++)
                    for (int s = 0; s <= Sides; s++)
                    {
                        float a = s * 2 * Mathf.PI / Sides;
                        v.Add(P(Mathf.Sin(a) * profile[j].Item1, profile[j].Item2, Mathf.Cos(a) * profile[j].Item1));
                        uv.Add(new(s / (float)Sides * 3, j * .16f));
                    }
            int ring = Sides + 1, half = ring * profile.Length;
            for (int j = 0; j + 1 < profile.Length; j++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = j * ring + s, b = a + ring;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    t.AddRange(new[] { half + a, half + a + 1, half + b, half + a + 1, half + b + 1, half + b });
                }
            basket = new Mesh { name = "Sepet" };
            basket.SetVertices(v);
            basket.SetUVs(0, uv);
            basket.SetTriangles(t, 0);
            basket.RecalculateNormals();
            basket.RecalculateBounds();
            return basket;
        }
    }
}
