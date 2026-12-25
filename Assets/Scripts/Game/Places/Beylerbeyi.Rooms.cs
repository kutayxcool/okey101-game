using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Beylerbeyi'nin bölümleri: WC ve gizli geçit, teras, sahil yolu, ocak, süsler, ışıklar, müşteriler.
    internal static partial class Beylerbeyi
    {
        // ---------- WC: kırmızı siyah karo, üç kabin; en batıdaki "ARIZALI" kabinin arka duvarı kapıdır ----------

        const float LowTop = 2.62f;

        static void Lavatory(Transform g, Transform root, HouseLayout d)
        {
            Floor(g, 0, 4.0f, 0, 5.5f, 0, .28f, WcTile, 1.2f, "Karo");
            var tile = WcTile;
            var upper = Plaster(0x5b2226);
            // Duvar yüzleri: alt 1,5 m karo, üstü bordo sıva.
            void Face(bool alongX, float at, float a, float b, params (float a, float b, float lo, float hi)[] holes)
            {
                Wall(g, alongX, at, a, b, 0, 1.5f, .06f, tile, 1.2f, "Karo duvar", holes);
                Wall(g, alongX, at, a, b, 1.5f, LowTop, .06f, upper, 2, "Duvar", holes);
            }
            Face(true, .03f, .0f, 4.0f);
            Face(false, .03f, .06f, 5.44f);
            Face(false, 3.97f, .06f, 5.44f, (1.0f, 1.9f, 0, 2.12f));
            Face(true, 5.47f, .06f, 3.94f, (.27f, 1.09f, 0, 2.06f));
            Piece(g, P(0, LowTop, 0), P(4.0f, LowTop + .06f, 5.5f), Plaster(0x4a2c2c), 2, true, "Asma tavan");
            foreach (var (a, b, c, e) in new[] { (.06f, 3.94f, .06f, .075f), (.06f, .075f, .075f, 3.9f), (3.925f, 3.94f, 1.95f, 3.9f) }) // karo üstü altın bordür
                Piece(g, P(a, 1.48f, c), P(b, 1.53f, e), Gold, 1, false, "Bordür");

            // Lavabo tezgâhı ve altın çerçeveli ayna.
            Block(g, P(1.6f, .84f, .36f), P(2.9f, .05f, .58f), Marble, 0xd8d0c0).GetComponent<Collider>().enabled = true;
            Block(g, P(1.6f, .5f, .33f), P(2.8f, .63f, .5f), Finish(0x2e1416, .5f), 0x2e1416).GetComponent<Collider>().enabled = true;
            foreach (float x in new[] { .9f, 2.25f })
            {
                Put(g, "Lavabo", Bowl(), Finish(0xf3efe6, .85f), P(x, .866f, .37f));
                Put(g, "Lavabo içi", BowlInner(), Finish(0xe9e4d8, .85f), P(x, .866f, .37f));
                Put(g, "Musluk", Tube(PlaceKit.Smooth(5, P(0, 0, 0), P(0, .2f, 0), P(0, .27f, .06f), P(0, .24f, .14f)), .013f), Brass, P(x, .866f, .14f));
                foreach (int s in new[] { -1, 1 }) Disc(g, P(x + s * .1f, .9f, .14f), .04f, .06f, 0xb98d45);
                Block(g, P(x, 1.52f, .068f), P(.86f, 1.06f, .012f), Gold, 0xc9a24a);
                Block(g, P(x, 1.52f, .076f), P(.76f, .96f, .006f), Finish(0x6f7d84, .95f, .1f), 0x8fa0a8);
                Lamp(g, P(x, 2.1f, .62f), 1.5f, new Color(1, .82f, .6f), 3.4f);
                Ball(g, P(x, 2.16f, .16f), Vector3.one * .12f, 0xffe6b8, true);
                Block(g, P(x, 2.16f, .09f), P(.05f, .16f, .06f), Gold, 0xc9a24a);
            }
            Blocker(g, P(1.6f, .45f, .33f), P(2.9f, .9f, .56f));
            Box(g, P(3.35f, 1.25f, .12f), P(.28f, .34f, .14f), 0xe8e6e0); // havluluk
            Box(g, P(3.35f, 1.06f, .15f), P(.18f, .1f, .006f), 0xf7f5ef);
            Sign(root, "LÜTFEN\nMUSLUĞU KAPATIN", P(3.35f, 1.62f, .075f), .055f, new Color(.95f, .88f, .7f), 180);

            // Kabinler: bölmeler, kapılar, klozetler.
            var panel = Finish(0x3a1c1e, .42f);
            foreach (float x in new[] { 1.33f, 2.66f }) Piece(g, P(x - .02f, .12f, 3.95f), P(x + .02f, 2.1f, 5.44f), panel, 1, true, "Bölme");
            for (int i = 0; i < 3; i++)
            {
                float a = .06f + i * 1.32f, b = i == 2 ? 3.94f : a + 1.25f, mid = (a + b) / 2, half = .36f;
                Piece(g, P(a, .12f, 3.92f), P(mid - half, 2.1f, 3.96f), panel, 1, true, "Bölme");
                Piece(g, P(mid + half, .12f, 3.92f), P(b, 2.1f, 3.96f), panel, 1, true, "Bölme");
                Piece(g, P(a, 2.1f, 3.91f), P(b, 2.16f, 3.97f), Gold, 1, false, "Üst kayıt");
                var frame = Group(root, i == 0 ? "Arızalı kabin" : "Kabin kapısı", P(mid, 0, 3.94f));
                var hinge = Root(frame, "Menteşe", P(-half, 0, 0));
                var leaf = Block(hinge, P(half, 1.11f, 0), P(2 * half - .012f, 1.98f, .034f), Finish(i == 0 ? 0x1c4636 : 0x4a2226, .42f), 0x4a2226);
                leaf.GetComponent<Collider>().enabled = true;
                foreach (int s in new[] { -1, 1 })
                {
                    Block(hinge, P(half, 1.45f, s * .019f), P(.5f, .9f, .006f), Finish(i == 0 ? 0x17392c : 0x3c1a1e, .42f), 0x3c1a1e);
                    Block(hinge, P(half, .55f, s * .019f), P(.5f, .6f, .006f), Finish(i == 0 ? 0x17392c : 0x3c1a1e, .42f), 0x3c1a1e);
                    Ball(hinge, P(2 * half - .08f, 1.04f, s * .04f), Vector3.one * .045f, 0xc9a24a);
                }
                d.RoomDoors.Add(hinge);
                d.RoomDoorOpenAngles.Add(i == 0 ? 96 : 88); // dışarı, WC'ye doğru
                if (i > 0)
                {
                    Toilet(g, P(mid, 0, 4.95f));
                    continue;
                }
                d.DoorPrompts[hinge] = ("Arızalı kabini aç", "Kabini kapat");
                // Kapıya bantlanmış kâğıt ve eğik asılmış levha.
                var note = Box(hinge, P(half + .01f, 1.56f, -.026f), P(.4f, .26f, .004f), 0xf4f0e2);
                note.localEulerAngles = P(0, 0, 4);
                foreach (int s in new[] { -1, 1 }) Box(hinge, P(half + .01f + s * .18f, 1.56f + .12f + s * .013f, -.03f), P(.09f, .035f, .003f), 0xd8c98a).localEulerAngles = P(0, 0, s * 38);
                Sign(hinge, "ARIZALI", P(half + .01f, 1.58f, -.0305f), .088f, new Color(.72f, .08f, .07f)).transform.localEulerAngles = P(0, 0, 4);
                Sign(hinge, "girmeyiniz", P(half + .013f, 1.49f, -.0305f), .05f, new Color(.15f, .13f, .12f)).transform.localEulerAngles = P(0, 0, 4);
            }
            // Arızalı kabin: klozet sökülmüş, taban contası ve kova kalmış. Arka duvardaki karo levha gizli kapıdır.
            Disc(g, P(.98f, .008f, 4.62f), .2f, .016f, 0x8c8478);
            Disc(g, P(.98f, .012f, 4.62f), .11f, .018f, 0x14100e);
            var bucket = Group(g, "Kova", P(1.14f, 0, 5.24f), 0);
            Disc(bucket, P(0, .13f, 0), .24f, .26f, 0x3f6f8f);
            Line(bucket, P(.02f, .1f, 0), P(-.02f, 1.2f, .16f), .024f, 0x9a7a4a);
            var secret = Group(root, "Gizli kapı", P(.68f, 0, 5.47f));
            var pivot = Root(secret, "Menteşe", P(.4f, 0, 0));
            Piece(pivot, P(-.8f, .012f, -.03f), P(0, 1.5f, .03f), tile, 1.2f, true, "Karo levha");
            Piece(pivot, P(-.8f, 1.5f, -.03f), P(0, 2.05f, .03f), upper, 2, true, "Sıva levha");
            Piece(pivot, P(-.8f, 0, .031f), P(0, 2.05f, .05f), Finish(0x3a3a3c, .35f), 1, false, "Sac arka");
            // El değe değe parlamış karo: dikkatli bakan görür.
            Box(pivot, P(-.62f, 1.05f, -.032f), P(.16f, .16f, .003f), 0x9a3038);
            Line(pivot, P(-.72f, .5f, .07f), P(-.72f, .95f, .07f), .025f, 0x9aa0a4); // içeriden tutamak
            d.RoomDoors.Add(pivot);
            d.RoomDoorOpenAngles.Add(100); // merdivene doğru
            d.DoorPrompts[pivot] = ("Duvarı yokla", "Duvarı çek");

            // WC kapısı.
            var entry = Group(root, "WC kapısı", P(4.03f, 0, 1.45f), -90);
            var hinge2 = Root(entry, "Menteşe", P(-.43f, 0, 0));
            var wood = Finish(0x4f3020, .42f);
            Block(hinge2, P(.43f, 1.04f, 0), P(.85f, 2.06f, .04f), wood, Walnut).GetComponent<Collider>().enabled = true;
            foreach (int s in new[] { -1, 1 })
            {
                foreach (var (y, h) in new[] { (.55f, .7f), (1.5f, .8f) }) Block(hinge2, P(.43f, y, s * .022f), P(.6f, h, .008f), Finish(0x5e3b26, .42f), Walnut);
                Block(hinge2, P(.78f, 1.02f, s * .045f), P(.11f, .024f, .024f), Brass, 0xb98d45);
            }
            Box(hinge2, P(.43f, 1.72f, .029f), P(.26f, .13f, .006f), 0xb98d45);
            Sign(hinge2, "WC", P(.43f, 1.72f, .034f), .1f, new Color(.16f, .09f, .05f), 180);
            d.RoomDoors.Add(hinge2);
            d.RoomDoorOpenAngles.Add(-92);
            foreach (float z in new[] { .96f, 1.94f }) Piece(g, P(3.93f, 0, z - .045f), P(4.13f, 2.16f, z + .045f), wood, 1, false, "Kasa");
            Piece(g, P(3.93f, 2.12f, 1.0f), P(4.13f, 2.21f, 1.9f), wood, 1, false, "Kasa");

            // Tavandaki titrek lamba; kabinlerin üstünde ikinci, sönük ampul.
            var tube = Box(root, P(2.5f, LowTop - .03f, 2.6f), P(.9f, .05f, .12f), 0xffeccc, true);
            var bulb = Lamp(g, P(2.5f, 2.05f, 2.6f), 2.6f, new Color(1, .86f, .68f), 5.6f).gameObject.AddComponent<HouseFlicker>();
            bulb.Tube = tube;
            bulb.Power = 3.3f;
            Lamp(g, P(.75f, 1.9f, 4.7f), .8f, new Color(1, .78f, .55f), 2.4f); // arızalı kabine komşudan sızan ışık
            Passage(g);
        }

        // Kabinin arkasındaki dar merdiven: 3 m iner, sahanlıkta sağa, bodrum geçidine açılır.
        static void Passage(Transform g)
        {
            var bare = Plaster(0x4d4741);
            var stone = Finish(0x5b564f, .12f);
            Stairs(g, .06f, 1.5f, 5.6f, 0, 10.5f, -3, 16, stone, Finish(0x3c3833, .1f));
            Piece(g, P(0, -.28f, 5.5f), P(1.56f, 0, 5.62f), stone, 1, true, "Eşik");
            Floor(g, 0, 1.56f, 10.45f, 13, -3, .2f, stone, 1.4f, "Sahanlık");
            Wall(g, false, .03f, 5.5f, 13, -3, 2.3f, .06f, bare, 1.8f, "Beton");
            Wall(g, false, 1.53f, 5.5f, 13, -3, 2.3f, .06f, bare, 1.8f, "Beton", (10.95f, 12.35f, -3, -.75f));
            Wall(g, true, 12.97f, .06f, 1.5f, -3, 2.3f, .06f, bare, 1.8f, "Beton");
            Wall(g, true, 5.53f, .06f, 1.5f, 0, 2.3f, .06f, bare, 1.8f, "Beton", (.27f, 1.09f, 0, 2.06f));
            Piece(g, P(0, 2.3f, 5.5f), P(1.56f, 2.36f, 13), bare, 1.8f, true, "Tavan");
            // Boru tırabzan, tavandan geçen kablo, kafesli ampuller.
            Put(g, "Tırabzan", Tube(new[] { P(1.42f, .92f, 5.7f), P(1.42f, -2.08f, 10.5f), P(1.42f, -2.08f, 10.9f) }, .02f), Finish(0x7a2f28, .4f, .2f));
            Line(g, P(.1f, 2.2f, 5.6f), P(.1f, 2.2f, 12.9f), .03f, 0x1c1c1c);
            foreach (var (y, z, warm) in new[] { (1.75f, 7.3f, true), (-.55f, 11.6f, false) })
            {
                Ball(g, P(.13f, y, z), P(.09f, .13f, .09f), warm ? 0xffc980 : 0xff6a4a, true);
                for (int i = 0; i < 3; i++) Disc(g, P(.13f, y - .05f + i * .05f, z), .15f, .006f, 0x2a2a2a);
                Lamp(g, P(.4f, y, z), warm ? 3f : 2.4f, warm ? new Color(1, .74f, .44f) : new Color(1, .36f, .24f), 4.4f);
            }
            Sign(g, "SESSİZ OL", P(.066f, -1.35f, 11.65f), .12f, new Color(.72f, .16f, .12f), -90);
        }

        static Mesh bowl, bowlInner;
        static Mesh Bowl() => bowl ? bowl : bowl = Turned(new Vector2(205, 0), new Vector2(208, 8), new Vector2(196, 14), new Vector2(190, 8));
        static Mesh BowlInner() => bowlInner ? bowlInner : bowlInner = Lathe(new Vector2(192, 9), new Vector2(170, 5), new Vector2(120, 3), new Vector2(26, 2), new Vector2(0, 1));

        static Mesh seat, foot;
        static void Toilet(Transform p, Vector3 at)
        {
            var t = Group(p, "Klozet", at);
            var white = Finish(0xf3efe6, .85f);
            seat = seat ? seat : Turned(new Vector2(0, 414), new Vector2(120, 412), new Vector2(178, 420), new Vector2(196, 410), new Vector2(192, 380), new Vector2(130, 250), new Vector2(110, 0));
            Put(t, "Hazne", seat, white).localScale = P(1, 1, 1.18f);
            Disc(t, P(0, .418f, 0), .22f, .006f, 0x2c2622).localScale = P(.2f, .003f, .25f);
            Block(t, P(0, .62f, .34f), P(.4f, .42f, .17f), white, 0xf3efe6).GetComponent<Collider>().enabled = true;
            Block(t, P(0, .845f, .34f), P(.43f, .035f, .2f), white, 0xf3efe6);
            Disc(t, P(0, .87f, .34f), .05f, .02f, 0xb98d45);
            Disc(t, P(.45f, .75f, .05f), .11f, .1f, 0xf6f4ee).localEulerAngles = P(0, 0, 90);
            Blocker(t, P(0, .3f, .05f), P(.42f, .6f, .75f));
        }

        // ---------- Teras: iskele döşemesi, korkuluk, masalar, kayık ----------

        static void Terrace(Transform k, Transform live, Transform lamps, HouseLayout d, System.Random r)
        {
            const float Top = -.06f, Edge = 15.95f, West = -1, East = 19;
            Floor(k, West, East, 13.3f, Edge, Top, .09f, Tint(Planks, 0xcbb79a), 2.6f, "İskele");
            for (int i = 0; i <= 8; i++)
                foreach (float z in new[] { 14.1f, Edge - .15f })
                {
                    float x = West + .2f + i * (East - West - .4f) / 8;
                    Disc(k, P(x, -1.6f, z), .24f, 3.0f, 0x4c3a2a);
                }
            Piece(k, P(West, Top - .28f, Edge - .06f), P(East, Top - .02f, Edge + .04f), Finish(0x5a4330, .2f), 1, false, "Alın");
            // Taş rıhtım.
            Slab(k, P(9, -1.3f, 13.06f), P(62, 2.4f, .5f), Plaster(0x8b8678), 2, true, "Rıhtım");
            // Korkuluk: x 8–10,6 arası kayık iskelesi, zincirle kapalı.
            var white = Finish(Ivory, .3f);
            void Railing(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.5f));
                for (int i = 0; i <= n; i++)
                {
                    var q = Vector3.Lerp(a, b, (float)i / n);
                    Block(k, q + P(0, .52f, 0), P(.09f, 1.04f, .09f), white, Ivory);
                    Ball(k, q + P(0, 1.09f, 0), Vector3.one * .12f, Ivory);
                }
                var mid = (a + b) / 2;
                float len = Vector3.Distance(a, b), yaw = Mathf.Abs(b.x - a.x) > .1f ? 90 : 0;
                foreach (var (y, h) in new[] { (.96f, .06f), (.16f, .05f) })
                    Block(k, mid + P(0, y, 0), P(.055f, h, len), white, Ivory).localEulerAngles = P(0, yaw, 0);
                int bars = Mathf.RoundToInt(len / .16f);
                for (int i = 1; i < bars; i++) Block(k, Vector3.Lerp(a, b, (float)i / bars) + P(0, .56f, 0), P(.026f, .76f, .026f), white, Ivory);
                var c = Root(k, "Engel", mid + P(0, .7f, 0)).gameObject.AddComponent<BoxCollider>();
                c.transform.localEulerAngles = P(0, yaw, 0);
                c.size = P(.12f, 1.5f, len + .1f);
            }
            float rail = Edge - .1f;
            Railing(P(West + .06f, Top, rail), P(8, Top, rail));
            Railing(P(10.6f, Top, rail), P(East - .06f, Top, rail));
            Railing(P(West + .06f, Top, 13.5f), P(West + .06f, Top, rail - .12f));
            Railing(P(East - .06f, Top, 13.5f), P(East - .06f, Top, rail - .12f));
            Put(k, "Zincir", Tube(PlaceKit.Smooth(6, P(8.05f, .82f, rail), P(9.3f, .6f, rail), P(10.55f, .82f, rail)), .014f, 6), Finish(0x3c4043, .5f));
            Blocker(k, P(9.3f, .6f, rail), P(2.6f, 1.3f, .1f));
            // Can simidi, bayrak direği, deniz feneri biçimli fenerler.
            var ring = Put(k, "Can simidi", Tube(Arc(Vector3.zero, .27f, 0, 330, 11), .062f, 10, true), Finish(0xe6542e, .35f), P(8, .66f, rail - .1f));
            ring.localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 4; i++) Ball(k, P(8, .66f, rail - .1f) + Quaternion.Euler(0, 0, i * 90 + 45) * P(.27f, 0, 0), P(.14f, .14f, .13f), 0xf4f1e8);
            var pole = P(17.9f, Top, rail - .25f);
            Disc(k, pole + P(0, 1.9f, 0), .06f, 3.8f, 0xe8e4da);
            Ball(k, pole + P(0, 3.84f, 0), Vector3.one * .1f, 0xc9a24a);
            var flag = Root(live, "Bayrak", pole + P(0, 3.3f, 0)).gameObject.AddComponent<Banner>();
            flag.Init();
            // Teras masaları: mermer, döküm ayak; oturup denizi seyredilir.
            foreach (float x in new[] { 12.6f, 15.6f })
            {
                var t = Group(k, "Teras masası", P(x, Top, 14.65f));
                Put(t, "Mermer", roundMarble ? roundMarble : roundMarble = Turned(new Vector2(0, 742), new Vector2(395, 742), new Vector2(410, 734), new Vector2(408, 716), new Vector2(390, 712), new Vector2(0, 712)), Marble);
                Disc(t, P(0, .36f, 0), .07f, .7f, 0x22262a);
                for (int i = 0; i < 3; i++) Line(t, P(0, .1f, 0), Quaternion.Euler(0, i * 120, 0) * P(0, .02f, .34f), .045f, 0x22262a);
                Blocker(t, P(0, .4f, 0), P(.7f, .8f, .7f));
                Kiraathane.Ashtray(t, P(.12f, .742f, .16f), r);
                foreach (int s in new[] { -1, 1 })
                {
                    Disc(t, P(s * .22f, .745f, -.03f), .085f, .006f, 0xf2eee4);
                    Kiraathane.Glass(t, P(s * .22f, .748f, -.03f), true);
                    var chair = Thonet(t, P(s * .74f, 0, 0), s * -90 + s * -34, 0x3c5a63);
                    var eye = Offset + t.localPosition + chair.localPosition + P(0, 1.2f, 0);
                    d.Seats.Add(new HouseSpot { Prompt = "Otur, Boğaz'ı seyret", Target = chair, EyePos = eye, EyeEuler = P(3, x > 14 ? -18 : -8, 0) });
                }
            }
            // Duvar dibinde sıra, saksılar.
            foreach (float x in new[] { 3.0f, 6.0f })
            {
                var b = Group(k, "Sıra", P(x - .05f, Top, 13.62f));
                for (int i = 0; i < 3; i++) Block(b, P(0, .44f, -.1f + i * .13f), P(1.7f, .035f, .11f), Finish(0x3c5a63, .35f), 0x3c5a63);
                for (int i = 0; i < 2; i++) Block(b, P(0, .66f + i * .16f, -.2f), P(1.7f, .1f, .03f), Finish(0x3c5a63, .35f), 0x3c5a63);
                foreach (int s in new[] { -1, 1 }) Block(b, P(s * .74f, .32f, -.02f), P(.06f, .66f, .4f), Finish(0x22262a, .4f), 0x22262a);
                Blocker(b, P(0, .4f, 0), P(1.7f, .8f, .44f));
                d.Seats.Add(new HouseSpot { Prompt = "Otur, Boğaz'ı seyret", Target = b, EyePos = Offset + P(x, 1.16f, 13.75f), EyeEuler = P(3, -16, 0) });
            }
            for (int i = 0; i < 6; i++) Flowers(k, P(new[] { .2f, 1.6f, 4.4f, 11.1f, 14.1f, 17.4f }[i], Top, 13.55f), .24f);
            // Balık kasaları, ağ, kürekler.
            var gear = Group(k, "Balıkçı eşyası", P(-.4f, Top, 14.3f), 12);
            for (int i = 0; i < 3; i++) Box(gear, P(0, .1f + i * .2f, 0), P(.55f, .18f, .38f), i == 1 ? 0x2f7fa8 : 0xdfe3e2);
            Ball(gear, P(.1f, .66f, 0), P(.6f, .22f, .42f), 0x2f6b5a);
            Blocker(gear, P(0, .35f, 0), P(.6f, .8f, .45f));
            foreach (int s in new[] { 0, 1 }) Line(k, P(-.85f + s * .12f, Top, 13.42f), P(-.7f + s * .1f, 2.5f, 13.36f), .045f, 0xb98a52);

            // Kayık: ıskarmozlu, iki oturaklı sandal; suda sallanır.
            var boat = Root(live, "Kayık", P(15.4f, Bosphorus.Level + .1f, 17.6f));
            var hull = new List<Vector2> { new(-2.0f, -.42f), new(-1.2f, -.72f), new(.8f, -.74f), new(1.7f, -.45f), new(2.3f, 0), new(1.7f, .45f), new(.8f, .74f), new(-1.2f, .72f), new(-2.0f, .42f) };
            Put(boat, "Gövde", Hull(hull, .52f), Finish(0xf0ece0, .3f));
            Put(boat, "Küpeşte", Rim(hull, .52f), Finish(0x2b6a8c, .4f));
            foreach (float x in new[] { -1.1f, .35f }) Box(boat, P(x, .36f, 0), P(.26f, .04f, 1.3f), 0xb98a52);
            foreach (int s in new[] { -1, 1 }) Line(boat, P(-.9f, .5f, s * .3f), P(1.5f, .56f, s * .42f), .045f, 0xc79a5e);
            Put(k, "Halat", Tube(PlaceKit.Smooth(6, P(12.9f, .4f, rail), P(13.1f, -.5f, 16.6f), P(13.5f, -.68f, 17.45f)), .016f, 6), Finish(0xcbb98e, .1f));

            // Saçak boyunca ampul dizisi: karanlıkta yanar.
            var bulbs = PlaceKit.Smooth(7, P(-.9f, 2.5f, rail), P(3.5f, 2.15f, rail), P(8, 2.55f, rail), P(13, 2.15f, rail), P(18.9f, 2.5f, rail));
            Put(k, "Kablo", Tube(bulbs, .008f, 5), Paint(0x1c1c1c));
            foreach (float x in new[] { -.94f, 8, 18.94f }) Disc(k, P(x, 1.25f, rail), .05f, 2.6f, Ivory);
            for (int i = 1; i < bulbs.Count - 1; i++)
            {
                Ball(k, bulbs[i] - P(0, .06f, 0), Vector3.one * .07f, 0xd9cfae);
                Ball(lamps, bulbs[i] - P(0, .06f, 0), Vector3.one * .085f, i % 3 == 0 ? 0xffb35c : 0xffe2a8, true);
            }
            foreach (float x in new[] { 1.8f, 6.4f, 12.4f, 16.6f }) Lamp(lamps, P(x, 2.1f, 15.1f), 2.2f, new Color(1, .76f, .46f), 5.6f);
        }

        static Mesh roundMarble;

        // Küpeşteden karinaya daralan tekne; dışı ve içi ayrı yüz.
        static Mesh Hull(List<Vector2> rim, float h)
        {
            int n = rim.Count;
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (float inset in new[] { 0f, .05f })
            {
                int k = v.Count;
                foreach (var q in rim) v.Add(new(q.x * (1 - inset * .6f), h, q.y * (1 - inset * 1.6f)));
                foreach (var q in rim) v.Add(new(q.x * .84f, inset * 1.6f, q.y * .46f));
                for (int i = 0; i < n; i++)
                {
                    int a = k + i, b = k + (i + 1) % n, c = a + n, e = b + n;
                    t.AddRange(inset == 0 ? new[] { a, b, c, b, e, c } : new[] { a, c, b, b, c, e });
                }
                for (int i = 1; i < n - 1; i++) t.AddRange(inset == 0 ? new[] { k + n, k + n + i, k + n + i + 1 } : new[] { k + n, k + n + i + 1, k + n + i });
            }
            var m = new Mesh { name = "Tekne" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh Rim(List<Vector2> rim, float h)
        {
            var path = new List<Vector3>();
            foreach (var q in rim) path.Add(new(q.x, h, q.y));
            return Tube(path, .04f, 6, true);
        }

        // ---------- Sokak yüzü: üst kat, saçak, tabela, komşu yalılar, sahil yolu ----------

        static void Street(Transform k, Transform live, Transform lamps, System.Random r)
        {
            var skin = Tint(Siding, Facade);
            var ivory = Finish(Ivory, .3f);
            // Üst kat: sokağa taşan cumba, geniş saçak, kiremit çatı.
            Piece(k, P(-.32f, 3.62f, -.3f), P(18.32f, 6.7f, 13.3f), skin, 1.2f, true, "Üst kat");
            Piece(k, P(5.4f, 3.62f, -1.35f), P(12.6f, 6.7f, -.3f), skin, 1.2f, false, "Cumba");
            foreach (float x in new[] { 5.55f, 12.45f }) Line(k, P(x, 2.9f, -.32f), P(x, 3.6f, -1.2f), .12f, Ivory);
            Block(k, P(9, 3.6f, -.83f), P(7.3f, .1f, 1.12f), ivory, Ivory);
            void Band(float y, float h) { Block(k, P(9, y, 6.5f), P(18.76f, h, 13.72f), ivory, Ivory); }
            Band(6.76f, .12f);
            void Sash(float x, float z, bool back)
            {
                var w = Group(k, "Üst pencere", P(x, 5.15f, z), back ? 0 : 180);
                Box(w, P(0, 0, .012f), P(.94f, 1.6f, .02f), 0x1f2a33);
                foreach (int s in new[] { -1, 1 })
                {
                    Block(w, P(s * .5f, 0, .03f), P(.09f, 1.76f, .06f), ivory, Ivory);
                    Block(w, P(s * .78f, 0, .03f), P(.42f, 1.66f, .045f), Finish(Trim, .3f), Trim); // panjur
                    for (int i = 0; i < 9; i++) Block(w, P(s * .78f, -.68f + i * .17f, .056f), P(.34f, .05f, .02f), Finish(0x255066, .3f), Trim);
                }
                foreach (float y in new[] { -.84f, .84f }) Block(w, P(0, y, .032f), P(1.1f, .09f, .064f), ivory, Ivory);
                Block(w, P(0, 0, .028f), P(.04f, 1.6f, .03f), ivory, Ivory);
                Block(w, P(0, .28f, .027f), P(.92f, .04f, .028f), ivory, Ivory);
                if (!back && x is > 6 and < 9.5f) Box(lamps, w.localPosition + w.localRotation * P(0, 0, .024f), P(.92f, 1.58f, .004f), 0xffcf8c, true);
            }
            foreach (float x in new[] { 1.4f, 3.7f, 14.3f, 16.6f }) Sash(x, -.3f, false);
            foreach (float x in new[] { 6.7f, 9, 11.3f }) Sash(x, -1.35f, false);
            foreach (float x in new[] { 1.5f, 4.2f, 6.9f, 11.1f, 13.8f, 16.5f }) Sash(x, 13.3f, true);
            Roof(k, -1.0f, 19.0f, -1.9f, 14.1f, 6.82f, 2.5f, 0x9a4a34);

            // Tabela: altın yaldız harfli, camaltı.
            Block(k, P(9, 3.12f, -.36f), P(6.5f, .56f, .1f), Finish(0x173a34, .5f), 0x173a34);
            Block(k, P(9, 3.12f, -.38f), P(6.64f, .7f, .05f), Gold, 0xc9a24a);
            Sign(live, "BEYLERBEYİ KAHVEHANESİ", P(9, 3.14f, -.416f), .34f, new Color(1, .86f, .5f));
            Sign(live, "1911", P(6.1f, 3.12f, -.416f), .15f, new Color(1, .86f, .5f));
            Sign(live, "1911", P(11.9f, 3.12f, -.416f), .15f, new Color(1, .86f, .5f));
            foreach (float x in new[] { 6.6f, 9, 11.4f })
            {
                Put(k, "Tabela lambası", Tube(PlaceKit.Smooth(4, P(x, 3.5f, -.32f), P(x, 3.66f, -.6f), P(x, 3.56f, -.82f)), .016f, 6), Finish(0x22262a, .4f));
                Ball(k, P(x, 3.5f, -.82f), P(.18f, .12f, .18f), 0x22262a);
                Lamp(lamps, P(x, 3.3f, -.95f), 1.7f, new Color(1, .8f, .5f), 3.4f);
            }
            // Kapı yanı fenerler, saksılar, tahta sıra.
            foreach (float x in new[] { 7.45f, 10.55f })
            {
                Box(k, P(x, 2.2f, -.42f), P(.04f, .06f, .24f), 0x22262a);
                Box(k, P(x, 2.05f, -.52f), P(.18f, .28f, .18f), 0x22262a);
                Box(lamps, P(x, 2.05f, -.52f), P(.188f, .2f, .12f), 0xffd592, true);
                Lamp(lamps, P(x, 1.95f, -.85f), 1.8f, new Color(1, .76f, .44f), 4.2f);
                Flowers(k, P(x, Pavement, -.62f), .3f);
            }
            Sign(live, "Çay  ·  Kahve  ·  Satranç  ·  Tavla", P(6.1f, 1.18f, -.33f), .1f, new Color(.96f, .9f, .74f));
            var bench = Group(k, "Sıra", P(13.0f, Pavement, -.72f));
            Block(bench, P(0, .44f, 0), P(1.8f, .05f, .34f), Finish(0x7a4a2a, .35f), 0x7a4a2a);
            foreach (int s in new[] { -1, 1 }) Block(bench, P(s * .75f, .21f, 0), P(.06f, .42f, .3f), Finish(0x5a3520, .3f), 0x5a3520);
            Blocker(bench, P(0, .3f, 0), P(1.8f, .6f, .36f));

            // Kaldırım, yol, karşı kaldırım.
            void Strip(float z0, float z1, float top, Material m, float tile, string name)
            {
                for (int i = 0; i < 8; i++) Piece(k, P(-22 + i * 7.75f, top - .3f, z0), P(-22 + (i + 1) * 7.75f, top, z1), m, tile, true, name);
            }
            Strip(-2.4f, -.3f, Pavement, Pavers, 1.2f, "Kaldırım");
            Strip(-8.9f, -2.4f, Pavement - .12f, Asphalt, 5, "Sahil yolu");
            Strip(-11.2f, -8.9f, Pavement, Pavers, 1.2f, "Karşı kaldırım");
            foreach (float z in new[] { -2.44f, -8.86f }) Box(k, P(9, Pavement - .055f, z), P(62, .12f, .16f), 0x9a968e);
            for (float x = -21; x < 39; x += 5) Box(k, P(x, Pavement - .117f, -5.65f), P(2.6f, .006f, .12f), 0xd9d3b8);
            // Bitişikteki yalılar ve aralarındaki bahçe duvarları.
            Yali(k, lamps, P(-7.6f, 0, 0), 9.6f, 0xd9c7a0, 0x6e7f52, r);
            Yali(k, lamps, P(26.1f, 0, 0), 11.6f, 0x7f9aa8, 0xe8e2d2, r, true);
            Yali(k, lamps, P(-18.5f, 0, 0), 9.0f, 0xc98a76, 0xe8e2d2, r);
            foreach (var (a, b) in new[] { (-2.8f, -.3f), (18.3f, 20.3f) })
            {
                Piece(k, P(a, Pavement, -.2f), P(b, 2.1f, 0), Brick, 1.4f, true, "Bahçe duvarı");
                Piece(k, P(a - .02f, 2.1f, -.26f), P(b + .02f, 2.2f, .06f), Plaster(0xb9b0a0), 1, false, "Harpuşta");
                Piece(k, P(a, -.3f, 0), P(b, -.1f, 13.3f), Dirt, 3, true, "Bahçe");
                Piece(k, P(a, -.1f, 13.1f), P(b, 1.4f, 13.28f), Brick, 1.4f, true, "Bahçe duvarı");
            }
            Tree(k, P(-1.6f, -.1f, 6), r);
            Tree(k, P(19.4f, -.1f, 5), r);
            // Karşı sıra ve arkada yükselen Beylerbeyi sırtları.
            int[] colors = { 0xd9c2a7, 0xc9b8a3, 0xbfc4c9, 0xd7b46f, 0xd9b1a3 };
            float at = -21;
            for (int i = 0; at < 40; i++)
            {
                // Sıra, Bizim Sokak'ın köşe binasına kadar gider.
                float w = 9 + r.Next(5);
                if (at + w > 32) w = 40.55f - at;
                Building(k, "Karşı bina", P(at + w / 2, Pavement, -11.2f), 0, w, 9, 3 + i % 3, colors[i % colors.Length], r, i % 3 == 1 ? Ground.Shop : Ground.Door);
                at += w + .02f;
            }
            foreach (var (x, h) in new[] { (-14f, 20f), (2f, 25f), (17f, 22f), (31f, 27f) }) Building(k, "Sırt", P(x, 3, -27), 0, 14, 8, Mathf.RoundToInt(h / FloorH), colors[r.Next(5)], r, Ground.Door, FloorH, false);
            // Lambalar, ağaçlar, park etmiş arabalar.
            foreach (float x in new[] { -7.5f, -1.7f, 16.6f, 27.5f })
            {
                var l = StreetLamp(k, lamps, P(x, Pavement, -2.1f), 90, false);
                l.intensity *= 5;
            }
            foreach (float x in new[] { -4.4f, 14.7f, 23.5f }) Tree(k, P(x, Pavement, -1.95f), r);
            foreach (var (x, z, yaw, paint, style) in new[] { (20.5f, -3.25f, 0f, 0x2d4a6b, CarStyle.Sedan), (-9.5f, -3.25f, 0f, 0xc9c4b4, CarStyle.Hatch), (12f, -8.05f, 180f, 0x7a2f2a, CarStyle.Hatch) })
            {
                var car = Automobile(k, P(x, Pavement - .12f, z), yaw, paint, style);
                var hit = car.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, .7f, 0);
                hit.size = P(4.3f, 1.4f, 1.8f);
            }
            BusStop.Build(k, lamps, P(.2f, Pavement, -1.35f), 180, "BEYLERBEYİ", CareerMode.OpenBus);
        }

        // Dört yana eğimli kiremit çatı; saçak altı düz.
        static void Roof(Transform k, float x0, float x1, float z0, float z1, float y, float h, int color)
        {
            float inset = Mathf.Min((x1 - x0) / 2, (z1 - z0) / 2) * .92f;
            Vector3 a = P(x0, y, z0), b = P(x1, y, z0), c = P(x1, y, z1), e = P(x0, y, z1);
            Vector3 f = P(x0 + inset, y + h, (z0 + z1) / 2), g = P(x1 - inset, y + h, (z0 + z1) / 2);
            var v = new List<Vector3>();
            var t = new List<int>();
            void Face(params Vector3[] q)
            {
                int n = v.Count;
                v.AddRange(q);
                for (int i = 1; i < q.Length - 1; i++) t.AddRange(new[] { n, n + i, n + i + 1 });
            }
            Face(a, f, g, b); Face(b, g, c); Face(c, g, f, e); Face(e, f, a); Face(a, b, c, e);
            var m = new Mesh { name = "Çatı" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            Put(k, "Çatı", m, Paint(color));
            Block(k, P((x0 + x1) / 2, y - .04f, (z0 + z1) / 2), P(x1 - x0, .08f, z1 - z0), Finish(Ivory, .2f), Ivory);
        }

        static void Yali(Transform k, Transform lamps, Vector3 at, float w, int color, int shutter, System.Random r, bool park = false)
        {
            var skin = Tint(Siding, color);
            float x0 = at.x - w / 2, x1 = at.x + w / 2;
            Piece(k, P(x0, Pavement, -.2f), P(x1, 6.3f, 13.2f), skin, 1.2f, true, "Yalı");
            Roof(k, x0 - .5f, x1 + .5f, -.8f, 13.8f, 6.42f, 2.1f, 0x8e4634);
            int n = Mathf.FloorToInt(w / 2.3f);
            void Window(Vector3 c, float yaw, bool lit)
            {
                var g = Group(k, "Pencere", c, yaw);
                Box(g, P(0, 0, .012f), P(.9f, 1.5f, .02f), 0x1f2a33);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(g, P(s * .48f, 0, .03f), P(.08f, 1.64f, .06f), Ivory);
                    Box(g, P(s * .72f, 0, .026f), P(.38f, 1.54f, .04f), shutter);
                }
                foreach (float y in new[] { -.79f, .79f }) Box(g, P(0, y, .032f), P(1.04f, .08f, .064f), Ivory);
                Box(g, P(0, 0, .027f), P(.04f, 1.5f, .03f), Ivory);
                if (lit) Box(lamps, g.localPosition + g.localRotation * P(0, 0, .024f), P(.88f, 1.48f, .004f), 0xffcf8c, true);
            }
            if (park)
            {
                // Parka bakan yan yüz: iki sıra pencere, kat silmesi, köşe tahtaları ve pencere önü çiçekleri.
                for (int f = 0; f < 2; f++)
                    for (int i = 0; i < 5; i++)
                    {
                        float z = 1.4f + i * 2.6f;
                        Window(P(x1, 1.6f + f * 3, z), 90, (i + f) % 3 == 1);
                        if ((i + f) % 2 != 0) continue;
                        Box(k, P(x1 + .13f, .72f + f * 3, z), P(.2f, .16f, 1.0f), 0x7a4a2a);
                        for (int j = 0; j < 5; j++) Ball(k, P(x1 + .14f, .86f + f * 3, z - .4f + j * .2f), P(.19f, .17f, .2f), j % 2 == 0 ? 0xc8455a : 0x4d7a3a);
                    }
                Box(k, P(x1 + .02f, 3.1f, 6.5f), P(.07f, .16f, 13.4f), Ivory);
                Box(k, P(x1 + .02f, 6.2f, 6.5f), P(.07f, .2f, 13.4f), Ivory);
                foreach (float z in new[] { -.12f, 13.12f }) Box(k, P(x1 + .02f, 3.2f, z), P(.07f, 6.2f, .2f), Ivory);
            }
            for (int f = 0; f < 2; f++)
                for (int i = 0; i < n; i++)
                    foreach (bool back in new[] { false, true })
                    {
                        float x = x0 + w * (i + .5f) / n;
                        if (f == 0 && !back && i == n / 2)
                        {
                            Box(k, P(x, 1.05f, -.22f), P(1.24f, 2.34f, .05f), Ivory);
                            Box(k, P(x, 1.0f, -.25f), P(1.0f, 2.2f, .04f), shutter);
                            continue;
                        }
                        Window(P(x, 1.55f + f * 3, back ? 13.2f : -.2f), back ? 0 : 180, r.NextDouble() < .4);
                    }
        }

        // ---------- Ocak: çini duvar, bakır çaydanlıklar, semaver, mermer tezgâh ----------

        static void Hearth(Transform k, Transform live, System.Random r)
        {
            var walnut = Finish(0x4f2e1b, .45f);
            // Kuzey bölmesi ve sokak yanındaki duvarlar çini.
            Piece(k, P(14.25f, 0, 3.58f), P(18, High, 3.72f), Plaster(Cream), 2.4f, true, "Bölme");
            for (int i = 0; i < 2; i++) Piece(k, P(14.9f + i * 1.53f, .9f, 3.555f), P(14.9f + (i + 1) * 1.53f, 2.5f, 3.58f), Cini, .5f, false, "Çini");
            Piece(k, P(17.965f, .9f, .1f), P(18, 2.5f, 3.555f), Cini, .5f, false, "Çini");
            Piece(k, P(14.9f, 2.5f, 3.545f), P(17.96f, 2.56f, 3.58f), Gold, 1, false, "Bordür");
            // Tezgâh: ceviz gövde, mermer üst.
            Piece(k, P(14.34f, 0, .06f), P(14.9f, .98f, 3.58f), walnut, 1, true, "Tezgâh");
            Block(k, P(14.6f, 1.005f, 1.82f), P(.74f, .05f, 3.52f), Marble, 0xd8d0c0);
            for (int i = 0; i < 5; i++)
            {
                Block(k, P(14.33f, .5f, .42f + i * .7f), P(.02f, .74f, .58f), Finish(0x643c24, .45f), Walnut);
                Block(k, P(14.322f, .5f, .42f + i * .7f), P(.012f, .3f, .3f), Cini, 0x2d5a8a);
            }
            Disc(k, P(14.24f, .2f, 1.82f), .035f, 3.4f, 0xb98d45).localEulerAngles = P(90, 0, 0);
            Blocker(k, P(16.4f, 1.6f, .12f), P(3.2f, 3.2f, .1f));
            // Ahşap direkler ve oymalı alınlık.
            foreach (float z in new[] { .12f, 3.5f }) Block(k, P(14.62f, 2.25f, z), P(.12f, 2.5f, .12f), walnut, Walnut);
            Block(k, P(14.62f, 3.1f, 1.81f), P(.1f, .3f, 3.3f), walnut, Walnut);
            for (int i = 0; i < 9; i++) Disc(k, P(14.62f, 2.95f, .4f + i * .355f), .3f, .1f, Walnut).localEulerAngles = P(0, 0, 90);
            Sign(live, "OCAK", P(14.56f, 3.1f, 1.81f), .2f, new Color(1, .84f, .48f), 90);
            // Arka ocak: çinko tezgâh, bakır davlumbaz, dört gözde çaydanlık.
            Piece(k, P(17.15f, 0, .1f), P(17.96f, .86f, 3.5f), Finish(0x5a4a3a, .3f), 1, true, "Ocak gövdesi");
            Block(k, P(17.55f, .885f, 1.8f), P(.86f, .05f, 3.4f), Steel, 0x9aa0a4);
            for (int i = 0; i < 4; i++)
            {
                float z = .8f + i * .75f;
                Box(k, P(17.5f, .93f, z), P(.36f, .05f, .36f), 0x1f1f1e);
                Disc(k, P(17.5f, .965f, z), .15f, .02f, 0x4a8aff, true);
                Kettle(k, P(17.5f, .98f, z), i % 2 == 0);
            }
            var hood = new List<Vector2> { new(17.02f, .3f), new(17.96f, .3f), new(17.96f, 3.4f), new(17.02f, 3.4f) };
            Put(k, "Davlumbaz", Prism(hood, .22f), Finish(0xa8623a, .6f, .35f), P(0, 2.1f, 0));
            Slab(k, P(17.62f, 2.9f, 1.85f), P(.6f, 1.2f, 1.9f), Finish(0x9c5a36, .6f, .35f), 1, false, "Davlumbaz bacası");
            // Raf: bardak takımı, cezveler, kahve kutuları (kuzey duvarında).
            foreach (float y in new[] { 1.5f, 1.95f })
            {
                Block(k, P(16.0f, y, 3.44f), P(2.0f, .03f, .22f), walnut, Walnut);
                for (int i = 0; i < 13; i++)
                {
                    float x = 15.1f + i * .15f;
                    if (y > 1.8f && i % 3 == 0) { Disc(k, P(x, y + .08f, 3.43f), .1f, .13f, i % 2 == 0 ? 0x8a2a26 : 0x2b5f7d); Disc(k, P(x, y + .15f, 3.43f), .102f, .02f, 0xc9a24a); }
                    else Kiraathane.Glass(k, P(x, y + .015f, 3.43f), false);
                }
            }
            for (int i = 0; i < 5; i++) // askıda cezveler
            {
                float x = 15.3f + i * .32f;
                Disc(k, P(x, 1.27f, 3.46f), .09f + i * .008f, .09f, 0xb87333);
                Line(k, P(x, 1.3f, 3.46f), P(x + .03f, 1.46f, 3.47f), .014f, 0xb98d45);
            }
            // Tezgâh üstü: semaver, tepsiler, şekerlik, zil.
            Samovar(k, P(14.62f, 1.03f, 3.05f));
            Disc(k, P(14.6f, 1.04f, 2.3f), .42f, .014f, 0xc9ccd0);
            for (int i = 0; i < 6; i++) Kiraathane.Glass(k, P(14.6f, 1.05f, 2.3f) + Quaternion.Euler(0, i * 60, 0) * P(0, 0, .13f), i % 2 == 0);
            Disc(k, P(14.6f, 1.08f, 1.5f), .14f, .1f, 0xb87333);
            Ball(k, P(14.6f, 1.14f, 1.5f), P(.13f, .05f, .13f), 0xf6f3ea);
            Ball(k, P(14.55f, 1.06f, 1.15f), P(.1f, .07f, .1f), 0xc9a24a);
            Block(k, P(14.62f, 1.2f, .55f), P(.3f, .34f, .36f), Finish(0x6b2a26, .5f), 0x6b2a26); // yazar kasa
            Block(k, P(14.5f, 1.36f, .55f), P(.06f, .12f, .3f), Gold, 0xc9a24a);
            Lamp(live, P(15.0f, 2.35f, 1.8f), 1.9f, new Color(1, .84f, .6f), 4.2f);
            Pendant(live, P(16.1f, High, 1.8f), .55f, 0xa8623a);
        }

        static Mesh kettle, kettleTop, urn;
        static void Kettle(Transform p, Vector3 at, bool copper)
        {
            kettle = kettle ? kettle : Turned(new Vector2(0, 178), new Vector2(66, 176), new Vector2(92, 160), new Vector2(120, 110), new Vector2(128, 60), new Vector2(118, 10), new Vector2(100, 0), new Vector2(0, 0));
            kettleTop = kettleTop ? kettleTop : Turned(new Vector2(0, 168), new Vector2(12, 166), new Vector2(14, 150), new Vector2(50, 142), new Vector2(78, 110), new Vector2(88, 60), new Vector2(74, 6), new Vector2(0, 0));
            var g = Group(p, "Çaydanlık", at, 90);
            var m = copper ? Finish(0xb56a38, .68f, .4f) : Finish(0xc4c9cc, .7f, .4f);
            Put(g, "Alt", kettle, m);
            Put(g, "Demlik", kettleTop, copper ? Finish(0xf0ece2, .8f) : m, P(0, .176f, 0));
            foreach (var (y, s, w) in new[] { (.07f, 1f, .017f), (.24f, .72f, .012f) })
                Put(g, "Emzik", Tube(PlaceKit.Smooth(4, P(0, y - .02f, .1f * s), P(0, y + .03f, .19f * s), P(0, y + .11f, .23f * s)), w, 7), m);
            Put(g, "Kulp", Tube(PlaceKit.Smooth(4, P(0, .15f, -.1f), P(0, .14f, -.19f), P(0, .05f, -.18f), P(0, .03f, -.12f)), .01f, 6), Dark);
            Put(g, "Kulp", Tube(PlaceKit.Smooth(4, P(0, .31f, -.06f), P(0, .3f, -.13f), P(0, .22f, -.13f), P(0, .2f, -.08f)), .008f, 6), Dark);
        }

        static void Samovar(Transform p, Vector3 at)
        {
            urn = urn ? urn : Turned(new Vector2(0, 520), new Vector2(60, 515), new Vector2(62, 470), new Vector2(46, 455), new Vector2(110, 430), new Vector2(118, 400), new Vector2(92, 380), new Vector2(128, 330), new Vector2(140, 250), new Vector2(120, 160), new Vector2(60, 110), new Vector2(52, 70), new Vector2(110, 40), new Vector2(116, 0), new Vector2(0, 0));
            var g = Group(p, "Semaver", at, -90);
            Put(g, "Gövde", urn, Finish(0xc9983e, .75f, .45f));
            foreach (int s in new[] { -1, 1 }) Put(g, "Kulp", Tube(PlaceKit.Smooth(4, P(s * .13f, .32f, 0), P(s * .2f, .33f, 0), P(s * .2f, .24f, 0), P(s * .13f, .22f, 0)), .011f, 6), Dark);
            Line(g, P(0, .15f, .1f), P(0, .15f, .2f), .024f, 0xb98d45);
            Box(g, P(0, .19f, .17f), P(.05f, .012f, .012f), 0xb98d45);
            Put(g, "Demlik", kettleTop, Finish(0xf0ece2, .8f), P(0, .52f, 0)).localScale = Vector3.one * .8f;
        }
    }
}
