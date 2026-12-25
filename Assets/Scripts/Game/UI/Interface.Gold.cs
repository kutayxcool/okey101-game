using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kuyumcu Narin'in sayfası: gramın günlük fiyatı, son on iki günün gidişi, eldeki altın, al ve sat.
    public sealed partial class Interface
    {
        internal void GoldPage()
        {
            var s = CareerMode.State;
            var b = s.Bazaar;
            const float High = 640, Top = High / 2;
            var p = CareerPaper(860, High, "Kuyumcu Narin", CloseCareerPage);
            CareerLine(p, "“Altın beklemeyi bilene kazandırır.”", Top - 104, 20, 740, NotebookInk, FontStyle.Italic);

            // Gidiş: her gün bir sütun, bugünkü altın sarısı.
            const int Days = 12;
            const float Wide = 700, Tall = 150;
            var plot = Surface(p, 14, Top - 218, Wide + 40, Tall + 44, "FFFFFF30", radius: 12, rimHex: "6B513866", gradient: .02f);
            int low = int.MaxValue, high = 0, now = s.GoldPrice(s.Data.day), from = s.Data.day - Days + 1;
            for (int d = from; d <= s.Data.day; d++) { int v = s.GoldPrice(d); low = Mathf.Min(low, v); high = Mathf.Max(high, v); }
            float step = Wide / Days;
            for (int d = from; d <= s.Data.day; d++)
            {
                int v = s.GoldPrice(d);
                float t = high == low ? .5f : (v - low) / (float)(high - low), h = Mathf.Lerp(26, Tall - 34, t), x = -Wide / 2 + step * (d - from + .5f);
                bool today = d == s.Data.day;
                Surface(plot, x, -Tall / 2 - 4 + h / 2, step - 14, h, today ? "D8A62AFF" : "8A6A44B0", radius: 6, rimHex: today ? "7A5410FF" : "00000022", gradient: .1f);
                NoteLabel(plot, Cash(v), x, -Tall / 2 + h + 10, today ? 19 : 14, step + 20, today ? NotebookDeep : NotebookInk, 24, FontStyle.Bold);
            }
            int was = s.GoldPrice(s.Data.day - 1);
            float y = Top - 334;
            CareerLine(p, now == was ? $"Gramı bugün {Cash(now)}" : now > was ? $"Gramı bugün {Cash(now)}, düne göre {Cash(now - was)} yukarıda" : $"Gramı bugün {Cash(now)}, düne göre {Cash(was - now)} aşağıda", y, 21, 760, now >= was ? NotebookGreen : NotebookRed, FontStyle.Bold);
            long worth = (long)b.gold * s.GoldSell, gain = worth - b.paid;
            CareerLine(p, b.gold == 0 ? "Elinde altın yok" : $"Elinde {b.gold} gram, bozdursan {Cash(worth)}", y - 32, 18, 760, NotebookInk, FontStyle.Bold);
            if (b.gold > 0) CareerLine(p, gain >= 0 ? $"{Cash(b.paid)} ödemiştin: {Cash(gain)} kârdasın" : $"{Cash(b.paid)} ödemiştin: {Cash(-gain)} zarardasın", y - 58, 16, 760, gain >= 0 ? NotebookGreen : NotebookRed, FontStyle.Normal);

            int room = CareerState.GoldLimit - b.gold, most = (int)System.Math.Min(room, s.Money / Mathf.Max(1, s.GoldBuy));
            Line("Al", y - 104, s.GoldBuy, most, n => s.BuyGold(n), Pine, "Parası neyse");
            Line("Sat", y - 156, s.GoldSell, b.gold, n => s.SellGold(n) > 0, Crimson, "Hepsini");
            Action(p, "Kapat", 36 - Top, CloseCareerPage, x: 14, w: 220, bg: Walnut, h: 46, fontSize: 18);

            void Line(string name, float at, int price, int limit, System.Func<int, bool> deal, string color, string rest)
            {
                var t = NoteLabel(p, name, 14 - 330, at, 21, 90, NotebookDeep, 30, FontStyle.Bold);
                t.alignment = TextAnchor.MiddleLeft;
                var sizes = new[] { 1, 10, 100, limit };
                for (int i = 0; i < 4; i++)
                {
                    int n = sizes[i];
                    string text = i == 3 ? rest : $"{n} gram  ·  {Cash((long)price * n)}";
                    Action(p, text, at, () =>
                    {
                        if (!deal(n)) return;
                        ScreenSound.Play("para", .7f);
                        careerRunner.MoneyChanged();
                        CareerMode.Save();
                        GoldPage();
                    }, x: 14 - 214 + i * 168, w: 158, bg: color, h: 42, fontSize: 15).interactable = n > 0 && n <= limit;
                }
            }
        }
    }
}
