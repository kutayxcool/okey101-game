using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Tezgâh ve ocak: her kalemin hazırlandığı yer, kasa, servis bankosu, evye, menü levhası, dev ekran.
    internal sealed partial class OwnShop
    {
        internal const float BarTop = 1.07f, BackTop = .94f, BarFront = -8.45f, BarBack = -9.1f;

        /// <summary>Bir kalemin yeri: bakılan kutu, işçinin durduğu nokta, stokla azalan parçalar.</summary>
        internal sealed class Post
        {
            public Transform Spot;
            public Vector3 Stand;
            public float Yaw;
            public readonly List<Transform> Stock = new();
        }
        internal readonly Post[] Posts = new Post[VenueMenu.Count];
        internal Post Kettle, Sink, Till, Pass;     // demlik, evye, kasa, servis bankosu
        readonly List<Renderer> cold = new();       // elektrik kesilince sönen yüzler
        internal Transform[] Cups;                  // demlikteki çayın göstergesi
        internal readonly List<MatchScreen> Screens = new();
        internal MatchScreen Match => Screens.Count > 0 && Screens[0] ? Screens[0] : null; // salondaki ekran
        internal ParticleSystem Steam;
        TextMesh[] menuNames, menuPrices;
        Transform spit;

        float BarRight => R - 1.5f;

        Post At(Vector3 center, Vector3 size, float standZ, float yaw, string name)
        {
            var t = Root(core, name, center);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            moving.Add(t);
            return new Post { Spot = t, Stand = P(center.x, 0, standZ), Yaw = yaw };
        }

        void Bar()
        {
            for (int i = 0; i < Posts.Length; i++) Posts[i] = null;
            var wood = Finish(0x5a3820, .5f);
            var dark = Finish(0x3a2214, .5f);
            float x0 = S + .06f, x1 = BarRight, zf = BarFront, zb = BarBack;

            // ---------- Ön tezgâh ----------
            StreetKit.Piece(core, P(x0, 0, zb + .05f), P(x1, BarTop - .05f, zf - .05f), dark, 1, true, "Tezgâh");
            StreetKit.Piece(core, P(x0 - .02f, BarTop - .05f, zb - .03f), P(x1 + .05f, BarTop, zf + .06f), Marble, 1.7f, true, "Tezgâh mermeri");
            Put(core, "Mermer pahı", Tube(new[] { P(x0, BarTop - .025f, zf + .058f), P(x1 + .045f, BarTop - .025f, zf + .058f) }, .025f, 8), Finish(0xd8d0c0, .7f));
            int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / .95f));
            for (int i = 0; i < n; i++)
            {
                float w = (x1 - x0) / n, c = x0 + w * (i + .5f);
                Soft(core, P(c, .54f, zf - .04f), P(w - .05f, .82f, .04f), .012f, wood);
                StreetKit.Piece(core, P(c - w / 2 + .12f, .24f, zf - .022f), P(c + w / 2 - .12f, .84f, zf - .012f), Cini, .82f, false, "Çini");
                foreach (int s in new[] { -1, 1 })
                {
                    Soft(core, P(c + s * (w / 2 - .095f), .54f, zf - .012f), P(.05f, .70f, .03f), .009f, wood);
                    Soft(core, P(c, .54f + s * .325f, zf - .012f), P(w - .14f, .05f, .03f), .009f, wood);
                }
            }
            StreetKit.Piece(core, P(x0, 0, zf - .06f), P(x1, .11f, zf - .0f), dark, 1, false, "Süpürgelik");
            Put(core, "Ayaklık", Tube(new[] { P(x0 + .1f, .2f, zf + .12f), P(x1 - .1f, .2f, zf + .12f) }, .020f, 10), Brass);
            for (float x = x0 + .3f; x < x1; x += 1.35f) Line(core, P(x, .2f, zf + .12f), P(x, .16f, zf - .02f), .022f, 0xb98d45);
            // Kapak: işçilerin geçtiği alçak kapı yeri açık durur.
            Soft(core, P(R - .06f, .53f, (zf + zb) / 2), P(.09f, 1.06f, .5f), .012f, wood);

            // ---------- Arka tezgâh ----------
            const float Zb = -11.7f, Zf = -11.06f;
            float from = S + .95f, to = Mathf.Min(R, S + 6.95f);
            StreetKit.Piece(core, P(from, .08f, Zb), P(to, BackTop - .04f, Zf - .03f), Finish(0xe4dcc8, .35f), 1, true, "Arka tezgâh");
            StreetKit.Piece(core, P(from, 0, Zb), P(to, .08f, Zf - .08f), dark, 1, false, "Süpürgelik");
            StreetKit.Piece(core, P(from - .01f, BackTop - .04f, Zb), P(to + .01f, BackTop, Zf), Steel, 1.2f, true, "Çelik tezgâh");
            StreetKit.Piece(core, P(from, BackTop, Zb), P(to, BackTop + .55f, Zb + .014f), Cini, .8f, false, "Tezgâh arkası çini");
            int doors = Mathf.RoundToInt((to - from) / .5f);
            for (int i = 0; i < doors; i++)
            {
                float w = (to - from) / doors, c = from + w * (i + .5f);
                Soft(core, P(c, .49f, Zf - .025f), P(w - .02f, .76f, .024f), .008f, Finish(0xd8ceb4, .4f));
                Soft(core, P(c + (i % 2 == 0 ? .16f : -.16f), .76f, Zf - .006f), P(.016f, .12f, .02f), .007f, Brass);
            }

            Fridge(P(S + .5f, 0, -11.36f));
            Basin(P(S + 1.38f, BackTop, -11.38f));
            Boiler(P(S + 2.28f, BackTop, -11.40f));
            Hearth();
            Shelves();
            if (V.HasGear(VenueGear.Samovar))
            {
                var at = P(S + 4.1f, BackTop, -11.38f);
                DecorKit.Urn(core, at, Finish(0xc8743c, .75f, .5f));
                Posts[VenueMenu.Salep] = At(at + P(0, .3f, .08f), P(.38f, .62f, .4f), -10.4f, 180, "Salep");
            }
            if (V.HasGear(VenueGear.ToastPress)) Press(P(S + 4.7f, BackTop, -11.36f));
            if (V.HasGear(VenueGear.Stove)) Hob(P(S + 5.55f, BackTop, -11.36f));
            if (V.HasGear(VenueGear.Doner)) Spit(P(S + 6.5f, BackTop, -11.36f));
            Rack(S + 7.32f);
            if (V.HasGear(VenueGear.Washer)) Washer(P(S + 1.38f, 0, Zf));
            if (V.HasGear(VenueGear.Generator)) Generator();

            Showcase(P(S + .85f, BarTop, (zf + zb) / 2));
            Trays(P(S + 1.95f, BarTop, (zf + zb) / 2 - .06f));
            Pass = At(P(S + 3.3f, BarTop + .14f, (zf + zb) / 2), P(1.9f, .4f, .6f), -9.68f, 0, "Servis");
            Soft(core, P(S + 3.3f, BarTop + .006f, (zf + zb) / 2), P(1.86f, .012f, .44f), .005f, Finish(0x24332a, .3f));
            Register(P(BarRight - .5f, BarTop, (zf + zb) / 2 - .04f));
            if (Cafe) Kitchen(dark);
            Board();
            bool wide = V.HasGear(VenueGear.Curtain);
            if (V.HasGear(VenueGear.Screen) || wide)
            {
                var screen = MatchScreen.Make(core, wide ? P(S + 3.2f, 2.42f, -8.62f) : P(S + 1.1f, 2.5f, -8.62f), 0, wide ? 2.95f : 1.86f);
                moving.Add(screen.transform);
                Screens.Insert(0, screen);
                for (int i = 1; i < Screens.Count; i++) Screens[i].Share(screen);
            }
        }

        void Fridge(Vector3 at)
        {
            var g = Group(core, "İçecek dolabı", at);
            Soft(g, P(0, .98f, -.06f), P(.82f, 1.94f, .54f), .02f, Finish(0xb01c24, .6f));
            Soft(g, P(0, 1.80f, .235f), P(.78f, .24f, .05f), .012f, Shapes.Paint(0xfff4e0, true));
            StreetKit.Sign(g, "BUZ GİBİ", P(0, 1.80f, .264f), .10f, new Color(.72f, .10f, .13f), 180);
            Box(g, P(0, .90f, .213f), P(.72f, 1.50f, .012f), 0x15181c);
            var frost = Block(g, P(0, .90f, .221f), P(.68f, 1.46f, .004f), Shapes.Paint(0xa8c4d0, true), 0);
            moving.Add(frost);
            cold.Add(frost.GetComponent<Renderer>());
            foreach (int s in new[] { -1, 1 }) { Soft(g, P(s * .375f, .90f, .30f), P(.05f, 1.56f, .10f), .012f, Finish(0xc4cad0, .7f, .4f)); }
            foreach (float y in new[] { .12f, 1.665f }) Soft(g, P(0, y, .30f), P(.78f, .05f, .10f), .012f, Finish(0xc4cad0, .7f, .4f));
            StreetKit.Blocker(g, P(0, .98f, 0), P(.84f, 1.96f, .66f));
            int[] items = { VenueMenu.Gazoz, VenueMenu.Lemonade, VenueMenu.Soda, VenueMenu.Ayran };
            for (int k = 0; k < 4; k++)
            {
                float y = .16f + k * .365f;
                Box(g, P(0, y, .285f), P(.70f, .012f, .11f), 0xd8dee2);
                var post = At(at + P(0, y + .17f, .33f), P(.72f, .33f, .16f), -10.4f, 180, VenueMenu.All[items[k]].Name);
                Posts[items[k]] = post;
                // Üç küme şişe: stok azaldıkça eksilir.
                for (int c = 0; c < 3; c++)
                {
                    var set = Root(post.Spot, "Şişeler", P(0, -.164f, -.045f));
                    for (int i = 0; i < 3; i++)
                    {
                        var p = P((c * 3 + i - 4) * .077f, 0, 0);
                        switch (k)
                        {
                            case 0: VenueProps.Bottle(set, p, 0xe8c878, 0xc82a34, 0xf0c030, 1.15f); break;
                            case 1: VenueProps.Bottle(set, p, 0xf4dc50, 0x3a9a3a, 0xf4f4ee, 1.15f); break;
                            case 2: VenueProps.Bottle(set, p, 0x1c6a3a, 0xf4f4ee, 0xd8dce0, 1.1f); break;
                            default: Disc(set, p + P(0, .065f, 0), .062f, .13f, 0xf8f8f2); Disc(set, p + P(0, .065f, 0), .0625f, .05f, 0x2a6ab0); Disc(set, p + P(0, .133f, 0), .066f, .008f, 0xc8d4dc); break;
                        }
                    }
                    Weld(set, 0);
                    post.Stock.Add(set);
                }
            }
            if (Bootstrap.Current.glass) moving.Add(Block(g, P(0, .90f, .345f), P(.70f, 1.5f, .006f), Bootstrap.Current.glass, 0));
            Put(g, "Kol", Tube(new[] { P(.33f, .72f, .375f), P(.33f, 1.12f, .375f) }, .012f, 8), Finish(0xd8dce0, .85f, .6f));
        }

        void Basin(Vector3 at)
        {
            var steel = Finish(0xb8bec4, .8f, .6f);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(core, at + P(s * .235f, .008f, 0), P(.03f, .022f, .42f), .007f, steel);
                Soft(core, at + P(0, .008f, s * .195f), P(.49f, .022f, .03f), .007f, steel);
            }
            Box(core, at + P(0, .003f, 0), P(.45f, .008f, .37f), 0x5a6066);
            Disc(core, at + P(0, .009f, 0), .06f, .004f, 0x24282c);
            Put(core, "Musluk", Tube(Smooth(6, at + P(0, 0, -.23f), at + P(0, .24f, -.23f), at + P(0, .30f, -.16f), at + P(0, .24f, -.07f)), .012f, 8), steel);
            foreach (int s in new[] { -1, 1 }) Ball(core, at + P(s * .07f, .05f, -.23f), Vector3.one * .035f, 0xc4cad0);
            Sink = At(at + P(0, .14f, 0), P(.5f, .34f, .46f), -10.4f, 180, "Evye");
        }

        // Çay kazanı: iki demlikli, musluklu paslanmaz ocak.
        void Boiler(Vector3 at)
        {
            var g = Group(core, "Çay ocağı", at);
            var steel = Finish(0xc4cad0, .82f, .55f);
            Soft(g, P(0, .17f, 0), P(.76f, .34f, .44f), .02f, steel);
            Soft(g, P(0, .36f, 0), P(.70f, .05f, .40f), .015f, Finish(0x9aa0a6, .7f, .5f));
            foreach (float y in new[] { .06f, .28f }) Soft(g, P(0, y, .222f), P(.74f, .012f, .008f), .003f, Brass);
            StreetKit.Sign(g, "BİZİM ÇAY", P(-.12f, .17f, .226f), .055f, new Color(.62f, .12f, .10f), 180);
            Disc(g, P(.27f, .17f, .224f), .10f, .012f, 0xf4f0e4).localEulerAngles = P(90, 0, 0);
            Line(g, P(.27f, .17f, .234f), P(.29f, .20f, .234f), .005f, 0xb01c24);
            foreach (float x in new[] { -.20f, .06f })
            {
                Put(g, "Musluk", Tube(Smooth(4, P(x, .10f, .22f), P(x, .105f, .28f), P(x, .07f, .295f)), .010f, 8), Brass);
                Soft(g, P(x, .13f, .275f), P(.045f, .010f, .012f), .004f, Finish(0x1a1a1c, .5f));
            }
            Soft(g, P(-.06f, -.0f, .26f), P(.52f, .014f, .10f), .005f, Finish(0x8a9096, .6f, .5f)); // damlalık
            DecorKit.Teapot(g, P(-.17f, .385f, 0), 1.25f, Finish(0xf4f0e6, .85f), 0xb0242c);
            DecorKit.Teapot(g, P(.18f, .385f, 0), 1.25f, Finish(0xf4f0e6, .85f), 0x24508a);
            // Alev: demlenirken görünür.
            Kettle = At(at + P(-.02f, .50f, .02f), P(.72f, .28f, .42f), -10.4f, 180, "Demlik");
            Kettle.Stand = P(at.x - .1f, 0, -10.4f);
            Posts[VenueMenu.Tea] = At(at + P(0, .15f, .16f), P(.78f, .34f, .36f), -10.4f, 180, "Çay musluğu");
            Steam = HouseVices.Smoke(core, at + P(0, .60f, 0), 6);
            moving.Add(Steam.transform);
            // Demlikte kalan çay: sekiz bardaklık ışıklı gösterge.
            Cups = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                Cups[i] = Ball(core, at + P(-.29f + i * .034f, .245f, .226f), Vector3.one * .018f, 0xff8a24, true);
                moving.Add(Cups[i]);
            }
        }

        // Kahve, oralet ve ıhlamur köşesi.
        void Hearth()
        {
            float z = -11.38f;
            var iron = Finish(0x1c1c1e, .5f, .2f);
            var at = P(S + 2.95f, BackTop, z);
            Soft(core, at + P(0, .03f, 0), P(.34f, .06f, .34f), .012f, iron);
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0); Line(core, at + P(0, .072f, 0) + q * P(0, 0, .02f), at + P(0, .072f, 0) + q * P(0, 0, .11f), .012f, 0x101012); }
            Put(core, "Alev", Tube(Arc(at + P(0, .070f, 0), .045f, 0, 345, 23), .007f, 5, true), Shapes.Paint(0x4a9aff, true));
            Put(core, "Cezve", Turned(new Vector2(0, 88), new Vector2(34, 88), new Vector2(31, 76), new Vector2(34, 60), new Vector2(47, 22), new Vector2(46, 2), new Vector2(0, 0)), Finish(0xc8743c, .78f, .5f), at + P(0, .078f, 0));
            Put(core, "Cezve sapı", Tube(new[] { at + P(.03f, .155f, 0), at + P(.20f, .20f, .05f) }, .009f, 7), Finish(0x3a2010, .5f));
            Jar(at + P(-.13f, 0, -.20f), 0x3a2010, .13f, "KAHVE");
            for (int i = 0; i < 4; i++) Put(core, "Fincan", cupMesh = cupMesh ? cupMesh : Turned(new Vector2(0, 50), new Vector2(31, 50), new Vector2(29, 34), new Vector2(24, 14), new Vector2(15, 3), new Vector2(0, 3)), Finish(0xf4f0e6, .8f), at + P(.06f + i % 2 * .07f, i / 2 * .046f, -.21f));
            Posts[VenueMenu.Coffee] = At(at + P(0, .16f, 0), P(.36f, .34f, .5f), -10.4f, 180, "Kahve");

            at = P(S + 3.36f, BackTop, z);
            Jar(at + P(0, 0, -.12f), 0xf07a1c, .20f, "ORALET");
            Jar(at + P(-.09f, 0, .06f), 0xb82a4a, .13f, null);
            Jar(at + P(.09f, 0, .06f), 0x7aa82a, .13f, null);
            Posts[VenueMenu.Oralet] = At(at + P(0, .14f, 0), P(.32f, .3f, .5f), -10.4f, 180, "Oralet");

            at = P(S + 3.70f, BackTop, z);
            Disc(core, at + P(0, .012f, 0), .2f, .024f, 0x8a5a30);
            Put(core, "Ihlamur demliği", Turned(new Vector2(0, 118), new Vector2(50, 116), new Vector2(82, 90), new Vector2(86, 60), new Vector2(70, 18), new Vector2(54, 4), new Vector2(0, 2)), Finish(0xd8b440, .9f), at + P(0, .024f, 0));
            Put(core, "Kapak", Turned(new Vector2(0, 150), new Vector2(12, 148), new Vector2(12, 136), new Vector2(52, 122), new Vector2(52, 114), new Vector2(0, 114)), Finish(0xe8ecee, .9f), at + P(0, .024f, 0));
            Put(core, "Emzik", Tube(Smooth(4, at + P(.07f, .06f, 0), at + P(.12f, .09f, 0), at + P(.145f, .14f, 0)), .011f, 7), Finish(0xd8b440, .9f));
            Put(core, "Kulp", Tube(Smooth(4, at + P(-.07f, .11f, 0), at + P(-.125f, .11f, 0), at + P(-.12f, .06f, 0), at + P(-.08f, .05f, 0)), .008f, 7), Finish(0xe8ecee, .9f));
            for (int i = 0; i < 5; i++) DecorKit.Leaf(core, at + P(-.06f + i * .03f, .004f, .15f), i * 70, 88, .07f, .03f, 0xb8b05a);
            Posts[VenueMenu.Linden] = At(at + P(0, .14f, 0), P(.32f, .32f, .5f), -10.4f, 180, "Ihlamur");
        }
        static Mesh cupMesh;

        void Jar(Vector3 at, int fill, float h, string label)
        {
            Disc(core, at + P(0, h / 2, 0), h * .62f, h * .9f, fill);
            Disc(core, at + P(0, h * .5f, 0), h * .64f, h, 0xdfe6e4).GetComponent<Renderer>().sharedMaterial = DecorKit.CupMaterial();
            Disc(core, at + P(0, h * 1.04f, 0), h * .66f, h * .14f, 0xb98d45);
            if (label == null) return;
            Box(core, at + P(0, h * .5f, h * .33f), P(h * .6f, h * .3f, .003f), 0xf6f0e0);
            StreetKit.Sign(core, label, at + P(0, h * .5f, h * .33f + .003f), h * .13f, new Color(.25f, .13f, .08f), 180);
        }

        void Shelves()
        {
            float a = S + 1.9f, b = Mathf.Min(R - .3f, S + 6.6f), z = -11.57f;
            var wood = Finish(0x4a2c18, .5f);
            var r = new System.Random(3);
            for (int s = 0; s < 2; s++)
            {
                float y = 1.78f + s * .30f;
                StreetKit.Piece(core, P(a, y - .014f, -11.7f), P(b, y + .014f, -11.45f), wood, 1, false, "Raf");
                Put(core, "Raf çıtası", Tube(new[] { P(a, y + .05f, -11.455f), P(b, y + .05f, -11.455f) }, .006f, 6), Brass);
                for (float x = a + .15f; x < b; x += 1.1f) Block(core, P(x, y - .075f, -11.62f), P(.022f, .13f, .16f), wood, 0);
                float c = a + .10f;
                while (c < b - .1f)
                {
                    int kind = r.Next(5);
                    if (kind < 2)
                        for (int i = 0; i < 3 && c < b - .08f; i++, c += .065f) { DecorKit.CupGlass(core, P(c, y + .014f, z + .05f), 0); DecorKit.CupGlass(core, P(c, y + .014f, z - .03f), 0); }
                    else if (kind == 2) { Jar(P(c + .04f, y + .014f, z), new[] { 0x7a4a20, 0x3a5a2a, 0xc8a040, 0x8a2a2a }[r.Next(4)], .15f, null); c += .13f; }
                    else if (kind == 3) { for (int i = 0; i < 5; i++) Disc(core, P(c + .06f, y + .022f + i * .013f, z), .13f - i * .002f, .010f, i % 2 == 0 ? 0xf4f0e6 : 0xe0d8c8); c += .17f; }
                    else { Put(core, "Güğüm", DecorKit.VaseMesh, Finish(0xc8743c, .75f, .5f), P(c + .04f, y + .014f, z)).localScale = Vector3.one * 1.5f; c += .13f; }
                    c += .03f;
                }
            }
        }

        void Press(Vector3 at)
        {
            var g = Group(core, "Tost makinesi", at);
            var steel = Finish(0xb8bec4, .8f, .6f);
            var iron = Finish(0x232326, .45f, .3f);
            Soft(g, P(0, .055f, 0), P(.46f, .11f, .40f), .015f, steel);
            Soft(g, P(0, .118f, .01f), P(.40f, .02f, .32f), .006f, iron);
            var lid = Group(g, "Kapak", P(0, .15f, -.17f));
            lid.localEulerAngles = P(-38, 0, 0);
            Soft(lid, P(0, .02f, .17f), P(.42f, .05f, .34f), .012f, steel);
            Soft(lid, P(0, -.012f, .17f), P(.40f, .016f, .32f), .005f, iron);
            for (int i = 0; i < 11; i++) { Block(g, P(-.18f + i * .036f, .131f, .01f), P(.014f, .008f, .30f), iron, 0); Block(lid, P(-.18f + i * .036f, -.023f, .17f), P(.014f, .008f, .30f), iron, 0); }
            Put(lid, "Kol", Tube(Smooth(4, P(-.12f, .03f, .33f), P(-.10f, .05f, .41f), P(.10f, .05f, .41f), P(.12f, .03f, .33f)), .012f, 8), iron);
            Ball(g, P(.17f, .055f, .204f), Vector3.one * .02f, 0xff3a24, true);
            foreach (int s in new[] { -1, 1 }) Soft(g, P(s * .085f, .148f, .02f), P(.13f, .03f, .12f), .01f, Finish(0xd8a058, .2f));
            Posts[VenueMenu.Toast] = At(at + P(0, .2f, .02f), P(.5f, .44f, .5f), -10.4f, 180, "Tost makinesi");
        }

        void Hob(Vector3 at)
        {
            var g = Group(core, "Ocak", at);
            Soft(g, P(0, .04f, 0), P(.86f, .08f, .46f), .014f, Finish(0xb8bec4, .75f, .5f));
            Soft(g, P(0, .083f, 0), P(.80f, .012f, .40f), .005f, Finish(0x1a1a1c, .5f));
            for (int k = 0; k < 2; k++)
            {
                float x = -.2f + k * .4f;
                for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0); Line(g, P(x, .104f, 0) + q * P(0, 0, .03f), P(x, .104f, 0) + q * P(0, 0, .15f), .014f, 0x101012); }
                Put(g, "Alev", Tube(Arc(P(x, .098f, 0), .06f, 0, 345, 23), .009f, 5, true), Shapes.Paint(0x4a9aff, true));
                VenueProps.Put(k == 0 ? VenueMenu.Sucuk : VenueMenu.Menemen, 2, g, P(x, .104f, 0)).localScale = Vector3.one * 1.12f;
                Disc(g, P(x, .04f, .236f), .04f, .02f, 0x1a1a1c).localEulerAngles = P(90, 0, 0);
                Posts[k == 0 ? VenueMenu.Sucuk : VenueMenu.Menemen] = At(at + P(x, .18f, .02f), P(.38f, .4f, .5f), -10.4f, 180, k == 0 ? "Sucuk tavası" : "Menemen tavası");
            }
            // Davlumbaz.
            Put(g, "Davlumbaz", Hood(), Finish(0xb8bec4, .75f, .5f), P(0, .92f, -.05f));
        }

        static Mesh hood;
        static Mesh Hood()
        {
            if (hood) return hood;
            var v = new List<Vector3>();
            var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int k = v.Count; v.AddRange(new[] { a, b, c, d }); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 }); }
            Vector3[] low = { P(-.46f, 0, -.28f), P(.46f, 0, -.28f), P(.46f, 0, .26f), P(-.46f, 0, .26f) }, high = { P(-.17f, .34f, -.28f), P(.17f, .34f, -.28f), P(.17f, .34f, .02f), P(-.17f, .34f, .02f) }, top = { P(-.17f, 1.45f, -.28f), P(.17f, 1.45f, -.28f), P(.17f, 1.45f, .02f), P(-.17f, 1.45f, .02f) };
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Quad(low[i], high[i], high[j], low[j]); Quad(high[i], top[i], top[j], high[j]); Quad(low[i] + P(0, -.05f, 0), low[i], low[j], low[j] + P(0, -.05f, 0)); }
            hood = new Mesh { name = "Davlumbaz" };
            hood.SetVertices(v);
            hood.SetTriangles(t, 0);
            hood.RecalculateNormals();
            // Çift yüzlü örgüde normaller birbirini götürür: dışa bakanı ver.
            var n = hood.normals;
            for (int i = 0; i < v.Count; i += 4) { var o = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized; if (Vector3.Dot(o, v[i] + v[i + 2] - P(0, .6f, -.1f)) < 0) o = -o; for (int k = 0; k < 4; k++) n[i + k] = o; }
            hood.normals = n;
            hood.RecalculateBounds();
            return hood;
        }

        void Spit(Vector3 at)
        {
            var g = Group(core, "Döner ocağı", at);
            var steel = Finish(0xb8bec4, .8f, .6f);
            Soft(g, P(0, .03f, 0), P(.62f, .06f, .50f), .014f, steel);
            Disc(g, P(0, .068f, .06f), .42f, .016f, 0x9aa0a6);
            // Isıtıcı: üç kızıl panel.
            Soft(g, P(0, .50f, -.21f), P(.46f, .84f, .06f), .012f, steel);
            for (int i = 0; i < 3; i++) Soft(g, P(0, .24f + i * .26f, -.176f), P(.38f, .2f, .014f), .005f, Shapes.Paint(i % 2 == 0 ? 0xff5a1c : 0xff7a2c, true));
            foreach (int s in new[] { -1, 1 }) Soft(g, P(s * .25f, .50f, -.10f), P(.03f, .84f, .22f), .010f, steel).localEulerAngles = P(0, s * 28, 0);
            Soft(g, P(0, .95f, .0f), P(.30f, .05f, .40f), .014f, steel);
            spit = Root(g, "Döner", P(0, .08f, .06f));
            moving.Add(spit);
            Put(spit, "Şiş", Tube(new[] { P(0, 0, 0), P(0, .86f, 0) }, .009f, 7), steel);
            Put(spit, "Et", meat = meat ? meat : Meat(), Finish(0x8a4a24, .42f));
            for (int i = 0; i < 26; i++) { float a = i * 137.5f, h = .10f + i * .024f; var q = Quaternion.Euler(0, a, 0); Soft(spit, q * P(0, h, .10f + .045f * (h - .1f) / .62f), P(.075f, .028f, .018f), .007f, Finish(i % 3 == 0 ? 0xb06a34 : i % 3 == 1 ? 0x6a3216 : 0x9a5628, .4f)).localRotation = q; }
            Soft(spit, P(0, .765f, 0), P(.12f, .05f, .12f), .022f, Finish(0xd83a24, .6f)); // tepede domates
            Weld(spit, 0);
            var l = Lamp(g, P(0, .5f, .35f), 1.0f, new Color(1, .46f, .18f), 2.6f);
            moving.Add(l.transform);
            Box(g, P(.235f, .075f, .20f), P(.035f, .012f, .34f), 0xd8dce0).localEulerAngles = P(0, 12, 0); // bıçak
            Posts[VenueMenu.Doner] = At(at + P(0, .45f, .06f), P(.6f, .9f, .5f), -10.4f, 180, "Döner ocağı");
        }
        static Mesh meat;
        static Mesh Meat() => Turned(new Vector2(0, 740), new Vector2(80, 738), new Vector2(142, 712), new Vector2(150, 660), new Vector2(140, 560), new Vector2(136, 470), new Vector2(124, 380), new Vector2(118, 280), new Vector2(104, 180), new Vector2(92, 100), new Vector2(66, 60), new Vector2(0, 56));

        // Köşe: nargile takımı alınmışsa altı nargilelik raf, yoksa kasalar.
        void Rack(float x)
        {
            float w = Mathf.Min(.66f, R - x + .33f), z = -11.40f;
            var wood = Finish(0x4a2c18, .5f);
            if (V.HasGear(VenueGear.Hookahs))
            {
                foreach (float y in new[] { .06f, .92f }) StreetKit.Piece(core, P(x - .33f, y, -11.7f), P(x + .33f, y + .03f, -11.14f), wood, 1, true, "Nargile rafı");
                foreach (int s in new[] { -1, 1 }) StreetKit.Piece(core, P(x + s * .33f - .015f, 0, -11.7f), P(x + s * .33f + .015f, 1.8f, -11.14f), wood, 1, true, "Nargile rafı");
                StreetKit.Piece(core, P(x - .34f, 1.8f, -11.7f), P(x + .34f, 1.83f, -11.13f), wood, 1, false, "Nargile rafı");
                int[] colors = { 0xb01c34, 0x1c4ab0, 0x1c8a4a, 0x7a2a9a, 0xd8862a, 0x1c8a9a };
                var post = Posts[VenueMenu.Hookah] = At(P(x, .95f, z + .12f), P(.66f, 1.6f, .5f), -10.4f, 180, "Nargile rafı");
                for (int k = 0; k < 3; k++)
                {
                    var set = Root(post.Spot, "Nargileler");
                    for (int i = 0; i < 2; i++)
                    {
                        var h = Group(set, "Nargile", P((k - 1) * .2f, (i == 0 ? .09f : .95f) - .95f, -.12f), 40);
                        VenueProps.Hookah(h, colors[k * 2 + i], false);
                    }
                    Weld(set, 0);
                    post.Stock.Add(set);
                }
                return;
            }
            int[] crates = { 0x2a3f8a, 0xc8322a, 0x2a7a3a };
            for (int i = 0; i < 3; i++)
            {
                var c = Group(core, "Kasa", P(x, .15f + i * .3f, z), i * 6 - 5);
                foreach (int s in new[] { -1, 1 }) { Soft(c, P(s * .22f, 0, 0), P(.02f, .28f, .36f), .006f, Finish(crates[i], .4f)); Soft(c, P(0, 0, s * .17f), P(.44f, .28f, .02f), .006f, Finish(crates[i], .4f)); }
                Box(c, P(0, -.12f, 0), P(.43f, .02f, .34f), crates[i]);
                for (int k = 0; k < 6; k++) VenueProps.Bottle(c, P(-.13f + k % 3 * .13f, -.11f, -.07f + k / 3 * .14f), 0x1c6a3a, 0xf4f4ee, 0xd8dce0);
            }
            StreetKit.Blocker(core, P(x, .45f, z), P(.5f, .9f, .4f));
        }

        void Washer(Vector3 at)
        {
            Soft(core, at + P(0, .46f, .012f), P(.56f, .78f, .05f), .012f, Finish(0xc4cad0, .75f, .5f));
            Soft(core, at + P(0, .78f, .042f), P(.50f, .10f, .012f), .004f, Finish(0x1a1b1f, .7f));
            for (int i = 0; i < 3; i++) Ball(core, at + P(-.18f + i * .05f, .78f, .05f), Vector3.one * .014f, i == 0 ? 0x4aff6a : 0x4a9aff, true);
            Put(core, "Kol", Tube(new[] { at + P(-.2f, .68f, .065f), at + P(.2f, .68f, .065f) }, .010f, 8), Finish(0xd8dce0, .85f, .6f));
        }

        void Generator()
        {
            var at = P(R - .42f, 0, -9.95f);
            Soft(core, at + P(0, .30f, 0), P(.52f, .40f, .70f), .03f, Finish(0xd8a020, .5f));
            foreach (int x in new[] { -1, 1 }) Put(core, "Kafes", Tube(Smooth(4, at + P(x * .29f, .03f, -.38f), at + P(x * .29f, .58f, -.38f), at + P(x * .29f, .58f, .38f), at + P(x * .29f, .03f, .38f)), .014f, 8), Finish(0x1c1c1e, .5f));
            for (int i = 0; i < 6; i++) Block(core, at + P(-.264f, .22f + i * .035f, .12f), P(.008f, .016f, .30f), Finish(0x1a1a1c, .4f), 0);
            Disc(core, at + P(0, .52f, -.16f), .09f, .05f, 0x1a1a1c);
            Box(core, at + P(-.264f, .36f, -.2f), P(.01f, .14f, .2f), 0xe8e4d8);
            StreetKit.Blocker(core, at + P(0, .3f, 0), P(.6f, .6f, .8f));
        }

        // Simit ve poğaça camekânı.
        void Showcase(Vector3 at)
        {
            var g = Group(core, "Camekân", at);
            var brass = Brass;
            Soft(g, P(0, .02f, 0), P(1.30f, .04f, .50f), .01f, Finish(0x4a2c18, .5f));
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Block(g, P(x * .635f, .23f, z * .235f), P(.018f, .42f, .018f), brass, 0);
            Soft(g, P(0, .44f, 0), P(1.31f, .02f, .51f), .006f, Finish(0x4a2c18, .5f));
            Block(g, P(0, .426f, .16f), P(1.2f, .010f, .03f), Shapes.Paint(0xffe8b8, true), 0);
            foreach (int s in new[] { -1, 1 })
            {
                bool simit = s < 0;
                int item = simit ? VenueMenu.Simit : VenueMenu.Pogaca;
                var post = Posts[item] = At(at + P(s * .32f, .24f, 0), P(.62f, .42f, .54f), -9.68f, 0, VenueMenu.All[item].Name);
                post.Stand = P(at.x + s * .32f, 0, -9.68f);
                Soft(g, P(s * .32f, .048f, 0), P(.58f, .012f, .42f), .004f, Finish(0xc4cad0, .8f, .5f));
                for (int c = 0; c < 3; c++)
                {
                    var set = Root(post.Spot, "Yığın", P((c - 1) * .18f, -.185f, 0));
                    for (int i = 0; i < (simit ? 8 : 6); i++)
                        if (simit) Put(set, "Simit", VenueProps.Simit, Finish(i % 2 == 0 ? 0xb8702c : 0xa8622a, .3f), P(0, i % 4 * .024f, i / 4 * .15f - .075f), i * 40);
                        else Put(set, "Poğaça", VenueProps.Bun, Finish(i % 2 == 0 ? 0xd8963c : 0xc88430, .5f), P(i % 2 * .085f - .04f, 0, i / 2 * .1f - .1f));
                    Weld(set, 0);
                    post.Stock.Add(set);
                }
                Box(g, P(s * .32f, .10f, .225f), P(.16f, .05f, .004f), 0xf6f0e0);
                StreetKit.Sign(g, simit ? "SİMİT" : "POĞAÇA", P(s * .32f, .10f, .229f), .028f, new Color(.45f, .18f, .08f), 180);
            }
            if (!Bootstrap.Current.glass) return;
            moving.Add(Block(g, P(0, .23f, .235f), P(1.25f, .4f, .006f), Bootstrap.Current.glass, 0));
            foreach (int s in new[] { -1, 1 }) moving.Add(Block(g, P(s * .635f, .23f, 0), P(.006f, .4f, .46f), Bootstrap.Current.glass, 0));
        }

        void Trays(Vector3 at)
        {
            var tray = TrayMesh;
            for (int i = 0; i < 6; i++) Put(core, "Tepsi", tray, Finish(i % 2 == 0 ? 0xc4cad0 : 0xb8bec4, .8f, .5f), at + P(0, i * .012f, 0));
            Put(core, "Peçetelik", Rounded(P(.11f, .09f, .05f), .012f), Finish(0xb8bec4, .8f, .5f), at + P(.26f, .045f, .1f));
            Soft(core, at + P(.26f, .085f, .1f), P(.10f, .05f, .03f), .006f, Finish(0xf8f6f0, .1f));
        }
        static Mesh trayMesh;
        internal static Mesh TrayMesh => trayMesh ? trayMesh : trayMesh = Turned(new Vector2(0, 5), new Vector2(150, 5), new Vector2(168, 22), new Vector2(172, 22), new Vector2(156, 0), new Vector2(0, 0));

        // Eski usul yazarkasa.
        void Register(Vector3 at)
        {
            var g = Group(core, "Kasa", at, 180); // tuşlar tezgâhın arkasına bakar
            var body = Finish(0x7a1c24, .6f);
            Soft(g, P(0, .06f, 0), P(.42f, .12f, .40f), .015f, Finish(0x3a2214, .5f));
            Soft(g, P(0, .062f, .195f), P(.38f, .08f, .02f), .006f, Finish(0x5a3820, .5f));
            Ball(g, P(0, .062f, .212f), P(.06f, .02f, .02f), 0xb98d45);
            Soft(g, P(0, .19f, -.03f), P(.38f, .16f, .30f), .03f, body);
            Soft(g, P(0, .33f, -.10f), P(.36f, .17f, .16f), .03f, body);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, P(0, .345f, -.10f + s * .078f), P(.28f, .085f, .012f), .005f, Finish(0x14161a, .8f));
                StreetKit.Sign(g, "0,00", P(0, .345f, -.10f + s * .088f), .05f, new Color(.4f, 1, .5f), s > 0 ? 180 : 0);
            }
            for (int i = 0; i < 12; i++) Disc(g, P(-.12f + i % 4 * .08f, .275f - i / 4 * .012f, .02f + i / 4 * .045f), .034f, .02f, i == 11 ? 0x2a8a3a : 0xf0e8d4);
            Till = At(at + P(0, .24f, 0), P(.5f, .5f, .56f), -9.68f, 0, "Kasa");
            Till.Stand = P(at.x, 0, -9.68f);
        }

        // Karatahta menü: tezgâhın üstünde tavandan sarkar; isimler ve fiyatlar canlıdır.
        void Board()
        {
            // Satılan kalem sayısına göre iki ya da üç sütun.
            var sold = new List<int>();
            for (int i = 0; i < VenueMenu.Count; i++) if (V.Sells(i)) sold.Add(i);
            int cols = sold.Count > 18 ? 3 : 2, rows = Mathf.CeilToInt(sold.Count / (float)cols);
            float wide = cols * 1.69f, step = Mathf.Min(.088f, .70f / Mathf.Max(1, rows - 1));
            var g = Group(core, "Menü levhası", P(BarRight - .10f - wide / 2 - .06f, 2.62f, -8.62f));
            foreach (int s in new[] { -1, 1 }) Line(g, P(s * (wide / 2 - .24f), .5f, .02f), P(s * (wide / 2 - .24f), High - 2.62f, .02f), .012f, 0xb98d45);
            Soft(g, P(0, 0, .02f), P(wide + .12f, 1.02f, .05f), .014f, Finish(0x4a2c18, .5f));
            Soft(g, P(0, 0, .034f), P(wide, .90f, .036f), .005f, Finish(0x1c2622, .15f));
            var chalk = new Color(.93f, .92f, .84f);
            StreetKit.Sign(g, "MENÜ", P(0, .375f, .055f), .095f, new Color(.98f, .82f, .45f), 180);
            foreach (int s in new[] { -1, 1 }) Line(g, P(s * .22f, .375f, .054f), P(s * (wide / 2 - .19f), .375f, .054f), .005f, 0xb8a060);
            for (int c = 1; c < cols; c++) Line(g, P(wide / 2 - c * 1.69f, .30f, .054f), P(wide / 2 - c * 1.69f, -.40f, .054f), .004f, 0x8a8470);
            int n = VenueMenu.Count;
            menuNames = new TextMesh[n];
            menuPrices = new TextMesh[n];
            for (int k = 0; k < sold.Count; k++)
            {
                // Levha +Z'ye bakar; bakanın solu +X'tir.
                int i = sold[k];
                float col = wide / 2 - .09f - k / rows * 1.69f, row = .245f - k % rows * step;
                var a = menuNames[i] = StreetKit.Sign(g, "", P(col, row, .055f), .062f, chalk, 180);
                a.anchor = TextAnchor.MiddleLeft;
                var b = menuPrices[i] = StreetKit.Sign(g, "", P(col - 1.5f, row, .055f), .062f, chalk, 180);
                b.anchor = TextAnchor.MiddleRight;
            }
            RefreshMenu();
        }

        /// <summary>Fiyat, menü ya da stok değişince levha, raflar ve göstergeler tazelenir.</summary>
        internal void RefreshMenu()
        {
            if (menuNames == null) return;
            for (int i = 0; i < menuNames.Length; i++)
            {
                if (!menuNames[i]) continue;
                bool on = V.OnMenu(i), have = V.Has(i);
                var c = on && have ? new Color(.93f, .92f, .84f) : new Color(.44f, .47f, .43f);
                menuNames[i].text = !V.Unlocked(i) ? "" : VenueMenu.All[i].Name;
                menuPrices[i].text = !V.Unlocked(i) ? "" : !on ? "yok" : have ? D.price[i].ToString() : "bitti";
                menuNames[i].color = menuPrices[i].color = c;
                var post = Posts[i];
                if (post == null) continue;
                int show = Mathf.Min(post.Stock.Count, Mathf.CeilToInt(D.stock[i] / 22f));
                for (int k = 0; k < post.Stock.Count; k++) if (post.Stock[k].gameObject.activeSelf != k < show) post.Stock[k].gameObject.SetActive(k < show);
            }
            int cups = Mathf.CeilToInt(D.pot * 8f / VenueMenu.PotCups);
            for (int i = 0; i < Cups.Length; i++) if (Cups[i].gameObject.activeSelf != i < cups) Cups[i].gameObject.SetActive(i < cups);
        }

        void Turning()
        {
            if (spit && !Dark) spit.Rotate(0, Time.deltaTime * 24, 0);
        }
    }
}
