using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestWorks
    {
        static CareerState New(int fame = 100, long money = 400000)
        {
            var s = new CareerState();
            s.Data.money = money;
            s.Data.fame = fame;
            s.Data.minute = 12 * 60;
            return s;
        }

        [Test] public void YerlerKucuktenBuyuge()
        {
            for (int i = 1; i < CareerState.CraftSites.Length; i++)
            {
                CraftSite a = CareerState.CraftSites[i - 1], b = CareerState.CraftSites[i];
                Assert.IsTrue(b.Price > a.Price && b.Fame > a.Fame && b.Packs > a.Packs && b.Room >= a.Room, b.Name);
            }
            for (int i = 1; i < CareerState.Satchels.Length; i++) Assert.IsTrue(CareerState.Satchels[i].Room > CareerState.Satchels[i - 1].Room && CareerState.Satchels[i].Price > CareerState.Satchels[i - 1].Price);
        }

        [Test] public void YerAlincaZulaVePartiBuyur()
        {
            var s = New(20);
            Assert.IsTrue(s.HasSite(CraftPlace.Kitchen));
            Assert.AreEqual(48, s.StashRoom);
            Assert.IsFalse(s.BuySite(CraftPlace.Sweet), "ün yetmez");
            long before = s.Money;
            Assert.IsTrue(s.BuySite(CraftPlace.Cage));
            Assert.IsFalse(s.BuySite(CraftPlace.Cage), "iki kez alınmaz");
            Assert.AreEqual(before - CareerState.CraftSites[1].Price, s.Money);
            Assert.AreEqual(96, s.StashRoom);
            Assert.AreEqual(2, s.SiteCount);
            s.BuyLeaves(Brew.Tea, 3);
            Assert.AreEqual(-1, s.Cook(Brew.Tea, new int[0], .5f, out _, CraftPlace.Sweet), "senin olmayan ocakta pişmez");
            Assert.AreEqual(0, s.Cook(Brew.Tea, new int[0], .5f, out _, CraftPlace.Cage));
            Assert.AreEqual(CareerState.CraftSites[1].Packs, s.StockCount);
        }

        [Test] public void ZulaDolunca()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea, 9);
            int n = 0;
            while (s.Cook(Brew.Tea, new int[0], .5f, out _) >= 0) n++;
            Assert.AreEqual(6, n);
            Assert.IsFalse(s.CanCook(Brew.Tea, new int[0], out string why));
            Assert.IsNotNull(why);
        }

        [Test] public void CantaVeZulaArasi()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea, 3);
            for (int i = 0; i < 3; i++) s.Cook(Brew.Tea, new int[0], .5f, out _);
            Assert.AreEqual(24, s.StockCount);
            Assert.AreEqual(12, s.Load(0, 1, 99), "bez torba on iki paket alır");
            Assert.AreEqual(12, s.CarryCount);
            Assert.AreEqual(0, s.Load(0, 1, 1));
            Assert.IsTrue(s.BuySatchel());
            Assert.AreEqual(8, s.Load(0, 1, 99));
            Assert.AreEqual(4, s.StockCount);
            Assert.AreEqual(5, s.Unload(0, 1, 5));
            Assert.AreEqual(9, s.StockCount);
            Assert.AreEqual(15, s.CarryCount);
            // Toptancıya çantadan satılır.
            Assert.Greater(s.SellWholesale(0, 1, 99), 0);
            Assert.AreEqual(0, s.CarryCount);
            Assert.AreEqual(9, s.StockCount);
            // Çanta boşken zuladan tadılır.
            Assert.AreEqual(0, s.Taste(0, 1));
            Assert.AreEqual(8, s.StockCount);
            while (s.BuySatchel()) { }
            Assert.AreEqual(CareerState.Satchels.Length - 1, s.Satchel);
        }

        [Test] public void UstaHerSabahPisirir()
        {
            var s = New();
            s.BuyLeaves(Brew.Tea);
            s.Cook(Brew.Tea, new int[0], .5f, out _);
            Assert.IsFalse(s.SetForeman(0), "imalathane yok");
            Assert.IsTrue(s.BuySite(CraftPlace.Works));
            Assert.IsTrue(s.SetForeman(0));
            Assert.IsFalse(s.SetForeman(4));
            int had = s.StockCount;
            s.Morning(true);
            Assert.AreEqual(had + 48, s.StockCount);
            Assert.AreEqual(48, s.ForemanMade);
            Assert.IsNull(s.ForemanStop);
            // Yer kalmayınca durur, para bitince başlamaz.
            for (int i = 0; i < 6; i++) s.Morning(true);
            Assert.LessOrEqual(s.StockCount, s.StashRoom);
            Assert.IsNotNull(s.ForemanStop);
            s.Data.craft.stock.Clear();
            s.Data.money = -99999;
            s.Morning(true);
            Assert.AreEqual(0, s.StockCount);
            Assert.IsNotNull(s.ForemanStop);
        }
    }
}
