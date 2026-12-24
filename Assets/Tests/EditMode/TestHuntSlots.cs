using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Mobile;

namespace Okey.Tests
{
    // Kilitleyen, kayan, uzayan ve toplayan oyunlar (64–70). Getirileri ve tutarlılıkları TestMobile bütün oyunlarla ölçer.
    public class TestHuntSlots
    {
        static IEnumerable<SlotRound> Rounds(SlotGame g, BuyKind buy, int count, int seed = 64)
        {
            var luck = new Luck((ulong)seed);
            for (int n = 0; n < count; n++) yield return g.Play(luck, buy);
        }

        static int[] Cells(SlotFrame f, int symbol) => Enumerable.Range(0, f.Grid.Length).Where(i => f.Grid[i] == symbol).ToArray();

        [Test]
        public void TrainLoadsStayAndRefillTheLives([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (TrainSlot)SlotLibrary.Create(64);
            int riders = 0;
            foreach (var round in Rounds(g, buy, 400))
            {
                var spin = round.Spins.Skip(1).Single();
                Assert.That(spin.Frames[0].Meter, Is.EqualTo(TrainSlot.Lives));
                Assert.That(spin.Frames[0].Grid.Contains(TrainSlot.Conductor), Is.EqualTo(buy == BuyKind.Super));
                for (int i = 1; i < spin.Frames.Count - 1; i++)
                {
                    var a = spin.Frames[i - 1];
                    var b = spin.Frames[i];
                    for (int c = 0; c < g.Cells; c++) if (a.Grid[c] >= 0) Assert.That(b.Grid[c], Is.EqualTo(a.Grid[c]), "yük yerinden kalkmaz");
                    if (b.Acts.Count > 0)
                    {
                        riders++;
                        var value = (int[])a.Value.Clone();
                        foreach (var act in b.Acts)
                        {
                            if (act.Kind == ActKind.Boost) foreach (int c in act.Cells) value[c] += act.Value;
                            else if (act.Kind == ActKind.Shoot) foreach (int c in act.Cells) value[c] *= 2;
                            else { value[act.Cell] += act.Cells.Sum(c => value[c]); Assert.That(act.Value, Is.EqualTo(value[act.Cell])); }
                        }
                        Assert.That(b.Value, Is.EqualTo(value), "olaylar yeni değerleri verir");
                        continue;
                    }
                    int fresh = Enumerable.Range(0, g.Cells).Count(c => a.Grid[c] < 0 && b.Grid[c] >= 0);
                    Assert.That(b.Meter, Is.EqualTo(fresh > 0 ? TrainSlot.Lives : a.Meter - 1));
                }
                var last = spin.Frames[^1];
                bool full = last.Grid.All(s => s >= 0);
                Assert.That(spin.Prize, Is.EqualTo(full ? g.Full : 0));
                Assert.That(spin.Pay, Is.EqualTo((last.Value.Sum(v => (long)v) + spin.Prize) * 100));
                Assert.That(full || spin.Frames[^2].Meter == 0, "sefer haklar bitince ya da tren dolunca biter");
            }
            Assert.That(riders, Is.GreaterThan(100));
        }

        [Test]
        public void WeedsSlideOneRowAndOpenToOneSymbol([Values(BuyKind.None, BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (SharkSlot)SlotLibrary.Create(65);
            int opened = 0, gold = 0;
            foreach (var round in Rounds(g, buy, buy == BuyKind.None ? 6000 : 300))
            {
                var frames = round.Spins.SelectMany(s => s.Frames.Select(f => (s, f))).ToList();
                int factor = buy == BuyKind.Super ? 5 : 1;
                int[] before = null;
                foreach (var (spin, f) in frames)
                {
                    var weeds = Cells(f, g.Lock);
                    var act = f.Acts.SingleOrDefault(a => a.Kind == ActKind.Reveal);
                    if (act == null) { if (before != null && weeds.Length > 0 && spin.Free == (buy != BuyKind.None)) foreach (int c in before) if (c % g.Rows < g.Rows - 1) Assert.That(weeds, Has.Member(c + 1), "yosun bir sıra kayar"); before = weeds; continue; }
                    opened++;
                    Assert.That(act.Cells, Is.EqualTo(before), "bütün yosunlar birlikte açılır");
                    foreach (int c in act.Cells) Assert.That(f.Grid[c], Is.EqualTo(act.Value));
                    if (act.Value == g.Special) { gold++; Assert.That(act.Cells.All(c => f.Value[c] > 0), "altın köpekbalığının her karesi değer taşır"); }
                    if (spin.Free) { Assert.That(f.Factor, Is.EqualTo(factor), "her kayışta çarpan 1 artar"); factor++; }
                    Assert.That(f.Pay, Is.EqualTo(f.Wins.Sum(w => w.Pay) * Math.Max(1, f.Factor)));
                }
                if (buy != BuyKind.None) Assert.That(Cells(round.Spins[^1].Frames[^1], g.Lock), Is.Empty, "dalış yosun bitince biter");
            }
            Assert.That(opened, Is.GreaterThan(100));
            Assert.That(gold, Is.GreaterThan(5));
        }

        [Test]
        public void EveryCakeLengthensItsReel([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (CakeSlot)SlotLibrary.Create(66);
            int top = 0;
            foreach (var round in Rounds(g, buy, 300))
            {
                var heights = Enumerable.Repeat(buy == BuyKind.Super ? g.SuperRows : g.StartRows, g.Reels).ToArray();
                int factor = 1;
                foreach (var spin in round.Spins.Skip(1))
                {
                    Assert.That(spin.Frames[0].Heights, Is.EqualTo(heights), "makaranın boyu dönüşten dönüşe kalır");
                    var cakes = Cells(spin.Frames[0], g.Special);
                    int grown = 0;
                    foreach (int c in cakes) if (++heights[c / g.Rows] == g.Rows) { grown++; factor++; top++; }
                    var last = spin.Frames[^1];
                    Assert.That(spin.Frames.Count, Is.EqualTo(cakes.Length > 0 ? 2 : 1));
                    Assert.That(last.Heights, Is.EqualTo(heights));
                    Assert.That(last.Grid, Has.None.EqualTo(g.Special), "pasta yenir");
                    Assert.That((spin.Added, last.Factor), Is.EqualTo((3 * grown, factor)));
                    for (int c = 0; c < g.Cells; c++) Assert.That(last.Grid[c] >= 0, Is.EqualTo(c % g.Rows < heights[c / g.Rows]), "yalnız makaranın boyu kadar simge vardır");
                }
            }
            Assert.That(top, Is.GreaterThan(20), "makara sekiz sıraya uzayabilir");
        }

        [Test]
        public void SmokeBlowsWildsOnlyInTheMainGame()
        {
            var g = (CakeSlot)SlotLibrary.Create(66);
            int seen = 0;
            foreach (var spin in Rounds(g, BuyKind.None, 6000).Select(r => r.Spins[0]))
                foreach (var act in spin.Frames.SelectMany(f => f.Acts))
                {
                    seen++;
                    Assert.That((act.Kind, act.Cells.Length), Is.EqualTo((ActKind.Wilds, act.Value)));
                    foreach (int c in act.Cells) Assert.That(spin.Frames[^1].Grid[c], Is.EqualTo(g.Wild));
                }
            Assert.That(seen, Is.GreaterThan(40));
        }

        [Test]
        public void RainbowOpensEveryGoldenSquare([Values(BuyKind.None, BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (RaccoonSlot)SlotLibrary.Create(67);
            int opened = 0, pots = 0, clovers = 0;
            foreach (var round in Rounds(g, buy, buy == BuyKind.None ? 9000 : 250))
            {
                var kept = new HashSet<int>();
                foreach (var spin in round.Spins)
                {
                    var first = spin.Frames[0];
                    if (spin.Free) foreach (int c in kept) Assert.That(first.Spots[c], Is.EqualTo(1), "altın kare gökkuşağına kadar bekler");
                    bool rainbow = spin.Frames.Any(f => f.Grid.Contains(g.Special));
                    var opens = spin.Frames.Where(f => f.Acts.Any(a => a.Kind == ActKind.Open)).ToList();
                    if (!rainbow) Assert.That(opens, Is.Empty);
                    long bank = 0;
                    foreach (var f in opens)
                    {
                        opened++;
                        var gold = Enumerable.Range(0, g.Cells).Where(c => f.Spots[c] > 0).ToArray();
                        Assert.That(f.Acts[0].Cells, Is.EqualTo(gold), "bütün altın kareler açılır");
                        Assert.That(gold.All(c => f.Grid[c] is RaccoonSlot.Coin or RaccoonSlot.Clover or RaccoonSlot.Pot));
                        Assert.That(gold.Count(c => f.Grid[c] == RaccoonSlot.Pot), Is.LessThanOrEqualTo(1));
                        var value = (int[])f.Value.Clone();
                        foreach (var act in f.Acts.Where(a => a.Kind == ActKind.Clover)) { clovers++; foreach (int c in act.Cells) value[c] *= act.Value; }
                        bank += gold.Where(c => f.Grid[c] == RaccoonSlot.Coin).Sum(c => (long)value[c]);
                        var pot = f.Acts.SingleOrDefault(a => a.Kind == ActKind.Gather);
                        if (pot != null) { pots++; Assert.That(pot.Value, Is.EqualTo(bank), "çömlek açılan paraları toplar"); }
                    }
                    if (opens.Count > 0) Assert.That(spin.Frames[^1].Pay, Is.EqualTo(bank * 100));
                    kept = spin.Free && !(rainbow && buy != BuyKind.Super) ? Enumerable.Range(0, g.Cells).Where(c => spin.Frames[^1].Spots[c] > 0).ToHashSet() : new HashSet<int>();
                }
            }
            Assert.That(opened, Is.GreaterThan(60));
            if (buy != BuyKind.None) Assert.That(Math.Min(pots, clovers), Is.GreaterThan(5));
        }

        [Test]
        public void SnakeIsOneUnbrokenWildBody([Values(BuyKind.None, BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (SnakeSlot)SlotLibrary.Create(68);
            int longest = 0, seen = 0;
            foreach (var round in Rounds(g, buy, buy == BuyKind.None ? 9000 : 300))
            {
                int eaten = 0;
                int[] body = null;
                foreach (var spin in round.Spins)
                {
                    foreach (var f in spin.Frames)
                        foreach (var act in f.Acts)
                        {
                            seen++;
                            Assert.That(act.Cells.Distinct().Count(), Is.EqualTo(act.Cells.Length));
                            for (int k = 1; k < act.Cells.Length; k++)
                                Assert.That(Math.Abs(act.Cells[k] / g.Rows - act.Cells[k - 1] / g.Rows) + Math.Abs(act.Cells[k] % g.Rows - act.Cells[k - 1] % g.Rows), Is.EqualTo(1), "gövde kopmaz");
                            foreach (int c in act.Cells) Assert.That(f.Grid[c], Is.EqualTo(g.Wild));
                        }
                    if (!spin.Free) continue;
                    var from = spin.Frames[0].Acts.Single().Cells;
                    var to = spin.Frames[1].Acts.Single();
                    if (body != null) Assert.That(from, Is.EqualTo(body), "yılan bıraktığı yerden sürer");
                    Assert.That(to.Cells.Length, Is.EqualTo(from.Length + to.Extra), "yutulan her fare bir kare uzatır");
                    Assert.That(spin.Meter, Is.EqualTo(to.Cells.Length));
                    int was = eaten / 3;
                    eaten += to.Extra;
                    Assert.That(spin.Added, Is.LessThanOrEqualTo(eaten / 3 - was));
                    body = to.Cells;
                    longest = Math.Max(longest, body.Length);
                }
            }
            Assert.That(seen, Is.GreaterThan(50));
            if (buy != BuyKind.None) Assert.That(longest, Is.InRange(10, g.Longest));
        }

        [Test]
        public void ThreeBarsTurnAReelIntoAVault([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (BankSlot)SlotLibrary.Create(69);
            int most = 0;
            foreach (var round in Rounds(g, buy, 300))
            {
                int bars = buy == BuyKind.Super ? 2 * BankSlot.BarsPerVault : 0;
                foreach (var spin in round.Spins.Skip(1))
                {
                    var first = spin.Frames[0];
                    int vaults = Math.Min(5, bars / BankSlot.BarsPerVault), found = Cells(first, g.Special).Length;
                    Assert.That(first.Meter, Is.EqualTo(bars));
                    Assert.That(Enumerable.Range(0, g.Reels).Count(c => Enumerable.Range(0, g.Rows).All(r => first.Grid[c * g.Rows + r] == g.Lock)), Is.GreaterThanOrEqualTo(vaults), "kasaya dönen makara kasa kalır");
                    bars += found;
                    Assert.That(spin.Meter, Is.EqualTo(bars));
                    Assert.That(spin.Added, Is.EqualTo(2 * (Math.Min(5, bars / BankSlot.BarsPerVault) - vaults)));
                    var shut = Cells(first, g.Lock);
                    var act = spin.Frames[^1].Acts.SingleOrDefault(a => a.Kind == ActKind.Reveal);
                    Assert.That(act?.Cells ?? new int[0], Is.EqualTo(shut));
                    if (act != null) foreach (int c in shut) Assert.That(spin.Frames[^1].Grid[c], Is.EqualTo(act.Value), "bütün kasalardan aynı simge çıkar");
                    most = Math.Max(most, vaults);
                }
            }
            Assert.That(most, Is.EqualTo(5), "son makara dışında hepsi kasaya dönebilir");
        }

        [Test]
        public void BeesStayAndAFullHiveReleasesMore([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (HiveSlot)SlotLibrary.Create(70);
            int burst = 0;
            foreach (var round in Rounds(g, buy, 300))
            {
                var stay = new HashSet<int>();
                int bees = 0;
                foreach (var spin in round.Spins.Skip(1))
                {
                    var now = Cells(spin.Frames[0], g.Wild);
                    Assert.That(stay.IsSubsetOf(now), "konan arı yerinde kalır");
                    if (spin.Index == 1 && buy == BuyKind.Super) Assert.That(now.Length, Is.GreaterThanOrEqualTo(3));
                    Assert.That(spin.Meter, Is.GreaterThanOrEqualTo(bees));
                    bool full = spin.Meter / HiveSlot.HiveSize > bees / HiveSlot.HiveSize;
                    var swarm = spin.Frames.SelectMany(f => f.Acts).ToList();
                    if (!full && swarm.Count > 0) Assert.That(round.Spins.Take(round.Spins.IndexOf(spin)).Any(), "geciken kovan sonraki dönüşte açılır");
                    foreach (var act in swarm)
                    {
                        burst++;
                        Assert.That((act.Kind, act.Cells.Length), Is.EqualTo((ActKind.Wilds, act.Value)));
                        foreach (int c in act.Cells) { Assert.That(now, Has.No.Member(c)); Assert.That(spin.Frames[^1].Grid[c], Is.EqualTo(g.Wild)); }
                    }
                    stay = Cells(spin.Frames[^1], g.Wild).ToHashSet();
                    bees = spin.Meter;
                }
            }
            Assert.That(burst, Is.GreaterThan(30));
        }
    }
}
