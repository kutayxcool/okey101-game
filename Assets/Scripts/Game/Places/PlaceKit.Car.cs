using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Kesit kesit örülen otomobil: gövde ve kabin yumuşak yüzeylidir. Yerel +X önü gösterir, tekerlekler y=0'a basar.
    internal static partial class PlaceKit
    {
        internal enum CarStyle { Sport, Sedan, Hatch }

        /// <summary>Boylamasına kesitlerden kapalı yüzey: (x, yarım genişlik, alt, üst, köşe sertliği).</summary>
        internal static Mesh Loft(params (float x, float w, float lo, float hi, float hard)[] rings) => Loft(99, 99, rings);

        /// <summary>open..shut: bu aralıkta sırtın ortası açık kalır. Arabanın gövdesinde kabinin altına düşer: dışarıdan camların altındadır, içeriden bakınca torpidoyu örtmez.</summary>
        static Mesh Loft(float open, float shut, (float x, float w, float lo, float hi, float hard)[] rings)
        {
            // Açıklığın iki kıyısına birer ek köşe düşer.
            var angles = new List<float>();
            for (int i = 0; i < 28; i++) angles.Add(i * 360f / 28);
            if (open < shut) { angles.Add(70.7f); angles.Add(109.3f); angles.Sort(); }
            int N = angles.Count;
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var (x, w, lo, hi, hard) in rings)
                for (int i = 0; i < N; i++)
                {
                    float a = angles[i] * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), e = 2 / hard;
                    v.Add(new(x, (lo + hi) / 2 + (hi - lo) / 2 * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e), w * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e)));
                }
            for (int r = 0; r + 1 < rings.Length; r++)
                for (int i = 0; i < N; i++)
                {
                    if (rings[r].x >= open && rings[r + 1].x <= shut && angles[i] > 70 && angles[i] < 109) continue;
                    int a = r * N + i, b = r * N + (i + 1) % N, c = a + N, d = b + N;
                    t.AddRange(new[] { a, b, d, a, d, c });
                }
            foreach (int r in new[] { 0, rings.Length - 1 })
            {
                int hub = v.Count, start = r * N;
                v.Add(new(rings[r].x, (rings[r].lo + rings[r].hi) / 2, 0));
                for (int i = 0; i < N; i++)
                {
                    int a = start + i, b = start + (i + 1) % N;
                    t.AddRange(r == 0 ? new[] { hub, b, a } : new[] { hub, a, b });
                }
            }
            // Kesit sırası -x'ten +x'e verilir; yüzler dışarı baksın.
            if (rings[0].x < rings[^1].x) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            var m = new Mesh { name = "Kaporta" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Kesitler arasını yumuşak eğriyle doldurur (Catmull-Rom).
        internal static (float x, float w, float lo, float hi, float hard)[] Fine(int steps, params (float x, float w, float lo, float hi, float hard)[] rings)
        {
            var list = new List<(float, float, float, float, float)>();
            for (int i = 0; i + 1 < rings.Length; i++)
            {
                var a = rings[Mathf.Max(0, i - 1)];
                var b = rings[i];
                var c = rings[i + 1];
                var d = rings[Mathf.Min(rings.Length - 1, i + 2)];
                for (int k = 0; k < steps; k++)
                {
                    float t = (float)k / steps;
                    float Mix(float p, float q, float u, float v) => .5f * (2 * q + (u - p) * t + (2 * p - 5 * q + 4 * u - v) * t * t + (3 * q - p - 3 * u + v) * t * t * t);
                    list.Add((Mathf.Lerp(b.x, c.x, t), Mix(a.w, b.w, c.w, d.w), Mix(a.lo, b.lo, c.lo, d.lo), Mix(a.hi, b.hi, c.hi, d.hi), Mathf.Lerp(b.hard, c.hard, t)));
                }
            }
            list.Add(rings[^1]);
            return list.ToArray();
        }

        // Kabinin üstüne oturan sac: kesitin a0..a1 derecelik yayı, x0..x1 boyunca, yüzeyden lift kadar dışarıda.
        static CombineInstance Panel((float x, float w, float lo, float hi, float hard)[] rings, float x0, float x1, float a0, float a1, float lift = .008f)
        {
            const int N = 20;
            var v = new List<Vector3>();
            var t = new List<int>();
            int rows = 0;
            foreach (var (x, w, lo, hi, hard) in rings)
            {
                if (x < x0 || x > x1) continue;
                for (int i = 0; i <= N; i++)
                {
                    float a = Mathf.Lerp(a0, a1, (float)i / N) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), e = 2 / hard;
                    v.Add(new(x, (lo + hi) / 2 + ((hi - lo) / 2 + lift) * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e), (w + lift) * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e)));
                }
                if (rows++ == 0) continue;
                for (int i = 0; i < N; i++)
                {
                    int p = (rows - 2) * (N + 1) + i, q = p + N + 1;
                    t.AddRange(new[] { p, q + 1, p + 1, p, q, q + 1 });
                }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return new CombineInstance { mesh = m, transform = Matrix4x4.identity };
        }

        // Tavan, camların çevresindeki direkler ve orta direk.
        static Mesh Roof((float x, float w, float lo, float hi, float hard)[] cabin, float from, float to, float pillar)
        {
            float x0 = cabin[0].x, x1 = cabin[^1].x;
            var parts = new List<CombineInstance> { Panel(cabin, from, to, 34, 146, .010f), Panel(cabin, x0, x1, 34, 50), Panel(cabin, x0, x1, 130, 146) };
            foreach (float at in pillar > -9 ? new[] { pillar } : new float[0]) { parts.Add(Panel(cabin, at, at + .11f, 0, 36)); parts.Add(Panel(cabin, at, at + .11f, 144, 180)); }
            var m = new Mesh { name = "Tavan" };
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }

        static readonly Dictionary<CarStyle, (Mesh body, Mesh cabin, Mesh roof)> cars = new();
        static Mesh tyre, rim;

        internal static Transform Automobile(Transform p, Vector3 at, float yaw, int paint, CarStyle style, bool taxi = false, int? rims = null)
        {
            var g = Group(p, "Otomobil", at, yaw);
            bool sport = style == CarStyle.Sport, hatch = style == CarStyle.Hatch;
            if (!cars.TryGetValue(style, out var parts) || !parts.body)
            {
                var (hull, glassed, from, to, pillar) = style switch
                {
                    CarStyle.Sport => (
                        Fine(5, (-2.20f, .66f, .42f, .70f, 3), (-2.12f, .82f, .26f, .84f, 3.4f), (-1.75f, .95f, .20f, .93f, 3.6f), (-1.25f, .98f, .18f, .94f, 3.6f), (-.6f, .95f, .17f, .86f, 4), (.2f, .94f, .17f, .84f, 4), (.9f, .96f, .18f, .86f, 3.6f), (1.35f, .97f, .19f, .84f, 3.4f), (1.85f, .92f, .20f, .72f, 3), (2.18f, .78f, .22f, .58f, 2.8f), (2.30f, .55f, .27f, .48f, 2.6f)),
                        Fine(8, (-1.72f, .50f, .80f, .92f, 2.6f), (-1.30f, .66f, .78f, 1.10f, 2.8f), (-.75f, .73f, .76f, 1.24f, 3), (-.15f, .73f, .76f, 1.26f, 3), (.35f, .69f, .76f, 1.12f, 2.8f), (.98f, .56f, .76f, .86f, 2.6f)), -1.12f, .16f, -99f),
                    CarStyle.Sedan => (
                        Fine(5, (-2.38f, .68f, .44f, .84f, 3.4f), (-2.30f, .84f, .30f, .95f, 4), (-1.8f, .91f, .22f, .98f, 4.4f), (-.9f, .92f, .20f, .96f, 5), (.3f, .92f, .20f, .95f, 5), (1.2f, .91f, .20f, .94f, 4.4f), (1.9f, .88f, .22f, .88f, 4), (2.30f, .80f, .28f, .78f, 3.6f), (2.40f, .62f, .38f, .70f, 3)),
                        Fine(8, (-1.85f, .58f, .90f, .99f, 3), (-1.20f, .72f, .90f, 1.38f, 3.4f), (-.5f, .75f, .90f, 1.47f, 3.6f), (.1f, .75f, .90f, 1.46f, 3.6f), (.55f, .71f, .90f, 1.32f, 3.4f), (1.15f, .62f, .88f, .97f, 3)), -1.22f, .48f, -.46f),
                    _ => (
                        Fine(5, (-1.92f, .66f, .40f, .92f, 3.6f), (-1.85f, .79f, .28f, .98f, 4.4f), (-1.3f, .82f, .22f, .97f, 5), (.2f, .83f, .20f, .94f, 5), (1.1f, .82f, .20f, .92f, 4.6f), (1.75f, .79f, .24f, .84f, 4), (1.95f, .66f, .34f, .74f, 3.4f)),
                        Fine(8, (-1.80f, .60f, .90f, 1.06f, 3.6f), (-1.55f, .68f, .88f, 1.36f, 4), (-.8f, .71f, .88f, 1.44f, 4), (.0f, .71f, .88f, 1.42f, 4), (.45f, .67f, .88f, 1.28f, 3.6f), (.98f, .58f, .86f, .94f, 3)), -1.62f, .36f, -.46f)
                };
                parts = (Loft(glassed[0].x + .45f, glassed[^1].x - .12f, hull), Loft(glassed), Roof(glassed, from, to, pillar));
                cars[style] = parts;
            }
            var skin = Finish(paint, .94f, .12f);
            var glass = Finish(0x0c1218, .97f, .2f);
            var chrome = Finish(0xd4d9dd, .92f, .5f);
            var black = Finish(0x0b0b0d, .55f);
            Put(g, "Kaporta", parts.body, skin);
            Put(g, "Camlar", parts.cabin, glass);
            Put(g, "Tavan", parts.roof, skin);
            // Direkler: ön, orta ve arka.
            float side = sport ? .71f : hatch ? .70f : .735f;
            if (!sport)
                foreach (int s in new[] { -1, 1 })
                {
                    Line(g, new(-.42f, .95f, s * (side + .175f)), new(-.42f, .32f, s * (side + .185f)), .008f, 0x101010);
                    Line(g, new(.62f, .95f, s * (side + .165f)), new(.62f, .34f, s * (side + .185f)), .008f, 0x101010);
                    foreach (float x in new[] { -.52f, .50f }) Soft(g, new(x - .06f, .82f, s * (side + (hatch ? .125f : .182f))), new(.15f, .028f, .024f), .010f, chrome, "Kapı kolu");
                    Put(g, "Yan çıta", Tube(new[] { new Vector3(-1.6f, .60f, s * (hatch ? .826f : .918f)), new Vector3(1.4f, .60f, s * (hatch ? .826f : .912f)) }, .012f, 6), chrome);
                }
            else
                foreach (int s in new[] { -1, 1 })
                {
                    // Yan hava girişi ve altın çıta.
                    Soft(g, new(-.82f, .60f, s * .955f), new(.34f, .13f, .03f), .012f, black, "Hava girişi");
                    Put(g, "Çıta", Tube(new[] { new Vector3(-.7f, .30f, s * .955f), new Vector3(1.05f, .30f, s * .962f) }, .014f, 6), Gold);
                }
            float front = sport ? 1.38f : hatch ? 1.22f : 1.48f, rear = sport ? -1.38f : hatch ? -1.18f : -1.42f, radius = sport ? .345f : .32f, wide = sport ? .975f : hatch ? .818f : .905f;
            tyre = tyre ? tyre : Turned(new Vector2(640, 110), new Vector2(930, 112), new Vector2(985, 80), new Vector2(1000, 40), new Vector2(1000, -40), new Vector2(985, -80), new Vector2(930, -112), new Vector2(640, -110));
            if (!rim)
            {
                var cuts = new List<CombineInstance>();
                cuts.Add(new CombineInstance { mesh = Turned(new Vector2(560, 96), new Vector2(660, 104), new Vector2(670, 60), new Vector2(620, 0), new Vector2(560, 20)), transform = Matrix4x4.identity });
                cuts.Add(new CombineInstance { mesh = Turned(new Vector2(0, 90), new Vector2(120, 88), new Vector2(150, 50), new Vector2(150, 0)), transform = Matrix4x4.identity });
                var spoke = Rounded(new(.09f, .05f, .56f), .02f);
                for (int i = 0; i < 10; i++) cuts.Add(new CombineInstance { mesh = spoke, transform = Matrix4x4.TRS(Quaternion.Euler(0, i * 36, 0) * new Vector3(0, .055f, .35f), Quaternion.Euler(0, i * 36, 0), Vector3.one) });
                rim = new Mesh { name = "Jant" };
                rim.CombineMeshes(cuts.ToArray(), true, true);
                rim.RecalculateBounds();
            }
            foreach (float x in new[] { front, rear })
                foreach (int s in new[] { -1, 1 })
                {
                    // Çamurluk kemeri: gövdeden taşan koyu yuva.
                    Disc(g, new(x, radius + .015f, s * (wide - .085f)), radius * 2 + .10f, .19f, 0x08080a).localEulerAngles = new(90, 0, 0);
                    var w = Root(g, "Tekerlek", new(x, radius, s * (wide + .004f)));
                    w.localRotation = Quaternion.Euler(s * 90, 0, 0);
                    w.localScale = Vector3.one * radius;
                    Put(w, "Lastik", tyre, Finish(0x101012, .25f));
                    Put(w, "Jant", rim, rims is { } metal ? Finish(metal, .82f, .6f) : sport ? Gold : chrome);
                    Disc(w, new(0, .01f, 0), 1.2f, .02f, 0x1a1b1e);
                }
            // Farlar, stoplar, ızgara, plaka, tamponlar, aynalar.
            float nose = sport ? 2.13f : hatch ? 1.86f : 2.30f, tail = sport ? -2.15f : hatch ? -1.88f : -2.33f;
            foreach (int s in new[] { -1, 1 })
            {
                var lamp = Soft(g, new(nose - (sport ? .06f : 0), sport ? .58f : .66f, s * (sport ? .56f : hatch ? .54f : .60f)), new(.10f, sport ? .07f : .15f, sport ? .30f : .26f), .03f, Paint(0xfff4d8, true), "Far");
                lamp.localEulerAngles = new(0, -s * (sport ? 28 : 12), 0);
                Soft(g, new(tail, sport ? .70f : .74f, s * (sport ? .58f : hatch ? .56f : .60f)), new(.09f, sport ? .06f : .16f, sport ? .34f : .22f), .025f, Paint(0xb81418, true), "Stop").localEulerAngles = new(0, s * 9, 0);
                var mirror = Soft(g, new(sport ? .62f : .72f, sport ? .93f : 1.0f, s * (sport ? .86f : hatch ? .84f : .92f)), new(.09f, .10f, .17f), .035f, skin, "Ayna");
                mirror.localEulerAngles = new(0, -s * 12, 0);
            }
            if (sport)
            {
                Soft(g, new(2.20f, .34f, 0), new(.12f, .14f, .90f), .04f, black, "Hava girişi");
                Soft(g, new(-2.13f, .33f, 0), new(.12f, .15f, 1.2f), .04f, black, "Difüzör");
                foreach (int s in new[] { -1, 1 })
                {
                    Disc(g, new(-2.20f, .33f, s * .34f), .10f, .08f, 0xd4d9dd).localEulerAngles = new(0, 0, 90);
                    Block(g, new(-1.86f, 1.02f, s * .62f), new(.10f, .16f, .03f), black, 0x0b0b0d);
                }
                Soft(g, new(-1.90f, 1.11f, 0), new(.26f, .03f, 1.66f), .012f, skin, "Rüzgârlık").localEulerAngles = new(0, 0, 5);
                Disc(g, new(2.06f, .66f, 0), .09f, .015f, 0xd2a142).localEulerAngles = new(0, 0, -62);
            }
            else
            {
                Soft(g, new(nose + .03f, .64f, 0), new(.05f, .16f, hatch ? .66f : .72f), .015f, black, "Izgara");
                for (int i = 0; i < 4; i++) Block(g, new(nose + .058f, .585f + i * .037f, 0), new(.01f, .010f, hatch ? .62f : .68f), chrome, 0xd4d9dd);
                foreach (var (x, dir) in new[] { (nose + .06f, 1), (tail - .06f, -1) })
                {
                    Soft(g, new(x, .40f, 0), new(.12f, .13f, hatch ? 1.42f : 1.60f), .05f, hatch ? black : chrome, "Tampon");
                    Block(g, new(x + dir * .064f, .42f, 0), new(.008f, .10f, .46f), Paint(0xf4f4ee), 0xf4f4ee);
                }
            }
            if (taxi)
            {
                Soft(g, new(-.2f, 1.555f, 0), new(.20f, .15f, .56f), .03f, Paint(0xffd23a, true), "Tepe lambası");
                foreach (int s in new[] { -1, 1 }) StreetKit.Sign(g, "TAKSİ", new(-.2f + s * .104f, 1.555f, 0), .10f, new Color(.08f, .06f, .02f), -90 * s);
                for (int i = 0; i < 22; i++)
                    foreach (int s in new[] { -1, 1 }) Block(g, new(-1.55f + i * .14f, .74f + (i % 2) * .05f, s * .925f), new(.14f, .05f, .008f), black, 0x0b0b0d);
            }
            StreetKit.Blocker(g, new(0, .7f, 0), new(sport ? 4.5f : hatch ? 3.9f : 4.8f, 1.4f, sport ? 1.95f : 1.85f));
            return g;
        }
    }
}
