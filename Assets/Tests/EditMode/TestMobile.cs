using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Okey.Core.Career;
using Okey.Core.Casino;
using Okey.Core.Mobile;

namespace Okey.Tests
{
    public class TestMobile
    {
        // Aynı sonucu bir çok tohumla paralel toplar.
        static double Mean(int parts, int each, Func<Luck, double> one) => Mean(parts, each, () => one);

        // Slotlar çevirme sırasında kendi sayaçlarını tutar: her iş parçacığı kendi oyununu kurar.
        static double Mean(int parts, int each, Func<Func<Luck, double>> make)
        {
            var sums = new double[parts];
            Parallel.For(0, parts, p =>
            {
                var one = make();
                var luck = new Luck((ulong)(p + 1) * 104729);
                double s = 0;
                for (int i = 0; i < each; i++) s += one(luck);
                sums[p] = s;
            });
            double total = 0;
            foreach (double s in sums) total += s;
            return total / parts / each;
        }

        // ---------- Slotlar ----------

        static readonly int[] slots = SlotLibrary.Ids;

        [Test]
        public void SlotsReturnTheirShare([ValueSource(nameof(slots))] int id)
        {
            double main = Mean(12, 60000, () => { var g = SlotLibrary.Create(id); return l => g.MeasureMain(l); }) / 100;
            double free = Mean(12, 3000, () => { var g = SlotLibrary.Create(id); return l => g.Play(l, BuyKind.Free, true).Pay; }) / 100;
            double super = Mean(12, 1200, () => { var g = SlotLibrary.Create(id); return l => g.Play(l, BuyKind.Super, true).Pay; }) / 100;
            Assert.That(main, Is.EqualTo(.724).Within(.06), "ana oyun");
            Assert.That(free, Is.EqualTo(96.5).Within(12), "bedava dönüş");
            Assert.That(super, Is.EqualTo(482.5).Within(45), "süper bedava dönüş");
            // Toplam geri ödeme: ana oyun + özelliğin payı.
            Assert.That(main + free * SlotGame.TriggerChance, Is.EqualTo(SlotGame.Return).Within(.08));
        }

        [Test]
        public void SlotRoundsAreConsistent([ValueSource(nameof(slots))] int id)
        {
            var g = SlotLibrary.Create(id);
            var luck = new Luck(77);
            for (int n = 0; n < 400; n++)
            {
                var buy = (BuyKind)(n % 4);
                var r = g.Play(luck, buy);
                long sum = 0;
                foreach (var spin in r.Spins)
                {
                    sum += spin.Pay;
                    Assert.That(spin.Pay, Is.GreaterThanOrEqualTo(0));
                    Assert.That(spin.Frames.Count, Is.GreaterThan(0));
                    foreach (var f in spin.Frames)
                    {
                        Assert.That(f.Grid.Length, Is.EqualTo(g.Cells));
                        foreach (int s in f.Grid) Assert.That(s, Is.InRange(-1, g.Symbols.Length - 1));
                        foreach (var w in f.Wins) foreach (int c in w.Cells) Assert.That(c, Is.InRange(0, g.Cells - 1));
                    }
                }
                Assert.That(sum, Is.EqualTo(r.Pay), "dönüşlerin toplamı turun kazancıdır");
                Assert.That(r.Pay, Is.LessThanOrEqualTo(g.MaxWin * 100L));
                if (buy >= BuyKind.Free) Assert.That(r.Feature, Is.True);
                if (r.Feature && !r.Capped) Assert.That(r.Spins.Count, Is.GreaterThan(1));
                // Özellik gelmeyen turda yeterli saçılım görünmez.
                int seen = 0, mark = g is GoldSlot or PotSlot ? g.Special : g.Scatter;
                foreach (int s in r.Spins[0].Frames[0].Grid) if (s == mark) seen++;
                Assert.That(seen >= g.ScatterNeed, Is.EqualTo(r.Feature), $"{g.Name}: {seen} saçılım");
            }
        }

        // Oyunun özel karelerini ve kurallarını yeterince uzun bir oyunda arar.
        static IEnumerable<(SlotRound round, SlotSpin spin)> Bonus(SlotGame g, int rounds, BuyKind buy = BuyKind.Free)
        {
            var luck = new Luck(4242);
            for (int n = 0; n < rounds; n++) { var r = g.Play(luck, buy); for (int i = 1; i < r.Spins.Count; i++) yield return (r, r.Spins[i]); }
        }

        [Test]
        public void GiantVikingPushesTheReel()
        {
            var g = SlotLibrary.Create(26);
            int pushed = 0;
            foreach (var (_, spin) in Bonus(g, 60))
            {
                int factor = spin.Frames[0].Factor;
                for (int i = 1; i < spin.Frames.Count; i++)
                {
                    Assert.That(spin.Frames[i].Move, Is.EqualTo(FrameMove.Nudge));
                    Assert.That(spin.Frames[i].Factor, Is.EqualTo(++factor), "her itiş çarpanı bir artırır");
                    pushed++;
                }
                var last = spin.Frames[^1];
                for (int c = 0; c < g.Reels; c++)
                {
                    int wild = 0;
                    for (int row = 0; row < g.Rows; row++) if (last.Grid[c * g.Rows + row] == g.Wild) { wild++; Assert.That(last.Value[c * g.Rows + row], Is.EqualTo(row + 1), "viking bütün görünür"); }
                    Assert.That(wild, Is.EqualTo(0).Or.EqualTo(g.Rows));
                }
            }
            Assert.That(pushed, Is.GreaterThan(50));
        }

        [Test]
        public void StarsHoldTheirReelsAndSpinAgain()
        {
            var g = SlotLibrary.Create(28);
            int again = 0;
            foreach (var (_, spin) in Bonus(g, 60))
                for (int i = 1; i < spin.Frames.Count; i++)
                {
                    var f = spin.Frames[i];
                    if (f.Move != FrameMove.Respin) continue;
                    again++;
                    for (int at = 0; at < g.Cells; at++) if (spin.Frames[i - 1].Value[at] > 0) Assert.That(f.Grid[at], Is.EqualTo(g.Wild), "açılan makara yerinde kalır");
                }
            Assert.That(again, Is.GreaterThan(30));
        }

        [Test]
        public void ThreeMapsOpenAChest()
        {
            var g = SlotLibrary.Create(25);
            int chests = 0;
            foreach (var (round, spin) in Bonus(g, 60))
            {
                int before = spin.Index == 1 ? 0 : round.Spins[spin.Index - 1].Meter, opened = spin.Meter / PirateSlot.MapNeed - before / PirateSlot.MapNeed;
                Assert.That(spin.Prize > 0, Is.EqualTo(opened > 0));
                if (!round.Capped) Assert.That(spin.Pay, Is.EqualTo(spin.Frames[0].Pay + spin.Prize * 100L));
                chests += opened;
            }
            Assert.That(chests, Is.GreaterThan(20));
        }

