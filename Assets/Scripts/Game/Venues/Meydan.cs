using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Çınaraltı Meydanı: ulu çınar, şadırvan, saat kulesi ve çevresinde eski evler. Kendi kahvehanemiz güney kenarındadır;
    // meydan onun çerçevesini kullanır: ön cephe z=0'da, +Z meydana bakar, zemin y=0. Yan sokaklar x=±26'da açılır.
    internal static partial class Meydan
    {
        // Caddesi RichCity'nin güney yoludur: cadde yüzeyi sokakların yüzeyiyle aynı hizadadır.
        internal static readonly Vector3 Offset = new(Okey.Core.Career.RichCity.SquareX, Apartman.StreetY + .12f, Okey.Core.Career.RichCity.SquareZ);
        internal static Transform Root { get; private set; }
        internal static Transform Closed { get; private set; }     // satın alınana kadar duran kepenkli dükkân
        const float Axis = 4.55f; // kapının ekseni: yol ve şadırvan bu çizgidedir
        const float Edge = 26, Curb = 33.5f, Across = 40.5f, Far = 43.5f, End = 45;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static CareerScene Build(Transform home, CareerRunner runner)
        {
            StreetKit.Materials();
            var root = Root = Shapes.Root(home, "Çınaraltı Meydanı", Offset);
            var statik = Shapes.Root(root, "Statik");
            var live = Shapes.Root(root, "Canlı");
            var lamps = Shapes.Root(root, "Gece ışıkları");
            var r = new System.Random(1928);
            var life = root.gameObject.AddComponent<MeydanLife>();

            Ground(statik);
            Row(statik, lamps, r);
            Plane(statik, r);
            Sadirvan(statik, live, lamps, life);
            Tower(statik, live, lamps, life);
            Furniture(statik, live, lamps, r);
            Kerbside(statik, lamps, r);
            Shut(root, r);

            StreetBuilder.SetLayer(statik, StreetBuilder.Outside);
            StreetBuilder.SetLayer(Closed, StreetBuilder.Outside);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            if (SceneAudit.Enabled || CareerMode.Volatile) SceneAudit.Run(statik);
            Weld(statik, 13);
            Weld(Closed, 0);
            life.Begin(live);

            var scene = new CareerScene
            {
                Root = root, Layout = new HouseLayout(), Arrive = Offset + P(-4.4f, 0, 30.6f), ArriveYaw = 176,
                Sky = new SkyPlan
                {
                    Lamps = lamps, Clear = 1.5f, Fair = 1, Room = new Color(1.06f, 1, .92f), Buried = new Color(.46f, .38f, .31f),
                    Zone = p => OwnShop.Current is { } shop && shop ? shop.Zone(shop.Local(p)) : SkyZone.Outside
                }
            };
            foreach (var (euler, power) in new[] { (P(44, 212, 0), .50f), (P(40, 28, 0), .34f) })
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

        static Material setts, flags, kiremit;

        // Arnavut kaldırımı: sıra sıra küp granit, her taşın tonu ve kenarı ayrı.
        internal static Material Setts => setts ? setts : setts = Open(Lit(Tex(1024, (x, y) =>
        {
            const int Rows = 14;
            float v = y * Rows / 1024f;
            int row = (int)v;
            float shift = row * .37f % 1, u = x * Rows / 1024f + shift;
            int col = (int)u % Rows;
            float fx = u - Mathf.Floor(u), fy = v - row;
            float tone = .74f + .15f * Mathf.PerlinNoise(col * 3.7f + 5, row * 5.1f + 9) + .06f * Mathf.PerlinNoise(x * .11f, y * .11f);
            float rim = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
            float joint = Mathf.SmoothStep(.03f, .11f, rim + .02f * Mathf.PerlinNoise(x * .07f, y * .07f));
            float k = tone * Mathf.Lerp(.42f, 1, joint) * (1 + .10f * (fy - .5f));
            return new Color(k * 1.02f, k * .985f, k * .92f);
        }), .16f));

        // Küfeki levhalar: geniş, açık renkli, ince derzli.
        internal static Material Flags => flags ? flags : flags = Open(Lit(Tex(512, (x, y) =>
        {
            float v = y / 128f;
            int row = (int)v;
            float u = x / 256f + row % 2 * .5f;
            float fx = u - Mathf.Floor(u), fy = v - row;
            float rim = Mathf.Min(Mathf.Min(fx, 1 - fx) * 2, Mathf.Min(fy, 1 - fy));
            float tone = .70f + .08f * Mathf.PerlinNoise((int)u % 2 * 7 + row * 3.3f, row * 9.1f) + .07f * Mathf.PerlinNoise(x * .05f, y * .05f) + .04f * Mathf.PerlinNoise(x * .3f, y * .3f);
            float k = tone * (rim < .022f ? .62f : 1);
            return new Color(k, k * .955f, k * .86f);
        }), .22f));

        // Alaturka kiremit.
        static Material Kiremit => kiremit ? kiremit : kiremit = Lit(Tex(512, (x, y) =>
        {
            float u = x / 64f, v = y / 73.14f;
            int row = (int)v, col = (int)u;
            float fx = u - col, fy = v - row;
            float curve = .55f + .45f * Mathf.Sin(fx * Mathf.PI);
            float lap = Mathf.Lerp(.62f, 1.02f, Mathf.Clamp01(fy * 5));
            float tone = .85f + .28f * Mathf.PerlinNoise(col * 2.3f + 11, row * 3.1f + 4) + .06f * Mathf.PerlinNoise(x * .2f, y * .2f);
            float k = curve * lap * tone;
            return new Color(.72f * k, .36f * k, .25f * k);
        }), .1f);

        static void Ground(Transform k)
        {
            void Field(float x0, float x1, float z0, float z1, float top, Material m, float tile, string name, float step = 8.7f)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step));
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                        Piece(k, P(Mathf.Lerp(x0, x1, i / (float)nx), top - .3f, Mathf.Lerp(z0, z1, j / (float)nz)), P(Mathf.Lerp(x0, x1, (i + 1f) / nx), top, Mathf.Lerp(z0, z1, (j + 1f) / nz)), m, tile, true, name);
            }
            Field(-Edge, Edge, 0, Curb, 0, Setts, 1.7f, "Meydan");
            foreach (int s in new[] { -1, 1 }) Field(Mathf.Min(s * Edge, s * End), Mathf.Max(s * Edge, s * End), 0, 12, 0, Setts, 1.7f, "Yan sokak");
            Field(-48, 48, Curb, Across, -.12f, Asphalt, 5, "Cadde");
            Field(-48, -Edge, Curb - 2.2f, Curb, 0, Flags, 2, "Kaldırım");
            Field(Edge, 48, Curb - 2.2f, Curb, 0, Flags, 2, "Kaldırım");
            Field(-48, 48, Across, Far + .3f, 0, Flags, 2, "Karşı kaldırım");
            // Küfeki yollar: çevre bordürü, kapıdan şadırvana ve durağa giden aks.
            void Path(float x0, float x1, float z0, float z1) => Piece(k, P(x0, -.02f, z0), P(x1, .006f, z1), Flags, 2, false, "Küfeki yol");
            Path(-Edge + .004f, Edge - .004f, Curb - 2.2f, Curb);
            Path(-Edge + .004f, -Edge + 1.5f, 12, Curb - 2.2f);
            Path(Edge - 1.5f, Edge - .004f, 12, Curb - 2.2f);
            Path(Axis - 1, Axis + 1, 7.0f, 15.4f);
            Path(Axis - 1, Axis + 1, 24.6f, Curb - 2.2f);
            Path(-Edge + 1.5f, Axis - 4.6f, 19, 21);
            Path(Axis + 4.6f, Edge - 1.5f, 19, 21);
            foreach (float z in new[] { Curb + .04f, Across - .04f }) Piece(k, P(-48, -.2f, z - .09f), P(48, .012f, z + .09f), Finish(0x9a968e, .15f), 2, false, "Bordür");
            for (float x = -46; x < 48; x += 5) Box(k, P(x, -.117f, 37), P(2.6f, .006f, .12f), 0xd9d3b8);
            // Yaya geçidi, durağın solunda.
            for (int i = 0; i < 9; i++) Box(k, P(-12.4f + i * .62f, -.116f, 37), P(.34f, .007f, 6.4f), 0xe4e0d2);
            // Şadırvanın çevresi: iç içe iki halka.
            Put(k, "Halka", Disk(4.7f, 3.2f), Flags, P(Axis, .007f, 20));
            Put(k, "Halka", Disk(3.15f, 0), Finish(0x8a7a64, .2f), P(Axis, .008f, 20));
            Put(k, "Halka", Disk(3.4f, 2.0f), Flags, P(-11, .007f, 12));
            // Sınırlar.
            foreach (int s in new[] { -1, 1 })
            {
                Blocker(k, P(s * 30.5f, 2, 6), P(.3f, 4, 12.4f));
                // Yan sokak trafiğe kapalı: zincirli taş babalar.
                for (int i = 0; i < 5; i++)
                {
                    var at = P(s * 30.2f, 0, 1.6f + i * 2.4f);
                    Put(k, "Baba", bollard = bollard ? bollard : Turned(new Vector2(0, 780), new Vector2(60, 770), new Vector2(108, 700), new Vector2(112, 640), new Vector2(84, 600), new Vector2(96, 120), new Vector2(140, 90), new Vector2(140, 0)), Finish(0xa8a090, .2f), at);
                    if (i == 0) continue;
                    var chain = new List<Vector3>();
                    for (int j = 0; j <= 10; j++) { float t = j / 10f; chain.Add(at + P(0, .62f - .22f * 4 * t * (1 - t), -2.4f * t)); }
                    Put(k, "Zincir", Tube(chain, .016f, 5), Finish(0x2a2a2c, .4f, .3f));
                }
            }
        }
        static Mesh bollard;

        // Yatay halka; yukarı bakar, dokusu dünya ölçüsünde döşenir.
        static Mesh Disk(float outer, float inner, int sides = 48)
        {
            var v = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                foreach (float q in new[] { outer, inner })
                {
                    v.Add(P(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q));
                    u.Add(new Vector2(Mathf.Cos(a) * q, Mathf.Sin(a) * q) / 2);
                }
                if (i == 0) continue;
                int n = i * 2;
                t.AddRange(new[] { n - 2, n - 1, n, n, n - 1, n + 1 });
            }
            var m = new Mesh { name = "Halka" };
            m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- Evler ----------

        enum Skin { Wood, Stone, Plain }

        static void Row(Transform k, Transform lamps, System.Random r)
        {
            void H(float x, float z, float yaw, float w, float d, int floors, int color, int trim, Skin skin, string shop = null, int awning = 0, bool glow = false) =>
                House(k, lamps, P(x, 0, z), yaw, w, d, floors, color, trim, skin, shop, awning, glow, r);
            // Kahvehanenin iki yanı.
            H(12.25f, 0, 0, 8.4f, 10, 3, 0xb06a4a, 0xefe6d2, Skin.Wood, "KİTAPÇI", 0x1f5a4a, true);
            H(21.25f, 0, 0, 9.6f, 11, 3, 0xd8b878, 0xf2ead8, Skin.Stone, "ECZANE", 0xa81c24);
            H(30.55f, 0, 0, 9.0f, 10, 2, 0x7a94a0, 0xf0e8d8, Skin.Wood);
            H(39.8f, 0, 0, 9.5f, 10, 3, 0xc8a890, 0xe8dcc4, Skin.Stone);
            H(-12.6f, 0, 0, 9.1f, 10, 3, 0xe0cfa4, 0x6a4a30, Skin.Wood, "BERBER", 0x24508a, true);
            H(-21.65f, 0, 0, 9.0f, 11, 4, 0xc89a88, 0xf0e6d4, Skin.Stone, "SAHAF", 0x7a3a1c);
            H(-30.7f, 0, 0, 9.1f, 10, 2, 0x8aa07a, 0xf0ead6, Skin.Wood);
            H(-40.0f, 0, 0, 9.5f, 10, 3, 0xb8a894, 0xe4d8c0, Skin.Stone);
            // Batı ve doğu kenarı.
            H(-Edge, 15.6f, 90, 7.2f, 10, 3, 0xa84a3c, 0xf0e6d0, Skin.Wood, "FIRIN", 0xb8722a, true);
            H(-Edge, 22.8f, 90, 7.2f, 10, 4, 0xe6d8b8, 0xd0c0a0, Skin.Stone, "TERZİ", 0x5a2a5a);
            H(-Edge, 30.0f, 90, 7.2f, 10, 3, 0x6f8c98, 0xf2ecdc, Skin.Wood, "MANAV", 0x2f7a34, true);
            H(Edge, 15.6f, -90, 7.2f, 10, 4, 0xd0a880, 0xf0e4cc, Skin.Stone, "LOKANTA", 0xa02a20, true);
            H(Edge, 22.8f, -90, 7.2f, 10, 3, 0x5a7a68, 0xf0e8d2, Skin.Wood, "SAATÇİ", 0x1c2c4a);
            H(Edge, 30.0f, -90, 7.2f, 10, 3, 0xe4c8a0, 0x8a5a3a, Skin.Wood, "ÇİÇEKÇİ", 0xc04a6a, true);
            // Yan sokakların karşısı ve dibi.
            H(-40.5f, 12, 180, 9, 8, 3, 0xc4b498, 0xe8dcc4, Skin.Stone);
            H(40.5f, 12, 180, 9, 8, 3, 0xb89a84, 0xe8dcc4, Skin.Stone);
            H(-End, 6, 90, 12, 8, 4, 0xd4c4a4, 0xf0e8d4, Skin.Stone);
            H(End, 6, -90, 12, 8, 4, 0xb8b0a4, 0xf0e8d4, Skin.Stone);
            // Caddenin karşısı.
            // Ortada Eski Yokuş'un ağzı açıktır.
            float at = -46;
            int[] tones = { 0xc8b494, 0xa89a88, 0xd8c09a, 0xb0a498, 0xc09a80, 0xd0c8b0, 0xa8a08c, 0xcaa684, 0xb8b09c };
            for (int i = 0; i < 9; i++)
            {
                const float w = 10.6f;
                if (i == 4) { at = 1.6f; continue; }
                H(at + w / 2, Far, 180, w, 9, 4 + i * 5 % 2, tones[i], 0xe8dec8, Skin.Plain, new[] { "MARKET", null, "PASTANE", "TUHAFİYE", null, "KIRTASİYE", "BANKA", null, "NALBUR" }[i], new[] { 0x1f5a8a, 0, 0xb04a6a, 0x4a3a7a, 0, 0x2a6a5a, 0x24406a, 0, 0x8a5a1c }[i]);
                at += w;
            }
            // Köşedeki manavın ve çiçekçinin caddeye bakan yan cepheleri.
            Flank(k, lamps, P(-Edge - 5, 0, 33.6f), 10, 3, 0x6f8c98, 0xf2ecdc, r);
            Flank(k, lamps, P(Edge + 5, 0, 33.6f), 10, 3, 0xe4c8a0, 0x8a5a3a, r);
            // Kahvehanenin arkası: terastan görünen sırt.
            H(-9, -19, 0, 17, 8, 4, 0xd8c4a0, 0xf0e6d0, Skin.Plain);
            H(9, -19, 0, 18, 8, 4, 0xb87a60, 0xf0e6d0, Skin.Plain);
            Mosque(k, lamps, P(34, 0, -30));
        }

        const float Base = 3.7f, Floor1 = 3.05f;

        // Kör yan duvar yerine pencereli cephe: gövde komşu yüzünündür, yalnız pencere ve silme eklenir.
        static void Flank(Transform k, Transform lamps, Vector3 at, float w, int floors, int color, int trim, System.Random r)
        {
            var g = Group(k, "Yan cephe", at);
            var night = Group(lamps, "Ev ışıkları", at);
            var line = Finish(trim, .28f);
            Piece(g, P(-w / 2, 0, -.2f), P(w / 2, .55f, .05f), Finish(Darker(color, .55f), .15f), 2, false, "Subasman");
            Piece(g, P(-w / 2, Base - .16f, -.2f), P(w / 2, Base, .10f), line, 2, false, "Silme");
            for (int f = 0; f < floors; f++)
                for (int c = 0; c < 4; c++)
                {
                    if (f == 0 && c % 2 == 1) continue;
                    Pane(g, night, P(-w / 2 + w / 4 * (c + .5f), f == 0 ? 2.1f : Base + (f - 1) * Floor1 + 1.62f, 0), .98f, f == 0 ? 1.5f : 1.72f, Skin.Plain, trim, color, r);
                }
        }

        // Eski ev: tabanda dükkân ya da kapı, üstte pervazlı pencereler, ahşapsa cumba, kagirse alınlık ve köşe taşları.
        static void House(Transform k, Transform lamps, Vector3 at, float yaw, float w, float d, int floors, int color, int trim, Skin skin, string shop, int awning, bool glow, System.Random r)
        {
            var g = Group(k, "Ev", at, yaw);
            var night = Group(lamps, "Ev ışıkları", at, yaw);
            float top = Base + (floors - 1) * Floor1;
            var wall = skin == Skin.Wood ? Tint(Siding, color) : Plaster(color);
            var line = Finish(trim, .28f);
            float grain = skin == Skin.Wood ? 1.2f : 3.2f;
            Piece(g, P(-w / 2, 0, -d), P(w / 2, top, 0), wall, grain, true, "Gövde");
            Piece(g, P(-w / 2 - .03f, 0, -.4f), P(w / 2 + .03f, .55f, .05f), Finish(Darker(color, .55f), .15f), 2, false, "Subasman");
            void Course(float y, float h, float z) => Piece(g, P(-w / 2 - z * .5f, y, -.3f), P(w / 2 + z * .5f, y + h, z), line, 2, false, "Silme");
            Course(Base - .16f, .14f, .10f);
            Course(Base - .02f, .06f, .17f);
            Course(top - .34f, .12f, .08f);
            Course(top - .22f, .12f, .20f);
            Course(top - .10f, .12f, .36f);
            if (skin == Skin.Stone)
            {
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i * .46f < top - .9f; i++)
                        Soft(g, P(s * (w / 2 - (i % 2 == 0 ? .26f : .18f)), .80f + i * .46f, .015f), P(i % 2 == 0 ? .52f : .36f, .40f, .07f), .012f, line);
                for (float x = -w / 2 + .3f; x < w / 2 - .2f; x += .42f) Box(g, P(x, top - .28f, .13f), P(.16f, .12f, .16f), trim); // diş sırası
            }
            else foreach (int s in new[] { -1, 1 }) Block(g, P(s * (w / 2 - .07f), Base + (top - Base) / 2, .02f), P(.16f, top - Base - .3f, .06f), line, trim);
            float eave = skin == Skin.Wood ? .75f : .45f;
            Tiles(g, -w / 2 - .3f, w / 2 + .3f, -d - .3f, eave, top + .02f, Mathf.Min(w, d) * .26f);
            foreach (float x in new[] { -w * .28f, w * .31f }) { Box(g, P(x, top + 1.1f, -d * .62f), P(.55f, 2.2f, .7f), Darker(color, .7f)); Box(g, P(x, top + 2.24f, -d * .62f), P(.68f, .1f, .84f), trim); }

            // Üst katlar.
            int n = Mathf.Max(2, Mathf.FloorToInt((w - .6f) / (skin == Skin.Plain ? 2.0f : 1.75f)));
            float step = (w - .7f) / n;
            bool bay = skin == Skin.Wood && n >= 3;
            int bay0 = n % 2 == 1 ? n / 2 - (n >= 5 ? 1 : 0) : n / 2 - 1, bay1 = n % 2 == 1 ? n / 2 + (n >= 5 ? 1 : 0) : n / 2;
            float Column(int c) => -w / 2 + .35f + step * (c + .5f);
            for (int f = 1; f < floors; f++)
            {
                float y = Base + (f - 1) * Floor1;
                for (int c = 0; c < n; c++)
                {
                    float z = bay && c >= bay0 && c <= bay1 ? .92f : 0;
                    Pane(g, night, P(Column(c), y + 1.62f, z), .98f, 1.72f, skin, trim, color, r);
                }
                if (skin == Skin.Stone && f == 1 && n >= 3) Juliet(g, P(Column(n / 2), y + .14f, 0), 1.7f);
                if (skin == Skin.Stone && f > 1) Course(y - .05f, .09f, .06f);
            }
            if (bay)
            {
                float x0 = Column(bay0) - step / 2 + .06f, x1 = Column(bay1) + step / 2 - .06f;
                Piece(g, P(x0, Base + .06f, -.05f), P(x1, top - .36f, .92f), wall, grain, false, "Cumba");
                foreach (float y in new[] { Base + .02f, top - .42f }) Piece(g, P(x0 - .06f, y, -.05f), P(x1 + .06f, y + .13f, .99f), line, 2, false, "Cumba silmesi");
                foreach (float x in new[] { x0 + .06f, x1 - .06f }) Block(g, P(x, (Base + top) / 2 - .15f, .93f), P(.13f, top - Base - .4f, .05f), line, trim);
                for (int f = 2; f < floors; f++) Block(g, P((x0 + x1) / 2, Base + (f - 1) * Floor1, .935f), P(x1 - x0, .12f, .05f), line, trim);
                int legs = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 1.4f) + 1);
                for (int i = 0; i < legs; i++)
                {
                    float x = Mathf.Lerp(x0 + .15f, x1 - .15f, i / (legs - 1f));
                    Put(g, "Eliböğründe", Tube(Smooth(5, P(x, Base - .85f, .03f), P(x, Base - .52f, .16f), P(x, Base - .18f, .52f), P(x, Base + .04f, .84f)), .055f, 6), line);
                }
                // Cumbanın kendi saçağı.
                Slant(g, x0 - .22f, x1 + .22f, .10f, top - .16f, 1.20f, top - .30f, .07f, Kiremit);
            }
            if (shop != null) Shopfront(g, night, w, shop, awning, glow, r);
            else Porch(g, night, w, trim, awning, r);
        }

        // Kiremit çatı: dört yana eğimli, saçaklı.
        static void Tiles(Transform k, float x0, float x1, float z0, float z1, float y, float h)
        {
            float inset = Mathf.Min((x1 - x0) / 2, (z1 - z0) / 2) * .94f;
            Vector3 a = P(x0, y, z0), b = P(x1, y, z0), c = P(x1, y, z1), e = P(x0, y, z1), f = P(x0 + inset, y + h, (z0 + z1) / 2), q = P(x1 - inset, y + h, (z0 + z1) / 2);
            var v = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            void Face(params Vector3[] s) // ilk iki nokta saçak kenarıdır
            {
                int n = v.Count;
                var along = (s[1] - s[0]).normalized;
                foreach (var p in s)
                {
                    float m = Vector3.Dot(p - s[0], along);
                    v.Add(p);
                    u.Add(new Vector2(m, (p - s[0] - along * m).magnitude) / 1.9f);
                }
                for (int i = 1; i < s.Length - 1; i++) t.AddRange(new[] { n, n + i, n + i + 1 });
            }
            Face(b, a, f, q); Face(c, b, q); Face(e, c, q, f); Face(a, e, f);
            var mesh = new Mesh { name = "Kiremit çatı" };
            mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Put(k, "Çatı", mesh, Kiremit);
            Piece(k, P(x0 + .04f, y - .07f, z0 + .04f), P(x1 - .04f, y + .002f, z1 - .04f), Finish(0x5a4030, .2f), 2, false, "Saçak altı");
            foreach (var (m, n) in new[] { (f, q), (f, a), (f, e), (q, b), (q, c) }) Put(k, "Mahya", Tube(new[] { m, n }, .085f, 6), Finish(0x8a4430, .15f));
        }

        static readonly int[] blooms = { 0xd2362f, 0xe0567a, 0xe8a030, 0xf0ead8, 0x8a5ac0 };

        static void Pane(Transform g, Transform night, Vector3 at, float w, float h, Skin skin, int trim, int color, System.Random r)
        {
            var line = Finish(trim, .3f);
            Transform Bar(float x, float y, float z, float sx, float sy, float sz) => Block(g, at + P(x, y, z), P(sx, sy, sz), line, trim);
            Block(g, at + P(0, 0, .008f), P(w, h, .012f), Finish(0x24303a, .92f), 0x24303a);
            bool drawn = r.Next(3) == 0;
            foreach (int s in new[] { -1, 1 }) Block(g, at + P(s * (w / 2 - (drawn ? .17f : .10f)), 0, .018f), P(drawn ? .30f : .16f, h - .06f, .006f), Finish(r.Next(4) == 0 ? 0xb8c4b0 : 0xe0d6c0, .05f), 0xe0d6c0);
            if (r.NextDouble() < .42) Box(night, at + P(0, 0, .0165f), P(w - .04f, h - .04f, .003f), new[] { 0xffc878, 0xffd89a, 0xffb860 }[r.Next(3)], true);
            foreach (int s in new[] { -1, 1 }) Bar(s * (w / 2 + .03f), 0, .035f, .10f, h + .16f, .07f);
            Bar(0, h / 2 + .03f, .035f, w, .10f, .07f);
            Bar(0, 0, .030f, .05f, h, .04f);
            Bar(0, h * .18f, .029f, w, .045f, .038f);
            Bar(0, -h / 2 - .05f, .085f, w + .30f, .09f, .17f);
            if (skin == Skin.Plain) { Bar(0, h / 2 + .13f, .05f, w + .16f, .10f, .10f); return; }
            if (skin == Skin.Stone)
            {
                Bar(0, h / 2 + .20f, .07f, w + .34f, .09f, .15f);
                Put(g, "Alınlık", pediment = pediment ? pediment : Gable(1.30f, .30f, .12f), line, at + P(0, h / 2 + .245f, .0f));
                foreach (int s in new[] { -1, 1 }) Soft(g, at + P(s * (w / 2 + .04f), h / 2 + .10f, .07f), P(.11f, .18f, .13f), .02f, line);
            }
            else
            {
                Bar(0, h / 2 + .12f, .06f, w + .26f, .09f, .12f);
                // Panjurlar: iki yanda açık.
                int leaf = Darker(color, .55f);
                var slat = Finish(Darker(color, .42f), .25f);
                foreach (int s in new[] { -1, 1 })
                {
                    var c = at + P(s * (w / 2 + .27f), 0, .045f);
                    Block(g, c, P(.36f, h + .04f, .035f), Finish(leaf, .28f), leaf);
                    for (int i = 0; i < 7; i++) Block(g, c + P(0, -h / 2 + .20f + i * (h - .30f) / 6, .021f), P(.27f, .10f, .016f), slat, leaf);
                }
            }
            if (r.Next(3) != 0) return;
            // Pencere önü saksısı.
            Soft(g, at + P(0, -h / 2 + .06f, .20f), P(w - .04f, .17f, .20f), .02f, Finish(0x6a4028, .3f));
            int bloom = blooms[r.Next(5)];
            for (int i = 0; i < 9; i++) Ball(g, at + P(-w / 2 + .10f + i * (w - .2f) / 8, -h / 2 + .19f + r.Next(5) * .01f, .20f + (r.Next(7) - 3) * .015f), P(.17f, .13f, .16f), i % 2 == 0 ? 0x3f6b34 : 0x527f40);
            for (int i = 0; i < 9; i++) Ball(g, at + P(-w / 2 + .10f + i * (w - .2f) / 8 + (r.Next(5) - 2) * .02f, -h / 2 + .27f + r.Next(4) * .02f, .22f + r.Next(5) * .012f), Vector3.one * (.055f + r.Next(3) * .012f), bloom);
        }
        static Mesh pediment;

        // Üçgen alınlık.
        static Mesh Gable(float w, float h, float d) => Extrude(new[] { new Vector2(-w / 2, 0), new Vector2(w / 2, 0), new Vector2(0, h) }, d);
        static Mesh Extrude(Vector2[] shape, float d) // saat yönünün tersine, önü +Z
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var p in shape) v.Add(P(p.x, p.y, d));
            for (int i = 1; i < shape.Length - 1; i++) t.AddRange(new[] { 0, i + 1, i });
            for (int i = 0; i < shape.Length; i++)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Length];
                int n = v.Count;
                v.AddRange(new[] { P(a.x, a.y, d), P(b.x, b.y, d), P(b.x, b.y, 0), P(a.x, a.y, 0) });
                t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            var m = new Mesh { name = "Levha" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            // Ön yüz ters kaldıysa bütün üçgenler çevrilir.
            if (m.normals[0].z < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            return m;
        }

        // Ferforje küçük balkon.
        static void Juliet(Transform g, Vector3 at, float w)
        {
            var iron = Finish(0x1e2022, .4f, .3f);
            Soft(g, at + P(0, -.08f, .28f), P(w + .1f, .12f, .60f), .02f, Finish(0xe4dac4, .3f));
            foreach (float y in new[] { .06f, .86f })
                Put(g, "Korkuluk", Tube(new[] { at + P(-w / 2, y, .02f), at + P(-w / 2, y, .52f), at + P(w / 2, y, .52f), at + P(w / 2, y, .02f) }, .018f, 5), iron);
            for (int i = 0; i <= 12; i++)
            {
                float x = -w / 2 + i * w / 12;
                Put(g, "Çubuk", Tube(Smooth(3, at + P(x, .06f, .52f), at + P(x, .30f, .60f), at + P(x, .58f, .52f), at + P(x, .86f, .52f)), .009f, 4), iron);
            }
        }

        // Dükkân: öne çıkan camekân, içinde raflar, yaldızlı tabela, çizgili tente.
        static void Shopfront(Transform g, Transform night, float w, string name, int color, bool glow, System.Random r)
        {
            const float Z = .42f;
            int dark = Darker(color, .55f);
            var wood = Finish(dark, .45f);
            var light = Finish(color, .4f);
            float x0 = -w / 2 + .55f, x1 = w / 2 - .55f, door = x1 - .62f, split = door - .62f;
            void B(float a, float b, float lo, float hi, float z0, float z1, Material m) => Piece(g, P(a, lo, z0), P(b, hi, z1), m, 2, false, "Doğrama");
            B(x0 - .12f, x0, 0, 2.85f, 0, Z + .03f, wood);
            B(split, split + .12f, 0, 2.85f, 0, Z + .03f, wood);
            B(x1, x1 + .12f, 0, 2.85f, 0, Z + .03f, wood);
            B(x0, split, 0, .62f, 0, Z, wood);
            for (float x = x0 + .12f; x + .5f < split; x += .72f) Soft(g, P(x + .28f, .32f, Z + .008f), P(.52f, .36f, .02f), .008f, light);
            B(x0 - .12f, x1 + .12f, 2.55f, 2.85f, 0, Z + .03f, wood);
            // Camekânın içi: arka duvar, iki raf ve mallar.
            var inner = Finish(0x6e5840, .1f);
            B(x0, split, .62f, 2.55f, .004f, .02f, inner);
            Box(night, P((x0 + split) / 2, 1.6f, .026f), P(split - x0 - .04f, 1.86f, .004f), 0xf0b870, true);
            foreach (float y in new[] { 1.16f, 1.78f }) B(x0, split, y, y + .03f, .02f, .24f, wood);
            Goods(g, name, x0 + .08f, split - .08f, r);
            var glass = Bootstrap.Current.glass;
            if (glass) { Block(g, P((x0 + split) / 2, 1.585f, Z - .03f), P(split - x0, 1.93f, .008f), glass, 0); Block(g, P(door, 1.62f, .12f), P(.86f, 1.72f, .008f), glass, 0); }
            for (float x = x0 + 1.5f; x < split - .6f; x += 1.5f) B(x - .025f, x + .025f, .62f, 2.55f, Z - .05f, Z, wood);
            // Kapı.
            B(split + .12f, x1, 0, 2.55f, .004f, .03f, inner);
            foreach (float x in new[] { door - .46f, door + .46f }) B(x - .06f, x + .06f, .04f, 2.5f, .08f, .15f, light);
            B(door - .46f, door + .46f, .04f, .74f, .08f, .15f, light);
            B(door - .46f, door + .46f, 2.42f, 2.52f, .08f, .15f, light);
            Ball(g, P(door - .40f, 1.05f, .19f), Vector3.one * .06f, 0xd2a142);
            B(split + .12f, x1, 0, .10f, .03f, Z + .25f, Finish(0xb0a890, .2f));
            // Tabela.
            Soft(g, P((x0 + x1) / 2, 3.12f, .16f), P(x1 - x0 + .24f, .50f, .12f), .02f, wood);
            Soft(g, P((x0 + x1) / 2, 3.12f, .20f), P(x1 - x0 + .10f, .36f, .06f), .01f, Finish(Darker(color, .35f), .5f));
            foreach (float y in new[] { 2.925f, 3.315f }) Block(g, P((x0 + x1) / 2, y, .222f), P(x1 - x0 + .10f, .018f, .014f), Gold, 0xd2a142);
            Sign(g, name, P((x0 + x1) / 2, 3.12f, .236f), .27f, new Color(1, .86f, .52f), 180);
            // Tente.
            int n = Mathf.RoundToInt((x1 - x0 + .2f) / .34f);
            float wide = (x1 - x0 + .2f) / n;
            var cream = Finish(0xefe6d0, .08f);
            for (int i = 0; i < n; i++)
            {
                float a = x0 - .1f + i * wide;
                var m = i % 2 == 0 ? light : cream;
                Slant(g, a, a + wide, Z + .02f, 2.80f, 1.55f, 2.34f, .02f, m);
                Piece(g, P(a, 2.20f, 1.535f), P(a + wide, 2.36f, 1.55f), m, 2, false, "Etek");
                Disc(g, P(a + wide / 2, 2.20f, 1.5425f), wide * .98f, .010f, i % 2 == 0 ? color : 0xefe6d0).localEulerAngles = P(90, 0, 0);
            }
            foreach (float x in new[] { x0 - .06f, x1 + .06f }) Put(g, "Tente kolu", Tube(new[] { P(x, 2.05f, Z), P(x, 2.36f, 1.50f) }, .014f, 5), Finish(0x2a2a2c, .4f));
            Blocker(g, P((x0 + x1) / 2, 1.4f, Z / 2), P(x1 - x0 + .24f, 2.8f, Z + .06f));
            if (glow) Lamp(night, P(split - 1.2f, 2.1f, 1.3f), 2.4f, new Color(1, .76f, .46f), 5.5f);
        }

        // Vitrindeki mallar dükkâna göredir.
        static void Goods(Transform g, string shop, float x0, float x1, System.Random r)
        {
            float[] shelves = { .62f, 1.19f, 1.81f };
            foreach (float y in shelves)
                for (float x = x0 + .06f; x < x1; )
                {
                    float z = y < 1 ? .22f : .13f;
                    switch (shop)
                    {
                        case "KİTAPÇI" or "SAHAF" or "KIRTASİYE":
                        {
                            float h = .22f + r.Next(5) * .02f, w = .035f + r.Next(3) * .012f;
                            Box(g, P(x, y + h / 2, z), P(w, h, .16f), new[] { 0x7a1c24, 0x1c3a5a, 0x2a5a3a, 0xc8a050, 0x5a3a24, 0xe0d4b8 }[r.Next(6)]);
                            x += w + .006f;
                            break;
                        }
                        case "FIRIN" or "PASTANE":
                            Ball(g, P(x, y + .06f, z), P(.24f, .13f, .15f), new[] { 0xc88a3c, 0xb8702c, 0xd8a050 }[r.Next(3)]);
                            x += .22f;
                            break;
                        case "MANAV":
                            for (int i = 0; i < 3; i++) Ball(g, P(x + i * .01f, y + .05f + i * .05f, z - .06f + i * .05f), Vector3.one * .10f, new[] { 0xd8302a, 0xf0a020, 0x5a9a34, 0xf0d040, 0x6a2a6a }[(int)(x * 1.7f + 40) % 5]);
                            x += .105f;
                            break;
                        case "ÇİÇEKÇİ":
                            Disc(g, P(x, y + .09f, z), .13f, .18f, 0xb8b0a0);
                            for (int i = 0; i < 7; i++) Ball(g, P(x + (r.Next(9) - 4) * .015f, y + .22f + r.Next(7) * .015f, z + (r.Next(9) - 4) * .012f), Vector3.one * .06f, i < 3 ? 0x3f7a34 : blooms[(int)(x * 2 + 40) % 5]);
                            x += .24f;
                            break;
                        case "ECZANE" or "MARKET" or "BERBER":
                        {
                            float h = .10f + r.Next(4) * .035f;
                            if (r.Next(2) == 0) Disc(g, P(x, y + h / 2, z), .07f, h, new[] { 0xe8f0f0, 0x2a7a8a, 0xb03030, 0xd8c060 }[r.Next(4)]);
                            else Box(g, P(x, y + h / 2, z), P(.09f, h, .08f), new[] { 0xf0f0ea, 0x3a8a5a, 0x2a5a9a, 0xd06030 }[r.Next(4)]);
                            x += .12f;
                            break;
                        }
                        default:
                        {
                            float h = .12f + r.Next(4) * .04f;
                            Soft(g, P(x + .08f, y + h / 2, z), P(.16f, h, .12f), .015f, Finish(new[] { 0x8a5a34, 0xc0a878, 0x4a5a6a, 0xa03a34, 0xd0c0a0 }[r.Next(5)], .3f));
                            x += .22f;
                            break;
                        }
                    }
                }
        }

        // Dükkânsız zemin kat: iki kanatlı kapı, basamak, iki yanında pencere.
        static void Porch(Transform g, Transform night, float w, int trim, int color, System.Random r)
        {
            int paint = new[] { 0x2a4a3a, 0x5a2a20, 0x24384a, 0x4a3420 }[r.Next(4)];
            var line = Finish(trim, .3f);
            var leaf = Finish(paint, .45f);
            Block(g, P(0, .08f, .30f), P(2.0f, .16f, .6f), Finish(0xa8a090, .2f), 0);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, P(s * .78f, 1.45f, .05f), P(.18f, 2.9f, .12f), line, trim);
                Soft(g, P(s * .34f, 1.20f, .03f), P(.66f, 2.08f, .06f), .01f, leaf);
                foreach (float y in new[] { .62f, 1.52f }) Soft(g, P(s * .34f, y, .065f), P(.42f, y < 1 ? .56f : .90f, .02f), .012f, Finish(Darker(paint, .7f), .45f));
                Ball(g, P(s * .08f, 1.14f, .09f), Vector3.one * .05f, 0xd2a142);
            }
            Block(g, P(0, 2.42f, .05f), P(1.4f, .12f, .10f), line, trim);
            Block(g, P(0, 2.68f, .02f), P(1.38f, .40f, .03f), Finish(0x24303a, .9f), 0);
            Box(night, P(0, 2.68f, .037f), P(1.34f, .36f, .004f), 0xffcf88, true);
            Block(g, P(0, 2.96f, .09f), P(2.0f, .14f, .24f), line, trim);
            for (int s = -1; s <= 1; s += 2)
                for (float x = 2.0f; x + .6f < w / 2 - .3f; x += 1.9f) Pane(g, night, P(s * x, 1.95f, 0), .98f, 1.62f, Skin.Plain, trim, paint, r);
        }

        // Ufukta cami: kubbe ve minare.
        static void Mosque(Transform k, Transform lamps, Vector3 at)
        {
            var stone = Finish(0xc4bca8, .1f);
            var lead = Finish(0x6a7880, .35f);
            var g = Group(k, "Cami", at);
            Piece(g, P(-8, 0, -8), P(8, 9, 8), stone, 3, false, "Harim");
            Put(g, "Kasnak", Turned(new Vector2(0, 2200), new Vector2(6900, 2200), new Vector2(6900, 0)), stone, P(0, 9, 0));
            var dome = new List<Vector2>();
            for (int i = 0; i <= 12; i++) { float a = i * 90 / 12f * Mathf.Deg2Rad; dome.Add(new Vector2(6700 * Mathf.Sin(a), 5600 * Mathf.Cos(a))); }
            Put(g, "Kubbe", Turned(dome.ToArray()), lead, P(0, 11.1f, 0));
            Put(g, "Alem", Turned(new Vector2(0, 1500), new Vector2(60, 1100), new Vector2(180, 900), new Vector2(60, 700), new Vector2(240, 400), new Vector2(60, 200), new Vector2(60, 0)), Gold, P(0, 16.6f, 0));
            Put(g, "Minare", Turned(new Vector2(0, 32000), new Vector2(900, 26000), new Vector2(1000, 25800), new Vector2(760, 25800), new Vector2(760, 20800), new Vector2(1350, 20600), new Vector2(1350, 19600), new Vector2(1000, 18800), new Vector2(860, 18400), new Vector2(980, 6000), new Vector2(1500, 4000), new Vector2(1500, 0)), stone, P(-10.5f, 0, 6));
            Put(g, "Külah", Turned(new Vector2(0, 32050), new Vector2(910, 25980), new Vector2(1010, 25780)), lead, P(-10.5f, 0, 6));
            Disc(lamps, at + P(-10.5f, 20.9f, 6), 2.5f, .16f, 0xffd890, true);
        }
    }
}
