using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Meydandaki kahvehane: menü, bahçe ve teras, maç yayını, turnuva, ünlü müdavimler ve gizli kat.
    public class TestKahvehane
    {
        static CareerState Rich(long money = 5000000, int seed = 11)
        {
            var s = new CareerState(new CareerData { money = money });
            s.SeedVenues(seed);
            s.Data.phone.model = 1;
            return s;
        }

        static Venue Cafe(CareerState s)
        {
            var v = s.BuyVenue(VenueKind.Kahvehane, 0, 0, out var why);
            Assert.IsNotNull(v, why);
            return v;
        }

        static void Crew(Venue v, params (StaffJob job, int speed)[] who)
        {
            foreach (var (job, speed) in who)
            {
                var w = new WorkerData { name = "İşçi " + v.D.staff.Count, job = (int)job, speed = speed, smile = 3, wage = Venue.WageFor(job, speed, 3), since = -1 };
                v.Seekers();
                v.D.pool.Add(w);
                Assert.IsTrue(v.Hire(w, out var why), why);
            }
        }

        static void Stock(Venue v, int each = 250) { for (int i = 0; i < VenueMenu.Count; i++) v.D.stock[i] = each; }

        static void To(CareerState s, float minute)
        {
            while (s.Data.minute < minute) { s.Pass(Math.Min(.5f, minute - s.Data.minute)); s.RunVenues(); }
        }

        static Venue Running(CareerState s, float rating = 70)
        {
            var v = Cafe(s);
            v.D.gear = (1 << VenueGear.All.Length) - 1;
            v.D.rating = rating;
            v.D.trouble = 0;
            Crew(v, (StaffJob.Hearth, 5), (StaffJob.Hearth, 5), (StaffJob.Waiter, 5), (StaffJob.Waiter, 5), (StaffJob.Waiter, 5), (StaffJob.Cook, 5), (StaffJob.Cleaner, 4));
            Stock(v);
            v.D.open = true;
            v.SyncTables();
            return v;
        }

        static void Den(Venue v, int tables = 4, int dealers = 2, bool lookout = false)
        {
            v.D.grown |= 1 << Venue.DenGrow;
            for (int i = 0; i < tables; i++) v.D.decor.items.Add(new DecorItem { id = DecorShop.Blackjack + i % 4, level = DecorPlan.Cellar, x = -4 + i * 2.6f, z = -3 });
            for (int i = 0; i < dealers; i++) Crew(v, (StaffJob.Dealer, 4));
            if (lookout) Crew(v, (StaffJob.Lookout, 5));
            Assert.IsTrue(v.SwitchDen(true, out var why), why);
        }

        [Test]
        public void SquareHasItsOwnRoad()
        {
            Assert.AreEqual(15, CareerState.RideMinutes(CareerPlace.Home, CareerPlace.Meydan, false));
            Assert.AreEqual(25, CareerState.RideMinutes(CareerPlace.Meydan, CareerPlace.Beylerbeyi, false));
            Assert.AreEqual(35, CareerState.RideMinutes(CareerPlace.RiskRich, CareerPlace.Meydan, false));
            Assert.AreEqual(30, CareerState.RideMinutes(CareerPlace.RiskRich, CareerPlace.Beylerbeyi, false));
            Assert.AreEqual(CareerState.PlaceNames.Length, Enum.GetValues(typeof(CareerPlace)).Length);
        }

        [Test]
        public void BothVenuesCanBeOwned()
        {
            var s = Rich();
            Assert.IsNotNull(s.BuyVenue(VenueKind.Kiraathane, 0, 0, out _));
            var v = Cafe(s);
            Assert.AreEqual("Çınaraltı Kahvehanesi", v.Name);
            Assert.AreEqual(5000000 - 250000 - 1000000, s.Money);
            Assert.AreEqual(2, s.Venues.Count);
            Assert.AreSame(v, s.VenueOf(VenueKind.Kahvehane));
        }

        [Test]
        public void NewMenuBelongsToTheKahvehane()
        {
            var s = Rich();
            var small = s.BuyVenue(VenueKind.Kiraathane, 0, 0, out _);
            var big = Cafe(s);
            for (int i = 0; i < VenueMenu.Count; i++)
            {
                Assert.AreEqual(i <= VenueMenu.Hookah, small.Sells(i), VenueMenu.All[i].Name);
                Assert.IsTrue(big.Sells(i));
            }
            Assert.IsFalse(small.BuyGear(VenueGear.Oven, out _));
            Assert.IsFalse(big.OnMenu(VenueMenu.Pide));
            Assert.IsTrue(big.BuyGear(VenueGear.Oven, out var why), why);
            Assert.IsTrue(big.OnMenu(VenueMenu.Pide) && big.OnMenu(VenueMenu.Kunefe) && big.OnMenu(VenueMenu.Lahmacun));
            Assert.AreEqual(VenueGear.Curtain, VenueMenu.All.Max(m => m.Gear) + 1, "Dev perde menü açmaz, kahvehanenin son donanımı odur");
        }

        [Test]
        public void EveryDishSells()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 23 * 60);
            for (int i = 16; i < VenueMenu.Count; i++) Assert.Greater(v.D.today.sold[i], 0, VenueMenu.All[i].Name);
            Assert.Greater(v.D.today.served, 100);
        }

        [Test]
        public void EveryFloorHoldsItsTables()
        {
            for (int grown = 0; grown < 8; grown++)
            {
                var s = Rich();
                var v = Cafe(s);
                var plan = DecorPlan.Of(v.D);
                foreach (var i in v.D.decor.items) Assert.IsTrue(plan.Fits(i, v.D.decor.items, out var why), why);
                v.D.grown = grown;
                v.D.decor.items.Clear();
                plan = DecorPlan.Of(v.D);
                for (int n = 0; n < v.MaxTables; n++)
                {
                    var at = plan.Place(DecorShop.CardTable, -6, -8, 0, v.D.decor.items) ?? plan.Place(DecorShop.CardTable, -6, -8, 1, v.D.decor.items);
                    Assert.IsNotNull(at, $"büyütme {grown}: {n}. masa sığmadı");
                    v.D.decor.items.Add(at);
                }
                if ((grown & 4) == 0) continue;
                for (int n = 0; n < Venue.MaxDenTables; n++)
                {
                    var at = plan.Place(DecorShop.Blackjack + n % 4, -6, -11, DecorPlan.Cellar, v.D.decor.items);
                    Assert.IsNotNull(at, $"gizli kat: {n}. kumar masası sığmadı");
                    v.D.decor.items.Add(at);
                }
            }
        }

        [Test]
        public void FurnitureKnowsItsPlace()
        {
            var s = Rich();
            var v = Cafe(s);
            v.D.grown = 7;
            v.D.decor.items.Clear();
            var plan = DecorPlan.Of(v.D);
            var none = v.D.decor.items;
            const int umbrella = 41;
            Assert.IsTrue(DecorShop.Items[umbrella].Airy);
            Assert.IsNull(plan.Place(umbrella, 0, -4, DecorPlan.Cellar, none));
            Assert.IsTrue(plan.Place(umbrella, 0, 4, 0, none).z > 0, "şemsiye bahçeye");
            Assert.IsNotNull(plan.Place(umbrella, 0, -4, DecorPlan.Roof, none));
            Assert.IsNull(plan.Place(DecorShop.Roulette, 0, -4, 0, none));
            Assert.IsNull(plan.Place(DecorShop.Roulette, 0, -4, DecorPlan.Roof, none));
            Assert.IsNull(plan.Place(DecorShop.CardTable, 0, -4, DecorPlan.Cellar, none));
            v.D.grown = 0;
            Assert.IsFalse(v.CanBuyDecor(DecorShop.Roulette, out _));
            Assert.IsFalse(v.CanBuyDecor(DecorShop.Signed, out _));
        }

        [Test]
        public void GardenAndTerraceBringPeople()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            float plain = v.Traffic;
            v.D.grown = 3;
            Assert.AreEqual(plain * 1.5f, v.Traffic, plain * .01f);
        }

        // ---------- Maç yayını ----------

        [Test]
        public void FixturesAreFixedAndVaried()
        {
            var a = MatchDay.From(0, 28).ToList();
            var b = MatchDay.From(0, 28).ToList();
            Assert.AreEqual(56, a.Count);
            CollectionAssert.AreEqual(a.Select(m => m.Title), b.Select(m => m.Title));
            Assert.IsTrue(a.All(m => m.Home != m.Away));
            for (int g = 0; g < 3; g++) Assert.GreaterOrEqual(a.Count(m => m.Grade == g), 3, MatchDay.GradeNames[g]);
            Assert.IsTrue(a.All(m => m.Minute + MatchDay.Length <= CareerState.CloseMinute));
        }

        [Test]
        public void MatchFillsTheHouseOnlyWithTheRight()
        {
            var s = Rich();
            var v = Running(s);
            int id = MatchDay.From(0, 28).First(m => m.Grade == 2).Id;
            var match = new MatchDay(id);
            s.Data.day = match.Day;
            v.D.clock = s.Data.day * 1440f + s.Data.minute;
            v.D.gear = 0;
            Assert.IsFalse(v.BuyRight(id, out var why));
            StringAssert.Contains("ekran", why);
            v.D.gear = 1 << VenueGear.Screen;
            To(s, match.Minute + 1);
            Assert.AreEqual(.6f, v.NightPull, .001f, "derbi komşuda");
            Assert.IsTrue(v.BuyRight(id, out why), why);
            Assert.AreEqual(match.Pull, v.NightPull, .001f);
            var heard = new List<string>();
            To(s, match.Minute + MatchDay.Length + 2);
            while (v.TakeNews(out _, out _, out _, out string text)) heard.Add(text);
            Assert.IsNull(v.Airing);
            Assert.IsTrue(heard.Any(t => t != null && t.StartsWith("Maç bitti")));
            Assert.IsFalse(v.BuyRight(id, out _));
        }

        // ---------- Turnuva ----------

        [Test]
        public void CupRunsToAChampion()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            long before = s.Money;
            Assert.IsTrue(v.PlanCup(RoomRules.Pisti, 1000, 5000, false, out var why), why);
            Assert.AreEqual(before - 5000, s.Money);
            Assert.IsFalse(v.PlanCup(RoomRules.Okey, 250, 0, false, out _), "aynı anda tek turnuva");
            Assert.AreEqual(8, v.Cup.names.Distinct().Count());
            To(s, Venue.CupStart + 3 * Venue.CupRound + 5);
            Assert.IsTrue(v.Cup.over);
            Assert.IsTrue(v.Cup.wins.All(w => w >= 0));
            Assert.AreEqual(13000, v.CupPot);
            var (first, second, house) = Venue.CupShares(v.CupPot);
            Assert.AreEqual(v.CupPot, first + second + house);
            Assert.IsFalse(v.PlanCup(RoomRules.Okey, 250, 0, false, out _), "iki gün ara");
        }

        [Test]
        public void ATableIsKeptForThePlayerOnCupNight()
        {
            for (int seed = 1; seed <= 4; seed++)
            {
                var s = Rich(seed: seed);
                var v = Running(s, 100);
                To(s, 17 * 60);
                Assert.IsTrue(v.PlanCup(RoomRules.Tavla, 1000, 5000, true, out _));
                bool full = false;
                for (float m = 17 * 60; m < Venue.CupStart + Venue.CupWait - 2; m += 1)
                {
                    To(s, m);
                    bool free = v.Tables.Any(t => t.Guests == null);
                    full |= !free;
                    if (m > Venue.CupStart) { Assert.IsTrue(v.CupReady); Assert.IsTrue(free, $"tohum {seed}, {m / 60:0.0}"); }
                }
                TestContext.Out?.WriteLine($"tohum {seed}: öncesinde dolu {full}, çevrilen {v.D.today.turned}");
                Assert.Greater(v.D.today.turned, 0, "kalabalık gecede geri çevrilen olur");
            }
        }

        [Test]
        public void PlayerPlaysAndWinsTheCup()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            Assert.IsFalse(s.CanSitCup(v, out _));
            Assert.IsTrue(v.PlanCup(RoomRules.Tavla, 1000, 0, true, out _));
            To(s, Venue.CupStart + 1);
            for (int round = 0; round < 3; round++)
            {
                Assert.IsTrue(s.CanSitCup(v, out var why), why);
                long money = s.Money;
                Assert.IsTrue(s.SitCup(v));
                Assert.IsTrue(s.Seated);
                Assert.AreEqual(0, s.Finish(500));
                Assert.AreEqual(money, s.Money, "turnuva maçında bahis dönmez");
                Assert.IsFalse(s.CanSitCup(v, out _));
                To(s, s.Data.minute + Venue.CupRound + 1);
            }
            Assert.IsTrue(v.Cup.over);
            Assert.AreEqual(0, v.Cup.wins[6]);
        }

        [Test]
        public void LosingOrMissingARoundEndsTheCup()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            v.PlanCup(RoomRules.Dama, 250, 0, true, out _);
            To(s, Venue.CupStart + 1);
            s.SitCup(v);
            s.Forfeit();
            Assert.IsFalse(v.CupAlive);
            Assert.IsNull(s.CupSeat);
            To(s, Venue.CupStart + 3 * Venue.CupRound + 60);
            Assert.IsTrue(v.Cup.over);
            Assert.AreNotEqual(0, v.Cup.wins[0]);

            var t = Rich();
            var w = Running(t);
            To(t, 12 * 60);
            w.PlanCup(RoomRules.Dama, 250, 0, true, out _);
            To(t, Venue.CupStart + Venue.CupWait - 5);
            Assert.IsTrue(w.CupReady);
            To(t, Venue.CupStart + Venue.CupWait + 5);
            Assert.IsFalse(w.CupAlive, "gelmeyen hükmen elenir");
        }

        [Test]
        public void CupLeftOpenGivesTheMoneyBack()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            v.D.open = false;
            long before = s.Money;
            v.PlanCup(RoomRules.Okey, 1000, 5000, true, out _);
            To(s, Venue.CupStart + 95);
            Assert.IsTrue(v.Cup.over);
            Assert.AreEqual(before, s.Money);
        }

        [Test]
        public void SleepingThroughTheCupStillEndsIt()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            v.PlanCup(RoomRules.Batak, 1000, 0, false, out _);
            s.Morning();
            Assert.IsTrue(v.Cup.over);
            Assert.IsTrue(v.Cup.wins.All(w => w >= 0));
        }

        [Test]
        public void AbandonedMatchIsLostAfterReload()
        {
            var s = Rich();
            var v = Running(s);
            To(s, 12 * 60);
            v.PlanCup(RoomRules.Satranc, 250, 0, true, out _);
            To(s, Venue.CupStart + 1);
            s.SitCup(v);
            var again = new CareerState(s.Data);
            Assert.IsFalse(again.VenueOf(VenueKind.Kahvehane).CupAlive);
        }

        // ---------- Ünlü müdavimler ----------

        [Test]
        public void StarSignsWhenServedWell()
        {
            int signed = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var s = Rich(seed: seed);
                var v = Running(s, 80);
                v.D.starWho = -1;
                v.ExpectStar(seed % VenueStars.All.Length);
                int fame = s.Fame;
                To(s, 25 * 60);
                Assert.AreEqual(-1, v.StarTonight, "gece bitmeden gitmiş olmalı");
                if (!v.Signed(seed % VenueStars.All.Length)) continue;
                signed++;
                Assert.GreaterOrEqual(s.Fame, fame + 12);
                var photo = v.D.decor.items.Single(i => i.id == DecorShop.Signed);
                Assert.IsTrue(DecorPlan.Of(v.D).Fits(photo, v.D.decor.items, out var why), why);
                Assert.IsFalse(v.SellDecor(photo, out _), "hatıra satılmaz");
            }
            Assert.GreaterOrEqual(signed, 8, "iyi kadro ünlüyü çoğunlukla memnun eder");
        }

        [Test]
        public void StarFindsATableEvenOnAFullNight()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var s = Rich(seed: seed);
                var v = Running(s, 95);
                To(s, 17 * 60);
                v.ExpectStar(seed % VenueStars.All.Length);
                bool seen = false;
                while (s.Data.minute < 24 * 60 && !seen)
                {
                    v.D.starGlow = v.D.clock + 60;
                    To(s, s.Data.minute + 1);
                    seen = v.StarInside;
                }
                Assert.IsTrue(seen, $"ünlü ayakta kaldı ({seed})");
                Assert.Greater(v.D.today.turned, 0, "salon dolu olmalı");
            }
        }

        [Test]
        public void StarIsUnhappyWithoutTheFavourite()
        {
            var s = Rich();
            var v = Running(s, 80);
            v.ExpectStar(1);
            v.D.stock[VenueMenu.Kunefe] = 0;
            v.Offer(VenueMenu.Kunefe, false);
            foreach (var w in v.D.staff.ToList()) if (w.job == (int)StaffJob.Waiter) v.Fire(w);
            v.Present = true;
            To(s, 25 * 60);
            Assert.IsFalse(v.Signed(1));
        }

        // ---------- Gizli kat ----------

        [Test]
        public void DenNeedsTablesAndDealers()
        {
            var s = Rich();
            var v = Running(s);
            Assert.IsFalse(v.SwitchDen(true, out _));
            v.D.grown |= 1 << Venue.DenGrow;
            Assert.IsFalse(v.SwitchDen(true, out var why));
            StringAssert.Contains("masa", why);
            v.D.decor.items.Add(new DecorItem { id = DecorShop.Poker, level = DecorPlan.Cellar, x = 0, z = -3 });
            Assert.IsFalse(v.SwitchDen(true, out why));
            StringAssert.Contains("krupiye", why);
            Crew(v, (StaffJob.Dealer, 3));
            Assert.IsTrue(v.SwitchDen(true, out why), why);
            Assert.IsFalse(v.DenRuns, "akşamdan önce kapalı");
            To(s, Venue.DenOpen + 1);
            Assert.IsTrue(v.DenRuns);
            Assert.AreEqual(1, v.DenServed);
        }

        [Test]
        public void DenEarnsAndDrawsHeat()
        {
            long[] won = new long[3];
            var heat = new float[3];
            for (int tier = 0; tier < 3; tier++)
                for (int seed = 0; seed < 10; seed++)
                {
                    var s = Rich(seed: seed);
                    var v = Running(s);
                    Den(v);
                    v.SetDenTier(tier);
                    To(s, Venue.DenOpen + 1);
                    v.D.raidStep = 4; // bu gece baskın yok
                    To(s, CareerState.CloseMinute);
                    won[tier] += v.D.today.den / 10;
                    heat[tier] += v.D.heat / 10;
                }
            Console.WriteLine($"gizli kat geceliği: {won[0]:N0} / {won[1]:N0} / {won[2]:N0}, şüphe {heat[0]:F0} / {heat[1]:F0} / {heat[2]:F0}");
            Assert.That(won[0], Is.InRange(5000, 40000));
            Assert.Greater(won[1], won[0] * 2);
            Assert.Greater(won[2], won[1] * 2);
            Assert.Greater(heat[2], heat[0] * 2);
        }

        [Test]
        public void RaidFindsNothingWhenTablesAreHidden()
        {
            var s = Rich();
            var v = Running(s);
            Den(v, lookout: true);
            v.Present = true;
            To(s, Venue.DenOpen + 5);
            v.D.heat = 60;
            v.PlanRaid(40);
            To(s, s.Data.minute + 40 - 14);
            Assert.IsTrue(v.RaidComing, "gözcü önceden haber verir");
            long money = s.Money;
            Assert.IsTrue(v.HideDen(true));
            Assert.IsFalse(v.DenRuns);
            To(s, s.Data.minute + 25);
            Assert.AreEqual(money, s.Money);
            Assert.Less(v.D.heat, 30);
            Assert.IsFalse(v.DenShut);
            Assert.IsTrue(v.DenRuns, "polis gidince masalar açılır");
        }

        [Test]
        public void RaidFinesAndSealsOpenTables()
        {
            var s = Rich();
            var v = Running(s);
            Den(v);
            v.Present = true;
            v.SetDenTier(1);
            To(s, Venue.DenOpen + 5);
            v.PlanRaid(20);
            long money = s.Money + v.D.till;
            To(s, s.Data.minute + 30);
            Assert.IsTrue(v.DenShut);
            Assert.IsFalse(v.SwitchDen(true, out _));
            Assert.LessOrEqual(s.Money, money - Venue.DenFines[1] + 20000);
            Assert.AreEqual(Venue.DenFines[1], v.D.today.fines);
            int day = s.Data.day;
            while (s.Data.day < day + 3) s.Morning();
            Assert.IsFalse(v.DenShut);
            Assert.IsTrue(v.SwitchDen(true, out var why), why);
        }

        [Test]
        public void AbsentOwnerDependsOnTheLookout()
        {
            int Caught(bool lookout)
            {
                int n = 0;
                for (int seed = 0; seed < 40; seed++)
                {
                    var s = Rich(seed: seed);
                    var v = Running(s);
                    Den(v, lookout: lookout);
                    To(s, Venue.DenOpen + 5);
                    v.PlanRaid(30);
                    To(s, s.Data.minute + 45);
                    if (v.DenShut) n++;
                }
                return n;
            }
            int with = Caught(true), without = Caught(false);
            Assert.Less(with, 14);
            Assert.Greater(without, 25);
        }

        // ---------- Bilanço ----------

        [Test]
        public void MonthlyBalance()
        {
            long[] sums = new long[3];
            string log = "";
            for (int mode = 0; mode < 3; mode++)
            {
                var s = Rich(3000000, 5);
                s.Data.owed = 0;
                s.Data.phase = (int)CareerPhase.Free;
                var v = Cafe(s);
                if (mode > 0) { v.D.gear = (1 << VenueGear.All.Length) - 1; v.D.grown = 3; }
                v.D.decor.items.Clear();
                var plan = DecorPlan.Of(v.D);
                for (int n = 0; n < v.MaxTables; n++)
                    v.D.decor.items.Add(plan.Place(DecorShop.CardTable, -6, -8, 0, v.D.decor.items) ?? plan.Place(DecorShop.CardTable, -6, -8, 1, v.D.decor.items));
                v.SyncTables();
                Crew(v, (StaffJob.Hearth, 3), (StaffJob.Hearth, 3), (StaffJob.Waiter, 3), (StaffJob.Waiter, 3), (StaffJob.Cleaner, 3), (StaffJob.Manager, 3));
                if (mode > 0) Crew(v, (StaffJob.Waiter, 3), (StaffJob.Cook, 3), (StaffJob.Cook, 3), (StaffJob.Cashier, 3));
                if (mode > 1) Den(v, 4, 2, true);
                v.SetDenTier(1);
                long start = s.Money;
                for (int day = 0; day < 28; day++)
                {
                    v.D.open = true;
                    if (mode > 1) v.SwitchDen(true, out _);
                    var list = v.Shortage(250);
                    if (list.Count > 0) v.Order(list, out _);
                    s.Morning();
                }
                sums[mode] = (s.Money - start - 28 * CareerState.DailyMoney) / 28;
                var d = v.D.last;
                log += $" [{mode}] günde {sums[mode]:N0}, yıldız {v.Stars:F1}, dün {d.guests} müşteri {d.served} sipariş {d.lost} kızan {d.turned} yersiz, ciro {d.sales} mal {d.spent} yevmiye {d.wages}\n";
            }
            Console.WriteLine(log);
            Assert.That(sums[0], Is.InRange(4000, 40000));
            Assert.Greater(sums[1], sums[0]);
            Assert.Greater(sums[2], sums[1]);
        }
    }
}
