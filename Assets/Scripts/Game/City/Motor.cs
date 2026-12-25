using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Oyuncunun motorları: Serçe 100 (bacak siperlikli eski mahalle motoru), Martı 125 (kromlu klasik), Doğan 250 (çıplak spor).
    /// Kökü yere değen noktadır, +Z önü. Lean virajda yatan gövde, Steer dönen ön takımdır.
    /// </summary>
    internal sealed class Motor
    {
        internal readonly Transform Root, Lean, Steer;
        internal readonly int Model;
        internal readonly RideLook Look;
        static readonly int[] Paints = { 0x9c2c24, 0x1d5a66, 0x17191d }, Stripes = { 0xe9dcbc, 0xeadfc6, 0xe0601a };   // fabrika renkleri
        internal static int PaintOf(int model, RideLook look) => look.PaintRgb ?? Paints[model];
        internal static int StripeOf(int model, RideLook look) => look.StripeRgb ?? Stripes[model];
        /// <summary>Farların ve neonun yandığı saatler.</summary>
        internal static bool Dark { get { float hour = CareerMode.State.Data.minute / 60 % 24; return hour is < 7.4f or > 17.1f; } }
        static float Bright(int rgb) => ((rgb >> 16 & 255) * .30f + (rgb >> 8 & 255) * .59f + (rgb & 255) * .11f) / 255;
        const float FrontZ = .67f, RearZ = -.65f, R = .30f;
        static readonly Vector3 Pivot = new(0, .90f, .40f);
        static readonly Vector3 Rake = new Vector3(0, .64f, -.27f).normalized;   // gidonun döndüğü eğik eksen
        readonly Transform front, rear, needle, lens, stand;
        readonly GameObject glow, tail;
        readonly Material lensOff;
        readonly BoxCollider hit;

        internal static readonly Vector3 Seat = new(0, .335f, -.20f);            // binenin kökü
        internal static readonly Vector3 Peg = new(.235f, .36f, -.02f);
        static Vector3 Grip(int side) => new(side * .315f, 1.045f, .285f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal Motor(Transform parent, int model, bool bare = false, RideLook look = default)
        {
            Model = model;
            Look = look;
            int coat = PaintOf(model, look), band = StripeOf(model, look);
            Root = Shapes.Root(parent, CareerState.RideModels[model].Name);
            Lean = Shapes.Root(Root, "Gövde");
            Steer = Shapes.Root(Lean, "Ön takım", Pivot);
            Vector3 S(float x, float y, float z) => P(x, y, z) - Pivot;
            var chrome = Finish(0xc8ccd0, .88f, .75f);
            var black = Finish(0x17171a, .32f);
            var alloy = Finish(0x8e9296, .62f, .45f);
            var paint = Finish(coat, .82f, .10f);
            var second = Finish(band, .70f);
            var leather = Finish(model switch { 0 => 0x3a2419, 1 => 0x5a3320, _ => 0x141416 }, .34f);
            float fat = model == 2 ? .068f : model == 1 ? .052f : .046f;

            rear = Wheel(Lean, P(0, R, RearZ), fat, model, chrome, black, alloy, second);
            front = bare ? null : Wheel(Steer, S(0, R, FrontZ), fat * .92f, model, chrome, black, alloy, second);

            // Kadro: boyundan selenin altına inen omurga, motoru saran alt beşik, salıncak.
            var frame = model == 2 ? second : model == 0 ? paint : black;
            if (model == 0)
                Put(Lean, "Omurga", Tube(Smooth(8, P(0, .88f, .38f), P(0, .66f, .27f), P(0, .50f, .08f), P(0, .50f, -.14f), P(0, .62f, -.36f)), .066f, 14), paint);
            else
            {
                Put(Lean, "Omurga", Tube(Smooth(6, P(0, .88f, .37f), P(0, .80f, .20f), P(0, .74f, -.10f), P(0, .70f, -.46f)), .032f, 10), frame);
                foreach (int s in new[] { -1, 1 })
                    Put(Lean, "Beşik", Tube(Smooth(8, P(s * .03f, .82f, .36f), P(s * .09f, .50f, .28f), P(s * .11f, .24f, .16f), P(s * .11f, .22f, -.16f), P(s * .10f, .46f, -.28f), P(s * .07f, .70f, -.32f)), .017f, 8), frame);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Put(Lean, "Salıncak", Tube(new[] { P(s * .085f, .33f, -.18f), P(s * .095f, .30f, RearZ - .03f) }, .020f, 8), model == 2 ? alloy : frame);
                // Arka amortisör: yay ve krom gövde.
                Vector3 lo = P(s * .125f, .34f, RearZ + .05f), hi = P(s * .115f, .69f, RearZ + .22f);
                Put(Lean, "Amortisör", Tube(new[] { lo, hi }, .013f, 8), chrome);
                Put(Lean, "Yay", Tube(Coil(lo, hi, .028f, 7), .0055f, 5), model == 2 ? second : chrome);
                Put(Lean, "Basamak", Tube(new[] { P(s * .12f, .335f, -.02f), P(s * .285f, .335f, -.02f) }, .013f, 8), black);
            }

            Engine(model, chrome, black, alloy, second);
            Exhaust(model, chrome, alloy);

            // Depo, sele, yan kapaklar ve kuyruk.
            var turn = Quaternion.Euler(0, -90, 0);
            Transform Hull(string name, Material m, params (float x, float w, float lo, float hi, float hard)[] rings)
            {
                var t = Put(Lean, name, Loft(Fine(5, rings)), m);
                t.localRotation = turn;
                return t;
            }
            if (model == 0)
            {
                Hull("Sele", leather, (-.62f, .070f, .745f, .790f, 2.6f), (-.55f, .125f, .725f, .815f, 3), (-.36f, .140f, .715f, .812f, 3.2f), (-.16f, .125f, .715f, .795f, 3.2f), (-.02f, .080f, .720f, .772f, 2.8f));
                Hull("Kuyruk", paint, (-.72f, .035f, .60f, .66f, 2.4f), (-.60f, .100f, .52f, .72f, 2.8f), (-.38f, .128f, .46f, .725f, 3), (-.16f, .115f, .46f, .72f, 3), (.02f, .060f, .50f, .66f, 2.6f));
                foreach (int s in new[] { -1, 1 })
                {
                    // Bacak siperliği: iki yana açılan krem kanat.
                    var wing = Soft(Lean, P(s * .175f, .56f, .30f), P(.20f, .52f, .030f), .014f, second, "Siperlik");
                    wing.localRotation = Quaternion.Euler(-19, s * 24, s * 3);
                    var rim = Soft(Lean, P(s * .262f, .57f, .262f), P(.022f, .54f, .040f), .010f, paint);
                    rim.localRotation = wing.localRotation;
                }
                Soft(Lean, P(0, .70f, .335f), P(.17f, .30f, .035f), .015f, second).localEulerAngles = P(-21, 0, 0);
                var ink = Bright(coat) > .55f ? new Color(.30f, .10f, .08f) : new Color(.95f, .90f, .74f);
                StreetKit.Sign(Lean, "SERÇE", P(.131f, .60f, -.30f), .062f, ink, 270);
                StreetKit.Sign(Lean, "SERÇE", P(-.131f, .60f, -.30f), .062f, ink, 90);
            }
            else
            {
                if (!bare)
                {
                    if (model == 1)
                    {
                        Hull("Depo", paint, (-.06f, .050f, .77f, .83f, 2.2f), (.02f, .100f, .74f, .895f, 2.5f), (.16f, .138f, .73f, .945f, 2.6f), (.28f, .128f, .745f, .945f, 2.5f), (.36f, .070f, .78f, .905f, 2.2f));
                        foreach (int s in new[] { -1, 1 }) Soft(Lean, P(s * .126f, .845f, .15f), P(.030f, .085f, .17f), .014f, chrome, "Diz sacı");
                    }
                    else
                    {
                        Hull("Depo", paint, (-.08f, .055f, .76f, .84f, 2.4f), (.02f, .115f, .73f, .925f, 2.8f), (.15f, .165f, .72f, .985f, 3), (.27f, .150f, .74f, .970f, 2.8f), (.36f, .080f, .79f, .92f, 2.4f));
                        foreach (int s in new[] { -1, 1 })
                        {
                            // Depo kanatları ve hava kanalı.
                            var fin = Soft(Lean, P(s * .175f, .76f, .27f), P(.030f, .15f, .26f), .014f, second, "Kanat");
                            fin.localRotation = Quaternion.Euler(-16, s * 14, s * -8);
                            Soft(Lean, P(s * .165f, .68f, .30f), P(.050f, .12f, .16f), .016f, black).localRotation = Quaternion.Euler(-16, s * 12, 0);
                        }
                    }
                    Disc(Lean, P(0, model == 2 ? .990f : .950f, .19f), .062f, .016f, 0xc8ccd0);
                    string name = model == 1 ? "MARTI" : "DOĞAN";
                    // Yazı şeridin rengindedir; boyaya yakın düşerse okunan bir renge döner.
                    var ink = StreetKit.Rgb(Mathf.Abs(Bright(band) - Bright(coat)) > .22f ? band : Bright(coat) > .5f ? 0x1c1e24 : 0xf2e8cc);
                    float out_ = model == 1 ? .146f : .172f;
                    StreetKit.Sign(Lean, name, P(out_, model == 1 ? .845f : .87f, .13f), .060f, ink, 270);
                    StreetKit.Sign(Lean, name, P(-out_, model == 1 ? .845f : .87f, .13f), .060f, ink, 90);
                }
                if (model == 1)
                {
                    Hull("Sele", leather, (-.66f, .080f, .755f, .800f, 2.8f), (-.58f, .125f, .735f, .830f, 3.2f), (-.36f, .138f, .725f, .822f, 3.4f), (-.14f, .122f, .725f, .805f, 3.2f), (-.03f, .080f, .735f, .790f, 2.8f));
                    for (int i = 0; i < 7; i++) Soft(Lean, P(0, .819f - Mathf.Abs(i - 5) * .002f, -.58f + i * .068f), P(.20f, .010f, .012f), .004f, black);
                    foreach (int s in new[] { -1, 1 }) Soft(Lean, P(s * .118f, .56f, -.30f), P(.028f, .16f, .22f), .012f, paint, "Yan kapak");
                }
                else
                {
                    Hull("Sele", leather, (-.44f, .105f, .775f, .845f, 3), (-.34f, .130f, .750f, .838f, 3.2f), (-.18f, .128f, .735f, .815f, 3.2f), (-.04f, .085f, .740f, .815f, 2.8f));
                    Hull("Kuyruk", paint, (-.78f, .035f, .83f, .87f, 2.4f), (-.64f, .080f, .77f, .885f, 2.8f), (-.46f, .110f, .70f, .860f, 3), (-.26f, .105f, .64f, .745f, 3));
                    Soft(Lean, P(0, .878f, -.60f), P(.13f, .045f, .20f), .02f, leather).localEulerAngles = P(9, 0, 0);
                    foreach (int s in new[] { -1, 1 }) Soft(Lean, P(s * .100f, .80f, -.56f), P(.014f, .040f, .26f), .006f, second).localEulerAngles = P(8, s * 5, 0);
                }
            }

            // Arka çamurluk, stop, plaka, sinyaller.
            Put(Lean, "Arka çamurluk", Tube(Arc(P(0, R, RearZ), R + .035f, model == 2 ? 95 : 35, 175, 14), fat + .012f, 10), model == 2 ? black : paint);
            float back = model == 2 ? -.80f : -.955f, high = model == 2 ? .80f : .60f;
            Soft(Lean, P(0, high, back + .02f), P(.10f, .075f, .06f), .016f, black);
            var red = Soft(Lean, P(0, high, back - .012f), P(.088f, .060f, .02f), .008f, Paint(0xc01a14, true), "Stop");
            tail = red.gameObject;
            tail.SetActive(false);
            Soft(Lean, P(0, high, back - .008f), P(.086f, .058f, .02f), .008f, Finish(0x7a1410, .8f));
            // Plaka çamurluğun sırtına yatar: dik dursa yuvarlak sac yazının ortasından çıkar.
            float tip = (model == 2 ? 33 : 27) * Mathf.Deg2Rad, far = R + .035f + fat + .012f + .014f;
            var mount = Shapes.Root(Lean, "Plakalık", P(0, R + far * Mathf.Sin(tip), RearZ - far * Mathf.Cos(tip)));
            mount.localEulerAngles = P(tip * Mathf.Rad2Deg, 0, 0);
            Soft(mount, P(0, 0, .012f), P(.07f, .06f, .022f), .005f, black);
            Soft(mount, P(0, 0, 0), P(.175f, .115f, .010f), .004f, Finish(0xf0efe8, .4f), "Plaka");
            Plate(mount, string.IsNullOrEmpty(look.Plate) ? CareerState.RideModels[model].Plate : look.Plate, P(0, 0, -.008f), .036f, .162f, 0);
            Neon();
            foreach (int s in new[] { -1, 1 })
            {
                Line(Lean, P(s * .04f, high + .01f, back + .03f), P(s * .125f, high + .01f, back + .02f), .012f, 0x2a2b2e);
                Ball(Lean, P(s * .135f, high + .01f, back + .015f), P(.045f, .042f, .042f), 0xe88a1a);
            }

            // ---------- Ön takım ----------
            foreach (int s in new[] { -1, 1 })
            {
                Put(Steer, "Maşa", Tube(new[] { S(s * .083f, R, FrontZ), S(s * .083f, .58f, .545f) }, model == 2 ? .027f : .022f, 10), model == 2 ? alloy : black);
                Put(Steer, "Maşa borusu", Tube(new[] { S(s * .083f, .56f, .553f), S(s * .083f, .97f, .380f) }, .017f, 10), chrome);
                Soft(Steer, S(s * .30f, 1.062f, .330f), P(.13f, .016f, .018f), .006f, chrome, "Manet").localEulerAngles = P(0, s * 14, 0);
                Put(Steer, "Elcik", Tube(new[] { S(s * .235f, 1.050f, .305f), S(s * .375f, 1.038f, .262f) }, .0185f, 10), black);
                Put(Steer, "Ayna kolu", Tube(Smooth(5, S(s * .22f, 1.055f, .315f), S(s * .27f, 1.13f, .33f), S(s * .30f, 1.215f, .315f)), .0055f, 6), black);
                var mirror = model == 2 ? Soft(Steer, S(s * .305f, 1.235f, .315f), P(.135f, .070f, .022f), .010f, black) : Disc(Steer, S(s * .305f, 1.24f, .315f), .10f, .018f, 0x17171a);
                mirror.localEulerAngles = model == 2 ? P(0, s * -10, 0) : P(90, s * -10, 0);
                var glass = model == 2 ? Soft(Steer, S(s * .304f, 1.235f, .302f), P(.120f, .058f, .008f), .003f, Finish(0xa8bcc8, .97f, .6f)) : Disc(Steer, S(s * .304f, 1.24f, .303f), .088f, .006f, 0xb8c8d0);
                glass.localEulerAngles = mirror.localEulerAngles;
                Line(Steer, S(s * .09f, .80f, .47f), S(s * .165f, .80f, .49f), .012f, 0x2a2b2e);
                Ball(Steer, S(s * .172f, .80f, .49f), P(.045f, .042f, .042f), 0xe88a1a);
            }
            foreach (float y in new[] { .80f, .955f }) Soft(Steer, S(0, y, .60f - y * .225f), P(.225f, .032f, .062f), .012f, model == 2 ? alloy : black, "Tabla");
            Put(Steer, "Gidon", Tube(Smooth(6, S(-.31f, 1.044f, .283f), S(-.17f, 1.062f, .325f), S(-.07f, 1.000f, .368f), S(.07f, 1.000f, .368f), S(.17f, 1.062f, .325f), S(.31f, 1.044f, .283f)), .0125f, 8), model == 2 ? black : chrome);
            Put(Steer, "Ön çamurluk", Tube(Arc(P(0, R, FrontZ) - Pivot, R + .034f, 28, 150, 16), fat + .008f, 10), model == 1 ? chrome : paint);
            foreach (int s in new[] { -1, 1 }) Line(Steer, S(s * .062f, R + .02f, FrontZ), S(s * .050f, .60f, .60f), .010f, 0x9a9ea2);

            // Far ve gösterge.
            var bowl = Put(Steer, "Far", Turned(new Vector2(98, 0), new Vector2(102, -14), new Vector2(98, -40), new Vector2(78, -88), new Vector2(40, -118), new Vector2(0, -126)), model == 1 ? chrome : model == 0 ? paint : black, S(0, .885f, .565f));
            bowl.localEulerAngles = P(90, 0, 0);
            Put(Steer, "Far çerçevesi", Tube(Ring(.094f), .009f, 8, true), chrome, S(0, .885f, .568f)).localEulerAngles = P(90, 0, 0);
            lens = Disc(Steer, S(0, .885f, .566f), .184f, .018f, 0xe9eef0);
            lens.localEulerAngles = P(90, 0, 0);
            lens.name = "Far camı";
            lensOff = Finish(0xdfe6ea, .97f, .15f);
            lens.GetComponent<Renderer>().sharedMaterial = lensOff;
            var dash = Shapes.Root(Steer, "Gösterge", S(0, 1.045f, .405f));
            dash.localEulerAngles = P(-38, 0, 0);
            Disc(dash, default, .118f, .044f, 0x202226);
            Disc(dash, P(0, .023f, 0), .108f, .003f, 0xf1ead6);
            for (int i = 0; i <= 8; i++)
            {
                float a = (-130 + i * 32.5f) * Mathf.Deg2Rad;
                Box(dash, P(Mathf.Sin(a) * .044f, .0255f, Mathf.Cos(a) * .044f), P(.0035f, .001f, .012f), i > 6 ? 0xc02a1a : 0x1c1c20).localEulerAngles = P(0, -130 + i * 32.5f, 0);
            }
            needle = Shapes.Root(dash, "İbre", P(0, .0275f, 0));
            Box(needle, P(0, 0, .016f), P(.0036f, .0015f, .046f), 0xd2301c);
            Disc(needle, default, .012f, .003f, 0x1c1c20);
            needle.localEulerAngles = P(0, -130, 0);

            if (!bare)
            {
                var light = Shapes.Root(Steer, "Far ışığı", S(0, .90f, .62f));
                light.localRotation = Quaternion.Euler(9, 0, 0);
                glow = light.gameObject;
                var l = glow.AddLight();
                l.type = LightType.Spot;
                l.intensity = 150;
                l.range = 34;
                l.spotAngle = 62;
                l.innerSpotAngle = 20;
                l.color = new Color(1, .94f, .80f);
                l.shadows = LightShadows.None;
                l.Only(1 << StreetBuilder.Outside | 1);
                glow.SetActive(false);
            }
            stand = Shapes.Root(Lean, "Yan ayak");
            Line(stand, P(-.10f, .27f, -.04f), P(-.245f, .012f, .02f), .020f, 0x6a6e72);
            Soft(stand, P(-.252f, .010f, .02f), P(.06f, .016f, .05f), .006f, black);

            foreach (var c in Root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            StreetBuilder.SetLayer(Root, StreetBuilder.Outside);
            Neon(false);
            // Sabit parçalar tek örgüye iner; dönenler ayrı kalır.
            Weld(needle, 0);
            Weld(rear, 0);
            if (front) Weld(front, 0);
            Weld(Steer, 0, front, needle, lens);
            Weld(Lean, 0, Steer, rear, stand, tail.transform);
            if (bare) return;
            hit = Root.gameObject.AddComponent<BoxCollider>();
            hit.center = P(0, .60f, 0);
            hit.size = P(.55f, 1.15f, 1.9f);
            Down(true);
        }

        /// <summary>Plaka yazısı: uzun ya da geniş harfli yazı levhaya sığana kadar küçülür.</summary>
        internal static void Plate(Transform p, string text, Vector3 at, float high, float wide, float yaw)
        {
            var t = StreetKit.Sign(p, text, at, high, new Color(.07f, .07f, .09f), yaw);
            t.font.RequestCharactersInTexture(text, t.fontSize, t.fontStyle);
            float sum = 0;
            foreach (char c in text) if (t.font.GetCharacterInfo(c, out var i, t.fontSize, t.fontStyle)) sum += i.advance;
            float w = sum * t.characterSize / 10;
            if (w > wide) t.characterSize *= wide / w;
        }

        // ---------- Neon ----------

        GameObject under;

        // Karterin iki yanında ışıklı boru; altında renkli ışık ve yere vuran leke.
        void Neon()
        {
            if (Look.NeonRgb is not { } rgb) return;
            var tube = Paint(rgb, true);
            foreach (int s in new[] { -1, 1 })
            {
                Put(Lean, "Neon", Tube(Smooth(5, P(s * .118f, .262f, .30f), P(s * .135f, .200f, .16f), P(s * .135f, .200f, -.20f), P(s * .118f, .240f, -.36f)), .0085f, 8), tube);
                Put(Lean, "Neon", Tube(new[] { P(s * .100f, .33f, -.40f), P(s * .108f, .318f, RearZ + .10f) }, .0065f, 8), tube);
            }
            var glowing = Shapes.Root(Root, "Neon ışığı");
            under = glowing.gameObject;
            var c = StreetKit.Rgb(rgb);
            var l = Shapes.Root(glowing, "Işık", P(0, .24f, -.02f)).gameObject.AddLight();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = 2.6f;
            l.range = 2.1f;
            l.shadows = LightShadows.None;
            l.Only(1 << StreetBuilder.Outside | 1);
            var pool = Shapes.Root(glowing, "Leke", P(0, .014f, 0));
            pool.localEulerAngles = P(90, 0, 0);
            pool.localScale = P(1.5f, 2.5f, 1);
            pool.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad;
            var r = pool.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Pool(rgb);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Neonun yere vuran ışığı; borular hep renklidir.</summary>
        internal void Neon(bool on) { if (under && under.activeSelf != on) under.SetActive(on); }

        static Mesh quad;
        static Mesh Quad
        {
            get
            {
                if (quad) return quad;
                quad = new Mesh { name = "Kare" };
                quad.SetVertices(new[] { P(-.5f, -.5f, 0), P(.5f, -.5f, 0), P(.5f, .5f, 0), P(-.5f, .5f, 0) });
                quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                quad.RecalculateNormals();
                return quad;
            }
        }
        static readonly Dictionary<int, Material> pools = new();
        static Texture2D soft;
        internal static Material Pool(int rgb)
        {
            if (pools.TryGetValue(rgb, out var m) && m) return m;
            if (!soft)
            {
                soft = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float a = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f);
                        soft.SetPixel(x, y, new Color(1, 1, 1, a * a * (3 - 2 * a)));
                    }
                soft.Apply(false, true);
            }
            m = new Material(Bootstrap.Current.smokeBillboard);
            m.SetTexture("_BaseMap", soft);
            var c = StreetKit.Rgb(rgb);
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, .62f));
            return pools[rgb] = m;
        }

        // Blok, silindir ve soğutma kanatları.
        void Engine(int model, Material chrome, Material black, Material alloy, Material second)
        {
            if (model == 0)
            {
                // Yatık tek silindir.
                Soft(Lean, P(0, .345f, -.02f), P(.21f, .20f, .30f), .05f, alloy, "Karter");
                foreach (int s in new[] { -1, 1 }) Disc(Lean, P(s * .115f, .345f, -.03f), .17f, .035f, 0xb4b8bc).localEulerAngles = P(0, 0, 90);
                for (int i = 0; i < 6; i++) Soft(Lean, P(0, .372f + i * .003f, .16f + i * .026f), P(.150f, .130f, .010f), .004f, alloy);
                Soft(Lean, P(0, .392f, .325f), P(.115f, .110f, .045f), .016f, black, "Kapak");
                return;
            }
            float w = model == 2 ? .27f : .23f;
            Soft(Lean, P(0, .345f, -.03f), P(w, .23f, .36f), .055f, model == 2 ? black : alloy, "Karter");
            foreach (int s in new[] { -1, 1 })
            {
                var cover = Disc(Lean, P(s * (w / 2 + .012f), .335f, .04f), .195f, .045f, model == 2 ? 0x3a3c40 : 0xc4c8cc);
                cover.localEulerAngles = P(0, 0, 90);
                for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Disc(Lean, P(s * (w / 2 + .036f), .335f + .078f * Mathf.Sin(a), .04f + .078f * Mathf.Cos(a)), .014f, .010f, 0x2a2b2e).localEulerAngles = P(0, 0, 90); }
                Disc(Lean, P(s * (w / 2 + .006f), .345f, -.14f), .13f, .035f, model == 2 ? 0x2a2c30 : 0xa8acb0).localEulerAngles = P(0, 0, 90);
            }
            // Dik silindir, öne on beş derece yatık.
            var jug = Shapes.Root(Lean, "Silindir", P(0, .47f, .045f));
            jug.localEulerAngles = P(15, 0, 0);
            Disc(jug, P(0, .08f, 0), .125f, .20f, 0x3a3c40);
            for (int i = 0; i < 7; i++) Soft(jug, P(0, .012f + i * .024f, 0), P(.182f, .008f, .188f), .003f, alloy);
            Soft(jug, P(0, .205f, 0), P(.165f, .065f, .175f), .022f, model == 2 ? second : alloy, "Kapak");
            // Karbüratör ve hava filtresi.
            Put(Lean, "Karbüratör", Tube(new[] { P(0, .60f, -.02f), P(0, .605f, -.13f) }, .030f, 10), alloy);
            Soft(Lean, P(0, .605f, -.20f), P(.13f, .11f, .12f), .04f, black);
        }

        void Exhaust(int model, Material chrome, Material alloy)
        {
            var pipe = model == 0 ? Finish(0x6f5a48, .35f, .35f) : model == 1 ? chrome : Finish(0x4a4c50, .55f, .5f);
            if (model == 0)
            {
                Put(Lean, "Egzoz", Tube(Smooth(8, P(.03f, .34f, .32f), P(.09f, .24f, .30f), P(.135f, .205f, .10f), P(.145f, .215f, -.22f)), .020f, 10), pipe);
                Put(Lean, "Susturucu", Tube(Smooth(4, P(.147f, .216f, -.20f), P(.152f, .232f, -.34f), P(.158f, .275f, -.86f)), .040f, 14), chrome);
            }
            else if (model == 1)
            {
                Put(Lean, "Egzoz", Tube(Smooth(8, P(.02f, .62f, .16f), P(.08f, .56f, .27f), P(.125f, .34f, .26f), P(.15f, .225f, .08f), P(.155f, .235f, -.24f)), .021f, 10), pipe);
                Put(Lean, "Susturucu", Tube(Smooth(4, P(.156f, .236f, -.22f), P(.160f, .252f, -.38f), P(.166f, .315f, -.92f)), .043f, 14), chrome);
            }
            else
            {
                Put(Lean, "Egzoz", Tube(Smooth(8, P(.02f, .62f, .16f), P(.06f, .54f, .29f), P(.06f, .26f, .24f), P(.10f, .195f, .02f), P(.150f, .25f, -.24f), P(.165f, .38f, -.36f)), .024f, 10), pipe);
                Put(Lean, "Susturucu", Tube(Smooth(4, P(.166f, .375f, -.35f), P(.172f, .44f, -.46f), P(.178f, .60f, -.76f)), .050f, 16), Finish(0x202226, .6f, .3f));
                Put(Lean, "Susturucu ağzı", Tube(new[] { P(.178f, .592f, -.745f), P(.180f, .615f, -.79f) }, .040f, 14), chrome);
            }
        }

        // model 0-1: telli jant, 2: beş kollu döküm jant.
        static Transform Wheel(Transform parent, Vector3 at, float fat, int model, Material chrome, Material black, Material alloy, Material second)
        {
            var w = Shapes.Root(parent, "Teker", at);
            float mid = R - fat, rim = mid - fat * .72f;
            Put(w, "Lastik", Tube(Arc(default, mid, 0, 360, 36), fat, 12, true), black);
            Put(w, "Jant", Tube(Arc(default, rim, 0, 360, 36), model == 2 ? .020f : .014f, 8, true), model == 2 ? second : chrome);
            if (model < 2)
                for (int i = 0; i < 20; i++)
                {
                    // Teller göbeğin iki yanından çapraz çıkar.
                    float a = i * 18 * Mathf.Deg2Rad, b = a + (i % 4 < 2 ? .5f : -.5f), x = i % 2 == 0 ? .032f : -.032f;
                    Put(w, "Tel", Tube(new[] { P(x, Mathf.Sin(b) * .036f, Mathf.Cos(b) * .036f), P(x * .15f, Mathf.Sin(a) * rim, Mathf.Cos(a) * rim) }, .0022f, 4), chrome);
                }
            else
                for (int i = 0; i < 5; i++)
                    foreach (float k in new[] { -.13f, .13f })
                    {
                        float a = i * 72 * Mathf.Deg2Rad, b = a + k;
                        Put(w, "Kol", Tube(new[] { P(0, Mathf.Sin(a) * .03f, Mathf.Cos(a) * .03f), P(0, Mathf.Sin(b) * rim, Mathf.Cos(b) * rim) }, .011f, 6), Finish(0x2a2c30, .5f));
                    }
            Disc(w, default, .085f, .105f, model == 2 ? 0x2a2c30 : 0xb8bcc0).localEulerAngles = P(0, 0, 90);
            if (model > 0)
            {
                // Fren diski: delikli görünsün diye koyu benekli.
                Disc(w, P(.062f, 0, 0), .235f, .006f, 0xa4a8ac).localEulerAngles = P(0, 0, 90);
                for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; Disc(w, P(.062f, Mathf.Sin(a) * .092f, Mathf.Cos(a) * .092f), .016f, .008f, 0x2a2b2e).localEulerAngles = P(0, 0, 90); }
            }
            else Disc(w, P(-.02f, 0, 0), .16f, .05f, 0x9a9ea2).localEulerAngles = P(0, 0, 90); // kampana
            return w;
        }

        // Tekerin düzleminde (YZ) yay; tam turda uç yinelenmez.
        static List<Vector3> Arc(Vector3 c, float r, float from, float to, int steps)
        {
            var list = new List<Vector3>();
            int n = to - from >= 360 ? steps : steps + 1;
            for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad; list.Add(c + P(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r)); }
            return list;
        }

        static List<Vector3> Ring(float r)
        {
            var list = new List<Vector3>();
            for (int i = 0; i < 28; i++) { float a = i * 2 * Mathf.PI / 28; list.Add(P(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            return list;
        }

        static List<Vector3> Coil(Vector3 a, Vector3 b, float r, int turns)
        {
            var list = new List<Vector3>();
            var turn = Quaternion.FromToRotation(Vector3.up, b - a);
            for (int i = 0; i <= turns * 10; i++)
            {
                float t = i / (turns * 10f), w = i * 36 * Mathf.Deg2Rad;
                list.Add(Vector3.Lerp(a, b, .12f + t * .74f) + turn * P(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r));
            }
            return list;
        }

        // ---------- Hareket ----------

        internal bool Solid { set { if (hit) hit.enabled = value; } }

        internal void Roll(float metres)
        {
            float turn = metres / R * Mathf.Rad2Deg;
            rear.Rotate(turn, 0, 0, Space.Self);
            if (front) front.Rotate(turn, 0, 0, Space.Self);
        }

        /// <summary>Gidonun açısı (derece, sağ artı), yatış ve hız göstergesi (0–1).</summary>
        internal void Pose(float handle, float lean, float speed)
        {
            Steer.localRotation = Quaternion.AngleAxis(handle, Rake);
            Lean.localRotation = Quaternion.Euler(0, 0, lean);
            needle.localEulerAngles = P(0, -130 + 260 * Mathf.Clamp01(speed), 0);
        }

        /// <summary>Elin gidondaki yeri, binenin kökünün yerelinde.</summary>
        internal Vector3 Hand(int side) => Pivot + Steer.localRotation * (Grip(side) - Pivot) - Seat;

        internal void Lamp(bool on)
        {
            if (!glow || glow.activeSelf == on) return;
            glow.SetActive(on);
            tail.SetActive(on);
            lens.GetComponent<Renderer>().sharedMaterial = on ? Paint(0xfff2cc, true) : lensOff;
        }

        internal void Brake(bool on) { if (tail && glow) tail.SetActive(on || glow.activeSelf); }

        /// <summary>Yan ayak: park hâlinde motor sola hafifçe yatık durur, gidon kırıktır.</summary>
        internal void Down(bool down)
        {
            stand.gameObject.SetActive(down);
            if (down) Pose(-24, 7, 0);
        }
    }

    /// <summary>Binenin kaskı: başı kulakların altına kadar sarar, altındaki şapkayı gizler; çıkarınca şapka geri gelir.</summary>
    internal sealed class RiderHelmet
    {
        // Yüzü açık kask: yumurta biçimli kabuk, önde yüzün, altta boynun açıklığı. Açılar derece; 0 öndür.
        static readonly Vector3 Mid = new(0, .190f, -.004f), Half = new(.212f, .224f, .222f);
        const float Open = 15, Low = -46;
        static Vector3 On(float turn, float up, float k)
        {
            float a = turn * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad;
            return Mid + new Vector3(Half.x * Mathf.Sin(a) * Mathf.Cos(b), Half.y * Mathf.Sin(b), Half.z * Mathf.Cos(a) * Mathf.Cos(b)) * k;
        }
        static float Rim(float turn) => Mathf.Lerp(Open, Low, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(58, 84, Mathf.Abs(Mathf.DeltaAngle(0, turn)))));

        static Mesh outer, inner, peak;
        static Mesh Shell(float k, bool inside)
        {
            ref var kept = ref inside ? ref inner : ref outer;
            if (kept) return kept;
            const int N = 64, M = 18;
            var v = new Vector3[(N + 1) * (M + 1)];
            var t = new List<int>();
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= M; j++)
                {
                    float turn = i * 360f / N;
                    v[i * (M + 1) + j] = On(turn, Mathf.Lerp(90, Rim(turn), j / (float)M), k);
                    if (i == N || j == M) continue;
                    int a = i * (M + 1) + j, b = a + M + 1;
                    t.AddRange(inside ? new[] { a, a + 1, b, b, a + 1, b + 1 } : new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
            kept = new Mesh { name = inside ? "Kask içi" : "Kask" };
            kept.SetVertices(v);
            var n = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { var d = v[i] - Mid; n[i] = new Vector3(d.x / (Half.x * Half.x), d.y / (Half.y * Half.y), d.z / (Half.z * Half.z)).normalized * (inside ? -1 : 1); }
            kept.SetNormals(n);
            kept.SetTriangles(t, 0);
            kept.RecalculateBounds();
            return kept;
        }

        // İki yüzü de görünen ince şerit; yol yz düzlemindedir.
        static Mesh Band(List<Vector3> path, float half)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < path.Count; i++)
            {
                var d = (path[i] - Mid).normalized;
                // Kabuğun yuvarlaklığına uyar: kenarları biraz aşağıdadır.
                foreach (float x in new[] { -half, 0, half }) { v.Add(path[i] + new Vector3(x, 0, 0) - d * (x == 0 ? 0 : half * half / (2 * Half.x))); n.Add(d); }
                if (i == 0) continue;
                for (int s = 0; s < 2; s++) { int a = (i - 1) * 3 + s, b = i * 3 + s; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            }
            var m = new Mesh { name = "Kask şeridi" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh Peak()
        {
            if (peak) return peak;
            const int N = 20;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float turn = Mathf.Lerp(-52, 52, i / (float)N), far = .082f * Mathf.Cos(turn * 1.55f * Mathf.Deg2Rad) + .010f;
                Vector3 near = On(turn, Open + 4, .99f), out_ = near + (Quaternion.Euler(0, turn, 0) * Vector3.forward) * far + Vector3.down * (.12f * far);
                foreach (var p in new[] { near + Vector3.up * .006f, out_ + Vector3.up * .002f, near - Vector3.up * .006f, out_ - Vector3.up * .003f }) v.Add(p);
                if (i == 0) continue;
                int a = (i - 1) * 4, b = i * 4;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1, a + 2, b + 2, a + 3, b + 2, b + 3, a + 3, a + 1, a + 3, b + 1, b + 1, a + 3, b + 3 });
            }
            peak = new Mesh { name = "Siper" };
            peak.SetVertices(v);
            peak.SetTriangles(t, 0);
            peak.RecalculateNormals();
            peak.RecalculateBounds();
            return peak;
        }

        static Material nothing;
        readonly List<(Renderer r, Material[] had)> hats = new();
        Transform helmet;

        void Bare(Folk f, bool on)
        {
            foreach (var (r, had) in hats) if (r) r.sharedMaterials = had;
            hats.Clear();
            if (!on || !(Resources.Load<Shader>("Shaders/MasaYazisi") is { } clear)) return;
            if (!nothing) { nothing = new Material(clear) { name = "Görünmez", mainTexture = Texture2D.whiteTexture }; nothing.SetColor("_Color", Color.clear); }
            foreach (var r in f.Frame.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = r.sharedMaterials;
                if (!System.Array.Exists(mats, m => m && m.name.Contains("_Hat"))) continue;
                hats.Add((r, r.sharedMaterials));
                for (int i = 0; i < mats.Length; i++) if (mats[i] && mats[i].name.Contains("_Hat")) mats[i] = nothing;
                r.sharedMaterials = mats;
            }
        }

        internal void Wear(Folk f, bool on, int shell, int stripe)
        {
            if (helmet) Object.Destroy(helmet.gameObject);
            helmet = null;
            Bare(f, on);
            if (!on) return;
            var bone = f.Bone("Head");
            if (!bone) return;
            // Ölçüler başın kemiğinden: kulaklar .165 yanda, tepe .37 yukarıda, gözler .17 yukarıda ve önde.
            float size = (f.HeadTop - bone.position).y / FaceRig.Top;
            helmet = Root(f.Frame, "Kask");
            helmet.position = bone.position;
            helmet.localRotation = Quaternion.identity;
            helmet.localScale = Vector3.one * size;
            Put(helmet, "Kabuk", Shell(1, false), Finish(shell, .86f, .08f));
            Put(helmet, "İçlik", Shell(.94f, true), Finish(0x1a1a1c, .1f));
            var edge = new List<Vector3>();
            for (int i = 0; i < 64; i++) { float turn = i * 360f / 64; edge.Add(On(turn, Rim(turn), .985f)); }
            Put(helmet, "Fitil", Tube(edge, .0095f, 6, true), Finish(0x141416, .35f));
            // Tepeden enseye inen şerit ve alındaki siper.
            var band = new List<Vector3>();
            for (int i = 0; i <= 24; i++) { float up = Mathf.Lerp(Open + 3, 180 - Low - 3, i / 24f); band.Add(new Vector3(0, Mid.y + Half.y * 1.012f * Mathf.Sin(up * Mathf.Deg2Rad), Mid.z + Half.z * 1.012f * Mathf.Cos(up * Mathf.Deg2Rad))); }
            Put(helmet, "Şerit", Band(band, .040f), Finish(stripe, .8f));
            Put(helmet, "Siper", Peak(), Finish(0x141416, .7f));
            foreach (int s in new[] { -1, 1 })
            {
                var stud = Disc(helmet, On(s * 74, 4, 1.004f), .034f, .012f, 0xb8bcc0);
                stud.localRotation = Quaternion.LookRotation(Vector3.up, On(s * 74, 4, 1) - Mid);
                Put(helmet, "Kayış", Tube(Smooth(5, On(s * 82, Low + 6, .95f), new Vector3(s * .125f, -.035f, .075f), new Vector3(0, -.072f, .105f)), .0065f, 6), Finish(0x1a1a1c, .2f));
            }
            foreach (var c in helmet.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            StreetBuilder.SetLayer(helmet, StreetBuilder.Outside);
            helmet.SetParent(bone, true);
        }
    }
}
