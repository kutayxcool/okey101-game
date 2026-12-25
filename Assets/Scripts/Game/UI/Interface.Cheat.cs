using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Hile sayfası: kariyerde Ctrl + Shift + H ile açılır, cebe para ve hesaba ün ekler.
    public sealed partial class Interface
    {
        static readonly (string label, long money)[] cheatMoney = { ("+10 bin", 10000), ("+100 bin", 100000), ("+1 milyon", 1000000), ("+10 milyon", 10000000) };
        static readonly int[] cheatFame = { 50, 100, 500, 1500 };
        bool careerCheat;

        internal void ToggleCareerCheat()
        {
            if (careerCheat) CloseCareerPage();
            else if (!HouseHud.Paused) CareerCheat();
        }

        void CareerCheat()
        {
            var s = CareerMode.State;
            var p = CareerPaper(660, 500, "Hile Defteri", CloseCareerPage);
            careerCheat = true;
            var money = CareerRow(p, 112, "Cebindeki para", "", NotebookGreen, 540);
            var fame = CareerRow(p, -4, "Ün", "", NotebookDeep, 540);
            void Paint()
            {
                money.text = Cash(s.Money);
                fame.text = $"{s.TitleName}, {s.Fame:N0}";
            }
            void Add(long cash, int points)
            {
                s.Cheat(cash, points);
                careerRunner.MoneyChanged();
                ScreenSound.Play("para", .7f);
                Paint();
            }
            for (int i = 0; i < 4; i++)
            {
                var (label, cash) = cheatMoney[i];
                int points = cheatFame[i];
                float x = 26 + (i - 1.5f) * 138;
                Action(p, label, 62, () => Add(cash, 0), x: x, w: 128, bg: Pine, h: 44, fontSize: 17);
                Action(p, $"+{points:N0} ün", -54, () => Add(0, points), x: x, w: 128, bg: Pine, h: 44, fontSize: 17);
            }
            CareerLine(p, "Hile kullanılan kariyerin puanı en iyi puana yazılmaz.", -112, 19, 540, NotebookMuted, x: 26);
            Action(p, "Kapat", -170, CloseCareerPage, x: 26, w: 180, bg: Crimson, h: 42, fontSize: 17);
            Paint();
        }
    }
}
