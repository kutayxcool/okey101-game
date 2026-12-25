using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using Okey.Core.Mobile;

namespace Okey.Game
{
    /// <summary>
    /// Telefonda konuşulanlar: karşıdakinin sözü ve verilebilecek cevaplar. Tuşlu telefonun yeşil ekranı da
    /// akıllı telefonun arama ekranı da aynı konuşmaları gösterir.
    /// </summary>
    internal sealed class PhoneTalk
    {
        internal string Text;
        internal readonly List<(string label, Func<PhoneTalk> pick)> Answers = new();

        PhoneTalk(string text) => Text = text;
        PhoneTalk Say(string label, Func<PhoneTalk> pick) { Answers.Add((label, pick)); return this; }
        /// <summary>Konuşma biter; telefon kapanır ya da menüye döner.</summary>
        PhoneTalk End(string label = "Kapat") => Say(label, () => null);

        internal readonly struct Contact
        {
            internal readonly string Name, Note, Color;
            internal readonly Func<PhoneTalk> Call;
            internal Contact(string name, string note, string color, Func<PhoneTalk> call) { Name = name; Note = note; Color = color; Call = call; }
        }

        static CareerState S => CareerMode.State;
        static string Cash(long n) => Interface.Cash(n);
        static Phone Phone => Phone.Current;

        // ---------- Rehber ----------

        internal static List<Contact> Contacts()
        {
            var list = new List<Contact>
            {
                new("Annem", "Her gün aramanı bekler", "C2557A", Mother),
                new("Banka", "Hesap, kredi, borç ödeme", "2A62D8", Bank),
                new("Cemal Dayı", S.StoryReady || S.StoryOffered ? "Seninle konuşmak istiyor" : S.QuestReady ? "Hakkını almaya bekliyor" : S.QuestOffered ? "Bir işi var" : "Çiçek Kıraathanesi'nin çaycısı", "3E8A4A", Cemal),
                new("Ocakçı Hamdi", "Beylerbeyi Kahvehanesi", "9A6A2A", Hamdi),
                new("Taksi Durağı", $"Bulunduğun yerden alır, {Cash(S.CabPrice)}", "D8A21A", Taxi),
                new("Kapıda", S.Orders.Count > 0 ? $"Siparişin yolda, {S.OrderMinutes(S.Orders[0])} dakika" : "Yemek, içecek, bira, sigara", "D8402E", Courier),
                new("Telefoncu", "Yeni telefon, eve ya da masaya getirir", "7A4AE0", Shop),
            };
            if (S.Loan > 0 || S.Data.cellarSeen) list.Add(new("Bilinmeyen numara", S.Loan > 0 ? "Paranı istiyor" : "Alt kattaki adam", "5A1E24", Lender));
            for (int i = 0; i < CareerRegulars.Count; i++)
            {
                if (S.Data.beaten[i] == 0) continue;
                int who = i;
                list.Add(new(CareerRegulars.All[i].Name, S.WantsRematch(i, out int asked) ? $"Rövanş bekliyor: {Cash(asked)}" : RoomRules.GameNames[CareerRegulars.All[i].Game] + " ustası", "4A6A8A", () => Regular(who)));
            }
            return list;
        }

        // ---------- Annem ----------

        static readonly string[] MotherLines =
        {
            "Yavrum, yemek yedin mi? Dolaba köfte koymuştum, ısıt da ye.",
            "Üstünü sıkı giy. O kıraathanenin kapısı hep açık, cereyanda oturma.",
            "Komşunun oğlu memur oldu. Bir şey demiyorum, sadece söylüyorum.",
            "Baban da gençken okey oynardı. Taş saklardı, sonra evde bulurdum.",
            "Çamaşırları ipe astın mı? Akşama yağmur diyorlar.",
            "Sesin yorgun geliyor. Gece kaçta yattın sen?",
            "Hafta sonu gel, sana dolma yapayım. Boş gelme, kap getir.",
        };

