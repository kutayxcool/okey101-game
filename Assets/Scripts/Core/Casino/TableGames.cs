using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    // Risk - Rich'in krupiyeye karşı oynanan kart masaları. Kartlar sekiz destelik kutudan ya da taze desteden çekilir.

    public enum BaccaratSide { Player, Banker, Tie }

    /// <summary>Bakara: oyuncu, banka ya da beraberlik. Dokuza en yakın el kazanır, üçüncü kart kuralları sabittir.</summary>
    public sealed class Baccarat
    {
        readonly Shoe shoe;
        public readonly List<int> Player = new List<int>(), Banker = new List<int>();
        public Baccarat(Random random) => shoe = new Shoe(random, 8, 60);
        public Baccarat(IEnumerable<int> order) => shoe = new Shoe(order);

        public static int Value(int card) => Math.Min(10, Cards.Rank(card)) % 10;
        public static int Total(IReadOnlyList<int> hand) { int t = 0; foreach (int c in hand) t += Value(c); return t % 10; }

        public BaccaratSide Deal()
        {
            if (shoe.NeedsShuffle) shoe.Shuffle();
            Player.Clear();
            Banker.Clear();
            for (int i = 0; i < 2; i++) { Player.Add(shoe.Draw()); Banker.Add(shoe.Draw()); }
            int p = Total(Player), b = Total(Banker);
            if (p < 8 && b < 8)
            {
                int third = -1;
                if (p <= 5) { int card = shoe.Draw(); Player.Add(card); third = Value(card); }
                if (third < 0 ? b <= 5 : BankerDraws(b, third)) Banker.Add(shoe.Draw());
            }
            p = Total(Player);
            b = Total(Banker);
            return p == b ? BaccaratSide.Tie : p > b ? BaccaratSide.Player : BaccaratSide.Banker;
        }

        static bool BankerDraws(int banker, int third) => banker switch
        {
            <= 2 => true, 3 => third != 8, 4 => third is >= 2 and <= 7, 5 => third is >= 4 and <= 7, 6 => third is 6 or 7, _ => false
        };

        /// <summary>Geri dönen toplam para. Bankaya oynayan kazancının %5'ini komisyon verir, beraberlik 8'e 1 öder ve taraf bahislerini iade eder.</summary>
        public static int Prize(BaccaratSide bet, BaccaratSide result, int stake) =>
            bet == result ? bet switch { BaccaratSide.Player => stake * 2, BaccaratSide.Banker => stake + (int)((long)stake * 95 / 100), _ => stake * 9 }
            : result == BaccaratSide.Tie ? stake : 0;
    }

    /// <summary>Üç kart poker: bahis konur, kartlara bakılıp ya bir o kadar daha konur ya da kaçılır. Krupiye damla açar.</summary>
    public sealed class ThreeCardPoker
    {
        public static readonly string[] Names = { "Yüksek Kart", "Per", "Renk", "Kent", "Üçlü", "Sıralı Renk" };
        static readonly int[] Bonus = { 0, 0, 0, 1, 4, 5 };
        readonly Shoe shoe;
        public readonly int[] Mine = new int[3], House = new int[3];
        public ThreeCardPoker(Random random) => shoe = new Shoe(random);
        public ThreeCardPoker(IEnumerable<int> order) => shoe = new Shoe(order);

        public void Deal()
        {
            shoe.Shuffle();
            for (int i = 0; i < 3; i++) { Mine[i] = shoe.Draw(); House[i] = shoe.Draw(); }
        }

        /// <summary>Üç kartın gücü: tür ve sıralı kart değerleri. Üç kartta kent renkten güçlüdür.</summary>
        public static int Score(IReadOnlyList<int> cards)
        {
            var r = new int[3];
            for (int i = 0; i < 3; i++) { int x = Cards.Rank(cards[i]); r[i] = x == 1 ? 14 : x; }
            Array.Sort(r);
            Array.Reverse(r);
            bool flush = Cards.Suit(cards[0]) == Cards.Suit(cards[1]) && Cards.Suit(cards[1]) == Cards.Suit(cards[2]);
            bool straight = r[0] == r[1] + 1 && r[1] == r[2] + 1;
            if (r[0] == 14 && r[1] == 3 && r[2] == 2) { straight = true; r = new[] { 3, 2, 1 }; }
            int kind = flush && straight ? 5 : r[0] == r[2] ? 4 : straight ? 3 : flush ? 2 : r[0] == r[1] || r[1] == r[2] ? 1 : 0;
            if (kind == 1 && r[1] == r[2]) r = new[] { r[1], r[2], r[0] };
            return kind << 12 | r[0] << 8 | r[1] << 4 | r[2];
        }
        public static int Kind(int score) => score >> 12;

        /// <summary>Krupiyenin eli oynar mı: damlı ya da daha iyi.</summary>
        public static bool Qualifies(int score) => Kind(score) > 0 || (score >> 8 & 15) >= 12;
        /// <summary>Önerilen oyun: Dam-6-4 ve üstüyle devam.</summary>
        public static bool ShouldPlay(IReadOnlyList<int> cards) => Score(cards) >= (12 << 8 | 6 << 4 | 4);

        /// <summary>Devam edenin geri aldığı toplam para; ilk bahis ve devam bahsi eşittir, ikisi de ante kadardır.</summary>
        public int Prize(int ante)
        {
            int mine = Score(Mine), house = Score(House), bonus = Bonus[Kind(mine)] * ante;
            if (!Qualifies(house)) return ante * 3 + bonus;
            return bonus + (mine > house ? ante * 4 : mine == house ? ante * 2 : 0);
        }
    }

    /// <summary>Kart savaşı: tek kart, büyük olan alır. Eşitse ya yarısıyla çekilinir ya da bir o kadar konup savaşılır.</summary>
    public sealed class CardWar
    {
        readonly Shoe shoe;
        public int Mine { get; private set; }
        public int House { get; private set; }
        public int MineWar { get; private set; } = -1;
        public int HouseWar { get; private set; } = -1;
        public CardWar(Random random) => shoe = new Shoe(random, 6, 40);
        public CardWar(IEnumerable<int> order) => shoe = new Shoe(order);

        static int High(int card) { int r = Cards.Rank(card); return r == 1 ? 14 : r; }
        public bool Tied => High(Mine) == High(House);

        public void Deal()
        {
            if (shoe.NeedsShuffle) shoe.Shuffle();
            Mine = shoe.Draw();
            House = shoe.Draw();
            MineWar = HouseWar = -1;
        }

        /// <summary>İlk kartların geri ödemesi; eşitlikte karar oyuncunundur.</summary>
        public int Prize(int bet) => High(Mine) > High(House) ? bet * 2 : 0;
        public static int Surrender(int bet) => bet / 2;

        /// <summary>Savaş: üç kart yakılır, ikinci kartlar açılır. Eşitlik de oyuncunundur. İki bahsin geri dönen toplamı.</summary>
        public int War(int bet)
        {
            for (int i = 0; i < 3; i++) shoe.Draw();
            MineWar = shoe.Draw();
            HouseWar = shoe.Draw();
            return High(MineWar) > High(HouseWar) ? bet * 3 : High(MineWar) == High(HouseWar) ? bet * 4 : 0;
        }
    }
}