        [Test]
        public void LasersClearTheirLines()
        {
            var g = SlotLibrary.Create(29);
            int shots = 0;
            foreach (var (_, spin) in Bonus(g, 60))
                for (int i = 0; i < spin.Frames.Count; i++)
                {
                    var f = spin.Frames[i];
                    if (f.Move != FrameMove.Blast) continue;
                    shots++;
                    Assert.That(f.Wins.Count, Is.EqualTo(1));
                    Assert.That(f.Pay, Is.EqualTo(f.Wins[0].Pay * f.Factor));
                    foreach (int at in f.Wins[0].Cells) Assert.That(f.Grid[at], Is.Not.EqualTo(g.Scatter));
                    if (i > 0) Assert.That(f.Factor, Is.GreaterThan(spin.Frames[0].Move == FrameMove.Blast ? 0 : spin.Frames[0].Factor), "lazer çarpanı artırır");
                }
            Assert.That(shots, Is.GreaterThan(30));
        }

        [Test]
        public void DragonCarriesTheSumOfTheCoins()
        {
            var g = (GoldSlot)SlotLibrary.Create(30);
            int seen = 0;
            foreach (var (round, spin) in Bonus(g, 200))
            {
                var now = spin.Frames[0];
                int k = round.Spins.IndexOf(spin);
                var was = k == 1 ? null : round.Spins[k - 1].Frames[0];
                if (was == null) continue;
                // Ekranda görünen bütün değerlerin toplamı: aynı çevirmede gelen sikkeler dâhil, sonraki ejder hariç.
                bool Late(int at) => now.Grid[at] == g.Boss && was.Grid[at] != g.Boss;
                long sum = 0;
                for (int at = 0; at < g.Cells; at++) if (!Late(at)) sum += now.Value[at];
                for (int at = 0; at < g.Cells; at++)
                {
                    if (Late(at)) { seen++; Assert.That(now.Value[at], Is.EqualTo(sum)); sum += now.Value[at]; }
                    if (was.Value[at] > 0) Assert.That((now.Grid[at], now.Value[at]), Is.EqualTo((was.Grid[at], was.Value[at])), "gelen altın yerinden oynamaz");
                }
            }
            Assert.That(seen, Is.GreaterThan(10));
        }

        [Test]
        public void HerdMultipliersMultiplyEachWay()
        {
            // Bütün yolları tek tek sayıp oyunun toplamıyla karşılaştırır.
            var g = (HerdSlot)SlotLibrary.Create(27);
            int checkedRounds = 0;
            foreach (var (_, spin) in Bonus(g, 12))
            {
                var f = spin.Frames[0];
                if (f.Wins.Count == 0) continue;
                long total = 0;
                for (int s = 0; s < g.Regular; s++)
                {
                    long Walk(int c, long factor)
                    {
                        long sum = 0;
                        bool any = false;
                        if (c < g.Reels)
                            for (int row = 0; row < g.Rows; row++)
                            {
                                int at = c * g.Rows + row;
                                bool wild = f.Grid[at] == g.Wild;
                                if (f.Grid[at] != s && !wild) continue;
                                any = true;
                                sum += Walk(c + 1, wild ? factor * Math.Max(1, f.Value[at]) : factor);
                            }
                        return any ? sum : c >= 3 ? g.Pays[s][c - 3] * factor : 0;
                    }
                    bool starts = false;
                    for (int row = 0; row < g.Rows; row++) starts |= f.Grid[row] == s;
                    if (starts) total += Walk(0, 1);
                }
                Assert.That(f.Pay, Is.EqualTo(total));
                checkedRounds++;
            }
            Assert.That(checkedRounds, Is.GreaterThan(30));
        }

        // Olayı olan her kare, bir önceki kareyle birlikte.
        static IEnumerable<(SlotRound round, SlotSpin spin, SlotFrame was, SlotFrame now)> Acted(SlotGame g, int rounds, BuyKind buy = BuyKind.Free)
        {
            foreach (var (round, spin) in Bonus(g, rounds, buy))
                for (int i = 1; i < spin.Frames.Count; i++) if (spin.Frames[i].Acts.Count > 0) yield return (round, spin, spin.Frames[i - 1], spin.Frames[i]);
        }

        [Test]
        public void PotsWorkOnTheVisibleCoins()
        {
            var g = (PotSlot)SlotLibrary.Create(34);
            var seen = new HashSet<ActKind>();
            foreach (var (_, _, was, now) in Acted(g, 120))
            {
                var act = now.Acts[0];
                seen.Add(act.Kind);
                if (act.Kind == ActKind.Turn) { Assert.That(was.Grid[act.Cell], Is.EqualTo(g.Gold)); Assert.That(now.Grid[act.Cell], Is.Not.EqualTo(g.Gold)); }
                else if (act.Kind == ActKind.Gather) Assert.That(now.Value[act.Cell], Is.EqualTo(System.Linq.Enumerable.Sum(was.Value)), "mavi küp hepsinin toplamını taşır");
                for (int at = 0; at < g.Cells; at++)
                    if (at != act.Cell) Assert.That(now.Value[at], Is.EqualTo(was.Value[at] * (act.Kind == ActKind.Multiply ? act.Value : 1)), "mor küp ötekileri katlar, diğer küpler dokunmaz");
            }
            Assert.That(seen, Is.EquivalentTo(new[] { ActKind.Turn, ActKind.Gather, ActKind.Multiply, ActKind.Reveal }));
        }

        [Test]
        public void GiftsOpenDownToTheBottom()
        {
            var g = (GiftSlot)SlotLibrary.Create(35);
            int opened = 0;
            foreach (var (round, spin, _, now) in Acted(g, 60))
                foreach (var act in now.Acts)
                {
                    if (act.Kind != ActKind.Expand) continue;
                    opened++;
                    int reel = act.Cell / g.Rows, before = spin.Index == 1 ? 0 : round.Spins[spin.Index - 1].Columns[reel];
                    Assert.That(act.Cells[^1] % g.Rows, Is.EqualTo(g.Rows - 1), "joker en alta kadar iner");
                    foreach (int at in act.Cells) Assert.That((now.Grid[at], now.Value[at]), Is.EqualTo((g.Wild, act.Value)));
                    Assert.That(spin.Columns[reel], Is.EqualTo(act.Value));
                    Assert.That(act.Value, before < GiftSlot.TopFactor ? Is.GreaterThan(before) : Is.EqualTo(before), "makaranın çarpanı yalnız büyür");
                }
            Assert.That(opened, Is.GreaterThan(60));
        }

