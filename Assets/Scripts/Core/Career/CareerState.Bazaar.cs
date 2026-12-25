using System;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class BazaarData
    {
        public int gold;            // eldeki altın, gram
        public long paid;           // o altına ödenen para
        public int seed;            // altının gidişi her kariyerde başkadır
        public int teaDay = -1;     // Halıcı Şevket'in çayı
        public int bottles, taken = -1;     // çuvaldaki şişe ve toplanan yerlerin günü
        public long gone;           // bugün toplanan yerler
        public int recycled;        // bugüne dek verilen şişe
        public int hintDay = -1, hint = -1; // Antikacı Yakup'un söylediği taş
    }

    // Kapalı Çarşı ve Depolar: Kuyumcu Narin'in altını, Halıcı Şevket'in çayı, Antikacı Yakup'un ipucu, Hurdacı Zeliha'nın şişesi.
    public sealed partial class CareerState
    {
        public BazaarData Bazaar
        {
            get
            {
                var b = Data.bazaar ??= new BazaarData();
                if (b.seed == 0) b.seed = 1 + Math.Abs(HashOf(Data.money + Data.day * 7919)) % 9973;
                return b;
            }
        }
        static int HashOf(long v) { unchecked { uint x = (uint)(v ^ v >> 32) * 2654435761u; x ^= x >> 15; return (int)(x * 2246822519u >> 3); } }

        // ---------- Altın ----------

        public const int GoldLimit = 5000;                      // gram

        /// <summary>Günün gram fiyatı: birkaç günlük dalgalarla 70 ile 135 arasında gezer.</summary>
        public int GoldPrice(int day)
        {
            double s = Bazaar.seed, t = day + s % 60;
            double wave = Math.Sin(t * .47 + s) * .13 + Math.Sin(t * 1.13 + s * .7) * .09 + Math.Sin(t * 2.71 + s * .3) * .06;
            double noise = (Math.Abs(HashOf(day * 104729L + Bazaar.seed)) % 1000 / 1000.0 - .5) * .08;
            return (int)Math.Round(100 * (1 + wave + noise));
        }
        public int GoldBuy => (int)Math.Ceiling(GoldPrice(Data.day) * 1.02);
        public int GoldSell => (int)Math.Floor(GoldPrice(Data.day) * .98);

        public bool BuyGold(int grams)
        {
            long cost = (long)GoldBuy * grams;
            if (!Running || grams <= 0 || Bazaar.gold + grams > GoldLimit || Data.money < cost) return false;
            Note("Nakit");
            Data.money -= cost;
            Note("Altın");
            Bazaar.gold += grams;
            Bazaar.paid += cost;
            return true;
        }

        /// <summary>Dönen: gelen para. Ödenen para satılan pay kadar düşer.</summary>
        public long SellGold(int grams)
        {
            var b = Bazaar;
            grams = Math.Min(grams, b.gold);
            if (!Running || grams <= 0) return 0;
            long pay = (long)GoldSell * grams;
            b.paid -= b.paid * grams / b.gold;
            b.gold -= grams;
            Note("Nakit");
            Data.money += pay;
            Note("Altın");
            return pay;
        }

        /// <summary>Halıcı Şevket'in kulağına gelen: yarın altın çıkar mı? Dört söylentiden üçü doğrudur.</summary>
        public bool GoldRumour()
        {
            bool up = GoldPrice(Data.day + 1) >= GoldPrice(Data.day);
            return Math.Abs(HashOf(Data.day * 31337L + Bazaar.seed)) % 4 == 0 ? !up : up;
        }

        /// <summary>Halıcının çayı günde birdir.</summary>
        public bool RugTea()
        {
            if (!Running || Bazaar.teaDay == Data.day) return false;
            Bazaar.teaDay = Data.day;
            Take(4, 18, -3);
            return true;
        }

        // ---------- Antikacı ----------

        public const int HintPrice = 100;
        /// <summary>Bulunmamış taşlardan en yakınının yerini söyler; aynı taşı ikinci kez satmaz. Dönen: taşın sırası, yoksa −1.</summary>
        public int BuyHint(Func<int, float> far)
        {
            var b = Bazaar;
            if (b.hint >= 0 && !HasStone(b.hint)) return b.hint;
            if (!Running || Data.money < HintPrice) return -1;
            int best = -1;
            for (int i = 0; i < StoneCount; i++) if (!HasStone(i) && (best < 0 || far(i) < far(best))) best = i;
            if (best < 0) return -1;
            Note("Nakit");
            Data.money -= HintPrice;
            Note("İpucu");
            (b.hint, b.hintDay) = (best, Data.day);
            return best;
        }

        // ---------- Şişe toplama ----------

        public const int BottleSpots = 40, BottleBag = 20, BottlePay = 12;

        public bool BottleAt(int i)
        {
            var b = Bazaar;
            return Running && (uint)i < BottleSpots && (b.taken != Data.day || (b.gone >> i & 1) == 0);
        }
        /// <summary>Yerdeki şişe çuvala girer; çuval dolduysa ya da bugün alındıysa false.</summary>
        public bool TakeBottle(int i)
        {
            var b = Bazaar;
            if (!BottleAt(i) || b.bottles >= BottleBag) return false;
            if (b.taken != Data.day) (b.taken, b.gone) = (Data.day, 0);
            b.gone |= 1L << i;
            b.bottles++;
            return true;
        }
        /// <summary>Hurdacıya verir: dolu çuvala dörtte bir fazlası. Her yüz şişede bir +1 ün.</summary>
        public int SellBottles()
        {
            var b = Bazaar;
            if (!Running || b.bottles == 0) return 0;
            int pay = b.bottles * BottlePay * (b.bottles >= BottleBag ? 5 : 4) / 4, was = b.recycled / 100;
            b.recycled += b.bottles;
            b.bottles = 0;
            Note("Nakit");
            Data.money += pay;
            Note("Geri dönüşüm");
            if (b.recycled / 100 > was) AddFame(1);
            return pay;
        }
    }
}
