using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Sanayinin garaj defteri: kendi araçların nerede, hangi hâlde; bedava getirtme ve atölyeye alma.
    public sealed partial class Interface
    {
        internal void GaragePage(int page = 0)
        {
            const int Each = 3;
            var s = CareerMode.State;
            // Önce kendininkiler; üçten azsa kalan yer satılıklarla dolar.
            var list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < CareerState.RideModels.Length; i++) if (s.RideOf(i) != null) list.Add(i);
            for (int i = 0; i < CareerState.RideModels.Length && list.Count < Each; i++) if (s.RideOf(i) == null) list.Add(i);
            int pages = (list.Count + Each - 1) / Each, first = Mathf.Clamp(page, 0, pages - 1) * Each, count = Mathf.Min(Each, list.Count - first);
            var p = CareerPaper(900, 600, "Sanayi: garaj ve atölye", CloseCareerPage);
            CareerLine(p, "“Aracın nerede kaldıysa çırak çeker, buraya getirmesi bedava.”", 190, 20, 760, NotebookInk, FontStyle.Italic);
            for (int i = 0; i < count; i++)
            {
                int model = list[first + i];
                var m = CareerState.RideModels[model];
                var own = s.RideOf(model);
                var card = Surface(p, 14 + (i - (count - 1) / 2f) * 270, -52, 258, 400, "FFFFFF26", radius: 12, rimHex: "6B513866", gradient: .02f);
                var frame = Surface(card, 0, 118, 240, 142, "3A2716FF", radius: 8, rimHex: null, gradient: .06f);
                var pic = Rect(frame, 0, 0, 232, 134).gameObject.AddComponent<RawImage>();
                pic.texture = own == null ? MotorArt.Of(model) : MotorArt.Of(own);
                pic.uvRect = new UnityEngine.Rect(0, .065f, 1, .87f);
                pic.raycastTarget = false;
                if (own == null) pic.color = new Color(.32f, .30f, .30f, .75f);
                NoteLabel(card, m.Name, 0, 28, 25, 236, NotebookRed, 34, FontStyle.Bold);
                if (own == null)
                {
                    NoteLabel(card, "Sende yok", 0, -6, 18, 232, NotebookInk, 26, FontStyle.Italic);
                    NoteLabel(card, m.Lux ? $"Altın Galeri'de {Cash(m.Price)}" : $"Veysel Usta'da {Cash(m.Price)}", 0, -34, 17, 236, NotebookDeep, 26);
                    continue;
                }
                bool here = CityWorks.Here(own);
                NoteLabel(card, here ? "Sanayide duruyor" : RichCity.NameAt(own.x, own.z) is { } road ? $"{road} üzerinde duruyor" : "Meydanda duruyor", 0, -4, 17, 236, here ? NotebookGreen : NotebookInk, 26, FontStyle.Bold);
                NoteLabel(card, RideState(own), 0, -32, 17, 236, own.wear >= 40 ? NotebookRed : NotebookDeep, 26);
                Action(card, here ? "Burada" : "Buraya getir  bedava", -86, () =>
                {
                    if (!CityWorks.Current.Bring(own)) return;
                    GaragePage(page);
                    Toast($"{m.Name} garajda.");
                }, x: 0, w: 220, bg: Walnut, h: 42, fontSize: 17).interactable = !here;
                Action(card, "Atölyeye al", -140, () =>
                {
                    CloseCareerPage();
                    CityGarage.Open(own, careerRunner);
                }, x: 0, w: 220, bg: Pine, h: 46, fontSize: 19);
            }
            Action(p, "Kapat", -264, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);
            if (pages < 2) return;
            Action(p, "Önceki", -264, () => GaragePage(page - 1), x: -196, w: 180, bg: Walnut, h: 40, fontSize: 17).interactable = page > 0;
            Action(p, "Sonraki", -264, () => GaragePage(page + 1), x: 224, w: 180, bg: Walnut, h: 40, fontSize: 17).interactable = page < pages - 1;
        }
    }
}
