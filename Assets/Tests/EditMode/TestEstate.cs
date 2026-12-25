using System;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Emlak: evler, satılık işyerleri, kasa, arıza ve haciz.
    public class TestEstate
    {
        static CareerState With(long money = 10000000)
        {
            var c = new CareerState();
            c.Data.money = money;
            return c;
        }

        [Test]
        public void HomesAreBoughtMovedIntoAndSold()
        {
            var c = With(89999);
            Assert.IsFalse(c.BuyHome(HomeKind.Small, out var why));
            StringAssert.Contains("daha lazım", why);
            Assert.AreEqual(CareerPlace.Home, c.HomePlace);
            c.Data.money = 1000000;
            int fame = c.Data.fame;
            Assert.IsTrue(c.BuyHome(HomeKind.Small, out _));
            Assert.AreEqual(910000, c.Money);
            Assert.AreEqual(HomeKind.Small, c.Living, "yeni ev alınca oraya taşınılır");
            Assert.Greater(c.Data.fame, fame);
            Assert.IsFalse(c.BuyHome(HomeKind.Small, out _), "aynı ev iki kez alınmaz");
            Assert.IsTrue(c.BuyHome(HomeKind.Garden, out _));
            Assert.IsTrue(c.MoveTo(HomeKind.Flat));
            Assert.AreEqual(CareerPlace.Home, c.HomePlace);
            Assert.IsTrue(c.MoveTo(HomeKind.Garden));
            Assert.AreEqual(CareerPlace.Fener, c.HomePlace);
            long before = c.Money;
            Assert.IsTrue(c.SellHome(HomeKind.Garden));
            Assert.AreEqual(before + 315000, c.Money);
            Assert.AreEqual(HomeKind.Flat, c.Living, "satılan evde oturulmaz");
            Assert.IsFalse(c.SellHome(HomeKind.Flat));
        }

        [Test]
        public void MorningStartsInTheHomeYouLiveIn()
        {
            var c = With();
            c.BuyHome(HomeKind.Villa, out _);
            var m = c.Morning();
            Assert.AreEqual(CareerPlace.Fener, c.Place);
            Assert.AreEqual(CareerState.RestedMinute, c.Data.minute);
            Assert.GreaterOrEqual(m.Fame, 4);
            Assert.IsTrue(c.Snack());
            Assert.IsFalse(c.Snack(), "dolap günde bir öğün verir");
            c.Morning();
            Assert.IsTrue(c.SnackReady);
        }

        [Test]
        public void PartiesAreWeeklyAndInTheEvening()
        {
            var c = With();
            Assert.IsFalse(c.CanParty(out _));
            c.BuyHome(HomeKind.Villa, out _);
            c.Data.minute = 12 * 60;
            Assert.IsFalse(c.CanParty(out _), "gündüz davet verilmez");
            c.Data.minute = 19 * 60;
            int fame = c.Data.fame;
            long money = c.Money;
            Assert.IsTrue(c.Party(out _));
            Assert.AreEqual(money - CareerState.PartyPrice, c.Money);
            Assert.AreEqual(fame + CareerState.PartyFame, c.Data.fame);
            Assert.AreEqual(21 * 60, c.Data.minute, 1);
            Assert.IsFalse(c.CanParty(out _));
        }

        [Test]
        public void FirmsFillTheirTillAndStopWhenFull()
        {
            var c = With();
            c.Data.phase = (int)CareerPhase.Free;
            Assert.IsTrue(c.BuyFirm(FirmKind.Station, out _));
            Assert.IsFalse(c.BuyFirm(FirmKind.Station, out _));
            var f = c.FirmOf(FirmKind.Station);
            c.Morning();
            Assert.Greater(f.till, 0);
            Assert.AreEqual(f.last, f.till);
            for (int i = 0; i < 8; i++) c.Morning();
            Assert.AreEqual(CareerState.TillLimit(f), f.till);
            long before = c.Money, till = f.till;
            Assert.AreEqual(till - (long)(till * CareerState.CourierCut), c.CollectTill(f, true));
            Assert.AreEqual(before + f.earned, c.Money);
            Assert.AreEqual(0, c.CollectTill(f, false), "boş kasadan para çıkmaz");
        }

        [Test]
        public void AFirmPaysForItselfInAFewWeeks()
        {
            foreach (FirmKind kind in Enum.GetValues(typeof(FirmKind)))
            {
                var c = With(100000000);
                c.Data.phase = (int)CareerPhase.Free;
                c.BuyFirm(kind, out _);
                var f = c.FirmOf(kind);
                int days = 0;
                while (f.earned < CareerState.Firms[(int)kind].Price && days < 200)
                {
                    c.Morning();
                    if (f.trouble > 0) Assert.IsTrue(c.FixFirm(f));
                    c.CollectTill(f, false);
                    days++;
                }
                Assert.That(days, Is.InRange(28, 60), $"{kind} {days} günde parasını çıkardı");
            }
        }

        [Test]
        public void TroubleHalvesTheTakeUntilItIsFixed()
        {
            var c = With();
            c.Data.phase = (int)CareerPhase.Free;
            c.BuyFirm(FirmKind.Cabs, out _);
            var f = c.FirmOf(FirmKind.Cabs);
            int troubles = 0;
            for (int i = 0; i < 120; i++)
            {
                bool had = f.trouble > 0;
                c.Morning();
                c.CollectTill(f, false);
                if (!had && f.trouble > 0) { troubles++; Assert.IsNotNull(CareerState.TroubleOf(f)); }
            }
            Assert.That(troubles, Is.InRange(3, 20));
            f.trouble = 1;
            long money = c.Money;
            Assert.IsTrue(c.FixFirm(f));
            Assert.AreEqual(money - CareerState.FixPrice(f), c.Money);
            Assert.IsFalse(c.FixFirm(f));
        }

        [Test]
        public void UpgradesRaiseIncomeAndResale()
        {
            var c = With();
            c.BuyFirm(FirmKind.Gallery, out _);
            var f = c.FirmOf(FirmKind.Gallery);
            long worth = CareerState.Resale(f);
            int daily = CareerState.DailyOf(FirmKind.Gallery, 0);
            Assert.IsTrue(c.UpgradeFirm(f));
            Assert.IsTrue(c.UpgradeFirm(f));
            Assert.IsFalse(c.UpgradeFirm(f));
            Assert.Greater(CareerState.DailyOf(FirmKind.Gallery, f.level), daily * 1.5f);
            Assert.Greater(CareerState.Resale(f), worth);
        }

        [Test]
        public void OwnersGetTheirPerks()
        {
            var c = With();
            var ride = new RideData { model = 0, burnt = 60 };
            c.Rides.Add(ride);
            int lux = c.RidePrice(7);
            Assert.AreEqual(CareerState.RideModels[7].Price, lux);
            c.BuyFirm(FirmKind.Station, out _);
            c.BuyFirm(FirmKind.Gallery, out _);
            c.BuyFirm(FirmKind.Cabs, out _);
            long before = c.Money;
            var (litres, paid) = c.Refuel(ride);
            Assert.Greater(litres, 0);
            Assert.AreEqual(0, paid);
            Assert.AreEqual(before, c.Money);
            Assert.AreEqual(0, ride.burnt);
            Assert.Less(c.RidePrice(7), lux);
            Assert.AreEqual(CareerState.RideModels[0].Price, c.RidePrice(0), "ikinci elde indirim yok");
            Assert.AreEqual(0, c.CabPrice);
            Assert.AreEqual(0, c.CabShare);
        }

        [Test]
        public void TheBailiffTakesPropertyBeforeTheCareerEnds()
        {
            var c = With();
            c.BuyFirm(FirmKind.Cabs, out _);
            c.BuyHome(HomeKind.Small, out _);
            c.Data.money = 0;
            c.Data.day = 6;
            var m = c.Morning();
            Assert.IsTrue(c.Running);
            Assert.AreEqual(1, m.Taken.Count);
            Assert.IsNull(c.FirmOf(FirmKind.Cabs), "önce işyeri gider");
            Assert.IsTrue(c.OwnsHome(HomeKind.Small));
            Assert.Greater(c.Money, 0, "artan para cebe girer");
        }

        [Test]
        public void NewPlacesStandOnTheirRoad()
        {
            foreach (var place in new[] { RichCity.Place.Estate, RichCity.Place.Small, RichCity.Place.Garden, RichCity.Place.Villa })
            {
                var s = RichCity.Spots[(int)place];
                RichCity.Nearest(s.X, s.Z, out float x, out float z, true);
                Assert.AreEqual(RichCity.East, x, .1f, s.Name);
                Assert.AreEqual(CareerPlace.Fener, s.District);
                Assert.AreEqual(0, RichCity.Away(CareerPlace.Fener, s.X, s.Z), s.Name);
            }
        }
    }
}
