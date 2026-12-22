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

        /// <summary>
        /// Finds the next valid non-joker tile in the player's hand that can be laid off onto
        /// an existing table meld (either swapping a table Joker or extending the meld).
        /// </summary>
        public static bool TryFindAutoLayoff(GameView v, out int meldIndex, out int tileId, out bool swap)
        {
            meldIndex = -1;
            tileId = -1;
            swap = false;
            if (v == null || v.Phase == Phase.HandEnd || v.Table == null || v.Table.Length == 0) return false;
            bool free = v.Mode == RuleMode.Free;
            if (!free)
            {
                if (v.Seat != v.Turn || v.Phase != Phase.MustDiscard) return false;
                if (v.Seats[v.Seat].Opening == Opening.None) return false;
            }
            var hand = v.Hand.ToArray();
            if (hand.Length == 0) return false;
            var ordered = hand.Where(t => !t.IsJoker(v.Okey))
                .OrderByDescending(t => v.Taken.HasValue && t.Id == v.Taken.Value.Id)
                .ThenByDescending(t => t.Resolve(v.Okey).Number)
                .ToArray();

            // 1. Prefer swapping a table Joker first (keeps hand count unchanged).
            foreach (var tile in ordered)
            {
                for (int i = 0; i < v.Table.Length; i++)
                {
                    if (v.Table[i].SwapIndex(tile, v.Okey) >= 0)
                    {
                        meldIndex = i;
                        tileId = tile.Id;
                        swap = true;
                        return true;
                    }
                }
            }

            // 2. Extend existing table melds (keep at least 1 tile in hand to discard in Strict mode).
            if (!free && hand.Length <= 1) return false;
            foreach (var tile in ordered)
            {
                for (int i = 0; i < v.Table.Length; i++)
                {
                    if (v.Table[i].Extend(tile, v.Okey) != null)
                    {
                        meldIndex = i;
                        tileId = tile.Id;
                        swap = false;
                        return true;
                    }
                }
            }
            return false;
        }

        // "Yere Ser": oyuncunun ıstakada dizdiği perleri olduğu gibi açar (en iyi perleri aramaz).
        // Her sıradaki boşluksuz taş dizileri, kapsadığı taş sayısı en çok olacak şekilde ardışık
        // geçerli perlere (çift modunda ikili çiftlere) bölünür; perin dışında kalan taşlar elde kalır.
        public static int[][] ArrangedGroups(GameView v, out string error)
        {
            error = null;
            if (v == null || v.Phase == Phase.HandEnd) { error = "El sona erdi."; return null; }
            bool free = v.Mode == RuleMode.Free;
            if (!free && v.Seat != v.Turn) { error = "Per açma sırası sizde değil."; return null; }
            if (!free && v.Phase == Phase.MustDraw) { error = "Önce taş çekin."; return null; }
            var opening = v.Seats[v.Seat].Opening;
            var melds = Segments(v, false);
            var pairs = Segments(v, true);
            int meldPoints = melds.Sum(g => Meld.Validate(g.Select(id => new Tile(id)), v.Okey)?.Points ?? 0);
            bool usePairs = opening == Opening.Pairs ||
                (opening == Opening.None && pairs.Count >= 5 && (melds.Count == 0 || (!free && meldPoints < v.OpenThreshold))) ||
                (opening == Opening.Normal && melds.Count == 0 && pairs.Count > 0 && v.Seats.Any(s => s.Opening == Opening.Pairs));
            var groups = usePairs ? pairs : melds;
            if (!free && groups.Sum(g => g.Length) >= v.Hand.Count() && groups.Count > 0)
                groups.RemoveAt(groups.Count - 1); // Atılacak bir taş kalmalı.
            if (groups.Count == 0)
            {
                error = "Istakada yan yana dizili geçerli per yok. Perleri aralarında boşluk bırakarak dizin.";
                return null;
            }
            return groups.ToArray();
        }

        static List<int[]> Segments(GameView v, bool pairs)
        {
            var result = new List<int[]>();
            var rack = v.Rack;
            for (int row = 0; row * 15 < rack.Length; row++)
            {
                var run = new List<Tile>();
                for (int col = 0; col <= 15; col++)
                {
                    int i = row * 15 + col;
                    if (col < 15 && i < rack.Length && rack[i].HasValue) { run.Add(rack[i].Value); continue; }
                    if (run.Count >= 2) result.AddRange(Partition(run, v.Okey, pairs));
                    run.Clear();
                }
            }
            return result;
        }

        static IEnumerable<int[]> Partition(List<Tile> run, Face okey, bool pairs)
        {
            int n = run.Count;
            var best = new int[n + 1];
            var take = new int[n + 1];
            for (int i = n - 1; i >= 0; i--)
            {
                best[i] = best[i + 1];
                take[i] = 0;
                for (int len = pairs ? 2 : 3; len <= (pairs ? 2 : n - i) && i + len <= n; len++)
                {
                    var meld = Meld.Validate(run.GetRange(i, len), okey);
                    if (meld == null || (pairs != (meld.Kind == MeldKind.Pair))) continue;
                    if (len + best[i + len] > best[i]) { best[i] = len + best[i + len]; take[i] = len; }
                }
            }
            for (int i = 0; i < n;)
            {
                if (take[i] == 0) { i++; continue; }
                yield return run.GetRange(i, take[i]).Select(t => t.Id).ToArray();
                i += take[i];
            }
        }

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