        static PhoneTalk Mother()
        {
            int hour = (int)S.Data.minute / 60 % 24;
            string line = hour < 6 ? "Bu saatte aranır mı? Yüreğime indi! İyisin değil mi? Hadi yat, yarın konuşuruz."
                : !S.Free && S.Owed > 0 && S.DaysLeft <= 2 && S.Money < S.Owed ? "Borcun için dua ediyorum. Eşyaların gitmesin yavrum, paranı iki günde çarçur etme."
                : S.Money > 500000 ? "Bu kadar parayı nereden buldun sen? Doğru söyle. Bana da bir çay ısmarla bari."
                : MotherLines[S.Data.day % MotherLines.Length];
            return new PhoneTalk(line).Say("Merak etme anne", () => new PhoneTalk("Ederim, anneyim ben. Yarın yine ara.").End("Öptüm")).End("Sonra ararım");
        }

        // ---------- Banka ----------

        internal static PhoneTalk Bank()
        {
            string debts = S.Free ? "Haftalık borcun kalmadı." : S.Owed == 0 ? "Bu haftanın borcu ödendi." : $"Haftalık borcun {Cash(S.Owed)}, {(S.DaysLeft == 1 ? "yarın sabah" : S.DaysLeft + " gün sonra")} alınacak.";
            var t = new PhoneTalk($"Hesabında {Cash(S.Money)} var. {debts}" + (S.Credit > 0 ? $" Kredi borcun {Cash(S.Credit)}." : ""));
            if (S.Owed > 0 && S.Money > 0) t.Say("Borç öde", () => PayDebt());
            if (S.Credit > 0) t.Say("Krediyi öde", () => Pay("kredi", S.Credit, a => S.PayCredit(a)));
            else if (S.CreditCap > 0) t.Say("Kredi iste", Credit);
            else t.Say("Kredi iste", () => new PhoneTalk("Sizi henüz tanımıyoruz. Ününüz biraz artsın, kapımız açık.").Say("Geri", Bank));
            return t.End();
        }

        static PhoneTalk PayDebt() => Pay("borç", S.Owed, a => S.Pay(a));

        static PhoneTalk Pay(string what, long owed, Func<long, long> pay)
        {
            var t = new PhoneTalk($"Kalan {what} {Cash(owed)}, hesabında {Cash(S.Money)}. Ne kadar ödeyeceksin?");
            long most = Math.Min(owed, S.Money);
            foreach (long part in new[] { most, 10000, 5000, 1000 })
            {
                if (part <= 0 || part > most || part != most && part >= most) continue;
                long amount = part;
                t.Say((amount == owed ? "Hepsi, " : amount == most ? "Hepsini ver, " : "") + Cash(amount), () =>
                {
                    long paid = pay(amount);
                    Phone.Spent();
                    return new PhoneTalk($"{Cash(paid)} ödendi. Hesabında {Cash(S.Money)} kaldı.").Say("Geri", Bank).End();
                });
            }
            return t.Say("Vazgeç", Bank);
        }

        static PhoneTalk Credit()
        {
            var t = new PhoneTalk($"En çok {Cash(S.CreditCap)} verebiliriz. {CareerState.CreditDays} gün sonra %{S.CreditRate} faiziyle hesabından çekilir.");
            foreach (int part in new[] { 1, 2, 4 })
            {
                int amount = S.CreditCap / part;
                t.Say($"{Cash(amount)} al", () =>
                {
                    if (!S.TakeCredit(amount)) return new PhoneTalk("Şu an kredi veremiyoruz.").Say("Geri", Bank);
                    Phone.Spent();
                    return new PhoneTalk($"{Cash(amount)} hesabına geçti. {CareerState.CreditDays} gün sonra {Cash(S.Credit)} çekilecek.").Say("Geri", Bank).End();
                });
            }
            return t.Say("Vazgeç", Bank);
        }

        // ---------- Cemal Dayı ve Hamdi ----------

