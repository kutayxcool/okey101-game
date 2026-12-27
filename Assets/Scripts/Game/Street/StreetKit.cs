using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Mahalle parçaları: dünya ölçüsünde döşenen dokular, bina cephesi üreteci, araba, lamba, ağaç, direk.
    internal static class StreetKit
    {
        internal const float FloorH = 2.9f;
        internal static Material Asphalt, Pavers, Dirt, Brick, Shutter, TileFloor, Puddle;
        static Texture2D plasterTex;
        static readonly Dictionary<int, Material> plasters = new();
        static readonly Dictionary<long, Mesh> meshes = new();
        static Font font;

        // ---------- Dokular ----------

        /// <summary>Çizilen dokuların toplam süresi (ms): açılış günlüğü için.</summary>
        internal static float TexSpent { get; private set; }

        internal static Texture2D Tex(int n, System.Func<int, int, Color> f)
        {
            float began = Time.realtimeSinceStartup;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            // Her satır ayrı çekirdekte çizilir: f yalnız x ve y'ye bakmalı, Unity nesnesine ya da ortak bir sayaca dokunmamalı.
            System.Threading.Tasks.Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    var c = f(x, y);
                    c.a = 1;
                    px[y * n + x] = c;
                }
            });
            tex.SetPixels(px);
            tex.Apply(true, true);
            TexSpent += (Time.realtimeSinceStartup - began) * 1000;
            return tex;
        }

        internal static Material Lit(Texture2D tex, float smooth = .12f)
        {
            var m = new Material(Bootstrap.Current.lit);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1);

        /// <summary>Açık havadaki zeminler: yağmurda ıslanıp parlayan malzemeler.</summary>
        internal static readonly System.Collections.Generic.List<Material> Grounds = new();
        internal static Material Open(Material m) { Grounds.RemoveAll(g => !g); Grounds.Add(m); return m; }

        internal static void Materials()
        {
            if (Asphalt) return;
            // Asfalt: çatlaklı, yamalı, yer yer aşınmış.
            Asphalt = Open(Lit(Tex(256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float g = .2f + .05f * Mathf.PerlinNoise(9 * u, 9 * v) + .06f * Hash(x, y);
                if (Mathf.PerlinNoise(2.1f * u + 3, 2.1f * v) > .66f) g *= 1.18f;
                float crack = Mathf.Abs(Mathf.PerlinNoise(4 * u + 11, 4 * v + 7) - .5f);
                if (crack < .008f) g *= .45f;
                return new Color(g, g, g * 1.04f);
            }), .2f));
            // Kaldırım: kilit parke taşı.
            Pavers = Open(Lit(Tex(256, (x, y) =>
            {
                int row = y / 32, col = (x + (row % 2) * 32) / 64;
                bool joint = y % 32 < 2 || (x + (row % 2) * 32) % 64 < 2;
                float h = Hash(col, row);
                var c = Color.Lerp(new Color(.55f, .5f, .47f), new Color(.62f, .46f, .42f), h);
                c *= .82f + .18f * Mathf.PerlinNoise(x * .05f, y * .05f);
                if (Mathf.PerlinNoise(x * .02f + 4, y * .02f) > .72f) c *= .78f;
                return joint ? c * .45f : c;
            })));
            Dirt = Lit(Tex(256, (x, y) =>
            {
                float u = x / 256f, v = y / 256f;
                float n = Mathf.PerlinNoise(7 * u, 7 * v), g = Hash(x, y);
                var c = Color.Lerp(new Color(.33f, .27f, .2f), new Color(.29f, .33f, .19f), Mathf.PerlinNoise(3 * u + 5, 3 * v));
                return c * (.75f + .3f * n + .12f * g);
            }), .05f);
            Brick = Lit(Tex(256, (x, y) =>
            {
                int row = y / 16, col = (x + (row % 2) * 16) / 32;
                bool joint = y % 16 < 2 || (x + (row % 2) * 16) % 32 < 2;
                var c = Color.Lerp(new Color(.52f, .25f, .18f), new Color(.62f, .33f, .22f), Hash(col, row));
                return joint ? new Color(.55f, .52f, .47f) : c * (.85f + .15f * Hash(x, y));
            }));
            // Kepenk: yatay oluklu sac.
            Shutter = Lit(Tex(128, (x, y) =>
            {
                float g = .52f + .06f * Mathf.Sin(y * .78f) + .05f * Hash(x / 4, y);
                if (Mathf.PerlinNoise(x * .04f, y * .04f) > .64f) g *= .7f;
                return new Color(g, g * .98f, g * .95f);
            }), .35f);
            // Kahvehane yer karosu: eski, kirli, çatlak.
            TileFloor = Lit(Tex(256, (x, y) =>
            {
                bool dark = (x / 32 + y / 32) % 2 == 0;
                var c = dark ? new Color(.47f, .38f, .28f) : new Color(.72f, .66f, .54f);
                c *= .78f + .2f * Mathf.PerlinNoise(x * .03f, y * .03f) + .06f * Hash(x, y);
                if (x % 32 < 1 || y % 32 < 1) c *= .5f;
                if (Mathf.Abs(x - 150 - 20 * Mathf.Sin(y * .05f)) < .7f && y > 60 && y < 190) c *= .45f;
                return c;
            }), .22f);
            Relief.Wear(Asphalt, Relief.Asphalt);
            Relief.Wear(Pavers, Relief.Pavers);
            Relief.Wear(Dirt, Relief.Dirt);
            Relief.Wear(Brick, Relief.Brick);
            Relief.Wear(Shutter, Relief.Shutter);
            Relief.Wear(TileFloor, Relief.TileFloor);
            Puddle = new Material(Bootstrap.Current.lit);
            Puddle.SetColor("_BaseColor", new Color(.06f, .07f, .09f));
            Puddle.SetFloat("_Smoothness", .95f);
            plasterTex = Tex(256, (x, y) =>
            {
                float g = Seamless((u, v) =>
                {
                    float n = .86f + .07f * Mathf.PerlinNoise(10 * u + 20, 10 * v + 20);
                    n *= 1 - .18f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, .72f, Mathf.PerlinNoise(2.4f * u + 20, 2.4f * v + 29)));
                    return n * (1 - .14f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, .76f, Mathf.PerlinNoise(18 * u + 20, .7f * v + 23))));
                }, x / 256f, y / 256f) + .04f * Hash(x, y);
                return new Color(g, g, g);
            });
        }

        // Dokunun son çeyreği başlangıcına karışır: duvarda yan yana döşenince kesik kenar görünmez.
        static float Seamless(System.Func<float, float, float> f, float u, float v)
        {
            float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, 1, u)), b = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, 1, v));
            return Mathf.Lerp(Mathf.Lerp(f(u, v), f(u - 1, v), a), Mathf.Lerp(f(u, v - 1), f(u - 1, v - 1), a), b);
        }

        // Sıva: aynı gri dokuyu renkle boyar (bina başına ayrı renk, malzeme önbellekte).
        internal static Material Plaster(int rgb)
        {
            if (plasters.TryGetValue(rgb, out var m) && m) return m;
            m = Lit(plasterTex, .08f);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            return plasters[rgb] = Relief.Wear(m, Relief.Plaster);
        }

        // ---------- Dünya ölçüsünde döşenen kutu ----------

        static Mesh TiledMesh(Vector3 s, float tile)
        {
            long key = (long)Mathf.RoundToInt(s.x * 100) * 73856093L ^ (long)Mathf.RoundToInt(s.y * 100) * 19349663L
                ^ (long)Mathf.RoundToInt(s.z * 100) * 83492791L ^ (long)Mathf.RoundToInt(tile * 100) * 2654435761L;
            if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            return meshes[key] = BoxMesh(s, tile, Vector3.zero);
        }

        // origin: dokunun başlangıcı; yan yana parçalar aynı kökten ölçülürse ek yeri görünmez.
        static Mesh BoxMesh(Vector3 s, float tile, Vector3 origin)
        {
            var h = s / 2;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Face(Vector3 n, Vector3 a)
            {
                var b = Vector3.Cross(a, n);
                float hn = Mathf.Abs(Vector3.Dot(h, n)), ha = Mathf.Abs(Vector3.Dot(h, a)), hb = Mathf.Abs(Vector3.Dot(h, b));
                var c = n * hn;
                int i = verts.Count;
                foreach (var (sa, sb) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) })
                {
                    var p = c + a * (sa * ha) + b * (sb * hb);
                    verts.Add(p);
                    uvs.Add(new Vector2(Vector3.Dot(p + origin, a) / tile, Vector3.Dot(p + origin, b) / tile));
                }
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            Face(Vector3.right, Vector3.forward); Face(Vector3.left, Vector3.back);
            Face(Vector3.up, Vector3.right); Face(Vector3.down, Vector3.right);
            Face(Vector3.forward, Vector3.left); Face(Vector3.back, Vector3.right);
            var mesh = new Mesh { name = "Döşeme" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Köşeleriyle verilen kutu: dokusu üst nesnenin uzayına göre döşenir, komşu parçalarla kesintisiz sürer.
        internal static Transform Piece(Transform p, Vector3 min, Vector3 max, Material m, float tile, bool solid, string name)
        {
            var t = Root(p, name, (min + max) / 2);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = BoxMesh(max - min, tile, (min + max) / 2);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            return t;
        }

        // Z boyunca eğimli, yan yüzleri dik kalan levha: (z0,y0)-(z1,y1) alt kenardır, h dikey kalınlık.
        internal static Transform Slant(Transform p, float x0, float x1, float z0, float y0, float z1, float y1, float h, Material m)
        {
            var c = new Vector3((x0 + x1) / 2, (y0 + y1 + h) / 2, (z0 + z1) / 2);
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++)
                v[i] = new Vector3((i & 1) == 0 ? x0 : x1, ((i & 2) == 0 ? y0 : y1) + ((i & 4) == 0 ? 0 : h), (i & 2) == 0 ? z0 : z1) - c;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var q in new[] { new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 3, 2 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 } })
            {
                Vector3 a = v[q[0]], b = v[q[1]], d = v[q[2]];
                bool flip = Vector3.Dot(Vector3.Cross(b - a, d - a), a + b + d + v[q[3]]) < 0;
                int n = verts.Count;
                foreach (int k in q)
                {
                    verts.Add(v[k]);
                    var w = v[k] + c;
                    uvs.Add(new Vector2(q[0] == 0 && q[1] == 2 || q[0] == 1 ? w.z : w.x, q[0] == 4 || q[1] == 1 && q[2] == 3 ? w.z : w.y) / 3.2f);
                }
                tris.AddRange(flip ? new[] { n, n + 2, n + 1, n, n + 3, n + 2 } : new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            var mesh = new Mesh { name = "Eğik" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var t = Root(p, "Eğik", c);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            return t;
        }

        internal static Transform Slab(Transform p, Vector3 pos, Vector3 size, Material m, float tile = 2, bool solid = false, string name = "Yüzey")
        {
            var t = Root(p, name, pos);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = TiledMesh(size, tile);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            return t;
        }

        internal static Transform Wall(Transform p, Vector3 pos, Vector3 size, int color) // görünmez değil: düz boyalı, çarpışmalı
        {
            var t = Box(p, pos, size, color);
            t.GetComponent<Collider>().enabled = true;
            return t;
        }

        internal static void Blocker(Transform p, Vector3 center, Vector3 size)
        {
            var c = Root(p, "Engel", center).gameObject.AddComponent<BoxCollider>();
            c.size = size;
        }

        internal static TextMesh Sign(Transform p, string text, Vector3 pos, float height, Color color, float yaw = 0)
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var t = Root(p, "Yazı", pos);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.font = font;
            t.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = height * 10 / 64f;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        // ---------- Bina ----------

        internal enum Ground { Door, Shop, Skip }

        // Yerel çerçeve: köken cephenin alt ortası, +Z sokağa doğru, hacim -Z yönünde.
        // Skip: zemin kat başka yerde kurulur (ev, kıraathane); hacim groundTop'tan başlar.
        internal static Transform Building(Transform p, string name, Vector3 pos, float yaw, float width, float depth,
            int floors, int color, System.Random r, Ground ground = Ground.Door, float groundTop = FloorH, bool balconies = true)
        {
            var b = Group(p, name, pos, yaw);
            float top = groundTop + (floors - 1) * FloorH;
            float baseY = ground == Ground.Skip ? groundTop : 0;
            var plaster = Plaster(color);
            var body = Slab(b, new(0, (baseY + top + .5f) / 2, -depth / 2), new(width, top + .5f - baseY, depth), plaster, 3.2f, true, "Gövde");
            float Next() => (float)r.NextDouble();
            // Kat bantları ve çatı korkuluğu.
            for (int f = 1; f < floors; f++)
                Box(b, new(0, groundTop + (f - 1) * FloorH, .04f), new(width + .04f, .16f, .1f), Darker(color, .86f));
            Box(b, new(0, top + .5f, -depth / 2), new(width + .1f, .08f, depth + .1f), Darker(color, .7f));
            // Rutubet lekeleri ve dökülen sıva.
            for (int i = 0; i < 4 + (int)(width / 3); i++)
            {
                float w = .4f + Next() * 1.6f;
                Box(b, new((Next() - .5f) * (width - w), baseY + .6f + Next() * (top - baseY - .4f), .005f + i * .001f), new(w, w * (.4f + Next()), .01f),
                    Next() < .6f ? Darker(color, .74f) : Darker(color, 1.12f));
            }
            int cols = Mathf.Max(1, Mathf.FloorToInt(width / 2.6f));
            float step = width / cols;
            int door = ground == Ground.Door ? cols / 2 : -1;
            for (int f = ground == Ground.Skip ? 1 : 0; f < floors; f++)
            {
                float y = f == 0 ? 0 : groundTop + (f - 1) * FloorH;
                for (int c = 0; c < cols; c++)
                {
                    float x = -width / 2 + step * (c + .5f);
                    if (f == 0)
                    {
                        if (ground == Ground.Shop) continue;
                        if (c == door) { Entrance(b, new(x, 0, 0), color, r); continue; }
                    }
                    Window(b, new(x, y + 1.6f, 0), r, f == 0);
                    if (balconies && f > 0 && floors >= 4 && c % 2 == 1) Balcony(b, new(x, y, 0), step * .9f, r);
                    else if (f > 0 && Next() < .12f) Box(b, new(x + .9f, y + 2.2f, .2f), new(.75f, .5f, .3f), 0xd9d6cc); // klima
                }
            }
            if (ground == Ground.Shop)
            {
                float w = width - 1.6f;
                Slab(b, new(0, 1.25f, .04f), new(w, 2.5f, .06f), Shutter, 1.5f, false, "Kepenk");
                Box(b, new(0, 2.62f, .1f), new(w + .1f, .24f, .2f), 0x5a5652);
                int[] spray = { 0x2d6fb5, 0xd64a2b, 0x37a14a, 0xe8d23a, 0x202020 };
                for (int i = 0; i < 7; i++)
                    Box(b, new((Next() - .5f) * (w - .6f), .5f + Next() * 1.4f, .076f + i * .001f), new(.3f + Next() * .9f, .12f + Next() * .4f, .005f), spray[r.Next(spray.Length)])
                        .localEulerAngles = new(0, 0, (Next() - .5f) * 40);
                Entrance(b, new(width / 2 - .5f, 0, 0), color, r, true);
            }
            // Çatı: su deposu, baca, anten.
            Disc(b, new(-width * .2f, top + 1.05f, -depth * .4f), 1.1f, 1.1f, 0xdedad0);
            Box(b, new(width * .3f, top + 1.0f, -depth * .6f), new(.5f, 1.0f, .5f), Darker(color, .65f));
            Line(b, new(width * .1f, top + .5f, -depth * .3f), new(width * .1f, top + 2.6f, -depth * .3f), .03f, Iron);
            Line(b, new(width * .1f - .5f, top + 2.3f, -depth * .3f), new(width * .1f + .5f, top + 2.3f, -depth * .3f), .02f, Iron);
            return b;
        }

        internal static Color Rgb(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        internal static int Darker(int rgb, float k)
        {
            int Ch(int s) => Mathf.Clamp(Mathf.RoundToInt(((rgb >> s) & 255) * k), 0, 255);
            return Ch(16) << 16 | Ch(8) << 8 | Ch(0);
        }

        // Doğrama dört ayrı çıtadır, cam çıtaların arkasında kalır: hiçbir yüz aynı düzlemde üst üste binmez.
        internal static void Window(Transform b, Vector3 c, System.Random r, bool groundFloor)
        {
            float roll = (float)r.NextDouble();
            foreach (int i in new[] { -1, 1 })
            {
                Box(b, c + new Vector3(i * .57f, 0, .035f), new(.08f, 1.42f, .07f), 0xcfc8b8);
                Box(b, c + new Vector3(0, i * .67f, .035f), new(1.06f, .08f, .07f), 0xcfc8b8);
            }
            if (roll < .05f)
            {
                // Tahta çakılmış pencere.
                Box(b, c + new Vector3(0, 0, .02f), new(1.06f, 1.26f, .02f), 0x2a2520);
                for (int i = -1; i <= 1; i++)
                    Box(b, c + new Vector3(0, i * .38f, .087f), new(1.25f, .18f, .03f), 0x8a6a45).localEulerAngles = new(0, 0, i * 7);
            }
            else if (roll < .33f)
            {
                Box(b, c + new Vector3(0, 0, .02f), new(1.06f, 1.26f, .02f), r.Next(3) == 0 ? 0xffc98a : 0xf6dfa8, true);
                if (r.Next(2) == 0)
                    Box(b, c + new Vector3(-.28f, 0, .036f), new(.5f, 1.25f, .006f), r.Next(2) == 0 ? 0x8a3b32 : 0xb99a6a);
            }
            else Box(b, c + new Vector3(0, 0, .02f), new(1.06f, 1.26f, .02f), 0x1d2129);
            Box(b, c + new Vector3(0, 0, .046f), new(.05f, 1.26f, .034f), 0xcfc8b8);
            Box(b, c + new Vector3(0, -.78f, .1f), new(1.36f, .06f, .2f), 0xbab3a3);
            if (groundFloor) for (int i = -2; i <= 2; i++) // demir parmaklık
                Box(b, c + new Vector3(i * .24f, 0, .14f), new(.025f, 1.35f, .025f), Iron);
        }

        /// <summary>Kurulan apartman kapıları, dünyada: paket servis adreslerini, taksi yolcularını buradan seçer (CityJobs).</summary>
        internal static readonly List<(Vector3 at, Vector3 face)> Doors = new();

        internal static void Entrance(Transform b, Vector3 c, int color, System.Random r, bool narrow = false)
        {
            Doors.Add((b.TransformPoint(c), b.forward));
            float w = narrow ? .9f : 1.2f;
            Box(b, c + new Vector3(0, 1.15f, .02f), new(w + .2f, 2.4f, .06f), Darker(color, .6f));
            Box(b, c + new Vector3(0, 1.1f, .05f), new(w, 2.2f, .05f), narrow ? 0x4a4a48 : 0x5b3a24);
            Box(b, c + new Vector3(w * .35f, 1.05f, .09f), new(.12f, .03f, .05f), 0xc9a640);
            Box(b, c + new Vector3(0, 2.55f, .45f), new(w + .7f, .08f, .9f), 0x8e8a84);
            Box(b, c + new Vector3(0, .18f, .25f), new(w + .5f, .12f, .45f), 0x9a958c); // basamak
            if (!narrow) Box(b, c + new Vector3(w * .5f + .25f, 1.6f, .06f), new(.22f, .3f, .03f), 0xd8d2c4); // zil paneli
        }

        internal static void Balcony(Transform b, Vector3 baseAt, float width, System.Random r)
        {
            var slab = baseAt + new Vector3(0, 0, .55f);
            Box(b, slab, new(width, .14f, 1.1f), 0xb6b0a4);
            Box(b, slab + new Vector3(0, .95f, .52f), new(width, .05f, .05f), Iron);
            Box(b, slab + new Vector3(0, .12f, .52f), new(width, .04f, .04f), Iron);
            for (int i = 0; i <= 4; i++)
                Box(b, slab + new Vector3(-width / 2 + i * width / 4, .52f, .52f), new(.03f, .84f, .03f), Iron);
            float roll = (float)r.NextDouble();
            if (roll < .4f) // uydu çanağı
            {
                var dish = Disc(b, slab + new Vector3(width * .3f, 1.25f, .3f), .7f, .05f, 0xd8d6d0);
                dish.localEulerAngles = new(70, 20, 0);
            }
            if (roll > .3f && roll < .75f) // çamaşır ipi
            {
                Line(b, slab + new Vector3(-width / 2 + .1f, 1.55f, .45f), slab + new Vector3(width / 2 - .1f, 1.55f, .45f), .01f, 0xdddddd);
                int[] cloth = { 0xd94a3a, 0x3a6ad9, 0xe6e6e0, 0x3b7a43, 0xe0c040 };
                for (int i = 0; i < 4; i++)
                    Box(b, slab + new Vector3(-width / 2 + .4f + i * (width - .8f) / 3, 1.3f, .45f), new(.32f, .45f, .01f), cloth[r.Next(cloth.Length)]);
            }
            if (roll > .7f) Disc(b, slab + new Vector3(-width * .3f, .3f, 0), .3f, .32f, 0x9b4f2f); // saksı
        }

        // ---------- Sokak eşyaları ----------

        internal static Light StreetLamp(Transform p, Transform lights, Vector3 foot, float armYaw, bool flicker)
        {
            var g = Group(p, "Sokak lambası", foot, armYaw);
            Disc(g, new(0, .3f, 0), .3f, .6f, 0x4a4c4e);
            Disc(g, new(0, 3, 0), .14f, 6f, 0x5b5e60);
            Blocker(g, new(0, 1, 0), new(.26f, 2, .26f));
            Line(g, new(0, 5.8f, 0), new(1.3f, 6.0f, 0), .07f, 0x5b5e60);
            Box(g, new(1.45f, 5.95f, 0), new(.55f, .14f, .26f), 0x3c3e40);
            var bulb = Box(g, new(1.45f, 5.86f, 0), new(.45f, .05f, .2f), 0xffd59a, true);
            var light = Lamp(lights, lights.InverseTransformPoint(g.TransformPoint(new Vector3(1.45f, 5.6f, 0))), 2.6f, new Color(1, .72f, .42f), 15);
            if (!flicker) LampHalo.Add(lights, lights.InverseTransformPoint(bulb.position));
            if (flicker) light.gameObject.AddComponent<HouseFlicker>().Tube = bulb;
            else
            {
                // Yola düşen ışık havuzu: koni yola eğiktir, arkasındaki dükkânın içine taşmaz.
                var pool = Root(lights, "Işık", light.transform.localPosition);
                pool.rotation = Quaternion.LookRotation(g.TransformDirection(new Vector3(.31f, -.95f, 0)), g.forward);
                var cone = pool.gameObject.AddLight();
                cone.type = LightType.Spot;
                cone.spotAngle = 86;
                cone.innerSpotAngle = 34;
                cone.range = 15;
                cone.color = new Color(1, .74f, .45f);
                cone.intensity = 28;
                cone.shadows = LightShadows.None;
            }
            return light;
        }

        internal static void Tree(Transform p, Vector3 foot, System.Random r)
        {
            Box(p, foot + new Vector3(0, .005f, 0), new(1.1f, .02f, 1.1f), 0x2e2a24);
            float h = 2.2f + (float)r.NextDouble() * .8f;
            Disc(p, foot + new Vector3(0, h / 2, 0), .22f, h, 0x4a3a2a);
            Blocker(p, foot + new Vector3(0, 1, 0), new(.26f, 2, .26f));
            // Dallar ve dağınık yaprak kümeleri: tek bir top yerine düzensiz bir taç.
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0, i * 120 + (float)r.NextDouble() * 40, 0) * Vector3.forward;
                Line(p, foot + new Vector3(0, h * .8f, 0), foot + new Vector3(0, h + .7f, 0) + dir * .8f, .08f, 0x4a3a2a);
            }
            for (int i = 0; i < 11; i++)
            {
                float s = .7f + (float)r.NextDouble() * .8f;
                var dir = Quaternion.Euler(0, (float)r.NextDouble() * 360, 0) * Vector3.forward * (float)r.NextDouble() * 1.2f;
                Greenery.Ball(p, foot + dir + new Vector3(0, h + .3f + (float)r.NextDouble() * 1.6f, 0), new(s, s * .8f, s), r.Next(4));
            }
            Greenery.Crown(p, foot, h);
        }

        internal static void Pole(Transform p, Vector3 foot)
        {
            Box(p, foot + new Vector3(0, 4, 0), new(.22f, 8, .22f), 0x8c8a84);
            Blocker(p, foot + new Vector3(0, 1, 0), new(.26f, 2, .26f));
            Box(p, foot + new Vector3(0, 7.6f, 0), new(.1f, .1f, 1.4f), 0x6e6c66);
            for (int i = -1; i <= 1; i += 2) Disc(p, foot + new Vector3(0, 7.72f, i * .55f), .06f, .14f, 0xd8d4c8);
        }

        internal static void Wire(Transform p, Vector3 a, Vector3 b, float sag)
        {
            var mid = (a + b) / 2 + Vector3.down * sag;
            var q1 = Vector3.Lerp(a, mid, .5f) + Vector3.down * sag * .25f;
            var q2 = Vector3.Lerp(mid, b, .5f) + Vector3.down * sag * .25f;
            Line(p, a, q1, .02f, 0x151515); Line(p, q1, mid, .02f, 0x151515);
            Line(p, mid, q2, .02f, 0x151515); Line(p, q2, b, .02f, 0x151515);
        }

        // 90'ların hatchback ya da sedanı. Yerel +X arabanın önü.
        internal static Transform Car(Transform p, Vector3 pos, float yaw, int color, int kind, System.Random r)
        {
            var c = Group(p, "Araba", pos, yaw);
            var hit = c.gameObject.AddComponent<BoxCollider>();
            hit.size = new(4.2f, 1.5f, 1.75f);
            hit.center = new(0, .75f, 0);
            if (kind == 2)
            {
                // Tozlu brandayla örtülü araba.
                Box(c, new(0, .62f, 0), new(4.25f, .8f, 1.78f), 0x7d7a72);
                Ball(c, new(-.2f, 1.08f, 0), new(2.6f, .8f, 1.7f), 0x85827a);
                for (int i = 0; i < 4; i++) Box(c, new(-1.6f + i * 1.05f, .25f, .9f), new(.6f, .4f, .02f), 0x6e6b64);
                return c;
            }
            bool sedan = kind == 0;
            Box(c, new(0, .62f, 0), new(4.1f, .62f, 1.7f), color);
            Box(c, new(sedan ? -.25f : -.45f, 1.18f, 0), new(sedan ? 2.1f : 2.4f, .52f, 1.52f), 0x20252c);
            Box(c, new(sedan ? -.25f : -.45f, 1.46f, 0), new(sedan ? 2.0f : 2.3f, .06f, 1.48f), color);
            foreach (int s in new[] { -1, 1 })
            {
                Box(c, new(sedan ? .8f : .72f, 1.18f, s * .74f), new(.08f, .5f, .05f), color);
                Box(c, new(2.06f, .55f, s * .58f), new(.04f, .14f, .32f), 0xfff2c8, true);
                Box(c, new(-2.06f, .6f, s * .6f), new(.04f, .14f, .3f), 0x8a1a14);
            }
            Box(c, new(2.08f, .38f, 0), new(.12f, .16f, 1.72f), 0x2a2a2a);
            Box(c, new(-2.08f, .38f, 0), new(.12f, .16f, 1.72f), 0x2a2a2a);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? 1.3f : -1.3f, z = i % 2 == 0 ? .82f : -.82f;
                bool flat = kind == 3 && i == 0;
                var w = Disc(c, new(x, flat ? .24f : .31f, z), .62f, .22f, 0x151515);
                w.localEulerAngles = new(90, 0, 0);
                if (flat) w.localScale = new(.66f, .11f, .5f);
                var hub = Disc(c, new(x, flat ? .24f : .31f, z * 1.07f), .32f, .02f, 0x9a9a96);
                hub.localEulerAngles = new(90, 0, 0);
            }
            if (kind == 3) c.localEulerAngles = new(0, yaw, 2.5f);
            // Toz ve pas lekeleri.
            for (int i = 0; i < 3; i++)
                Box(c, new(((float)r.NextDouble() - .5f) * 3.4f, .5f, .86f), new(.3f + (float)r.NextDouble() * .4f, .18f, .01f), Darker(color, .6f));
            return c;
        }

        internal static void Container(Transform p, Vector3 pos, float yaw, System.Random r)
        {
            var c = Group(p, "Çöp konteyneri", pos, yaw);
            var hit = c.gameObject.AddComponent<BoxCollider>();
            hit.size = new(1.7f, 1.3f, 1.1f);
            hit.center = new(0, .65f, 0);
            Box(c, new(0, .65f, 0), new(1.6f, 1.05f, 1.0f), 0x2f5d35);
            Box(c, new(0, 1.22f, -.2f), new(1.62f, .06f, .7f), 0x274d2c).localEulerAngles = new(-22, 0, 0);
            for (int i = 0; i < 4; i++) Disc(c, new(i < 2 ? .65f : -.65f, .08f, i % 2 == 0 ? .4f : -.4f), .14f, .12f, 0x111111);
            for (int i = 0; i < 7; i++)
            {
                float s = .35f + (float)r.NextDouble() * .3f;
                var at = i < 3 ? new Vector3(-.4f + i * .4f, 1.25f, .1f) : new Vector3(((float)r.NextDouble() - .5f) * 2.4f, s * .4f, .75f + (float)r.NextDouble() * .4f);
                Ball(c, at, new(s, s * .8f, s), i % 3 == 0 ? 0x2b2b30 : 0x161618);
            }
        }

        internal static void Litter(Transform p, Vector3 center, Vector2 extent, int count, System.Random r, float y)
        {
            for (int i = 0; i < count; i++)
            {
                var at = center + new Vector3(((float)r.NextDouble() - .5f) * extent.x, y, ((float)r.NextDouble() - .5f) * extent.y);
                if (i % 5 == 0)
                    Box(p, at + Vector3.up * .002f, new(.16f, .004f, .1f), 0xd8d2c0).localEulerAngles = new(0, (float)r.NextDouble() * 180, 0);
                else
                    Disc(p, at + Vector3.up * .006f, .012f, .012f, i % 3 == 0 ? 0xc98d4a : 0xe8dcc0).localEulerAngles = new(90, (float)r.NextDouble() * 180, 0);
            }
        }
    }
}
