using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>Beş makaralı, çizgili oyunların ortağı: çizgiler soldan başlar, jöker saçılım dışındakilerin yerine geçer.</summary>
    public abstract class LineSlot : SlotGame
    {
        public int[][] Lines;
        public int[][] Pays;                               // simge başına 2, 3, 4, 5 aynı (yüzde bir, toplam bahse göre)
        protected Odds odds;

        protected LineSlot() { Reels = 5; Rows = 3; ScatterNeed = 3; }

        public override void Tune() => odds = Odds.Tilted(Regular, Tilt);

        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .92 ? 3 : u < .995 ? 4 : 5; }

        public override IEnumerable<(string, int)> PayTable(int symbol)
        {
            for (int n = 5; n >= 2; n--) if (Pays[symbol][n - 2] > 0) yield return (n.ToString(), Pays[symbol][n - 2]);
        }

        /// <summary>
        /// Çizgilerin kazancı. value verilirse jökerlerin üstündeki çarpanlar çizgide toplanır. back, çizgileri sağdan okur;
        /// boydan boya tutan çizgi soldan zaten ödendiği için orada sayılmaz. gone verilirse kazanan hücreler orada işaretlenir.
        /// </summary>
        protected long Score(int[] grid, int[] value, List<SlotWin> wins, bool quiet, bool back = false, bool[] gone = null)
        {
            long total = 0;
            for (int l = 0; l < Lines.Length; l++)
            {
                var line = Lines[l];
                int symbol = -1, n = 0, factor = 0;
                for (; n < Reels; n++)
                {
                    int c = back ? Reels - 1 - n : n, at = c * Rows + line[c], s = grid[at];
                    if (s == Wild) { if (value != null && value[at] > 1) factor += value[at]; continue; }
                    if (s < 0 || s >= Regular) break;
                    if (symbol < 0) symbol = s;
                    else if (symbol != s) break;
                }
                if (n < 2 || back && n == Reels) continue;
                if (symbol < 0) symbol = 0;
                int pay = Pays[symbol][n - 2];
                if (pay == 0) continue;
                factor = Math.Max(1, factor);
                total += (long)pay * factor;
                if (gone != null) for (int i = 0; i < n; i++) { int c = back ? Reels - 1 - i : i; gone[c * Rows + line[c]] = true; }
                if (quiet) continue;
                var cells = new int[n];
                for (int i = 0; i < n; i++) { int c = back ? Reels - 1 - i : i; cells[i] = c * Rows + line[c]; }
                wins.Add(new SlotWin { Symbol = symbol, Count = n, Line = l, Pay = pay, Factor = factor, Cells = cells });
            }
            return total;
        }

        // echo: hücrenin soldaki makaradan bir simgeyi yineleme olasılığı; büyüdükçe çizgiler daha sık tutar.
        protected void Regulars(int[] grid, double echo, Luck luck)
        {
            for (int i = 0; i < grid.Length; i++)
                grid[i] = i >= Rows && luck.Chance(echo) ? grid[(i / Rows - 1) * Rows + luck.Next(Rows)] : odds.Pick(luck);
        }

        /// <summary>Izgarayı doldurur; özellik yoksa her makarada en çok bir, toplamda eşikten az saçılım çıkar.</summary>
        protected void Deal(int[] grid, double echo, Luck luck, int scatters, double scatterReel, int cap)
        {
            Regulars(grid, echo, luck);
            if (scatters > 0) { Scatters(grid, scatters, luck); return; }
            int seen = 0;
            for (int c = 0; c < Reels && seen < cap; c++)
                if (luck.Chance(scatterReel)) { grid[At(c, luck.Next(Rows))] = Scatter; seen++; }
        }
    }

    /// <summary>
    /// Kitap hem jöker hem saçılımdır. Bedava dönüşten önce kitap bir simge seçer; o simge yeterince makarada görülünce makaraları
    /// boydan boya kaplar ve bütün çizgilerden, bitişik olmasa da öder.
    /// </summary>
    public sealed class BookSlot : LineSlot
    {
        const double ScatterReel = .12;
        public int Spins = 10;
        public double[] ChoiceWeights, SuperChoice;
        Odds choice, superChoice;

        public override void Tune()
        {
            base.Tune();
            choice = new Odds(ChoiceWeights);
            superChoice = new Odds(SuperChoice);
        }

        public override int ScatterPay(int count) => count switch { 3 => 200, 4 => 2000, 5 => 20000, _ => 0 };

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            // Kitap jöker de olduğu için üç kitaplı dizilim çoğu kez öder; satın alınan dönüşte de bu kazanç verilir.
            Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            var shot = Shot(r, spin, grid);
            long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
            r.Close(spin, pay + ScatterPay(scatters));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            r.Chosen = (super ? superChoice : choice).Pick(luck);
            int total = Spins;
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 60 && luck.Chance(.018);
                Deal(grid, Knob[super ? 2 : 1], luck, more ? 3 : 0, ScatterReel, 2);
                var shot = Shot(r, spin, grid);
                long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                if (more) { pay += ScatterPay(3); spin.Added = Spins; total += Spins; }
                // Seçilen simge kaplar: kaç makarada varsa o kadarı, bütün çizgilerden öder.
                int reels = 0, mask = 0;
                for (int c = 0; c < Reels; c++)
                    for (int row = 0; row < Rows; row++) if (grid[At(c, row)] == r.Chosen) { reels++; mask |= 1 << c; break; }
                int each = reels >= 2 ? Pays[r.Chosen][reels - 2] : 0;
                if (each > 0)
                {
                    for (int c = 0; c < Reels; c++) if ((mask >> c & 1) != 0) for (int row = 0; row < Rows; row++) grid[At(c, row)] = r.Chosen;
                    var wide = Shot(r, spin, grid);
                    wide.Pay = (long)each * Lines.Length;
                    pay += wide.Pay;
                    if (!r.Quiet)
                    {
                        var cells = new List<int>();
                        for (int c = 0; c < Reels; c++) if ((mask >> c & 1) != 0) for (int row = 0; row < Rows; row++) cells.Add(At(c, row));
                        wide.Wins.Add(new SlotWin { Symbol = r.Chosen, Count = reels, Pay = wide.Pay, Cells = cells.ToArray() });
                    }
                }
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Balıklar para taşır. Bedava dönüşte gelen her balıkçı ekrandaki bütün balıkları toplar; her dördüncü balıkçı on dönüş daha
    /// verir ve ağın çarpanını büyütür. Cast verilen oyunda balık yokken gelen balıkçı ağını atıp balık çıkarabilir.
    /// </summary>
    public sealed class FishingSlot : LineSlot
    {
        const double ScatterReel = .1;
        public static readonly int[] LevelFactor = { 1, 2, 3, 10 };
        public const int LevelUp = 4;
        public double FishCell = .085, Cast;
        public int Spins = 10;
        public int[] Values;
        public double[] ValueWeights;
        Odds values;

        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); }

        void Swim(int[] grid, int[] value, Luck luck)
        {
            Array.Clear(value, 0, value.Length);
            for (int i = 0; i < grid.Length; i++)
                if (grid[i] != Scatter && luck.Chance(FishCell)) { grid[i] = Special; value[i] = Values[values.Pick(luck)]; }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do { Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); Swim(grid, value, luck); }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 5 * (r.Scatters - 3), level = super ? 1 : 0, caught = level * LevelUp;
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                Swim(grid, value, luck);
                int men = 0, sum = 0;
                for (int c = 0; c < Reels; c++)
                {
                    if (!luck.Chance(Knob[super ? 2 : 1])) continue;
                    int at = At(c, luck.Next(Rows));
                    grid[at] = Wild;
                    value[at] = 0;
                    men++;
                }
                foreach (int v in value) sum += v;
                var shot = Shot(r, spin, grid, value);
                if (men > 0 && sum == 0 && luck.Chance(Cast))
                {
                    for (int n = 2 + luck.Next(3); n > 0;)
                    {
                        int at = luck.Next(Cells);
                        if (grid[at] == Wild || value[at] > 0) continue;
                        grid[at] = Special;
                        sum += value[at] = Values[values.Pick(luck)];
                        n--;
                    }
                    shot = Shot(r, spin, grid, value);
                }
                long pay = shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                if (men > 0) pay += (long)men * sum * 100 * LevelFactor[level];
                spin.Collectors = men;
                spin.Factor = LevelFactor[level];
                caught += men;
                while (level < 3 && caught >= (level + 1) * LevelUp) { level++; spin.Added += Spins; }
                total += spin.Added;
                spin.Meter = caught;
                if (!r.Close(spin, pay)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>Orta üç makaradaki jöker kulübeler çizgiyi 2 ya da 3 ile çarpar, çarpanlar toplanır. Bedava dönüşte gelen kulübe sonuna kadar kalır.</summary>
    public sealed class KennelSlot : LineSlot
    {
        const double ScatterReel = .13;
        public double WildCell = .035, MoreChance;
        public int Spins = 12;
        public int[] Factors = { 2, 3 };
        public double[] FactorWeights = { 60, 40 };
        Odds factors;
        public override bool Sticky => true;
        public override void Tune() { base.Tune(); factors = new Odds(FactorWeights); }
        int Factor(Luck luck) => Factors[factors.Pick(luck)];

        void Kennels(int[] grid, int[] value, Luck luck, double chance)
        {
            for (int c = 1; c < 4; c++)
                for (int row = 0; row < Rows; row++)
                {
                    int at = At(c, row);
                    if (grid[at] != Scatter && luck.Chance(chance)) { grid[at] = Wild; value[at] = Factor(luck); }
                }
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do { Array.Clear(value, 0, value.Length); Deal(grid, Knob[0], luck, scatters, ScatterReel, 2); Kennels(grid, value, luck, WildCell); }
            while (silent && Score(grid, value, null, true) > 0);
            var shot = Shot(r, spin, grid, value);
            r.Close(spin, shot.Pay = Score(grid, value, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 4 * (r.Scatters - 3);
            var kept = new int[Cells];
            if (super) for (int c = 1; c < 4; c++) kept[At(c, luck.Next(Rows))] = Factor(luck);
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                Deal(grid, Knob[0], luck, 0, 0, 0);
                if (MoreChance > 0 && total < 24 && luck.Chance(MoreChance))
                {
                    // Jokerler orta makaralarda kalır; iki saçılım kenar makaralara düşer.
                    grid[At(0, luck.Next(Rows))] = grid[At(Reels - 1, luck.Next(Rows))] = Scatter;
                    spin.Added = 4;
                    total += 4;
                }
                for (int at = 0; at < grid.Length; at++) if (kept[at] > 0) grid[at] = Wild;
                for (int c = 1; c < 4; c++)
                    for (int row = 0; row < Rows; row++)
                    {
                        int at = At(c, row);
                        if (kept[at] == 0 && luck.Chance(Knob[super ? 2 : 1])) { grid[at] = Wild; kept[at] = Factor(luck); }
                    }
                var shot = Shot(r, spin, grid, kept);
                if (!r.Close(spin, shot.Pay = Score(grid, kept, shot.Wins, r.Quiet))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>Beşe beş ızgara. Düello simgesi makarasını boydan boya jöker yapar; kazanan kovboyun çarpanı o makaradan geçen çizgilere uygulanır.</summary>
    public sealed class DuelSlot : LineSlot
    {
        const double ScatterReel = .13;
        public double DuelReel = .012;
        public int Spins = 10;
        public int[] Values;
        public double[] ValueWeights;
        Odds values;

        public DuelSlot() { Rows = 5; }
        public override void Tune() { base.Tune(); values = new Odds(ValueWeights); }

        // Önce düello simgesi görünür, sonra makarayı kaplar; ödeme ikinci karededir.
        long Fight(SlotRound r, SlotSpin spin, int[] grid, int[] value, Luck luck, double chance, bool sure)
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
                int at = At(c, luck.Next(Rows));
                grid[at] = Special;
                value[at] = Values[values.Pick(luck)];
            }
            if (mask != 0)
            {
                Shot(r, spin, grid, value);
                for (int c = 0; c < Reels; c++)
                {
                    if ((mask >> c & 1) == 0) continue;
                    int v = 0;
                    for (int row = 0; row < Rows; row++) v = Math.Max(v, value[At(c, row)]);
                    for (int row = 0; row < Rows; row++) { grid[At(c, row)] = Wild; value[At(c, row)] = v; }
                }
            }
            var shot = Shot(r, spin, grid, value);
            return shot.Pay = Score(grid, value, shot.Wins, r.Quiet);
        }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var value = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            r.Close(spin, Fight(r, spin, grid, value, luck, silent ? 0 : DuelReel, false));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins + 2 * (r.Scatters - 3);
            var grid = new int[Cells];
            var value = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 40 && luck.Chance(.03);
                Deal(grid, Knob[0], luck, more ? 2 : 0, ScatterReel, 1);
                if (more) { spin.Added = 4; total += 4; }
                if (!r.Close(spin, Fight(r, spin, grid, value, luck, Knob[super ? 2 : 1], super))) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>Klasik meyve: beş makara, on çizgi, jöker yok. Üç yıldız on beş bedava dönüş verir; onlarda her kazanç üç, süperde on katına çıkar.</summary>
    public sealed class FruitSlot : LineSlot
    {
        const double ScatterReel = .12;
        public int Spins = 15, FreeFactor = 3, SuperFactor = 10;

        public override int ScatterPay(int count) => count switch { 3 => 200, 4 => 1000, 5 => 5000, _ => 0 };

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            do Deal(grid, Knob[0], luck, scatters, ScatterReel, 2);
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid);
            r.Close(spin, (shot.Pay = Score(grid, null, shot.Wins, r.Quiet)) + ScatterPay(scatters));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            int total = Spins;
            var grid = new int[Cells];
            for (int i = 1; i <= total; i++)
            {
                var spin = r.Open(true, i, total);
                bool more = total < 60 && luck.Chance(.015);
                Deal(grid, Knob[super ? 2 : 1], luck, more ? 3 : 0, ScatterReel, 2);
                if (more) { spin.Added = Spins; total += Spins; }
                var shot = Shot(r, spin, grid);
                spin.Factor = super ? SuperFactor : FreeFactor;
                shot.Pay = Score(grid, null, shot.Wins, r.Quiet);
                if (!r.Close(spin, shot.Pay * spin.Factor)) break;
            }
            r.FreeSpins = total;
        }
    }

    /// <summary>
    /// Altı ve daha çok altın küp makarayı kilitler: üç hak başlar, her yeni küp hakları tazeler. Haklar bitince küplerin
    /// üstündeki bütün değerler ödenir; tahta dolarsa büyük ikramiye eklenir. Boss verilen oyunda gelen ejder o an görünen bütün
    /// değerlerin toplamını taşır.
    /// </summary>
    public sealed class GoldSlot : LineSlot
    {
        public const int Respins = 3, TopBosses = 3;
        public double CoinCell = .055, BossChance;
        public int Grand = 1000, Boss = -1;
        public int[] Values, SuperValues;
        public double[] ValueWeights, SuperWeights;
        Odds values, superValues;

        public GoldSlot() { ScatterNeed = 6; }
        public override void Tune()
        {
            base.Tune();
            values = new Odds(ValueWeights);
            superValues = new Odds(SuperWeights);
        }

        public override bool Shows(int symbol, int value) => value > 0;
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .72 ? 6 : u < .93 ? 7 : u < .99 ? 8 : 9; }

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var coins = r.Carry = new int[Cells];
            bool super = r.Buy == BuyKind.Super;
            do
            {
                Array.Clear(coins, 0, coins.Length);
                int seen = 0;
                Regulars(grid, Knob[0], luck);
                for (int i = 0; i < grid.Length; i++)
                {
                    if (scatters == 0 && seen < ScatterNeed - 1 && luck.Chance(CoinCell)) { seen++; coins[i] = Coin(luck, false); grid[i] = Special; }
                }
                for (int n = 0; n < scatters;)
                {
                    int at = luck.Next(grid.Length);
                    if (coins[at] > 0) continue;
                    coins[at] = Coin(luck, super);
                    grid[at] = Special;
                    n++;
                }
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, coins);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        int Coin(Luck luck, bool super) => super ? SuperValues[superValues.Pick(luck)] : Values[values.Pick(luck)];

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            var grid = new int[Cells];
            var value = r.Carry;                           // tetikleyen küpler yerinde kalır
            int left = Respins, full = 0, played = 0, bosses = 0;
            for (int i = 0; i < grid.Length; i++) { grid[i] = value[i] > 0 ? Special : -1; if (value[i] > 0) full++; }
            SlotSpin spin = null;
            while (left > 0 && full < Cells)
            {
                spin = r.Open(true, left, Respins);
                played++;
                left--;
                for (int i = 0; i < grid.Length; i++)
                {
                    if (value[i] > 0 || !luck.Chance(Knob[super ? 2 : 1])) continue;
                    if (bosses < TopBosses && luck.Chance(BossChance))
                    {
                        bosses++;
                        grid[i] = Boss;
                    }
                    else
                    {
                        value[i] = Coin(luck, super);
                        grid[i] = Special;
                    }
                    full++;
                    left = Respins;
                }
                // Ejderler bu çevirmede gelen sikkeleri de sayar; ikinci ejder ilkinin topladığını da alır.
                for (int i = 0; i < grid.Length; i++)
                {
                    if (grid[i] != Boss || Boss < 0 || value[i] > 0) continue;
                    int sum = 0;
                    foreach (int v in value) sum += v;
                    value[i] = sum;
                }
                spin.Meter = left;
                Shot(r, spin, grid, value);
            }
            long total = 0;
            foreach (int v in value) total += v;
            if (full == Cells) { total += Grand; spin.Added = Grand; }
            r.FreeSpins = played;
            r.Close(spin, total * 100);
        }
    }
}
