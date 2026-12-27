using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestCraft
    {
        static CareerState New(int fame = 60)
        {
            var s = new CareerState();
            s.Data.money = 100000;
            s.Data.fame = fame;
            return s;
        }

        [Test]
        public void ListsLineUp()
        {
            int trips = System.Enum.GetValues(typeof(Trip)).Length;
            Assert.AreEqual(trips, CareerState.Trips.Length);
            var given = new HashSet<Trip>();
            for (int i = 0; i < CareerState.Extras.Length; i++)
            {
                var e = CareerState.Extras[i];
                // Saksıda yetişenler aktardakinin hâlini başka dönüşümlerle verebilir; satılanların hepsi ayrıdır.
                Assert.IsTrue(given.Add(e.Gives) || i >= CareerState.FirstGrown, e.Name);
                foreach (var (from, to) in e.Turns) Assert.IsTrue(from != to && from != e.Gives && to != e.Gives, e.Name);
            }
            Assert.AreEqual(trips, given.Count, "her hâli bir malzeme verir");
        }

        [Test]
        public void MixingTurnsOldEffectsAndAddsNew()
        {
            int mint = 0, lemon = 1;
            Assert.AreEqual(1 << (int)Trip.Frost, CareerState.Mix(Brew.Tea, new[] { mint }));
            // Limon, nanenin buzunu sime çevirir, kendi zıpzıpını ekler.
            Assert.AreEqual(1 << (int)Trip.Glitter | 1 << (int)Trip.Bouncy, CareerState.Mix(Brew.Tea, new[] { mint, lemon }));
            Assert.AreNotEqual(CareerState.Mix(Brew.Tea, new[] { mint, lemon }), CareerState.Mix(Brew.Tea, new[] { lemon, mint }), "sıra önemlidir");
        }

        [Test]
        public void EveryMixStaysInBoundsAndOffersVariety()
        {
            var seen = new HashSet<int>();
            int n = CareerState.Extras.Length;
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) for (int c = 0; c < n; c++)
            {
                int m = CareerState.Mix(Brew.Coffee, new[] { a, b, c, (a + b) % n, (b + c * 3) % n });
                Assert.That(CareerState.CountTrips(m), Is.InRange(1, CareerState.MostTrips));
                Assert.That(CareerState.PackPrice(Brew.Lokum, m, 3), Is.InRange(CareerState.BrewPrice[2], 400));
                seen.Add(m);
            }
            Assert.Greater(seen.Count, 800);
        }

        [Test]
        public void CookingUsesGoodsAndFindsRecipeOnce()
        {
            var s = New();
            var mix = new[] { 0, 1 };
            Assert.IsFalse(s.CanCook(Brew.Tea, mix, out _));
            Assert.IsTrue(s.BuyLeaves(Brew.Tea, 2) && s.BuyExtra(0, 2) && s.BuyExtra(1, 2));
            int id = s.Cook(Brew.Tea, mix, 1, out bool fresh);
            Assert.IsTrue(id == 0 && fresh);
            Assert.AreEqual(CareerState.BatchPacks, s.StockCount);
            Assert.AreEqual(3, s.Stock[0].grade);
            Assert.AreEqual(0, s.Cook(Brew.Tea, mix, 0, out fresh));
            Assert.IsFalse(fresh);
            Assert.AreEqual(2, s.Stock.Count, "kalite ayrı durur");
            Assert.AreEqual(0, s.Leaves(Brew.Tea) + s.Shelf(0) + s.Shelf(1));
            Assert.AreEqual(-1, s.Cook(Brew.Tea, mix, 1, out _));
            Assert.IsTrue(s.NameRecipe(0, "  Nermin'in Çayı "));
            Assert.AreEqual("Nermin'in Çayı", s.RecipeBook[0].name);
            Assert.IsFalse(s.NameRecipe(0, " "));
        }

        [Test]
        public void TastingLastsAWhile()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea); s.BuyExtra(0);
            s.Cook(Brew.Tea, new[] { 0 }, .5f, out _);
            Assert.AreEqual(0, s.TripsNow);
            Assert.AreEqual(1 << (int)Trip.Frost, s.Taste(0, 1));
            Assert.IsTrue(s.Feels(Trip.Frost) && !s.Feels(Trip.Dragon));
            Assert.AreEqual(0, s.Taste(0, 1), "ikincide yeni bir şey öğrenilmez");
            s.Data.minute += CareerState.TripMinutes + 1;
            Assert.AreEqual(0, s.TripsNow);
            Assert.AreEqual(-1, s.Taste(0, 3));
        }

        [Test]
        public void WholesaleHasDailyLimitAndEarns()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea, 3); s.BuyExtra(0, 3);
            long spent = 100000 - s.Money;
            for (int i = 0; i < 3; i++) s.Cook(Brew.Tea, new[] { 0 }, .5f, out _);
            Assert.AreEqual(0, s.SellWholesale(0, 1, 99), "zuladan satılmaz");
            s.BuySatchel();
            Assert.AreEqual(20, s.Load(0, 1, 99));
            long before = s.Money;
            int pay = s.SellWholesale(0, 1, 99);
            Assert.AreEqual(before + pay, s.Money);
            Assert.AreEqual(0, s.WholesaleLeft);
            Assert.AreEqual(0, s.SellWholesale(0, 1, 1));
            Assert.Greater(pay, spent, "malzemesini fazlasıyla çıkarır");
            s.Data.day++;
            Assert.AreEqual(CareerState.WholesalePerDay, s.WholesaleLeft);
        }
    }
}
