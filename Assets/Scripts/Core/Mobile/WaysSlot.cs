using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Altı makara, her dönüşte iki ile yedi satır arası: en çok 117.649 yol. Soldan bitişik üç ve daha çok makarada görülen simge
    /// kaç yoldan geçiyorsa o kadar kez öder ve patlar. Bedava dönüşte her patlama çarpanı bir artırır, çarpan geri dönmez.
    /// </summary>
    public sealed class WaysSlot : SlotGame
    {
        const double ScatterReel = .1, WildCell = .02;

        public int[][] Pays;                               // 3, 4, 5, 6 makara (yol başına)
        public int Spins = 12, SuperStart = 10;

        Odds odds;
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);

        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 4 : u < .995 ? 5 : 6; }

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            for (int n = 6; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]);
        }

        public static int Ways(int[] heights) { int n = 1; foreach (int h in heights) n *= h; return n; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int meter = 1;
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, false, ref meter));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 3 * (r.Scatters - 4), meter = super ? SuperStart : 1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 60 && luck.Chance(.025);
                long pay = Tumble(r, spin, luck, Knob[super ? 2 : 1], more ? 3 : 0, false, true, ref meter);
                if (more) { spin.Added = 5; total += 5; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double echo, int scatters, bool silent, bool free, ref int meter)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            var heights = new int[Reels];
            void Fill(int at)
            {
                int c = at / Rows;
                if (c > 0 && c < Reels - 1 && luck.Chance(WildCell)) { grid[at] = Wild; return; }
                int beside = c > 0 && luck.Chance(echo) ? grid[(c - 1) * Rows + luck.Next(heights[c - 1])] : -1;
                grid[at] = beside >= 0 && beside < Regular ? beside : odds.Pick(luck);
            }
            do
            {
                for (int i = 0; i < grid.Length; i++) grid[i] = -1;
                for (int c = 0; c < Reels; c++)
                {
                    heights[c] = 2 + luck.Next(6);
                    for (int row = 0; row < heights[c]; row++) Fill(At(c, row));
                }
                if (scatters > 0) Scatters(grid, scatters, luck, heights);
                else
                {
                    int seen = 0;
                    for (int c = 0; c < Reels && seen < (free ? 2 : ScatterNeed - 1); c++)
                        if (luck.Chance(ScatterReel)) { grid[At(c, luck.Next(heights[c]))] = Scatter; seen++; }
                }
            }
            while (silent && Score(grid, heights, gone, null, true) > 0);
            Array.Clear(gone, 0, gone.Length);

            long total = 0;
            for (; ; )
            {
                var shot = Shot(r, spin, grid, null, null, heights);
                shot.Factor = meter;
                long pay = Score(grid, heights, gone, shot.Wins, r.Quiet);
                if (pay == 0) break;
                total += shot.Pay = pay * meter;
                if (free) meter++;
                Fall(grid, null, gone, Fill, heights);
            }
            spin.Meter = meter;
            return total;
        }

        long Score(int[] grid, int[] heights, bool[] gone, List<SlotWin> wins, bool quiet)
        {
            long total = 0;
            int done = 0;
            for (int first = 0; first < heights[0]; first++)
            {
                int s = grid[first];
                if (s < 0 || s >= Regular || (done >> s & 1) != 0) continue;
                done |= 1 << s;
                long ways = 1;
                int reels = 0;
                for (int c = 0; c < Reels; c++)
                {
                    int n = 0;
                    for (int row = 0; row < heights[c]; row++) { int g = grid[c * Rows + row]; if (g == s || g == Wild) n++; }
                    if (n == 0) break;
                    ways *= n;
                    reels++;
                }
                if (reels < 3) continue;
                long pay = Pays[s][reels - 3] * ways;
                total += pay;
                List<int> cells = quiet ? null : new List<int>();
                for (int c = 0; c < reels; c++)
                    for (int row = 0; row < heights[c]; row++)
                    {
                        int at = c * Rows + row;
                        if (grid[at] != s && grid[at] != Wild) continue;
                        gone[at] = true;
                        cells?.Add(at);
                    }
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = reels, Pay = pay, Cells = cells.ToArray() });
            }
            return total;
        }
    }
}
