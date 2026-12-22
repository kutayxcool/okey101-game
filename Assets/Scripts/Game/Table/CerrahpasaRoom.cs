using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.RoomArt;

namespace Okey.Game
{
    // "Cerrahpaşalılar Kahvehanesi": damalı karo zemin, alt yarısı çinili duvarlar, tabela, tezgâh ve semaver,
    // duvar televizyonu; üç köşede okey oynayan NPC masaları. Ana masa, çay ocağı ve Cemal Dayı'nın yolu
    // Mahalle Kahvesi ile aynı yerdedir (Room.Build ortak kısımları ekler).
    internal static class CerrahpasaRoom
    {
        const int Walnut = 0x4d2a1b, Oak = 0xa56d3e, Brass = 0xcb9950, Maroon = 0x6b1f22, Cream = 0xe9dcc0;
        static Material floorTiles, wallTiles;

        // Köşe masaları: kuzeydoğu Cemal Dayı'nın yeri olduğu için boş kalır.
        static readonly Vector3[] NpcTables = { new(4.05f, 0, -4.05f), new(-4.05f, 0, -4.05f), new(-4.05f, 0, 4.05f) };

        public static void Build(Transform root)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.068f, .062f, .056f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.026f, .024f, .022f);
            RenderSettings.fogDensity = .12f;

