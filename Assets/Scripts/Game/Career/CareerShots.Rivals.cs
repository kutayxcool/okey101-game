using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // kogus: nezarethane gecesi. sampiyona: 0 kayıt ve sahne, 1 maç ve kupa, 2 kupayı başkası alınca. rakip: 0 dükkân, 1 hamleler, 2 tavla ve barış.
    internal static partial class CareerShots
    {
        static bool Picked(int n) => picks == null || System.Array.IndexOf(picks, n) >= 0;
        static WaitForSecondsRealtime Pause(float t = .5f) => new(t);

        // Masaya oturur, maçı kendiliğinden bitirir ve kalkar.
        static IEnumerator PlayBout(Bout b, string key)
        {
            var app = Bootstrap.Current;
            var s = CareerMode.State;
            app.UI.BoutPanel(b);
            yield return Pause();
            yield return Shot(key + "_sayfa");
            app.UI.CloseCareerPage();
            string rival = s.BoutRival(b);
            int round = s.City.round;
            long before = s.Data.money;
            Runner.SitBout(b);
            yield return Seated();
            Check(CareerMode.AtTable && app.View != null && app.View.game == s.BoutGame(b), $"{b} masası açıldı, oyun {RoomRules.GameNames[s.BoutGame(b)]}");
            if (!CareerMode.AtTable) yield break;
            bool named = false;
            foreach (var c in app.View.chairs) named |= c != null && c.name == rival;
            Check(named, "rakip karşıda: " + rival);
            yield return Pause(3);
            yield return Shot(key + "_masa");
            Match.AutoplayHumans = true;
            yield return Finish(app);
            Match.AutoplayHumans = false;
            Check(!s.Seated, $"maç bitti: {Runner.CupLine}, para {before} → {s.Data.money}, tur {round} → {s.City.round}");
            yield return Pause(2);
            yield return Shot(key + "_sonuc");
            app.Leave();
            yield return Seated();
            Check(!CareerMode.AtTable && s.Bouting == Bout.None, "masadan kalkıldı");
            yield return Pause(1);
        }

        // ---------- Koğuş ----------

        static IEnumerator CellTour()
        {
            var s = CareerMode.State;
            var data = s.Data;
            static Vector3 N(float x, float y, float z) => Nezarethane.Offset + new Vector3(x, y, z);
            data.money = 60000;
            data.minute = 22 * 60 + 20;
            Runner.Arrest(4000);
            yield return Until(() => !Runner.Busy, 15);
            Check(s.InCell && Runner.Places.Current == CareerPlace.Cell, $"koğuşa girildi, saat {s.Clock}");
            yield return Pause(1);
            yield return Shot("n0_giris");
            yield return View("n1_masa", N(1.0f, 1.62f, .7f), N(3.6f, .9f, 3.4f));
            yield return View("n2_ranza", N(3.2f, 1.62f, 1.6f), N(6.0f, 1.0f, 4.9f));
            yield return View("n3_parmaklik", N(3.4f, 1.62f, 3.6f), N(3.2f, 1.3f, -1.5f));
            yield return View("n4_kose", N(4.6f, 1.62f, 3.4f), N(.3f, .8f, 5.2f));
            yield return View("n5_duvar", N(3.0f, 1.62f, 2.2f), N(0, 1.5f, 3.2f));
            yield return View("n6_koridor", N(2.0f, 1.62f, .45f), N(6.4f, 1.0f, -1.6f));
            yield return View("n7_agalar", N(2.2f, 1.62f, 1.9f), N(3.2f, 1.1f, 3.8f));
            yield return FrameTime("koğuş");
            Runner.Travel(CareerPlace.Beylerbeyi);
            yield return Pause(.3f);
            yield return Until(() => !Runner.Busy, 8);
            Check(s.InCell, "koğuştan kaçılamıyor");
            foreach (var act in HouseMode.Root.GetComponentsInChildren<HouseInteractable>())
            {
                string text = act.CurrentPrompt ?? "";
                if (!act.isActiveAndEnabled || !text.Contains("konuş") && !text.Contains("seslen") || (act.transform.position - HouseMode.Root.TransformPoint(Nezarethane.Offset)).magnitude > 14) continue;
                Debug.Log("OKEY kariyer koğuşta: " + text);
                Look(HouseMode.Root.InverseTransformPoint(act.transform.position + act.transform.forward * 1.25f) + Vector3.up * 1.62f, HouseMode.Root.InverseTransformPoint(act.transform.position) + Vector3.up * 1.45f);
                yield return Pause(.3f);
                act.Use();
                yield return Say(text.Contains("seslen") ? 1 : 0, "n8_" + text.Split(' ')[0]);
                yield return Pause(.4f);
            }
            yield return PlayBout(Bout.Cell, "n9");
            data.minute = 23 * 60 + 30;
            data.money = 60000;
            Runner.Bail();
            yield return Until(() => !Runner.Busy, 15);
            Check(!s.InCell && data.money == 60000 - s.BailPrice, $"kefaletle çıkıldı, yer {s.Place}, para {data.money}");
            yield return Pause(1);
            yield return Shot("na_ev");
            // Kefalet ödemeyen sabahı bekler.
            data.minute = 23 * 60;
            Runner.Arrest(1000);
            yield return Until(() => !Runner.Busy, 15);
            data.minute = CareerState.DayEnd - 1;
            yield return Until(() => s.Data.minute < 12 * 60 && !Runner.Busy, 20);
            Check(!s.InCell, $"sabah evde: {s.Clock}");
            yield return Pause(1);
            yield return Shot("nb_sabah");
        }

        // ---------- Şampiyona ----------

        static IEnumerator TitleTour()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            Vector3 T(float x, float y, float z) => M(-19.7f + z, y, 26.2f - x); // sahnenin yereli meydanda
            data.money = 200000;
            data.phone.model = PhoneShop.Models.Length - 1;
            data.day = CareerState.TitleFirst - 2;
            s.SeedTitle(5);
            Runner.Night(true);
            yield return Pause(2.4f);
            HouseHud.Toggle();
            yield return Until(() => !Runner.Busy, 10);
            Check(s.TitleWeek && !s.TitleToday, $"kura çekildi, gün {data.day}");
            if (Picked(0))
            {
                Runner.Phone.Toggle();
                yield return Pause(.8f);
                yield return Shot("s0_telefon");
                Runner.Phone.RivalsApp();
                yield return Pause();
                yield return Shot("s0_rakipler");
                ui.TitlePage();
                yield return Pause();
                yield return Shot("s1_tablo");
                ui.CloseCareerPage();
            }
            Check(s.JoinTitle(), "kayıt yapıldı");
            Runner.Night(true);
            yield return Pause(2.4f);
            HouseHud.Toggle();
            yield return Until(() => !Runner.Busy, 10);
            Check(s.TitleToday, "şampiyona günü");
            data.minute = 13 * 60;
            yield return Arrive(CareerPlace.Meydan);
            yield return Pause(1);
            if (Picked(0))
            {
                yield return View("s2_gunduz", T(5.5f, 1.65f, 11), T(-.6f, 1.6f, 0));
                yield return View("s2_uzak", T(-9, 1.65f, 17), T(0, 1.6f, 0));
                yield return View("s2_kupa", T(1.0f, 2.0f, 1.2f), T(2.65f, 1.6f, -.75f));
                yield return View("s2_pano", T(-1.7f, 2.1f, 1.1f), T(-2.55f, 1.9f, -.98f));
                data.minute = 18 * 60 + 40;
                yield return Pause(1.2f);
                yield return View("s3_aksam", T(4.5f, 1.65f, 10), T(-.6f, 1.5f, 0));
                yield return View("s3_seyirci", T(-.4f, 2.1f, 1.6f), T(-.6f, 1.0f, 5));
                yield return FrameTime("şampiyona");
                Look(T(1.7f, 2.16f, 2.0f) + Vector3.down * 0, T(1.45f, 2.0f, 1.25f));
                yield return Pause();
                Check(Prompted().Contains("Sunucu"), "sunucu yazısı: " + Prompted());
                foreach (var act in HouseMode.Root.GetComponentsInChildren<HouseInteractable>()) if ((act.CurrentPrompt ?? "").StartsWith("Sunucuyla")) { act.Use(); break; }
                yield return Say(1, "s3_sunucu");
                yield return Pause();
            }
            data.minute = CareerState.TitleStart + 2;
            yield return Pause(1.5f);
            Check(s.TitleReady, $"sıra bende, rakip {s.TitleRival}");
            yield return View("s4_rakip", T(-.35f, 2.16f, -1.2f), T(-.35f, 1.6f, 1.2f));
            yield return View("s4_masa", T(-2.6f, 2.2f, 1.7f), T(-.2f, 1.2f, .3f));
            if (Picked(1))
            {
                yield return PlayBout(Bout.Title, "s5");
                yield return Shot("s5_donus");
                if (s.TitleAlive && s.City.round > 0)
                {
                    ui.TitlePage();
                    yield return Pause();
                    yield return Shot("s5_tablo");
                    ui.CloseCareerPage();
                }
                // Kalan turlar masaya oturmadan kazanılır; kaybedildiyse aynı gün yeniden başlatılır.
                while (!s.City.over)
                {
                    if (!s.TitleReady) { s.City.joined = true; s.City.mine = 0; s.City.names[0] = "Sen"; for (int m = 0, a = 0; a < s.City.round; a++) { s.City.wins[m] = 0; m = a == 0 ? 8 : a == 1 ? 12 : 14; } }
                    data.minute = Mathf.Min(data.minute, 22 * 60);
                    if (!s.SitBout(Bout.Title)) break;
                    s.Finish(1);
                }
                Runner.TitleTurned?.Invoke();
                data.minute = 21 * 60;
                Look(T(3.2f, 1.65f, 7.2f), T(0, 2.2f, 0));
                yield return Pause(3);
                Check(s.City.over && s.City.titles == 1, $"şampiyon: {s.TitleChampion}, para {data.money}");
                yield return Shot("s6_konfeti");
                ui.TitlePage();
                yield return Pause();
                yield return Shot("s6_tablo");
                ui.CloseCareerPage();
                yield return Arrive(CareerPlace.Home);
                yield return Pause(1);
                foreach (var act in HouseMode.Root.GetComponentsInChildren<HouseInteractable>())
                    if ((act.CurrentPrompt ?? "").Contains("vitrin")) { var at = HouseMode.Root.InverseTransformPoint(act.transform.position); yield return View("s7_vitrin", at + HouseMode.Root.InverseTransformDirection(act.transform.forward) * 1.7f + Vector3.up * (1.7f - at.y), at + Vector3.up * (1.3f - at.y)); break; }
            }
            if (Picked(2))
            {
                s.City.joined = false;
                while (!s.City.over) { data.minute = Mathf.Min(data.minute + 31, 23 * 60); s.City.mine = -1; if (!s.TitleTick()) s.City.roundAt = 0; }
                Runner.TitleTurned?.Invoke();
                yield return Pause(1);
                yield return View("s8_baska", T(4.2f, 1.65f, 6.2f), T(.6f, 1.6f, 0));
                Check(s.TitleChampion.Length > 0, "kupayı alan: " + s.TitleChampion);
            }
        }

        // ---------- Rakip patron ----------

        static IEnumerator RivalTour()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            var v = Buy(1, 255, 3);
            Dress(v, 9);
            Employ(v, (StaffJob.Hearth, 4, 3), (StaffJob.Waiter, 4, 4));
            Runner.Venues.Rebuilt();
            data.day = 8;
            v.D.boughtDay = 1;
            s.SeedRival(3);
            Runner.Night(true);
            yield return Pause(2.4f);
            HouseHud.Toggle();
            yield return Until(() => !Runner.Busy, 10);
            Check(s.RivalHere, $"Kâzım geldi, dükkân {s.Rival.lot}");
            yield return Pause(1.2f);
            Transform shop = null;
            foreach (var t in HouseMode.Root.GetComponentsInChildren<Transform>(true)) if (t.name == "Parlak Kıraathanesi") shop = t;
            Check(shop, "dükkân kuruldu");
            if (!shop) yield break;
            Vector3 L(float x, float y, float z) => HouseMode.Root.InverseTransformPoint(shop.TransformPoint(new Vector3(x, y, z)));
            HouseInteractable Kazim()
            {
                foreach (var act in shop.GetComponentsInChildren<HouseInteractable>()) if ((act.CurrentPrompt ?? "").StartsWith(CareerState.RivalName + " ile")) return act;
                return null;
            }
            if (Picked(0))
            {
                data.minute = 13 * 60;
                yield return View("r0_gunduz", L(-3.4f, 1.6f, 8.2f), L(.3f, 1.9f, 0));
                yield return View("r0_yakin", L(.2f, 1.62f, 3.4f), L(-2.0f, 1.5f, 0));
                yield return View("r0_kazim", L(2.0f, 1.62f, 2.6f), L(2.35f, 1.3f, 1.05f));
                yield return View("r0_masa", L(-3.8f, 1.62f, 3.2f), L(-2.3f, .7f, 1.4f));
                data.minute = 21 * 60;
                yield return Pause(1);
                yield return View("r1_gece", L(3.8f, 1.6f, 8.6f), L(-.3f, 1.9f, 0));
                yield return View("r1_tabela", L(-3.2f, 1.62f, 4.8f), L(-1.4f, 2.8f, 0));
                yield return FrameTime("Parlak önü");
            }
            if (Picked(1))
            {
                data.minute = 20 * 60;
                foreach (RivalMove move in System.Enum.GetValues(typeof(RivalMove)))
                {
                    if (move == RivalMove.None) continue;
                    s.StartMove(move, v);
                    yield return Pause(.8f);
                    Check(move == RivalMove.Report ? s.RivalPending == RivalMove.None : s.RivalPending == move || move == RivalMove.Poach, $"hamle {move}, pay {s.RivalShare}");
                    if (move is RivalMove.Discount or RivalMove.Music) yield return View("r2_" + move, L(-.5f, 1.62f, 5.6f), L(-.2f, 1.5f, 0));
                    if (s.RivalPending == RivalMove.None) continue;
                    if (move is RivalMove.Poach or RivalMove.FakeReviews)
                    {
                        Runner.Phone.Toggle();
                        Runner.Phone.RivalsApp();
                        yield return Pause(.8f);
                        yield return Shot("r3_telefon_" + move);
                        Runner.Phone.Close(true);
                        Check(Parlak.Answer(Runner, 0), "telefondan cevap");
                        continue;
                    }
                    Look(L(2.2f, 1.62f, 2.5f), L(2.35f, 1.5f, 1.05f));
                    yield return Pause(.4f);
                    if (move == RivalMove.Discount) Check(Prompted().Contains("cevap bekliyor"), "Kâzım yazısı: " + Prompted());
                    Kazim().Use();
                    yield return Say(0, "r3_" + move);
                    yield return Pause(.5f);
                    if (move == RivalMove.Challenge) { yield return Shot("r3_duello_sayfa"); ui.CloseCareerPage(); }
                }
            }
            if (Picked(2))
            {
                data.minute = 16 * 60;
                data.money = 80000;
                s.Rival.stake = 0;
                s.Rival.duelDay = -1;
                ui.BoutPanel(Bout.Duel);
                yield return Pause();
                yield return Shot("r4_meydan_oku");
                ui.CloseCareerPage();
                Check(s.Dare(2500), "meydan okundu");
                yield return Pause(1);
                yield return View("r4_bekliyor", L(-3.9f, 1.62f, 2.9f), L(-1.7f, 1.0f, 1.62f));
                float share = s.RivalShare;
                yield return PlayBout(Bout.Duel, "r5");
                Check(s.Rival.stake == 0 && s.Rival.won + s.Rival.lost == 1, $"düello yazıldı {s.Rival.won}-{s.Rival.lost}, pay {share} → {s.RivalShare}");
                s.Rival.share = 90;
                s.Rival.ready = true;
                yield return Pause(1);
                Look(L(2.2f, 1.62f, 2.5f), L(2.35f, 1.5f, 1.05f));
                Kazim().Use();
                yield return Say(1, "r6_pes");
                yield return Pause(1);
                Check(s.Rival.partner && !s.RivalHere, "ortak olundu");
                yield return View("r6_ortak", L(1.6f, 1.62f, 3.4f), L(2.35f, 1.3f, 1.05f));
                Runner.Phone.Toggle();
                Runner.Phone.RivalsApp();
                yield return Pause(.8f);
                yield return Shot("r6_telefon");
                Runner.Phone.Close(true);
            }
        }
    }
}
