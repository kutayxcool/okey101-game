using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kumarhane takımının çizimi: on iki logo, çipin yüzü ve kenarı, kart sırtı. Hepsi burada çizilir; dışarıdan resim yoktur.
    // Çip tek ağdır: dokunun sol yarısı yüzü, sağ yarısı kenarıdır.
    internal static class HouseArt
    {
        internal static readonly string[] BadgeNames = { "Fener", "Yakamoz", "Martı", "Lale", "Nazar", "Taç", "Zar", "Çapa", "Yıldız", "Balık", "İnci", "Maça" };
        internal static readonly string[] InkNames = { "Altın", "Gümüş", "Bakır", "Beyaz", "Kırmızı", "Lacivert", "Yeşil", "Siyah" };
        internal static readonly string[] ToneNames = { "Klasik", "Boğaz", "Gül", "Gece", "Toprak", "Şeker", "Zümrüt", "Bayram" };
        internal static readonly string[] EdgeNames = { "Altı Şerit", "Sekiz Kare", "Elmas", "Dalga", "Nokta", "Çift Şerit" };
        internal static readonly string[] BackNames = { "Kafes", "Işın", "Dalga", "Pul", "Elmas", "Şerit" };
        internal static readonly string[] BackToneNames = { "Bordo", "Lacivert", "Yeşil", "Siyah", "Mor", "Turkuaz", "Kahve", "Gri" };

        internal static readonly int[] Inks = { 0xd6a640, 0xcfd6dc, 0xc07a48, 0xf6f2e8, 0xb4232a, 0x1c3a80, 0x1f7048, 0x18181c };
        // Beş değer: küçükten büyüğe.
        internal static readonly int[][] Tones =
        {
            new[] { 0x9a1620, 0x24499a, 0x17704a, 0x1a1a1f, 0xc08f2e }, new[] { 0x2f86a6, 0x1d4f80, 0x67b3ae, 0x122a4a, 0xdfd6bc },
            new[] { 0xc95f7e, 0x8f2746, 0xe2a7b2, 0x4a1a30, 0xe6cfa6 }, new[] { 0x2a2f5a, 0x4d3a86, 0x15161f, 0x6d7ab8, 0xb9a25a },
            new[] { 0xa3532e, 0x6b4a2c, 0xc99a55, 0x3a2a20, 0x74804a }, new[] { 0xe56f8f, 0x5fb4e0, 0xf0b84a, 0x8a6bd0, 0x62bf8a },
            new[] { 0x147a58, 0x0d4a3a, 0x6fb98a, 0x10201c, 0xd0a94e }, new[] { 0xc8202a, 0x1f6fd0, 0xf2b01e, 0x2a9a4a, 0x7a2f96 }
        };
        internal static readonly int[] BackTones = { 0x7c1420, 0x18356e, 0x145a40, 0x141418, 0x4a2470, 0x137a80, 0x573420, 0x4a5058 };

        static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static bool Bar(float x, float y, float x0, float x1, float y0, float y1) => x > x0 && x < x1 && y > y0 && y < y1;

        // ---------- Logolar: -1…1 karesi ----------

        internal static bool Mark(int k, float x, float y)
        {
            float ax = Mathf.Abs(x), r = Len(x, y);
            switch (k)
            {
                case 0: // fener: çizgili kule, ışıklık, iki yana huzme
                {
                    if (Bar(x, y, -.42f, .42f, -.86f, -.74f)) return true;
                    if (y is > -.72f and < .26f) return ax < .155f - y * .115f && Mathf.Repeat(y + .72f, .33f) > .055f;
                    if (Bar(ax, y, -1, .27f, .29f, .37f) || Bar(ax, y, -1, .135f, .40f, .62f)) return true;
                    if (y is > .65f and < .88f) return ax < (.88f - y) * .95f;
                    return ax is > .24f and < .92f && Mathf.Abs(y - .51f) < .03f + (ax - .24f) * .22f && Mathf.Abs(Mathf.Abs(y - .51f) - (ax - .24f) * .08f) > .014f;
                }
                case 1: // yakamoz: hilal ve suda üç dalga
                    if (Len(x, y - .34f) < .46f && Len(x - .17f, y - .44f) > .39f) return true;
                    for (int i = 0; i < 3; i++) if (ax < .82f - i * .17f && Mathf.Abs(y + .30f + i * .21f - .05f * Mathf.Sin(x * 11 + i * 1.6f)) < .046f) return true;
                    return false;
                case 2: // martı: açık kanatlar ve altta dalga
                {
                    if (ax < .94f && y > -.35f)
                    {
                        float wing = .10f + .42f * Mathf.Sin(Mathf.Clamp01(ax / .94f) * Mathf.PI * .72f), thick = .17f * Mathf.Pow(1 - ax / .96f, .7f);
                        if (y < wing + thick * .35f && y > wing - thick) return true;
                    }
                    if (Len(x / .13f, (y + .02f) / .30f) < 1 || Len(x, y - .27f) < .10f) return true;
                    return ax < .70f && Mathf.Abs(y + .62f - .055f * Mathf.Sin(x * 12)) < .05f;
                }
                case 3: // lale
                {
                    if (y > -.18f && y < .86f)
                    {
                        float w = .50f * Mathf.Sqrt(Mathf.Clamp01((y + .18f) / .36f)) * (y > .3f ? 1 - (y - .3f) * .34f : 1);
                        float top = .52f + .33f * Mathf.Abs(Mathf.Cos(x * 7.4f)), seam = Mathf.Abs(ax - .17f - (y - .1f) * .12f);
                        if (ax < w && y < top) return seam > .024f || y < .02f;
                    }
                    if (ax < .042f && y is > -.90f and <= -.18f) return true;
                    float leaf = ax - .06f - (y + .86f) * .55f; // iki yana açılan yaprak
                    return y is > -.86f and < -.18f && Mathf.Abs(leaf) < .13f * Mathf.Sin(Mathf.Clamp01((y + .86f) / .68f) * Mathf.PI);
                }
                case 4: return r < .90f && r > .66f || r < .50f && r > .27f || r < .14f; // nazar
                case 5: // taç
                {
                    if (Bar(ax, y, -1, .72f, -.66f, -.48f)) return true;
                    foreach (var (bx, by, br) in new[] { (0f, .70f, .105f), (.76f, .46f, .095f) }) if (Len(ax - bx, y - by) < br) return true;
                    if (y < -.42f || ax > .80f) return false;
                    float peak = ax < .38f ? Mathf.Lerp(.56f, -.04f, ax / .38f) : Mathf.Lerp(-.04f, .36f, (ax - .38f) / .38f);
                    return y < peak && ax < .70f + (y + .42f) * .10f && Len(x, y + .22f) > .085f && Len(ax - .44f, y + .24f) > .06f;
                }
                case 6: // zar: köşesi yuvarlak, hafif dönük, beş gözlü
                {
                    const float c = .966f, s = .259f;
                    float u = x * c - y * s, v = x * s + y * c, dx = Mathf.Max(Mathf.Abs(u) - .50f, 0), dy = Mathf.Max(Mathf.Abs(v) - .50f, 0);
                    if (Len(dx, dy) > .18f) return false;
                    return Len(u, v) > .125f && Len(Mathf.Abs(u) - .36f, Mathf.Abs(v) - .36f) > .125f;
                }
                case 7: // çapa
                {
                    float ring = Len(x, y - .68f);
                    if (ring is > .10f and < .20f) return true;
                    if (Bar(ax, y, -1, .066f, -.80f, .50f) || Bar(ax, y, -1, .34f, .28f, .40f)) return true;
                    float a = Len(x, y + .12f);
                    if (y < -.14f && a is > .56f and < .71f && ax < .66f) return true;
                    return ax is > .44f and < .86f && y > -.36f && y < .06f && y < .02f - Mathf.Abs(ax - .64f) * 1.75f; // uçtaki tırnak
                }
                case 8: // sekiz köşeli yıldız, içinde halka
                {
                    float q = Mathf.Max(ax, Mathf.Abs(y)), d = (ax + Mathf.Abs(y)) * .7071f, star = Mathf.Min(q, d);
                    return star < .66f && star > .54f || star < .46f && r > .20f || r < .11f;
                }
                case 9: // balık
                {
                    float body = Len((x + .12f) / .66f, y / .36f);
                    if (body < 1) return Len(x + .50f, y - .08f) > .065f && Mathf.Abs(Len(x + .74f, y) - .47f) > .026f && (x < -.15f || Mathf.Abs(Mathf.Repeat(x + .06f, .22f) - .11f) > .020f || Mathf.Abs(y) > .22f);
                    if (x is > .48f and < .92f && Mathf.Abs(y) < (x - .42f) * .88f && Mathf.Abs(y) > (x - .72f) * 1.1f) return true;
                    return Bar(x, y, -.24f, .22f, .28f, .54f) && y < .54f - Mathf.Abs(x + .1f) * .8f;
                }
                case 10: // inci: açık istiridye
                {
                    float px = x, py = y + .56f, pr = Len(px, py), a = Mathf.Atan2(px, py);
                    if (Len(x, y + .38f) < .20f) return true;
                    if (Mathf.Abs(a) < 1.24f && pr > .40f && pr < 1.24f + .06f * Mathf.Abs(Mathf.Cos(a * 5.1f)) - Mathf.Abs(a) * .10f) return Mathf.Abs(Mathf.Repeat(a / .308f + .5f, 1) - .5f) > .075f / pr + .02f || pr > 1.16f;
                    return Bar(ax, y, -1, .46f, -.80f, -.66f);
                }
                default: // maça
                {
                    float up = y - .02f;
                    if (Len(ax - .33f, y + .20f) < .345f) return true;
                    if (y is > -.22f and < .88f && ax < .66f * Mathf.Pow(Mathf.Clamp01((.88f - y) / 1.06f), .82f)) return true;
                    return up < -.2f && y > -.86f && ax < .06f + .26f * Mathf.Pow(Mathf.Clamp01((-.28f - y) / .58f), 2.2f);
                }
            }
        }

        // ---------- Kenar deseni: a tur (0…1), t kenar boyunca (0 alt, 1 üst) ----------

        static bool EdgeMark(int k, float a, float t)
        {
            float Cell(int n, out float c) { float p = a * n; c = Mathf.Repeat(p, 1) - .5f; return Mathf.Abs(c); }
            float m = Mathf.Abs(t - .5f), at;
            switch (k)
            {
                case 0: return Cell(6, out _) < .17f;
                case 1: at = Cell(16, out float s); return (Mathf.FloorToInt(a * 16) & 1) == 0 ? at < .5f && m < .28f : false;
                case 2: return Cell(8, out _) * 1.9f + m * 1.1f < .52f;
                case 3: return Mathf.Abs(t - .5f - .26f * Mathf.Sin(a * Mathf.PI * 2 * 10)) < .15f;
                case 4: at = Cell(12, out _); return Len(at * 2.4f, m * 1.3f) < .36f;
                default: at = Cell(6, out _); return at < .26f && at > .09f;
            }
        }

        /// <summary>Çipin yüzü: r merkezden uzaklık (kenarda 1).</summary>
        static Color Face(HouseStyle s, int tone, float x, float y)
        {
            float r = Len(x, y), a = Mathf.Repeat(Mathf.Atan2(x, y) / (2 * Mathf.PI), 1);
            Color ground = Rgb(tone), mark = Mark(ground), ink = s.badge < 0 ? mark : Rgb(Inks[s.ink]);
            if (r > .985f) return ground * .72f;
            if (r > .78f) return EdgeMark(s.edge, a, Mathf.InverseLerp(.78f, 1.02f, r)) ? mark : ground;
            if (r > .74f) return ground * .80f;
            if (r > .715f) return ink;
            // Göbek: çipin renginin koyusu üstünde ince ışınlar, ortada logo.
            float ray = Mathf.Repeat(a * 48, 1) < .5f ? 1.04f : .96f;
            var core = ground * (Bright(ground) > .62f ? .84f : .56f);
            if (Clash(core, ink)) core = Bright(ink) < .4f ? Rgb(0xefe6d0) : Rgb(0x1c1a20);
            core *= ray;
            if (s.badge < 0) return r < .30f && Mathf.Abs(x) + Mathf.Abs(y) < .30f ? ink : core;
            return Mark(s.badge, x / .56f, y / .56f) ? ink : core;
        }

        static float Bright(Color c) => c.r * .3f + c.g * .59f + c.b * .11f;
        static bool Clash(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .70f;
        static Color Mark(Color ground) => Bright(ground) > .66f ? Rgb(0x2a3a70) : Rgb(0xf2ecdc);

        // ---------- Kart sırtı ----------

        static Color Back(HouseStyle s, float u, float v)
        {
            float x = u * 74, y = v * 104, e = Mathf.Min(Mathf.Min(x, 74 - x), Mathf.Min(y, 104 - y));
            Color paper = Rgb(0xf5eedd), ground = Rgb(BackTones[s.backTone]), ink = Rgb(Inks[s.ink]), pale = Color.Lerp(ground, ink, .42f);
            if (Clash(ground, ink)) { ink = paper; pale = Color.Lerp(ground, paper, .35f); }
            if (e < 4 || e is >= 5.6f and < 6.3f) return paper;
            if (e < 5.6f) return ground;
            // İki yarı aynıdır: kart ters dönünce sırtı değişmez.
            float cx = x - 37, cy = y - 52;
            if (cy < 0) (cx, cy) = (-cx, -cy);
            float d = Len(cx, cy - 21);
            if (d < 13.2f) return d > 12.4f ? ink : d > 11.6f ? ground : Mark(s.badge, cx / 9.2f, (cy - 21) / 9.2f) ? ink : ground * .74f;
            if (cy < .5f) return ink;
            float r = Len(cx, cy);
            bool line = s.back switch
            {
                0 => Mathf.Repeat(cx + cy, 6) < .8f || Mathf.Repeat(cx - cy, 6) < .8f,
                1 => Mathf.Repeat(Mathf.Atan2(cy, cx) * 36 / Mathf.PI, 2) < 1,
                2 => Mathf.Abs(Mathf.Repeat(cy + 1.3f * Mathf.Sin(cx * .55f), 4.4f) - 2.2f) < .55f,
                3 => Mathf.Abs(Len(Mathf.Repeat(cx + (Mathf.FloorToInt(cy / 4) & 1) * 4, 8) - 4, Mathf.Repeat(cy, 4)) - 4) < .5f,
                4 => Mathf.Abs(Mathf.Repeat(cx, 8) - 4) + Mathf.Abs(Mathf.Repeat(cy, 12) - 6) * .67f is < 1.2f or (> 2.9f and < 3.6f),
                _ => Mathf.Repeat(cx + 1.4f, 7) < 2.8f
            };
            return line ? pale : r < 0 ? ink : ground;
        }

        // ---------- Dokular ----------

        static Texture2D Tex(int w, int h, Func<float, float, Color> at)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[w * h];
            // Her nokta dokuz örneğin ortalamasıdır: logo ve desen kırık durmaz.
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = default;
                    float a = 0;
                    for (int i = 0; i < 9; i++) { var p = at((x + (i % 3 + .5f) / 3) / w, (y + (i / 3 + .5f) / 3) / h); c += p * p.a; a += p.a; }
                    if (a > 0) c /= a;
                    c.a = a / 9;
                    px[y * w + x] = c;
                }
            });
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static readonly Dictionary<int, Material> coats = new();
        static readonly Dictionary<int, Texture2D> art = new();
        static Texture2D Get(int key, Func<Texture2D> make) => art.TryGetValue(key, out var t) && t ? t : art[key] = make();
        static int ChipKey(HouseStyle s, int tone) => (((s.badge + 1) * 16 + s.ink) * 8 + s.edge) * 0x1000 ^ tone * 31;

        /// <summary>Basılmamış salonun çipi: logosuz, ortasında küçük elmas.</summary>
        internal static readonly HouseStyle Plain = new() { badge = -1 };
        /// <summary>Risk - Rich'in çipi.</summary>
        internal static readonly HouseStyle Rich = new() { badge = 5, ink = 0, edge = 5 };
        internal static HouseStyle Of(Venue v) => v != null && v.Branded ? v.Look : Plain;
        /// <summary>Bulunulan salonun takımı: kendi sarayımız, Risk - Rich ya da logosuz.</summary>
        internal static HouseStyle Here
        {
            get
            {
                if (!CareerMode.Active || CareerMode.State is not { } s) return Plain;
                return s.Place == CareerPlace.Fener ? Of(s.VenueOf(VenueKind.Kumarhane)) : s.InRisk ? Rich : Plain;
            }
        }

        static Material backing;
        /// <summary>Kart sırtı: takımı olan salonda onun kartı, başka yerde oyuncunun kendi seçtiği.</summary>
        internal static Material CardBack(Material own)
        {
            var s = Here;
            if (s.badge < 0) return own;
            if (!backing) backing = new Material(own) { name = "Salon kartı" };
            var tex = BackTex(s);
            if (backing.GetTexture("_BaseMap") != tex) backing.SetTexture("_BaseMap", tex);
            return backing;
        }

        static readonly Dictionary<int, Material> prints = new();
        static Mesh sheet;
        /// <summary>Çuhaya basılı logo.</summary>
        internal static void Felt(Transform p, HouseStyle s, Vector3 at, Quaternion turn, float size)
        {
            if (s.badge < 0 || !(Resources.Load<Shader>("Shaders/MasaYazisi") is { } shader)) return;
            int key = s.badge << 4 | s.ink;
            if (!prints.TryGetValue(key, out var m) || !m)
            {
                var c = Rgb(Inks[s.ink]);
                c.a = .80f;
                prints[key] = m = new Material(shader) { name = "Çuha logosu", mainTexture = BadgePic(s.badge, s.ink) };
                m.SetColor("_Color", c);
            }
            if (!sheet)
            {
                sheet = new Mesh { name = "Logo" };
                sheet.SetVertices(new List<Vector3> { new(-.5f, 0, -.5f), new(-.5f, 0, .5f), new(.5f, 0, .5f), new(.5f, 0, -.5f) });
                sheet.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                sheet.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
                sheet.SetUVs(0, new List<Vector2> { new(0, 0), new(0, 1), new(1, 1), new(1, 0) });
                sheet.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                sheet.RecalculateBounds();
            }
            var t = PlaceKit.Put(p, "Çuha logosu", sheet, m, at);
            t.localRotation = turn;
            t.localScale = new Vector3(size, 1, size);
        }
        internal static int Tone(HouseStyle s, int n) => Tones[s.badge < 0 ? 0 : s.tones][(n % 5 + 5) % 5];

        /// <summary>Çipin yüzü (sol yarı) ve sarılan kenarı (sağ yarı).</summary>
        internal static Texture2D ChipTex(HouseStyle s, int tone) => Get(ChipKey(s, tone), () =>
        {
            var look = s.Copy();
            Color ground = Rgb(tone), mark = Mark(ground);
            int w = s.badge < 0 ? 256 : 512; // logosuz çip küçük dokuyla yetinir
            return Tex(w, w / 2, (u, v) => u < .5f ? Opaque(Face(look, tone, u * 4 - 1, v * 2 - 1)) : Opaque(v is < .05f or > .95f ? ground * .7f : EdgeMark(look.edge, (u - .5f) * 2, v) ? mark : ground));
        });

        /// <summary>Telefondaki ve sayfadaki yuvarlak örnek.</summary>
        internal static Texture2D ChipPic(HouseStyle s, int tone) => Get(ChipKey(s, tone) ^ 0x40000000, () => { var look = s.Copy(); return Tex(160, 160, (u, v) => { float x = u * 2 - 1, y = v * 2 - 1; return Len(x, y) > 1 ? default : Opaque(Face(look, tone, x, y)); }); });
        internal static Texture2D BadgePic(int badge, int ink) => Get(0x20000000 | badge << 8 | ink, () => Tex(160, 160, (u, v) => Mark(badge, u * 2.1f - 1.05f, v * 2.1f - 1.05f) ? Rgb(Inks[ink]) : default));
        internal static Texture2D BackPic(HouseStyle s) => Get(0x50000000 | BackKey(s), () => { var look = s.Copy(); return Tex(148, 208, (u, v) => Opaque(Back(look, u, v))); });
        static int BackKey(HouseStyle s) => ((s.badge * 16 + s.ink) * 8 + s.back) * 8 + s.backTone;

        /// <summary>Seçim sayfasında biriken örnekleri bırakır; sayfa yeniden çizilirken çağrılır.</summary>
        internal static void Forget()
        {
            if (art.Count < 140) return;
            var old = new List<int>();
            foreach (var (key, t) in art) if ((key & 0x40000000) != 0) { UnityEngine.Object.Destroy(t); old.Add(key); }
            foreach (int key in old) art.Remove(key);
        }

        internal static Texture2D BackTex(HouseStyle s) => Get(0x30000000 | BackKey(s), () => { var look = s.Copy(); return Tex(360, 506, (u, v) => Opaque(Back(look, u, v))); });

        static Color Opaque(Color c) { c.a = 1; return c; }

        internal static Material Coat(HouseStyle s, int tone)
        {
            int key = ChipKey(s, tone);
            if (coats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Bootstrap.Current.lit) { name = "Çip" };
            m.SetTexture("_BaseMap", ChipTex(s, tone));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", .42f);
            return coats[key] = m;
        }

        static Material lit;
        /// <summary>Tabeladaki madalyon: gece kendi içinden aydınlanır.</summary>
        internal static Material Lit(HouseStyle s, int tone)
        {
            if (!lit) lit = new Material(Bootstrap.Current.unlit) { name = "Madalyon" };
            lit.SetTexture("_BaseMap", ChipTex(s, tone));
            lit.SetColor("_BaseColor", new Color(.94f, .91f, .84f));
            return lit;
        }

        // ---------- Çipin ağı: çapı ve kalınlığı 1 ----------

        static Mesh chip;
        internal static Mesh Chip
        {
            get
            {
                if (chip) return chip;
                const int N = 28;
                const float Soft = .035f; // pahlı kenar
                var at = new List<Vector3>();
                var normal = new List<Vector3>();
                var uv = new List<Vector2>();
                var tri = new List<int>();
                foreach (int s in new[] { 1, -1 })
                {
                    int first = at.Count;
                    at.Add(new(0, s * .5f, 0)); normal.Add(new(0, s, 0)); uv.Add(new(.25f, .5f));
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i * 2 * Mathf.PI / N, x = Mathf.Sin(a), z = Mathf.Cos(a);
                        at.Add(new(x * (.5f - Soft), s * .5f, z * (.5f - Soft))); normal.Add(new(0, s, 0)); uv.Add(new(.25f + x * .232f, .5f + s * z * .464f));
                        if (i == 0) continue;
                        tri.Add(first); tri.Add(first + (s > 0 ? i : i + 1)); tri.Add(first + (s > 0 ? i + 1 : i));
                    }
                }
                int side = at.Count;
                // Dört halka: üst pah, düz kenar, alt pah.
                var rows = new[] { (.5f - Soft, .5f, .8f, 1f), (.5f, .36f, .25f, .90f), (.5f, -.36f, -.25f, .10f), (.5f - Soft, -.5f, -.8f, 0f) };
                foreach (var (r, y, up, v) in rows)
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i * 2 * Mathf.PI / N, x = Mathf.Sin(a), z = Mathf.Cos(a);
                        at.Add(new(x * r, y, z * r)); normal.Add(new Vector3(x, up, z).normalized); uv.Add(new(.502f + .496f * i / N, .01f + v * .98f));
                    }
                for (int k = 0; k < rows.Length - 1; k++)
                    for (int i = 0; i < N; i++)
                    {
                        int a = side + k * (N + 1) + i, b = a + N + 1;
                        tri.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
                chip = new Mesh { name = "Çip" };
                chip.SetVertices(at);
                chip.SetNormals(normal);
                chip.SetUVs(0, uv);
                chip.SetTriangles(tri, 0);
                chip.RecalculateBounds();
                return chip;
            }
        }

        /// <summary>Bir çip. turn: elle konmuş gibi hafif dönük durur.</summary>
        internal static Transform Put(Transform p, HouseStyle s, int tone, Vector3 at, float diameter, float thick, float turn = 0)
        {
            var t = PlaceKit.Put(p, "Çip", Chip, Coat(s, tone), at, turn);
            t.localScale = new Vector3(diameter, thick, diameter);
            return t;
        }
    }
}
