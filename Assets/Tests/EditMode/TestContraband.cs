using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Kaçak mal: ucuza mal olur, pahalı satılır; kazancı kasadan geçmeden harcanmaz, polise yakalanan malı bırakır.
    public class TestContraband
    {
        static CareerState Fresh(int fame = 40, long money = 50000)
        {
            var s = new CareerState(new CareerData { introSeen = true, money = money, fame = fame, minute = 12 * 60 });
            s.Sway(Quarter.Ev);
            return s;
        }

        static int CookHot(CareerState s, int parties = 1)
        {
            int id = -1;
            for (int i = 0; i < parties; i++)
            {
                Assert.IsTrue(s.BuyHotLeaves(Brew.Tea));
                Assert.IsTrue(s.BuyExtra(0));
                id = s.Cook(Brew.Tea, new[] { 0 }, .5f, out _, CraftPlace.Kitchen, true);
            }
            return id;
        }

        [Test]
        public void HotRecipeIsItsOwn()
        {
            var s = Fresh();
            int hot = CookHot(s);
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int clean = s.Cook(Brew.Tea, new[] { 0 }, .5f, out bool fresh);
            Assert.IsTrue(fresh);
            Assert.AreNotEqual(hot, clean);
            Assert.IsTrue(s.IsHot(hot) && !s.IsHot(clean));
            StringAssert.StartsWith("Kaçak", s.RecipeBook[hot].name);
            int a = s.PackPrice(new Packs { recipe = hot, grade = 1 }), b = s.PackPrice(new Packs { recipe = clean, grade = 1 });
            Assert.AreEqual(b * 1.5f, a, 5);
            Assert.Less(CareerState.HotCost(Brew.Tea), CareerState.BrewCost[0]);
            Assert.IsFalse(Fresh(CareerState.HotFame - 1).BuyHotLeaves(Brew.Tea), "ün yetmeden kaçak yok");
        }

        [Test]
        public void HotMoneyStaysUnderTheTable()
        {
            var s = Fresh();
            int hot = CookHot(s);
            s.Load(hot, 1, 8);
            s.GiveSample(0, hot, 1, 0);
            long money = s.Money;
            Assert.AreEqual(Sale.Done, s.Offer(0, hot, 1, 1, 20, 0, out int paid));
            Assert.AreEqual(money, s.Money, "cebe girmez");
            Assert.AreEqual(paid, s.Dirty);
            Assert.AreEqual(0, s.SellWholesale(hot, 1, 1), "toptancı almaz");
            // Kayıt dışı para yeni kaçak malzemeye gider.
            s.Data.contraband.dirty = 100;
            Assert.IsTrue(s.BuyHotLeaves(Brew.Tea));
            Assert.AreEqual(money, s.Money);
            Assert.AreEqual(100 - CareerState.HotCost(Brew.Tea), s.Dirty);
        }

        [Test]
        public void WashNeedsATill()
        {
            var s = Fresh(100, 200000);
            s.HotLeaves(Brew.Tea);
            s.Data.contraband = new ContrabandData { dirty = 5000 };
            Assert.AreEqual(0, s.Wash(5000), "kasa yoksa geçmez");
            Assert.IsTrue(s.BuySite(CraftPlace.Sweet));
            Assert.AreEqual(2000, s.WashLeft);
            long money = s.Money;
            Assert.AreEqual(1800, s.Wash(5000));
            Assert.AreEqual(money + 1800, s.Money);
            Assert.AreEqual(3000, s.Dirty);
            Assert.AreEqual(0, s.Wash(100), "günlük sınır doldu");
            s.Data.day++;
            Assert.AreEqual(2000, s.WashLeft);
        }

        [Test]
        public void SuspicionFollowsBehaviour()
        {
            var s = Fresh();
            Assert.AreEqual(0, s.Suspicion(2, true), "çanta boşken bakmaz");
            int hot = CookHot(s);
            s.Load(hot, 1, 8);
            float calm = s.Suspicion(6, false);
            Assert.Greater(calm, 0);
            Assert.Greater(s.Suspicion(6, true), calm);
            Assert.Greater(s.Suspicion(2, false), calm);
            Assert.AreEqual(0, s.Suspicion(15, true));
            // Sokağın karşısından sakin geçen fark edilmez: on metreden beş saniye.
            Assert.Less(s.Suspicion(10, false) * 5, 1);
            // Kaçak malzeme girmemiş el emeği de yasaktır ama daha az göze batar.
            s.BuyLeaves(Brew.Tea);
            int clean = s.Cook(Brew.Tea, new int[0], .5f, out _);
            s.Data.craft.bag.Clear();
            s.Load(clean, 1, 8);
            Assert.Greater(s.Suspicion(6, false), 0);
            Assert.Less(s.Suspicion(6, false), calm);
        }

        [Test]
        public void SearchEmptiesTheBag()
        {
            var s = Fresh();
            Assert.AreEqual(SearchEnd.Clean, s.Search(.5f, out _, out _));
            int hot = CookHot(s);
            s.BuyLeaves(Brew.Tea);
            int clean = s.Cook(Brew.Tea, new int[0], .5f, out _);
            // Yalnız el emeği: mal gider, hafif ceza kesilir, içeri girilmez.
            s.Load(clean, 1, 4);
            long money = s.Money;
            Assert.IsFalse(s.Jailable);
            Assert.AreEqual(SearchEnd.Fined, s.Search(.9f, out int taken, out int light));
            Assert.AreEqual(4, taken);
            Assert.AreEqual(0, s.CarryCount);
            Assert.AreEqual(money - light, s.Money);
            // Kaçak malzemelisi çok daha ağır.
            s.Load(hot, 1, 6);
            s.Data.craft.bag.Add(new Packs { recipe = clean, grade = 1, count = 4 });
            Assert.IsTrue(s.Jailable);
            Assert.AreEqual(SearchEnd.Caught, s.Search(0, out taken, out int fine));
            Assert.AreEqual(10, taken);
            Assert.AreEqual(0, s.CarryCount);
            Assert.Greater(fine, light * 3);
            // Gizli gözlü bavul yarı yarıya kurtarır.
            s.Data.craft.satchel = CareerState.Satchels.Length - 1;
            s.Data.craft.bag.Add(new Packs { recipe = hot, grade = 1, count = 2 });
            Assert.AreEqual(SearchEnd.Hidden, s.Search(.4f, out _, out _));
            Assert.AreEqual(2, s.HotCarried);
            Assert.AreEqual(SearchEnd.Caught, s.Search(.6f, out _, out _));
        }

        [Test]
        public void WantedMakesTheSearchWorse()
        {
            var s = Fresh();
            s.BuyLeaves(Brew.Tea);
            int clean = s.Cook(Brew.Tea, new int[0], .5f, out _);
            s.Load(clean, 1, 6);
            int plain = s.HotFine;
            s.Commit(Crime.Sale);
            Assert.AreEqual(plain, s.HotFine, "ilk kademede ceza aynı");
            Assert.IsTrue(s.CanTreat);
            s.Commit(Crime.Flee);
            Assert.Greater(s.HotFine, plain);
            Assert.IsTrue(s.Jailable && !s.CanTreat, "ikinci kademede ikram sökmez, içeri girilir");
            Assert.AreEqual(SearchEnd.Caught, s.Search(.9f, out _, out _));
            Assert.AreEqual(0, s.Wanted, "yakalanınca aranma biter");
        }

        [Test]
        public void TreatOnceADay()
        {
            var s = Fresh();
            int hot = CookHot(s);
            s.Load(hot, 1, 2);
            Assert.IsFalse(s.CanTreat, "kaçak ikram edilmez");
            s.BuyLeaves(Brew.Tea);
            int clean = s.Cook(Brew.Tea, new int[0], .5f, out _);
            s.Load(clean, 1, 2);
            s.Commit(Crime.Sale);
            Assert.IsTrue(s.GiveTreat(0));
            Assert.AreEqual(0, s.Wanted, "gönlü alınan memur aramayı bırakır");
            Assert.IsFalse(s.CanTreat);
            Assert.AreEqual(3, s.CarryCount);
        }

        [Test]
        public void NightHidesTheStreetSale()
        {
            var s = Fresh();
            float day = s.WitnessChance;
            s.Data.minute = 23 * 60;
            Assert.Less(s.WitnessChance, day);
            s.Police.heat = 3;
            Assert.Less(s.WitnessChance, .5f);
        }

        [Test]
        public void SellersKeepTwoBooks()
        {
            var s = Fresh(40, 20000);
            s.Data.quarters.sway[0] = 60;
            Assert.IsTrue(s.Hire(0));
            int hot = CookHot(s);
            s.Load(hot, 1, 8);
            Assert.AreEqual(8, s.Supply(0, hot, 1, 8));
            s.Data.minute = 18 * 60;
            s.SellersRun();
            Assert.AreEqual(0, s.Seller(0).owed);
            Assert.Greater(s.Seller(0).under, 0);
            long money = s.Money, under = s.Seller(0).under;
            Assert.AreEqual(under, s.Collect(0));
            Assert.AreEqual(money, s.Money);
            Assert.AreEqual(under, s.Dirty);
            // Dükkânın tezgâhına kaçak konmaz.
            s.Data.money = 100000;
            Assert.IsTrue(s.BuySite(CraftPlace.Sweet));
            s.Data.craft.bag.Add(new Packs { recipe = hot, grade = 1, count = 3 });
            Assert.AreEqual(0, s.Supply(CareerState.Counter, hot, 1, 3));
        }
    }
}
