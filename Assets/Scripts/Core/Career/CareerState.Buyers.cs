using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Sokaktaki tanıdık müşteri: nerede durur, saat kaçta çıkar, neyi sever, ne kalite ister.</summary>
    public readonly struct Buyer
    {
        public readonly string Name, Trade;
        public readonly float X, Z, Yaw;
        public readonly int From, To, Fame, Standard, Most;
        public readonly Brew Likes;
        public readonly Trip[] Feels;
        public readonly int Style, Outfit, Hair;     // Hair > 0: kadın
        public Buyer(string name, string trade, float x, float z, float yaw, int from, int to, int fame, Brew likes, int standard, int most, (int style, int outfit, int hair) look, params Trip[] feels) =>
            (Name, Trade, X, Z, Yaw, From, To, Fame, Likes, Standard, Most, Style, Outfit, Hair, Feels) = (name, trade, x, z, yaw, from, to, fame, likes, standard, most, look.style, look.outfit, look.hair, feels);
    }

    /// <summary>Telefonla gelen sipariş: elden, müşterinin durduğu yerde teslim edilir.</summary>
    [Serializable]
    public sealed class BuyerOrder
    {
        public int buyer, brew, trip = -1, count, day, until;   // until: günün dakikası
        public bool taken;
    }

    [Serializable]
    public sealed class BuyerData
    {
        public int met;                 // tanışılanlar, bit bit
        public int[] favour, day, tries, known, bought;
        public List<BuyerOrder> orders = new List<BuyerOrder>();
        public int orderDay = -1, toldDay = -1;
        public int sold;                // elden satılan paket
        public int tipDay = -1;
        public int inviteDay = -1, inviteBuyer, inviteVenue;
        public bool invitePaid;
    }

    public enum Sale { Closed, Refused, Fed, Done }
    public enum Rumour { None, Gold, Stone, Taste }

    // Tanıdık müşteriler: bedava tattırma, pazarlık, telefon siparişi, hatır ve dedikodu.
    public sealed partial class CareerState
    {
        public const int BuyerCount = 30, MostTaken = 3, BuyerTries = 3, OrderFavour = 15, TipFavour = 35;
        public const float OrderBonus = 1.1f, LateShare = .7f;

        /// <summary>Sırası kayda girer; yalnız sona eklenir. Yerler evin yerelindedir (RichCity ile aynı).</summary>
        public static readonly Buyer[] Buyers = BuyerBook();

        // Kaldırımda, duvara yakın dururlar; yüzleri yola dönüktür. Ün 0 olanlar evin sokağındadır, uzak semtler ünle açılır.
        static Buyer[] BuyerBook()
        {
            const float H = RichCity.Home, W = RichCity.West, E = RichCity.East, S = RichCity.South, N = RichCity.North, C = RichCity.Coast, X = RichCity.HillX, Z = RichCity.HillZ, Side = 5.3f;
            return new[]
            {
                // Bizim Sokak, Çiçek Sokağı, Bahçe Sokağı
                new Buyer("Berber Selami", "Berber", H + Side, 28.6f, 270, 9, 19, 0, Brew.Tea, 0, 2, (3, 1, 0), Trip.Giggle, Trip.Feather),
                new Buyer("Postacı Hüsnü", "Emekli postacı", H - Side, 46, 90, 8, 18, 0, Brew.Tea, 0, 2, (1, 2, 0), Trip.Slow, Trip.Retro),
                new Buyer("Manav Şükran", "Manav", H + Side, -34, 270, 8, 20, 0, Brew.Lokum, 0, 2, (2, 5, 1), Trip.Rainbow, Trip.Bubble),
                new Buyer("Öğrenci Tolga", "Öğrenci", H - Side, -70, 90, 13, 23, 0, Brew.Coffee, 0, 3, (7, 0, 0), Trip.Bouncy, Trip.Disco),
                new Buyer("Tesisatçı Bekir", "Tesisatçı", H + Side, -130, 270, 8, 17, 4, Brew.Tea, 0, 3, (3, 3, 0), Trip.Giant, Trip.Frost),
                new Buyer("Bekçi Ramazan", "Gece bekçisi", H - Side, -112, 90, 19, 4, 6, Brew.Coffee, 1, 2, (5, 1, 0), Trip.Eagle, Trip.Feather),
                new Buyer("Çiçekçi Nermin", "Çiçekçi", -62, N - 4.9f, 0, 9, 19, 5, Brew.Candy, 0, 2, (2, 4, 5), Trip.Glitter, Trip.Meow),
                new Buyer("Öğretmen Ferhunde", "Emekli öğretmen", W + Side, -84, 270, 10, 18, 8, Brew.Tea, 1, 2, (2, 3, 4), Trip.Retro, Trip.Deep),
                // Çınaraltı
                new Buyer("Simitçi Cafer", "Simitçi", -42, S + Side, 180, 6, 15, 6, Brew.Tea, 0, 3, (6, 2, 0), Trip.Dragon, Trip.Bouncy),
                new Buyer("Kunduracı Vahit", "Kunduracı", -106, S + Side, 180, 9, 19, 9, Brew.Coffee, 1, 2, (4, 2, 0), Trip.Slow, Trip.Tiny),
                new Buyer("Garson Erdal", "Garson", -56, S - Side, 0, 12, 24, 10, Brew.Coffee, 0, 3, (7, 3, 0), Trip.Feather, Trip.Hiccup),
                // Eski Yokuş
                new Buyer("Seramikçi Defne", "Seramik ustası", X - 7.4f, Z + 6.2f, 130, 10, 20, 12, Brew.Lokum, 1, 2, (2, 1, 3), Trip.Rainbow, Trip.Glitter),
                new Buyer("Ressam Haluk", "Ressam", X + 7.6f, Z + 6, 230, 9, 20, 14, Brew.Tea, 1, 2, (4, 4, 0), Trip.Upside, Trip.Rainbow),
                new Buyer("Çırak Umut", "Sahaf çırağı", X + 24, Z + 5.6f, 180, 10, 19, 10, Brew.Candy, 0, 3, (7, 5, 0), Trip.Eagle, Trip.Retro),
                new Buyer("Kaptan Nejat", "Emekli kaptan", X - 22, Z + 5.6f, 180, 8, 18, 16, Brew.Coffee, 1, 2, (1, 1, 0), Trip.Deep, Trip.Frost),
                // Kapalı Çarşı ve Depolar
                new Buyer("Dokumacı Gülizar", "Halı dokumacısı", 34.6f, -58, 90, 9, 19, 15, Brew.Lokum, 1, 3, (2, 2, 2), Trip.Glitter, Trip.Slow),
                new Buyer("Kalfa Murat", "Kuyumcu kalfası", RichCity.BazaarX + 2.2f, -20, 270, 9, 19, 18, Brew.Coffee, 2, 2, (0, 1, 0), Trip.Glitter, Trip.Eagle),
                new Buyer("Rehber Selin", "Turist rehberi", RichCity.BazaarX - 2.2f, -62, 90, 10, 19, 17, Brew.Tea, 1, 3, (2, 5, 1), Trip.Bubble, Trip.Giggle),
                new Buyer("Forkliftçi Yaşar", "Depocu", 88, RichCity.DepotZ - 7.4f, 180, 7, 18, 20, Brew.Tea, 0, 4, (3, 5, 0), Trip.Giant, Trip.Dragon),
                new Buyer("Kamyoncu Cemil", "Kamyoncu", RichCity.DepotX - 20, RichCity.DepotZ - .8f, 180, 6, 23, 22, Brew.Coffee, 1, 4, (6, 3, 0), Trip.Bouncy, Trip.Dragon),
                // Altın Cadde ve Fener Yolu
                new Buyer("Vale Koray", "Vale", 30, S + Side, 180, 18, 4, 26, Brew.Coffee, 1, 3, (7, 4, 0), Trip.Disco, Trip.Feather),
                new Buyer("Terzi Mualla", "Moda terzisi", 78, S + Side, 180, 11, 21, 30, Brew.Lokum, 2, 2, (2, 4, 3), Trip.Tiny, Trip.Glitter),
                new Buyer("Şoför Naci", "Makam şoförü", E - Side, -128, 90, 8, 22, 32, Brew.Tea, 2, 3, (5, 3, 0), Trip.Slow, Trip.Frost),
                new Buyer("Hemşire Aylin", "Hemşire", E + Side, 2, 270, 8, 20, 24, Brew.Candy, 1, 3, (2, 1, 1), Trip.Giggle, Trip.Feather),
                new Buyer("Motorcu Barlas", "Motor tamircisi", E - Side, -62, 90, 12, 1, 28, Brew.Coffee, 1, 4, (0, 3, 0), Trip.Dragon, Trip.Disco),
                // Sahil
                new Buyer("Kayıkçı Halim", "Kayıkçı", -34, C - 4.9f, 0, 6, 19, 12, Brew.Tea, 0, 3, (6, 1, 0), Trip.Deep, Trip.Giant),
                new Buyer("Ağcı Rüstem", "Ağ örücüsü", 14, C - 4.9f, 0, 5, 17, 14, Brew.Tea, 1, 2, (1, 5, 0), Trip.Bubble, Trip.Frost),
                new Buyer("Koşucu Pelin", "Antrenör", 40, C - 4.9f, 0, 6, 13, 20, Brew.Candy, 1, 2, (2, 0, 4), Trip.Feather, Trip.Bouncy),
                new Buyer("Gitarist Onur", "Sokak çalgıcısı", 86, C - 4.9f, 0, 15, 2, 25, Brew.Lokum, 1, 3, (7, 2, 0), Trip.Disco, Trip.Meow),
                new Buyer("Antikacı Belkıs", "Koleksiyoncu", E - Side, 66, 90, 11, 21, 40, Brew.Lokum, 3, 2, (2, 4, 2), Trip.Retro, Trip.Upside),
            };
        }

        BuyerData Shoppers
        {
            get
            {
                var b = Data.buyers ??= new BuyerData();
                Fill(ref b.favour, BuyerCount);
                Fill(ref b.day, BuyerCount);
                Fill(ref b.tries, BuyerCount);
                Fill(ref b.known, BuyerCount);
                Fill(ref b.bought, BuyerCount);
                b.orders ??= new List<BuyerOrder>();
                return b;
            }
        }

        public bool Knows(int buyer) => (Shoppers.met >> buyer & 1) == 1;
        public int KnownBuyers => CountTrips(Shoppers.met);
        public int Regard(int buyer) => Shoppers.favour[buyer];
        public int HandSold => Shoppers.sold;
        /// <summary>Siparişlerin telefona yazıldığı son gün.</summary>
        public int Shouted { get => Shoppers.toldDay; set => Shoppers.toldDay = value; }
        /// <summary>Müşterinin sevdiği bilinen hâller, bit bit.</summary>
        public int KnownLikes(int buyer) => Shoppers.known[buyer];
        public bool BuyerOpen(int buyer) => Data.fame >= Buyers[buyer].Fame;
        /// <summary>Müşteri şu saatte sokakta mı?</summary>
        public bool BuyerOut(int buyer)
        {
            var b = Buyers[buyer];
            float h = Data.minute / 60 % 24;
            return BuyerOpen(buyer) && (b.From < b.To ? h >= b.From && h < b.To : h >= b.From || h < b.To);
        }

        // Günün hakkı: alışveriş bitince ya da sabrı tükenince ertesi güne kalır.
        void BuyerDay(int buyer)
        {
            var b = Shoppers;
            if (b.day[buyer] == Data.day + 1) return;
            (b.day[buyer], b.tries[buyer], b.bought[buyer]) = (Data.day + 1, BuyerTries, 0);
        }
        public int Patience(int buyer) { BuyerDay(buyer); return Shoppers.tries[buyer]; }
        /// <summary>Bugün daha kaç paket alır: hatır arttıkça çoğalır.</summary>
        public int Appetite(int buyer)
        {
            BuyerDay(buyer);
            return Shoppers.tries[buyer] <= 0 || !Knows(buyer) ? 0 : Math.Max(0, Buyers[buyer].Most + Shoppers.favour[buyer] / 40 + (Sway(QuarterOf(buyer)) >= 50 ? 1 : 0) - Shoppers.bought[buyer]);
        }

        /// <summary>Malın müşteriye uygunluğu, 0–1: ailesi, bıraktığı hâller ve kalitesi.</summary>
        public static float Match(int buyer, Brew brew, int trips, int grade)
        {
            var b = Buyers[buyer];
            float m = brew == b.Likes ? .30f : .08f;
            for (int i = 0; i < b.Feels.Length; i++) if ((trips >> (int)b.Feels[i] & 1) == 1) m += i == 0 ? .28f : .20f;
            m += Math.Max(-.25f, Math.Min(.15f, (grade - b.Standard) * .1f));
            return Math.Max(0, Math.Min(1, m));
        }
        public float Match(int buyer, Packs p) { var r = Craft.book[p.recipe]; return Match(buyer, (Brew)r.brew, r.trips, p.grade); }

        /// <summary>Müşterinin gözünde paketin değeri.</summary>
        public int WorthTo(int buyer, Packs p) =>
            Math.Max(5, (int)Math.Round(PackPrice(p) * (.85f + .45f * Match(buyer, p)) * (1 + Shoppers.favour[buyer] * .0015f) * SwayWorth(QuarterOf(buyer)) / 5) * 5);

        /// <summary>İstenen fiyata evet deme olasılığı.</summary>
        public float Chance(int buyer, Packs p, int count, int each)
        {
            float worth = WorthTo(buyer, p), warm = Match(buyer, p) * .35f + Shoppers.favour[buyer] * .0025f;
            float greed = count > Buyers[buyer].Most ? .06f * (count - Buyers[buyer].Most) : 0;
            return Math.Max(0, Math.Min(1, 1.12f + warm - greed - Math.Max(0, each / worth - .7f) * 1.7f));
        }

        /// <summary>Bedava tattırma: paket gider; beğenirse müşteri olur. Dönen: 1 oldu, 0 olmadı (yarın yine denenir), −1 yapılamadı.</summary>
        public int GiveSample(int buyer, int recipe, int grade, float roll)
        {
            var p = Carried(recipe, grade);
            if (!Running || p == null || Knows(buyer) || Patience(buyer) <= 0) return -1;
            float m = Match(buyer, p);
            Learn(buyer, Craft.book[recipe].trips);
            TakeCarried(recipe, grade, 1);
            if (roll >= .40f + m * .85f) { Shoppers.tries[buyer] = 0; return 0; }
            Shoppers.met |= 1 << buyer;
            Shoppers.favour[buyer] = 8 + (int)Math.Round(m * 24);
            Spread(QuarterOf(buyer), 3);
            return 1;
        }

        void Learn(int buyer, int trips)
        {
            foreach (var t in Buyers[buyer].Feels) if ((trips >> (int)t & 1) == 1) Shoppers.known[buyer] |= 1 << (int)t;
        }

        /// <summary>Sohbette kendi zevkini söyler: en sevdiği hâl öğrenilir.</summary>
        public void HearTaste(int buyer) => Shoppers.known[buyer] |= 1 << (int)Buyers[buyer].Feels[0];
        void Warm(int buyer, int by) => Shoppers.favour[buyer] = Math.Max(0, Math.Min(100, Shoppers.favour[buyer] + by));

        /// <summary>Pazarlık: fiyat söylenir, müşteri alır ya da almaz. roll 0–1 arası zardır.</summary>
        public Sale Offer(int buyer, int recipe, int grade, int count, int each, float roll, out int paid)
        {
            paid = 0;
            var p = Carried(recipe, grade);
            if (!Running || p == null || count < 1 || count > p.count || each < 5 || count > Appetite(buyer)) return Sale.Closed;
            float chance = Chance(buyer, p, count, each);
            int worth = WorthTo(buyer, p);
            if (roll >= chance)
            {
                Shoppers.tries[buyer]--;
                // Aşırı fiyat gönül koydurur.
                Warm(buyer, each > worth * 1.5f ? -4 : -1);
                return Shoppers.tries[buyer] <= 0 ? Sale.Fed : Sale.Refused;
            }
            float m = Match(buyer, p);
            Learn(buyer, Craft.book[recipe].trips);
            TakeCarried(recipe, grade, count);
            paid = count * each;
            Note("Nakit");
            Data.money += paid;
            Note("El emeği");
            Shoppers.bought[buyer] += count;
            Shoppers.sold += count;
            Spread(QuarterOf(buyer), Math.Min(3, count));
            Warm(buyer, each > worth * 1.2f ? 1 : 2 + (int)Math.Round(m * 5));
            return Sale.Done;
        }

        // ---------- Telefon siparişi ----------

        /// <summary>Bugünün siparişleri; sabah dokuzda düşer. Alınmayan ertesi gün silinir, alınıp götürülmeyen hatır götürür.</summary>
        public IReadOnlyList<BuyerOrder> PhoneOrders
        {
            get
            {
                var b = Shoppers;
                if (b.orderDay == Data.day || Data.minute < 9 * 60) { Stale(); return b.orders; }
                Stale();
                b.orderDay = Data.day;
                var fans = new List<int>();
                for (int i = 0; i < BuyerCount; i++) if (Knows(i) && b.favour[i] >= OrderFavour && !b.orders.Exists(o => o.buyer == i)) fans.Add(i);
                var dice = new Random(Data.day * 7919 + 13);
                int n = Math.Min(fans.Count, Math.Min(5, 1 + KnownBuyers / 4));
                for (int k = 0; k < n; k++)
                {
                    int at = dice.Next(fans.Count), who = fans[at];
                    fans.RemoveAt(at);
                    var c = Buyers[who];
                    // Müşteri evden çıktıktan en az iki saat sonrasına kadar bekler.
                    int open = Math.Max(c.From * 60, (int)Data.minute), close = c.To > c.From ? c.To * 60 : 24 * 60;
                    if (close - open < 120) continue;
                    b.orders.Add(new BuyerOrder
                    {
                        buyer = who, brew = (int)c.Likes, trip = dice.Next(5) < 3 ? (int)c.Feels[dice.Next(c.Feels.Length)] : -1, count = 2 + dice.Next(c.Most + 1), day = Data.day,
                        until = Math.Min(close, open + 120 + dice.Next(5) * 60)
                    });
                }
                return b.orders;
            }
        }

        void Stale()
        {
            var b = Shoppers;
            for (int i = b.orders.Count - 1; i >= 0; i--)
            {
                if (b.orders[i].day == Data.day) continue;
                if (b.orders[i].taken) Warm(b.orders[i].buyer, -10);
                b.orders.RemoveAt(i);
            }
        }

        public int TakenOrders { get { int n = 0; foreach (var o in PhoneOrders) if (o.taken) n++; return n; } }
        public bool TakeOrder(BuyerOrder o)
        {
            if (!Running || o.taken || TakenOrders >= MostTaken || !Shoppers.orders.Contains(o)) return false;
            return o.taken = true;
        }
        public BuyerOrder OrderOf(int buyer) { foreach (var o in PhoneOrders) if (o.taken && o.buyer == buyer) return o; return null; }
        public bool OrderLate(BuyerOrder o) => Data.minute > o.until;
        public bool Fits(BuyerOrder o, Packs p) { var r = Craft.book[p.recipe]; return r.brew == o.brew && p.count >= o.count && (o.trip < 0 || (r.trips >> o.trip & 1) == 1); }
        public int OrderPay(BuyerOrder o, Packs p) =>
            Math.Max(5, (int)Math.Round(WorthTo(o.buyer, p) * o.count * OrderBonus * (OrderLate(o) ? LateShare : 1) / 5) * 5);

        /// <summary>Siparişi elden verir. Dönen ödeme; mal uymuyorsa 0.</summary>
        public int Deliver(BuyerOrder o, int recipe, int grade)
        {
            var p = Carried(recipe, grade);
            if (!Running || p == null || !o.taken || !Shoppers.orders.Contains(o) || !Fits(o, p)) return 0;
            int pay = OrderPay(o, p);
            Learn(o.buyer, Craft.book[recipe].trips);
            Warm(o.buyer, OrderLate(o) ? -4 : 4 + (int)Math.Round(Match(o.buyer, p) * 6));
            TakeCarried(recipe, grade, o.count);
            Shoppers.orders.Remove(o);
            Shoppers.sold += o.count;
            Spread(QuarterOf(o.buyer), OrderLate(o) ? 1 : 4);
            Note("Nakit");
            Data.money += pay;
            Note("El emeği");
            return pay;
        }

        // ---------- Dedikodu ----------

        /// <summary>Hatırı sayılan müşteri günde bir tüyo verir: altının yönü, bir kayıp taşın yeri ya da başka birinin sevdiği hâl.</summary>
        public Rumour Tip(int buyer, float roll)
        {
            if (!Running || Shoppers.favour[buyer] < TipFavour || Shoppers.tipDay == Data.day) return Rumour.None;
            if (roll > .30f + Shoppers.favour[buyer] * .004f) return Rumour.None;
            Shoppers.tipDay = Data.day;
            return ((int)(roll * 1000) % 3) switch { 0 => Rumour.Gold, 1 => Rumour.Stone, _ => Rumour.Taste };
        }

        /// <summary>Tüyo: bulunmamış en yakın taşın yeri, bedava. Dönen: taşın sırası, kalmadıysa −1.</summary>
        public int StoneTip(Func<int, float> far)
        {
            int best = -1;
            for (int i = 0; i < StoneCount; i++) if (!HasStone(i) && (best < 0 || far(i) < far(best))) best = i;
            if (best >= 0) (Bazaar.hint, Bazaar.hintDay) = (best, Data.day);
            return best;
        }

        // ---------- Masaya davet ----------

        public const int InviteFavour = 25;
        /// <summary>Bugün geçerli davet: çağıran müşterinin sırası, yoksa −1.</summary>
        public int Inviter => Shoppers.inviteDay == Data.day && !Shoppers.invitePaid ? Shoppers.inviteBuyer : -1;
        public CareerVenue InviteVenue => (CareerVenue)Shoppers.inviteVenue;
        /// <summary>Davetli masada kazanınca müşterinin verdiği: ünle büyür.</summary>
        public int InvitePrize => (150 + Data.fame * 4) / 5 * 5;

        /// <summary>Hatırı sayılan müşteri günde bir kez masaya çağırabilir.</summary>
        public bool Invite(int buyer, float roll)
        {
            var b = Shoppers;
            if (!Running || b.favour[buyer] < InviteFavour || b.inviteDay == Data.day || roll > .5f) return false;
            (b.inviteDay, b.inviteBuyer, b.invitePaid) = (Data.day, buyer, false);
            b.inviteVenue = (int)(Data.fame >= 50 ? CareerVenue.RiskRich : Data.fame >= 20 ? CareerVenue.Beylerbeyi : CareerVenue.Cicek);
            return true;
        }

        /// <summary>Davetli olunan yerde masa kazanıldı: müşteri sözünü tutar. Dönen para, davet yoksa 0.</summary>
        public int InviteWon(CareerVenue venue)
        {
            if (Inviter < 0 || venue != InviteVenue) return 0;
            Shoppers.invitePaid = true;
            Warm(Shoppers.inviteBuyer, 8);
            Note("Nakit");
            Data.money += InvitePrize;
            Note("Davet");
            return InvitePrize;
        }

        /// <summary>Tüyo: henüz bilinmeyen bir zevki öğretir. Dönen: müşterinin sırası, kalmadıysa −1.</summary>
        public int LearnTaste(int seed, out Trip trip)
        {
            trip = default;
            for (int k = 0; k < BuyerCount; k++)
            {
                int i = (seed + k) % BuyerCount;
                if (!BuyerOpen(i)) continue;
                foreach (var t in Buyers[i].Feels)
                {
                    if ((Shoppers.known[i] >> (int)t & 1) == 1) continue;
                    Shoppers.known[i] |= 1 << (int)t;
                    trip = t;
                    return i;
                }
            }
            return -1;
        }
    }
}
