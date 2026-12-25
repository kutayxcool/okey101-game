using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Paket servis: sipariş, kurye, oyuncunun eliyle teslim, gecikme ve iptal.
    public class TestCourier
    {
        static (CareerState s, Venue v) Shop(bool gear = true, bool open = true, params (StaffJob job, int speed, int smile)[] crew)
        {
            var s = new CareerState(new CareerData { money = 2000000 });
            s.SeedVenues(7);
            s.Data.phone.model = 1;
            var v = s.BuyVenue(VenueKind.Kiraathane, 0, 1, out var why);
            Assert.IsNotNull(v, why);
            for (int i = 0; i < VenueMenu.Count; i++) v.D.stock[i] = 280;
            if (gear) Assert.IsTrue(v.BuyGear(VenueGear.Courier, out why), why);
            int n = 0;
            foreach (var (job, speed, smile) in crew)
            {
                var w = new WorkerData { name = "İşçi " + n++, job = (int)job, speed = speed, smile = smile, wage = Venue.WageFor(job, speed, smile) };
                v.Seekers();
                v.D.pool.Add(w);
                Assert.IsTrue(v.Hire(w, out why), why);
            }
            To(s, 9 * 60);
            if (open) Assert.IsTrue(v.Flip(out why), why);
            return (s, v);
        }

        static void To(CareerState s, float minute)
        {
            while (s.Data.minute < minute) { s.Pass(Math.Min(.5f, minute - s.Data.minute)); s.RunVenues(); }
        }

        static readonly (StaffJob, int, int)[] team = { (StaffJob.Hearth, 4, 3), (StaffJob.Waiter, 4, 3), (StaffJob.Waiter, 3, 3), (StaffJob.Courier, 3, 3) };

        [Test]
        public void NoGearMeansNoOrders()
        {
            var (s, v) = Shop(false, true, (StaffJob.Hearth, 4, 3), (StaffJob.Waiter, 4, 3));
            Assert.IsFalse(v.HasPost);
            CollectionAssert.DoesNotContain(VenueStaff.JobsAt(v), StaffJob.Courier);
            To(s, 14 * 60);
            Assert.AreEqual(0, v.Post.next);
        }

        [Test]
        public void SetBringsACourierToTheDoorSameDay()
        {
            var (s, v) = Shop(false);
            v.Seekers();
            Assert.IsTrue(v.BuyGear(VenueGear.Courier, out _));
            Assert.IsTrue(v.Seekers().Any(w => w.job == (int)StaffJob.Courier));
            CollectionAssert.Contains(VenueStaff.JobsAt(v), StaffJob.Courier);
        }

        [Test]
        public void NobodyToCarryMeansPhoneStaysQuiet()
        {
            var (s, v) = Shop(true, true, (StaffJob.Hearth, 4, 3), (StaffJob.Waiter, 4, 3));
            Assert.IsFalse(v.PostOpen);
            To(s, 14 * 60);
            Assert.AreEqual(0, v.Post.next);
            v.Present = true;
            Assert.IsTrue(v.PostOpen);
            v.D.post.off = true;
            Assert.IsFalse(v.PostOpen);
        }

        [Test]
        public void CourierDeliversThroughTheDay()
        {
            var (s, v) = Shop(true, true, team);
            float rating = v.D.rating;
            To(s, 20 * 60);
            var p = v.Post;
            Assert.Greater(p.done, 8);
            Assert.Less(p.lost + p.late, p.done / 3 + 2, "Tek kurye çoğunu vaktinde götürür.");
            Assert.AreEqual(p.done, v.D.today.posts);
            Assert.Greater(p.sales, p.done * 40);
            Assert.AreEqual(p.next, p.done + p.lost + p.drops.Count, "Hiçbir sipariş kaybolmaz.");
            Assert.LessOrEqual(p.drops.Count, v.PostRoom);
            Assert.IsTrue(p.drops.All(d => d.items.All(i => i != VenueMenu.Hookah && !VenueMenu.All[i].NeedsCook)), "Aşçı yokken sıcak yemek istenmez.");
        }

        [Test]
        public void OrderTakesItsGoodsFromTheShelf()
        {
            var (s, v) = Shop(true, false);
            v.Present = true;
            v.D.pot = 10;
            var d = new DropData { id = 1, door = 2, items = new[] { VenueMenu.Tea, VenueMenu.Tea, VenueMenu.Simit }, since = v.Now, until = v.Now + 30, bill = 100 };
            v.D.post.drops.Add(d);
            Assert.AreEqual("2 çay, simit", Venue.DropText(d));
            int simit = v.D.stock[VenueMenu.Simit];
            Assert.IsTrue(v.TakeParcel(d, out var why), why);
            Assert.AreEqual(8, v.D.pot);
            Assert.AreEqual(simit - 1, v.D.stock[VenueMenu.Simit]);
            Assert.AreSame(d, v.Parcel);
            var other = new DropData { id = 2, door = 3, items = new[] { VenueMenu.Soda }, since = v.Now, until = v.Now + 30, bill = 60 };
            v.D.post.drops.Add(other);
            Assert.IsFalse(v.TakeParcel(other, out why));
            StringAssert.Contains("elindeki", why);
            long money = s.Money, till = v.D.till;
            int tip = v.HandOver(d);
            Assert.Greater(tip, 0);
            Assert.AreEqual(money + tip, s.Money);
            Assert.AreEqual(till + 100, v.D.till);
            Assert.AreEqual(0, v.HandOver(d), "Aynı paket iki kez verilemez.");
            Assert.AreEqual(1, v.Post.done);
        }

        [Test]
        public void MissingGoodsStopThePacking()
        {
            var (s, v) = Shop(true, false);
            var d = new DropData { id = 1, items = new[] { VenueMenu.Tea, VenueMenu.Soda }, since = v.Now, until = v.Now + 30, bill = 90 };
            v.D.post.drops.Add(d);
            v.D.pot = 0;
            v.D.brewAt = 0;
            Assert.IsFalse(v.CanPack(d, out var why));
            StringAssert.Contains("demle", why);
            v.D.pot = 3;
            v.D.stock[VenueMenu.Soda] = 0;
            Assert.IsFalse(v.CanPack(d, out why));
            StringAssert.Contains("Soda bitti", why);
            Assert.AreEqual(3, v.D.pot, "Yarım paket mal harcamaz.");
        }

        [Test]
        public void WaitingTooLongCancelsAndHurts()
        {
            var (s, v) = Shop(true, true);
            v.Present = true;
            var d = new DropData { id = 1, items = new[] { VenueMenu.Soda }, since = v.Now, until = v.Now + 30, bill = 60 };
            v.D.post.drops.Add(d);
            v.D.post.off = true;
            float rating = v.D.rating = 60;
            v.D.open = false;
            To(s, s.Data.minute + 32);
            Assert.AreEqual(1, v.Post.lost);
            Assert.IsEmpty(v.Post.drops);
            Assert.Less(v.D.rating, rating);
        }

        [Test]
        public void LateParcelPaysNoTipAndNoFee()
        {
            var (s, v) = Shop(true, false);
            v.D.post.off = true;
            var d = new DropData { id = 1, items = new[] { VenueMenu.Soda }, since = v.Now, until = v.Now + 30, bill = 60 };
            v.D.post.drops.Add(d);
            Assert.IsTrue(v.TakeParcel(d, out _));
            To(s, s.Data.minute + 35);
            long till = v.D.till, money = s.Money;
            Assert.AreEqual(0, v.HandOver(d));
            Assert.AreEqual(money, s.Money);
            Assert.AreEqual(till + 60 - Venue.DeliveryFee, v.D.till);
            Assert.AreEqual(1, v.Post.late);
        }

        [Test]
        public void FiredCourierLeavesTheOrderWaiting()
        {
            var (s, v) = Shop(true, true, team);
            for (int m = 9 * 60; m < 20 * 60 && !v.Crew.Any(w => w.Task == StaffTask.Ride); m++) To(s, m);
            var rider = v.Crew.First(w => w.Task == StaffTask.Ride);
            var drop = rider.Drop;
            Assert.IsNotNull(drop);
            v.Fire(rider.Data);
            Assert.AreEqual((int)DropStep.Asked, drop.step);
        }

        [Test]
        public void NightClearsTheShelf()
        {
            var (s, v) = Shop(true, true, team);
            To(s, 23 * 60);
            v.D.post.drops.Add(new DropData { id = 999, items = new[] { VenueMenu.Soda }, since = v.Now, until = v.Now + 500, bill = 60, step = (int)DropStep.Held });
            To(s, Venue.CloseAt + 1);
            Assert.IsEmpty(v.Post.drops);
        }

        [Test]
        public void OldSaveOpensWithoutPost()
        {
            var s = new CareerState(new CareerData { money = 2000000 });
            s.Data.phone.model = 1;
            var v = s.BuyVenue(VenueKind.Kiraathane, 0, 0, out _);
            v.D.post = null;
            var again = new Venue(v.D, s, new Random(3));
            Assert.IsNotNull(again.Post);
            Assert.IsFalse(again.HasPost);
        }
    }
}
