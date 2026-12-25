using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public sealed class TestBuyers
    {
        static CareerState Stocked(Brew brew, int grade, int packs, params Trip[] trips)
        {
            var s = new CareerState();
            s.Data.fame = 100;
            s.Data.money = 5000;
            s.Data.minute = 12 * 60;
            s.Data.craft ??= new CraftData();
            int mask = 0;
            foreach (var t in trips) mask |= 1 << (int)t;
            s.Data.craft.book.Add(new Recipe { brew = (int)brew, mix = new int[0], trips = mask, name = "Deneme" });
            s.Data.craft.stock.Add(new Packs { recipe = 0, grade = grade, count = packs });
            return s;
        }

        [Test] public void OtuzMusteriDefteri()
        {
            Assert.AreEqual(CareerState.BuyerCount, CareerState.Buyers.Length);
            var names = new HashSet<string>();
            int free = 0;
            for (int i = 0; i < CareerState.BuyerCount; i++)
            {
                var b = CareerState.Buyers[i];
                Assert.IsTrue(names.Add(b.Name), b.Name);
                Assert.AreEqual(2, b.Feels.Length, b.Name);
                Assert.AreNotEqual(b.Feels[0], b.Feels[1], b.Name);
                Assert.IsTrue(b.From != b.To && b.From < 24 && b.To <= 24, b.Name);
                if (b.Fame == 0) free++;
                for (int k = 0; k < i; k++)
                {
                    var o = CareerState.Buyers[k];
                    Assert.Greater((o.X - b.X) * (o.X - b.X) + (o.Z - b.Z) * (o.Z - b.Z), 25, b.Name + " " + o.Name);
                }
            }
            Assert.GreaterOrEqual(free, 4);
        }

        [Test] public void TattirmaMusteriYapar()
        {
            var s = Stocked(Brew.Tea, 1, 3, Trip.Giggle, Trip.Feather);
            Assert.AreEqual(Sale.Closed, s.Offer(0, 0, 1, 1, 50, 0, out _));
            // Beğenmezse o gün kapanır, paket gider.
            Assert.AreEqual(0, s.GiveSample(0, 0, 1, .999f + 1));
            Assert.AreEqual(-1, s.GiveSample(0, 0, 1, 0));
            s.Data.day++;
            Assert.AreEqual(1, s.GiveSample(0, 0, 1, .1f));
            Assert.IsTrue(s.Knows(0));
            Assert.AreEqual(1, s.KnownBuyers);
            Assert.Greater(s.Regard(0), 15);
            Assert.AreEqual(1, s.Stock[0].count);
            Assert.AreEqual(-1, s.GiveSample(0, 0, 1, 0));
            Assert.AreEqual(1 << (int)Trip.Giggle | 1 << (int)Trip.Feather, s.KnownLikes(0));
        }

        [Test] public void PazarlikFiyataVeHatiraBakar()
        {
            var s = Stocked(Brew.Tea, 1, 20, Trip.Giggle);
            s.GiveSample(0, 0, 1, 0);
            var p = s.Stock[0];
            int worth = s.WorthTo(0, p);
            Assert.Greater(worth, 0);
            Assert.AreEqual(0, worth % 5);
            Assert.Greater(s.Chance(0, p, 1, worth), .55f);
            Assert.Greater(s.Chance(0, p, 1, worth / 2), .99f);
            Assert.Less(s.Chance(0, p, 1, worth * 2), .1f);
            Assert.Greater(s.Chance(0, p, 1, worth), s.Chance(0, p, 1, worth + 20));
            // Sevdiği mal, sevmediğinden değerlidir.
            Assert.Greater(CareerState.Match(0, Brew.Tea, 1 << (int)Trip.Giggle, 1), CareerState.Match(0, Brew.Coffee, 1 << (int)Trip.Dragon, 1));
            long money = s.Data.money;
            Assert.AreEqual(Sale.Done, s.Offer(0, 0, 1, 2, worth, 0, out int paid));
            Assert.AreEqual(worth * 2, paid);
            Assert.AreEqual(money + paid, s.Data.money);
            Assert.AreEqual(2, s.HandSold);
            Assert.AreEqual(0, s.Appetite(0));
            Assert.AreEqual(Sale.Closed, s.Offer(0, 0, 1, 1, worth, 0, out _));
            s.Data.day++;
            Assert.Greater(s.Appetite(0), 0);
        }

        [Test] public void SabirUcTekliftir()
        {
            var s = Stocked(Brew.Tea, 1, 20, Trip.Giggle);
            s.GiveSample(0, 0, 1, 0);
            int warm = s.Regard(0);
            Assert.AreEqual(Sale.Refused, s.Offer(0, 0, 1, 1, 9995, 0, out _));
            Assert.AreEqual(warm - 4, s.Regard(0));
            Assert.AreEqual(Sale.Refused, s.Offer(0, 0, 1, 1, 9995, 0, out _));
            Assert.AreEqual(Sale.Fed, s.Offer(0, 0, 1, 1, 9995, 0, out _));
            Assert.AreEqual(Sale.Closed, s.Offer(0, 0, 1, 1, 5, 0, out _));
            Assert.AreEqual(19, s.Stock[0].count);
        }

        [Test] public void SaatVeUn()
        {
            var s = Stocked(Brew.Tea, 1, 1);
            Assert.IsTrue(s.BuyerOut(0));
            s.Data.minute = 22 * 60;
            Assert.IsFalse(s.BuyerOut(0));
            Assert.IsTrue(s.BuyerOut(5));          // gece bekçisi
            s.Data.minute = 26 * 60;
            Assert.IsTrue(s.BuyerOut(5));
            s.Data.fame = 0;
            Assert.IsFalse(s.BuyerOut(5));
        }

        [Test] public void TelefonSiparisi()
        {
            var s = Stocked(Brew.Tea, 2, 40, Trip.Giggle, Trip.Feather);
            s.Data.minute = 8 * 60;
            s.GiveSample(0, 0, 2, 0);
            Assert.AreEqual(0, s.PhoneOrders.Count);
            s.Data.minute = 10 * 60;
            Assert.AreEqual(1, s.PhoneOrders.Count);
            var o = s.PhoneOrders[0];
            Assert.AreEqual(0, o.buyer);
            Assert.GreaterOrEqual(o.until, 12 * 60);
            Assert.AreEqual(0, s.Deliver(o, 0, 2));
            Assert.IsTrue(s.TakeOrder(o));
            Assert.IsFalse(s.TakeOrder(o));
            Assert.AreSame(o, s.OrderOf(0));
            int due = s.OrderPay(o, s.Stock[0]);
            s.Data.minute = o.until + 1;
            Assert.IsTrue(s.OrderLate(o));
            Assert.Less(s.OrderPay(o, s.Stock[0]), due);
            s.Data.minute = o.until;
            long money = s.Data.money;
            int warm = s.Regard(0), left = s.Stock[0].count;
            Assert.AreEqual(due, s.Deliver(o, 0, 2));
            Assert.AreEqual(money + due, s.Data.money);
            Assert.AreEqual(left - o.count, s.Stock[0].count);
            Assert.Greater(s.Regard(0), warm);
            Assert.AreEqual(0, s.PhoneOrders.Count);
            // Alınıp götürülmeyen sipariş hatır götürür.
            s.Data.day++;
            s.Data.minute = 10 * 60;
            Assert.AreEqual(1, s.PhoneOrders.Count);
            s.TakeOrder(s.PhoneOrders[0]);
            warm = s.Regard(0);
            s.Data.day++;
            s.Data.minute = 5 * 60;
            Assert.AreEqual(0, s.PhoneOrders.Count);
            Assert.AreEqual(warm - 10, s.Regard(0));
        }

        [Test] public void DavetliMasaOder()
        {
            var s = Stocked(Brew.Tea, 1, 1);
            Assert.IsFalse(s.Invite(2, 0));
            Assert.AreEqual(0, s.InviteWon(CareerVenue.RiskRich));
            s.Data.buyers.favour[2] = 40;
            Assert.IsFalse(s.Invite(2, .9f));
            Assert.IsTrue(s.Invite(2, .1f));
            Assert.AreEqual(2, s.Inviter);
            Assert.AreEqual(0, s.InviteWon(CareerVenue.Cicek));
            long money = s.Data.money;
            int pay = s.InviteWon(s.InviteVenue);
            Assert.Greater(pay, 0);
            Assert.AreEqual(money + pay, s.Data.money);
            Assert.AreEqual(48, s.Regard(2));
            Assert.AreEqual(0, s.InviteWon(s.InviteVenue));
            Assert.IsFalse(s.Invite(2, .1f));
            s.Data.day++;
            Assert.AreEqual(-1, s.Inviter);
            Assert.IsTrue(s.Invite(2, .1f));
        }

        [Test] public void DedikoduGundeBir()
        {
            var s = Stocked(Brew.Tea, 1, 1);
            Assert.AreEqual(Rumour.None, s.Tip(0, 0));
            _ = s.KnownBuyers;
            s.Data.buyers.favour[0] = 60;
            Assert.AreNotEqual(Rumour.None, s.Tip(0, .1f));
            Assert.AreEqual(Rumour.None, s.Tip(0, .1f));
            int who = s.LearnTaste(3, out var t);
            Assert.AreEqual(3, who);
            Assert.AreEqual(1 << (int)t, s.KnownLikes(3));
        }
    }
}
