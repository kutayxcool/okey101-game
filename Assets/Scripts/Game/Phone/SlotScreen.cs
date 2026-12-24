using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Bütün slotların ortak ekranı. Patlamalı oyunlarda simgeler düşer, çizgili oyunlarda makaralar döner. SlotRound'un kareleri
    /// sırayla canlanır; ekran hiçbir sonucu kendisi hesaplamaz.
    /// </summary>
    internal sealed partial class SlotScreen : MobileGame
    {
        sealed class Piece
        {
            internal int Symbol, Value, Cell;
            internal Vector2 At, To;
            internal float Side, Scale = 1, Alpha = 1, Dim = 1, Turn, Glow, Grey, Shine, Flash;
            internal float Since = -1, Power;               // yere değeli geçen süre: ezilip toparlanma
            internal bool Spent;                            // değeri ödendi, sonraki dönüşte yerinde kalmaz
        }

        // Dönen makaranın şeridi: i = 0 en alt sıra; eski simgeler, rastgeleler ve en sonda yeni dizilim.
        sealed class Tape
        {
            internal readonly List<(int symbol, int value)> Old = new();
            internal float P, V, Bump = -1, Wind;
            internal int Land = -1;
            internal bool Done, Hot;
        }

        SlotGame G;
        SlotLook look;
        string accent;
        bool tumbles, gold;
        RectTransform board, over;
        QuadSheet tiles, halo, art, glow, marks, lines;
        float bw, bh, cw, ch;
        Piece[] grid = Array.Empty<Piece>();
        readonly List<Piece> loose = new(), held = new();
        Tape[] tapes;
        int[] heights, spots, strip;
        SlotRound round;
        long roundPay;                                     // ekranda sayılan kazanç, bahsin yüzde biri
        bool running, turbo, ante, free, stopAtBonus = true;
        int auto;
        List<SlotWin> cycle;
        float cycleAt;

        internal override bool Busy => running;
        protected override float Pace => (Rush ? 4 : 1) * (turbo ? 1.9f : 1) * chain;
        float chain = 1;                                   // uzayan patlama zinciri hızlanır
        protected override float Calm => free ? 1.9f : 1;

        protected override void Build()
        {
            G = SlotLibrary.Get(Id);
            look = SlotLook.Of(Id);
            accent = look.Accent;
            tumbles = G is AnywhereSlot or ClusterSlot or WaysSlot or WildCluster or TikiSlot or LadderSlot or JewelSlot or CakeSlot or RaccoonSlot;
            gold = G is GoldSlot or PotSlot;
            if (G is TomeSlot) blocks = new bool[G.Cells];
            if (G is GemsSlot gems) (side, gap) = (gems.Side, 30);
            turbo = PlayerPrefs.GetInt("okey_mobil_hizli", 0) == 1;
            const float left = 310, right = 236, foot = 76;
            float under = G is GiftSlot || Gauged(G) ? 66 : 0; // makaraların altındaki çarpan kutularının ya da basamakların yeri
            float roomW = W - left - right - 40 - gap, roomH = H - foot - 40 - under;
            if (G is WaysSlot or CakeSlot) { cw = Mathf.Min(156, roomW / G.Reels); bh = roomH; ch = bh / G.Rows; }
            else { cw = ch = Mathf.Min(G.Rows == 3 ? 196 : G.Rows == 4 ? 186 : 150, roomW / G.Reels, roomH / G.Rows); bh = ch * G.Rows; }
            bw = cw * G.Reels + gap;

            mood = ScreenKit.Pic(Root, "isin", 0, 0, W * 1.3f, W * 1.3f);
            mood.material = ScreenKit.Glow;
            mood.color = Color.clear;
            BuildBoard(new Vector2((left - right) / 2, (foot + under) / 2));
            BuildChips();
            BuildGauge();
            BuildSides(left, right, foot);
            over = ScreenKit.Node(Root, 0, 0, 0, 0, "Üst");
            bolts = Bolts.On(over);
            Sparks = Sparks.On(Root);
            Sparks.Arrived = Paid;

            // Açılışta son dizilim yerine kazançsız bir tur gösterilir.
            strip = new int[64];
            for (int i = 0; i < strip.Length; i++) strip[i] = UnityEngine.Random.Range(0, G.Regular);
            SlotRound first;
            int tries = 0;
            do first = G.Play(Luck); while ((first.Pay > 0 || first.Feature) && ++tries < 60);
            Place(first.Spins[0].Frames[0]);
            Refresh();
        }

        // ---------- Yerleşim ----------

        int Rows(int c) => heights == null ? G.Rows : heights[c];
        float CellH(int c) => bh / Rows(c);
        Vector2 Spot(int cell)
        {
            int c = cell / G.Rows, row = cell % G.Rows;
            return new Vector2(ColX(c), bh / 2 - (row + .5f) * CellH(c));
        }

        Piece Make(SlotFrame f, int cell) => New(cell, f.Grid[cell], ValueOf(f, cell));
        Piece New(int cell, int symbol, int value)
        {
            var at = Spot(cell);
            return new Piece { Symbol = symbol, Value = value, Cell = cell, At = at, To = at, Side = Mathf.Min(cw, CellH(cell / G.Rows)) * .95f };
        }
        int ValueOf(SlotFrame f, int cell) => veiled != null && veiled[cell] ? 0 : f.Value?[cell] ?? 0;

        void Place(SlotFrame f)
        {
            heights = f.Heights;
            spots = f.Spots;
            grid = new Piece[G.Cells];
            for (int i = 0; i < grid.Length; i++) if (f.Grid[i] >= 0) grid[i] = Make(f, i);
            if (G is RabbitSlot or GiantSlot) Seat(f);
        }

        Vector2 World(Vector2 at) => at * board.localScale.x + board.anchoredPosition;

        // ---------- Çizim ----------

        void LateUpdate()
        {
            Live();
            Draw();
        }

        void Draw()
        {
            art.Begin();
            marks.Begin();
            glow.Begin();
            halo.Begin();
            tiles.Begin();
            var tone = ScreenKit.Hex(accent);
            float now = Time.unscaledTime;
            if (blocks != null) Array.Clear(blocks, 0, blocks.Length);
            if (vaults > 0) Vaults();
            if (spots != null)
                for (int i = 0; i < spots.Length; i++)
                {
                    if (spots[i] == 0) continue;
                    var at = Spot(i);
                    float heat = Mathf.Clamp01(Mathf.Log(spots[i] + 1, 2) / 7);
                    var c = Color.Lerp(tone, new Color(1, .82f, .2f), heat);
                    c.a = spots[i] == 1 ? .28f : .56f + .10f * Mathf.Sin(now * 3 + i);
                    if (G is RaccoonSlot) c = new Color(1, .80f, .22f, .50f + .10f * Mathf.Sin(now * 3 + i)); // altın kare
                    tiles.Add(at.x, at.y, cw - 4, ch - 4, new Vector4(0, 0, 1, 1), c);
                    if (spots[i] < 2) continue;
                    c.a = .10f + .22f * heat;
                    glow.Add(at.x, at.y, cw * 1.7f, ch * 1.7f, QuadSheet.Cell(0, 4, 4), c);
                }
            if (gold && free)
                for (int i = 0; i < G.Cells; i++) { var at = Spot(i); tiles.Add(at.x, at.y, cw - 12, ch - 12, new Vector4(0, 0, 1, 1), new Color(0, 0, 0, .34f)); }
            if (hotColumn >= 0)
            {
                // Beklenen makaranın arkası yanar, önünden kıvılcım akar.
                float x = ColX(hotColumn), beat = .5f + .5f * Mathf.Sin(now * 15);
                var fire = Color.Lerp(tone, ScreenKit.Hex("FFB03A"), .55f);
                fire.a = .30f + .25f * beat;
                glow.Add(x, 0, cw * 2.4f, bh * 1.5f, QuadSheet.Cell(3, 4, 4), fire);
                glow.Add(x, 0, cw * 1.6f, bh * 1.3f, QuadSheet.Cell(0, 4, 4), fire);
            }
            foreach (var p in loose) Draw(p);
            for (int i = 0; i < grid.Length; i++)
            {
                var p = grid[i];
                if (p == null || tapes != null && !tapes[i / G.Rows].Done || G.Lock >= 0 && p.Symbol == G.Lock) continue;
                if (blocks != null && Block(i) || giant >= 0 && Middle(i / G.Rows) || Veiled(i)) continue;
                Draw(p);
            }
            if (giant >= 0 && (tapes == null || tapes[GiantFrom].Done)) Giant();
            if (tapes != null) for (int c = 0; c < tapes.Length; c++) if (!tapes[c].Done) Draw(tapes[c], c);
            Bosses();
            if (trail.Count > 0) Snake();
            // Kapaklar en üstte durur: yeni simgeler arkalarından iner.
            if (G.Lock >= 0) foreach (var p in grid) if (p != null && p.Symbol == G.Lock) Draw(p);
            if (G is GiftSlot or RivalSlot or ThroneSlot) Towers();
            foreach (var p in held) Draw(p);
            DrawShards();
            if (spots != null)
                for (int i = 0; i < spots.Length; i++)
                    if (spots[i] >= 2) { var at = Spot(i); Digits.Draw(marks, "x" + spots[i], at.x + cw * .46f, at.y + ch * .32f, ch * .19f, Color.white, 1); }
            art.End();
            marks.End();
            glow.End();
            halo.End();
            tiles.End();
            PaintLines();
        }

        void Draw(Piece p)
        {
            if (Tall(p.Symbol)) { Slab(p.Symbol, p.Value, p.At, p.Dim * (1 - .5f * hot), p.Alpha, new Vector4(0, p.Shine > 0 ? p.Shine : Sweep(p.Cell), p.Flash, p.Grey), p.Glow); return; }
            if (Lid(p.Symbol)) { Symbol(p.Symbol, p.At.x, p.At.y, cw * p.Scale, (ch + .8f) * p.Scale, p.Dim * (1 - .5f * hot), p.Alpha, p.Turn, new Vector4(0, Sweep(p.Cell), p.Flash, p.Grey)); return; }
            var (sx, sy) = Squash(p);
            float s = p.Side * p.Scale, w = s * sx, h = s * sy, y = p.At.y - s * (1 - sy) * .5f, now = Time.unscaledTime;
            bool key = p.Symbol >= 0 && (p.Symbol == G.Scatter || p.Symbol == G.Wild || p.Symbol == G.Special);
            if (p.Glow > 0)
            {
                var c = Color.Lerp(Tint(p), Color.white, .35f);
                c.a = p.Glow;
                glow.Add(p.At.x, p.At.y, p.Side * 1.75f, p.Side * 1.75f, QuadSheet.Cell(0, 4, 4), c);
                c.a = p.Glow * .8f;
                halo.Add(p.At.x, p.At.y, p.Side * 1.9f, p.Side * 1.9f, new Vector4(0, 0, 1, 1), c, now * .9f + p.Cell);
            }
            else if (key && !running)
            {
                // Özel simgeler beklerken de hafifçe nefes alır.
                var c = Tint(p);
                c.a = .20f + .14f * Mathf.Sin(now * 2.6f + p.Cell);
                glow.Add(p.At.x, p.At.y, p.Side * 1.5f, p.Side * 1.5f, QuadSheet.Cell(0, 4, 4), c);
                float puff = 1 + .025f * Mathf.Sin(now * 2.6f + p.Cell);
                w *= puff;
                h *= puff;
            }
            // Gerilimde beklenen simge dışındakiler kararır.
            float dim = p.Dim * (1 - .5f * hot * (p.Symbol == (gold ? G.Special : G.Scatter) ? 0 : 1));
            float shine = p.Shine > 0 ? p.Shine : Sweep(p.Cell);
            Symbol(look.Face(p.Symbol, p.Value), p.At.x, y, w, h, dim, p.Alpha, p.Turn, new Vector4(0, shine, p.Flash, p.Grey));
            if (Written(p.Symbol, p.Value)) Mark(p.Symbol, p.Value, new Vector2(p.At.x, y), s, p.Alpha * Mathf.Lerp(.5f, 1, dim));
        }

        /// <summary>Boydan boya joker olan makarada çarpan her hücrede değil, ortada bir kez yazar.</summary>
        bool Written(int symbol, int value) => G.Shows(symbol, value) && !(symbol == G.Wild && G is GiftSlot or RivalSlot or ThroneSlot);

        void Towers()
        {
            for (int c = 0; c < G.Reels; c++)
            {
                if (tapes != null && !tapes[c].Done) continue;
                Piece first = null, last = null;
                int most = 0;
                for (int r = 0; r < G.Rows; r++)
                {
                    var p = c * G.Rows + r < grid.Length ? grid[c * G.Rows + r] : null;
                    if (p == null || p.Symbol != G.Wild || p.Value < 2) continue;
                    first ??= p;
                    last = p;
                    most = p.Value;
                }
                if (first == null) continue;
                float size = cw * (most >= 100 ? .36f : .44f) * Mathf.Min(1, last.Scale);
                Digits.Draw(marks, "x" + most, first.At.x, (first.At.y + last.At.y) / 2, size, new Color(1, 1, 1, Mathf.Lerp(.6f, 1, first.Dim)));
            }
        }

        // İkiye iki yan yana duran jokerler tek dev joker olarak görünür (Delilik Kitabı).
        bool[] blocks;
        bool Block(int i)
        {
            if (blocks[i]) return true;
            var p = grid[i];
            if (p.Symbol != G.Wild || i % G.Rows == G.Rows - 1 || i / G.Rows == G.Reels - 1) return false;
            int[] four = { i, i + 1, i + G.Rows, i + G.Rows + 1 };
            foreach (int k in four) if (grid[k] is not { } q || q.Symbol != G.Wild || blocks[k] || (q.At - q.To).sqrMagnitude > 1 || Mathf.Abs(q.Scale - p.Scale) > .02f) return false;
            foreach (int k in four) blocks[k] = true;
            var (at, side) = (p.At, p.Side);
            p.At = (p.At + grid[four[3]].At) / 2;
            p.Side = cw * 1.96f;
            Draw(p);
            (p.At, p.Side) = (at, side);
            return true;
        }

        internal static int AtlasRows(Texture t) => Mathf.RoundToInt(t.height * 4f / t.width);

        Color Tint(Piece p) => look.Tint(p.Symbol, p.Value);
        bool Tall(int symbol) => look.Tall && symbol == look.Stepped;
        /// <summary>Değeri paraya çevrilen parça: sikke, bütün değerleri toplayan ejder, yonca küpleri, altıpatların vurduğu paralar.</summary>
        bool Coin(int symbol) => symbol >= 0 && (G is OutlawSlot o ? symbol >= o.FirstCoin : G is TrainSlot ? symbol >= G.Special : G is RaccoonSlot ? symbol is RaccoonSlot.Coin or RaccoonSlot.Pot : symbol == G.Special || G is GoldSlot g && symbol == g.Boss || G is PotSlot p && p.Pot(symbol));
        /// <summary>Yeniden dönerken yerinde kalan simge.</summary>
        bool Sticks(int symbol) => gold ? Coin(symbol) : G.Stays(symbol);
        bool Held(Piece p, SlotFrame f) => p != null && !p.Spent && Sticks(p.Symbol) && f.Grid[p.Cell] == p.Symbol && (f.Value == null || f.Value[p.Cell] > 0);
        int Grand => G is GoldSlot g ? g.Grand : G is PotSlot p ? p.Grand : 0;

        // Dev simgenin bir dilimi: hücreyi boşluksuz doldurur, komşu dilimlerle tek resim olur.
        void Slab(int symbol, int value, Vector2 at, float dim, float alpha, Vector4 fx, float lit)
        {
            if (lit > 0)
            {
                var c = Color.Lerp(look.Tint(symbol, value), Color.white, .3f);
                c.a = lit * .7f;
                glow.Add(at.x, at.y, cw * 1.6f, ch * 1.6f, QuadSheet.Cell(0, 4, 4), c);
            }
            var uv = QuadSheet.Cell(look.Face(symbol, value), 4, AtlasRows(art.mainTexture));
            float edge = .5f / art.mainTexture.height;
            uv.y += edge;
            uv.w -= edge;
            art.Add(at.x, at.y, cw, ch + .8f, uv, new Color(dim, dim, dim, alpha), 0, fx);
        }

        void Symbol(int symbol, float x, float y, float w, float h, float dim, float alpha, float turn, Vector4 fx)
        {
            if (symbol < 0) return;
            var uv = QuadSheet.Cell(symbol, 4, AtlasRows(art.mainTexture));
            // Tahtaya düşen gölge simgeyi zeminden ayırır.
            art.Add(x + w * .035f, y - h * .055f, w * 1.03f, h * 1.03f, uv, new Color(0, 0, 0, .34f * alpha), turn, new Vector4(fx.x, 0, 0, 0));
            art.Add(x, y, w, h, uv, new Color(dim, dim, dim, alpha), turn, fx);
        }

        void Mark(int symbol, int value, Vector2 at, float s, float alpha)
        {
            string text = G is OutlawSlot && symbol == G.Special ? value.ToString() : G is RaccoonSlot && symbol == RaccoonSlot.Clover ? "x" + value : value + "x"; // altıpatların kurşunu, yoncanın katı
            float size = s * (text.Length > 4 ? .20f : .25f);
            // Ortası boş bırakılan simgelerde (ay, çarpan taşı, dilek küresi) sayı tam ortada durur.
            float down = look.Centred ? 0 : Coin(symbol) ? .22f : .30f;
            Digits.Draw(marks, text, at.x, at.y - s * down, size * (look.Centred ? 1.2f : 1), new Color(1, 1, 1, alpha));
        }

        void Draw(Tape t, int c)
        {
            // Bulanıklık bir karede alınan yol kadardır.
            float x = ColX(c), wide = Mathf.Min(cw, ch) * .95f, blur = Mathf.Min(.62f, t.V / ch * .021f);
            int from = Mathf.FloorToInt(t.P / ch) - 1;
            bool big = Middle(c) && (giant >= 0 || oldGiant >= 0);
            if (big && c == GiantFrom) GiantTape(t, blur);
            for (int i = Mathf.Max(0, from); i <= from + G.Rows + 2; i++)
            {
                if (big && (i < G.Rows ? oldGiant >= 0 : giant >= 0)) continue;
                (int symbol, int value) = i < t.Old.Count ? t.Old[i] : t.Land >= 0 && i >= t.Land ? Landing(c, i - t.Land)
                    : gold && free ? (strip[(i * 7 + c * 13) & 63] == 0 ? G.Special : -1, 0) : c == side ? (G.Special, StripValue(i)) : (strip[(i * 5 + c * 17) & 63], 0);
                if (symbol < 0) continue;
                float y = -bh / 2 + (i + .5f) * ch - t.P;
                if (y < -bh / 2 - ch || y > bh / 2 + ch) continue;
                var fx = new Vector4(blur, 0, t.Hot ? .10f * blur : 0, 0);
                if (Tall(symbol)) { Slab(symbol, value, new Vector2(x, y), 1, 1, fx, 0); continue; }
                if (Lid(symbol)) { Symbol(symbol, x, y, cw, ch + .8f, 1, 1, 0, fx); continue; }
                Symbol(look.Face(symbol, value), x, y, wide, wide, 1, 1, 0, fx);
                if (blur < .15f && Written(symbol, value)) Mark(symbol, value, new Vector2(x, y), wide, 1);
            }
        }

        SlotFrame landing;
        (int, int) Landing(int c, int i)
        {
            if (i >= G.Rows) return (strip[(i * 3 + c) & 63], 0);
            int cell = c * G.Rows + G.Rows - 1 - i;
            foreach (var p in held) if (p.Cell == cell) return (-1, 0); // yerinde duran parça kendi çizilir
            if (Veiled(cell)) return (-1, 0);              // dev simgenin yeri boş gelir
            return (landing.Grid[cell], ValueOf(landing, cell));
        }

        // ---------- Dönüş ----------

        internal override void Hit()
        {
            if (App.Popped) return;
            if (running) { Rush = true; return; }
            StartCoroutine(Loop(BuyKind.None));
        }

        /// <summary>Yalnız denemede (MobileShots) doludur: aranan olayı taşıyan tur gelene kadar çevrilir.</summary>
        internal Func<SlotRound, bool> Wanted;

        /// <summary>Geliştirici denemesi: bir tur başlatır.</summary>
        internal void Try(BuyKind buy) { if (!running) StartCoroutine(Loop(buy)); }

        internal override bool Halt()
        {
            if (auto == 0) return false;
            auto = 0;
            Refresh();
            return true;
        }

        internal override void Shut()
        {
            auto = 0;
            Hidden = 0;
            if (!asking) return;
            // Paket seçilmeden çıkıldı: tur ilk paketle biter, kazancı hesaba geçer.
            asking = false;
            Wallet.Settle(0);
            App.Touch();
        }

        IEnumerator Loop(BuyKind buy)
        {
            if (running) yield break;
            while (true)
            {
                bool ok = false;
                yield return Run(buy == BuyKind.None && ante ? BuyKind.Ante : buy, () => ok = true);
                if (!ok || buy >= BuyKind.Free || auto <= 0) { auto = ok ? auto : 0; break; }
                if (--auto == 0 || round.Feature && stopAtBonus) { auto = 0; break; }
                Refresh();
                yield return Wait(turbo ? .12f : .4f);
                if (auto == 0) break;
            }
            Refresh();
        }

        IEnumerator Run(BuyKind buy, Action done)
        {
            long cost = SlotGame.Cost(buy, Bet);
            if (!Take(cost, Bet)) yield break;
            running = true;
            Rush = false;
            StopCycle();
            badge.gameObject.SetActive(false);
            DoubleOffer(0);
            ulong seed;
            for (int n = 0; ; n++) { seed = Luck.Seed(); if (Wanted == null || n > 20000 || Wanted(G.Play(new Luck(seed), buy, false, Mathf.Max(0, Preset)))) break; }
            var luck = new Luck(seed);
            round = G.Begin(luck, buy);
            asking = G.Choices > 1 && round.Feature && !round.Capped;
            if (asking)
            {
                // Paketi oyuncu seçecek: tur o zamana kadar hesapta açık bekler.
                Wallet.Hold(Id, Bet, buy, seed);
                App.Touch();
            }
            else
            {
                G.Finish(round, luck, 0);
                Hidden = round.Prize(Bet);
                Wallet.Remember(Id, Bet, buy, seed, round.Pay);
                Give(Hidden, (int)round.Pay);
            }
            yield return Show();
            DoubleOffer(round.Capped ? 0 : round.Prize(Bet));
            var last = round.Spins[^1].Frames;
            if (!tumbles && !gold && auto == 0 && last.Count > 0 && last[^1].Wins.Count > 0) { cycle = last[^1].Wins; cycleStep = -1; cycleAt = 0; }
            Refresh();
            done();
        }

        // Sonucu belli olan turu baştan sona canlandırır.
        IEnumerator Show()
        {
            roundPay = 0;
            ShowWin(0, true);
            Refresh();
            yield return Spin(round.Spins[0]);
            if (asking || round.Spins.Count > 1)
            {
                yield return EnterFree();
                for (int i = 1; i < round.Spins.Count; i++) { Rush = false; yield return Spin(round.Spins[i]); }
                yield return LeaveFree();
            }
            else
            {
                Hidden = 0;
                if (round.Pay is >= 500 and < Big) yield return Cheer(round.Prize(Bet), World(default));
                else yield return Celebrate(round.Prize(Bet), (int)round.Pay, round.Capped);
            }
            Hidden = 0;
            ShowWin(round.Pay, true);
            running = false;
            Rush = false;
        }

        /// <summary>Saklanan bir kazancı kendi bahsiyle yeniden oynatır; hesap değişmez, sayaçlar işlemez.</summary>
        internal void Watch(WinReplay r, SlotRound again) => StartCoroutine(Replay(r, again));

        IEnumerator Replay(WinReplay r, SlotRound again)
        {
            running = true;
            int own = Bet;
            Bet = r.bet;
            RefreshBet();
            Refresh();
            var tag = ScreenKit.Plate(Root, W / 2 - 118, -H / 2 + 128, 188, 44, ScreenKit.Hex("E8304AE8"), 16);
            ScreenKit.Rim(tag.transform, new Color(1, 1, 1, .5f), 16, 2);
            ScreenKit.Txt(tag.transform, "TEKRAR", 0, 0, 180, 40, 23, Color.white, heavy: true);
            yield return Wait(1.2f);                       // açılış perdesi kalksın
            round = again;
            yield return Show();
            Destroy(tag.gameObject);
            Bet = own;
            RefreshBet();
            Refresh();
            App.Say($"Tekrar bitti: {ScreenKit.Coins(r.Prize)}, bahsin {ScreenKit.Times((int)r.pay)}", "FFD873");
        }

        IEnumerator Spin(SlotSpin spin)
        {
            long before = roundPay;
            FreeCount(spin);
            if (gauge) Ready(spin);
            Hunt(spin);
            if (free && G is ManorSlot && round.Choice != ManorSlot.Lady) PackFace(true); // bu ev sahiplerinin çarpanı her dönüşte baştan başlar
            if (spin.Cards != null) { yield return Cards(spin); yield break; }
            for (int i = 0; i < spin.Frames.Count; i++)
            {
                var f = spin.Frames[i];
                chain = tumbles ? Mathf.Min(1.9f, 1 + .1f * Mathf.Max(0, i - 3)) : 1;
                if (i == 0)
                {
                    if (G is RollingSlot) veiled = Array.ConvertAll(f.Value, v => v > 0);
                    yield return tumbles ? Drop(f) : Reel(f);
                    if (f.Size > 0) yield return Descend(f);
                    if (free && G is HiveSlot) yield return Honey(f.Meter);
                    if (f.Acts.Count > 0) yield return Perform(f); // düşen maskeler
                }
                else if (f.Move == FrameMove.Refill)
                {
                    yield return Refill(f, spin.Frames[i - 1]);
                    foreach (var a in f.Acts) if (a.Kind == ActKind.Multiply) { yield return Perform(f); break; }
                }
                else if (G is TrainSlot) { yield return Ride(f, spin); continue; }
                else if (f.Move == FrameMove.Respin && G is WolfSlot) { if (i == 1) yield return Howl(); yield return Chance(f, spin.Frames[i - 1]); }
                else if (f.Move == FrameMove.Respin) { yield return Wait(.25f); yield return Reel(f, true); }
                else if (G is WolfSlot) { yield return Moonrise(spin, f); continue; }
                else if (f.Move == FrameMove.Nudge) yield return G is SharkSlot ? Reel(f, true) : Push(f);
                else if (f.Acts.Count > 0)
                {
                    yield return Perform(f);
                    if (tumbles && G is not CakeSlot && Array.Exists(grid, p => p == null)) yield return Fall(f); else Sync(f);
                }
                else if (tumbles) yield return Fall(f);
                else yield return Morph(f);
                if (gauge) Advance(f, i);
                if (free && G is RaccoonSlot) Tally(Golden());
                if (f.Move == FrameMove.Blast) yield return Blast(f);
                if (f.Factor > 1 && G is WolfSlot) yield return WolfFactor(f.Factor);
                else if (f.Factor > 1 && G is not TomeSlot) Badge(f.Factor, f.Move == FrameMove.Nudge || free && G is WaysSlot { WheelSpins: null } or StarSlot or ClusterSlot or StickSlot or TouchSlot or CakeSlot);
                if (G is PortalSlot) Largest();
                if (dragons.Count > 0) yield return Gather();
                if (f.Wins.Count > 0) yield return f.Pay == 0 && G is StickSlot ? Glue(f) : Wins(f, i);
                if (G is TomeSlot) Book(f.Meter);
            }
            chain = 1;
            yield return Extras(spin, before);
            if (before + spin.Pay != roundPay) ShowWin(before + spin.Pay);
            roundPay = before + spin.Pay;
            if (gauge) yield return Closing(spin);
            if (spin.Added > 0 && !gold && !(free && G is WestSlot && round.Choice == WestSlot.Train)) yield return More(spin.Added);
            Settle();
            if (free) yield return Wait(.28f);
        }

        // Saçılım bir önceki sütunlarda eşiğe yaklaştıysa kalan sütunlar ağırlaşır.
        float[] Tension(SlotFrame f, float each)
        {
            var extra = new float[G.Reels];
            int watch = gold ? G.Special : G.Scatter, seen = 0;
            float sum = 0;
            for (int c = 0; c < G.Reels; c++)
            {
                if (!free && seen >= G.ScatterNeed - 1 && c != side) sum += each;
                extra[c] = sum;
                for (int r = 0; r < G.Rows; r++) if (f.Grid[c * G.Rows + r] == watch) seen++;
            }
            return extra;
        }

        int scatterHeard;
        void Landed(SlotFrame f, int c)
        {
            int watch = gold && !free ? -2 : G.Scatter;
            if (giant >= 0 && Middle(c)) { if (c == GiantFrom) GiantDown(); return; }
            for (int r = 0; r < G.Rows; r++)
            {
                int cell = c * G.Rows + r;
                if (held.Exists(p => p.Cell == cell)) continue; // zaten yerindeydi
                if (f.Grid[cell] == watch && watch >= 0)
                {
                    ScreenSound.Play("sacilim" + Mathf.Min(4, scatterHeard++), .8f);
                    var spot = World(Spot(cell));
                    Sparks.Wave(spot, look.Tint(watch), cw * 1.5f);
                    Sparks.Wave(spot, Color.white, cw * .9f, .35f);
                    Sparks.Twinkle(spot, cw * .5f, Color.white, 8, cw * .4f);
                    Sparks.Spray(spot, Vector2.up, 3.14f, 12, cw * 4.2f, look.Tint(watch), cw * .3f);
                    Kick(-3.5f - scatterHeard * 1.5f);
                    StartCoroutine(Hop(cell));
                }
                else if (Tall(f.Grid[cell]) && (r == 0 || !Tall(f.Grid[cell - 1])))
                {
                    ScreenSound.Play("boynuz", .55f);
                    Kick(-8);
                    Sparks.Flash(World(Spot(cell)), look.Tint(f.Grid[cell]), cw * 2.2f, .5f);
                }
                else if (Rare(f, cell))
                {
                    // Oyunun kendi özel simgesi: küp, kapışma, pinyata, zar, altıpatlar.
                    ScreenSound.Play(G is RollingSlot ? "zar" : G is RivalSlot or ThroneSlot ? "kilic" : G is OutlawSlot ? "doldur" : "davul", .7f);
                    Kick(-6);
                    Sparks.Wave(World(Spot(cell)), look.Tint(f.Grid[cell]), cw * 2, .45f);
                    Sparks.Flash(World(Spot(cell)), look.Tint(f.Grid[cell]), cw * 2, .5f);
                    StartCoroutine(Hop(cell));
                }
                else if (Coin(f.Grid[cell]) && (f.Value?[cell] ?? 0) > 0)
                {
                    ScreenSound.Play("carpan", .5f, 1 + c * .05f);
                    Sparks.Flash(World(Spot(cell)), new Color(1, .85f, .4f, .8f), cw * 1.8f);
                }
            }
        }

        bool Rare(SlotFrame f, int cell)
        {
            int s = f.Grid[cell];
            return G switch
            {
                PotSlot p => p.Pot(s) && f.Value[cell] == 0, RivalSlot or ThroneSlot or OutlawSlot => s == G.Special, ChilliSlot c => s == c.Pinata, GiftSlot g => s == g.Boost, RollingSlot => s == G.Wild && f.Value[cell] > 0, _ => false
            };
        }

        IEnumerator Hop(int cell)
        {
            // Makara yaylanırken simge henüz yerinde değildir.
            for (float w = 0; w < .8f && (cell >= grid.Length || grid[cell] == null); w += Time.unscaledDeltaTime) yield return null;
            var p = cell < grid.Length ? grid[cell] : null;
            if (p == null) yield break;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 2.4f)
            {
                p.Scale = 1 + .30f * Mathf.Sin(ScreenKit.Out(t) * Mathf.PI);
                p.Turn = .22f * Mathf.Sin(t * 14) * (1 - t);
                p.Flash = .8f * Mathf.Clamp01(1 - t * 4);
                p.Glow = .8f * (1 - t);
                p.Shine = Mathf.Clamp01(t * 1.3f);
                yield return null;
            }
            p.Scale = 1;
            p.Turn = p.Flash = p.Glow = p.Shine = 0;
        }

        // Patlamalı oyunlar: eskiler dökülürken yeniler arkalarından sütun sütun yağar.
        IEnumerator Drop(SlotFrame f)
        {
            ScreenSound.Play("cevir", .6f);
            scatterHeard = 0;
            loose.Clear();
            var stay = new List<Piece>();                  // kapaklar ve bedava dönüşte bekleyen geçitler
            foreach (var p in grid)
            {
                if (p == null) continue;
                p.Glow = 0;
                p.Since = -1;
                if (p.Cell < f.Grid.Length && f.Grid[p.Cell] == p.Symbol && (p.Symbol == G.Lock && G.Lock >= 0 || free && G is PortalSlot && p.Symbol == G.Wild && ValueOf(f, p.Cell) == p.Value)) { stay.Add(p); continue; }
                p.To = p.At;
                p.Power = UnityEngine.Random.Range(-1f, 1f);
                loose.Add(p);
            }
            var tall = heights;
            float lead = loose.Count > 0 ? .11f : 0;
            Place(f);
            foreach (var p in stay) grid[p.Cell] = p;
            var extra = Tension(f, .75f);
            const float fall = .30f;
            float last = 0;
            var delay = new float[grid.Length];
            var end = new float[G.Reels];
            var down = new bool[grid.Length];
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == null) continue;
                int c = i / G.Rows, row = i % G.Rows;
                if (stay.Contains(grid[i])) { down[i] = true; continue; }
                delay[i] = lead + c * .055f + (Rows(c) - 1 - row) * .034f + extra[c];
                end[c] = Mathf.Max(end[c], delay[i] + fall);
                last = Mathf.Max(last, end[c]);
                grid[i].At = grid[i].To + Vector2.up * bh * 1.25f;
            }
            var heard = new bool[G.Reels];
            bool tense = false;
            whirl = true;
            for (float t = 0; t < last; t += Time.unscaledDeltaTime * Pace)
            {
                foreach (var p in loose)
                {
                    int c = p.Cell / G.Rows, row = p.Cell % G.Rows, n = tall?[c] ?? G.Rows;
                    float q = Mathf.Max(0, t - c * .028f - (n - 1 - row) * .018f) / .26f;
                    p.At = p.To + Vector2.down * (bh * 1.1f * q * q);
                    p.Turn = p.Power * .5f * q * q;
                }
                int wait = -1;
                for (int c = 0; c < G.Reels && wait < 0; c++) if (!heard[c] && extra[c] > 0) wait = c;
                if (wait > 0 && !heard[wait - 1]) wait = -1;
                hotColumn = wait;
                for (int i = 0; i < grid.Length; i++)
                {
                    var p = grid[i];
                    if (p == null || down[i]) continue;
                    float q = Mathf.Clamp01((t - delay[i]) / fall);
                    p.At = p.To + Vector2.up * (bh * 1.25f * (1 - q * q));
                    if (q < 1) continue;
                    down[i] = true;
                    Touch(p, 1);
                }
                for (int c = 0; c < G.Reels; c++)
                    if (!heard[c] && t >= end[c] - fall * .1f)
                    {
                        heard[c] = true;
                        ScreenSound.Play("dus", .5f, .9f + c * .04f);
                        Kick(-3);
                        Dust(c);
                        Landed(f, c);
                        if (!tense && c + 1 < G.Reels && extra[c + 1] > 0) { tense = true; ScreenSound.Play("gerilim", .7f); }
                    }
                yield return null;
            }
            loose.Clear();
            hotColumn = -1;
            whirl = false;
            for (int i = 0; i < grid.Length; i++) if (grid[i] != null) { grid[i].At = grid[i].To; if (!down[i]) Touch(grid[i], 1); }
            yield return Wait(.10f);
        }

        // Kazananlar patladıktan sonra üsttekiler düşer, yenileri gelir.
        IEnumerator Fall(SlotFrame f)
        {
            var next = new Piece[G.Cells];
            heights = f.Heights;
            for (int c = 0; c < G.Reels; c++)
            {
                int to = Rows(c) - 1, fresh = 0;
                // Kapak yerinden oynamaz, altındakiler onun altında dizilir.
                int top = G.Lock >= 0 && grid[c * G.Rows]?.Symbol == G.Lock ? 1 : 0;
                if (top == 1) next[c * G.Rows] = grid[c * G.Rows];
                for (int row = Rows(c) - 1; row >= top; row--)
                {
                    var p = grid[c * G.Rows + row];
                    if (p == null) continue;
                    int cell = c * G.Rows + to--;
                    p.Cell = cell;
                    p.To = Spot(cell);
                    p.Value = f.Value?[cell] ?? 0;
                    next[cell] = p;
                }
                for (; to >= top; to--)
                {
                    int cell = c * G.Rows + to;
                    if (f.Grid[cell] < 0) continue;
                    var p = next[cell] = Make(f, cell);
                    p.At = new Vector2(p.To.x, bh / 2 + (++fresh - .3f) * CellH(c));
                }
            }
            grid = next;
            spots = f.Spots;
            Sync(f);
            foreach (var p in grid) if (p != null) { p.Dim = 1; p.Grey = 0; }
            // Her simge kendi yolunu yerçekimiyle alır: uzaktan gelen geç ve sert düşer.
            var from = Array.ConvertAll(grid, p => p?.At ?? default);
            var start = new float[grid.Length];
            var time = new float[grid.Length];
            var down = new bool[grid.Length];
            float last = 0;
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == null) continue;
                float cells = (from[i].y - grid[i].To.y) / CellH(i / G.Rows);
                if (cells < .02f) { down[i] = true; grid[i].At = grid[i].To; continue; }
                start[i] = i / G.Rows * .022f + (Rows(i / G.Rows) - 1 - i % G.Rows) * .016f;
                time[i] = .135f * Mathf.Sqrt(cells) + .04f;
                last = Mathf.Max(last, start[i] + time[i]);
            }
            bool thud = false;
            for (float t = 0; t < last; t += Time.unscaledDeltaTime * Pace)
            {
                for (int i = 0; i < grid.Length; i++)
                {
                    if (grid[i] == null || down[i]) continue;
                    float q = Mathf.Clamp01((t - start[i]) / time[i]);
                    grid[i].At = Vector2.Lerp(from[i], grid[i].To, q * q);
                    if (q < 1) continue;
                    down[i] = true;
                    Touch(grid[i], Mathf.Clamp01(time[i] * 2.4f));
                    if (!thud) { thud = true; ScreenSound.Play("dus", .45f); Kick(-2); }
                }
                yield return null;
            }
            for (int i = 0; i < grid.Length; i++)
            {
                var p = grid[i];
                if (p == null) continue;
                p.At = p.To;
                if (!down[i]) Touch(p, .8f);
                if (from[i].y <= bh / 2 || !Coin(p.Symbol) || p.Value <= 0) continue;
                ScreenSound.Play("carpan", .5f);
                Sparks.Flash(World(p.At), new Color(1, .85f, .4f, .8f), cw * 1.8f);
                Sparks.Spray(World(p.At), Vector2.up, 3.14f, 10, cw * 4, Tint(p), cw * .3f);
            }
            yield return Wait(.12f);
        }

        // Çizgili oyunlar: makaralar döner, soldan sağa durur.
        IEnumerator Reel(SlotFrame f, bool again = false)
        {
            if (G is SharkSlot) yield return Creep(f);
            if (G is SnakeSlot) yield return Nest(f);
            ScreenSound.Play("cevir", .6f);
            scatterHeard = 0;
            foreach (var p in grid) if (p != null) p.Glow = 0;
            bool stay = again || free && (gold || G.Sticky && !(G is WestSlot && round.Choice == WestSlot.Train)); // yerinde kalan küp, kulübe, bayrak ve yıldız makaraları
            var raised = new List<(Piece, int)>();         // çarpanı bu dönüşte büyüyen yapışkan jokerler
            if (G is WolfSlot) (oldGiant, giant) = (giant, free && !again ? f.Meter - 1 : -1);
            // Dev simgenin üç makarası tek makara gibi kalkar ve durur.
            int Lane(int c) => giant < 0 || c == 0 ? c : c > GiantTo ? c - 2 : GiantFrom;
            held.Clear();
            held.AddRange(drift);
            var kept = new HashSet<int>();
            tapes = new Tape[G.Reels];
            int left = G.Reels;
            for (int c = 0; c < G.Reels; c++)
            {
                var t = tapes[c] = new Tape();
                bool whole = stay && grid.Length == G.Cells;
                for (int r = 0; whole && r < G.Rows; r++) whole = Held(grid[c * G.Rows + r], f);
                if (stay && G is WestSlot && grid.Length == G.Cells)
                    for (int r = 0; r < G.Rows; r++) if (Held(grid[c * G.Rows + r], f) && f.Value[c * G.Rows + r] > Mathf.Max(1, grid[c * G.Rows + r].Value)) raised.Add((grid[c * G.Rows + r], f.Value[c * G.Rows + r]));
                if (whole)
                {
                    // Bütün makara yerindeyse hiç dönmez.
                    t.Done = true;
                    left--;
                    for (int r = 0; r < G.Rows; r++) { kept.Add(c * G.Rows + r); if (G is not WestSlot) grid[c * G.Rows + r].Value = ValueOf(f, c * G.Rows + r); }
                    continue;
                }
                for (int i = 0; i < G.Rows; i++)
                {
                    int cell = c * G.Rows + G.Rows - 1 - i;
                    var p = cell < grid.Length ? grid[cell] : null;
                    bool sticks = stay && Held(p, f);
                    if (sticks) { p.Dim = 1; if (G is not WestSlot) p.Value = ValueOf(f, cell); held.Add(p); }
                    t.Old.Add(p == null || sticks || Veiled(cell) ? (-1, 0) : (p.Symbol, p.Value));
                }
            }
            landing = f;
            Veil(f);
            foreach (var p in held) kept.Add(p.Cell);
            var extra = Tension(f, .95f);
            float top = ch * 26, lead = free ? .40f : .52f;
            bool tense = false;
            whirl = true;
            for (float t = 0; left > 0;)
            {
                yield return null;
                float dt = Mathf.Min(.05f, Time.unscaledDeltaTime) * Pace;
                t += dt;
                hotColumn = -1;
                for (int c = 0; c < G.Reels; c++)
                {
                    var a = tapes[c];
                    if (a.Done) continue;
                    if (a.Wind < 1)
                    {
                        // Yaydan boşalır gibi: önce geri çekilir, sonra dönmeye başlar.
                        if (t < Lane(c) * .035f) continue;
                        a.Wind += dt / .13f;
                        a.P = -ch * .20f * Mathf.Sin(Mathf.Clamp01(a.Wind) * Mathf.PI * .5f);
                        continue;
                    }
                    if (a.Bump >= 0)
                    {
                        a.Bump += dt / .27f;
                        float b = Mathf.Clamp01(a.Bump);
                        a.P = a.Land * ch + Mathf.Sin(b * Mathf.PI * 2.4f) * Mathf.Exp(-3.6f * b) * (1 - b) * ch * .30f;
                        if (a.Bump < 1) continue;
                        a.Done = true;
                        left--;
                        for (int r = 0; r < G.Rows; r++)
                        {
                            int cell = c * G.Rows + r;
                            if (grid.Length != G.Cells) grid = new Piece[G.Cells];
                            grid[cell] = f.Grid[cell] < 0 ? null : G is WestSlot && held.Find(p => p.Cell == cell) is { } own ? own : Make(f, cell);
                        }
                        continue;
                    }
                    a.V = Mathf.Min(top, a.V + top * 7 * dt);
                    a.Hot = !again && extra[c] > 0 && (c == 0 || tapes[c - 1].Done || tapes[c - 1].Bump >= 0);
                    if (a.Hot && hotColumn < 0) hotColumn = c;
                    a.P += a.V * dt;
                    if (a.Land < 0 && t >= lead + Lane(c) * (free ? .09f : .15f) + (again ? 0 : extra[c]))
                    {
                        a.Land = Mathf.CeilToInt(a.P / ch) + G.Rows;
                        if (giant >= 0 && Middle(c)) a.Land = (a.Land + 2) / 3 * 3;
                    }
                    if (a.Land < 0 || a.P < a.Land * ch) continue;
                    a.P = a.Land * ch;
                    a.V = 0;
                    a.Bump = 0;
                    ScreenSound.Play("dur", .6f, .94f + c * .03f);
                    Kick(-4);
                    Dust(c);
                    Landed(f, c);
                    if (!again && !tense && c + 1 < G.Reels && extra[c + 1] > 0) { tense = true; ScreenSound.Play("gerilim", .7f); }
                }
            }
            tapes = null;
            oldGiant = -1;
            hotColumn = -1;
            whirl = false;
            held.Clear();
            drift.Clear();
            Loaded(raised);
            for (int i = 0; i < grid.Length; i++)
                if (stay && !kept.Contains(i) && grid[i] != null && Sticks(grid[i].Symbol) && grid[i].Value > 0)
                {
                    if (G is GoldSlot && grid[i].Symbol != G.Special) { dragons.Add(grid[i]); continue; }
                    Sparks.Burst(World(grid[i].At), Tint(grid[i]), cw * .5f, 6);
                    Sparks.Spray(World(grid[i].At), Vector2.up, 3.14f, 12, cw * 4, ScreenKit.Hex("FFD873"), cw * .3f);
                    StartCoroutine(Hop(i));
                }
        }

        // Yeni dizilim düşmeden gelir: kitabın simgesi yayılır, düello ya da yıldız makarayı kaplar, atılan ağdan balık çıkar.
        IEnumerator Morph(SlotFrame f)
        {
            var fresh = new List<Piece>();
            var old = grid;
            grid = new Piece[G.Cells];
            for (int i = 0; i < grid.Length; i++)
            {
                if (f.Grid[i] == old[i]?.Symbol) { grid[i] = old[i]; grid[i].Value = f.Value?[i] ?? 0; grid[i].Glow = 0; grid[i].Dim = 1; continue; }
                grid[i] = Make(f, i);
                grid[i].Scale = 0;
                fresh.Add(grid[i]);
            }
            bool duel = G is DuelSlot;
            yield return Wait(duel ? .35f : .2f);
            ScreenSound.Play(duel ? "patlama" : G is StarSlot ? "yildiz" : "sacilim2", duel ? .6f : .9f);
            if (duel) { Shake(16); Kick(-9); }
            if (G is StarSlot) { Shake(6); foreach (var p in grid) if (p != null && p.Symbol == G.Wild && !fresh.Contains(p)) StartCoroutine(Hop(p.Cell)); }
            foreach (var p in fresh)
            {
                Sparks.Flash(World(p.At), Tint(p), cw * 1.6f, .5f);
                Sparks.Spray(World(p.At), Vector2.up, 3.14f, 8, cw * 4.5f, Tint(p), cw * .32f);
                if (duel) Sparks.Smoke(World(p.At), UnityEngine.Random.insideUnitCircle * 90, cw);
            }
            yield return Over(.46f, t => { foreach (var p in fresh) { p.Scale = ScreenKit.Back(t); p.Flash = 1 - ScreenKit.Out(t * 1.4f); p.Shine = Mathf.Clamp01(t); p.Turn = .35f * (1 - ScreenKit.Out(t)); } });
            foreach (var p in fresh) p.Shine = 0;
        }

        // ---------- Kazançlar ----------

        IEnumerator Wins(SlotFrame f, int step)
        {
            var hotCells = new HashSet<int>();
            foreach (var w in f.Wins) foreach (int c in w.Cells) hotCells.Add(c);
            if (giant >= 0) for (int i = GiantFrom * G.Rows; i < (GiantTo + 1) * G.Rows; i++) hotCells.Add(i);
            float strength = Mathf.Clamp01((float)f.Pay / 1500);
            ScreenSound.Play(tumbles ? "patla" + Mathf.Min(7, step) : f.Pay >= 500 ? "kazan1" : "kazan0", .8f);
            Show(f.Wins, -1);
            cheer = true;
            roundPay += f.Pay;
            ShowWin(roundPay);
            if (tumbles && G is not TikiSlot && !(G is LadderSlot && f.Wins.Count > 3))
            {
                var taken = new List<Vector2>();
                foreach (var w in f.Wins)
                {
                    Vector2 mid = default;
                    foreach (int c in w.Cells) mid += Spot(c);
                    mid /= w.Cells.Length;
                    // Yakın kümelerin yazıları alt alta dizilir.
                    var at = mid;
                    for (int k = 1; k < 12 && taken.Exists(q => Mathf.Abs(q.x - at.x) < 190 && Mathf.Abs(q.y - at.y) < 56); k++)
                        at.y = mid.y + (k % 2 == 1 ? 1 : -1) * (k + 1) / 2 * 58;
                    taken.Add(at);
                    long money = w.Pay * w.Factor * f.Factor * Bet;
                    if (money > 0) Rise(World(at), ScreenKit.Coins(money), Mathf.Lerp(38, 62, Mathf.Clamp01((float)w.Pay * w.Factor / 1000)), over);
                }
            }
            else Rise(World(new Vector2(0, -10)), ScreenKit.Coins(f.Pay * Bet), Mathf.Lerp(54, 92, strength), over);
            // Paralar kazanan simgelerden kazanç kutusuna akar; az kazançta az para.
            int coins = Mathf.Clamp(2 + (int)(f.Pay / 40), 2, 26), given = 0;
            var order = new List<int>(hotCells);
            for (int k = 0; k < coins; k++) Sparks.Fly(World(Spot(order[k * 7 % order.Count])), WinAt, 1, 38, .10f + .022f * given++);
            if (f.Pay >= 500) { Shake(5 + 9 * strength); Sparks.Coins(World(new Vector2(0, -bh * .3f)), (int)(10 + 26 * strength), H * 1.1f, 50, .9f); }
            float hold = tumbles ? .66f : f.Wins.Count > 2 ? 1.05f : .9f;
            yield return Over(hold, t =>
            {
                float beat = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2)), dark = Mathf.Clamp01(t * 7);
                for (int i = 0; i < grid.Length; i++)
                {
                    var p = grid[i];
                    if (p == null) continue;
                    bool h = hotCells.Contains(i);
                    p.Dim = h ? 1 : Mathf.Lerp(1, .46f, dark);
                    p.Grey = h ? 0 : .55f * dark;
                    p.Scale = h ? 1 + .13f * beat : 1 - .04f * dark;
                    p.Turn = h ? .09f * Mathf.Sin(t * Mathf.PI * 4 + i) : 0;
                    p.Glow = h ? .30f + .45f * beat : 0;
                    p.Shine = h ? Mathf.Repeat(t * 1.6f, 1) : 0;
                    p.Flash = h ? .55f * Mathf.Clamp01(1 - t * 9) : 0;
                }
            });
            cheer = false;
            shown = null;
            // Tiki'de ve Beyaz Tavşan'da kazananlar yerinde bekler; geçitler patlamaz, yerlerinden atlar.
            if (!tumbles || G is TikiSlot or CakeSlot) { Settle(); yield break; }
            if (G is PortalSlot) hotCells.RemoveWhere(i => grid[i]?.Symbol == G.Wild);
            var dying = new List<Piece>();
            foreach (int i in hotCells) if (grid[i] != null) dying.Add(grid[i]);
            // Önce içine çekilir, sonra parçalanır.
            yield return Over(.07f, t => { foreach (var p in dying) { p.Scale = 1 - .18f * t; p.Turn = 0; p.Flash = .5f * t; p.Shine = 0; } });
            int bits = hotCells.Count > 22 ? 3 : hotCells.Count > 14 ? 4 : 6;
            foreach (int i in hotCells)
            {
                var p = grid[i];
                if (p == null) continue;
                Shatter(p, hotCells.Count > 16 ? 2 : 3);
                Sparks.Burst(World(p.At), Tint(p), Mathf.Min(cw, p.Side) * .62f, bits);
                grid[i] = null;
            }
            foreach (var p in grid) if (p != null) { p.Scale = 1; p.Turn = p.Flash = p.Shine = p.Glow = 0; }
            Kick(5);
            if (f.Pay >= 1000) Shake(10);
            yield return Wait(.12f);
        }

        static readonly Color[] lineTones = { ScreenKit.Hex("FF4A6A"), ScreenKit.Hex("FFC72B"), ScreenKit.Hex("4AE08A"), ScreenKit.Hex("4AB8FF"), ScreenKit.Hex("C87AFF"), ScreenKit.Hex("FF8A3A") };

        int cycleStep;
        void NextLine()
        {
            cycleAt = Time.unscaledTime + 1.35f;
            cycleStep = (cycleStep + 1) % (cycle.Count + 1);
            bool all = cycleStep == cycle.Count;
            Show(cycle, all ? -1 : cycleStep);
            foreach (var p in grid)
            {
                if (p == null) continue;
                bool lit = all || Array.IndexOf(cycle[cycleStep].Cells, p.Cell) >= 0;
                p.Dim = lit ? 1 : .5f;
                p.Grey = lit ? 0 : .45f;
                p.Glow = lit && !all ? .45f : 0;
            }
        }

        void StopCycle()
        {
            cycle = null;
            shown = null;
            lines.Clear();
            Settle();
        }

        // ---------- Dönüş sonu özellikleri ----------

        IEnumerator Extras(SlotSpin spin, long before)
        {
            long after = before + spin.Pay;
            if (G is AnywhereSlot any && any.Extra != AnywhereExtra.Ladder && spin.Factor > 1 && roundPay > before) yield return Multiply(spin, any.Extra == AnywhereExtra.Orbs && free, after);
            else if (G is FruitSlot && free && spin.Pay > 0) { Badge(spin.Factor, true); ScreenSound.Play("carpan", .8f); Rise(World(new Vector2(0, 60)), "x" + spin.Factor, 96, over); yield return Wait(.6f); }
            else if (G is FishingSlot && spin.Collectors > 0) yield return Net(spin);
            else if (G is PirateSlot && free) yield return Maps(spin);
            else if (gold && free && ReferenceEquals(spin, round.Spins[^1])) { leftNumber.Value = "0"; yield return Pay(spin.Added > 0 ? Grand : 0); }
            else if (G is GemsSlot) yield return Stone(spin, after);
            else if (G is ChilliSlot && spin.Prize > 0) yield return Fiesta(spin);
            else if (G is OutlawSlot && spin.Prize > 0) yield return Coins(spin);
            else if (G is WestSlot && free && round.Choice == WestSlot.Train && spin.Added > 0) yield return Robbed(spin);
            int scatters = 0;
            if (!free) foreach (var p in grid) if (p != null && p.Symbol == G.Scatter) scatters++;
            if (!free && G.ScatterPay(scatters) > 0 && scatters >= G.ScatterNeed)
            {
                ShowWin(after);
                Rise(World(new Vector2(0, 40)), ScreenKit.Coins((long)G.ScatterPay(scatters) * Bet), 74, over);
                yield return Wait(.5f);
            }
        }

        // Bomba ve kürelerin çarpanları ortada toplanır, sonra kazancı çarpar.
        IEnumerator Multiply(SlotSpin spin, bool keep, long after)
        {
            int sum = 0;
            var center = BigNumber.On(over, World(default).x, World(default).y, 120, true, 0, bw * .8f);
            foreach (var p in grid)
            {
                if (p == null || p.Symbol != G.Special || p.Value == 0) continue;
                sum += p.Value;
                ScreenSound.Play("bomba", .6f, 1 + Mathf.Min(.4f, sum * .004f));
                Sparks.Burst(World(p.At), Tint(p), cw * .7f, 10);
                Shake(6);
                p.Glow = 1;
                p.Flash = 1;
                var from = World(p.At);
                if (Id == 2) { bolts.Strike(from, World(default), ScreenKit.Hex("9AC0FF"), .34f, 9, 3); Air.Strike(.6f); if (sum >= 50) ScreenSound.Play("simsek", .5f); }
                else { Sparks.Wave(from, Tint(p), cw * 3, .6f); Sparks.Spray(from, Vector2.up, 3.14f, 16, cw * 5.5f, Tint(p), cw * .34f); Kick(-6); }
                var fly = BigNumber.On(over, from.x, from.y, 54);
                fly.Value = p.Value + "x";
                yield return Over(.34f, t =>
                {
                    ((RectTransform)fly.transform).anchoredPosition = Vector2.Lerp(from, World(default), ScreenKit.InOut(t)) + Vector2.up * 60 * Mathf.Sin(t * Mathf.PI);
                    fly.transform.localScale = Vector3.one * (1 + .5f * Mathf.Sin(t * Mathf.PI));
                    p.Flash = 1 - t;
                    if (t < 1) Sparks.Trail(((RectTransform)fly.transform).anchoredPosition, new Color(1, .8f, .3f, .6f), 60);
                });
                p.Flash = 0;
                Sparks.Spray(World(default), Vector2.up, 3.14f, 10, 520, ScreenKit.Hex("FFC84A"), 44);
                Destroy(fly.gameObject);
                center.Value = sum + "x";
                Sparks.Flash(World(default), new Color(1, .85f, .4f, .9f), 300);
                yield return Over(.14f, t => center.transform.localScale = Vector3.one * (1.25f - .25f * t));
            }
            if (keep)
            {
                // Bedava dönüşte küreler toplam çarpana eklenir.
                yield return Wait(.2f);
                center.Value = spin.Meter + "x";
                Badge(spin.Meter, true);
            }
            ScreenSound.Play("carpan", .9f);
            yield return Over(.3f, t => center.transform.localScale = Vector3.one * (1 + .35f * Mathf.Sin(t * Mathf.PI)));
            ShowWin(after);
            roundPay = after;
            Sparks.Wave(World(default), new Color(1, .8f, .3f, 1), bw * .6f);
            Sparks.Firework(World(default), ScreenKit.Hex("FFC84A"), 200, 26);
            Sparks.Fly(World(default), WinAt, Mathf.Clamp(6 + sum / 6, 6, 22), 44);
            yield return Over(.25f, t => center.transform.localScale = Vector3.one * (1 - t));
            Destroy(center.gameObject);
        }

        // Her balıkçı bütün balıkları toplar.
        IEnumerator Net(SlotSpin spin)
        {
            foreach (var man in grid)
            {
                if (man == null || man.Symbol != G.Wild) continue;
                man.Glow = 1;
                long sum = 0;
                foreach (var fish in grid)
                {
                    if (fish == null || fish.Symbol != G.Special || fish.Value == 0) continue;
                    sum += fish.Value;
                    ScreenSound.Play("para", .5f, 1 + Mathf.Min(.5f, sum * .01f));
                    var from = World(fish.At);
                    var to = World(man.At);
                    var fly = BigNumber.On(over, from.x, from.y, 44);
                    fly.Value = fish.Value + "x";
                    yield return Over(.24f, t => { ((RectTransform)fly.transform).anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(t)); if (t < 1) Sparks.Trail(Vector2.Lerp(from, to, t), new Color(.5f, .85f, 1, .6f), 44); });
                    Destroy(fly.gameObject);
                    Sparks.Flash(to, new Color(1, .9f, .5f, .8f), cw * 1.4f);
                    Sparks.Spray(to, Vector2.up, 1.2f, 7, cw * 4, ScreenKit.Hex("9AE0FF"), cw * .26f);
                    man.Since = 0;
                    man.Power = .6f;
                }
                if (sum > 0)
                {
                    long pay = sum * 100 * spin.Factor;
                    Rise(World(man.At), ScreenKit.Coins(pay * Bet), 64, over);
                    roundPay += pay;
                    ShowWin(roundPay);
                    ScreenSound.Play("kazan0", .8f);
                    Sparks.Fly(World(man.At), WinAt, Mathf.Clamp(3 + (int)(pay / 80), 3, 16), 40);
                    yield return Wait(.35f);
                }
                man.Glow = 0;
            }
            Meter(spin);
        }

        // Küplerin hepsi sırayla kazanca sayılır.
        IEnumerator Pay(int grand)
        {
            long sum = 0;
            int n = 0;
            foreach (var p in grid)
            {
                if (p == null || p.Value == 0) continue;
                sum += p.Value;
                n++;
                ScreenSound.Play("para", .6f, 1 + n * .03f);
                Sparks.Coins(World(p.At), 4, 620, 40, 1.2f);
                Sparks.Fly(World(p.At), WinAt, 2, 42);
                p.Flash = 1;
                Sparks.Flash(World(p.At), new Color(1, .85f, .4f, .9f), cw * 1.5f);
                p.Glow = .8f;
                ShowWin(roundPay + sum * 100);
                yield return Over(.17f, t => { p.Scale = 1 + .26f * Mathf.Sin(t * Mathf.PI); p.Flash = 1 - t; p.Shine = Mathf.Clamp01(t); });
                p.Shine = 0;
            }
            if (grand > 0)
            {
                ScreenSound.Play("bonus");
                Shake(20);
                Sparks.Confetti(W, H / 2, 120);
                for (int i = 0; i < 5; i++) Sparks.Firework(new Vector2((i - 2) * W * .19f, H * (.12f + .1f * (i % 2))), papers[i], 190);
                Rise(World(default), grand.ToString("N0", ScreenKit.Turkish) + "x", 130, over);
                yield return Wait(1.6f);
            }
        }
    }
}
