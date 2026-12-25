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

        [Test]
        public void TheTankLastsItsRangeAndAnEmptyOneStillCrawls()
        {
            for (int m = 0; m < CareerState.RideModels.Length; m++)
            {
                if (CareerState.RideModels[m].Range == 0) continue; // bisiklet yakmaz
                var r = new RideData { model = m };
                Assert.AreEqual(100, CareerState.Fuel(r), "eski kayıttaki motorun deposu dolu sayılır");
                CareerState.Roll(r, CareerState.RideModels[m].Range * 500);
                Assert.AreEqual(50, CareerState.Fuel(r), .01f);
                Assert.IsFalse(CareerState.Dry(r));
                Assert.AreEqual(CareerState.RideModels[m].Top, CareerState.TopSpeed(r));
                CareerState.Roll(r, CareerState.RideModels[m].Range * 600);
                Assert.IsTrue(CareerState.Dry(r));
                Assert.AreEqual(CareerState.ReserveSpeed, CareerState.TopSpeed(r));
            }
        }

        [Test]
        public void ABicycleNeverRunsDryAndTheScooterChargesOvernight()
        {
            var c = With(5000);
            Assert.IsTrue(c.BuyRide(3, 0, 0, 0, out _));
            Assert.IsTrue(c.BuyRide(4, 0, 0, 0, out _));
            RideData bike = c.RideOf(3), scooter = c.RideOf(4);
            CareerState.Roll(bike, 40000);
            CareerState.Roll(scooter, 40000);
            Assert.AreEqual(100, CareerState.Fuel(bike));
            Assert.IsFalse(CareerState.Dry(bike));
            Assert.IsTrue(CareerState.Dry(scooter));
            Assert.AreEqual(0, CareerState.FillPrice(scooter), "pompa scooter'a yaramaz");
            c.Morning();
            Assert.AreEqual(100, CareerState.Fuel(scooter));
            // Plakaları yoktur: yazılan plaka ne ödenir ne kalır.
            var look = new RideLook(scooter) { Plate = "34 KAY 34" };
            Assert.AreEqual(0, CareerState.WorkshopPrice(scooter, look));
        }

        [Test]
        public void RidesGetDearerWithSpeedAndLuxuryCarsKeepSaneBills()
        {
            Assert.AreEqual(10, CareerState.RideModels.Length);
            int lux = 0;
            foreach (var kind in new[] { RideKind.Motor, RideKind.Car })
            {
                RideModel was = null;
                foreach (var m in CareerState.RideModels)
                {
                    if (m.Kind != kind) continue;
                    if (was != null) { Assert.Greater(m.Price, was.Price); Assert.Greater(m.Top, was.Top); }
                    was = m;
                    if (m.Lux) lux++;
                    Assert.IsTrue(m.Petrol && m.Plated && m.Plate.Length > 0, m.Name);
                }
            }
            Assert.AreEqual(3, lux, "galeride üç araba durur");
            for (int i = 0; i < CareerState.RideModels.Length; i++)
            {
                var m = CareerState.RideModels[i];
                int fix = CareerState.RepairPrice(new RideData { model = i, wear = 100 });
                Assert.LessOrEqual(fix, m.Price * .2f + 50, m.Name);
                Assert.Less(fix, 40000, m.Name);
            }
        }

        [Test]
        public void RefuelFillsTheTankOrWhatTheMoneyBuys()
        {
            var c = With(8000);
            c.BuyRide(0, 0, 0, 0, out _);
            var r = c.RideOf(0);
            r.burnt = 100;
            Assert.AreEqual(240, CareerState.FillPrice(r));
            c.Data.money = 60;
            var (litres, paid) = c.Refuel(r);
            Assert.AreEqual((2f, 60), (litres, paid));
            Assert.AreEqual(25, CareerState.Fuel(r), .01f);
            Assert.AreEqual((0f, 0), c.Refuel(r), "parasız yakıt yok");
            c.Data.money = 500;
            (litres, paid) = c.Refuel(r);
            Assert.AreEqual(180, paid);
            Assert.AreEqual(6, litres, .01f);
            Assert.AreEqual((0f, 320L), (r.burnt, c.Money));
            Assert.AreEqual((0f, 0), c.Refuel(r), "dolu depoya para alınmaz");
            // Tabanca erken bırakılırsa akan kadar ödenir.
            r.burnt = 100;
            Assert.AreEqual((3f, 90), c.Refuel(r, 3));
            Assert.AreEqual((37.5f, 230L), (CareerState.Fuel(r), c.Money));
        }

        [Test]
        public void FetchedRideHasSomeFuelAndTheGarageIsFree()
        {
            var c = With(7500);
            c.BuyRide(0, 0, 0, 0, out _);
            var r = c.RideOf(0);
            r.burnt = 100;
            Assert.AreEqual(0, c.Money);
            Assert.IsFalse(c.FetchRide(r, 1, 1, 0));
            Assert.IsTrue(c.FetchRide(r, 1, 1, 0, free: true));
            Assert.AreEqual(CareerState.FetchedFuel, CareerState.Fuel(r));
        }

        [TestCase("34 abc 07", "34 ABC 07")]
        [TestCase("  istanbul  ağa", "İSTANBUL")]
        [TestCase("k@ra-ş!m.şek", "KRAŞMŞEK")]
        [TestCase("ılıca", "ILICA")]
        [TestCase("1234567890123", "123456789")]
        [TestCase("a", null)]
        [TestCase("   ", null)]
        [TestCase(null, null)]
        public void PlatesAreCleaned(string typed, string plate) => Assert.AreEqual(plate, CareerState.CleanPlate(typed));

        [Test]
        public void WorkshopChargesOnlyWhatChanges()
        {
            var c = With(20000);
            c.BuyRide(1, 0, 0, 0, out _);
            c.Data.money = 5000;
            var r = c.RideOf(1);
            var look = new RideLook(r);
            Assert.AreEqual(0, CareerState.WorkshopPrice(r, look));
            Assert.IsFalse(c.Restyle(r, look), "değişen bir şey yok");
            (look.Paint, look.Neon, look.Plate) = (3, 2, "kaptan 1");
            int price = CareerState.PaintPrice(1) + CareerState.NeonPrice(1) + CareerState.PlatePrice;
            Assert.AreEqual(price, CareerState.WorkshopPrice(r, look));
            Assert.IsTrue(c.Restyle(r, look));
            Assert.AreEqual(5000 - price, c.Money);
            Assert.AreEqual((3, 0, 2, "KAPTAN 1"), (r.paint, r.stripe, r.neon, r.plate));
            Assert.AreEqual(CareerState.RidePaints[2].Rgb, new RideLook(r).PaintRgb);
            // Neonu sökmek bedava; fabrika plakasına dönmek plaka parasıdır.
            look = new RideLook(r) { Neon = 0 };
            long had = c.Money;
            Assert.IsTrue(c.Restyle(r, look));
            Assert.AreEqual(had, c.Money);
            look.Plate = "";
            Assert.IsTrue(c.Restyle(r, look));
            Assert.AreEqual(had - CareerState.PlatePrice, c.Money);
            Assert.AreEqual(CareerState.RideModels[1].Plate, CareerState.PlateOf(r));
            r.plate = "";
            Assert.AreEqual(CareerState.RideModels[1].Plate, CareerState.PlateOf(r), "kayıt boş plakayı null değil boş yazar");
            Assert.IsTrue(new RideLook { Paint = 99, Neon = -3, Plate = "<b>çok uzun plaka</b>" }.Clean().Equals(new RideLook { Plate = "BÇOK UZUN" }));
            // Para yetmezse hiçbir şey değişmez.
            c.Data.money = 10;
            look.Stripe = 5;
            Assert.IsFalse(c.Restyle(r, look));
            Assert.AreEqual(0, r.stripe);
            Assert.AreEqual(10, c.Money);
        }

        [Test]
        public void MarketGoodsGoIntoTheBag()
        {
            var c = With(1000);
            foreach (int dish in Dishes.Market)
            {
                long had = c.Money;
                Assert.IsNotNull(c.BuyDish(dish, true));
                Assert.AreEqual(had - Dishes.All[dish].Price, c.Money);
                Assert.AreEqual(1, dish == Dishes.Cigarettes ? c.Smokes / CareerState.SmokesPerPack : c.BagCount(dish), Dishes.All[dish].Name);
            }
            c.Data.money = 1000;
            while (c.BagTotal < CareerState.BagLimit) c.BuyDish(Dishes.Water, true);
            Assert.IsNull(c.BuyDish(Dishes.Water, true));
            Assert.IsNotNull(c.BuyDish(Dishes.Water), "tezgâhta hemen içilir, çanta sorulmaz");
        }
    }
}
