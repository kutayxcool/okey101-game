using Okey.Core.Career;
using UnityEngine;
using Okey.Core;

namespace Okey.Game
{
    // Ekrandaki maç: küçük bir saha benzetimi, doğrudan dokuya çizilir. Takımlar uydurmadır (MatchDay.Teams sırasıyla).
    // Kahvehanede yayını alınan maç oynar; takımlar, dakika ve goller çekirdekten gelir. Yayın yoksa ekranda duyuru durur.
    internal sealed class MatchScreen : MonoBehaviour
    {
        const int W = 256, H = 144, Wide = 430; // saha ekrandan geniştir, kamera topu izler
        static readonly (string name, Color32 shirt, Color32 trim)[] teams =
        {
            ("KIY", new(196, 34, 40, 255), new(248, 206, 60, 255)), ("LİM", new(30, 62, 150, 255), new(240, 240, 240, 255)),
            ("DAĞ", new(24, 24, 28, 255), new(236, 236, 236, 255)), ("OVA", new(28, 130, 70, 255), new(250, 250, 250, 255)),
            ("KAL", new(120, 28, 60, 255), new(120, 190, 230, 255)), ("NEH", new(60, 160, 210, 255), new(255, 255, 255, 255)),
            ("YAY", new(240, 150, 30, 255), new(30, 30, 30, 255)), ("TER", new(90, 90, 110, 255), new(230, 60, 50, 255))
        };
        readonly Color32[] px = new Color32[W * H], pitch = new Color32[Wide * H];
        readonly Vector2[] at = new Vector2[22], home = new Vector2[22];
        Texture2D tex;
        Material mat;
        Vector2 ball, speed;
        int left, right, goalsA, goalsB, carrier;
        float next, passAt, cheer, clock, pan;
        TextMesh score, minute, head, line;
        MatchScreen source;       // aynı yayını gösteren öbür ekran
        bool led;                 // yayını çekirdek yönetiyor
        bool card;                // yayın yok, duyuru var
        Transform screen;
        Light glow;
        System.Random r;

        internal static MatchScreen Make(Transform parent, Vector3 pos, float yaw, float width)
        {
            var g = HouseRoom.Group(parent, "Dev ekran", pos, yaw);
            float h = width * 9 / 16;
            PlaceKit.Soft(g, new(0, 0, -.03f), new(width + .07f, h + .07f, .06f), .015f, PlaceKit.Finish(0x101114, .6f));
            PlaceKit.Soft(g, new(0, 0, -.09f), new(width * .5f, h * .5f, .08f), .02f, PlaceKit.Finish(0x1a1b1f, .4f));
            foreach (int s in new[] { -1, 1 }) HouseRoom.Line(g, new(s * width * .3f, h / 2, -.06f), new(s * width * .3f, h / 2 + .42f, -.06f), .02f, 0x2a2b30);
            var m = g.gameObject.AddComponent<MatchScreen>();
            m.Setup(width, h);
            return m;
        }

        /// <summary>Televizyon yayını: ekranı olmayan maç, görüntüsü Picture'dadır; Step ile ilerler.</summary>
        internal static MatchScreen Film(Transform parent)
        {
            var g = new GameObject("Maç yayını");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0, -160, 0);
            var m = g.AddComponent<MatchScreen>();
            m.film = true;
            m.Setup(1.6f, .9f);
            g.SetActive(false);
            return m;
        }
        bool film;
        internal Texture Picture => tex;
        internal void Step(float dt)
        {
            wait += dt;
            if (wait < .05f) return;
            Play(wait);
            Draw();
            wait = 0;
        }
        float wait;

