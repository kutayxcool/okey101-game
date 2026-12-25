using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Döşeme eşyasının modeli ve boyaları. Köken eşyanın zemindeki (tabloda duvardaki) ortasıdır, +Z önüdür.
    // Renk değişince yalnızca boyalar değişir; biçim değişince eşya yeniden kurulur.
    internal sealed class DecorBody : MonoBehaviour
    {
        internal DecorItem Item { get; private set; }
        internal Dye A, B;
        internal Light Lamp;
        internal readonly List<Transform> Chairs = new();   // masanın sandalyeleri, Guest.Seat sırasıyla
        internal float Top = .76f;                          // masanın üst yüzü
        internal readonly List<Transform> Moving = new();   // birleştirilmeyen canlı parçalar
        internal readonly List<Vector3> Cells = new();      // vitrinde paket yerleri

        /// <summary>Eşyayı kurar. show: vitrin görüntüsü içindir; ışık ve çarpışma kurulmaz.</summary>
        internal static DecorBody Make(Transform parent, DecorItem item, bool show = false)
        {
            var good = DecorShop.Of(item.id);
            var g = Root(parent, good.Name);
            var body = g.gameObject.AddComponent<DecorBody>();
            body.Item = item;
            DecorKit.Build(g, body, item);
            Weld(g, 0, body.Moving.ToArray());
            if (show)
            {
                if (item.id == DecorShop.Showcase) for (int i = 0; i < body.Cells.Count; i++) PackArt.Put(g, body.Cells[i], i / 3 % 4, i % 5 == 0 ? 3 : 1);
                foreach (var l in g.GetComponentsInChildren<Light>()) l.enabled = false;
                foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            body.Recolor();
            return body;
        }

        /// <summary>Evin hazır duran bir parçasını düzenlenebilir yapar.</summary>
        internal static DecorBody Wrap(Transform anchor, DecorItem item)
        {
            var body = anchor.gameObject.AddComponent<DecorBody>();
            body.Item = item;
            return body;
        }
        internal void Hand(DecorItem item) => Item = item;

        internal void Recolor()
        {
            int a = DecorShop.HueOf(Item), b = DecorShop.Hue2Of(Item);
            if (a >= 0) A?.Set(a, b);
            if (b >= 0) B?.Set(b);
            if (Lamp && DecorShop.Of(Item.id).Group == DecorGroup.Light && a >= 0) Lamp.color = Color.Lerp(Dye.Rgb(a), new Color(1, .86f, .62f), Item.id == 16 ? .1f : .75f);
        }

        void OnDestroy() { A?.Free(); B?.Free(); }
    }

    internal static partial class DecorKit
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static readonly int[] books = { 0x7a2a24, 0x24466a, 0x3a5a34, 0x8a6a2a, 0x5a2a4a, 0xc8b48a, 0x2a2a34, 0x9a4a2a };

        internal static void Build(Transform g, DecorBody d, DecorItem item)
        {
            var good = DecorShop.Of(item.id);
            int a = DecorShop.HueOf(item), b = DecorShop.Hue2Of(item);
            var r = new System.Random(item.id * 31 + 7);
            Dye New(string name, int c, float smooth = -1, float metal = 0, float glow = 0) => new(name, Mathf.Max(0, c), -1, smooth, metal, glow);
            switch (item.id)
            {
                case 0: d.A = New("çuha", a); d.B = New("ahşap", b); CardTable(g, d); break;
                case 1: d.A = New("mermer", a); d.B = New("ahşap", b); MarbleTable(g, d); break;
                case 2: d.A = New("ahşap", a); d.B = New("ahşap", b); RoundTable(g, d); break;
                case 3: d.A = New("düz", a, .55f); d.B = New("düz", b, .5f, item.style == 4 ? .6f : 0); Formica(g, d); break;
                case 4: d.A = New("kumaş", a); d.B = New("ahşap", b); ClothTable(g, d); break;
                case 5: case 6: case 7: case 8:
                    d.A = new Dye($"halı {item.style} {Mathf.RoundToInt(good.Wide * 10)} {Mathf.RoundToInt(good.Deep * 10)}{(item.id == 8 ? " y" : "")}", a, b);
                    Rug(g, d, good.Wide, good.Deep, item.id == 8);
                    break;
                case 9: case 10: d.A = New("ahşap", a, .5f, item.id == 10 ? .3f : 0); Picture(g, d, good.Wide, good.Deep, item.style, item.id == 10); break;
                case 11: d.A = New("düz", a, .6f, .3f); Mirror(g, d); break;
                case 12: d.A = New("ahşap", a); Clock(g, d); break;
                case 13: d.A = New("ahşap", a, .6f); Saz(g, d); break;
                case 14: d.A = New("düz", a, .85f); Bead(g, d); break;
                case 15: d.A = New("ahşap", a); Shelf(g, d, r); break;
                case 16: d.A = New("düz", a, glow: 2.2f); Neon(g, d); break;
                case 17: d.A = New("düz", a, .6f, .35f); WallLamp(g, d); break;
                case 18: d.A = New("kumaş", a, glow: 1.15f); d.B = New("düz", b, .6f, .35f); FloorLamp(g, d); break;
                case 19: d.A = New("sıva", a); Rubber(g, d, r); break;
                case 20: d.A = New("sıva", a, .4f); Palm(g, d, r); break;
                case 21: d.A = New("düz", a, .8f); d.B = New("düz", b, .25f); Flowers(g, d, r); break;
                case 22: d.A = New("ahşap", a); Ivy(g, d, r); break;
                case 23: d.A = New("düz", a, .72f, .45f); d.B = New("ahşap", b); Samovar(g, d); break;
                case 24: d.A = New("düz", a, .7f, .45f); d.B = New("ahşap", b); Gramophone(g, d); break;
                case 25: d.A = New("ahşap", a); Aquarium(g, d, r); break;
                case 26: d.A = New("ahşap", a); Books(g, d, r); break;
                case 27: d.A = New("düz", a, .4f, .2f); Stove(g, d); break;
                case 28: d.A = New("ahşap", a); d.B = New("kumaş", b); Screen(g, d); break;
                case 29: d.A = New("ahşap", a); CoatStand(g, d); break;
                case 30: d.A = New("ahşap", a); d.B = New("ahşap", b); Chess(g, d); break;
                case 31: d.A = New("kumaş", a); d.B = New("ahşap", b); Sofa(g, d); break;
                case 32: d.A = New("kumaş", a); d.B = New("ahşap", b); Armchair(g, d); break;
                case 33: d.A = New("ahşap", a); SideTable(g, d); break;
                case 34: d.A = New("kumaş", a); Pouf(g, d); break;
                default: BuildCafe(g, d, item, a, b, r); break;
            }
        }

        static Transform Block3(Transform g, Vector3 c, Vector3 s, Material m) => Block(g, c, s, m, 0xffffff);
        static void Stop(Transform g, float w, float h, float d, float y = 0) => StreetKit.Blocker(g, P(0, y + h / 2, 0), P(w, h, d));

        // ---------- Sandalyeler ----------

        static Mesh leg, chairPad;
        static void Leg(Transform p, float x, float z, float h, Material m, float thick = 1)
        {
            leg = leg ? leg : Turned(new Vector2(0, 1000), new Vector2(26, 1000), new Vector2(28, 930), new Vector2(18, 900), new Vector2(25, 870), new Vector2(20, 500), new Vector2(15, 60), new Vector2(19, 30), new Vector2(17, 0), new Vector2(0, 0));
            Put(p, "Ayak", leg, m, P(x, 0, z)).localScale = P(thick, h, thick);
        }

        internal static Transform Chair(Transform p, Vector3 at, float yaw, int style, Material m)
        {
            if (style == 2) return Thonet(p, at, yaw, 0, m);
            var c = Group(p, "Sandalye", at, yaw);
            switch (style)
            {
                case 0: // Ahşap: dolu oturak, üç yatay kuşaklı sırt
                case 1: // Hasır: örgü oturak
                    if (style == 0) Soft(c, P(0, .452f, 0), P(.41f, .04f, .40f), .015f, m);
                    else
                    {
                        Soft(c, P(0, .452f, 0), P(.36f, .035f, .35f), .014f, straw ??= StrawSeat());
                        foreach (int s in new[] { -1, 1 }) { Block3(c, P(s * .19f, .45f, 0), P(.03f, .04f, .40f), m); Block3(c, P(0, .45f, s * .185f), P(.38f, .04f, .03f), m); }
                    }
                    foreach (int x in new[] { -1, 1 })
                    {
                        Leg(c, x * .175f, .165f, .44f, m, .8f);
                        Put(c, "Dikme", Tube(Smooth(3, P(x * .175f, 0, -.19f), P(x * .175f, .45f, -.175f), P(x * .172f, .72f, -.205f), P(x * .168f, .93f, -.255f)), .0155f), m);
                        Block3(c, P(x * .175f, .2f, 0), P(.018f, .022f, .34f), m);
                    }
                    Block3(c, P(0, .26f, .165f), P(.34f, .022f, .018f), m);
                    for (int i = 0; i < 3; i++) Soft(c, P(0, .62f + i * .125f, -.193f - i * .022f), P(.33f, i == 2 ? .085f : .05f, .018f), .008f, m).localEulerAngles = P(-8, 0, 0);
                    break;
                case 3: // Döşemeli: rengi kumaşın
                {
                    var frame = Finish(0x3a2214, .5f);
                    foreach (int x in new[] { -1, 1 }) { Leg(c, x * .18f, .17f, .42f, frame, .85f); Leg(c, x * .18f, -.18f, .42f, frame, .85f); }
                    Block3(c, P(0, .415f, 0), P(.42f, .05f, .41f), frame);
                    Soft(c, P(0, .468f, .005f), P(.44f, .085f, .43f), .036f, m);
                    Soft(c, P(0, .76f, -.225f), P(.42f, .46f, .07f), .034f, m).localEulerAngles = P(-8, 0, 0);
                    foreach (int x in new[] { -1, 1 }) for (int k = 0; k < 2; k++) Ball(c, P(x * .09f, .70f + k * .14f, -.182f - k * .02f), Vector3.one * .018f, 0xc8a050);
                    foreach (int x in new[] { -1, 1 }) Block3(c, P(x * .185f, .5f, -.215f), P(.03f, .16f, .03f), frame);
                    break;
                }
                default: // Metal: delikli sac oturak, tek parça boru
                {
                    foreach (int x in new[] { -1, 1 })
                    {
                        Put(c, "Boru", Tube(Smooth(4, P(x * .20f, 0, .20f), P(x * .185f, .43f, .16f), P(x * .185f, .455f, .1f), P(x * .185f, .455f, -.14f), P(x * .185f, .52f, -.19f), P(x * .175f, .84f, -.24f)), .012f), m);
                        Put(c, "Ayak", Tube(new[] { P(x * .185f, .45f, -.12f), P(x * .205f, 0, -.22f) }, .012f), m);
                    }
                    Soft(c, P(0, .462f, 0), P(.38f, .022f, .37f), .01f, m);
                    Soft(c, P(0, .77f, -.232f), P(.37f, .16f, .02f), .009f, m).localEulerAngles = P(-8, 0, 0);
                    Block3(c, P(0, .60f, -.205f), P(.35f, .02f, .014f), m);
                    foreach (int x in new[] { -1, 1 }) Disc(c, P(x * .2f, .012f, .2f), .034f, .024f, 0x1a1a1a);
                    break;
                }
            }
            StreetKit.Blocker(c, P(0, .4f, 0), P(.40f, .8f, .40f));
            return c;
        }
        static Material straw;
        static Material StrawSeat() => new Dye("hasır", 0xcfae6c).M;

        // Dört sandalye: 0 masanın +Z yanında, sonra saat yönünde. Hepsi masaya bakar.
        static void Chairs(Transform g, DecorBody d, float reach)
        {
            for (int i = 0; i < 4; i++)
            {
                var at = Quaternion.Euler(0, i * 90, 0) * Vector3.forward * (reach + .30f);
                float turn = (((i * 37 + d.Item.id * 11) % 9) - 4) * 1.3f;
                Chair(g, at, i * 90 + 180 + turn, d.Item.style, d.B.M);
                // Oturma yeri: masa kaynatılırken sandalyenin kökü silinmesin diye ayrı bir işaret.
                var seat = Group(g, "Yer " + i, at, i * 90 + 180 + turn);
                d.Chairs.Add(seat);
                d.Moving.Add(seat);
            }
        }

        // ---------- Masalar ----------

        static void CardTable(Transform g, DecorBody d)
        {
            const float S = .92f;
            var wood = Finish(0x4a2a16, .55f);
            StreetKit.Piece(g, P(-S / 2 + .05f, .735f, -S / 2 + .05f), P(S / 2 - .05f, .757f, S / 2 - .05f), d.A.M, .5f, false, "Çuha");
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(s * (S / 2 - .025f), .75f, 0), P(.055f, .05f, S + .005f), .018f, wood);
                Soft(g, P(0, .75f, s * (S / 2 - .025f)), P(S - .10f, .05f, .055f), .018f, wood);
                foreach (int t in new[] { -1, 1 })
                {
                    Leg(g, s * (S / 2 - .07f), t * (S / 2 - .07f), .73f, wood, 1.25f);
                    Disc(g, P(s * (S / 2 - .1f), .760f, t * (S / 2 - .1f)), .075f, .004f, 0xc8a050); // bardak yuvası
                    Disc(g, P(s * (S / 2 - .1f), .762f, t * (S / 2 - .1f)), .06f, .004f, 0x2a2018);
                }
                Block3(g, P(s * (S / 2 - .07f), .67f, 0), P(.03f, .10f, S - .16f), wood);
                Block3(g, P(0, .67f, s * (S / 2 - .07f)), P(S - .16f, .10f, .03f), wood);
            }
            // Ortada bir deste ve puan kâğıdı.
            Box(g, P(.06f, .766f, -.03f), P(.063f, .018f, .088f), 0x2b4a9a).localEulerAngles = P(0, 14, 0);
            Box(g, P(-.07f, .7585f, .04f), P(.10f, .002f, .14f), 0xf2efe4).localEulerAngles = P(0, -9, 0);
            Stop(g, S, .78f, S);
            Chairs(g, d, S / 2);
        }

        static Mesh ironFoot, marbleTop, roundTop, roundRim;
        static void MarbleTable(Transform g, DecorBody d)
        {
            var iron = Finish(0x1c1c1e, .45f, .25f);
            // Üstü damarlı mermer: düz doku için levha, kenarında pirinç bilezik.
            d.Top = .765f;
            Put(g, "Mermer", Round(.46f, .028f, 1.3f), d.A.M, P(0, .737f, 0));
            Put(g, "Bilezik", roundRim = roundRim ? roundRim : Tube(Arc(P(0, .749f, 0), .462f, 0, 350, 35), .013f, 8, true), Brass);
            Put(g, "Döküm ayak", ironFoot = ironFoot ? ironFoot : Turned(new Vector2(0, 737), new Vector2(150, 735), new Vector2(120, 716), new Vector2(38, 700), new Vector2(30, 660), new Vector2(46, 630), new Vector2(28, 590), new Vector2(26, 300), new Vector2(44, 260), new Vector2(34, 210), new Vector2(52, 150), new Vector2(60, 110), new Vector2(0, 100)), iron);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90 + 45, 0);
                Put(g, "Pençe", Tube(Smooth(4, q * P(0, .15f, .02f), q * P(0, .13f, .14f), q * P(0, .05f, .26f), q * P(0, .022f, .32f)), .021f, 8), iron);
                Ball(g, q * P(0, .022f, .325f), P(.06f, .044f, .06f), 0x1c1c1e);
            }
            Sugar(g, .765f);
            Stop(g, .86f, .78f, .86f);
            Chairs(g, d, .46f);
        }

        // Kenarı yuvarlak yassı silindir; üstü gerçek ölçüde (tile metre) dokulanır.
        internal static Mesh Round(float radius, float h, float tile, int sides = 40)
        {
            var o = new Vector2[sides];
            for (int i = 0; i < sides; i++) { float a = i * 2 * Mathf.PI / sides; o[i] = new(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius); }
            return Prism(o, h, tile);
        }

        static void RoundTable(Transform g, DecorBody d)
        {
            d.Top = .765f;
            var top = d.A.M;
            Put(g, "Tabla", Round(.47f, .032f, .8f), top, P(0, .733f, 0));
            Put(g, "Kenar", roundTop = roundTop ? roundTop : Tube(Arc(P(0, .749f, 0), .47f, 0, 350, 35), .0165f, 8, true), top);
            Put(g, "Gövde", pedestal = pedestal ? pedestal : Turned(new Vector2(0, 733), new Vector2(190, 733), new Vector2(180, 712), new Vector2(60, 695), new Vector2(48, 640), new Vector2(68, 560), new Vector2(82, 480), new Vector2(70, 400), new Vector2(42, 330), new Vector2(60, 290), new Vector2(66, 240), new Vector2(0, 230)), top);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90 + 45, 0);
                Put(g, "Ayak", Tube(Smooth(4, q * P(0, .27f, .03f), q * P(0, .24f, .15f), q * P(0, .1f, .27f), q * P(0, .025f, .36f)), .026f, 8), top);
            }
            Sugar(g, .765f);
            Stop(g, .88f, .78f, .88f);
            Chairs(g, d, .47f);
        }
        static Mesh pedestal;

        static void Formica(Transform g, DecorBody d)
        {
            const float S = .88f;
            var chrome = Finish(0xb8bec4, .85f, .7f);
            Soft(g, P(0, .748f, 0), P(S, .026f, S), .012f, d.A.M);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(s * (S / 2 - .004f), .747f, 0), P(.014f, .034f, S - .02f), .006f, chrome);
                Soft(g, P(0, .747f, s * (S / 2 - .004f)), P(S - .02f, .034f, .014f), .006f, chrome);
                foreach (int t in new[] { -1, 1 })
                {
                    Put(g, "Ayak", Tube(new[] { P(s * .34f, .735f, t * .34f), P(s * .385f, .01f, t * .385f) }, .015f, 10), chrome);
                    Disc(g, P(s * .385f, .012f, t * .385f), .044f, .024f, 0x1c1c1c);
                }
            }
            Sugar(g, .762f);
            Stop(g, S, .77f, S);
            Chairs(g, d, S / 2);
        }

        static Mesh cloth;
        static void ClothTable(Transform g, DecorBody d)
        {
            const float S = .90f;
            // Örtü: kenarlardan dalgalanarak sarkar.
            if (!cloth)
            {
                const int N = 96;
                const float H = S / 2 + .008f;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                Vector3 Rim(float a)
                {
                    // Karenin çevresi: köşesi hafif yuvarlak.
                    var q = P(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(q.x), 14) + Mathf.Pow(Mathf.Abs(q.z), 14), 1 / 14f);
                    return q * (H / k);
                }
                v.Add(P(0, .772f, 0)); uv.Add(Vector2.zero);
                int rings = 6;
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i < N; i++)
                    {
                        float a = i * 2 * Mathf.PI / N, k = j / (float)rings;
                        var e = Rim(a);
                        float corner = Mathf.Clamp01((e.magnitude / H - 1) / .38f), wave = Mathf.Sin(a * 20) * .012f + Mathf.Sin(a * 9 + 1) * .008f;
                        var o = e * (1 + k * (.02f + wave * 1.6f + corner * .03f));
                        v.Add(P(o.x, .772f - .004f * Mathf.Min(1, j) - k * (.25f + corner * .09f), o.z));
                        uv.Add(new Vector2(e.x, e.z) * (1 + k * .6f) / .5f);
                    }
                for (int i = 0; i < N; i++) t.AddRange(new[] { 0, 1 + (i + 1) % N, 1 + i });
                for (int j = 0; j < rings; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int p = 1 + j * N + i, q = 1 + j * N + (i + 1) % N;
                        t.AddRange(new[] { p, q, p + N, q, q + N, p + N });
                        t.AddRange(new[] { p, p + N, q, q, p + N, q + N }); // içi de görünür
                    }
                cloth = new Mesh { name = "Örtü" };
                cloth.SetVertices(v);
                cloth.SetUVs(0, uv);
                cloth.SetTriangles(t, 0);
                cloth.RecalculateNormals();
                // İki yüzlü üçgenlerin normalleri birbirini götürür: dışa bakan yönü elle ver.
                var n = cloth.normals;
                for (int i = 0; i < n.Length; i++) n[i] = i == 0 || i <= N ? Vector3.up : new Vector3(v[i].x, .12f, v[i].z).normalized;
                cloth.normals = n;
                cloth.RecalculateBounds();
            }
            d.Top = .775f;
            Put(g, "Örtü", cloth, d.A.M);
            // Üstünde çapraz duran beyaz dantel örtü.
            var lace = StreetKit.Piece(g, P(-.29f, .7725f, -.29f), P(.29f, .7745f, .29f), Finish(0xf6f1e4, .1f), .5f, false, "Dantel");
            lace.localEulerAngles = P(0, 45, 0);
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) Leg(g, s * .37f, t * .37f, .75f, d.B.M, 1.1f);
            Put(g, "Vazo", VaseMesh, Finish(0xf0ece2, .8f), P(0, .775f, 0));
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0, i * 120, 0) * P(0, 0, .03f);
                Line(g, P(0, .88f, 0), P(q.x, .955f + i * .012f, q.z), .004f, 0x3a6a34);
                Ball(g, P(q.x, .965f + i * .012f, q.z), P(.034f, .03f, .034f), i == 1 ? 0xf0d060 : 0xd8485a);
            }
            Stop(g, S, .78f, S);
            Chairs(g, d, S / 2);
        }
        static Mesh vase, sugarPot;
        internal static Mesh VaseMesh => vase ? vase : vase = Turned(new Vector2(0, 128), new Vector2(20, 128), new Vector2(13, 108), new Vector2(26, 60), new Vector2(30, 34), new Vector2(17, 4), new Vector2(0, 0));

        // Masadaki şekerlik ve peçetelik.
        static void Sugar(Transform g, float y, float side = 0)
        {
            Put(g, "Şekerlik", sugarPot = sugarPot ? sugarPot : Turned(new Vector2(0, 74), new Vector2(7, 72), new Vector2(7, 62), new Vector2(38, 52), new Vector2(42, 44), new Vector2(40, 12), new Vector2(30, 0), new Vector2(0, 0)), Finish(0xc4cad0, .85f, .5f), P(.05f + side, y, -.02f));
            Box(g, P(-.06f - side, y + .035f, .03f), P(.09f, .07f, .025f), 0xb8bec4).localEulerAngles = P(0, 20, 0);
            Box(g, P(-.06f, y + .045f, .03f), P(.08f, .075f, .016f), 0xf8f6f0).localEulerAngles = P(0, 20, 0);
        }

        // ---------- Halılar ----------

        static void Rug(Transform g, DecorBody d, float w, float deep, bool round)
        {
            const float H = .011f;
            float y = .003f;
            if (round)
            {
                var m = Round(w / 2, H, w, 64);
                var uv = m.uv;
                var v = m.vertices;
                for (int i = 0; i < uv.Length; i++) uv[i] = new(v[i].x / w + .5f, v[i].z / w + .5f);
                m.uv = uv;
                Put(g, "Halı", m, d.A.M, P(0, y, 0));
                return;
            }
            var mesh = new Mesh { name = "Halı" };
            float x = w / 2, z = deep / 2;
            mesh.SetVertices(new[]
            {
                P(-x, H, -z), P(x, H, -z), P(x, H, z), P(-x, H, z),
                P(-x, 0, -z), P(x, 0, -z), P(x, 0, z), P(-x, 0, z), P(-x, H, -z), P(x, H, -z), P(x, H, z), P(-x, H, z)
            });
            mesh.SetUVs(0, new[] { new Vector2(0, 0), new(1, 0), new(1, 1), new(0, 1), new(0, 0), new(1, 0), new(1, 1), new(0, 1), new(0, .01f), new(1, .01f), new(1, .99f), new(0, .99f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 4, 8, 9, 4, 9, 5, 5, 9, 10, 5, 10, 6, 6, 10, 11, 6, 11, 7, 7, 11, 8, 7, 8, 4 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Put(g, "Halı", mesh, d.A.M, P(0, y, 0));
            // Kısa kenarlarda saçak.
            var thread = Finish(0xe8dfc6, .05f);
            int n = Mathf.RoundToInt(deep / .035f);
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < n; i++)
                    Block3(g, P(s * (x + .028f), y + .003f, -z + (i + .5f) * deep / n), P(.056f, .005f, .013f), thread);
        }

        // ---------- Duvar ----------

        static readonly Material[] arts = new Material[10];
        internal static Material Art(int i) => arts[i] ? arts[i] : arts[i] = StreetKit.Lit(Resources.Load<Texture2D>("Mekan/t" + i), .28f);

        static void Picture(Transform g, DecorBody d, float w, float h, int style, bool grand)
        {
            float f = grand ? .10f : .055f, iw = w - f * 2, ih = h - f * 2;
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(s * (w / 2 - f / 2), 0, .022f), P(f, h, .044f), .014f, d.A.M);
                Soft(g, P(0, s * (h / 2 - f / 2), .022f), P(w - f * 1.2f, f, .044f), .014f, d.A.M);
                if (!grand) continue;
                // Büyük çerçevede iç pervaz ve köşe kabartmaları.
                Block3(g, P(s * (iw / 2 + .012f), 0, .036f), P(.014f, ih + .03f, .028f), Finish(0x3a2412, .5f));
                Block3(g, P(0, s * (ih / 2 + .012f), .036f), P(iw + .03f, .014f, .028f), Finish(0x3a2412, .5f));
                foreach (int t in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++) Put(g, "Kabartma", bead = bead ? bead : Rounded(Vector3.one * .05f, .024f, 3), d.A.M, P(s * (w / 2 - f / 2 - (k == 1 ? .06f : 0)), t * (h / 2 - f / 2 - (k == 2 ? .06f : 0)), .042f)).localScale = Vector3.one * (k == 0 ? 1.25f : .8f);
            }
            if (!grand)
            {
                Block3(g, P(0, 0, .012f), P(iw + .01f, ih + .01f, .01f), Finish(0xf0e9d8, .15f)); // paspartu
                iw -= .07f; ih -= .07f;
            }
            var q = Part(g, PrimitiveType.Quad, P(0, 0, .0185f), P(iw, ih, 1), 0xffffff);
            q.localRotation = Quaternion.Euler(0, 180, 0);
            q.GetComponent<Renderer>().sharedMaterial = Art(Mathf.Clamp(style, 0, 9));
            Block3(g, P(0, 0, .009f), P(w - f, h - f, .012f), Finish(0x2a1c12, .2f));
        }
        static Mesh bead;

        static Material silver;
        static void Mirror(Transform g, DecorBody d)
        {
            // Oval ayna: gümüş yüzeyde odanın yumuşak yansıması dokudadır.
            silver = silver ? silver : StreetKit.Lit(StreetKit.Tex(128, (x, y) =>
            {
                float u = x / 128f, v = y / 128f, band = Mathf.Exp(-Mathf.Pow((u - v * .6f - .25f) / .07f, 2)) + .6f * Mathf.Exp(-Mathf.Pow((u - v * .6f - .42f) / .03f, 2));
                return Color.Lerp(new Color(.30f, .33f, .35f), new Color(.62f, .66f, .68f), v) + Color.white * band * .18f;
            }), .97f);
            const float W = .30f, H = .46f;
            var o = new Vector2[44];
            for (int i = 0; i < o.Length; i++) { float a = i * 2 * Mathf.PI / o.Length; o[i] = new(Mathf.Cos(a) * W, Mathf.Sin(a) * H); }
            var glass = Prism(o, .01f);
            var uv = glass.uv;
            var v = glass.vertices;
            for (int i = 0; i < uv.Length; i++) uv[i] = new(v[i].x / W / 2 + .5f, v[i].z / H / 2 + .5f);
            glass.uv = uv;
            Put(g, "Ayna", glass, silver, P(0, 0, .008f)).localEulerAngles = P(-90, 180, 0);
            var ring = new List<Vector3>();
            for (int i = 0; i < 48; i++) { float a = i * 2 * Mathf.PI / 48; ring.Add(P(Mathf.Cos(a) * (W + .022f), Mathf.Sin(a) * (H + .022f), .02f)); }
            Put(g, "Çerçeve", Tube(ring, .026f, 10, true), d.A.M);
            for (int i = 0; i < 24; i++) { float a = i * 2 * Mathf.PI / 24; Put(g, "Boncuk", bead = bead ? bead : Rounded(Vector3.one * .05f, .024f, 3), d.A.M, P(Mathf.Cos(a) * (W + .044f), Mathf.Sin(a) * (H + .044f), .018f)).localScale = Vector3.one * .5f; }
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Tepelik", Tube(Smooth(5, P(0, H + .10f, .02f), P(s * .06f, H + .085f, .02f), P(s * .11f, H + .035f, .02f), P(s * .075f, H + .045f, .02f)), .011f, 7), d.A.M);
                Put(g, "Alt süs", Tube(Smooth(5, P(0, -H - .075f, .02f), P(s * .05f, -H - .07f, .02f), P(s * .085f, -H - .035f, .02f)), .009f, 7), d.A.M);
            }
            Ball(g, P(0, H + .085f, .025f), Vector3.one * .045f, 0xb01c24);
        }

        static void Clock(Transform g, DecorBody d)
        {
            var m = d.A.M;
            Soft(g, P(0, 0, .05f), P(.30f, .72f, .10f), .012f, m);
            Put(g, "Tepe", Prism(new[] { new Vector2(-.17f, 0), new(.17f, 0), new(.10f, .05f), new(.03f, .09f), new(-.03f, .09f), new(-.10f, .05f) }, .11f), m, P(0, .365f, 0)).localEulerAngles = P(-90, 0, 0);
            Put(g, "Tepelik", bead = bead ? bead : Rounded(Vector3.one * .05f, .024f, 3), Brass, P(0, .455f, .055f));
            Soft(g, P(0, -.385f, .055f), P(.33f, .04f, .12f), .01f, m);
            Put(g, "Uç", Turned(new Vector2(0, 0), new Vector2(60, 0), new Vector2(40, -30), new Vector2(14, -50), new Vector2(0, -62)), m, P(0, -.40f, .055f));
            Block3(g, P(0, -.17f, .101f), P(.20f, .30f, .004f), Finish(0x1a1210, .85f)); // sarkaç camı
            var face = Disc(g, P(0, .18f, .102f), .24f, .008f, 0xf2ead6);
            face.localEulerAngles = P(90, 0, 0);
            Put(g, "Kasnak", Tube(Arc(Vector3.zero, .125f, 0, 345, 23), .009f, 7, true), Brass, P(0, .18f, .106f)).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 12; i++)
            {
                var q = Quaternion.Euler(0, 0, -i * 30);
                Block3(g, P(0, .18f, .108f) + q * P(0, .098f, 0), P(i % 3 == 0 ? .010f : .005f, i % 3 == 0 ? .026f : .016f, .002f), Finish(0x1a1410, .2f)).localRotation = q;
            }
            var hands = g.gameObject.AddComponent<PendulumClock>();
            Transform Hand(string name, float len, float wide, float z)
            {
                var h = Root(g, name, P(0, .18f, z));
                Block3(h, P(0, len / 2 - .012f, 0), P(wide, len + .024f, .002f), Finish(0x14100c, .3f));
                d.Moving.Add(h);
                return h;
            }
            hands.Hour = Hand("Akrep", .062f, .010f, .111f);
            hands.Minute = Hand("Yelkovan", .092f, .006f, .113f);
            var swing = hands.Swing = Root(g, "Sarkaç", P(0, -.02f, .106f));
            Block3(swing, P(0, -.115f, 0), P(.005f, .23f, .002f), Brass);
            var bob = Put(swing, "Top", Round(.034f, .006f, 1, 24), Brass, P(0, -.24f, .002f));
            bob.localEulerAngles = P(90, 0, 0);
            d.Moving.Add(swing);
        }

        static void Saz(Transform g, DecorBody d)
        {
            var bowl = Put(g, "Tekne", Rounded(P(.27f, .36f, .13f), .064f, 5), d.A.M, P(0, -.36f, .062f));
            bowl.localScale = P(1, 1, 1);
            var o = new Vector2[30];
            for (int i = 0; i < o.Length; i++) { float a = i * 2 * Mathf.PI / o.Length, k = 1 - .30f * Mathf.Clamp01(Mathf.Sin(a)) * Mathf.Clamp01(Mathf.Sin(a)); o[i] = new(Mathf.Cos(a) * .128f * k, Mathf.Sin(a) * .185f); }
            Put(g, "Kapak", Prism(o, .012f), Finish(0xd8b070, .5f), P(0, -.36f, .122f)).localEulerAngles = P(-90, 180, 0);
            var hole = Disc(g, P(0, -.32f, .1355f), .03f, .003f, 0x1a100a);
            hole.localEulerAngles = P(90, 0, 0);
            Block3(g, P(0, -.47f, .139f), P(.07f, .012f, .012f), Finish(0x3a2010, .4f));
            Soft(g, P(0, .14f, .105f), P(.034f, .72f, .03f), .009f, Finish(0x4a2814, .5f));
            for (int i = 0; i < 14; i++) Block3(g, P(0, -.16f + i * i * .0032f + i * .006f, .121f), P(.036f, .003f, .003f), Finish(0xe8dcc0, .3f));
            Soft(g, P(0, .54f, .10f), P(.045f, .13f, .026f), .009f, Finish(0x4a2814, .5f));
            for (int i = 0; i < 6; i++) { var peg = Disc(g, P((i % 2 * 2 - 1) * .034f, .50f + i / 2 * .035f, .104f), .012f, .045f, 0x1c120c); peg.localEulerAngles = P(0, 0, 90); }
            for (int i = -1; i <= 1; i++) Line(g, P(i * .009f, -.47f, .146f), P(i * .008f, .50f, .124f), .0016f, 0xd8d8d8);
            Line(g, P(-.02f, .56f, .1f), P(-.055f, .36f, .11f), .008f, 0xb0202a); // püskül
            Ball(g, P(-.057f, .33f, .11f), P(.022f, .07f, .022f), 0xb0202a);
        }

        static void Bead(Transform g, DecorBody d)
        {
            void Ring(float r, float z, Material m)
            {
                var t = Put(g, "Halka", Round(r, .010f, 1, 36), m, P(0, -.06f, z));
                t.localEulerAngles = P(90, 0, 0);
            }
            Put(g, "Cam", Tube(Arc(Vector3.zero, .135f, 0, 345, 23), .016f, 8, true), d.A.M, P(0, -.06f, .016f)).localEulerAngles = P(90, 0, 0);
            Ring(.137f, .024f, d.A.M);
            Ring(.088f, .030f, Finish(0xf4f6f8, .85f));
            Ring(.058f, .035f, Finish(0x6ab4e4, .85f));
            Ring(.028f, .040f, Finish(0x0a0c14, .9f));
            Line(g, P(0, .08f, .012f), P(0, .21f, .012f), .006f, 0xd8c8a0);
            for (int i = 0; i < 3; i++) Ball(g, P(0, .10f + i * .03f, .014f), Vector3.one * .024f, i == 1 ? 0xf4f6f8 : 0x1a4ab0);
        }

        static void Shelf(Transform g, DecorBody d, System.Random r)
        {
            Soft(g, P(0, -.10f, .115f), P(1.08f, .032f, .23f), .008f, d.A.M);
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Konsol", Tube(Smooth(4, P(s * .4f, -.26f, .012f), P(s * .4f, -.20f, .05f), P(s * .4f, -.13f, .16f), P(s * .4f, -.12f, .2f)), .011f, 7), d.A.M);
                Block3(g, P(s * .4f, -.19f, .01f), P(.035f, .18f, .02f), d.A.M);
            }
            float y = -.084f;
            for (int i = 0; i < 6; i++) CupGlass(g, P(-.46f + i % 3 * .075f, y, .08f + i / 3 * .08f), 0);
            float x = -.17f;
            for (int i = 0; i < 6; i++)
            {
                float w = .022f + (float)r.NextDouble() * .02f, h = .16f + (float)r.NextDouble() * .06f;
                Block3(g, P(x + w / 2, y + h / 2, .09f), P(w, h, .13f), Finish(books[r.Next(books.Length)], .2f));
                x += w + .002f;
            }
            foreach (var (jx, c) in new[] { (.12f, 0x8a4a20), (.21f, 0xd8c040), (.30f, 0x6a2a24) })
            {
                Disc(g, P(jx, y + .055f, .1f), .072f, .11f, c);
                Disc(g, P(jx, y + .12f, .1f), .076f, .02f, 0xc8a050);
            }
            Pot(g, P(.44f, y, .1f), .055f, .08f, Finish(0xb86a42, .15f));
            for (int i = 0; i < 9; i++) Leaf(g, P(.44f, y + .075f, .1f), i * 40, 30 + r.Next(50), .10f + (float)r.NextDouble() * .06f, .035f, 0x4a7a3a);
        }

        static void Neon(Transform g, DecorBody d)
        {
            var m = d.A.M;
            const float Z = .035f, T = .0085f;
            Block3(g, P(0, 0, .008f), P(.60f, .80f, .016f), Finish(0x15161a, .5f));
            // İnce belli bardağın hattı, tabağı ve üç buhar.
            foreach (int s in new[] { -1, 1 })
                Put(g, "Bardak", Tube(Smooth(6, P(s * .115f, .16f, Z), P(s * .10f, .06f, Z), P(s * .068f, -.03f, Z), P(s * .085f, -.12f, Z), P(s * .098f, -.19f, Z), P(s * .06f, -.235f, Z), P(0, -.24f, Z)), T, 7), m);
            Put(g, "Ağız", Tube(new[] { P(-.115f, .16f, Z), P(.115f, .16f, Z) }, T, 7), m);
            var tea = new Dye("düz", 0xff9a30, glow: 1.9f).M;
            Put(g, "Çay", Tube(Smooth(4, P(-.092f, .07f, Z), P(-.03f, .083f, Z), P(.03f, .062f, Z), P(.092f, .07f, Z)), T * .8f, 7), tea);
            Put(g, "Tabak", Tube(Smooth(5, P(-.20f, -.265f, Z), P(-.13f, -.305f, Z), P(0, -.315f, Z), P(.13f, -.305f, Z), P(.20f, -.265f, Z)), T, 7), new Dye("düz", 0x5ad8ff, glow: 1.7f).M);
            for (int i = -1; i <= 1; i++)
                Put(g, "Buhar", Tube(Smooth(5, P(i * .065f, .20f, Z), P(i * .065f + .022f, .245f, Z), P(i * .065f - .012f, .29f, Z), P(i * .065f + .010f, .34f, Z)), T * .7f, 7), new Dye("düz", 0xfff0d8, glow: 1.5f).M);
            d.Lamp = Lamp(g, P(0, 0, .35f), 1.1f, Dye.Rgb(DecorShop.HueOf(d.Item)), 3.2f);
        }

        static void WallLamp(Transform g, DecorBody d)
        {
            Soft(g, P(0, -.03f, .012f), P(.085f, .24f, .024f), .011f, d.A.M);
            Put(g, "Kol", Tube(Smooth(5, P(0, -.08f, .02f), P(0, -.13f, .07f), P(0, -.09f, .12f), P(0, -.01f, .125f)), .009f, 8), d.A.M);
            Put(g, "Yuva", Turned(new Vector2(0, 20), new Vector2(34, 18), new Vector2(28, 0), new Vector2(10, -12), new Vector2(0, -14)), d.A.M, P(0, -.01f, .125f));
            Put(g, "Cam", tulip = tulip ? tulip : Lathe(new Vector2(20, 0), new Vector2(50, 22), new Vector2(66, 60), new Vector2(62, 100), new Vector2(76, 128), new Vector2(72, 128), new Vector2(58, 100), new Vector2(62, 60), new Vector2(46, 24), new Vector2(0, 8)), Paint(0xffe6b8, true), P(0, .008f, .125f));
            d.Lamp = Lamp(g, P(0, .08f, .2f), 1.0f, new Color(1, .82f, .56f), 3.6f);
        }
        static Mesh tulip;

        static void FloorLamp(Transform g, DecorBody d)
        {
            var m = d.B.M;
            Put(g, "Taban", Turned(new Vector2(0, 60), new Vector2(18, 58), new Vector2(26, 40), new Vector2(120, 26), new Vector2(150, 16), new Vector2(150, 0), new Vector2(0, 0)), m);
            Put(g, "Direk", Turned(new Vector2(0, 1420), new Vector2(11, 1420), new Vector2(11, 1000), new Vector2(22, 985), new Vector2(11, 960), new Vector2(11, 480), new Vector2(24, 460), new Vector2(11, 430), new Vector2(12, 50), new Vector2(0, 50)), m);
            Put(g, "Abajur", shadeBig = shadeBig ? shadeBig : Lathe(new Vector2(130, 1660), new Vector2(210, 1380), new Vector2(207, 1380), new Vector2(127, 1660)), d.A.M);
            Put(g, "Pervaz", Tube(Arc(P(0, 1.38f, 0), .21f, 0, 350, 35), .006f, 6, true), m);
            Put(g, "Pervaz", Tube(Arc(P(0, 1.66f, 0), .13f, 0, 345, 23), .005f, 6, true), m);
            for (int i = 0; i < 28; i++) { var q = Quaternion.Euler(0, i * 360f / 28, 0) * P(0, 0, .211f); Line(g, P(q.x, 1.375f, q.z), P(q.x, 1.335f, q.z), .006f, 0xc8a868); }
            Stop(g, .3f, 1.6f, .3f);
            d.Lamp = Lamp(g, P(0, 1.42f, 0), 1.7f, new Color(1, .84f, .6f), 5);
        }
        static Mesh shadeBig;

        // ---------- Bitkiler ----------

        static readonly Dictionary<(int, int, int), Mesh> leaves = new();
        // Kökü at'ta olan, pitch derece yatık yaprak: ortasından kıvrık, iki yüzlü.
        internal static void Leaf(Transform g, Vector3 at, float yaw, float pitch, float len, float wide, int color, float bend = .35f)
        {
            var key = (Mathf.RoundToInt(len * 50), Mathf.RoundToInt(wide * 200), Mathf.RoundToInt(bend * 20));
            if (!leaves.TryGetValue(key, out var mesh) || !mesh)
            {
                len = key.Item1 / 50f; wide = key.Item2 / 200f; bend = key.Item3 / 20f;
                const int N = 7;
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i <= N; i++)
                    {
                        float k = (float)i / N, w = wide / 2 * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(k, .75f))), .8f), z = len * k, y = -bend * len * k * k;
                        v.Add(P(-w, y + w * .35f, z)); v.Add(P(0, y, z)); v.Add(P(w, y + w * .35f, z));
                    }
                int half = (N + 1) * 3;
                for (int i = 0; i < N; i++)
                    for (int c = 0; c < 2; c++)
                    {
                        int p = i * 3 + c;
                        t.AddRange(new[] { p, p + 3, p + 1, p + 1, p + 3, p + 4 });
                        t.AddRange(new[] { half + p, half + p + 1, half + p + 3, half + p + 1, half + p + 4, half + p + 3 });
                    }
                mesh = new Mesh { name = "Yaprak" };
                mesh.SetVertices(v);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                leaves[key] = mesh;
            }
            Put(g, "Yaprak", mesh, Finish(color, .38f), at).localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-90 + pitch, 0, 0);
        }

        static void Pot(Transform g, Vector3 at, float r, float h, Material m)
        {
            float a = r * 1000, b = h * 1000;
            Put(g, "Saksı", Turned(new Vector2(0, b - 12), new Vector2(a * .86f, b - 12), new Vector2(a * .9f, b), new Vector2(a * 1.06f, b), new Vector2(a * 1.06f, b * .82f), new Vector2(a, b * .8f), new Vector2(a * .74f, 0), new Vector2(0, 0)), m, at);
            Disc(g, at + P(0, h - .014f, 0), r * 1.7f, .008f, 0x3a281c);
        }

        static void Rubber(Transform g, DecorBody d, System.Random r)
        {
            Pot(g, Vector3.zero, .19f, .32f, d.A.M);
            Disc(g, P(0, .012f, 0), .44f, .024f, 0x8a5030);
            for (int s = 0; s < 3; s++)
            {
                var q = Quaternion.Euler(0, s * 120 + 20, 0);
                var top = q * P(0, 0, .13f) + P(0, 1.25f - s * .22f, 0);
                var stem = Smooth(5, P(0, .30f, 0), q * P(0, 0, .05f) + P(0, .62f, 0), top);
                Put(g, "Gövde", Tube(stem, .012f, 6), Finish(0x5a4a32, .2f));
                for (int i = 0; i < 11; i++)
                {
                    var at = stem[Mathf.Min(stem.Count - 1, 2 + i * (stem.Count - 2) / 11)];
                    Leaf(g, at, i * 137 + s * 40, 38 + r.Next(40), .26f + (float)r.NextDouble() * .08f, .12f, r.Next(3) == 0 ? 0x3a6a34 : 0x24502a);
                }
                Leaf(g, top, s * 90, 12, .24f, .09f, 0x5a8a44, .1f);
            }
            Stop(g, .44f, 1.2f, .44f);
        }

        static void Palm(Transform g, DecorBody d, System.Random r)
        {
            Pot(g, Vector3.zero, .26f, .42f, d.A.M);
            foreach (float y in new[] { .10f, .30f }) Put(g, "Kuşak", Tube(Arc(P(0, y, 0), .20f + y * .16f, 0, 345, 23), .009f, 6, true), d.A.M);
            Put(g, "Gövde", Turned(new Vector2(0, 900), new Vector2(34, 890), new Vector2(46, 700), new Vector2(40, 690), new Vector2(54, 560), new Vector2(46, 550), new Vector2(60, 400), new Vector2(0, 400)), Finish(0x6a5236, .1f));
            for (int f = 0; f < 13; f++)
            {
                float yaw = f * 137.5f, rise = f < 4 ? 1.02f : f < 9 ? .72f : .42f, reach = f < 4 ? .32f : f < 9 ? .58f : .62f;
                var q = Quaternion.Euler(0, yaw, 0);
                var spine = Smooth(9, P(0, .88f, 0), q * P(0, 0, reach * .35f) + P(0, .88f + rise * .72f, 0), q * P(0, 0, reach * .8f) + P(0, .88f + rise * .8f, 0), q * P(0, 0, reach * 1.12f) + P(0, .88f + rise * .5f, 0));
                Put(g, "Dal", Tube(spine, .006f, 5), Finish(0x6a8a3a, .25f));
                for (int i = 6; i < spine.Count - 1; i++)
                {
                    var dir = spine[i + 1] - spine[i];
                    float k = (i - 6f) / (spine.Count - 7), len = .24f * Mathf.Sin(Mathf.PI * (.18f + .75f * k)) + .05f, turn = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    foreach (int s in new[] { -1, 1 }) Leaf(g, spine[i], turn + s * 58, 74 + 26 * k, len, .034f, (i + f) % 3 == 0 ? 0x4a8a3a : 0x2f6a30, .4f);
                }
            }
            Stop(g, .5f, 1.4f, .5f);
        }

        static void Flowers(Transform g, DecorBody d, System.Random r)
        {
            Pot(g, Vector3.zero, .17f, .26f, d.A.M);
            Put(g, "Şerit", Tube(Arc(P(0, .14f, 0), .152f, 0, 345, 23), .009f, 6, true), Finish(0xf0e6d0, .7f));
            var petal = d.B.M;
            for (int i = 0; i < 26; i++) Leaf(g, P(0, .24f, 0), i * 41, 20 + r.Next(62), .16f + (float)r.NextDouble() * .1f, .05f, i % 2 == 0 ? 0x3f7a38 : 0x2f6030);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, k = Mathf.Sqrt(i / 15f) * .17f, h = .46f - k * .75f + (float)r.NextDouble() * .05f;
                var at = P(Mathf.Cos(a) * k, h, Mathf.Sin(a) * k);
                Line(g, P(at.x * .4f, .24f, at.z * .4f), at, .004f, 0x4a7a38);
                for (int p = 0; p < 5; p++) Put(g, "Taç", petalMesh = petalMesh ? petalMesh : Rounded(P(.03f, .012f, .038f), .0055f, 2), petal, at + Quaternion.Euler(0, p * 72, 0) * P(0, 0, .02f)).localRotation = Quaternion.Euler(0, p * 72, 0) * Quaternion.Euler(-28, 0, 0);
                Ball(g, at + P(0, .006f, 0), Vector3.one * .016f, 0xf4d048);
            }
            Stop(g, .36f, .5f, .36f);
        }
        static Mesh petalMesh;

        static void Ivy(Transform g, DecorBody d, System.Random r)
        {
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) Block3(g, P(x * .41f, .6f, z * .14f), P(.03f, 1.2f, .03f), d.A.M);
            foreach (float y in new[] { .16f, .62f, 1.12f })
            {
                Soft(g, P(0, y, 0), P(.86f, .026f, .33f), .007f, d.A.M);
                int[] pots = { 0xb86a42, 0xe4ded0, 0x4a7a8a, 0xc89a48 };
                for (int i = 0; i < 3; i++)
                {
                    var at = P(-.27f + i * .27f, y + .013f, 0);
                    Pot(g, at, .068f, .11f, Finish(pots[(i + (int)(y * 5)) % 4], .4f));
                    var mouth = at + P(0, .10f, 0);
                    for (int k = 0; k < 8; k++) Leaf(g, mouth, k * 45 + i * 20, 25 + r.Next(45), .10f + (float)r.NextDouble() * .05f, .045f, (k + i) % 2 == 0 ? 0x4a8240 : 0x35662f);
                    // Saksıdan sarkan sürgünler.
                    for (int k = 0; k < 3; k++)
                    {
                        float a = 20 + k * 55 + r.Next(30), drop = .16f + (float)r.NextDouble() * .2f;
                        var q = Quaternion.Euler(0, a - 75, 0);
                        var vine = Smooth(4, mouth, mouth + q * P(0, .02f, .08f), mouth + q * P(0, -drop * .5f, .12f), mouth + q * P(0, -drop, .115f));
                        Put(g, "Sürgün", Tube(vine, .003f, 4), Finish(0x4a6a34, .2f));
                        for (int n = 3; n < vine.Count; n += 2) Leaf(g, vine[n], a + n * 90, 95, .05f, .042f, n % 4 == 1 ? 0x5a9248 : 0x3a7034, .2f);
                    }
                }
            }
            Stop(g, .88f, 1.2f, .34f);
        }

        // ---------- Süsler ----------

        static Mesh samovarBody;
        static void Samovar(Transform g, DecorBody d)
        {
            var wood = d.B.M;
            var m = d.A.M;
            Put(g, "Tabla", Round(.33f, .028f, .8f), wood, P(0, .60f, 0));
            Put(g, "Kenar", Tube(Arc(P(0, .614f, 0), .33f, 0, 350, 35), .015f, 8, true), wood);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0) * P(0, 0, .22f); Leg(g, q.x, q.z, .6f, wood, .95f); }
            Put(g, "Alt raf", Round(.20f, .018f, .8f), wood, P(0, .2f, 0));
            Urn(g, P(0, .63f, 0), m);
            // Üstünde porselen demlik.
            Teapot(g, P(0, 1.15f, 0), .85f, Finish(0xf2ece0, .85f), 0xb0242c);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, -50 + i * 34, 0) * P(0, 0, .25f); CupGlass(g, P(q.x, .628f, q.z), i % 2, true); }
            Stop(g, .66f, 1.1f, .66f);
        }

        /// <summary>Semaverin gövdesi: musluğu +Z'ye bakar, boyu 52 cm.</summary>
        internal static void Urn(Transform p, Vector3 at, Material m)
        {
            var g = Root(p, "Semaver", at);
            const float Y = 0;
            Put(g, "Semaver", samovarBody = samovarBody ? samovarBody : Turned(new Vector2(0, 520), new Vector2(38, 520), new Vector2(40, 500), new Vector2(58, 492), new Vector2(60, 474), new Vector2(46, 462), new Vector2(48, 440), new Vector2(96, 424), new Vector2(112, 396), new Vector2(122, 330), new Vector2(116, 262), new Vector2(90, 200), new Vector2(58, 164), new Vector2(46, 130), new Vector2(66, 110), new Vector2(92, 92), new Vector2(96, 60), new Vector2(84, 44), new Vector2(104, 24), new Vector2(108, 0), new Vector2(0, 0)), m, P(0, Y, 0));
            foreach (int s in new[] { -1, 1 }) Put(g, "Kulp", Tube(Smooth(5, P(s * .112f, Y + .39f, 0), P(s * .165f, Y + .405f, 0), P(s * .175f, Y + .34f, 0), P(s * .12f, Y + .30f, 0)), .008f, 7), m);
            Put(g, "Musluk", Tube(Smooth(4, P(0, Y + .24f, .10f), P(0, Y + .245f, .17f), P(0, Y + .215f, .185f)), .010f, 8), m);
            Block3(g, P(0, Y + .275f, .165f), P(.045f, .010f, .012f), m);
            foreach (float y in new[] { .30f, .36f }) Put(g, "Boğum", Tube(Arc(P(0, Y + y, 0), .121f, 0, 345, 23), .004f, 5, true), m);
        }

        static Mesh potBody, potLid;
        internal static void Teapot(Transform g, Vector3 at, float s, Material m, int band)
        {
            var t = Root(g, "Demlik", at);
            t.localScale = Vector3.one * s;
            Put(t, "Gövde", potBody = potBody ? potBody : Turned(new Vector2(0, 128), new Vector2(46, 128), new Vector2(50, 118), new Vector2(76, 100), new Vector2(88, 72), new Vector2(82, 36), new Vector2(58, 8), new Vector2(50, 0), new Vector2(0, 0)), m);
            Put(t, "Kapak", potLid = potLid ? potLid : Turned(new Vector2(0, 176), new Vector2(11, 172), new Vector2(13, 162), new Vector2(6, 152), new Vector2(34, 142), new Vector2(47, 128), new Vector2(0, 126)), m);
            Put(t, "Emzik", Tube(Smooth(4, P(.07f, .045f, 0), P(.115f, .065f, 0), P(.13f, .11f, 0), P(.155f, .132f, 0)), .0125f, 8), m);
            Put(t, "Kulp", Tube(Smooth(5, P(-.072f, .098f, 0), P(-.125f, .11f, 0), P(-.135f, .06f, 0), P(-.08f, .036f, 0)), .0085f, 7), m);
            Put(t, "Kuşak", Tube(Arc(P(0, .074f, 0), .088f, 0, 345, 23), .0035f, 5, true), Finish(band, .7f));
        }

        static void Gramophone(Transform g, DecorBody d)
        {
            var wood = d.B.M;
            var brass = d.A.M;
            Soft(g, P(0, .34f, 0), P(.56f, .56f, .50f), .014f, wood);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 }) Leg(g, x * .23f, z * .2f, .08f, wood);
                Soft(g, P(x * .135f, .34f, .252f), P(.24f, .46f, .012f), .005f, wood);
                Ball(g, P(x * .03f, .36f, .264f), Vector3.one * .02f, 0xc8a050);
            }
            Soft(g, P(0, .665f, 0), P(.44f, .11f, .40f), .014f, wood);
            Disc(g, P(0, .728f, .02f), .32f, .014f, 0x2a2a2c);
            Disc(g, P(0, .738f, .02f), .30f, .008f, 0x101012);
            Disc(g, P(0, .7425f, .02f), .10f, .004f, 0xb0242c);
            Put(g, "Kol", Tube(new[] { P(.22f, .66f, 0), P(.30f, .66f, 0), P(.30f, .61f, 0) }, .008f, 7), brass);
            // Boru: arkadan kalkar, öne doğru lale gibi açılır.
            var path = Smooth(9, P(-.02f, .745f, .10f), P(0, .80f, -.10f), P(0, .96f, -.19f), P(0, 1.13f, -.08f), P(0, 1.22f, .14f));
            var v = new List<Vector3>();
            var t = new List<int>();
            const int Sides = 24;
            for (int i = 0; i < path.Count; i++)
            {
                float k = (float)i / (path.Count - 1), rad = .010f + .05f * k + .24f * Mathf.Pow(k, 7);
                var dir = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var side = Vector3.right;
                var up = Vector3.Cross(dir, side);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * 2 * Mathf.PI / Sides, flute = 1 + .05f * Mathf.Cos(a * 8) * Mathf.Clamp01(k * 3 - 1.6f);
                    v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * rad * flute);
                }
            }
            int n = v.Count;
            v.AddRange(v.ToArray());
            for (int i = 0; i + 1 < path.Count; i++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = i * Sides + s, b = i * Sides + (s + 1) % Sides;
                    t.AddRange(new[] { a, b, a + Sides, b, b + Sides, a + Sides });
                    t.AddRange(new[] { n + a, n + a + Sides, n + b, n + b, n + a + Sides, n + b + Sides });
                }
            var horn = new Mesh { name = "Boru" };
            horn.SetVertices(v);
            horn.SetTriangles(t, 0);
            horn.RecalculateNormals();
            horn.RecalculateBounds();
            Put(g, "Boru", horn, brass);
            Stop(g, .56f, 1.2f, .52f);
        }

        static void Aquarium(Transform g, DecorBody d, System.Random r)
        {
            const float W = 1.14f, D = .42f, Y = .70f, H = .50f;
            Soft(g, P(0, .36f, 0), P(W + .04f, .66f, D + .04f), .012f, d.A.M);
            foreach (int x in new[] { -1, 1 }) { Soft(g, P(x * .28f, .37f, D / 2 + .022f), P(.52f, .54f, .014f), .006f, d.A.M); Ball(g, P(x * .05f, .40f, D / 2 + .034f), Vector3.one * .02f, 0xb8bec4); }
            var trim = Finish(0x141518, .4f);
            foreach (float y in new[] { Y, Y + H + .02f }) Soft(g, P(0, y, 0), P(W + .02f, .035f, D + .02f), .008f, trim);
            Block3(g, P(0, Y + .035f, 0), P(W - .03f, .05f, D - .03f), Finish(0xc8b088, .1f)); // kum
            Block3(g, P(0, Y + H / 2, -D / 2 + .008f), P(W - .02f, H, .006f), Paint(0x164a78, true));
            for (int i = 0; i < 9; i++) Soft(g, P(-.42f + i * .1f, Y + .07f, -.06f + (i % 3 - 1) * .07f), Vector3.one * (.05f + i % 4 * .02f), .02f, Finish(i % 2 == 0 ? 0x6a6660 : 0x8a7a6a, .2f));
            for (int i = 0; i < 22; i++) Leaf(g, P(-.48f + i % 11 * .095f, Y + .05f, -.1f + i / 11 * .05f), r.Next(360), 4 + r.Next(16), .18f + (float)r.NextDouble() * .2f, .03f, i % 3 == 0 ? 0x5aa850 : 0x2f8a4a, .12f);
            if (Bootstrap.Current.glass) Block(g, P(0, Y + H / 2, 0), P(W, H, D), Bootstrap.Current.glass, 0xffffff);
            Block3(g, P(0, Y + H, 0), P(W - .1f, .012f, .06f), Paint(0xe8f8ff, true));
            var tank = Root(g, "Balıklar", P(0, Y + .27f, .02f));
            d.Moving.Add(tank);
            var fish = tank.gameObject.AddComponent<FishTank>();
            fish.Fill(new Vector3(W / 2 - .12f, .16f, D / 2 - .09f), 9);
            d.Lamp = Lamp(g, P(0, Y + H - .06f, .3f), .8f, new Color(.6f, .86f, 1), 2.8f);
            Stop(g, W + .02f, Y + H, D + .04f);
        }

        static void Books(Transform g, DecorBody d, System.Random r)
        {
            const float W = 1.08f, H = 1.9f, D = .34f;
            foreach (int x in new[] { -1, 1 }) Soft(g, P(x * (W / 2 - .015f), H / 2, 0), P(.03f, H, D), .006f, d.A.M);
            Block3(g, P(0, H / 2, -D / 2 + .008f), P(W - .04f, H - .02f, .012f), d.A.M);
            Soft(g, P(0, H + .015f, .005f), P(W + .05f, .045f, D + .04f), .01f, d.A.M);
            for (int s = 0; s < 5; s++)
            {
                float y = .06f + s * .37f;
                Block3(g, P(0, y, 0), P(W - .05f, .024f, D - .02f), d.A.M);
                float x = -W / 2 + .05f;
                while (x < W / 2 - .09f)
                {
                    if (r.Next(12) == 0)
                    {
                        if (r.Next(2) == 0) Pot(g, P(x + .07f, y + .012f, .02f), .05f, .10f, Finish(0x2a6a8a, .7f));
                        else for (int k = 0; k < 4; k++) Block3(g, P(x + .09f, y + .03f + k * .032f, 0), P(.16f, .03f, .20f - k * .012f), Finish(books[r.Next(books.Length)], .2f));
                        x += .19f;
                        continue;
                    }
                    float w = .022f + (float)r.NextDouble() * .032f, h = .20f + (float)r.NextDouble() * .09f, deep = .17f + (float)r.NextDouble() * .06f;
                    int c = books[r.Next(books.Length)];
                    var b = Block3(g, P(x + w / 2, y + .012f + h / 2, .03f), P(w, h, deep), Finish(c, .22f));
                    if (r.Next(14) == 0) b.localEulerAngles = P(0, 0, 8);
                    if (r.Next(3) == 0) Block3(g, P(x + w / 2, y + .012f + h * .75f, .03f + deep / 2 + .001f), P(w * .9f, .012f, .002f), Finish(0xd8b45a, .5f));
                    x += w + .0015f;
                }
            }
            Stop(g, W, H, D);
        }

        static void Stove(Transform g, DecorBody d)
        {
            var iron = d.A.M;
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Put(g, "Pençe", Tube(Smooth(4, P(x * .17f, .22f, z * .17f), P(x * .22f, .15f, z * .22f), P(x * .20f, .06f, z * .2f), P(x * .235f, .015f, z * .235f)), .016f, 7), iron);
            Put(g, "Gövde", Turned(new Vector2(0, 860), new Vector2(60, 860), new Vector2(66, 835), new Vector2(225, 800), new Vector2(238, 775), new Vector2(238, 745), new Vector2(212, 725), new Vector2(218, 520), new Vector2(240, 500), new Vector2(240, 470), new Vector2(214, 450), new Vector2(210, 260), new Vector2(236, 235), new Vector2(236, 200), new Vector2(0, 195)), iron);
            Disc(g, P(0, .02f, 0), .68f, .01f, 0x5a5a58);
            // Kapağın mika penceresinde kor.
            Soft(g, P(0, .60f, .215f), P(.20f, .16f, .03f), .012f, iron);
            Block3(g, P(0, .60f, .232f), P(.15f, .11f, .006f), Paint(0xff7a24, true));
            for (int i = -1; i <= 1; i++) Block3(g, P(i * .045f, .60f, .237f), P(.008f, .115f, .006f), iron);
            Soft(g, P(0, .36f, .212f), P(.18f, .10f, .03f), .012f, iron);
            foreach (float y in new[] { .60f, .36f }) Ball(g, P(.075f, y, .246f), Vector3.one * .02f, 0xc8a050);
            Put(g, "Boru", Tube(new[] { P(0, .85f, -.02f), P(0, 3.28f, -.02f) }, .055f, 14), Finish(0x2a2a2c, .35f));
            foreach (float y in new[] { 1.5f, 2.3f, 3.2f }) Put(g, "Bilezik", Tube(Arc(P(0, y, -.02f), .056f, 0, 345, 23), .008f, 6, true), Finish(0x1a1a1c, .4f));
            Teapot(g, P(.02f, .858f, .02f), .8f, Finish(0xc4cad0, .85f, .5f), 0x8a8e92);
            d.Lamp = Lamp(g, P(0, .6f, .5f), 1.3f, new Color(1, .52f, .2f), 3.6f);
            d.Lamp.gameObject.AddComponent<Kiraathane.Fire>();
            Stop(g, .56f, .95f, .56f);
        }

        static void Screen(Transform g, DecorBody d)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Group(g, "Kanat", P(-.56f + i * .56f, 0, i % 2 == 0 ? .06f : -.06f), i % 2 == 0 ? 14 : -14);
                foreach (int s in new[] { -1, 1 }) Block3(p, P(s * .265f, .88f, 0), P(.035f, 1.72f, .03f), d.A.M);
                foreach (float y in new[] { .06f, .60f, 1.72f }) Block3(p, P(0, y, 0), P(.51f, .035f, .028f), d.A.M);
                Block3(p, P(0, 1.16f, 0), P(.50f, 1.09f, .008f), d.B.M);
                Block3(p, P(0, .33f, 0), P(.50f, .51f, .012f), d.A.M);
                for (int k = -2; k <= 2; k++) Block3(p, P(k * .085f, 1.16f, .006f), P(.012f, 1.09f, .01f), d.A.M);
                for (int k = 0; k < 4; k++) Block3(p, P(0, .82f + k * .22f, .006f), P(.50f, .012f, .01f), d.A.M);
                StreetKit.Blocker(p, P(0, .88f, 0), P(.56f, 1.76f, .05f));
            }
        }

        static void CoatStand(Transform g, DecorBody d)
        {
            var m = d.A.M;
            Put(g, "Direk", Turned(new Vector2(0, 1850), new Vector2(16, 1840), new Vector2(26, 1810), new Vector2(14, 1780), new Vector2(18, 1700), new Vector2(16, 1000), new Vector2(26, 960), new Vector2(18, 920), new Vector2(20, 100), new Vector2(0, 90)), m);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                Put(g, "Ayak", Tube(Smooth(4, q * P(0, .16f, .015f), q * P(0, .12f, .12f), q * P(0, .02f, .25f)), .016f, 7), m);
                Put(g, "Askı", Tube(Smooth(5, q * P(0, 1.62f, .015f), q * P(0, 1.64f, .11f), q * P(0, 1.74f, .16f), q * P(0, 1.78f, .13f)), .0105f, 7), m);
                Put(g, "Topuz", bead = bead ? bead : Rounded(Vector3.one * .05f, .024f, 3), m, q * P(0, 1.785f, .128f)).localScale = Vector3.one * .6f;
            }
            Soft(g, P(0, 1.28f, .15f), P(.36f, .78f, .11f), .05f, Finish(0x3a3e48, .1f)).localEulerAngles = P(4, 0, 0);
            Soft(g, P(-.14f, 1.38f, -.03f), P(.10f, .62f, .30f), .045f, Finish(0x6a4a30, .15f)).localEulerAngles = P(0, 8, 5);
            Put(g, "Şapka", Turned(new Vector2(0, 90), new Vector2(60, 84), new Vector2(72, 60), new Vector2(76, 12), new Vector2(130, 6), new Vector2(132, 0), new Vector2(0, 0)), Finish(0x4a4438, .12f), P(0, 1.80f, -.13f)).localEulerAngles = P(-14, 0, 0);
            Stop(g, .3f, 1.8f, .3f);
        }

        static void Chess(Transform g, DecorBody d)
        {
            Material dark = d.A.M, light = d.B.M;
            Put(g, "Ayak", pedestal = pedestal ? pedestal : Turned(new Vector2(0, 733), new Vector2(190, 733), new Vector2(180, 712), new Vector2(60, 695), new Vector2(48, 640), new Vector2(68, 560), new Vector2(82, 480), new Vector2(70, 400), new Vector2(42, 330), new Vector2(60, 290), new Vector2(66, 240), new Vector2(0, 230)), dark).localScale = P(.85f, .93f, .85f);
            for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, i * 120, 0); Put(g, "Ayak", Tube(Smooth(4, q * P(0, .26f, .02f), q * P(0, .2f, .14f), q * P(0, .02f, .28f)), .022f, 8), dark); }
            Soft(g, P(0, .70f, 0), P(.62f, .04f, .62f), .012f, dark);
            const float C = .062f;
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                    Block3(g, P((i - 3.5f) * C, .722f, (j - 3.5f) * C), P(C, .006f, C), (i + j) % 2 == 0 ? dark : light);
            pawn = pawn ? pawn : Turned(new Vector2(0, 58), new Vector2(9, 55), new Vector2(11, 46), new Vector2(7, 38), new Vector2(12, 34), new Vector2(7, 30), new Vector2(9, 12), new Vector2(17, 6), new Vector2(18, 0), new Vector2(0, 0));
            king = king ? king : Turned(new Vector2(0, 100), new Vector2(5, 98), new Vector2(5, 88), new Vector2(15, 82), new Vector2(11, 62), new Vector2(15, 56), new Vector2(9, 48), new Vector2(11, 16), new Vector2(20, 8), new Vector2(21, 0), new Vector2(0, 0));
            for (int i = 0; i < 8; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    var m = s < 0 ? Finish(0xf0e4c8, .5f) : Finish(0x2a1810, .5f);
                    Put(g, "Piyon", pawn, m, P((i - 3.5f) * C, .725f, s * (i == 3 ? .5f : i == 5 && s > 0 ? 1.5f : 2.5f) * C));
                    Put(g, "Taş", king, m, P((i - 3.5f) * C, .725f, s * 3.5f * C)).localScale = P(1, i is 3 or 4 ? 1 : .72f, 1);
                }
            Stop(g, .6f, .8f, .6f);
        }
        static Mesh pawn, king;

        // ---------- Oturma ----------

        static void Sofa(Transform g, DecorBody d)
        {
            Material c = d.A.M, w = d.B.M;
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(g, x * .82f, z * .32f, .14f, w, 1.3f);
            Soft(g, P(0, .24f, 0), P(1.84f, .22f, .80f), .04f, c);
            Soft(g, P(0, .62f, -.32f), P(1.84f, .56f, .18f), .07f, c).localEulerAngles = P(-7, 0, 0);
            foreach (int x in new[] { -1, 1 })
            {
                Soft(g, P(x * .85f, .46f, .01f), P(.17f, .36f, .80f), .07f, c);
                Soft(g, P(x * .38f, .42f, .05f), P(.74f, .17f, .66f), .06f, c);
                Soft(g, P(x * .38f, .70f, -.20f), P(.72f, .40f, .16f), .07f, c).localEulerAngles = P(-12, 0, 0);
                Soft(g, P(x * .62f, .60f, .0f), P(.34f, .34f, .12f), .055f, Finish(x < 0 ? 0xd8b060 : 0xe8dcc0, .1f)).localEulerAngles = P(-24, x * -12, x * 6);
            }
            Stop(g, 1.86f, .8f, .8f);
        }

        static void Armchair(Transform g, DecorBody d)
        {
            Material c = d.A.M, w = d.B.M;
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(g, x * .3f, z * .3f, .16f, w, 1.2f);
            Soft(g, P(0, .25f, 0), P(.74f, .20f, .74f), .04f, c);
            Soft(g, P(0, .42f, .05f), P(.54f, .17f, .60f), .06f, c);
            Soft(g, P(0, .80f, -.28f), P(.70f, .84f, .17f), .07f, c).localEulerAngles = P(-8, 0, 0);
            foreach (int x in new[] { -1, 1 })
            {
                Soft(g, P(x * .33f, .48f, .02f), P(.14f, .34f, .70f), .06f, c);
                Soft(g, P(x * .335f, .90f, -.17f), P(.10f, .52f, .26f), .045f, c).localEulerAngles = P(-8, x * 10, 0); // kulaklar
                for (int k = 0; k < 3; k++) Ball(g, P(x * (k == 1 ? .17f : .09f), .74f + k * .13f, -.195f - k * .018f), Vector3.one * .018f, 0x2a1c12);
            }
            Stop(g, .78f, 1.1f, .76f);
        }

        static void SideTable(Transform g, DecorBody d)
        {
            Soft(g, P(0, .455f, 0), P(.56f, .03f, .56f), .01f, d.A.M);
            Soft(g, P(0, .16f, 0), P(.44f, .02f, .44f), .007f, d.A.M);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Leg(g, x * .23f, z * .23f, .445f, d.A.M, .9f);
            Box(g, P(-.08f, .474f, .05f), P(.21f, .008f, .28f), 0xb8323a).localEulerAngles = P(0, 18, 0);
            Box(g, P(-.07f, .482f, .04f), P(.21f, .008f, .28f), 0xe8e0d0).localEulerAngles = P(0, 6, 0);
            CupGlass(g, P(.15f, .47f, -.08f), 1, true);
            Stop(g, .54f, .47f, .54f);
        }

        static void Pouf(Transform g, DecorBody d)
        {
            Put(g, "Puf", Turned(new Vector2(0, 420), new Vector2(60, 418), new Vector2(170, 404), new Vector2(222, 372), new Vector2(238, 300), new Vector2(230, 200), new Vector2(238, 110), new Vector2(222, 40), new Vector2(190, 12), new Vector2(0, 8)), d.A.M);
            Put(g, "Biye", Tube(Arc(P(0, .206f, 0), .232f, 0, 350, 35), .009f, 6, true), Finish(0xf0e4cc, .15f));
            for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0); Put(g, "Dikiş", Tube(Smooth(4, q * P(0, .418f, .03f), q * P(0, .408f, .16f), q * P(0, .362f, .229f), q * P(0, .215f, .234f)), .0035f, 4), Finish(0xf0e4cc, .15f)); }
            Ball(g, P(0, .42f, 0), P(.05f, .018f, .05f), 0xf0e4cc);
            Stop(g, .44f, .42f, .44f);
        }

        // ---------- Bardak ----------

        static Mesh glassShell, teaFill, saucer;
        /// <summary>İnce belli çay bardağı. fill 0 boş, 1 dolu; plate: tabağıyla.</summary>
        internal static void Saucer(Transform g)
        {
            Put(g, "Tabak", saucer = saucer ? saucer : Turned(new Vector2(0, 5), new Vector2(26, 5), new Vector2(50, 13), new Vector2(54, 12), new Vector2(30, 0), new Vector2(0, 0)), Finish(0xf4f0e8, .8f));
            Put(g, "Tabak çizgisi", rimRing = rimRing ? rimRing : Tube(Arc(P(0, .0115f, 0), .047f, 0, 345, 23), .0018f, 4, true), Finish(0xb8262c, .6f));
        }

        internal static void CupGlass(Transform g, Vector3 at, float fill, bool plate = false)
        {
            glassShell = glassShell ? glassShell : Lathe(new Vector2(0, 3), new Vector2(17, 3), new Vector2(21, 12), new Vector2(23, 24), new Vector2(17, 44), new Vector2(19, 62), new Vector2(26, 88), new Vector2(24.6f, 88), new Vector2(18, 62), new Vector2(16, 44), new Vector2(21.5f, 24), new Vector2(0, 7));
            teaFill = teaFill ? teaFill : Turned(new Vector2(0, 74), new Vector2(21.4f, 74), new Vector2(17.2f, 60), new Vector2(15.4f, 44), new Vector2(20.6f, 25), new Vector2(18, 8), new Vector2(0, 7));
            saucer = saucer ? saucer : Turned(new Vector2(0, 5), new Vector2(26, 5), new Vector2(50, 13), new Vector2(54, 12), new Vector2(30, 0), new Vector2(0, 0));
            if (plate)
            {
                Put(g, "Tabak", saucer, Finish(0xf4f0e8, .8f), at);
                Put(g, "Tabak çizgisi", rimRing = rimRing ? rimRing : Tube(Arc(P(0, .0115f, 0), .047f, 0, 345, 23), .0018f, 4, true), Finish(0xb8262c, .6f), at);
                at.y += .004f;
            }
            var glass = Bootstrap.Current.glass;
            Put(g, "Bardak", glassShell, glass ? CupMaterial() : Finish(0xd6dcd8, .9f), at);
            if (fill > .04f) Put(g, "Çay", teaFill, Finish(0xc23c08, .85f), at).localScale = P(1, Mathf.Lerp(.35f, 1, fill), 1);
        }
        static Mesh rimRing;
        static Material cupGlass;
        internal static Material CupMaterial()
        {
            if (cupGlass) return cupGlass;
            cupGlass = new Material(Bootstrap.Current.glass) { name = "Bardak camı" };
            cupGlass.SetColor("_BaseColor", new Color(.96f, .99f, .99f, .13f));
            cupGlass.SetFloat("_Smoothness", .96f);
            return cupGlass;
        }
    }

    // Duvar saati: oyunun saatini gösterir, sarkacı sallanır.
    internal sealed class PendulumClock : MonoBehaviour
    {
        internal Transform Hour, Minute, Swing;
        void Update()
        {
            float m = CareerMode.State != null ? CareerMode.State.Data.minute : Time.time * .5f + 600;
            Hour.localRotation = Quaternion.Euler(0, 0, -m / 2);
            Minute.localRotation = Quaternion.Euler(0, 0, -m * 6);
            Swing.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(Time.time * Mathf.PI));
        }
    }

    // Akvaryumdaki balıklar: sakin sekizler çizer, kuyruk sallar.
    internal sealed class FishTank : MonoBehaviour
    {
        readonly List<(Transform body, Transform tail, float speed, float phase, float high)> fish = new();
        Vector3 room;
        static readonly int[] colors = { 0xff7a24, 0xf4d23a, 0xff5a4a, 0x4ab8ff, 0xf6f0e4 };
        static Mesh flesh, fin;

        internal void Fill(Vector3 half, int count)
        {
            room = half;
            flesh = flesh ? flesh : Rounded(new(.022f, .036f, .075f), .0105f, 4);
            fin = fin ? fin : Prism(new[] { new Vector2(0, 0), new(.022f, -.028f), new(.012f, 0), new(.022f, .028f) }, .002f);
            for (int i = 0; i < count; i++)
            {
                var m = Finish(colors[i % colors.Length], .7f);
                var b = Root(transform, "Balık");
                Put(b, "Gövde", flesh, m).localScale = new(.8f, 1, 1);
                var t = Root(b, "Kuyruk", new(0, 0, -.034f));
                Put(t, "Yüzgeç", fin, m).localEulerAngles = new(0, 90, 90);
                Ball(b, new(0, .007f, .026f), new(.019f, .006f, .006f), 0x101010);
                b.localScale = Vector3.one * (.8f + i % 3 * .25f);
                fish.Add((b, t, .32f + i % 4 * .09f, i * 2.4f, (i % 5 - 2) / 2.2f));
            }
        }

        void Update()
        {
            foreach (var (body, tail, speed, phase, high) in fish)
            {
                float t = Time.time * speed + phase;
                Vector3 At(float a) => new(room.x * Mathf.Sin(a), room.y * high + .02f * Mathf.Sin(a * 2.3f), room.z * Mathf.Sin(a * 2 + phase));
                var p = At(t);
                body.localPosition = p;
                body.localRotation = Quaternion.LookRotation(At(t + .06f) - p);
                tail.localRotation = Quaternion.Euler(0, 28 * Mathf.Sin(Time.time * 9 + phase), 0);
            }
        }
    }
}
