using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Menüdeki kalemlerin masaya, tepsiye ve tezgâha konan modeli. Her biri bir kez kurulup kaynatılır, sonra kopyalanır.
    internal static class VenueProps
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static readonly Dictionary<(int, int), GameObject> made = new();
        static Transform shelf;

        /// <summary>level 2 dolu, 1 yarım, 0 bitmiş.</summary>
        internal static Transform Put(int item, int level, Transform parent, Vector3 at, float yaw = 0)
        {
            if (!made.TryGetValue((item, level), out var model) || !model)
            {
                if (!shelf)
                {
                    shelf = new GameObject("Menü modelleri").transform;
                    shelf.gameObject.SetActive(false);
                    Object.DontDestroyOnLoad(shelf.gameObject);
                }
                // Kaynak yalnız açık parçaları birleştirir; kurarken üst nesne kapalı olsa da kendisi açıktır.
                var g = Root(shelf, VenueMenu.All[item].Name);
                Model(g, item, level);
                // Ağza götürülen parça (bardak, fincan, şişe) ayrı durur: yudumlanırken tabaktan kalkar.
                var cup = g.Find("El");
                Weld(cup, 0);
                Weld(g, 0, cup);
                made[(item, level)] = model = g.gameObject;
            }
            var t = Object.Instantiate(model, parent).transform;
            t.name = model.name;
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static Mesh cup, saucer, mug, mugFill, bottle, dish, pan, simit, bun, ayranCup, tall, tallFill, coffeeTop, hookahBase, hookahStem, hookahBowl;

        internal static Mesh BottleMesh => bottle ? bottle : bottle = Turned(new Vector2(0, 205), new Vector2(12, 205), new Vector2(13, 196), new Vector2(11, 190), new Vector2(11, 170), new Vector2(17, 145), new Vector2(29, 118), new Vector2(30, 100), new Vector2(30, 10), new Vector2(26, 0), new Vector2(0, 0));
        internal static Mesh Simit => simit ? simit : simit = Tube(Arc(P(0, .014f, 0), .052f, 0, 345, 23), .0145f, 9, true);
        internal static Mesh Bun => bun ? bun : bun = Turned(new Vector2(0, 42), new Vector2(18, 40), new Vector2(34, 30), new Vector2(42, 14), new Vector2(36, 2), new Vector2(0, 0));
        static Mesh Dish => dish ? dish : dish = Turned(new Vector2(0, 7), new Vector2(66, 7), new Vector2(88, 16), new Vector2(92, 15), new Vector2(70, 1), new Vector2(50, 0), new Vector2(0, 0));

        static void Plate(Transform g) => PlaceKit.Put(g, "Tabak", Dish, Finish(0xf4f0e6, .8f));

        internal static void Bottle(Transform g, Vector3 at, int glass, int label, int cap, float s = 1)
        {
            PlaceKit.Put(g, "Şişe", BottleMesh, Finish(glass, .85f), at).localScale = Vector3.one * s;
            Disc(g, at + P(0, .206f * s, 0), .027f * s, .012f * s, cap);
            Disc(g, at + P(0, .062f * s, 0), .0612f * s, .045f * s, label);
        }

        static void Model(Transform g, int item, int level)
        {
            float full = level / 2f;
            var h = Root(g, "El");
            var steel = Finish(0xc4cad0, .85f, .5f);
            var white = Finish(0xf4f0e6, .8f);
            switch (item)
            {
                case VenueMenu.Tea:
                    DecorKit.Saucer(g);
                    DecorKit.CupGlass(h, P(0, .004f, 0), full);
                    break;
                case VenueMenu.Oralet:
                    DecorKit.Saucer(g);
                    DecorKit.CupGlass(h, P(0, .004f, 0), 0);
                    if (level > 0) PlaceKit.Put(h, "Oralet", tallFill = tallFill ? tallFill : Turned(new Vector2(0, 74), new Vector2(21.4f, 74), new Vector2(17.2f, 60), new Vector2(15.4f, 44), new Vector2(20.6f, 25), new Vector2(18, 8), new Vector2(0, 7)), Finish(0xff8a1c, .85f), P(0, .004f, 0)).localScale = P(1, .35f + .65f * full, 1);
                    break;
                case VenueMenu.Coffee:
                    cup = cup ? cup : Lathe(new Vector2(0, 3), new Vector2(15, 3), new Vector2(24, 14), new Vector2(29, 34), new Vector2(31, 50), new Vector2(29, 50), new Vector2(26, 34), new Vector2(0, 10));
                    saucer = saucer ? saucer : Turned(new Vector2(0, 5), new Vector2(26, 5), new Vector2(55, 13), new Vector2(58, 12), new Vector2(32, 0), new Vector2(0, 0));
                    PlaceKit.Put(g, "Tabak", saucer, white);
                    PlaceKit.Put(h, "Fincan", cup, white, P(0, .005f, 0));
                    PlaceKit.Put(h, "Kulp", Tube(Smooth(4, P(.028f, .045f, 0), P(.044f, .045f, 0), P(.046f, .026f, 0), P(.026f, .02f, 0)), .0035f, 6), white);
                    PlaceKit.Put(h, "Yaldız", Tube(Arc(P(0, .054f, 0), .0305f, 0, 345, 23), .0014f, 4, true), Gold);
                    Disc(h, P(0, .020f + .028f * full, 0), .052f - .010f * (1 - full), .002f, level == 0 ? 0x2a160c : 0x4a2812);
                    if (level == 2) Disc(h, P(0, .0495f, 0), .042f, .0015f, 0x8a5a34);
                    Box(g, P(.042f, .017f, .02f), P(.014f, .012f, .012f), 0xd8506a).localEulerAngles = P(0, 25, 0); // lokum
                    break;
                case VenueMenu.Linden:
                case VenueMenu.Salep:
                {
                    bool salep = item == VenueMenu.Salep;
                    mug = mug ? mug : Lathe(new Vector2(0, 3), new Vector2(30, 3), new Vector2(34, 10), new Vector2(35, 84), new Vector2(33, 84), new Vector2(32, 12), new Vector2(0, 8));
                    mugFill = mugFill ? mugFill : Turned(new Vector2(0, 72), new Vector2(32, 72), new Vector2(31, 12), new Vector2(0, 9));
                    PlaceKit.Put(g, "Tabak", saucer = saucer ? saucer : Turned(new Vector2(0, 5), new Vector2(26, 5), new Vector2(55, 13), new Vector2(58, 12), new Vector2(32, 0), new Vector2(0, 0)), white);
                    PlaceKit.Put(h, "Kupa", mug, salep ? Finish(0xb8482c, .7f) : DecorKit.CupMaterial(), P(0, .006f, 0));
                    PlaceKit.Put(h, "Kulp", Tube(Smooth(5, P(.034f, .074f, 0), P(.062f, .070f, 0), P(.064f, .036f, 0), P(.034f, .028f, 0)), .005f, 7), salep ? Finish(0xb8482c, .7f) : DecorKit.CupMaterial());
                    if (level > 0) PlaceKit.Put(h, "İçecek", mugFill, Finish(salep ? 0xf6ecd8 : 0xd8b440, .6f), P(0, .006f, 0)).localScale = P(1, .3f + .7f * full, 1);
                    if (salep && level == 2) for (int i = 0; i < 9; i++) Disc(h, P(Mathf.Cos(i * 2.4f) * .006f * i / 2.2f, .0792f, Mathf.Sin(i * 2.4f) * .006f * i / 2.2f), .009f, .0015f, 0x8a4a1c); // tarçın
                    if (!salep) { DecorKit.Leaf(g, P(-.03f, .018f, .03f), 30, 85, .05f, .02f, 0xa8a84a); Disc(g, P(.03f, .02f, .034f), .024f, .004f, 0xf0d040); }
                    break;
                }
                case VenueMenu.Soda:
                    Bottle(g, P(-.034f, 0, 0), 0x1c6a3a, 0xf4f4ee, 0xd8dce0, .82f);
                    Tall(h, P(.042f, 0, .01f), 0xdfeef2, full, .75f);
                    break;
                case VenueMenu.Gazoz:
                    Bottle(h, Vector3.zero, level == 0 ? 0xbcd8d0 : 0xe8c878, 0xc82a34, 0xf0c030, .95f);
                    Line(h, P(.004f, .12f, 0), P(.016f, .25f, .004f), .006f, 0xe03a44);
                    break;
                case VenueMenu.Ayran:
                    ayranCup = ayranCup ? ayranCup : Lathe(new Vector2(0, 2), new Vector2(26, 2), new Vector2(36, 24), new Vector2(38, 60), new Vector2(42, 92), new Vector2(40, 92), new Vector2(35, 58), new Vector2(0, 8));
                    PlaceKit.Put(h, "Bakır tas", ayranCup, Finish(0xc8743c, .72f, .5f));
                    Disc(h, P(0, .03f + .05f * full, 0), .070f, .004f, 0xfafaf4);
                    if (level == 2) for (int i = 0; i < 8; i++) Ball(h, P(Mathf.Cos(i * 2.4f) * .02f, .084f, Mathf.Sin(i * 2.4f) * .02f), P(.022f, .012f, .022f), 0xffffff);
                    break;
                case VenueMenu.Lemonade:
                    Tall(h, Vector3.zero, 0xf4d840, full, 1);
                    Line(h, P(.006f, .03f, 0), P(.024f, .19f, .004f), .006f, 0x3aa84a);
                    Disc(h, P(-.028f, .135f, 0), .04f, .005f, 0xf8e040).localEulerAngles = P(0, 0, 78);
                    if (level == 2) DecorKit.Leaf(h, P(0, .13f, .01f), 40, 20, .05f, .026f, 0x3a9a3a, .2f);
                    break;
                case VenueMenu.Simit:
                    Plate(g);
                    if (level == 2) PlaceKit.Put(g, "Simit", Simit, Finish(0xb8702c, .3f), P(0, .008f, 0));
                    if (level == 1) PlaceKit.Put(g, "Simit", Tube(Arc(P(0, .022f, 0), .052f, 0, 170, 12), .0145f, 9), Finish(0xb8702c, .3f));
                    for (int i = 0; i < (level == 0 ? 7 : 26); i++) { float a = i * 137.5f * Mathf.Deg2Rad, rr = level == 0 ? .03f : .052f + (i % 3 - 1) * .007f; if (level == 1 && Mathf.Sin(a) < 0) continue; Ball(g, P(Mathf.Sin(a) * rr, level == 0 ? .010f : .0355f, Mathf.Cos(a) * rr), P(.006f, .003f, .004f), 0xf4e4b8); }
                    break;
                case VenueMenu.Pogaca:
                    Plate(g);
                    for (int i = 0; i < level; i++) { PlaceKit.Put(g, "Poğaça", Bun, Finish(0xd8963c, .5f), P(i * .066f - .033f, .008f, (i - .5f) * .03f)); for (int k = 0; k < 4; k++) Ball(g, P(i * .066f - .033f + (k % 2 - .5f) * .02f, .047f, (i - .5f) * .03f + (k / 2 - .5f) * .018f), P(.006f, .004f, .006f), 0x201810); }
                    if (level == 0) for (int i = 0; i < 6; i++) Ball(g, P(Mathf.Cos(i) * .03f, .010f, Mathf.Sin(i * 2) * .03f), Vector3.one * .006f, 0xd8963c);
                    break;
                case VenueMenu.Toast:
                    Plate(g);
                    for (int i = 0; i < level; i++)
                    {
                        var half = Group(g, "Tost", P(i == 0 ? -.024f : .026f, .010f, i == 0 ? .008f : -.008f), i * 180 + 12);
                        var tri = Prism(new[] { new Vector2(-.05f, -.035f), new(.05f, -.035f), new(-.05f, .045f) }, .012f);
                        PlaceKit.Put(half, "Ekmek", tri, Finish(0xc88a42, .25f));
                        PlaceKit.Put(half, "Kaşar", Prism(new[] { new Vector2(-.052f, -.037f), new(.054f, -.037f), new(-.052f, .048f) }, .006f), Finish(0xf4c84a, .5f), P(0, .012f, 0));
                        PlaceKit.Put(half, "Ekmek", tri, Finish(0xc88a42, .25f), P(0, .018f, 0));
                        for (int k = 0; k < 3; k++) Line(half, P(-.045f + k * .024f, .0305f, -.032f), P(-.045f + k * .024f, .0305f, .03f - k * .02f), .004f, 0x7a4418);
                    }
                    if (level > 0) { Disc(g, P(.055f, .016f, .035f), .03f, .006f, 0xc8302a); Disc(g, P(.03f, .016f, .055f), .03f, .006f, 0x8ab04a); }
                    break;
                case VenueMenu.Sucuk:
                case VenueMenu.Menemen:
                {
                    pan = pan ? pan : Lathe(new Vector2(0, 4), new Vector2(68, 4), new Vector2(84, 30), new Vector2(88, 31), new Vector2(72, 0), new Vector2(0, 0));
                    Disc(g, P(0, .005f, 0), .23f, .010f, 0x8a5a30);
                    PlaceKit.Put(g, "Sahan", pan, Finish(0xc8743c, .72f, .5f), P(0, .010f, 0));
                    foreach (int s in new[] { -1, 1 }) PlaceKit.Put(g, "Kulp", Tube(Smooth(4, P(s * .084f, .038f, -.02f), P(s * .108f, .044f, 0), P(s * .084f, .038f, .02f)), .004f, 6), Brass);
                    if (level == 0) { Disc(g, P(0, .0165f, 0), .12f, .002f, 0xa84a1c); break; }
                    if (item == VenueMenu.Sucuk)
                    {
                        Disc(g, P(0, .022f, 0), .142f, .006f, 0xf8f4e8);
                        for (int i = 0; i < level; i++) Ball(g, P(-.028f + i * .056f, .027f, .014f - i * .02f), P(.036f, .018f, .036f), 0xf0a020);
                        for (int i = 0; i < 3 + level * 2; i++) { float a = i * 51 * Mathf.Deg2Rad; Disc(g, P(Mathf.Cos(a) * .052f, .028f, Mathf.Sin(a) * .052f), .028f, .006f, 0x8a2418); }
                    }
                    else
                    {
                        Disc(g, P(0, .022f, 0), .142f, .008f, 0xd85a24);
                        for (int i = 0; i < 10 * level; i++) { float a = i * 137.5f * Mathf.Deg2Rad, rr = .010f * Mathf.Sqrt(i * 2.2f); Ball(g, P(Mathf.Cos(a) * rr, .028f, Mathf.Sin(a) * rr), P(.024f, .010f, .02f), i % 4 == 0 ? 0x5a9a34 : i % 4 == 1 ? 0xc82a1c : 0xf4c84a); }
                    }
                    Box(g, P(.135f, .022f, .07f), P(.06f, .03f, .045f), 0xd8a058).localEulerAngles = P(0, 30, 0); // ekmek
                    break;
                }
                case VenueMenu.Doner:
                {
                    Plate(g);
                    var r = new System.Random(5);
                    if (level > 0) { var rice = PlaceKit.Put(g, "Pilav", Bun, Finish(0xf6ecd0, .25f), P(-.038f, .006f, .012f)); rice.localScale = P(1, .8f, 1); }
                    for (int i = 0; i < 9 * level; i++) Box(g, P(.028f + ((float)r.NextDouble() - .5f) * .06f, .014f + i * .0016f, ((float)r.NextDouble() - .5f) * .08f), P(.05f, .004f, .017f), i % 3 == 0 ? 0x6a3418 : 0x8f5228).localEulerAngles = P((float)r.NextDouble() * 16 - 8, (float)r.NextDouble() * 180, (float)r.NextDouble() * 16 - 8);
                    if (level > 0) { Disc(g, P(-.03f, .018f, -.052f), .034f, .008f, 0xc8302a); Box(g, P(.01f, .02f, -.062f), P(.05f, .010f, .012f), 0x5a9a34).localEulerAngles = P(0, 16, 0); }
                    break;
                }
                case VenueMenu.Baklava:
                    Plate(g);
                    for (int i = 0; i < level * 2; i++)
                    {
                        var at = P(i % 2 * .052f - .026f, .012f, i / 2 * .056f - (level == 2 ? .028f : 0));
                        for (int k = 0; k < 4; k++) Soft(g, at + P(0, .005f + k * .0072f, 0), P(.042f - k * .001f, .0066f, .048f), .002f, Finish(k == 3 ? 0xc07a24 : k % 2 == 0 ? 0xd89838 : 0xe0a850, .7f)).localEulerAngles = P(0, 18, 0);
                        Ball(g, at + P(0, .032f, 0), P(.020f, .008f, .024f), 0x7aa03a);
                    }
                    Disc(g, P(0, .0085f, 0), .13f, .0012f, 0xc88a30);
                    if (level == 0) for (int i = 0; i < 8; i++) Ball(g, P(Mathf.Cos(i * 2.4f) * .035f, .010f, Mathf.Sin(i * 2.4f) * .035f), P(.006f, .004f, .005f), i % 2 == 0 ? 0x7aa03a : 0xc8842c);
                    break;
                case VenueMenu.Sutlac:
                {
                    guvec = guvec ? guvec : Lathe(new Vector2(0, 3), new Vector2(36, 3), new Vector2(52, 20), new Vector2(56, 44), new Vector2(52, 44), new Vector2(47, 22), new Vector2(0, 10));
                    PlaceKit.Put(g, "Tabak", saucer = saucer ? saucer : Turned(new Vector2(0, 5), new Vector2(26, 5), new Vector2(55, 13), new Vector2(58, 12), new Vector2(32, 0), new Vector2(0, 0)), white).localScale = P(1.25f, 1, 1.25f);
                    PlaceKit.Put(g, "Güveç", guvec, Finish(0x9a4a28, .45f), P(0, .006f, 0));
                    if (level == 0) { Disc(g, P(0, .018f, 0), .08f, .002f, 0xf0e4cc); break; }
                    float top = level == 2 ? .044f : .030f;
                    Disc(g, P(0, top, 0), level == 2 ? .101f : .094f, .004f, 0xf6ead0);
                    // Fırından yanık üstü.
                    for (int i = 0; i < 16; i++) { float a = i * 137.5f * Mathf.Deg2Rad, rr = .010f * Mathf.Sqrt(i * 1.2f); Disc(g, P(Mathf.Cos(a) * rr, top + .0021f + i % 3 * .0002f, Mathf.Sin(a) * rr), .014f + i % 4 * .005f, .0006f, i % 3 == 0 ? 0x6a3414 : i % 3 == 1 ? 0xa8642a : 0xc88a48); }
                    if (level == 2) for (int i = 0; i < 7; i++) Ball(g, P(Mathf.Cos(i * 2.4f) * .012f, top + .005f, Mathf.Sin(i * 2.4f) * .012f), Vector3.one * .006f, 0xb88a50);
                    PlaceKit.Put(g, "Kaşık", Tube(Smooth(3, P(.05f, .02f, .055f), P(.075f, .016f, .02f), P(.078f, .016f, -.05f)), .0032f, 5), steel);
                    break;
                }
                case VenueMenu.Kunefe:
                {
                    pan = pan ? pan : Lathe(new Vector2(0, 4), new Vector2(68, 4), new Vector2(84, 30), new Vector2(88, 31), new Vector2(72, 0), new Vector2(0, 0));
                    Disc(g, P(0, .005f, 0), .22f, .010f, 0x8a5a30);
                    PlaceKit.Put(g, "Künefe tabağı", pan, Finish(0xc8743c, .72f, .5f), P(0, .010f, 0)).localScale = P(1, .8f, 1);
                    if (level == 0) { Disc(g, P(0, .0165f, 0), .12f, .002f, 0xd88a30); break; }
                    if (!shred) shred = Shred();
                    var cake = PlaceKit.Put(g, "Kadayıf", shred, Finish(0xd8842c, .45f), P(0, .015f, 0));
                    if (level == 1) cake.localScale = P(.62f, 1, 1);
                    Disc(g, P(0, .0375f, 0), .050f, .005f, 0xfaf4e4);          // kaymak
                    for (int i = 0; i < 26; i++) { float a = i * 137.5f * Mathf.Deg2Rad, rr = .0085f * Mathf.Sqrt(i); Ball(g, P(Mathf.Cos(a) * rr * (level == 1 ? .6f : 1), .0405f, Mathf.Sin(a) * rr), P(.007f, .004f, .006f), i % 3 == 0 ? 0x8ab04a : 0x6a9234); }
                    break;
                }
                case VenueMenu.Pide:
                {
                    Board(g, .42f, .17f);
                    if (level == 0) { for (int i = 0; i < 10; i++) Ball(g, P(Mathf.Cos(i * 2.4f) * .12f, .018f, Mathf.Sin(i * 2.4f) * .04f), Vector3.one * .007f, 0xd8a058); break; }
                    if (!boat) (boat, boatTop) = Boat();
                    PlaceKit.Put(g, "Pide", boat, Finish(0xd09a4c, .3f), P(0, .016f, 0));
                    PlaceKit.Put(g, "Peynir", boatTop, Finish(0xf0c860, .5f), P(0, .016f, 0));
                    for (int i = 0; i < 26; i++) { float u = (i / 25f - .5f) * .28f, half = .040f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(u / .175f, 2))); Ball(g, P(u, .036f, Mathf.Sin(i * 2.4f) * half * .7f), i % 4 == 0 ? P(.030f, .010f, .024f) : P(.018f, .007f, .016f), i % 4 == 0 ? 0xf2a81c : i % 4 == 1 ? 0x9a3420 : i % 4 == 2 ? 0xe8b040 : 0x5a8a34); }
                    if (level == 1) Box(g, P(.13f, .03f, 0), P(.10f, .05f, .14f), 0x9a6a3c).gameObject.SetActive(false);
                    break;
                }
                case VenueMenu.Lahmacun:
                {
                    Board(g, .30f, .26f);
                    if (level == 0) { for (int i = 0; i < 10; i++) Ball(g, P(Mathf.Cos(i * 2.4f) * .07f, .018f, Mathf.Sin(i * 2.4f) * .06f), Vector3.one * .007f, 0xb86a34); break; }
                    float s2 = level == 2 ? .112f : .080f;
                    PlaceKit.Put(g, "Hamur", DecorKit.Round(.112f, .006f, .3f), Finish(0xd8a860, .25f), P(0, .016f, 0)).localScale = P(s2 / .112f, 1, 1);
                    PlaceKit.Put(g, "Harç", DecorKit.Round(.100f, .003f, .3f), Finish(0xa8441c, .45f), P(0, .0215f, 0)).localScale = P(s2 / .112f, 1, 1);
                    for (int i = 0; i < 60; i++) { float a = i * 137.5f * Mathf.Deg2Rad, rr = .0122f * Mathf.Sqrt(i); Ball(g, P(Mathf.Cos(a) * rr * s2 / .112f, .0250f, Mathf.Sin(a) * rr), P(.011f, .004f, .009f), i % 5 == 0 ? 0x4a8a30 : i % 5 == 1 ? 0xd0481c : i % 5 == 2 ? 0x7a2c14 : 0xb85224); }
                    for (int i = 0; i < 5; i++) DecorKit.Leaf(g, P(.09f + i * .006f, .022f, .09f - i * .008f), i * 40, 10, .045f, .022f, 0x3f8a34, .2f);
                    foreach (int k in new[] { 0, 1 }) Ball(g, P(.115f - k * .012f, .028f, -.085f + k * .034f), P(.034f, .026f, .026f), 0xf0d838);
                    break;
                }
                case VenueMenu.Kofte:
                {
                    PlaceKit.Put(g, "Tabak", Dish, white).localScale = P(1.18f, 1, 1.18f);
                    for (int i = 0; i < level * 3; i++) Soft(g, P(-.052f + i % 3 * .034f, .017f + i / 3 * .001f, .030f - i / 3 * .044f), P(.026f, .018f, .050f), .008f, Finish(i % 2 == 0 ? 0x6a3418 : 0x7a4020, .45f)).localEulerAngles = P(0, 10 + i * 4, 0);
                    if (level == 0) { Disc(g, P(0, .0085f, 0), .11f, .001f, 0xb86a3c); break; }
                    var rice = PlaceKit.Put(g, "Pilav", Bun, Finish(0xf6ecd0, .25f), P(.056f, .006f, .034f));
                    rice.localScale = P(.8f, .72f, .8f);
                    for (int i = 0; i < 3; i++) Disc(g, P(.040f + i * .018f, .013f, -.050f + i * .008f), .030f, .006f, 0xc8302a).localEulerAngles = P(14, 0, 0);
                    for (int i = 0; i < 2; i++) Soft(g, P(-.012f + i * .014f, .014f, -.066f), P(.060f, .010f, .011f), .005f, Finish(0x4a8a30, .5f)).localEulerAngles = P(0, 12 + i * 8, 0);
                    break;
                }
                case VenueMenu.Breakfast:
                {
                    // Serpme kahvaltı: tahta üstünde küçük kâseler, peynir, zeytin, yumurta, domates.
                    Board(g, .34f, .24f);
                    (int c, float x, float z)[] bowls = { (0xd89020, -.115f, -.070f), (0x8a1c2c, -.115f, .004f), (0xf4ecd4, -.115f, .076f) };
                    foreach (var (c, x, z) in bowls)
                    {
                        PlaceKit.Put(g, "Kâse", cup = cup ? cup : Lathe(new Vector2(0, 3), new Vector2(15, 3), new Vector2(24, 14), new Vector2(29, 34), new Vector2(31, 50), new Vector2(29, 50), new Vector2(26, 34), new Vector2(0, 10)), white, P(x, .015f, z)).localScale = P(1, .5f, 1);
                        if (level > 0) Disc(g, P(x, .034f, z), .052f, .003f, c);
                    }
                    if (level == 0) { for (int i = 0; i < 9; i++) Ball(g, P(.03f + Mathf.Cos(i * 2.4f) * .07f, .018f, Mathf.Sin(i * 2.4f) * .06f), Vector3.one * .007f, 0xd8a058); break; }
                    for (int i = 0; i < 2 * level; i++) Soft(g, P(-.045f + i * .012f, .022f + i * .003f, -.070f), P(.044f, .012f, .044f), .003f, Finish(i % 2 == 0 ? 0xf8f4e6 : 0xf0c850, .4f)).localEulerAngles = P(0, 20 * i, 0);
                    for (int i = 0; i < 6 * level; i++) Ball(g, P(-.040f + Mathf.Cos(i * 2.4f) * .009f * Mathf.Sqrt(i), .021f + i % 3 * .004f, .010f + Mathf.Sin(i * 2.4f) * .009f * Mathf.Sqrt(i)), P(.013f, .013f, .017f), i % 3 == 0 ? 0x5a7a2a : 0x1c1620);
                    for (int i = 0; i < 3; i++) Disc(g, P(.030f + i * .022f, .018f + i * .003f, .080f), .034f, .005f, 0xc8302a).localEulerAngles = P(0, 0, 8);
                    for (int i = 0; i < 4; i++) Disc(g, P(-.050f + i * .016f, .018f + i * .002f, .084f), .028f, .004f, i % 2 == 0 ? 0xa8d080 : 0x8abf64).localEulerAngles = P(0, 0, 8);
                    foreach (int i in new[] { 0, 1 }) { Ball(g, P(.030f + i * .040f, .021f, -.066f), P(.034f, .016f, .044f), 0xfaf6ea); Ball(g, P(.030f + i * .040f, .027f, -.066f), P(.018f, .009f, .018f), 0xf2a41c); }
                    if (level == 2) { var s = PlaceKit.Put(g, "Simit", Simit, Finish(0xb8702c, .3f), P(.090f, .017f, .010f)); s.localScale = Vector3.one * .82f; }
                    else PlaceKit.Put(g, "Simit", Tube(Arc(P(.090f, .030f, .010f), .043f, 0, 170, 12), .012f, 8), Finish(0xb8702c, .3f));
                    break;
                }
                case VenueMenu.Filter:
                    mug = mug ? mug : Lathe(new Vector2(0, 3), new Vector2(30, 3), new Vector2(34, 10), new Vector2(35, 84), new Vector2(33, 84), new Vector2(32, 12), new Vector2(0, 8));
                    Disc(g, P(0, .004f, 0), .115f, .007f, 0x6a4022);
                    PlaceKit.Put(h, "Kupa", mug, Finish(0x26404a, .55f), P(0, .008f, 0)).localScale = P(1.08f, .96f, 1.08f);
                    PlaceKit.Put(h, "Kulp", Tube(Smooth(5, P(.036f, .074f, 0), P(.066f, .070f, 0), P(.068f, .036f, 0), P(.036f, .028f, 0)), .0055f, 7), Finish(0x26404a, .55f));
                    Disc(h, P(0, .022f + .056f * full, 0), .069f, .003f, 0x2a140a);
                    if (level == 2) PlaceKit.Put(h, "Köpük", Tube(Arc(P(0, .0795f, 0), .031f, 0, 345, 23), .0022f, 5, true), Finish(0x9a6a3c, .3f));
                    Soft(g, P(.050f, .013f, .030f), P(.034f, .008f, .022f), .003f, Finish(0xb8803c, .2f)).localEulerAngles = P(0, 24, 0); // bisküvi
                    break;
                case VenueMenu.Orange:
                    Tall(h, Vector3.zero, 0xf59a1c, full, 1);
                    Line(h, P(.006f, .03f, 0), P(.024f, .19f, .004f), .006f, 0xf4f0e6);
                    Disc(h, P(-.028f, .135f, 0), .044f, .006f, 0xf08a1c).localEulerAngles = P(0, 0, 78);
                    Disc(h, P(-.0285f, .135f, 0), .036f, .0068f, 0xffb84a).localEulerAngles = P(0, 0, 78);
                    break;
                default: Hookah(g, 0xb01c34, level > 0); break;
            }
        }

        static Mesh guvec, shred, boat, boatTop;

        // Uzun servis tahtası.
        static void Board(Transform g, float w, float d) => Soft(g, P(0, .0075f, 0), P(w, .015f, d), .006f, Finish(0x9a6a3c, .35f));

        // Künefenin tel kadayıfı: iç içe dolanmış ince halkalar.
        static Mesh Shred()
        {
            var r = new System.Random(3);
            var path = new List<Vector3>();
            for (int i = 0; i < 520; i++)
            {
                float a = i * .37f, rr = .062f * Mathf.Sqrt((i * 73 % 520) / 520f);
                path.Add(P(Mathf.Cos(a) * rr, .004f + .018f * (i / 520f) + (float)r.NextDouble() * .003f, Mathf.Sin(a) * rr));
            }
            var coil = Tube(path, .0028f, 4);
            return coil;
        }

        // Kayık pide: kenarları kıvrık, uçları sivri gövde ve içindeki peynir.
        static (Mesh dough, Mesh fill) Boat()
        {
            const int N = 36;
            const float L = .185f, W = .056f;
            Mesh Build(float grow, float edge, float middle)
            {
                var v = new List<Vector3>();
                var t = new List<int>();
                float[] ring = { 1, .86f, .70f, .35f, 0 };
                float[] rise = { 0, edge, edge * .86f, middle, middle };
                for (int j = 0; j < ring.Length; j++)
                    for (int i = 0; i < N; i++)
                    {
                        float a = i * 2 * Mathf.PI / N, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .8f) * L * grow * ring[j], z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1.25f) * W * grow * ring[j];
                        v.Add(P(x, rise[j], z));
                    }
                for (int j = 0; j + 1 < ring.Length; j++)
                    for (int i = 0; i < N; i++) { int p = j * N + i, q = j * N + (i + 1) % N; t.AddRange(new[] { p, p + N, q, q, p + N, q + N }); }
                var m = new Mesh { name = "Pide" };
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
                if (m.normals[N * 2].y < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
                return m;
            }
            return (Build(1, .022f, .010f), Build(.76f, .016f, .018f));
        }

        static void Tall(Transform g, Vector3 at, int liquid, float full, float s)
        {
            tall = tall ? tall : Lathe(new Vector2(0, 5), new Vector2(23, 5), new Vector2(26, 14), new Vector2(31, 145), new Vector2(29.5f, 145), new Vector2(24.5f, 14), new Vector2(0, 10));
            PlaceKit.Put(g, "Uzun bardak", tall, DecorKit.CupMaterial(), at).localScale = Vector3.one * s;
            if (full <= 0) return;
            coffeeTop = coffeeTop ? coffeeTop : Turned(new Vector2(0, 122), new Vector2(28, 122), new Vector2(24, 14), new Vector2(0, 11));
            PlaceKit.Put(g, "İçecek", coffeeTop, Finish(liquid, .85f), at).localScale = P(s, s * (.35f + .65f * full), s);
        }

        /// <summary>Nargile: renkli cam şişe, pirinç gövde, lüle ve marpuç. Yerde durur, boyu 72 cm.</summary>
        internal static void Hookah(Transform g, int color, bool lit)
        {
            hookahBase = hookahBase ? hookahBase : Turned(new Vector2(0, 250), new Vector2(26, 250), new Vector2(28, 215), new Vector2(40, 190), new Vector2(82, 140), new Vector2(92, 90), new Vector2(84, 34), new Vector2(70, 8), new Vector2(66, 0), new Vector2(0, 0));
            hookahStem = hookahStem ? hookahStem : Turned(new Vector2(0, 610), new Vector2(12, 610), new Vector2(14, 580), new Vector2(26, 560), new Vector2(14, 540), new Vector2(12, 500), new Vector2(24, 480), new Vector2(34, 455), new Vector2(24, 430), new Vector2(12, 410), new Vector2(12, 360), new Vector2(26, 335), new Vector2(18, 310), new Vector2(30, 270), new Vector2(34, 245), new Vector2(0, 245));
            hookahBowl = hookahBowl ? hookahBowl : Turned(new Vector2(0, 680), new Vector2(30, 680), new Vector2(34, 668), new Vector2(24, 640), new Vector2(15, 606), new Vector2(0, 606));
            PlaceKit.Put(g, "Şişe", hookahBase, Finish(color, .9f, .1f));
            foreach (var (y, r) in new[] { (.09f, .0925f), (.18f, .055f) }) PlaceKit.Put(g, "Yaldız", Tube(Arc(P(0, y, 0), r, 0, 345, 23), .0035f, 5, true), Gold);
            PlaceKit.Put(g, "Gövde", hookahStem, Gold);
            Disc(g, P(0, .600f, 0), .15f, .006f, 0xd2a142);
            PlaceKit.Put(g, "Lüle", hookahBowl, Finish(0x9a4a2a, .25f));
            for (int i = 0; i < 3; i++) Soft(g, P(Mathf.Cos(i * 2.1f) * .014f, .690f, Mathf.Sin(i * 2.1f) * .014f), Vector3.one * .02f, .005f, lit ? Shapes.Paint(0xff6a24, true) : Finish(0x3a3634, .1f));
            PlaceKit.Put(g, "Marpuç", Tube(Smooth(6, P(.02f, .27f, 0), P(.10f, .29f, .02f), P(.17f, .14f, .07f), P(.12f, .03f, .15f), P(-.02f, .05f, .17f), P(-.08f, .25f, .13f), P(-.05f, .46f, .10f)), .0095f, 7), Finish(StreetKit.Darker(color, .7f), .3f));
            PlaceKit.Put(g, "Ağızlık", Tube(new[] { P(-.05f, .46f, .10f), P(-.035f, .60f, .075f) }, .0075f, 7), Finish(0x3a2010, .5f));
        }
    }
}
