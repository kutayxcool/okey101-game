using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;
using static Okey.Core.Cards.CardRules;

namespace Okey.Core.Cards
{
    public enum BatakVariant
    {
        IhaleliTekli,
        IhaleliEsli,
        Gommeli,
        KozMaca
    }

    public enum BatakStage
    {
        Bidding,
        Burying,
        ChoosingTrump,
        Playing,
        HandOver,
        MatchOver
    }

    public sealed class BatakGame : TrickGame
    {
        public BatakVariant Variant { get; }
        public int HandsTotal { get; }
        public BatakStage Stage { get; private set; }
        public bool Teams => Variant == BatakVariant.IhaleliEsli;

        bool Spades => Variant == BatakVariant.KozMaca;

        bool Hidden => Variant == BatakVariant.Gommeli;
        public int MinBid => Spades ? 1 : Teams ? 7 : 5;
        public int MaxBid => Hidden ? 12 : 13;
        public int HighBid { get; private set; }
        public int Bidder { get; private set; }
        public int[] Bids { get; private set; }
        public bool TrumpBroken { get; private set; }
        public IReadOnlyList<int> Kitty => stock.AsReadOnly();
        public int[] LastHandScores { get; private set; }
        protected override bool Playing => Stage == BatakStage.Playing;

        public BatakGame(Random random, BatakVariant variant, int handsTotal, Func<int, int[]> deckFor = null) : base(random, deckFor)
        {
            Variant = variant;
            HandsTotal = handsTotal;
            Reset();
        }

        void Reset()
        {
            Deal(MaxBid);
            Stage = BatakStage.Bidding;
            HighBid = 0;
            Bidder = -1;
            TrumpBroken = false;
            Bids = Enumerable.Repeat(-1, 4).ToArray();
            LastHandScores = new int[4];
            if (Spades)
                Trump = 0;
        }

        public bool NextHand()
        {
            if (Stage != BatakStage.HandOver)
                return Fail();
            Reset();
            return true;
        }

        public bool IsPartner(int a, int b) => Teams && a >= 0 && a < 4 && b == (a + 2) % 4;
        public bool CanPass => !Spades && (HighBid > 0 || Bids.Count(x => x == 0) < 3);

        public bool PlaceBid(int seat, int amount)
        {
            if (Stage != BatakStage.Bidding || seat != Turn)
                return Fail();
            if (amount == 0 ? !CanPass : amount < MinBid || amount > MaxBid || amount <= HighBid)
                return Fail("Geçersiz ihale sözü.");
            Bids[seat] = amount;
            Emit(amount == 0 ? CardEventKind.Pass : CardEventKind.Bid, seat, value: amount);
            if (Spades)
            {
                Turn = (seat + 1) % 4;
                if (Bids.All(x => x > 0))
                    Stage = BatakStage.Playing;
                return true;
            }

            if (amount > 0)
            {
                HighBid = amount;
                Bidder = seat;
            }

            if (HighBid == MaxBid || HighBid > 0 && Bids.Count(b => b == 0) == 3)
            {
                Turn = Leader = Bidder;
                Stage = BatakStage.ChoosingTrump;
                if (Hidden)
                {
                    while (stock.Count > 0)
                        Give(Turn, Pop());
                    Stage = BatakStage.Burying;
                }
            }
            else
                do
                {
                    Turn = (Turn + 1) % 4;
                }
                while (Bids[Turn] == 0);
            return true;
        }

        public bool Bury(int seat, int[] cards)
        {
            if (Stage != BatakStage.Burying || seat != Turn || cards?.Length != 4 || cards.Distinct().Count() != 4 || !cards.All(hands[seat].Contains))
                return Fail();
            foreach (int c in cards)
            {
                hands[seat].Remove(c);
                stock.Add(c);
            }

            Emit(CardEventKind.Buried, seat, value: 4);
            Stage = BatakStage.ChoosingTrump;
            return true;
        }

