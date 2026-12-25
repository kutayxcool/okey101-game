using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Fener Burnu: denize uzanan burunda eski bir saray, önünde dans eden fıskiye, kordon, yat limanı ve fener kulesi.
    // Kendi kumarhanemiz (Palace) bu semtin çerçevesini kullanır: ön cephe z=0'da, +Z denize bakar, zemin y=0.
    internal static partial class Fener
    {
        // Caddesi RichCity'nin sahil yoludur.
        internal static readonly Vector3 Offset = new(Okey.Core.Career.RichCity.FenerX, Apartman.StreetY + .12f, Okey.Core.Career.RichCity.Coast - 33.4f);
        internal static Transform Root { get; private set; }
        internal static Transform Closed { get; private set; }     // satın alınana kadar duran mühürlü saray
        internal static Transform Lamps { get; private set; }
        internal const float Edge = 30, Curb = 30, Across = 36.8f, Quay = 42.4f, End = 58, Behind = -38; // Behind: bahçenin arka duvarı, sarayın sahne kanadının ardında
        internal static readonly Vector3 Pond = new(0, 0, 16.6f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static CareerScene Build(Transform home, CareerRunner runner)
        {
            StreetKit.Materials();
            var root = Root = Shapes.Root(home, "Fener Burnu", Offset);
            var statik = Shapes.Root(root, "Statik");
            var live = Shapes.Root(root, "Canlı");
            var lamps = Lamps = Shapes.Root(root, "Gece ışıkları");
            var r = new System.Random(1884);
            var life = root.gameObject.AddComponent<FenerLife>();

            Ground(statik);
            Gardens(statik, lamps, r);
            Show(statik, live, lamps, life);
            Kerbside(statik, lamps, r);
            Kordon(statik, lamps, r);
            var bay = Shapes.Root(root, "Koy", P(-9, 0, Quay - Bosphorus.Shore + .1f));
            Lighthouse(statik, live, lamps, life, r);
            Marina(statik, live, lamps, CityCoast.Sea, bay);
            Walls(statik);
            Shut(root, r);

            StreetBuilder.SetLayer(statik, StreetBuilder.Outside);
            StreetBuilder.SetLayer(Closed, StreetBuilder.Outside);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            StreetBuilder.SetLayer(bay, StreetBuilder.Outside);
            Weld(statik, 13);
            Weld(Closed, 0);
            life.Begin(live);

            var scene = new CareerScene
            {
                Root = root, Layout = new HouseLayout(), Arrive = Offset + P(-9.6f, 0, 27.6f), ArriveYaw = 161,
                Sky = new SkyPlan
                {
                    Lamps = lamps, Clear = 1.75f, Fair = 1, Room = new Color(1.85f, 1.70f, 1.60f), Buried = new Color(.30f, .28f, .34f),
                    Zone = p => Palace.Current && Palace.Current.In(Palace.Current.Local(p)) ? SkyZone.Inside : SkyZone.Outside
                }
            };
            foreach (var (euler, power) in new[] { (P(42, 205, 0), .50f), (P(38, 40, 0), .30f) })
            {
                var sun = Shapes.Root(root, "Güneş").gameObject.AddLight();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(euler);
                sun.intensity = power;
                sun.shadows = LightShadows.None;
                sun.Only(1 << StreetBuilder.Outside);
                scene.Sky.Suns.Add(sun);
            }
            return scene;
        }

        // ---------- Zemin ----------

        static Material slabs, waves, lawn;

        // Açık mermer levhalar: ince derz, damarlı.
        static Material Slabs => slabs ? slabs : slabs = Open(Lit(Tex(512, (x, y) =>
        {
            float u = x / 256f, v = y / 256f;
            float fx = u - Mathf.Floor(u), fy = v - Mathf.Floor(v);
            float rim = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
            float vein = Mathf.Abs(Mathf.PerlinNoise(x * .016f + 7 + (int)u * 3, y * .021f + (int)v * 5) - .5f);
            float tone = .80f + .05f * Mathf.PerlinNoise((int)u * 7.3f + 2, (int)v * 4.7f + 1) - .10f * Mathf.Exp(-vein * 38) + .03f * Mathf.PerlinNoise(x * .2f, y * .2f);
            float k = tone * (rim < .010f ? .58f : 1);
            return new Color(k, k * .965f, k * .91f);
        }), .42f));

        // Kordonun dalga mozaiği: beyaz ve gece mavisi küçük taşlar.
        static Material Waves => waves ? waves : waves = Open(Lit(Tex(1024, (x, y) =>
        {
            float u = x / 1024f, v = y / 1024f;
            float wave = Mathf.Repeat(v * 4 + .34f * Mathf.Sin(u * 4 * Mathf.PI), 1);
            bool dark = wave < .5f;
            // Küçük kesme taşların derzleri.
            const int N = 64;
            float a = u * N + ((int)(v * N) % 2) * .5f, b = v * N, fx = a - Mathf.Floor(a), fy = b - Mathf.Floor(b);
            float rim = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
            float k = (.88f + .16f * Mathf.PerlinNoise(Mathf.Floor(a) * 1.7f, Mathf.Floor(b) * 2.3f)) * (rim < .10f ? .66f : 1);
            return dark ? new Color(.15f * k, .20f * k, .36f * k) : new Color(.86f * k, .83f * k, .77f * k);
        }), .34f));

        static Material Lawn => lawn ? lawn : lawn = Lit(Tex(256, (x, y) =>
        {
            float k = .70f + .30f * Mathf.PerlinNoise(x * .09f, y * .09f) + .18f * Mathf.PerlinNoise(x * .43f, y * .43f) - .10f;
            return new Color(.20f * k, .40f * k, .16f * k);
        }), .05f);

        static void Field(Transform k, float x0, float x1, float z0, float z1, float top, Material m, float tile, string name, float step = 8.7f)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Piece(k, P(Mathf.Lerp(x0, x1, i / (float)nx), top - .3f, Mathf.Lerp(z0, z1, j / (float)nz)), P(Mathf.Lerp(x0, x1, (i + 1f) / nx), top, Mathf.Lerp(z0, z1, (j + 1f) / nz)), m, tile, true, name);
        }

        static void Ground(Transform k)
        {
            Field(k, -19.6f, 19.6f, 0, Curb, 0, Slabs, 3.2f, "Avlu");
            foreach (int s in new[] { -1, 1 }) Field(k, Mathf.Min(s * 19.6f, s * End), Mathf.Max(s * 19.6f, s * End), Behind, Curb - 3.4f, -.02f, Lawn, 3, "Çimen", 12);
            foreach (int s in new[] { -1, 1 }) Field(k, Mathf.Min(s * 19.6f, s * End), Mathf.Max(s * 19.6f, s * End), Curb - 3.4f, Curb, 0, Slabs, 3.2f, "Kaldırım");
            Field(k, -End, End, Curb, Across, -.12f, Asphalt, 5, "Cadde");
            Field(k, -End, End, Across, Quay, 0, Waves, 4.2f, "Kordon");
            for (float x = -End + 2; x < End; x += 5.4f) Piece(k, P(x, -.12f, (Curb + Across) / 2 - .07f), P(x + 2.6f, -.114f, (Curb + Across) / 2 + .07f), Finish(0xe4e0d4, .1f), 2, false, "Şerit");
            // Rıhtım duvarı ve mermer kenar taşı.
            for (float x = -End; x < End; x += 8) Piece(k, P(x, -3, Quay - .02f), P(x + 8, .02f, Quay + .42f), Finish(0x9a948a, .2f), 3, true, "Rıhtım");
            // Kırmızı halı: kaldırımdan kapıya, saçağın altından.
            Piece(k, P(-1.6f, 0, .06f), P(1.6f, .016f, 10.4f), Carpet, 1.6f, false, "Kırmızı halı");
            foreach (int s in new[] { -1, 1 }) Piece(k, P(s * 1.6f - .05f, 0, .06f), P(s * 1.6f + .05f, .022f, 10.4f), Gold, 1, false, "Halı kenarı");
            // Fıskiyeyi dönen araba yolu: koyu granit halka, kaldırıma bağlanan iki kol.
            var granite = Finish(0x3a3e48, .38f);
            Put(k, "Araba yolu", Disk(9.9f, 5.7f), granite, Pond + P(0, .006f, 0));
            foreach (float q in new[] { 5.7f, 9.9f }) Put(k, "Yol kenarı", Tube(RiskRich.Hoop(Pond + P(0, .012f, 0), q, 72), .05f, 6, true), Finish(0xd8d2c4, .4f));
            foreach (int s in new[] { -1, 1 }) Piece(k, P(s * 7.8f - 2.05f, -.1f, 18.2f), P(s * 7.8f + 2.05f, .005f, Curb), granite, 3, false, "Araba yolu");
            // Karanlıkta yolu gösteren zemin ışıkları.
            foreach (int s in new[] { -1, 1 }) for (float z = 10.8f; z < 29; z += 2.6f) Disc(k, P(s * 12.4f, .008f, z), .22f, .014f, 0xb98d45);
        }

        // Saray bahçesini şehirden ayıran taş duvar: sahil yolu açık, üç yanı kapalı.
        static void Walls(Transform k)
        {
            var stone = Finish(0xcfc6b4, .22f);
            var cap = Finish(0xe9e2d6, .35f);
            void Run(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 7.5f));
                var d = (b - a) / n;
                bool along = Mathf.Abs(d.x) > Mathf.Abs(d.z);
                for (int i = 0; i <= n; i++)
                {
                    var q = a + d * i;
                    Soft(k, q + P(0, 1.35f, 0), P(.62f, 2.7f, .62f), .03f, cap, "Duvar babası");
                    Ball(k, q + P(0, 2.86f, 0), Vector3.one * .42f, 0xe9e2d6);
                    if (i == n) break;
                    var c = q + d / 2;
                    float l = d.magnitude;
                    Piece(k, c - (along ? P(l / 2, .3f, .17f) : P(.17f, .3f, l / 2)), c + (along ? P(l / 2, 2.2f, .17f) : P(.17f, 2.2f, l / 2)), stone, 2.4f, true, "Bahçe duvarı");
                    Piece(k, c + (along ? P(-l / 2, 2.2f, -.24f) : P(-.24f, 2.2f, -l / 2)), c + (along ? P(l / 2, 2.34f, .24f) : P(.24f, 2.34f, l / 2)), cap, 1, false, "Harpuşta");
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Run(P(s * (End - .45f), 0, Behind + .4f), P(s * (End - .45f), 0, 25.9f));
                Run(P(s * (End - .45f), 0, 25.9f), P(s * 45.3f, 0, 25.9f));
            }
            Run(P(-End + .45f, 0, Behind + .4f), P(End - .45f, 0, Behind + .4f));
        }

        static Mesh Disk(float outer, float inner, int sides = 72)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                var d = Quaternion.Euler(0, i * 360f / sides, 0) * Vector3.forward;
                v.Add(d * inner); v.Add(d * outer);
                if (i == 0) continue;
                int c = i * 2;
                t.AddRange(new[] { c - 2, c - 1, c + 1, c - 2, c + 1, c });
            }
            var m = new Mesh { name = "Halka" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- Bahçeler ----------

        static void Gardens(Transform k, Transform lamps, System.Random r)
        {
            var hedge = Finish(0x2c5230, .08f);
            void Hedge(float x0, float x1, float z0, float z1, float h)
            {
                Piece(k, P(x0, 0, z0), P(x1, h, z1), hedge, 1.6f, true, "Çit");
                bool along = x1 - x0 > z1 - z0;
                float len = along ? x1 - x0 : z1 - z0;
                for (int i = 0; i < len * 7; i++)
                {
                    float t = (float)r.NextDouble(), side = r.Next(2) * 2 - 1;
                    var at = along ? P(Mathf.Lerp(x0, x1, t), h * (.25f + .75f * (float)r.NextDouble()), side > 0 ? z1 : z0) : P(side > 0 ? x1 : x0, h * (.25f + .75f * (float)r.NextDouble()), Mathf.Lerp(z0, z1, t));
                    if (i % 3 == 0) at = P(Mathf.Lerp(x0, x1, along ? t : (float)r.NextDouble()), h, Mathf.Lerp(z0, z1, along ? (float)r.NextDouble() : t));
                    Ball(k, at, P(.34f, .24f, .34f), i % 2 == 0 ? 0x2f5a34 : 0x3a6a3c);
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Hedge(Mathf.Min(s * 19.7f, s * 20.4f), Mathf.Max(s * 19.7f, s * 20.4f), 1.2f, 24.6f, .85f);
                Hedge(Mathf.Min(s * 32.6f, s * 33.6f), Mathf.Max(s * 32.6f, s * 33.6f), -8, 26, 2.6f);
                Hedge(Mathf.Min(s * 20.4f, s * 45), Mathf.Max(s * 20.4f, s * 45), 25.9f, 26.6f, .85f);
                for (int i = 0; i < 6; i++) Palm(k, P(s * 21.6f, 0, 3.4f + i * 4.2f), 6.4f + i % 3 * .5f, i * 37 + s * 11);
                foreach (var (x, z) in new[] { (27.4f, 4.4f), (26.2f, 13.6f), (28.6f, 21.4f), (38, 12), (41, 0), (37, 22) }) Meydan.Linden(k, P(s * x, 0, z), r);
                for (int i = 0; i < 5; i++) Cypress(k, P(s * (19.6f + i * 2.6f), 0, -3.2f - i % 2 * 1.4f), 6.6f + i % 2 * 1.2f, r);
                // Çiçek adaları.
                foreach (float z in new[] { 8.4f, 17.4f })
                {
                    var bed = P(s * 25.6f, 0, z);
                    Put(k, "Tarh", Disk(2.1f, 0, 40), Finish(0x3a2a1c, .05f), bed + P(0, .03f, 0));
                    Put(k, "Tarh kenarı", Tube(RiskRich.Hoop(bed + P(0, .06f, 0), 2.1f, 40), .09f, 6, true), Finish(0xd8d2c4, .3f));
                    for (int i = 0; i < 210; i++)
                    {
                        float a = i * 137.5f, d = 1.95f * Mathf.Sqrt(i / 210f), h = .26f + (1 - d / 2) * .30f;
                        var at = bed + Quaternion.Euler(0, a, 0) * P(0, h, d);
                        Ball(k, at - P(0, .08f, 0), P(.24f, .18f, .24f), i % 2 == 0 ? 0x3f6b34 : 0x527f40);
                        if (i % 2 == 0) Ball(k, at + P(0, .05f, 0), Vector3.one * .12f, d < .7f ? 0xf4ead6 : d < 1.35f ? 0x4a6ae0 : 0xd8506a);
                    }
                    Blocker(k, bed + P(0, .4f, 0), P(3.4f, .8f, 3.4f));
                }
                // Avlunun iki yanında üç küreli fenerler.
                foreach (float z in new[] { 11.2f, 19.4f, 27.0f }) Globe(k, lamps, P(s * 18.2f, 0, z));
            }
            foreach (float x in new[] { -34f, -17f, 17f, 34f }) Globe(k, lamps, P(x, 0, Quay - .9f));
            foreach (float x in new[] { -42f, -26f, 0f, 26f, 42f }) Globe(k, lamps, P(x, 0, Across + .7f), x == 0);
        }

        static Mesh post, ball;
        // Dökme demir direkte üç opal küre.
        static void Globe(Transform k, Transform lamps, Vector3 at, bool dim = false)
        {
            var g = Group(k, "Küre fener", at);
            var iron = Finish(0x1a2238, .55f, .25f);
            Put(g, "Direk", post = post ? post : Turned(new Vector2(0, 3700), new Vector2(38, 3700), new Vector2(34, 2700), new Vector2(62, 2640), new Vector2(34, 2580), new Vector2(46, 900), new Vector2(90, 820), new Vector2(70, 740), new Vector2(120, 300), new Vector2(170, 240), new Vector2(190, 60), new Vector2(210, 0), new Vector2(0, 0)), iron);
            Put(g, "Kol", Tube(Smooth(7, P(-.52f, 3.18f, 0), P(-.46f, 2.92f, 0), P(-.12f, 3.0f, 0), P(0, 3.2f, 0), P(.12f, 3.0f, 0), P(.46f, 2.92f, 0), P(.52f, 3.18f, 0)), .026f, 7), iron);
            foreach (var (x, y, d) in new[] { (-.52f, 3.40f, .40f), (.52f, 3.40f, .40f), (0f, 3.94f, .50f) })
            {
                Ball(g, P(x, y, 0), Vector3.one * d, 0xf4eee2);
                Disc(g, P(x, y - d * .48f, 0), d * .5f, .05f, Palace.Rose);
                Ball(lamps, at + P(x, y, 0), Vector3.one * (d + .012f), 0xffe8c0, true);
            }
            if (!dim) Lamp(lamps, at + P(0, 3.7f, 0), 11, new Color(1, .84f, .60f), 16);
            Blocker(g, P(0, 1, 0), P(.42f, 2, .42f));
        }

        /// <summary>Uzun gövdeli hurma palmiyesi.</summary>
        internal static void Palm(Transform k, Vector3 at, float h, float turn)
        {
            var g = Group(k, "Hurma", at, turn);
            var spine = Smooth(6, P(0, 0, 0), P(.10f, h * .4f, 0), P(.02f, h * .75f, .04f), P(0, h, 0));
            Put(g, "Gövde", Tube(spine, .19f, 9), Finish(0x7a6244, .12f));
            for (float y = .25f; y < h - .2f; y += .24f) Put(g, "Boğum", Tube(RiskRich.Hoop(P(.10f * Mathf.Sin(y / h * 3.1f), y, .02f), .20f, 10), .028f, 4, true), Finish(0x6a5238, .1f));
            Ball(g, P(0, h, 0), P(.62f, .7f, .62f), 0x6a5a34);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f, pitch = i < 9 ? -62 : i < 18 ? -34 : -6;
                DecorKit.Leaf(g, P(0, h + .12f, 0) + Quaternion.Euler(0, a, 0) * P(0, 0, .12f), a, pitch, i < 9 ? 1.8f : 2.35f, .40f, i % 3 == 0 ? 0x3c7a3a : 0x2f6a34, .85f);
            }
            for (int i = 0; i < 5; i++) for (int j = 0; j < 6; j++) Ball(g, P(0, h - .28f - j * .07f, 0) + Quaternion.Euler(0, i * 72, 0) * P(0, 0, .30f + j % 2 * .05f), Vector3.one * .085f, 0xc8862a);
            Blocker(g, P(0, 1.2f, 0), P(.5f, 2.4f, .5f));
        }

        static void Cypress(Transform k, Vector3 at, float h, System.Random r)
        {
            var g = Group(k, "Servi", at, r.Next(360));
            Disc(g, P(0, .3f, 0), .22f, .6f, 0x5a4632);
            var crowns = new List<(Vector3, float)>();
            for (int i = 0; i < 9; i++) { float t = i / 8f; crowns.Add((P(0, .7f + t * (h - 1.0f), 0), Mathf.Lerp(.62f, .16f, t * t) * (i == 0 ? .8f : 1))); }
            Meydan.Foliage(g, crowns, 46, .30f, r, new[] { 0x23452c, 0x1d3c28, 0x2c5034 });
            Blocker(g, P(0, 1.2f, 0), P(.8f, 2.4f, .8f));
        }

        // ---------- Dans eden fıskiye ----------

        static void Show(Transform k, Transform live, Transform lamps, FenerLife life)
        {
            var g = Group(k, "Fıskiye", Pond);
            var stone = Finish(0xe9e2d6, .5f);
            Put(g, "Havuz", Turned(new Vector2(4180, 120), new Vector2(4180, 430), new Vector2(4230, 500), new Vector2(4560, 500), new Vector2(4600, 440), new Vector2(4500, 380), new Vector2(4500, 120), new Vector2(4660, 60), new Vector2(4660, 0), new Vector2(4180, 0)), stone);
            Put(g, "Havuz içi", Turned(new Vector2(0, 100), new Vector2(4200, 100)), Finish(0x123a72, .6f));
            Put(g, "Su", Turned(new Vector2(0, 380), new Vector2(4190, 380)), Finish(0x1c5a96, .98f, .1f));
            Put(g, "Kenar", Tube(RiskRich.Hoop(P(0, .50f, 0), 4.40f, 80), .035f, 8, true), Palace.RoseGold);
            // Ortada denizatlarının taşıdığı istiridye.
            Put(g, "Ayak", Turned(new Vector2(0, 1500), new Vector2(170, 1490), new Vector2(150, 1100), new Vector2(330, 760), new Vector2(210, 560), new Vector2(520, 380), new Vector2(0, 380)), stone);
            for (int s = 0; s < 3; s++)
            {
                var q = Quaternion.Euler(0, s * 120, 0);
                var horse = Group(g, "Denizatı", q * P(0, .36f, .92f), s * 120);
                Put(horse, "Gövde", Tapered(Smooth(8, P(0, .05f, -.28f), P(0, -.02f, -.05f), P(0, .16f, .14f), P(0, .50f, .06f), P(0, .84f, .16f), P(0, 1.10f, .10f)), .06f, .15f), Palace.RoseGold);
                Put(horse, "Kuyruk", Tapered(Smooth(8, P(0, .05f, -.28f), P(0, .16f, -.44f), P(0, .32f, -.36f), P(0, .26f, -.24f)), .05f, .02f), Palace.RoseGold);
                Put(horse, "Baş", Tapered(Smooth(5, P(0, 1.08f, .08f), P(0, 1.22f, .18f), P(0, 1.10f, .42f)), .13f, .045f), Palace.RoseGold);
                for (int i = 0; i < 5; i++) Soft(horse, P(0, .58f + i * .14f, -.02f + .03f * i), P(.03f, .13f, .20f), .012f, Palace.RoseGold).localEulerAngles = P(-24 - i * 8, 0, 0);
            }
            for (int half = 0; half < 2; half++)
                for (int i = -4; i <= 4; i++)
                {
                    var q = Quaternion.Euler(0, half * 180, 0) * Quaternion.Euler(-24, 0, -i * 19);
                    Soft(g, P(0, 1.46f, 0) + q * P(0, .52f, 0), P(.20f, .98f, .07f), .03f, stone).localRotation = q;
                }
            Ball(g, P(0, 1.82f, 0), Vector3.one * .62f, 0xfff4ea);
            Ball(lamps, Pond + P(0, 1.82f, 0), Vector3.one * .64f, 0xfff0e0, true);
            // Fıskiyeler: her biri kendi boyunda oynar; FenerLife müzikle dans ettirir.
            var drop = Shapes.Paint(0xcfeaff, true);
            void Jet(Vector3 at, float r, float phase, Vector3 lean)
            {
                var j = Root(live, "Fıskiye kolu", Pond + at);
                var path = new List<Vector3>();
                for (int i = 0; i <= 10; i++) { float u = i / 10f; path.Add(lean * u + P(0, 4 * u * (1 - u) * .82f + .10f * u, 0)); }
                if (lean == Vector3.zero) { path.Clear(); path.Add(P(0, 0, 0)); path.Add(P(0, .6f, 0)); path.Add(P(0, 1, 0)); }
                Put(j, "Su", Tapered(path, r, r * .35f), drop);
                if (lean == Vector3.zero) for (int i = 0; i < 5; i++) { var q = Quaternion.Euler(0, i * 72, 0); Put(j, "Taç", Tapered(new List<Vector3> { P(0, .97f, 0), q * P(0, 1.03f, .10f), q * P(0, .98f, .22f), q * P(0, .86f, .32f) }, r * .6f, r * .2f), drop); }
                life.Jets.Add((j, phase, lean == Vector3.zero));
            }
            for (int i = 0; i < 18; i++) { var q = Quaternion.Euler(0, i * 20, 0); Jet(q * P(0, .39f, 3.75f), .024f, i * 20, q * P(0, 0, -2.0f)); }
            for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30 + 15, 0); Jet(q * P(0, .39f, 2.6f), .030f, 200 + i * 60, Vector3.zero); }
            for (int i = 0; i < 12; i++) Ball(lamps, Pond + Quaternion.Euler(0, i * 30 + 15, 0) * P(0, .40f, 2.6f), P(.26f, .06f, .26f), i % 3 == 0 ? 0xff7aa0 : i % 3 == 1 ? 0x7ab4ff : 0xffd890, true);
            life.Pool = Lamp(lamps, Pond + P(0, 1.3f, 0), 11, new Color(.45f, .70f, 1), 9);
            for (int i = 0; i < 12; i++) Blocker(g, Quaternion.Euler(0, i * 30, 0) * P(0, .5f, 4.1f), P(1.2f, 1, 1.2f));
            for (int i = 0; i < 4; i++) Blocker(g, Quaternion.Euler(0, i * 45, 0) * P(0, 1, 0), P(7.4f, 2, 2.6f));
        }

        // Ucuna doğru incelen boru.
        internal static Mesh Tapered(IReadOnlyList<Vector3> path, float from, float to, int sides = 8)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            var side = Vector3.right;
            for (int i = 0; i < path.Count; i++)
            {
                var dir = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                side = Vector3.Cross(dir, Vector3.Cross(side, dir)).normalized;
                if (side.sqrMagnitude < .1f) side = Vector3.Cross(dir, Vector3.up).normalized;
                var up = Vector3.Cross(dir, side);
                float r = Mathf.Lerp(from, to, i / (path.Count - 1f));
                for (int s = 0; s <= sides; s++) { float a = s * 2 * Mathf.PI / sides; v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r); }
                if (i == 0) continue;
                for (int s = 0; s < sides; s++)
                {
                    int a = (i - 1) * (sides + 1) + s, b = a + sides + 1;
                    t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
                }
            }
            foreach (int e in new[] { 0, path.Count - 1 })
            {
                int c = v.Count;
                v.Add(path[e]);
                for (int s = 0; s < sides; s++) { int a = e * (sides + 1) + s; t.AddRange(e == 0 ? new[] { c, a + 1, a } : new[] { c, a, a + 1 }); }
            }
            var m = new Mesh { name = "İncelen boru" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- Cadde ----------

        static void Kerbside(Transform k, Transform lamps, System.Random r)
        {
            BusStop.Build(k, lamps, P(-14.4f, 0, Curb - .95f), 0, "FENER BURNU", CareerMode.OpenBus);
            Automobile(k, P(24.4f, -.12f, Curb + 1.05f), 0, 0xf2b81c, CarStyle.Sedan, true);
            Automobile(k, P(30.2f, -.12f, Curb + 1.05f), 0, 0xf2b81c, CarStyle.Sedan, true);
            Automobile(k, P(-27, -.12f, Across - 1.05f), 180, 0x24404a, CarStyle.Sedan);
            Automobile(k, P(-33.4f, -.12f, Across - 1.05f), 180, 0xd8d4c8, CarStyle.Hatch);
            // Yol kenarında burnun adını taşıyan taş.
            var g = Group(k, "Semt taşı", P(17.0f, 0, Curb - 1.0f), 0);
            Soft(g, P(0, .62f, 0), P(3.4f, 1.24f, .5f), .08f, Finish(0xe9e2d6, .35f));
            Soft(g, P(0, .08f, 0), P(3.8f, .16f, .9f), .03f, Finish(0x2a3148, .7f));
            foreach (float yaw in new[] { 0f, 180f }) { Sign(g, "FENER BURNU", P(0, .78f, yaw == 0 ? -.256f : .256f), .34f, new Color(.13f, .19f, .38f), yaw); Sign(g, "1884", P(0, .42f, yaw == 0 ? -.256f : .256f), .20f, new Color(.62f, .42f, .30f), yaw); }
            Blocker(g, P(0, .7f, 0), P(3.8f, 1.4f, .9f));
        }

        // ---------- Kordon ----------

        static void Kordon(Transform k, Transform lamps, System.Random r)
        {
            // Denize bakan korkuluk: mermer babalar arasında zincir ve kabuk.
            var stone = Finish(0xe9e2d6, .35f);
            var iron = Finish(0x1a2238, .55f, .25f);
            for (float x = -56; x <= 56.1f; x += 4)
            {
                if (x is > 20 and < 26) continue;           // yat iskelesinin kapısı
                Soft(k, P(x, .56f, Quay - .1f), P(.36f, 1.12f, .36f), .03f, stone);
                Ball(k, P(x, 1.24f, Quay - .1f), Vector3.one * .28f, Palace.Rose).GetComponent<Renderer>().sharedMaterial = Palace.RoseGold;
                if (x > 53 || x is > 16 and < 20.5f || x == -52) continue; // -52: balık ekmek teknesinin önü açık
                foreach (float y in new[] { .98f, .60f, .24f }) Put(k, "Kordon borusu", Tube(new[] { P(x + .16f, y, Quay - .1f), P(x + 3.84f, y, Quay - .1f) }, y > .9f ? .034f : .020f, 7), iron);
                for (int i = 0; i < 3; i++) Put(k, "Kıvrım", Tube(Smooth(6, P(x + .7f + i * 1.3f - .4f, .26f, Quay - .1f), P(x + .7f + i * 1.3f - .1f, .58f, Quay - .1f), P(x + .7f + i * 1.3f + .1f, .30f, Quay - .1f), P(x + .7f + i * 1.3f + .4f, .58f, Quay - .1f)), .012f, 5), iron);
            }
            Blocker(k, P(-19, 1, Quay - .1f), P(78, 2.4f, .3f));
            Blocker(k, P(42, 1, Quay - .1f), P(32, 2.4f, .3f));
            Blocker(k, P(23, 1, Quay - .1f), P(6, 2.4f, .3f));
            // Denize dönük banklar.
            foreach (float x in new[] { -38f, -30f, -21.5f, -12.6f, -4.4f, 4.4f, 12.6f, 30f, 38f }) Meydan.Bench(k, P(x, 0, Quay - 2.6f), 0);
            // Dürbün: jetonla karşıyı gösterirdi, artık süs.
            foreach (float x in new[] { -8.4f, 8.4f })
            {
                var g = Group(k, "Dürbün", P(x, 0, Quay - .9f));
                Disc(g, P(0, .55f, 0), .12f, 1.1f, 0x2a3148);
                Disc(g, P(0, .03f, 0), .42f, .06f, 0x2a3148);
                foreach (int s in new[] { -1, 1 }) { var tube = Disc(g, P(s * .075f, 1.24f, .02f), .12f, .46f, 0x2a3148); tube.localEulerAngles = P(90, 0, 0); }
                Soft(g, P(0, 1.22f, -.06f), P(.30f, .18f, .26f), .05f, Palace.RoseGold);
                Blocker(g, P(0, .7f, 0), P(.4f, 1.4f, .5f));
            }
        }

        // ---------- Fener kulesi ----------

        internal static readonly Vector3 Tower = new(-35, 0, 57);
        static void Lighthouse(Transform k, Transform live, Transform lamps, FenerLife life, System.Random r)
        {
            // Rıhtımdan kuleye uzanan dalgakıran: üst üste yığılmış kayalar.
            var rocks = new[] { Finish(0x6a645c, .12f), Finish(0x7c766c, .12f), Finish(0x58534c, .16f) };
            for (int i = 0; i < 150; i++)
            {
                float t = i < 70 ? i / 70f : 1;
                var at = Vector3.Lerp(P(-31, 0, Quay + .6f), Tower, t);
                float reach = i < 70 ? 1.6f : 1.2f + 4.4f * Mathf.Sqrt((float)r.NextDouble());
                var off = Quaternion.Euler(0, r.Next(360), 0) * P(0, 0, i < 70 ? reach * (float)r.NextDouble() : reach);
                float size = .9f + (float)r.NextDouble() * 1.2f, y = -1.25f + (i < 70 ? .55f : Mathf.Lerp(1.05f, -.1f, (reach - 1.2f) / 4.4f)) * (.6f + .5f * (float)r.NextDouble());
                var rock = Soft(k, at + off + P(0, y, 0), P(size * 1.2f, size * .85f, size), size * .22f, rocks[i % 3], "Kaya");
                rock.localRotation = Quaternion.Euler(r.Next(-22, 22), r.Next(360), r.Next(-22, 22));
            }
            var g = Group(k, "Fener kulesi", Tower + P(0, -.1f, 0));
            var white = Finish(0xf2eee4, .35f);
            var blue = Finish(0x22386e, .4f);
            Put(g, "Kaide", Turned(new Vector2(0, 1500), new Vector2(2700, 1500), new Vector2(2850, 1380), new Vector2(3000, 0), new Vector2(0, 0)), Finish(0x9a948a, .2f));
            float R(float y) => Mathf.Lerp(1.95f, 1.25f, (y - 1.5f) / 13.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = 1.5f + i * 2.7f, b = a + 2.7f;
                Put(g, "Gövde", Turned(new Vector2(0, b * 1000), new Vector2(R(b) * 1000, b * 1000), new Vector2(R(a) * 1000, a * 1000), new Vector2(0, a * 1000)), i % 2 == 0 ? white : blue);
                if (i is 0 or 4) continue;
                foreach (float turn in new[] { 180f, 90f })
                {
                    var w = Group(g, "Pencere", Quaternion.Euler(0, turn + i * 24, 0) * P(0, a + 1.2f, R(a + 1.2f) - .02f), turn + i * 24);
                    Soft(w, P(0, 0, 0), P(.50f, .86f, .12f), .04f, Finish(0xd8d2c4, .3f));
                    Soft(w, P(0, 0, .03f), P(.34f, .68f, .10f), .03f, Finish(0x14203e, .95f));
                }
            }
            Put(g, "Balkon", Turned(new Vector2(0, 15350), new Vector2(2050, 15350), new Vector2(2100, 15280), new Vector2(2050, 15200), new Vector2(1350, 14800), new Vector2(0, 14800)), white);
            for (int i = 0; i < 20; i++) Put(g, "Balkon demiri", Tube(new[] { Quaternion.Euler(0, i * 18, 0) * P(0, 15.35f, 1.98f), Quaternion.Euler(0, i * 18, 0) * P(0, 16.35f, 1.98f) }, .025f, 5), blue);
            foreach (float y in new[] { 15.85f, 16.35f }) Put(g, "Balkon halkası", Tube(RiskRich.Hoop(P(0, y, 0), 1.98f, 40), .035f, 6, true), blue);
            Put(g, "Fener odası", Turned(new Vector2(0, 17600), new Vector2(1020, 17600), new Vector2(1020, 15350), new Vector2(0, 15350)), Finish(0x9ab8d0, .97f, .1f));
            for (int i = 0; i < 8; i++) Put(g, "Fener çubuğu", Tube(new[] { Quaternion.Euler(0, i * 45, 0) * P(0, 15.35f, 1.05f), Quaternion.Euler(0, i * 45, 0) * P(0, 17.6f, 1.05f) }, .045f, 6), blue);
            Put(g, "Külah", Turned(new Vector2(0, 19300), new Vector2(60, 19200), new Vector2(60, 18900), new Vector2(180, 18760), new Vector2(520, 18350), new Vector2(1250, 17700), new Vector2(1300, 17560), new Vector2(0, 17560)), Palace.RoseGold);
            Soft(g, P(0, 2.5f, -1.98f), P(1.0f, 1.9f, .25f), .05f, blue, "Kule kapısı");
            // Gece: dönen iki kollu ışık demeti.
            var turnRoot = Root(lamps, "Fener ışığı", Tower + P(0, 16.4f, 0));
            Ball(turnRoot, Vector3.zero, Vector3.one * 1.1f, 0xfff2c8, true);
            foreach (int s in new[] { -1, 1 })
            {
                var beam = Put(turnRoot, "Işık demeti", Cone(95, .5f, 6.5f, .30f), Beam, Vector3.zero);
                beam.localRotation = Quaternion.Euler(2.4f, s > 0 ? 0 : 180, 0);
            }
            life.Light = turnRoot;
        }

        static Material beamMaterial;
        internal static Material Beam => beamMaterial ? beamMaterial : beamMaterial = new Material(Resources.Load<Shader>("Shaders/Huzme")) { name = "Işık demeti", color = new Color(1, .93f, .74f, 1) };

        /// <summary>+Z boyunca açılan, ucuna doğru sönen ışık konisi.</summary>
        internal static Mesh Cone(float len, float r0, float r1, float alpha, int sides = 24)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            const int Rings = 6;
            for (int j = 0; j <= Rings; j++)
            {
                float u = j / (float)Rings, z = len * u * u, r = Mathf.Lerp(r0, r1, z / len);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * 2 * Mathf.PI / sides;
                    var d = P(Mathf.Cos(a), Mathf.Sin(a), 0);
                    v.Add(d * r + P(0, 0, z));
                    n.Add(d);
                    c.Add(new Color(1, 1, 1, alpha * Mathf.Pow(1 - z / len, 1.6f)));
                    if (j == 0 || i == 0) continue;
                    int b = j * (sides + 1) + i;
                    t.AddRange(new[] { b - sides - 2, b - 1, b, b - sides - 2, b, b - sides - 1 });
                }
            }
            var m = new Mesh { name = "Işık konisi" };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // ---------- Yat limanı ----------

        static void Marina(Transform k, Transform live, Transform lamps, Sea sea, Transform bay)
        {
            // İskele: kapısı kilitli, iki yanında bağlı yatlar.
            Piece(k, P(21.6f, -.22f, Quay), P(24.4f, -.06f, Quay + 24), Planks, 1.6f, false, "İskele");
            for (float z = Quay + 2; z < Quay + 24; z += 4.4f) foreach (float x in new[] { 21.7f, 24.3f })
            {
                Disc(k, P(x, -1.0f, z), .26f, 2.6f, 0x5a4632);
                Disc(k, P(x, .32f, z), .28f, .05f, 0xe9e2d6);
                Ball(lamps, P(x, .62f, z), Vector3.one * .16f, 0xffe0a8, true);
                Disc(k, P(x, .47f, z), .06f, .28f, 0x1a2238);
            }
            foreach (float x in new[] { 21.4f, 23, 24.6f }) Soft(k, P(x, 1.1f, Quay + .15f), P(.12f, 2.2f, .12f), .02f, Finish(0x1a2238, .55f, .25f));
            foreach (float x in new[] { 22.2f, 23.8f }) for (int i = -3; i <= 3; i++) Disc(k, P(x + i * .2f, 1.05f, Quay + .15f), .025f, 1.9f, 0x1a2238);
            Soft(k, P(23, 2.55f, Quay + .15f), P(3.0f, .5f, .10f), .03f, Finish(0x22386e, .6f));
            Sign(k, "YAT LİMANI", P(23, 2.55f, Quay + .085f), .30f, new Color(1, .90f, .74f));
            foreach (var (x, z, len, yaw, hull) in new[] { (17.6f, Quay + 7.5f, 11f, 90f, 0xf4f2ec), (28.8f, Quay + 6.2f, 9.5f, -90f, 0x16264e), (29.6f, Quay + 13.5f, 13f, -90f, 0xf4f2ec), (16.4f, Quay + 16.5f, 14f, 90f, 0xf4f2ec) })
                Yacht(bay, lamps, P(x, 0, z) - bay.localPosition, yaw, len, hull, sea);
        }

        // Motor yat: başı +Z. Denizle birlikte sallanır.
        static void Yacht(Transform bay, Transform lamps, Vector3 at, float yaw, float len, int hull, Sea sea)
        {
            var y = Root(bay, "Yat", at + P(0, Bosphorus.Level, 0));
            y.localRotation = Quaternion.Euler(0, yaw, 0);
            float w = len * .30f, d = len * .115f;
            Put(y, "Tekne", Hull(len, w, d), Finish(hull, .85f));
            Put(y, "Su hattı", Hull(len * .985f, w * .985f, d * .40f), Finish(0x8a1f28, .4f), P(0, -.02f, 0));
            var white = Finish(0xf6f4ee, .8f);
            var dark = Finish(0x10141e, .96f, .2f);
            // Güverte: tekne biçiminde ahşap.
            var deck = new List<Vector2>();
            for (int i = 0; i <= 16; i++) { float t = i / 16f; deck.Add(new(-Half(t) * w * .47f, len * (t - .5f))); }
            for (int i = 16; i >= 0; i--) { float t = i / 16f; deck.Add(new(Half(t) * w * .47f, len * (t - .5f))); }
            Put(y, "Güverte", Prism(Flip(deck), .05f, 1.4f), Planks, P(0, d * .97f, 0));
            float h = d + .02f;
            // Kabin katları.
            void Cabin(float z0, float z1, float wide, float y0, float high, bool glass)
            {
                Soft(y, P(0, y0 + high / 2, (z0 + z1) / 2), P(wide, high, z1 - z0), .16f, white, "Kabin");
                if (glass) { Soft(y, P(0, y0 + high * .60f, (z0 + z1) / 2 + .06f), P(wide + .03f, high * .42f, z1 - z0 - .3f), .12f, dark, "Kabin camı"); }
            }
            Cabin(-len * .22f, len * .22f, w * .72f, h, len * .085f, true);
            Cabin(-len * .16f, len * .10f, w * .60f, h + len * .085f, len * .075f, true);
            Soft(y, P(0, h + len * .19f, -len * .05f), P(w * .56f, .07f, len * .24f), .03f, white, "Tente");
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -len * .15f, len * .05f }) Put(y, "Direk", Tube(new[] { P(s * w * .25f, h + len * .15f, z), P(s * w * .25f, h + len * .19f, z) }, .03f, 6), white);
            Put(y, "Radar direği", Tube(new[] { P(0, h + len * .19f, -len * .08f), P(0, h + len * .27f, -len * .11f) }, .05f, 6), white);
            Soft(y, P(0, h + len * .25f, -len * .10f), P(len * .07f, .07f, .16f), .03f, white, "Radar");
            // Baş korkuluğu.
            var rail = new List<Vector3>();
            for (int i = 0; i <= 14; i++) { float t = .5f + i / 28f; rail.Add(P(-Half(t) * w * .45f, h + .55f, len * (t - .5f))); }
            for (int i = 14; i >= 0; i--) { float t = .5f + i / 28f; rail.Add(P(Half(t) * w * .45f, h + .55f, len * (t - .5f))); }
            Put(y, "Baş korkuluğu", Tube(rail, .022f, 6), Finish(0xd8dce0, .9f, .5f));
            for (int i = 0; i < rail.Count; i += 3) Put(y, "Baba", Tube(new[] { rail[i], rail[i] - P(0, .55f, 0) }, .016f, 5), Finish(0xd8dce0, .9f, .5f));
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Disc(y, P(s * (w * .47f + .03f), d * .58f, -len * .25f + i * len * .14f), .16f, .05f, 0xf4f2ec).localEulerAngles = P(0, 0, 90);
            Weld(y, 0);
            // Geceleri kabin ışıkları; tekneyle birlikte sallanır.
            var night = Root(y, "Yat ışıkları");
            Soft(night, P(0, h + len * .053f, .06f), P(w * .72f + .05f, len * .028f, len * .40f), .05f, Shapes.Paint(0xffd89a, true));
            Ball(night, P(0, h + len * .275f, -len * .11f), Vector3.one * .16f, 0xffffff, true);
            FenerLife.NightOnly.Add(night.gameObject);
            sea.Float(y);
        }

        static float Half(float t) => t < .62f ? Mathf.Lerp(.86f, 1, Mathf.Sin(t / .62f * Mathf.PI / 2)) : Mathf.Pow(Mathf.Clamp01(1 - Mathf.Pow((t - .62f) / .38f, 2.1f)), .62f);
        static List<Vector2> Flip(List<Vector2> o) { o.Reverse(); return o; }

        static Mesh Hull(float len, float w, float d)
        {
            const int N = 18, M = 10;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, z = len * (u - .5f), half = Half(u) * w / 2;
                float lift = u > .7f ? Mathf.Pow((u - .7f) / .3f, 2) : 0;
                for (int j = 0; j <= M; j++)
                {
                    float q = j / (float)M * 2 - 1, a = Mathf.Abs(q);
                    float x = Mathf.Sign(q) * half * Mathf.Pow(a, .55f + lift * .5f), y = Mathf.Lerp(-d * .55f + lift * d * .75f, d * (1 + lift * .22f), Mathf.Pow(a, 2.2f));
                    v.Add(P(x, y, z + lift * len * .03f * a));
                    if (i == 0 || j == 0) continue;
                    int c = i * (M + 1) + j;
                    t.AddRange(new[] { c - M - 2, c, c - 1, c - M - 2, c - M - 1, c });
                }
            }
            // Kıç aynası.
            int k = v.Count;
            v.Add(P(0, d * .4f, -len / 2));
            for (int j = 0; j < M; j++) t.AddRange(new[] { k, j, j + 1 });
            var m = new Mesh { name = "Tekne" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- Mühürlü saray ----------

        // Satılık: camları karanlık, kapısı zincirli, avlusuna yaprak dolmuş.
        static void Shut(Transform root, System.Random r)
        {
            var k = Closed = Shapes.Root(root, "Kapalı saray");
            var dead = Shapes.Root(k, "Sönük ışıklar");
            Palace.Outside(k, dead, true);
            Object.DestroyImmediate(dead.gameObject);
            Palace.Facade(k, Plaster(0xb9b2a4), 3.2f, Finish(0xc9c2b2, .15f), true, true);
            var body = Finish(0x8a8478, .1f);
            Piece(k, P(-18, 0, -28), P(18, 10.3f, -.05f), body, 3, true, "Gövde");
            Piece(k, P(-28.6f, 0, -21), P(-18, 4.8f, -8.05f), body, 3, true, "Kanat gövdesi");
            // Tahta çakılı kapı ve mühür.
            Piece(k, P(-2.4f, 0, -.04f), P(2.4f, 3.5f, .0f), Finish(0x1c2024, .4f), 2, false, "Karanlık kapı");
            for (int i = 0; i < 7; i++) { var b = Soft(k, P(0, .45f + i * .46f, .05f), P(4.9f, .26f, .05f), .01f, Finish(i % 2 == 0 ? 0x8a6a48 : 0x7a5c3c, .1f), "Tahta"); b.localEulerAngles = P(0, 0, r.Next(9) - 4); }
            Put(k, "Zincir", Tube(Smooth(5, P(-1.3f, 1.7f, .12f), P(0, 1.25f, .15f), P(1.3f, 1.7f, .12f)), .03f, 6), Finish(0x3a3a3c, .5f, .4f));
            Soft(k, P(0, 1.22f, .19f), P(.30f, .34f, .08f), .04f, Finish(0xb98d45, .6f, .3f), "Kilit");
            // Saçakta asılı satış brandası.
            var g = Group(k, "Satış brandası", P(0, Palace.CanopyLow + 1.55f, Palace.CanopyOut - .1f));
            Soft(g, P(0, 0, 0), P(8.4f, 1.9f, .05f), .01f, Finish(0xf0ebe0, .15f));
            Soft(g, P(0, .80f, .028f), P(8.4f, .30f, .01f), .002f, Finish(0xa01c24, .15f));
            Soft(g, P(0, -.80f, .028f), P(8.4f, .30f, .01f), .002f, Finish(0xa01c24, .15f));
            Sign(g, "SATILIK SARAY", P(0, .20f, .04f), .72f, new Color(.55f, .08f, .10f), 180);
            Sign(g, "Fener Burnu, 1884. Denize sıfır, kubbeli.", P(0, -.40f, .04f), .24f, new Color(.18f, .16f, .14f), 180);
            for (int i = 0; i < 90; i++) DecorKit.Leaf(k, P(-16 + (float)r.NextDouble() * 32, .02f, .4f + (float)r.NextDouble() * 7), r.Next(360), 0, .18f, .09f, i % 3 == 0 ? 0x8a6a2a : i % 3 == 1 ? 0x9a5a28 : 0x6a7a34, .05f);
            Litter(k, P(0, 0, 3), new Vector2(26, 5), 26, r, .012f);
        }
    }

    // Burnun canlılığı: dönen fener, dans eden fıskiye, dalga sesi, gelip geçenler.
    internal sealed class FenerLife : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static readonly List<GameObject> NightOnly = new();

        internal readonly List<(Transform t, float phase, bool tall)> Jets = new();
        internal Transform Light;
        internal Light Pool;
        AudioSource waves, splash;
        Passers passers;
        bool night = true;

        static readonly Vector3[][] routes =
        {
            new[] { P(-57, 0, 39.4f), P(-20, 0, 38.8f), P(0, 0, 39.6f), P(18, 0, 38.9f), P(57, 0, 39.4f) },
            new[] { P(-57, 0, 28.4f), P(-24, 0, 28.0f), P(-16.8f, 0, 26.4f), P(-12.6f, 0, 14.2f), P(-9.2f, 0, 7.4f), P(-3.4f, 0, 11.6f), P(-.9f, 0, 9.6f) },
            new[] { P(57, 0, 28.4f), P(24, 0, 28.0f), P(13.6f, 0, 26.0f), P(12.2f, 0, 14.6f), P(8.8f, 0, 7.8f), P(3.2f, 0, 11.6f), P(.9f, 0, 9.6f) },
            new[] { P(57, 0, 40.6f), P(16, 0, 40.2f), P(-6, 0, 40.4f), P(-26, 0, 40.0f), P(-57, 0, 40.5f) },
        };

        internal void Begin(Transform live)
        {
            waves = KiraathanePeople.Source(Shapes.Root(live, "Dalga sesi", P(0, .5f, Fener.Quay + 2)).gameObject, 60);
            waves.loop = true;
            waves.clip = Surf();
            splash = KiraathanePeople.Source(Shapes.Root(live, "Fıskiye sesi", Fener.Pond + Vector3.up).gameObject, 18);
            splash.loop = true;
            splash.clip = MeydanLife.Stream();
            passers = new Passers(Shapes.Root(live, "Yayalar"), routes, hour => hour is > 9 and < 18 ? 6 : hour is > 18 or < 2.5f ? 7 : 1, 88);
        }

        // Kıyıya vuran dalga: birkaç saniyede bir kabarıp çekilen köpük.
        static AudioClip Surf()
        {
            const int Rate = 22050, N = Rate * 16;
            var r = new System.Random(9);
            var s = new float[N];
            float low = 0, mid = 0;
            for (int i = 0; i < N * 2; i++)
            {
                float t = i % N / (float)Rate, n = (float)r.NextDouble() * 2 - 1;
                low += (n - low) * .22f;
                mid += (low - mid) * .05f;
                float swell = 0;
                foreach (var (period, shift, power) in new[] { (8f, 0f, 1f), (16f / 3, 2.1f, .7f), (4f, 1.1f, .45f) })
                {
                    float u = Mathf.Repeat(t + shift, period) / period;
                    swell += power * (u < .28f ? Mathf.SmoothStep(0, 1, u / .28f) : Mathf.Pow(1 - (u - .28f) / .72f, 1.8f));
                }
                s[i % N] = ((low - mid) * .5f + mid * .9f) * (.10f + .30f * swell);
            }
            var clip = AudioClip.Create("Dalgalar", N, 1, Rate, false);
            clip.SetData(s, 0);
            return clip;
        }

        void OnDisable() => passers?.Free();

        void Update()
        {
            float hour = CareerMode.State.Data.minute % 1440 / 60;
            bool dark = Fener.Lamps.gameObject.activeSelf;
            if (dark != night) { night = dark; foreach (var g in NightOnly) if (g) g.SetActive(dark); }
            if (Light) Light.localRotation = Quaternion.Euler(0, Time.time * 24, 0);
            Dance(dark);
            var eye = HouseMode.Eye;
            if (!eye) return;
            var at = transform.InverseTransformPoint(eye.transform.position);
            bool indoors = Palace.Current && Palace.Current.In(at);
            MeydanLife.Hum(waves, KiraathanePeople.Quiet ? 0 : .55f * (indoors ? .10f : 1));
            MeydanLife.Hum(splash, KiraathanePeople.Quiet ? 0 : .30f * (indoors ? .08f : 1));
            if (!HouseHud.Frozen) passers.Tick(at, hour);
        }

        // Fıskiyeler on beş saniyelik bir dansı tekrarlar: dalga, nefes, çapraz, hep birden.
        void Dance(bool dark)
        {
            float t = Time.time, beat = Mathf.Repeat(t, 24);
            foreach (var (jet, phase, tall) in Jets)
            {
                float k = beat < 7 ? .55f + .45f * Mathf.Sin(t * 2.1f + phase * Mathf.Deg2Rad)
                    : beat < 13 ? .62f + .38f * Mathf.Sin(t * 1.5f)
                    : beat < 18 ? Mathf.Sin(t * 3.2f + (int)(phase / 60) % 2 * Mathf.PI) > 0 ? 1 : .34f
                    : .85f + .15f * Mathf.Sin(t * 7 + phase);
                float now = jet.localScale.y, want = Mathf.Max(.16f, k) * (tall ? dark ? 3.4f : 2.2f : dark ? 2.0f : 1.4f);
                float y = Mathf.Lerp(now, want, Time.deltaTime * 3.4f);
                jet.localScale = new Vector3(1, y, 1);
            }
            if (Pool && dark) Pool.color = Color.HSVToRGB(Mathf.Repeat(.55f + .18f * Mathf.Sin(t * .31f), 1), .55f, 1);
        }
    }
}
