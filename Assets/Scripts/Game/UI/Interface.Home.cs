using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Evdeki katalog: resimli sayfalar, fiyat, teslim süresi ve telefonla sipariş.
    public sealed partial class Interface
    {
        static readonly (string name, GoodsKind[] kinds)[] CatalogPages =
        {
            ("Tamirat", new[] { GoodsKind.Repair }), ("Mobilya", new[] { GoodsKind.Furniture }), ("Elektronik", new[] { GoodsKind.Electronics }),
            ("Giyim", new[] { GoodsKind.Wear }), ("Araba ve Hayvan", new[] { GoodsKind.Car, GoodsKind.Pet })
        };

        internal void CareerCatalog(int page)
        {
            var s = CareerMode.State;
            var p = CareerPaper(920, 690, "Ev Kataloğu", CloseCareerPage);
            for (int i = 0; i < CatalogPages.Length; i++)
            {
                int to = i;
                Action(p, CatalogPages[i].name, 226, () => { if (to != page) CareerCatalog(to); }, x: -318 + i * 164, w: 156, bg: i == page ? Pine : "6B5138", h: 36, fontSize: 16);
            }
            float y = 142;
            for (int id = 0; id < CareerGoods.All.Length; id++)
            {
                var item = CareerGoods.All[id];
                if (System.Array.IndexOf(CatalogPages[page].kinds, item.Kind) < 0) continue;
                var frame = Surface(p, -338, y, 150, 100, "E9DFC6", radius: 6, rimHex: "8A6A4455", gradient: 0f);
                var art = Resources.Load<Texture2D>($"Katalog/{id:00}");
                if (art)
                {
                    var picture = Rect(frame, 0, 0, 142, 92).gameObject.AddComponent<RawImage>();
                    picture.texture = art;
                    picture.raycastTarget = false;
                }
                NoteLabel(p, item.Name, -22, y + 28, 25, 440, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                CareerLine(p, item.Note, y - 1, 19, 440, NotebookMuted, align: TextAnchor.MiddleLeft, x: -22);
                CareerLine(p, (item.Fame > 0 ? $"Her sabah +{item.Fame} ün   ·   " : "") + $"{CareerTime(CareerState.DeliveryMinutes(id))} sürer", y - 29, 18, 440, NotebookGreen, align: TextAnchor.MiddleLeft, x: -22);
                bool own = s.Owns(id), can = s.CanOrder(id, out var why);
                NoteLabel(p, own ? "Sende var" : Cash(s.PriceOfGoods(id)), 306, y + 24, 25, 200, own ? NotebookGreen : s.Money >= s.PriceOfGoods(id) ? NotebookDeep : NotebookRed, 34, FontStyle.Bold);
                if (!own)
                {
                    int which = id;
                    Action(p, "Sipariş Et", y - 18, () =>
                    {
                        if (!CareerMode.State.CanOrder(which, out var no)) { CatalogNote(no); return; }
                        CloseCareerPage();
                        careerRunner.Deliver(which);
                    }, x: 306, w: 150, bg: can ? Pine : "7D7468", h: 40, fontSize: 17);
                }
                NoteRule(p, y - 56, 800, "A8231B33");
                y -= 114;
            }
            catalogNote = CareerLine(p, $"Cebinde {Cash(s.Money)}   ·   Saat {s.Clock}   ·   Sipariş 22:00'ye kadar", -286, 18, 470, NotebookDeep, FontStyle.Bold, TextAnchor.MiddleLeft, -170);
            Action(p, "Evi Düzenle", -286, () => { CloseCareerPage(); careerRunner.Home.Decorate(); }, x: 152, w: 148, bg: Pine, h: 40, fontSize: 17);
            Action(p, "Kapat", -286, CloseCareerPage, x: 306, w: 150, bg: Crimson, h: 40, fontSize: 17);
        }

        Text catalogNote;
        void CatalogNote(string text)
        {
            if (!catalogNote) return;
            catalogNote.text = text;
            catalogNote.color = ColorOf(NotebookRed);
        }
    }
}
