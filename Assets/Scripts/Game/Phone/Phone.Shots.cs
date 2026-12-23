using System;
using System.Collections;
using System.IO;
using Okey.Core.Career;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi (-okeyCareerPart telefon): bütün sayfaları açar, para ve saat hareketlerini denetler.
    internal sealed partial class Phone
    {
        // Mekânlarım sayfaları: dükkân yokken, dükkân varken, işlemler ve olay cevapları.
        internal IEnumerator HomePage(System.Func<string, IEnumerator> shot)
        {
            S.Data.phone.model = Math.Max(S.Data.phone.model, 2);
            Toggle();
            yield return new WaitForSecondsRealtime(1);
            Home();
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("q1_telefon");
            HomeApp();
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("q1_evim");
            Close(true);
            yield return null;
        }

        internal IEnumerator VenueParade(Func<string, IEnumerator> shot, Action<bool, string> check, Func<Venue> buy)
        {
            var d = S.Data;
            IEnumerator Page(string name, Action open, float at = 1)
            {
                open();
                yield return null;
                if (at < 1) foreach (var s in rig.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = at;
                yield return new WaitForSecondsRealtime(.45f);
                yield return shot("m_" + name);
            }
            d.phone.model = 2;
            d.money = 120000;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Page("ana", Home);
            yield return Page("yok", VenuesApp);
            Close(true);
            yield return null;
            var v = buy();
            v.D.tabs.Add(new TabData { who = "Bekir Taş", amount = 450, due = d.day + 2 });
            v.D.today.sales = 6420; v.D.today.guests = 61; v.D.today.served = 118; v.D.today.lost = 3; v.D.today.spent = 1890;
            v.D.till = 6420;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Page("mekan", VenuesApp);
            yield return Page("mekan_alt", VenuesApp, 0);
            IEnumerator Trouble(VenueTrouble what)
            {
                v.D.open = true;
                v.Plan(what);
                v.D.troubleAt = v.D.clock;
                float end = Time.realtimeSinceStartup + 15;
                while (!v.Asking && Time.realtimeSinceStartup < end) yield return null;
                check(v.Asking, "telefona soru düştü: " + what);
            }
            // Sipariş: para gider, mal yolda görünür.
            Action back = VenuesApp;
            for (int i = 0; i < v.D.stock.Length; i++) v.D.stock[i] = i % 5 == 0 ? 0 : i * 9;
            yield return Page("stok", () => StockPage(v, back));
            long money = S.Money;
            var list = v.Shortage(120);
            check(list.Count > 0 && v.Order(list, out _), "toptancıya sipariş verildi");
            check(S.Money < money && v.Coming(list[0].item) == list[0].count, "para ödendi, mal yolda");
            Spent();
            yield return Page("stok_yolda", () => StockPage(v, back), .4f);
            v.SetPrice(0, 60); v.SetPrice(1, 45);
            yield return Page("menu", () => MenuPage(v, back));
            yield return Page("menu_alt", () => MenuPage(v, back), 0);
            yield return Page("arayan", () => StaffPage(v, back, true));
            var pool = v.Seekers();
            check(v.Hire(pool[0], out _), "ocakçı işe alındı");
            check(v.Hire(pool[0], out _), "garson işe alındı");
            check(v.RunsAlone, "dükkân kendi başına dönebilir");
            v.D.staff[0].work = 300;
            yield return Page("kadro", () => StaffPage(v, back, false));
            yield return Page("donanim", () => GearPage(v, back));
            yield return Page("donanim_alt", () => GearPage(v, back), 0);
            yield return Page("rapor", () => ReportPage(v, back));
            yield return Page("rapor_alt", () => ReportPage(v, back), 0);
            v.D.rentDue = 5500; v.D.rentLate = 1;
            yield return Trouble(VenueTrouble.Racket);
            yield return Page("uyari", VenuesApp);
            yield return Page("harac", () => AnswerPage(v, back));
            money = S.Money;
            v.AnswerRacket(2);
            check(!v.Asking && (S.Money == money || S.Money == money - Venue.GlassDamage), "polis çağrıldı, haraç verilmedi");
            yield return Trouble(VenueTrouble.Tab);
            yield return Page("veresiye", () => AnswerPage(v, back));
            v.AnswerTab(true);
            check(v.D.tabs.Count == 2, "veresiye deftere yazıldı");
            check(v.PayRent() && v.D.rentDue == 0, "kira telefondan ödendi");
            // Düzenleme telefondan açılır.
            Close(true);
            yield return null;
            check(!HouseHud.Paused, "telefon kapandı");
        }

        internal IEnumerator Parade(Func<string, IEnumerator> shot, Action<bool, string> check, string folder, bool smartOnly)
        {
            var d = S.Data;
            WaitForSecondsRealtime Rest(float t = .45f) => new(t);
            IEnumerator Page(string name, Action open)
            {
                open();
                yield return Rest();
                yield return shot("t_" + name);
            }
            PhotoFolder = Path.Combine(folder, "fotograflar");
            float before = d.minute;
            if (!smartOnly)
            {
                Toggle();
                yield return Rest(.8f);
                yield return shot("t_tuslu_0");
                yield return Page("tuslu_menu", Menu);
                yield return Page("tuslu_rehber", Numbers);
                yield return Page("tuslu_arama", () => Dial("Annem", PhoneTalk.Contacts()[0].Call));
                yield return Rest(2.2f);
                yield return shot("t_tuslu_annem");
                Dial("Banka", PhoneTalk.Bank);
                yield return Rest(2.5f);
                yield return shot("t_tuslu_banka");
                Snaking();
                yield return Rest(1.2f);
                yield return shot("t_tuslu_yilan");
                snake.Turn(0, 1);
                yield return Rest(1f);
                Back();
                Back();
                check(IsOpen, "tuşluda geri tuşu ana ekrana döner");
                Back();
                check(!IsOpen && !HouseHud.Paused, "ana ekranda geri tuşu telefonu kapatır");
                check(d.minute > before, "telefon açıkken saat akar");
            }
            yield return Rest(.5f);
            d.money = 400000;
            check(S.OrderPhone(1), "telefon sipariş edildi");
            check(d.money == 400000 - PhoneShop.Models[1].Price, "telefonun parası ödendi");
            d.minute += CareerState.CourierMinutes;
            yield return Rest(1);
            yield return shot("t_kurye");
            check(d.phone.model == 1, "kurye telefonu getirdi");
            S.Receive("Annem", "Yavrum, akşama kadar aramadın. Dolapta dolma var, ısıt da ye.");
            S.Receive("Banka", "Yarın kredi ödemesi var: $5.500 hesabından çekilecek.");
            yield return Rest(1);
            yield return shot("t_mesaj_bandi");
            Toggle();
            yield return Rest(.8f);
            yield return shot("t_ana_1");
            yield return Page("rehber", ContactsApp);
            Call(PhoneTalk.Contacts()[1]);
            yield return Rest(.6f);
            yield return shot("t_araniyor");
            yield return Rest(2.2f);
            yield return shot("t_konusma");
            yield return Page("mesajlar", MailApp);
            yield return Page("mesaj", () => Thread("Annem"));
            yield return Page("banka", BankApp);
            yield return Page("borc", DebtPage);
            long money = S.Money;
            int owed = S.Owed;
            S.Pay(5000);
            Spent();
            check(S.Money == money - 5000 && S.Owed == owed - 5000, "borç telefondan ödendi");
            yield return Page("kredi", () => { d.fame = 400; CreditPage(); });
            yield return Page("taksi", CabApp);
            yield return Page("harita", () => MapApp());
            yield return Page("harita_2", () => MapApp(3));
            yield return Page("haberler", NewsApp);
            yield return Page("alisveris", () => ShopApp(0));
            yield return Page("alisveris_ev", () => ShopApp(2));
            yield return Page("kiliflar", () => StyleApp(true));
            yield return Page("kagitlar", () => StyleApp(false));
            PlaySong(1);
            yield return Page("muzik", MusicApp);
            yield return Rest(2);
            check(music.isPlaying, "müzik çalıyor");
            foreach (int model in new[] { 2, 3 })
            {
                d.phone.model = model;
                d.phone.cover = model == 2 ? 3 : 0;
                d.phone.covers |= 1 << 3;
                d.phone.paper = model == 2 ? 4 : 5;
                Build();
                rig.anchoredPosition = seat;
                yield return Rest();
                yield return shot("t_ana_" + model);
            }
            // Mobil kumar: yatır, oyna, çık, çek.
            OpenCasino();
            yield return Rest(.18f);
            yield return shot("t_donuyor");
            yield return Rest(1.2f);
            yield return shot("t_sans_lobi");
            money = S.Money;
            S.FundMobile(20000);
            check(S.Mobile.Balance == 20000 && S.Money == money - 20000, "uygulamaya para yatırıldı");
            casino.Play(0);
            yield return Rest(.9f);
            var game = (SlotScreen)casino.Game;
            game.Try(BuyKind.None);
            yield return Rest(1.4f);
            yield return shot("t_sans_oyun");
            while (game.Busy) yield return null;
            before = d.minute;
            yield return Rest(1);
            check(d.minute > before, "mobil oyunda saat akar");
            Back();
            yield return Rest();
            Back();
            yield return Rest(1.2f);
            check(!casino && wide == null && IsOpen, "uygulamadan çıkınca telefon dikey döner");
            yield return shot("t_geri_dikey");
            money = S.Money;
            long balance = S.Mobile.Balance;
            check(S.DrainMobile(balance) == balance && S.Money == money + balance, "bakiye bankaya çekildi");
            // Kamera
            CameraApp();
            yield return Rest(1);
            yield return shot("t_kamera");
            Snap();
            yield return Rest(1.4f);
            lensZoom = 3;
            HouseMode.Walker.Turn(40, 4);
            yield return Rest(.8f);
            yield return shot("t_kamera_3x");
            Snap();
            yield return Rest(1.4f);
            check(Photos().Count == 2, $"iki fotoğraf kaydedildi ({Photos().Count})");
            Back();
            yield return Rest(1.2f);
            check(!lens && !wide, "geri tuşu kamerayı kapatır");
            yield return Page("galeri", GalleryApp);
            yield return Page("fotograf", () => Photo(Photos()[0]));
            // Taksi başka semte götürür.
            money = S.Money;
            Ride(CareerPlace.Beylerbeyi);
            check(!IsOpen, "taksi çağırınca telefon cebe girer");
            float limit = Time.realtimeSinceStartup + 25;
            while ((Runner.Busy || S.Place != CareerPlace.Beylerbeyi) && Time.realtimeSinceStartup < limit) yield return null;
            check(S.Place == CareerPlace.Beylerbeyi && S.Money == money - CareerState.CabFare, "taksi Beylerbeyi'ne götürdü");
            yield return Rest(.6f);
            Toggle();
            yield return Rest(.8f);
            yield return Page("harita_beyler", () => MapApp());
            // Sabah telefon açıkken gelirse kapanır.
            d.minute = CareerState.DayEnd - .1f;
            yield return Rest(3);
            check(!IsOpen, "sabah olunca telefon kapanır");
            yield return shot("t_sabah");
            Runner.Ui.CloseCareerPage();
            yield return Rest(1);
        }
    }
}
