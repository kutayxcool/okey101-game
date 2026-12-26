using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kumarhanenin kendi eşyası: slot makinesi, talih çarkı, bakara, fıskiye, heykel, halat, ışıklı kemer, neon, araba, loca.
    internal static partial class DecorKit
    {
        internal static readonly (string title, string line, int accent, int[] gems)[] SlotLooks =
        {
            ("Yakamoz 777", "DENİZDEN GELEN ŞANS", 0x2aa8e0, new[] { 1, 9, 2, 3 }),
            ("Altın Fener", "IŞIĞI TAKİP ET", 0xe8a01c, new[] { 13, 11, 14, 15 }),
            ("Mercan Kızı", "ÜÇ İNCİ, BİR HAZİNE", 0xe04a7a, new[] { 4, 15, 11, 6 }),
            ("Kraken", "SEKİZ KOL, SEKİZ ÇARPAN", 0x9a4be0, new[] { 7, 5, 8, 12 }),
        };

        static void BuildHouse(Transform g, DecorBody d, DecorItem item, int a, int b, System.Random r)
        {
            Dye New(string name, int c, float smooth = -1, float metal = 0, float glow = 0) => new(name, Mathf.Max(0, c), -1, smooth, metal, glow);
            switch (item.id)
            {
                case 45: d.A = New("düz", a, .88f); d.B = New("düz", b, .62f, .4f); SlotCabinet(g, d, item.style); break;
                case 46: d.A = New("düz", a, .85f); d.B = New("düz", b, .62f, .4f); Fortune(g, d); break;
                case 47: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Baccarat(g, d); break;
                case 48: d.A = New("mermer", a, .7f); d.B = New("düz", b, .62f, .4f); CrystalFountain(g, d); break;
                case 49: d.A = New("düz", a, .72f, .55f); d.B = New("düz", b, .9f); Statue(g, d); break;
                case 50: d.A = New("kadife", a); d.B = New("düz", b, .72f, .5f); RopeLine(g, d); break;
                case 51: d.A = New("düz", a, .7f, .45f); BulbArch(g, d, b); break;
                case 52: d.A = New("düz", a, glow: 2.0f); d.B = New("düz", b, glow: 2.0f); NeonCards(g, d); break;
                case 53: d.B = New("düz", b, .62f, .4f); RaffleCar(g, d, a); break;
                case DecorShop.Showcase: d.A = New("ahşap", a); d.B = New("düz", b, .7f, .5f); CraftGear.Showcase(g, d.A.M, d.B.M, d.Cells); break;
                case DecorShop.Pool: HomePool(g, d); break;
                case DecorShop.Dartboard: HomeDart(g, d); break;
                case DecorShop.HomePoker: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Poker); break;
                case DecorShop.HomeBlackjack: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Blackjack); break;
                case DecorShop.HomeRoulette: d.A = New("çuha", a); d.B = New("ahşap", b, .55f); Gamble(g, d, RoomRules.Roulette); break;
                case 54: d.A = New("kadife", a); d.B = New("düz", b, .62f, .4f); Booth(g, d); break;
            }
        }

        // ---------- Arka odanın masaları ----------

        static void HomePool(Transform g, DecorBody d)
        {
            var table = SportKit.Table(g, PoolSpec.Eight, default, 0, SportHall.ClothOf(0), SportHall.WoodOf(0));
            SportKit.Racked(table, PoolSpec.Eight);
            d.Top = .82f;
            // Istaka masanın üstünde, iki banda yatık bekler.
            var cue = SportKit.Cue(g);
            cue.localPosition = P(.95f, .868f, .30f);
            cue.localRotation = Quaternion.Euler(0, -97, 0) * cue.localRotation;
            StreetKit.Blocker(g, P(0, .45f, 0), P(2.56f, .9f, 1.44f));
        }

        // Duvar istemeyen dart köşesi: ayaklı pano, lamba, paspas ve atış çizgisi. Pano oynanırken de yerinde kalır.
        static void HomeDart(Transform g, DecorBody d)
        {
            float back = BackRoom.ThrowLine + SportKit.Oche;
            var wood = Finish(0x5b3822, .4f);
            Soft(g, P(0, 1.33f, back + .075f), P(1.24f, 2.6f, .07f), .012f, wood);
            foreach (int k in new[] { -1, 1 })
            {
                Soft(g, P(k * .60f, 1.33f, back + .04f), P(.07f, 2.64f, .15f), .012f, Finish(0x3a2215, .5f));
                Soft(g, P(k * .60f, .05f, back - .06f), P(.08f, .10f, .5f), .014f, Finish(0x3a2215, .5f));
            }
            StreetKit.Blocker(g, P(0, 1.3f, back + .05f), P(1.28f, 2.6f, .14f));
            var live = BackRoom.Station(g);
            var (board, _, _) = SportHall.Furnish(live, RoomRules.Dart, 0, false);
            for (int k = 0; k < 3; k++)
            {
                var (x, y) = DartBoard.Middle(new[] { 20, 5, 19 }[k], k == 2 ? 3 : 1);
                var dart = SportKit.Dart(board, 0xb8322a);
                dart.localPosition = P((float)x, (float)y, 0);
            }
            Weld(live, 0);
            d.Moving.Add(live);
        }

        static void Dress(Transform g, Material from, Material to)
        {
            foreach (var m in g.GetComponentsInChildren<MeshRenderer>(true)) if (m.sharedMaterial == from) m.sharedMaterial = to;
        }

        // ---------- Slot makinesi ----------

        static void SlotCabinet(Transform g, DecorBody d, int style)
        {
            var (title, line, accent, gems) = SlotLooks[Mathf.Clamp(style, 0, SlotLooks.Length - 1)];
            var m = Group(g, "Makine", P(0, 0, -.38f), 180);
            ScreenMachine.Cabinet(m, title, line, accent, gems, "FENER BURNU");
            Dress(m, Finish(0x0d0f14, .9f), d.A.M);
            Dress(m, Gold, d.B.M);
            // Ekrandaki üç makara oynanırken döner (PalaceLife); durunca üç simge kalır.
            var face = m.Find("Ekran yuvası");
            int n = 0;
            var reels = new List<Transform>();
            foreach (Transform t in face) if (t.name == "Simge") reels.Add(t);
            foreach (var t in reels) { t.name = "Makara " + n++; t.SetParent(g, true); d.Moving.Add(t); }
            var lamp = Root(g, "Tepe lambası", P(0, 2.14f, -.36f));
            Ball(lamp, default, P(.10f, .13f, .10f), accent, true);
            Disc(lamp, P(0, -.06f, 0), .12f, .03f, 0xc9ced2);
            d.Moving.Add(lamp);
            // Tabure.
            var at = P(0, 0, .52f);
            var chrome = Finish(0xc9ced2, .9f, .5f);
            Disc(g, at + P(0, .02f, 0), .42f, .035f, 0x16181c);
            Put(g, "Tabure ayağı", Tube(new[] { at + P(0, .03f, 0), at + P(0, .56f, 0) }, .03f, 10), chrome);
            Put(g, "Ayaklık", Tube(Arc(at + P(0, .24f, 0), .17f, 0, 345, 23), .012f, 6, true), chrome);
            Put(g, "Oturak", stoolPad = stoolPad ? stoolPad : Turned(new Vector2(0, 80), new Vector2(170, 76), new Vector2(200, 46), new Vector2(190, 8), new Vector2(160, 0), new Vector2(0, 0)), d.A.M, at + P(0, .555f, 0));
            var seat = Group(g, "Yer 0", at, 180);
            d.Chairs.Add(seat);
            d.Moving.Add(seat);
            d.Top = .87f;
            StreetKit.Blocker(g, P(0, 1, -.38f), P(.80f, 2, .72f));
            StreetKit.Blocker(g, at + P(0, .3f, 0), P(.36f, .6f, .36f));
        }
        static Mesh stoolPad;

        // ---------- Talih çarkı ----------

        internal static readonly int[] FortunePays = { 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 5, 1, 2, 20, 1, 2, 1, 5, 1, 2, 1, 10, 40 };
        static void Fortune(Transform g, DecorBody d)
        {
            const float Axis = 1.92f, R = 1.12f, Z = .86f;
            var skin = d.A.M;
            var trim = d.B.M;
            // Ayak: iki yana açılan yaldızlı kemer.
            Soft(g, P(0, .07f, Z + .12f), P(1.9f, .14f, .62f), .03f, skin);
            Soft(g, P(0, .155f, Z + .12f), P(1.7f, .04f, .52f), .015f, trim);
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Kemer", Tube(Smooth(8, P(s * .72f, .15f, Z + .14f), P(s * .62f, .72f, Z + .14f), P(s * .34f, 1.18f, Z + .14f), P(0, Axis, Z + .14f)), .062f, 8), trim);
                Put(g, "Kemer içi", Tube(Smooth(8, P(s * .44f, .15f, Z + .14f), P(s * .36f, .62f, Z + .14f), P(0, 1.02f, Z + .14f)), .040f, 8), trim);
            }
            Vector3 Rim(float deg, float r, float z) => P(Mathf.Sin(deg * Mathf.Deg2Rad) * r, Mathf.Cos(deg * Mathf.Deg2Rad) * r, z);
            var rotor = Root(g, "Çark", P(0, Axis, Z));
            var tones = new Dictionary<int, int> { [1] = 0x1d4c9c, [2] = 0x12806a, [5] = 0xa8203a, [10] = 0x7a2aa8, [20] = 0xd88a1c, [40] = 0xe8c040 };
            float step = 360f / FortunePays.Length;
            for (int i = 0; i < FortunePays.Length; i++)
            {
                var v = new List<Vector3> { P(0, 0, -.045f) };
                var t = new List<int>();
                for (int k = 0; k <= 4; k++) { v.Add(Rim(i * step + k * step / 4, R, -.045f)); if (k > 0) t.AddRange(new[] { 0, k, k + 1 }); }
                var mesh = new Mesh { name = "Dilim" };
                mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                Put(rotor, "Dilim", mesh, Finish(tones[FortunePays[i]], .72f));
                Put(rotor, "Dilim teli", Tube(new[] { Rim(i * step, .22f, -.05f), Rim(i * step, R, -.05f) }, .009f, 5), trim);
                Ball(rotor, Rim(i * step, R + .035f, -.05f), P(.045f, .045f, .09f), 0xf0ebe0);
            }
            Put(rotor, "Arka", Turned(new Vector2(0, 0), new Vector2(R * 1000 + 60, 0), new Vector2(R * 1000 + 60, 80), new Vector2(0, 80)), skin, P(0, 0, -.038f)).localEulerAngles = P(90, 0, 0);
            Put(rotor, "Dış halka", Tube(Arc2(R + .035f, 48), .045f, 8, true), trim);
            Put(rotor, "Göbek", Turned(new Vector2(0, 90), new Vector2(60, 84), new Vector2(120, 50), new Vector2(210, 30), new Vector2(230, 0), new Vector2(0, 0)), trim, P(0, 0, -.05f)).localEulerAngles = P(-90, 0, 0);
            Weld(rotor, 0);
            for (int i = 0; i < FortunePays.Length; i++)
            {
                float mid = (i + .5f) * step;
                StreetKit.Sign(rotor, FortunePays[i].ToString(), Rim(mid, R * .82f, -.052f), FortunePays[i] > 9 ? .13f : .16f, new Color(1, .96f, .86f)).transform.localEulerAngles = P(0, 0, -mid);
            }
            d.Moving.Add(rotor);
            // Tepede dil ve ampuller.
            Soft(g, P(0, Axis + R + .14f, Z - .07f), P(.07f, .22f, .03f), .012f, Finish(0xd01828, .7f));
            var bulbs = new List<Vector3>();
            for (int i = 0; i < 36; i++) bulbs.Add(P(0, Axis, Z + .09f) + Rim(i * 10, R + .13f, 0));
            d.Moving.Add(Twinkle.Add(g, bulbs, .055f, 0xfff0b8, 0x8a5a20).transform);
            Put(g, "Sabit halka", Tube(Arc2(R + .13f, 48).ConvertAll(q => q + P(0, Axis, Z + .12f)), .035f, 8, true), trim);

            // Bahis tezgâhı: yarım ay, üstünde sayı kutuları.
            var o = new List<Vector2>();
            for (int i = 0; i <= 20; i++) { float q = (-62 + i * 6.2f) * Mathf.Deg2Rad; o.Add(new(Mathf.Sin(q) * 1.50f, .86f - Mathf.Cos(q) * 1.36f)); }
            for (int i = 20; i >= 0; i--) { float q = (-62 + i * 6.2f) * Mathf.Deg2Rad; o.Add(new(Mathf.Sin(q) * 1.02f, .86f - Mathf.Cos(q) * .88f)); }
            Put(g, "Tezgâh", Prism(o, .80f), skin);
            Put(g, "Tezgâh üstü", Prism(o.ConvertAll(q => new Vector2(q.x, q.y)), .02f), Finish(0x14463a, .08f), P(0, .80f, 0));
            var edge = new List<Vector3>();
            for (int i = 0; i <= 20; i++) edge.Add(P(o[i].x, .815f, o[i].y));
            Put(g, "Tezgâh kenarı", Tube(edge, .030f, 8), trim);
            int[] pays = { 1, 2, 5, 10, 20, 40 };
            for (int i = 0; i < 6; i++)
            {
                float yaw = -47 + i * 18.8f, q = yaw * Mathf.Deg2Rad;
                var tile = Group(g, "Kutu", P(Mathf.Sin(q) * 1.24f, .823f, .86f - Mathf.Cos(q) * 1.10f), yaw);
                Soft(tile, default, P(.27f, .008f, .30f), .003f, Finish(tones[pays[i]], .4f));
                StreetKit.Sign(tile, pays[i].ToString(), P(0, .006f, 0), .13f, new Color(1, .95f, .84f)).transform.localEulerAngles = P(90, 0, 0);
            }
            var seats = Fan(1.0f, -46, -16, 16, 46);
            for (int i = 0; i < 4; i++) { float q = seats[i].Item2 * Mathf.Deg2Rad; HighStool(g, d, i, P(Mathf.Sin(q) * 1.80f, 0, .86f - Mathf.Cos(q) * 1.72f), seats[i].Item2); }
            var spot = Root(g, "Krupiye yeri", P(.62f, 0, .42f));
            spot.localRotation = Quaternion.Euler(0, 180, 0);
            d.Moving.Add(spot);
            d.Top = .83f;
            StreetKit.Blocker(g, P(0, .5f, -.18f), P(2.2f, 1, .60f));
            StreetKit.Blocker(g, P(0, 1.2f, Z + .08f), P(2.3f, 2.4f, .5f));
        }

        static List<Vector3> Arc2(float r, int n)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; o.Add(P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); }
            return o;
        }

        static void HighStool(Transform g, DecorBody d, int i, Vector3 at, float yaw)
        {
            SalonChair(g, at, yaw, .60f, 0x24407a, 0x1d1210);
            var seat = Group(g, "Yer " + i, at, yaw);
            d.Chairs.Add(seat);
            d.Moving.Add(seat);
        }

        // ---------- Bakara ----------

        static void Baccarat(Transform g, DecorBody d)
        {
            const float A = 1.38f, D = .66f, Y = .80f;
            // Böbrek biçimi: krupiyenin yerinde içeri giren oval.
            Vector2 Rim(float t, float k) // t derece, 0 krupiye tarafı
            {
                float q = t * Mathf.Deg2Rad, x = Mathf.Sin(q) * A, z = Mathf.Cos(q) * D, dent = .24f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(t, 0) / 24, 2));
                return new Vector2(x, z - dent + .06f) * k;
            }
            List<Vector2> Ring(float k) { var o = new List<Vector2>(); for (int i = 0; i < 72; i++) o.Add(Rim(-i * 5, k)); return o; }
            Put(g, "Çuha", Prism(Ring(.93f), .03f, .5f), d.A.M, P(0, Y - .025f, 0));
            var pad = Finish(0x1c100c, .5f);
            Put(g, "Yastık", Tube(Ring(.97f).ConvertAll(q => P(q.x, Y + .012f, q.y)), .062f, 10, true), pad);
            Put(g, "Bilezik", Tube(Ring(.905f).ConvertAll(q => P(q.x, Y + .012f, q.y)), .009f, 6, true), Gold);
            Put(g, "Etek", Prism(Ring(.94f), .16f), d.B.M, P(0, Y - .20f, 0));
            foreach (int s in new[] { -1, 1 })
            {
                Put(g, "Ayak", Turned(new Vector2(0, 620), new Vector2(210, 620), new Vector2(190, 560), new Vector2(110, 500), new Vector2(150, 380), new Vector2(95, 220), new Vector2(230, 70), new Vector2(260, 0), new Vector2(0, 0)), d.B.M, P(s * .72f, 0, 0));
                Put(g, "Ayak halkası", Tube(Arc(P(s * .72f, .055f, 0), .245f, 0, 345, 23), .014f, 6, true), Gold);
            }
            // Baskı: banka, oyuncu ve berabere yayları; yedi koltuk numarası.
            var line = new Color(.96f, .85f, .52f);
            foreach (float k in new[] { .50f, .64f, .78f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 40; i++) { var q = Rim(82 + i * 4.9f, k); path.Add(P(q.x, Y + .0065f, q.y)); }
                Put(g, "Çizgi", Tube(path, .0032f, 4), Finish(0xe8c668, .4f));
            }
            foreach (var (text, k, size, c) in new[] { ("O Y U N C U", .71f, .070f, new Color(.55f, .78f, 1)), ("B A N K A", .57f, .070f, new Color(1, .55f, .50f)), ("BERABERE 8 : 1", .42f, .048f, line) })
            {
                var q = Rim(180, k);
                StreetKit.Sign(g, text, P(0, Y + .007f, q.y), size, c).transform.localEulerAngles = P(90, 0, 0);
            }
            for (int i = 0; i < 7; i++)
            {
                var q = Rim(180 + (i - 3) * 25, .855f);
                Disc(g, P(q.x, Y + .0065f, q.y), .10f, .002f, 0xe8c668);
                Disc(g, P(q.x, Y + .0075f, q.y), .088f, .002f, 0x16305a);
                StreetKit.Sign(g, (i + 1).ToString(), P(q.x, Y + .0095f, q.y), .055f, line).transform.localEulerAngles = P(90, 0, 0);
            }
            // Kart kutusu, açık iki el, fiş tablası.
            Soft(g, P(.52f, Y + .06f, .20f), P(.15f, .12f, .26f), .02f, Finish(0x14161c, .8f)).localEulerAngles = P(0, 26, 0);
            Soft(g, P(-.52f, Y + .02f, .20f), P(.16f, .035f, .22f), .012f, Finish(0x14161c, .8f)).localEulerAngles = P(0, -20, 0);
            foreach (var (x, n) in new[] { (-.17f, 2), (.17f, 3) })
                for (int i = 0; i < n; i++)
                {
                    Soft(g, P(x + (i - (n - 1) / 2f) * .076f, Y + .009f, .04f), P(.066f, .002f, .094f), .001f, Finish(0xf6f2e8, .4f));
                    Ball(g, P(x + (i - (n - 1) / 2f) * .076f, Y + .0105f, .04f), P(.022f, .001f, .028f), (i + n) % 2 == 0 ? 0xb01c28 : 0x16161a);
                }
            Stock(g, P(0, Y + .005f, .26f));
            for (int i = 0; i < 4; i++)
            {
                float t = 180 + new[] { -58f, -20f, 20f, 58f }[i];
                var q = Rim(t, 1);
                float yaw = -Mathf.DeltaAngle(180, t) * .62f;
                Stool(g, d, i, P(q.x, 0, q.y) + Quaternion.Euler(0, yaw, 0) * P(0, 0, -.42f), yaw);
            }
            var spot = Root(g, "Krupiye yeri", P(0, 0, .84f));
            spot.localRotation = Quaternion.Euler(0, 180, 0);
            d.Moving.Add(spot);
            d.Top = Y + .01f;
            StreetKit.Blocker(g, P(0, .5f, .04f), P(2.5f, 1, 1.15f));
        }

        // ---------- Süsler ----------

        static void CrystalFountain(Transform g, DecorBody d)
        {
            var marble = d.A.M;
            var trim = d.B.M;
            Put(g, "Havuz", Turned(new Vector2(960, 90), new Vector2(960, 330), new Vector2(1000, 390), new Vector2(1120, 390), new Vector2(1150, 340), new Vector2(1090, 290), new Vector2(1090, 80), new Vector2(1180, 50), new Vector2(1180, 0), new Vector2(960, 0)), marble);
            Put(g, "Havuz içi", Turned(new Vector2(0, 60), new Vector2(970, 60)), Finish(0x14407a, .6f));
            Put(g, "Su", Turned(new Vector2(0, 290), new Vector2(965, 290)), Finish(0x2a78b8, .98f, .1f));
            Put(g, "Havuz halkası", Tube(Arc(P(0, .39f, 0), 1.06f, 0, 352, 44), .022f, 7, true), trim);
            Put(g, "Orta ayak", Turned(new Vector2(0, 1500), new Vector2(60, 1490), new Vector2(50, 1240), new Vector2(120, 1120), new Vector2(70, 1000), new Vector2(90, 720), new Vector2(190, 560), new Vector2(110, 420), new Vector2(230, 280), new Vector2(0, 280)), marble);
            var clear = Finish(0xdfeeff, .98f, .1f);
            foreach (var (y, r) in new[] { (.98f, .58f), (1.42f, .34f) })
            {
                Put(g, "Tas", Turned(new Vector2(0, 30), new Vector2(r * 820, 60), new Vector2(r * 1000, 110), new Vector2(r * 1040, 95), new Vector2(r * 780, 0), new Vector2(120, -60), new Vector2(0, -60)), marble, P(0, y, 0));
                Put(g, "Tas halkası", Tube(Arc(P(0, y + .108f, 0), r * 1.02f, 0, 350, 35), .012f, 6, true), trim);
                int n = Mathf.RoundToInt(r * 42);
                for (int i = 0; i < n; i++) { var q = Quaternion.Euler(0, i * 360f / n, 0) * P(0, 0, r * 1.02f); for (int k = 0; k < 3; k++) Ball(g, q + P(0, y + .05f - k * .062f, 0), P(.034f, .055f, .034f), 0).GetComponent<Renderer>().sharedMaterial = clear; }
            }
            Ball(g, P(0, 1.68f, 0), Vector3.one * .26f, 0xe8f4ff, true);
            var jets = Root(g, "Su kolları");
            var drop = Shapes.Paint(0xcfeaff, true);
            for (int i = 0; i < 10; i++)
            {
                var q = Quaternion.Euler(0, i * 36, 0);
                var path = new List<Vector3>();
                for (int k = 0; k <= 8; k++) { float u = k / 8f; path.Add(q * P(0, 0, .90f - .52f * u) + P(0, .29f + 2.4f * u * (1 - u) + .78f * u, 0)); }
                Put(jets, "Su", Tube(path, .009f, 5), drop);
                Put(jets, "Perde", Tube(Smooth(5, q * P(0, 1.08f, .59f), q * P(0, .80f, .68f), q * P(0, .30f, .70f)), .011f, 5), drop);
            }
            Weld(jets, 0);
            d.Moving.Add(jets);
            StreetKit.Blocker(g, P(0, .5f, 0), P(1.7f, 1, 1.7f));
            var turn = Root(g, "Engel", P(0, .5f, 0));
            turn.localRotation = Quaternion.Euler(0, 45, 0);
            turn.gameObject.AddComponent<BoxCollider>().size = P(1.7f, 1, 1.7f);
            d.Lamp = Lamp(g, P(0, 1.9f, 0), 2.6f, new Color(.70f, .85f, 1), 4.6f);
        }

        // Altın denizatı: siyah kaidede, yelesi ve kıvrık kuyruğuyla.
        static void Statue(Transform g, DecorBody d)
        {
            var gold = d.A.M;
            Soft(g, P(0, .05f, 0), P(.92f, .10f, .92f), .02f, d.B.M);
            Soft(g, P(0, .42f, 0), P(.70f, .66f, .70f), .03f, d.B.M);
            Soft(g, P(0, .79f, 0), P(.82f, .08f, .82f), .02f, d.B.M);
            foreach (float y in new[] { .11f, .745f }) foreach (int s in new[] { -1, 1 }) { Soft(g, P(0, y, s * .365f), P(.76f, .025f, .03f), .008f, gold); Soft(g, P(s * .365f, y, 0), P(.03f, .025f, .76f), .008f, gold); }
            var h = Group(g, "Denizatı", P(0, .83f, -.02f));
            Put(h, "Gövde", Meydan.Taper(Smooth(10, P(0, .30f, -.10f), P(0, .26f, .10f), P(0, .48f, .24f), P(0, .80f, .14f), P(0, 1.10f, -.02f), P(0, 1.36f, .06f)), .10f, .15f, 12), gold);
            Ball(h, P(0, .62f, .20f), P(.34f, .52f, .36f), 0).GetComponent<Renderer>().sharedMaterial = gold;
            Ball(h, P(0, 1.36f, .05f), P(.28f, .30f, .32f), 0).GetComponent<Renderer>().sharedMaterial = gold;
            Put(h, "Burun", Meydan.Taper(Smooth(5, P(0, 1.38f, .12f), P(0, 1.31f, .27f), P(0, 1.25f, .42f)), .095f, .055f, 10), gold);
            Ball(h, P(0, 1.245f, .43f), P(.13f, .10f, .07f), 0).GetComponent<Renderer>().sharedMaterial = gold;
            foreach (int s in new[] { -1, 1 }) { Ball(h, P(s * .115f, 1.40f, .13f), Vector3.one * .055f, 0x0a1430); Put(h, "Kulak", Meydan.Taper(new[] { P(s * .07f, 1.48f, .0f), P(s * .12f, 1.62f, -.05f) }, .04f, .006f, 6), gold); }
            var tail = new List<Vector3>();
            for (int i = 0; i <= 30; i++) { float t = i / 30f, a = -90 - t * 560, r = Mathf.Lerp(.23f, .05f, t); tail.Add(P(0, .235f + Mathf.Sin(a * Mathf.Deg2Rad) * r + .11f * (1 - t), -.06f - Mathf.Cos(a * Mathf.Deg2Rad) * r - .10f * t)); }
            Put(h, "Kuyruk", Meydan.Taper(tail, .115f, .022f, 10), gold);
            // Sırt boyunca yele ve karın halkaları.
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f;
                var at = Vector3.Lerp(P(0, .46f, .02f), P(0, 1.52f, -.12f), t) + P(0, 0, -.06f * Mathf.Sin(t * Mathf.PI));
                Soft(h, at, P(.030f, .16f, .20f), .012f, gold).localEulerAngles = P(-34 + t * 30, 0, 0);
            }
            for (int i = 0; i < 6; i++) Put(h, "Karın halkası", Tube(Arc(P(0, .40f + i * .085f, .20f - i * .006f), .155f - Mathf.Abs(i - 2) * .012f, 0, 345, 23), .010f, 5, true), gold);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Soft(h, P(s * (.17f + i * .035f), .76f + i * .03f, .06f - i * .05f), P(.05f, .22f - i * .03f, .018f), .008f, gold).localEulerAngles = P(-10, s * 30, -s * (34 + i * 9));
            Stop(g, .92f, 2.2f, .92f);
        }

        static void RopeLine(Transform g, DecorBody d)
        {
            var posts = new List<Vector3> { P(-.74f, 0, 0), P(.74f, 0, 0) };
            RiskRich.Ropes(g, posts, 0x010204);
            Dress(g, Finish(0x010204, .3f), d.A.M);
            Dress(g, Gold, d.B.M);
        }

        static void BulbArch(Transform g, DecorBody d, int bulb)
        {
            const float W = 1.28f, H = 1.62f;
            Vector3 At(float t, float r) // 0..1 soldan sağa
            {
                float straight = H, arc = Mathf.PI * W, all = straight * 2 + arc, s = t * all;
                if (s < straight) return P(-r, s, 0);
                if (s > all - straight) return P(r, all - s, 0);
                float a = Mathf.PI - (s - straight) / arc * Mathf.PI;
                return P(Mathf.Cos(a) * r, H + Mathf.Sin(a) * r, 0);
            }
            foreach (float z in new[] { -.13f, .13f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 60; i++) path.Add(At(i / 60f, W) + P(0, 0, z));
                Put(g, "Kemer", Tube(path, .045f, 8), d.A.M);
            }
            for (int i = 0; i < 30; i++)
            {
                var a = At((i + .5f) / 30f, W);
                var next = At((i + .6f) / 30f, W);
                var plate = Soft(g, a, P(.03f, .16f, .24f), .01f, Finish(0x14161c, .7f));
                plate.localRotation = Quaternion.LookRotation(Vector3.forward, next - a);
            }
            foreach (int s in new[] { -1, 1 }) { Soft(g, P(s * W, .06f, 0), P(.34f, .12f, .46f), .03f, d.A.M); StreetKit.Blocker(g, P(s * W, 1, 0), P(.26f, 2, .40f)); }
            var bulbs = new List<Vector3>();
            foreach (float z in new[] { -.16f, .16f }) for (int i = 0; i < 44; i++) bulbs.Add(At((i + .5f) / 44f, W) + P(0, 0, z));
            d.Moving.Add(Twinkle.Add(g, bulbs, .07f, bulb > 0 ? bulb : 0xffd890, 0x6a4a28).transform);
            for (int i = 0; i < 5; i++) Palace.Star(g, At(.5f + (i - 2) * .07f, W + .20f - Mathf.Abs(i - 2) * .02f), .13f - Mathf.Abs(i - 2) * .02f);
            d.Lamp = Lamp(g, P(0, 2.2f, 0), 2.0f, new Color(1, .84f, .58f), 4.4f);
        }

        static void NeonCards(Transform g, DecorBody d)
        {
            Soft(g, P(0, 0, .012f), P(1.46f, .96f, .022f), .01f, Finish(0x0e1018, .6f));
            var glow = new[] { d.A.M, d.B.M };
            for (int c = 0; c < 4; c++)
            {
                float yaw = 27 - c * 18;
                var k = Root(g, "Neon kart", P(-.36f + c * .24f, -.05f + (c is 1 or 2 ? .05f : 0), .040f + c * .004f));
                k.localRotation = Quaternion.Euler(0, 0, yaw);
                var o = new List<Vector3>();
                const float W = .17f, H = .25f, R = .035f;
                for (int q = 0; q < 4; q++) for (int i = 0; i <= 4; i++) { float t = (q * 90 + i * 22.5f) * Mathf.Deg2Rad; o.Add(P((q is 0 or 3 ? 1 : -1) * (W - R) + Mathf.Cos(t) * R, (q < 2 ? 1 : -1) * (H - R) + Mathf.Sin(t) * R, 0)); }
                Put(k, "Kart", Tube(o, .0085f, 6, true), glow[c % 2]);
                var s = new List<Vector3>();
                const float Z = .001f;
                switch (c)
                {
                    case 0: for (int i = 0; i < 40; i++) { float t = i * Mathf.PI / 20; s.Add(P(.0062f * 16 * Mathf.Pow(Mathf.Sin(t), 3), .0062f * (13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)), Z)); } break;
                    case 1: s.AddRange(new[] { P(0, .12f, Z), P(-.085f, 0, Z), P(0, -.12f, Z), P(.085f, 0, Z) }); break;
                    case 2: for (int i = 0; i < 40; i++) { float t = i * Mathf.PI / 20; s.Add(P(.0062f * 16 * Mathf.Pow(Mathf.Sin(t), 3), -.0062f * (13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) + .02f, Z)); } break;
                    default: foreach (var m in new[] { P(0, .055f, Z), P(-.058f, -.03f, Z), P(.058f, -.03f, Z) }) { var ring = new List<Vector3>(); for (int i = 0; i < 16; i++) { float t = i * Mathf.PI / 8; ring.Add(m + P(Mathf.Cos(t), Mathf.Sin(t), 0) * .046f); } Put(k, "Yonca", Tube(ring, .0075f, 5, true), glow[c % 2]); } break;
                }
                if (s.Count > 0) Put(k, "Simge", Tube(s, .0075f, 5, true), glow[c % 2]);
                if (c >= 2) Put(k, "Sap", Tube(new[] { P(0, -.06f, Z), P(0, -.14f, Z) }, .0075f, 5), glow[c % 2]);
            }
            d.Lamp = Lamp(g, P(0, 0, .5f), 1.5f, new Color(1, .5f, .7f), 3.2f);
        }

        static void RaffleCar(Transform g, DecorBody d, int paint)
        {
            Put(g, "Kaide", Turned(new Vector2(0, 240), new Vector2(2280, 240), new Vector2(2330, 210), new Vector2(2360, 60), new Vector2(2420, 40), new Vector2(2420, 0), new Vector2(0, 0)), Finish(0x101a3c, .92f));
            Put(g, "Kaide halkası", Tube(Arc(P(0, .235f, 0), 2.31f, 0, 355, 71), .03f, 8, true), d.B.M);
            var bulbs = new List<Vector3>();
            for (int i = 0; i < 48; i++) bulbs.Add(P(0, .13f, 0) + Quaternion.Euler(0, i * 7.5f, 0) * P(0, 0, 2.37f));
            d.Moving.Add(Twinkle.Add(g, bulbs, .06f, 0xffe6b0, 0x6a5030).transform);
            var turn = Root(g, "Döner tabla", P(0, .24f, 0));
            Put(turn, "Tabla", Turned(new Vector2(0, 30), new Vector2(2220, 30), new Vector2(2240, 20), new Vector2(2240, 0)), Finish(0xc9ced2, .92f, .45f));
            for (int i = 0; i < 24; i++) Block(turn, Quaternion.Euler(0, i * 15, 0) * P(0, .032f, 1.6f), P(.02f, .004f, 1.1f), d.B.M, 0).localEulerAngles = P(0, i * 15, 0);
            Automobile(turn, P(0, .03f, 0), 0, Mathf.Max(0, paint), CarStyle.Sport);
            foreach (var b in turn.GetComponentsInChildren<BoxCollider>()) Object.DestroyImmediate(b);
            Weld(turn, 0);
            d.Moving.Add(turn);
            var sign = Group(g, "Ödül levhası", P(0, 0, 2.30f), 0);
            foreach (int s in new[] { -1, 1 }) Put(sign, "Direk", Tube(new[] { P(s * .52f, .20f, 0), P(s * .52f, .86f, 0) }, .018f, 7), d.B.M);
            Soft(sign, P(0, .70f, 0), P(1.3f, .36f, .035f), .012f, Finish(0x101a3c, .8f));
            StreetKit.Sign(sign, "ÇEKİLİŞ ARABASI", P(0, .76f, .021f), .10f, new Color(1, .86f, .60f), 180);
            StreetKit.Sign(sign, "her fiş bir şans", P(0, .62f, .021f), .06f, new Color(.92f, .93f, .96f), 180);
            for (int i = 0; i < 4; i++) { var b = Root(g, "Engel", P(0, .7f, 0)); b.localRotation = Quaternion.Euler(0, i * 45, 0); b.gameObject.AddComponent<BoxCollider>().size = P(4.7f, 1.4f, 1.9f); }
            d.Lamp = Lamp(g, P(0, 3.2f, 0), 4.2f, new Color(1, .93f, .82f), 5.5f);
        }

        // Yüksek arkalıklı, düğmeli loca koltuğu.
        static void Booth(Transform g, DecorBody d)
        {
            var c = d.A.M;
            var trim = d.B.M;
            Soft(g, P(0, .07f, -.02f), P(2.46f, .14f, 1.02f), .02f, Finish(0x14161c, .6f));
            Put(g, "Etek çıtası", Tube(new[] { P(-1.23f, .15f, .50f), P(1.23f, .15f, .50f) }, .016f, 6), trim);
            Soft(g, P(0, .29f, .02f), P(2.44f, .28f, .98f), .05f, c);
            for (int i = 0; i < 3; i++) Soft(g, P(-.72f + i * .72f, .47f, .10f), P(.71f, .16f, .78f), .06f, c);
            for (int i = 0; i < 9; i++)
            {
                float x = -1.06f + i * .265f, h = 1.02f + .22f * Mathf.Cos((i - 4) / 4f * 1.35f);
                Soft(g, P(x, .42f + h / 2, -.38f), P(.27f, h, .20f), .085f, c).localEulerAngles = P(-6, 0, 0);
                for (int k = 0; k < 3; k++) if (i < 8) Ball(g, P(x + .1325f, .78f + k * .22f, -.285f - k * .022f), Vector3.one * .024f, 0).GetComponent<Renderer>().sharedMaterial = trim;
            }
            var crest = new List<Vector3>();
            for (int i = 0; i <= 24; i++) { float x = Mathf.Lerp(-1.2f, 1.2f, i / 24f); crest.Add(P(x, .445f + 1.02f + .22f * Mathf.Cos(x / 1.06f * 1.35f), -.455f)); }
            Put(g, "Tepe çıtası", Tube(crest, .022f, 7), trim);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(s * 1.15f, .60f, .04f), P(.17f, .52f, .92f), .075f, c);
                Put(g, "Kolçak ucu", Turned(new Vector2(0, 40), new Vector2(60, 34), new Vector2(72, 10), new Vector2(72, 0), new Vector2(0, 0)), trim, P(s * 1.15f, .74f, .50f)).localEulerAngles = P(90, 0, 0);
                Soft(g, P(s * .78f, .68f, -.12f), P(.38f, .38f, .13f), .06f, trim == null ? c : Finish(0xe0c9a0, .25f)).localEulerAngles = P(-22, s * -14, s * 8);
            }
            Stop(g, 2.46f, .9f, 1.0f);
        }
    }
}
