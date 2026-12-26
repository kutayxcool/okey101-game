using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Ortak kariyer: saat mahallenindir, para herkesin kendisinindir. Kayıt, tek kişilik kariyerden ayrı tutulur.
    public sealed partial class CareerState
    {
        /// <summary>Ortak mahallede oynanıyor: saat dışarıdan gelir, masaya oturmak zamanı ileri almaz.</summary>
        public bool InTown { get; private set; }

        /// <summary>
        /// Mahalleye katılır. Arkadaşlar yokken oynadıysa aradaki günlerin harçlığı yatar, o günlerin borcu sorulmaz.
        /// Kaçırılan gün sayısını döndürür.
        /// </summary>
        public int EnterTown(int day, float minute, bool newcomer)
        {
            InTown = true;
            Release(); // yarım kalan ortaklık teklifi oyun kapanınca düşmüştür
            int missed = Math.Max(0, day - Data.day);
            if (day != Data.day)
            {
                if (missed > 0 && !newcomer && Running)
                {
                    Note("Nakit");
                    Data.money += (long)DailyIncome * missed;
                    Note("Yokken biriken harçlık");
                    if (Data.loan > 0) Data.loanDay += missed;
                }
                Data.day = day;
                // Hafta ortasında gelenin ilk ödemesi bir hafta sonraya kalır.
                if (missed > 0 && DaysLeft < 5) Data.graceDay = day + DaysLeft;
                Data.market.day = Math.Max(Data.market.day, day - 7);
                while (Data.market.day < day) MarketDay();
                foreach (var v in Venues) { v.D.day = day; v.D.clock = day * 1440f + minute; }
                Data.raidDay = -1;
            }
            SetClock(minute);
            return newcomer ? 0 : missed;
        }

        /// <summary>Mahalleden çıkıldı; kayıt olduğu yerde durur.</summary>
        public void LeaveTown()
        {
            InTown = false;
            LeaveWorld();
        }

        /// <summary>Ortağı olunan mekân türleri (bit): üç mekân da böyle tamamlanabilir.</summary>
        public int PartnerIn;

        // Masa, yol, sipariş gibi işlerin süresi. Ortak mahallede saat herkes için aynı aktığından hiçbir iş onu ileri almaz.
        void Spent(float minutes) { if (!InTown) Data.minute = Math.Min(DayEnd, Data.minute + minutes); }
        void Unspent(float minutes) { if (!InTown) Data.minute = Math.Max(RestedMinute, Data.minute - minutes); }

        // Hafta ortasında gelen, o haftanın ödeme sabahını atlar.
        bool Graced => Data.graceDay > Data.day && Data.graceDay - Data.day <= 7 - Data.day % 7;

        /// <summary>Mahallenin saati. Geriye ancak sabah döner.</summary>
        public void SetClock(float minute) => Data.minute = Math.Max(RestedMinute, Math.Min(DayEnd, minute));

        /// <summary>Ortaklık teklifinde kurucunun payı: cevaplar gelene kadar kenarda durur. Oyun kapanırsa geri gelir.</summary>
        public bool Escrow(long amount)
        {
            if (amount < 0 || amount > Data.money || Data.escrow > 0) return false;
            Note("Nakit");
            Data.money -= amount;
            Data.escrow = amount;
            Note("Ortaklık için ayrılan");
            return true;
        }

        public void Release()
        {
            if (Data.escrow == 0) return;
            Note("Nakit");
            Data.money += Data.escrow;
            Data.escrow = 0;
            Note("Ortaklık için ayrılan");
        }

        /// <summary>Bankadan arkadaşa para; hesaptan düşerse true.</summary>
        public bool Give(long amount, string to)
        {
            if (amount <= 0 || amount > Data.money || Seated) return false;
            Note("Nakit");
            Data.money -= amount;
            Note(to + " için havale");
            return true;
        }

        /// <summary>Arkadaştan, ortaklıktan ya da bozulan tekliften gelen para.</summary>
        public void Take(TownMail mail)
        {
            if (mail == null || mail.amount <= 0) return;
            Note("Nakit");
            Data.money += mail.amount;
            var kind = (MailKind)mail.kind;
            Note(kind == MailKind.Share ? "Ortaklık payı: " + mail.note : kind == MailKind.Refund ? "Geri gelen pay" : kind == MailKind.Split ? "Bölüşülen kazanç" : mail.from + " gönderdi");
            if (kind == MailKind.Split) return; // sık gelir, telefonu doldurmasın
            Receive("Banka", kind switch
            {
                MailKind.Share => $"{mail.note} dünkü kazancından payına {mail.amount:N0} düştü.",
                MailKind.Refund => $"{mail.amount:N0} hesabına geri yattı ({mail.note}).",
                _ => $"{mail.from} sana {mail.amount:N0} gönderdi."
            });
        }

        // ---------- Kazancı bölüşme ----------

        /// <summary>El emeği kazancı arkadaşlarla nasıl bölüşülsün: herkes kendi payı için karar verir.</summary>
        public static readonly string[] SplitNames = { "Kendime kalsın", "Yarısını bölüştür", "Eşit bölüştür" };
        public int Split
        {
            get => Math.Max(0, Math.Min(SplitNames.Length - 1, Data.split));
            set { Data.split = Math.Max(0, Math.Min(SplitNames.Length - 1, value)); if (Data.split == 0) Data.splitPot = 0; }
        }

        void Pool(long pay) { if (InTown && Split > 0) Data.splitPot += pay; }

        /// <summary>Biriken kazançtan mahalledeki her arkadaşa düşen pay; cepten çıkar. Arkadaş yoksa kazanç kendine kalır.</summary>
        public long TakePot(int friends)
        {
            long pot = Data.splitPot;
            Data.splitPot = 0;
            if (pot <= 0 || friends <= 0 || Seated) return 0;
            long each = Math.Min(Split == 1 ? pot / 2 / friends : pot / (friends + 1), Data.money / friends);
            if (each <= 0) return 0;
            Note("Nakit");
            Data.money -= each * friends;
            Note("Bölüşülen kazanç");
            return each;
        }

        // ---------- Ortak mekân ----------

        /// <summary>Sabah hesabında ortaklara giden paylar: (mekânın adı, ortağın üye sırası, tutar). Koşucu gönderir.</summary>
        public readonly List<(string venue, int to, long amount)> SharesDue = new List<(string, int, long)>();

        /// <summary>Bu mekânı arkadaşlarıyla, kendi payını ödeyerek alabilir mi?</summary>
        public bool CanShareVenue(VenueKind kind, long part, out string reason)
        {
            reason = !Running ? "Kariyer bitti."
                : VenueOf(kind) != null ? "Zaten bir tane işletiyorsun."
                : !PhoneModel.Smart ? "Dükkân işleri telefondan yürür. Önce akıllı bir telefon al."
                : Data.escrow > 0 ? "Bekleyen bir teklifin var."
                : Data.money < part ? $"Senin payın {part:N0}, paran yetmiyor." : null;
            return reason == null;
        }

        /// <summary>Paylar yatınca kurucu mekânı alır. Ortakların parası önce hesaba girer, sonra bütün fiyat ödenir.</summary>
        public Venue BuyShared(VenueKind kind, int shop, int title, IReadOnlyList<int> partners, IReadOnlyList<string> names, long paid, out string reason)
        {
            Note("Nakit");
            Data.money += paid;
            Note("Ortakların payı");
            var v = BuyVenue(kind, shop, title, out reason);
            if (v == null)
            {
                Data.money -= paid;
                Note("Ortakların payı geri");
                return null;
            }
            v.D.partners.AddRange(partners);
            v.D.partnerNames.AddRange(names);
            return v;
        }
    }

    public sealed partial class CareerState
    {
        /// <summary>Açık bir mekândan hisse satar: para sahibinin cebine girer, bundan sonraki kazanç bölünür.</summary>
        public bool SellShare(Venue v, int partner, string name, long paid)
        {
            if (v == null || v.Partners >= Town.Crew - 1 || v.D.partners.Contains(partner)) return false;
            Note("Nakit");
            Data.money += paid;
            Note(v.Name + ": hisse satışı");
            v.D.partners.Add(partner);
            v.D.partnerNames.Add(name);
            v.D.common = Math.Max(0, v.D.common);
            return true;
        }
    }

    public sealed partial class Venue
    {
        /// <summary>Yeni bir ortağın ödeyeceği hisse bedeli: yatırılan paranın eşit payı.</summary>
        public long SharePrice => Worth / (Partners + 2);

        /// <summary>Ortak sayısı; kurucu dahil değil.</summary>
        public int Partners => D.partners.Count;

        // Mekânla kurucunun cebi arasında geçen her kuruş ortak hesaba işlenir.
        void Book(long flow) { if (Partners > 0) D.common += flow; }

        // Sabah: ortak hesap artıdaysa eşit bölünür. Ekside kaldıysa (büyütme, eşya, zarar) kapanana kadar pay dağıtılmaz.
        void ShareOut()
        {
            if (Partners == 0 || D.common <= 0) return;
            long cut = D.common / (Partners + 1);
            D.common = 0;
            if (cut <= 0) return;
            S.Note("Nakit");
            foreach (int p in D.partners)
            {
                long pay = Math.Min(cut, S.Data.money);
                if (pay <= 0) break;
                S.Data.money -= pay;
                D.sharedOut += pay;
                S.SharesDue.Add((Name, p, pay));
            }
            S.Note(Name + ": ortak payları");
        }
    }
}
