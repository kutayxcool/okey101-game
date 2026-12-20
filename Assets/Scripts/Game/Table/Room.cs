using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.RoomArt;

namespace Okey.Game
{
    internal static class Room
    {
        const int Walnut = 0x633521, Oak = 0xb77944, Brass = 0xcb9950;
        // map: 0 Mahalle Kahvesi, 1 Cerrahpaşalılar Kahvehanesi, 2 Yazlık Çay Bahçesi (RoomRules.MapNames).
        // Ana masa, oyuncu lambaları, çay ocağı ve tavan lambası her haritada aynı yerdedir; Cemal Dayı'nın yolu değişmez.
        public static void Build(Transform root, int map = 0, int tableSpot = 0)
        {
            var venue = Root(root, "Mekan");
            ApplyTableSpot(venue, tableSpot);
            if (map == 1)
            {
                CerrahpasaRoom.Build(venue);
                ClearNearbySideTables(venue);
                Lamp(root, true);
                TeaCorner(venue);
                MainTable(root);
                return;
            }
            if (map == 2)
            {
                TeaGardenRoom.Build(venue);
                ClearNearbySideTables(venue);
                Lamp(root, true);
                TeaCorner(venue);
                MainTable(root);
                return;
            }
            // Moody dim Turkish coffeehouse ambient & smoky exponential fog fading distant walls into darkness.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.058f, .045f, .036f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.032f, .023f, .019f);
            RenderSettings.fogDensity = .135f;
            if (Current && Current.floor)
                Block(venue, new(0, -.05f, 0), new(12, .1f, 12), Current.floor, Oak);
            else
                for (int i = 0; i < 30; i++)
                    Box(venue, new(-5.8f + i * .4f, -.055f, 0), new(.396f, .1f, 12), i % 3 == 0 ? 0x845336 : 0x74482e);
            Box(venue, new(0, 4, 0), new(12, .1f, 12), 0xcabb9c);
            for (int i = 0; i < 4; i++)
            {
                var wall = Root(venue, "Duvar");
                wall.localRotation = Quaternion.Euler(0, i * 90, 0);
                Block(wall, new(0, 2, 6), new(12, 4, .1f), Current?.plaster, 0xcca572);
                Block(wall, new(0, .59f, 5.9f), new(12, 1.18f, .08f), Current?.panels, Walnut);
                Block(wall, new(0, 1.2f, 5.84f), new(12, .08f, .16f), Current?.walnut, Oak);
                Block(wall, new(0, 3.87f, 5.82f), new(12, .16f, .3f), Current?.walnut, Walnut);
                for (int j = -5; j <= 5; j++)
                    Block(wall, new(j, .58f, 5.83f), new(.07f, 1.16f, .1f), Current?.walnut, Oak);
                var table = Root(wall, "Masa", new(3.58f, 0, 3.4f));
                if (!Place(table, "round_wooden_table_01", default))
                {
                    Disc(table, new(0, .74f, 0), 1.54f, .12f, Walnut);
                    Disc(table, new(0, .39f, 0), .24f, .75f, Oak);
                    Disc(table, new(0, .05f, 0), .86f, .1f, Walnut);
                }
                for (int j = 0; j < 3; j++)
                {
                    var around = Root(table, "Oturma yeri");
                    around.localRotation = Quaternion.Euler(0, i * 32 + j * 119, 0);
                    if (j == 1 && Place(around, "wooden_stool_02", new(0, 0, -.88f))) continue;
                    Chair(around, .98f);
                }
                Lamp(table, false);
                Place(wall, "fancy_picture_frame_01", new(2.92f, 1.86f, 5.9f));
                if (i % 2 == 0) Place(wall, "potted_plant_02", new(4.99f, 0, 5.02f), i * 39);
                // Framed deep night window, vertical mullions and brass sill.
                Box(wall, new(-2.55f, 2.31f, 5.85f), new(2.52f, 2, .12f), Walnut);
                Box(wall, new(-2.55f, 2.31f, 5.76f), new(2.3f, 1.8f, .06f), 0x101c26, true);
                for (int j = -1; j <= 1; j++)
                    Box(wall, new(-2.55f + j * .58f, 2.31f, 5.68f), new(.05f, 1.84f, .09f), Walnut);
                Box(wall, new(-2.55f, 2.58f, 5.68f), new(2.36f, .05f, .09f), Walnut);
                Box(wall, new(-2.55f, 1.38f, 5.65f), new(2.58f, .08f, .32f), Brass);
            }
            ClearNearbySideTables(venue);
            Lamp(root, true);
            var fan = Place(venue, "ceiling_fan", new(-2.48f, 3.31f, 0));
            if (fan) fan.gameObject.AddComponent<CeilingFan>();
            if (!Place(venue, "wall_clock", new(.13f, 2.72f, 5.87f))) Clock(venue);
            TeaCorner(venue);
            MainTable(root);
        }

