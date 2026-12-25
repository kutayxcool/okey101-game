using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestQuarters
    {
        static CareerState New(int fame = 100, long money = 400000)
        {
            var s = new CareerState();
            s.Data.money = money;
            s.Data.fame = fame;
            s.Data.minute = 12 * 60;
            s.BuyLeaves(Brew.Tea, 5);
            s.Cook(Brew.Tea, new int[0], .5f, out _);
            s.Data.craft.satchel = 3;
            s.Data.craft.bag.Add(new Packs { recipe = 0, grade = 1, count = 40 });
            s.Sway(Quarter.Ev);
            return s;
        }

        [Test] public void SemtlerVeAdamlarTutarli()
        {
            Assert.AreEqual(CareerState.QuarterCount, CareerState.QuarterNames.Length);
            Assert.AreEqual(CareerState.Counter + 1, CareerState.Sellers.Length);
            for (int i = 0; i < CareerState.QuarterCount; i++) Assert.AreEqual(i, (int)CareerState.Sellers[i].Area);
            var names = new HashSet<string>();
            foreach (var k in CareerState.Sellers) Assert.IsTrue(names.Add(k.Name) && k.To > k.From && k.Room > 0);
            foreach (var b in CareerState.Buyers) Assert.IsTrue(names.Add(b.Name), b.Name);
            // Aynı semtin müşterileri haritada birbirine yakındır.
            Assert.AreEqual(Quarter.Ev, CareerState.QuarterOf(0));
            Assert.AreEqual(Quarter.Sahil, CareerState.QuarterOf(CareerState.BuyerCount - 1));
        }

        [Test] public void SatisNufuzuBuyuturBosluktaErir()
        {
            var s = New();
            Assert.AreEqual(1, s.GiveSample(0, 0, 1, 0));
            Assert.AreEqual(3, s.Sway(Quarter.Ev));
            int before = s.WorthTo(0, s.Carried(0, 1));
            Assert.AreEqual(Sale.Done, s.Offer(0, 0, 1, 2, 20, 0, out _));
            Assert.AreEqual(5, s.Sway(Quarter.Ev));
            Assert.AreEqual(0, s.Sway(Quarter.Sahil));
            s.Data.quarters.sway[0] = 100;
            Assert.GreaterOrEqual(s.WorthTo(0, s.Carried(0, 1)), before);
            s.Morning(true);
            Assert.AreEqual(100, s.Sway(Quarter.Ev), "dün iş yapıldı");
            s.Morning(true);
            Assert.AreEqual(98, s.Sway(Quarter.Ev));
        }

        [Test] public void AdamTutulurSatarHesabiniVerir()
        {
            var s = New();
            Assert.IsFalse(s.Hire(0), "nüfuz yetmez");
            Assert.AreEqual(0, s.Supply(0, 0, 1, 5));
            s.Data.quarters.sway[0] = 20;
            long money = s.Money;
            Assert.IsTrue(s.Hire(0));
            Assert.IsFalse(s.Hire(0));
            Assert.AreEqual(money - CareerState.Sellers[0].Fee, s.Money);
            Assert.AreEqual(24, s.Supply(0, 0, 1, 99));
            Assert.AreEqual(0, s.Supply(0, 0, 1, 1));
            s.SellersRun();
            Assert.AreEqual(0, s.Seller(0).owed);
            s.Data.minute = 20 * 60;
            s.SellersRun();
            int sold = 24 - s.SellerStock(0);
            Assert.AreEqual((int)(8 * s.SellerPace(0)), sold, 1);
            Assert.AreEqual(sold * s.SellerShare(0, s.Seller(0).goods[0]), s.Seller(0).owed);
            s.SellersRun();
            Assert.AreEqual(24 - sold, s.SellerStock(0), "aynı saat iki kez işlemez");
            Assert.AreEqual(2, s.TakeBack(0, 0, 1, 2));
            long owed = s.Seller(0).owed;
            money = s.Money;
            Assert.AreEqual(owed, s.Collect(0));
            Assert.AreEqual(money + owed, s.Money);
            Assert.AreEqual(0, s.Collect(0));
        }

        [Test] public void GeceSatisiSabahaKadarSayilirMalBitinceHaberVerir()
        {
            var s = New();
            s.Data.quarters.sway[0] = 100;
            Assert.IsTrue(s.Hire(0));
            Assert.AreEqual(3, s.Supply(0, 0, 1, 3));
            int messages = s.Data.phone.messages.Count;
            s.Morning(true);
            Assert.AreEqual(0, s.SellerStock(0));
            Assert.Greater(s.Seller(0).owed, 0);
            Assert.Greater(s.Data.phone.messages.Count, messages);
            // Gece satılan mal yeni günde bir daha satılmaz; sabah saat ondan önce iş yoktur.
            s.Supply(0, 0, 1, 10);
            s.Data.minute = 9 * 60;
            s.SellersRun();
            Assert.AreEqual(10, s.SellerStock(0));
        }

        [Test] public void SekerciTezgahiDukkanlaGelir()
        {
            var s = New();
            Assert.IsFalse(s.Works(CareerState.Counter));
            Assert.IsTrue(s.BuySite(CraftPlace.Sweet));
            Assert.IsTrue(s.Works(CareerState.Counter));
            Assert.AreEqual(40, s.Supply(CareerState.Counter, 0, 1, 99));
            s.Data.minute = 21 * 60;
            s.SellersRun();
            Assert.Less(s.SellerStock(CareerState.Counter), 40);
        }

        [Test] public void SemtSeninOluncaUnGelirBirKez()
        {
            var s = New();
            s.Data.quarters.sway[0] = 73;
            s.GiveSample(0, 0, 1, 0);
            Assert.IsTrue(s.Crowned(Quarter.Ev));
            int fame = s.Data.fame;
            s.Data.quarters.sway[0] = 73;
            s.Offer(0, 0, 1, 2, 20, 0, out _);
            Assert.AreEqual(fame, s.Data.fame);
        }

        [Test] public void VitrinCantadanDolarMusteriyeSatar()
        {
            var s = New();
            s.SeedVenues(5);
            s.Data.phone.model = PhoneShop.Models.Length - 1;
            var v = s.BuyVenue(VenueKind.Kiraathane, 0, 0, out var why);
            Assert.IsNotNull(v, why);
            Assert.AreEqual(0, v.FillCase(0, 1, 5), "vitrin yok");
            v.D.decor.items.Add(new DecorItem { id = DecorShop.Showcase, x = 0, z = -4 });
            Assert.IsTrue(v.HasCase);
            Assert.AreEqual(Venue.CaseRoom, v.FillCase(0, 1, 99));
            Assert.AreEqual(4, s.CarryCount);
            Assert.AreEqual(6, v.EmptyCase(0, 1, 6));
            Assert.AreEqual(30, v.CaseCount);
            Assert.Greater(v.CasePrice(v.Case[0]), s.PackPrice(v.Case[0]));
        }
    }
}
