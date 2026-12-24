using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    // Şehrin henüz açılmamış uçları: yol evler, lambalar ve arabalarla seksen metre daha gider, sonunda bir yan yola çıkar.
    // Yalnız görüntüdür; uçlarda görünmez bir duvar vardır. Kuzey ucu mahallenin, doğu ucu RichCity'nindir (CityRoads);
    // güney ve batı uçları kariyerde gerçek sokaklara bağlanır, "Evim" gezintisinde kapalıdır. Yerel çerçeve: köken yolun orta çizgisinin ucu,
    // +Z mahalleden dışarı, X yolun enine.
    internal static class StreetEnds
    {
        const float Length = 80, Walk = .12f;
        static readonly int[] skins = { 0xd7c7b0, 0xc9b8a3, 0xbfc4c9, 0xd9b1a3, 0xcfb79a, 0xd4c1a8, 0xb9b7b0, 0xd7b46f, 0xd9c2a7 };

        internal static void Build(Transform world, Transform lights)
        {
            // (uç, yön, yolun yarı eni, sol ve sağ cephe, solda ilk evin başladığı yer, elektrik direğinin tarafı ve son direğin yeri)
            End(world, lights, new(-11.5f, 0, 18), 0, 3.5f, 5.5f, 5.4f, 0, -3.8f, -4, 41);
            if (HouseMode.City) return;
            End(world, lights, new(-11.5f, 0, -82), 180, 3.5f, 5.4f, 5.5f, 0, 3.8f, -10, 42);
            End(world, lights, new(-50, 0, -49), 270, 3, 5, 5, -5, 0, 0, 43);
        }

        /// <summary>RichCity'nin henüz açılmamış bir ucu.</summary>
        internal static void Closed(Transform world, Transform lights, Vector3 at, float yaw, float half, float left, float right, float leftFrom, float poles, int seed) =>
            End(world, lights, at, yaw, half, left, right, leftFrom, poles, 0, seed);

        static void End(Transform world, Transform lights, Vector3 at, float yaw, float half, float left, float right, float leftFrom, float poles, float lastPole, int seed)
        {
            var r = new System.Random(seed);
            var g = Group(world, "Sokağın devamı", at, yaw);
            var s = Root(g, "Sabit");
            Blocker(g, new(0, 4, -.35f), new(left + right, 8.4f, .3f));

            // Zemin: yol, kaldırımlar, bordürler, orta çizgi ve karşıdan geçen yan yol.
            Slab(s, new(0, -.1f, Length / 2 + 14), new(96, .1f, Length + 36), Dirt, 4, false, "Toprak");
            for (float z = 0; z < Length; z += 16)
            {
                Slab(s, new(0, -.03f, z + 8), new(2 * half, .06f, 16), Asphalt, 5, false, "Yol");
                Slab(s, new(-(half + left) / 2, Walk / 2, z + 8), new(left - half, Walk, 16), Pavers, 1.2f, false, "Kaldırım");
                Slab(s, new((half + right) / 2, Walk / 2, z + 8), new(right - half, Walk, 16), Pavers, 1.2f, false, "Kaldırım");
            }
            foreach (int k in new[] { -1, 1 }) Box(s, new(k * half, .061f, Length / 2), new(.16f, .122f, Length), 0x9a968e);
            for (float z = 2; z < Length - 4; z += 6) Box(s, new(0, .004f, z + 1.5f), new(.12f, .006f, 3), 0xd9d3b8);
            for (float x = -40; x < 40; x += 16) Slab(s, new(x + 8, -.03f, Length + 3.5f), new(16, .06f, 7), Asphalt, 5, false, "Yan yol");
            Slab(s, new(0, Walk / 2, Length + 8), new(80, Walk, 2), Pavers, 1.2f, false, "Karşı kaldırım");
            Building(s, "Karşı apartman", new(-3, 0, Length + 9), 180, 34, 9, 4, skins[r.Next(skins.Length)], r);
            House(s, new(23, 0, Length + 9), 180, 16, 3, skins[r.Next(skins.Length)], r);
            House(s, new(-30, 0, Length + 9), 180, 18, 5, skins[r.Next(skins.Length)], r);

            // İki yandaki evler; oyuncunun yakınındakiler ayrıntılı, uzaktakiler sadedir.
            Row(-left, 90, leftFrom);
            Row(right, -90, 0);
            void Row(float x, float turn, float z)
            {
                int last = -1;
                for (int i = 0; z < Length - 6; i++)
                {
                    float w = Mathf.Min(12 + r.Next(5), Length - z);
                    if (Length - z - w < 7) w = Length - z;
                    int skin, floors = 2 + r.Next(4);
                    do skin = r.Next(skins.Length); while (skin == last);
                    last = skin;
                    if (i < 2) Building(s, "Ev", new(x, 0, z + w / 2), turn, w, 10, floors, skins[skin], r, r.Next(3) == 0 ? Ground.Shop : Ground.Door);
                    else House(s, new(x, 0, z + w / 2), turn, w, floors, skins[skin], r);
                    z += w;
                }
            }

            // Lambalar: ilk ikisi gerçekten yanar, uzaktakilerin yalnız ampulü parlar.
            for (int i = 0; i < 5; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                var lamp = StreetLamp(s, lights, new(side * (half + .45f), Walk, 9 + i * 16), side > 0 ? 180 : 0, false);
                if (i > 1) Object.DestroyImmediate(lamp.gameObject); else lamp.Only(lamp.cullingMask & ~(1 << Apartman.Inside));
            }
            for (int i = 0; i < 6; i++) Tree(s, new((i % 2 == 0 ? -1 : 1) * (half + .75f), Walk, 5 + i * 13 + r.Next(3)), r);
            int[] paint = { 0x9c3a32, 0xd8d6cc, 0x3b6390, 0xc9b48a, 0x4a6a4a, 0x777777, 0x2f3338 };
            for (int i = 0; i < 6; i++)
            {
                float side = i % 3 == 0 ? -1 : 1;
                Car(s, new(side * (half - 1), 0, 11 + i * 11 + r.Next(4)), side > 0 ? -90 : 90, paint[r.Next(paint.Length)], r.Next(2), r);
            }
            Litter(s, new(0, 0, Length / 4), new(2 * right, Length / 2), 26, r, .001f);
            if (poles != 0)
            {
                float from = lastPole;
                for (float z = lastPole + 28; z < Length; z += 28)
                {
                    Pole(s, new(poles, Walk, z));
                    foreach (float side in new[] { -.55f, .55f }) Wire(s, new(poles, 7.74f, from + side), new(poles, 7.74f, z + side), .7f);
                    from = z;
                }
            }
            foreach (var c in s.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); // duvarın ötesi yalnız görüntü
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            PlaceKit.Weld(s, 34);

            // Uzaktaki yan yoldan arada bir araba geçer.
            var car = Car(g, new(40, 0, Length + 2.2f), 180, paint[r.Next(paint.Length)], 1, r);
            foreach (var c in car.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            StreetBuilder.SetLayer(car, StreetBuilder.Outside);
            car.gameObject.AddComponent<PassingCar>().Wait = 4 + seed % 3 * 5;
        }

        // Uzaktaki ev: gövde, kat bantları, pencere başına bir çerçeve ve bir cam.
        static void House(Transform p, Vector3 at, float yaw, float width, int floors, int color, System.Random r)
        {
            var b = Group(p, "Uzak ev", at, yaw);
            float top = floors * FloorH;
            Slab(b, new(0, (top + .5f) / 2, -4.5f), new(width, top + .5f, 9), Plaster(color), 3.2f, false, "Gövde");
            for (int f = 1; f < floors; f++) Box(b, new(0, f * FloorH, .04f), new(width + .04f, .16f, .1f), Darker(color, .86f));
            Box(b, new(0, top + .5f, -4.5f), new(width + .1f, .08f, 9.1f), Darker(color, .7f));
            int cols = Mathf.Max(1, Mathf.FloorToInt(width / 2.6f));
            float step = width / cols;
            for (int f = 0; f < floors; f++)
                for (int c = 0; c < cols; c++)
                {
                    float x = -width / 2 + step * (c + .5f), y = f * FloorH;
                    if (f == 0 && c == cols / 2) { Box(b, new(x, 1.15f, .03f), new(1.3f, 2.3f, .06f), 0x4b3120); continue; }
                    bool lit = r.Next(3) == 0;
                    Box(b, new(x, y + 1.6f, .02f), new(1.24f, 1.44f, .06f), 0xcfc8b8);
                    Box(b, new(x, y + 1.6f, .055f), new(1.04f, 1.24f, .02f), lit ? r.Next(3) == 0 ? 0xffc98a : 0xf6dfa8 : 0x1d2129, lit);
                    Box(b, new(x, y + 1.6f, .07f), new(.05f, 1.24f, .02f), 0xcfc8b8);
                    if (f > 0 && floors >= 4 && c % 2 == 1)
                    {
                        Box(b, new(x, y, .55f), new(step * .9f, .14f, 1.1f), 0xb6b0a4);
                        Box(b, new(x, y + .55f, 1.07f), new(step * .9f, .8f, .03f), 0x4a4c4e);
                    }
                }
            Disc(b, new(-width * .2f, top + 1.05f, -4), 1.1f, 1.1f, 0xdedad0);
        }
    }

    // Uzaktaki yan yolda bir uçtan öbürüne gider, sonra bir süre görünmez.
    internal sealed class PassingCar : MonoBehaviour
    {
        internal float Wait;
        float x = 40;
        int way = -1;

        void Update()
        {
            if (Wait > 0) { Wait -= Time.deltaTime; return; }
            x += way * 9 * Time.deltaTime;
            var p = transform.localPosition;
            transform.localPosition = new(x, p.y, way < 0 ? 82.2f : 84.9f);
            if (x * way < 40) return;
            way = -way;
            transform.localRotation = Quaternion.Euler(0, way < 0 ? 180 : 0, 0);
            Wait = Random.Range(8f, 26f);
        }
    }
}
