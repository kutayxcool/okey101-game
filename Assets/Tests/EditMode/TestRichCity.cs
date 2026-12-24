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
            const float x = RichCity.Home;
            Assert.AreEqual(CareerPlace.Home, RichCity.District(CareerPlace.Home, x, RichCity.Border - 2));
            Assert.AreEqual(CareerPlace.Meydan, RichCity.District(CareerPlace.Home, x, RichCity.Border - 5));
            Assert.AreEqual(CareerPlace.Meydan, RichCity.District(CareerPlace.Meydan, x, RichCity.Border + 2));
            Assert.AreEqual(CareerPlace.Home, RichCity.District(CareerPlace.Meydan, x, RichCity.Border + 5));
            Assert.AreEqual("Bizim Sokak", RichCity.NameAt(RichCity.Home, -100));
            Assert.AreEqual("Bahçe Sokağı", RichCity.NameAt(RichCity.West + 2, -100));
            Assert.AreEqual("Çınaraltı Caddesi", RichCity.NameAt(-60, RichCity.South));
            Assert.AreEqual("Sahil Yolu", RichCity.NameAt(-60, RichCity.Coast + 1));
            Assert.AreEqual("Altın Cadde", RichCity.NameAt(60, RichCity.South));
        }

        [Test]
        public void EverySpotLiesInItsOwnDistrict()
        {
            foreach (var s in RichCity.Spots)
                foreach (var from in new[] { CareerPlace.Home, CareerPlace.Beylerbeyi, CareerPlace.Meydan, CareerPlace.RiskRich, CareerPlace.Fener })
                    if (RichCity.Away(from, s.X, s.Z) > 4 || from == s.District) Assert.AreEqual(s.District, RichCity.District(from, s.X, s.Z), s.Name);
        }

        [Test]
        public void SkySharesAddUpAndMoveSmoothlyAlongEveryRoad()
        {
            foreach (var r in RichCity.Roads)
            {
                var (ax, az) = RichCity.Nodes[r.A];
                var (bx, bz) = RichCity.Nodes[r.B];
                float len = (float)System.Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
                var last = new float[(int)CareerPlace.Cell];
                for (int i = 0; i <= (int)len; i++)
                {
                    float x = ax + (bx - ax) * i / len, z = az + (bz - az) * i / len, sum = 0;
                    for (var p = CareerPlace.Home; p < CareerPlace.Cell; p++)
                    {
                        float k = RichCity.Share(p, x, z);
                        sum += k;
                        if (i > 0) Assert.Less(System.Math.Abs(k - last[(int)p]), .06f, $"{r.Name} {x:F0},{z:F0} {p}");
                        last[(int)p] = k;
                    }
                    Assert.AreEqual(1, sum, .001f);
                }
            }
            Assert.AreEqual(1, RichCity.Share(CareerPlace.Home, 0, 0), .001f, "evin içinde yalnız mahallenin göğü");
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
            Assert.IsTrue(c.Stroll(CareerPlace.Fener));
            Assert.IsTrue(c.Stroll(CareerPlace.Home));
            Assert.IsFalse(c.Stroll(CareerPlace.Cell));
            c.Data.place = (int)CareerPlace.Cell;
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
