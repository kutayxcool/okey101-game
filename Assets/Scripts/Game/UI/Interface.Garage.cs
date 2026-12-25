using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Sanayinin garaj defteri: kendi motorların nerede, hangi hâlde; bedava getirtme ve atölyeye alma.
    public sealed partial class Interface
    {
        internal void GaragePage()
        {
            var s = CareerMode.State;
            var p = CareerPaper(900, 600, "Sanayi: garaj ve atölye", CloseCareerPage);
            CareerLine(p, "“Motorun nerede kaldıysa çırak çeker, buraya getirmesi bedava.”", 190, 20, 760, NotebookInk, FontStyle.Italic);
            for (int i = 0; i < CareerState.RideModels.Length; i++)
            {
                var m = CareerState.RideModels[i];
                var own = s.RideOf(i);
                var card = Surface(p, 14 + (i - 1) * 270, -52, 258, 400, "FFFFFF26", radius: 12, rimHex: "6B513866", gradient: .02f);
                var frame = Surface(card, 0, 118, 240, 142, "3A2716FF", radius: 8, rimHex: null, gradient: .06f);
                var pic = Rect(frame, 0, 0, 232, 134).gameObject.AddComponent<RawImage>();
                pic.texture = own == null ? MotorArt.Of(i) : MotorArt.Of(own);
                pic.uvRect = new UnityEngine.Rect(0, .065f, 1, .87f);
                pic.raycastTarget = false;
                if (own == null) pic.color = new Color(.32f, .30f, .30f, .75f);
                NoteLabel(card, m.Name, 0, 28, 25, 236, NotebookRed, 34, FontStyle.Bold);
                if (own == null)
                {
                    NoteLabel(card, "Sende yok", 0, -6, 18, 232, NotebookInk, 26, FontStyle.Italic);
                    NoteLabel(card, $"Veysel Usta'da {Cash(m.Price)}", 0, -34, 17, 236, NotebookDeep, 26);
                    continue;
                }
                bool here = CityWorks.Here(own);
                NoteLabel(card, here ? "Sanayide duruyor" : RichCity.NameAt(own.x, own.z) is { } road ? $"{road} üzerinde duruyor" : "Meydanda duruyor", 0, -4, 17, 236, here ? NotebookGreen : NotebookInk, 26, FontStyle.Bold);
                NoteLabel(card, $"Hasar %{Mathf.RoundToInt(own.wear)}  ·  Depo %{Mathf.RoundToInt(CareerState.Fuel(own))}", 0, -32, 17, 236, own.wear >= 40 ? NotebookRed : NotebookDeep, 26);
                Action(card, here ? "Burada" : "Buraya getir  bedava", -86, () =>
                {
                    if (!CityWorks.Current.Bring(own)) return;
                    GaragePage();
                    Toast($"{m.Name} garajda.");
                }, x: 0, w: 220, bg: Walnut, h: 42, fontSize: 17).interactable = !here;
                Action(card, "Atölyeye al", -140, () =>
                {
                    CloseCareerPage();
                    CityGarage.Open(own, careerRunner);
                }, x: 0, w: 220, bg: Pine, h: 46, fontSize: 19);
            }
            Action(p, "Kapat", -264, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }
    }
}