        [Test]
        public void ThrownWildsStayUntilTheEnd()
        {
            var g = (RivalSlot)SlotLibrary.Create(36);
            int man = 0, ape = 0;
            foreach (var (round, spin, _, now) in Acted(g, 200))
                foreach (var act in now.Acts)
                {
                    if (act.Kind == ActKind.Duel)
                    {
                        if (act.Extra == 1) ape++; else man++;
                        int won = act.Extra == 1 ? act.Value % 1000 : act.Value / 1000;
                        for (int row = 0; row < g.Rows; row++) Assert.That((now.Grid[act.Cell + row], now.Value[act.Cell + row]), Is.EqualTo((g.Wild, won)));
                    }
                    else if (act.Kind == ActKind.Wilds)
                    {
                        Assert.That(act.Cells.Length, Is.InRange(0, 5));
                        for (int k = spin.Index; k < round.Spins.Count; k++) foreach (int at in act.Cells) Assert.That(round.Spins[k].Frames[^1].Grid[at], Is.EqualTo(g.Wild), "gorilin jokeri yerinde kalır");
                    }
                }
            Assert.That(Math.Min(man, ape), Is.GreaterThan(15));
        }

        [Test]
        public void PinataCollectsEveryChilli()
        {
            var g = (ChilliSlot)SlotLibrary.Create(37);
            int hits = 0;
            foreach (var (round, spin) in Bonus(g, 80))
            {
                var f = spin.Frames[0];
                int sum = 0, men = 0;
                for (int at = 0; at < g.Cells; at++) if (f.Grid[at] == g.Special) sum += f.Value[at]; else if (f.Grid[at] == g.Pinata) men++;
                bool last = spin.Index == round.FreeSpins;
                Assert.That(spin.Prize, Is.EqualTo(men > 0 ? sum * men : last ? sum : 0));
                if (men > 0 && sum > 0) hits++;
                if (spin.Prize > 0 || last || round.Spins.Count == spin.Index + 1) continue;
                var next = round.Spins[spin.Index + 1].Frames[0];
                for (int at = 0; at < g.Cells; at++) if (f.Grid[at] == g.Special) Assert.That((next.Grid[at], next.Value[at]), Is.EqualTo((g.Special, f.Value[at])), "biber toplanana kadar yerinde kalır");
            }
            Assert.That(hits, Is.GreaterThan(60));
        }

        [Test]
        public void WheelSetsTheSpinsAndTheFactor()
        {
            var g = (WaysSlot)SlotLibrary.Create(38);
            var luck = new Luck(9);
            for (int n = 0; n < 60; n++)
            {
                bool super = n % 2 == 1;
                var r = g.Play(luck, super ? BuyKind.Super : BuyKind.Free);
                Assert.That(g.WheelSpins, Does.Contain(r.WheelSpins));
                Assert.That(r.WheelFactor, Is.GreaterThanOrEqualTo(super ? 10 : 2));
                if (!r.Capped) Assert.That(r.Spins.Count - 1, Is.GreaterThanOrEqualTo(r.WheelSpins));
                for (int i = 1; i < r.Spins.Count; i++) foreach (var f in r.Spins[i].Frames) Assert.That(f.Factor, Is.EqualTo(r.WheelFactor), "çarpan sona kadar değişmez");
            }
        }

        [Test]
        public void LidsOpenOneByOneAndStayOpen([Values(39, 41)] int id)
        {
            var g = SlotLibrary.Create(id);
            int opened = 0;
            foreach (var (round, spin) in Bonus(g, 60))
            {
                var last = spin.Index == 1 ? null : round.Spins[spin.Index - 1].Frames[^1];
                foreach (var f in spin.Frames)
                {
                    foreach (var act in f.Acts) if (act.Kind == ActKind.Open) { opened++; Assert.That((last.Grid[act.Cell], f.Grid[act.Cell]), Is.EqualTo((g.Lock, f.Grid[act.Cell]))); Assert.That(f.Grid[act.Cell], Is.Not.EqualTo(g.Lock)); }
                    int changed = 0;
                    for (int at = 0; at < g.Cells; at++)
                    {
                        if (f.Grid[at] == g.Lock) Assert.That(at % g.Rows, Is.EqualTo(0), "kapaklar yalnız en üst sırada");
                        if (last == null || (f.Grid[at] == g.Lock) == (last.Grid[at] == g.Lock)) continue;
                        Assert.That(f.Grid[at], Is.Not.EqualTo(g.Lock), "açılan kapak bedava dönüşte kapanmaz");
                        changed++;
                    }
                    Assert.That(changed, Is.LessThanOrEqualTo(1));
                    last = f;
                }
            }
            Assert.That(opened, Is.GreaterThan(60));
        }

        [Test]
        public void ThreeCardsOfASuitPayItsPrize([Values(40, 47)] int id)
        {
            var g = SlotLibrary.Create(id);
            var luck = new Luck(31);
            var won = new HashSet<int>();
            for (int n = 0; n < 200; n++)
            {
                var r = g.Play(luck, n % 2 == 0 ? BuyKind.Free : BuyKind.Super);
                if (r.Capped) continue;
                var last = r.Spins[^1];
                var count = new int[4];
                for (int i = 0; i < last.Cards.Length; i++)
                {
                    if (++count[last.Cards[i]] < 3) continue;
                    Assert.That(i, Is.EqualTo(last.Cards.Length - 1), "üçüncü eş kart oyunu bitirir");
                    Assert.That(last.Prize, Is.EqualTo(CloverSlot.Suits[last.Cards[i]]));
                    won.Add(last.Cards[i]);
                }
                Assert.That(last.Pay, Is.EqualTo(last.Prize * 100L));
            }
            Assert.That(won.Count, Is.EqualTo(4));
        }

        [Test]
        public void WinnersWaitWhileTheRestIsRenewed()
        {
            var g = SlotLibrary.Create(41);
            int grown = 0;
            foreach (var (_, spin) in Bonus(g, 60))
                for (int i = 1; i < spin.Frames.Count; i++)
                {
                    var (was, now) = (spin.Frames[i - 1], spin.Frames[i]);
                    Assert.That(now.Move, Is.EqualTo(FrameMove.Refill));
                    Assert.That(now.Factor, Is.GreaterThanOrEqualTo(was.Factor));
                    foreach (var w in was.Wins) foreach (int at in w.Cells) Assert.That(now.Grid[at], Is.EqualTo(was.Grid[at]), "kazanan yerinden oynamaz");
                    if (now.Pay > 0) grown++;
                }
            Assert.That(grown, Is.GreaterThan(40));
        }

        [Test]
        public void PortalsGrowAndMultiplyWhenTheyMeet()
        {
            var g = (PortalSlot)SlotLibrary.Create(42);
            int met = 0;
            foreach (var (_, _, was, now) in Acted(g, 80))
            {
                var value = (int[])was.Value.Clone();
                foreach (var act in now.Acts)
                {
                    int to = act.Cells[0];
                    if (act.Kind == ActKind.Wilds) { value[to] = 1; continue; }
                    int grown = Math.Min(PortalSlot.TopFactor, value[act.Cell] + 1);
                    Assert.That(Math.Max(Math.Abs(act.Cell / g.Rows - to / g.Rows), Math.Abs(act.Cell % g.Rows - to % g.Rows)), Is.EqualTo(1), "yan hücreye atlar");
                    if (act.Kind == ActKind.Merge) { met++; grown = Math.Min(PortalSlot.TopFactor, value[to] * grown); }
                    Assert.That(act.Value, Is.EqualTo(grown));
                    value[act.Cell] = 0;
                    value[to] = grown;
                }
                Array.Sort(value);
                var after = (int[])now.Value.Clone();
                Array.Sort(after);
                Assert.That(after, Is.EqualTo(value), "geçitler eksilmez, düşerken çarpanını korur");
            }
            Assert.That(met, Is.GreaterThan(5));
        }

