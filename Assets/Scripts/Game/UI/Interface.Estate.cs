using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Perihan Hanım'ın dosyası: satılık üç ev ve devren satılık üç işyeri.
    public sealed partial class Interface
    {
        /// <summary>pick: 1–3 ev (HomeKind), 10–12 işyeri (10 + FirmKind); işaretlenerek açılır. sure: satışı bir kez daha sorulan ilan.</summary>
        internal void EstatePanel(int pick = -1, int sure = -1, bool firms = false)
        {
            var s = CareerMode.State;
            firms |= pick >= 10;
            const float High = 710, Top = High / 2;
            var p = CareerPaper(1140, High, "RichCity Emlak", CloseCareerPage);
            CareerLine(p, firms ? "“Müdürü de, ustası da kalıyor. Sen kasayı topla yeter.”" : s.Living == HomeKind.Flat ? "“Kapıları açık bıraktım, git gez. Beğenirsen anahtar bende.”" : "“Eviniz hayırlı olsun. Büyüğüne bakmak ister misiniz?”", Top - 108, 18, 760, NotebookInk, FontStyle.Italic);
            CareerLine(p, $"Cebinde {Cash(s.Money)}", Top - 141, 19, 760, NotebookGreen, FontStyle.Bold);
            for (int i = 0; i < 2; i++)
            {
                bool to = i == 1;
                Action(p, to ? "Devren işyerleri" : "Satılık evler", Top - 184, () => EstatePanel(-1, -1, to), x: 14 + (i - .5f) * 270, w: 256, bg: to == firms ? Crimson : Walnut, h: 38, fontSize: 17);
            }
            for (int i = 0; i < 3; i++)
            {
                int id = firms ? 10 + i : 1 + i;
                var card = Surface(p, 14 + (i - 1) * 356, -78, 344, 424, id == pick ? "FFF3CF66" : "FFFFFF26", radius: 12, rimHex: id == pick ? "A8231B99" : "6B513866", gradient: .02f);
                if (firms) Firm(card, (FirmKind)i, id); else Home(card, (HomeKind)(i + 1), id);
            }
            Action(p, "Kapat", 37 - Top, CloseCareerPage, x: 14, w: 180, bg: Crimson, h: 40, fontSize: 17);

            void Photo(Transform card, Texture2D shot, string name, string note)
            {
                var frame = Surface(card, 0, 140, 330, 130, "3A2716FF", radius: 8, rimHex: null, gradient: .06f);
                if (shot)
                {
                    var pic = Rect(frame, 0, 0, 322, 122).gameObject.AddComponent<RawImage>();
                    pic.texture = shot;
                    pic.uvRect = new UnityEngine.Rect(0, .15f, 1, .674f);
                    pic.raycastTarget = false;
                }
                NoteLabel(card, name, 0, 59, 25, 320, NotebookRed, 34, FontStyle.Bold);
                if (note != null) Wrapped(card, note, 11, 14, 52, NotebookInk, FontStyle.Italic);
            }
            void Wrapped(Transform card, string text, float y, int size, float h, string color, FontStyle style = FontStyle.Normal)
            {
                var t = NoteLabel(card, text, 0, y, size, 318, color, h, style);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.lineSpacing = .82f;
            }
            void Show(Transform card, RichCity.Place place)
            {
                var spot = RichCity.Spots[(int)place];
                Action(card, "Haritada göster", -132, () =>
                {
                    CityMap.Aim(spot.Name, spot.X, spot.Z);
                    CloseCareerPage();
                    Toast($"Yol çizildi: {spot.Name}");
                }, x: 0, w: 300, bg: Walnut, h: 38, fontSize: 16).interactable = RichCity.Joined(s.Place);
            }
            void Sell(Transform card, int id, long back, System.Action sell)
            {
                Action(card, sure == id ? $"Emin misin? {Cash(back)}" : $"Geri sat  {Cash(back)}", -183, () =>
                {
                    if (sure != id) { EstatePanel(id, id); return; }
                    sell();
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    EstatePanel(id);
                }, x: 0, w: 300, bg: sure == id ? Crimson : Walnut, h: 38, fontSize: 17);
            }

            void Home(Transform card, HomeKind k, int id)
            {
                var spec = CareerState.Homes[(int)k];
                Photo(card, EstateArt.Of(k, careerRunner), spec.Name, spec.Note);
                for (int j = 0; j < spec.Perks.Length; j++) NoteLabel(card, "· " + Lang.T(spec.Perks[j]), 0, -31 - j * 17, 14, 320, NotebookDeep, 20);
                if (!s.OwnsHome(k))
                {
                    bool can = s.Money >= spec.Price;
                    Show(card, spec.Spot);
                    Action(card, $"Satın al  {Cash(spec.Price)}", -180, () =>
                    {
                        if (!s.BuyHome(k, out var why)) { Toast(why); return; }
                        CityHomes.All[(int)k]?.Refresh();
                        careerRunner.MoneyChanged();
                        CareerMode.Save();
                        CloseCareerPage();
                        CityMap.Aim(spec.Name, RichCity.Spots[(int)spec.Spot].X, RichCity.Spots[(int)spec.Spot].Z);
                        Toast($"Hayırlı olsun! {spec.Name} artık senin. H tuşu seni oraya götürür, sabahları orada uyanırsın.");
                    }, x: 0, w: 300, bg: Pine, h: 42, fontSize: 17).interactable = can;
                    return;
                }
                bool here = s.Living == k;
                Action(card, here ? "Burada oturuyorsun" : "Buraya taşın", -132, () =>
                {
                    if (!s.MoveTo(k)) return;
                    CareerMode.Save();
                    EstatePanel(id);
                    Toast($"{spec.Name} artık evin.");
                }, x: 0, w: 300, bg: Pine, h: 38, fontSize: 16).interactable = !here;
                Sell(card, id, CareerState.Resale(k), () => { s.SellHome(k); CityHomes.All[(int)k]?.Refresh(); });
            }

            void Firm(Transform card, FirmKind k, int id)
            {
                var spec = CareerState.Firms[(int)k];
                var f = s.FirmOf(k);
                Photo(card, EstateArt.Of(k, careerRunner), spec.Name, f == null ? spec.Note : null);
                if (f == null)
                {
                    NoteLabel(card, string.Format(Lang.T("Günde yaklaşık {0}"), Cash(spec.Daily)), 0, -30, 18, 320, NotebookGreen, 26, FontStyle.Bold);
                    Wrapped(card, spec.Perk, -58, 15, 34, NotebookDeep);
                    NoteLabel(card, string.Format(Lang.T("Müdürü: {0}"), spec.Manager), 0, -90, 15, 320, NotebookInk, 22);
                    bool can = s.Money >= spec.Price;
                    Show(card, spec.Spot);
                    Action(card, $"Satın al  {Cash(spec.Price)}", -180, () =>
                    {
                        if (!s.BuyFirm(k, out var why)) { Toast(why); return; }
                        CityEstate.Current?.Till(k)?.Refresh();
                        careerRunner.MoneyChanged();
                        CareerMode.Save();
                        EstatePanel(id);
                        Toast($"{spec.Name} artık senin. Kasa {spec.Manager}'in yanında, her sabah dolar.");
                    }, x: 0, w: 300, bg: Pine, h: 42, fontSize: 17).interactable = can;
                    return;
                }
                NoteLabel(card, string.Format(Lang.T("Kasada {0}"), Cash(f.till)), 0, 20, 24, 320, NotebookGreen, 32, FontStyle.Bold);
                NoteLabel(card, f.last > 0 ? string.Format(Lang.T("Dün {0}  ·  günde {1}"), Cash(f.last), Cash(CareerState.DailyOf(k, f.level))) : string.Format(Lang.T("Günde yaklaşık {0}"), Cash(CareerState.DailyOf(k, f.level))), 0, -14, 16, 320, NotebookDeep, 20);
                string wrong = CareerState.TroubleOf(f);
                if (wrong != null) Wrapped(card, wrong, -54, 15, 34, NotebookRed, FontStyle.Bold);
                else Wrapped(card, spec.Perk, -54, 15, 34, NotebookInk);
                // Arıza varsa önce o; yoksa kasa ve büyütme.
                if (wrong != null)
                {
                    int fix = CareerState.FixPrice(f);
                    Action(card, $"Arızayı gidert  {Cash(fix)}", -104, () => { if (s.FixFirm(f)) Done("Usta yola çıktı, arıza bugün biter."); }, x: 0, w: 300, bg: Crimson, h: 34, fontSize: 15).interactable = s.Money >= fix;
                }
                else
                {
                    var till = Action(card, "Kasayı getirt  (%10 komisyon)", -104, () => { long got = s.CollectTill(f, true); if (got > 0) Done($"Kasadan {Cash(got)} geldi."); }, x: 0, w: 300, bg: Pine, h: 34, fontSize: 15);
                    till.interactable = f.till > 0;
                }
                bool most = f.level >= spec.Upgrades.Length;
                var grow = Action(card, most ? "Bundan büyüğü yok" : $"{Lang.T(spec.Upgrades[f.level])}  {Cash(CareerState.UpgradePrice(f))}", -143, () => { int was = f.level; if (s.UpgradeFirm(f)) Done($"{spec.Upgrades[was]} hazır. Günlük kazanç arttı."); }, x: 0, w: 300, bg: Walnut, h: 34, fontSize: 14);
                grow.interactable = !most && s.Money >= CareerState.UpgradePrice(f);
                Sell(card, id, CareerState.Resale(f) + f.till, () => { s.SellFirm(f); CityEstate.Current?.Till(k)?.Refresh(); });

                void Done(string text)
                {
                    CityEstate.Current?.Till(k)?.Refresh();
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    EstatePanel(id);
                    Toast(text);
                }
            }
        }
    }
}
