using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    // Karelerin arasındaki olaylar (SlotAct): açılan kapaklar, büyüyen hediyeler, düello, yuvarlanan zar, atlayan geçitler,
    // kitabın sayfaları, altıpatlar ve küpler. Olay bitince tahta yeni kareyle aynı olur.
    internal sealed partial class SlotScreen
    {
        bool[] veiled;                                     // sayısı daha belli olmamış zarlar
        BigNumber[] chips;                                 // makaraların altındaki çarpanlar
        RectTransform chipRow;

        Piece Put(int cell, int symbol, int value = 0) => grid[cell] = New(cell, symbol, value);

        // Olayların sonunda tahta kareyle birebir aynı olmalıdır; değilse düzeltilir ve denemede görülür.
        void Sync(SlotFrame f)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                int value = ValueOf(f, i);
                if ((grid[i]?.Symbol ?? -1) != f.Grid[i])
                {
                    Debug.LogWarning($"OKEY mobil HATA: {G.Name} hücre {i} ekranda {grid[i]?.Symbol ?? -1}, sonuçta {f.Grid[i]}");
                    if (f.Grid[i] < 0) grid[i] = null; else Put(i, f.Grid[i], value);
                }
                else if (grid[i] != null) grid[i].Value = value;
            }
        }

        IEnumerator Perform(SlotFrame f)
        {
            int n = 0;
            foreach (var a in f.Acts)
            {
                int left = f.Acts.Count - ++n;
                yield return a.Kind switch
                {
                    ActKind.Open => G is RaccoonSlot ? Treasure(a, f) : Uncover(a),
                    ActKind.Boost => G is TrainSlot ? Share(a) : Double(a),
                    ActKind.Expand => Unwrap(a),
                    ActKind.Duel => Duel(a),
                    ActKind.Wilds => G is PortalSlot ? Birth(a) : G is ManorSlot ? Haunt(a) : G is CakeSlot ? Puffs(a) : G is HiveSlot ? Swarm(a) : Throw(a),
                    ActKind.Roll => Roll(a),
                    ActKind.Roam or ActKind.Merge => G is SnakeSlot ? Slither(a, f) : Roam(a),
                    ActKind.Charge => Page(a),
                    ActKind.Shoot => G is TrainSlot ? Aim(a) : Shoot(a),
                    ActKind.Clover => G is RaccoonSlot ? Leaves(a) : Luckier(a),
                    ActKind.Turn => Change(a, f),
                    ActKind.Munch => G is CakeSlot ? Cakes(a, f) : Munch(a, f),
                    ActKind.Touch => Gild(a, f),
                    ActKind.Surprise => Surprise(a, f),
                    ActKind.Reveal => G is SharkSlot or BankSlot ? Unveil(a, f) : Reveal(a),
                    ActKind.Gather => G is OutlawSlot ? Pocket(a) : G is RaccoonSlot ? Cauldron(a) : G is BankSlot ? Loot(a) : Collect(a),
                    ActKind.Multiply => G is TikiSlot t ? Mask(a, Mathf.Min(t.TopFactor, a.Value) - left) : Times(a),
                    _ => null
                };
            }
        }

        // ---------- Ortak parçalar ----------

        // Yeni simge ışıkla büyüyerek gelir.
        IEnumerator Bloom(Piece p, float seconds = .34f, float power = 1)
        {
            var tone = Tint(p);
            Sparks.Flash(World(p.At), tone, cw * 1.6f * power, .5f);
            Sparks.Spray(World(p.At), Vector2.up, 3.14f, 8, cw * 4.5f, tone, cw * .32f);
            p.Scale = 0;
            yield return Over(seconds, t =>
            {
                p.Scale = ScreenKit.Back(t);
                p.Flash = 1 - ScreenKit.Out(t * 1.4f);
                p.Shine = Mathf.Clamp01(t);
                p.Turn = .35f * (1 - ScreenKit.Out(t));
            });
            p.Scale = 1;
            p.Shine = p.Flash = p.Turn = 0;
        }

        IEnumerator Comet(Vector2 from, Vector2 to, float seconds, Color tone, float size, float bow = 80)
        {
            var side = Vector2.Perpendicular(to - from).normalized * bow;
            yield return Over(seconds, t => { if (t < 1) Sparks.Trail(Vector2.Lerp(from, to, ScreenKit.InOut(t)) + side * Mathf.Sin(t * Mathf.PI), tone, size); });
            Sparks.Flash(to, tone, size * 3.4f);
        }

        /// <summary>Tahtanın üstünde kısa bir duyuru.</summary>
        void Say(string text, string hex = "FFE48A")
        {
            var at = World(new Vector2(0, bh * .30f));
            var box = ScreenKit.Node(over, at.x, at.y, 10, 10, "Duyuru");
            var group = box.gameObject.AddComponent<CanvasGroup>();
            float w = Mathf.Min(bw, 60 + text.Length * 25);
            var plate = ScreenKit.Plate(box, 0, 0, w, 78, ScreenKit.Hex("07060FE8"), 24, .3f);
            ScreenKit.Rim(plate.transform, ScreenKit.Hex(accent), 24, 3);
            ScreenKit.Shade(ScreenKit.Txt(box, text, 0, 0, w - 24, 70, 36, ScreenKit.Hex(hex), heavy: true), -3, .7f);
            Sparks.Wave(at, ScreenKit.Hex(accent), w, .5f);
            StartCoroutine(Go());
            IEnumerator Go()
            {
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime * Pace / 1.5f)
                {
                    box.localScale = new Vector3(ScreenKit.Back(t * 6), 1, 1) * (1 + .2f * Mathf.Clamp01((t - .85f) / .15f));
                    group.alpha = 1 - Mathf.Clamp01((t - .85f) / .15f);
                    yield return null;
                }
                Destroy(box.gameObject);
            }
        }

        // Hücredeki simge kırılır, yeri boş kalır.
        void Break(int cell, int bits = 3)
        {
            var p = grid[cell];
            if (p == null) return;
            Shatter(p, bits);
            Sparks.Burst(World(p.At), Tint(p), Mathf.Min(cw, p.Side) * .6f, 5);
            grid[cell] = null;
        }

        // ---------- Kapaklar ve maskeler ----------

        IEnumerator Uncover(SlotAct a)
        {
            var lid = grid[a.Cell];
            if (lid == null) yield break;
            var from = lid.At;
            ScreenSound.Play("kapak", .8f);
            yield return Over(.22f, t => { lid.At = from + new Vector2(cw * .035f * Mathf.Sin(t * 50), 0); lid.Flash = .5f * t; });
            if (G is TikiSlot)
                yield return Over(.24f, t => { lid.At = from + new Vector2(0, ch * 1.1f * t * t); lid.Turn = .5f * t * t; lid.Alpha = 1 - t * t; });
            else
            {
                Shatter(lid, 4);
                Shake(7);
                for (int i = 0; i < 4; i++) Sparks.Smoke(World(from), Random.insideUnitCircle * 110, cw * .9f);
            }
            grid[a.Cell] = null;
            Sparks.Wave(World(from), ScreenKit.Hex("FFE08A"), cw * 1.8f, .45f);
            Sparks.Twinkle(World(from), cw * .5f, ScreenKit.Hex("FFF2C0"), 7, cw * .35f);
        }

        // Altın maske çarpanı büyütür.
        IEnumerator Mask(SlotAct a, int meter)
        {
            var p = grid[a.Cell];
            if (p == null) yield break;
            ScreenSound.Play("davul", .9f);
            StartCoroutine(Hop(a.Cell));
            Sparks.Wave(World(p.At), Tint(p), cw * 2.4f, .5f);
            yield return Comet(World(p.At), badge.anchoredPosition, .5f, new Color(1, .82f, .35f, .8f), 64, 140);
            ScreenSound.Play("carpan", .8f);
            Badge(Mathf.Max(2, meter), true);
        }

        // Tersine patlama: kazananlar parlayarak bekler, ötekilerin yerine yenileri iner.
        IEnumerator Refill(SlotFrame f, SlotFrame before)
        {
            var kept = new HashSet<int>();
            foreach (var w in before.Wins) foreach (int c in w.Cells) kept.Add(c);
            foreach (var a in f.Acts) if (a.Kind == ActKind.Open) yield return Uncover(a);
            for (int i = 0; i < grid.Length; i++) if (grid[i] != null && (grid[i].Symbol == G.Scatter || grid[i].Symbol == G.Lock)) kept.Add(i);
            ScreenSound.Play("cevir", .4f, 1.25f);
            var old = grid;
            float Late(int i) => i / G.Rows * .035f + i % G.Rows * .018f;
            yield return Over(.34f, t =>
            {
                for (int i = 0; i < old.Length; i++)
                {
                    var p = old[i];
                    if (p == null) continue;
                    if (kept.Contains(i)) { if (p.Symbol != G.Lock && p.Symbol != G.Scatter) p.Glow = .35f + .15f * Mathf.Sin(t * 6); continue; }
                    float q = Mathf.Clamp01((t * .34f - Late(i) * .5f) / .16f);
                    p.Alpha = 1 - q;
                    p.Scale = 1 - .35f * q;
                    p.At = p.To + Vector2.down * (ch * .55f * q * q);
                }
            });
            grid = (Piece[])old.Clone();
            var fresh = new List<int>();
            for (int i = 0; i < grid.Length; i++)
            {
                if (kept.Contains(i)) continue;
                Put(i, f.Grid[i], ValueOf(f, i));
                grid[i].Alpha = 0;
                fresh.Add(i);
            }
            Sync(f);
            const float fall = .20f;
            float last = 0;
            foreach (int i in fresh) last = Mathf.Max(last, Late(i) + fall);
            var down = new HashSet<int>();
            for (float s = 0; s < last; s += Time.unscaledDeltaTime * Pace)
            {
                foreach (int i in fresh)
                {
                    if (down.Contains(i)) continue;
                    var p = grid[i];
                    float q = Mathf.Clamp01((s - Late(i)) / fall);
                    p.Alpha = Mathf.Clamp01(q * 3);
                    p.At = p.To + Vector2.up * (ch * .95f * (1 - q * q));
                    if (q < 1) continue;
                    down.Add(i);
                    Touch(p, .7f);
                    if (down.Count % 5 == 1) ScreenSound.Play("dus", .28f, 1.05f);
                }
                yield return null;
            }
            foreach (int i in fresh) { grid[i].Alpha = 1; grid[i].At = grid[i].To; if (!down.Contains(i)) Touch(grid[i], .7f); }
            yield return Wait(.12f);
        }

        // ---------- Yılbaşı Hediyesi ----------

        // Makaraların altındaki çarpan kutuları; bedava dönüşte birikir.
        void BuildChips()
        {
            if (G is not GiftSlot) return;
            chipRow = ScreenKit.Node(Root, board.anchoredPosition.x, board.anchoredPosition.y - bh / 2 - 48, bw, 58, "Çarpanlar");
            chips = new BigNumber[G.Reels];
            for (int c = 0; c < G.Reels; c++)
            {
                float x = -bw / 2 + (c + .5f) * cw;
                var plate = ScreenKit.Plate(chipRow, x, 0, cw - 12, 54, ScreenKit.Hex("07060FE0"), 18);
                ScreenKit.Rim(plate.transform, ScreenKit.Hex(accent), 18, 2.4f);
                chips[c] = BigNumber.On(chipRow, x, 0, 34, room: cw - 24);
            }
            chipRow.gameObject.SetActive(false);
        }

        void ShowChips(bool on, int start)
        {
            if (chips == null) return;
            chipRow.gameObject.SetActive(on);
            foreach (var c in chips) c.Value = start > 0 ? "x" + start : "-";
        }

        // Kutup yıldızı parlar, bütün hediyeler iki katına çıkar.
        IEnumerator Double(SlotAct a)
        {
            var from = World(grid[a.Cell].At);
            ScreenSound.Play("yildiz", .9f);
            StartCoroutine(Hop(a.Cell));
            Sparks.Wave(from, ScreenKit.Hex("BFE8FF"), bw * .5f, .6f);
            foreach (var p in grid)
            {
                if (p == null || p.Symbol != G.Special) continue;
                yield return Comet(from, World(p.At), .26f, ScreenKit.Hex("BFE8FF", .8f), 54);
                p.Value = Mathf.Min(GiftSlot.TopFactor, p.Value * a.Value);
                p.Since = 0;
                p.Power = .7f;
                p.Flash = 1;
                ScreenSound.Play("carpan", .7f);
                Rise(World(p.At), "x2", 54, over);
                yield return Over(.16f, t => p.Flash = 1 - t);
            }
        }

        // Hediye açılır, bulunduğu yerden makaranın dibine kadar joker iner.
        IEnumerator Unwrap(SlotAct a)
        {
            var gift = grid[a.Cell];
            ScreenSound.Play("kutuac", .8f);
            yield return Over(.34f, t => { gift.Scale = 1 + .24f * t; gift.Turn = .12f * Mathf.Sin(t * 48) * t; gift.Glow = t; });
            Break(a.Cell, 4);
            Sparks.Confetti(cw * 2, World(gift.At).y + ch, 14);
            Sparks.Firework(World(gift.At), Tint(gift), cw * 1.1f, 22);
            int c = a.Cell / G.Rows;
            if (free && chips != null)
            {
                // Hediyenin çarpanı makaranın kutusuna eklenir, jokerler toplamı taşır.
                var chip = chipRow.anchoredPosition + new Vector2(-bw / 2 + (c + .5f) * cw, 0);
                yield return Comet(World(gift.At), chip, .22f, ScreenKit.Hex("FFE08A", .8f), 54, 20);
                chips[c].Value = "x" + a.Value;
                Punch.Hit(chips[c], .4f);
                ScreenSound.Play("carpan", .7f);
            }
            int k = 0;
            foreach (int cell in a.Cells)
            {
                Break(cell, 2);
                ScreenSound.Play("elmas", .5f, 1 + .07f * k++);
                StartCoroutine(Bloom(Put(cell, G.Wild, a.Value), .28f));
                yield return Wait(.07f);
            }
            Kick(-7);
            yield return Wait(.26f);
        }

        // ---------- Gladyatör ve Goril ----------

        IEnumerator Duel(SlotAct a)
        {
            int c = a.Cell / G.Rows, man = a.Value / 1000, ape = a.Value % 1000;
            bool beast = a.Extra == 1;
            float x = -bw / 2 + (c + .5f) * cw, s = Mathf.Min(300, bh * .42f);
            foreach (var p in grid) if (p != null) { p.Dim = p.Cell / G.Rows == c ? 1 : .35f; p.Grey = p.Cell / G.Rows == c ? 0 : .5f; }
            for (int r = 0; r < G.Rows; r++) if (grid[a.Cell + r] is { } p && p.Symbol == G.Special) StartCoroutine(Hop(p.Cell));
            var layer = ScreenKit.Node(over, World(default).x, World(default).y, 10, 10, "Düello");
            var shade = ScreenKit.Plate(layer, 0, 0, bw + 10, s * 1.25f, ScreenKit.Hex("120402E0"), 30);
            ScreenKit.Rim(shade.transform, ScreenKit.Hex(accent), 30, 4);
            var left = ScreenKit.Node(layer, 0, 0, 10, 10, "Gladyatör");
            var right = ScreenKit.Node(layer, 0, 0, 10, 10, "Goril");
            void Side(RectTransform to, int symbol, int factor, string hex)
            {
                var ray = ScreenKit.Pic(to, "isin", 0, 0, s * 1.9f, s * 1.9f);
                ray.material = ScreenKit.Glow;
                ray.color = ScreenKit.Hex(hex, .55f);
                ray.gameObject.AddComponent<SlowTurn>().Speed = 26;
                Symbol(to, Id, symbol, 0, s * .06f, s);
                BigNumber.On(to, 0, -s * .46f, s * .26f).Value = "x" + factor;
            }
            Side(left, 0, man, "FFC84A");
            Side(right, 1, ape, "FF5A3A");
            var blade = Symbol(layer, Id, 2, 0, 0, s * .55f);
            blade.color = Color.clear;
            float far = bw * .5f + s, near = bw * .24f;
            ScreenSound.Play("boynuz", .8f);
            yield return Over(.42f, t =>
            {
                float q = ScreenKit.Out(t);
                left.anchoredPosition = new Vector2(Mathf.Lerp(-far, -near, q), 0);
                right.anchoredPosition = new Vector2(Mathf.Lerp(far, near, q), 0);
                shade.rectTransform.localScale = new Vector3(1, ScreenKit.Back(t), 1);
            });
            ScreenSound.Play("gerilim", .6f, 1.3f);
            yield return Over(.5f, t =>
            {
                blade.color = new Color(1, 1, 1, Mathf.Clamp01(t * 4));
                blade.rectTransform.localScale = Vector3.one * (1.6f - .6f * ScreenKit.Out(t * 2));
                blade.rectTransform.localRotation = Quaternion.Euler(0, 0, 360 * ScreenKit.Out(t));
                left.anchoredPosition = new Vector2(-near - 26 * t, 5 * Mathf.Sin(t * 40));
                right.anchoredPosition = new Vector2(near + 26 * t, 5 * Mathf.Cos(t * 40));
            });
            yield return Over(.12f, t => { left.anchoredPosition = new Vector2(Mathf.Lerp(-near - 26, -s * .30f, t * t), 0); right.anchoredPosition = new Vector2(Mathf.Lerp(near + 26, s * .30f, t * t), 0); });
            ScreenSound.Play("kilic");
            ScreenSound.Play(beast ? "kukreme" : "patlama", .8f);
            Shake(18);
            Kick(-12);
            blade.color = Color.clear;
            var hit = World(default);
            Sparks.Firework(hit, ScreenKit.Hex("FFD873"), 260, 36);
            Sparks.Wave(hit, Color.white, bw * .7f, .5f);
            RectTransform won = beast ? right : left, lost = beast ? left : right;
            won.SetAsLastSibling();
            float way = beast ? -1 : 1;
            yield return Over(.55f, t =>
            {
                float q = ScreenKit.Out(t);
                won.anchoredPosition = new Vector2(-way * s * .30f * (1 - q), 0);
                won.localScale = Vector3.one * (1 + .22f * ScreenKit.Back(t));
                lost.anchoredPosition = new Vector2(way * (s * .30f + (bw * .5f + s) * t * t), 120 * Mathf.Sin(t * Mathf.PI));
                lost.localRotation = Quaternion.Euler(0, 0, -way * 300 * t);
                lost.localScale = Vector3.one * (1 - .4f * t);
            });
            yield return Wait(.28f);
            // Kazanan makaranın üstüne iner, makara boydan boya joker olur.
            var goal = World(new Vector2(x, 0)) - World(default);
            shade.gameObject.SetActive(false);
            lost.gameObject.SetActive(false);
            yield return Over(.2f, t => { won.anchoredPosition = Vector2.Lerp(default, goal, t * t); won.localScale = Vector3.one * Mathf.Lerp(1.22f, .5f, t * t); });
            Destroy(layer.gameObject);
            Settle();
            ScreenSound.Play("itis", .9f);
            Shake(12);
            Kick(-10);
            Dust(c);
            for (int r = 0; r < G.Rows; r++)
            {
                Break(a.Cell + r, 2);
                StartCoroutine(Bloom(Put(a.Cell + r, G.Wild, beast ? ape : man), .30f));
            }
            Rise(World(new Vector2(x, bh * .30f)), "x" + (beast ? ape : man), 84, over);
            yield return Wait(.36f);
        }

        // Goril yumruğunu vurur, jokerler makarasından etrafa saçılır.
        IEnumerator Throw(SlotAct a)
        {
            int c = a.Cell / G.Rows;
            var from = new Vector2(-bw / 2 + (c + .5f) * cw, 0);
            for (int k = 0; k < 2; k++)
            {
                ScreenSound.Play("itis", .8f, .8f);
                Shake(13);
                Kick(-9);
                Sparks.Wave(World(from), ScreenKit.Hex("FF7A3A"), cw * 3, .4f);
                yield return Wait(.17f);
            }
            var flying = new List<(Piece p, Vector2 to)>();
            foreach (int cell in a.Cells)
            {
                var p = New(cell, G.Wild, 1);
                flying.Add((p, p.At));
                p.At = from;
                held.Add(p);
            }
            ScreenSound.Play("vin", .7f, 1.4f);
            yield return Over(.42f, t =>
            {
                foreach (var (p, to) in flying)
                {
                    p.At = Vector2.Lerp(from, to, t) + Vector2.up * (bh * .22f * Mathf.Sin(t * Mathf.PI));
                    p.Turn = 9 * (1 - t);
                    p.Scale = 1 + .35f * Mathf.Sin(t * Mathf.PI);
                    if (t < 1) Sparks.Trail(World(p.At), ScreenKit.Hex("FFB05A", .6f), cw * .5f);
                }
            });
            foreach (var (p, to) in flying)
            {
                held.Remove(p);
                Break(p.Cell, 2);
                p.At = to;
                p.Turn = 0;
                p.Scale = 1;
                grid[p.Cell] = p;
                Touch(p, 1);
                Sparks.Flash(World(to), Tint(p), cw * 1.6f, .4f);
            }
            ScreenSound.Play("dus", .7f);
            Shake(8);
            yield return Wait(.3f);
        }

        // ---------- Yuvarlanan Zarlar ----------

        IEnumerator Roll(SlotAct a)
        {
            var die = grid[a.Cell];
            veiled[a.Cell] = false;
            var home = die.At;
            ScreenSound.Play("zar", .9f);
            float next = 0;
            yield return Over(.85f, t =>
            {
                float calm = 1 - ScreenKit.Out(t);
                die.At = home + new Vector2(cw * .22f * Mathf.Sin(t * 21) * calm, ch * .38f * Mathf.Abs(Mathf.Sin(t * 11)) * calm);
                die.Turn = 7 * calm;
                die.Scale = 1 + .30f * calm;
                die.Glow = .7f;
                if (t < next) return;
                next = t + .05f + .06f * t;
                die.Value = 1 + (die.Value + Random.Range(0, 5)) % 6;
            });
            die.At = home;
            die.Turn = 0;
            die.Scale = 1;
            die.Value = a.Value;
            Touch(die, 1);
            ScreenSound.Play("carpan", .8f);
            Kick(-6);
            Sparks.Wave(World(home), Tint(die), cw * 2.4f, .45f);
            Rise(World(home + new Vector2(0, ch * .2f)), "+" + a.Cells.Length, 64, over);
            int k = 0;
            foreach (int cell in a.Cells)
            {
                yield return Comet(World(home), World(Spot(cell)), .11f, Tint(die), 40, 24);
                Break(cell, 2);
                ScreenSound.Play("sacilim" + Mathf.Min(4, k++), .55f);
                StartCoroutine(Bloom(Put(cell, G.Wild), .28f));
            }
            yield return Wait(.24f);
            die.Glow = 0;
        }

        // ---------- Ateş Geçidi ----------

        // Kazanca katılan geçit yan hücreye atlar; iki geçit buluşursa çarpanları çarpılır.
        IEnumerator Roam(SlotAct a)
        {
            var p = grid[a.Cell];
            int to = a.Cells[0];
            if (p == null) yield break;
            bool meet = a.Kind == ActKind.Merge;
            Vector2 from = p.At, goal = Spot(to);
            grid[a.Cell] = null;
            held.Add(p);
            ScreenSound.Play("gecit", .6f, meet ? .85f : 1.1f);
            Sparks.Wave(World(from), Tint(p), cw * 1.6f, .35f);
            yield return Over(meet ? .30f : .22f, t =>
            {
                p.At = Vector2.Lerp(from, goal, ScreenKit.InOut(t)) + Vector2.up * (ch * .35f * Mathf.Sin(t * Mathf.PI));
                p.Scale = 1 + .3f * Mathf.Sin(t * Mathf.PI);
                p.Turn = 6.28f * ScreenKit.InOut(t);
                p.Glow = .6f;
                if (t < 1) Sparks.Trail(World(p.At), Tint(p) * new Color(1, 1, 1, .7f), cw * .5f);
            });
            held.Remove(p);
            if (meet) grid[to] = null; else Break(to, 2);
            grid[to] = p;
            p.Cell = to;
            p.At = p.To = goal;
            p.Turn = p.Glow = 0;
            p.Scale = 1;
            p.Value = a.Value;
            Touch(p, .6f);
            if (!meet) yield break;
            ScreenSound.Play("patlama", .5f);
            ScreenSound.Play("carpan", .8f);
            Shake(9);
            Sparks.Firework(World(goal), Tint(p), cw * 1.5f, 26);
            Sparks.Wave(World(goal), Color.white, cw * 3, .5f);
            Rise(World(goal), "x" + a.Value, 78, over);
            yield return Over(.3f, t => { p.Scale = 1 + .4f * Mathf.Sin(t * Mathf.PI); p.Flash = 1 - t; });
            p.Scale = 1;
            p.Flash = 0;
        }

        IEnumerator Birth(SlotAct a)
        {
            ScreenSound.Play("gecit", .7f, 1.3f);
            Break(a.Cell);
            Sparks.Wave(World(Spot(a.Cell)), ScreenKit.Hex("6AD0FF"), cw * 2.2f, .5f);
            yield return Bloom(Put(a.Cell, G.Wild, a.Value), .3f, 1.3f);
        }

        // Tahtadaki en büyük geçit göstergede yazar.
        void Largest()
        {
            int most = 0;
            foreach (var p in grid) if (p != null && p.Symbol == G.Wild) most = Mathf.Max(most, p.Value);
            if (most > 1) Badge(most); else badge.gameObject.SetActive(false);
        }

        // ---------- Delilik Kitabı ----------

        static readonly string[] pageNames = { "İki joker geliyor", "Satır ve sütun siliniyor", "Bir simge jokere dönüyor", "Dev joker iniyor" };

        // Kitabın dolduğu kadarı ve sıradaki sayfa.
        void Book(int charge)
        {
            int page = 0;
            while (page < TomeSlot.Pages.Length && charge >= TomeSlot.Pages[page]) page++;
            badge.gameObject.SetActive(true);
            badgeTitle.text = "KİTAP";
            badgeNumber.Value = page == TomeSlot.Pages.Length ? charge.ToString() : $"{charge}/{TomeSlot.Pages[page]}";
            badgeNote.text = free && round.Buy == BuyKind.Super ? $"bütün kazançlar {((TomeSlot)G).SuperFactor} kat" : page == TomeSlot.Pages.Length ? "bütün sayfalar açıldı" : page switch { 0 => "iki joker", 1 => "satır ve sütun silinir", 2 => "bir simge jokere döner", _ => "dev joker" };
        }

        IEnumerator Page(SlotAct a)
        {
            ScreenSound.Play("sayfa", .9f);
            Say(pageNames[a.Value], "E8B8FF");
            var from = badge.anchoredPosition;
            Punch.Hit(badgeNumber, .4f);
            Sparks.Flash(from, ScreenKit.Hex("B46AFF", .9f), 320);
            yield return Wait(.5f);
            if (a.Value == 1)
            {
                // Bir satırla bir sütun ışıkla silinir.
                var at = Spot(a.Cell);
                var tone = ScreenKit.Hex("8AF05A");
                ScreenSound.Play("lazer", .8f);
                Shake(10);
                yield return Over(.42f, t =>
                {
                    beams.Clear();
                    float q = ScreenKit.Out(t * 4), power = Mathf.Clamp01((1 - t) * 2.4f);
                    beams.Add((new Vector2(at.x - (at.x + bw / 2 + 20) * q, at.y), new Vector2(at.x + (bw / 2 + 20 - at.x) * q, at.y), tone, power));
                    beams.Add((new Vector2(at.x, at.y - (at.y + bh / 2 + 20) * q), new Vector2(at.x, at.y + (bh / 2 + 20 - at.y) * q), tone, power));
                });
                beams.Clear();
                foreach (int cell in a.Cells) Break(cell);
                yield return Wait(.12f);
                yield break;
            }
            if (a.Value == 3 && a.Cells.Length > 0)
            {
                // Dev joker tepeden iner.
                Vector2 mid = default;
                foreach (int cell in a.Cells) mid += Spot(cell);
                mid = World(mid / a.Cells.Length);
                var giant = Symbol(over, Id, G.Wild, mid.x, mid.y, cw * 2.1f);
                yield return Over(.42f, t =>
                {
                    giant.rectTransform.anchoredPosition = mid + Vector2.up * (H * .8f * (1 - t * t));
                    giant.rectTransform.localRotation = Quaternion.Euler(0, 0, 40 * (1 - t));
                });
                ScreenSound.Play("patlama", .7f);
                Shake(18);
                Kick(-14);
                Sparks.Wave(mid, Tint(New(a.Cells[0], G.Wild, 0)), cw * 5, .6f);
                for (int i = 0; i < 6; i++) Sparks.Smoke(mid, Random.insideUnitCircle * 200, cw * 1.2f);
                Destroy(giant.gameObject);
                foreach (int cell in a.Cells) { Break(cell, 2); Put(cell, G.Wild).Flash = .8f; }
                yield return Over(.3f, t => { foreach (int cell in a.Cells) grid[cell].Flash = .8f * (1 - t); });
                yield return Wait(.15f);
                yield break;
            }
            int k = 0;
            foreach (int cell in a.Cells)
            {
                if (a.Value == 0) yield return Comet(from, World(Spot(cell)), .30f, ScreenKit.Hex("C88AFF", .8f), 56, 120);
                Break(cell, 2);
                ScreenSound.Play("sacilim" + Mathf.Min(4, k++), .7f);
                StartCoroutine(Bloom(Put(cell, G.Wild)));
                yield return Wait(.07f);
            }
            yield return Wait(.32f);
        }

        // ---------- Kovboy Tilki ----------

        Piece Fire(SlotAct a)
        {
            var gun = grid[a.Cell];
            gun.Value = Mathf.Max(0, gun.Value - 1);
            Vector2 from = gun.At, to = Spot(a.Cells[0]);
            ScreenSound.Play("silah", .8f, Random.Range(.94f, 1.06f));
            gun.Flash = .9f;
            gun.Since = 0;
            gun.Power = .9f;
            Shake(6);
            Sparks.Flash(World(from), ScreenKit.Hex("FFD06A"), cw * 1.5f, .25f);
            Sparks.Smoke(World(from), Vector2.up * 60, cw * .7f);
            Sparks.Spray(World(from), (to - from).normalized, .12f, 5, (to - from).magnitude * 5, ScreenKit.Hex("FFE8A0"), cw * .3f);
            Sparks.Wave(World(to), ScreenKit.Hex("FFC84A"), cw * 1.3f, .3f);
            Break(a.Cells[0]);
            return gun;
        }

        // Vurulan simge paraya döner.
        IEnumerator Shoot(SlotAct a)
        {
            var gun = Fire(a);
            var coin = Put(a.Cells[0], ((OutlawSlot)G).FirstCoin + OutlawSlot.Tier(a.Value), a.Value);
            if (a.Value >= 25) { ScreenSound.Play("carpan", .8f); Sparks.Firework(World(coin.At), Tint(coin), cw * 1.4f, 24); Shake(10); }
            else ScreenSound.Play("para", .6f, 1 + Mathf.Min(.5f, a.Value * .03f));
            StartCoroutine(Bloom(coin, .26f, a.Value >= 25 ? 1.6f : 1));
            yield return Over(.30f, t => gun.Flash = .9f * (1 - t));
        }

        // Yonca bütün paraları katlar.
        IEnumerator Luckier(SlotAct a)
        {
            Fire(a);
            var clover = Put(a.Cells[0], G is OutlawSlot o ? o.Clover : G.Special);
            ScreenSound.Play("yildiz", .8f);
            yield return Bloom(clover, .3f, 1.5f);
            Rise(World(clover.At), "x" + a.Value, 84, over);
            Sparks.Wave(World(clover.At), ScreenKit.Hex("6AF08A"), bw * .8f, .6f);
            yield return Grow(clover, a.Value);
        }

        // Değerli bütün parçalar katlanır.
        IEnumerator Grow(Piece from, int factor)
        {
            int n = 0;
            var lit = new List<Piece>();
            foreach (var p in grid)
            {
                if (p == null || p == from || p.Value <= 0 || !Coin(p.Symbol)) continue;
                p.Value *= factor;
                p.Since = 0;
                p.Power = .7f;
                lit.Add(p);
                Sparks.Flash(World(p.At), Tint(p), cw * 1.3f, .35f);
                ScreenSound.Play("carpan", .45f, 1 + Mathf.Min(.6f, n++ * .06f));
                yield return Wait(.05f);
            }
            yield return Over(.25f, t => { foreach (var p in lit) p.Flash = .8f * (1 - t); });
        }

        // Kese bütün paraları toplar ve tabancayı yeniden doldurur.
        IEnumerator Pocket(SlotAct a)
        {
            var gun = Fire(a);
            var bag = Put(a.Cells[0], ((OutlawSlot)G).Bag);
            ScreenSound.Play("kutuac", .7f);
            yield return Bloom(bag, .3f, 1.5f);
            int n = 0;
            foreach (var p in grid)
            {
                if (p == null || p == bag || p.Value <= 0 || !Coin(p.Symbol)) continue;
                ScreenSound.Play("para", .5f, 1 + Mathf.Min(.7f, n++ * .05f));
                bag.Value += p.Value;
                p.Value = 0;
                bag.Since = 0;
                bag.Power = .5f;
                yield return Comet(World(p.At), World(bag.At), .12f, ScreenKit.Hex("FFD873", .8f), 44, 30);
            }
            bag.Value = a.Value;
            Rise(World(bag.At), a.Value + "x", 78, over);
            ScreenSound.Play("doldur", .8f);
            gun.Value += a.Extra;
            Rise(World(gun.At), "+" + a.Extra, 60, over);
            yield return Over(.4f, t => { bag.Glow = 1 - t; gun.Turn = 6.28f * ScreenKit.InOut(t); });
            bag.Glow = gun.Turn = 0;
        }

        // Tahtadaki paralar sırayla ödenir.
        IEnumerator Coins(SlotSpin spin)
        {
            long start = roundPay;
            int n = 0, sum = 0;
            foreach (var p in grid)
            {
                if (p == null || p.Value <= 0 || !Coin(p.Symbol)) continue;
                sum += p.Value;
                n++;
                ScreenSound.Play("para", .6f, 1 + Mathf.Min(.8f, n * .04f));
                Sparks.Fly(World(p.At), WinAt, 2, 42);
                Sparks.Flash(World(p.At), new Color(1, .85f, .4f, .9f), cw * 1.5f);
                p.Glow = .8f;
                ShowWin(start + sum * 100L);
                yield return Over(.13f, t => { p.Scale = 1 + .24f * Mathf.Sin(t * Mathf.PI); p.Flash = 1 - t; });
                p.Flash = 0;
            }
            roundPay = start + spin.Prize * 100L;
            ShowWin(roundPay);
            Rise(World(default), ScreenKit.Coins(spin.Prize * 100L * Bet), 88, over);
            ScreenSound.Play(spin.Prize >= 10 ? "kazan1" : "kazan0", .8f);
            yield return Wait(.55f);
        }

        // ---------- Dört Küp Altın ----------

        // Altın küp ne olacağını gösterir: renkler arasında döner.
        IEnumerator Change(SlotAct a, SlotFrame f)
        {
            var pots = (PotSlot)G;
            var p = grid[a.Cell];
            int[] faces = { pots.Twice, pots.Gather, pots.Secret };
            for (int i = 0; i < 10; i++)
            {
                p.Symbol = faces[i % 3];
                p.Flash = .7f;
                ScreenSound.Play("cita", .6f, 1 + i * .05f);
                yield return Over(.05f + i * .012f, t => { p.Scale = 1.15f - .1f * t; p.Turn = .25f * Mathf.Sin(t * 6.28f); });
            }
            p.Symbol = f.Grid[a.Cell];
            p.Turn = p.Flash = 0;
            ScreenSound.Play("carpan", .8f);
            yield return Bloom(p, .32f, 1.4f);
        }

        // Kırmızı küp gizli ödülünü gösterir.
        IEnumerator Reveal(SlotAct a)
        {
            var p = grid[a.Cell];
            ScreenSound.Play("gerilim", .5f, 1.5f);
            yield return Over(.7f, t => { p.Turn = .13f * Mathf.Sin(t * 70) * t; p.Scale = 1 + .3f * t; p.Glow = t; });
            p.Turn = 0;
            p.Value = a.Value;
            string name = a.Value switch { PotSlot.Mini => "MİNİ ÖDÜL", PotSlot.Minor => "KÜÇÜK ÖDÜL", PotSlot.Major => "BÜYÜK ÖDÜL", _ => null };
            if (name != null) Say(name);
            ScreenSound.Play("kutuac", .9f);
            ScreenSound.Play(a.Value >= PotSlot.Minor ? "kazan1" : "kazan0", .8f);
            Shake(a.Value >= PotSlot.Minor ? 14 : 6);
            Sparks.Coins(World(p.At), Mathf.Clamp(8 + a.Value / 4, 8, 34), H * .9f, 46, 1);
            Sparks.Firework(World(p.At), Tint(p), cw * 1.4f, 28);
            Rise(World(p.At), a.Value + "x", 78, over);
            yield return Over(.4f, t => { p.Scale = 1.3f - .3f * ScreenKit.Back(t); p.Glow = 1 - t; });
            p.Scale = 1;
            p.Glow = 0;
        }

        // Mavi küp görünen bütün değerlerin toplamını taşır.
        IEnumerator Collect(SlotAct a)
        {
            var p = grid[a.Cell];
            p.Value = a.Value;
            dragons.Add(p);
            yield return Gather();
        }

        // Mor küp görünen her değeri katlar.
        IEnumerator Times(SlotAct a)
        {
            var p = grid[a.Cell];
            ScreenSound.Play("simsek", .5f, 1.3f);
            StartCoroutine(Hop(a.Cell));
            Shake(9);
            Sparks.Wave(World(p.At), Tint(p), bw, .7f);
            Rise(World(p.At), "x" + a.Value, 88, over);
            yield return Wait(.2f);
            yield return Grow(p, a.Value);
            p.Value = a.Value;
            yield return Wait(.2f);
        }

        // ---------- Acı Biber Fiesta ----------

        // Pinyata sopayla kırılır, ekrandaki bütün biberler ona akar. Son dönüşte pinyata yoksa biberler kendileri ödenir.
        IEnumerator Fiesta(SlotSpin spin)
        {
            var men = new List<Piece>();
            var hot = new List<Piece>();
            foreach (var p in grid)
            {
                if (p == null) continue;
                if (p.Symbol == ((ChilliSlot)G).Pinata) men.Add(p);
                else if (p.Symbol == G.Special && p.Value > 0) hot.Add(p);
            }
            if (men.Count == 0) yield return Coins(spin);
            foreach (var man in men)
            {
                for (int k = 0; k < 3; k++)
                {
                    ScreenSound.Play("vurus", .8f, 1 + .1f * k);
                    Shake(5 + 3 * k);
                    Sparks.Spray(World(man.At), Vector2.up, 3.14f, 8, cw * 4, papers[k % papers.Length], cw * .3f);
                    float way = k % 2 == 0 ? 1 : -1;
                    yield return Over(.16f, t => { man.Turn = .5f * way * Mathf.Sin(t * Mathf.PI); man.Flash = .7f * (1 - t); man.Scale = 1 + .12f * (k + 1); });
                }
                ScreenSound.Play("pinyata", .9f);
                Shake(16);
                Sparks.Confetti(bw, World(man.At).y + ch, 60);
                Sparks.Firework(World(man.At), Tint(man), cw * 1.6f, 34);
                int sum = 0;
                var number = BigNumber.On(over, World(man.At).x, World(man.At).y - ch * .1f, 60);
                foreach (var p in hot)
                {
                    sum += p.Value;
                    ScreenSound.Play("para", .5f, 1 + Mathf.Min(.7f, sum * .01f));
                    p.Flash = .8f;
                    yield return Comet(World(p.At), World(man.At), .15f, ScreenKit.Hex("FF7A4A", .85f), 48, 40);
                    p.Flash = 0;
                    man.Since = 0;
                    man.Power = .6f;
                    number.Value = sum + "x";
                    Punch.Hit(number, .15f);
                }
                roundPay += sum * 100L;
                ShowWin(roundPay);
                Rise(World(man.At), ScreenKit.Coins(sum * 100L * Bet), 76, over);
                ScreenSound.Play("kazan1", .8f);
                Sparks.Fly(World(man.At), WinAt, Mathf.Clamp(4 + sum / 3, 4, 22), 42);
                yield return Wait(.5f);
                Destroy(number.gameObject);
                man.Turn = 0;
                man.Scale = 1;
            }
            foreach (var p in hot) { p.Value = 0; p.Spent = true; p.Glow = 0; }
        }

        // ---------- Kırk Ateş Yonca: kart ikramiyesi ----------

        static readonly string[] suitNames = { "SİNEK", "KARO", "KUPA", "MAÇA" };
        static readonly int[] suitCards = { 39, 26, 13, 0 };

        // On iki kapalı kart; aynı takımdan üçü o takımın ikramiyesini kazandırır.
        IEnumerator Cards(SlotSpin spin)
        {
            var layer = Curtain(out var dark, out var rays, .9f);
            ScreenKit.Shade(ScreenKit.Txt(layer, "KART İKRAMİYESİ", 0, H / 2 - 62, 900, 60, 44, ScreenKit.Hex("FFE48A"), heavy: true), -3, .7f);
            ScreenKit.Txt(layer, "Aynı takımdan üç kart o takımın ikramiyesini kazandırır.", 0, H / 2 - 108, 900, 34, 21, Color.white);
            var boxes = new RectTransform[4];
            var pips = new UnityEngine.UI.Image[4, 3];
            for (int s = 0; s < 4; s++)
            {
                var plate = ScreenKit.Plate(layer, (s - 1.5f) * 250, H / 2 - 184, 236, 96, ScreenKit.Hex("07060FE8"), 18);
                ScreenKit.Rim(plate.transform, ScreenKit.Hex(s is 1 or 2 ? "FF5A5A" : "C8D0E8"), 18, 2.4f);
                boxes[s] = plate.rectTransform;
                ScreenKit.Txt(plate.transform, suitNames[s], -52, 24, 120, 30, 20, ScreenKit.Hex(s is 1 or 2 ? "FF8A8A" : "E6ECFF"), heavy: true);
                BigNumber.On(plate.transform, -52, -14, 34, room: 120).Value = CloverSlot.Suits[s].ToString("N0", ScreenKit.Turkish) + "x";
                for (int i = 0; i < 3; i++) pips[s, i] = ScreenKit.Plate(plate.transform, 34 + i * 30, 0, 22, 22, new Color(1, 1, 1, .16f), 11);
            }
            float h = Mathf.Min(170, (H - 300) / 3), w = h * .7f;
            var cards = new RoundPic[12];
            var places = new Vector2[12];
            for (int i = 0; i < 12; i++)
            {
                places[i] = new Vector2((i % 6 - 2.5f) * (w + 22), H / 2 - 262 - h / 2 - i / 6 * (h + 26));
                cards[i] = RoundPic.On(layer, "q_sirt", 0, -H, w, h, h * .05f);
                cards[i].raycastTarget = false;
            }
            Sparks.transform.SetAsLastSibling();
            ScreenSound.Play("bonus", .8f);
            for (int i = 0; i < 12; i++)
            {
                int k = i;
                ScreenSound.Play("kart", .5f, 1 + i * .02f);
                StartCoroutine(Over(.28f, t => { cards[k].rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(0, -H * .6f), places[k], ScreenKit.Out(t)); cards[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 200 * (1 - ScreenKit.Out(t))); }));
                yield return Wait(.05f);
            }
            yield return Wait(.45f);
            var order = new int[12];
            for (int i = 0; i < 12; i++) order[i] = i;
            Luck.Shuffle(order);
            var found = new int[4];
            for (int n = 0; n < spin.Cards.Length; n++)
            {
                int suit = spin.Cards[n], at = order[n];
                bool close = found[suit] == 2;             // üçüncü kart: ikramiye geliyor
                var card = cards[at];
                if (close) { ScreenSound.Play("gerilim", .7f); yield return Over(.6f, t => card.rectTransform.localScale = Vector3.one * (1 + .12f * t + .02f * Mathf.Sin(t * 50))); }
                yield return Over(.12f, t => card.rectTransform.localScale = new Vector3(1 - t, 1.08f, 1));
                card.Show(QuickScreen.Card(suitCards[suit] + (n * 5 + suit * 3) % 13));
                ScreenSound.Play("kart", .8f);
                yield return Over(.14f, t => card.rectTransform.localScale = new Vector3(t, 1.08f - .08f * t, 1));
                var pip = pips[suit, found[suit]++];
                pip.color = ScreenKit.Hex("FFD23B");
                Punch.Hit(pip, .5f);
                ScreenSound.Play("carpan", .6f, 1 + .12f * found[suit]);
                Sparks.Flash(places[at], ScreenKit.Hex("FFE08A", .8f), h * 1.4f);
                yield return Comet(places[at], boxes[suit].anchoredPosition, .22f, ScreenKit.Hex("FFE08A", .8f), 44, 40);
                yield return Wait(.16f);
            }
            int won = spin.Cards[^1];
            ScreenSound.Play("kazan2");
            Shake(18);
            for (int i = 0; i < 4; i++) Sparks.Firework(new Vector2((i - 1.5f) * W * .22f, H * (.05f + .1f * (i % 2))), papers[i], 200);
            Sparks.Coins(new Vector2(0, -H * .4f), 40, H * 1.3f, 52, 1);
            Sparks.Wave(boxes[won].anchoredPosition, ScreenKit.Hex("FFD873"), 520, .7f);
            var prize = BigNumber.On(layer, 0, -H / 2 + 70, 92, room: W * .6f);
            prize.Value = ScreenKit.Coins(spin.Prize * 100L * Bet);
            yield return Over(.6f, t => { boxes[won].localScale = Vector3.one * (1 + .22f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2))); prize.transform.localScale = Vector3.one * ScreenKit.Back(t * 1.5f); });
            roundPay += spin.Pay;
            ShowWin(roundPay);
            yield return Pause(layer, dark, rays, 2.2f);
            Destroy(layer.gameObject);
        }

        // ---------- Falcı Bacı: kader çarkı ----------

        // Dıştaki çark dönüş sayısını, içteki bütün kazançların çarpanını verir.
        IEnumerator Wheel()
        {
            var ways = (WaysSlot)G;
            bool super = round.Buy == BuyKind.Super;
            var factors = new List<int>();
            for (int i = 0; i < ways.WheelFactors.Length; i++) if (!super || ways.SuperFactors[i] > 0) factors.Add(ways.WheelFactors[i]);
            var layer = Curtain(out var dark, out var rays, .9f);
            float r = Mathf.Min(330, H / 2 - 70), inner = r * .60f;
            var holder = ScreenKit.Node(layer, -W * .12f, 0, r * 2, r * 2, "Çark");
            ScreenKit.Pic(holder, "q_kapak", 0, 0, r * 2 + 64, r * 2 + 64).color = ScreenKit.Hex("FFC84A");
            RectTransform Ring(float radius, float hole, List<int> numbers, string[] tones, string before)
            {
                var ring = ScreenKit.Node(holder, 0, 0, radius * 2, radius * 2, "Halka");
                var slices = new Color[numbers.Count];
                for (int i = 0; i < slices.Length; i++) slices[i] = ScreenKit.Hex(tones[i % (tones.Length - (slices.Length % tones.Length == 1 ? 1 : 0))]);
                Pie.On(ring, radius, hole, slices);
                for (int i = 0; i < numbers.Count; i++)
                {
                    float a = Pie.Angle(i, numbers.Count), at = Mathf.Lerp(hole, radius, .56f);
                    var n = BigNumber.On(ring, Mathf.Cos(a) * at, Mathf.Sin(a) * at, Mathf.Min(r * .13f, 6.28f * at / numbers.Count * .42f));
                    n.Value = before + numbers[i];
                    n.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90);
                }
                return ring;
            }
            var spins = new List<int>(ways.WheelSpins);
            var outer = Ring(r, inner, spins, new[] { "8A3AF0", "E8304A", "2A6AE8", "F09A1E" }, "");
            var middle = Ring(inner - 6, r * .16f, factors, new[] { "D8309A", "3A1A8A", "1E9A8A" }, "x");
            var bulbs = LightRing.Round(holder, 0, 0, r + 17, 34, ScreenKit.Hex("FFD873"), 12);
            ScreenKit.Pic(holder, "q_altin", 0, 0, r * .34f, r * .34f);
            ScreenKit.Pic(holder, "q_ok", 0, r + 8, 84, 84);
            float x = W * .27f;
            ScreenKit.Shade(ScreenKit.Txt(layer, "KADER ÇARKI", x, 200, 460, 60, 44, ScreenKit.Hex("FFE48A"), heavy: true), -3, .7f);
            ScreenKit.Txt(layer, "BEDAVA DÖNÜŞ", x, 116, 400, 34, 22, ScreenKit.Hex("E6E0FF"), heavy: true);
            var count = BigNumber.On(layer, x, 52, 88);
            ScreenKit.Txt(layer, "BÜTÜN KAZANÇLARIN ÇARPANI", x, -40, 460, 34, 22, ScreenKit.Hex("E6E0FF"), heavy: true);
            var factor = BigNumber.On(layer, x, -104, 88);
            Sparks.transform.SetAsLastSibling();
            var top = holder.anchoredPosition + new Vector2(0, r - 10);

            IEnumerator Turn(RectTransform ring, int slot, int slices, float seconds, float way)
            {
                float each = 360f / slices, to = way * 360 * 5 + (slot + .5f) * each + Random.Range(-.32f, .32f) * each, tick = 0;
                bulbs.Now = LightRing.Beat.Spin;
                ScreenSound.Play("vin", .5f);
                yield return Over(seconds, t =>
                {
                    float at = to * (1 - Mathf.Pow(1 - t, 3));
                    ring.localRotation = Quaternion.Euler(0, 0, at);
                    if (Mathf.Floor(at / each) == tick) return;
                    tick = Mathf.Floor(at / each);
                    ScreenSound.Play("cita", .6f);
                    Sparks.Spray(top, new Vector2(-way, .2f), .5f, 2, 360, ScreenKit.Hex("FFD873"), 32);
                });
                bulbs.Now = LightRing.Beat.Win;
                Punch.Hit(holder, .05f);
                ScreenSound.Play("kazan1", .8f);
                Sparks.Firework(top, ScreenKit.Hex("FFD873"), 190, 26);
            }
            yield return Wait(.3f);
            yield return Turn(outer, spins.IndexOf(round.WheelSpins), spins.Count, 3.2f, 1);
            count.Value = round.WheelSpins.ToString();
            Punch.Hit(count, .3f);
            yield return Wait(.35f);
            yield return Turn(middle, factors.IndexOf(round.WheelFactor), factors.Count, 3.0f, -1);
            factor.Value = "x" + round.WheelFactor;
            Punch.Hit(factor, .3f);
            Shake(12);
            if (round.Spins[1].Of > round.WheelSpins)
            {
                yield return Wait(.3f);
                count.Value = round.Spins[1].Of.ToString();  // fazladan saçılım dönüş ekler
                Punch.Hit(count, .3f);
                ScreenSound.Play("carpan", .8f);
            }
            Sparks.Confetti(W, H / 2, 70);
            yield return Pause(layer, dark, rays, auto > 0 ? 1.2f : 2.4f);
            leftNumber.Value = round.Spins[1].Of.ToString();
            Destroy(layer.gameObject);
            Badge(round.WheelFactor, true);
        }
    }
}
