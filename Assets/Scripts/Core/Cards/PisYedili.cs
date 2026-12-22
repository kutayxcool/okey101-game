using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;
using static Okey.Core.Cards.CardRules;

namespace Okey.Core.Cards
{
    public enum PisStage
    {
        Playing,
        HandOver,
        MatchOver
    }

    public sealed class PisYediliGame : EliminationGame
    {
        readonly List<int> pile = new();
        // Yaygın kuralda As da 8 gibi atlatır; ev kuralında As sıradan bir karttır.
        readonly bool aceSkips;
        public PisStage Stage { get; private set; }
        public int Direction { get; private set; }
        public int Top => pile[pile.Count - 1];
        public int PileCount => pile.Count;
        public int ActiveSuit { get; private set; }
        public int PendingDraw { get; private set; }
        public bool HasDrawn => DrawnCard >= 0;
        public int DrawnCard { get; private set; }
        internal int Following => Next(Turn, Direction);
        internal bool CanDraw => StockCount > 0 || pile.Count > 1;

        public PisYediliGame(Random random, int players = 4, Func<int, int[]> deckFor = null, bool aceSkips = true) : base(random, players, deckFor)
        {
            this.aceSkips = aceSkips;
            Reset();
        }

        void Reset()
        {
            int first = HandWinner;
            Begin(7);
            if (first >= 0)
                Turn = first;
            pile.Clear();
            pile.Add(Pop());
            ActiveSuit = Suit(Top);
            Direction = 1;
            PendingDraw = 0;
            DrawnCard = -1;
            Stage = PisStage.Playing;
        }

        public bool NextHand()
        {
            if (Stage != PisStage.HandOver)
                return Fail();
            Reset();
            return true;
        }

        internal bool Skips(int card) => Rank(card) == 8 || aceSkips && Rank(card) == 1;
        bool Active(int s) => Stage == PisStage.Playing && s == Turn;
        public bool CanPlay(int seat, int card) => Active(seat) && hands[seat].Contains(card) && (!HasDrawn || DrawnCard == card) && (PendingDraw > 0 ? Rank(card) == 7 : Rank(card) == 11 || Suit(card) == ActiveSuit || Rank(card) == Rank(Top));
        public IReadOnlyList<int> LegalPlays(int seat) => Active(seat) ? hands[seat].Where(c => CanPlay(seat, c)).ToArray() : Array.Empty<int>();
        internal static int Cost(int c) => Rank(c) switch
        {
            1 => 11,
            11 => 25,
            _ => Math.Min(10, Rank(c))};
        public bool Play(int seat, int card, int chosenSuit = -1)
        {
            int rank = Rank(card);
            if (!CanPlay(seat, card) || rank == 11 && (uint)chosenSuit > 3)
                return Fail();
            hands[seat].Remove(card);
            pile.Add(card);
            DrawnCard = -1;
            ActiveSuit = rank == 11 ? chosenSuit : Suit(card);
            Emit(CardEventKind.Played, seat, card);
            if (rank == 11)
                Emit(CardEventKind.SuitChosen, seat, value: chosenSuit);
            if (hands[seat].Count == 0)
            {
                PendingDraw = 0;
                Stage = Finish(seat, i => hands[i].Sum(Cost) * (rank == 11 ? 2 : 1)) ? PisStage.MatchOver : PisStage.HandOver;
                return true;
            }

            if (rank == 7)
                PendingDraw += 3;
            if (rank == 10)
            {
                Direction = -Direction;
                Emit(CardEventKind.Reversed, seat, value: Direction);
            }

            Turn = Following;
            if (Skips(card) || rank == 10 && Next(Turn, Direction) == seat)
            {
                Emit(CardEventKind.Skipped, Turn);
                Turn = Following;
            }

            return true;
        }

        public bool Draw(int seat)
        {
            if (!Active(seat) || HasDrawn || !CanDraw)
                return Fail();
            for (int i = 0; i < Math.Max(1, PendingDraw) && CanDraw; i++)
            {
                if (StockCount == 0)
                {
                    Recycle(pile.Take(pile.Count - 1));
                    pile.RemoveRange(0, pile.Count - 1);
                }

                DrawnCard = Pop();
                Give(seat, DrawnCard);
                Emit(CardEventKind.Drew, seat, DrawnCard);
            }

            if (PendingDraw > 0)
                Advance();
            return true;
        }

        void Advance()
        {
            PendingDraw = 0;
            DrawnCard = -1;
            Turn = Following;
        }

        public bool Pass(int seat)
        {
            if (!Active(seat) || !HasDrawn && CanDraw)
                return Fail();
            Emit(CardEventKind.Pass, seat);
            Advance();
            return true;
        }
    }

    public static class PisYediliBot
    {
        public static void Act(PisYediliGame g, int seat, Difficulty d, Random r)
        {
            if (seat < 0 || seat != g.Turn)
                return;
            var a = g.LegalPlays(seat);
            if (a.Count == 0)
            {
                if (g.HasDrawn || !g.CanDraw)
                    g.Pass(seat);
                else
                    g.Draw(seat);
                return;
            }

            bool easy = d == Difficulty.Easy, hard = d == Difficulty.Hard;
            bool threat = g.Hand(g.Following).Count <= (hard ? 2 : 3);
            int Weight(int c) => Rank(c) switch
            {
                7 when threat => 60,
                _ when threat && g.Skips(c) => 50,
                11 when !hard => -1,
                _ => PisYediliGame.Cost(c)};
            int card = easy ? a.Pick(r) : a.OrderByDescending(Weight).First();
            g.Play(seat, card, easy ? r.Next(4) : Enumerable.Range(0, 4).OrderByDescending(s => g.Hand(seat).Count(c => c != card && Suit(c) == s)).First());
        }
    }
}