        public bool ChooseTrump(int seat, int suit)
        {
            if (Stage != BatakStage.ChoosingTrump || seat != Turn || suit < 0 || suit > 3)
                return Fail();
            Trump = suit;
            Emit(CardEventKind.Trump, seat, value: suit);
            Stage = BatakStage.Playing;
            return true;
        }

        protected override void Observe(int card)
        {
            if (LedSuit >= 0 && LedSuit != Trump && Suit(card) == Trump)
                TrumpBroken = true;
        }

        protected override IEnumerable<int> Allowed(List<int> h) => LedSuit < 0 && !TrumpBroken ? Prefer(h, c => Suit(c) != Trump) : Follow(h);
        protected override void FinishTrick(int s)
        {
            if (TricksTaken.Sum() != MaxBid)
                return;
            for (int i = 0; i < 4; i++)
            {
                int n = TricksTaken[i] + (Teams ? TricksTaken[(i + 2) % 4] : 0);
                int target = Spades ? Bids[i] : i == Bidder || IsPartner(i, Bidder) ? HighBid : 0;
                LastHandScores[i] = n >= target ? n : -target;
            }

            Stage = End(LastHandScores, HandsTotal) ? BatakStage.MatchOver : BatakStage.HandOver;
        }
    }

    public static class BatakBot
    {
        // Eldeki kartların, koz `trump` olursa getirmesi beklenen levha sayısı.
        internal static double Estimate(IReadOnlyList<int> h, int trump)
        {
            double sum = 0, shortSuits = 0;
            int trumps = h.Count(c => Suit(c) == trump);
            for (int s = 0; s < 4; s++)
            {
                var suit = h.Where(c => Suit(c) == s).Select(Power).ToArray();
                int n = suit.Length;
                bool t = s == trump;
                if (suit.Contains(14)) sum += t ? 1 : .9;
                if (suit.Contains(13)) sum += n >= 2 ? (t ? .9 : .65) : .3;
                if (suit.Contains(12)) sum += n >= 3 ? (t ? .7 : .3) : .1;
                if (t) sum += Math.Max(0, n - 3) * .75;
                else if (n < 2) shortSuits += n == 0 ? 1 : .5;
            }
            return sum + Math.Min(shortSuits, Math.Max(0, trumps - 2)) * .6;
        }

        static int BestTrump(IReadOnlyList<int> h) => Enumerable.Range(0, 4).OrderByDescending(s => Estimate(h, s)).First();

        public static void Act(BatakGame g, int seat, Difficulty d, Random r)
        {
            if (seat < 0 || seat != g.Turn)
                return;
            var h = g.Hand(seat);
            bool easy = d == Difficulty.Easy;
            int suit = g.Trump >= 0 ? g.Trump : BestTrump(h);
            switch (g.Stage)
            {
                case BatakStage.Bidding:
                    int min = Math.Max(g.MinBid, g.HighBid + 1);
                    // Eşlide ortağın ortalama katkısı, gömmelide değişen dört kart eklenir. Kolay bot elini kabaca tartar, biraz da abartır.
                    double hope = Estimate(h, suit) + (g.Teams ? 2.6 : g.Variant == BatakVariant.Gommeli ? 1 : 0)
                        + (easy ? r.NextDouble() * 2 - .7 : 0);
                    int estimate = (int)Math.Floor(hope + (d == Difficulty.Hard ? .15 : 0));
                    int bid = estimate < min && g.CanPass ? 0 : Math.Min(g.MaxBid, Math.Max(min, estimate));
                    g.PlaceBid(seat, bid);
                    break;
                case BatakStage.Burying:
                    g.Bury(seat, h.OrderBy(c => Power(c) + (Suit(c) == suit ? 20 : 0) + (easy ? r.Next(6) : 0)).Take(4).ToArray());
                    break;
                case BatakStage.ChoosingTrump:
                    g.ChooseTrump(seat, suit);
                    break;
                case BatakStage.Playing:
                    g.Play(seat, easy && r.Next(4) == 0 ? g.LegalPlays(seat).Pick(r) : g.Attack(seat, d, g.IsPartner(seat, g.TrickWinner)));
                    break;
            }
        }
    }
}
