using System;
using System.Linq;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Oyuncunun mekânı: içerideyken görünen işletme kartı, satın alma, masada oyun kurma ve olay soruları.
    public sealed partial class Interface
    {
        RectTransform venueCard, venueOrders;
        Text venueTitle, venueState, venuePot, venueTray;
        Image venuePotFill;
        string venueShown = "";

        static RawImage Icon(Transform p, Texture t, float x, float y, float size)
        {
            var r = Rect(p, x, y, size, size);
            var pic = r.gameObject.AddComponent<RawImage>();
            pic.texture = t;
            pic.raycastTarget = false;
            return pic;
        }

        /// <summary>İçerideyken sol üstteki işletme kartı; v null ise gizlenir.</summary>
        internal void VenueHud(Venue v)
        {
            if (v == null || !careerRoot || !careerCard.gameObject.activeSelf)
            {
                if (venueCard) venueCard.gameObject.SetActive(false);
                if (houseCard) houseCard.gameObject.SetActive(false);
                return;
            }
            if (v.IsHouse) { HouseHudCard(v); return; }
            if (!venueCard)
            {
                venueCard = Surface(careerRoot, 0, 0, 262, 206, HudGlass, radius: 12, rimHex: HudRim, gradient: .04f);
                venueCard.SetSiblingIndex(careerCard.GetSiblingIndex() + 1);
                venueCard.anchorMin = venueCard.anchorMax = venueCard.pivot = new Vector2(0, 1);
                venueCard.anchoredPosition = new Vector2(14, TownLife.On ? -212 : -180);
                Surface(venueCard, -127, 45, 3, 90, HudAccent, radius: 1, rimHex: null, gradient: 0f);
                Text Line(float y, int size, string color, float h, FontStyle style = FontStyle.Normal)
                {
                    var t = Label(venueCard, "", 4, y, size, 238, color, h, style);
                    t.alignment = TextAnchor.MiddleLeft;
                    return t;
                }
                venueTitle = Line(86, 14, HudAccent, 22, FontStyle.Bold);
                venueState = Line(64, 13, Cream, 22, FontStyle.Bold);
                venuePot = Line(41, 13, HudText, 22);
                Box(venueCard, 4, 27, 238, 5, "FFFFFF22");
                venuePotFill = Box(venueCard, 4, 27, 238, 5, "E0862CFF").GetComponent<Image>();
                venuePotFill.rectTransform.pivot = new Vector2(0, .5f);
                venuePotFill.rectTransform.anchoredPosition = new Vector2(-115, 27);
                venueTray = Line(8, 13, HudText, 22);
                venueOrders = Rect(venueCard, 0, -46, 250, 90);
                // Kart sipariş sayısına göre uzar; içindekiler üst kenara bağlıdır.
                foreach (RectTransform c in venueCard)
                {
                    if (c.anchorMin != c.anchorMax) continue;
                    c.anchorMin = c.anchorMax = new Vector2(.5f, 1);
                    c.anchoredPosition += new Vector2(0, -103);
                }
                venueShown = "";
            }
            venueCard.gameObject.SetActive(true);
            int seated = 0;
            var want = new SortedDictionary<int, int>();
            foreach (var p in v.Parties)
                foreach (var g in p.Guests)
                {
                    if (!p.Leaving) seated++;
                    if (g.Waits) want[g.Item] = want.TryGetValue(g.Item, out int k) ? k + 1 : 1;
                }
            string stars = v.Stars.ToString("0.0", Turkish);
            string text = $"{v.D.open}{seated}{stars}{v.D.till}{v.D.pot}{v.Brewing}{v.PotStale}{v.Tray.Count}{(int)v.D.dirt / 10}";
            foreach (var (item, count) in want) text += $"|{item}:{count}";
            if (v.Brewing) text += (int)(20 * (v.D.brewAt - v.D.clock));
            if (text == venueShown) return;
            venueShown = text;
            venueTitle.text = v.Name;
            venueState.text = $"{(v.D.open ? "Açık" : "Kapalı")}  ·  {seated} müşteri  ·  Puan {stars}";
            venueState.color = ColorOf(v.D.open ? "9BE3B0" : "FF9E94");
            venuePot.text = v.Brewing ? "Çay demleniyor" : v.D.pot == 0 ? "Demlik boş" : $"Demlikte {v.D.pot} bardak" + (v.PotStale ? ", bayatladı" : "");
            venuePot.color = ColorOf(!v.Brewing && (v.D.pot == 0 || v.PotStale) ? "FF9E94" : HudText);
            float pot = v.Brewing ? 1 - (v.D.brewAt - v.D.clock) / VenueMenu.BrewMinutes : (float)v.D.pot / VenueMenu.PotCups;
            venuePotFill.rectTransform.sizeDelta = new Vector2(238 * Mathf.Clamp01(pot), 5);
            venuePotFill.color = ColorOf(v.Brewing ? "7FB8E8" : v.PotStale ? "8A5A3A" : "E0862C");
            venueTray.text = $"Tepsi {v.Tray.Count} / {Venue.TrayRoom}  ·  Kasa {Cash(v.D.till)}" + (v.D.dirt > Venue.FoulDirt ? "  ·  Yerler kirli" : "");
            for (int i = venueOrders.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(venueOrders.GetChild(i).gameObject);
            if (want.Count == 0)
            {
                var none = Label(venueOrders, v.D.open ? "Bekleyen sipariş yok" : "Açmak için kapıdaki levhayı çevir", 4, 26, 13, 238, HudMuted, 22);
                none.alignment = TextAnchor.MiddleLeft;
                venueCard.sizeDelta = new Vector2(262, 136);
                return;
            }
            venueCard.sizeDelta = new Vector2(262, want.Count > 4 ? 206 : 164);
            int n = 0;
            foreach (var (item, count) in want)
            {
                if (n == 8) break;
                float x = -92 + n % 4 * 61, y = 22 - n / 4 * 44;
                Icon(venueOrders, VenueIcons.Item(item), x - 11, y, 38);
                var c = Label(venueOrders, "×" + count, x + 26, y - 2, 15, 32, Cream, 24, FontStyle.Bold);
                c.alignment = TextAnchor.MiddleLeft;
                n++;
            }
        }

        // ---------- Satın alma ----------

        internal void VenueBuyPanel(VenueKind kind, int shop, int title = -1, int[] partners = null)
        {
            var s = CareerMode.State;
            var spec = VenueSpec.All[(int)kind];
            var place = spec.Shops[shop];
            // Ortak mahallede dükkân bir, iki ya da üç arkadaşla birlikte alınabilir; bedel eşit bölünür.
            partners ??= new int[0];
            var friends = TownLife.On && !TownLife.Shared ? TownLife.Current.Friends.ToArray() : new int[0];
            partners = partners.Where(friends.Contains).ToArray();
            long cut = spec.Price / (partners.Length + 1), part = spec.Price - cut * partners.Length;
            bool ok = partners.Length == 0 ? s.CanBuyVenue(kind, out var why) : s.CanShareVenue(kind, part, out why);
            bool town = TownLife.On && !TownLife.Shared;
            float more = town ? 10 : 0;
            var p = CareerPaper(720, 640 + more, "Satılık: " + place.Name, CloseCareerPage);
            CareerLine(p, place.Note, 200 + more / 2, 22, 600, NotebookInk, FontStyle.Italic);
            float y = 156 + more / 2;
            void Row(string label, string value, string ink = NotebookDeep) { CareerRow(p, y, label, value, ink, 540); y -= 35; }
            Row(partners.Length == 0 ? "Devir bedeli" : $"Devir bedeli {Cash(spec.Price)}, senin payın", Cash(part), s.Money >= part ? NotebookGreen : NotebookRed);
            bool house = kind == VenueKind.Kumarhane;
            Row(house ? "Haftalık faturalar (kira yok)" : "Haftalık kira ve faturalar", Cash(place.Rent + spec.Bills));
            Row(house ? "Oyun masası" : "Sığan masa", $"{place.Tables}, {kind switch { VenueKind.Kahvehane => "bahçe ve terasla", VenueKind.Kumarhane => "VIP salon ve asma katla", _ => "yan dükkân ve üst katla" }} {place.Tables + spec.Grow[0].tables + spec.Grow[1].tables}");
            Row("Yerin işlekliği", place.Demand > 1.1f ? "Çok işlek" : place.Demand > .95f ? "İşlek" : "Sakin");
            CareerLine(p, "Adı ne olsun?", y - 8, 22, 540, NotebookDeep, FontStyle.Bold);
            y -= 52;
            for (int i = 0; i < spec.Titles.Length; i++)
            {
                int pick = i;
                // Ortak mahallede altta arkadaşlara yer kalsın diye adlar yan yana durur.
                if (town) Action(p, spec.Titles[i], y, () => VenueBuyPanel(kind, shop, pick, partners), x: 20 + (i - 1) * 204, w: 198, bg: title == i ? "B8893E" : Walnut, h: 40, fontSize: 14);
                else Action(p, spec.Titles[i], y - i * 47, () => VenueBuyPanel(kind, shop, pick, partners), x: 20, w: 480, bg: title == i ? "B8893E" : Walnut, h: 40, fontSize: 18);
            }
            y -= town ? 47 : 47 * spec.Titles.Length;
            if (town)
            {
                CareerLine(p, friends.Length == 0 ? "Mahallede arkadaşın varken ortak da olabilirsiniz." : "Ortağın kim olsun? Seçmezsen yalnız alırsın.", y - 2, 19, 600, NotebookDeep, FontStyle.Bold);
                y -= 40;
                for (int i = 0; i < friends.Length; i++)
                {
                    int who = friends[i];
                    bool on = partners.Contains(who);
                    Action(p, (on ? "✓  " : "") + TownLife.Current.NameOf(who), y, () => VenueBuyPanel(kind, shop, title, on ? partners.Where(x => x != who).ToArray() : partners.Append(who).ToArray()),
                        x: 20 + (i - (friends.Length - 1) * .5f) * 196, w: 186, bg: on ? Pine : "6B5138", h: 38, fontSize: 17);
                }
                y -= 42;
            }
            CareerLine(p, !ok ? why : title < 0 ? "Tabelaya yazılacak adı seç." : partners.Length > 0 ? $"Ortakların {Cash(cut)} yatırınca mekân sizin, kazanç eşit bölünür." : house ? "Mühür sökülür, ilk ruhsat hazır. Altı masa ve on dört makine içeride." : "Kepenk kapalı devredilir. Birkaç masa ve biraz mal içeride.", y - 4, 19, 580, ok ? NotebookMuted : NotebookRed, ok ? FontStyle.Normal : FontStyle.Bold);
            if (ok && title >= 0)
                Action(p, partners.Length > 0 ? "Teklif Et" : "Satın Al", -238 - more / 2, () =>
                {
                    CloseCareerPage();
                    if (partners.Length == 0) careerRunner.Venues.Buy(kind, shop, title);
                    else Toast(TownLife.Current.Propose(kind, shop, title, partners, out var no) ? "Teklifin gitti. Payın kenara ayrıldı, cevaplar gelince mekân alınır." : no);
                }, x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
            Action(p, ok && title >= 0 ? "Vazgeç" : "Kapat", -238 - more / 2, CloseCareerPage, x: ok && title >= 0 ? -96 : 20, w: 170, bg: Crimson, h: 44, fontSize: 17);
        }

        // ---------- Kendi masanda oyun ----------

        internal void OwnGames(DecorBody body)
        {
            var s = CareerMode.State;
            var cup = careerRunner.Venues.Shop is { } shop && shop && shop.V.CupReady ? shop.V : null;
            float up = cup != null ? 32 : 0;
            var p = CareerPaper(680, 470 + up * 2, "Oyun Kur", CloseCareerPage);
            CareerLine(p, "Kendi masanda da bahis gerçek. Rakipler dükkânın müşterileri.", 126 + up, 21, 580, NotebookInk);
            var games = CareerState.OwnGames;
            for (int i = 0; i < games.Length; i++)
            {
                int game = games[i];
                bool ok = s.CanPlay(game, s.MinStakeAt(CareerVenue.Own), out _, CareerVenue.Own);
                float x = 20 + (i % 3 - 1) * 192, y = 76 + up - i / 3 * 46;
                Action(p, RoomRules.GameNames[game], y, () => { CloseCareerPage(); careerRunner.Venues.Deal(body, game); }, x: x, w: 184, bg: ok ? Pine : Walnut, h: 40, fontSize: 17);
            }
            if (cup != null)
                Action(p, $"Turnuva: {Venue.CupRounds[cup.Cup.round]}, {cup.CupRival}", -124, () => { CloseCareerPage(); careerRunner.Venues.DealCup(body); }, x: 20, w: 540, bg: "B8893E", h: 44, fontSize: 18);
            Action(p, "Vazgeç", -166 - up * .7f, CloseCareerPage, x: 20, w: 190, bg: Crimson, h: 42, fontSize: 17);
        }

        // ---------- Olaylar ----------

        /// <summary>Veresiye isteyen ya da haraççılar cevap bekliyor.</summary>
        internal void VenueAsk(Venue v)
        {
            if (!v.Asking) return;
            bool tab = v.Trouble == VenueTrouble.Tab;
            var s = CareerMode.State;
            var p = CareerPaper(660, 400, tab ? "Veresiye" : "Koruma Parası", CloseCareerPage);
            string[] lines = tab
                ? new[] { $"{v.D.troubleWho} abi:", $"“Hesap {Cash(v.D.troubleSum)} tuttu ama cüzdanı evde unutmuşum.", "Deftere yazıver, birkaç güne getiririm.”" }
                : new[] { "İki adam tezgâha yaslandı:", "“Güzel yer açmışsın, başına bir iş gelmesin.", $"Bu ay {Cash(v.D.troubleSum)} verirsen kimse dokunmaz.”" };
            for (int i = 0; i < lines.Length; i++) CareerLine(p, lines[i], 96 - i * 34, 23, 560, i == 0 ? NotebookDeep : NotebookInk, i == 0 ? FontStyle.Bold : FontStyle.Italic);
            void Answer(System.Action act) { CloseCareerPage(); act(); careerRunner.MoneyChanged(); }
            if (tab)
            {
                CareerLine(p, "Çoğu getirir, beşte biri ortadan kaybolur. Vermezsen puanın biraz düşer.", -22, 19, 560, NotebookMuted);
                Action(p, "Deftere yaz", -124, () => Answer(() => v.AnswerTab(true)), x: 130, w: 210, bg: Pine, h: 44, fontSize: 18);
                Action(p, "Peşin öde", -124, () => Answer(() => v.AnswerTab(false)), x: -96, w: 190, bg: Crimson, h: 44, fontSize: 17);
                return;
            }
            bool rich = s.Money >= v.D.troubleSum;
            CareerLine(p, s.Title >= 3 ? "Adın bu semtte biliniyor. Seni tanımaları yeter." : "Vermezsen ya blöftür ya da gece camlar iner. Polis daha güvenli yol.", -22, 19, 560, NotebookMuted);
            Action(p, "Parayı ver", -124, () => { if (rich) Answer(() => v.AnswerRacket(0)); else Toast("Paran yetmiyor."); }, x: 208, w: 176, bg: Walnut, h: 44, fontSize: 17);
            Action(p, "Polisi ara", -124, () => Answer(() => v.AnswerRacket(2)), x: 20, w: 176, bg: Pine, h: 44, fontSize: 17);
            Action(p, "Kapıyı göster", -124, () => Answer(() => v.AnswerRacket(1)), x: -168, w: 176, bg: Crimson, h: 44, fontSize: 17);
        }
    }
}
