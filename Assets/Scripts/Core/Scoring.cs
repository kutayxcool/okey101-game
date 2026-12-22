using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    public static class Scoring
    {
        public static int Score(IEnumerable<Tile> remaining, Face okey, Opening opening,
            int penalties, bool finished, bool lastOkey, bool fromHand, bool pairWinner, bool doubled = false)
        {
            int multiplier = opening == Opening.Pairs ? 2 : 1;
            if (finished) return penalties * multiplier - (lastOkey || fromHand ? 202 : 101);
            int points = opening == Opening.None ? 202 : remaining.Sum(t => t.Penalty(okey));
            // doubled: eli okeyle ya da elden bitiren oyuncu ötekilerin puanını iki katına çıkarır.
            return (points + penalties) * multiplier * (pairWinner ? 2 : 1) * (doubled ? 2 : 1);
        }

        // Scores only valid contiguous melds arranged on the 2x15 rack (separated by empty slots).
        // If an extra non-fitting tile touches a meld with no gap, that whole block becomes invalid (0 pts).
        public static int RackMeldPoints(int[] rack, Face okey, out int pairs, int ignoreSlot = -1)
        {
            RackSummary(rack, okey, out int meldPts, out pairs, out _, out _, ignoreSlot);
            return meldPts;
        }

        // Computes both melded/paired stats AND remaining unmelded hand penalty points
        // for series/group opening (unmeldedNormal) and pairs opening (unmeldedPairs).
        public static void RackSummary(int[] rack, Face okey, out int meldPoints, out int pairs,
            out int unmeldedNormal, out int unmeldedPairs, int ignoreSlot = -1)
        {
            meldPoints = 0;
            pairs = 0;
            unmeldedNormal = 0;
            unmeldedPairs = 0;
            if (rack == null || rack.Length < 30) return;

            int totalPenalty = 0;
            int meldedPenalty = 0;
            int pairedPenalty = 0;
            var block = new List<Tile>(15);
            for (int row = 0; row < 2; row++)
            {
                block.Clear();
                for (int col = 0; col <= 15; col++)
                {
                    int slot = row * 15 + col;
                    int id = col < 15 && slot != ignoreSlot ? rack[slot] : -1;
                    if (id >= 0)
                    {
                        var tile = new Tile(id);
                        block.Add(tile);
                        totalPenalty += tile.Penalty(okey);
                        continue;
                    }
                    if (block.Count >= 3)
                    {
                        var meld = Meld.Validate(block, okey);
                        if (meld != null && (meld.Kind == MeldKind.Run || meld.Kind == MeldKind.Group))
                        {
                            meldPoints += meld.Points;
                            foreach (var t in block) meldedPenalty += t.Penalty(okey);
                        }
                    }
                    else if (block.Count == 2)
                    {
                        var pair = Meld.Validate(block, okey);
                        if (pair != null && pair.Kind == MeldKind.Pair)
                        {
                            pairs++;
                            foreach (var t in block) pairedPenalty += t.Penalty(okey);
                        }
                    }
                    block.Clear();
                }
            }
            unmeldedNormal = totalPenalty - meldedPenalty;
            unmeldedPairs = totalPenalty - pairedPenalty;
        }
    }
}
