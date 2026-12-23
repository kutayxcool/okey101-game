using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// On iki slotun ortak ekranı. Patlamalı oyunlarda simgeler düşer, çizgili oyunlarda makaralar döner. SlotRound'un kareleri
    /// sırayla canlanır; ekran hiçbir sonucu kendisi hesaplamaz.
    /// </summary>
    internal sealed partial class SlotScreen : MobileGame
    {
        sealed class Piece
        {
            internal int Symbol, Value, Cell;
            internal Vector2 At, To;
            internal float Side, Scale = 1, Alpha = 1, Dim = 1, Turn, Glow;
        }

        // Dönen makaranın şeridi: i = 0 en alt sıra; eski simgeler, rastgeleler ve en sonda yeni dizilim.
        sealed class Tape
        {
            internal readonly List<(int symbol, int value)> Old = new();
            internal float P, V, Bump = -1;
            internal int Land = -1;
            internal bool Done, Hot;
        }

        SlotGame G;
        string accent;
        bool tumbles, gold;
        RectTransform board, over;
        QuadSheet tiles, art, glow, marks, lines;
        float bw, bh, cw, ch;
        Piece[] grid = Array.Empty<Piece>();
        readonly List<Piece> loose = new(), held = new();
        Tape[] tapes;
        int[] heights, spots, strip;
        SlotRound round;
        long roundPay;                                     // ekranda sayılan kazanç, bahsin yüzde biri
        bool running, turbo, ante, free, dirty = true, stopAtBonus = true;
        int auto;
        List<SlotWin> cycle;
        float cycleAt, idleAt;

        internal override bool Busy => running;
        protected override float Pace => (Rush ? 4 : 1) * (turbo ? 1.9f : 1);

        protected override void Build()
        {
            G = SlotLibrary.Get(Id);
            accent = SlotLook.Accent[Id];
            tumbles = G is AnywhereSlot or ClusterSlot or WaysSlot;
            gold = G is GoldSlot;
            turbo = PlayerPrefs.GetInt("okey_mobil_hizli", 0) == 1;
            const float left = 310, right = 236, foot = 76;
            float roomW = W - left - right - 40, roomH = H - foot - 40;
            if (G is WaysSlot) { cw = Mathf.Min(156, roomW / G.Reels); bh = roomH; ch = bh / G.Rows; }
            else { cw = ch = Mathf.Min(G.Rows == 3 ? 196 : 150, roomW / G.Reels, roomH / G.Rows); bh = ch * G.Rows; }
            bw = cw * G.Reels;

            mood = ScreenKit.Pic(Root, "isin", 0, 0, W * 1.3f, W * 1.3f);
            mood.material = ScreenKit.Glow;
            mood.color = Color.clear;
            board = ScreenKit.Node(Root, (left - right) / 2, foot / 2, bw, bh, "Makaralar");
            var frame = ScreenKit.Plate(board, 0, 0, bw + 26, bh + 26, ScreenKit.Hex(SlotLook.Panel[Id], .80f), 26);
            ScreenKit.Rim(frame.transform, ScreenKit.Hex(accent, .95f), 26, 4);
            ScreenKit.Rim(frame.transform, new Color(1, 1, 1, .5f), 26, 1.4f);
            if (!tumbles)
                for (int c = 1; c < G.Reels; c++) ScreenKit.Plate(board, -bw / 2 + c * cw, 0, 2, bh, new Color(1, 1, 1, .10f), 0);
            var view = ScreenKit.Node(board, 0, 0, bw + 14, bh + 14, "Pencere");
            view.gameObject.AddComponent<RectMask2D>();
            tiles = QuadSheet.On(view, ScreenKit.Tex("ekran"));
            glow = QuadSheet.On(view, ScreenKit.Tex("parca"), true);
            art = QuadSheet.On(view, ScreenKit.Tex("s" + Id));
            marks = QuadSheet.On(view, ScreenKit.Tex("rakam0"));
            lines = QuadSheet.On(view, ScreenKit.Tex("parca"), true);
            BuildSides(left, right, foot);
            over = ScreenKit.Node(Root, 0, 0, 0, 0, "Üst");
            Sparks = Sparks.On(Root);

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
            return new Vector2(-bw / 2 + (c + .5f) * cw, bh / 2 - (row + .5f) * CellH(c));
        }

        Piece Make(SlotFrame f, int cell)
        {
            int c = cell / G.Rows;
            var at = Spot(cell);
            return new Piece { Symbol = f.Grid[cell], Value = f.Value?[cell] ?? 0, Cell = cell, At = at, To = at, Side = Mathf.Min(cw, CellH(c)) * .95f };
        }

        void Place(SlotFrame f)
        {
            heights = f.Heights;
            spots = f.Spots;
            grid = new Piece[G.Cells];
            for (int i = 0; i < grid.Length; i++) if (f.Grid[i] >= 0) grid[i] = Make(f, i);
            dirty = true;
        }

        Vector2 World(Vector2 at) => at + board.anchoredPosition;

        // ---------- Çizim ----------

        void LateUpdate()
        {
            if (cycle != null && Time.unscaledTime > cycleAt) NextLine();
            if (!running && Time.unscaledTime > idleAt)
            {
                idleAt = Time.unscaledTime + UnityEngine.Random.Range(.5f, 1.6f);
                var p = grid.Length > 0 ? grid[UnityEngine.Random.Range(0, grid.Length)] : null;
                if (p != null) Sparks.Twinkle(World(p.At), p.Side * .35f, new Color(1, 1, .85f, .8f), 2, p.Side * .3f);
            }
            if (!dirty && !running && cycle == null) return;
            dirty = false;
            Draw();
        }

        void Draw()
        {
            art.Begin();
            marks.Begin();
            glow.Begin();
            tiles.Begin();
            var tone = ScreenKit.Hex(accent);
            if (spots != null)
                for (int i = 0; i < spots.Length; i++)
                {
                    if (spots[i] == 0) continue;
                    var at = Spot(i);
                    float heat = Mathf.Clamp01(Mathf.Log(spots[i] + 1, 2) / 7);
                    var c = Color.Lerp(tone, new Color(1, .82f, .2f), heat);
                    c.a = spots[i] == 1 ? .28f : .62f;
                    tiles.Add(at.x, at.y, cw - 4, ch - 4, new Vector4(0, 0, 1, 1), c);
                }
            if (gold && free)
                for (int i = 0; i < G.Cells; i++) { var at = Spot(i); tiles.Add(at.x, at.y, cw - 12, ch - 12, new Vector4(0, 0, 1, 1), new Color(0, 0, 0, .34f)); }
            foreach (var p in loose) Draw(p);
            for (int i = 0; i < grid.Length; i++)
            {
                var p = grid[i];
                if (p == null || tapes != null && !tapes[i / G.Rows].Done) continue;
                Draw(p);
            }
            if (tapes != null) for (int c = 0; c < tapes.Length; c++) if (!tapes[c].Done) Draw(tapes[c], c);
            foreach (var p in held) Draw(p);
            if (spots != null)
                for (int i = 0; i < spots.Length; i++)
                    if (spots[i] >= 2) { var at = Spot(i); Digits.Draw(marks, "x" + spots[i], at.x + cw * .46f, at.y + ch * .32f, ch * .19f, Color.white, 1); }
            art.End();
            marks.End();
            glow.End();
            tiles.End();
        }

        void Draw(Piece p)
        {
            float s = p.Side * p.Scale;
            if (p.Glow > 0)
            {
                var c = Color.Lerp(SlotLook.Tint(Id, p.Symbol), Color.white, .35f);
                c.a = p.Glow;
                glow.Add(p.At.x, p.At.y, p.Side * 1.75f, p.Side * 1.75f, QuadSheet.Cell(0, 4, 4), c);
            }
            Symbol(Look(p.Symbol, p.Value), p.At.x, p.At.y, s, s, p.Dim, p.Alpha, p.Turn);
            if (p.Value > 0) Mark(p.Symbol, p.Value, p.At, s, p.Alpha * Mathf.Lerp(.5f, 1, p.Dim));
        }

        internal static int AtlasRows(Texture t) => Mathf.RoundToInt(t.height * 4f / t.width);

        // Kürelerin ve para balıklarının değeri büyüdükçe rengi değişir (atlasta özel simgeden sonraki üç kare).
        int Look(int symbol, int value)
        {
            if (symbol != G.Special || symbol < 0) return symbol;
            int tier = Id == 2 ? value >= 100 ? 3 : value >= 25 ? 2 : value >= 8 ? 1 : 0 : Id == 4 ? value >= 50 ? 3 : value >= 15 ? 2 : value >= 5 ? 1 : 0 : 0;
            return symbol + tier;
        }

        void Symbol(int symbol, float x, float y, float w, float h, float dim, float alpha, float turn = 0)
        {
            if (symbol < 0) return;
            int rows = AtlasRows(art.mainTexture);
            art.Add(x, y, w, h, QuadSheet.Cell(symbol, 4, rows), new Color(dim, dim, dim, alpha), turn);
        }

        void Mark(int symbol, int value, Vector2 at, float s, float alpha)
        {
            string text = value + "x";
            float size = s * (text.Length > 4 ? .20f : .25f);
            Digits.Draw(marks, text, at.x, at.y - s * (symbol == G.Special ? .22f : .30f), size, new Color(1, 1, 1, alpha));
        }

        void Draw(Tape t, int c)
        {
            float x = -bw / 2 + (c + .5f) * cw, side = Mathf.Min(cw, ch) * .95f, blur = Mathf.Clamp01(t.V / (ch * 26));
            int from = Mathf.FloorToInt(t.P / ch) - 1;
            for (int i = Mathf.Max(0, from); i <= from + G.Rows + 2; i++)
            {
                (int symbol, int value) = i < t.Old.Count ? t.Old[i] : t.Land >= 0 && i >= t.Land ? Landing(c, i - t.Land)
                    : gold && free ? (strip[(i * 7 + c * 13) & 63] == 0 ? G.Special : -1, 0) : (strip[(i * 5 + c * 17) & 63], 0);
                if (symbol < 0) continue;
                float y = -bh / 2 + (i + .5f) * ch - t.P;
                if (y < -bh / 2 - ch || y > bh / 2 + ch) continue;
                symbol = Look(symbol, value);
                if (blur > .3f)
                {
                    Symbol(symbol, x, y + ch * .16f, side * .94f, side * 1.22f, 1, .34f);
                    Symbol(symbol, x, y - ch * .16f, side * .94f, side * 1.22f, 1, .34f);
                }
                Symbol(symbol, x, y, side, side * (1 + .16f * blur), 1, blur > .3f ? .72f : 1);
                if (value > 0 && blur < .3f) Mark(symbol >= G.Special && G.Special >= 0 ? G.Special : symbol, value, new Vector2(x, y), side, 1);
            }
            if (!t.Hot) return;
            var tone = ScreenKit.Hex(accent);
            tone.a = .32f + .18f * Mathf.Sin(Time.unscaledTime * 16);
            glow.Add(x, 0, cw * 2.3f, bh * 1.5f, QuadSheet.Cell(3, 4, 4), tone);
            glow.Add(x, 0, cw * 1.5f, bh * 1.3f, QuadSheet.Cell(0, 4, 4), tone);
        }

        SlotFrame landing;
        (int, int) Landing(int c, int i)
        {
            if (i >= G.Rows) return (strip[(i * 3 + c) & 63], 0);
            int cell = c * G.Rows + G.Rows - 1 - i;
            return (landing.Grid[cell], landing.Value?[cell] ?? 0);
        }

        // ---------- Dönüş ----------

        internal override void Hit()
        {
            if (App.Popped) return;
            if (running) { Rush = true; return; }
            StartCoroutine(Loop(BuyKind.None));
        }

        /// <summary>Geliştirici denemesi: bir tur başlatır.</summary>
        internal void Try(BuyKind buy) { if (!running) StartCoroutine(Loop(buy)); }

        internal override bool Halt()
        {
            if (auto == 0) return false;
            auto = 0;
            Refresh();
            return true;
        }

        internal override void Shut() { auto = 0; Hidden = 0; }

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
            round = G.Play(Luck, buy);
            Hidden = round.Prize(Bet);
            Give(Hidden, (int)round.Pay);
            roundPay = 0;
            ShowWin(0, true);
            Refresh();
            yield return Spin(round.Spins[0]);
            if (round.Spins.Count > 1)
            {
                yield return EnterFree();
                for (int i = 1; i < round.Spins.Count; i++) { Rush = false; yield return Spin(round.Spins[i]); }
                yield return LeaveFree();
            }
            else
            {
                Hidden = 0;
                yield return Celebrate(round.Prize(Bet), (int)round.Pay, round.Capped);
            }
            Hidden = 0;
            ShowWin(round.Pay, true);
            running = false;
            Rush = false;
            dirty = true;
            var last = round.Spins[^1].Frames;
            if (!tumbles && !gold && auto == 0 && last.Count > 0 && last[^1].Wins.Count > 1) { cycle = last[^1].Wins; cycleStep = -1; cycleAt = 0; }
            Refresh();
            done();
        }

        IEnumerator Spin(SlotSpin spin)
        {
            long before = roundPay;
            FreeCount(spin);
            for (int i = 0; i < spin.Frames.Count; i++)
            {
                var f = spin.Frames[i];
                if (i == 0) yield return tumbles ? Drop(f) : Reel(f);
                else if (tumbles) yield return Fall(f);
                else yield return Morph(f);
                if (f.Factor > 1) Badge(f.Factor, G is WaysSlot && free);
                if (f.Wins.Count > 0) yield return Wins(f, i);
            }
            yield return Extras(spin, before);
            if (before + spin.Pay != roundPay) ShowWin(before + spin.Pay);
            roundPay = before + spin.Pay;
            if (spin.Added > 0 && !gold) yield return More(spin.Added);
            foreach (var p in grid) if (p != null) { p.Dim = 1; p.Glow = 0; }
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
                if (!free && seen >= G.ScatterNeed - 1) sum += each;
                extra[c] = sum;
                for (int r = 0; r < G.Rows; r++) if (f.Grid[c * G.Rows + r] == watch) seen++;
            }
            return extra;
        }

        int scatterHeard;
        void Landed(SlotFrame f, int c)
        {
            int watch = gold && !free ? -2 : G.Scatter;
            for (int r = 0; r < G.Rows; r++)
            {
                int cell = c * G.Rows + r;
                if (f.Grid[cell] == watch && watch >= 0)
                {
                    ScreenSound.Play("sacilim" + Mathf.Min(4, scatterHeard++), .8f);
                    Sparks.Wave(World(Spot(cell)), SlotLook.Tint(Id, watch), cw * 1.4f);
                    Sparks.Twinkle(World(Spot(cell)), cw * .5f, Color.white, 6, cw * .4f);
                    StartCoroutine(Hop(cell));
                }
                else if (f.Grid[cell] == G.Special && G.Special >= 0 && (f.Value?[cell] ?? 0) > 0)
                {
                    ScreenSound.Play("carpan", .5f, 1 + c * .05f);
                    Sparks.Flash(World(Spot(cell)), new Color(1, .85f, .4f, .8f), cw * 1.8f);
                }
            }
        }

        IEnumerator Hop(int cell)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 3)
            {
                if (cell < grid.Length && grid[cell] != null) grid[cell].Scale = 1 + .22f * Mathf.Sin(t * Mathf.PI);
                yield return null;
            }
            if (cell < grid.Length && grid[cell] != null) grid[cell].Scale = 1;
        }

        // Patlamalı oyunlar: eskiler dökülür, yeniler sütun sütun yağar.
        IEnumerator Drop(SlotFrame f)
        {
            ScreenSound.Play("cevir", .6f);
            scatterHeard = 0;
            loose.Clear();
            foreach (var p in grid) if (p != null) { p.Glow = 0; loose.Add(p); }
            grid = Array.Empty<Piece>();
            if (loose.Count > 0)
            {
                yield return Over(.30f, t =>
                {
                    foreach (var p in loose)
                    {
                        float q = Mathf.Clamp01(t * 1.5f - p.Cell / G.Rows * .08f);
                        p.At = p.To + Vector2.down * (bh * 1.15f * q * q);
                    }
                });
                loose.Clear();
            }
            Place(f);
            var extra = Tension(f, .75f);
            float fall = .34f, last = 0;
            var delay = new float[grid.Length];
            var end = new float[G.Reels];
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == null) continue;
                int c = i / G.Rows, row = i % G.Rows;
                delay[i] = c * .055f + (Rows(c) - 1 - row) * .028f + extra[c];
                end[c] = Mathf.Max(end[c], delay[i] + fall);
                last = Mathf.Max(last, end[c]);
                grid[i].At = grid[i].To + Vector2.up * bh * 1.2f;
            }
            var heard = new bool[G.Reels];
            bool tense = false;
            for (float t = 0; t < last; t += Time.unscaledDeltaTime * Pace)
            {
                for (int i = 0; i < grid.Length; i++)
                    if (grid[i] != null) grid[i].At = grid[i].To + Vector2.up * (bh * 1.2f * (1 - ScreenKit.Bounce((t - delay[i]) / fall)));
                for (int c = 0; c < G.Reels; c++)
                    if (!heard[c] && t >= end[c] - fall * .3f)
                    {
                        heard[c] = true;
                        ScreenSound.Play("dus", .5f, .9f + c * .04f);
                        Landed(f, c);
                        if (!tense && c + 1 < G.Reels && extra[c + 1] > 0) { tense = true; ScreenSound.Play("gerilim", .7f); }
                    }
                yield return null;
            }
            foreach (var p in grid) if (p != null) p.At = p.To;
        }

        // Kazananlar patladıktan sonra üsttekiler düşer, yenileri gelir.
        IEnumerator Fall(SlotFrame f)
        {
            var next = new Piece[G.Cells];
            heights = f.Heights;
            for (int c = 0; c < G.Reels; c++)
            {
                int to = Rows(c) - 1, fresh = 0;
                for (int row = Rows(c) - 1; row >= 0; row--)
                {
                    var p = grid[c * G.Rows + row];
                    if (p == null) continue;
                    int cell = c * G.Rows + to--;
                    p.Cell = cell;
                    p.To = Spot(cell);
                    p.Value = f.Value?[cell] ?? 0;
                    next[cell] = p;
                }
                for (; to >= 0; to--)
                {
                    int cell = c * G.Rows + to;
                    if (f.Grid[cell] < 0) continue;
                    var p = next[cell] = Make(f, cell);
                    p.At = new Vector2(p.To.x, bh / 2 + (++fresh - .3f) * CellH(c));
                }
            }
            grid = next;
            spots = f.Spots;
            var from = Array.ConvertAll(grid, p => p?.At ?? default);
            foreach (var p in grid) if (p != null) p.Dim = 1;
            yield return Over(.34f, t =>
            {
                for (int i = 0; i < grid.Length; i++)
                    if (grid[i] != null) grid[i].At = Vector2.LerpUnclamped(from[i], grid[i].To, ScreenKit.Bounce(t * 1.25f - i / G.Rows * .04f));
            });
            foreach (var p in grid) if (p != null) p.At = p.To;
            ScreenSound.Play("dus", .45f);
            for (int i = 0; i < grid.Length; i++)
                if (grid[i] != null && from[i].y > bh / 2 && grid[i].Symbol == G.Special && grid[i].Value > 0)
                {
                    ScreenSound.Play("carpan", .5f);
                    Sparks.Flash(World(grid[i].At), new Color(1, .85f, .4f, .8f), cw * 1.8f);
                }
        }

        // Çizgili oyunlar: makaralar döner, soldan sağa durur.
        IEnumerator Reel(SlotFrame f)
        {
            ScreenSound.Play("cevir", .6f);
            scatterHeard = 0;
            foreach (var p in grid) if (p != null) p.Glow = 0;
            bool stay = free && (gold || G is KennelSlot); // yerinde kalan küp ve kulübeler
            held.Clear();
            tapes = new Tape[G.Reels];
            for (int c = 0; c < G.Reels; c++)
            {
                var t = tapes[c] = new Tape();
                for (int i = 0; i < G.Rows; i++)
                {
                    int cell = c * G.Rows + G.Rows - 1 - i;
                    var p = cell < grid.Length ? grid[cell] : null;
                    bool sticks = stay && p != null && p.Symbol == (gold ? G.Special : G.Wild) && f.Value[cell] > 0;
                    if (sticks) { p.Dim = 1; held.Add(p); }
                    t.Old.Add(p == null || sticks ? (-1, 0) : (p.Symbol, p.Value));
                }
            }
            landing = f;
            var kept = new HashSet<int>();
            foreach (var p in held) kept.Add(p.Cell);
            var extra = Tension(f, .95f);
            float top = ch * 26, lead = free ? .34f : .46f;
            int left = G.Reels;
            bool tense = false;
            for (float t = 0; left > 0;)
            {
                yield return null;
                float dt = Mathf.Min(.05f, Time.unscaledDeltaTime) * Pace;
                t += dt;
                for (int c = 0; c < G.Reels; c++)
                {
                    var a = tapes[c];
                    if (a.Done) continue;
                    if (a.Bump >= 0)
                    {
                        a.Bump += dt / .17f;
                        a.P = a.Land * ch + Mathf.Sin(Mathf.Clamp01(a.Bump) * Mathf.PI) * ch * .13f;
                        if (a.Bump < 1) continue;
                        a.Done = true;
                        left--;
                        for (int r = 0; r < G.Rows; r++)
                        {
                            int cell = c * G.Rows + r;
                            if (grid.Length != G.Cells) grid = new Piece[G.Cells];
                            grid[cell] = f.Grid[cell] < 0 ? null : Make(f, cell);
                        }
                        continue;
                    }
                    a.V = Mathf.Min(top, a.V + top * 7 * dt);
                    a.Hot = extra[c] > 0 && (c == 0 || tapes[c - 1].Done || tapes[c - 1].Bump >= 0);
                    a.P += a.V * dt;
                    if (a.Land < 0 && t >= lead + c * (free ? .09f : .15f) + extra[c]) a.Land = Mathf.CeilToInt(a.P / ch) + G.Rows;
                    if (a.Land < 0 || a.P < a.Land * ch) continue;
                    a.P = a.Land * ch;
                    a.V = 0;
                    a.Bump = 0;
                    ScreenSound.Play("dur", .6f, .94f + c * .03f);
                    Landed(f, c);
                    if (!tense && c + 1 < G.Reels && extra[c + 1] > 0) { tense = true; ScreenSound.Play("gerilim", .7f); }
                }
            }
            tapes = null;
            held.Clear();
            for (int i = 0; i < grid.Length; i++)
                if (stay && !kept.Contains(i) && grid[i] != null && grid[i].Symbol == (gold ? G.Special : G.Wild) && grid[i].Value > 0)
                {
                    Sparks.Burst(World(grid[i].At), SlotLook.Tint(Id, grid[i].Symbol), cw * .5f, 6);
                    StartCoroutine(Hop(i));
                }
        }

        // Yeni dizilim düşmeden gelir: kitabın simgesi yayılır, düello makarayı kaplar.
        IEnumerator Morph(SlotFrame f)
        {
            var fresh = new List<Piece>();
            var old = grid;
            grid = new Piece[G.Cells];
            for (int i = 0; i < grid.Length; i++)
            {
                if (f.Grid[i] == old[i]?.Symbol) { grid[i] = old[i]; grid[i].Glow = 0; grid[i].Dim = 1; continue; }
                grid[i] = Make(f, i);
                grid[i].Scale = 0;
                fresh.Add(grid[i]);
            }
            bool duel = G is DuelSlot;
            yield return Wait(duel ? .35f : .2f);
            ScreenSound.Play(duel ? "patlama" : "sacilim2", duel ? .6f : .9f);
            if (duel) Shake(14);
            foreach (var p in fresh) { Sparks.Flash(World(p.At), SlotLook.Tint(Id, p.Symbol), cw * 1.6f, .5f); if (duel) Sparks.Smoke(World(p.At), UnityEngine.Random.insideUnitCircle * 90, cw); }
            yield return Over(.42f, t => { foreach (var p in fresh) p.Scale = ScreenKit.Back(t); });
        }

        // ---------- Kazançlar ----------

        IEnumerator Wins(SlotFrame f, int step)
        {
            var hot = new HashSet<int>();
            foreach (var w in f.Wins) foreach (int c in w.Cells) hot.Add(c);
            float strength = Mathf.Clamp01((float)f.Pay / 1500);
            ScreenSound.Play(tumbles ? "patla" + Mathf.Min(7, step) : f.Pay >= 500 ? "kazan1" : "kazan0", .8f);
            if (!tumbles) DrawLines(f.Wins, -1);
            roundPay += f.Pay;
            ShowWin(roundPay);
            if (tumbles)
                foreach (var w in f.Wins)
                {
                    Vector2 mid = default;
                    foreach (int c in w.Cells) mid += Spot(c);
                    long money = w.Pay * w.Factor * f.Factor * Bet / 100;
                    if (money > 0) Rise(World(mid / w.Cells.Length), ScreenKit.Cash(money), Mathf.Lerp(38, 62, Mathf.Clamp01((float)w.Pay * w.Factor / 1000)), over);
                }
            else Rise(World(new Vector2(0, -10)), ScreenKit.Cash(f.Pay * Bet / 100), Mathf.Lerp(54, 92, strength), over);
            float hold = tumbles ? .62f : f.Wins.Count > 2 ? .95f : .8f;
            yield return Over(hold, t =>
            {
                float beat = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2));
                for (int i = 0; i < grid.Length; i++)
                {
                    var p = grid[i];
                    if (p == null) continue;
                    bool h = hot.Contains(i);
                    p.Dim = h ? 1 : Mathf.Lerp(1, .42f, t * 6);
                    p.Scale = h ? 1 + .10f * beat : 1;
                    p.Glow = h ? .35f + .45f * beat : 0;
                }
            });
            lines.Clear();
            if (!tumbles) { foreach (var p in grid) if (p != null) p.Scale = 1; yield break; }
            var dying = new List<Piece>();
            int bits = hot.Count > 22 ? 4 : hot.Count > 14 ? 6 : 9;
            foreach (int i in hot)
            {
                var p = grid[i];
                if (p == null) continue;
                dying.Add(p);
                Sparks.Burst(World(p.At), SlotLook.Tint(Id, p.Symbol), Mathf.Min(cw, p.Side) * .62f, bits);
            }
            if (f.Pay >= 1000) Shake(8);
            yield return Over(.13f, t => { foreach (var p in dying) { p.Scale = 1.1f + .35f * t; p.Alpha = 1 - t; p.Glow = 1 - t; } });
            foreach (int i in hot) grid[i] = null;
        }

        static readonly Color[] lineTones = { ScreenKit.Hex("FF4A6A"), ScreenKit.Hex("FFC72B"), ScreenKit.Hex("4AE08A"), ScreenKit.Hex("4AB8FF"), ScreenKit.Hex("C87AFF"), ScreenKit.Hex("FF8A3A") };

        // only: yalnız o kazancın çizgisi; -1 hepsi.
        void DrawLines(List<SlotWin> wins, int only)
        {
            lines.Begin();
            var solid = new Vector4(.36f, .61f, .39f, .64f);
            for (int k = 0; k < wins.Count; k++)
            {
                if (only >= 0 && k != only || wins[k].Line < 0) continue;
                var rows = G is DuelSlot ? SlotGame.Lines5[wins[k].Line] : SlotGame.Lines3[wins[k].Line];
                var tone = lineTones[wins[k].Line % lineTones.Length];
                Vector2 last = Spot(rows[0]) - new Vector2(cw * .5f, 0);
                for (int c = 0; c <= G.Reels; c++)
                {
                    var to = c == G.Reels ? Spot((c - 1) * G.Rows + rows[c - 1]) + new Vector2(cw * .5f, 0) : Spot(c * G.Rows + rows[c]);
                    var mid = (last + to) / 2;
                    var d = to - last;
                    float turn = Mathf.Atan2(d.y, d.x);
                    lines.Add(mid.x, mid.y, d.magnitude + 5, 7, solid, tone, turn);
                    lines.Add(mid.x, mid.y, d.magnitude + 14, 18, solid, new Color(tone.r, tone.g, tone.b, .28f), turn);
                    last = to;
                }
            }
            lines.End();
        }

        int cycleStep;
        void NextLine()
        {
            cycleAt = Time.unscaledTime + 1.15f;
            cycleStep = (cycleStep + 1) % (cycle.Count + 1);
            if (cycleStep == cycle.Count) { DrawLines(cycle, -1); foreach (var p in grid) if (p != null) p.Dim = 1; return; }
            DrawLines(cycle, cycleStep);
            foreach (var p in grid) if (p != null) p.Dim = Array.IndexOf(cycle[cycleStep].Cells, p.Cell) >= 0 ? 1 : .5f;
        }

        void StopCycle()
        {
            cycle = null;
            lines.Clear();
            foreach (var p in grid) if (p != null) { p.Dim = 1; p.Glow = 0; p.Scale = 1; }
        }

        // ---------- Dönüş sonu özellikleri ----------

        IEnumerator Extras(SlotSpin spin, long before)
        {
            long after = before + spin.Pay;
            if (G is AnywhereSlot any && any.Extra != AnywhereExtra.Ladder && spin.Factor > 1 && roundPay > before) yield return Multiply(spin, any.Extra == AnywhereExtra.Orbs && free, after);
            else if (G is FruitSlot && free && spin.Pay > 0) { Badge(spin.Factor, true); ScreenSound.Play("carpan", .8f); Rise(World(new Vector2(0, 60)), "x" + spin.Factor, 96, over); yield return Wait(.6f); }
            else if (G is FishingSlot && spin.Collectors > 0) yield return Net(spin);
            else if (gold && free && ReferenceEquals(spin, round.Spins[^1])) yield return Pay(spin);
            int scatters = 0;
            if (!free) foreach (var p in grid) if (p != null && p.Symbol == G.Scatter) scatters++;
            if (!free && G.ScatterPay(scatters) > 0 && scatters >= G.ScatterNeed)
            {
                ShowWin(after);
                Rise(World(new Vector2(0, 40)), ScreenKit.Cash((long)G.ScatterPay(scatters) * Bet / 100), 74, over);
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
                Sparks.Burst(World(p.At), SlotLook.Tint(Id, p.Symbol), cw * .7f, 10);
                Shake(5);
                p.Glow = 1;
                var from = World(p.At);
                var fly = BigNumber.On(over, from.x, from.y, 54);
                fly.Value = p.Value + "x";
                yield return Over(.34f, t =>
                {
                    ((RectTransform)fly.transform).anchoredPosition = Vector2.Lerp(from, World(default), ScreenKit.InOut(t)) + Vector2.up * 60 * Mathf.Sin(t * Mathf.PI);
                    if (t < 1) Sparks.Trail(((RectTransform)fly.transform).anchoredPosition, new Color(1, .8f, .3f, .6f), 50);
                });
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
                }
                if (sum > 0)
                {
                    long pay = sum * 100 * spin.Factor;
                    Rise(World(man.At), ScreenKit.Cash(pay * Bet / 100), 64, over);
                    roundPay += pay;
                    ShowWin(roundPay);
                    ScreenSound.Play("kazan0", .8f);
                    yield return Wait(.35f);
                }
                man.Glow = 0;
            }
            Meter(spin);
        }

        // Küplerin hepsi sırayla kazanca sayılır.
        IEnumerator Pay(SlotSpin spin)
        {
            long sum = 0;
            int n = 0;
            leftNumber.Value = "0";
            foreach (var p in grid)
            {
                if (p == null || p.Value == 0) continue;
                sum += p.Value;
                n++;
                ScreenSound.Play("para", .6f, 1 + n * .03f);
                Sparks.Coins(World(p.At), 5, 620, 40, 1.2f);
                Sparks.Flash(World(p.At), new Color(1, .85f, .4f, .9f), cw * 1.5f);
                p.Glow = .8f;
                ShowWin(roundPay + sum * 100);
                yield return Over(.17f, t => p.Scale = 1 + .2f * Mathf.Sin(t * Mathf.PI));
            }
            if (spin.Added > 0)
            {
                ScreenSound.Play("bonus");
                Shake(20);
                Sparks.Confetti(W, H / 2, 120);
                Rise(World(default), GoldSlot.Grand + "x", 130, over);
                yield return Wait(1.6f);
            }
        }
    }
}
