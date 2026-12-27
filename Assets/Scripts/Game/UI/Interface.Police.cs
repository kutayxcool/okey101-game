using System;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Trafik cezası kâğıdı: öde, rica et; alkollüysen motor çekilir, fazlası nezarethanedir.
    public sealed partial class Interface
    {
        static readonly System.Random policeLuck = new();

        internal void PolicePage(CityPolice police)
        {
            var s = CareerMode.State;
            bool drunk = police.Kind == StopKind.Drunk;
            var ride = CityRides.Riding;
            if (police.Kind == StopKind.Goods) { Bag(); return; }
            if (drunk && !s.OverDrunk)
            {
                var ok = CareerPaper(560, 300, "Polis çevirmesi", () => Done(0));
                CareerLine(ok, $"Alkolmetre: {s.Drunk / 40f:0.00} promil", 44, 26, 480, NotebookInk, FontStyle.Bold);
                CareerLine(ok, ride != null && CareerState.RideModels[ride.model].Kind == RideKind.Motor ? "“Temiz. Kaskın da başında, aferin. İyi yolculuklar.”" : "“Temiz. Evraklar da tamam, iyi yolculuklar.”", -4, 20, 480, NotebookInk, FontStyle.Italic);
                Action(ok, "Sağ ol memur bey", -98, () => Done(0), x: 0, w: 260, bg: Pine, h: 48, fontSize: 19);
                return;
            }
            int fine = s.StopFine(police.Kind, police.Seen, police.Limit);
            Sheet(fine, null);

            void Sheet(int now, string said)
            {
                var p = CareerPaper(700, 440, drunk ? "Alkollü araç kullanma" : "Hız cezası", () => Pay(now));
                if (drunk)
                {
                    CareerLine(p, $"Alkolmetre: {s.Drunk / 40f:0.00} promil", 116, 26, 560, NotebookRed, FontStyle.Bold);
                    CareerLine(p, s.Drunk >= CareerState.CellDrunk ? "“Ayakta zor duruyorsun. Bu gece misafirimizsin.”" : "“Bu hâlde yola çıkılmaz. Aracın sanayiye çekilecek.”", 72, 20, 560, NotebookInk, FontStyle.Italic);
                }
                else
                {
                    CareerLine(p, $"Radar: {Mathf.RoundToInt(police.Seen)} km/sa  ·  sınır {police.Limit}", 116, 26, 560, NotebookRed, FontStyle.Bold);
                    CareerLine(p, said ?? "“Ağır ol, kahve kaçmıyor. Ehliyet, ruhsat, bir de imza.”", 72, 20, 560, NotebookInk, FontStyle.Italic);
                }
                CareerLine(p, $"Ceza  {Cash(now)}", 14, 34, 560, NotebookDeep, FontStyle.Bold);
                if (s.Money < now) CareerLine(p, "Cebindeki yetmezse kalanı plakana yazılır, sabah kesilir.", -30, 17, 560, NotebookInk, FontStyle.Normal);
                bool ask = !drunk && said == null && s.CanPlead;
                Action(p, $"Öde  {Cash(now)}", -100, () => Pay(now), x: ask ? -140 : 0, w: 250, bg: Pine, h: 50, fontSize: 20);
                if (!ask) return;
                Action(p, $"Rica et  (%{s.PleadChance})", -100, () =>
                {
                    var (heard, next) = s.Plead(now, policeLuck);
                    Sheet(next, heard ? "“Hadi bu seferlik yarısını yazdım. Bir daha görmeyeyim.”" : "“Bir de pazarlık mı yapıyorsun? Üstüne yazdım.”");
                }, x: 140, w: 250, bg: Walnut, h: 50, fontSize: 20);
            }

            // Kaçak ihbarı: çanta aranır; mal çıkarsa araç da sanayiye çekilir.
            void Bag() => SearchTalk(false, () => HouseMode.Root.TransformPoint(police.At + Vector3.up * 1.4f), _ =>
            {
                police.Over();
                if (!s.Police.towed) return;
                s.Police.towed = false;
                CityRides.Current.Dismount();
                if (ride != null) CityWorks.Current.Bring(ride);
            });

            void Pay(int now)
            {
                int paid = s.PayStop(now);
                Done(paid);
                careerRunner.MoneyChanged();
                // Ceza yazarken çantaya da göz atabilir.
                if (!drunk && s.CarryCount > 0 && UnityEngine.Random.value < (s.HotCarried > 0 ? .35f : .2f)) { Bag(); return; }
                if (!drunk) { Toast(paid < now ? $"{Cash(paid)} ödedin, kalan {Cash(now - paid)} plakana yazıldı." : $"{Cash(paid)} ceza ödedin."); return; }
                CityRides.Current.Dismount();
                if (ride != null) CityWorks.Current.Bring(ride);
                if (s.Drunk >= CareerState.CellDrunk) careerRunner.Arrest(now);
                else Toast("Aracın sanayiye çekildi. Ayılınca garajdan alırsın.");
            }

            void Done(int paid)
            {
                CloseCareerPage();
                police.Over();
                CareerMode.Save();
            }
        }
    }
}
