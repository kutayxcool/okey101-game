using System;
using UnityEngine;
using UnityEngine.UI;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Dama;

namespace Okey.Game
{
    public sealed partial class Interface
    {
        Button yazBozLeave;

        // Dama oda kurulumu: Bot zorluğu, resmi kurallar (Maksimum Taş Alma, 1'e 1 Beraberlik) ve kısa kural özeti.
        void DamaOptions(RoomRules rules)
        {
            Button botBtn = null;
            string BotTxt() => "Bot: " + (prefs.difficulty == Difficulty.Easy ? "Kolay" : prefs.difficulty == Difficulty.Hard ? "Zor" : "Orta");
            botBtn = NoteButton(card, BotTxt(), 206, () =>
            {
                prefs.difficulty = prefs.difficulty == Difficulty.Easy ? Difficulty.Normal : prefs.difficulty == Difficulty.Normal ? Difficulty.Hard : Difficulty.Easy;
                botBtn.GetComponentInChildren<Text>().text = BotTxt();
            }, x: -140, w: 268, h: 48, inkHex: NotebookDeep, fontSize: 20);

            NoteToggle(card, () => rules.DamaMaxCapture ? "En Çok Taş Alma: Zorunlu" : "En Çok Taş Alma: Serbest",
                () => rules.DamaMaxCapture, 206, () => rules.DamaMaxCapture = !rules.DamaMaxCapture, x: 140, w: 268, h: 48, fontSize: 17);

            NoteToggle(card, () => rules.DamaOneVsOneDraw ? "1'e 1 Otomatik Beraberlik" : "1'e 1 Devam Eder",
                () => rules.DamaOneVsOneDraw, 150, () => rules.DamaOneVsOneDraw = !rules.DamaOneVsOneDraw, x: 0, w: 548, h: 44, fontSize: 18);

            NoteLabel(card,
                "8×8 tahta · 16'şar taş (2. ve 3. sıralar) · Beyaz (1. koltuk) başlar\n" +
                "Yoz taş ileri/sağa/sola 1 kare · Dama her dik yönde serbest · Çoklu yeme ve anında taş kaldırma",
                0, 96, 15, 556, NotebookMuted, 48, FontStyle.Bold);
        }

