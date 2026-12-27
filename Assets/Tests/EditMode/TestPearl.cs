using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Siyah İnci: tezgâh kurar, müşteri çeler, yol keser, anlaşma ister; satışla ve kavgayla semtlerden sökülür.
    public class TestPearl
    {
        static CareerState Fresh(int packs = 12)
        {
            var s = new CareerState(new CareerData { introSeen = true, money = 50000, fame = 40, minute = 12 * 60 });
            s.BuyLeaves(Brew.Tea);
            s.BuyExtra(0);
            int id = s.Cook(Brew.Tea, new[] { 0 }, .5f, out _);
            s.Data.craft.bag.Clear();
            if (packs > 0) s.Data.craft.bag.Add(new Packs { recipe = id, grade = 1, count = packs });
            s.Data.buyers = new BuyerData();
            _ = s.KnownBuyers;
            return s;
        }

        static CareerState Spreading(int packs = 12)
        {
            var s = Fresh(packs);
            s.Data.buyers.sold = CareerState.PearlSold;
            s.Morning(true);
            Assert.IsTrue(s.PearlOn);
            return s;
        }

        [Test]
        public void ArrivesOnlyWhenYouAreHeardOf()
        {
            var s = Fresh();
            s.Morning(true);
            Assert.IsFalse(s.PearlOn);
            Assert.AreEqual(0, s.Grip(Quarter.Altin));
            s.Data.buyers.sold = CareerState.PearlSold;
            s.Morning(true);
            Assert.IsTrue(s.PearlOn && s.StandOpen(Quarter.Altin) && !s.StandOpen(Quarter.Ev));
            int was = s.Grip(Quarter.Ev);
            s.Morning(true);
            Assert.Greater(s.Grip(Quarter.Ev), was, "boş bırakılan semtte büyür");
        }

        [Test]
        public void SellingLoosensTheGrip()
        {
            var s = Spreading();
            s.Data.pearl.grip[0] = 50;
            float worth = s.SwayWorth(Quarter.Ev);
            s.GiveSample(0, 0, 1, 0);
            Assert.AreEqual(47, s.Grip(Quarter.Ev));
            Assert.AreEqual(Sale.Done, s.Offer(0, 0, 1, 2, 10, 0, out _));
            Assert.AreEqual(45, s.Grip(Quarter.Ev));
            Assert.Greater(s.SwayWorth(Quarter.Ev), worth);
        }

        [Test]
        public void LuredBuyerComesBackForAFreeTaste()
        {
            var s = Spreading();
            s.GiveSample(0, 0, 1, 0);
            s.Lure(0);
            Assert.AreEqual(0, s.Appetite(0));
            Assert.AreEqual(0, s.WinBack(0, 0, 1, .999f));
            Assert.AreEqual(-1, s.WinBack(0, 0, 1, 0), "o gün bir daha denenmez");
            s.Morning(true);
            s.Data.minute = 12 * 60;
            Assert.AreEqual(1, s.WinBack(0, 0, 1, 0));
            Assert.IsFalse(s.Lured(0));
            Assert.Greater(s.Appetite(0), 0);
        }

        [Test]
        public void TollTakesAThirdOnceADay()
        {
            var s = Spreading();
            Assert.IsTrue(s.TollDue(Quarter.Altin));
            Assert.IsFalse(s.TollDue(Quarter.Ev), "tezgâh yoksa yol kesilmez");
            s.TollAsked();
            Assert.IsFalse(s.TollDue(Quarter.Altin));
            Assert.AreEqual(4, s.GiveToll(Quarter.Altin));
            Assert.AreEqual(8, s.CarryCount);
            long money = s.Money;
            int price = s.TollPrice;
            Assert.IsTrue(s.PayToll(Quarter.Altin));
            Assert.AreEqual(money - price, s.Money);
        }

        [Test]
        public void DealTakesACutAndStopsTheFeud()
        {
            var s = Spreading();
            for (int i = 0; i < 3; i++) s.Morning(true);
            Assert.IsTrue(s.PearlOffer);
            Assert.IsFalse(s.Haggle(.999f));
            Assert.IsFalse(s.CanHaggle);
            Assert.IsTrue(s.TakeDeal());
            int grip = s.Grip(Quarter.Sahil);
            s.Morning(true);
            Assert.AreEqual(grip, s.Grip(Quarter.Sahil));
            Assert.IsFalse(s.TollDue(Quarter.Altin));
            s.Seller(0).hired = true;
            s.Seller(0).owed = 1000;
            long money = s.Money;
            Assert.AreEqual(800, s.Collect(0));
            Assert.AreEqual(money + 800, s.Money);
            s.BreakDeal();
            Assert.IsFalse(s.Dealt);
            Assert.AreEqual(grip + 8, s.Grip(Quarter.Sahil));
        }

        [Test]
        public void WinningTheFightClosesTheStand()
        {
            var s = Spreading();
            s.Data.pearl.grip[0] = 60;
            s.GiveSample(0, 0, 1, 0);
            s.Lure(0);
            long money = s.Money;
            var (loot, _) = s.Brawl(Quarter.Ev, true, false);
            Assert.AreEqual(money + loot, s.Money);
            Assert.IsFalse(s.StandOpen(Quarter.Ev));
            Assert.IsFalse(s.Lured(0));
            Assert.AreEqual(22, s.Grip(Quarter.Ev));
            var (none, packs) = s.Brawl(Quarter.Altin, false, false);
            Assert.AreEqual(0, none);
            Assert.AreEqual(4, packs);
        }

        [Test]
        public void SkippingTheFightPaysHalf()
        {
            var (a, b) = (Spreading(), Spreading());
            int full = a.Brawl(Quarter.Altin, true, false).money, half = b.Brawl(Quarter.Altin, true, true).money;
            Assert.AreEqual(full / 2, half, 10);
            Assert.Greater(b.Grip(Quarter.Altin), a.Grip(Quarter.Altin));
        }

        [Test]
        public void SnitchingChasesTheSellerForADay()
        {
            var s = Spreading();
            var q = Quarter.Altin;
            int was = s.Grip(q);
            Assert.IsTrue(s.CanSnitch(q));
            Assert.IsFalse(s.CanSnitch(Quarter.Ev), "satıcısı olmayan semtte ihbar yok");
            Assert.IsTrue(s.Snitch(q));
            Assert.AreEqual(was - CareerState.SnitchGrip, s.Grip(q));
            Assert.IsFalse(s.StandOpen(q));
            Assert.AreEqual(1, s.Grudge);
            Assert.IsFalse(s.Snitch(q), "günde bir kez");
            s.Data.day++;
            Assert.IsTrue(s.StandOpen(q), "ertesi gün yine köşesinde");
            // Anlaşmalıyken ihbar eden sözünü bozmuş olur.
            s.Data.pearl.offered = true;
            Assert.IsTrue(s.TakeDeal());
            Assert.IsTrue(s.Snitch(q));
            Assert.IsFalse(s.Dealt);
        }

        [Test]
        public void LeavesTheCityWhenEveryGripIsGone()
        {
            var s = Spreading();
            for (int i = 0; i < 5; i++) s.Data.pearl.grip[i] = 5;
            int fame = s.Data.fame;
            s.Morning(true);
            Assert.IsTrue(s.PearlDone && !s.PearlOn);
            Assert.AreEqual(fame + CareerState.PearlPrize, s.Data.fame);
            Assert.IsTrue(s.Data.phone.messages.Any(m => m.from == Venue.RivalName));
        }
    }
}
