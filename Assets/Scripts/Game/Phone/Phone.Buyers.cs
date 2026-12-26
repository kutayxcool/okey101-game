using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Müşteriler uygulaması: günün siparişleri ve tanıdıkların defteri. Mal hep elden teslim edilir; uygulama yol tarif eder.
    internal sealed partial class Phone
    {
        const string BuyerHue = "8A4AC8";

        /// <summary>Bekleyen, alınmamış sipariş var mı?</summary>
        static int OpenOrders { get { int n = 0; foreach (var o in S.PhoneOrders) if (!o.taken) n++; return n; } }

        internal void ShowBuyers(int tab) { if (!IsOpen) Open(); BuyersApp(tab); }

        void BuyersApp(int tab = 0)
        {
            var c = App("Müşteriler", BuyerHue, Home, note: $"{S.KnownBuyers} / {CareerState.BuyerCount} tanıdık  ·  {S.HandSold} paket sattın");
            var tabs = c.Card(56, new Color(1, 1, 1, .05f));
            string[] names = { "Siparişler", "Defter", "Semtler" };
            for (int i = 0; i < 3; i++)
            {
                int to = i;
                float w = (c.Wide - 24) / 3;
                ScreenKit.Btn(tabs, (i - 1) * (w + 4), 0, w - 4, 42, names[i], i == tab ? ScreenKit.Hex(BuyerHue) : new Color(1, 1, 1, .10f), () => BuyersApp(to), 17, 14);
            }
            if (tab == 0) Orders(c);
            else if (tab == 1) Book(c);
            else Quarters(c);
        }

        // Semtler: adının ağırlığı ve oradaki adamın elindeki mal ile hesap.
        void Quarters(Column c)
        {
            S.SellersRun();
            bool pearl = S.PearlOn;
            var violet = ScreenKit.Hex("C48AFF");
            if (S.Dealt) c.Line($"Siyah İnci ile anlaşman var: satıcılarının hesabından %{S.DealCut} gidiyor. Bugüne kadar {ScreenKit.Cash(S.DealPaid)}.", 58, 15, soft);
            else if (S.PearlOffer) c.Line("Siyah İnci anlaşma teklif ediyor. Tezgâhlardan birine uğrayıp konuşabilirsin.", 58, 15, violet);
            else if (S.PearlDone) c.Line("Siyah İnci şehri bıraktı. Tezgâhlar kalktı, meydan senin.", 40, 15, green);
            for (int q = 0; q < CareerState.QuarterCount; q++)
            {
                var area = (Quarter)q;
                var k = CareerState.Sellers[q];
                var it = c.Card(pearl ? 214 : 186, card);
                float up = pearl ? 14 : 0;
                float w = c.Wide - 36, full = S.Sway(area) / 100f;
                ScreenKit.Txt(it, CareerState.QuarterNames[q], -w * .16f, 68 + up, w * .68f, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, S.SwayTitle(area), w * .34f, 68 + up, w * .32f, 26, 15, S.Sway(area) >= 75 ? green : amber, TextAnchor.MiddleRight, true);
                ScreenKit.Plate(it, 0, 42 + up, w, 10, new Color(1, 1, 1, .12f), 5);
                if (full > 0) ScreenKit.Plate(it, -w / 2 + w * full / 2, 42 + up, Mathf.Max(10, w * full), 10, ScreenKit.Hex("E8B23A"), 5);
                if (pearl)
                {
                    float grip = S.Grip(area) / 100f;
                    string where = S.StandOpen(area) ? "tezgâhı açık" : S.StandBack(area) > 0 ? $"tezgâhı devrildi, {S.StandBack(area) - S.Data.day} gün yok" : "tezgâhı yok";
                    ScreenKit.Txt(it, $"{Lang.T("Siyah İnci")} %{S.Grip(area)}  ·  {Lang.T(where)}", 0, 36, w, 22, 14, violet, TextAnchor.MiddleLeft, true);
                    ScreenKit.Plate(it, 0, 20, w, 6, new Color(1, 1, 1, .12f), 3);
                    if (grip > 0) ScreenKit.Plate(it, -w / 2 + w * grip / 2, 20, Mathf.Max(6, w * grip), 6, violet, 3);
                }
                string state = S.Works(q) ? $"{S.SellerStock(q)} paket elinde  ·  hesabın {ScreenKit.Cash(S.Seller(q).owed + S.Seller(q).under)}"
                    : !S.SellerOpen(q) ? $"Ün {k.Fame} olunca iş ister"
                    : S.Sway(area) < CareerState.SellerSway ? $"Nüfuzun {CareerState.SellerSway} olunca yanına gelir" : $"İş arıyor  ·  {ScreenKit.Cash(k.Fee)}";
                SellerRow(it, c, q, k.Name, state, S.Works(q) && (S.Seller(q).owed + S.Seller(q).under > 0 || S.SellerStock(q) == 0) ? green : soft, pearl ? -6 : 6, pearl ? -78 : -62);
            }
            if (!S.Works(CareerState.Counter)) return;
            var shop = c.Card(142, card);
            ScreenKit.Txt(shop, "Eski Şekerci", 0, 46, c.Wide - 36, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
            SellerRow(shop, c, CareerState.Counter, CareerState.Sellers[CareerState.Counter].Name, $"{S.SellerStock(CareerState.Counter)} paket elinde  ·  hesabın {ScreenKit.Cash(S.Seller(CareerState.Counter).owed)}", soft, 16, -42);
        }

        void SellerRow(Transform it, Column c, int i, string name, string state, Color hue, float y, float button)
        {
            ScreenKit.Txt(it, name, 0, y, c.Wide - 36, 26, 17, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(it, state, 0, y - 24, c.Wide - 36, 24, 15, hue, TextAnchor.MiddleLeft);
            ScreenKit.Btn(it, 0, button, c.Wide - 28, 42, "Yol tarifi", ScreenKit.Hex("2A7AE0"), () =>
            {
                var (x, z) = CitySellers.Spot(i);
                CityMap.Aim(name, x, z);
                Close();
                Runner.Ui.Toast($"Yol çizildi: {name}");
            }, 18, 14).Enabled = RichCity.Joined(S.Place) && S.SellerOpen(i);
        }

        void Orders(Column c)
        {
            var orders = S.PhoneOrders;
            if (orders.Count == 0)
            {
                c.Line(S.KnownBuyers == 0 ? "Henüz müşterin yok. Defterden birini seç, yanına git ve bir paket tattır." : S.Data.minute < 9 * 60 ? "Siparişler sabah dokuzda düşer." : "Şimdilik sipariş yok. Hatırı artan müşteri daha sık arar.", 90, 18, soft, TextAnchor.MiddleCenter);
                return;
            }
            foreach (var each in orders)
            {
                var o = each;
                var b = CareerState.Buyers[o.buyer];
                bool late = S.OrderLate(o), ready = false, kept = false;
                foreach (var p in S.Carry) ready |= S.Fits(o, p);
                foreach (var p in S.Stock) kept |= S.Fits(o, p);
                var it = c.Card(188, card);
                Face(it, b.Name, Hue(b.Name), -c.Wide / 2 + 46, 56, 60);
                ScreenKit.Txt(it, b.Name, 44, 68, c.Wide - 124, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, $"{RichCity.NameAt(b.X, b.Z) ?? "RichCity"}  ·  en geç {CityBuyers.Hour(o.until)}", 44, 40, c.Wide - 124, 26, 16, late ? red : soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(it, $"{o.count} {Lang.T("paket")} {Lang.T(CareerState.BrewNames[o.brew])}{(o.trip < 0 ? "" : "  ·  " + Lang.T(CareerState.Trips[o.trip].Name))}", 0, 6, c.Wide - 36, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, ready ? "Çantanda hazır" : kept ? "Zulanda var, çantana al" : "Elinde uygun mal yok", 0, -20, c.Wide - 36, 24, 15, ready || kept ? green : soft, TextAnchor.MiddleLeft);
                if (!o.taken)
                    ScreenKit.Btn(it, 0, -62, c.Wide - 28, 46, "Siparişi al", ScreenKit.Hex("1F9A5A"), () =>
                    {
                        if (!S.TakeOrder(o)) { Snack($"Aynı anda en çok {CareerState.MostTaken} sipariş alınır.", true); return; }
                        CareerMode.Save();
                        BuyersApp();
                        Snack("Sipariş senin. Vaktinde götürürsen fazlasını öder.");
                    }, 19, 14);
                else Way(it, c, o.buyer, -62, ready ? "Yol tarifi" : kept ? "Yol tarifi  ·  önce zulaya uğra" : "Yol tarifi  ·  önce mal hazırla");
            }
        }

        void Way(Transform p, Column c, int buyer, float y, string label = "Yol tarifi")
        {
            var b = CareerState.Buyers[buyer];
            ScreenKit.Btn(p, 0, y, c.Wide - 28, 46, label, ScreenKit.Hex("2A7AE0"), () =>
            {
                CityMap.Aim(b.Name, b.X, b.Z);
                Close();
                Runner.Ui.Toast($"Yol çizildi: {b.Name}");
            }, 18, 14).Enabled = RichCity.Joined(S.Place);
        }

        int bookFrom;

        // Defter: önce tanıdıklar (hatırına göre), sonra tanışılabilecekler, en sonda ünü bekleyenler.
        void Book(Column c)
        {
            var ids = new List<int>();
            for (int i = 0; i < CareerState.BuyerCount; i++) ids.Add(i);
            int Rank(int i) => S.Knows(i) ? 1000 - S.Regard(i) : S.BuyerOpen(i) ? 2000 + i : 3000 + CareerState.Buyers[i].Fame;
            ids.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            foreach (int id in ids)
            {
                var b = CareerState.Buyers[id];
                bool known = S.Knows(id), open = S.BuyerOpen(id);
                if (!open)
                {
                    var shut = c.Card(62, new Color(1, 1, 1, .04f));
                    ScreenKit.Txt(shut, $"{b.Name}  ·  {Lang.T("Ün")} {b.Fame}", 0, 0, c.Wide - 36, 28, 17, soft, TextAnchor.MiddleLeft);
                    continue;
                }
                var it = c.Card(known ? 206 : 158, card);
                float top = known ? 74 : 50;
                Face(it, b.Name, Hue(b.Name), -c.Wide / 2 + 46, top - 12, 60);
                ScreenKit.Txt(it, b.Name, 44, top, c.Wide - 124, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                bool here = S.BuyerOut(id);
                ScreenKit.Txt(it, $"{Lang.T(RichCity.NameAt(b.X, b.Z) ?? "RichCity")}  ·  {b.From:00}:00 – {b.To % 24:00}:00", 44, top - 27, c.Wide - 124, 26, 16, here ? green : soft, TextAnchor.MiddleLeft);
                if (known)
                {
                    float w = c.Wide - 36, k = S.Regard(id) / 100f;
                    ScreenKit.Plate(it, 0, 16, w, 10, new Color(1, 1, 1, .12f), 5);
                    if (k > 0) ScreenKit.Plate(it, -w / 2 + w * k / 2, 16, Mathf.Max(10, w * k), 10, ScreenKit.Hex("FF6A5A"), 5);
                    if (S.Lured(id)) ScreenKit.Txt(it, "Siyah İnci'den alıyor", w * .3f, 74, w * .4f, 24, 14, ScreenKit.Hex("C48AFF"), TextAnchor.MiddleRight, true);
                    int seen = S.KnownLikes(id);
                    string tastes = Lang.T(CareerState.BrewNames[(int)b.Likes]);
                    foreach (var t in b.Feels) tastes += "  ·  " + ((seen >> (int)t & 1) == 1 ? Lang.T(CareerState.Trips[(int)t].Name) : "?");
                    ScreenKit.Txt(it, tastes, 0, -10, w, 26, 16, Color.white, TextAnchor.MiddleLeft);
                    ScreenKit.Txt(it, S.Appetite(id) > 0 ? $"Bugün {S.Appetite(id)} paket alır" : "Bugünlük aldı", 0, -34, w, 24, 15, soft, TextAnchor.MiddleLeft);
                }
                else ScreenKit.Txt(it, "Tanışmadınız: bir paket tattır.", 0, -8, c.Wide - 36, 24, 15, soft, TextAnchor.MiddleLeft);
                Way(it, c, id, known ? -72 : -46);
            }
        }
    }
}
