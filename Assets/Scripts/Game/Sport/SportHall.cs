using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Mahalle Bilardo Salonu: sekiz top ve üç bant masası, iki dart hattı, bar. Kariyerde sokakta, çok oyunculuda
    // odanın kendisidir. Yerel çerçeve: iç alan x∈[-5.2,5.2], z∈[-5.4,5.4]; ön cephe z=+5.4 (sokağa bakar).
    internal static partial class SportHall
    {
        internal const float HalfX = 5.2f, HalfZ = 5.4f, Height = 3.2f;
        internal const float LampDrop = 1.66f; // masa lambasının yerden yüksekliği

        // Oyun yerleri: (oyun, çeşit, yeri, yönü). Bilardoda masanın uzun kenarı yerel x'tir; dartta yer, atış
        // çizgisinin ortasıdır ve tahta yerel +Z yönündedir.
        internal static readonly (int game, int variant, Vector2 at, float yaw)[] Spots =
        {
            (RoomRules.Bilardo, 0, new(-2.2f, 2.75f), 0),
            (RoomRules.Bilardo, 1, new(-2.0f, -1.25f), 0),
            (RoomRules.Dart, 0, new(HalfX - .08f - SportKit.Oche, 1.05f), 90),
            (RoomRules.Dart, 0, new(HalfX - .08f - SportKit.Oche, 2.85f), 90),
        };

        internal static int SpotOf(int game, int variant) => game == RoomRules.Dart ? 0 + 2 : variant == 1 ? 1 : 0;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static int ClothOf(int variant) => variant == 1 ? 0x1f6238 : 0x17528f;
        internal static int WoodOf(int variant) => variant == 1 ? 0x6e3a1e : 0x4a2415;

        /// <summary>Bir oyun yerinin eşyası: masa ile lambası ya da dart tahtası. Kök, yerin kendisidir.</summary>
        internal static Transform Station(Transform p, int spot, bool shadows)
        {
            var s = Spots[spot];
            var g = Group(p, "Yer " + spot, P(s.at.x, 0, s.at.y), s.yaw);
            Furnish(g, s.game, s.variant, shadows);
            return g;
        }

        internal static (Transform table, Transform lamp, Light light) Furnish(Transform g, int game, int variant, bool shadows)
        {
            if (game == RoomRules.Dart)
            {
                var board = SportKit.Board(g, P(0, SportKit.BoardHeight, SportKit.Oche - .01f), 180);
                // Atış çizgisi ve lastik paspas.
                Soft(g, P(0, .006f, SportKit.Oche / 2 - .02f), P(.92f, .012f, SportKit.Oche + .12f), .005f, Finish(0x17181a, .1f));
                Block(g, P(0, .0135f, -.028f), P(.92f, .003f, .05f), Finish(0xe8c23a, .2f), 0xe8c23a);
                var shade = Group(g, "Tahta lambası", P(0, 2.52f, SportKit.Oche - .98f));
                Soft(shade, P(0, 0, 0), P(.34f, .05f, .09f), .02f, Finish(0x1b1c1f, .5f));
                Box(shade, P(0, -.026f, .01f), P(.30f, .004f, .06f), 0xfff0cf, true);
                Put(shade, "Kol", Tube(new[] { P(0, .02f, 0), P(0, .12f, .38f), P(0, .06f, .96f) }, .011f, 7), Finish(0x1b1c1f, .5f));
                var beam = Spot(g, P(0, 2.48f, SportKit.Oche - 1.02f), P(0, SportKit.BoardHeight - .02f, SportKit.Oche), 6.2f, 3.2f, 74, new Color(1, .94f, .82f), shadows);
                return (board, shade, beam);
            }
            var spec = variant == 1 ? PoolSpec.Carom : PoolSpec.Eight;
            var table = SportKit.Table(g, spec, default, 0, ClothOf(variant), WoodOf(variant));
            float a = (float)spec.A;
            // Üç kollu bilardo lambası.
            var lamp = Group(g, "Masa lambası", P(0, LampDrop, 0));
            var brass = Brass;
            float reach = a * .62f;
            Put(lamp, "Boru", Tube(new[] { P(-reach - .1f, .27f, 0), P(reach + .1f, .27f, 0) }, .014f, 8), brass);
            foreach (int k in new[] { -1, 1 })
            {
                Put(lamp, "Zincir", Tube(new[] { P(k * reach * .7f, .27f, 0), P(k * reach * .7f, Height - LampDrop, 0) }, .006f, 5), brass);
                Ball(lamp, P(k * (reach + .11f), .27f, 0), Vector3.one * .045f, 0xb98d45);
            }
            int glass = variant == 1 ? 0x7a1a22 : 0x1d5a3e;
            for (int i = -1; i <= 1; i++)
            {
                var c = Root(lamp, "Şapka", P(i * reach, 0, 0));
                Put(c, "Dış", Shade, Finish(glass, .72f));
                Put(c, "İç", ShadeIn, Paint(0xf6e7c0, true));
                Put(c, "Tepe", Lathe(new Vector2(30, 176), new Vector2(24, 196), new Vector2(12, 206), new Vector2(12, 270)), brass);
                Shapes.Ball(c, P(0, .062f, 0), Vector3.one * .09f, 0xfff3d2, true);
            }
            // İki ışık üç şapkayı birden aydınlatır; lambanın kendisi masaya gölge düşürmez.
            foreach (var part in lamp.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Light light = null;
            foreach (int k in new[] { -1, 1 }) light = Spot(g, P(k * reach * .52f, LampDrop + .27f, 0), P(k * reach * .52f, 0, 0), variant == 1 ? 5.6f : 5.0f, 4.4f, 128, new Color(1, .94f, .83f), shadows);
            return (table, lamp, light);
        }

        static Mesh shade, shadeIn;
        static Mesh Shade => shade ? shade : shade = Lathe(new Vector2(192, 0), new Vector2(194, 5), new Vector2(176, 40), new Vector2(134, 92), new Vector2(78, 142), new Vector2(34, 172), new Vector2(28, 178));
        static Mesh ShadeIn => shadeIn ? shadeIn : shadeIn = Lathe(new Vector2(0, 172), new Vector2(30, 170), new Vector2(74, 140), new Vector2(130, 90), new Vector2(172, 38), new Vector2(190, 1));

        static Light Spot(Transform p, Vector3 at, Vector3 to, float power, float range, float angle, Color color, bool shadows)
        {
            var l = Root(p, "Işık", at).gameObject.AddLight();
            l.type = LightType.Spot;
            l.transform.localRotation = Quaternion.LookRotation(to - at, Mathf.Abs((to - at).normalized.y) > .95f ? Vector3.forward : Vector3.up);
            l.color = color;
            l.intensity = power;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * .74f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = .82f;
            l.shadowBias = .02f;
            l.shadowNormalBias = .12f;
            return l;
        }

        /// <summary>
        /// Salonu kurar. solid: duvarlar ve ön cephe (kariyerde de aynı); statik parçalar kökte birleştirilir.
        /// Oyun yerlerinin eşyası ayrı kalır: oyun açılınca hall.Stations[i] gizlenir.
        /// </summary>
        internal static Hall Build(Transform p)
        {
            Materials();
            var hall = new Hall { Root = p };
            var s = Root(p, "Salon");
            var r = new System.Random(147);
            Shell(s, r);
            Bar(s, r);
            Corner(s, r);
            Walls(s, r);
            Weld(s, 4.2f);
            for (int i = 0; i < Spots.Length; i++)
            {
                var g = hall.Stations[i] = Station(p, i, false);
                if (Spots[i].game == RoomRules.Bilardo) SportKit.Racked(g.Find("Bilardo masası"), Spots[i].variant == 1 ? PoolSpec.Carom : PoolSpec.Eight);
                else
                {
                    var board = g.Find("Dart tahtası");
                    for (int k = 0; k < 3; k++)
                    {
                        var (x, y) = DartBoard.Middle(new[] { 20, 5, 19 }[k], k == 2 ? 3 : 1);
                        var dart = SportKit.Dart(board, i == 2 ? 0xb8322a : 0x2a5fa8);
                        dart.localPosition = P(-(float)x / 1000 + k * .006f, (float)y / 1000, -.012f);
                        dart.localRotation = Quaternion.Euler(-6 + k * 4, 5 - k * 4, 0);
                    }
                }
            }
            Lamp(p, P(3.1f, 2.5f, -3.5f), 4.2f, new Color(1, .76f, .48f), 5.6f);   // bar
            Lamp(p, P(-3.4f, 2.3f, -4.2f), 3.0f, new Color(1, .50f, .40f), 4.2f);  // müzik dolabının köşesi
            Lamp(p, P(.7f, 2.7f, .6f), 5.2f, new Color(1, .84f, .64f), 8.5f);     // salonun ortası
            Lamp(p, P(-3.6f, 2.7f, 1.2f), 3.4f, new Color(1, .82f, .62f), 5f);     // masaların arkası
            Lamp(p, P(3.2f, 2.7f, 3.4f), 3.2f, new Color(1, .84f, .66f), 5f);      // kapı ve dart hattı
            Reflect(p, P(0, 1.6f, 0), P(2 * HalfX, Height, 2 * HalfZ), new Color(.20f, .13f, .09f), new Color(.10f, .075f, .06f), new Color(.16f, .10f, .07f), new Color(1.5f, 1.25f, .85f));
            hall.People = HallPeople.Create(p);
            hall.Music = Jukebox.Create(p, P(-4.40f, 1.1f, -4.55f));
            return hall;
        }

        internal sealed class Hall
        {
            internal Transform Root;
            internal readonly Transform[] Stations = new Transform[Spots.Length];
            internal HallPeople People;
            internal Jukebox Music;
        }

        // ---------- Kabuk ----------

        internal static readonly (float a, float b)[] Windows = { (-4.75f, -2.55f), (-1.95f, .25f) };
        internal const float DoorA = 2.55f, DoorB = 3.95f;

        static void Shell(Transform s, System.Random r)
        {
            const float T = .2f, H = Height;
            Floor(s, -HalfX - T, HalfX + T, -HalfZ - T, HalfZ + T, 0, .12f, Tint(Planks, 0xb99a80), 2.6f, "Döşeme");
            Floor(s, -HalfX - T, HalfX + T, -HalfZ - T, HalfZ + T, H + .12f, .12f, Stucco(0x3a2e28), 2, "Tavan");
            var brick = Tint(StreetKit.Brick, 0xc9a08e);
            var paint = Stucco(0x24484a);
            Wall(s, false, -HalfX - T / 2, -HalfZ - T, HalfZ + T, 0, H, T, brick, 1.6f, "Tuğla");
            Wall(s, false, HalfX + T / 2, -HalfZ - T, HalfZ + T, 0, H, T, paint, 2, "Duvar");
            Wall(s, true, -HalfZ - T / 2, -HalfX, HalfX, 0, H, T, paint, 2, "Duvar");
            Wall(s, true, HalfZ + T / 2, -HalfX, HalfX, 0, H, T, paint, 2, "Duvar", (Windows[0].a, Windows[0].b, .95f, 2.55f), (Windows[1].a, Windows[1].b, .95f, 2.55f), (DoorA, DoorB, 0, 2.42f));
            // Lambri: sağ, arka ve ön duvarda bele kadar; üstünde çıta.
            var panel = SportKit.Wood(0x57301b);
            void Dado(bool alongX, float at, float from, float to, float into)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / .62f));
                float step = (to - from) / n;
                Vector3 V(float u, float y, float d) => alongX ? P(u, y, at + into * d) : P(at + into * d, y, u);
                Vector3 Size(float u, float y, float d) => alongX ? P(u, y, d) : P(d, y, u);
                Block(s, V((from + to) / 2, .52f, .012f), Size(to - from, 1.04f, .024f), panel, 0x57301b);
                Soft(s, V((from + to) / 2, 1.06f, .025f), Size(to - from, .05f, .05f), .012f, panel);
                Soft(s, V((from + to) / 2, .06f, .02f), Size(to - from, .12f, .04f), .008f, panel);
                for (int i = 0; i < n; i++) Soft(s, V(from + step * (i + .5f), .56f, .028f), Size(step - .13f, .72f, .018f), .008f, panel);
            }
            Dado(false, HalfX, -HalfZ, HalfZ, -1);
            Dado(true, -HalfZ, -HalfX, HalfX, 1);
            Dado(true, HalfZ, -HalfX, DoorA - .09f, -1);
            Dado(true, HalfZ, DoorB + .09f, HalfX, -1);
            // Tavan kirişleri.
            foreach (float z in new[] { -3.6f, .75f, 4.6f }) Soft(s, P(0, H - .09f, z), P(2 * HalfX, .18f, .20f), .015f, SportKit.Wood(0x3a2114));
            // Pencere ve kapı kasaları.
            var frame = SportKit.Wood(0x3a2114);
            var glass = Bootstrap.Current.glass;
            foreach (var (a, b) in Windows)
            {
                float z = HalfZ + T / 2, c = (a + b) / 2, w = b - a;
                foreach (float y in new[] { .95f, 2.55f }) Soft(s, P(c, y, z), P(w + .06f, .07f, .26f), .01f, frame);
                for (int i = 0; i <= 2; i++) Soft(s, P(a + i * w / 2, 1.75f, z), P(.06f, 1.6f, .16f), .01f, frame);
                if (glass) Block(s, P(c, 1.75f, z), P(w, 1.6f, .01f), glass, 0x2d3440);
                Blocker(s, P(c, 1.75f, z), P(w, 1.6f, .08f));
            }
            foreach (float x in new[] { DoorA, DoorB }) Soft(s, P(x, 1.21f, HalfZ + T / 2), P(.08f, 2.42f, .26f), .01f, frame);
            Soft(s, P((DoorA + DoorB) / 2, 2.44f, HalfZ + T / 2), P(DoorB - DoorA + .08f, .08f, .26f), .01f, frame);
            Soft(s, P((DoorA + DoorB) / 2, .008f, HalfZ - .55f), P(1.3f, .016f, .75f), .006f, Finish(0x3b2723, .08f)); // paspas
        }

        // ---------- Bar ----------

        static void Bar(Transform s, System.Random r)
        {
            var wood = SportKit.Wood(0x57301b);
            var top = SportKit.Wood(0x7a4526);
            const float x0 = 1.35f, x1 = 4.35f, z = -2.95f;
            Solid(s, P((x0 + x1) / 2, .52f, z), P(x1 - x0, 1.04f, .46f), 0x57301b, wood);
            Soft(s, P((x0 + x1) / 2, 1.075f, z + .04f), P(x1 - x0 + .12f, .055f, .64f), .018f, top);
            for (int i = 0; i < 5; i++) Soft(s, P(x0 + .3f + i * .6f, .56f, z + .238f), P(.50f, .76f, .02f), .01f, top);
            Put(s, "Ayaklık", Tube(new[] { P(x0 + .05f, .18f, z + .40f), P(x1 - .05f, .18f, z + .40f) }, .02f, 8), Brass);
            for (int i = 0; i < 3; i++) Put(s, "Ayaklık kolu", Tube(new[] { P(x0 + .3f + i * 1.2f, .18f, z + .24f), P(x0 + .3f + i * 1.2f, .18f, z + .40f) }, .012f, 6), Brass);
            // Yan parça: tezgâhı arka duvara bağlar, ucundan barmen girer.
            Solid(s, P(x0 + .02f, .52f, z - .62f), P(.40f, 1.04f, .80f), 0x57301b, wood);
            Soft(s, P(x0 + .02f, 1.075f, z - .62f), P(.50f, .055f, .92f), .018f, top);
            for (int i = 0; i < 4; i++) PubStool(s, P(x0 + .42f + i * .74f, 0, z + .82f), i * 23, 0x7c1f1c);
            // Arka bar: dolap, ayna, üç raf şişe.
            Solid(s, P(3.1f, .45f, -HalfZ + .24f), P(3.4f, .9f, .44f), 0x3d2113, SportKit.Wood(0x3d2113));
            Soft(s, P(3.1f, .92f, -HalfZ + .25f), P(3.5f, .05f, .52f), .012f, top);
            Block(s, P(3.1f, 1.75f, -HalfZ + .03f), P(3.2f, 1.5f, .02f), Finish(0x56666a, .96f, .75f), 0x56666a);
            foreach (float x in new[] { 1.45f, 4.75f }) Soft(s, P(x, 1.75f, -HalfZ + .13f), P(.10f, 1.62f, .24f), .012f, wood);
            Soft(s, P(3.1f, 2.60f, -HalfZ + .15f), P(3.5f, .14f, .30f), .02f, wood);
            int[] glass = { 0x3a5a26, 0x6a3a14, 0x8a5a1a, 0xc9d3cf, 0x1c2f4a, 0x7a1a1a, 0x2a4a34 };
            int[] label = { 0xe9dfc4, 0xc9a23a, 0x9a2a22, 0x2a4a7a, 0xe6e6e0 };
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 1.14f + shelf * .46f;
                Soft(s, P(3.1f, y, -HalfZ + .14f), P(3.2f, .026f, .22f), .006f, top);
                Box(s, P(3.1f, y - .018f, -HalfZ + .245f), P(3.2f, .008f, .006f), 0xffc26a, true); // rafın altındaki ışık şeridi
                for (int i = 0; i < 24; i++)
                {
                    if (r.Next(7) == 0) continue;
                    float scale = 1.05f + (float)r.NextDouble() * .35f;
                    VenueProps.Bottle(s, P(1.62f + i * .128f, y + .013f, -HalfZ + .13f + ((float)r.NextDouble() - .5f) * .04f), glass[r.Next(glass.Length)], label[r.Next(label.Length)], r.Next(2) == 0 ? 0xc9a23a : 0x1a1a1a, scale);
                }
            }
            // Tezgâhın üstü: fıçı musluğu, bardaklar, peçetelik, kasa.
            Soft(s, P(2.0f, 1.24f, z - .02f), P(.10f, .28f, .10f), .02f, SportKit.Chrome);
            Soft(s, P(2.0f, 1.40f, z - .02f), P(.44f, .09f, .11f), .035f, SportKit.Chrome);
            for (int i = 0; i < 3; i++)
            {
                float x = 1.86f + i * .14f;
                Put(s, "Musluk", Tube(new[] { P(x, 1.39f, z - .07f), P(x, 1.38f, z - .13f), P(x, 1.31f, z - .14f) }, .011f, 7), Brass);
                Soft(s, P(x, 1.50f, z - .02f), P(.026f, .12f, .026f), .008f, Finish(new[] { 0x9a2a22, 0xd9b23a, 0x1f5a3c }[i], .6f));
            }
            for (int i = 0; i < 5; i++) Mug(s, P(2.72f + i * .10f, 1.103f, z - .10f + i % 2 * .05f), i == 1);
            Soft(s, P(3.92f, 1.22f, z - .06f), P(.34f, .22f, .30f), .02f, Finish(0x2a2c30, .4f));
            var keys = Soft(s, P(3.92f, 1.315f, z + .06f), P(.28f, .02f, .16f), .006f, Finish(0xd9d6cc, .3f));
            keys.localRotation = Quaternion.Euler(-24, 180, 0);
            Box(s, P(3.92f, 1.40f, z - .13f), P(.18f, .08f, .02f), 0x9cf0b0, true);
        }

        static Mesh stoolSeat, stoolFoot, mug;
        internal static void PubStool(Transform s, Vector3 at, float yaw, int leather)
        {
            var g = Group(s, "Bar taburesi", at, yaw);
            stoolSeat = stoolSeat ? stoolSeat : Lathe(new Vector2(0, 716), new Vector2(150, 716), new Vector2(168, 730), new Vector2(174, 752), new Vector2(166, 776), new Vector2(120, 788), new Vector2(0, 790));
            stoolFoot = stoolFoot ? stoolFoot : Lathe(new Vector2(205, 0), new Vector2(205, 12), new Vector2(150, 24), new Vector2(40, 40), new Vector2(24, 60), new Vector2(24, 700), new Vector2(60, 716));
            Put(g, "Ayak", stoolFoot, SportKit.Chrome);
            Put(g, "Minder", stoolSeat, Finish(leather, .5f));
            Put(g, "Halka", Tube(Arc(P(0, .30f, 0), .15f, 0, 345, 23), .011f, 7, true), SportKit.Chrome);
            Blocker(g, P(0, .39f, 0), P(.34f, .78f, .34f));
        }

        static void Mug(Transform s, Vector3 at, bool full)
        {
            mug = mug ? mug : Lathe(new Vector2(0, 0), new Vector2(34, 0), new Vector2(36, 8), new Vector2(38, 128), new Vector2(35, 130));
            Put(s, "Bardak", mug, full ? Finish(0xd9982a, .8f) : Finish(0xaebcc0, .92f, .2f), at);
            if (full) Disc(s, at + P(0, .132f, 0), .072f, .02f, 0xfff6e2);
            Put(s, "Kulp", Tube(Arc(P(0, 0, 0), .032f, 20, 160, 8), .006f, 6), Finish(0xaebcc0, .92f, .2f), at + P(.036f, .065f, 0)).localRotation = Quaternion.Euler(-90, 0, 0);
        }

        // ---------- Müzik dolabı, bank, bar masası ----------

        static void Corner(Transform s, System.Random r)
        {
            // Müzik dolabı: kemerli gövde, renkli tüpler.
            var g = Group(s, "Müzik dolabı", P(-4.55f, 0, -4.85f), 22);
            Blocker(g, P(0, .75f, 0), P(.86f, 1.5f, .62f));
            var body = SportKit.Wood(0x5a2a16);
            Soft(g, P(0, .55f, 0), P(.84f, 1.06f, .56f), .05f, body);
            var arch = new List<Vector2>();
            for (int i = 0; i <= 18; i++) { float a = i * Mathf.PI / 18; arch.Add(new(.42f * Mathf.Cos(a), .42f * Mathf.Sin(a))); }
            var dome = Put(g, "Kemer", Prism(arch, .56f, .5f), body, P(0, 1.08f, .28f));
            dome.localRotation = Quaternion.Euler(-90, 0, 0);
            int[] tube = { 0xff5a3a, 0xffc23a, 0x4ad8ff };
            for (int k = 0; k < 3; k++)
            {
                float w = .37f - k * .055f;
                var path = new List<Vector3> { P(-w, .16f, .295f) };
                for (int i = 0; i <= 12; i++) { float a = Mathf.PI - i * Mathf.PI / 12; path.Add(P(w * Mathf.Cos(a), 1.08f + w * Mathf.Sin(a), .295f)); }
                path.Add(P(w, .16f, .295f));
                Put(g, "Tüp", Tube(path, .016f, 7), new Dye("düz", tube[k], glow: 1.5f).M);
            }
            Block(g, P(0, 1.10f, .287f), P(.40f, .30f, .012f), Finish(0x1a1410, .9f), 0x1a1410);
            Box(g, P(0, 1.10f, .294f), P(.36f, .22f, .004f), 0xffd58a, true);
            for (int i = 0; i < 10; i++) Block(g, P(-.13f + i % 2 * .26f, 1.18f - i / 2 * .04f, .297f), P(.16f, .022f, .003f), Finish(i % 3 == 0 ? 0x9a2a22 : 0x2a2620, .2f), 0);
            for (int i = 0; i < 12; i++) Soft(g, P(-.17f + i % 6 * .068f, .84f - i / 6 * .05f, .294f), P(.05f, .032f, .02f), .006f, Finish(0xe9e2cf, .6f));
            Soft(g, P(0, .45f, .285f), P(.46f, .44f, .02f), .01f, Finish(0x8a6a2a, .55f, .4f));
            for (int i = 0; i < 7; i++) Soft(g, P(0, .29f + i * .053f, .297f), P(.42f, .016f, .012f), .005f, Finish(0x2a1a10, .3f));

            // Duvar boyunca deri bank ve iki sehpa.
            var leather = Finish(0x6a1c1a, .52f);
            float a0 = -3.55f, a1 = .75f, mid = (a0 + a1) / 2;
            Solid(s, P(mid, .20f, -HalfZ + .32f), P(a1 - a0, .28f, .54f), 0x2a1610, SportKit.Wood(0x2a1610));
            int parts = 6;
            float step = (a1 - a0) / parts;
            for (int i = 0; i < parts; i++)
            {
                float x = a0 + step * (i + .5f);
                Soft(s, P(x, .41f, -HalfZ + .34f), P(step - .012f, .15f, .56f), .05f, leather);
                var back = Soft(s, P(x, .74f, -HalfZ + .10f), P(step - .012f, .56f, .13f), .05f, leather);
                back.localRotation = Quaternion.Euler(-7, 0, 0);
            }
            foreach (float x in new[] { -2.4f, -.35f }) PubTable(s, P(x, 0, -HalfZ + 1.05f), .56f, .56f, r);
            // Dart ile bilardo arasındaki yüksek masa.
            PubTable(s, P(1.35f, 0, .15f), .62f, 1.06f, r);
            PubStool(s, P(.78f, 0, -.10f), 10, 0x7c1f1c);
            PubStool(s, P(1.55f, 0, -.52f), 60, 0x7c1f1c);
            // Dart çizgisinin yanında ok ve tebeşir rafı.
            Soft(s, P(HalfX - .09f, 1.18f, 1.95f), P(.16f, .025f, .46f), .006f, SportKit.Wood(0x7a4526));
            for (int i = 0; i < 3; i++)
            {
                var d = SportKit.Dart(s, 0x2f8a4a);
                d.localPosition = P(HalfX - .06f - i * .03f, 1.20f, 1.80f + i * .05f);
                d.localRotation = Quaternion.Euler(0, 14 + i * 9, 0);
            }
        }

        static void PubTable(Transform s, Vector3 at, float w, float h, System.Random r)
        {
            var g = Group(s, "Bar masası", at, r.Next(90));
            Put(g, "Tabla", Turned(new Vector2(0, 34), new Vector2(w * 490, 34), new Vector2(w * 500, 26), new Vector2(w * 500, 8), new Vector2(w * 480, 0), new Vector2(0, 0)), SportKit.Wood(0x7a4526), P(0, h - .034f, 0));
            Put(g, "Ayak", Lathe(new Vector2(w * 380, 0), new Vector2(w * 380, 12), new Vector2(w * 200, 30), new Vector2(38, 60), new Vector2(30, 90), new Vector2(30, h * 1000 - 60), new Vector2(90, h * 1000 - 34)), Finish(0x18181a, .5f, .3f));
            Blocker(g, P(0, h / 2, 0), P(w * .8f, h, w * .8f));
            Mug(g, P(.10f, h, .06f), true);
            Mug(g, P(-.13f, h, -.02f), r.Next(2) == 0);
            // Kuruyemiş kâsesi ve bardak altlığı.
            Put(g, "Kâse", Turned(new Vector2(46, 34), new Vector2(50, 34), new Vector2(38, 6), new Vector2(20, 0), new Vector2(0, 0)), Finish(0x2a4a6a, .7f), P(.01f, h, -.15f));
            Disc(g, P(.01f, h + .026f, -.15f), .088f, .01f, 0xb98a4a);
        }

        // ---------- Duvarlar: ıstakalık, afişler, neonlar ----------

        static void Walls(Transform s, System.Random r)
        {
            SportKit.CueRack(s, P(-HalfX, 0, .75f), 90, 9, r);
            SportKit.CueRack(s, P(-HalfX, 0, 4.35f), 90, 6, r);
            foreach (var (n, at, yaw) in new[] { (0, P(-HalfX + .005f, 2.02f, 2.55f), 90f), (2, P(-HalfX + .005f, 2.02f, -1.2f), 90f), (1, P(HalfX - .005f, 2.05f, 4.45f), -90f) })
                Frame(s, at, yaw, .56f, .80f, Resources.Load<Texture2D>("Spor/afis_" + n), 0x241710);
            for (int i = 0; i < 3; i++) Frame(s, P(-2.75f + i * .98f, 1.86f, -HalfZ + .005f), 0, .70f, .50f, Resources.Load<Texture2D>("Mekan/t" + (i * 2 + 1)), 0x3a2114);
            // Boncuklu sayı çetelesi: üç bant masasının duvarında.
            var bead = Group(s, "Çetele", P(-HalfX + .03f, 1.62f, -2.9f), 90);
            Soft(bead, P(0, 0, 0), P(1.1f, .30f, .04f), .01f, SportKit.Wood(0x3a2114));
            for (int row = 0; row < 2; row++)
            {
                float y = .06f - row * .12f;
                Put(bead, "Tel", Tube(new[] { P(-.5f, y, .04f), P(.5f, y, .04f) }, .003f, 5), Brass);
                for (int i = 0; i < 20; i++) Shapes.Ball(bead, P(-.47f + i * .036f + (i > 12 - row * 5 ? .20f : 0), y, .04f), new(.028f, .034f, .034f), i % 5 == 4 ? 0x9a2a22 : 0xe6dcc0);
            }
            // Neonlar: sekiz top ve ıstaka (arka duvar), ok (dart hattı).
            var neon = Group(s, "Neon", P(-1.45f, 2.62f, -HalfZ + .05f), 0);
            const float Z = .03f;
            Material Glow(int rgb, float k = 1.7f) => new Dye("düz", rgb, glow: k).M;
            Put(neon, "Top", Tube(Arc(P(0, 0, 0), .20f, 0, 350, 35), .009f, 7, true), Glow(0x46c8ff)).localRotation = Quaternion.Euler(-90, 0, 0);
            foreach (float y in new[] { .055f, -.062f })
                Put(neon, "Sekiz", Tube(Arc(P(0, 0, 0), y > 0 ? .046f : .058f, 0, 345, 23), .008f, 7, true), Glow(0xfff0d8), P(0, y, Z)).localRotation = Quaternion.Euler(-90, 0, 0);
            foreach (int k in new[] { -1, 1 })
                Put(neon, "Istaka", Tube(new[] { P(k * .95f, -.20f, Z), P(k * .28f, .05f, Z) }, .010f, 7), Glow(0xff4a5a));
            var arrow = Group(s, "Neon ok", P(HalfX - .05f, 2.72f, 1.95f), -90);
            Put(arrow, "Gövde", Tube(new[] { P(-.42f, 0, Z), P(.36f, 0, Z) }, .009f, 7), Glow(0xffb03a));
            Put(arrow, "Uç", Tube(new[] { P(.26f, .09f, Z), P(.42f, 0, Z), P(.26f, -.09f, Z) }, .009f, 7), Glow(0xffb03a));
            foreach (float x in new[] { -.42f, -.36f, -.30f })
                Put(arrow, "Kanat", Tube(new[] { P(x - .07f, .09f, Z), P(x, 0, Z), P(x - .07f, -.09f, Z) }, .007f, 7), Glow(0xff4a5a));
            // Tahtaların altındaki lambri çizilmesin diye mantar levha.
            foreach (int i in new[] { 2, 3 })
                Block(s, P(HalfX - .012f, SportKit.BoardHeight, Spots[i].at.y), P(.02f, 1.35f, 1.42f), Cork, 0xa87a4a);
        }

        static Material cork;
        static Material Cork => cork ? cork : cork = Lit(Tex(256, (x, y) =>
        {
            float h = Mathf.Repeat(Mathf.Sin(x * 41.3f + y * 289.1f) * 43758.5453f, 1);
            float g = .80f + .10f * Mathf.PerlinNoise(x * .16f, y * .16f) + .16f * (h - .5f);
            if (Mathf.PerlinNoise(x * .55f + 50, y * .55f) > .72f) g *= .84f;
            return new Color(g * .66f, g * .46f, g * .28f);
        }), .05f);

        // ---------- Çok oyunculu oda ----------

        /// <summary>Masa kurulurken odanın yerine salon: seçilen yer dünyanın ortasına gelir, eşyasını oyun kurar.</summary>
        internal static void BuildRoom(Transform venue, int game, int variant)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.255f, .212f, .182f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.030f, .022f, .019f);
            RenderSettings.fogDensity = .03f;
            int spot = SpotOf(game, variant);
            var s = Spots[spot];
            var turn = Quaternion.Euler(0, -s.yaw, 0);
            venue.localRotation = turn;
            venue.localPosition = turn * P(-s.at.x, 0, -s.at.y);
            var hall = Build(venue);
            hall.Stations[spot].gameObject.SetActive(false);
            // Pencerelerin ve kapının ardı: karanlık sokak, karşıda birkaç ışıklı pencere.
            var night = Root(venue, "Gece");
            Box(night, P(0, 1.5f, HalfZ + 7), P(26, 9, .1f), 0x0b1019, true);
            Box(night, P(0, -.05f, HalfZ + 3.6f), P(26, .1f, 7), 0x101216, true);
            var r = new System.Random(5);
            for (int i = 0; i < 9; i++) Box(night, P(-9 + i * 2.2f, 2.5f + r.Next(3) * .5f, HalfZ + 6.9f), P(.62f, .85f, .02f), new[] { 0x8a6a34, 0x2a3240, 0x6a4a24 }[r.Next(3)], true);
            // Kapı: kapalı iki kanat.
            foreach (int k in new[] { -1, 1 })
            {
                float x = (DoorA + DoorB) / 2 + k * .33f;
                Soft(night, P(x, .55f, HalfZ + .1f), P(.63f, 1.02f, .05f), .012f, SportKit.Wood(0x5a2a16));
                Soft(night, P(x, 2.24f, HalfZ + .1f), P(.63f, .28f, .05f), .012f, SportKit.Wood(0x5a2a16));
                foreach (int e in new[] { -1, 1 }) Soft(night, P(x + e * .28f, 1.6f, HalfZ + .1f), P(.07f, 1.1f, .05f), .012f, SportKit.Wood(0x5a2a16));
                if (Bootstrap.Current.glass) Block(night, P(x, 1.58f, HalfZ + .1f), P(.52f, 1.06f, .01f), Bootstrap.Current.glass, 0x2d3440);
                Soft(night, P((DoorA + DoorB) / 2 + k * .06f, 1.1f, HalfZ + .05f), P(.026f, .30f, .03f), .01f, Brass);
            }
        }
    }

    // Salonun insanları: barmen, bankta içen, taburede maç bekleyen. Uzaktayken durur.
    internal sealed class HallPeople : MonoBehaviour
    {
        readonly List<Folk> folk = new();
        internal Folk Barman { get; private set; }
        Light[] lights;
        bool shown = true;

        internal static HallPeople Create(Transform p)
        {
            var root = Root(p, "Salon halkı");
            var life = root.gameObject.AddComponent<HallPeople>();
            Folk Add(int style, int outfit, int hair, Vector3 at, float yaw, FolkHands hands, bool sit)
            {
                var f = Folk.Create(root, style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair), life.folk.Count * 7 + 3);
                if (f == null) return null;
                f.Frame.localPosition = at;
                f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
                f.Hands = hands;
                f.Sitting = sit;
                life.folk.Add(f);
                return f;
            }
            life.lights = p.GetComponentsInChildren<Light>();
            life.Barman = Add(5, 2, 1, new(2.75f, 0, -3.95f), 0, FolkHands.Work, false);
            Add(2, 1, 2, new(-1.55f, 0, -4.72f), 0, FolkHands.Swing, true);
            Add(6, 3, 0, new(-.92f, 0, -4.72f), 8, FolkHands.Swing, true);
            return life;
        }

        void Update()
        {
            var eye = HouseMode.Eye;
            if (eye && !CareerMode.AtTable)
            {
                bool near = (eye.transform.position - transform.position).sqrMagnitude < 26 * 26;
                if (near != shown)
                {
                    shown = near;
                    foreach (var f in folk) f.Frame.gameObject.SetActive(near);
                    foreach (var l in lights) if (l) l.enabled = near; // uzaktayken salonun ışıkları sokağı yormaz
                }
            }
            if (!shown) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < folk.Count; i++)
            {
                var f = folk[i];
                if (i == 0)
                {
                    float x = 2.75f + .55f * Mathf.Sin(Time.time * .13f);
                    float speed = Mathf.Abs(x - f.Frame.localPosition.x) / Mathf.Max(dt, .001f);
                    f.Frame.localPosition = new(x, 0, -3.95f);
                    f.Hands = Mathf.Repeat(Time.time, 23) < 15 ? FolkHands.Work : FolkHands.Fold;
                    f.Tick(dt, Mathf.Min(speed, .3f));
                    continue;
                }
                f.Talking = Mathf.Repeat(Time.time * .21f + i * .5f, 1) < .4f;
                f.Hands = f.Talking && i == 1 ? FolkHands.Point : FolkHands.Swing;
                f.Tick(dt, 0);
            }
        }
    }
}
