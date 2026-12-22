using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Kumar salonlarının parçaları: yumuşak köşeli kutu, kumaş şerit, yivli sütun, döşemeli sandalye,
    // altın korkuluk, kristal avize, kapitone pano.
    internal static partial class PlaceKit
    {
        // ---------- Malzemeler ----------

        static Material carpet, creamTile, damask;

        /// <summary>Düz kırmızı duvardan duvara halı: ince dokuma ve ton üstüne ton desen.</summary>
        internal static Material Carpet => carpet ? carpet : carpet = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            float u = x / 64f, v = y / 64f, fu = Mathf.Repeat(u, 1) - .5f, fv = Mathf.Repeat(v + (Mathf.FloorToInt(u) % 2) * .5f, 1) - .5f;
            float r = Mathf.Sqrt(fu * fu + fv * fv), a = Mathf.Atan2(fv, fu);
            float leaf = r - (.20f + .10f * Mathf.Cos(4 * a));
            var c = new Color(.68f, .030f, .055f) * (leaf < 0 && leaf > -.05f ? 1.16f : leaf < 0 ? .93f : 1);
            return c * (.86f + .10f * Hash(x, y) + .08f * Mathf.PerlinNoise(x * .03f, y * .03f));
        }), .04f);

        /// <summary>Parlak krem metro karosu, tuğla örgü: bir dokuda 4 × 8 karo.</summary>
        internal static Material CreamTile => creamTile ? creamTile : creamTile = StreetKit.Lit(StreetKit.Tex(512, (x, y) =>
        {
            int row = y / 64, u = (x + row % 2 * 64) % 512, col = u / 128;
            float ex = Mathf.Min(u % 128, 127 - u % 128), ey = Mathf.Min(y % 64, 63 - y % 64), edge = Mathf.Min(ex, ey);
            var c = Color.Lerp(new Color(.80f, .73f, .60f), new Color(.88f, .82f, .70f), Hash(col, row + 5));
            if (edge < 2) return new Color(.52f, .47f, .39f);
            if (edge < 6) c *= y % 64 > 32 ? 1.07f : .90f; // pahlı kenar
            return c * (.985f + .02f * Hash(x, y));
        }), .78f);

        static Texture2D stuccoTex;
        static readonly Dictionary<int, Material> stuccos = new();
        /// <summary>Temiz, saten boyalı duvar ve tavan.</summary>
        internal static Material Stucco(int rgb)
        {
            if (stuccos.TryGetValue(rgb, out var m) && m) return m;
            stuccoTex = stuccoTex ? stuccoTex : StreetKit.Tex(256, (x, y) =>
            {
                float g = .965f + .02f * Mathf.PerlinNoise(x * .11f, y * .11f) + .015f * Hash(x, y);
                return new Color(g, g, g);
            });
            m = StreetKit.Lit(stuccoTex, .22f);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            return stuccos[rgb] = m;
        }

        /// <summary>Kırmızı duvar kumaşı: dikey çizgili damask.</summary>
        internal static Material Damask => damask ? damask : damask = StreetKit.Lit(StreetKit.Tex(256, (x, y) =>
        {
            float u = Mathf.Repeat(x / 64f, 1) - .5f, v = Mathf.Repeat(y / 128f + (x / 64 % 2) * .5f, 1) - .5f;
            float r = Mathf.Sqrt(u * u * 2.6f + v * v), a = Mathf.Atan2(v, u);
            float d = r - (.30f + .11f * Mathf.Cos(5 * a + 1.57f));
            var c = d < 0 && d > -.05f ? new Color(.74f, .15f, .10f) : d < 0 ? new Color(.60f, .045f, .06f) : new Color(.50f, .03f, .048f);
            return c * (.92f + .09f * Hash(x / 2, y));
        }), .2f);

        // ---------- Örgüler ----------

        static readonly Dictionary<(int, int, int, int), Mesh> rounded = new();

        /// <summary>Köşeleri ve kenarları r yarıçapla yuvarlatılmış kutu.</summary>
        internal static Mesh Rounded(Vector3 size, float r, int seg = 2)
        {
            var key = (Mathf.RoundToInt(size.x * 2000), Mathf.RoundToInt(size.y * 2000), Mathf.RoundToInt(size.z * 2000), Mathf.RoundToInt(r * 4000) * 8 + seg);
            if (rounded.TryGetValue(key, out var m) && m) return m;
            var half = size / 2;
            r = Mathf.Min(r, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .999f);
            var inner = half - Vector3.one * r;
            float[] Steps(float h)
            {
                var s = new List<float>();
                for (int i = 0; i <= seg; i++) s.Add(-h + r * (1 - Mathf.Cos(i * Mathf.PI / 2 / seg)));
                for (int i = seg; i >= 0; i--) s.Add(-s[i]);
                return s.ToArray();
            }
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int a = (axis + 1) % 3, b = (axis + 2) % 3;
                    var us = Steps(half[a]);
                    var vs = Steps(half[b]);
                    int start = v.Count;
                    foreach (float q in vs)
                        foreach (float p in us)
                        {
                            var c = Vector3.zero;
                            c[axis] = sign * half[axis];
                            c[a] = p;
                            c[b] = q;
                            var i = new Vector3(Mathf.Clamp(c.x, -inner.x, inner.x), Mathf.Clamp(c.y, -inner.y, inner.y), Mathf.Clamp(c.z, -inner.z, inner.z));
                            var d = (c - i).normalized;
                            v.Add(i + d * r);
                            n.Add(d);
                            uv.Add(new Vector2(p, q));
                        }
                    for (int j = 0; j + 1 < vs.Length; j++)
                        for (int i = 0; i + 1 < us.Length; i++)
                        {
                            int k = start + j * us.Length + i, up = k + us.Length;
                            t.AddRange(sign > 0 ? new[] { k, k + 1, up + 1, k, up + 1, up } : new[] { k, up + 1, k + 1, k, up, up + 1 });
                        }
                }
            m = new Mesh { name = "Yumuşak kutu" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return rounded[key] = m;
        }

        internal static Transform Soft(Transform p, Vector3 at, Vector3 size, float r, Material m, string name = "Parça")
            => Put(p, name, Rounded(size, r), m, at);

        /// <summary>Yol boyunca uzanan, width genişliğinde iki yüzlü kumaş şerit.</summary>
        internal static Mesh Ribbon(IReadOnlyList<Vector3> path, Vector3 width)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < path.Count; i++)
            {
                v.Add(path[i] - width / 2);
                v.Add(path[i] + width / 2);
                if (i == 0) continue;
                int k = i * 2;
                t.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 });
            }
            int count = v.Count, tri = t.Count;
            v.AddRange(v.GetRange(0, count));
            for (int i = 0; i < tri; i += 3) t.AddRange(new[] { t[i] + count, t[i + 2] + count, t[i + 1] + count });
            return Finished("Şerit", v, t);
        }

        static readonly Dictionary<(int, int), Mesh> flutes = new();

        /// <summary>Dört yüzü yivli kare sütun gövdesi; tabanı y=0.</summary>
        static Mesh Fluted(float w, float h)
        {
            var key = (Mathf.RoundToInt(w * 1000), Mathf.RoundToInt(h * 1000));
            if (flutes.TryGetValue(key, out var m) && m) return m;
            const int Grooves = 6;
            var outline = new List<Vector2>();
            float edge = w * .06f, pitch = (w - 2 * edge) / Grooves, r = pitch * .38f;
            for (int side = 0; side < 4; side++)
            {
                // Saat yönünün tersine: alt, sağ, üst, sol kenar.
                var turn = Quaternion.Euler(0, 0, side * 90);
                void Add(float x, float y) { var q = turn * new Vector3(x, y, 0); outline.Add(new(q.x, q.y)); }
                Add(-w / 2, -w / 2);
                for (int g = 0; g < Grooves; g++)
                {
                    float c = -w / 2 + edge + pitch * (g + .5f);
                    for (int i = 0; i <= 4; i++) { float a = Mathf.PI * i / 4; Add(c - r * Mathf.Cos(a), -w / 2 + r * .8f * Mathf.Sin(a)); }
                }
            }
            return flutes[key] = Prism(outline, h);
        }

        /// <summary>Altın yivli kare sütun, kaidesi ve başlığıyla.</summary>
        internal static void Column(Transform p, Vector3 foot, float w, float h, int rgb = 0xe2ba64)
        {
            var g = Group(p, "Sütun", foot);
            var gold = Finish(rgb, .5f, .18f);
            Put(g, "Gövde", Fluted(w, h - .5f), gold, new(0, .3f, 0));
            foreach (var (y, k, t) in new[] { (.09f, 1.26f, .18f), (.23f, 1.14f, .1f), (h - .17f, 1.1f, .07f), (h - .08f, 1.24f, .13f) })
                Block(g, new(0, y, 0), new(w * k, t, w * k), gold, rgb);
            StreetKit.Blocker(g, new(0, h / 2, 0), new(w * 1.2f, h, w * 1.2f));
        }

        // ---------- Mobilya ----------

        static Mesh chairLeg;

        /// <summary>Koyu çerçeveli, krem döşemeli salon sandalyesi; ayak uçları altın. Adı "Sandalye"dir, önü +Z.</summary>
        internal static Transform SalonChair(Transform p, Vector3 at, float yaw, float high = .47f, int cloth = 0xe9dcc0, int wood = 0x1d1210)
        {
            var c = Group(p, "Sandalye", at, yaw);
            // Aynı sandalye bir kez kurulup kaynatılır; ötekiler onun örgülerini paylaşır.
            if (chairs.TryGetValue((high, cloth, wood), out var made) && made[0].mesh)
            {
                foreach (var (mesh, mat) in made) Put(c, "Parça", mesh, mat);
                StreetKit.Blocker(c, new(0, high * .75f, 0), new(.44f, high * 1.5f, .44f));
                return c;
            }
            var frame = Finish(wood, .55f);
            var pad = Finish(cloth, .22f);
            chairLeg = chairLeg ? chairLeg : Turned(new Vector2(0, 1000), new Vector2(21, 1000), new Vector2(23, 900), new Vector2(14, 60), new Vector2(0, 60));
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Put(c, "Ayak", chairLeg, frame, new(x * .19f, 0, z * .18f)).localScale = new(1, high - .05f, 1);
                    Disc(c, new(x * .19f, .028f, z * .18f), .034f, .056f, 0xd2a142);
                }
                // Sırt dikmeleri hafif geriye yatar.
                var post = Block(c, new(x * .185f, high + .27f, -.222f), new(.034f, .60f, .032f), frame, wood);
                post.localEulerAngles = new(-6, 0, 0);
            }
            if (high > .55f)
                foreach (float z in new[] { -.18f, .18f }) Block(c, new(0, .2f, z), new(.36f, .022f, .022f), Gold, 0xd2a142);
            Block(c, new(0, high - .055f, 0), new(.43f, .05f, .42f), frame, wood);
            Soft(c, new(0, high, .005f), new(.44f, .095f, .43f), .038f, pad, "Oturak");
            for (int i = 0; i < 3; i++)
            {
                float y = high + .19f + i * .165f;
                Soft(c, new(0, y, -.212f - (y - high - .27f) * .105f), new(.34f, .125f, .06f), .028f, pad, "Sırt").localEulerAngles = new(-6, 0, 0);
            }
            Weld(c, 0);
            var parts = new List<(Mesh, Material)>();
            foreach (var f in c.GetComponentsInChildren<MeshFilter>()) parts.Add((f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterial));
            chairs[(high, cloth, wood)] = parts;
            StreetKit.Blocker(c, new(0, high * .75f, 0), new(.44f, high * 1.5f, .44f));
            return c;
        }
        static readonly Dictionary<(float, int, int), List<(Mesh mesh, Material mat)>> chairs = new();

        static Mesh spindle, knob;

        /// <summary>Altın korkuluk: torna işi parmaklıklar, halkalar, kadife renkli küpeşte. a ve b ayak hizasıdır.</summary>
        internal static void Balustrade(Transform p, Vector3 a, Vector3 b, bool solid = true)
        {
            const float High = .94f;
            spindle = spindle ? spindle : Turned(new Vector2(0, 860), new Vector2(9, 858), new Vector2(9, 700), new Vector2(17, 680), new Vector2(9, 655),
                new Vector2(8, 540), new Vector2(20, 480), new Vector2(26, 430), new Vector2(20, 380), new Vector2(8, 320), new Vector2(9, 180), new Vector2(17, 160), new Vector2(9, 135), new Vector2(9, 40), new Vector2(0, 40));
            knob = knob ? knob : Turned(new Vector2(0, 1130), new Vector2(24, 1118), new Vector2(36, 1085), new Vector2(24, 1050), new Vector2(14, 1035), new Vector2(34, 1020), new Vector2(34, 990),
                new Vector2(22, 970), new Vector2(22, 130), new Vector2(38, 110), new Vector2(38, 0), new Vector2(0, 0));
            var g = Root(p, "Korkuluk");
            float len = Vector3.Distance(a, b);
            var flat = new Vector3(b.x - a.x, 0, b.z - a.z);
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            Put(g, "Küpeşte", Tube(new[] { a + Vector3.up * High, b + Vector3.up * High }, .026f, 10), Gold);
            Put(g, "Alt kayıt", Tube(new[] { a + Vector3.up * .09f, b + Vector3.up * .09f }, .014f, 6), Gold);
            Put(g, "Üst kayıt", Tube(new[] { a + Vector3.up * (High - .13f), b + Vector3.up * (High - .13f) }, .009f, 6), Gold);
            int n = Mathf.Max(1, Mathf.RoundToInt(flat.magnitude / .15f));
            for (int i = 0; i <= n; i++)
            {
                var at = Vector3.Lerp(a, b, (float)i / n);
                if (i == 0 || i == n) { Put(g, "Baba", knob, Gold, at); continue; }
                Put(g, "Parmaklık", spindle, Gold, at);
                if (i < n) Put(g, "Halka", ring ? ring : ring = Tube(Arc(Vector3.zero, .042f, 0, 330, 11), .006f, 5, true), Gold,
                    Vector3.Lerp(a, b, (i - .5f) / n) + Vector3.up * (High - .19f)).localEulerAngles = new(90, yaw + 90, 0);
            }
            if (!solid) return;
            var c = Root(g, "Engel", (a + b) / 2 + Vector3.up * .6f);
            c.localRotation = Quaternion.LookRotation(b - a);
            c.gameObject.AddComponent<BoxCollider>().size = new(.09f, 1.35f, len);
        }
        static Mesh ring;

        /// <summary>Altın çerçeveli, düğmeli kapitone pano; +Z odaya bakar.</summary>
        internal static void Quilt(Transform p, Vector3 at, float yaw, float w, float h, int rgb = 0xa01822)
        {
            var g = Group(p, "Kapitone", at, yaw);
            var hide = Finish(rgb, .42f);
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / .17f)), ny = Mathf.Max(1, Mathf.RoundToInt(h / .17f));
            float cw = w / nx, ch = h / ny;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                    Put(g, "Yastık", Rounded(new(cw, ch, .05f), .024f), hide, new(-w / 2 + cw * (i + .5f), -h / 2 + ch * (j + .5f), .012f));
            for (int i = 1; i < nx; i++)
                for (int j = 1; j < ny; j++) Ball(g, new(-w / 2 + cw * i, -h / 2 + ch * j, .026f), Vector3.one * .02f, 0xd2a142);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, new(s * (w / 2 + .03f), 0, .022f), new(.06f, h + .12f, .044f), Gold, 0xd2a142);
                Block(g, new(0, s * (h / 2 + .03f), .022f), new(w, .06f, .044f), Gold, 0xd2a142);
            }
        }

        /// <summary>Duvar apliği: altın kollar, iki mum ampul. Işığı ayrı kurulur. +Z odaya bakar.</summary>
        internal static void Sconce(Transform p, Vector3 at, float yaw, bool red = false)
        {
            var g = Group(p, "Aplik", at, yaw);
            Soft(g, new(0, 0, .012f), new(.09f, .24f, .024f), .011f, Gold, "Ayna");
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Kol", Tube(Smooth(5, new(0, -.05f, .02f), new(s * .05f, -.11f, .08f), new(s * .11f, -.05f, .11f), new(s * .115f, .0f, .11f)), .0075f, 6), Gold);
                Disc(g, new(s * .115f, .008f, .11f), .058f, .012f, 0xd2a142);
                Disc(g, new(s * .115f, .05f, .11f), .02f, .08f, 0xf5ead2);
                Ball(g, new(s * .115f, .115f, .11f), new(.03f, .062f, .03f), red ? 0xff8a6a : 0xffe9bd, true);
            }
        }

        // ---------- Avize ----------

        /// <summary>
        /// Kristal avize: altın gövde, kat kat kollar, mum ampuller, sarkan kristal dizileri. size en geniş halkanın yarıçapıdır;
        /// asıldığı nokta top'tur, gövde drop kadar aşağıdadır. Işığı ayrı kurulur.
        /// </summary>
        internal static void Chandelier(Transform p, Vector3 top, float drop, float size, int seed = 5)
        {
            var g = Group(p, "Avize", top + Vector3.down * drop);
            var r = new System.Random(seed);
            Put(g, "Zincir", Tube(new[] { new Vector3(0, size * 1.05f, 0), new Vector3(0, drop, 0) }, .016f, 6), Gold);
            Put(g, "Rozet", Turned(new Vector2(0, 0), new Vector2(220, 0), new Vector2(190, -40), new Vector2(60, -90), new Vector2(0, -95)), Gold, new(0, drop, 0));
            var stem = new[] { (0f, 1.08f), (.06f, 1.05f), (.035f, .9f), (.09f, .74f), (.12f, .66f), (.05f, .56f), (.04f, .38f), (.11f, .26f), (.15f, .14f), (.07f, .04f), (.10f, -.1f), (.14f, -.2f), (.05f, -.32f), (0f, -.36f) };
            Put(g, "Gövde", Turned(System.Array.ConvertAll(stem, s => new Vector2(s.Item1, s.Item2) * size * 1000)), Gold);

            // Kristaller tek örgüde toplanır: sekiz yüzlü damlalar. Parlayanlar ayrı örgüdedir.
            var cut = new List<Vector3>();
            var lit = new List<Vector3>();
            void Drop(Vector3 c, float w, float h, bool glow)
            {
                var list = glow ? lit : cut;
                float turn = (float)r.NextDouble() * 90;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = c + Quaternion.Euler(0, turn + i * 90, 0) * Vector3.forward * w, b = c + Quaternion.Euler(0, turn + i * 90 + 90, 0) * Vector3.forward * w;
                    list.Add(c + Vector3.up * h * .42f); list.Add(a); list.Add(b);
                    list.Add(c + Vector3.down * h * .58f); list.Add(b); list.Add(a);
                }
            }
            void Swag(Vector3 a, Vector3 b, float sag, int n, float w)
            {
                for (int i = 1; i < n; i++)
                {
                    float t = (float)i / n;
                    Drop(Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t), w, w * 2.6f, r.NextDouble() < .28);
                }
            }
            var arms = new List<(float R, float y, int n)> { (1f, .10f, 14), (.72f, .46f, 10), (.42f, .80f, 7) };
            foreach (var (ringR, y0, n) in arms)
            {
                float R = ringR * size, y = y0 * size;
                Put(g, "Çember", Tube(Arc(new(0, y, 0), R * .93f, 0, 330, 23), .012f, 6, true), Gold);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + (n % 2) * .5f) * 360f / n;
                    var q = Quaternion.Euler(0, a, 0);
                    Vector3 At(float rr, float yy) => q * new Vector3(0, yy, rr);
                    Put(g, "Kol", Tube(Smooth(4, At(.05f * size, y + .10f * size), At(R * .4f, y - .10f * size), At(R * .85f, y - .08f * size), At(R, y + .02f * size)), .010f, 5), Gold);
                    Put(g, "Tabla", dish ? dish : dish = Turned(new Vector2(0, 14), new Vector2(46, 18), new Vector2(50, 8), new Vector2(20, 0), new Vector2(0, -20)), Gold, At(R, y + .02f * size));
                    Disc(g, At(R, y + .02f * size + .06f), .022f, .1f, 0xf7eeda);
                    Ball(g, At(R, y + .02f * size + .145f), new(.036f, .075f, .036f), 0xfff0cc, true);
                    // Tabladan sarkan damla ve komşu kola giden dizi.
                    var next = Quaternion.Euler(0, a + 360f / n, 0) * new Vector3(0, y - .01f * size, R);
                    var edge = At(R, y - .01f * size);
                    for (int k = 0; k < 4; k++) Drop(edge + Vector3.down * (.03f + k * .05f), .012f + k * .002f, .045f, k == 3);
                    Swag(edge, next, .11f * size, 9, .012f);
                    // Üst kattan alt kata inen perde.
                    Swag(At(R * .95f, y), At(R * .3f, y + .34f * size), .06f * size, 10, .011f);
                }
            }
            // Alt sepet: halkalar daralarak iner.
            for (int k = 0; k < 7; k++)
            {
                float rr = size * .62f * Mathf.Sqrt(1 - k / 7f), y = size * (.02f - k * .085f);
                int n = Mathf.Max(5, Mathf.RoundToInt(rr * 2 * Mathf.PI / .055f));
                for (int i = 0; i < n; i++) Drop(Quaternion.Euler(0, i * 360f / n + k * 9, 0) * new Vector3(0, y, rr), .014f, .062f, r.NextDouble() < .22);
            }
            Drop(new(0, -.66f * size, 0), .05f, .16f, true);
            foreach (var (list, m, name) in new[] { (cut, Finish(0xf6ead4, .96f, .15f), "Kristal"), (lit, Paint(0xfff3d6, true), "Işıltı") })
            {
                var idx = new List<int>(list.Count);
                for (int i = 0; i < list.Count; i++) idx.Add(i);
                Put(g, name, Finished(name, list, idx), m);
            }
        }
        static Mesh dish;

        /// <summary>Büyük fiyonk: iki ilmek, düğüm ve iki uç. +Z odaya bakar.</summary>
        internal static void Bow(Transform p, Vector3 at, float yaw, float size, int rgb = 0xb5101c)
        {
            var g = Group(p, "Fiyonk", at, yaw);
            var silk = Finish(rgb, .5f);
            foreach (int s in new[] { -1, 1 })
            {
                var loop = Smooth(6, new(0, 0, .03f), new(s * .35f, .16f, .16f), new(s * .82f, .22f, .12f), new(s * .98f, .0f, .06f), new(s * .8f, -.18f, .02f), new(s * .35f, -.08f, .02f), new(0, 0, .03f));
                for (int i = 0; i < loop.Count; i++) loop[i] *= size;
                Put(g, "İlmek", Ribbon(loop, new Vector3(-s * .10f, .34f, .12f) * size), silk);
                var tail = Smooth(5, new(0, -.02f, .05f), new(s * .16f, -.45f, .12f), new(s * .24f, -.95f, .06f), new(s * .42f, -1.45f, .08f));
                for (int i = 0; i < tail.Count; i++) tail[i] *= size;
                Put(g, "Uç", Ribbon(tail, new Vector3(.34f, .06f, s * .05f) * size), silk);
            }
            Soft(g, new(0, 0, .09f * size), new Vector3(.24f, .28f, .16f) * size, .06f * size, silk, "Düğüm");
        }
    }
}
