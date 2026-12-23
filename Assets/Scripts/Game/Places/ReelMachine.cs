using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Üç makaralı makineler: kollu slot, meyve makinesi ve ikramiye kulesinin dört makinesi. Makaralar gerçek silindirdir; şeritteki simgeler
    // Core'daki ReelGame'in şeridiyle birebir aynı sıradadır, ekranda görünen her satır oyunun kendisidir.
    internal sealed class ReelMachine : CasinoMachine
    {
        const float R = .30f, ReelW = .118f, Gap = .012f, WindowY = 1.13f, Front = -.335f; // makara yarıçapı ve ön cam

        ReelGame game;
        bool lever, crown;
        int main, dark, glow, back;
        string plate, motto, sign;
        readonly Transform[] reels = new Transform[3];
        readonly float[] angle = new float[3];
        int[] stops;
        Transform arm;
        TextMesh betText, winText;
        Renderer candle, redLamp, blackLamp;
        readonly List<Transform> marks = new();     // çizgi işaretleri
        readonly List<ReelWin> wins = new();
        int gamble;                                 // katlanabilecek kazanç; 0 yok
        float armSwing;

        internal static ReelMachine Build(Transform p, CareerRunner runner, CareerVenue venue, HouseLayout layout, ReelGame game, Vector3 at, float yaw, bool rich = false)
        {
            var g = Group(p, game.Name, at, yaw);
            var m = g.gameObject.AddComponent<ReelMachine>();
            m.game = game;
            m.lever = game == ReelGame.Lever;
            m.crown = game == ReelGame.Jackpot;
            (m.main, m.dark, m.glow, m.back, m.plate, m.motto, m.sign) = m.crown ? (0x3d0f63, 0x1a052c, 0x8a35e0, 0x250a40, "3 TAÇ", "İKRAMİYEYİ ALIR", "İKRAMİYE")
                : m.lever ? rich ? (0x15171d, 0x06070a, 0xc08a1c, 0x1c1606, "7 7 7", "ALTIN KOL", "ALTIN KOL") : (0x8f1219, 0x2a0a0c, 0xb5141c, 0x3a0d10, "7 7 7", "ŞANSINI DENE", "KOLLU SLOT")
                : (0x0f4f3a, 0x0a241c, 0x138a4e, 0x0c3a2c, "MEYVE", "BEŞ ÇİZGİ", "MEYVE");
            m.stops = game.Spin(Luck);
            m.Cabinet();
            var stool = Stool(g, new(0, 0, -1.02f), 0, rich ? 0x1c6b4c : 0xe9dcc0);
            m.Setup(runner, venue, game.Name, layout, stool, new(0, 1.40f, -1.03f), new(0, 1.12f, 0));
            m.Display();
            var live = new List<Transform>(m.marks) { m.reels[0], m.reels[1], m.reels[2], m.arm, m.candle.transform };
            if (m.redLamp) { live.Add(m.redLamp.transform); live.Add(m.blackLamp.transform); }
            m.Freeze(live.ToArray());
            for (int i = 0; i < 3; i++) m.Turn(i, m.stops[i] * m.Step(i));
            return m;
        }

        float Step(int reel) => 2 * Mathf.PI / game.Strips[reel].Length;
        void Turn(int reel, float a)
        {
            angle[reel] = a;
            reels[reel].localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0);
        }

        // ---------- Gövde ----------

        static Material symbols;
        internal static Material Symbols
        {
            get
            {
                if (symbols) return symbols;
                symbols = new Material(Bootstrap.Current.unlit) { name = "Makine simgeleri" };
                symbols.SetTexture("_BaseMap", Resources.Load<Texture2D>("Makine/simgeler"));
                symbols.SetColor("_BaseColor", new Color(.93f, .91f, .86f));
                return symbols;
            }
        }

        static readonly Dictionary<Reel[], Mesh> drums = new();
        // Şerit indisi arttıkça ön yüzde aşağı iner; makara x ekseninde artı döndükçe sonraki simge öne gelir.
        static Mesh Drum(Reel[] strip)
        {
            if (drums.TryGetValue(strip, out var m) && m) return m;
            int n = strip.Length;
            const int Bend = 3;
            float step = 2 * Mathf.PI / n, half = R * step / 2;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            void Strip(int k, float x0, float x1, float u0, float u1, float v0, float v1)
            {
                int start = v.Count;
                for (int i = 0; i <= Bend; i++)
                {
                    float a = (k - .5f + (float)i / Bend) * step, y = -R * Mathf.Sin(a), z = -R * Mathf.Cos(a);
                    v.Add(new(x0, y, z)); v.Add(new(x1, y, z));
                    float tv = Mathf.Lerp(v1, v0, (float)i / Bend);
                    uv.Add(new(u0, tv)); uv.Add(new(u1, tv));
                    if (i == 0) continue;
                    int c = start + i * 2;
                    t.AddRange(new[] { c - 2, c - 1, c + 1, c - 2, c + 1, c });
                }
            }
            for (int k = 0; k < n; k++)
            {
                int cell = (int)strip[k];
                float cu = cell % 4 * .25f, cv = .75f - cell / 4 * .25f, w = Mathf.Min(half, ReelW / 2 - .004f);
                Strip(k, -w, w, cu + .004f, cu + .246f, cv + .004f, cv + .246f);
                // Simgenin iki yanında boş kâğıt.
                Strip(k, -ReelW / 2, -w, .752f, .756f, .004f, .008f);
                Strip(k, w, ReelW / 2, .752f, .756f, .004f, .008f);
            }
            m = new Mesh { name = "Makara" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return drums[strip] = m;
        }

        // Ödeme tablosundaki küçük simge.
        static void Icon(Transform p, Reel symbol, Vector3 at, float size)
        {
            var q = Vessel(p, "Simge", Quad((int)symbol), Symbols).transform;
            q.localPosition = at;
            q.localScale = Vector3.one * size;
        }

        static readonly Mesh[] quads = new Mesh[16];
        internal static Mesh Quad(int cell)
        {
            if (quads[cell]) return quads[cell];
            float u = cell % 4 * .25f, w = .75f - cell / 4 * .25f;
            var m = new Mesh
            {
                name = "Simge", vertices = new Vector3[] { new(-.5f, -.5f, 0), new(.5f, -.5f, 0), new(.5f, .5f, 0), new(-.5f, .5f, 0) },
                uv = new Vector2[] { new(u + .003f, w + .003f), new(u + .247f, w + .003f), new(u + .247f, w + .247f), new(u + .003f, w + .247f) },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return quads[cell] = m;
        }

        static Material Lamp(int rgb) => new(Paint(rgb, true));

        void Cabinet()
        {
            var g = transform;
            Material skin = Finish(main, .78f), deep = Finish(dark, .6f), gold = Gold, chrome = Finish(0xc9ced2, .9f, .5f), black = Finish(0x0c0c10, .7f);
            float windowW = 3 * ReelW + 2 * Gap + .03f, windowH = lever || crown ? .215f : .262f, top = WindowY + windowH / 2, low = WindowY - windowH / 2;

            // Alt gövde: kaide, jeton teknesi, kırmızı/yeşil lake kapak.
            Soft(g, new(0, .06f, .02f), new(.74f, .12f, .68f), .02f, black, "Kaide");
            Soft(g, new(0, .45f, .03f), new(.70f, .70f, .66f), .03f, skin, "Alt gövde");
            Soft(g, new(0, .52f, -.305f), new(.54f, .40f, .02f), .009f, deep, "Kapak");
            foreach (int s in new[] { -1, 1 }) Block(g, new(s * .285f, .52f, -.312f), new(.014f, .42f, .014f), gold, 0xd2a142);
            foreach (int s in new[] { -1, 1 }) Block(g, new(0, .52f + s * .207f, -.312f), new(.584f, .014f, .014f), gold, 0xd2a142);
            StreetKit.Sign(g, plate, new(0, .56f, -.318f), lever ? .15f : .12f, new Color(1, .80f, .36f));
            StreetKit.Sign(g, motto, new(0, .42f, -.318f), .045f, new Color(.96f, .90f, .78f));
            // Jeton teknesi.
            Soft(g, new(0, .22f, -.36f), new(.44f, .03f, .15f), .014f, chrome, "Tekne tabanı");
            Soft(g, new(0, .26f, -.43f), new(.44f, .09f, .02f), .009f, chrome, "Tekne önü");
            foreach (int s in new[] { -1, 1 }) Soft(g, new(s * .215f, .26f, -.36f), new(.02f, .09f, .15f), .009f, chrome, "Tekne yanı");
            Block(g, new(0, .32f, -.303f), new(.2f, .09f, .02f), Paint(0x050505), 0x050505);
            var coins = new System.Random(GetHashCode());
            for (int i = 0; i < 9; i++)
                Disc(g, new((float)coins.NextDouble() * .3f - .15f, .238f + i % 3 * .005f, -.355f + (float)coins.NextDouble() * .07f), .034f, .004f, 0xd8b25a).localEulerAngles = new((float)coins.NextDouble() * 16, 0, (float)coins.NextDouble() * 16);

            // Kumanda rafı: öne eğimli, düğmeli.
            var shelf = Root(g, "Kumanda", new(0, .855f, -.35f));
            shelf.localEulerAngles = new(16, 0, 0);
            Soft(shelf, Vector3.zero, new(.72f, .05f, .22f), .018f, black, "Raf");
            Block(shelf, new(0, .0f, -.112f), new(.70f, .018f, .006f), gold, 0xd2a142);
            foreach (var (x, c) in new[] { (-.24f, 0xf0c23c), (-.14f, 0xf0c23c), (.2f, 0xe23b30) })
            {
                Disc(shelf, new(x, .03f, 0), c == 0xe23b30 ? .085f : .062f, .012f, 0xb9bec2);
                Disc(shelf, new(x, .038f, 0), c == 0xe23b30 ? .066f : .046f, .012f, c, true);
            }
            Block(shelf, new(.02f, .027f, 0), new(.09f, .006f, .05f), chrome, 0xc9ced2);
            Block(shelf, new(.02f, .031f, 0), new(.05f, .004f, .006f), Paint(0x050505), 0x050505);

            // Makara evi: camın dört yanı, iç karanlık, arka gövde.
            float faceLow = .88f, faceTop = 1.40f;
            void Panel(float x0, float x1, float y0, float y1) => Soft(g, new((x0 + x1) / 2, (y0 + y1) / 2, Front + .02f), new(x1 - x0, y1 - y0, .04f), .008f, skin, "Ön panel");
            Panel(-.35f, -windowW / 2, faceLow, faceTop);
            Panel(windowW / 2, .35f, faceLow, faceTop);
            Panel(-windowW / 2 - .004f, windowW / 2 + .004f, faceLow, low);
            Panel(-windowW / 2 - .004f, windowW / 2 + .004f, top, faceTop);
            foreach (int s in new[] { -1, 1 }) Block(g, new(s * .34f, 1.14f, .02f), new(.03f, .54f, .68f), skin, main);
            Block(g, new(0, 1.14f, .36f), new(.70f, .54f, .02f), skin, main);
            Block(g, new(0, .87f, .02f), new(.68f, .02f, .66f), Paint(0x080808), 0x080808);
            Block(g, new(0, 1.385f, -.22f), new(.66f, .03f, .2f), black, 0x0c0c10);
            // Altın pencere çerçevesi ve makara araları.
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, new(s * (windowW / 2 + .008f), WindowY, Front - .004f), new(.018f, windowH + .034f, .022f), .006f, gold, "Çerçeve");
                Soft(g, new(0, WindowY + s * (windowH / 2 + .008f), Front - .004f), new(windowW + .034f, .018f, .022f), .006f, gold, "Çerçeve");
                Block(g, new(s * (ReelW + Gap) / 2, WindowY, -.29f), new(Gap + .002f, windowH, .02f), black, 0x0c0c10);
                Block(g, new(s * (windowW / 2 + .001f), WindowY, -.28f), new(.012f, windowH, .09f), black, 0x0c0c10);
            }
            for (int i = 0; i < 3; i++)
            {
                reels[i] = Root(g, "Makara", new((i - 1) * (ReelW + Gap), WindowY, .0f));
                Vessel(reels[i], "Şerit", Drum(game.Strips[i]), Symbols);
            }
            if (Bootstrap.Current.glass) Block(g, new(0, WindowY, Front - .002f), new(windowW, windowH, .003f), Bootstrap.Current.glass, 0x2d3440);
            // Çizgi işaretleri: camın iki yanında küçük oklar; kazanan çizginin oku yanar.
            foreach (var line in game.Lines)
            {
                var pair = Root(g, "Çizgi");
                float step = R * Step(0);
                foreach (int s in new[] { -1, 1 })
                {
                    float y = WindowY + (1 - line[s < 0 ? 0 : 2]) * step + (line[0] != line[2] ? line[s < 0 ? 0 : 2] == 0 ? .022f : -.022f : 0);
                    var mark = Box(pair, new(s * (windowW / 2 + .03f), y, Front - .003f), new(.018f, .018f, .006f), 0xffe08a, true);
                    mark.localEulerAngles = new(0, 0, 45);
                }
                marks.Add(pair);
            }
            if (lever || crown) Box(g, new(0, WindowY, Front - .006f), new(windowW - .01f, .0025f, .001f), 0xd8231c, true);

            // Dijital göstergeler.
            foreach (var (x, name) in new[] { (-.17f, "BAHİS"), (.17f, "KAZANÇ") })
            {
                Block(g, new(x, .962f, Front - .004f), new(.2f, .046f, .01f), Paint(0x050505), 0x050505);
                StreetKit.Sign(g, name, new(x, .927f, Front - .003f), .022f, new Color(.95f, .88f, .70f));
                var digits = StreetKit.Sign(g, "0", new(x, .961f, Front - .011f), .040f, new Color(1, .32f, .16f));
                if (x < 0) betText = digits; else winText = digits;
            }

            // Üst cam: ödeme tablosu, içeriden aydınlatılmış.
            float glassY = 1.60f;
            Soft(g, new(0, glassY, .03f), new(.70f, .40f, .62f), .03f, skin, "Üst gövde");
            Block(g, new(0, glassY, Front + .048f), new(.62f, .33f, .02f), Paint(back, true), back);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, new(s * .316f, glassY, Front + .04f), new(.014f, .35f, .02f), gold, 0xd2a142);
                Block(g, new(0, glassY + s * .172f, Front + .04f), new(.646f, .014f, .02f), gold, 0xd2a142);
            }
            float zz = Front + .036f;
            // İkramiye makinesinde tablonun başında üç taç durur, karşılığı kulenin tepesinde yazar.
            for (int i = crown ? -1 : 0; i < game.Triples.Length; i++)
            {
                var (symbol, pay) = i < 0 ? (Reel.Tac, 0) : game.Triples[i];
                int slot = crown ? i + 1 : i, col = slot % 2, row = slot / 2;
                float x = -.235f + col * .30f, y = glassY + .118f - row * .078f;
                for (int k = 0; k < 3; k++) Icon(g, symbol, new(x + k * .055f - .02f, y, zz), .052f);
                StreetKit.Sign(g, i < 0 ? "KULE" : "×" + pay, new(x + .175f, y, zz), i < 0 ? .028f : .034f, new Color(1, .86f, .42f));
            }
            string small = crown ? $"2 kiraz ×{game.TwoCherries}     1 kiraz ×{game.OneCherry}" : $"3 karışık BAR ×{game.AnyBar}     2 kiraz ×{game.TwoCherries}     1 kiraz ×{game.OneCherry}";
            if (lever || crown) StreetKit.Sign(g, small, new(0, glassY - .125f, zz), .021f, new Color(.96f, .92f, .82f));
            else StreetKit.Sign(g, $"2 kiraz ×{game.TwoCherries}\n1 kiraz ×{game.OneCherry}", new(.17f, glassY - .116f, zz), .024f, new Color(.96f, .92f, .82f));

            // Tepe tabelası ve mum lamba.
            Soft(g, new(0, 1.885f, .02f), new(.62f, .17f, .16f), .07f, gold, "Tabela gövdesi");
            Soft(g, new(0, 1.885f, -.052f), new(.56f, .12f, .03f), .013f, Paint(glow, true), "Tabela");
            StreetKit.Sign(g, sign, new(0, 1.885f, -.07f), .082f, new Color(1, .94f, .72f));
            Disc(g, new(.22f, 1.99f, .04f), .07f, .05f, 0xd2a142);
            candle = Disc(g, new(.22f, 2.05f, .04f), .06f, .08f, 0xf2ede0, true).GetComponent<Renderer>();
            candle.material = Lamp(0xb8b2a4);
            for (int i = 0; i < 10; i++) Ball(g, new(-.29f + i * .0645f, 1.795f, -.035f), Vector3.one * .02f, 0xffe6a6, true);

            if (lever)
            {
                // Kol: gövdenin sağ yanında, öne doğru iner.
                Soft(g, new(.375f, .98f, -.06f), new(.05f, .2f, .16f), .02f, chrome, "Kol yatağı");
                arm = Root(g, "Kol", new(.40f, .98f, -.06f));
                Put(arm, "Çubuk", Tube(new[] { Vector3.zero, new Vector3(.03f, .1f, 0), new Vector3(.035f, .44f, -.01f) }, .013f, 10), chrome);
                Ball(arm, new(.035f, .47f, -.01f), Vector3.one * .085f, 0xd8161c).GetComponent<Renderer>().sharedMaterial = Finish(0xd8161c, .9f);
            }
            else if (!crown)
            {
                // Katlama lambaları: kırmızı mı siyah mı.
                foreach (int s in new[] { -1, 1 })
                {
                    var lamp = Soft(g, new(s * .305f, 1.33f, Front - .006f), new(.062f, .075f, .012f), .005f, Paint(0x202020), "Katlama lambası").GetComponent<Renderer>();
                    lamp.material = Lamp(s < 0 ? 0x5a1512 : 0x16181c);
                    if (s < 0) redLamp = lamp; else blackLamp = lamp;
                    StreetKit.Sign(g, s < 0 ? "♥" : "♠", new(s * .305f, 1.33f, Front - .014f), .05f, new Color(.95f, .92f, .86f));
                }
            }
            StreetKit.Blocker(g, new(0, 1, .02f), new(.74f, 2, .74f));
        }

        // ---------- Oyun ----------

        protected override string Action => lever ? "Kolu çek" : "Çevir";
        internal override string Keys => gamble > 0
            ? $"İkiye katla ({Interface.Cash(gamble)}):   [1] Kırmızı     [2] Siyah     [Boşluk] Parayı al"
            : base.Keys;

        protected override void Display()
        {
            betText.text = Num(Bet);
            winText.text = Coin(LastWin);
        }

        void Update()
        {
            // Boştayken çizgi okları sönük, kazançta kazanan çizgi yanıp söner.
            for (int i = 0; i < marks.Count; i++)
            {
                bool win = Won && wins.Exists(w => w.Line == i);
                bool on = win ? Mathf.Repeat(Time.time, .3f) < .18f : !Won;
                if (marks[i].gameObject.activeSelf != on) marks[i].gameObject.SetActive(on);
            }
            candle.sharedMaterial.SetColor("_BaseColor", Won && Mathf.Repeat(Time.time, .24f) < .13f ? new Color(1, .30f, .14f) : new Color(.72f, .69f, .63f));
            if (arm)
            {
                armSwing = Mathf.MoveTowards(armSwing, 0, Time.deltaTime * 1.9f);
                float pull = armSwing > .72f ? Mathf.InverseLerp(1, .72f, armSwing) : armSwing / .72f;
                arm.localRotation = Quaternion.Euler(-78 * Mathf.SmoothStep(0, 1, pull), 0, 0);
            }
            if (redLamp)
            {
                bool offer = gamble > 0, left = Mathf.Repeat(Time.time, .7f) < .35f;
                redLamp.sharedMaterial.SetColor("_BaseColor", offer && left ? new Color(.95f, .16f, .10f) : new Color(.32f, .07f, .06f));
                blackLamp.sharedMaterial.SetColor("_BaseColor", offer && !left ? new Color(.62f, .66f, .74f) : new Color(.08f, .085f, .10f));
            }
        }

        protected override IEnumerator Round(int bet)
        {
            wins.Clear();
            gamble = 0;
            if (arm)
            {
                armSwing = 1;
                MachineSounds.Play(Sound, MachineSounds.Cue.Lever);
                yield return new WaitForSeconds(.16f);
            }
            bool hit = false;
            var target = crown ? Core.Casino.Jackpot.Spin(Luck, bet, out hit) : game.Spin(Luck);
            yield return Roll(target);
            int prize = game.Score(stops, bet * 100, wins), pot = crown ? S.PlayJackpot(bet, hit) : 0;
            PrizeCents(bet, prize + pot * 100L, pot > 0 ? $"BÜYÜK İKRAMİYE! {Interface.Cash(pot)}" : null);
            if (pot > 0) RiskLife.JackpotFell(pot);
            // Meyve makinesi: kazanç alınmadan önce ikiye katlanabilir. Şans tam yarı yarıyadır.
            // Bir dolardan küçük kazanç katlanmaz; büyüğün tam doları ortaya konur.
            if (lever || crown || prize < 100) yield break;
            gamble = prize / 100;
            doubles = 0;
        }

        IEnumerator Roll(int[] target)
        {
            const float Speed = 2 * Mathf.PI * 2.3f, Settle = .2f;
            var from = (float[])angle.Clone();
            var arrive = new float[3];
            for (int i = 0; i < 3; i++)
            {
                // Makara aşağı doğru döner (açı azalır) ve hedefe tam hızla gelip yerine oturur.
                float travel = Mathf.Repeat(from[i] - target[i] * Step(i), 2 * Mathf.PI), least = i == 0 ? .75f : arrive[i - 1] + .3f;
                while (travel / Speed < least) travel += 2 * Mathf.PI;
                arrive[i] = travel / Speed;
            }
            Sound.clip = MachineSounds.Clip(MachineSounds.Cue.Whirr);
            Sound.loop = true;
            Sound.volume = .16f * Bootstrap.Current.settings.sfxVolume;
            Sound.Play();
            var stopped = new bool[3];
            for (float t = 0; t < arrive[2] + Settle; t += Time.deltaTime)
            {
                for (int i = 0; i < 3; i++)
                {
                    float end = target[i] * Step(i);
                    if (t < arrive[i]) { Turn(i, end + (arrive[i] - t) * Speed); continue; }
                    if (!stopped[i])
                    {
                        stopped[i] = true;
                        Sound.volume = i == 2 ? 0 : Sound.volume * .7f;
                        MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .5f);
                    }
                    float u = Mathf.Clamp01((t - arrive[i]) / Settle);
                    Turn(i, end - .22f * Step(i) * Mathf.Sin(u * Mathf.PI) * (1 - u));
                }
                yield return null;
            }
            Sound.Stop();
            Sound.loop = false;
            Sound.volume = 1;
            stops = target;
            for (int i = 0; i < 3; i++) Turn(i, stops[i] * Step(i));
        }

        int doubles;

        // ---------- Gösteri ----------

        bool rolling;
        internal override void Demo()
        {
            if (Taken && !rolling && isActiveAndEnabled) StartCoroutine(Show());
        }

        IEnumerator Show()
        {
            rolling = true;
            wins.Clear();
            Won = false;
            if (arm) armSwing = 1;
            yield return new WaitForSeconds(.2f);
            yield return Roll(game.Spin(Luck));
            LastWin = game.Score(stops, Bet * 100, wins);
            Won = LastWin > 0;
            Display();
            rolling = false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            rolling = false;
            gamble = 0;
        }

        protected override bool Extra(Keyboard keys)
        {
            if (gamble == 0) return false;
            int pick = keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame ? 0
                : keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame ? 1 : -1;
            if (pick >= 0) { Double(pick); return true; }
            if (keys.spaceKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
            {
                gamble = 0;
                Changed();
                return true;
            }
            return false;
        }

        /// <summary>Kazancı kırmızı (0) ya da siyaha (1) koyar.</summary>
        internal void Double(int pick)
        {
            if (gamble == 0 || S.Purse < gamble) return;
            int put = gamble;
            bool hit = Luck.Next(2) == pick;
            gamble = 0;
            S.PayMachine(put, 0);
            Prize(put, hit ? put * 2 : 0, hit ? $"Bildin! {Interface.Cash(put * 2)}" : (pick == 0 ? "Siyah" : "Kırmızı") + " geldi, kazanç gitti");
            // En çok beş kez üst üste katlanır.
            if (hit && ++doubles < 5) gamble = put * 2;
            Changed();
        }

        internal int Offer => gamble;
    }
}
