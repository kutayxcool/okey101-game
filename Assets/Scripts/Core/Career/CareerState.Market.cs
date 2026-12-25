using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class ShareData
    {
        public int held;                                   // eldeki adet
        public long spent;                                 // eldekilerin alış tutarı (sent, komisyon dahil)
        public List<int> past = new List<int>();           // kapanışlar, sent; sonuncusu bugünün fiyatı
    }

    [Serializable]
    public sealed class MarketData
    {
        public int seed, day = -1;
        public List<ShareData> shares = new List<ShareData>();
        public int tip = -1;                               // bugünkü haberin hissesi
        public bool up, truth;                             // haberin yönü ve gerçekten öyle olup olmayacağı
        public int line;                                   // haber metninin sırası
        public long gained;                                // satışlardan bugüne kadarki net kâr (sent)
    }

    public readonly struct Share
    {
        public readonly string Code, Name, Unit, Color;
        public readonly int Base;                          // uzun vadede çevresinde gezindiği fiyat, sent
        public readonly double Swing;                      // günlük oynaklık
        public readonly string[] Good, Bad;
        public Share(string code, string name, string unit, int price, double swing, string color, string[] good, string[] bad)
        { Code = code; Name = name; Unit = unit; Base = price; Swing = swing; Color = color; Good = good; Bad = bad; }
    }

    // Borsa: fiyatlar her sabah bir kez değişir. Gün içinde aynı kalır, geçmişi otuz gün tutulur.
    public sealed partial class CareerState
    {
        public const int MarketDays = 30, MarketFee = 1;                     // yüzde bir komisyon
        public const long MostPerShare = 250000;                             // bir kâğıtta en çok bu kadar para durur
        public const int TipOdds = 70, WolfTipOdds = 88;                     // haberin doğru çıkma yüzdesi
        const double Pull = .06, TipLeast = 1.2, TipMost = 2.4;

        /// <summary>Alınıp satılanlar. Sıra kayıt biçimidir.</summary>
        public static readonly Share[] Shares =
        {
            new Share("ALTIN", "Altın", "gram", 84000, .011, "F5C04A",
                new[] { "Düğün sezonu açıldı, kuyumcularda kuyruk var", "Dünyada tedirginlik var, herkes altına koşuyor" },
                new[] { "Kuyumcular satıcının bol olduğunu söylüyor", "Ortalık sakin, altına ilgi azaldı" }),
            new Share("GUMUS", "Gümüş", "gram", 1250, .020, "C8D2E0",
                new[] { "Fabrikalar gümüş siparişini artırdı", "Gümüş takı yeniden moda oldu" },
                new[] { "Gümüş stokları doldu taştı", "Fabrikalar siparişleri erteledi" }),
            new Share("DEMCY", "Dem Çay", "adet", 3400, .024, "D8542A",
                new[] { "Kıraathaneler çay siparişini ikiye katladı", "Yağmur iyi geldi, hasat bereketli" },
                new[] { "Karadeniz'de dolu çay bahçelerini vurdu", "Kahveciler çaydan pay kapıyor" }),
            new Share("SIMIT", "Köşebaşı Simit", "adet", 920, .028, "E0A050",
                new[] { "Köşebaşı üç yeni fırın açıyor", "Susam ucuzladı, fırıncılar memnun" },
                new[] { "Una zam geldi", "Belediye tezgâhları kaldırıyor" }),
            new Share("VAPUR", "Boğaz Vapurları", "adet", 5800, .026, "3A9AE0",
                new[] { "Köprü bakıma girdi, vapurlar dolup taşıyor", "Gece seferleri başlıyor" },
                new[] { "Lodos bekleniyor, seferler iptal", "Yakıta zam geldi" }),
            new Share("MARTI", "Martı Hava Yolları", "adet", 7600, .034, "7AB4FF",
                new[] { "Yaz biletleri tükendi", "Martı yeni uçaklarını teslim aldı" },
                new[] { "Sis yüzünden uçuşlar durdu", "Pilotlar grev kararı aldı" }),
            new Share("KVLCM", "Kıvılcım Telefon", "adet", 12000, .044, "9A6AF0",
                new[] { "Yeni Kıvılcım için kapıda sıra var", "Kıvılcım yurt dışına açılıyor" },
                new[] { "Yeni modelin pili ısınıyor", "Kıvılcım tanıtımı erteledi" }),
            new Share("ZMRUT", "Zümrüt İnşaat", "adet", 2100, .052, "2FC48A",
                new[] { "Zümrüt sahildeki büyük ihaleyi aldı", "Yeni konutların yarısı satıldı" },
                new[] { "Şantiyede iş durdu", "Zümrüt'ün davası sürüyor" }),
        };

        public MarketData Market => Data.market;

        void OpenMarket()
        {
            var m = Data.market ??= new MarketData();
            m.shares ??= new List<ShareData>();
            if (m.seed == 0) { m.seed = 1 + (int)(venueLuck.NextDouble() * 1000000); m.day = -1; }
            // Yeni açılan borsada geçmiş bir ay hazırdır; grafik boş görünmez.
            while (m.shares.Count < Shares.Length)
            {
                int i = m.shares.Count;
                var luck = new Random(m.seed * 31 + i * 7919);
                var s = new ShareData();
                double price = Shares[i].Base * Math.Exp(Normal(luck) * Shares[i].Swing * 2);
                for (int d = 0; d < MarketDays; d++) { s.past.Add((int)Math.Max(1, Math.Round(price))); price = Step(i, price, luck, 0); }
                m.shares.Add(s);
            }
            if (m.day < 0) { m.day = Data.day; PickTip(); }
            while (m.day < Data.day) MarketDay();
        }

        static double Normal(Random luck) => Math.Sqrt(-2 * Math.Log(1 - luck.NextDouble())) * Math.Cos(2 * Math.PI * luck.NextDouble());

        // Fiyat ana değerinin çevresinde gezinir; haber o günün yönünü iter.
        static double Step(int i, double price, Random luck, double push)
        {
            double swing = Shares[i].Swing, move = Pull * Math.Log(Shares[i].Base / price) + swing * (Math.Max(-2.5, Math.Min(2.5, Normal(luck))) * .8 + push) - swing * swing * .32;
            return price * Math.Exp(move);
        }

        void MarketDay()
        {
            var m = Data.market;
            var luck = new Random(m.seed * 397 ^ (m.day + 1) * 7717);
            for (int i = 0; i < Shares.Length; i++)
            {
                double push = i == m.tip ? (TipLeast + (TipMost - TipLeast) * luck.NextDouble()) * (m.up == m.truth ? 1 : -1) : 0;
                var past = m.shares[i].past;
                past.Add((int)Math.Max(1, Math.Round(Step(i, past[past.Count - 1], luck, push))));
                while (past.Count > MarketDays) past.RemoveAt(0);
            }
            m.day++;
            PickTip();
        }

        // Yarını etkileyecek haber bugünden okunur; her haber doğru çıkmaz.
        void PickTip()
        {
            var m = Data.market;
            var luck = new Random(m.seed * 131 ^ m.day * 9973 + 5);
            int next = luck.Next(Shares.Length);
            m.tip = next == m.tip ? (next + 1) % Shares.Length : next;
            m.up = luck.Next(2) == 0;
            m.truth = luck.Next(100) < (Has(Skill.MarketWolf) ? WolfTipOdds : TipOdds);
            m.line = luck.Next(2);
        }

        /// <summary>Bugünkü borsa haberi; yarınki fiyatı büyük olasılıkla o yöne iter.</summary>
        public string MarketTip => (Market.up ? Shares[Market.tip].Good : Shares[Market.tip].Bad)[Market.line];

        /// <summary>Bugünkü fiyat, sent.</summary>
        public int PriceOf(int share) { var p = Market.shares[share].past; return p[p.Count - 1]; }
        /// <summary>Dünden bugüne değişim, binde bir.</summary>
        public int ChangeOf(int share)
        {
            var p = Market.shares[share].past;
            return p.Count < 2 ? 0 : (int)Math.Round(1000.0 * (p[p.Count - 1] - p[p.Count - 2]) / p[p.Count - 2]);
        }

        int FeeRate => Has(Skill.MarketWolf) ? 0 : MarketFee;
        /// <summary>Alırken ödenecek tam dolar (komisyonla, yukarı yuvarlanır).</summary>
        public long CostOf(int share, long count) => (PriceOf(share) * count * (100 + FeeRate) + 9999) / 10000;
        /// <summary>Satınca ele geçecek tam dolar.</summary>
        public long SaleOf(int share, long count) => PriceOf(share) * count * (100 - FeeRate) / 10000;
        public int Held(int share) => Market.shares[share].held;
        /// <summary>Eldekiler bugün satılsa ele geçecek para.</summary>
        public long MarketWorth { get { long n = 0; for (int i = 0; i < Shares.Length; i++) n += SaleOf(i, Held(i)); return n; } }
        /// <summary>Eldekilerin bugünkü kâr ya da zararı.</summary>
        public long OpenGain(int share) => Held(share) == 0 ? 0 : SaleOf(share, Held(share)) - Market.shares[share].spent / 100;

        /// <summary>Bu paraya ve sınıra göre alınabilecek en çok adet.</summary>
        public int MostShares(int share)
        {
            long price = PriceOf(share), room = Math.Max(0, MostPerShare * 100 / price - Held(share));
            long n = Math.Min(room, Data.money * 10000 / (price * (100 + FeeRate)));
            while (n > 0 && CostOf(share, n) > Data.money) n--;
            return (int)n;
        }

        public bool BuyShare(int share, int count, out string reason)
        {
            reason = !Running ? "Kariyer bitti."
                : count <= 0 ? "Kaç tane alacağını seç."
                : CostOf(share, count) > Data.money ? "Hesabında o kadar para yok."
                : count > MostShares(share) ? $"Bir kâğıtta en çok {MostPerShare:N0} tutabilirsin." : null;
            if (reason != null) return false;
            long cost = CostOf(share, count);
            Note("Nakit");
            Data.money -= cost;
            Note(Shares[share].Name + " alışı");
            var s = Market.shares[share];
            s.held += count;
            s.spent += cost * 100;
            Do(Deed.ShareBuys);
            return true;
        }

        /// <returns>Ele geçen para.</returns>
        public long SellShare(int share, int count)
        {
            var s = Market.shares[share];
            count = Math.Max(0, Math.Min(count, s.held));
            if (count == 0) return 0;
            long got = SaleOf(share, count), part = s.spent * count / s.held;
            Note("Nakit");
            Data.money += got;
            Note(Shares[share].Name + " satışı");
            s.held -= count;
            s.spent = s.held == 0 ? 0 : s.spent - part;
            Market.gained += got * 100 - part;
            return got;
        }

        // Pazartesi borcu cebe sığmıyorsa hacizden önce kâğıtlar bozdurulur. Ele geçen parayı döndürür.
        long SellForDebt(long need)
        {
            long got = 0;
            for (int i = 0; i < Shares.Length && Data.money < need; i++)
            {
                if (Held(i) == 0) continue;
                long unit = Math.Max(1, PriceOf(i) * (100L - FeeRate));
                got += SellShare(i, (int)Math.Min(Held(i), ((need - Data.money) * 10000 + unit - 1) / unit + 1));
            }
            return got;
        }
    }
}
