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
        static double Mean(int parts, int each, Func<Luck, double> one)
        {
            var sums = new double[parts];
            Parallel.For(0, parts, p =>
            {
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

        [Test]
        public void SlotsReturnTheirShare([Range(0, SlotLibrary.Count - 1)] int id)
        {
            var g = SlotLibrary.Create(id);
            double main = Mean(12, 60000, l => g.MeasureMain(l)) / 100;
            double free = Mean(12, 3000, l => g.Play(l, BuyKind.Free, true).Pay) / 100;
            double super = Mean(12, 1200, l => g.Play(l, BuyKind.Super, true).Pay) / 100;
            Assert.That(main, Is.EqualTo(.724).Within(.06), "ana oyun");
            Assert.That(free, Is.EqualTo(96.5).Within(12), "bedava dönüş");
            Assert.That(super, Is.EqualTo(482.5).Within(45), "süper bedava dönüş");
            // Toplam geri ödeme: ana oyun + özelliğin payı.
            Assert.That(main + free * SlotGame.TriggerChance, Is.EqualTo(SlotGame.Return).Within(.08));
        }

        [Test]
        public void SlotRoundsAreConsistent([Range(0, SlotLibrary.Count - 1)] int id)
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
                int seen = 0, mark = g is GoldSlot ? g.Special : g.Scatter;
                foreach (int s in r.Spins[0].Frames[0].Grid) if (s == mark) seen++;
                Assert.That(seen >= g.ScatterNeed, Is.EqualTo(r.Feature), $"{g.Name}: {seen} saçılım");
            }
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
