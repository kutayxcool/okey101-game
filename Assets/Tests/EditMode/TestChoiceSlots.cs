using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Okey.Core.Mobile;

namespace Okey.Tests
{
    // Bedava dönüşü oyuncunun seçtiği oyunlar (52–57).
    public class TestChoiceSlots
    {
        // Oyunun numarası * 10 + paketin sırası.
        static readonly int[] packs = SlotLibrary.Ids.Where(id => SlotLibrary.Get(id).Choices > 1).SelectMany(id => Enumerable.Range(id * 10, SlotLibrary.Get(id).Choices)).ToArray();

        static IEnumerable<(SlotRound round, SlotSpin spin)> Bonus(SlotGame g, int choice, int rounds, BuyKind buy = BuyKind.Free)
        {
            var luck = new Luck(4242);
            for (int n = 0; n < rounds; n++) { var r = g.Play(luck, buy, false, choice); for (int i = 1; i < r.Spins.Count; i++) yield return (r, r.Spins[i]); }
        }

        [Test]
        public void EveryPackReturnsTheSameShare([ValueSource(nameof(packs))] int key)
        {
            int id = key / 10, pack = key % 10;
            double Mean(BuyKind buy, int each)
            {
                var sums = new double[12];
                Parallel.For(0, sums.Length, p =>
                {
                    var g = SlotLibrary.Create(id);
                    var luck = new Luck((ulong)(p + 1) * 7919);
                    for (int i = 0; i < each; i++) sums[p] += g.Play(luck, buy, true, pack).Pay;
                });
                return sums.Sum() / sums.Length / each / 100;
            }
            Assert.That(Mean(BuyKind.Free, 2500), Is.EqualTo(96.5).Within(12), "bedava dönüş");
            Assert.That(Mean(BuyKind.Super, 1200), Is.EqualTo(482.5).Within(48), "süper bedava dönüş");
        }

        [Test]
        public void ChoosingLaterGivesTheSameRound([ValueSource(nameof(packs))] int key)
        {
            int id = key / 10, pack = key % 10;
            var g = SlotLibrary.Get(id);
            var seeds = new Luck(5);
            for (int n = 0; n < 40; n++)
            {
                ulong seed = seeds.Seed();
                var buy = (BuyKind)(n % 4);
                var whole = g.Play(new Luck(seed), buy, false, pack);
                var luck = new Luck(seed);
                var split = g.Begin(luck, buy);
                Assert.That(split.Spins.Count, Is.EqualTo(1), "paket seçilmeden yalnız ilk dönüş bellidir");
                g.Finish(split, luck, pack);
                Assert.That((split.Pay, split.Spins.Count, split.FreeSpins), Is.EqualTo((whole.Pay, whole.Spins.Count, whole.FreeSpins)));
            }
        }

        // Bonusu gelen bir turun tohumu.
        static ulong Seed(int id, BuyKind buy = BuyKind.Free)
        {
            for (ulong s = 1; ; s++) { var r = SlotLibrary.Get(id).Play(new Luck(s), buy); if (r.Feature && !r.Capped && r.Pay >= 1000) return s; }
        }

        [Test]
        public void UnansweredChoiceIsPaidOnceAfterClosing()
        {
            var data = new WalletData { balance = 1000 };
            var w = new MobileWallet(data);
            w.NewDay(3);
            ulong seed = Seed(56);
            var round = SlotLibrary.Get(56).Play(new Luck(seed), BuyKind.Free);
            w.Hold(56, 10, BuyKind.Free, seed);
            long before = w.Cents;
            // Oyun kapandı, kayıt yeniden yüklendi.
            var again = new MobileWallet(data);
            Assert.That(again.Cents - before, Is.EqualTo(round.Prize(10)), "seçilmeyen bonus ilk paketle ödenir");
            Assert.That(again.Club.open.bet, Is.Zero);
            before = again.Cents;
            Assert.That(again.Settle(2), Is.Null, "aynı tur iki kez ödenmez");
            Assert.That(new MobileWallet(data).Cents, Is.EqualTo(before));
        }

        [Test]
        public void ChosenPackIsKeptInTheReplay()
        {
            foreach (int id in new[] { 52, 53, 54, 55, 56 })
            {
                var w = new MobileWallet(new WalletData());
                w.NewDay(3);
                w.Club.nights = 99;
                int pack = SlotLibrary.Get(id).Choices - 1;
                ulong seed = 1;
                while (SlotLibrary.Get(id).Play(new Luck(seed), BuyKind.Free, false, pack).Pay < 1000) seed++;
                w.Hold(id, 10, BuyKind.Free, seed);
                var round = w.Settle(pack);
                Assert.That(w.Club.replays.Count, Is.EqualTo(1), SlotLibrary.Get(id).Name);
                Assert.That(w.Club.replays[0].choice, Is.EqualTo(pack));
                var again = MobileWallet.Rebuild(w.Club.replays[0]);
                Assert.That((again.Pay, again.Spins.Count), Is.EqualTo((round.Pay, round.Spins.Count)));
            }
        }

        [Test]
        public void ManorHostsOpenOneAfterAnother()
        {
            var w = new MobileWallet(new WalletData());
            w.NewDay(3);
            int Open() => Enumerable.Range(0, 4).Count(k => w.PackOpen(53, k));
            Assert.That(Open(), Is.EqualTo(1), "Leydi hep açık");
            ulong seed = Seed(53);
            var seen = new List<int>();
            for (int n = 0; n < 6; n++)
            {
                w.Hold(53, 10, BuyKind.Free, seed);
                var r = w.Settle(3);
                Assert.That(r.Choice, Is.Zero, "kapalı ev sahibi istenirse Leydi gelir");
                seen.Add(Open());
            }
            Assert.That(seen, Is.EqualTo(new[] { 2, 2, 3, 3, 3, 4 }));
            w.Hold(53, 10, BuyKind.Free, seed);
            Assert.That(w.Settle(3).Choice, Is.EqualTo(3));
            Assert.That(w.PackOpen(53, 4), Is.False);
        }

