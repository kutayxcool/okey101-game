using System;
using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Oyuncunun kendi kıraathanesi: satın alma, akış, işçiler, olaylar, döşeme ve haciz.
    public class TestVenues
    {
        static CareerState Rich(long money = 1000000, int seed = 7)
        {
            var s = new CareerState(new CareerData { money = money });
            s.SeedVenues(seed);
            s.Data.phone.model = 1;
            return s;
        }

        static Venue Shop(CareerState s, int shop = 0)
        {
            var v = s.BuyVenue(VenueKind.Kiraathane, shop, 1, out var why);
            Assert.IsNotNull(v, why);
            return v;
        }

        static void Crew(Venue v, params (StaffJob job, int speed, int smile)[] who)
        {
            int n = 0;
            foreach (var (job, speed, smile) in who)
            {
                var w = new WorkerData { name = "İşçi " + n++, job = (int)job, speed = speed, smile = smile, wage = Venue.WageFor(job, speed, smile), since = -1 };
                v.Seekers();
                v.D.pool.Add(w);
                Assert.IsTrue(v.Hire(w, out var why), why);
            }
        }

        static void Stock(Venue v, int each = 250) { for (int i = 0; i < VenueMenu.Count; i++) v.D.stock[i] = each; }

        // Saati verilen dakikaya getirir; mekân onunla yürür.
        static void To(CareerState s, float minute)
        {
            while (s.Data.minute < minute) { s.Pass(Math.Min(.5f, minute - s.Data.minute)); s.RunVenues(); }
        }

        [Test]
        public void BuyingNeedsMoneyAndSmartPhone()
        {
            var s = Rich(249999);
            Assert.IsFalse(s.CanBuyVenue(VenueKind.Kiraathane, out _));
            s.Data.money = 250000;
            s.Data.phone.model = 0;
            Assert.IsFalse(s.CanBuyVenue(VenueKind.Kiraathane, out var why));
            StringAssert.Contains("telefon", why);
            s.Data.phone.model = 1;
            var v = Shop(s, 2);
            Assert.AreEqual(0, s.Money);
            Assert.AreEqual("Dostlar Kıraathanesi", v.Name);
            Assert.AreEqual(9, v.MaxTables);
            Assert.AreEqual(4, v.TableCount);
            Assert.IsNull(s.BuyVenue(VenueKind.Kiraathane, 0, 0, out _));
        }

        [Test]
        public void ThreeShopsThreeNames()
        {
            var spec = VenueSpec.All[0];
            Assert.AreEqual(3, spec.Shops.Length);
            Assert.AreEqual(3, spec.Titles.Length);
            Assert.AreEqual(250000, spec.Price);
        }

        [Test]
        public void StartingTablesFitEveryShop()
        {
            for (int shop = 0; shop < 3; shop++)
            {
                var v = Shop(Rich(), shop);
                var plan = DecorPlan.Of(v.D);
                foreach (var i in v.D.decor.items) Assert.IsTrue(plan.Fits(i, v.D.decor.items, out var why), $"dükkân {shop}: {why}");
            }
        }

        [Test]
        public void EveryShopHoldsItsTables()
        {
            for (int shop = 0; shop < 3; shop++)
                for (int grown = 0; grown < 4; grown++)
                {
                    var v = Shop(Rich(), shop);
                    v.D.grown = grown;
                    v.D.decor.items.Clear();
                    var plan = DecorPlan.Of(v.D);
                    for (int n = 0; n < v.MaxTables; n++)
                    {
                        var at = plan.Place(DecorShop.CardTable, v.Shop.Split, -8, 0, v.D.decor.items) ?? plan.Place(DecorShop.CardTable, v.Shop.Split, -8, 1, v.D.decor.items);
                        Assert.IsNotNull(at, $"dükkân {shop} büyütme {grown}: {n}. masa sığmadı");
                        v.D.decor.items.Add(at);
                    }
                }
        }

        [Test]
        public void ClosedShopHasNoGuests()
        {
            var s = Rich();
            var v = Shop(s);
            v.Present = true;
            To(s, 14 * 60);
            Assert.AreEqual(0, v.D.today.guests);
            Assert.IsTrue(v.Flip(out _));
            To(s, 18 * 60);
            Assert.Greater(v.D.today.guests, 5);
        }

        [Test]
        public void GuestsLeaveAngryWhenNobodyServes()
        {
            var s = Rich();
            var v = Shop(s);
            v.Present = true;
            v.Flip(out _);
            To(s, 16 * 60);
            Assert.Greater(v.D.today.lost, 5);
            Assert.AreEqual(0, v.D.today.served);
            Assert.Less(v.D.rating, 43);
            Assert.AreEqual(0, v.D.till);
        }

        [Test]
        public void ServingByHandEarnsMoney()
        {
            var s = Rich();
            var v = Shop(s);
            Stock(v);
            v.Present = true;
            v.Flip(out _);
            int bought = 0;
            while (s.Data.minute < 20 * 60)
            {
                To(s, s.Data.minute + .5f);
                // Elle: çay demle, tepsiye doldur, masaya götür, masayı topla.
                if (v.D.pot == 0) v.Brew(out _);
                foreach (var t in v.Tables)
                {
                    if (t.Guests == null || t.Guests.Leaving) { v.Clear(t); continue; }
                    foreach (var g in t.Guests.Guests) if (g.Step == GuestStep.Waiting) v.Fill(g.Item);
                    bought += v.Serve(t);
                    v.Spill();
                }
                while (v.D.dirt > 15) v.Sweep();
            }
            Assert.Greater(bought, 40);
            Assert.AreEqual(bought, v.D.today.served);
            Assert.Less(v.D.today.lost, 4);
            Assert.Greater(v.D.rating, 60);
            long before = s.Money, till = v.D.till;
            Assert.Greater(till, 1000);
            Assert.AreEqual(till, v.EmptyTill());
            Assert.AreEqual(before + till, s.Money);
        }

        [Test]
        public void ShopClosesWhenOwnerLeavesWithoutCrew()
        {
            var s = Rich();
            var v = Shop(s);
            v.Present = true;
            v.Flip(out _);
            To(s, 9 * 60);
            v.Present = false;
            To(s, 9 * 60 + 5);
            Assert.IsTrue(v.D.open, "kısa çıkışta açık kalır");
            To(s, 9 * 60 + 12);
            Assert.IsFalse(v.D.open);
        }

        [Test]
        public void CrewRunsTheShopAlone()
        {
            var s = Rich();
            var v = Shop(s);
            Stock(v);
            Crew(v, (StaffJob.Hearth, 3, 3), (StaffJob.Waiter, 3, 3), (StaffJob.Waiter, 3, 3), (StaffJob.Cleaner, 3, 3));
            v.Flip(out _);
            long before = s.Money;
            To(s, 26 * 60);
            var day = v.D.today;
            Console.WriteLine($"müşteri {day.guests} sipariş {day.served} kızan {day.lost} yersiz {day.turned} ciro {day.sales} puan {v.D.rating:F1} kir {v.D.dirt:F0}");
            Assert.Greater(day.served, 120);
            Assert.Less(day.lost, day.guests / 8);
            s.Morning();
            Assert.Greater(v.D.last.wages, 1000);
            Assert.Greater(s.Money, before);
            Assert.IsTrue(s.Phone.messages.Exists(m => m.from == v.Name && m.text.Contains("sipariş")));
            Assert.IsTrue(v.D.open, "işçisi olan dükkân sabah kendiliğinden açılır");
        }

        // Tam kadrolu, donanımlı bir kıraathanenin haftalık kazancı makul bir aralıkta kalsın.
        [Test]
        public void MonthlyBalance()
        {
            foreach (bool full in new[] { false, true })
            {
                double profit = 0;
                int days = 0;
                for (int seed = 0; seed < 6; seed++)
                {
                    var s = Rich(1500000, seed);
                    var v = Shop(s, 1);
                    s.Data.phase = (int)CareerPhase.Free;
                    if (full) { v.D.gear = 255; v.D.grown = 3; }
                    while (v.TableCount < v.MaxTables) v.D.decor.items.Add(new DecorItem { id = 0 });
                    v.SyncTables();
                    if (full)
                    {
                        Crew(v, (StaffJob.Hearth, 4, 3), (StaffJob.Hearth, 3, 3), (StaffJob.Waiter, 4, 4), (StaffJob.Waiter, 3, 4), (StaffJob.Waiter, 3, 3), (StaffJob.Cook, 4, 3), (StaffJob.Cook, 3, 3), (StaffJob.Cashier, 3, 3), (StaffJob.Cleaner, 3, 3), (StaffJob.Manager, 4, 4));
                    }
                    else Crew(v, (StaffJob.Hearth, 3, 3), (StaffJob.Waiter, 3, 3), (StaffJob.Waiter, 2, 3));
                    Stock(v, 100);
                    v.Flip(out _);
                    for (int d = 0; d < 21; d++)
                    {
                        s.Data.minute = 1000;
                        s.Morning();
                        if (!full) v.Order(v.Shortage(220), out _);
                        if (d < 7) continue;
                        profit += v.D.last.sales - v.D.last.wages - v.D.last.spent - v.D.last.fines - (v.Shop.Rent + v.Spec.Bills) / 7.0;
                        days++;
                    }
                    Console.WriteLine($"{(full ? "tam" : "küçük")} tohum {seed}: puan {v.D.rating:F0}, dün {v.D.last.guests} müşteri, {v.D.last.served} sipariş, {v.D.last.lost} kızan, {v.D.last.turned} yersiz, ciro {v.D.last.sales}, mal {v.D.last.spent}, yevmiye {v.D.last.wages}");
                }
                double mean = profit / days;
                Console.WriteLine($"{(full ? "tam kadro" : "küçük")} günlük ortalama kâr {mean:F0}");
                if (full) Assert.That(mean, Is.InRange(12000, 34000)); else Assert.That(mean, Is.InRange(2500, 9000));
            }
        }

        [Test]
        public void HighPricesScareGuests()
        {
            Assert.AreEqual(1, Venue.PriceDraw(1), .001);
            Assert.Greater(Venue.PriceDraw(.7f), 1.1f);
            Assert.Less(Venue.PriceDraw(2), .2f);
            var v = Shop(Rich());
            for (int i = 0; i < VenueMenu.Count; i++) v.SetPrice(i, VenueMenu.All[i].Price * 2);
            Assert.AreEqual(2, v.PriceLevel, .02);
            v.SetPrice(0, 100000);
            Assert.AreEqual(Venue.TopPrice(0), v.D.price[0]);
        }

        [Test]
        public void SuppliesTakeTimeAndRoom()
        {
            var s = Rich();
            var v = Shop(s);
            int before = v.D.stock[VenueMenu.Soda];
            long money = s.Money;
            Assert.IsTrue(v.Order(new List<(int, int)> { (VenueMenu.Soda, 100) }, out _));
            Assert.AreEqual(money - VenueMenu.All[VenueMenu.Soda].Cost * 90 - Venue.SupplyFee, s.Money);
            Assert.AreEqual(before, v.D.stock[VenueMenu.Soda]);
            Assert.AreEqual(100, v.Coming(VenueMenu.Soda));
            To(s, s.Data.minute + Venue.SupplyMinutes + 1);
            Assert.AreEqual(before + 100, v.D.stock[VenueMenu.Soda]);
            Assert.IsFalse(v.Order(new List<(int, int)> { (VenueMenu.Soda, 200) }, out var why));
            StringAssert.Contains("yer yok", why);
        }

        [Test]
        public void TeaIsBrewedAndGoesStale()
        {
            var s = Rich();
            var v = Shop(s);
            v.Present = true;
            Assert.IsFalse(v.CanFill(VenueMenu.Tea, out _));
            Assert.IsTrue(v.Brew(out _));
            Assert.AreEqual(48, v.D.stock[VenueMenu.Tea]);
            Assert.IsFalse(v.Fill(VenueMenu.Tea));
            To(s, s.Data.minute + 6);
            Assert.AreEqual(VenueMenu.PotCups, v.D.pot);
            for (int i = 0; i < Venue.TrayRoom; i++) Assert.IsTrue(v.Fill(VenueMenu.Tea));
            Assert.IsFalse(v.Fill(VenueMenu.Tea), "tepsi dolu");
            To(s, s.Data.minute + VenueMenu.PotStale + 1);
            Assert.IsTrue(v.PotStale);
        }

        [Test]
        public void GearOpensTheMenu()
        {
            var s = Rich();
            var v = Shop(s);
            Assert.IsFalse(v.Unlocked(VenueMenu.Toast));
            float before = v.Variety;
            Assert.IsTrue(v.BuyGear(VenueGear.ToastPress, out _));
            v.D.stock[VenueMenu.Toast] = 10;
            Assert.IsTrue(v.OnMenu(VenueMenu.Toast));
            Assert.Greater(v.Variety, before);
            v.Offer(VenueMenu.Toast, false);
            Assert.IsFalse(v.OnMenu(VenueMenu.Toast));
        }

        [Test]
        public void WorkersGrowWithWork()
        {
            var s = Rich();
            var v = Shop(s);
            Stock(v);
            Crew(v, (StaffJob.Hearth, 2, 2), (StaffJob.Waiter, 2, 2));
            v.Flip(out _);
            int wage = v.D.staff[1].wage;
            v.D.staff[1].work = VenueStaff.LevelWork[1] - 1;
            To(s, 14 * 60);
            Assert.AreEqual(1, v.D.staff[1].Level);
            Assert.AreEqual(5, v.D.staff[1].speed + v.D.staff[1].smile);
            Assert.Greater(v.D.staff[1].wage, wage);
        }

        [Test]
        public void SeekersChangeDaily()
        {
            var s = Rich();
            var v = Shop(s);
            var first = new List<WorkerData>(v.Seekers());
            Assert.AreEqual(VenueStaff.PoolSize, first.Count);
            Assert.AreSame(first[0], v.Seekers()[0]);
            Assert.AreEqual((int)StaffJob.Hearth, first[0].job);
            Assert.AreEqual((int)StaffJob.Waiter, first[1].job);
            s.Morning();
            Assert.AreNotSame(first[0], v.Seekers()[0]);
        }

        [Test]
        public void UnpaidWorkersAndRent()
        {
            var s = Rich();
            var v = Shop(s);
            s.Data.phase = (int)CareerPhase.Free;
            Crew(v, (StaffJob.Hearth, 3, 3), (StaffJob.Waiter, 3, 3));
            s.Data.money = 0;
            s.Morning();
            Assert.AreEqual(1, v.D.staff.Count, "günlük para tek yevmiyeye yeter");
            for (int i = 0; i < 14; i++) { s.Data.money = 0; s.Morning(); }
            Assert.IsTrue(v.Sealed);
            Assert.IsFalse(v.Flip(out var why));
            StringAssert.Contains("Kira", why);
            s.Data.money = 100000;
            Assert.IsTrue(v.PayRent());
            Assert.IsFalse(v.Sealed);
        }

        [Test]
        public void FightNeedsSomeoneToStepIn()
        {
            var s = Rich();
            var v = Shop(s);
            Stock(v);
            v.Present = true;
            v.Flip(out _);
            To(s, 19 * 60);
            v.Plan(VenueTrouble.Fight);
            v.D.troubleAt = v.D.clock;
            To(s, 19 * 60 + 60);
            while (s.Data.minute < 23 * 60 && !v.Troubled(VenueTrouble.Fight) && v.D.troubleStep < 3) To(s, s.Data.minute + 1);
            if (v.Troubled(VenueTrouble.Fight)) Assert.IsTrue(v.Calm());
            Assert.IsFalse(v.Troubled(VenueTrouble.Fight));
            Assert.IsFalse(v.Calm());
        }

        [Test]
        public void InspectorFinesDirtAndPraisesClean()
        {
            foreach (bool dirty in new[] { true, false })
            {
                var s = Rich();
                var v = Shop(s);
                v.Present = true;
                v.Flip(out _);
                To(s, 12 * 60);
                v.Plan(VenueTrouble.Inspector);
                v.D.troubleAt = v.D.clock + 1;
                v.D.dirt = dirty ? 80 : 5;
                long money = s.Money;
                To(s, 12 * 60 + 8);
                Assert.AreEqual(dirty ? Venue.DirtyFine : 0, money - s.Money);
            }
        }

        [Test]
        public void TabAndRacketAreAnswered()
        {
            var s = Rich();
            var v = Shop(s);
            v.Present = true;
            v.Flip(out _);
            To(s, 15 * 60);
            v.Plan(VenueTrouble.Tab);
            v.D.troubleAt = v.D.clock;
            To(s, 15 * 60 + 1);
            Assert.IsTrue(v.Asking);
            v.AnswerTab(true);
            Assert.AreEqual(1, v.D.tabs.Count);
            Assert.IsFalse(v.Asking);
            v.Plan(VenueTrouble.Racket);
            v.D.troubleAt = v.D.clock;
            To(s, 15 * 60 + 3);
            long money = s.Money;
            int asked = v.D.troubleSum;
            v.AnswerRacket(0);
            Assert.AreEqual(money - asked, s.Money);
            Assert.AreEqual(s.Data.day + 14, v.D.racketDay);
        }

        [Test]
        public void BlackoutStopsTheKitchen()
        {
            var s = Rich();
            var v = Shop(s);
            v.D.gear = 1 << VenueGear.ToastPress;
            Stock(v);
            v.Present = true;
            v.Flip(out _);
            To(s, 18 * 60);
            v.Plan(VenueTrouble.Blackout);
            v.D.troubleAt = v.D.clock;
            To(s, 18 * 60 + 1);
            Assert.IsTrue(v.Dark);
            Assert.IsFalse(v.CanFill(VenueMenu.Toast, out _));
            Assert.IsTrue(v.LightCandles());
            v.D.gear |= 1 << VenueGear.Generator;
            Assert.IsFalse(v.Dark);
        }

        [Test]
        public void SeizureTakesVenueGoodsFirst()
        {
            var s = Rich();
            var v = Shop(s);
            s.Data.goods.Add(CareerGoods.Car);
            v.D.gear = 1 << VenueGear.Doner | 1 << VenueGear.Hookahs | 1 << VenueGear.Generator;
            s.Data.money = 0;
            s.Data.day = 6;
            var report = s.Morning();
            Assert.AreEqual(CareerPhase.Playing, report.Phase);
            Assert.AreEqual(0, report.Seized.Count, "evdeki arabaya dokunulmaz");
            Assert.Greater(report.Taken.Count, 0);
            Assert.IsTrue(s.Owns(CareerGoods.Car));
        }

        [Test]
        public void DecorStaysInItsPlace()
        {
            var v = Shop(Rich());
            var plan = DecorPlan.Of(v.D);
            var all = new List<DecorItem>();
            var table = new DecorItem { id = 0, x = 0, z = -3 };
            Assert.IsTrue(plan.Fits(table, all, out _));
            all.Add(table);
            Assert.IsFalse(plan.Fits(new DecorItem { id = 0, x = 1, z = -3 }, all, out _), "masa üstüne masa");
            Assert.IsTrue(plan.Fits(new DecorItem { id = 5, x = 0, z = -3 }, all, out _), "halı masanın altına girer");
            Assert.IsFalse(plan.Fits(new DecorItem { id = 0, x = -5, z = -3 }, all, out _), "yan dükkân daha bizim değil");
            Assert.IsFalse(plan.Fits(new DecorItem { id = 19, x = DecorPlan.DoorX(v.Shop), z = -.8f }, all, out _), "kapı önü");
            var wall = plan.Walls[1];
            var art = new DecorItem { id = 9, x = wall.At, z = -4, y = 1.7f, yaw = wall.Yaw };
            Assert.IsTrue(plan.Fits(art, all, out var why), why);
            all.Add(art);
            Assert.IsFalse(plan.Fits(new DecorItem { id = 9, x = wall.At, z = -4.3f, y = 1.7f, yaw = wall.Yaw }, all, out _), "tablo üstüne tablo");
            v.D.grown = 1;
            Assert.IsTrue(DecorPlan.Of(v.D).Fits(new DecorItem { id = 0, x = -5, z = -3 }, all, out _));
        }

        [Test]
        public void DecorChangesNothingButLooks()
        {
            var s = Rich();
            var v = Shop(s);
            Stock(v);
            float before = v.Traffic;
            Assert.IsTrue(v.BuyFace(DecorFace.Floor, 4, out _));
            Assert.IsTrue(v.BuyDecor(new DecorItem { id = 20, x = -1.5f, z = -7 }, out _));
            Assert.AreEqual(before, v.Traffic);
            long money = s.Money;
            Assert.IsTrue(v.BuyFace(DecorFace.Floor, 0, out _));
            Assert.IsTrue(v.BuyFace(DecorFace.Floor, 4, out _));
            Assert.AreEqual(money, s.Money, "alınmış biçime dönmek bedava");
        }

        [Test]
        public void TableLimitFollowsGrowth()
        {
            var s = Rich();
            var v = Shop(s);
            while (v.TableCount < v.MaxTables) v.D.decor.items.Add(new DecorItem { id = 0 });
            Assert.IsFalse(v.CanBuyDecor(0, out _));
            Assert.IsTrue(v.Grow(0, out _));
            Assert.IsTrue(v.CanBuyDecor(0, out _));
        }
    }
}
