using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestBazaar
    {
        static CareerState New(long money = 100000)
        {
            var s = new CareerState();
            s.Data.money = money;
            return s;
        }

        [Test]
        public void GoldPriceStaysInBandAndMoves()
        {
            var s = New();
            int low = int.MaxValue, high = 0, still = 0;
            for (int d = 0; d < 400; d++)
            {
                int p = s.GoldPrice(d);
                Assert.That(p, Is.EqualTo(s.GoldPrice(d)));
                if (p < low) low = p;
                if (p > high) high = p;
                if (d > 0 && p == s.GoldPrice(d - 1)) still++;
            }
            Assert.That(low, Is.InRange(60, 88));
            Assert.That(high, Is.InRange(112, 145));
            Assert.That(still, Is.LessThan(60));
        }

        [Test]
        public void GoldBuysAndSellsWithSpread()
        {
            var s = New(1000000);
            Assert.That(s.GoldBuy, Is.GreaterThan(s.GoldSell));
            long before = s.Money;
            Assert.That(s.BuyGold(100), Is.True);
            Assert.That(s.Money, Is.EqualTo(before - 100L * s.GoldBuy));
            Assert.That(s.Bazaar.paid, Is.EqualTo(100L * s.GoldBuy));
            Assert.That(s.SellGold(40), Is.EqualTo(40L * s.GoldSell));
            Assert.That(s.Bazaar.gold, Is.EqualTo(60));
            Assert.That(s.SellGold(999), Is.EqualTo(60L * s.GoldSell));
            Assert.That(s.Bazaar.gold, Is.Zero);
            Assert.That(s.Bazaar.paid, Is.Zero);
            Assert.That(s.SellGold(1), Is.Zero);
            Assert.That(s.Money, Is.LessThan(before));
        }

        [Test]
        public void GoldNeedsMoneyAndRoom()
        {
            var s = New(50);
            Assert.That(s.BuyGold(1), Is.False);
            s.Data.money = 100000000;
            Assert.That(s.BuyGold(CareerState.GoldLimit), Is.True);
            Assert.That(s.BuyGold(1), Is.False);
        }

        [Test]
        public void RumourIsRightThreeTimesInFour()
        {
            var s = New();
            int right = 0;
            for (int d = 0; d < 400; d++)
            {
                s.Data.day = d;
                if (s.GoldRumour() == s.GoldPrice(d + 1) >= s.GoldPrice(d)) right++;
            }
            Assert.That(right / 400f, Is.InRange(.66f, .84f));
        }

        [Test]
        public void RugTeaIsOnceADay()
        {
            var s = New();
            Assert.That(s.RugTea(), Is.True);
            Assert.That(s.RugTea(), Is.False);
            s.Data.day++;
            Assert.That(s.RugTea(), Is.True);
        }

        [Test]
        public void HintPointsToNearestMissingStone()
        {
            var s = New(1000);
            float Far(int i) => System.Math.Abs(i - 12.2f);
            Assert.That(s.BuyHint(Far), Is.EqualTo(12));
            Assert.That(s.Money, Is.EqualTo(1000 - CareerState.HintPrice));
            // Aynı ipucu taş bulunana dek bedava tekrarlanır.
            Assert.That(s.BuyHint(i => i), Is.EqualTo(12));
            Assert.That(s.Money, Is.EqualTo(1000 - CareerState.HintPrice));
            s.FindStone(12);
            Assert.That(s.BuyHint(Far), Is.EqualTo(13).Or.EqualTo(11));
        }

        [Test]
        public void BottlesFillTheBagAndSell()
        {
            var s = New(0);
            for (int i = 0; i < CareerState.BottleBag; i++) Assert.That(s.TakeBottle(i), Is.True);
            Assert.That(s.TakeBottle(0), Is.False);
            Assert.That(s.TakeBottle(30), Is.False, "çuval dolu");
            Assert.That(s.SellBottles(), Is.EqualTo(CareerState.BottleBag * CareerState.BottlePay * 5 / 4));
            Assert.That(s.BottleAt(3), Is.False);
            Assert.That(s.TakeBottle(39), Is.True);
            Assert.That(s.SellBottles(), Is.EqualTo(CareerState.BottlePay));
            s.Data.day++;
            Assert.That(s.BottleAt(3), Is.True);
        }

        [Test]
        public void RoadsReachBazaarAndDepots()
        {
            foreach (var place in new[] { RichCity.Place.Bazaar, RichCity.Place.Depots, RichCity.Place.Race })
            {
                var spot = RichCity.Spots[(int)place];
                var way = RichCity.Route(RichCity.Home, 0, spot.X, spot.Z);
                Assert.That(way.Count, Is.GreaterThan(1), spot.Name);
                Assert.That(RichCity.Length(way), Is.LessThan(420), spot.Name);
            }
        }
    }
}
