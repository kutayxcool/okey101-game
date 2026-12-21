using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Masa göstergeleri (Ayarlar > Masa Göstergeleri): rulette gelen sayı çarkın üstünde 3 saniye yanar,
    // yirmibirde krupiyenin ve senin elin sade bir panelde yazar.
    public sealed partial class Interface
    {
        const float RouletteFlashSeconds = 3f;
        RectTransform rouletteFlash, bjPanel;
        Image rouletteFlashFill;
        Text rouletteFlashNumber, rouletteFlashInfo;
        float rouletteFlashUntil;
        int lastRouletteStage = -1, lastRouletteRound = -1;
        string bjKey;

        void TableOverlays(Snapshot v)
        {
            bool on = prefs.tableOverlays && v.IsCasino && v.casino != null;
            RouletteFlash(v, on && v.game == RoomRules.Roulette);
            BlackjackPanel(v, on && v.game == RoomRules.Blackjack);
            DiceFlash(v, prefs.tableOverlays && v.IsParlor && v.parlor != null && RoomRules.IsDiceGame(v.game));
        }

        // ---------- Zar ----------

        RectTransform diceFlash;
        Text diceFlashNumber, diceFlashInfo;
        float diceFlashUntil;
        int diceSeenSeq = -1, dicePendingSeq = -1, diceFlashRoller = -1;

        void DiceFlash(Snapshot v, bool on)
        {
            if (!on)
            {
                if (diceFlash) diceFlash.gameObject.SetActive(false);
                diceSeenSeq = dicePendingSeq = -1;
                return;
            }
            var p = v.parlor;
            if (diceSeenSeq < 0) diceSeenSeq = p.rollSeq;          // masaya ilk girişte eski atışı gösterme
            else if (p.rollSeq != diceSeenSeq) { diceSeenSeq = p.rollSeq; dicePendingSeq = p.rollSeq; }
            bool rolling = app.board?.Parlor?.DiceRolling == true;
            // Zarlar durunca 3 saniye gelen sayıyı göster.
            if (dicePendingSeq >= 0 && !rolling && p.dice != null && p.dice.Length > 0)
            {
                dicePendingSeq = -1;
                ShowDice(v, p.dice, p.roller);
            }
            if (!diceFlash) return;
            bool visible = Time.unscaledTime < diceFlashUntil && !rolling;
            diceFlash.gameObject.SetActive(visible);
            if (!visible) return;
            var world = app.board?.Parlor?.DiceWorld(diceFlashRoller);
            var screen = world.HasValue ? app.board.WorldToScreen(world.Value + Vector3.up * .12f) : null;
            var canvas = diceFlash.parent as RectTransform;
            Vector2 pos = new Vector2(0, 120);
            if (screen.HasValue && canvas)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen.Value, null, out var local);
                var half = canvas.rect.size * .5f - new Vector2(110, 70);
                pos = new Vector2(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y + 50, -half.y, half.y));
            }
            diceFlash.anchoredPosition = pos;
            float age = RouletteFlashSeconds - (diceFlashUntil - Time.unscaledTime);
            diceFlash.localScale = Vector3.one * (1f + .2f * Mathf.Exp(-age * 9f));
            diceFlash.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((diceFlashUntil - Time.unscaledTime) / .35f);
        }

        void ShowDice(Snapshot v, int[] dice, int roller)
        {
            if (!diceFlash)
            {
                diceFlash = Surface(page, 0, 120, 200, 104, "F4EEDCF2", radius: 16, rimHex: "3A2A18AA", shadow: true, gradient: .1f);
                diceFlash.gameObject.name = "ZarSonucu";
                diceFlash.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                diceFlashNumber = Label(diceFlash, "", 0, 12, 46, 196, "1E1712", 60, FontStyle.Bold);
                diceFlashInfo = Label(diceFlash, "", 0, -34, 14, 196, "5A4632", 22, FontStyle.Bold);
            }
            diceFlashRoller = roller;
            diceFlashNumber.text = string.Join("  ·  ", dice);
            string who = (uint)roller < v.chairs.Length && v.chairs[roller].name != null ? (roller == v.me ? "Sen" : v.chairs[roller].name) : "";
            string extra = dice.Length == 2 && dice[0] == dice[1] ? "Çift!" : dice.Length == 2 ? "Toplam " + (dice[0] + dice[1]) : "";
            diceFlashInfo.text = string.IsNullOrEmpty(who) ? extra : who + "  ·  " + extra;
            diceFlash.SetAsLastSibling();
            diceFlashUntil = Time.unscaledTime + RouletteFlashSeconds;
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

        // ---------- Yirmibir ----------

        void BlackjackPanel(Snapshot v, bool on)
        {
            var c = v.casino;
            bool show = on && c.stage != (int)BjStage.Betting && c.dealer != null && c.dealer.Length > 0;
            if (!show)
            {
                if (bjPanel) bjPanel.gameObject.SetActive(false);
                bjKey = null;
                return;
            }
            var mine = (c.hands ?? new CasinoHandInfo[0]).Where(h => h.seat == v.me && h.cards != null && h.cards.Length > 0).ToList();
            string key = string.Join(",", c.dealer) + "|" + c.dealerTotal + "|" + c.stage + "|" + c.turnHand + "|" +
                string.Join(";", mine.Select(h => string.Join(",", h.cards) + ":" + h.total + ":" + h.outcome + ":" + h.soft + ":" + h.doubled));
            if (bjPanel) bjPanel.gameObject.SetActive(true);
            if (key == bjKey) return;
            bjKey = key;
            if (bjPanel) Object.Destroy(bjPanel.gameObject);

            int rows = 1 + Mathf.Max(1, mine.Count);
            float h = 26 + rows * 64;
            bjPanel = Surface(page, 0, 0, 340, h, "0A0E0CD8", radius: 14, rimHex: HudRim, gradient: .04f);
            bjPanel.gameObject.name = "YirmibirEli";
            bjPanel.anchorMin = bjPanel.anchorMax = bjPanel.pivot = new Vector2(1f, 1f);
            bjPanel.anchoredPosition = new Vector2(-14, -96);
            float y = h * .5f - 46;
            bool hidden = c.dealer.Any(id => id < 0);
            string dealerTotal = hidden ? $"{VisibleTotal(c.dealer)} + ?" : c.dealerTotal.ToString();
            HandRow(bjPanel, "KRUPİYE", c.dealer, dealerTotal, y, null);
            y -= 64;
            if (mine.Count == 0) Label(bjPanel, "Bu el oynamıyorsun", 0, y, 14, 300, HudMuted, 30, FontStyle.Bold);
            for (int i = 0; i < mine.Count; i++, y -= 64)
            {
                var hand = mine[i];
                string title = mine.Count > 1 ? $"SEN · {i + 1}. EL" : "SEN";
                string total = (hand.soft && hand.total <= 21 && !hand.done && hand.outcome == 0 ? $"{hand.total - 10}/{hand.total}" : hand.total.ToString()) + (hand.doubled ? " ×2" : "");
                HandRow(bjPanel, title, hand.cards, total, y, OutcomeText((BjOutcome)hand.outcome));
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

        void HandRow(Transform panel, string title, int[] cards, string total, float y, string outcome)
        {
            Label(panel, title, -100, y + 18, 12, 120, HudMuted, 20, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
            float x = -154 + 18;
            foreach (int id in cards.Take(8))
            {
                var chip = Surface(panel, x, y - 6, 30, 40, id < 0 ? "2C4A7AFF" : "F6F2E8FF", radius: 5, rimHex: "00000040", gradient: .05f);
                bool red = id >= 0 && (Cards.Suit(id) == 1 || Cards.Suit(id) == 2);
                Label(chip, id < 0 ? "?" : Cards.RankText(id), 0, 7, 15, 30, id < 0 ? "FFFFFF" : red ? "B3161B" : "151515", 20, FontStyle.Bold);
                if (id >= 0) Label(chip, Cards.SuitSymbols[Cards.Suit(id)], 0, -9, 14, 30, red ? "B3161B" : "151515", 18, FontStyle.Bold);
                x += 34;
            }
            bool bust = int.TryParse(total, out int t) && t > 21;
            var totalBox = Surface(panel, 128, y - 6, 62, 40, bust ? "6E1B1BF0" : "175C36F0", radius: 8, rimHex: "FFFFFF30", gradient: .08f);
            Label(totalBox, total, 0, 0, total.Length > 4 ? 13 : 18, 60, "FFFFFF", 36, FontStyle.Bold);
            if (outcome != null) Label(panel, outcome, 70, y + 18, 13, 170, outcome is "Kaybettin" or "Battın" ? "FF8A80" : "8CE6A8", 20, FontStyle.Bold).alignment = TextAnchor.MiddleRight;
        }
    }
}
