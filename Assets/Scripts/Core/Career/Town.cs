using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Career
{
    /// <summary>Ortak mahallenin kurucuda saklanan hâli. Herkesin parası ve eşyası kendi bilgisayarındadır.</summary>
    [Serializable]
    public sealed class TownData
    {
        public string id = "";
        public int day;
        public float minute = CareerState.WakeMinute;
        public List<TownMember> members = new List<TownMember>();
        public List<TownMail> mail = new List<TownMail>();     // o an oyunda olmayana giden para, girince teslim edilir
        public List<TownShop> shops = new List<TownShop>();    // herkesin mekânları: arkadaşlar da görsün diye son hâli
    }

    [Serializable]
    public sealed class TownMember
    {
        public string key = "", name = "";
        public int avatar, look;
        public RideLook[] rides;    // motorlarının boyası, plakası ve neonu, model sırasıyla
    }

    /// <summary>Mahalledeki bir mekân ve sahibi. Kira, stok ve kasa sahibinin bilgisayarında yürür.</summary>
    [Serializable]
    public sealed class TownShop
    {
        public int owner, kind, shop;
        public List<int> partners = new List<int>();
        public string data = "";                               // VenueData, json
    }

    public enum MailKind { Money, Share, Refund, Split }

    [Serializable]
    public sealed class TownMail
    {
        public int to;                                         // alıcının üye sırası
        public string from = "", note = "";
        public int kind;                                       // MailKind
        public long amount;
    }

    /// <summary>Bir mekân için ortaklık teklifi: herkes payını yatırınca mekân alınır.</summary>
    public sealed class TownOffer
    {
        public int Id, Founder, Venue, Shop, Title;
        public bool Sale;                                      // açık bir mekândan hisse satışı: pay doğrudan sahibine gider
        public long Price, Cut;                                // Cut: ortak başına düşen pay
        public int[] Partners;
        public bool[] Paid;
        public bool Ready => Paid.All(p => p);
        /// <summary>Kurucunun kendi cebinden koyacağı: bölmeden kalan kuruşlar da onundur.</summary>
        public long FounderPart => Sale ? 0 : Price - Cut * Partners.Length;
    }

    /// <summary>
    /// Ortak kariyer: en çok dört arkadaş aynı mahallede yaşar. Saat herkes için birdir; sabah, uyuyabilen herkes
    /// yatınca ya da saat 08:00'i vurunca gelir. Para gönderme ve mekân ortaklığı buradan geçer. Yalnızca kurucuda çalışır.
    /// </summary>
    public sealed class Town
    {
        public const int Crew = 4;
        public const float MinutesPerSecond = .5f;
        public TownData Data { get; }
        readonly bool[] here, asleep, seated;
        readonly List<TownOffer> offers = new List<TownOffer>();
        int nextOffer = 1;

        public Town(TownData data = null)
        {
            Data = data ?? new TownData();
            if (string.IsNullOrEmpty(Data.id)) Data.id = Guid.NewGuid().ToString("N").Substring(0, 12);
            Data.members ??= new List<TownMember>();
            Data.mail ??= new List<TownMail>();
            Data.shops ??= new List<TownShop>();
            Data.day = Math.Max(0, Data.day);
            Data.minute = Math.Max(CareerState.RestedMinute, Math.Min(CareerState.DayEnd, Data.minute));
            here = new bool[64];
            asleep = new bool[64];
            seated = new bool[64];
        }

        // ---------- Üyeler ----------

        public bool Here(int m) => (uint)m < (uint)Data.members.Count && here[m];
        public bool Asleep(int m) => Here(m) && asleep[m];
        public int Present => Enumerable.Range(0, Data.members.Count).Count(Here);
        public string NameOf(int m) => (uint)m < (uint)Data.members.Count ? Data.members[m].name : "";

        /// <summary>Eve anahtarıyla girer: tanınan üye eski sırasını alır. Dört kişi oyundaysa −1.</summary>
        public int Join(string key, string name, int avatar, int look)
        {
            name = (name ?? "").Trim();
            if (string.IsNullOrEmpty(key) || name.Length == 0) return -1;
            int m = Data.members.FindIndex(x => x.key == key);
            if (m >= 0 && here[m] || Present >= Crew) return -1;
            if (m < 0)
            {
                if (Data.members.Count >= here.Length) return -1;
                Data.members.Add(new TownMember { key = key });
                m = Data.members.Count - 1;
            }
            var who = Data.members[m];
            who.name = Unique(name.Length > 16 ? name.Substring(0, 16) : name, m);
            (who.avatar, who.look) = (avatar, look);
            here[m] = true;
            asleep[m] = seated[m] = false;
            return m;
        }

        string Unique(string name, int self)
        {
            string free = name;
            for (int i = 2; Enumerable.Range(0, Data.members.Count).Any(j => j != self && Here(j) && Data.members[j].name == free); i++) free = name + " " + i;
            return free;
        }

        /// <summary>Çıkan üye; ortaklık teklifleri bozulur, yatırılan paylar geri yazılır.</summary>
        public void Leave(int m)
        {
            if (!Here(m)) return;
            foreach (var o in offers.Where(o => o.Founder == m || o.Partners.Contains(m)).ToArray()) Cancel(o, $"{NameOf(m)} ayrıldı");
            here[m] = asleep[m] = seated[m] = false;
        }

        // ---------- Saat ----------

        /// <summary>Saati yürütür. Yeni gün başladıysa true.</summary>
        public bool Tick(float seconds)
        {
            if (Present == 0) return false;
            Data.minute = Math.Min(CareerState.DayEnd, Data.minute + Math.Max(0, seconds) * MinutesPerSecond);
            bool all = Enumerable.Range(0, Data.members.Count).Where(Here).All(m => asleep[m]);
            if (!all && Data.minute < CareerState.DayEnd) return false;
            // Eli süren masa beklenir: sabah, kimsenin bahsini yarıda bırakmaz.
            if (Enumerable.Range(0, Data.members.Count).Any(m => Here(m) && seated[m])) return false;
            Data.day++;
            Data.minute = CareerState.WakeMinute;
            Array.Clear(asleep, 0, asleep.Length);
            return true;
        }

        /// <summary>Yatağa girer ya da kalkar. Son uyanık da yatınca sabah olur.</summary>
        public void Sleep(int m, bool on) { if (Here(m)) asleep[m] = on; }
        /// <summary>Masaya oturdu ya da kalktı.</summary>
        public void Sit(int m, bool on) { if (Here(m)) seated[m] = on; }
        public bool Seated(int m) => Here(m) && seated[m];
        public int Awake => Enumerable.Range(0, Data.members.Count).Count(m => Here(m) && !asleep[m]);

        // ---------- Para ----------

        /// <summary>Bankadan para: gönderen kendi bilgisayarında düşer, burada alıcının posta kutusuna yazılır.</summary>
        public bool Send(int from, int to, long amount, MailKind kind = MailKind.Money, string note = "")
        {
            if (amount <= 0 || from == to || (uint)to >= (uint)Data.members.Count) return false;
            Data.mail.Add(new TownMail { to = to, from = NameOf(from), amount = amount, kind = (int)kind, note = note });
            return true;
        }

        /// <summary>Yerine ulaşmayan para sahibine döner.</summary>
        public void Refund(int to, long amount, string why)
        {
            if (amount > 0 && (uint)to < (uint)Data.members.Count) Data.mail.Add(new TownMail { to = to, amount = amount, kind = (int)MailKind.Refund, note = why });
        }

        /// <summary>Oyundaki üyenin bekleyen postası; alınan silinir.</summary>
        public List<TownMail> Collect(int m)
        {
            var mine = Here(m) ? Data.mail.Where(x => x.to == m).ToList() : new List<TownMail>();
            if (mine.Count > 0) Data.mail.RemoveAll(x => x.to == m);
            return mine;
        }

        // ---------- Mekân ortaklığı ----------

        public IReadOnlyList<TownOffer> Offers => offers;

        /// <summary>Kurucu mekânı 1–3 arkadaşıyla almak ister; pay herkese eşittir.</summary>
        public TownOffer Propose(int founder, int venue, int shop, int title, long price, int[] partners, out string why, bool sale = false)
        {
            partners = partners == null ? new int[0] : partners.Distinct().ToArray();
            why = !Here(founder) ? "Mahallede değilsin."
                : partners.Length == 0 || partners.Length >= Crew ? "Ortak sayısı bir ile üç arasında olmalı."
                : partners.Contains(founder) ? "Kendine ortak olamazsın."
                : partners.Any(p => !Here(p)) ? "Ortakların hepsi oyunda olmalı."
                : price <= 0 ? "Fiyat geçersiz."
                : sale && partners.Length > 1 ? "Hisse tek kişiye teklif edilir."
                : !sale && ShopAt(venue, shop) != null ? "Bu dükkânı arkadaşın aldı."
                : offers.Any(o => o.Founder == founder) ? "Bekleyen bir teklifin var." : null;
            if (why != null) return null;
            var offer = new TownOffer
            {
                Id = nextOffer++, Founder = founder, Venue = venue, Shop = shop, Title = title, Price = price,
                Partners = partners, Paid = new bool[partners.Length], Sale = sale, Cut = sale ? price : price / (partners.Length + 1)
            };
            offers.Add(offer);
            return offer;
        }

        /// <summary>
        /// Ortağın cevabı. Evet diyen payını kendi hesabından düşmüştür. Hayır derse teklif düşer ve yatıranlara geri yazılır.
        /// Herkes yatırınca teklif kapanır ve paylar kurucunun posta kutusuna girer.
        /// </summary>
        public TownOffer Answer(int id, int partner, bool yes)
        {
            var o = offers.Find(x => x.Id == id);
            int i = o == null ? -1 : Array.IndexOf(o.Partners, partner);
            if (i < 0 || o.Paid[i]) return null; // teklif bozulmuş: çağıran, geç kalan evetin payını geri gönderir
            if (!yes) { Cancel(o, $"{NameOf(partner)} istemedi"); return o; }
            o.Paid[i] = true;
            if (o.Ready) offers.Remove(o);
            return o;
        }

        // ---------- Mekânlar ----------

        public TownShop ShopAt(int kind, int shop) => Data.shops.Find(s => s.kind == kind && s.shop == shop);

        /// <summary>Sahibi mekânının son hâlini bildirir. Yeri başkası aldıysa ya da kendine ait değilse kabul edilmez.</summary>
        public bool Publish(TownShop now)
        {
            if (now == null || (uint)now.owner >= (uint)Data.members.Count) return false;
            var old = ShopAt(now.kind, now.shop);
            if (old != null && old.owner != now.owner) return false;
            now.partners ??= new List<int>();
            if (old != null) Data.shops.Remove(old);
            Data.shops.Add(now);
            return true;
        }

        /// <summary>Kariyeri biten ya da baştan başlayan üyenin mekânları kapanır.</summary>
        public void DropShops(int owner) => Data.shops.RemoveAll(s => s.owner == owner);

        public void Cancel(TownOffer o, string why)
        {
            if (!offers.Remove(o)) return;
            for (int i = 0; i < o.Partners.Length; i++)
                if (o.Paid[i]) Send(o.Founder, o.Partners[i], o.Cut, MailKind.Refund, why);
        }
    }
}
