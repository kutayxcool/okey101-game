using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Yapraklı ağaç ve çimen: her ağacın sade tacı ve yapraklı tacı birlikte kurulur, ayara göre biri görünür. Taçların malzemeleri
    /// ayrıdır; kaynakla birleşen örgüler de malzemesinden tanınır.
    /// </summary>
    internal static class Greenery
    {
        static readonly int[] plainTones = { 0x3d5a2a, 0x4a6a32, 0x35502a, 0x56703a }, richTones = { 0x5f8f3a, 0x74a344, 0x4c7d35, 0x86b04c };
        static readonly Material[] plain = new Material[4], rich = new Material[4];
        static readonly Mesh[] clumps = new Mesh[3];
        static Material turf;
        static Mesh tuft;
        static bool On => GraphicsLook.Is(GraphicsLook.Item.Leaves);

        static Material Tone(Material[] list, int[] tones, int i)
        {
            if (list[i]) return list[i];
            bool leafy = list == rich;
            // Taç aşağıdan yukarı açılır: gölgede kalan alt yapraklar koyu, tepedekiler güneş sarısı.
            var tex = new Texture2D(32, 64, TextureFormat.RGBA32, true) { name = leafy ? "Yaprak" : "Düz yeşil", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 32; x++)
                {
                    float v = y / 63f, own = .90f + .20f * Relief.Hash(x / 4, 0, 5), g = Mathf.Lerp(.46f, 1, Mathf.SmoothStep(0, 1, v)) * own;
                    tex.SetPixel(x, y, leafy ? new Color(Mathf.Min(1, g * (.88f + .16f * v)), Mathf.Min(1, g), Mathf.Min(1, g * (.98f - .22f * v))) : Color.white);
                }
            tex.Apply(true, true);
            var m = StreetKit.Lit(tex, leafy ? .22f : .19f);
            m.name = tex.name + i;
            m.SetColor("_BaseColor", Rgb(tones[i]));
            return list[i] = m;
        }

        static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>Sade tacın bir topu.</summary>
        internal static void Ball(Transform p, Vector3 at, Vector3 size, int tone) =>
            Shapes.Ball(p, at, size, plainTones[tone]).GetComponent<MeshRenderer>().sharedMaterial = Tone(plain, plainTones, tone);

        /// <summary>Yapraklı taç ve dibindeki ot. h: gövdenin boyu.</summary>
        internal static void Crown(Transform p, Vector3 foot, float h)
        {
            int seed = Mathf.RoundToInt(foot.x * 31 + foot.z * 17);
            var r = new System.Random(seed);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            int tone = r.Next(4);
            void Clump(Vector3 at, float size)
            {
                int k = r.Next(3);
                var t = PlaceKit.Put(p, "Yaprak", clumps[k] ? clumps[k] : clumps[k] = Leaves(k), Tone(rich, richTones, r.Next(3) == 0 ? r.Next(4) : tone), foot + at, r.Next(360));
                t.localScale = new Vector3(size, size * R(.78f, .92f), size);
            }
            float turn = R(0, 360);
            Clump(new Vector3(0, h + 1.35f, 0), R(1.7f, 2.0f));
            for (int i = 0; i < 5; i++) Clump(Quaternion.Euler(0, turn + i * 72 + R(-12, 12), 0) * new Vector3(0, h + R(.55f, .95f), R(.72f, .98f)), R(1.35f, 1.75f));
            for (int i = 0; i < 2; i++) Clump(Quaternion.Euler(0, turn + i * 180 + 36, 0) * new Vector3(0, h + R(1.45f, 1.7f), R(.45f, .7f)), R(1.1f, 1.4f));
            // Kaldırımdaki ağacın toprağı küçüktür; bahçedekinin çevresi otludur.
            bool walk = foot.y > .05f;
            if (!tuft) tuft = Blades();
            for (int i = 0, n = walk ? 4 : 14; i < n; i++)
            {
                var d = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * (walk ? R(.22f, .42f) : R(.25f, 2.1f));
                PlaceKit.Put(p, "Ot", tuft, Turf(), foot + d + Vector3.up * .012f, r.Next(360)).localScale = Vector3.one * R(.75f, walk ? 1.0f : 1.35f);
            }
        }

        // Birim topun üstüne dizilmiş yapraklar. Işık yaprağın değil tacın yüzüne göre düşer: gölge yumuşak, taç dolgun görünür.
        static Mesh Leaves(int kind)
        {
            var r = new System.Random(40 + kind);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            const int Up = 7, Round = 10;
            for (int j = 0; j <= Up; j++)
                for (int i = 0; i <= Round; i++)
                {
                    float a = i * 2 * Mathf.PI / Round, b = Mathf.PI * j / Up;
                    var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                    v.Add(d * .39f);
                    n.Add(d);
                    u.Add(new Vector2(.1f, .05f + .45f * (d.y * .5f + .5f)));
                    if (j == Up || i == Round) continue;
                    int k = j * (Round + 1) + i;
                    t.AddRange(new[] { k, k + Round + 1, k + 1, k + 1, k + Round + 1, k + Round + 2 });
                }
            const int Count = 150;
            for (int i = 0; i < Count; i++)
            {
                float y = 1 - 2 * (i + .5f) / Count, a = i * 2.39996f + kind;
                var d = new Vector3(Mathf.Sqrt(1 - y * y) * Mathf.Cos(a), y, Mathf.Sqrt(1 - y * y) * Mathf.Sin(a));
                var side = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized;
                var along = (d * R(.35f, .75f) + Quaternion.AngleAxis(R(0, 360), d) * side + Vector3.down * .25f).normalized;
                var wide = Vector3.Cross(along, d).normalized * R(.050f, .070f);
                float len = R(.17f, .25f);
                var root = d * R(.36f, .42f);
                int k = v.Count;
                v.AddRange(new[] { root, root + along * (len * .45f) + wide + d * .015f, root + along * len, root + along * (len * .45f) - wide + d * .015f });
                float tint = R(.02f, .98f), high = Mathf.Clamp01(d.y * .42f + .56f + R(-.08f, .08f));
                var light = (d + Vector3.up * .3f).normalized;
                for (int q = 0; q < 4; q++)
                {
                    n.Add(light);
                    u.Add(new Vector2(tint, Mathf.Clamp(high + (q == 2 ? .08f : q == 0 ? -.14f : 0), .02f, .98f)));
                }
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            return Made("Yaprak kümesi", v, n, u, t);
        }

        static Material Turf()
        {
            if (turf) return turf;
            // Sol dörtte üç ot, sağda çiçek renkleri: beyaz, sarı, gelincik, mor.
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Ot", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var flowers = new[] { new Color(.97f, .95f, .88f), new Color(.98f, .80f, .25f), new Color(.86f, .24f, .16f), new Color(.62f, .44f, .82f) };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float v = y / 31f;
                    tex.SetPixel(x, y, x < 24 ? Color.Lerp(new Color(.17f, .27f, .10f), new Color(.56f, .72f, .28f), v) * (.92f + .16f * Relief.Hash(x / 4, 1, 3)) : flowers[y / 8]);
                }
            tex.Apply(false, true);
            turf = StreetKit.Lit(tex, .12f);
            turf.name = "Ot";
            return turf;
        }

        // Bir tutam ot ve arasında iki küçük çiçek.
        static Mesh Blades()
        {
            var r = new System.Random(9);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var u = new List<Vector2>();
            var t = new List<int>();
            void Tri(int a, int b, int c) => t.AddRange(new[] { a, b, c, a, c, b });
            for (int i = 0; i < 17; i++)
            {
                float a = R(0, 6.28f), far = R(0, .15f), high = R(.13f, .27f), tint = R(.03f, .70f);
                var at = new Vector3(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far);
                var lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(.03f, .11f);
                var wide = Quaternion.Euler(0, R(0, 180), 0) * Vector3.right * R(.010f, .016f);
                int k = v.Count;
                v.AddRange(new[] { at - wide, at + wide, at + lean * .35f + Vector3.up * (high * .6f) - wide * .7f, at + lean * .35f + Vector3.up * (high * .6f) + wide * .7f, at + lean + Vector3.up * high });
                foreach (float w in new[] { 0, 0, .6f, .6f, 1 }) { n.Add(Vector3.up); u.Add(new Vector2(tint, .03f + .94f * w)); }
                Tri(k, k + 2, k + 1);
                Tri(k + 1, k + 2, k + 3);
                Tri(k + 2, k + 4, k + 3);
            }
            for (int i = 0; i < 2; i++)
            {
                var top = new Vector3(R(-.12f, .12f), R(.19f, .25f), R(-.12f, .12f));
                var hue = new Vector2(.88f, (r.Next(4) + .5f) / 4);
                int k = v.Count;
                v.Add(top + Vector3.up * .006f);
                n.Add(Vector3.up);
                u.Add(new Vector2(.88f, .375f));
                for (int q = 0; q < 10; q++)
                {
                    float a = q * .6283f, d = q % 2 == 0 ? .032f : .017f;
                    v.Add(top + new Vector3(Mathf.Cos(a) * d, q % 2 == 0 ? .010f : 0, Mathf.Sin(a) * d));
                    n.Add(Vector3.up);
                    u.Add(hue);
                }
                for (int q = 0; q < 10; q++) Tri(k, k + 1 + q, k + 1 + (q + 1) % 10);
            }
            return Made("Ot tutamı", v, n, u, t);
        }

        static Mesh Made(string name, List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, u);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Taç ya da ot örgüsüyse ayara göre açar, kapatır.</summary>
        internal static void Note(MeshRenderer r)
        {
            var m = r.sharedMaterial;
            if (!m) return;
            if (m == turf || System.Array.IndexOf(rich, m) >= 0) r.enabled = On;
            else if (System.Array.IndexOf(plain, m) >= 0) r.enabled = !On;
        }

        internal static void Apply()
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Note(r);
        }
    }

    /// <summary>Sokak lambasının çevresindeki hale ve aşağı inen ışık konisi. Lambalarla birlikte yanar, ayarla kapanır.</summary>
    internal static class LampHalo
    {
        static readonly List<GameObject> all = new();
        static Material halo, beam;
        static Mesh cone;
        static bool On => GraphicsLook.Is(GraphicsLook.Item.Halo);

        /// <summary>at: ampulün yeri, lights uzayında.</summary>
        internal static void Add(Transform lights, Vector3 at)
        {
            if (!halo)
            {
                var shader = Resources.Load<Shader>("Shaders/Huzme");
                halo = new Material(shader) { name = "Hale", color = new Color(1, .70f, .38f, .30f) };
                beam = new Material(shader) { name = "Lamba konisi", color = new Color(1, .74f, .44f, 1) };
            }
            if (!cone) cone = Fener.Cone(5.4f, .16f, 2.1f, .13f);
            var g = Root(lights, "Lamba halesi", at);
            foreach (float d in new[] { .5f, 1.15f }) Shapes.Ball(g, Vector3.zero, Vector3.one * d, 0xffffff).GetComponent<MeshRenderer>().sharedMaterial = halo;
            var c = PlaceKit.Put(g, "Koni", cone, beam);
            c.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (var o in g.GetComponentsInChildren<Collider>()) Object.Destroy(o);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            all.RemoveAll(o => !o);
            all.Add(g.gameObject);
            g.gameObject.SetActive(On);
        }

        internal static void Apply()
        {
            all.RemoveAll(o => !o);
            foreach (var g in all) g.SetActive(On);
        }
    }
}
