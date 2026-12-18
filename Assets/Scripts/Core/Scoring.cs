using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    public static class Scoring
    {
        public static int Score(IEnumerable<Tile> remaining, Face okey, Opening opening,
            int penalties, bool finished, bool lastOkey, bool fromHand, bool pairWinner)
        {
            int multiplier = opening == Opening.Pairs ? 2 : 1;
            if (finished) return penalties * multiplier - (lastOkey || fromHand ? 202 : 101);
            int points = opening == Opening.None ? 202 : remaining.Sum(t => t.Penalty(okey));
            return (points + penalties) * multiplier * (pairWinner ? 2 : 1);
        }
    }
}
