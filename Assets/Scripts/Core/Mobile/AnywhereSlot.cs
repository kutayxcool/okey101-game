using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    public enum AnywhereExtra { Bombs, Orbs, Ladder }

    /// <summary>
    /// Altı sütun, beş satır; aynı simgeden sekiz ve daha çoğu nerede olursa olsun öder, kazananlar patlar, yenileri düşer.
    /// Bombalar yalnız bedava dönüşte gelir ve dönüşün kazancını toplamlarıyla çarpar. Küreler her zaman gelebilir, bedava
    /// dönüşte birikir. Merdivende her patlama çarpanı bir basamak çıkarır. Çatılı oyunda (Roof) en üst sıra kapalıdır: her patlama bir
    /// kapağı açar, bedava dönüşte açılan kapak kapanmaz.
    /// </summary>
    public sealed class AnywhereSlot : SlotGame
    {
        const double ScatterCell = .021;

        public AnywhereExtra Extra;
        public int[][] Pays;                               // simge başına 8-9, 10-11, 12+
        public int Spins = 10, MoreNeed = 3, MoreSpins = 5;
        public double MoreChance = .03, BaseOrb, FreeExtra, SuperExtra;   // hücrenin çarpan taşıma olasılığı
        public int[] Values, SuperValues;
        public double[] ValueWeights, SuperWeights;
        public int[] Ladder, FreeLadder, SuperLadder;
        public bool Roof;
        bool[] open;                                       // çatının açık sütunları

        Odds odds, values, superValues;

        public override void Tune()
        {
            odds = Odds.Tilted(Regular, Tilt);
            if (Values == null) return;
            values = new Odds(ValueWeights);
            superValues = SuperValues == null ? values : new Odds(SuperWeights);
        }

        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 4 : u < .99 ? 5 : 6; }
        public override int ScatterPay(int count) => count switch { 4 => 300, 5 => 500, 6 => 10000, _ => 0 };

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            yield return ("12+", Pays[symbol][2]);
            yield return ("10-11", Pays[symbol][1]);
            yield return ("8-9", Pays[symbol][0]);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int meter = 0;
            open = new bool[Reels];
            long pay = Tumble(r, spin, luck, Knob[0], scatters, ScatterNeed - 1, silent, BaseOrb, values, Values, Ladder, false, ref meter);
            r.Close(spin, pay + ScatterPay(scatters));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins, meter = 0;
            open = new bool[Reels];
            if (super) for (int c = 0; c < Reels; c++) open[c] = true;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 60 && luck.Chance(MoreChance);
                long pay = Tumble(r, spin, luck, Knob[super ? 2 : 1], more ? MoreNeed : 0, MoreNeed - 1, false, super ? SuperExtra : FreeExtra,
                    super ? superValues : values, super && SuperValues != null ? SuperValues : Values, super ? SuperLadder : FreeLadder, true, ref meter);
                if (more) { spin.Added = MoreSpins; total += MoreSpins; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, int cap, bool silent, double extra, Odds worth, int[] worths,
            int[] ladder, bool free, ref int meter)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            var gone = new bool[Cells];
            int seen = 0, last = -1;                       // last: en son konan sıradan simgenin hücresi
            void Fill(int at)
            {
                if (Roof && at % Rows == 0 && !open[at / Rows]) { grid[at] = Lock; return; }
                if (scatters == 0 && seen < cap && luck.Chance(ScatterCell)) { grid[at] = Scatter; seen++; }
                else if (extra > 0 && luck.Chance(extra)) { grid[at] = Special; value[at] = worths[worth.Pick(luck)]; }
                else
                {
                    grid[at] = last >= 0 && last / Rows == at / Rows && luck.Chance(cling) ? grid[last] : odds.Pick(luck);
                    last = at;
                }
            }
            do
            {
                seen = 0;
                last = -1;
                Array.Clear(value, 0, value.Length);
                for (int i = 0; i < grid.Length; i++) Fill(i);
                if (scatters > 0) Scatters(grid, scatters, luck);
                if (Roof && scatters > 0)                  // saçılım kapağın altında kalmasın
                    for (int c = 0; c < Reels; c++)
                        if (!open[c] && grid[At(c, 0)] == Scatter) { grid[At(c, 0)] = Lock; grid[At(c, 1 + luck.Next(Rows - 1))] = Scatter; }
                for (int i = 0; i < grid.Length; i++) if (grid[i] != Special) value[i] = 0;
            }
            while (silent && Score(grid, gone, null, true) > 0);
            Array.Clear(gone, 0, gone.Length);

            long total = 0;
            int opened = -1;
            for (int step = 0; ; step++)
            {
                var shot = Shot(r, spin, grid, value);
                if (opened >= 0) shot.Act(ActKind.Open, opened, 0);
                opened = -1;
                long pay = Score(grid, gone, shot.Wins, r.Quiet);
                if (pay == 0) break;
                shot.Factor = ladder == null ? 1 : ladder[Math.Min(step, ladder.Length - 1)];
                total += shot.Pay = pay * shot.Factor;
                last = -1;
                if (Roof)
                {
                    int shut = 0;
                    foreach (bool o in open) if (!o) shut++;
                    int pick = shut > 0 ? luck.Next(shut) : -1;
                    for (int c = 0; c < Reels && pick >= 0; c++)
                        if (!open[c] && pick-- == 0) { open[c] = true; opened = At(c, 0); gone[opened] = true; }
                }
                Fall(grid, value, gone, Fill);
            }
            int sum = 0;
            foreach (int v in value) sum += v;
            if (total > 0 && sum > 0)
            {
                if (Extra == AnywhereExtra.Orbs && free) spin.Factor = meter += sum;
                else spin.Factor = sum;
            }
            spin.Meter = meter;
            return total * spin.Factor;
        }

        long Score(int[] grid, bool[] gone, List<SlotWin> wins, bool quiet)
        {
            Span<int> count = stackalloc int[12];
            foreach (int s in grid) if (s < Regular) count[s]++;
            long total = 0;
            for (int s = 0; s < Regular; s++)
            {
                if (count[s] < 8) continue;
                int pay = Pays[s][count[s] >= 12 ? 2 : count[s] >= 10 ? 1 : 0];
                total += pay;
                int[] cells = quiet ? null : new int[count[s]];
                for (int i = 0, n = 0; i < grid.Length; i++)
                    if (grid[i] == s) { gone[i] = true; if (!quiet) cells[n++] = i; }
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = count[s], Pay = pay, Cells = cells });
            }
            return total;
        }
    }
}
