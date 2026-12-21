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
        public static float[] Yaws(int game) => game switch
        {
            RoomRules.Blackjack => new float[] { -90, -30, 30, 90 },
            RoomRules.Roulette => new float[] { -125, -75, -25, 25, 75, 125 },
            _ => new float[] { 0, -60, -120, -180, -240, -300 }
        };

        public static bool HasDealer(int game) => game is RoomRules.Blackjack or RoomRules.Roulette;

        // Poker masası stadyum biçimlidir: uzun ekseni Z boyunca, iki ucu yarım daire.
        public const float PokerHalfLength = 1.62f, PokerHalfWidth = 1.0f;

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

        // Masa biçimi: 0 yuvarlak (rulet), 1 stadyum (poker), 2 yarım ay (yirmibir; düz kenarda krupiye).
        public static int Shape(int game) => game == RoomRules.Poker ? 1 : game == RoomRules.Blackjack ? 2 : 0;
        public const float HalfMoonChord = .8f;

        public static float Edge(int shape, Vector2 d)
        {
            if (shape == 1) return StadiumEdge(d);
            float r = Room.CasinoRadius;
            if (shape == 2 && d.y > 1e-4f) r = Mathf.Min(r, HalfMoonChord / d.y);
            return r;
        }

        // Koltuğun yuvarlak masaya göre ne kadar dışarı (artı) ya da içeri (eksi) kayacağı.
        public static float[] Offsets(int game)
        {
            var yaws = Yaws(game);
            var o = new float[yaws.Length];
            if (game != RoomRules.Poker) return o;
            for (int i = 0; i < yaws.Length; i++)
            {
                float r = yaws[i] * Mathf.Deg2Rad;
                o[i] = StadiumEdge(new Vector2(-Mathf.Sin(r), -Mathf.Cos(r))) - Room.CasinoRadius;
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
        static Font font;

        readonly Bootstrap app;
        readonly Transform root;
        readonly Transform[] seats;
        readonly int n, me, game;
        readonly AudioSource audio, rolling;
        readonly Dictionary<string, (int id, CardMotion m)> cards = new();
        readonly Dictionary<string, (int amount, Transform t)> stacks = new();
        readonly HashSet<string> touchedCards = new(), touchedStacks = new();
        readonly TextMesh[] labels;
        readonly TextMesh centerText;
        readonly Transform[] mats;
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
                mats = new Transform[n];
                for (int s = 0; s < n; s++) mats[s] = BuildMat(s);
                rolling = root.gameObject.AddComponent<AudioSource>();
                rolling.clip = RollingClip();
                rolling.loop = true;
                rolling.spatialBlend = .4f;
                rolling.volume = 0;
            }
            else BuildPoker();

            if (TableLayout.HasDealer(game))
                dealer = DealerFigure.Create(room, new Vector3(0, 0, game == RoomRules.Roulette ? 1.72f : TableLayout.HalfMoonChord + .3f), 180f,
                    game == RoomRules.Roulette ? 6 : 4);
            Refresh(v);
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
            FlatText(root, "TEXAS HOLD'EM", new Vector3(0, Felt + .003f, .42f), 0, .05f, new Color(.95f, .84f, .45f, .75f)).transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
            FlatText(root, "♠ ♥ ♦ ♣", new Vector3(0, Felt + .003f, -.42f), 0, .045f, new Color(.95f, .84f, .45f, .55f)).transform.localRotation = Face * Quaternion.Euler(90, 0, 0);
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
            var wheel = Root(root, "RuletÇarkı", new Vector3(0, Felt, 0));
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
        // Halı yerel düzlemi: x ∈ [-.28,.28], z ∈ [-.104,.104]; +z masanın ortasına doğru.
        const float CW = .04f, CH = .048f, GX0 = -.24f, ZTop = .104f, StripH = .032f;

        Transform BuildMat(int s)
        {
            var mat = Root(root, "BahisHalısı", SeatPoint(s, new Vector3(0, Felt + .0012f, -.72f)));
            mat.localRotation = seats[s].localRotation;
            Box(mat, new Vector3(0, 0, 0), new Vector3(.58f, .0012f, .22f), 0x0f4f39);
            var line = new Color(.93f, .9f, .82f);
            for (int c = 0; c < 12; c++)
                for (int r = 0; r < 3; r++)
                {
                    int num = 3 * c + r + 1;
                    var center = Cell(c, r);
                    Box(mat, center + Vector3.up * .0008f, new Vector3(CW * .9f, .0004f, CH * .88f), Roulette.IsRed(num) ? 0x9e1e1e : 0x161616);
                    FlatText(mat, num.ToString(), center + Vector3.up * .0013f, 0, .022f, line);
                }
            Box(mat, new Vector3(GX0 - CW * .5f, .0008f, ZTop - CH * 1.5f), new Vector3(CW * .9f, .0004f, CH * 2.9f), 0x1d7a3a);
            FlatText(mat, "0", new Vector3(GX0 - CW * .5f, .0013f, ZTop - CH * 1.5f), 0, .026f, line);
            for (int r = 0; r < 3; r++)
                FlatText(mat, "2:1", new Vector3(-GX0 + CW * .5f, .0013f, ZTop - CH * (2 - r + .5f)), 0, .014f, line);
            string[] dozens = { "1. 12", "2. 12", "3. 12" };
            for (int d = 0; d < 3; d++)
                FlatText(mat, dozens[d], new Vector3(GX0 + CW * (4 * d + 2), .0013f, ZTop - CH * 3 - StripH * .5f), 0, .016f, line);
            string[] outer = { "1-18", "ÇİFT", "", "", "TEK", "19-36" };
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(GX0 + CW * (2 * i + 1), .0013f, ZTop - CH * 3 - StripH * 1.5f);
                if (i == 2) Box(mat, p, new Vector3(.022f, .0005f, .016f), 0x9e1e1e);
                else if (i == 3) Box(mat, p, new Vector3(.022f, .0005f, .016f), 0x161616);
                else FlatText(mat, outer[i], p, 0, .014f, line);
            }
            // Çizgiler
            for (int c = 0; c <= 12; c++) Box(mat, new Vector3(GX0 + c * CW, .0011f, ZTop - CH * 1.5f), new Vector3(.0012f, .0003f, CH * 3), 0xe8e2d0);
            for (int r = 0; r <= 3; r++) Box(mat, new Vector3(0, .0011f, ZTop - r * CH), new Vector3(CW * 14, .0003f, .0012f), 0xe8e2d0);
            Box(mat, new Vector3(0, .0011f, ZTop - CH * 3 - StripH), new Vector3(CW * 12, .0003f, .0012f), 0xe8e2d0);
            Box(mat, new Vector3(0, .0011f, ZTop - CH * 3 - StripH * 2), new Vector3(CW * 12, .0003f, .0012f), 0xe8e2d0);
            if (s == me) Target(mat, new Vector3(0, .006f, 0), new Vector3(.58f, .012f, .22f), Spot.RouletteMat, s);
            return mat;
        }

        static Vector3 Cell(int c, int r) => new(GX0 + CW * (c + .5f), 0, ZTop - CH * (2 - r + .5f));

        // Halıdaki bir noktaya denk gelen bahis. Kenara yakın tıklamalar ikili, köşe, sıra ve altılı bahis olur.
        public bool BetAt(Vector3 roomPoint, out RouletteBetKind kind, out int a)
        {
            kind = RouletteBetKind.Straight; a = -1;
            if (mats == null || (uint)me >= mats.Length || !mats[me]) return false;
            var p = mats[me].InverseTransformPoint(root.parent.TransformPoint(roomPoint));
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

        Transform BuildStack(Transform parent, Vector3 pos, Quaternion rot, int amount, bool compact)
        {
            var t = Root(parent, "Fişler", pos);
            t.localRotation = rot;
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
            touchedCards.Clear();
            touchedStacks.Clear();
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
                        var local = new Vector3(hx + k * .024f, Felt + .002f + k * .0004f, -.6f + k * .03f);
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
            centerText.text = dc > 0 ? $"Krupiye {(info.dealer.Contains(-1) ? info.dealerTotal + " + ?" : info.dealerTotal.ToString())}" : "";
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
                    var local = mine ? new Vector3((k - .5f) * .1f, Felt + .04f, -.86f) : new Vector3((k - .5f) * .055f, Felt + .002f + k * .0005f, -.78f);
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
            for (int s = 0; s < n; s++)
            {
                if (!info.Has(s, CasinoInfo.Seated)) continue;
                Stack($"bank{s}", SeatPoint(s, new Vector3(.36f, Felt + .001f, -.92f)), seats[s].localRotation, info.bank[s], true);
            }
            foreach (var b in info.chips ?? new CasinoBetInfo[0])
            {
                if (mats == null || (uint)b.seat >= mats.Length || !mats[b.seat]) continue;
                var local = BetLocal((RouletteBetKind)b.kind, b.a) + Vector3.up * .002f;
                Stack($"r{b.seat}_{b.kind}_{b.a}", local, Quaternion.identity, b.amount, true, mats[b.seat]);
            }
            if (info.stage == (int)RouletteStage.Spinning && spinResult != info.result)
            {
                spinResult = info.result;
                spinStartLocal = Time.time - info.stageTime;
                spinRotor0 = rotorAngle - SpinRotor(Time.time - spinStartLocal);
                landed = -1;
            }
            if (info.stage == (int)RouletteStage.Betting) { spinResult = -1; landed = -1; }
            string hist = info.history != null && info.history.Length > 0 ? string.Join("  ", info.history.Take(8)) : "";
            centerText.transform.localPosition = Face * new Vector3(0, Felt + .002f, -.55f);
            centerText.characterSize = .3f;
            centerText.text = info.stage == (int)RouletteStage.Result && info.result >= 0
                ? $"{info.result}  {Roulette.ColorName(info.result)}" : hist;
            if (dealer != null) dealer.LookAt(new Vector3(0, .9f, 0));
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
                    if (dealer != null) dealer.Reach(new Vector3(-.2f, Felt + .12f, .3f), 1.2f);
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
        Quaternion headTurn = Quaternion.identity;

        sealed class Arm
        {
            public Transform upper, lower, hand;
            public float a, b;
            public Vector3 rest;
        }

        DealerFigure(Transform model, Dictionary<string, Transform> bones)
        {
            this.model = model;
            head = bones.TryGetValue("Head", out var h) ? h : null;
            if (head) headRest = head.localRotation;
            left = MakeArm(bones, "Left");
            right = MakeArm(bones, "Right");
            if (left != null) left.rest = model.TransformPoint(new Vector3(-.2f, .95f, .32f));
            if (right != null) right.rest = model.TransformPoint(new Vector3(.2f, .95f, .32f));
        }

        static Arm MakeArm(Dictionary<string, Transform> bones, string side)
        {
            if (!bones.TryGetValue(side + "UpperArm", out var u) || !bones.TryGetValue(side + "LowerArm", out var l) ||
                !bones.TryGetValue(side + "Hand", out var hand)) return null;
            return new Arm { upper = u, lower = l, hand = hand, a = Vector3.Distance(u.position, l.position), b = Vector3.Distance(l.position, hand.position) };
        }

        public static DealerFigure Create(Transform room, Vector3 pos, float yaw, int style)
        {
            var entries = RoomArt.Current ? RoomArt.Current.characters : null;
            if (entries == null || entries.Length == 0) return null;
            var prefab = entries[style % entries.Length];
            if (!prefab) return null;
            var go = Object.Instantiate(prefab, room, false);
            go.name = "Krupiye";
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * SeatedFigure.BodyScale;
            foreach (var anim in go.GetComponentsInChildren<Animator>()) anim.enabled = false;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            return new DealerFigure(go.transform, bones);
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
            float sway = Mathf.Sin(Time.time * .9f) * .015f;
            if (right != null)
            {
                var target = Time.time < reachUntil ? reach : right.rest + model.right * sway;
                Solve(right, target, model.right + Vector3.down * .5f);
            }
            if (left != null) Solve(left, left.rest - model.right * sway, -model.right + Vector3.down * .5f);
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