        [Test]
        public void BookOpensItsPagesInOrder()
        {
            var g = SlotLibrary.Create(43);
            var pages = new int[TomeSlot.Pages.Length];
            foreach (var (_, spin) in Bonus(g, 200))
            {
                int page = 0, charge = 0;
                foreach (var f in spin.Frames)
                {
                    foreach (var act in f.Acts)
                    {
                        Assert.That((act.Kind, act.Value), Is.EqualTo((ActKind.Charge, page)));
                        Assert.That(charge, Is.GreaterThanOrEqualTo(TomeSlot.Pages[page]));
                        pages[page++]++;
                    }
                    var burst = new HashSet<int>();
                    foreach (var w in f.Wins) burst.UnionWith(w.Cells);
                    Assert.That(f.Meter, Is.EqualTo(charge += burst.Count), "patlayan her simge kitabı doldurur");
                }
            }
            foreach (int n in pages) Assert.That(n, Is.GreaterThan(0));
        }

        [Test]
        public void GunshotsAddUpToThePrize()
        {
            var g = (OutlawSlot)SlotLibrary.Create(44);
            var seen = new HashSet<ActKind>();
            foreach (var (_, spin, was, now) in Acted(g, 200))
            {
                var value = new int[g.Cells];
                int shots = 0;
                for (int at = 0; at < g.Cells; at++) if (was.Grid[at] == g.Special) shots += was.Value[at];
                foreach (var act in now.Acts)
                {
                    seen.Add(act.Kind);
                    shots += act.Extra - 1;
                    int at = act.Cells[0];
                    if (act.Kind == ActKind.Clover) for (int i = 0; i < value.Length; i++) value[i] *= act.Value;
                    else
                    {
                        if (act.Kind == ActKind.Gather) { Assert.That(act.Value, Is.EqualTo(System.Linq.Enumerable.Sum(value)), "kese hepsini toplar"); Array.Clear(value, 0, value.Length); }
                        value[at] = act.Value;
                    }
                }
                Assert.That(now.Value, Is.EqualTo(value));
                Assert.That(spin.Prize, Is.EqualTo(System.Linq.Enumerable.Sum(value)));
                Assert.That(shots, Is.EqualTo(0), "her kurşun bir simge vurur");
            }
            Assert.That(seen.Count, Is.EqualTo(3));
        }

        [Test]
        public void DiceTurnAsManyCellsAsTheyShow()
        {
            var g = SlotLibrary.Create(45);
            int rolls = 0;
            foreach (var (_, _, was, now) in Acted(g, 60))
            {
                var act = now.Acts[0];
                rolls++;
                Assert.That(act.Value, Is.EqualTo(was.Value[act.Cell]));
                Assert.That(act.Cells.Length, Is.LessThanOrEqualTo(act.Value));
                int free = 0;
                for (int at = 0; at < g.Cells; at++)
                {
                    bool near = at != act.Cell && Math.Abs(at / g.Rows - act.Cell / g.Rows) <= 1 && Math.Abs(at % g.Rows - act.Cell % g.Rows) <= 1;
                    if (near && was.Grid[at] != g.Wild && was.Grid[at] != g.Scatter) free++;
                    Assert.That(now.Grid[at], Is.EqualTo(Array.IndexOf(act.Cells, at) >= 0 ? g.Wild : was.Grid[at]));
                    if (Array.IndexOf(act.Cells, at) >= 0) Assert.That(near, Is.True, "yalnız komşular joker olur");
                }
                Assert.That(act.Cells.Length, Is.EqualTo(Math.Min(act.Value, free)));
            }
            Assert.That(rolls, Is.GreaterThan(300));
        }

        [Test]
        public void MoonsStayAndTheirSumIsPaid()
        {
            var g = (WolfSlot)SlotLibrary.Create(46);
            var luck = new Luck(5150);
            int howls = 0, refilled = 0;
            for (int n = 0; n < 6000; n++)
            {
                var spin = g.Play(luck).Spins[0];
                int first = 0;
                foreach (int s in spin.Frames[0].Grid) if (s == g.Special) first++;
                Assert.That(first >= WolfSlot.MoonNeed, Is.EqualTo(spin.Frames.Count > 1), "altı ay turu başlatır, daha azı başlatmaz");
                if (spin.Frames.Count == 1) continue;
                howls++;
                long sum = 0;
                int left = WolfSlot.Respins;
                for (int k = 1; k < spin.Frames.Count; k++)
                {
                    var (was, now) = (spin.Frames[k - 1], spin.Frames[k]);
                    int fresh = 0;
                    for (int i = 0; i < g.Cells; i++)
                    {
                        if (was.Value[i] > 0) Assert.That((now.Grid[i], now.Value[i]), Is.EqualTo((g.Special, was.Value[i])), "ay yerinden oynamaz");
                        else if (now.Value[i] > 0) fresh++;
                    }
                    if (k == spin.Frames.Count - 1) { foreach (int v in now.Value) sum += v; Assert.That(fresh, Is.Zero); break; }
                    Assert.That(now.Move, Is.EqualTo(FrameMove.Respin));
                    Assert.That(now.Meter, Is.EqualTo(fresh > 0 ? WolfSlot.Respins : left - 1), "yeni ay hakları tazeler");
                    if (fresh > 0) refilled++;
                    left = now.Meter;
                }
                Assert.That(spin.Frames[^1].Pay, Is.EqualTo((sum + spin.Prize) * 100));
            }
            Assert.That(howls, Is.GreaterThan(15));
            Assert.That(refilled, Is.GreaterThan(10));
        }

        [Test]
        public void GiantSymbolCoversTheMiddleAndWolvesRaiseTheFactor()
        {
            var g = (WolfSlot)SlotLibrary.Create(46);
            var luck = new Luck(616);
            int wolves = 0, moons = 0;
            for (int n = 0; n < 200; n++)
            {
                bool super = n % 2 == 1;
                var r = g.Play(luck, super ? BuyKind.Super : BuyKind.Free);
                int factor = super ? g.SuperStart : 1;
                for (int i = 1; i < r.Spins.Count; i++)
                {
                    var spin = r.Spins[i];
                    var f = spin.Frames[0];
                    int giant = f.Meter - 1;
                    for (int c = 1; c < 4; c++) for (int row = 0; row < g.Rows; row++) Assert.That(f.Grid[c * g.Rows + row], Is.EqualTo(giant));
                    if (giant == g.Wild) { factor = Math.Min(g.TopFactor, factor + 1); wolves++; }
                    if (giant == g.Special) { moons++; Assert.That(spin.Frames.Count, Is.GreaterThan(2)); }
                    Assert.That(spin.Added, Is.EqualTo(giant == g.Scatter ? 3 : 0));
                    Assert.That((f.Factor, spin.Meter), Is.EqualTo((factor, factor)));
                }
            }
            Assert.That(wolves, Is.GreaterThan(100));
            Assert.That(moons, Is.GreaterThan(10));
        }

