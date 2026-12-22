using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Beylerbeyi'nin süsleri, lambaları ve insanları.
    internal static partial class Beylerbeyi
    {
        // ---------- Süsler ----------

        static void Comforts(Transform k, Transform live, System.Random r)
        {
            // Çini soba: dökme kaide, çini gövde, pirinç kuşaklar, mika pencereli kapak.
            var s = Group(k, "Çini soba", P(10.3f, 0, 5.1f), 180);
            var iron = Finish(0x202224, .4f, .2f);
            Block(s, P(0, .012f, 0), P(1.15f, .02f, 1.15f), Brass, 0xb98d45);
            foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) Ball(s, P(x * .27f, .08f, z * .27f), P(.12f, .16f, .12f), 0x202224);
            Block(s, P(0, .2f, 0), P(.78f, .12f, .78f), iron, 0x202224);
            Slab(s, P(0, .82f, 0), P(.68f, 1.12f, .68f), Cini, .34f, false, "Çini gövde");
            foreach (float y in new[] { .275f, .84f, 1.37f }) Block(s, P(0, y, 0), P(.71f, .03f, .71f), Brass, 0xb98d45);
            Block(s, P(0, 1.42f, 0), P(.8f, .07f, .8f), iron, 0x202224);
            Slab(s, P(0, 1.62f, 0), P(.5f, .34f, .5f), Cini, .25f, false, "Çini tepelik");
            Block(s, P(0, 1.81f, 0), P(.58f, .05f, .58f), Brass, 0xb98d45);
            Block(s, P(0, .56f, .35f), P(.36f, .4f, .035f), iron, 0x202224);
            Box(s, P(0, .57f, .37f), P(.26f, .26f, .01f), 0xff8a2c, true);
            Box(s, P(0, .5f, .374f), P(.26f, .1f, .006f), 0xffc45a, true);
            for (int i = -2; i <= 2; i++) Box(s, P(i * .055f, .57f, .38f), P(.014f, .28f, .014f), 0x202224);
            Ball(s, P(.15f, .56f, .385f), Vector3.one * .04f, 0xb98d45);
            Block(s, P(0, .31f, .355f), P(.3f, .08f, .03f), iron, 0x202224);
            Disc(s, P(0, 2.62f, 0), .15f, 1.62f, 0x26282a);
            foreach (float y in new[] { 1.86f, 2.6f, 3.44f }) Disc(s, P(0, y, 0), y > 3.4f ? .34f : .18f, .04f, 0xb98d45);
            Kettle(s, P(0, 1.455f, .02f), true);
            s.Find("Çaydanlık").localPosition = P(-.3f, 1.455f, .26f);
            s.Find("Çaydanlık").localScale = Vector3.one * .7f;
            Blocker(s, P(0, .9f, 0), P(.85f, 1.8f, .85f));
            var fire = Lamp(live, P(10.3f, .75f, 4.0f), 1.25f, new Color(1, .52f, .2f), 4);
            fire.gameObject.AddComponent<Kiraathane.Fire>();
            for (int i = 0; i < 7; i++) Disc(k, P(11.05f + i % 4 * .1f - i / 4 * -.05f, .06f + i / 4 * .09f, 5.2f), .09f, .44f, i % 2 == 0 ? 0x6a4a2a : 0x7d5c38).localEulerAngles = P(90, 0, 0);
            Block(k, P(11.2f, .02f, 5.2f), P(.6f, .03f, .56f), iron, 0x202224);

            Aquarium(k, live, P(17.52f, 0, 5.25f), r);
            NewspaperRack(k, live, P(2.02f, 0, 8.9f), r);

            // Radyo rafı, sarkaçlı duvar saati, portmanto.
            var shelf = Group(k, "Radyo", P(17.8f, 1.52f, 9.4f), -90);
            Block(shelf, P(0, 0, .05f), P(.72f, .035f, .32f), Finish(Walnut, .4f), Walnut);
            foreach (int e in new[] { -1, 1 }) Block(shelf, P(e * .26f, -.1f, .02f), P(.03f, .18f, .2f), Brass, 0xb98d45);
            Block(shelf, P(0, .19f, .06f), P(.56f, .34f, .24f), Finish(0x6b3a1e, .6f), 0x6b3a1e);
            Box(shelf, P(-.09f, .2f, .182f), P(.32f, .24f, .006f), 0xc9b48c);
            for (int i = 0; i < 7; i++) Box(shelf, P(-.22f + i * .043f, .2f, .186f), P(.006f, .24f, .004f), 0x8a7348);
            Box(shelf, P(.17f, .25f, .182f), P(.14f, .1f, .006f), 0xffdf9a, true);
            foreach (float x in new[] { .13f, .21f }) Disc(shelf, P(x, .12f, .19f), .045f, .02f, 0x2a1a10).localEulerAngles = P(90, 0, 0);
            var clock = Group(k, "Duvar saati", P(17.96f, 2.35f, 11.0f), -90);
            Block(clock, P(0, 0, .06f), P(.36f, .92f, .12f), Finish(Walnut, .5f), Walnut);
            Block(clock, P(0, .5f, .06f), P(.44f, .1f, .16f), Finish(Walnut, .5f), Walnut);
            Disc(clock, P(0, .2f, .125f), .28f, .01f, 0xf4efe0).localEulerAngles = P(90, 0, 0);
            Disc(clock, P(0, .2f, .122f), .32f, .01f, 0xb98d45).localEulerAngles = P(90, 0, 0);
            Box(clock, P(0, -.2f, .121f), P(.22f, .36f, .004f), 0x2a1a12);
            live.gameObject.AddComponent<WallClock>().Init(live, k, clock);
            var rack = Group(k, "Portmanto", P(4.6f, 0, .75f), 0);
            Disc(rack, P(0, .03f, 0), .46f, .05f, Walnut);
            Put(rack, "Direk", Turned(new Vector2(0, 1850), new Vector2(30, 1830), new Vector2(18, 1780), new Vector2(26, 1200), new Vector2(18, 700), new Vector2(32, 300), new Vector2(26, 50)), Finish(Walnut, .45f));
            for (int i = 0; i < 6; i++)
                Put(rack, "Askı", Tube(PlaceKit.Smooth(4, P(0, 1.6f, .02f), P(0, 1.62f, .16f), P(0, 1.74f, .22f)), .012f, 6), Finish(Walnut, .45f), default, i * 60);
            foreach (var (yaw, color) in new[] { (20, 0x2b3440), (150, 0x6a4a34), (260, 0x4a5548) })
            {
                var coat = Group(rack, "Palto", Quaternion.Euler(0, yaw, 0) * P(0, 1.22f, .19f), yaw);
                Ball(coat, P(0, .32f, 0), P(.4f, .2f, .14f), color);
                Block(coat, P(0, -.04f, 0), P(.4f, .72f, .1f), Finish(color, .05f), color);
                foreach (int e in new[] { -1, 1 }) Line(coat, P(e * .2f, .3f, .01f), P(e * .24f, -.26f, .03f), .1f, color);
            }
            Ball(rack, P(0, 1.88f, .02f), P(.24f, .1f, .27f), 0x3a3530); // kasket
            Blocker(rack, P(0, .9f, 0), P(.5f, 1.8f, .5f));

            // Duvarlar: resimler, dümen, can simidi, tekne maketi rafı, çapraz kürekler.
            var frames = new (Vector3 at, float yaw, float w, float h, int art)[]
            {
                (P(1.7f, 2.05f, 6.6f), 90, 1.05f, .7f, 0), (P(1.7f, 2.1f, 8.0f), 90, .62f, .8f, 1), (P(1.7f, 2.05f, 10.4f), 90, .9f, .62f, 2),
                (P(4.1f, 1.95f, 3.0f), 90, .95f, .64f, 3), (P(4.1f, 2.05f, 4.5f), 90, .6f, .78f, 1), (P(18, 2.05f, 7.4f), -90, 1.15f, .76f, 2), (P(3.0f, 2.05f, 5.6f), 0, .9f, .62f, 0)
            };
            foreach (var (at, yaw, w, h, art) in frames) Frame(k, at, yaw, w, h, Engraving(art), art == 1 ? 0xa8843a : 0x4a2c1a);
            var wheel = Group(k, "Dümen", P(17.95f, 2.2f, 8.6f), -90);
            wheel.localPosition = P(7.5f, 2.28f, .03f); // giriş kapısının batısında, iki pencere arasında
            wheel.localRotation = Quaternion.identity;
            Put(wheel, "Çember", Tube(Arc(Vector3.zero, .25f, 0, 345, 23), .02f, 8, true), Finish(0x7a4a28, .5f), P(0, 0, .05f)).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 8; i++) Line(wheel, P(0, 0, .05f), Quaternion.Euler(0, 0, i * 45 + 10) * P(0, .36f, 0) + P(0, 0, .05f), .022f, 0x7a4a28);
            Disc(wheel, P(0, 0, .06f), .1f, .04f, 0xb98d45).localEulerAngles = P(90, 0, 0);

            // Tekne maketi: güney duvarında, iki pencere arasındaki rafta.
            var model = Group(k, "Çektirme maketi", P(10.78f, 1.62f, .14f), 0);
            Block(model, P(0, 0, .02f), P(.5f, .03f, .24f), Finish(Walnut, .4f), Walnut);
            var hull = new List<Vector2> { new(-.2f, -.03f), new(-.1f, -.055f), new(.08f, -.055f), new(.22f, 0), new(.08f, .055f), new(-.1f, .055f), new(-.2f, .03f) };
            Put(model, "Tekne", Prism(hull, .06f), Finish(0x7a2a22, .5f), P(0, .05f, .02f));
            Box(model, P(0, .115f, .02f), P(.36f, .01f, .09f), 0xd8c08a);
            foreach (float x in new[] { -.07f, .07f })
            {
                Line(model, P(x, .1f, .02f), P(x, .42f, .02f), .008f, 0x5a3a22);
                Box(model, P(x + .02f, .28f, .02f), P(.1f, .2f, .003f), 0xf2ead6).localEulerAngles = P(0, 18, 0);
            }
            // Duyuru tahtası.
            var board = Group(k, "Duyuru tahtası", P(14.18f, 1.75f, 2.9f), -90);
            board.localPosition = P(16.0f, 2.0f, 3.735f);
            board.localRotation = Quaternion.identity;
            Block(board, P(0, 0, .015f), P(1.3f, .82f, .03f), Finish(Walnut, .4f), Walnut);
            Box(board, P(0, 0, .032f), P(1.2f, .72f, .006f), 0x2c4a3c);
            foreach (var (x, y, w, h, tilt, c) in new[] { (-.38f, .08f, .34f, .46f, 2f, 0xf2ecd8), (.02f, .12f, .3f, .36f, -3f, 0xe9d9a8), (.4f, .02f, .34f, .5f, 1.5f, 0xf4f1e6), (.02f, -.22f, .3f, .16f, 2.5f, 0xd9e6ea) })
                Box(board, P(x, y, .037f), P(w, h, .004f), c).localEulerAngles = P(0, 0, tilt);
            Sign(live, "SATRANÇ\nTURNUVASI\nher pazar 14:00", board.localPosition + P(-.38f, .08f, .042f), .05f, new Color(.5f, .1f, .08f), 180);
            Sign(live, "DAMA'DA\nTEMEL'İ YENENE\nBALIK BEDAVA", board.localPosition + P(.4f, .06f, .042f), .044f, new Color(.12f, .2f, .3f), 180);
            Sign(live, "Alt kat: YOKTUR", board.localPosition + P(.02f, .14f, .042f), .036f, new Color(.25f, .15f, .1f), 180);
            // Saksı çiçekleri, köşede palmiye; şemsiyelik.
            Palm(k, P(17.3f, 0, 12.3f), r);
            Palm(k, P(14.75f, 0, 4.25f), r);
            Kiraathane.Haze(live, P(10, 2.75f, 7), new Vector3(15, .4f, 11), 1.8f);
        }

        static void Palm(Transform k, Vector3 at, System.Random r)
        {
            var g = Group(k, "Salon palmiyesi", at);
            Put(g, "Saksı", Pot(), Finish(0x2f6178, .55f)).localScale = Vector3.one * 3.1f;
            Disc(g, P(0, .39f, 0), .4f, .02f, 0x2e2118);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 137.5f, reach = .35f + (float)r.NextDouble() * .4f, up = 1.5f - i * .045f + (float)r.NextDouble() * .2f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Put(g, "Dal", Leaf(), Finish(i % 3 == 0 ? 0x4f7a3a : 0x3c6630, .3f), P(0, .4f, 0), a).localScale = P(1, up / 1.5f, reach / .55f);
            }
            Blocker(g, P(0, .3f, 0), P(.45f, .6f, .45f));
        }

        // Kavisli palmiye dalı: orta damar boyunca iki sıra sivri yaprakçık (çift yüzlü).
        static Mesh leafMesh;
        static Mesh Leaf()
        {
            if (leafMesh) return leafMesh;
            var v = new List<Vector3>();
            var t = new List<int>();
            Vector3 Rib(float u) => new(0, 1.45f * Mathf.Sin(u * 1.75f), .62f * u * u + .12f * u);
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = v.Count;
                v.AddRange(new[] { a, b, c, a, b, c });
                t.AddRange(new[] { n, n + 1, n + 2, n + 3, n + 5, n + 4 });
            }
            for (int i = 0; i < 16; i++)
            {
                float u = .32f + i * .042f;
                Vector3 a = Rib(u), b = Rib(u + .034f), dir = (Rib(u + .05f) - a).normalized;
                float len = .3f * Mathf.Sin(Mathf.Clamp01((u - .22f) / .85f) * Mathf.PI) + .05f;
                foreach (int s in new[] { -1, 1 }) Tri(a, b, a + dir * len * .75f + Vector3.right * s * len * .8f - Vector3.up * len * .25f);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = Rib(i * .1f), b = Rib((i + 1) * .1f), w = Vector3.right * .008f;
                Tri(a - w, b - w, b + w);
                Tri(a - w, b + w, a + w);
            }
            leafMesh = new Mesh { name = "Palmiye" };
            leafMesh.SetVertices(v);
            leafMesh.SetTriangles(t, 0);
            leafMesh.RecalculateNormals();
            leafMesh.RecalculateBounds();
            return leafMesh;
        }

        static void Aquarium(Transform k, Transform live, Vector3 at, System.Random r)
        {
            var g = Group(k, "Akvaryum", at, 0);
            Block(g, P(0, .4f, 0), P(.62f, .8f, 1.7f), Finish(Walnut, .45f), Walnut).GetComponent<Collider>().enabled = true;
            foreach (float z in new[] { -.42f, .42f }) Block(g, P(-.315f, .4f, z), P(.012f, .62f, .74f), Finish(0x6d4226, .45f), Walnut);
            Block(g, P(0, .82f, 0), P(.64f, .04f, 1.74f), Finish(0x1c1e20, .5f), 0x1c1e20);
            Block(g, P(0, 1.62f, 0), P(.64f, .08f, 1.74f), Finish(0x1c1e20, .5f), 0x1c1e20);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) Block(g, P(x * .3f, 1.22f, z * .85f), P(.03f, .76f, .03f), Finish(0x1c1e20, .5f), 0x1c1e20);
            Box(g, P(.29f, 1.22f, 0), P(.01f, .76f, 1.68f), 0x2f8fb0, true); // arkadan aydınlık su
            Box(g, P(0, .87f, 0), P(.56f, .06f, 1.66f), 0xb9a26a);
            Box(g, P(0, 1.575f, 0), P(.5f, .01f, 1.6f), 0xdff6ff, true);
            var glass = Bootstrap.Current.glass;
            if (glass) Block(g, P(-.3f, 1.22f, 0), P(.008f, .76f, 1.68f), glass, 0x2d3440);
            for (int i = 0; i < 9; i++)
            {
                float z = -.7f + i * .17f, h = .2f + (float)r.NextDouble() * .34f;
                for (int b = 0; b < 3; b++) Line(g, P(.1f, .9f, z), P(.1f + (b - 1) * .05f, .9f + h, z + (b - 1) * .05f), .014f, i % 2 == 0 ? 0x2f7a3c : 0x4f9a4a);
            }
            Ball(g, P(.05f, .95f, -.35f), P(.26f, .22f, .34f), 0x7a736a);
            Ball(g, P(.08f, .93f, .45f), P(.2f, .16f, .26f), 0x8a8074);
            var fish = Root(live, "Balıklar", at + P(-.06f, 1.22f, 0)).gameObject.AddComponent<Fish>();
            fish.Init();
            Lamp(live, at + P(-.75f, 1.3f, 0), .9f, new Color(.5f, .86f, 1), 3);
        }

        // Kıraathane gazeteliği: sopaya geçirilmiş gazeteler askıda durur.
        static void NewspaperRack(Transform k, Transform live, Vector3 at, System.Random r)
        {
            var g = Group(k, "Gazetelik", at, 90);
            var w = Finish(Walnut, .45f);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, P(s * .62f, .85f, 0), P(.05f, 1.7f, .08f), w, Walnut);
                Block(g, P(s * .62f, .03f, 0), P(.07f, .06f, .5f), w, Walnut);
            }
            Block(g, P(0, 1.68f, 0), P(1.3f, .06f, .1f), w, Walnut);
            Block(g, P(0, .3f, 0), P(1.2f, .05f, .06f), w, Walnut);
            string[] names = { "SABAH POSTASI", "BOĞAZ", "SON HAVADİS" };
            for (int i = 0; i < 3; i++)
            {
                float y = 1.5f - i * .16f, z = .05f + i * .07f;
                var stick = Disc(g, P(0, y, z), .022f, 1.24f, 0xb98a52);
                stick.localEulerAngles = P(0, 0, 90);
                for (int f = 0; f < 3; f++) Box(g, P(0, y - .29f + f * .004f, z + .006f + f * .006f), P(.8f - f * .02f, .58f, .003f), f == 2 ? 0xe8e2d0 : 0xd6cfba).localEulerAngles = P(-2 + f, 0, 0);
                var head = P(0, y - .08f, z + .026f);
                Sign(g, names[i], head, .07f, new Color(.08f, .08f, .1f), 180);
            }
            // Ön gazetenin sütunları ve resmi.
            for (int c = 0; c < 4; c++)
                for (int l = 0; l < 9; l++) Box(g, P(-.28f + c * .19f, .94f - l * .024f, .2135f), P(.16f, .008f, .002f), 0x5a564c);
            Box(g, P(.09f, .87f, .216f), P(.34f, .16f, .002f), 0x7d7a70);
            Blocker(g, P(0, .85f, .08f), P(1.3f, 1.7f, .4f));
        }

        // ---------- Duvar resimleri ----------

        static readonly Texture2D[] engravings = new Texture2D[4];
        // 0 Boğaz'da yelkenli, 1 Kız Kulesi, 2 köprü ve gün batımı, 3 sahil yalıları.
        static Texture2D Engraving(int i)
        {
            if (engravings[i]) return engravings[i];
            float N(float x, float y) => Mathf.PerlinNoise(x + i * 9, y + 4);
            return engravings[i] = Tex(256, (px, py) =>
            {
                float u = px / 256f, v = py / 256f, sea = i == 1 ? .3f : .36f;
                if (Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)) < .045f) return new Color(.93f, .89f, .79f);
                Color low = i == 2 ? new Color(.96f, .62f, .34f) : new Color(.87f, .83f, .70f), high = i == 2 ? new Color(.44f, .30f, .42f) : new Color(.55f, .66f, .70f);
                var c = Color.Lerp(low, high, Mathf.Clamp01((v - sea) * 1.7f)) * (.94f + .1f * N(u * 7, v * 16));
                float hill = sea + .06f + .13f * N(u * 3.2f, 2) + .03f * N(u * 14, 7);
                if (v < hill) c = Color.Lerp(new Color(.36f, .42f, .38f), new Color(.50f, .50f, .42f), N(u * 20, v * 20));
                if (v < sea) c = Color.Lerp(new Color(.20f, .36f, .43f), i == 2 ? new Color(.80f, .46f, .30f) : new Color(.45f, .58f, .60f), N(u * 6, v * 46));
                bool Box(float x0, float x1, float y0, float y1) => u > x0 && u < x1 && v > y0 && v < y1;
                Color dark = new(.17f, .14f, .13f), sail = new(.95f, .92f, .84f);
                if (i == 0)
                {
                    float d = v - .27f;
                    if (d > -.05f && d < .02f && Mathf.Abs(u - .5f) < .19f + d * .8f) c = dark;
                    if (v > .3f && v < .78f && u > .505f && u < .505f + (.78f - v) * .44f) c = sail * (.9f + .1f * Mathf.Sin(u * 90));
                    if (v > .3f && v < .7f && u < .49f && u > .49f - (.7f - v) * .4f) c = sail * .93f;
                    if (Box(.494f, .502f, .28f, .82f)) c = dark;
                }
                else if (i == 1)
                {
                    if (Mathf.Pow((u - .5f) / .3f, 2) + Mathf.Pow((v - .28f) / .06f, 2) < 1) c = new Color(.42f, .36f, .30f);
                    if (Box(.34f, .66f, .3f, .44f)) c = new Color(.84f, .77f, .64f);
                    if (Box(.44f, .57f, .44f, .68f)) c = new Color(.90f, .84f, .71f);
                    if (v > .68f && v < .84f && Mathf.Abs(u - .505f) < (.84f - v) * .5f) c = new Color(.35f, .42f, .42f);
                    if (Box(.501f, .509f, .84f, .92f)) c = dark;
                    if (v > .33f && v < .4f && Mathf.Repeat(u * 14, 1) < .3f && Box(.35f, .65f, .3f, .44f)) c = dark;
                    if (Mathf.Abs(u - .505f) < .014f && (Mathf.Abs(v - .52f) < .022f || Mathf.Abs(v - .61f) < .022f)) c = dark;
                }
                else if (i == 2)
                {
                    float deck = .52f + .03f * (1 - Mathf.Pow(2 * u - 1, 2)), cable = deck + .02f + .3f * Mathf.Pow((u - .5f) / .32f, 2);
                    if (Mathf.Abs(v - deck) < .012f) c = dark;
                    foreach (float x in new[] { .18f, .82f }) if (Mathf.Abs(u - x) < .012f && v > sea - .02f && v < .86f) c = dark;
                    if (Mathf.Abs(u - .5f) < .32f && Mathf.Abs(v - cable) < .008f) c = dark;
                    if (Mathf.Abs(u - .5f) < .32f && v > deck && v < cable && Mathf.Repeat(u * 40, 1) < .14f) c = dark;
                    if (Mathf.Pow(u - .62f, 2) + Mathf.Pow(v - .45f, 2) < .0032f && v > sea) c = new Color(1, .88f, .56f);
                }
                else
                {
                    int h = Mathf.FloorToInt(u * 7);
                    float top = sea + .14f + .09f * Hash(h, 2), f = Mathf.Repeat(u * 7, 1);
                    if (v > sea && v < top) c = new[] { new Color(.72f, .36f, .28f), new Color(.87f, .80f, .64f), new Color(.52f, .62f, .64f), new Color(.82f, .62f, .42f) }[h % 4] * (.92f + .08f * Mathf.Sin(v * 300));
                    if (v > top && v < top + .035f * (1 - Mathf.Abs(f - .5f) * 1.2f)) c = new Color(.50f, .24f, .17f);
                    if (v > sea + .03f && v < top - .02f && Mathf.Repeat(f * 3, 1) is > .35f and < .65f && Mathf.Repeat((v - sea) * 14, 1) is > .3f and < .75f) c = dark;
                }
                return c * (.93f + .09f * Hash(px, py));
            });
            static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1);
        }

        // ---------- Lambalar ----------

        static void Lights(Transform k, Transform live)
        {
            var warm = new Color(1, .77f, .47f);
            foreach (var (_, at, _, _, _) in Tables)
            {
                Pendant(live, P(at.x, High - .02f, at.y), 1.0f, at.y > 10 ? 0x2f6178 : 0x1f5a3c);
                Lamp(live, P(at.x, 2.2f, at.y), 2.1f, warm, 4.6f);
            }
            foreach (var (x, z) in new[] { (9.3f, 11.4f), (9.0f, 2.2f), (14.6f, 5.4f) }) Lamp(live, P(x, 2.6f, z), 1.5f, warm, 5.4f);
        }

        // ---------- İnsanlar ----------

        // Müdavimlerin yeri: (masa, sandalye). Oturdukları yer oyuncunun karşısı değil, masanın batı sandalyesidir.
        internal static readonly Patron[] Regulars = new Patron[CareerRegulars.Count];
        internal static Bystander Keeper { get; private set; }

        static void People(Transform live, List<Transform> tables, HouseLayout d)
        {
            int n = 0;
            void Sit(int table, int chair, int style, int outfit, int regular = -1)
            {
                var guest = KiraathanePeople.Seat(tables[table], chair, style, outfit, table, 20 + n++, Tables[table].game == RoomRules.Okey);
                if (guest && regular >= 0) guest.Dress(Cosmetics.Of(CareerRegulars.All[regular]));
                if (regular >= 0) Regulars[regular] = guest;
            }
            for (int i = 0; i < Tables.Length; i++)
                if (Tables[i].regular >= 0)
                {
                    var who = CareerRegulars.All[Tables[i].regular];
                    Sit(i, Tables[i].game == RoomRules.Okey ? 2 : 0, who.Style, who.Outfit, Tables[i].regular);
                }
            Sit(5, 1, 0, 5);
            Sit(5, 3, 4, 3);
            Sit(4, 0, 7, 2);
            Sit(4, 1, 1, 1);
            Keeper = Stand(live, "Ocakçı Hamdi", P(15.55f, 0, 1.75f), -90, 5, 3, 2);
            if (!Keeper) return;
            var talk = Keeper.gameObject.AddComponent<HouseInteractable>();
            talk.DynamicPrompt = () => CareerMode.State.Quest == CareerQuest.Parcel && CareerMode.State.Data.questStep == 1
                ? "Cemal Dayı'nın paketini ver" : "Ocakçı Hamdi ile konuş";
            talk.Use = () => CareerMode.TalkToKeeper(Keeper);
        }
    }

    // Direkte dalgalanan bayrak.
    internal sealed class Banner : MonoBehaviour
    {
        const int Nx = 14, Ny = 6;
        const float W = 1.2f, H = .8f;
        Mesh mesh;
        Vector3[] v;
        static Material cloth;

        internal void Init()
        {
            mesh = new Mesh { name = "Bayrak" };
            mesh.MarkDynamic();
            v = new Vector3[(Nx + 1) * (Ny + 1)];
            var uv = new Vector2[v.Length];
            var t = new List<int>();
            for (int j = 0; j <= Ny; j++)
                for (int i = 0; i <= Nx; i++)
                {
                    int k = j * (Nx + 1) + i;
                    uv[k] = new((float)i / Nx, (float)j / Ny);
                    if (i == Nx || j == Ny) continue;
                    int up = k + Nx + 1;
                    t.AddRange(new[] { k, up, up + 1, k, up + 1, k + 1 });
                }
            Wave();
            mesh.uv = uv;
            mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(new(W / 2, 0, 0), new(W * 2.2f, H * 1.6f, 1));
            if (!cloth)
            {
                // Türk bayrağı: hilal ve beş köşeli yıldız.
                bool Star(float x, float y)
                {
                    const float R = .125f, Fold = 2 * Mathf.PI / 5;
                    float a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(y, x) + Mathf.PI + Fold / 2, Fold) - Fold / 2), d = Mathf.Sqrt(x * x + y * y);
                    float bx = R * .382f * Mathf.Cos(Fold / 2) - R, by = R * .382f * Mathf.Sin(Fold / 2);
                    return bx * (d * Mathf.Sin(a)) - by * (d * Mathf.Cos(a) - R) > 0; // uçtan iç köşeye giden kenarın içinde
                }
                cloth = StreetKit.Lit(StreetKit.Tex(256, (px, py) =>
                {
                    float x = px / 256f * 1.5f, y = py / 256f - .5f;
                    bool moon = (new Vector2(x - .5f, y)).magnitude < .25f && (new Vector2(x - .5625f, y)).magnitude > .2f;
                    return moon || Star(x - .80f, y) ? Color.white : new Color(.79f, .03f, .06f);
                }), .1f);
                cloth.SetFloat("_Cull", 0); // iki yüzü de görünür
            }
            Vessel(transform, "Kumaş", mesh, cloth);
        }

        void Wave()
        {
            for (int j = 0; j <= Ny; j++)
                for (int i = 0; i <= Nx; i++)
                {
                    float u = (float)i / Nx, s = Time.time * 4.6f - u * 7 + j * .25f;
                    v[j * (Nx + 1) + i] = new(u * W * .97f, (j / (float)Ny - .5f) * H - u * u * .12f, u * .11f * Mathf.Sin(s) + u * .05f * Mathf.Sin(s * 1.7f + 1));
                }
            mesh.vertices = v;
            mesh.RecalculateNormals();
        }

        void Update() => Wave();
    }

    // Akvaryumdaki balıklar: camın önünde sekiz çizerek yüzer.
    internal sealed class Fish : MonoBehaviour
    {
        readonly List<(Transform body, Transform tail, float phase, float speed, float y)> all = new();

        internal void Init()
        {
            int[] colors = { 0xf08a2c, 0xe9483a, 0xf3c93c, 0xf4f1e8, 0xf08a2c, 0x4a8ad8 };
            for (int i = 0; i < colors.Length; i++)
            {
                var f = Root(transform, "Balık");
                Ball(f, Vector3.zero, new(.032f, .058f, .11f), colors[i]);
                Box(f, new(0, .034f, -.005f), new(.005f, .03f, .05f), colors[i]);
                var tail = Root(f, "Kuyruk", new(0, 0, -.05f));
                Box(tail, new(0, .012f, -.022f), new(.005f, .034f, .046f), colors[i]).localEulerAngles = new(35, 0, 0);
                Box(tail, new(0, -.012f, -.022f), new(.005f, .034f, .046f), colors[i]).localEulerAngles = new(-35, 0, 0);
                foreach (int s in new[] { -1, 1 }) Ball(f, new(s * .013f, .01f, .036f), Vector3.one * .01f, 0x111111);
                all.Add((f, tail, i * 1.7f, .22f + i * .035f, -.22f + i * .095f));
            }
        }

        void Update()
        {
            foreach (var (body, tail, phase, speed, y) in all)
            {
                float t = Time.time * speed + phase;
                Vector3 At(float a) => new(.1f * Mathf.Sin(2 * a), y + .04f * Mathf.Sin(a * 1.3f), .66f * Mathf.Sin(a));
                var p = At(t);
                body.localPosition = p;
                body.localRotation = Quaternion.LookRotation(At(t + .05f) - p);
                tail.localRotation = Quaternion.Euler(0, 26 * Mathf.Sin(Time.time * 7 + phase), 0);
            }
        }
    }

    // Duvar saati oyunun saatini gösterir, sarkacı sallanır.
    internal sealed class WallClock : MonoBehaviour
    {
        Transform hour, minute, swing;

        internal void Init(Transform live, Transform frame, Transform clock)
        {
            var g = Root(live, "Saat ibreleri", live.InverseTransformPoint(clock.position));
            g.rotation = clock.rotation;
            Transform Hand(float length, float width, float z)
            {
                var h = Root(g, "İbre", new(0, .2f, z));
                Box(h, new(0, length / 2 - .01f, 0), new(width, length, .004f), 0x18120e);
                return h;
            }
            hour = Hand(.075f, .013f, .133f);
            minute = Hand(.115f, .008f, .138f);
            swing = Root(g, "Sarkaç", new(0, -.02f, .13f));
            Box(swing, new(0, -.13f, 0), new(.008f, .26f, .003f), 0xb98d45);
            Disc(swing, new(0, -.27f, 0), .075f, .008f, 0xd2a142).localEulerAngles = new(90, 0, 0);
        }

        void Update()
        {
            if (CareerMode.State == null || !hour) return;
            float m = CareerMode.State.Data.minute;
            // Yerel +Z odaya bakar; karşıdan bakınca saat yönü artı Z dönüşüdür.
            hour.localRotation = Quaternion.Euler(0, 0, m / 60 % 12 * 30);
            minute.localRotation = Quaternion.Euler(0, 0, m % 60 * 6);
            swing.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(Time.time * 3.4f));
        }
    }
}
