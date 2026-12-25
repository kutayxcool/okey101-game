using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Yangın Kulesi: meydanın kuzey kenarında, içindeki beş kol merdivenle çıkılan taş kule. Tepesinden Boğaz görünür; dürbünü ve çalınan çanı vardır.
    internal static partial class CityHill
    {
        internal const float TowerX = -5.9f, TowerZ = 13.8f, Deck = 8.75f;
        const float In = 2.7f, Core = 1.35f, Lap = 2.025f, Flight = 1.75f;

        static void Tower(Transform s, Transform night, Transform lit, Transform live)
        {
            var at = P(TowerX, Top + Walk, TowerZ);
            var g = Group(s, "Yangın Kulesi", at);
            Material outside = Plaster(0xd8c8a6), inside = Plaster(0xefe4cc), trim = Finish(0x8c2f26, .4f), marble = Finish(0xe9e2d2, .4f);

            // Dört duvar: dışı taş, içi açık sıva. Boşlukların hepsi duvarın ortasındadır.
            void Wall4(float yaw, float half, params (float y0, float y1)[] holes)
            {
                var w = Group(g, "Kule duvarı", default, yaw);
                bool wide = yaw % 180 == 0;
                float o = wide ? 3 : 2.84f, i = 2.7f;
                void Piece(float x0, float x1, float y0, float y1, bool skin = true)
                {
                    float a = x0 <= -i ? -o : x0, b = x1 >= i ? o : x1;
                    if (y1 - y0 < .01f) return;
                    Slab(w, P((a + b) / 2, (y0 + y1) / 2, 2.92f), P(b - a, y1 - y0, .16f), outside, 2.4f, true, "Kule taşı");
                    if (skin) Slab(w, P((x0 + x1) / 2, (y0 + y1) / 2, 2.77f), P(x1 - x0, y1 - y0, .14f), inside, 2.4f, true, "Kule sıvası");
                }
                Piece(-i, -half, 0, Deck - .15f);
                Piece(half, i, 0, Deck - .15f);
                Piece(-i, i, -4.4f, 0, false);
                float y = 0;
                foreach (var (y0, y1) in holes) { Piece(-half, half, y, y0); y = y1; }
                Piece(-half, half, y, Deck - .15f);
                foreach (var (y0, y1) in holes)
                {
                    float m = (y0 + y1) / 2, h = y1 - y0;
                    foreach (int k in new[] { -1, 1 }) Soft(w, P(k * (half + .03f), m, 2.86f), P(.12f, h + .16f, .42f), .02f, trim);
                    Soft(w, P(0, y1 + .03f, 2.86f), P(half * 2 + .24f, .12f, .44f), .02f, trim);
                    if (y0 <= 0) continue;
                    Soft(w, P(0, y0 - .02f, 2.92f), P(half * 2 + .34f, .10f, .52f), .02f, marble);
                    Block(w, P(0, m, 2.86f), P(half * 2, h, .02f), Bootstrap.Current.glass, 0x9fc4d4);
                    Box(w, P(0, m, 2.86f), P(.045f, h, .05f), 0x8c2f26);
                    Box(w, P(0, m, 2.86f), P(half * 2, .045f, .05f), 0x8c2f26);
                    Blocker(w, P(0, m, 2.86f), P(half * 2, h, .1f));
                }
            }
            Wall4(180, .7f, (0, 2.3f), (7.0f, 8.1f));
            Wall4(0, .45f, (3.6f, 4.9f), (6.5f, 7.6f));
            Wall4(90, .45f, (1.6f, 2.8f), (5.5f, 6.8f));
            Wall4(270, .45f, (1.7f, 3.0f), (5.0f, 6.2f));
            // Kat kuşakları ve köşe taşları.
            foreach (float y in new[] { 3.25f, 6.55f })
                foreach (int k in new[] { 0, 90, 180, 270 })
                {
                    var w = Group(g, "Kuşak", P(0, y + (k % 180 == 0 ? 0 : -.004f), 0), k);
                    foreach (int e in new[] { -1, 1 }) Soft(w, P(e * 1.86f, 0, 3.02f), P(2.42f, .16f, .14f), .02f, trim);
                }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                for (int i = -5; i < 14; i++) Soft(g, P(x * 2.86f, .31f + i * .62f, z * 2.86f), P(i % 2 == 0 ? .46f : .36f, .56f, i % 2 == 0 ? .36f : .46f), .03f, marble);
            Soft(g, P(0, 2.78f, -3.05f), P(2.5f, .46f, .07f), .02f, Finish(0x1c4a8a, .5f));
            Sign(g, "YANGIN KULESİ", P(0, 2.78f, -3.095f), .25f, Color.white, 0);
            foreach (int k in new[] { -1, 1 }) { Disc(g, P(k * 1.25f, .27f, -3.34f), .46f, .54f, 0xb8553a); Ball(g, P(k * 1.25f, .76f, -3.34f), P(.62f, .6f, .62f), 0x4a7a3c); Blocker(g, P(k * 1.25f, .5f, -3.34f), P(.44f, 1, .44f)); }

            // İçerisi: döşeme, orta ayak, beş kol merdiven ve sahanlıklar.
            Slab(g, P(0, -.09f, 0), P(5.4f, .2f, 5.4f), Setts4, 1.6f, true, "Kule zemini");
            Slab(g, P(0, (Deck - .15f) / 2, 0), P(Core * 2, Deck - .15f, Core * 2), inside, 2.4f, true, "Orta ayak");
            float pitch = Mathf.Atan2(Flight, Core * 2) * Mathf.Rad2Deg, run = new Vector2(Flight, Core * 2).magnitude;
            for (int k = 0; k < 5; k++)
            {
                // Kollar batı, kuzey, doğu, güney, batı diye döner; yerel +Z yukarı çıkar.
                float yaw = k % 4 * 90, foot = k * Flight;
                var f = Group(g, "Merdiven kolu", Quaternion.Euler(0, yaw, 0) * P(-Lap, 0, 0) + P(0, foot, 0), yaw);
                var ramp = Slab(f, P(0, Flight / 2, 0) + Quaternion.Euler(-pitch, 0, 0) * P(0, -.08f, 0), P(Core, .16f, run + .06f), Dark, 1.6f, true, "Kol");
                ramp.localRotation = Quaternion.Euler(-pitch, 0, 0);
                for (int i = 0; i < 10; i++)
                {
                    float y = Flight * (i + .7f) / 10, z = Core * (-1 + (i + .5f) / 5);
                    Block(f, P(0, y - .06f, z), P(Core - .02f, .12f, .30f), Planks4, 0x8a5a32);
                }
                if (k < 4) Slab(f, P(0, Flight - .08f, Lap), P(Core, .16f, Core), Planks4, 1.2f, true, "Sahanlık");
                // Duvar tarafındaki küpeşte.
                Line(f, P(-.60f, .95f, -Core), P(-.60f, .95f + Flight, Core), .06f, 0x8c2f26);
                foreach (float z in new[] { -1f, 0, 1f }) Line(f, P(-.60f, .95f + Flight * (z + Core) / (2 * Core), z), P(-.69f, .88f + Flight * (z + Core) / (2 * Core), z), .03f, 0xc89a3c);
            }
            Lamp(lit, at + P(-Lap, 3.0f, -Lap), 2.6f, Rgb(0xffd9a0), 6);
            Lamp(lit, at + P(Lap, 7.6f, Lap), 2.6f, Rgb(0xffd9a0), 6);
            foreach (var p in new[] { P(-2.62f, 3.0f, -2.62f), P(2.62f, 7.6f, 2.62f) }) Ball(g, p, Vector3.one * .24f, 0xffe6b8, true);

            // Seyir katı: merdivenin geldiği yer açıktır.
            var deck = Group(g, "Seyir katı", P(0, Deck, 0));
            foreach (var (x0, x1, z0, z1) in new[] { (-3.4f, 3.4f, 1.35f, 3.4f), (-1.35f, 3.4f, -1.35f, 1.35f), (-.6f, 3.4f, -2.7f, -1.35f), (-3.4f, 3.4f, -3.4f, -2.7f), (-3.4f, -2.7f, -2.7f, 1.35f) })
                Slab(deck, P((x0 + x1) / 2, -.075f, (z0 + z1) / 2), P(x1 - x0, .15f, z1 - z0), Planks4, 1.4f, true, "Kule döşemesi");
            for (int k = 0; k < 4; k++)
            {
                var e = Group(deck, "Korkuluk", default, k * 90);
                Soft(e, P(0, -.10f, 3.38f), P(6.9f, .22f, .16f), .03f, trim);
                Slab(e, P(0, .46f, 3.26f), P(k % 2 == 0 ? 6.64f : 6.4f, .92f, .12f), outside, 2.4f, true, "Kule korkuluğu");
                Soft(e, P(0, .96f, 3.26f), P(k % 2 == 0 ? 6.76f : 6.38f, .09f, .26f), .02f, marble);
                Blocker(e, P(0, 1.3f, 3.32f), P(6.8f, 2.6f, .1f));
                for (int i = 0; i < 9; i++) Box(e, P(-2.8f + i * .7f, -.32f, 3.12f), P(.12f, .26f, .42f), 0x8c2f26);
                foreach (float x in new[] { -3.26f, -1.09f, 1.09f }) { Disc(deck, e.localRotation * P(x, 1.85f, 3.26f), .14f, 1.8f, 0x8c2f26); Ball(deck, e.localRotation * P(x, 2.62f, 3.26f), Vector3.one * .22f, 0xc89a3c); }
                Soft(e, P(0, 2.74f, 3.26f), P(6.7f, .16f, .18f), .02f, trim);
            }
            void Rail(Vector3 a, Vector3 b)
            {
                foreach (var p in new[] { a, b }) { Disc(deck, p + P(0, .5f, 0), .09f, 1, 0x4a2a18); Ball(deck, p + P(0, 1.03f, 0), Vector3.one * .13f, 0xc89a3c); }
                foreach (float y in new[] { .35f, .66f, .95f }) Line(deck, a + P(0, y, 0), b + P(0, y, 0), y > .9f ? .06f : .035f, 0x4a2a18);
                Blocker(deck, (a + b) / 2 + P(0, .6f, 0), P(Mathf.Max(.08f, Mathf.Abs(b.x - a.x)), 1.2f, Mathf.Max(.08f, Mathf.Abs(b.z - a.z))));
            }
            Rail(P(-1.30f, 0, -1.30f), P(-1.30f, 0, 1.30f));
            Rail(P(-1.30f, 0, -1.30f), P(-.55f, 0, -1.30f));
            Rail(P(-.55f, 0, -1.30f), P(-.55f, 0, -3.1f));
            // Çatı: kiremitli piramit, altında tahta tavan, tepesinde alem.
            Slab(deck, P(0, 2.90f, 0), P(7.7f, .12f, 7.7f), Planks4, 1.4f, false, "Kule tavanı");
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0, k * 90, 0);
                int n = v.Count;
                v.AddRange(new[] { q * P(-3.95f, 2.95f, 3.95f), q * P(3.95f, 2.95f, 3.95f), P(0, 6.3f, 0) });
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(4.4f, 0), new Vector2(2.2f, 2.9f) });
                t.AddRange(new[] { n, n + 1, n + 2 });
            }
            Sheet(deck, "Kule çatısı", v, uv, t, CityHomes.Tiles(0xc4532f, 0x9c3a22));
            for (int k = 0; k < 4; k++) Soft(deck, Quaternion.Euler(0, k * 90, 0) * P(0, 2.92f, 3.9f), k % 2 == 0 ? P(7.95f, .16f, .14f) : P(.14f, .16f, 7.95f), .02f, trim);
            Ball(deck, P(0, 6.4f, 0), Vector3.one * .46f, 0xc89a3c); Ball(deck, P(0, 6.78f, 0), Vector3.one * .30f, 0xc89a3c); Line(deck, P(0, 6.8f, 0), P(0, 7.8f, 0), .06f, 0xc89a3c);
            Lamp(night, at + P(0, Deck + 2.4f, 0), 4.5f, Rgb(0xffcf8a), 9);

            // Çan ve dürbün.
            Line(deck, P(.5f, 2.84f, .3f), P(.5f, 2.45f, .3f), .06f, 0x26302e);
            Put(deck, "Yangın çanı", Lathe(new(60, 520), new(130, 500), new(170, 420), new(190, 240), new(240, 90), new(320, 20), new(330, 0), new(300, 0), new(280, 30)), Brass, P(.5f, 1.95f, .3f));
            Ball(deck, P(.5f, 1.93f, .3f), Vector3.one * .13f, 0x3a3228);
            Line(deck, P(.5f, 1.93f, .3f), P(.5f, 1.35f, .3f), .025f, 0xd8c8a0);
            CityQuay.Telescope(deck, P(1.7f, 0, 2.62f), 180);
            CityScope.Attach(live, at + P(1.7f, Deck, 2.62f));
            var bell = Group(live, "Yangın çanı", at + P(.5f, Deck + 1.75f, .3f));
            var box = bell.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = P(.75f, 1.1f, .75f);
            var act = bell.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Yangın çanını çal";
            float rung = -9;
            act.Available = () => Time.time > rung + 1.2f;
            act.Use = () =>
            {
                rung = Time.time;
                if (!KiraathanePeople.Quiet) AudioSource.PlayClipAtPoint(CitySounds.FireBell, bell.position, KiraathanePeople.Volume);
            };
        }

        static Material Planks4 => Planks;
        static Material Setts4 => Meydan.Setts;
    }
}
