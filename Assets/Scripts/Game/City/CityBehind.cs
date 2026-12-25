using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Arka mahalle: sokak cephelerinin ardında kalan blokların içi. Yalnız yüksekten görünür, içine girilmez; bu yüzden
    // evler birkaç yüzeyden ibarettir. Yer kaplayan bir şeyin üstüne ev konmaz.
    internal static partial class CityRoads
    {
        static Material roofA, roofB;

        static void Behind(Transform s)
        {
            Physics.SyncTransforms();
            var r = new System.Random(77);
            Material Roof(int face, int joint) => Lit(Tex(128, (x, y) => Rgb(y % 16 < 2 ? joint : face) * (.9f + .15f * Mathf.Cos(x * Mathf.PI / 8) + .04f * Mathf.Sin(y * 17 + x))));
            if (!roofA) roofA = Roof(0xc05a38, 0x7e3828);
            if (!roofB) roofB = Roof(0xa84a34, 0x6c3024);
            int[] walls = { 0xe2d3b4, 0xcfa98c, 0xb9c6c4, 0xdcc07e, 0xc98f7c };
            float Next(float a, float b) => a + (float)r.NextDouble() * (b - a);

            // Zeminden başka bir şeye değiyorsa yer doludur.
            bool Empty(Vector3 at, float half) =>
                !Physics.CheckBox(s.TransformPoint(at + P(0, 4.2f, 0)), P(half, 3.9f, half), s.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            void House(Vector3 at, bool turn)
            {
                float w = Next(8.4f, 10.6f), d = Next(7.4f, 9), h = r.Next(3) switch { 0 => 5.6f, 1 => 7.2f, _ => 8.8f };
                var g = Group(s, "Arka ev", at, (turn ? 90 : 0) + Next(-5, 5));
                var wall = new Shell();
                var glass = new Shell();
                Vector3 A = P(-w / 2, 0, -d / 2), B = P(w / 2, 0, -d / 2), C = P(w / 2, 0, d / 2), D = P(-w / 2, 0, d / 2), up = P(0, h, 0);
                foreach (var (a, b) in new[] { (B, A), (C, B), (D, C), (A, D) })
                {
                    wall.Quad(a, b, b + up, a + up, 3);
                    var along = (b - a).normalized;
                    var outward = Vector3.Cross(up, b - a).normalized * .03f;
                    float wide = (b - a).magnitude;
                    int n = Mathf.FloorToInt(wide / 2.4f);
                    for (float y = 1.1f; y < h - 1.4f; y += 2.7f)
                        for (int i = 0; i < n; i++)
                        {
                            var o = a + along * ((i + .5f) * wide / n - .5f) + P(0, y, 0) - outward;
                            glass.Quad(o, o + along, o + along + P(0, 1.3f, 0), o + P(0, 1.3f, 0), 1);
                        }
                }
                float x = w / 2 + .5f, z = d / 2 + .5f, ridge = x * .4f, top = h + Next(1.7f, 2.4f);
                var roof = new Shell();
                Vector3 E = P(-x, h, z), F = P(x, h, z), G = P(x, h, -z), H = P(-x, h, -z), l = P(-ridge, top, 0), u = P(ridge, top, 0);
                roof.Slope(E, F, u, l);
                roof.Slope(F, G, u, u);
                roof.Slope(G, H, l, u);
                roof.Slope(H, E, l, l);
                roof.Quad(E, H, G, F, 1);
                Show(g, wall, Plaster(walls[r.Next(walls.Length)]));
                Show(g, roof, r.Next(2) == 0 ? roofA : roofB);
                Show(g, glass, Finish(0x33424e, .6f));
                Box(g, P(ridge + .3f, top - .1f, d * .16f), P(.6f, 1.5f, .6f), 0x8e5a44);
                // Sonraki ev bunun üstüne binmesin.
                Blocker(g, P(0, h / 2, 0), P(w, h, d));
                Physics.SyncTransforms();
            }

            void Crown(Vector3 at)
            {
                float k = Next(2.6f, 4.2f);
                int[] greens = { 0x3d5a2a, 0x4a6a32, 0x35502a, 0x56703a };
                Disc(s, at + P(0, 1.6f, 0), .3f, 3.2f, 0x4a3a2a);
                Ball(s, at + P(0, 3.4f + k * .3f, 0), P(k, k * .85f, k), greens[r.Next(4)]);
                Ball(s, at + P(k * .3f, 3 + k * .2f, k * .22f), P(k * .7f, k * .6f, k * .7f), greens[r.Next(4)]);
            }

            int count = 0;
            foreach (var (x0, x1, z0, z1) in new[] { (-124f, -32f, -28f, 66f), (24f, 116f, -26f, 62f) })
            {
                int row = 0;
                for (float z = z0; z < z1; z += 13, row++)
                    for (float x = x0 + row % 2 * 5; x < x1; x += 13.5f)
                    {
                        var at = W(x + Next(-1, 1), 0, z + Next(-1, 1));
                        if (r.Next(7) != 0 && Empty(at, 5.8f)) { House(at, r.Next(2) == 0); count++; }
                        else if (Empty(at, 2.4f)) Crown(at);
                        var garden = at + P(6.7f, 0, 6.4f);
                        if (r.Next(2) == 0 && Empty(garden, 1.6f)) Crown(garden);
                    }
            }
            if (CareerMode.Volatile) Debug.Log($"OKEY arka mahalle: {count} ev");
        }

        static void Show(Transform g, Shell shell, Material m)
        {
            Put(g, "Arka yüz", shell.Mesh(), m).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Dört köşeli yüzlerden küçük bir örgü; köşeler dışarıdan bakınca saat yönündedir.
        sealed class Shell
        {
            readonly List<Vector3> v = new();
            readonly List<Vector2> uv = new();
            readonly List<int> t = new();

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile)
            {
                int i = v.Count;
                v.AddRange(new[] { a, b, c, d });
                float w = (b - a).magnitude / tile, h = (d - a).magnitude / tile;
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h) });
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            // Çatı yüzü: kiremit sıraları saçağa koşut; mahya noktaları aynıysa yüz üçgendir.
            internal void Slope(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                var along = (b - a).normalized;
                foreach (var p in new[] { a, b, c, d })
                {
                    float x = Vector3.Dot(p - a, along);
                    v.Add(p);
                    uv.Add(new Vector2(x, (p - a - along * x).magnitude) * .58f);
                }
                t.AddRange(new[] { i, i + 1, i + 2 });
                if (c != d) t.AddRange(new[] { i, i + 2, i + 3 });
            }

            internal Mesh Mesh()
            {
                var m = new Mesh { name = "Arka ev" };
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
