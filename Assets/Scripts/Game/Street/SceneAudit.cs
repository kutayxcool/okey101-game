using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici denetimi (-okeyHouseShots ile çalışır): aynı düzlemde üst üste binen, farklı boyalı ve görünen
    // yüzleri bulur. Böyle yüzler ekranda titrer ya da çapraz kesik görünür (pencerelerdeki bozulmanın nedeni).
    internal static class SceneAudit
    {
        internal static bool Enabled => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-okeyHouseShots") >= 0;

        sealed class Part
        {
            public Transform T;
            public Material M;
            public Vector3 C, X, Y, Z, H; // merkez, birim eksenler, yarım boylar
            public bool Round;
            public float R => H.magnitude;
            public bool Holds(Vector3 p)
            {
                p -= C;
                float x = Mathf.Abs(Vector3.Dot(p, X)), y = Mathf.Abs(Vector3.Dot(p, Y)), z = Mathf.Abs(Vector3.Dot(p, Z));
                return x < H.x && y < H.y && z < H.z && (!Round || x * x / (H.x * H.x) + z * z / (H.z * H.z) < 1);
            }
        }

        struct Face
        {
            public Part P;
            public Vector3 C, U, V, N;
            public float Hu, Hv, D;
        }

        /// <summary>İki oyunlu denemede kapalıdır: uzun süren denetim aradaki hattı düşürür.</summary>
        internal static bool Muted;
        internal static float Spent { get; private set; }

        internal static void Run(Transform root)
        {
            if (Muted) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Search(root);
            Spent += watch.ElapsedMilliseconds;
        }

        static void Search(Transform root)
        {
            var parts = new List<Part>();
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                var render = f.GetComponent<MeshRenderer>();
                if (!mesh || !render || !render.enabled) continue;
                bool round = mesh.name.StartsWith("Cylinder");
                if (!round && !mesh.name.StartsWith("Cube") && mesh.name != "Döşeme") continue;
                var t = f.transform;
                var m = render.sharedMaterial;
                if (m == Bootstrap.Current.glass) continue;
                parts.Add(new Part
                {
                    T = t, M = m, C = t.TransformPoint(mesh.bounds.center), Round = round,
                    X = t.right, Y = t.up, Z = t.forward,
                    H = Vector3.Scale(mesh.bounds.extents, Abs(t.lossyScale))
                });
            }
            var buckets = new Dictionary<Vector3Int, List<Face>>();
            foreach (var p in parts)
                for (int axis = p.Round ? 1 : 0; axis < (p.Round ? 2 : 3); axis++)
                foreach (int sign in new[] { -1, 1 })
                {
                    var n = (axis == 0 ? p.X : axis == 1 ? p.Y : p.Z) * sign;
                    var face = new Face
                    {
                        P = p, N = n, C = p.C + n * p.H[axis],
                        U = axis == 0 ? p.Y : p.X, V = axis == 2 ? p.Y : p.Z,
                        Hu = axis == 0 ? p.H.y : p.H.x, Hv = axis == 2 ? p.H.y : p.H.z
                    };
                    if (p.Round) { face.Hu *= .7f; face.Hv *= .7f; }
                    face.D = Vector3.Dot(face.C, n);
                    var key = Vector3Int.RoundToInt(n * 500);
                    if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new();
                    list.Add(face);
                }
            var found = new List<(float area, string text)>();
            var kinds = new Dictionary<string, (int n, float area)>();
            var near = new List<Part>();
            // Izgara: önünü kapatabilecek komşular bütün parçalara bakılmadan bulunur. Büyük parçalar ayrı listededir.
            const float Cell = 4, Large = 10;
            var grid = new Dictionary<Vector3Int, List<Part>>();
            var large = new List<Part>();
            void Cells(Vector3 c, float reach, System.Action<Vector3Int> each)
            {
                var from = Vector3Int.FloorToInt((c - Vector3.one * reach) / Cell);
                var to = Vector3Int.FloorToInt((c + Vector3.one * reach) / Cell);
                for (int x = from.x; x <= to.x; x++) for (int y = from.y; y <= to.y; y++) for (int z = from.z; z <= to.z; z++) each(new Vector3Int(x, y, z));
            }
            foreach (var p in parts)
            {
                if (p.R > Large) large.Add(p);
                else Cells(p.C, p.R + .04f, c => { if (!grid.TryGetValue(c, out var l)) grid[c] = l = new(); l.Add(p); });
            }
            foreach (var list in buckets.Values)
            {
                list.Sort((a, b) => a.D.CompareTo(b.D));
                for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count && list[j].D - list[i].D < .0009f; j++)
                {
                    var a = list[i];
                    var b = list[j];
                    if (a.P.M == b.P.M || a.N.y < -.9f && (a.C.y < StreetBuilder.Offset.y + .02f || Mathf.Abs(a.C.y) < .02f)) continue; // yere oturan tabanlar
                    if (a.Hu * a.Hv > b.Hu * b.Hv) (a, b) = (b, a); // a küçük yüz
                    if ((a.C - b.C).magnitude > a.Hu + a.Hv + b.Hu + b.Hv) continue;
                    // Yalnız yakındaki parçalar önünü kapatabilir.
                    near.Clear();
                    void Try(Part o) { if (o != a.P && o != b.P && (o.C - a.C).sqrMagnitude < (o.R + a.P.R + .04f) * (o.R + a.P.R + .04f)) near.Add(o); }
                    float reach = Mathf.Sqrt(a.Hu * a.Hu + a.Hv * a.Hv) + .04f;
                    if (reach > Large) foreach (var o in parts) Try(o);
                    else
                    {
                        foreach (var o in large) Try(o);
                        Cells(a.C, reach, c => { if (grid.TryGetValue(c, out var l)) foreach (var o in l) Try(o); });
                    }
                    int seen = 0;
                    const int G = 6;
                    for (int u = 0; u < G; u++)
                    for (int v = 0; v < G; v++)
                    {
                        var q = a.C + a.U * (a.Hu * ((u + .5f) / G * 2 - 1)) + a.V * (a.Hv * ((v + .5f) / G * 2 - 1));
                        var w = q - b.C;
                        if (Mathf.Abs(Vector3.Dot(w, b.U)) > b.Hu - .001f || Mathf.Abs(Vector3.Dot(w, b.V)) > b.Hv - .001f) continue;
                        // Önünde 3 cm içinde başka bir yüzey varsa (yere oturan tabanlar gibi) göz o yüzü göremez.
                        if (!near.Any(o => (o.Holds(q + a.N * .002f) || o.Holds(q + a.N * .03f)))) seen++;
                    }
                    float area = 4 * a.Hu * a.Hv * seen / (G * G);
                    if (area <= .0006f) continue;
                    string kind = $"{Name(a.P.T)} × {Name(b.P.T)}";
                    kinds.TryGetValue(kind, out var was);
                    kinds[kind] = (was.n + 1, was.area + area);
                    found.Add((area, $"{Name(a.P.T)} × {Name(b.P.T)} yer={a.C:F2} yön={a.N:F1} boy={a.Hu * 2:F2}x{a.Hv * 2:F2}/{b.Hu * 2:F2}x{b.Hv * 2:F2}"));
                }
            }
            Debug.Log($"OKEY çakışan yüz sayısı={found.Count} parça={parts.Count}");
            foreach (var (area, text) in found.OrderByDescending(f => f.area).Take(40)) Debug.Log($"OKEY çakışan yüz {area:F4} m²: {text}");
            foreach (var k in kinds.OrderByDescending(k => k.Value.area).Take(40)) Debug.Log($"OKEY çakışan tür {k.Value.n} adet, {k.Value.area:F3} m²: {k.Key}");
        }

        static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        static string Name(Transform t) => (t.parent && t.parent.parent ? t.parent.parent.name + "/" : "") + (t.parent ? t.parent.name + "/" : "") + t.name;
    }
}
