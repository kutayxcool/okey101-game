using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kumar masası göstergeleri: altta fiş seçimi ve hamle düğmeleri, üstte masa özeti.
    // Düğmeler kuş bakışında (Space) ya da sol Alt basılıyken fareyle; ayrıca 1-5 tuşlarıyla.
    public sealed partial class Interface
    {
        RectTransform casinoBar;
        Text casinoInfo;
        string casinoKey;
        int raiseTo;
        readonly List<(Button b, int chip)> chipButtons = new();
        Text raiseLabel;

        internal bool OverCasinoBar(Vector2 cursor) => casinoBar && casinoBar.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(casinoBar, cursor);

        static string M(long v) => CasinoHost.Money(v);

        static string GameTitle(int game) => game switch
        {
            RoomRules.Blackjack => "♣ Yirmibir", RoomRules.Poker => "♠ Poker", RoomRules.Roulette => "◉ Rulet", _ => ""
        };

        internal void CasinoCue(int seat, int code, string message)
        {
            if (code == CasinoHost.CueTournamentOver && app.View != null && seat == app.View.me) Toast("Turnuva bitti: " + message);
        }

        void CasinoHud(Snapshot v)
        {
            var c = v.casino;
            int me = v.me;
            var chair = v.chairs[me];
            string turnName = c.turnSeat < 0 ? "—" : c.turnSeat == me ? "Sende" : v.chairs[c.turnSeat].name;
            string limit = v.game == RoomRules.Poker
                ? $"Körler {M(c.smallBlind)} / {M(c.bigBlind)}" + (c.tournament ? $"  •  Seviye {c.level + 1}" : "")
                : $"Limit {M(c.limit)}";
            top.text = $"{GameTitle(v.game)}   •   {limit}   •   Sıra: {turnName}\n" +
                $"Cüzdan: {M(chair.wallet)}" + (v.game == RoomRules.Poker ? $"   •   Masada: {M(c.bank[me])}" : "");
            if (handScoreLabel) handScoreLabel.text = MyStatus(v);
            if (helpers) helpers.gameObject.SetActive(false);
            if (pauseModeLabel) pauseModeLabel.text = $"{GameTitle(v.game)}  •  {limit}";
            if (pauseControls && !pauseControls.text.StartsWith("Kumar"))
                pauseControls.text = "Kumar masası  ·  Space: kuş bakışı (fareyle tıkla)  ·  Sol Alt basılı: fare serbest\n" +
                    (v.game == RoomRules.Blackjack ? "1 Kart  ·  2 Dur  ·  3 İkiye katla  ·  4 Böl  ·  5 Dağıt\nBahis halkasına sol tık: fiş koy  ·  sağ tık: bahsi geri al\n"
                    : v.game == RoomRules.Poker ? "1 Pas  ·  2 Kontrol / Gör  ·  3 Artır  ·  4 Hepsi  ·  ←/→ artırma miktarı\n"
                    : $"Halıya sol tık: seçili fişi koy (kenara yakın: ikili, köşe, sıra) · senin fişin {CasinoTable.SeatColorName(v.me)}\n5 Hazır  ·  sağ tık: bahisleri temizle\n") +
                    "E  ·  Sehpa & Radyo   |   B  ·  Çay / Sigara   |   T  ·  Sözler   |   Tab  ·  Masa tablosu";
            UpdateHint(v);
            scoreboard.text = CasinoBoard(v);
            next.gameObject.SetActive(false);

            string key = CasinoBarKey(v);
            if (key != casinoKey) { casinoKey = key; BuildCasinoBar(v); }
            if (casinoInfo) casinoInfo.text = CasinoContext(v);
            foreach (var (b, chip) in chipButtons)
                if (b) b.GetComponentInChildren<Text>().text = (app.casinoChip == chip ? "● " : "") + ShortMoney(chip);
            if (raiseLabel) raiseLabel.text = "Artır: " + M(raiseTo);
        }

        static string ShortMoney(int v) => v >= 1000 ? (v / 1000) + "B" : v.ToString();

        string MyStatus(Snapshot v)
        {
            var c = v.casino;
            int me = v.me;
            switch (v.game)
            {
                case RoomRules.Blackjack:
                {
                    var mine = c.hands?.Where(h => h.seat == me).ToList();
                    if (mine == null || mine.Count == 0) return c.pending[me] > 0 ? $"Bahsin: {M(c.pending[me])}" : "Bahis koymadın";
                    return string.Join("    •    ", mine.Select((h, i) =>
                        $"{(mine.Count > 1 ? (i + 1) + ". el " : "")}{h.total}{(h.soft && h.total < 21 ? " (yumuşak)" : "")}  ·  {M(h.bet)}" +
                        (h.outcome != 0 ? "  ·  " + Blackjack.OutcomeText((BjOutcome)h.outcome) : "")));
                }
                case RoomRules.Poker:
                {
                    if (!c.Has(me, CasinoInfo.Seated)) return "İzliyorsun";
                    int a = c.hole[me * 2], b = c.hole[me * 2 + 1];
                    string hand = a >= 0 && b >= 0 ? Cards.Text(a) + " " + Cards.Text(b) : "";
                    if (a >= 0 && b >= 0 && c.board != null && c.board.Length >= 3)
                        hand += "  ·  " + PokerHand.Name(PokerHand.Best(c.board.Concat(new[] { a, b }).ToList()));
                    return $"Fişin: {M(c.bank[me])}" + (hand.Length > 0 ? "    •    " + hand : "") + (c.pot > 0 ? $"    •    Pot: {M(c.pot)}" : "");
                }
                default:
                    return $"Bahsin: {M(c.pending[me])}" + (c.lastWin != null && c.lastWin[me] > 0 && c.stage == (int)RouletteStage.Result ? $"    •    Kazanç: {M(c.lastWin[me])}" : "")
                        + (c.history != null && c.history.Length > 0 ? "    •    Son: " + string.Join(" ", c.history.Take(6)) : "");
            }
        }

        string CasinoBoard(Snapshot v)
        {
            var c = v.casino;
            var lines = new List<string> { $"{GameTitle(v.game).ToUpperInvariant()}  •  MASA", "" };
            for (int s = 0; s < v.chairs.Length; s++)
            {
                var ch = v.chairs[s];
                if (ch.name == null) continue;
                string extra = v.game == RoomRules.Poker && c.tournament && c.places[s] > 0 ? $"   {c.places[s]}. oldu" : "";
                string net = c.net != null && c.net[s] != 0 && v.game != RoomRules.Poker ? $"   son el {(c.net[s] > 0 ? "+" : "−")}{M(System.Math.Abs(c.net[s]))}" : "";
                lines.Add($"{(s == v.me ? "▶ " : "")}{ch.name}     Fiş {M(c.bank[s])}{net}{extra}");
            }
            if (v.game == RoomRules.Poker && c.tournament && c.winner >= 0)
                lines.AddRange(new[] { "", $"Turnuvayı kazanan: {v.chairs[c.winner].name}" });
            lines.Add("");
            lines.Add("Tab'ı bırakınca masaya dönersin");
            return string.Join("\n", lines);
        }

        string CasinoContext(Snapshot v)
        {
            var c = v.casino;
            int me = v.me;
            string time = c.timeLeft >= 0 ? $"   ·   {Mathf.CeilToInt(c.timeLeft)} sn" : "";
            switch (v.game)
            {
                case RoomRules.Blackjack:
                    switch ((BjStage)c.stage)
                    {
                        case BjStage.Betting: return (c.ready[me] ? "Hazırsın, diğerleri bekleniyor" : "Bahsini koy ve Dağıt'a bas") + time;
                        case BjStage.Insurance: return (c.insureDecided[me] ? "Sigorta kararları bekleniyor" : "Krupiyede As var: sigorta ister misin?") + time;
                        case BjStage.Playing: return (c.turnSeat == me ? "Sıra sende: Kart mı, Dur mu?" : $"{v.chairs[c.turnSeat].name} oynuyor") + time;
                        default: return c.net[me] > 0 ? $"Kazandın: +{M(c.net[me])}" : c.net[me] < 0 ? $"Kaybettin: −{M(-c.net[me])}" : "El bitti";
                    }
                case RoomRules.Roulette:
                    switch ((RouletteStage)c.stage)
                    {
                        case RouletteStage.Betting: return (c.ready[me] ? "Hazırsın" : $"Fiş: {M(app.casinoChip)} ({CasinoTable.SeatColorName(me)})  ·  Halıya tıklayarak bahis koy") + time;
                        case RouletteStage.Spinning: return "Bahisler kapandı, top dönüyor…";
                        default: return c.result >= 0 ? $"{c.result} {Roulette.ColorName(c.result)}" + (c.lastWin[me] > 0 ? $"  ·  Kazancın {M(c.lastWin[me])}" : "") : "";
                    }
                default:
                    if (c.stage == (int)PokerStage.Finished) return c.winner >= 0 ? $"Turnuva bitti · Kazanan: {v.chairs[c.winner].name}" : "Turnuva bitti";
                    if (!c.Has(me, CasinoInfo.Seated)) return c.tournament ? "Bu turnuvayı izliyorsun" : "Oturmak için Fiş Al";
                    if (c.stage is (int)PokerStage.HandOver or (int)PokerStage.Waiting) return "Yeni el birazdan";
                    if (c.turnSeat == me)
                        return (c.toCall > 0 ? $"Görmek için {M(c.toCall)}" : "Kontrol edebilirsin") + time;
                    return c.turnSeat >= 0 ? $"{v.chairs[c.turnSeat].name} düşünüyor" + time : "";
            }
        }

        string CasinoBarKey(Snapshot v)
        {
            var c = v.casino;
            int me = v.me;
            bool myTurn = c.turnSeat == me;
            return v.game switch
            {
                RoomRules.Blackjack => $"bj{c.stage}/{myTurn}/{c.canDouble}/{c.canSplit}/{c.insureDecided?[me]}",
                RoomRules.Roulette => $"r{c.stage}",
                _ => $"p{c.stage}/{myTurn}/{c.toCall > 0}/{c.Has(me, CasinoInfo.Seated)}/{c.maxRaiseTo > c.currentBet}/{app.Host}"
            };
        }

        void BuildCasinoBar(Snapshot v)
        {
            if (casinoBar) Object.Destroy(casinoBar.gameObject);
            chipButtons.Clear();
            raiseLabel = null;
            casinoBar = Surface(page, 0, 0, 920, 128, HudGlassSoft, radius: 14, rimHex: HudRim, gradient: .04f);
            casinoBar.anchorMin = casinoBar.anchorMax = casinoBar.pivot = new Vector2(.5f, 0);
            casinoBar.anchoredPosition = new Vector2(0, 14);
            casinoInfo = Label(casinoBar, "", 0, 44, 15, 880, HudAccent, 28, FontStyle.Bold);
            var c = v.casino;
            int me = v.me;
            var net = app.link;
            if (net == null) return;
            const string Bg = "1B221FF0", Go = "175C36F0", Warn = "6E2A20F0";

            void ChipRow(float y, float x0)
            {
                int i = 0;
                foreach (int chip in Roulette.Chips.Where(ch => ch >= c.limit).Take(5))
                {
                    int value = chip;
                    var b = Action(casinoBar, ShortMoney(chip), y, () => { app.casinoChip = value; casinoKey = null; Hud(app.View); },
                        x0 + i * 74, 68, Bg, 34, null, 14);
                    chipButtons.Add((b, chip));
                    i++;
                }
            }

            switch (v.game)
            {
                case RoomRules.Blackjack:
                    switch ((BjStage)c.stage)
                    {
                        case BjStage.Betting:
                            ChipRow(4, -380);
                            Action(casinoBar, "Bahis +", -36, () => net.Send(Intent.CasinoBet, c.pending[me] + app.casinoChip), -230, 130, Bg, 38, null, 15);
                            Action(casinoBar, "Bahsi Sil", -36, () => net.Send(Intent.CasinoBet, 0), -90, 130, Warn, 38, null, 15);
                            Action(casinoBar, "5 · Dağıt", -36, () => net.Send(Intent.CasinoReady), 80, 170, Go, 38, null, 16);
                            break;
                        case BjStage.Insurance:
                            if (!c.insureDecided[me])
                            {
                                Action(casinoBar, "Sigorta Al", -20, () => net.Send(Intent.CasinoInsure, 1), -100, 170, Go, 40, null, 16);
                                Action(casinoBar, "Hayır", -20, () => net.Send(Intent.CasinoInsure, 0), 100, 170, Warn, 40, null, 16);
                            }
                            break;
                        case BjStage.Playing:
                            if (c.turnSeat == me)
                            {
                                Action(casinoBar, "1 · Kart", -20, () => net.Send(Intent.CasinoMove, (int)BlackjackBot.Move.Hit), -300, 170, Go, 42, null, 17);
                                Action(casinoBar, "2 · Dur", -20, () => net.Send(Intent.CasinoMove, (int)BlackjackBot.Move.Stand), -110, 170, Warn, 42, null, 17);
                                if (c.canDouble) Action(casinoBar, "3 · İkiye Katla", -20, () => net.Send(Intent.CasinoMove, (int)BlackjackBot.Move.Double), 90, 190, Bg, 42, null, 16);
                                if (c.canSplit) Action(casinoBar, "4 · Böl", -20, () => net.Send(Intent.CasinoMove, (int)BlackjackBot.Move.Split), 290, 170, Bg, 42, null, 16);
                            }
                            break;
                    }
                    break;
                case RoomRules.Roulette:
                    if (c.stage == (int)RouletteStage.Betting)
                    {
                        ChipRow(4, -400);
                        var quick = new (string t, RouletteBetKind k)[]
                        {
                            ("Kırmızı", RouletteBetKind.Red), ("Siyah", RouletteBetKind.Black), ("Tek", RouletteBetKind.Odd),
                            ("Çift", RouletteBetKind.Even), ("1-18", RouletteBetKind.Low), ("19-36", RouletteBetKind.High)
                        };
                        for (int i = 0; i < quick.Length; i++)
                        {
                            var k = quick[i].k;
                            Action(casinoBar, quick[i].t, 4, () => net.Send(Intent.RouletteBet, ids: new[] { (int)k, 0, app.casinoChip }),
                                -10 + i * 74, 70, k == RouletteBetKind.Red ? "6E1B1BF0" : k == RouletteBetKind.Black ? "111111F0" : Bg, 34, null, 13);
                        }
                        Action(casinoBar, "Temizle", -38, () => net.Send(Intent.RouletteClear), -250, 140, Warn, 36, null, 15);
                        Action(casinoBar, "Tekrarla", -38, () => net.Send(Intent.RouletteRepeat), -90, 140, Bg, 36, null, 15);
                        Action(casinoBar, "5 · Hazır", -38, () => net.Send(Intent.CasinoReady), 90, 160, Go, 36, null, 16);
                    }
                    break;
                default:
                    if (c.stage == (int)PokerStage.Finished)
                    {
                        if (app.Host) Action(casinoBar, "Yeni Turnuva", -20, () => net.Send(Intent.NewMatch), 0, 220, Go, 42, null, 17);
                        break;
                    }
                    if (!c.tournament && c.stage != (int)PokerStage.PreFlop && c.stage != (int)PokerStage.Flop &&
                        c.stage != (int)PokerStage.Turn && c.stage != (int)PokerStage.River && c.bank[me] < c.buyIn)
                        Action(casinoBar, "Fiş Al (masaya)", -20, () => net.Send(Intent.CasinoRebuy), 330, 200, Bg, 40, null, 15);
                    if (c.turnSeat == me)
                    {
                        raiseTo = Mathf.Clamp(raiseTo, c.minRaiseTo, c.maxRaiseTo);
                        if (raiseTo < c.minRaiseTo || raiseTo == 0) raiseTo = c.minRaiseTo;
                        Action(casinoBar, "1 · Pas", -36, () => net.Send(Intent.CasinoMove, (int)PokerMove.Fold), -350, 130, Warn, 40, null, 16);
                        Action(casinoBar, c.toCall > 0 ? $"2 · Gör {M(c.toCall)}" : "2 · Kontrol", -36,
                            () => net.Send(Intent.CasinoMove, (int)(c.toCall > 0 ? PokerMove.Call : PokerMove.Check)), -195, 170, Go, 40, null, 15);
                        if (c.maxRaiseTo > c.currentBet)
                        {
                            Action(casinoBar, "−", 4, () => { raiseTo = Mathf.Max(c.minRaiseTo, raiseTo - Mathf.Max(c.bigBlind, 1)); Hud(app.View); }, -120, 40, Bg, 32, null, 18);
                            raiseLabel = Label(casinoBar, "", 0, 4, 15, 160, HudText, 30, FontStyle.Bold);
                            Action(casinoBar, "+", 4, () => { raiseTo = Mathf.Min(c.maxRaiseTo, raiseTo + Mathf.Max(c.bigBlind, 1)); Hud(app.View); }, 120, 40, Bg, 32, null, 18);
                            Action(casinoBar, "½ Pot", 4, () => { raiseTo = Mathf.Clamp(c.currentBet + c.pot / 2, c.minRaiseTo, c.maxRaiseTo); Hud(app.View); }, 200, 80, Bg, 32, null, 13);
                            Action(casinoBar, "Pot", 4, () => { raiseTo = Mathf.Clamp(c.currentBet + c.pot, c.minRaiseTo, c.maxRaiseTo); Hud(app.View); }, 290, 70, Bg, 32, null, 13);
                            Action(casinoBar, "3 · Artır", -36, () => net.Send(Intent.CasinoMove, (int)PokerMove.Raise, sub: raiseTo), 0, 150, Bg, 40, null, 16);
                            Action(casinoBar, "4 · Hepsi", -36, () => net.Send(Intent.CasinoMove, (int)PokerMove.AllIn), 170, 150, "7A5A12F0", 40, null, 16);
                        }
                    }
                    break;
            }
        }

        // Kısayollar (her karede).
        void CasinoKeys(Snapshot v)
        {
            if (v?.casino == null || app.link == null || app.ChatOpen || app.EmoteOpen) return;
            if (cemalReplies && cemalReplies.gameObject.activeSelf) return;
            var k = Keyboard.current;
            if (k == null) return;
            var c = v.casino;
            int me = v.me;
            var net = app.link;
            int pressed = k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3
                : k.digit4Key.wasPressedThisFrame ? 4 : k.digit5Key.wasPressedThisFrame ? 5 : 0;
            if (v.game == RoomRules.Poker && c.turnSeat == me)
            {
                if (k.rightArrowKey.wasPressedThisFrame) { raiseTo = Mathf.Min(c.maxRaiseTo, raiseTo + c.bigBlind); Hud(v); }
                if (k.leftArrowKey.wasPressedThisFrame) { raiseTo = Mathf.Max(c.minRaiseTo, raiseTo - c.bigBlind); Hud(v); }
            }
            if (pressed == 0) return;
            switch (v.game)
            {
                case RoomRules.Blackjack:
                    if (c.stage == (int)BjStage.Playing && c.turnSeat == me && pressed <= 4)
                        net.Send(Intent.CasinoMove, (int)(pressed switch
                        {
                            1 => BlackjackBot.Move.Hit, 2 => BlackjackBot.Move.Stand, 3 => BlackjackBot.Move.Double, _ => BlackjackBot.Move.Split
                        }));
                    else if (c.stage == (int)BjStage.Betting && pressed == 5) net.Send(Intent.CasinoReady);
                    break;
                case RoomRules.Roulette:
                    if (c.stage == (int)RouletteStage.Betting && pressed == 5) net.Send(Intent.CasinoReady);
                    break;
                default:
                    if (c.turnSeat != me) break;
                    if (pressed == 1) net.Send(Intent.CasinoMove, (int)PokerMove.Fold);
                    else if (pressed == 2) net.Send(Intent.CasinoMove, (int)(c.toCall > 0 ? PokerMove.Call : PokerMove.Check));
                    else if (pressed == 3) net.Send(Intent.CasinoMove, (int)PokerMove.Raise, sub: Mathf.Clamp(raiseTo, c.minRaiseTo, c.maxRaiseTo));
                    else if (pressed == 4) net.Send(Intent.CasinoMove, (int)PokerMove.AllIn);
                    break;
            }
        }
    }
}
