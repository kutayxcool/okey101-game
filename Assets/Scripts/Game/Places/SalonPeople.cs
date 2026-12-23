using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kumar masasında ya da makinenin başında oturan konuk: fişiyle oynar, masaya eğilir, yanına gelene bakar.
    // Koordinatlar oturma yerinin yerelindedir (+Z masaya doğru), SeatedFigure ile aynı.
    internal sealed class Gambler : MonoBehaviour
    {
        SeatedFigure figure;
        System.Random rng;
        CasinoMachine machine;
        Vector3 restRight, restLeft, target, right, left;
        Vector2 look = new(0, -20), aim = new(0, -20);
        float nextLook, nextMove, moveUntil, lean, leanTo;
        bool shown = true;

        /// <summary>Dekor masasının verilen sandalyesine oturtur ("Sandalye" adlı çocuklar koltuk sırasındadır).</summary>
        internal static Gambler Seat(Transform table, int chair, int style, int look, int seed)
        {
            Transform at = null;
            int n = 0;
            foreach (Transform c in table)
                if (c.name == "Sandalye" && n++ == chair) { at = c; break; }
            if (!at) return null;
            var g = Place(table, at.localPosition + at.localRotation * new Vector3(0, 0, SeatedFigure.HipDepth - .05f), at.localEulerAngles.y, style, look, seed);
            if (!g) return null;
            float top = CardTable.Felt + .045f;
            g.Hands(new(.23f, top, -1.24f), new(-.25f, top, -1.25f));
            // Önünde duran fişler.
            var chips = Root(g.transform, "Fişler");
            var r = new System.Random(seed * 31 + 7);
            int[] colors = { 0x7c1018, 0x1f3f7a, 0x14603c, 0x16161a, 0xb8892f };
            for (int s = 0; s < 3; s++)
                for (int i = 0, high = 3 + r.Next(8); i < high; i++)
                    Disc(chips, new(-.07f + s * .062f, CardTable.Felt + .003f + i * .0052f, -1.10f + s % 2 * .04f), .054f, .0046f, colors[(s + seed) % 5]);
            Weld(chips, 0);
            return g;
        }

        internal static Gambler Place(Transform parent, Vector3 at, float yaw, int style, int look, int seed)
        {
            var seat = Root(parent, "Konuk", at);
            seat.localRotation = Quaternion.Euler(0, yaw, 0);
            var figure = SeatedFigure.Create(seat, style, false, 1.04f, look);
            if (figure == null) { Destroy(seat.gameObject); return null; }
            figure.Dress(look);
            var g = seat.gameObject.AddComponent<Gambler>();
            g.figure = figure;
            g.rng = new System.Random(seed * 7919 + 77);
            g.nextLook = Time.time + g.R(.2f, 3);
            g.nextMove = Time.time + g.R(1, 6);
            return g;
        }

        internal void Hands(Vector3 r, Vector3 l)
        {
            restRight = right = target = r;
            restLeft = left = l;
        }

        internal void Plays(CasinoMachine at) => machine = at;

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Update()
        {
            var eye = HouseMode.Eye;
            if (figure == null || !eye) return;
            var visitor = transform.InverseTransformPoint(eye.transform.position);
            if (!KiraathanePeople.Near(visitor, this, ref shown)) return;
            float now = Time.time, t = 1 - Mathf.Exp(-Time.deltaTime * 5);
            if (now >= nextLook)
            {
                var to = visitor - new Vector3(0, 1.25f, -SeatedFigure.HipDepth);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, flat = new Vector2(to.x, to.z).magnitude;
                double roll = rng.NextDouble();
                aim = flat < 2.6f && Mathf.Abs(yaw) < 75 && roll < .45 ? new(yaw, Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg)
                    : machine ? new(R(-7, 7), R(-22, -8)) : roll < .75 ? new(R(-16, 16), R(-34, -20)) : new(R(-44, 44), R(-8, 0));
                leanTo = R(-7, 7);
                nextLook = now + R(1.4f, 4.6f);
            }
            if (now >= nextMove)
            {
                // Makinede düğmeye basar, masada fiş sürer ya da elini çenesine götürür.
                if (machine)
                {
                    target = restRight + new Vector3(-.02f, -.03f, .06f);
                    aim = new(0, -10);
                    machine.Demo();
                    moveUntil = now + .5f;
                    nextMove = now + R(5, 9);
                }
                else if (rng.NextDouble() < .6)
                {
                    target = restRight + new Vector3(R(-.12f, .02f), .02f, R(.12f, .26f));
                    aim = new(R(-6, 6), -32);
                    moveUntil = now + R(.8f, 1.4f);
                    nextMove = now + R(4, 9);
                }
                else
                {
                    target = figure.Mouth + new Vector3(.03f, -.10f, .05f);
                    moveUntil = now + R(2.4f, 4.5f);
                    nextMove = moveUntil + R(3, 7);
                }
            }
            if (now >= moveUntil) target = restRight;
            look = Vector2.Lerp(look, aim, 1 - Mathf.Exp(-Time.deltaTime * 3));
            lean = Mathf.Lerp(lean, leanTo, 1 - Mathf.Exp(-Time.deltaTime * 1.4f));
            right = Vector3.Lerp(right, target, t);
            figure.Pose(look, t, default, lean);
            figure.MoveRight(right, 1);
            figure.MoveLeft(left, 1);
            figure.PoseRightFingers(now < moveUntil ? HandPose.TileGrip : HandPose.Relaxed, t);
        }
    }

    // Ayaktaki konukların üstündekiler: gece elbisesinin eteği, korumanın güneş gözlüğü ve kulaklığı.
    internal static class SalonDress
    {
        static Mesh skirt;

        // Modelin kendi dokusu (kıvrım, dikiş, gölge) kalır, yalnız rengi ve parlaklığı değişir.
        static readonly Dictionary<(Material, Color, float), Material> dyed = new();
        static Material Dye(Material cloth, Color color, float smooth, float metal = 0)
        {
            if (dyed.TryGetValue((cloth, color, smooth), out var made) && made) return made;
            made = new Material(cloth) { name = cloth.name };
            made.SetColor("_BaseColor", color);
            made.SetFloat("_Smoothness", smooth);
            made.SetFloat("_Metallic", metal);
            return dyed[(cloth, color, smooth)] = made;
        }

        static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>Altındaki herkese resmî kıyafet: koyu kumaş pantolon, boyalı deri ayakkabı; eşofman şeritleri ceketin rengine döner.</summary>
        internal static void Formal(Transform root, int legs = 0x17171c, int shoes = 0x0b0a0a)
        {
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                var jacket = System.Array.Find(mats, m => m && m.name.Contains("_Jacket"));
                var coat = jacket ? jacket.GetColor("_BaseColor") : Rgb(0x1c1c22);
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string n = mats[i].name;
                    var to = n.Contains("_Pants") ? Dye(mats[i], Rgb(legs), .24f)
                        : n.StartsWith("Genc_Trim") || n.StartsWith("Delikanli_Trim") || n.StartsWith("Delikanli_Shirt") ? Dye(mats[i], coat, .2f)
                        : n.Contains("_Shoes") || n.Contains("_Sole") ? Dye(mats[i], Rgb(shoes), .72f) : null;
                    if (!to) continue;
                    mats[i] = to;
                    any = true;
                }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// <summary>Ceketi verilen kumaşın rengine boyar: gece elbisesinin üstü, sahne kıyafeti.</summary>
        internal static void Top(Transform root, Material cloth)
        {
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && (mats[i].name.Contains("_Jacket") || mats[i].name.StartsWith("Genc_Trim")))
                    {
                        mats[i] = Dye(mats[i], cloth.GetColor("_BaseColor"), cloth.GetFloat("_Smoothness"), cloth.GetFloat("_Metallic"));
                        any = true;
                    }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// <summary>Baştan ele koyu yün: soyguncunun maskesi ve eldivenleri. Gözler açıkta kalır.</summary>
        internal static void Woollen(Transform root, int rgb)
        {
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && (mats[i].name.Contains("_Skin") || mats[i].name.Contains("_Hand") || mats[i].name.Contains("_Hair"))) mats[i] = Dye(mats[i], Rgb(rgb), .08f);
                r.sharedMaterials = mats;
            }
        }

        internal static void Gown(Bystander who, int rgb)
        {
            Put(who.transform, "Etek", Skirt, Finish(rgb, .46f)).localScale = new(1, Waist, 1);
            Put(who.transform, "Kemer", Tube(Arc(new(0, 1.045f * Waist, -.01f), .172f, 0, 330, 23), .012f, 6, true), Gold);
        }

        internal const float Waist = .886f; // eteğin beli kişinin beline iner

        /// <summary>Belden yere inen etek; belin altındaki köke göredir.</summary>
        internal static Mesh Skirt
        {
            get
            {
            if (!skirt)
            {
                const int Around = 48, Down = 12;
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int j = 0; j <= Down; j++)
                    for (int i = 0; i <= Around; i++)
                    {
                        float u = (float)j / Down, a = i * 2 * Mathf.PI / Around, fold = Mathf.InverseLerp(.25f, 1, u);
                        float r = Mathf.Lerp(.172f, .215f, Mathf.SmoothStep(0, 1, u * 3)) + .11f * fold * fold + .012f * fold * Mathf.Sin(a * 12);
                        v.Add(new(Mathf.Sin(a) * r, Mathf.Lerp(1.05f, .035f, u), Mathf.Cos(a) * r * .86f - .01f));
                        if (i == Around || j == Down) continue;
                        int k = j * (Around + 1) + i, d = k + Around + 1;
                        t.AddRange(new[] { k, d, d + 1, k, d + 1, k + 1 });
                    }
                skirt = new Mesh { name = "Etek" };
                skirt.SetVertices(v);
                skirt.SetTriangles(t, 0);
                skirt.RecalculateNormals();
                skirt.RecalculateBounds();
            }
            return skirt;
            }
        }

        internal static void Shades(Bystander who)
        {
            var head = who.Figure.Bone("Head");
            if (!head) return;
            var g = Root(who.transform, "Gözlük");
            g.position = head.position + who.transform.up * FaceRig.EyeUp + who.transform.forward * .193f;
            g.localScale = Vector3.one * 1.78f;
            var dark = Finish(0x07080a, .92f);
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Cam", Rounded(new(.056f, .036f, .012f), .0058f), dark, new(s * .033f, 0, 0)).localEulerAngles = new(0, s * 9, 0);
                HouseRoom.Line(g, new(s * .061f, .008f, -.004f), new(s * .089f, .004f, -.098f), .005f, 0x07080a);
            }
            Block(g, new(0, .006f, .002f), new(.016f, .006f, .006f), dark, 0x07080a);
            // Telsiz kulaklığının kıvrık teli.
            HouseRoom.Line(g, new(.090f, -.03f, -.100f), new(.074f, -.115f, -.095f), .003f, 0xd8d8d4);
            g.SetParent(head, true);
        }
    }

    // Salon orkestrasının çalgıcısı: çalgı gövdeye bağlıdır, eller her karede çalgının üstündedir.
    internal sealed class Musician : MonoBehaviour
    {
        internal enum Kind { Violin, Clarinet, Bass }
        Kind kind;
        DealerFigure figure;
        Transform bow;
        Vector3 shift;
        float phase;

        internal static void Add(Bystander who, Kind kind)
        {
            if (!who) return;
            var m = who.gameObject.AddComponent<Musician>();
            m.kind = kind;
            m.figure = who.Figure;
            m.phase = (int)kind * 1.7f;
            who.Shy = true;
            m.Build();
        }

        void Build()
        {
            var varnish = Finish(0x7a2f12, .82f);
            var ebony = Finish(0x120d0b, .7f);
            var g = Root(transform, "Çalgı");
            // Üflemeli ve yaylı çalgı çalanın ağzına, çenesine göre durur; kontrbas yerdedir, gövdenin biraz önündedir.
            var head = figure?.Bone("Head");
            var mouth = head ? transform.InverseTransformPoint(head.position) + new Vector3(0, FaceRig.MouthUp, FaceRig.MouthOut) : new Vector3(0, 1.525f, .135f);
            shift = kind == Kind.Bass ? new(0, 0, .07f) : mouth - new Vector3(0, 1.525f, .135f);
            // Keman ağzı kapatmasın: çenenin altına, köprücüğe yaslanır.
            if (kind == Kind.Violin) shift += new Vector3(0, -.062f, .012f);
            g.localPosition = shift;
            void Fiddle(Transform p, float size)
            {
                // Gövde: iki yuvarlak ve beli; ortası y=0, sap +Y.
                foreach (var (y, w, h) in new[] { (-.09f, .205f, .19f), (.095f, .165f, .165f), (.0f, .115f, .16f) })
                    Disc(p, new Vector3(0, y, 0) * size, w * size, .036f * size, 0x7a2f12).localRotation = Quaternion.Euler(90, 0, 0);
                foreach (var r in p.GetComponentsInChildren<Renderer>()) r.sharedMaterial = varnish;
                Block(p, new Vector3(0, .235f, .012f) * size, new Vector3(.024f, .30f, .018f) * size, ebony, 0x120d0b);
                Block(p, new Vector3(0, -.12f, .026f) * size, new Vector3(.034f, .10f, .008f) * size, ebony, 0x120d0b);
                Block(p, new Vector3(0, -.02f, .030f) * size, new Vector3(.042f, .005f, .022f) * size, Finish(0xd9b98a, .4f), 0xd9b98a);
                Ball(p, new Vector3(0, .40f, .0f) * size, new Vector3(.03f, .05f, .04f) * size, 0x7a2f12);
                for (int s = 0; s < 4; s++) HouseRoom.Line(p, new Vector3(-.009f + s * .006f, -.10f, .036f) * size, new Vector3(-.006f + s * .004f, .38f, .022f) * size, .0011f * size, 0xe8e2d4);
            }
            if (kind == Kind.Violin)
            {
                var v = Root(g, "Keman", new(-.135f, 1.475f, .235f));
                // Sap öne ve sola, tel yüzü yukarı bakar.
                v.localRotation = Quaternion.LookRotation(new(.12f, .95f, -.15f), new(-.50f, -.05f, .86f));
                Fiddle(v, .95f);
                bow = Root(g, "Yay");
                HouseRoom.Line(bow, new(-.36f, .012f, 0), new(.36f, .02f, 0), .008f, 0x5a2a12);
                HouseRoom.Line(bow, new(-.36f, 0, 0), new(.33f, 0, 0), .004f, 0xf0ead8);
                Box(bow, new(.335f, .008f, 0), new(.04f, .024f, .012f), 0x120d0b);
            }
            else if (kind == Kind.Clarinet)
            {
                mouth = new(0, 1.525f, .135f);
                Vector3 bell = new(0, 1.01f, .47f), along = (bell - mouth).normalized;
                Put(g, "Klarnet", Tube(new[] { mouth, mouth + along * .06f, mouth + along * .50f }, .0125f, 12), ebony);
                Put(g, "Ağızlık", Tube(new[] { mouth - along * .02f, mouth + along * .05f }, .008f, 10), ebony);
                var cone = Put(g, "Kalak", Turned(new Vector2(12, 0), new Vector2(14, -60), new Vector2(22, -92), new Vector2(34, -104), new Vector2(30, -106)), ebony, mouth + along * .49f);
                cone.localRotation = Quaternion.FromToRotation(Vector3.down, along);
                for (int i = 0; i < 9; i++)
                    Disc(g, mouth + along * (.11f + i * .042f) + new Vector3(0, .010f, .012f), .014f, .006f, 0xd8dce0).localRotation = Quaternion.FromToRotation(Vector3.up, new(0, .6f, .8f));
                foreach (float d in new[] { .10f, .27f, .46f }) Put(g, "Bilezik", Tube(Arc(Vector3.zero, .0135f, 0, 330, 11), .0025f, 5, true), Finish(0xd8dce0, .9f, .5f), mouth + along * d).localRotation = Quaternion.FromToRotation(Vector3.up, along);
            }
            else
            {
                var b = Root(g, "Kontrbas", new(-.10f, .66f, .47f));
                b.localRotation = Quaternion.LookRotation(new(.05f, .12f, .99f), new(-.02f, .99f, -.13f));
                Fiddle(b, 2.75f);
                HouseRoom.Line(b, new(0, -.5f, 0), new(0, -.66f, 0), .014f, 0xb9bec2);
            }
        }

        void Update()
        {
            float t = Time.time * 1.0f + phase;
            if (kind == Kind.Violin)
            {
                // Yay telin üstünde gidip gelir.
                float u = Mathf.Sin(t * 2.6f) + .18f * Mathf.Sin(t * 5.2f);
                Vector3 cross = new(-.155f, 1.505f, .28f), dir = new Vector3(.86f, -.10f, .50f).normalized;
                var hand = cross + dir * (.29f + .15f * u);
                bow.localPosition = hand - dir * .33f;
                bow.localRotation = Quaternion.FromToRotation(Vector3.right, dir);
                figure.RestSides(shift + new Vector3(-.295f, 1.44f + .006f * Mathf.Sin(t * 9), .505f), shift + hand + new Vector3(.02f, .0f, 0));
            }
            else if (kind == Kind.Clarinet)
                figure.RestSides(shift + new Vector3(-.035f, 1.345f + .006f * Mathf.Sin(t * 7), .285f), shift + new Vector3(.035f, 1.185f + .006f * Mathf.Sin(t * 6.1f), .395f));
            else
                figure.RestSides(new(-.13f, 1.34f - .10f * Mathf.PerlinNoise(t * .6f, 3), .44f), new(.02f + .035f * Mathf.Sin(t * 4.2f), .87f, .57f));
        }
    }

    // Piyanist taburede oturur, elleri klavyede gezinir. Yerel +Z piyanoya bakar.
    internal sealed class Pianist : MonoBehaviour
    {
        SeatedFigure figure;
        bool shown = true;

        internal static void Seat(Transform p, Vector3 stool, float yaw, int style, int look)
        {
            var seat = Root(p, "Piyanist", stool + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, SeatedFigure.HipDepth));
            seat.localRotation = Quaternion.Euler(0, yaw, 0);
            var figure = SeatedFigure.Create(seat, style, false, 1.02f, look);
            if (figure == null) { Destroy(seat.gameObject); return; }
            figure.Dress(look);
            seat.gameObject.AddComponent<Pianist>().figure = figure;
        }

        void Update()
        {
            var eye = HouseMode.Eye;
            if (!eye || !KiraathanePeople.Near(transform.InverseTransformPoint(eye.transform.position), this, ref shown)) return;
            float t = Time.time, k = 1 - Mathf.Exp(-Time.deltaTime * 8);
            const float Keys = .79f;
            Vector3 Hand(int s, float a) => new(s * (.20f + .16f * Mathf.PerlinNoise(t * .7f + a, a)), Keys + .02f * Mathf.Abs(Mathf.Sin(t * 5.2f + a)), -SeatedFigure.HipDepth + .53f);
            figure.Pose(new(7 * Mathf.Sin(t * .5f), -26 + 5 * Mathf.Sin(t * 1.1f)), k, default, 5 + 3 * Mathf.Sin(t * 1.05f));
            figure.MoveRight(Hand(1, 3), 1);
            figure.MoveLeft(Hand(-1, 8), 1);
            figure.PoseRightFingers(HandPose.TileGrip, k);
            figure.PoseLeftFingers(HandPose.TileGrip, k);
        }
    }

    // Salonun müziği: keman, klarnet, piyano ve kontrbasla ağır bir tango; kodla çalınır.
    internal static class SalonBand
    {
        const int Rate = 22050;
        static AudioClip clip;

        internal static AudioSource Play(Transform at)
        {
            var s = KiraathanePeople.Source(at.gameObject, 19);
            s.minDistance = 2.5f;
            s.clip = Tune();
            s.loop = true;
            s.volume = .15f * KiraathanePeople.Volume;
            return s;
        }

        static Task<float[]> score;

        /// <summary>Ezgi yol karanlığında arka planda yazılır, mekân kurulurken hazır olur.</summary>
        internal static void Compose() { if (!clip) score ??= Task.Run(Score); }

        internal static AudioClip Tune()
        {
            if (clip) return clip;
            Compose();
            var data = score.Result;
            score = null;
            clip = AudioClip.Create("Salon tangosu", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Score()
        {
            const float Beat = .54f;
            // Sekiz ölçülük iki bölüm, la minör; ölçü başına akor (kök, üçlü, beşli: la3'ten yarım ses).
            int[][] chords =
            {
                new[] { 0, 3, 7 }, new[] { 0, 3, 7 }, new[] { -5, -1, 2 }, new[] { -5, -1, 2 }, new[] { -5, -1, 5 }, new[] { -5, -1, 2 }, new[] { 0, 3, 7 }, new[] { 0, 3, 7 },
                new[] { 5, 8, 12 }, new[] { 5, 8, 12 }, new[] { 0, 3, 7 }, new[] { 0, 3, 7 }, new[] { -5, -1, 2 }, new[] { -4, 0, 3 }, new[] { 0, 3, 7 }, new[] { 0, 3, 7 },
            };
            // Ezgi: (vuruş, süre, ses).
            (float at, float len, int note)[] tune =
            {
                (0, 1.5f, 12), (1.5f, .5f, 11), (2, 1, 12), (3, 1, 15), (4, 2.5f, 7), (6.5f, .5f, 8), (7, 1, 7),
                (8, 1.5f, 11), (9.5f, .5f, 10), (10, 1, 11), (11, 1, 14), (12, 3, 5), (15, 1, 7),
                (16, 1.5f, 8), (17.5f, .5f, 7), (18, 1, 5), (19, 1, 14), (20, 1.5f, 11), (21.5f, .5f, 8), (22, 2, 7),
                (24, 1, 3), (25, 1, 7), (26, 1, 12), (27, 1, 15), (28, 3, 12),
                (32, 1.5f, 17), (33.5f, .5f, 15), (34, 1, 12), (35, 1, 8), (36, 2, 17), (38, 2, 20),
                (40, 1.5f, 19), (41.5f, .5f, 17), (42, 1, 15), (43, 1, 12), (44, 3, 15), (47, 1, 14),
                (48, 1.5f, 14), (49.5f, .5f, 12), (50, 1, 11), (51, 1, 8), (52, 1, 7), (53, 1, 8), (54, 2, 11),
                (56, 1.5f, 12), (57.5f, .5f, 7), (58, 1, 3), (59, 1, 2), (60, 3.4f, 0),
            };
            var data = new float[Mathf.RoundToInt(64 * Beat * Rate)];
            float Hz(int semi) => 220 * Mathf.Pow(2, semi / 12f);
            // voice: 0 yaylı, 1 klarnet, 2 piyano, 3 kontrbas
            void Note(float beat, float beats, int semi, int voice, float gain)
            {
                int from = Mathf.RoundToInt(beat * Beat * Rate), n = Mathf.RoundToInt(beats * Beat * Rate * (voice < 2 ? 1.04f : 1));
                float hz = Hz(semi), phase = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, end = (float)(n - i) / Rate;
                    float vib = voice == 0 ? 1 + .006f * Mathf.Sin(t * 35) * Mathf.Clamp01(t * 4) : 1;
                    phase += hz * vib / Rate;
                    float w = phase * 2 * Mathf.PI, s, e;
                    switch (voice)
                    {
                        case 0:
                            s = Mathf.Sin(w) + .46f * Mathf.Sin(2 * w) + .30f * Mathf.Sin(3 * w) + .17f * Mathf.Sin(4 * w) + .09f * Mathf.Sin(5 * w);
                            e = Mathf.Clamp01(t * 9) * Mathf.Clamp01(end * 10) * .55f;
                            break;
                        case 1:
                            s = Mathf.Sin(w) + .36f * Mathf.Sin(3 * w) + .14f * Mathf.Sin(5 * w);
                            e = Mathf.Clamp01(t * 20) * Mathf.Clamp01(end * 14) * .6f;
                            break;
                        case 2:
                            s = Mathf.Sin(w) + .42f * Mathf.Sin(2.003f * w) + .2f * Mathf.Sin(3.01f * w);
                            e = Mathf.Clamp01(t * 200) * Mathf.Exp(-t * 5.2f) * Mathf.Clamp01(end * 30);
                            break;
                        default:
                            s = Mathf.Sin(w) + .5f * Mathf.Sin(2 * w) + .22f * Mathf.Sin(3 * w);
                            e = Mathf.Clamp01(t * 90) * Mathf.Exp(-t * 3.1f) * Mathf.Clamp01(end * 30);
                            break;
                    }
                    data[(from + i) % data.Length] += gain * e * s;
                }
            }
            for (int bar = 0; bar < 16; bar++)
            {
                var c = chords[bar];
                float b = bar * 4;
                // Tango bası: bir, iki buçuk, üç, dört.
                foreach (var (d, k) in new[] { (0f, 0), (1.5f, 0), (2f, 2), (3f, 0) }) Note(b + d, .9f, c[k] - 24, 3, .30f);
                foreach (float d in new[] { 1f, 2f, 3f, 3.5f }) foreach (int s in c) Note(b + d, .45f, s, 2, d == 3.5f ? .05f : .075f);
            }
            for (int i = 0; i < tune.Length; i++)
            {
                var (at, len, note) = tune[i];
                bool second = at >= 32;
                Note(at, len, note + 12, second ? 0 : 1, .15f);
                Note(at, len, second ? note : note + 3 > 14 ? note - 5 : note, second ? 1 : 0, .06f);
            }
            float peak = 0;
            foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * .9f;
            return data;
        }
    }
}
