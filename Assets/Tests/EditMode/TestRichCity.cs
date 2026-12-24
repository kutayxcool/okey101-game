using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestRichCity
    {
        static CareerState With(long money)
        {
            var c = new CareerState();
            c.Data.money = money;
            return c;
        }

        [Test]
        public void EveryPlaceIsReachableAlongTheRoads()
        {
            foreach (var a in RichCity.Spots)
                foreach (var b in RichCity.Spots)
                {
                    var way = RichCity.Route(a.X, a.Z, b.X, b.Z);
                    Assert.AreEqual((a.X, a.Z), way[0]);
                    if (a.Name == b.Name) continue;
                    Assert.AreEqual((b.X, b.Z), way[^1], a.Name + " → " + b.Name);
                    float straight = (float)System.Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
                    Assert.GreaterOrEqual(RichCity.Length(way), straight - .01f);
                    // Aradaki her köşe bir kavşaktır ya da yolun üstündedir.
                    foreach (var (x, z) in way.Skip(1).Take(way.Count - 2))
                    {
                        RichCity.Nearest(x, z, out var px, out var pz);
                        Assert.Less(System.Math.Abs(x - px) + System.Math.Abs(z - pz), .05f);
                    }
                }
        }

        [Test]
        public void RouteTakesTheShortSideOfTheRing()
        {
            var home = RichCity.Spots[(int)RichCity.Place.Home];
            var square = RichCity.Spots[(int)RichCity.Place.Square];
            var way = RichCity.Route(home.X, home.Z, square.X, square.Z);
            // Bizim Sokak'tan güneye, caddeden batıya: Bahçe Sokağı'na girmez.
            Assert.IsTrue(way.Any(p => p.x == RichCity.Home && p.z == RichCity.South));
            Assert.IsFalse(way.Any(p => p.x == RichCity.West));
            Assert.Less(RichCity.Length(way), 270);
        }

        [Test]
        public void DistrictChangesAtTheBorderWithoutFlicker()
        {
            Assert.AreEqual(CareerPlace.Home, RichCity.District(CareerPlace.Home, RichCity.Border - 2));
            Assert.AreEqual(CareerPlace.Meydan, RichCity.District(CareerPlace.Home, RichCity.Border - 5));
            Assert.AreEqual(CareerPlace.Meydan, RichCity.District(CareerPlace.Meydan, RichCity.Border + 2));
            Assert.AreEqual(CareerPlace.Home, RichCity.District(CareerPlace.Meydan, RichCity.Border + 5));
            Assert.AreEqual("Bizim Sokak", RichCity.NameAt(RichCity.Home, -100));
            Assert.AreEqual("Bahçe Sokağı", RichCity.NameAt(RichCity.West + 2, -100));
            Assert.AreEqual("Çınaraltı Caddesi", RichCity.NameAt(-60, RichCity.South));
        }

        [Test]
        public void StrollingIsFreeButOnlyBetweenJoinedDistricts()
        {
            var c = With(500);
            float minute = c.Data.minute;
            Assert.IsTrue(c.Stroll(CareerPlace.Meydan));
            Assert.AreEqual(CareerPlace.Meydan, c.Place);
            Assert.AreEqual(500, c.Money);
            Assert.AreEqual(minute, c.Data.minute);
            Assert.IsFalse(c.Stroll(CareerPlace.Meydan));
            Assert.IsFalse(c.Stroll(CareerPlace.Fener));
            Assert.IsTrue(c.Stroll(CareerPlace.Home));
            c.Data.place = (int)CareerPlace.Fener;
            Assert.IsFalse(c.Stroll(CareerPlace.Home));
        }

        [Test]
        public void BuyingRepairingAndSellingARide()
        {
            var c = With(7499);
            Assert.IsFalse(c.BuyRide(0, 1, 2, 90, out var why));
            StringAssert.Contains("1", why);
            c.Data.money = 9000;
            Assert.IsTrue(c.BuyRide(0, 1, 2, 90, out _));
            Assert.AreEqual(1500, c.Money);
            Assert.IsFalse(c.BuyRide(0, 1, 2, 90, out _), "aynı motor iki kez alınmaz");
            var r = c.RideOf(0);
            Assert.AreEqual((1f, 2f, 90f), (r.x, r.z, r.yaw));
            r.wear = 100;
            Assert.AreEqual(1500, CareerState.RepairPrice(r));
            Assert.Less(CareerState.TopSpeed(r), CareerState.RideModels[0].Top * .4f);
            Assert.IsTrue(c.RepairRide(r));
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(0, CareerState.RepairPrice(r));
            Assert.AreEqual(CareerState.RideModels[0].Top, CareerState.TopSpeed(r));
            Assert.AreEqual(3750, CareerState.ResalePrice(r));
            Assert.IsTrue(c.SellRide(r));
            Assert.AreEqual(3750, c.Money);
            Assert.IsNull(c.RideOf(0));
            Assert.IsFalse(c.SellRide(r));
        }

        [Test]
        public void FetchingCostsAndMovesTheRide()
        {
            var c = With(8000);
            c.BuyRide(0, 50, 60, 0, out _);
            var r = c.RideOf(0);
            c.Data.money = CareerState.FetchPrice - 1;
            Assert.IsFalse(c.FetchRide(r, 1, 2, 180));
            c.Data.money = CareerState.FetchPrice;
            Assert.IsTrue(c.FetchRide(r, 1, 2, 180));
            Assert.AreEqual((1f, 2f, 180f), (r.x, r.z, r.yaw));
            Assert.AreEqual(0, c.Money);
        }

        [Test]
        public void CrashesHurtWithSpeedAndGentleTouchesDoNot()
        {
            var r = new RideData();
            Assert.AreEqual(0, CareerState.Crash(r, 2.5f));
            float slow = CareerState.Crash(r, 6), quick = CareerState.Crash(r, 15);
            Assert.Greater(slow, 0);
            Assert.Greater(quick, slow * 3);
            for (int i = 0; i < 9; i++) CareerState.Crash(r, 30);
            Assert.AreEqual(100, r.wear);
            var far = new RideData();
            CareerState.Roll(far, 50000);
            Assert.AreEqual(20, far.wear, .1f);
        }
    }
}
