using System;
using System.Collections.Generic;
using Okey.Core.Mobile;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class BankLine { public int day, minute; public string what; public long amount; }

    [Serializable]
    public sealed class PhoneMessage { public int day, minute; public string from, text; public bool read; }

    // Telefonun kayda yazılan her şeyi.
    [Serializable]
    public sealed class PhoneData
    {
        public bool opened;                                // eski kayıtta ilk açılış
        public int model;                                  // PhoneShop.Models sırası; 0 tuşlu telefon
        public int cover, paper;                           // takılı kılıf ve duvar kâğıdı
        public int covers = 1, papers = 1;                 // alınmış olanlar (bit)
        public int order = -1;                             // yoldaki telefon
        public float orderAt;                              // kuryenin geleceği an (toplam dakika)
        public long seen = CareerState.StartMoney;         // hesap dökümünün son gördüğü para
        public long credit;                                // bankaya borç (faiziyle)
        public int creditDay;                              // son ödeme günü
        public int newsDay = -1, snakeBest, photos;
        public List<BankLine> lines = new List<BankLine>();
        public List<PhoneMessage> messages = new List<PhoneMessage>();
        public WalletData mobile = new WalletData();
    }

    public readonly struct PhoneModel
    {
        public readonly string Name, Note;
        public readonly int Price;
        public readonly bool Smart, Camera;
        public PhoneModel(string name, int price, bool smart, bool camera, string note) { Name = name; Price = price; Smart = smart; Camera = camera; Note = note; }
    }

    public static class PhoneShop
    {
        public static readonly PhoneModel[] Models =
        {
            new PhoneModel("Tuşlu telefon", 0, false, false, "Pili bir hafta gider, düşse de kırılmaz"),
            new PhoneModel("Kıvılcım 5", 7500, true, false, "İlk akıllı telefonun. Bütün uygulamalar açılır"),
            new PhoneModel("Kıvılcım Pro", 25000, true, true, "Kenardan kenara ekran ve kamera"),
            new PhoneModel("Zümrüt X", 90000, true, true, "Altın çerçeve, en iyi ekran. Kahvede herkes görür"),
        };

        public static readonly (string name, int price, string hex)[] Covers =
        {
            ("Kılıfsız", 0, "20242C"), ("Kırmızı silikon", 400, "C8283A"), ("Lacivert deri", 900, "22355E"), ("Zümrüt yeşili", 900, "146B4C"),
            ("Şeker pembesi", 600, "F07AB0"), ("Ahşap", 1500, "8A5A32"), ("Karbon", 2000, "33363C"), ("Altın varak", 10000, "D9A62E")
        };

        public static readonly (string name, int price)[] Papers =
        {
            ("Boğaz'da akşam", 0), ("Yıldızlı gece", 200), ("Şeker bulutları", 300), ("Zümrüt ipek", 300), ("Neon şehir", 500), ("Lale bahçesi", 300), ("Kahve köpüğü", 200), ("Altın damar", 1000)
        };
    }

    // Telefon: banka, kredi, kurye, mesajlar ve mobil kumar hesabı.
    public sealed partial class CareerState
    {
        public const int CourierMinutes = 60, CreditDays = 7, CreditInterest = 10, CreditGrace = 2, CreditPenalty = 10;
        static readonly int[] creditCaps = { 0, 10000, 30000, 100000, 300000 };
        const int MaxLines = 40, MaxMessages = 40;

        public PhoneData Phone => Data.phone;
        public PhoneModel PhoneModel => PhoneShop.Models[Data.phone.model];
        MobileWallet wallet;
        public MobileWallet Mobile => wallet ??= new MobileWallet(Data.phone.mobile);

        void OpenPhone()
        {
            var p = Data.phone ??= new PhoneData();
            if (!p.opened) { p.opened = true; p.seen = Data.money; }
            p.model = Math.Max(0, Math.Min(PhoneShop.Models.Length - 1, p.model));
            p.cover = Math.Max(0, Math.Min(PhoneShop.Covers.Length - 1, p.cover));
            p.paper = Math.Max(0, Math.Min(PhoneShop.Papers.Length - 1, p.paper));
            p.lines ??= new List<BankLine>();
            p.messages ??= new List<PhoneMessage>();
            p.mobile ??= new WalletData();
            Mobile.NewDay(Data.day);
        }

        // ---------- Hesap dökümü ----------

        /// <summary>Son çağrıdan beri değişen parayı tek satır olarak dökümün başına yazar.</summary>
        public void Note(string what)
        {
            if (ours)
            {
                KasaNote(what, Data.money - oursSeen);
                oursSeen = Data.money;
                return;
            }
            var p = Data.phone;
            long change = Data.money - p.seen;
            p.seen = Data.money;
            if (change == 0) return;
            var last = p.lines.Count > 0 ? p.lines[0] : null;
            // Aynı işin art arda satırları birleşir (makinede çevirmek gibi).
            if (last != null && last.what == what && last.day == Data.day && Data.minute - last.minute < 30 && Math.Sign(last.amount) == Math.Sign(change))
            {
                last.amount += change;
                last.minute = (int)Data.minute;
                return;
            }
            p.lines.Insert(0, new BankLine { day = Data.day, minute = (int)Data.minute, what = what, amount = change });
            if (p.lines.Count > MaxLines) p.lines.RemoveAt(MaxLines);
        }

        // ---------- Mesajlar ----------

        /// <summary>Yeni gelen, henüz ekranda duyurulmamış mesaj (kayda yazılmaz).</summary>
        public PhoneMessage Incoming { get; private set; }
        public PhoneMessage TakeIncoming() { var m = Incoming; Incoming = null; return m; }

        public void Receive(string from, string text)
        {
            if (ours) Shout(from, text);
            var m = new PhoneMessage { day = Data.day, minute = (int)Data.minute, from = from, text = text };
            Data.phone.messages.Insert(0, m);
            if (Data.phone.messages.Count > MaxMessages) Data.phone.messages.RemoveAt(MaxMessages);
            Incoming = m;
        }

        public int Unread { get { int n = 0; foreach (var m in Data.phone.messages) if (!m.read) n++; return n; } }

        // ---------- Telefon ve aksesuar ----------

        public bool CanOrderPhone(int model, out string reason)
        {
            reason = model <= 0 || model >= PhoneShop.Models.Length ? "Böyle bir telefon yok."
                : !Running ? "Kariyer bitti."
                : model == Data.phone.model ? "Bu telefon zaten elinde."
                : model < Data.phone.model ? "Elindeki daha iyi."
                : Data.phone.order >= 0 ? "Kurye zaten yolda."
                : Data.money < Haggled(PhoneShop.Models[model].Price) ? "Paran yetmiyor." : null;
            return reason == null;
        }

        /// <summary>Telefoncudan sipariş: para hemen gider, kurye bir saatte bulunduğun yere getirir.</summary>
        public bool OrderPhone(int model)
        {
            if (!CanOrderPhone(model, out _)) return false;
            Note("Nakit");
            Data.money -= Haggled(PhoneShop.Models[model].Price);
            Note(PhoneShop.Models[model].Name);
            Data.phone.order = model;
            Data.phone.orderAt = Clock24 + CourierMinutes;
            return true;
        }

        /// <summary>Kuryenin gelmesine kalan dakika.</summary>
        public int CourierLeft => Data.phone.order < 0 ? 0 : Math.Max(1, (int)Math.Ceiling(Data.phone.orderAt - Clock24));

        /// <summary>Kurye geldiyse yeni telefonu verir; model sırası, gelmediyse -1.</summary>
        public int ArrivedPhone()
        {
            var p = Data.phone;
            if (p.order < 0 || Clock24 < p.orderAt) return -1;
            p.model = p.order;
            p.order = -1;
            if (p.model == PhoneShop.Models.Length - 1) AddFame(15);
            return p.model;
        }

        public bool Has(bool cover, int id) => ((cover ? Data.phone.covers : Data.phone.papers) >> id & 1) != 0;

        /// <summary>Kılıfı ya da duvar kâğıdını takar; alınmamışsa önce satın alır.</summary>
        public bool Dress(bool cover, int id, out string reason)
        {
            reason = null;
            int price = Haggled(cover ? PhoneShop.Covers[id].price : PhoneShop.Papers[id].price);
            if (!Has(cover, id))
            {
                if (Data.money < price) { reason = "Paran yetmiyor."; return false; }
                Note("Nakit");
                Data.money -= price;
                Note(cover ? PhoneShop.Covers[id].name + " kılıf" : PhoneShop.Papers[id].name);
                if (cover) Data.phone.covers |= 1 << id; else Data.phone.papers |= 1 << id;
            }
            if (cover) Data.phone.cover = id; else Data.phone.paper = id;
            return true;
        }

        // ---------- Banka kredisi ----------

        public int CreditCap => creditCaps[Title] * (Has(Skill.BankFriend) ? 3 : 2) / 2;
        public long Credit => Data.phone.credit;
        public int CreditDaysLeft => Credit == 0 ? 0 : Math.Max(0, Data.phone.creditDay - Data.day);
        public static long WithCreditInterest(long amount, int rate = CreditInterest) => amount + amount * rate / 100;

        public bool TakeCredit(int amount)
        {
            if (!Running || Credit > 0 || amount <= 0 || amount > CreditCap) return false;
            Note("Nakit");
            Data.money += amount;
            Note("Banka kredisi");
            Data.phone.credit = WithCreditInterest(amount, CreditRate);
            Data.phone.creditDay = Data.day + CreditDays;
            return true;
        }

        public long PayCredit(long amount)
        {
            long paid = Math.Max(0, Math.Min(Math.Min(amount, Data.money), Credit));
            if (paid == 0) return 0;
            Note("Nakit");
            Data.money -= paid;
            Data.phone.credit -= paid;
            Note("Kredi ödemesi");
            if (Credit == 0) Do(Deed.DebtsCleared);
            return paid;
        }

        /// <summary>Günü gelen kredi hesaptan çekilir. Eksik kalana yeniden faiz biner, ün düşer, iki gün sonra yine çekilir.</summary>
        void CollectCredit()
        {
            if (Credit == 0 || Data.day < Data.phone.creditDay) return;
            long paid = PayCredit(Credit);
            if (Credit == 0) { Receive("Banka", $"Kredinin son ödemesi olan {paid:N0} hesabından alındı. Borcun kapandı."); return; }
            Data.phone.credit = WithCreditInterest(Credit, CreditRate);
            Data.phone.creditDay = Data.day + CreditGrace;
            AddFame(-CreditPenalty);
            Receive("Banka", $"Kredi taksitin eksik kaldı. Gecikmeyle borcun {Credit:N0} oldu, {CreditGrace} gün sonra yeniden çekilecek.");
        }

        // ---------- Mobil kumar hesabı ----------

        /// <summary>Bankadan uygulamaya; verilen hoş geldin bonusunu döndürür.</summary>
        public long FundMobile(long amount)
        {
            amount = Math.Max(0, Math.Min(amount, Data.money));
            if (amount == 0) return 0;
            Note("Nakit");
            Data.money -= amount;
            Note("Mobil kumara yatırılan");
            return Mobile.Deposit(amount);
        }

        public long DrainMobile(long amount)
        {
            Note("Nakit");
            amount = Mobile.Withdraw(amount);
            Data.money += amount;
            Note("Mobil kumardan çekilen");
            return amount;
        }

        // ---------- Taksi ----------

        public const int CabFare = 600;
        /// <summary>Uygulamadan çağrılan taksi: her saatte gelir, bulunduğun yerden alır.</summary>
        public bool Cab(CareerPlace to)
        {
            if (!Running || Seated || to == Place || InCell || to == CareerPlace.Cell || Data.money < CabPrice) return false;
            Note("Nakit");
            int minutes = RideMinutes(Place, to, true);
            if (InRisk) EndRiskNight();
            Data.money -= CabPrice;
            Note("Taksi");
            Do(Deed.Rides);
            Spent(minutes);
            Data.place = (int)to;
            return true;
        }

        // ---------- Sabah ----------

        // Yeni günün mesajları: ödeme hatırlatması, kredi, rövanş, iade.
        void PhoneMorning()
        {
            Note("Sabah hesabı");
            CollectCredit();
            long back = Mobile.NewDay(Data.day);
            if (PhoneModel.Smart && back > 0) Receive("Şans Cebimde", $"Dünkü kaybının {back:N0} kadarı iade edildi. Uygulamadan alabilirsin.");
            if (Phase == CareerPhase.Playing && DaysLeft <= 2 && Data.owed > 0)
                Receive("Alacaklı", DaysLeft == 1 ? $"Yarın sabah kapındayım. {Data.owed:N0} hazır olsun." : $"Pazartesiye iki gün var. {Data.owed:N0} borcunu unutma.");
            if (Data.loan > 0 && LoanDaysLeft <= 1) Receive("Bilinmeyen numara", "Bizim çocuklar yarın sana uğrayacak. Paramı hazırla.");
            if (Credit > 0 && CreditDaysLeft == 1) Receive("Banka", $"Yarın kredi ödemesi var: {Credit:N0} hesabından çekilecek.");
            for (int i = 0; i < CareerRegulars.Count; i++)
                if (WantsRematch(i, out int asked) && Data.rematch[i] - 1 == Data.day)
                    Receive(CareerRegulars.All[i].Name, $"Dünkü sayılmaz! {asked:N0} koyarsan rövanşa varım. Yerimi biliyorsun.");
        }
    }
}
