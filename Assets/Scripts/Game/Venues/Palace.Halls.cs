using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Sarayın sabit bölümleri: asma kat ve ikiz merdiven, kubbe, yakamoz havuzu, vezne, kamera odası, bar, sahne, VIP kanat.
    internal sealed partial class Palace
    {
        const float StairFoot = -13.2f, StairIn = 7.7f, StairOut = 9.85f;

        static void Swap(Transform g, Material from, Material to)
        {
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == from) r.sharedMaterial = to;
        }

        void Rail(Transform p, Vector3 a, Vector3 b)
        {
            var g = Root(p, "Korkuluk");
            Balustrade(g, a, b);
            Swap(g, Gold, RoseGold);
        }

        // ---------- Asma kat ----------

        void Balcony()
        {
            var slab = Finish(0x8a8478, .1f);
            foreach (int s in new[] { -1, 1 }) Floor(core, Mathf.Min(s * Edge, s * (Side + Skin)), Mathf.Max(s * Edge, s * (Side + Skin)), Back - Skin, -.27f, Up - .035f, Up - Low - .07f, slab, 2, "Asma kat");
            Floor(core, -Edge, Edge, Bridge, -.27f, Up - .035f, Up - Low - .07f, slab, 2, "Köprü");
            // Kenar: mermer alın, gül altını silmeler ve altında mavi ışık şeridi.
            void Fascia(bool alongX, float at, float dir, float a, float b)
            {
                void Strip(float y0, float y1, float proud, Material m)
                {
                    float lo = Mathf.Min(at, at + dir * proud), hi = Mathf.Max(at, at + dir * proud);
                    for (float s = a; s < b - .01f; s += 4) { float e = Mathf.Min(b, s + 4); StreetKit.Piece(core, alongX ? P(s, y0, lo) : P(lo, y0, s), alongX ? P(e, y1, hi) : P(hi, y1, e), m, 2.4f, false, "Alın"); }
                }
                Strip(Low - .06f, Up + .02f, .05f, Finish(0xece6dc, .72f));
                Strip(Low - .10f, Low - .02f, .11f, RoseGold);
                Strip(Up - .05f, Up + .05f, .13f, RoseGold);
                Strip(Low - .125f, Low - .10f, .07f, Shapes.Paint(0x7fb4ff, true));
                // Alında deniz kabuğu rozetleri.
                for (float s = a + 1.2f; s < b - .6f; s += 2.65f)
                {
                    var r = Group(core, "Rozet", alongX ? P(s, (Low + Up) / 2, at + dir * .055f) : P(at + dir * .055f, (Low + Up) / 2, s), alongX ? (dir > 0 ? 0 : 180) : dir * 90);
                    for (int i = -2; i <= 2; i++) Soft(r, Quaternion.Euler(0, 0, -i * 30) * P(0, .055f, .008f), P(.035f, .10f, .02f), .008f, RoseGold).localRotation = Quaternion.Euler(0, 0, -i * 30);
                }
            }
            foreach (int s in new[] { -1, 1 }) Fascia(false, s * Edge, -s, Back, Bridge);
            Fascia(true, Bridge, -1, -Edge, Edge);
            foreach (int s in new[] { -1, 1 })
            {
                // Korkuluk sütunların arasında kesintisizdir; yalnız merdiven başı açık kalır.
                float from = Back + .05f;
                foreach (float z in new[] { DecorPlan.HousePillars[3], DecorPlan.HousePillars[2], DecorPlan.HousePillars[1], DecorPlan.HousePillars[0], Bridge })
                {
                    Rail(core, P(s * (Edge - .02f), Up, from), P(s * (Edge - .02f), Up, z == Bridge ? Bridge : z - .36f));
                    from = z + .36f;
                }
                if (Gallery)
                {
                    Rail(core, P(s * (Edge - .02f), Up, Bridge), P(s * (StairOut + .05f), Up, Bridge));
                    Rail(core, P(s * (StairIn - .05f), Up, Bridge), P(0, Up, Bridge));
                    Flight(s);
                }
                else Rail(core, P(s * (Edge - .02f), Up, Bridge), P(0, Up, Bridge));
            }
        }

        // İkiz merdivenin bir kolu: havuzun yanından girişin üstündeki köprüye.
        void Flight(int s)
        {
            float x0 = Mathf.Min(s * StairIn, s * StairOut), x1 = Mathf.Max(s * StairIn, s * StairOut);
            const int N = 27;
            var marble = Finish(0xece6dc, .72f);
            Stairs(core, x0, x1, StairFoot, 0, Bridge, Up, N, marble, marble);
            float run = (Bridge - StairFoot) / N, rise = Up / N;
            // Ortada halı, basamak burunlarında metal çubuk.
            for (int i = 0; i < N; i++)
            {
                float z = StairFoot + run * i, y = rise * (i + 1);
                StreetKit.Piece(core, P(x0 + .28f, y - .02f, z - .022f), P(x1 - .28f, y + .008f, z + run + .010f), Carpet, 1.4f, false, "Merdiven halısı");
                StreetKit.Piece(core, P(x0 + .28f, y - rise, z - .024f), P(x1 - .28f, y - .01f, z - .008f), Carpet, 1.4f, false, "Merdiven halısı");
                if (i > 0) Block(core, P((x0 + x1) / 2, y - rise + .018f, z - .032f), P(x1 - x0 - .44f, .016f, .016f), RoseGold, 0);
            }
            foreach (float x in new[] { x0 - .10f, x1 })
            {
                var t = Put(core, "Yan", Prism(new Vector2[] { new(StairFoot - .05f, 0), new(Bridge, 0), new(Bridge, Up + .06f), new(StairFoot - .05f, .14f) }, .10f, 2.4f), marble, P(x, 0, 0));
                t.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                t.gameObject.AddComponent<MeshCollider>();
                foreach (int d in new[] { -1, 1 }) Dado(P(d < 0 ? x : x + .10f, 0, 0), d);
                var rail = Put(core, "Yan silmesi", Prism(new Vector2[] { new(StairFoot - .07f, .05f), new(Bridge, Up - .02f), new(Bridge, Up + .08f), new(StairFoot - .07f, .15f) }, .14f), RoseGold, P(x - .02f, 0, 0));
                rail.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                Rail(core, P(x + .05f, .14f, StairFoot), P(x + .05f, Up + .08f, Bridge));
                Ball(core, P(x + .05f, 1.34f, StairFoot), Vector3.one * .24f, 0xfff0dc, true);
            }
        }

        // Merdivenin yan yüzü: basamakla yükselen üç çerçeve, içlerinde koyu lake ve deniz kabuğu.
        void Dado(Vector3 at, int side)
        {
            float Rise(float z) => Up * (z - StairFoot) / (Bridge - StairFoot);
            var g = Root(core, "Merdiven panosu", at);
            foreach (var (z0, z1) in new[] { (StairFoot + 2.1f, StairFoot + 4.0f), (StairFoot + 4.3f, StairFoot + 6.4f), (StairFoot + 6.7f, Bridge - .3f) })
            {
                float lo = .34f, a = Rise(z0) - .42f, b = Rise(z1) - .42f, x = side * .012f;
                var face = Put(g, "Pano", Prism(new Vector2[] { new(z0, lo), new(z1, lo), new(z1, b), new(z0, a) }, .012f), Lacquer, P(side < 0 ? -.012f : 0, 0, 0));
                face.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                Put(g, "Çerçeve", Tube(new[] { P(x, lo, z0), P(x, lo, z1), P(x, b, z1), P(x, a, z0) }, .026f, 6, true), RoseGold);
                Put(g, "İç çerçeve", Tube(new[] { P(x, lo + .10f, z0 + .10f), P(x, lo + .10f, z1 - .10f), P(x, b - .14f, z1 - .10f), P(x, a - .06f, z0 + .10f) }, .010f, 5, true), RoseGold);
                Shell(g, P(x, lo + .28f + (a - lo) * .22f, (z0 + z1) / 2 + .1f), side * 90, .9f + (a - lo) * .22f);
            }
        }

        // ---------- Kubbe ----------

        static Material sky;
        // Kubbenin içi: gece göğü, gül altını çizgilerle birleştirilmiş takımyıldızlar, Samanyolu.
        static Material Sky
        {
            get
            {
                if (sky) return sky;
                const int N = 1024;
                var r = new System.Random(1907);
                var stars = new List<(float x, float y, float s)>();
                for (int i = 0; i < 520; i++) stars.Add(((float)r.NextDouble(), (float)r.NextDouble(), .5f + (float)r.NextDouble() * 1.1f));
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = x / (float)N - .5f, v = y / (float)N - .5f, d = Mathf.Sqrt(u * u + v * v) * 2;
                        float milk = Mathf.Exp(-Mathf.Pow((u * .8f + v * .6f + .05f * Mathf.Sin(u * 9)) * 7, 2)) * (.45f + .55f * Mathf.PerlinNoise(x * .02f, y * .02f));
                        px[y * N + x] = Color.Lerp(new Color(.030f, .055f, .19f), new Color(.075f, .13f, .36f), d) + new Color(.16f, .17f, .24f) * milk;
                    }
                void Dot(float cx, float cy, float rad, Color c)
                {
                    for (int y = Mathf.Max(0, (int)(cy - rad * 3)); y < Mathf.Min(N, cy + rad * 3); y++)
                        for (int x = Mathf.Max(0, (int)(cx - rad * 3)); x < Mathf.Min(N, cx + rad * 3); x++)
                        {
                            float q = ((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (rad * rad);
                            px[y * N + x] = Color.Lerp(px[y * N + x], c, Mathf.Clamp01(Mathf.Exp(-q * 1.2f) * 1.2f));
                        }
                }
                foreach (var (x, y, s) in stars) Dot(x * N, y * N, s, new Color(.95f, .95f, 1));
                // Büyük ayı, kraliçe, avcı, kuğu ve çapa: burunun denizcileri için.
                var figures = new[]
                {
                    new Vector2[] { new(-.31f, .10f), new(-.24f, .14f), new(-.17f, .13f), new(-.11f, .10f), new(-.10f, .02f), new(-.02f, .01f), new(0, .10f), new(-.11f, .10f) },
                    new Vector2[] { new(.10f, .30f), new(.16f, .24f), new(.21f, .31f), new(.28f, .25f), new(.33f, .30f) },
                    new Vector2[] { new(.16f, -.06f), new(.22f, -.14f), new(.27f, -.05f), new(.24f, -.16f), new(.30f, -.27f), new(.21f, -.18f), new(.15f, -.29f), new(.22f, -.14f) },
                    new Vector2[] { new(-.12f, -.36f), new(-.10f, -.24f), new(-.08f, -.12f), new(-.10f, -.24f), new(-.22f, -.21f), new(-.10f, -.24f), new(.02f, -.27f) },
                    new Vector2[] { new(-.36f, -.10f), new(-.34f, -.02f), new(-.33f, -.12f), new(-.38f, -.17f), new(-.33f, -.12f), new(-.27f, -.15f) },
                };
                var rose = new Color(.98f, .72f, .54f);
                foreach (var f in figures)
                    for (int i = 0; i < f.Length; i++)
                    {
                        Vector2 a = (f[i] + new Vector2(.5f, .5f)) * N;
                        if (i > 0)
                        {
                            Vector2 b = (f[i - 1] + new Vector2(.5f, .5f)) * N;
                            int n = Mathf.CeilToInt((a - b).magnitude * 1.6f);
                            for (int k = 0; k <= n; k++) Dot(Mathf.Lerp(a.x, b.x, k / (float)n), Mathf.Lerp(a.y, b.y, k / (float)n), .85f, rose * .72f);
                        }
                        Dot(a.x, a.y, 3.6f, new Color(1, .93f, .82f));
                    }
                var t = new Texture2D(N, N, TextureFormat.RGB24, true) { name = "Kubbe göğü", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                t.SetPixels(px);
                t.Apply(true, true);
                sky = new Material(Bootstrap.Current.unlit) { name = "Kubbe göğü" };
                sky.SetTexture("_BaseMap", t);
                sky.SetColor("_BaseColor", Color.white);
                return sky;
            }
        }

        void Dome()
        {
            const float Drum = High + 1.1f, Rise = 4.6f;
            Vector3 At(float deg, float up) => Heart + P(0, Drum, 0) + Quaternion.Euler(0, deg, 0) * P(0, Mathf.Sin(up * Mathf.Deg2Rad) * Rise, Mathf.Cos(up * Mathf.Deg2Rad) * Hole);
            // Kasnak: mermer halka, pencere gibi ışıyan gözler.
            var marble = Finish(0xece6dc, .72f);
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f, b = a + 7.5f;
                var v = new List<Vector3> { Heart + P(0, High, 0) + Quaternion.Euler(0, a, 0) * P(0, 0, Hole), Heart + P(0, High, 0) + Quaternion.Euler(0, b, 0) * P(0, 0, Hole), At(b, 0), At(a, 0) };
                var m = new Mesh { name = "Kasnak" };
                m.SetVertices(v); m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                Put(core, "Kasnak", m, marble);
                if (i % 2 != 0) continue;
                var w = Group(core, "Kasnak gözü", Heart + P(0, High + .55f, 0) + Quaternion.Euler(0, a, 0) * P(0, 0, Hole - .03f), a + 180);
                Soft(w, P(0, 0, 0), P(.44f, .74f, .05f), .02f, RoseGold);
                Soft(w, P(0, 0, .018f), P(.32f, .62f, .04f), .015f, Shapes.Paint(0x9cc4ff, true));
            }
            // Göğün kabuğu: doku yukarıdan izdüşümle serilir.
            for (int i = 0; i < 24; i++)
            {
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int j = 0; j <= 12; j++)
                    foreach (float a in new[] { i * 15f, i * 15f + 15 })
                    {
                        float up = j * 7.5f, reach = 1 - up / 90f;
                        v.Add(At(a, up));
                        var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        uv.Add(new(.5f + d.x * reach * .5f, .5f + d.z * reach * .5f));
                        if (j == 0 || a == i * 15f) continue;
                        int k = v.Count - 4;
                        t.AddRange(new[] { k, k + 2, k + 3, k, k + 3, k + 1 });
                    }
                var m = new Mesh { name = "Gök kabuğu" };
                m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                Put(core, "Gök kabuğu", m, Sky);
                // Kaburgalar.
                if (i % 2 != 0) continue;
                var rib = new List<Vector3>();
                for (int j = 0; j <= 10; j++) rib.Add(At(i * 15, j * 8.6f) + Vector3.down * .02f);
                Put(core, "Kaburga", Tube(rib, .05f, 6), RoseGold);
            }
            foreach (var (y, r, w) in new[] { (High - .02f, Hole + .04f, .13f), (Drum, Hole - .02f, .08f) }) Put(core, "Halka", Tube(RiskRich.Hoop(P(Heart.x, y, Heart.z), r), w, 8, true), RoseGold);
            var crown = Heart + P(0, Drum + Rise, 0);
            Put(core, "Göbek", Turned(new Vector2(0, 0), new Vector2(720, 0), new Vector2(700, -70), new Vector2(420, -140), new Vector2(330, -260), new Vector2(120, -330), new Vector2(0, -340)), RoseGold, crown);
            Cascade(crown + Vector3.down * .3f);
        }

        static Mesh drop;
        // Kristal şelale: üç halkadan süzülen dizi dizi damla.
        void Cascade(Vector3 top)
        {
            drop = drop ? drop : Turned(new Vector2(0, 60), new Vector2(16, 34), new Vector2(26, 0), new Vector2(15, -30), new Vector2(0, -52));
            var g = Root(core, "Kristal şelale");
            var clear = Finish(0xe8f0ff, .97f, .1f);
            var spark = Shapes.Paint(0xfff2dc, true);
            Put(g, "Mil", Tube(new[] { top, P(top.x, 7.0f, top.z) }, .035f, 8), RoseGold);
            foreach (var (r, y, n, len) in new[] { (2.35f, 11.6f, 48, 9), (1.75f, 10.2f, 40, 9), (1.15f, 8.8f, 30, 9), (.55f, 7.6f, 16, 7) })
            {
                var c = P(top.x, y, top.z);
                Put(g, "Halka", Tube(RiskRich.Hoop(c, r, 48), .045f, 8, true), RoseGold);
                for (int i = 0; i < 6; i++) Put(g, "Kol", Tube(new[] { c, c + Quaternion.Euler(0, i * 60, 0) * P(0, 0, r) }, .018f, 6), RoseGold);
                for (int i = 0; i < n; i++)
                {
                    var at = c + Quaternion.Euler(0, i * 360f / n, 0) * P(0, 0, r);
                    int beads = len - i % 3 * 2;
                    for (int j = 0; j < beads; j++) Put(g, "Damla", drop, (i + j * 2) % 5 == 0 ? spark : clear, at + Vector3.down * (.08f + j * .135f)).localScale = Vector3.one * (j == beads - 1 ? 1.5f : 1);
                }
                for (int i = 0; i < 12; i++) Ball(g, c + Quaternion.Euler(0, i * 30 + 15, 0) * P(0, .10f, r), P(.07f, .12f, .07f), 0xfff0d4, true);
            }
            Ball(g, P(top.x, 6.55f, top.z), Vector3.one * .34f, 0xffffff).GetComponent<Renderer>().sharedMaterial = clear;
            Lamp(core, P(top.x, 8.2f, top.z), 34, new Color(1, .90f, .76f), 17).name = "Kubbe ışığı";
        }

        // ---------- Yakamoz havuzu ----------

        internal Transform Pearl3 { get; private set; }
        void Pool()
        {
            var g = Group(core, "Yakamoz havuzu", Heart);
            Put(g, "Kenar", Turned(new Vector2(1720, 420), new Vector2(1980, 420), new Vector2(2010, 390), new Vector2(1960, 330), new Vector2(1960, 90), new Vector2(2060, 60), new Vector2(2060, 0), new Vector2(1720, 0)), Finish(0xece6dc, .78f));
            Put(g, "Kenar silmesi", Tube(RiskRich.Hoop(P(0, .40f, 0), 1.97f, 64), .028f, 8, true), RoseGold);
            Put(g, "İç kenar", Turned(new Vector2(1720, 0), new Vector2(1720, 420)), Finish(0x1c4a86, .6f));
            // Su: koyu mavi, içten ışıyan yakamoz halkaları.
            Put(g, "Su", Turned(new Vector2(0, 330), new Vector2(1730, 330)), Finish(0x0c2a5c, .98f, .1f));
            foreach (var (r, w, c) in new[] { (1.52f, .012f, 0x5a9cff), (1.18f, .010f, 0x7fc4ff), (.86f, .009f, 0xbfe6ff) }) Put(g, "Yakamoz", Tube(RiskRich.Hoop(P(0, .331f, 0), r, 56), w, 5, true), Shapes.Paint(c, true));
            // Dalga biçimli taşıyıcının üstünde dev inci.
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0, i * 72, 0);
                Put(g, "Dalga", Tube(Smooth(8, q * P(0, .30f, .72f), q * P(.10f, .62f, .60f), q * P(-.06f, .98f, .44f), q * P(-.30f, 1.22f, .34f), q * P(-.40f, 1.12f, .44f)), .045f, 8), RoseGold);
            }
            Pearl3 = Root(g, "İnci", P(0, 1.46f, 0));
            Ball(Pearl3, default, Vector3.one * .92f, 0xfff6ee, true).GetComponent<Renderer>().sharedMaterial = Shapes.Paint(0xf6ecff, true);
            // İnce su yayları.
            for (int i = 0; i < 12; i++)
            {
                var q = Quaternion.Euler(0, i * 30, 0);
                Put(g, "Su yayı", Tube(Smooth(6, q * P(0, .34f, 1.62f), q * P(0, .92f, 1.36f), q * P(0, 1.02f, 1.12f), q * P(0, .34f, .74f)), .008f, 5), Shapes.Paint(0xcfe6ff, true));
            }
            StreetKit.Blocker(g, P(0, .5f, 0), P(2.9f, 1, 2.9f));
            foreach (int s in new[] { -1, 1 }) { var b = Root(g, "Engel", P(0, .5f, 0)); b.localRotation = Quaternion.Euler(0, 45, 0); b.gameObject.AddComponent<BoxCollider>().size = P(2.9f, 1, 2.9f); if (s > 0) break; }
            Lamp(g, P(0, 2.6f, 0), 6, new Color(.62f, .78f, 1), 6.5f).name = "Havuz ışığı";
        }

        // ---------- Vezne ----------

        internal const float RoomFront = -5.0f, RoomEdge = 10.4f;
        internal static readonly Vector3 Teller = new(14.4f, 0, -4.0f), VaultAt = new(16.1f, 0, -1.5f);
        internal Transform VaultDoor { get; private set; }
        internal Transform AlarmButton { get; private set; }

        // Ön köşedeki oda: duvarı ve köşesi mermer, üstü silmeli.
        void Room(int s, string title, float from, float to, float sill, float head)
        {
            float x0 = Mathf.Min(s * RoomEdge, s * Side), x1 = Mathf.Max(s * RoomEdge, s * Side);
            var stone = Finish(0xece6dc, .72f);
            Wall(core, true, RoomFront, x0, x1, 0, Low, .16f, stone, 2.4f, title, (from, to, sill, head));
            Wall(core, false, s * RoomEdge, RoomFront + .08f, Inner, 0, Low, .16f, stone, 2.4f, title, (-2.6f, -1.5f, 0f, 2.35f));
            foreach (float z in new[] { -2.65f, -1.45f }) Soft(core, P(s * RoomEdge, 1.2f, z), P(.24f, 2.4f, .10f), .02f, RoseGold);
            Soft(core, P(s * RoomEdge, 2.40f, -2.05f), P(.24f, .10f, 1.30f), .02f, RoseGold);
            foreach (var (y, h, d) in new[] { (.11f, .22f, .22f), (Low - .16f, .08f, .24f), (Low - .05f, .10f, .32f) })
            {
                Soft(core, P((x0 + x1) / 2, y, RoomFront), P(x1 - x0, h, d), .02f, y < 1 ? Lacquer : RoseGold);
                if (y > 1) Soft(core, P(s * RoomEdge, y, (RoomFront + Inner) / 2), P(d, h, Inner - RoomFront), .02f, RoseGold);
            }
            var g = Group(core, title, P((x0 + x1) / 2, 3.72f, RoomFront - .09f), 180);
            Soft(g, P(0, 0, .02f), P(4.2f, .62f, .08f), .03f, Lacquer);
            foreach (int k in new[] { -1, 1 }) Soft(g, P(0, k * .31f, .03f), P(4.3f, .05f, .10f), .015f, RoseGold);
            StreetKit.Sign(g, title, P(0, 0, .068f), .34f, new Color(1, .84f, .66f), 180);
            Lamp(core, P((x0 + x1) / 2, 3.5f, -2.4f), 4.4f, new Color(1, .90f, .74f), 6);
        }

        void Cage()
        {
            Room(1, "V E Z N E", 11.2f, 16.4f, 1.12f, 3.1f);
            var g = Root(core, "Vezne");
            Soft(g, P(13.8f, 1.10f, RoomFront), P(5.5f, .08f, .74f), .02f, Lacquer, "Tezgâh");
            Put(g, "Tezgâh kenarı", Tube(new[] { P(11.1f, 1.10f, RoomFront - .38f), P(16.5f, 1.10f, RoomFront - .38f) }, .024f, 8), RoseGold);
            // Üç gişe: ince parmaklık, ortada para penceresi.
            for (int i = 0; i < 3; i++)
            {
                float x = 12.07f + i * 1.73f;
                foreach (float e in new[] { -.86f, .86f }) Soft(g, P(x + e, 2.1f, RoomFront), P(.07f, 1.96f, .10f), .02f, RoseGold);
                for (int k = -5; k <= 5; k++) Disc(g, P(x + k * .15f, k is > -3 and < 3 ? 2.42f : 2.12f, RoomFront), .016f, k is > -3 and < 3 ? 1.32f : 1.94f, Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
                Put(g, "Kemer", Tube(Arc(Vector3.zero, .40f, -90, 90, 14), .016f, 6), RoseGold, P(x, 1.76f, RoomFront)).localRotation = Quaternion.Euler(-90, 0, 0);
                Soft(g, P(x, 1.152f, RoomFront - .05f), P(.46f, .012f, .34f), .005f, Finish(0x2a3a66, .3f), "Para tepsisi");
                foreach (var (dx, c, n) in new[] { (-.55f, 0x7c1018, 9), (-.47f, 0x1f3f7a, 6), (.52f, 0xb8892f, 11) }) for (int k = 0; k < n; k++) HouseArt.Put(g, HouseArt.Of(V), V.Branded ? HouseArt.Tone(V.Look, n) : c, P(x + dx, 1.145f + k * .0065f, RoomFront + .16f), .052f, .0063f, k * 37 % 360);
            }
            // İçeride: çelik kasa kapısı, para sayma masası, fiş dolabı.
            var steel = Finish(0x9aa2ac, .82f, .5f);
            Soft(g, P(16.86f, 1.35f, VaultAt.z), P(.24f, 2.5f, 2.3f), .03f, Finish(0x5a626c, .7f, .5f), "Kasa duvarı");
            var vault = Group(core, "Kasa kapısı", P(16.72f, 1.30f, VaultAt.z), -90);
            Moving.Add(VaultDoor = vault);
            float big = V.HasGear(VenueGear.Vault) ? 1 : .62f;
            Disc(vault, P(0, 0, .06f), 1.9f * big, .10f, 0x9aa2ac).GetComponent<Renderer>().sharedMaterial = steel;
            foreach (Transform t in vault) t.localEulerAngles = P(90, 0, 0);
            Put(vault, "Halka", Tube(RiskRich.Hoop(Vector3.zero, .90f * big, 40), .035f, 8, true), RoseGold, P(0, 0, .11f)).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 12; i++) Ball(vault, Quaternion.Euler(0, 0, i * 30) * P(0, .78f * big, 0) + P(0, 0, .115f), Vector3.one * .06f, 0xc8ccd4).GetComponent<Renderer>().sharedMaterial = steel;
            var wheel = Root(vault, "Çark", P(0, 0, .19f));
            Put(wheel, "Simit", Tube(RiskRich.Hoop(Vector3.zero, .26f, 28), .020f, 8, true), RoseGold).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 5; i++) Put(wheel, "Kol", Tube(new[] { Vector3.zero, Quaternion.Euler(0, 0, i * 72) * P(0, .34f, 0) }, .014f, 6), RoseGold);
            Moving.Add(wheel);
            VaultWheel = wheel;
            Soft(g, P(12.4f, .40f, -1.0f), P(2.4f, .80f, .74f), .03f, Lacquer, "Sayma masası");
            Soft(g, P(12.4f, .82f, -1.0f), P(2.5f, .05f, .84f), .015f, Finish(0x2a1a12, .6f));
            for (int i = 0; i < 14; i++) Soft(g, P(11.55f + i % 7 * .20f, .862f + i / 7 * .035f, -1.05f), P(.16f, .032f, .075f), .004f, Finish(i % 3 == 0 ? 0x6a8a58 : i % 3 == 1 ? 0x7a9468 : 0x5a7a50, .2f), "Deste");
            Soft(g, P(13.3f, .94f, -1.0f), P(.30f, .22f, .26f), .03f, Finish(0xd8dce0, .5f), "Sayma makinesi");
            StreetKit.Blocker(g, P(12.4f, .5f, -1.0f), P(2.5f, 1, .84f));
            // Tezgâhın iç yüzünde sessiz alarm.
            var alarm = Group(core, "Alarm", P(15.55f, 1.0f, RoomFront + .10f));
            Moving.Add(AlarmButton = alarm);
            Soft(alarm, P(0, 0, .015f), P(.16f, .16f, .03f), .01f, Finish(0x24262c, .4f));
            var cap = Disc(alarm, P(0, 0, .045f), .09f, .035f, 0xd01820);
            cap.localEulerAngles = P(90, 0, 0);
            StreetKit.Sign(alarm, "ALARM", P(0, .11f, .02f), .035f, new Color(1, .5f, .4f), 180);
        }
        internal Transform VaultWheel { get; private set; }

        // ---------- Kamera odası ----------

        internal static readonly Vector3 Desk = new(-14.4f, 0, -2.6f);
        internal Renderer Wallboard { get; private set; }
        internal Transform Console { get; private set; }

        void Booth()
        {
            Room(-1, "G Ü V E N L İ K", -15.8f, -11.6f, 1.35f, 2.7f);
            var g = Root(core, "Kamera odası");
            // Dışarıdan bakınca içini göstermeyen koyu cam.
            StreetKit.Piece(g, P(-15.8f, 1.35f, RoomFront - .02f), P(-11.6f, 2.7f, RoomFront + .02f), Finish(0x0a1020, .97f), 2, false, "Koyu cam");
            foreach (float x in new[] { -15.8f, -13.7f, -11.6f }) Soft(g, P(x, 2.02f, RoomFront), P(.06f, 1.42f, .12f), .015f, RoseGold);
            bool ready = V.HasGear(VenueGear.Cameras);
            var board = Group(g, "Ekran duvarı", P(Desk.x, 0, Inner - .08f), 180);
            Soft(board, P(0, 1.95f, .03f), P(4.9f, 2.0f, .10f), .02f, Finish(0x14161c, .5f), "Pano");
            if (!ready)
            {
                StreetKit.Sign(board, "KAMERA SİSTEMİ KURULMADI", P(0, 1.95f, .09f), .15f, new Color(.62f, .66f, .74f), 180);
                for (int i = 0; i < 5; i++) Soft(g, P(-16.1f + i * .7f, .22f + i % 2 * .05f, -4.3f), P(.56f, .44f + i % 2 * .1f, .5f), .01f, Finish(0xa8844e, .15f), "Koli");
                return;
            }
            // Ortada canlı büyük ekran; iki yanında küçük monitörler.
            var screen = Soft(board, P(0, 1.95f, .085f), P(2.35f, 1.38f, .05f), .02f, Finish(0x08090c, .5f), "Çerçeve");
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(face.GetComponent<Collider>());
            face.name = "Canlı görüntü";
            face.transform.SetParent(board, false);
            face.transform.localPosition = P(0, 1.95f, .114f);
            face.transform.localRotation = Quaternion.Euler(0, 180, 0);
            face.transform.localScale = P(2.24f, 1.26f, 1);
            Moving.Add(face.transform);
            Wallboard = face.GetComponent<Renderer>();
            for (int i = 0; i < 8; i++)
            {
                int s = i % 2 * 2 - 1;
                var at = P(s * (1.45f + i / 2 % 2 * .58f + .12f), 2.28f - i / 4 * .66f, .085f);
                Soft(board, at, P(.53f, .60f, .05f), .015f, Finish(0x08090c, .5f));
                Soft(board, at + P(0, 0, .024f), P(.47f, .52f, .01f), .004f, Shapes.Paint(new[] { 0x1c3a5a, 0x24466a, 0x183250, 0x2a4c70 }[i % 4], true));
                // Ekranlarda tepeden masa çizgileri.
                Soft(board, at + P(0, -.04f, .030f), P(.26f, .13f, .004f), .002f, Shapes.Paint(i % 3 == 0 ? 0x4a86b0 : 0x3a7a94, true));
                for (int k = -1; k <= 1; k++) Ball(board, at + P(k * .10f, -.17f, .032f), P(.035f, .035f, .006f), 0x8ab8d0, true);
            }
            Console = Group(core, "Kamera masası", Desk);
            Soft(Console, P(0, .74f, .55f), P(3.4f, .06f, .80f), .02f, Lacquer, "Masa");
            foreach (int s in new[] { -1, 1 }) Soft(Console, P(s * 1.5f, .37f, .60f), P(.10f, .74f, .66f), .02f, Lacquer);
            Soft(Console, P(0, .80f, .42f), P(1.0f, .035f, .30f), .01f, Finish(0x24262c, .4f), "Klavye");
            for (int i = 0; i < 24; i++) Block(Console, P(-.42f + i % 12 * .076f, .823f, .36f + i / 12 * .10f), P(.055f, .012f, .07f), Finish(i % 7 == 0 ? 0xc04030 : 0x4a4e58, .4f), 0);
            Disc(Console, P(.72f, .80f, .42f), .10f, .06f, 0x24262c);
            Disc(Console, P(.72f, .88f, .42f), .022f, .12f, 0x24262c);
            Ball(Console, P(.72f, .95f, .42f), Vector3.one * .045f, 0xc04030);
            StreetKit.Blocker(Console, P(0, .5f, .60f), P(3.4f, 1, .76f));
            Lamp(core, P(Desk.x, 2.0f, -1.4f), 2.2f, new Color(.55f, .74f, 1), 4);
        }

        // ---------- Bar ----------

        internal static readonly Vector3 Barman = new(15.75f, 0, -13.6f);
        void Cocktails()
        {
            var g = Root(core, "Bar");
            const float X = 14.35f, Z0 = -19.0f, Z1 = -8.8f;
            var marble = Finish(0xece6dc, .78f);
            float mid = (Z0 + Z1) / 2, len = Z1 - Z0;
            Soft(g, P(X, .53f, mid), P(.56f, 1.06f, len), .03f, Lacquer, "Bar");
            int n = Mathf.RoundToInt(len / .68f);
            for (int i = 0; i < n; i++)
            {
                float z = Z0 + (i + .5f) * len / n;
                Shell(g, P(X - .285f, .36f, z), -90, .82f);
                Soft(g, P(X - .29f, .53f, z + len / n / 2), P(.04f, .96f, .045f), .01f, RoseGold);
            }
            Soft(g, P(X - .04f, 1.10f, mid), P(.82f, .07f, len + .12f), .02f, marble, "Bar üstü");
            Put(g, "Bar kenarı", Tube(new[] { P(X - .46f, 1.09f, Z0), P(X - .46f, 1.09f, Z1) }, .026f, 8), RoseGold);
            Put(g, "Ayak borusu", Tube(new[] { P(X - .46f, .22f, Z0 + .1f), P(X - .46f, .22f, Z1 - .1f) }, .024f, 8), RoseGold);
            StreetKit.Blocker(g, P(X, .6f, mid), P(.86f, 1.2f, len + .1f));
            foreach (float z in new[] { Z0 + .06f, Z1 - .06f }) { Soft(g, P(15.75f, .53f, z), P(2.4f, 1.06f, .12f), .02f, Lacquer); StreetKit.Blocker(g, P(15.75f, .6f, z), P(2.4f, 1.2f, .14f)); }
            foreach (float z in new[] { -16.4f, -11.4f }) { var b = Root(g, "Raf yeri"); RiskRich.Bottles(b, P(Side - .03f, 0, z), 4.5f, -90); Swap(b, Gold, RoseGold); }
            for (int i = 0; i < 9; i++) SalonChair(g, P(X - .92f, 0, Z0 + .75f + i * 1.09f), 90, .68f, 0x24407a);
            foreach (float z in new[] { Z0 + 1.4f, mid, Z1 - 1.4f }) { var b = Root(g, "Sarkıt"); Pendant(b, P(X - .05f, Low, z), 1.55f, 0x24407a); Swap(b, Gold, RoseGold); }
            for (int i = 0; i < 7; i++)
            {
                float z = Z0 + .9f + i * 1.45f;
                int tone = new[] { 0xd8a030, 0x4a8ad8, 0xc03050, 0xe8e2d0, 0x3aa87a }[i % 5];
                Disc(g, P(X - .22f, 1.142f, z), .065f, .008f, 0xdfe6ea);
                Disc(g, P(X - .22f, 1.185f, z), .012f, .09f, 0xdfe6ea);
                Put(g, "Kadeh", glassCup = glassCup ? glassCup : Turned(new Vector2(52, 62), new Vector2(44, 20), new Vector2(0, 0)), Finish(tone, .92f), P(X - .22f, 1.225f, z));
            }
            if (V.HasGear(VenueGear.Cocktails))
            {
                var neon = Group(g, "Kokteyl neonu", P(Side - .06f, 3.55f, mid), -90);
                Put(neon, "Kadeh", Tube(new[] { P(-.42f, .34f, 0), P(0, -.08f, 0), P(.42f, .34f, 0), P(-.42f, .34f, 0) }, .016f, 6), Shapes.Paint(0xff6a9a, true));
                Put(neon, "Sap", Tube(new[] { P(0, -.08f, 0), P(0, -.38f, 0), P(-.2f, -.38f, 0), P(.2f, -.38f, 0) }, .016f, 6), Shapes.Paint(0xff6a9a, true));
                Ball(neon, P(.12f, .20f, .01f), Vector3.one * .09f, 0x7dff9a, true);
                StreetKit.Sign(neon, "KOKTEYL", P(1.35f, 0, .01f), .36f, new Color(.55f, .85f, 1), 180);
            }
            Lamp(g, P(15.6f, 3.0f, -11.4f), 4, new Color(1, .84f, .62f), 6);
            Lamp(g, P(15.6f, 3.0f, -16.4f), 4, new Color(1, .84f, .62f), 6);
        }
        static Mesh glassCup;

        // ---------- Sahne ----------

        internal const float Boards = .92f;                  // sahne tahtasının yüksekliği
        internal static readonly Vector3 Spotlit = new(0, Boards, -29.6f);
        void Theatre()
        {
            const float H = DecorPlan.StageHalf, D0 = DecorPlan.StageBack;
            var dark = Finish(0x14162a, .3f);
            Mass(-H - .6f, -H - Skin, 0, 8, D0 - .5f, Behind, dark);
            Mass(H + Skin, H + .6f, 0, 8, D0 - .5f, Behind, dark);
            Mass(-H - .6f, H + .6f, 0, 8, D0 - .6f, D0 - .05f, dark);
            Floor(core, -H, H, D0, Back + .02f, 7.4f, .1f, dark, 3, "Sahne tavanı");
            StreetKit.Piece(core, P(-H + .02f, 0, D0), P(H - .02f, Boards - .012f, Back + .9f), Lacquer, 2, true, "Sahne");
            Floor(core, -H + .03f, H - .03f, D0, Back + .88f, Boards, .012f, Planks, 1.6f, "Sahne tahtası");
            Put(core, "Sahne kenarı", Tube(new[] { P(-H, Boards, Back + .9f), P(H, Boards, Back + .9f) }, .04f, 8), RoseGold);
            for (int i = 0; i < 29; i++) Ball(core, P(-H + .3f + i * .493f, Boards - .3f, Back + .93f), Vector3.one * .08f, 0xffe6c0, true);
            for (int i = 0; i < 9; i++) Shell(core, P(-H + .9f + i * 1.57f, .16f, Back + .92f), 0, .9f);
            // Çerçeve kemeri.
            foreach (int s in new[] { -1, 1 })
            {
                Soft(core, P(s * (H + .32f), 3.5f, Back + .06f), P(.70f, 7.0f, .34f), .04f, Finish(0xece6dc, .72f), "Söve");
                foreach (float e in new[] { -.30f, .30f }) Soft(core, P(s * (H + .32f) + e, 3.5f, Back + .16f), P(.07f, 7.0f, .30f), .02f, RoseGold);
            }
            Soft(core, P(0, 7.10f, Back + .06f), P(H * 2 + 1.5f, .62f, .40f), .05f, Finish(0xece6dc, .72f), "Kemer");
            foreach (float y in new[] { 6.80f, 7.40f }) Soft(core, P(0, y, Back + .14f), P(H * 2 + 1.6f, .08f, .44f), .02f, RoseGold);
            Shell(core, P(0, 6.95f, Back + .30f), 0, 2.2f);
            // Fon: ayın doğduğu deniz.
            var back = Group(core, "Fon", P(0, Boards, D0 + .06f));
            StreetKit.Piece(back, P(-H + .05f, 0, 0), P(H - .05f, 6.4f, .04f), Finish(0x0c1636, .3f), 3, false, "Gök fonu");
            Moon = new Material(Bootstrap.Current.unlit);
            Moon.SetTexture("_BaseMap", Lunar());
            Moon.SetColor("_BaseColor", MoonTone);
            var moon = Root(back, "Ay", P(0, 3.6f, .08f));
            const int Around = 72;
            var (rim, at, fan) = (new List<Vector3> { default }, new List<Vector2> { Vector2.one / 2 }, new List<int>());
            for (int i = 0; i <= Around; i++)
            {
                float a = i * 2 * Mathf.PI / Around;
                rim.Add(P(Mathf.Sin(a), Mathf.Cos(a), 0) * 1.5f);
                at.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .5f + Vector2.one / 2);
                if (i > 0) fan.AddRange(new[] { 0, i + 1, i });
            }
            var full = new Mesh { name = "Dolunay" };
            full.SetVertices(rim);
            full.SetUVs(0, at);
            full.SetTriangles(fan, 0);
            full.RecalculateNormals();
            Put(moon, "Dolunay", full, Moon);
            Put(moon, "Çember", Tube(RiskRich.Hoop(default, 1.51f, 64), .03f, 8, true), RoseGold).localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 7; i++)
            {
                var wave = new List<Vector3>();
                float y = 1.5f - i * .21f;
                for (int k = 0; k <= 48; k++) wave.Add(P(-H + .1f + k * (H * 2 - .2f) / 48, y + .06f * Mathf.Sin(k * .9f + i * 1.7f), .12f + i * .05f));
                Put(back, "Dalga", Ribbon(wave, P(0, .34f, 0)), Finish(new[] { 0x16306a, 0x1c3f80, 0x245096, 0x2c60a8 }[i % 4], .7f));
                Put(back, "Köpük", Tube(wave.ConvertAll(q => q + P(0, .17f, .01f)), .012f, 5), i < 3 ? Shapes.Paint(0xffe8c4, true) : RoseGold);
            }
            var rays = Finish(0xc98c66, .5f, .3f);
            for (int i = -8; i <= 8; i++) if (i != 0) { var ray = Soft(back, P(0, 3.6f, .055f) + Quaternion.Euler(0, 0, -i * 11) * P(0, 2.45f, 0), P(.045f, 1.4f, .015f), .005f, rays); ray.localRotation = Quaternion.Euler(0, 0, -i * 11); }
            // Salonun iki yanından sahneye çıkan basamaklar.
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++) StreetKit.Piece(core, P(s * (H - .75f) - .62f, 0, Back + .9f), P(s * (H - .75f) + .62f, Boards * (4 - i) / 5, Back + 1.18f + i * .28f), Finish(0xece6dc, .72f), 2, false, "Basamak");
                var ramp = Root(core, "Rampa", P(s * (H - .75f), Boards / 2, Back + 1.6f));
                ramp.localRotation = Quaternion.LookRotation(P(0, Boards, -1.4f));
                var box = ramp.gameObject.AddComponent<BoxCollider>();
                box.size = P(1.2f, .1f, 1.75f);
                box.center = P(0, -.05f, 0);
            }
            // Sahne ışıkları: köprüde projektörler.
            Put(core, "Işık köprüsü", Tube(new[] { P(-H + .2f, 6.3f, Back + .55f), P(H - .2f, 6.3f, Back + .55f) }, .05f, 8), Finish(0x24262c, .5f));
            for (int i = 0; i < 7; i++)
            {
                var p = Group(core, "Projektör", P(-5.4f + i * 1.8f, 6.12f, Back + .5f), 180);
                p.localRotation = Quaternion.Euler(38, 180, 0);
                Put(p, "Gövde", can = can ? can : Turned(new Vector2(0, 180), new Vector2(70, 170), new Vector2(95, 60), new Vector2(110, -120), new Vector2(0, -120)), Finish(0x1a1c22, .5f)).localEulerAngles = P(-90, 0, 0);
                Disc(p, P(0, 0, .13f), .19f, .02f, new[] { 0xffe0b0, 0x9cc4ff, 0xffb0c8 }[i % 3], true).localEulerAngles = P(90, 0, 0);
            }
            foreach (var (x, c) in new[] { (-3.4f, new Color(.70f, .82f, 1)), (3.4f, new Color(1, .80f, .84f)), (0f, new Color(1, .92f, .80f)) }) Lamp(core, P(x, 4.6f, -29.4f), 7, c, 8);
        }
        static Mesh can;

        /// <summary>Fondaki dolunay; gösteri sırasında kısılır.</summary>
        internal Material Moon { get; private set; }
        internal static readonly Color MoonTone = new(.80f, .72f, .60f);
        static Texture2D lunar;
        static Texture2D Lunar()
        {
            if (lunar) return lunar;
            const int N = 256;
            var rng = new System.Random(19);
            var pits = new List<(Vector2 at, float r, float d)>();
            for (int i = 0; i < 46; i++) pits.Add((new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()) * 2 - Vector2.one, .03f + .12f * (float)(rng.NextDouble() * rng.NextDouble()), .05f + .09f * (float)rng.NextDouble()));
            lunar = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Dolunay", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f) / N * 2 - Vector2.one;
                    float r = p.magnitude, g = 1 - .20f * r * r - .30f * Mathf.SmoothStep(.42f, .72f, Mathf.PerlinNoise(p.x * 1.7f + 5, p.y * 1.7f + 9)) - .10f * Mathf.PerlinNoise(p.x * 7 + 3, p.y * 7);
                    foreach (var (at, size, deep) in pits)
                    {
                        float d = (p - at).magnitude / size;
                        if (d < 1.25f) g += d < .85f ? -deep : deep * .7f * (1.25f - d) / .4f;
                    }
                    g = Mathf.Clamp01(g);
                    px[y * N + x] = new Color(g, g * .985f, g * .94f);
                }
            lunar.SetPixels32(px);
            lunar.Apply(true, true);
            return lunar;
        }

        // ---------- VIP kanat ----------

        internal static readonly Vector3 VipMid = new(-22.6f, 0, -14.5f);
        void Wing()
        {
            const float L = DecorPlan.VipLeft, F = DecorPlan.VipFront, B = DecorPlan.VipBack;
            var body = Finish(0x8a8478, .1f);
            void Block4(float x0, float x1, float z0, float z1) => StreetKit.Piece(core, P(x0, 0, z0), P(x1, 5.2f, z1), body, 3.2f, true, "VIP gövdesi");
            Block4(L - .6f, L - Skin, B - .6f, F + .6f);
            Block4(L - Skin, -Side - .35f, B - .6f, B - Skin);
            Block4(L - Skin, -Side - .35f, F + Skin, F + .6f);
            StreetKit.Piece(core, P(L - .6f, VipHigh + .05f, B - .6f), P(-Outer, 5.2f, F + .6f), body, 3.2f, true, "VIP tavanı");
            StreetKit.Piece(core, P(L - .6f, -.4f, B - .6f), P(-Outer, -.03f, F + .6f), body, 3, true, "VIP temeli");
            // Geçit: mermer söve, üstünde ışıklı harfler, önünde kadife halat.
            foreach (int s in new[] { -1, 1 })
            {
                float z = DecorPlan.VipDoor + s * 1.36f;
                Soft(core, P(-Side - .16f, 1.75f, z), P(.62f, 3.5f, .16f), .03f, Lacquer, "Söve");
                foreach (float x in new[] { -Side + .13f, -Side - .47f }) Soft(core, P(x, 1.75f, z), P(.07f, 3.5f, .20f), .02f, RoseGold);
                Floor(core, -Side - .37f, -Side + .02f, DecorPlan.VipDoor - 1.3f, DecorPlan.VipDoor + 1.3f, .006f, .02f, Carpet, 1.6f, "Eşik");
            }
            Soft(core, P(-Side - .16f, 3.50f, DecorPlan.VipDoor), P(.66f, .18f, 2.95f), .03f, RoseGold);
            var sign = Group(core, "VIP levhası", P(-Side + .17f, 3.88f, DecorPlan.VipDoor), 90);
            Soft(sign, P(0, 0, .02f), P(2.4f, .52f, .08f), .03f, Lacquer);
            StreetKit.Sign(sign, "V I P", P(0, 0, .065f), .38f, new Color(1, .84f, .66f), 180);
            // Salonun halısı ve köşe aydınlatmaları; duvarda kapitone kuşak.
            float cx = (L - Side - .35f) / 2;
            Floor(core, L + .9f, -Side - 1.2f, B + .9f, F - .9f, .012f, .012f, Carpet, 2.2f, "VIP halısı");
            foreach (var (a, b) in new[] { (P(L + .9f, .01f, B + .9f), P(-Side - 1.2f, .01f, B + .9f)), (P(L + .9f, .01f, F - .9f), P(-Side - 1.2f, .01f, F - .9f)), (P(L + .9f, .01f, B + .9f), P(L + .9f, .01f, F - .9f)), (P(-Side - 1.2f, .01f, B + .9f), P(-Side - 1.2f, .01f, F - .9f)) })
                Put(core, "Halı kenarı", Tube(new[] { a, b }, .022f, 6), RoseGold);
            foreach (float z in new[] { B + 2.4f, F - 2.4f }) Shell(core, P(L + .06f, 2.75f, z), 90, 1.1f);
            foreach (float x in new[] { L + 2.6f, -Side - 3f }) { Shell(core, P(x, 2.75f, B + .06f), 0, 1.1f); Shell(core, P(x, 2.75f, F - .06f), 180, 1.1f); }
            // Köşede özel içki dolabı.
            var c = Root(core, "VIP bar");
            RiskRich.Bottles(c, P(cx - 2.2f, 0, B + .05f), 2.6f, 0);
            Swap(c, Gold, RoseGold);
            Soft(c, P(cx - 2.2f, .52f, B + .72f), P(2.9f, 1.04f, .46f), .03f, Lacquer, "Tezgâh");
            Soft(c, P(cx - 2.2f, 1.07f, B + .72f), P(3.0f, .06f, .58f), .02f, Finish(0xece6dc, .78f));
            StreetKit.Blocker(c, P(cx - 2.2f, .6f, B + .5f), P(3.0f, 1.2f, 1.0f));
        }
    }
}
