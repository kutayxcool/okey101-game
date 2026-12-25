using System.Linq;
using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    // Söz panelinin (T) altındaki ısmarlama şeridi: kime, ne.
    public sealed partial class Interface
    {
        int treatTo = -1; // -1: bütün masa

        void BuildTreatStrip(Transform wheel, float wheelHeight)
        {
            var strip = Rect(wheel, 0, -wheelHeight / 2 - 72, 760, 124);
            strip.name = "Ismarla";
            strip.gameObject.AddComponent<TreatStrip>().Begin(this);
        }

        void FillTreatStrip(Transform strip)
        {
            foreach (Transform old in strip) Object.Destroy(old.gameObject);
            var v = app.View;
            if (v?.chairs == null || CareerMode.AtTable) return;
            var guests = Enumerable.Range(0, v.chairs.Length).Where(s => s != v.me && app.SeatTaken(s)).ToArray();
            if (guests.Length == 0) return;
            if (treatTo >= 0 && !guests.Contains(treatTo)) treatTo = -1;
            Surface(strip, 0, 0, 760, 124, "0C100EE6", radius: 14, rimHex: HudRim, gradient: .04f);
            var title = Label(strip, "ISMARLA", -318, 34, 13, 96, HudAccent, 26, FontStyle.Bold);
            title.alignment = TextAnchor.MiddleLeft;
            // Kime: herkes ya da tek kişi. Kalabalık masada düğmeler daralır.
            int count = guests.Length + (guests.Length > 1 ? 1 : 0);
            float width = Mathf.Min(150, 620f / count - 8);
            float x = -258 + width / 2;
            void Who(string name, int seat)
            {
                bool on = treatTo == seat || guests.Length == 1;
                Action(strip, name, 34, () => { treatTo = seat; FillTreatStrip(strip); }, x, width, on ? Pine : "1B221FF0", h: 34, accentHex: on ? "7CE6B8" : null, fontSize: 12);
                x += width + 8;
            }
            if (guests.Length > 1) Who("Bütün masa", -1);
            foreach (int s in guests) Who(v.chairs[s].name, s);
            int to = guests.Length == 1 ? guests[0] : treatTo;
            int people = to < 0 ? guests.Length : 1;
            for (int i = 0; i < Treats.All.Length; i++)
            {
                int item = i;
                var t = Treats.All[i];
                Action(strip, $"{t.Name}  ·  {CasinoHost.Money(t.Price * people)}", -22, () => app.OrderTreat(item, to, t.Price * people), -276 + i * 184, 174, "3A2A18F0", h: 44, accentHex: SoftGold, fontSize: 14);
            }
        }

        sealed class TreatStrip : MonoBehaviour
        {
            Interface ui;
            internal void Begin(Interface owner) => ui = owner;
            void OnEnable() { if (ui != null) ui.FillTreatStrip(transform); }
        }
    }
}
