using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal static class Room
    {
        const int Walnut = 0x633521, Oak = 0xb77944, Brass = 0xcb9950;
        public static void Build(Transform root)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.62f, .53f, .46f);
            for (int i = 0; i < 30; i++)
                Box(root, new(-5.8f + i * .4f, -.055f, 0), new(.396f, .1f, 12), i % 3 == 0 ? 0x845336 : 0x74482e);
            Box(root, new(0, 4, 0), new(12, .1f, 12), 0x826246);
            for (int i = 0; i < 4; i++)
            {
                var wall = Root(root, "Duvar");
                wall.localRotation = Quaternion.Euler(0, i * 90, 0);
                Box(wall, new(0, 2, 6), new(12, 4, .1f), 0xcca572);
                Box(wall, new(0, .59f, 5.9f), new(12, 1.18f, .08f), Walnut);
                Box(wall, new(0, 1.2f, 5.84f), new(12, .08f, .16f), Oak);
                for (int j = -5; j <= 5; j++)
                    Box(wall, new(j, .58f, 5.83f), new(.07f, 1.16f, .1f), Oak);
                var table = Root(wall, "Masa", new(3.58f, 0, 3.4f));
                Disc(table, new(0, .74f, 0), 1.54f, .12f, Walnut);
                Disc(table, new(0, .39f, 0), .24f, .75f, Oak);
                Disc(table, new(0, .05f, 0), .86f, .1f, Walnut);
                Chair(table, 1.05f);
                Lamp(wall, new(2.9f, 2.85f, 3.3f), 3);
                // Framed blue evening window, vertical mullions and brass sill.
                Box(wall, new(-2.55f, 2.31f, 5.85f), new(2.52f, 2, .12f), Walnut);
                Box(wall, new(-2.55f, 2.31f, 5.76f), new(2.3f, 1.8f, .06f), 0x385465, true);
                for (int j = -1; j <= 1; j++)
                    Box(wall, new(-2.55f + j * .58f, 2.31f, 5.68f), new(.05f, 1.84f, .09f), Walnut);
                Box(wall, new(-2.55f, 2.58f, 5.68f), new(2.36f, .05f, .09f), Walnut);
                Box(wall, new(-2.55f, 1.38f, 5.65f), new(2.58f, .08f, .32f), Brass);
            }
            Lamp(root, new(0, 2.56f, 0), 5);
            var clock = Root(root, "Saat", new(0, 2.55f, 5.78f));
            Disc(clock, default, .98f, .14f, Walnut).localRotation = Quaternion.Euler(90, 0, 0);
            Disc(clock, new(0, 0, -.084f), .87f, .04f, 0xffedc6).localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 12; i++)
            {
                var tick = Root(clock, "Çizgi");
                tick.localRotation = Quaternion.Euler(0, 0, i * 30);
                Box(tick, new(0, .36f, -.12f), new(.025f, .08f, .02f), Walnut);
            }
            Box(clock, new(.1f, .12f, -.14f), new(.024f, .33f, .02f), Walnut).localRotation = Quaternion.Euler(0, 0, -40);
            Box(clock, new(-.1f, .06f, -.14f), new(.04f, .25f, .02f), Walnut).localRotation = Quaternion.Euler(0, 0, 59);
            Box(root, new(5.78f, 2.36f, 0), new(.25f, 1.4f, 2.32f), 0x231e1d);
            Box(root, new(5.64f, 2.36f, 0), new(.04f, 1.22f, 2.1f), 0x324542, true);
            Box(root, new(.3f, .53f, 5.1f), new(3.4f, 1.06f, 1), Walnut);
            Box(root, new(.3f, 1.09f, 5.1f), new(3.55f, .08f, 1.14f), Oak);
            for (int i = 0; i < 2; i++)
            {
                float x = .48f + .8f * i;
                Disc(root, new(x, 1.43f, 5), .64f, .62f, 0xb76b3e);
                Disc(root, new(x, 1.76f, 5), .69f, .05f, Brass);
                Box(root, new(x, 1.25f, 4.6f), new(.08f, .08f, .26f), Brass);
            }
            Box(root, new(0, .68f, 0), new(2.72f, .14f, 2.72f), Walnut);
            Box(root, new(0, .753f, 0), new(2.56f, .014f, 2.56f), 0x126049);
            for (int i = 0; i < 4; i++)
            {
                var side = Root(root, "Kenar");
                side.localRotation = Quaternion.Euler(0, i * 90, 0);
                Box(side, new(0, .764f, -1.29f), new(2.68f, .032f, .12f), Oak);
                Box(side, new(0, .762f, -1.21f), new(2.42f, .003f, .009f), Brass);
                Box(side, new(1.13f, .33f, -1.13f), new(.16f, .66f, .16f), Walnut);
                Chair(side, 1.79f);
            }
        }

        static void Lamp(Transform p, Vector3 pos, float intensity)
        {
            var lamp = Root(p, "Sarkıt", pos);
            Disc(lamp, new(0, .78f, 0), .024f, 1.42f, Walnut);
            Disc(lamp, new(0, .12f, 0), .72f, .23f, 0x1b4738);
            Part(lamp, PrimitiveType.Sphere, default, new(.56f, .15f, .56f), 0xffdf98, true);
            var light = Root(lamp, "Işık", new(0, -.16f, 0)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, .80f, .59f);
            light.intensity = intensity;
            light.range = 6;
        }

        static void Chair(Transform p, float z)
        {
            var c = Root(p, "Sandalye", new(0, 0, -z));
            Box(c, new(0, .47f, 0), new(.64f, .1f, .6f), Walnut);
            Box(c, new(0, .9f, -.27f), new(.63f, .79f, .08f), Oak);
            foreach (int i in new[] { -1, 1 })
            foreach (int j in new[] { -1, 1 })
                Box(c, new(.25f * i, .22f, .24f * j), new(.06f, .46f, .06f), Walnut);
        }
    }
}