        void Setup(float w, float h)
        {
            r = new System.Random(System.Environment.TickCount);
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Maç", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            mat = new Material(Bootstrap.Current.unlit);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            screen = Shapes.Part(transform, PrimitiveType.Quad, new(0, 0, .003f), new(w, h, 1), 0xffffff, true);
            screen.localRotation = Quaternion.Euler(0, 180, 0);
            screen.GetComponent<Renderer>().sharedMaterial = mat;
            score = StreetKit.Sign(transform, "", new(w * .27f, h * .42f, .008f), h * .062f, Color.white, 180);
            minute = StreetKit.Sign(transform, "", new(-w * .42f, h * .42f, .008f), h * .055f, new Color(1, .92f, .5f), 180);
            head = StreetKit.Sign(transform, "", new(0, h * .10f, .008f), h * .15f, new Color(1, .86f, .48f), 180);
            line = StreetKit.Sign(transform, "", new(0, -h * .12f, .008f), h * .075f, new Color(.92f, .94f, 1), 180);
            glow = HouseRoom.Lamp(transform, new(0, -.1f, .9f), .9f, new Color(.62f, 1, .66f), 4.6f);
            // Çim şeritleri ve çizgiler: kamera tribünden bakar, saha perspektifte daralır.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < Wide; x++)
                {
                    var c = new Color(.10f, .13f, .20f) * (.7f + .5f * Mathf.PerlinNoise(x * .35f, y * .5f)); // tribün
                    if (y > 120 && Mathf.PerlinNoise(x * 1.7f, y * 1.9f) > .62f) c = Color.HSVToRGB(Mathf.PerlinNoise(x * .9f, y * .7f), .5f, .6f);
                    if (y is > 113 and <= 120) c = (x / 32) % 2 == 0 ? new Color(.86f, .88f, .92f) : new Color(.15f, .34f, .62f);
                    if (y <= 113)
                    {
                        float v = y / 113f, half = Mathf.Lerp(1.02f, .82f, v), u = ((x + .5f) / Wide - .5f) / half + .5f;
                        c = (Mathf.FloorToInt(u * 14) & 1) == 0 ? new Color(.17f, .46f, .20f) : new Color(.20f, .52f, .23f);
                        float dx = Mathf.Min(Mathf.Abs(u - .03f), Mathf.Abs(u - .97f)), dy = Mathf.Min(Mathf.Abs(v - .04f), Mathf.Abs(v - .96f));
                        bool field = u is > .03f and < .97f && v is > .04f and < .96f;
                        float ring = Mathf.Abs(Mathf.Sqrt(Mathf.Pow((u - .5f) * 1.7f, 2) + Mathf.Pow(v - .5f, 2)) - .17f);
                        float box = Mathf.Min(u, 1 - u);
                        bool line = field && (Mathf.Abs(u - .5f) < .0025f || ring < .008f) || dx < .0025f && v is > .04f and < .96f || dy < .008f && u is > .03f and < .97f
                            || field && v is > .22f and < .78f && Mathf.Abs(box - .16f) < .0025f || field && box < .16f && (Mathf.Abs(v - .22f) < .008f || Mathf.Abs(v - .78f) < .008f);
                        if (line) c = new Color(.92f, .95f, .92f);
                    }
                    pitch[y * Wide + x] = c;
                }
            Kick();
        }

        void Kick()
        {
            left = r.Next(teams.Length);
            right = (left + 1 + r.Next(teams.Length - 1)) % teams.Length;
            goalsA = goalsB = 0;
            clock = r.Next(5, 60);
            for (int i = 0; i < 22; i++)
            {
                int k = i % 11;
                float x = k == 0 ? .05f : .16f + (k - 1) / 4 * .16f + .03f * ((k * 7) % 3), y = k == 0 ? .5f : .16f + (k - 1) % 4 * .225f;
                home[i] = at[i] = new(i < 11 ? x : 1 - x, y);
            }
            carrier = 5;
            ball = new(.5f, .5f);
        }

        /// <summary>İkinci ekran kendi maçını oynatmaz, ötekinin görüntüsünü gösterir.</summary>
        internal void Share(MatchScreen other)
        {
            source = other;
            mat.SetTexture("_BaseMap", other.tex);
        }

        /// <summary>Yayındaki maçı gösterir; null ise duyuru kartı durur.</summary>
        internal void Show(MatchDay? on, int home, int away, float at, string title, string note)
        {
            if (on is not { } m)
            {
                if (!led || !card) { led = card = true; Poster(); }
                (score.text, minute.text, head.text, line.text) = ("", "", Lang.T(title), Lang.T(note));
                return;
            }
            if (!led || card || left != m.Home || right != m.Away)
            {
                led = true;
                card = false;
                Kick();
                (left, right) = (m.Home, m.Away);
                head.text = line.text = "";
            }
            (goalsA, goalsB) = (home, away);
            clock = at < 47 ? at : at < 62 ? 45 : at - 15; // 15 dakika devre arası
        }

        /// <summary>Çekirdekte gol oldu: top ağlara gider, ekran sevinir.</summary>
        internal void Score(bool home)
        {
            ball = new(home ? .985f : .015f, .5f);
            cheer = 5;
        }

