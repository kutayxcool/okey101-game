using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Üretim yerleri, zula, mal çantası, usta ve alt sıradaki gözler. Kurallar CareerState.Works.cs'tedir.
    public sealed partial class Interface
    {
        // ---------- Satılık yer ----------

        internal void SitePage(CraftPlace place)
        {
            var s = CareerMode.State;
            var site = CareerState.CraftSites[(int)place];
            bool open = s.SiteOpen(place), mine = s.HasSite(place);
            var p = CareerPaper(720, 520, site.Name, CloseCareerPage);
            CareerLine(p, site.Line, 142, 20, 600, NotebookInk, FontStyle.Italic, x: 0);
            void Row(float y, string name, string text)
            {
                NoteLabel(p, name, -150, y, 19, 260, NotebookRed, 30, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, text, 130, y, 20, 320, NotebookDeep, 30, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteRule(p, y - 19, 560, "A8231B22");
            }
            Row(88, "Bir partiden", $"{site.Packs} paket  ·  evde {CareerState.CraftSites[0].Packs}");
            Row(46, "Zulaya kattığı yer", $"+{site.Room} paket");
            Row(4, "Gereken ün", $"{site.Fame}  ·  sende {s.Data.fame}");
            Row(-38, "Fiyatı", Cash(site.Price));
            Fit(NoteLabel(p, place == CraftPlace.Works ? "Ustası da kalıyor: her sabah seçtiğin tariften iki parti pişirir." : "Malzeme aynı, çıkan mal daha çok. Zula bütün yerlerinde ortaktır.", 0, -86, 17, 600, NotebookMuted, 50, FontStyle.Italic));
            if (mine) { Action(p, "Kapat", -196, CloseCareerPage, x: 0, w: 220, bg: Crimson, h: 46, fontSize: 18); return; }
            Action(p, open ? $"Satın al  ·  {Cash(site.Price)}" : $"Ün {site.Fame} gerekiyor", -150, () =>
            {
                if (!s.BuySite(place)) { Toast("Paran yetmiyor."); return; }
                ScreenSound.Play("kasa", .9f);
                careerRunner.MoneyChanged();
                CareerMode.Save();
                CraftPlaces.All[(int)place]?.Refresh();
                CloseCareerPage();
                Toast($"{site.Name} artık senin. Ocağın başına geç!");
            }, x: 0, w: 320, bg: Pine, h: 50, fontSize: 20).interactable = open && s.Money >= site.Price;
            Action(p, "Şimdi değil", -208, CloseCareerPage, x: 0, w: 220, bg: Walnut, h: 42, fontSize: 17);
        }

        // ---------- Zula ve çanta ----------

        int stashFrom, bagFrom;

        /// <summary>Solda zula, sağda çanta: mal ikisi arasında taşınır. Müşteriye yalnız çantadan verilir.</summary>
        internal void StashPage(Action back)
        {
            var s = CareerMode.State;
            var p = CareerPaper(1180, 690, "Zula ve Çanta", back ?? CloseCareerPage);
            void Again() { CareerMode.Save(); StashPage(back); }
            (stashFrom, bagFrom) = (PackPage(stashFrom, s.Stock), PackPage(bagFrom, s.Carry));
            NoteLabel(p, $"Zula  ·  {s.StockCount} / {s.StashRoom}", -288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            NoteLabel(p, $"{CareerState.Satchels[s.Satchel].Name}  ·  {s.CarryCount} / {s.CarryRoom}", 288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            PackRows(p, s.Stock, -288, stashFrom, "Zula boş. Ocağın başına geç.", s.PackPrice, null, false, (id, grade, n) => { s.Load(id, grade, n); Again(); }, s.CarryCount < s.CarryRoom, to => { stashFrom = to; StashPage(back); });
            PackRows(p, s.Carry, 288, bagFrom, "Çantan boş. Soldan mal al.", s.PackPrice, TastePack, true, (id, grade, n) => { s.Unload(id, grade, n); Again(); }, s.StockCount < s.StashRoom, to => { bagFrom = to; StashPage(back); });
            int next = s.Satchel + 1;
            if (next < CareerState.Satchels.Length)
            {
                var b = CareerState.Satchels[next];
                Action(p, $"{b.Name}  ·  {b.Room} paketlik  ·  {Cash(b.Price)}", -286, () =>
                {
                    if (!s.BuySatchel()) return;
                    ScreenSound.Play("para", .7f);
                    careerRunner.MoneyChanged();
                    Again();
                }, x: 330, w: 420, bg: Teal, h: 40, fontSize: 16).interactable = s.Money >= b.Price;
            }
            Action(p, "Paketle", -286, () => PackingPage(() => StashPage(back)), x: -330, w: 200, bg: Pine, h: 40, fontSize: 16);
            Action(p, back == null ? "Kapat" : "Geri", -286, () => { if (back != null) back(); else CloseCareerPage(); }, x: 0, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }

        const int PackLines = 6;
        static int PackPage(int from, IReadOnlyList<Packs> list) => Mathf.Clamp(from, 0, Mathf.Max(0, (list.Count - 1) / PackLines * PackLines));

        // Mal listesinin bir sütunu: her sırada adı, hâlleri, tanesi ve karşı tarafa geçiren iki tuş. left: tuşlar sola gönderir.
        void PackRows(Transform p, IReadOnlyList<Packs> list, float x, int from, string empty, Func<Packs, int> price, Action<int, int> taste, bool left, Action<int, int, int> move, bool room, Action<int> turn)
        {
            var s = CareerMode.State;
            if (list.Count == 0) NoteLabel(p, empty, x, 120, 18, 480, NotebookMuted, 40, FontStyle.Italic);
            for (int i = 0; i < PackLines && from + i < list.Count; i++)
            {
                var o = list[from + i];
                var r = s.RecipeBook[o.recipe];
                int id = o.recipe, grade = o.grade, all = o.count;
                var row = Surface(p, x, 156 - i * 66, 556, 60, "FFFDF2A8", radius: 11, rimHex: "8A6A4044", gradient: .03f);
                Surface(row, -268, 0, 9, 46, BrewHues[r.brew] + "FF", radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(row, $"{s.PackName(o.recipe)}  ×{o.count}", -128, 13, 18, 260, r.hot ? NotebookRed : NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft), 12);
                Fit(NoteLabel(row, $"{Lang.T(CareerState.GradeNames[grade])}  ·  {Cash(price(o))}", taste != null ? 62 : 96, 13, 14, taste != null ? 118 : 176, GradeHues[grade], 22, FontStyle.Bold, TextAnchor.MiddleLeft), 10);
                TripChips(row, r.trips, -64, -14, 390, 0, 0, true);
                if (taste != null) Action(row, "Dene", 0, () => taste(id, grade), x: 158, w: 62, bg: Pine, h: 34, fontSize: 14);
                Action(row, left ? "‹" : "›", 0, () => move(id, grade, 1), x: 211, w: 36, bg: Walnut, h: 34, fontSize: 18).interactable = room;
                Action(row, left ? "«" : "»", 0, () => move(id, grade, all), x: 252, w: 36, bg: left ? Teal : Pine, h: 34, fontSize: 18).interactable = room;
            }
            if (list.Count <= PackLines) return;
            Action(p, "↑", -232, () => turn(from - PackLines), x: x - 34, w: 56, bg: Walnut, h: 34, fontSize: 18).interactable = from > 0;
            Action(p, "↓", -232, () => turn(from + PackLines), x: x + 34, w: 56, bg: Walnut, h: 34, fontSize: 18).interactable = from + PackLines < list.Count;
        }

        // ---------- Usta ----------

        int foremanFrom;

        /// <summary>İmalathanenin ustası: seçilen tariften her sabah iki parti pişirir.</summary>
        internal void ForemanPage()
        {
            var s = CareerMode.State;
            const int Rows = 5;
            var book = s.RecipeBook;
            var ids = new List<int>();
            for (int i = 0; i < book.Count; i++) if (s.ForemanCan(i)) ids.Add(i);
            foremanFrom = Mathf.Clamp(foremanFrom, 0, Mathf.Max(0, (ids.Count - 1) / Rows * Rows));
            var p = CareerPaper(1000, 620, "Usta Cevher", CloseCareerPage);
            int now = s.ForemanRecipe;
            CareerLine(p, now < 0 ? "“Söyle, neyi pişireyim? Yevmiyem 250, malzeme senden.”" : $"“Her sabah iki parti {book[now].name}. Zulaya ben koyarım.”", 178, 19, 860, NotebookInk, FontStyle.Italic, x: 0);
            string state = s.ForemanStop ?? (s.ForemanMade > 0 ? $"Bu sabah {s.ForemanMade} paket çıktı." : "Kalitesi hep iyidir; daha iyisini kendin yaparsın.");
            CareerLine(p, state, 146, 17, 860, s.ForemanStop != null ? NotebookRed : NotebookGreen, FontStyle.Bold, x: 0);
            for (int i = 0; i < Rows && foremanFrom + i < ids.Count; i++)
            {
                int id = ids[foremanFrom + i];
                var r = book[id];
                var row = Surface(p, 0, 92 - i * 66, 900, 60, id == now ? "FFF6D8FF" : "FFFDF2A8", radius: 11, rimHex: id == now ? "B8893EFF" : "8A6A4044", gradient: .03f);
                Surface(row, -440, 0, 9, 46, BrewHues[r.brew] + "FF", radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(row, r.name, -286, 0, 19, 280, NotebookDeep, 28, FontStyle.Bold, TextAnchor.MiddleLeft), 12);
                TripChips(row, r.trips, 50, 0, 380, 0, 0, true);
                NoteLabel(row, $"parti {Cash(s.ForemanCost(id))}", 296, 0, 16, 110, NotebookMuted, 26, FontStyle.Bold);
                Action(row, id == now ? "Bırak" : "Pişir", 0, () => { s.SetForeman(id == now ? -1 : id); CareerMode.Save(); ForemanPage(); }, x: 398, w: 84, bg: id == now ? Walnut : Pine, h: 36, fontSize: 15);
            }
            if (ids.Count == 0) NoteLabel(p, "Henüz bir tarifin yok. Önce kendin pişir.", 0, 40, 19, 700, NotebookMuted, 40, FontStyle.Italic);
            if (ids.Count > Rows)
            {
                Action(p, "↑", -250, () => { foremanFrom -= Rows; ForemanPage(); }, x: -330, w: 60, bg: Walnut, h: 38, fontSize: 18).interactable = foremanFrom > 0;
                Action(p, "↓", -250, () => { foremanFrom += Rows; ForemanPage(); }, x: -260, w: 60, bg: Walnut, h: 38, fontSize: 18).interactable = foremanFrom + Rows < ids.Count;
            }
            Action(p, "Kapat", -250, CloseCareerPage, x: 0, w: 200, bg: Crimson, h: 42, fontSize: 18);
        }

        // ---------- Alt sıradaki gözler ----------

        const int PouchCells = 6;
        RectTransform pouch, pouchName;
        long pouchKey = -1;
        int pouchPick = -1;
        float pouchTold;

        /// <summary>Seçili gözdeki mal; yoksa null.</summary>
        internal Packs InHand { get { var c = CareerMode.State.Carry; return pouchPick >= 0 && pouchPick < c.Count ? c[pouchPick] : null; } }

        /// <summary>Gözler şu an ekranda mı? Tur ve denemeler için.</summary>
        internal string PouchState => !pouch ? $"yok: kart {(careerCard && careerCard.gameObject.activeSelf)}, sayfa {(bool)careerPage}, telefon {careerRunner.Phone.IsOpen}, dur {HouseHud.Paused}, binek {CityRides.Riding != null}, iş {careerRunner.AtWork}" : pouch.gameObject.activeSelf ? $"açık {pouch.childCount}" : "kapalı";
        internal void PouchHold(int cell) { pouchPick = cell; pouchKey = -1; }

        /// <summary>Çantadaki mal ekranın altında altı gözde durur: rakam seçer, X seçileni tattırır.</summary>
        internal void PouchBar()
        {
            var s = CareerMode.State;
            bool on = careerCard && careerCard.gameObject.activeSelf && !careerPage && !careerRunner.Phone.IsOpen && s.CarryCount > 0 && !HouseHud.Paused && CityRides.Riding == null && !careerRunner.AtWork && !CityFight.On;
            if (pouch && pouch.gameObject.activeSelf != on) pouch.gameObject.SetActive(on);
            HouseHud.OverCells(on);
            if (!on) return;
            var carry = s.Carry;
            if (pouchPick >= Mathf.Min(PouchCells, carry.Count)) pouchPick = -1;
            var keys = Keyboard.current;
            if (keys != null && !Typing && !HouseHud.Frozen)
            {
                for (int i = 0; i < PouchCells && i < carry.Count; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame) { pouchPick = pouchPick == i ? -1 : i; pouchTold = Time.unscaledTime; ScreenSound.Play("klik", .4f); }
                if (keys.xKey.wasPressedThisFrame && InHand is { } it) { TastePack(it.recipe, it.grade); pouchKey = -1; return; }
            }
            long key = pouchPick + 2;
            foreach (var o in carry) key = key * 131 + o.recipe * 41 + o.grade * 7 + o.count;
            if (!pouch)
            {
                pouch = Rect(careerRoot, 0, 0, 10, 10);
                pouch.name = "Mal gözleri";
                pouch.anchorMin = pouch.anchorMax = pouch.pivot = new Vector2(.5f, 0);
                pouch.anchoredPosition = new Vector2(0, 8);
                pouch.SetAsFirstSibling();
                pouchKey = -1;
            }
            pouch.localScale = Vector3.one * GraphicsLook.HudScale;
            if (key == pouchKey) return;
            pouchKey = key;
            for (int i = pouch.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(pouch.GetChild(i).gameObject);
            const float Side = 38, Step = 43;
            int cells = Mathf.Min(PouchCells, Mathf.Max(3, carry.Count));
            for (int i = 0; i < cells; i++)
            {
                bool held = i == pouchPick;
                var cell = Surface(pouch, (i - (cells - 1) / 2f) * Step, Side / 2 + (held ? 4 : 0), Side, Side, "0A0E0C96", radius: 8, rimHex: held ? "FFC44AFF" : HudRim, gradient: .05f);
                cell.GetComponent<Image>().raycastTarget = false;
                if (i < carry.Count)
                {
                    var o = carry[i];
                    int brew = s.RecipeBook[o.recipe].brew;
                    // Kâğıda sarılı, iplikle bağlı paket.
                    // Kaçak malın ipi kırmızıdır.
                    string cord = s.IsHot(o.recipe) ? "E03A2AFF" : "F0E0B0FF";
                    var pack = Surface(cell, 0, -1, 23, 20, BrewHues[brew] + "FF", radius: 5, rimHex: "00000055", gradient: .25f);
                    Surface(pack, 0, 0, 23, 2, cord, radius: 0, rimHex: null, gradient: 0);
                    Surface(pack, 0, 0, 2, 20, cord, radius: 0, rimHex: null, gradient: 0);
                    if (o.grade >= 2) Surface(pack, 0, 0, 7, 7, o.grade == 3 ? "FFC83AFF" : "D0D8E0FF", radius: 5, rimHex: "00000055", gradient: .2f);
                    Label(cell, o.count.ToString(), 11, -12, 11, 20, Cream, 14, FontStyle.Bold);
                }
                Label(cell, (i + 1).ToString(), -13, 13, 8, 12, HudMuted, 14, FontStyle.Bold);
            }
            if (InHand is { } hand)
            {
                var r = s.RecipeBook[hand.recipe];
                string text = $"{s.PackName(hand.recipe)}  ·  {Lang.T(CareerState.GradeNames[hand.grade])}  ·  {Cash(s.PackPrice(hand))}   [X] {Lang.T("tadına bak")}";
                float w = 28 + text.Length * 6.2f;
                var tag = Surface(pouch, cells * Step / 2 + 12 + w / 2, Side / 2, w, 24, "0A0E0C96", radius: 8, rimHex: "FFFFFF14", gradient: .03f);
                Label(tag, text, 0, 0, 12, w - 12, Cream, 22, FontStyle.Bold);
            }
        }
    }
}
