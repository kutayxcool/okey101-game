using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    /// <summary>
    /// Immutable settlement result for a completed 4-player Okey 101 match.
    /// </summary>
    public sealed class MatchSettlement
    {
        public int Stake { get; }
        public int Pot { get; }
        public int[] Ranks { get; }
        public int[] Payouts { get; }
        public int[] NetChanges { get; }

        public MatchSettlement(int stake, int[] ranks, int[] payouts)
        {
            Stake = Math.Max(0, stake);
            Pot = Stake * 4;
            Ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
            Payouts = payouts ?? throw new ArgumentNullException(nameof(payouts));
            NetChanges = new int[4];
            for (int i = 0; i < 4; i++) NetChanges[i] = Payouts[i] - Stake;
        }
    }

    /// <summary>
    /// Pure domain calculator for table stake entry deductions, rankings (lowest score wins),
    /// and match-end payouts:
    /// - Distinct 1st & 2nd: 2nd receives full refund (1x stake); 1st receives own stake + 3rd & 4th stakes (3x stake).
    /// - Ties conserve the exact 4x stake pot fairly.
    /// </summary>
    public static class StakeLedger
    {
        public const int DefaultStartingWallet = 10000;

        public static MatchSettlement Settle(int stake, int[] totals, bool teams, int[] teamTotals = null)
        {
            if (totals == null || totals.Length != 4) throw new ArgumentException("4 oyuncu puanı gerekli.", nameof(totals));
            int s = Math.Max(0, stake);
            var ranks = new int[4];
            var payouts = new int[4];

            if (teams)
            {
                int teamA = teamTotals != null && teamTotals.Length >= 4 ? teamTotals[0] : totals[0] + totals[2];
                int teamB = teamTotals != null && teamTotals.Length >= 4 ? teamTotals[1] : totals[1] + totals[3];
                if (teamA == teamB)
                {
                    for (int i = 0; i < 4; i++) { ranks[i] = 1; payouts[i] = s; }
                }
                else
                {
                    bool aWins = teamA < teamB;
                    for (int i = 0; i < 4; i++)
                    {
                        bool winner = (i % 2 == 0) ? aWins : !aWins;
                        ranks[i] = winner ? 1 : 3;
                        payouts[i] = winner ? s * 2 : 0;
                    }
                }
                return new MatchSettlement(s, ranks, payouts);
            }

            // Individual 4-player ranking: lower score = better rank.
            var groups = Enumerable.Range(0, 4)
                .GroupBy(i => totals[i])
                .OrderBy(g => g.Key)
                .Select(g => g.OrderBy(i => i).ToArray())
                .ToArray();

            int currentRank = 1;
            foreach (var group in groups)
            {
                foreach (int seat in group) ranks[seat] = currentRank;
                currentRank += group.Length;
            }

            if (s == 0) return new MatchSettlement(0, ranks, payouts);

            int pot = s * 4;
            var firstGroup = groups[0];

            if (firstGroup.Length == 4)
            {
                for (int i = 0; i < 4; i++) payouts[i] = s;
            }
            else if (firstGroup.Length >= 2)
            {
                // No distinct 2nd place: tied winners split the full pot evenly (3rd/4th forfeit).
                DistributeEvenly(payouts, firstGroup, pot);
            }
            else
            {
                // Distinct 1st place wins own stake + 3rd & 4th stakes (3x stake).
                payouts[firstGroup[0]] = s * 3;
                // Distinct 2nd place receives full refund (1x stake); tied 2nd-place players split that refund evenly.
                var secondGroup = groups[1];
                DistributeEvenly(payouts, secondGroup, s);
            }

            return new MatchSettlement(s, ranks, payouts);
        }

        private static void DistributeEvenly(int[] payouts, int[] seats, int amount)
        {
            if (seats.Length == 0 || amount <= 0) return;
            int share = amount / seats.Length;
            int rem = amount % seats.Length;
            for (int i = 0; i < seats.Length; i++)
                payouts[seats[i]] += share + (i < rem ? 1 : 0);
        }
    }
}
