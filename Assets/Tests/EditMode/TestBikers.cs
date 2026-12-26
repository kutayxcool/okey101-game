using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Motorcular, yapılacaklar listesi ve ortak mahallede kazanç bölüşme.
    public class TestBikers
    {
        static CareerState Fresh(int packs = 20)
        {
            var s = new CareerState(new CareerData { introSeen = true, money = 50000, fame = 12, minute = 12 * 60 });
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int id = s.Cook(Brew.Tea, new[] { 0 }, .5f, out _);
            s.Data.craft.satchel = CareerState.Satchels.Length - 1;
            s.Data.craft.bag.Clear();
            if (packs > 0) s.Data.craft.bag.Add(new Packs { recipe = id, grade = 1, count = packs });
            s.Data.buyers = new BuyerData();
            _ = s.KnownBuyers;
            s.Data.buyers.sold = CareerState.BikerSold;
            return s;
        }

        static CareerState Visited(int packs = 20)
        {
            var s = Fresh(packs);
            for (int i = 0; i < CareerState.BikerEvery && !s.BikersToday; i++) s.Morning(true);
            Assert.IsTrue(s.BikersToday);
            return s;
        }

        [Test]
        public void ComeEveryThirdDayToADifferentPlace()
        {
            var s = Fresh();
            var days = Enumerable.Range(0, 12).Select(_ => { s.Morning(true); return (s.Data.day, s.BikersToday, s.BikerPlace); }).Where(d => d.BikersToday).ToArray();
            Assert.AreEqual(4, days.Length);
            Assert.AreEqual(4, days.Select(d => d.BikerPlace).Distinct().Count(), "her seferinde başka yer");
            var young = Fresh();
            young.Data.fame = 2;
            for (int i = 0; i < 6; i++) { young.Morning(true); young.Data.fame = 2; Assert.IsFalse(young.BikersToday, "adın duyulmadan gelmezler"); }
        }

        [Test]
        public void WriteInTheMorningAndStayUntilTen()
        {
            var s = Visited();
            Assert.IsTrue(s.Data.phone.messages.Exists(m => m.from == CareerState.BikerClub));
            s.Data.minute = 13 * 60;
            Assert.IsFalse(s.BikersOut);
            s.Data.minute = 14 * 60;
            Assert.IsTrue(s.BikersOut);
            s.Data.minute = 22 * 60;
            Assert.IsFalse(s.BikersOut);
        }

        [Test]
        public void BuySixteenPacksAndPayMoreForTheirWish()
        {
            var s = Visited();
            s.Data.minute = 15 * 60;
            var p = s.Carry[0];
            Assert.IsTrue(s.BikersLike(p), "bilinen tek tarifin hâlini isterler");
            int good = s.BikerPrice(p);
            s.Data.bikers.wish = (int)Trip.Dragon;
            Assert.Less(s.BikerPrice(p), good);
            s.Data.bikers.wish = (int)CareerState.Extras[0].Gives;
            long was = s.Money;
            int sold = s.HandSold, pay = s.SellBikers(p.recipe, p.grade, 20);
            Assert.AreEqual(good * CareerState.BikerMost, pay);
            Assert.AreEqual(was + pay, s.Money);
            Assert.AreEqual(sold + CareerState.BikerMost, s.HandSold);
            Assert.AreEqual(20 - CareerState.BikerMost, s.CarryCount);
            Assert.AreEqual(0, s.BikerRoom);
            Assert.AreEqual(0, s.SellBikers(p.recipe, p.grade, 1), "o gün daha almazlar");
        }

        [Test]
        public void TodoListsTheDaysWork()
        {
            var s = Visited();
            Assert.IsTrue(s.Todos().Exists(t => t.Kind == TodoKind.Bikers && t.Placed));
            s.Data.owed = 25000;
            while (s.DaysLeft > 1) s.Morning(true);
            s.Data.money = 100;
            s.Data.owed = 25000;
            var debt = s.Todos().Find(t => t.Kind == TodoKind.Debt);
            Assert.IsNotNull(debt);
            Assert.IsTrue(debt.Urgent);
            s.Data.minute = 12 * 60;
            s.Data.buyers.orders.Clear();
            s.Data.buyers.orderDay = s.Data.day;
            s.Data.buyers.orders.Add(new BuyerOrder { buyer = 2, brew = 0, trip = -1, count = 3, day = s.Data.day, until = 15 * 60 });
            Assert.IsTrue(s.Todos().Exists(t => t.Kind == TodoKind.NewOrders));
            s.TakeOrder(s.Data.buyers.orders[0]);
            var order = s.Todos().Find(t => t.Kind == TodoKind.Order);
            Assert.AreEqual(CareerState.Buyers[2].Name, order.Goal);
            Assert.IsFalse(s.Todos().Exists(t => t.Kind == TodoKind.NewOrders));
        }

        [Test]
        public void EarningsAreSplitOnlyWhenThePlayerWants()
        {
            var s = Visited();
            s.EnterTown(s.Data.day, 15 * 60, true);
            var p = s.Carry[0];
            s.SellBikers(p.recipe, p.grade, 2);
            Assert.AreEqual(0, s.TakePot(2), "kendime kalsın");
            s.Split = 2;
            int pay = s.SellBikers(p.recipe, p.grade, 4);
            long was = s.Money, each = s.TakePot(3);
            Assert.AreEqual(pay / 4, each);
            Assert.AreEqual(was - each * 3, s.Money);
            Assert.AreEqual(0, s.TakePot(3), "bir kez bölüşülür");
            s.Split = 1;
            pay = s.SellBikers(p.recipe, p.grade, 4);
            Assert.AreEqual(pay / 2, s.TakePot(1));
            s.SellBikers(p.recipe, p.grade, 2);
            Assert.AreEqual(0, s.TakePot(0), "arkadaş yoksa kendine kalır");
            Assert.AreEqual(0, s.TakePot(2));
        }
    }
}
