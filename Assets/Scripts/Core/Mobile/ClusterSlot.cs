using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Yediye yedi ızgara; kenar kenara değen beş ve daha çok aynı simge öder ve patlar. İzli oyunda patlayan her karede iz kalır,
    /// aynı kare yeniden patladıkça çarpanı ikiye katlanır; bedava dönüşte izler silinmez. İzsiz oyunda kazanan simgelerin üstünde
    /// çarpan çıkabilir, kümedeki çarpanlar birbiriyle çarpılır. Lazerli oyunda küme kalmayınca tahtadaki lazerler ateşlenir, satırını
    /// ya da sütununu siler ve silinen her taş öder; bedava dönüşte her lazer genel çarpanı bir artırır.
    /// </summary>
    public sealed class ClusterSlot : SlotGame
    {
        const double ScatterCell = .011;
        const int TopSpot = 128, TopFactor = 256;
        // 5'ten 15'e küme büyüklüğünün en değerli simgedeki karşılığı; ötekiler Scale ile küçülür.
        static readonly double[] Curve = { 1, 1.5, 1.75, 2, 2.5, 5, 7.5, 15, 35, 70, 150 };

        public bool Spots, Lasers;
        public double[] Scale;
        public double[] Luckies;                            // izsiz oyunda simgenin çarpan taşıma ya da lazer olma olasılığı (ana oyun)
        public int BaseFactor = 2, FreeFactor = 4;
        public int SuperSpot = 2, SuperStart = 5;           // süperde izlerin ve lazer çarpanının başlangıcı
        public int[][] Pays;

        Odds odds;

        public override void Tune()
        {
            if (Pays == null)
            {
                Pays = new int[Regular][];
                for (int s = 0; s < Regular; s++)
                {
                    Pays[s] = new int[Curve.Length];
                    for (int i = 0; i < Curve.Length; i++) Pays[s][i] = (int)Math.Round(Curve[i] * Scale[s] * 20) * 5;
                }
            }
            odds = Odds.Tilted(Regular, Tilt);
        }

        public override bool Shows(int symbol, int value) => symbol != Special && value > 1;

        static readonly int[] FreeByScatter = { 0, 0, 0, 10, 12, 15, 20, 30 };
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .86 ? 3 : u < .97 ? 4 : u < .995 ? 5 : u < .9995 ? 6 : 7; }

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            foreach (int n in new[] { 15, 12, 10, 8, 5 }) yield return (n == 15 ? "15+" : n.ToString(), Pays[symbol][n - 5]);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int meter = 1;
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, new int[Cells], Spots || silent && Lasers ? 0 : Luckies[0], BaseFactor, false, ref meter));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = FreeByScatter[r.Scatters], meter = super && Lasers ? SuperStart : 1;
            double knob = Knob[super ? 2 : 1];
            var spots = new int[Cells];
            if (super && Spots) for (int i = 0; i < spots.Length; i++) spots[i] = SuperSpot;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                int more = total < 60 && luck.Chance(.02) ? FeatureScatters(luck) : 0;
                long pay = Tumble(r, spin, luck, Spots ? knob : Knob[0], more, false, spots, Spots ? 0 : knob, FreeFactor, true, ref meter);
                if (more > 0) { spin.Added = FreeByScatter[more]; total += spin.Added; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, bool silent, int[] spots, double lucky, int factor, bool free, ref int meter)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            var gone = new bool[Cells];
            int seen = 0, last = -1;
            void Fill(int at)
            {
                if (scatters == 0 && seen < ScatterNeed - 1 && luck.Chance(ScatterCell)) { grid[at] = Scatter; seen++; }
                else if (Lasers && luck.Chance(lucky))
                {
                    // 1 satırını, 2 sütununu, 3 ikisini birden siler.
                    double u = luck.Unit();
                    grid[at] = Special;
                    value[at] = u < .45 ? 1 : u < .9 ? 2 : 3;
                }
                else
                {
                    grid[at] = last >= 0 && last / Rows == at / Rows && luck.Chance(cling) ? grid[last] : odds.Pick(luck);
                    last = at;
                    if (!Lasers && lucky > 0 && luck.Chance(lucky)) value[at] = factor;
                }
            }
            do
            {
                seen = 0;
                last = -1;
                Array.Clear(value, 0, value.Length);
                for (int i = 0; i < grid.Length; i++) Fill(i);
                if (scatters > 0) Scatters(grid, scatters, luck);
                for (int i = 0; i < grid.Length; i++) if (grid[i] == Scatter) value[i] = 0;
            }
            while (silent && Score(grid, value, null, gone, null, true) > 0);
            Array.Clear(gone, 0, gone.Length);

            long total = 0;
            for (; ; )
            {
                var shot = Shot(r, spin, grid, value, Spots ? spots : null);
                long pay = Score(grid, value, Spots ? spots : null, gone, shot.Wins, r.Quiet);
                if (pay == 0 && Lasers)
                {
                    pay = Blast(grid, value, gone, shot, r.Quiet, out int fired);
                    if (free) meter += fired;
                }
                if (pay == 0) break;
                shot.Factor = meter;
                total += shot.Pay = pay * meter;
                last = -1;
                Fall(grid, value, gone, Fill);
            }
            return total;
        }

        // Tahtadaki bütün lazerler ateşlenir; ışığın geçtiği her taş, beşli kümesinin onda birini öder.
        long Blast(int[] grid, int[] value, bool[] gone, SlotFrame shot, bool quiet, out int fired)
        {
            fired = 0;
            long total = 0;
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] != Special) continue;
                fired++;
                gone[i] = true;
                if ((value[i] & 1) != 0) for (int c = 0; c < Reels; c++) Hit(At(c, i % Rows));
                if ((value[i] & 2) != 0) for (int row = 0; row < Rows; row++) Hit(At(i / Rows, row));
            }
            if (fired == 0) return 0;
            shot.Move = FrameMove.Blast;
            if (!quiet)
            {
                var cells = new List<int>();
                for (int i = 0; i < gone.Length; i++) if (gone[i]) cells.Add(i);
                shot.Wins.Add(new SlotWin { Symbol = Special, Count = cells.Count, Pay = total, Cells = cells.ToArray() });
            }
            return Math.Max(1, total);

            void Hit(int at)
            {
                int s = grid[at];
                if (gone[at] || s == Scatter || s == Special) return;
                gone[at] = true;
                total += Pays[s][0] / 10;
            }
        }

        long Score(int[] grid, int[] value, int[] spots, bool[] gone, List<SlotWin> wins, bool quiet)
        {
            Span<bool> seen = stackalloc bool[grid.Length];
            Span<int> stack = stackalloc int[grid.Length];
            long total = 0;
            for (int start = 0; start < grid.Length; start++)
            {
                int s = grid[start];
                if (seen[start] || s >= Regular) continue;
                int n = 1;
                stack[0] = start;
                seen[start] = true;
                for (int k = 0; k < n; k++)
                {
                    int at = stack[k], c = at / Rows, row = at % Rows;
                    if (c > 0 && !seen[at - Rows] && grid[at - Rows] == s) { seen[at - Rows] = true; stack[n++] = at - Rows; }
                    if (c < Reels - 1 && !seen[at + Rows] && grid[at + Rows] == s) { seen[at + Rows] = true; stack[n++] = at + Rows; }
                    if (row > 0 && !seen[at - 1] && grid[at - 1] == s) { seen[at - 1] = true; stack[n++] = at - 1; }
                    if (row < Rows - 1 && !seen[at + 1] && grid[at + 1] == s) { seen[at + 1] = true; stack[n++] = at + 1; }
                }
                if (n < 5) continue;
                int pay = Pays[s][Math.Min(n, 15) - 5], sum = 0, product = 1;
                for (int k = 0; k < n; k++)
                {
                    int at = stack[k];
                    gone[at] = true;
                    if (spots != null)
                    {
                        if (spots[at] >= 2) sum += spots[at];
                        spots[at] = Math.Min(TopSpot, spots[at] == 0 ? 1 : spots[at] * 2);
                    }
                    else if (value[at] > 1) product = Math.Min(TopFactor, product * value[at]);
                }
                int factor = spots != null ? Math.Max(1, sum) : product;
                total += (long)pay * factor;
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = n, Pay = pay, Factor = factor, Cells = stack.Slice(0, n).ToArray() });
            }
            return total;
        }
    }
}