        [Test]
        public void WestWildsStickAndTheTrainCollects()
        {
            var g = (WestSlot)SlotLibrary.Create(52);
            foreach (int mode in new[] { WestSlot.Saloon, WestSlot.Noon })
            {
                SlotRound at = null;
                int[] last = null;
                int raised = 0;
                foreach (var (round, spin) in Bonus(g, mode, 80, BuyKind.Super))
                {
                    var f = spin.Frames[0];
                    if (round == at) for (int i = 0; i < g.Cells; i++) { Assert.That(f.Value[i], Is.GreaterThanOrEqualTo(last[i]), "joker sona kadar kalır"); if (last[i] > 0 && f.Value[i] > last[i]) raised++; }
                    for (int i = 0; i < g.Cells; i++) if (f.Value[i] > 0) Assert.That(f.Grid[i], Is.EqualTo(g.Wild));
                    Assert.That(f.Value.Max(), Is.LessThanOrEqualTo(mode == WestSlot.Noon ? 3 : 1));
                    Assert.That(f.Factor, Is.EqualTo(mode == WestSlot.Saloon ? 2 : 1));
                    at = round;
                    last = f.Value;
                }
                Assert.That(raised > 0, Is.EqualTo(mode == WestSlot.Noon), "çarpanı yalnız düelloda büyür");
            }
            int meter = 1, total = 0;
            SlotRound was = null;
            foreach (var (round, spin) in Bonus(g, WestSlot.Train, 80))
            {
                if (round != was) { meter = 1; total = g.Spins; was = round; }
                int wilds = spin.Frames[0].Grid.Count(s => s == g.Wild);
                Assert.That(spin.Meter, Is.EqualTo(meter = Math.Min(16, meter + wilds)));
                Assert.That(spin.Added, Is.EqualTo(Math.Min(wilds, 40 - total)));
                total += spin.Added;
            }
        }

        [Test]
        public void WinnerOfTheClashSetsTheFactor()
        {
            var g = (ThroneSlot)SlotLibrary.Create(54);
            var won = new int[2, 2];
            for (int side = 0; side < 2; side++)
                foreach (var (_, spin) in Bonus(g, side, 150))
                    for (int n = 0; n < spin.Frames.Count; n++)
                        foreach (var act in spin.Frames[n].Acts)
                        {
                            if (act.Kind != ActKind.Duel) continue;
                            int c = act.Cell / g.Rows, factor = act.Extra == 1 ? act.Value % 1000 : act.Value / 1000;
                            won[side, act.Extra]++;
                            Assert.That(Enumerable.Range(c * g.Rows, g.Rows).Count(i => spin.Frames[0].Grid[i] == g.Special), Is.EqualTo(1), "makarada çarpışma simgesi görünür");
                            for (int row = 0; row < g.Rows; row++) Assert.That((spin.Frames[n].Grid[c * g.Rows + row], spin.Frames[n].Value[c * g.Rows + row]), Is.EqualTo((g.Wild, factor)));
                        }
            for (int side = 0; side < 2; side++) Assert.That(won[side, side], Is.GreaterThan(won[side, 1 - side] * 2), "seçilen taraf düelloların çoğunu kazanır");
        }

        [Test]
        public void PiggyPacksAreWorthTheSame()
        {
            var g = (PiggySlot)SlotLibrary.Create(56);
            Assert.That(g.PackSpins.Zip(g.PackFactors, (s, f) => s * f).Distinct().Count(), Is.EqualTo(1));
            for (int k = 0; k < g.Choices; k++)
                foreach (var (round, spin) in Bonus(g, k, 20))
                {
                    Assert.That(spin.Frames[0].Factor, Is.EqualTo(g.PackFactors[k]));
                    Assert.That(round.FreeSpins, Is.GreaterThanOrEqualTo(g.PackSpins[k]));
                }
        }

        [Test]
        public void WaysWildsCarryTheFactorsOfThePack()
        {
            foreach (int id in new[] { 55, 57 })
            {
                var g = (WaysSlot)SlotLibrary.Create(id);
                var came = new HashSet<int>();
                for (int k = 0; k < g.Choices; k++)
                    foreach (var (round, spin) in Bonus(g, k, 25))
                    {
                        came.Add(round.Choice);
                        Assert.That(round.Choice, Is.LessThan(g.WildSets.Length), "gizemli paketin yerine gerçek paket yazılır");
                        foreach (var f in spin.Frames)
                            for (int i = 0; i < g.Cells; i++)
                                if (f.Grid[i] == g.Wild) Assert.That(g.WildSets[round.Choice], Does.Contain(f.Value[i]));
                                else Assert.That(f.Value[i], Is.Zero);
                    }
                Assert.That(came.Count, Is.EqualTo(g.WildSets.Length));
            }
        }

        [Test]
        public void RhinosFillWholeReels()
        {
            var g = SlotLibrary.Create(57);
            var luck = new Luck(3);
            int full = 0, rounds = 3000;
            for (int n = 0; n < rounds; n++)
            {
                var f = g.Play(luck, BuyKind.None).Spins[0].Frames[0];
                for (int c = 0; c < g.Reels; c++)
                {
                    bool all = f.Heights[c] >= 5;
                    for (int row = 0; all && row < f.Heights[c]; row++) all = f.Grid[c * g.Rows + row] == 0;
                    if (all) full++;
                }
            }
            Assert.That(full, Is.GreaterThan(rounds / 50), "sürü sık görülür");
        }
    }
}
