using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Kumarhanenin kendi çipi: basım parası, yeniden basım, hatıra çip ve bozuk kaydın onarımı.
    public class TestHouseStyle
    {
        static (CareerState s, Venue v) House(VenueKind kind = VenueKind.Kumarhane)
        {
            var s = new CareerState(new CareerData { money = 20000000 });
            s.SeedVenues(5);
            s.Data.phone.model = 2;
            Venue v = null;
            for (int k = 0; k <= (int)kind; k++) v = s.BuyVenue((VenueKind)k, 0, 0, out _) ?? v;
            Assert.AreEqual((int)kind, v.D.kind);
            return (s, v);
        }

        [Test]
        public void FirstPrintCostsMoreThanAReprint()
        {
            var (s, v) = House();
            Assert.IsFalse(v.Branded);
            Assert.AreEqual(Venue.StylePrice, v.PrintPrice);
            long money = s.Money;
            var want = new HouseStyle { badge = 5, ink = 2, tones = 3, edge = 1, back = 4, backTone = 6 };
            Assert.IsTrue(v.PrintStyle(want, out var why), why);
            Assert.AreEqual(money - Venue.StylePrice, s.Money);
            Assert.IsTrue(v.Branded && v.Look.Looks(want));
            Assert.AreEqual(Venue.StyleReprint, v.PrintPrice);
            Assert.IsFalse(v.PrintStyle(want, out _), "aynı takım bir daha basılmaz");
            want.badge = 7;
            Assert.AreEqual(5, v.Look.badge, "seçim sayfası basılı takımı değiştirmez");
            money = s.Money;
            Assert.IsTrue(v.PrintStyle(want, out _));
            Assert.AreEqual(money - Venue.StyleReprint, s.Money);
            Assert.AreEqual(2, v.Look.prints);
        }

        [Test]
        public void OnlyTheCasinoHasChips()
        {
            var (_, v) = House(VenueKind.Kiraathane);
            Assert.IsFalse(v.PrintStyle(new HouseStyle(), out var why));
            Assert.IsNotNull(why);
        }

        [Test]
        public void BrandDrawsGuestsAndLeavesSouvenirs()
        {
            var (s, v) = House();
            v.D.open = true;
            v.D.day = s.Data.day;
            s.Data.minute = 23 * 60;
            float before = v.HouseDemand;
            Assert.IsTrue(v.PrintStyle(new HouseStyle { badge = 3 }, out _));
            Assert.That(v.HouseDemand, Is.EqualTo(before * Venue.StyleDraw).Within(.01f));
            Assert.AreEqual(0, v.Look.gifts);
        }

        [Test]
        public void BrokenChoicesFallBack()
        {
            var look = new HouseStyle { badge = 99, ink = -1, tones = 40, edge = 7, back = 6, backTone = 8 };
            look.Mend();
            Assert.AreEqual((0, 0, 0, 0, 0, 0), (look.badge, look.ink, look.tones, look.edge, look.back, look.backTone));
        }
    }
}