        static PhoneTalk Cemal()
        {
            int hour = (int)S.Data.minute / 60;
            if (hour >= 26) return new PhoneTalk("Evlat gece yarısını geçti. Ocağı söndürdüm, sabah konuşuruz.").End("İyi geceler");
            if (S.StoryReady) return new PhoneTalk("Sesinden belli, bir şey bulmuşsun. Telefonda olmaz, ocağa gel, yüzüne bakarak dinleyeyim.").End("Geliyorum Dayı");
            if (S.StoryOffered) return new PhoneTalk(S.Story.chapter == 0 ? "Ocağın arkasından bir şey çıktı evlat. Telefonda anlatılmaz, uğra da göstereyim." : "Aklımda bir şey var, uyutmuyor. Uğra da konuşalım.").End("Uğrarım");
            if (S.QuestReady) return new PhoneTalk("İşi bitirdiğini duydum. Hakkın bende duruyor, kıraathaneye uğra da vereyim.").End("Geliyorum");
            if (S.QuestOffered)
            {
                var kind = S.TodaysQuest(out int target);
                var (money, fame) = S.RewardOf(kind);
                string job = kind switch
                {
                    CareerQuest.Tea => $"Belim tutuldu. Masalara {CareerState.TeaCups} çay dağıtılacak.",
                    CareerQuest.Parcel => "Beylerbeyi'ne, Hamdi'ye bir paket gidecek.",
                    _ => $"Beylerbeyi'nde {CareerRegulars.All[target].Name} var, burnu havada. Git bir yen şunu."
                };
                var t = new PhoneTalk($"{job} Karşılığı {Cash(money)} ve {fame} ün." + (kind == CareerQuest.Beat ? "" : " Kıraathaneye uğra, eline vereyim."));
                // Tepsi ve paket elden alınır; birini yenmek için uğramak gerekmez.
                return kind == CareerQuest.Beat ? t.Say("Tamam, hallederim", () => { Phone.Runner.Errands.Take(); return null; }).End("Bugün olmaz") : t.End("Uğrarım");
            }
            return new PhoneTalk(S.Quest != CareerQuest.None ? "Verdiğim iş ne oldu? Bitince haber ver." : S.Story.step == 1 && !S.StoryDone ? $"O iş aklında mı? {S.Chapter.Goal}, {S.Chapter.Place}. Haber bekliyorum." : "Bugünlük işim yok evlat. Gel bir çay iç.").End("Tamam Dayı");
        }

        static PhoneTalk Hamdi()
        {
            bool open = S.IsOpen(CareerVenue.Beylerbeyi);
            string line = !open ? "Kapattık abi, bulaşıktayım. Sabah gel."
                : S.CanEnterCellar && S.Data.raidDay == S.Data.day && S.Data.raidMinute > 0 ? "Bu akşam sokakta tanımadığım iki araba var. Alt kattakiler tedirgin, sen bilirsin."
                : S.CanEnterCellar ? "Alt kat akşam altıda açılır. Bu gece sakin görünüyor."
                : "Salon dolu, Hoca Nazmi bir satranç arkadaşı arıyor. Çayın hazır.";
            return new PhoneTalk(line).End("Eyvallah");
        }

        // ---------- Taksi ----------

        internal static PhoneTalk Taxi()
        {
            var t = new PhoneTalk(S.Money < S.CabPrice ? $"Abi yol {Cash(S.CabPrice)} tutar, paran çıkışmıyor." : $"Buyur abi, hemen geliyoruz. Nereye olursa olsun {Cash(S.CabPrice)}.");
            if (S.Money >= S.CabPrice)
                foreach (var place in CareerPlaces.Served)
                {
                    if (place == S.Place) continue;
                    var to = place;
                    t.Say($"{CareerState.PlaceNames[(int)place]}, {CareerState.RideMinutes(S.Place, place, true)} dk", () => { Phone.Ride(to); return null; });
                }
            return t.End("Vazgeç");
        }

        // ---------- Kapıda ----------

        // Uygulaması olmayan telefondan da sipariş verilir; telefonda hazır paketler söylenir.
        static readonly (string name, int[] items)[] packs =
        {
            ("Döner ve ayran", new[] { 4, Dishes.Ayran }), ("Simit ve su", new[] { Dishes.Simit, Dishes.Simit, Dishes.Water }), ("Çorba ve ayran", new[] { Dishes.Soup, Dishes.Ayran }),
            ("Üç şişe su", new[] { Dishes.Water, Dishes.Water, Dishes.Water }), ("Altılı bira", new[] { Dishes.SixPack }), ("Sigara paketi", new[] { Dishes.Cigarettes }),
        };

