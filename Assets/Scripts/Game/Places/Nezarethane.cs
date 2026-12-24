using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Karakolun nezarethanesi: parmaklıklı koğuş, önünde nöbetçi koridoru. Baskında yakalanan geceyi burada geçirir.
    // Koğuş x 0–6,4 ve z 0–5,6 arasında; koridor z -2,7–0'da, x 0–9,2 boyuncadır.
    internal sealed class Nezarethane : MonoBehaviour
    {
        internal static readonly Vector3 Offset = new(2000, 0, 0); // ev kökünün yerelinde
        const float W = 6.4f, D = 5.6f, H = 2.95f, Hall = -2.7f, End = 9.2f;
        static readonly Vector2 Table = new(3.2f, 2.7f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static CareerState S => CareerMode.State;

        CareerRunner runner;
        Light bulb, tube;
        float flick, power;
        Material sky;
        readonly int[] said = new int[3];

        internal static CareerScene Build(Transform home, CareerRunner runner)
        {
            StreetKit.Materials();
            var root = Root(home, "Nezarethane", Offset);
            var me = root.gameObject.AddComponent<Nezarethane>();
            me.runner = runner;
            var d = new HouseLayout();
            Transform statik = Root(root, "Statik"), live = Root(root, "Canlı"), lamps = Root(root, "Gece ışıkları");
            var r = new System.Random(1980);
            Shell(statik);
            Bars(statik);
            me.Window(statik, live);
            Corner(statik);
            Bunk(statik, d, P(W - .50f, 0, 4.45f), true, 0x5a6b4a);
            Bunk(statik, d, P(.52f, 0, 1.42f), false, 0x6b4a42);
            Marks(statik, r);
            Clutter(statik, r);
            Corridor(statik, live);
            me.Lights(live);
            Reflect(live, P(W / 2, 1.5f, 1.6f), P(W + .4f, H + .4f, 9), new(.30f, .31f, .27f), new(.36f, .36f, .33f), new(.12f, .12f, .11f), new(1, .84f, .58f));
            var table = OkeyTable(live, r);
            me.People(live, table);
            me.Gate(live);
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(statik);
            StaticBatchingUtility.Combine(statik.gameObject);
            runner.Add(new CareerTable
            {
                Game = RoomRules.Okey, Bout = Bout.Cell, Spot = table, At = Offset + P(Table.x, 0, Table.y), Yaw = 0,
                Prompt = () => $"{CellMates.All[0].Name} ile okey oyna",
                Clear = seated => { table.gameObject.SetActive(!seated); foreach (var g in me.standing) g.gameObject.SetActive(!seated); }
            });
            return new CareerScene
            {
                Root = root, Layout = d, Arrive = Offset + P(3.2f, 0, .75f), ArriveYaw = 0,
                Sky = new SkyPlan { Lamps = lamps, Zone = _ => SkyZone.Sealed, Buried = new Color(.115f, .118f, .108f), Follow = me.Dawn }
            };
        }

        // ---------- Duvarlar ----------

        static readonly int Paint1 = 0x56705f, Paint2 = 0xb9b39f;

        static void Shell(Transform p)
        {
            Material low = StreetKit.Plaster(Paint1), high = StreetKit.Plaster(Paint2), stripe = Finish(0x2f4238, .3f), floor = Concrete;
            Floor(p, 0, W, 0, D, 0, .12f, floor, 2.6f, "Koğuş zemini");
            Floor(p, 0, End, Hall, 0, 0, .12f, floor, 2.6f, "Koridor zemini");
            Floor(p, -.2f, End + .2f, Hall - .2f, D + .2f, H + .12f, .12f, StreetKit.Plaster(0xa7a292), 2.4f, "Tavan");
            void Two(bool alongX, float at, float from, float to, float face, params (float a, float b, float lo, float hi)[] holes)
            {
                Wall(p, alongX, at, from, to, 0, 1.30f, .2f, low, 2.2f, "Duvar", holes);
                Wall(p, alongX, at, from, to, 1.30f, H, .2f, high, 2.2f, "Duvar", holes);
                // Yağlı boyanın bittiği yerdeki koyu şerit ve süpürgelik.
                foreach (var (y, h) in new[] { (1.30f, .035f), (.05f, .10f) })
                    Block(p, alongX ? P((from + to) / 2, y, at + face * .104f) : P(at + face * .104f, y, (from + to) / 2), alongX ? P(to - from, h, .012f) : P(.012f, h, to - from), stripe, 0x2f4238);
            }
            Two(true, D + .1f, 0, W, -1, (2.55f, 3.85f, 1.92f, 2.52f));
            Two(false, -.1f, 0, D, 1);
            Two(false, -.1f, Hall, 0, 1);
            Two(false, W + .1f, 0, D, -1);
            Two(true, Hall - .1f, 0, End, 1);
            Two(false, End + .1f, Hall, 0, -1);
            Two(true, .1f, W + .2f, End, -1);
        }

        static Material concrete;
        // Beton zemin: silinmekten parlamış yerleri, çatlakları ve kenarlarda koyulaşan kiri var.
        static Material Concrete => concrete ? concrete : concrete = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float a = Mathf.PerlinNoise(x * .012f, y * .012f), b = Mathf.PerlinNoise(x * .09f + 30, y * .09f), c = Mathf.PerlinNoise(x * .6f, y * .6f);
            float g = .30f + .13f * a + .07f * b + .05f * c;
            float crack = Mathf.Abs(Mathf.PerlinNoise(x * .018f + 70, y * .018f + 11) - .5f);
            if (crack < .004f && a > .4f) g *= .55f;
            if ((x % 256) < 2 || (y % 256) < 2) g *= .62f;
            return new Color(g * 1.02f, g, g * .93f);
        }), .34f);

        // ---------- Parmaklık ----------

        const float DoorFrom = 1.55f, DoorTo = 2.55f;

        static void Bars(Transform p)
        {
            var g = Root(p, "Parmaklık");
            var iron = Finish(0x3c4246, .5f, .45f);
            void Post(float x, float z = 0, float thick = .024f) => Put(g, "Çubuk", Tube(new[] { P(x, .04f, z), P(x, H, z) }, thick / 2, 8), iron);
            void Rail(float a, float b, float y, float high, float z = 0) => Block(g, P((a + b) / 2, y, z), P(b - a, high, .045f), iron, 0x3c4246);
            for (float x = .10f; x < W; x += .125f) if (x < DoorFrom - .03f || x > DoorTo + .03f) Post(x);
            foreach (var (a, b) in new[] { (0f, DoorFrom), (DoorTo, W) }) foreach (float y in new[] { .06f, 1.02f, 2.10f }) Rail(a, b, y, .05f);
            Rail(0, W, H - .04f, .08f);
            Rail(DoorFrom, DoorTo, 2.10f, .06f);
            // Kapı: kendi çerçevesi, kilit kutusu, menteşeleri ve yemek boşluğu.
            foreach (float x in new[] { DoorFrom + .02f, DoorTo - .02f }) Block(g, P(x, 1.05f, -.03f), P(.05f, 2.06f, .05f), iron, 0x3c4246);
            foreach (float y in new[] { .07f, .98f, 1.16f, 2.05f }) Rail(DoorFrom, DoorTo, y, .05f, -.03f);
            for (int i = 1; i < 7; i++)
            {
                float x = Mathf.Lerp(DoorFrom, DoorTo, i / 7f);
                Put(g, "Çubuk", Tube(new[] { P(x, .06f, -.03f), P(x, i is > 2 and < 6 ? .98f : 2.05f, -.03f) }, .012f, 8), iron);
                if (i is > 2 and < 6) Put(g, "Çubuk", Tube(new[] { P(x, 1.16f, -.03f), P(x, 2.05f, -.03f) }, .012f, 8), iron);
            }
            foreach (float y in new[] { .35f, 1.80f }) Put(g, "Menteşe", Tube(new[] { P(DoorFrom - .02f, y, -.04f), P(DoorFrom - .02f, y + .14f, -.04f) }, .02f, 8), iron);
            Soft(g, P(DoorTo - .06f, 1.07f, -.04f), P(.15f, .24f, .09f), .01f, Finish(0x2a2e31, .55f, .5f), "Kilit");
            Disc(g, P(DoorTo - .06f, 1.05f, -.088f), .034f, .006f, 0xb98d45).localEulerAngles = P(90, 0, 0);
            Box(g, P(DoorTo - .06f, 1.045f, -.092f), P(.006f, .018f, .003f), 0x101010);
            StreetKit.Blocker(g, P(W / 2, H / 2, 0), P(W, H, .08f));
        }

        // ---------- Pencere ----------

        void Window(Transform p, Transform live)
        {
            var iron = Finish(0x2f3437, .45f, .4f);
            const float x0 = 2.55f, x1 = 3.85f, y0 = 1.92f, y1 = 2.52f;
            for (int i = 1; i < 9; i++) Put(p, "Demir", Tube(new[] { P(Mathf.Lerp(x0, x1, i / 9f), y0, D + .09f), P(Mathf.Lerp(x0, x1, i / 9f), y1, D + .09f) }, .011f, 8), iron);
            Block(p, P(3.2f, 2.22f, D + .09f), P(x1 - x0, .03f, .03f), iron, 0x2f3437);
            Block(p, P(3.2f, y0 - .015f, D + .06f), P(x1 - x0 + .14f, .035f, .30f), StreetKit.Plaster(0x9c9684), 0x9c9684);
            // Gece göğü, ay ve karşı damlar: camın dışında küçük bir dekor.
            var back = Box(live, P(3.2f, 2.5f, D + 3.2f), P(9, 4.4f, .02f), 0x1a2747, true);
            back.name = "Gök";
            sky = back.GetComponent<Renderer>().material;
            var moon = Disc(live, P(4.02f, 3.05f, D + 3.12f), .44f, .01f, 0xf6efd2, true);
            moon.localEulerAngles = P(90, 0, 0);
            foreach (var (x, y, s) in new[] { (2.4f, 3.15f, .03f), (3.1f, 2.86f, .02f), (2.9f, 3.35f, .022f), (4.7f, 3.3f, .026f), (5.1f, 2.7f, .02f), (1.8f, 2.8f, .02f), (3.6f, 3.42f, .018f) })
                Ball(live, P(x, y, D + 3.1f), Vector3.one * s, 0xdfe6ff, true);
            foreach (var (x, w, h) in new[] { (1.2f, 2.2f, 2.35f), (3.0f, 1.3f, 2.10f), (4.4f, 1.6f, 2.42f), (6.0f, 2.2f, 2.2f) }) Box(live, P(x, h / 2, D + 2.7f), P(w, h, .1f), 0x0d1220, true);
            Box(live, P(4.72f, 2.12f, D + 2.62f), P(.16f, .20f, .02f), 0xf2b45a, true);
            Block(live, P(3.4f, 2.36f, D + 2.62f), P(.03f, .5f, .03f), null, 0x0d1220);
        }

        // Sabaha karşı gök açılır.
        void Dawn(Color _, Color tint, float day)
        {
            if (!sky) return;
            float hour = S.Data.minute / 60f, k = Mathf.InverseLerp(29.5f, 32, hour);
            var c = Color.Lerp(new Color(.075f, .11f, .22f), new Color(.86f, .55f, .36f), k * k);
            sky.SetColor("_BaseColor", c);
            if (sky.HasProperty("_EmissionColor")) sky.SetColor("_EmissionColor", c);
        }

        // ---------- Köşe: tuvalet ve lavabo ----------

        static void Corner(Transform p)
        {
            var g = Root(p, "Köşe");
            var tile = WcTile;
            StreetKit.Piece(g, P(0, 0, 4.15f), P(1.35f, 1.35f, 4.25f), tile, .8f, true, "Bölme");
            StreetKit.Piece(g, P(0, 1.35f, 4.13f), P(1.37f, 1.39f, 4.27f), Marble, 1, false, "Bölme üstü");
            StreetKit.Piece(g, P(0, 0, D - .012f), P(1.35f, 1.55f, D), tile, .8f, false, "Fayans");
            StreetKit.Piece(g, P(0, 0, 4.25f), P(.012f, 1.55f, D), tile, .8f, false, "Fayans");
            StreetKit.Piece(g, P(0, 0, 4.25f), P(1.35f, .02f, D), tile, .5f, false, "Hela zemini");
            var white = Finish(0xe4e2d8, .7f);
            Soft(g, P(.55f, .035f, 5.05f), P(.52f, .05f, .74f), .02f, white, "Taş");
            Box(g, P(.55f, .063f, 5.02f), P(.16f, .004f, .30f), 0x24262a);
            Put(g, "Sifon borusu", Tube(Smooth(4, P(.10f, .10f, 5.42f), P(.10f, 1.5f, 5.42f), P(.18f, 1.9f, 5.46f)), .018f, 8), Finish(0x9aa0a2, .5f, .4f));
            Soft(g, P(.24f, 2.02f, 5.44f), P(.38f, .26f, .20f), .03f, white, "Rezervuar");
            Put(g, "Zincir", Tube(new[] { P(.38f, 1.92f, 5.38f), P(.38f, 1.35f, 5.38f) }, .004f, 5), Brass);
            Ball(g, P(.38f, 1.32f, 5.38f), Vector3.one * .045f, 0x7a4a2a);
            // Koğuş tarafında lavabo ve buğulu ayna parçası.
            Soft(g, P(.34f, .82f, 3.93f), P(.48f, .14f, .36f), .04f, white, "Lavabo");
            Soft(g, P(.34f, .885f, 3.93f), P(.38f, .03f, .26f), .03f, Finish(0xc8c8c0, .8f), "Çanak");
            Put(g, "Sifon", Tube(Smooth(4, P(.34f, .76f, 3.93f), P(.34f, .52f, 3.93f), P(.34f, .46f, 4.05f), P(.34f, .52f, 4.13f)), .02f, 8), Finish(0x9aa0a2, .5f, .4f));
            Put(g, "Musluk", Tube(Smooth(5, P(.34f, 1.10f, 4.13f), P(.34f, 1.12f, 4.02f), P(.34f, 1.04f, 3.96f)), .012f, 8), Finish(0xa8aeb0, .7f, .5f));
            Block(g, P(.34f, 1.24f, 4.143f), P(.26f, .16f, .008f), Finish(0x9fb0b4, .92f, .5f), 0x9fb0b4).localEulerAngles = P(0, 0, 4);
            StreetKit.Blocker(g, P(.34f, .5f, 3.95f), P(.5f, 1, .4f));
        }

        // ---------- Ranza ----------

        // Demir ranza: ince şilte, battaniye, yastık. Alt katı boş olana oyuncu uzanabilir.
        static void Bunk(Transform p, HouseLayout d, Vector3 at, bool free, int blanket)
        {
            var g = Group(p, free ? "Boş ranza" : "Ranza", at);
            const float Long = 1.96f, Wide = .84f;
            var iron = Finish(0x46504c, .42f, .3f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                Put(g, "Direk", Tube(new[] { P(x * Wide / 2, 0, z * Long / 2), P(x * Wide / 2, 1.86f, z * Long / 2) }, .022f, 8), iron);
            foreach (float y in new[] { .38f, 1.40f })
            {
                foreach (int x in new[] { -1, 1 }) Block(g, P(x * Wide / 2, y, 0), P(.03f, .06f, Long), iron, 0x46504c);
                foreach (int z in new[] { -1, 1 }) foreach (float up in new[] { 0, .34f }) Block(g, P(0, y + up, z * Long / 2), P(Wide, .035f, .03f), iron, 0x46504c);
                Soft(g, P(0, y + .075f, 0), P(Wide - .05f, .11f, Long - .05f), .04f, StreetKit.Plaster(0x8f8a78), "Şilte");
                // Battaniye alt katta açık, üstte dürülü; yastık başucunda.
                bool open = y < 1;
                Soft(g, open ? P(0, y + .142f, -.24f) : P(0, y + .19f, -.72f), open ? P(Wide - .01f, .035f, 1.36f) : P(.52f, .13f, .34f), open ? .015f : .05f, StreetKit.Plaster(blanket), "Battaniye");
                if (open) for (int i = 0; i < 2; i++) Soft(g, P(0, y + .158f, -.80f + i * .10f), P(Wide - .02f, .008f, .04f), .003f, StreetKit.Plaster(0xb8ae94), "Şerit");
                Soft(g, P(.02f, y + .175f, .74f), P(.50f, .11f, .30f), .045f, StreetKit.Plaster(0xc9c4b2), "Yastık").localEulerAngles = P(-6, open ? 5 : -4, 0);
            }
            // Üst kata çıkan iki basamak.
            foreach (float y in new[] { .72f, 1.06f }) Block(g, P(0, y, -Long / 2), P(Wide, .03f, .035f), iron, 0x46504c);
            StreetKit.Blocker(g, P(0, 1.42f, 0), P(Wide, .3f, Long));
            var pad = Root(g, "Yatak", P(0, .30f, 0));
            pad.gameObject.AddComponent<BoxCollider>().size = P(Wide, .60f, Long);
            if (free) d.Beds.Add(HouseFurniture.SpotAt(pad, g.TransformPoint(0, .86f, .66f), g.TransformPoint(-.5f, 1.28f, -.6f), "Ranzaya uzan"));
            // Altta eşya.
            foreach (int k in new[] { -1, 1 }) Soft(g, P(-.18f + k * .06f, .035f, free ? -.7f : .62f), P(.09f, .07f, .24f), .03f, Finish(free ? 0x3a2a20 : 0x22252c, .4f), "Ayakkabı").localEulerAngles = P(0, k * 7, 0);
        }

        // ---------- Duvardaki izler ----------

        static void Marks(Transform p, System.Random r)
        {
            var g = Root(p, "Yazılar");
            const int Scratch = 0xd8d3c0, Coal = 0x23241f;
            // Beşer beşer çizilmiş günler.
            void Tally(Vector3 at, bool east, int days, int color)
            {
                for (int i = 0; i < days; i++)
                {
                    int set = i / 5, n = i % 5;
                    float along = set % 7 * .17f + (n < 4 ? n * .028f : .042f), up = -(set / 7) * .15f;
                    var t = Box(g, at + (east ? P(0, up, along) : P(along, up, 0)), east ? P(.004f, n < 4 ? .095f : .15f, .007f) : P(n < 4 ? .007f : .007f, n < 4 ? .095f : .15f, .004f), color);
                    float lean = n < 4 ? (float)r.NextDouble() * 6 - 3 : 58;
                    t.localEulerAngles = east ? P(lean, 0, 0) : P(0, 0, lean);
                }
            }
            Tally(P(4.35f, 1.72f, D - .004f), false, 58, Coal);
            Tally(P(.004f, 1.78f, 2.75f), true, 34, Coal);
            void Write(string text, Vector3 at, float yaw, float high, int rgb, float lean = 0)
            {
                var c = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 210);
                var t = StreetKit.Sign(g, text, at, high, c, yaw);
                t.fontStyle = FontStyle.Italic;
                t.transform.localEulerAngles = P(0, yaw, lean);
            }
            Write("Taş beklenir,\ngün beklenir", P(1.95f, 1.75f, D - .006f), 0, .085f, Coal, 2);
            Write("Anne merak etme,\nmasada okey vardı", P(5.35f, 2.35f, D - .006f), 0, .06f, Coal, -3);
            Write("DİLAVER AĞA'NIN KÖŞESİ", P(.006f, 2.32f, 1.42f), -90, .075f, 0x6a1c18, 1);
            Write("Ay da içeride", P(W - .006f, 1.62f, 2.45f), 90, .08f, Coal, 3);
            Write("Bu ranza gıcırdar", P(W - .006f, .98f, 3.1f), 90, .05f, Scratch, -2);
            // Oklu kalp.
            var heart = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float a = i / 28f * 2 * Mathf.PI, s = Mathf.Sin(a);
                heart.Add(P(0, (13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a)) * .0062f, 16 * s * s * s * .0062f));
            }
            var love = Put(g, "Kalp", Tube(heart, .003f, 4), Finish(0x7a2a24, .1f), P(W - .004f, 1.95f, 1.35f));
            Box(g, P(W - .004f, 1.95f, 1.35f), P(.003f, .005f, .34f), 0x7a2a24).localEulerAngles = P(24, 0, 0);
            // Duvara asılı takvim: üstü çizili günler.
            var cal = Group(g, "Takvim", P(W - .008f, 1.72f, .62f), 90);
            Box(cal, P(0, 0, 0), P(.30f, .40f, .006f), 0xe8e2d0);
            Box(cal, P(0, .16f, -.004f), P(.30f, .08f, .003f), 0x9a2f28);
            for (int i = 0; i < 28; i++)
            {
                var c = P(-.114f + i % 7 * .038f, .09f - i / 7 * .06f, -.004f);
                Box(cal, c, P(.024f, .034f, .002f), 0xc4bca6);
                if (i < 17) Box(cal, c + P(0, 0, -.002f), P(.003f, .040f, .002f), 0xb02a22).localEulerAngles = P(0, 0, 40);
            }
        }

        // ---------- Ufak tefek ----------

        static void Clutter(Transform p, System.Random r)
        {
            // Pencerenin altında dökme radyatör.
            var rad = Root(p, "Radyatör", P(3.2f, 0, D - .10f));
            var iron = Finish(0xa9a593, .35f);
            for (int i = 0; i < 13; i++) Soft(rad, P(-.54f + i * .09f, .46f, 0), P(.07f, .62f, .13f), .028f, iron, "Dilim");
            foreach (float y in new[] { .20f, .72f }) Put(rad, "Boru", Tube(new[] { P(-.70f, y, 0), P(.70f, y, 0) }, .02f, 8), iron);
            Put(rad, "Kolon", Tube(new[] { P(.70f, 0, 0), P(.70f, H, 0) }, .018f, 8), iron);
            StreetKit.Blocker(rad, P(0, .45f, 0), P(1.3f, .9f, .2f));
            // Kurumaya asılmış çorap ve havlu.
            foreach (var (x, w, h, c) in new[] { (-.36f, .10f, .24f, 0x7a8a96), (-.22f, .10f, .24f, 0x7a8a96), (.22f, .40f, .34f, 0xb8a87a) })
                Soft(rad, P(x, .80f - h / 2, -.085f), P(w, h, .014f), .005f, StreetKit.Plaster(c), "Çamaşır");
            // Duvarda raf: teneke bardaklar, ekmek, kitap.
            var shelf = Group(p, "Raf", P(W - .13f, 1.30f, 1.55f), -90);
            Box(shelf, P(0, 0, 0), P(.92f, .025f, .22f), 0x6b4d30);
            foreach (int x in new[] { -1, 1 }) Box(shelf, P(x * .38f, -.07f, .03f), P(.02f, .12f, .14f), 0x4a3420);
            for (int i = 0; i < 3; i++) Vessel(shelf, "Bardak", Lathe(new Vector2(0, 0), new Vector2(34, 0), new Vector2(36, 85), new Vector2(33, 85), new Vector2(31, 6), new Vector2(0, 6)), Finish(0x9da3a4, .6f, .5f)).transform.localPosition = P(-.38f + i * .095f, .013f, (float)r.NextDouble() * .04f);
            Soft(shelf, P(.04f, .055f, 0), P(.24f, .085f, .11f), .04f, StreetKit.Plaster(0xb98246), "Ekmek");
            for (int i = 0; i < 3; i++) Box(shelf, P(.30f, .028f + i * .026f, 0), P(.19f, .024f, .14f), new[] { 0x6a2a2a, 0x2a4a5a, 0x7a6a3a }[i]).localEulerAngles = P(0, i * 9 - 8, 0);
            // Köşede kova ve paspas.
            var bucket = Vessel(p, "Kova", Lathe(new Vector2(0, 0), new Vector2(115, 0), new Vector2(150, 270), new Vector2(156, 280), new Vector2(146, 280), new Vector2(112, 12), new Vector2(0, 12)), Finish(0x8b2e26, .5f));
            bucket.transform.localPosition = P(1.66f, 0, 4.75f);
            Put(p, "Paspas sapı", Tube(new[] { P(1.62f, .08f, 4.72f), P(1.50f, 1.42f, 5.50f) }, .013f, 7), StreetKit.Plaster(0x9a7a4a));
            Soft(p, P(1.63f, .07f, 4.70f), P(.24f, .13f, .16f), .05f, StreetKit.Plaster(0x8a8a80), "Paspas");
            // Yerde izmarit ve kabuk.
            for (int i = 0; i < 16; i++)
            {
                float x = .4f + (float)r.NextDouble() * (W - .9f), z = .3f + (float)r.NextDouble() * (D - 1.0f);
                if (i % 3 == 0) Box(p, P(x, .006f, z), P(.008f, .008f, .028f), 0xd9c9a0).localEulerAngles = P(0, (float)r.NextDouble() * 180, 0);
                else Ball(p, P(x, .003f, z), P(.013f, .005f, .009f), 0x2c2620);
            }
        }

        // ---------- Koridor ----------

        static void Corridor(Transform p, Transform live)
        {
            var g = Root(p, "Koridor");
            // Nöbetçi masası: lamba, telefon, defter, mühür, çay.
            var desk = Group(g, "Nöbetçi masası", P(7.4f, 0, -1.55f), 90);
            var wood = Finish(0x5a3d26, .4f);
            Soft(desk, P(0, .76f, 0), P(1.30f, .045f, .68f), .012f, wood, "Tabla");
            foreach (int x in new[] { -1, 1 }) Soft(desk, P(x * .46f, .37f, 0), P(.34f, .74f, .60f), .012f, wood, "Çekmeceler");
            foreach (int x in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { Soft(desk, P(x * .46f, .16f + i * .22f, -.305f), P(.29f, .19f, .012f), .004f, Finish(0x6b4a30, .45f), "Çekmece"); Ball(desk, P(x * .46f, .16f + i * .22f, -.318f), Vector3.one * .02f, 0xb98d45); }
            Box(desk, P(-.08f, .79f, -.05f), P(.42f, .02f, .30f), 0x26412f).localEulerAngles = P(0, 6, 0);
            Box(desk, P(-.08f, .803f, -.05f), P(.38f, .008f, .27f), 0xece4cc).localEulerAngles = P(0, 6, 0);
            Put(desk, "Kalem", Tube(new[] { P(.02f, .815f, -.10f), P(.16f, .815f, -.02f) }, .005f, 6), Finish(0x1f4a8a, .5f));
            Soft(desk, P(.44f, .815f, .08f), P(.20f, .06f, .18f), .02f, Finish(0x1c1c1e, .6f), "Telefon");
            Put(desk, "Ahize", Tube(Smooth(4, P(.33f, .875f, .08f), P(.38f, .89f, .08f), P(.50f, .89f, .08f), P(.55f, .875f, .08f)), .016f, 8), Finish(0x1c1c1e, .6f));
            Vessel(desk, "Çay", Lathe(new Vector2(0, 0), new Vector2(20, 0), new Vector2(17, 30), new Vector2(26, 85), new Vector2(0, 85)), Finish(0x9c3a14, .85f)).transform.localPosition = P(.18f, .785f, .20f);
            var arm = Finish(0x1f5a3c, .55f);
            Disc(desk, P(-.50f, .79f, .16f), .15f, .02f, 0x1f5a3c);
            Put(desk, "Lamba kolu", Tube(Smooth(5, P(-.50f, .80f, .16f), P(-.52f, 1.08f, .16f), P(-.40f, 1.20f, .10f)), .009f, 7), arm);
            Put(desk, "Abajur", Turned(new Vector2(0, 90), new Vector2(26, 88), new Vector2(60, 40), new Vector2(92, 0)), arm, P(-.36f, 1.12f, .08f));
            Ball(desk, P(-.36f, 1.15f, .08f), Vector3.one * .055f, 0xffe2a8, true);
            StreetKit.Blocker(desk, P(0, .4f, 0), P(1.34f, .8f, .72f));
            Thonet(g, P(8.25f, 0, -1.55f), -90, 0x3a2416);
            // Duvarda anahtar panosu, saat, ilan tahtası ve levha.
            var keys = Group(g, "Anahtarlar", P(8.6f, 1.62f, Hall + .012f), 180);
            Soft(keys, P(0, 0, 0), P(.52f, .40f, .025f), .008f, wood, "Pano");
            for (int i = 0; i < 8; i++)
            {
                var at = P(-.18f + i % 4 * .12f, .10f - i / 4 * .18f, -.020f);
                Ball(keys, at, Vector3.one * .014f, 0xb98d45);
                if (i is 2 or 5) continue;
                Disc(keys, at + P(0, -.03f, -.004f), .036f, .004f, 0xc8a050).localEulerAngles = P(90, 0, 0);
                Box(keys, at + P(0, -.075f, -.004f), P(.007f, .06f, .004f), 0xc8a050);
            }
            var clock = Group(g, "Saat", P(5.9f, 2.28f, Hall + .02f), 180);
            Disc(clock, default, .34f, .035f, 0x2a2420).localEulerAngles = P(90, 0, 0);
            Disc(clock, P(0, 0, -.019f), .30f, .004f, 0xf0ead8).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; Box(clock, P(Mathf.Sin(a) * .125f, Mathf.Cos(a) * .125f, -.023f), P(.008f, i % 3 == 0 ? .028f : .015f, .002f), 0x1c1a18).localEulerAngles = P(0, 0, -i * 30); }
            // Akrep ve yelkovan canlıdır: saati gösterir.
            var hands = Group(live, "Saat kolları", P(5.9f, 2.28f, Hall + .045f), 180);
            var h = Root(hands, "Akrep"); Box(h, P(0, .035f, 0), P(.012f, .08f, .003f), 0x141210);
            var m = Root(hands, "Yelkovan"); Box(m, P(0, .05f, -.003f), P(.008f, .115f, .003f), 0x141210);
            hands.gameObject.AddComponent<CellClock>().Set(h, m);
            var board = Group(g, "İlan tahtası", P(3.0f, 1.62f, Hall + .012f), 180);
            Soft(board, P(0, 0, 0), P(1.25f, .80f, .025f), .008f, wood, "Çerçeve");
            Block(board, P(0, 0, -.012f), P(1.17f, .72f, .008f), StreetKit.Plaster(0xa8824e), 0xa8824e);
            foreach (var (x, y, w, hi, lean, rgb) in new[] { (-.36f, .08f, .30f, .40f, 2f, 0xece6d4), (.02f, .14f, .28f, .28f, -3f, 0xe2d79a), (.02f, -.20f, .34f, .20f, 2f, 0xdce4e2), (.40f, .04f, .26f, .36f, -2f, 0xece6d4) })
            {
                var leaf = Box(board, P(x, y, -.020f), P(w, hi, .003f), rgb);
                leaf.localEulerAngles = P(0, 0, lean);
                for (int i = 0; i < 4; i++) Box(board, P(x, y + hi * (.18f - i * .13f), -.023f), P(w * .74f, .008f, .002f), 0x6a6458).localEulerAngles = P(0, 0, lean);
                Ball(board, P(x, y + hi / 2 - .025f, -.026f), Vector3.one * .018f, 0xb02a22);
            }
            StreetKit.Sign(board, "ARANIYOR", P(-.36f, .235f, -.024f), .036f, new Color(.6f, .1f, .08f), 0);
            var plate = Group(g, "Levha", P(8.6f, 2.30f, Hall + .012f), 180);
            Soft(plate, P(0, 0, 0), P(.86f, .20f, .02f), .008f, Finish(0x14306a, .5f), "Levha");
            StreetKit.Sign(plate, "NEZARETHANE", P(0, 0, -.014f), .085f, Color.white, 0);
            // Dipteki demir kapı ve camı.
            var door = Group(g, "Karakol kapısı", P(End - .005f, 0, -1.45f), 90);
            Soft(door, P(0, 1.05f, 0), P(1.04f, 2.12f, .04f), .008f, Finish(0x35443c, .4f, .2f), "Kasa");
            Soft(door, P(0, 1.03f, -.02f), P(.90f, 2.00f, .04f), .010f, Finish(0x4f6a5c, .42f, .15f), "Kanat");
            Block(door, P(0, 1.60f, -.044f), P(.30f, .30f, .008f), Finish(0xe8c98a, .8f), 0xe8c98a);
            foreach (int k in new[] { -1, 0, 1 }) Box(door, P(k * .09f, 1.60f, -.052f), P(.014f, .30f, .006f), 0x2a2e31);
            Put(door, "Kol", Tube(Smooth(4, P(.36f, 1.02f, -.04f), P(.36f, 1.02f, -.09f), P(.24f, 1.02f, -.09f)), .011f, 7), Finish(0xa8aeb0, .7f, .5f));
            // Koğuşun karşısında uzun bank.
            for (int i = 0; i < 3; i++) Block(g, P(1.4f, .45f, Hall + .16f + i * .12f), P(1.9f, .035f, .10f), wood, 0x5a3d26);
            foreach (int x in new[] { -1, 1 }) Block(g, P(1.4f + x * .8f, .22f, Hall + .28f), P(.05f, .43f, .32f), Finish(0x3c4246, .5f, .45f), 0x3c4246);
        }

        // ---------- Işıklar ----------

        void Lights(Transform live)
        {
            // Masanın üstünde çıplak ampul.
            var cord = Root(live, "Ampul", P(Table.x, H, Table.y));
            Put(cord, "Kablo", Tube(new[] { P(0, 0, 0), P(.01f, -.62f, 0) }, .005f, 6), Finish(0x14110f, .4f));
            Disc(cord, P(.01f, -.65f, 0), .045f, .07f, 0x1c1814);
            Ball(cord, P(.01f, -.73f, 0), P(.075f, .10f, .075f), 0xffdf9c, true);
            bulb = Lamp(live, P(Table.x, H - .86f, Table.y), power = 3.4f, new Color(1, .83f, .58f), 9);
            bulb.shadows = LightShadows.Soft;
            // Koridorda yeşile çalan floresan.
            var box = Root(live, "Floresan", P(4.4f, H - .05f, -1.35f));
            Box(box, default, P(1.30f, .05f, .16f), 0xb8bab0);
            Box(box, P(0, -.035f, 0), P(1.20f, .03f, .05f), 0xeafff0, true);
            tube = Lamp(live, P(4.4f, H - .30f, -1.35f), 2.7f, new Color(.82f, 1, .90f), 9);
            // Duvarlardan dönen ışık: köşeler zifiri kalmasın, gölgesizdir.
            Lamp(live, P(1.4f, 1.9f, 4.2f), .95f, new Color(1, .88f, .70f), 5.5f);
            Lamp(live, P(4.6f, 1.9f, 3.6f), .95f, new Color(1, .90f, .74f), 5.5f);
            Lamp(live, P(7.4f, 1.15f, -1.95f), .75f, new Color(1, .78f, .45f), 2.6f);
            // Pencereden giren ay ışığı.
            var moon = Root(live, "Ay ışığı", P(3.35f, 2.75f, D + 1.1f)).gameObject.AddLight();
            moon.type = LightType.Spot;
            moon.transform.localRotation = Quaternion.LookRotation(P(-.25f, -1.35f, -2.3f));
            moon.color = new Color(.56f, .70f, 1);
            moon.range = 7;
            moon.spotAngle = 44;
            moon.innerSpotAngle = 30;
            moon.intensity = 9;
            moon.shadows = LightShadows.Soft; // parmaklığın gölgesi yere düşer
        }

        void Update()
        {
            if (!bulb) return;
            // Tesisat eski: ampul arada bir kararır, floresan titrer.
            if (Time.time > flick) flick = Time.time + (Random.value < .2f ? Random.Range(.05f, .3f) : Random.Range(2, 9));
            float dip = flick - Time.time < .12f ? .62f : 1;
            bulb.intensity = Mathf.MoveTowards(bulb.intensity, power * dip, Time.deltaTime * 14);
            tube.intensity = 2.6f + .18f * Mathf.PerlinNoise(Time.time * 9, 3);
        }

        // ---------- Masa ----------

        static Transform OkeyTable(Transform p, System.Random r)
        {
            var t = Group(p, "Koğuş masası", P(Table.x, 0, Table.y), 0);
            var iron = Finish(0x46504c, .42f, .3f);
            Soft(t, P(0, .745f, 0), P(.94f, .045f, .94f), .012f, StreetKit.Plaster(0x7a5a3a), "Tabla");
            Block(t, P(0, .770f, 0), P(.86f, .004f, .86f), StreetKit.Plaster(0x40604a), 0x40604a);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Put(t, "Ayak", Tube(new[] { P(x * .41f, .73f, z * .41f), P(x * .43f, 0, z * .43f) }, .017f, 8), iron);
            for (int i = 0; i < 4; i++)
            {
                // Oturanın kökü bu adla aranır (KiraathanePeople.Seat).
                var s = Group(t, "Sandalye", Quaternion.Euler(0, i * 90, 0) * P(0, 0, -.80f), i * 90);
                Disc(s, P(0, .445f, 0), .34f, .035f, 0x6b4a2c);
                for (int k = 0; k < 4; k++) { var a = Quaternion.Euler(0, 45 + k * 90, 0); Put(s, "Ayak", Tube(new[] { a * P(0, .43f, .12f), a * P(0, 0, .17f) }, .012f, 7), iron); }
            }
            Kiraathane.Props(t, RoomRules.GameNames[RoomRules.Okey], .92f, 4, .772f, r);
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.0f, .82f, 1.0f);
            hit.center = P(0, .41f, 0);
            return t;
        }

        // ---------- İnsanlar ----------

        readonly List<Bystander> standing = new();
        Bystander guard;

        void People(Transform live, Transform table)
        {
            // Ağa masada, sırtı duvara; öbür ikisi ayakta.
            var aga = CellMates.All[0];
            var seated = KiraathanePeople.Seat(table, 2, aga.Style, aga.Outfit, 90, 0, true);
            if (seated)
            {
                var hit = Root(seated.transform, "Konuş", P(0, 1.0f, 0)).gameObject;
                hit.AddComponent<BoxCollider>().size = P(.55f, .8f, .5f);
                Talkable(hit, 0, () => seated.transform.position + Vector3.up * 1.18f, null);
            }
            for (int i = 1; i < 3; i++)
            {
                var m = CellMates.All[i];
                int index = i;
                var who = Stand(live, m.Name, i == 1 ? P(4.75f, 0, .62f) : P(1.95f, 0, 5.05f), i == 1 ? -35 : 150, m.Style, m.Outfit, i == 1 ? 0 : 1);
                if (!who) continue;
                standing.Add(who);
                Talkable(who.gameObject, index, () => who.transform.position + Vector3.up * 1.55f, who);
            }
            guard = Stand(live, "Nöbetçi", P(5.35f, 0, -1.55f), -20, 3, 1, 1);
            if (guard && guard.Figure.Bone("Head") is { } head) OwnDen.PoliceCap(guard.transform, head);
        }

        void Talkable(GameObject at, int mate, System.Func<Vector3> face, Bystander who)
        {
            var m = CellMates.All[mate];
            var act = at.AddComponent<HouseInteractable>();
            act.Prompt = m.Name + " ile konuş";
            act.Use = () =>
            {
                if (runner.Busy) return;
                if (who) who.Speak(5);
                string line = mate == 0 && S.Cell.wins > 0 && said[0]++ % 2 == 0 ? "Söz sözdür. Cezanın yarısını yatırdım, dışarıda Dilaver Ağa der geçersin."
                    : mate == 1 && S.Cell.tip ? "Dediğimi unutma: siren çalınca merdivene değil, doğru kuzey kapısına. Ben otuz saniye kazanmıştım."
                    : m.Lines[said[mate]++ % m.Lines.Length];
                runner.Ui.Talk(m.Name, m.Role, new[] { line }, face, mate == 0
                    ? new[] { new TalkOption("Taşları diz ağa", () => runner.Ui.BoutPanel(Bout.Cell)), new TalkOption("Sonra ağa", null, "5A4430") }
                    : new[] { new TalkOption("Eyvallah", null) });
            };
        }

        // Kapıdaki nöbetçiye seslenmek: saat sorulur, kefalet ödenir.
        void Gate(Transform live)
        {
            var g = Root(live, "Nöbetçiye seslen", P((DoorFrom + DoorTo) / 2, 1.05f, .01f)).gameObject;
            g.AddComponent<BoxCollider>().size = P(DoorTo - DoorFrom, 2.0f, .14f);
            var act = g.AddComponent<HouseInteractable>();
            act.Prompt = "Nöbetçiye seslen";
            act.Use = () =>
            {
                if (runner.Busy) return;
                if (guard) guard.Speak(5);
                bool pay = S.CanBail(out _);
                runner.Ui.Talk("Nöbetçi", "Gece vardiyası", new[] { $"Saat {S.Clock}. Sekizde evrakın imzalanır, çıkarsın. Kefalet istersen {Interface.Cash(S.BailPrice)}, bu gece evinde uyursun." },
                    () => guard ? guard.transform.position + Vector3.up * 1.6f : transform.position,
                    new TalkOption("Kefaletimi öde", runner.Bail, null, Interface.Cash(S.BailPrice), !pay), new TalkOption("Sabahı beklerim", null, "5A4430"));
            };
        }
    }

    // Duvar saati: kollar oyunun saatini gösterir.
    internal sealed class CellClock : MonoBehaviour
    {
        Transform hour, minute;
        internal void Set(Transform h, Transform m) { hour = h; minute = m; }
        void Update()
        {
            if (CareerMode.State == null) return;
            float t = CareerMode.State.Data.minute;
            minute.localEulerAngles = new(0, 0, -(t % 60) * 6);
            hour.localEulerAngles = new(0, 0, -(t / 60 % 12) * 30);
        }
    }
}
