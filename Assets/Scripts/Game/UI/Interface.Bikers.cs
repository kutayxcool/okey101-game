using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Motorcularla konuşma ve toplu satış. Fiyatı onlar söyler, pazarlık yoktur.
    public sealed partial class Interface
    {
        static readonly string[] bikerTalk =
        {
            "Yol uzun, mola kısa. Çantanda ne var, göster bakalım.", "Geçen sefer aldığımız mal iki tepe gitti, üçüncüde güldürdü. Yine var mı?", "Biz pazarlık bilmeyiz, gaz biliriz. Fiyat belli, uyarsa ver."
        };

        internal void BikerTalk(string say = null)
        {
            var s = CareerMode.State;
            string wish = Lang.T(CareerState.Trips[(int)s.BikerWish].Name);
            var lines = new List<string> { say ?? (s.BikerRoom == 0 ? "Heybeler doldu, eline sağlık. Üç gün sonra başka yerde görüşürüz." : bikerTalk[s.Data.day / CareerState.BikerEvery % bikerTalk.Length]) };
            if (say == null && s.BikerRoom > 0) lines.Add($"Bugün canımız {wish} çekiyor. O hâli taşıyan malın paketine fazla veririz.");
            Talk(CareerState.BikerNames[0], CareerState.BikerClub, lines, () => CityBikers.Current ? CityBikers.Current.Face : HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward * 2,
                new TalkOption("Mal göster", () => BikerPage(), "24563A", off: s.BikerRoom == 0 || s.CarryCount == 0, note: s.CarryCount == 0 ? "Çantan boş" : null),
                new TalkOption("Yolunuz açık olsun", CloseCareerPage));
        }

        long bikerPaid;
        int bikerPacks, bikerTrips;

        /// <summary>Solda çanta: tek tek ya da hepsi verilir. Sağda aradıkları hâl, kalan yer ve bugünkü hesap.</summary>
        internal void BikerPage(bool again = false)
        {
            var s = CareerMode.State;
            if (!again) (bikerPaid, bikerPacks, bikerTrips) = (0, 0, 0);
            var p = CareerPaper(1100, 690, CareerState.BikerClub, BikerDone);
            bagFrom = PackPage(bagFrom, s.Carry);
            NoteLabel(p, $"Çantan  ·  {s.CarryCount} / {s.CarryRoom}", -248, 214, 23, 520, NotebookRed, 34, FontStyle.Bold);
            PackRows(p, s.Carry, -248, bagFrom, "Çantan boş. Zuladan mal al.", s.BikerPrice, null, false, (r, g, n) =>
            {
                int had = s.CarryCount, pay = s.SellBikers(r, g, n);
                if (pay == 0) { Toast(s.BikersOut ? "Bugünlük bu kadar alırlar." : "Motorcular yola çıktı."); return; }
                (bikerPaid, bikerPacks, bikerTrips) = (bikerPaid + pay, bikerPacks + had - s.CarryCount, s.RecipeBook[r].trips);
                ScreenSound.Play("para", .8f);
                careerRunner.MoneyChanged();
                CareerMode.Save();
                BikerPage(true);
            }, s.BikerRoom > 0, to => { bagFrom = to; BikerPage(true); });

            var wish = CareerState.Trips[(int)s.BikerWish];
            var card = Surface(p, 312, 74, 380, 256, "FFFDF2A8", radius: 14, rimHex: "8A6A4066", gradient: .03f);
            NoteLabel(card, "Bugün aradıkları", 0, 94, 19, 340, NotebookRed, 28, FontStyle.Bold);
            var chip = Surface(card, 0, 50, 240, 44, wish.Color.ToString("X6") + "FF", radius: 22, rimHex: "00000033", gradient: .16f);
            Label(chip, wish.Name, 0, 0, 22, 224, Dark(wish.Color) ? "FFFFFF" : "2A1A0C", 36, FontStyle.Bold);
            NoteLabel(card, $"Bu hâli taşıyan mala %{Mathf.RoundToInt(CareerState.BikerLove * 100 - 100)} fazla verirler, ötekine %{Mathf.RoundToInt(100 - CareerState.BikerPlain * 100)} az.", 0, -4, 16, 340, NotebookInk, 62, FontStyle.Italic);
            NoteLabel(card, $"Heybe  ·  {CareerState.BikerMost - s.BikerRoom} / {CareerState.BikerMost}", 0, -62, 18, 340, NotebookDeep, 26, FontStyle.Bold);
            Surface(card, 0, -90, 320, 16, "00000022", radius: 8, rimHex: "8A6A4066", gradient: 0);
            float full = (CareerState.BikerMost - s.BikerRoom) / (float)CareerState.BikerMost;
            if (full > 0) Surface(card, -160 + 160 * full, -90, Mathf.Max(16, 320 * full), 16, "2F8A4AFF", radius: 8, rimHex: "00000022", gradient: .2f);
            if (bikerPacks > 0)
            {
                NoteLabel(p, $"{bikerPacks} {Lang.T("paket")}  ·  {Cash(bikerPaid)}", 312, -96, 28, 380, NotebookGreen, 40, FontStyle.Bold);
            }
            else NoteLabel(p, "Pazarlık yok: yandaki okla bir paket, çift okla hepsini ver.", 312, -96, 17, 360, NotebookMuted, 50, FontStyle.Italic);
            Action(p, bikerPacks > 0 ? "Hayırlı yolculuklar" : "Geri", -180, BikerDone, x: 312, w: 280, bg: bikerPacks > 0 ? Pine : Crimson, h: 50, fontSize: 20);

            static bool Dark(int c) => (c >> 16 & 255) * 3 + (c >> 8 & 255) * 6 + (c & 255) < 1450;
        }

        // Sayfa kapanınca üçü birden tadına bakar.
        void BikerDone()
        {
            if (bikerPacks == 0) { BikerTalk(); return; }
            CloseCareerPage();
            CityBikers.Current?.Taste(bikerTrips);
            Toast($"Motorcular {bikerPacks} paket aldı: {Cash(bikerPaid)}");
            bikerPacks = 0;
        }
    }
}
