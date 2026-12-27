using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Saksıların sayfaları: tohum dolabı, tek saksının hâli, bahçe defteri, paketleme ve el işi sürerken alttaki yönerge.
    public sealed partial class Interface
    {
        /// <summary>Oyun dakikasını kısa söyler: "5 sa 20 dk".</summary>
        internal static string GrowTime(int minutes) => minutes >= 60 ? $"{minutes / 60} {Lang.T("sa")} {minutes % 60} {Lang.T("dk")}" : $"{minutes} {Lang.T("dk")}";

        static readonly string[] thirsts = { "az su ister", "orta su ister", "çok su ister" };
        static string Thirst(PlantInfo a) => thirsts[a.Thirst < 25 ? 0 : a.Thirst < 50 ? 1 : 2];
        static string Yields(Plant plant)
        {
            var (leaf, index) = CareerState.GoodsOf(plant);
            return leaf ? Lang.T(CareerState.BrewLeaves[index]) : $"{Lang.T(CareerState.Extras[index].Name)}  ·  {Lang.T("katkı")}";
        }

        void Bought(bool ok)
        {
            if (!ok) return;
            ScreenSound.Play("para", .5f);
            careerRunner.MoneyChanged();
            CareerMode.Save();
        }

        // ---------- Tohum ----------

        /// <summary>Boş saksıya ne ekilecek: eldeki tohumlar ve satın alma. spot −1: yalnız dolap.</summary>
        internal void SeedPage(int spot)
        {
            var s = CareerMode.State;
            var p = CareerPaper(1100, 640, "Tohum Dolabı", CloseCareerPage);
            CareerLine(p, s.Gear(GrowGear.Soil) > 0 ? "Toprağı doldur, tohumu ek, suyunu ver. Bu ekimde iyi toprağın kullanılacak." : "Toprağı doldur, tohumu ek, suyunu ver. Bitki bir gün kadar sonra olgunlaşır.", 196, 18, 960, NotebookInk, FontStyle.Italic, x: 0);
            for (int i = 0; i < Growing.Plants.Length; i++)
            {
                var plant = (Plant)i;
                var a = Growing.Plants[i];
                bool open = s.PlantOpen(plant);
                int have = s.Seeds(plant);
                var cell = Surface(p, -348 + i % 3 * 348, 138 - i / 3 * 98, 336, 90, open ? "FFFDF2C8" : "D8D0C088", radius: 11, rimHex: "8A6A4055", gradient: .03f);
                Jar(cell, -140, 2, open ? a.Color : 0x9a9488, 1.15f);
                Fit(NoteLabel(cell, a.Name, 4, 28, 18, 228, open ? NotebookDeep : NotebookMuted, 26, FontStyle.Bold, TextAnchor.MiddleLeft));
                if (!open) { NoteLabel(cell, $"{Lang.T("Ün")} {a.Fame}", 4, 0, 16, 228, NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft); continue; }
                Fit(NoteLabel(cell, $"{GrowTime((int)(a.Duration * 1440))}  ·  {Lang.T(Thirst(a))}", 4, 6, 14, 228, NotebookInk, 22, FontStyle.Normal, TextAnchor.MiddleLeft), 10);
                NoteLabel(cell, $"×{have}", -104, -25, 18, 44, have > 0 ? NotebookGreen : NotebookMuted, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
                Action(cell, $"Al {Cash(a.Price)}", -25, () => { Bought(s.BuySeed(plant)); SeedPage(spot); }, x: -28, w: 88, bg: Walnut, h: 30, fontSize: 14).interactable = s.Money >= a.Price;
                if (spot >= 0) Action(cell, "Ek", -25, () => GrowCorner.Sow(spot, plant), x: 74, w: 96, bg: Pine, h: 30, fontSize: 15).interactable = have > 0;
                else Fit(NoteLabel(cell, Yields(plant), 90, -25, 13, 140, NotebookMuted, 22, FontStyle.Italic, TextAnchor.MiddleLeft), 10);
            }
            if (spot >= 0) Action(p, "Bu saksının aletleri", -254, () => PotPage(spot), x: -130, w: 240, bg: Teal, h: 42, fontSize: 16);
            Action(p, "Kapat", -254, CloseCareerPage, x: spot >= 0 ? 130 : 0, w: 200, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- Tek saksı ----------

        void Gauge(Transform p, float x, float y, string name, float part, string value, string hue, float from = 0, float to = 0)
        {
            const float W = 330;
            NoteLabel(p, name, x - W / 2 + 60, y + 16, 15, 120, NotebookInk, 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            NoteLabel(p, value, x + W / 2 - 80, y + 16, 15, 160, NotebookDeep, 22, FontStyle.Bold, TextAnchor.MiddleRight);
            var track = Surface(p, x, y - 4, W, 14, "00000026", radius: 7, rimHex: "00000022", gradient: 0);
            if (to > from) Surface(track, -W / 2 + W * (from + to) / 2, 0, W * (to - from), 14, "4FA06A66", radius: 5, rimHex: null, gradient: 0);
            float w = Mathf.Max(10, (W - 4) * Mathf.Clamp01(part));
            Surface(track, -W / 2 + 2 + w / 2, 0, w, 10, hue, radius: 5, rimHex: null, gradient: .15f);
        }

        static readonly GrowGear[] fittings = { GrowGear.Clay, GrowGear.Large, GrowGear.Self, GrowGear.Lamp, GrowGear.Drip };

        internal void PotPage(int spot)
        {
            var s = CareerMode.State;
            var pot = s.PotNow(spot);
            if (pot == null) { CloseCareerPage(); return; }
            bool planted = pot.PlantId >= 0;
            var a = planted ? Growing.Plants[pot.PlantId] : default;
            var p = CareerPaper(1080, 600, spot == 0 ? "Pencere Saksısı" : $"{Lang.T("Saksı")} {spot + 1}", CloseCareerPage);
            const float L = -300, R = 235;
            NoteLabel(p, planted ? a.Name : "Boş saksı", L, 176, 26, 400, planted ? NotebookGreen : NotebookMuted, 36, FontStyle.Bold);
            NoteLabel(p, Growing.Say(pot), L, 146, 17, 420, NotebookInk, 28, FontStyle.Italic);
            if (planted)
            {
                Gauge(p, L, 98, "Büyüme", pot.Growth, pot.Growth >= 1 ? Lang.T("Olgun") : GrowTime(CareerState.PotLeft(pot)), "4FA06AFF");
                Gauge(p, L, 46, "Nem", pot.Moisture / 100, $"%{Mathf.RoundToInt(pot.Moisture)}", pot.Moisture < a.Low ? "D0703AFF" : pot.Moisture > a.High ? "3A62A8FF" : "3F8FC8FF", a.Low / 100f, a.High / 100f);
                Gauge(p, L, -6, "Sağlık", pot.Health, $"%{Mathf.RoundToInt(pot.Health * 100)}", pot.Health > .6f ? "4FA06AFF" : pot.Health > .3f ? "D9A03AFF" : "C0442FFF");
                Fit(NoteLabel(p, Yields((Plant)pot.PlantId), L, -46, 16, 420, NotebookDeep, 26, FontStyle.Bold));
                bool dead = pot.Health <= 0, ripe = !dead && pot.Growth >= 1;
                if (!dead && !ripe)
                {
                    Action(p, "Sula", -98, () => GrowCorner.Water(spot), x: L - 88, w: 160, bg: Pine, h: 44, fontSize: 18).interactable = pot.Moisture < a.High - 2;
                    int feed = s.Gear(GrowGear.Feed);
                    Action(p, pot.Fed ? "Gübrelendi" : feed > 0 ? $"{Lang.T("Gübrele")}  ×{feed}" : $"{Lang.T("Gübre al")} {Cash(Growing.Tools[(int)GrowGear.Feed].Price)}", -98, () =>
                    {
                        if (feed < 1) Bought(s.BuyGear(GrowGear.Feed));
                        else if (s.FitGear(spot, GrowGear.Feed, out string no)) { ScreenSound.Play("klik", .7f); CareerMode.Save(); }
                        else Toast(no);
                        PotPage(spot);
                    }, x: L + 88, w: 160, bg: Walnut, h: 44, fontSize: 15).interactable = !pot.Fed && (feed > 0 || s.GearOpen(GrowGear.Feed) && s.Money >= Growing.Tools[(int)GrowGear.Feed].Price);
                }
                else if (ripe) Action(p, "Topla", -98, () => GrowCorner.Reap(spot), x: L, w: 200, bg: Pine, h: 44, fontSize: 18);
            }
            else Action(p, "Tohum ek", -98, () => SeedPage(spot), x: L, w: 200, bg: Pine, h: 44, fontSize: 18);

            NoteLabel(p, "Aletler", R, 176, 22, 500, NotebookRed, 32, FontStyle.Bold);
            for (int i = 0; i < fittings.Length; i++)
            {
                var tool = fittings[i];
                var t = Growing.Tools[(int)tool];
                bool on = (pot.Tools >> (int)tool & 1) == 1, open = s.GearOpen(tool);
                int have = s.Gear(tool);
                var row = Surface(p, R, 128 - i * 60, 530, 54, on ? "DDEFD8E0" : open ? "FFFDF2A8" : "D8D0C088", radius: 10, rimHex: "8A6A4044", gradient: .03f);
                Fit(NoteLabel(row, have > 0 ? $"{Lang.T(t.Name)}  ×{have}" : t.Name, -66, 12, 17, 370, open ? NotebookDeep : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft));
                Fit(NoteLabel(row, open ? t.Effect : $"{Lang.T("Ün")} {t.Fame}", -66, -12, 13, 370, NotebookInk, 22, FontStyle.Normal, TextAnchor.MiddleLeft), 9);
                if (on) { NoteLabel(row, "Takılı", 196, 0, 16, 110, NotebookGreen, 26, FontStyle.Bold); continue; }
                if (!open) continue;
                if (have > 0)
                    Action(row, "Tak", 0, () =>
                    {
                        if (s.FitGear(spot, tool, out string no)) { ScreenSound.Play("klik", .7f); CareerMode.Save(); GrowCorner.Fresh(); } else Toast(no);
                        PotPage(spot);
                    }, x: 200, w: 108, bg: Pine, h: 36, fontSize: 15).interactable = !pot.Filled;
                else Action(row, $"Al {Cash(t.Price)}", 0, () => { Bought(s.BuyGear(tool)); PotPage(spot); }, x: 200, w: 108, bg: Walnut, h: 36, fontSize: 15).interactable = s.Money >= t.Price;
            }
            NoteLabel(p, "Alet yalnız boş saksıya takılır; saksıyı değiştirince eskisi rafa döner.", R, -172, 14, 520, NotebookMuted, 24, FontStyle.Italic);
            Action(p, "Bahçe defteri", -234, () => GardenPage(() => PotPage(spot)), x: -110, w: 200, bg: Teal, h: 42, fontSize: 16);
            Action(p, "Kapat", -234, CloseCareerPage, x: 110, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- Bahçe defteri ----------

        /// <summary>Bütün saksılar, yardımcılar ve biten malzemeler tek sayfada.</summary>
        internal void GardenPage(Action back)
        {
            var s = CareerMode.State;
            void Again() => GardenPage(back);
            var p = CareerPaper(1160, 690, "Bahçe Defteri", back ?? CloseCareerPage);
            const float L = -290, R = 285;
            NoteLabel(p, $"{Lang.T("Saksılar")}  ·  {s.PotCount} / {CareerState.PotSpots}", L, 216, 22, 520, NotebookRed, 32, FontStyle.Bold);
            int n = 0;
            for (int i = 0; i < CareerState.PotSpots; i++)
            {
                var pot = s.PotNow(i);
                if (pot == null) continue;
                bool planted = pot.PlantId >= 0;
                var row = Surface(p, L, 178 - n++ * 42, 540, 38, "FFFDF2A8", radius: 9, rimHex: "8A6A4044", gradient: .03f);
                var a = planted ? Growing.Plants[pot.PlantId] : default;
                Surface(row, -258, 0, 9, 26, Hex(planted ? a.Color : 0xb8b0a0), radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(row, $"{(i == 0 ? Lang.T("Pencere") : i.ToString())}  ·  {Lang.T(planted ? a.Name : "Boş saksı")}", -140, 0, 16, 210, NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft), 10);
                bool dry = planted && pot.Health > 0 && pot.Growth < 1 && pot.Moisture < a.Low;
                string how = !planted ? "tohum bekliyor" : pot.Health <= 0 ? "kurumuş" : pot.Growth >= 1 ? "olgun, topla" : dry ? "susamış" : $"%{Mathf.FloorToInt(pot.Growth * 100)}  ·  {GrowTime(CareerState.PotLeft(pot))}";
                Fit(NoteLabel(row, how, 116, 0, 15, 280, !planted ? NotebookMuted : pot.Health <= 0 || dry ? NotebookRed : NotebookGreen, 26, FontStyle.Bold, TextAnchor.MiddleRight), 10);
            }
            if (s.GardenSaid != null) Fit(NoteLabel(p, string.Join("  ·  ", Array.ConvertAll(s.GardenSaid.Split('\n'), Lang.T)), L, -224, 14, 540, NotebookInk, 40, FontStyle.Italic), 10);

            NoteLabel(p, "Yardımcılar", R, 216, 22, 520, NotebookRed, 32, FontStyle.Bold);
            for (int i = 0; i < CareerState.GardenHands.Length; i++)
            {
                var hand = (GardenHand)i;
                var h = CareerState.GardenHands[i];
                bool on = s.HasHand(hand), open = s.HandOpen(hand);
                var row = Surface(p, R, 168 - i * 62, 540, 56, on ? "DDEFD8E0" : open ? "FFFDF2A8" : "D8D0C088", radius: 10, rimHex: "8A6A4044", gradient: .03f);
                Fit(NoteLabel(row, $"{Lang.T(h.Name)}  ·  {Lang.T("günde")} {Cash(h.Wage)}", -62, 12, 17, 390, open ? NotebookDeep : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft));
                Fit(NoteLabel(row, open ? h.Line : $"{Lang.T("Ün")} {h.Fame}", -62, -12, 13, 390, NotebookInk, 22, FontStyle.Normal, TextAnchor.MiddleLeft), 9);
                if (open) Action(row, on ? "Bırak" : "Tut", 0, () => { if (s.SetHand(hand, !on)) { ScreenSound.Play("klik", .7f); CareerMode.Save(); } Again(); }, x: 206, w: 104, bg: on ? Walnut : Pine, h: 36, fontSize: 15);
            }
            NoteLabel(p, "Malzeme", R, -18, 22, 520, NotebookRed, 32, FontStyle.Bold);
            void Stock(int k, string name, int have, int price, bool open, int fame, Func<bool> buy, string note, bool once = false)
            {
                var row = Surface(p, R, -58 - k * 40, 540, 36, open ? "FFFDF2A8" : "D8D0C088", radius: 9, rimHex: "8A6A4044", gradient: .03f);
                Fit(NoteLabel(row, once && have > 0 ? name : $"{Lang.T(name)}  ×{have}", -164, 0, 16, 190, open ? NotebookDeep : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft), 10);
                Fit(NoteLabel(row, open ? note : $"{Lang.T("Ün")} {fame}", 44, 0, 13, 230, NotebookInk, 24, FontStyle.Normal, TextAnchor.MiddleLeft), 9);
                if (once && have > 0) NoteLabel(row, "Var", 212, 0, 15, 90, NotebookGreen, 24, FontStyle.Bold);
                else if (open) Action(row, $"Al {Cash(price)}", 0, () => { Bought(buy()); Again(); }, x: 212, w: 96, bg: Walnut, h: 28, fontSize: 14).interactable = s.Money >= price;
            }
            void Pack5(int k, Pack pack) => Stock(k, CareerState.WrapNames[(int)pack], s.Wraps(pack), CareerState.WrapCost[(int)pack] * 5, s.Data.fame >= CareerState.WrapFame[(int)pack], CareerState.WrapFame[(int)pack],
                () => s.BuyWraps(pack, 5), pack == Pack.Jar ? "Beşlik. Mal %15 pahalı gider." : "Beşlik. Mal %30 pahalı gider.");
            void Gear(int k, GrowGear g, bool once = false) => Stock(k, Growing.Tools[(int)g].Name, s.Gear(g), Growing.Tools[(int)g].Price, s.GearOpen(g), Growing.Tools[(int)g].Fame, () => s.BuyGear(g), g switch { GrowGear.Soil => "Az su kaybı, iyi kalite.", GrowGear.Feed => "Verim %20 artar.", _ => "Daha düzgün kesim." }, once);
            Pack5(0, Pack.Jar);
            Pack5(1, Pack.Box);
            Gear(2, GrowGear.Soil);
            Gear(3, GrowGear.Feed);
            Gear(4, GrowGear.Shears, true);

            Action(p, $"{Lang.T("Saksı al")}  ·  {Cash(CareerState.PotPrice)}", -286, () =>
            {
                if (s.BuyPot(out string no)) { Bought(true); GrowCorner.Fresh(); } else Toast(no);
                Again();
            }, x: -400, w: 230, bg: Walnut, h: 42, fontSize: 15).interactable = s.FreeSpot >= 0 && s.Money >= CareerState.PotPrice;
            Action(p, "Tohum dolabı", -286, () => SeedPage(-1), x: -170, w: 200, bg: Teal, h: 42, fontSize: 15);
            Action(p, "Paketle", -286, () => PackingPage(Again), x: 40, w: 190, bg: Pine, h: 42, fontSize: 16);
            Action(p, back == null ? "Kapat" : "Geri", -286, () => { if (back != null) back(); else CloseCareerPage(); }, x: 245, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- Paketleme ----------

        int packFrom;

        /// <summary>Zuladaki açık mal kavanoza ya da kutuya girer; tartılır, kapatılır, etiketlenir.</summary>
        internal void PackingPage(Action back)
        {
            var s = CareerMode.State;
            const int Rows = 6;
            var open = new List<Packs>();
            foreach (var o in s.Stock) if (s.RecipeBook[o.recipe].wrap == 0) open.Add(o);
            packFrom = Mathf.Clamp(packFrom, 0, Mathf.Max(0, (open.Count - 1) / Rows * Rows));
            var p = CareerPaper(1080, 640, "Paketleme Tezgâhı", back ?? CloseCareerPage);
            CareerLine(p, open.Count == 0 ? "Zulada açık mal yok. Önce ocakta bir parti pişir." : "Bir elde en çok üç kap hazırlanır, her kaba dört paket girer. Etiketli mal daha pahalıya gider.", 196, 18, 960, NotebookInk, FontStyle.Italic, x: 0);
            for (int i = 0; i < Rows && packFrom + i < open.Count; i++)
            {
                var o = open[packFrom + i];
                var r = s.RecipeBook[o.recipe];
                int id = o.recipe, grade = o.grade, each = s.PackPrice(o);
                var row = Surface(p, 0, 146 - i * 64, 990, 58, "FFFDF2A8", radius: 11, rimHex: "8A6A4044", gradient: .03f);
                Surface(row, -484, 0, 9, 44, BrewHues[r.brew] + "FF", radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(row, $"{r.name}  ×{o.count}", -310, 12, 18, 310, r.hot ? NotebookRed : NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft), 11);
                NoteLabel(row, $"{Lang.T(CareerState.GradeNames[grade])}  ·  {Cash(each)}", -310, -13, 14, 310, GradeHues[grade], 22, FontStyle.Bold, TextAnchor.MiddleLeft);
                for (int k = 1; k < 3; k++)
                {
                    var pack = (Pack)k;
                    int have = s.Wraps(pack), cost = CareerState.WrapCost[k] * 5;
                    bool known = s.Data.fame >= CareerState.WrapFame[k];
                    float x = k == 1 ? 80 : 350;
                    string name = Lang.T(CareerState.WrapNames[k]);
                    var b = !known ? Action(row, $"{name}  ·  {Lang.T("Ün")} {CareerState.WrapFame[k]}", 0, () => { }, x: x, w: 250, bg: "4A4038", h: 40, fontSize: 14)
                        : have < 1 ? Action(row, $"{name}  ·  {Lang.T("beşlik al")} {Cash(cost)}", 0, () => { Bought(s.BuyWraps(pack, 5)); PackingPage(back); }, x: x, w: 250, bg: Walnut, h: 40, fontSize: 14)
                        : Action(row, $"{name} ×{have}  ·  {Lang.T("tanesi")} {Cash((int)Math.Round(each * CareerState.WrapWorth[k] / 5) * 5)}", 0, () => WrapNow(id, grade, pack, back), x: x, w: 250, bg: k == 1 ? Pine : Teal, h: 40, fontSize: 14);
                    b.interactable = known && (have < 1 ? s.Money >= cost : o.count >= CareerState.WrapPacks);
                }
            }
            if (open.Count > Rows)
            {
                Action(p, "‹", -250, () => { packFrom -= Rows; PackingPage(back); }, x: -250, w: 60, bg: Walnut, h: 42, fontSize: 22).interactable = packFrom > 0;
                Action(p, "›", -250, () => { packFrom += Rows; PackingPage(back); }, x: -180, w: 60, bg: Walnut, h: 42, fontSize: 22).interactable = packFrom + Rows < open.Count;
            }
            Action(p, back == null ? "Kapat" : "Geri", -250, () => { if (back != null) back(); else CloseCareerPage(); }, x: 0, w: 200, bg: Crimson, h: 42, fontSize: 18);
        }

        static int BrewTone(int brew) => int.Parse(BrewHues[brew], System.Globalization.NumberStyles.HexNumber);

        void WrapNow(int recipe, int grade, Pack pack, Action back)
        {
            var s = CareerMode.State;
            var r = s.RecipeBook[recipe];
            HandWork.Pack(pack, r.name, BrewTone(r.brew), sloppy =>
            {
                int n = 0, id = -1;
                for (; n < CareerState.WrapHand; n++) { int got = s.Wrap(recipe, grade, pack, sloppy, out _); if (got < 0) break; id = got; }
                if (id >= 0)
                {
                    s.Pass(CareerState.WrapMinutes);
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    ScreenSound.Play("kasa", .7f);
                    Toast($"{n} {Lang.T(pack == Pack.Jar ? "kavanoz hazır" : "kutu hazır")}  ·  {Lang.T("tanesi")} {Cash(s.PackPrice(new Packs { recipe = id, grade = grade }))}" + (sloppy ? $"  ·  {Lang.T("acele işte biraz ziyan oldu")}" : ""));
                }
                PackingPage(back);
            }, () => PackingPage(back));
        }

        // ---------- El işi sürerken ----------

        RectTransform growBar;

        /// <summary>Alttaki yönerge, gösterge, Geç ve Vazgeç.</summary>
        internal void GrowBar(bool on = true)
        {
            if (growBar) UnityEngine.Object.Destroy(growBar.gameObject);
            growBar = null;
            if (!on || !careerRoot) return;
            growBar = Surface(careerRoot, 0, 0, 560, 92, "0A0E0CD8", radius: 14, rimHex: "FFFFFF1C", gradient: .04f);
            growBar.anchorMin = growBar.anchorMax = growBar.pivot = new Vector2(.5f, 0);
            growBar.anchoredPosition = new Vector2(0, 18);
            growBar.GetComponent<Image>().raycastTarget = true;
            var hint = Label(growBar, "", -82, 24, 15, 370, HudText, 24, FontStyle.Bold);
            hint.alignment = TextAnchor.MiddleLeft;
            Fit(hint);
            const float W = 370;
            var track = Surface(growBar, -82, -14, W, 16, "FFFFFF1E", radius: 8, rimHex: "FFFFFF22", gradient: 0);
            var zone = Surface(track, 0, 0, 10, 16, "5FD08A88", radius: 4, rimHex: null, gradient: 0);
            var fill = Surface(track, 0, 0, 10, 10, HudAccent, radius: 5, rimHex: null, gradient: .15f);
            var word = Label(careerRoot, "", 0, 0, 30, 600, "FFE08A", 44, FontStyle.Bold);
            word.rectTransform.SetParent(growBar, false);
            word.rectTransform.anchoredPosition = new Vector2(0, 82);
            word.gameObject.AddComponent<Shadow>();
            Action(growBar, "Geç  [Boşluk]", 20, () => GrowPlay.Current?.Skip(), x: 196, w: 136, bg: Walnut, h: 34, accentHex: SoftGold, fontSize: 13);
            Action(growBar, "Vazgeç  [Esc]", -20, () => GrowPlay.Current?.Cancel(), x: 196, w: 136, bg: "363D47", h: 34, accentHex: SoftGold, fontSize: 13);
            var view = growBar.gameObject.AddComponent<GrowBarView>();
            (view.Hint, view.Word, view.Zone, view.Fill, view.Width) = (hint, word, zone, fill, W);
        }

        sealed class GrowBarView : MonoBehaviour
        {
            internal Text Hint, Word;
            internal RectTransform Zone, Fill;
            internal float Width;
            AudioSource flow, voice;
            string said, asked;

            void Awake()
            {
                AudioSource One() { var a = gameObject.AddComponent<AudioSource>(); a.spatialBlend = 0; a.playOnAwake = false; return a; }
                (flow, voice) = (One(), One());
                (flow.clip, flow.loop, flow.volume) = (CitySounds.Shower, true, 0);
                flow.Play();
            }

            void LateUpdate()
            {
                var g = GrowPlay.Current;
                if (!g) { flow.volume = 0; return; }
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) g.Skip();
                if (asked != g.Hint) Hint.text = Lang.T(asked = g.Hint ?? "");
                string word = g.Word ?? "";
                if (word != said)
                {
                    Word.text = Lang.T(said = word);
                    if (word != "") voice.PlayOneShot(g.Doing == GrowPlay.Act.Clip ? CitySounds.Snap : CitySounds.Plop, .35f);
                }
                var (a, b) = g.Zone;
                bool some = b > a;
                if (Zone.gameObject.activeSelf != some) Zone.gameObject.SetActive(some);
                if (some) { Zone.sizeDelta = new Vector2(Width * (b - a), 16); Zone.anchoredPosition = new Vector2(Width * ((a + b) / 2 - .5f), 0); }
                float w = Mathf.Max(10, (Width - 4) * Mathf.Clamp01(g.Meter));
                Fill.sizeDelta = new Vector2(w, 10);
                Fill.anchoredPosition = new Vector2(-Width / 2 + 2 + w / 2, 0);
                // Suyun şırıltısı; toprakta ve malda aynı ses pes ve kısık.
                bool wet = g.Doing == GrowPlay.Act.Pour;
                flow.pitch = wet ? 1.15f : .55f;
                flow.volume = Mathf.MoveTowards(flow.volume, g.Flow * (wet ? .30f : .16f), Time.unscaledDeltaTime * 2);
            }
        }
    }
}
