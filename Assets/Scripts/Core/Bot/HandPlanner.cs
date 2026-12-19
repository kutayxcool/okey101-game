using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Bot
{
    public sealed class HandPlan
    {
        public int Points { get; internal set; }
        public int[][] Groups { get; internal set; } = Array.Empty<int[]>();
    }

    public static class HandPlanner
    {
        public static HandPlan PlanHand(IEnumerable<Tile> tiles, Face okey,
            int? requiredId = null, bool reserveDiscard = false)
            => new Search(tiles, okey, requiredId, reserveDiscard).Run();

        public static int[][] BestPairs(IEnumerable<Tile> tiles, Face okey, int? requiredId = null)
        {
            var hand = tiles.OrderByDescending(t => t.Id == requiredId).ToArray();
            var wild = new Queue<Tile>(hand.Where(t => t.IsJoker(okey)));
            var pairs = new List<int[]>();
            var single = new List<Tile>();
            foreach (var group in hand.Where(t => !t.IsJoker(okey)).GroupBy(t => t.Resolve(okey)))
            {
                var same = group.ToArray();
                if (same.Length == 2) pairs.Add(new[] { same[0].Id, same[1].Id });
                else single.Add(same[0]);
            }
            // Pair any Okey (joker) tile with the highest-value unpaired tile (or requiredId first when forced).
            var orderedSingles = single
                .OrderByDescending(t => requiredId.HasValue && t.Id == requiredId.Value)
                .ThenByDescending(t => t.Resolve(okey).Number)
                .ThenBy(t => (int)t.Resolve(okey).Color)
                .ThenBy(t => t.Id);
            foreach (var t in orderedSingles)
            {
                if (wild.Count == 0) break;
                pairs.Add(new[] { t.Id, wild.Dequeue().Id });
            }
            if (wild.Count == 2) pairs.Add(new[] { wild.Dequeue().Id, wild.Dequeue().Id });
            return pairs
                .OrderByDescending(p => requiredId.HasValue && p.Contains(requiredId.Value))
                .ThenByDescending(p => new Tile(p[0]).IsJoker(okey) ? 13 : new Tile(p[0]).Resolve(okey).Number)
                .ToArray();
        }

        // A bit identifies a physical tile, so two copies never compete for the same bit.
        // Enumerate only runs of length 3..5. Every longer run splits into such runs.
        private sealed class Search
        {
            private const int Impossible = -10000;
            private readonly Tile[] hand;
            private readonly int[] copies = new int[52];
            private readonly int wild;
            private readonly int required;
            private readonly bool reserve;
            private readonly List<(int mask, int points)>[] options;
            private readonly Dictionary<int, (int points, int choice)> memo = new();
            private readonly int[] pattern = new int[5];

            public Search(IEnumerable<Tile> tiles, Face okey, int? requiredId, bool reserveDiscard)
            {
                hand = tiles.OrderBy(t => t.IsJoker(okey) ? 52 : t.Resolve(okey).Index).ToArray();
                if (hand.Length > 30 || hand.Distinct().Count() != hand.Length)
                    throw new ArgumentException("Geçersiz ıstaka.");
                reserve = reserveDiscard;
                options = new List<(int, int)>[hand.Length];
                for (int i = 0; i < hand.Length; i++)
                {
                    var t = hand[i];
                    if (t.IsJoker(okey)) wild |= 1 << i;
                    else copies[t.Resolve(okey).Index] |= 1 << i;
                    if (t.Id == requiredId) required = 1 << i;
                    options[i] = new List<(int, int)>();
                }
                if (requiredId.HasValue && required == 0) required = -1;
            }

            private static int Index(int bit)
            {
                int index = 0;
                while ((bit >>= 1) != 0) index++;
                return index;
            }

            private void Expand(int length, int points, int pos = 0, int mask = 0)
            {
                if (pos == length)
                {
                    var list = options[Index(mask & -mask)];
                    // Different joker placements can produce the same physical set.
                    if (wild != 0)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            if (list[i].mask != mask) continue;
                            if (list[i].points < points) list[i] = (mask, points);
                            return;
                        }
                    }
                    list.Add((mask, points));
                    return;
                }
                int available = (copies[pattern[pos]] | wild) & ~mask;
                while (available != 0)
                {
                    int bit = available & -available;
                    available ^= bit;
                    Expand(length, points, pos + 1, mask | bit);
                }
            }

            private void Generate()
            {
                for (int color = 0; color < 4; color++)
                for (int start = 1; start <= 11; start++)
                {
                    int points = 0;
                    for (int i = 0; i < 5 && start + i <= 13; i++)
                    {
                        int number = start + i;
                        pattern[i] = color * 13 + number - 1;
                        points += number;
                        if (i >= 2) Expand(i + 1, points);
                    }
                }
                for (int number = 1; number <= 13; number++)
                for (int omit = 0; omit <= 4; omit++)
                {
                    int count = 0;
                    for (int c = 0; c < 4; c++)
                        if (c != omit) pattern[count++] = c * 13 + number - 1;
                    Expand(count, count * number);
                }
            }

            // Branch on the lowest remaining bit. A skipped natural tile can be discarded.
            private int Solve(int mask, bool needDiscard)
            {
                if (mask == 0) return needDiscard ? Impossible : 0;
                int key = needDiscard ? ~mask : mask;
                if (memo.TryGetValue(key, out var cached)) return cached.points;
                int bit = mask & -mask;
                int best = bit == required ? Impossible : Solve(mask ^ bit, needDiscard && (bit & wild) != 0);
                int choice = 0;
                foreach (var option in options[Index(bit)])
                {
                    if ((option.mask & mask) != option.mask) continue;
                    int score = option.points + Solve(mask ^ option.mask, needDiscard);
                    if (score <= best) continue;
                    best = score;
                    choice = option.mask;
                }
                memo[key] = (best, choice);
                return best;
            }

            public HandPlan Run()
            {
                if (required == -1) return new HandPlan();
                Generate();
                int mask = (1 << hand.Length) - 1;
                int points = Solve(mask, reserve);
                if (points <= 0) return new HandPlan();
                bool needDiscard = reserve;
                var groups = new List<int[]>();
                while (mask != 0)
                {
                    int choice = memo[needDiscard ? ~mask : mask].choice;
                    if (choice == 0)
                    {
                        int bit = mask & -mask;
                        if ((bit & wild) == 0) needDiscard = false;
                        mask ^= bit;
                        continue;
                    }
                    var ids = new List<int>();
                    mask ^= choice;
                    while (choice != 0)
                    {
                        int bit = choice & -choice;
                        choice ^= bit;
                        ids.Add(hand[Index(bit)].Id);
                    }
                    groups.Add(ids.ToArray());
                }
                return new HandPlan { Points = points, Groups = groups.ToArray() };
            }
        }
    }
}
