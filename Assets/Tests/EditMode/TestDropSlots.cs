using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Mobile;

namespace Okey.Tests
{
    // Merdivenli, sürprizli, büyüyen, dokunan ve yapışan oyunlar (58–63). Getirileri ve tutarlılıkları TestMobile bütün oyunlarla ölçer.
    public class TestDropSlots
    {
        static IEnumerable<(SlotRound round, SlotSpin spin)> Spins(SlotGame g, BuyKind buy, int rounds, int seed = 77)
        {
            var luck = new Luck((ulong)seed);
            for (int n = 0; n < rounds; n++) { var r = g.Play(luck, buy); foreach (var s in r.Spins) yield return (r, s); }
        }

        static bool IsFree(SlotRound r, SlotSpin s) => s != r.Spins[0];

        [Test]
        public void EveryWinClimbsOneStep()
        {
            var g = (LadderSlot)SlotLibrary.Create(58);
            int top = 0;
            foreach (var buy in new[] { BuyKind.None, BuyKind.Free, BuyKind.Super })
                foreach (var (round, spin) in Spins(g, buy, buy == BuyKind.None ? 4000 : 200))
                {
                    var steps = !IsFree(round, spin) ? LadderSlot.Steps : buy == BuyKind.Super ? LadderSlot.SuperSteps : LadderSlot.FreeSteps;
                    for (int i = 0; i < spin.Frames.Count; i++)
                    {
                        var f = spin.Frames[i];
                        Assert.That(f.Meter, Is.EqualTo(Math.Min(i, 3)), "her kazanç bir basamak çıkarır");
                        Assert.That(f.Wins.Count > 0, Is.EqualTo(i < spin.Frames.Count - 1), "kazançsız kare zinciri bitirir");
                        if (f.Wins.Count == 0) continue;
                        Assert.That(f.Factor, Is.EqualTo(steps[f.Meter]));
                        Assert.That(f.Pay, Is.EqualTo(f.Wins.Sum(w => w.Pay) * f.Factor));
                        if (f.Meter == 3) top++;
                    }
                }
            Assert.That(top, Is.GreaterThan(20), "son basamağa çıkılabilir");
        }

        [Test]
        public void JewelSurprisesChangeTheBoardTheyShow()
        {
            var g = (JewelSlot)SlotLibrary.Create(59);
            var seen = new int[5];
            foreach (var (round, spin) in Spins(g, BuyKind.Free, 250))
            {
                int here = 0;
                for (int i = 0; i < spin.Frames.Count; i++)
                    foreach (var act in spin.Frames[i].Acts.Where(a => a.Kind == ActKind.Surprise))
                    {
                        here++;
                        seen[act.Value]++;
                        var f = spin.Frames[i];
                        Assert.That(i, Is.Positive, "sürpriz, küme kalmayan tahtadan sonra gelir");
                        var before = spin.Frames[i - 1];
                        Assert.That(before.Wins, Is.Empty);
                        if (act.Value == JewelSlot.Quake)
                        {
                            Assert.That(f.Wins.Single().Cells.Length, Is.EqualTo(f.Grid.Count(s => s != g.Scatter)), "çekiç bütün tahtayı süpürür");
                            continue;
                        }
                        foreach (int c in act.Cells) Assert.That(f.Grid[c], Is.EqualTo(act.Extra));
                        for (int c = 0; c < g.Cells; c++) if (!act.Cells.Contains(c)) Assert.That(f.Grid[c], Is.EqualTo(before.Grid[c]), "olayın dokunmadığı hücre değişmez");
                    }
                Assert.That(here, Is.LessThanOrEqualTo(1), "çevirmede en çok bir sürpriz olur");
            }
            Assert.That(seen.Min(), Is.GreaterThan(5), "beş sürprizin hepsi görülür: " + string.Join(" ", seen));
        }

