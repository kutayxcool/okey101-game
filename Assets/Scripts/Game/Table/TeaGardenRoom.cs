using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.RoomArt;

namespace Okey.Game
{
    // 3. Harita: "Yazlık Çay Bahçesi" — açık hava yaz akşamı, taş döşeli bahçe zemini,
    // ahşap pergola ve salkım ampuller (string lights), bahçe çiti, ağaçlar, uzak sahil ışıkları ve yan masalarda NPC'ler.
    internal static class TeaGardenRoom
    {
        const int Wood = 0x5c3a22, LightWood = 0x8f5f39, Brass = 0xd6a656, LeafDark = 0x1a472a, LeafMid = 0x265c36, LeafLight = 0x357544;
        static Material stoneFloor;

        static readonly Vector3[] NpcTables = { new(4.15f, 0, -4.15f), new(-4.15f, 0, -4.15f) };

        public static void Build(Transform root)
        {
            // Açık hava yaz gecesi atmosferi: koyu lacivert gökyüzü ve ferah gece sisi.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.082f, .095f, .125f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.024f, .040f, .068f);
            RenderSettings.fogDensity = .062f;

            // Gökyüzü kubbesi (gece laciverti + hafif yıldızlar)
            SkyAndCoast(root);

            // Taş döşeli bahçe zemini + etrafında çim kenarlıklar
            Floor(root);
            GardenPerimeter(root);

            // Ahşap pergola ve çapraz salkım ampuller
            PergolaAndStringLights(root);

            // Bahçe tabelası
            Sign(root);

            // Köşelerde gölgeli ağaçlar ve saksılar
            Tree(root, new(-5.4f, 0, 5.1f), 1.15f);
            Tree(root, new(5.4f, 0, -5.2f), 1.05f);
            Tree(root, new(-5.5f, 0, -5.1f), 0.95f);
            Tree(root, new(5.3f, 0, 4.9f), 1.0f);

            // İki yan masada çay bahçesi müdavimleri
            // Yan masalardaki NPC kalabalığı kapalı (Room.Crowds): oturan karakterler, taşlar ve masa ışıkları oyunu yavaşlatıyordu.
            if (Room.Crowds)
            {
                int style = 2;
                for (int t = 0; t < NpcTables.Length; t++)
                    style = NpcTable(root, NpcTables[t], t, style);
            }
        }

