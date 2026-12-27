using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Kariyerin yeni mekânlarında (Beylerbeyi, alt kat) ortak parçalar: boru ve levha örgüleri, parlak
    // malzemeler, döşeme dokuları, thonet sandalye, sarkıt lamba, ayakta duran insanlar.
    internal static partial class PlaceKit
    {
        // ---------- Malzemeler ----------

        static readonly Dictionary<long, Material> finishes = new();

        /// <summary>Düz renkli, parlaklığı ve metalliği verilen malzeme (önbellekte).</summary>
        internal static Material Finish(int rgb, float smooth, float metal = 0)
        {
            long key = (long)rgb << 16 | (long)(smooth * 100) << 8 | (long)(metal * 100);
            if (finishes.TryGetValue(key, out var m) && m) return m;
            m = new Material(Bootstrap.Current.lit);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return finishes[key] = m;
        }

        internal static Material Gold => Finish(0xd2a142, .62f, .35f);
        internal static Material Brass => Finish(0xb98d45, .58f, .3f);
        internal static Material Dark => Finish(0x2c1a10, .4f);

        static Material planks, siding, cini, velvet, wcTile, marble, steel;
        internal static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1);

        /// <summary>Geniş, yıpranmış döşeme tahtası; tahtalar doku X'i boyunca uzanır, bir doku 16 sıra tahtadır.</summary>
        internal static Material Planks => planks ? planks : planks = StreetKit.Lit(StreetKit.Tex(1024, (x, y) =>
        {
            int row = y / 64;
            int shift = (int)(Hash(row, 3) * 1024), col = (x + shift) % 1024 / 512;
            float u = (x + shift) % 512, v = y % 64;
            float tone = Hash(row, col + 9);
            float grain = Mathf.PerlinNoise(x * .012f + row * 7, y * .32f) * .6f + Mathf.PerlinNoise(x * .05f, y * .9f + row * 3) * .4f;
            var c = Color.Lerp(new Color(.36f, .215f, .12f), new Color(.54f, .35f, .205f), tone * .55f + grain * .5f);
            c *= .9f + .12f * Hash(x, y);
            if (Mathf.PerlinNoise(x * .009f + 40, y * .012f + 13) > .63f) c *= .86f; // basılan yerler
            if (v < 2 || v > 62 || u < 2) c *= .42f;
            if ((u is > 7 and < 11 || u is > 501 and < 505) && (v is > 9 and < 13 || v is > 51 and < 55)) c *= .5f; // çivi
            return c;
        }), .3f);

        /// <summary>Boyalı ahşap kaplama: yatay bindirme tahtalar. Renk malzemenin rengiyle verilir.</summary>
        internal static Material Siding => siding ? siding : siding = StreetKit.Lit(StreetKit.Tex(256, (x, y) =>
        {
            float v = y % 32 / 32f;
            float g = .80f + .14f * v + .05f * Mathf.PerlinNoise(x * .02f, y * .7f) + .03f * Hash(x, y);
            if (v < .07f) g *= .42f;
            if (Mathf.PerlinNoise(x * .03f + 9, y * .05f) > .7f) g *= .88f;
            return new Color(g, g, g);
        }), .12f);

        /// <summary>Lacivert, beyaz, mercan kırmızısı çini; bir doku dört karodur.</summary>
        internal static Material Cini => cini ? cini : cini = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x % 256 / 128f - 1, v = y % 256 / 128f - 1;
            float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
            Color white = new(.90f, .92f, .90f), blue = new(.07f, .18f, .46f), turq = new(.10f, .52f, .58f), red = new(.70f, .16f, .10f);
            if (Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) > .975f) return new Color(.55f, .56f, .54f);
            var c = white;
            float petal = .46f + .15f * Mathf.Cos(8 * a);
            if (r < petal) c = blue;
            if (r < petal - .08f) c = white;
            if (r < .30f + .06f * Mathf.Cos(8 * a + Mathf.PI)) c = turq;
            if (r < .15f) c = red;
            if (r < .07f) c = white;
            float cu = 1 - Mathf.Abs(u), cv = 1 - Mathf.Abs(v), cr = Mathf.Sqrt(cu * cu + cv * cv), ca = Mathf.Atan2(cv, cu);
            float leaf = .44f + .12f * Mathf.Cos(8 * ca);
            if (cr < leaf) c = blue;
            if (cr < leaf - .07f) c = turq;
            if (cr < .2f) c = white;
            if (cr < .12f) c = red;
            return c * (.96f + .04f * Hash(x / 2, y / 2));
        }), .8f);

        /// <summary>Yoğun desenli kırmızı salon halısı: madalyonlar ve altın kıvrımlar.</summary>
        internal static Material Velvet => velvet ? velvet : velvet = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x / 256f - 1, v = y / 256f - 1;
            Color ground = new(.40f, .025f, .04f), deep = new(.24f, .012f, .025f), gold = new(.72f, .50f, .19f), rose = new(.62f, .09f, .09f);
            float Medal(float px, float py, float size)
            {
                float r = Mathf.Sqrt(px * px + py * py) / size, a = Mathf.Atan2(py, px);
                return r - (.72f + .16f * Mathf.Cos(8 * a) + .05f * Mathf.Cos(16 * a));
            }
            var c = Color.Lerp(ground, deep, .5f + .5f * Mathf.Sin((u + v) * 25.13f) * Mathf.Sin((u - v) * 25.13f));
            foreach (var (mx, my, s) in new[] { (0f, 0f, .62f), (-1f, -1f, .62f), (1f, -1f, .62f), (-1f, 1f, .62f), (1f, 1f, .62f) })
            {
                float d = Medal(u - mx, v - my, s);
                if (d < .06f) c = gold;
                if (d < 0) c = deep;
                if (d < -.16f && d > -.2f) c = gold;
                if (d < -.32f) c = rose;
                if (d < -.52f) c = gold;
                if (d < -.60f) c = deep;
            }
            // Madalyonların arasını saran dal: iki sinüs eğrisi.
            float vine = Mathf.Abs(Mathf.Sin(u * 6.283f) * .16f - (Mathf.Abs(v) - .5f)), vine2 = Mathf.Abs(Mathf.Sin(v * 6.283f) * .16f - (Mathf.Abs(u) - .5f));
            if (Mathf.Min(vine, vine2) < .014f) c = Color.Lerp(c, gold, .85f);
            return c * (.86f + .16f * Hash(x, y));
        }), .06f);

        /// <summary>Kırmızı siyah dama karo.</summary>
        internal static Material WcTile => wcTile ? wcTile : wcTile = StreetKit.Lit(StreetKit.Tex(256, (x, y) =>
        {
            bool red = (x / 64 + y / 64) % 2 == 0;
            var c = red ? new Color(.66f, .075f, .085f) : new Color(.05f, .045f, .05f);
            if (x % 64 < 2 || y % 64 < 2) return new Color(.16f, .14f, .13f);
            return c * (.92f + .1f * Mathf.PerlinNoise(x * .06f, y * .06f));
        }), .78f);

        internal static Material Marble => marble ? marble : marble = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float Tile(float f) => Mathf.PerlinNoise(f * u + 3, f * v + 8);
            float n = Mathf.Abs(Mathf.Sin((u * 2 + v * 3 + Tile(4) * 1.5f + Tile(11) * .4f) * 6.283f));
            float vein = Mathf.Pow(1 - n, 14);
            var c = Color.Lerp(new Color(.88f, .85f, .79f), new Color(.80f, .76f, .69f), Tile(3));
            return Color.Lerp(c, new Color(.50f, .43f, .36f), vein * .7f);
        }), .72f);

        internal static Material Steel => steel ? steel : steel = StreetKit.Lit(StreetKit.Tex(256, (x, y) =>
        {
            float g = .56f + .05f * Mathf.PerlinNoise(x * .5f, y * .01f) + .03f * Hash(x, y / 7);
            return new Color(g * 1.10f, g * 1.14f, g * 1.16f);
        }), .6f);

        static readonly Dictionary<(Material, int), Material> tints = new();
        /// <summary>Dokulu malzemenin renkli kopyası.</summary>
        internal static Material Tint(Material source, int rgb)
        {
            if (tints.TryGetValue((source, rgb), out var m) && m) return m;
            m = new Material(source);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            Relief.Follow(source, m);
            return tints[(source, rgb)] = m;
        }

        // ---------- Örgüler ----------

        /// <summary>Yukarıdan aşağıya verilen (yarıçap, yükseklik) profilinin dış yüzü, milimetre.</summary>
        internal static Mesh Turned(params Vector2[] topDown)
        {
            var p = (Vector2[])topDown.Clone();
            System.Array.Reverse(p);
            return Lathe(p);
        }

        internal static Transform Put(Transform p, string name, Mesh mesh, Material m, Vector3 at = default, float yaw = 0)
        {
            var t = Vessel(p, name, mesh, m).transform;
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>Verilen yol boyunca yuvarlak kesitli boru; loop kapalı halkadır.</summary>
        internal static Mesh Tube(IReadOnlyList<Vector3> path, float radius, int sides = 8, bool loop = false)
        {
            int n = path.Count, rings = loop ? n + 1 : n;
            var verts = new List<Vector3>(rings * sides + 2);
            var tris = new List<int>(rings * sides * 6);
            Vector3 Dir(int i)
            {
                var a = loop ? path[(i - 1 + n) % n] : path[Mathf.Max(0, i - 1)];
                var b = loop ? path[(i + 1) % n] : path[Mathf.Min(n - 1, i + 1)];
                return (b - a).normalized;
            }
            var side = Vector3.Cross(Dir(0), Mathf.Abs(Dir(0).y) > .9f ? Vector3.right : Vector3.up).normalized;
            for (int r = 0; r < rings; r++)
            {
                int i = r % n;
                var dir = Dir(i);
                side = Vector3.ProjectOnPlane(side, dir).normalized; // kesit yol boyunca burulmaz
                var up = Vector3.Cross(dir, side);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * 2 * Mathf.PI / sides;
                    verts.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius);
                }
                if (r == 0) continue;
                for (int s = 0; s < sides; s++)
                {
                    int a = (r - 1) * sides + s, b = (r - 1) * sides + (s + 1) % sides;
                    tris.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }
            if (!loop)
                for (int e = 0; e < 2; e++)
                {
                    int c = verts.Count, start = e == 0 ? 0 : (rings - 1) * sides;
                    verts.Add(path[e == 0 ? 0 : n - 1]);
                    for (int s = 0; s < sides; s++)
                        tris.AddRange(e == 0 ? new[] { c, start + (s + 1) % sides, start + s } : new[] { c, start + s, start + (s + 1) % sides });
                }
            return Finished("Boru", verts, tris);
        }

        /// <summary>Yatay düzlemde (x, z) saat yönünün tersine verilen çokgenin h yüksekliğinde levhası; tabanı y=0.</summary>
        internal static Mesh Prism(IReadOnlyList<Vector2> outline, float h, float tile = 1)
        {
            int n = outline.Count;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            var points = new Vector2[n];
            for (int i = 0; i < n; i++) points[i] = outline[i];
            var ears = BoardPieces.Ears(points);
            foreach (float y in new[] { h, 0 })
            {
                int start = v.Count;
                foreach (var p in points) { v.Add(new(p.x, y, p.y)); uv.Add(p / tile); }
                foreach (var (a, b, c) in ears) t.AddRange(y > 0 ? new[] { start + a, start + c, start + b } : new[] { start + a, start + b, start + c });
            }
            float run = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % n];
                float len = Vector2.Distance(a, b);
                int k = v.Count;
                v.Add(new(a.x, 0, a.y)); v.Add(new(b.x, 0, b.y)); v.Add(new(b.x, h, b.y)); v.Add(new(a.x, h, a.y));
                uv.Add(new(run / tile, 0)); uv.Add(new((run + len) / tile, 0)); uv.Add(new((run + len) / tile, h / tile)); uv.Add(new(run / tile, h / tile));
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                run += len;
            }
            var m = new Mesh { name = "Levha" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh Finished(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Yarıçapı r olan yayın noktaları; açı derece, 0 = +Z, saat yönünde.</summary>
        internal static List<Vector3> Arc(Vector3 c, float r, float from, float to, int steps)
        {
            var list = new List<Vector3>();
            for (int i = 0; i <= steps; i++) list.Add(c + Quaternion.Euler(0, Mathf.Lerp(from, to, (float)i / steps), 0) * Vector3.forward * r);
            return list;
        }

        /// <summary>Kontrol noktalarından geçen yumuşak eğri.</summary>
        internal static List<Vector3> Smooth(int steps, params Vector3[] p)
        {
            var list = new List<Vector3>();
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    list.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t));
                }
            }
            list.Add(p[^1]);
            return list;
        }

        // ---------- Eşyalar ----------

        static Mesh seatDisc, seatRing, backOuter, backInner, frontLeg, backLeg, legRing;

        /// <summary>Thonet kahve sandalyesi: buharla bükülmüş gürgen, hasır oturak. Adı "Sandalye"dir; önü +Z.</summary>
        internal static Transform Thonet(Transform p, Vector3 at, float yaw, int wood = 0x4a2614, Material finish = null)
        {
            if (!seatDisc)
            {
                seatDisc = Turned(new Vector2(0, 464), new Vector2(170, 460), new Vector2(190, 454), new Vector2(188, 446), new Vector2(0, 446));
                seatRing = Tube(Arc(new(0, .452f, 0), .2f, 0, 330, 11), .018f, 8, true);
                backOuter = Tube(Smooth(5, new(-.17f, .45f, -.13f), new(-.195f, .68f, -.2f), new(-.15f, .88f, -.25f), new(0, .945f, -.268f), new(.15f, .88f, -.25f), new(.195f, .68f, -.2f), new(.17f, .45f, -.13f)), .0145f);
                backInner = Tube(Smooth(5, new(-.09f, .45f, -.175f), new(-.115f, .64f, -.208f), new(-.08f, .79f, -.236f), new(0, .835f, -.244f), new(.08f, .79f, -.236f), new(.115f, .64f, -.208f), new(.09f, .45f, -.175f)), .0095f);
                frontLeg = Tube(Smooth(3, new(0, .45f, 0), new(.006f, .24f, .006f), new(.03f, 0, .03f)), .0155f);
                backLeg = Tube(Smooth(3, new(0, .45f, 0), new(.006f, .24f, -.012f), new(.028f, 0, -.055f)), .0155f);
                legRing = Tube(Arc(new(0, .22f, 0), .17f, 0, 330, 11), .009f, 6, true);
            }
            var c = Group(p, "Sandalye", at, yaw);
            var m = finish ? finish : Finish(wood, .48f);
            Put(c, "Oturak", seatDisc, Finish(0xc3a063, .2f));
            Put(c, "Çember", seatRing, m);
            Put(c, "Sırt", backOuter, m);
            Put(c, "İç sırt", backInner, m);
            Put(c, "Alt çember", legRing, m);
            foreach (int s in new[] { -1, 1 })
            {
                Put(c, "Ön ayak", frontLeg, m, new(s * .135f, 0, .13f)).localScale = new(s, 1, 1);
                Put(c, "Arka ayak", backLeg, m, new(s * .135f, 0, -.12f)).localScale = new(s, 1, 1);
            }
            StreetKit.Blocker(c, new(0, .4f, 0), new(.42f, .8f, .42f));
            return c;
        }

        static Mesh shade, shadeGlass, canopy;

        /// <summary>Tavandan sarkan pirinç lamba, yeşil emaye ya da opal cam şapkalı. Işığı ayrı kurulur.</summary>
        internal static void Pendant(Transform p, Vector3 top, float drop, int color = 0x1f5a3c)
        {
            if (!shade)
            {
                shade = Lathe(new Vector2(190, 0), new Vector2(188, 12), new Vector2(130, 62), new Vector2(62, 96), new Vector2(34, 112), new Vector2(30, 128), new Vector2(0, 130));
                shadeGlass = Lathe(new Vector2(0, 112), new Vector2(34, 104), new Vector2(60, 90), new Vector2(128, 56), new Vector2(182, 8), new Vector2(190, 0));
                canopy = Lathe(new Vector2(0, -34), new Vector2(18, -30), new Vector2(46, -12), new Vector2(52, 0));
            }
            var g = Group(p, "Sarkıt", top);
            Put(g, "Rozet", canopy, Brass);
            Disc(g, new(0, -drop / 2, 0), .012f, drop, 0x2a2018);
            Put(g, "Şapka", shade, Finish(color, .6f), new(0, -drop - .13f, 0));
            Put(g, "İç", shadeGlass, Paint(0xf7e6bd, true), new(0, -drop - .132f, 0));
            Ball(g, new(0, -drop - .1f, 0), Vector3.one * .085f, 0xffefc4, true);
        }

        /// <summary>Duvara dayalı çerçeveli resim: +Z odaya bakar.</summary>
        internal static Transform Frame(Transform p, Vector3 at, float yaw, float w, float h, Texture2D art, int wood = 0x5a3a1e)
        {
            var g = Group(p, "Çerçeve", at, yaw);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, new(s * (w / 2 + .02f), 0, .015f), new(.04f, h + .08f, .03f), Finish(wood, .45f), wood);
                Block(g, new(0, s * (h / 2 + .02f), .015f), new(w, .04f, .03f), Finish(wood, .45f), wood);
            }
            var q = Part(g, PrimitiveType.Quad, new(0, 0, .012f), new(w, h, 1), 0xffffff);
            q.localRotation = Quaternion.Euler(0, 180, 0);
            q.GetComponent<Renderer>().sharedMaterial = StreetKit.Lit(art, .5f);
            return g;
        }

        // ---------- Duvar ----------

        /// <summary>
        /// Boşluklu düz duvar, x ya da z boyunca. Boşluklar (a, b, alt, üst) duvarın kendi ekseninde verilir.
        /// Uzun parçalar 3 m'de bir bölünür: ileri işlemede her parça kendi yakınındaki lambaları alır.
        /// </summary>
        internal static void Wall(Transform p, bool alongX, float at, float from, float to, float y0, float y1, float thick,
            Material m, float tile, string name, params (float a, float b, float lo, float hi)[] holes)
        {
            var cuts = new SortedSet<float> { from, to };
            foreach (var h in holes) { cuts.Add(Mathf.Clamp(h.a, from, to)); cuts.Add(Mathf.Clamp(h.b, from, to)); }
            var stops = new List<float>(cuts);
            for (int i = 0; i + 1 < stops.Count; i++)
            {
                float a = stops[i], b = stops[i + 1], mid = (a + b) / 2;
                var spans = new List<(float lo, float hi)> { (y0, y1) };
                foreach (var h in holes)
                {
                    if (mid < h.a || mid > h.b) continue;
                    var next = new List<(float, float)>();
                    foreach (var (lo, hi) in spans)
                    {
                        if (h.lo > lo) next.Add((lo, Mathf.Min(hi, h.lo)));
                        if (h.hi < hi) next.Add((Mathf.Max(lo, h.hi), hi));
                    }
                    spans = next;
                }
                int parts = Mathf.Max(1, Mathf.CeilToInt((b - a) / 3.2f));
                foreach (var (lo, hi) in spans)
                {
                    if (hi - lo < .005f) continue;
                    for (int k = 0; k < parts; k++)
                    {
                        float s = Mathf.Lerp(a, b, (float)k / parts), e = Mathf.Lerp(a, b, (k + 1f) / parts);
                        StreetKit.Piece(p, alongX ? new(s, lo, at - thick / 2) : new(at - thick / 2, lo, s),
                            alongX ? new(e, hi, at + thick / 2) : new(at + thick / 2, hi, e), m, tile, true, name);
                    }
                }
            }
        }

        /// <summary>Döşeme ya da tavan: en çok 4 m'lik parçalara bölünür.</summary>
        internal static void Floor(Transform p, float x0, float x1, float z0, float z1, float top, float thick, Material m, float tile, string name)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 4.2f)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 4.2f));
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                StreetKit.Piece(p, new(Mathf.Lerp(x0, x1, (float)i / nx), top - thick, Mathf.Lerp(z0, z1, (float)j / nz)),
                    new(Mathf.Lerp(x0, x1, (i + 1f) / nx), top, Mathf.Lerp(z0, z1, (j + 1f) / nz)), m, tile, true, name);
        }

        /// <summary>
        /// z boyunca inen ya da çıkan merdiven: basamaklar görseldir, yürüyüş burunlardan geçen görünmez rampadadır.
        /// </summary>
        internal static void Stairs(Transform p, float x0, float x1, float z0, float y0, float z1, float y1, int steps, Material tread, Material riser)
        {
            float run = (z1 - z0) / steps, rise = (y1 - y0) / steps;
            for (int i = 0; i < steps; i++)
            {
                // Basamağın üstü, inişte de çıkışta da iki komşu seviyenin yüksek olanıdır.
                float za = z0 + run * i, zb = za + run, top = Mathf.Max(y0 + rise * i, y0 + rise * (i + 1)) - (rise < 0 ? -rise : 0);
                float lo = Mathf.Min(za, zb), hi = Mathf.Max(za, zb);
                StreetKit.Piece(p, new(x0, top - Mathf.Abs(rise) - .02f, lo), new(x1, top - .03f, hi), riser, 1, false, "Rıht");
                StreetKit.Piece(p, new(x0, top - .03f, lo - .015f), new(x1, top, hi + .015f), tread, 1, false, "Basamak");
            }
            var a = new Vector3((x0 + x1) / 2, y0, z0);
            var b = new Vector3((x0 + x1) / 2, y1, z1);
            var ramp = Root(p, "Rampa", (a + b) / 2);
            ramp.localRotation = Quaternion.LookRotation(b - a);
            var box = ramp.gameObject.AddComponent<BoxCollider>();
            box.size = new(x1 - x0, .1f, Vector3.Distance(a, b) + .05f);
            box.center = new(0, -.05f, 0);
        }

        // ---------- Yansıma ----------

        /// <summary>Küpün her noktasını baktığı yöne göre boyar (renk doğrusal uzaydadır).</summary>
        internal static void FillCube(Cubemap cube, System.Func<Vector3, Color> tone)
        {
            int n = cube.width;
            var px = new Color[n * n];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = 2 * (x + .5f) / n - 1, v = 1 - 2 * (y + .5f) / n; // satır 0 yüzün üstündedir
                        var d = (CubemapFace)f switch
                        {
                            CubemapFace.PositiveX => new Vector3(1, v, -u),
                            CubemapFace.NegativeX => new Vector3(-1, v, u),
                            CubemapFace.PositiveY => new Vector3(u, 1, -v),
                            CubemapFace.NegativeY => new Vector3(u, -1, v),
                            CubemapFace.PositiveZ => new Vector3(u, v, 1),
                            _ => new Vector3(-u, v, -1)
                        };
                        px[y * n + x] = tone(d.normalized);
                    }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true);
        }

        /// <summary>
        /// Odanın yansıması: parlak yüzeyler göğün mavisini değil, sıcak tavanı, duvarları ve lambaları gösterir.
        /// </summary>
        internal static void Reflect(Transform p, Vector3 center, Vector3 size, Color wall, Color ceiling, Color floor, Color lamp)
        {
            var cube = new Cubemap(32, TextureFormat.RGBA32, true) { name = "Oda yansıması", wrapMode = TextureWrapMode.Clamp };
            FillCube(cube, d =>
            {
                var c = d.y > 0 ? Color.Lerp(wall, ceiling, Mathf.SmoothStep(0, 1, d.y * 1.6f)) : Color.Lerp(wall, floor, Mathf.SmoothStep(0, 1, -d.y * 2.2f));
                // Tavana dizili lambalar: metalde parlayan noktalar.
                float a = Mathf.Repeat(Mathf.Atan2(d.z, d.x) * 8 / (2 * Mathf.PI), 1) - .5f, h = d.y - .5f;
                return (Color.Lerp(c, lamp, Mathf.Clamp01(1.5f - Mathf.Sqrt(a * a * 26 + h * h * 60)))).linear;
            });
            var probe = Root(p, "Oda yansıması", center).gameObject.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
            probe.size = size;
            probe.importance = 5;
            probe.customBakedTexture = cube;
        }

        // ---------- İnsanlar ----------

        /// <summary>Ayakta duran kişi: gelene bakar, konuşulabilir. hands: 0 yanlarda, 1 önde kavuşmuş, 2 tezgâhta.</summary>
        internal static Bystander Stand(Transform p, string name, Vector3 at, float yaw, int style, int outfit, int hands, int hair = 0)
        {
            var figure = DealerFigure.Create(p, at, yaw, style, 1, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair));
            if (figure == null) return null;
            figure.Rest(hands switch { 1 => new(.050f, .84f, .29f), 2 => new(.21f, 1.0f, .38f), _ => new(.32f, .70f, .05f) });
            figure.Body.name = name;
            var who = figure.Body.gameObject.AddComponent<Bystander>();
            who.Figure = figure;
            var hit = figure.Body.gameObject.AddComponent<CapsuleCollider>();
            hit.center = new(0, .9f, 0);
            hit.height = 1.8f;
            hit.radius = .26f;
            return who;
        }
    }

    // Ayaktaki kişinin canlılığı: nefes, bakış, konuşurken el.
    internal sealed class Bystander : MonoBehaviour
    {
        internal DealerFigure Figure;
        internal bool Shy; // gelene dönüp bakmaz (çalgıcılar)
        bool shown = true;
        float talkUntil;

        internal void Speak(float seconds) => talkUntil = Time.time + seconds;

        void Update()
        {
            var eye = HouseMode.Eye;
            if (!eye || Figure == null) return;
            var local = transform.InverseTransformPoint(eye.transform.position);
            if (!KiraathanePeople.Near(local, this, ref shown)) return;
            bool near = !Shy && local.sqrMagnitude < 5.5f * 5.5f && !CareerMode.AtTable;
            var look = near ? eye.transform.position : transform.TransformPoint(new(Mathf.Sin(Time.time * .21f + transform.position.x) * 1.4f, 1.5f, 3));
            Figure.LookAt(transform.parent.InverseTransformPoint(look));
            if (Time.time < talkUntil)
                Figure.Reach(transform.parent.InverseTransformPoint(transform.TransformPoint(new(.28f + .03f * Mathf.Sin(Time.time * 5), 1.04f + .05f * Mathf.Sin(Time.time * 6.7f), .34f))), .1f);
            Figure.Tick(Time.deltaTime);
        }
    }
}