        [Test]
        public void SideReelMultipliesTheWin()
        {
            var g = (GemsSlot)SlotLibrary.Create(48);
            var luck = new Luck(808);
            int big = 0;
            for (int n = 0; n < 600; n++)
            {
                var buy = n % 3 == 0 ? BuyKind.Super : n % 3 == 1 ? BuyKind.Free : BuyKind.None;
                var r = g.Play(luck, buy);
                if (r.Capped) continue;
                int total = buy == BuyKind.Super ? g.SuperStart : 0;
                for (int i = 0; i < r.Spins.Count; i++)
                {
                    var (spin, f) = (r.Spins[i], r.Spins[i].Frames[0]);
                    for (int row = 0; row < g.Rows; row++) Assert.That(f.Grid[g.Side * g.Rows + row], Is.EqualTo(g.Special), "yandaki makarada yalnız çarpan durur");
                    int middle = f.Value[g.Side * g.Rows + 1];
                    if (i > 0) total = Math.Min(g.TopFactor, total + middle);
                    Assert.That(spin.Factor, Is.EqualTo(i == 0 ? middle : total));
                    Assert.That(spin.Pay, Is.EqualTo(f.Pay * spin.Factor));
                    if (f.Pay > 0 && spin.Factor > 4) big++;
                }
            }
            Assert.That(big, Is.GreaterThan(100));
        }

        [Test]
        public void SheriffStarsStayWithTheirFactor()
        {
            var g = (KennelSlot)SlotLibrary.Create(51);
            int added = 0;
            var seen = new HashSet<int>();
            SlotRound last = null;
            var kept = new Dictionary<int, int>();
            foreach (var (r, spin) in Bonus(g, 300, BuyKind.Super))
            {
                if (r != last) { last = r; kept.Clear(); }
                var f = spin.Frames[0];
                foreach (var (cell, factor) in kept) Assert.That((f.Grid[cell], f.Value[cell]), Is.EqualTo((g.Wild, factor)));
                int marks = 0;
                for (int i = 0; i < g.Cells; i++)
                {
                    if (f.Grid[i] == g.Scatter) marks++;
                    if (f.Grid[i] != g.Wild) continue;
                    Assert.That(i / g.Rows, Is.InRange(1, 3), "yıldız orta makaralara düşer");
                    kept[i] = f.Value[i];
                    seen.Add(f.Value[i]);
                }
                Assert.That(kept.Count, Is.GreaterThanOrEqualTo(3), "süperde üç yıldız hazırdır");
                Assert.That(marks, Is.EqualTo(spin.Added > 0 ? 2 : 0), "iki gün batımı dönüş ekler");
                if (spin.Added > 0) { added++; Assert.That(spin.Added, Is.EqualTo(4)); }
            }
            Assert.That(added, Is.GreaterThan(20));
            Assert.That(seen, Is.EquivalentTo(new[] { 2, 3, 5 }));
        }

        [Test]
        public void DoublingIsFairAndKeepsTheBooks()
        {
            var w = new MobileWallet(new WalletData { balance = 1000 });
            var luck = new Luck(2025);
            long cents = w.Cents;
            int won = 0;
            const int tries = 20000;
            for (int i = 0; i < tries; i++)
            {
                bool red = i % 2 == 0;
                w.Win(47, 135, 135);
                cents += 135;
                bool hit = w.Double(135, red, luck, out int card);
                Assert.That(card, Is.InRange(0, 51));
                Assert.That(hit, Is.EqualTo(MobileWallet.Red(card) == red));
                cents += hit ? 135 : -135;
                Assert.That(w.Cents, Is.EqualTo(cents), "bilen iki katını alır, bilemeyen kazancı verir");
                if (hit) won++;
            }
            Assert.That(won / (double)tries, Is.EqualTo(.5).Within(.015));
            Assert.That(w.Data.wagered, Is.Zero, "katlama oynama tutarına sayılmaz");
            var poor = new MobileWallet(new WalletData { balance = 1 });
            Assert.That(poor.Double(500, true, luck, out int none), Is.False);
            Assert.That((none, poor.Cents), Is.EqualTo((-1, 100L)), "parası yetmeyenin hesabı değişmez");
        }

        [Test]
        public void SlotCostsFollowTheBet()
        {
            Assert.That(SlotGame.Cost(BuyKind.None, 100), Is.EqualTo(10000), "bedel sent olarak");
            Assert.That(SlotGame.Cost(BuyKind.Ante, 1), Is.EqualTo(125), "bir dolarda da yüzde yirmi beş");
            Assert.That(SlotGame.Cost(BuyKind.Free, 200), Is.EqualTo(2000000));
            Assert.That(SlotGame.Cost(BuyKind.Super, 50000), Is.EqualTo(2500000000));
        }

        /// <summary>En küçük bahiste de pay aynıdır: küsurat ne yutulur ne de fazladan verilir.</summary>
        [Test]
        public void OneDollarPaysTheSameShare()
        {
            Assert.That(SlotGame.MinBet, Is.EqualTo(1));
            var g = SlotLibrary.Create(0);
            var luck = new Luck(77);
            var w = new MobileWallet(new WalletData { balance = 5000 });
            long expected = w.Cents;
            int small = 0;
            for (int i = 0; i < 3000; i++)
            {
                var r = g.Play(luck, BuyKind.None, true);
                Assert.That(r.Prize(1) * 1000, Is.EqualTo(r.Prize(1000)));
                Assert.That(w.Bet(0, SlotGame.Cost(BuyKind.None, 1), 1), Is.True);
                w.Win(0, r.Prize(1), (int)r.Pay);
                expected += r.Pay - 100;
                Assert.That(w.Cents, Is.EqualTo(expected));
                Assert.That(w.Data.cents, Is.InRange(0, 99));
                if (r.Pay % 100 != 0) small++;
            }
            Assert.That(small, Is.GreaterThan(100), "küsuratlı kazançlar da denendi");
            Assert.That(w.Data.wagered, Is.EqualTo(3000));
            Assert.That(w.Data.dayNet * 100 + w.Data.dayCents, Is.EqualTo(expected - 500000), "günün neti de sentine kadar tutar");
        }

