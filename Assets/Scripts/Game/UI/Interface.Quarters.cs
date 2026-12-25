using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Semt adamlarıyla konuşma, onlara mal verme ve mekândaki el emeği vitrini.
    public sealed partial class Interface
    {
        static Func<Vector3> SellerFace(int id) => () => CitySellers.Current && CitySellers.Current.Shown(id) is { } o ? o.F.Frame.position + Vector3.up * 1.55f : HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward;
        static readonly string[] sellerNews =
        {
            "Bugün millet {0} soruyor, elinde varsa getir.", "Şu köşede dururken üç kişi seni sordu. Adın dolaşıyor.", "Mal güzel olunca iş kendi yürüyor patron, sen pişirmeye bak.", "Ucuz malı herkes satar. Sen bana hâli çok olanından getir."
        };

        /// <summary>Semt adamıyla konuşma: önce yanına alınır, sonra mal verilir ve hesabı toplanır.</summary>
        internal void SellerTalk(int id, string say = null)
        {
            var s = CareerMode.State;
            var k = CareerState.Sellers[id];
            s.SellersRun();
            string trade = CareerState.QuarterNames[(int)k.Area];
            if (!s.Works(id))
            {
                bool known = s.Sway(k.Area) >= CareerState.SellerSway;
                var lines = new List<string> { k.Line };
                lines.Add(known ? $"Başlamak için {Cash(k.Fee)} isterim. Sattığımın yüzde {k.Cut} kadarı da benim." : $"Ama önce bu semtte adın duyulsun: nüfuzun {CareerState.SellerSway} olsun, şimdi {s.Sway(k.Area)}. Müşterilere mal sat, sonra konuşalım.");
                Talk(k.Name, trade, lines, SellerFace(id),
                    new TalkOption($"Yanıma al  ·  {Cash(k.Fee)}", () =>
                    {
                        if (!s.Hire(id)) { Toast("Paran yetmiyor."); return; }
                        ScreenSound.Play("para", .8f);
                        careerRunner.MoneyChanged();
                        CareerMode.Save();
                        SellerTalk(id, "Tamamdır patron! Tablam hazır, malı ver yeter.");
                    }, "24563A", off: !s.CanHire(id)),
                    new TalkOption("Kolay gelsin", CloseCareerPage));
                return;
            }
            var o = s.Seller(id);
            int left = s.SellerStock(id);
            say ??= o.owed + o.under > 0 ? $"Hesabın hazır: {Cash(o.owed + o.under)}. Elimde {left} paket kaldı." : left == 0 ? "Elimde mal yok patron. Bir şeyler bırak da boş durmayayım." : $"İş yolunda, {left} paket elimde. Bugün {o.today} sattım.";
            Talk(k.Name, trade, new[] { say }, SellerFace(id),
                new TalkOption($"Hesabı al  ·  {Cash(o.owed + o.under)}", () =>
                {
                    long got = s.Collect(id);
                    if (got <= 0) return;
                    ScreenSound.Play("para", .9f);
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    SellerTalk(id, "Say istersen, kuruşu kuruşuna.");
                }, "24563A", note: o.under > 0 ? $"{Cash(o.under)} {Lang.T("kayıt dışı")}" : null, off: o.owed + o.under <= 0),
                new TalkOption("Mal ver ya da al", () => SellerPage(id), "1F4F6A", off: s.CarryCount == 0 && left == 0),
                new TalkOption("Ne var ne yok?", () => Talk(k.Name, trade, new[] { SellerNews(id) }, SellerFace(id), new TalkOption("Geri dön", () => SellerTalk(id)), new TalkOption("Eyvallah", CloseCareerPage))),
                new TalkOption("Kolay gelsin", CloseCareerPage));
        }

        // Semtin müşterilerinden birinin sevdiği malı söyler; öteki günler laf olsun diye konuşur.
        static string SellerNews(int id)
        {
            var s = CareerMode.State;
            string line = sellerNews[(s.Data.day + id) % sellerNews.Length];
            var fans = new List<int>();
            for (int i = 0; i < CareerState.BuyerCount; i++) if (CareerState.QuarterOf(i) == CareerState.Sellers[id].Area) fans.Add(i);
            return line.Replace("{0}", CareerState.BrewNames[(int)CareerState.Buyers[fans[(s.Data.day * 3 + id) % fans.Count]].Likes]);
        }

        int sellerFrom;

        /// <summary>Solda çanta, sağda satıcının elindeki mal.</summary>
        internal void SellerPage(int id)
        {
            var s = CareerMode.State;
            var k = CareerState.Sellers[id];
            var goods = s.Seller(id).goods;
            var p = CareerPaper(1180, 690, k.Name, () => SellerTalk(id));
            void Again() { CareerMode.Save(); SellerPage(id); }
            (bagFrom, sellerFrom) = (PackPage(bagFrom, s.Carry), PackPage(sellerFrom, goods));
            NoteLabel(p, $"Çantan  ·  {s.CarryCount} / {s.CarryRoom}", -288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            NoteLabel(p, $"Elindeki  ·  {s.SellerStock(id)} / {k.Room}", 288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            PackRows(p, s.Carry, -288, bagFrom, "Çantan boş. Zuladan mal al.", o => s.SellerShare(id, o), null, false, (r, g, n) => { if (s.Supply(id, r, g, n) == 0 && s.IsHot(r)) Toast("Dükkânın tezgâhına kaçak mal konmaz."); Again(); }, s.SellerStock(id) < k.Room, to => { bagFrom = to; SellerPage(id); });
            PackRows(p, goods, 288, sellerFrom, "Elinde mal yok. Soldan ver.", o => s.SellerShare(id, o), null, true, (r, g, n) => { s.TakeBack(id, r, g, n); Again(); }, s.CarryCount < s.CarryRoom, to => { sellerFrom = to; SellerPage(id); });
            NoteLabel(p, $"Fiyatlar sana kalandır. Saatte ortalama {s.SellerPace(id):0.0} paket satar, {k.From:00}:00 – {k.To % 24:00}:00 arası çalışır.", -120, -286, 16, 800, NotebookMuted, 40, FontStyle.Italic);
            Action(p, "Geri", -286, () => SellerTalk(id), x: 420, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }

        int caseFrom;

        /// <summary>Mekândaki el emeği vitrini: solda çanta, sağda vitrin.</summary>
        internal void CasePage(Venue v)
        {
            var s = CareerMode.State;
            var p = CareerPaper(1180, 690, "El Emeği Vitrini", CloseCareerPage);
            void Again() { CareerMode.Save(); CasePage(v); }
            (bagFrom, caseFrom) = (PackPage(bagFrom, s.Carry), PackPage(caseFrom, v.Case));
            NoteLabel(p, $"Çantan  ·  {s.CarryCount} / {s.CarryRoom}", -288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            NoteLabel(p, $"Vitrin  ·  {v.CaseCount} / {Venue.CaseRoom}", 288, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            PackRows(p, s.Carry, -288, bagFrom, "Çantan boş. Zuladan mal al.", v.CasePrice, null, false, (r, g, n) => { if (v.FillCase(r, g, n) == 0 && s.IsHot(r)) Toast("Vitrine kaçak mal konmaz, fatura soran olur."); Again(); }, v.CaseCount < Venue.CaseRoom, to => { bagFrom = to; CasePage(v); });
            PackRows(p, v.Case, 288, caseFrom, "Vitrin boş. Soldan mal koy.", v.CasePrice, null, true, (r, g, n) => { v.EmptyCase(r, g, n); Again(); }, s.CarryCount < s.CarryRoom, to => { caseFrom = to; CasePage(v); });
            NoteLabel(p, v.D.today.crafts > 0 ? $"Bugün {v.D.today.crafts} paket gitti, kasaya {Cash(v.D.today.crafted)} girdi." : "Dükkân açıkken gelenler kendiliğinden alır, parası kasaya girer.", -120, -286, 16, 800, NotebookMuted, 40, FontStyle.Italic);
            Action(p, "Kapat", -286, CloseCareerPage, x: 420, w: 180, bg: Crimson, h: 40, fontSize: 17);
        }
    }
}
