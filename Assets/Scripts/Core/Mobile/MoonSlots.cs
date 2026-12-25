using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Kurt Gecesi. Altı ve daha çok dolunay düşünce aylar kilitlenir: üç hak başlar, her yeni ay hakları tazeler, sonunda aylar
    /// taşıdığını öder; ekran aylarla dolarsa büyük ikramiye eklenir. Bedava dönüşte orta üç makarayı tek dev simge kaplar; dev kurt
    /// gelince çarpan bir artar ve bedava dönüşler bitene kadar kalır.
    /// </summary>
    public sealed class WolfSlot : LineSlot
    {
        public const int Respins = 3, MoonNeed = 6;
        const double ScatterReel = .12, MoonCell = .04;
        public double MoonChance = 1 / 170.0, FreeMoon = .03, NextMoon = .075;
        public int Spins = 8, SuperSpins = 10, SuperStart = 3, TopFactor = 10, Grand = 1000;
        public int[] Values;
        public double[] ValueWeights, Giants, SuperGiants;  // dev simgenin ağırlıkları: ödeyen simgeler, kurt, kanyon
        Odds values, giants, superGiants;

        public override bool Stays(int symbol) => symbol == Special;
        public override bool Shows(int symbol, int value) => symbol == Special && value > 0;

        public override void Tune()
        {
            base.Tune();
            values = new Odds(ValueWeights);
            giants = new Odds(Shifted(Giants, Knob[1]));
            superGiants = new Odds(Shifted(SuperGiants, Knob[2]));
        }

        // Ayar, değerli dört simgenin ve kurdun gelme payını büyütür.
        static double[] Shifted(double[] w, double k)
        {
            var a = (double[])w.Clone();
            for (int i = 0; i < a.Length - 1; i++) if (i < 4 || i == a.Length - 2) a[i] *= k;
            return a;
        }

        // Ayları koyar. need > 0 ise en az o kadar ay iner; yoksa eşiğin altında kalır.
        void Moons(int[] grid, int[] value, Luck luck, int need)
        {
            Array.Clear(value, 0, value.Length);
            int seen = 0;
            for (int i = 0; i < Cells; i++)
                if (grid[i] != Scatter && seen < MoonNeed - 1 && luck.Chance(MoonCell)) { grid[i] = Special; value[i] = Values[values.Pick(luck)]; seen++; }
            while (seen < need)
            {
                int at = luck.Next(Cells);
                if (value[at] > 0) continue;
                grid[at] = Special;
                value[at] = Values[values.Pick(luck)];
                seen++;
            }
        }

        // Kilitle ve yeniden çevir: aylar durur, ötekiler döner; haklar bitince ayların toplamı ödenir.
        long Howl(SlotRound r, SlotSpin spin, int[] grid, int[] value, Luck luck)
        {
            int full = 0;
            foreach (int v in value) if (v > 0) full++;
            for (int left = Respins; left > 0 && full < Cells;)
            {
                left--;
                for (int i = 0; i < Cells; i++)
                {
                    if (value[i] > 0) continue;
                    if (luck.Chance(NextMoon)) { grid[i] = Special; value[i] = Values[values.Pick(luck)]; full++; left = Respins; }
                    else grid[i] = odds.Pick(luck);
                }
                var turn = Shot(r, spin, grid, value);
                turn.Move = FrameMove.Respin;
                turn.Meter = left;
            }
            long sum = 0;
            foreach (int v in value) sum += v;
            if (full == Cells) { sum += Grand; spin.Prize = Grand; }
            if (r.Quiet) return sum * 100;
            var last = Shot(r, spin, grid, value);
            var cells = new List<int>();
            for (int i = 0; i < Cells; i++) if (value[i] > 0) cells.Add(i);
            last.Pay = sum * 100;
            last.Wins.Add(new SlotWin { Symbol = Special, Count = full, Pay = sum * 100, Cells = cells.ToArray() });
            return sum * 100;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            bool moons = scatters == 0 && luck.Chance(MoonChance);
            do { Deal(grid, Knob[0], luck, scatters, moons ? 0 : ScatterReel, 2); Moons(grid, value, luck, moons ? MoonNeed + (luck.Chance(.25) ? 1 : 0) : 0); }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
            if (moons) pay += Howl(r, spin, grid, value, luck);
            r.Close(spin, pay);
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = (super ? SuperSpins : Spins) + 2 * (r.Scatters - 3), factor = super ? SuperStart : 1;
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Regulars(grid, Knob[0], luck);
                bool moons = luck.Chance(FreeMoon);
                int giant = (super ? superGiants : giants).Pick(luck);
                giant = giant < Regular ? giant : giant == Regular ? Wild : Scatter;
                if (giant == Scatter && total >= 30) giant = 0;
                if (moons) giant = Special;
                Array.Clear(value, 0, value.Length);
                for (int c = 1; c < 4; c++)
                    for (int row = 0; row < Rows; row++)
                    {
                        grid[At(c, row)] = giant;
                        if (moons) value[At(c, row)] = Values[values.Pick(luck)];
                    }
                if (giant == Scatter) { spin.Added = 3; total += 3; }
                var shot = Shot(r, spin, grid, value);
                shot.Meter = giant + 1;                    // dev simge: ekran tek resim olarak çizer
                if (giant == Wild) factor = Math.Min(TopFactor, factor + 1);
                shot.Factor = spin.Meter = factor;
                long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet) * factor;
                if (moons) pay += Howl(r, spin, grid, value, luck);
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Aztek Taşları. Üçe üç taş, yanında çarpan makarası: ortadaki çarpan o dönüşün kazancını çarpar. Bedava dönüşte çıkan
    /// çarpanlar birikir.
    /// </summary>
    public sealed class GemsSlot : SlotGame
    {
        public static readonly int[][] Five =
        {
            new[] { 1, 1, 1 }, new[] { 0, 0, 0 }, new[] { 2, 2, 2 }, new[] { 0, 1, 2 }, new[] { 2, 1, 0 }
        };
        const double ScatterReel = .09;
        public int[] Pays;                                 // üç aynı (yüzde bir)
        public int[] Values;
        public double[] ValueWeights, FreeWeights;
        public int Spins = 8, SuperStart = 20, TopFactor = 200;
        Odds odds, values, freeValues;

        public GemsSlot() { Reels = 4; Rows = 3; ScatterNeed = 3; }
        /// <summary>Çarpan makarasının sütunu.</summary>
        public int Side => Reels - 1;
        public override bool Shows(int symbol, int value) => symbol == Special;

        public override void Tune()
        {
            odds = Odds.Tilted(Regular, Tilt);
            values = new Odds(ValueWeights);
            freeValues = new Odds(FreeWeights);
        }

        protected override int FeatureScatters(Luck luck) => 3;
        public override IEnumerable<(string, int)> PayTable(int symbol) { yield return ("3", Pays[symbol]); }

        long Score(int[] grid, List<SlotWin> wins, bool quiet)
        {
            long total = 0;
            for (int l = 0; l < Five.Length; l++)
            {
                int symbol = -1, n = 0;
                for (; n < 3; n++)
                {
                    int s = grid[At(n, Five[l][n])];
                    if (s == Wild) continue;
                    if (s < 0 || s >= Regular || symbol >= 0 && symbol != s) break;
                    symbol = s;
                }
                if (n < 3) continue;
                if (symbol < 0) symbol = Wild;
                int pay = symbol == Wild ? Pays[Regular] : Pays[symbol];
                total += pay;
                if (!quiet) wins.Add(new SlotWin { Symbol = symbol, Count = 3, Line = l, Pay = pay, Cells = new[] { At(0, Five[l][0]), At(1, Five[l][1]), At(2, Five[l][2]) } });
            }
            return total;
        }

        void Stones(int[] grid, int[] value, Luck luck, bool free, int scatters, double echo)
        {
            for (int i = 0; i < 3 * Rows; i++)
                grid[i] = i >= Rows && luck.Chance(echo) ? grid[(i / Rows - 1) * Rows + luck.Next(Rows)] : luck.Chance(.035) ? Wild : odds.Pick(luck);
            for (int c = 0, seen = 0; c < 3; c++)
                if (scatters == 3 || scatters == 0 && !free && seen < 2 && luck.Chance(ScatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
            for (int row = 0; row < Rows; row++) { grid[At(Side, row)] = Special; value[At(Side, row)] = Values[(free ? freeValues : values).Pick(luck)]; }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do Stones(grid, value, luck, false, scatters, Knob[0]);
            while (silent && Score(grid, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            shot.Pay = Score(grid, shot.Wins, r.Quiet);
            spin.Factor = value[At(Side, 1)];
            r.Close(spin, shot.Pay * spin.Factor);
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins, factor = super ? SuperStart : 0;
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 30 && luck.Chance(.03);
                Stones(grid, value, luck, true, more ? 3 : 0, Knob[super ? 2 : 1]);
                if (more) { spin.Added = 4; total += 4; }
                var shot = Shot(r, spin, grid, value);
                shot.Pay = Score(grid, shot.Wins, r.Quiet);
                factor = Math.Min(TopFactor, factor + value[At(Side, 1)]);
                spin.Factor = spin.Meter = factor;
                if (!r.Close(spin, shot.Pay * factor)) break;
            }
            r.FreeSpins = total;
        }
    }
}
