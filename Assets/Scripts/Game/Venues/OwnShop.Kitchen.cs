using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kahvehanenin geniş mutfağı: ikinci arka tezgâh (kahvaltı, filtre kahve, portakal suyu, ızgara), taş fırın ve
    // ön tezgâhtaki tatlı vitrini.
    internal sealed partial class OwnShop
    {
        void Kitchen(Material dark)
        {
            const float Zb = -11.7f, Zf = -11.06f, X0 = 1.36f, X1 = 3.86f;
            StreetKit.Piece(core, P(X0, .08f, Zb), P(X1, BackTop - .04f, Zf - .03f), Finish(0xe4dcc8, .35f), 1, true, "İkinci tezgâh");
            StreetKit.Piece(core, P(X0, 0, Zb), P(X1, .08f, Zf - .08f), dark, 1, false, "Süpürgelik");
            StreetKit.Piece(core, P(X0 - .01f, BackTop - .04f, Zb), P(X1 + .01f, BackTop, Zf), Steel, 1.2f, true, "Çelik tezgâh");
            StreetKit.Piece(core, P(X0, BackTop, Zb), P(X1, BackTop + .55f, Zb + .014f), Cini, .8f, false, "Tezgâh arkası çini");
            for (int i = 0; i < 5; i++)
            {
                float w = (X1 - X0) / 5, c = X0 + w * (i + .5f);
                Soft(core, P(c, .49f, Zf - .025f), P(w - .02f, .76f, .024f), .008f, Finish(0xd8ceb4, .4f));
                Soft(core, P(c + (i % 2 == 0 ? .16f : -.16f), .76f, Zf - .006f), P(.016f, .12f, .02f), .007f, Brass);
            }
            const float Z = -11.38f;
            if (V.HasGear(VenueGear.Stove)) Platter(P(1.68f, BackTop, Z));
            else for (int i = 0; i < 3; i++) Jar(P(1.52f + i * .15f, BackTop, Z - .08f), new[] { 0xe8dcc0, 0xb86a2a, 0x8a3a20 }[i], .19f, null);
            if (V.HasGear(VenueGear.Brewer)) Brewer(P(2.27f, BackTop, Z));
            if (V.HasGear(VenueGear.Juicer)) Juicer(P(2.80f, BackTop, Z));
            if (V.HasGear(VenueGear.Grill)) Grill(P(3.42f, BackTop, Z));
            else
            {
                Soft(core, P(3.4f, BackTop + .02f, Z), P(.44f, .035f, .30f), .01f, Finish(0xb07a44, .3f));
                Box(core, P(3.44f, BackTop + .045f, Z), P(.24f, .012f, .034f), 0xc8d0d4).localEulerAngles = P(0, 24, 0);
            }
            if (V.HasGear(VenueGear.Oven)) Oven(P(4.86f, 0, -11.12f));
            else Sacks(4.86f);
            // Üst raf: ikinci tezgâhın üstünde kavanozlar ve bakır tencereler.
            var shelf = Finish(0x4a2c18, .5f);
            if (!V.HasGear(VenueGear.Grill))
            {
                StreetKit.Piece(core, P(X0, 1.766f, -11.7f), P(X1, 1.794f, -11.45f), shelf, 1, false, "Raf");
                for (int i = 0; i < 9; i++) Jar(P(X0 + .16f + i * .27f, 1.794f, -11.57f), new[] { 0x7a4a20, 0x3a5a2a, 0xc8a040, 0x8a2a2a }[i % 4], .16f, null);
            }
            if (V.HasGear(VenueGear.Sweets)) SweetCase(P(S + 5.5f, BarTop, (BarFront + BarBack) / 2));
        }

        // Kahvaltı tahtası: peynir, zeytin, bal ve ekmek sepeti.
        void Platter(Vector3 at)
        {
            Soft(core, at + P(0, .018f, 0), P(.50f, .03f, .34f), .01f, Finish(0x9a6a3c, .35f));
            VenueProps.Put(VenueMenu.Breakfast, 2, core, at + P(0, .034f, .03f), 180).localScale = Vector3.one * 1.05f;
            Jar(at + P(-.17f, .03f, -.12f), 0xd89020, .11f, "BAL");
            Jar(at + P(.17f, .03f, -.12f), 0x8a1c2c, .11f, null);
            Posts[VenueMenu.Breakfast] = At(at + P(0, .14f, 0), P(.52f, .3f, .5f), -10.4f, 180, "Kahvaltı tahtası");
        }

        void Brewer(Vector3 at)
        {
            var g = Group(core, "Kahve makinesi", at);
            var body = Finish(0x1c1d20, .6f);
            var steel = Finish(0xc4cad0, .82f, .55f);
            Soft(g, P(0, .03f, 0), P(.34f, .06f, .36f), .014f, body);
            Soft(g, P(0, .25f, -.12f), P(.34f, .46f, .12f), .02f, body);
            Soft(g, P(0, .44f, .0f), P(.34f, .13f, .34f), .02f, body);
            Soft(g, P(0, .47f, .172f), P(.30f, .05f, .008f), .003f, steel);
            for (int i = 0; i < 3; i++) Ball(g, P(-.10f + i * .04f, .425f, .172f), Vector3.one * .013f, i == 0 ? 0x4aff6a : 0xffb040, true);
            Put(g, "Filtre", Turned(new Vector2(0, 90), new Vector2(76, 90), new Vector2(50, 0), new Vector2(0, 0)), steel, P(0, .29f, .04f));
            Put(g, "Sürahi", Turned(new Vector2(0, 190), new Vector2(52, 190), new Vector2(50, 176), new Vector2(76, 110), new Vector2(82, 50), new Vector2(70, 6), new Vector2(0, 0)), DecorKit.CupMaterial(), P(0, .062f, .05f));
            Put(g, "Kahve", Turned(new Vector2(0, 118), new Vector2(68, 116), new Vector2(76, 50), new Vector2(66, 9), new Vector2(0, 6)), Finish(0x2a140a, .8f), P(0, .064f, .05f));
            Put(g, "Kulp", Tube(Smooth(5, P(.05f, .24f, .06f), P(.13f, .24f, .08f), P(.135f, .13f, .08f), P(.075f, .10f, .06f)), .010f, 7), body);
            Steamless(g, P(0, .55f, 0));
            Posts[VenueMenu.Filter] = At(at + P(0, .26f, .03f), P(.40f, .54f, .5f), -10.4f, 180, "Kahve makinesi");
        }
        // Makinenin üstünde ısınan iki kupa.
        void Steamless(Transform g, Vector3 at)
        {
            foreach (int s in new[] { -1, 1 }) Put(g, "Kupa", cupMesh = cupMesh ? cupMesh : Turned(new Vector2(0, 50), new Vector2(31, 50), new Vector2(29, 34), new Vector2(24, 14), new Vector2(15, 3), new Vector2(0, 3)), Finish(s < 0 ? 0xf4f0e6 : 0x2a6a8a, .8f), at + P(s * .08f, -.045f, 0)).localScale = Vector3.one * 1.25f;
        }

        void Juicer(Vector3 at)
        {
            var g = Group(core, "Portakal sıkacağı", at);
            var steel = Finish(0xc4cad0, .82f, .55f);
            Soft(g, P(0, .025f, 0), P(.30f, .05f, .32f), .012f, steel);
            Soft(g, P(0, .30f, -.09f), P(.07f, .54f, .07f), .014f, steel);
            Put(g, "Hazne", Turned(new Vector2(0, 86), new Vector2(84, 86), new Vector2(78, 50), new Vector2(34, 8), new Vector2(0, 0)), steel, P(0, .23f, .03f));
            Put(g, "Baskı", Turned(new Vector2(0, 80), new Vector2(20, 80), new Vector2(70, 48), new Vector2(74, 0), new Vector2(0, 0)), steel, P(0, .39f, .03f));
            Put(g, "Kol", Tube(Smooth(4, P(0, .56f, -.09f), P(.10f, .60f, .02f), P(.13f, .54f, .18f)), .012f, 8), Finish(0x1c1c1e, .5f));
            Ball(g, P(.13f, .54f, .185f), Vector3.one * .04f, 0xb01c24);
            Put(g, "Bardak", DecorKit.VaseMesh, DecorKit.CupMaterial(), P(0, .05f, .06f)).localScale = P(1, .9f, 1);
            // Yanında portakallar.
            for (int i = 0; i < 9; i++) Ball(core, at + P(-.08f + i % 3 * .075f, .04f + i / 5 * .06f, .20f + (i / 3 - 1) * .02f + .02f), Vector3.one * .074f, i % 2 == 0 ? 0xf08a1c : 0xf59a2c);
            Posts[VenueMenu.Orange] = At(at + P(0, .30f, .03f), P(.40f, .6f, .5f), -10.4f, 180, "Portakal sıkacağı");
        }

        void Grill(Vector3 at)
        {
            var g = Group(core, "Izgara", at);
            var steel = Finish(0xb8bec4, .78f, .55f);
            var iron = Finish(0x232326, .4f, .3f);
            Soft(g, P(0, .08f, 0), P(.78f, .16f, .48f), .016f, steel);
            Box(g, P(0, .162f, 0), P(.70f, .010f, .40f), 0x16100c);
            for (int i = 0; i < 26; i++) Ball(g, P(-.32f + i % 9 * .08f, .160f, -.15f + i / 9 * .15f + i % 2 * .02f), P(.075f, .035f, .075f), i % 3 == 0 ? 0xff6a24 : 0x2a201c, i % 3 == 0);
            for (int i = 0; i < 17; i++) Block3(g, P(-.33f + i * .041f, .196f, 0), P(.010f, .010f, .42f), iron);
            foreach (int s in new[] { -1, 1 }) Block3(g, P(0, .194f, s * .21f), P(.72f, .014f, .014f), iron);
            for (int i = 0; i < 8; i++) Soft(g, P(-.26f + i % 4 * .115f, .215f, -.08f + i / 4 * .15f), P(.075f, .032f, .11f), .014f, Finish(i % 3 == 0 ? 0x5a2c14 : 0x7a4020, .4f)).localEulerAngles = P(0, 8 - i * 3, 0);
            for (int i = 0; i < 3; i++) { Disc(g, P(.24f, .21f, -.12f + i * .11f), .07f, .022f, 0xc8302a); }
            Put(g, "Maşa", Tube(new[] { P(.30f, .22f, .06f), P(.40f, .19f, .26f) }, .008f, 6), steel);
            Put(g, "Davlumbaz", Hood(), steel, P(0, .92f, -.05f));
            moving.Add(Lamp(g, P(0, .35f, .25f), .8f, new Color(1, .42f, .16f), 1.8f).transform);
            var smoke = HouseVices.Smoke(core, at + P(0, .30f, 0), 5);
            moving.Add(smoke.transform);
            Posts[VenueMenu.Kofte] = At(at + P(0, .24f, .02f), P(.80f, .44f, .5f), -10.4f, 180, "Izgara");
        }

        // Kubbeli taş fırın: kemerli ağzı, içinde odun ateşi, yanında kürek.
        void Oven(Vector3 at)
        {
            var g = Group(core, "Taş fırın", at);
            var stone = Finish(0xc8b898, .15f);
            const float W = 1.62f, D = 1.06f, Sill = .98f;
            StreetKit.Piece(g, P(-W / 2, 0, -D / 2 - .05f), P(W / 2, Sill, D / 2), StreetKit.Brick, 1.4f, true, "Fırın gövdesi");
            StreetKit.Piece(g, P(-W / 2 - .04f, Sill, -D / 2 - .05f), P(W / 2 + .04f, Sill + .07f, D / 2 + .16f), Marble, 1.7f, true, "Fırın tezgâhı");
            // Ağız: tuğla kemer, arkasında karanlık oyuk ve ateş.
            const float My = Sill + .07f, Mw = .40f;
            var face = new List<Vector2>();
            float top = Sill + 1.18f;
            face.Add(new(W / 2, My)); face.Add(new(W / 2, My + .50f));
            for (int i = 1; i < 14; i++) { float t = Mathf.PI * i / 14; face.Add(new(Mathf.Cos(t) * W / 2, My + .50f + Mathf.Sin(t) * (top - My - .50f))); }
            face.Add(new(-W / 2, My + .50f)); face.Add(new(-W / 2, My)); face.Add(new(-Mw, My));
            for (int i = 0; i <= 10; i++) { float t = Mathf.PI * i / 10; face.Add(new(-Mathf.Cos(t) * Mw, My + .16f + Mathf.Sin(t) * .30f)); }
            face.Add(new(Mw, My));
            // Prism yatay düzlemdedir; ayağa kaldırılır.
            var front = Put(g, "Fırın yüzü", Prism(face, D * .92f, 1.2f), Finish(0xd8c8a8, .12f), P(0, 0, D / 2 - .02f));
            front.localRotation = Quaternion.Euler(-90, 0, 0);
            for (int i = 0; i <= 10; i++)
            {
                float t = Mathf.PI * i / 10;
                var b = Soft(g, P(-Mathf.Cos(t) * (Mw + .06f), My + .16f + Mathf.Sin(t) * .36f, D / 2 - .01f), P(.115f, .075f, .07f), .01f, Finish(i % 2 == 0 ? 0xa4543c : 0x8a4430, .15f));
                b.localEulerAngles = P(0, 0, -t * Mathf.Rad2Deg);
            }
            Box(g, P(0, My + .24f, -.12f), P(Mw * 2 + .06f, .60f, .5f), 0x100a08);
            for (int i = 0; i < 7; i++) { var log = Disc(g, P(-.22f + i * .07f, My + .05f + i % 3 * .035f, .17f - i % 2 * .03f), .05f, .26f, i % 2 == 0 ? 0x2a1a10 : 0x4a2c18); log.localEulerAngles = P(82, i * 23, 0); }
            for (int i = 0; i < 9; i++) Ball(g, P(-.24f + i * .06f, My + .09f + (i * 7 % 4) * .03f, .19f), P(.07f, .15f + (i * 5 % 3) * .05f, .05f), i % 3 == 0 ? 0xffd060 : i % 3 == 1 ? 0xff8a24 : 0xff5a14, true);
            var fire = Lamp(g, P(0, My + .3f, D / 2 + .35f), 1.9f, new Color(1, .50f, .20f), 3.4f);
            moving.Add(fire.transform);
            // Baca ve üstünde çini kuşak.
            StreetKit.Piece(g, P(-.24f, top - .1f, -D / 2), P(.24f, High, -D / 2 + .42f), stone, 1, false, "Baca");
            Soft(g, P(0, top + .0f, .1f), P(.5f, .06f, .3f), .012f, stone);
            var put = Group(g, "Kürek", P(W / 2 + .10f, 0, D / 2 - .05f), 0);
            Put(put, "Sap", Tube(new[] { P(0, .02f, 0), P(.02f, 1.62f, -.10f) }, .014f, 7), Finish(0xb08850, .3f));
            Soft(put, P(.022f, 1.80f, -.115f), P(.24f, .36f, .016f), .007f, Finish(0xb08850, .3f)).localEulerAngles = P(-4, 0, 0);
            // Tezgâhın üstünde sırasını bekleyenler: pide, künefe, lahmacun.
            int[] items = { VenueMenu.Pide, VenueMenu.Kunefe, VenueMenu.Lahmacun };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * .52f;
                VenueProps.Put(items[i], 2, g, P(x, My, D / 2 + .02f), 180);
                Posts[items[i]] = At(at + P(x, My + .22f, D / 2 + .02f), P(.50f, .50f, .5f), -10.05f, 180, VenueMenu.All[items[i]].Name);
            }
        }

        // Fırın yokken köşede un çuvalları ve sebze kasaları.
        void Sacks(float x)
        {
            for (int i = 0; i < 3; i++)
            {
                var s = Group(core, "Çuval", P(x - .45f + i * .46f, 0, -11.34f + i % 2 * .08f), i * 17 - 10);
                Soft(s, P(0, .34f, 0), P(.42f, .68f, .34f), .13f, Finish(0xd8c8a4, .05f));
                Soft(s, P(0, .70f, 0), P(.18f, .10f, .16f), .05f, Finish(0xc8b48c, .05f));
                StreetKit.Sign(s, i == 1 ? "ŞEKER" : "UN", P(0, .38f, .176f), .09f, new Color(.55f, .12f, .10f), 180);
            }
            StreetKit.Blocker(core, P(x, .4f, -11.32f), P(1.5f, .8f, .5f));
        }

        // Tatlı vitrini: baklava tepsisi ve sütlaç güveçleri, ışıklı cam altında.
        void SweetCase(Vector3 at)
        {
            var g = Group(core, "Tatlı vitrini", at);
            var frame = Finish(0x2a1a10, .5f);
            Soft(g, P(0, .02f, 0), P(1.34f, .04f, .50f), .01f, frame);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Block(g, P(x * .655f, .25f, z * .235f), P(.018f, .46f, .018f), Brass, 0);
            Soft(g, P(0, .48f, 0), P(1.35f, .022f, .51f), .006f, frame);
            Block(g, P(0, .465f, .16f), P(1.24f, .010f, .03f), Shapes.Paint(0xfff2d8, true), 0);
            foreach (int s in new[] { -1, 1 })
            {
                bool sweet = s < 0;
                int item = sweet ? VenueMenu.Baklava : VenueMenu.Sutlac;
                var post = Posts[item] = At(at + P(s * .33f, .26f, 0), P(.64f, .46f, .54f), -9.68f, 0, VenueMenu.All[item].Name);
                Soft(g, P(s * .33f, .048f, 0), P(.60f, .012f, .42f), .004f, Finish(0xc4cad0, .8f, .5f));
                for (int c = 0; c < 3; c++)
                {
                    var set = Root(post.Spot, "Tatlılar", P((c - 1) * .19f, -.205f, 0));
                    if (sweet)
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            var p = P(i % 2 * .078f - .04f, i / 8 * .034f, -.14f + i % 8 / 2 * .092f);
                            Soft(set, p + P(0, .016f, 0), P(.062f, .030f, .076f), .006f, Finish(i % 2 == 0 ? 0xc8842c : 0xb8721e, .7f)).localEulerAngles = P(0, 14, 0);
                            Ball(set, p + P(0, .032f, 0), P(.026f, .010f, .030f), 0x7aa03a);
                        }
                    }
                    else for (int i = 0; i < 6; i++) VenueProps.Put(VenueMenu.Sutlac, 2, set, P(i % 2 * .088f - .044f, i / 4 * .062f, -.10f + i % 4 / 2 * .15f)).localScale = Vector3.one * .62f;
                    Weld(set, 0);
                    post.Stock.Add(set);
                }
                Box(g, P(s * .33f, .10f, .230f), P(.20f, .05f, .004f), 0xf6f0e0);
                StreetKit.Sign(g, sweet ? "BAKLAVA" : "SÜTLAÇ", P(s * .33f, .10f, .234f), .026f, new Color(.45f, .18f, .08f), 180);
            }
            if (!Bootstrap.Current.glass) return;
            moving.Add(Block(g, P(0, .25f, .235f), P(1.29f, .44f, .006f), Bootstrap.Current.glass, 0));
            foreach (int s in new[] { -1, 1 }) moving.Add(Block(g, P(s * .655f, .25f, 0), P(.006f, .44f, .46f), Bootstrap.Current.glass, 0));
        }
    }
}
