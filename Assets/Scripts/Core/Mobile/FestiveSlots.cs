using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Beşe beş ızgara. Makaraya düşen hediye açılıp en alta kadar jokere döner, hepsi hediyenin çarpanını taşır; ekrandaki her Kutup
    /// Yıldızı çarpanları ikiye katlar. Bedava dönüşte her makaranın çarpanı birikir ve bir daha geri dönmez.
    /// </summary>
    public sealed class GiftSlot : LineSlot
    {
        const double ScatterReel = .13;
        public const int TopFactor = 200;
        public double GiftReel = .022, StarReel = .05;
        public int Boost, Spins = 10, SuperStart = 5;      // Boost: yıldızın simgesi
        public int[] Values;
        public double[] ValueWeights;
        Odds values;

        public GiftSlot() { Rows = 5; }
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); }
        public override bool Shows(int symbol, int value) => (symbol == Wild || symbol == Special) && value > 1;

        long Unwrap(SlotRound r, SlotSpin spin, int[] grid, Luck luck, double chance, int[] reels)
        {
            var value = new int[Cells];
            int mask = 0, stars = 0;
            for (int c = 0; c < Reels; c++)
            {
                bool holy = false;
                for (int row = 0; row < Rows; row++) holy |= grid[At(c, row)] == Scatter;
                if (holy) continue;
                if (luck.Chance(chance))
                {
                    int at = At(c, luck.Next(Rows - 1));
                    grid[at] = Special;
                    value[at] = Values[values.Pick(luck)];
                    mask |= 1 << c;
                }
                else if (luck.Chance(StarReel)) { grid[At(c, luck.Next(Rows))] = Boost; stars++; }
            }
            if (mask == 0)
            {
                var plain = Shot(r, spin, grid, value);
                return plain.Pay = Score(grid, null, plain.Wins, r.Quiet);
            }
            Shot(r, spin, grid, value);
            if (stars > 0)
            {
                for (int i = 0; i < value.Length; i++) if (value[i] > 0) value[i] = Math.Min(TopFactor, value[i] << stars);
                var lit = Shot(r, spin, grid, value);
                if (!r.Quiet) for (int i = 0; i < grid.Length; i++) if (grid[i] == Boost) lit.Act(ActKind.Boost, i, 2);
            }
            for (int c = 0; c < Reels; c++)
            {
                if ((mask >> c & 1) == 0) continue;
                int from = 0;
                while (grid[At(c, from)] != Special) from++;
                int worth = value[At(c, from)];
                if (reels != null) worth = reels[c] = Math.Min(TopFactor, reels[c] + worth);
                for (int row = from; row < Rows; row++) { grid[At(c, row)] = Wild; value[At(c, row)] = worth; }
            }
            var shot = Shot(r, spin, grid, value);
            if (!r.Quiet)
                for (int c = 0; c < Reels; c++)
                {
                    if ((mask >> c & 1) == 0) continue;
                    var cells = new List<int>();
                    for (int row = 0; row < Rows; row++) if (grid[At(c, row)] == Wild) cells.Add(At(c, row));
                    shot.Act(ActKind.Expand, cells[0], value[cells[0]], cells.ToArray());
                }
            return shot.Pay = Score(grid, value, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            r.Close(spin, silent ? Still(r, spin, grid) : Unwrap(r, spin, grid, luck, GiftReel, null));
        }

        long Still(SlotRound r, SlotSpin spin, int[] grid) { Shot(r, spin, grid, new int[Cells]); return 0; }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            var reels = new int[Reels];
            if (super) for (int c = 0; c < Reels; c++) reels[c] = SuperStart;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 3; total += 3; }
                long pay = Unwrap(r, spin, grid, luck, Knob[super ? 2 : 1], reels);
                spin.Columns = r.Quiet ? null : (int[])reels.Clone();
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Beşe beş ızgara. Kapışma simgesi makarasını boydan boya joker yapar. Gladyatör kazanırsa makara onun yüksek çarpanını taşır;
    /// goril kazanırsa çarpanı düşüktür ama yumruğuyla ızgaraya jokerler saçar. Bedava dönüşte saçılan jokerler sonuna kadar kalır.
    /// </summary>
    public sealed class RivalSlot : LineSlot
    {
        const double ScatterReel = .13;
        public double DuelReel = .0045;
        public int Spins = 10, SuperWilds = 3;
        public int[] Values, ApeValues;
        public double[] ValueWeights, ApeWeights;
        static readonly Odds thrown = new Odds(34, 32, 22, 12);   // 2, 3, 4, 5 joker
        Odds values, apes;

        public RivalSlot() { Rows = 5; }
        public override bool Sticky => true;
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); apes = new Odds(ApeWeights); }
        public override bool Shows(int symbol, int value) => symbol == Wild && value > 1;

        long Fight(SlotRound r, SlotSpin spin, int[] grid, Luck luck, double chance, int[] kept)
        {
            var value = new int[Cells];
            if (kept != null) for (int i = 0; i < kept.Length; i++) if (kept[i] > 0) { grid[i] = Wild; value[i] = 1; }
            int mask = 0;
            for (int c = 0; c < Reels; c++)
            {
                if (!luck.Chance(chance)) continue;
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
                    int man = Values[values.Pick(luck)], ape = ApeValues[apes.Pick(luck)], at = At(c, 0);
                    bool beast = luck.Chance(.5);
                    for (int row = 0; row < Rows; row++) { grid[At(c, row)] = Wild; value[At(c, row)] = beast ? ape : man; }
                    var duel = Shot(r, spin, grid, value);
                    duel.Act(ActKind.Duel, at, man * 1000 + ape, null, beast ? 1 : 0);
                    if (!beast) continue;
                    var cells = new List<int>();
                    for (int n = 2 + thrown.Pick(luck), tries = 0; n > 0 && tries < 200; tries++)
                    {
                        int hit = luck.Next(Cells);
                        if (grid[hit] == Wild || grid[hit] == Scatter || grid[hit] == Special) continue;
                        grid[hit] = Wild;
                        value[hit] = 1;
                        if (kept != null) kept[hit] = 1;
                        cells.Add(hit);
                        n--;
                    }
                    Shot(r, spin, grid, value).Act(ActKind.Wilds, at, 0, cells.ToArray());
                }
            }
            var shot = mask == 0 || r.Quiet ? Shot(r, spin, grid, value) : spin.Frames[^1];
            return shot.Pay = Score(grid, value, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            r.Close(spin, Fight(r, spin, grid, luck, silent ? 0 : DuelReel, null));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            var kept = new int[Cells];
            if (super) for (int i = 0; i < SuperWilds; i++) kept[At(1 + i, luck.Next(Rows))] = 1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                if (!r.Close(spin, Fight(r, spin, grid, luck, Knob[super ? 2 : 1], kept))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Acı biberler para taşır, pinyata ekrandaki bütün biberleri toplar. Bedava dönüşte biberler ve joker biberler yerinde kalır:
    /// pinyata gelene kadar birikir, son dönüşte kalanların hepsi ödenir.
    /// </summary>
    public sealed class ChilliSlot : LineSlot
    {
        const double ScatterReel = .12;
        public double ChilliCell = .07, PinataReel = .012, WildCell = .02, FreeWild = .018, FreePinata = .17;
        public int Pinata, Spins = 10, SuperWilds = 2;
        public int[] Values, SuperValues;
        public double[] ValueWeights, SuperWeights;
        Odds values, superValues;

        public override bool Sticky => true;
        public override bool Stays(int symbol) => symbol == Wild || symbol == Special;
        public override bool Shows(int symbol, int value) => symbol == Special && value > 0;
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); superValues = new Odds(SuperWeights); }

        // Pinyata varsa bütün biberlerin toplamı onundur; aynı anda iki pinyata iki kez toplar.
        long Smash(SlotRound r, SlotSpin spin, int[] grid, int[] value, bool last)
        {
            int men = 0, sum = 0, at = -1;
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == Pinata) { men++; if (at < 0) at = i; }
                else if (grid[i] == Special) sum += value[i];
            }
            spin.Collectors = men;
            if (sum == 0 || men == 0 && !last) return 0;
            spin.Prize = sum * Math.Max(1, men);
            return spin.Prize * 100L;
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do
            {
                Array.Clear(value, 0, value.Length);
                Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
                for (int i = 0; i < grid.Length; i++)
                {
                    if (grid[i] == Scatter) continue;
                    if (i >= Rows && luck.Chance(WildCell)) grid[i] = Wild;
                    else if (luck.Chance(ChilliCell)) { grid[i] = Special; value[i] = Values[values.Pick(luck)]; }
                }
                int c = At(luck.Next(Reels), luck.Next(Rows));
                if (!silent && grid[c] != Scatter && luck.Chance(PinataReel * Reels)) { grid[c] = Pinata; value[c] = 0; }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
            r.Close(spin, shot.Pay + Smash(r, spin, grid, value, false));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            var kept = new int[Cells];                     // eksi: joker, artı: biberin değeri
            var value = new int[Cells];
            if (super) for (int i = 0; i < SuperWilds; i++) kept[At(1 + 2 * i, luck.Next(Rows))] = -1;
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                for (int at = 0; at < grid.Length; at++)
                {
                    if (kept[at] == 0)
                    {
                        if (at >= Rows && luck.Chance(FreeWild)) kept[at] = -1;
                        else if (luck.Chance(Knob[super ? 2 : 1])) kept[at] = super ? SuperValues[superValues.Pick(luck)] : Values[values.Pick(luck)];
                    }
                    if (kept[at] == 0) { value[at] = 0; continue; }
                    grid[at] = kept[at] < 0 ? Wild : Special;
                    value[at] = Math.Abs(kept[at]);
                }
                if (luck.Chance(FreePinata))
                {
                    int at = luck.Next(Cells), tries = 0;
                    while (kept[at] != 0 && ++tries < 60) at = luck.Next(Cells);
                    if (kept[at] == 0) { grid[at] = Pinata; value[at] = 0; }
                }
                bool more = total < 30 && luck.Chance(.04);
                if (more) { spin.Added = 3; total += 3; }
                var shot = Shot(r, spin, grid, value);
                shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                long prize = Smash(r, spin, grid, value, i == total);
                if (prize > 0) for (int at = 0; at < kept.Length; at++) if (kept[at] > 0) kept[at] = 0;
                if (!r.Close(spin, shot.Pay + prize)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Kırk çizgili eski usul meyve; yonca jokerdir ve üst üste gelir. Üç yıldız bedava dönüş verir, sonunda on iki kapalı kart açılır:
    /// aynı takımdan üç kart o takımın ikramiyesini kazandırır.
    /// </summary>
    public sealed class CloverSlot : LineSlot
    {
        const double ScatterReel = .1;
        public static readonly int[] Suits = { 15, 40, 120, 1000 };   // sinek, karo, kupa, maça: bahsin katı
        static readonly Odds suit = new Odds(48, 33, 17.5, 1.5), superSuit = new Odds(0, 10, 55, 35);
        public double CloverReel = .05;
        public int Spins = 10;

        public CloverSlot() { Rows = 4; }
        public override int ScatterPay(int count) => count switch { 3 => 200, 4 => 1000, 5 => 5000, _ => 0 };

        void Grow(int[] grid, Luck luck, double chance, int least)
        {
            for (int c = 1; c < Reels; c++)
            {
                if (!luck.Chance(chance)) continue;
                int tall = least + luck.Next(Rows + 1 - least), from = luck.Next(Rows - tall + 1);
                for (int i = 0; i < tall; i++) if (grid[At(c, from + i)] != Scatter) grid[At(c, from + i)] = Wild;
            }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do { Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); if (!silent) Grow(grid, luck, CloverReel, 1); }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            r.Close(spin, (shot.Pay = Score(grid, null, shot.Wins, r.Quiet)) + ScatterPay(scatters));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + r.Scatters - 3;
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 30 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 3; total += 3; }
                Grow(grid, luck, Knob[super ? 2 : 1], 2);
                var shot = Shot(r, spin, grid);
                shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                if (!r.Close(spin, shot.Pay)) { r.FreeSpins = total; return; }
            }
            r.FreeSpins = total;
            var last = r.Open(true, total, total);
            Shot(r, last, grid);
            int won = (super ? superSuit : suit).Pick(luck);
            last.Prize = Suits[won];
            last.Cards = Draw(won, luck);
            r.Close(last, last.Prize * 100L);
        }

        // Açılış sırası baştan bellidir: kazanan takım üçüncü kartını, ötekiler üçüncüyü bulmadan önce tamamlar.
        static int[] Draw(int won, Luck luck)
        {
            var list = new List<int> { won, won };
            for (int s = 0; s < 4; s++) if (s != won) for (int n = luck.Next(3); n > 0; n--) list.Add(s);
            var cards = list.ToArray();
            luck.Shuffle(cards);
            list = new List<int>(cards) { won };
            return list.ToArray();
        }
    }

    /// <summary>Joker zar düştüğü yerde yuvarlanır ve üstüne gelen sayı kadar komşu hücreyi jokere çevirir. Bedava dönüşte her çevirmede en az bir zar gelir.</summary>
    public sealed class RollingSlot : LineSlot
    {
        const double ScatterReel = .12;
        public double DiceReel = .018;
        public int Spins = 8;

        public override bool Shows(int symbol, int value) => false; // değer, zarın üstündeki sayıdır

        long Roll(SlotRound r, SlotSpin spin, int[] grid, Luck luck, double chance, int sure)
        {
            var value = new int[Cells];
            var dice = new List<int>();
            for (int n = 0; n < sure; n++)
            {
                int at = At(1 + luck.Next(3), luck.Next(Rows));
                if (grid[at] != Scatter && !dice.Contains(at)) dice.Add(at);
            }
            for (int c = 1; c < Reels - 1; c++)
            {
                int at = At(c, luck.Next(Rows));
                if (luck.Chance(chance) && grid[at] != Scatter && !dice.Contains(at)) dice.Add(at);
            }
            foreach (int at in dice) { grid[at] = Wild; value[at] = 1 + luck.Next(6); }
            var shot = Shot(r, spin, grid, value);
            foreach (int at in dice)
            {
                // Zarın çevresindeki sekiz hücreden, üstündeki sayı kadarı joker olur.
                int c = at / Rows, row = at % Rows, n = 0;
                var near = new int[8];
                for (int dc = -1; dc <= 1; dc++)
                    for (int dr = -1; dr <= 1; dr++)
                        if ((dc != 0 || dr != 0) && c + dc >= 0 && c + dc < Reels && row + dr >= 0 && row + dr < Rows) near[n++] = At(c + dc, row + dr);
                Array.Resize(ref near, n);
                luck.Shuffle(near);
                var cells = new List<int>();
                foreach (int to in near)
                    if (cells.Count < value[at] && grid[to] != Wild && grid[to] != Scatter) { grid[to] = Wild; cells.Add(to); }
                shot = Shot(r, spin, grid, value);
                shot.Act(ActKind.Roll, at, value[at], cells.ToArray());
            }
            return shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            r.Close(spin, Roll(r, spin, grid, luck, silent ? 0 : DiceReel, 0));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 3; total += 3; }
                if (!r.Close(spin, Roll(r, spin, grid, luck, Knob[super ? 2 : 1], super ? 2 : 1))) break;
            }
            r.FreeSpins = total;
        }
    }
}
