using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>Jokerli küme oyunlarının ortağı: kenar kenara değen Need ve daha çok aynı simge öder; joker her kümeye girer, üstündeki çarpanlar toplanır.</summary>
    public abstract class WildCluster : SlotGame
    {
        // Need'den başlayarak küme büyüklüğünün en değerli simgedeki karşılığı; ötekiler Scale ile küçülür.
        public double[] Curve, Scale;
        public int Need = 5;
        public double ScatterCell = .011;
        public int[][] Pays;
        protected Odds odds;
        protected int last = -1, seen;                     // Fill: aynı sütunda en son konan sıradan simge, konan saçılım

        public override void Tune()
        {
            if (Pays == null)
            {
                Pays = new int[Regular][];
                for (int s = 0; s < Regular; s++)
                {
                    Pays[s] = new int[Curve.Length];
                    for (int i = 0; i < Curve.Length; i++) Pays[s][i] = Math.Max(1, (int)Math.Round(Curve[i] * Scale[s] * 100));
                }
            }
            odds = Odds.Tilted(Regular, Tilt);
        }

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            int top = Need + Curve.Length - 1;
            yield return (top + "+", Pays[symbol][^1]);
            for (int n = top - 2; n > Need; n -= n > Need + 4 ? 3 : 2) yield return (n.ToString(), Pays[symbol][n - Need]);
            yield return (Need.ToString(), Pays[symbol][0]);
        }

        protected void Fill(int[] grid, int at, double cling, Luck luck, int cap)
        {
            if (seen < cap && luck.Chance(ScatterCell)) { grid[at] = Scatter; seen++; return; }
            grid[at] = last >= 0 && last / Rows == at / Rows && luck.Chance(cling) ? grid[last] : odds.Pick(luck);
            last = at;
        }

        protected void Deal(int[] grid, double cling, Luck luck, int scatters)
        {
            seen = 0;
            last = -1;
            for (int i = 0; i < grid.Length; i++) Fill(grid, i, cling, luck, scatters > 0 ? 0 : ScatterNeed - 1);
            if (scatters > 0) Scatters(grid, scatters, luck);
        }

        /// <summary>Kümeleri öder ve sıradan simgelerini gone'a yazar. Kümeye giren jokerler used'a yazılır, tek küme bir jokeri bir kez sayar.</summary>
        protected long Score(int[] grid, int[] value, bool[] gone, bool[] used, List<SlotWin> wins, bool quiet)
        {
            Span<int> stamp = stackalloc int[grid.Length];
            Span<int> stack = stackalloc int[grid.Length];
            long total = 0;
            for (int start = 0; start < grid.Length; start++)
            {
                int s = grid[start];
                if (s < 0 || s >= Regular || stamp[start] != 0) continue;
                int n = 1, sum = 0;
                stack[0] = start;
                stamp[start] = start + 1;
                for (int k = 0; k < n; k++)
                {
                    int at = stack[k], row = at % Rows;
                    if (grid[at] == Wild && value[at] > 1) sum += value[at];
                    for (int d = 0; d < 4; d++)
                    {
                        int to = d == 0 ? at - Rows : d == 1 ? at + Rows : d == 2 ? row > 0 ? at - 1 : -1 : row < Rows - 1 ? at + 1 : -1;
                        if (to < 0 || to >= grid.Length || stamp[to] == start + 1 || grid[to] != s && grid[to] != Wild) continue;
                        stamp[to] = start + 1;
                        stack[n++] = to;
                    }
                }
                if (n < Need) continue;
                int pay = Pays[s][Math.Min(n - Need, Curve.Length - 1)], factor = Math.Max(1, sum);
                for (int k = 0; k < n; k++) if (grid[stack[k]] == Wild) used[stack[k]] = true; else gone[stack[k]] = true;
                total += (long)pay * factor;
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = n, Pay = pay, Factor = factor, Cells = stack.Slice(0, n).ToArray() });
            }
            return total;
        }

        protected bool Dead(int[] grid, int[] value)
        {
            var none = new bool[Cells];
            return Score(grid, value, none, none, null, true) == 0;
        }

        protected int Some(Luck luck, Func<int, bool> fits)
        {
            for (int tries = 0; tries < 400; tries++) { int at = luck.Next(Cells); if (fits(at)) return at; }
            return -1;
        }
    }

    /// <summary>
    /// Yediye yedi. Kazanan küme ardında bir geçit (joker) bırakır; kazanca katılan geçit yan hücreye atlar ve çarpanı bir büyür.
    /// İki geçit aynı yere gelirse çarpanları çarpılıp tek geçit olurlar. Bedava dönüşte geçitler sonuna kadar kalır.
    /// </summary>
    public sealed class PortalSlot : WildCluster
    {
        public const int TopFactor = 100;
        public int MostWilds = 5, SuperWilds = 2, SuperFactor = 3;
        public double Birth = .4, FreeBirth = .3;
        static readonly int[] spins = { 0, 0, 0, 10, 12, 14, 16, 18 };

        public PortalSlot()
        {
            Reels = Rows = 7;
            ScatterNeed = 3;
            Curve = new[] { 1, 1.5, 1.75, 2, 2.5, 5, 7.5, 15, 35, 70, 150 };
        }
        public override bool Sticky => true;
        public override bool Shows(int symbol, int value) => symbol == Wild && value > 0;
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .86 ? 3 : u < .97 ? 4 : u < .995 ? 5 : u < .9995 ? 6 : 7; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, new int[Cells], Birth));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = spins[r.Scatters];
            var kept = new int[Cells];
            if (super) for (int i = 0; i < SuperWilds; i++) kept[At(1 + 2 * i, 1 + luck.Next(Rows - 2))] = SuperFactor;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.02);
                long pay = Tumble(r, spin, luck, Knob[super ? 2 : 1], more ? 3 : 0, false, kept, FreeBirth);
                if (more) { spin.Added = 5; total += 5; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, bool silent, int[] kept, double birth)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            var used = new bool[Cells];
            var value = kept;
            do
            {
                Deal(grid, cling, luck, 0);
                for (int i = 0; i < grid.Length; i++) if (value[i] > 0) grid[i] = Wild;
                if (scatters > 0)
                    for (int n = 0, tries = 0; n < scatters && tries < 500; tries++)
                    {
                        int at = luck.Next(Cells);
                        if (grid[at] == Wild || grid[at] == Scatter) continue;
                        grid[at] = Scatter;
                        n++;
                    }
            }
            while (silent && !Dead(grid, value));

            long total = 0;
            var acts = new List<SlotAct>();
            for (; ; )
            {
                var shot = Shot(r, spin, grid, value);
                if (!r.Quiet) shot.Acts.AddRange(acts);
                acts.Clear();
                Array.Clear(used, 0, used.Length);
                long pay = Score(grid, value, gone, used, shot.Wins, r.Quiet);
                if (pay == 0) break;
                total += shot.Pay = pay;
                Roam(grid, value, gone, used, luck, acts);
                Bear(grid, value, gone, birth, luck, acts);
                last = -1;
                Fall(grid, value, gone, at => Fill(grid, at, cling, luck, scatters > 0 ? 0 : ScatterNeed - 1));
            }
            foreach (int v in value) spin.Meter = Math.Max(spin.Meter, v);
            return total;
        }

        // Kazanca katılan geçitler komşu hücreye atlar; saçılımın üstüne atlamaz.
        void Roam(int[] grid, int[] value, bool[] gone, bool[] used, Luck luck, List<SlotAct> acts)
        {
            for (int from = 0; from < grid.Length; from++)
            {
                if (!used[from]) continue;
                int to = -1;
                for (int tries = 0; tries < 24 && to < 0; tries++)
                {
                    int c = from / Rows + luck.Next(3) - 1, row = from % Rows + luck.Next(3) - 1;
                    if (c < 0 || row < 0 || c >= Reels || row >= Rows || At(c, row) == from || grid[At(c, row)] == Scatter) continue;
                    to = At(c, row);
                }
                if (to < 0) continue;
                int grown = Math.Min(TopFactor, value[from] + 1);
                bool meet = grid[to] == Wild;
                grid[from] = -1;
                value[from] = 0;
                gone[from] = true;
                used[from] = false;
                value[to] = meet ? Math.Min(TopFactor, value[to] * grown) : grown;
                grid[to] = Wild;
                gone[to] = false;
                used[to] = false;                          // birleşen geçit bu patlamada bir daha atlamaz
                acts.Add(new SlotAct { Kind = meet ? ActKind.Merge : ActKind.Roam, Cell = from, Value = value[to], Cells = new[] { to } });
            }
        }

        void Bear(int[] grid, int[] value, bool[] gone, double birth, Luck luck, List<SlotAct> acts)
        {
            int wilds = 0;
            foreach (int s in grid) if (s == Wild) wilds++;
            if (wilds >= MostWilds || !luck.Chance(birth)) return;
            int at = Some(luck, i => gone[i] && grid[i] >= 0 && grid[i] < Regular);
            if (at < 0) return;
            grid[at] = Wild;
            value[at] = 1;
            gone[at] = false;
            acts.Add(new SlotAct { Kind = ActKind.Wilds, Cell = at, Value = 1, Cells = new[] { at } });
        }
    }

    /// <summary>
    /// Beşe beş, dörtlü kümeler. Patlayan her simge kitabı doldurur; kümeler bitince dolan sayfalar sırayla açılır: 7'de iki joker,
    /// 14'te bir satırla bir sütun silinir, 27'de bir simge baştan aşağı jokere döner, 42'de dev joker iner. Bedava dönüşte ikiye ikilik
    /// dev joker her çevirmede başka yerde belirir; süperde ilk sayfa hep açık başlar.
    /// </summary>
    public sealed class TomeSlot : WildCluster
    {
        public static readonly int[] Pages = { 7, 14, 27, 42 };
        public int Spins = 8, SuperFactor = 3;           // süperde bütün kazançlar bu kadar katlanır

        public TomeSlot()
        {
            Reels = Rows = 5;
            Need = 4;
            ScatterNeed = 3;
            ScatterCell = .02;
            Curve = new[] { 1, 1.5, 2.5, 4, 7, 12, 20, 40, 80, 150, 300 };
        }
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 3 : u < .99 ? 4 : 5; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, false, 0));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 30 && luck.Chance(.03);
                long pay = Tumble(r, spin, luck, Knob[super ? 2 : 1], more ? 3 : 0, false, true, super ? Pages[0] : 0, super ? SuperFactor : 1);
                if (more) { spin.Added = 3; total += 3; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, bool silent, bool mega, int charge, int factor = 1)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            var gone = new bool[Cells];
            var used = new bool[Cells];
            do Deal(grid, cling, luck, scatters); while (silent && !Dead(grid, value));
            if (mega) Mega(grid, luck);
            long total = 0;
            int page = 0;
            SlotAct act = null;
            for (; ; )
            {
                var shot = Shot(r, spin, grid);
                if (act != null && !r.Quiet) shot.Acts.Add(act);
                act = null;
                shot.Factor = factor;
                Array.Clear(used, 0, used.Length);
                long pay = Score(grid, value, gone, used, shot.Wins, r.Quiet);
                if (pay > 0)
                {
                    total += shot.Pay = pay * factor;
                    for (int i = 0; i < gone.Length; i++) { gone[i] |= used[i]; if (gone[i]) charge++; }
                }
                shot.Meter = charge;
                if (pay == 0)
                {
                    if (silent || page >= Pages.Length || charge < Pages[page]) break;
                    act = Turn(page++, grid, gone, luck);
                }
                last = -1;
                Fall(grid, null, gone, at => Fill(grid, at, cling, luck, scatters > 0 ? 0 : ScatterNeed - 1));
            }
            spin.Meter = charge;
            return total;
        }

        SlotAct Turn(int page, int[] grid, bool[] gone, Luck luck)
        {
            var cells = new List<int>();
            int at = -1, what = page;
            if (page == 0)
                for (int n = 0; n < 2; n++) { at = Some(luck, i => grid[i] < Regular); if (at >= 0) { grid[at] = Wild; cells.Add(at); } }
            else if (page == 1)
            {
                int c = luck.Next(Reels), row = luck.Next(Rows);
                at = At(c, row);
                for (int i = 0; i < grid.Length; i++) if ((i / Rows == c || i % Rows == row) && grid[i] != Scatter) { gone[i] = true; cells.Add(i); }
            }
            else if (page == 2)
            {
                at = Some(luck, i => grid[i] < Regular);
                int s = at < 0 ? -2 : grid[at];
                for (int i = 0; i < grid.Length; i++) if (grid[i] == s) { grid[i] = Wild; cells.Add(i); }
            }
            else cells.AddRange(Mega(grid, luck));
            return new SlotAct { Kind = ActKind.Charge, Cell = at, Value = what, Cells = cells.ToArray() };
        }

        int[] Mega(int[] grid, Luck luck)
        {
            int at = At(luck.Next(Reels - 1), luck.Next(Rows - 1));
            var cells = new List<int>();
            foreach (int i in new[] { at, at + 1, at + Rows, at + Rows + 1 }) if (grid[i] != Scatter) { grid[i] = Wild; cells.Add(i); }
            return cells.ToArray();
        }
    }

    /// <summary>
    /// Altıya beş, beşli kümeler. Kümeler bitince ekrandaki altıpatlarlar ateşlenir: vurulan simge paraya döner. Yonca bütün paraları
    /// katlar, kese hepsini toplar ve tabancayı yeniden doldurur. Bedava dönüşte tabanca çok daha sık gelir; süperde bronz para çıkmaz.
    /// </summary>
    public sealed class OutlawSlot : WildCluster
    {
        public double GunSpin = .02, CloverShot = .10, BagShot = .06, WildCell = .006;
        public int Spins = 8, FirstCoin, Clover, Bag;      // FirstCoin: bronz, gümüş, altın, elmas sırayla
        public static readonly int[] Coins = { 1, 2, 3, 4, 5, 8, 10, 15, 20, 25, 50, 75, 100, 150, 250, 500 };
        static readonly Odds plain = new Odds(26, 21, 15, 11, 9, 6, 4.5, 2.6, 1.7, 1.1, .5, .22, .12, .05, .015, .004);
        static readonly Odds rich = new Odds(0, 0, 0, 0, 36, 24, 17, 9, 6, 4, 1.8, .9, .7, .3, .1, .03);
        static readonly int[] factors = { 2, 3, 4, 5, 10 };
        static readonly Odds clover = new Odds(52, 26, 12, 8, 2);

        public OutlawSlot()
        {
            Reels = 6;
            Rows = 5;
            ScatterNeed = 3;
            ScatterCell = .014;
            Curve = new[] { 1, 1.5, 2, 3, 4.5, 8, 14, 30, 70, 150 };
        }
        public static int Tier(int coin) => coin >= 150 ? 3 : coin >= 25 ? 2 : coin >= 5 ? 1 : 0;
        public override bool Shows(int symbol, int value) => symbol >= Special && value > 0;
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 3 : u < .99 ? 4 : 5; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, !silent && luck.Chance(GunSpin) ? 1 : 0, plain));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 30 && luck.Chance(.03);
                double p = Knob[super ? 2 : 1];
                int guns = luck.Chance(p) ? luck.Chance(p * .35) ? 2 : 1 : 0;
                long pay = Tumble(r, spin, luck, Knob[0], more ? 3 : 0, false, guns, super ? rich : plain);
                if (more) { spin.Added = 3; total += 3; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, bool silent, int guns, Odds purse)
        {
            var grid = new int[Cells];
            var value = new int[Cells];
            var gone = new bool[Cells];
            var used = new bool[Cells];
            do Deal(grid, cling, luck, scatters); while (silent && !Dead(grid, value));
            for (int i = 0; i < guns; i++)
            {
                int at = Some(luck, k => grid[k] < Regular);
                if (at >= 0) { grid[at] = Special; value[at] = 2 + luck.Next(5); }
            }
            if (!silent) for (int i = 0; i < grid.Length; i++) if (grid[i] < Regular && luck.Chance(WildCell)) grid[i] = Wild;
            long total = 0;
            for (; ; )
            {
                var shot = Shot(r, spin, grid, value);
                Array.Clear(used, 0, used.Length);
                long pay = Score(grid, value, gone, used, shot.Wins, r.Quiet);
                if (pay == 0) break;
                total += shot.Pay = pay;
                for (int i = 0; i < gone.Length; i++) gone[i] |= used[i];
                last = -1;
                Fall(grid, value, gone, at => Fill(grid, at, cling, luck, scatters > 0 ? 0 : ScatterNeed - 1));
            }
            if (guns == 0) return total;
            var acts = new List<SlotAct>();
            for (int gun = 0; gun < grid.Length; gun++)
            {
                if (grid[gun] != Special) continue;
                for (int shots = value[gun], fired = 0; shots > 0 && fired < 24; shots--, fired++)
                {
                    int at = Some(luck, k => grid[k] < Regular);
                    if (at < 0) break;
                    double u = luck.Unit();
                    bool any = false;
                    for (int i = 0; i < grid.Length; i++) any |= grid[i] >= FirstCoin && value[i] > 0;
                    if (any && u < CloverShot)
                    {
                        int f = factors[clover.Pick(luck)];
                        for (int i = 0; i < grid.Length; i++) if (grid[i] >= FirstCoin && grid[i] != Clover) value[i] *= f;
                        grid[at] = Clover;
                        value[at] = 0;
                        acts.Add(new SlotAct { Kind = ActKind.Clover, Cell = gun, Value = f, Cells = new[] { at } });
                    }
                    else if (any && u < CloverShot + BagShot)
                    {
                        int sum = 0;
                        for (int i = 0; i < grid.Length; i++) if (grid[i] >= FirstCoin && grid[i] != Clover) { sum += value[i]; if (grid[i] != Bag) value[i] = 0; else value[i] = 0; }
                        grid[at] = Bag;
                        value[at] = sum;
                        int extra = 1 + luck.Next(3);
                        shots += extra;
                        acts.Add(new SlotAct { Kind = ActKind.Gather, Cell = gun, Value = sum, Extra = extra, Cells = new[] { at } });
                    }
                    else
                    {
                        int coin = Coins[purse.Pick(luck)];
                        grid[at] = FirstCoin + Tier(coin);
                        value[at] = coin;
                        acts.Add(new SlotAct { Kind = ActKind.Shoot, Cell = gun, Value = coin, Cells = new[] { at } });
                    }
                }
                value[gun] = 0;
            }
            int prize = 0;
            for (int i = 0; i < grid.Length; i++) if (grid[i] >= FirstCoin && grid[i] != Clover) prize += value[i];
            var end = Shot(r, spin, grid, value);
            if (!r.Quiet) end.Acts.AddRange(acts);
            spin.Prize = prize;
            return total + prize * 100L;
        }
    }
}
