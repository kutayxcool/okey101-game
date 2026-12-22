using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Satranç takımı (torna işi Staunton biçimleri), dama taşları ve iki tahtanın dokusu.
    // Ölçüler milimetredir; kare 100 mm'dir.
    internal static class BoardPieces
    {
        static readonly Mesh[] bodies = new Mesh[7];
        static Mesh knightHead, ring, stone;
        static Material light, dark, lightTrim, darkTrim, chessTop, damaTop;

        static Material Wood(int rgb, float smooth)
        {
            var m = new Material(Bootstrap.Current.lit);
            m.SetColor("_BaseColor", (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static Material Body(bool white) => white ? light ? light : light = Wood(0xd9bd8a, .42f) : dark ? dark : dark = Wood(0x2f1d15, .5f);
        static Material Trim(bool white) => white ? lightTrim ? lightTrim : lightTrim = Wood(0xc39a5c, .42f) : darkTrim ? darkTrim : darkTrim = Wood(0x120b08, .55f);

        static Vector2 V(float r, float y) => new(r, y);

        // Ortak kaide: keçe taban, geniş ayak, boğum.
        static List<Vector2> Foot(float r) => new()
        {
            V(0, 0), V(r * .96f, 0), V(r, 2), V(r, 7), V(r * .97f, 9), V(r * .86f, 11), V(r * .84f, 13), V(r * .86f, 15), V(r * .8f, 18), V(r * .62f, 22)
        };

        static Mesh Profile(int piece)
        {
            if (bodies[piece]) return bodies[piece];
            List<Vector2> p;
            switch (piece)
            {
                case 1:
                    p = Foot(27);
                    p.AddRange(new[] { V(12, 30), V(8.5f, 44), V(8, 52), V(15, 54), V(16, 56), V(15, 58), V(9, 60), V(12, 63), V(14.6f, 68), V(15, 73), V(13.6f, 79), V(9.5f, 84), V(4.5f, 86.5f), V(0, 87) });
                    break;
                case 2:
                    p = Foot(33);
                    p.AddRange(new[] { V(24, 24), V(23, 27), V(24, 29), V(22, 31), V(0, 32) });
                    break;
                case 3:
                    p = Foot(32);
                    p.AddRange(new[] { V(14, 34), V(10, 54), V(9.5f, 72), V(17, 75), V(18, 77), V(17, 79), V(11, 81), V(10, 84), V(14, 90), V(16, 97), V(15, 105), V(11, 114), V(6, 121), V(3, 124), V(4.6f, 127), V(4.4f, 130), V(2.4f, 132.5f), V(0, 133) });
                    break;
                case 4:
                    p = Foot(34);
                    p.AddRange(new[] { V(20, 30), V(16.5f, 48), V(16, 64), V(17, 68), V(23, 71), V(24, 73), V(24, 92), V(23.4f, 93), V(17, 93), V(16.6f, 92), V(16.6f, 84), V(0, 84) });
                    break;
                case 5:
                    p = Foot(36);
                    p.AddRange(new[] { V(17, 36), V(12, 62), V(11, 88), V(20, 91.5f), V(21, 94), V(20, 96), V(12.5f, 98), V(12, 102), V(15, 116), V(20, 130), V(21, 133), V(19.6f, 134), V(16, 130), V(12, 131.5f), V(7, 135.5f), V(0, 137) });
                    break;
                default:
                    p = Foot(37);
                    p.AddRange(new[] { V(18, 38), V(13, 66), V(12, 96), V(21, 99.5f), V(22, 102), V(21, 104), V(13.5f, 106), V(13, 110), V(16, 126), V(20.5f, 142), V(20.8f, 145), V(19.5f, 146.5f), V(13, 150), V(6, 152), V(0, 152.5f) });
                    break;
            }
            return bodies[piece] = Lathe(p.ToArray());
        }

        internal static float Height(int piece, bool chess) => chess ? new[] { 0, .087f, .115f, .133f, .093f, .142f, .174f }[piece] : piece == 2 ? .046f : .024f;

        /// <summary>Satranç taşı; at ileriye (+Z) bakar.</summary>
        internal static Transform Chess(Transform parent, int piece, bool white)
        {
            var t = Root(parent, (white ? "Beyaz " : "Siyah ") + piece);
            Material body = Body(white), trim = Trim(white);
            Vessel(t, "Gövde", Profile(piece), body);
            Disc(t, new(0, .0006f, 0), .05f, .0012f, 0x1f4a34); // keçe
            switch (piece)
            {
                case 2:
                    if (!knightHead) knightHead = Horse();
                    var head = Vessel(t, "At başı", knightHead, body).transform;
                    head.localRotation = Quaternion.Euler(0, -90, 0);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Finish(Ball(t, new(s * .0118f, .0905f, .0215f), new(.0036f, .0048f, .0048f), 0), trim); // göz
                        Finish(Ball(t, new(s * .0088f, .0715f, .0375f), new(.0028f, .0034f, .0034f), 0), trim); // burun
                    }
                    for (int i = 0; i < 5; i++) // yele
                    {
                        var hair = Finish(Box(t, new(0, .098f - i * .0125f, -.0155f - i * .0032f + (i == 4 ? .001f : 0)), new(.0085f, .0125f, .007f), 0), body);
                        hair.localRotation = Quaternion.Euler(-28 + i * 9, 0, 0);
                    }
                    break;
                case 3:
                    var slit = Finish(Box(t, new(.0052f, .1085f, 0), new(.0022f, .02f, .034f), 0), trim);
                    slit.localRotation = Quaternion.Euler(0, 0, -32);
                    break;
                case 4:
                    for (int i = 0; i < 6; i++)
                    {
                        var a = Quaternion.Euler(0, i * 60, 0);
                        var tooth = Finish(Box(t, a * new Vector3(0, .0955f, .0203f), new(.0155f, .008f, .0072f), 0), body);
                        tooth.localRotation = a;
                    }
                    break;
                case 5:
                    for (int i = 0; i < 8; i++) Finish(Ball(t, Quaternion.Euler(0, i * 45, 0) * new Vector3(0, .1345f, .0185f), Vector3.one * .0072f, 0), body);
                    Finish(Ball(t, new(0, .1395f, 0), Vector3.one * .0105f, 0), body);
                    break;
                case 6:
                    Finish(Box(t, new(0, .163f, 0), new(.0052f, .022f, .0052f), 0), body);
                    Finish(Box(t, new(0, .1655f, 0), new(.0165f, .0052f, .0052f), 0), body);
                    break;
            }
            return t;
        }

        static Transform Finish(Transform t, Material m)
        {
            t.GetComponent<Renderer>().sharedMaterial = m;
            return t;
        }

        /// <summary>Dama taşı: 1 taş, 2 dama (üst üste iki taş ve pirinç halka).</summary>
        internal static Transform Stone(Transform parent, int kind, bool white)
        {
            var t = Root(parent, white ? "Beyaz taş" : "Siyah taş");
            // Kenarı pahlı, yüzünde iç içe iki kanal olan torna taşı.
            if (!stone) stone = Lathe(V(0, 0), V(37, 0), V(39, 2), V(39.4f, 11), V(39, 19), V(36.5f, 21.6f), V(33, 22), V(31.5f, 20.6f), V(30, 22), V(21, 22), V(19.6f, 20.4f), V(18, 22), V(0, 22.6f));
            Vessel(t, "Taş", stone, Body(white));
            if (kind != 2) return t;
            Vessel(t, "Üst taş", stone, Body(white)).transform.localPosition = new(0, .0215f, 0);
            Vessel(t, "Halka", Ring, Wood(0xd2a13c, .7f)).transform.localPosition = new(0, .0432f, 0);
            return t;
        }

        /// <summary>Yatık ince halka, dış çap 78 mm.</summary>
        internal static Mesh Ring => ring ? ring : ring = Lathe(V(39, 0), V(38.8f, 1.8f), V(32, 1.8f), V(32, 0));

        // At başı: Staunton siluetinin kalınlaştırılmış, kenarı pahlı hâli. Yüzü +X'e bakar.
        static Mesh Horse()
        {
            var line = new[]
            {
                V(-21, 30), V(21, 30), V(25, 40), V(23.5f, 51), V(17, 61), V(15.5f, 65), V(22, 65.5f), V(30, 62), V(36, 62.5f), V(40, 67), V(40, 73),
                V(35.5f, 78.5f), V(29, 84), V(25, 92), V(19, 100), V(14.5f, 104), V(13, 114), V(7.5f, 107), V(1, 113), V(-3.5f, 107), V(-13, 101), V(-21, 90),
                V(-26, 76), V(-28, 60), V(-26.5f, 44)
            };
            var mid = Vector2.zero;
            foreach (var p in line) mid += p / line.Length;
            int n = line.Length;
            var v = new List<Vector3>();
            var t = new List<int>();
            // Dört halka: kapaklar içeri çekilir, yan yüzler yuvarlak görünür.
            foreach (var (z, k) in new[] { (-13f, .84f), (-8.5f, 1f), (8.5f, 1f), (13f, .84f) })
                foreach (var p in line)
                {
                    var q = mid + (p - mid) * k;
                    v.Add(new Vector3(q.x, Mathf.Max(30, q.y), z * (1 - .25f * Mathf.InverseLerp(60, 114, q.y))) * .001f);
                }
            for (int l = 0; l < 3; l++)
                for (int i = 0; i < n; i++)
                {
                    int a = l * n + i, b = l * n + (i + 1) % n;
                    t.AddRange(new[] { a, b, a + n, b, b + n, a + n });
                }
            foreach (int cap in new[] { 0, 3 })
            {
                int start = v.Count;
                for (int i = 0; i < n; i++) v.Add(v[cap * n + i]);
                foreach (var (a, b, c) in Ears(line)) t.AddRange(cap == 0 ? new[] { start + a, start + c, start + b } : new[] { start + a, start + b, start + c });
            }
            var m = new Mesh { name = "At", vertices = v.ToArray(), triangles = t.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Kulak kesme: saat yönünün tersine verilen içbükey çokgeni üçgenlere ayırır.
        static List<(int, int, int)> Ears(Vector2[] p)
        {
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            var tris = new List<(int, int, int)>();
            for (int guard = 0; left.Count > 3 && guard < 500; guard++)
            {
                int k = guard % left.Count, a = left[(k + left.Count - 1) % left.Count], b = left[k], c = left[(k + 1) % left.Count];
                if (Cross(p[a], p[b], p[c]) <= 0) continue;
                bool clear = true;
                foreach (int q in left)
                    if (q != a && q != b && q != c && Cross(p[a], p[b], p[q]) >= 0 && Cross(p[b], p[c], p[q]) >= 0 && Cross(p[c], p[a], p[q]) >= 0) { clear = false; break; }
                if (!clear) continue;
                tris.Add((a, b, c));
                left.RemoveAt(k);
            }
            if (left.Count == 3) tris.Add((left[0], left[1], left[2]));
            return tris;
        }

        /// <summary>Tahtanın üstü: satrançta akçaağaç ve ceviz kareler, damada çizgili tek renk ağaç.</summary>
        internal static Material Top(bool chess)
        {
            if (chess ? chessTop : damaTop) return chess ? chessTop : damaTop;
            const int N = 1024;
            float Noise(float x, float y) => Mathf.PerlinNoise(x + 31, y + 17);
            var tex = StreetKit.Tex(N, (x, y) =>
            {
                int f = x * 8 / N, r = y * 8 / N;
                float u = x * 8f / N - f, v = y * 8f / N - r;
                bool lit = (f + r) % 2 != 0;
                float seed = f * 7.3f + r * 3.1f;
                // Damar: karenin yönü komşusuna göre döner (kakma işi).
                float along = chess && lit ? u : v, across = chess && lit ? v : u;
                if (!chess) { along = x * 8f / N; across = y * 8f / N; seed = 0; }
                float grain = Mathf.Sin((across * 21 + Noise(along * 1.6f + seed, across * 3 + seed) * 7) * 2.1f) * .5f + .5f;
                float fine = Noise(along * 3 + seed, across * 90);
                var c = chess ? lit ? Color.Lerp(new Color(.80f, .63f, .41f), new Color(.90f, .76f, .55f), grain) : Color.Lerp(new Color(.30f, .165f, .09f), new Color(.43f, .25f, .145f), grain)
                    : Color.Lerp(new Color(.66f, .46f, .27f), new Color(.77f, .58f, .37f), grain);
                c *= .92f + .12f * fine;
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                if (chess) return edge < .008f ? c * .72f : c;
                return edge < .017f ? new Color(.17f, .09f, .05f) : c;
            });
            tex.anisoLevel = 8;
            var m = StreetKit.Lit(tex, .42f);
            if (chess) chessTop = m; else damaTop = m;
            return m;
        }
    }
}