        // Duyuru kartının zemini: lacivertten kızıla, çapraz ışık şeritleri.
        void Poster()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H, band = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(u * 3 + v * 1.4f, 1) - .5f) * 7);
                    px[y * W + x] = Color.Lerp(new Color(.05f, .08f, .20f), new Color(.34f, .08f, .10f), u * .6f + v * .3f) + new Color(.10f, .10f, .13f) * band;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
        }

        void Update()
        {
            if (source)
            {
                (score.text, minute.text, head.text, line.text) = (source.score.text, source.minute.text, source.head.text, source.line.text);
                return;
            }
            if (Time.time < next || HouseHud.Frozen || card) return;
            float dt = Mathf.Min(.2f, Time.time - next + .07f);
            next = Time.time + .07f;
            var eye = HouseMode.Eye;
            if (!eye || (eye.transform.position - transform.position).sqrMagnitude > (led ? 900 : 380)) return;
            Play(dt);
            Draw();
        }

        void Play(float dt)
        {
            if (!led) clock += dt * .12f;
            if (clock > 94 && !led) Kick();
            if (cheer > 0)
            {
                cheer -= dt;
                if (cheer <= 0) { ball = new(.5f, .5f); carrier = r.Next(22); }
                return;
            }
            bool a = carrier < 11;
            float push = ball.x - .5f;
            for (int i = 0; i < 22; i++)
            {
                bool mine = i < 11 == a;
                var to = home[i] + new Vector2(push * .55f + (mine ? .07f : -.02f) * (i < 11 ? 1 : -1), (ball.y - .5f) * .3f);
                if (i % 11 == 0) to = new(home[i].x, Mathf.Lerp(.5f, ball.y, .3f));
                else if (i == carrier) to = new(a ? .97f : .03f, .5f + (at[i].y - .5f) * .6f);
                else if (!mine && (at[i] - ball).sqrMagnitude < .02f) to = ball;
                at[i] = Vector2.MoveTowards(at[i], to + new Vector2(Mathf.Sin(Time.time * 1.3f + i), Mathf.Cos(Time.time * 1.1f + i * 2)) * .012f, dt * (i == carrier ? .085f : .10f));
            }
            speed = at[carrier] + new Vector2(a ? .012f : -.012f, -.02f) - ball;
            ball += Vector2.ClampMagnitude(speed, dt * .55f);
            if (Time.time < passAt) return;
            passAt = Time.time + .5f + (float)r.NextDouble() * 1.3f;
            float near = a ? 1 - at[carrier].x : at[carrier].x;
            if (near < .22f)
            {
                if (!led && r.Next(6) == 0)
                {
                    if (a) goalsA++; else goalsB++;
                    ball = new(a ? .985f : .015f, .5f);
                    cheer = 4;
                }
                else carrier = a ? 11 : 0;
                return;
            }
            // Pas: çoğu kez takım arkadaşına, bazen araya giren rakibe.
            carrier = (r.Next(4) == 0 ? a ? 11 : 0 : a ? 0 : 11) + 1 + r.Next(10);
        }

        void Draw()
        {
            pan = Mathf.Lerp(pan, Mathf.Clamp(ball.x * Wide - W / 2f, 0, Wide - W), .12f);
            int shift = (int)pan;
            for (int y = 0; y < H; y++) System.Array.Copy(pitch, y * Wide + shift, px, y * W, W);
            void Dot(int x, int y, Color32 c) { if ((uint)x < W && (uint)y < H) px[y * W + x] = c; }
            Vector2 Spot(Vector2 p) => new(((p.x - .5f) * Mathf.Lerp(1.02f, .82f, p.y) + .5f) * Wide - shift, p.y * 113);
            var skin = new Color32(226, 178, 140, 255);
            for (int row = 0; row < 24; row++)
                for (int i = 0; i < 22; i++)
                {
                    if ((int)((1 - at[i].y) * 23.9f) != row) continue; // uzaktaki önce çizilir
                    var p = Spot(at[i]);
                    int x = (int)p.x, y = (int)p.y;
                    var (_, shirt, trim) = teams[i < 11 ? left : right];
                    if (i % 11 == 0) (shirt, trim) = (new Color32(250, 170, 40, 255), new Color32(20, 20, 20, 255));
                    int step = (int)(Time.time * 7 + i) % 2;
                    void Rect(int x0, int x1, int y0, int y1, Color32 c) { for (int b = y0; b <= y1; b++) for (int a = x0; a <= x1; a++) Dot(x + a, y + b, c); }
                    Rect(-3, 5, -1, 0, new Color32(24, 60, 30, 255));
                    Rect(-2 + step, -1 + step, 0, 2, skin); Rect(1 - step, 2 - step, 0, 2, skin);
                    Rect(-2, 2, 3, 4, trim);
                    Rect(-2, 2, 5, 9, shirt);
                    Rect(-3, -3, 6, 8, shirt); Rect(3, 3, 6, 8, shirt);
                    Rect(-1, 1, 10, 11, skin); Rect(-1, 1, 12, 12, new Color32(50, 34, 24, 255));
                }
            var b = Spot(ball);
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 6)) * Mathf.Min(6, speed.magnitude * 60);
            for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) Dot((int)b.x + j, (int)(b.y + hop) + k, new Color32(255, 255, 255, 255));
            // Yayın bandı.
            if (!film) for (int y = 126; y < 140; y++) for (int x = 8; x < 118; x++) px[y * W + x] = new Color32(16, 20, 40, 255);
            if (cheer > 0 && (int)(cheer * 6) % 2 == 0) for (int y = 0; y < H; y++) for (int x = 0; x < 5; x++) { Dot(x, y, new Color32(255, 220, 80, 255)); Dot(W - 1 - x, y, new Color32(255, 220, 80, 255)); }
            tex.SetPixels32(px);
            tex.Apply(false);
            score.text = cheer > 0 ? "GOOOL!" : $"{teams[left].name} {goalsA}-{goalsB} {teams[right].name}";
            minute.text = $"{Mathf.Min(90, (int)clock)}'";
        }

        internal void Power(bool on)
        {
            enabled = on;
            screen.gameObject.SetActive(on);
            score.gameObject.SetActive(on);
            minute.gameObject.SetActive(on);
            head.gameObject.SetActive(on);
            line.gameObject.SetActive(on);
            glow.enabled = on;
        }

        void OnDestroy() { Destroy(tex); Destroy(mat); }
    }
}
