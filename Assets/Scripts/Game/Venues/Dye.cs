using System;
using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Boyanabilen doku biçimi: hangi pikselin hangi renkten olduğu ve gölgesi bir kez hesaplanır, renk değişince
    // yalnızca yeniden boyanır. mix 0: ana renk, 1: ikinci renk; tone parlaklık; own: biçimin değişmeyen kendi rengi.
    internal sealed class Pattern
    {
        internal struct Dot { public float Mix, Tone; public Color Own; public float OwnMix; }

        internal readonly int Side;
        internal readonly float Smooth;
        readonly Func<float, float, Dot> f;
        byte[] mix, own;
        float[] tone;
        Color32[] ownColor;

        Pattern(int side, float smooth, Func<float, float, Dot> f) { Side = side; Smooth = smooth; this.f = f; }

        void Bake()
        {
            if (mix != null) return;
            int n = Side * Side;
            mix = new byte[n];
            tone = new float[n];
            own = new byte[n];
            ownColor = new Color32[n];
            System.Threading.Tasks.Parallel.For(0, Side, y =>
            {
                for (int x = 0; x < Side; x++)
                {
                    var d = f((x + .5f) / Side, (y + .5f) / Side);
                    int i = y * Side + x;
                    mix[i] = (byte)(Mathf.Clamp01(d.Mix) * 255);
                    tone[i] = d.Tone;
                    own[i] = (byte)(Mathf.Clamp01(d.OwnMix) * 255);
                    ownColor[i] = d.Own;
                }
            });
        }

        internal void Paint(Color32[] to, int a, int b)
        {
            Bake();
            float ar = a >> 16 & 255, ag = a >> 8 & 255, ab = a & 255, br = b >> 16 & 255, bg = b >> 8 & 255, bb = b & 255;
            for (int i = 0; i < to.Length; i++)
            {
                float m = mix[i] / 255f, o = own[i] / 255f, t = tone[i];
                var c = ownColor[i];
                float r = ar + (br - ar) * m, g = ag + (bg - ag) * m, l = ab + (bb - ab) * m;
                to[i] = new Color32(Clip((r + (c.r - r) * o) * t), Clip((g + (c.g - g) * o) * t), Clip((l + (c.b - l) * o) * t), 255);
            }
            static byte Clip(float v) => v <= 0 ? (byte)0 : v >= 255 ? (byte)255 : (byte)v;
        }

        // ---------- Gürültü (kenarları birbirine eklenir) ----------

        static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1);
        static int Mod(int a, int n) => (a % n + n) % n;

        // u, v 0–1; k karedeki göz sayısı (dokunun iki kenarında aynı değer çıkar).
        static float Noise(float u, float v, int kx, int ky, int seed = 0)
        {
            float x = u * kx, y = v * ky;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float At(int a, int b) => Hash(Mod(a, kx) + seed * 57, Mod(b, ky) + seed * 113);
            return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
        }

        static float Cloud(float u, float v, int k, int seed = 0) =>
            .5f * Noise(u, v, k, k, seed) + .27f * Noise(u, v, k * 2, k * 2, seed + 1) + .15f * Noise(u, v, k * 4, k * 4, seed + 2) + .08f * Noise(u, v, k * 8, k * 8, seed + 3);

        static float Grain(float u, float v, int kx, int ky, int seed) => .6f * Noise(u, v, kx, ky, seed) + .4f * Noise(u, v, kx * 3, ky * 3, seed + 5);
        static float Edge(float d, float w) => Mathf.Clamp01(d / w); // çizgiden uzaklık → 0 çizgide, 1 dışında
        static float Fract(float a) => a - Mathf.Floor(a);
        static float Near(float a) { a = Fract(a); return Mathf.Min(a, 1 - a); }
        static Dot D(float tone, float mix = 0) => new() { Tone = tone, Mix = mix };

        // ---------- Biçimler ----------

        static readonly Dictionary<string, Pattern> made = new();
        internal static Pattern Of(string name)
        {
            if (made.TryGetValue(name, out var p)) return p;
            return made[name] = name switch
            {
                "düz" => new(4, .3f, (u, v) => D(1)),
                "sıva" => new(256, .1f, (u, v) => D(.90f + .10f * Cloud(u, v, 5) + .035f * (Noise(u, v, 90, 90, 9) - .5f))),
                "eski sıva" => new(256, .08f, (u, v) =>
                {
                    float c = Cloud(u, v, 4), stain = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, .80f, Cloud(u, v, 3, 7)));
                    return D((.84f + .16f * c) * (1 - .13f * stain) + .05f * (Noise(u, v, 120, 120, 3) - .5f));
                }),
                "karo" => new(512, .24f, (u, v) =>
                {
                    const int N = 8;
                    int i = (int)(u * N), j = (int)(v * N);
                    float joint = Mathf.Min(Near(u * N), Near(v * N)), tone = .86f + .1f * Hash(i, j) + .1f * (Cloud(u, v, 6) - .5f);
                    tone *= 1 - .16f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .75f, Cloud(u, v, 4, 11)));
                    float crack = Mathf.Abs(Noise(u, v, 5, 5, 21) - .5f);
                    if (crack < .007f && Hash(i * 3, j * 5) > .78f) tone *= .6f;
                    return D(tone * Mathf.Lerp(.48f, 1, Edge(joint, .022f)), (i + j) % 2 == 0 ? 1 : 0);
                }),
                "dama" => new(512, .72f, (u, v) =>
                {
                    const int N = 4;
                    int i = (int)(u * N), j = (int)(v * N);
                    float joint = Mathf.Min(Near(u * N), Near(v * N)), vein = Mathf.Abs(Cloud(Fract(u + Hash(i, j)), Fract(v + Hash(j, i)), 5, 3) - .5f);
                    bool dark = (i + j) % 2 == 0;
                    float tone = .95f + .05f * Cloud(u, v, 8, 6) + (vein < .02f ? dark ? .35f : -.10f : 0) * (1 - vein / .02f);
                    return D(tone * Mathf.Lerp(.55f, 1, Edge(joint, .010f)), dark ? 1 : 0);
                }),
                "desenli" => new(512, .42f, (u, v) =>
                {
                    float x = Fract(u * 4) * 2 - 1, y = Fract(v * 4) * 2 - 1, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), m = 0, o = 0;
                    float petal = .50f + .18f * Mathf.Cos(8 * a);
                    if (r < petal) m = 1;
                    if (r < petal - .11f) m = 0;
                    if (r < .23f) m = 1;
                    if (r < .13f) { m = 0; o = 1; }
                    float cx = 1 - Mathf.Abs(x), cy = 1 - Mathf.Abs(y), cr = Mathf.Sqrt(cx * cx + cy * cy), ca = Mathf.Atan2(cy, cx);
                    float leaf = .46f + .13f * Mathf.Cos(4 * ca);
                    if (cr < leaf) m = 1;
                    if (cr < leaf - .10f) m = 0;
                    if (cr < .24f) m = 1;
                    if (cr < .13f) { m = 0; o = 1; }
                    float band = Mathf.Abs(Mathf.Abs(x) + Mathf.Abs(y) - 1);
                    if (band < .035f && r > .66f && cr > .6f) m = 1;
                    float joint = Mathf.Min(Near(u * 4), Near(v * 4));
                    return new Dot { Mix = m, Tone = (.88f + .12f * Cloud(u, v, 7) + .05f * (Noise(u, v, 128, 128) - .5f)) * Mathf.Lerp(.7f, 1, Edge(joint, .012f)), Own = new Color(.72f, .34f, .20f), OwnMix = o };
                }),
                "mermer" => new(512, .78f, (u, v) =>
                {
                    const int N = 4;
                    int i = (int)(u * N), j = (int)(v * N);
                    float ox = Hash(i, j), oy = Hash(j + 9, i), x = Fract(u + ox), y = Fract(v + oy);
                    float a = Mathf.Abs(Cloud(x, y, 3, 2) + .18f * Mathf.Sin((x + y) * 6.283f) - .5f), b = Mathf.Abs(Cloud(x, y, 6, 12) - .5f);
                    float vein = Mathf.Pow(Mathf.Clamp01(1 - a / .06f), 1.6f) * .85f + Mathf.Pow(Mathf.Clamp01(1 - b / .025f), 2) * .4f;
                    float joint = Mathf.Min(Near(u * N), Near(v * N));
                    return D((.95f + .05f * Cloud(u, v, 5, 4)) * Mathf.Lerp(.72f, 1, Edge(joint, .006f)), vein);
                }),
                "parke" => new(512, .42f, (u, v) =>
                {
                    const int Rows = 16;
                    int row = (int)(v * Rows);
                    float s = Fract(u + Hash(row, 3)) * 2;
                    int col = (int)s;
                    float along = s - col, across = Fract(v * Rows), tone = .78f + .3f * Hash(row, col + 9);
                    float g = Grain(Fract(u + Hash(row, 7)), v, 6, 190, row % 5);
                    tone *= .86f + .28f * g;
                    float ring = Mathf.Abs(Mathf.Sin((across + .22f * Noise(u, v, 9, Rows, 4)) * 9 + Hash(row, col) * 6));
                    tone *= 1 - .10f * Mathf.Pow(1 - ring, 6);
                    float gap = Mathf.Min(Mathf.Min(across, 1 - across) / Rows * 512, Mathf.Min(along, 1 - along) * 256);
                    return D(tone * Mathf.Lerp(.42f, 1, Mathf.Clamp01(gap / 1.6f)));
                }),
                "balıksırtı" => new(512, .45f, (u, v) =>
                {
                    const int P = 24, L = 6;
                    float a = (u + v) * P, b = (v - u) * P;
                    int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b), d = Mod(i - j, 2 * L);
                    bool flat = d < L;
                    int k = flat ? d : 2 * L - 1 - d, pi = flat ? i - k : i, pj = flat ? j : j - k;
                    float along = (k + (flat ? a - i : b - j)) / L, across = flat ? b - j : a - i;
                    float id = Hash(Mod(pi, P), Mod(pj, P)), tone = (flat ? .92f : .80f) + .22f * (id - .5f);
                    tone *= .90f + .2f * Noise(Fract(along * .5f + id), Fract(across * .5f + id * 3), 3, 22, 2);
                    float gap = Mathf.Min(Mathf.Min(across, 1 - across), Mathf.Min(along, 1 - along) * L);
                    return D(tone * Mathf.Lerp(.45f, 1, Edge(gap, .07f)));
                }),
                "halıfleks" => new(256, .02f, (u, v) => D(.78f + .3f * Hash((int)(u * 256), (int)(v * 256)) * (.7f + .3f * Mathf.Sin(u * 402) * Mathf.Sin(v * 402)) + .08f * Cloud(u, v, 5))),
                "mozaik" => new(512, .62f, Chips()),
                "tuğla" => new(512, .1f, (u, v) =>
                {
                    const int Rows = 12, Cols = 4;
                    int row = (int)(v * Rows);
                    float s = u * Cols + (row % 2) * .5f;
                    int col = Mod(Mathf.FloorToInt(s), Cols);
                    float along = Fract(s), across = Fract(v * Rows), wob = .02f * (Noise(u, v, 40, 40, 5) - .5f);
                    float gap = Mathf.Min(Mathf.Min(across, 1 - across) * .072f, Mathf.Min(along, 1 - along) * .215f) + wob * .1f;
                    float body = Mathf.Clamp01((gap - .0045f) / .003f), tone = .78f + .34f * Hash(col + 3, row) + .16f * (Cloud(u, v, 14, 8) - .5f);
                    return new Dot { Tone = Mathf.Lerp(.9f + .1f * Noise(u, v, 90, 90), tone * (.85f + .15f * Mathf.Clamp01(gap / .012f)), body), Own = new Color(.70f, .66f, .58f), OwnMix = 1 - body };
                }),
                "çizgili" => new(256, .16f, (u, v) =>
                {
                    float s = Fract(u * 4), m = s < .5f ? 1 : 0, line = Mathf.Min(Mathf.Abs(s - .56f), Mathf.Abs(s - .94f));
                    if (line < .012f) m = 1;
                    return D(.93f + .07f * Noise(u, v, 128, 6, 3) + .04f * Cloud(u, v, 5), m);
                }),
                "damask" => new(512, .22f, (u, v) =>
                {
                    // Kaydırmalı damla madalyonlar, içlerinde yapraklar.
                    float best = 9, m = 0;
                    foreach (var (ox, oy) in new[] { (0f, 0f), (.5f, .5f) })
                    {
                        float x = Fract(u * 2 + ox) * 2 - 1, y = Fract(v * 1.0f + oy) * 2 - 1;
                        x *= .92f; y *= 1.0f;
                        float w = .62f * Mathf.Pow(Mathf.Cos(Mathf.Clamp(y, -1, 1) * Mathf.PI / 2), .8f) * (1 + .13f * Mathf.Cos(y * 21));
                        float d = Mathf.Abs(x) / Mathf.Max(.02f, w);
                        if (d >= best) continue;
                        best = d;
                        if (d >= 1) { m = 0; continue; }
                        m = d > .86f ? 1 : 0;
                        if (d < .74f) m = 1;
                        float leaf = Mathf.Abs(Mathf.Sin(y * 11 + Mathf.Abs(x) * 9));
                        if (d < .66f && leaf < .30f) m = 0;
                        if (d < .16f) m = Mathf.Abs(y) < .8f ? 0 : 1;
                        float r = Mathf.Sqrt(x * x * 2.2f + (y - .05f) * (y - .05f) * 5), a = Mathf.Atan2(y - .05f, x * .66f);
                        if (r < .36f + .10f * Mathf.Cos(6 * a)) m = 0;
                        if (r < .27f + .09f * Mathf.Cos(6 * a)) m = 1;
                        if (r < .10f) m = 0;
                    }
                    return D(.94f + .06f * Noise(u, v, 170, 170, 4) + m * .05f, m);
                }),
                "çini" => new(512, .82f, (u, v) =>
                {
                    float x = Fract(u * 4) * 2 - 1, y = Fract(v * 4) * 2 - 1, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), m = 0, o = 0;
                    var red = new Color(.74f, .18f, .11f);
                    float cx = 1 - Mathf.Abs(x), cy = 1 - Mathf.Abs(y), cr = Mathf.Sqrt(cx * cx + cy * cy), ca = Mathf.Atan2(cy, cx);
                    // Ortada sekiz yapraklı lale, köşelerde çeyrek rozet, aralarında kıvrım dallar.
                    float petal = .56f + .20f * Mathf.Cos(4 * a), inner = petal - .13f;
                    if (r < petal && r > .1f) m = 1;
                    if (r < inner) { m = 0; if (Mathf.Cos(4 * a) > .35f && r > .2f && r < inner - .07f) o = 1; }
                    if (r < .17f) m = 1;
                    if (r < .08f) { m = 0; }
                    float leaf = .46f + .11f * Mathf.Cos(8 * ca);
                    if (cr < leaf) m = 1;
                    if (cr < leaf - .09f) m = 0;
                    if (cr < .22f) { m = 1; }
                    if (cr < .12f) { m = 0; o = 1; }
                    float vine = Mathf.Abs(Mathf.Abs(x) - .78f - .09f * Mathf.Sin(y * 9.42f)) ;
                    float vine2 = Mathf.Abs(Mathf.Abs(y) - .78f - .09f * Mathf.Sin(x * 9.42f));
                    if (cr > leaf + .04f && r > petal + .04f && Mathf.Min(vine, vine2) < .03f) m = 1;
                    float joint = Mathf.Min(Near(u * 4), Near(v * 4));
                    return new Dot { Mix = m, Tone = (.95f + .05f * Cloud(u, v, 9)) * Mathf.Lerp(.66f, 1, Edge(joint, .010f)), Own = red, OwnMix = o };
                }),
                "kadife" => new(512, .16f, (u, v) =>
                {
                    // Kapitone: baklava dilimleri, dikişte koyu, tepede açık; köşelerde düğme.
                    float a = (u + v) * 4, b = (v - u) * 4, x = Fract(a) * 2 - 1, y = Fract(b) * 2 - 1;
                    float dome = (1 - x * x) * (1 - y * y), light = .78f + .34f * dome + .16f * (x + y) * -.5f * (1 - dome);
                    float seam = Mathf.Min(1 - Mathf.Abs(x), 1 - Mathf.Abs(y));
                    float button = Mathf.Sqrt((1 - Mathf.Abs(x)) * (1 - Mathf.Abs(x)) + (1 - Mathf.Abs(y)) * (1 - Mathf.Abs(y)));
                    float tone = light * Mathf.Lerp(.55f, 1, Edge(seam, .1f)) * (.94f + .1f * Noise(u, v, 160, 160, 2));
                    return new Dot { Tone = button < .10f ? 1.0f : tone, Own = new Color(.80f, .62f, .28f), OwnMix = button < .10f ? 1 : 0 };
                }),
                "lambri" => new(256, .4f, (u, v) =>
                {
                    const int N = 6;
                    int i = (int)(u * N);
                    float s = Fract(u * N), g = Grain(u, Fract(v + Hash(i, 5)), 90, 5, i);
                    float tone = (.82f + .16f * Hash(i, 2)) * (.88f + .24f * g);
                    return D(tone * Mathf.Lerp(.40f, 1, Edge(Mathf.Min(s, 1 - s), .05f)));
                }),
                "teneke" => new(512, .5f, (u, v) =>
                {
                    float x = Fract(u * 4) * 2 - 1, y = Fract(v * 4) * 2 - 1, q = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)), r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                    float Ridge(float d, float w) => Mathf.Clamp01(1 - Mathf.Abs(d) / w);
                    float h = Ridge(q - .92f, .06f) + .8f * Ridge(q - .78f, .04f) + .9f * Ridge(r - .52f - .06f * Mathf.Cos(8 * a), .06f) + .7f * Ridge(r - .26f, .05f) + (r < .12f ? 1 - r / .12f : 0);
                    return D(.80f + .24f * h * (.6f - .4f * (x + y) * .5f) + .05f * Cloud(u, v, 6));
                }),
                "taş" => new(512, .1f, Stones()),
                "cephe tahta" => new(256, .28f, (u, v) =>
                {
                    float s = Fract(v * 8), g = .82f + .14f * s + .08f * Grain(u, v, 6, 100, (int)(v * 8) % 4);
                    return D(s < .07f ? g * .45f : g);
                }),
                "ahşap" => new(256, .4f, (u, v) => D(.80f + .3f * Grain(u, v, 4, 60, 3) - .08f * Mathf.Pow(Mathf.Abs(Mathf.Sin((v + .06f * Noise(u, v, 4, 4, 8)) * 44)), 8))),
                "kumaş" => new(256, .06f, (u, v) => D(.88f + .10f * Mathf.Sin(u * 402) * Mathf.Sin(v * 402) + .07f * Cloud(u, v, 5))),
                "hasır" => new(256, .15f, (u, v) =>
                {
                    float x = Fract(u * 14), y = Fract(v * 14);
                    bool over = ((int)(u * 14) + (int)(v * 14)) % 2 == 0;
                    float t = over ? x : y, s = over ? y : x;
                    return D((.72f + .34f * Mathf.Sin(s * Mathf.PI)) * (.86f + .14f * Mathf.Sin(t * Mathf.PI)) * (.92f + .16f * Hash((int)(u * 14) * 3, (int)(v * 14))));
                }),
                "çuha" => new(256, .03f, (u, v) => D(.88f + .16f * Hash((int)(u * 256), (int)(v * 256)) + .05f * Cloud(u, v, 6))),
                "jaluzi" => new(64, .35f, (u, v) => D(.62f + .5f * Mathf.Sin(Fract(v * 4) * Mathf.PI))),
                _ when name.StartsWith("halı") => Rug(name),
                _ => throw new ArgumentException(name)
            };
        }

        // Mozaik: rastgele mermer kırıkları.
        static Func<float, float, Dot> Chips()
        {
            const int N = 26;
            return (u, v) =>
            {
                float x = u * N, y = v * N, best = 9, second = 9;
                int id = 0, ix = (int)x, iy = (int)y;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        int a = Mod(ix + i, N), b = Mod(iy + j, N);
                        float dx = ix + i + .5f + .8f * (Hash(a, b) - .5f) - x, dy = iy + j + .5f + .8f * (Hash(b + 40, a) - .5f) - y;
                        float d = dx * dx + dy * dy;
                        if (d < best) { second = best; best = d; id = a * 131 + b * 17; }
                        else if (d < second) second = d;
                    }
                float edge = Mathf.Sqrt(second) - Mathf.Sqrt(best), h = Hash(id, 7), size = .16f + .3f * Hash(id, 3);
                bool chip = edge > size;
                return new Dot { Mix = chip && h > .62f ? 1 : 0, Tone = chip ? h > .62f ? .9f + .3f * Hash(id, 5) : .92f + .22f * h : .86f + .06f * Noise(u, v, 128, 128), Own = new Color(.94f, .92f, .88f), OwnMix = chip && h < .2f ? .8f : 0 };
            };
        }

        // Taş kaplama: sıra sıra, boyları değişen kesme taş.
        static Func<float, float, Dot> Stones() => (u, v) =>
        {
            const int Rows = 7;
            int row = (int)(v * Rows);
            float s = u * 3 + Hash(row, 2), k = Mathf.Floor(s), f = s - k, cut = .32f + .36f * Hash(Mod((int)k, 3), row);
            bool left = f < cut;
            float along = left ? f / cut : (f - cut) / (1 - cut), wide = (left ? cut : 1 - cut) / 3, across = Fract(v * Rows);
            float gap = Mathf.Min(Mathf.Min(across, 1 - across) / Rows, Mathf.Min(along, 1 - along) * wide) + .003f * (Noise(u, v, 60, 60, 4) - .5f);
            float body = Mathf.Clamp01((gap - .003f) / .004f), id = Hash(Mod((int)k, 3) * 2 + (left ? 0 : 1), row);
            return new Dot { Tone = Mathf.Lerp(.55f, (.80f + .26f * id) * (.84f + .32f * Cloud(u, v, 12, 3)) * (.86f + .14f * Mathf.Clamp01(gap / .02f)), body) };
        };

        // ---------- Halılar ----------

        // Ad: "halı biçim en×boy": en ve boy desimetre. Desen gerçek ölçüde çizilir, köşelerde bozulmaz.
        static Pattern Rug(string name)
        {
            var part = name.Split(' ');
            int kind = int.Parse(part[1]);
            float w = int.Parse(part[2]) / 10f, d = int.Parse(part[3]) / 10f;
            bool round = part.Length > 4;
            var cream = new Color(.91f, .86f, .73f);
            var navy = new Color(.10f, .14f, .26f);
            return new Pattern(512, .04f, (u, v) =>
            {
                float x = (u - .5f) * w, y = (v - .5f) * d, hx = w / 2, hy = d / 2;
                float edge = round ? hx - Mathf.Sqrt(x * x + y * y) : Mathf.Min(hx - Mathf.Abs(x), hy - Mathf.Abs(y));
                float weave = .84f + .13f * Hash((int)(u * 512), (int)(v * 512)) + .07f * Mathf.Sin(v * 1200) + .06f * Cloud(u, v, 4);
                var o = new Dot { Tone = weave };
                void Two(float m) { o.Mix = m; o.OwnMix = 0; }
                void Own(Color c) { o.Own = c; o.OwnMix = 1; }
                // Kenar suyu: çizgi, boncuk dizisi, çizgi.
                float along = round ? Mathf.Atan2(y, x) * hx : hx - Mathf.Abs(x) < hy - Mathf.Abs(y) ? y : x;
                float border = Mathf.Min(.26f, Mathf.Min(hx, hy) * .4f);
                if (edge < border)
                {
                    if (edge < .035f) Two(1);
                    else if (edge < .055f) Own(navy);
                    else if (edge > border - .02f) Two(1);
                    else if (edge > border - .035f) Own(navy);
                    else
                    {
                        float mid = (border + .02f) / 2, s = Fract(along / .16f) - .5f, t = (edge - mid) / .16f;
                        if (kind == 1) { if (Mathf.Abs(s) + Mathf.Abs(t) < .42f) Two(1); if (Mathf.Abs(s) + Mathf.Abs(t) < .22f) Own(navy); }
                        else if (kind == 3) Two(0);
                        else
                        {
                            float r = Mathf.Sqrt(s * s + t * t), a = Mathf.Atan2(t, s);
                            if (kind != 2) Own(navy);
                            if (r < .33f + .09f * Mathf.Cos(5 * a)) Two(1);
                            if (r < .15f) Two(0);
                        }
                    }
                    return o;
                }
                float ix = x, iy = y, bx = hx - border, by = hy - border;
                switch (kind)
                {
                    case 0: // Uşak: ortada dilimli göbek, köşelerde çeyrek göbek, zeminde ince dal
                    {
                        float vine = Mathf.Abs(Mathf.Sin(ix * 13 + 2 * Mathf.Sin(iy * 7)) * Mathf.Sin(iy * 13 + 2 * Mathf.Sin(ix * 7)));
                        if (vine < .045f) Two(.75f);
                        void Medal(float cx, float cy, float rx, float ry)
                        {
                            float px = (ix - cx) / rx, py = (iy - cy) / ry, r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px);
                            float k = r - (.80f + .12f * Mathf.Cos(8 * a) + .05f * Mathf.Cos(16 * a));
                            if (k < .06f) Two(1);
                            if (k < .02f) Own(navy);
                            if (k < -.13f) Two(1);
                            if (k < -.17f) Two(0);
                            if (k < -.34f && k > -.40f) Own(cream);
                            if (k < -.52f) Own(navy);
                            if (k < -.62f) Two(1);
                        }
                        foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Medal(sx * bx, sy * by, bx * .5f, by * .62f);
                        Medal(0, 0, Mathf.Min(bx * .62f, by * 1.5f), by * .82f);
                        break;
                    }
                    case 1: // Kilim: basamaklı baklavalar
                    {
                        float cell = .56f, sx = Mathf.Floor(ix / .035f) * .035f, sy = Mathf.Floor(iy / .035f) * .035f;
                        float px = Mathf.Abs(Fract(sx / cell + .5f) - .5f) * 2, py = Mathf.Abs(Fract(sy / cell + .5f) - .5f) * 2, k = px + py;
                        if (k < 1) Two(1);
                        if (k < .78f) Own(navy);
                        if (k < .56f) Own(cream);
                        if (k < .34f) Two(0);
                        if (k > 1.62f) Own(navy);
                        break;
                    }
                    case 2: // Çizgili
                    {
                        float s = Fract(ix / .42f);
                        if (s < .28f) Two(1);
                        else if (s is > .34f and < .38f or > .44f and < .47f) Own(navy);
                        else if (s is > .62f and < .72f) Own(cream);
                        else if (s is > .78f and < .80f) Two(1);
                        break;
                    }
                    case 4: // Baklava dilimi
                    {
                        float a = Fract((ix + iy) / .44f), b = Fract((ix - iy) / .44f), line = Mathf.Min(Mathf.Min(a, 1 - a), Mathf.Min(b, 1 - b));
                        if (line < .045f) Two(1);
                        else if (Mathf.Abs(a - .5f) < .1f && Mathf.Abs(b - .5f) < .1f) Two(1);
                        else if (Mathf.Abs(a - .5f) < .16f && Mathf.Abs(b - .5f) < .16f) Own(navy);
                        break;
                    }
                    case 5: // Osmanlı bahçesi: sıra sıra lale ve karanfil
                    {
                        float cell = .46f;
                        int row = Mathf.FloorToInt(iy / cell + .5f);
                        float px = (Fract(ix / cell + (row & 1) * .5f) - .5f) * 2, py = (Fract(iy / cell + .5f) - .5f) * 2;
                        bool tulip = Mod(Mathf.FloorToInt(ix / cell + (row & 1) * .5f) + row, 2) == 0;
                        if (Mathf.Abs(px) < .05f && py < 0 && py > -.85f) Own(new Color(.18f, .40f, .24f));
                        if (Mathf.Abs(Mathf.Abs(px) - .16f - .3f * (py + .85f) * (py + .2f) * -2) < .07f && py is < -.2f and > -.85f) Own(new Color(.18f, .40f, .24f));
                        float r = Mathf.Sqrt(px * px + (py - .25f) * (py - .25f)), an = Mathf.Atan2(py - .25f, px);
                        if (tulip)
                        {
                            float wide = .34f * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow((py - .2f) / .52f, 2)));
                            if (Mathf.Abs(px) < wide) { Two(1); if (Mathf.Abs(Mathf.Abs(px) - .11f) < .03f && py > .05f) Two(0); }
                        }
                        else
                        {
                            if (r < .40f + .06f * Mathf.Cos(12 * an)) Own(cream);
                            if (r < .27f + .05f * Mathf.Cos(8 * an)) Two(1);
                            if (r < .12f) Own(navy);
                        }
                        break;
                    }
                }
                return o;
            });
        }
    }

    // Tek yüzeyin boyası: malzeme ve (dokuluysa) kendi dokusu. Renk değişince yalnızca bu boyanır, eşya yeniden kurulmaz.
    internal sealed class Dye
    {
        internal readonly Material M;
        readonly Pattern pattern;
        readonly Texture2D tex;
        readonly float glow; // 0: ışıklanan yüzey, >0: kendi ışır (renk çarpanı)
        static Color32[] buffer = Array.Empty<Color32>();
        static Texture2D white;
        internal int A { get; private set; } = -1;
        internal int B { get; private set; } = -1;

        internal Dye(string name, int a, int b = -1, float smooth = -1, float metal = 0, float glow = 0)
        {
            this.glow = glow;
            pattern = Pattern.Of(name);
            M = new Material(glow > 0 ? Bootstrap.Current.unlit : Bootstrap.Current.lit) { name = "Boya " + name };
            if (pattern.Side > 8)
            {
                tex = new Texture2D(pattern.Side, pattern.Side, TextureFormat.RGBA32, true) { name = "Boya " + name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
                M.SetTexture("_BaseMap", tex);
                M.SetColor("_BaseColor", Color.white);
            }
            else M.SetTexture("_BaseMap", White()); // dokusu olan malzeme kaynakta ortak palete karışmaz
            if (glow <= 0)
            {
                M.SetFloat("_Smoothness", smooth < 0 ? pattern.Smooth : smooth);
                M.SetFloat("_Metallic", metal);
            }
            Set(a, b);
        }

        static Texture2D White()
        {
            if (white) return white;
            white = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Beyaz" };
            white.SetPixels32(new[] { (Color32)Color.white, (Color32)Color.white, (Color32)Color.white, (Color32)Color.white });
            white.Apply();
            return white;
        }

        internal void Set(int a, int b = -1)
        {
            if (b < 0) b = a;
            if (a == A && b == B) return;
            A = a;
            B = b;
            if (!tex)
            {
                var c = Rgb(a);
                M.SetColor("_BaseColor", glow > 0 ? new Color(c.r * glow, c.g * glow, c.b * glow, 1) : c);
                return;
            }
            int n = pattern.Side * pattern.Side;
            if (buffer.Length != n) buffer = new Color32[n];
            pattern.Paint(buffer, a, b);
            tex.SetPixels32(buffer);
            tex.Apply(true);
        }

        internal void Free()
        {
            if (tex) UnityEngine.Object.Destroy(tex);
            if (M) UnityEngine.Object.Destroy(M);
        }

        internal static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
