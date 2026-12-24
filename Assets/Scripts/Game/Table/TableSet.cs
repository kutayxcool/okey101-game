using System;
using UnityEngine;

namespace Okey.Game
{
    // Oyuncunun masa takımı: ıstaka, taş, örtü ve kart sırtı. Istaka görünüş sayısının içinde taşınır, masadaki herkes görür;
    // taş, örtü ve kart sırtı yalnız kendi ekranında değişir. Dokuların hepsi burada çizilir, dışarıdan resim kullanılmaz.
    internal static class TableSet
    {
        internal enum Part { Rack, Tile, Cloth, Back }

        internal static readonly string[] PartNames = { "Istaka", "Taş", "Örtü", "Kart Sırtı" };
        internal static readonly string[][] Options =
        {
            new[] { "Kayın", "Ceviz", "Gül Ağacı", "Siyah Lake", "Turkuaz Boya", "Sedef Kakma" },
            new[] { "Fildişi", "Kar Beyazı", "Eski Kemik", "Gök Mavisi", "Nane", "Gül Kurusu" },
            new[] { "Yeşil Çuha", "Bordo Çuha", "Lacivert Çuha", "Füme Çuha", "Kilim", "Pötikare", "Çini", "Deri" },
            new[] { "Kırmızı Kafes", "Mavi Kafes", "Çini Lale", "Nazar Boncuğu", "Siyah Altın", "Kilim", "İnce Belli", "Gece Yıldızı" }
        };

        const string Key = "masaTakimi";
        static int own = -1; // yuva başına 4 bit
        static int Own => own >= 0 ? own : own = PlayerPrefs.GetInt(Key, 0);

        internal static int Get(Part p)
        {
            if (p == Part.Rack) return RackOf(Bootstrap.Current.settings.look);
            int v = Own >> ((int)p * 4) & 15;
            return v < Options[(int)p].Length ? v : 0;
        }

        /// <summary>Seçimi uygular; Save çağrılana dek kayda geçmez.</summary>
        internal static void Set(Part p, int value)
        {
            if (p == Part.Rack) { Bootstrap.Current.settings.look = Cosmetics.WithRack(Bootstrap.Current.settings.look, value); return; }
            int shift = (int)p * 4;
            own = Own & ~(15 << shift) | value << shift;
            if (p == Part.Cloth) { laid.RemoveAll(x => !x); foreach (var r in laid) r.sharedMaterial = Cloth(plain); }
            if (p == Part.Tile) Tiles.Tint(TileColor);
            if (p == Part.Back) CardTable.Reback();
        }

        internal static void Save()
        {
            PlayerPrefs.SetInt(Key, Own);
            Bootstrap.Current.settings.Apply(true);
        }

        internal static int RackOf(int look) => Mathf.Min(Cosmetics.Rack(look), Options[0].Length - 1);

        // ---------- Taş ----------

        static readonly Color32[] tiles = { new(236, 227, 206, 255), new(246, 246, 244, 255), new(222, 200, 158, 255), new(204, 224, 240, 255), new(206, 234, 214, 255), new(240, 212, 206, 255) };
        internal static Color TileColor => tiles[Get(Part.Tile)];

        // ---------- Malzemeler ----------

        static readonly Material[] racks = new Material[6], caps = new Material[6], cloths = new Material[8];
        static readonly Texture2D[] backs = new Texture2D[8];

