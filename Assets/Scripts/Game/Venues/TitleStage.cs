using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Şehir şampiyonasının sahnesi: ayda bir cumartesi Çınaraltı Meydanı'nın batı yanına kurulur, ertesi sabah kalkar.
    // Yerelde +Z seyirciye bakar. Kurallar CareerState.Title'dadır; burası yalnız gösterir ve masaya oturtur.
    internal sealed class TitleStage : MonoBehaviour
    {
        static readonly Vector3 At = new(-19.7f, 0, 26.2f);
        const float Turn = 90, Half = 3.6f, Deep = 2.1f, High = .54f, CrowdFrom = 17.5f * 60;
        static readonly Vector3 Table = new(-.35f, High, .30f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static CareerState S => CareerMode.State;

        CareerRunner runner;
        Transform set, props, board;
        TextMesh game;
        ParticleSystem confetti;
        AudioSource claps;
        Folk host, rival, champion;
        readonly List<Folk> crowd = new();
        readonly List<(Folk folk, float from, float to)> clapping = new();
        string shown = "";
        float checkAt;

        internal static void Begin(CareerRunner runner)
        {
            var t = Root(Meydan.Root, "Şampiyona sahnesi", At);
            t.localRotation = Quaternion.Euler(0, Turn, 0);
            var stage = t.gameObject.AddComponent<TitleStage>();
            stage.runner = runner;
            runner.TitleTurned += stage.Changed;
        }

        void OnDestroy() { if (runner) runner.TitleTurned -= Changed; }

        // ---------- Rakiplerin görünüşü ----------

        /// <summary>Şampiyonadaki kişinin görünüşü adından gelir: her karşılaşmada aynı kişidir.</summary>
        internal static (int style, int outfit, int hair) LookOf(string name)
        {
            foreach (var r in CareerRegulars.All) if (r.Name == name) return (r.Style, r.Outfit, r.Hair);
            if (Challengers.Named(name) is { } c) return (c.Style, c.Outfit, c.Hair);
            if (name == CareerState.RivalName) return (Parlak.Style, Parlak.Outfit, 0);
            int h = 17;
            foreach (char k in name) h = (h * 31 + k) & 0xffff;
            foreach (string w in new[] { "Müjgan", "Nevin", "Gülsüm", "Mebrure" }) if (name.EndsWith(w)) return (2, h % 6, 1 + h % 5);
            return (h % 8, h / 8 % 6, 0);
        }

        static int Look(int outfit, int hair) => Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair);

        // ---------- Her kare ----------

        void Changed()
        {
            shown = "";
            checkAt = 0;
            if (set && S.City.begun) Applaud(5);
        }

        void Update()
        {
            if (Time.unscaledTime >= checkAt)
            {
                checkAt = Time.unscaledTime + .4f;
                Refresh();
            }
            if (!set || !set.gameObject.activeSelf || HouseHud.Frozen && !CareerMode.AtTable) return;
            float dt = Time.deltaTime;
            var eye = CareerMode.AtTable ? (Vector3?)null : HouseMode.Eye.transform.position;
            // Uzaktan izlenen kalabalığın duruşu seyrek hesaplanır.
            float away = eye is { } e ? (e - transform.position).magnitude : 0;
            if (away > 45) return;
            int every = away > 20 ? 3 : 1;
            var table = set.TransformPoint(Table + Vector3.up * .9f);
            for (int i = 0; i < crowd.Count; i++)
            {
                if ((Time.frameCount + i) % every != 0) continue;
                var f = crowd[i];
                bool clap = false;
                foreach (var c in clapping) clap |= c.folk == f && Time.time > c.from && Time.time < c.to;
                f.Hands = clap ? FolkHands.Clap : f.Sitting ? FolkHands.Table : i % 2 == 0 ? FolkHands.Fold : FolkHands.Swing;
                f.Mood = clap ? 1 : .25f;
                f.Look = eye is { } p && (p - f.Frame.position).sqrMagnitude < 3 ? p : table;
                f.Tick(dt * every, 0);
            }
            if (host != null)
            {
                host.Look = eye ?? table;
                host.Talking = Time.time < speakUntil;
                host.Tick(dt, 0);
            }
            if (rival != null && rival.Frame.gameObject.activeSelf)
            {
                rival.Look = eye is { } q && (q - rival.Frame.position).sqrMagnitude < 12 ? q : table;
                rival.Tick(dt, 0);
            }
            if (champion != null) { champion.Mood = 1; champion.Hands = FolkHands.Up; champion.Tick(dt, 0); }
        }
        float speakUntil;

        void Applaud(float seconds)
        {
            clapping.Clear();
            foreach (var f in crowd) clapping.Add((f, Time.time + Random.Range(0, .5f), Time.time + seconds + Random.Range(-.9f, .6f)));
            if (KiraathanePeople.Quiet && !CareerMode.AtTable) return;
            if (!claps) { claps = KiraathanePeople.Source(Root(set, "Alkış", P(0, 1.4f, 5)).gameObject, 45); claps.minDistance = 6; }
            claps.PlayOneShot(PalaceShow.Clapping, .5f * KiraathanePeople.Volume);
        }

        // Kayıtla sahneyi eşitler: kurulu mu, rakip masada mı, tabloda kim yazıyor.
        void Refresh()
        {
            var t = S.City;
            bool on = S.TitleToday;
            if (set) set.gameObject.SetActive(on);
            if (!on) { shown = ""; return; }
            if (!set) Raise();
            bool crowded = S.Data.minute >= CrowdFrom;
            string now = $"{t.day}|{t.game}|{t.joined}|{t.begun}|{t.over}|{t.round}|{t.mine}|{crowded}";
            if (now == shown) return;
            shown = now;
            foreach (var f in crowd) f.Frame.gameObject.SetActive(crowded);
            game.text = Lang.T(RoomRules.GameNames[t.game].ToUpper(ScreenKit.Turkish));
            Names();
            Setting();
            bool mine = t.over && t.joined && t.place == 1;
            if (mine && !confetti) { Shower(); confetti.Play(); Applaud(7); }
            else if (!mine && confetti) { Destroy(confetti.gameObject); confetti = null; }
            champion?.Free();
            champion = null;
            if (t.over && !mine)
            {
                // Kupayı alan sahnenin önünde el sallar.
                champion = Person(LookOf(S.TitleChampion), P(1.75f, High, .95f), 0, 77);
            }
            StreetBuilder.SetLayer(set, StreetBuilder.Outside);
        }

        // Masadaki oyun takımı ve karşıda bekleyen rakip.
        void Setting()
        {
            if (props) Destroy(props.gameObject);
            props = Group(set, "Oyun", Table);
            Kiraathane.Props(props, RoomRules.GameNames[S.City.game], .92f, 4, .772f, new System.Random(S.City.round + 3));
            rival?.Free();
            rival = S.TitleReady ? Person(LookOf(S.TitleRival), Table + P(0, 0, .86f), 180, 31) : null;
            if (rival == null) return;
            rival.Sitting = true;
            rival.Hands = FolkHands.Table;
        }

        Folk Person((int style, int outfit, int hair) who, Vector3 at, float yaw, int seed)
        {
            var f = Folk.Create(set, who.style, Look(who.outfit, who.hair), seed);
            if (f == null) return null;
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            f.Hands = FolkHands.Swing;
            return f;
        }

        // ---------- Kuruluş ----------

        void Raise()
        {
            StreetKit.Materials();
            set = Root(transform, "Kurulum");
            var g = Root(set, "Sabit");
            Deck(g);
            Truss(g);
            Backdrop(g);
            Cup(g);
            Easel(g);
            Seats(g);
            Strings(g);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            Weld(g, 13);
            game = StreetKit.Sign(set, "", P(0, 1.70f, -Deep + .30f), .34f, new Color(1, .90f, .62f), 180);
            Lights();
            People();
            Seat();
        }

        static readonly int Navy = 0x14214a, Wine = 0x7a1622;

        void Deck(Transform g)
        {
            StreetKit.Piece(g, P(-Half, High - .06f, -Deep), P(Half, High, Deep), Planks, 1.6f, true, "Sahne");
            StreetKit.Blocker(g, P(0, (High - .06f) / 2, 0), P(Half * 2, High - .06f, Deep * 2));
            Soft(g, P(Table.x, High + .006f, Table.z), P(3.3f, .014f, 2.9f), .006f, Velvet, "Halı");
            foreach (float z in new[] { -1.32f, 1.32f }) Block(g, P(Table.x, High + .0145f, Table.z + z), P(3.1f, .002f, .05f), Gold, 0xd2a142);
            foreach (float x in new[] { -1.50f, 1.50f }) Block(g, P(Table.x + x, High + .0145f, Table.z), P(.05f, .002f, 2.69f), Gold, 0xd2a142);
            // Pilili etek ve sırma şerit.
            var cloth = Finish(Wine, .18f);
            void Skirt(Vector3 a, Vector3 b)
            {
                int n = Mathf.RoundToInt(Vector3.Distance(a, b) / .13f);
                for (int i = 0; i <= n; i++)
                {
                    var c = Vector3.Lerp(a, b, i / (float)n);
                    Put(g, "Pili", Tube(new[] { c + P(0, .01f, 0), c + P(0, High - .05f, 0) }, i % 2 == 0 ? .052f : .040f, 6), cloth);
                }
            }
            Skirt(P(-Half, 0, Deep), P(Half, 0, Deep));
            foreach (int s in new[] { -1, 1 }) Skirt(P(s * Half, 0, -Deep), P(s * Half, 0, Deep));
            Block(g, P(0, High - .045f, Deep + .055f), P(Half * 2 + .14f, .05f, .02f), Gold, 0xd2a142);
            foreach (int s in new[] { -1, 1 }) Block(g, P(s * (Half + .055f), High - .045f, 0), P(.02f, .05f, Deep * 2 + .1f), Gold, 0xd2a142);
            // Öndeki basamaklar.
            Stairs(g, 2.05f, 3.25f, Deep + .96f, 0, Deep + .05f, High, 3, Finish(0x6a4226, .4f), Finish(Wine, .2f));
            // Ön kenarda çiçekler, köşelerde hoparlörler.
            for (int i = 0; i < 4; i++)
            {
                float x = -2.7f + i * .95f;
                Put(g, "Saksı", Turned(new Vector2(0, 20), new Vector2(110, 210), new Vector2(125, 215), new Vector2(125, 190), new Vector2(85, 0)), Finish(0xa8563a, .2f), P(x, High, Deep - .18f));
                for (int k = 0; k < 14; k++)
                {
                    float a = k * 2.4f, q = .035f + k * .007f;
                    Ball(g, P(x + Mathf.Cos(a) * q, High + .23f + .035f * (k % 3), Deep - .18f + Mathf.Sin(a) * q), Vector3.one * (k % 2 == 0 ? .10f : .07f), k % 2 == 0 ? 0x3f7a38 : new[] { 0xe8425a, 0xf0c040, 0xf4f0e4, 0xd070b8 }[i]);
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                var box = Group(g, "Hoparlör", P(s * (Half + .46f), 0, Deep - .1f), -s * 14);
                Soft(box, P(0, .55f, 0), P(.62f, 1.10f, .52f), .02f, Finish(0x17181b, .35f));
                Soft(box, P(0, 1.36f, 0), P(.62f, .50f, .50f), .02f, Finish(0x17181b, .35f));
                foreach (var (y, d) in new[] { (.36f, .46f), (.84f, .34f), (1.36f, .30f) })
                {
                    Disc(box, P(0, y, .262f), d, .012f, 0x2c2e33).localEulerAngles = P(90, 0, 0);
                    Disc(box, P(0, y, .270f), d * .84f, .010f, 0x0d0e10).localEulerAngles = P(90, 0, 0);
                    Ball(box, P(0, y, .272f), P(d * .36f, d * .36f, .05f), 0x3a3d44);
                }
                StreetKit.Blocker(box, P(0, .8f, 0), P(.62f, 1.6f, .52f));
            }
        }

        // Dört köşeli kafes direk.
        static void Lattice(Transform g, Vector3 a, Vector3 b, Material m)
        {
            var along = (b - a).normalized;
            var u = Vector3.Cross(along, Mathf.Abs(along.y) > .5f ? Vector3.right : Vector3.up).normalized * .11f;
            var v = Vector3.Cross(along, u.normalized) * .11f;
            var corners = new[] { u + v, u - v, -u - v, -u + v };
            foreach (var c in corners) Put(g, "Boru", Tube(new[] { a + c, b + c }, .019f, 6), m);
            int n = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(a, b) / .32f));
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)n), q = Vector3.Lerp(a, b, (i + 1f) / n);
                for (int k = 0; k < 4; k++) Put(g, "Çapraz", Tube(new[] { p + corners[(k + i) % 4], q + corners[(k + i + 1) % 4] }, .009f, 4), m);
            }
        }

        const float Top = 4.35f;

        static void Truss(Transform g)
        {
            var steel = Finish(0xb4bac2, .62f, .45f);
            float back = -Deep - .16f;
            foreach (int s in new[] { -1, 1 })
            {
                Lattice(g, P(s * (Half - .05f), 0, back), P(s * (Half - .05f), Top, back), steel);
                Soft(g, P(s * (Half - .05f), .02f, back), P(.62f, .04f, .62f), .01f, Finish(0x4a4e55, .4f, .3f));
                Lattice(g, P(s * (Half - .05f), Top - .12f, back + .12f), P(s * (Half - .05f), Top - .12f, Deep - .4f), steel);
                StreetKit.Blocker(g, P(s * (Half - .05f), 1.2f, back), P(.3f, 2.4f, .3f));
            }
            Lattice(g, P(-Half, Top - .12f, back), P(Half, Top - .12f, back), steel);
            Lattice(g, P(-Half, Top - .12f, Deep - .4f), P(Half, Top - .12f, Deep - .4f), steel);
            // Ön kirişte dört projektör.
            for (int i = 0; i < 4; i++)
            {
                var can = Group(g, "Projektör", P(-2.4f + i * 1.6f, Top - .42f, Deep - .4f), 180);
                can.localRotation = Quaternion.Euler(52, 180, 0);
                Put(can, "Gövde", Turned(new Vector2(0, 150), new Vector2(70, 150), new Vector2(96, 90), new Vector2(110, -110), new Vector2(98, -110), new Vector2(0, -60)), Finish(0x1a1b1f, .4f)).localRotation = Quaternion.Euler(-90, 0, 0);
                Ball(can, P(0, 0, .07f), P(.17f, .17f, .05f), new[] { 0xfff0c8, 0xffd890, 0xffd890, 0xfff0c8 }[i], true);
            }
        }

        static void Backdrop(Transform g)
        {
            float z = -Deep + .14f;
            Soft(g, P(0, 2.36f, z), P(6.5f, 3.40f, .06f), .02f, Finish(Navy, .22f), "Fon");
            foreach (float y in new[] { .74f, 3.98f }) Block(g, P(0, y, z + .036f), P(6.26f, .035f, .012f), Gold, 0xd2a142);
            foreach (int s in new[] { -1, 1 }) Block(g, P(s * 3.12f, 2.36f, z + .036f), P(.035f, 3.27f, .012f), Gold, 0xd2a142);
            StreetKit.Sign(g, "ÇINARALTI MEYDANI", P(0, 3.66f, z + .045f), .22f, new Color(.78f, .84f, 1), 180);
            StreetKit.Sign(g, "ŞEHİR", P(0, 3.16f, z + .045f), .56f, new Color(1, .84f, .42f), 180);
            StreetKit.Sign(g, "ŞAMPİYONASI", P(0, 2.52f, z + .045f), .56f, new Color(1, .84f, .42f), 180);
            StreetKit.Sign(g, "on altı oyuncu   ·   dört tur   ·   tek kupa", P(0, 2.08f, z + .045f), .13f, new Color(.86f, .88f, .96f), 180);
            // İki yanda defne dalı.
            var leaf = Finish(0xd8ac4c, .5f, .3f);
            foreach (int s in new[] { -1, 1 })
            {
                var stem = Arc(P(s * 1.95f, 2.72f, z + .05f), .78f, s > 0 ? -70 : 250, s > 0 ? 62 : 118, 12);
                Put(g, "Dal", Tube(stem, .012f, 5), leaf);
                for (int i = 1; i < stem.Count - 1; i++)
                {
                    var along = (stem[i + 1] - stem[i - 1]).normalized;
                    foreach (int side in new[] { -1, 1 })
                    {
                        var d = Quaternion.AngleAxis(side * 38, Vector3.forward) * along;
                        var l = Ball(g, stem[i] + d * .085f, P(.17f, .055f, .02f), 0xd8ac4c);
                        l.localRotation = Quaternion.FromToRotation(Vector3.right, d);
                        l.GetComponent<Renderer>().sharedMaterial = leaf;
                    }
                }
            }
        }

        static Mesh cupMesh;
        /// <summary>Şehir kupası: kaidesiyle 62 santim. Evdeki vitrinin üstünde de bu durur.</summary>
        internal static Transform CityCup(Transform p, Vector3 at, float size)
        {
            var c = Group(p, "Şehir kupası", at);
            c.localScale = Vector3.one * size;
            var gold = Finish(0xe0ae3c, .86f, .55f);
            if (!cupMesh) cupMesh = Turned(new Vector2(0, 390), new Vector2(118, 392), new Vector2(146, 560), new Vector2(160, 600), new Vector2(154, 608), new Vector2(134, 560), new Vector2(120, 400), new Vector2(84, 300), new Vector2(36, 250), new Vector2(26, 214), new Vector2(40, 196), new Vector2(26, 176), new Vector2(34, 140), new Vector2(92, 116), new Vector2(100, 100), new Vector2(0, 100));
            Put(c, "Kâse", cupMesh, gold);
            foreach (int s in new[] { -1, 1 })
                Put(c, "Kulp", Tube(Smooth(6, P(s * .142f, .545f, 0), P(s * .215f, .560f, 0), P(s * .236f, .480f, 0), P(s * .190f, .400f, 0), P(s * .112f, .355f, 0)), .013f, 8), gold);
            Put(c, "Kaide", Turned(new Vector2(0, 100), new Vector2(112, 100), new Vector2(120, 84), new Vector2(120, 16), new Vector2(134, 0), new Vector2(0, 0)), Finish(0x1c100a, .6f));
            Soft(c, P(0, .050f, .118f), P(.13f, .042f, .008f), .003f, Gold);
            return c;
        }

        static void Cup(Transform g)
        {
            var at = P(2.65f, High, -.75f);
            Put(g, "Sütun", Turned(new Vector2(0, 900), new Vector2(210, 900), new Vector2(210, 860), new Vector2(170, 830), new Vector2(160, 120), new Vector2(210, 70), new Vector2(220, 0)), Marble, at);
            Disc(g, at + P(0, .906f, 0), .34f, .012f, Wine);
            CityCup(g, at + P(0, .912f, 0), 1);
            StreetKit.Blocker(g, at + P(0, .7f, 0), P(.45f, 1.4f, .45f));
        }

        // ---------- Eşleşme panosu ----------

        void Easel(Transform g)
        {
            var e = Group(g, "Pano", P(-2.55f, High, -.98f), 16);
            var wood = Finish(0x4a2c18, .45f);
            foreach (int s in new[] { -1, 1 }) Put(e, "Ayak", Tube(new[] { P(s * .82f, 0, .10f), P(s * .74f, 2.12f, -.06f) }, .024f, 7), wood);
            Put(e, "Arka ayak", Tube(new[] { P(0, 0, -.55f), P(0, 1.95f, -.08f) }, .022f, 7), wood);
            Soft(e, P(0, 1.36f, .02f), P(1.94f, 1.44f, .04f), .012f, wood);
            Block(e, P(0, 1.36f, .044f), P(1.84f, 1.34f, .010f), Finish(0x18342a, .12f), 0x18342a);
            StreetKit.Blocker(e, P(0, 1.1f, 0), P(1.9f, 2.2f, .16f));
        }

        // Tahtaya tebeşirle yazılan adlar: soldan sağa turlar.
        void Names()
        {
            if (board) Destroy(board.gameObject);
            var b = board = Group(set, "Eşleşmeler", P(-2.55f, High, -.98f), 16);
            var t = S.City;
            var chalk = new Color(.93f, .93f, .88f);
            void Text(string s, float x, float y, float h, Color c) => StreetKit.Sign(b, s, P(-x, y, .052f), h, c, 180).anchor = TextAnchor.MiddleLeft;
            void Dash(float x0, float x1, float y) => Box(b, P(-(x0 + x1) / 2, y, .051f), P(Mathf.Abs(x1 - x0), .003f, .001f), 0x9fae9f, true);
            StreetKit.Sign(b, "EŞLEŞMELER", P(0, 1.965f, .052f), .075f, new Color(1, .86f, .52f), 180);
            for (int m = 0; m < CareerState.TitleMatches; m++)
            {
                int r = m < 8 ? 0 : m < 12 ? 1 : m < 14 ? 2 : 3, i = m - (r == 0 ? 0 : r == 1 ? 8 : r == 2 ? 12 : 14);
                float pitch = .148f * (1 << r), y = 1.86f - pitch * (i + .5f), x = -.89f + r * .46f, gap = .066f * (1 << r) * (r == 0 ? .5f : .55f);
                var (p, q) = S.TitlePair(m);
                int won = t.wins.Length > m ? t.wins[m] : -1;
                foreach (var (who, side) in new[] { (p, 1), (q, -1) })
                    Text(who < 0 ? "…" : t.names[who], x, y + side * gap, r == 0 ? .042f : .044f, who < 0 ? new Color(1, 1, 1, .3f) : t.joined && who == 0 ? new Color(1, .82f, .36f) : won >= 0 && won != who ? new Color(.62f, .68f, .62f, .6f) : chalk);
                Dash(x, x + .40f, y);
            }
            Text(S.TitleChampion, -.89f + 3 * .46f, 1.02f, .054f, new Color(1, .82f, .36f));
        }

        // ---------- Seyirci ----------

        const float FirstRow = 3.55f, RowStep = 1.05f;

        static void Seats(Transform g)
        {
            var frame = Finish(0x2a2d33, .5f, .3f);
            var cloth = Finish(0x24407a, .15f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                {
                    var c = Group(g, "Sandalye", P(-2.5f + i * 1.0f + row % 2 * .12f, 0, FirstRow + row * RowStep), 180);
                    Soft(c, P(0, .455f, .02f), P(.44f, .05f, .42f), .02f, cloth);
                    Soft(c, P(0, .76f, -.215f), P(.42f, .26f, .035f), .014f, cloth).localEulerAngles = P(-8, 0, 0);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Put(c, "Ayak", Tube(new[] { P(s * .20f, .90f, -.235f), P(s * .20f, .44f, -.17f), P(s * .20f, 0, .20f) }, .012f, 6), frame);
                        Put(c, "Ayak", Tube(new[] { P(s * .20f, .44f, .19f), P(s * .20f, 0, -.22f) }, .012f, 6), frame);
                    }
                }
            StreetKit.Blocker(g, P(-.45f, .5f, FirstRow + RowStep), P(4.7f, 1, RowStep * 2 + .5f));
        }

        void People()
        {
            var r = new System.Random(16);
            void Join(Vector3 at, float yaw, bool sits)
            {
                int i = crowd.Count;
                var f = Person((r.Next(8), r.Next(6), i % 4 == 1 ? 1 + r.Next(5) : 0), at, yaw, i * 7 + 5);
                if (f == null) return;
                f.Sitting = sits;
                crowd.Add(f);
            }
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                    if ((row * 5 + i) % 5 != 3) Join(P(-2.5f + i * 1.0f + row % 2 * .12f, 0, FirstRow + row * RowStep), 180, true);
            foreach (var (x, z, yaw) in new[] { (-1.9f, 6.75f, 176f), (.4f, 6.85f, 184f), (2.7f, 5.2f, 214f) }) Join(P(x, 0, z), yaw, false);

            host = Person((3, 4, 0), P(1.45f, High, 1.25f), 14, 9);
            if (host == null) return;
            host.Hands = FolkHands.Mic;
            if (host.Bone("RightHand") is { } hand)
            {
                // Mikrofon avucun içinde, başı ağza doğru.
                var mic = Root(hand, "Mikrofon");
                mic.localPosition = hand.InverseTransformVector(Vector3.zero) + P(0, .07f, .03f);
                Put(mic, "Sap", Tube(new[] { P(0, -.02f, 0), P(0, .02f, .13f) }, .013f, 7), Finish(0x17181b, .5f));
                Ball(mic, P(0, .024f, .155f), Vector3.one * .048f, 0x8a8f98);
            }
            var hit = host.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.center = P(0, .9f, 0);
            hit.height = 1.8f;
            hit.radius = .28f;
            var act = host.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.CanJoinTitle(out _) ? "Sunucuyla konuş: kayıtlar açık" : "Sunucuyla konuş";
            act.Use = Speak;
        }

        void Speak()
        {
            if (runner.Busy) return;
            speakUntil = Time.time + 6;
            var t = S.City;
            string name = RoomRules.GameNames[t.game], prize = Interface.Cash(CareerState.TitleMoney[0]);
            var look = new TalkOption("Tabloya bakayım", () => runner.Ui.TitlePage(), "1F505E");
            var bye = new TalkOption("Görüşürüz", null, "5A4430");
            Vector3 Face() => host.Frame.position + Vector3.up * 1.62f;
            void Say(string line, params TalkOption[] options) => runner.Ui.Talk("Sunucu Ferhat", "Şehir şampiyonası", new[] { line }, Face, options);
            if (t.over)
                Say(t.joined && t.place == 1 ? "Bayanlar baylar, şehrin şampiyonu yanımda! Bu meydan bu geceyi konuşur." : $"Kupa {S.TitleChampion} adına yazıldı. Gelecek ay yine buradayız.", look, bye);
            else if (S.TitleReady)
                Say($"{CareerState.TitleRounds[t.round]}! Masada {S.TitleRival} bekliyor. Hazırsan anons ediyorum.", new TalkOption("Anons et, geçiyorum", () => runner.Ui.BoutPanel(Bout.Title)), look, new TalkOption("Bir dakika", null, "5A4430"));
            else if (S.CanJoinTitle(out _) || !t.joined && !t.begun)
                Say($"Bu akşam yedide {name} şampiyonası var. On altı kişi, dört tur, birinciye {prize} ve bu kupa. Son bir yer kaldı.",
                    new TalkOption("Kaydımı yap", Join, null, Interface.Cash(CareerState.TitleFee), S.Data.money < CareerState.TitleFee), look, bye);
            else if (!t.begun) Say($"Kaydın tamam. İlk rakibin {S.TitleRival}. Saat yedide adını okurum, sahnede ol.", look, bye);
            else Say(t.joined && t.mine < 0 ? "Bu ay olmadı ama seyirci seni sevdi. Otur, finali izle." : $"{CareerState.TitleRounds[t.round]} oynanıyor. Otur, izle.", look, bye);
        }

        void Join()
        {
            if (!S.JoinTitle()) return;
            runner.MoneyChanged();
            ScreenSound.Play("kazan1", .6f);
            Changed();
            runner.Ui.Toast("Kaydın yapıldı. Saat 19:00'da sahnede ol.");
        }

        // ---------- Masa ----------

        void Seat()
        {
            var t = Group(set, "Şampiyona masası", Table);
            var wood = Finish(0x4a2614, .5f);
            Soft(t, P(0, .742f, 0), P(.98f, .05f, .98f), .016f, wood, "Tabla");
            Block(t, P(0, .769f, 0), P(.88f, .004f, .88f), StreetKit.Plaster(0x1f5a44), 0x1f5a44);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                Put(t, "Ayak", Tube(Smooth(4, P(x * .40f, .72f, z * .40f), P(x * .37f, .40f, z * .37f), P(x * .44f, 0, z * .44f)), .026f, 7), wood);
            foreach (var (x, z, yaw) in new[] { (0f, -.80f, 0f), (0f, .80f, 180f), (-.80f, 0f, 90f), (.80f, 0f, -90f) }) Thonet(t, P(x, 0, z), yaw);
            Weld(t, 0);
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.5f, .9f, 1.5f);
            hit.center = P(0, .45f, 0);
            var at = HouseMode.Root.InverseTransformPoint(t.position);
            runner.Add(new CareerTable
            {
                Bout = Bout.Title, Spot = t, At = at, Yaw = Turn,
                Prompt = () => S.TitleReady ? $"{CareerState.TitleRounds[S.City.round]}: {S.TitleRival} ile maça otur" : S.City.over ? "Şampiyona bitti" : "Şampiyona masası",
                Clear = seated =>
                {
                    t.gameObject.SetActive(!seated);
                    if (props) props.gameObject.SetActive(!seated);
                    rival?.Frame.gameObject.SetActive(!seated);
                }
            });
        }

        // ---------- Işık ve konfeti ----------

        static void Strings(Transform g)
        {
            var wire = Finish(0x15161a, .3f);
            foreach (int s in new[] { -1, 1 })
            {
                var pole = P(s * 3.7f, 0, 7.6f);
                Put(g, "Direk", Tube(new[] { pole, pole + P(0, 3.6f, 0) }, .035f, 8), wire);
                Disc(g, pole + P(0, .03f, 0), .5f, .06f, 0x2a2d33);
                StreetKit.Blocker(g, pole + P(0, 1.2f, 0), P(.2f, 2.4f, .2f));
            }
            void Hang(Vector3 a, Vector3 b, float sag)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 18; i++) { float k = i / 18f; path.Add(Vector3.Lerp(a, b, k) + P(0, -sag * 4 * k * (1 - k), 0)); }
                Put(g, "Tel", Tube(path, .006f, 4), wire);
                for (int i = 1; i < 18; i += 2)
                {
                    Disc(g, path[i] + P(0, -.03f, 0), .035f, .05f, 0x15161a);
                    Ball(g, path[i] + P(0, -.085f, 0), P(.075f, .09f, .075f), 0xffdc96, true);
                }
            }
            foreach (int s in new[] { -1, 1 }) Hang(P(s * (Half - .05f), Top - .1f, Deep - .4f), P(s * 3.7f, 3.55f, 7.6f), .55f);
            Hang(P(-Half, Top - .1f, Deep - .4f), P(3.7f, 3.55f, 7.6f), .75f);
            Hang(P(Half, Top - .1f, Deep - .4f), P(-3.7f, 3.55f, 7.6f), .75f);
            Hang(P(-3.7f, 3.55f, 7.6f), P(3.7f, 3.55f, 7.6f), .5f);
        }

        void Lights()
        {
            foreach (int s in new[] { -1, 1 })
            {
                var l = Root(set, "Projektör ışığı", P(s * 2.0f, Top - .5f, Deep - .35f)).gameObject.AddLight();
                l.type = LightType.Spot;
                l.transform.localRotation = Quaternion.LookRotation(P(-s * .4f, High + .5f, -.7f) - l.transform.localPosition);
                l.range = 9;
                l.spotAngle = 86;
                l.innerSpotAngle = 48;
                l.color = new Color(1, .90f, .72f);
                l.intensity = 13;
                l.shadows = s < 0 ? LightShadows.Soft : LightShadows.None;
            }
            // Oyuncunun ve seyircinin yüzü karanlıkta kalmasın.
            Lamp(set, P(0, 3.1f, 4.4f), 3.4f, new Color(1, .82f, .56f), 8);
            Lamp(set, P(0, 2.9f, 1.4f), 1.6f, new Color(1, .90f, .74f), 5);
        }

        void Shower()
        {
            confetti = Root(set, "Konfeti", P(0, 6.4f, 1.4f)).gameObject.AddComponent<ParticleSystem>();
            confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = confetti.main;
            main.duration = 9;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 6;
            main.startSpeed = .4f;
            main.startSize = new ParticleSystem.MinMaxCurve(.03f, .06f);
            main.gravityModifier = .055f;
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var emit = confetti.emission;
            emit.rateOverTime = 110;
            var shape = confetti.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = P(8, .1f, 8);
            var turn = confetti.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = 4; turn.y = 3; turn.z = 5;
            var draw = confetti.GetComponent<ParticleSystemRenderer>();
            draw.renderMode = ParticleSystemRenderMode.Mesh;
            draw.mesh = Rounded(P(1, .04f, .6f), .02f);
            draw.sharedMaterial = Finish(0xf0c860, .9f, .6f);
        }
    }
}
