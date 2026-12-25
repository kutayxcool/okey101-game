using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Party
{
    /// <summary>
    /// Blöf: elini ilk bitiren kazanır. Turu açan bir ile dört kartı kapalı atıp sayısını söyler; sıradaki ya aynı sayıdan attığını
    /// söyleyerek ekler, ya pas geçer, ya da "Blöf!" der. Açılan kartlar söylenen gibi değilse atan, doğruysa inanmayan yığını alır.
    /// Herkes pas geçerse yığın kenara gider, son atan yeni turu açar.
    /// </summary>
    public sealed class BlofGame : PartyGame
    {
        public const int Most = 4;
        readonly List<int>[] hands;
        readonly List<int> pile = new List<int>();
        int passes;
        /// <summary>Turun söylenen sayısı (1–13); tur açılmadıysa 0.</summary>
        public int Rank { get; private set; }
        /// <summary>Son söylenen sayı; "Blöf!" denip tur kapanınca da kalır.</summary>
        public int LastRank { get; private set; }
        public int LastSeat { get; private set; } = -1;
        public int LastCount { get; private set; }
        /// <summary>Son "Blöf!" ile açılan kartlar; yeni atışta silinir.</summary>
        public int[] Shown { get; private set; } = new int[0];
        public int Caller { get; private set; } = -1;
        public bool ShownTrue { get; private set; }
        public int PileCount => pile.Count;
        /// <summary>Elini bitiren, son atışına inanılırsa kazanır.</summary>
        public int Emptied { get; private set; } = -1;

        public BlofGame(Random random, bool[] present, int starter = -1) : base(random, present)
        {
            hands = Enumerable.Range(0, Seats).Select(_ => new List<int>()).ToArray();
            var deck = Enumerable.Range(0, 52).OrderBy(_ => random.Next()).ToList();
            int players = present.Count(p => p), at = -1;
            // Kartlar eşit dağılır; artan kartlar yığının altına kapalı girer.
            for (int i = 0; i < 52 / players * players; i++) { at = NextSeat(at < 0 ? Seats - 1 : at); hands[at].Add(deck[i]); }
            for (int i = 52 / players * players; i < 52; i++) pile.Add(deck[i]);
            foreach (var h in hands) Sort(h);
            Turn = NextSeat(starter >= 0 ? (starter + Seats - 1) % Seats : random.Next(Seats));
            Emit(PartyEventKind.Started, Turn);
        }

        public static readonly string[] RankNames = { "", "As", "2", "3", "4", "5", "6", "7", "8", "9", "10", "Vale", "Kız", "Papaz" };
        public static int RankOf(int card) => card % 13 + 1;
        static void Sort(List<int> h) => h.Sort((a, b) => (RankOf(a) * 4 + a / 13).CompareTo(RankOf(b) * 4 + b / 13));
        public int[] Hand(int s) => hands[s].ToArray();
        public int Count(int s) => hands[s].Count;
        public bool Opening => Rank == 0;

        /// <summary>Kapalı atış. Turu açarken sayı da söylenir; sonrakiler turun sayısından atmış sayılır.</summary>
        public bool Lay(int s, int[] cards, int rank)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            if (Emptied >= 0) return Fail("Eli biten var: inan ya da blöf de.");
            if (cards == null || cards.Length < 1 || cards.Length > Most) return Fail("Bir ile dört arası kart atılır.");
            if (cards.Distinct().Count() != cards.Length || cards.Any(c => !hands[s].Contains(c))) return Fail("Bu kartlar elinde yok.");
            if (Opening)
            {
                if (rank < 1 || rank > 13) return Fail("Önce hangi sayıyı söylediğini seç.");
                Rank = LastRank = rank;
            }
            foreach (int c in cards) { hands[s].Remove(c); pile.Add(c); }
            Shown = new int[0];
            Caller = -1;
            LastSeat = s;
            LastCount = cards.Length;
            passes = 0;
            Emit(PartyEventKind.Laid, s, cards.Length, Rank);
            if (hands[s].Count == 0) { Emptied = s; Emit(PartyEventKind.Emptied, s); }
            Turn = NextSeat(s);
            return true;
        }

        public bool Pass(int s)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            if (Opening) return Fail("Turu sen açıyorsun, kart atmalısın.");
            Emit(PartyEventKind.Passed, s);
            passes++;
            Turn = NextSeat(s);
            if (Turn != LastSeat) return true;
            // Kimse inanmazlık etmedi.
            if (Emptied >= 0) { Win(Emptied); return true; }
            Emit(PartyEventKind.Swept, LastSeat, pile.Count);
            pile.Clear();
            Rank = 0;
            return true;
        }

        public bool Call(int s)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            if (Opening || LastSeat < 0 || LastSeat == s) return Fail("Açılacak kart yok.");
            Shown = pile.Skip(pile.Count - LastCount).ToArray();
            Caller = s;
            Emit(PartyEventKind.Called, s, LastSeat, LastCount);
            ShownTrue = Shown.All(c => RankOf(c) == Rank);
            int taker = ShownTrue ? s : LastSeat;
            Emit(ShownTrue ? PartyEventKind.Honest : PartyEventKind.Caught, taker, pile.Count);
            hands[taker].AddRange(pile);
            Sort(hands[taker]);
            pile.Clear();
            Rank = 0;
            if (ShownTrue && Emptied >= 0) { Win(Emptied); return true; }
            Emptied = -1;
            // Haklı çıkan yeni turu açar.
            Turn = ShownTrue ? LastSeat : s;
            return true;
        }
    }

    /// <summary>Botun gördüğü yalnız kendi eli ve masada herkesin bildiğidir.</summary>
    public static class BlofBot
    {
        public static void Act(BlofGame g, int s, int level, Random random)
        {
            if (g.Turn != s) return;
            var hand = g.Hand(s);
            if (g.Opening) { Open(g, s, hand, level, random); return; }
            int own = hand.Count(c => BlofGame.RankOf(c) == g.Rank), left = 4 - own;
            double doubt = g.LastCount > left ? 1 : Doubt(g, own, level, random);
            // Son kartlarını atana bakmadan inanılmaz.
            if (g.Emptied >= 0) { if (doubt > .22 || random.NextDouble() < .75) g.Call(s); else g.Pass(s); return; }
            if (random.NextDouble() < doubt) { g.Call(s); return; }
            var honest = hand.Where(c => BlofGame.RankOf(c) == g.Rank).ToArray();
            if (honest.Length > 0) { g.Lay(s, honest, g.Rank); return; }
            // Yığın küçükken blöf ucuzdur.
            double bluff = (level == 0 ? .25 : level == 1 ? .45 : .60) - g.PileCount * .016;
            if (random.NextDouble() < bluff) g.Lay(s, Worst(hand, 1 + random.Next(Math.Min(2, hand.Length))), g.Rank);
            else g.Pass(s);
        }

        static double Doubt(BlofGame g, int own, int level, Random random)
        {
            // Söylenen kadar kartın gerçekten onda olma ihtimali azaldıkça kuşku büyür.
            double p = g.LastCount == 1 ? .10 : g.LastCount == 2 ? .22 : g.LastCount == 3 ? .48 : .72;
            p += own * .16 + (g.Count(g.LastSeat) <= 3 ? .18 : 0) - g.PileCount * .008;
            // Boş yere inanmamak yığını kendine çeker: usta seyrek, acemi olur olmaz çağırır.
            return level == 0 ? .8 * p + .15 * random.NextDouble() : level == 1 ? .5 * p : .32 * p;
        }

        static void Open(BlofGame g, int s, int[] hand, int level, Random random)
        {
            var groups = hand.GroupBy(BlofGame.RankOf).OrderBy(x => random.Next()).ToArray();
            var best = groups.OrderByDescending(x => x.Count()).First();
            // Çoğu zaman doğru söyler; arada bir grubun yanına yabancı kart sokar.
            var cards = best.ToList();
            if (cards.Count < BlofGame.Most && hand.Length > cards.Count && random.NextDouble() < (level == 0 ? .15 : .30))
                cards.Add(hand.First(c => BlofGame.RankOf(c) != best.Key));
            g.Lay(s, cards.ToArray(), best.Key);
        }

        static int[] Worst(int[] hand, int count) => hand.GroupBy(BlofGame.RankOf).OrderBy(x => x.Count()).SelectMany(x => x).Take(count).ToArray();
    }
}