        static Material Coat(string name, Texture2D tex, float smooth, float metal = 0)
        {
            var m = new Material(Bootstrap.Current.lit) { name = name };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        static Texture2D Tex(int w, int h, Func<float, float, Color> at, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[w * h];
            System.Threading.Tasks.Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { var c = at((x + .5f) / w, (y + .5f) / h); c.a = 1; px[y * w + x] = c; } });
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        static float Noise(float x, float y) // düzgün, iş parçacığından bağımsız gürültü
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float u = x - xi, v = y - yi;
            u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xffff) / 65535f; }
            return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), u), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), u), v);
        }

        // Boyuna damar: uzun, hafif dalgalı çizgiler ve ince gözenek.
        static float Grain(float u, float v, float turns, float seed)
        {
            float bend = Noise(u * 3 + seed, v * 2 + seed) * .55f + Noise(u * 9, v * 5 + seed) * .12f;
            float ring = Mathf.Abs(Mathf.Repeat(v * turns + bend * 2.2f, 1) - .5f) * 2;
            return Mathf.Clamp01(Mathf.Pow(ring, 1.6f) * .75f + Noise(u * 22 + seed, v * 210) * .30f);
        }

        /// <summary>Istakanın ahşabı; sıfırıncısı masanın kendi kayınıdır (Board).</summary>
        internal static Material Rack(int k, Material beech)
        {
            if (k <= 0) return beech;
            if (racks[k]) return racks[k];
            // Yüz 5'e 1 boyundadır; doku da öyle çizilir ki desen ezilmesin.
            return racks[k] = Coat(Options[0][k] + " ıstaka", Tex(1024, 200, Wood(k)), k switch { 1 => .42f, 2 => .56f, 3 => .88f, 4 => .34f, _ => .62f });
        }

        static Func<float, float, Color> Wood(int k)
        {
            return k switch
            {
                0 => (u, v) => Color.Lerp(new Color(.68f, .47f, .28f), new Color(.87f, .69f, .47f), Grain(u, v, 6, 2)),
                1 => (u, v) => Color.Lerp(Rgb(0x3a2214), Rgb(0x7d5232), Grain(u, v, 5, 3)),
                2 => (u, v) => Color.Lerp(Rgb(0x2c0d0c), Rgb(0x9a3d2a), Mathf.Pow(Grain(u, v, 7, 11), .8f)),
                3 => (u, v) => Edge(u, v, .012f, .05f) ? Rgb(0xd8a848) : Color.Lerp(Rgb(0x0c0c10), Rgb(0x16161c), Noise(u * 40, v * 8)),
                4 => (u, v) =>
                {
                    // Turkuaz boyanın kenarları ve birkaç yeri aşınmıştır, altından ahşap görünür.
                    float worn = Noise(u * 26, v * 6) * .6f + Noise(u * 90, v * 20) * .4f, rim = Mathf.Min(Mathf.Min(u * 5, (1 - u) * 5), Mathf.Min(v, 1 - v));
                    float bare = Mathf.SmoothStep(0, 1, (worn - .66f - Mathf.Min(.16f, rim * .9f)) * 14 + .5f);
                    return Color.Lerp(Color.Lerp(Rgb(0x2a8f92), Rgb(0x3bb0ac), Noise(u * 12, v * 60)), Color.Lerp(Rgb(0x8a603a), Rgb(0xb98a58), Grain(u, v, 6, 5)), bare);
                },
                _ => Inlay
            };
        }

        static bool Edge(float u, float v, float a, float b) { float x = Mathf.Min(u, 1 - u), y = Mathf.Min(v, 1 - v); return x > a * .6f && y > b * .9f && (x < a * 1.25f || y < b * 1.7f); }

        // Sedef kakma: ceviz üstünde sekiz kollu yıldızlar, aralarında baklavalar, kenarda ince sedef şerit.
        static Color Inlay(float u, float v)
        {
            var wood = Color.Lerp(Rgb(0x2e190e), Rgb(0x633c22), Grain(u, v, 5, 7));
            Color Pearl(float s) => Color.HSVToRGB(Mathf.Repeat(.42f + Noise(u * 30 + s, v * 7) * .42f, 1), .13f, .90f + .08f * Noise(u * 60, v * 14 + s));
            if (Edge(u, v, .010f, .05f)) return Pearl(1);
            float x = u * 15, cx = Mathf.Repeat(x, 1) - .5f, cy = Mathf.Repeat(v * 3, 1) - .5f; // üç sıra, göz göz
            float r = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy)), d = (Mathf.Abs(cx) + Mathf.Abs(cy)) * .7071f;
            float star = Mathf.Min(r, d); // iki karenin birleşimi: sekiz kollu yıldız
            if (star < .22f) return star < .085f ? Rgb(0xb8323a) : star < .112f ? wood : Pearl(x - cx);
            if (star < .25f) return Rgb(0xc9a24a);
            float lozenge = Mathf.Abs(Mathf.Abs(cx) - .5f) + Mathf.Abs(Mathf.Abs(cy) - .5f);
            return lozenge < .13f ? Pearl(x + 3) : lozenge < .165f ? Rgb(0xc9a24a) : wood;
        }

        internal static bool IsRack(Material m, Material beech) => m && (m == beech || Array.IndexOf(racks, m) >= 0);
        internal static bool IsCap(Material m, Material cream) => m && (m == cream || Array.IndexOf(caps, m) >= 0);

        /// <summary>Istakanın uç kapakları: koyu takımlarda pirinç, ötekilerde fildişi.</summary>
        internal static Material Cap(int k, Material cream)
        {
            if (k is 0 or 4) return cream;
            if (caps[k]) return caps[k];
            var m = new Material(Bootstrap.Current.lit) { name = "Istaka kapağı" };
            m.SetColor("_BaseColor", k == 5 ? new Color(.93f, .92f, .95f) : new Color(.80f, .60f, .28f));
            m.SetFloat("_Smoothness", .74f);
            m.SetFloat("_Metallic", k == 5 ? .1f : .75f);
            return caps[k] = m;
        }

        /// <summary>Masanın örtüsü; sıfırıncısı kahvehanenin yeşil çuhasıdır.</summary>
        internal static Material Cloth(Material green)
        {
            int k = Get(Part.Cloth);
            if (k == 0 && green) return green;
            return cloths[k] ? cloths[k] : cloths[k] = Coat(Options[2][k] + " örtü", Tex(1024, 1024, Weave(k)), k switch { 5 => .08f, 6 => .30f, 7 => .42f, _ => .05f });
        }

        static readonly System.Collections.Generic.List<Renderer> laid = new();

        /// <summary>Oyun masasının üstünü seçilen örtüyle kaplar; seçim değişince açık masalar da yenilenir.</summary>
        internal static Transform Lay(Transform top, Material green)
        {
            var r = top.GetComponent<Renderer>();
            plain = green ? green : plain;
            r.sharedMaterial = Cloth(green);
            laid.RemoveAll(x => !x);
            laid.Add(r);
            return top;
        }
        static Material plain;

        static Func<float, float, Color> Weave(int k)
        {
            static Func<float, float, Color> Felt(int dark, int light) => (u, v) =>
                Color.Lerp(Rgb(dark), Rgb(light), Noise(u * 420, v * 420) * .55f + Noise(u * 160, v * 175) * .30f + Noise(u * 9, v * 9) * .15f);
            return k switch
            {
                1 => Felt(0x3e0c14, 0x7c2230),
                2 => Felt(0x0c1a3c, 0x264479),
                3 => Felt(0x1c1e22, 0x44484f),
                4 => Kilim,
                5 => (u, v) =>
                {
                    bool a = Mathf.Repeat(u * 14, 1) < .5f, b = Mathf.Repeat(v * 14, 1) < .5f;
                    return (a && b ? Rgb(0xa81e28) : a || b ? Rgb(0xd98a86) : Rgb(0xf0e8da)) * (.90f + .10f * Mathf.Sin(u * 1400) * Mathf.Sin(v * 1400));
                },
                6 => Iznik,
                7 => (u, v) =>
                {
                    float pores = Noise(u * 110, v * 110), wide = Noise(u * 14, v * 14), e = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                    var c = Color.Lerp(Rgb(0x4a2414), Rgb(0x7a4226), pores * .55f + wide * .45f) * (.80f + .20f * Mathf.Clamp01(e * 9));
                    bool gilt = e > .035f && e < .038f || e > .046f && e < .0475f; // yaldız şerit
                    return gilt ? Rgb(0xd0a050) : c;
                },
                _ => Felt(0x0c3f30, 0x1a6a50)
            };
        }

        // Kilim: iç içe basamaklı baklavalar ve kenar suyu.
        static Color Kilim(float u, float v)
        {
            const int N = 128;
            int x = (int)(u * N), y = (int)(v * N), e = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y));
            float yarn = .86f + .14f * Mathf.Sin(v * N * Mathf.PI * 4) * (.6f + .4f * Noise(u * 300, v * 300));
            Color red = Rgb(0x8e1f22), navy = Rgb(0x1d2b52), cream = Rgb(0xe6d6b0), ochre = Rgb(0xc88a2c), green = Rgb(0x2f5c44);
            Color c;
            if (e < 2) c = navy;
            else if (e < 12)
            {
                int along = e == Mathf.Min(x, N - 1 - x) ? y : x, tooth = Mathf.Abs(along % 12 - 6);
                c = e < 4 ? cream : e - 4 < tooth ? red : ochre;
            }
            else if (e < 14) c = cream;
            else
            {
                int cx = Mathf.Abs((x + 7) % 50 - 25), cy = Mathf.Abs((y + 7) % 50 - 25), d = cx / 2 + cy / 2;
                c = d < 3 ? cream : d < 5 ? ochre : d < 8 ? navy : d < 9 ? cream : d < 12 ? green : d < 13 ? cream : (cx + cy) % 17 == 0 ? ochre : red;
            }
            return c * yarn;
        }

        // Çini: beyaz sır üstünde mavi rumi göbekler ve mercan noktalar.
        static Color Iznik(float u, float v)
        {
            float x = Mathf.Repeat(u * 5, 1) - .5f, y = Mathf.Repeat(v * 5, 1) - .5f;
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float petal = .30f + .085f * Mathf.Cos(a * 8), inner = .15f + .045f * Mathf.Cos(a * 8 + Mathf.PI);
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y), corner = Mathf.Sqrt((ax - .5f) * (ax - .5f) + (ay - .5f) * (ay - .5f));
            Color white = Color.Lerp(Rgb(0xe9f0f2), Rgb(0xdbe6ea), Noise(u * 60, v * 60)), cobalt = Rgb(0x1a3f94), turq = Rgb(0x1f9aa6), coral = Rgb(0xc63a2c);
            if (Mathf.Min(.5f - ax, .5f - ay) < .006f) return Rgb(0xb8c4c8); // derz
            if (r < .045f) return coral;
            if (r < inner) return turq;
            if (r < inner + .018f) return white;
            if (r < petal) return cobalt;
            if (r < petal + .020f) return white;
            if (r < petal + .034f) return cobalt;
            return corner < .10f ? coral : corner < .115f ? white : corner < .19f + .03f * Mathf.Cos(a * 12) ? turq : white;
        }

        // ---------- Kart sırtı ----------

        /// <summary>Kartın arkası; sıfırıncısı kahvehanenin kırmızı destesidir (null döner, CardTable kendi dokusunu kullanır).</summary>
        internal static Texture2D Back()
        {
            int k = Get(Part.Back);
            if (k == 0) return null;
            return backs[k] ? backs[k] : backs[k] = Tex(360, 506, Print(k), TextureWrapMode.Clamp); // 74'e 104 milimetre
        }

        static Func<float, float, Color> Print(int k) => (u, v) =>
        {
            float x = u * 74, y = v * 104, e = Mathf.Min(Mathf.Min(x, 74 - x), Mathf.Min(y, 104 - y));
            bool dark = k is 4 or 7;
            var paper = dark ? Rgb(0x101014) : Rgb(0xf3ead6);
            if (e < 4 || e is >= 4.7f and < 5.6f) return paper;
            if (e < 4.7f) return k switch { 0 => Rgb(0x8a181e), 1 => Rgb(0x1b3f86), 2 => Rgb(0x1a3f94), 3 => Rgb(0x0f4fa8), 5 => Rgb(0x8e1f22), 6 => Rgb(0x7a1a16), _ => Rgb(0xd2a548) };
            // İki yarı aynıdır: kart ters çevrilince sırtı değişmez.
            float cx = x - 37, cy = y - 52;
            if (cy < 0) (cx, cy) = (-cx, -cy);
            return k switch
            {
                0 => Mathf.Repeat(cx + cy, 9) < 1.1f || Mathf.Repeat(cx - cy, 9) < 1.1f ? Rgb(0xb03436) : Rgb(0x8a181e),
                1 => Lattice(cx, cy), 2 => Tulip(cx, cy), 3 => Bead(cx, cy), 4 => Gilt(cx, cy), 5 => Rug(cx, cy), 6 => Glass(cx, cy), _ => Night(cx, cy)
            };
        };

        // ---------- Seçim sayfasındaki küçük örnekler ----------

        static readonly Texture2D[,] swatches = new Texture2D[4, 8];
        internal static Texture2D Swatch(Part p, int k)
        {
            ref var t = ref swatches[(int)p, k];
            if (t) return t;
            var paint = p switch
            {
                Part.Rack => Wood(k),
                Part.Tile => (_, _) => tiles[k],
                Part.Cloth => Weave(k),
                _ => Print(k)
            };
            // Istakanın bir ucu, örtünün dörtte biri, kartın ortası görünür.
            return t = Tex(96, 96, (u, v) => p switch { Part.Rack => paint(u * .2f, v), Part.Cloth => paint(.02f + u * .42f, .02f + v * .42f), Part.Back => paint(u, .15f + v * .70f), _ => paint(u, v) }, TextureWrapMode.Clamp);
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static Color Lattice(float x, float y)
        {
            float a = Mathf.Repeat(x + y, 7), b = Mathf.Repeat(x - y, 7);
            bool line = a < .7f || b < .7f, dot = Mathf.Abs(a - 3.85f) < .75f && Mathf.Abs(b - 3.85f) < .75f;
            return line ? Rgb(0x6f9ade) : dot ? Rgb(0xe8eefa) : Rgb(0x1b3f86);
        }

        static Color Tulip(float x, float y)
        {
            Color ground = Rgb(0xeef3f4), cobalt = Rgb(0x1a3f94), coral = Rgb(0xc8382a), leaf = Rgb(0x1f8a86);
            float r = Len(x, y);
            if (r < 9) return r < 2.2f ? coral : r < 5.2f + 1.4f * Mathf.Cos(Mathf.Atan2(y, x) * 8) ? cobalt : r > 8.2f ? cobalt : ground;
            // Göbekten yukarı üç lale.
            foreach (var (tx, ty, lean) in new[] { (0f, 34f, 0f), (-17f, 24f, .5f), (17f, 24f, -.5f) })
            {
                float px = x - tx, py = y - ty, c = Mathf.Cos(lean), s = Mathf.Sin(lean);
                (px, py) = (px * c - py * s, px * s + py * c);
                if (py > -7 && py < 9)
                {
                    float w = 4.6f * Mathf.Sqrt(Mathf.Clamp01((py + 7) / 7)) * (py > 1 ? 1 - .35f * (py - 1) / 8 : 1), notch = py - (4 + 5 * Mathf.Abs(Mathf.Cos(px * 1.05f)));
                    if (Mathf.Abs(px) < w && notch < 0) return Mathf.Abs(px) > w - .8f || notch > -.9f || Mathf.Abs(px) < .4f ? cobalt : coral;
                }
                if (py <= -7 && py > -16 && Mathf.Abs(px + Mathf.Sin(py * .35f) * .8f) < .55f) return leaf;
                float lx = Mathf.Abs(px) - 3.6f - (py + 11) * .25f;
                if (py > -15 && py < -5 && Mathf.Abs(lx) < 1.5f * (1 - Mathf.Abs(py + 10) / 5)) return leaf;
            }
            return Mathf.Repeat(x, 9.2f) < .8f && Mathf.Repeat(y + 2, 9.2f) < .8f ? Rgb(0x9fb6d8) : ground;
        }

        static Color Bead(float x, float y)
        {
            float gx = Mathf.Repeat(x + 8, 16) - 8, gy = Mathf.Repeat(y + 8, 16) - 8, r = Len(gx, gy);
            Color deep = Rgb(0x0b2f78), blue = Rgb(0x1558c0);
            if (r < 1.5f) return Rgb(0x0a0c14);
            if (r < 3.0f) return Rgb(0x58b8ea);
            if (r < 4.8f) return Rgb(0xf6f8fa);
            if (r < 7.0f) return Color.Lerp(blue, Rgb(0x2f7ce4), Mathf.Clamp01((gy - gx) / 12 + .3f));
            return Mathf.Abs(Mathf.Abs(gx) - Mathf.Abs(gy)) < .35f ? Rgb(0x2a62b8) : deep;
        }

        static Color Gilt(float x, float y)
        {
            Color black = Rgb(0x111116), gold = Color.Lerp(Rgb(0xb88430), Rgb(0xf0cc74), Mathf.Clamp01((x + y) / 60 + .4f));
            float r = Len(x, y), a = Mathf.Atan2(y, x);
            // Ortadan açılan yelpazeler.
            float fx = Mathf.Repeat(x + 7, 14) - 7, row = Mathf.Floor(y / 7), ox = row % 2 == 0 ? fx : Mathf.Repeat(x + 14, 14) - 7, oy = y - row * 7, f = Len(ox, oy);
            if (r < 12) return r > 11.3f || r < 9.6f && r > 9.1f ? gold : r < 7.4f + 1.2f * Mathf.Cos(a * 12) && r > 2 ? gold : black;
            return f is > 6.4f and < 7 or > 4.3f and < 4.7f or > 2.2f and < 2.6f ? gold : black;
        }

        static Color Rug(float x, float y)
        {
            int gx = Mathf.FloorToInt(Mathf.Abs(x) / 1.4f), gy = Mathf.FloorToInt(y / 1.4f), d = gx + gy % 24;
            int e = Mathf.Abs(gy % 24 - 12) + gx;
            return e < 3 ? Rgb(0xe6d6b0) : e < 5 ? Rgb(0xc88a2c) : e < 8 ? Rgb(0x1d2b52) : e < 9 ? Rgb(0xe6d6b0) : e < 13 ? Rgb(0x2f5c44) : e < 14 ? Rgb(0xe6d6b0) : d % 5 == 0 ? Rgb(0xc88a2c) : Rgb(0x8e1f22);
        }

        static Color Glass(float x, float y)
        {
            Color ground = Rgb(0x8a201a), dark = Rgb(0x74180f), cream = Rgb(0xf4e8d0);
            float gx = Mathf.Repeat(x + 11.5f, 23) - 11.5f, gy = Mathf.Repeat(y, 24) - 12;
            // İnce belli bardak: ağzı geniş, beli dar, altı yuvarlak; altında tabağı.
            float h = (gy + 6.5f) / 14, w = h is < 0 or > 1 ? 0 : h < .45f ? Mathf.Lerp(3.0f, 2.35f, Mathf.SmoothStep(0, 1, h / .45f)) + .9f * Mathf.Sin(Mathf.Clamp01(h / .30f) * Mathf.PI) : Mathf.Lerp(2.35f, 3.7f, Mathf.SmoothStep(0, 1, (h - .45f) / .55f));
            if (w > 0 && Mathf.Abs(gx) < w) return Mathf.Abs(gx) > w - .5f ? cream : h > .84f ? Rgb(0xf0d8b0) : gx < -w * .35f && gx > -w * .62f ? Rgb(0xf08a4a) : Rgb(0xc8400f);
            float plate = (gx * gx) / 46 + (gy + 7.6f) * (gy + 7.6f) / 2.6f;
            if (plate < 1) return plate > .55f ? cream : Rgb(0xc8a27a);
            return (Mathf.FloorToInt((x + 200) / 4) + Mathf.FloorToInt(y / 4)) % 2 == 0 ? ground : dark;
        }

        static Color Night(float x, float y)
        {
            var sky = Color.Lerp(Rgb(0x1a1c48), Rgb(0x0a0c24), Mathf.Clamp01(y / 46));
            var gold = Rgb(0xf2d27a);
            // Ortada yıldız göbeği, iki ucunda birer hilal.
            float mid = Len(x, y), turn = Mathf.Atan2(y, x);
            if (mid < 11) return mid > 10.2f || mid < 7.6f - 3.4f * Mathf.Abs(Mathf.Sin(turn * 4)) && mid > 1.4f ? gold : sky;
            if (Len(x, y - 27) < 8 && Len(x - 3.4f, y - 28) > 6.6f) return gold;
            foreach (var (sx, sy, size) in new[] { (3.6f, 28f, 2.6f), (-21f, 13f, 2.6f), (19f, 19f, 3.0f), (-17f, 29f, 2.0f), (24f, 37f, 2.2f), (-24f, 41f, 3.0f), (6f, 42f, 1.8f), (26f, 6f, 1.8f) })
            {
                float px = x - sx, py = y - sy, r = Len(px, py), a = Mathf.Atan2(px, py), k = Mathf.Abs(Mathf.Repeat(a / (Mathf.PI * 2) * 5, 1) - .5f) * 2;
                if (r < size * Mathf.Lerp(.42f, 1, Mathf.Pow(k, 1.4f))) return gold;
            }
            float cell = Noise(Mathf.Floor(x / 2.2f) * 7.3f + .5f, Mathf.Floor(y / 2.2f) * 5.1f + .5f), dx = Mathf.Repeat(x, 2.2f) - 1.1f, dy = Mathf.Repeat(y, 2.2f) - 1.1f;
            return cell > .82f && Len(dx, dy) < .28f ? Rgb(0xd8def8) : sky;
        }
    }
}
