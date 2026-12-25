using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // The printed front and the rounded rim share a mesh and a draw call.
    // Supports object pooling and frame-staggered texture prewarming to avoid match-start hitches.
    internal static class Tiles
    {
        public const float ThicknessRatio = .24f;
        const int TexW = 192, TexH = 256;
        static Mesh body;
        static Material ivory, ghost, ghostSnapped;
        static MaterialPropertyBlock selection, clearBlock, glowBlock;
        static readonly Material[] faces = new Material[53];
        static readonly Stack<Transform> pool = new(128);
        static Transform poolHolder;
        static bool prewarming;

        public static int PooledCount => pool.Count;

        public static IEnumerator PrewarmAllFaces(int perFrame = 2)
        {
            if (prewarming) yield break;
            prewarming = true;
            try
            {
                if (!body) body = Bevel();
                EnsureMaterials();
                int baked = 0;
                for (int key = 0; key < faces.Length; key++)
                {
                    if (faces[key]) continue;
                    faces[key] = Draw(new Tile(key * 2));
                    baked++;
                    if (baked >= perFrame)
                    {
                        baked = 0;
                        yield return null;
                    }
                }
            }
            finally
            {
                prewarming = false;
            }
        }

        // Bakes all 53 SDF tile textures on a background thread so the startup splash never freezes,
        // then uploads 2 textures per frame on the main thread (~1 ms/frame).
        public static IEnumerator PrewarmAllFacesAsync(Action<float> onProgress = null)
        {
            if (prewarming) yield break;
            prewarming = true;
            try
            {
                if (!body) body = Bevel();
                EnsureMaterials();
                var needed = new List<int>(faces.Length);
                for (int key = 0; key < faces.Length; key++)
                    if (!faces[key]) needed.Add(key);
                if (needed.Count == 0) { onProgress?.Invoke(1f); yield break; }

                int doneBake = 0;
                var buffers = new (Color32[] color, Color32[] normal)[needed.Count];
                var task = System.Threading.Tasks.Task.Run(() =>
                {
                    System.Threading.Tasks.Parallel.For(0, needed.Count, i =>
                    {
                        buffers[i] = BakeFacePixels(new Tile(needed[i] * 2));
                        System.Threading.Interlocked.Increment(ref doneBake);
                    });
                });

                while (!task.IsCompleted)
                {
                    onProgress?.Invoke(0.70f * ((float)doneBake / needed.Count));
                    yield return null;
                }
                if (task.IsFaulted) yield break;

                for (int i = 0; i < needed.Count; i++)
                {
                    int key = needed[i];
                    if (!faces[key] && buffers[i].color != null)
                        faces[key] = MaterialFromPixels(buffers[i]);
                    if ((i & 1) == 1 || i == needed.Count - 1)
                    {
                        onProgress?.Invoke(0.70f + 0.30f * ((float)(i + 1) / needed.Count));
                        yield return null;
                    }
                }
            }
            finally
            {
                prewarming = false;
            }
        }

        public static Transform Make(Transform parent, Vector3 pos, int id, float width, bool flat = false, bool selected = false)
        {
            if (!body) body = Bevel();
            EnsureMaterials();

            Transform t = null;
            MeshRenderer renderer = null;
            while (pool.Count > 0 && !t)
            {
                var cand = pool.Pop();
                if (!cand) continue;
                t = cand;
                renderer = t.GetComponent<MeshRenderer>();
            }

            if (!t)
            {
                t = Root(parent, "Taş", pos);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = body;
                renderer = t.gameObject.AddComponent<MeshRenderer>();
            }
            else
            {
                t.SetParent(parent, false);
                t.localPosition = pos;
                t.gameObject.SetActive(true);
            }

            t.localScale = new Vector3(width, width * 1.34f, width * ThicknessRatio);
            t.localRotation = flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;

            renderer.sharedMaterial = ivory;
            if (id >= 0)
            {
                int key = id / 2;
                if (!faces[key]) faces[key] = Draw(new Tile(id));
                renderer.sharedMaterial = faces[key];
            }
            renderer.SetPropertyBlock(selected ? selection : clearBlock);
            return t;
        }

        // Yeni açılan taşın kısa parlaması: 0 normal, 1 en parlak.
        public static void Glow(Transform tile, float amount)
        {
            if (!tile || !tile.TryGetComponent<MeshRenderer>(out var renderer)) return;
            if (amount <= 0f) { renderer.SetPropertyBlock(clearBlock); return; }
            glowBlock.SetColor("_BaseColor", Color.Lerp(TableSet.TileColor, new Color(1.5f, 1.3f, .72f), amount));
            renderer.SetPropertyBlock(glowBlock);
        }

        public static void Release(Transform tile)
        {
            if (!tile) return;
            if (!poolHolder)
            {
                var holderObj = new GameObject("TasHavuzu");
                UnityEngine.Object.DontDestroyOnLoad(holderObj);
                holderObj.SetActive(false);
                poolHolder = holderObj.transform;
            }
            tile.gameObject.SetActive(false);
            tile.SetParent(poolHolder, false);
            pool.Push(tile);
        }

        public static void ReleaseList(List<Transform> list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++) Release(list[i]);
            list.Clear();
        }

        public static Transform MakeGhost(Transform parent, Vector3 pos, float width, bool flat = true)
        {
            var t = Root(parent, "ÖnizlemeTaş", pos);
            t.localScale = new Vector3(width, width * 1.34f, width * ThicknessRatio);
            if (flat) t.localRotation = Quaternion.Euler(90, 0, 0);
            if (!body) body = Bevel();
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = body;
            EnsureMaterials();
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ghost;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        public static Material GhostMaterial(bool snapped)
        {
            EnsureMaterials();
            return snapped ? ghostSnapped : ghost;
        }

        static void EnsureMaterials()
        {
            if (ivory) return;
            ivory = Print("Taş");
            // Warm matte-satin melamine ivory prevents harsh overhead specular glare on flat face-up indicator/meld tiles.
            ivory.SetColor("_BaseColor", TableSet.TileColor);
            ivory.SetFloat("_Smoothness", .16f);
            selection = new MaterialPropertyBlock();
            selection.SetColor("_BaseColor", new Color32(255, 198, 96, 255));
            clearBlock = new MaterialPropertyBlock();
            glowBlock = new MaterialPropertyBlock();
            ghost = new Material(Bootstrap.Current.glass);
            ghost.SetColor("_BaseColor", new Color(.98f, .86f, .38f, .46f));
            ghostSnapped = new Material(Bootstrap.Current.glass);
            ghostSnapped.SetColor("_BaseColor", new Color(.56f, .96f, .60f, .56f));
        }

        /// <summary>Bütün taşların rengini değiştirir; rakamların boyası aynı kalır.</summary>
        internal static void Tint(Color color)
        {
            EnsureMaterials();
            ivory.SetColor("_BaseColor", color);
            foreach (var f in faces) if (f) f.SetColor("_BaseColor", color);
        }

        static Mesh Bevel()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            var tangents = new List<Vector4>();
            const int arc = 6, n = arc * 4, rings = 8;
            const float radius = .093f, halfThick = ThicknessRatio * .5f, bevel = .034f;
            // Work in tile widths, then compensate for the transform's aspect ratio.
            for (int ring = 0; ring < rings; ring++)
            {
                bool front = ring < 4;
                float angle = (front ? ring - 3 : ring - 4) * Mathf.PI / 6;
                float z = (front ? -1 : 1) * (halfThick - bevel) + bevel * Mathf.Sin(angle);
                float r = radius - bevel + bevel * Mathf.Cos(angle);
                for (int i = 0; i < n; i++)
                {
                    int corner = i / arc;
                    float a = (1 - corner - (float)(i % arc) / (arc - 1)) * Mathf.PI / 2;
                    float x = Mathf.Cos(a), y = Mathf.Sin(a);
                    var v = new Vector3((corner < 2 ? 1 : -1) * (.5f - radius) + x * r,
                        ((corner is 0 or 3 ? 1 : -1) * (.67f - radius) + y * r) / 1.34f, z / ThicknessRatio);
                    verts.Add(v);
                    normals.Add(new Vector3(x * Mathf.Cos(angle), 1.34f * y * Mathf.Cos(angle), ThicknessRatio * Mathf.Sin(angle)).normalized);
                    // All side UVs run along the unprinted margin. The back gets a single ivory texel.
                    uv.Add(new Vector2(.5f + v.x, .5f + v.y));
                    int p = ring * n + i, q = ring * n + (i + 1) % n;
                    if (ring < rings - 1) tris.AddRange(new[] { p, p + n, q, q, p + n, q + n });
                    if (ring == 0 && i > 0 && i < n - 1) tris.AddRange(new[] { 0, i, i + 1 });
                }
            }
            int back = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(verts[back - n + i]);
                normals.Add(Vector3.forward);
                uv.Add(Vector2.zero);
                if (i > 0 && i < n - 1) tris.AddRange(new[] { back, back + i + 1, back + i });
            }
            // Kazınmış yazının ışığı için teğetler (u ekseni taşın sağına bakar).
            foreach (var normal in normals)
            {
                var side = Vector3.ProjectOnPlane(Vector3.right, normal);
                if (side.sqrMagnitude < .01f) side = Vector3.ProjectOnPlane(Vector3.forward, normal);
                side.Normalize();
                tangents.Add(new Vector4(side.x, side.y, side.z, -1f));
            }
            var m = new Mesh { name = "Taş" };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uv);
            m.SetTangents(tangents);
            m.SetTriangles(tris, 0);
            m.UploadMeshData(true);
            return m;
        }

        // Smooth analytical SDF renderer for realistic engraved Okey tile typography.
        static Material Draw(Tile tile) => MaterialFromPixels(BakeFacePixels(tile));

        static Material MaterialFromPixels((Color32[] color, Color32[] normal) baked)
        {
            var pixels = baked.color;
            var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, true)
                { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            var mat = new Material(ivory);
            mat.SetTexture("_BaseMap", tex);
            var bump = new Texture2D(TexW, TexH, TextureFormat.RGBA32, true, true)
                { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, filterMode = FilterMode.Trilinear };
            bump.SetPixels32(baked.normal);
            bump.Apply(true, true);
            mat.SetTexture("_BumpMap", bump);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetFloat("_Smoothness", .3f);
            mat.EnableKeyword("_NORMALMAP");
            return mat;
        }

        // Thread-safe CPU SDF rasterizer (no UnityEngine object creation).
        static (Color32[] color, Color32[] normal) BakeFacePixels(Tile tile)
        {
            var inkPalette = new[]
            {
                new Color(.80f, .02f, .09f), // Kırmızı
                new Color(1f, .82f, .05f), // Sarı: kırmızıdan uzak altın sarısı, okunsun diye koyu konturlu
                new Color(.05f, .26f, .72f), // Mavi
                new Color(.08f, .09f, .11f), // Siyah
                new Color(.03f, .44f, .26f)  // Sahte Okey (yonca)
            };
            var ink = inkPalette[tile.FakeOkey ? 4 : (int)tile.Printed.Value.Color];
            var shadowInk = Color.Lerp(ink, Color.black, .36f);
            bool outlined = !tile.FakeOkey && tile.Printed.Value.Color == TileColor.Sari;
            var outline = new Color(.36f, .22f, .03f);
            var sdfGrid = new float[TexW * TexH];
            int number = tile.FakeOkey ? 0 : tile.Printed.Value.Number;
            const float aa = .0085f;

            for (int py = 0; py < TexH; py++)
            {
                float ny = (py + .5f) / TexH;
                int row = py * TexW;
                for (int px = 0; px < TexW; px++)
                {
                    float nx = (px + .5f) / TexW;
                    sdfGrid[row + px] = tile.FakeOkey ? CloverSdf(nx, ny) : TileFaceSdf(nx, ny, number);
                }
            }

            var pixels = new Color32[TexW * TexH];
            for (int py = 0; py < TexH; py++)
            {
                float ny = (py + .5f) / TexH;
                int row = py * TexW;
                int shadowRow = Mathf.Min(TexH - 1, py + 3) * TexW;
                for (int px = 0; px < TexW; px++)
                {
                    float nx = (px + .5f) / TexW;
                    float dx = (nx - .5f) * 2f, dy = (ny - .5f) * 2f;
                    float rim = Mathf.Clamp01((dx * dx + dy * dy) * .36f);
                    float baseTone = 1f - rim * .045f;
                    var col = new Color(baseTone, baseTone * .992f, baseTone * .974f, 1f);

                    float sdf = sdfGrid[row + px];
                    float sdfShadow = sdfGrid[shadowRow + px];

                    if (outlined && sdf < .030f)
                    {
                        // Rakamın çevresinde ince koyu çizgi: sarı, fildişinin üstünde kaybolmaz.
                        col = Color.Lerp(col, outline, Smooth(.022f + aa, .022f - aa, sdf));
                        col = Color.Lerp(col, Color.Lerp(ink, shadowInk, Smooth(-aa, aa * 1.4f, sdfShadow) * .35f), Smooth(-aa, aa, -sdf));
                    }
                    else if (sdf < aa * 2.5f)
                    {
                        float fill = Smooth(-aa, aa, -sdf);
                        float bevelShade = Smooth(-aa, aa * 1.4f, sdfShadow) * .55f;
                        var carved = Color.Lerp(ink, shadowInk, bevelShade);
                        col = Color.Lerp(col, carved, fill);
                    }
                    else if (sdf < .020f)
                    {
                        float edge = Smooth(.020f, .003f, sdf) * Smooth(-.006f, .009f, sdf - sdfShadow);
                        col = Color.Lerp(col, Color.white, edge * .08f);
                    }

                    pixels[row + px] = (Color32)col;
                }
            }
            // Oyuk derinliği SDF'den gelir: çizginin kenarında eğim, dibinde düzlük. x alfa, y yeşil kanalda (URP RG/AG açılımı).
            var normals = new Color32[TexW * TexH];
            float Depth(int x, int y) =>
                Smooth(.0035f, -.0165f, sdfGrid[Mathf.Clamp(y, 0, TexH - 1) * TexW + Mathf.Clamp(x, 0, TexW - 1)]);
            for (int py = 0; py < TexH; py++)
                for (int px = 0; px < TexW; px++)
                {
                    float dx = Depth(px + 1, py) - Depth(px - 1, py), dy = Depth(px, py + 1) - Depth(px, py - 1);
                    var n = new Vector3(dx * 1.9f, dy * 1.9f, 1f).normalized;
                    normals[py * TexW + px] = new Color32(255, (byte)(n.y * 127f + 128f), 255, (byte)(n.x * 127f + 128f));
                }
            return (pixels, normals);
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float TileFaceSdf(float nx, float ny, int number)
        {
            // Recessed circular dot near the bottom center (classic Turkish Okey tile accent).
            float aspect = (float)TexW / TexH;
            Vector2 dotDelta = new((nx - .5f) * aspect, ny - .175f);
            float d = dotDelta.magnitude - .046f;

            // Number area: ny in [0.33, 0.89], centered horizontally.
            const float top = .885f, bot = .340f, h = top - bot;
            if (number < 10)
            {
                float w = .58f;
                float u = (nx - (.5f - w * .5f)) / w;
                float v = (ny - bot) / h;
                if (u > -.25f && u < 1.25f && v > -.25f && v < 1.25f)
                    d = Mathf.Min(d, DigitSdf(number, u, v, .105f) * w * aspect);
            }
            else
            {
                int d1 = number / 10, d2 = number % 10;
                // Slightly narrower box for '1' so 10, 11, 12, 13 have natural typographic kerning.
                float w1 = .36f, w2 = d2 == 1 ? .36f : .43f;
                float gap = d2 == 1 ? -.02f : -.035f;
                float total = w1 + w2 + gap;
                float x0 = .5f - total * .5f;
                float v = (ny - bot) / h;
                if (v > -.25f && v < 1.25f)
                {
                    float u1 = (nx - x0) / w1;
                    if (u1 > -.3f && u1 < 1.3f)
                        d = Mathf.Min(d, DigitSdf(d1, u1, v, .112f) * w1 * aspect * 1.15f);
                    float u2 = (nx - (x0 + w1 + gap)) / w2;
                    if (u2 > -.3f && u2 < 1.3f)
                        d = Mathf.Min(d, DigitSdf(d2, u2, v, .108f) * w2 * aspect * 1.05f);
                }
            }
            return d;
        }

        // Authentic 4-leaf clover emblem + curved stem for Sahte Okey.
        static float CloverSdf(float nx, float ny)
        {
            float aspect = (float)TexW / TexH;
            Vector2 p = new((nx - .5f) * aspect, ny - .56f);
            float d = 1e6f;
            // 4 symmetrical lobes rotated at 45°, 135°, 225°, 315° (heart-shaped pairs).
            for (int i = 0; i < 4; i++)
            {
                float ang = (45f + i * 90f) * Mathf.Deg2Rad;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                Vector2 q = new(c * p.x + s * p.y, -s * p.x + c * p.y);
                // Heart-like leaf made of two overlapping circles + tapered base.
                float l1 = (q - new Vector2(.115f, .042f)).magnitude - .072f;
                float l2 = (q - new Vector2(.115f, -.042f)).magnitude - .072f;
                float core = SegDist(q, Vector2.zero, new Vector2(.095f, 0)) - .044f;
                d = Mathf.Min(d, Mathf.Min(core, Mathf.Min(l1, l2)));
            }
            // Gracefully curved stem extending downward.
            float stem = QuadBezierDist(p, new Vector2(0, -.02f), new Vector2(-.015f, -.18f), new Vector2(.065f, -.30f)) - .022f;
            d = Mathf.Min(d, stem);
            // Small decorative dot below stem.
            float dot = (p - new Vector2(0, -.37f)).magnitude - .030f;
            return Mathf.Min(d, dot);
        }

        static float DigitSdf(int digit, float u, float v, float r)
        {
            Vector2 p = new(u, v);
            float d = 1e6f;
            switch (digit)
            {
                case 0:
                    d = EllipseRingDist(p, new(.50f, .50f), .30f, .40f);
                    break;
                case 1:
                    d = Mathf.Min(d, SegDist(p, new(.54f, .10f), new(.54f, .90f)));
                    d = Mathf.Min(d, SegDist(p, new(.25f, .70f), new(.54f, .90f)));
                    d = Mathf.Min(d, SegDist(p, new(.26f, .10f), new(.80f, .10f)));
                    break;
                case 2:
                    d = Mathf.Min(d, ArcDist(p, new(.49f, .69f), .29f, .21f, 162f, -20f));
                    d = Mathf.Min(d, QuadBezierDist(p, new(.76f, .62f), new(.60f, .37f), new(.20f, .10f)));
                    d = Mathf.Min(d, SegDist(p, new(.20f, .10f), new(.82f, .10f)));
                    break;
                case 3:
                    d = Mathf.Min(d, ArcDist(p, new(.48f, .71f), .27f, .19f, 152f, -90f));
                    d = Mathf.Min(d, ArcDist(p, new(.48f, .31f), .31f, .21f, 90f, -155f));
                    break;
                case 4:
                    d = Mathf.Min(d, SegDist(p, new(.66f, .10f), new(.66f, .90f)));
                    d = Mathf.Min(d, SegDist(p, new(.66f, .90f), new(.17f, .35f)));
                    d = Mathf.Min(d, SegDist(p, new(.17f, .35f), new(.84f, .35f)));
                    break;
                case 5:
                    d = Mathf.Min(d, SegDist(p, new(.78f, .90f), new(.25f, .90f)));
                    d = Mathf.Min(d, SegDist(p, new(.25f, .90f), new(.22f, .55f)));
                    d = Mathf.Min(d, ArcDist(p, new(.49f, .33f), .31f, .23f, 130f, -152f));
                    break;
                case 6:
                    d = Mathf.Min(d, EllipseRingDist(p, new(.50f, .32f), .30f, .22f));
                    d = Mathf.Min(d, QuadBezierDist(p, new(.20f, .34f), new(.18f, .92f), new(.72f, .87f)));
                    break;
                case 7:
                    d = Mathf.Min(d, SegDist(p, new(.18f, .90f), new(.83f, .90f)));
                    d = Mathf.Min(d, QuadBezierDist(p, new(.83f, .90f), new(.56f, .54f), new(.36f, .10f)));
                    break;
                case 8:
                    d = Mathf.Min(d, EllipseRingDist(p, new(.50f, .71f), .25f, .19f));
                    d = Mathf.Min(d, EllipseRingDist(p, new(.50f, .30f), .30f, .20f));
                    break;
                case 9:
                    d = Mathf.Min(d, EllipseRingDist(p, new(.50f, .68f), .30f, .22f));
                    d = Mathf.Min(d, QuadBezierDist(p, new(.80f, .66f), new(.82f, .08f), new(.28f, .13f)));
                    break;
            }
            return d - r;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        static float EllipseRingDist(Vector2 p, Vector2 c, float rx, float ry)
        {
            float dx = (p.x - c.x) / rx, dy = (p.y - c.y) / ry;
            float k0 = Mathf.Sqrt(dx * dx + dy * dy);
            if (k0 < 1e-4f) return Mathf.Min(rx, ry);
            float gx = dx / rx, gy = dy / ry;
            float k1 = Mathf.Sqrt(gx * gx + gy * gy);
            return Mathf.Abs(k0 - 1f) * k0 / k1;
        }

        static float ArcDist(Vector2 p, Vector2 c, float rx, float ry, float degStart, float degEnd)
        {
            const int steps = 10;
            float best = 1e6f;
            float a0 = degStart * Mathf.Deg2Rad, a1 = degEnd * Mathf.Deg2Rad;
            Vector2 prev = c + new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry);
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.Lerp(a0, a1, (float)i / steps);
                Vector2 cur = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                best = Mathf.Min(best, SegDist(p, prev, cur));
                prev = cur;
            }
            return best;
        }

        static float QuadBezierDist(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            const int steps = 8;
            float best = 1e6f;
            Vector2 prev = a;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps, u = 1f - t;
                Vector2 cur = u * u * a + 2f * u * t * b + t * t * c;
                best = Mathf.Min(best, SegDist(p, prev, cur));
                prev = cur;
            }
            return best;
        }
    }
}
