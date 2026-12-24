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

        // Kapıda: dört sekme, sepet, siparişin yola çıkışı.
        internal IEnumerator FoodParade(Func<string, IEnumerator> shot, Action<bool, string> check)
        {
            basket.Clear();
            for (foodTab = 0; foodTab < foodTabs.Length; foodTab++)
            {
                FoodApp();
                yield return new WaitForSecondsRealtime(.4f);
                yield return shot("n5_kapida" + foodTab);
            }
            foodTab = 0;
            foreach (int d in new[] { 4, Dishes.Simit, Dishes.Simit, Dishes.SixPack, Dishes.Cigarettes }) basket.Add(d);
            FoodApp();
            yield return new WaitForSecondsRealtime(.4f);
            yield return shot("n5_sepet");
            long before = S.Money;
            int price = CareerState.BasketPrice(basket);
            check(S.SendFood(basket) && S.Money == before - price, $"sipariş verildi: {price}, {before} → {S.Money}");
            basket.Clear();
            FoodApp();
            yield return new WaitForSecondsRealtime(.4f);
            yield return shot("n5_yolda");
        }

        // Borsa: liste, bir kâğıdın grafiği, alış ve satış.
        internal IEnumerator MarketParade(Func<string, IEnumerator> shot, Action<bool, string> check)
        {
            S.Data.phone.model = Math.Max(S.Data.phone.model, 3);
            Toggle();
            yield return new WaitForSecondsRealtime(1);
            Home();
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("e0_telefon");
            MarketApp();
            yield return new WaitForSecondsRealtime(.4f);
            yield return shot("e1_borsa");
            foreach (var s in rig.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = 0;
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("e2_borsa_alt");
            SharePage(2);
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("e3_kagit");
            Trade(2, true);
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("e4_al");
            Trade(2, false);
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("e5_sat");
            int held = S.Held(2);
            long money = S.Money;
            S.SellShare(2, held);
            check(held > 0 && S.Held(2) == 0 && S.Money > money, $"kâğıt satıldı: {held} adet, {money} → {S.Money}");
            SharePage(2);
            Snack("Satış tamam.");
            yield return new WaitForSecondsRealtime(.4f);
            yield return shot("e6_satildi");
            Close(true);
            yield return null;
        }

        // Kumarhane sayfaları: özet, oranlar, sahne, hatırlı misafirler, rakip, ruhsat, rapor.
        internal IEnumerator PalaceParade(Func<string, IEnumerator> shot, Venue v)
        {
            Action back = VenuesApp;
            var list = new (string name, Action open)[]
            {
                ("ozet", () => HousePage(v, back)), ("oran", () => OddsPage(v, back)), ("sahne", () => StagePage(v, back)), ("vip", () => VipPage(v, back)),
                ("rakip", () => RivalPage(v, back)), ("ruhsat", () => LicencePage(v, back)), ("rapor", () => HouseReport(v, back)), ("kadro", () => StaffPage(v, back, false)),
                ("donanim", () => GearPage(v, back)), ("mekanlar", VenuesApp), ("harita", () => CityApp(7))
            };
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            foreach (var (name, open) in list)
                foreach (float at in name is "mekanlar" or "harita" ? new[] { 1f } : new[] { 1f, 0f })
                {
                    open();
                    yield return null;
                    foreach (var s in rig.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = at;
                    yield return new WaitForSecondsRealtime(.45f);
                    yield return shot($"h_{name}{(at < 1 ? "_alt" : "")}");
                }
            Close(true);
            yield return null;
        }

        // Kahvehane sayfaları: turnuva, yayın, müdavimler, gizli kat.
        internal IEnumerator NightParade(Func<string, IEnumerator> shot, Action<bool, string> check, Func<Venue> buy)
        {
            var d = S.Data;
            IEnumerator Page(string name, Action open, float at = 1)
            {
                open();
                yield return null;
                if (at < 1) foreach (var s in rig.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = at;
                yield return new WaitForSecondsRealtime(.45f);
                yield return shot("y_" + name);
            }
            d.phone.model = 2;
            d.money = 900000;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Page("satilik", VenuesApp);
            yield return Page("harita", () => CityApp(4));
            yield return Page("taksi", CabApp);
            Close(true);
            yield return null;
            var v = buy();
            d.minute = 14 * 60;
            Action back = VenuesApp;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Page("mekan", () => VenuePage(v, back));
            yield return Page("mekan_alt", () => VenuePage(v, back), 0);
            yield return Page("kupa", () => CupPage(v, back));
            yield return Page("kupa_alt", () => CupPage(v, back), 0);
            check(v.PlanCup(Core.RoomRules.Okey, 1000, 5000, true, out _), "turnuva duyuruldu");
            yield return Page("kupa_duyuru", () => CupPage(v, back));
            yield return Page("mac", () => MatchPage(v, back));
            yield return Page("mac_alt", () => MatchPage(v, back), 0);
            v.D.stars = 1 + 2 + 8;
            v.ExpectStar(4);
            yield return Page("unlu", () => StarsPage(v, back));
            yield return Page("unlu_alt", () => StarsPage(v, back), 0);
            yield return Page("gizli_yok", () => DenPage(v, back));
            v.D.grown = 7;
            v.D.decor.items.Add(new DecorItem { id = 35, level = 2 });
            v.D.decor.items.Add(new DecorItem { id = 36, level = 2 });
            v.D.heat = 38;
            v.D.today.den = 48200;
            v.D.staff.Add(new WorkerData { name = "Nihat Usta", job = (int)StaffJob.Dealer, speed = 4, smile = 3, wage = 900 });
            yield return Page("gizli", () => DenPage(v, back));
            yield return Page("gizli_alt", () => DenPage(v, back), 0);
            yield return Page("kadro", () => StaffPage(v, back, false), 0);
            yield return Page("menu", () => MenuPage(v, back), .3f);
            yield return Page("donanim", () => GearPage(v, back), 0);
            yield return Page("rapor", () => ReportPage(v, back));
            // Turnuva akşamı: tablo ilerler.
            v.D.open = true;
            foreach (var job in new[] { StaffJob.Hearth, StaffJob.Waiter, StaffJob.Cook }) { var w = new WorkerData { name = "Çırak " + job, job = (int)job, speed = 4, smile = 4, wage = 500 }; v.D.pool.Add(w); v.Hire(w, out _); }
            d.minute = 20 * 60 + 1;
            yield return new WaitForSecondsRealtime(1);
            yield return Page("kupa_basladi", () => CupPage(v, back));
            v.Cup.mine = 1;
            d.minute += 45;
            yield return new WaitForSecondsRealtime(1.2f);
            check(v.Cup.round == 1, "yarı final: " + v.Cup.round);
            yield return Page("kupa_yari", () => CupPage(v, back));
            v.Cup.mine = 1;
            d.minute += 45;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Page("kupa_final", () => CupPage(v, back));
            Close(true);
            yield return null;
        }

        // Yorumlar, işçilerin bağlılığı ve derdi.
        internal IEnumerator LifeParade(Func<string, IEnumerator> shot, Venue v)
        {
            IEnumerator Page(string name, Action open, float at = 1)
            {
                open();
                yield return null;
                yield return new WaitForSecondsRealtime(.35f);
                if (page) foreach (var s in page.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = at;
                yield return new WaitForSecondsRealtime(.15f);
                yield return shot("t_" + name);
            }
            Action back = VenuesApp;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Page("yorum_bos", () => ReviewsPage(v, back));
            int[] worst = { 0, 2, 3, 4, 5, 6 }, best = { 8, 9, 10, 11, 12, 7 };
            for (int i = 0; i < 14; i++)
            {
                int stars = i % 3 == 0 ? 1 + i % 2 : 4 + i % 2;
                v.D.reviews.Add(new ReviewData { who = new[] { "Ayşe K.", "Mehmet T.", "Elif S.", "Burak A.", "Ali Rıza Y.", "Zeynep D." }[i % 6], stars = stars, first = stars, cause = i % 3 == 0 ? worst[i / 3 % 6] : best[i % 6], item = i % 5, line = i / 2, day = S.Data.day - i / 4, minute = 600 + i * 37 });
            }
            yield return Page("mekan", () => VenuePage(v, back), 0);
            yield return Page("yorumlar", () => ReviewsPage(v, back));
            v.AnswerReview(v.D.reviews[0], ReviewReply.Treat, out _);
            v.AnswerReview(v.D.reviews[1], ReviewReply.Thank, out _);
            v.AnswerReview(v.D.reviews[3], ReviewReply.Scold, out _);
            yield return Page("yorum_cevap", () => ReviewsPage(v, back));
            yield return Page("yorum_alt", () => ReviewsPage(v, back), .4f);
            foreach (var (job, bond, name) in new[] { (StaffJob.Hearth, 82, "Hasan Usta"), (StaffJob.Waiter, 54, "Selim Kaya"), (StaffJob.Waiter, 22, "Aylin Demir") })
                v.D.staff.Add(new WorkerData { name = name, job = (int)job, speed = 3, smile = 4, wage = 420, work = 90, bond = bond });
            v.D.staff[1].backDay = S.Data.day + 2;
            v.D.staff[2].trouble = (int)CrewTrouble.SickMother;
            v.D.staff[2].troubleDay = S.Data.day;
            yield return Page("mekan_dert", () => VenuePage(v, back));
            yield return Page("isciler", () => StaffPage(v, back, false));
            for (int k = 0; k < 8; k += 3)
            {
                v.D.staff[2].trouble = k;
                yield return Page("dert_" + k, () => CrewPage(v, v.D.staff[2], back));
            }
            Toggle();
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
            yield return Page("harita", () => CityApp());
            yield return Page("harita_2", () => CityApp(6));
            yield return Page("haberler", NewsApp);
            yield return Page("alisveris", () => ShopApp(0));
            yield return Page("alisveris_ev", () => ShopApp(2));
            yield return Page("kiliflar", () => StyleApp(true));
            yield return Page("kagitlar", () => StyleApp(false));
            PlaySong(1);
            yield return Page("muzik", MusicApp);
            // Kaset arka planda hazırlanır; bilgisayar doluyken birkaç saniye sürebilir.
            for (float until = Time.realtimeSinceStartup + 15; !music.isPlaying && Time.realtimeSinceStartup < until;) yield return null;
            yield return Rest(1);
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
            yield return Page("harita_beyler", () => CityApp(5));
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
