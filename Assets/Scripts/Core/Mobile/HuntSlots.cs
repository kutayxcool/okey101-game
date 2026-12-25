using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Para Treni: çizgili ana oyun, özelliği kilitle ve kazandır. Üç hak başlar, inen her vagon yükü yerinde kalır ve hakları tazeler.
    /// Üç kişi yolcudur: Toplayan ekrandaki bütün değerleri kendine ekler, Katlayan kendi değerini ötekilere dağıtır, Nişancı birkaç
    /// yükü ikiye katlar. Süper seferde bir Toplayan trende kalır ve her çevirmede yeniden toplar.
    /// </summary>
    public sealed class TrainSlot : LineSlot
    {
        public const int Lives = 3, Collector = 12, Booster = 13, Shooter = 14, Conductor = 15;
        const double ScatterReel = .1;
        public int Full = 500;
        public int[] Values, BoostValues = { 1, 2, 3, 5 };
        public double[] ValueWeights, BoostWeights = { 60, 26, 10, 4 }, Riders = { 90.5, 3.5, 3, 3 };
        Odds values, boosts, riders;

        public override bool Stays(int symbol) => symbol >= Special;
        public override bool Shows(int symbol, int value) => symbol >= Special && value > 0;

        public override void Tune()
        {
            base.Tune();
            values = new Odds(ValueWeights);
            boosts = new Odds(BoostWeights);
            riders = new Odds(Riders);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); while (silent && Score(grid, null, null, true) > 0);
            Wilds(grid, luck, silent);
            var shot = Shot(r, spin, grid);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        // Makinist (joker) ilk makaraya gelmez.
        void Wilds(int[] grid, Luck luck, bool silent)
        {
            if (silent) return;
            for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(.022)) grid[at] = Wild;
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 0; i < Cells; i++) grid[i] = -1;
            int full = 0;
            void Put(int at, int symbol) { grid[at] = symbol; value[at] = symbol == Booster ? BoostValues[boosts.Pick(luck)] : Values[values.Pick(luck)]; full++; }
            for (int n = r.Scatters + (super ? 2 : 0); full < n;) { int at = luck.Next(Cells); if (grid[at] < 0) Put(at, Special); }
            if (super) { int at; do at = luck.Next(Cells); while (grid[at] >= 0); Put(at, Conductor); }
            var spin = r.Open(true, 1, 1);
            Shot(r, spin, grid, value).Meter = Lives;
            double chance = Echo(super, 0);
            var fresh = new List<int>();
            int turns = 0;
            for (int left = Lives; left > 0 && full < Cells; turns++)
            {
                left--;
                fresh.Clear();
                for (int at = 0; at < Cells; at++)
                    if (grid[at] < 0 && luck.Chance(chance)) { int k = riders.Pick(luck); Put(at, k == 0 ? Special : Special + k); fresh.Add(at); }
                if (fresh.Count > 0) left = Lives;
                var shot = Shot(r, spin, grid, value);
                shot.Move = FrameMove.Respin;
                shot.Meter = left;
                // Yolcular sırayla işe koyulur; ekran olayları oynatıp yeni değerleri yazar.
                bool worked = false;
                SlotFrame after = null;
                void Work(int at)
                {
                    if (!worked) { worked = true; after = new SlotFrame(); if (!r.Quiet) after.Grid = (int[])grid.Clone(); }
                    Act(at, grid, value, luck, after, r.Quiet);
                }
                foreach (int at in fresh) if (grid[at] == Booster) Work(at);
                foreach (int at in fresh) if (grid[at] == Shooter) Work(at);
                foreach (int at in fresh) if (grid[at] == Collector) Work(at);
                if (fresh.Count > 0) for (int at = 0; at < Cells; at++) if (grid[at] == Conductor) Work(at);
                if (!worked || r.Quiet) continue;
                after.Value = (int[])value.Clone();
                after.Move = FrameMove.Respin;
                after.Meter = left;
                spin.Frames.Add(after);
            }
            long sum = 0;
            foreach (int v in value) sum += v;
            if (full == Cells) { sum += Full; spin.Prize = Full; }
            spin.Meter = (int)Math.Min(int.MaxValue, sum);
            r.FreeSpins = turns;
            if (!r.Quiet)
            {
                var last = Shot(r, spin, grid, value);
                last.Move = FrameMove.Respin;
                var cells = new List<int>();
                for (int i = 0; i < Cells; i++) if (value[i] > 0) cells.Add(i);
                last.Pay = sum * 100;
                last.Wins.Add(new SlotWin { Symbol = Special, Count = full, Pay = sum * 100, Cells = cells.ToArray() });
            }
            r.Close(spin, sum * 100);
        }

        const int Ceiling = 1000000;                      // değerler tavanı aşınca katlanmayı sürdürmez
        void Act(int at, int[] grid, int[] value, Luck luck, SlotFrame shot, bool quiet)
        {
            var cells = new List<int>();
            for (int i = 0; i < Cells; i++) if (i != at && value[i] > 0) cells.Add(i);
            switch (grid[at])
            {
                case Booster:
                    foreach (int i in cells) value[i] = Math.Min(Ceiling, value[i] + value[at]);
                    if (!quiet) shot.Act(ActKind.Boost, at, value[at], cells.ToArray());
                    break;
                case Shooter:
                    var pick = cells.ToArray();
                    luck.Shuffle(pick);
                    int n = Math.Min(pick.Length, 3 + luck.Next(4));
                    Array.Resize(ref pick, n);
                    foreach (int i in pick) value[i] = Math.Min(Ceiling, value[i] * 2);
                    if (!quiet) shot.Act(ActKind.Shoot, at, 2, pick);
                    break;
                default:
                    long sum = value[at];
                    foreach (int i in cells) sum += value[i];
                    value[at] = (int)Math.Min(Ceiling, sum);
                    if (!quiet) shot.Act(ActKind.Gather, at, value[at], cells.ToArray());
                    break;
            }
        }
    }

    /// <summary>
    /// Köpekbalığı Dalışı: dört sıralık yosun makarayı kapatır ve her çevirmede bir sıra aşağı kayar. Yosunun altından tek bir simge ya da
    /// altın köpekbalığı çıkar; altın köpekbalığının her karesi ayrı bir değer taşır. Bedava dalışta yosun kaydıkça çarpan büyür, ekranda
    /// yosun kaldıkça dalış bitmez.
    /// </summary>
    public sealed class SharkSlot : LineSlot
    {
        const double ScatterReel = .09;
        public double WeedReel = .014, GoldShare = .1;
        public int[] Values;
        public double[] ValueWeights;
        Odds values;

        public SharkSlot() { Rows = 4; }
        public override bool Shows(int symbol, int value) => symbol == Special && value > 0;
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); }

        void Wilds(int[] grid, Luck luck) { for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(.02)) grid[at] = Wild; }

        // weed: her makarada yosunun en üst sırası (Rows: yosun yok, eksi değer üstten taşar).
        void Cover(int[] grid, int[] weed)
        {
            for (int c = 0; c < Reels; c++)
                for (int row = Math.Max(0, weed[c]); row < Math.Min(Rows, weed[c] + Rows); row++) grid[At(c, row)] = Lock;
        }

        // Yosunlar açılır: bütün makaralar aynı simgeyi gösterir, altınsa her kare kendi değerini.
        long Reveal(SlotRound r, SlotSpin spin, int[] grid, int[] value, Luck luck, int factor, SlotFrame shot, out bool any)
        {
            var cells = new List<int>();
            for (int at = 0; at < grid.Length; at++) if (grid[at] == Lock) cells.Add(at);
            any = cells.Count > 0;
            long gold = 0;
            if (any)
            {
                bool rich = luck.Chance(GoldShare);
                int symbol = rich ? Special : odds.Pick(luck);
                foreach (int at in cells) { grid[at] = symbol; if (rich) { value[at] = Values[values.Pick(luck)]; gold += value[at]; } }
                shot = Shot(r, spin, grid, value);
                shot.Factor = factor;
                if (!r.Quiet) shot.Act(ActKind.Reveal, cells[0], symbol, cells.ToArray());
            }
            long pay = Score(grid, null, shot.Wins, r.Quiet) + gold * 100;
            if (gold > 0 && !r.Quiet) shot.Wins.Add(new SlotWin { Symbol = Special, Count = cells.Count, Pay = gold * 100, Cells = cells.ToArray() });
            return shot.Pay = pay * factor;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            var weed = new int[Reels];
            for (int c = 0; c < Reels; c++) weed[c] = !silent && scatters == 0 && luck.Chance(WeedReel) ? -luck.Next(Rows) : Rows;
            long total = 0;
            for (int turn = 0; ; turn++)
            {
                do { Deal(grid, Knob[0], luck, turn == 0 ? scatters : 0, turn == 0 ? ScatterReel : 0, 2); Wilds(grid, luck); } while (silent && Score(grid, null, null, true) > 0);
                Array.Clear(value, 0, value.Length);
                Cover(grid, weed);
                var shot = Shot(r, spin, grid, value);
                if (turn > 0) shot.Move = FrameMove.Nudge;
                total += Reveal(r, spin, grid, value, luck, 1, shot, out bool any);
                if (!any) break;
                for (int c = 0; c < Reels; c++) if (weed[c] < Rows) weed[c]++;
            }
            r.Close(spin, total);
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            var weed = new int[Reels];
            for (int c = 0; c < Reels; c++) weed[c] = Rows;
            // Dalış ikinci ve dördüncü makarada dolu yosunla başlar; her fazla saçılım bir makara daha kapatır.
            foreach (int c in r.Scatters >= 5 ? new[] { 0, 1, 2, 3 } : r.Scatters == 4 ? new[] { 1, 2, 3 } : new[] { 1, 3 }) weed[c] = 0;
            int factor = super ? 5 : 1;
            double next = Echo(super, 0);
            int i = 1;
            for (; i <= 60; i++)
            {
                var spin = r.Open(true, i, i);
                Regulars(grid, Knob[0], luck);
                Wilds(grid, luck);
                Array.Clear(value, 0, value.Length);
                Cover(grid, weed);
                var shot = Shot(r, spin, grid, value);
                shot.Move = FrameMove.Nudge;
                shot.Factor = factor;
                long pay = Reveal(r, spin, grid, value, luck, factor, shot, out bool any);
                spin.Meter = factor;
                if (!r.Close(spin, pay) || !any) break;
                factor++;
                for (int c = 0; c < Reels; c++)
                    if (weed[c] < Rows) weed[c]++;
                    else if (luck.Chance(next)) weed[c] = 1 - Rows;      // yeni yosun üstten görünür
            }
            r.FreeSpins = Math.Min(i, 60);
        }
    }

    /// <summary>
    /// Beyaz Tavşan: yol oyunu, makaraların boyu değişir. Bedava dönüşte çıkan her pasta kendi makarasını bir sıra uzatır ve o boy özellik
    /// bitene kadar kalır; en uzun hâline ulaşan makara üç dönüş verir ve çarpanı bir artırır. Ana oyunda Tırtıl jokerler üfleyebilir.
    /// </summary>
    public sealed class CakeSlot : SlotGame
    {
        const double ScatterReel = .1, WildCell = .015;
        public int[][] Pays;                               // 3, 4, 5 makara (yol başına)
        public int Spins = 10, StartRows = 4, SuperRows = 6;
        public double Smoke = .02;
        Odds odds;

        public CakeSlot() { Reels = 5; Rows = 8; ScatterNeed = 3; }
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 3 : u < .995 ? 4 : 5; }
        public override IEnumerable<(string, int)> PayTable(int symbol) { for (int n = 5; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]); }

        void Deal(int[] grid, int[] heights, double echo, Luck luck, int scatters, int cap)
        {
            for (int i = 0; i < grid.Length; i++) grid[i] = -1;
            for (int c = 0; c < Reels; c++)
                for (int row = 0; row < heights[c]; row++)
                {
                    int at = At(c, row), beside = c > 0 && luck.Chance(echo) ? grid[At(c - 1, luck.Next(heights[c - 1]))] : -1;
                    grid[at] = c > 0 && luck.Chance(WildCell) ? Wild : beside >= 0 && beside < Regular ? beside : odds.Pick(luck);
                }
            if (scatters > 0) { Scatters(grid, scatters, luck, heights); return; }
            for (int c = 0, seen = 0; c < Reels && seen < cap; c++)
                if (luck.Chance(ScatterReel)) { grid[At(c, luck.Next(heights[c]))] = Scatter; seen++; }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            var heights = new int[Reels];
            do
            {
                for (int c = 0; c < Reels; c++) heights[c] = 2 + luck.Next(5);
                Deal(grid, heights, Knob[0], luck, scatters, 2);
            }
            while (silent && WaysScore(Pays, grid, heights, gone, null, true) > 0);
            var shot = Shot(r, spin, grid, null, null, heights);
            if (!silent && scatters == 0 && luck.Chance(Smoke))
            {
                var cells = new List<int>();
                for (int n = 3 + luck.Next(4); n > 0; n--) { int c = 1 + luck.Next(4), at = At(c, luck.Next(heights[c])); if (grid[at] == Scatter || cells.Contains(at)) continue; grid[at] = Wild; cells.Add(at); }
                shot = Shot(r, spin, grid, null, null, heights);
                if (cells.Count > 0) shot.Act(ActKind.Wilds, cells[0], cells.Count, cells.ToArray());
            }
            r.Close(spin, shot.Pay = WaysScore(Pays, grid, heights, gone, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            var heights = new int[Reels];
            for (int c = 0; c < Reels; c++) heights[c] = super ? SuperRows : StartRows;
            double cake = Echo(super, 0);
            int factor = 1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, heights, Knob[0], luck, 0, 0);
                var cakes = new List<int>();
                for (int c = 0; c < Reels; c++) if (heights[c] < Rows && luck.Chance(cake)) { int at = At(c, luck.Next(heights[c])); grid[at] = Special; cakes.Add(at); }
                var shot = Shot(r, spin, grid, null, null, heights);
                if (cakes.Count > 0)
                {
                    // Pasta yenir, makara alttan bir sıra uzar; pastanın yerine joker kalır.
                    foreach (int at in cakes)
                    {
                        int c = at / Rows;
                        grid[at] = c > 0 ? Wild : odds.Pick(luck);
                        grid[At(c, heights[c])] = odds.Pick(luck);
                        heights[c]++;
                        if (heights[c] == Rows) { spin.Added += 3; total += 3; factor++; }
                    }
                    shot = Shot(r, spin, grid, null, null, heights);
                    shot.Act(ActKind.Munch, cakes[0], cakes.Count, cakes.ToArray());
                }
                Array.Clear(gone, 0, gone.Length);
                shot.Factor = factor;
                spin.Meter = WaysSlot.Ways(heights);
                if (!r.Close(spin, shot.Pay = WaysScore(Pays, grid, heights, gone, shot.Wins, r.Quiet) * factor)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Rakun Soyguncu: beşten büyük kümeler patlar, patladıkları kareler altın olur. Gökkuşağı gelince altın kareler açılır: bronz, gümüş ve
    /// altın paralar, çevresini katlayan yoncalar ve hepsini toplayıp kareleri yeniden açtıran çömlek. Bedava dönüşte altın kareler
    /// gökkuşağına kadar bekler; süper turda gökkuşağından sonra da kalır.
    /// </summary>
    public sealed class RaccoonSlot : SlotGame
    {
        public const int Coin = 10, Clover = 11, Pot = 12;
        const double ScatterCell = .012;
        static readonly double[] Curve = { 1, 1.5, 2, 3, 5, 8, 14, 25, 60 };
        public double[] Scale;
        public double Rainbow = .035;
        public int Spins = 8;
        public int[] Values, Cloverleaf = { 2, 3, 4, 5, 10 };
        public double[] ValueWeights, CloverWeights = { 50, 26, 13, 8, 3 }, Faces = { 90, 7.5, 2.5 };
        public int[][] Pays;
        Odds odds, values, clovers, faces;

        public RaccoonSlot() { Reels = 6; Rows = 5; ScatterNeed = 3; }
        public override bool Shows(int symbol, int value) => symbol is Coin or Clover or Pot && value > 0;
        public override void Tune()
        {
            Pays = new int[Regular][];
            for (int s = 0; s < Regular; s++) { Pays[s] = new int[Curve.Length]; for (int i = 0; i < Curve.Length; i++) Pays[s][i] = Math.Max(1, (int)Math.Round(Curve[i] * Scale[s] * 100)); }
            odds = Odds.Tilted(Regular, Tilt);
            values = new Odds(ValueWeights);
            clovers = new Odds(CloverWeights);
            faces = new Odds(Faces);
        }

        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 3 : u < .995 ? 4 : 5; }
        public override IEnumerable<(string, int)> PayTable(int symbol) { foreach (int n in new[] { 13, 11, 9, 7, 5 }) yield return (n == 13 ? "13+" : n.ToString(), Pays[symbol][n - 5]); }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            r.Close(spin, Raid(r, spin, luck, scatters, silent, silent ? 0 : Rainbow, new int[Cells], false));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var spots = new int[Cells];
            if (super) for (int n = 0; n < 6;) { int at = luck.Next(Cells); if (spots[at] > 0) continue; spots[at] = 1; n++; }
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                long pay = Raid(r, spin, luck, 0, false, Echo(super, 0), spots, super);
                if (more) { spin.Added = 2; total += 2; }
                int gold = 0;
                foreach (int s in spots) if (s > 0) gold++;
                spin.Meter = gold;
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Raid(SlotRound r, SlotSpin spin, Luck luck, int scatters, bool silent, double rainbow, int[] spots, bool keep)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            int seen = 0, last = -1;
            void Fill(int at)
            {
                if (scatters == 0 && !spin.Free && seen < ScatterNeed - 1 && luck.Chance(ScatterCell)) { grid[at] = Scatter; seen++; return; }
                grid[at] = last >= 0 && last / Rows == at / Rows && luck.Chance(Knob[0]) ? grid[last] : odds.Pick(luck);
                last = at;
            }
            do
            {
                seen = 0; last = -1;
                for (int i = 0; i < grid.Length; i++) Fill(i);
                if (scatters > 0) Scatters(grid, scatters, luck);
            }
            while (silent && Score(grid, gone, null, true) > 0);
            Array.Clear(gone, 0, gone.Length);
            bool bright = luck.Chance(rainbow);
            if (bright) { int at; do at = luck.Next(Cells); while (grid[at] == Scatter); grid[at] = Special; }
            long total = 0;
            for (; ; )
            {
                var shot = Shot(r, spin, grid, null, spots);
                long pay = Score(grid, gone, shot.Wins, r.Quiet);
                if (pay == 0) break;
                total += shot.Pay = pay;
                for (int i = 0; i < Cells; i++) if (gone[i]) spots[i] = 1;
                last = -1;
                Fall(grid, null, gone, Fill);
            }
            if (!bright) return total;
            var gold = new List<int>();
            for (int i = 0; i < Cells; i++) if (spots[i] > 0) gold.Add(i);
            if (gold.Count > 0) total += Open(r, spin, grid, spots, gold, luck);
            if (!keep) Array.Clear(spots, 0, spots.Length);
            return total;
        }

        // Altın kareler açılır. Yonca önce komşu paraları katlar, çömlek sonra hepsini toplar ve kareler bir kez daha açılır.
        long Open(SlotRound r, SlotSpin spin, int[] grid, int[] spots, List<int> gold, Luck luck)
        {
            long bank = 0;
            var value = new int[Cells];
            for (int round = 0; round < 4; round++)
            {
                int pot = -1;
                foreach (int at in gold)
                {
                    int face = faces.Pick(luck);
                    if (face == 2 && (pot >= 0 || round == 3)) face = 0;
                    grid[at] = Coin + face;
                    if (face == 2) pot = at;
                    value[at] = face == 0 ? Values[values.Pick(luck)] : face == 1 ? Cloverleaf[clovers.Pick(luck)] : 0;
                }
                var shot = Shot(r, spin, grid, value, spots);
                shot.Act(ActKind.Open, gold[0], round, r.Quiet ? null : gold.ToArray());
                foreach (int at in gold)
                {
                    if (grid[at] != Clover) continue;
                    var near = r.Quiet ? null : new List<int>();
                    int c = at / Rows, row = at % Rows;
                    for (int x = Math.Max(0, c - 1); x <= Math.Min(Reels - 1, c + 1); x++)
                        for (int y = Math.Max(0, row - 1); y <= Math.Min(Rows - 1, row + 1); y++)
                            if (grid[At(x, y)] == Coin && value[At(x, y)] > 0) { value[At(x, y)] = Math.Min(100000, value[At(x, y)] * value[at]); near?.Add(At(x, y)); }
                    if (near?.Count > 0) shot.Act(ActKind.Clover, at, value[at], near.ToArray());
                }
                long sum = 0;
                foreach (int at in gold) if (grid[at] == Coin) sum += value[at];
                bank += sum;
                if (pot >= 0)
                {
                    // Çömlek bu açılışın paralarını alır; kareler yeniden açılır.
                    shot.Act(ActKind.Gather, pot, (int)Math.Min(int.MaxValue, bank), r.Quiet ? null : gold.ToArray());
                    continue;
                }
                var last = Shot(r, spin, grid, value, spots);
                last.Pay = bank * 100;
                if (!r.Quiet) last.Wins.Add(new SlotWin { Symbol = Coin, Count = gold.Count, Pay = bank * 100, Cells = gold.ToArray() });
                break;
            }
            return bank * 100;
        }

        long Score(int[] grid, bool[] gone, List<SlotWin> wins, bool quiet)
        {
            Span<int> stack = stackalloc int[grid.Length];
            Span<bool> done = stackalloc bool[grid.Length];
            long total = 0;
            for (int start = 0; start < grid.Length; start++)
            {
                int s = grid[start];
                if (s < 0 || s >= Regular || done[start]) continue;
                int n = 0;
                stack[n++] = start; done[start] = true;
                for (int k = 0; k < n; k++)
                {
                    int at = stack[k], c = at / Rows, row = at % Rows;
                    for (int d = 0; d < 4; d++)
                    {
                        int x = c + (d == 0 ? 1 : d == 1 ? -1 : 0), y = row + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (x < 0 || x >= Reels || y < 0 || y >= Rows) continue;
                        int to = At(x, y);
                        if (done[to] || grid[to] != s) continue;
                        done[to] = true; stack[n++] = to;
                    }
                }
                if (n < 5) continue;
                int pay = Pays[s][Math.Min(n, 13) - 5];
                total += pay;
                for (int k = 0; k < n; k++) gone[stack[k]] = true;
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = n, Pay = pay, Cells = stack.Slice(0, n).ToArray() });
            }
            return total;
        }
    }

    /// <summary>
    /// Yılan Meydanı: bedava dönüşte tahtada bir yılan gezer, gövdesi jokerdir. Her dönüşte birkaç kare ilerler; yolundaki fareyi yutunca
    /// bir kare uzar, her üçüncü fare bir dönüş daha verir. Sıkışan yılan kuyruğundan geri döner.
    /// </summary>
    public sealed class SnakeSlot : LineSlot
    {
        const double ScatterReel = .1, WildCell = .02;
        public int Spins = 8, Steps = 3, Longest = 18;
        public double Hiss = .012;                         // ana oyunda yılanın bir kez süzülmesi

        public SnakeSlot() { Rows = 5; }

        void Wilds(int[] grid, Luck luck) { for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(WildCell)) grid[at] = Wild; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do { Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); Wilds(grid, luck); } while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            if (!silent && scatters == 0 && luck.Chance(Hiss))
            {
                var body = new List<int> { At(luck.Next(2), luck.Next(Rows)) };
                for (int n = 4 + luck.Next(4); n > 0; n--) Step(body, true, luck);
                foreach (int at in body) grid[at] = Wild;
                shot = Shot(r, spin, grid);
                if (!r.Quiet) shot.Act(ActKind.Roam, body[0], body.Count, body.ToArray());
            }
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        // Yılan bir kare ilerler. Baş listenin başındadır; büyüyorsa kuyruk yerinde kalır. Çıkmazda baş ile kuyruk yer değiştirir.
        bool Step(List<int> body, bool grow, Luck luck)
        {
            for (int turn = 0; turn < 2; turn++)
            {
                int c = body[0] / Rows, row = body[0] % Rows, best = -1, room = -1;
                int from = luck.Next(4);
                for (int k = 0; k < 4; k++)
                {
                    int d = (from + k) & 3, x = c + (d == 0 ? 1 : d == 1 ? -1 : 0), y = row + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (x < 0 || x >= Reels || y < 0 || y >= Rows || body.Contains(At(x, y))) continue;
                    int free = Free(body, x, y);
                    if (free > room) { room = free; best = At(x, y); }
                }
                if (best >= 0)
                {
                    body.Insert(0, best);
                    if (!grow) body.RemoveAt(body.Count - 1);
                    return true;
                }
                body.Reverse();
            }
            return false;
        }

        int Free(List<int> body, int c, int row)
        {
            int n = 0;
            if (c > 0 && !body.Contains(At(c - 1, row))) n++;
            if (c < Reels - 1 && !body.Contains(At(c + 1, row))) n++;
            if (row > 0 && !body.Contains(At(c, row - 1))) n++;
            if (row < Rows - 1 && !body.Contains(At(c, row + 1))) n++;
            return n;
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), eaten = 0;
            double mouse = Echo(super, 0);
            var body = new List<int> { At(2, 2) };
            for (int n = super ? 5 : 2; n > 0; n--) Step(body, true, luck);
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Regulars(grid, Knob[0], luck);
                var before = r.Quiet ? null : (int[])grid.Clone();
                var meals = new List<int>();
                var start = r.Quiet ? null : body.ToArray();
                for (int k = 0; k < Steps; k++)
                {
                    bool meal = body.Count < Longest && luck.Chance(mouse);
                    if (!Step(body, meal, luck) || !meal) continue;
                    meals.Add(body[0]);
                    if (++eaten % 3 == 0 && total < 40) { spin.Added++; total++; }
                }
                if (!r.Quiet)
                {
                    // İlk kare: yılan eski yerinde, fareler yolunda. İkinci kare: yılan geçti, gövdesi joker.
                    foreach (int at in start) before[at] = Wild;
                    foreach (int at in meals) if (before[at] != Wild) before[at] = Special;
                    Shot(r, spin, before).Act(ActKind.Roam, start[0], start.Length, start);
                }
                foreach (int at in body) grid[at] = Wild;
                var shot = Shot(r, spin, grid);
                if (!r.Quiet) shot.Act(ActKind.Roam, body[0], body.Count, body.ToArray(), meals.Count);
                spin.Meter = body.Count;
                if (!r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Banka Soygunu: 4.096 yol. Kasa kapısı gizemli simgedir, bütün kasalar aynı simgeyle açılır. Bedava dönüşte toplanan her üç külçe bir
    /// makarayı baştan aşağı kasaya çevirir; o makara özellik bitene kadar kasa kalır ve iki dönüş verir.
    /// </summary>
    public sealed class BankSlot : SlotGame
    {
        const double ScatterReel = .1, WildCell = .015;
        public const int BarsPerVault = 3;
        public int[][] Pays;                               // 3, 4, 5, 6 makara
        public int Spins = 10;
        public double VaultReel = .05, VaultCell = .02;
        Odds odds;
        static readonly int[] Order = { 1, 2, 0, 3, 4 };   // kasaya dönen makaraların sırası; son makara hep döner

        public BankSlot() { Reels = 6; Rows = 4; ScatterNeed = 3; }
        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 3 : u < .995 ? 4 : 5; }
        public override IEnumerable<(string, int)> PayTable(int symbol) { for (int n = 6; n >= 3; n--) yield return (n.ToString(), Pays[symbol][n - 3]); }

        void Deal(int[] grid, Luck luck, int scatters, double scatterReel, int vaults, bool closed)
        {
            for (int c = 0; c < Reels; c++)
            {
                bool vault = Array.IndexOf(Order, c, 0, vaults) >= 0 || !closed && luck.Chance(VaultReel);
                for (int row = 0; row < Rows; row++)
                {
                    int at = At(c, row), beside = c > 0 && luck.Chance(Knob[0]) ? grid[At(c - 1, luck.Next(Rows))] : -1;
                    grid[at] = vault || !closed && luck.Chance(VaultCell) ? Lock : c > 0 && luck.Chance(WildCell) ? Wild : beside >= 0 && beside < Regular ? beside : odds.Pick(luck);
                }
            }
            if (scatters > 0) { Scatters(grid, scatters, luck); return; }
            for (int c = 0, seen = 0; c < Reels && seen < 2; c++) if (luck.Chance(scatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
        }

        long Crack(SlotRound r, SlotSpin spin, int[] grid, bool[] gone, Luck luck, ref SlotFrame shot)
        {
            var cells = new List<int>();
            for (int at = 0; at < grid.Length; at++) if (grid[at] == Lock) cells.Add(at);
            if (cells.Count > 0)
            {
                int symbol = odds.Pick(luck);
                foreach (int at in cells) grid[at] = symbol;
                shot = Shot(r, spin, grid);
                shot.Act(ActKind.Reveal, cells[0], symbol, cells.ToArray());
            }
            Array.Clear(gone, 0, gone.Length);
            return shot.Pay = WaysScore(Pays, grid, null, gone, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            do Deal(grid, luck, scatters, ScatterReel, 0, silent); while (silent && WaysScore(Pays, grid, null, gone, null, true) > 0);
            var shot = Shot(r, spin, grid);
            r.Close(spin, Crack(r, spin, grid, gone, luck, ref shot));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), bars = super ? BarsPerVault * 2 : 0;
            double bar = Echo(super, 0);
            var grid = new int[Cells];
            var gone = new bool[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                int vaults = Math.Min(Order.Length, bars / BarsPerVault);
                Deal(grid, luck, 0, 0, vaults, false);
                var found = new List<int>();
                for (int c = 0; c < Reels; c++) if (vaults < Order.Length && luck.Chance(bar)) { int at = At(c, luck.Next(Rows)); if (grid[at] == Lock) continue; grid[at] = Special; found.Add(at); }
                var shot = Shot(r, spin, grid);
                shot.Meter = bars;
                if (found.Count > 0)
                {
                    int was = Math.Min(Order.Length, bars / BarsPerVault);
                    bars += found.Count;
                    shot.Act(ActKind.Gather, found[0], bars, found.ToArray());
                    int now = Math.Min(Order.Length, bars / BarsPerVault);
                    if (now > was) { spin.Added = 2 * (now - was); total += spin.Added; }
                }
                long pay = Crack(r, spin, grid, gone, luck, ref shot);
                spin.Meter = bars;
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Arı Kovanı: arı jokerdir. Ana oyunda kovan patlayıp ızgaraya arı saçabilir. Bedava dönüşte gelen her arı yerinde kalır ve kovanı
    /// doldurur; dolan kovan üç arı daha salar ve bir dönüş verir.
    /// </summary>
    public sealed class HiveSlot : LineSlot
    {
        const double ScatterReel = .1, WildCell = .018;
        public const int HiveSize = 5;
        public int Spins = 7, Swarm = 3;
        public double Burst = .02;

        public HiveSlot() { Rows = 4; }
        public override bool Sticky => true;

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
            if (!silent && scatters == 0 && luck.Chance(Burst))
            {
                var cells = Fly(grid, 3 + luck.Next(5), luck);
                shot = Shot(r, spin, grid);
                shot.Act(ActKind.Wilds, cells[0], cells.Count, cells.ToArray());
            }
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        List<int> Fly(int[] grid, int n, Luck luck)
        {
            var open = new List<int>();
            for (int at = 0; at < grid.Length; at++) if (grid[at] != Wild && grid[at] != Scatter) open.Add(at);
            var cells = new List<int>();
            for (; n > 0 && open.Count > 0; n--) { int k = luck.Next(open.Count); cells.Add(open[k]); grid[open[k]] = Wild; open.RemoveAt(k); }
            return cells;
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3), bees = 0, burst = 0;
            double fly = Echo(super, 0);
            var grid = new int[Cells];
            var stay = new bool[Cells];
            if (super) for (int n = 0; n < 3;) { int at = luck.Next(Cells); if (stay[at]) continue; stay[at] = true; n++; }
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Regulars(grid, Knob[0], luck);
                for (int at = 0; at < Cells; at++)
                {
                    if (!stay[at] && luck.Chance(fly)) { stay[at] = true; bees++; }
                    if (stay[at]) grid[at] = Wild;
                }
                var shot = Shot(r, spin, grid);
                shot.Meter = bees;
                if (bees / HiveSize > burst)
                {
                    burst++;
                    var cells = Fly(grid, Swarm, luck);
                    if (total < 30) { spin.Added = 1; total++; }
                    if (cells.Count > 0)
                    {
                        foreach (int at in cells) stay[at] = true;
                        shot = Shot(r, spin, grid);
                        shot.Meter = bees;
                        shot.Act(ActKind.Wilds, cells[0], cells.Count, cells.ToArray());
                    }
                }
                spin.Meter = bees;
                if (!r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet))) break;
            }
            r.FreeSpins = total;
        }
    }
}
