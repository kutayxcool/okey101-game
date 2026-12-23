using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Kendi kumarhanemiz: oranlar, kalabalık, hileci, misafir, soygun, denetim, sahne, rakip ve final.
    public class TestKumarhane
    {
        static CareerState Rich(long money = 30000000, int seed = 5)
        {
            var s = new CareerState(new CareerData { money = money });
            s.SeedVenues(seed);
            s.Data.phone.model = 1;
            return s;
        }

        static Venue House(CareerState s, int grown = 0)
        {
            var v = s.BuyVenue(VenueKind.Kumarhane, 0, 0, out var why);
            Assert.IsNotNull(v, why);
            v.D.grown = grown;
            return v;
        }

        static void Crew(Venue v, params (StaffJob job, int n)[] crew)
        {
            foreach (var (job, n) in crew)
                for (int i = 0; i < n; i++)
                {
                    var w = new WorkerData { name = $"{job} {v.Crew.Count}", job = (int)job, speed = 4, smile = 4, wage = 900, since = 0 };
                    v.D.pool.Add(w);
                    Assert.IsTrue(v.Hire(w, out var why), why);
                }
        }

        static void Fill(Venue v, int id, int n, int level = 0)
        {
            var plan = DecorPlan.Of(v.D);
            for (int i = 0; i < n; i++)
            {
                var spot = plan.Place(id, 0, -14, level, v.D.decor.items);
                Assert.IsNotNull(spot, $"{DecorShop.Items[id].Name} için yer yok ({i})");
                Assert.IsTrue(v.BuyDecor(spot, out var why), why);
            }
        }

        static void To(CareerState s, float minute)
        {
            while (s.Data.minute < minute) { s.Pass(Math.Min(.5f, minute - s.Data.minute)); s.RunVenues(); }
        }

        static Venue Running(CareerState s, int grown = 0, float rating = 60)
        {
            var v = House(s, grown);
            v.D.gear = 1 << VenueGear.Cameras | 1 << VenueGear.Cocktails;
            v.D.rating = rating;
            Crew(v, (StaffJob.Dealer, 5), (StaffJob.Cashier, 1), (StaffJob.Waiter, 3), (StaffJob.Cleaner, 2), (StaffJob.Guard, 2));
            Fill(v, DecorShop.Slot, 6);
            Fill(v, DecorShop.Blackjack, 2);

            Assert.IsTrue(v.Flip(out var why), why);
            return v;
        }

        static void Calm(Venue v) { v.H.cheatStep = v.H.robStep = v.H.auditStep = v.H.vipStep = 0; }

        [Test]
        public void StartingRoomIsLegal()
        {
            for (int grown = 0; grown < 8; grown++)
            {
                var v = House(Rich(), grown);
                var plan = DecorPlan.Of(v.D);
                foreach (var i in v.D.decor.items) Assert.IsTrue(plan.Fits(i, v.D.decor.items, out var why), $"{DecorShop.Items[i.id].Name} {i.x} {i.z} büyütme {grown}: {why}");
                Assert.AreEqual(6, v.GameTables);
                Assert.AreEqual(14, v.Machines);
            }
        }

        [Test]
        public void NewWingsComeFurnished()
        {
            foreach (int first in new[] { Venue.VipGrow, Venue.GalleryGrow })
            {
                var v = House(Rich());
                Assert.IsTrue(v.Grow(first, out var why), why);
                Assert.IsTrue(v.Grow(first == Venue.VipGrow ? Venue.GalleryGrow : Venue.VipGrow, out why), why);
                Assert.IsTrue(v.Grow(Venue.StageGrow, out why), why);
                Assert.AreEqual(6 + 3 + 4, v.GameTables, "her masa yerine sığmalı");
                Assert.AreEqual(14 + 10, v.Machines, "her makine yerine sığmalı");
                Assert.AreEqual(27 + 9 + 28, v.D.decor.items.Count, "hiçbir parça atlanmamalı");
                var plan = DecorPlan.Of(v.D);
                foreach (var i in v.D.decor.items) Assert.IsTrue(plan.Fits(i, v.D.decor.items, out why), $"{DecorShop.Items[i.id].Name} {i.x} {i.z}: {why}");
            }
        }

        [Test]
        public void EveryFloorHoldsItsTables()
        {
            var s = Rich();
            var v = House(s, 7);
            Fill(v, DecorShop.Roulette, 4);
            var plan = DecorPlan.Of(v.D);
            Assert.IsNotNull(plan.Place(DecorShop.Roulette, -22, -14, 0, v.D.decor.items), "VIP salona masa sığmalı");
            Fill(v, DecorShop.Baccarat, 4, 1);
            Fill(v, DecorShop.Slot, 12, 1);
            Fill(v, DecorShop.Slot, 10);
            Assert.IsFalse(v.CanBuyDecor(DecorShop.Slot, out _), "makine sınırı");
            Assert.IsNotNull(plan.Place(DecorShop.RaffleCar, 0, -20, 0, new List<DecorItem>()), "çekiliş arabası boş salona sığmalı");
        }

        [Test]
        public void OnlyCasinoGoodsAreSold()
        {
            int kind = (int)VenueKind.Kumarhane;
            Assert.IsFalse(DecorShop.For(DecorShop.CardTable, kind));
            Assert.IsFalse(DecorShop.For(41, kind), "bahçe eşyası");
            Assert.IsTrue(DecorShop.For(DecorShop.Slot, kind));
            Assert.IsFalse(DecorShop.For(DecorShop.Slot, 1));
            Assert.IsFalse(VenueGear.For(VenueGear.Samovar, kind));
            Assert.IsTrue(VenueGear.For(VenueGear.Cameras, kind));
            Assert.IsFalse(VenueGear.For(VenueGear.Cameras, 1));
            Assert.AreEqual(5, VenueGear.CountFor(kind));
        }

        static long Day(int edge, int slotEdge, int days = 6, int seed = 3)
        {
            var s = Rich(seed: seed);
            var v = Running(s);
            v.SetEdge(edge); v.SetSlotEdge(slotEdge);
            v.H.trust = v.FairName;
            long sum = 0;
            for (int d = 0; d < days; d++)
            {
                v.D.open = true;
                for (float m = s.Data.minute; m < 26 * 60; m += 30) { Calm(v); To(s, m + 30); v.D.dirt = Math.Min(v.D.dirt, 25); }
                sum += v.HouseToday;
                s.Morning();
            }
            return sum / days;
        }

        [Test]
        public void GreedEmptiesTheRoom()
        {
            long fair = Day(45, 85), generous = Day(12, 35), greedy = Day(140, 240);
            Console.WriteLine($"ORAN adil {fair:N0} cömert {generous:N0} cimri {greedy:N0}");
            Assert.Greater(fair, 40000, "normal oranla iyi kazanmalı");
            Assert.Greater(fair, generous);
            Assert.Greater(fair, greedy, "cimrilik uzun vadede kazandırmaz");
        }

        [Test]
        public void TrustFollowsTheEdge()
        {
            var s = Rich();
            var v = Running(s);
            v.SetEdge(150); v.SetSlotEdge(250);
            float before = v.H.trust;
            To(s, 20 * 60);
            Assert.Less(v.H.trust, before - 10);
            Assert.IsTrue(v.TrustName is "Soyguncu" or "Cimri" or "Hakkaniyetli");
            v.SetEdge(9999);
            Assert.AreEqual(Venue.EdgeMax, v.H.edge);
        }

        [Test]
        public void HouseNeverGoesUnder()
        {
            var s = Rich();
            var v = Running(s);
            v.H.tier = 3;
            for (int d = 0; d < 6; d++)
            {
                v.D.open = true;
                for (int h = 9; h <= 26; h++) { To(s, h * 60); Assert.GreaterOrEqual(v.D.till, 0); Assert.GreaterOrEqual(v.HouseToday, 0); }
                s.Data.money = 0;
                s.Morning();
                if (!s.Running) break;
                Assert.GreaterOrEqual(s.Data.money, 0);
                Assert.IsFalse(v.Sealed, "kumarhane mühürlenmez");
                Assert.IsNotEmpty(v.D.staff);
            }
        }

        [Test]
        public void CheatIsCaughtByPointing()
        {
            var s = Rich();
            var v = Running(s, rating: 80);
            To(s, 21 * 60);
            Calm(v);
            v.PlanCheat(1);
            To(s, 21 * 60 + 15);
            Assert.IsTrue(v.Cheating);
            var table = v.CheatTable;
            int seat = v.CheatSeat;
            Assert.IsNotNull(table);
            float rating = v.D.rating;
            Assert.IsFalse(v.Accuse(table, (seat + 1) % 4, out _));
            Assert.Less(v.D.rating, rating);
            Assert.IsTrue(v.Cheating, "yanlış kişi suçlanınca hileci oturmaya devam eder");
            long took = v.H.cheatTook, till = v.D.till;
            Assert.Greater(took, 0);
            Assert.IsTrue(v.Accuse(table, seat, out _));
            Assert.AreEqual(till + took + took / 2, v.D.till);
            Assert.AreEqual(1, v.H.caught);
        }

        [Test]
        public void EyeCatchesMoreThanNobody()
        {
            int Catch(bool eye)
            {
                int n = 0;
                for (int seed = 0; seed < 24; seed++)
                {
                    var s = Rich(seed: seed);
                    var v = Running(s, rating: 80);
                    if (eye) Crew(v, (StaffJob.Eye, 1));
                    To(s, 20 * 60);
                    Calm(v);
                    v.PlanCheat(1);
                    To(s, 20 * 60 + 60);
                    n += v.H.caught;
                }
                return n;
            }
            Assert.AreEqual(0, Catch(false));
            Assert.Greater(Catch(true), 10);
        }

        [Test]
        public void VipLeavesHappyWhenWishesAreMet()
        {
            for (int who = 0; who < HouseVip.All.Length; who++)
            {
                var s = Rich(seed: who);
                var v = Running(s, 7, 80);
                To(s, 19 * 60);
                Calm(v);
                v.ExpectVip(who, 20 * 60);
                Assert.IsNotNull(v.Vip);
                int granted = 0, fame = s.Fame;
                while (s.Data.minute < 25 * 60 && v.H.vipStep != Venue.VipGone)
                {
                    To(s, s.Data.minute + 2);
                    v.H.cheatStep = v.H.robStep = v.H.auditStep = 0;
                    if (v.VipSays == null) continue;
                    Assert.IsTrue(v.Offer(HouseVip.All[who].Likes[v.H.vipWish]));
                    granted++;
                }
                Assert.AreEqual(3, granted);
                Assert.AreNotEqual(0, v.H.vipSeen >> who & 1, HouseVip.All[who].Name);
                Assert.Greater(s.Fame, fame);
            }
        }

        [Test]
        public void VipIsUpsetWhenIgnored()
        {
            var s = Rich();
            var v = Running(s, 7, 80);
            v.H.comps = 0;
            To(s, 19 * 60);
            Calm(v);
            v.ExpectVip(0, 20 * 60);
            v.Present = true;
            while (s.Data.minute < 24 * 60)
            {
                To(s, s.Data.minute + 5);
                v.H.cheatStep = v.H.robStep = v.H.auditStep = 0;
                if (v.VipSays != null) Assert.IsFalse(v.Offer((HouseVip.All[0].Likes[v.H.vipWish] + 1) % 6));
            }
            Assert.AreEqual(0, v.H.vipSeen);
        }

        [Test]
        public void EveryVipIsPlayable()
        {
            foreach (var v in HouseVip.All)
            {
                Assert.AreEqual(3, v.Likes.Length);
                Assert.AreEqual(3, v.Hints.Length);
                Assert.AreEqual(3, v.Likes.Distinct().Count(), v.Name);
                Assert.IsTrue(DecorShop.IsGamble(v.Game));
                foreach (int l in v.Likes) Assert.Less(l, HouseVip.Offers.Length);
            }
        }

        [Test]
        public void VaultLockSavesTheMoney()
        {
            long Left(bool lockIt, bool alarm)
            {
                var s = Rich();
                var v = Running(s, rating: 80);
                v.Present = true;
                To(s, 21 * 60);
                Calm(v);
                v.D.till = 500000;
                v.PlanRobbery(16);
                while (!v.RobberyComing) To(s, s.Data.minute + .5f);
                if (lockIt) Assert.IsTrue(v.LockVault());
                if (alarm) Assert.IsTrue(v.Alarm());
                To(s, 21 * 60 + 40);
                Assert.IsFalse(v.Robbed);
                return v.D.till;
            }
            long nothing = Left(false, false), alarmed = Left(false, true), locked = Left(true, false);
            Assert.Less(nothing, 330000);
            Assert.Greater(alarmed, nothing + 80000);
            Assert.Greater(locked, 440000);
        }

        [Test]
        public void AuditReadsTheList()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            Calm(v);
            float rating = v.D.rating;
            int stars = v.H.stars;
            v.D.dirt = 0;
            v.PlanAudit(1);
            To(s, 12 * 60 + 40);
            Assert.AreEqual(stars + 1, v.H.stars);
            Assert.Greater(v.D.rating, rating);
            // Ruhsatsız, kamerasız, güvenliksiz ve soyguncu oranla kapı mühürlenir.
            v.H.licence = -1;
            v.D.gear = 0;
            v.SetEdge(150);
            long money = s.Data.money;
            v.PlanAudit(1);
            To(s, 13 * 60 + 40);
            Assert.AreEqual(money - 3 * Venue.AuditFine, s.Data.money);
            Assert.IsTrue(v.ShutToday);
            Assert.IsFalse(v.D.open);
            Assert.IsFalse(v.Flip(out _));
            Assert.IsTrue(v.RenewLicence(out var why), why);
            Assert.AreEqual(Venue.LicenceDays, v.LicenceLeft);
            s.Morning();
            Assert.IsTrue(v.Flip(out why), why);
        }

        [Test]
        public void ShowBringsACrowdAndWearsOut()
        {
            var s = Rich();
            var v = Running(s, 7, 70);
            Assert.IsTrue(v.Book(1, out var why), why);
            Assert.IsFalse(v.Book(0, out _), "bir akşam bir gösteri");
            To(s, 20 * 60);
            float before = v.HouseDemand;
            To(s, 21 * 60 + 5);
            Assert.IsTrue(v.ShowOn);
            Assert.Greater(v.HouseDemand, before * 1.1f);
            To(s, 24 * 60);
            Assert.IsFalse(v.ShowOn);
            Assert.AreEqual(1, v.H.acts[1]);
            Assert.Less(v.ActPull(1), HouseAct.All[1].Pull);
            Assert.IsFalse(House(Rich()).Book(0, out _), "sahnesiz olmaz");
        }

        [Test]
        public void RivalCanBeBoughtWhenWeak()
        {
            var s = Rich();
            var v = Running(s);
            Assert.IsFalse(v.BuyRival(out _));
            float rival = v.H.rival;
            Assert.IsTrue(v.Advertise(2, out var why), why);
            Assert.Less(v.H.rival, rival);
            Assert.IsFalse(v.Advertise(0, out _), "günde bir tanıtım");
            v.H.rival = Venue.RivalWeak - 1;
            float demand = v.HouseDemand;
            Assert.IsTrue(v.BuyRival(out why), why);
            Assert.Greater(v.HouseDemand, demand * .95f);
            for (int d = 0; d < 5; d++) { s.Morning(); Assert.AreEqual(-1, v.H.rivalMove); }
        }

        [Test]
        public void RivalMovesHaveAnswers()
        {
            var s = Rich();
            var v = Running(s);
            v.PlayRival(Venue.RivalLure);
            var w = v.LuredDealer;
            Assert.IsNotNull(w);
            int wage = w.wage, crew = v.D.staff.Count;
            Assert.IsTrue(v.KeepDealer());
            Assert.Greater(w.wage, wage);
            v.PlayRival(Venue.RivalLure);
            s.Morning();
            Assert.AreEqual(crew - 1, v.D.staff.Count, "cevapsız kalan krupiye gider");
            v.PlayRival(Venue.RivalSabotage);
            Assert.Greater(v.H.broken, 0);
            Assert.Less(v.WorkingMachines, v.Machines);
            Assert.IsTrue(v.Repair(out var why), why);
            Assert.AreEqual(v.Machines, v.WorkingMachines);
        }

        [Test]
        public void DealingPaysTips()
        {
            var s = Rich();
            var v = Running(s);
            long money = s.Data.money;
            float trust = v.H.trust;
            Assert.AreEqual(3 * Venue.ShiftTip, v.DealtHand(3, 0));
            Assert.AreEqual(money + 3 * Venue.ShiftTip, s.Data.money);
            Assert.Greater(v.H.trust, trust);
            v.DealtHand(0, 3);
            Assert.Less(v.H.trust, trust);
            int served = v.ServedTables;
            foreach (var w in v.D.staff.ToList()) if (w.job == (int)StaffJob.Dealer) v.Fire(w);
            v.Dealing = true;
            Assert.AreEqual(1, v.ServedTables);
            Assert.Greater(served, 1);
        }

        [Test]
        public void SeatsMatchThePlayers()
        {
            var s = Rich();
            var v = Running(s, rating: 90);
            To(s, 22 * 60);
            var seats = v.HouseSeats();
            Assert.AreEqual(v.TableSeats, seats.Count);
            Assert.AreEqual(seats.Count, seats.Distinct().Count());
            Assert.LessOrEqual(v.TablePlayers, seats.Count);
            Assert.Greater(v.TablePlayers, 8);
            Assert.Greater(v.SlotPlayers, 4);
            Assert.LessOrEqual(v.TablePlayers + v.SlotPlayers, v.Guests + 2);
        }

        [Test]
        public void FinaleNeedsAllThree()
        {
            var s = Rich(60000000);
            House(s);
            Assert.IsFalse(s.FinaleReady);
            Assert.IsNotNull(s.BuyVenue(VenueKind.Kiraathane, 0, 0, out _));
            Assert.IsNotNull(s.BuyVenue(VenueKind.Kahvehane, 0, 0, out _));
            Assert.IsTrue(s.FinaleReady);
            Assert.IsTrue(s.TakeFinale());
            Assert.IsFalse(s.TakeFinale());
            Assert.Greater(s.Data.bestScore, 10000);
            Assert.IsTrue(s.Free, "finalden sonra borç kalmaz");
            Assert.AreEqual(0, s.Owed);
        }

        [Test]
        public void SaveKeepsTheHouse()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 15 * 60);
            v.D.house = null;
            var again = new CareerState(s.Data);
            Assert.IsNotNull(again.VenueOf(VenueKind.Kumarhane).H, "eski kayıtta kumarhane verisi yoksa kurulur");
        }

        [Test]
        public void MonthlyBalance()
        {
            long sum = 0;
            const int Runs = 3, Days = 20;
            for (int seed = 0; seed < Runs; seed++)
            {
                var s = Rich(seed: seed);
                s.Data.phase = (int)CareerPhase.Free;
                var v = Running(s, 7);
                Crew(v, (StaffJob.Eye, 1), (StaffJob.Host, 1), (StaffJob.Manager, 1), (StaffJob.Waiter, 1));
                long earned = v.D.earned;
                for (int d = 0; d < Days; d++)
                {
                    v.D.open = !v.ShutToday;
                    if (v.LicenceLeft < 3) v.RenewLicence(out _);
                    v.Repair(out _);
                    To(s, 26 * 60);
                    s.Morning();
                }
                sum += (v.D.earned - earned) / Days;
            }
            long day = sum / Runs;
            Console.WriteLine($"kumarhane günlük {day:N0}");
            Assert.That(day, Is.InRange(120000, 520000), "beş milyonluk yer iki üç haftada kendini çıkarmalı");
        }

        // ---------- Krupiyelik ----------

        [Test]
        public void KartOdemesiKurallaraUyar()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 300; seed++)
            {
                var d = new DealerShift(false, seed);
                Assert.GreaterOrEqual(d.HouseTotal, 17);
                bool natural = d.House.Count == 2 && d.HouseTotal == 21;
                var all = new HashSet<int>(d.House);
                foreach (var s in d.Seats)
                {
                    foreach (int c in s.Cards) Assert.IsTrue(all.Add(c), "aynı kart iki kez dağıtıldı");
                    seen.Add(s.Right);
                    if (s.Total > 21) Assert.AreEqual(DealerShift.Take, s.Right, "batan misafirin fişi kasa batsa da alınır");
                    else if (s.Natural && !natural) Assert.AreEqual(DealerShift.ThreeTwo, s.Right);
                    else if (d.HouseTotal > 21) Assert.AreEqual(DealerShift.Even, s.Right);
                    else if (!natural && !s.Natural && s.Total == d.HouseTotal) Assert.AreEqual(DealerShift.Push, s.Right);
                }
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, seen);
        }

        [Test]
        public void RuletOdemesiBahseGoredir()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 600; seed++)
            {
                var d = new DealerShift(true, seed);
                foreach (var s in d.Seats)
                {
                    seen.Add(s.Right);
                    if (int.TryParse(s.On, out int n)) Assert.AreEqual(n == d.Number ? 5 : 0, s.Right, $"{s.On} / {d.Number}");
                    else if (s.On == "Kırmızı") Assert.AreEqual(d.Number > 0 && DealerShift.Red(d.Number) ? 1 : 0, s.Right);
                    else if (s.On == "Çift") Assert.AreEqual(d.Number > 0 && d.Number % 2 == 0 ? 1 : 0, s.Right);
                    else if (char.IsDigit(s.On[0]) && s.On.Contains("-"))
                    {
                        var parts = s.On.Split('-').Select(int.Parse).ToArray();
                        Assert.IsTrue(parts.All(x => x is >= 1 and <= 36), s.On);
                        Assert.AreEqual(parts.Contains(d.Number) ? parts.Length == 4 ? 3 : 4 : 0, s.Right, $"{s.On} / {d.Number}");
                    }
                }
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5 }, seen);
        }

        [Test]
        public void VardiyaAltiElSurerSureBitinceYanlisSayilir()
        {
            var d = new DealerShift(false, 9, 2);
            float first = d.Seconds;
            Assert.IsFalse(d.Next(), "ödenmeden yeni el başlamaz");
            for (int r = 1; r <= DealerShift.Rounds; r++)
            {
                Assert.AreEqual(r, d.Round);
                if (r == 3) d.TimeOut();
                else while (d.Turn >= 0) Assert.IsTrue(d.Answer(d.Turn, d.Seats[d.Turn].Right));
                Assert.IsTrue(d.Settled);
                Assert.AreEqual(r < DealerShift.Rounds, d.Next());
            }
            Assert.IsTrue(d.Over);
            Assert.AreEqual(20, d.Right);
            Assert.AreEqual(4, d.Wrong);
            Assert.Less(d.Seconds, first);
        }
    }
}
