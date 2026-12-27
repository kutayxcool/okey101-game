using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    // Kaynak: yüzlerce küçük parçayı malzemesine göre tek örgüde toplar. Düz renkli malzemeler ortak bir renk
    // paletine taşınır, böylece onlarca renk tek malzemeyle çizilir.
    internal static partial class PlaceKit
    {
        const int PaletteSide = 64;
        static Texture2D palette;
        static readonly Dictionary<Color32, int> swatches = new();
        static readonly Dictionary<int, Material> paletteMats = new();
        static bool paletteDirty;

        static Vector2 Swatch(Color32 c)
        {
            if (!palette)
            {
                palette = new Texture2D(PaletteSide, PaletteSide, TextureFormat.RGBA32, false) { name = "Renk paleti", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                swatches.Clear();
            }
            c.a = 255;
            if (!swatches.TryGetValue(c, out int i))
            {
                i = swatches.Count;
                swatches[c] = i;
                palette.SetPixel(i % PaletteSide, i / PaletteSide, c);
                paletteDirty = true;
            }
            return new Vector2((i % PaletteSide + .5f) / PaletteSide, (i / PaletteSide + .5f) / PaletteSide);
        }

        // kind: -1 ışıksız, yoksa pürüzsüzlük (onda bir) × 10 + metallik (onda bir)
        static Material PaletteMaterial(int kind)
        {
            if (paletteMats.TryGetValue(kind, out var m) && m) return m;
            m = new Material(kind < 0 ? Bootstrap.Current.unlit : Bootstrap.Current.lit) { name = "Palet " + kind };
            m.SetTexture("_BaseMap", palette);
            m.SetColor("_BaseColor", Color.white);
            if (kind >= 0)
            {
                m.SetFloat("_Smoothness", kind / 10 / 10f);
                m.SetFloat("_Metallic", kind % 10 / 10f);
            }
            return paletteMats[kind] = m;
        }

        // Bir örgünün bir kez okunan verisi: aynı küp yüzlerce parçada kullanılır.
        sealed class Source
        {
            public Vector3[] V, N;
            public Vector2[] U;
            public int[][] T;
            public (int from, int to)[] Span; // alt örgünün kullandığı köşe aralığı
        }

        // Malzemenin birleşince alacağı hal: düz renkse paletteki noktası, dokuluysa doku ölçüsü.
        sealed class Look
        {
            public Material To;
            public bool Plain;
            public Vector2 Dot, Scale, Shift;
        }

        struct Part
        {
            public Source S;
            public Look L;
            public Matrix4x4 To, Side;
            public bool Flip;
            public int Sub, V0, T0;
        }

        sealed class Batch
        {
            readonly List<Part> parts = new();
            int points, corners;
            public Vector3[] V, N;
            public Vector2[] U;
            public int[] T;

            public void Add(Part p)
            {
                (p.V0, p.T0) = (points, corners);
                var (from, to) = p.S.Span[p.Sub];
                points += Mathf.Max(0, to - from + 1);
                corners += p.S.T[p.Sub].Length;
                parts.Add(p);
            }

            // Unity nesnesine dokunmaz, kümeler aynı anda doldurulur.
            public void Fill()
            {
                (V, N, U, T) = (new Vector3[points], new Vector3[points], new Vector2[points], new int[corners]);
                foreach (var p in parts)
                {
                    var (s, look) = (p.S, p.L);
                    var (from, to) = s.Span[p.Sub];
                    for (int i = from, j = p.V0; i <= to; i++, j++)
                    {
                        V[j] = p.To.MultiplyPoint3x4(s.V[i]);
                        N[j] = s.N.Length > i ? p.Side.MultiplyVector(s.N[i]).normalized : Vector3.up;
                        U[j] = look.Plain ? look.Dot : s.U.Length > i ? Vector2.Scale(s.U[i], look.Scale) + look.Shift : default;
                    }
                    var t = s.T[p.Sub];
                    int shift = p.V0 - from;
                    for (int i = 0, j = p.T0; i + 2 < t.Length; i += 3)
                    {
                        T[j++] = t[i] + shift;
                        T[j++] = t[p.Flip ? i + 2 : i + 1] + shift;
                        T[j++] = t[p.Flip ? i + 1 : i + 2] + shift;
                    }
                }
            }
        }

        static Source Read(Mesh mesh)
        {
            var s = new Source { V = mesh.vertices, N = mesh.normals, U = mesh.uv, T = new int[mesh.subMeshCount][], Span = new (int, int)[mesh.subMeshCount] };
            for (int k = 0; k < s.T.Length; k++)
            {
                var t = s.T[k] = mesh.GetTriangles(k);
                int from = int.MaxValue, to = -1;
                foreach (int i in t) { if (i < from) from = i; if (i > to) to = i; }
                s.Span[k] = to < 0 ? (0, -1) : (from, to);
            }
            return s;
        }

        static Look Dress(Material m)
        {
            var app = Bootstrap.Current;
            bool lit = m.shader == app.lit, plain = (lit || m.shader == app.unlit) && !m.GetTexture("_BaseMap") && m.renderQueue < 2450 && !Relief.Knows(m);
            // Palet doluysa yeni renk kendi malzemesinde kalır.
            if (!plain || swatches.Count >= PaletteSide * PaletteSide) return new Look { To = m, Scale = m.mainTextureScale, Shift = m.mainTextureOffset };
            var dot = Swatch(m.GetColor("_BaseColor"));
            return new Look { Plain = true, Dot = dot, To = PaletteMaterial(lit ? Mathf.RoundToInt(m.GetFloat("_Smoothness") * 10) * 10 + Mathf.Min(9, Mathf.RoundToInt(m.GetFloat("_Metallic") * 10)) : -1) };
        }

        /// <summary>
        /// root altındaki örgüleri birleştirir. cell &gt; 0 ise sonuç o büyüklükte karelere bölünür (her parça kendi
        /// yakınındaki lambaları alsın). moving altındakilere, yazılara ve çarpışma kutularına dokunulmaz.
        /// </summary>
        internal static void Weld(Transform root, float cell, params Transform[] moving)
        {
            float began = Time.realtimeSinceStartup;
            Join(root, cell, moving);
            WeldSpent += (Time.realtimeSinceStartup - began) * 1000;
        }
        /// <summary>Birleştirmelerin toplam süresi (ms): açılış günlüğü için.</summary>
        internal static float WeldSpent { get; private set; }

        static void Join(Transform root, float cell, Transform[] moving)
        {
            var batches = new Dictionary<(Material, int, Vector3Int, ShadowCastingMode), Batch>();
            var sources = new Dictionary<Mesh, Source>();
            var looks = new Dictionary<Material, Look>();
            var gone = new List<MeshRenderer>();
            var mats = new List<Material>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var filter) || r.GetComponent<TextMesh>()) continue;
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable || !Shown(r.transform, root) || System.Array.Exists(moving, t => t && r.transform.IsChildOf(t))) continue;
                var to = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                bool flip = to.determinant < 0;
                var side = to.inverse.transpose;
                var at = to.MultiplyPoint3x4(mesh.bounds.center);
                if (!Sound(to) || float.IsNaN(at.sqrMagnitude))
                {
                    // Ölçüsü ya da yönü bozuk tek parça, birleştiği bütün kümeyi görünmez yapar.
                    Debug.LogWarning("OKEY kaynak bozuk parça: " + Trail(r.transform));
                    continue;
                }
                var key = cell > 0 ? new Vector3Int(Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.y / 6), Mathf.FloorToInt(at.z / cell)) : default;
                if (!sources.TryGetValue(mesh, out var source)) sources[mesh] = source = Read(mesh);
                r.GetSharedMaterials(mats);
                for (int s = 0; s < source.T.Length && s < mats.Count; s++)
                {
                    if (!mats[s]) continue;
                    if (!looks.TryGetValue(mats[s], out var look)) looks[mats[s]] = look = Dress(mats[s]);
                    var kind = (look.To, r.gameObject.layer, key, r.shadowCastingMode);
                    if (!batches.TryGetValue(kind, out var b)) batches[kind] = b = new Batch();
                    b.Add(new Part { S = source, L = look, To = to, Side = side, Flip = flip, Sub = s });
                }
                gone.Add(r);
            }
            if (paletteDirty) { palette.Apply(false); paletteDirty = false; }
            Parallel.ForEach(batches.Values, b => b.Fill());
            foreach (var r in gone)
            {
                var g = r.gameObject;
                Object.DestroyImmediate(g.GetComponent<MeshFilter>());
                Object.DestroyImmediate(r);
                if (g.TryGetComponent<Collider>(out var c) && !c.enabled) Object.DestroyImmediate(c);
                if (g.transform != root && g.transform.childCount == 0 && g.GetComponents<Component>().Length == 1) Object.DestroyImmediate(g);
            }
            foreach (var ((m, layer, _, shade), b) in batches)
            {
                var mesh = new Mesh { name = "Kaynak", indexFormat = b.V.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(b.V);
                mesh.SetNormals(b.N);
                mesh.SetUVs(0, b.U);
                mesh.SetTriangles(b.T, 0);
                mesh.RecalculateBounds();
                if (Relief.Knows(m) || m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap")) mesh.RecalculateTangents();
                mesh.UploadMeshData(false);
                var o = new GameObject("Kaynak " + m.name, typeof(MeshFilter), typeof(MeshRenderer));
                o.transform.SetParent(root, false);
                o.GetComponent<MeshFilter>().sharedMesh = mesh;
                var skin = o.GetComponent<MeshRenderer>();
                skin.sharedMaterial = m;
                skin.shadowCastingMode = shade;
                Greenery.Note(skin);
                o.Layer(layer);
            }
        }

        static bool Sound(Matrix4x4 m)
        {
            for (int i = 0; i < 16; i++) if (float.IsNaN(m[i]) || float.IsInfinity(m[i])) return false;
            return true;
        }

        static string Trail(Transform t)
        {
            string path = t.name;
            while (t = t.parent) path = t.name + "/" + path;
            return path;
        }

        static bool Shown(Transform t, Transform root)
        {
            for (; t && t != root; t = t.parent) if (!t.gameObject.activeSelf) return false;
            return true;
        }
    }
}