        static void Floor(Transform root)
        {
            if (!stoneFloor && Bootstrap.Current && Bootstrap.Current.lit)
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    int row = y / 32;
                    int offX = (x + (row % 2) * 16) % 32;
                    int offY = y % 32;
                    bool joint = offX < 2 || offY < 2;
                    float n = Mathf.PerlinNoise(x * .13f, y * .13f);
                    float blockTint = ((row * 7 + (x + (row % 2) * 16) / 32 * 13) % 5) * 0.025f;
                    var baseCol = new Color(.36f + blockTint, .34f + blockTint, .31f + blockTint) * (.86f + .24f * n);
                    tex.SetPixel(x, y, joint ? new Color(.14f, .18f, .13f) : baseCol);
                }
                tex.Apply(true);
                stoneFloor = new Material(Bootstrap.Current.lit);
                stoneFloor.SetTexture("_BaseMap", tex);
                stoneFloor.SetTextureScale("_BaseMap", new Vector2(8, 8));
                stoneFloor.SetColor("_BaseColor", Color.white);
                stoneFloor.SetFloat("_Smoothness", .18f);
            }
            Block(root, new(0, -.05f, 0), new(13f, .1f, 13f), stoneFloor, 0x5c5852);
            // Dış çim alan
            Box(root, new(0, -.09f, 0), new(28f, .06f, 28f), 0x163320);
        }

        static void SkyAndCoast(Transform root)
        {
            // Üst ve uzak arka plan gece laciverti duvar/ufuk
            Box(root, new(0, 12f, 0), new(34f, .2f, 34f), 0x091324, true);
            // Güney/batı tarafında koyu gece denizi düzlemi ve uzakta sıcak kıyı ışıkları
            Box(root, new(0, -.12f, -15f), new(36f, .05f, 12f), 0x0a1c2e);
            var rng = new System.Random(4242);
            for (int i = 0; i < 24; i++)
            {
                float sx = (float)(rng.NextDouble() * 22.0 - 11.0);
                float sy = (float)(rng.NextDouble() * 3.5 + 4.8);
                float sz = (i % 2 == 0 ? -11.5f : 11.5f);
                Ball(root, new(sx, sy, sz), Vector3.one * .06f, 0xfff3d1, true);
            }
            for (int i = 0; i < 11; i++)
            {
                float cx = -9.5f + i * 1.9f;
                int col = i % 3 == 0 ? 0xffcf77 : i % 3 == 1 ? 0xffe4a8 : 0xff9e66;
                Ball(root, new(cx, .55f + (i % 2) * .25f, -12.8f), Vector3.one * .11f, col, true);
            }
        }

        static void GardenPerimeter(Transform root)
        {
            for (int i = 0; i < 4; i++)
            {
                var side = Root(root, "BahceKenari");
                side.localRotation = Quaternion.Euler(0, i * 90, 0);
                // Alçak ahşap çit yatay kirişleri
                Box(side, new(0, .88f, 6.2f), new(12.4f, .08f, .08f), Wood);
                Box(side, new(0, .42f, 6.2f), new(12.4f, .07f, .07f), Wood);
                for (int x = -6; x <= 6; x++)
                {
                    Box(side, new(x, .52f, 6.2f), new(.11f, 1.04f, .11f), LightWood);
                    if (x < 6) Box(side, new(x + .5f, .48f, 6.2f), new(.05f, .86f, .04f), Wood);
                }
                // Çit dibinde yeşil çalı şeridi
                for (int k = -4; k <= 4; k += 2)
                {
                    Ball(side, new(k * 1.1f, .32f, 5.75f), new(.95f, .58f, .62f), (k + i) % 2 == 0 ? LeafDark : LeafMid);
                    if ((k + i) % 4 == 0)
                        Ball(side, new(k * 1.1f + .18f, .52f, 5.65f), new(.14f, .14f, .14f), 0xd95b7a);
                }
                if (i % 2 == 0) Place(side, "potted_plant_02", new(4.8f, 0, 5.1f), i * 50);
            }
        }

        static void PergolaAndStringLights(Transform root)
        {
            const float h = 3.55f, r = 3.65f;
            // 4 ana ahşap pergola direği (yürüyüş halkasının dışında, masadan uzakta)
            foreach (float sx in new[] { -r, r })
            foreach (float sz in new[] { -r, r })
                Block(root, new(sx, h * .5f, sz), new(.18f, h, .18f), Current?.walnut, Wood);

            // Üst çerçeve kirişleri
            foreach (float s in new[] { -r, r })
            {
                Block(root, new(0, h, s), new(r * 2 + .4f, .16f, .16f), Current?.walnut, LightWood);
                Block(root, new(s, h, 0), new(.16f, .16f, r * 2 + .4f), Current?.walnut, LightWood);
            }
            // Seyrek üst mertekler (gökyüzü aradan görünsün)
            for (int i = -2; i <= 2; i++)
                Block(root, new(i * 1.35f, h + .11f, 0), new(.08f, .10f, r * 2 + .2f), Current?.walnut, Wood);

            // Çapraz ve çevre sıcak salkım ampuller (string lights)
            Vector3[] starts = { new(-r, h - .08f, -r), new(-r, h - .08f, r), new(-r, h - .08f, -r), new(r, h - .08f, -r) };
            Vector3[] ends   = { new( r, h - .08f,  r), new( r, h - .08f, -r), new(-r, h - .08f,  r), new(r, h - .08f,  r) };
            for (int l = 0; l < starts.Length; l++)
            {
                int bulbs = 7;
                for (int b = 1; b < bulbs; b++)
                {
                    float t = (float)b / bulbs;
                    Vector3 p = Vector3.Lerp(starts[l], ends[l], t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * .34f; // Doğal kablo sarkması
                    Box(root, p + new Vector3(0, .04f, 0), new(.015f, .06f, .015f), 0x1c1c1c);
                    Ball(root, p, Vector3.one * .075f, 0xffd78a, true);
                }
            }

            // Pergola köşelerinde 4 yumuşak sıcak bahçe ışığı
            foreach (var p in new[] { new Vector3(-2.6f, 3.1f, -2.6f), new Vector3(2.6f, 3.1f, -2.6f),
                                      new Vector3(-2.6f, 3.1f,  2.6f), new Vector3(2.6f, 3.1f,  2.6f) })
            {
                var light = Root(root, "BahceAmpul", p).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .80f, .50f);
                light.intensity = 1.65f;
                light.range = 4.6f;
                light.shadows = LightShadows.None;
            }
        }

        static void Tree(Transform root, Vector3 pos, float scale)
        {
            var tree = Root(root, "Agac", pos);
            tree.localScale = Vector3.one * scale;
            Disc(tree, new(0, 1.35f, 0), .34f, 2.7f, Wood);
            Ball(tree, new(0, 3.2f, 0), new(2.3f, 1.7f, 2.3f), LeafDark);
            Ball(tree, new(.65f, 2.95f, .45f), new(1.5f, 1.2f, 1.5f), LeafMid);
            Ball(tree, new(-.55f, 3.45f, -.35f), new(1.4f, 1.15f, 1.4f), LeafLight);
        }

        static void Sign(Transform root)
        {
            var sign = Root(root, "BahceTabela", new(-2.1f, 3.18f, 3.66f));
            Box(sign, default, new(3.7f, .54f, .07f), 0x143326);
            Box(sign, new(0, 0, -.02f), new(3.82f, .62f, .03f), Brass);
            Box(sign, new(0, 0, -.045f), new(3.62f, .46f, .02f), 0x143326);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var t = Root(sign, "Yazı", new(0, .02f, -.064f));
            t.localScale = Vector3.one * .082f;
            var text = t.gameObject.AddComponent<TextMesh>();
            text.font = font;
            if (font && font.material) t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            text.text = "YAZLIK ÇAY BAHÇESİ";
            text.fontSize = 48;
            text.characterSize = .5f;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAlignment.Center;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color(1f, .88f, .54f);
            foreach (float y in new[] { .21f, -.21f })
                Box(sign, new(0, y, -.056f), new(3.52f, .02f, .012f), 0xffe08a, true);
        }

        static int NpcTable(Transform root, Vector3 at, int index, int style)
        {
            const float Half = .82f, ChairR = 1.25f;
            var table = Root(root, "BahceNPCMasasi", at);
            table.localRotation = Quaternion.Euler(0, 35f + index * 70f, 0);
            Block(table, new(0, .68f, 0), new(Half * 2 + .1f, .12f, Half * 2 + .1f), Current?.walnut, LightWood);
            Block(table, new(0, .745f, 0), new(Half * 2 - .06f, .012f, Half * 2 - .06f), Current?.felt, 0x13634b);
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Block(table, new(sx * (Half - .08f), .33f, sz * (Half - .08f)), new(.11f, .66f, .11f), Current?.walnut, Wood);
            var glow = Root(table, "MasaIşığı", new(0, 2.35f, 0)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .82f, .54f);
            glow.intensity = 2.6f;
            glow.range = 3.6f;
            glow.shadows = LightShadows.None;

            int count = Current && Current.characters != null ? Current.characters.Length : 4;
            for (int s = 0; s < 4; s++)
            {
                var side = Root(table, "Taraf");
                side.localRotation = Quaternion.Euler(0, s * 90, 0);
                Room.Chair(side, ChairR);
                if (s >= 3) continue;
                var seat = Root(side, "NPC", new(0, 0, SeatedFigure.HipDepth - ChairR));
                var figure = SeatedFigure.Create(seat, style % Mathf.Max(1, count), false);
                style++;
                if (figure == null) continue;
                var idle = seat.gameObject.AddComponent<NpcPlayer>();
                idle.Init(figure, index * 4 + s + 12, ChairR - Half);
                var tea = Root(side, "Çay", new(-.48f, .76f, -.44f));
                Disc(tea, new(0, .005f, 0), .075f, .01f, 0xd8d0c4);
                Disc(tea, new(0, .05f, 0), .047f, .085f, 0x8a2f12);
            }
            return style;
        }
    }
}
