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
