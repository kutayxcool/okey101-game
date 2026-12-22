using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Risk - Rich'in kâğıtları: kapıdaki şartlar, vestiyer, vezne ve VIP daveti.
    public sealed partial class Interface
    {
        // ---------- Kapı ----------

        internal void CareerRiskDoor()
        {
            var s = CareerMode.State;
            bool ok = s.CanEnterCasino(out var why), rich = s.Data.casinoSeen || s.Money >= CareerState.CasinoEntry, hours = s.IsOpen(CareerVenue.RiskRich);
            var p = CareerPaper(680, 500, "Risk - Rich", CloseCareerPage);
            CareerLine(p, "“İyi akşamlar. İçeri girmenin üç şartı var.”", 142, 21, 540, style: FontStyle.Italic);
            void Term(float y, bool done, string label, string note)
            {
                NoteLabel(p, done ? "✓" : "✗", -236, y, 34, 50, done ? NotebookGreen : NotebookRed, 44, FontStyle.Bold);
                NoteLabel(p, label, 40, y + 12, 24, 480, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, note, 40, y - 16, 18, 480, NotebookMuted, 28, FontStyle.Normal, TextAnchor.MiddleLeft);
                NoteRule(p, y - 38, 540, "A8231B33");
            }
            Term(88, s.WearsSuit, "Takım elbise", s.Owns(CareerGoods.Suit) ? "Kendi takımın üstünde" : s.SuitRented ? "Bu gecelik kiralandı" : $"Geceliği {Cash(CareerState.SuitRent)}, satın alırsan {Cash(CareerGoods.All[CareerGoods.Suit].Price)}");
            Term(6, rich, $"İlk girişte cebinde {Cash(CareerState.CasinoEntry)}", s.Data.casinoSeen ? "Seni tanıyorlar, bir daha sorulmaz" : $"Göstermen yeter, alınmaz. Şu an {Cash(s.Money)}");
            Term(-76, hours, "Açılış 20:00, kapanış 05:00", $"Şimdi saat {s.Clock}");
            if (!ok) CareerLine(p, why, -138, 21, 540, NotebookRed, FontStyle.Bold);
            if (ok) Action(p, "İçeri Gir", -182, () => { CloseCareerPage(); RiskLife.Instance.Admit(); }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            else if (!s.WearsSuit && s.Money >= CareerState.SuitRent)
                Action(p, $"Takım Kirala, {Cash(CareerState.SuitRent)}", -182, () =>
                {
                    if (!s.RentSuit()) return;
                    careerRunner.MoneyChanged();
                    CareerRiskDoor();
                }, x: 130, w: 250, bg: Pine, h: 44, fontSize: 17);
            bool two = ok || !s.WearsSuit && s.Money >= CareerState.SuitRent;
            Action(p, "Kapat", -182, CloseCareerPage, x: two ? -110 : 20, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Vestiyer ----------

        internal void CareerCoat()
        {
            var s = CareerMode.State;
            int price = CareerGoods.All[CareerGoods.Suit].Price;
            var p = CareerPaper(640, 400, "Vestiyer", CloseCareerPage);
            CareerLine(p, s.SuitRented ? "“Üstünüzdeki bu gecelik bizim. Beğendiyseniz sizin olsun.”" : "“Size göre bir takımımız var efendim.”", 96, 22, 540, style: FontStyle.Italic);
            CareerRow(p, 42, "Takım elbise, senin olur", Cash(price), NotebookDeep, 480);
            CareerRow(p, 6, "Her sabah ün", "+" + CareerGoods.All[CareerGoods.Suit].Fame, NotebookGreen, 480);
            CareerRow(p, -30, "Cebindeki para", Cash(s.Money), NotebookGreen, 480);
            if (s.Money < price) CareerLine(p, "Cebindeki nakit yetmiyor. Fişini veznede bozdurabilirsin.", -76, 20, 520, NotebookRed);
            else
                Action(p, "Satın Al", -132, () =>
                {
                    if (!s.Buy(CareerGoods.Suit, out var why)) { Toast(why); return; }
                    CloseCareerPage();
                    careerRunner.MoneyChanged();
                    Toast("Takım elbise senin. Kapıda bir daha kira istemezler.");
                }, x: 126, w: 200, bg: Pine, h: 44, fontSize: 18);
            Action(p, "Kapat", -132, CloseCareerPage, x: s.Money < price ? 20 : -94, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Vezne ----------

        internal void CareerCashier()
        {
            var s = CareerMode.State;
            var p = CareerPaper(660, 520, "Vezne", CloseCareerPage);
            CareerLine(p, "“İçeride yalnızca fiş geçer. Kalanı çıkışta bozarız.”", 152, 21, 540, style: FontStyle.Italic);
            CareerRow(p, 104, "Cebindeki nakit", Cash(s.Money), NotebookGreen, 480);
            CareerRow(p, 68, "Fişin", Cash(s.Chips), NotebookDeep, 480);
            CareerRow(p, 32, "Bu geceki hesabın", (s.RiskNight > 0 ? "+" : "") + Cash(s.RiskNight), s.RiskNight < 0 ? NotebookRed : NotebookGreen, 480);
            int max = (int)System.Math.Min(int.MaxValue / 2, s.Money);
            bool buys = max >= 1000;
            if (buys)
            {
                app.casinoChip = Mathf.Clamp(max / 2 / 1000 * 1000, 1000, max);
                AmountPicker(p, 20, -36, 520, 1000, max, "Fiş", "cebin", Cash);
                Action(p, "Fiş Al", -112, () =>
                {
                    int n = s.BuyChips(app.casinoChip);
                    CloseCareerPage();
                    careerRunner.MoneyChanged();
                    Toast($"{Cash(n)} fiş aldın. Bol şans.");
                }, x: s.Chips > 0 ? 150 : 20, w: 200, bg: Pine, h: 44, fontSize: 18);
            }
            else CareerLine(p, "En küçük alış $1.000, cebindeki nakit yetmiyor.", -36, 21, 520, NotebookRed);
            if (s.Chips > 0)
                Action(p, "Fişin Hepsini Bozdur", -112, () =>
                {
                    long n = s.CashChips(s.Chips);
                    CloseCareerPage();
                    careerRunner.MoneyChanged();
                    Toast($"{Cash(n)} nakde döndü.");
                }, x: buys ? -92 : 20, w: 240, bg: "8A5A1E", h: 44, fontSize: 17);
            Action(p, "Kapat", -182, CloseCareerPage, x: 20, w: 170, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- VIP daveti ----------

        internal void CareerInvite()
        {
            var s = CareerMode.State;
            var p = CareerPaper(620, 420, "Davetlisiniz", CloseCareerPage);
            CareerLine(p, $"Bu gece Risk - Rich'ten {Cash(s.RiskNight)} kaldırdın.", 92, 24, 520, NotebookGreen, FontStyle.Bold);
            CareerLine(p, "“Salon müdürü sizi yukarıda ağırlamak istiyor.”", 50, 22, 520, style: FontStyle.Italic);
            CareerLine(p, "VIP salonun halatı senin için kalktı. Merdivenler salonun arkasında.", 6, 21, 520);
            CareerLine(p, $"Yukarıda en küçük bahis {Cash(s.MinStakeAt(CareerVenue.RiskVip))}. Davet kalıcıdır.", -28, 21, 520);
            CareerLine(p, $"+{CareerState.InviteFame} ün", -70, 26, 520, NotebookGreen, FontStyle.Bold);
            Action(p, "Teşekkürler", -134, CloseCareerPage, x: 20, w: 200, bg: Pine, h: 44, fontSize: 18);
        }
    }
}
