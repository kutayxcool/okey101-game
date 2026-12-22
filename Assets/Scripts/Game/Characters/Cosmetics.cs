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

        /// <summary>Kariyer müdaviminin görünüşü.</summary>
        internal static int Of(Okey.Core.Career.Regular who) => Set(Set(0, Slot.Outfit, who.Outfit), Slot.Hair, who.Hair);

        public static int Sanitize(int look)
        {
            int result = 0;
            for (int s = 0; s < Count; s++)
            {
                int v = Get(look, (Slot)s);
                result = Set(result, (Slot)s, v < Options[s].Length ? v : 0);
            }
            return result;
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
            if (!bones.TryGetValue("Head", out var head) || !bones.TryGetValue("Hips", out var hips)) return;
            float scale = Vector3.Distance(head.position, hips.position) / .65f;
            var up = (head.position - hips.position).normalized;
            var forward = Vector3.forward;
            if (bones.TryGetValue("LeftToes", out var toes) && bones.TryGetValue("LeftFoot", out var foot))
                forward = Vector3.ProjectOnPlane(toes.position - foot.position, Vector3.up).normalized;
            Necklace(model, bones, Get(look, Slot.Necklace), scale, up, forward);
            Hair(head, Get(look, Slot.Hair), scale, up, forward);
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
                    int c = OutfitColors[option];
                    if (mats[i].HasProperty("_BaseMap")) mats[i].SetTexture("_BaseMap", null);
                    mats[i].SetColor("_BaseColor", new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255));
                }
                r.materials = mats;
            }
        }

        static readonly int[] HairColors = { 0, 0x4a2c1c, 0x8a4222, 0x2a2220, 0xd6a458, 0xa8552c };
        static Mesh hair;
        static Material strands;

        // Omuza inen dalgalı saç: başı saran kabuk, yüzü açık. Yönler ve ölçüler başın kemiğine göredir.
        static void Hair(Transform head, int option, float scale, Vector3 up, Vector3 forward)
        {
            if (option == 0) return;
            if (!hair)
            {
                const int Around = 72, Down = 26;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int j = 0; j <= Down; j++)
                    for (int i = 0; i <= Around; i++)
                    {
                        // a: 0 arkada, ±180 önde. Yanda ve arkada omuza iner, yüz boyunca açılıp alında saç çizgisinde biter.
                        float a = Mathf.Lerp(-180, 180, (float)i / Around), front = Mathf.InverseLerp(104, 156, Mathf.Abs(a));
                        float tip = -.158f + .016f * Mathf.Sin(a * .21f) + .009f * Mathf.Sin(a * .53f + 1);
                        float low = Mathf.Lerp(tip, .142f, front * front * (3 - 2 * front)), u = (float)j / Down;
                        float y = Mathf.Lerp(.224f, low, Mathf.Pow(u, 1.2f));
                        float cap = Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Clamp01((y - .105f) / .120f), 2)));
                        float r = y > .105f ? cap : 1 + .13f * Mathf.InverseLerp(.05f, -.12f, y) - .20f * Mathf.InverseLerp(-.10f, -.17f, y);
                        // Aşağı indikçe büyüyen dalga ve tutam olukları.
                        float loose = Mathf.InverseLerp(.13f, -.06f, y);
                        r *= 1 + .050f * loose * Mathf.Sin(a * .085f + y * 52) + .017f * (.35f + loose) * Mathf.Sin(a * .42f + y * 14);
                        float rad = a * Mathf.Deg2Rad;
                        v.Add(new Vector3(Mathf.Sin(rad) * .096f * r, y, -Mathf.Cos(rad) * .112f * r + .012f));
                        uv.Add(new Vector2((float)i / Around * 3, y * 1.6f));
                        if (i == Around || j == Down) continue;
                        int k = j * (Around + 1) + i, d = k + Around + 1;
                        t.AddRange(new[] { k, k + 1, d + 1, k, d + 1, d });
                    }
                var outer = new Mesh();
                outer.SetVertices(v);
                outer.SetTriangles(t, 0);
                outer.RecalculateNormals();
                var n = new List<Vector3>(outer.normals);
                Object.Destroy(outer);
                // Tepede ve alın ayrımında sıfırlanan normaller dışarı bakar; içi ayrı köşelerle ters yüzdür.
                int count = v.Count, faces = t.Count;
                for (int i = 0; i < count; i++) if (n[i].sqrMagnitude < .5f) n[i] = Vector3.up;
                for (int i = 0; i < count; i++) { v.Add(v[i]); uv.Add(uv[i]); n.Add(-n[i]); }
                for (int i = 0; i < faces; i += 3) t.AddRange(new[] { t[i] + count, t[i + 2] + count, t[i + 1] + count });
                hair = new Mesh { name = "Saç" };
                hair.SetVertices(v);
                hair.SetNormals(n);
                hair.SetUVs(0, uv);
                hair.SetTriangles(t, 0);
                hair.RecalculateBounds();
                strands = StreetKit.Lit(StreetKit.Tex(256, (x, y) =>
                {
                    float at = x + 5 * Mathf.Sin(y * .0491f);
                    float g = .62f + .30f * Mathf.PerlinNoise(at * .19f, y * .006f + 4) + .22f * Mathf.PerlinNoise(at * .61f + 9, y * .010f);
                    return new Color(g, g, g);
                }), .46f);
            }
            var h = Holder(head, head.position, Quaternion.LookRotation(forward, up), "Saç");
            var body = Vessel(h, "Saç", hair, PlaceKit.Tint(strands, HairColors[option])).transform;
            body.localScale = Vector3.one * scale / h.lossyScale.x;
            // Ruj ve küpeler.
            Ball(body, new(0, .031f, .1035f), new(.034f, .0095f, .010f), 0xa3182a);
            foreach (int s in new[] { -1, 1 }) Ball(body, new(s * .083f, .022f, .022f), Vector3.one * .015f, 0xe0b04a);
        }

        static Transform Holder(Transform bone, Vector3 world, Quaternion rotation, string name)
        {
            var t = new GameObject(Tag + " " + name).transform;
            t.SetPositionAndRotation(world, rotation);
            t.SetParent(bone, true);
            return t;
        }

        static void Necklace(Transform model, IReadOnlyDictionary<string, Transform> bones, int option, float scale, Vector3 up, Vector3 forward)
        {
            if (option == 0 || !bones.TryGetValue("Neck", out var neck)) return;
            var parent = bones.TryGetValue("Chest", out var chest) ? chest : neck;
            var right = Vector3.Cross(up, forward).normalized;
            // Halka boyun dibinden öne doğru eğik iner.
            var axis = (Quaternion.AngleAxis(-38f, right) * up).normalized;
            var center = neck.position - up * (.045f * scale) + forward * (.03f * scale);
            var h = Holder(parent, center, Quaternion.LookRotation(forward, axis), "Kolye");
            int bead = option switch { 1 => 0xd9ad4a, 2 => 0xc9ccd1, 3 => 0x1a1a1a, 4 => 0xd9731e, _ => 0xe0b24e };
            float size = (option == 4 ? .016f : option == 5 ? .011f : .0085f) * scale;
            int n = option == 4 ? 26 : 40;
            // Halka giysinin dış yüzeyine oturur: düzlemdeki her yön için yaka/ceket yüzeyinin uzaklığı ölçülür.
            var surface = SurfaceRadii(model, h, 48, .118f * scale, .03f * scale, .175f * scale);
            float Radius(float a) => surface[Mathf.RoundToInt(a / (Mathf.PI * 2) * surface.Length) % surface.Length] + size * .55f + .003f * scale;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                float r = Radius(a);
                var p = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r) / h.lossyScale.x;
                Ball(h, p, Vector3.one * size / h.lossyScale.x, bead);
            }
            var front = new Vector3(0, -.02f * scale, Radius(0) + .006f * scale) / h.lossyScale.x;
            switch (option)
            {
                case 2:
                    Disc(h, front, .034f * scale / h.lossyScale.x, .004f * scale / h.lossyScale.x, 0xd5d8dd).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case 3:
                    foreach (var (d, c) in new[] { (.036f, 0x1d4fb5), (.025f, 0xf2f2f2), (.015f, 0x3d8fe0), (.007f, 0x101010) })
                    {
                        var disc = Disc(h, front + new Vector3(0, 0, (.04f - d) * .02f * scale) / h.lossyScale.x,
                            d * scale / h.lossyScale.x, .004f * scale / h.lossyScale.x, c);
                        disc.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    break;
                case 5:
                    Box(h, front, new Vector3(.034f, .02f, .004f) * scale / h.lossyScale.x, 0xe6b955);
                    break;
            }
        }

        // Holder düzleminde (x-z) her açı dilimi için giysi/ten yüzeyinin merkeze en uzak noktası.
        // Düzleme yakın (±slab) köşeler sayılır; kollar gibi uzak parçalar (maxR) dışarıda kalır.
        static float[] SurfaceRadii(Transform model, Transform h, int bins, float fallback, float slab, float maxR)
        {
            var radii = new float[bins];
            var mesh = new Mesh();
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.sharedMesh) continue;
                skin.BakeMesh(mesh, true);
                var m = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                foreach (var v in mesh.vertices)
                {
                    var local = h.InverseTransformPoint(m.MultiplyPoint3x4(v)) * h.lossyScale.x;
                    if (Mathf.Abs(local.y) > slab) continue;
                    float r = new Vector2(local.x, local.z).magnitude;
                    if (r > maxR) continue;
                    int bin = Mathf.RoundToInt(Mathf.Atan2(local.x, local.z) / (Mathf.PI * 2) * bins + bins) % bins;
                    if (r > radii[bin]) radii[bin] = r;
                }
            }
            Object.Destroy(mesh);
            // Boş dilimler varsayılanı alır; komşularla yumuşatılır ki halka tırtıklı durmasın.
            var smooth = new float[bins];
            for (int i = 0; i < bins; i++)
            {
                float best = 0;
                for (int k = -2; k <= 2; k++) best = Mathf.Max(best, radii[(i + k + bins) % bins]);
                smooth[i] = best > 0 ? best : fallback;
            }
            return smooth;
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
                Disc(h, Vector3.zero, .027f * k, .009f * k, metal);
                if (option == 3) Ball(h, new Vector3(.013f * k, 0, 0), Vector3.one * .011f * k, 0xb3122a);
                return;
            }
            if (!bones.TryGetValue("RightLowerArm", out var arm) || !bones.TryGetValue("RightHand", out var hand)) return;
            var dir = (hand.position - arm.position).normalized;
            var b = Holder(arm, Vector3.Lerp(arm.position, hand.position, 1.0f), Quaternion.FromToRotation(Vector3.up, dir), "Bileklik");
            float s = scale / b.lossyScale.x;
            if (option == 5) { Disc(b, Vector3.zero, .088f * s, .016f * s, 0xe0b24e); return; }
            int[] colors = { 0xb3122a, 0xf2f2f2, 0x1d4fb5, 0xe0b24e, 0x101010 };
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16;
                Ball(b, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .042f * s, Vector3.one * .015f * s, colors[i % colors.Length]);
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
            Disc(h, Vector3.zero, .086f * k, .02f * k, band);
            var dial = Disc(h, new Vector3(0, 0, .044f * k), .04f * k, .010f * k, rim);
            dial.localRotation = Quaternion.Euler(90, 0, 0);
            var glass = Disc(h, new Vector3(0, 0, .0495f * k), .033f * k, .002f * k, face);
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