        [Test]
        public void GoldFeverRaisesTheFactorEveryFortyStones([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (JewelSlot)SlotLibrary.Create(59);
            int fevers = 0;
            foreach (var round in Rounds(g, buy, 120))
            {
                int gems = 0, start = buy == BuyKind.Super ? g.SuperStart : 1;
                foreach (var spin in round.Spins.Skip(1))
                {
                    int factor = start + g.FeverPlus * (gems / g.FeverStep), was = gems;
                    foreach (var f in spin.Frames)
                    {
                        Assert.That(f.Meter, Is.EqualTo(gems));
                        if (f.Wins.Count == 0) continue;
                        Assert.That(f.Factor, Is.EqualTo(factor), "çarpan dönüş sırasında değişmez");
                        gems += f.Wins.SelectMany(w => w.Cells).Distinct().Count();
                    }
                    Assert.That(spin.Meter, Is.EqualTo(gems));
                    int filled = gems / g.FeverStep - was / g.FeverStep;
                    fevers += filled;
                    Assert.That(spin.Added, Is.LessThanOrEqualTo(filled));
                }
            }
            Assert.That(fevers, Is.GreaterThan(50));
        }

        static IEnumerable<SlotRound> Rounds(SlotGame g, BuyKind buy, int count, int seed = 91)
        {
            var luck = new Luck((ulong)seed);
            for (int n = 0; n < count; n++) yield return g.Play(luck, buy);
        }

        [Test]
        public void RabbitEatsAndGrows([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (RabbitSlot)SlotLibrary.Create(60);
            int biggest = 0;
            foreach (var round in Rounds(g, buy, 300))
            {
                int eaten = buy == BuyKind.Super ? RabbitSlot.GrowAt[0] : 0;
                foreach (var spin in round.Spins.Skip(1))
                {
                    var first = spin.Frames[0];
                    int size = RabbitSlot.Size(eaten), carrots = first.Grid.Count(s => s == g.Special);
                    Assert.That((first.Size, first.Meter), Is.EqualTo((size, eaten)));
                    for (int c = 0; c < size; c++) for (int r = 0; r < size; r++) Assert.That(first.Grid[first.Block + c * g.Rows + r], Is.EqualTo(g.Wild));
                    var last = spin.Frames[^1];
                    Assert.That(spin.Frames.Count, Is.EqualTo(carrots > 0 ? 2 : 1));
                    Assert.That(last.Grid, Has.None.EqualTo(g.Special), "havuç kalmaz");
                    if (carrots > 0)
                    {
                        var act = last.Acts.Single();
                        Assert.That((act.Kind, act.Value, act.Cells.Length), Is.EqualTo((ActKind.Munch, carrots, carrots)));
                        foreach (int c in act.Cells) Assert.That((first.Grid[c], last.Grid[c]), Is.EqualTo((g.Special, g.Wild)));
                    }
                    eaten += carrots;
                    Assert.That(spin.Meter, Is.EqualTo(eaten));
                    Assert.That(spin.Added, Is.EqualTo(g.GrowSpins * (RabbitSlot.Size(eaten) - size)), "her boy üç dönüş verir");
                    biggest = Math.Max(biggest, RabbitSlot.Size(eaten));
                }
            }
            Assert.That(biggest, Is.EqualTo(5), "tavşan beşe beşe büyüyebilir");
        }

        [Test]
        public void MainRabbitTurnsItsCarrotsToWilds()
        {
            var g = (RabbitSlot)SlotLibrary.Create(60);
            int fed = 0;
            foreach (var (_, spin) in Spins(g, BuyKind.None, 6000).Where(x => !IsFree(x.round, x.spin)))
            {
                var first = spin.Frames[0];
                bool eats = first.Grid.Contains(g.Wild) && first.Grid.Contains(g.Special);
                Assert.That(spin.Frames.Count, Is.EqualTo(eats ? 2 : 1), "tavşan yoksa havuç durur");
                if (!eats) continue;
                fed++;
                Assert.That(first.Grid[spin.Frames[1].Acts[0].Cell], Is.EqualTo(g.Wild), "yiyen, ekrandaki bir tavşandır");
            }
            Assert.That(fed, Is.GreaterThan(500));
        }

        [Test]
        public void TouchedCellsStayGoldAndTheirSumPays()
        {
            var g = (TouchSlot)SlotLibrary.Create(61);
            int most = 0;
            foreach (var round in Rounds(g, BuyKind.Super, 300))
            {
                var kept = new int[g.Cells];
                foreach (var spin in round.Spins.Skip(1))
                {
                    var last = spin.Frames[^1];
                    var touched = last.Acts.Where(a => a.Kind == ActKind.Touch).SelectMany(a => a.Cells).ToArray();
                    for (int c = 0; c < g.Cells; c++)
                    {
                        if (kept[c] > 0) Assert.That((last.Grid[c], last.Value[c]), Is.EqualTo((g.Wild, kept[c])), "altın joker sona kadar kalır");
                        if (kept[c] == 0 && last.Value[c] > 0 && spin != round.Spins[1]) Assert.That(touched, Does.Contain(c), "yeni altın yalnız dokunuşla gelir");
                        kept[c] = last.Value[c];
                    }
                    Assert.That(kept.Take(g.Rows).Sum(), Is.Zero, "ilk makaraya dokunulmaz");
                    Assert.That(kept.Max(), Is.InRange(1, 3));
                    Assert.That((last.Factor, spin.Meter), Is.EqualTo((kept.Sum(), kept.Sum())));
                    most = Math.Max(most, kept.Count(v => v > 0));
                }
            }
            Assert.That(most, Is.EqualTo(g.Most));
        }

        [Test]
        public void MainWildsAddTheirFactors()
        {
            var g = (TouchSlot)SlotLibrary.Create(61);
            int several = 0;
            foreach (var (_, spin) in Spins(g, BuyKind.None, 5000).Where(x => !IsFree(x.round, x.spin)))
            {
                var f = spin.Frames.Single();
                int sum = Enumerable.Range(0, g.Cells).Where(c => f.Grid[c] == g.Wild).Sum(c => f.Value[c]);
                Assert.That(f.Factor, Is.EqualTo(Math.Max(1, sum)));
                Assert.That(f.Pay, Is.EqualTo(f.Wins.Sum(w => w.Pay) * f.Factor));
                if (f.Grid.Count(s => s == g.Wild) > 1) several++;
            }
            Assert.That(several, Is.Positive);
        }

        [Test]
        public void GiantFruitIsOnePieceAndGrowsOnlyWhenItWins([Values(BuyKind.Free, BuyKind.Super)] BuyKind buy)
        {
            var g = (GiantSlot)SlotLibrary.Create(62);
            int biggest = 0;
            foreach (var round in Rounds(g, buy, 300))
            {
                int size = buy == BuyKind.Super ? 3 : 2;
                foreach (var spin in round.Spins.Skip(1))
                {
                    var f = spin.Frames.Single();
                    Assert.That((f.Size, spin.Meter), Is.EqualTo((size, size)));
                    var block = Enumerable.Range(0, size * size).Select(i => f.Block + i / size * g.Rows + i % size).ToArray();
                    Assert.That(block.Select(c => f.Grid[c]).Distinct().Count(), Is.EqualTo(1), "dev meyve tek simgedir");
                    Assert.That(f.Block % g.Rows + size, Is.LessThanOrEqualTo(g.Rows));
                    if (spin.Added > 0)
                    {
                        Assert.That(f.Wins.SelectMany(w => w.Cells).Intersect(block), Is.Not.Empty, "kazandırmayan meyve büyümez");
                        Assert.That(spin.Added, Is.EqualTo(g.GrowSpins));
                        size++;
                    }
                    biggest = Math.Max(biggest, size);
                }
            }
            Assert.That(biggest, Is.EqualTo(5));
        }

        [Test]
        public void MatchesStickAndTheChainPaysOnce()
        {
            var g = (StickSlot)SlotLibrary.Create(63);
            int longest = 0;
            foreach (var buy in new[] { BuyKind.None, BuyKind.Free, BuyKind.Super })
                foreach (var round in Rounds(g, buy, buy == BuyKind.None ? 4000 : 150))
                {
                    int factor = buy == BuyKind.Super ? g.SuperStart : 1;
                    foreach (var spin in round.Spins)
                    {
                        if (!IsFree(round, spin)) { Chain(spin, 1); continue; }
                        Assert.That(spin.Meter, Is.EqualTo(factor = Chain(spin, factor)), "bedava dönüşte çarpan sıfırlanmaz");
                    }
                }
            Assert.That(longest, Is.GreaterThanOrEqualTo(5));

            int Chain(SlotSpin spin, int factor)
            {
                var held = new HashSet<int>();
                longest = Math.Max(longest, spin.Frames.Count);
                for (int i = 0; i < spin.Frames.Count; i++)
                {
                    var f = spin.Frames[i];
                    if (i > 0)
                    {
                        Assert.That(f.Move, Is.EqualTo(FrameMove.Refill));
                        foreach (int c in held) Assert.That(f.Grid[c], Is.EqualTo(spin.Frames[i - 1].Grid[c]), "yapışan simge değişmez");
                    }
                    int before = held.Count;
                    foreach (int c in f.Wins.SelectMany(w => w.Cells)) held.Add(c);
                    if (i > 0 && held.Count > before) factor = Math.Min(g.TopFactor, factor + 1);
                    Assert.That(f.Factor, Is.EqualTo(factor));
                    bool last = i == spin.Frames.Count - 1;
                    Assert.That(f.Pay, Is.EqualTo(last ? f.Wins.Sum(w => w.Pay) * factor : 0), "zincir yalnız sonunda öder");
                    if (!last) Assert.That(f.Wins, Is.Not.Empty);
                    else if (i > 0) Assert.That(held.Count == before || held.Count == g.Cells, "yeni eşleşme gelmeyince biter");
                }
                return factor;
            }
        }
    }
}
