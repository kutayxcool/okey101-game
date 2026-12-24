using System;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kariyerin kumar salonu ekranları: kumar masası kâğıdı, makine çubuğu, tefeci ve baskın uyarısı.
    public sealed partial class Interface
    {
        // ---------- Kumar masası ----------

        static string CasinoLine(int game) => game switch
        {
            RoomRules.Blackjack => "Krupiyeye karşı 21, yirmibir bire bir buçuk öder",
            RoomRules.Roulette => "Tek sıfırlı rulet, tek sayı 35 katını öder",
            _ => "Teksas Hold'em, 6 kişi"
        };

        void CareerCasinoPanel(int table)
        {
            var s = CareerMode.State;
            var spot = careerRunner.Tables[table];
            bool friends = TownLife.On && !TownLife.Current.Lost && spot.Regular < 0 && TownLife.Current.Friends.Any();
            int game = spot.Game, asked = 0, min = s.CasinoMinimum(game, spot.Venue);
            bool regular = spot.Regular >= 0, rematch = regular && s.WantsRematch(spot.Regular, out asked);
            bool ok = s.CanJoin(game, spot.Venue, out var why);
            var p = CareerPaper(660, regular ? 480 : 400, RoomRules.GameNames[game] + " Masası", CloseCareerPage);
            float y = regular ? 132 : 88;
            if (regular)
            {
                var who = CareerRegulars.All[spot.Regular];
                CareerLine(p, $"{who.Name}  ·  {who.Trait}", y, 25, 540, NotebookRed, FontStyle.Bold);
                CareerLine(p, $"“{(rematch ? who.Rematch : who.Greeting)}”", y - 32, 20, 540, NotebookInk, FontStyle.Italic);
                CareerLine(p, rematch ? $"Rövanş: tek elde {Cash(asked)} koyup kârlı kalkarsan +{CareerState.RematchFame} ün"
                    : $"En az {CareerState.RegularRounds} el oynayıp kârlı kalkarsan +{CareerState.RegularFame} ün", y - 64, 20, 540, rematch ? NotebookRed : NotebookGreen, FontStyle.Bold);
                y -= 108;
            }
            CareerLine(p, CasinoLine(game), y, 23, 540, NotebookDeep, FontStyle.Bold);
            CareerLine(p, game == RoomRules.Poker ? $"Kör bahisler {Cash(min / 40)} ve {Cash(min / 20)}, oturmak için en az {Cash(min)}" : $"En küçük bahis {Cash(min)}, üst sınır {Cash(min * 100L)}", y - 34, 22, 540);
            CareerLine(p, $"{(s.InRisk ? "Fişin" : "Cebinde")} {Cash(s.Purse)}. İstediğin elde kalkarsın, bir el {CareerState.RoundMinutes(game)} dakika sürer.", y - 66, 20, 540, NotebookGreen);
            if (!ok)
            {
                CareerLine(p, why, y - 112, 22, 520, NotebookRed, FontStyle.Bold);
                Action(p, "Kapat", regular ? -170 : -132, CloseCareerPage, x: 20, w: 200, bg: Crimson, h: 42, fontSize: 17);
                return;
            }
            CareerLine(p, $"El bitmeden kalkarsan koyduğun bahis masada kalır, ünün {CareerState.FleePenalty} düşer.", y - 106, 19, 520, NotebookMuted);
            float foot = regular ? -170 : -132;
            Action(p, "Masaya Otur", foot, () => { CloseCareerPage(); careerRunner.Sit(table, 0); }, x: friends ? 14 : 130, w: friends ? 170 : 210, bg: Pine, h: 44, fontSize: friends ? 17 : 18);
            if (friends) Action(p, "Arkadaşlarla", foot, () => { CloseCareerPage(); careerRunner.HostTable(table, 0, game); }, x: 198, w: 186, bg: "B8893E", h: 44, fontSize: 17);
            Action(p, "Vazgeç", foot, CloseCareerPage, x: friends ? -156 : -96, w: friends ? 150 : 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Tefeci ----------

        internal void CareerLender()
        {
            var s = CareerMode.State;
            bool owes = s.Loan > 0;
            var p = CareerPaper(640, 460, "Tefeci Sabri", CloseCareerPage);
            if (owes)
            {
                CareerLine(p, s.LoanDaysLeft <= 1 ? "“Yarın sabah çocuklar kapında. Bilgin olsun.”" : "“Unutmadın değil mi? Ben unutmam.”", 122, 22, 540, style: FontStyle.Italic);
                CareerRow(p, 70, "Borcun", Cash(s.Loan), NotebookRed, 460);
                CareerRow(p, 34, "Adamların geleceği gün", s.LoanDaysLeft <= 1 ? "Yarın sabah" : $"{s.LoanDaysLeft} gün sonra", NotebookDeep, 460);
                CareerRow(p, -2, "Cebindeki para", Cash(s.Money), NotebookGreen, 460);
                int max = (int)Math.Min(s.Money, s.Loan);
                if (max < 100)
                {
                    CareerLine(p, $"Cebin boş. Yetmeyen kısma her sabah %{s.LoanRate} daha biner.", -60, 20, 520, NotebookRed);
                    Action(p, "Kapat", -150, CloseCareerPage, x: 20, w: 200, bg: Crimson, h: 42, fontSize: 17);
                    return;
                }
                app.casinoChip = max;
                AmountPicker(p, 20, -66, 500, 100, max, "Ödeme", s.Money < s.Loan ? "cebin" : "borcun", Cash);
                Action(p, "Öde", -150, () =>
                {
                    int paid = s.RepayLoan(app.casinoChip);
                    CloseCareerPage();
                    careerRunner.MoneyChanged();
                    Toast(s.Loan == 0 ? "Sabri: Hesap kapandı. Yine beklerim." : $"{Cash(paid)} ödendi, tefeciye {Cash(s.Loan)} kaldı.");
                }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
                Action(p, "Kapat", -150, CloseCareerPage, x: -94, w: 170, bg: Crimson, h: 44, fontSize: 17);
                return;
            }
            CareerLine(p, "“Para mı lazım? Bende çok. Zamanında getirirsen dostuz.”", 122, 22, 540, style: FontStyle.Italic);
            CareerRow(p, 72, "Faiz", $"%{s.LoanRate}", NotebookRed, 460);
            CareerRow(p, 36, "Süre", $"{s.LoanTerm} gün", NotebookDeep, 460);
            CareerRow(p, 0, "Sana verebileceği en çok", $"{Cash(s.LoanCap)}  ({s.TitleName})", NotebookDeep, 460);
            app.casinoChip = s.LoanCap / 2;
            AmountPicker(p, 20, -58, 500, 1000, s.LoanCap, "Miktar", "ününe göre", Cash);
            CareerLine(p, $"Günü gelince adamlar sabah kapıda alır. Eksik kalana her gün %{s.LoanRate} daha biner.", -106, 18, 540, NotebookMuted);
            Action(p, "Parayı Al", -154, () =>
            {
                int amount = app.casinoChip;
                if (!s.Borrow(amount)) return;
                CloseCareerPage();
                careerRunner.MoneyChanged();
                Toast($"{Cash(amount)} aldın. {s.LoanTerm} gün içinde {Cash(s.Loan)} getireceksin.");
            }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Vazgeç", -154, CloseCareerPage, x: -94, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Makine çubuğu ----------

        RectTransform machineBar;
        Text machineTitle, machineBet, machineWin, machineMoney, machineKeys;
        CasinoMachine machine;

        internal void CareerMachine(CasinoMachine at)
        {
            machine = at;
            if (machineBar) UnityEngine.Object.Destroy(machineBar.gameObject);
            machineBar = null;
            if (!at) return;
            machineBar = Surface(careerRoot, 0, 0, 760, 84, "0C100EF2", radius: 14, rimHex: "E9C47E66", shadow: true, gradient: .05f);
            machineBar.anchorMin = machineBar.anchorMax = machineBar.pivot = new Vector2(.5f, 0);
            machineBar.anchoredPosition = new Vector2(0, 14);
            Text Cell(float x, float w, string label, string color)
            {
                Label(machineBar, label, x, 27, 11, w, HudMuted, 18);
                return Label(machineBar, "", x, 7, 21, w, color, 28, FontStyle.Bold);
            }
            machineTitle = Label(machineBar, at.Title, -285, 16, 19, 170, HudAccent, 32, FontStyle.Bold);
            machineBet = Cell(-95, 150, "BAHİS", Cream);
            machineWin = Cell(75, 170, "KAZANÇ", "9BE3B0");
            machineMoney = Cell(265, 190, CareerMode.State.InRisk ? "FİŞİN" : "CEBİNDE", Cream);
            Box(machineBar, 0, -11, 720, 1, "E9C47E33");
            machineKeys = Label(machineBar, "", 0, -26, 14, 736, HudText, 24);
            careerFade.transform.SetAsLastSibling();
            CareerMachineBar();
        }

        internal void CareerMachineBar()
        {
            if (!machineBar || !machine) return;
            machineBet.text = Cash(machine.Bet);
            machineWin.text = machine.LastWin > 0 ? "+" + Coins(machine.LastWin) : "–";
            machineMoney.text = Cash(CareerMode.State.Purse);
            machineKeys.text = !machine.Idle ? machine.Running : (machine.Note != "" ? machine.Note + "     " : "") + machine.Keys;
        }

        // ---------- Baskın ----------

        RectTransform alarm;
        Text alarmText;

        /// <summary>Ekranın üstünde kırmızı uyarı; null kaldırır.</summary>
        internal void CareerAlarm(string text)
        {
            if (text == null)
            {
                if (alarm) UnityEngine.Object.Destroy(alarm.gameObject);
                alarm = null;
                return;
            }
            if (!alarm)
            {
                alarm = Surface(careerRoot, 0, 0, 620, 50, "5A0B0FF0", radius: 12, rimHex: "FF6B5ACC", shadow: true, gradient: .1f);
                alarm.anchorMin = alarm.anchorMax = alarm.pivot = new Vector2(.5f, 1);
                alarm.anchoredPosition = new Vector2(0, -22);
                alarmText = Label(alarm, "", 0, 0, 20, 590, "FFE4DC", 40, FontStyle.Bold);
                careerFade.transform.SetAsLastSibling();
            }
            alarmText.text = text;
        }
    }
}
