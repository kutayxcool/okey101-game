using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Risk - Rich'in ekranlı makineleri. Gövde ortaktır: siyah lake kabin, altın çerçeve, ışıklı kenarlar;
    // her oyunun rengi, tabelası ve ekranı ayrıdır. Ekrandaki düğmelere bakıp tıklanır, tuşlarla da oynanır.
    internal abstract class ScreenMachine : CasinoMachine
    {
        protected const int W = 960, H = 600, Night = 0x070b14;
        const float Tilt = 15;
        static readonly Vector3 Glass = new(0, 1.17f, -.10f);

        protected int Accent;
        Text betText, winText, actionText;
        Image actionFace;
        protected virtual int Ink => 0x0a1020;

        internal static T Build<T>(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw, string title, string line, int accent, params int[] gems) where T : ScreenMachine
        {
            var g = Group(p, title, at, yaw);
            var m = g.gameObject.AddComponent<T>();
            m.Accent = accent;
            m.Body(title, b => Cabinet(b, title, line, accent, gems));
            m.Screen = new MachineScreen(g, Glass + Quaternion.Euler(Tilt, 0, 0) * new Vector3(0, 0, -.0585f), new(Tilt, 0, 0), .69f, W, H, Night);
            m.Draw();
            m.Setup(runner, CareerVenue.RiskRich, title, layout, Stool(g, new(0, 0, -1.0f), 0, 0x1c6b4c), new(0, 1.40f, -.90f), new(0, 1.12f, -.12f));
            m.Footer();
            m.Display();
            m.Near(false);
            StreetKit.Blocker(g, new(0, 1, .06f), new(.76f, 2, .74f));
            return m;
        }

        // ---------- Kabin ----------

        static Material gemArt;
        internal static Material GemArt
        {
            get
            {
                if (gemArt) return gemArt;
                gemArt = new Material(Bootstrap.Current.unlit) { name = "Boğaz simgeleri" };
                gemArt.SetTexture("_BaseMap", Resources.Load<Texture2D>("Makine/bogaz"));
                gemArt.SetColor("_BaseColor", Color.white);
                return gemArt;
            }
        }

        static int Mix(int a, int b, float t)
        {
            int C(int s) => Mathf.RoundToInt(Mathf.Lerp(a >> s & 255, b >> s & 255, t)) << s;
            return C(16) | C(8) | C(0);
        }

        internal static void Cabinet(Transform g, string title, string line, int accent, int[] gems, string brand = "RISK - RICH")
        {
            Material skin = Finish(0x0d0f14, .9f), gold = Gold, neon = Paint(accent, true), black = Finish(0x050608, .5f), chrome = Finish(0xc9ced2, .9f, .5f);
            int deep = Mix(accent, 0x000000, .72f);
            // Alt gövde: ışıklı ön cam.
            Soft(g, new(0, .05f, .06f), new(.70f, .10f, .62f), .02f, black, "Kaide");
            Soft(g, new(0, .45f, .06f), new(.74f, .74f, .64f), .035f, skin, "Alt gövde");
            Block(g, new(0, .47f, -.263f), new(.60f, .54f, .01f), Paint(deep, true), deep);
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, new(s * .312f, .47f, -.268f), new(.022f, .60f, .022f), gold, 0xd2a142);
                Block(g, new(0, .47f + s * .288f, -.268f), new(.646f, .022f, .022f), gold, 0xd2a142);
                Block(g, new(s * .352f, .52f, -.262f), new(.012f, .70f, .012f), neon, accent);
            }
            Icon(g, 13, new(0, .54f, -.272f), .30f);
            StreetKit.Sign(g, brand, new(0, .315f, -.273f), .05f, new Color(1, .84f, .46f));
            // Kumanda tablası.
            var desk = Root(g, "Kumanda", new(0, .855f, -.30f));
            desk.localEulerAngles = new(12, 0, 0);
            Soft(desk, Vector3.zero, new(.76f, .055f, .30f), .022f, skin, "Tabla");
            Block(desk, new(0, .0f, -.152f), new(.74f, .02f, .008f), gold, 0xd2a142);
            for (int i = 0; i < 5; i++)
            {
                Soft(desk, new(-.27f + i * .095f, .03f, -.02f), new(.078f, .02f, .06f), .009f, chrome, "Tuş yatağı");
                Soft(desk, new(-.27f + i * .095f, .037f, -.02f), new(.062f, .02f, .046f), .008f, Paint(0xf3e6c4, true), "Tuş");
            }
            Disc(desk, new(.25f, .03f, -.02f), .12f, .016f, 0xc9ced2);
            Disc(desk, new(.25f, .040f, -.02f), .096f, .018f, accent, true);
            // Ekran yuvası.
            Soft(g, new(0, 1.22f, .20f), new(.74f, .86f, .36f), .03f, skin, "Arka gövde");
            var face = Root(g, "Ekran yuvası", Glass);
            face.localEulerAngles = new(Tilt, 0, 0);
            Soft(face, Vector3.zero, new(.80f, .54f, .10f), .03f, skin, "Çerçeve");
            Block(face, new(0, 0, -.052f), new(.705f, .446f, .006f), Paint(deep, true), deep);
            foreach (int s in new[] { -1, 1 })
            {
                Block(face, new(s * .361f, 0, -.055f), new(.014f, .47f, .012f), gold, 0xd2a142);
                Block(face, new(0, s * .231f, -.055f), new(.736f, .014f, .012f), gold, 0xd2a142);
                Block(face, new(s * .386f, 0, -.048f), new(.012f, .50f, .014f), neon, accent);
            }
            for (int i = 0; i < 3; i++) Icon(face, gems[i % gems.Length], new((i - 1) * .2f, .03f, -.0555f), .19f);
            StreetKit.Sign(face, "OYNAMAK İÇİN OTUR", new(0, -.16f, -.057f), .034f, new Color(1, .92f, .72f));
            // Üst cam: oyunun adı ve simgeleri.
            var top = Root(g, "Üst cam", new(0, 1.70f, .02f));
            top.localEulerAngles = new(5, 0, 0);
            Soft(top, Vector3.zero, new(.80f, .44f, .12f), .03f, skin, "Üst gövde");
            Block(top, new(0, 0, -.062f), new(.70f, .35f, .006f), Paint(Mix(accent, 0, .55f), true), 0);
            foreach (int s in new[] { -1, 1 })
            {
                Block(top, new(s * .357f, 0, -.064f), new(.014f, .378f, .012f), gold, 0xd2a142);
                Block(top, new(0, s * .182f, -.064f), new(.728f, .014f, .012f), gold, 0xd2a142);
                Block(top, new(s * .386f, 0, -.058f), new(.012f, .40f, .014f), neon, accent);
            }
            Block(top, new(0, -.055f, -.066f), new(.68f, .19f, .004f), Paint(0x05070c, true), 0x05070c);
            for (int i = 0; i < 4; i++) Icon(top, gems[i % gems.Length], new((i - 1.5f) * .165f, -.052f, -.0695f), .165f);
            StreetKit.Sign(top, line, new(0, .105f, -.067f), .038f, new Color(1, .95f, .80f));
            // Tepe: yarım ay tabela.
            var crest = new List<Vector2>();
            for (int i = 0; i <= 24; i++) { float a = Mathf.PI * i / 24; crest.Add(new(.37f * Mathf.Cos(a), .155f * Mathf.Sin(a))); }
            foreach (var (k, y, depth, m) in new[] { (1f, 0f, .12f, gold), (.93f, .008f, .134f, Paint(Mix(accent, 0, .15f), true)) })
            {
                var t = Put(g, "Tabela", Prism(crest.ConvertAll(q => q * k), depth), m, new(0, 1.915f + y, .02f + depth / 2));
                t.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back); // çizim düzlemi x-y olur
            }
            StreetKit.Sign(g, title.ToUpper(new System.Globalization.CultureInfo("tr-TR")), new(0, 1.968f, -.052f), title.Length > 11 ? .058f : .072f, Color.white);
        }

        static void Icon(Transform p, int cell, Vector3 at, float size)
        {
            var q = Vessel(p, "Simge", ReelMachine.Quad(cell), GemArt).transform;
            q.localPosition = at;
            q.localScale = Vector3.one * size;
        }

        // ---------- Ekranın ortak altlığı ----------

        protected abstract void Draw();
        protected virtual bool Playable => Idle;

        void Footer()
        {
            var s = Screen;
            const float Y = -262;
            s.Box(s.Root, 0, Y, W, 76, 0x10141f);
            s.Box(s.Root, 0, Y + 38, W, 3, Accent);
            s.Text(s.Root, "BAHİS", -385, Y + 22, 15, 120, 0x9aa6ba);
            betText = s.Text(s.Root, "", -385, Y - 8, 29, 170, 0xffffff);
            s.Button("‹", -446, Y - 2, 46, 56, 0x25304a, () => Step(-1), 34, 0xffffff, () => Playable);
            s.Button("›", -304, Y - 2, 46, 56, 0x25304a, () => Step(1), 34, 0xffffff, () => Playable);
            s.Text(s.Root, "KAZANÇ", 0, Y + 22, 15, 200, 0x9aa6ba);
            winText = s.Text(s.Root, "", 0, Y - 8, 31, 330, 0xffd76a);
            actionFace = s.Button(null, 356, Y, 216, 60, Accent, Go, 28, Ink);
            actionText = s.Text(actionFace.transform, "", 0, 0, 27, 210, Ink);
        }

        /// <summary>Ekrandaki büyük düğme: boştayken oynatır, oyun sürerken türeyen ne diyorsa onu yapar.</summary>
        protected virtual void Go() { if (Idle) TryPlay(); }
        protected virtual string GoText => Action.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        protected virtual long Showing => LastWin;

        protected override void Display()
        {
            if (!betText) return;
            betText.text = Num(Bet);
            winText.text = Coin(Showing);
            actionText.text = GoText;
            Refresh();
        }
        protected virtual void Refresh() { }

        // Kazanç parladığında sayaç yanıp söner.
        protected virtual void Update()
        {
            if (Won && winText && Screen != null) winText.color = Mathf.Repeat(Time.time, .5f) < .3f ? new Color(1, .84f, .42f) : new Color(1, .97f, .86f);
        }

        /// <summary>Simgeyi lo..hi arasında kalan kısmıyla gösterir (makara penceresinin kenarı).</summary>
        protected static void Crop(RawImage i, int cell, float x, float y, float size, float lo, float hi)
        {
            float top = Mathf.Min(y + size / 2, hi), low = Mathf.Max(y - size / 2, lo);
            if (i.enabled != top > low) i.enabled = top > low;
            if (top <= low) return;
            var uv = MachineScreen.Cell(cell);
            float a = (low - (y - size / 2)) / size, b = (top - (y - size / 2)) / size;
            i.uvRect = new Rect(uv.x, uv.y + uv.height * a, uv.width, uv.height * (b - a));
            i.rectTransform.sizeDelta = new Vector2(size, top - low);
            i.rectTransform.anchoredPosition = new Vector2(x, (top + low) / 2);
        }
    }

    // ---------- Video slot ----------

    internal sealed class VideoSlotMachine : ScreenMachine
    {
        const float Size = 134, Pitch = 142, Mid = 8;
        static VideoSlot Game => VideoSlot.Bogaz;
        readonly RawImage[,] cells = new RawImage[5, 4];
        readonly Image[,] glow = new Image[5, 3];
        readonly float[] at = new float[5];
        readonly List<ReelWin> wins = new();
        int[] stops;
        int free;
        long gathered;                                     // sent
        Text title;
        bool rolling;

        internal override string Running => free > 0 ? $"Bedava dönüş: {free} kaldı" : "Dönüyor…";
        protected override long Showing => Idle ? LastWin : gathered;

        protected override void Draw()
        {
            var s = Screen;
            s.Box(s.Root, 0, 268, W, 64, 0x0c1a38);
            title = s.Text(s.Root, "", 0, 268, 27, W - 40, 0xffdf9a);
            for (int r = 0; r < 5; r++)
            {
                float x = (r - 2) * 176;
                s.Box(s.Root, x, Mid, 168, Pitch * 3 + 6, r % 2 == 0 ? 0x13233f : 0x0f1c34, 12);
                for (int k = 0; k < 3; k++)
                {
                    glow[r, k] = s.Box(s.Root, x, Mid + (1 - k) * Pitch, 164, Pitch - 4, 0xc98a1a, 12, .75f);
                    glow[r, k].enabled = false;
                }
                for (int k = 0; k < 4; k++) cells[r, k] = s.Gem(s.Root, 0, x, 0, Size);
            }
            stops = Game.Spin(Luck);
            for (int r = 0; r < 5; r++) at[r] = stops[r];
            Lay();
            Caption();
        }

        void Caption() => title.text = free > 0 ? $"BEDAVA DÖNÜŞ  ·  {free}  ·  KAZANÇ ×2" : "20 çizgi  ·  Joker her simgenin yerine geçer  ·  3 fener bedava dönüş";

        void Lay()
        {
            for (int r = 0; r < 5; r++)
            {
                int whole = Mathf.FloorToInt(at[r]);
                float part = at[r] - whole, x = (r - 2) * 176;
                for (int k = 0; k < 4; k++)
                    Crop(cells[r, k], (int)Game.At(r, whole, k), x, Mid + (1 - k + part) * Pitch, Size, Mid - Pitch * 1.5f, Mid + Pitch * 1.5f);
            }
        }

        void Shine(bool on)
        {
            for (int r = 0; r < 5; r++) for (int k = 0; k < 3; k++) glow[r, k].enabled = false;
            if (!on || wins.Count == 0) return;
            var w = wins[(int)(Time.time / .9f) % wins.Count];
            for (int r = 0; r < 5; r++)
                for (int k = 0; k < 3; k++)
                    glow[r, k].enabled = w.Line < 0 ? Game.At(r, stops[r], k) == Gem.Fener : r < w.Count && VideoSlot.Lines[w.Line][r] == k;
        }

        protected override void Update()
        {
            base.Update();
            if (!rolling) Shine(Mathf.Repeat(Time.time, .9f) < .66f);
        }

        IEnumerator Roll(int[] target, float pace = 1)
        {
            rolling = true;
            Shine(false);
            Sound.clip = MachineSounds.Clip(MachineSounds.Cue.Whirr);
            Sound.loop = true;
            Sound.volume = .12f * Bootstrap.Current.settings.sfxVolume;
            Sound.Play();
            const float Speed = 26;
            var from = (float[])at.Clone();
            var arrive = new float[5];
            var done = new bool[5];
            for (int r = 0; r < 5; r++)
            {
                int n = Game.Strips[r].Length;
                float travel = Mathf.Repeat(from[r] - target[r], n);
                while (travel / Speed < (.55f + r * .22f) * pace) travel += n;
                arrive[r] = travel / Speed;
            }
            float end = Mathf.Max(arrive) + .16f;
            for (float t = 0; t < end; t += Time.deltaTime)
            {
                for (int r = 0; r < 5; r++)
                {
                    if (t < arrive[r]) { at[r] = Mathf.Repeat(target[r] + (arrive[r] - t) * Speed, Game.Strips[r].Length); continue; }
                    if (!done[r]) { done[r] = true; MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .32f); }
                    float u = Mathf.Clamp01((t - arrive[r]) / .16f);
                    at[r] = Mathf.Repeat(target[r] - .16f * Mathf.Sin(u * Mathf.PI) * (1 - u), Game.Strips[r].Length);
                }
                Lay();
                yield return null;
            }
            Sound.Stop();
            Sound.loop = false;
            Sound.volume = 1;
            stops = target;
            for (int r = 0; r < 5; r++) at[r] = target[r];
            Lay();
            rolling = false;
        }

        protected override IEnumerator Round(int bet)
        {
            wins.Clear();
            gathered = 0;
            yield return Roll(Game.Spin(Luck));
            gathered = Game.Score(stops, bet * 100, false, wins);
            free = VideoSlot.FreeSpins[Game.Scatters(stops)];
            if (free > 0) MachineSounds.Play(Sound, MachineSounds.Cue.Jackpot);
            while (free > 0)
            {
                Caption();
                Changed();
                yield return new WaitForSeconds(wins.Count > 0 ? 1.5f : .5f);
                wins.Clear();
                yield return Roll(Game.Spin(Luck), .7f);
                int won = Game.Score(stops, bet * 100, true, wins);
                gathered += won;
                free += VideoSlot.FreeSpins[Game.Scatters(stops)] - 1;
                if (won > 0) MachineSounds.Play(Sound, MachineSounds.Cue.Payout);
            }
            Caption();
            PrizeCents(bet, gathered);
        }

        internal override void Demo() { if (Taken && Idle && !rolling && isActiveAndEnabled) StartCoroutine(Show()); }
        IEnumerator Show()
        {
            yield return Roll(Game.Spin(Luck));
            Game.Score(stops, Bet, false, wins);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            rolling = false;
            free = 0;
        }
    }

    // ---------- Video poker ----------

    internal sealed class VideoPokerMachine : ScreenMachine
    {
        VideoPoker game;
        readonly RawImage[] cards = new RawImage[5];
        readonly Text[] held = new Text[5];
        readonly Image[] rows = new Image[9];
        readonly Text[] pays = new Text[9];
        readonly bool[] hold = new bool[5];
        static readonly Texture2D[] faces = new Texture2D[52];
        static Texture2D cover;
        bool choosing;
        int row = -1;

        protected override string Action => "Dağıt";
        protected override string GoText => choosing ? "DEĞİŞTİR" : "DAĞIT";
        protected override bool Playable => Idle;
        internal override string Running => choosing ? "[1]–[5] ya da tıkla: kartı tut     [Boşluk] Kalanları değiştir" : "Dağıtılıyor…";

        static Texture2D Face(int id) => faces[id] ? faces[id] : faces[id] = Resources.Load<Texture2D>($"Cards/Faces/k{id:00}");

        protected override void Draw()
        {
            game = new VideoPoker(Luck);
            var s = Screen;
            s.Box(s.Root, 0, 262, W, 76, 0x3a0a12);
            s.Text(s.Root, "VALE VE ÜSTÜ PER KAZANIR", 0, 266, 30, W, 0xffdf9a);
            for (int i = 0; i < 9; i++)
            {
                float y = 200 - i % 5 * 30, x = i < 5 ? -238 : 238;
                rows[i] = s.Box(s.Root, x, y, 450, 28, i % 2 == 0 ? 0x101a30 : 0x0c1426, 4);
                s.Text(rows[i].transform, VideoPoker.Table[i].name, -105, 0, 19, 230, 0xdfe6f4, TextAnchor.MiddleLeft);
                pays[i] = s.Text(rows[i].transform, "", 140, 0, 20, 150, 0xffd76a, TextAnchor.MiddleRight);
            }
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                float x = (i - 2) * 182;
                s.Button(null, x, -78, 176, 268, 0x14203a, () => Toggle(k), 20, 0xffffff, () => choosing);
                cards[i] = s.Picture(s.Root, null, x, -66, 162, 228);
                held[i] = s.Text(s.Root, "", x, -194, 21, 170, 0x7ff0a8);
                Back(i);
            }
        }

        void Back(int i)
        {
            if (!cover)
            {
                // Kart arkası: bordo zemin, altın baklava.
                cover = StreetKit.Tex(128, (x, y) =>
                {
                    int e = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y));
                    if (e < 6) return new Color(.95f, .92f, .84f);
                    bool line = (x + y) % 16 < 2 || (x - y + 256) % 16 < 2;
                    return line ? new Color(.82f, .62f, .26f) : new Color(.42f, .04f, .08f);
                });
            }
            cards[i].texture = cover;
        }

        void Toggle(int i)
        {
            if (!choosing) return;
            hold[i] = !hold[i];
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Refresh();
        }

        protected override void Refresh()
        {
            for (int i = 0; i < 5; i++) held[i].text = choosing ? hold[i] ? "TUTULUYOR" : (i + 1).ToString() : "";
            for (int i = 0; i < 9; i++)
            {
                pays[i].text = Num((long)Bet * VideoPoker.Table[i].pay);
                rows[i].color = i == row ? new Color(.72f, .46f, .08f) : i % 2 == 0 ? new Color(.063f, .10f, .19f) : new Color(.047f, .078f, .15f);
            }
        }

        protected override void Go()
        {
            if (Idle) TryPlay();
            else if (choosing) choosing = false;
        }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (!choosing) return;
            Key[] top = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 }, pad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };
            for (int i = 0; i < 5; i++) if (keys[top[i]].wasPressedThisFrame || keys[pad[i]].wasPressedThisFrame) Toggle(i);
            if (keys.spaceKey.wasPressedThisFrame) choosing = false;
        }

        protected override IEnumerator Round(int bet)
        {
            row = -1;
            for (int i = 0; i < 5; i++) { Back(i); hold[i] = false; }
            game.Deal();
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForSeconds(.13f);
                cards[i].texture = Face(game.Hand[i]);
                MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            }
            row = VideoPoker.Row(game.Hand);
            choosing = true;
            Changed();
            while (choosing) yield return null;
            Changed();
            for (int i = 0; i < 5; i++) if (!hold[i]) Back(i);
            row = game.Draw(hold);
            for (int i = 0; i < 5; i++)
            {
                if (hold[i]) continue;
                yield return new WaitForSeconds(.16f);
                cards[i].texture = Face(game.Hand[i]);
                MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            }
            int prize = row < 0 ? 0 : bet * VideoPoker.Table[row].pay;
            Prize(bet, prize, row < 0 ? null : $"{VideoPoker.Table[row].name}: {Interface.Cash(prize)}");
        }

        /// <summary>Denemeler için: tutulacakları önerilen gibi seçip değiştirir.</summary>
        internal void PlayAdvice()
        {
            if (!choosing) return;
            VideoPoker.Advice(game.Hand).CopyTo(hold, 0);
            choosing = false;
        }

        internal override void Demo() { if (Taken && Idle && isActiveAndEnabled) StartCoroutine(Show()); }
        IEnumerator Show()
        {
            game.Deal();
            for (int i = 0; i < 5; i++) { cards[i].texture = Face(game.Hand[i]); yield return new WaitForSeconds(.12f); }
            row = game.Draw(VideoPoker.Advice(game.Hand));
            yield return new WaitForSeconds(1.4f);
            for (int i = 0; i < 5; i++) cards[i].texture = Face(game.Hand[i]);
            Refresh();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            choosing = false;
        }
    }

    // ---------- Keno ----------

    internal sealed class KenoMachine : ScreenMachine
    {
        readonly HashSet<int> picks = new();
        readonly HashSet<int> drawn = new();
        readonly Image[] cells = new Image[81];
        readonly Text[] numbers = new Text[81];
        readonly Text[] table = new Text[9];
        Text count;

        protected override string Action => "Çek";
        internal override string Keys => "Sayıya bakıp tıkla     [R] Rastgele     [Boşluk] Çek     [←] [→] Bahis     [E] Kalk";
        internal override string Running => "Yirmi top çekiliyor…";

        protected override void Draw()
        {
            var s = Screen;
            for (int n = 1; n <= 80; n++)
            {
                int k = n;
                float x = -446 + (n - 1) % 10 * 66, y = 262 - (n - 1) / 10 * 58;
                cells[n] = s.Button(null, x, y, 62, 54, 0x16324a, () => Pick(k), 24, 0xffffff, () => Idle);
                numbers[n] = s.Text(cells[n].transform, n.ToString(), 0, 0, 25, 60, 0xdcecf8);
            }
            s.Box(s.Root, 332, 60, 270, 460, 0x0d2233, 14);
            count = s.Text(s.Root, "", 332, 262, 22, 260, 0x8fe3ff);
            for (int i = 0; i < 9; i++) table[i] = s.Text(s.Root, "", 332, 218 - i * 32, 21, 230, 0xe8f2fa);
            s.Button("RASTGELE", 332, -86, 236, 50, 0x1f6d8c, Quick, 22, 0xffffff, () => Idle);
            s.Button("TEMİZLE", 332, -144, 236, 50, 0x5a2a34, Clear, 22, 0xffffff, () => Idle);
        }

        void Pick(int n)
        {
            if (!Idle) return;
            Fresh();
            if (!picks.Remove(n) && picks.Count < Keno.MostPicks) picks.Add(n);
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        internal void Quick()
        {
            if (!Idle) return;
            Fresh();
            int want = picks.Count == 0 ? 6 : picks.Count;
            picks.Clear();
            while (picks.Count < want) picks.Add(Luck.Next(1, 81));
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        void Clear()
        {
            Fresh();
            picks.Clear();
            Changed();
        }

        void Fresh()
        {
            drawn.Clear();
            Won = false;
        }

        protected override bool Extra(Keyboard keys)
        {
            if (!keys.rKey.wasPressedThisFrame) return false;
            Quick();
            return true;
        }

        protected override bool Ready(out string why)
        {
            why = picks.Count > 0 ? null : "Önce 1 ile 8 arası sayı seç";
            return why == null;
        }

        protected override void Refresh()
        {
            int hits = 0;
            for (int n = 1; n <= 80; n++)
            {
                bool mine = picks.Contains(n), out_ = drawn.Contains(n);
                if (mine && out_) hits++;
                Screen.Tint(cells[n], mine && out_ ? 0x2fae5a : mine ? 0xe0a021 : out_ ? 0x4a6f8c : 0x16324a);
                numbers[n].color = mine ? new Color(.05f, .07f, .1f) : new Color(.86f, .93f, .97f);
            }
            count.text = picks.Count == 0 ? "SAYI SEÇ (en çok 8)" : drawn.Count > 0 ? $"{picks.Count} seçili  ·  {hits} tuttu" : $"{picks.Count} sayı seçili";
            for (int i = 0, line = 0; i < 9; i++)
            {
                table[i].text = "";
                if (picks.Count == 0 || i > picks.Count || Keno.Pay[picks.Count - 1][i] == 0) continue;
                table[line].text = $"{i} tutan   {Coin(Keno.Prize(picks.Count, i, Bet * 100))}";
                table[line].color = drawn.Count == Keno.Drawn && hits == i ? new Color(.5f, .95f, .62f) : new Color(.91f, .95f, .98f);
                line++;
            }
        }

        protected override IEnumerator Round(int bet)
        {
            drawn.Clear();
            Changed();
            var balls = Keno.Draw(Luck);
            foreach (int b in balls)
            {
                drawn.Add(b);
                MachineSounds.Play(Sound, picks.Contains(b) ? MachineSounds.Cue.Coin : MachineSounds.Cue.Click, .22f);
                Refresh();
                yield return new WaitForSeconds(.14f);
            }
            int hits = Keno.Hits(picks, balls);
            long prize = Keno.Prize(picks.Count, hits, bet * 100);
            PrizeCents(bet, prize, prize > 0 ? $"{hits} sayı tuttu: {Interface.Coins(prize)}" : $"{hits} sayı tuttu, bu kez olmadı");
        }
    }

    // ---------- Tombala ----------

    internal sealed class TombalaCabinet : ScreenMachine
    {
        int[] card, balls;
        int called;
        readonly Image[] cells = new Image[27];
        readonly Text[] numbers = new Text[27];
        readonly Text[] last = new Text[6];
        readonly Text[] table = new Text[3];
        Text count;
        bool hurry;

        protected override string Action => "Torbayı çek";
        protected override string GoText => Idle ? "ÇEK" : "HIZLI";
        internal override string Keys => "[Boşluk] Torbayı çek     [R] Kartı değiştir     [←] [→] Bahis     [E] Kalk";
        internal override string Running => "Sayılar çekiliyor…     [Boşluk] Hızlandır";
        static readonly string[] Names = { "Birinci çinko", "İkinci çinko", "TOMBALA" };

        protected override void Draw()
        {
            card = TombalaMachine.Card(Luck);
            var s = Screen;
            s.Box(s.Root, 0, 262, W, 76, 0x5a2208);
            count = s.Text(s.Root, "", -330, 262, 26, 260, 0xffe2b0);
            for (int i = 0; i < 6; i++)
            {
                s.Gem(s.Root, 15, -120 + i * 92, 262, 70);
                last[i] = s.Text(s.Root, "", -120 + i * 92, 262, 27, 70, 0x1a1208);
            }
            s.Box(s.Root, 0, 62, 906, 300, 0xf1e6c8, 14);
            for (int i = 0; i < 27; i++)
            {
                float x = (i % 9 - 4) * 98, y = 62 + (1 - i / 9) * 94;
                cells[i] = s.Box(s.Root, x, y, 92, 88, 0xffffff, 8);
                numbers[i] = s.Text(s.Root, "", x, y, 40, 90, 0x1d1a16);
            }
            for (int i = 0; i < 3; i++) table[i] = s.Text(s.Root, "", (i - 1) * 300, -132, 23, 290, 0xffe2b0);
            s.Button("YENİ KART", 0, -190, 210, 44, 0x9a4a12, Fresh, 21, 0xffffff, () => Idle);
        }

        internal void Fresh()
        {
            if (!Idle) return;
            card = TombalaMachine.Card(Luck);
            called = 0;
            Won = false;
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        protected override bool Extra(Keyboard keys)
        {
            if (!keys.rKey.wasPressedThisFrame) return false;
            Fresh();
            return true;
        }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (keys.spaceKey.wasPressedThisFrame) hurry = true;
        }
        protected override void Go() { if (Idle) TryPlay(); else hurry = true; }

        protected override void Refresh()
        {
            int rows = balls == null ? 0 : TombalaMachine.FullRows(card, balls, called);
            for (int i = 0; i < 27; i++)
            {
                int n = card[i];
                bool hit = n > 0 && balls != null && System.Array.IndexOf(balls, n, 0, called) >= 0;
                cells[i].color = n == 0 ? new Color(.80f, .42f, .16f, .55f) : hit ? new Color(.18f, .62f, .32f) : Color.white;
                numbers[i].text = n == 0 ? "" : n.ToString();
                numbers[i].color = hit ? Color.white : new Color(.11f, .1f, .09f);
            }
            count.text = called == 0 ? $"{TombalaMachine.Drawn} sayı çekilir" : $"{called}. sayı";
            for (int i = 0; i < 6; i++) last[i].text = balls != null && called - 1 - i >= 0 ? balls[called - 1 - i].ToString() : "";
            for (int i = 0; i < 3; i++)
            {
                table[i].text = $"{Names[i]}  {Coin(TombalaMachine.Prize(i + 1, Bet * 100))}";
                table[i].color = rows == i + 1 ? new Color(.5f, .95f, .62f) : new Color(1, .89f, .69f);
            }
        }

        protected override IEnumerator Round(int bet)
        {
            balls = TombalaMachine.Draw(Luck);
            hurry = false;
            int rows = 0;
            for (called = 1; called <= balls.Length; called++)
            {
                int full = TombalaMachine.FullRows(card, balls, called);
                bool mine = System.Array.IndexOf(card, balls[called - 1]) >= 0;
                MachineSounds.Play(Sound, full > rows ? MachineSounds.Cue.Payout : mine ? MachineSounds.Cue.Coin : MachineSounds.Cue.Click, mine ? .24f : .14f);
                Refresh();
                yield return new WaitForSeconds(full > rows ? .7f : hurry ? .035f : mine ? .24f : .14f);
                rows = full;
            }
            called = balls.Length;
            int prize = TombalaMachine.Prize(rows, bet * 100);
            PrizeCents(bet, prize, rows == 0 ? null : $"{Names[rows - 1]}: {Interface.Coins(prize)}");
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            called = 0;
            balls = null;
        }
    }

    // ---------- Kazı kazan ----------

    internal sealed class ScratchMachine : ScreenMachine
    {
        int[] ticket;
        int bet;
        readonly bool[] open = new bool[9];
        readonly Image[] foil = new Image[9];
        readonly Image[] spot = new Image[9];
        readonly Text[] prizes = new Text[9];
        Text title;

        protected override string Action => "Bilet al";
        protected override string GoText => Idle ? "BİLET AL" : "HEPSİNİ KAZI";
        internal override string Running => "Göze bakıp tıkla: kazı     [Boşluk] Hepsini kazı";

        protected override void Draw()
        {
            var s = Screen;
            s.Box(s.Root, 0, 262, W, 76, 0x4a0f52);
            title = s.Text(s.Root, "", 0, 264, 28, W, 0xffe0ff);
            s.Box(s.Root, -120, 0, 700, 436, 0xd9b04a, 22);
            s.Box(s.Root, -120, 0, 684, 420, 0x6a1a74, 18);
            for (int i = 0; i < 9; i++)
            {
                int k = i;
                float x = -120 + (i % 3 - 1) * 222, y = (1 - i / 3) * 136;
                spot[i] = s.Box(s.Root, x, y, 210, 124, 0xfaf0d6, 12);
                prizes[i] = s.Text(s.Root, "", x, y, 34, 206, 0x4a1050);
                foil[i] = s.Button("?", x, y, 210, 124, 0xb7bcc6, () => Open(k), 52, 0x7b828f, () => !Idle);
            }
            s.Gem(s.Root, 11, 356, 130, 170);
            s.Text(s.Root, "Aynı ödülden", 356, 10, 23, 220, 0xffe0ff);
            s.Text(s.Root, "ÜÇ TANE", 356, -26, 33, 220, 0xffd76a);
            s.Text(s.Root, "bul, kazan", 356, -62, 23, 220, 0xffe0ff);
        }

        void Open(int i)
        {
            if (Idle || open[i]) return;
            open[i] = true;
            MachineSounds.Play(Sound, MachineSounds.Cue.Click, .4f);
            Refresh();
        }

        internal void Scrape() { for (int i = 0; i < 9; i++) Open(i); }

        protected override void Go()
        {
            if (Idle) TryPlay();
            else Scrape();
        }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (keys.spaceKey.wasPressedThisFrame) Go();
        }

        protected override void Refresh()
        {
            int win = ticket != null && System.Array.TrueForAll(open, o => o) ? ScratchCard.Won(ticket) : 0;
            for (int i = 0; i < 9; i++)
            {
                bool shut = ticket == null || !open[i];
                if (foil[i].gameObject.activeSelf != shut) foil[i].gameObject.SetActive(shut);
                prizes[i].text = shut ? "" : Num((long)ticket[i] * bet);
                spot[i].color = win > 0 && ticket[i] == win ? new Color(.55f, .92f, .6f) : new Color(.98f, .94f, .84f);
            }
            title.text = $"En büyük ödül {Num((long)Bet * 500)}";
        }

        protected override IEnumerator Round(int stake)
        {
            bet = stake;
            ticket = ScratchCard.Ticket(Luck);
            for (int i = 0; i < 9; i++) open[i] = false;
            Changed();
            // Kazınmadan bırakılan bilet yirmi saniye sonra kendiliğinden açılır; kazancı yanmaz.
            for (float t = 0; !System.Array.TrueForAll(open, o => o); t += Time.deltaTime)
            {
                if (t > 20) Scrape();
                yield return null;
            }
            yield return new WaitForSeconds(.35f);
            Prize(stake, ScratchCard.Won(ticket) * stake);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ticket = null;
        }
    }
}
