using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Yapılacaklar: günün bütün işleri; yeri olana dokununca yol çizilir.
    internal sealed partial class Phone
    {
        internal void ShowTodos() { if (!IsOpen) Open(); TodoApp(); }

        void TodoApp()
        {
            TodoHud.Fresh();
            var all = TodoHud.Now;
            var c = App("Yapılacaklar", "C88A1E", Home, note: all.Count == 0 ? DayLine : $"{DayLine}  ·  {all.Count} {Lang.T("iş")}");
            if (all.Count == 0)
            {
                c.Line("Bugünlük işin yok. Sipariş alınca, satıcının hesabı birikince ya da motorcular gelince burada görünür.", 92, 18, soft);
            }
            bool joined = RichCity.Joined(S.Place);
            foreach (var t in all)
            {
                var todo = t;
                bool opens = t.Kind is TodoKind.NewOrders or TodoKind.Debt;
                var it = c.Card(92, card, !t.Placed && !opens ? null : () =>
                {
                    if (todo.Kind == TodoKind.NewOrders) { BuyersApp(); return; }
                    if (todo.Kind == TodoKind.Debt) { DebtPage(); return; }
                    if (!joined) { Snack("Buradan yol tarif edilmez.", true); return; }
                    CityMap.Aim(todo.Goal, todo.X, todo.Z);
                    Close();
                    Runner.Ui.Toast($"Yol çizildi: {todo.Goal}");
                });
                float w = c.Wide;
                ScreenKit.Plate(it, -w / 2 + 14, 0, 6, 64, ScreenKit.Hex(t.Color.ToString("X6")), 3);
                float text = t.Placed || opens ? w - 96 : w - 48, x = -w / 2 + 30 + text / 2;
                var title = ScreenKit.Txt(it, t.Title, x, 16, text, 30, 18, Color.white, TextAnchor.MiddleLeft, true);
                (title.resizeTextForBestFit, title.resizeTextMinSize, title.resizeTextMaxSize) = (true, 12, 18);
                var note = ScreenKit.Txt(it, t.Note, x, -16, text, 26, 15, t.Urgent ? red : soft, TextAnchor.MiddleLeft);
                (note.resizeTextForBestFit, note.resizeTextMinSize, note.resizeTextMaxSize) = (true, 11, 15);
                if (t.Placed || opens) ScreenKit.Txt(it, "›", w / 2 - 30, 0, 40, 44, 32, soft, heavy: true);
            }
            var foot = c.Card(66, new Color(1, 1, 1, .05f));
            ScreenKit.Txt(foot, "Ekranın solunda da göster  (L)", -46, 0, c.Wide - 130, 30, 16, Color.white, TextAnchor.MiddleLeft);
            bool on = TodoHud.On;
            ScreenKit.Btn(foot, c.Wide / 2 - 56, 0, 88, 42, on ? "Görünür" : "Gizli", on ? ScreenKit.Hex("2F9A4A") : new Color(1, 1, 1, .14f), () => { TodoHud.On = !on; TodoApp(); }, 16, 14);
        }
    }
}
