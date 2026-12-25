using System.Collections.Generic;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Bilardo salonunun oyun parçaları: masa (delikli bar masası ve deliksiz karambol), toplar, ıstaka, dart
    // tahtası ve oklar. Ölçüler çekirdekteki PoolSpec ve DartBoard'dan gelir: görünen yer hesaplanan yerdir.
    // Masanın yerelinde x uzun kenar, z kısa kenar, çuha y=0; bütün masa Height kadar yukarı konur.
    internal static class SportKit
    {
        internal const float Height = .80f;      // çuhanın yerden yüksekliği
        internal const float Rail = .157f;       // banttan masanın dış kenarına
        const float Back = .052f, Lip = .047f;   // bandın derinliği, küpeştenin çuhadan yüksekliği
        internal const float BoardHeight = 1.73f, Oche = 2.37f;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static Vector3 Out(PoolSpec s) => new((float)s.A + Rail, 0, (float)s.B + Rail);

        // ---------- Örgü yazıcı ----------

        sealed class Pen
        {
            readonly List<Vector3> v = new();
            readonly List<int> t = new();

            // Dört köşe; dış yüzü outward yönüne bakar.
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0;
                t.AddRange(flip ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                t.AddRange(Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0 ? new[] { i, i + 2, i + 1 } : new[] { i, i + 1, i + 2 });
            }

            public Mesh Done(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        // ---------- Malzemeler ----------

        static readonly Dictionary<int, Material> cloths = new();
        static Texture2D weave;

        /// <summary>Çuha: ince dokuma, hafif aşınma. Doku yarım metredir.</summary>
        internal static Material Cloth(int rgb)
        {
            if (cloths.TryGetValue(rgb, out var m) && m) return m;
            if (!weave)
                weave = StreetKit.Tex(512, (x, y) =>
                {
                    float h = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1);
                    float g = .93f + .035f * Mathf.Sin(x * Mathf.PI * .5f) * Mathf.Sin(y * Mathf.PI * .5f) + .05f * (h - .5f);
                    g += .03f * (Mathf.PerlinNoise(x * .02f, y * .02f) - .5f);
                    return new Color(g, g, g);
                });
            m = StreetKit.Lit(weave, .05f);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            return cloths[rgb] = m;
        }

        static readonly Dictionary<int, Material> woods = new();
        /// <summary>Cilalı ahşap: masanın küpeştesi ve ıstakalık.</summary>
        internal static Material Wood(int rgb)
        {
            if (woods.TryGetValue(rgb, out var m) && m) return m;
            m = Tint(Grain, rgb);
            return woods[rgb] = m;
        }
        static Material grain;
        static Material Grain => grain ? grain : grain = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x / 512f * 2 * Mathf.PI, v = y / 512f;
            float wave = Mathf.PerlinNoise(1.4f * Mathf.Cos(u) + 7, 1.4f * Mathf.Sin(u) + v * 26) * .6f + Mathf.PerlinNoise(3 * Mathf.Cos(u) + 40, 3 * Mathf.Sin(u) + v * 90) * .4f;
            float g = .70f + .34f * wave + .03f * Mathf.Repeat(Mathf.Sin(x * 91.7f + y * 311.7f) * 43758.5453f, 1);
            return new Color(g, g * .985f, g * .96f);
        }), .62f);

        static Material Black => Finish(0x0b0b0c, .25f);
        internal static Material Chrome => Finish(0xc9ccd0, .82f, .75f);

        // ---------- Bilardo masası ----------

        /// <summary>Bilardo masası; at yerdedir. Dönen dönüşümün çocukları çuha düzlemindedir (toplar buraya konur).</summary>
        internal static Transform Table(Transform p, PoolSpec s, Vector3 at, float yaw, int cloth, int wood)
        {
            var g = HouseRoom.Group(p, "Bilardo masası", at + Vector3.up * Height, yaw);
            float a = (float)s.A, b = (float)s.B;
            var fabric = Cloth(cloth);
            var timber = Wood(wood);
            Put(g, "Çuha", Prism(Bed(s), .02f, .5f), fabric, P(0, -.02f, 0));
            foreach (var (from, to, side, ja, jb) in Cushions(s)) Put(g, "Bant", Cushion(from, to, side, ja, jb), fabric);
            if (s.Pockets) Pockets(g, s, timber);
            else
            {
                // Köşeleri gönye birleşen dört küpeşte.
                foreach (int k in new[] { -1, 1 })
                {
                    float i = Back, o = Rail;
                    Put(g, "Küpeşte", Prism(Ccw(new(-a - i, k * (b + i)), new(a + i, k * (b + i)), new(a + o, k * (b + o)), new(-a - o, k * (b + o))), .11f, .5f), timber, P(0, Lip - .11f, 0));
                    Put(g, "Küpeşte", Prism(Ccw(new(k * (a + i), -b - i), new(k * (a + i), b + i), new(k * (a + o), b + o), new(k * (a + o), -b - o)), .11f, .5f), timber, P(0, Lip - .11f, 0));
                    foreach (int q in new[] { -1, 1 }) Soft(g, P(k * (a + .10f), -.008f, q * (b + .10f)), P(.13f, .118f, .13f), .02f, Finish(0x3a2a18, .55f));
                }
            }
            // Nişan noktaları: uzun bantta sekizde birler, kısada dörtte birler.
            var pearl = Finish(0xe9e4d4, .8f);
            for (int i = 1; i < 8; i++)
                foreach (int k in new[] { -1, 1 })
                    if (i != 4 || !s.Pockets) Put(g, "Nişan", Dot, pearl, P(-a + i * a / 4, Lip, k * (b + .104f)));
            for (int i = 1; i < 4; i++)
                foreach (int k in new[] { -1, 1 }) Put(g, "Nişan", Dot, pearl, P(k * (a + .104f), Lip, -b + i * b / 2));
            // Çuhadaki işaretler: açılış çizgisi ve top noktaları.
            var chalk = Tint(Cloth(0xffffff), 0xd8dde6);
            if (s.Pockets) Block(g, P(-a / 2, .0006f, 0), P(.0022f, .001f, 2 * b), chalk, 0xffffff);
            foreach (float x in s.Pockets ? new[] { -a / 2, a / 2 } : new[] { -a / 2, 0, a / 2 }) Disc(g, P(x, .0008f, 0), .011f, .001f, 0xd8dde6);
            if (!s.Pockets) Disc(g, P(-a / 2, .0008f, .182f), .011f, .001f, 0xd8dde6);

            // Gövde: içerlek kasa, alt çıta, dört ağır bacak.
            Block(g, P(0, -.16f, 0), P(2 * a + .20f, .20f, 2 * b + .20f), timber, wood);
            Soft(g, P(0, -.262f, 0), P(2 * a + .235f, .03f, 2 * b + .235f), .012f, Finish(0x1a1512, .5f));
            foreach (int i in new[] { -1, 1 })
                foreach (int k in new[] { -1, 1 })
                {
                    float x = i * (a - .13f), z = k * (b - .07f);
                    Put(g, "Bacak", Leg, timber, P(x, -Height, z));
                    Disc(g, P(x, -Height + .012f, z), .13f, .024f, 0x18181a);
                    Soft(g, P(x, -.31f, z), P(.20f, .07f, .20f), .012f, timber);
                }
            if (s.Pockets)
            {
                // Bar masasının jetonluğu ve top iadesi: kısa kenarda.
                float x = -a - .102f;
                Soft(g, P(x, -.165f, .20f), P(.02f, .13f, .26f), .008f, Finish(0x8f9296, .55f, .5f));
                for (int i = 0; i < 3; i++) Block(g, P(x - .012f, -.15f, .13f + i * .07f), P(.004f, .032f, .005f), Black, 0);
                Block(g, P(x - .004f, -.18f, -.18f), P(.02f, .10f, .34f), Black, 0);
                Soft(g, P(x - .012f, -.235f, -.18f), P(.03f, .016f, .37f), .005f, Chrome);
            }
            StreetKit.Blocker(g, P(0, -.38f, 0), P(2 * a + 2 * Rail, .86f, 2 * b + 2 * Rail));
            return g;
        }

        static Mesh dot, leg;
        static Mesh Dot => dot ? dot : dot = Lathe(new Vector2(6.5f, 0), new Vector2(6, .9f), new Vector2(0, 1));
        static Mesh Leg => leg ? leg : leg = Lathe(new Vector2(52, 0), new Vector2(52, 60), new Vector2(62, 74), new Vector2(62, 92), new Vector2(50, 106), new Vector2(66, 230),
            new Vector2(80, 330), new Vector2(82, 380), new Vector2(66, 440), new Vector2(60, 452), new Vector2(74, 466), new Vector2(74, 490), new Vector2(84, 505), new Vector2(84, 540));

        static List<Vector2> Ccw(params Vector2[] p)
        {
            float area = 0;
            for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; area += p[i].x * q.y - q.x * p[i].y; }
            var list = new List<Vector2>(p);
            if (area < 0) list.Reverse();
            return list;
        }

        // Çuhanın deliklerde oyulmuş dış çizgisi, saat yönünün tersine.
        static List<Vector2> Bed(PoolSpec s)
        {
            float x = (float)s.A + .05f, z = (float)s.B + .05f;
            if (!s.Pockets) return Ccw(new(-x, -z), new(x, -z), new(x, z), new(-x, z));
            var list = new List<Vector2>();
            void Cut(Vector2 c, float r, Vector2 enter, Vector2 leave)
            {
                float Angle(Vector2 q) => Mathf.Atan2(q.y - c.y, q.x - c.x) * Mathf.Rad2Deg;
                float a0 = Angle(enter), mid = Mathf.Atan2(-c.y, -c.x) * Mathf.Rad2Deg, a1 = Angle(leave);
                float d0 = Mathf.DeltaAngle(a0, mid), d1 = Mathf.DeltaAngle(mid, a1);
                for (int i = 0; i <= 16; i++)
                {
                    float t = i / 8f, a = (t < 1 ? a0 + d0 * t : a0 + d0 + d1 * (t - 1)) * Mathf.Deg2Rad;
                    list.Add(c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                }
            }
            // Sıra: sol alt köşeden başlayıp alt, sağ, üst, sol kenar.
            (int x, int z)[] order = { (-1, -1), (0, -1), (1, -1), (1, 1), (0, 1), (-1, 1) };
            foreach (var (i, k) in order)
            {
                float r = (float)(i == 0 ? PoolSpec.SideHole : PoolSpec.CornerHole);
                var c = i == 0 ? new Vector2(0, k * ((float)s.B + (float)PoolSpec.SideBack)) : new Vector2(i * ((float)s.A + (float)PoolSpec.CornerBack), k * ((float)s.B + (float)PoolSpec.CornerBack));
                if (i == 0)
                {
                    float dx = Mathf.Sqrt(r * r - (c.y - k * z) * (c.y - k * z));
                    Cut(c, r, new(k * dx, k * z), new(-k * dx, k * z)); // altta soldan sağa, üstte sağdan sola
                    continue;
                }
                float ax = Mathf.Sqrt(r * r - (k * z - c.y) * (k * z - c.y)), az = Mathf.Sqrt(r * r - (i * x - c.x) * (i * x - c.x));
                Vector2 onRow = new(c.x - i * ax, k * z), onColumn = new(i * x, c.y - k * az);
                bool columnFirst = i == k; // (-1,-1) ve (1,1): gelinen kenar dikeydir
                Cut(c, r, columnFirst ? onColumn : onRow, columnFirst ? onRow : onColumn);
            }
            return list;
        }

        // Bantlar: burun çizgisinin iki ucu, dışa bakan yön, uçların derinlikle uzaması.
        static IEnumerable<(Vector2 from, Vector2 to, Vector2 side, float ja, float jb)> Cushions(PoolSpec s)
        {
            float a = (float)s.A, b = (float)s.B;
            if (!s.Pockets)
            {
                foreach (int k in new[] { -1, 1 })
                {
                    yield return (new(-a, k * b), new(a, k * b), new(0, k), 1, 1);
                    yield return (new(k * a, -b), new(k * a, b), new(k, 0), 1, 1);
                }
                yield break;
            }
            const float corner = .788f / .616f, middle = .242f / .970f;
            float c = (float)PoolSpec.Corner, m = (float)PoolSpec.Side;
            foreach (int k in new[] { -1, 1 })
            {
                yield return (new(-a + c, k * b), new(-m, k * b), new(0, k), corner, middle);
                yield return (new(m, k * b), new(a - c, k * b), new(0, k), middle, corner);
                yield return (new(k * a, -b + c), new(k * a, b - c), new(k, 0), corner, corner);
            }
        }

        // Bandın kesiti (derinlik, yükseklik): burun topun ortasının biraz üstünde.
        static readonly Vector2[] Nose = { new(.030f, 0), new(.006f, .023f), new(.0008f, .029f), new(0, .033f), new(.0008f, .037f), new(.006f, .041f), new(.052f, .0475f) };

        static Mesh Cushion(Vector2 from, Vector2 to, Vector2 side, float ja, float jb)
        {
            var along = (to - from).normalized;
            var pen = new Pen();
            Vector3 At(Vector2 end, float stretch, Vector2 q)
            {
                var f = end + side * q.x + along * (stretch * q.x);
                return new(f.x, q.y, f.y);
            }
            var inward = new Vector3(-side.x, 0, -side.y);
            for (int i = 0; i + 1 < Nose.Length; i++)
            {
                var n = new Vector2(-(Nose[i + 1].y - Nose[i].y), Nose[i + 1].x - Nose[i].x); // kesitin dışa dönük dikmesi
                var facing = inward * -n.x + Vector3.up * n.y;
                pen.Quad(At(from, -ja, Nose[i]), At(to, jb, Nose[i]), At(to, jb, Nose[i + 1]), At(from, -ja, Nose[i + 1]), facing);
            }
            foreach (var (end, stretch, sign) in new[] { (from, -ja, -1f), (to, jb, 1f) })
                for (int i = 1; i + 1 < Nose.Length; i++)
                    pen.Tri(At(end, stretch, Nose[0]), At(end, stretch, Nose[i]), At(end, stretch, Nose[i + 1]), new Vector3(along.x, 0, along.y) * sign);
            return pen.Done("Bant");
        }

        static void Pockets(Transform g, PoolSpec s, Material timber)
        {
            float a = (float)s.A, b = (float)s.B, h = .11f;
            var cap = Finish(0x17181a, .58f, .1f);
            foreach (int k in new[] { -1, 1 })
            {
                foreach (int i in new[] { -1, 1 })
                {
                    float x0 = .073f, x1 = a - .043f;
                    Put(g, "Küpeşte", Prism(Ccw(new(i * x0, k * (b + Back)), new(i * x1, k * (b + Back)), new(i * x1, k * (b + Rail)), new(i * x0, k * (b + Rail))), h, .5f), timber, P(0, Lip - h, 0));
                    // Köşe dökümü: deliğin çevresini dıştan sarar.
                    float r = (float)PoolSpec.CornerHole + .001f, q = (float)PoolSpec.CornerBack;
                    var shape = new List<Vector2> { new(-.045f, Back) };
                    float reach = Mathf.Sqrt(r * r - (Back - q) * (Back - q));
                    float t0 = Mathf.Atan2(Back - q, -reach) * Mathf.Rad2Deg, t1 = Mathf.Atan2(-reach, Back - q) * Mathf.Rad2Deg;
                    for (int n = 0; n <= 20; n++)
                    {
                        float t = Mathf.Lerp(t0, t1, n / 20f) * Mathf.Deg2Rad;
                        shape.Add(new(q + r * Mathf.Cos(t), q + r * Mathf.Sin(t)));
                    }
                    shape.Add(new(Back, -.045f));
                    shape.Add(new(Rail, -.045f));
                    const float round = .045f;
                    for (int n = 0; n <= 8; n++)
                    {
                        float t = n / 8f * Mathf.PI / 2;
                        shape.Add(new(Rail - round + round * Mathf.Cos(t), Rail - round + round * Mathf.Sin(t)));
                    }
                    shape.Add(new(-.045f, Rail));
                    for (int n = 0; n < shape.Count; n++) shape[n] = new(i * (a + shape[n].x), k * (b + shape[n].y));
                    Put(g, "Köşe", Prism(Ccw(shape.ToArray()), h + .004f, .5f), cap, P(0, Lip - h, 0));
                }
                Put(g, "Küpeşte", Prism(Ccw(new(k * (a + Back), -b + .043f), new(k * (a + Rail), -b + .043f), new(k * (a + Rail), b - .043f), new(k * (a + Back), b - .043f)), h, .5f), timber, P(0, Lip - h, 0));
                // Orta deliğin dökümü.
                {
                    float r = (float)PoolSpec.SideHole + .001f, q = (float)PoolSpec.SideBack, dx = Mathf.Sqrt(r * r - (q - Back) * (q - Back));
                    var shape = new List<Vector2> { new(-.075f, Back) };
                    float t0 = Mathf.Atan2(Back - q, -dx) * Mathf.Rad2Deg, t1 = Mathf.Atan2(Back - q, dx) * Mathf.Rad2Deg;
                    if (t0 < 0) t0 += 360;
                    for (int n = 0; n <= 20; n++)
                    {
                        float t = Mathf.Lerp(t0, t1, n / 20f) * Mathf.Deg2Rad;
                        shape.Add(new(r * Mathf.Cos(t), q + r * Mathf.Sin(t)));
                    }
                    shape.Add(new(.075f, Back));
                    shape.Add(new(.075f, Rail));
                    shape.Add(new(-.075f, Rail));
                    for (int n = 0; n < shape.Count; n++) shape[n] = new(shape[n].x, k * (b + shape[n].y));
                    Put(g, "Orta ağız", Prism(Ccw(shape.ToArray()), h + .004f, .5f), cap, P(0, Lip - h, 0));
                }
            }
            foreach (var (x, y, r) in s.Holes)
            {
                float mm = (float)r * 1000 + 1;
                // İçe bakan kısa boru ve karanlık dip.
                Put(g, "Delik", Lathe(new Vector2(mm, 2), new Vector2(mm * .97f, -30), new Vector2(mm * .9f, -57), new Vector2(0, -58)), Black, P((float)x, 0, (float)y));
            }
        }

        // ---------- Toplar ----------

        static readonly Dictionary<string, Material> skins = new();
        internal static Material BallSkin(bool carom, int n)
        {
            string key = (carom ? "karambol_" : "top_") + n;
            if (skins.TryGetValue(key, out var m) && m) return m;
            m = StreetKit.Lit(Resources.Load<Texture2D>("Spor/" + key), .93f);
            return skins[key] = m;
        }

        static Mesh sphere;
        // Hazır küreden sık dilimli, dokusu enlem-boylam açılımı olan top.
        static Mesh Sphere
        {
            get
            {
                if (sphere) return sphere;
                const int U = 40, V = 24;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int j = 0; j <= V; j++)
                    for (int i = 0; i <= U; i++)
                    {
                        float a = i * 2 * Mathf.PI / U, b = Mathf.PI * (j / (float)V - .5f);
                        v.Add(new(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a)));
                        uv.Add(new(1 - i / (float)U, j / (float)V));
                        if (i == U || j == V) continue;
                        int k = j * (U + 1) + i, up = k + U + 1;
                        t.AddRange(new[] { k, up, k + 1, k + 1, up, up + 1 });
                    }
                sphere = new Mesh { name = "Top" };
                sphere.SetVertices(v);
                sphere.SetNormals(v);
                sphere.SetUVs(0, uv);
                sphere.SetTriangles(t, 0);
                sphere.RecalculateBounds();
                return sphere;
            }
        }

        internal static Transform Ball(Transform p, PoolSpec s, int n)
        {
            var t = Put(p, "Top " + n, Sphere, BallSkin(!s.Pockets, n));
            t.localScale = Vector3.one * (float)s.R;
            return t;
        }

        /// <summary>Topları üçgen içinde dizili duran süs masası için.</summary>
        internal static void Racked(Transform table, PoolSpec s)
        {
            if (!s.Pockets)
            {
                Set(Ball(table, s, 0), -(float)s.A / 2, .182f, s);
                Set(Ball(table, s, 1), -(float)s.A / 2, 0, s);
                Set(Ball(table, s, 2), (float)s.A / 2, 0, s);
                return;
            }
            int[] order = { 1, 9, 2, 10, 8, 3, 11, 4, 12, 13, 5, 14, 6, 15, 7 };
            int k = 0;
            for (int row = 0; row < 5; row++)
                for (int i = 0; i <= row; i++) Set(Ball(table, s, order[k++]), (float)(s.A / 2 + row * s.R * 1.7321), (float)((i - row / 2.0) * s.R * 2.004), s);
            Set(Ball(table, s, 0), -(float)s.A / 2, .06f, s);
        }

        static void Set(Transform ball, float x, float z, PoolSpec s)
        {
            ball.localPosition = P(x, (float)s.R, z);
            ball.localRotation = Quaternion.Euler(37 * x * 40 % 360, 61 * z * 90 % 360, x * z * 900 % 360);
        }

        // ---------- Istaka ----------

        internal const float CueLength = 1.45f;
        static Mesh shaft, ferrule, tip, butt, rings, wrap;

        /// <summary>Istaka: ucu kökte, gövdesi -Z yönünde uzanır.</summary>
        internal static Transform Cue(Transform p, int butted = 0x3a1210)
        {
            var g = Root(p, "Istaka");
            var body = Root(g, "Gövde");
            body.localRotation = Quaternion.Euler(-90, 0, 0); // tornanın yukarısı (+Y) geriye bakar
            if (!shaft)
            {
                // Ölçüler uçtan geriye, milimetre.
                tip = Lathe(new Vector2(0, 0), new Vector2(3.6f, .8f), new Vector2(6, 3), new Vector2(6.4f, 8));
                ferrule = Lathe(new Vector2(6.45f, 8), new Vector2(6.6f, 34));
                shaft = Lathe(new Vector2(6.6f, 34), new Vector2(7.4f, 330), new Vector2(10.4f, 735));
                rings = Lathe(new Vector2(10.6f, 735), new Vector2(11, 739), new Vector2(11, 751), new Vector2(10.8f, 755));
                butt = Lathe(new Vector2(10.8f, 755), new Vector2(12.4f, 960), new Vector2(14.4f, 1360), new Vector2(14.6f, 1428));
                wrap = Lathe(new Vector2(12.5f, 985), new Vector2(13.2f, 990), new Vector2(14, 1270), new Vector2(13.6f, 1275));
            }
            Put(body, "Uç", tip, Finish(0x2f62a8, .05f));
            Put(body, "Yüksük", ferrule, Finish(0xf0ecdf, .6f));
            Put(body, "Şaft", shaft, Finish(0xd7b073, .62f));
            Put(body, "Bilezik", rings, Finish(0xd9c17a, .75f, .5f));
            Put(body, "Kabza", butt, Finish(butted, .74f));
            Put(body, "Sargı", wrap, Finish(0x1d1f24, .12f));
            Put(body, "Takoz", Lathe(new Vector2(14.7f, 1428), new Vector2(14.2f, 1444), new Vector2(9, 1450), new Vector2(0, 1450)), Finish(0x141414, .2f));
            return g;
        }

        /// <summary>Duvardaki ıstakalık; +Z odaya bakar.</summary>
        internal static void CueRack(Transform p, Vector3 at, float yaw, int count, System.Random r)
        {
            var g = HouseRoom.Group(p, "Istakalık", at, yaw);
            float w = count * .085f + .14f;
            var wood = Wood(0x6a3d20);
            Soft(g, P(0, 1.62f, .02f), P(w, .12f, .04f), .008f, wood);
            Soft(g, P(0, 1.62f, .055f), P(w, .035f, .05f), .008f, wood);
            Soft(g, P(0, .34f, .02f), P(w, .14f, .04f), .008f, wood);
            Soft(g, P(0, .31f, .06f), P(w, .035f, .09f), .008f, wood);
            foreach (int k in new[] { -1, 1 }) Soft(g, P(k * (w / 2 - .02f), .98f, .018f), P(.04f, 1.3f, .034f), .006f, wood);
            int[] tones = { 0x3a1210, 0x14233e, 0x1b1b1d, 0x4a2c12, 0x16382a };
            for (int i = 0; i < count; i++)
            {
                if (i == count - 2) continue; // biri oyunda
                var c = Cue(g, tones[r.Next(tones.Length)]);
                float x = -w / 2 + .11f + i * .085f;
                c.localPosition = P(x, .335f + CueLength, .062f);
                c.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back);
            }
        }

        // ---------- Dart ----------

        static Mesh wires, needle, barrel, stem, collar, tail;
        static readonly Dictionary<int, Mesh> flights = new();

        /// <summary>Dart tahtası; +Z atana bakar, göbek kökte. dolap: açık kapaklı ahşap dolap ve skor tahtaları.</summary>
        internal static Transform Board(Transform p, Vector3 at, float yaw, bool cabinet = true)
        {
            var g = HouseRoom.Group(p, "Dart tahtası", at, yaw);
            const float edge = (float)DartBoard.Edge / 1000, thick = .038f;
            // Halka kasa ve kılıf: kalın siyah kenar.
            var rim = Root(g, "Kasa");
            rim.localRotation = Quaternion.Euler(90, 0, 0); // +Y odaya
            Put(rim, "Kenar", Lathe(new Vector2(225, -38), new Vector2(228, -36), new Vector2(228, 1), new Vector2(225.4f, 2.4f), new Vector2(223.5f, 0)), Finish(0x101011, .3f));
            var face = new Mesh { name = "Tahta" };
            const int n = 72;
            var v = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var t = new int[n * 3];
            uv[n] = new(.5f, .5f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * Mathf.PI / n;
                v[i] = new(Mathf.Cos(a) * edge, Mathf.Sin(a) * edge, 0);
                // Odaya bakan yüzde sağ, tahtanın yerelinde -X'tir.
                uv[i] = new(.5f - Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f);
                t[i * 3] = n;
                t[i * 3 + 1] = i;
                t[i * 3 + 2] = (i + 1) % n;
            }
            face.vertices = v;
            face.uv = uv;
            face.triangles = t;
            face.RecalculateNormals();
            if (face.normals[0].z < 0)
            {
                System.Array.Reverse(t);
                face.triangles = t;
                face.RecalculateNormals();
            }
            face.RecalculateBounds();
            Put(g, "Yüz", face, BoardFace);
            Put(g, "Teller", Wires, Finish(0xb9bcc0, .7f, .6f));
            if (!cabinet) return g;
            var wood = Wood(0x4a2a17);
            float s = .29f;
            Soft(g, P(0, 0, -thick - .012f), P(2 * s, 2 * s, .024f), .006f, Finish(0x15110e, .2f));
            foreach (int k in new[] { -1, 1 })
            {
                // Yan ve üst tahtalar duvardaki mantara kadar iner; sırt duvarın önünde kalır, birbirine karışmaz.
                Soft(g, P(k * s, 0, -.022f), P(.024f, 2 * s + .024f, .10f), .005f, wood);
                Soft(g, P(0, k * s, -.022f), P(2 * s, .024f, .10f), .005f, wood);
                // Açık kapak: içinde kara tahta.
                var door = HouseRoom.Group(g, "Kapak", P(k * (s + .012f), 0, .028f), k * 28);
                Soft(door, P(k * s / 2, 0, 0), P(s, 2 * s + .024f, .022f), .005f, wood);
                Block(door, P(k * s / 2, 0, .0125f), P(s - .05f, 2 * s - .04f, .003f), Finish(0x1a211d, .12f), 0x1a211d);
                for (int i = 0; i < 6; i++)
                    foreach (int c in new[] { -1, 1 })
                        Block(door, P(k * s / 2 + c * .055f, .19f - i * .07f, .0146f), P(.05f - i * c * .004f, .007f, .001f), Finish(0xcfd3cc, .05f), 0xcfd3cc)
                            .localRotation = Quaternion.Euler(0, 0, (i * 37 % 9) - 4);
            }
            return g;
        }

        static Material boardFace;
        static Material BoardFace => boardFace ? boardFace : boardFace = StreetKit.Lit(BoardPicture, .06f);
        internal static Texture2D BoardPicture => Resources.Load<Texture2D>("Spor/tahta");

        static Mesh Wires
        {
            get
            {
                if (wires) return wires;
                var parts = new List<CombineInstance>();
                void Add(IReadOnlyList<Vector3> path, float r, bool loop) => parts.Add(new CombineInstance { mesh = Tube(path, r, 5, loop), transform = Matrix4x4.identity });
                foreach (double q in new[] { DartBoard.InnerBull, DartBoard.OuterBull, DartBoard.TrebleIn, DartBoard.TrebleOut, DartBoard.DoubleIn, DartBoard.DoubleOut })
                {
                    var ring = new List<Vector3>();
                    int n = q < 20 ? 28 : 72;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * 2 * Mathf.PI / n, r = (float)q / 1000;
                        ring.Add(new(Mathf.Sin(a) * r, Mathf.Cos(a) * r, .0014f));
                    }
                    Add(ring, .0008f, true);
                }
                for (int i = 0; i < 20; i++)
                {
                    float a = (i * 18 + 9) * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    Add(new[] { d * .017f + Vector3.forward * .0012f, d * .170f + Vector3.forward * .0012f }, .0007f, false);
                }
                wires = new Mesh { name = "Teller" };
                wires.CombineMeshes(parts.ToArray(), true, true);
                wires.RecalculateBounds();
                return wires;
            }
        }

        /// <summary>Ok: sivri ucu kökte, gövdesi +Z yönünde (atana doğru) uzanır.</summary>
        internal static Transform Dart(Transform p, int color)
        {
            var g = Root(p, "Ok");
            var body = Root(g, "Gövde");
            body.localRotation = Quaternion.Euler(90, 0, 0);
            if (!needle)
            {
                needle = Lathe(new Vector2(0, 0), new Vector2(.7f, 3), new Vector2(1.15f, 9), new Vector2(1.15f, 34));
                var grip = new List<Vector2> { new(1.2f, 33), new(2.4f, 36), new(3.1f, 41) };
                for (int i = 0; i < 12; i++)
                {
                    grip.Add(new(3.35f, 42 + i * 3.2f));
                    grip.Add(new(3.35f, 43.9f + i * 3.2f));
                    grip.Add(new(2.85f, 44.3f + i * 3.2f));
                    grip.Add(new(2.85f, 44.9f + i * 3.2f));
                }
                grip.Add(new(3.1f, 82));
                grip.Add(new(2.3f, 85));
                barrel = Lathe(grip.ToArray());
                stem = Lathe(new Vector2(2.2f, 85), new Vector2(1.9f, 100), new Vector2(1.5f, 124), new Vector2(0, 126));
                collar = Lathe(new Vector2(2.3f, 84.6f), new Vector2(2.5f, 85.4f), new Vector2(2.5f, 87.6f), new Vector2(2.2f, 88.4f));
            }
            Put(body, "İğne", needle, Finish(0xd5d8dc, .85f, .8f));
            Put(body, "Kavrama", barrel, Finish(0x8b8f96, .72f, .7f));
            Put(body, "Bilezik", collar, Finish(0xd9b45a, .75f, .6f));
            Put(body, "Sap", stem, Finish(0x202226, .5f));
            // Kanatlar kendi renginde parlar: tahtanın önünde ters ışıkta bile seçilir.
            Put(body, "Kanat", Flight(0), Paint(color, true));
            Put(body, "Kanat", Flight(1), Paint(StreetKit.Darker(color, .68f), true));
            Put(body, "Kuyruk", tail ? tail : tail = Lathe(new Vector2(0, 144.5f), new Vector2(3.4f, 144), new Vector2(3.8f, 141), new Vector2(2, 138)), Paint(0xf4efe2, true));
            return g;
        }

        // İki çift çapraz kanat; ikinci çift koyu.
        static Mesh Flight(int pair)
        {
            if (flights.TryGetValue(pair, out var m) && m) return m;
            var pen = new Pen();
            for (int i = 0; i < 2; i++)
            {
                float a = (45 + pair * 90 + i * 180) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var n = Vector3.Cross(d, Vector3.up);
                Vector3 Q(float r, float y) => d * r * .001f + Vector3.up * y * .001f;
                Vector3[] q = { Q(1.4f, 100), Q(15, 113), Q(17.5f, 121), Q(17.5f, 137), Q(13, 142), Q(1.4f, 142) };
                foreach (int s in new[] { 1, -1 })
                {
                    var o = n * s * .0005f;
                    for (int k = 1; k + 1 < q.Length; k++) pen.Tri(q[0] + o, q[k] + o, q[k + 1] + o, n * s);
                }
            }
            return flights[pair] = pen.Done("Kanat");
        }

        // ---------- Sesler ----------

        internal enum Tone { Cue, Clack, Rail, Pocket, Thud, Wire, Pull, Tick, Cheer, Miss }
        static readonly Dictionary<Tone, AudioClip> clips = new();

        internal static AudioClip Clip(Tone tone)
        {
            if (clips.TryGetValue(tone, out var clip) && clip) return clip;
            const int rate = 44100;
            float length = tone switch { Tone.Cue => .16f, Tone.Clack => .11f, Tone.Rail => .22f, Tone.Pocket => .62f, Tone.Thud => .20f, Tone.Wire => .34f, Tone.Pull => .10f, Tone.Tick => .03f, Tone.Cheer => 1.9f, _ => .9f };
            var data = new float[(int)(rate * length)];
            var r = new System.Random(180 + (int)tone);
            float low = 0, low2 = 0;
            float Noise() => (float)r.NextDouble() * 2 - 1;
            float Sin(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, x = 0;
                switch (tone)
                {
                    case Tone.Cue: // deri uç topa değer: kısa, tok
                        low = Mathf.Lerp(low, Noise(), .22f);
                        x = .75f * Sin(1150, t) * Mathf.Exp(-t * 190) + .55f * Sin(310, t) * Mathf.Exp(-t * 70) + .8f * low * Mathf.Exp(-t * 120);
                        break;
                    case Tone.Clack: // fenol reçine toplar: parlak ve çok kısa
                        x = .55f * Sin(2750, t) * Mathf.Exp(-t * 170) + .38f * Sin(4630, t) * Mathf.Exp(-t * 260) + .30f * Sin(1480, t) * Mathf.Exp(-t * 130) + .35f * Noise() * Mathf.Exp(-t * 900);
                        break;
                    case Tone.Rail: // lastik bant: boğuk
                        low = Mathf.Lerp(low, Noise(), .06f);
                        x = .8f * Sin(118 - 60 * t, t) * Mathf.Exp(-t * 30) + 1.6f * low * Mathf.Exp(-t * 45);
                        break;
                    case Tone.Pocket: // deliğe düşer, olukta yuvarlanır
                        low = Mathf.Lerp(low, Noise(), .09f);
                        x = .8f * Sin(170, t) * Mathf.Exp(-t * 28) + .5f * Sin(720, t) * Mathf.Exp(-t * 60) + 1.1f * low * (Mathf.Exp(-t * 30) + .55f * Mathf.Exp(-Mathf.Pow((t - .3f) * 7, 2)));
                        if (t > .11f) x += .3f * Sin(560, t - .11f) * Mathf.Exp(-(t - .11f) * 55);
                        break;
                    case Tone.Thud: // ok sisala saplanır
                        low = Mathf.Lerp(low, Noise(), .12f);
                        x = .85f * Sin(205 - 260 * t, t) * Mathf.Exp(-t * 48) + 1.3f * low * Mathf.Exp(-t * 80) + .25f * Noise() * Mathf.Exp(-t * 420);
                        break;
                    case Tone.Wire: // tele çarpıp düşer
                        x = .4f * Sin(3150, t) * Mathf.Exp(-t * 26) + .25f * Sin(5120, t) * Mathf.Exp(-t * 34) + .3f * Noise() * Mathf.Exp(-t * 300);
                        break;
                    case Tone.Pull:
                        low = Mathf.Lerp(low, Noise(), .3f);
                        x = .6f * low * Mathf.Sin(Mathf.PI * t / length) * Mathf.Exp(-t * 14);
                        break;
                    case Tone.Tick:
                        x = .6f * Sin(1900, t) * Mathf.Exp(-t * 260);
                        break;
                    case Tone.Cheer: // salondan birkaç alkış ve "ooo"
                        low = Mathf.Lerp(low, Noise(), .5f);
                        low2 = Mathf.Lerp(low2, low, .35f);
                        float claps = 0;
                        for (int k = 0; k < 5; k++)
                        {
                            float at = Mathf.Repeat(t * (4.3f + k * .37f) + k * .21f, 1);
                            claps += Mathf.Exp(-at * 26) * .5f;
                        }
                        float swell = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / length));
                        x = (1.1f * (low - low2) * claps + .10f * (Sin(196, t) + Sin(247, t) + .6f * Sin(392, t)) * Mathf.Exp(-t * 1.6f)) * swell;
                        break;
                    default: // "ahh": inen boğuk iki ses
                        float fall = 220 - 55 * t;
                        low = Mathf.Lerp(low, Noise(), .1f);
                        x = (.24f * Sin(fall, t) + .16f * Sin(fall * 1.26f, t) + .10f * Sin(fall * 2.02f, t) + .35f * low) * Mathf.Sin(Mathf.PI * t / length);
                        break;
                }
                data[i] = Mathf.Clamp(x, -1, 1) * Mathf.Clamp01(Mathf.Min(i, data.Length - 1 - i) / 40f);
            }
            clip = AudioClip.Create("Salon " + tone, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clips[tone] = clip;
        }
    }
}