        [Test]
        public void CentsAddUpToDollars()
        {
            long purse = 1;
            foreach (var w in new[] { new MobileWallet(new WalletData { balance = 1 }), new MobileWallet(new WalletData(), () => purse, a => purse += a) })
            {
                Assert.That(w.Bet(0, 125, 1), Is.False, "bir dolarla artırılmış bahis oynanmaz");
                Assert.That(w.Bet(0, 100, 1), Is.True);
                w.Win(0, 20, 20);
                Assert.That((w.Balance, w.Cents), Is.EqualTo((0L, 20L)));
                Assert.That(w.Bet(0, 100, 1), Is.False);
                w.Win(0, 285, 285);
                Assert.That((w.Balance, w.Cents), Is.EqualTo((3L, 305L)));
                Assert.That(w.Bet(0, 125, 1), Is.True);
                Assert.That((w.Balance, w.Cents), Is.EqualTo((1L, 180L)));
                w.Undo(0, 125);
                Assert.That(w.Cents, Is.EqualTo(305));
            }
            Assert.That(purse, Is.EqualTo(3));
        }

        [Test]
        public void OneDollarBlackjackKeepsItsHalves()
        {
            // Canlı yirmibir sentle oynar: 1 dolarlık elde doğal 21, 2,50 dolar döndürür.
            for (int seed = 0; seed < 400; seed++)
            {
                var g = new Blackjack(new Random(seed), 100);
                g.SetBank(0, 100);
                g.PlaceBet(0, 100);
                g.Deal();
                if (g.Stage != BjStage.Settled || g.Hands(0)[0].Outcome != BjOutcome.Blackjack) continue;
                Assert.That(g.Bank(0), Is.EqualTo(250));
                return;
            }
            Assert.Fail("doğal 21 gelmedi");
        }

        [Test]
        public void AnteDoublesTheChance()
        {
            var g = SlotLibrary.Create(9);
            double plain = Mean(8, 40000, l => g.Play(l, BuyKind.None, true).Feature ? 1 : 0);
            double ante = Mean(8, 40000, l => g.Play(l, BuyKind.Ante, true).Feature ? 1 : 0);
            Assert.That(plain, Is.EqualTo(1 / 400.0).Within(.0006));
            Assert.That(ante, Is.EqualTo(1 / 200.0).Within(.0008));
        }

        // ---------- Hızlı oyunlar ----------

        // Belli bir adımda çekilen oyuncunun ortalaması her zaman aynı orandır.
        static void Fair(string name, int steps, Func<Luck, double> play, double slack = .025) =>
            Assert.That(Mean(12, 120000, play), Is.EqualTo(.965).Within(slack), $"{name}, {steps}. adım");

        [Test]
        public void MinesAreFair([Values(1, 3, 10, 24)] int mines) => Fair("Mayın", 2, l =>
        {
            var g = new MinesGame(mines, l);
            for (int i = 0; i < Math.Min(2, g.Steps); i++) if (!g.Open(i * 7)) return 0;
            g.Cash();
            return g.Factor / 100.0;
        }, mines == 24 ? .06 : .025);

        [Test]
        public void ChickenIsFair([Values(0, 1, 2, 3)] int level) => Fair("Tavuk", 4, l =>
        {
            var g = new ChickenGame(level, l);
            for (int i = 0; i < 4; i++) if (!g.Go()) return 0;
            return g.Factor / 100.0;
        });

        [Test]
        public void TowerIsFair([Values(0, 1, 2, 3)] int level) => Fair("Kule", 3, l =>
        {
            var g = new TowerGame(level, l);
            for (int i = 0; i < 3; i++) if (!g.Open(i % 2)) return 0;
            return g.Factor / 100.0;
        }, .035);

        [Test]
        public void PenaltyIsFair([Values(0, 1, 2)] int level) => Fair("Penaltı", 2, l =>
        {
            var g = new PenaltyGame(level, l);
            for (int i = 0; i < 2; i++) if (!g.Shoot(i)) return 0;
            return g.Factor / 100.0;
        });

        [Test]
        public void HiLoIsFair() => Fair("Yüksek alçak", 3, l =>
        {
            var g = new HiLoGame(l);
            for (int i = 0; i < 3; i++) if (!g.Guess(g.Chance(true) > .5)) return 0;
            return g.Factor / 100.0;
        });

        [Test]
        public void PlaneIsFairWhereverYouLeave([Values(110, 200, 1000)] int leave) =>
            Fair("Uçak", leave, l => PlaneGame.Prize(leave, PlaneGame.Point(l), 1) / 100.0, leave == 1000 ? .03 : .015);

        [Test]
        public void PlaneClockMatchesFactor()
        {
            Assert.That(PlaneGame.At(0), Is.EqualTo(100));
            foreach (int f in new[] { 150, 1000, 100000 }) Assert.That(PlaneGame.At(PlaneGame.Seconds(f) + .001f), Is.InRange(f - 1, f * 1.002 + 1));
        }

        [Test]
        public void DiceIsFair()
        {
            foreach (int chance in new[] { 2, 30, 50, 95 })
            {
                int wins = 0;
                for (int roll = 0; roll < 10000; roll++) if (DiceGame.Wins(roll, chance, true)) wins++;
                Assert.That(wins * DiceGame.Factor(chance) / 1000000.0, Is.InRange(.955, .965001), $"%{chance}");
                Assert.That(DiceGame.Wins(9999, chance, false), Is.True);
                Assert.That(DiceGame.Wins(0, chance, false), Is.False);
            }
        }

        [Test]
        public void PlinkoTablesAreFair([Values(0, 1, 2)] int size, [Values(0, 1, 2)] int risk)
        {
            int rows = PlinkoGame.RowChoices[size];
            double c = 1, sum = 0;
            for (int bin = 0; bin <= rows; bin++)
            {
                sum += c * PlinkoGame.FactorAt(size, risk, bin) / 100.0;
                Assert.That(PlinkoGame.FactorAt(size, risk, bin), Is.EqualTo(PlinkoGame.FactorAt(size, risk, rows - bin)));
                c = c * (rows - bin) / (bin + 1);
            }
            Assert.That(sum / Math.Pow(2, rows), Is.EqualTo(.965).Within(.006));
        }

        [Test]
        public void ScratchTicketsAreFairAndClear()
        {
            Assert.That(Mean(12, 200000, l => ScratchGame.Factor(ScratchGame.Ticket(l)) / 100.0), Is.EqualTo(.965).Within(.05));
            var luck = new Luck(5);
            for (int i = 0; i < 5000; i++)
            {
                var t = ScratchGame.Ticket(luck);
                var n = new int[ScratchGame.Prizes.Length];
                foreach (int p in t) n[p]++;
                int triples = 0;
                foreach (int k in n) { Assert.That(k, Is.LessThanOrEqualTo(3)); if (k == 3) triples++; }
                Assert.That(triples, Is.LessThanOrEqualTo(1));
            }
        }

