using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Zengin Domuzcuk: jokeri kazancı üç katlar. Bedava dönüşte oyuncu az dönüş ve büyük çarpan ya da çok dönüş ve küçük çarpan
    /// seçer. Dönüş sayısı ile çarpanın çarpımı bütün paketlerde aynıdır: ortalamaları eşit, dalgalanmaları farklıdır.
    /// </summary>
    public sealed class PiggySlot : LineSlot
    {
        const double ScatterReel = .12, WildCell = .022;
        public int[] PackSpins, PackFactors;
        public int WildFactor = 3, SuperTimes = 5;
        public override int Choices => PackSpins.Length;

        void Pigs(int[] grid, int[] value, Luck luck, double chance)
        {
            Array.Clear(value, 0, value.Length);
            for (int c = 1; c < Reels; c++)
                for (int row = 0; row < Rows; row++)
                {
                    int at = At(c, row);
                    if (grid[at] != Scatter && luck.Chance(chance)) { grid[at] = Wild; value[at] = WildFactor; }
                }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do { Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); Pigs(grid, value, luck, WildCell); }
            while (silent && Score(grid, value, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            r.Close(spin, shot.Pay = Score(grid, value, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int spins = PackSpins[r.Choice], total = spins + spins / 4 * (r.Scatters - ScatterNeed), factor = PackFactors[r.Choice] * (super ? SuperTimes : 1);
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < spins * 3 && luck.Chance(.24 / spins);
                Deal(grid, Echo(super, r.Choice), luck, more ? ScatterNeed : 0, ScatterReel, 2);
                Pigs(grid, value, luck, WildCell);
                if (more) { spin.Added = spins / 2; total += spins / 2; }
                var shot = Shot(r, spin, grid, value);
                shot.Factor = factor;
                if (!r.Close(spin, shot.Pay = Score(grid, value, shot.Wins, r.Quiet) * factor)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Ölü ya da Diri: üç ayrı bedava dönüş. Meyhane: jokerler yapışır, her kazanç iki kat. Tren: her joker çarpanı bir artırır ve bir
    /// dönüş ekler. Düello: jokerler yapışır, aynı yere bir daha gelen joker çarpanını iki, sonra üç kata çıkarır.
    /// </summary>
    public sealed class WestSlot : LineSlot
    {
        public const int Saloon = 0, Train = 1, Noon = 2;
        const double ScatterReel = .11;
        public double WildCell = .02;
        public int Spins = 12;
        public override int Choices => 3;
        public override bool Sticky => true;
        public override int ScatterPay(int count) => count switch { 3 => 400, 4 => 2500, 5 => 100000, _ => 0 };

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do
            {
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                for (int at = 0; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(WildCell)) grid[at] = Wild;
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            r.Close(spin, (shot.Pay = Score(grid, null, shot.Wins, r.Quiet)) + ScatterPay(scatters));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int mode = r.Choice, total = Spins, meter = mode == Saloon ? 2 : 1;
            bool bonus = false;
            double wild = Echo(super, mode);
            var kept = new int[Cells];
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                int fresh = 0;
                if (mode == Train) Array.Clear(kept, 0, kept.Length);
                for (int at = 0; at < grid.Length; at++)
                {
                    if (luck.Chance(wild)) { fresh++; kept[at] = mode == Noon ? Math.Min(3, kept[at] + 1) : 1; }
                    if (kept[at] > 0) grid[at] = Wild;
                }
                if (mode == Train && fresh > 0) { int add = Math.Min(fresh, 40 - total); meter = Math.Min(16, meter + fresh); if (add > 0) { spin.Added = add; total += add; } }
                else if (mode != Train && !bonus && Covered(kept)) { bonus = true; spin.Added = 5; total += 5; }
                var shot = Shot(r, spin, grid, kept);
                shot.Factor = meter;
                spin.Meter = meter;
                if (!r.Close(spin, shot.Pay = Score(grid, mode == Noon ? kept : null, shot.Wins, r.Quiet) * meter)) break;
            }
            r.FreeSpins = total;
        }

        // Her makarada en az bir yapışan joker var mı?
        bool Covered(int[] kept)
        {
            for (int c = 0; c < Reels; c++)
            {
                bool any = false;
                for (int row = 0; row < Rows; row++) any |= kept[At(c, row)] > 0;
                if (!any) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Gece Konağı: 243 yol. Dört ev sahibinin dört ayrı bedava dönüşü vardır; ilki açıktır, ötekiler bonusa girdikçe açılır.
    /// Leydi: bütün kazançlar beş kat. Kont: kazananlar düşer, art arda kazanç çarpanı büyütür. Yarasa: yarasalar simgeleri çarpanlı
    /// jokere çevirir. Sarmaşık: ortadaki makarada açan gül simgeleri jokere çevirir.
    /// </summary>
    public sealed class ManorSlot : SlotGame
    {
        public const int Lady = 0, Count = 1, Bat = 2, Vine = 3;
        /// <summary>Ev sahibinin açılması için gereken bonus sayısı.</summary>
        public static readonly int[] OpensAt = { 0, 1, 3, 6 };
        const double ScatterReel = .11, WildCell = .018;
        public int[][] Pays;                               // 3, 4, 5 makara (yol başına)
        public int[] Hosts = { 10, 15, 15, 20 };
        public double Desire = .006;                       // ana oyunda birkaç makaranın boydan boya joker olması
        Odds odds;
        static readonly Odds bats = new Odds(26, 26, 20, 14, 9, 5);
        public static readonly int[] Steps = { 2, 3, 5, 8, 10 };  // Kont'un art arda kazanç çarpanları

        public ManorSlot() { Reels = 5; Rows = 3; ScatterNeed = 3; }
        public override int Choices => 4;
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 3 : u < .995 ? 4 : 5; }
        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            for (int n = 5; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]);
        }

        void Cell(int[] grid, int at, double echo, Luck luck, double wild)
        {
            int c = at / Rows, beside = c > 0 && luck.Chance(echo) ? grid[At(c - 1, luck.Next(Rows))] : -1;
            grid[at] = c > 0 && luck.Chance(wild) ? Wild : beside >= 0 && beside < Regular ? beside : odds.Pick(luck);
        }

        void Deal(int[] grid, double echo, Luck luck, int scatters, int cap)
        {
            for (int at = 0; at < grid.Length; at++) Cell(grid, at, echo, luck, WildCell);
            if (scatters > 0) { Scatters(grid, scatters, luck); return; }
            for (int c = 0, seen = 0; c < Reels && seen < cap; c++) if (luck.Chance(ScatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            do { Array.Clear(gone, 0, gone.Length); Deal(grid, Knob[0], luck, scatters, 2); }
            while (silent && WaysScore(Pays, grid, null, gone, null, true) > 0);
            if (scatters == 0 && luck.Chance(Desire))
            {
                Shot(r, spin, grid);
                int reels = 2 + (luck.Chance(.25) ? 1 : 0), left = Reels;
                var turned = new List<int>();
                for (int c = 0; c < Reels; c++, left--)
                {
                    if (luck.Next(left) >= reels) continue;
                    reels--;
                    for (int row = 0; row < Rows; row++) { grid[At(c, row)] = Wild; turned.Add(At(c, row)); }
                }
                var wide = Shot(r, spin, grid);
                wide.Act(ActKind.Wilds, turned[0], turned.Count / Rows, turned.ToArray());
                // İlk makara da joker olunca ödeyecek simge ikinci sütundan okunur: en iyi simge sayılır.
                r.Close(spin, wide.Pay = Best(grid, wide.Wins, r.Quiet));
                return;
            }
            var shot = Shot(r, spin, grid);
            r.Close(spin, shot.Pay = WaysScore(Pays, grid, null, gone, shot.Wins, r.Quiet));
        }

        // Yol kazancı ilk makaradaki simgeden okunur; orası joker olduysa her simge için ayrı bakılır.
        long Best(int[] grid, List<SlotWin> wins, bool quiet)
        {
            long total = 0;
            for (int s = 0; s < Regular; s++)
            {
                long ways = 1;
                int reels = 0;
                bool own = false;
                for (int c = 0; c < Reels; c++)
                {
                    int n = 0;
                    for (int row = 0; row < Rows; row++) { int g = grid[At(c, row)]; if (g == s) { n++; own = true; } else if (g == Wild) n++; }
                    if (n == 0) break;
                    ways *= n;
                    reels++;
                }
                if (reels < 3 || !own) continue;
                long pay = Pays[s][reels - 3] * ways;
                total += pay;
                if (quiet) continue;
                var cells = new List<int>();
                for (int at = 0; at < reels * Rows; at++) if (grid[at] == s || grid[at] == Wild) cells.Add(at);
                wins.Add(new SlotWin { Symbol = s, Count = reels, Pay = pay, Cells = cells.ToArray() });
            }
            return total;
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int host = r.Choice, total = Hosts[host] + 3 * (r.Scatters - ScatterNeed);
            double echo = Echo(super, host);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 50 && luck.Chance(.015);
                Array.Clear(gone, 0, gone.Length);
                Deal(grid, echo, luck, more ? ScatterNeed : 0, 2);
                if (more) { spin.Added = 5; total += 5; }
                long pay = 0;
                if (host == Count)
                {
                    for (int step = 1; ; step++)
                    {
                        var fall = Shot(r, spin, grid);
                        fall.Factor = Steps[Math.Min(Steps.Length, step) - 1] * (super ? 3 : 1);
                        long won = WaysScore(Pays, grid, null, gone, fall.Wins, r.Quiet);
                        if (won == 0) break;
                        pay += fall.Pay = won * fall.Factor;
                        Fall(grid, null, gone, at => Cell(grid, at, echo, luck, WildCell));
                    }
                }
                else
                {
                    var shot = Shot(r, spin, grid);
                    int factor = host == Lady ? super ? 10 : 5 : 1;
                    var turned = new List<int>();
                    if (host == Bat && luck.Chance(super ? .85 : .5))
                        for (int n = 1 + bats.Pick(luck) + (super ? 2 : 0); n > 0; n--) { int at = At(1 + luck.Next(Reels - 1), luck.Next(Rows)); if (grid[at] != Scatter && !turned.Contains(at)) turned.Add(at); }
                    if (host == Vine && luck.Chance(super ? .6 : .34))
                        for (int at = 0; at < grid.Length; at++) if (at / Rows == 2 && grid[at] != Scatter || at / Rows > 0 && grid[at] < Regular && luck.Chance(super ? .40 : .26)) turned.Add(at);
                    if (turned.Count > 0)
                    {
                        foreach (int at in turned) grid[at] = Wild;
                        if (host == Bat) factor = super ? 5 : turned.Count >= 3 ? 3 : 2;
                        shot = Shot(r, spin, grid);
                        shot.Act(ActKind.Wilds, turned[0], factor, turned.ToArray(), host);
                    }
                    shot.Factor = factor;
                    pay = shot.Pay = WaysScore(Pays, grid, null, gone, shot.Wins, r.Quiet) * factor;
                }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Gök ile Yeraltı: beşe beş. Çarpışma simgesi makarayı boydan boya joker yapar; iki tanrı dövüşür, kazananın çarpanı geçerlidir.
    /// Bedava dönüşte oyuncu tarafını seçer: gökte çarpışma sık, çarpan küçük; yeraltında seyrek ve büyüktür. Seçilen taraf düelloların çoğunu kazanır.
    /// </summary>
    public sealed class ThroneSlot : LineSlot
    {
        public const int Sky = 0, Under = 1;
        const double ScatterReel = .13;
        public double ClashReel = .010, Loyal = .8;         // Loyal: seçilen tarafın düelloyu kazanma olasılığı
        public int[] SideSpins = { 12, 10 };
        public int[] Values;
        public double[][] Weights;                         // gök, yeraltı
        Odds[] values;

        public ThroneSlot() { Rows = 5; }
        public override int Choices => 2;
        public override bool Shows(int symbol, int value) => symbol == Wild && value > 1;
        public override void Tune() { base.Tune(); values = Array.ConvertAll(Weights, w => new Odds(w)); }

        // Önce çarpışma simgeleri görünür; sonra her makarada iki tanrı dövüşür ve makara kazananın çarpanıyla joker olur.
        long Clash(SlotRound r, SlotSpin spin, int[] grid, int[] value, Luck luck, double chance, bool sure, int side, double loyal)
        {
            Array.Clear(value, 0, value.Length);
            int mask = 0, must = sure ? luck.Next(Reels) : -1;
            for (int c = 0; c < Reels; c++)
            {
                if (c != must && !luck.Chance(chance)) continue;
                bool holy = false;
                for (int row = 0; row < Rows; row++) holy |= grid[At(c, row)] == Scatter;
                if (holy) continue;
                mask |= 1 << c;
                grid[At(c, luck.Next(Rows))] = Special;
            }
            if (mask != 0)
            {
                Shot(r, spin, grid, value);
                for (int c = 0; c < Reels; c++)
                {
                    if ((mask >> c & 1) == 0) continue;
                    int sky = Values[values[Sky].Pick(luck)], under = Values[values[Under].Pick(luck)];
                    bool below = luck.Chance(loyal) == (side == Under);
                    for (int row = 0; row < Rows; row++) { grid[At(c, row)] = Wild; value[At(c, row)] = below ? under : sky; }
                    Shot(r, spin, grid, value).Act(ActKind.Duel, At(c, 0), sky * 1000 + under, null, below ? 1 : 0);
                }
            }
            var shot = mask == 0 || r.Quiet ? Shot(r, spin, grid, value) : spin.Frames[^1];
            return shot.Pay = Score(grid, value, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            r.Close(spin, Clash(r, spin, grid, value, luck, silent ? 0 : ClashReel, false, Sky, .5));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int side = r.Choice, total = SideSpins[side] + 2 * (r.Scatters - ScatterNeed);
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 4; total += 4; }
                if (!r.Close(spin, Clash(r, spin, grid, value, luck, Echo(super, side), super && side == Sky, side, Loyal))) break;
            }
            r.FreeSpins = total;
        }
    }
}
