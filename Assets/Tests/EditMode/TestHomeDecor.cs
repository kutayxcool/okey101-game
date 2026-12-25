using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Evin döşenmesi: evin kendi parçaları, alınan süs eşyası, yüzeyler, haciz ve kayıt.
    public class TestHomeDecor
    {
        static CareerState Rich(params int[] goods)
        {
            var s = new CareerState(new CareerData { money = 1000000 });
            foreach (int g in goods) s.Data.goods.Add(g);
            return s;
        }

        static int[] Everything() { var a = new int[CareerGoods.All.Length]; for (int i = 0; i < a.Length; i++) a[i] = i; return a; }

        [Test]
        public void FirstLayoutHasNoOverlaps()
        {
            foreach (var goods in new[] { new int[0], Everything() })
            {
                var d = Rich(goods).SyncHome();
                foreach (var i in d.items)
                {
                    HomePieces.Plan.Fits(i, d.items, out var why);
                    // İlk yerler elle verilmiştir (duvara girintili olabilir); birbirinin üstünde olamaz.
                    Assert.IsFalse(why != null && why.EndsWith("biniyor."), $"{DecorShop.Of(i.id).Name}: {why}");
                }
            }
        }

        [Test]
        public void PiecesComeAndGoWithGoods()
        {
            var s = Rich();
            int first = s.SyncHome().items.Count;
            Assert.AreEqual(first, s.SyncHome().items.Count);
            s.Data.goods.Add(CareerGoods.Sofa);
            Assert.AreEqual(first + 2, s.SyncHome().items.Count); // lambader ve palmiye
            s.Data.goods.Remove(CareerGoods.Sofa);
            Assert.AreEqual(first, s.SyncHome().items.Count);
        }

        [Test]
        public void NewPieceFindsRoomWhenItsPlaceIsTaken()
        {
            var s = Rich();
            var d = s.SyncHome();
            var spot = HomePieces.Default(HomePieces.Stereo);
            var block = HomePieces.Plan.Place(0, spot.x, spot.z, 0, d.items);
            Assert.IsNotNull(block);
            Assert.IsTrue(s.BuyHome(block, out var why), why);
            s.Data.goods.Add(CareerGoods.Stereo);
            var stereo = s.SyncHome().items.Find(i => i.id == HomePieces.First + HomePieces.Stereo);
            Assert.IsTrue(HomePieces.Plan.Fits(stereo, s.Home.items, out why), why);
        }

        [Test]
        public void MovedPieceStaysAfterSave()
        {
            var s = Rich();
            var sofa = s.SyncHome().items.Find(i => i.id == HomePieces.First + HomePieces.Sofa);
            Assert.IsFalse(CareerState.Moved(sofa));
            sofa.yaw = 285;
            Assert.IsTrue(CareerState.Moved(sofa));
            var again = new CareerState(s.Data);
            Assert.AreEqual(285, again.SyncHome().items.Find(i => i.id == sofa.id).yaw);
        }

        [Test]
        public void HomePiecesAreNotSold()
        {
            var s = Rich();
            var sofa = s.SyncHome().items.Find(i => i.id == HomePieces.First + HomePieces.Sofa);
            Assert.IsFalse(s.SellHome(sofa, out var why));
            Assert.IsNotNull(why);
            var item = HomePieces.Plan.Place(0, -3, 0, 0, s.Home.items);
            long money = s.Money;
            Assert.IsTrue(s.BuyHome(item, out why), why);
            Assert.AreEqual(money - DecorShop.Items[0].Price, s.Money);
            Assert.IsTrue(s.SellHome(item, out why), why);
            Assert.AreEqual(money - DecorShop.Items[0].Price + DecorShop.Resale(0), s.Money);
        }

        [Test]
        public void DampWallsMustBePlasteredFirst()
        {
            var s = Rich();
            Assert.IsFalse(s.BuyHomeFace(DecorFace.Wall, 2, out var why));
            Assert.IsNotNull(why);
            Assert.IsTrue(s.BuyHomeFace(DecorFace.Floor, 2, out why), why);
            s.Data.goods.Add(CareerGoods.Walls);
            Assert.IsTrue(s.BuyHomeFace(DecorFace.Wall, 2, out why), why);
            long money = s.Money;
            Assert.IsTrue(s.BuyHomeFace(DecorFace.Wall, 0, out why), why); // ilk hâline dönmek bedava
            Assert.IsTrue(s.BuyHomeFace(DecorFace.Wall, 2, out why), why); // alınmışı yeniden seçmek de
            Assert.AreEqual(money, s.Money);
        }

        [Test]
        public void SeizureTakesTrinketsBeforeFurniture()
        {
            var s = Rich(CareerGoods.Sofa);
            var item = HomePieces.Plan.Place(24, -3, 0, 0, s.SyncHome().items);
            Assert.IsTrue(s.BuyHome(item, out var why), why);
            long sofa = CareerGoods.SeizeValue(CareerGoods.Sofa), toy = DecorShop.Resale(24);
            s.Data.day = 6; // yarın pazartesi: borç kapıda
            s.Data.owed = 20000;
            s.Data.money = 20000 - CareerState.DailyMoney - toy; // gramofon tam yeter
            Assert.Greater(sofa, 0);
            var taken = s.Morning().Taken;
            Assert.AreEqual(1, taken.Count);
            Assert.AreEqual(DecorShop.Items[24].Name, taken[0]);
            Assert.IsFalse(s.Home.items.Exists(i => i.id == 24));
            Assert.IsTrue(s.Owns(CareerGoods.Sofa));
        }
    }
}