        [Test]
        public void WheelReturnsTheSameOnEverySlice([Range(0, WheelGame.Kinds - 1)] int kind)
        {
            var bets = new long[WheelGame.Kinds];
            bets[kind] = 1;
            Assert.That(Mean(12, 250000, l => WheelGame.Prize(WheelGame.Spin(l), bets) / 100.0), Is.EqualTo(.965).Within(.03));
            var n = new int[WheelGame.Kinds];
            foreach (int k in WheelGame.Ring) n[k]++;
            Assert.That(n, Is.EqualTo(WheelGame.Counts));
        }

        [Test]
        public void KenoTablesAreFair([Values(0, 1, 2)] int risk, [Range(1, KenoGame.MaxPicks)] int picks)
        {
            double Choose(int n, int k) { if (k < 0 || k > n) return 0; double c = 1; for (int i = 0; i < k; i++) c = c * (n - i) / (i + 1); return c; }
            double sum = 0;
            for (int hits = 0; hits <= picks; hits++)
            {
                sum += Choose(picks, hits) * Choose(KenoGame.Numbers - picks, KenoGame.Balls - hits) / Choose(KenoGame.Numbers, KenoGame.Balls) * KenoGame.FactorAt(risk, picks, hits) / 100.0;
                if (hits > 0) Assert.That(KenoGame.FactorAt(risk, picks, hits), Is.GreaterThanOrEqualTo(KenoGame.FactorAt(risk, picks, hits - 1)));
            }
            Assert.That(sum, Is.EqualTo(.965).Within(.004));
        }

        [Test]
        public void KenoDrawsTenDifferentBalls()
        {
            var luck = new Luck(8);
            for (int i = 0; i < 500; i++)
            {
                var balls = KenoGame.Draw(luck);
                Assert.That(new HashSet<int>(balls).Count, Is.EqualTo(KenoGame.Balls));
                foreach (int b in balls) Assert.That(b, Is.InRange(0, KenoGame.Numbers - 1));
                Assert.That(KenoGame.Hits(new HashSet<int>(balls), balls), Is.EqualTo(KenoGame.Balls));
            }
        }

        [Test]
        public void CupsAreFair([Values(0, 1, 2, 3)] int level) => Fair("Bardak", 2, l =>
        {
            var g = new CupsGame(level, l);
            for (int i = 0; i < 2; i++) { if (!g.Lift(i)) return 0; g.Shuffle(); }
            return g.Factor / 100.0;
        }, .035);

