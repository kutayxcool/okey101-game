using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Risk - Rich'in girişi, meydanı, masaları, makineleri ve insanları.
    internal static partial class RiskRich
    {
        internal const float Ground = 0f;

        // ---------- Fuaye: kapı, vestiyer, vezne, ödül arabası ----------

        static void Foyer(Transform k, Transform live, HouseLayout d, RiskLife life)
        {
            var ivory = Stucco(Ivory);
            // Vestiyer ile vezneyi fuayeden ayıran duvarlar; üstleri altın kornişli.
            foreach (var (x, dir) in new[] { (14.2f, 1f), (25.8f, -1f) })
            {
                Wall(k, false, x, 0, 4.6f, 0, 1.15f, .18f, BlackMarble, 2.4f, "Lambri");
                Wall(k, false, x, 0, 4.6f, 1.15f, 4.4f, .18f, ivory, 3, "Duvar");
                Soft(k, P(x, 4.46f, 2.3f), P(.34f, .16f, 4.7f), .03f, Gold, "Korniş");
                Soft(k, P(x, 2.25f, 4.66f), P(.36f, 4.5f, .16f), .03f, BlackMarbleSmall, "Duvar başı");
                for (int i = -1; i <= 1; i++) Block(k, P(x + i * .09f, 2.3f, 4.745f), P(.024f, 4.1f, .012f), Gold, 0xd2a142);
                foreach (int s in new[] { -1, 1 })
                {
                    Trim(k, false, x + s * .09f, s, 0, 4.6f, 1.17f, .09f, .05f);
                    Trim(k, false, x + s * .09f, s, 0, 4.6f, .10f, .20f, .04f);
                }
                // Fuayeye bakan altın çerçeveli ışınlı pano ve önünde vazo.
                var g = Group(k, "Pano", P(x + dir * .095f, 2.75f, 2.3f), dir * 90);
                Put(g, "Yüz", Flat, Panel, P(0, 0, .012f)).localScale = P(2.4f, 2.6f, 1);
                foreach (int s in new[] { -1, 1 }) { Block(g, P(s * 1.2f, 0, .02f), P(.07f, 2.67f, .05f), Gold, 0xd2a142); Block(g, P(0, s * 1.3f, .02f), P(2.47f, .07f, .05f), Gold, 0xd2a142); }
                Put(k, "Vazo", Turned(new Vector2(0, 760), new Vector2(120, 760), new Vector2(140, 790), new Vector2(150, 740), new Vector2(95, 640), new Vector2(230, 420), new Vector2(210, 200), new Vector2(110, 40), new Vector2(150, 0), new Vector2(0, 0)), Finish(0x0f5a42, .9f), P(x + dir * .55f, .42f, 2.3f));
                Soft(k, P(x + dir * .55f, .21f, 2.3f), P(.52f, .42f, .52f), .03f, BlackMarbleSmall, "Vazo kaidesi");
                Bouquet(k, P(x + dir * .55f, 1.14f, 2.3f), .55f, Mathf.RoundToInt(x));
                Blocker(k, P(x + dir * .55f, .8f, 2.3f), P(.55f, 1.6f, .55f));
            }
            Chandelier(k, P(20, High - .02f, 3.2f), 2.6f, 1.0f, 12);

            Entrance(k, live, life);
            Cloakroom(k, live, life);
            Cage(k, live, life);
            PrizeCar(k, live, life);
        }

        // Kocaman çiçek demeti.
        internal static void Bouquet(Transform k, Vector3 at, float size, int seed)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < 26; i++)
            {
                var dir = Quaternion.Euler(-(float)r.NextDouble() * 75, (float)r.NextDouble() * 360, 0) * Vector3.forward;
                var tip = at + new Vector3(dir.x, Mathf.Abs(dir.y) * 1.1f + .18f, dir.z) * size;
                Line(k, at, tip, .012f, 0x2f6a34);
                int petal = new[] { 0xf4ead6, 0xc41830, 0xf4ead6, 0xe8b0b8 }[i % 4];
                Ball(k, tip, Vector3.one * (.10f + .05f * (float)r.NextDouble()), petal);
                Ball(k, tip + Vector3.up * .03f, Vector3.one * .055f, (petal & 0xfefefe) >> 1);
                if (i % 2 == 0) Ball(k, Vector3.Lerp(at, tip, .6f), P(.13f, .03f, .09f), 0x2c6a36);
            }
        }

        static void Entrance(Transform k, Transform live, RiskLife life)
        {
            // Söve: basamaklı siyah mermer ve altın; üstünde yarım güneş.
            foreach (int s in new[] { -1, 1 })
            {
                Soft(k, P(20 + s * 1.96f, 1.6f, .04f), P(.34f, 3.2f, .34f), .03f, BlackMarbleSmall, "Söve");
                Soft(k, P(20 + s * 1.80f, 1.6f, .08f), P(.07f, 3.2f, .22f), .015f, Gold, "Söve altını");
            }
            Soft(k, P(20, 3.24f, .06f), P(4.3f, .22f, .36f), .03f, Gold, "Kapı üstü");
            for (int i = -6; i <= 6; i++)
            {
                var ray = Block(k, P(20, 3.32f, .06f) + Quaternion.Euler(0, 0, -i * 13.5f) * P(0, 1.02f, 0), P(.10f, i % 2 == 0 ? 1.50f : 1.15f, .05f), i % 2 == 0 ? Gold : Paint(0xffd98a, true), 0xd2a142);
                ray.localEulerAngles = P(0, 0, -i * 13.5f);
            }
            Disc(k, P(20, 3.36f, .08f), .72f, .08f, 0xd2a142).localEulerAngles = P(90, 0, 0);
            Soft(k, P(20, 3.24f, .25f), P(.80f, .17f, .03f), .01f, Finish(0x0e2a20, .4f), "Çıkış levhası");
            Sign(k, "ÇIKIŞ", P(20, 3.24f, .27f), .12f, new Color(.72f, 1, .82f), 180);
            // Kanatlar: camlı, altın çerçeveli, uzun kollu; RiskLife açıp kapatır.
            foreach (int s in new[] { -1, 1 })
            {
                var hinge = Root(live, s < 0 ? "Sol kanat" : "Sağ kanat", P(20 + s * 1.76f, 0, 0));
                float c = -s * .87f;
                var door = Root(hinge, "Kanat", P(c, 0, 0));
                foreach (int e in new[] { -1, 1 })
                {
                    Soft(door, P(e * .80f, 1.55f, 0), P(.13f, 3.06f, .08f), .02f, Gold, "Dikme");
                    Soft(door, P(0, 1.55f + e * 1.46f, 0), P(1.72f, .15f, .08f), .02f, Gold, "Kayıt");
                }
                Soft(door, P(0, .46f, 0), P(1.5f, .62f, .06f), .015f, BlackMarbleSmall, "Alt tabla");
                Soft(door, P(0, .82f, 0), P(1.62f, .10f, .08f), .02f, Gold, "Kayıt");
                Block(door, P(0, 1.94f, 0), P(1.5f, 2.2f, .02f), Paint(0x3a2a12, true), 0x3a2a12);
                foreach (int f in new[] { -1, 1 })
                {
                    // Camın üstünde altın yelpaze şebeke.
                    for (int i = -3; i <= 3; i++)
                    {
                        float end = Mathf.Min(.74f / Mathf.Max(.01f, Mathf.Abs(Mathf.Sin(i * 13 * Mathf.Deg2Rad))), 2.04f / Mathf.Cos(i * 13 * Mathf.Deg2Rad));
                        var bar = Block(door, P(0, .90f, f * .018f) + Quaternion.Euler(0, 0, -i * 13) * P(0, end / 2, 0), P(.018f, end, .012f), Gold, 0xd2a142);
                        bar.localEulerAngles = P(0, 0, -i * 13);
                    }
                    foreach (float r in new[] { .55f, 1.05f }) Put(door, "Yay", Tube(Arc(Vector3.zero, r, r < .8f ? -40 : -38, r < .8f ? 40 : 38, 16), .010f, 6), Gold, P(0, .90f, f * .018f)).localEulerAngles = P(-90, 0, 0);
                    Put(door, "Kol", Tube(Smooth(5, P(s * -.70f, 1.0f, f * .05f), P(s * -.70f, 1.05f, f * .11f), P(s * -.70f, 1.5f, f * .12f), P(s * -.70f, 1.95f, f * .11f), P(s * -.70f, 2.0f, f * .05f)), .022f, 8), Finish(0xf0d48a, .85f, .5f));
                }
                Weld(hinge, 0);
                var box = hinge.gameObject.AddComponent<BoxCollider>();
                box.center = P(c, 1.55f, 0);
                box.size = P(1.74f, 3.1f, .10f);
                life.Doors[s < 0 ? 0 : 1] = hinge;
            }
        }

        static void Cloakroom(Transform k, Transform live, RiskLife life)
        {
            var g = Group(k, "Vestiyer", P(10.9f, 0, 0));
            Counter(g, 5.6f, 3.9f, "V E S T İ Y E R", 0x0e5a41);
            // Askılarda takım elbiseler ve kürkler.
            Block(g, P(0, 2.2f, .12f), P(5.9f, 4.0f, .02f), Finish(0x4a1420, .3f), 0x4a1420);
            foreach (float y in new[] { 1.95f, 3.45f })
            {
                Put(g, "Askı borusu", Tube(new[] { P(-2.9f, y, .62f), P(2.9f, y, .62f) }, .022f, 8), Gold);
                var r = new System.Random(Mathf.RoundToInt(y * 10));
                int[] cloths = { 0x101014, 0x1b2440, 0x16161a, 0x3a2418, 0xd8d0c0, 0x4a1020, 0x101014, 0x5a4a38 };
                for (float x = -2.7f; x < 2.75f; x += .24f + .06f * (float)r.NextDouble())
                {
                    int cloth = cloths[r.Next(cloths.Length)];
                    float h = .92f + .22f * (float)r.NextDouble(), turn = 76 + 24 * (float)r.NextDouble();
                    var suit = Group(g, "Takım", P(x, y - .10f, .62f), turn);
                    Put(suit, "Çengel", Tube(new[] { P(0, .12f, 0), P(.02f, .09f, 0), P(0, .03f, 0) }, .005f, 5), Gold);
                    Put(suit, "Ceket", Loft((-.23f, .03f, -.12f, -.05f, 2.6f), (-.17f, .055f, -h * .72f, -.02f, 3), (0, .075f, -h, .03f, 3), (.17f, .055f, -h * .72f, -.02f, 3), (.23f, .03f, -.12f, -.05f, 2.6f)), Finish(cloth, .22f));
                    Block(suit, P(0, -.14f, .074f), P(.10f, .24f, .01f), Finish(0xefece4, .3f), 0xefece4);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                // Rafta şapkalar.
                float x = -2.4f + i * .95f;
                Put(g, "Şapka", Turned(new Vector2(0, 118), new Vector2(82, 112), new Vector2(96, 90), new Vector2(98, 12), new Vector2(170, 8), new Vector2(172, 0), new Vector2(0, 0)), Finish(i % 2 == 0 ? 0x16161a : 0x6a5a48, .3f), P(x, 3.78f, .52f));
                Disc(g, P(x, 3.81f, .52f), .205f, .022f, i % 2 == 0 ? 0x5a1420 : 0x2a2018);
            }
            Soft(g, P(0, 3.75f, .5f), P(5.8f, .05f, .5f), .015f, Dark, "Şapka rafı");
            // Tezgâhta pirinç zil ve numaralı fişler.
            Put(g, "Zil", Turned(new Vector2(0, 62), new Vector2(12, 60), new Vector2(14, 48), new Vector2(52, 40), new Vector2(66, 12), new Vector2(66, 0), new Vector2(0, 0)), Finish(0xf0d48a, .9f, .5f), P(.9f, 1.13f, 3.82f));
            for (int i = 0; i < 5; i++) Disc(g, P(-1.5f + i * .09f, 1.137f, 3.8f + i % 2 * .05f), .06f, .008f, 0xd2a142);
            var who = Stand(live, "Vestiyer görevlisi", P(10.9f, 0, 3.02f), 0, 2, 4, 2, 3);
            life.CoatCheck = who;
        }

        // Fuayeye açılan mermer tezgâh; arkası -Z.
        static void Counter(Transform g, float w, float z, string title, int glow)
        {
            Soft(g, P(0, .53f, z), P(w, 1.06f, .54f), .03f, BlackMarbleSmall, "Tezgâh");
            int n = Mathf.RoundToInt(w / .62f);
            for (int i = 0; i < n; i++)
            {
                float x = (i + .5f - n / 2f) * w / n;
                Block(g, P(x, .54f, z + .275f), P(w / n * .66f, .70f, .015f), Paint(glow, true), glow);
                Block(g, P(x + w / n / 2, .54f, z + .278f), P(.045f, .92f, .03f), Gold, 0xd2a142);
            }
            Soft(g, P(0, 1.09f, z), P(w + .12f, .08f, .70f), .02f, BlackMarbleSmall, "Tezgâh üstü");
            Put(g, "Kenar", Tube(new[] { P(-w / 2 - .06f, 1.09f, z + .36f), P(w / 2 + .06f, 1.09f, z + .36f) }, .024f, 8), Gold);
            // Üstte taşıyıcı kiriş ve tabela.
            Soft(g, P(0, 3.95f, z + .30f), P(6.5f, .78f, .24f), .04f, BlackMarbleSmall, "Alınlık");
            foreach (float y in new[] { 3.56f, 4.34f }) Soft(g, P(0, y, z + .30f), P(6.5f, .07f, .30f), .02f, Gold, "Alınlık altını");
            Sign(g, title, P(0, 3.95f, z + .425f), .42f, new Color(1, .86f, .46f), 180);
            for (int i = 0; i < 25; i++) Ball(g, P(-3.0f + i * .25f, 3.66f, z + .425f), Vector3.one * .06f, 0xffe6b0, true);
            Blocker(g, P(0, 1.2f, z), P(6.5f, 2.4f, .70f));
            Piece(g, P(-3.25f, .001f, .1f), P(3.25f, .014f, z - .3f), Planks, 1.4f, false, "Döşeme");
        }

        static void Cage(Transform k, Transform live, RiskLife life)
        {
            var g = Group(k, "Vezne", P(29.2f, 0, 0));
            Counter(g, 5.6f, 3.9f, "V E Z N E", 0x7a5210);
            // Altın parmaklık: üç gişe açıklığı.
            for (int i = 0; i <= 56; i++)
            {
                float x = -2.8f + i * .1f, gap = Mathf.Abs(Mathf.Repeat(x + 2.8f + .933f, 1.867f) - .933f);
                float low = gap < .36f ? 1.72f + .10f * Mathf.Cos(gap / .36f * Mathf.PI / 2) : 1.13f;
                Block(g, P(x, (low + 3.52f) / 2, 3.98f), P(.018f, 3.52f - low, .018f), Gold, 0xd2a142);
            }
            foreach (float y in new[] { 1.86f, 2.9f }) Block(g, P(0, y, 3.98f), P(5.7f, .035f, .035f), Gold, 0xd2a142);
            for (int s = -1; s <= 1; s++)
            {
                float x = s * 1.867f;
                Soft(g, P(x, 2.05f, 4.0f), P(.86f, .24f, .03f), .012f, Finish(0x0e2a20, .4f), "Gişe levhası");
                Sign(g, new[] { "BOZDUR", "FİŞ AL", "BOZDUR" }[s + 1], P(x, 2.05f, 4.025f), .13f, new Color(1, .90f, .6f), 180);
                Soft(g, P(x, 1.145f, 4.0f), P(.52f, .03f, .34f), .012f, Finish(0xc9ced2, .9f, .5f), "Para tepsisi");
            }
            // Arkada fiş rafları ve kasa dairesinin çelik kapısı.
            int[] tones = { 0xe8e4d8, 0xa01822, 0x1f3f8a, 0x14603c, 0x16161a, 0xc8952a, 0x6a2a9e };
            foreach (float x in new[] { -2.15f, 2.15f })
            {
                Soft(g, P(x, 1.5f, .28f), P(1.7f, 2.9f, .30f), .02f, Dark, "Fiş dolabı");
                for (int row = 0; row < 6; row++)
                {
                    Block(g, P(x, .34f + row * .46f, .45f), P(1.6f, .03f, .20f), Gold, 0xd2a142);
                    for (int c = 0; c < 11; c++)
                        Disc(g, P(x - .72f + c * .144f, .36f + row * .46f + .11f + .03f * ((c * 7 + row * 3) % 4), .46f), .10f, .22f + .06f * ((c * 7 + row * 3) % 4), tones[(row + c / 3) % 7]).GetComponent<Renderer>().sharedMaterial = Finish(tones[(row + c / 3) % 7], .5f);
                }
            }
            var steel = Finish(0xb9bec2, .88f, .5f);
            Disc(g, P(0, 1.55f, .16f), 2.5f, .16f, 0x8d9398).localEulerAngles = P(90, 0, 0);
            var vault = Disc(g, P(0, 1.55f, .30f), 2.15f, .16f, 0xb9bec2);
            vault.localEulerAngles = P(90, 0, 0);
            vault.GetComponent<Renderer>().sharedMaterial = steel;
            for (int i = 0; i < 16; i++) Ball(g, P(0, 1.55f, .37f) + Quaternion.Euler(0, 0, i * 22.5f) * P(.95f, 0, 0), Vector3.one * .10f, 0x8d9398);
            Put(g, "Dümen", Tube(Arc(Vector3.zero, .42f, 0, 350, 35), .03f, 8, true), Gold, P(0, 1.55f, .48f)).localEulerAngles = P(90, 0, 0);
            for (int i = 0; i < 3; i++) Block(g, P(0, 1.55f, .48f), P(.05f, .84f, .04f), Gold, 0xd2a142).localEulerAngles = P(0, 0, i * 60);
            Disc(g, P(0, 1.55f, .48f), .18f, .12f, 0xd2a142).localEulerAngles = P(90, 0, 0);
            // Tezgâhta para desteleri.
            for (int i = 0; i < 12; i++)
            {
                var wad = Group(g, "Deste", P(-.95f + i % 4 * .10f, 1.145f + i / 4 * .026f, 3.70f), i * 23 % 17 - 8);
                Block(wad, default, P(.085f, .025f, .17f), Finish(0x7f9b72, .15f), 0x7f9b72);
                Block(wad, P(0, .001f, 0), P(.087f, .026f, .03f), Paint(0xe8e0c6), 0xe8e0c6);
            }
            life.Cashier = Stand(live, "Veznedar", P(29.2f, 0, 3.05f), 0, 1, 4, 2);
        }

        static void PrizeCar(Transform k, Transform live, RiskLife life)
        {
            Put(k, "Kaide", Turned(new Vector2(0, 260), new Vector2(2180, 260), new Vector2(2230, 230), new Vector2(2260, 60), new Vector2(2300, 40), new Vector2(2300, 0), new Vector2(0, 0)), Finish(Onyx, .92f), P(36.4f, 0, 2.75f));
            Put(k, "Kaide halkası", Tube(Hoop(P(36.4f, .25f, 2.75f), 2.21f), .03f, 8, true), Gold);
            for (int i = 0; i < 30; i++) Ball(k, P(36.4f, .14f, 2.75f) + Quaternion.Euler(0, i * 12, 0) * P(0, 0, 2.26f), Vector3.one * .07f, 0xffe6b0, true);
            var turn = Root(live, "Döner tabla", P(36.4f, .26f, 2.75f));
            Put(turn, "Tabla", Turned(new Vector2(0, 30), new Vector2(2120, 30), new Vector2(2140, 20), new Vector2(2140, 0)), Finish(0xc9ced2, .92f, .45f));
            for (int i = 0; i < 24; i++) Block(turn, Quaternion.Euler(0, i * 15, 0) * P(0, .032f, 1.5f), P(.02f, .004f, 1.1f), Gold, 0xd2a142).localEulerAngles = P(0, i * 15, 0);
            Automobile(turn, P(0, .03f, 0), 0, 0xa8101c, CarStyle.Sport);
            foreach (var b in turn.GetComponentsInChildren<BoxCollider>()) Object.DestroyImmediate(b);
            Weld(turn, 0);
            life.Turntable = turn;
            // Altın direkler ve kadife halat.
            var posts = new List<Vector3>();
            for (int i = 0; i < 9; i++) posts.Add(P(36.4f, 0, 2.75f) + Quaternion.Euler(0, -76 + i * 19, 0) * P(0, 0, 2.75f));
            Ropes(k, posts, 0x0e5a41);
            var sign = Group(k, "Ödül levhası", P(33.75f, 0, 5.0f), -28);
            Disc(sign, P(0, .55f, 0), .04f, 1.1f, 0xd2a142);
            Disc(sign, P(0, .02f, 0), .36f, .04f, 0xd2a142);
            Soft(sign, P(0, 1.32f, 0), P(.86f, .54f, .04f), .015f, Gold, "Çerçeve");
            foreach (int s in new[] { -1, 1 })
            {
                Block(sign, P(0, 1.32f, s * .022f), P(.80f, .48f, .004f), Finish(0x0b0d12, .6f), 0x0b0d12);
                Sign(sign, "BÜYÜK İKRAMİYE", P(0, 1.42f, s * .027f), .085f, new Color(1, .86f, .46f), s > 0 ? 180 : 0);
                Sign(sign, "Kuledeki makinede", P(0, 1.27f, s * .027f), .055f, new Color(.95f, .93f, .88f), s > 0 ? 180 : 0);
                Sign(sign, "üç taç yan yana gelsin", P(0, 1.19f, s * .027f), .055f, new Color(.95f, .93f, .88f), s > 0 ? 180 : 0);
            }
        }

        internal static void Ropes(Transform k, List<Vector3> posts, int cloth)
        {
            foreach (var q in posts)
            {
                Put(k, "Direk", Turned(new Vector2(0, 990), new Vector2(30, 980), new Vector2(42, 950), new Vector2(30, 920), new Vector2(18, 905), new Vector2(18, 50), new Vector2(150, 34), new Vector2(160, 0), new Vector2(0, 0)), Gold, q);
                Blocker(k, q + Vector3.up * .5f, P(.18f, 1, .18f));
            }
            for (int i = 0; i + 1 < posts.Count; i++)
            {
                Vector3 a = posts[i] + Vector3.up * .87f, b = posts[i + 1] + Vector3.up * .87f, mid = (a + b) / 2 + Vector3.down * .20f;
                Put(k, "Halat", Tube(Smooth(8, a, Vector3.Lerp(a, mid, .55f) + Vector3.down * .06f, mid, Vector3.Lerp(b, mid, .55f) + Vector3.down * .06f, b), .024f, 8), Finish(cloth, .3f));
                var fence = Root(k, "Engel", (posts[i] + posts[i + 1]) / 2 + Vector3.up * .5f);
                fence.localRotation = Quaternion.LookRotation(b - a);
                fence.gameObject.AddComponent<BoxCollider>().size = P(.08f, 1, Vector3.Distance(a, b));
            }
        }

        // ---------- Dışarısı ----------

        static void Outside(Transform k, Transform live, Transform lamps, RiskLife life)
        {
            var r = new System.Random(777);
            const float Curb = -6.6f, Far = -14.2f;
            for (int i = 0; i < 13; i++) Piece(k, P(-9 + i * 4.5f, -.3f, Curb), P(-4.5f + i * 4.5f, 0, -.22f), Plaza, 2.4f, true, "Meydan");
            for (int i = 0; i < 8; i++)
            {
                float a = -16 + i * 9f;
                Piece(k, P(a, -.4f, Far), P(a + 9, -.12f, Curb), Asphalt, 5, true, "Cadde");
                Piece(k, P(a, -.3f, Far - 2.6f), P(a + 9, 0, Far), Pavers, 1.2f, true, "Karşı kaldırım");
            }
            foreach (float z in new[] { Curb - .04f, Far + .04f }) Box(k, P(20, -.055f, z), P(72, .12f, .18f), 0x9a968e);
            for (float x = -15; x < 56; x += 5) Box(k, P(x, -.117f, (Curb + Far) / 2), P(2.6f, .006f, .12f), 0xd9d3b8);
            foreach (float x in new[] { -8.6f, 48.6f })
            {
                Blocker(k, P(x, 1.5f, -3.3f), P(.5f, 3, 6.6f));
                // Kumarhanenin yanlarını arka bahçeden ayıran siyah mermer duvar.
                Piece(k, P(x < 0 ? -9.2f : 40.3f, 0, -.05f), P(x < 0 ? -.3f : 49.4f, 3.4f, .3f), Finish(Onyx, .8f), 2, true, "Yan duvar");
                Piece(k, P(x < 0 ? -9.2f : 40.3f, 3.4f, -.10f), P(x < 0 ? -.3f : 49.4f, 3.52f, .35f), Gold, 1, false, "Yan duvar silmesi");
                // Meydanın iki ucunda alçak mermer duvar ve top ağaçlar.
                Soft(k, P(x, .45f, -3.4f), P(.5f, .9f, 6.2f), .04f, Finish(Onyx, .8f), "Bahçe duvarı");
                foreach (float z in new[] { -5.6f, -3.4f, -1.2f }) { Disc(k, P(x, 1.1f, z), .06f, .5f, 0x4a3a2a); Ball(k, P(x, 1.65f, z), Vector3.one * .95f, 0x1f5a30); }
            }

            Facade(k, lamps);
            Hull(k, lamps);
            Fountain(k, live, lamps, life);
            BusStop.Build(k, lamps, P(5.5f, 0, -5.85f), 180, "RISK - RICH", CareerMode.OpenBus);
            // Taksi durağı.
            var cab = Automobile(k, P(35.5f, -.12f, -7.7f), 180, 0xf2b81c, CarStyle.Sedan, true);
            var hail = cab.gameObject.AddComponent<HouseInteractable>();
            hail.DynamicPrompt = () => CareerMode.State.OwnsCar ? "Taksi: senin araban var zaten" : CareerMode.State.BusRuns ? "Taksi gece yarısından sonra çalışır, durak ileride" : "Taksiye bin";
            hail.Use = () => { if (!CareerMode.State.OwnsCar && !CareerMode.State.BusRuns) CareerMode.OpenBus(); };
            var post = Group(k, "Taksi levhası", P(38.6f, 0, -6.1f));
            Disc(post, P(0, 1.25f, 0), .06f, 2.5f, 0x2a2c30);
            Soft(post, P(0, 2.55f, 0), P(.9f, .42f, .08f), .02f, Paint(0xffc928, true), "Levha");
            foreach (float yaw in new[] { 0f, 180f }) Sign(post, "TAKSİ", P(0, 2.55f, yaw == 0 ? -.045f : .045f), .22f, new Color(.1f, .07f, .02f), yaw);
            // Kapı önünde duran şık arabalar.
            Automobile(k, P(26.6f, -.12f, -7.7f), 180, 0x0c0e14, CarStyle.Sedan);
            Automobile(k, P(13.4f, -.12f, -7.7f), 180, 0xe9e4d8, CarStyle.Sport);
            // Kırmızı halı ve halatlar.
            Floor(k, 18.2f, 21.8f, -2.9f, -.2f, .014f, .012f, Tint(PlaceKit.Carpet, 0xffffff), 2, "Kırmızı halı");
            Ropes(k, new List<Vector3> { P(17.9f, 0, -2.8f), P(17.9f, 0, -1.6f) }, 0x9a121c);
            Ropes(k, new List<Vector3> { P(22.1f, 0, -2.8f), P(22.1f, 0, -1.6f) }, 0x9a121c);
            foreach (float x in new[] { -1f, 3f, 7f, 11f, 29f, 33f, 37f, 41f }) Palm(k, P(x, 0, -1.35f), 4.6f);
            foreach (float x in new[] { -4f, 16.6f, 23.4f, 44f }) Lantern(k, lamps, P(x, 0, -6.2f));
            // Karşı cadde: gece ışıklı şehir.
            int[] colors = { 0x8a8478, 0x9a9488, 0x7a7e84, 0xa08a6a, 0x8a7a72 };
            float at = -16;
            for (int i = 0; at < 54; i++)
            {
                float w = 9 + r.Next(5);
                if (at + w > 47) w = 56 - at;
                Building(k, "Karşı bina", P(at + w / 2, 0, Far - 2.6f), 0, w, 9, 4 + i % 3, colors[i % colors.Length], r, i % 2 == 1 ? StreetKit.Ground.Shop : StreetKit.Ground.Door);
                at += w + .02f;
            }
        }

        // Çift küreli altın fener.
        static void Lantern(Transform k, Transform lamps, Vector3 foot)
        {
            var g = Group(k, "Fener", foot);
            Put(g, "Direk", Turned(new Vector2(0, 3300), new Vector2(40, 3290), new Vector2(36, 600), new Vector2(90, 560), new Vector2(90, 80), new Vector2(170, 50), new Vector2(170, 0), new Vector2(0, 0)), Finish(0x15171c, .7f));
            foreach (float y in new[] { .58f, 2.9f }) Disc(g, P(0, y, 0), .16f, .05f, 0xd2a142);
            Put(g, "Kol", Tube(Smooth(6, P(-.55f, 3.35f, 0), P(-.35f, 3.12f, 0), P(0, 3.05f, 0), P(.35f, 3.12f, 0), P(.55f, 3.35f, 0)), .026f, 8), Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Ball(g, P(s * .55f, 3.55f, 0), Vector3.one * .34f, 0xe8dcc0);
                Ball(lamps, foot + P(s * .55f, 3.55f, 0), Vector3.one * .36f, 0xffe2a8, true);
            }
            Lamp(lamps, foot + P(0, 3.5f, 0), 5.5f, new Color(1, .82f, .55f), 10);
            Blocker(g, P(0, 1, 0), P(.34f, 2, .34f));
        }

        // Yelpaze pencere; yüzü yerel -Z'ye bakar.
        static void Fanlight(Transform k, Vector3 at, float yaw)
        {
            var w = Group(k, "Pencere", at, yaw);
            Block(w, P(0, 0, .0f), P(2.3f, 5.6f, .03f), Paint(0x4a3410, true), 0x4a3410);
            // Işınlar tabandaki yarım güneşten çıkar ve çerçevede biter.
            for (int i = -6; i <= 6; i++)
            {
                float a = i * 12.5f, end = Mathf.Min(1.12f / Mathf.Max(.01f, Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad))), 5.5f / Mathf.Cos(a * Mathf.Deg2Rad));
                var ray = Block(w, P(0, -2.75f, -.03f) + Quaternion.Euler(0, 0, -a) * P(0, (end + .42f) / 2, 0), P(.045f, end - .42f, .03f), i % 2 == 0 ? Gold : Paint(0xffd27a, true), 0xd2a142);
                ray.localEulerAngles = P(0, 0, -a);
            }
            foreach (float ring in new[] { .46f, 1.05f }) Put(w, "Yay", Tube(Arc(Vector3.zero, ring, -90, 90, 24), .028f, 6), Gold, P(0, -2.75f, -.04f)).localEulerAngles = P(-90, 0, 0);
            foreach (int s in new[] { -1, 1 }) { Block(w, P(s * 1.2f, 0, -.04f), P(.14f, 5.9f, .12f), Gold, 0xd2a142); Block(w, P(0, s * 2.9f, -.04f), P(2.54f, .14f, .12f), Gold, 0xd2a142); }
        }

        /// <summary>
        /// Binanın dışarıdan görünen gövdesi: yan ve arka duvarlar, dam ve altın kaburgalı kubbe. İçerideki salon uzaktan kapalıdır;
        /// bu kabuk sokağın her yerinden durur.
        /// </summary>
        static void Hull(Transform k, Transform lamps)
        {
            const float West = -.94f, East = 40.94f, Front = -.22f, Back = 32.94f, Top = 9.6f;
            var stone = Finish(0x1b1d23, .42f);
            var cream = Stucco(0xe6dcc4);
            void Side(bool alongX, float at, float a, float b)
            {
                Wall(k, alongX, at, a, b, 0, 1.2f, .12f, stone, 3, "Yan taban");
                Wall(k, alongX, at, a, b, 1.2f, Top, .12f, cream, 3, "Yan duvar");
                float to = at < 1 ? -1 : 1;
                foreach (var (y, h, dep) in new[] { (9.62f, .34f, .30f), (9.25f, .10f, .18f), (1.22f, .12f, .16f) })
                    for (float s = a; s < b - .01f; s += 4)
                    {
                        float e = Mathf.Min(b, s + 4), n = at + to * .06f, f = n + to * dep;
                        Piece(k, alongX ? P(s, y - h / 2, Mathf.Min(n, f)) : P(Mathf.Min(n, f), y - h / 2, s), alongX ? P(e, y + h / 2, Mathf.Max(n, f)) : P(Mathf.Max(n, f), y + h / 2, e), Gold, 1, false, "Yan korniş");
                    }
            }
            Side(false, West, Front, Back);
            Side(false, East, Front, Back);
            Side(true, Back, West - .06f, East + .06f);
            // Yan yüzler: siyah ayaklar, altın çizgiler ve sokaktaki gibi ışıklı pencereler.
            for (int i = 0; i <= 8; i++)
            {
                float z = .6f + i * 3.98f;
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s < 0 ? West : East;
                    Soft(k, P(x + s * .16f, 4.9f, z), P(.22f, 9.6f, .52f), .03f, stone, "Yan ayak");
                    Block(k, P(x + s * .28f, 5.2f, z), P(.02f, 8.2f, .06f), Gold, 0xd2a142);
                    if (i < 8 && i % 2 == 1) Fanlight(k, P(x + s * .08f, 4.8f, z + 1.99f), s < 0 ? 90 : -90);
                }
            }
            for (float x = 1.6f; x < 40; x += 4.1f) { Soft(k, P(x, 4.9f, Back + .16f), P(.52f, 9.6f, .22f), .03f, stone, "Arka ayak"); Block(k, P(x, 5.2f, Back + .28f), P(.06f, 8.2f, .02f), Gold, 0xd2a142); }
            Soft(k, P(28.2f, 1.25f, Back + .10f), P(1.5f, 2.5f, .10f), .02f, Finish(0x3a3d44, .4f), "Servis kapısı");
            // Dam: kubbenin dairesi açık kalır, içeriden bakınca kapanmaz.
            const float Gap = 8.2f;
            var roof = Finish(0x2a2c31, .12f);
            foreach (var (x0, x1, z0, z1) in new[] { (West, Heart.x - Gap, Front, Back), (Heart.x + Gap, East, Front, Back), (Heart.x - Gap, Heart.x + Gap, Front, Heart.z - Gap), (Heart.x - Gap, Heart.x + Gap, Heart.z + Gap, Back) })
                Floor(k, x0, x1, z0, z1, 9.45f, .10f, roof, 4, "Dam");
            Put(k, "Kasnak eteği", Turned(new Vector2(8050, 60), new Vector2(11700, 40), new Vector2(11700, 0)), roof, P(Heart.x, 9.42f, Heart.z));
            Put(k, "Kasnak", Turned(new Vector2(8080, 1000), new Vector2(8300, 1000), new Vector2(8300, 860), new Vector2(8160, 800), new Vector2(8160, 160), new Vector2(8340, 100), new Vector2(8340, 0)), cream, P(Heart.x, 9.44f, Heart.z));
            foreach (float y in new[] { 9.60f, 10.38f }) Put(k, "Kasnak halkası", Tube(Hoop(P(Heart.x, y, Heart.z), 8.30f), .07f, 8, true), Gold);
            var dome = new List<Vector2>();
            for (int i = 0; i <= 20; i++) { float a = i * 4.5f * Mathf.Deg2Rad; dome.Add(new Vector2(8120 * Mathf.Sin(a), 5150 * Mathf.Cos(a))); }
            Put(k, "Kubbe", Turned(dome.ToArray()), Finish(0x1f5a48, .62f, .25f), P(Heart.x, 10.42f, Heart.z));
            for (int i = 0; i < 16; i++)
            {
                var way = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                var rib = new List<Vector3>();
                for (int j = 0; j <= 14; j++) { float a = Mathf.Lerp(3, 90, j / 14f) * Mathf.Deg2Rad; rib.Add(P(Heart.x, 10.42f, Heart.z) + way * (8.15f * Mathf.Sin(a)) + Vector3.up * (5.18f * Mathf.Cos(a))); }
                Put(k, "Kaburga", Tube(rib, i % 2 == 0 ? .085f : .045f, 6), Gold);
                Ball(k, P(Heart.x, 10.0f, Heart.z) + way * 8.22f, Vector3.one * .20f, 0xffe2a8, true);
            }
            Put(k, "Alem", Turned(new Vector2(0, 2500), new Vector2(30, 2400), new Vector2(40, 1500), new Vector2(190, 1360), new Vector2(230, 1180), new Vector2(190, 1000), new Vector2(60, 880), new Vector2(330, 640), new Vector2(390, 420), new Vector2(330, 220), new Vector2(620, 60), new Vector2(620, 0)), Gold, P(Heart.x, 15.48f, Heart.z));
            // Kule damın üstünde de gövdelidir.
            foreach (var (half, top, z) in new[] { (6.38f, 12.6f, 4.0f), (4.58f, 15.2f, 3.0f), (2.88f, 17.6f, 2.0f) })
            {
                Piece(k, P(20 - half, 9.4f, Front - .02f), P(20 + half, top - .01f, z), stone, 3, false, "Kule arkası");
                Piece(k, P(20 - half - .08f, top, Front - .02f), P(20 + half + .08f, top + .215f, z + .06f), Gold, 1, false, "Kule arka kornişi");
                foreach (int s in new[] { -1, 1 }) Block(k, P(20 + s * (half + .01f), (9.6f + top) / 2, (Front + z) / 2), P(.03f, top - 10.4f, .10f), Paint(0xffd27a, true), 0xffd27a);
            }
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 6.6f, 14.6f }) Lamp(lamps, P(s < 0 ? -3.4f : 43.4f, 1.6f, z), 6, new Color(1, .76f, .44f), 10);
            Lamp(lamps, P(20, 16.4f, 5.4f), 7, new Color(1, .84f, .56f), 12);
        }

        static void Facade(Transform k, Transform lamps)
        {
            var stone = Finish(0x1b1d23, .42f);
            var cream = Stucco(0xe6dcc4);
            const float Z = -.22f;
            (float, float, float, float)[] door = { (18.2f, 21.8f, 0, 3.1f) };
            Wall(k, true, Z - .06f, -1, 41, 0, 1.2f, .12f, stone, 3, "Cephe tabanı", door);
            Wall(k, true, Z - .06f, -1, 41, 1.2f, 9.6f, .12f, cream, 3, "Cephe", door);
            // Kapı ağzının iç yüzleri: dış cephe ile iç duvar arasında kalan pay.
            foreach (float x in new[] { 18.14f, 21.86f }) Soft(k, P(x, 1.55f, -.16f), P(.14f, 3.1f, .36f), .02f, Gold, "Kasa");
            Soft(k, P(20, 3.14f, -.16f), P(3.9f, .12f, .36f), .02f, Gold, "Kasa");
            // Yan kanatlar: altın çerçeveli, içeriden ışıklı yelpaze pencereler.
            foreach (float x in new[] { 1.5f, 5.5f, 9.5f, 30.5f, 34.5f, 38.5f }) Fanlight(k, P(x, 4.8f, Z - .13f), 0);
            for (float x = -.5f; x <= 40.6f; x += 4)
                if (x < 12 || x > 28) { Soft(k, P(x, 4.9f, Z - .20f), P(.52f, 9.6f, .22f), .03f, stone, "Cephe ayağı"); Block(k, P(x, 5.2f, Z - .32f), P(.06f, 8.2f, .02f), Gold, 0xd2a142); }
            foreach (var (y, h, dep) in new[] { (9.62f, .34f, .30f), (9.25f, .10f, .18f), (1.22f, .12f, .16f) })
                for (int i = 0; i < 12; i++) { float a = -1.2f + i * 3.533f; if (y < 2 && a > 15 && a < 22) continue; Piece(k, P(a, y - h / 2, Z - .12f - dep), P(a + 3.533f, y + h / 2, Z), Gold, 1, false, "Korniş"); }

            // Orta kule: üç kademe, dikey altın ışıklar.
            foreach (var (half, y0, y1, z) in new[] { (6.4f, 3.9f, 12.6f, -.62f), (4.6f, 3.9f, 15.2f, -.86f), (2.9f, 3.9f, 17.6f, -1.10f) })
            {
                Piece(k, P(20 - half, y0, z), P(20 + half, y1, Z), stone, 3, false, "Kule");
                Piece(k, P(20 - half - .06f, y1, z - .06f), P(20 + half + .06f, y1 + .22f, Z), Gold, 1, false, "Kule kornişi");
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 20 + s * (half - .22f - i * .30f);
                        Block(k, P(x, (y0 + y1) / 2 + .3f, z - .02f), P(.07f, y1 - y0 - 1.4f, .04f), i == 1 ? Paint(0xffd27a, true) : Gold, 0xd2a142);
                    }
            }
            foreach (int s in new[] { -1, 1 }) for (float y = 0; y < 3.9f; y += 3.9f) Soft(k, P(20 + s * 5.6f, 1.95f, -.44f), P(1.5f, 3.9f, .46f), .03f, stone, "Kule ayağı");
            // Tepede taçlı arma.
            var crest = Group(k, "Arma", P(20, 14.4f, -1.16f));
            for (int i = -8; i <= 8; i++)
            {
                var ray = Block(crest, Quaternion.Euler(0, 0, -i * 11) * P(0, 1.55f, 0), P(.10f, i % 2 == 0 ? 1.3f : .85f, .04f), i % 2 == 0 ? Gold : Paint(0xffd98a, true), 0xd2a142);
                ray.localEulerAngles = P(0, 0, -i * 11);
            }
            Disc(crest, P(0, 0, -.02f), 1.7f, .10f, 0x0e5a41).localEulerAngles = P(90, 0, 0);
            Put(crest, "Halka", Tube(Arc(Vector3.zero, .86f, 0, 352, 44), .06f, 8, true), Gold, P(0, 0, -.06f)).localEulerAngles = P(90, 0, 0);
            Sign(crest, "R R", P(0, 0, -.10f), .72f, new Color(1, .87f, .5f));

            // Ana tabela: siyah zeminde ışıklı harfler, çevresinde yanıp sönen ampuller.
            Soft(k, P(20, 8.3f, -1.28f), P(9.6f, 2.0f, .34f), .06f, Finish(0x0a0b0f, .85f), "Tabela");
            Put(k, "Tabela çerçevesi", Tube(new[] { P(15.2f, 7.3f, -1.42f), P(24.8f, 7.3f, -1.42f), P(24.8f, 9.3f, -1.42f), P(15.2f, 9.3f, -1.42f) }, .05f, 8, true), Gold);
            var letters = Sign(k, "RISK - RICH", P(20, 8.42f, -1.47f), 1.18f, new Color(1, .84f, .38f));
            letters.fontStyle = FontStyle.Bold;
            Sign(k, "K U M A R H A N E", P(20, 7.62f, -1.47f), .30f, new Color(.55f, 1, .80f));
            var bulbs = new List<Vector3>();
            for (int i = 0; i <= 32; i++) { bulbs.Add(P(15.2f + i * .3f, 7.3f, -1.50f)); }
            for (int i = 1; i <= 6; i++) bulbs.Add(P(24.8f, 7.3f + i * .285f, -1.50f));
            for (int i = 0; i <= 32; i++) bulbs.Add(P(24.8f - i * .3f, 9.3f, -1.50f));
            for (int i = 1; i <= 6; i++) bulbs.Add(P(15.2f, 9.3f - i * .285f, -1.50f));
            Twinkle.Add(lamps, bulbs, .11f, 0xfff0b8, 0x8a5a18).Pace = .4f;

            // Saçak: kapının üstünde ampullü kanopi.
            var canopy = new List<Vector2>();
            for (int i = 0; i <= 24; i++) { float a = i * Mathf.PI / 24; canopy.Add(new(4.6f * Mathf.Cos(Mathf.PI + a), 2.5f * Mathf.Sin(Mathf.PI + a))); }
            var deck = Put(k, "Saçak", Prism(canopy, .42f), stone, P(20, 3.72f, -.5f));
            Put(k, "Saçak altını", Prism(canopy.ConvertAll(q => q * 1.015f), .10f), Gold, P(20, 3.66f, -.5f));
            Put(k, "Saçak altını", Prism(canopy.ConvertAll(q => q * 1.015f), .10f), Gold, P(20, 4.10f, -.5f));
            var rim = new List<Vector3>();
            for (int i = 0; i <= 44; i++) { float a = Mathf.PI + i * Mathf.PI / 44; rim.Add(P(20 + 4.70f * Mathf.Cos(a), 3.93f, -.5f + 2.58f * Mathf.Sin(a))); }
            Twinkle.Add(lamps, rim, .12f, 0xffe9a8, 0x7a4c12).Pace = .4f;
            for (int i = 0; i < 9; i++) Disc(k, P(17.1f + i * .725f, 3.655f, -1.3f), .26f, .02f, 0xfff0cc, true);
            foreach (int s in new[] { -1, 1 })
            {
                var pole = Put(k, "Saçak direği", Turned(new Vector2(0, 3720), new Vector2(150, 3720), new Vector2(150, 3600), new Vector2(80, 3560), new Vector2(80, 420), new Vector2(170, 380), new Vector2(170, 0), new Vector2(0, 0)), Gold, P(20 + s * 3.3f, 0, -2.2f));
                Blocker(k, P(20 + s * 3.3f, 1.5f, -2.2f), P(.34f, 3, .34f));
            }
            Lamp(lamps, P(20, 2.4f, -2.4f), 8, new Color(1, .84f, .58f), 8);
            Lamp(lamps, P(20, 7.2f, -4.4f), 9, new Color(1, .84f, .56f), 11);
            foreach (float x in new[] { 3.5f, 10f, 30f, 36.5f }) Lamp(lamps, P(x, 2.0f, -2.2f), 6, new Color(1, .76f, .44f), 9);
        }

        static void Fountain(Transform k, Transform live, Transform lamps, RiskLife life)
        {
            var at = P(12.4f, 0, -3.7f);
            var g = Group(k, "Fıskiye", at);
            Put(g, "Havuz", Turned(new Vector2(1650, 150), new Vector2(1680, 440), new Vector2(1740, 500), new Vector2(1900, 500), new Vector2(1930, 440), new Vector2(1880, 60), new Vector2(1950, 0), new Vector2(1600, 0)), Finish(0xe9e2d2, .7f));
            Put(g, "Havuz içi", Turned(new Vector2(0, 160), new Vector2(1700, 160)), Finish(0x0c4a5a, .9f));
            var water = Disc(g, P(0, .40f, 0), 3.34f, .01f, 0x2a8aa0);
            water.GetComponent<Renderer>().sharedMaterial = Finish(0x2f8fa6, .98f, .1f);
            Put(g, "Kenar", Tube(Hoop(P(0, .50f, 0), 1.82f), .035f, 8, true), Gold);
            Put(g, "Orta ayak", Turned(new Vector2(0, 1100), new Vector2(120, 1090), new Vector2(110, 900), new Vector2(200, 700), new Vector2(130, 520), new Vector2(260, 420), new Vector2(300, 300), new Vector2(0, 300)), Gold);
            Put(g, "Üst tas", Turned(new Vector2(0, 1160), new Vector2(560, 1230), new Vector2(660, 1280), new Vector2(690, 1250), new Vector2(520, 1120), new Vector2(120, 1050), new Vector2(0, 1050)), Finish(0xe9e2d2, .7f));
            Disc(g, P(0, 1.225f, 0), 1.16f, .01f, 0x2f8fa6).GetComponent<Renderer>().sharedMaterial = Finish(0x2f8fa6, .98f, .1f);
            // Su: üst tastan dökülen perde ve havaya kalkan kollar; RiskLife titretir.
            var jets = Root(live, "Sular", at);
            var drop = Paint(0xbfe8f4, true);
            for (int i = 0; i < 10; i++)
            {
                var dir = Quaternion.Euler(0, i * 36, 0) * Vector3.forward;
                var arm = Root(jets, "Kol");
                var path = new List<Vector3>();
                for (int j = 0; j <= 12; j++) { float u = j / 12f; path.Add(dir * (1.45f - .95f * u) + Vector3.up * (.42f + 3.6f * u * (1 - u) + .84f * u)); }
                Put(arm, "Su", Tube(path, .014f, 5), drop);
                var fall = new List<Vector3>();
                for (int j = 0; j <= 8; j++) { float u = j / 8f; fall.Add(Quaternion.Euler(0, 18, 0) * dir * (.69f + .24f * u) + Vector3.up * (1.27f - .86f * u * u)); }
                Put(arm, "Perde", Tube(fall, .020f, 5), drop);
            }
            Put(jets, "Sütun", Tube(new[] { P(0, 1.2f, 0), P(0, 2.35f, 0) }, .035f, 8), drop);
            Weld(jets, 0);
            life.Jets = jets;
            Lamp(lamps, at + P(0, 1.0f, 0), 5, new Color(.45f, .85f, 1), 5);
            for (int i = 0; i < 8; i++) Blocker(g, Quaternion.Euler(0, i * 45, 0) * P(0, .5f, 1.45f), P(1.1f, 1, 1.1f));
        }

        // ---------- Kumar masaları ----------

        // Krupiyeli gerçek masalar: (oyun, yer, kat, mekân). Oyuncu yerel -Z'de oturur.
        internal static readonly (int game, Vector2 at, float y, CareerVenue venue)[] RealTables =
        {
            (RoomRules.Roulette, new(14.45f, 14.2f), 0, CareerVenue.RiskRich),
            (RoomRules.Poker, new(25.55f, 14.2f), 0, CareerVenue.RiskRich),
            (RoomRules.Blackjack, new(17.1f, 19.4f), 0, CareerVenue.RiskRich),
            (RoomRules.Roulette, new(16.1f, 27.6f), Upper, CareerVenue.RiskVip),
            (RoomRules.Poker, new(20f, 26.6f), Upper, CareerVenue.RiskVip),
            (RoomRules.Blackjack, new(23.9f, 27.5f), Upper, CareerVenue.RiskVip),
        };

        static List<Transform> Tables(Transform live, CareerRunner runner)
        {
            var tables = new List<Transform>();
            for (int n = 0; n < RealTables.Length; n++)
            {
                var t = RealTables[n];
                bool vip = t.venue == CareerVenue.RiskVip;
                var g = Group(live, (vip ? "VIP " : "") + RoomRules.GameNames[t.game] + " masası", P(t.at.x, t.y, t.at.y));
                var body = Root(g, "Gövde");
                CasinoTable.Decor(body, t.game);
                Weld(body, 0);
                var yaws = TableLayout.Yaws(t.game);
                var shifts = TableLayout.Shifts(t.game);
                for (int i = 0; i < yaws.Length; i++)
                    SalonChair(g, shifts[i] + Quaternion.Euler(0, yaws[i], 0) * new Vector3(0, 0, -1.87f), yaws[i], .47f, vip ? 0x5a1a78 : 0x1c6b4c, 0x101014);
                Blocker(g, P(0, .5f, 0), t.game == RoomRules.Roulette ? P(3.1f, 1, 1.7f) : t.game == RoomRules.Poker ? P(1.9f, 1, 3.1f) : P(2.5f, 1, 2.0f));
                var hit = g.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = P(0, .7f, 0);
                hit.size = t.game == RoomRules.Poker ? P(3.2f, 1.6f, 4.2f) : P(4.0f, 1.6f, 3.3f);
                tables.Add(g);
                int index = n;
                runner.Add(new CareerTable
                {
                    Game = t.game, Venue = t.venue, Spot = g, At = Offset + P(t.at.x, t.y, t.at.y), Yaw = 0,
                    Clear = seated => tables[index].gameObject.SetActive(!seated)
                });
            }
            return tables;
        }

        // ---------- Makineler ----------

        static void Machines(Transform live, CareerRunner runner, HouseLayout d, RiskLife life)
        {
            var m = life.Machines;
            const CareerVenue V = CareerVenue.RiskRich;
            for (int i = 0; i < 8; i++) m.Add(ReelMachine.Build(live, runner, V, d, ReelGame.Lever, P(1.35f, .012f, 7.6f + 1.45f * i), -90, true));
            for (int i = 0; i < 3; i++) m.Add(ReelMachine.Build(live, runner, V, d, ReelGame.Fruit, P(1.35f, .012f, 20f + 1.3f * i), -90, true));
            for (int i = 0; i < 4; i++) m.Add(ReelMachine.Build(live, runner, V, d, ReelGame.Jackpot, Heart + Quaternion.Euler(0, 45 + i * 90, 0) * P(0, .10f, 1.72f), 225 + i * 90, true));
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < 4; i++)
                {
                    m.Add(ScreenMachine.Build<VideoSlotMachine>(live, runner, d, P(s == 0 ? 5.6f : 6.5f, .012f, 8f + 1.45f * i), s == 0 ? 90 : -90, "Boğaz'ın Hazinesi", "VİDEO SLOT", 0x2aa8e0, 1, 9, 2, 3));
                    m.Add(ScreenMachine.Build<VideoPokerMachine>(live, runner, d, P(s == 0 ? 5.6f : 6.5f, .012f, 16.4f + 1.45f * i), s == 0 ? 90 : -90, "Video Poker", "VALE YA DA ÜSTÜ", 0x3a78ff, 7, 6, 8, 5));
                }
            for (int i = 0; i < 3; i++)
            {
                m.Add(ScreenMachine.Build<KenoMachine>(live, runner, d, P(38.65f, .012f, 7.6f + 1.45f * i), 90, "Keno", "80 SAYI", 0x9a4be0, 11, 15, 3, 15));
                m.Add(ScreenMachine.Build<TombalaCabinet>(live, runner, d, P(38.65f, .012f, 13.2f + 1.45f * i), 90, "Tombala", "ÇİNKO VE TOMBALA", 0xe04a6a, 15, 4, 15, 11));
            }
            for (int i = 0; i < 2; i++) m.Add(ScreenMachine.Build<ScratchMachine>(live, runner, d, P(31.4f + 1.6f * i, .012f, 21.9f), 0, "Kazı Kazan", "KAZI, ÜÇÜNÜ BUL", 0xe8a01c, 13, 11, 14, 13));
            m.Add(PlinkoMachine.Build(live, runner, d, P(39.2f, .012f, 20.4f), 90));
            m.Add(PusherMachine.Build(live, runner, d, P(33.2f, .012f, 9.3f), 0));
            m.Add(CrashMachine.Build(live, runner, d, P(30.6f, .012f, 15.6f), -90));
            m.Add(WheelMachine.Build(live, runner, d, P(5.6f, .012f, 30.3f), 0));
            m.Add(HorseMachine.Build(live, runner, d, P(34.6f, .012f, 28.9f), 0));
            m.Add(DealerTable.Build<BaccaratTable>(live, runner, d, "Bakara", P(22.9f, .012f, 19.4f), 0, 0));
            m.Add(DealerTable.Build<ThreeCardTable>(live, runner, d, "Üç Kart Poker", P(17.1f, .012f, 9.3f), 0, 1));
            m.Add(DealerTable.Build<WarTable>(live, runner, d, "Kart Savaşı", P(22.9f, .012f, 9.3f), 0, 2));
            // Kuledeki ikramiye rakamları dört yöne bakar.
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, i * 90, 0);
                life.Digits.Add(Sign(live, "", Heart + turn * P(0, 3.08f, -1.165f), .40f, new Color(1, .92f, .62f), i * 90));
            }
            var spots = new List<Vector3>();
            foreach (float y in new[] { 2.62f, 3.78f }) for (int i = 0; i < 48; i++)
            {
                float s = i % 12 / 12f * 2.4f - 1.2f;
                spots.Add(Heart + Quaternion.Euler(0, i / 12 * 90, 0) * P(s, y, -1.27f));
            }
            Twinkle.Add(live, spots, .07f, 0xfff0b8, 0x8a3ad0).Pace = .3f;
        }

        // ---------- İnsanlar ----------

        static void People(RiskLife life, Transform live, Transform crowd, List<Transform> tables)
        {
            int Look(int outfit, int hair = 0) => Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair);
            Bystander Person(Transform p, string name, Vector3 at, float yaw, int style, int outfit, int hands, int hair = 0)
            {
                var who = Stand(p, name, at, yaw, style, outfit, hands, hair);
                if (who && hair > 0) SalonDress.Gown(who, Cosmetics.OutfitColor(outfit));
                if (who && name == "Koruma") SalonDress.Shades(who);
                return who;
            }
            const int Suit = Cosmetics.BlackSuit, White = Cosmetics.WhiteJacket;
            // Korumalar.
            life.DoorGuard = Person(life.transform, "Koruma", P(17.35f, 0, -.75f), 165, 6, Suit, 1);
            Person(life.transform, "Koruma", P(22.65f, 0, -.75f), 195, 6, Suit, 1);
            life.StairGuard = Person(live, "Koruma", P(9.95f, 0, 23.9f), 160, 6, Suit, 1);
            Person(live, "Koruma", P(30.05f, 0, 23.9f), 200, 6, Suit, 1);
            Person(live, "Koruma", P(24.9f, 0, .75f), -30, 6, Suit, 1);
            Person(live, "Koruma", P(13.95f, Upper, 29.35f), 60, 6, Suit, 1);
            // Krupiyeler (kart masalarınınki masanın kendisindedir) ve barmenler.
            for (int i = 0; i < tables.Count; i++)
            {
                bool vip = i >= 3;
                int game = RealTables[i].game;
                if (game == RoomRules.Roulette) Person(tables[i], "Krupiye", TableLayout.RouletteDealer, 180, vip ? 1 : 6, 4, 2);
                else if (game == RoomRules.Blackjack) Person(tables[i], "Krupiye", P(0, 0, TableLayout.HalfMoonChord + .3f), 180, vip ? 7 : 3, 4, 2);
            }
            life.Barman = Person(live, "Barmen", P(3.2f, 0, .55f), 0, 3, White, 2);
            Person(live, "Barmen", P(20, Upper, 31.3f), 180, 7, White, 2);
            // Masalardaki konuklar.
            Gambler.Seat(tables[0], 1, 3, Look(Suit), 2);
            Gambler.Seat(tables[0], 3, 2, Look(4, 4), 3);
            Gambler.Seat(tables[1], 1, 1, Look(1), 4);
            Gambler.Seat(tables[1], 4, 7, Look(Suit), 5);
            Gambler.Seat(tables[2], 3, 2, Look(2, 2), 6);
            foreach (var t in life.Machines)
                if (t is BaccaratTable) Gambler.Seat(t.transform, 1, 3, Look(3), 7);
                else if (t is ThreeCardTable) Gambler.Seat(t.transform, 2, 2, Look(5, 5), 8);
            // Makinelerin başındakiler.
            var all = life.Machines;
            all[1].Occupy(1, Look(5), crowd);
            all[12].Occupy(3, Look(Suit), crowd);
            CasinoMachine Of<T>(int skip = 0) where T : CasinoMachine { foreach (var x in all) if (x is T && skip-- == 0) return x; return null; }
            Of<VideoSlotMachine>(1).Occupy(2, Look(1, 1), crowd);
            Of<VideoPokerMachine>(6).Occupy(7, Look(2), crowd);
            Of<TombalaCabinet>(1).Occupy(2, Look(4, 3), crowd);
            Of<CrashMachine>().Occupy(7, Look(Suit), crowd, 0);
            Of<HorseMachine>().Occupy(1, Look(3), crowd, 4);
            Of<WheelMachine>().Occupy(2, Look(5, 4), crowd, 3);
            // Barda bir konuk; garsonlar salonda.
            Person(crowd, "Misafir", P(5.75f, 0, 2.75f), 205, 1, Suit, 1);
            life.Waiters.Add(Waiter(Person(live, "Garson", P(11.9f, 0, 18.6f), 120, 7, White, 1)));
            life.Waiters.Add(Waiter(Person(live, "Garson", P(27.9f, 0, 10.0f), -60, 3, White, 1)));
            // Orkestra: keman, keman, klarnet, kontrbas, piyano.
            const float Top = .43f;
            Musician.Add(Person(crowd, "Kemancı", P(17.2f, Top, 28.0f), 172, 2, White, 0, 1), Musician.Kind.Violin);
            Musician.Add(Person(crowd, "Kemancı", P(18.45f, Top, 28.1f), 180, 3, White, 0), Musician.Kind.Violin);
            Musician.Add(Person(crowd, "Klarnetçi", P(19.7f, Top, 28.0f), 188, 7, White, 0), Musician.Kind.Clarinet);
            Musician.Add(Person(crowd, "Kontrbasçı", P(20.35f, Top, 29.0f), 184, 1, White, 0), Musician.Kind.Bass);
            Pianist.Seat(crowd, P(23.10f, Top, 27.75f), -90, 6, Look(White));
            // Kıyafet kuralı herkese: koyu kumaş pantolon, siyah gömlek ve boyalı ayakkabı.
            SalonDress.Formal(live);
            SalonDress.Formal(life.transform);
        }

        // Garsonun sol elinde tepsi ve kadehler.
        static Bystander Waiter(Bystander who)
        {
            if (!who) return null;
            var tray = Root(who.transform, "Tepsi", P(.045f, 1.0f, .36f));
            Disc(tray, default, .40f, .012f, 0xd8dce0).GetComponent<Renderer>().sharedMaterial = Finish(0xd8dce0, .95f, .5f);
            Put(tray, "Kenar", Tube(Arc(Vector3.zero, .20f, 0, 350, 35), .006f, 6, true), Gold);
            for (int i = 0; i < 5; i++)
            {
                var at = Quaternion.Euler(0, i * 72, 0) * P(0, 0, .115f);
                Disc(tray, at + P(0, .008f, 0), .055f, .004f, 0xdfe6ea);
                Disc(tray, at + P(0, .045f, 0), .008f, .07f, 0xdfe6ea);
                Put(tray, "Kadeh", Turned(new Vector2(0, 92), new Vector2(23, 92), new Vector2(24, 60), new Vector2(17, 20), new Vector2(0, 0)), Finish(i % 2 == 0 ? 0xe8c46a : 0xc03048, .92f), at + P(0, .078f, 0));
            }
            Weld(tray, 0);
            return who;
        }

        // ---------- VIP merdiven halatı ----------

        internal static Transform Rope(Transform live, float x0, float x1)
        {
            var g = Root(live, "VIP halatı", P((x0 + x1) / 2, 0, StairFoot - .35f));
            float w = (x1 - x0) / 2 + .02f;
            Ropes(g, new List<Vector3> { P(-w, 0, 0), P(0, 0, 0), P(w, 0, 0) }, 0x5a1a78);
            var plate = Group(g, "Levha", P(0, 1.18f, -.02f));
            Soft(plate, default, P(.62f, .26f, .03f), .012f, Gold, "Levha");
            Block(plate, P(0, 0, -.017f), P(.57f, .21f, .004f), Finish(0x2a0c38, .5f), 0x2a0c38);
            Sign(plate, "VIP", P(0, .035f, -.021f), .11f, new Color(1, .87f, .5f));
            Sign(plate, "yalnızca davetliler", P(0, -.055f, -.021f), .045f, new Color(.94f, .9f, .84f));
            var hit = g.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = P(0, .8f, 0);
            hit.size = P(w * 2, 1.6f, .5f);
            return g;
        }
    }
}
