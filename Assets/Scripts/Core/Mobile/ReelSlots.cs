using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Bedava dönüşte gelen korsan bayrakları sonuna kadar yerinde kalır. Harita parçaları birikir; her üç parça bir sandık açar:
    /// sandık para verir ve iki dönüş ekler.
    /// </summary>
    public sealed class PirateSlot : LineSlot
    {
        const double ScatterReel = .12;
        public const int MapNeed = 3, ChestSpins = 2;
        public double WildCell = .03, MapReel = .13;
        public int Spins = 10, SuperFlags = 2;
        public int[] Values;
        public double[] ValueWeights;
        Odds values;

        public override bool Sticky => true;
        public override bool Shows(int symbol, int value) => false;
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do
            {
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(WildCell)) grid[at] = Wild;
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 3 * (r.Scatters - 3), maps = 0;
            var kept = new int[Cells];
            if (super) for (int i = 0; i < SuperFlags; i++) kept[At(1 + i * 2, luck.Next(Rows))] = 1;
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                for (int at = 0; at < grid.Length; at++)
                {
                    if (kept[at] == 0 && at >= Rows && luck.Chance(Knob[super ? 2 : 1])) kept[at] = 1;
                    if (kept[at] > 0) grid[at] = Wild;
                }
                int had = maps / MapNeed;
                for (int c = 0; c < Reels; c++)
                {
                    int at = At(c, luck.Next(Rows));
                    if (!luck.Chance(MapReel) || grid[at] == Wild) continue;
                    grid[at] = Special;
                    maps++;
                }
                for (; had < maps / MapNeed; had++)
                {
                    spin.Prize += Values[values.Pick(luck)] * (super ? 2 : 1);
                    if (total + spin.Added < 40) spin.Added += ChestSpins;
                }
                total += spin.Added;
                spin.Meter = maps;
                var shot = Shot(r, spin, grid, kept);
                shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                if (!r.Close(spin, shot.Pay + spin.Prize * 100L)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Beşe dört ızgara. Orta üç makaraya boydan boya joker bir viking düşebilir; eksik göründüyse baltasıyla makarayı iter, her
    /// itiş çarpanı bir artırır. Bedava dönüşte çarpan geri dönmez.
    /// </summary>
    public sealed class NudgeSlot : LineSlot
    {
        const double ScatterReel = .12;
        public double GiantReel = .03;
        public int Spins = 8, SuperStart = 5;

        public NudgeSlot() { Rows = 4; }
        public override bool Shows(int symbol, int value) => false; // değer, vikingin hangi parçası olduğudur

        // shown: üstten (artı) ya da alttan (eksi) kaç parçası görünüyor.
        void Paint(int[] grid, int[] value, int reel, int shown)
        {
            int k = Math.Abs(shown);
            for (int i = 0; i < k; i++)
            {
                int at = At(reel, shown > 0 ? i : Rows - k + i);
                grid[at] = Wild;
                value[at] = shown > 0 ? Rows - k + i + 1 : i + 1;
            }
        }

        long Push(SlotRound r, SlotSpin spin, int[] grid, Luck luck, double chance, ref int factor)
        {
            var value = new int[Cells];
            Span<int> shown = stackalloc int[Reels];
            for (int c = 1; c < Reels - 1; c++)
            {
                shown[c] = 0;
                if (!luck.Chance(chance)) continue;
                bool holy = false;
                for (int row = 0; row < Rows; row++) holy |= grid[At(c, row)] == Scatter;
                if (holy) continue;
                shown[c] = (1 + luck.Next(Rows)) * (luck.Next(2) == 0 ? 1 : -1);
                Paint(grid, value, c, shown[c]);
            }
            var shot = Shot(r, spin, grid, value);
            shot.Factor = factor;
            for (int c = 1; c < Reels - 1; c++)
                while (shown[c] != 0 && Math.Abs(shown[c]) < Rows)
                {
                    // Makara bir sıra kayar: viking tarafındaki boşluk onun yeni parçasıyla dolar.
                    if (shown[c] > 0) for (int row = Rows - 1; row > shown[c]; row--) grid[At(c, row)] = grid[At(c, row - 1)];
                    else for (int row = 0; row < Rows - 1 + shown[c]; row++) grid[At(c, row)] = grid[At(c, row + 1)];
                    shown[c] += Math.Sign(shown[c]);
                    Paint(grid, value, c, shown[c]);
                    factor++;
                    shot = Shot(r, spin, grid, value);
                    shot.Move = FrameMove.Nudge;
                    shot.Factor = factor;
                }
            spin.Meter = factor;
            return shot.Pay = Score(grid, null, shot.Wins, r.Quiet) * factor;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            int factor = 1;
            r.Close(spin, Push(r, spin, grid, luck, silent ? 0 : GiantReel, ref factor));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), factor = super ? SuperStart : 1;
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 3; total += 3; }
                if (!r.Close(spin, Push(r, spin, grid, luck, Knob[super ? 2 : 1], ref factor))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Çizgiler iki yandan da öder. Orta üç makaraya düşen yıldız makarasını jokere çevirir ve ötekiler bedelsiz yeniden döner;
    /// yeni yıldız geldikçe sürer. Bedava dönüşte her yıldız çarpanı bir artırır.
    /// </summary>
    public sealed class StarSlot : LineSlot
    {
        const double ScatterReel = .12;
        public double StarReel = .03;
        public int Spins = 10, SuperStart = 5;

        long Both(int[] grid, List<SlotWin> wins, bool quiet) => Score(grid, null, wins, quiet) + Score(grid, null, wins, quiet, true);

        long Shine(SlotRound r, SlotSpin spin, Luck luck, double echo, double chance, int scatters, bool silent, bool free, ref int factor)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            long total = 0;
            for (int turn = 0, lit = 0; ; turn++)
            {
                do Deal(grid, echo, luck, turn == 0 ? scatters : 0, turn == 0 ? ScatterReel : 0, 2);
                while (silent && Both(grid, null, true) > 0);
                int fresh = 0;
                for (int c = 1; c < Reels - 1; c++)
                {
                    bool holy = false;
                    for (int row = 0; row < Rows; row++) holy |= grid[At(c, row)] == Scatter;
                    if ((lit >> c & 1) != 0) Light(c);
                    else if (!holy && luck.Chance(chance))
                    {
                        int at = At(c, luck.Next(Rows));
                        grid[at] = Wild;
                        value[at] = 1;
                        fresh |= 1 << c;
                        if (free) factor++;
                    }
                }
                var shot = Shot(r, spin, grid, value);
                if (turn > 0) shot.Move = FrameMove.Respin;
                if (fresh != 0)
                {
                    lit |= fresh;
                    for (int c = 0; c < Reels; c++) if ((fresh >> c & 1) != 0) Light(c);
                    shot = Shot(r, spin, grid, value);
                }
                shot.Factor = factor;
                total += shot.Pay = Both(grid, shot.Wins, r.Quiet) * factor;
                if (fresh == 0) break;
            }
            spin.Meter = factor;
            return total;

            void Light(int c) { for (int row = 0; row < Rows; row++) { grid[At(c, row)] = Wild; value[At(c, row)] = 1; } }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int factor = 1;
            r.Close(spin, Shine(r, spin, luck, Knob[0], silent ? 0 : StarReel, scatters, silent, false, ref factor));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), factor = super ? SuperStart : 1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                if (more) { spin.Added = 5; total += 5; }
                if (!r.Close(spin, Shine(r, spin, luck, Knob[0], Knob[super ? 2 : 1], more ? 3 : 0, false, true, ref factor))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Altı makara, dört satır: 4.096 yol. En değerli hayvan makaralara sürü hâlinde, üst üste gelir. Bedava dönüşte jokerler 2, 3 ya
    /// da 5 çarpan taşır; aynı yoldaki çarpanlar birbiriyle çarpılır.
    /// </summary>
    public sealed class HerdSlot : SlotGame
    {
        const double ScatterReel = .1;
        public int[][] Pays;                               // 3, 4, 5, 6 makara (yol başına)
        public double WildCell = .02, HerdReel = .10;
        public int Spins = 8;
        static readonly Odds plain = new Odds(60, 30, 10), rich = new Odds(0, 60, 40);
        static readonly int[] factors = { 2, 3, 5 };
        Odds odds;

        public HerdSlot() { Reels = 6; Rows = 4; ScatterNeed = 3; }
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 3 : u < .99 ? 4 : u < .999 ? 5 : 6; }
        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            for (int n = 6; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]);
        }

        void Deal(int[] grid, int[] value, double echo, Luck luck, int scatters, int cap, double wild, Odds rate)
        {
            Array.Clear(value, 0, value.Length);
            for (int c = 0; c < Reels; c++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    int s = c > 0 && luck.Chance(echo) ? grid[At(c - 1, luck.Next(Rows))] : -1;
                    grid[At(c, row)] = s >= 0 && s < Regular ? s : odds.Pick(luck);
                }
                if (luck.Chance(HerdReel))
                {
                    int tall = 2 + luck.Next(Rows - 1), from = luck.Next(Rows - tall + 1);
                    for (int i = 0; i < tall; i++) grid[At(c, from + i)] = 0;
                }
                if (c == 0 || c == Reels - 1) continue;
                for (int row = 0; row < Rows; row++)
                {
                    if (!luck.Chance(wild)) continue;
                    grid[At(c, row)] = Wild;
                    if (rate != null) value[At(c, row)] = factors[rate.Pick(luck)];
                }
            }
            if (scatters > 0) Scatters(grid, scatters, luck);
            else
                for (int c = 0, seen = 0; c < Reels && seen < cap; c++)
                    if (luck.Chance(ScatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
            for (int i = 0; i < grid.Length; i++) if (grid[i] == Scatter) value[i] = 0;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do Deal(grid, value, Knob[0], luck, scatters, ScatterNeed - 1, WildCell, null);
            while (silent && Score(grid, value, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            r.Close(spin, shot.Pay = Score(grid, value, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 4 * (r.Scatters - 3);
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 60 && luck.Chance(.04);
                Deal(grid, value, Knob[0], luck, more ? 2 : 0, 1, Knob[super ? 2 : 1], super ? rich : plain);
                if (more) { spin.Added = 5; total += 5; }
                var shot = Shot(r, spin, grid, value);
                if (!r.Close(spin, shot.Pay = Score(grid, value, shot.Wins, r.Quiet))) break;
            }
            r.FreeSpins = total;
        }

        // Joker çarpanı kadar yol sayılır: böylece her yol kendi jokerlerinin çarpımıyla ödenmiş olur.
        long Score(int[] grid, int[] value, List<SlotWin> wins, bool quiet)
        {
            long total = 0;
            int done = 0;
            for (int first = 0; first < Rows; first++)
            {
                int s = grid[first];
                if (s < 0 || s >= Regular || (done >> s & 1) != 0) continue;
                done |= 1 << s;
                long ways = 1;
                int reels = 0;
                for (int c = 0; c < Reels; c++)
                {
                    int n = 0;
                    for (int row = 0; row < Rows; row++) { int at = At(c, row); if (grid[at] == s) n++; else if (grid[at] == Wild) n += Math.Max(1, value[at]); }
                    if (n == 0) break;
                    ways *= n;
                    reels++;
                }
                if (reels < 3) continue;
                long pay = Pays[s][reels - 3] * ways;
                total += pay;
                if (quiet) continue;
                var cells = new List<int>();
                for (int at = 0; at < reels * Rows; at++) if (grid[at] == s || grid[at] == Wild) cells.Add(at);
                wins.Add(new SlotWin { Symbol = s, Count = reels, Pay = pay, Cells = cells.ToArray() });
            }
            return total;
        }
    }
}
