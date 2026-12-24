using System.Collections.Generic;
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
                i = swatches.Count % (PaletteSide * PaletteSide);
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

        sealed class Batch
        {
            public readonly List<Vector3> V = new();
            public readonly List<Vector3> N = new();
            public readonly List<Vector2> U = new();
            public readonly List<int> T = new();
        }

        /// <summary>
        /// root altındaki örgüleri birleştirir. cell &gt; 0 ise sonuç o büyüklükte karelere bölünür (her parça kendi
        /// yakınındaki lambaları alsın). moving altındakilere, yazılara ve çarpışma kutularına dokunulmaz.
        /// </summary>
        internal static void Weld(Transform root, float cell, params Transform[] moving)
        {
            var app = Bootstrap.Current;
            var batches = new Dictionary<(Material, int, Vector3Int, ShadowCastingMode), Batch>();
            var gone = new List<MeshRenderer>();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var u = new List<Vector2>();
            var tris = new List<int>();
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
                mesh.GetVertices(v);
                mesh.GetNormals(n);
                mesh.GetUVs(0, u);
                r.GetSharedMaterials(mats);
                for (int s = 0; s < mesh.subMeshCount && s < mats.Count; s++)
                {
                    var m = mats[s];
                    if (!m) continue;
                    bool lit = m.shader == app.lit, plain = (lit || m.shader == app.unlit) && !m.GetTexture("_BaseMap") && m.renderQueue < 2450;
                    Vector2 dot = default;
                    if (plain)
                    {
                        dot = Swatch(m.GetColor("_BaseColor"));
                        m = PaletteMaterial(lit ? Mathf.RoundToInt(m.GetFloat("_Smoothness") * 10) * 10 + Mathf.Min(9, Mathf.RoundToInt(m.GetFloat("_Metallic") * 10)) : -1);
                    }
                    var kind = (m, r.gameObject.layer, key, r.shadowCastingMode);
                    if (!batches.TryGetValue(kind, out var b)) batches[kind] = b = new Batch();
                    mesh.GetTriangles(tris, s);
                    int lowest = int.MaxValue, highest = -1, start = b.V.Count;
                    foreach (int i in tris) { lowest = Mathf.Min(lowest, i); highest = Mathf.Max(highest, i); }
                    for (int i = lowest; i <= highest; i++)
                    {
                        b.V.Add(to.MultiplyPoint3x4(v[i]));
                        b.N.Add(n.Count > i ? side.MultiplyVector(n[i]).normalized : Vector3.up);
                        b.U.Add(plain ? dot : u.Count > i ? Vector2.Scale(u[i], m.mainTextureScale) + m.mainTextureOffset : default);
                    }
                    for (int i = 0; i < tris.Count; i += 3)
                    {
                        b.T.Add(tris[i] - lowest + start);
                        b.T.Add(tris[flip ? i + 2 : i + 1] - lowest + start);
                        b.T.Add(tris[flip ? i + 1 : i + 2] - lowest + start);
                    }
                }
                gone.Add(r);
            }
            if (paletteDirty) { palette.Apply(false); paletteDirty = false; }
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
                var mesh = new Mesh { name = "Kaynak", indexFormat = b.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(b.V);
                mesh.SetNormals(b.N);
                mesh.SetUVs(0, b.U);
                mesh.SetTriangles(b.T, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(false);
                var o = new GameObject("Kaynak " + m.name, typeof(MeshFilter), typeof(MeshRenderer));
                o.transform.SetParent(root, false);
                o.GetComponent<MeshFilter>().sharedMesh = mesh;
                var skin = o.GetComponent<MeshRenderer>();
                skin.sharedMaterial = m;
                skin.shadowCastingMode = shade;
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
