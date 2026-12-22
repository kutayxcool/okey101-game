using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;
using static Okey.Core.Cards.CardRules;

namespace Okey.Core.Cards
{
    public enum KingContract
    {
        ElAlmaz,
        KupaAlmaz,
        ErkekAlmaz,
        KizAlmaz,
        Rifki,
        SonIki,
        Koz
    }

    public enum KingStage
    {
        Choosing,
        Playing,
        HandOver,
        MatchOver
    }

    public sealed class KingGame : TrickGame
    {
        readonly int[] ceza = new int[4], koz = new int[4], times = new int[7];
        bool broken;
        int targets;
        public int Chooser => (Dealer + 1) % 4;
        public KingContract Contract { get; private set; }
        public KingStage Stage { get; private set; }
        public int[] HandPoints { get; private set; }

        public int CezaLeft(int seat) => 3 - ceza[seat];
        public int KozLeft(int seat) => 2 - koz[seat];
        public int TimesPlayed(KingContract contract) => times[(int)contract];
        protected override bool Playing => Stage == KingStage.Playing;

        public KingGame(Random random, Func<int, int[]> deckFor = null) : base(random, deckFor)
        {
            Reset();
        }

        void Reset()
        {
            Deal(13);
            broken = false;
            targets = 0;
            HandPoints = new int[4];
            Stage = KingStage.Choosing;
        }

        public bool NextHand()
        {
            if (Stage != KingStage.HandOver)
                return Fail();
            Reset();
            return true;
        }

        public bool CanChoose(int seat, KingContract contract) => Stage == KingStage.Choosing && seat == Chooser && (uint)contract <= 6 && (contract == KingContract.Koz ? KozLeft(seat) > 0 : CezaLeft(seat) > 0 && TimesPlayed(contract) < 2);
        public bool Choose(int seat, KingContract contract, int trumpSuit = -1)
        {
            if (!CanChoose(seat, contract) || contract == KingContract.Koz && (uint)trumpSuit > 3)
                return Fail();
            Contract = contract;
            times[(int)contract]++;
            Emit(CardEventKind.Contract, seat, value: (int)contract);
            if (contract == KingContract.Koz)
            {
                koz[seat]++;
                Trump = trumpSuit;
                Emit(CardEventKind.Trump, seat, value: Trump);
            }
            else
                ceza[seat]++;
            Stage = KingStage.Playing;
            return true;
        }

        protected override void Observe(int card)
        {
            if (LedSuit >= 0 && LedSuit != 1 && Suit(card) == 1)
                broken = true;
        }

        internal static bool Target(KingContract k, int c) => k switch
        {
            KingContract.KupaAlmaz => Suit(c) == 1,
            KingContract.Rifki => c == 25,
            KingContract.KizAlmaz => Rank(c) == 12,
            KingContract.ErkekAlmaz => Rank(c) == 11 || Rank(c) == 13,
            _ => false
        };
        protected override IEnumerable<int> Allowed(List<int> h)
        {
            if (Trump >= 0)
                return Follow(h);
            if (LedSuit < 0)
                return !broken && (Contract == KingContract.KupaAlmaz || Contract == KingContract.Rifki) ? Prefer(h, c => Suit(c) != 1) : h;
            if (Contract == KingContract.Rifki && LedSuit == 1 && h.Contains(25) && (!h.Contains(13) || Trick.Any(t => t.card == 13)))
                return new[]
                {
                    25
                };
            // Rengi olmayan, oyunun ceza kartını (Kupa Almaz'da kupa) atmak zorundadır.
            if (!h.Any(c => Suit(c) == LedSuit))
                return Prefer(h, c => Target(Contract, c));
            return Follow(h);
        }

        protected override void FinishTrick(int s)
        {
            int n = LastTrick.Count(t => Target(Contract, t.card));
            targets += n;
            int count = TricksTaken.Sum();
            HandPoints[s] += Contract switch
            {
                KingContract.ElAlmaz => -50,
                KingContract.Koz => 50,
                KingContract.SonIki => count >= 12 ? -180 : 0,
                KingContract.KupaAlmaz => -30 * n,
                KingContract.ErkekAlmaz => -60 * n,
                KingContract.KizAlmaz => -100 * n,
                _ => -320 * n
            };
            int limit = Contract switch
            {
                KingContract.KupaAlmaz => 13,
                KingContract.ErkekAlmaz => 8,
                KingContract.KizAlmaz => 4,
                KingContract.Rifki => 1,
                _ => int.MaxValue
            };
            if (count == 13 || targets >= limit)
                Stage = End(HandPoints, 20) ? KingStage.MatchOver : KingStage.HandOver;
        }
    }

    public static class KingBot
    {
        public static void Act(KingGame g, int seat, Difficulty d, Random r)
        {
            if (seat < 0 || seat != g.Turn)
                return;
            bool easy = d == Difficulty.Easy;
            if (g.Stage == KingStage.Choosing)
            {
                var h = g.Hand(seat);
                int suit = easy ? r.Next(4) : BestSuit(h);
                int high = h.Count(c => Power(c) >= 11);
                int Risk(KingContract k) => k switch
                {
                    KingContract.Koz => 14 - high - 2 * h.Count(c => Suit(c) == suit),
                    KingContract.ElAlmaz => high * 2 - 2,
                    KingContract.SonIki => high + 1,
                    _ => h.Count(c => KingGame.Target(k, c)) * 3 + high / 2
                };
                var options = Enum.GetValues(typeof(KingContract)).Cast<KingContract>().Where(k => g.CanChoose(seat, k)).ToArray();
                g.Choose(seat, easy ? options.Pick(r) : options.OrderBy(Risk).First(), suit);
                return;
            }

            var a = g.LegalPlays(seat);
            if (easy)
                g.Play(seat, a.Pick(r));
            else if (g.Trump >= 0)
                g.Play(seat, g.Attack(seat, d));
            else
            {
                var safe = a.Where(c => !g.Wins(c)).OrderByDescending(c => KingGame.Target(g.Contract, c)).ThenByDescending(Power);
                g.Play(seat, safe.Any() ? safe.First() : a.OrderBy(Power).First());
            }
        }
    }
}
