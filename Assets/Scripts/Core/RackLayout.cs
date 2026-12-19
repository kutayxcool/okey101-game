using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;

namespace Okey.Core
{
    public static class RackLayout
    {
        public static int[] BestMelds(GameView v)
        {
            var groups = HandPlanner.PlanHand(v.Hand, v.Okey).Groups
                .Select(g => Meld.Validate(g.Select(id => new Tile(id)).ToArray(), v.Okey)
                    .Tiles.Select(t => t.Id).ToArray()).ToArray();
            return Layout(v, groups);
        }

        public static int[] Pairs(GameView v) => Layout(v, HandPlanner.BestPairs(v.Hand, v.Okey));

        private static int[] Layout(GameView v, int[][] groups)
        {
            var used = new HashSet<int>(groups.SelectMany(g => g));
            var sortedSingles = v.Hand
                .Where(t => !used.Contains(t.Id))
                .OrderBy(t => t.IsJoker(v.Okey) ? 1 : 0)
                .ThenBy(t => t.IsJoker(v.Okey) ? 99 : t.Resolve(v.Okey).Number)
                .ThenBy(t => t.IsJoker(v.Okey) ? 99 : (int)t.Resolve(v.Okey).Color)
                .ThenBy(t => t.Id)
                .Select(t => t.Id);
            return Arrange(groups, sortedSingles);
        }

        public static int[] Arrange(IReadOnlyList<int[]> groups, IEnumerable<int> rest)
        {
            var loose = rest.ToArray();
            int count = loose.Length + groups.Sum(g => g.Length);
            if (count > 30 || groups.Any(g => g.Length == 0 || g.Length > 15))
                throw new ArgumentException("Taşlar ıstakaya sığmıyor.");

            // Önce tüm per aralarını koru. Gerekirse yalnızca zorunlu boşlukları kaldır.
            var slots = new int[groups.Count];
            var failed = new HashSet<(int, int, int, int)>();
            int maxGaps = Math.Min(Math.Max(0, groups.Count - 1), 30 - count + 1);
            for (int gaps = maxGaps; gaps >= 0; gaps--)
            {
                for (int before = 1; before >= 0; before--)
                {
                    failed.Clear();
                    if (Place(0, 0, 0, gaps, before, out int start))
                    {
                        var rack = Enumerable.Repeat(-1, 30).ToArray();
                        for (int i = 0; i < groups.Count; i++)
                            groups[i].CopyTo(rack, slots[i]);
                        foreach (int id in loose)
                            rack[start++] = id;
                        return rack;
                    }
                }
            }
            throw new ArgumentException("Gruplar iki sıraya sığmıyor.");

            // Her sıranın kullanılan uzunluğunu tut. Sıra değişimi de perleri ayırır.
            bool Place(int i, int top, int bottom, int gaps, int before, out int start)
            {
                start = bottom > 0 ? 15 + bottom : top;
                if (i == groups.Count)
                {
                    if (start % 15 != 0 && loose.Length > 0) start += before;
                    return gaps <= 0 && start + loose.Length <= 30;
                }
                if (gaps > groups.Count - i) return false;
                if (!failed.Add((i, top, bottom, gaps))) return false;
                int length = groups[i].Length;
                for (int gap = 1; gap >= 0; gap--)
                for (int row = 0; row < 2; row++)
                {
                    int used = row == 0 ? top : bottom;
                    if (used == 0 && gap == 0) continue;
                    int offset = used == 0 ? 0 : used + gap;
                    int end = offset + length;
                    if (end > 15) continue;
                    slots[i] = row * 15 + offset;
                    if (Place(i + 1, row == 0 ? end : top, row == 1 ? end : bottom,
                        gaps - (i == 0 ? 0 : gap), before, out start)) return true;
                }
                return false;
            }
        }
    }
}
