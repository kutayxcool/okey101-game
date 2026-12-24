using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // "Karakterim" seçimleri: her yuva 3 bitle tek bir int'e paketlenir (Settings.look, Chair.look).
    // Kıyafet, kolye, takı ve saatte 0 = orijinal/yok, 1-5 = çeşit; tesbih, paket ve dumanda 0-4 = çeşit.
    public static class Cosmetics
    {
        // Hair oyuncuya sunulmaz (Options'ta yoktur): kariyerdeki kadın karakterlerin saçı.
        public enum Slot { Outfit, Necklace, Jewelry, Watch, Rosary, Pack, Smoke, Hair }

        public static readonly string[] SlotNames =
            { "Kıyafet", "Kolye", "Takı", "Saat", "Tesbih", "Sigara Paketi", "Duman Şekli" };

        public static readonly string[][] Options =
        {
            new[] { "Orijinal", "Lacivert", "Kahverengi", "Füme", "Bordo", "Haki" },
            new[] { "Yok", "Altın Zincir", "Gümüş Madalyon", "Nazar Boncuğu", "Kehribar Dizi", "Altın Plaka" },
            new[] { "Yok", "Altın Yüzük", "Gümüş Yüzük", "Yakut Taşlı Yüzük", "Boncuk Bileklik", "Altın Künye" },
            new[] { "Yok", "Altın Saat", "Çelik Saat", "Deri Kayışlı", "Siyah Dijital", "Lacivert Spor" },
            new[] { "Kehribar", "Oltu Taşı", "Mercan", "Firuze", "Zeytin Ağacı" },
            new[] { "Kırmızı", "Mavi", "Beyaz Altın", "Yeşil", "Siyah" },
            new[] { "Halka", "Üçgen", "Yıldız", "Kalp", "Kedi" },
        };

        public static int Count => Options.Length;
        public static int Get(int look, Slot slot) => (look >> ((int)slot * 3)) & 7;

        public static int Set(int look, Slot slot, int value)
        {
            int shift = (int)slot * 3;
            return (look & ~(7 << shift)) | ((value & 7) << shift);
        }

        /// <summary>Görünüşte saç rengi varsa kişi kadındır (yalnız kariyer kişileri).</summary>
        internal static bool Woman(int look) => Get(look, Slot.Hair) > 0;

        /// <summary>Kariyer müdaviminin görünüşü.</summary>
        internal static int Of(Okey.Core.Career.Regular who) => Set(Set(0, Slot.Outfit, who.Outfit), Slot.Hair, who.Hair);

        /// <summary>Oyuncunun ıstakası (TableSet): görünüşle birlikte taşınır, masadaki herkes görür. 24–26. bitlerdedir.</summary>
        public static int Rack(int look) => (look >> 24 & 7) is var k && k < TableSet.Options[0].Length ? k : 0;
        public static int WithRack(int look, int rack) => look & ~(7 << 24) | (rack & 7) << 24;

        public static int Sanitize(int look)
        {
            int result = 0;
            for (int s = 0; s < Count; s++)
            {
                int v = Get(look, (Slot)s);
                result = Set(result, (Slot)s, v < Options[s].Length ? v : 0);
            }
            return WithRack(result, Rack(look));
        }

        public static int Random(System.Random rng)
        {
            int look = 0;
            for (int s = 0; s < Count; s++) look = Set(look, (Slot)s, rng.Next(Options[s].Length));
            return look;
        }

        // Son ikisi yalnızca kariyer kişilerindedir: siyah takım (koruma) ve beyaz ceket (orkestra, garson).
        public const int BlackSuit = 6, WhiteJacket = 7;
        static readonly int[] OutfitColors = { 0, 0x2a3a66, 0x5a3b24, 0x45484d, 0x6e1f25, 0x55603a, 0x16161a, 0xe4ddcc };
        internal static int OutfitColor(int option) => OutfitColors[option];
        public static readonly int[][] RosaryColors =
        {
            new[] { 0x6e280d, 0x9c3d12, 0xd9731e }, new[] { 0x0e0c0b, 0x2a2623, 0x1a1715 },
            new[] { 0x7a1712, 0xb0302a, 0xd8584a }, new[] { 0x1f6f6a, 0x3aa3a0, 0x6fd0c8 },
            new[] { 0x4f3a1e, 0x7a5a32, 0x9c7a48 },
        };
        static readonly int[] PackColors = { 0, 0x1f4f9a, 0xf2efe6, 0x1d6a3c, 0x161616 };

        const string Tag = "Aksesuar";

        // Kemiklere kolye, takı ve saat takar; kıyafet rengini uygular. Tekrar çağrılınca öncekileri siler.
        public static void Apply(Transform model, IReadOnlyDictionary<string, Transform> bones, int look)
        {
            if (!model) return;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t && t.name.StartsWith(Tag)) Object.Destroy(t.gameObject);
            Outfit(model, Get(look, Slot.Outfit));
            Hair(model, Get(look, Slot.Hair));
            if (!bones.TryGetValue("Head", out var head) || !bones.TryGetValue("Hips", out var hips)) return;
            float scale = Vector3.Distance(head.position, hips.position) / .65f;
            var up = (head.position - hips.position).normalized;
            var forward = Vector3.forward;
            if (bones.TryGetValue("LeftToes", out var toes) && bones.TryGetValue("LeftFoot", out var foot))
                forward = Vector3.ProjectOnPlane(toes.position - foot.position, Vector3.up).normalized;
            Necklace(model, bones, Get(look, Slot.Necklace), scale, up, forward);
            Jewelry(bones, Get(look, Slot.Jewelry), scale);
            Watch(bones, Get(look, Slot.Watch), scale);
        }

        static void Outfit(Transform model, int option)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < shared.Length; i++)
                    if (shared[i] && (shared[i].name.Contains("_Jacket") || shared[i].name.Contains("Jacket ("))) any = true;
                if (!any) continue;
                var mats = r.materials; // örnek kopyalar; orijinale dokunmaz
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].name.Contains("_Jacket")) continue;
                    if (option == 0) { mats[i] = shared[i]; continue; }
                    // Kumaş dokusu nötrdür (kıvrım, gölge, desen); yalnız rengi değişir.
                    mats[i].SetColor("_BaseColor", Rgb(OutfitColors[option]));
                }
                r.materials = mats;
            }
        }

        static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        // Kadın modelinin saçı: dokusu nötrdür, rengi seçimden gelir.
        static readonly int[] HairColors = { 0, 0x6b4028, 0xb05a2c, 0x3d3230, 0xe8bd74, 0xc96a3a };
        static readonly Material[] strands = new Material[6];
        static void Hair(Transform model, int option)
        {
            if (option <= 0 || option >= HairColors.Length) return;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                int at = System.Array.FindIndex(mats, m => m && m.name.StartsWith("Hanim_Hair"));
                if (at < 0) continue;
                if (!strands[option]) (strands[option] = new Material(mats[at])).SetColor("_BaseColor", Rgb(HairColors[option]));
                mats[at] = strands[option];
                r.sharedMaterials = mats;
            }
        }

        static Transform Holder(Transform bone, Vector3 world, Quaternion rotation, string name)
        {
            var t = new GameObject(Tag + " " + name).transform;
            t.SetPositionAndRotation(world, rotation);
            t.SetParent(bone, true);
            return t;
        }

        // Kolye boynun iki yanından göğse iner: yol, giysinin ön yüzeyine izdüşürülür ve boncuklar tek ağda çizilir.
        static void Necklace(Transform model, IReadOnlyDictionary<string, Transform> bones, int option, float scale, Vector3 up, Vector3 forward)
        {
            if (option == 0 || !bones.TryGetValue("Neck", out var neck)) return;
            var parent = bones.TryGetValue("Chest", out var chest) ? chest : neck;
            var h = Holder(parent, neck.position, Quaternion.LookRotation(forward, up), "Kolye");
            float unit = 1 / h.lossyScale.x;
            var front = new FrontSurface(model, h, .13f * scale, -.24f * scale, .03f * scale);
            float bead = (option switch { 4 => .0135f, 1 => .0062f, 5 => .0062f, _ => .0048f }) * scale;
            float low = (option == 4 ? -.150f : -.130f) * scale, top = .010f * scale, half = .078f * scale;
            const int n = 61;
            var path = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-1, 1, i / (n - 1f));
                float x = Mathf.Sin(a * Mathf.PI * .5f) * half, y = Mathf.Lerp(low, top, Mathf.Pow(Mathf.Abs(a), 1.7f));
                path[i] = new Vector3(x, y, front.Depth(x, y));
            }
            // Zincir yaka kenarlarından gergin geçer: çukurlara girmez, çıkıntının içine de batmaz.
            for (int pass = 0; pass < 6; pass++)
                for (int i = 1; i < n - 1; i++)
                    path[i].z = Mathf.Max(front.Depth(path[i].x, path[i].y), (path[i - 1].z + path[i + 1].z) * .5f);
            for (int i = 0; i < n; i++) path[i].z += bead * .6f + .0025f * scale;
            int color = option switch { 1 => 0xd9ad4a, 2 => 0xc9ccd1, 3 => 0x2a2320, 4 => 0xd9731e, _ => 0xe0b24e };
            var chain = new GameObject(Tag + " zincir");
            chain.transform.SetParent(h, false);
            chain.transform.localScale = Vector3.one * unit;
            chain.AddComponent<MeshFilter>().sharedMesh = Beads(path, bead);
            chain.AddComponent<MeshRenderer>().sharedMaterial = PlaceKit.Finish(color, option == 4 ? .72f : .66f, option is 1 or 2 or 5 ? .75f : 0);
            if (option is 1 or 4) return;
            // Uç, en alt noktada giysinin eğimine yatar.
            var tip = path[n / 2];
            float drop = .034f * scale;
            var slope = new Vector3(0, drop, tip.z - front.Depth(0, tip.y - drop)).normalized;
            var hang = new GameObject(Tag + " uç").transform;
            hang.SetParent(h, false);
            hang.localPosition = (tip - slope * (.018f * scale) + new Vector3(0, 0, .003f * scale)) * unit;
            hang.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, slope), slope);
            float k = scale * unit;
            switch (option)
            {
                case 2:
                    Disc(hang, default, .034f * k, .004f * k, 0xd5d8dd).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case 3:
                    foreach (var (d, c) in new[] { (.036f, 0x1d4fb5), (.025f, 0xf2f2f2), (.015f, 0x3d8fe0), (.007f, 0x101010) })
                        Disc(hang, new Vector3(0, 0, (.04f - d) * .10f * k), d * k, .004f * k, c).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case 5:
                    Box(hang, default, new Vector3(.034f, .02f, .004f) * k, 0xe6b955);
                    break;
            }
        }

        // Yol boyunca kalınlaşıp incelen boru: her boğum bir boncuk.
        static Mesh Beads(IReadOnlyList<Vector3> path, float size)
        {
            float length = 0;
            for (int i = 1; i < path.Count; i++) length += Vector3.Distance(path[i - 1], path[i]);
            const int per = 6, sides = 8;
            int beads = Mathf.Max(8, Mathf.RoundToInt(length / (size * .96f))), rings = beads * per + 1;
            var verts = new Vector3[rings * sides];
            var normals = new Vector3[rings * sides];
            var tris = new int[(rings - 1) * sides * 6];
            int seg = 1;
            float done = 0, part = Vector3.Distance(path[0], path[1]);
            for (int r = 0; r < rings; r++)
            {
                float at = length * r / (rings - 1);
                while (seg < path.Count - 1 && at > done + part) { done += part; seg++; part = Vector3.Distance(path[seg - 1], path[seg]); }
                var dir = (path[seg] - path[seg - 1]).normalized;
                var c = Vector3.Lerp(path[seg - 1], path[seg], (at - done) / Mathf.Max(part, 1e-6f));
                var side = Vector3.Cross(dir, Vector3.forward).normalized;
                var outward = Vector3.Cross(side, dir);
                float u = (r % per) / (float)per * 2 - 1, round = Mathf.Sqrt(Mathf.Max(0, 1 - u * u));
                float radius = size * .5f * Mathf.Max(.30f, round);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    var d = side * Mathf.Cos(a) + outward * Mathf.Sin(a);
                    verts[r * sides + s] = c + d * radius;
                    normals[r * sides + s] = (d * Mathf.Max(.35f, round) + dir * u).normalized;
                    if (r == 0) continue;
                    int k = ((r - 1) * sides + s) * 6, p = (r - 1) * sides + s, q = (r - 1) * sides + (s + 1) % sides;
                    tris[k] = p; tris[k + 1] = q; tris[k + 2] = p + sides;
                    tris[k + 3] = q; tris[k + 4] = q + sides; tris[k + 5] = p + sides;
                }
            }
            var mesh = new Mesh { name = "Kolye", vertices = verts, normals = normals, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        // Göğsün önden görünen yüzeyi: verilen noktada giysinin ya da tenin en öndeki derinliği (saç, sakal ve şapka sayılmaz).
        sealed class FrontSurface
        {
            readonly List<Vector3> corners = new();

            public FrontSurface(Transform model, Transform h, float side, float bottom, float top)
            {
                var mesh = new Mesh();
                var verts = new List<Vector3>();
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.sharedMesh) continue;
                    skin.BakeMesh(mesh, true);
                    mesh.GetVertices(verts);
                    var m = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                    for (int i = 0; i < verts.Count; i++) verts[i] = h.InverseTransformPoint(m.MultiplyPoint3x4(verts[i])) * h.lossyScale.x;
                    var mats = skin.sharedMaterials;
                    for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                    {
                        string name = mats[s] ? mats[s].name : "";
                        if (name.Contains("_Hair") || name.Contains("_Hat") || name.Contains("_Eye") || name.Contains("_Frame") || name.Contains("_Hand")) continue;
                        var tris = mesh.GetTriangles(s);
                        for (int i = 0; i < tris.Length; i += 3)
                        {
                            Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                            if (Mathf.Max(a.z, b.z, c.z) < 0 || Mathf.Min(a.y, b.y, c.y) > top || Mathf.Max(a.y, b.y, c.y) < bottom) continue;
                            if (Mathf.Min(a.x, b.x, c.x) > side || Mathf.Max(a.x, b.x, c.x) < -side) continue;
                            corners.Add(a); corners.Add(b); corners.Add(c);
                        }
                    }
                }
                Object.Destroy(mesh);
            }

            public float Depth(float x, float y)
            {
                float best = 0;
                for (int i = 0; i < corners.Count; i += 3)
                {
                    Vector3 a = corners[i], b = corners[i + 1], c = corners[i + 2];
                    float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                    if (Mathf.Abs(area) < 1e-9f) continue;
                    float v = ((x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y)) / area, w = ((b.x - a.x) * (y - a.y) - (x - a.x) * (b.y - a.y)) / area;
                    if (v < 0 || w < 0 || v + w > 1) continue;
                    best = Mathf.Max(best, a.z + v * (b.z - a.z) + w * (c.z - a.z));
                }
                return best;
            }
        }

        static void Jewelry(IReadOnlyDictionary<string, Transform> bones, int option, float scale)
        {
            if (option == 0) return;
            if (option <= 3)
            {
                if (!bones.TryGetValue("RightRing1", out var f1) || !bones.TryGetValue("RightRing2", out var f2)) return;
                var axis = (f2.position - f1.position).normalized;
                var h = Holder(f1, Vector3.Lerp(f1.position, f2.position, .35f), Quaternion.FromToRotation(Vector3.up, axis), "Yüzük");
                float k = scale / h.lossyScale.x;
                int metal = option == 2 ? 0xc9ccd1 : 0xd9ad4a;
                Disc(h, Vector3.zero, .049f * k, .012f * k, metal);
                if (option == 3) Ball(h, new Vector3(.025f * k, 0, 0), Vector3.one * .016f * k, 0xb3122a);
                return;
            }
            if (!bones.TryGetValue("RightLowerArm", out var arm) || !bones.TryGetValue("RightHand", out var hand)) return;
            var dir = (hand.position - arm.position).normalized;
            var b = Holder(arm, Vector3.Lerp(arm.position, hand.position, 1.0f), Quaternion.FromToRotation(Vector3.up, dir), "Bileklik");
            float s = scale / b.lossyScale.x;
            if (option == 5) { Disc(b, Vector3.zero, .112f * s, .016f * s, 0xe0b24e); return; }
            int[] colors = { 0xb3122a, 0xf2f2f2, 0x1d4fb5, 0xe0b24e, 0x101010 };
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16;
                Ball(b, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .054f * s, Vector3.one * .019f * s, colors[i % colors.Length]);
            }
        }

        static void Watch(IReadOnlyDictionary<string, Transform> bones, int option, float scale)
        {
            if (option == 0 || !bones.TryGetValue("LeftLowerArm", out var arm) || !bones.TryGetValue("LeftHand", out var hand)) return;
            var axis = (hand.position - arm.position).normalized;
            var faceDir = Vector3.ProjectOnPlane(Vector3.up, axis);
            if (faceDir.sqrMagnitude < 1e-4f) faceDir = Vector3.ProjectOnPlane(Vector3.forward, axis);
            var h = Holder(arm, Vector3.Lerp(arm.position, hand.position, .985f), Quaternion.LookRotation(faceDir.normalized, axis), "Saat");
            float k = scale / h.lossyScale.x;
            var (band, face, rim) = option switch
            {
                1 => (0xd9ad4a, 0xf4ecd6, 0xd9ad4a),
                2 => (0xb8bcc2, 0x1d2735, 0xd0d3d8),
                3 => (0x5a3518, 0xf6f1e4, 0xc9ccd1),
                4 => (0x151515, 0x0d1a12, 0x2a2a2a),
                _ => (0x1f2f5a, 0xe9edf3, 0x9aa3b5),
            };
            Disc(h, Vector3.zero, .112f * k, .024f * k, band);
            var dial = Disc(h, new Vector3(0, 0, .057f * k), .054f * k, .010f * k, rim);
            dial.localRotation = Quaternion.Euler(90, 0, 0);
            var glass = Disc(h, new Vector3(0, 0, .0625f * k), .045f * k, .002f * k, face);
            glass.localRotation = Quaternion.Euler(90, 0, 0);
            if (option == 4) glass.GetComponent<Renderer>().sharedMaterial = Paint(0x39d46a, true);
        }

        // Sehpadaki eşyalar: tesbih rengi, paket kılıfı, duman şekli. seat = oyuncunun koltuk kökü.
        internal static void ApplyProps(Transform seat, Rosary rosary, Cigarette cigarette, int look)
        {
            rosary?.SetColors(Get(look, Slot.Rosary));
            if (cigarette != null) cigarette.SmokeShape = Get(look, Slot.Smoke);
            var holder = seat.Find("PaketKılıfı");
            if (!holder)
            {
                holder = Root(seat, "PaketKılıfı", new(-.922f, .7835f, -1.696f));
                holder.localRotation = Quaternion.Euler(0, 18, 0);
            }
            PackCover(holder, Get(look, Slot.Pack));
        }

        // Sigara paketinin alt kısmına renkli kılıf; 0 = orijinal paket.
        public static void PackCover(Transform pack, int option)
        {
            if (!pack) return;
            var old = pack.Find(Tag + " Paket");
            if (old) Object.Destroy(old.gameObject);
            if (option == 0) return;
            var cover = Root(pack, Tag + " Paket");
            int c = PackColors[option];
            Box(cover, new(0, .034f, 0), new(.060f, .068f, .028f), c);
            Box(cover, new(0, .052f, 0), new(.061f, .006f, .029f), option == 2 ? 0xd4a44a : 0xe8e2d2);
        }

        // Duman şekli için birim düzlem noktaları (x sağ, y yukarı), yaklaşık -1..1.
        public static Vector2[] SmokeShape(int shape, int n)
        {
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, a = t * Mathf.PI * 2;
                pts[i] = shape switch
                {
                    1 => Polygon(new[] { new Vector2(0, 1), new Vector2(.87f, -.5f), new Vector2(-.87f, -.5f) }, t),
                    2 => Star(t),
                    3 => new Vector2(16 * Mathf.Pow(Mathf.Sin(a), 3),
                        13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a)) / 16f,
                    4 => Cat(t),
                    _ => new Vector2(Mathf.Cos(a), Mathf.Sin(a)),
                };
            }
            return pts;
        }

        static Vector2 Polygon(Vector2[] corners, float t)
        {
            float f = t * corners.Length;
            int i = Mathf.FloorToInt(f) % corners.Length;
            return Vector2.Lerp(corners[i], corners[(i + 1) % corners.Length], f - Mathf.Floor(f));
        }

        static Vector2 Star(float t)
        {
            var c = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5;
                float r = i % 2 == 0 ? 1f : .42f;
                c[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return Polygon(c, t);
        }

        // Kedi başı: yuvarlak yüz, iki sivri kulak.
        static Vector2 Cat(float t)
        {
            var c = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Lerp(-.25f, 1.25f, i / 12f) * Mathf.PI; // alt yarım daire ve yanlar
                c.Add(new Vector2(Mathf.Cos(a + Mathf.PI), Mathf.Sin(a + Mathf.PI)) * .8f);
            }
            c.Add(new Vector2(-.75f, .95f));
            c.Add(new Vector2(-.3f, .62f));
            c.Add(new Vector2(.3f, .62f));
            c.Add(new Vector2(.75f, .95f));
            return Polygon(c.ToArray(), t);
        }
    }
}
