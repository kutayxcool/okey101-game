using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Meydanın ortası: çınar, şadırvan, saat kulesi, oturma yerleri, satıcılar, durak ve arabalar.
    internal static partial class Meydan
    {
        // ---------- Ulu çınar ----------

        static readonly Vector3 plane = new(-11, 0, 12);

        // Gövdenin a açısında, h yüksekliğindeki (0–1) yarıçapı.
        static float Girth(float a, float h)
        {
            float girth = .92f + .85f * Mathf.Pow(1 - h, 5) + .22f * Mathf.Pow(h, 4);
            float root = Mathf.Pow(1 - h, 4) * .34f * Mathf.Max(0, Mathf.Sin(a * 6 + 1.3f));
            float knot = .10f * Mathf.Sin(a * 3 + h * 5) + .06f * Mathf.Sin(a * 9 - h * 7) + .07f * Mathf.PerlinNoise(Mathf.Cos(a) * 2 + 7, h * 9 + Mathf.Sin(a) * 2);
            return girth + root + knot;
        }

        /// <summary>Gövdedeki kovuk: içi karanlık, dudağı şişkin kabuk. Hikâyenin kutusu buradan çıkar.</summary>
        internal static Transform Hollow(Transform root)
        {
            const float a = -90 * Mathf.Deg2Rad, high = 1.36f;
            // Gövde yüzeyinde (x, y) kadar yana ve yukarı, out kadar dışarıdaki nokta; kovuğun kendi uzayında.
            Vector3 Skin(float x, float y, float o)
            {
                float h = (high + y - .25f) / 5.6f, t = a - x / Girth(a, h), r = Girth(t, h) + o;
                return P(-Mathf.Cos(t) * r - h * h * .25f, y, -Mathf.Sin(t) * r - Girth(a, (high - .25f) / 5.6f));
            }
            Vector2 Edge(float t, float k)
            {
                float wide = 1 + .07f * Mathf.Sin(t * 3 + .8f) + .045f * Mathf.Sin(t * 7);
                return new Vector2(Mathf.Cos(t) * .170f, Mathf.Sin(t) * .235f + .012f * Mathf.Cos(t * 2)) * (wide * k);
            }
            var g = Group(root, "Kovuk", plane + P(0, high, -Girth(a, (high - .25f) / 5.6f)), 180);
            // Karanlık iç: kenara doğru toprak rengine açılan üç halka.
            const int N = 36;
            foreach (var (from, to, color, o) in new[] { (0f, .74f, 0x060403, .036f), (.72f, .90f, 0x1a100a, .036f), (.88f, 1.06f, 0x33221a, .036f) })
            {
                var v = new List<Vector3>();
                var u = new List<Vector2>();
                var f = new List<int>();
                for (int i = 0; i <= N; i++)
                {
                    float t = i * 2 * Mathf.PI / N;
                    foreach (float k in new[] { from, to }) { var e = Edge(t, k); v.Add(Skin(e.x, e.y, o)); u.Add(e); }
                    if (i > 0) { int q = i * 2; f.AddRange(new[] { q - 2, q - 1, q + 1, q - 2, q + 1, q }); }
                }
                Put(g, "Boşluk", Shaped("Boşluk", v, u, f), Finish(color, .02f));
            }
            // Dudak: gövdeye yarı gömülü iki kabuk halkası.
            foreach (var (k, o, thick, color) in new[] { (1.12f, .010f, .044f, 0x6b5c40), (1.34f, -.022f, .052f, 0x7d6e50) })
            {
                var rim = new List<Vector3>();
                for (int i = 0; i < 44; i++) { float t = i * 2 * Mathf.PI / 44; var e = Edge(t, k + .03f * Mathf.Sin(t * 5 + k * 9)); rim.Add(Skin(e.x, e.y, o)); }
                Put(g, "Dudak", Tube(rim, thick, 9, true), Finish(color, .06f));
            }
            return g;
        }

        static void Plane(Transform k, System.Random r)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var g = Group(k, "Ulu çınar", plane);
            // Taş çember, toprak ve üstünde halka bank.
            Put(g, "Çember", Turned(new Vector2(1780, 430), new Vector2(2120, 440), new Vector2(2140, 410), new Vector2(2080, 390), new Vector2(2080, 60), new Vector2(2140, 40), new Vector2(2140, 0)), Finish(0xb4a88e, .15f));
            Put(g, "İç yüz", Turned(new Vector2(0, 330), new Vector2(1800, 330)), Finish(0x3a2c1e, .05f));
            for (int i = 0; i < 24; i++)
            {
                if (i % 6 == 0) continue;
                var q = Quaternion.Euler(0, i * 15, 0);
                foreach (float z in new[] { 1.86f, 2.00f }) Soft(g, q * P(0, .475f, z), P(z * .262f - .03f, .045f, .115f), .012f, Finish(0x8a5a34, .3f)).localRotation = q;
            }
            // Gövde: dibi yayvan, yüzeyi oluklu, kavlak kabuk lekeli.
            const int Sides = 40, Rings = 26;
            const float Tall = 5.6f;
            var v = new List<Vector3>();
            var c = new List<Vector2>();
            var t = new List<int>();
            for (int j = 0; j <= Rings; j++)
            {
                float h = j / (float)Rings, y = .25f + h * Tall;
                for (int i = 0; i <= Sides; i++)
                {
                    float a = i * 2 * Mathf.PI / Sides;
                    float rr = Girth(a, h);
                    v.Add(P(Mathf.Cos(a) * rr + h * h * .25f, y, Mathf.Sin(a) * rr));
                    c.Add(new Vector2(i * 5f / Sides, h * 3.2f));
                }
                if (j == 0) continue;
                int row = Sides + 1;
                for (int i = 0; i < Sides; i++) { int p = (j - 1) * row + i, q = p + row; t.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 }); }
            }
            Put(g, "Gövde", Shaped("Gövde", v, c, t), Bark);
            for (int i = 0; i < 8; i++) Blocker(g, Quaternion.Euler(0, i * 45, 0) * P(0, .7f, 1.68f), P(1.76f, 1.4f, .9f));
            Blocker(g, P(0, 1.5f, 0), P(2.4f, 3, 2.4f));
            // Ana dallar ve yaprak kümeleri.
            var crowns = new List<(Vector3 at, float size)>();
            var fork = P(.2f, 5.2f, 0);
            for (int b = 0; b < 9; b++)
            {
                float yaw = b * 40 + R(-12, 12), reach = b % 3 == 2 ? R(2.4f, 3.4f) : R(4.4f, 6.2f), rise = b % 3 == 2 ? R(5.2f, 6.4f) : R(2.4f, 4.2f);
                var q = Quaternion.Euler(0, yaw, 0);
                var path = Smooth(6, fork, fork + q * P(R(-.3f, .3f), rise * .38f, reach * .30f), fork + q * P(R(-.5f, .5f), rise * .66f, reach * .68f), fork + q * P(R(-.4f, .4f), rise, reach));
                Put(g, "Dal", Taper(path, .46f, .11f, 9), Bark);
                crowns.Add((path[^1], R(2.3f, 2.9f)));
                for (int s = 0; s < 3; s++)
                {
                    var from = path[path.Count / 2 + s * 2];
                    var tip = from + Quaternion.Euler(0, yaw + (s - 1) * 62 + R(-14, 14), 0) * P(0, R(.8f, 1.9f), R(1.7f, 2.7f));
                    Put(g, "Dalcık", Taper(Smooth(4, from, (from + tip) / 2 + P(0, .28f, 0), tip), .15f, .05f, 6), Bark);
                    crowns.Add((tip, R(1.6f, 2.2f)));
                }
            }
            crowns.Add((fork + P(0, 5.6f, 0), 3.0f));
            Foliage(g, crowns, 230, .30f, r, new[] { 0x4f7a34, 0x628c3c, 0x3f6a2e, 0x76993f });
            // Dökülmüş yapraklar.
            for (int i = 0; i < 90; i++)
            {
                float a = R(0, 6.28f), q = R(2.3f, 7.5f);
                DecorKit.Leaf(g, P(Mathf.Cos(a) * q, .014f, Mathf.Sin(a) * q), r.Next(360), 0, .14f, .10f, new[] { 0xb8862c, 0x9a6a24, 0x8a8a34, 0xc8a040 }[r.Next(4)], .05f);
            }
        }

        static Material bark;
        static Material Bark => bark ? bark : bark = Lit(Tex(512, (x, y) =>
        {
            float a = Mathf.PerlinNoise(x * .018f, y * .012f), b = Mathf.PerlinNoise(x * .05f + 40, y * .035f + 9), f = Mathf.PerlinNoise(x * .22f, y * .09f);
            var c = a + b * .5f > .86f ? new Color(.74f, .70f, .56f) : a * .6f + b * .6f > .56f ? new Color(.56f, .52f, .40f) : new Color(.40f, .36f, .28f);
            return c * (.82f + .28f * f);
        }), .08f);

        static Mesh Shaped(string name, List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            if (uv != null) m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Uca doğru incelen dal.
        internal static Mesh Taper(IReadOnlyList<Vector3> path, float from, float to, int sides)
        {
            var v = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            var side = Vector3.Cross((path[1] - path[0]).normalized, Vector3.right).normalized;
            float run = 0;
            for (int i = 0; i < path.Count; i++)
            {
                var dir = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                side = Vector3.ProjectOnPlane(side, dir).normalized;
                var up = Vector3.Cross(dir, side);
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                float r = Mathf.Lerp(from, to, Mathf.Pow(i / (path.Count - 1f), .8f));
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * 2 * Mathf.PI / sides;
                    v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
                    u.Add(new Vector2(s * 2f / sides, run / 2));
                }
                if (i == 0) continue;
                int row = sides + 1;
                for (int s = 0; s < sides; s++) { int p = (i - 1) * row + s, q = p + row; t.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q }); }
            }
            return Shaped("Dal", v, u, t);
        }

        // Yaprak kümeleri: koyu, pürüzlü çekirdek ve yüzeyine serpilmiş, dışa bakan normalli yapraklar.
        internal static void Foliage(Transform g, List<(Vector3 at, float size)> crowns, int leaves, float leaf, System.Random r, int[] greens)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var core = (v: new List<Vector3>(), n: new List<Vector3>(), t: new List<int>());
            var coats = new (List<Vector3> v, List<Vector3> n, List<int> t)[greens.Length];
            for (int i = 0; i < coats.Length; i++) coats[i] = (new(), new(), new());
            foreach (var (at, size) in crowns)
            {
                const int A = 14, B = 8;
                int from = core.v.Count;
                float seed = R(0, 50);
                for (int j = 0; j <= B; j++)
                    for (int i = 0; i <= A; i++)
                    {
                        float a = i % A * 2 * Mathf.PI / A, b = j * Mathf.PI / B;
                        var d = P(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                        float rr = size * (.62f + .30f * Mathf.PerlinNoise(d.x * 1.6f + seed, d.z * 1.6f + d.y * 1.3f + seed));
                        core.v.Add(at + Vector3.Scale(d, P(rr, rr * .74f, rr)));
                        core.n.Add(d);
                    }
                for (int j = 0; j < B; j++)
                    for (int i = 0; i < A; i++) { int p = from + j * (A + 1) + i, q = p + A + 1; core.t.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q }); }
                int count = Mathf.RoundToInt(leaves * size * size / 5);
                for (int i = 0; i < count; i++)
                {
                    float y = R(-.85f, 1), a = R(0, 6.283f), s = Mathf.Sqrt(1 - y * y);
                    var d = P(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                    var p = at + Vector3.Scale(d, P(size, size * .78f, size)) * R(.66f, 1.04f);
                    // Alttakiler koyu, üsttekiler açık.
                    int tone = Mathf.Clamp((int)(greens.Length * (.5f + .42f * y + R(-.25f, .25f))), 0, greens.Length - 1);
                    var (v, n, t) = coats[tone];
                    var turn = Quaternion.LookRotation(d + P(R(-.7f, .7f), R(-.6f, .4f), R(-.7f, .7f))) * Quaternion.Euler(0, 0, R(0, 360));
                    float w = leaf * R(.7f, 1.25f);
                    for (int side = 0; side < 2; side++)
                    {
                        int k = v.Count;
                        // Çınar yaprağı: beş köşeli.
                        foreach (var o in new[] { P(0, -.55f, 0), P(.52f, -.18f, .08f), P(.30f, .42f, 0), P(0, .62f, .10f), P(-.30f, .42f, 0), P(-.52f, -.18f, .08f) }) { v.Add(p + turn * o * w); n.Add((d + P(0, .25f, 0)).normalized); }
                        for (int q = 1; q < 5; q++) t.AddRange(side == 0 ? new[] { k, k + q, k + q + 1 } : new[] { k, k + q + 1, k + q });
                    }
                }
            }
            void Make(string name, (List<Vector3> v, List<Vector3> n, List<int> t) part, int rgb)
            {
                if (part.v.Count == 0) return;
                var m = new Mesh { name = name };
                if (part.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(part.v); m.SetNormals(part.n); m.SetTriangles(part.t, 0); m.RecalculateBounds();
                Put(g, name, m, Finish(rgb, .12f));
            }
            Make("Yaprak içi", core, Darker(greens[0], .62f));
            for (int i = 0; i < coats.Length; i++) Make("Yaprak", coats[i], greens[i]);
        }

        // Meydanın küçük ağaçları: demir ızgaralı, budanmış ıhlamur.
        internal static void Linden(Transform k, Vector3 at, System.Random r)
        {
            var g = Group(k, "Ihlamur", at, r.Next(360));
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Put(g, "Izgara", Disk(.62f, .18f, 24), Finish(0x2e3032, .35f), P(0, .012f, 0));
            var top = P(R(-.1f, .1f), 2.3f, R(-.1f, .1f));
            Put(g, "Gövde", Taper(Smooth(4, P(0, 0, 0), P(R(-.05f, .05f), 1.2f, 0), top), .13f, .09f, 8), Bark);
            var crowns = new List<(Vector3, float)> { (top + P(0, 1.35f, 0), 1.25f) };
            for (int i = 0; i < 4; i++)
            {
                var tip = top + Quaternion.Euler(0, i * 90 + R(-20, 20), 0) * P(0, R(.55f, 1.0f), R(.6f, .85f));
                Put(g, "Dal", Taper(new[] { top, (top + tip) / 2 + P(0, .1f, 0), tip }, .07f, .03f, 5), Bark);
                crowns.Add((tip, R(.85f, 1.1f)));
            }
            Foliage(g, crowns, 260, .17f, r, new[] { 0x5a8a3a, 0x6f9c46, 0x47752f });
            Blocker(k, at + P(0, 1, 0), P(.3f, 2, .3f));
        }

        // ---------- Şadırvan ----------

        static void Sadirvan(Transform k, Transform live, Transform lamps, MeydanLife life)
        {
            var at = P(Axis, 0, 20);
            var g = Group(k, "Şadırvan", at);
            var marble = Tint(Marble, 0xf2ece0);
            Mesh Eight(float r, float h) => Prism(Ring(r), h, 1.2f);
            Put(g, "Basamak", Eight(2.75f, .15f), Finish(0xc4baa6, .3f));
            Put(g, "Basamak", Eight(2.45f, .15f), Finish(0xcfc6b2, .3f), P(0, .15f, 0));
            Put(g, "Hazne", Eight(1.12f, 1.12f), marble, P(0, .30f, 0));
            Put(g, "Hazne başı", Eight(1.22f, .10f), marble, P(0, 1.38f, 0));
            Put(g, "Yalak", Turned(new Vector2(1180, 20), new Vector2(1560, 20), new Vector2(1620, 260), new Vector2(1760, 270), new Vector2(1780, 200), new Vector2(1740, 0)), marble, P(0, .30f, 0));
            Put(g, "Su", Disk(1.62f, 1.05f), Finish(0x4a8a92, .96f, .1f), P(0, .50f, 0));
            // Hazne yüzleri: çini pano, pirinç musluk ve ince su.
            var water = Paint(0xc8e8f0, true);
            for (int i = 0; i < 8; i++)
            {
                var side = Group(g, "Yüz", Vector3.zero, i * 45 + 22.5f);
                float z = 1.12f * Mathf.Cos(Mathf.PI / 8);
                Block(side, P(0, .92f, z + .004f), P(.62f, .70f, .012f), Tint(Cini, 0xffffff), 0x2a6a8a);
                foreach (float x in new[] { -.34f, .34f }) Block(side, P(x, .92f, z + .010f), P(.05f, .80f, .03f), Gold, 0);
                Disc(side, P(0, .86f, z + .03f), .10f, .03f, 0xb98d45).localEulerAngles = P(90, 0, 0);
                Put(side, "Musluk", Tube(Smooth(4, P(0, .86f, z + .03f), P(0, .87f, z + .13f), P(0, .82f, z + .17f)), .016f, 7), Brass);
                Block(side, P(0, .92f, z + .11f), P(.08f, .014f, .014f), Brass, 0);
                Put(side, "Akan su", Tube(new[] { P(0, .81f, z + .17f), P(0, .64f, z + .172f), P(0, .505f, z + .175f) }, .006f, 5), water);
                // Taş tabure.
                Put(side, "Oturak", Turned(new Vector2(0, 300), new Vector2(150, 300), new Vector2(165, 280), new Vector2(120, 200), new Vector2(130, 30), new Vector2(160, 0)), Finish(0xd8cfbc, .3f), P(0, .30f, 2.05f));
                // Sütunlar köşelerdedir.
                var foot = Quaternion.Euler(0, i * 45, 0) * P(0, .30f, 2.24f);
                Put(g, "Sütun", Turned(new Vector2(0, 2600), new Vector2(150, 2600), new Vector2(150, 2520), new Vector2(105, 2420), new Vector2(84, 2380), new Vector2(98, 260), new Vector2(120, 220), new Vector2(120, 160), new Vector2(150, 140), new Vector2(150, 0)), marble, foot);
                Blocker(g, foot + P(0, 1.2f, 0), P(.24f, 2.4f, .24f));
            }
            // Kemerli alınlık, geniş ahşap saçak, kurşun kubbe.
            var wood = Finish(0x5a3420, .35f);
            for (int i = 0; i < 8; i++)
            {
                var side = Group(g, "Kemer", Vector3.zero, i * 45 + 22.5f);
                float z = 2.24f * Mathf.Cos(Mathf.PI / 8), half = 2.24f * Mathf.Sin(Mathf.PI / 8);
                var shape = new List<Vector3>();
                for (int j = 0; j <= 14; j++) { float a = Mathf.PI * j / 14; shape.Add(P(-Mathf.Cos(a) * (half - .10f), 2.62f + .50f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), .7f), z)); }
                Put(side, "Kemer", Ribbon(shape, P(0, 0, 1) * .10f), marble);
                Block(side, P(0, 3.26f, z), P(half * 2 + .04f, .20f, .20f), marble, 0);
                Block(side, P(0, 3.40f, z + .02f), P(half * 2 + .10f, .07f, .28f), Gold, 0);
                for (int j = -1; j <= 1; j++) Put(side, "Payanda", Tube(new[] { P(j * half * .62f, 3.10f, z + .06f), P(j * half * .8f, 3.44f, z + .75f) }, .03f, 5), wood);
            }
            Put(g, "Saçak altı", Eight(3.25f, .07f), wood, P(0, 3.44f, 0));
            Put(g, "Saçak", Eight(3.32f, .07f), Finish(0xe4dac2, .3f), P(0, 3.51f, 0));
            var lead = Finish(0x71808a, .42f, .1f);
            Put(g, "Saçak kurşunu", Turned(new Vector2(1900, 560), new Vector2(3360, 60), new Vector2(3360, 0)), lead, P(0, 3.56f, 0));
            var dome = new List<Vector2>();
            for (int i = 0; i <= 14; i++) { float a = i * 90 / 14f * Mathf.Deg2Rad; dome.Add(new Vector2(1920 * Mathf.Sin(a), 1450 * Mathf.Cos(a))); }
            Put(g, "Kubbe", Turned(dome.ToArray()), lead, P(0, 4.08f, 0));
            for (int i = 0; i < 16; i++)
            {
                var rib = new List<Vector3>();
                for (int j = 0; j <= 8; j++) { float a = (6 + j * 10.5f) * Mathf.Deg2Rad; rib.Add(Quaternion.Euler(0, i * 22.5f, 0) * P(0, 4.08f + 1.46f * Mathf.Cos(a), 1.93f * Mathf.Sin(a))); }
                Put(g, "Dilim", Tube(rib, .022f, 5), lead);
            }
            Put(g, "Alem", Turned(new Vector2(0, 760), new Vector2(18, 560), new Vector2(70, 470), new Vector2(24, 380), new Vector2(100, 220), new Vector2(26, 110), new Vector2(40, 0)), Gold, P(0, 5.48f, 0));
            // Tavandan sarkan kandil.
            Line(g, P(0, 3.44f, 0), P(0, 2.72f, 0), .012f, 0x2a2a2c);
            Put(g, "Kandil", Turned(new Vector2(60, 340), new Vector2(150, 260), new Vector2(170, 180), new Vector2(110, 60), new Vector2(0, 0)), Brass, P(0, 2.42f, 0));
            Ball(lamps, at + P(0, 2.62f, 0), P(.20f, .22f, .20f), 0xffdc98, true);
            Lamp(lamps, at + P(0, 2.45f, 0), 4.2f, new Color(1, .80f, .50f), 7);
            for (int i = 0; i < 4; i++) { var b = Shapes.Root(g, "Engel", P(0, .7f, 0)); b.localRotation = Quaternion.Euler(0, i * 45, 0); b.gameObject.AddComponent<BoxCollider>().size = P(3.4f, 1.4f, 1.42f); }
            life.Water = Shapes.Root(live, "Su sesi", at + P(0, .8f, 0));
        }

        static List<Vector2> Ring(float r, int n = 8)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; o.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            return o;
        }

        // ---------- Saat kulesi ----------

        static void Tower(Transform k, Transform live, Transform lamps, MeydanLife life)
        {
            var at = P(14, 0, 27);
            var g = Group(k, "Saat kulesi", at);
            var stone = Plaster(0xdccba6);
            var line = Finish(0xf0e6d0, .25f);
            Soft(g, P(0, .15f, 0), P(4.0f, .30f, 4.0f), .03f, Finish(0xb8ad98, .2f));
            Soft(g, P(0, .42f, 0), P(3.4f, .26f, 3.4f), .03f, Finish(0xc4baa4, .2f));
            void Block4(float half, float y0, float y1, Material m) => Piece(g, P(-half, y0, -half), P(half, y1, half), m, 2.4f, false, "Kule");
            Block4(1.35f, .55f, 3.3f, stone);
            Block4(1.10f, 3.3f, 7.4f, stone);
            Block4(1.22f, 7.4f, 9.6f, stone);
            foreach (var (half, y, h) in new[] { (1.45f, .55f, .16f), (1.42f, 3.22f, .10f), (1.54f, 3.32f, .10f), (1.44f, 3.42f, .08f), (1.20f, 7.24f, .10f), (1.32f, 7.34f, .12f), (1.34f, 9.52f, .10f), (1.50f, 9.62f, .12f), (1.62f, 9.74f, .10f) })
                Soft(g, P(0, y + h / 2, 0), P(half * 2, h, half * 2), .02f, line);
            for (int s = 0; s < 4; s++)
            {
                var f = Group(g, "Yüz", Vector3.zero, s * 90);
                // Kaidede sivri kemerli niş, gövdede dar pencere, üstte kadran.
                Block(f, P(0, 1.75f, 1.352f), P(1.3f, 2.1f, .02f), Finish(s == 2 ? 0x4a2c1c : 0xc4b288, .25f), 0);
                foreach (int x in new[] { -1, 1 }) Block(f, P(x * .72f, 1.75f, 1.38f), P(.14f, 2.2f, .08f), line, 0);
                Put(f, "Kemer", Ribbon(Arc3(P(0, 2.55f, 1.38f), .72f, 14), P(0, 0, 1) * .12f), line);
                Block(f, P(0, 5.4f, 1.102f), P(.42f, 1.5f, .02f), Finish(0x24303a, .9f), 0);
                foreach (int x in new[] { -1, 1 }) Block(f, P(x * .27f, 5.4f, 1.12f), P(.10f, 1.7f, .06f), line, 0);
                Block(f, P(0, 6.24f, 1.12f), P(.66f, .12f, .08f), line, 0);
                Block(f, P(0, 4.56f, 1.14f), P(.72f, .10f, .12f), line, 0);
                foreach (int x in new[] { -1, 1 }) for (int i = 0; i < 8; i++) Soft(f, P(x * (i % 2 == 0 ? .98f : 1.02f), 3.75f + i * .44f, 1.10f), P(i % 2 == 0 ? .26f : .18f, .38f, .05f), .01f, line);
                var disc = Put(f, "Kadran", Turned(new Vector2(0, 40), new Vector2(760, 40), new Vector2(840, 60), new Vector2(880, 40), new Vector2(880, 0)), line, P(0, 8.45f, 1.20f));
                disc.localRotation = Quaternion.Euler(90, 0, 0);
                Put(f, "Kadran yüzü", Disk(.77f, 0, 40), Finish(0xf6f0e0, .35f), P(0, 8.45f, 1.244f)).localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < 12; i++)
                {
                    var q = Quaternion.Euler(0, 0, i * 30);
                    var mark = Block(f, P(0, 8.45f, 1.252f) + q * P(0, .63f, 0), P(i % 3 == 0 ? .07f : .035f, .15f, .006f), Finish(0x1c1c1e, .3f), 0);
                    mark.localRotation = q;
                }
                var face = Group(live, "Akrep yelkovan", at + Quaternion.Euler(0, s * 90, 0) * P(0, 8.45f, 1.262f), s * 90);
                foreach (var (len, w) in new[] { (.42f, .055f), (.62f, .036f) })
                {
                    var hand = Shapes.Root(face, "İbre");
                    Soft(hand, P(0, len / 2 - .06f, len > .5f ? .012f : 0), P(w, len + .10f, .010f), .004f, Finish(0x141416, .4f));
                    life.Hands.Add(hand);
                }
                Disc(face, P(0, 0, .016f), .10f, .014f, 0xb98d45).localEulerAngles = P(90, 0, 0);
                Put(Group(lamps, "Kadran ışığı", at, s * 90), "Aydınlık kadran", Disk(.76f, 0, 40), Paint(0xffeec4, true), P(0, 8.45f, 1.247f)).localRotation = Quaternion.Euler(90, 0, 0);
            }
            // Çan köşkü.
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Put(g, "Direk", Turned(new Vector2(0, 1500), new Vector2(150, 1500), new Vector2(110, 1400), new Vector2(100, 120), new Vector2(150, 90), new Vector2(150, 0)), line, P(x * .95f, 9.84f, z * .95f));
            Soft(g, P(0, 11.42f, 0), P(2.5f, .18f, 2.5f), .03f, line);
            Put(g, "Çan", Turned(new Vector2(0, 620), new Vector2(110, 600), new Vector2(200, 460), new Vector2(250, 160), new Vector2(340, 20), new Vector2(330, 0), new Vector2(0, 40)), Brass, P(0, 10.55f, 0));
            Put(g, "Kubbe", Turned(new Vector2(0, 1500), new Vector2(120, 1420), new Vector2(520, 1080), new Vector2(900, 620), new Vector2(1080, 240), new Vector2(1240, 40), new Vector2(1260, 0)), Finish(0x71808a, .42f, .1f), P(0, 11.5f, 0));
            Put(g, "Alem", Turned(new Vector2(0, 900), new Vector2(18, 640), new Vector2(80, 520), new Vector2(26, 400), new Vector2(110, 230), new Vector2(26, 100), new Vector2(50, 0)), Gold, P(0, 12.95f, 0));
            Blocker(g, P(0, 1.5f, 0), P(3.9f, 3, 3.9f));
            Lamp(lamps, at + P(0, 4.4f, -3.0f), 3.2f, new Color(1, .84f, .58f), 7);
        }
        static List<Vector3> Arc3(Vector3 c, float r, int steps)
        {
            var o = new List<Vector3>();
            for (int i = 0; i <= steps; i++) { float a = Mathf.PI * i / steps; o.Add(c + P(-Mathf.Cos(a) * r, Mathf.Sin(a) * r * .62f, 0)); }
            return o;
        }

        // ---------- Banklar, fenerler, satıcılar ----------

        internal static void Bench(Transform k, Vector3 at, float yaw)
        {
            var g = Group(k, "Bank", at, yaw); // oturan +Z'ye bakar
            var iron = Finish(0x1f3a2c, .4f, .2f);
            var wood = Finish(0x9a643a, .32f);
            foreach (int s in new[] { -1, 1 })
                Put(g, "Ayak", Tube(Smooth(5, P(s * .72f, 0, .20f), P(s * .72f, .30f, .16f), P(s * .72f, .43f, .22f), P(s * .72f, .43f, -.16f), P(s * .72f, .62f, -.23f), P(s * .72f, .90f, -.31f)), .022f, 6), iron);
            foreach (int s in new[] { -1, 1 }) { Put(g, "Arka ayak", Tube(new[] { P(s * .72f, .43f, -.16f), P(s * .72f, 0, -.26f) }, .022f, 6), iron); Put(g, "Kolçak", Tube(Smooth(4, P(s * .72f, .43f, .22f), P(s * .72f, .66f, .20f), P(s * .72f, .68f, -.10f), P(s * .72f, .70f, -.25f)), .018f, 6), iron); }
            for (int i = 0; i < 4; i++) Soft(g, P(0, .455f, .19f - i * .105f), P(1.66f, .035f, .088f), .010f, wood);
            for (int i = 0; i < 4; i++) Soft(g, P(0, .56f + i * .105f, -.205f - i * .032f), P(1.66f, .088f, .030f), .010f, wood).localEulerAngles = P(-16, 0, 0);
            Blocker(g, P(0, .45f, -.02f), P(1.7f, .9f, .6f));
        }

        static void Furniture(Transform k, Transform live, Transform lamps, System.Random r)
        {
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0); Bench(k, P(Axis, 0, 20) + q * P(0, 0, 5.0f), 45 + i * 90 + 180); }
            Bench(k, P(-22.6f, 0, 17.6f), 90); Bench(k, P(-22.6f, 0, 26.4f), 90); Bench(k, P(22.6f, 0, 14.6f), -90); Bench(k, P(22.6f, 0, 25.6f), -90);

            // İki kollu dökme demir fenerler.
            void Lantern(float x, float z)
            {
                var g = Group(k, "Fener", P(x, 0, z));
                var iron = Finish(0x1c2422, .42f, .25f);
                Put(g, "Direk", lanternPost = lanternPost ? lanternPost : Turned(new Vector2(0, 3900), new Vector2(40, 3880), new Vector2(34, 3300), new Vector2(60, 3240), new Vector2(34, 3180), new Vector2(48, 1000), new Vector2(84, 960), new Vector2(84, 860), new Vector2(60, 820), new Vector2(74, 300), new Vector2(150, 240), new Vector2(170, 60), new Vector2(190, 0)), iron);
                Put(g, "Kol", Tube(Smooth(6, P(-.62f, 3.42f, 0), P(-.40f, 3.22f, 0), P(0, 3.42f, 0), P(.40f, 3.22f, 0), P(.62f, 3.42f, 0)), .024f, 7), iron);
                foreach (var (dx, dy) in new[] { (-.62f, 3.44f), (.62f, 3.44f), (0f, 3.92f) })
                {
                    Put(g, "Fanus", lanternGlass = lanternGlass ? lanternGlass : Turned(new Vector2(0, 340), new Vector2(120, 330), new Vector2(150, 300), new Vector2(105, 30), new Vector2(80, 0), new Vector2(0, 0)), Finish(0xe8e0c8, .6f), P(dx, dy, 0));
                    Put(g, "Şapka", lanternCap = lanternCap ? lanternCap : Turned(new Vector2(0, 230), new Vector2(18, 170), new Vector2(60, 120), new Vector2(170, 10), new Vector2(172, 0), new Vector2(0, 0)), iron, P(dx, dy + .32f, 0));
                    Put(lamps, "Fanus ışığı", lanternGlass, Paint(0xffe0a0, true), P(x + dx, dy + .008f, z)).localScale = P(1.02f, .97f, 1.02f);
                }
                Lamp(lamps, P(x, 3.6f, z), 6.2f, new Color(1, .80f, .52f), 13);
                Blocker(g, P(0, 1, 0), P(.36f, 2, .36f));
            }
            foreach (var (x, z) in new[] { (-18f, 21.8f), (-4.6f, 25.6f), (9.8f, 12.4f), (19.6f, 20f), (-20f, 30.4f), (21.5f, 30.4f), (-17.6f, 7.0f), (18.4f, 7.0f), (-29.5f, 3.4f), (29.5f, 3.4f) }) Lantern(x, z);

            foreach (var (x, z) in new[] { (-23.4f, 13.4f), (-23.4f, 22f), (-23.4f, 29.6f), (23.4f, 13.0f), (23.4f, 21.2f), (23.4f, 29.2f), (10.2f, 30.6f), (17.8f, 30.6f), (-14.6f, 30.6f) }) Linden(k, P(x, 0, z), r);

            // Çiçek tarhları.
            foreach (var (x, z, w, d) in new[] { (17.6f, 17.4f, 3.4f, 2.0f), (-18.4f, 17.4f, 3.6f, 2.2f) })
            {
                var g = Group(k, "Tarh", P(x, 0, z));
                foreach (int s in new[] { -1, 1 }) { Soft(g, P(0, .14f, s * d / 2), P(w + .16f, .28f, .16f), .03f, Finish(0xb8ad98, .2f)); Soft(g, P(s * w / 2, .14f, 0), P(.16f, .28f, d), .03f, Finish(0xb8ad98, .2f)); }
                Block(g, P(0, .10f, 0), P(w, .20f, d), Finish(0x3a2a1c, .05f), 0);
                for (int i = 0; i < 230; i++)
                {
                    float a = ((float)r.NextDouble() - .5f) * (w - .3f), b = ((float)r.NextDouble() - .5f) * (d - .3f), h = .30f + (float)r.NextDouble() * .16f;
                    Ball(g, P(a, h - .06f, b), P(.13f, .12f, .13f), i % 2 == 0 ? 0x3f6b34 : 0x527f40);
                    if (i % 2 == 0) Ball(g, P(a + .03f, h + .05f, b), Vector3.one * (.06f + r.Next(3) * .015f), blooms[(int)((a / w + .5f) * 4.99f)]);
                }
                Blocker(g, P(0, .3f, 0), P(w + .2f, .6f, d + .2f));
            }
            Simitci(k, live, P(-4.6f, 0, 14.2f), 118);
            Shoeshine(k, live, P(8.6f, 0, 10.6f), -150);
            Kiosk(k, lamps, P(-9.4f, 0, 29.4f), 0);
            // Posta kutusu ve çöp kovaları.
            var post = Group(k, "Posta kutusu", P(7.6f, 0, 31.6f), 180);
            Soft(post, P(0, .95f, 0), P(.46f, .72f, .36f), .05f, Finish(0xf0c020, .5f));
            Disc(post, P(0, .30f, 0), .09f, .6f, 0x2a2a2c);
            Block(post, P(0, 1.16f, .183f), P(.30f, .035f, .012f), Finish(0x1a1a1c, .4f), 0);
            Sign(post, "PTT", P(0, .94f, .186f), .15f, new Color(.08f, .14f, .32f), 180);
            Blocker(post, P(0, .7f, 0), P(.5f, 1.4f, .4f));
            foreach (var (x, z) in new[] { (-6.6f, 22.8f), (9.2f, 25.8f), (20.8f, 11.6f) })
            {
                Put(k, "Çöp kovası", Turned(new Vector2(170, 720), new Vector2(200, 720), new Vector2(205, 690), new Vector2(170, 60), new Vector2(150, 0), new Vector2(0, 0)), Finish(0x2c4a3a, .35f), P(x, 0, z));
                Disc(k, P(x, .60f, z), .34f, .02f, 0x16181a);
                Blocker(k, P(x, .4f, z), P(.42f, .8f, .42f));
            }
        }
        static Mesh lanternPost, lanternGlass, lanternCap;

        // Simitçi arabası: kırmızı boyalı, camlı, pirinç bantlı; tezgâhında üst üste simitler.
        static void Simitci(Transform k, Transform live, Vector3 at, float yaw)
        {
            var g = Group(k, "Simit arabası", at, yaw);
            var red = Finish(0xb01c20, .55f);
            Soft(g, P(0, .72f, 0), P(1.5f, .50f, .72f), .03f, red);
            foreach (float y in new[] { .52f, .92f }) Soft(g, P(0, y, 0), P(1.54f, .04f, .76f), .01f, Brass);
            Sign(g, "TAZE SİMİT", P(0, .72f, .372f), .16f, new Color(1, .88f, .5f), 180);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Soft(g, P(x * .71f, 1.28f, z * .32f), P(.04f, .70f, .04f), .008f, Brass);
            Soft(g, P(0, 1.65f, 0), P(1.66f, .06f, .88f), .02f, red);
            Put(g, "Tepe", Prism(new[] { new Vector2(.80f, .42f), new Vector2(-.80f, .42f), new Vector2(-.80f, -.42f), new Vector2(.80f, -.42f) }, .05f), Finish(0xf0e4c8, .3f), P(0, 1.68f, 0));
            if (Bootstrap.Current.glass) { Block(g, P(0, 1.28f, .34f), P(1.42f, .66f, .008f), Bootstrap.Current.glass, 0); foreach (int x in new[] { -1, 1 }) Block(g, P(x * .73f, 1.28f, 0), P(.008f, .66f, .64f), Bootstrap.Current.glass, 0); }
            for (int row = 0; row < 7; row++) for (int c = 0; c < 6 - row % 2; c++) for (int d = 0; d < 3; d++) VenuePropsSimit(g, P(-.55f + c * .215f + row % 2 * .10f, .96f + row * .034f, -.20f + d * .19f));
            foreach (int s in new[] { -1, 1 })
            {
                var wheel = Group(g, "Teker", P(s * .80f, .38f, -.05f));
                Put(wheel, "Jant", Tube(Arc(Vector3.zero, .34f, 0, 345, 23), .024f, 7, true), Finish(0x1c1c1e, .3f)).localEulerAngles = P(0, 0, 90);
                for (int i = 0; i < 5; i++) Line(wheel, Quaternion.Euler(i * 36, 0, 0) * P(0, .33f, 0), Quaternion.Euler(i * 36, 0, 0) * P(0, -.33f, 0), .018f, 0xd8c08a);
            }
            foreach (int s in new[] { -1, 1 }) Put(g, "Tutamak", Tube(Smooth(4, P(s * .5f, .80f, -.36f), P(s * .5f, .90f, -.62f), P(s * .5f, .94f, -.84f)), .018f, 6), Finish(0x5a3420, .4f));
            Blocker(g, P(0, .85f, -.05f), P(1.7f, 1.7f, .95f));
            var who = Group(live, "Simitçi yeri", at, yaw);
            Stand(who, "Simitçi", P(.10f, 0, -1.05f), 0, 4, 2, 1);
        }
        static Mesh simitRing;
        static void VenuePropsSimit(Transform g, Vector3 at)
        {
            var t = Put(g, "Simit", simitRing = simitRing ? simitRing : Tube(Arc(Vector3.zero, .068f, 0, 340, 17), .019f, 6, true), Finish(0xb06a28, .25f), at);
            t.localRotation = Quaternion.Euler(0, at.x * 400, 0);
        }

        // Boyacı: pirinç kubbeli sandık, alçak iskemle, müşteri koltuğu.
        static void Shoeshine(Transform k, Transform live, Vector3 at, float yaw)
        {
            var g = Group(k, "Boyacı", at, yaw);
            Soft(g, P(0, .17f, 0), P(.72f, .32f, .34f), .02f, Finish(0x5a2a18, .5f));
            foreach (float y in new[] { .04f, .32f }) Soft(g, P(0, y, 0), P(.76f, .035f, .38f), .008f, Brass);
            for (int i = 0; i < 6; i++) Put(g, "Boya şişesi", Turned(new Vector2(0, 150), new Vector2(22, 140), new Vector2(24, 110), new Vector2(12, 104), new Vector2(12, 90), new Vector2(34, 76), new Vector2(36, 6), new Vector2(0, 0)), i % 2 == 0 ? Brass : Finish(new[] { 0x1a1a1c, 0x5a2a14, 0x8a1c1c }[i / 2], .6f), P(-.28f + i * .112f, .336f, -.08f));
            Soft(g, P(0, .43f, .10f), P(.12f, .035f, .26f), .012f, Brass);
            foreach (int s in new[] { -1, 1 }) Disc(g, P(s * .20f, .19f, .172f), .16f, .012f, 0xd2a142).localEulerAngles = P(90, 0, 0);
            SalonChair(g, P(0, 0, .80f), 180, .47f, 0x24303a, 0x3a2416);
            Put(g, "İskemle", DecorKit.Round(.17f, .04f, .4f), Finish(0x8a5a34, .3f), P(0, .26f, -.52f));
            for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, i * 120, 0); Put(g, "Ayak", Tube(new[] { P(0, .26f, -.52f) + q * P(0, 0, .09f), P(0, 0, -.52f) + q * P(0, 0, .15f) }, .014f, 5), Finish(0x6a4024, .3f)); }
            Blocker(g, P(0, .3f, .3f), P(.8f, .6f, 1.4f));
        }

        // Gazete kulübesi: sekizgen, yeşil boyalı, dergi askıları dolu.
        static void Kiosk(Transform k, Transform lamps, Vector3 at, float yaw)
        {
            var g = Group(k, "Gazete kulübesi", at, yaw + 180);
            var green = Finish(0x1f4a38, .42f);
            var dark = Finish(0x163428, .42f);
            Soft(g, P(0, .50f, 0), P(2.2f, 1.0f, 1.6f), .03f, green);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Soft(g, P(x * 1.04f, 1.6f, z * .74f), P(.10f, 1.3f, .10f), .012f, dark);
            Soft(g, P(0, 1.6f, -.72f), P(2.0f, 1.3f, .06f), .01f, dark);
            foreach (int x in new[] { -1, 1 }) Soft(g, P(x * 1.02f, 1.6f, 0), P(.06f, 1.3f, 1.4f), .01f, dark);
            Soft(g, P(0, 1.02f, .16f), P(2.4f, .06f, 2.0f), .015f, Finish(0x7a4a2a, .4f));
            Soft(g, P(0, 2.34f, .10f), P(2.7f, .12f, 2.2f), .03f, green);
            Put(g, "Dam", Turned(new Vector2(0, 520), new Vector2(60, 500), new Vector2(300, 300), new Vector2(1050, 90), new Vector2(1200, 0)), Finish(0x4a6a5a, .4f), P(0, 2.40f, 0)).localScale = P(1.1f, 1, .85f);
            Soft(g, P(0, 2.34f, 1.21f), P(1.9f, .26f, .04f), .01f, Finish(0xc8a050, .5f));
            Sign(g, "GAZETE · DERGİ", P(0, 2.34f, 1.235f), .16f, new Color(.08f, .20f, .14f), 180);
            var r = new System.Random(5);
            int[] inks = { 0xc83a34, 0x2a5a9a, 0xe0b030, 0x3a8a5a, 0x8a4a8a, 0xe8e0d0, 0x24303a };
            void Mag(Vector3 c, float yawTo, float tilt)
            {
                var m = Group(g, "Dergi", c, yawTo);
                m.localRotation *= Quaternion.Euler(tilt, 0, 0);
                Box(m, Vector3.zero, P(.20f, .27f, .010f), inks[r.Next(7)]);
                Box(m, P(0, .095f, .006f), P(.17f, .045f, .003f), inks[r.Next(7)]);
                Box(m, P(r.Next(3) * .02f - .02f, -.03f, .006f), P(.12f, .13f, .003f), inks[r.Next(7)]);
            }
            for (int i = 0; i < 8; i++) for (int y = 0; y < 2; y++) Mag(P(-.86f + i * .245f, .30f + y * .34f, .84f), 0, -8);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) for (int y = 0; y < 3; y++) Mag(P(s * 1.13f, .62f + y * .36f, -.52f + i * .25f), s * 90, -4);
            for (int i = 0; i < 6; i++) for (int n = 0; n < 5; n++) Box(g, P(-.90f + i * .36f, 1.055f + n * .012f, .82f), P(.30f, .011f, .42f), n == 4 ? 0xf0ece0 : 0xd8d2c4).localEulerAngles = P(0, r.Next(7) - 3, 0);
            for (int i = 0; i < 6; i++) { Box(g, P(-.90f + i * .36f, 1.1105f, .92f), P(.24f, .002f, .06f), 0x1a1a1c); Box(g, P(-.95f + i * .36f, 1.1105f, .78f), P(.13f, .002f, .14f), inks[r.Next(7)]); }
            Box(lamps, at + Quaternion.Euler(0, yaw + 180, 0) * P(0, 2.255f, .5f), P(1.6f, .02f, .10f), 0xfff0cc, true);
            Lamp(lamps, at + Quaternion.Euler(0, yaw + 180, 0) * P(0, 2.05f, .7f), 2.4f, new Color(1, .88f, .66f), 4.5f);
            Blocker(g, P(0, 1.2f, .15f), P(2.4f, 2.4f, 2.0f));
        }

        // ---------- Durak ve cadde ----------

        static void Kerbside(Transform k, Transform lamps, System.Random r)
        {
            BusStop.Build(k, lamps, P(-1.6f, 0, Curb - .95f), 0, "ÇINARALTI", CareerMode.OpenBus);
            Automobile(k, P(-22, -.12f, Curb + 1.05f), 0, 0x8a2a24, CarStyle.Hatch);
            Automobile(k, P(-16.4f, -.12f, Curb + 1.05f), 0, 0xd8d4c8, CarStyle.Sedan);
            Automobile(k, P(15.6f, -.12f, Curb + 1.05f), 0, 0xf2b81c, CarStyle.Sedan, true);
            Automobile(k, P(21.4f, -.12f, Curb + 1.05f), 0, 0x24404a, CarStyle.Sedan);
            Automobile(k, P(-6, -.12f, Across - 1.05f), 180, 0x3a4a5a, CarStyle.Hatch);
            Automobile(k, P(10, -.12f, Across - 1.05f), 180, 0xb8b0a0, CarStyle.Hatch);
            // Taksi durağı levhası.
            var post = Group(k, "Taksi levhası", P(18.4f, 0, Curb - .4f));
            Disc(post, P(0, 1.25f, 0), .06f, 2.5f, 0x2a2c30);
            Soft(post, P(0, 2.55f, 0), P(.9f, .42f, .08f), .02f, Finish(0xffc928, .4f));
            foreach (float yaw in new[] { 0f, 180f }) Sign(post, "TAKSİ", P(0, 2.55f, yaw == 0 ? -.045f : .045f), .22f, new Color(.1f, .07f, .02f), yaw);
            foreach (float x in new[] { -38f, -24f, 8f, 26f, 40f }) StreetLamp(k, lamps, P(x, 0, Far - .9f), 90, false);
        }

        // ---------- Kapalı dükkân ----------

        // Satılık kahvehane: boyası atmış cephe, inik kepenkler, tahta çakılı pencere, silik tabela.
        static void Shut(Transform root, System.Random r)
        {
            var k = Closed = Shapes.Root(root, "Kapalı dükkân");
            var wall = Plaster(0xb8a888);
            var line = Finish(0xc8bca0, .15f);
            Piece(k, P(-8, 0, -12), P(8, 4.42f, 0), wall, 3.2f, true, "Gövde");
            Piece(k, P(-8.04f, 4.42f, -12.04f), P(8.04f, 4.50f, .06f), line, 2, false, "Harpuşta");
            Piece(k, P(-8.02f, 0, -.3f), P(8.02f, .5f, .04f), Finish(0x6a6050, .1f), 2, false, "Subasman");
            Piece(k, P(-8.03f, 3.42f, -.3f), P(8.03f, 3.56f, .07f), line, 2, false, "Silme");
            foreach (float x in new[] { -7.8f, -4.3f, .55f, 3.9f, 7.8f }) Piece(k, P(x - .18f, 0, -.1f), P(x + .18f, 3.42f, .05f), line, 2, false, "Sütun");
            foreach (var (x0, x1) in new[] { (-4.0f, .3f), (4.2f, 7.5f) })
            {
                Piece(k, P(x0, 0, .0f), P(x1, 2.7f, .03f), Shutter, 1.5f, false, "Kepenk");
                Piece(k, P(x0 - .05f, 2.7f, 0), P(x1 + .05f, 2.98f, .09f), Finish(0x5a5650, .2f), 2, false, "Kepenk kutusu");
                Soft(k, P((x0 + x1) / 2, .06f, .06f), P(.18f, .10f, .05f), .01f, Finish(0x8a7a50, .5f, .3f));
            }
            // Kapı: zincirli, camı gazete kaplı.
            Piece(k, P(1.5f, 0, .0f), P(2.95f, 2.5f, .03f), Finish(0x4a3a2c, .2f), 2, false, "Kapı");
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Box(k, P(2.225f + s * .34f, 1.05f + i * .46f, .036f), P(.56f, .44f, .006f), i % 2 == 0 ? 0xc8c0a8 : 0xb8b098).localEulerAngles = P(0, 0, r.Next(5) - 2);
            Put(k, "Zincir", Tube(Smooth(4, P(1.98f, 1.02f, .05f), P(2.22f, .92f, .07f), P(2.46f, 1.02f, .05f)), .014f, 5), Finish(0x3a3a3c, .4f, .3f));
            // Soldaki pencere: çapraz tahtalar.
            Piece(k, P(-7.4f, .9f, .0f), P(-4.8f, 2.8f, .02f), Finish(0x1c2024, .5f), 2, false, "Pencere");
            for (int i = 0; i < 5; i++) { var b = Soft(k, P(-6.1f, 1.10f + i * .38f, .04f), P(2.75f, .20f, .03f), .006f, Finish(i % 2 == 0 ? 0x8a6a48 : 0x7a5c3c, .1f)); b.localEulerAngles = P(0, 0, r.Next(11) - 5); }
            Soft(k, P(.0f, 3.98f, .05f), P(7.4f, .62f, .06f), .01f, Finish(0x4a5a50, .15f));
            Sign(k, "ÇINARALTI KAHVEHANESİ", P(0, 3.98f, .085f), .36f, new Color(.62f, .58f, .44f), 180);
            for (int i = 0; i < 34; i++) DecorKit.Leaf(k, P(-7.6f + (float)r.NextDouble() * 15, .02f, .12f + (float)r.NextDouble() * .5f), r.Next(360), -r.Next(40, 80), .26f, .03f, i % 3 == 0 ? 0x8a8a4a : 0x5a7a3a, .3f);
            Litter(k, P(0, 0, .8f), new Vector2(12, 1.2f), 22, r, .012f);
        }
    }

    // Meydanın canlılığı: saatin ibreleri, şadırvanın sesi, güvercinler ve gelip geçenler.
    internal sealed class MeydanLife : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal readonly List<Transform> Hands = new();   // sırayla akrep, yelkovan
        internal Transform Water;
        AudioSource water, air;

        sealed class Bird { public Transform T, Head, Wing0, Wing1; public Vector3 From, To; public float Fly = -1, Next, Yaw, Phase; public bool Walking; }
        readonly List<Bird> birds = new();
        static readonly Vector3 flock = new(-3.4f, 0, 18.2f);

        Passers passers;
        System.Random rng;

        // Yürüyüş yolları: yan sokak ağızlarından ve kaldırımdan girilir, ağacın ve şadırvanın çevresinden geçilir.
        static readonly Vector3[][] routes =
        {
            new[] { P(-29.6f, 0, 9.9f), P(-15.4f, 0, 9.2f), P(6, 0, 9.0f), P(18, 0, 9.6f), P(29.6f, 0, 10.2f) },
            new[] { P(-29.6f, 0, 4.6f), P(-18.6f, 0, 12.5f), P(-14.2f, 0, 17.4f), P(-7.6f, 0, 25.0f), P(3.6f, 0, 30.4f), P(12, 0, 32.4f), P(26.4f, 0, 32.5f) },
            new[] { P(29.6f, 0, 5.6f), P(19, 0, 11.2f), P(12.6f, 0, 18.6f), P(10.6f, 0, 23.6f), P(4, 0, 28.8f), P(-6.2f, 0, 31.6f), P(-26.4f, 0, 32.4f) },
        };

        internal void Begin(Transform live)
        {
            rng = new System.Random(41);
            passers = new Passers(Root(live, "Yayalar"), routes, hour => hour is > 7.5f and < 21 ? 5 : hour is > 21 or < 1 ? 2 : 1, 43);
            water = KiraathanePeople.Source(Water.gameObject, 13);
            water.loop = true;
            water.clip = Stream();
            air = KiraathanePeople.Source(Root(live, "Meydan havası", P(-6, 4, 16)).gameObject, 70);
            air.loop = true;
            air.clip = Resources.Load<AudioClip>("Sounds/Ambience/bahce_dongu");
            for (int i = 0; i < 16; i++) { birds.Add(Pigeon(live, i)); StreetBuilder.SetLayer(birds[i].T, StreetBuilder.Outside); }
        }

        static Transform Root(Transform p, string name, Vector3 at = default) => Shapes.Root(p, name, at);

        // Akan suyun sesi: süzülmüş gürültü ve ince damlalar, uçları birbirine bağlı.
        internal static AudioClip Stream()
        {
            const int Rate = 22050, N = Rate * 4, Fade = Rate / 2;
            var r = new System.Random(3);
            var raw = new float[N + Fade];
            float low = 0, mid = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                float n = (float)r.NextDouble() * 2 - 1;
                low += (n - low) * .30f;
                mid += (low - mid) * .06f;
                raw[i] = (low - mid) * (.34f + .08f * Mathf.Sin(i * .0011f) * Mathf.Sin(i * .00037f));
            }
            for (int d = 0; d < 90; d++)
            {
                int at = r.Next(raw.Length - 1400);
                float f = 700 + (float)r.NextDouble() * 1500, g = .03f + (float)r.NextDouble() * .06f;
                for (int i = 0; i < 1300; i++) raw[at + i] += g * Mathf.Exp(-i / 260f) * Mathf.Sin(i * f * (1 + i * .00022f) * 2 * Mathf.PI / Rate);
            }
            var s = new float[N];
            for (int i = 0; i < N; i++) s[i] = i < Fade ? Mathf.Lerp(raw[N + i], raw[i], i / (float)Fade) : raw[i];
            var clip = AudioClip.Create("Şadırvan", N, 1, Rate, false);
            clip.SetData(s, 0);
            return clip;
        }

        Bird Pigeon(Transform live, int i)
        {
            var b = new Bird { T = Root(live, "Güvercin"), Phase = i * 1.7f, Next = i * .3f, Yaw = i * 67 };
            int body = i % 5 == 0 ? 0xd8d4cc : i % 3 == 0 ? 0x6a6e78 : 0x8a909c, neck = i % 5 == 0 ? 0xc8c4bc : 0x3a5a58;
            Shapes.Ball(b.T, P(0, .115f, 0), P(.12f, .11f, .20f), body).localEulerAngles = P(-14, 0, 0);
            Shapes.Box(b.T, P(0, .115f, -.135f), P(.07f, .014f, .12f), StreetKit.Darker(body, .7f)).localEulerAngles = P(-8, 0, 0);
            foreach (int s in new[] { -1, 1 }) HouseRoom.Line(b.T, P(s * .025f, .07f, .01f), P(s * .028f, .002f, .02f), .008f, 0xc8583a);
            b.Head = Root(b.T, "Baş", P(0, .15f, .07f));
            Shapes.Ball(b.Head, P(0, .025f, .010f), P(.065f, .11f, .065f), neck);
            Shapes.Ball(b.Head, P(0, .080f, .028f), P(.055f, .052f, .062f), StreetKit.Darker(body, .85f));
            Shapes.Box(b.Head, P(0, .074f, .066f), P(.010f, .010f, .026f), 0x3a3230);
            foreach (int s in new[] { -1, 1 })
            {
                var w = Root(b.T, "Kanat", P(s * .05f, .14f, .02f));
                Shapes.Ball(w, P(s * .008f, -.015f, -.035f), P(.022f, .085f, .19f), StreetKit.Darker(body, .88f));
                Shapes.Box(w, P(s * .021f, -.02f, -.06f), P(.004f, .05f, .018f), 0x2a2c34);
                if (s < 0) b.Wing0 = w; else b.Wing1 = w;
            }
            PlaceKit.Weld(b.T, 0, b.Head, b.Wing0, b.Wing1);
            float a = i * 2.4f, q = .5f + .28f * i % 2.2f;
            b.T.localPosition = flock + P(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q);
            b.T.localRotation = Quaternion.Euler(0, b.Yaw, 0);
            return b;
        }

        void OnDisable()
        {
            passers?.Free();
        }

        void Update()
        {
            float minute = CareerMode.State.Data.minute % 1440;
            for (int i = 0; i < Hands.Count; i++)
            {
                float turn = i % 2 == 0 ? minute / 720 * 360 : minute % 60 * 6;
                Hands[i].localRotation = Quaternion.Euler(0, 0, turn); // +Z bize bakar: saat yönü yerelde artıdır
            }
            var eye = HouseMode.Eye;
            if (!eye) return;
            var at = transform.InverseTransformPoint(eye.transform.position);
            bool indoors = OwnShop.Current is { } shop && shop && shop.Zone(shop.Local(HouseMode.Root.InverseTransformPoint(eye.transform.position))) != SkyZone.Outside;
            Hum(water, KiraathanePeople.Quiet ? 0 : .34f * (indoors ? .2f : 1));
            float hour = minute / 60;
            Hum(air, KiraathanePeople.Quiet ? 0 : (hour is > 7 and < 20 ? .20f : .06f) * (indoors ? .15f : 1));
            if (HouseHud.Frozen) return;
            Birds(at, hour);
            passers.Tick(at, hour);
        }

        internal static void Hum(AudioSource s, float want)
        {
            want *= KiraathanePeople.Volume;
            s.volume = Mathf.MoveTowards(s.volume, want, Time.deltaTime * .3f);
            if (want > 0 && !s.isPlaying) s.Play();
            else if (s.volume <= 0 && s.isPlaying) s.Stop();
        }

        void Birds(Vector3 at, float hour)
        {
            bool night = hour is < 6.5f or > 19.5f;
            float now = Time.time;
            foreach (var b in birds)
            {
                if (b.T.gameObject.activeSelf == night && b.Fly < 0) b.T.gameObject.SetActive(!night);
                if (night && b.Fly < 0) continue;
                var p = b.T.localPosition;
                if (b.Fly < 0 && (P(at.x, 0, at.z) - p).sqrMagnitude < 2.6f * 2.6f)
                {
                    // Ürkünce birlikte havalanıp öbür yana konarlar.
                    var away = (p - P(at.x, 0, at.z)).normalized;
                    b.From = p;
                    b.To = P(at.x, 0, at.z) + Quaternion.Euler(0, (float)rng.NextDouble() * 70 - 35, 0) * away * (6 + (float)rng.NextDouble() * 3);
                    b.To = P(Mathf.Clamp(b.To.x, -19, 12), 0, Mathf.Clamp(b.To.z, 16.4f, 28));
                    if ((b.To - P(4.55f, 0, 20)).magnitude < 4.2f) b.To = flock + P((float)rng.NextDouble() * 3 - 1.5f, 0, (float)rng.NextDouble() * 3 + 4);
                    b.Fly = -.35f * (float)rng.NextDouble() - .01f;
                    b.Fly = Mathf.Abs(b.Fly);
                }
                if (b.Fly >= 0)
                {
                    b.Fly += Time.deltaTime * .62f;
                    float t = Mathf.Clamp01(b.Fly), k = Mathf.SmoothStep(0, 1, t);
                    var next = Vector3.Lerp(b.From, b.To, k) + Vector3.up * (3.1f * Mathf.Sin(Mathf.PI * t) + .02f);
                    var d = next - p;
                    if (d.sqrMagnitude > .0001f) b.T.localRotation = Quaternion.Slerp(b.T.localRotation, Quaternion.LookRotation(P(d.x, d.y * .5f, d.z)), Time.deltaTime * 10);
                    b.T.localPosition = next;
                    float flap = 62 * Mathf.Sin(now * 34 + b.Phase);
                    b.Wing0.localRotation = Quaternion.Euler(0, 0, -72 + flap);
                    b.Wing1.localRotation = Quaternion.Euler(0, 0, 72 - flap);
                    if (t < 1) continue;
                    b.Fly = -1;
                    b.T.localPosition = b.To;
                    b.Yaw = b.T.localEulerAngles.y;
                    b.T.localRotation = Quaternion.Euler(0, b.Yaw, 0);
                    b.Wing0.localRotation = b.Wing1.localRotation = Quaternion.identity;
                    continue;
                }
                if (now > b.Next)
                {
                    b.Walking = !b.Walking;
                    b.Next = now + 1 + (float)rng.NextDouble() * 2.4f;
                    if (b.Walking) b.Yaw = (p - flock).magnitude > 3.4f && (p - flock).magnitude < 7 ? Mathf.Atan2(flock.x - p.x, flock.z - p.z) * Mathf.Rad2Deg : b.Yaw + rng.Next(-90, 90);
                }
                if (b.Walking)
                {
                    b.T.localRotation = Quaternion.RotateTowards(b.T.localRotation, Quaternion.Euler(0, b.Yaw, 0), Time.deltaTime * 200);
                    b.T.localPosition = p + b.T.localRotation * Vector3.forward * (Time.deltaTime * .30f);
                    b.Head.localPosition = P(0, .15f, .07f + .022f * Mathf.Sin(now * 13 + b.Phase));
                    b.Head.localRotation = Quaternion.identity;
                }
                else b.Head.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(now * 7 + b.Phase)) * (Mathf.Sin(now * .9f + b.Phase) > 0 ? 88 : 6), 0, 0);
            }
        }
    }

    // Bir semtin yayaları: verilen yollarda gider gelir, oyuncunun içinden geçmez.
    internal sealed class Passers
    {
        sealed class Walker { public Folk Folk; public int Route, Step; public bool Back; public float Speed; public Greeting Hello; }
        readonly List<Walker> walkers = new();
        readonly Transform root;
        readonly Vector3[][] routes;
        readonly System.Func<float, int> want;
        readonly System.Random rng;

        internal Passers(Transform root, Vector3[][] routes, System.Func<float, int> want, int seed)
        {
            this.root = root;
            this.routes = routes;
            this.want = want;
            rng = new System.Random(seed);
        }

        // Semtin iki yanındaki uç: yol orada bitmez, komşu semte açılır.
        static bool Open(Vector3 end) => Mathf.Abs(end.x) > 40;

        internal void Free()
        {
            foreach (var w in walkers) w.Folk.Free();
            walkers.Clear();
        }

        /// <summary>at: gözün semt kökündeki yeri.</summary>
        internal void Tick(Vector3 at, float hour)
        {
            var flat = new Vector3(at.x, 0, at.z);
            if (walkers.Count < want(hour) && Time.frameCount % 20 == 0)
            {
                int i = rng.Next(1000), route = rng.Next(routes.Length);
                bool back = rng.Next(2) == 0;
                var path = routes[route];
                var start = back ? path[^1] : path[0];
                if ((start - at).sqrMagnitude > (Open(start) ? 45 * 45 : 64))
                {
                    var f = Folk.Create(root, i % 8, Cosmetics.Set(0, Cosmetics.Slot.Outfit, i % 6), i);
                    if (f != null)
                    {
                        f.Hands = FolkHands.Swing;
                        StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
                        f.Frame.localPosition = start;
                        var w = new Walker { Folk = f, Route = route, Back = back, Step = back ? path.Length - 2 : 1, Speed = 1.05f + i % 5 * .08f, Hello = Greeting.Attach(f, i) };
                        f.Frame.localRotation = Quaternion.LookRotation(path[w.Step] - start);
                        walkers.Add(w);
                    }
                }
            }
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i];
                var path = routes[w.Route];
                var p = w.Folk.Frame.localPosition;
                // Oyuncunun içinden geçilmez: önündeyken durup bakar.
                bool blocked = (flat - p).sqrMagnitude < 1.1f && Vector3.Dot(w.Folk.Frame.localRotation * Vector3.forward, flat - p) > 0 || w.Hello.Busy;
                if (w.Hello.Busy && (flat - p) is { sqrMagnitude: > .01f } to) w.Folk.Frame.localRotation = Quaternion.RotateTowards(w.Folk.Frame.localRotation, Quaternion.LookRotation(new Vector3(to.x, 0, to.z)), Time.deltaTime * 210);
                float speed = blocked ? 0 : w.Speed;
                if (!blocked)
                {
                    var d = path[w.Step] - p;
                    if (d.magnitude < .1f)
                    {
                        w.Step += w.Back ? -1 : 1;
                        if (w.Step < 0 || w.Step >= path.Length)
                        {
                            // Yolun açık ucunda oyuncu bakıyorsa geri döner; kapıya ya da uzağa varan gözden kaybolur.
                            if (!Open(p) || (flat - p).sqrMagnitude > 45 * 45) { w.Folk.Free(); walkers.RemoveAt(i); continue; }
                            w.Back = !w.Back;
                            w.Step = w.Back ? path.Length - 2 : 1;
                        }
                    }
                    else
                    {
                        w.Folk.Frame.localRotation = Quaternion.RotateTowards(w.Folk.Frame.localRotation, Quaternion.LookRotation(d), Time.deltaTime * 130);
                        w.Folk.Frame.localPosition = Vector3.MoveTowards(p, path[w.Step], speed * Time.deltaTime);
                    }
                }
                w.Folk.Look = (at - p).sqrMagnitude < 9 ? HouseMode.Eye.transform.position : null;
                w.Hello.Wave();
                w.Folk.Tick(Time.deltaTime, speed);
            }
        }
    }
}
