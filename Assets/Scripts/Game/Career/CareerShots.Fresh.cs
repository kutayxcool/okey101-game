using System.Collections;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi (-okeyCareerPart yeni): seviyeli rakipler, hafta sonu turnuvası, müzik dolabı,
    // açlık/susuzluk/sarhoşluk, sipariş ve sokak uçları.
    internal static partial class CareerShots
    {
        static int EmptyTable(CareerVenue venue, int game)
        {
            for (int i = 0; i < Runner.Tables.Count; i++)
            {
                var t = Runner.Tables[i];
                if (t.Venue == venue && t.Regular < 0 && t.Variant == 0 && (t.Game == game || System.Array.IndexOf(CareerState.SideGames(venue), game) >= 0)) return i;
            }
            return -1;
        }

        // Yakına gelince yazan nesne; yazısı aranan sözle başlar.
        static HouseInteractable Thing(string word)
        {
            foreach (var t in HouseMode.Root.GetComponentsInChildren<HouseInteractable>())
                if ((t.CurrentPrompt ?? "").Contains(word)) return t;
            return null;
        }

        static IEnumerator Fresh()
        {
            var app = Bootstrap.Current;
            var ui = app.UI;
            var s = CareerMode.State;
            var data = s.Data;
            data.money = 40000;
            data.minute = 14 * 60;
            data.phone.model = PhoneShop.Models.Length - 1;
            if (Picked(0)) yield return FreshLadder();
            if (Picked(1)) yield return FreshOpen();
            if (Picked(2))
            {
                // Müzik dolabı, bar, turnuva tahtası ve salonun kapısı.
                data.day = 2;
                yield return View("m0_dolap", S(-2.9f, 1.62f, -2.6f), S(-4.5f, 1.1f, -4.8f));
                Look(S(-3.7f, 1.62f, -3.1f), S(-4.43f, 1.1f, -4.6f));
                yield return Pause();
                Check(Prompted().Contains("Müzik dolabı"), "müzik dolabı yazısı: " + Prompted());
                ui.JukeboxPage();
                yield return Pause();
                yield return Shot("m1_muzik");
                Jukebox.Pick(3);
                ui.CloseCareerPage();
                yield return Pause(2);
                bool plays = false;
                float loud = 0;
                foreach (var a in Object.FindObjectsByType<AudioSource>()) if (a.isPlaying && a.clip && a.clip.name.StartsWith("caz")) { plays = true; loud = a.volume; Debug.Log($"OKEY kariyer çalan {a.clip.name} {a.clip.length:F0} sn ses={a.volume:F2} konum={a.time:F1}"); }
                Check(plays && loud > 0, "caz çalıyor");
                Look(S(2.85f, 1.62f, -1.6f), S(2.85f, 1.35f, -3.0f));
                yield return Pause();
                Check(Prompted().Contains("Bardan"), "bar yazısı: " + Prompted());
                yield return Shot("m2_bar");
                Look(S(1.4f, 1.62f, 3.6f), S(1.4f, 1.6f, 5.4f));
                yield return Pause();
                Check(Prompted().Contains("turnuva"), "tahta yazısı: " + Prompted());
                yield return Shot("m3_tahta");
                yield return View("m4_dart", S(2.9f, 1.62f, 1.6f), S(5.1f, 1.73f, 1.6f));
                yield return View("m5_kapi", S(3.4f, 1.62f, 8.4f), S(3.4f, 1.9f, 5.4f));
                yield return View("m5_kapi_yan", S(1.6f, 1.62f, 7.4f), S(3.2f, 1.7f, 5.6f));
                yield return FrameTime("salon müzikli");
            }
            if (Picked(3)) yield return FreshNeeds();
            if (Picked(4))
            {
                var at = StreetBuilder.Offset;
                foreach (float hour in new[] { 13f, 21.5f })
                {
                    data.minute = hour * 60;
                    yield return View($"u{hour:0}_kuzey", at + new Vector3(-11.5f, 1.7f, 8), at + new Vector3(-11.5f, 2.2f, 40));
                    yield return View($"u{hour:0}_guney", at + new Vector3(-11.5f, 1.7f, -72), at + new Vector3(-11.5f, 2.2f, -110));
                    yield return View($"u{hour:0}_bati", at + new Vector3(-42, 1.7f, -49), at + new Vector3(-80, 2.2f, -49));
                    yield return View($"u{hour:0}_uc", at + new Vector3(-10, 1.7f, 16.8f), at + new Vector3(-11.5f, 2.4f, 50));
                    yield return FrameTime($"sokak ucu {hour:0}");
                }
                // Uçtaki duvar durdurur.
                data.minute = 13 * 60;
                Look(at + new Vector3(-11.5f, 1.62f, 14), at + new Vector3(-11.5f, 1.62f, 40));
                yield return null;
                yield return WalkAt(at + new Vector3(-11.5f, 0, 30), 5);
                float z = HouseMode.Walker.transform.localPosition.z - at.z;
                Check(z > 15 && z < 18.2f, $"yolun ucunda duruldu, z={z:F2}");
            }
        }

        static IEnumerator FreshLadder()
        {
            var app = Bootstrap.Current;
            var ui = app.UI;
            var s = CareerMode.State;
            var data = s.Data;
            foreach (var (venue, game) in new[] { (CareerVenue.Salon, RoomRules.Bilardo), (CareerVenue.Salon, RoomRules.Dart), (CareerVenue.Beylerbeyi, RoomRules.Satranc), (CareerVenue.Beylerbeyi, RoomRules.BilekGuresi) })
            {
                if (venue == CareerVenue.Beylerbeyi && s.Place != CareerPlace.Beylerbeyi) yield return Arrive(CareerPlace.Beylerbeyi);
                int t = EmptyTable(venue, game);
                Check(t >= 0, $"{RoomRules.GameNames[game]} masası {t}");
                if (t < 0) continue;
                ui.CareerSitPanel(t, game);
                yield return Pause(1.6f);
                yield return Shot($"l0_{game}_rakipler");
                ui.CloseCareerPage();
            }
            if (s.Place != CareerPlace.Home) yield return Arrive(CareerPlace.Home);
            data.minute = 14 * 60;
            data.money = 900;
            int darts = EmptyTable(CareerVenue.Salon, RoomRules.Dart);
            ui.CareerSitPanel(darts, RoomRules.Dart);
            yield return Pause(1);
            yield return Shot("l1_parasiz");
            ui.CloseCareerPage();
            data.money = 40000;
            long before = data.money;
            int stake = Challengers.StakeOf(RoomRules.Dart, 0);
            var who = Challengers.Of(RoomRules.Dart, 0);
            Runner.Face(darts, RoomRules.Dart, 0);
            yield return Seated();
            Check(CareerMode.AtTable && data.money == before - stake && data.pendingStake == stake, $"{who.Name} ile oturuldu, bahis {stake}");
            bool named = false;
            if (app.View != null) foreach (var c in app.View.chairs) named |= c != null && c.name == who.Name;
            Check(named, "rakip karşıda: " + who.Name);
            yield return Pause(2.5f);
            yield return Shot("l2_masa");
            Match.AutoplayHumans = true;
            yield return Finish(app);
            Check(!s.Seated && s.FacesLeft(RoomRules.Dart, 0) == Challengers.Daily[0] - 1, $"maç bitti, para {before} → {data.money}, kalan {s.FacesLeft(RoomRules.Dart, 0)}, yenilen {s.TamedCount(RoomRules.Dart, 0)}");
            yield return Pause(2);
            yield return Shot("l3_sonuc");
            data.minute = 14 * 60;
            Check(Runner.Rematch(stake), "bir maç daha");
            app.NewMatch(stake);
            yield return Pause(2);
            Check(s.Seated && s.FacesLeft(RoomRules.Dart, 0) == Challengers.Daily[0] - 2, "ikinci maç hakkı düştü");
            Match.AutoplayHumans = false;
            app.Leave();
            yield return Seated();
            Check(!CareerMode.AtTable && Runner.Level == -1, "masadan kalkıldı");
        }

        static IEnumerator FreshOpen()
        {
            var app = Bootstrap.Current;
            var ui = app.UI;
            var s = CareerMode.State;
            var data = s.Data;
            data.owed = 0;
            data.day = 4;
            Runner.Night(true);
            yield return Pause(2.4f);
            HouseHud.Toggle();
            yield return Until(() => !Runner.Busy, 10);
            Check(s.OpenToday && s.OpenGame == RoomRules.Bilardo, $"cumartesi, gün {data.day}: {s.OpenTitle}");
            data.minute = 14 * 60;
            data.money = 40000;
            yield return View("t0_tahta", S(1.4f, 1.62f, 3.3f), S(1.4f, 1.6f, 5.4f));
            ui.OpenPage();
            yield return Pause();
            yield return Shot("t1_kayit");
            Check(s.JoinOpen(), "kayıt yapıldı");
            ui.OpenPage();
            yield return Pause();
            yield return Shot("t2_tablo");
            ui.CloseCareerPage();
            ui.CareerSitPanel(EmptyTable(CareerVenue.Salon, RoomRules.Bilardo));
            yield return Pause(1.4f);
            yield return Shot("t2_masadan");
            ui.CloseCareerPage();
            string rival = s.OpenRival;
            Runner.SitBout(Bout.Open);
            yield return Seated();
            bool named = false;
            if (app.View != null) foreach (var c in app.View.chairs) named |= c != null && c.name == rival;
            Check(CareerMode.AtTable && named, "turnuva masası açıldı, rakip " + rival);
            yield return Pause(2.5f);
            yield return Shot("t3_masa");
            if (app.board != null && app.board.Sport != null)
            {
                // Vuruş yönü çizgileri kısa kalmalı: topa kenarından nişan.
                app.board.Sport.Aim += 1.4f;
                app.board.Sport.Tilt = .9f;
                yield return Pause(1);
                yield return Shot("t3_cizgi");
            }
            Match.AutoplayHumans = true;
            yield return Finish(app);
            Match.AutoplayHumans = false;
            Check(!s.Seated, $"maç bitti: {Runner.CupLine}, tur {s.Cup.round}, bitti {s.Cup.over}");
            yield return Pause(2);
            yield return Shot("t4_sonuc");
            app.Leave();
            yield return Seated();
            yield return Pause(2);
            yield return Shot("t5_donus");
            ui.CloseCareerPage();
            // Pazar: bütün maçları alınca kupa gelir.
            Runner.Night(true);
            yield return Pause(2.4f);
            HouseHud.Toggle();
            yield return Until(() => !Runner.Busy, 10);
            Check(s.OpenToday && s.OpenGame == RoomRules.Dart, "pazar dart");
            data.minute = 13 * 60;
            _ = s.Food;
            data.needs.food = data.needs.water = 80;
            data.money = Mathf.Max((int)data.money, 5000);
            s.JoinOpen();
            for (int i = 0; i < 3 && !s.Cup.over; i++) { s.SitBout(Bout.Open); s.Finish(100); }
            Check(s.Cup.over && s.Cup.dartCups == 1, "dart kupası alındı");
            ui.OpenPage();
            yield return Pause();
            yield return Shot("t6_kupa");
            ui.CloseCareerPage();
        }

        static IEnumerator FreshNeeds()
        {
            var ui = Bootstrap.Current.UI;
            var s = CareerMode.State;
            var data = s.Data;
            var needs = Runner.Needs;
            data.day = 1;
            data.minute = 12 * 60;
            _ = s.Food;
            data.needs.food = 46;
            data.needs.water = 58;
            ui.CareerHud();
            yield return Shot("n0_kart");
            ui.BagPage();
            yield return Pause();
            yield return Shot("n1_bos_canta");
            ui.CloseCareerPage();

            // Mutfak: musluk ve dolaptaki köfte.
            var tap = Thing("Musluktan");
            Check(tap, "musluk var");
            if (tap)
            {
                float water = s.Thirst;
                var at = tap.transform.position;
                Look(HouseMode.Root.InverseTransformPoint(at + tap.transform.forward * .72f + Vector3.up * .62f), HouseMode.Root.InverseTransformPoint(at));
                yield return Pause();
                Check(Prompted().Contains("Musluk"), "musluk yazısı: " + Prompted());
                yield return Shot("n2_musluk");
                tap.Use();
                Check(s.Thirst > water, $"su içildi {water:F0} → {s.Thirst:F0}");
            }
            var fridge = HouseMode.Layout.FridgeDoor;
            var body = fridge.parent;
            Vector3 front = HouseMode.Root.InverseTransformPoint(body.TransformPoint(new(0, 1.55f, 1.15f))), shelf = HouseMode.Root.InverseTransformPoint(body.TransformPoint(new(.10f, 1.28f, .1f)));
            Look(front, shelf);
            yield return Pause();
            fridge.GetComponentInChildren<HouseInteractable>()?.Use();
            yield return Pause(1.4f);
            yield return Shot("n3_dolap");
            Check(Prompted().Contains("Köfte"), "köfte yazısı: " + Prompted());
            float food = s.Food;
            Thing("Köfte")?.Use();
            Check(s.Food > food && !s.LeftoversReady, $"köfte yendi {food:F0} → {s.Food:F0}");
            yield return Pause();
            yield return Shot("n3_dolap_bos");

            // Uygulama: sipariş, yolda, geldi.
            Runner.Phone.Toggle();
            yield return Pause(.9f);
            yield return Shot("n4_telefon");
            yield return Runner.Phone.FoodParade(Shot, Check);
            data.minute += 45;
            yield return Pause(1.4f);
            Check(s.BagTotal > 0 && s.Orders.Count == 0, $"kurye geldi, çantada {s.BagTotal}, sigara {s.Smokes}");
            yield return Shot("n6_geldi");
            Runner.Phone.Close(true);
            yield return Pause();
            ui.BagPage();
            yield return Pause();
            yield return Shot("n7_canta");
            needs.Use(4);
            yield return Pause();
            yield return Shot("n7_yedi");
            ui.CloseCareerPage();

            // Tezgâhlar.
            ui.CounterPage("Salonun Barı", "Ne alırsın? Biran soğuk, tostun sıcak.", Dishes.Bar);
            yield return Pause();
            yield return Shot("n8_bar");
            ui.CareerCemal();
            yield return Pause();
            yield return Shot("n8_cemal");
            ui.CounterPage("Cemal Dayı'nın Ocağı", "Ne içersin evlat?", Dishes.TeaHouse, ui.CareerCemal);
            yield return Pause();
            yield return Shot("n8_ocak");
            ui.CloseCareerPage();

            // Çantadan bira.
            needs.Use(Dishes.Beer);
            yield return Pause(2);
            Check(HouseVices.Current.HasBeer, "bira elde");
            yield return Shot("n9_bira");
            HouseVices.Current.PutAway();

            // Sarhoşluğun dört basamağı: aynı yerden bakış.
            var spot = StreetBuilder.Offset + new Vector3(-9.2f, 1.75f, -55.5f);
            for (int stage = 1; stage <= 3; stage++)
            {
                data.needs.drunk = new[] { 0, 30, 55, 78 }[stage];
                yield return Pause(5.5f);
                Look(spot, StreetBuilder.Offset + new Vector3(-20, 1.75f, -57.5f));
                yield return Pause(.4f);
                Check(s.DrunkStage == stage, $"{CareerState.DrunkNames[s.DrunkStage]}, hız {s.WalkSpeed:F2}, sallanma {CareerNeeds.Reel:F2}");
                yield return Shot($"n10_sarhos{stage}");
                yield return Pause(1.6f);
                yield return Shot($"n10_sarhos{stage}b");
            }
            yield return FrameTime("sarhoş");
            // Sızma ve bayılma: evde uyanılır.
            data.needs.drunk = 100;
            float from = data.minute;
            yield return Pause(1.2f);
            yield return Until(() => !Runner.Busy, 15);
            Check(s.Place == CareerPlace.Home && data.minute > from + 100 && s.Drunk < 70, $"sızıp evde uyandı, saat {s.Clock}, para {s.Money}, sarhoş {s.Drunk:F0}");
            yield return Shot("n11_uyandi");
            data.minute = 13 * 60;
            _ = s.Food;
            data.needs.food = 0;
            yield return Pause(1.2f);
            yield return Shot("n12_ac");
            data.minute += CareerState.FaintAfter + 2;
            yield return Pause(1.5f);
            yield return Shot("n12_bayildi");
            yield return Until(() => !Runner.Busy, 15);
            Check(s.Food >= 30 && s.InTrouble == Trouble.None, $"bayılıp evde uyandı, saat {s.Clock}, tokluk {s.Food:F0}");
        }
    }
}