        static void ApplyTableSpot(Transform venue, int tableSpot)
        {
            switch (tableSpot)
            {
                case 1: // Pencere Kenarı
                    venue.localPosition = new Vector3(1.45f, 0f, -1.55f);
                    venue.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    break;
                case 2: // Çay Ocağı Yanı
                    venue.localPosition = new Vector3(-0.30f, 0f, -1.45f);
                    venue.localRotation = Quaternion.identity;
                    break;
                case 3: // Köşe Masası
                    venue.localPosition = new Vector3(-1.35f, 0f, 1.30f);
                    venue.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    break;
                default: // Orta Masa
                    venue.localPosition = Vector3.zero;
                    venue.localRotation = Quaternion.identity;
                    break;
            }
        }

        // Seçilen masa konumunda aktif oyun masasıyla çakışabilecek yan dekor masalarını gizle.
        static void ClearNearbySideTables(Transform venue)
        {
            var root = venue.parent;
            if (!root) return;
            foreach (var child in venue.GetComponentsInChildren<Transform>(true))
            {
                if (!child || child == venue) continue;
                if (child.name != "Masa" && child.name != "YanMasa") continue;
                var local = root.InverseTransformPoint(child.position);
                if (new Vector2(local.x, local.z).magnitude < 3.0f)
                    child.gameObject.SetActive(false);
            }
        }

        static void Clock(Transform root)
        {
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
        }

        internal static void TeaCorner(Transform root)
        {
            Box(root, new(5.78f, 2.36f, 0), new(.25f, 1.4f, 2.32f), 0x231e1d);
            Box(root, new(5.64f, 2.36f, 0), new(.04f, 1.22f, 2.1f), 0x324542, true);
            bool cabinet = Place(root, "vintage_cabinet_01", new(.2f, 0, 5.37f));
            float z = cabinet ? 4.43f : 5.1f;
            Block(root, new(.3f, .53f, z), new(2.52f, 1.06f, .75f), Current?.panels, Walnut);
            Block(root, new(.3f, 1.09f, z), new(2.64f, .08f, .84f), Current?.walnut, Oak);
            var light = Root(root, "Çay ocağı", new(.2f, 2.35f, 3.85f)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, .70f, .40f);
            light.range = 3.0f;
            light.intensity = 1.35f;
            for (int i = 0; i < 2; i++)
            {
                float x = -.23f + .83f * i;
                if (Place(root, "brass_pot_01", new(x, 1.13f, z), i * 70)) continue;
                Disc(root, new(x, 1.43f, z), .64f, .62f, 0xb76b3e);
                Disc(root, new(x, 1.76f, z), .69f, .05f, Brass);
                Box(root, new(x, 1.25f, z - .4f), new(.08f, .08f, .26f), Brass);
            }
        }

