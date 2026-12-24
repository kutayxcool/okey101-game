using Okey.Core;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.RoomArt;

namespace Okey.Game
{
    internal static class Room
    {
        // Yan masalardaki NPC müdavimleri (kalabalık). Performans için kapalı.
        public static bool Crowds = false;

        const int Walnut = 0x633521, Oak = 0xb77944, Brass = 0xcb9950;
        static bool salon; // kariyerin kumar salonları: kahve lambası ve tahta sandalye yerine salon mobilyası
        // map: 0 Mahalle Kahvesi, 1 Cerrahpaşalılar Kahvehanesi, 2 Yazlık Çay Bahçesi (RoomRules.MapNames).
        // Ana masa, oyuncu lambaları, çay ocağı ve tavan lambası her haritada aynı yerdedir; Cemal Dayı'nın yolu değişmez.
        public static void Build(Transform root, int map = 0, int tableSpot = 0, float[] casinoYaws = null, Vector3[] casinoShifts = null, int casinoShape = 0, int game = 0, int variant = 0)
        {
            salon = CareerMode.InSalon;
            if (RoomRules.IsSportGame(game))
            {
                // Kariyerde salon zaten sokaktadır; masa ya da tahtayı SportTable kurar.
                if (!CareerMode.AtTable) SportHall.BuildRoom(Root(root, "Mekan"), game, variant);
                return;
            }
            if (CareerMode.AtTable)
            {
                // Kariyer: mekân zaten Çiçek Kıraathanesi'nin kendisidir (HouseMode.Suspend); yalnızca masa kurulur.
                Lamp(root, true, !salon);
                MainTable(root, casinoYaws, casinoShifts, casinoShape);
                return;
            }
            var venue = Root(root, "Mekan");
            ApplyTableSpot(venue, tableSpot);
            if (map == 1)
            {
                CerrahpasaRoom.Build(venue);
                ClearNearbySideTables(venue);
                Lamp(root, true);
                TeaCorner(venue);
                MainTable(root, casinoYaws, casinoShifts, casinoShape);
                return;
            }
            if (map == 2)
            {
                TeaGardenRoom.Build(venue);
                ClearNearbySideTables(venue);
                Lamp(root, true);
                TeaCorner(venue);
                MainTable(root, casinoYaws, casinoShifts, casinoShape);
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
            MainTable(root, casinoYaws, casinoShifts, casinoShape);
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
            var light = Root(root, "Çay ocağı", new(.2f, 2.35f, 3.85f)).gameObject.AddLight();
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

        /// <summary>Koltuksuz masa: takım vitrininde yalnız tabla ve kenarları durur.</summary>
        internal static void OpenTable(Transform root)
        {
            var wood = Current?.walnut;
            Block(root, new(0, .68f, 0), new(2.72f, .14f, 2.72f), wood, Walnut);
            TableSet.Lay(Block(root, new(0, .753f, 0), new(2.56f, .014f, 2.56f), Current?.felt, 0x126049), Current?.felt);
            for (int i = 0; i < 4; i++)
            {
                var side = Root(root, "Kenar");
                side.localRotation = Quaternion.Euler(0, i * 90, 0);
                Block(side, new(-.06f, .764f, -1.29f), new(2.58f, .032f, .12f), wood, Oak);
                Box(side, new(0, .762f, -1.21f), new(2.42f, .003f, .009f), Brass);
            }
        }

        static void MainTable(Transform root, float[] casinoYaws, Vector3[] casinoShifts = null, int casinoShape = 0)
        {
            if (casinoYaws != null) { CasinoTable(root, casinoYaws, casinoShifts, casinoShape); return; }
            var wood = Current?.walnut;
            Block(root, new(0, .68f, 0), new(2.72f, .14f, 2.72f), wood, Walnut);
            TableSet.Lay(Block(root, new(0, .753f, 0), new(2.56f, .014f, 2.56f), Current?.felt, 0x126049), Current?.felt);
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

        // Kumar masası: yuvarlak ceviz gövde, yeşil çuha, deri kol yastığı; koltuklar verilen açılarda.
        // Poker masası stadyum (oval), rulet masası uzun dikdörtgen biçimlidir; koltuklar kenarın çevresine kaydırılır.
        public const float CasinoRadius = 1.3f;
        static void CasinoTable(Transform root, float[] yaws, Vector3[] shifts, int shape)
        {
            CasinoTop(Root(root, "KumarMasası"), shape);
            for (int i = 0; i < yaws.Length; i++)
            {
                var side = Root(root, "Kenar");
                side.localRotation = Quaternion.Euler(0, yaws[i], 0);
                if (shifts != null) side.localPosition = shifts[i];
                Chair(side, 1.87f);
                SeatLamp(side);
                // Küçük masada iki lamba aynı yeri aydınlatır; ışıkları kısılır.
                if (shape == 4) foreach (var l in side.GetComponentsInChildren<Light>()) l.intensity *= .55f;
            }
        }

        internal static void CasinoTop(Transform top, int shape)
        {
            if (shape == 4) ArmTable(top);
            else if (shape != 0) ShapedTable(top, shape);
            else
            {
                var wood = Current?.walnut ? Current.walnut : Paint(Walnut);
                const float R = CasinoRadius * 1000f;
                // Lathe milimetre ister.
                Vessel(top, "Gövde", Lathe(new Vector2(20, 600), new Vector2(R * .55f, 600), new Vector2(R - 60, 640),
                    new Vector2(R - 10, 700), new Vector2(R - 150, 704)), wood);
                Vessel(top, "KolYastığı", Lathe(new Vector2(R - 150, 704), new Vector2(R - 40, 706), new Vector2(R, 730), new Vector2(R + 8, 760),
                    new Vector2(R - 10, 786), new Vector2(R - 60, 798), new Vector2(R - 110, 790), new Vector2(R - 140, 772), new Vector2(R - 146, 766)),
                    Leather());
                Vessel(top, "AhşapŞerit", Lathe(new Vector2(R - 146, 766), new Vector2(R - 160, 767), new Vector2(R - 205, 765), new Vector2(R - 210, 762)), wood);
                var felt = Disc(top, new(0, .754f, 0), (CasinoRadius - .2f) * 2f, .016f, 0x126049);
                if (Current?.felt) felt.GetComponent<Renderer>().sharedMaterial = Current.felt;
                Disc(top, new(0, .32f, 0), .22f, .58f, Walnut);
                Disc(top, new(0, .03f, 0), .95f, .06f, Walnut);
            }
        }

        // Bilek güreşi masası: küçük, kalın ceviz tabla; dirsek yastıkları, tutunma çubukları ve kenarda yatırma minderleri.
        static void ArmTable(Transform top)
        {
            var wood = Current?.walnut;
            const float half = .46f;
            Block(top, new(0, .715f, 0), new(half * 2, .07f, half * 2), wood, Walnut);
            TableSet.Lay(Block(top, new(0, .753f, 0), new(half * 2 - .05f, .014f, half * 2 - .05f), Current?.felt, 0x126049), Current?.felt);
            foreach (int s in new[] { -1, 1 })
            {
                Block(top, new(s * (half + .012f), .727f, 0), new(.028f, .074f, half * 2 + .05f), wood, Oak);
                Block(top, new(0, .727f, s * (half + .012f)), new(half * 2, .074f, .028f), wood, Oak);
                Box(top, new(s * (half - .028f), .7605f, 0), new(.006f, .002f, half * 2 - .05f), Brass);
                Box(top, new(0, .7605f, s * (half - .028f)), new(half * 2 - .05f, .002f, .006f), Brass);
                // Dirsek yastığı (sağ el), sol elin tutunma çubuğu, bileğin yatacağı minder.
                var pad = Root(top, "Dirsek yastığı", new(s * -.10f, .762f, s * .35f));
                Cushion(pad, new(.17f, .045f, .17f));
                var rest = Root(top, "Minder", new(s * .29f, .762f, 0));
                Cushion(rest, new(.10f, .075f, .22f));
                var peg = Root(top, "Tutunma çubuğu", new(s * .33f, .762f, s * .20f));
                Disc(peg, new(0, .008f, 0), .06f, .016f, Brass);
                Disc(peg, new(0, .075f, 0), .024f, .13f, Brass);
                Part(peg, PrimitiveType.Sphere, new(0, .145f, 0), Vector3.one * .038f, 0x1a1311);
            }
            Disc(top, new(0, .36f, 0), .16f, .62f, Walnut);
            Disc(top, new(0, .03f, 0), .62f, .06f, Walnut);
            Disc(top, new(0, .066f, 0), .5f, .016f, Brass);
        }

        // Kenarı yuvarlak deri yastık.
        static void Cushion(Transform at, Vector3 size)
        {
            foreach (var (w, y, h) in new[] { (1f, .42f, .84f), (.94f, .5f, .96f), (.86f, .52f, 1f) })
            {
                var b = Box(at, new(0, size.y * y, 0), new(size.x * w, size.y * h, size.z * w), 0x6e1a18);
                b.GetComponent<Renderer>().sharedMaterial = RedLeather();
            }
        }

        static Material redLeather;
        static Material RedLeather()
        {
            if (redLeather) return redLeather;
            redLeather = new Material(Paint(0x6e1a18)) { name = "Kızıl deri" };
            if (redLeather.HasProperty("_Smoothness")) redLeather.SetFloat("_Smoothness", .5f);
            return redLeather;
        }

        static Material leather;
        static Material Leather()
        {
            if (leather) return leather;
            leather = new Material(Paint(0x1a1311)) { name = "Deri" };
            if (leather.HasProperty("_Smoothness")) leather.SetFloat("_Smoothness", .55f);
            return leather;
        }

        // Biçimli kumar masası (stadyum poker, yarım ay yirmibir ya da dikdörtgen rulet): ceviz etek, siyah deri kol yastığı,
        // ahşap şerit, çuha ve bahis çizgisi.
        static void ShapedTable(Transform top, int shape)
        {
            var wood = Current?.walnut ? Current.walnut : Paint(Walnut);
            const int n = 160;
            var path = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                path[i] = new Vector3(d.x, 0, d.y) * TableLayout.Edge(shape, d);
            }
            // Köşeleri yumuşat (yarım ayın düz kenar köşeleri keskin kalmasın).
            for (int pass = 0; pass < 6; pass++)
            {
                var copy = (Vector3[])path.Clone();
                for (int i = 0; i < n; i++) path[i] = (copy[(i + n - 1) % n] + copy[i] * 2f + copy[(i + 1) % n]) * .25f;
            }
            var normals = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var t = path[(i + 1) % n] - path[(i + n - 1) % n];
                var nn = new Vector3(t.z, 0, -t.x).normalized;
                if (Vector3.Dot(nn, path[i]) < 0) nn = -nn;
                normals[i] = nn;
            }
            // Profil: (kenardan dışarı uzaklık, yükseklik) metre; içten dışa, alttan üste.
            Vessel(top, "Etek", Sweep(path, normals, new Vector2(-.75f, .60f), new Vector2(-.08f, .62f), new Vector2(-.01f, .70f), new Vector2(-.15f, .704f)), wood);
            Vessel(top, "KolYastığı", Sweep(path, normals, new Vector2(-.15f, .704f), new Vector2(-.04f, .706f), new Vector2(0, .73f), new Vector2(.008f, .76f),
                new Vector2(-.01f, .786f), new Vector2(-.06f, .798f), new Vector2(-.11f, .79f), new Vector2(-.14f, .772f), new Vector2(-.146f, .766f)), Leather());
            Vessel(top, "AhşapŞerit", Sweep(path, normals, new Vector2(-.146f, .766f), new Vector2(-.16f, .767f), new Vector2(-.205f, .765f), new Vector2(-.21f, .7625f)), wood);
            if (shape == 1) Vessel(top, "BahisÇizgisi", Sweep(path, normals, new Vector2(-.40f, .7632f), new Vector2(-.412f, .7632f)), Paint(0xd8b866));
            var felt = Vessel(top, "Çuha", Fan(path, normals, -.205f, .7622f), Current?.felt ? Current.felt : Paint(0x126049));
            // Ayaklar: sütunlar ve tabanları (rulet masasında uzun eksen boyunca iki tane).
            var legs = shape == 1 ? new[] { new Vector3(0, 0, -.62f), new Vector3(0, 0, .62f) }
                : shape == 3 ? new[] { new Vector3(-.95f, 0, 0), new Vector3(.95f, 0, 0) }
                : new[] { new Vector3(0, 0, -.15f) };
            foreach (var leg in legs)
            {
                Disc(top, leg + new Vector3(0, .32f, 0), .2f, .58f, Walnut);
                Disc(top, leg + new Vector3(0, .03f, 0), .7f, .06f, Walnut);
            }
        }

        static Mesh Sweep(Vector3[] path, Vector3[] normals, params Vector2[] profile)
        {
            int n = path.Length, m = profile.Length;
            var points = new Vector3[n * m];
            var uv = new Vector2[n * m];
            var triangles = new int[(m - 1) * n * 6];
            int index = 0;
            float along = 0;
            for (int j = 0; j < n; j++)
            {
                if (j > 0) along += Vector3.Distance(path[j], path[j - 1]);
                for (int i = 0; i < m; i++)
                {
                    int a = i * n + j;
                    points[a] = path[j] + normals[j] * profile[i].x + Vector3.up * profile[i].y;
                    uv[a] = new Vector2(along * 2f, i / (float)(m - 1));
                    if (i == 0) continue;
                    int b = i * n + (j + 1) % n;
                    triangles[index++] = a - n;
                    triangles[index++] = b - n;
                    triangles[index++] = a;
                    triangles[index++] = a;
                    triangles[index++] = b - n;
                    triangles[index++] = b;
                }
            }
            var mesh = new Mesh { vertices = points, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Fan(Vector3[] path, Vector3[] normals, float inset, float y)
        {
            int n = path.Length;
            var points = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var triangles = new int[n * 3];
            points[n] = new Vector3(0, y, 0);
            uv[n] = new Vector2(.5f, .5f);
            for (int j = 0; j < n; j++)
            {
                points[j] = path[j] + normals[j] * inset + Vector3.up * y;
                uv[j] = new Vector2(points[j].x * .6f + .5f, points[j].z * .6f + .5f);
                triangles[j * 3] = n;
                triangles[j * 3 + 1] = j;
                triangles[j * 3 + 2] = (j + 1) % n;
            }
            var mesh = new Mesh { vertices = points, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void SeatLamp(Transform p)
        {
            var lamp = Root(p, "OyuncuLambası", new(0, 2.56f, -1.50f));
            if (!salon)
            {
                Disc(lamp, new(0, .74f, 0), .016f, 1.44f, Brass);
                Disc(lamp, new(0, .09f, 0), .34f, .10f, 0x1e4d3d);
                Disc(lamp, new(0, .03f, 0), .42f, .035f, Brass);
                Part(lamp, PrimitiveType.Sphere, new(0, -.01f, 0), new(.16f, .12f, .16f), 0xffe8ad, true);
            }
            // Loş ortamı bozmadan oyuncunun ıstakasını ve yan sehpasını aydınlatan küçük spot.
            var light = Root(lamp, "OyuncuIşığı", new(0, -.06f, 0)).gameObject.AddLight();
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.Euler(78, 0, 0);
            light.color = new Color(1f, .84f, .62f);
            light.intensity = 3.2f;
            light.range = 3.2f;
            light.spotAngle = 90;
            light.innerSpotAngle = 50;
            light.shadows = LightShadows.None;
        }

        internal static void Lamp(Transform p, bool main, bool body = true)
        {
            var lamp = Root(p, "Sarkıt", new(0, 2.56f, 0));
            if (body && !Place(lamp, "hanging_industrial_lamp", default))
            {
                Disc(lamp, new(0, .78f, 0), .024f, 1.42f, Walnut);
                Disc(lamp, new(0, .12f, 0), .72f, .23f, 0x1b4738);
                Part(lamp, PrimitiveType.Sphere, default, new(.56f, .15f, .56f), 0xffdf98, true);
            }
            var light = Root(lamp, "Işık", new(0, -.16f, 0)).gameObject.AddLight();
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
            var bounce = Root(p, "MasaYansımaIşığı", new(0, 1.72f, 0)).gameObject.AddLight();
            bounce.type = LightType.Point;
            bounce.color = new Color(1f, .86f, .65f);
            bounce.intensity = 1.7f;
            bounce.range = 3.4f;
            bounce.shadows = LightShadows.None;
        }

        internal static void Chair(Transform p, float z)
        {
            if (salon) { PlaceKit.SalonChair(p, new(0, 0, -z), 0); return; }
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
