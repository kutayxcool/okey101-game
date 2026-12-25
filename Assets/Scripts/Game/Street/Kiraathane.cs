using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Çiçek Kıraathanesi: ara sokağın köşesinde, bakımsız ama geniş bir kahvehane.
    // Yerel çerçeve: iç alan x∈[-7.4,7.4], z∈[-4.75,4.75], ön cephe z=+4.75 (sokağa, dünya +X).
    // Kuzey (x=-7.4) ara sokağa bakar. Zemin kaldırım yüksekliğinde.
    internal static class Kiraathane
    {
        static readonly Vector3 Spot = new(-21.95f, .12f, -61.5f); // mahallenin uzayında
        internal static readonly Vector3 Center = StreetBuilder.Offset + Spot; // evin uzayında
        internal const float Yaw = 90, Height = 3.2f;
        const float HalfX = 7.4f, HalfZ = 4.75f;
        const int Cream = 0xcdbf98, OilGreen = 0x3e5a48, Smoke = 0xa8996e, Plank = 0x7a5232;

        // Kariyer modunda oturulan masalar: (oyun, dekor masasının yeri ve dönüşü, oyun masasının yeri ve dönüşü).
        // Oyun masası (2,72 m) dekor masasından büyüktür; duvara taşmayacak bir yere kurulur. Oyuncu yerel -Z
        // tarafında oturur: playYaw sırtı duvara, yüzü salona gelecek şekilde seçildi.
        internal static readonly (int game, Vector2 at, float yaw, Vector2 play, float playYaw)[] Tables =
        {
            (RoomRules.Okey, new(-5.52f, 2.58f), -6, new(-5.2f, 2.55f), 180),
            (RoomRules.Okey, new(-2.28f, 2.82f), 5, new(-2.7f, 2.55f), 180),
            (RoomRules.Batak, new(1.44f, 2.46f), -4, new(1.44f, 2.46f), 180),
            (RoomRules.Pisti, new(-5.52f, -.66f), 7, new(-5.2f, -.66f), 90),
            (RoomRules.Tavla, new(1.68f, -.54f), -8, new(1.68f, -.54f), -90),
            (RoomRules.Tavla, new(3.84f, -1.14f), 10, new(3.6f, -.9f), -90),
            (RoomRules.BuyukZar, new(-5.40f, -3.18f), 3, new(-5.2f, -2.55f), 0),
            (RoomRules.Barbut, new(-2.04f, -3.18f), -5, new(-3.6f, -2.55f), 0),
        };

        // Oyun masası kurulunca yerini boşaltan dekor masaları ve ıvır zıvır.
        internal static void ClearFor(HouseLayout d, int table, bool seated)
        {
            var play = Tables[table].play;
            for (int i = 0; i < d.TeaTables.Count; i++)
                d.TeaTables[i].gameObject.SetActive(!seated || (Tables[i].at - play).magnitude > 3.1f);
            foreach (var t in d.TeaClutter)
                t.gameObject.SetActive(!seated || (new Vector2(t.localPosition.x, t.localPosition.z) - play).magnitude > 2.6f);
            if (d.TeaMan) d.TeaMan.TableTaken(seated ? table : -1);
        }

        public static Transform Build(Transform world, Transform statik, Transform lights, HouseLayout d)
        {
            var k = Group(statik, "Çiçek Kıraathanesi", Spot, Yaw);
            var live = Group(world, "Kıraathane canlı", Spot, Yaw);
            var top = Group(world, "Kıraathane çatısı", Spot, Yaw);
            var r = new System.Random(1923);

            Shell(k, top, live, d, r);
            Facade(k, live, r);
            foreach (var t in Tables) d.TeaTables.Add(Table(k, RoomRules.GameNames[t.game], t.at, t.yaw, r));
            Stove(k, live, r);
            Ocak(k, live, r);
            Rooms(k, live, d, r);
            Walls(k, live, r);
            Mess(k, d, r);
            Lights(k, live);
            return top;
        }

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        /// <summary>İç mekândaki bir nokta, mahallenin uzayında.</summary>
        internal static Vector3 Place(Vector3 local) => Spot + Quaternion.Euler(0, Yaw, 0) * local;

        // ---------- Kabuk: döşeme, duvarlar, tavan, üst katlar ----------

        static void Shell(Transform k, Transform top, Transform live, HouseLayout d, System.Random r)
        {
            Slab(k, P(0, -.06f, 0), P(2 * HalfX + .4f, .12f, 2 * HalfZ + .4f), TileFloor, 1.1f, true, "Karo");
            Slab(k, P(0, -.2f, 0), P(2 * HalfX + .8f, .16f, 2 * HalfZ + .8f), Plaster(0x8a8478), 2, true, "Temel");
            var wallMat = Plaster(Cream);
            var lower = Plaster(OilGreen);
            void Panel(Vector3 c, Vector3 size, bool alongX)
            {
                // Alt yarı yağlı boya yeşil, üst yarı sararmış krem; aradaki şerit koyu.
                float low = 1.25f;
                float y0 = c.y - size.y / 2, y1 = c.y + size.y / 2;
                if (y0 < low)
                {
                    float h = Mathf.Min(low, y1) - y0;
                    Slab(k, new(c.x, y0 + h / 2, c.z), new(size.x, h, size.z), lower, 1.6f, true, "Duvar");
                }
                if (y1 > low)
                {
                    float b = Mathf.Max(low, y0);
                    Slab(k, new(c.x, (b + y1) / 2, c.z), new(size.x, y1 - b, size.z), wallMat, 1.6f, true, "Duvar");
                }
                if (y0 < low && y1 > low)
                    Box(k, new(c.x, low, c.z), alongX ? new(size.x, .05f, size.z + .02f) : new(size.x + .02f, .05f, size.z), 0x2a2a22);
            }
            const float T = .2f, H = Height;
            float back = -HalfZ - T / 2, front = HalfZ + T / 2, north = -HalfX - T / 2, south = HalfX + T / 2;
            // Arka duvar ve güney duvar düz; kuzey duvarda ara sokağa bakan bir pencere.
            Panel(P(0, H / 2, back), P(2 * HalfX + 2 * T, H, T), true);
            Panel(P(south, H / 2, 0), P(T, H, 2 * HalfZ), false);
            Panel(P(north, H / 2, -2.15f), P(T, H, 5.2f), false);
            Panel(P(north, H / 2, 3.55f), P(T, H, 2.4f), false);
            Panel(P(north, .5f, 1.4f), P(T, 1, 1.9f), false);
            Panel(P(north, 2.85f, 1.4f), P(T, .7f, 1.9f), false);
            ShopWindow(k, P(north, 1.75f, 1.4f), 1.9f, 1.5f, -90);
            // Ön cephe: iki büyük vitrin, arasında çift kanatlı kapı (x∈[3.3,4.7]).
            Panel(P(-7.05f, H / 2, front), P(1.1f, H, T), true);
            Panel(P(-1.05f, H / 2, front), P(.7f, H, T), true);
            Panel(P(2.95f, H / 2, front), P(.7f, H, T), true);
            Panel(P(6.15f, H / 2, front), P(2.9f, H, T), true);
            foreach (var (a, b) in new[] { (-6.5f, -1.4f), (-.7f, 2.6f) })
            {
                Panel(P((a + b) / 2, .35f, front), P(b - a, .7f, T), true);
                Panel(P((a + b) / 2, 2.85f, front), P(b - a, .7f, T), true);
                ShopWindow(k, P((a + b) / 2, 1.6f, front), b - a, 1.8f, 0);
            }
            Panel(P(4, 2.8f, front), P(1.4f, .8f, T), true);
            // Kapı kasası ve iki kanat. Kasanın yerel +Z yönü salona bakar; kanatlar oyuncudan uzağa açılır.
            foreach (float x in new[] { 3.3f, 4.7f }) Solid(k, P(x, 1.2f, front), P(.08f, 2.4f, .24f), 0x6b4a2e);
            Solid(k, P(4, 2.42f, front), P(1.48f, .08f, .24f), 0x6b4a2e);
            Box(k, P(4, .005f, front), P(1.32f, .03f, .3f), 0x6e6658);
            var frame = Group(live, "Kıraathane kapısı", P(4, 0, front), 180);
            DoorLeaf(Root(frame, "Sol menteşe", P(-.655f, 0, 0)), 1);
            DoorLeaf(Root(frame, "Sağ menteşe", P(.655f, 0, 0)), -1);
            d.SwingDoors.Add(frame);
            // Tavan: sigara dumanından sararmış; çatı ile birlikte plan görüntüsünde gizlenir.
            Slab(top, P(0, H + .06f, 0), P(2 * HalfX + .4f, .12f, 2 * HalfZ + .4f), Plaster(Smoke), 2, true, "Tavan");
            for (int i = 0; i < 9; i++)
            {
                float w = .5f + (float)r.NextDouble() * 1.5f;
                Box(top, P(((float)r.NextDouble() - .5f) * 12, H - .002f, ((float)r.NextDouble() - .5f) * 7), P(w, .004f, w * .7f), 0x8a7a52)
                    .localEulerAngles = new(0, (float)r.NextDouble() * 90, 0);
            }
            // Üstte iki katlı eski apartman (cephe ön tarafta, sokağa bakar).
            Building(top, "Kıraathane binası", P(0, -.12f, front + .1f), 0, 2 * HalfX + 2 * T + .2f, 2 * HalfZ + 2 * T + .2f, 3, 0xc7b391, r,
                Ground.Skip, H + .24f, false);
            // Dış sıva: ön ve kuzey cephe, sokaktan görünen yüzler.
            var skin = Plaster(0xc7b391);
            Slab(k, P(-7.05f, H / 2 + .06f, front + .115f), P(1.2f, H + .12f, .03f), skin, 3, false, "Dış sıva");
            Slab(k, P(6.15f, H / 2 + .06f, front + .115f), P(2.9f, H + .12f, .03f), skin, 3, false, "Dış sıva");
            foreach (float x in new[] { -1.05f, 2.95f }) Slab(k, P(x, H / 2 + .06f, front + .115f), P(.7f, H + .12f, .03f), skin, 3, false, "Dış sıva");
            Slab(k, P(0, 2.93f, front + .115f), P(15.3f, .86f, .03f), skin, 3, false, "Dış sıva");
            Slab(k, P(north - .115f, H / 2 + .06f, 0), P(.03f, H + .12f, 2 * HalfZ + .4f), skin, 3, false, "Dış sıva");
            Slab(k, P(0, H / 2, back - .115f), P(2 * HalfX + .4f, H, .03f), skin, 3, false, "Dış sıva");
            Slab(k, P(south + .115f, H / 2, 0), P(.03f, H, 2 * HalfZ + .4f), skin, 3, false, "Dış sıva");
            // Su basman kapı boşluğunda kesilir.
            foreach (var (a, b) in new[] { (-7.2f, 3.26f), (4.74f, 8.0f) })
                Box(k, P((a + b) / 2, .3f, front + .14f), P(b - a, .6f, .04f), 0x5a5048);
        }

        static void ShopWindow(Transform k, Vector3 c, float w, float h, float yaw)
        {
            var g = Group(k, "Vitrin", c, yaw);
            foreach (float y in new[] { -h / 2, h / 2 }) Solid(g, P(0, y, 0), P(w, .07f, .22f), 0x6b4a2e);
            int bars = Mathf.Max(2, Mathf.RoundToInt(w / 1.1f));
            for (int i = 0; i <= bars; i++) Solid(g, P(-w / 2 + i * w / bars, 0, 0), P(.06f, h, .14f), 0x6b4a2e);
            var glass = Bootstrap.Current.glass;
            var pane = glass ? Block(g, Vector3.zero, P(w, h, .01f), glass, 0x2d3440) : Box(g, Vector3.zero, P(w, h, .01f), 0x2d3440);
            pane.GetComponent<Collider>().enabled = true;
            // Camdaki kir lekeleri ve bantlı çatlak.
            Box(g, P(-w * .3f, -h * .3f, .012f), P(w * .25f, h * .22f, .002f), 0x8a8270);
            Line(g, P(w * .2f, h * .3f, .013f), P(w * .32f, -h * .1f, .013f), .006f, 0xd8d0b0);
            Line(g, P(w * .32f, -h * .1f, .013f), P(w * .26f, -h * .4f, .013f), .006f, 0xd8d0b0);
            Box(g, P(w * .26f, h * .1f, .016f), P(.3f, .05f, .002f), 0xd9cfa0).localEulerAngles = new(0, 0, 35);
        }

        // Kanat menteşeden yerel s·X yönüne uzanır; kol, iki kanadın buluştuğu kenardadır.
        internal static void DoorLeaf(Transform hinge, int s)
        {
            const int Wood = 0x6b4a2e, Brass = 0xb8a060;
            var leaf = Root(hinge, "Kanat", P(.33f * s, 0, 0));
            Solid(leaf, P(0, .215f, 0), P(.645f, .37f, .05f), Wood);
            Solid(leaf, P(0, 2.22f, 0), P(.645f, .3f, .05f), Wood);
            foreach (int e in new[] { -1, 1 }) Solid(leaf, P(e * .29f, 1.23f, 0), P(.065f, 1.7f, .05f), Wood);
            var glass = Bootstrap.Current.glass;
            if (glass) Block(leaf, P(0, 1.23f, 0), P(.515f, 1.68f, .01f), glass, 0x2d3440);
            Blocker(leaf, P(0, 1.23f, 0), P(.515f, 1.68f, .03f));
            Blocker(leaf, P(.322f * s, 1.2f, 0), P(.03f, 2.3f, .03f)); // iki kanadın arasındaki ince aralığa bakınca da kapı seçilsin
            foreach (int z in new[] { -1, 1 })
            {
                Box(leaf, P(.288f * s, 1.08f, z * .055f), P(.026f, .34f, .02f), Brass);
                foreach (int y in new[] { -1, 1 }) Box(leaf, P(.288f * s, 1.08f + y * .14f, z * .035f), P(.02f, .02f, .03f), Brass);
            }
            // Dış yüzde, cama yapıştırılmış "İTİNİZ".
            Box(leaf, P(0, 1.62f, -.0075f), P(.3f, .11f, .004f), 0xe6e0cc);
            Sign(leaf, "İTİNİZ", P(0, 1.62f, -.011f), .075f, new Color(.55f, .12f, .1f));
        }

        // ---------- Cephe: tabela, çıkma lamba, önündeki sandalyeler ----------

        static void Facade(Transform k, Transform live, System.Random r)
        {
            float f = HalfZ + .2f;
            // Tabela panosu: soluk yeşil, köşesi paslı; harflerden biri düşmüş, kaldırımda yatıyor.
            Box(k, P(-1.6f, 3.0f, f + .12f), P(8.2f, .62f, .08f), 0x24412f);
            Box(k, P(-1.6f, 3.0f, f + .165f), P(8.0f, .54f, .01f), 0x2c5038);
            Box(k, P(-5.5f, 2.78f, f + .17f), P(.4f, .18f, .01f), 0x7a4a2a);
            string title = "ÇİÇEK KIRAATHANESİ";
            float pitch = .41f, x0 = -1.6f - (title.Length - 1) * pitch / 2;
            for (int i = 0; i < title.Length; i++)
            {
                if (title[i] == ' ' || i == 15) continue; // 15: düşen "E"
                var tm = Sign(live, title[i].ToString(), P(x0 + (title.Length - 1 - i) * pitch, 3.0f, f + .18f), .36f, new Color(.98f, .92f, .7f), 180);
                if (i == 8) tm.transform.localEulerAngles = new(0, 180, -14); // eğrilmiş "R"
            }
            var fallen = Sign(live, "E", P(1.2f, .01f, f + .9f), .36f, new Color(.9f, .84f, .64f), 180);
            fallen.transform.localEulerAngles = new(90, 200, 0);
            Sign(live, "Tel: 0 (212) 5_ _  _ _  _ _", P(-1.6f, 2.62f, f + .18f), .09f, new Color(.85f, .82f, .7f), 180);
            // Kapı üstü çıplak ampul ve kafes.
            Line(k, P(4, 2.7f, f + .05f), P(4, 2.7f, f + .45f), .03f, Iron);
            Ball(k, P(4, 2.6f, f + .45f), P(.1f, .13f, .1f), 0xffe2a8, true);
            // Vitrin camlarında yazılar.
            Sign(live, "ÇAY · KAHVE · OKEY · TAVLA", P(-3.95f, 2.25f, f - .09f), .13f, new Color(.95f, .92f, .82f), 180);
            Sign(live, "MAÇ YAYINI VARDIR", P(1, 2.32f, f - .09f), .1f, new Color(.95f, .92f, .82f), 180);
            // Dışarıdaki hasır tabureler ve küllük olarak kullanılan konserve kutusu.
            Stool(k, P(-5.6f, 0, f + .7f), r);
            Stool(k, P(-4.7f, 0, f + .8f), r);
            Disc(k, P(-5.15f, .08f, f + .95f), .1f, .14f, 0x9a9a90);
            Box(k, P(-3.2f, .4f, f + .45f), P(1.2f, .8f, .4f), 0x2a3f8a); // içi boş gazoz kasası yığını
            Box(k, P(-3.2f, .85f, f + .45f), P(1.0f, .1f, .38f), 0x8a2a2a);
            Litter(k, P(0, 0, f + 1.1f), new(13, 1.3f), 40, r, .002f);
        }

        // ---------- Masalar ----------

        static Transform Table(Transform k, string game, Vector2 at, float yaw, System.Random r)
        {
            var t = Group(k, game + " masası", P(at.x, 0, at.y), yaw);
            bool tavla = game == "Tavla", dice = game == "Büyük Zar" || game == "Barbut";
            float size = tavla ? .8f : .92f;
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.size = new(size + .1f, .78f, size + .1f);
            hit.center = new(0, .39f, 0);
            // Ahşap masa, üstünde yeşil çuha (okey ve kâğıt masalarında).
            Box(t, P(0, .74f, 0), P(size, .04f, size), Plank);
            Box(t, P(0, .7f, 0), P(size - .06f, .06f, size - .06f), 0x5a3a22);
            foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                Box(t, P(x * (size / 2 - .06f), .36f, z * (size / 2 - .06f)), P(.05f, .72f, .05f), 0x5a3a22);
            if (!tavla) Box(t, P(0, .763f, 0), P(size - .08f, .006f, size - .08f), dice ? 0x6a4a2e : 0x2f5d3a);
            int seats = tavla || dice && game == "Barbut" ? 2 : 4;
            for (int i = 0; i < seats; i++)
            {
                float a = seats == 2 ? i * 180 : i * 90;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var c = dir * (size / 2 + .32f) + Vector3.right * ((float)r.NextDouble() - .5f) * .12f;
                Chair(t, new(c.x, 0, c.z), a + 180 + ((float)r.NextDouble() - .5f) * 24, r);
            }
            Props(t, game, size, seats, .768f, r);
            return t;
        }

        /// <summary>Masanın üstü: oyun takımı, çay bardakları, kül tablası. Y masanın üst yüzüdür.</summary>
        internal static void Props(Transform t, string game, float size, int seats, float Y, System.Random r)
        {
            bool tavla = game == "Tavla", dice = game == "Büyük Zar" || game == "Barbut";
            if (game == "Okey 101")
            {
                for (int s = 0; s < 4; s++)
                {
                    var g = Group(t, "Istaka", Quaternion.Euler(0, s * 90, 0) * P(0, Y, size / 2 - .1f), s * 90);
                    Box(g, P(0, .02f, 0), P(.6f, .04f, .07f), 0xc49a5c);
                    Box(g, P(0, .055f, -.02f), P(.6f, .03f, .02f), 0xb38a4c);
                    for (int i = 0; i < 11; i++)
                        Box(g, P(-.27f + i * .054f, .06f, .01f), P(.048f, .07f, .016f), 0xeee6d2);
                }
                for (int i = 0; i < 14; i++) // ortadaki çekme taşları
                    Box(t, P(((float)r.NextDouble() - .5f) * .3f, Y + .008f, ((float)r.NextDouble() - .5f) * .3f), P(.048f, .016f, .07f), 0xeee6d2)
                        .localEulerAngles = new(0, (float)r.NextDouble() * 90, 0);
            }
            else if (game == "Pişti" || game == "Batak")
            {
                for (int i = 0; i < 9; i++)
                    Box(t, P(((float)r.NextDouble() - .5f) * .14f, Y + .002f + i * .0015f, ((float)r.NextDouble() - .5f) * .14f), P(.063f, .0012f, .088f),
                        i % 3 == 0 ? 0xf3efe6 : 0xa83232).localEulerAngles = new(0, (float)r.NextDouble() * 180, 0);
                Box(t, P(.25f, Y + .01f, -.25f), P(.063f, .02f, .088f), 0x2b4a9a); // deste
                Box(t, P(-.28f, Y + .002f, .28f), P(.14f, .003f, .2f), 0xeeeeea).localEulerAngles = new(0, 12, 0); // puan kâğıdı
            }
            else if (tavla)
            {
                var b = Group(t, "Tavla", P(0, Y, 0), 0);
                Box(b, P(0, .02f, 0), P(.62f, .04f, .5f), 0x6a3a1e);
                Box(b, P(0, .042f, 0), P(.58f, .004f, .46f), 0xd8c49a);
                Box(b, P(0, .05f, 0), P(.03f, .02f, .5f), 0x4a2a14);
                for (int i = 0; i < 12; i++)
                {
                    float x = -.27f + i * .049f + (i >= 6 ? .02f : 0);
                    foreach (int side in new[] { -1, 1 })
                        Box(b, P(x, .045f, side * .14f), P(.035f, .002f, .17f), (i + (side > 0 ? 1 : 0)) % 2 == 0 ? 0x8a2a1a : 0x2a2a2a);
                }
                for (int i = 0; i < 10; i++)
                    Disc(b, P(-.25f + (i % 5) * .045f + (i >= 5 ? .3f : 0), .05f, (i % 2 == 0 ? .2f : -.2f)), .04f, .012f, i % 2 == 0 ? 0xf0ead8 : 0x3a2a20);
                for (int i = 0; i < 2; i++)
                    Box(b, P(.1f + i * .04f, .055f, .02f), P(.016f, .016f, .016f), 0xf4f0e6).localEulerAngles = new(0, i * 30 + 10, 0);
            }
            else if (dice)
            {
                Disc(t, P(.2f, Y + .05f, .15f), .09f, .1f, 0x3a2a1e); // zar bardağı
                for (int i = 0; i < (game == "Barbut" ? 2 : 3); i++)
                    Box(t, P(-.08f + i * .05f, Y + .009f, -.06f), P(.018f, .018f, .018f), 0xf4f0e6).localEulerAngles = new(0, i * 25, 0);
            }
            // Çay bardakları, kül tablası, kibrit.
            for (int i = 0; i < seats; i++)
            {
                var p = Quaternion.Euler(0, i * (360f / seats) + 35, 0) * P(0, 0, size / 2 - .14f);
                Disc(t, P(p.x, Y + .002f, p.z), .075f, .005f, 0xeeeeee);
                if (r.Next(3) > 0) Glass(t, P(p.x, Y + .006f, p.z), r.Next(2) == 0);
            }
            Ashtray(t, P(-size * .3f, Y, -size * .32f), r);
            if (r.Next(2) == 0) Box(t, P(size * .32f, Y + .007f, -size * .3f), P(.035f, .013f, .05f), 0xb83a2a);
        }

        internal static void Glass(Transform p, Vector3 at, bool full)
        {
            if (!full) { Disc(p, at + P(0, .04f, 0), .045f, .08f, 0xd6dcd8); return; }
            Disc(p, at + P(0, .03f, 0), .044f, .06f, 0x8a2a10); // dolu bardak: altı demli çay, ağzı cam
            Disc(p, at + P(0, .07f, 0), .046f, .02f, 0xd6dcd8);
        }

        internal static void Ashtray(Transform p, Vector3 at, System.Random r)
        {
            Disc(p, at + P(0, .012f, 0), .13f, .024f, 0x9aa0a4);
            Disc(p, at + P(0, .022f, 0), .1f, .006f, 0x4a4a48);
            for (int i = 0; i < 4 + r.Next(4); i++)
                Disc(p, at + P(((float)r.NextDouble() - .5f) * .07f, .03f, ((float)r.NextDouble() - .5f) * .07f), .01f, .03f, 0xd8a060)
                    .localEulerAngles = new(80, (float)r.NextDouble() * 360, 0);
        }

        static void Chair(Transform p, Vector3 at, float yaw, System.Random r)
        {
            var c = Group(p, "Sandalye", at, yaw);
            int kind = r.Next(5);
            if (kind < 2)
            {
                // Plastik sandalye: beyaz ya da solgun yeşil.
                int col = kind == 0 ? 0xdedbd0 : 0x6a8a5a;
                Box(c, P(0, .44f, 0), P(.44f, .04f, .42f), col);
                Box(c, P(0, .72f, -.2f), P(.44f, .48f, .04f), col).localEulerAngles = new(-10, 0, 0);
                foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                    Box(c, P(x * .19f, .21f, z * .18f), P(.04f, .44f, .04f), col).localEulerAngles = new(z * 6, 0, -x * 6);
            }
            else
            {
                // Eski ahşap kahvehane sandalyesi, hasır oturak.
                Box(c, P(0, .45f, 0), P(.4f, .04f, .4f), 0xb8954f);
                foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                    Box(c, P(x * .18f, z < 0 ? .45f : .22f, z * .18f), P(.035f, z < 0 ? .9f : .44f, .035f), 0x5a3a22);
                for (int i = 0; i < 3; i++) Box(c, P(0, .62f + i * .1f, -.18f), P(.38f, .03f, .02f), 0x5a3a22);
            }
            Blocker(c, P(0, .4f, 0), P(.42f, .8f, .42f));
        }

        static void Stool(Transform p, Vector3 at, System.Random r)
        {
            var s = Group(p, "Tabure", at, (float)r.NextDouble() * 90);
            Box(s, P(0, .4f, 0), P(.34f, .05f, .34f), 0xc9a86a);
            foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                Box(s, P(x * .14f, .2f, z * .14f), P(.035f, .4f, .035f), 0x5a3a22);
        }

        // ---------- Soba ----------

        static void Stove(Transform k, Transform live, System.Random r)
        {
            var at = P(-1.80f, 0, -.42f);
            var s = Group(k, "Soba", at, 20);
            Box(s, P(0, .01f, 0), P(.9f, .02f, .9f), 0x6a6a66); // sac altlık
            Disc(s, P(0, .12f, 0), .5f, .06f, 0x2a2a28);
            Disc(s, P(0, .5f, 0), .48f, .74f, 0x34302c);
            Disc(s, P(0, .89f, 0), .52f, .04f, 0x26221e);
            foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                Box(s, P(x * .15f, .05f, z * .15f), P(.04f, .1f, .04f), 0x1a1a18);
            // Ateş kapağı: aralığından kor görünüyor.
            Box(s, P(0, .38f, .235f), P(.22f, .16f, .02f), 0x1a1816);
            Box(s, P(0, .36f, .238f), P(.16f, .05f, .02f), 0xff7a1e, true);
            Box(s, P(0, .41f, .238f), P(.16f, .02f, .02f), 0xffb04a, true);
            Box(s, P(.13f, .38f, .25f), P(.03f, .03f, .03f), 0x8a8a84);
            // Üstünde demlik ve kurumaya bırakılmış eldiven.
            var pot = Group(s, "Çaydanlık", P(-.08f, .91f, 0), 0);
            Disc(pot, P(0, .08f, 0), .2f, .16f, 0xc0c4c8);
            Disc(pot, P(0, .2f, 0), .14f, .1f, 0xb4b8bc);
            Line(pot, P(.1f, .1f, 0), P(.2f, .18f, 0), .02f, 0xb4b8bc);
            Box(s, P(.14f, .92f, .05f), P(.12f, .015f, .2f), 0x6a5a3a);
            // Soba borusu: yukarı çıkar, dirsekle ön vitrine doğru gider, camdaki teneke plakadan dışarı çıkar.
            float px = at.x, pz = at.z, py = 2.35f;
            Disc(k, P(px, (.92f + py) / 2, pz), .13f, py - .92f, 0x2a2826);
            Ball(k, P(px, py, pz), P(.14f, .14f, .14f), 0x2a2826);
            Line(k, P(px, py, pz), P(px, py, HalfZ + .3f), .13f, 0x2a2826);
            for (float z = pz + .8f; z < HalfZ; z += 1.1f) Disc(k, P(px, py, z), .15f, .04f, 0x1e1c1a).localEulerAngles = new(90, 0, 0);
            for (int i = 0; i < 3; i++) Line(k, P(px, py, pz + 1.4f + i * 1.6f), P(px, Height, pz + 1.4f + i * 1.6f), .01f, Iron); // askı teli
            Box(k, P(px, py, HalfZ + .1f), P(.4f, .4f, .04f), 0x8a8a84); // camdaki teneke plaka
            Ball(k, P(px, py, HalfZ + .32f), P(.14f, .14f, .14f), 0x2a2826);
            Line(k, P(px, py, HalfZ + .32f), P(px, 2.6f, HalfZ + .32f), .12f, 0x2a2826);
            Disc(k, P(px, 2.64f, HalfZ + .32f), .2f, .03f, 0x1e1c1a); // şapka
            // Yanında odun ve kömür kovası.
            for (int i = 0; i < 6; i++)
                Disc(k, at + P(.7f + (i % 3) * .1f, .05f + (i / 3) * .09f, .4f), .09f, .46f, i % 2 == 0 ? 0x6a4a2a : 0x7a5a36).localEulerAngles = new(0, 0, 90);
            Disc(k, at + P(-.6f, .16f, .3f), .3f, .32f, 0x3a3a38);
            Ball(k, at + P(-.6f, .32f, .3f), P(.26f, .06f, .26f), 0x141414);
            Blocker(k, at + P(0, .5f, 0), P(.7f, 1, .7f));
            // Ateşin ışığı ve ısının titreşimi.
            var fire = Lamp(live, at + P(0, .6f, .45f), 1.4f, new Color(1, .5f, .18f), 4.5f);
            fire.gameObject.AddComponent<Fire>();
        }

        internal sealed class Fire : MonoBehaviour
        {
            Light glow;
            float seed;
            void Awake() { glow = GetComponent<Light>(); seed = Random.value * 10; }
            void Update()
            {
                float n = Mathf.PerlinNoise(Time.time * 3.1f, seed) * .7f + Mathf.PerlinNoise(Time.time * 11, seed + 3) * .3f;
                glow.intensity = .9f + n * 1.1f;
            }
        }

        // ---------- Ocak: çay tezgâhı, buzdolabı, raflar ----------

        static void Ocak(Transform k, Transform live, System.Random r)
        {
            var o = Group(k, "Ocak", P(6.9f, 0, 1.74f), 0);
            Solid(o, P(0, .45f, 0), P(.8f, .9f, 3.36f), 0x7a5a3a);
            Box(o, P(0, .92f, 0), P(.86f, .04f, 3.42f), 0x9a9a92); // çinko kaplı tezgâh
            for (int i = 0; i < 3; i++) Box(o, P(-.41f, .45f, -1.1f + i * 1.1f), P(.02f, .7f, .9f), 0x6a4a2e);
            // Ocak: iki gözlü tüp ocağı, üstünde ikili demlikler, mavi alev.
            foreach (float z in new[] { .6f, 1.2f })
            {
                Box(o, P(0, .97f, z), P(.36f, .06f, .36f), 0x2a2a28);
                Disc(o, P(0, 1.005f, z), .14f, .01f, 0x4a8aff, true);
                Disc(o, P(0, 1.11f, z), .26f, .2f, 0xc8ccd0);
                Disc(o, P(0, 1.29f, z), .18f, .16f, 0xd0d4d8);
                Line(o, P(-.12f, 1.12f, z), P(-.22f, 1.2f, z), .025f, 0xc0c4c8);
            }
            // Tepsi, ters çevrilmiş bardaklar, şeker kutusu, bardak yıkama leğeni.
            Box(o, P(-.05f, .945f, -.5f), P(.38f, .01f, .5f), 0xc9b46a);
            for (int i = 0; i < 12; i++) Glass(o, P(-.15f + (i % 3) * .1f, .95f, -.68f + (i / 3) * .12f), false);
            Box(o, P(0, 1.0f, -1.05f), P(.2f, .12f, .14f), 0xd8d0b8);
            Box(o, P(0, .9f, -1.4f), P(.5f, .04f, .4f), 0x8a8e92);
            Disc(o, P(0, .98f, -1.4f), .34f, .1f, 0x6a8ab0);
            // Arkadaki raf: bardaklar, kahve cezveleri, nescafe kavanozları; üstünde eski radyo.
            foreach (float y in new[] { 1.55f, 1.95f })
            {
                Box(o, P(.3f, y, 0), P(.24f, .03f, 3.2f), 0x6a4a2e);
                for (int i = 0; i < 14; i++)
                {
                    float z = -1.45f + i * .22f;
                    if (i % 4 == 3) Disc(o, P(.3f, y + .07f, z), .08f, .12f, i % 8 == 3 ? 0x8a5a2a : 0xd8c040);
                    else Glass(o, P(.3f, y + .015f, z), false);
                }
            }
            Box(o, P(.3f, 2.12f, .9f), P(.2f, .22f, .38f), 0x5a3a22);
            Box(o, P(.19f, 2.12f, .85f), P(.01f, .12f, .2f), 0xc8b88a);
            Sign(live, "ÇAY 10   KAHVE 25   GAZOZ 20", P(7.33f, 2.45f, 1.74f), .13f, new Color(.95f, .9f, .75f), 90);
            Box(k, P(7.36f, 2.45f, 1.74f), P(.02f, .34f, 2.3f), 0x2a2a26);
            // Gazoz dolabı: camlı, içi aydınlık.
            var f = Group(k, "Gazoz dolabı", P(6.95f, 0, 4.0f), -90);
            Solid(f, P(0, .9f, 0), P(.62f, 1.8f, .6f), 0xc8322a);
            Box(f, P(0, .95f, .31f), P(.5f, 1.4f, .01f), 0xd8f0ff, true);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 5; j++)
                    Disc(f, P(-.2f + j * .1f, .4f + i * .33f, .2f), .06f, .22f, j % 2 == 0 ? 0x2a6a2a : 0xd88a2a);
            Box(f, P(0, 1.74f, .31f), P(.5f, .1f, .01f), 0xf0e6d0);
            Lamp(live, P(6.6f, 1.2f, 4.0f), .5f, new Color(.8f, .92f, 1), 2.2f);
            // Ocakçının taburesi ve yerdeki tüp.
            Stool(k, P(6.2f, 0, -.2f), r);
            Disc(k, P(6.95f, .35f, -.45f), .3f, .7f, 0x2a5aa8);
            Disc(k, P(6.95f, .74f, -.45f), .12f, .08f, 0x3a3a3a);
        }

        // ---------- WC ve depo ----------

        static void Rooms(Transform k, Transform live, HouseLayout d, System.Random r)
        {
            var wall = Plaster(Cream);
            // WC: x[5.52,7.4] z[-4.75,-2.58]; kapı kuzey duvarında, menteşesi kopmuş, yamuk asılı.
            Slab(k, P(5.46f, 1.6f, -3.67f), P(.12f, 3.2f, 2.18f), wall, 1.6f, true, "WC duvarı");
            Slab(k, P(5.9f, 1.6f, -2.52f), P(.88f, 3.2f, .12f), wall, 1.6f, true, "WC duvarı");
            Slab(k, P(7.25f, 1.6f, -2.52f), P(.3f, 3.2f, .12f), wall, 1.6f, true, "WC duvarı");
            Slab(k, P(6.72f, 2.65f, -2.52f), P(.76f, 1.1f, .12f), wall, 1.6f, true, "WC duvarı");
            var door = Group(k, "Kırık kapı", P(6.36f, 0, -2.46f), -28);
            var leaf = Box(door, P(.36f, 1.04f, 0), P(.72f, 2.04f, .04f), 0x8a7a5a);
            leaf.localEulerAngles = new(0, 0, -3.5f);
            Box(door, P(.6f, 1.0f, .03f), P(.08f, .04f, .04f), Iron);
            Box(door, P(.36f, 1.6f, .025f), P(.18f, .1f, .005f), 0xe8e2d0);
            Sign(live, "WC", P(6.72f, 2.3f, -2.45f), .13f, new Color(.2f, .2f, .2f), 180);
            // Alaturka hela, musluk, ibrik, kova, duvarda paslı leke.
            Box(k, P(6.6f, .03f, -3.9f), P(.5f, .03f, .7f), 0xe8e8e2);
            Box(k, P(6.6f, .045f, -3.8f), P(.18f, .01f, .3f), 0x2a2a28);
            Box(k, P(7.3f, .8f, -3.3f), P(.18f, .14f, .36f), 0xd8d8d2);
            Box(k, P(7.28f, 1.1f, -3.3f), P(.04f, .12f, .04f), 0x9a9a96);
            Disc(k, P(6.0f, .15f, -4.4f), .26f, .3f, 0xc83a2a);
            Disc(k, P(6.3f, .12f, -4.5f), .14f, .24f, 0x8a8a84);
            Box(k, P(7.39f, 1.3f, -3.0f), P(.005f, 1.2f, .5f), 0x8a6a3a);
            Lamp(live, P(6.5f, 2.6f, -3.7f), .5f, new Color(1, .9f, .7f), 2.5f);
            // Depo: x[3.6,5.4] z[-4.75,-3.3]; kapısı yarı açık, içinde kasa, çuval, tüp.
            Slab(k, P(3.54f, 1.6f, -4.0f), P(.12f, 3.2f, 1.5f), wall, 1.6f, true, "Depo duvarı");
            Slab(k, P(4.05f, 1.6f, -3.24f), P(.9f, 3.2f, .12f), wall, 1.6f, true, "Depo duvarı");
            Slab(k, P(4.98f, 2.65f, -3.24f), P(.96f, 1.1f, .12f), wall, 1.6f, true, "Depo duvarı");
            var dd = Group(k, "Depo kapısı", P(5.4f, 0, -3.2f), 115);
            Box(dd, P(-.4f, 1.04f, 0), P(.8f, 2.04f, .04f), 0x6a5a42);
            for (int i = 0; i < 3; i++) Box(k, P(4.0f + i * .4f, .15f + i % 2 * .3f, -4.4f), P(.38f, .3f, .3f), i == 1 ? 0x2a3f8a : 0x8a2a2a);
            Ball(k, P(4.9f, .3f, -4.3f), P(.5f, .6f, .4f), 0xc8b88a);
            Disc(k, P(3.9f, .35f, -3.8f), .3f, .7f, 0x2a5aa8);
        }

        // ---------- Duvar süsleri: TV, saat, takvim, tablo, flama, yasak levhası, portmanto ----------

        static void Walls(Transform k, Transform live, System.Random r)
        {
            float back = -HalfZ + .02f;
            // Köşede raflı eski tüplü televizyon.
            var tv = Group(k, "Televizyon", P(-6.6f, 2.35f, -4.2f), 35);
            Box(tv, P(0, -.32f, 0), P(.7f, .04f, .6f), 0x3a3a38);
            Line(tv, P(0, -.32f, -.25f), P(0, .4f, -.4f), .04f, 0x3a3a38);
            Box(tv, P(0, 0, 0), P(.62f, .5f, .5f), 0x2a2a2c);
            Box(tv, P(0, .02f, .252f), P(.5f, .38f, .01f), 0x4a8a5a, true);
            Box(tv, P(0, -.04f, .26f), P(.46f, .12f, .005f), 0x2a6a3a, true);
            Line(tv, P(.1f, .26f, 0), P(.22f, .5f, -.05f), .008f, 0x9a9a96);
            Line(tv, P(.1f, .26f, 0), P(-.05f, .52f, -.02f), .008f, 0x9a9a96);
            // Duvar saati (durmuş), takvim, soluk manzara tablosu, renkli flamalar.
            Disc(k, P(0, 2.5f, back + .02f), .4f, .04f, 0xeee6d2).localEulerAngles = new(90, 0, 0);
            Line(k, P(0, 2.5f, back + .05f), P(.1f, 2.6f, back + .05f), .015f, 0x1a1a1a);
            Line(k, P(0, 2.5f, back + .05f), P(-.02f, 2.36f, back + .05f), .012f, 0x1a1a1a);
            Box(k, P(1.3f, 2.0f, back + .01f), P(.34f, .5f, .005f), 0xf0ead8);
            Box(k, P(1.3f, 2.17f, back + .015f), P(.34f, .14f, .005f), 0xb83a2a);
            Box(k, P(-3.6f, 2.15f, back + .02f), P(1.2f, .8f, .04f), 0x6a4a2e);
            Box(k, P(-3.6f, 2.15f, back + .045f), P(1.08f, .68f, .005f), 0x7a9aaa);
            Box(k, P(-3.6f, 1.95f, back + .05f), P(1.08f, .28f, .005f), 0x5a7a4a);
            Ball(k, P(-3.35f, 2.35f, back + .052f), P(.14f, .14f, .005f), 0xe8d8a0);
            for (int i = 0; i < 4; i++)
            {
                var flag = Box(k, P(-7.37f, 2.4f, -1.5f + i * .55f), P(.01f, .3f, .45f), i % 2 == 0 ? 0xd8b830 : 0x2a3a8a);
                flag.localEulerAngles = new(i * 3, 0, 0);
            }
            Box(k, P(-7.38f, 1.85f, -.6f), P(.01f, .5f, .7f), 0xe8e2d0);
            Sign(live, "OKEY 101\nTURNUVASI\nCUMA 21:00", P(-7.37f, 1.85f, -.6f), .07f, new Color(.6f, .1f, .08f), -90);
            Box(k, P(-4.0f, 2.62f, back + .015f), P(1.8f, .28f, .01f), 0xf0ead8);
            Sign(live, "İÇERİDE KUMAR OYNAMAK YASAKTIR", P(-4.0f, 2.62f, back + .03f), .09f, new Color(.7f, .1f, .08f), 180);
            Box(k, P(2.6f, 1.75f, back + .015f), P(.9f, .3f, .01f), 0xf0ead8);
            Sign(live, "VERESİYE\nVERİLMEZ", P(2.6f, 1.75f, back + .03f), .07f, new Color(.15f, .15f, .15f), 180);
            // Portmanto ve asılı ceketler, kapı yanında.
            var rack = Group(k, "Portmanto", P(2.6f, 0, 4.3f), 0);
            Disc(rack, P(0, .02f, 0), .4f, .04f, 0x3a2a1e);
            Disc(rack, P(0, .9f, 0), .05f, 1.8f, 0x5a3a22);
            for (int i = 0; i < 4; i++) Line(rack, P(0, 1.7f, 0), Quaternion.Euler(0, i * 90, 0) * P(.2f, 1.85f, 0), .025f, 0x5a3a22);
            Box(rack, P(.15f, 1.35f, 0), P(.12f, .7f, .45f), 0x3a3a42).localEulerAngles = new(0, 0, 6);
            Box(rack, P(-.12f, 1.4f, .1f), P(.1f, .6f, .4f), 0x5a4a32).localEulerAngles = new(0, 40, -5);
            Blocker(rack, P(0, .9f, 0), P(.3f, 1.8f, .3f));
            // Duvardaki rutubet ve dökülen boya.
            for (int i = 0; i < 26; i++)
            {
                float w = .2f + (float)r.NextDouble() * .7f;
                int side = r.Next(3);
                float lift = .004f + i % 6 * .0012f; // üst üste binen lekeler ayrı düzlemde
                var at = side == 0 ? P(((float)r.NextDouble() - .5f) * 13, .3f + (float)r.NextDouble() * 2.6f, back + lift)
                    : side == 1 ? P(-HalfX + lift, .3f + (float)r.NextDouble() * 2.6f, ((float)r.NextDouble() - .5f) * 8)
                    : P(HalfX - lift, .3f + (float)r.NextDouble() * 2.6f, -2.4f + (float)r.NextDouble() * 2);
                var size = side == 0 ? P(w, w * .7f, .004f) : P(.004f, w * .7f, w);
                Box(k, at, size, i % 3 == 0 ? 0x6a5a3a : at.y < 1.25f ? 0x2e4436 : 0x9a8a60);
            }
        }

        // ---------- Dağınıklık ----------

        static void Mess(Transform k, HouseLayout d, System.Random r)
        {
            Litter(k, P(0, 0, 0), new(14, 9), 140, r, 0);
            // Gazete sayfaları (masalarda ve yerde), devrik sandalye, üst üste plastik sandalyeler, süpürge.
            for (int i = 0; i < 6; i++)
                Box(k, P(((float)r.NextDouble() - .5f) * 12, .004f, ((float)r.NextDouble() - .5f) * 8), P(.42f, .003f, .58f), 0xd8d2bc)
                    .localEulerAngles = new(0, (float)r.NextDouble() * 180, 0);
            var down = Group(k, "Devrik sandalye", P(-3.85f, .2f, .7f), 30); // orta koridor Cemal Dayı'nın yolu
            down.localEulerAngles = new(0, 30, 85);
            d.TeaClutter.Add(down);
            Box(down, P(0, .2f, 0), P(.4f, .04f, .4f), 0xb8954f);
            foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                Box(down, P(x * .18f, 0, z * .18f), P(.035f, .44f, .035f), 0x5a3a22);
            for (int i = 0; i < 5; i++)
            {
                var c = Group(k, "Plastik sandalye yığını", P(-6.8f, .02f + i * .09f, -1.9f), 80);
                d.TeaClutter.Add(c);
                Box(c, P(0, .44f, 0), P(.44f, .04f, .42f), 0xdedbd0);
                Box(c, P(0, .72f, -.2f), P(.44f, .48f, .04f), 0xdedbd0).localEulerAngles = new(-10, 0, 0);
            }
            Blocker(k, P(-6.8f, .6f, -1.9f), P(.6f, 1.2f, .6f));
            var broom = Group(k, "Süpürge ve kova", P(5.1f, 0, -2.2f), 0);
            d.TeaClutter.Add(broom);
            Line(broom, P(.2f, 0, 0), P(.3f, 1.4f, -.2f), .03f, 0x8a6a3a);
            Box(broom, P(.19f, .1f, .02f), P(.3f, .2f, .08f), 0xc8a85a);
            Disc(broom, P(-.2f, .15f, .1f), .32f, .3f, 0x3a6a9a); // paspas kovası
            // Gazoz kasaları, boş şişeler, karton kutular, köşede kirli paspas.
            for (int i = 0; i < 4; i++)
            {
                var crate = Box(k, P(5.0f + (i % 2) * .45f, .14f + (i / 2) * .28f, 3.9f), P(.42f, .28f, .32f), i % 2 == 0 ? 0x2a3f8a : 0xc8322a);
                crate.localEulerAngles = new(0, i * 7, 0);
            }
            Blocker(k, P(5.2f, .3f, 3.9f), P(.95f, .6f, .4f));
            for (int i = 0; i < 6; i++)
                Disc(k, P(4.8f + i * .07f, .12f, 4.3f), .06f, .24f, 0x2a6a2a);
            Box(k, P(-6.9f, .2f, 4.2f), P(.5f, .4f, .4f), 0xb89a6a).localEulerAngles = new(0, 15, 0);
            Box(k, P(-6.85f, .55f, 4.25f), P(.4f, .3f, .35f), 0xa88a5a).localEulerAngles = new(0, -8, 0);
            Haze(k, P(0, 2.7f, 0), new Vector3(13, .5f, 8), 2.6f);
        }

        /// <summary>Tavana yakın, ağır asılı sigara dumanı.</summary>
        internal static void Haze(Transform k, Vector3 at, Vector3 size, float rate)
        {
            var haze = Root(k, "Duman bulutu", at).gameObject.AddComponent<ParticleSystem>();
            var main = haze.main;
            main.loop = true;
            main.startLifetime = 14;
            main.startSpeed = .03f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startColor = new Color(.75f, .73f, .66f, .07f);
            main.maxParticles = 40;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = haze.emission;
            emission.rateOverTime = rate;
            var shape = haze.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            var renderer = haze.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = HazeMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Material haze;
        static Material HazeMaterial()
        {
            if (haze) return haze;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    float a = Mathf.Clamp01(1 - d);
                    a *= a * (.75f + .25f * Mathf.PerlinNoise(x * .12f, y * .12f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply(false, true);
            haze = new Material(Bootstrap.Current.smokeBillboard);
            haze.SetTexture("_BaseMap", tex);
            haze.SetColor("_BaseColor", new Color(.72f, .7f, .62f, .085f));
            return haze;
        }

        // ---------- Floresanlar ----------

        static void Lights(Transform k, Transform live)
        {
            var cool = new Color(.86f, 1, .9f);
            var spots = new[] { P(-4.3f, 0, 1.6f), P(.0f, 0, 2.0f), P(3.2f, 0, -.6f), P(-3.8f, 0, -2.4f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var c = spots[i];
                Box(k, c + P(0, Height - .06f, 0), P(1.32f, .1f, .22f), Iron);
                var tube = Box(live, c + P(0, Height - .14f, 0), P(1.22f, .05f, .1f), 0xe8ffe7, true);
                var l = Lamp(live, c + P(0, Height - .5f, 0), i == 3 ? 1.9f : 1.7f, cool, 7.5f);
                if (i == 3) l.gameObject.AddComponent<HouseFlicker>().Tube = tube;
            }
            // Kapı üstündeki ampulün ve vitrinin sokağa vuran ışığı.
            Lamp(live, P(4, 2.4f, HalfZ + .8f), 1.2f, new Color(1, .82f, .55f), 5);
            Lamp(live, P(-3.5f, 1.4f, HalfZ + 1.6f), .7f, cool, 5);
        }
    }
}
