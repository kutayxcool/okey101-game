using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // One shared chamfered body mesh and at most 53 face materials.
    internal static class Tiles
    {
        static Mesh body;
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
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Paint(selected ? 0xffac29 : 0xead7ae);
            if (id >= 0)
            {
                var face = Part(t, PrimitiveType.Quad, new(0, 0, -.502f), new(.91f, .93f, 1), 0xffffff);
                int key = id / 2;
                if (!faces[key]) faces[key] = Draw(new Tile(id));
                face.GetComponent<Renderer>().sharedMaterial = faces[key];
            }
            return t;
        }

        static Mesh Bevel()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int ring = 0; ring < 4; ring++)
            {
                float z = new[] { -.50f, -.41f, .41f, .50f }[ring];
                float r = ring == 0 || ring == 3 ? .46f : .5f;
                for (int i = 0; i < 8; i++)
                {
                    float x = i is 0 or 3 or 4 or 7 ? r - .045f : r;
                    float y = x == r ? r - .045f : r;
                    verts.Add(new Vector3(i < 4 ? x : -x, i < 2 || i >= 6 ? y : -y, z));
                    int a = 8 * ring + i, b = 8 * ring + (i + 1) % 8;
                    if (ring < 3) tris.AddRange(new[] { a, a + 8, b, b, a + 8, b + 8 });
                    if (i > 0 && i < 7) tris.AddRange(new[] { 0, i, i + 1, 24, 25 + i, 24 + i });
                }
            }
            var m = new Mesh { name = "Taş" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            return m;
        }

        static Material Draw(Tile tile)
        {
            var tex = new Texture2D(128, 176, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var ink = new[] { new Color32(197, 31, 31, 255), new Color32(203, 127, 4, 255),
                new Color32(14, 74, 177, 255), new Color32(28, 31, 35, 255), new Color32(0, 116, 76, 255) };
            var color = ink[tile.FakeOkey ? 4 : (int)tile.Printed.Value.Color];
            var pixels = new Color32[128 * 176];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 241, 206, 255);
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
            var mat = new Material(Bootstrap.Current.unlit);
            mat.SetTexture("_BaseMap", tex);
            return mat;
        }
    }
}
