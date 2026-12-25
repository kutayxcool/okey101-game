using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Sahaf Münir'in sayfası: her satırda kitabın kapağı, adı, etkisi ve fiyatı; okunan kitabın yerinde damga durur.
    public sealed partial class Interface
    {
        internal void BookPage()
        {
            var s = CareerMode.State;
            var all = CareerState.Books;
            const float High = 690, Top = High / 2, Row = 92;
            var p = CareerPaper(860, High, "Sahaf Münir", CloseCareerPage);
            CareerLine(p, s.BooksRead == all.Length ? "“Hepsini okudun. Artık sen anlat, ben dinleyeyim.”" : "“Kitap bir kez okunur, izi ömür boyu kalır.”", Top - 104, 20, 740, NotebookInk, FontStyle.Italic);
            for (int i = 0; i < all.Length; i++)
            {
                int n = i;
                var b = all[i];
                float y = Top - 172 - i * Row;
                bool read = s.HasBook(i);
                // Kapak: cilt, sırt, altın çerçeve ve etiket.
                var cover = Surface(p, -330, y, 56, 76, b.Color.ToString("X6") + "FF", radius: 5, rimHex: "00000055", gradient: .12f);
                Surface(cover, -23, 0, 8, 74, "00000040", radius: 2, rimHex: "00000000", gradient: 0);
                Surface(cover, 4, 14, 34, 22, "F2E2B0FF", radius: 3, rimHex: "8A6A20FF", gradient: 0);
                Surface(cover, 4, -22, 26, 3, "F2D890FF", radius: 1, rimHex: "00000000", gradient: 0);
                var name = NoteLabel(p, b.Name, -50, y + 15, 24, 470, NotebookDeep, 32, FontStyle.Bold);
                name.alignment = TextAnchor.MiddleLeft;
                var what = NoteLabel(p, b.Effect, -50, y - 15, 17, 470, NotebookInk, 26);
                what.alignment = TextAnchor.MiddleLeft;
                if (read) { NoteLabel(p, "Okundu", 290, y, 21, 150, NotebookGreen, 30, FontStyle.Bold); continue; }
                Action(p, Cash(b.Price), y, () =>
                {
                    if (!s.BuyBook(n)) return;
                    ScreenSound.Play("para", .7f);
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    Toast($"Kitap okundu: {Lang.T(b.Name)}. {Lang.T(b.Effect)}.");
                    BookPage();
                }, x: 290, w: 150, bg: Pine, h: 46, fontSize: 18).interactable = s.Money >= b.Price;
            }
            Action(p, "Kapat", 36 - Top, CloseCareerPage, x: 14, w: 220, bg: Walnut, h: 46, fontSize: 18);
        }
    }
}
