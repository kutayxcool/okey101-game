using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // The printed front and the rounded rim share a mesh and a draw call.
    internal static class Tiles
    {
        static Mesh body;
        static Material ivory;
        static MaterialPropertyBlock selection;
        static readonly Material[] faces = new Material[53];
        static readonly string[] digits =
        {
            "01110100011001110101110011000101110", "00100011000010000100001000010001110",
            "01110100010000100010001000100011111", "11110000010000101110000010000111110",
            "00010001100101010010111110001000010", "11111100001000011110000010000111110",
            "01110100001000011110100011000101110", "11111000010001000100010000100001000",
            "01110100011000101110100011000101110", "01110100011000101111000010000101110"
        };

        public static Transform Make(Transform parent, Vector3 pos, int id, float width, bool flat = false, bool selected = false)
        {
            var t = Root(parent, "Taş", pos);
            t.localScale = new Vector3(width, width * 1.34f, width * .47f);
            if (flat) t.localRotation = Quaternion.Euler(90, 0, 0);
            if (!body) body = Bevel();
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = body;
            if (!ivory)
            {
                ivory = new Material(Bootstrap.Current.lit);
                ivory.SetColor("_BaseColor", new Color32(255, 244, 219, 255));
                ivory.SetFloat("_Smoothness", .46f);
                selection = new MaterialPropertyBlock();
                selection.SetColor("_BaseColor", new Color32(255, 183, 73, 255));
            }
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ivory;
            if (id >= 0)
            {
                int key = id / 2;
                if (!faces[key]) faces[key] = Draw(new Tile(id));
                renderer.sharedMaterial = faces[key];
            }
            if (selected) renderer.SetPropertyBlock(selection);
            return t;
        }

        static Mesh Bevel()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            const int arc = 6, n = arc * 4, rings = 8;
            const float radius = .093f, bevel = .047f;
            // Work in tile widths, then compensate for the transform's aspect ratio.
            for (int ring = 0; ring < rings; ring++)
            {
                bool front = ring < 4;
                float angle = (front ? ring - 3 : ring - 4) * Mathf.PI / 6;
                float z = (front ? -1 : 1) * (.235f - bevel) + bevel * Mathf.Sin(angle);
                float r = radius - bevel + bevel * Mathf.Cos(angle);
                for (int i = 0; i < n; i++)
                {
                    int corner = i / arc;
                    float a = (1 - corner - (float)(i % arc) / (arc - 1)) * Mathf.PI / 2;
                    float x = Mathf.Cos(a), y = Mathf.Sin(a);
                    var v = new Vector3((corner < 2 ? 1 : -1) * (.5f - radius) + x * r,
                        ((corner is 0 or 3 ? 1 : -1) * (.67f - radius) + y * r) / 1.34f, z / .47f);
                    verts.Add(v);
                    normals.Add(new Vector3(x * Mathf.Cos(angle), 1.34f * y * Mathf.Cos(angle), .47f * Mathf.Sin(angle)).normalized);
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
            var m = new Mesh { name = "Taş" };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uv);
            m.SetTriangles(tris, 0);
            m.UploadMeshData(true);
            return m;
        }

        static Material Draw(Tile tile)
        {
            var tex = new Texture2D(128, 176, TextureFormat.RGBA32, true)
                { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, filterMode = FilterMode.Trilinear };
            var ink = new[] { new Color32(197, 31, 31, 255), new Color32(203, 127, 4, 255),
                new Color32(14, 74, 177, 255), new Color32(28, 31, 35, 255), new Color32(0, 116, 76, 255) };
            var color = ink[tile.FakeOkey ? 4 : (int)tile.Printed.Value.Color];
            var pixels = new Color32[128 * 176];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            void Dot(int x, int y, int radius)
            {
                for (int i = -radius; i <= radius; i++)
                for (int j = -radius; j <= radius; j++)
                    if (i * i + j * j <= radius * radius) pixels[(y + j) * 128 + x + i] = color;
            }
            if (tile.FakeOkey)
            {
                Dot(64, 130, 24); Dot(38, 95, 24); Dot(90, 95, 24);
                for (int i = 36; i <= 115; i++) Dot(64, i, 6);
            }
            else
            {
                var number = tile.Printed.Value.Number.ToString();
                int step = number.Length == 1 ? 16 : 10;
                for (int d = 0; d < number.Length; d++)
                for (int i = 0; i < 35; i++)
                {
                    if (digits[number[d] - '0'][i] == '0') continue;
                    int x = 64 + (i % 5 - 2 + 6 * d - 3 * (number.Length - 1)) * step;
                    int y = 148 - i / 5 * 15;
                    for (int a = -step / 2 + 2; a <= step / 2 - 2; a++)
                    for (int b = -6; b <= 6; b++) Dot(x + a, y + b, 2);
                }
                Dot(64, 24, 10);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            var mat = new Material(ivory);
            mat.SetTexture("_BaseMap", tex);
            return mat;
        }
    }
}
