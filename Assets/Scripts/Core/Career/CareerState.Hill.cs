using System;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class HillData
    {
        public int shaveDay = -1;   // Berber Rıfat'taki son tıraş
        public int books;           // okunan kitaplar, bit bit
    }

    public readonly struct Book
    {
        public readonly string Name, Effect;
        public readonly int Price, Color;
        public Book(string name, string effect, int price, int color) => (Name, Effect, Price, Color) = (name, effect, price, color);
    }

    // Eski Yokuş'un esnafı: Berber Rıfat'ın tıraşı ve Sahaf Münir'in kitapları.
    public sealed partial class CareerState
    {
        public const int ShavePrice = 150;

        HillData Hill => Data.hill ??= new HillData();
        public bool Shaved => Hill.shaveDay == Data.day;

        /// <summary>Günde bir tıraş, +1 ün.</summary>
        public bool Shave()
        {
            if (!Running || Shaved || Data.money < ShavePrice) return false;
            Note("Berber");
            Data.money -= ShavePrice;
            Hill.shaveDay = Data.day;
            AddFame(1);
            return true;
        }

        /// <summary>Sahafın kitapları: bir kez okunur, etkisi kariyer boyunca sürer. Sırası kayıttaki bit sırasıdır.</summary>
        public static readonly Book[] Books =
        {
            new Book("Az Uyku Çok İş", "Beşte bir yavaş acıkır ve susarsın", 4000, 0x2F6A8A),
            new Book("Ekmeğini Taştan Çıkar", "Paket, taksi ve balık %10 fazla kazandırır", 5000, 0x9A3A2A),
            new Book("Motorun Dili", "Araçların dörtte bir az yakar", 2500, 0x3A7A4A),
            new Book("Çevik Adımlar", "Biraz daha hızlı yürürsün", 3000, 0xC8862A),
            new Book("Kayıp Taşların Peşinde", "Antikacı Yakup ipucuna para almaz", 1500, 0x6A4A8A)
        };
        public bool HasBook(int i) => (Data.hill?.books >> i & 1) == 1;
        public int BooksRead { get { int n = 0; for (int i = 0; i < Books.Length; i++) if (HasBook(i)) n++; return n; } }

        public bool BuyBook(int i)
        {
            if (!Running || (uint)i >= Books.Length || HasBook(i) || Data.money < Books[i].Price) return false;
            NeedsNow(); // kitaptan önceki süre eski hızla işlenir
            Note("Sahaf");
            Data.money -= Books[i].Price;
            Hill.books |= 1 << i;
            return true;
        }

        const int BookCalm = 0, BookWork = 1, BookFuel = 2, BookSteps = 3, BookStones = 4;
        /// <summary>Yakıt harcamasının çarpanı.</summary>
        public float RideThirst => HasBook(BookFuel) ? .75f : 1;
        public int HintCost => HasBook(BookStones) ? 0 : HintPrice;
    }
}
