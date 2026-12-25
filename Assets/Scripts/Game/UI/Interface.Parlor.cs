using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Cards;
using Okey.Core.Casino;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kart ve zar masalarının göstergeleri ve düğmeleri.
    public sealed partial class Interface
    {
        RectTransform parlorBar;
        Text parlorInfo;
        string parlorKey;
        int pendingJack = -1;          // Pis Yedili: rengi seçilecek Vale
        bool kingKozPick;               // King: koz rengi seçiliyor
        readonly List<int[]> konkenGroups = new();   // Konken: açmak için ayrılan perler

        internal bool OverParlorBar(Vector2 cursor) => parlorBar && parlorBar.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(parlorBar, cursor);

        static readonly string[] SuitWords = { "Maça", "Kupa", "Karo", "Sinek" };

        static string ParlorTitle(int game) => game switch
        {
            RoomRules.Batak => "♥ Batak", RoomRules.King => "♛ King", RoomRules.PisYedili => "7 Pis Yedili", RoomRules.Konken => "♦ Konken",
            RoomRules.BuyukZar => "⚀ Büyük Zar", RoomRules.Barbut => "⚅ Barbut", RoomRules.Tavla => "◐ Tavla",
            RoomRules.Satranc => "♚ Satranç", RoomRules.Dart => "◎ Dart", RoomRules.Bilardo => "⑧ Bilardo",
            RoomRules.Tombala => "⑨ Tombala", RoomRules.KizmaBirader => "♟ Kızma Birader", RoomRules.Blof => "♠ Blöf", RoomRules.BilekGuresi => "✊ Bilek Güreşi",
            RoomRules.AmiralBatti => "⚓ Amiral Battı", _ => ""
        };

        // Masa kurulumu: oyuna özel seçenekler (Connection içinden).
        void ParlorOptions(RoomRules rules, bool online)
        {
            Button botBtn = null;
            string BotTxt() => "Botlar: " + (prefs.difficulty == Difficulty.Easy ? "Kolay" : prefs.difficulty == Difficulty.Hard ? "Zor" : "Orta");
            bool sport = RoomRules.IsSportGame(rules.Game), half = rules.Game == RoomRules.Batak || sport;
            bool party = RoomRules.IsPartyGame(rules.Game);
            float botX = half ? 140 : 0, botY = half ? 150 : 206;
            botBtn = NoteButton(card, BotTxt(), botY, () =>
            {
                prefs.difficulty = prefs.difficulty == Difficulty.Easy ? Difficulty.Normal : prefs.difficulty == Difficulty.Normal ? Difficulty.Hard : Difficulty.Easy;
                botBtn.GetComponentInChildren<Text>().text = BotTxt();
            }, x: botX, w: half ? 268 : 548, h: 46, inkHex: NotebookDeep, fontSize: 19);
            string about;
            switch (rules.Game)
            {
                case RoomRules.Batak:
                    Button varBtn = null, handsBtn = null;
                    varBtn = NoteButton(card, "Çeşit: " + RoomRules.BatakVariantNames[rules.BatakVariant], 206, () =>
                    {
                        rules.BatakVariant = (rules.BatakVariant + 1) % RoomRules.BatakVariantNames.Length;
                        varBtn.GetComponentInChildren<Text>().text = "Çeşit: " + RoomRules.BatakVariantNames[rules.BatakVariant];
                    }, x: -140, w: 268, h: 46, inkHex: NotebookRed, fontSize: 19);
                    handsBtn = NoteButton(card, $"Maç: {rules.BatakHands} el", 206, () =>
                    {
                        int i = Array.IndexOf(RoomRules.BatakHandOptions, rules.BatakHands);
                        rules.BatakHands = RoomRules.BatakHandOptions[(i + 1) % RoomRules.BatakHandOptions.Length];
                        handsBtn.GetComponentInChildren<Text>().text = $"Maç: {rules.BatakHands} el";
                    }, x: 140, w: 268, h: 46, inkHex: NotebookInk, fontSize: 19);
                    about = "Tekli en az 5, eşli en az 7 ihale · tutamayan ihale kadar eksi\nİlk el koz çıkılmaz · koz kırılmadan koz açılmaz";
                    break;
                case RoomRules.King:
                    about = "20 el · herkes 3 ceza ve 2 koz seçer · her ceza en çok 2 kez\nEl −50 · Kupa −30 · Erkek −60 · Kız −100 · Rıfkı −320 · Son iki −180 · Koz +50";
                    break;
                case RoomRules.PisYedili:
                    about = "7 üç kart çektirir (birikir) · 8 (yaygın kuralda As da) atlatır · 10 yön değiştirir\nVale her renge, rengi o seçer · 101 cezayı geçen elenir";
                    break;
                case RoomRules.Konken:
                    about = "İki deste ve 4 joker · 51 ile açılır · deste bitince yerdekiler karılır\nElde kalan ceza yazılır · 101'i geçen elenir";
                    break;
                case RoomRules.BuyukZar:
                    about = "Herkes iki zar atar · en büyük toplam potu alır\nBeraberlikte berabere kalanlar yeniden atar";
                    break;
                case RoomRules.Barbut:
                    about = "6-6, 5-5, 3-3 ve 6-5 kazandırır · 1-1, 2-2 ve 1-2 yakar\nKimse kazanamazsa sıra döner, son kalan potu alır";
                    break;
                case RoomRules.Dart:
                    Button startBtn = null, legBtn = null, headBtn = null;
                    startBtn = NoteButton(card, $"Başlangıç: {rules.DartStart}", 206, () =>
                    {
                        rules.DartStart = rules.DartStart == 501 ? 301 : 501;
                        startBtn.GetComponentInChildren<Text>().text = $"Başlangıç: {rules.DartStart}";
                    }, x: -140, w: 268, h: 46, inkHex: NotebookRed, fontSize: 19);
                    string LegTxt() => rules.DartLegs == 1 ? "Tek leg" : $"{rules.DartLegs} leg alan kazanır";
                    legBtn = NoteButton(card, LegTxt(), 206, () =>
                    {
                        rules.DartLegs = rules.DartLegs % 3 + 1;
                        legBtn.GetComponentInChildren<Text>().text = LegTxt();
                    }, x: 140, w: 268, h: 46, inkHex: NotebookInk, fontSize: 19);
                    headBtn = NoteButton(card, $"Oyuncu: {rules.DartPlayers} kişi", 150, () =>
                    {
                        rules.DartPlayers = rules.DartPlayers % 3 + 2;
                        Connection(true, online);
                    }, x: -140, w: 268, h: 46, inkHex: NotebookInk, fontSize: 19);
                    about = "Üç okta bir sıra geçer · sıfıra tam ve çiftle inilir\nFazla atan patlar, o turun puanı geri döner";
                    break;
                case RoomRules.Bilardo:
                    Button poolBtn = null;
                    poolBtn = NoteButton(card, "Oyun: " + RoomRules.PoolVariantNames[rules.PoolVariant], 150, () =>
                    {
                        rules.PoolVariant = 1 - rules.PoolVariant;
                        Connection(true, online);
                    }, x: -140, w: 268, h: 46, inkHex: NotebookRed, fontSize: 19);
                    about = rules.PoolVariant == 1 ? "Kendi topunla iki topa da değ, ikinciden önce üç banda çarp\n5 sayıyı ilk bulan kazanır"
                        : "İlk giren top takımını belirler · yedisini sok, sonra siyahı\nFaulde beyaz top rakibin eline geçer · siyahı erken sokan kaybeder";
                    break;
                case RoomRules.Tombala:
                    about = "6 kişi · çıkan sayıyı kartında kapat · ilk satır, ikinci satır ve bütün kart kazandırır\nHavuzun %15'i, %25'i ve %60'ı · satırın dolunca bağıran alır";
                    break;
                case RoomRules.KizmaBirader:
                    Button pawnBtn = null;
                    pawnBtn = NoteButton(card, rules.KizmaPawns == 4 ? "Uzun oyun: 4 piyon" : "Kısa oyun: 2 piyon", 150, () =>
                    {
                        rules.KizmaPawns = rules.KizmaPawns == 4 ? 2 : 4;
                        pawnBtn.GetComponentInChildren<Text>().text = rules.KizmaPawns == 4 ? "Uzun oyun: 4 piyon" : "Kısa oyun: 2 piyon";
                    }, w: 548, h: 46, inkHex: NotebookRed, fontSize: 19);
                    about = "6 atan piyon çıkarır ve bir daha atar · üstüne geldiğin piyon başa döner\nPiyonlarını eve ilk sokan kazanır";
                    break;
                case RoomRules.Blof:
                    about = "Kartlarını kapalı at, sayısını söyle · inanmayan “Blöf!” der\nYalansa atan, doğruysa inanmayan yığını alır · eli biten kazanır";
                    break;
                case RoomRules.BilekGuresi:
                    about = "2 kişi, iki raunt alan kazanır · ibre yeşildeyken bas, bileği yatır\nHer isabette dilim daralır · kaçıran gücünden yer";
                    break;
                case RoomRules.AmiralBatti:
                    about = "2 kişi, onar kareye onar kare · gemilerini diz, rakibinkileri bul\nVuran bir daha atar · beş gemiyi batıran kazanır";
                    break;
                case RoomRules.Satranc:
                    about = "2 kişi, kişi başı 10 dakika · süresi biten kaybeder\nBeraberlikte pot paylaşılır · her yeni maçta renkler değişir";
                    break;
                default:
                    about = "Klasik tavla, 2 kişi · her oyun bir maç\nMars iki kat ödenir (bahisliyse)";
                    break;
            }
            NoteLabel(card, about, 0, half || rules.Game == RoomRules.KizmaBirader ? 98 : 140, 16, 556, NotebookMuted, 54, FontStyle.Bold);
            if ((RoomRules.IsDiceGame(rules.Game) || RoomRules.IsBoardGame(rules.Game) || sport || party) && rules.Stake <= 0) rules.Stake = ParlorHost.MinStake;
        }

        internal string ParlorLobbyLine(Snapshot v) => RoomRules.GameNames[v.game] +
            (v.game == RoomRules.Batak ? $" · {RoomRules.BatakVariantNames[Mathf.Clamp(v.batakVariant, 0, 3)]} · {v.batakHands} el" : "") +
            (v.game == RoomRules.PisYedili ? " · " + (v.houseRules ? "Yalnızca 8 atlatır" : "8 ve As atlatır") : "") +
            (v.game == RoomRules.Dart ? $" · {v.dartStart} · {(v.dartLegs == 1 ? "tek leg" : v.dartLegs + " leg")}" : "") +
            (v.game == RoomRules.Bilardo ? " · " + RoomRules.PoolVariantNames[Mathf.Clamp(v.poolVariant, 0, 1)] : "") +
            (v.game == RoomRules.KizmaBirader ? $" · {v.kizmaPawns} piyon" : "") +
            (v.stake > 0 ? $" · Masa bahsi {FormatMoney(v.stake)}" : " · Bahissiz");

        void ParlorHud(Snapshot v)
        {
            var p = v.parlor;
            int me = v.me;
            string turn = p.turnSeat < 0 ? "—" : p.turnSeat == me ? "Sende" : v.chairs[p.turnSeat].name;
            bool sport = RoomRules.IsSportGame(v.game);
            bool party = RoomRules.IsPartyGame(v.game);
            string hands = sport || party ? "" : p.handsTotal > 0 ? $"El {p.handNumber}/{p.handsTotal}" : p.handNumber > 0 ? $"El {p.handNumber}" : "";
            string stake = p.stake > 0 ? $"   •   Pot: {FormatMoney(p.pot)}" : "";
            top.text = $"{ParlorTitle(v.game)}   •   {(hands.Length > 0 ? hands + "   •   " : "")}{(party && p.turnSeat < 0 ? "" : $"Sıra: {turn}")}{(party && p.turnSeat < 0 && stake.Length > 0 ? stake.Substring(7) : stake)}\n" + ParlorSecondLine(v);
            if (handScoreLabel) handScoreLabel.text = ParlorMine(v);
            if (helpers) helpers.gameObject.SetActive(false);
            if (pauseModeLabel) pauseModeLabel.text = ParlorLobbyLine(v);
            if (sport) SportHud(v);
            if (party) PartyHud(v);
            if (pauseControls && !pauseControls.Said().StartsWith("Kart masası") && !pauseControls.Said().StartsWith("Tahta") && !pauseControls.Said().StartsWith("Salon") && !pauseControls.Said().StartsWith("Masa  ·"))
                pauseControls.text = party
                    ? PartyHelp(v.game) + "\nAlt basılı: etrafa bak  ·  Shift: yakınlaş" + (v.game == RoomRules.BilekGuresi ? "" : "  ·  Space: kuş bakışı") + "\n" +
                      "E  ·  Sehpa & Radyo   |   B  ·  Çay / Sigara   |   T  ·  Sözler   |   Tab  ·  Puan tablosu"
                    : v.game == RoomRules.Dart
                    ? "Salon  ·  Çubuk sağa sola kayarken sol tık ya da Space: durdurur\n" +
                      "Sonra yukarı aşağı kayan çubuğu durdur: ok kesiştikleri yere saplanır\n" +
                      "Shift: tahtaya yakınlaş   |   Rakip atarken Alt + fare: etrafa bak   |   T  ·  Sözler   |   Tab  ·  Puan tablosu"
                    : sport
                    ? "Salon  ·  Fare: nişan (Shift: ince)  ·  sol tuşu basılı tutup geri çek, bırakınca vurur  ·  sağ tık: vazgeç\n" +
                      "WASD: falso (C: sıfırla)  ·  Space: yukarıdan bak  ·  F: elindeyse beyaz topu taşı  ·  Alt: imleci aç\n" +
                      "T  ·  Sözler   |   Y  ·  Radyo   |   Tab  ·  Puan tablosu"
                    : RoomRules.IsBoardGame(v.game)
                    ? "Tahta  ·  Önce taşına, sonra yeşil noktalı kareye tıkla  ·  sağ tık: vazgeç\n" +
                      "Alt basılı: etrafa bak  ·  Space: kuş bakışı  ·  Shift: yakınlaş\n" +
                      "E  ·  Sehpa & Radyo   |   B  ·  Çay / Sigara   |   T  ·  Sözler   |   Tab  ·  Puan tablosu"
                    : "Kart masası  ·  Fareyle tıkla (Esc gerekmez)  ·  Alt basılı: etrafa bak  ·  Space: kuş bakışı\n" +
                    "Eldeki karta sol tık: at ya da seç  ·  sağ tık: seçimi bırak  ·  desteye/yere tık: çek ya da al\n" +
                    "E  ·  Sehpa & Radyo   |   B  ·  Çay / Sigara   |   T  ·  Sözler   |   Tab  ·  Puan tablosu";
            UpdateHint(v);
            scoreboard.text = ParlorBoard(v);
            next.gameObject.SetActive(false);
            if (p.winners.Length == 0) pendingJack = -1;
            string key = ParlorBarKey(v);
            // Aynı durumda yeni bir masaya oturulduysa çubuk eski sayfayla birlikte silinmiştir, yeniden kurulur.
            if (key != parlorKey || !parlorBar) { parlorKey = key; BuildParlorBar(v); }
            if (parlorInfo) parlorInfo.text = ParlorContext(v);
        }

        string ParlorSecondLine(Snapshot v)
        {
            var p = v.parlor;
            switch (v.game)
            {
                case RoomRules.Batak:
                    return (p.trump >= 0 ? $"Koz: {Cards.SuitSymbols[p.trump]} {SuitWords[p.trump]}" : "Koz: —") +
                        (p.bidder >= 0 ? $"   •   İhale: {p.highBid} ({v.chairs[p.bidder].name})" : p.highBid > 0 ? $"   •   İhale: {p.highBid}" : "");
                case RoomRules.King:
                    return p.contract >= 0 ? $"Oyun: {ParlorTable.ContractName(p.contract)}" + (p.contract == (int)KingContract.Koz && p.trump >= 0 ? $" {Cards.SuitSymbols[p.trump]}" : "") +
                        $"   •   Seçen: {(p.chooser >= 0 ? v.chairs[p.chooser].name : "—")}" : $"Seçim sırası: {(p.chooser >= 0 ? v.chairs[p.chooser].name : "—")}";
                case RoomRules.PisYedili:
                    return $"Yerde: {(p.top >= 0 ? Cards.Text(p.top) : "—")}" + (p.activeSuit >= 0 && p.top >= 0 && Cards.Suit(p.top) != p.activeSuit ? $" (renk {Cards.SuitSymbols[p.activeSuit]})" : "") +
                        $"   •   Deste: {p.stock}   •   Yön: {(p.direction > 0 ? "↻" : "↺")}" + (p.pendingDraw > 0 ? $"   •   Çekme cezası: {p.pendingDraw}" : "");
                case RoomRules.Konken:
                    return $"Deste: {p.stock}   •   Yerde: {(p.discardTop >= 0 ? KonkenText(p.discardTop) : "—")}   •   Masada {p.meldStarts.Length} per";
                case RoomRules.Satranc: return BoardSecondLine(v);
                case RoomRules.Dart: case RoomRules.Bilardo: return SportSecondLine(v);
                case >= RoomRules.Tombala and <= RoomRules.AmiralBatti: return PartySecondLine(v);
                default:
                    return DiceSecondLine(v);
            }
        }

        static string KonkenText(int id) => id == 52 ? "Joker" : Cards.Text(id);

        string ParlorMine(Snapshot v)
        {
            var p = v.parlor;
            int me = v.me;
            switch (v.game)
            {
                case RoomRules.Batak:
                    return $"Aldığın: {Get(p.tricks, me)}" + (p.bids.Length > me && p.bids[me] > 0 && p.variant == (int)BatakVariant.KozMaca ? $" / sözün {p.bids[me]}" : "") +
                        $"    •    Puanın: {Get(p.scores, me)}";
                case RoomRules.King:
                    return $"Puanın: {Get(p.scores, me)}    •    Kalan ceza seçimin {Get(p.cezaLeft, me)}, koz {Get(p.kozLeft, me)}";
                case RoomRules.PisYedili:
                    return $"Elinde {p.hand.Length} kart    •    Cezan: {Get(p.penalties, me)} / 101" + (Get(p.eliminated, me) ? "    •    Elendin" : "");
                case RoomRules.Konken:
                    return $"Elinde {p.hand.Length} kart    •    {(Get(p.opened, me) ? "Açtın" : "Açmadın (51 gerekli)")}    •    Cezan: {Get(p.penalties, me)} / 101" +
                        (konkenGroups.Count > 0 ? $"    •    Ayrılan: {konkenGroups.Count} per, {KonkenGroupsValue()} sayı" : "");
                case RoomRules.Satranc: return BoardMine(v);
                case RoomRules.Dart: case RoomRules.Bilardo: return SportMine(v);
                case >= RoomRules.Tombala and <= RoomRules.AmiralBatti: return PartyMine(v);
                default:
                    return DiceMine(v);
            }
        }

        static int Get(int[] a, int i) => a != null && (uint)i < a.Length ? a[i] : 0;
        static bool Get(bool[] a, int i) => a != null && (uint)i < a.Length && a[i];

        int KonkenGroupsValue()
        {
            int sum = 0;
            foreach (var g in konkenGroups)
                if (KonkenGame.TryMeld(g, out var m)) sum += KonkenGame.Value(m);
            return sum;
        }

        string ParlorBoard(Snapshot v)
        {
            var p = v.parlor;
            var lines = new List<string> { $"{ParlorTitle(v.game).ToUpperInvariant()}  •  PUAN TABLOSU", "" };
            bool penalty = v.game is RoomRules.PisYedili or RoomRules.Konken;
            for (int s = 0; s < v.chairs.Length; s++)
            {
                var ch = v.chairs[s];
                if (ch.name == null) continue;
                string val = penalty ? $"Ceza {Get(p.penalties, s)}" + (Get(p.lastPenalties, s) > 0 ? $" (+{Get(p.lastPenalties, s)})" : "") + (Get(p.eliminated, s) ? "  elendi" : "")
                    : RoomRules.IsDiceGame(v.game) ? DiceBoardValue(v, s)
                    : RoomRules.IsBoardGame(v.game) ? BoardValue(v, s)
                    : RoomRules.IsSportGame(v.game) ? SportValue(v, s)
                    : RoomRules.IsPartyGame(v.game) ? PartyValue(v, s)
                    : $"Puan {Get(p.scores, s)}" + (p.lastScores.Length > s && p.lastScores[s] != 0 ? $" (son el {(p.lastScores[s] > 0 ? "+" : "")}{p.lastScores[s]})" : "");
                string money = p.stake > 0 && Get(p.net, s) != 0 ? $"   {(Get(p.net, s) > 0 ? "+" : "−")}{FormatMoney(Math.Abs(Get(p.net, s)))}" : "";
                lines.Add($"{(s == v.me ? "▶ " : "")}{ch.name}     {val}{money}");
            }
            if (p.winners.Length > 0)
                lines.AddRange(new[] { "", RoomRules.IsBoardGame(v.game) && p.winners.Length > 1 ? $"Berabere: {p.ending}" : "Kazanan: " + string.Join(", ", p.winners.Where(w => (uint)w < v.chairs.Length).Select(w => v.chairs[w].name)) });
            lines.Add("");
            lines.Add(p.winners.Length > 0 ? (app.Host ? "Yeni maç için düğmeye bas" : "Kurucunun yeni maç başlatması bekleniyor") : "Tab'ı bırakınca masaya dönersin");
            return string.Join("\n", lines);
        }

        string ParlorContext(Snapshot v)
        {
            var p = v.parlor;
            int me = v.me;
            bool mine = p.turnSeat == me;
            string time = p.timeLeft >= 0 ? $"   ·   {Mathf.CeilToInt(p.timeLeft)} sn" : "";
            string wait = p.turnSeat >= 0 && !mine ? $"{v.chairs[p.turnSeat].name} oynuyor" : "";
            if (p.winners.Length > 0) return RoomRules.IsBoardGame(v.game) || v.game == RoomRules.Bilardo && p.ending.Length > 0 ? p.ending : "Maç bitti";
            if (RoomRules.IsDiceGame(v.game)) return DiceContext(v) + time;
            if (RoomRules.IsBoardGame(v.game)) return BoardContext(v);
            if (RoomRules.IsSportGame(v.game)) return SportContext(v) + time;
            if (RoomRules.IsPartyGame(v.game)) return PartyContext(v) + time;
            if (p.trickComplete) return p.trickWinner >= 0 ? $"Levhayı {(p.trickWinner == me ? "sen" : v.chairs[p.trickWinner].name)} aldı" : "";
            switch (v.game)
            {
                case RoomRules.Batak:
                    switch ((BatakStage)p.stage)
                    {
                        case BatakStage.Bidding: return (mine ? (p.variant == (int)BatakVariant.KozMaca ? "Kaç levha alacağını söyle" : "İhale sözünü ver ya da pas de") : wait) + time;
                        case BatakStage.Burying: return (mine ? $"Gömeceğin 4 kartı seç ({p.kitty.Length} kart ortadan geldi)" : wait) + time;
                        case BatakStage.ChoosingTrump: return (mine ? "Kozu seç" : wait) + time;
                        case BatakStage.Playing: return (mine ? "Sıra sende: bir kart at" : wait) + time;
                        default: return "El bitti, yeni el birazdan";
                    }
                case RoomRules.King:
                    switch ((KingStage)p.stage)
                    {
                        case KingStage.Choosing: return (mine ? (kingKozPick ? "Koz rengini seç" : "Bu elin oyununu seç") : $"{(p.chooser >= 0 ? v.chairs[p.chooser].name : "")} oyunu seçiyor") + time;
                        case KingStage.Playing: return (mine ? "Sıra sende: bir kart at" : wait) + time;
                        default: return "El bitti, yeni el birazdan";
                    }
                case RoomRules.PisYedili:
                    if (p.stage != (int)PisStage.Playing) return "El bitti, yeni el birazdan";
                    if (!mine) return wait + time;
                    if (pendingJack >= 0) return "Valeyle hangi renge çevireceksin?";
                    if (p.pendingDraw > 0) return $"7 attılar! Ya 7 at ya da {p.pendingDraw} kart çek" + time;
                    return (p.hasDrawn ? "Çektiğin kartı at ya da pas de" : p.legal.Length > 0 ? "Uyan bir kart at ya da desteden çek" : "Uyan kartın yok: desteden çek") + time;
                default:
                    if (p.stage != (int)KonkenStage.Playing) return "El bitti, yeni el birazdan";
                    if (!mine) return wait + time;
                    if (p.phase == (int)KonkenPhase.Draw) return "Desteden çek ya da yerdeki kartı al" + time;
                    return (Get(p.opened, me) ? "Per koy, masadaki perlere işle ve bir kart at" : "Perlerini seçip ayır (toplam 51) ve aç, sonra bir kart at") + time;
            }
        }

        string ParlorBarKey(Snapshot v)
        {
            var p = v.parlor;
            var sel = app.board?.Parlor?.Selected;
            return $"{v.game}/{p.stage}/{p.phase}/{p.turnSeat == v.me}/{p.hasDrawn}/{p.pendingDraw > 0}/{p.chooseMask}/{pendingJack}/{kingKozPick}/" +
                $"{p.winners.Length}/{sel?.Count ?? 0}/{konkenGroups.Count}/{p.highBid}/{Get(p.opened, v.me)}/{app.Host}/{DiceBarKey(v)}/{BoardBarKey(v)}/{SportBarKey(v)}/{PartyBarKey(v)}";
        }

        int[] SelectedCards()
        {
            var t = app.board?.Parlor;
            if (t == null) return new int[0];
            var hand = t.Hand;
            return t.Selected.Where(k => k < hand.Length).OrderBy(k => k).Select(k => hand[k]).ToArray();
        }

        void ClearSelection()
        {
            app.board?.Parlor?.Selected.Clear();
            parlorKey = null;
        }

        internal void AskSuit(int jack)
        {
            pendingJack = jack;
            parlorKey = null;
        }

        internal void ParlorRefreshBar() => parlorKey = null;

        void BuildParlorBar(Snapshot v)
        {
            if (parlorBar) UnityEngine.Object.Destroy(parlorBar.gameObject);
            bool sport = RoomRules.IsSportGame(v.game), party = RoomRules.IsPartyGame(v.game);
            bool slim = v.parlor.winners.Length == 0 && sport;
            bool boardGame = RoomRules.IsBoardGame(v.game) || sport || party && v.game != RoomRules.Blof;
            parlorBar = Surface(page, 0, 0, boardGame ? 660 : 920, slim ? 48 : boardGame ? 104 : 128, HudGlassSoft, radius: 14, rimHex: HudRim, gradient: .04f);
            parlorBar.anchorMin = parlorBar.anchorMax = parlorBar.pivot = new Vector2(.5f, 0);
            parlorBar.anchoredPosition = new Vector2(0, 14);
            parlorInfo = Label(parlorBar, "", slim && v.game == RoomRules.Bilardo ? -60 : 0, slim ? 0 : boardGame ? 30 : 44, 15, slim ? 480 : boardGame ? 630 : 880, HudAccent, 28, FontStyle.Bold);
            var net = app.link;
            if (net == null) return;
            var p = v.parlor;
            int me = v.me;
            bool mine = p.turnSeat == me;
            const string Bg = "1B221FF0", Go = "175C36F0", Warn = "6E2A20F0";

            if (p.winners.Length > 0)
            {
                resignArmed = false;
                // Kariyerde maç sonunu kariyerin kendi sonuç çubuğu gösterir.
                if (CareerMode.AtTable) { parlorBar.gameObject.SetActive(false); return; }
                if (app.Host)
                {
                    int max = Mathf.Clamp(v.chairs[me].wallet, ParlorHost.MinStake, ParlorHost.MaxStake);
                    app.casinoChip = Mathf.Clamp(p.stake, ParlorHost.MinStake, max);
                    AmountPicker(parlorBar, boardGame ? -132 : -210, boardGame ? -16 : -20, boardGame ? 360 : 440, ParlorHost.MinStake, max);
                    Action(parlorBar, "Yeni Maç", boardGame ? -16 : -20, () => { konkenGroups.Clear(); app.NewMatch(app.casinoChip); }, boardGame ? 120 : 120, boardGame ? 126 : 190, Go, 42, null, 16);
                    Action(parlorBar, "Masadan Kalk", boardGame ? -16 : -20, () => app.Leave(), boardGame ? 256 : 330, boardGame ? 130 : 190, Warn, 42, null, 16);
                }
                else Action(parlorBar, "Masadan Kalk", -20, () => app.Leave(), 0, 220, Warn, 42, null, 16);
                return;
            }
            if (RoomRules.IsDiceGame(v.game)) { BuildDiceBar(v); return; }
            if (RoomRules.IsBoardGame(v.game)) { BuildBoardBar(v); return; }
            if (sport) { BuildSportBar(v); return; }
            if (party)
            {
                BuildPartyBar(v);
                // Basılacak düğme yoksa çubuk tek satıra iner.
                if (parlorBar.GetComponentsInChildren<Button>().Length > 0) return;
                parlorBar.sizeDelta = new Vector2(parlorBar.sizeDelta.x, 48);
                parlorInfo.rectTransform.anchoredPosition = Vector2.zero;
                return;
            }

            void SuitRow(float y, System.Action<int> pick)
            {
                for (int s = 0; s < 4; s++)
                {
                    int suit = s;
                    Action(parlorBar, Cards.SuitSymbols[s] + " " + SuitWords[s], y, () => pick(suit), -255 + s * 170, 160, s is 1 or 2 ? "6E1B1BF0" : "111111F0", 40, null, 17);
                }
            }

            switch (v.game)
            {
                case RoomRules.Batak:
                    if (!mine) break;
                    switch ((BatakStage)p.stage)
                    {
                        case BatakStage.Bidding:
                        {
                            bool spades = p.variant == (int)BatakVariant.KozMaca;
                            int min = spades ? 1 : Math.Max(p.minBid, p.highBid + 1);
                            int count = p.maxBid - min + 1;
                            float w = Mathf.Min(70, 820f / Mathf.Max(1, count + (spades ? 0 : 1)));
                            float x0 = -(count + (spades ? 0 : 1) - 1) * w * .5f;
                            int i = 0;
                            if (!spades) { Action(parlorBar, "Pas", -20, () => net.Send(Intent.CardBid, 0), x0, w - 6, Warn, 40, null, 15); i++; }
                            for (int b = min; b <= p.maxBid; b++, i++)
                            {
                                int bid = b;
                                Action(parlorBar, b.ToString(), -20, () => net.Send(Intent.CardBid, bid), x0 + i * w, w - 6, Go, 40, null, 16);
                            }
                            break;
                        }
                        case BatakStage.Burying:
                        {
                            var sel = SelectedCards();
                            Action(parlorBar, $"Göm ({sel.Length}/4)", -20, () =>
                            {
                                var s2 = SelectedCards();
                                if (s2.Length != 4) { Toast("Tam 4 kart seç."); return; }
                                net.Send(Intent.CardBury, ids: s2);
                                ClearSelection();
                            }, -90, 200, sel.Length == 4 ? Go : Bg, 42, null, 17);
                            Action(parlorBar, "Seçimi Bırak", -20, ClearSelection, 130, 170, Warn, 42, null, 15);
                            break;
                        }
                        case BatakStage.ChoosingTrump:
                            SuitRow(-20, s => net.Send(Intent.CardChoose, s));
                            break;
                    }
                    break;
                case RoomRules.King:
                    if (!mine || p.stage != (int)KingStage.Choosing) { kingKozPick = false; break; }
                    if (kingKozPick)
                    {
                        SuitRow(-20, s => { kingKozPick = false; net.Send(Intent.CardChoose, (int)KingContract.Koz, sub: s); });
                        break;
                    }
                    for (int c = 0; c < 7; c++)
                    {
                        int contract = c;
                        bool can = (p.chooseMask & (1 << c)) != 0;
                        Action(parlorBar, ParlorTable.ContractName(c), -20, () =>
                        {
                            if (!can) { Toast("Bu oyunu seçme hakkın kalmadı."); return; }
                            if (contract == (int)KingContract.Koz) { kingKozPick = true; parlorKey = null; return; }
                            net.Send(Intent.CardChoose, contract);
                        }, -372 + c * 124, 118, can ? (c == 6 ? Go : Bg) : "2A2A2AA0", 40, null, 14);
                    }
                    break;
                case RoomRules.PisYedili:
                    if (!mine) break;
                    if (pendingJack >= 0)
                    {
                        int jack = pendingJack;
                        SuitRow(-20, s => { pendingJack = -1; net.Send(Intent.CardPlay, jack, sub: s); });
                        break;
                    }
                    if (!p.hasDrawn)
                        Action(parlorBar, p.pendingDraw > 0 ? $"{p.pendingDraw} Kart Çek" : "Desteden Çek", -20, () => net.Send(Intent.CardDraw), -100, 200, Bg, 42, null, 17);
                    else
                        Action(parlorBar, "Pas", -20, () => net.Send(Intent.CardPass), -100, 200, Warn, 42, null, 17);
                    break;
                case RoomRules.Konken:
                    if (!mine || p.stage != (int)KonkenStage.Playing) break;
                    if (p.phase == (int)KonkenPhase.Draw)
                    {
                        Action(parlorBar, "Desteden Çek", -20, () => net.Send(Intent.CardDraw), -110, 200, Bg, 42, null, 17);
                        Action(parlorBar, "Yerdekini Al", -20, () => net.Send(Intent.CardTakeDiscard), 110, 200, Go, 42, null, 17);
                        break;
                    }
                    var selected = SelectedCards();
                    bool opened = Get(p.opened, me);
                    if (!opened)
                    {
                        Action(parlorBar, $"Per Ayır ({selected.Length})", -20, () =>
                        {
                            var s2 = SelectedCards();
                            if (!KonkenGame.TryMeld(s2, out _)) { Toast("Seçtiğin kartlar per olmuyor."); return; }
                            konkenGroups.Add(s2);
                            ClearSelection();
                        }, -330, 170, Bg, 40, null, 15);
                        Action(parlorBar, $"Aç ({KonkenGroupsValue()})", -20, () =>
                        {
                            if (KonkenGroupsValue() < 51) { Toast("Açmak için en az 51 sayı gerekli."); return; }
                            net.Send(Intent.CardOpen, groups: konkenGroups.Select(g => new Group { ids = g }).ToArray());
                            konkenGroups.Clear();
                            parlorKey = null;
                        }, -150, 150, KonkenGroupsValue() >= 51 ? Go : Bg, 40, null, 15);
                        if (konkenGroups.Count > 0)
                            Action(parlorBar, "Ayrılanları Boz", -20, () => { konkenGroups.Clear(); parlorKey = null; }, 20, 150, Warn, 40, null, 14);
                    }
                    else
                    {
                        Action(parlorBar, $"Per Koy ({selected.Length})", -20, () =>
                        {
                            var s2 = SelectedCards();
                            net.Send(Intent.CardMeld, ids: s2);
                            ClearSelection();
                        }, -250, 170, Go, 40, null, 15);
                        NoteHint(parlorBar, "İşlemek için bir kart seçip masadaki pere tıkla", 40);
                    }
                    Action(parlorBar, "Seçili Kartı At", -20, () =>
                    {
                        var s2 = SelectedCards();
                        if (s2.Length != 1) { Toast("Atmak için tek kart seç."); return; }
                        net.Send(Intent.CardDiscard, s2[0]);
                        ClearSelection();
                        konkenGroups.Clear();
                    }, 200, 170, Warn, 40, null, 15);
                    Action(parlorBar, "Geri Bırak", -20, () => net.Send(Intent.CardUndo), 370, 130, Bg, 40, null, 13);
                    break;
            }
        }

        void NoteHint(Transform parent, string text, float y) => Label(parent, text, 60, -52, 12, 520, HudMuted, 20);
    }
}
