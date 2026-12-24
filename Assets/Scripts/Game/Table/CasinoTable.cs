using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core;
using Okey.Core.Casino;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal static class TableLayout
    {
        // Koltuk açıları (derece). Krupiyeli masalarda +Z tarafı boş kalır; krupiye orada durur.
        // Rulette koltuklar masa kenarına dik bakar: 0 uzun kenarın ortası (en iyi yer), 1 çark tarafı,
        // 2 ve 4 köşeler, 3 dar uç, 5 krupiye kenarı.
        public static float[] Yaws(int game) => game switch
        {
            RoomRules.Blackjack => new float[] { -90, -30, 30, 90 },
            RoomRules.Roulette => new float[] { 0, 12, -24, -90, -142, 180 },
            _ => new float[] { 0, -60, -120, -180, -240, -300 }
        };

        public static bool HasDealer(int game) => game is RoomRules.Blackjack or RoomRules.Roulette;

        // Poker masası stadyum biçimlidir: uzun ekseni Z boyunca, iki ucu yarım daire.
        public const float PokerHalfLength = 1.62f, PokerHalfWidth = 1.0f;

        // Rulet masası gerçeğindeki gibi uzun, köşeleri yuvarlatılmış dikdörtgendir (uzun ekseni X).
        // Çark -X ucunda durur; krupiye +Z kenarında çarkla halının arasında ayaktadır.
        public const float RouletteHalfLength = 1.62f, RouletteHalfWidth = .9f, RouletteCorner = .42f;
        public static readonly Vector3 RouletteWheel = new(-.88f, 0, 0);
        public static readonly Vector3 RouletteDealer = new(-.6f, 0, 1.32f);

        // Merkezden verilen yöne (XZ, birim) masa kenarına uzaklık.
        public static float StadiumEdge(Vector2 d)
        {
            float straight = PokerHalfLength - PokerHalfWidth;
            if (Mathf.Abs(d.x) > 1e-4f)
            {
                float t = PokerHalfWidth / Mathf.Abs(d.x);
                if (Mathf.Abs(d.y * t) <= straight) return t;
            }
            var c = new Vector2(0, Mathf.Sign(d.y) * straight);
            float dc = Vector2.Dot(d, c);
            return dc + Mathf.Sqrt(dc * dc - c.sqrMagnitude + PokerHalfWidth * PokerHalfWidth);
        }

        public static float RoundedRectEdge(Vector2 d)
        {
            float a = RouletteHalfLength, b = RouletteHalfWidth, r = RouletteCorner;
            float t = Mathf.Min(Mathf.Abs(d.x) > 1e-4f ? a / Mathf.Abs(d.x) : 1e4f, Mathf.Abs(d.y) > 1e-4f ? b / Mathf.Abs(d.y) : 1e4f);
            var p = d * t;
            if (Mathf.Abs(p.x) <= a - r || Mathf.Abs(p.y) <= b - r) return t;
            var c = new Vector2(Mathf.Sign(d.x) * (a - r), Mathf.Sign(d.y) * (b - r));
            float dc = Vector2.Dot(d, c);
            return dc + Mathf.Sqrt(Mathf.Max(0, dc * dc - c.sqrMagnitude + r * r));
        }

        // Masa biçimi: 0 yuvarlak, 1 stadyum (poker), 2 yarım ay (yirmibir; düz kenarda krupiye), 3 dikdörtgen (rulet), 4 bilek güreşi masası.
        public static int Shape(int game) => game switch
        {
            RoomRules.Poker => 1, RoomRules.Blackjack => 2, RoomRules.Roulette => 3, RoomRules.BilekGuresi => 4, _ => 0
        };
        public const float HalfMoonChord = .8f;

        public static float Edge(int shape, Vector2 d)
        {
            if (shape == 1) return StadiumEdge(d);
            if (shape == 3) return RoundedRectEdge(d);
            float r = Room.CasinoRadius;
            if (shape == 2 && d.y > 1e-4f) r = Mathf.Min(r, HalfMoonChord / d.y);
            return r;
        }

        // Koltuk köklerinin oda içindeki yeri. Yuvarlak masada hepsi merkezdedir (sandalye kökten 1,87 m geride,
        // masa kenarı 1,3 m geride). Poker ovalinde koltuk kendi yönünde dışarı kayar; rulette kenara dik
        // bakabilmesi için yana da kayar (kökün yerel z = -1,3 noktası masanın kenarına denk gelir).
        public static Vector3[] Shifts(int game)
        {
            var yaws = Yaws(game);
            var o = new Vector3[yaws.Length];
            if (game == RoomRules.Roulette)
                return new Vector3[]
                {
                    new(.1f, 0, .4f), new(-1.017f, 0, .381f), new(.842f, 0, .324f),
                    new(.32f, 0, -.12f), new(.658f, 0, -.213f), new(.35f, 0, -.4f)
                };
            if (game != RoomRules.Poker) return o;
            for (int i = 0; i < yaws.Length; i++)
            {
                float r = yaws[i] * Mathf.Deg2Rad;
                o[i] = SeatShift(yaws[i], StadiumEdge(new Vector2(-Mathf.Sin(r), -Mathf.Cos(r))) - Room.CasinoRadius);
            }
            return o;
        }

        public static Vector3 SeatShift(float yaw, float offset) => Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, -offset);
    }

    // Kumar masasının görüntüsü: kartlar, fiş yığınları, rulet çarkı ve bahis halıları, krupiye.
    internal sealed class CasinoTable
    {
        const float Felt = CardTable.Felt, ChipD = .038f, ChipH = .0036f;
        static readonly int[] Denoms = { 100000, 25000, 5000, 1000, 500, 100 };
        static readonly Color32[] DenomColors =
        {
            new(122, 58, 160, 255), new(28, 28, 30, 255), new(34, 120, 64, 255),
            new(32, 74, 168, 255), new(178, 34, 38, 255), new(226, 222, 214, 255)
        };
        static readonly Material[] chipMats = new Material[Denoms.Length];
        // Rulette her oyuncunun fişi kendi rengindedir (değersiz renkli fiş); halıda kimin bahsi olduğu böyle anlaşılır.
        static readonly Color32[] SeatColors =
        {
            new(36, 98, 200, 255), new(232, 190, 36, 255), new(224, 102, 166, 255),
            new(234, 120, 30, 255), new(124, 72, 184, 255), new(38, 170, 158, 255)
        };
        static readonly string[] SeatColorNames = { "mavi", "sarı", "pembe", "turuncu", "mor", "turkuaz" };
        static readonly Material[] seatChipMats = new Material[SeatColors.Length];
        public static string SeatColorName(int seat) => SeatColorNames[((seat % SeatColorNames.Length) + SeatColorNames.Length) % SeatColorNames.Length];
        static Font font;

        readonly Bootstrap app;
        readonly Transform root;
        internal Vector3 WorldPoint(Vector3 local) => root.TransformPoint(local);
        readonly Transform[] seats;
        readonly int n, me, game;
        readonly AudioSource audio, rolling;
        readonly Dictionary<string, (int id, CardMotion m)> cards = new();
        readonly Dictionary<string, (int amount, Transform t)> stacks = new();
        readonly HashSet<string> touchedCards = new(), touchedStacks = new();
        readonly TextMesh[] labels;
        readonly TextMesh centerText;
        readonly Dictionary<string, (string sig, Transform t)> columns = new();
        readonly HashSet<string> touchedColumns = new();
        Transform layout, dolly;
        TextMesh marqueeBig, marqueeList;
        readonly DealerFigure dealer;
        Transform rotor, ball, dealerButton, shoe;
        CasinoInfo info;
        Snapshot view;
        float rotorAngle, infoAt, spinStartLocal = -1, lastClick;
        int spinResult = -1, lastRound = -1, landed = -1;
        bool rollingOn;

        public CasinoInfo Info => info;
        public int Game => game;

        public CasinoTable(Bootstrap app, Transform room, Transform[] seats, int count, int me, Snapshot v)
        {
            this.app = app;
            this.seats = seats;
            n = count;
            this.me = me;
            game = v.game;
            root = Root(room, "Kumar");
            EnsureAssets();
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = .5f;
            audio.volume = .8f;
            labels = new TextMesh[n];
            for (int s = 0; s < n; s++)
            {
                labels[s] = Label(root, "", SeatPoint(s, new Vector3(0, Felt + .36f, -1.02f)), .028f, Color.white);
                labels[s].gameObject.SetActive(false);
            }
            centerText = Label(root, "", new Vector3(0, Felt + .02f, game == RoomRules.Blackjack ? .12f : -.0f), .05f, new Color(1f, .93f, .7f));
            centerText.transform.localRotation = Face * Quaternion.Euler(90, 0, 0);

            if (game == RoomRules.Blackjack) BuildBlackjack();
            else if (game == RoomRules.Roulette)
            {
                BuildWheel();
                BuildLayout();
                BuildDealerTray();
                BuildMarquee(v.casino != null ? v.casino.limit : 0);
                rolling = root.gameObject.AddComponent<AudioSource>();
                rolling.clip = RollingClip();
                rolling.loop = true;
                rolling.spatialBlend = .4f;
                rolling.volume = 0;
            }
            else BuildPoker();

            if (TableLayout.HasDealer(game))
                dealer = DealerFigure.Create(room, game == RoomRules.Roulette ? TableLayout.RouletteDealer : new Vector3(0, 0, TableLayout.HalfMoonChord + .3f), 180f,
                    game == RoomRules.Roulette ? 6 : CareerMode.AtTable && CareerMode.State.InRisk ? 3 : 4);
            Refresh(v);
        }

        // Salonda boş duran masa: oyundakiyle aynı baskı, çark ve fişler; kendisi oynanmaz (kariyer mekânları).
        CasinoTable(Transform p, int casinoGame, Transform[] chairs)
        {
            root = p;
            seats = chairs;
            n = chairs.Length;
            game = casinoGame;
            EnsureAssets();
            if (game == RoomRules.Blackjack) BuildBlackjack();
            else if (game == RoomRules.Roulette)
            {
                BuildWheel();
                BuildLayout();
                BuildDealerTray();
                BuildMarquee(0);
            }
            else BuildPoker();
        }

        internal static void Decor(Transform p, int game)
        {
            Room.CasinoTop(p, TableLayout.Shape(game));
            var yaws = TableLayout.Yaws(game);
            var shifts = TableLayout.Shifts(game);
            var chairs = new Transform[yaws.Length];
            for (int i = 0; i < chairs.Length; i++)
            {
                chairs[i] = Root(p, "Koltuk", shifts[i]);
                chairs[i].localRotation = Quaternion.Euler(0, yaws[i], 0);
            }
            new CasinoTable(p, game, chairs);
            foreach (var hit in p.GetComponentsInChildren<Hit>(true)) Object.Destroy(hit.gameObject);
        }

        // Shapes.Lathe milimetre ister; bu dosyadaki profiller metredir.
        static Mesh Lathe(params Vector2[] profile) => Shapes.Lathe(System.Array.ConvertAll(profile, p => p * 1000f));

        Quaternion Face => seats[me] ? seats[me].localRotation : Quaternion.identity;
        Vector3 SeatPoint(int s, Vector3 local) => seats[s] ? seats[s].localPosition + seats[s].localRotation * local : local;

        static void EnsureAssets()
        {
            if (font) return;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < Denoms.Length; i++)
            {
                var m = new Material(Bootstrap.Current.lit) { name = "Fiş " + Denoms[i] };
                m.SetTexture("_BaseMap", ChipTexture(DenomColors[i]));
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", .35f);
                chipMats[i] = m;
            }
            for (int i = 0; i < SeatColors.Length; i++)
            {
                var m = new Material(Bootstrap.Current.lit) { name = "Renkli Fiş " + SeatColorNames[i] };
                m.SetTexture("_BaseMap", ChipTexture(SeatColors[i]));
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", .35f);
                seatChipMats[i] = m;
            }
        }

        // Silindirin yanına sarılan doku: ana renk üzerinde altı beyaz kenar şeridi.
        static Texture2D ChipTexture(Color32 baseColor)
        {
            const int w = 96, h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            bool light = baseColor.r > 200 && baseColor.g > 200;
            var stripe = light ? new Color32(40, 70, 150, 255) : new Color32(240, 236, 226, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool s = (x % 16) < 5;
                    bool ring = Mathf.Abs(y - h / 2) > h / 2 - 3;
                    px[y * w + x] = s && !ring ? stripe : baseColor;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static TextMesh Label(Transform parent, string text, Vector3 pos, float lineHeight, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = Root(parent, "Yazı", pos);
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.font = font;
            t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = .5f;
            tm.lineSpacing = .95f;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = anchor;
            tm.color = color;
            t.localScale = Vector3.one * (lineHeight / 3.2f);
            return tm;
        }

        static TextMesh FlatText(Transform parent, string text, Vector3 pos, float yaw, float lineHeight, Color color)
        {
            var tm = Label(parent, text, pos, lineHeight, color);
            tm.transform.localRotation = Quaternion.Euler(90, yaw, 0);
            tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
            return tm;
        }

        // ---------- Masa düzenleri ----------

        void BuildBlackjack()
        {
            var felt = Root(root, "Yazılar");
            felt.localRotation = Quaternion.identity;
            // Krupiye tarafına doğru okunacak şekilde baskılar (oyuncular -Z yarısında).
            // Baskılar oyuncu tarafından okunur (oyuncular -Z yarısında, krupiye +Z düz kenarda).
            FlatText(felt, "BLACKJACK 3:2 ÖDER", new Vector3(0, Felt + .001f, .1f), 0, .055f, new Color(.95f, .84f, .45f));
            FlatText(felt, "Krupiye 17'de durur  ·  Sigorta 2:1", new Vector3(0, Felt + .001f, -.02f), 0, .03f, new Color(.9f, .9f, .85f, .85f));
            shoe = Root(root, "KartKutusu", new Vector3(.6f, Felt, .4f));
            shoe.localRotation = Quaternion.Euler(0, 210, 0);
            Box(shoe, new Vector3(0, .05f, 0), new Vector3(.12f, .1f, .2f), 0x3a2416);
            Box(shoe, new Vector3(0, .085f, -.09f), new Vector3(.1f, .04f, .03f), 0x101010);
            var slant = Box(shoe, new Vector3(0, .102f, 0), new Vector3(.11f, .004f, .19f), 0x7a1d1d);
            slant.localRotation = Quaternion.Euler(-12, 0, 0);
            Box(root, new Vector3(-.45f, Felt + .006f, .47f), new Vector3(.3f, .012f, .14f), 0x2b1a10); // kasa çekmecesi
            for (int s = 0; s < n; s++)
            {
                var c = SeatPoint(s, new Vector3(0, Felt + .0015f, -.74f));
                var ring = Root(root, "BahisHalkası", c);
                ring.localRotation = seats[s].localRotation;
                Vessel(ring, "Halka", Lathe(new Vector2(.072f, 0), new Vector2(.078f, .001f), new Vector2(.084f, 0)), Paint(0xe9d9a8));
                var hit = Target(ring, new Vector3(0, .01f, 0), new Vector3(.18f, .03f, .18f), Spot.CasinoBet, s);
                hit.gameObject.layer = 0;
            }
        }

        void BuildPoker()
        {
            // Yazılar oturan oyuncunun tarafına konur: masanın öbür ucunda, yatık açıyla okunmuyordu.
            FlatText(root, "TEXAS HOLD'EM", Face * new Vector3(0, 0, -.5f) + new Vector3(0, Felt + .003f, 0), 0, .075f, new Color(.95f, .84f, .45f, .8f)).transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
            FlatText(root, "♠ ♥ ♦ ♣", Face * new Vector3(0, 0, .42f) + new Vector3(0, Felt + .003f, 0), 0, .06f, new Color(.95f, .84f, .45f, .55f)).transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
            // Ortadaki beş açık kartın yerleri: ince altın çerçeveler.
            var lineMat = Paint(0xd8b866);
            for (int k = 0; k < 5; k++)
            {
                var slot = Root(root, "KartYeri", new Vector3((k - 2) * .092f, Felt + .0012f, 0));
                slot.localRotation = Face;
                foreach (var (pos, size) in new[] { (new Vector3(0, 0, .056f), new Vector3(.082f, .001f, .004f)), (new Vector3(0, 0, -.056f), new Vector3(.082f, .001f, .004f)),
                    (new Vector3(.041f, 0, 0), new Vector3(.004f, .001f, .116f)), (new Vector3(-.041f, 0, 0), new Vector3(.004f, .001f, .116f)) })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(slot, false);
                    bar.transform.localPosition = pos;
                    bar.transform.localScale = size;
                    bar.GetComponent<Renderer>().sharedMaterial = lineMat;
                }
            }
            dealerButton = Root(root, "Düğme");
            Disc(dealerButton, new Vector3(0, .004f, 0), .07f, .008f, 0xf2efe6);
            var d = FlatText(dealerButton, "D", new Vector3(0, .0095f, 0), 0, .045f, new Color(.08f, .08f, .08f));
            d.transform.localRotation = Quaternion.Euler(90, 0, 0);
            dealerButton.gameObject.SetActive(false);
        }

        // ---------- Rulet çarkı ----------

        void BuildWheel()
        {
            var wheel = Root(root, "RuletÇarkı", TableLayout.RouletteWheel + Vector3.up * Felt);
            var wood = Paint(0x4a2416); // koyu maun çark kasesi
            Vessel(wheel, "Kase", Lathe(new Vector2(.47f, 0), new Vector2(.48f, .06f), new Vector2(.465f, .085f), new Vector2(.44f, .08f),
                new Vector2(.39f, .055f), new Vector2(.34f, .04f), new Vector2(.33f, .035f)), wood);
            Vessel(wheel, "Pist", Lathe(new Vector2(.44f, .079f), new Vector2(.40f, .057f), new Vector2(.345f, .04f)), Paint(0x2a1810));
            rotor = Root(wheel, "Rotor", new Vector3(0, .028f, 0));
            Vessel(rotor, "Taban", Lathe(new Vector2(.33f, 0), new Vector2(.33f, .012f), new Vector2(.2f, .016f), new Vector2(.12f, .03f),
                new Vector2(.05f, .045f), new Vector2(0, .05f)), Paint(0x3b2214));
            int count = Roulette.WheelOrder.Length;
            var red = new List<Vector3>(); var black = new List<Vector3>(); var green = new List<Vector3>();
            float step = 360f / count;
            for (int k = 0; k < count; k++)
            {
                int num = Roulette.WheelOrder[k];
                var list = num == 0 ? green : Roulette.IsRed(num) ? red : black;
                float a0 = (k - .5f) * step, a1 = (k + .5f) * step;
                Wedge(list, .287f, .328f, a0, a1, .0135f);
                Wedge(list, .205f, .287f, a0, a1, .0125f);
                float mid = k * step * Mathf.Deg2Rad;
                var t = FlatText(rotor, num.ToString(), new Vector3(Mathf.Sin(mid) * .308f, .0145f, Mathf.Cos(mid) * .308f), k * step + 180, .022f, Color.white);
                t.characterSize = .45f;
                // Pirinç bölmeler
                float edge = a0 * Mathf.Deg2Rad;
                var fret = Box(rotor, new Vector3(Mathf.Sin(edge) * .246f, .02f, Mathf.Cos(edge) * .246f), new Vector3(.003f, .014f, .082f), 0xd6aa5a);
                fret.localRotation = Quaternion.Euler(0, a0, 0);
            }
            BuildMesh(rotor, "Kırmızı", red, 0xa11d1d);
            BuildMesh(rotor, "Siyah", black, 0x141414);
            BuildMesh(rotor, "Yeşil", green, 0x1d7a3a);
            Vessel(rotor, "Göbek", Lathe(new Vector2(.07f, .03f), new Vector2(.05f, .06f), new Vector2(.02f, .09f), new Vector2(.012f, .13f),
                new Vector2(.02f, .14f), new Vector2(0, .15f)), Paint(0xd6aa5a));
            for (int i = 0; i < 4; i++)
            {
                var arm = Box(rotor, new Vector3(0, .1f, 0), new Vector3(.012f, .012f, .2f), 0xd6aa5a);
                arm.localRotation = Quaternion.Euler(0, i * 45, 0);
                Ball(rotor, Quaternion.Euler(0, i * 45, 0) * new Vector3(0, .1f, .1f), Vector3.one * .02f, 0xd6aa5a);
                Ball(rotor, Quaternion.Euler(0, i * 45 + 180, 0) * new Vector3(0, .1f, .1f), Vector3.one * .02f, 0xd6aa5a);
            }
            // Top pistindeki sekiz pirinç saptırıcı (elmas): sırayla yatay ve dik.
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                var d = Box(wheel, new Vector3(Mathf.Sin(a) * .392f, .064f, Mathf.Cos(a) * .392f),
                    k % 2 == 0 ? new Vector3(.036f, .011f, .011f) : new Vector3(.011f, .024f, .011f), 0xd6aa5a);
                d.localRotation = Quaternion.Euler(0, k * 45f + 22.5f, 0) * Quaternion.Euler(k % 2 == 0 ? 45 : 0, 0, k % 2 == 0 ? 0 : 45) * Quaternion.Euler(-24, 0, 0);
            }
            // Kase dış kenarında ince pirinç halka.
            Vessel(wheel, "Halka", Lathe(new Vector2(.47f, .084f), new Vector2(.478f, .087f), new Vector2(.484f, .083f)), Paint(0xd6aa5a));
            ball = Ball(wheel, new Vector3(0, .07f, .38f), Vector3.one * .019f, 0xf4f1ea);
        }

        static void Wedge(List<Vector3> v, float r0, float r1, float a0, float a1, float y)
        {
            const int seg = 3;
            for (int i = 0; i < seg; i++)
            {
                float b0 = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad, b1 = Mathf.Lerp(a0, a1, (i + 1) / (float)seg) * Mathf.Deg2Rad;
                var p00 = new Vector3(Mathf.Sin(b0) * r0, y, Mathf.Cos(b0) * r0);
                var p01 = new Vector3(Mathf.Sin(b0) * r1, y, Mathf.Cos(b0) * r1);
                var p10 = new Vector3(Mathf.Sin(b1) * r0, y, Mathf.Cos(b1) * r0);
                var p11 = new Vector3(Mathf.Sin(b1) * r1, y, Mathf.Cos(b1) * r1);
                v.Add(p00); v.Add(p01); v.Add(p11);
                v.Add(p00); v.Add(p11); v.Add(p10);
            }
        }

        static void BuildMesh(Transform parent, string name, List<Vector3> tris, int color)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(tris);
            mesh.SetTriangles(Enumerable.Range(0, tris.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Vessel(parent, name, mesh, Paint(color));
        }

        static AudioClip RollingClip()
        {
            const int rate = 22050;
            int len = rate * 2;
            var data = new float[len];
            var r = new System.Random(5);
            float lp = 0, hp = 0, prev = 0;
            for (int i = 0; i < len; i++)
            {
                float x = (float)(r.NextDouble() * 2 - 1);
                lp += (x - lp) * .08f;
                hp = lp - prev;
                prev = lp;
                float wob = .6f + .4f * Mathf.Sin(i * 2f * Mathf.PI * 9f / rate);
                data[i] = (lp * .9f + hp * 2.5f) * wob * .35f;
            }
            // Döngü dikişini yumuşat.
            for (int i = 0; i < 400; i++) { float k = i / 400f; data[i] *= k; data[len - 1 - i] *= k; }
            var clip = AudioClip.Create("TopSesi", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- Rulet bahis halısı ----------
        // Gerçek masadaki gibi tek, büyük, ortak halı. Çizim düzlemi (halının yerel birimi): x ∈ [-.28,.28]
        // (0 çarka bakan -x ucunda, 2:1 kutuları +x ucunda), z ∈ [-.104,.104] (+z krupiyeye doğru, -z oyuncu
        // kenarı: düzineler ve dış bahisler). Baskı MatScale ile büyütülür; fişler büyütülmemiş halı kökünde durur.
        const float CW = .04f, CH = .048f, GX0 = -.24f, ZTop = .104f, StripH = .032f, MatScale = 2.8f;
        static readonly Vector3 MatCenter = new(.444f, 0, -.25f);
        const float ChipLift = .0042f; // baskının üstü, halı köküne göre

        void BuildLayout()
        {
            layout = Root(root, "BahisHalısı", MatCenter + Vector3.up * (Felt + .0008f));
            var print = Root(layout, "Baskı");
            print.localScale = Vector3.one * MatScale;
            var line = new Color(.95f, .92f, .84f);
            const int Gold = 0xd8b866, Ink = 0xeae4d2;
            float rowsBottom = ZTop - CH * 3, bottom = rowsBottom - StripH * 2;
            // Sayı kutuları: kırmızı ya da siyah zemin, beyaz rakam.
            for (int c = 0; c < 12; c++)
                for (int r = 0; r < 3; r++)
                {
                    int num = 3 * c + r + 1;
                    var center = Cell(c, r);
                    Box(print, center + Vector3.up * .0008f, new Vector3(CW * .86f, .0004f, CH * .84f), Roulette.IsRed(num) ? 0x9e1e1e : 0x161616);
                    FlatText(print, num.ToString(), center + Vector3.up * .0013f, 0, .021f, line);
                }
            // Sıfır: çarka doğru sivrilen yeşil kutu.
            float zt = ZTop, zb = rowsBottom, zm = (zt + zb) * .5f, x0 = GX0 - CW * .06f;
            var zero = new List<Vector3>();
            Vector3 A = new(x0, .001f, zt - .004f), B = new(x0, .001f, zb + .004f), C = new(GX0 - CW * .62f, .001f, zb + .004f),
                D = new(GX0 - CW * .97f, .001f, zm), E = new(GX0 - CW * .62f, .001f, zt - .004f);
            zero.AddRange(new[] { A, B, C, A, C, D, A, D, E });
            BuildMesh(print, "Sıfır", zero, 0x1d7a3a);
            FlatText(print, "0", new Vector3(GX0 - CW * .46f, .0013f, zm), 0, .026f, line);
            // 2:1 sütun kutuları
            for (int r = 0; r < 3; r++)
                FlatText(print, "2:1", new Vector3(-GX0 + CW * .5f, .0013f, ZTop - CH * (2 - r + .5f)), 0, .014f, line);
            // Düzineler ve dış bahisler
            string[] dozens = { "1. 12", "2. 12", "3. 12" };
            for (int d = 0; d < 3; d++)
                FlatText(print, dozens[d], new Vector3(GX0 + CW * (4 * d + 2), .0013f, rowsBottom - StripH * .5f), 0, .017f, line);
            string[] outer = { "1-18", "ÇİFT", "", "", "TEK", "19-36" };
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(GX0 + CW * (2 * i + 1), .0012f, rowsBottom - StripH * 1.5f);
                if (i == 2 || i == 3) Diamond(print, p, CW * .62f, StripH * .34f, i == 2 ? 0x9e1e1e : 0x161616);
                else FlatText(print, outer[i], p, 0, .015f, line);
            }
            // Çizgiler: sayı ızgarası, şeritler, 2:1 kutuları ve dış çerçeve.
            for (int c = 0; c <= 12; c++)
            {
                // Sayı satırlarında her sütun çizgisi; düzine şeridinde dörtte bir, dış şeritte ikide bir.
                float x = GX0 + c * CW;
                Line(print, new Vector3(x, 0, ZTop), new Vector3(x, 0, rowsBottom), Ink);
                if (c % 4 == 0) Line(print, new Vector3(x, 0, rowsBottom), new Vector3(x, 0, rowsBottom - StripH), Ink);
                if (c % 2 == 0) Line(print, new Vector3(x, 0, rowsBottom - StripH), new Vector3(x, 0, bottom), Ink);
            }
            for (int r = 0; r <= 3; r++) Line(print, new Vector3(GX0, 0, ZTop - r * CH), new Vector3(-GX0 + CW, 0, ZTop - r * CH), Ink);
            Line(print, new Vector3(GX0, 0, rowsBottom - StripH), new Vector3(-GX0, 0, rowsBottom - StripH), Ink);
            Line(print, new Vector3(GX0, 0, bottom), new Vector3(-GX0, 0, bottom), Ink);
            Line(print, new Vector3(-GX0 + CW, 0, ZTop), new Vector3(-GX0 + CW, 0, rowsBottom), Ink);
            // Sıfırın sivri kenarları
            Line(print, new Vector3(GX0, 0, zt), E, Ink); Line(print, E, D, Ink); Line(print, D, C, Ink); Line(print, C, new Vector3(GX0, 0, zb), Ink);
            // Altın dış çerçeve
            float fx0 = GX0 - CW * 1.08f, fx1 = -GX0 + CW * 1.08f, fz0 = bottom - .008f, fz1 = ZTop + .008f;
            Line(print, new Vector3(fx0, 0, fz1), new Vector3(fx1, 0, fz1), Gold, .0022f);
            Line(print, new Vector3(fx0, 0, fz0), new Vector3(fx1, 0, fz0), Gold, .0022f);
            Line(print, new Vector3(fx0, 0, fz0), new Vector3(fx0, 0, fz1), Gold, .0022f);
            Line(print, new Vector3(fx1, 0, fz0), new Vector3(fx1, 0, fz1), Gold, .0022f);
            FlatText(print, "TEK SIFIRLI RULET", new Vector3(.02f, .0012f, fz1 + .016f), 0, .014f, new Color(.95f, .84f, .45f, .8f));
            Target(layout, new Vector3(0, .008f, 0), new Vector3((fx1 - fx0) * MatScale, .016f, (fz1 - fz0) * MatScale), Spot.RouletteMat, me);
            // Kazanan sayıya konan işaretçi (dolly): şeffafa yakın gövde, pirinç tepe.
            dolly = Root(layout, "İşaretçi");
            Disc(dolly, new Vector3(0, .004f, 0), .036f, .008f, 0xe9e5dc);
            Disc(dolly, new Vector3(0, .02f, 0), .014f, .026f, 0xe9e5dc);
            Ball(dolly, new Vector3(0, .038f, 0), Vector3.one * .022f, 0xd6aa5a);
            dolly.gameObject.SetActive(false);
        }

        // İnce baskı çizgisi (çizim düzleminde iki nokta arası).
        static void Line(Transform parent, Vector3 a, Vector3 b, int color, float width = .0012f)
        {
            a.y = b.y = .0011f;
            var d = b - a;
            var t = Box(parent, (a + b) * .5f, new Vector3(width, .0003f, d.magnitude + width), color);
            t.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        }

        static void Diamond(Transform parent, Vector3 c, float w, float h, int color)
        {
            var top = c + new Vector3(0, 0, h); var right = c + new Vector3(w * .5f, 0, 0);
            var bot = c - new Vector3(0, 0, h); var left = c - new Vector3(w * .5f, 0, 0);
            BuildMesh(parent, "Elmas", new List<Vector3> { top, right, bot, top, bot, left }, color);
        }

        // Krupiyenin önündeki fiş rafı: oyuncu renklerinde dizili sütunlar.
        void BuildDealerTray()
        {
            var tray = Root(root, "FişRafı", new Vector3(TableLayout.RouletteDealer.x + .52f, Felt, .5f));
            Box(tray, new Vector3(0, .008f, 0), new Vector3(.5f, .016f, .14f), 0x2b1a10);
            for (int i = 0; i < 6; i++)
            {
                var parts = new List<(int seat, int count)> { (i, 14 + (i * 5) % 7) };
                ColorColumn(tray, new Vector3(-.2f + i * .08f, .016f, 0), parts);
            }
        }

        // Çarkın yanındaki son sayılar tabelası.
        void BuildMarquee(int limit)
        {
            var board = Root(root, "SayıTabelası", new Vector3(-1.36f, Felt, .56f));
            board.localRotation = Quaternion.Euler(0, -43, 0);
            Disc(board, new Vector3(0, .004f, 0), .14f, .008f, 0x1a1a1a);
            Disc(board, new Vector3(0, .11f, 0), .026f, .22f, 0x2a2a2a);
            Box(board, new Vector3(0, .5f, 0), new Vector3(.24f, .56f, .05f), 0x111111);
            Box(board, new Vector3(0, .5f, -.026f), new Vector3(.215f, .53f, .002f), 0x050505);
            marqueeBig = Label(board, "", new Vector3(0, .645f, -.028f), .1f, Color.white);
            marqueeList = Label(board, "", new Vector3(0, .40f, -.028f), .03f, Color.white);
            marqueeList.lineSpacing = .9f;
            var head = Label(board, limit > 0 ? "RULET\nMin " + CasinoHost.Money(limit) : "RULET", new Vector3(0, .745f, -.028f), .022f, new Color(.95f, .84f, .45f));
            head.lineSpacing = .9f;
            // Arkadan bakınca yazı panonun içinden görünmesin.
            foreach (var tm in new[] { marqueeBig, marqueeList, head }) tm.GetComponent<MeshRenderer>().sharedMaterial = TableText(font);
        }

        static string Colored(int num, string text = null)
        {
            string hex = num == 0 ? "3fbf6a" : Roulette.IsRed(num) ? "e2453c" : "e8e8e8";
            return $"<color=#{hex}>{text ?? num.ToString()}</color>";
        }

        static Vector3 Cell(int c, int r) => new(GX0 + CW * (c + .5f), 0, ZTop - CH * (2 - r + .5f));

        // Halıdaki bir noktaya denk gelen bahis. Kenara yakın tıklamalar ikili, köşe, sıra ve altılı bahis olur.
        public bool BetAt(Vector3 roomPoint, out RouletteBetKind kind, out int a)
        {
            kind = RouletteBetKind.Straight; a = -1;
            if (!layout || (uint)me >= (uint)n) return false;
            var p = layout.InverseTransformPoint(root.parent.TransformPoint(roomPoint)) / MatScale;
            float x = p.x, z = p.z;
            if (Mathf.Abs(x) > .29f || Mathf.Abs(z) > .11f) return false;
            float rowsBottom = ZTop - CH * 3;
            if (z < rowsBottom)
            {
                if (x < GX0 || x > -GX0) return false;
                int col = Mathf.Clamp(Mathf.FloorToInt((x - GX0) / CW), 0, 11);
                if (z > rowsBottom - StripH) { kind = RouletteBetKind.Dozen; a = col / 4; return true; }
                kind = (col / 2) switch
                {
                    0 => RouletteBetKind.Low, 1 => RouletteBetKind.Even, 2 => RouletteBetKind.Red,
                    3 => RouletteBetKind.Black, 4 => RouletteBetKind.Odd, _ => RouletteBetKind.High
                };
                a = 0;
                return true;
            }
            float fr = (ZTop - z) / CH;               // 0 üst satır … 3
            int rowFromTop = Mathf.Clamp(Mathf.FloorToInt(fr), 0, 2);
            int row = 2 - rowFromTop;                 // 0: 1,4,7… satırı
            float dz = fr - rowFromTop;               // 0 üst kenar, 1 alt kenar
            if (x > -GX0) { kind = RouletteBetKind.Column; a = row; return true; }
            if (x < GX0 - CW * .3f || (x < GX0 && dz is > .2f and < .8f)) { kind = RouletteBetKind.Straight; a = 0; return true; }
            float fx = (x - GX0) / CW;
            int c = Mathf.Clamp(Mathf.FloorToInt(fx), 0, 11);
            float dx = fx - c;
            const float e = .24f;
            bool left = dx < e, right = dx > 1 - e, top = dz < e, bottom = dz > 1 - e;
            int num = 3 * c + row + 1;
            // Sıfırla komşu bahisler
            if (x < GX0 + CW * e)
            {
                if (row == 0 && bottom) { kind = RouletteBetKind.Corner; a = 0; return true; }
                if (top && row < 2) { kind = RouletteBetKind.Trio; a = row == 1 ? 1 : 0; return true; }
                if (bottom && row > 0) { kind = RouletteBetKind.Trio; a = row == 2 ? 1 : 0; return true; }
                kind = RouletteBetKind.Split; a = row + 1; return true; // 0 ile 1/2/3
            }
            if (row == 0 && bottom)
            {
                if (left && c > 0) { kind = RouletteBetKind.SixLine; a = c - 1; return true; }
                if (right && c < 11) { kind = RouletteBetKind.SixLine; a = c; return true; }
                kind = RouletteBetKind.Street; a = c; return true;
            }
            int vr = top && row < 2 ? row : bottom && row > 0 ? row - 1 : -1; // satır arası (alttaki satır)
            int hc = left && c > 0 ? c - 1 : right && c < 11 ? c : -1;      // sütun arası (soldaki sütun)
            if (vr >= 0 && hc >= 0) { kind = RouletteBetKind.Corner; a = 3 * hc + vr + 1; return true; }
            if (vr >= 0) { int lo = 3 * c + vr + 1; kind = RouletteBetKind.Split; a = lo * 37 + lo + 1; return true; }
            if (hc >= 0) { int lo = 3 * hc + row + 1; kind = RouletteBetKind.Split; a = lo * 37 + lo + 3; return true; }
            kind = RouletteBetKind.Straight; a = num;
            return true;
        }

        static Vector3 BetLocal(RouletteBetKind kind, int a)
        {
            float rowsBottom = ZTop - CH * 3;
            switch (kind)
            {
                case RouletteBetKind.Dozen: return new Vector3(GX0 + CW * (4 * a + 2), 0, rowsBottom - StripH * .5f);
                case RouletteBetKind.Column: return new Vector3(-GX0 + CW * .5f, 0, ZTop - CH * (2 - a + .5f));
                case RouletteBetKind.Low: case RouletteBetKind.Even: case RouletteBetKind.Red:
                case RouletteBetKind.Black: case RouletteBetKind.Odd: case RouletteBetKind.High:
                    int i = kind switch
                    {
                        RouletteBetKind.Low => 0, RouletteBetKind.Even => 1, RouletteBetKind.Red => 2,
                        RouletteBetKind.Black => 3, RouletteBetKind.Odd => 4, _ => 5
                    };
                    return new Vector3(GX0 + CW * (2 * i + 1), 0, rowsBottom - StripH * 1.5f);
            }
            var nums = Roulette.Cover(kind, a);
            if (nums == null) return Vector3.zero;
            var sum = Vector3.zero;
            foreach (int num in nums)
                sum += num == 0 ? new Vector3(GX0 - CW * .5f, 0, ZTop - CH * 1.5f) : Cell((num - 1) / 3, (num - 1) % 3);
            var p = sum / nums.Length;
            if (kind is RouletteBetKind.Street or RouletteBetKind.SixLine) p.z = rowsBottom;
            if (kind == RouletteBetKind.Split && nums[0] == 0) p.x = GX0;
            return p;
        }

        // ---------- Fiş yığınları ----------

        static List<int> Breakdown(int amount)
        {
            var chips = new List<int>();
            for (int i = 0; i < Denoms.Length && chips.Count < 40; i++)
                while (amount >= Denoms[i] && chips.Count < 40) { chips.Add(i); amount -= Denoms[i]; }
            if (amount > 0 && chips.Count < 40) chips.Add(Denoms.Length - 1);
            return chips;
        }

        internal static Transform BuildStack(Transform parent, Vector3 pos, Quaternion rot, int amount, bool compact)
        {
            var t = Root(parent, "Fişler", pos);
            t.localRotation = rot;
            EnsureAssets();
            var chips = Breakdown(amount);
            int col = -1, last = -1, h = 0;
            var cols = new List<int>();
            foreach (int d in chips)
            {
                if (d != last || h >= (compact ? 8 : 14)) { col++; h = 0; last = d; }
                int cx = col % 4, cz = col / 4;
                var c = Disc(t, new Vector3((cx - 1.5f) * (ChipD + .004f) * (compact ? .6f : 1f), ChipH * (h + .5f) + (compact ? 0 : 0), cz * (ChipD + .004f)),
                    ChipD * (compact ? .8f : 1f), ChipH * .5f, 0xffffff);
                c.GetComponent<Renderer>().sharedMaterial = chipMats[d];
                c.localRotation = Quaternion.Euler(0, (h * 47) % 360, 0);
                h++;
            }
            return t;
        }

        void Stack(string key, Vector3 pos, Quaternion rot, int amount, bool compact = false, Transform parent = null)
        {
            touchedStacks.Add(key);
            if (stacks.TryGetValue(key, out var e))
            {
                if (e.amount == amount && e.t) { e.t.localPosition = pos; return; }
                if (e.t) Object.Destroy(e.t.gameObject);
                stacks.Remove(key);
            }
            if (amount <= 0) return;
            stacks[key] = (amount, BuildStack(parent ? parent : root, pos, rot, amount, compact));
        }

        // ---------- Kartlar ----------

        void Card(string key, int id, (Vector3 pos, Quaternion rot) pose, (Vector3 pos, Quaternion rot) spawn, float size = 1f)
        {
            touchedCards.Add(key);
            if (cards.TryGetValue(key, out var e))
            {
                if (e.id == id && e.m) { e.m.Set(pose, size); return; }
                if (e.m)
                {
                    // Kapalı kart açılıyor: aynı yerde ters çevrilmiş olarak doğar ve döner.
                    spawn = (e.m.transform.localPosition, e.m.transform.localRotation * Quaternion.Euler(0, 0, 180));
                    Object.Destroy(e.m.gameObject);
                }
                cards.Remove(key);
            }
            var m = CardTable.NewCard(root, id < 0 ? -1 : id, spawn);
            m.Set(pose, size);
            cards[key] = (id, m);
            Play(CardTable.FlickClip, .6f, Random.Range(.94f, 1.08f));
        }

        void Sweep()
        {
            foreach (var key in cards.Keys.Where(k => !touchedCards.Contains(k)).ToList())
            {
                var m = cards[key].m;
                if (m) m.Retire(game == RoomRules.Blackjack ? (new Vector3(-.45f, Felt + .02f, .47f), Quaternion.identity) : (new Vector3(0, Felt + .02f, .1f), Quaternion.identity));
                cards.Remove(key);
            }
            foreach (var key in stacks.Keys.Where(k => !touchedStacks.Contains(k)).ToList())
            {
                if (stacks[key].t) Object.Destroy(stacks[key].t.gameObject);
                stacks.Remove(key);
            }
            foreach (var key in columns.Keys.Where(k => !touchedColumns.Contains(k)).ToList())
            {
                if (columns[key].t) Object.Destroy(columns[key].t.gameObject);
                columns.Remove(key);
            }
            touchedCards.Clear();
            touchedStacks.Clear();
            touchedColumns.Clear();
        }

        (Vector3, Quaternion) ShoeSpawn => (new Vector3(.56f, Felt + .1f, .36f), Quaternion.Euler(0, 200, 180));
        (Vector3, Quaternion) CenterSpawn => (new Vector3(0, Felt + .05f, 0), Quaternion.Euler(0, 0, 180));

        // ---------- Yenileme ----------

        public void Refresh(Snapshot v)
        {
            view = v;
            info = v.casino;
            infoAt = Time.time;
            if (info == null) return;
            for (int s = 0; s < n; s++) UpdateLabel(s);
            switch (game)
            {
                case RoomRules.Blackjack: RefreshBlackjack(); break;
                case RoomRules.Roulette: RefreshRoulette(); break;
                default: RefreshPoker(); break;
            }
            Sweep();
        }

        void UpdateLabel(int s)
        {
            var c = view.chairs[s];
            bool seated = c.name != null && s != me;
            labels[s].gameObject.SetActive(seated);
            if (!seated) return;
            string name = c.name.StartsWith("Bot · ") ? c.name.Substring(6) : c.name;
            string extra = "";
            if (game == RoomRules.Poker)
            {
                if (info.Has(s, CasinoInfo.Folded)) extra = "\nPas";
                else if (info.lastMove != null && info.lastMove[s] >= 0 && info.stage < (int)PokerStage.HandOver)
                    extra = "\n" + PokerGame.MoveText((PokerMove)info.lastMove[s]);
                if (info.Has(s, CasinoInfo.Out)) extra = $"\n{info.places[s]}. oldu";
                if (info.stage >= (int)PokerStage.HandOver && info.scores != null && info.scores[s] >= 0 && info.showdown)
                    extra = "\n" + PokerHand.Name(info.scores[s]);
            }
            int chips = game == RoomRules.Poker ? info.bank[s] : info.bank[s];
            labels[s].text = name + "\n" + CasinoHost.Money(chips) + extra;
            labels[s].color = info.turnSeat == s ? new Color(1f, .85f, .35f) : Color.white;
        }

        internal Vector3 NameWorld(int seat) => labels[seat].transform.position;
        // Yirmibir puan rozetleri için ellerin dünyadaki ortası.
        internal Vector3 BjDealerWorld => root.TransformPoint(new Vector3(0, Felt + .01f, .42f));
        internal Vector3 BjHandWorld(int seat, int hand, int hands, int cards)
        {
            float hx = (hand - (hands - 1) * .5f) * .17f;
            int k = Mathf.Max(0, cards - 1);
            return root.TransformPoint(SeatPoint(seat, new Vector3(hx + k * .012f, Felt + .01f, -.6f + k * .015f)));
        }

        void RefreshBlackjack()
        {
            var face = Face;
            int dc = info.dealer?.Length ?? 0;
            for (int i = 0; i < dc; i++)
            {
                var pos = new Vector3((i - (dc - 1) * .5f) * .085f, Felt + .002f + i * .0003f, .42f);
                Card("d" + i, info.dealer[i], (pos, face * Quaternion.Euler(0, (i * 7) % 5 - 2, 0)), ShoeSpawn, 1.25f);
            }
            var bySeat = (info.hands ?? new CasinoHandInfo[0]).GroupBy(h => h.seat);
            foreach (var g in bySeat)
            {
                var hs = g.ToList();
                for (int j = 0; j < hs.Count; j++)
                {
                    var h = hs[j];
                    float hx = (j - (hs.Count - 1) * .5f) * .17f;
                    for (int k = 0; k < h.cards.Length; k++)
                    {
                        var local = new Vector3(hx + k * .024f, Felt + .002f + k * .0026f, -.6f + k * .03f);
                        var rot = face * Quaternion.Euler(0, h.doubled && k == 2 ? 90 : 0, 0);
                        Card($"p{h.seat}_{j}_{k}", h.cards[k], (SeatPoint(h.seat, local), rot), ShoeSpawn, h.seat == me ? 1.25f : 1.1f);
                    }
                    Stack($"hb{h.seat}_{j}", SeatPoint(h.seat, new Vector3(hx, Felt + .001f, -.76f)), seats[h.seat].localRotation, h.bet);
                }
            }
            for (int s = 0; s < n; s++)
            {
                if ((info.state[s] & CasinoInfo.Seated) == 0) continue;
                if (!bySeat.Any(g => g.Key == s))
                    Stack($"pb{s}", SeatPoint(s, new Vector3(0, Felt + .001f, -.74f)), seats[s].localRotation, info.pending[s]);
                Stack($"bank{s}", SeatPoint(s, new Vector3(.3f, Felt + .001f, -.9f)), seats[s].localRotation, info.bank[s], true);
                if (info.insurance != null && info.insurance[s] > 0)
                    Stack($"ins{s}", SeatPoint(s, new Vector3(0, Felt + .001f, -.48f)), seats[s].localRotation, info.insurance[s]);
            }
            // Masa göstergeleri açıkken krupiyenin puanı kartlarının üstündeki rozette yazar; çuhadaki yazıyla üst üste binmesin.
            centerText.text = dc > 0 && !app.settings.tableOverlays ? $"Krupiye {(info.dealer.Contains(-1) ? info.dealerTotal + " + ?" : info.dealerTotal.ToString())}" : "";
            if (info.round != lastRound && info.stage == (int)BjStage.Playing) lastRound = info.round;
            if (dealer != null && info.turnSeat >= 0) dealer.LookAt(SeatPoint(info.turnSeat, new Vector3(0, 1.2f, -1.6f)));
        }

        void RefreshPoker()
        {
            var face = Face;
            int bc = info.board?.Length ?? 0;
            for (int i = 0; i < bc; i++)
            {
                var local = new Vector3((i - 2) * .1f, Felt + .002f, .04f);
                Card("b" + i, info.board[i], (face * local, face), CenterSpawn, 1.35f);
            }
            for (int s = 0; s < n; s++)
            {
                if (!info.Has(s, CasinoInfo.Seated)) continue;
                for (int k = 0; k < 2; k++)
                {
                    int id = info.hole[s * 2 + k];
                    if (id == -1) continue;
                    bool mine = s == me;
                    var local = mine ? new Vector3((k - .5f) * .1f, Felt + .04f, -.86f) : new Vector3((k - .5f) * .055f, Felt + .002f + k * .0026f, -.78f);
                    var rot = mine ? seats[s].localRotation * Quaternion.Euler(-48, (k - .5f) * 8, 0) : face * Quaternion.Euler(0, (k - .5f) * 14, 0);
                    Card($"h{s}_{k}", id < 0 ? -1 : id, (SeatPoint(s, local), rot), CenterSpawn, mine ? 1.35f : 1f);
                }
                Stack($"stack{s}", SeatPoint(s, new Vector3(.3f, Felt + .001f, -.9f)), seats[s].localRotation, info.bank[s], true);
                Stack($"bet{s}", SeatPoint(s, new Vector3(0, Felt + .001f, -.58f)), seats[s].localRotation, info.bets[s]);
            }
            int pot = info.pot - (info.bets?.Sum() ?? 0);
            Stack("pot", new Vector3(0, Felt + .001f, -.16f), Quaternion.identity, Mathf.Max(0, pot));
            centerText.transform.localPosition = face * new Vector3(0, Felt + .002f, -.26f);
            centerText.text = info.pot > 0 ? "Pot " + CasinoHost.Money(info.pot) : "";
            if (dealerButton)
            {
                dealerButton.gameObject.SetActive(info.button >= 0);
                if (info.button >= 0) dealerButton.localPosition = SeatPoint(info.button, new Vector3(-.26f, Felt, -.7f));
            }
        }

        void RefreshRoulette()
        {
            int unit = Mathf.Max(1, info.limit);
            for (int s = 0; s < n; s++)
            {
                if (!info.Has(s, CasinoInfo.Seated)) continue;
                // Oyuncunun önündeki kendi renginde fişleri: en çok üç sütun.
                int count = Mathf.Clamp(info.bank[s] / unit, 0, 60);
                for (int k = 0; k < 3; k++)
                {
                    int here = Mathf.Clamp(count - k * 20, 0, 20);
                    var parts = new List<(int seat, int count)>();
                    if (here > 0) parts.Add((s, here));
                    Column($"bank{s}_{k}", root, SeatPoint(s, new Vector3(-.04f + k * .044f, Felt + .001f, -1.02f)), seats[s].localRotation, parts);
                }
            }
            // Aynı yere konan bahisler gerçekteki gibi tek sütunda üst üste durur; her oyuncunun dilimi kendi renginde.
            var spots = new Dictionary<(int kind, int a), List<(int seat, int count)>>();
            foreach (var b in info.chips ?? new CasinoBetInfo[0])
            {
                if (b.amount <= 0) continue;
                var key = (b.kind, b.a);
                if (!spots.TryGetValue(key, out var list)) spots[key] = list = new List<(int seat, int count)>();
                list.Add((b.seat, Mathf.Clamp(Mathf.CeilToInt(b.amount / (float)unit), 1, 20)));
            }
            float winnerHeight = 0;
            foreach (var kv in spots)
            {
                kv.Value.Sort((x, y) => x.seat.CompareTo(y.seat));
                var local = BetLocal((RouletteBetKind)kv.Key.kind, kv.Key.a) * MatScale + Vector3.up * ChipLift;
                Column($"r{kv.Key.kind}_{kv.Key.a}", layout, local, Quaternion.identity, kv.Value);
                if (kv.Key.kind == (int)RouletteBetKind.Straight && kv.Key.a == info.result)
                    winnerHeight = kv.Value.Sum(x => Mathf.Min(x.count, 40)) * ChipH;
            }
            if (info.stage == (int)RouletteStage.Spinning && spinResult != info.result)
            {
                spinResult = info.result;
                spinStartLocal = Time.time - info.stageTime;
                spinRotor0 = rotorAngle - SpinRotor(Time.time - spinStartLocal);
                landed = -1;
            }
            if (info.stage == (int)RouletteStage.Betting) { spinResult = -1; landed = -1; }
            // Sonuç belli olunca krupiye kazanan sayıya işaretçiyi koyar; yeni bahisler açılınca kaldırır.
            bool showDolly = info.stage == (int)RouletteStage.Result && info.result >= 0;
            if (dolly)
            {
                dolly.gameObject.SetActive(showDolly);
                if (showDolly) dolly.localPosition = BetLocal(RouletteBetKind.Straight, info.result) * MatScale + Vector3.up * (ChipLift + winnerHeight);
            }
            centerText.text = "";
            if (marqueeBig)
            {
                bool result = info.stage == (int)RouletteStage.Result && info.result >= 0;
                marqueeBig.text = result ? Colored(info.result) : info.stage == (int)RouletteStage.Spinning ? "<color=#d8b866>•••</color>" : "";
                var recent = (info.history ?? new int[0]).Skip(result ? 1 : 0).Take(9);
                // Gerçek tabeladaki gibi: kırmızılar sağa, siyahlar sola, sıfır ortaya.
                marqueeList.text = string.Join("\n", recent.Select(h => h == 0 ? Colored(h) : Roulette.IsRed(h) ? Colored(h, "      " + h) : Colored(h, h + "      ")));
            }
            if (dealer != null)
                dealer.LookAt(info.stage == (int)RouletteStage.Spinning
                    ? TableLayout.RouletteWheel + Vector3.up * .9f
                    : MatCenter + Vector3.up * .9f);
        }

        // Rulet fişi sütunu: dilimler alttan üste sırayla, her biri oyuncunun renginde. Yüksekliği bahis/masa limiti oranıdır.
        static Transform ColorColumn(Transform parent, Vector3 pos, List<(int seat, int count)> parts)
        {
            var t = Root(parent, "RenkliFişler", pos);
            int h = 0;
            foreach (var (seat, count) in parts)
                for (int i = 0; i < count && h < 40; i++, h++)
                {
                    var c = Disc(t, new Vector3(0, ChipH * (h + .5f), 0), ChipD, ChipH * .92f, 0xffffff);
                    c.GetComponent<Renderer>().sharedMaterial = seatChipMats[((seat % seatChipMats.Length) + seatChipMats.Length) % seatChipMats.Length];
                    c.localRotation = Quaternion.Euler(0, (h * 47) % 360, 0);
                }
            return t;
        }

        void Column(string key, Transform parent, Vector3 pos, Quaternion rot, List<(int seat, int count)> parts)
        {
            touchedColumns.Add(key);
            string sig = string.Join(",", parts.Select(x => x.seat * 1000 + x.count));
            if (columns.TryGetValue(key, out var e))
            {
                if (e.sig == sig && e.t) { e.t.localPosition = pos; e.t.localRotation = rot; return; }
                if (e.t) Object.Destroy(e.t.gameObject);
                columns.Remove(key);
            }
            if (parts.Count == 0 || !parent) return;
            var t = ColorColumn(parent, pos, parts);
            t.localRotation = rot;
            columns[key] = (sig, t);
        }

        // ---------- Rulet dönüşü ----------
        const float LandAt = 5.4f;
        float spinRotor0;

        static float SpinRotor(float t) => 210f * t - 13f * t * t;          // derece
        static float SpinBall(float t) => -(760f * t - 58f * t * t);

        static float PocketAngle(int number) => System.Array.IndexOf(Roulette.WheelOrder, number) * (360f / Roulette.WheelOrder.Length);

        void TickWheel(float dt)
        {
            if (!rotor) return;
            float t = spinStartLocal >= 0 ? Time.time - spinStartLocal : -1;
            bool spinning = info != null && spinResult >= 0 && t >= 0 && t < 30;
            if (spinning) rotorAngle = spinRotor0 + SpinRotor(Mathf.Min(t, 8f)) + Mathf.Max(0, t - 8f) * 2f;
            else rotorAngle += dt * 14f;
            rotor.localRotation = Quaternion.Euler(0, rotorAngle, 0);
            if (!ball) return;
            float ang, rad, y;
            if (spinning && t < LandAt)
            {
                float landRotor = spinRotor0 + SpinRotor(LandAt);
                float b0 = landRotor + PocketAngle(spinResult) - SpinBall(LandAt);
                ang = b0 + SpinBall(t);
                float drop = Mathf.Clamp01((t - 3.6f) / (LandAt - 3.6f));
                rad = Mathf.Lerp(.395f, .25f, drop * drop);
                y = Mathf.Lerp(.072f, .052f, drop) + Mathf.Abs(Mathf.Sin(t * 22f)) * .006f * drop;
                if (!rollingOn && rolling) { rolling.Play(); rollingOn = true; }
                if (rolling) rolling.volume = Mathf.Lerp(.5f, .15f, t / LandAt) * app.SfxVolume;
                if (drop > 0 && Time.time - lastClick > .09f + Random.value * .12f)
                {
                    lastClick = Time.time;
                    PlayTick(.25f * drop);
                }
            }
            else
            {
                int num = spinResult >= 0 ? spinResult : info?.history?.Length > 0 ? info.history[0] : 0;
                ang = rotorAngle + PocketAngle(num);
                rad = .245f;
                y = .052f;
                if (rollingOn && rolling) { rolling.Stop(); rollingOn = false; }
                if (spinning && landed != spinResult) { landed = spinResult; PlayTick(.8f); PlayTick(.5f); }
            }
            float a = ang * Mathf.Deg2Rad;
            ball.localPosition = new Vector3(Mathf.Sin(a) * rad, y, Mathf.Cos(a) * rad);
        }

        void PlayTick(float volume)
        {
            var clip = SoundBank.Pick("Sounds/Tiles", "tas_");
            if (clip) Play(clip, volume, Random.Range(1.6f, 2.0f));
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (!clip || !audio) return;
            audio.pitch = pitch;
            audio.PlayOneShot(clip, volume * app.SfxVolume);
        }

        public void SpeakDealer(AudioClip clip)
        {
            if (!clip || !audio) return;
            audio.pitch = 1f;
            audio.PlayOneShot(clip, .9f * app.SfxVolume);
        }

        public void Cue(int seat, int code)
        {
            switch (code)
            {
                case CasinoHost.CueChips:
                case CasinoHost.CueWin:
                case CasinoHost.CueBlackjack:
                case CasinoHost.CueShowdown:
                    for (int i = 0; i < 3; i++)
                    {
                        var clip = SoundBank.Pick("Sounds/Tiles", "tas_");
                        if (clip) Play(clip, .45f, Random.Range(1.25f, 1.5f));
                    }
                    break;
                case CasinoHost.CueDeal:
                    var shuffle = SoundBank.Pick("Sounds/Tiles", "karistirma_");
                    if (shuffle && game != RoomRules.Roulette) Play(shuffle, .25f, 1.3f);
                    if (dealer != null && game == RoomRules.Blackjack) dealer.Reach(new Vector3(.5f, Felt + .1f, .4f), .8f);
                    break;
                case CasinoHost.CueNoMoreBets:
                    if (dealer != null)
                        dealer.Reach(game == RoomRules.Roulette
                            ? TableLayout.RouletteWheel + new Vector3(.09f, Felt + .1f, .44f)
                            : new Vector3(-.2f, Felt + .12f, .3f), 1.2f);
                    break;
            }
        }

        public void Tick(float dt, float topDown)
        {
            if (game == RoomRules.Roulette) TickWheel(dt);
            var cam = app.MainCamera;
            if (cam)
                foreach (var l in labels)
                    if (l && l.gameObject.activeSelf)
                        l.transform.rotation = Quaternion.LookRotation(l.transform.position - cam.transform.position, Vector3.up);
            dealer?.Tick(dt);
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            dealer?.Dispose();
        }
    }

    // Ayakta duran krupiye: kahvehane karakterlerinden biri, kolları iki kemikli IK ile masaya uzanır.
    internal sealed class DealerFigure
    {
        readonly Transform model, head;
        readonly Arm left, right;
        Vector3 reach, look = new(0, 1, 0);
        float reachUntil;
        readonly Quaternion headRest;
        readonly FaceRig face;
        Quaternion headTurn = Quaternion.identity;

        sealed class Arm
        {
            public Transform upper, lower, hand;
            public float a, b;
            public Vector3 rest; // gövdenin yerelinde: kariyerde masaya oturunca bütün mekân kayar
        }

        DealerFigure(Transform model, Dictionary<string, Transform> bones)
        {
            this.model = model;
            boneMap = bones;
            face = FaceRig.Attach(model);
            head = bones.TryGetValue("Head", out var h) ? h : null;
            if (head) headRest = head.localRotation;
            Folk.Relax(bones, 24);
            left = MakeArm(bones, "Left");
            right = MakeArm(bones, "Right");
            if (left != null) left.rest = new Vector3(-.2f, .95f, .32f);
            if (right != null) right.rest = new Vector3(.2f, .95f, .32f);
        }

        static Arm MakeArm(Dictionary<string, Transform> bones, string side)
        {
            if (!bones.TryGetValue(side + "UpperArm", out var u) || !bones.TryGetValue(side + "LowerArm", out var l) ||
                !bones.TryGetValue(side + "Hand", out var hand)) return null;
            return new Arm { upper = u, lower = l, hand = hand, a = Vector3.Distance(u.position, l.position), b = Vector3.Distance(l.position, hand.position) };
        }

        public static DealerFigure Create(Transform room, Vector3 pos, float yaw, int style, float bodyScale = SeatedFigure.BodyScale, int look = 0)
        {
            var prefab = RoomArt.Person(style, look);
            if (!prefab) return null;
            var go = Object.Instantiate(prefab, room, false);
            go.name = "Krupiye";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * bodyScale;
            foreach (var anim in go.GetComponentsInChildren<Animator>()) anim.enabled = false;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            var made = new DealerFigure(go.transform, bones);
            if (look != 0) made.Dress(look);
            return made;
        }

        readonly Dictionary<string, Transform> boneMap;
        internal Transform Body => model;
        internal Transform Bone(string name) => boneMap.TryGetValue(name, out var t) ? t : null;
        internal void Dress(int look) => Cosmetics.Apply(model, boneMap, look);

        /// <summary>Ellerin duruşu; sağ el için verilir, sol el aynasıdır (gövdenin yerelinde).</summary>
        internal void Rest(Vector3 hand)
        {
            RestSides(new Vector3(-hand.x, hand.y, hand.z), hand);
        }

        internal void RestSides(Vector3 l, Vector3 r)
        {
            if (right != null) right.rest = r;
            if (left != null) left.rest = l;
        }

        public void Reach(Vector3 roomPoint, float seconds)
        {
            reach = model.parent.TransformPoint(roomPoint);
            reachUntil = Time.time + seconds;
        }

        public void LookAt(Vector3 roomPoint) => look = model.parent.TransformPoint(roomPoint);

        public void Tick(float dt)
        {
            if (!model) return;
            face?.Tick();
            float sway = Mathf.Sin(Time.time * .9f) * .015f;
            if (right != null)
            {
                var target = Time.time < reachUntil ? reach : model.TransformPoint(right.rest) + model.right * sway;
                Solve(right, target, model.right + Vector3.down * .5f);
            }
            if (left != null) Solve(left, model.TransformPoint(left.rest) - model.right * sway, -model.right + Vector3.down * .5f);
            if (head)
            {
                head.localRotation = headRest;
                var dir = look - head.position;
                if (dir.sqrMagnitude > .01f)
                {
                    var limited = Vector3.RotateTowards(model.forward, dir.normalized, 40f * Mathf.Deg2Rad, 0f);
                    headTurn = Quaternion.Slerp(headTurn, Quaternion.FromToRotation(model.forward, limited), 1f - Mathf.Exp(-4f * dt));
                    head.rotation = headTurn * head.rotation;
                }
            }
        }

        static void Solve(Arm arm, Vector3 target, Vector3 hint)
        {
            var root = arm.upper.position;
            var elbow = TwoBoneIK.Solve(root, target, hint, arm.a, arm.b, out var end);
            Align(arm.upper, arm.lower.position - root, elbow - root);
            Align(arm.lower, arm.hand.position - arm.lower.position, end - arm.lower.position);
        }

        static void Align(Transform bone, Vector3 from, Vector3 to)
        {
            if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) return;
            var want = Quaternion.FromToRotation(from, to) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, want, .35f);
        }

        public void Dispose()
        {
            if (model) Object.Destroy(model.gameObject);
        }
    }
}