        [Test]
        public void RaceOddsMatchTheRace()
        {
            var g = new RaceGame(new Luck(31));
            var luck = new Luck(6);
            var hits = new int[RaceGame.Spots];
            const int runs = 400000;
            for (int i = 0; i < runs; i++)
            {
                var order = g.Run(luck);
                for (int s = 0; s < hits.Length; s++) if (RaceGame.Hits(s, order)) hits[s]++;
            }
            double wins = 0;
            for (int s = 0; s < hits.Length; s++)
            {
                double p = g.Chance(s);
                if (s < RaceGame.Horses) wins += p;
                Assert.That(hits[s] / (double)runs, Is.EqualTo(p).Within(.004), $"yer {s}");
                Assert.That(p * g.Factor(s) / 100, Is.InRange(.955, .965001), $"yer {s} geri ödemesi");
            }
            Assert.That(wins, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void RacePaysEveryWinningTicket()
        {
            var g = new RaceGame(new Luck(12));
            var order = new[] { 4, 1, 0, 2, 3, 5 };
            var bets = new long[RaceGame.Spots];
            bets[4] = 10; bets[1] = 10; bets[RaceGame.Horses + 1] = 5; bets[RaceGame.Horses + 0] = 5;
            int pair = -1;
            for (int s = RaceGame.Horses * 2; s < RaceGame.Spots; s++) if (RaceGame.PairOf(s) == (1, 4)) pair = s;
            bets[pair] = 2;
            Assert.That(g.Prize(order, bets), Is.EqualTo(10L * g.Factor(4) + 5L * g.Factor(RaceGame.Horses + 1) + 2L * g.Factor(pair)));
        }

        [Test]
        public void LostStepGamePaysNothing()
        {
            var g = new MinesGame(5, new Luck(3));
            int bomb = Array.IndexOf(g.Mine, true), safe = Array.IndexOf(g.Mine, false);
            Assert.That(g.Cash(), Is.Zero, "adım atmadan çekilinmez");
            Assert.That(g.Open(safe), Is.True);
            Assert.That(g.Open(safe), Is.False, "açık kutu yeniden açılmaz");
            Assert.That(g.Factor, Is.GreaterThan(100));
            Assert.That(g.Open(bomb), Is.False);
            Assert.That(g.Lost && g.Factor == 0 && g.Cash() == 0, Is.True);
        }

        // ---------- Cüzdan ----------

        [Test]
        public void WelcomeBonusUnlocksAfterTurnover()
        {
            var w = new MobileWallet(new WalletData());
            Assert.That(w.Deposit(2000), Is.EqualTo(2000));
            Assert.That(w.Deposit(2000), Is.Zero, "yalnız ilk yatırışta");
            Assert.That(w.Balance, Is.EqualTo(4000));
            Assert.That(w.Bet(0, 500000, 5000), Is.False, "hesapta olandan fazlası oynanmaz");
            for (int i = 0; i < 39; i++) { Assert.That(w.Bet(0, 100000, 1000), Is.True); w.Win(0, 100000, 100); }
            Assert.That(w.Unlocked, Is.Zero);
            w.Bet(0, 100000, 1000);
            Assert.That(w.Unlocked, Is.EqualTo(2000));
            Assert.That(w.Balance, Is.EqualTo(5000));
            Assert.That(w.Data.plays[0], Is.EqualTo(40));
        }

        [Test]
        public void CashbackAndWheelAreDaily()
        {
            var w = new MobileWallet(new WalletData());
            w.NewDay(0);
            w.Deposit(10000);
            w.Bet(3, 1000000, 10000);
            Assert.That(w.NewDay(0), Is.Zero);
            Assert.That(w.NewDay(1), Is.EqualTo(200), "Bronz %2");
            Assert.That(w.TakeCashback(), Is.EqualTo(200));
            Assert.That(w.TakeCashback(), Is.Zero);
            Assert.That(w.NewDay(2), Is.Zero);
            Assert.That(w.SpinWheel(new Luck(1), out long prize), Is.InRange(0, 7));
            Assert.That(w.Balance, Is.EqualTo(200 + prize));
            Assert.That(w.SpinWheel(new Luck(1), out _), Is.EqualTo(-1), "günde bir kez");
            w.NewDay(3);
            Assert.That(w.WheelReady, Is.True);
        }

        [Test]
        public void VipLevelFollowsTurnover()
        {
            var w = new MobileWallet(new WalletData { balance = 100000000 });
            Assert.That(w.Level, Is.Zero);
            for (int i = 0; i < 5; i++) w.Bet(0, 5000000, 50000);
            Assert.That(w.Level, Is.EqualTo(1));
            Assert.That(w.ToNextLevel, Is.EqualTo(750000));
            w.Win(2, 500000000, 10000);
            Assert.That(w.Data.mine.Count, Is.EqualTo(1));
            Assert.That(w.Winners(10)[0].mine, Is.True);
            Assert.That(w.Winners(10).Count, Is.EqualTo(10));
        }

        [Test]
        public void MenuPlaysWithTheHouseMoney()
        {
            long purse = 1000;
            var w = new MobileWallet(new WalletData(), () => purse, a => purse += a);
            Assert.That(w.Deposit(500), Is.Zero);
            Assert.That(w.Bet(0, 40000, 400), Is.True);
            w.Win(0, 90000, 225);
            Assert.That(purse, Is.EqualTo(1500));
            Assert.That(w.Withdraw(500), Is.Zero);
        }

        // ---------- Telefon, banka ----------

        [Test]
        public void OldSavesOpenWithTheButtonPhone()
        {
            var s = new CareerState(new CareerData { money = 80000, phone = null });
            Assert.That(s.PhoneModel.Smart, Is.False);
            Assert.That(s.Phone.lines.Count, Is.Zero, "eski para döküme yeni gelir gibi yazılmaz");
            s.Note("Deneme");
            Assert.That(s.Phone.lines.Count, Is.Zero);
        }

        [Test]
        public void CourierBringsThePhone()
        {
            var s = new CareerState();
            Assert.That(s.OrderPhone(1), Is.False);
            s.Data.money = 40000;
            Assert.That(s.OrderPhone(1), Is.True);
            Assert.That(s.Money, Is.EqualTo(32500));
            Assert.That(s.OrderPhone(2), Is.False, "kurye yoldayken ikinci sipariş olmaz");
            Assert.That(s.ArrivedPhone(), Is.EqualTo(-1));
            s.Pass(15);
            Assert.That(s.CourierLeft, Is.EqualTo(CareerState.CourierMinutes - 15));
            s.Pass(CareerState.CourierMinutes);
            Assert.That(s.ArrivedPhone(), Is.EqualTo(1));
            Assert.That(s.PhoneModel.Smart, Is.True);
            Assert.That(s.OrderPhone(1), Is.False);
            Assert.That(s.Phone.lines[0].amount, Is.EqualTo(-7500));
        }

        [Test]
        public void CreditGrowsWithTheTitleAndIsCollected()
        {
            var s = new CareerState();
            Assert.That(s.CreditCap, Is.Zero);
            Assert.That(s.TakeCredit(1000), Is.False);
            s.AddFame(CareerState.TitleFame[2]);
            Assert.That(s.TakeCredit(30000), Is.True);
            Assert.That(s.Credit, Is.EqualTo(33000));
            Assert.That(s.TakeCredit(1000), Is.False, "borç bitmeden yenisi verilmez");
            s.Data.money = 200000;
            for (int i = 0; i < CareerState.CreditDays; i++) s.Morning();
            Assert.That(s.Credit, Is.Zero);
            Assert.That(s.Phone.messages.Exists(m => m.from == "Banka"), Is.True);
        }

        [Test]
        public void MissedCreditGrowsAndCostsFame()
        {
            var s = new CareerState();
            s.AddFame(CareerState.TitleFame[1]);
            Assert.That(s.TakeCredit(10000), Is.True);
            s.Data.phase = (int)CareerPhase.Free;
            s.Data.owed = 0;
            for (int i = 0; i < CareerState.CreditDays; i++) { s.Data.money = 0; s.Morning(); }
            Assert.That(s.Credit, Is.EqualTo(CareerState.WithCreditInterest(10000)), "günlük para düşülür, kalana faiz biner");
            Assert.That(s.Money, Is.Zero);
            Assert.That(s.CreditDaysLeft, Is.EqualTo(CareerState.CreditGrace));
            Assert.That(s.Fame, Is.EqualTo(CareerState.TitleFame[1] - CareerState.CreditPenalty));
        }

        [Test]
        public void MobileMoneyMovesThroughTheBank()
        {
            var s = new CareerState();
            s.Data.money = 9000;
            Assert.That(s.FundMobile(4000), Is.EqualTo(4000));
            Assert.That(s.Money, Is.EqualTo(5000));
            Assert.That(s.Mobile.Balance, Is.EqualTo(4000));
            Assert.That(s.DrainMobile(1000), Is.EqualTo(1000));
            Assert.That(s.Money, Is.EqualTo(6000));
            Assert.That(s.Phone.lines[0].amount, Is.EqualTo(1000));
            Assert.That(s.Phone.lines[1].amount, Is.EqualTo(-4000));
        }

        [Test]
        public void StatementNamesTheMoves()
        {
            var s = new CareerState();
            s.Sit(Okey.Core.RoomRules.Pisti, 500);
            s.Finish(500);
            s.Pay(700);
            s.Morning();
            var names = new List<string>();
            foreach (var l in s.Phone.lines) names.Add($"{l.what} {l.amount}");
            Assert.That(names, Is.EqualTo(new[] { "Günlük para 1000", "Borç ödemesi -700", "Masa kazancı 500" }));
        }

        [Test]
        public void ComputerIsOrderedLikeOtherElectronics()
        {
            var s = new CareerState();
            s.Data.money = 30000;
            Assert.That(s.Order(CareerGoods.Computer, out _), Is.True);
            Assert.That(s.Money, Is.EqualTo(10000));
            Assert.That(s.Owns(CareerGoods.Computer), Is.True);
            Assert.That(CareerGoods.SeizeValue(CareerGoods.Computer), Is.EqualTo(10000));
        }

        [Test]
        public void OpeningHoursAreWritten()
        {
            Assert.That(CareerState.HoursOf(CareerVenue.RiskRich), Is.EqualTo("20:00 - 05:00"));
        }

        [Test]
        public void CabComesAtAnyHour()
        {
            var s = new CareerState();
            s.Data.minute = 25 * 60;
            Assert.That(s.Cab(CareerPlace.Home), Is.False);
            Assert.That(s.Cab(CareerPlace.Beylerbeyi), Is.True);
            Assert.That(s.Money, Is.EqualTo(CareerState.StartMoney - CareerState.CabFare));
            Assert.That(s.Place, Is.EqualTo(CareerPlace.Beylerbeyi));
        }

        [Test]
        public void CoversAndPapersAreBoughtOnce()
        {
            var s = new CareerState();
            Assert.That(s.Dress(true, 1, out _), Is.True);
            Assert.That(s.Money, Is.EqualTo(600));
            s.Dress(true, 0, out _);
            Assert.That(s.Dress(true, 1, out _), Is.True);
            Assert.That(s.Money, Is.EqualTo(600));
            Assert.That(s.Dress(true, 7, out var why), Is.False);
            Assert.That(why, Is.Not.Null);
        }
    }
}