        // Türk Daması sol üst HUD ve ESC duraklatma kontrolleri.
        void DamaHud(Snapshot v)
        {
            var d = v.dama;
            int mySide = d.Side(v.me);
            int turnSeat = d.SeatOf(d.turnSide);
            string turnColor = d.turnSide == DamaGame.White ? "Beyaz" : "Siyah";
            string turnWho = turnSeat == v.me ? $"Sende ({turnColor})" : $"{v.chairs[turnSeat].name} ({turnColor})";
            string walletStr = v.stake > 0 ? $"   •   Kasa: {FormatMoney(v.chairs[v.me].wallet)}" : "";
            string chainStr = d.stage == 0 && d.mandatoryCapture
                ? (d.chainSquare >= 0 ? "   •   ⚡ ÇOKLU YEME!" : "   •   ⚠ ZORUNLU YEME")
                : "";

            top.text = $"⛂ Türk Daması   •   Sıra: {turnWho}{chainStr}{walletStr}\n" +
                $"Hamle: {d.moveCount}   •   Senin Rengin: {(mySide == DamaGame.White ? "Beyaz" : "Siyah")}   •   Skor: {d.whiteWins} – {d.blackWins}";

            if (handScoreLabel)
                handScoreLabel.text =
                    $"Beyaz ({v.chairs[0].name}): {d.whiteCount} taş ({d.whiteDamas} Dama)    •    " +
                    $"Siyah ({v.chairs[2].name}): {d.blackCount} taş ({d.blackDamas} Dama)";

            if (helpers) helpers.gameObject.SetActive(false);
            if (pauseModeLabel)
                pauseModeLabel.text = $"Türk Daması  •  {(d.maxCapture ? "Resmi (En Çok Taş)" : "Serbest Yeme")}  •  {(d.oneVsOneDraw ? "1v1 Beraberlik" : "1v1 Devam")}";
            if (pauseControls && !pauseControls.Said().StartsWith("Türk Daması"))
                pauseControls.text =
                    "Türk Daması  ·  Kendi taşına sol tıkla, parlayan yeşil hedef kareye sol tıkla\n" +
                    "Yoz taş ileri, sola ve sağa 1 kare yürür (geri ve çapraz yok)\n" +
                    "Zorunlu yeme: turuncu halkalı taş(lar) en çok taş yiyen zinciri oynamak zorundadır\n" +
                    "Arka sıraya ulaşan taş Dama olur: 4 dik yönde serbest yürür ve yer (180° geri dönüş yasak)\n" +
                    "1'e 1 taş kalınca oyun otomatik berabere biter\n" +
                    "Sağ Tık  ·  Seçimi bırak   |   Alt (basılı)  ·  Etrafa bak   |   Space  ·  Kuş bakışı\n" +
                    "Tab  ·  Skor Defteri   |   E / B / Q / O  ·  Çay, Sigara, Tespih\n" +
                    "Y / M / N  ·  Radyo   |   Enter  ·  Sohbet   |   T  ·  Sözler   |   C  ·  Kamera ortala";

            UpdateHint(v);

            string reason = DamaReasonText((DamaEndReason)d.endReason);
            string title = d.stage != 0
                ? (d.winnerSide < 0 ? $"BERABERE  •  {reason}" : $"KAZANAN: {v.chairs[d.SeatOf(d.winnerSide)].name}  •  {reason}")
                : "TÜRK DAMASI SKOR TABLOSU";
            scoreboard.text = $"{title}\n\n" +
                $"Beyaz · {v.chairs[0].name}   —   {d.whiteCount} taş ({d.whiteDamas} Dama)   ·   Galibiyet: {d.whiteWins}\n" +
                $"Siyah · {v.chairs[2].name}   —   {d.blackCount} taş ({d.blackDamas} Dama)   ·   Galibiyet: {d.blackWins}";
            next.GetComponentInChildren<Text>(true).text = "Yeni Maç";
            next.gameObject.SetActive(app.Host && d.stage != 0 && !CareerMode.AtTable);

            UpdateYazBoz(v);
            UpdateTurnTimerHud(v);
        }

        static string DamaReasonText(DamaEndReason reason) => reason switch
        {
            DamaEndReason.Elimination => "Rakip taşları tükendi",
            DamaEndReason.Stalemate => "Geçerli hamle kalmadı",
            DamaEndReason.OneVsOneDraw => "1'e 1 otomatik beraberlik",
            DamaEndReason.MoveLimitDraw => "Uzun hamle limiti beraberliği",
            _ => ""
        };

