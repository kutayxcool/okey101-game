using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    // Dördüncü slot grubunun olayları: trenin yolcuları, kayan yosun, uzayan makara, gökkuşağının açtığı altınlar,
    // tahtada gezen yılan, açılan kasalar ve kovandan çıkan arılar.
    internal sealed partial class SlotScreen
    {
        /// <summary>Hücreyi boşluksuz dolduran kapak: yosun ve kasa kapısı.</summary>
        bool Lid(int symbol) => symbol >= 0 && symbol == G.Lock && G is SharkSlot or BankSlot;

        /// <summary>Satın alınan özellik kilitle ve kazan mı?</summary>
        bool Locks => gold || G is TrainSlot;

        static readonly Color coinGold = new(1, .82f, .30f);

        // Özelliğin sayacı kart kutusunda durur: yılanın boyu, külçeler, kovan, yollar ve altın kareler.
        void Tally(int n, bool pop = false)
        {
            string title, number, note;
            switch (G)
            {
                case SnakeSlot: (title, number, note) = ("YILANIN BOYU", n.ToString(), "her 3 fare bir dönüş"); break;
                case BankSlot:
                    int reels = Mathf.Min(5, n / BankSlot.BarsPerVault);
                    (title, number, note) = ("KÜLÇE", reels == 5 ? n.ToString() : $"{n % BankSlot.BarsPerVault}/{BankSlot.BarsPerVault}", reels == 0 ? "dolunca bir makara kasa olur" : $"{reels} makara kasa");
                    break;
                case HiveSlot: (title, number, note) = ("KOVAN", $"{n % HiveSlot.HiveSize}/{HiveSlot.HiveSize}", "dolunca arılar saçılır"); break;
                case RaccoonSlot: (title, number, note) = ("ALTIN KARE", n.ToString(), "gökkuşağı açar"); break;
                default: return;
            }
            badge.gameObject.SetActive(true);
            badgeTitle.text = title;
            badgeNumber.Value = number;
            badgeNote.text = note;
            if (!pop) return;
            Punch.Hit(badgeNumber, .4f);
            Sparks.Flash(badge.anchoredPosition, new Color(1, .8f, .3f, .8f), 280);
        }

        // Dönüş başlarken sayaç bir önceki dönüşten kaldığı yerdedir.
        void Hunt(SlotSpin spin)
        {
            var first = spin.Frames[0];
            drift.Clear();
            if (!free) { weeds.Clear(); vaults = 0; return; }
            switch (G)
            {
                case SnakeSlot: Tally(first.Acts.Count > 0 ? first.Acts[0].Cells.Length : 0); break;
                case BankSlot: vaults = Mathf.Min(vaultOrder.Length, first.Meter / BankSlot.BarsPerVault); Tally(first.Meter); break;
                case HiveSlot: Settled(spin.Index == 1); if (spin.Index == 1) Tally(bees = 0); break;
                case RaccoonSlot: spots = first.Spots; Tally(Golden()); break;
                case TrainSlot: ScreenSound.Play("tren", .8f); leftNumber.Value = first.Meter.ToString(); break;
            }
        }

        int Golden() { int n = 0; if (spots != null) foreach (int s in spots) if (s > 0) n++; return n; }

        // ---------- Para Treni ----------

        // Seferin bir karesi: boş vagonlar döner, yolcular işini yapar, sonunda yükler ödenir.
        IEnumerator Ride(SlotFrame f, SlotSpin spin)
        {
            if (f.Wins.Count > 0) { yield return Freight(spin); yield break; }
            if (f.Acts.Count > 0) { yield return Perform(f); Sync(f); yield break; }
            leftNumber.Value = Mathf.Max(0, int.Parse(leftNumber.Value) - 1).ToString();
            yield return Wait(.2f);
            yield return Reel(f, true);
            if (f.Meter < TrainSlot.Lives) { yield return Wait(.12f); yield break; }
            leftNumber.Value = f.Meter.ToString();         // yeni yük hakları tazeler
            Punch.Hit(leftNumber, .4f);
            ScreenSound.Play("tren", .6f);
            yield return Wait(.25f);
        }

        // Katlayan kendi yükünü ötekilerin her birine ekler.
        IEnumerator Share(SlotAct a)
        {
            var man = grid[a.Cell];
            if (man == null) yield break;
            Say($"KATLAYAN  +{a.Value}");
            ScreenSound.Play("yildiz", .8f);
            StartCoroutine(Hop(a.Cell));
            Sparks.Wave(World(man.At), Tint(man), bw * .5f, .6f);
            yield return Wait(.30f);
            int n = 0;
            foreach (int cell in a.Cells)
            {
                var p = grid[cell];
                if (p == null) continue;
                StartCoroutine(One(p, n++));
                yield return Wait(.07f);
            }
            yield return Wait(.45f);
            IEnumerator One(Piece p, int k)
            {
                yield return Comet(World(man.At), World(p.At), .24f, new Color(1, .82f, .35f, .85f), 50, 50);
                p.Value += a.Value;
                p.Since = 0;
                p.Power = .7f;
                ScreenSound.Play("carpan", .5f, 1 + Mathf.Min(.6f, k * .06f));
                Rise(World(p.At), "+" + a.Value, 44, over);
                yield return Over(.2f, t => p.Flash = .8f * (1 - t));
            }
        }

        // Nişancı birkaç yüke ateş eder, vurduğu iki katına çıkar.
        IEnumerator Aim(SlotAct a)
        {
            var man = grid[a.Cell];
            if (man == null) yield break;
            Say("NİŞANCI  x2");
            StartCoroutine(Hop(a.Cell));
            yield return Wait(.35f);
            foreach (int cell in a.Cells)
            {
                var p = grid[cell];
                if (p == null) continue;
                Vector2 from = World(man.At), to = World(p.At);
                ScreenSound.Play("silah", .75f, Random.Range(.94f, 1.08f));
                man.Flash = .7f;
                man.Since = 0;
                man.Power = .6f;
                Shake(6);
                Sparks.Flash(from, ScreenKit.Hex("FFD06A"), cw * 1.4f, .25f);
                Sparks.Smoke(from, Vector2.up * 60, cw * .6f);
                Sparks.Spray(from, (to - from).normalized, .10f, 5, (to - from).magnitude * 5, ScreenKit.Hex("FFE8A0"), cw * .3f);
                Sparks.Wave(to, ScreenKit.Hex("FF5A3A"), cw * 1.5f, .35f);
                Sparks.Spray(to, Vector2.up, 3.14f, 9, cw * 4.5f, coinGold, cw * .26f);
                p.Value *= a.Value;
                p.Since = 0;
                p.Power = .9f;
                Rise(to, "x2", 50, over);
                yield return Over(.20f, t => { man.Flash = .7f * (1 - t); p.Flash = 1 - t; });
                man.Flash = p.Flash = 0;
            }
            yield return Wait(.15f);
        }

        // Vagonlar sırayla ödenir; tren baştan sona doluysa ikramiyesi de gelir.
        IEnumerator Freight(SlotSpin spin)
        {
            leftNumber.Value = "0";
            yield return Wait(.3f);
            if (spin.Prize > 0) Say("TREN DOLDU!");
            yield return Pay(spin.Prize);
        }

        // ---------- Köpekbalığı Dalışı: yosun ----------

        readonly HashSet<int> weeds = new();               // son karede yosunun kapladığı hücreler
        readonly List<Piece> drift = new();                // makaralar dönerken bir sıra kayan yosunlar

        /// <summary>Yosun geri kapanır ve makaralar dönerken aşağı süzülür.</summary>
        IEnumerator Creep(SlotFrame f)
        {
            drift.Clear();
            var now = new HashSet<int>();
            for (int i = 0; i < f.Grid.Length; i++) if (f.Grid[i] == G.Lock) now.Add(i);
            if (now.Count == 0 && weeds.Count == 0) yield break;
            void Add(int cell, Vector2 from, Vector2 to, bool grown) => drift.Add(new Piece { Symbol = G.Lock, Cell = cell, At = from, To = to, Side = Mathf.Min(cw, ch) * .95f, Scale = grown ? 0 : 1 });
            var step = Vector2.up * ch;
            foreach (int old in weeds)
            {
                bool stays = old % G.Rows < G.Rows - 1;
                Add(stays ? old + 1 : -1, Spot(old), Spot(old) - step, true);
            }
            for (int c = 0; c < G.Reels; c++)
            {
                int count = 0;
                bool had = false;
                for (int r = 0; r < G.Rows; r++) { if (now.Contains(c * G.Rows + r)) count++; had |= weeds.Contains(c * G.Rows + r); }
                for (int r = 0; r < G.Rows; r++)
                {
                    int cell = c * G.Rows + r;
                    if (!now.Contains(cell) || had && r > 0) continue;
                    Add(cell, Spot(cell) + step * (had ? 1 : count), Spot(cell), false);
                }
            }
            if (weeds.Count > 0)
            {
                // Açılan kareler yeniden yosunla örtülür.
                ScreenSound.Play("civil", .5f, .8f);
                held.AddRange(drift);
                yield return Over(.22f, t => { foreach (var p in drift) if (p.Scale < 1 || t >= 1) p.Scale = Mathf.Max(p.Scale, ScreenKit.Back(t)); });
                foreach (var p in drift) p.Scale = 1;
                held.Clear();
            }
            weeds.Clear();
            StartCoroutine(Slide(drift.ToArray()));
            IEnumerator Slide(Piece[] all)
            {
                var from = System.Array.ConvertAll(all, p => p.At);
                ScreenSound.Play("itis", .5f, .7f);
                yield return Over(.36f, t => { for (int i = 0; i < all.Length; i++) all[i].At = Vector2.Lerp(from[i], all[i].To, ScreenKit.InOut(t)); });
                foreach (var p in all) if (p.Cell >= 0) Sparks.Spray(World(p.At + Vector2.down * ch * .4f), Vector2.down, 1, 2, cw * 1.6f, ScreenKit.Hex("5AE0A0"), 24);
            }
        }

        // Kapaklar açılır, hepsinin altından aynı simge çıkar. Yosun yana sıyrılır, kasa kapısı döner ve savrulur.
        IEnumerator Unveil(SlotAct a, SlotFrame f)
        {
            bool vault = G is BankSlot, rich = a.Value == G.Special;
            if (!vault) { weeds.Clear(); foreach (int c in a.Cells) weeds.Add(c); }
            var doors = new List<Piece>();
            foreach (int cell in a.Cells) if (grid[cell] is { } p) doors.Add(p);
            var tone = look.Tint(a.Value, 1);
            ScreenSound.Play(vault ? "kapak" : "gerilim", .6f, vault ? .8f : 1.4f);
            var from = doors.ConvertAll(p => p.At);
            yield return Over(rich ? .62f : .40f, t =>
            {
                for (int i = 0; i < doors.Count; i++)
                {
                    if (vault) doors[i].Turn = -1.57f * ScreenKit.InOut(t);
                    else doors[i].At = from[i] + new Vector2(cw * .045f * Mathf.Sin(t * 40 + i), 0);
                    doors[i].Flash = .45f * t * t;
                }
            });
            ScreenSound.Play(vault ? "kasa" : "vin", .8f);
            if (rich) { ScreenSound.Play("kazan1", .8f); Shake(14); Say("ALTIN KÖPEKBALIĞI!"); } else { ScreenSound.Play("sacilim2", .6f); Shake(5); }
            for (int i = 0; i < doors.Count; i++)
            {
                doors[i].At = from[i];
                held.Add(doors[i]);
                int cell = a.Cells[i];
                var p = Put(cell, f.Grid[cell], ValueOf(f, cell));
                p.Scale = .3f;
                Sparks.Flash(World(p.At), tone, cw * 1.6f, .45f);
                Sparks.Spray(World(p.At), Vector2.up, 3.14f, rich ? 9 : 5, cw * 4, tone, cw * .26f);
            }
            yield return Over(.40f, t =>
            {
                float q = ScreenKit.InOut(t);
                for (int i = 0; i < doors.Count; i++)
                {
                    var d = doors[i];
                    float way = (a.Cells[i] / G.Rows + i) % 2 == 0 ? 1 : -1;
                    d.At = from[i] + (vault ? new Vector2(way * cw * .75f * q, 0) : new Vector2(way * cw * .5f * q, -ch * .25f * q));
                    d.Scale = 1 - .45f * q;
                    d.Alpha = 1 - q;
                    d.Turn = vault ? -1.57f - 1.4f * q : way * .5f * q;
                    d.Flash = 0;
                    var p = grid[a.Cells[i]];
                    p.Scale = Mathf.LerpUnclamped(.3f, 1, ScreenKit.Back(t));
                    p.Flash = 1 - ScreenKit.Out(t * 1.3f);
                    p.Shine = Mathf.Clamp01(t);
                }
            });
            foreach (var d in doors) held.Remove(d);
            foreach (int cell in a.Cells) { grid[cell].Scale = 1; grid[cell].Shine = grid[cell].Flash = 0; }
            yield return Wait(.12f);
        }

        // ---------- Beyaz Tavşan ----------

        // Pasta yenir, makarası alttan bir sıra uzar; en uzun hâline gelen makara ışıldar.
        IEnumerator Cakes(SlotAct a, SlotFrame f)
        {
            var before = heights;
            var cream = ScreenKit.Hex("FFC8E8");
            ScreenSound.Play("civil", .7f, 1.1f);
            yield return Over(.34f, t => { foreach (int cell in a.Cells) if (grid[cell] is { } p) { p.Scale = 1 + .22f * ScreenKit.Back(t); p.Turn = .12f * Mathf.Sin(t * 26); p.Glow = t; } });
            // Üç lokmada biter.
            for (int k = 0; k < 3; k++)
            {
                ScreenSound.Play("ezil", .6f, 1.1f + .15f * k);
                foreach (int cell in a.Cells)
                {
                    var p = grid[cell];
                    if (p == null) continue;
                    Sparks.Spray(World(p.At + new Vector2((k - 1) * p.Side * .2f, p.Side * .1f)), Vector2.up, 2.6f, 8, cw * 3.6f, k == 1 ? ScreenKit.Hex("FF6A9A") : cream, cw * .22f);
                }
                yield return Over(.13f, t => { foreach (int cell in a.Cells) if (grid[cell] is { } p) { p.Scale = 1.22f - .30f * (k + t); p.Turn = (k % 2 == 0 ? .2f : -.2f) * Mathf.Sin(t * Mathf.PI); } });
            }
            var grown = new List<int>();
            foreach (int cell in a.Cells)
            {
                Break(cell, 2);
                grown.Add(cell / G.Rows);
            }
            // Makaradaki simgeler sıkışır, yenisi alttan yükselir.
            var moves = new List<(Piece p, Vector2 at, float side, Vector2 to, float small)>();
            var old = new Dictionary<Piece, (Vector2, float)>();
            foreach (int c in grown) for (int r = 0; r < before[c]; r++) if (grid[c * G.Rows + r] is { } p) old[p] = (p.At, p.Side);
            heights = f.Heights;
            foreach (int c in grown)
            {
                float small = Mathf.Min(cw, CellH(c)) * .95f;
                for (int r = 0; r < Rows(c); r++)
                {
                    int cell = c * G.Rows + r;
                    var p = grid[cell];
                    if (p == null)
                    {
                        p = Put(cell, f.Grid[cell]);
                        if (r < before[c]) p.Scale = 0;
                        else { p.At = p.To + Vector2.down * CellH(c) * 1.1f; old[p] = (p.At, p.Side); }
                    }
                    var (at, side) = old.TryGetValue(p, out var was) ? was : (p.At, p.Side);
                    moves.Add((p, at, side, Spot(cell), small));
                }
            }
            ScreenSound.Play("doldur", .8f, 1.1f);
            yield return Over(.42f, t =>
            {
                float q = ScreenKit.Back(t);
                foreach (var (p, at, side, to, small) in moves)
                {
                    p.At = Vector2.LerpUnclamped(at, to, q);
                    p.Side = Mathf.Lerp(side, small, ScreenKit.Out(t));
                    if (p.Scale < 1) p.Scale = Mathf.Min(1, ScreenKit.Back(t));
                }
            });
            bool full = false;
            foreach (var (p, _, _, to, small) in moves) { p.At = p.To = to; p.Side = small; p.Scale = 1; }
            foreach (int c in grown)
            {
                Dust(c);
                Rise(World(new Vector2(ColX(c), -bh * .30f)), "+1", 46, over);
                if (Rows(c) < G.Rows) continue;
                full = true;
                Sparks.Firework(World(new Vector2(ColX(c), 0)), ScreenKit.Hex("FFD84A"), bh * .4f, 30);
                Sparks.Spray(World(new Vector2(ColX(c), -bh / 2)), Vector2.up, .35f, 24, bh * 2.2f, ScreenKit.Hex("FFE08A"), 44);
            }
            if (full) { Say("MAKARA EN UZUN BOYUNDA"); ScreenSound.Play("kazan1", .8f); Shake(12); }
            yield return Wait(.2f);
        }

        // Renkli duman halkaları tahtadan geçer, değdikleri yer joker olur.
        IEnumerator Puffs(SlotAct a)
        {
            ScreenSound.Play("vin", .5f, .6f);
            for (int i = 0; i < 14; i++) Sparks.Smoke(World(new Vector2(-bw * .55f, Random.Range(-.4f, .4f) * bh)), new Vector2(Random.Range(380, 900), Random.Range(-60, 60)), cw * Random.Range(1f, 1.9f), 1.4f);
            yield return Wait(.30f);
            int k = 0;
            foreach (int cell in a.Cells)
            {
                var to = World(Spot(cell));
                var tone = papers[k % papers.Length];
                Sparks.Wave(to, tone, cw * 1.8f, .5f);
                for (int i = 0; i < 3; i++) Sparks.Smoke(to, Random.insideUnitCircle * 70, cw * .9f);
                Break(cell, 2);
                ScreenSound.Play("sacilim" + Mathf.Min(4, k++), .6f);
                StartCoroutine(Bloom(Put(cell, G.Wild), .32f));
                yield return Wait(.11f);
            }
            yield return Wait(.3f);
        }

        // ---------- Rakun Soyguncu ----------

        static readonly string[] arcTones = { "FF3A4A", "FF9A2A", "FFE03A", "4AE06A", "3AA8FF", "9A5AFF" };

        // Gökkuşağı altın karelere uzanır; kareler döner, altından para, yonca ya da çömlek çıkar.
        IEnumerator Treasure(SlotAct a, SlotFrame f)
        {
            if (a.Value == 0)
            {
                int from = System.Array.FindIndex(grid, p => p != null && p.Symbol == G.Special);
                Say("GÖKKUŞAĞI!");
                ScreenSound.Play("yildiz", .9f);
                if (from >= 0)
                {
                    StartCoroutine(Hop(from));
                    var at = World(grid[from].At);
                    for (int i = 0; i < arcTones.Length; i++) Sparks.Wave(at, ScreenKit.Hex(arcTones[i]), cw * (2 + 1.1f * i), .5f + .08f * i);
                    yield return Wait(.35f);
                    for (int i = 0; i < a.Cells.Length; i++) { StartCoroutine(Comet(at, World(Spot(a.Cells[i])), .34f, ScreenKit.Hex(arcTones[i % arcTones.Length], .9f), 58, 130)); yield return Wait(.03f); }
                    yield return Wait(.34f);
                }
            }
            else
            {
                Say("KARELER YENİDEN AÇILIYOR");
                yield return Wait(.45f);
            }
            float each = Mathf.Clamp(1.1f / a.Cells.Length, .045f, .12f);
            int left = a.Cells.Length, n = 0;
            foreach (int cell in a.Cells)
            {
                StartCoroutine(Flip(cell, n++));
                yield return Wait(each);
            }
            while (left > 0) yield return null;
            yield return Wait(.15f);
            IEnumerator Flip(int cell, int k)
            {
                var old = grid[cell];
                if (old != null) { old.Value = 0; yield return Over(.10f, t => { old.Scale = 1 - .8f * t; old.Turn = 1.6f * t; old.Flash = t; }); }
                int symbol = f.Grid[cell], value = ValueOf(f, cell);
                var p = Put(cell, symbol, value);
                bool rich = symbol != RaccoonSlot.Coin || value >= 25;
                ScreenSound.Play(symbol == RaccoonSlot.Pot ? "kutuac" : symbol == RaccoonSlot.Clover ? "yildiz" : "para", rich ? .7f : .45f, 1 + Mathf.Min(.6f, k * .03f));
                if (rich) { Sparks.Firework(World(p.At), Tint(p), cw, 18); Shake(5); }
                yield return Bloom(p, .26f, rich ? 1.3f : .8f);
                left--;
            }
        }

        // Yonca çevresindeki paraları katlar.
        IEnumerator Leaves(SlotAct a)
        {
            var clover = grid[a.Cell];
            if (clover == null) yield break;
            StartCoroutine(Hop(a.Cell));
            ScreenSound.Play("carpan", .7f);
            Sparks.Wave(World(clover.At), ScreenKit.Hex("6AF08A"), cw * 4, .5f);
            foreach (int cell in a.Cells) if (grid[cell] is { } p) Sparks.Spray(World(clover.At), (p.At - clover.At).normalized, .15f, 4, (p.At - clover.At).magnitude * 4, ScreenKit.Hex("8AF0A0"), cw * .28f);
            yield return Wait(.16f);
            foreach (int cell in a.Cells)
            {
                if (grid[cell] is not { } p) continue;
                p.Value *= a.Value;
                p.Since = 0;
                p.Power = .8f;
                Rise(World(p.At), "x" + a.Value, 42, over);
            }
            yield return Over(.30f, t => { foreach (int cell in a.Cells) if (grid[cell] is { } p) p.Flash = .9f * (1 - t); });
        }

        // Çömlek bu açılışın paralarını içine alır.
        IEnumerator Cauldron(SlotAct a)
        {
            var pot = grid[a.Cell];
            if (pot == null) yield break;
            ScreenSound.Play("vin", .8f);
            StartCoroutine(Hop(a.Cell));
            Sparks.Wave(World(pot.At), coinGold, cw * 5, .7f);
            int n = 0;
            foreach (int cell in a.Cells)
            {
                if (grid[cell] is not { } p || p == pot || p.Symbol != RaccoonSlot.Coin || p.Value == 0) continue;
                pot.Value += p.Value;
                p.Value = 0;
                pot.Since = 0;
                pot.Power = .5f;
                ScreenSound.Play("para", .5f, 1 + Mathf.Min(.7f, n++ * .05f));
                yield return Comet(World(p.At), World(pot.At), .10f, ScreenKit.Hex("FFD873", .85f), 46, 40);
            }
            pot.Value = a.Value;
            ScreenSound.Play("kazan0", .8f);
            Rise(World(pot.At), ScreenKit.Coins(a.Value * 100L * Bet), 72, over);
            Sparks.Coins(World(pot.At), 14, H * .8f, 46, 1);
            yield return Over(.4f, t => { pot.Glow = 1 - t; pot.Scale = 1 + .25f * Mathf.Sin(t * Mathf.PI); });
            pot.Scale = 1;
            pot.Glow = 0;
        }

        // ---------- Yılan Meydanı ----------

        readonly List<int> snake = new();                  // baş önde
        readonly List<int> trail = new();                  // yılanın üstünden geçtiği yol, baştan kuyruğa
        float crawl, length;                               // başın yoldaki yeri ve gövdenin boyu (kare)
        float snakeSize = 1;

        bool Coiled(int cell) => snake.Count > 0 && snake.Contains(cell);

        Vector2 Along(float at)
        {
            at = Mathf.Clamp(at, 0, trail.Count - 1);
            int i = Mathf.Min((int)at, trail.Count - 2);
            return trail.Count == 1 ? Spot(trail[0]) : Vector2.Lerp(Spot(trail[i]), Spot(trail[i + 1]), at - i);
        }

        // Gövde kuyruktan başa doğru halka halka çizilir, dalgalanarak ilerler.
        void Snake()
        {
            if (trail.Count == 0 || length <= 0) return;
            const float gap = .25f;
            float now = Time.unscaledTime, side = Mathf.Min(cw, ch);
            int rings = Mathf.Max(0, Mathf.RoundToInt((length - 1) / gap));
            var skin = QuadSheet.Cell(((SnakeSlot)G).Special + 1, 4, AtlasRows(art.mainTexture));
            float lit = 1, flash = 0, grey = 0;
            foreach (int cell in snake) if (cell < grid.Length && grid[cell] is { } p) { lit = Mathf.Min(lit, p.Dim); flash = Mathf.Max(flash, p.Flash); grey = Mathf.Max(grey, p.Grey); }
            if (snake.Exists(c => c < grid.Length && grid[c] is { Dim: >= 1 })) { lit = 1; grey = 0; }
            var tone = look.Tint(G.Wild);
            for (int pass = 0; pass < 2; pass++)
                for (int k = rings; k >= 1; k--)
                {
                    float at = crawl + k * gap, thin = Mathf.Clamp01((rings - k + 1) / 5f), size = side * (.40f + .22f * thin) * snakeSize;
                    var spot = Along(at);
                    var ahead = Along(at - .1f) - Along(at + .1f);
                    float wave = Mathf.Sin(now * 5 - k * .9f) * side * .035f, turn = ahead.sqrMagnitude > .01f ? Mathf.Atan2(ahead.y, ahead.x) : 0;
                    spot += Vector2.Perpendicular(ahead.normalized) * wave;
                    if (pass == 0) { art.Add(spot.x + size * .06f, spot.y - size * .12f, size * 1.06f, size * 1.06f, skin, new Color(0, 0, 0, .34f), turn, default); continue; }
                    float shade = lit * (k % 2 == 0 ? 1 : .86f);
                    art.Add(spot.x, spot.y, size, size, skin, new Color(shade, shade, shade, 1), turn, new Vector4(0, 0, flash, grey));
                }
            var head = Along(crawl);
            var c2 = tone;
            c2.a = .35f;
            glow.Add(head.x, head.y, side * 1.7f, side * 1.7f, QuadSheet.Cell(0, 4, 4), c2);
            float big = side * 1.06f * snakeSize * (1 + .02f * Mathf.Sin(now * 5));
            Symbol(G.Wild, head.x, head.y, big, big, lit, 1, .05f * Mathf.Sin(now * 3.4f), new Vector4(0, 0, flash, grey));
        }

        void Coil(int[] body)
        {
            snake.Clear();
            snake.AddRange(body);
            trail.Clear();
            trail.AddRange(body);
            crawl = 0;
            length = body.Length;
            snakeSize = 1;
        }

        void Uncoil() { snake.Clear(); trail.Clear(); length = 0; }

        /// <summary>Makaralar kalkmadan yılan yerindedir; ilk bedava dönüşte topraktan çıkar.</summary>
        IEnumerator Nest(SlotFrame f)
        {
            if (!free) { Uncoil(); yield break; }
            if (snake.Count > 0 || f.Acts.Count == 0) yield break;
            Coil(f.Acts[0].Cells);
            ScreenSound.Play("tisla", .8f);
            foreach (int cell in snake) Sparks.Smoke(World(Spot(cell)), Vector2.up * 60, cw);
            yield return Over(.45f, t => snakeSize = ScreenKit.Back(t));
            snakeSize = 1;
        }

        // Yılan ilerler: yolundaki fareleri yutar, geçtiği yer joker olur, kuyruğunun bıraktığı yerde yeni simge belirir.
        IEnumerator Slither(SlotAct a, SlotFrame f)
        {
            var next = a.Cells;
            if (snake.Count == next.Length && !snake.Exists(c => System.Array.IndexOf(next, c) != snake.IndexOf(c))) yield break;
            var old = snake.ToArray();
            if (old.Length == 0) old = new[] { next[^1] };     // ana oyunda yılan kendi kuyruğunun yerinden çıkar
            int moved = System.Array.IndexOf(next, old[0]);
            bool turned = moved < 0 && old.Length > 1 && (moved = System.Array.IndexOf(next, old[^1])) >= 0;
            if (turned) System.Array.Reverse(old);
            for (int i = 0; moved >= 0 && i + moved < next.Length && i < old.Length; i++) if (next[i + moved] != old[i]) moved = -1;
            if (moved < 0)
            {
                // Sıkışan yılan toprağa dalar, başka yerden çıkar.
                ScreenSound.Play("tisla", .6f, .9f);
                foreach (int c in snake) Sparks.Smoke(World(Spot(c)), Vector2.up * 50, cw);
                yield return Over(.18f, t => snakeSize = 1 - t);
                Cover(next, f);
                Coil(next);
                yield return Over(.28f, t => snakeSize = ScreenKit.Back(t));
                snakeSize = 1;
                yield return Wait(.15f);
                yield break;
            }
            trail.Clear();
            for (int i = 0; i < moved; i++) trail.Add(next[i]);
            trail.AddRange(old);
            snake.Clear();
            snake.AddRange(old);
            float from = old.Length, to = next.Length;
            crawl = moved;
            length = from;
            snakeSize = 1;
            int eaten = 0, seen = moved;
            ScreenSound.Play("vin", .35f, .7f);
            yield return Over(.17f * moved + .08f, t =>
            {
                crawl = moved * (1 - t);
                length = Mathf.Lerp(from, to, t);
                while (seen > 0 && crawl <= seen - 1 + .45f)
                {
                    int cell = trail[--seen];
                    bool mouse = grid[cell]?.Symbol == G.Special;
                    if (mouse)
                    {
                        eaten++;
                        ScreenSound.Play("ezil", .7f, 1.2f + .1f * eaten);
                        ScreenSound.Play("carpan", .5f);
                        Rise(World(Spot(cell)), "+1", 48, over);
                        Sparks.Burst(World(Spot(cell)), ScreenKit.Hex("8AF06A"), cw * .6f, 8);
                        if (free) Tally((int)from + eaten, true);
                    }
                    Break(cell, 2);
                    Put(cell, G.Wild);
                    snake.Insert(0, cell);
                }
                if (t < 1) Sparks.Trail(World(Along(crawl)), look.Tint(G.Wild) * new Color(1, 1, 1, .4f), cw * .5f);
            });
            Cover(next, f);
            Coil(next);
            yield return Wait(.18f);
        }

        // Yılanın bıraktığı kareler yeni simgesini gösterir, kapladıkları joker olur.
        void Cover(int[] body, SlotFrame f)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                bool under = System.Array.IndexOf(body, i) >= 0;
                if (under) { if (grid[i]?.Symbol != G.Wild) Put(i, G.Wild); }
                else if (grid[i]?.Symbol != f.Grid[i]) StartCoroutine(Bloom(Put(i, f.Grid[i], ValueOf(f, i)), .26f, .6f));
            }
        }

        // ---------- Banka Soygunu ----------

        static readonly int[] vaultOrder = { 1, 2, 0, 3, 4 };

        // Kasaya dönmüş makaraların arkasında altın çerçeve yanar.
        int vaults;
        void Vaults()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < vaults; i++)
            {
                float x = ColX(vaultOrder[i]);
                tiles.Add(x, 0, cw - 4, bh - 4, new Vector4(0, 0, 1, 1), new Color(1, .78f, .25f, .22f + .07f * Mathf.Sin(now * 3 + i)));
                glow.Add(x, 0, cw * 1.7f, bh * 1.25f, QuadSheet.Cell(0, 4, 4), new Color(1, .7f, .2f, .16f));
            }
        }

        // Külçeler sayaca uçar; her üçüncüsü bir makarayı kasaya çevirir.
        IEnumerator Loot(SlotAct a)
        {
            int had = a.Value - a.Cells.Length;
            foreach (int cell in a.Cells)
            {
                var p = grid[cell];
                if (p == null) continue;
                Vector2 from = World(p.At), to = badge.anchoredPosition;
                ScreenSound.Play("cek", .6f);
                p.Glow = 1;
                var fly = Symbol(over, Id, G.Special, from.x, from.y, p.Side);
                yield return Over(.34f, t =>
                {
                    float q = ScreenKit.InOut(t);
                    fly.rectTransform.anchoredPosition = Vector2.Lerp(from, to, q) + Vector2.up * 90 * Mathf.Sin(q * Mathf.PI);
                    fly.rectTransform.localScale = Vector3.one * (1.2f - .6f * q);
                    fly.rectTransform.localRotation = Quaternion.Euler(0, 0, 360 * q);
                    Sparks.Trail(fly.rectTransform.anchoredPosition, new Color(1, .85f, .4f, .5f), 50);
                });
                Destroy(fly.gameObject);
                p.Glow = 0;
                Tally(++had, true);
                ScreenSound.Play("carpan", .7f, 1 + .1f * (had % BankSlot.BarsPerVault));
                int now = Mathf.Min(vaultOrder.Length, had / BankSlot.BarsPerVault);
                if (now <= vaults) continue;
                vaults = now;
                float x = ColX(vaultOrder[now - 1]);
                Say("BİR MAKARA KASAYA DÖNDÜ");
                ScreenSound.Play("itis", .9f);
                ScreenSound.Play("kazan1", .7f);
                Shake(14);
                Kick(-9);
                Sparks.Spray(World(new Vector2(x, -bh / 2)), Vector2.up, .4f, 22, bh * 2, coinGold, 42);
                Sparks.Wave(World(new Vector2(x, 0)), coinGold, bh, .6f);
                yield return Wait(.45f);
            }
        }

        // ---------- Arı Kovanı ----------

        int bees;
        // Yeni konan arılar kovana bal taşır.
        IEnumerator Honey(int now)
        {
            if (now <= bees) { bees = now; yield break; }
            var fresh = new List<Piece>();
            foreach (var p in grid) if (p != null && p.Symbol == G.Wild && !settled.Contains(p.Cell)) fresh.Add(p);
            foreach (var p in fresh)
            {
                if (bees >= now) break;
                StartCoroutine(Hop(p.Cell));
                Sparks.Wave(World(p.At), Tint(p), cw * 1.8f, .4f);
                yield return Comet(World(p.At), badge.anchoredPosition, .30f, ScreenKit.Hex("FFB81E", .9f), 54, 110);
                bees++;
                Tally(bees, true);
                if (bees % HiveSlot.HiveSize == 0) { badgeNumber.Value = $"{HiveSlot.HiveSize}/{HiveSlot.HiveSize}"; Say("KOVAN DOLDU!"); ScreenSound.Play("kazan0", .8f); yield return Wait(.3f); }
                ScreenSound.Play("carpan", .55f, 1 + .08f * (bees % HiveSlot.HiveSize));
            }
            bees = now;
        }

        readonly HashSet<int> settled = new();             // önceki dönüşten kalan arılar
        void Settled(bool start)
        {
            settled.Clear();
            if (start) return;
            foreach (var p in grid) if (p != null && p.Symbol == G.Wild) settled.Add(p.Cell);
        }

        // Kovan patlar, arılar vızıldayarak uçup konar.
        IEnumerator Swarm(SlotAct a)
        {
            var from = free ? badge.anchoredPosition : World(new Vector2(0, bh * .1f));
            if (!free)
            {
                // Ana oyunda kovan tahtanın ortasına iner ve sallanır.
                var hive = Symbol(over, Id, G.Scatter, from.x, from.y + bh, cw * 1.9f);
                ScreenSound.Play("vin", .4f, .7f);
                yield return Over(.36f, t => hive.rectTransform.anchoredPosition = from + Vector2.up * (bh * (1 - ScreenKit.Bounce(t))));
                ScreenSound.Play("gerilim", .5f, 1.6f);
                yield return Over(.5f, t => { hive.rectTransform.localRotation = Quaternion.Euler(0, 0, 10 * Mathf.Sin(t * 46) * t); hive.rectTransform.localScale = Vector3.one * (1 + .15f * t); });
                Destroy(hive.gameObject);
            }
            ScreenSound.Play("patlama", .5f, 1.2f);
            Shake(10);
            Sparks.Firework(from, ScreenKit.Hex("FFB81E"), 220, 30);
            Sparks.Wave(from, ScreenKit.Hex("FFD84A"), cw * 4, .5f);
            int left = a.Cells.Length, k = 0;
            foreach (int cell in a.Cells) { StartCoroutine(Fly(cell, k++)); yield return Wait(.09f); }
            while (left > 0) yield return null;
            yield return Wait(.25f);
            if (free) Tally(bees);
            IEnumerator Fly(int cell, int n)
            {
                var to = World(Spot(cell));
                var bee = Symbol(over, Id, G.Wild, from.x, from.y, cw * .8f);
                float way = n % 2 == 0 ? 1 : -1;
                var aside = Vector2.Perpendicular((to - from).normalized) * way;
                yield return Over(.62f, t =>
                {
                    float q = ScreenKit.InOut(t);
                    bee.rectTransform.anchoredPosition = Vector2.Lerp(from, to, q) + aside * (Mathf.Sin(q * Mathf.PI) * 130 + Mathf.Sin(t * 26) * 18 * (1 - t));
                    bee.rectTransform.localRotation = Quaternion.Euler(0, 0, 16 * Mathf.Sin(t * 34));
                    bee.rectTransform.localScale = Vector3.one * (.6f + .55f * q);
                    if (t < 1) Sparks.Trail(bee.rectTransform.anchoredPosition, ScreenKit.Hex("FFD84A", .5f), 34);
                });
                Destroy(bee.gameObject);
                Break(cell, 2);
                ScreenSound.Play("viz", .55f, .95f + .04f * n);
                yield return Bloom(Put(cell, G.Wild), .28f);
                left--;
            }
        }
    }
}
