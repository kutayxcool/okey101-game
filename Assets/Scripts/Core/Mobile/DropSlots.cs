using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Aztek Merdiveni: makara dönmez, taş bloklar düşer. Kazanan bloklar patlar, yenileri iner; art arda her kazanç merdivende bir
    /// basamak çıkar ve çarpanı büyütür. Bedava düşüşte merdivenin basamakları üç katıdır.
    /// </summary>
    public sealed class LadderSlot : LineSlot
    {
        const double ScatterReel = .11, WildCell = .02;
        public static readonly int[] Steps = { 1, 2, 3, 5 }, FreeSteps = { 3, 6, 9, 15 }, SuperSteps = { 5, 10, 15, 25 };
        public int Spins = 10;

        long Drop(SlotRound r, SlotSpin spin, Luck luck, double echo, int scatters, bool silent, int[] steps)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            void Wilds() { for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(WildCell)) grid[at] = Wild; }
            void Fill(int at) => grid[at] = at >= Rows && luck.Chance(WildCell) ? Wild : at >= Rows && luck.Chance(echo) ? Beside(at) : odds.Pick(luck);
            int Beside(int at)
            {
                int s = grid[(at / Rows - 1) * Rows + luck.Next(Rows)];
                return s >= 0 && s < Regular ? s : odds.Pick(luck);
            }
            do { Deal(grid, echo, luck, scatters, ScatterReel, 2); Wilds(); }
            while (silent && Score(grid, null, null, true) > 0);
            long total = 0;
            for (int step = 0; ; step++)
            {
                var shot = Shot(r, spin, grid);
                shot.Meter = Math.Min(step, steps.Length - 1);
                long pay = Score(grid, null, shot.Wins, r.Quiet, gone: gone);
                if (pay == 0) break;
                shot.Factor = steps[shot.Meter];
                total += shot.Pay = pay * shot.Factor;
                Fall(grid, null, gone, Fill);
            }
            return total;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            r.Close(spin, Drop(r, spin, luck, Knob[0], scatters, silent, Steps));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 5 * (r.Scatters - ScatterNeed);
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 50 && luck.Chance(.02);
                long pay = Drop(r, spin, luck, Echo(super, 0), more ? ScatterNeed : 0, false, super ? SuperSteps : FreeSteps);
                if (more) { spin.Added = Spins; total += Spins; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Mücevher Ustası: sekize sekiz ızgara, beşten büyük kümeler patlar. Küme kalmayınca beş sürprizden biri gelebilir: joker yağmuru,
    /// ikiye iki kareler, üçe üç dev taş, renk değişimi ya da bütün tahtayı süpüren patlama. Altın Çılgınlığı'nda patlayan taşlar
    /// sayaçta birikir; her dolan sayaç çarpanı iki artırır ve bir dönüş ekler.
    /// </summary>
    public sealed class JewelSlot : SlotGame
    {
        public const int Rain = 0, Squares = 1, Giant = 2, Recolor = 3, Quake = 4;
        const double ScatterCell = .009;
        static readonly double[] Curve = { 1, 1.4, 1.8, 2.4, 3, 5, 7, 11, 20, 35, 60 };
        static readonly Odds kinds = new Odds(28, 26, 18, 18, 10);
        public double[] Scale;
        public double Surprise = .10, FreeSurprise = .34;
        public int Spins = 8, FeverStep = 40, FeverPlus = 2, SuperStart = 5;
        public int[][] Pays;
        Odds odds;

        public JewelSlot() { Reels = Rows = 8; ScatterNeed = 4; }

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

        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .9 ? 4 : u < .99 ? 5 : 6; }

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            foreach (int n in new[] { 15, 12, 10, 8, 5 }) yield return (n == 15 ? "15+" : n.ToString(), Pays[symbol][n - 5]);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int gems = 0;
            r.Close(spin, Tumble(r, spin, luck, Knob[0], scatters, silent, silent ? 0 : Surprise, 1, ref gems));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - ScatterNeed), factor = super ? SuperStart : 1, gems = 0, filled = 0;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                long pay = Tumble(r, spin, luck, Echo(super, 0), 0, false, FreeSurprise, factor, ref gems);
                while (gems / FeverStep > filled)
                {
                    filled++;
                    factor += FeverPlus;
                    if (total < 40) { spin.Added++; total++; }
                }
                spin.Meter = gems;
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }

        long Tumble(SlotRound r, SlotSpin spin, Luck luck, double cling, int scatters, bool silent, double surprise, int factor, ref int gems)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            int seen = 0, last = -1;
            void Fill(int at)
            {
                if (scatters == 0 && seen < ScatterNeed - 1 && luck.Chance(ScatterCell)) { grid[at] = Scatter; seen++; return; }
                grid[at] = last >= 0 && last / Rows == at / Rows && luck.Chance(cling) ? grid[last] : odds.Pick(luck);
                last = at;
            }
            do
            {
                seen = 0;
                last = -1;
                for (int i = 0; i < grid.Length; i++) Fill(i);
                if (scatters > 0) for (int n = 0; n < scatters;) { int at = luck.Next(Cells); if (grid[at] == Scatter) continue; grid[at] = Scatter; n++; }
            }
            while (silent && Score(grid, gone, null, true, out _) > 0);
            Array.Clear(gone, 0, gone.Length);

            long total = 0;
            bool used = false;
            for (; ; )
            {
                var shot = Shot(r, spin, grid);
                shot.Meter = gems;
                long pay = Score(grid, gone, shot.Wins, r.Quiet, out int popped);
                if (pay == 0 && !used && luck.Chance(surprise))
                {
                    used = true;
                    int kind = kinds.Pick(luck), symbol = -1;
                    var cells = kind == Quake ? null : Trick(kind, grid, luck, out symbol);
                    // Sürprizden sonraki tahta yeni karedir: ekran önce olayı oynatır, sonra bu kareyi öder.
                    shot = Shot(r, spin, grid);
                    shot.Meter = gems;
                    if (kind == Quake) popped = Sweep(grid, gone, shot, r.Quiet, out pay);
                    else
                    {
                        if (!r.Quiet) shot.Act(ActKind.Surprise, cells[0], kind, cells.ToArray(), symbol);
                        pay = Score(grid, gone, shot.Wins, r.Quiet, out popped);
                    }
                }
                if (pay == 0) break;
                gems += popped;
                shot.Factor = factor;
                total += shot.Pay = pay * factor;
                last = -1;
                Fall(grid, null, gone, Fill);
            }
            return total;
        }

        // Olay bu karenin Acts listesine yazılır; Value sürprizin türü, Extra yeni simgedir.
        List<int> Trick(int kind, int[] grid, Luck luck, out int symbol)
        {
            var cells = new List<int>();
            void Set(int at, int to) { if (grid[at] == Scatter || cells.Contains(at)) return; grid[at] = to; cells.Add(at); }
            int sym = odds.Pick(luck);
            switch (kind)
            {
                case Rain:
                    for (int n = 5 + luck.Next(6); n > 0; n--) Set(luck.Next(Cells), Wild);
                    sym = Wild;
                    break;
                case Squares:
                    for (int n = 3 + luck.Next(3); n > 0; n--) Block(luck.Next(Reels - 1), luck.Next(Rows - 1), 2);
                    break;
                case Giant:
                    Block(luck.Next(Reels - 2), luck.Next(Rows - 2), 3);
                    break;
                default:
                    int from = Regular - 1 - luck.Next(Math.Max(1, Regular / 2));
                    if (from == sym) sym = (sym + 1) % Regular;
                    for (int at = 0; at < grid.Length; at++) if (grid[at] == from) Set(at, sym);
                    break;
            }
            if (cells.Count == 0) { grid[0] = sym; cells.Add(0); } // renk tahtada hiç yoksa bir taş yine de değişir
            symbol = sym;
            return cells;

            void Block(int c, int row, int size)
            {
                for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) Set(At(c + x, row + y), sym);
            }
        }

        // Patlama: saçılım dışındaki her taş beşli kümesinin onda birini öder ve tahta boşalır.
        int Sweep(int[] grid, bool[] gone, SlotFrame shot, bool quiet, out long pay)
        {
            int n = 0;
            pay = 0;
            var cells = quiet ? null : new List<int>();
            for (int at = 0; at < grid.Length; at++)
            {
                if (grid[at] == Scatter) continue;
                gone[at] = true;
                n++;
                if (grid[at] < Regular) pay += Math.Max(1, Pays[grid[at]][0] / 10);
                cells?.Add(at);
            }
            if (quiet) return n;
            shot.Act(ActKind.Surprise, 0, Quake, cells.ToArray());
            shot.Wins.Add(new SlotWin { Symbol = 0, Count = n, Pay = pay, Cells = cells.ToArray() });
            return n;
        }

        long Score(int[] grid, bool[] gone, List<SlotWin> wins, bool quiet, out int popped)
        {
            Span<int> stack = stackalloc int[grid.Length];
            Span<int> mark = stackalloc int[grid.Length];      // joker birden çok kümeye girebilir: küme numarasıyla işaretlenir
            long total = 0;
            int round = 0;
            popped = 0;
            for (int start = 0; start < grid.Length; start++)
            {
                int s = grid[start];
                if (s < 0 || s >= Regular || mark[start] > 0) continue;
                round++;
                int n = 0;
                Push(start, ref n, stack, mark, grid, s, round);
                for (int k = 0; k < n; k++)
                {
                    int at = stack[k], c = at / Rows, row = at % Rows;
                    if (c > 0) Push(at - Rows, ref n, stack, mark, grid, s, round);
                    if (c < Reels - 1) Push(at + Rows, ref n, stack, mark, grid, s, round);
                    if (row > 0) Push(at - 1, ref n, stack, mark, grid, s, round);
                    if (row < Rows - 1) Push(at + 1, ref n, stack, mark, grid, s, round);
                }
                if (n < 5) continue;
                int pay = Pays[s][Math.Min(n, 15) - 5];
                total += pay;
                for (int k = 0; k < n; k++) if (!gone[stack[k]]) { gone[stack[k]] = true; popped++; }
                if (!quiet) wins.Add(new SlotWin { Symbol = s, Count = n, Pay = pay, Cells = stack.Slice(0, n).ToArray() });
            }
            return total;
        }

        void Push(int at, ref int n, Span<int> stack, Span<int> mark, int[] grid, int s, int round)
        {
            if (mark[at] == round || grid[at] != s && grid[at] != Wild) return;
            mark[at] = round;
            stack[n++] = at;
        }
    }

    /// <summary>
    /// Obur Tavşan: tavşan jokerdir. Ekranda tavşan ile havuç birlikte görülünce tavşan havuçları yer, yediği yerler joker olur. Bedava
    /// dönüşte tavşan hep tahtadadır; yediği havuçlar biriktikçe ikiye ikiden beşe beşe büyür, her büyüme üç dönüş verir.
    /// </summary>
    public sealed class RabbitSlot : LineSlot
    {
        const double ScatterReel = .1;
        public static readonly int[] GrowAt = { 4, 8, 12, 16 };
        public double RabbitCell = .03, CarrotCell = .07;
        public int Spins = 8, GrowSpins = 3;

        public RabbitSlot() { Rows = 5; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do
            {
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                for (int at = 0; at < grid.Length; at++)
                {
                    if (grid[at] == Scatter) continue;
                    if (luck.Chance(CarrotCell)) grid[at] = Special;
                    else if (!silent && at >= Rows && luck.Chance(RabbitCell)) grid[at] = Wild;
                }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            int rabbit = Array.IndexOf(grid, Wild);
            if (rabbit >= 0 && Array.IndexOf(grid, Special) >= 0) Eat(r, spin, grid, rabbit, ref shot);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        // Havuçların yeri jokere döner; yeni kare olayla birlikte açılır. Kaç havuç yendiğini verir.
        int Eat(SlotRound r, SlotSpin spin, int[] grid, int rabbit, ref SlotFrame shot)
        {
            var cells = new List<int>();
            for (int at = 0; at < grid.Length; at++) if (grid[at] == Special) { grid[at] = Wild; cells.Add(at); }
            if (cells.Count == 0) return 0;
            shot = Shot(r, spin, grid);
            if (!r.Quiet) shot.Act(ActKind.Munch, rabbit, cells.Count, cells.ToArray());
            return cells.Count;
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - ScatterNeed), eaten = super ? GrowAt[0] : 0;
            double carrot = Echo(super, 0);
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                int size = Size(eaten), c0 = luck.Next(Reels - size + 1), row0 = luck.Next(Rows - size + 1);
                Deal(grid, 0, luck, 0, 0, 0);        // simgeler ana oyundaki kadar kümelenmez: getiri havuçlara kalır
                for (int at = 0; at < grid.Length; at++) if (luck.Chance(carrot)) grid[at] = Special;
                for (int c = 0; c < size; c++) for (int row = 0; row < size; row++) grid[At(c0 + c, row0 + row)] = Wild;
                var shot = Shot(r, spin, grid);
                shot.Block = At(c0, row0);
                shot.Size = size;
                shot.Meter = eaten;
                int ate = Eat(r, spin, grid, At(c0, row0), ref shot);
                if (ate > 0)
                {
                    eaten += ate;
                    int grown = Size(eaten) - size;
                    if (grown > 0) { spin.Added = GrowSpins * grown; total += spin.Added; }
                    shot.Block = At(c0, row0);
                    shot.Size = size;
                    shot.Meter = eaten;
                }
                spin.Meter = eaten;
                if (!r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet))) break;
            }
            r.FreeSpins = total;
        }

        public static int Size(int eaten)
        {
            int size = 1;
            foreach (int at in GrowAt) if (eaten >= at) size++;
            return size;
        }
    }

    /// <summary>
    /// Altın Dokunuş: jokerler bir, iki ya da üç kat taşır; ekrandaki bütün jokerlerin katları toplanır ve o dönüşün kazancını çarpar.
    /// Bedava dönüşte altın el simgelere dokunur: dokunduğu yer sonuna kadar altın joker olur, katı toplam çarpana eklenir.
    /// </summary>
    public sealed class TouchSlot : LineSlot
    {
        const double ScatterReel = .11, WildCell = .016;
        static readonly Odds factors = new Odds(62, 27, 11);
        public int[] SpinsBy = { 10, 12, 15 };
        public int Most = 9;                               // en çok kaç altın joker birikir
        public override bool Sticky => true;
        public override bool Shows(int symbol, int value) => symbol == Wild && value > 0;

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            int sum;
            do
            {
                sum = 0;
                Array.Clear(value, 0, value.Length);
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                for (int at = Rows; at < grid.Length; at++)
                    if (grid[at] != Scatter && luck.Chance(WildCell)) { grid[at] = Wild; sum += value[at] = 1 + factors.Pick(luck); }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            shot.Factor = Math.Max(1, sum);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet) * shot.Factor);
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = SpinsBy[Math.Min(2, r.Scatters - ScatterNeed)], sum = 0, gold = 0;
            double touch = Echo(super, 0);
            var kept = new int[Cells];
            var grid = new int[Cells];
            if (super) for (int n = 0; n < 2; n++) Touch(null);
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                for (int at = 0; at < grid.Length; at++) if (kept[at] > 0) grid[at] = Wild;
                var shot = Shot(r, spin, grid, kept);
                var cells = new List<int>();
                for (int n = 0; n < 3; n++) if (luck.Chance(touch)) Touch(cells);
                if (cells.Count > 0)
                {
                    foreach (int at in cells) grid[at] = Wild;
                    shot = Shot(r, spin, grid, kept);
                    if (!r.Quiet) shot.Act(ActKind.Touch, cells[0], cells.Count, cells.ToArray());
                }
                shot.Factor = Math.Max(1, sum);
                spin.Meter = sum;
                if (!r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet) * shot.Factor)) break;
            }
            r.FreeSpins = total;

            // İlk makaraya dokunmaz: kazanç her zaman gerçek bir simgeyle başlar.
            void Touch(List<int> cells)
            {
                if (gold >= Most) return;
                int at;
                do at = Rows + luck.Next(Cells - Rows); while (kept[at] > 0);
                gold++;
                sum += kept[at] = 1 + factors.Pick(luck);
                cells?.Add(at);
            }
        }
    }

    /// <summary>
    /// Dev Meyveler: ızgaraya boydan boya tek parça dev meyve inebilir. Bedava dönüşte her dönüşte bir dev meyve vardır; kazandırınca
    /// büyüyebilir, ikiye ikiden beşe beşe çıkar; her büyüme bir dönüş ekler.
    /// </summary>
    public sealed class GiantSlot : LineSlot
    {
        const double ScatterReel = .1, WildCell = .012;
        public double BigChance = .16;
        public int Spins = 9, GrowSpins = 1;
        static readonly double[] BigSizes = { 70, 24, 6 };
        static readonly Odds sizes = new Odds(BigSizes);

        public GiantSlot() { Rows = 5; }

        void Lay(int[] grid, int size, Luck luck, out int corner)
        {
            int c0 = luck.Next(Reels - size + 1), row0 = luck.Next(Rows - size + 1), s = odds.Pick(luck);
            corner = At(c0, row0);
            for (int c = 0; c < size; c++) for (int row = 0; row < size; row++) grid[At(c0 + c, row0 + row)] = s;
        }

        void Wilds(int[] grid, Luck luck) { for (int at = Rows; at < grid.Length; at++) if (grid[at] != Scatter && luck.Chance(WildCell)) grid[at] = Wild; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            int size, corner;
            do
            {
                size = 0;
                corner = -1;
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                Wilds(grid, luck);
                if (scatters == 0 && luck.Chance(BigChance)) { size = 2 + sizes.Pick(luck); Lay(grid, size, luck, out corner); }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            shot.Block = corner;
            shot.Size = size;
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - ScatterNeed), size = super ? 3 : 2;
            var grid = new int[Cells];
            var gone = new bool[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                Wilds(grid, luck);
                Lay(grid, size, luck, out int corner);
                var shot = Shot(r, spin, grid);
                shot.Block = corner;
                shot.Size = size;
                Array.Clear(gone, 0, gone.Length);
                long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet, gone: gone);
                bool hit = false;
                for (int c = 0; c < size && !hit; c++) for (int row = 0; row < size; row++) hit |= gone[corner + c * Rows + row];
                spin.Meter = size;
                if (hit && size < Rows && luck.Chance(Echo(super, 0))) { size++; spin.Added = GrowSpins; total += GrowSpins; }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Yapışkan İkili: kazanan simgeler yerine yapışır, ötekiler bedelsiz yeniden döner. Yeni eşleşme geldikçe sürer ve çarpan bir artar;
    /// kazanç, zincir bitince son tahtadan bir kez ödenir. Bedava dönüşte çarpan sıfırlanmaz.
    /// </summary>
    public sealed class StickSlot : LineSlot
    {
        const double ScatterReel = .1, WildCell = .014;
        public int Spins = 10, SuperStart = 6, TopFactor = 50;

        public StickSlot() { Rows = 4; }

        long Chain(SlotRound r, SlotSpin spin, Luck luck, double echo, int scatters, bool silent, ref int factor)
        {
            var grid = new int[Cells];
            var gone = new bool[Cells];
            var held = new bool[Cells];
            void Roll(int at) => grid[at] = at >= Rows && luck.Chance(WildCell) ? Wild : at >= Rows && luck.Chance(echo) ? Beside(at) : odds.Pick(luck);
            int Beside(int at) { int s = grid[(at / Rows - 1) * Rows + luck.Next(Rows)]; return s >= 0 && s < Regular ? s : odds.Pick(luck); }
            do
            {
                for (int at = 0; at < grid.Length; at++) Roll(at);
                if (scatters > 0) Scatters(grid, scatters, luck);
                else for (int c = 0, seen = 0; c < Reels && seen < ScatterNeed - 1; c++) if (luck.Chance(ScatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            long pay = Score(grid, null, shot.Wins, r.Quiet, gone: gone);
            shot.Factor = factor;
            int stuck = Count(gone);
            while (pay > 0 && stuck < Cells)
            {
                Array.Copy(gone, held, gone.Length);
                for (int at = 0; at < grid.Length; at++) if (!held[at] && grid[at] != Scatter) Roll(at);
                Array.Clear(gone, 0, gone.Length);
                shot = Shot(r, spin, grid);
                shot.Move = FrameMove.Refill;
                long next = Score(grid, null, shot.Wins, r.Quiet, gone: gone);
                for (int at = 0; at < held.Length; at++) gone[at] |= held[at];
                int now = Count(gone);
                bool more = now > stuck;
                if (more) factor = Math.Min(TopFactor, factor + 1);
                shot.Factor = factor;
                pay = next;
                stuck = now;
                if (!more) break;
            }
            // Zincirin kazancı son karededir.
            return shot.Pay = pay * factor;
        }

        static int Count(bool[] a) { int n = 0; foreach (bool b in a) if (b) n++; return n; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            int factor = 1;
            r.Close(spin, Chain(r, spin, luck, Knob[0], scatters, silent, ref factor));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - ScatterNeed), factor = super ? SuperStart : 1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.02);
                long pay = Chain(r, spin, luck, Echo(super, 0), more ? ScatterNeed : 0, false, ref factor);
                if (more) { spin.Added = Spins / 2; total += spin.Added; }
                spin.Meter = factor;
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }
}
