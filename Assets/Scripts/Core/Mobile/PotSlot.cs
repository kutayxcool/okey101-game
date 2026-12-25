using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    /// <summary>
    /// Yonca küpleri biriktiren altın oyunu. Altı yonca makarayı kilitler; bedava çevirmelerde dört ayrı küp gelebilir: mor küp görünen
    /// bütün değerleri katlar, mavi küp hepsinin toplamını taşır, kırmızı küp gizli bir ödül açar, altın küp bu üçünden birine dönüşür.
    /// </summary>
    public sealed class PotSlot : LineSlot
    {
        public const int Respins = 3, Mini = 15, Minor = 30, Major = 100;
        public double CoinCell = .055, PotChance = .06;
        public int Grand = 3000, TopPots = 4;
        /// <summary>Küplerin simgeleri: mor (katlar), mavi (toplar), kırmızı (gizem), altın (dönüşür).</summary>
        public int Twice, Gather, Secret, Gold;
        public int[] Values, SuperValues;
        public double[] ValueWeights, SuperWeights;
        static readonly int[] factors = { 2, 3, 5 }, secrets = { 5, 10, Mini, Minor, 50, 75, Major };
        static readonly Odds rate = new Odds(74, 20, 6), kind = new Odds(36, 28, 28, 8), prize = new Odds(22, 22, 26, 16, 6, 4, 4);
        Odds values, superValues;

        public PotSlot() { ScatterNeed = 6; }
        public override void Tune()
        {
            base.Tune();
            values = new Odds(ValueWeights);
            superValues = new Odds(SuperWeights);
        }

        public override bool Shows(int symbol, int value) => value > 0;
        public bool Pot(int symbol) => symbol == Twice || symbol == Gather || symbol == Secret || symbol == Gold;
        protected override int FeatureScatters(Luck luck) { double u = luck.Unit(); return u < .72 ? 6 : u < .93 ? 7 : u < .99 ? 8 : 9; }
        int Coin(Luck luck, bool super) => super ? SuperValues[superValues.Pick(luck)] : Values[values.Pick(luck)];

        protected override void Main(SlotRound r, Luck luck, int scatters, bool silent)
        {
            var spin = r.Open(false);
            var grid = new int[Cells];
            var coins = r.Carry = new int[Cells];
            bool super = r.Buy == BuyKind.Super;
            do
            {
                Array.Clear(coins, 0, coins.Length);
                Regulars(grid, Knob[0], luck);
                int seen = 0;
                if (scatters == 0)
                    for (int i = 0; i < grid.Length && seen < ScatterNeed - 1; i++)
                        if (luck.Chance(CoinCell)) { grid[i] = Special; coins[i] = Coin(luck, false); seen++; }
                while (seen < scatters)
                {
                    int at = luck.Next(Cells);
                    if (coins[at] > 0) continue;
                    grid[at] = Special;
                    coins[at] = Coin(luck, super);
                    seen++;
                }
                for (int i = Rows; i < grid.Length; i++) if (coins[i] == 0 && luck.Chance(.02)) grid[i] = Wild;
            }
            while (silent && Score(grid, null, null, true) > 0);
            var shot = Shot(r, spin, grid, coins);
            r.Close(spin, shot.Pay = Score(grid, null, shot.Wins, r.Quiet));
        }

        protected override void Feature(SlotRound r, Luck luck, bool super)
        {
            var grid = new int[Cells];
            var value = r.Carry;
            int left = Respins, full = 0, played = 0, pots = 0;
            for (int i = 0; i < grid.Length; i++) { grid[i] = value[i] > 0 ? Special : -1; if (value[i] > 0) full++; }
            SlotSpin spin = null;
            var fresh = new List<int>();
            while (left > 0 && full < Cells)
            {
                spin = r.Open(true, left, Respins);
                played++;
                left--;
                fresh.Clear();
                for (int i = 0; i < grid.Length; i++)
                {
                    if (grid[i] >= 0 || !luck.Chance(Knob[super ? 2 : 1])) continue;
                    if (pots < TopPots && luck.Chance(PotChance))
                    {
                        pots++;
                        int k = kind.Pick(luck);
                        grid[i] = k == 0 ? Twice : k == 1 ? Gather : k == 2 ? Secret : Gold;
                        fresh.Add(i);
                    }
                    else { grid[i] = Special; value[i] = Coin(luck, super); }
                    full++;
                    left = Respins;
                }
                spin.Meter = left;
                Shot(r, spin, grid, value);
                foreach (int at in fresh)
                {
                    if (grid[at] == Gold)
                    {
                        // Altın küp önce ne olacağını gösterir.
                        int k = kind.Pick(luck);
                        grid[at] = k == 0 ? Twice : k == 1 || k == 3 ? Gather : Secret;
                        Shot(r, spin, grid, value).Act(ActKind.Turn, at, 0);
                    }
                    if (grid[at] == Secret)
                    {
                        value[at] = secrets[prize.Pick(luck)] * (super ? 2 : 1);
                        Shot(r, spin, grid, value).Act(ActKind.Reveal, at, value[at]);
                    }
                    else if (grid[at] == Gather)
                    {
                        int sum = 0;
                        foreach (int v in value) sum += v;
                        value[at] = sum;
                        Shot(r, spin, grid, value).Act(ActKind.Gather, at, sum);
                    }
                    else
                    {
                        // Mor küp görünen her değeri katlar, sonra kendisi en küçük değerle kalır.
                        int f = factors[rate.Pick(luck)];
                        for (int i = 0; i < value.Length; i++) value[i] *= f;
                        value[at] = f;
                        Shot(r, spin, grid, value).Act(ActKind.Multiply, at, f);
                    }
                }
            }
            long total = 0;
            foreach (int v in value) total += v;
            if (full == Cells) { total += Grand; spin.Added = Grand; }
            r.FreeSpins = played;
            r.Close(spin, total * 100);
        }
    }
}
