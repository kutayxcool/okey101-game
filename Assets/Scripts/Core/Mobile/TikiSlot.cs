using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Altı makara; en üst sıra bambu kapakla kapalıdır, geriye 729 yol kalır. Tersine patlama: kazananlar yerinde durur, ötekiler
    /// yenilenir; kazanç büyüdükçe çevirme sürer ve yalnız artan kısım ödenir. Bedava dönüşte her büyüme bir kapağı kalıcı açar
    /// (4.096 yola kadar), altın maske de sona kadar süren çarpanı büyütür.
    /// </summary>
    public sealed class TikiSlot : SlotGame
    {
        const double ScatterReel = .1;
        public int[][] Pays;                               // 3, 4, 5, 6 makara (yol başına)
        public double WildCell = .02, MaskCell = .002;
        public int Spins = 8, SuperOpen = 3, SuperStart = 4, TopFactor = 50;
        Odds odds;

        public TikiSlot() { Reels = 6; Rows = 4; ScatterNeed = 3; }
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);
        public override bool Shows(int symbol, int value) => false;
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 3 : u < .99 ? 4 : u < .999 ? 5 : 6; }
        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            for (int n = 6; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int meter = 1;
            r.Close(spin, Run(r, spin, luck, Knob[0], scatters, silent, new bool[Reels], false, ref meter));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), meter = super ? SuperStart : 1;
            var open = new bool[Reels];
            if (super) for (int i = 0; i < SuperOpen; i++) open[1 + i] = true;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                long pay = Run(r, spin, luck, Knob[super ? 2 : 1], more ? 2 : 0, false, open, true, ref meter);
                if (more) { spin.Added = 4; total += 4; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Run(SlotRound r, SlotSpin spin, Luck luck, double echo, int scatters, bool silent, bool[] open, bool free, ref int meter)
        {
            var grid = new int[Cells];
            var hold = new bool[Cells];
            void Put(int at)
            {
                int c = at / Rows, row = at % Rows;
                if (row == 0 && !open[c]) { grid[at] = Lock; return; }
                if (c > 0 && c < Reels - 1 && luck.Chance(WildCell)) { grid[at] = Wild; return; }
                if (free && luck.Chance(MaskCell)) { grid[at] = Special; return; }
                int beside = c > 0 && luck.Chance(echo) ? grid[At(c - 1, luck.Next(Rows))] : -1;
                grid[at] = beside >= 0 && beside < Regular ? beside : odds.Pick(luck);
            }
            do
            {
                for (int i = 0; i < grid.Length; i++) Put(i);
                int seen = 0, cap = scatters > 0 ? scatters : free ? 1 : ScatterNeed - 1;
                var order = new int[Reels];
                for (int c = 0; c < Reels; c++) order[c] = c;
                if (scatters > 0) luck.Shuffle(order);
                foreach (int c in order)
                    if (seen < cap && (scatters > 0 || luck.Chance(ScatterReel))) { grid[At(c, 1 + luck.Next(Rows - 1))] = Scatter; seen++; }
            }
            while (silent && WaysScore(Pays, grid, null, hold, null, true) > 0);

            long total = 0, best = 0;
            var acts = new List<SlotAct>();
            var move = FrameMove.Flow;
            for (; ; )
            {
                // Maskeler gelir gelmez çarpana yazılır.
                int masks = 0;
                for (int i = 0; i < grid.Length; i++) if (grid[i] == Special && !hold[i]) masks++;
                var shot = Shot(r, spin, grid);
                shot.Move = move;
                if (!r.Quiet) shot.Acts.AddRange(acts);
                acts.Clear();
                if (masks > 0)
                {
                    meter = Math.Min(TopFactor, meter + masks);
                    if (!r.Quiet) for (int i = 0; i < grid.Length; i++) if (grid[i] == Special) shot.Act(ActKind.Multiply, i, meter);
                }
                shot.Factor = meter;
                Array.Clear(hold, 0, hold.Length);
                long pay = WaysScore(Pays, grid, null, hold, shot.Wins, r.Quiet);
                if (pay <= best)
                {
                    if (!r.Quiet && best > 0) shot.Wins.Clear(); // büyümedi: son kazananlar zaten ödendi
                    break;
                }
                total += shot.Pay = (pay - best) * meter;
                best = pay;
                if (free)
                {
                    int shut = 0;
                    for (int c = 0; c < Reels; c++) if (!open[c]) shut++;
                    if (shut > 0)
                    {
                        int pick = luck.Next(shut);
                        for (int c = 0; c < Reels; c++) if (!open[c] && pick-- == 0) { open[c] = true; acts.Add(new SlotAct { Kind = ActKind.Open, Cell = At(c, 0) }); break; }
                    }
                }
                for (int i = 0; i < grid.Length; i++) if (!hold[i] && grid[i] != Scatter) Put(i);
                move = FrameMove.Refill;
            }
            spin.Meter = meter;
            return total;
        }
    }
}
