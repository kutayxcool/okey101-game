using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Tek parça dev simge (Obur Tavşan, Dev Meyveler), tahtanın altındaki basamaklar ve üçüncü grubun olayları:
    // ustanın sürprizleri, havuç yiyen tavşan, altın dokunuş ve yapışan simgeler.
    internal sealed partial class SlotScreen
    {
        // ---------- Dev simge: kapladığı hücreler ayrı çizilmez ----------

        Piece boss, gone;                                  // gone: yerini yenisine bırakıp düşen eski dev
        int veilAt, veilSize;                              // dev simgenin sol üst hücresi ve kenarı
        bool bossBusy;                                     // kendi hareketini yapıyor, hücrelerinin haline uymaz

        bool Veiled(int cell)
        {
            if (veilSize == 0) return Coiled(cell);        // yılanın altında kalan hücre
            int c = cell / G.Rows - veilAt / G.Rows, r = cell % G.Rows - veilAt % G.Rows;
            return c >= 0 && c < veilSize && r >= 0 && r < veilSize;
        }

        Vector2 BlockAt(int corner, int size) => (Spot(corner) + Spot(corner + (size - 1) * (G.Rows + 1))) / 2;
        float BlockSide(int size) => cw * size * .97f;

        void Bosses()
        {
            if (veilSize > 0 && tapes != null)
            {
                // Dev simgenin ineceği yer soluk soluk yanar.
                var at = BlockAt(veilAt, veilSize);
                var c = ScreenKit.Hex(accent, .16f + .10f * Mathf.Sin(Time.unscaledTime * 14));
                tiles.Add(at.x, at.y, cw * veilSize - 10, ch * veilSize - 10, new Vector4(0, 0, 1, 1), c);
            }
            if (gone != null) Draw(gone);
            if (boss == null) return;
            if (!bossBusy)
            {
                Piece lead = null;
                if (tapes == null) for (int i = 0; i < grid.Length; i++) if (Veiled(i) && grid[i] != null && (lead == null || grid[i].Dim > lead.Dim)) lead = grid[i];
                boss.Dim = lead?.Dim ?? 1;
                boss.Grey = lead?.Grey ?? 0;
                boss.Glow = lead?.Glow ?? 0;
                boss.Flash = lead?.Flash ?? 0;
                boss.Shine = lead?.Shine ?? 0;
                boss.Turn = (lead?.Turn ?? 0) * .4f;
                boss.Scale = 1 + ((lead?.Scale ?? 1) - 1) * .35f;
            }
            Draw(boss);
        }

        /// <summary>Makaralar kalkarken: eski dev meyve düşüp gider, tavşan yerinde bekler.</summary>
        void Veil(SlotFrame f)
        {
            if (boss != null && (G is GiantSlot || f.Size == 0))
            {
                gone = boss;
                boss = null;
                StartCoroutine(Sink());
            }
            (veilAt, veilSize) = (f.Block, f.Size);
        }

        IEnumerator Sink()
        {
            var p = gone;
            var from = p.At;
            p.Glow = p.Flash = p.Grey = 0;
            yield return Over(.32f, t =>
            {
                p.At = from + Vector2.down * (bh * 1.2f * t * t);
                p.Turn = .5f * t * t;
            });
            if (gone == p) gone = null;
        }

        // Açılışta duran dizilimin dev simgesi.
        void Seat(SlotFrame f)
        {
            (veilAt, veilSize) = (f.Block, f.Size);
            if (f.Size == 0) { boss = null; return; }
            var at = BlockAt(f.Block, f.Size);
            boss = new Piece { Symbol = f.Grid[f.Block], At = at, To = at, Side = BlockSide(f.Size) };
        }

        /// <summary>Makaralar durunca dev meyve boşluğa gümbürtüyle iner; tavşan eski yerinden zıplayıp konar.</summary>
        IEnumerator Descend(SlotFrame f)
        {
            int size = f.Size, symbol = f.Grid[f.Block];
            var to = BlockAt(f.Block, size);
            float side = BlockSide(size), force = size / 5f;
            var tone = look.Tint(symbol);
            bool hop = G is RabbitSlot && boss != null;
            boss ??= new Piece { At = new Vector2(to.x, bh / 2 + side * .6f), Side = side };
            bossBusy = true;
            boss.Symbol = symbol;
            boss.To = to;
            boss.Dim = boss.Scale = 1;
            boss.Grey = boss.Glow = boss.Flash = boss.Shine = 0;
            var from = boss.At;
            float was = boss.Side, high = hop ? bh * .34f : 0;
            ScreenSound.Play("vin", hop ? .4f : .25f, hop ? 1.35f : .8f);
            yield return Over(hop ? .42f : .30f, t =>
            {
                boss.At = Vector2.Lerp(from, to, hop ? t : t * t) + Vector2.up * (high * 4 * t * (1 - t));
                boss.Side = Mathf.Lerp(was, side, t);
                boss.Turn = hop ? .20f * Mathf.Sin(t * Mathf.PI * 2) : 0;
            });
            boss.Side = side;
            boss.Turn = 0;
            Touch(boss, 1);
            ScreenSound.Play(hop ? "ezil" : "patlama", .3f + .4f * force, hop ? 1.25f : 1.2f - .35f * force);
            Shake(4 + 3.4f * size);
            Kick(-4 - 2 * size);
            Sparks.Wave(World(to), tone, side * 1.6f, .5f);
            Sparks.Flash(World(to), Color.Lerp(tone, Color.white, .4f), side * 1.3f, .4f);
            Sparks.Spray(World(to + Vector2.down * side / 2), Vector2.up, 1.5f, 6 + size * 4, side * 1.4f + 300, tone, cw * .26f);
            int puffs = size + 2;
            for (int i = 0; i < puffs; i++)
                Sparks.Smoke(World(to + new Vector2((i / (puffs - 1f) - .5f) * side, -side * .48f)), new Vector2((i / (puffs - 1f) - .5f) * 320, Random.Range(20, 80)), cw * .9f);
            yield return Wait(.24f);
            bossBusy = false;
        }

        /// <summary>Kazandıran dev meyve ya da havuca doyan tavşan bir boy büyür; sonraki dönüşe bu boyla girer.</summary>
        IEnumerator Grow(int size)
        {
            if (boss == null) yield break;
            bossBusy = true;
            float was = boss.Side, side = BlockSide(size), room = Mathf.Max(0, bw / 2 - side / 2), tall = Mathf.Max(0, bh / 2 - side / 2);
            var from = boss.At;
            var to = new Vector2(Mathf.Clamp(from.x, -room, room), Mathf.Clamp(from.y, -tall, tall));
            var tone = Tint(boss);
            Rush = false;
            ScreenSound.Play("doldur", .7f, 1.1f);
            boss.Dim = 1;
            boss.Grey = 0;
            yield return Over(.45f, t =>
            {
                boss.Turn = .07f * Mathf.Sin(t * 40) * t;
                boss.Glow = t;
                boss.Flash = .5f * t * t;
                if (t < 1) Sparks.Trail(World(boss.At + Random.insideUnitCircle * was * .5f), tone, 50);
            });
            ScreenSound.Play("kazan1", .8f);
            Say((G is RabbitSlot ? "TAVŞAN BÜYÜDÜ  " : "MEYVE BÜYÜDÜ  ") + $"{size}x{size}");
            Shake(8 + 2 * size);
            Sparks.Firework(World(to), tone, side * .7f, 30);
            Sparks.Wave(World(to), Color.white, side * 2, .6f);
            yield return Over(.6f, t =>
            {
                boss.Side = Mathf.LerpUnclamped(was, side, ScreenKit.Back(t));
                boss.At = boss.To = Vector2.Lerp(from, to, t);
                boss.Turn = .12f * Mathf.Sin(t * Mathf.PI * 4) * (1 - t);
                boss.Flash = .7f * (1 - t);
                boss.Glow = 1 - t;
            });
            boss.Side = side;
            boss.Turn = boss.Flash = boss.Glow = 0;
            Climb(G is RabbitSlot ? size - 1 : size - 2, true);
            yield return Wait(.35f);
            bossBusy = false;
        }

        // ---------- Tahtanın altındaki basamaklar ----------

        RectTransform gauge;
        CanvasGroup[] rungs;
        Image[] rungLights;
        BigNumber[] rungNumbers;
        RectTransform bar;                                 // Mücevher Ustası'nın dolan çubuğu
        Text barText;
        float barWide;

        static bool Gauged(SlotGame g) => g is LadderSlot or JewelSlot or RabbitSlot or GiantSlot;

        void BuildGauge()
        {
            if (!Gauged(G)) return;
            gauge = ScreenKit.Node(Root, board.anchoredPosition.x, board.anchoredPosition.y - bh / 2 - 48, bw, 58, "Basamaklar");
            if (G is JewelSlot)
            {
                barWide = bw - 8;
                var pit = ScreenKit.Plate(gauge, 0, 0, barWide, 48, ScreenKit.Hex("07060FE0"), 18);
                var fill = ScreenKit.Plate(pit.transform, 0, 0, barWide - 8, 40, ScreenKit.Hex("FFB01A"), 15, .35f);
                bar = fill.rectTransform;
                bar.pivot = new Vector2(0, .5f);
                ScreenKit.Rim(pit.transform, ScreenKit.Hex(accent), 18, 2.4f);
                barText = ScreenKit.Shade(ScreenKit.Txt(gauge, "", 0, 0, barWide - 30, 44, 24, Color.white, heavy: true), -2, .8f);
                Fill(-1);
                return;
            }
            int n = G is RabbitSlot ? 5 : 4;
            float w = Mathf.Min(200, (bw - 10 * (n - 1)) / n);
            rungs = new CanvasGroup[n];
            rungLights = new Image[n];
            rungNumbers = new BigNumber[n];
            for (int i = 0; i < n; i++)
            {
                var cell = ScreenKit.Node(gauge, (i - (n - 1) / 2f) * (w + 10), 0, w, 54, "Basamak");
                var plate = ScreenKit.Plate(cell, 0, 0, w, 54, ScreenKit.Hex("07060FE0"), 18);
                rungLights[i] = ScreenKit.Plate(cell, 0, 0, w - 8, 46, Color.clear, 15);
                ScreenKit.Rim(plate.transform, ScreenKit.Hex(accent), 18, 2.4f);
                rungNumbers[i] = BigNumber.On(cell, 0, 0, 34, room: w - 24);
                rungs[i] = cell.gameObject.AddComponent<CanvasGroup>();
            }
            Labels();
            Climb(G is LadderSlot ? 0 : -1, false);
        }

        void Labels()
        {
            for (int i = 0; i < rungs.Length; i++)
                rungNumbers[i].Value = G switch
                {
                    LadderSlot => "x" + (!free ? LadderSlot.Steps : round.Buy == BuyKind.Super ? LadderSlot.SuperSteps : LadderSlot.FreeSteps)[i],
                    RabbitSlot => $"{i + 1}x{i + 1}",
                    _ => $"{i + 2}x{i + 2}"
                };
        }

        void Climb(int at, bool pop)
        {
            if (rungs == null) return;
            var tone = ScreenKit.Hex(accent);
            for (int i = 0; i < rungs.Length; i++)
            {
                rungs[i].alpha = i == at ? 1 : i < at ? .8f : .42f;
                rungLights[i].color = new Color(tone.r, tone.g, tone.b, i == at ? .55f : i < at ? .18f : 0);
            }
            if (!pop || at < 0 || at >= rungs.Length) return;
            Punch.Hit(rungNumbers[at], .5f);
            var spot = gauge.anchoredPosition + ((RectTransform)rungs[at].transform).anchoredPosition;
            Sparks.Flash(spot, new Color(tone.r, tone.g, tone.b, .9f), 240);
            Sparks.Spray(spot, Vector2.up, 1.6f, 10, 420, ScreenKit.Hex("FFE08A"), 34);
            ScreenSound.Play("carpan", .7f, .9f + .12f * at);
        }

        // Altın Çılgınlığı'nın çubuğu: her dolan sayaç çarpanı büyütür. Eksi değer ana oyundur.
        void Fill(int gems)
        {
            var g = (JewelSlot)G;
            int part = Mathf.Max(0, gems) % g.FeverStep;
            bar.anchoredPosition = new Vector2(-(barWide - 8) / 2, 0);
            bar.sizeDelta = new Vector2(Mathf.Max(30, (barWide - 8) * part / g.FeverStep), 40);
            bar.gameObject.SetActive(gems >= 0);
            barText.text = gems < 0 ? $"BEDAVA DÖNÜŞTE HER {g.FeverStep} TAŞ ÇARPANI {g.FeverPlus} ARTIRIR" : $"{part} / {g.FeverStep} TAŞ   ·   SONRAKİ ÇARPAN x{Fever(gems) + g.FeverPlus}";
        }

        int Fever(int gems) { var g = (JewelSlot)G; return (round.Buy == BuyKind.Super ? g.SuperStart : 1) + g.FeverPlus * (gems / g.FeverStep); }

        // Dönüş başlarken basamaklar yerini alır.
        void Ready(SlotSpin spin)
        {
            var first = spin.Frames[0];
            switch (G)
            {
                case LadderSlot: Labels(); Climb(0, false); break;
                case RabbitSlot: Climb(free ? RabbitSlot.Size(first.Meter) - 1 : -1, false); if (free) Carrots(first.Meter); break;
                case GiantSlot: Climb(free ? first.Size - 2 : -1, false); break;
                case JewelSlot: Fill(free ? first.Meter : -1); if (free && Fever(first.Meter) > 1) Badge(Fever(first.Meter)); break;
            }
        }

        void Advance(SlotFrame f, int i)
        {
            if (G is LadderSlot && i > 0 && f.Meter > 0) Climb(f.Meter, f.Pay > 0);
            else if (G is GiantSlot && !free && i == 0 && f.Size > 0) Climb(f.Size - 2, true);
            else if (G is JewelSlot && free) Fill(f.Meter);
        }

        IEnumerator Closing(SlotSpin spin)
        {
            if (!free) yield break;
            if (G is JewelSlot)
            {
                int before = Fever(spin.Frames[0].Meter), now = Fever(spin.Meter);
                Fill(spin.Meter);
                if (now == before) yield break;
                Say("ALTIN ÇILGINLIĞI  x" + now, "FFD84A");
                ScreenSound.Play("kazan1", .8f);
                Sparks.Coins(gauge.anchoredPosition, 24, H * .9f, 46, 1);
                Badge(now, true);
                yield return Wait(.6f);
            }
            else if (spin.Added > 0 && G is RabbitSlot) yield return Grow(RabbitSlot.Size(spin.Meter));
            else if (spin.Added > 0 && G is GiantSlot) yield return Grow(spin.Meter + 1);
        }

        // ---------- Obur Tavşan ----------

        void Carrots(int eaten, bool pop = false)
        {
            int size = RabbitSlot.Size(eaten);
            badge.gameObject.SetActive(true);
            badgeTitle.text = "YENEN HAVUÇ";
            badgeNumber.Value = size > RabbitSlot.GrowAt.Length ? eaten.ToString() : $"{eaten}/{RabbitSlot.GrowAt[size - 1]}";
            badgeNote.text = size > RabbitSlot.GrowAt.Length ? "tavşan en büyük boyda" : $"dolunca {size + 1}x{size + 1} olur";
            if (pop) Punch.Hit(badgeNumber, .3f);
        }

        // Havuçlar birer birer tavşanın ağzına uçar, kopardıkları yerde minik tavşan jokerler belirir.
        IEnumerator Munch(SlotAct a, SlotFrame f)
        {
            var eater = boss ?? grid[a.Cell];
            if (eater == null) yield break;
            if (boss != null) bossBusy = true;
            var orange = ScreenKit.Hex("FF9A2A");
            int done = 0;
            ScreenSound.Play("civil", .6f, .9f);
            yield return Over(.34f, t =>
            {
                eater.Turn = .13f * Mathf.Sin(t * Mathf.PI * 4) * (1 - t);
                eater.Scale = 1 + .12f * Mathf.Sin(t * Mathf.PI);
                foreach (int cell in a.Cells) if (grid[cell] is { } c) { c.Glow = t; c.Turn = .16f * Mathf.Sin(t * 30 + cell); }
            });
            foreach (int cell in a.Cells)
            {
                var c = grid[cell];
                if (c == null) continue;
                Vector2 from = c.At, mouth = eater.At + new Vector2(0, -eater.Side * .10f);
                float side = c.Side;
                held.Add(c);
                grid[cell] = null;
                c.Glow = 0;
                ScreenSound.Play("cek", .35f, 1.2f + .04f * done);
                yield return Over(.20f, t =>
                {
                    c.At = c.To = Vector2.Lerp(from, mouth, ScreenKit.InOut(t)) + Vector2.up * (ch * .5f * Mathf.Sin(t * Mathf.PI));
                    c.Side = Mathf.Lerp(side, side * .7f, t);
                    c.Turn = 5 * t;
                });
                held.Remove(c);
                ScreenSound.Play("ezil", .5f, 1.4f + .05f * done);
                Sparks.Spray(World(mouth), Vector2.up, 2.4f, 9, cw * 4, orange, cw * .22f);
                Put(cell, G.Wild);
                StartCoroutine(Bloom(grid[cell], .34f, .9f));
                done++;
                if (free) Carrots(f.Meter - a.Value + done, true);
                yield return Over(.12f, t => { eater.Scale = 1 + .09f * Mathf.Sin(t * Mathf.PI); eater.Turn = .05f * Mathf.Sin(t * Mathf.PI * 2); });
            }
            eater.Scale = 1;
            eater.Turn = 0;
            yield return Wait(.26f);
            bossBusy = false;
        }

        // ---------- Altın Dokunuş ----------

        // Altın el uçup simgeye değer; dokunduğu yer sona kadar altın joker olur, katı toplam çarpana akar.
        IEnumerator Gild(SlotAct a, SlotFrame f)
        {
            var gold = ScreenKit.Hex("FFD24A");
            int sum = 0;
            foreach (var p in grid) if (p != null && p.Symbol == G.Wild) sum += p.Value;
            foreach (int cell in a.Cells)
            {
                Vector2 to = World(Spot(cell)), from = to + new Vector2(cw * 2.2f, bh * .75f);
                var hand = Symbol(over, Id, G.Wild, from.x, from.y, cw * 1.3f);
                ScreenSound.Play("vin", .45f, 1.25f);
                yield return Over(.36f, t =>
                {
                    float q = ScreenKit.InOut(t);
                    hand.rectTransform.anchoredPosition = Vector2.Lerp(from, to, q) + Vector2.left * (70 * Mathf.Sin(q * Mathf.PI));
                    hand.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-48, 0, q));
                    Sparks.Trail(hand.rectTransform.anchoredPosition, ScreenKit.Hex("FFD24A", .8f), 70);
                });
                Destroy(hand.gameObject);
                ScreenSound.Play("elmas", .8f, .9f + .05f * Mathf.Min(6, sum));
                Shake(6);
                Kick(-4);
                Sparks.Wave(World(Spot(cell)), gold, cw * 2.6f, .5f);
                Sparks.Firework(World(Spot(cell)), gold, cw * .9f, 24);
                int value = ValueOf(f, cell);
                yield return Bloom(Put(cell, G.Wild, value), .30f, 1.3f);
                sum += value;
                var home = badge.anchoredPosition;
                yield return Comet(World(Spot(cell)), home, .26f, ScreenKit.Hex("FFD24A", .9f), 58);
                Badge(sum, true);
                ScreenSound.Play("carpan", .6f);
            }
            yield return Wait(.15f);
        }

        // ---------- Yapışkan İkili ----------

        // Eşleşenler yerine yapışır, ötekiler solar; kazanç zincir bitince ödenir.
        IEnumerator Glue(SlotFrame f)
        {
            var stuck = new HashSet<int>();
            foreach (var w in f.Wins) foreach (int c in w.Cells) stuck.Add(c);
            var gum = ScreenKit.Hex("8AFFC0");
            Show(f.Wins, -1);
            ScreenSound.Play("civil", .7f, .95f + .06f * Mathf.Min(9, f.Factor));
            foreach (int c in stuck) if (grid[c] is { } p) { Sparks.Burst(World(p.At), gum, cw * .42f, 4); Sparks.Flash(World(p.At), new Color(gum.r, gum.g, gum.b, .5f), cw * 1.4f, .35f); }
            Kick(-3);
            yield return Over(.44f, t =>
            {
                for (int i = 0; i < grid.Length; i++)
                {
                    var p = grid[i];
                    if (p == null) continue;
                    bool h = stuck.Contains(i);
                    p.Dim = h ? 1 : Mathf.Lerp(1, .5f, t * 5);
                    p.Grey = h ? 0 : .5f * Mathf.Clamp01(t * 5);
                    p.Scale = h ? 1 + .16f * Mathf.Sin(t * Mathf.PI) : 1;
                    p.Glow = h ? .5f : 0;
                    p.Flash = h ? .5f * Mathf.Clamp01(1 - t * 5) : 0;
                }
            });
            shown = null;
            foreach (var p in grid) if (p != null && p.Symbol == G.Scatter) { p.Dim = 1; p.Grey = 0; }
        }

        // ---------- Mücevher Ustası ----------

        static readonly string[] tricks = { "JOKER YAĞMURU", "İKİZ TAŞLAR", "DEV MÜCEVHER", "RENK DEĞİŞİMİ", "USTANIN ÇEKİCİ" };

        IEnumerator Surprise(SlotAct a, SlotFrame f)
        {
            Rush = false;
            Say(tricks[a.Value]);
            ScreenSound.Play("yildiz", .8f, .9f);
            yield return Wait(.38f);
            var tone = look.Tint(a.Value == JewelSlot.Quake ? G.Wild : a.Extra);
            switch (a.Value)
            {
                case JewelSlot.Rain:
                    int waiting = a.Cells.Length;
                    foreach (int cell in a.Cells) { StartCoroutine(Star(cell)); yield return Wait(.08f); }
                    while (waiting > 0) yield return null;
                    IEnumerator Star(int cell)
                    {
                        var to = World(Spot(cell));
                        yield return Comet(to + new Vector2(cw * 2.4f, bh * .9f), to, .34f, tone, 64, 30);
                        ScreenSound.Play("civil", .45f, 1.1f + .02f * (cell % 8));
                        yield return Bloom(Put(cell, G.Wild), .30f);
                        waiting--;
                    }
                    break;
                case JewelSlot.Giant:
                    yield return Boulder(a, tone);
                    break;
                case JewelSlot.Quake:
                    yield return Hammer(tone);
                    break;
                default:
                    // Taşlar kendi çevresinde dönerken rengi değişir.
                    ScreenSound.Play("cevir", .5f, 1.3f);
                    foreach (int cell in a.Cells) if (grid[cell] is { } p) Sparks.Flash(World(p.At), tone, cw * 1.5f, .5f);
                    yield return Over(.26f, t => { foreach (int cell in a.Cells) if (grid[cell] is { } p) { p.Turn = 3.1f * t * t; p.Scale = 1 - .75f * t; p.Flash = t; } });
                    foreach (int cell in a.Cells) { Put(cell, f.Grid[cell]).Scale = .25f; Sparks.Spray(World(Spot(cell)), Vector2.up, 3.14f, 5, cw * 4, tone, cw * .3f); }
                    ScreenSound.Play("sacilim2", .7f);
                    Kick(-4);
                    yield return Over(.34f, t => { foreach (int cell in a.Cells) if (grid[cell] is { } p) { p.Scale = Mathf.LerpUnclamped(.25f, 1, ScreenKit.Back(t)); p.Turn = -1.6f * (1 - ScreenKit.Out(t)); p.Flash = 1 - t; } });
                    foreach (int cell in a.Cells) if (grid[cell] is { } p) { p.Scale = 1; p.Turn = p.Flash = 0; }
                    break;
            }
            yield return Wait(.18f);
        }

        // Üçe üç dev taş tepeden iner, çarptığı yerde aynı renkten taşlara bölünür.
        IEnumerator Boulder(SlotAct a, Color tone)
        {
            Vector2 mid = default;
            foreach (int cell in a.Cells) mid += Spot(cell);
            var to = World(mid / a.Cells.Length);
            var stone = Symbol(over, Id, a.Extra, to.x, to.y + bh, cw * 3);
            ScreenSound.Play("vin", .4f, .7f);
            yield return Over(.36f, t =>
            {
                stone.rectTransform.anchoredPosition = to + Vector2.up * (bh * (1 - t * t));
                stone.rectTransform.localRotation = Quaternion.Euler(0, 0, 40 * (1 - t));
            });
            ScreenSound.Play("patlama", .7f);
            Shake(16);
            Kick(-12);
            Sparks.Wave(to, tone, cw * 6, .6f);
            Sparks.Flash(to, Color.white, cw * 4.4f, .35f);
            Sparks.Spray(to, Vector2.up, 3.14f, 26, cw * 9, tone, cw * .4f);
            Destroy(stone.gameObject);
            foreach (int cell in a.Cells) StartCoroutine(Bloom(Put(cell, a.Extra), .32f));
            yield return Wait(.40f);
        }

        // Ustanın çekici tahtaya üç kez vurur; taşların hepsi çatlar, kırılmayı kazanç gösterir.
        IEnumerator Hammer(Color tone)
        {
            for (int k = 0; k < 3; k++)
            {
                ScreenSound.Play("vurus", .6f + .15f * k, 1 - .1f * k);
                Shake(8 + 7 * k);
                Kick(-7 - 4 * k);
                Sparks.Wave(World(default), tone, bw * (.6f + .3f * k), .5f);
                for (int n = 0; n < 2 + k; n++) bolts.Strike(World(default), World(new Vector2(Random.Range(-.5f, .5f) * bw, Random.Range(-.5f, .5f) * bh)), tone, .3f, 8, 2);
                yield return Over(.26f, t => { foreach (var p in grid) if (p != null && p.Symbol != G.Scatter) { p.Flash = (.4f + .2f * k) * (1 - t); p.Turn = .10f * Mathf.Sin(t * 30 + p.Cell) * (1 - t); } });
            }
        }
    }
}