        static void MainTable(Transform root)
        {
            var wood = Current?.walnut;
            Block(root, new(0, .68f, 0), new(2.72f, .14f, 2.72f), wood, Walnut);
            Block(root, new(0, .753f, 0), new(2.56f, .014f, 2.56f), Current?.felt, 0x126049);
            for (int i = 0; i < 4; i++)
            {
                var side = Root(root, "Kenar");
                side.localRotation = Quaternion.Euler(0, i * 90, 0);
                Block(side, new(-.06f, .764f, -1.29f), new(2.58f, .032f, .12f), wood, Oak);
                Box(side, new(0, .762f, -1.21f), new(2.42f, .003f, .009f), Brass);
                Block(side, new(1.13f, .33f, -1.13f), new(.16f, .66f, .16f), wood, Walnut);
                Chair(side, 1.87f);
                SeatLamp(side);
            }
        }

        static void SeatLamp(Transform p)
        {
            var lamp = Root(p, "OyuncuLambası", new(0, 2.56f, -1.50f));
            Disc(lamp, new(0, .74f, 0), .016f, 1.44f, Brass);
            Disc(lamp, new(0, .09f, 0), .34f, .10f, 0x1e4d3d);
            Disc(lamp, new(0, .03f, 0), .42f, .035f, Brass);
            Part(lamp, PrimitiveType.Sphere, new(0, -.01f, 0), new(.16f, .12f, .16f), 0xffe8ad, true);
            // Loş ortamı bozmadan oyuncunun ıstakasını ve yan sehpasını aydınlatan küçük spot.
            var light = Root(lamp, "OyuncuIşığı", new(0, -.06f, 0)).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.Euler(78, 0, 0);
            light.color = new Color(1f, .84f, .62f);
            light.intensity = 3.2f;
            light.range = 3.2f;
            light.spotAngle = 90;
            light.innerSpotAngle = 50;
            light.shadows = LightShadows.None;
        }

        internal static void Lamp(Transform p, bool main)
        {
            var lamp = Root(p, "Sarkıt", new(0, 2.56f, 0));
            if (!Place(lamp, "hanging_industrial_lamp", default))
            {
                Disc(lamp, new(0, .78f, 0), .024f, 1.42f, Walnut);
                Disc(lamp, new(0, .12f, 0), .72f, .23f, 0x1b4738);
                Part(lamp, PrimitiveType.Sphere, default, new(.56f, .15f, .56f), 0xffdf98, true);
            }
            var light = Root(lamp, "Işık", new(0, -.16f, 0)).gameObject.AddComponent<Light>();
            light.type = main ? LightType.Spot : LightType.Point;
            light.color = main ? new Color(1, .90f, .74f) : new Color(1, .72f, .45f);
            light.intensity = main ? 9.2f : .42f;
            light.range = main ? 5.8f : 2.1f;
            if (!main) return;
            light.transform.localRotation = Quaternion.Euler(90, 0, 0);
            light.spotAngle = 88;
            light.innerSpotAngle = 46;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .86f;
            light.shadowBias = .025f;
            light.shadowNormalBias = .18f;

            // Gentle elevated face-level fill (1m above the felt so it softly warms players' faces without overexposing center tiles).
            var bounce = Root(p, "MasaYansımaIşığı", new(0, 1.72f, 0)).gameObject.AddComponent<Light>();
            bounce.type = LightType.Point;
            bounce.color = new Color(1f, .86f, .65f);
            bounce.intensity = .85f;
            bounce.range = 2.9f;
            bounce.shadows = LightShadows.None;
        }

        internal static void Chair(Transform p, float z)
        {
            if (Place(p, "painted_wooden_chair_02", new(0, 0, -z))) return;
            var c = Root(p, "Sandalye", new(0, 0, -z));
            Box(c, new(0, .47f, 0), new(.64f, .1f, .6f), Walnut);
            Box(c, new(0, .9f, -.27f), new(.63f, .79f, .08f), Oak);
            foreach (int i in new[] { -1, 1 })
            foreach (int j in new[] { -1, 1 })
                Box(c, new(.25f * i, .22f, .24f * j), new(.06f, .46f, .06f), Walnut);
        }
    }
}
