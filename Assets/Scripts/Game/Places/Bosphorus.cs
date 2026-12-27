using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Boğaz'ın parçaları: dalgalı deniz, karşı kıyı, asma köprü, geçen şehir hatları vapuru. Hepsini CityCoast yerleştirir.
    // Çerçeve: kıyı z = Shore, deniz +Z yönünde.
    internal static class Bosphorus
    {
        internal const float Shore = 13.3f, Level = -1.15f, Far = 118;

        // ---------- Karşı kıyı: tepeler, sıra sıra evler, geceleri yanan pencereler ----------

        internal static void OtherSide(Transform g, Transform lamps, float from, float to)
        {
            var r = new System.Random(1973);
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            // Üç sıra tepe; uzaktaki daha soluk (sis ayrıca açar).
            foreach (var (z, h, seed, color) in new[] { (150f, 34f, 3f, 0x55665e), (134f, 24f, 11f, 0x4b5f4e), (124f, 13f, 27f, 0x41563f) })
            {
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int i = 0; i <= (to - from) / 6.8f + 1; i++)
                {
                    float x = from + i * 6.8f;
                    float y = Level + h * (.35f + .65f * Mathf.PerlinNoise(i * .13f + seed, seed));
                    v.Add(new(x, Level - 1, z));
                    v.Add(new(x, y, z + 3));
                    if (i == 0) continue;
                    int k = i * 2;
                    t.AddRange(new[] { k - 2, k - 1, k + 1, k - 2, k + 1, k });
                }
                var m = new Mesh { name = "Tepe" };
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                PlaceKit.Put(g, "Tepe", m, Paint(color));
            }
            // Kıyıdaki yalılar ve yamaçtaki apartmanlar tek örgüde; pencereleri geceye ayrı örgü.
            int[] walls = { 0xd8cdb8, 0xb86a58, 0xe4dcc8, 0xc9a77c, 0xa8b7bd, 0xd9b7a4, 0xbfb4a0 };
            var bodies = new Dictionary<int, (List<Vector3> v, List<int> t)>();
            var glow = (v: new List<Vector3>(), t: new List<int>());
            var night = (v: new List<Vector3>(), t: new List<int>());
            void Cube(Vector3 a, Vector3 b, int color)
            {
                if (!bodies.TryGetValue(color, out var mesh)) bodies[color] = mesh = (new(), new());
                Quad(mesh, new(a.x, a.y, a.z), new(b.x, b.y, a.z), true);                       // bize bakan yüz
                int k = mesh.v.Count;                                                             // dam ve yanlar
                foreach (var q in new[] { new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z) }) mesh.v.Add(q);
                mesh.t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                foreach (float x in new[] { a.x, b.x })
                {
                    k = mesh.v.Count;
                    foreach (var q in new[] { new Vector3(x, a.y, a.z), new Vector3(x, b.y, a.z), new Vector3(x, b.y, b.z), new Vector3(x, a.y, b.z) }) mesh.v.Add(q);
                    mesh.t.AddRange(x == a.x ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
            }
            for (int row = 0; row < 4; row++)
                for (float x = from + 25; x < to - 33; x += R(6.5f, 12))
                {
                    if (row > 0 && r.NextDouble() < .22) continue; // aralarda koru
                    float w = R(5, 9.5f), h = row == 0 ? R(4.5f, 8) : R(7, 13), z = 116 + row * 5.2f + R(0, 1.6f), y = Level + row * R(2.6f, 3.6f);
                    int color = walls[r.Next(walls.Length)];
                    Cube(new(x, y, z), new(x + w, y + h, z + 5), color);
                    Cube(new(x - .3f, y + h, z - .3f), new(x + w + .3f, y + h + R(.5f, 1.3f), z + 5), 0x8a4a38);
                    for (float wy = y + 1.4f; wy < y + h - 1; wy += 2.6f)
                        for (float wx = x + .9f; wx < x + w - 1; wx += 1.9f)
                            Quad(r.NextDouble() < .4 ? night : glow, new(wx, wy, z - .06f), new(wx + .85f, wy + 1.25f, z - .06f), true);
                }
            foreach (var (color, mesh) in bodies) PlaceKit.Put(g, "Karşı evler", Done(mesh), Paint(color));
            PlaceKit.Put(g, "Pencereler", Done(glow), Paint(0x2b3540));
            PlaceKit.Put(g, "Pencereler", Done(night), Paint(0x2f3944));
            var lit = PlaceKit.Put(lamps, "Karşı ışıklar", Done(night), Paint(0xffd38a, true));
            lit.position = g.TransformPoint(new(0, 0, -.05f));
            // Sahil yolu lambaları ve sudaki yansımaları.
            var shore = (v: new List<Vector3>(), t: new List<int>());
            var trail = (v: new List<Vector3>(), t: new List<int>());
            for (float x = from + 30; x < to - 38; x += 7.5f)
            {
                Quad(shore, new(x, Level + 2.6f, 114.6f), new(x + .45f, Level + 3.05f, 114.6f), true);
                int k = trail.v.Count;
                float width = R(.16f, .4f), reach = R(26, 52);
                foreach (var q in new[] { new Vector3(x, Level + .09f, 113), new Vector3(x + width, Level + .09f, 113), new Vector3(x + width * 1.6f, Level + .09f, 113 - reach), new Vector3(x - width * .6f, Level + .09f, 113 - reach) }) trail.v.Add(q);
                trail.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            PlaceKit.Put(lamps, "Sahil lambaları", Done(shore), Paint(0xffb45c, true)).position = g.position;
            PlaceKit.Put(lamps, "Yansımalar", Done(trail), Paint(0x5a4628, true)).position = g.position;
            // Kıyıdaki cami: kubbe ve iki minare.
            var mosque = Group(g, "Cami", new(48, Level + .5f, 117), 0);
            Box(mosque, new(0, 4, 2), new(13, 8, 8), 0xc8c2b4);
            Ball(mosque, new(0, 8, 2), new(11, 9, 9), 0x8d9aa0);
            foreach (int s in new[] { -1, 1 })
            {
                Disc(mosque, new(s * 7.6f, 10, 0), 1.1f, 20, 0xd2ccbe);
                Disc(mosque, new(s * 7.6f, 14.5f, 0), 1.9f, .5f, 0xb9b3a6);
                PlaceKit.Put(mosque, "Külah", PlaceKit.Turned(new Vector2(0, 4600), new Vector2(620, 0), new Vector2(0, 0)), Paint(0x6c7a82), new(s * 7.6f, 20, 0));
            }
        }

        static void Quad((List<Vector3> v, List<int> t) m, Vector3 a, Vector3 b, bool front)
        {
            int k = m.v.Count;
            m.v.Add(new(a.x, a.y, a.z)); m.v.Add(new(a.x, b.y, a.z)); m.v.Add(new(b.x, b.y, a.z)); m.v.Add(new(b.x, a.y, a.z));
            m.t.AddRange(front ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
        }

        static Mesh Done((List<Vector3> v, List<int> t) d)
        {
            var m = new Mesh { name = "Kıyı", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(d.v);
            m.SetTriangles(d.t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- Köprü: bizim kıyıdan karşıya, soldan ----------

        internal static void Bridge(Transform g, Transform lamps, Vector3 near, Vector3 far)
        {
            Vector3 way = (far - near).normalized, side = Vector3.Cross(Vector3.up, way);
            const float Deck = 15.5f, Top = 38;
            const int Steel = 0x8b9298;
            Vector3 Road(float t) => Vector3.LerpUnclamped(near, far, t) + Vector3.up * (Deck + 1.4f * (1 - Mathf.Pow(2 * t - 1, 2)));
            var b = Root(g, "Boğaz Köprüsü");
            // Karadaki yaklaşım yolu: tabliye sırtlara doğru alçalır, ikişer kolon taşır.
            for (int i = -17; i < -4; i += 3)
            {
                var q = Road(i / 20f);
                foreach (int s in new[] { -1, 1 }) Line(b, new Vector3(q.x, Level, q.z) + side * s * 2.4f, q + side * s * 2.4f - Vector3.up * .5f, .9f, 0x9b978c);
            }
            // Tabliye: altı incelen kutu, korkuluk.
            for (int i = -20; i < 26; i++)
            {
                Vector3 a = Road(i / 20f), c = Road((i + 1) / 20f);
                var slab = Block(b, (a + c) / 2 - Vector3.up * .45f, new(7.2f, .9f, Vector3.Distance(a, c) + .1f), PlaceKit.Finish(Steel, .3f), Steel);
                slab.localRotation = Quaternion.LookRotation(c - a);
            }
            // Ayaklar: hafif içe yatık iki kolon, iki kuşak.
            foreach (var foot in new[] { near, far })
            {
                foreach (int s in new[] { -1, 1 })
                    Line(b, foot + side * s * 4.4f + Vector3.up * Level, foot + side * s * 3.5f + Vector3.up * Top, 1.05f, Steel);
                foreach (float y in new[] { Deck - 1.6f, Top - 1.2f, 27f })
                    Line(b, foot + side * -3.9f + Vector3.up * y, foot + side * 3.9f + Vector3.up * y, .9f, Steel);
                Box(b, foot + Vector3.up * (Level + 1.2f), new(12, 2.6f, 6), 0x9b978c);
            }
            // Ana halatlar ve askılar. Işıklar halat boyunca iki renge döner.
            var night = Root(lamps, "Köprü ışıkları");
            night.position = g.position;
            int[] neon = { 0xff5b6a, 0xd763ff, 0x6a7dff };
            foreach (int s in new[] { -1, 1 })
            {
                float Cable(float t) => t < 0 ? Mathf.Lerp(Top, Deck, -t / .27f) : t > 1 ? Mathf.Lerp(Top, Deck, (t - 1) / .27f) : Mathf.Lerp(Deck + 2.4f, Top, Mathf.Pow(2 * t - 1, 2));
                Vector3 Hang(float t) { var q = Road(t) + side * s * 3.5f; q.y = Cable(t); return q; }
                var path = new List<Vector3>();
                for (int i = -5; i <= 45; i++) path.Add(Hang(i < 0 ? i * .054f : i > 40 ? 1 + (i - 40) * .054f : i / 40f));
                PlaceKit.Put(b, "Halat", PlaceKit.Tube(path, .17f, 6), Paint(0xa9afb3));
                for (int i = 1; i < 34; i++)
                {
                    var top = Hang(i / 34f);
                    var low = Road(i / 34f) + side * s * 3.5f;
                    if (top.y - low.y > .3f) Line(b, low, top, .07f, 0xa9afb3);
                }
                for (int i = 0; i <= 44; i++) Ball(night, Hang(i / 44f) + Vector3.up * .3f, Vector3.one * .42f, neon[(i / 5 + (s > 0 ? 1 : 0)) % 3], true);
                for (int i = -5; i <= 24; i++) Ball(night, Road(i / 20f) + side * s * 3.7f + Vector3.up * .5f, Vector3.one * .34f, 0xffdca0, true);
                foreach (var foot in new[] { near, far })
                    for (int i = 0; i < 9; i++)
                        Ball(night, foot + side * s * 4.75f + Vector3.up * (4 + i * 4), Vector3.one * .4f, neon[i / 3], true);
            }
            foreach (var foot in new[] { near, far }) Ball(night, foot + Vector3.up * (Top + 1), Vector3.one * .7f, 0xff2a20, true);
        }
    }

    // Kıyıya yakın yerde kıpırdayan, uzağa doğru düzleşen deniz. Rengi göğü yansıtır.
    internal sealed class Sea : MonoBehaviour
    {
        const int Nx = 128, Nz = 45, Inner = 7;     // Inner: Beylerbeyi kıyısına kadar olan sıralar
        const float Half = 230;
        float middle;                                // ağın ortası oyuncuyu izler: kıpırtı hep onun önünde sıktır
        Mesh mesh;
        Vector3[] v, n, rest;
        Material water;
        readonly List<(Transform t, Vector3 at)> afloat = new();

        internal void Init()
        {
            rest = new Vector3[(Nx + 1) * (Nz + 1)];
            for (int j = 0; j <= Nz; j++)
            {
                float z = j <= Inner ? Mathf.Lerp(Bosphorus.Shore - .3f, CityCoast.Upper, (float)j / Inner)
                    : CityCoast.Upper + (Bosphorus.Far - CityCoast.Upper) * Mathf.Pow((float)(j - Inner) / (Nz - Inner), 2);
                for (int i = 0; i <= Nx; i++)
                {
                    float u = 2f * i / Nx - 1;
                    rest[j * (Nx + 1) + i] = new(Half * u * Mathf.Abs(u), 0, z);
                }
            }
            v = (Vector3[])rest.Clone();
            n = new Vector3[rest.Length];
            var t = new int[Nx * Nz * 6];
            for (int j = 0, k = 0; j < Nz; j++)
                for (int i = 0; i < Nx; i++)
                {
                    int a = j * (Nx + 1) + i, b = a + Nx + 1;
                    t[k++] = a; t[k++] = b; t[k++] = b + 1; t[k++] = a; t[k++] = b + 1; t[k++] = a + 1;
                }
            mesh = new Mesh { name = "Deniz" };
            mesh.MarkDynamic();
            Wave(0);
            mesh.triangles = t;
            mesh.bounds = new Bounds(new(0, 0, 60), new(1200, 4, 130));
            var uv = new Vector2[rest.Length];
            var along = new Vector4[rest.Length];
            for (int i = 0; i < rest.Length; i++) (uv[i], along[i]) = (new Vector2(rest[i].x, rest[i].z) / Tile, new Vector4(1, 0, 0, -1));
            mesh.uv = uv;
            mesh.tangents = along;
            water = new Material(Bootstrap.Current.lit);
            water.SetTexture("_BumpMap", Ripples());
            all.RemoveAll(s => !s);
            all.Add(this);
            Dress();
            Vessel(transform, "Su", mesh, water).transform.localPosition = new(0, Bosphorus.Level, 0);
            // Varsayılan gök küpü gece de aydınlıktır; su yalnızca o anki göğü yansıtsın.
            sky = new Cubemap(16, TextureFormat.RGBA32, true) { name = "Deniz göğü", wrapMode = TextureWrapMode.Clamp };
            probe = Root(transform, "Gök yansıması", new(0, 10, 86)).gameObject.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
            probe.size = new(900, 80, 170);
            probe.importance = 10;
            probe.customBakedTexture = sky;
            Tone(new(.05f, .06f, .08f), 0);
        }

        // ---------- Küçük kıpırtılar ----------

        const float Tile = 6.5f;
        static readonly List<Sea> all = new();
        static Texture2D ripples;
        internal static void Apply() { foreach (var s in all) if (s) s.Dress(); }

        void Dress()
        {
            bool on = GraphicsLook.Is(GraphicsLook.Item.Ripple);
            if (on) water.EnableKeyword("_NORMALMAP"); else water.DisableKeyword("_NORMALMAP");
            water.SetFloat("_BumpScale", .5f);
            water.SetFloat("_Smoothness", on ? .88f : .86f);
        }

        // Birbirini kesen, kenarları tutan küçük dalgalar.
        static Texture2D Ripples()
        {
            if (ripples) return ripples;
            const int n = 256;
            var r = new System.Random(4);
            var waves = new (int x, int y, float amp, float at)[26];
            for (int i = 0; i < waves.Length; i++)
            {
                int k = 2 + i / 2;
                float a = (float)r.NextDouble() * 6.283f;
                waves[i] = (Mathf.RoundToInt(Mathf.Cos(a) * k), Mathf.RoundToInt(Mathf.Sin(a) * k), 1f / k, (float)r.NextDouble() * 6.283f);
            }
            var high = new float[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float h = 0;
                    foreach (var w in waves) { float s = Mathf.Sin(6.28319f * (w.x * x + w.y * y) / n + w.at); h += w.amp * (1 - Mathf.Abs(s)) * 2; }
                    high[y * n + x] = h;
                }
            return ripples = Relief.Press(high, n, 1.5f);
        }

        Cubemap sky;
        ReflectionProbe probe;
        Color toned = Color.clear;

        // Suda görünen gök: ufuk açık, tepe koyu; karanlıkta karşı kıyının sıcak ışığı ufka vurur.
        void PaintSky(Color c, float day)
        {
            if (Mathf.Abs(c.r - toned.r) + Mathf.Abs(c.g - toned.g) + Mathf.Abs(c.b - toned.b) < .012f) return;
            toned = c;
            var city = new Color(.27f, .25f, .27f) * (1 - day);
            Color Sky(Vector3 d, bool shore) =>
                (c * Mathf.Lerp(1.12f, .42f, Mathf.Sqrt(Mathf.Clamp01(d.y))) + (shore ? city * Mathf.Exp(-Mathf.Max(0, d.y) * 5) : Color.clear)).linear;
            PlaceKit.FillCube(sky, d => Sky(d, d.z > .35f));
        }

        /// <summary>Suyun rengi gökten gelir: gündüz mavi yeşil, akşam kızıl, gece lacivert.</summary>
        internal void Tone(Color sky, float day)
        {
            PaintSky(sky, day);
            var c = Color.Lerp(new Color(.045f, .10f, .15f), new Color(.10f, .30f, .37f), day);
            water.SetColor("_BaseColor", Color.Lerp(c, sky, .34f));
        }

        /// <summary>Verilen noktada suyun yüksekliği, dünyada.</summary>
        internal float Surface(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            float near = Mathf.Exp(-(p.z - Bosphorus.Shore) / 42 - Mathf.Max(0, Mathf.Abs(p.x - middle) - 30) / 45);
            return transform.TransformPoint(new Vector3(p.x, Bosphorus.Level + Height(p.x, p.z, Time.time, out _, out _) * near, p.z)).y;
        }

        internal void Float(Transform t) => afloat.Add((t, t.localPosition));

        // Dört dalga: yönü (x, z), genliği, hızı.
        static readonly Vector4[] Waves = { new(.34f, .62f, .055f, 1.0f), new(-.9f, 1.15f, .026f, 1.7f), new(1.9f, .8f, .013f, 2.4f), new(-.55f, -2.3f, .010f, 2.9f) };

        static float Height(float x, float z, float time, out float dx, out float dz)
        {
            float y = 0;
            dx = dz = 0;
            foreach (var w in Waves)
            {
                float p = w.x * x + w.y * z + w.w * time, c = w.z * Mathf.Cos(p);
                y += w.z * Mathf.Sin(p);
                dx += c * w.x;
                dz += c * w.y;
            }
            return y;
        }

        void Wave(float time)
        {
            for (int i = 0; i < v.Length; i++)
            {
                var p = rest[i];
                // Uzakta ağ dalgadan seyrektir; dalga orada söner ki yüzey çizgi çizgi görünmesin.
                float near = Mathf.Exp(-(p.z - Bosphorus.Shore) / 42 - Mathf.Max(0, Mathf.Abs(p.x) - 30) / 45);
                p.x += middle;
                // Beylerbeyi kahvehanesinin bodrumu kıyının bu yanındadır: su oraya girmez.
                if (i < Inner * (Nx + 1) && p.x is > -76 and < -46) { p.y = -14; v[i] = p; n[i] = Vector3.up; continue; }
                p.y = Height(p.x, p.z, time, out float dx, out float dz) * near;
                dx *= near;
                dz *= near;
                v[i] = p;
                n[i] = new Vector3(-dx, 1, -dz).normalized;
            }
            mesh.vertices = v;
            mesh.normals = n;
        }

        void Update()
        {
            if (HouseMode.Eye && !CareerMode.AtTable) middle = Mathf.Round(transform.InverseTransformPoint(HouseMode.Eye.transform.position).x / 4) * 4;
            Wave(Time.time);
            water.SetTextureOffset("_BaseMap", new Vector2(middle / Tile + Time.time * .017f % 1, Time.time * .023f % 1));
            foreach (var (t, at) in afloat)
            {
                float y = Height(at.x, at.z, Time.time, out float dx, out float dz);
                t.localPosition = at + Vector3.up * y;
                t.localRotation = Quaternion.Euler(dz * 60, t.localEulerAngles.y, -dx * 60);
            }
        }
    }

    // Şehir hatları vapuru: ağır ağır geçer, ışıkları hep yanar, uzakta siste kaybolur.
    internal sealed class Ferry : MonoBehaviour
    {
        const float Lane = 56, Turn = 172;
        float x = 70;
        int heading = -1;

        internal static void Build(Transform g)
        {
            var f = Root(g, "Vapur").gameObject.AddComponent<Ferry>();
            var t = f.transform;
            var outline = new List<Vector2> { new(-13, -2.1f), new(-10, -2.9f), new(9, -2.9f), new(14.5f, 0), new(9, 2.9f), new(-10, 2.9f), new(-13, 2.1f) };
            PlaceKit.Put(t, "Tekne", PlaceKit.Prism(outline, 1.5f), Paint(0x1b1d22), new(0, .1f, 0));
            var white = PlaceKit.Prism(outline, .35f);
            PlaceKit.Put(t, "Küpeşte", white, Paint(0xf1efe8), new(0, 1.6f, 0));
            Box(t, new(-.6f, 3.1f, 0), new(20, 2.4f, 4.9f), 0xf1efe8);
            Box(t, new(-1.6f, 5.4f, 0), new(17, 2.1f, 4.4f), 0xf1efe8);
            Box(t, new(-.6f, 4.36f, 0), new(21.4f, .14f, 5.5f), 0xd9d4c6);
            Box(t, new(-1.6f, 6.52f, 0), new(18.6f, .14f, 5.1f), 0xd9d4c6);
            Box(t, new(5.2f, 7.4f, 0), new(2.6f, 1.7f, 2.6f), 0xf1efe8);
            Box(t, new(5.2f, 7.55f, 0), new(2.62f, .6f, 2.62f), 0xbfe3ef, true);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 12; i++) Box(t, new(-9.4f + i * 1.6f, 3.2f, s * 2.47f), new(1.05f, .95f, .03f), 0xffe3a6, true);
                for (int i = 0; i < 10; i++) Box(t, new(-8.8f + i * 1.6f, 5.5f, s * 2.22f), new(1.05f, .9f, .03f), 0xffe3a6, true);
            }
            var stack = Disc(t, new(-1.2f, 8.4f, 0), 1.9f, 3.6f, 0xe3b52c);
            stack.localScale = new(1.5f, 1.8f, 2.3f);
            Disc(t, new(-1.2f, 10, 0), 1.9f, .6f, 0x16171a).localScale = new(1.53f, .32f, 2.33f);
            Line(t, new(7.5f, 6.5f, 0), new(7.5f, 12, 0), .12f, 0x6d6a62);
            Ball(t, new(7.5f, 12.1f, 0), Vector3.one * .4f, 0xfff4d8, true);
            Ball(t, new(9, 4.8f, -2.6f), Vector3.one * .3f, 0xff3b30, true);
            Ball(t, new(9, 4.8f, 2.6f), Vector3.one * .3f, 0x35e06a, true);
            f.Place();
        }

        void Place()
        {
            transform.localPosition = new(x, Bosphorus.Level + .06f * Mathf.Sin(Time.time * .7f), Lane + (heading > 0 ? 8 : 0));
            transform.localRotation = Quaternion.Euler(0, heading > 0 ? 0 : 180, .6f * Mathf.Sin(Time.time * .5f));
        }

        void Update()
        {
            x += heading * 2.6f * Time.deltaTime;
            if (Mathf.Abs(x) > Turn) heading = x > 0 ? -1 : 1;
            Place();
        }
    }
}
