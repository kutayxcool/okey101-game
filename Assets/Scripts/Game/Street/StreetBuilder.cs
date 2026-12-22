using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Evin dışındaki mahalle. Dünya = evin yerel uzayı: ev x[-6,6] z[-4.5,4.5], ön kapı batı duvarında (x=-6).
    // Sokak Z boyunca uzanır: doğu kaldırımı x[-8,-6.1], yol x[-15,-8], batı kaldırımı x[-17,-15].
    // Kıraathane sokağın güney ucunda, ara sokağın köşesinde (batı sıra, z[-69,-54]).
    internal static class StreetBuilder
    {
        internal static Transform KiraathaneTop { get; private set; }
        const float Walk = .12f; // kaldırım üstü

        public static void Build(Transform root, HouseLayout d)
        {
            Materials();
            var world = Root(root, "Mahalle");
            var statik = Root(world, "Statik");
            var lights = Root(world, "Sokak ışıkları");
            d.StreetLamps = lights;
            var r = new System.Random(1907);

            Roads(statik);
            var live = Root(world, "Canlı");
            HouseShell(statik, live, d, r);
            EastRow(statik, r);
            WestRow(statik, r);
            Lot(statik, live, r);
            SideStreet(statik, r);
            Furniture(statik, lights, r);
            KiraathaneTop = Kiraathane.Build(world, statik, lights, d);

            d.Shots.Add(("sokak_evin_onu", new(-7.3f, 1.75f, 3.2f), new(4, 186, 0)));
            d.Shots.Add(("sokak_genel", new(-11.5f, 15, 16), new(24, 184, 0)));
            d.Shots.Add(("kiraathane_onu", new(-9.2f, 1.75f, -55.5f), new(0, 258, 0)));
            d.Shots.Add(("kiraathane_ic", new(-17.9f, 1.85f, -56.9f), new(15, 226, 0)));
            d.Shots.Add(("kiraathane_soba", new(-20.1f, 1.8f, -61.2f), new(22, 306, 0)));
            d.Shots.Add(("kiraathane_ocak", new(-19.9f, 1.8f, -64.2f), new(10, 183, 0)));
            d.Shots.Add(("mahalle_plani", new(-11.5f, 96, -32), new(90, 0, 0)));
            d.Shots.Add(("kiraathane_plani", new(-21.95f, 13.5f, -61.5f), new(90, 90, 0)));

            // Ay ışığı yalnızca dış katmana vurur; evin ve kıraathanenin içi etkilenmez.
            SetLayer(statik, Outside);
            SetLayer(statik.Find("Çiçek Kıraathanesi"), 0);
            foreach (Transform t in statik.Find("Çiçek Kıraathanesi"))
                if (t.name == "Dış sıva") t.gameObject.layer = Outside;
            SetLayer(KiraathaneTop.Find("Kıraathane binası"), Outside);
            SetLayer(d.CeilingRoot.Find("Evimizin binası"), Outside);
            // Ay batıdan doğu sırasının cephelerine, gök ışığı doğudan batı sırasına ve kıraathaneye vurur.
            foreach (var (euler, power) in new[] { (new Vector3(40, 100, 0), .42f), (new Vector3(52, 284, 0), .26f) })
            {
                var moon = Root(world, "Ay ışığı").gameObject.AddComponent<Light>();
                moon.type = LightType.Directional;
                moon.transform.rotation = Quaternion.Euler(euler);
                moon.color = new Color(.58f, .66f, .86f);
                moon.intensity = power;
                moon.shadows = LightShadows.None;
                moon.cullingMask = 1 << Outside;
                d.SkyLights.Add(moon);
            }
            StaticBatchingUtility.Combine(statik.gameObject);
        }

        internal const int Outside = 8;
        static void SetLayer(Transform t, int layer)
        {
            if (!t) return;
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        // ---------- Zemin, yol, kaldırım ----------

        static void Roads(Transform s)
        {
            Slab(s, new(-12, -.07f, -36), new(90, .1f, 150), Dirt, 4, true, "Toprak");
            // Uzun yüzeyler 16 m'lik parçalara bölünür: ileri işlemede her parça kendi yakınındaki lambaları alır.
            void Run(float x, float y, float h, float width, float z0, float z1, Material m, float tile, string name)
            {
                int n = Mathf.CeilToInt((z0 - z1) / 16);
                float step = (z0 - z1) / n;
                for (int i = 0; i < n; i++)
                    Slab(s, new(x, y, z0 - step * (i + .5f)), new(width, h, step), m, tile, true, name);
            }
            void RunX(float z, float y, float h, float depth, float x0, float x1, Material m, float tile, string name)
            {
                int n = Mathf.CeilToInt((x1 - x0) / 16);
                float step = (x1 - x0) / n;
                for (int i = 0; i < n; i++)
                    Slab(s, new(x0 + step * (i + .5f), y, z), new(step, h, depth), m, tile, true, name);
            }
            Run(-11.5f, -.03f, .06f, 7, 18, -82, Asphalt, 5, "Yol");
            RunX(-49, -.03f, .06f, 6, -50, -15, Asphalt, 5, "Ara sokak");
            Run(-7.03f, Walk / 2, Walk, 1.94f, 18, -82, Pavers, 1.2f, "Doğu kaldırımı");
            Run(-16, Walk / 2, Walk, 2, 18, -46, Pavers, 1.2f, "Batı kaldırımı");
            Run(-16, Walk / 2, Walk, 2, -52, -82, Pavers, 1.2f, "Batı kaldırımı");
            RunX(-45, Walk / 2, Walk, 2, -50, -17, Pavers, 1.2f, "Ara sokak kaldırımı");
            RunX(-53, Walk / 2, Walk, 2, -50, -17, Pavers, 1.2f, "Ara sokak kaldırımı");
            // Bordür taşları.
            Box(s, new(-8.02f, .061f, -32), new(.16f, .122f, 100), 0x9a968e);
            Box(s, new(-14.98f, .061f, -14), new(.16f, .122f, 64), 0x9a968e);
            Box(s, new(-14.98f, .061f, -67), new(.16f, .122f, 30), 0x9a968e);
            Box(s, new(-33.5f, .061f, -46.02f), new(33, .122f, .16f), 0x9a968e);
            Box(s, new(-33.5f, .061f, -51.98f), new(33, .122f, .16f), 0x9a968e);
            // Orta şerit ve yaya geçidi.
            for (float z = 17; z > -81; z -= 6)
            {
                if (z < -36 && z > -54) continue;
                Box(s, new(-11.5f, .004f, z - 1.5f), new(.12f, .006f, 3), 0xd9d3b8);
            }
            for (float x = -14.5f; x <= -8.4f; x += 1)
                Box(s, new(x, .004f, -39.5f), new(.5f, .006f, 3), 0xe2ddcc);
            // Asfalt yamaları, rögarlar, çukur ve su birikintileri.
            foreach (var (x, z) in new[] { (-11.5f, -5f), (-10.2f, -27f), (-12.8f, -63f), (-30f, -49f) })
            {
                Disc(s, new(x, .006f, z), .72f, .012f, 0x2a2b2c);
                Disc(s, new(x, .009f, z), .6f, .01f, 0x3a3b3c);
            }
            foreach (var (x, z, w) in new[] { (-9.9f, -16f, 1.3f), (-13.2f, -47.5f, 1.8f), (-12.4f, -71f, 1.1f) })
            {
                Box(s, new(x, .003f, z), new(w * 1.3f, .006f, w), 0x1c1d1f).localEulerAngles = new(0, 17, 0);
                Box(s, new(x, .007f, z), new(w, .004f, w * .7f), 0x111214).GetComponent<Renderer>().sharedMaterial = Puddle;
            }
            for (int i = 0; i < 6; i++)
                Box(s, new(-9.5f - i * 1.1f, .004f, -20 - i * 9.3f), new(1.4f, .006f, .9f + i % 3 * .4f), 0x2e2f30).localEulerAngles = new(0, i * 23, 0);
        }

        // ---------- Evimizin binası: zemin katın dış sıvası, üst katlar, ışık boşlukları ----------

        static void HouseShell(Transform s, Transform live, HouseLayout d, System.Random r)
        {
            var skin = Plaster(0xb8936e);
            void Strip(Vector3 at, Vector3 size) => Slab(s, at, size, skin, 3.2f, false, "Dış sıva");
            void Run(float wall, bool alongX, float a, float b, float lo, float hi)
            {
                var size = alongX ? new Vector3(b - a, hi - lo, .03f) : new Vector3(.03f, hi - lo, b - a);
                var at = alongX ? new Vector3((a + b) / 2, (lo + hi) / 2, wall) : new Vector3(wall, (lo + hi) / 2, (a + b) / 2);
                Strip(at, size);
            }
            const float H = 2.82f;
            // Batı (sokak) cephesi, kapı z[0.40,1.40].
            Run(-6.075f, false, -4.6f, .4f, 0, H); Run(-6.075f, false, .4f, 1.4f, 2.1f, H); Run(-6.075f, false, 1.4f, 4.6f, 0, H);
            Run(6.075f, false, -4.6f, 4.6f, 0, H);
            foreach (var (z, wins) in new[] { (-4.575f, new[] { (-3.6f, 2f), (3.7f, 1.4f) }), (4.575f, new[] { (-3.4f, 1.6f), (3.1f, 1.4f) }) })
            {
                float x = -6.1f;
                foreach (var (c, w) in wins)
                {
                    Run(z, true, x, c - w / 2, 0, H);
                    Run(z, true, c - w / 2, c + w / 2, 0, .9f);
                    Run(z, true, c - w / 2, c + w / 2, 2.2f, H);
                    Box(s, new(c, .86f, z + Mathf.Sign(z) * .1f), new(w + .14f, .06f, .2f), 0xbab3a3);
                    x = c + w / 2;
                }
                Run(z, true, x, 6.1f, 0, H);
            }
            // Kapının dış çerçevesi, saçak, kapı numarası, rutubet.
            Box(s, new(-6.11f, 2.17f, .9f), new(.08f, .12f, 1.24f), 0x6b5a48);
            Box(s, new(-6.5f, 2.45f, .9f), new(.8f, .06f, 1.5f), 0x8e8a84);
            Box(s, new(-6.11f, 1.6f, 1.72f), new(.02f, .2f, .16f), 0x2a5aa8);
            Sign(live, "7", new(-6.125f, 1.6f, 1.72f), .12f, Color.white, 90);
            Box(s, new(-6.1f, .2f, 0), new(.06f, .4f, 9.2f), 0x6e5a46);
            for (int i = 0; i < 5; i++)
                Box(s, new(-6.095f, .5f + (float)r.NextDouble() * 1.8f, -4 + i * 1.9f), new(.01f, .4f + (float)r.NextDouble() * .6f, .5f + (float)r.NextDouble() * .8f), 0x8c6c4f);
            // Üst iki kat ve çatı: tavanla birlikte kat planında gizlenir.
            Building(d.CeilingRoot, "Evimizin binası", new(-6.1f, 0, 0), -90, 9.2f, 12.2f, 3, 0xb8936e, r, Ground.Skip, H);
            // Komşu binalarla aradaki ışık boşlukları: sokaktan ve arkadan duvarla kapalı.
            foreach (float z in new[] { 5.2f, -5.2f })
            {
                Slab(s, new(-6.1f, 1.1f, z), new(.25f, 2.2f, 1.25f), Brick, 1.5f, true, "Bahçe duvarı");
                Wall(s, new(6.1f, 1.5f, z), new(.25f, 3, 1.25f), 0x6e6a62);
            }
        }

        // ---------- Doğu sıra (evin olduğu taraf), cepheler x=-6.1 ----------

        static void EastRow(Transform s, System.Random r)
        {
            Building(s, "Apartman", new(-6.1f, 0, 11.9f), -90, 12.2f, 12, 5, 0xe2d3b0, r);
            Building(s, "Apartman", new(-6.1f, 0, -10.9f), -90, 10.2f, 12, 4, 0xd9b1a3, r);
            // Bahçeli iki katlı ev: alçak bahçe duvarının arkasında.
            Building(s, "Bahçeli ev", new(-3.1f, 0, -21), -90, 10, 9, 2, 0xd7c7b0, r);
            Slab(s, new(-4.6f, .03f, -21), new(3, .06f, 10), Dirt, 2, true, "Bahçe");
            Slab(s, new(-6.15f, .55f, -18.2f), new(.25f, 1.1f, 4.4f), Brick, 1.2f, true, "Bahçe duvarı");
            Slab(s, new(-6.15f, .55f, -23.8f), new(.25f, 1.1f, 4.4f), Brick, 1.2f, true, "Bahçe duvarı");
            for (int i = 0; i < 9; i++) Box(s, new(-6.15f, .7f, -21.55f + i * .14f), new(.03f, 1.3f, .03f), Iron);
            Blocker(s, new(-6.15f, .7f, -21), new(.2f, 1.4f, 1.2f));
            Tree(s, new(-4.4f, .06f, -24.5f), r);
            Building(s, "Apartman", new(-6.1f, 0, -33), -90, 14, 12, 5, 0xb9b7b0, r, Ground.Shop);
            Building(s, "Ev", new(-6.1f, 0, -45), -90, 10, 12, 2, 0xd7b46f, r);
            Building(s, "Apartman", new(-6.1f, 0, -57.5f), -90, 15, 12, 4, 0xd9c2a7, r);
            Building(s, "Apartman", new(-6.1f, 0, -73.5f), -90, 17, 12, 5, 0xbfc4c9, r);
            // Sokağın iki ucunu kapatan binalar.
            Building(s, "Apartman", new(-12, 0, 18), 180, 36, 10, 4, 0xb9a894, r);
            Building(s, "Apartman", new(-12, 0, -82), 0, 36, 10, 5, 0xc2b59b, r);
        }

        // ---------- Batı sıra, cepheler x=-17 ----------

        static void WestRow(Transform s, System.Random r)
        {
            Building(s, "Ev", new(-17, 0, 11.5f), 90, 13, 10, 2, 0xd4c1a8, r);
            Building(s, "Ev", new(-17, 0, 0), 90, 10, 10, 2, 0xcfb79a, r);
            Building(s, "Apartman", new(-17, 0, -11), 90, 12, 10, 4, 0xbfc4c9, r);
            Building(s, "Ev", new(-17, 0, -22.5f), 90, 11, 10, 3, 0xd7c7b0, r);
            Building(s, "Apartman", new(-17, 0, -75.5f), 90, 13, 10, 4, 0xc9b8a3, r);
        }

        // ---------- Boş arsa x[-30,-17] z[-44,-28] ----------

        static void Lot(Transform s, Transform live, System.Random r)
        {
            float Next() => (float)r.NextDouble();
            Slab(s, new(-30.1f, 1.1f, -36), new(.25f, 2.2f, 16.5f), Brick, 1.5f, true, "Arka duvar");
            Slab(s, new(-28.5f, 1.1f, -27.9f), new(3.2f, 2.2f, .25f), Brick, 1.5f, true, "Yan duvar");
            // Yamuk tel çit: sokak ve ara sokak tarafı, birkaç direği eğik, bir yerinde açık.
            void Fence(Vector3 a, Vector3 b, int posts, int gapAt)
            {
                for (int i = 0; i <= posts; i++)
                {
                    var at = Vector3.Lerp(a, b, i / (float)posts);
                    var post = Box(s, at + Vector3.up * .7f, new(.06f, 1.4f, .06f), 0x5a4a3a);
                    if (i % 3 == 1) post.localEulerAngles = new(Next() * 14 - 7, 0, Next() * 14 - 7);
                    if (i == posts || i == gapAt) continue;
                    var next = Vector3.Lerp(a, b, (i + 1) / (float)posts);
                    for (int k = 0; k < 3; k++) Line(s, at + Vector3.up * (.35f + k * .4f), next + Vector3.up * (.3f + k * .42f), .012f, 0x6e6e6a);
                }
                for (int i = 0; i < posts; i++)
                    if (i != gapAt) Blocker(s, Vector3.Lerp(a, b, (i + .5f) / posts) + Vector3.up * .7f,
                        b.x == a.x ? new Vector3(.15f, 1.4f, Mathf.Abs(b.z - a.z) / posts) : new Vector3(Mathf.Abs(b.x - a.x) / posts, 1.4f, .15f));
            }
            Fence(new(-17.1f, Walk, -28.1f), new(-17.1f, Walk, -43.9f), 8, 5);
            Fence(new(-17.1f, Walk, -43.9f), new(-30, Walk, -43.9f), 6, -1);
            // Otlar, moloz, eski kanepe, lastikler, yatak.
            for (int i = 0; i < 46; i++)
            {
                float w = .25f + Next() * .5f;
                Ball(s, new(-17.6f - Next() * 12, w * .2f, -28.6f - Next() * 15), new(w, w * .55f, w), i % 3 == 0 ? 0x5a6a2e : 0x47562a);
            }
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector3(-22 - i * 2.6f, 0, -31 - i * 4.3f);
                for (int k = 0; k < 8; k++)
                    Box(s, c + new Vector3(Next() - .5f, .1f + Next() * .25f, Next() - .5f) * 1.4f, new(.2f + Next() * .3f, .15f + Next() * .2f, .2f + Next() * .3f),
                        k % 2 == 0 ? 0x8a8478 : 0x9a5a40).localEulerAngles = new(Next() * 40, Next() * 90, Next() * 40);
            }
            var sofa = Group(s, "Eski kanepe", new(-24.5f, 0, -38.5f), 24);
            Solid(sofa, new(0, .22f, 0), new(1.9f, .36f, .8f), 0x5e4a3a);
            Box(sofa, new(0, .6f, -.32f), new(1.9f, .6f, .18f), 0x6a5240).localEulerAngles = new(-14, 0, 0);
            Box(sofa, new(-.86f, .5f, 0), new(.18f, .3f, .8f), 0x5e4a3a);
            Box(sofa, new(.3f, .42f, .1f), new(.5f, .06f, .4f), 0xc9b898);
            for (int i = 0; i < 4; i++)
            {
                var t = Disc(s, new(-19.5f - (i % 2) * .4f, .1f + (i / 2) * .2f, -41.2f + (i % 2) * .3f), .7f, .2f, 0x1a1a1a);
                Disc(s, t.localPosition + Vector3.up * .002f, .38f, .202f, 0x3a3a36);
            }
            var bed = Box(s, new(-27.4f, .3f, -31.5f), new(1.9f, .18f, .9f), 0xbfae8a);
            bed.localEulerAngles = new(0, 63, 18);
            Box(s, new(-27.35f, .36f, -31.5f), new(.5f, .02f, .4f), 0x8a6a3a).localEulerAngles = new(0, 63, 18);
            var board = Group(live, "Satılık levhası", new(-17.6f, 0, -34), 90);
            Box(board, new(0, .9f, 0), new(.06f, 1.8f, .06f), 0x5a4a3a);
            Box(board, new(0, 1.75f, .04f), new(1.3f, .55f, .03f), 0xe8e2d0);
            Sign(board, "SAHİBİNDEN\nSATILIK", new(0, 1.75f, .06f), .14f, new Color(.7f, .1f, .08f), 180);
        }

        // ---------- Ara sokak (batıya), kıraathanenin kuzeyi ----------

        static void SideStreet(Transform s, System.Random r)
        {
            Building(s, "Apartman", new(-40, 0, -44), 180, 20, 10, 3, 0xd9b1a3, r);
            Building(s, "Ev", new(-36, 0, -54), 0, 18, 10, 3, 0xcfb79a, r);
            Building(s, "Apartman", new(-50, 0, -49), 90, 14, 10, 4, 0xbcb4a6, r);
        }

        // ---------- Lambalar, ağaçlar, direkler, arabalar, çöp ----------

        static void Furniture(Transform s, Transform lights, System.Random r)
        {
            foreach (float z in new[] { 14f, -16f, -44f, -72f }) StreetLamp(s, lights, new(-7.55f, Walk, z), 180, false);
            foreach (float z in new[] { -2f, -30f, -78f }) StreetLamp(s, lights, new(-15.45f, Walk, z), 0, z == -30f);
            StreetLamp(s, lights, new(-36, Walk, -44.55f), 90, false);
            foreach (float z in new[] { -9f, -30f, -60f }) Tree(s, new(-7.25f, Walk, z), r);
            foreach (float z in new[] { 10f, -12f, -66f }) Tree(s, new(-15.75f, Walk, z), r);
            float[] poles = { 14, -16, -42, -72 };
            for (int i = 0; i < poles.Length; i++)
            {
                Pole(s, new(-15.3f, Walk, poles[i]));
                if (i > 0) foreach (float side in new[] { -.55f, .55f })
                    Wire(s, new(-15.3f, 7.74f, poles[i - 1] + side), new(-15.3f, 7.74f, poles[i] + side), .7f);
                Wire(s, new(-15.3f, 7.6f, poles[i]), new(-6.25f, 6.1f, poles[i] - 1.5f), .5f);
            }
            Car(s, new(-9.0f, 0, 8), 90, 0x9c3a32, 0, r);
            Car(s, new(-9.0f, 0, -12), 90, 0xd8d6cc, 1, r);
            Car(s, new(-9.0f, 0, -35), 90, 0x3b6390, 0, r);
            Car(s, new(-9.0f, 0, -63), 90, 0xc9b48a, 1, r);
            Car(s, new(-14.0f, 0, -8), -90, 0x4a6a4a, 0, r);
            Car(s, new(-14.0f, 0, -22), -90, 0xd9b23a, 3, r);
            Car(s, new(-14.0f, 0, -77), -90, 0x777777, 2, r);
            Container(s, new(-14.3f, 0, -33.2f), 90, r);
            Litter(s, new(-7.05f, 0, -32), new(1.5f, 98), 70, r, Walk);
            Litter(s, new(-16, 0, -30), new(1.5f, 96), 70, r, Walk);
            Litter(s, new(-11.5f, 0, -32), new(6, 98), 30, r, 0);
        }
    }
}
