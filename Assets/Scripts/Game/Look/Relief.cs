using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>
    /// Ayrıntılı yüzeyler: yolun, duvarın ve evin dokularına kabartma. Sokak dokularının daha ince çizilmiş birer eşi de vardır; ilk
    /// istendiğinde çizilir. Ayar kapanınca malzeme eski dokusuna döner.
    /// </summary>
    internal static class Relief
    {
        /// <summary>Bir yüzeyin ince hâli. Draw: (u, v) noktasının rengi ve yüksekliği (0–1); kenarları birbirini tutmalıdır.</summary>
        internal sealed class Fine
        {
            readonly Func<float, float, (Color tone, float high)> draw;
            readonly float depth;
            internal readonly float Shine;
            internal Texture2D Tone, Bump;
            internal Fine(Func<float, float, (Color, float)> draw, float depth, float shine) => (this.draw, this.depth, Shine) = (draw, depth, shine);
            internal Fine(Texture2D bump) => (Bump, Shine) = (bump, -1);

            internal void Ready()
            {
                if (Bump) return;
                const int n = 512;
                var tone = new Color32[n * n];
                var high = new float[n * n];
                Parallel.For(0, n, y =>
                {
                    for (int x = 0; x < n; x++)
                    {
                        var (c, h) = draw((x + .5f) / n, (y + .5f) / n);
                        c.a = 1;
                        (tone[y * n + x], high[y * n + x]) = (c, h);
                    }
                });
                Tone = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "İnce doku", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 };
                Tone.SetPixels32(tone);
                Tone.Apply(true, true);
                Bump = Press(high, n, depth);
            }
        }

        sealed class Skin
        {
            public Material M;
            public Texture Plain;
            public float Shine;
            public Fine F;
        }

        static readonly List<Skin> skins = new();
        static bool On => GraphicsLook.Is(GraphicsLook.Item.Relief);

        /// <summary>Malzemeyi ince hâline bağlar; ayar açıksa hemen giydirir.</summary>
        internal static Material Wear(Material m, Fine fine)
        {
            var s = new Skin { M = m, Plain = m.GetTexture("_BaseMap"), Shine = m.GetFloat("_Smoothness"), F = fine };
            skins.RemoveAll(o => !o.M);
            skins.Add(s);
            if (On) Put(s, true);
            return m;
        }

        /// <summary>Malzeme sonradan kabartma alabilir mi? Birleşen örgüsü ona göre hazırlanır.</summary>
        internal static bool Knows(Material m) => skins.Exists(s => s.M == m);

        /// <summary>Bir malzemenin boyanmış kopyası da aslıyla birlikte değişir.</summary>
        internal static void Follow(Material source, Material copy)
        {
            var s = skins.Find(o => o.M == source);
            if (s != null) skins.Add(new Skin { M = copy, Plain = s.Plain, Shine = s.Shine, F = s.F });
        }

        /// <summary>Eldeki dokunun açık koyusundan kabartma: koyu derz çukur, açık yüz tümsek.</summary>
        internal static void Emboss(Material m, Color[] tone, int n, float depth)
        {
            var high = new float[tone.Length];
            for (int i = 0; i < high.Length; i++) high[i] = tone[i].grayscale;
            Wear(m, new Fine(Press(high, n, depth)));
        }

        static void Put(Skin s, bool on)
        {
            if (on) s.F.Ready();
            if (s.F.Tone)
            {
                s.M.SetTexture("_BaseMap", on ? s.F.Tone : s.Plain);
                s.M.SetFloat("_Smoothness", on ? s.F.Shine : s.Shine);
            }
            s.M.SetTexture("_BumpMap", s.F.Bump);
            if (on) s.M.EnableKeyword("_NORMALMAP"); else s.M.DisableKeyword("_NORMALMAP");
        }

        internal static void Apply()
        {
            skins.RemoveAll(o => !o.M);
            foreach (var s in skins) Put(s, On);
        }

        /// <summary>Yükseklikten kabartma haritası; kenarları döner.</summary>
        internal static Texture2D Press(float[] high, int n, float depth)
        {
            var px = new Color32[n * n];
            Parallel.For(0, n, y =>
            {
                int up = (y + 1) % n * n, down = (y + n - 1) % n * n, row = y * n;
                for (int x = 0; x < n; x++)
                {
                    float dx = (high[row + (x + 1) % n] - high[row + (x + n - 1) % n]) * depth, dy = (high[up + x] - high[down + x]) * depth;
                    float k = 127.5f / Mathf.Sqrt(dx * dx + dy * dy + 1);
                    px[row + x] = new Color32((byte)(127.5f - dx * k), (byte)(127.5f - dy * k), (byte)(127.5f + k), 255);
                }
            });
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Kabartma", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // ---------- Kenarları birbirini tutan gürültü ----------

        internal static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 144269);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }

        internal static float Noise(float u, float v, int across, int up, int s)
        {
            float x = u * across, y = v * up;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float a = x - i, b = y - j;
            a = a * a * (3 - 2 * a);
            b = b * b * (3 - 2 * b);
            int i1 = (i + 1) % across, j1 = (j + 1) % up;
            i %= across;
            j %= up;
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, s), Hash(i1, j, s), a), Mathf.Lerp(Hash(i, j1, s), Hash(i1, j1, s), a), b);
        }

        static float Cloud(float u, float v, int n, int s) => .55f * Noise(u, v, n, n, s) + .30f * Noise(u, v, n * 2, n * 2, s + 1) + .15f * Noise(u, v, n * 4, n * 4, s + 2);
        static float Step(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        // ---------- Sokağın yüzeyleri ----------

        /// <summary>Asfalt: iri taneli, yer yer yamalı, ince ve seyrek çatlaklı.</summary>
        internal static readonly Fine Asphalt = new((u, v) =>
        {
            float grit = Noise(u, v, 210, 210, 3), stone = Noise(u, v, 120, 120, 5), wide = Cloud(u, v, 4, 7);
            float g = .205f + .055f * wide + .045f * grit + .10f * Step(.80f, .95f, stone);
            float patch = Step(.62f, .66f, Noise(u, v, 3, 3, 11));
            g *= 1 - .13f * patch;
            float crack = Mathf.Abs(Cloud(u, v, 5, 21) - .5f), where = Step(.55f, .72f, Noise(u, v, 4, 4, 31));
            float cut = (1 - Step(.002f, .009f, crack)) * where;
            g *= 1 - .5f * cut;
            return (new Color(g, g * .995f, g * 1.035f), .45f * grit + .55f * stone - .9f * cut - .1f * patch);
        }, 1.5f, .24f);

        // Sıra sıra taş: derzden uzaklığı (0 derzde, 1 taşın üstünde) ve taşın kimliğini verir.
        static (float top, int col, int row, float a, float b) Course(float u, float v, int across, int up, float gap, float round)
        {
            float y = v * up;
            int row = Mathf.FloorToInt(y);
            float x = u * across + (row % 2) * .5f;
            int col = Mathf.FloorToInt(x);
            float a = x - col, b = y - row, long_ = up / (float)across;
            float dx = Mathf.Min(a, 1 - a) * long_ - gap, dy = Mathf.Min(b, 1 - b) - gap;
            float d = dx < round && dy < round ? round - Mathf.Sqrt((round - dx) * (round - dx) + (round - dy) * (round - dy)) : Mathf.Min(dx, dy);
            return (Step(0, round, d), col % across, row, a, b);
        }

        /// <summary>Kaldırım: kenarı pahlı kilit parke.</summary>
        internal static readonly Fine Pavers = new((u, v) =>
        {
            var (top, col, row, _, _) = Course(u, v, 4, 8, .035f, .13f);
            float id = Hash(col, row, 5), other = Hash(col, row, 9), rough = Noise(u, v, 170, 170, 3), soil = Cloud(u, v, 5, 13);
            var c = Color.Lerp(new Color(.60f, .50f, .45f), new Color(.66f, .43f, .37f), id);
            if (other > .84f) c = Color.Lerp(c, new Color(.56f, .54f, .52f), .7f);
            c *= (.90f + .16f * other) * (.90f + .12f * rough) * (1 - .16f * Step(.52f, .78f, soil));
            var joint = new Color(.30f, .26f, .22f) * (.8f + .4f * rough);
            return (Color.Lerp(joint, c, Step(.05f, .45f, top)), .82f * top + .10f * rough + .08f * id);
        }, 3.2f, .16f);

        /// <summary>Toprak: nemli koyu yamalar, ince ot ve çakıl.</summary>
        internal static readonly Fine Dirt = new((u, v) =>
        {
            float wide = Cloud(u, v, 4, 5), fine = Cloud(u, v, 26, 9), pebble = Step(.80f, .90f, Noise(u, v, 64, 64, 17)), blade = Noise(u, v, 190, 60, 23);
            var c = Color.Lerp(new Color(.37f, .29f, .20f), new Color(.33f, .40f, .19f), Step(.40f, .62f, wide));
            c *= .72f + .34f * fine + .18f * blade;
            c = Color.Lerp(c, new Color(.52f, .48f, .42f), pebble * .7f);
            return (c, .5f * fine + .2f * blade + .5f * pebble);
        }, 2.2f, .06f);

        /// <summary>Tuğla: yuvarlanmış köşeler, açık harç.</summary>
        internal static readonly Fine Brick = new((u, v) =>
        {
            var (top, col, row, _, _) = Course(u, v, 8, 16, .06f, .14f);
            float id = Hash(col, row, 3), burnt = Hash(col, row, 7), rough = Noise(u, v, 200, 200, 11), soot = Cloud(u, v, 4, 19);
            var c = Color.Lerp(new Color(.56f, .25f, .17f), new Color(.68f, .35f, .23f), id);
            if (burnt > .88f) c *= .74f;
            c *= (.88f + .16f * rough) * (1 - .14f * Step(.55f, .8f, soot));
            var lime = new Color(.62f, .58f, .52f) * (.86f + .2f * rough);
            return (Color.Lerp(lime, c, Step(.10f, .5f, top)), .8f * top + .2f * rough);
        }, 3.0f, .12f);

        /// <summary>Kepenk: yuvarlak dilimli sac, dibi hafif paslı.</summary>
        internal static readonly Fine Shutter = new((u, v) =>
        {
            float s = v * 16 % 1, bow = Mathf.Sqrt(Mathf.Max(0, 1 - (2 * s - 1) * (2 * s - 1))), run = Noise(u, v, 46, 3, 5), rust = Step(.60f, .85f, Noise(u, v, 6, 3, 9)) * (.4f + .6f * Noise(u, v, 60, 40, 13));
            float g = (.50f + .12f * bow) * (.94f + .10f * run);
            return (Color.Lerp(new Color(g, g * .99f, g * .97f), new Color(.46f, .32f, .22f), .40f * rust), bow * .9f + .03f * rust);
        }, 3.4f, .42f);

        /// <summary>Kahvehane karosu: derzleri çökük, sırrı aşınmış.</summary>
        internal static readonly Fine TileFloor = new((u, v) =>
        {
            float x = u * 8, y = v * 8;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float a = x - i, b = y - j, edge = Mathf.Min(Mathf.Min(a, 1 - a), Mathf.Min(b, 1 - b)), top = Step(.012f, .055f, edge);
            float worn = Cloud(u, v, 6, 5), rough = Noise(u, v, 160, 160, 9);
            var c = (i + j) % 2 == 0 ? new Color(.47f, .37f, .27f) : new Color(.74f, .68f, .56f);
            c *= (.86f + .10f * Hash(i, j, 3)) * (.88f + .16f * worn) * (.97f + .05f * rough);
            return (Color.Lerp(new Color(.26f, .22f, .18f), c, Step(.1f, .6f, top)), .8f * top + .06f * rough);
        }, 2.4f, .34f);

        /// <summary>Sıva: mala izli, ince taneli; renk malzemeden gelir.</summary>
        internal static readonly Fine Plaster = new((u, v) =>
        {
            float grain = Noise(u, v, 230, 230, 3), trowel = Cloud(u, v, 14, 7), wide = Cloud(u, v, 3, 11), run = Noise(u, v, 24, 2, 15);
            float g = .95f + .05f * (trowel - .5f) + .035f * (grain - .5f) - .07f * Step(.52f, .82f, wide) - .05f * Step(.62f, .9f, run);
            return (new Color(g, g * .995f, g * .985f), .35f * grain + .65f * trowel);
        }, .85f, .10f);
    }
}
