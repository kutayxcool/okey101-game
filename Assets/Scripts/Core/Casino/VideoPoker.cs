using System;
using System.Collections.Generic;

namespace Okey.Core.Casino
{
    /// <summary>
    /// Vale ve üstü video poker: beş kart, istenenler tutulur, kalanı bir kez değişir.
    /// Ful 6, renk 5 öder; doğru oynayana uzun vadede %95 döner.
    /// </summary>
    public sealed class VideoPoker
    {
        public static readonly (string name, int pay)[] Table =
        {
            ("Floş Royal", 800), ("Sıralı Renk", 50), ("Kare", 25), ("Ful", 6), ("Renk", 5), ("Kent", 4), ("Üçlü", 3), ("Döper", 2), ("Vale ve üstü per", 1)
        };

        readonly Shoe shoe;
        public readonly int[] Hand = new int[5];
        public bool Dealt { get; private set; }

        public VideoPoker(Random random) => shoe = new Shoe(random);
        public VideoPoker(IEnumerable<int> order) => shoe = new Shoe(order);

        public void Deal()
        {
            shoe.Shuffle();
            for (int i = 0; i < 5; i++) Hand[i] = shoe.Draw();
            Dealt = true;
        }

        /// <summary>Tutulmayan kartlar değişir. Dönen: ödeme tablosundaki satır, kazanç yoksa -1.</summary>
        public int Draw(bool[] hold)
        {
            if (!Dealt) return -1;
            for (int i = 0; i < 5; i++) if (!hold[i]) Hand[i] = shoe.Draw();
            Dealt = false;
            return Row(Hand);
        }

        public static int Row(IReadOnlyList<int> cards)
        {
            int score = PokerHand.Best(cards), c = PokerHand.Category(score);
            if (c == 0) return -1;
            if (c == 1) return (score >> 16 & 15) >= 11 ? 8 : -1;
            return c == 8 ? (score >> 16 & 15) == 14 ? 0 : 1 : 9 - c;
        }

        /// <summary>Sade ama iyi bir öneri: hazır el, dörtlü renk ya da kent, per, yüksek kartlar.</summary>
        public static bool[] Advice(IReadOnlyList<int> cards)
        {
            var hold = new bool[5];
            int row = Row(cards);
            if (row is >= 0 and <= 5) { for (int i = 0; i < 5; i++) hold[i] = true; return hold; }
            int R(int i) { int r = Cards.Rank(cards[i]); return r == 1 ? 14 : r; }
            int S(int i) => Cards.Suit(cards[i]);
            var ranks = new int[15];
            var suits = new int[4];
            for (int i = 0; i < 5; i++) { ranks[R(i)]++; suits[S(i)]++; }
            bool four = Array.Exists(suits, n => n == 4), pair = Array.Exists(ranks, n => n >= 2);
            if (pair && !(four && row < 0))
            {
                for (int i = 0; i < 5; i++) hold[i] = ranks[R(i)] >= 2;
                return hold;
            }
            if (four)
            {
                for (int i = 0; i < 5; i++) hold[i] = suits[S(i)] == 4;
                return hold;
            }
            for (int low = 2; low <= 10; low++)
            {
                int n = 0;
                for (int r = low; r < low + 4; r++) if (ranks[r] == 1) n++;
                if (n < 4) continue;
                for (int i = 0; i < 5; i++) hold[i] = R(i) >= low && R(i) < low + 4;
                return hold;
            }
            for (int i = 0, kept = 0; i < 5 && kept < 2; i++) if (R(i) >= 11) { hold[i] = true; kept++; }
            return hold;
        }
    }
}
