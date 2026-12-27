using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Siyah İnci'nin adamlarıyla konuşma: tezgâh başı, yolda mal isteme, anlaşma ve kavganın sonucu.
    public sealed partial class Interface
    {
        static readonly string[] pearlTalk =
        {
            "Patron diyor ki, iki ocak bir şehre çok. Hangisi söner sence?", "Bizim mal parlak kâğıtta. Seninkini kim sarıyor, bakkal mı?", "Ucuza veriyoruz, çünkü acelemiz yok. Senin var.",
            "Müşterilerinden biri dün buradaydı. Adını söylemem, ayıp olur."
        };

        static Func<Vector3> PearlFace(Quarter q) => () => CityPearl.Current && CityPearl.Current.Man(q) is { } f && f.Frame ? f.Frame.position + Vector3.up * 1.55f
            : HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward * 2;

        /// <summary>Tezgâhın başındaki adamla konuşma.</summary>
        internal void PearlTalk(Quarter q, string say = null)
        {
            var s = CareerMode.State;
            var man = CareerState.PearlMen[(int)q];
            string role = $"{Lang.T("Siyah İnci")}  ·  {Lang.T(CareerState.QuarterNames[(int)q])}";
            if (s.Dealt)
            {
                Talk(man.Name, role, new[] { say ?? $"Ortak sayılırız artık. Payımız yüzde {s.DealCut}, bugüne kadar {Cash(s.DealPaid)} geldi. Kimse yolunu kesmez." }, PearlFace(q),
                    new TalkOption("İyi günler", CloseCareerPage),
                    new TalkOption("Anlaşmayı boz", () =>
                    {
                        s.BreakDeal();
                        CareerMode.Save();
                        PearlTalk(q, "Demek öyle. Bu lafı patrona ben iletirim, sen de arkanı kolla.");
                    }, "7A2418"));
                return;
            }
            var lines = new List<string> { say ?? man.Line };
            if (say == null) lines.Add(pearlTalk[(s.Data.day + (int)q) % pearlTalk.Length]);
            var options = new List<TalkOption>();
            if (s.PearlOffer) options.Add(new TalkOption("Anlaşmayı konuşalım", () => DealTalk(q), "1F4F6A"));
            options.Add(new TalkOption("Tezgâhı topla, yoksa ben toplarım!", () => FightTalk(q), "7A2418"));
            if (s.CanSnitch(q)) options.Add(new TalkOption("Polisi arıyorum!", () => Snitch(q), "1F4F6A", note: "devriye buraya gelir"));
            options.Add(new TalkOption("Kolay gelsin", CloseCareerPage, "5A4430"));
            Talk(man.Name, role, lines, PearlFace(q), options.ToArray());
        }

        // İhbar: satıcı bavulunu kapıp kaçar; gelen devriye oyuncunun çantasını da merak eder.
        void Snitch(Quarter q)
        {
            if (!CareerMode.State.Snitch(q)) return;
            CareerMode.Save();
            CloseCareerPage();
            CityPearl.Current?.Bolt(q);
            Toast($"{CareerState.PearlMen[(int)q].Name}: “{Lang.T("İspiyoncu! Bu iş burada bitmez, görürsün sen!")}”");
        }

        // Kavga öncesi: dövüşmek ya da geçmek. Geçen, kazanınca yarısını alır.
        void FightTalk(Quarter q)
        {
            var s = CareerMode.State;
            var man = CareerState.PearlMen[(int)q];
            Talk(man.Name, "Siyah İnci", new[] { "Vay, dili de varmış. Sıva kolları o zaman, bakalım yumruğun da var mı." }, PearlFace(q),
                new TalkOption("Dövüş", () => Ring(q, false), "7A2418"),
                new TalkOption("Geç  ·  yarı kazanç", () => Ring(q, true), "5A4430", note: $"%{s.BrawlOdds(q)}"),
                new TalkOption("Vazgeç", CloseCareerPage, "4A4038"));
        }

        void Ring(Quarter q, bool skip)
        {
            CloseCareerPage();
            CityPearl.Current?.Fight(q, skip);
        }

        /// <summary>Yolu kesilen oyuncu: malın üçte biri, parası, laf ya da yumruk.</summary>
        internal void TollTalk(Quarter q, string say = null, bool talked = false)
        {
            var s = CareerMode.State;
            var man = CareerState.PearlMen[(int)q];
            int packs = s.TollPacks, price = s.TollPrice;
            void Done(string line) => Talk(man.Name, "Siyah İnci", new[] { line }, PearlFace(q), new TalkOption("Yoluma gideyim", CloseCareerPage));
            Talk(man.Name, "Siyah İnci", new[] { say ?? "Bu semtten geçen malın üçte biri bizimdir. Çantayı şöyle bir aç bakalım." }, PearlFace(q),
                new TalkOption($"Malı ver  ·  {packs} {Lang.T("paket")}", () =>
                {
                    s.GiveToll(q);
                    CareerMode.Save();
                    ScreenSound.Play("klik", .7f);
                    Done("Akıllı adamsın. Yarın yine bekleriz.");
                }, "5A4430"),
                new TalkOption($"Parasını ver  ·  {Cash(price)}", () =>
                {
                    if (!s.PayToll(q)) { TollTalk(q, "Cebin boş. O zaman malla ödersin.", talked); return; }
                    CareerMode.Save();
                    careerRunner.MoneyChanged();
                    ScreenSound.Play("para", .7f);
                    Done("Para konuşur, biz susarız. Geç bakalım.");
                }, "5A4430", off: s.Money < price),
                new TalkOption("Lafla geçiştir", () =>
                {
                    if (UnityEngine.Random.Range(0, 100) < s.TollOdds) Done("Doğru söylüyorsun, sen eski esnafsın. Görmedim say, geç.");
                    else TollTalk(q, "Güzel anlattın ama karnım tok. Mal mı, para mı?", true);
                }, "1F4F6A", note: $"%{s.TollOdds}", off: talked),
                new TalkOption("Yumruğunu göster", () => FightTalk(q), "7A2418"));
        }

        void DealTalk(Quarter q, string say = null)
        {
            var s = CareerMode.State;
            var man = CareerState.PearlMen[(int)q];
            Talk(man.Name, "Siyah İnci", new[] { say ?? $"Satıcılarının topladığının yüzde {CareerState.PearlCut} kadarı bizim olur. Yolunu kesmeyiz, müşterine karışmayız, tezgâh da büyütmeyiz." }, PearlFace(q),
                new TalkOption($"Anlaştık  ·  %{CareerState.PearlCut}", () => Shake(q, s.TakeDeal()), "24563A"),
                new TalkOption($"%{CareerState.PearlLess} olsun", () =>
                {
                    if (s.Haggle(UnityEngine.Random.value)) Shake(q, true);
                    else DealTalk(q, "O kadarına patron güler. Yüzde yirmi, ya da bildiğin gibi.");
                }, "1F4F6A", note: $"%{s.TollOdds} {Lang.T("olasılık")}", off: !s.CanHaggle),
                new TalkOption("İstemem", () =>
                {
                    s.RefuseDeal();
                    CareerMode.Save();
                    PearlTalk(q, "Sen bilirsin. Sonra teklif etmedi deme.");
                }, "7A2418"));
        }

        void Shake(Quarter q, bool ok)
        {
            if (!ok) return;
            CareerMode.Save();
            ScreenSound.Play("kasa", .8f);
            PearlTalk(q, "El sıkıştık. Müşterilerin de sana döner, bugünden tezi yok.");
        }

        /// <summary>Kavganın sonu: ne kazanıldı, ne gitti.</summary>
        internal void BrawlPage(Quarter q, bool won, bool skipped, int money, int packs)
        {
            var s = CareerMode.State;
            string area = CareerState.QuarterNames[(int)q];
            var p = CareerPaper(660, 470, won ? "Tezgâh Devrildi!" : "Yere Serildin", CloseCareerPage);
            NoteLabel(p, won ? skipped ? "İtiş kakış arasında tezgâh devrildi. Yarın yine kurarlar." : $"{CareerState.PearlMen[(int)q].Name} arkasına bakmadan kaçtı. Üç gün bu semte uğrayamazlar."
                : packs > 0 ? "Gözünü açtığında çantan hafiflemişti." : "Gözünü açtığında adam tezgâhının başına dönmüştü.", 0, 96, 19, 560, NotebookInk, 60, FontStyle.Italic);
            if (won) CareerRow(p, 34, "Tezgâhtan kalan", Cash(money), NotebookGreen, 480);
            else if (packs > 0) CareerRow(p, 34, "Giden mal", $"{packs} {Lang.T("paket")}", NotebookRed, 480);
            CareerRow(p, -6, area, $"{Lang.T("Siyah İnci")} %{s.Grip(q)}", won ? NotebookGreen : NotebookRed, 480);
            if (won && !skipped) CareerRow(p, -46, "Ün", "+1", NotebookGreen, 480);
            CareerLine(p, won ? "Semtte mal sattıkça ağırlıkları daha da azalır." : "Mal sattıkça da ağırlıkları azalır, tek yol yumruk değil.", -94, 17, 540, NotebookMuted, FontStyle.Italic);
            Action(p, "Tamam", -154, CloseCareerPage, x: 0, w: 220, bg: won ? Pine : Crimson, h: 48, fontSize: 20);
        }
    }
}
