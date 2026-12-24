using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Sarayın dışı: cephe kaplaması, kemerli pencereler, saçak, kubbe, tabela ve kayan kapılar. Satın alınmadan önceki
    // kapalı saray da aynı parçalardan kurulur (Fener.Shut).
    internal sealed partial class Palace
    {
        internal const float CanopyWide = 6.4f, CanopyOut = 8.2f, CanopyLow = 4.7f;
        static readonly float[] bays = { 8.4f, 12.0f, 15.6f };
        static readonly float[] upperBays = { -4.4f, 0, 4.4f };

        // ---------- Dış mimari: renkten bağımsız ----------

        /// <summary>Kubbe, saçaklı giriş, parapet, köşe kuleleri. Geceleri yanan parçalar ayrı gruba girer.</summary>
        internal static void Outside(Transform o, Transform lamps, bool vip)
        {
            var stone = Finish(0xe9e2d6, .35f);
            var glow = Shapes.Paint(0xffdca4, true);
            void Slab(float x0, float x1, float y0, float y1, float z0, float z1, Material m) => StreetKit.Piece(o, P(x0, y0, z0), P(x1, y1, z1), m, 3, false, "Taş");

            // Saçak silmeleri ve korkuluklu parapet.
            foreach (var (y0, y1, proud) in new[] { (9.40f, 9.62f, .16f), (9.62f, 9.98f, .30f), (9.98f, 10.12f, .44f), (10.12f, 10.40f, .34f) })
                for (float x = -18.2f; x < 18; x += 5.2f) Slab(x, Mathf.Min(18.2f, x + 5.2f), y0, y1, -.4f, proud, y0 is > 9.9f and < 10 ? RoseGold : stone);
            for (int i = 0; i <= 12; i++)
            {
                float x = -17.7f + i * 2.95f;
                if (Mathf.Abs(x) < 6.6f) continue;
                Slab(x - .22f, x + .22f, 10.4f, 11.45f, -.28f, .16f, stone);
                Ball(o, P(x, 11.62f, -.06f), Vector3.one * .40f, Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
            }
            foreach (int s in new[] { -1, 1 })
            {
                float a = s * 6.6f, b = s * 17.7f;
                Slab(Mathf.Min(a, b), Mathf.Max(a, b), 11.12f, 11.30f, -.20f, .08f, stone);
                for (float x = Mathf.Min(a, b) + .3f; x < Mathf.Max(a, b) - .2f; x += .42f)
                    Put(o, "Baluster", baluster = baluster ? baluster : Turned(new Vector2(0, 730), new Vector2(70, 730), new Vector2(50, 640), new Vector2(105, 330), new Vector2(60, 110), new Vector2(80, 0), new Vector2(0, 0)), stone, P(x, 10.4f, -.06f));
            }

            // Orta çıkma: üç kemerli pencerenin üstünde deniz kabuğu alınlık.
            Slab(-6.5f, 6.5f, 10.4f, 11.35f, -.5f, .34f, stone);
            Slab(-6.7f, 6.7f, 11.35f, 11.55f, -.6f, .46f, RoseGold);
            var fan = Group(o, "Alınlık", P(0, 11.55f, -.05f));
            for (int i = -9; i <= 9; i++)
            {
                float a = i * 9.6f, len = 3.6f - Mathf.Abs(i) * .035f;
                var q = Quaternion.Euler(0, 0, -a);
                var rib = Soft(fan, q * P(0, len / 2 + .35f, 0), P(.56f - Mathf.Abs(i) * .008f, len, .34f), .15f, stone, "Kabuk dilimi");
                rib.localRotation = q;
                Ball(fan, q * P(0, len + .42f, .02f), Vector3.one * .30f, Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
                if (i > -9) { var line = Block(fan, Quaternion.Euler(0, 0, -a + 4.8f) * P(0, 1.95f, .15f), P(.05f, 2.9f, .10f), RoseGold, Rose); line.localRotation = Quaternion.Euler(0, 0, -a + 4.8f); }
            }
            Ball(fan, P(0, .42f, .24f), P(1.25f, 1.25f, .5f), 0xfff2e4);
            foreach (int s in new[] { -1, 1 }) Put(fan, "Kıvrım", Tube(Smooth(8, P(s * .5f, .2f, .3f), P(s * 2.0f, .15f, .3f), P(s * 4.2f, .45f, .3f), P(s * 5.6f, 1.15f, .25f), P(s * 6.0f, .60f, .25f), P(s * 5.5f, .45f, .25f)), .14f, 8), RoseGold);
            var fanLight = Group(lamps, "Alınlık ışığı", P(0, 11.55f, .13f));
            for (int i = -9; i < 9; i++) { float a = i * 9.6f + 4.8f; var q = Quaternion.Euler(0, 0, -a); var l = Soft(fanLight, q * P(0, 2.0f, .06f), P(.035f, 2.8f, .03f), .01f, Shapes.Paint(0xffcf9a, true)); l.localRotation = q; }
            Ball(fanLight, P(0, .42f, .14f), P(1.0f, 1.0f, .5f), 0xfff0da, true);

            Cupola(o, lamps, P(0, 10.2f, Heart.z), 7.3f, 2.9f, 6.6f, 20, stone);
            foreach (int s in new[] { -1, 1 }) Cupola(o, lamps, P(s * 16.4f, 10.3f, -2.0f), 1.55f, 1.7f, 1.75f, 8, stone);
            Pierced(o, Finish(0x3a4150, .3f), 3, 10.42f, 7.0f, true); // dam: kubbenin altı açık

            // Giriş saçağı: dört sütun üstünde, altı ampullü tavan.
            Slab(-CanopyWide, CanopyWide, CanopyLow, CanopyLow + .75f, .02f, CanopyOut, stone);
            foreach (float y in new[] { CanopyLow - .04f, CanopyLow + .70f })
                foreach (var (x0, x1, z0, z1) in new[] { (-CanopyWide - .09f, CanopyWide + .09f, CanopyOut - .03f, CanopyOut + .10f), (-CanopyWide - .10f, -CanopyWide + .03f, .02f, CanopyOut), (CanopyWide - .03f, CanopyWide + .10f, .02f, CanopyOut) })
                    Slab(x0, x1, y, y + .11f, z0, z1, RoseGold);
            var ceiling = Finish(0x1c2a5c, .8f);
            Slab(-CanopyWide + .25f, CanopyWide - .25f, CanopyLow - .03f, CanopyLow + .01f, .3f, CanopyOut - .25f, ceiling);
            for (int i = 0; i < 9; i++) for (int j = 0; j < 6; j++) Disc(lamps, P(-5.2f + i * 1.3f, CanopyLow - .045f, 1.1f + j * 1.24f), .12f, .03f, 0xfff0cc, true);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 1.1f, 7.3f })
            {
                var c = Group(o, "Saçak sütunu", P(s * 5.6f, 0, z));
                Put(c, "Gövde", Turned(new Vector2(0, 4300), new Vector2(230, 4300), new Vector2(262, 2000), new Vector2(262, 620), new Vector2(0, 620)), stone);
                Put(c, "Kaide", plinth = plinth ? plinth : Turned(new Vector2(0, 640), new Vector2(350, 640), new Vector2(385, 600), new Vector2(350, 555), new Vector2(430, 500), new Vector2(430, 90), new Vector2(480, 70), new Vector2(480, 0), new Vector2(0, 0)), Lacquer);
                Put(c, "Başlık", Turned(new Vector2(0, 480), new Vector2(430, 480), new Vector2(430, 400), new Vector2(350, 330), new Vector2(245, 60), new Vector2(290, 30), new Vector2(240, 0), new Vector2(0, 0)), RoseGold, P(0, 4.22f, 0));
                StreetKit.Blocker(c, P(0, 1.6f, 0), P(.86f, 3.2f, .86f));
            }
            // Saçak kenarında dizi ampul: ikişer ikişer koşar.
            var bulbs = new List<Vector3>();
            for (float x = -CanopyWide + .15f; x <= CanopyWide; x += .30f) bulbs.Add(P(x, CanopyLow + .12f, CanopyOut + .07f));
            foreach (int s in new[] { -1, 1 }) for (float z = CanopyOut - .1f; z > .2f; z -= .30f) bulbs.Add(P(s * (CanopyWide + .07f), CanopyLow + .12f, z));
            Twinkle.Add(lamps, bulbs, .11f, 0xfff0c8, 0x8a5a30).Pace = .22f;
            foreach (var (x, z) in new[] { (-3f, 2.4f), (3f, 2.4f), (0f, 6.2f) }) Lamp(lamps, P(x, 3.9f, z), 7, new Color(1, .86f, .64f), 9);

            // VIP kanadın dış duvarı.
            if (vip)
            {
                foreach (var (y0, y1, proud) in new[] { (4.75f, 4.95f, .16f), (4.95f, 5.20f, .30f) }) Slab(DecorPlan.VipLeft - .9f, -18, y0, y1, DecorPlan.VipFront, DecorPlan.VipFront + .6f + proud, y0 < 4.9f ? RoseGold : stone);
                for (int i = 0; i < 4; i++) Ball(o, P(DecorPlan.VipLeft - .3f + i * 3.2f, 5.42f, DecorPlan.VipFront + .5f), Vector3.one * .36f, Rose).GetComponent<Renderer>().sharedMaterial = RoseGold;
            }
            // Cepheyi aşağıdan yıkayan ışık.
            foreach (float x in new[] { -15.6f, -10.2f, 10.2f, 15.6f })
            {
                Block(o, P(x, .09f, 1.05f), P(.42f, .16f, .26f), Finish(0x24262c, .5f), 0x24262c);
                Lamp(lamps, P(x, 1.4f, 2.2f), 9, new Color(1, .80f, .58f), 9.5f);
            }
            foreach (float x in new[] { -3.6f, 3.6f }) Lamp(lamps, P(x, 9.6f, 3.0f), 12, new Color(1, .82f, .62f), 10);
            _ = glow;
        }
        static Mesh baluster;

        // Kasnaklı dış kubbe: gece mavisi kiremit, gül altını kaburgalar, tepede fener.
        static void Cupola(Transform o, Transform lamps, Vector3 at, float r, float drum, float rise, int ribs, Material stone)
        {
            var g = Group(o, "Kubbe", at);
            float k = r * 1000;
            Put(g, "Kasnak", Turned(new Vector2(0, drum * 1000), new Vector2(k, drum * 1000), new Vector2(k * 1.05f, drum * 960), new Vector2(k * 1.05f, drum * 880), new Vector2(k * .98f, drum * 860), new Vector2(k * .98f, 0)), stone);
            foreach (float y in new[] { drum * .86f, drum }) Put(g, "Halka", Tube(RiskRich.Hoop(P(0, y, 0), r * 1.045f, 56), r * .016f + .03f, 6, true), RoseGold);
            var curve = new List<Vector2> { new(0, (drum + rise) * 1000) };
            var line = new List<Vector2>();
            for (int i = 1; i <= 14; i++)
            {
                // Hafif soğan biçimli profil.
                float a = i / 14f * Mathf.PI / 2, x = Mathf.Sin(a) * r * (1 + .05f * Mathf.Sin(a * 2)), y = drum + Mathf.Cos(a) * rise;
                curve.Add(new(x * 1000, y * 1000));
                line.Add(new(x, y));
            }
            Put(g, "Kabuk", Turned(curve.ToArray()), Finish(0x1e3470, .82f, .15f));
            for (int i = 0; i < ribs; i++)
            {
                var q = Quaternion.Euler(0, i * 360f / ribs, 0);
                Put(g, "Kaburga", Tube(line.ConvertAll(p => q * P(0, p.y + .02f, p.x + .02f)), .02f + r * .010f, 5), RoseGold);
                // Kasnak pencereleri.
                if (r < 3) continue;
                var w = Quaternion.Euler(0, (i + .5f) * 360f / ribs, 0);
                var pane = Soft(g, w * P(0, drum * .45f, r * .985f), P(r * .17f, drum * .62f, .12f), .05f, Finish(0x14203e, .95f), "Kasnak camı");
                pane.localRotation = w;
                var lit = Soft(lamps, at + w * P(0, drum * .45f, r * .985f + .05f), P(r * .14f, drum * .54f, .06f), .03f, Shapes.Paint(0xffd89a, true), "Kasnak ışığı");
                lit.localRotation = w;
            }
            float top = drum + rise;
            Put(g, "Fener", Turned(new Vector2(0, 1500), new Vector2(30, 1480), new Vector2(26, 1100), new Vector2(110, 1000), new Vector2(26, 900), new Vector2(170, 620), new Vector2(200, 560), new Vector2(150, 520), new Vector2(150, 120), new Vector2(230, 90), new Vector2(230, 0), new Vector2(0, 0)), RoseGold, P(0, top - .06f, 0)).localScale = Vector3.one * Mathf.Max(.8f, r * .26f);
        }

        // ---------- Cephe kaplaması: biçim ve renk oyuncunun ----------

        static readonly int[] trims = { 0xd8ccb6, 0xf2ece0, 0, 0xd6cbb8, 0xe8e0d0, 0xd8ccb8 };
        internal static (string name, float tile) SkinOf(int style) => style switch { 0 => ("eski sıva", 2.6f), 2 => ("cephe tahta", 1.1f), 3 => ("taş", 1.7f), 4 => ("çini", 1.0f), 5 => ("tuğla", .86f), _ => ("sıva", 2.6f) };

        void Front(Face f)
        {
            int style = Style(DecorFace.Front);
            var (name, tile) = SkinOf(style);
            var skin = Paint(f, DecorFace.Front, name, style == 4 ? 3 : 1).M;
            var trim = style == 2 ? Paint(f, DecorFace.Front, "düz", 1, .45f).M : Finish(trims[style], .3f);
            Facade(f.Root, skin, tile, trim, Vip, false);
        }

        internal static void Facade(Transform g, Material skin, float tile, Material trim, bool vip, bool shut)
        {
            Wall(g, true, .0f, -18, 18, 0, 9.42f, .06f, skin, tile, "Cephe", (-2.4f, 2.4f, 0, 3.5f));
            foreach (int s in new[] { -1, 1 }) Wall(g, false, s * 18.03f, -28, .02f, 0, 10.35f, .06f, skin, tile, "Yan cephe");
            void Bar(float x0, float x1, float y0, float y1, float proud, Material m) => StreetKit.Piece(g, P(x0, y0, .0f), P(x1, y1, .03f + proud), m, 2, false, "Söve");
            var dark = Finish(0x2a3148, .7f);
            foreach (var (a, b) in new[] { (-18f, -2.9f), (2.9f, 18f) }) for (float x = a; x < b - .1f; x += 5.1f) { Bar(x, Mathf.Min(b, x + 5.1f), 0, .62f, .12f, dark); Bar(x, Mathf.Min(b, x + 5.1f), .62f, .72f, .17f, RoseGold); }
            // Gömme sütunlar.
            foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { 6.55f, 10.2f, 13.8f, 17.45f })
            {
                Bar(s * x - .30f, s * x + .30f, .72f, 9.0f, .14f, trim);
                foreach (float e in new[] { -.15f, 0, .15f }) Bar(s * x + e - .025f, s * x + e + .025f, 1.3f, 8.5f, .165f, trim);
                Bar(s * x - .38f, s * x + .38f, .72f, 1.05f, .20f, trim);
                Bar(s * x - .36f, s * x + .36f, 8.72f, 8.80f, .20f, RoseGold);
                Bar(s * x - .40f, s * x + .40f, 9.0f, 9.42f, .24f, trim);
                var shell = Group(g, "Başlık", P(s * x, 8.80f, .19f));
                for (int i = -2; i <= 2; i++) Soft(shell, Quaternion.Euler(0, 0, -i * 32) * P(0, .10f, 0), P(.075f, .20f, .05f), .02f, RoseGold).localRotation = Quaternion.Euler(0, 0, -i * 32);
            }
            // İki kat boyu kemerli pencereler; ortada saçağın üstünde üç küçük.
            foreach (int s in new[] { -1, 1 }) foreach (float x in bays) Window(g, P(s * x, 1.35f, .03f), 2.1f, 6.9f, trim);
            foreach (float x in upperBays) Window(g, P(x, 5.75f, .03f), 2.5f, 3.3f, trim);
            // Kapı sövesi ve iki yanında ışıklı kabuk nişleri.
            foreach (int s in new[] { -1, 1 })
            {
                Bar(Mathf.Min(s * 2.4f, s * 2.85f), Mathf.Max(s * 2.4f, s * 2.85f), 0, 3.62f, .18f, dark);
                Bar(Mathf.Min(s * 2.4f, s * 2.48f), Mathf.Max(s * 2.4f, s * 2.48f), 0, 3.5f, .23f, RoseGold);
                Soft(g, P(s * 4.5f, 2.2f, .06f), P(1.5f, 2.9f, .10f), .04f, dark, "Niş");
                foreach (float e in new[] { -.75f, .75f }) Soft(g, P(s * 4.5f + e, 2.2f, .10f), P(.07f, 2.96f, .10f), .02f, RoseGold);
                foreach (float y in new[] { .75f, 3.65f }) Soft(g, P(s * 4.5f, y, .10f), P(1.57f, .07f, .10f), .02f, RoseGold);
                Put(g, "Vazo", Turned(new Vector2(0, 1150), new Vector2(260, 1150), new Vector2(290, 1090), new Vector2(210, 1000), new Vector2(330, 700), new Vector2(300, 400), new Vector2(130, 160), new Vector2(230, 0), new Vector2(0, 0)), RoseGold, P(s * 4.5f, 0, .75f));
                for (int i = 0; i < 9; i++) DecorKit.Leaf(g, P(s * 4.5f, 1.12f, .75f), i * 40, -58 + i % 3 * 12, 1.25f, .24f, i % 2 == 0 ? 0x2f6a3a : 0x3c7c44, .7f);
                StreetKit.Blocker(g, P(s * 4.5f, .8f, .75f), P(.7f, 1.6f, .7f));
            }
            Bar(-2.85f, 2.85f, 3.50f, 3.78f, .20f, RoseGold);
            if (!vip) return;
            float vf = DecorPlan.VipFront + .6f;
            Wall(g, true, vf + .03f, DecorPlan.VipLeft - .6f, -18, 0, 4.78f, .06f, skin, tile, "VIP cephesi");
            Wall(g, false, DecorPlan.VipLeft - .63f, DecorPlan.VipBack - .6f, vf, 0, 5.15f, .06f, skin, tile, "VIP yan");
            foreach (float x in new[] { -26.2f, -22.9f, -19.9f }) Window(g, P(x, .9f, vf + .06f), 1.7f, 3.4f, trim);
        }

        // Kemerli yüksek pencere: köken alt ortada.
        static void Window(Transform g, Vector3 at, float w, float h, Material trim)
        {
            var k = Group(g, "Pencere", at);
            float r = w / 2, straight = h - r;
            var outline = new List<Vector2> { new(-r, 0), new(r, 0) };
            for (int i = 0; i <= 14; i++) { float a = i / 14f * Mathf.PI; outline.Add(new(Mathf.Cos(a) * r, straight + Mathf.Sin(a) * r)); }
            // Prism yukarı uzar; cam cepheye yatırılır.
            var glass = Put(k, "Cam", Prism(Flip(outline), .03f), Finish(0x14203e, .96f, .2f));
            glass.localRotation = Quaternion.Euler(-90, 180, 0);
            var edge = new List<Vector3> { P(-r, 0, .05f) };
            for (int i = 14; i >= 0; i--) { float a = i / 14f * Mathf.PI; edge.Add(P(Mathf.Cos(a) * r, straight + Mathf.Sin(a) * r, .05f)); }
            edge.Add(P(r, 0, .05f));
            Put(k, "Çerçeve", Tube(edge, .085f, 6), RoseGold);
            var outer = edge.ConvertAll(q => P(q.x * 1.16f, q.y + (q.y > .1f ? .10f : 0), .02f));
            Put(k, "Söve", Tube(outer, .10f, 6), trim);
            foreach (float x in new[] { -r / 3, r / 3 }) Block(k, P(x, straight / 2, .045f), P(.045f, straight, .04f), RoseGold, Rose);
            for (float y = straight; y > .5f; y -= 1.45f) Block(k, P(0, y, .045f), P(w, .05f, .04f), RoseGold, Rose);
            for (int i = 1; i < 6; i++) { var q = Quaternion.Euler(0, 0, 90 - i * 30); var ray = Block(k, P(0, straight, .045f) + q * P(0, r / 2, 0), P(.04f, r, .04f), RoseGold, Rose); ray.localRotation = q; }
            Soft(k, P(0, -.10f, .12f), P(w + .5f, .16f, .34f), .03f, trim, "Denizlik");
        }
        static List<Vector2> Flip(List<Vector2> o) { var r = o.ConvertAll(p => new Vector2(-p.x, p.y)); r.Reverse(); return r; }

        /// <summary>Geceleri pencerelerin arkasında yanan ışık.</summary>
        internal static void WindowGlow(Transform lamps, bool vip)
        {
            void Pane(Vector3 at, float w, float h)
            {
                float r = w / 2 - .06f, straight = h - w / 2;
                var o = new List<Vector2> { new(-r, .05f), new(r, .05f) };
                for (int i = 0; i <= 14; i++) { float a = i / 14f * Mathf.PI; o.Add(new(Mathf.Cos(a) * r, straight + Mathf.Sin(a) * r)); }
                Put(lamps, "Pencere ışığı", Prism(Flip(o), .012f), Shapes.Paint(0xffcf8c, true), at + P(0, 0, .028f)).localRotation = Quaternion.Euler(-90, 180, 0);
            }
            foreach (int s in new[] { -1, 1 }) foreach (float x in bays) Pane(P(s * x, 1.35f, .03f), 2.1f, 6.9f);
            foreach (float x in upperBays) Pane(P(x, 5.75f, .03f), 2.5f, 3.3f);
            if (vip) foreach (float x in new[] { -26.2f, -22.9f, -19.9f }) Pane(P(x, .9f, DecorPlan.VipFront + .66f), 1.7f, 3.4f);
        }

        // ---------- Tabela: saçağın alnında ----------

        readonly List<TextMesh> letters = new();
        void SignBoard(Face f)
        {
            letters.Clear();
            int style = Style(DecorFace.Sign);
            const DecorFace B = DecorFace.Sign;
            var g = f.Root;
            const float w = 11.4f, h = 1.35f, y = CanopyLow + 1.45f, z = CanopyOut - .25f;
            var ink = Dye.Rgb(Hue2(B));
            string title = OwnShop.Loud(V.Name);
            void Text(float dx, float dy, float at, float shade, Font font, float alpha = 1)
            {
                var tm = StreetKit.Sign(g, title, P(dx, y + dy, at), .86f, OwnShop.Shade(ink, shade, alpha), 180);
                tm.font = font;
                tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
                tm.fontSize = 160;
                tm.characterSize = .86f * 10 / 160;
                float wide = tm.GetComponent<MeshRenderer>().bounds.size.x;
                if (wide > w - 1.1f) tm.characterSize *= (w - 1.1f) / wide;
                letters.Add(tm);
            }
            // Taşıyıcı pano: dalgalı üst kenar, iki yanında inci.
            var top = new List<Vector2> { new(-w / 2, -h / 2), new(w / 2, -h / 2), new(w / 2, h / 2 - .1f) };
            for (int i = 0; i <= 24; i++) { float t = i / 24f, x = Mathf.Lerp(w / 2 - .15f, -w / 2 + .15f, t); top.Add(new(x, h / 2 + .34f * Mathf.Sin(t * Mathf.PI) + .05f * Mathf.Sin(t * Mathf.PI * 6))); }
            top.Add(new(-w / 2, h / 2 - .1f));
            var board = style switch
            {
                1 => Paint(f, B, "düz", 1, glow: 1.05f).M,
                2 => Paint(f, B, "ahşap", 1).M,
                _ => Paint(f, B, "düz", 1, .7f).M
            };
            var plate = Put(g, "Pano", Prism(Flip(top), .22f), board, P(0, y, z - .22f));
            plate.localRotation = Quaternion.Euler(-90, 180, 0);
            var rim = Flip(top).ConvertAll(p => P(p.x, y + p.y, z + .02f));
            Put(g, "Pano kenarı", Tube(rim, .055f, 7, true), style == 3 ? Paint(f, B, "düz", 2, glow: 1.5f).M : RoseGold);
            foreach (int s in new[] { -1, 1 })
            {
                Ball(g, P(s * (w / 2 + .32f), y, z - .1f), Vector3.one * .62f, 0xfff4ea, true);
                Put(g, "İnci yuvası", Tube(RiskRich.Hoop(Vector3.zero, .36f, 20), .05f, 6, true), RoseGold, P(s * (w / 2 + .32f), y, z - .1f)).localEulerAngles = P(90, 0, 0);
                Block(g, P(s * 4.2f, y - h / 2 - .1f, z - .14f), P(.14f, .5f, .14f), RoseGold, Rose);
            }
            bool neon = style is 3, brass = style is 4 or 2;
            if (brass) for (int i = 6; i >= 1; i--) Text(i * .006f, -i * .007f, z + .028f + (6 - i) * .003f, .34f + i * .02f, OwnShop.Serif);
            if (neon) for (int i = 0; i < 12; i++) { float t = i * 30 * Mathf.Deg2Rad; Text(Mathf.Cos(t) * .05f, Mathf.Sin(t) * .05f, z + .026f + i * .0004f, 1, OwnShop.RoundFont, .10f); }
            Text(0, 0, z + .055f, neon ? 1.6f : 1.15f, neon || style == 1 ? OwnShop.RoundFont : OwnShop.Serif);
            // Kendi takımı basıldıysa panonun tepesinde salonun çipi dikilir.
            if (V.Branded)
            {
                var medal = Root(g, "Çip madalyon", P(0, y + h / 2 + .98f, z - .12f));
                medal.localRotation = Quaternion.Euler(90, 0, 0);
                HouseArt.Put(medal, V.Look, HouseArt.Tone(V.Look, 0), Vector3.zero, 1.55f, .22f, 180).GetComponent<Renderer>().sharedMaterial = HouseArt.Lit(V.Look, HouseArt.Tone(V.Look, 0));
                Put(g, "Madalyon kenarı", Tube(RiskRich.Hoop(Vector3.zero, .80f, 40), .05f, 8, true), RoseGold, P(0, y + h / 2 + .98f, z - .12f)).localEulerAngles = P(90, 0, 0);
            }
            // Kazanılan denetim yıldızları tabelanın altına dizilir.
            int stars = Mathf.Min(5, V.H.stars);
            for (int i = 0; i < stars; i++) Star(g, P((i - (stars - 1) / 2f) * .62f, CanopyLow + .37f, CanopyOut + .06f), .24f);
        }

        static Mesh star;
        internal static void Star(Transform g, Vector3 at, float r)
        {
            if (!star)
            {
                var o = new List<Vector2>();
                for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, q = i % 2 == 0 ? 1 : .42f; o.Add(new(Mathf.Cos(a) * q, Mathf.Sin(a) * q)); }
                star = Prism(o, .25f);
            }
            var t = Put(g, "Yıldız", star, Shapes.Paint(0xffc850, true), at);
            t.localRotation = Quaternion.Euler(-90, 0, 0);
            t.localScale = P(r, r * .6f, r);
        }

        // ---------- Kapı ----------

        internal readonly Transform[] Leaves = new Transform[2];
        void Doors()
        {
            var o = Root(core, "Kapı");
            foreach (int s in new[] { -1, 1 })
            {
                // Kenarda sabit cam, ortada kayan kanat.
                Pane(o, P(s * 1.87f, 0, -.21f), 1.06f, s);
                var leaf = Root(core, s < 0 ? "Sol kanat" : "Sağ kanat", P(s * .68f, 0, -.11f));
                Pane(leaf, Vector3.zero, 1.34f, s);
                Weld(leaf, 0);
                var box = leaf.gameObject.AddComponent<BoxCollider>();
                box.center = P(0, 1.7f, 0);
                box.size = P(1.34f, 3.4f, .08f);
                Leaves[s < 0 ? 0 : 1] = leaf;
                Moving.Add(leaf);
                StreetKit.Blocker(o, P(s * 1.87f, 1.7f, -.21f), P(1.06f, 3.4f, .10f));
            }
            StreetKit.Piece(core, P(-2.4f, -.02f, -.34f), P(2.4f, .006f, .06f), RoseGold, 1, false, "Eşik");
            Soft(core, P(0, 3.44f, -.15f), P(4.8f, .14f, .24f), .02f, RoseGold, "Kapı üstü");
            Lamp(core, P(0, 3.3f, -2.2f), 3.4f, new Color(1, .88f, .7f), 6);
        }

        static void Pane(Transform o, Vector3 at, float w, int s)
        {
            var g = Group(o, "Cam kanat", at);
            foreach (float e in new[] { -.5f, .5f }) Soft(g, P(e * (w - .08f), 1.7f, 0), P(.08f, 3.4f, .06f), .015f, RoseGold);
            foreach (float y in new[] { .10f, 3.34f }) Soft(g, P(0, y, 0), P(w, y < 1 ? .20f : .10f, .06f), .015f, RoseGold);
            if (Bootstrap.Current.glass) Block(g, P(0, 1.76f, 0), P(w - .14f, 3.1f, .02f), Bootstrap.Current.glass, 0x2d3440);
            // Camda gül altını dalga şebekesi.
            for (int i = 0; i < 4; i++)
            {
                var wave = new List<Vector3>();
                for (int k = 0; k <= 12; k++) wave.Add(P(Mathf.Lerp(-w / 2 + .07f, w / 2 - .07f, k / 12f), .46f + i * .16f + .05f * Mathf.Sin(k * .8f + i), .012f));
                Put(g, "Dalga", Tube(wave, .010f, 5), RoseGold);
            }
            Put(g, "Kol", Tube(new[] { P(-s * (w / 2 - .16f), 1.0f, .05f), P(-s * (w / 2 - .16f), 1.75f, .05f) }, .02f, 7), RoseGold);
        }
    }
}