        // Türk Daması için diegetik Yaz-Boz Defteri (canlı Tab ve maç sonu: Kazandın / Kaybettin / Berabere + Rövanş / Ana Menü).
        void UpdateYazBozDama(Snapshot v)
        {
            var d = v.dama;
            bool liveTab = d.stage == 0;
            bool over = !liveTab;
            int mySide = d.Side(v.me);
            bool draw = over && d.winnerSide < 0;
            bool iWon = over && !draw && d.winnerSide == mySide;

            string stakeNote = v.stake > 0
                ? $"Bahis: {FormatMoney(v.stake)}   •   Pot: {FormatMoney(v.stake * 2)}"
                : "Bahissiz Dostluk Maçı";

            if (yazBozTitle)
                yazBozTitle.text = liveTab ? "TÜRK DAMASI DEFTERİ  ·  CANLI"
                    : draw ? "TÜRK DAMASI  ·  BERABERE"
                    : iWon ? "TÜRK DAMASI  ·  KAZANDIN!" : "TÜRK DAMASI  ·  KAYBETTİN";

            string reason = DamaReasonText((DamaEndReason)d.endReason);
            yazBozSub.text = over
                ? $"{reason}   •   {d.moveCount} hamle   •   {stakeNote}"
                : $"Hamle: {d.moveCount}   •   {(d.maxCapture ? "En çok taş alma" : "Serbest yeme")}   •   {stakeNote}";

            yazBozRowLabels.text = "Renk\nKalan Taş\nDama\nGalibiyet";
            var sumLbl = new System.Text.StringBuilder("SONUÇ");
            if (over && v.stake > 0) sumLbl.Append("\nÖDEME\nKASA");
            else if (v.stake > 0) sumLbl.Append("\nKASA");
            yazBozSummaryLabels.text = sumLbl.ToString();

            for (int col = 0; col < 4; col++)
            {
                if (col >= 2)
                {
                    yazBozNameCols[col].text = "";
                    yazBozFull[col] = "";
                    yazBozSums[col] = "";
                    yazBozScoreCols[col].text = "";
                    yazBozSummaryCols[col].text = "";
                    continue;
                }
                int side = col; // 0 = Beyaz (seat 0), 1 = Siyah (seat 2)
                int seat = d.SeatOf(side);
                var chair = v.chairs[seat];
                bool isWinner = over && d.winnerSide == side;
                string crown = isWinner ? "★ " : "";
                string turnMark = liveTab && d.turnSide == side ? " ▸" : "";
                yazBozNameCols[col].text = $"{crown}{chair.name}{turnMark}";
                yazBozNameCols[col].color = ColorOf(isWinner ? "962920" : (liveTab && d.turnSide == side) ? NotebookGreen : "1B2438");

                int count = side == DamaGame.White ? d.whiteCount : d.blackCount;
                int damas = side == DamaGame.White ? d.whiteDamas : d.blackDamas;
                int wins = side == DamaGame.White ? d.whiteWins : d.blackWins;
                yazBozFull[col] = $"{(side == DamaGame.White ? "Beyaz" : "Siyah")}\n{count}\n{damas}\n{wins}";
                yazBozScoreCols[col].text = yazBozFull[col];

                var sumSb = new System.Text.StringBuilder();
                sumSb.AppendLine(liveTab ? (d.turnSide == side ? "Sırada" : "Bekliyor")
                    : draw ? "Berabere" : isWinner ? "Kazandı" : "Kaybetti");
                if (over && v.stake > 0)
                {
                    string netStr = chair.matchNet > 0 ? $"+{FormatMoney(chair.matchNet)}"
                        : chair.matchNet < 0 ? $"-{FormatMoney(-chair.matchNet)}" : "İade";
                    sumSb.AppendLine(netStr);
                    sumSb.AppendLine(FormatMoney(chair.wallet));
                }
                else if (v.stake > 0)
                {
                    sumSb.AppendLine(FormatMoney(chair.wallet));
                }
                yazBozSums[col] = sumSb.ToString().TrimEnd();
                yazBozSummaryCols[col].text = yazBozSums[col];
                yazBozSummaryCols[col].color = ColorOf(liveTab || draw ? "1B2438" : isWinner ? "146636" : "962920");
            }

            yazBozFooter.text = liveTab
                ? "Tab tuşunu bırakınca masaya dönersin"
                : (app.Host ? "Rövanş için Yeni Maç'a bas veya Ana Menüye dön" : "Kurucunun yeni maç başlatması bekleniyor");

            if (yazBozInspect) yazBozInspect.gameObject.SetActive(false);
            if (yazBozConfirm) yazBozConfirm.gameObject.SetActive(false);
            if (yazBozLeave) yazBozLeave.gameObject.SetActive(over);
            if (yazBozNext)
            {
                yazBozNext.gameObject.SetActive(over && app.Host && !CareerMode.AtTable);
                yazBozNext.GetComponentInChildren<Text>(true).text = "◆  Rövanş (Yeni Maç)";
            }
        }
    }
}
