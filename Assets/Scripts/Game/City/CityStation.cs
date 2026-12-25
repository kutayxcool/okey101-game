using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// RichCity Akaryakıt: Fener Yolu'nun batısında dört pompa, sundurma, market, hava ve su köşesi. Motorla pompaya yanaşılır, R ile
    /// depo dolar; motordan inilmişse pompaya bakıp E'ye basılır. Marketten alınan çantaya girer.
    /// Yerel çerçeve: köken kaldırımın kenarı, +Z yola bakar, arsa -Z yönünde on yedi metre derindir; +X güneydir.
    /// </summary>
    internal sealed class CityStation : MonoBehaviour
    {
        internal static CityStation Current { get; private set; }
        const float Half = (RichCity.StationTo - RichCity.StationFrom) / 2, Deep = 17, Edge = RichCity.East - 5.5f, Mid = (RichCity.StationFrom + RichCity.StationTo) / 2;
        const float MarketWest = -6, MarketEast = 9, Front = -13.2f, DoorX = 1.5f;
        static readonly Vector2[] pumps = { new(-1.95f, -4.6f), new(1.95f, -4.6f), new(-1.95f, -9.0f), new(1.95f, -9.0f) };

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        /// <summary>Evin kökündeki nokta, arsanın kendi çerçevesinde (x, z).</summary>
        static Vector2 Local(float x, float z) => new(Mid - z, x - Edge);
        /// <summary>Benzinliğin arsasında mı?</summary>
        internal static bool Over(Vector3 at) { var p = Local(at.x, at.z); return Mathf.Abs(p.x) < Half && p.y < .5f && p.y > -Deep; }
        /// <summary>Arsadaki nokta, evin kökünün uzayında.</summary>
        internal static Vector3 There(float x, float y, float z) => new(Edge + z, Apartman.StreetY + y, Mid - x);

        CareerRunner runner;
        Transform live;
        Bystander attendant, clerk;
        AudioSource flow;
        readonly TextMesh[,] litres = new TextMesh[4, 2], money = new TextMesh[4, 2];
        CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Edge - StreetBuilder.Offset.x, 0, Mid);
            var g = Group(statik, "Benzinlik", at, 90);
            var night = Group(lamps, "Benzinlik ışıkları", at, 90);
            var live = Group(root, "Benzinlik canlı", at, 90);
            var me = live.gameObject.AddComponent<CityStation>();
            (me.runner, me.live) = (owner, live);
            var r = new System.Random(61);
            Yard(g, r);
            Canopy(g, night);
            me.Pumps(g);
            me.Market(g, r);
            Corner(g, r);
            Totem(g, night);
            me.People();
            me.flow = CitySounds.Loop(live.gameObject, CitySounds.Pump, 26);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        // ---------- Avlu ----------

        /// <summary>edge: kaldırımın eni.</summary>
        internal static void Apron(Transform g, float x0, float x1, float edge = 2)
        {
            // Kaldırımdan geçen giriş: boyalı asfalt şerit ve yola inen rampa.
            var tar = Finish(0x4c4d50, .18f);
            Slab(g, P((x0 + x1) / 2, .118f, edge / 2), P(x1 - x0, .02f, edge), Asphalt, 4, false, "Giriş");
            Slant(g, x0, x1, edge, .066f, edge + .55f, -.054f, .06f, tar);
            foreach (float x in new[] { x0, x1 })
            {
                Block(g, P(x, .15f, edge / 2), P(.14f, .07f, edge), Finish(0xe8c23a, .3f), 0);
                for (float z = .2f; z < edge - .3f; z += .8f) Box(g, P(x, .1865f, z + .2f), P(.141f, .004f, .4f), 0x1c1c1e);
            }
        }

        internal static void Stain(Transform g, float x, float z, float w)
        {
            Disc(g, P(x, .1225f, z), w, .005f, 0x3a3936);
            Disc(g, P(x + w * .3f, .1245f, z - w * .2f), w * .55f, .005f, 0x2a2927);
        }

        static void Yard(Transform g, System.Random r)
        {
            Slab(g, P(0, .06f, -Deep / 2), P(Half * 2, .12f, Deep), CityYard.Lot, 3, true, "Beton zemin");
            Apron(g, -11.6f, -5.4f);
            Apron(g, 5.4f, 11.6f);
            foreach (var (x, z, w) in new[] { (-2.4f, -6.9f, 1.0f), (2.6f, -2.7f, .8f), (.6f, -10.9f, 1.2f), (-8.4f, -5.8f, .7f), (8.8f, -8.2f, .9f) }) Stain(g, x, z, w);
            // Yerdeki oklar: girişten çıkışa.
            void Arrow(float x, float z)
            {
                Box(g, P(x, .1225f, z), P(1.5f, .005f, .14f), 0xe8e4d4);
                foreach (int s in new[] { -1, 1 }) Box(g, P(x + .62f, .1225f, z + s * .19f), P(.62f, .005f, .14f), 0xe8e4d4).localEulerAngles = P(0, s * 38, 0);
            }
            foreach (float z in new[] { -2.4f, -6.8f }) foreach (float x in new[] { -7.4f, 6.4f }) Arrow(x, z);
            // Yan ve arka duvarlar, arkasında ağaçlar ve arka sokağın evleri.
            foreach (int s in new[] { -1, 1 })
            {
                Slab(g, P(s * (Half - .1f), 1.17f, -Deep / 2 - .3f), P(.2f, 2.1f, Deep - .6f), Plaster(0xd8d4c6), 3, true, "Duvar");
                Box(g, P(s * (Half - .1f), 2.26f, -Deep / 2 - .3f), P(.28f, .08f, Deep - .6f), 0xb23028);
            }
            Slab(g, P(0, 1.4f, -Deep + .1f), P(Half * 2 - .4f, 2.6f, .2f), Plaster(0xd8d4c6), 3, true, "Arka duvar");
            Box(g, P(0, 2.74f, -Deep + .1f), P(Half * 2 - .4f, .08f, .28f), 0xb23028);
            Backdrop(g, Half, Deep, r);
            // Ön tarh: bordür, toprak, şimşir ve çiçek.
            Soft(g, P(0, .22f, -.62f), P(8.6f, .22f, .86f), .05f, Finish(0xb8b2a4, .2f));
            Block(g, P(0, .335f, -.62f), P(8.3f, .02f, .62f), Finish(0x3a2c20, .05f), 0);
            int[] blooms = { 0xe04a5a, 0xf0c838, 0xf2f0ea, 0xd878b0 };
            for (int i = 0; i < 22; i++)
            {
                float x = -4.0f + i * .38f;
                if (Mathf.Abs(x) < .55f) continue;
                Ball(g, P(x, .48f, -.66f + (i % 2) * .08f), P(.46f, .40f, .46f), i % 2 == 0 ? 0x3f6a34 : 0x4a7a3c);
                for (int k = 0; k < 3; k++) Ball(g, P(x + (float)r.NextDouble() * .3f - .15f, .60f + (float)r.NextDouble() * .08f, -.60f + (float)r.NextDouble() * .24f), Vector3.one * .07f, blooms[(i + k) % 4]);
            }
            Blocker(g, P(0, .5f, -.62f), P(8.6f, .9f, .86f));
        }

        /// <summary>Arsanın arkası: duvarın üstünden görünen ağaçlar ve arka sokağın apartmanları.</summary>
        internal static void Backdrop(Transform g, float half, float deep, System.Random r, bool houses = true)
        {
            if (houses) Building(g, "Arka sokak evi", P(-half * .52f, 0, -deep - 4.2f), 0, half * .96f, 8, 4, 0xcdbba0, r);
            if (houses) Building(g, "Arka sokak evi", P(half * .47f, 0, -deep - 4.8f), 0, half * 1.02f, 8, 3, 0xb9c0b4, r);
            foreach (float x in new[] { -half * .8f, -half * .1f, half * .62f }) Tree(g, P(x, 0, -deep - 1.9f), r);
        }

        // ---------- Sundurma ----------

        static void Canopy(Transform g, Transform night)
        {
            const float X = 7.4f, Z0 = -1.5f, Z1 = -12.0f, Low = 4.5f, High = 5.45f, C = (Z0 + Z1) / 2, D = Z0 - Z1;
            var white = Finish(0xf0efea, .5f);
            var red = Finish(0xc8281e, .62f);
            var navy = Finish(0x16284e, .6f);
            Block(g, P(0, Low + .06f, C), P(2 * X - .2f, .12f, D - .2f), white, 0);
            for (float z = Z0 - 1; z > Z1; z -= 1.05f) Box(g, P(0, Low - .003f, z), P(2 * X - .3f, .008f, .03f), 0xcfcdc6);
            Block(g, P(0, High - .10f, C), P(2 * X - .1f, .1f, D - .1f), Finish(0x8a8c8e, .2f), 0);
            // Alın: beyaz, kırmızı, lacivert şerit ve alttan aydınlatan ince çizgi.
            foreach (var (at, size) in new[] { (P(0, 0, Z0), P(2 * X, 0, .12f)), (P(0, 0, Z1), P(2 * X, 0, .12f)), (P(-X, 0, C), P(.12f, 0, D + .12f)), (P(X, 0, C), P(.12f, 0, D + .12f)) })
            {
                Block(g, at + P(0, 5.30f, 0), size + P(.02f, .34f, .02f), white, 0);
                Block(g, at + P(0, 4.88f, 0), size + P(0, .50f, 0), red, 0);
                Block(g, at + P(0, 4.57f, 0), size + P(.02f, .12f, .02f), navy, 0);
                Box(g, at + P(0, 5.105f, 0), size + P(.05f, .035f, .05f), 0xfff2d8, true);
            }
            foreach (var (z, yaw) in new[] { (Z0 + .068f, 180f), (Z1 - .068f, 0f) })
            {
                Sign(g, "RICHCITY AKARYAKIT", P(0, 4.875f, z), .40f, new Color(1, .97f, .90f), yaw);
                foreach (int s in new[] { -1, 1 }) Badge(g, P(s * 6.1f, 4.88f, z), yaw, .40f);
            }
            foreach (int s in new[] { -1, 1 }) Sign(g, "RICHCITY", P(s * (X + .068f), 4.875f, C), .40f, new Color(1, .97f, .90f), s > 0 ? -90 : 90);
            // Direkler adaların uçlarında.
            foreach (float z in new[] { -4.6f, -9.0f })
                foreach (int s in new[] { -1, 1 })
                {
                    Block(g, P(s * 4.5f, 2.4f, z), P(.34f, 4.2f, .34f), white, 0);
                    Block(g, P(s * 4.5f, .92f, z), P(.37f, 1.3f, .37f), red, 0);
                    Block(g, P(s * 4.5f, 1.62f, z), P(.38f, .08f, .38f), navy, 0);
                    Blocker(g, P(s * 4.5f, 1.5f, z), P(.38f, 3, .38f));
                }
            // Tavana gömülü ışıklar.
            foreach (float z in new[] { -3.1f, -6.8f, -10.5f })
                foreach (float x in new[] { -4.8f, 0f, 4.8f })
                {
                    Box(g, P(x, Low - .012f, z), P(1.28f, .03f, .70f), 0xbfc2c4);
                    Box(g, P(x, Low - .022f, z), P(1.16f, .03f, .58f), 0xf6fbff, true);
                }
            foreach (var (x, z) in new[] { (-4.4f, -4.4f), (4.4f, -4.4f), (-4.4f, -9.2f), (4.4f, -9.2f) }) Lamp(night, P(x, Low - .5f, z), 6.2f, new Color(.93f, .97f, 1), 9);
        }

        // Yuvarlak marka: kırmızı zeminde altın taç yerine iki harf.
        static void Badge(Transform g, Vector3 at, float yaw, float size)
        {
            var b = Group(g, "Marka", at, yaw + 180);
            Disc(b, P(0, 0, .004f), size, .012f, 0xf4f2ea).localEulerAngles = P(90, 0, 0);
            Disc(b, P(0, 0, .010f), size * .88f, .012f, 0x16284e).localEulerAngles = P(90, 0, 0);
            Sign(b, "RC", P(0, 0, .020f), size * .42f, new Color(1, .82f, .30f), 180);
        }

        static void Totem(Transform g, Transform night)
        {
            var t = Group(g, "Fiyat direği", P(0, .2f, -.58f), 90);
            var red = Finish(0xc8281e, .6f);
            foreach (int s in new[] { -1, 1 }) Block(t, P(s * .52f, 1.4f, 0), P(.12f, 2.8f, .12f), Finish(0xd8d6d0, .5f), 0);
            Soft(t, P(0, 4.05f, 0), P(1.36f, 2.9f, .26f), .04f, Finish(0x16284e, .6f));
            Soft(t, P(0, 5.95f, 0), P(1.44f, 1.0f, .30f), .05f, red);
            foreach (float yaw in new[] { 0f, 180f })
            {
                var f = Group(t, "Yüz", P(0, 0, 0), yaw);
                Badge(f, P(0, 6.10f, .155f), 180, .52f);
                Sign(f, "RICHCITY", P(0, 5.62f, .158f), .19f, Color.white, 180);
                for (int i = 0; i < 4; i++)
                {
                    var (name, price, lamp) = new[] { ("BENZİN", CareerState.LitrePrice + ",00", 0xffd23a), ("MOTORİN", "28,50", 0xff5a3c), ("OTOGAZ", "14,20", 0x5cf08a), ("MARKET", "24 SAAT", 0x9ad8ff) }[i];
                    float y = 5.10f - i * .68f;
                    Sign(f, name, P(0, y + .16f, .134f), .13f, new Color(.86f, .88f, .94f), 180);
                    Box(f, P(0, y - .10f, .131f), P(1.12f, .34f, .012f), 0x0a0c10);
                    Sign(f, price, P(0, y - .10f, .140f), .25f, Rgb(lamp), 180);
                }
            }
            Blocker(t, P(0, 1.5f, 0), P(1.2f, 3, .3f));
            Lamp(night, t.localPosition + P(1.6f, 4.6f, 1.2f), 1.6f, new Color(1, .92f, .8f), 6);
        }

        // ---------- Pompalar ----------

        void Pumps(Transform g)
        {
            var kerb = Finish(0xd8d4c8, .2f);
            foreach (float z in new[] { -4.6f, -9.0f })
            {
                Soft(g, P(0, .19f, z), P(10.2f, .16f, 1.0f), .05f, kerb);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Box(g, P(s * (5.02f - i * .17f), .20f, z), P(.085f, .15f, 1.012f), i % 2 == 0 ? 0xe8b820 : 0x1c1c1e);
                Blocker(g, P(0, .7f, z), P(10.2f, 1.2f, .9f));
                // Kova ve silecek, yangın tüpü, çöp kutusu.
                Disc(g, P(-3.4f, .40f, z), .26f, .26f, 0x2a5a9a);
                Line(g, P(-3.4f, .42f, z), P(-3.30f, .95f, z + .06f), .022f, 0x2a2c30);
                Box(g, P(-3.29f, .97f, z + .06f), P(.26f, .05f, .05f), 0x18181a);
                Disc(g, P(3.4f, .50f, z - .12f), .15f, .44f, 0xc02418);
                Disc(g, P(3.4f, .76f, z - .12f), .07f, .10f, 0x1c1c1e);
                Soft(g, P(3.4f, .56f, z + .22f), P(.30f, .56f, .26f), .03f, Finish(0x4a6a5a, .35f));
            }
            for (int i = 0; i < pumps.Length; i++) Dispenser(g, i);
        }

        void Dispenser(Transform g, int n)
        {
            var at = P(pumps[n].x, .27f, pumps[n].y);
            var b = Group(g, "Pompa", at);
            var white = Finish(0xecebe6, .55f);
            var red = Finish(0xc8281e, .62f);
            var black = Finish(0x141518, .4f);
            Soft(b, P(0, .43f, 0), P(1.06f, .86f, .50f), .035f, white);
            Block(b, P(0, .05f, 0), P(1.10f, .10f, .54f), Finish(0x3a3c40, .3f), 0);
            foreach (int s in new[] { -1, 1 }) Soft(b, P(s * .47f, 1.18f, 0), P(.14f, .70f, .44f), .03f, red);
            Soft(b, P(0, 1.18f, 0), P(.86f, .66f, .40f), .02f, black);
            Soft(b, P(0, 1.60f, 0), P(1.12f, .22f, .48f), .04f, red);
            for (int f = 0; f < 2; f++)
            {
                var face = Group(b, "Yüz", default, f == 0 ? 0 : 180);
                Box(face, P(0, 1.33f, .201f), P(.62f, .20f, .012f), 0x9fc4a8);
                Box(face, P(0, 1.08f, .201f), P(.62f, .20f, .012f), 0x9fc4a8);
                Sign(face, "TUTAR", P(-.355f, 1.33f, .2035f), .036f, new Color(.9f, .9f, .9f), 180).transform.localEulerAngles = P(0, 180, 90);
                Sign(face, "LİTRE", P(-.355f, 1.08f, .2035f), .036f, new Color(.9f, .9f, .9f), 180).transform.localEulerAngles = P(0, 180, 90);
                Sign(face, "POMPA " + (n + 1), P(0, 1.60f, .244f), .13f, Color.white, 180);
                Sign(face, "KURŞUNSUZ  " + CareerState.LitrePrice + ",00", P(0, .74f, .254f), .052f, new Color(.12f, .14f, .2f), 180);
                // Tabanca yuvaları ve sarkan hortumlar.
                foreach (int s in new[] { -1, 1 })
                {
                    int tone = s < 0 ? 0x2a8a48 : 0x1c1c1e;
                    Soft(face, P(s * .30f, .52f, .262f), P(.17f, .30f, .05f), .02f, black);
                    Nozzle(Group(face, "Tabanca", P(s * .30f, .57f, .315f), 0), tone);
                    Put(face, "Hortum", Tube(Smooth(6, P(s * .30f, .47f, .33f), P(s * .33f, .24f, .40f), P(s * .47f, .22f, .38f), P(s * .55f, .60f, .30f), P(s * .545f, 1.46f, .16f)), .014f, 6), black);
                }
                var l = live;
                var ink = new Color(.05f, .09f, .06f);
                var into = Group(l, "Pompa ekranı", at, f == 0 ? 0 : 180);
                money[n, f] = Sign(into, "0,00", P(.02f, 1.33f, .2095f), .135f, ink, 180);
                litres[n, f] = Sign(into, "0,00", P(.02f, 1.08f, .2095f), .135f, ink, 180);
            }
            var hit = Root(live, "Pompa", at + P(0, .85f, 0)).gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.2f, 1.7f, .62f);
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => Near(n) is { } d ? $"{CareerState.RideModels[d.model].Name} deposunu doldur  ·  {(S.Litre == 0 ? "bedava" : Interface.Cash(CareerState.FillPrice(d)))}" : "";
            act.Blocked = () => filling != null ? "Depo doluyor" : !S.Rides.Exists(o => CareerState.RideModels[o.model].Petrol) ? "Benzin litresi " + Interface.Cash(CareerState.LitrePrice) : Near(n) is not { } d ? "Aracını pompanın yanına çek" : CareerState.FillPrice(d) == 0 ? "Deposu dolu" : S.Money <= 0 ? "Yakıt parası yok" : null;
            act.Use = () => { if (Near(n) is { } d) Begin(d, n); };
        }

        static void Nozzle(Transform n, int tone)
        {
            Soft(n, P(0, .05f, 0), P(.055f, .16f, .07f), .015f, Finish(tone, .45f));
            Soft(n, P(0, -.05f, .035f), P(.045f, .10f, .035f), .010f, Finish(0x1a1a1c, .4f));
            Put(n, "Ağız", Tube(Smooth(4, P(0, .11f, 0), P(0, .16f, -.03f), P(0, .19f, -.12f)), .011f, 8), Steel);
        }

        // ---------- Market ----------

        void Market(Transform g, System.Random r)
        {
            const float Back = -Deep + .2f, Top = 3.1f, Floor = .17f;
            float w = MarketEast - MarketWest, mid = (MarketWest + MarketEast) / 2, deep = Front - Back, cz = (Front + Back) / 2;
            var wall = Plaster(0xe8e4d8);
            var white = Finish(0xf0efea, .5f);
            var red = Finish(0xc8281e, .62f);
            var frame = Finish(0x3c4046, .55f, .3f);
            Slab(g, P(mid, Floor - .035f, cz), P(w - .02f, .07f, deep), TileFloor, 1.6f, true, "Market zemini");
            Slab(g, P(mid, Top / 2 + .1f, Back + .06f), P(w, Top, .12f), wall, 3, true, "Arka");
            foreach (float x in new[] { MarketWest + .08f, MarketEast - .08f }) Slab(g, P(x, Top / 2 + .1f, cz), P(.16f, Top, deep), wall, 3, true, "Yan");
            Block(g, P(mid, Top + .16f, cz + .3f), P(w + .3f, .16f, deep + .9f), white, 0);
            Block(g, P(mid, Top + .06f, cz), P(w - .3f, .05f, deep - .1f), Finish(0xf6f5f0, .2f), 0);
            // Alın.
            Block(g, P(mid, Top + .10f, Front + .72f), P(w + .3f, .72f, .10f), red, 0);
            foreach (float y in new[] { Top - .28f, Top + .48f }) Block(g, P(mid, y, Front + .74f), P(w + .34f, .06f, .12f), white, 0);
            Sign(g, "RICHCITY MARKET", P(mid, Top + .10f, Front + .775f), .42f, new Color(1, .97f, .9f), 180);
            Sign(g, "24 SAAT", P(MarketEast - 1.4f, Top + .10f, Front + .775f), .24f, new Color(1, .84f, .3f), 180);
            Box(g, P(mid, Top - .33f, Front + .70f), P(w, .025f, .05f), 0xfff2d8, true);
            // Vitrin: alüminyum kasa, cam, ortada açık duran sürgülü kapı.
            var glass = Bootstrap.Current.glass;
            void Post(float x) => Block(g, P(x, 1.45f, Front), P(.07f, 2.55f, .09f), frame, 0);
            float[] posts = { MarketWest + .20f, -4.0f, -2.1f, DoorX - .85f, DoorX + .85f, 4.2f, 6.0f, MarketEast - .20f };
            foreach (float x in posts) Post(x);
            foreach (float y in new[] { .22f, 2.70f }) foreach (var (a, b) in new[] { (posts[0], posts[3]), (posts[4], posts[7]) }) Block(g, P((a + b) / 2, y, Front), P(b - a, .09f, .09f), frame, 0);
            Block(g, P(DoorX, 2.70f, Front), P(1.7f, .16f, .14f), frame, 0);
            for (int i = 0; i < posts.Length - 1; i++)
            {
                if (i == 3) continue;
                float a = posts[i], b = posts[i + 1];
                if (glass) Block(live, P((a + b) / 2, 1.46f, Front), P(b - a - .07f, 2.40f, .012f), glass, 0x2d3440);
                Blocker(g, P((a + b) / 2, 1.4f, Front), P(b - a + .07f, 2.6f, .10f));
            }
            foreach (int s in new[] { -1, 1 })
            {
                // Kenara çekilmiş kapı kanatları.
                float x = DoorX + s * 1.28f;
                foreach (int k in new[] { -1, 1 }) Block(g, P(x + k * .37f, 1.42f, Front - .09f), P(.06f, 2.42f, .04f), frame, 0);
                foreach (float y in new[] { .24f, 2.60f }) Block(g, P(x, y, Front - .09f), P(.80f, .07f, .04f), frame, 0);
            }
            Soft(g, P(DoorX, .132f, Front + .62f), P(1.6f, .02f, .8f), .008f, Finish(0x2a2c30, .1f));
            // Vitrin kâğıtları.
            void Poster(float x, string big, string small, int tone)
            {
                Box(g, P(x, 1.75f, Front + .012f), P(1.0f, .66f, .006f), tone);
                Sign(g, big, P(x, 1.86f, Front + .018f), .17f, Color.white, 180);
                Sign(g, small, P(x, 1.62f, Front + .018f), .11f, new Color(1, .92f, .6f), 180);
            }
            Poster(-3.05f, "SİMİT", "sabah fırından", 0xb0561c);
            Poster(5.1f, "BUZ GİBİ", "ayran, su, soğuk şişe", 0x1f5a9a);
            Shelves(g, r, Back, Floor);
            // Tezgâh ve kasiyer: solda.
            var top = Finish(0x2c2e32, .6f);
            Block(g, P(-3.9f, .66f, -15.0f), P(.72f, .98f, 2.6f), Finish(0xb8322a, .5f), 0);
            Block(g, P(-3.9f, 1.18f, -15.0f), P(.84f, .06f, 2.72f), top, 0);
            Blocker(g, P(-3.9f, .7f, -15.0f), P(.84f, 1.2f, 2.72f));
            var till = Group(g, "Kasa", P(-3.98f, 1.21f, -15.5f), -90);
            Soft(till, P(0, .07f, 0), P(.40f, .14f, .38f), .02f, Finish(0x24262a, .4f));
            var screen = Soft(till, P(0, .27f, .06f), P(.34f, .24f, .03f), .01f, Finish(0x24262a, .4f));
            screen.localEulerAngles = P(-14, 0, 0);
            Box(till, P(0, .272f, .078f), P(.29f, .19f, .004f), 0x8ad0f0, true).localEulerAngles = P(-14, 0, 0);
            // Çakmaklar, sakızlar, simit camekânı.
            for (int i = 0; i < 8; i++) Box(g, P(-3.62f, 1.25f, -14.75f + i * .06f), P(.05f, .08f, .035f), new[] { 0xd83a2e, 0x2a7ad0, 0xf0c020, 0x38a058 }[i % 4]);
            for (int i = 0; i < 10; i++) Box(g, P(-3.66f + (i % 2) * .10f, 1.24f, -14.15f + i / 2 * .09f), P(.08f, .05f, .07f), new[] { 0xe878a8, 0x58c0d8, 0x90c848 }[i % 3]);
            for (int i = 0; i < 7; i++) Put(g, "Simit", Tube(Loop(.075f), .022f, 7, true), Finish(0xa8641e, .35f), P(-4.05f, 1.235f + i * .034f, -14.15f + (i % 2) * .02f));
            // Arkasındaki sigara dolabı.
            Block(g, P(MarketWest + .28f, 1.9f, -15.0f), P(.24f, 1.3f, 2.4f), Finish(0x3a2c22, .4f), 0);
            for (int y = 0; y < 4; y++) for (int i = 0; i < 18; i++) Box(g, P(MarketWest + .405f, 1.42f + y * .31f, -16.05f + i * .124f), P(.02f, .22f, .098f), new[] { 0xc83028, 0xf0ece0, 0x24407a, 0xd8a838, 0x2a6a48 }[(i * 7 + y * 3) % 5]);
            Box(g, P(MarketWest + .42f, 2.60f, -15.0f), P(.05f, .06f, 2.3f), 0xfff4dc, true);
            // İçerinin ışıkları gündüz de yanar.
            foreach (float x in new[] { -3.2f, 1.4f, 5.8f })
            {
                Box(g, P(x, Top + .028f, cz), P(1.7f, .02f, .34f), 0xf8fcff, true);
                Lamp(live, P(x, Top - .55f, cz), 2.6f, new Color(.95f, .98f, 1), 5.5f);
            }
            var hit = Root(live, "Tezgâh", P(-3.9f, 1.15f, -15.0f)).gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = P(.95f, .7f, 2.8f);
            Ask(hit.gameObject);
        }

        void Ask(GameObject at)
        {
            var act = at.AddComponent<HouseInteractable>();
            act.Prompt = "Alışveriş yap";
            act.Use = () => { if (clerk) clerk.Speak(3); runner.Ui.CounterPage("RichCity Market", "Hoş geldin, aldığın doğruca çantana girer.", Dishes.Market, pack: true); };
        }

        static System.Collections.Generic.List<Vector3> Loop(float radius)
        {
            var list = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 16; i++) { float a = i * 22.5f * Mathf.Deg2Rad; list.Add(P(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius)); }
            return list;
        }

        static readonly int[] packs = { 0xd83a2e, 0xf0b820, 0x2a6ab8, 0x38a058, 0xe87830, 0xf0ece0, 0x8a4aa0, 0x5ac0d0 };

        static void Shelves(Transform g, System.Random r, float back, float floor)
        {
            var metal = Finish(0xd8dadc, .5f);
            // Duvar rafları: dört kat, kutular ve paketler.
            void Rack(float x0, float x1, float z, float yaw, int rows)
            {
                float len = x1 - x0;
                var k = Group(g, "Raf", P((x0 + x1) / 2, floor, z), yaw);
                float tall = rows * .44f + .08f; // sırt sacı son rafın malını örtecek kadar
                Block(k, P(0, tall / 2, -.02f), P(len, tall, .04f), metal, 0);
                for (int y = 0; y < rows; y++)
                {
                    float h = .10f + y * .44f;
                    Block(k, P(0, h, .20f), P(len, .03f, .40f), metal, 0);
                    Box(k, P(0, h + .005f, .405f), P(len, .05f, .012f), y % 2 == 0 ? 0xf0c838 : 0xf4f2ea);
                    float at = -len / 2 + .08f;
                    while (at < len / 2 - .14f)
                    {
                        float w = .09f + (float)r.NextDouble() * .11f, high = .14f + (float)r.NextDouble() * .18f;
                        int tone = packs[r.Next(packs.Length)], count = 1 + r.Next(3);
                        for (int i = 0; i < count && at < len / 2 - .14f; i++, at += w + .012f)
                        {
                            Box(k, P(at + w / 2, h + .015f + high / 2, .24f), P(w, high, .22f), tone);
                            Box(k, P(at + w / 2, h + .015f + high * .58f, .352f), P(w * .8f, high * .26f, .004f), 0xf6f2e6);
                        }
                        at += .03f;
                    }
                }
                Blocker(k, P(0, .9f, .2f), P(len, 1.8f, .44f));
            }
            Rack(-2.6f, 4.6f, back + .14f, 0, 4);
            Rack(2.9f, 5.2f, -14.75f, 0, 3);
            Rack(2.9f, 5.2f, -14.83f, 180, 3);
            // Dolaplar: sağda, camın arkasında ışıklı şişeler.
            for (int d = 0; d < 3; d++)
            {
                float x = 5.55f + d * 1.10f;
                Block(g, P(x, 1.22f, back + .34f), P(1.06f, 2.10f, .56f), Finish(0x24272c, .5f), 0);
                Box(g, P(x, 1.22f, back + .626f), P(.92f, 1.86f, .012f), 0xdceefa, true);
                for (int y = 0; y < 4; y++)
                {
                    float h = .36f + y * .46f;
                    Box(g, P(x, h, back + .70f), P(.92f, .02f, .14f), 0xc8ccd0);
                    for (int i = 0; i < 8; i++)
                    {
                        int tone = (d, y) switch { (0, _) => i % 2 == 0 ? 0x9ad0f0 : 0xb8e0f4, (1, 0 or 1) => 0xf4f6f4, (1, _) => i < 4 ? 0xe8782a : 0x3a9a48, _ => y < 2 ? 0x6a3a14 : i % 2 == 0 ? 0xd02a20 : 0x20242a };
                        Disc(g, P(x - .39f + i * .111f, h + .13f, back + .70f), .078f, .22f, tone);
                        Disc(g, P(x - .39f + i * .111f, h + .27f, back + .70f), .032f, .07f, d == 1 && y < 2 ? 0x2a6ab8 : tone);
                    }
                }
                foreach (int s in new[] { -1, 1 }) Box(g, P(x + s * .50f, 1.22f, back + .79f), P(.05f, 2.0f, .05f), 0x3a3e44);
                foreach (float y in new[] { .24f, 2.20f }) Box(g, P(x, y, back + .79f), P(1.0f, .06f, .05f), 0x3a3e44);
                Box(g, P(x + .40f, 1.2f, back + .83f), P(.025f, .5f, .03f), 0xc8ccd0);
            }
            Blocker(g, P(6.65f, 1.2f, back + .45f), P(3.3f, 2.3f, .9f));
            Sign(g, "SOĞUK İÇECEK", P(6.65f, 2.52f, back + .13f), .20f, new Color(.12f, .36f, .62f), 180);
            Sign(g, "ATIŞTIRMALIK", P(1.0f, 2.30f, back + .13f), .20f, new Color(.72f, .15f, .10f), 180);
        }

        // ---------- Köşeler: hava ve su, tüp kafesi, dondurma dolabı ----------

        static void Corner(Transform g, System.Random r)
        {
            // Hava ve su direği.
            var a = Group(g, "Hava ve su", P(-12.2f, .12f, -6.0f), 90);
            Soft(a, P(0, .72f, 0), P(.52f, 1.44f, .36f), .04f, Finish(0x2a6ab8, .5f));
            Soft(a, P(0, 1.60f, 0), P(.60f, .34f, .40f), .04f, Finish(0xf0efea, .5f));
            Sign(a, "HAVA · SU", P(0, 1.60f, .206f), .12f, new Color(.10f, .25f, .5f), 180);
            Disc(a, P(0, 1.12f, .185f), .22f, .02f, 0xf4f2ea).localEulerAngles = P(90, 0, 0);
            Box(a, P(.03f, 1.15f, .198f), P(.09f, .012f, .004f), 0xc02418).localEulerAngles = P(0, 0, 40);
            foreach (var (x, tone) in new[] { (-.15f, 0x18181a), (.15f, 0x2a8a48) })
                for (int i = 0; i < 4; i++) Put(a, "Hortum", Tube(Loop(.13f + i * .005f), .012f, 6, true), Finish(tone, .3f), P(x, .72f, .20f + i * .022f)).localEulerAngles = P(90, 0, 0);
            Blocker(a, P(0, .9f, 0), P(.6f, 1.8f, .5f));
            // Tüp kafesi.
            var c = Group(g, "Tüp kafesi", P(-9.6f, .12f, -16.0f));
            Block(c, P(0, .05f, 0), P(2.8f, .10f, .9f), Finish(0x6a6e72, .3f), 0);
            Block(c, P(0, 1.72f, 0), P(2.9f, .06f, 1.0f), Finish(0x2a6ab8, .4f), 0);
            foreach (float x in new[] { -1.38f, 0, 1.38f }) foreach (int s in new[] { -1, 1 }) Box(c, P(x, .9f, s * .43f), P(.05f, 1.66f, .05f), 0x5a5e62);
            for (int y = 0; y < 2; y++)
                for (int i = 0; i < 7; i++)
                {
                    int tone = i % 3 == 0 ? 0x2a7ac0 : 0xc8ccd0;
                    Disc(c, P(-1.17f + i * .39f, .37f + y * .74f, .05f), .32f, .48f, tone);
                    Ball(c, P(-1.17f + i * .39f, .61f + y * .74f, .05f), P(.32f, .16f, .32f), tone);
                    Disc(c, P(-1.17f + i * .39f, .72f + y * .74f, .05f), .12f, .08f, 0x3a3c40);
                }
            Box(c, P(0, .86f, .05f), P(2.7f, .02f, .8f), 0x6a6e72);
            for (int i = 0; i < 19; i++) Box(c, P(-1.35f + i * .15f, .9f, .44f), P(.012f, 1.6f, .012f), 0x8a8e92);
            Sign(c, "TÜP DEPOZİTOSU KASADA", P(0, 1.90f, .47f), .13f, new Color(.95f, .95f, .95f), 180);
            Block(c, P(0, 1.90f, .44f), P(2.4f, .26f, .04f), Finish(0xc8281e, .5f), 0);
            Blocker(c, P(0, .95f, 0), P(2.9f, 1.9f, 1.0f));
            // Dondurma dolabı ve gazete sepeti marketin önünde.
            var i1 = Group(g, "Dondurma", P(7.2f, .12f, Front + .55f));
            Soft(i1, P(0, .44f, 0), P(1.5f, .80f, .68f), .05f, Finish(0xf4f4f2, .6f));
            Box(i1, P(0, .845f, 0), P(1.36f, .012f, .54f), 0x9ac8e0);
            Sign(i1, "DONDURMA", P(0, .50f, .346f), .20f, new Color(.85f, .20f, .42f), 180);
            foreach (int s in new[] { -1, 1 }) Ball(i1, P(s * .56f, .50f, .34f), P(.17f, .17f, .03f), s < 0 ? 0xf0a0c0 : 0x9a5a30);
            Blocker(i1, P(0, .45f, 0), P(1.5f, .9f, .7f));
            // Yıkama yeri: sağda, iki duvarın arasında.
            var w = Group(g, "Yıkama", P(11.1f, .12f, -14.2f));
            foreach (int s in new[] { -1, 1 })
            {
                Slab(w, P(s * 1.55f, 1.2f, 0), P(.12f, 2.4f, 5.0f), Plaster(0xa8c8d8), 2, true, "Yıkama duvarı");
                Box(w, P(s * 1.55f, 2.42f, 0), P(.18f, .06f, 5.06f), 0x2a6ab8);
            }
            Block(w, P(0, 2.78f, 0), P(3.5f, .10f, 5.3f), Finish(0x2a6ab8, .4f), 0);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -2.4f, 2.4f }) Box(w, P(s * 1.55f, 2.58f, z), P(.10f, .32f, .10f), 0x3a3e44);
            Block(w, P(0, 2.98f, 2.66f), P(3.5f, .42f, .08f), Finish(0xf0efea, .5f), 0);
            Sign(w, "KENDİN YIKA", P(0, 2.98f, 2.705f), .26f, new Color(.12f, .36f, .68f), 180);
            Block(w, P(0, .004f, .6f), P(.24f, .012f, 3.4f), Finish(0x3a3c40, .4f), 0);
            for (int i = 0; i < 14; i++) Box(w, P(0, .0125f, -.98f + i * .24f), P(.20f, .006f, .05f), 0x8a8e92);
            Soft(w, P(-1.36f, .74f, -1.2f), P(.22f, .8f, .5f), .03f, Finish(0xf0c020, .5f));
            for (int i = 0; i < 4; i++) Put(w, "Hortum", Tube(Loop(.17f + i * .006f), .013f, 6, true), Finish(0x18181a, .3f), P(-1.40f + i * .026f, 1.62f, -.2f)).localEulerAngles = P(0, 0, 90);
            Line(w, P(-1.40f, .15f, .5f), P(-1.42f, 1.2f, .58f), .022f, 0x8a8e92);
            // Pompadaki ve kenardaki arabalar.
            void Car(float x, float z, float yaw, int tone, CarStyle style)
            {
                var car = Automobile(g, P(x, .12f, z), yaw, tone, style);
                var hit = car.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, .7f, 0);
                hit.size = P(4.4f, 1.4f, 1.8f);
            }
            Car(-1.6f, -11.0f, 180, 0x2a4a72, CarStyle.Sedan);
            Car(-11.2f, -10.6f, 90, 0xb8b4aa, CarStyle.Hatch);
        }

        // ---------- Kişiler ----------

        void People()
        {
            attendant = Stand(live, "Pompacı Sefa", P(0, .27f, -4.6f), 0, 5, 1, 1);
            if (attendant)
            {
                var act = attendant.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Pompacı Sefa'yla konuş";
                act.Use = () =>
                {
                    attendant.Speak(3);
                    for (int n = 0; n < pumps.Length; n++) if (filling == null && Near(n) is { } d && CareerState.FillPrice(d) > 0 && S.Money > 0) { Begin(d, n); return; }
                    runner.Ui.Toast(S.Rides.Exists(o => CareerState.RideModels[o.model].Petrol) ? "Sefa: “Pompaya yanaş, R'ye bas, gerisi bende.”" : "Sefa: “Benzin yakan aracın yok mu? Bizim Sokak'ta Veysel Usta satıyor.”");
                };
            }
            clerk = Stand(live, "Kasiyer", P(-4.95f, .17f, -15.0f), 90, 3, 3, 2);
            if (clerk) Ask(clerk.gameObject);
        }

        // ---------- Depo doldurma ----------

        RideData filling;
        int pump, side;
        float poured, want, rate, showUntil;
        Transform hose;
        internal bool Filling(RideData d) => filling == d;
        /// <summary>Göstergede görünen yakıt: dolarken akanı da sayar.</summary>
        internal static float Gauge(RideData d) => CareerState.Fuel(d) + (Current && Current.filling == d ? Current.poured / CareerState.RideModels[d.model].Tank * 100 : 0);
        internal float Poured => poured;

        /// <summary>Marketin içi: araçla girilmez.</summary>
        internal static bool Indoors(Vector3 at)
        {
            var p = Local(at.x, at.z);
            return p.x > MarketWest - .2f && p.x < MarketEast + .2f && p.y < Front + .15f && p.y > -Deep;
        }

        // Aracın pompaya uzaklığı; araba boyunun yarısı kadar ileride ya da geride de durabilir.
        static float Reach(RideData d, int n)
        {
            var p = Local(d.x, d.z);
            return Mathf.Max(Mathf.Abs(p.x - pumps[n].x) - (CareerState.RideModels[d.model].Car ? 1.6f : .5f), 0) + Mathf.Abs(p.y - pumps[n].y) * .8f;
        }

        // Pompanın yanında duran, benzin yakan araç.
        RideData Near(int n)
        {
            RideData best = null;
            float far = 2.6f;
            foreach (var d in S.Rides)
            {
                if (!CareerState.RideModels[d.model].Petrol) continue;
                float away = Reach(d, n);
                if (away < far) (far, best) = (away, d);
            }
            return best;
        }

        /// <summary>Sürenin yanındaki pompa: R'nin yapacağı iş.</summary>
        internal (string prompt, System.Action go)? Serve(RideData d)
        {
            var p = Local(d.x, d.z);
            if (!CareerState.RideModels[d.model].Petrol || Mathf.Abs(p.x) > Half || p.y > 1 || p.y < -Deep) return null;
            if (filling == d) return ("Tabancayı çek", () => Fill(true));
            if (filling != null) return null;
            int best = -1;
            float far = 2.4f;
            for (int n = 0; n < pumps.Length; n++)
            {
                float away = Reach(d, n);
                if (away < far) (far, best) = (away, n);
            }
            if (best < 0) return null;
            int cost = CareerState.FillPrice(d);
            if (cost == 0 || S.Money <= 0) return null;
            return (S.Litre == 0 ? "Depoyu doldur, istasyon senin" : $"Depoyu doldur  {Interface.Cash(cost)}", () => Begin(d, best));
        }

        void Begin(RideData d, int n)
        {
            if (filling != null || CareerState.FillPrice(d) == 0 || S.Money <= 0) return;
            (filling, pump, poured) = (d, n, 0);
            want = S.Litre == 0 ? CareerState.Missing(d) : Mathf.Min(CareerState.Missing(d), S.Money / (float)S.Litre);
            rate = want / Mathf.Clamp(want * .6f, 1.6f, 6.5f);
            var p = Local(d.x, d.z);
            side = p.y > pumps[n].y ? 0 : 1;
            CityRides.Current.Still(d);
            // Hortum pompadan depoya uzanır.
            hose = Root(live, "Dolum hortumu");
            var tank = live.InverseTransformPoint(CityRides.Current.Tank(d, live.TransformPoint(P(pumps[n].x, 1, pumps[n].y))));
            float s = Mathf.Sign(tank.x - pumps[n].x), z = side == 0 ? 1 : -1;
            var a = P(pumps[n].x + s * .545f, 1.70f, pumps[n].y + z * .16f);
            var mid = Vector3.Lerp(a, tank, .5f);
            mid.y = .42f;
            Put(hose, "Hortum", Tube(Smooth(8, a, Vector3.Lerp(a, mid, .55f) + Vector3.down * .25f, mid, Vector3.Lerp(mid, tank, .6f) + Vector3.up * .10f, tank + Vector3.up * .16f), .015f, 7), Finish(0x141518, .4f));
            Nozzle(Group(hose, "Tabanca", tank + Vector3.up * .10f), 0x2a8a48);
            foreach (var c in hose.GetComponentsInChildren<Collider>(true)) Destroy(c);
            StreetBuilder.SetLayer(hose, StreetBuilder.Outside);
            flow.volume = .5f * KiraathanePeople.Volume;
            flow.mute = KiraathanePeople.Quiet;
            flow.Play();
            flow.PlayOneShot(CitySounds.Clunk, .8f);
            if (attendant) attendant.Speak(2);
        }

        // early: oyuncu tabancayı erken çekti; akan kadar öder.
        void Fill(bool early)
        {
            var d = filling;
            filling = null;
            var (got, paid) = S.Refuel(d, early ? poured : float.MaxValue);
            if (hose) Destroy(hose.gameObject);
            flow.Stop();
            flow.PlayOneShot(CitySounds.Clunk, .8f * KiraathanePeople.Volume);
            for (int f = 0; f < 2; f++) Show(pump, f, got, paid);
            showUntil = Time.time + 12;
            if (paid == 0) return;
            runner.MoneyChanged();
            runner.Ui.Toast(CareerState.Fuel(d) > 99 ? $"Depo doldu: {got:N1} litre, {Interface.Cash(paid)}" : $"{got:N1} litre alındı, {Interface.Cash(paid)}. Depo %{Mathf.RoundToInt(CareerState.Fuel(d))}");
            Debug.Log($"OKEY benzinlik {got:F2} litre ödenen={paid} depo=%{CareerState.Fuel(d):F0}");
            CareerMode.Save();
        }

        void Show(int n, int f, float l, float pay)
        {
            litres[n, f].text = l.ToString("N2");
            money[n, f].text = pay.ToString("N2");
        }

        void Update()
        {
            if (filling == null)
            {
                if (showUntil > 0 && Time.time > showUntil) { showUntil = 0; for (int n = 0; n < 4; n++) for (int f = 0; f < 2; f++) Show(n, f, 0, 0); }
                return;
            }
            // Araç satıldı ya da kariyer bitti.
            if (!S.Rides.Contains(filling)) { filling = null; if (hose) Destroy(hose.gameObject); flow.Stop(); return; }
            poured = Mathf.Min(want, poured + rate * Time.deltaTime);
            for (int f = 0; f < 2; f++) Show(pump, f, poured, poured * S.Litre);
            if (poured >= want) Fill(false);
        }
    }
}
