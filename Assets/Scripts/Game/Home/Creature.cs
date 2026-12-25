using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Kedi ve köpeğin gövdesi: kemikler boyunca dizilen yumuşak kapsüller tek yüzeyde kaynaştırılır, renkler
    // yüzeyin üstüne işlenir ve örgü kemiklere bağlanır. Yerel +Z önü gösterir, patiler y=0'a basar.
    internal sealed class Creature
    {
        internal const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, Tail = 5, Front = 8, Hind = 14;

        struct Limb { public Vector3 a, b; public float ra, rb; public int bone; }
        readonly List<Limb> limbs = new();
        readonly float blend;
        internal readonly Transform Root;
        internal readonly Transform[] Bones = new Transform[20];
        readonly Vector3[] rest = new Vector3[20];
        readonly Vector3[] joints = new Vector3[20];
        internal Transform EyeL, EyeR, LidL, LidR;
        internal Vector3 RestHips => rest[Hips];
        static readonly Mesh[] meshes = new Mesh[2];

        static readonly int[] Parents = { -1, 0, 1, 2, 3, 0, 5, 6, 2, 8, 9, 2, 11, 12, 0, 14, 15, 0, 17, 18 };
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        internal Creature(Transform parent, bool dog)
        {
            Root = Shapes.Root(parent, dog ? "Köpek" : "Kedi");
            blend = dog ? .045f : .020f;
            if (dog) Dog(); else Cat();
            for (int i = 0; i < 20; i++)
            {
                rest[i] = Parents[i] < 0 ? joints[i] : joints[i] - joints[Parents[i]];
                Bones[i] = Shapes.Root(Parents[i] < 0 ? Root : Bones[Parents[i]], "Kemik " + i, rest[i]);
            }
            int kind = dog ? 1 : 0;
            if (!meshes[kind]) meshes[kind] = Skin(dog);
            var skin = Shapes.Root(Root, "Post").gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = meshes[kind];
            skin.bones = Bones;
            skin.rootBone = Bones[Hips];
            skin.sharedMaterial = Coat(dog);
            skin.updateWhenOffscreen = true;
            Face(dog);
        }

        void Add(int bone, Vector3 a, Vector3 b, float ra, float rb) => limbs.Add(new Limb { bone = bone, a = a, b = b, ra = ra, rb = rb });

        void Cat()
        {
            joints[Hips] = V(0, .215f, -.14f);
            joints[Spine] = V(0, .212f, -.03f);
            joints[Chest] = V(0, .212f, .08f);
            joints[Neck] = V(0, .245f, .15f);
            joints[Head] = V(0, .295f, .195f);
            Add(Hips, V(0, .212f, -.17f), V(0, .205f, -.05f), .066f, .071f);
            Add(Spine, V(0, .205f, -.05f), V(0, .202f, .06f), .072f, .073f);
            Add(Chest, V(0, .202f, .06f), V(0, .222f, .125f), .074f, .062f);
            Add(Neck, V(0, .235f, .13f), V(0, .29f, .185f), .050f, .043f);
            Add(Head, V(0, .312f, .205f), V(0, .312f, .222f), .054f, .052f);
            Add(Head, V(0, .296f, .235f), V(0, .291f, .264f), .034f, .021f);
            foreach (int s in new[] { -1, 1 })
            {
                Add(Head, V(s * .018f, .296f, .248f), V(s * .014f, .293f, .262f), .020f, .017f); // yanaklar
                Add(Head, V(s * .029f, .350f, .200f), V(s * .043f, .394f, .192f), .021f, .004f); // kulak
                int f = s < 0 ? Front : Front + 3, h = s < 0 ? Hind : Hind + 3;
                joints[f] = V(s * .042f, .19f, .105f);
                joints[f + 1] = V(s * .046f, .115f, .085f);
                joints[f + 2] = V(s * .046f, .035f, .098f);
                Add(f, joints[f], joints[f + 1], .036f, .022f);
                Add(f + 1, joints[f + 1], joints[f + 2], .021f, .0155f);
                Add(f + 2, V(s * .046f, .022f, .102f), V(s * .046f, .018f, .122f), .0185f, .0175f);
                joints[h] = V(s * .040f, .20f, -.145f);
                joints[h + 1] = V(s * .052f, .125f, -.095f);
                joints[h + 2] = V(s * .050f, .072f, -.175f);
                Add(h, joints[h], joints[h + 1], .052f, .031f);
                Add(h + 1, joints[h + 1], joints[h + 2], .025f, .0155f);
                Add(h + 2, joints[h + 2], V(s * .050f, .024f, -.150f), .0145f, .015f);
                Add(h + 2, V(s * .050f, .020f, -.148f), V(s * .050f, .017f, -.125f), .0175f, .0165f);
            }
            joints[Tail] = V(0, .235f, -.215f);
            joints[Tail + 1] = V(0, .262f, -.305f);
            joints[Tail + 2] = V(0, .315f, -.375f);
            Add(Tail, joints[Tail], joints[Tail + 1], .021f, .0175f);
            Add(Tail + 1, joints[Tail + 1], joints[Tail + 2], .0175f, .016f);
            Add(Tail + 2, joints[Tail + 2], V(0, .395f, -.405f), .016f, .013f);
        }

        void Dog()
        {
            joints[Hips] = V(0, .46f, -.25f);
            joints[Spine] = V(0, .46f, -.04f);
            joints[Chest] = V(0, .46f, .14f);
            joints[Neck] = V(0, .53f, .27f);
            joints[Head] = V(0, .645f, .355f);
            Add(Hips, V(0, .455f, -.29f), V(0, .445f, -.08f), .105f, .108f);
            Add(Spine, V(0, .445f, -.08f), V(0, .43f, .10f), .110f, .130f);
            Add(Chest, V(0, .43f, .10f), V(0, .46f, .22f), .135f, .115f);
            Add(Neck, V(0, .50f, .23f), V(0, .63f, .335f), .098f, .080f);
            Add(Head, V(0, .672f, .365f), V(0, .670f, .400f), .086f, .080f);
            Add(Head, V(0, .642f, .430f), V(0, .628f, .535f), .055f, .036f);
            foreach (int s in new[] { -1, 1 })
            {
                Add(Head, V(s * .068f, .722f, .355f), V(s * .108f, .690f, .355f), .024f, .024f);
                Add(Head, V(s * .108f, .690f, .355f), V(s * .116f, .628f, .365f), .025f, .016f);
                int f = s < 0 ? Front : Front + 3, h = s < 0 ? Hind : Hind + 3;
                joints[f] = V(s * .082f, .42f, .19f);
                joints[f + 1] = V(s * .088f, .265f, .155f);
                joints[f + 2] = V(s * .088f, .075f, .172f);
                Add(f, joints[f], joints[f + 1], .068f, .044f);
                Add(f + 1, joints[f + 1], joints[f + 2], .038f, .028f);
                Add(f + 2, V(s * .088f, .046f, .180f), V(s * .088f, .034f, .215f), .034f, .032f);
                joints[h] = V(s * .078f, .43f, -.25f);
                joints[h + 1] = V(s * .098f, .275f, -.165f);
                joints[h + 2] = V(s * .094f, .155f, -.315f);
                Add(h, joints[h], joints[h + 1], .092f, .054f);
                Add(h + 1, joints[h + 1], joints[h + 2], .044f, .027f);
                Add(h + 2, joints[h + 2], V(s * .094f, .05f, -.275f), .026f, .027f);
                Add(h + 2, V(s * .094f, .042f, -.270f), V(s * .094f, .033f, -.232f), .033f, .031f);
            }
            joints[Tail] = V(0, .515f, -.37f);
            joints[Tail + 1] = V(0, .625f, -.445f);
            joints[Tail + 2] = V(0, .725f, -.420f);
            Add(Tail, joints[Tail], joints[Tail + 1], .040f, .040f);
            Add(Tail + 1, joints[Tail + 1], joints[Tail + 2], .040f, .038f);
            Add(Tail + 2, joints[Tail + 2], V(0, .748f, -.325f), .037f, .026f);
        }

        static float Capsule(in Limb l, Vector3 p)
        {
            var ab = l.b - l.a;
            float t = Mathf.Clamp01(Vector3.Dot(p - l.a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
            return (p - l.a - ab * t).magnitude - Mathf.Lerp(l.ra, l.rb, t);
        }

        float Field(Vector3 p)
        {
            float d = 1;
            for (int i = 0; i < limbs.Count; i++)
            {
                float e = Capsule(limbs[i], p), h = Mathf.Max(0, blend - Mathf.Abs(d - e)) / blend;
                d = Mathf.Min(d, e) - h * h * blend * .25f;
            }
            return d;
        }

        Vector3 Slope(Vector3 p)
        {
            const float e = .003f;
            return new Vector3(Field(p + V(e, 0, 0)) - Field(p - V(e, 0, 0)), Field(p + V(0, e, 0)) - Field(p - V(0, e, 0)), Field(p + V(0, 0, e)) - Field(p - V(0, 0, e))).normalized;
        }

        // Alanın sıfır yüzeyi (surface nets): her sınır hücresine bir köşe, her kesilen kenara bir dörtgen.
        Mesh Skin(bool dog)
        {
            float cell = dog ? .0145f : .0075f;
            Vector3 lo = Vector3.one * 9, hi = -lo;
            foreach (var l in limbs)
            {
                float r = Mathf.Max(l.ra, l.rb) + blend;
                lo = Vector3.Min(lo, Vector3.Min(l.a, l.b) - Vector3.one * r);
                hi = Vector3.Max(hi, Vector3.Max(l.a, l.b) + Vector3.one * r);
            }
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            var f = new float[nx * ny * nz];
            int At(int x, int y, int z) => (z * ny + y) * nx + x;
            // Yüzeyden uzak bloklar tek ölçümle dolar; yalnız yüzeye yakın hücreler tek tek hesaplanır.
            const int Pack = 5;
            System.Threading.Tasks.Parallel.For(0, (nz + Pack - 1) / Pack, k =>
            {
                for (int y0 = 0; y0 < ny; y0 += Pack) for (int x0 = 0; x0 < nx; x0 += Pack)
                {
                    float mid = Field(lo + V(x0 + 2, y0 + 2, k * Pack + 2) * cell);
                    bool far = Mathf.Abs(mid) > cell * 3.5f + blend;
                    for (int z = k * Pack; z < Mathf.Min(nz, (k + 1) * Pack); z++) for (int y = y0; y < Mathf.Min(ny, y0 + Pack); y++) for (int x = x0; x < Mathf.Min(nx, x0 + Pack); x++)
                        f[At(x, y, z)] = far ? mid : Field(lo + V(x, y, z) * cell);
                }
            });
            var index = new int[f.Length];
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int z = 0; z + 1 < nz; z++) for (int y = 0; y + 1 < ny; y++) for (int x = 0; x + 1 < nx; x++)
            {
                index[At(x, y, z)] = -1;
                var sum = Vector3.zero;
                int n = 0;
                void Edge(int ax, int ay, int az, int bx, int by, int bz)
                {
                    float p = f[At(x + ax, y + ay, z + az)], q = f[At(x + bx, y + by, z + bz)];
                    if (p < 0 == q < 0) return;
                    sum += Vector3.Lerp(V(ax, ay, az), V(bx, by, bz), p / (p - q));
                    n++;
                }
                for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { Edge(0, a, b, 1, a, b); Edge(a, 0, b, a, 1, b); Edge(a, b, 0, a, b, 1); }
                if (n == 0) continue;
                index[At(x, y, z)] = v.Count;
                v.Add(lo + (V(x, y, z) + sum / n) * cell);
            }
            for (int z = 1; z + 1 < nz; z++) for (int y = 1; y + 1 < ny; y++) for (int x = 1; x + 1 < nx; x++)
            {
                bool inside = f[At(x, y, z)] < 0;
                void Quad(int a, int b, int c, int d, bool flip)
                {
                    if (flip) t.AddRange(new[] { a, c, b, a, d, c }); else t.AddRange(new[] { a, b, c, a, c, d });
                }
                if (inside != f[At(x + 1, y, z)] < 0) Quad(index[At(x, y - 1, z - 1)], index[At(x, y, z - 1)], index[At(x, y, z)], index[At(x, y - 1, z)], !inside);
                if (inside != f[At(x, y + 1, z)] < 0) Quad(index[At(x - 1, y, z - 1)], index[At(x - 1, y, z)], index[At(x, y, z)], index[At(x, y, z - 1)], !inside);
                if (inside != f[At(x, y, z + 1)] < 0) Quad(index[At(x - 1, y - 1, z)], index[At(x, y - 1, z)], index[At(x, y, z)], index[At(x - 1, y, z)], !inside);
            }
            var normals = new Vector3[v.Count];
            var uv = new Vector2[v.Count];
            var weights = new BoneWeight[v.Count];
            System.Threading.Tasks.Parallel.For(0, v.Count, i =>
            {
                var p = v[i];
                normals[i] = Slope(p);
                uv[i] = new(Mathf.Clamp(dog ? DogTone(p, normals[i]) : CatTone(p, normals[i]), .01f, .99f), .5f);
                // Yakın kemikler köşeyi paylaşır.
                var w = new float[20];
                float near = 9, soft = blend * .42f;
                foreach (var l in limbs) near = Mathf.Min(near, Capsule(l, p));
                foreach (var l in limbs) w[l.bone] = Mathf.Max(w[l.bone], Mathf.Exp(-(Capsule(l, p) - near) / soft));
                var b = new BoneWeight();
                float total = 0;
                for (int k = 0; k < 4; k++)
                {
                    int best = 0;
                    for (int j = 1; j < 20; j++) if (w[j] > w[best]) best = j;
                    float g = w[best] < .03f ? 0 : w[best];
                    w[best] = -1;
                    total += g;
                    switch (k)
                    {
                        case 0: b.boneIndex0 = best; b.weight0 = g; break;
                        case 1: b.boneIndex1 = best; b.weight1 = g; break;
                        case 2: b.boneIndex2 = best; b.weight2 = g; break;
                        default: b.boneIndex3 = best; b.weight3 = g; break;
                    }
                }
                b.weight0 /= total; b.weight1 /= total; b.weight2 /= total; b.weight3 /= total;
                weights[i] = b;
            });
            var m = new Mesh { name = dog ? "Köpek" : "Kedi", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v);
            m.normals = normals;
            m.uv = uv;
            m.SetTriangles(t, 0);
            m.boneWeights = weights;
            var bind = new Matrix4x4[20];
            for (int i = 0; i < 20; i++) bind[i] = Matrix4x4.Translate(-joints[i]);
            m.bindposes = bind;
            m.RecalculateBounds();
            return m;
        }

        // Renk şeridinde yer: 0 açık, .5 post rengi, 1 koyu.
        static float CatTone(Vector3 p, Vector3 n)
        {
            float x = Mathf.Abs(p.x), tone = .5f;
            float Stripe(float along, float width) => Mathf.SmoothStep(0, 1, (Mathf.Cos(along) - width) / (1 - width) * 1.6f);
            if (p.z < -.225f) tone += .46f * Stripe((p.y * .7f - p.z) * 118, .1f);                       // kuyruk halkaları
            else if (p.y > .16f && p.z < .15f) tone += .42f * Stripe(p.z * 128 + x * 26 + Mathf.Sin(p.y * 60) * .5f, .05f) * Mathf.Clamp01((p.y - .165f) * 22);
            else if (p.y is > .05f and < .16f) tone += .30f * Stripe(p.y * 190, .25f);                  // bacak halkaları
            if (p.z > .15f && p.y > .325f && x < .034f) tone += .42f * Stripe(p.x * 260, .1f) * Mathf.Clamp01((p.y - .33f) * 40); // alın çizgileri
            if (p.z > .15f && x > .034f && p.y is > .28f and < .33f) tone += .30f * Stripe(p.y * 330 + p.z * 90, .3f);
            // Beyaz: karın, göğüs, çene ve patiler.
            float white = Mathf.Max(Mathf.Clamp01((-n.y - .35f) * 2.4f) * (p.y > .1f && p.y < .27f ? 1 : 0),
                Mathf.Max(Mathf.Clamp01((.045f - p.y) * 60), Mathf.Clamp01((.303f - p.y) * 55) * Mathf.Clamp01((p.z - .236f) * 70)));
            white = Mathf.Max(white, Mathf.Clamp01((n.z - .35f) * 3) * Mathf.Clamp01((p.z - .14f) * 60) * (p.y > .15f && p.y < .262f ? 1 : 0));
            return Mathf.Lerp(tone, .04f, white);
        }

        static float DogTone(Vector3 p, Vector3 n)
        {
            float tone = .46f + .08f * Mathf.Clamp01(n.y) - .22f * Mathf.Clamp01(-n.y) - .20f * Mathf.Clamp01((.22f - p.y) * 6);
            float mask = Mathf.Clamp01((p.z - .445f) * 16) * (p.y > .5f ? 1 : 0);
            float ear = Mathf.Clamp01((Mathf.Abs(p.x) - .078f) * 26) * (p.y > .58f && p.z > .28f ? 1 : 0);
            float tip = p.z < -.28f && p.y > .60f ? Mathf.Clamp01((p.y - .69f) * 12) * .3f : 0;
            return Mathf.Max(tone + tip, Mathf.Max(mask, ear * .93f));
        }

        static readonly Material[] coats = new Material[2];
        static Material Coat(bool dog)
        {
            int k = dog ? 1 : 0;
            if (coats[k]) return coats[k];
            Color light = dog ? new(.92f, .86f, .74f) : new(.95f, .93f, .89f), mid = dog ? new(.74f, .61f, .44f) : new(.50f, .42f, .33f), dark = dog ? new(.07f, .055f, .05f) : new(.13f, .10f, .08f);
            var tex = new Texture2D(128, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 128; x++)
            {
                float u = x / 127f;
                var c = u < .5f ? Color.Lerp(light, mid, u * 2) : Color.Lerp(mid, dark, u * 2 - 1);
                c.a = 1;
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false, true);
            var m = new Material(Bootstrap.Current.lit) { name = dog ? "Köpek postu" : "Kedi postu" };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", .12f);
            return coats[k] = m;
        }

        // Verilen noktadan dışarı doğru yüzeye çıkar.
        Vector3 Surface(Vector3 from, Vector3 dir)
        {
            dir.Normalize();
            for (int i = 0; i < 60; i++)
            {
                float d = Field(from);
                if (d > -.0004f) break;
                from += dir * Mathf.Max(.0004f, -d * .7f);
            }
            return from;
        }

        void Face(bool dog)
        {
            var head = Bones[Head];
            Vector3 H(Vector3 p) => p - joints[Head];
            float size = dog ? 1.45f : 1;
            Transform Eye(int s, out Transform lid)
            {
                var from = dog ? V(s * .022f, .690f, .400f) : V(s * .012f, .316f, .215f);
                var dir = dog ? V(s * .42f, .10f, 1) : V(s * .46f, .08f, 1);
                var at = Surface(from, dir);
                var eye = Shapes.Root(head, "Göz", H(at));
                eye.localRotation = Quaternion.LookRotation(dir);
                Ball(eye, V(0, 0, -.0066f * size), Vector3.one * .0225f * size, dog ? 0x5a3517 : 0xb9c04a);
                Ball(eye, V(0, 0, .0010f * size), dog ? V(.015f, .015f, .0085f) * size * .9f : V(.0062f, .0165f, .0082f), 0x050505);
                Ball(eye, V(s * -.0028f, .0036f, .0040f) * size, Vector3.one * .0026f * size, 0xffffff, true);
                lid = Shapes.Root(head, "Göz kapağı", H(at));
                lid.localRotation = eye.localRotation;
                Ball(lid, V(0, 0, -.0066f * size), Vector3.one * .0242f * size, dog ? 0xa87b48 : 0x7a6650);
                Box(lid, V(0, -.002f, .0048f * size), V(.016f, .0016f, .0024f) * size, 0x1a120c);
                lid.gameObject.SetActive(false);
                return eye;
            }
            EyeL = Eye(-1, out LidL);
            EyeR = Eye(1, out LidR);
            var nose = Surface(dog ? V(0, .640f, .50f) : V(0, .298f, .255f), dog ? V(0, .15f, 1) : V(0, .12f, 1));
            Ball(head, H(nose) + V(0, 0, -.002f), dog ? V(.042f, .030f, .026f) : V(.0145f, .0095f, .009f), dog ? 0x0c0a0a : 0xc9786e);
            if (dog)
            {
                // Tasma ve künye.
                var ring = Shapes.Root(Bones[Neck], "Tasma", V(0, .045f, .030f));
                ring.localEulerAngles = V(40, 0, 0);
                PlaceKit.Put(ring, "Kayış", PlaceKit.Tube(PlaceKit.Arc(Vector3.zero, .098f, 0, 345, 23), .011f, 7, true), PlaceKit.Finish(0xa8201c, .35f));
                Disc(ring, V(0, -.022f, .100f), .036f, .004f, 0xe0b040).localEulerAngles = V(90, 0, 0);
            }
            else
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 3; i++)
                        HouseRoom.Line(head, H(V(s * .018f, .296f - i * .004f, .268f)), H(V(s * .078f, .304f - i * .011f, .262f - i * .004f)), .0009f, 0xf4f0ea);
        }

        internal void Blink(bool closed)
        {
            if (LidL.gameObject.activeSelf == closed) return;
            LidL.gameObject.SetActive(closed);
            LidR.gameObject.SetActive(closed);
        }
    }
}
