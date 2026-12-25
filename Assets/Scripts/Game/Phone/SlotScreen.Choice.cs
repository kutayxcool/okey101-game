using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Bedava dönüşü oyuncunun seçtiği oyunlar: seçim sayfası, seçilen paketin rozeti ve bu oyunların kendi canlandırmaları.
    internal sealed partial class SlotScreen
    {
        sealed class Pack { internal string Title, Big, Unit = "DÖNÜŞ", Note, Short, Tone; internal int Symbol; }

        /// <summary>Yalnız denemede (MobileShots): bu paket kendiliğinden seçilir.</summary>
        internal int Preset = -1;
        bool asking;                                       // bonus geldi, paket daha seçilmedi

        string PickKey => "okey_mobil_secim_" + Id;

        Pack[] Packs()
        {
            bool super = round.Buy == BuyKind.Super;
            switch (G)
            {
                case WestSlot w:
                    return new[]
                    {
                        new Pack { Title = "MEYHANE", Big = w.Spins.ToString(), Symbol = 4, Tone = "E8A03A", Note = "Jokerler yerine yapışır, her kazanç 2 katıyla ödenir.", Short = "jokerler yapışır" },
                        new Pack { Title = "TREN SOYGUNU", Big = w.Spins.ToString(), Symbol = 1, Tone = "4A9AE8", Note = "Her joker çarpanı 1 artırır ve 1 dönüş ekler.", Short = "her joker +1 kat" },
                        new Pack { Title = "ÖĞLE DÜELLOSU", Big = w.Spins.ToString(), Symbol = 11, Tone = "E84A3A", Note = "Jokerler yapışır; üst üste gelen joker 2, sonra 3 kat olur.", Short = "üst üste joker 3 kat" }
                    };
                case ManorSlot m:
                    return new[]
                    {
                        new Pack { Title = "LEYDİ", Big = m.Hosts[0].ToString(), Symbol = 0, Tone = "E83A5A", Note = $"Bütün kazançlar {(super ? 10 : 5)} katıyla ödenir.", Short = "bütün kazançlar" },
                        new Pack { Title = "KONT", Big = m.Hosts[1].ToString(), Symbol = 1, Tone = "8A5AF0", Note = $"Kazananlar düşer; art arda kazanç {ManorSlot.Steps[^1] * (super ? 3 : 1)} kata kadar çıkar.", Short = "art arda kazanç" },
                        new Pack { Title = "YARASA BEY", Big = m.Hosts[2].ToString(), Symbol = 2, Tone = "3AA0E8", Note = "Yarasalar simgeleri çarpanlı jokere çevirir.", Short = "yarasalar joker getirir" },
                        new Pack { Title = "GÜL HANIM", Big = m.Hosts[3].ToString(), Symbol = 3, Tone = "4AC86A", Note = "Sarmaşık büyür, güller simgeleri jokere çevirir.", Short = "güller joker olur" }
                    };
                case ThroneSlot t:
                    return new[]
                    {
                        new Pack { Title = "GÖKYÜZÜ", Big = t.SideSpins[0].ToString(), Symbol = 0, Tone = "4AB4FF", Note = "Tanrılar sık çarpışır, çarpanlar küçüktür: en çok 50 kat.", Short = "sık çarpışma" },
                        new Pack { Title = "YERALTI", Big = t.SideSpins[1].ToString(), Symbol = 1, Tone = "FF5A2A", Note = "Tanrılar seyrek çarpışır, çarpanlar büyüktür: 200 kata kadar.", Short = "büyük çarpanlar" }
                    };
                case PiggySlot p:
                {
                    var tones = new[] { "4AC86A", "4A9AE8", "B45AF0", "E8504A" };
                    var list = new Pack[p.PackSpins.Length];
                    for (int i = 0; i < list.Length; i++)
                    {
                        int factor = p.PackFactors[i] * (super ? p.SuperTimes : 1);
                        list[i] = new Pack { Title = $"HER KAZANÇ x{factor}", Big = p.PackSpins[i].ToString(), Symbol = new[] { 1, 0, 10, 11 }[i], Tone = tones[i], Note = i == 0 ? "Çok dönüş, küçük çarpan" : i == list.Length - 1 ? "Az dönüş, büyük çarpan" : "Orta yol", Short = "her kazanç" };
                    }
                    return list;
                }
                case WaysSlot { PackSpins: not null } l:
                {
                    var tones = new[] { "4AC86A", "4A9AE8", "B45AF0", "E8504A", "FFC23A" };
                    var list = new Pack[l.PackSpins.Length];
                    for (int i = 0; i < list.Length; i++)
                        list[i] = i == list.Length - 1
                            ? new Pack { Title = "GİZEMLİ", Big = "?", Unit = "SÜRPRİZ", Symbol = 0, Tone = tones[i], Note = "Dört paketten biri rastgele gelir.", Short = "" }
                            : new Pack { Title = $"x{l.WildSets[i][0]}  x{l.WildSets[i][1]}  x{l.WildSets[i][2]}", Big = l.PackSpins[i].ToString(), Symbol = new[] { 4, 3, 2, 1 }[i], Tone = tones[i], Note = "Jokerler bu çarpanları taşır, toplanır.", Short = "joker çarpanları" };
                    return list;
                }
            }
            return null;
        }

        // Oyuncu paketini seçer; tur ancak o zaman kurulur ve ödenir.
        IEnumerator Pick()
        {
            var packs = Packs();
            int n = packs.Length, picked = -1;
            var layer = Curtain(out var dark, out var rays, .92f);
            ScreenKit.Shade(ScreenKit.Txt(layer, G is ManorSlot ? "EV SAHİBİNİ SEÇ" : G is ThroneSlot ? "TARAFINI SEÇ" : "BEDAVA DÖNÜŞÜNÜ SEÇ", 0, H / 2 - 62, 900, 70, 48, ScreenKit.Hex("FFE48A"), heavy: true), -3, .7f);
            var hint = ScreenKit.Txt(layer, "Ortalama kazanç hepsinde aynı; dalgalanması farklı", 0, H / 2 - 112, 900, 34, 21, new Color(1, 1, 1, .75f));
            float gap = 20, w = Mathf.Min(n > 4 ? 290 : 350, (W - 70) / n - gap), h = Mathf.Min(590, H - 210);
            var cards = new RectTransform[n];
            var groups = new CanvasGroup[n];
            var homes = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                int k = i;
                bool open = Wallet.PackOpen(Id, i);
                var p = packs[i];
                homes[i] = new Vector2((i - (n - 1) / 2f) * (w + gap), -52);
                var tone = ScreenKit.Hex(p.Tone);
                var card = cards[i] = ScreenKit.Node(layer, homes[i].x, homes[i].y - H, w, h, "Paket");
                groups[i] = card.gameObject.AddComponent<CanvasGroup>();
                var plate = ScreenKit.Plate(card, 0, 0, w, h, Color.Lerp(ScreenKit.Hex(look.Panel), tone, .20f), 28, .35f);
                plate.raycastTarget = true;
                ScreenKit.Rim(plate.transform, open ? tone : new Color(1, 1, 1, .25f), 28, 4);
                float s = Mathf.Min(w * .72f, h * .40f), y = h / 2 - s * .5f - 22;
                var ray = ScreenKit.Pic(plate.transform, "isin", 0, y, s * 1.35f, s * 1.35f);
                ray.material = ScreenKit.Glow;
                ray.color = new Color(tone.r, tone.g, tone.b, open ? .6f : .15f);
                ray.gameObject.AddComponent<SlowTurn>().Speed = i % 2 == 0 ? 14 : -14;
                var face = Symbol(plate.transform, Id, p.Symbol, 0, y, s);
                if (!open) face.color = new Color(.32f, .32f, .38f);
                ScreenKit.Shade(ScreenKit.Txt(plate.transform, p.Title, 0, y - s * .5f - 24, w - 22, 46, 34, Color.white, heavy: true), -2.5f, .7f);
                float below = y - s * .5f - 48, room = h / 2 + below;
                if (open)
                {
                    float big = Mathf.Min(82, room * .36f);
                    if (BigNumber.Writes(p.Big)) BigNumber.On(plate.transform, 0, below - room * .24f, big, room: w - 30).Value = p.Big;
                    else ScreenKit.Shade(ScreenKit.Txt(plate.transform, p.Big, 0, below - room * .24f, w - 30, big * 1.3f, (int)(big * 1.1f), ScreenKit.Hex("FFC83A"), heavy: true), -4, .8f);
                    ScreenKit.Txt(plate.transform, p.Unit, 0, below - room * .47f, w - 30, 28, 19, ScreenKit.Hex("E6E0FF"), heavy: true);
                    ScreenKit.Txt(plate.transform, p.Note, 0, below - room * .76f, w - 34, room * .40f, 23, new Color(1, 1, 1, .9f));
                }
                else
                {
                    int left = ManorSlot.OpensAt[i] - Wallet.Club.nights;
                    ScreenKit.Pic(plate.transform, "q_kilit", 0, below - room * .28f, room * .42f, room * .42f);
                    ScreenKit.Txt(plate.transform, $"{left} bonus sonra açılır", 0, below - room * .72f, w - 30, room * .3f, 24, new Color(1, 1, 1, .75f));
                }
                if (open) Gloss.On(plate.transform, w, h, 4 + i * .6f);
                var tap = Tap.On(plate, () => { if (picked < 0) picked = k; }, null);
                tap.Hover = 1.04f;
                if (!open) tap.enabled = false;
            }
            Sparks.transform.SetAsLastSibling();
            ScreenSound.Play("vin", .7f);
            yield return Over(.75f, t => { for (int i = 0; i < n; i++) cards[i].anchoredPosition = homes[i] + Vector2.down * (H * (1 - ScreenKit.Back(t * 1.7f - i * .14f))); });

            // Otomatik çevirmede son seçim kendiliğinden açılır.
            float wait = Preset >= 0 ? 2.2f : auto > 0 ? 9 : -1;
            int last = Preset >= 0 ? Preset : PlayerPrefs.GetInt(PickKey, 0);
            if (!Wallet.PackOpen(Id, last)) last = 0;
            while (picked < 0)
            {
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 16);
                for (int i = 0; i < n; i++) cards[i].anchoredPosition = homes[i] + Vector2.up * (5 * Mathf.Sin(Time.unscaledTime * 1.8f + i));
                if (wait >= 0)
                {
                    wait -= Time.unscaledDeltaTime;
                    hint.text = $"{Mathf.CeilToInt(Mathf.Max(0, wait))} saniye sonra son seçimin açılır";
                    if (wait <= 0) picked = last;
                }
                yield return null;
            }
            asking = false;
            if (Preset < 0) PlayerPrefs.SetInt(PickKey, picked);
            round = Wallet.Settle(picked);
            Hidden = round.Prize(Bet);
            App.Touch();

            // Seçilen kart ortaya gelir, ötekiler söner.
            ScreenSound.Play("kazan1");
            var chosen = cards[picked];
            var tint = ScreenKit.Hex(packs[picked].Tone);
            chosen.SetAsLastSibling();
            Sparks.transform.SetAsLastSibling();
            Sparks.Wave(homes[picked], tint, w * 2.4f, .6f);
            Sparks.Burst(homes[picked], tint, w * .8f, 26);
            var from = chosen.anchoredPosition;
            hint.text = "";
            yield return Over(.55f, t =>
            {
                float q = ScreenKit.InOut(t);
                for (int i = 0; i < n; i++)
                {
                    if (i == picked) continue;
                    groups[i].alpha = 1 - ScreenKit.Out(t * 1.4f);
                    cards[i].localScale = Vector3.one * (1 - .25f * q);
                }
                chosen.anchoredPosition = Vector2.Lerp(from, new Vector2(0, homes[picked].y), q);
                chosen.localScale = Vector3.one * (1 + .10f * q);
            });
            if (packs[picked].Big == "?") yield return Unmask(chosen, packs, w, h);
            else yield return Wait(.35f);
            yield return Over(.25f, t => { groups[picked].alpha = 1 - t; chosen.localScale = Vector3.one * (1.10f + .5f * t * t); });
            Destroy(layer.gameObject);
        }

        // Gizemli paket: dört paketin yüzü hızla geçer, çıkan kalır.
        IEnumerator Unmask(RectTransform card, Pack[] packs, float w, float h)
        {
            ScreenKit.Wipe(card);
            var plate = ScreenKit.Plate(card, 0, 0, w, h, ScreenKit.Hex("1A0E04F8"), 28, .35f);
            var rim = ScreenKit.Rim(plate.transform, Color.white, 28, 5);
            float s = Mathf.Min(w * .72f, h * .40f);
            var face = Symbol(plate.transform, Id, 0, 0, h / 2 - s * .5f - 22, s);
            var title = ScreenKit.Shade(ScreenKit.Txt(plate.transform, "", 0, h / 2 - s - 46, w - 22, 44, 30, Color.white, heavy: true), -2.5f, .7f);
            var number = BigNumber.On(plate.transform, 0, -h * .16f, 92, room: w - 30);
            ScreenKit.Txt(plate.transform, "DÖNÜŞ", 0, -h * .16f - 74, w - 30, 28, 20, ScreenKit.Hex("E6E0FF"), heavy: true);
            const int steps = 17;
            for (int i = 0; i <= steps; i++)
            {
                var p = packs[i == steps ? round.Choice : (round.Choice + steps - i) % (packs.Length - 1)];
                Show(face, Id, p.Symbol);
                title.text = p.Title;
                number.Value = p.Big;
                rim.color = ScreenKit.Hex(p.Tone);
                plate.color = Color.Lerp(ScreenKit.Hex(look.Panel), ScreenKit.Hex(p.Tone), .25f);
                ScreenSound.Play("cita", .6f, 1 + i * .03f);
                Punch.Hit(face, .05f);
                yield return Wait(.05f + i * i * .0011f);
            }
            ScreenSound.Play("carpan");
            Punch.Hit(number, .4f);
            Sparks.Wave(card.anchoredPosition, rim.color, w * 2.6f, .6f);
            Sparks.Firework(card.anchoredPosition, rim.color, 240, 30);
            yield return Wait(.9f);
        }

        // Seçilen paket çarpan kutusunda durur; çarpan yoksa simgesi görünür.
        void PackFace(bool symbol)
        {
            var p = Packs()[round.Choice];
            badge.gameObject.SetActive(true);
            badgeTitle.text = p.Title;
            badgeNote.text = p.Short;
            ScreenKit.Wipe(chosenBox);
            if (!symbol) return;
            badgeNumber.Value = "";
            Symbol(chosenBox, Id, p.Symbol, 0, 0, 96);
        }

        // ---------- Ölü ya da Diri ----------

        // Tren soygunu: her joker çarpanı büyütür ve bir dönüş ekler; duyuru dönüşü bekletmez.
        IEnumerator Robbed(SlotSpin spin)
        {
            ScreenSound.Play("duduk", .7f);
            foreach (var p in grid)
            {
                if (p == null || p.Symbol != G.Wild) continue;
                Sparks.Fly(World(p.At), badge.anchoredPosition, 3, 44, .05f);
                StartCoroutine(Hop(p.Cell));
            }
            Badge(spin.Meter, true);
            leftNumber.Value = (int.Parse(leftNumber.Value) + spin.Added).ToString();
            Punch.Hit(leftNumber, .5f);
            Say($"+{spin.Added} DÖNÜŞ  ·  ÇARPAN x{spin.Meter}");
            yield return Wait(.75f);
        }

        // Yapışmış jokerin üstüne bir joker daha düştü.
        void Loaded(List<(Piece p, int to)> raised)
        {
            if (raised.Count == 0) return;
            ScreenSound.Play("doldur", .9f);
            foreach (var (p, to) in raised)
            {
                p.Value = to;
                StartCoroutine(Hop(p.Cell));
                Sparks.Wave(World(p.At), ScreenKit.Hex("FFB43A"), cw * 2, .45f);
                Rise(World(p.At), "x" + to, 46, over);
            }
        }

        // ---------- Gece Konağı ----------

        // Yarasalar uçar, güller açar ya da kızıl ay makaraları baştan aşağı jokere boyar.
        IEnumerator Haunt(SlotAct a) => a.Extra switch { ManorSlot.Bat => Bats(a), ManorSlot.Vine => Roses(a), _ => Crimson(a) };

        IEnumerator Bats(SlotAct a)
        {
            ScreenSound.Play("kanat", .8f);
            ScreenSound.Play("vin", .6f, .8f);
            var flock = new List<(RectTransform bat, Vector2 from, Vector2 bow, int cell, float at)>();
            int extra = Mathf.Max(0, 7 - a.Cells.Length);  // boşa uçanlar sürüyü kalabalık gösterir
            for (int i = 0; i < a.Cells.Length + extra; i++)
            {
                float side = i % 2 == 0 ? -1 : 1, size = cw * Random.Range(.62f, .9f);
                var from = World(new Vector2(side * (bw * .5f + 160), Random.Range(-bh * .3f, bh * .6f)));
                var bat = ScreenKit.Pic(over, "q_yarasa", from.x, from.y, size, size).rectTransform;
                flock.Add((bat, from, new Vector2(0, Random.Range(80f, 240f) * (i % 3 == 0 ? -1 : 1)), i < a.Cells.Length ? a.Cells[i] : -1, i * .055f));
            }
            float all = .72f + flock.Count * .055f;
            var done = new bool[flock.Count];
            for (float t = 0; t < all; t += Time.unscaledDeltaTime * Pace)
            {
                for (int i = 0; i < flock.Count; i++)
                {
                    var (bat, from, bow, cell, at) = flock[i];
                    if (done[i]) continue;
                    float q = Mathf.Clamp01((t - at) / .68f);
                    var to = cell >= 0 ? World(Spot(cell)) : new Vector2(-from.x * 1.1f, from.y + 120);
                    bat.anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(q)) + bow * Mathf.Sin(q * Mathf.PI);
                    bat.localScale = new Vector3(1 - .42f * Mathf.Abs(Mathf.Sin(t * 26 + i)), 1 + .12f * Mathf.Sin(t * 26 + i), 1);
                    bat.localRotation = Quaternion.Euler(0, 0, 14 * Mathf.Sin(t * 9 + i));
                    if (q < 1) continue;
                    done[i] = true;
                    bat.gameObject.SetActive(false);
                    if (cell < 0) continue;
                    ScreenSound.Play("carpan", .5f, .8f + i * .06f);
                    Break(cell, 2);
                    StartCoroutine(Bloom(Put(cell, G.Wild), .28f));
                }
                yield return null;
            }
            for (int i = 0; i < flock.Count; i++)
            {
                if (!done[i] && flock[i].cell >= 0) { Break(flock[i].cell, 2); StartCoroutine(Bloom(Put(flock[i].cell, G.Wild), .2f)); }
                Destroy(flock[i].bat.gameObject);
            }
            yield return Wait(.32f);
            if (a.Value > 1) { ScreenSound.Play("boynuz", .6f); Rise(World(new Vector2(0, bh * .30f)), "x" + a.Value, 96, over); yield return Wait(.65f); }
        }

        IEnumerator Roses(SlotAct a)
        {
            ScreenSound.Play("yildiz", .8f, .8f);
            var order = new List<int>(a.Cells);
            // Sarmaşık orta makaradan yanlara, aşağıdan yukarı büyür.
            int Far(int cell) => Mathf.Abs(cell / G.Rows - G.Reels / 2) * 10 + G.Rows - 1 - cell % G.Rows;
            order.Sort((x, y) => Far(x).CompareTo(Far(y)));
            var from = World(new Vector2(0, -bh / 2));
            float step = Mathf.Min(.11f, 1.1f / order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                int cell = order[i];
                var at = World(Spot(cell));
                StartCoroutine(Comet(from, at, .16f, ScreenKit.Hex("5AD86A", .8f), cw * .28f, i % 2 == 0 ? 40 : -40));
                StartCoroutine(Flower(cell, at));
                from = at;
                yield return Wait(step);
            }
            yield return Wait(.62f);
            IEnumerator Flower(int cell, Vector2 at)
            {
                yield return Wait(.14f);
                var rose = ScreenKit.Pic(over, "q_gul", at.x, at.y, cw * 1.05f, cw * 1.05f);
                ScreenSound.Play("elmas", .35f, .8f + .04f * (cell % 7));
                yield return Over(.24f, t => { rose.rectTransform.localScale = Vector3.one * ScreenKit.Back(t); rose.rectTransform.localRotation = Quaternion.Euler(0, 0, 120 * (1 - ScreenKit.Out(t))); });
                Break(cell, 1);
                StartCoroutine(Bloom(Put(cell, G.Wild), .26f));
                yield return Over(.18f, t => { rose.color = new Color(1, 1, 1, 1 - t); rose.rectTransform.localScale = Vector3.one * (1 + .5f * t); });
                Destroy(rose.gameObject);
            }
        }

        IEnumerator Crimson(SlotAct a)
        {
            var centre = World(default);
            var shade = ScreenKit.Plate(over, centre.x, centre.y, bw + 12, bh + 12, new Color(.10f, 0, .02f, 0), 20);
            var moon = ScreenKit.Pic(over, "isin", centre.x, centre.y + bh * .2f, bh * 1.5f, bh * 1.5f);
            moon.material = ScreenKit.Glow;
            moon.gameObject.AddComponent<SlowTurn>().Speed = 40;
            ScreenSound.Play("uluma", .7f, .8f);
            yield return Over(.7f, t => { shade.color = new Color(.16f, 0, .03f, .72f * t); moon.color = new Color(1, .10f, .16f, .75f * t); });
            Shake(10);
            var reels = new List<int>();
            foreach (int cell in a.Cells) if (!reels.Contains(cell / G.Rows)) reels.Add(cell / G.Rows);
            Destroy(shade.gameObject);
            foreach (int c in reels)
            {
                ScreenSound.Play("patlama", .6f, .9f);
                Kick(-10);
                Dust(c);
                Sparks.Flash(World(new Vector2(ColX(c), 0)), ScreenKit.Hex("FF2A4A"), cw * 3.4f, .5f);
                for (int r = 0; r < G.Rows; r++) { Break(c * G.Rows + r, 2); StartCoroutine(Bloom(Put(c * G.Rows + r, G.Wild), .34f)); }
                yield return Wait(.26f);
            }
            yield return Over(.35f, t => moon.color = new Color(1, .10f, .16f, .75f * (1 - t)));
            Destroy(moon.gameObject);
        }
    }
}
