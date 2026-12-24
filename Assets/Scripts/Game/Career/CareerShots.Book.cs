using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Cep Defteri (başarımlar, yetenekler), kupa vitrini, borsa ve pokerde blöf okuma. defter:0 sayfalar, defter:1 poker masası.
    internal static partial class CareerShots
    {
        static IEnumerator BookTour()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            WaitForSecondsRealtime Rest(float t = .4f) => new(t);
            if (picks == null || System.Array.IndexOf(picks, 0) >= 0)
            {
                data.minute = 14 * 60;
                // Boş vitrin ve boş defter.
                yield return View("d0_bos_vitrin", H(-1.1f, 1.62f, -2.1f), H(-.42f, 1.0f, -4.3f));
                ui.CareerBook(0);
                yield return Rest();
                yield return Shot("d1_hesap_bos");
                ui.CareerBook(1, 0);
                yield return Rest();
                yield return Shot("d2_basarim_bos");
                ui.CareerBook(2);
                yield return Rest();
                yield return Shot("d3_yetenek_bos");
                ui.CloseCareerPage();

                // Tek başarım: kart üstten iner.
                int had = s.BadgeCount;
                data.money = 12000;
                data.streak = 0;
                yield return Until(() => s.BadgeCount > had, 4);
                yield return Rest(1.1f);
                yield return Shot("d4_kart");
                Check(s.BadgeCount > had, $"başarım verildi: {s.BadgeCount}");

                // Çok ilerlemiş kayıt.
                data.money = 640000;
                data.fame = 720;
                data.paidWeeks = 3;
                data.topTitle = s.Title;
                for (int i = 0; i < data.deeds.Length; i++) data.deeds[i] = i % 4 == 3 ? 3 : 12000;
                for (int g = 0; g < data.gameWins.Length; g++) data.gameWins[g] = 2 + g;
                Runner.MoneyChanged();
                yield return Until(() => s.BadgeCount > 12, 4);
                yield return Rest(6);
                yield return Shot("d5_kart_toplu");
                for (int i = 0; i < SkillTree.All.Length; i++) if (s.CanLearn((Skill)i, out _) && i != (int)Skill.CoolHead) s.Learn((Skill)i);
                Runner.MoneyChanged();
                Check(s.SkillCount > 3, $"yetenek {s.SkillCount}, kalan puan {s.SkillPoints}");
                for (int g = 0; g < CareerBadges.Groups.Length; g++)
                {
                    ui.CareerBook(1, g);
                    yield return Rest(.25f);
                    yield return Shot($"d6_basarim_{g}");
                }
                ui.CareerBook(2);
                yield return Rest(.25f);
                yield return Shot("d7_yetenek");
                foreach (int k in new[] { (int)Skill.CoolHead, (int)Skill.Known, (int)Skill.Sleepless })
                {
                    ui.SkillPage(k);
                    yield return Rest(.25f);
                    yield return Shot($"d7_yetenek_{k}");
                }
                for (int i = 0; i < 3; i++) s.BuyShare(i * 2, 20, out _);
                ui.CareerBook(0);
                yield return Rest(.25f);
                yield return Shot("d8_hesap");
                ui.CloseCareerPage();
                yield return Rest(4);
                yield return View("d9_vitrin", H(-1.1f, 1.62f, -2.1f), H(-.42f, 1.0f, -4.3f));
                yield return View("d9_vitrin_yakin", H(-.42f, 1.55f, -3.1f), H(-.42f, 1.15f, -4.3f));
                yield return View("d9_salon", H(-3.6f, 1.62f, -.6f), H(-.6f, 1.0f, -4.2f));
                Look(H(-.42f, 1.62f, -3.2f), H(-.42f, 1.15f, -4.3f));
                yield return Rest();
                Check(Prompted().Contains("Kupa vitrini"), $"vitrin yazısı: {Prompted()}");
                yield return Runner.Phone.MarketParade(Shot, Check);
            }
            if (picks == null || System.Array.IndexOf(picks, 1) >= 0)
            {
                data.fame = 720;
                s.AddFame(1);
                if (!s.Has(Skill.BluffReader)) Check(s.Learn(Skill.BluffReader), $"blöf okuma öğrenildi, puan {s.SkillPointsEarned}");
                yield return Arrive(CareerPlace.Beylerbeyi);
                data.minute = 21 * 60;
                data.cellarSeen = true;
                data.raidDay = 0;
                int right = 0, wrong = 0, nights = 0;
                tellWatch = c =>
                {
                    if (c?.tells == null) return;
                    foreach (int t in c.tells) { if (t > 0) right++; else if (t < 0) wrong++; }
                    nights++;
                };
                yield return CasinoTableTour(RoomRules.Poker, CareerVenue.Cellar, "e");
                tellWatch = null;
                Check(right + wrong > 0, $"yüz okundu: rahat {right}, gergin {wrong}, bakış {nights}");
            }
        }

        static System.Action<CasinoInfo> tellWatch;
        static bool tellShot;
    }
}