            Floor(root);
            Box(root, new(0, 4, 0), new(12, .1f, 12), 0xb9ad94);
            for (int i = 0; i < 4; i++)
            {
                var wall = Root(root, "Duvar");
                wall.localRotation = Quaternion.Euler(0, i * 90, 0);
                Block(wall, new(0, 2.3f, 6), new(12, 3.4f, .1f), Tinted(Current?.plaster, new Color(.93f, .86f, .74f)), Cream);
                Block(wall, new(0, .62f, 5.93f), new(12, 1.24f, .06f), WallTiles(), 0x2f7f86);
                Box(wall, new(0, 1.26f, 5.88f), new(12, .06f, .12f), Maroon);
                Block(wall, new(0, 3.87f, 5.82f), new(12, .16f, .3f), Current?.walnut, Walnut);
                if (i != 0) Window(wall);
                Place(wall, "fancy_picture_frame_01", new(-4.6f, 1.95f, 5.9f));
                if (i % 2 == 1) Place(wall, "potted_plant_02", new(5.05f, 0, 5.05f), i * 41);
            }
            Sign(root);
            Counter(root);
            Television(root);
            Scarves(root);
            foreach (var fanPos in new[] { new Vector3(-2.6f, 3.31f, -1.2f), new Vector3(2.4f, 3.31f, 1.6f) })
            {
                var fan = Place(root, "ceiling_fan", fanPos);
                if (fan) fan.gameObject.AddComponent<CeilingFan>();
            }
            Place(root, "wall_clock", new(-5.87f, 2.75f, -1.6f), 90);
            // Yan masalardaki NPC kalabalığı kapalı (Room.Crowds): oturan karakterler, taşlar ve masa ışıkları oyunu yavaşlatıyordu.
            if (Room.Crowds)
            {
                int style = 4; // Yan masalarda önce yeni karakterler otursun.
                for (int t = 0; t < NpcTables.Length; t++)
                    style = NpcTable(root, NpcTables[t], t, style);
            }
        }

        static Material Tinted(Material source, Color tint)
        {
            if (!source) return null;
            var m = new Material(source);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
            return m;
        }

        static Material Checker(int size, Color a, Color b, Vector2 tiling, float smooth)
        {
            if (!Bootstrap.Current || !Bootstrap.Current.lit) return null;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            int half = size / 2;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool grout = x % half < 2 || y % half < 2;
                var c = ((x / half + y / half) % 2 == 0 ? a : b) * (1f - .06f * Mathf.PerlinNoise(x * .21f, y * .17f));
                tex.SetPixel(x, y, grout ? Color.Lerp(c, new Color(.55f, .52f, .48f), .7f) : c);
            }
            tex.Apply(true);
            var m = new Material(Bootstrap.Current.lit);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static Material WallTiles() => wallTiles ? wallTiles :
            wallTiles = Checker(64, new Color(.16f, .45f, .48f), new Color(.85f, .88f, .82f), new Vector2(40, 4), .55f);

        static void Floor(Transform root)
        {
            if (!floorTiles)
                floorTiles = Checker(64, new Color(.86f, .82f, .74f), new Color(.14f, .13f, .13f), new Vector2(10, 10), .42f);
            Block(root, new(0, -.05f, 0), new(12, .1f, 12), floorTiles, 0x7a6f62);
        }

        static void Window(Transform wall)
        {
            Box(wall, new(1.9f, 2.35f, 5.85f), new(2.1f, 1.7f, .12f), Walnut);
            Box(wall, new(1.9f, 2.35f, 5.76f), new(1.9f, 1.5f, .06f), 0x0d1a24, true);
            Box(wall, new(1.9f, 2.35f, 5.68f), new(.05f, 1.54f, .09f), Walnut);
            Box(wall, new(1.9f, 2.62f, 5.68f), new(1.94f, .05f, .09f), Walnut);
            Box(wall, new(1.9f, 1.47f, 5.65f), new(2.18f, .07f, .3f), Brass);
        }

        static void Sign(Transform root)
        {
            // Kuzey duvarında koyu yeşil zemin üzerine pirinç harfli tabela.
            var sign = Root(root, "Tabela", new(-2.3f, 3.12f, 5.86f));
            Box(sign, default, new(4.3f, .62f, .07f), 0x163a2c);
            Box(sign, new(0, 0, -.02f), new(4.42f, .7f, .03f), Brass);
            Box(sign, new(0, 0, -.045f), new(4.22f, .54f, .02f), 0x163a2c);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Yazı uzaktan okunsun: büyük harf, koyu gölge ve kendi kendine parlayan (ışıktan bağımsız) altın renk.
            TextMesh Line(string name, Vector3 local, Color color)
            {
                var t = Root(sign, name, local);
                t.localScale = Vector3.one * .088f;
                var text = t.gameObject.AddComponent<TextMesh>();
                text.font = font;
                if (font && font.material) t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                text.text = "CERRAHPAŞALILAR KAHVEHANESİ";
                text.fontSize = 48;
                text.characterSize = .5f;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAlignment.Center;
                text.anchor = TextAnchor.MiddleCenter;
                text.color = color;
                return text;
            }
            Line("YazıGölgesi", new(.018f, .012f, -.058f), new Color(.02f, .05f, .03f));
            Line("Yazı", new(0, .03f, -.066f), new Color(1f, .84f, .45f));
            // İnce parlayan kenar şeritleri ve önden vuran sıcak ışık: hafif neon tabela havası.
            foreach (float y in new[] { .245f, -.245f })
                Box(sign, new(0, y, -.058f), new(4.1f, .022f, .012f), 0xffcf7a, true);
            foreach (float x in new[] { -2.04f, 2.04f })
                Box(sign, new(x, 0, -.058f), new(.022f, .51f, .012f), 0xffcf7a, true);
            var glow = Root(sign, "TabelaParıltısı", new(0, 0, -.35f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .8f, .5f);
            glow.intensity = 1.6f;
            glow.range = 1.6f;
            glow.shadows = LightShadows.None;
            var lamp = Root(sign, "TabelaIşığı", new(0, .55f, -.45f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.localRotation = Quaternion.Euler(50, 180, 0);
            lamp.color = new Color(1f, .82f, .55f);
            lamp.intensity = 3.4f;
            lamp.range = 3f;
            lamp.spotAngle = 100;
            lamp.shadows = LightShadows.None;
        }

        static void Counter(Transform root)
        {
            // Doğu duvarı boyunca tezgâh, üstünde iki semaver ve ince belli bardaklar.
            var counter = Root(root, "Tezgah", new(5.25f, 0, -1.2f));
            Block(counter, new(0, .52f, 0), new(.9f, 1.04f, 3.2f), Current?.panels, Walnut);
            Block(counter, new(-.02f, 1.07f, 0), new(1.0f, .07f, 3.36f), Current?.walnut, Oak);
            for (int k = 0; k < 2; k++)
            {
                var samovar = Root(counter, "Semaver", new(.05f, 1.1f, -.9f + k * 1.6f));
                Disc(samovar, new(0, .03f, 0), .30f, .06f, Brass);
                Disc(samovar, new(0, .26f, 0), .36f, .42f, 0xb8bcc0);
                Disc(samovar, new(0, .5f, 0), .26f, .08f, Brass);
                Disc(samovar, new(0, .62f, 0), .18f, .16f, 0xc56a3a);
                Box(samovar, new(-.2f, .2f, 0), new(.12f, .03f, .03f), Brass);
            }
            for (int g = 0; g < 7; g++)
            {
                var glass = Root(counter, "Bardak", new(-.25f, 1.1f, -.45f + g * .15f));
                Disc(glass, new(0, .01f, 0), .07f, .01f, 0xd8d0c4);
                Disc(glass, new(0, .055f, 0), .045f, .085f, 0x8a2f12);
            }
            var light = Root(counter, "TezgahIşığı", new(-.4f, 2.4f, 0)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .72f, .44f);
            light.range = 2.8f;
            light.intensity = .9f;
        }

        static void Television(Transform root)
        {
            // Batı duvarında eski tüplü televizyon rafı; ekranda maç ışığı titrer.
            var tv = Root(root, "Televizyon", new(-5.62f, 2.25f, 1.4f));
            tv.localRotation = Quaternion.Euler(0, 90, 0);
            Box(tv, new(0, -.42f, -.1f), new(1.1f, .05f, .55f), Walnut);
            Box(tv, new(0, 0, 0), new(.92f, .66f, .52f), 0x1d1b1a);
            Box(tv, new(-.06f, .02f, .262f), new(.66f, .5f, .01f), 0x2c5f8a, true);
            Box(tv, new(.36f, .1f, .262f), new(.08f, .3f, .012f), 0x3a3633);
            var glow = Root(tv, "Ekran", new(0, 0, .7f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(.5f, .7f, 1f);
            glow.range = 2.2f;
            glow.intensity = .45f;
            glow.gameObject.AddComponent<Flicker>();
        }

        static void Scarves(Transform root)
        {
            // Bordo-krem çizgili mahalle atkıları ve eski mahalle fotoğrafları (marka kullanılmaz).
            for (int k = 0; k < 2; k++)
            {
                var scarf = Root(root, "Atkı", new(1.2f + k * 1.6f, 2.55f, -5.9f));
                for (int j = 0; j < 8; j++)
                    Box(scarf, new(-.42f + j * .12f, 0, 0), new(.12f, .2f, .02f), j % 2 == 0 ? Maroon : Cream);
            }
            for (int k = 0; k < 3; k++)
            {
                var frame = Root(root, "Fotoğraf", new(-3.6f + k * .8f, 2.2f, -5.92f));
                Box(frame, default, new(.56f, .42f, .03f), Walnut);
                Box(frame, new(0, 0, .018f), new(.46f, .32f, .01f), k == 1 ? 0x6b5d48 : 0x4f4a42);
            }
        }

        // Kare okey masası, 4 sandalye, 3–4 oturan NPC; NPC'ler taş oynar, çay içer, etrafa bakar.
        static int NpcTable(Transform root, Vector3 at, int index, int style)
        {
            const float Half = .82f, ChairR = 1.25f;
            var table = Root(root, "NPC Masası", at);
            table.localRotation = Quaternion.Euler(0, 45f + index * 90f, 0);
            Block(table, new(0, .68f, 0), new(Half * 2 + .1f, .12f, Half * 2 + .1f), Current?.walnut, Walnut);
            Block(table, new(0, .745f, 0), new(Half * 2 - .06f, .012f, Half * 2 - .06f), Current?.felt, 0x126049);
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Block(table, new(sx * (Half - .08f), .33f, sz * (Half - .08f)), new(.11f, .66f, .11f), Current?.walnut, Walnut);
            Room.Lamp(table, false);
            // Loş ama masadaki taşlar seçilsin diye sarkıtın altına sıcak, kısa menzilli bir ışık.
            var glow = Root(table, "MasaIşığı", new(0, 2.15f, 0)).gameObject.AddComponent<Light>();
            glow.type = LightType.Spot;
            glow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            glow.color = new Color(1f, .8f, .56f);
            glow.intensity = 4.5f;
            glow.range = 3.4f;
            glow.spotAngle = 105;
            glow.innerSpotAngle = 55;
            glow.shadows = LightShadows.None;
            int seated = index == 1 ? 3 : 4;
            for (int s = 0; s < 4; s++)
            {
                var side = Root(table, "Taraf");
                side.localRotation = Quaternion.Euler(0, s * 90, 0);
                Room.Chair(side, ChairR);
                // Istaka ve yüzü kapalı taşlar.
                var rack = Root(side, "Istaka", new(0, .755f, -Half + .2f));
                Box(rack, new(0, .03f, 0), new(.92f, .06f, .09f), Oak);
                Box(rack, new(0, .09f, -.03f), new(.92f, .08f, .025f), Oak);
                for (int k = 0; k < 13; k++)
                    Tiles.Make(rack, new(-.4f + k * .066f, .1f, .002f), -1, .056f);
                Tiles.Make(side, new(.42f, .76f, -.38f), (index * 13 + s * 7) % 104, .06f, true);
                if (s >= seated) continue;
                // Oturan NPC: seat orijini, karakterin kalçası sandalyeye gelecek şekilde masanın içinde.
                var seat = Root(side, "NPC", new(0, 0, SeatedFigure.HipDepth - ChairR));
                var figure = SeatedFigure.Create(seat, style % Mathf.Max(1, CharacterCount), false);
                style++;
                if (figure == null) continue;
                var idle = seat.gameObject.AddComponent<NpcPlayer>();
                idle.Init(figure, index * 4 + s, ChairR - Half);
                var glassAt = new Vector3(-.5f, .76f, -.45f);
                var tea = Root(side, "Çay", glassAt);
                Disc(tea, new(0, .005f, 0), .075f, .01f, 0xd8d0c4);
                Disc(tea, new(0, .05f, 0), .047f, .085f, 0x8a2f12);
            }
            return style;
        }

        static int CharacterCount => Current && Current.characters != null ? Current.characters.Length : 4;
    }

    // Televizyon ışığının yumuşak titremesi.
    internal sealed class Flicker : MonoBehaviour
    {
        Light lamp;
        float baseIntensity;
        void Awake() { lamp = GetComponent<Light>(); baseIntensity = lamp ? lamp.intensity : 0; }
        void Update()
        {
            if (!lamp) return;
            float n = Mathf.PerlinNoise(Time.time * 2.3f, 0.37f);
            lamp.intensity = baseIntensity * (.6f + .8f * n);
            lamp.color = Color.Lerp(new Color(.45f, .62f, 1f), new Color(.7f, .9f, .75f), Mathf.PerlinNoise(Time.time * .7f, 3.1f));
        }
    }
}