        internal static PhoneTalk Courier()
        {
            var t = new PhoneTalk(S.Orders.Count > 0 ? $"Siparişin yolda, {S.OrderMinutes(S.Orders[0])} dakikaya kapındayız. Başka bir şey?" : $"Kapıda, buyurun! Kurye ücreti {Cash(CareerState.CourierFee)}, bulunduğun yere getiririz.");
            foreach (var (name, items) in packs)
            {
                var basket = items;
                int price = CareerState.BasketPrice(items);
                t.Say($"{name}, {Cash(price)}", () =>
                {
                    if (!S.SendFood(basket)) { S.CanSendFood(basket, out var why); return new PhoneTalk(why).Say("Geri", Courier).End(); }
                    Phone.Spent();
                    return new PhoneTalk($"Aldık! {S.OrderMinutes(S.Orders[S.Orders.Count - 1])} dakikaya sende. Çantana koyarız, C ile açarsın.").End("Eyvallah");
                });
            }
            return t.End("Vazgeç");
        }

        // ---------- Telefoncu ----------

        static PhoneTalk Shop()
        {
            if (S.Phone.order >= 0) return new PhoneTalk($"{PhoneShop.Models[S.Phone.order].Name} yolda abi, {S.CourierLeft} dakikaya kapındayız.").End("Bekliyorum");
            var t = new PhoneTalk($"Elimde temiz telefonlar var. Parayı gönder, kurye {CareerState.CourierMinutes} dakikada bulunduğun yere getirir.");
            for (int m = S.Phone.model + 1; m < PhoneShop.Models.Length; m++)
            {
                int which = m;
                var model = PhoneShop.Models[m];
                t.Say($"{model.Name}, {Cash(S.Haggled(model.Price))}", () =>
                {
                    var ask = new PhoneTalk($"{model.Name}: {model.Note}. Fiyatı {Cash(S.Haggled(model.Price))}.");
                    if (S.CanOrderPhone(which, out string why))
                        ask.Say("Alıyorum", () => { S.OrderPhone(which); Phone.Spent(); return new PhoneTalk($"Parayı aldım, kurye yola çıktı. {CareerState.CourierMinutes} dakikaya sende.").End("Tamamdır"); });
                    else ask.Text += " " + why;
                    return ask.Say("Geri", Shop);
                });
            }
            if (t.Answers.Count == 0) t.Text = "Sende en iyisi var abi, satacak bir şeyim kalmadı.";
            return t.End();
        }

        // ---------- Tefeci ----------

        static PhoneTalk Lender()
        {
            if (S.Loan == 0) return new PhoneTalk("Numarayı kimden aldın? Paraya sıkışırsan alt kata in, orada konuşuruz.").End("Yanlış numara");
            var t = new PhoneTalk($"{Cash(S.Loan)} borcun var. {(S.LoanDaysLeft <= 1 ? "Yarın sabah kapındayız." : $"{S.LoanDaysLeft} günün kaldı.")} Şimdi gönderirsen kimse yorulmaz.");
            if (S.Money > 0)
            {
                long most = Math.Min(S.Loan, S.Money);
                t.Say($"{Cash(most)} gönder", () =>
                {
                    int paid = S.RepayLoan(most);
                    Phone.Spent();
                    return new PhoneTalk(S.Loan == 0 ? "Aldım. Seninle iş yapmak güzel." : $"{Cash(paid)} geldi, {Cash(S.Loan)} kaldı. Unutmam.").End();
                });
            }
            return t.End("Hallederim");
        }

        // ---------- Müdavimler ----------

        static PhoneTalk Regular(int i)
        {
            var who = CareerRegulars.All[i];
            if (S.WantsRematch(i, out int asked))
                return new PhoneTalk($"{who.Rematch} {Cash(asked)} koyarsan masadayım. {CareerState.VenueNames[(int)who.Venue]}, yerimi biliyorsun.").End("Geliyorum");
            return new PhoneTalk(S.Data.rematch[i] > 0 ? who.Lost : who.Greeting).End("Görüşürüz");
        }
    }
}
