using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>Oyuncunun sürdüğü her araç: motor, araba, bisiklet ve scooter. Kök yerde durur, +Z ileridir.</summary>
    internal abstract class Vehicle
    {
        internal Transform Root { get; private protected set; }
        internal Transform Lean { get; private protected set; }
        internal Transform Steer { get; private protected set; }
        internal readonly int Model;
        internal readonly RideLook Look;
        internal RideModel Spec => CareerState.RideModels[Model];
        internal bool Car => Spec.Kind == RideKind.Car;

        private protected Vehicle(int model, RideLook look) => (Model, Look) = (model, look);

        internal static Vehicle Make(Transform parent, int model, RideLook look = default) => CareerState.RideModels[model].Kind switch
        {
            RideKind.Car => new Otomobil(parent, model, look),
            RideKind.Motor => new Motor(parent, model, look: look),
            _ => new Hafif(parent, model, look)
        };

        // ---------- Ölçüler ----------

        /// <summary>Binenin kökü ve ayağını bastığı yer; arabada binen görünmez.</summary>
        internal abstract Vector3 SeatAt { get; }
        internal abstract Vector3 PegAt { get; }
        /// <summary>Kendi gözünden bakışta başın yeri.</summary>
        internal abstract Vector3 EyeAt { get; }
        /// <summary>Kendi gözünden bakışta başın öne eğikliği, derece: gidon ya da gösterge kadrajda kalsın.</summary>
        internal virtual float Gaze => 7;
        /// <summary>Kendi gözünden bakışın görüş açısı.</summary>
        internal virtual float Lens => 72;
        /// <summary>Gövdenin önü, yarı eni ve boyu: çarpma, park ve kamera bunlara bakar.</summary>
        internal abstract float Nose { get; }
        internal abstract float Wide { get; }
        internal virtual bool Stands => false;      // binen ayakta durur
        /// <summary>Deponun kapağı.</summary>
        internal virtual Vector3 Cap => SeatAt;
        /// <summary>Arabanın çarpışma kutusu; iki tekerlekliler kapsülle gider.</summary>
        internal virtual BoxCollider Shell => null;
        /// <summary>Ayakların kendi yeri (binenin kökünün yerelinde): pedal ya da tahta.</summary>
        internal virtual (Vector3 left, Vector3 right)? Steps => null;

        /// <summary>Modelin yarı boyu ve yarı eni: park yeri aranırken araç kurulmadan bilinir.</summary>
        internal static (float half, float wide) Size(int model)
        {
            var m = CareerState.RideModels[model];
            return m.Kind switch
            {
                RideKind.Car => (CarStyle)m.Shape switch { CarStyle.Sport => (2.30f, .99f), CarStyle.Sedan => (2.42f, .94f), _ => (1.98f, .85f) },
                RideKind.Bicycle => (.92f, .34f), RideKind.Scooter => (.64f, .30f), _ => (.95f, .34f)
            };
        }

        /// <summary>“Serçe 100 motoruna bin” gibi: aracın türüne göre.</summary>
        internal static string Hop(RideModel m) => m.Kind switch
        {
            RideKind.Car => $"{m.Name} arabasına bin", RideKind.Bicycle => $"{m.Name} bisikletine bin", RideKind.Scooter => $"{m.Name} scooter'ına bin", _ => $"{m.Name} motoruna bin"
        };

        // ---------- Hareket ----------

        internal abstract bool Solid { set; }
        internal abstract void Roll(float metres);
        /// <summary>Direksiyonun açısı (derece, sağ artı), yatış ve hız göstergesi (0–1).</summary>
        internal abstract void Pose(float handle, float lean, float speed);
        internal abstract Vector3 Hand(int side);
        internal abstract void Lamp(bool on);
        internal abstract void Brake(bool on);
        /// <summary>Park hâli.</summary>
        internal abstract void Down(bool down);
        /// <summary>Kendi gözünden bakış: arabanın içi yalnız o zaman kurulur.</summary>
        internal virtual void Inside(bool on) { }

        // ---------- Neon ----------

        private protected GameObject under;
        internal void Neon(bool on) { if (under && under.activeSelf != on) under.SetActive(on); }

        /// <summary>Alttan vuran renkli ışık ve yerdeki lekesi.</summary>
        private protected Light neon;
        private protected void Glow(float wide, float length, float power, float high = .24f)
        {
            if (Look.NeonRgb is not { } rgb) return;
            var glowing = Shapes.Root(Root, "Neon ışığı");
            under = glowing.gameObject;
            var l = Shapes.Root(glowing, "Işık", new Vector3(0, high, -.02f)).gameObject.AddLight();
            l.type = LightType.Point;
            l.color = StreetKit.Rgb(rgb);
            l.intensity = power;
            neon = l;
            l.range = Mathf.Max(wide, length) * .84f;
            l.shadows = LightShadows.None;
            l.Only(1 << StreetBuilder.Outside | 1);
            var pool = Shapes.Root(glowing, "Leke", new Vector3(0, .014f, 0));
            pool.localEulerAngles = new Vector3(90, 0, 0);
            pool.localScale = new Vector3(wide, length, 1);
            pool.gameObject.AddComponent<MeshFilter>().sharedMesh = Motor.Quad;
            var r = pool.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Motor.Pool(rgb);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private protected static GameObject Beam(Transform p, Vector3 at, float power, float range, float angle)
        {
            var light = Shapes.Root(p, "Far ışığı", at);
            light.localRotation = Quaternion.Euler(9, 0, 0);
            var l = light.gameObject.AddLight();
            l.type = LightType.Spot;
            l.intensity = power;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * .34f;
            l.color = new Color(1, .94f, .80f);
            l.shadows = LightShadows.None;
            l.Only(1 << StreetBuilder.Outside | 1);
            light.gameObject.SetActive(false);
            return light.gameObject;
        }
    }

    /// <summary>
    /// Sürülebilen araba. Dışı yoldaki arabalarla aynı kalıptandır; tekerleri döner, ön tekerler direksiyonla kırılır. Kendi gözünden
    /// bakınca içi kurulur: direksiyon, göstergeler, direkler, tavan ve aynalar.
    /// </summary>
    internal sealed class Otomobil : Vehicle
    {
        readonly CarStyle style;
        readonly Transform shell;
        readonly Transform[] wheels = new Transform[4], knuckles = new Transform[2];
        readonly GameObject beam, stop;
        readonly BoxCollider hit;
        readonly float radius, half, wide;
        Transform cabin, wheel, needle;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static CarStyle StyleOf(int model) => (CarStyle)CareerState.RideModels[model].Shape;

        // Süren, gözü EyeAt'e gelecek biçimde oturur; dışarıdan görünmez (camlar koyudur), kendi gözünden bakışta kolları görünür.
        internal override Vector3 SeatAt => EyeAt - P(0, 1.245f, .10f);
        internal override Vector3 PegAt => SeatAt + P(.11f, .17f - SeatAt.y, .74f);
        internal override Vector3 Cap => P(wide, .82f, -half * .52f);
        internal override BoxCollider Shell => hit;
        // Direksiyonun ortası ve yarıçapı.
        const float Rim = .185f;
        (float sill, float front) Board => style switch { CarStyle.Sport => (.80f, 1.02f), CarStyle.Sedan => (.93f, 1.16f), _ => (.92f, 1.0f) };
        Vector3 Hub => P(EyeAt.x, Board.sill - .055f, Board.front - .56f);
        float held;                         // direksiyonun dönüşü, derece
        internal override Vector3 EyeAt => style switch { CarStyle.Sport => P(-.33f, 1.02f, -.02f), CarStyle.Sedan => P(-.36f, 1.19f, -.06f), _ => P(-.34f, 1.18f, -.12f) };
        internal override float Nose => half;
        internal override float Wide => wide;
        internal override float Gaze => 6;

        internal Otomobil(Transform parent, int model, RideLook look) : base(model, look)
        {
            style = StyleOf(model);
            (half, wide) = Size(model);
            radius = style == CarStyle.Sport ? .345f : .32f;
            Root = Shapes.Root(parent, Spec.Name);
            Lean = Shapes.Root(Root, "Gövde");
            shell = Automobile(Lean, default, -90, Motor.PaintOf(model, look), style, rims: Motor.StripeOf(model, look));
            foreach (var c in shell.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            int n = 0;
            stop = Shapes.Root(Lean, "Fren ışığı").gameObject;
            foreach (var t in Children(shell))
                if (t.name == "Tekerlek" && n < 4)
                {
                    if (n < 2)
                    {
                        // Ön teker düşey eksende de döner.
                        var k = knuckles[n] = Shapes.Root(shell, "Aks", t.localPosition);
                        t.SetParent(k, true);
                    }
                    wheels[n++] = t;
                }
                else if (t.name == "Stop")
                {
                    // Sönük stop kaportada kalır; yanan eşi biraz önündedir.
                    var lit = Object.Instantiate(t.gameObject, stop.transform).transform;
                    lit.SetPositionAndRotation(t.position - Lean.forward * .012f, t.rotation);
                    t.GetComponent<Renderer>().sharedMaterial = Finish(0x6a1210, .8f);
                }
            stop.SetActive(false);
            float nose = style == CarStyle.Sport ? 2.13f : style == CarStyle.Sedan ? 2.30f : 1.86f;
            beam = Beam(Lean, P(0, .72f, nose + .05f), 210, 40, 74);
            // Plaka: ön ve arka levhaya yazılır; spor arabada levha yoktur, eklenir.
            string text = string.IsNullOrEmpty(look.Plate) ? Spec.Plate : look.Plate;
            foreach (int s in new[] { 1, -1 })
            {
                float z = style == CarStyle.Sport ? s > 0 ? 2.268f : -2.215f : s > 0 ? nose + .13f : -(style == CarStyle.Sedan ? 2.33f : 1.88f) - .13f, y = style == CarStyle.Sport ? s > 0 ? .34f : .50f : .42f;
                Block(Lean, P(0, y, z), P(.46f, .105f, .008f), Paint(0xf4f4ee), 0xf4f4ee);
                Motor.Plate(Lean, text, P(0, y, z + s * .008f), .070f, .42f, s > 0 ? 180 : 0);
            }
            if (look.NeonRgb is { } rgb)
            {
                foreach (int s in new[] { -1, 1 })
                    Put(Lean, "Neon", Tube(new[] { P(s * (wide - .10f), .165f, half * .42f), P(s * (wide - .10f), .165f, -half * .42f) }, .014f, 8), Paint(rgb, true));
                Glow(wide * 2 + 1.5f, half * 2 + 1.1f, 6, .16f);
            }
            if (model == CareerState.RideModels.Length - 1) Wings();
            hit = Root.gameObject.AddComponent<BoxCollider>();
            Solid = true;
            StreetBuilder.SetLayer(Root, StreetBuilder.Outside);
            // Sabit parçalar tek örgüye iner; dönen tekerler ve yanıp sönen stop ayrı kalır.
            foreach (var w in wheels) Weld(w, 0);
            Weld(shell, 0, knuckles[0], knuckles[1], wheels[2], wheels[3]);
        }

        // Anka'nın farkı: karbon ön dudak, yan etek, büyük kanat, kaput çıkışları ve boydan boya çift şerit.
        void Wings()
        {
            var carbon = Finish(0x101114, .62f, .2f);
            var stripe = Finish(Motor.StripeOf(Model, Look), .80f, .35f);
            Soft(Lean, P(0, .185f, 2.24f), P(1.66f, .035f, .30f), .014f, carbon, "Dudak");
            foreach (int s in new[] { -1, 1 })
            {
                Soft(Lean, P(s * .965f, .20f, -.05f), P(.07f, .07f, 2.0f), .02f, carbon, "Etek");
                Soft(Lean, P(s * .78f, .22f, 2.20f), P(.03f, .16f, .26f), .01f, carbon);
                Block(Lean, P(s * .52f, 1.12f, -1.98f), P(.035f, .34f, .16f), carbon, 0);
                Soft(Lean, P(s * .86f, 1.31f, -2.02f), P(.03f, .15f, .36f), .01f, carbon);
                for (int i = 0; i < 3; i++) Soft(Lean, P(s * .38f, .905f - i * .012f, 1.05f + i * .11f), P(.30f, .012f, .055f), .005f, carbon).localEulerAngles = P(9, 0, 0);
            }
            Soft(Lean, P(0, 1.30f, -2.02f), P(1.72f, .035f, .32f), .014f, carbon, "Kanat").localEulerAngles = P(-7, 0, 0);
            foreach (int s in new[] { -1, 1 }) Soft(Lean, P(s * .10f, 1.263f, -.20f), P(.12f, .010f, .62f), .004f, stripe);
        }

        static List<Transform> Children(Transform p) { var list = new List<Transform>(); foreach (Transform t in p) list.Add(t); return list; }

        // ---------- İçi ----------

        internal override void Inside(bool on)
        {
            if (on && !cabin) Furnish();
            if (!cabin || cabin.gameObject.activeSelf == on) return;
            cabin.gameObject.SetActive(on);
            if (neon) neon.intensity = on ? 1.4f : 6; // yerdeki ışık kabinin içini boyamasın
        }

        void Furnish()
        {
            cabin = Shapes.Root(Lean, "Kabin");
            bool sport = style == CarStyle.Sport;
            var (roof, brow, sill, front, top) = style switch   // tavan, ön cam üst kenarı, torpido, ön camın altı ve üstü (z)
            {
                CarStyle.Sport => (1.215f, 1.16f, .80f, 1.02f, .30f), CarStyle.Sedan => (1.43f, 1.36f, .93f, 1.16f, .46f), _ => (1.385f, 1.31f, .92f, 1.0f, .34f)
            };
            float w = style switch { CarStyle.Sport => .69f, CarStyle.Sedan => .71f, _ => .67f };
            var black = Finish(0x17181b, .30f);
            var soft = Finish(sport ? 0x3a1614 : 0x4a3626, .26f);
            var metal = Finish(0xb9bec4, .80f, .5f);
            var lining = Finish(0xb8b2a6, .08f);
            // Taban, arka bölme ve kapıların alt yarısı: gövdenin içi yoldan görünmesin.
            var mat = Finish(0x1c1d21, .06f);
            Box(cabin, P(0, .285f, .02f), P(w * 2 + .14f, .02f, front * 2 - .06f), 0x1c1d21).GetComponent<Renderer>().sharedMaterial = mat;
            Box(cabin, P(0, .60f, -front + .04f), P(w * 2 + .14f, .66f, .03f), 0x1c1d21).GetComponent<Renderer>().sharedMaterial = mat;
            Box(cabin, P(0, .52f, front + .03f), P(w * 2 + .14f, .50f, .03f), 0x1c1d21).GetComponent<Renderer>().sharedMaterial = mat;
            foreach (int s in new[] { -1, 1 })
            {
                Box(cabin, P(s * (w + .06f), .48f, 0), P(.03f, .40f, front * 2), 0x1c1d21).GetComponent<Renderer>().sharedMaterial = mat;
                // Kapının üst kenarı: kaportanın içte kalan şeridini örter.
                Soft(cabin, P(s * (w - .01f), sill + .028f, -.02f), P(.27f, .022f, front * 2 - .34f), .010f, black, "Kapı üstü");
            }
            // Torpido ve orta konsol.
            Soft(cabin, P(0, sill - .10f, front - .15f), P(w * 2 + .04f, .30f, .46f), .07f, black, "Torpido");
            Soft(cabin, P(0, sill - .19f, front - .39f), P(w * 2, .12f, .06f), .02f, soft);
            Soft(cabin, P(0, .52f, .18f), P(.24f, .26f, .95f), .05f, black, "Konsol");
            Put(cabin, "Vites", Tube(new[] { P(0, .64f, .30f), P(0, .76f, .27f) }, .010f, 8), metal);
            Ball(cabin, P(0, .78f, .266f), P(.055f, .055f, .055f), 0x17181b);
            var screen = Soft(cabin, P(.02f, sill - .02f, front - .395f), P(.26f, .13f, .02f), .008f, Finish(0x0d1420, .8f), "Ekran");
            screen.localEulerAngles = P(-8, 0, 0);
            for (int i = 0; i < 5; i++) Box(cabin, P(-.065f + i * .042f, sill - .035f + i % 3 * .008f, front - .409f), P(.016f, .03f + i % 3 * .016f, .004f), i % 2 == 0 ? 0x3fb8d8 : 0xe8a83a, true);
            foreach (float x in new[] { -w + .10f, w - .10f, .24f }) { var vent = Soft(cabin, P(x, sill - .07f, front - .39f), P(.13f, .07f, .02f), .01f, metal, "Izgara"); vent.localEulerAngles = P(-8, 0, 0); }
            // Gösterge: direksiyonun arkasında siperli iki saat.
            var dash = Shapes.Root(cabin, "Gösterge", P(EyeAt.x, sill + .040f, front - .42f));
            dash.localEulerAngles = P(-14, 0, 0);
            Soft(dash, P(0, .055f, .02f), P(.36f, .022f, .13f), .01f, black);
            foreach (int s in new[] { -1, 1 })
            {
                var dial = Shapes.Root(dash, "Saat", P(s * .083f, -.012f, 0));
                dial.localEulerAngles = P(-90, 0, 0);
                Disc(dial, default, .135f, .012f, 0x9aa0a6);
                Disc(dial, P(0, .008f, 0), .124f, .004f, 0x12141a);
                for (int i = 0; i <= 8; i++)
                {
                    float a = (-130 + i * 32.5f) * Mathf.Deg2Rad;
                    Box(dial, P(Mathf.Sin(a) * .050f, .011f, Mathf.Cos(a) * .050f), P(.004f, .002f, .012f), i > 6 ? 0xff4a3a : 0xf0ead8, true).localEulerAngles = P(0, -130 + i * 32.5f, 0);
                }
                var hand = Shapes.Root(dial, "İbre", P(0, .013f, 0));
                Box(hand, P(0, 0, .018f), P(.004f, .0018f, .052f), 0xff5a2a, true);
                hand.localEulerAngles = P(0, s < 0 ? -130 : -70, 0);
                if (s < 0) needle = hand;
            }
            // Direksiyon.
            wheel = Shapes.Root(cabin, "Direksiyon", Hub);
            wheel.localEulerAngles = P(-24, 0, 0);
            var spin = Shapes.Root(wheel, "Simit");
            var ring = new List<Vector3>();
            for (int i = 0; i < 28; i++) ring.Add(P(Mathf.Cos(i * Mathf.PI / 14) * Rim, Mathf.Sin(i * Mathf.PI / 14) * Rim, 0));
            Put(spin, "Çember", Tube(ring.ToArray(), .0155f, 10, true), black);
            Soft(spin, P(0, 0, .012f), P(.13f, .10f, .04f), .018f, black, "Göbek");
            foreach (var (a, b) in new[] { (P(-.06f, 0, .010f), P(-.178f, .012f, 0)), (P(.06f, 0, .010f), P(.178f, .012f, 0)), (P(0, -.045f, .010f), P(0, -.178f, 0)) }) Put(spin, "Kol", Tube(new[] { a, b }, .012f, 8), metal);
            Disc(spin, P(0, 0, -.012f), .05f, .006f, 0xd2a142).localEulerAngles = P(90, 0, 0);
            wheel = spin;
            // Tavan, direkler, kapı içleri, koltuk ve dikiz aynası.
            Box(cabin, P(0, roof, (top - .95f) / 2), P(w * 1.72f, .012f, top + .95f), 0xb8b2a6).GetComponent<Renderer>().sharedMaterial = lining;
            foreach (int s in new[] { -1, 1 })
            {
                Put(cabin, "Ön direk", Tube(Smooth(4, P(s * (w + .02f), sill - .02f, front - .04f), P(s * (w - .03f), (sill + brow) / 2 + .02f, (front + top) / 2 + .02f), P(s * (w - .12f), brow + .02f, top)), .026f, 8), black);
                Put(cabin, "Tavan kenarı", Tube(new[] { P(s * (w - .12f), brow + .02f, top), P(s * (w - .12f), roof - .02f, -.95f) }, .026f, 8), lining);
                Put(cabin, "Orta direk", Tube(new[] { P(s * (w + .03f), sill - .05f, -.34f), P(s * (w - .10f), roof - .03f, -.40f) }, .034f, 8), black);
                Soft(cabin, P(s * (w + .055f), sill - .24f, .25f), P(.06f, .46f, 1.5f), .025f, soft, "Kapı içi");
                Soft(cabin, P(s * (w + .02f), sill - .20f, .18f), P(.05f, .035f, .34f), .012f, black, "Kolçak");
            }
            Put(cabin, "Ön cam üstü", Tube(new[] { P(-(w - .12f), brow + .02f, top), P(w - .12f, brow + .02f, top) }, .026f, 8), black);
            Soft(cabin, P(0, brow - .055f, top + .02f), P(.24f, .065f, .025f), .012f, black, "Dikiz aynası");
            Soft(cabin, P(0, brow - .055f, top + .004f), P(.215f, .048f, .006f), .003f, Finish(0x9ab0c0, .97f, .6f));
            Line(cabin, P(0, brow - .02f, top + .02f), P(0, brow + .02f, top + .01f), .012f, 0x17181b);
            Soft(cabin, P(.36f, .60f, -.10f), P(.50f, .16f, .52f), .06f, soft, "Koltuk");
            Soft(cabin, P(.36f, .92f, -.42f), P(.48f, .62f, .16f), .07f, soft).localEulerAngles = P(-12, 0, 0);
            StreetBuilder.SetLayer(cabin, StreetBuilder.Outside);
        }

        // ---------- Hareket ----------

        // Sürülürken kutunun altı kaldırım taşının üstünde kalır.
        internal override bool Solid
        {
            set
            {
                float low = value ? .06f : .38f;
                hit.center = P(0, (low + 1.42f) / 2, 0);
                hit.size = P(wide * 2, 1.42f - low, half * 2);
            }
        }

        internal override void Roll(float metres)
        {
            // Tekerin ekseni yerel Y'dir; iki yandakiler ters bakar.
            float turn = metres / radius * Mathf.Rad2Deg;
            for (int i = 0; i < 4; i++) wheels[i].Rotate(0, i % 2 == 0 ? -turn : turn, 0, Space.Self);
        }

        internal override void Pose(float handle, float lean, float speed)
        {
            foreach (var k in knuckles) k.localRotation = Quaternion.Euler(0, Mathf.Clamp(handle, -34, 34), 0);
            Lean.localRotation = Quaternion.Euler(0, 0, lean);
            held = -handle * 4.2f;
            if (wheel) wheel.localRotation = Quaternion.Euler(0, 0, held);
            if (needle) needle.localEulerAngles = P(0, -130 + 260 * Mathf.Clamp01(speed), 0);
        }

        // Eller simidin iki yanındadır; çok dönünce el değiştirir gibi yerinde kalır.
        internal override Vector3 Hand(int side)
        {
            float a = ((side < 0 ? 168 : 12) + Mathf.Clamp(held, -52, 52)) * Mathf.Deg2Rad;
            return Hub + Quaternion.Euler(-24, 0, 0) * P(Mathf.Cos(a) * Rim, Mathf.Sin(a) * Rim, -.02f) - SeatAt;
        }

        internal override void Lamp(bool on)
        {
            if (beam.activeSelf == on) return;
            beam.SetActive(on);
            stop.SetActive(on);
        }

        internal override void Brake(bool on) { if (stop.activeSelf != (on || beam.activeSelf)) stop.SetActive(on || beam.activeSelf); }

        internal override void Down(bool down) { if (down) { Inside(false); Pose(0, 0, 0); Brake(false); } }
    }
}
