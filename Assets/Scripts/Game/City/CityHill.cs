using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// Eski Yokuş: iç halkanın ortasındaki tepe. Çınaraltı Caddesi'nden arnavut kaldırımlı yokuş, Bahçe Sokağı'ndan Kırk Merdiven,
    /// Bizim Sokak'tan Sahaf Yokuşu çıkar; üçü de tepeyi dolanan Halka Sokağı'nı keser ve üstteki meydanda birleşir.
    /// Tepenin uzayında kurulur: ortası meydanın ortası, y=0 yol yüzeyi, +Z kuzey. Araçla girilmez.
    /// </summary>
    internal static partial class CityHill
    {
        internal const float X = RichCity.HillX, Z = RichCity.HillZ;                          // tepenin ortası, evin kökünün uzayında
        internal const float Top = 9.5f, Ledge = 3;                         // meydanın ve halka sokağın yüksekliği
        const float A = 13, B = 11, RingIn = 17.8f, RingOut = 22.2f, Foot = 29.5f, Walk = .12f;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        /// <summary>Tepedeki nokta, evin kökünün uzayında; y yolun yüzeyinden ölçülür.</summary>
        internal static Vector3 There(float x, float y, float z) => new(X + x, Apartman.StreetY + y, Z + z);
        static CareerState S => CareerMode.State;

        // ---------- Arazinin biçimi ----------

        /// <summary>Meydanın kenarından uzaklık; içinde 0.</summary>
        static float Off(float x, float z) => new Vector2(Mathf.Max(0, Mathf.Abs(x) - A), Mathf.Max(0, Mathf.Abs(z) - B)).magnitude;
        /// <summary>Haritadaki noktada toprağın ya da yolun yaklaşık yüksekliği (sokaktan).</summary>
        internal static float High(float x, float z)
        {
            x -= X; z -= Z;
            foreach (var c in climbs) if (c.Holds(x, z, 0) && Off(x, z) > 0) return c.Level((x - c.From.x) * c.Dir.x + (z - c.From.y) * c.Dir.y) + Walk;
            return Land(Off(x, z)) + Walk;
        }
        static float Land(float d) => d < RingIn ? Mathf.Lerp(Top, Ledge, d / RingIn) : d < RingOut ? Ledge : Mathf.Lerp(Ledge, 0, (d - RingOut) / (Foot - RingOut));

        // Meydandan sokağa inen yol: başladığı yer, yönü, yarı eni, boyu, düze indiği yer ve iki yanındaki duvarın bittiği yer.
        readonly struct Climb
        {
            public readonly Vector2 From, Dir;
            public readonly float Half, End, Low, WallL, WallR;
            public readonly bool Steps;
            public Climb(float x, float z, float dx, float dz, float half, float end, float low, float left, float right, bool steps = false)
            { From = new(x, z); Dir = new(dx, dz); Half = half; End = end; Low = low; WallL = left; WallR = right; Steps = steps; }
            public float Level(float d) => d <= RingOut ? Land(d) : Mathf.Lerp(Ledge, 0, (d - RingOut) / (Low - RingOut));
            /// <summary>Yolun d metresinde, ortadan side kadar solda (eksi) ya da sağda.</summary>
            public Vector3 At(float d, float side, float up = 0) => new(From.x + Dir.x * d + Dir.y * side, Level(d) + up, From.y + Dir.y * d - Dir.x * side);
            public bool Holds(float x, float z, float pad)
            {
                float d = (x - From.x) * Dir.x + (z - From.y) * Dir.y, side = (x - From.x) * Dir.y - (z - From.y) * Dir.x;
                return d > -.5f && d < End && Mathf.Abs(side) < Half + pad;
            }
        }
        static readonly Climb[] climbs =
        {
            new(0, -B, 0, -1, 2.5f, 41, 34, 32, 32),
            new(-A, 4, -1, 0, 2, 41.5f, 37, 31.5f, 31.5f, true),
            new(A, 4, 1, 0, 2, 43.5f, 40, 33.5f, 43.4f)
        };

        // Ev: ön cephesinin ortası, baktığı yön, eni, derinliği, katı.
        readonly struct Lot
        {
            public readonly float X, Z, Yaw, Wide, Deep;
            public readonly int Floors;
            public Lot(float x, float z, float yaw, float wide, float deep, int floors) { X = x; Z = z; Yaw = yaw; Wide = wide; Deep = deep; Floors = floors; }
            public bool Holds(float x, float z, float pad)
            {
                float s = Mathf.Sin(Yaw * Mathf.Deg2Rad), c = Mathf.Cos(Yaw * Mathf.Deg2Rad), dx = x - X, dz = z - Z;
                float lx = dx * c - dz * s, lz = dx * s + dz * c;
                return Mathf.Abs(lx) < Wide / 2 + pad && lz < pad && lz > -Deep - pad;
            }
        }

        static List<Lot> lots;
        static List<Lot> Plan
        {
            get
            {
                if (lots != null) return lots;
                lots = new List<Lot>();
                const float In = RingIn - .3f, Out = RingOut + .3f;
                foreach (int s in new[] { -1, 1 })
                {
                    float back = s > 0 ? 6.6f : 7;
                    // Güney: yokuşun iki yanı.
                    lots.Add(new(s * 7.2f, -B - In, 180, 9, 7, s > 0 ? 3 : 2));
                    lots.Add(new(s * 7.4f, -B - Out, 0, 9.2f, 7, s > 0 ? 2 : 3));
                    // Batı ve doğu: merdivenin ve Sahaf Yokuşu'nun iki yanı.
                    foreach (var (z, wide, floors) in new[] { (-10.5f, 6f, 2), (-2.75f, 9f, 3), (10, 7.4f, 2) }) lots.Add(new(s * (A + In), z, s * 90, wide, 7, floors));
                    foreach (var (z, wide, floors) in new[] { (-11.2f, 6.4f, 3), (-3, 9f, 2), (10.4f, 8f, 3) }) lots.Add(new(s * (A + Out), z, -s * 90, wide, back, floors));
                    // Kuzey alçak kalır: meydandan Boğaz görünür.
                    lots.Add(new(s * 8.6f, B + In, 0, 8, 7, 2));
                    foreach (int k in new[] { -1, 1 })
                    {
                        foreach (float a in new[] { 22.5f, 67.5f }) Corner(s, k, a, In, 7.8f, 7, k > 0 ? 2 : a < 45 ? 2 : 3, true);
                        foreach (float a in new[] { 24f, 66f }) Corner(s, k, a, Out, 9, 7, k > 0 ? 2 : a < 45 ? 3 : 2, false);
                    }
                }
                foreach (float x in new[] { -9, 0, 9 }) lots.Add(new(x, B + Out, 180, 8.6f, 7, 2));
                return lots;

                void Corner(int s, int k, float angle, float r, float wide, float deep, int floors, bool inner)
                {
                    float dx = s * Mathf.Sin(angle * Mathf.Deg2Rad), dz = k * Mathf.Cos(angle * Mathf.Deg2Rad), yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    lots.Add(new(s * A + dx * r, k * B + dz * r, inner ? yaw : yaw + 180, wide, deep, floors));
                }
            }
        }

        // Dükkânlar: meydana bakan dört cephe.
        static readonly (float x, float z, float yaw)[] shops = { (8.5f, -B, 0), (-8.5f, -B, 0), (-A, -4.5f, 90), (A, -4.5f, -90) };
        static bool Built(float x, float z, float pad)
        {
            foreach (var l in Plan) if (l.Holds(x, z, pad)) return true;
            foreach (var (sx, sz, yaw) in shops) if (new Lot(sx, sz, yaw, 7, 7, 2).Holds(x, z, pad)) return true;
            return Mathf.Abs(x - TowerX) < 3 + pad && Mathf.Abs(z - TowerZ) < 3 + pad;
        }
        static bool Path(float x, float z, float pad)
        {
            float d = Off(x, z);
            if (d > RingIn - pad && d < RingOut + pad) return true;
            foreach (var c in climbs) if (c.Holds(x, z, pad)) return true;
            return false;
        }

        internal static bool Over(Vector3 at)
        {
            float x = at.x - X, z = at.z - Z;
            if (Mathf.Abs(x) < 44 && z > -43 && z < 43) return true;
            foreach (var c in climbs) if (c.Holds(x, z, .3f) && (c.From.x == 0 ? z > -50 : Mathf.Abs(x) < 52)) return true;
            return false;
        }
        internal static bool Indoors(Vector3 at)
        {
            float x = at.x - X, z = at.z - Z, y = at.y - Apartman.StreetY - Top;
            if (y < -1 || y > 3.6f) return false;
            foreach (var (sx, sz, yaw) in shops) if (new Lot(sx, sz, yaw, 7, 7, 2).Holds(x, z, 0)) return true;
            return false;
        }

        // ---------- Kuruluş ----------

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner runner)
        {
            var at = P(X - StreetBuilder.Offset.x, 0, Z);
            var s = Group(statik, "Eski Yokuş", at);
            var night = Group(lamps, "Yokuş ışıkları", at);
            var live = Group(root, "Eski Yokuş canlı", at);
            var lit = Group(live, "İç ışıklar", default);
            var r = new System.Random(1571);

            Earth(s);
            Streets(s, night, r);
            int look = 0;
            foreach (var l in Plan) OldHouse(s, night, P(l.X, Land(Off(l.X, l.Z)) + Walk, l.Z), l.Yaw, l.Wide, l.Deep, l.Floors, look++ * 5 % 6, r);
            Walls(s, r);
            Summit(s, night, P(0, Top + Walk, 0), r);
            for (int k = 0; k < 4; k++) Shop(s, night, lit, k, P(shops[k].x, Top + Walk, shops[k].z), shops[k].yaw, r);
            Tower(s, night, lit, live);
            foreach (int k in new[] { -1, 1 }) CityScope.Attach(live, P(k * 2.23f, Top + Walk, 9.65f));
            Green(s, r);
            Mouths(s, night);
            Keepers(live, runner);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
        }

        static Transform Sheet(Transform s, string name, List<Vector3> v, List<Vector2> uv, List<int> t, Material m, bool shown = true)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var g = Group(s, name, default);
            g.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            if (!shown) return g;
            g.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        // Yolların altındaki ve evlerin arasındaki çimenli toprak.
        static void Earth(Transform s)
        {
            const float x0 = -44.4f, x1 = 42.4f, z0 = -42.6f, z1 = 42.9f;
            int nx = Mathf.RoundToInt(x1 - x0), nz = Mathf.RoundToInt(z1 - z0);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz), d = Off(x, z);
                    v.Add(P(x, Land(d) - .04f - (d < .5f ? .2f : 0), z));
                    uv.Add(new(x / 3, z / 3));
                    if (i == nx || j == nz) continue;
                    int a = j * (nx + 1) + i;
                    t.AddRange(new[] { a, a + nx + 1, a + nx + 2, a, a + nx + 2, a + 1 });
                }
            Sheet(s, "Tepe", v, uv, t, CityRoads.Lawn2);
        }

        // Boydan boya şerit: soldaki ve sağdaki kenar noktaları.
        static Transform Ribbon(Transform s, string name, IReadOnlyList<Vector3> left, IReadOnlyList<Vector3> right, Material m, float tile, bool shown = true)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            float run = 0;
            for (int i = 0; i < left.Count; i++)
            {
                if (i > 0) run += (((left[i] + right[i]) - (left[i - 1] + right[i - 1])) / 2).magnitude;
                v.Add(left[i]); v.Add(right[i]);
                uv.Add(new(0, run / tile)); uv.Add(new((right[i] - left[i]).magnitude / tile, run / tile));
                if (i == 0) continue;
                int a = i * 2 - 2;
                t.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
            }
            return Sheet(s, name, v, uv, t, m, shown);
        }

        // Halkanın çevresi: köşeleri yuvarlak dikdörtgen, meydandan d uzakta; t 0–1, saat yönünde.
        static (Vector3 at, Vector2 dir) Around(float d, float t)
        {
            float arc = Mathf.PI * RingOut / 2, side = 2 * A, end = 2 * B, all = 2 * (side + end) + 4 * arc, at = Mathf.Repeat(t, 1) * all;
            for (int q = 0; q < 4; q++)
            {
                // Sırayla kuzey, doğu, güney, batı kenarı ve ardındaki köşe.
                Vector2 dir = q switch { 0 => new(0, 1), 1 => new(1, 0), 2 => new(0, -1), _ => new(-1, 0) }, go = new(dir.y, -dir.x);
                float len = q % 2 == 0 ? side : end;
                var corner = new Vector2(dir.x * A, dir.y * B) + go * len / 2;
                if (at < len) { var p = new Vector2(dir.x * A, dir.y * B) + go * (at - len / 2) + dir * d; return (P(p.x, Land(d), p.y), dir); }
                at -= len;
                if (at < arc)
                {
                    float a = at / arc * Mathf.PI / 2;
                    var o = dir * Mathf.Cos(a) + go * Mathf.Sin(a);
                    var p = corner + o * d;
                    return (P(p.x, Land(d), p.y), o);
                }
                at -= arc;
            }
            return (P(0, Land(d), B + d), new(0, 1));
        }
        static float Round => 4 * (A + B) + 2 * Mathf.PI * RingOut;

        static void Streets(Transform s, Transform night, System.Random r)
        {
            // Halka Sokağı: düz ve taş döşeli, iki yanında ince oluk.
            var left = new List<Vector3>();
            var right = new List<Vector3>();
            var gutter = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            int n = Mathf.CeilToInt(Round / 1.1f);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                left.Add(Around(RingOut, t).at + P(0, Walk, 0));
                right.Add(Around(RingIn, t).at + P(0, Walk, 0));
                gutter[0].Add(Around(RingOut, t).at + P(0, Walk + .008f, 0)); gutter[1].Add(Around(RingOut - .34f, t).at + P(0, Walk + .008f, 0));
                gutter[2].Add(Around(RingIn + .34f, t).at + P(0, Walk + .008f, 0)); gutter[3].Add(Around(RingIn, t).at + P(0, Walk + .008f, 0));
            }
            Ribbon(s, "Halka Sokağı", left, right, Meydan.Setts, 1.7f);
            Ribbon(s, "Oluk", gutter[0], gutter[1], Meydan.Flags, 2);
            Ribbon(s, "Oluk", gutter[2], gutter[3], Meydan.Flags, 2);

            foreach (var c in climbs)
            {
                foreach (var (a, b) in new[] { (0f, RingIn), (RingOut, c.End) })
                {
                    bool steps = c.Steps && a == 0;
                    left.Clear(); right.Clear();
                    int k = Mathf.CeilToInt((b - a) / .9f);
                    for (int i = 0; i <= k; i++)
                    {
                        // İnerken sol, tepeden bakana göre yolun solu.
                        float d = Mathf.Lerp(a, b, i / (float)k);
                        left.Add(c.At(d, -c.Half, Walk)); right.Add(c.At(d, c.Half, Walk));
                    }
                    Ribbon(s, "Yokuş", left, right, Meydan.Setts, 1.7f, !steps);
                    if (!steps) continue;
                    // Kırk basamak: üstü döşeme taşı, burnu açık renk. Yürünen yüzey altındaki düz eğimdir.
                    const int Count = 40;
                    float tread = RingIn / Count;
                    for (int i = 0; i < Count; i++)
                    {
                        float d = (i + .5f) * tread;
                        var p = c.At(d, 0, Walk);
                        Slab(s, p - P(0, .24f, 0), P(tread + .02f, .48f, c.Half * 2), Meydan.Flags, 2, false, "Basamak");
                        Box(s, p + P(-tread / 2 + .02f, -.028f, 0), P(.07f, .066f, c.Half * 2 - .04f), 0xd8cdb4);
                    }
                    // Tırabzan: güney duvarının dibinde.
                    Vector3 last = default;
                    for (int i = 0; i <= 8; i++)
                    {
                        var p = c.At(Mathf.Lerp(.3f, RingIn - .3f, i / 8f), -c.Half + .22f, Walk);
                        Line(s, p, p + P(0, .95f, 0), .045f, 0x26282a);
                        Ball(s, p + P(0, .99f, 0), Vector3.one * .09f, 0xc89a3c);
                        if (i > 0) Line(s, last + P(0, .92f, 0), p + P(0, .92f, 0), .05f, 0x26282a);
                        last = p;
                    }
                }
            }

            // Meydanın döşemesi ve kenar taşı.
            Slab(s, P(0, Top + Walk - .2f, 0), P(2 * A, .4f, 2 * B), Meydan.Setts, 1.7f, true, "Yokuş Meydanı");
            foreach (int k in new[] { -1, 1 })
            {
                Slab(s, P(k * (A - .25f), Top + Walk + .003f, 0), P(.5f, .012f, 2 * B), Meydan.Flags, 2, false, "Kenar taşı");
                Slab(s, P(0, Top + Walk + .003f, k * (B - .25f)), P(2 * A - 1, .012f, .5f), Meydan.Flags, 2, false, "Kenar taşı");
            }

            // Lambalar: halkanın dışında sekiz, yokuşlarda birer çift.
            foreach (var (x, z, yaw) in new[] { (13.4f, -B - 21.9f, 270f), (-13.4f, -B - 21.9f, 270f), (-A - 21.9f, -7.7f, 0f), (A + 21.9f, -7.7f, 180f), (-A - 21.9f, 14.7f, 0f), (A + 21.9f, 14.7f, 180f), (-4.5f, B + 21.9f, 90f), (13.6f, B + 21.9f, 90f) })
                StreetLamp(s, night, P(x, Ledge + Walk, z), yaw, false);
            foreach (var (k, d, side) in new[] { (0, 8.6f, 2.25f), (0, 30f, -2.25f), (1, 8.5f, 1.75f), (2, 8.5f, -1.75f), (2, 30.5f, 1.75f) })
            {
                var p = climbs[k].At(d, side, Walk);
                float yaw = k == 0 ? side > 0 ? 0 : 180 : climbs[k].Dir.x * side > 0 ? 270 : 90;
                StreetLamp(s, night, p, yaw, false);
            }
            // Yokuşun üstünde çamaşır ipleri.
            foreach (var (k, d) in new[] { (0, 13.5f), (0, 25.5f), (2, 25.6f) })
            {
                var c = climbs[k];
                var g = Group(s, "İp", c.At(d, -c.Half, 0), k == 0 ? 180 : 90);
                CityRoads.Washing(g, P(0, .8f, 0), c.Half * 2, r);
            }
        }

        // Yolların kenarında, evin olmadığı yerde bahçe duvarı.
        static void Walls(Transform s, System.Random r)
        {
            var coat = Plaster(0xb8a88e);
            void Piece(Vector3 a, Vector3 b, Vector2 outward, float high, float skirt = 1.7f)
            {
                var m = (a + b) / 2 + P(outward.x, 0, outward.y) * .16f;
                if (Built(m.x + outward.x * .3f, m.z + outward.y * .3f, .02f)) return;
                float top = Mathf.Max(a.y, b.y) + high, low = Mathf.Min(a.y, b.y) - skirt, len = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                var g = Group(s, "Bahçe duvarı", P(m.x, 0, m.z), Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg);
                Slab(g, P(0, (top + low) / 2, 0), P(len + .05f, top - low, .3f), coat, 2.2f, true, "Bahçe duvarı");
                Box(g, P(0, top + .045f, 0), P(len + .07f, .09f, .44f), 0xa85a3c);
                Blocker(g, P(0, top + .8f, 0), P(len + .05f, 1.6f, .3f));
                if (r.Next(6) != 0) return;
                // Duvardan taşan sarmaşık.
                for (int i = 0; i < 14; i++)
                {
                    float v = (float)r.NextDouble(), size = .13f + .09f * (float)r.NextDouble();
                    var leaf = Box(g, P(((float)r.NextDouble() - .5f) * len, top + .06f - v * v * high * .8f, -.17f - .05f * (float)r.NextDouble()), P(size, size, .018f), new[] { 0x3f6e34, 0x4f843e, 0x5f984a }[r.Next(3)]);
                    leaf.localEulerAngles = P(10, 0, 30 + 30 * (float)r.NextDouble());
                }
            }
            int n = Mathf.CeilToInt(Round / 1.25f);
            for (int i = 0; i < n; i++)
                foreach (bool inner in new[] { true, false })
                {
                    float d = inner ? RingIn : RingOut;
                    var (a, o) = Around(d, i / (float)n);
                    var (b, _) = Around(d, (i + 1f) / n);
                    var m = (a + b) / 2;
                    bool mouth = false;
                    foreach (var c in climbs) mouth |= c.Holds(m.x, m.z, .1f);
                    if (!mouth) Piece(a + P(0, Walk, 0), b + P(0, Walk, 0), inner ? -o : o, inner ? 1.7f : 1.15f, inner ? .3f : 1.7f);
                }
            foreach (var c in climbs)
                foreach (int side in new[] { -1, 1 })
                    foreach (var (a, b) in new[] { (.1f, RingIn), (RingOut, side < 0 ? c.WallL : c.WallR) })
                    {
                        int k = Mathf.CeilToInt((b - a) / 1.25f);
                        for (int i = 0; i < k; i++)
                            Piece(c.At(Mathf.Lerp(a, b, i / (float)k), side * c.Half, Walk), c.At(Mathf.Lerp(a, b, (i + 1f) / k), side * c.Half, Walk), new Vector2(c.Dir.y, -c.Dir.x) * side, 1.35f);
                    }
            // Meydanın üç kenarı; kuzeyde seyir terasının korkuluğu vardır.
            void Rim(Vector2 a, Vector2 b, Vector2 o)
            {
                int k = Mathf.CeilToInt((b - a).magnitude / 1.1f);
                for (int i = 0; i < k; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)k), q = Vector2.Lerp(a, b, (i + 1f) / k), m = (p + q) / 2 + o * .4f;
                    bool mouth = false;
                    foreach (var c in climbs) mouth |= c.Holds(m.x, m.y, .02f);
                    if (!mouth) Piece(P(p.x, Top + Walk, p.y), P(q.x, Top + Walk, q.y), o, 1.05f, 1.2f);
                }
            }
            Rim(new(-A, -B), new(A, -B), new(0, -1));
            Rim(new(-A, B), new(-A, -B), new(-1, 0));
            Rim(new(A, -B), new(A, B), new(1, 0));
        }

        // Evlerin arasındaki bahçeler: ağaçlar ve çalılar.
        static void Green(Transform s, System.Random r)
        {
            int trees = 0;
            for (int i = 0; i < 900 && trees < 24; i++)
            {
                float x = Mathf.Lerp(-42, 40, (float)r.NextDouble()), z = Mathf.Lerp(-40, 41, (float)r.NextDouble());
                bool view = z > B && Mathf.Abs(x) < 26;             // terasın önü açık kalır
                if (Off(x, z) < 1.5f || Built(x, z, 1.5f) || Path(x, z, 1.3f)) continue;
                float y = Land(Off(x, z)) - .06f;
                if (!view && r.Next(3) != 0) { Tree(s, P(x, y, z), r); trees++; }
                else for (int k = 0; k < 3; k++) Ball(s, P(x + .5f * k - .5f, y + .28f, z + .3f * (k % 2)), Vector3.one * (.7f + .3f * (float)r.NextDouble()), k == 1 ? 0x5a8c46 : 0x4a7a3c);
            }
        }

        // Üç ağız: demir takta adı yazılıdır; dubalar araçları durdurur.
        static void Mouths(Transform s, Transform night)
        {
            foreach (var (k, name) in new[] { (0, "ESKİ YOKUŞ"), (1, "KIRK MERDİVEN"), (2, "SAHAF YOKUŞU") })
            {
                var c = climbs[k];
                var g = Group(s, "Yokuş takı", c.At(c.End - .9f, 0, Walk), Mathf.Atan2(c.Dir.x, c.Dir.y) * Mathf.Rad2Deg);
                float h = c.Half - .12f;
                foreach (int side in new[] { -1, 1 })
                {
                    Line(g, P(side * h, 0, 0), P(side * h, 3.1f, 0), .09f, 0x24282a);
                    Disc(g, P(side * h, .15f, 0), .22f, .30f, 0x24282a);
                    Ball(g, P(side * h, 3.18f, 0), Vector3.one * .17f, 0xc89a3c);
                    Line(g, P(side * h, 2.3f, 0), P(side * (h - .55f), 3.05f, 0), .035f, 0x24282a);
                }
                Vector3 Bow(float t) => P(Mathf.Lerp(-h, h, t), 3.1f + .62f * Mathf.Sin(t * Mathf.PI), 0);
                for (int i = 0; i < 12; i++) Line(g, Bow(i / 12f), Bow((i + 1) / 12f), .06f, 0x24282a);
                Line(g, P(-h, 3.06f, 0), P(h, 3.06f, 0), .05f, 0x24282a);
                float wide = Mathf.Min(2 * h - .5f, 3.1f);
                Soft(g, P(0, 3.34f, 0), P(wide, .46f, .06f), .02f, Finish(0x1c4a8a, .5f));
                foreach (int side in new[] { 0, 180 })
                {
                    var f = Group(g, "Yüz", P(0, 3.34f, 0), side);
                    Sign(f, name, P(0, 0, .036f), k == 0 ? .30f : .24f, Color.white, 180);
                }
                foreach (float x in new[] { -.5f, .5f }) { Disc(g, P(x * c.Half * .8f, .42f, .3f), .20f, .84f, 0x4a4e50); Disc(g, P(x * c.Half * .8f, .72f, .3f), .205f, .10f, 0xe8d8a0); Blocker(g, P(x * c.Half * .8f, .5f, .3f), P(.2f, 1, .2f)); }
                Lamp(night, g.localPosition + P(0, 2.9f, 0), 4, Rgb(0xffcf8a), 8);
            }
        }

        // ---------- Esnaf ----------

        static void Keepers(Transform live, CareerRunner runner)
        {
            var ui = runner.Ui;
            void Keeper(int shop, string name, int style, int outfit, int hair, string prompt, System.Action<Bystander> talk, float aside = 0)
            {
                var g = Group(live, name + " yeri", P(shops[shop].x, Top + Walk, shops[shop].z), shops[shop].yaw);
                var who = Stand(g, name, P(aside, .02f, -5.9f), 0, style, outfit, 2, hair);
                if (!who) return;
                var act = who.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = prompt;
                act.Use = () => { who.Speak(3.5f); talk(who); };
            }
            Keeper(0, "Fırıncı Emine", 2, 3, 1, "Fırıncı Emine'yle konuş", _ => ui.CounterPage("Taş Fırın", "Taş fırın sabah dörtte yanar. Aldığın çantana girer.", Dishes.Bakery, pack: true), .55f);
            Keeper(1, "Berber Rıfat", 1, 1, 0, "Berber Rıfat'la konuş", who => Barber(runner, who));
            Keeper(2, "Turşucu Nuri", 3, 4, 0, "Turşucu Nuri'yle konuş", _ => ui.CounterPage("Turşucu Nuri", "Limonla mı kurulur, sirkeyle mi? Önce tat, sonra karar ver.", Dishes.Pickles, pack: true));
            Keeper(3, "Sahaf Münir", 0, 4, 0, "Sahaf Münir'le konuş", _ => ui.BookPage());
        }

        static readonly string[] chairs =
        {
            "Berber koltuğunda herkes konuşur, ben yalnız makası şakırdatırım.", "Kırk Merdiven'i sayanlar olmuş: otuz dokuz diyen de var, kırk bir diyen de.",
            "Siyah İnci'nin adamı geçen gün tıraşa geldi. Bahşiş bırakmadı, iyiye işaret değil.", "Bu tepeden bütün mahalle görünür. Kim kime borçlu, o bile."
        };

        static void Barber(CareerRunner runner, Bystander who)
        {
            var ui = runner.Ui;
            System.Func<Vector3> face = () => who.transform.position + Vector3.up * 1.55f;
            string sky = CitySkies.Of(S.Data.day + 1) switch
            {
                CitySkies.Kind.Rain => "Dizim sızlıyor: yarın yağmur var, şemsiyeni al.", CitySkies.Kind.Fog => "Yarın sabah sis çöker, motoru yavaş sür.",
                CitySkies.Kind.Cloudy => "Yarın hava kapalı ama yağmaz.", _ => "Yarın hava açık, keyfine bak."
            };
            var lines = new[] { S.Shaved ? "Bugünkü tıraşını oldun, aynaya bak: jilet gibi." : "Buyur koltuğa! Temiz yüz yarım itibardır.", sky, chairs[S.Data.day % chairs.Length] };
            if (S.Shaved) { ui.Talk("Berber Rıfat", "Yokuşun kırk yıllık berberi", lines, face, new TalkOption("Sağ ol usta", ui.CloseCareerPage)); return; }
            ui.Talk("Berber Rıfat", "Yokuşun kırk yıllık berberi", lines, face,
                new TalkOption($"Tıraş ol  ·  {Interface.Cash(CareerState.ShavePrice)}", () =>
                {
                    if (!S.Shave()) return;
                    if (!KiraathanePeople.Quiet) AudioSource.PlayClipAtPoint(CitySounds.Snip, who.transform.position + Vector3.up * 1.4f, KiraathanePeople.Volume);
                    runner.MoneyChanged();
                    CareerMode.Save();
                    ui.Talk("Berber Rıfat", "Yokuşun kırk yıllık berberi", new[] { "Şakır şukur… Bir de kolonya. Sıhhatler olsun! Sokakta seni gören bir daha bakar. (+1 ün)" }, face, new TalkOption("Eline sağlık", ui.CloseCareerPage));
                }, "24563A", off: S.Money < CareerState.ShavePrice),
                new TalkOption("Başka zaman", ui.CloseCareerPage));
        }

        // ---------- Harita ----------

        /// <summary>Haritadaki tepe: her noktanın rengi; tepenin dışında -1.</summary>
        internal static int Tint(float x, float z)
        {
            x -= X; z -= Z;
            float d = Off(x, z);
            foreach (var c in climbs) if (c.Holds(x, z, 0) && d > 0) return 0xc0b49a;
            if (x < -44.4f || x > 42.4f || z < -42.6f || z > 42.9f) return -1;
            foreach (var (sx, sz, yaw) in shops) if (new Lot(sx, sz, yaw, 7, 7, 2).Holds(x, z, 0)) return 0xb8653c;
            if (d <= 0) return 0xcabd9e;
            if (Mathf.Abs(x - TowerX) < 3 && Mathf.Abs(z - TowerZ) < 3) return 0xa84030;
            if (d > RingIn && d < RingOut) return 0xc0b49a;
            foreach (var l in Plan) if (l.Holds(x, z, 0)) return 0x8a4f3c + (((int)(l.X * 7 + l.Z * 3) & 7) * 0x030201);
            // Yükseldikçe açılan yeşil, iki metrede bir eş yükselti çizgisi.
            float y = Land(d);
            float k = y / Top;
            int g = (int)Mathf.Lerp(0x34, 0x66, k);
            return Mathf.Abs(Mathf.Repeat(y, 2) - 1) < .06f && d < Foot ? 0x4e7048 : (int)(g * .62f) << 16 | g + 14 << 8 | (int)(g * .74f);
        }
    }
}
