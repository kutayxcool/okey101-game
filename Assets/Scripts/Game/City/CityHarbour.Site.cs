using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Balıkçı barınağının durağan görünümü.
    internal sealed partial class CityHarbour
    {
        const int Navy = 0x153956, Milk = 0xfff5da, Rust = 0xd64332, Sun = 0xffbe32;
        const int Cast = 0x29383e, Hemp = 0xc39960, Teak = 0x965835, Sea = 0x197d92;
        static readonly int[] Flanks = { -1, 1 };

        static void Site(Transform g, Transform night, System.Random r)
        {
            Quay(g, r);
            HarbourRails(g, night);
            FishStall(Group(g, "Hacer", P(-9.4f, 0, 2.2f)), night, r);
            SkipperHut(Group(g, "Reis", P(10, 0, 2.6f)), night);
            GearYard(g);
            foreach (int s in Flanks)
            {
                float x = 3.9f + s * 1.6f;
                Solid(g, P(x, 1.64f, -.1f), P(.2f, 2.36f, .2f), Sea);
                Solid(g, P(x, .29f, -.1f), P(.19f, .34f, .23f), Navy);
                Sign(g, "BALIKÇI LİMANI", P(3.9f, 3.1f, -.1f + s * .1f), .42f, Rgb(Milk), s < 0 ? 0 : 180);
            }
            Box(g, P(3.9f, 3.1f, -.1f), P(4.1f, .56f, .18f), Navy);
            Box(g, P(3.9f, 3.42f, -.1f), P(4.22f, .08f, .26f), Sun);
            Lamp(night, P(3.9f, 2.63f, -.39f), 1.4f, Rgb(0xffdfac));
        }

        static float Grain(int x, int y) =>
            Mathf.Repeat(Mathf.Sin(x * 41.7f + y * 87.3f) * 13579, 1);

        static void Quay(Transform g, System.Random r)
        {
            var stone = Lit(Tex(256, (x, y) =>
            {
                int row = y / 64, u = (x + row * 47) % 128;
                float n = Grain(x, y);
                if (u < 3 + n * 3 || y % 64 < 3 + n * 2) return Rgb(0x495252);
                float moss = Mathf.PerlinNoise(x / 27f, y / 15f) + n * .22f;
                return Color.Lerp(Rgb(0x858581), Rgb(0x465938), Mathf.SmoothStep(0, 1, (moss - .51f) * 4))
                    * (.83f + .23f * n + .15f * Grain((x + row * 47) / 128, row));
            }));
            var paving = Lit(Tex(512, (x, y) =>
            {
                float n = Grain(x, y), stain = Mathf.PerlinNoise(x / 55f, y / 43f);
                if (x % 256 < 2 || y % 256 < 2) return Rgb(0x918e82);
                return Color.Lerp(Rgb(0x999588), Rgb(0xd4cbb6), stain + .24f * n);
            }));
            void Pier(float a, float b, float c, float d)
            {
                Piece(g, P(a, -2.4f, c), P(b, -.12f, d), stone, 2, true, "Yosunlu taş");
                Piece(g, P(a, -.12f, c), P(b, .12f, d), paving, 4.5f, true, "Beton");
            }
            Pier(-13.5f, 13.5f, 0, 9);
            Pier(9.5f, 13.5f, 9, 17.5f);
            Pier(-6, 13.5f, 17.5f, 21);
            foreach (var spot in new[] { P(-11, .12f, 1), P(-5, .12f, 7.8f), P(6, .12f, 5), P(11, .12f, 13) })
                Ball(g, spot, P(1.25f, .014f, .56f), 0x839497);
            for (int i = 0; i < 30; i++)
            {
                float k = (float)r.NextDouble(), y = -1.1f + .31f * k;
                var at = i < 12 ? P(14.12f, y, 9.55f + i) : P(-5.42f + (i - 12) * 1.08f, y, 21.62f);
                Ball(g, at, P(1.23f, .58f, 1.22f), k < .5f ? 0x626a68 : 0x868379);
            }
        }

        static void HarbourRails(Transform g, Transform night)
        {
            float[] seats = { -3.5f, 2, 7.5f };
            void Edge(float x, float z, float dx, float dz, bool north = false)
            {
                Vector3 span = P(dx, 0, dz), start = P(x, .12f, z);
                Blocker(g, start + span / 2 + Vector3.up * 1.1f, P(Mathf.Abs(dx) + .15f, 2.2f, Mathf.Abs(dz) + .15f));
                Vector3 last = default;
                int count = Mathf.CeilToInt(span.magnitude / 2.4f);
                for (int i = 0; i <= count; i++)
                {
                    float t = Mathf.Min(i * 2.4f, span.magnitude);
                    // İlk oltacı yerinde babayı batıya kaydır.
                    if (north && i == 1) t -= .85f;
                    if (north && i == 2) t -= .43f;
                    if (north && i == 3) t -= .12f;
                    if (i < count && span.magnitude - t < .5f) continue;
                    var foot = start + span.normalized * t;
                    if (i < count || x > 13)
                    {
                        Disc(g, foot + P(0, .035f, 0), .32f, .07f, Cast);
                        Disc(g, foot + P(0, .235f, 0), .17f, .33f, Cast);
                        Disc(g, foot + P(0, .435f, 0), .28f, .07f, Cast);
                    }
                    var top = foot + P(0, .32f, 0);
                    bool gap = false;
                    if (north) foreach (float seat in seats)
                        if (seat + .55f > last.x && seat - .55f < top.x) gap = true;
                    if (t > 0 && !gap)
                    {
                        var mid = (last + top) / 2 - P(0, .19f, 0);
                        Line(g, last, mid, .036f, Hemp);
                        Line(g, mid, top, .036f, Hemp);
                    }
                    last = top;
                }
            }
            Edge(-13.32f, .24f, 0, 8.58f);
            Edge(-13.32f, 8.82f, 23, 0);
            Edge(9.68f, 8.82f, 0, 8.86f);
            Edge(13.32f, .24f, 0, 20.58f);
            Edge(9.68f, 17.68f, -15.5f, 0);
            Edge(-5.82f, 17.68f, 0, 3.14f);
            Edge(-5.82f, 20.82f, 19.14f, 0, true);
            foreach (float x in seats)
            {
                Box(g, P(x, .125f, 20.04f), P(1.1f, .01f, 1.1f), Sun);
                foreach (int s in Flanks)
                {
                    Disc(g, P(x + s * .105f, .31f, 20.71f), .09f, .38f, Cast);
                    Disc(g, P(x + s * .105f, .51f, 20.71f), .11f, .02f, Hemp);
                    Disc(g, P(x + s * .105f, .524f, 20.71f), .069f, .008f, Cast);
                }
            }
            var beacon = Group(g, "Fener", P(-5.5f, .12f, 19.16f));
            Blocker(beacon, P(0, 1.3f, 0), P(.49f, 2.6f, .49f));
            for (int i = 0; i < 5; i++)
                Disc(beacon, P(0, .22f + i * .44f, 0), .48f - i * .062f, .44f, i % 2 == 0 ? Rust : Milk);
            Disc(beacon, P(0, 2.24f, 0), .46f, .08f, Cast);
            Ball(beacon, P(0, 2.44f, 0), P(.34f, .32f, .34f), 0xff3422, true);
            Lamp(night, P(-5.5f, 2.61f, 19.16f), .9f, Rgb(0xff3921), 4);
            // Rıhtımın ve iskelenin lambaları: gece balığa çıkan önünü görsün.
            foreach (var (x, z) in new[] { (11.5f, 19f), (4.75f, 18.2f), (-1.4f, 18.2f), (5.9f, 8.1f), (-6.6f, 8.1f) })
            {
                Solid(g, P(x, 1.72f, z), P(.14f, 3.2f, .14f), Cast);
                Disc(g, P(x, .17f, z), .34f, .1f, Cast);
                Disc(g, P(x, 3.5f, z), .29f, .36f, 0xffdf97, true);
                Disc(g, P(x, 3.72f, z), .48f, .08f, Cast);
                Lamp(night, P(x, 3.2f, z), 5, Rgb(0xffe4ad), 10);
            }
        }

        // Enine uzanan kama, ön ve arka yükseklikleri ayrı.
        static void Wedge(Transform p, float width, float front, float bottom, float back, float a, float b, int c)
        {
            var profile = new List<Vector2> { new(-bottom, front), new(-bottom, back) };
            if (b > bottom) profile.Add(new(-b, back));
            if (a > bottom) profile.Add(new(-a, front));
            var part = Put(p, "Dolgu", Prism(profile, width), Paint(c), P(-width / 2, 0, 0));
            part.localRotation = Quaternion.Euler(0, 0, -90);
        }

        static void FishStall(Transform p, Transform night, System.Random r)
        {
            foreach (int s in Flanks)
            {
                foreach (float z in new[] { .22f, 3.87f })
                    Solid(p, P(s * 3, 1.31f, z), P(.14f, 2.38f, .14f), Teak);
                Line(p, P(s * 3, 2.52f, .22f), P(s * 3, 2.52f, 4.01f), .07f, Teak);
                Line(p, P(s * 3, 2.555f, 3.87f), P(s * 3, 2.91f, 3.87f), .085f, Teak);
                Line(p, P(s * 1.4f, 2.22f, 1), P(s * 1.4f, 2.65f, 1), .02f, Cast);
                Ball(p, P(s * 1.4f, 2.14f, 1), P(.16f, .19f, .16f), 0xffd854, true);
            }
            foreach (int s in Flanks)
                Line(p, P(s * 3, 2.535f, .44f), P(s * 3, 2.949f, 3.87f), .075f, Teak);
            Lamp(night, P(-9.4f, 2.07f, 3.22f), 2.6f, Rgb(0xffe1a6));
            for (int i = 0; i < 16; i++)
            {
                float x = -3.2f + i * .4f;
                int c = i % 2 == 0 ? Rust : Milk;
                Slant(p, x, x + .4f, 0, 2.52f, 4.2f, 3.024f, .06f, Paint(c));
                Box(p, P(x + .2f, 2.42f, .03f), P(.4f, .2f, .06f), c);
            }
            Solid(p, P(0, 1.57f, 4.12f), P(6.3f, 2.9f, .16f), Sea);
            for (int i = -10; i <= 10; i++)
                Box(p, P(i * .298f, 1.57f, 4.025f), P(.29f, 2.88f, .03f), i % 2 == 0 ? 0x28648c : 0x316f96);
            Box(p, P(0, 1.96f, 3.96f), P(4, .77f, .1f), Navy);
            Sign(p, "BALIKÇI HACER", P(0, 2.08f, 3.9f), .34f, Rgb(Milk));
            Sign(p, "TAZE BALIK ALINIR SATILIR", P(0, 1.76f, 3.9f), .155f, Rgb(Sun));
            for (int i = 0; i < 5; i++)
                Crate(p, P(2.32f, .12f + .26f * i, 3.34f), Milk);
            Blocker(p, P(2.32f, .77f, 3.34f), P(.74f, 1.3f, .5f));

            Solid(p, P(0, .395f, .9f), P(4.46f, .55f, 1.34f), Sea);
            Slant(p, -2.3f, 2.3f, .15f, .67f, 1.65f, .97f, .08f, Marble);
            Wedge(p, 4.46f, .23f, .67f, 1.57f, .686f, .954f, Sea);
            Blocker(p, P(0, .78f, .9f), P(4.6f, .27f, 1.5f));
            var ice = Group(p, "Buz yatağı", P(0, .75f, .15f));
            ice.localRotation = Quaternion.Euler(-Mathf.Atan(.2f) * Mathf.Rad2Deg, 0, 0);
            int[] hues = { 0xa2b6bf, 0x34648c, 0xe78376 };
            string[] tags = { "İSTAVRİT  90 ₺", "USKUMRU  150 ₺", "BARBUN  220 ₺" };
            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 1.48f;
                Box(ice, P(x, .027f, .76f), P(1.44f, .054f, 1.4f), 0xd7f1fa);
                for (int j = 0; j < 36; j++)
                    Ball(ice, P(x - .6f + j % 6 * .24f, .054f, .16f + j / 6 * .237f),
                        P(.235f, .07f, .23f), r.Next(2) == 0 ? 0xbde2f0 : 0xefffff);
                for (int j = 0; j < 12; j++)
                {
                    var fish = Group(ice, "Balık", P(x - .51f + j % 4 * .34f, .135f, .24f + j / 4 * .42f), r.Next(-10, 11));
                    Ball(fish, Vector3.zero, P(.135f, .1f, .29f), 0xe2e5df);
                    Ball(fish, P(0, .027f, 0), P(.112f, .066f, .27f), hues[k]);
                    Ball(fish, P(0, 0, .154f), P(.138f, .043f, .066f), hues[k]);
                    Ball(fish, P(.029f, .036f, -.092f), Vector3.one * .022f, Cast);
                }
                Box(ice, P(x, .173f, 1.37f), P(.024f, .24f, .024f), Teak);
                Box(ice, P(x, .32f, 1.34f), P(.97f, .21f, .04f), Milk);
                Sign(ice, tags[k], P(x, .32f, 1.31f), .097f, Rgb(Navy));
                for (int i = 0; i < 4; i++)
                    Ball(ice, P(x - .36f + i * .24f, .127f, 1.32f), P(.15f, .09f, .12f), i % 2 == 0 ? Sun : 0x499342);
            }
            Line(p, P(2.57f, 2.84f, 2.7f), P(2.57f, 2, 2.7f), .025f, Cast);
            Ball(p, P(2.57f, 1.89f, 2.7f), P(.25f, .25f, .1f), Milk);
            Line(p, P(2.57f, 1.89f, 2.648f), P(2.63f, 1.96f, 2.648f), .014f, Rust);
            foreach (int s in Flanks)
                Line(p, P(2.57f, 1.77f, 2.7f), P(2.57f + .24f * s, 1.28f, 2.7f), .014f, Cast);
            Disc(p, P(2.57f, 1.26f, 2.7f), .52f, .04f, 0xb5c3c5);
        }

        static void Hoop(Transform p, Vector3 at, float radius, float tube, int color)
        {
            var ring = Put(p, "Halka", Tube(Arc(Vector3.zero, radius, 0, 345, 23), tube, 8, true), Paint(color), at);
            ring.localRotation = Quaternion.Euler(90, 0, 0);
        }

        static void AnchorGear(Transform p)
        {
            Hoop(p, P(0, .87f, 0), .085f, .024f, Cast);
            Line(p, P(0, .79f, 0), P(0, .08f, 0), .062f, Cast);
            Line(p, P(-.24f, .66f, 0), P(.24f, .66f, 0), .046f, Cast);
            foreach (int s in Flanks)
            {
                Line(p, P(0, .08f, 0), P(.32f * s, .32f, 0), .057f, Cast);
                Line(p, P(.32f * s, .32f, 0), P(.3f * s, .45f, 0), .067f, Cast);
            }
        }

        static void SkipperHut(Transform p, Transform night)
        {
            Solid(p, P(0, 1.41f, 2.5f), P(5.16f, 2.58f, 4.96f), 0x164577);
            for (int i = 0; i < 16; i++)
            {
                int c = i % 2 == 0 ? 0x3278a7 : 0x397fad;
                float y = .2f + i * .16f;
                foreach (int s in Flanks)
                {
                    Box(p, P(0, y, 2.5f + 2.49f * s), P(5.16f, .153f, .02f), c);
                    Box(p, P(2.59f * s, y, 2.5f), P(.02f, .153f, 5), c);
                }
            }
            foreach (int s in Flanks)
            {
                Slant(p, -2.76f, 2.76f, 2.5f, 3.24f, 2.5f + 2.72f * s, 2.64f, .1f, Paint(0xb24c32));
                for (int i = -17; i <= 17; i++)
                    Line(p, P(.157f * i, 3.36f, 2.5f), P(.157f * i, 2.76f, 2.5f + 2.72f * s), .055f, 0xd36540);
            }
            Wedge(p, 5.14f, .052f, 2.7f, 2.5f, 2.7f, 3.24f, Navy);
            Wedge(p, 5.14f, 2.5f, 2.7f, 4.948f, 3.24f, 2.7f, Navy);
            Box(p, P(0, 3.37f, 2.5f), P(5.55f, .06f, .14f), Rust);
            Box(p, P(-1.62f, 3.29f, 4), P(.4f, .62f, .4f), 0x973e2c);
            Box(p, P(-1.62f, 3.66f, 4), P(.52f, .12f, .52f), Milk);
            Box(p, P(-.15f, 1.16f, -.045f), P(1.09f, 2.08f, .09f), Milk);
            Box(p, P(-.15f, 1.13f, -.11f), P(.95f, 2.02f, .04f), Teak);
            Ball(p, P(.18f, 1.14f, -.17f), Vector3.one * .09f, Sun);
            Box(p, P(-1.62f, 1.54f, -.04f), P(1.43f, 1.12f, .08f), Milk);
            Box(p, P(-1.62f, 1.54f, -.09f), P(1.27f, .96f, .02f), 0x76adbc);
            Box(p, P(-1.62f, 1.54f, -.12f), P(.065f, .97f, .04f), Milk);
            Box(p, P(-1.62f, 1.54f, -.15f), P(1.27f, .06f, .02f), Milk);
            Box(p, P(-.15f, 2.43f, -.05f), P(2.65f, .45f, .1f), Navy);
            Sign(p, "DURSUN REİS", P(-.15f, 2.51f, -.11f), .21f, Rgb(Milk));
            Sign(p, "OLTA · TEKNE", P(-.15f, 2.32f, -.11f), .116f, Rgb(Sun));
            Ball(p, P(.59f, 2, -.085f), Vector3.one * .18f, 0xffdb89, true);
            Lamp(night, P(10.59f, 1.96f, 2.19f), 1.6f, Rgb(0xffdead));
            Hoop(p, P(1.21f, 1.62f, -.087f), .33f, .09f, Rust);
            for (int i = 0; i < 4; i++)
                Ball(p, P(1.21f + .33f * Mathf.Cos(i * Mathf.PI / 2), 1.62f + .33f * Mathf.Sin(i * Mathf.PI / 2), -.087f), Vector3.one * .2f, Milk);
            Line(p, P(2.08f, 1.83f, 0), P(2.08f, 1.83f, -.08f), .03f, Teak);
            AnchorGear(Group(p, "Çapa", P(2.08f, .89f, -.037f)));
            var rack = Group(p, "Olta rafı", P(-2.6f, 0, 2.3f), 90);
            foreach (float y in new[] { .36f, 1.42f }) Box(rack, P(0, y, -.06f), P(1.7f, .12f, .12f), Teak);
            for (int i = -2; i <= 2; i++)
            {
                Line(rack, P(i * .32f, .42f, -.08f), P(i * .32f, 2.42f, -.19f), .028f, Cast);
                Ball(rack, P(i * .32f, .79f, -.16f), Vector3.one * .12f, Sun);
            }
            foreach (int s in Flanks)
                Box(p, P(-1.62f + s * .57f, .32f, -.69f), P(.1f, .4f, .4f), Teak);
            for (int i = -1; i <= 1; i++)
                Box(p, P(-1.62f, .56f, -.69f + .16f * i), P(1.63f, .08f, .15f), Hemp);
            Blocker(p, P(-1.62f, .36f, -.69f), P(1.63f, .48f, .47f));
            Disc(p, P(1.43f, .145f, -.61f), .43f, .05f, Milk);
            Disc(p, P(1.43f, .34f, -.61f), .38f, .34f, Rust);
        }

        static void Crate(Transform p, Vector3 at, int c)
        {
            Box(p, at + P(0, .025f, 0), P(.74f, .05f, .5f), c);
            foreach (int s in Flanks)
            {
                Box(p, at + P(.345f * s, .155f, 0), P(.05f, .21f, .5f), c);
                for (int i = 0; i < 3; i++)
                    Box(p, at + P(0, .08f + i * .075f, .225f * s), P(.64f, .06f, .05f), c);
            }
        }

        static void GearYard(Transform g)
        {
            foreach (int s in Flanks)
            {
                var net = Group(g, "Ağ sehpası", P(-.7f + s * 2.3f, .12f, 6.4f));
                int c = s < 0 ? 0x247558 : 0xda6726;
                foreach (int end in Flanks)
                {
                    Solid(net, P(end * 1.53f, .91f, 0), P(.1f, 1.82f, .11f), Teak);
                    Box(net, P(end * 1.53f, .055f, 0), P(.16f, .11f, .76f), Teak);
                }
                Blocker(net, P(0, .8f, 0), P(3, 1.6f, .12f));
                Vector3 Knot(int i, int j) => P((i - 9) / 6f, 1.36f + .004f * (i - 9) * (i - 9) - .124f * j, 0);
                for (int i = 0; i < 18; i++)
                {
                    Line(net, Knot(i, 0), Knot(i + 1, 0), .025f, Hemp);
                    if (i % 2 == 1) Ball(net, Knot(i, 0), P(.13f, .085f, .085f), i % 4 == 1 ? Hemp : c);
                    for (int j = 0; j < 9; j++)
                    {
                        int d = (i + j) % 2;
                        Line(net, Knot(i, j + d), Knot(i + 1, j + 1 - d), .012f, c);
                    }
                }
                float x = -4.8f + s * .29f;
                Ball(g, P(x, .38f, 3.9f), P(.48f, .52f, .48f), s < 0 ? Rust : Sun);
                Disc(g, P(x, .38f, 3.9f), .49f, .09f, Milk);
                Hoop(g, P(x, .69f, 3.9f), .06f, .018f, Cast);
                Box(g, P(-1.7f + s * .53f, .24f, 2.6f), P(.21f, .24f, 1.45f), Teak);
            }
            for (int i = 0; i < 3; i++)
            {
                Crate(g, P(1.11f, .12f + .26f * i, 2.72f), i == 1 ? Sun : Sea);
                Put(g, "Kangal", Tube(Arc(Vector3.zero, .37f, 0, 345, 23), .044f, 8, true),
                    Paint(Hemp), P(-4.52f, .164f + i * .088f, 2.34f));
            }
            Blocker(g, P(1.11f, .51f, 2.72f), P(.74f, .78f, .5f));
            var old = Group(g, "Eski çapa", P(-1, .1535f, 4.08f));
            old.localRotation = Quaternion.Euler(90, 0, 0);
            AnchorGear(old);
            var hull = Group(g, "Ters sandal", P(-1.7f, .66f, 2.6f));
            hull.localRotation = Quaternion.Euler(180, 0, 0);
            hull.localScale = P(3.4f / 5.6f, .5f, .62f);
            Keel(hull, Sea, Milk);
            Blocker(g, P(-1.7f, .5f, 2.6f), P(3.4f, .76f, 1.24f));
        }

        // Her kesit omurgadan bordaya doğru genişler. Baş ve kıçta güverte yükselir.
        static void Keel(Transform p, int body, int trim)
        {
            float[] xs = { -2.8f, -2.25f, -1.4f, 0, 1.3f, 2, 2.52f, 2.8f };
            float[] widths = { .59f, .88f, 1, 1, .94f, .72f, .34f, .04f };
            float[] lift = { .12f, .04f, 0, 0, 0, .08f, .23f, .37f };
            var vertices = new List<Vector3>();
            var faces = new List<int>[] { new(), new(), new(), new() };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i], w = widths[i], h = lift[i];
                Vector3 V(float y, float z) => P(x, y + h, z * w);
                int a = vertices.Count;
                vertices.AddRange(new[] { V(-.45f, -.27f), V(-.45f, .27f), V(-.09f, .84f),
                    V(.45f, 1), V(.6f, 1), V(.6f, -1), V(.45f, -1), V(-.09f, -.84f) });
                if (i > 0) for (int j = 0; j < 8; j++)
                {
                    int b = a + j, d = a + (j + 1) % 8;
                    int m = j == 4 ? 3 : j == 3 || j == 5 ? 2 : j == 2 || j == 6 ? 1 : 0;
                    faces[m].AddRange(new[] { b - 8, b, d, b - 8, d, d - 8 });
                }
                if (i == 0 || i == xs.Length - 1)
                    for (int j = 1; j < 7; j++)
                        faces[1].AddRange(i == 0 ? new[] { a, a + j, a + j + 1 } : new[] { a, a + j + 1, a + j });
            }
            var mesh = new Mesh { name = "Karina ve borda", subMeshCount = 4 };
            mesh.SetVertices(vertices);
            for (int i = 0; i < 4; i++) mesh.SetTriangles(faces[i], i);
            mesh.RecalculateNormals();
            Put(p, "Gövde", mesh, Paint(body)).GetComponent<MeshRenderer>().sharedMaterials =
                new[] { Paint(0x763a2c), Paint(body), Paint(trim), Paint(0xbf8952) };
        }

        static void Taka(Transform boat, int look, System.Random r)
        {
            int body = look == 0 ? 0x286bad : look == 1 ? Rust : 0x20775c;
            int trim = look == 2 ? Sun : Milk;
            string title = look == 0 ? "HACER" : look == 1 ? "POYRAZ" : "KISMET";
            Keel(boat, body, trim);
            Blocker(boat, P(-.1f, .15f, 0), P(4.85f, .9f, 1.75f));
            Solid(boat, P(.45f, 1.22f, 0), P(1.38f, 1.24f, 1.32f), Milk);
            Box(boat, P(.45f, 1.9f, 0), P(1.55f, .12f, 1.51f), body);
            foreach (int s in Flanks)
            {
                var side = Group(boat, "Kamara", P(.45f, .6f, s * .66f), s < 0 ? 0 : 180);
                foreach (int j in Flanks)
                {
                    Box(side, P(.31f * j, .87f, -.018f), P(.57f, .52f, .036f), Navy);
                    Box(side, P(.31f * j, .87f, -.045f), P(.49f, .44f, .018f), 0x70acbd);
                }
                Box(side, P(0, .34f, -.024f), P(1.24f, .32f, .048f), Navy);
                Sign(side, title, P(0, .34f, -.056f), .2f, Rgb(trim));
                Box(boat, P(1.16f, 1.47f, s * .3f), P(.04f, .52f, .54f), Navy);
                Box(boat, P(1.19f, 1.47f, s * .3f), P(.02f, .44f, .46f), 0x70acbd);
                foreach (float x in new[] { -1.32f, -.32f, .68f })
                {
                    float y = .22f + .05f * (float)r.NextDouble();
                    Line(boat, P(x, .6f, s * .98f), P(x, y + .2f, s * 1.07f), .025f, Hemp);
                    Hoop(boat, P(x, y, s * 1.07f), .205f, .069f, 0x23292c);
                }
            }
            Disc(boat, P(.26f, 2.57f, 0), .062f, 1.22f, Teak);
            Box(boat, P(-.056f, 2.97f, 0), P(.57f, .31f, .025f), Rust);
            Box(boat, P(-.056f, 2.97f, 0), P(.56f, .064f, .036f), trim);
            Crate(boat, P(-.77f, .6f, -.38f), Sun);
            Crate(boat, P(-.77f, .6f, .38f), Sea);
            Ball(boat, P(-1.85f, 1.007f, 0), P(.96f, .74f, 1.17f), 0x35685b);
            for (int i = -2; i <= 2; i++)
            {
                float k = Mathf.Sqrt(1 - i * i * .12f);
                var loop = Put(boat, "Ağ bağı", Tube(Arc(Vector3.zero, .49f, 0, 345, 23), .018f, 6, true),
                    Paint(Hemp), P(-1.85f, 1.007f, i * .203f));
                loop.localRotation = Quaternion.Euler(90, 0, 0);
                loop.localScale = P(k, 1, .77f * k);
            }
        }
    }
}
