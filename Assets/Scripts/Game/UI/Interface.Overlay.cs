using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Masa göstergeleri (Ayarlar > Masa Göstergeleri): rulette gelen sayı çarkın üstünde 3 saniye yanar,
    // yirmibirde krupiyenin ve senin elinin üstünde puan, zar oyunlarında her zarın üstünde gelen sayı yazar.
    public sealed partial class Interface
    {
        const float RouletteFlashSeconds = 3f;
        RectTransform rouletteFlash;
        Image rouletteFlashFill;
        Text rouletteFlashNumber, rouletteFlashInfo;
        float rouletteFlashUntil;
        int lastRouletteStage = -1, lastRouletteRound = -1;

        void TableOverlays(Snapshot v)
        {
            BeginBadges();
            bool on = prefs.tableOverlays && v.IsCasino && v.casino != null;
            RouletteFlash(v, on && v.game == RoomRules.Roulette);
            if (on && v.game == RoomRules.Blackjack) BlackjackBadges(v);
            if (v.IsCasino && v.casino != null && v.game == RoomRules.Poker) TellBadges(v);
            MeldPoints();
            DiceBadges(v, prefs.tableOverlays && v.IsParlor && v.parlor != null && RoomRules.IsDiceGame(v.game));
            EndBadges();
        }

        // Açılan perlerin puanı masanın üstünde yükselip söner.
        void MeldPoints()
        {
            var list = app.board?.Popups;
            if (list == null) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                if (Time.time >= p.Until) { list.RemoveAt(i); continue; }
                if (!prefs.tableOverlays || Time.time < p.From) continue;
                float t = Time.time - p.From, alpha = Mathf.Min(1f, t / .15f) * Mathf.Clamp01((p.Until - Time.time) / .5f);
                ShowBadge("per" + i, p.World, p.Text, "1D3B2ACC", "FFE9A8", 26, 14f + 22f * Mathf.Min(1f, t), alpha);
            }
        }

        // ---------- Rozetler: dünyadaki bir noktanın üstünde duran küçük sade etiketler ----------

        sealed class Badge { public RectTransform rect; public Image fill; public Text text; public bool used; }
        readonly Dictionary<string, Badge> badges = new();

        void BeginBadges() { foreach (var b in badges.Values) b.used = false; }

        void EndBadges()
        {
            foreach (var b in badges.Values)
                if (!b.used && b.rect && b.rect.gameObject.activeSelf) b.rect.gameObject.SetActive(false);
        }

        // world: dünyadaki nokta; lift: ekranda yukarı kaydırma (px); size: yazı boyu.
        Badge ShowBadge(string key, Vector3 world, string text, string bg, string ink, int size, float lift, float alpha = 1f)
        {
            if (resume && resume.activeSelf) return null; // menü açıkken rozetler menünün üstüne binmesin
            var screen = app.board?.WorldToScreen(world);
            if (!screen.HasValue) return null;
            if (!badges.TryGetValue(key, out var b) || !b.rect)
            {
                b = badges[key] = new Badge();
                b.rect = Surface(page, 0, 0, 60, 40, bg, radius: 10, rimHex: "00000055", shadow: true, gradient: .08f);
                b.rect.gameObject.name = "Rozet " + key;
                b.rect.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                b.fill = b.rect.GetComponent<Image>();
                b.text = Label(b.rect, "", 0, 0, size, 200, ink, 60, FontStyle.Bold);
            }
            b.used = true;
            b.text.text = text;
            b.text.fontSize = size;
            b.text.color = ColorOf(ink);
            b.fill.color = ColorOf(bg);
            float w = Mathf.Max(size * 1.7f, b.text.preferredWidth + size * .9f), h = size * 1.6f;
            b.rect.sizeDelta = new Vector2(w, h);
            ((RectTransform)b.text.transform).sizeDelta = new Vector2(w, h);
            var canvas = b.rect.parent as RectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen.Value, null, out var local);
            b.rect.anchoredPosition = local + new Vector2(0, lift);
            b.rect.GetComponent<CanvasGroup>().alpha = alpha;
            if (!b.rect.gameObject.activeSelf) b.rect.gameObject.SetActive(true);
            b.rect.SetAsLastSibling();
            return b;
        }

        // İki rozet üst üste biniyorsa ortalarından yana doğru eşit açılır.
        static void Separate(Badge a, Badge b)
        {
            const float gap = 6;
            if (a == null || b == null) return;
            if (a.rect.anchoredPosition.x > b.rect.anchoredPosition.x) (a, b) = (b, a);
            Vector2 pa = a.rect.anchoredPosition, pb = b.rect.anchoredPosition;
            float need = (a.rect.sizeDelta.x + b.rect.sizeDelta.x) * .5f + gap - (pb.x - pa.x);
            if (need <= 0 || Mathf.Abs(pa.y - pb.y) >= (a.rect.sizeDelta.y + b.rect.sizeDelta.y) * .5f + gap) return;
            float y = Mathf.Max(pa.y, pb.y); // yan yana aynı hizada okunsun
            a.rect.anchoredPosition = new Vector2(pa.x - need * .5f, y);
            b.rect.anchoredPosition = new Vector2(pb.x + need * .5f, y);
        }

        // ---------- Zar: zarlar durunca her zarın üstünde gelen sayı ----------

        float diceShowUntil;
        int diceSeenSeq = -1, dicePendingSeq = -1, diceShowRoller = -1;
        int[] diceShown;

        void DiceBadges(Snapshot v, bool on)
        {
            if (!on) { diceSeenSeq = dicePendingSeq = -1; return; }
            var p = v.parlor;
            if (diceSeenSeq < 0) diceSeenSeq = p.rollSeq;          // masaya ilk girişte eski atışı gösterme
            else if (p.rollSeq != diceSeenSeq) { diceSeenSeq = p.rollSeq; dicePendingSeq = p.rollSeq; }
            bool rolling = app.board?.Parlor?.DiceRolling == true;
            if (dicePendingSeq >= 0 && !rolling && p.dice != null && p.dice.Length > 0)
            {
                dicePendingSeq = -1;
                diceShown = (int[])p.dice.Clone();
                diceShowRoller = p.roller;
                diceShowUntil = Time.unscaledTime + RouletteFlashSeconds;
            }
            if (rolling || diceShown == null || Time.unscaledTime >= diceShowUntil) return;
            var worlds = app.board?.Parlor?.DiceWorlds(diceShowRoller);
            if (worlds == null) return;
            float left = diceShowUntil - Time.unscaledTime;
            float alpha = Mathf.Clamp01(left / .35f);
            const float lift = 68;
            Badge first = null, last = null;
            for (int i = 0; i < worlds.Length && i < diceShown.Length; i++)
            {
                last = ShowBadge("zar" + i, worlds[i], diceShown[i].ToString(), "F7F2E6F4", "1B1510", 34, lift, alpha);
                Separate(first, last);
                first ??= last;
            }
            // Karşı koltuğun zarları bildirim şeridinin dibine düşer; sayılar o zaman zarların altında durur.
            var strip = (RectTransform)toast.transform.parent;
            float edge = strip.localPosition.y - strip.rect.height * strip.pivot.y - 6;
            if (first == null || first.rect.localPosition.y + first.rect.rect.height * .5f <= edge) return;
            first.rect.anchoredPosition -= new Vector2(0, 2 * lift);
            if (last != first) last.rect.anchoredPosition -= new Vector2(0, 2 * lift);
        }

        // ---------- Rulet ----------

        void RouletteFlash(Snapshot v, bool on)
        {
            if (!on)
            {
                if (rouletteFlash) rouletteFlash.gameObject.SetActive(false);
                return;
            }
            var c = v.casino;
            // Top durunca (Sonuç aşamasına geçiş) 3 saniye göster.
            if (c.stage == (int)RouletteStage.Result && c.result >= 0 && (lastRouletteStage != c.stage || lastRouletteRound != c.round) && lastRouletteStage >= 0)
                ShowRouletteResult(c.result);
            lastRouletteStage = c.stage;
            lastRouletteRound = c.round;
            if (!rouletteFlash) return;
            bool visible = Time.unscaledTime < rouletteFlashUntil;
            rouletteFlash.gameObject.SetActive(visible);
            if (!visible) return;
            // Çarkın ekrandaki yerinin biraz üstü; çark görünmüyorsa ekranın üst ortası.
            var screen = app.board?.ScreenPoint(TableLayout.RouletteWheel + Vector3.up * 1.02f);
            var canvas = rouletteFlash.parent as RectTransform;
            Vector2 pos = new Vector2(0, 150);
            if (screen.HasValue && canvas)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen.Value, null, out var local);
                var half = canvas.rect.size * .5f - new Vector2(90, 80);
                pos = new Vector2(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y));
            }
            rouletteFlash.anchoredPosition = pos;
            // Belirirken hafif büyüyüp oturur, sonda söner.
            float age = RouletteFlashSeconds - (rouletteFlashUntil - Time.unscaledTime);
            float pop = 1f + .25f * Mathf.Exp(-age * 9f);
            float fade = Mathf.Clamp01((rouletteFlashUntil - Time.unscaledTime) / .35f);
            rouletteFlash.localScale = Vector3.one * pop;
            var group = rouletteFlash.GetComponent<CanvasGroup>();
            if (group) group.alpha = fade;
        }

        void ShowRouletteResult(int n)
        {
            if (!rouletteFlash)
            {
                rouletteFlash = Surface(page, 0, 150, 150, 132, "0E7A3AF2", radius: 18, rimHex: "FFFFFFAA", shadow: true, gradient: .12f);
                rouletteFlash.gameObject.name = "RuletSonucu";
                rouletteFlash.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                rouletteFlashFill = rouletteFlash.GetComponent<Image>();
                rouletteFlashNumber = Label(rouletteFlash, "", 0, 14, 72, 150, "FFFFFF", 90, FontStyle.Bold);
                rouletteFlashInfo = Label(rouletteFlash, "", 0, -44, 15, 146, "FFFFFFE6", 24, FontStyle.Bold);
            }
            rouletteFlashFill.color = ColorOf(n == 0 ? "0E8A3EF2" : Roulette.IsRed(n) ? "B3161BF2" : "151515F2");
            rouletteFlashNumber.text = n.ToString();
            rouletteFlashInfo.text = n == 0 ? "Sıfır" : $"{Roulette.ColorName(n)} · {(n % 2 == 0 ? "Çift" : "Tek")} · {(n <= 18 ? "1-18" : "19-36")}";
            rouletteFlash.SetAsLastSibling();
            rouletteFlashUntil = Time.unscaledTime + RouletteFlashSeconds;
        }

        // ---------- Yirmibir: krupiyenin ve senin elinin üstünde puan ----------

        void BlackjackBadges(Snapshot v)
        {
            var c = v.casino;
            var table = app.board?.Casino;
            if (table == null || c.stage == (int)BjStage.Betting || c.dealer == null || c.dealer.Length == 0) return;
            bool hidden = c.dealer.Any(id => id < 0);
            string dealer = hidden ? $"{VisibleTotal(c.dealer)} + ?" : c.dealerTotal.ToString();
            ShowBadge("krupiye", table.BjDealerWorld, dealer, !hidden && c.dealerTotal > 21 ? "7A1E1EE8" : "101512D8", "F3EEE2", 18, 56);
            var mine = (c.hands ?? new CasinoHandInfo[0]).Where(h => h.seat == v.me && h.cards != null && h.cards.Length > 0).ToList();
            for (int i = 0; i < mine.Count; i++)
            {
                var hand = mine[i];
                bool settled = hand.done || hand.outcome != 0;
                string total = hand.soft && hand.total <= 21 && !settled ? $"{hand.total - 10}/{hand.total}" : hand.total.ToString();
                var o = (BjOutcome)hand.outcome;
                string bg = o == BjOutcome.Blackjack ? "B8861BEE" : hand.total > 21 || o is BjOutcome.Lose or BjOutcome.Bust ? "7A1E1EE8"
                    : o is BjOutcome.Win ? "1F6B3AEE" : "101512D8";
                string word = OutcomeText(o);
                ShowBadge("el" + i, table.BjHandWorld(v.me, i, mine.Count, hand.cards.Length), word == null ? total : total + "  ·  " + word, bg, "F3EEE2", 18, 70);
            }
        }

        // Poker, Blöf Okuma yeteneği: yüzü okunan rakibin adının üstünde ne sezildiği.
        void TellBadges(Snapshot v)
        {
            var c = v.casino;
            var table = app.board?.Casino;
            if (table == null || c.tells == null || c.stage >= (int)PokerStage.HandOver) return;
            for (int s = 0; s < c.tells.Length && s < v.chairs.Length; s++)
            {
                if (c.tells[s] == 0 || s == v.me || c.Has(s, CasinoInfo.Folded) || !c.Has(s, CasinoInfo.InHand)) continue;
                bool calm = c.tells[s] > 0;
                ShowBadge("yuz" + s, table.NameWorld(s), calm ? "rahat görünüyor" : "eli titriyor", calm ? "1F6B3AE6" : "8A3A1EE6", "F8F0DC", 16, 42);
            }
        }

        static int VisibleTotal(int[] cards)
        {
            int total = 0, aces = 0;
            foreach (int id in cards)
            {
                if (id < 0) continue;
                int r = id % 13 + 1;
                if (r == 1) { aces++; total += 11; }
                else total += Mathf.Min(10, r);
            }
            while (total > 21 && aces-- > 0) total -= 10;
            return total;
        }

        static string OutcomeText(BjOutcome o) => o switch
        {
            BjOutcome.Win => "Kazandın", BjOutcome.Blackjack => "Blackjack!", BjOutcome.Push => "Berabere",
            BjOutcome.Lose => "Kaybettin", BjOutcome.Bust => "Battın", _ => null
        };
    }
}
