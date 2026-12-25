using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Ortak mahalle: üyelik, ortak saat, uyku, havale ve mekân ortaklığı.
    public class TestTown
    {
        static Town Four()
        {
            var t = new Town();
            for (int i = 0; i < 4; i++) Assert.AreEqual(i, t.Join("k" + i, "Oyuncu" + i, i, 0));
            return t;
        }

        [Test]
        public void EnCokDortKisiVeAyniSira()
        {
            var t = Four();
            Assert.AreEqual(-1, t.Join("k9", "Beşinci", 0, 0));
            Assert.AreEqual(-1, t.Join("k2", "İkinci pencere", 0, 0), "aynı kişi iki kez giremez");
            t.Leave(2);
            Assert.AreEqual(4, t.Join("k9", "Beşinci", 0, 0));
            t.Leave(4);
            Assert.AreEqual(2, t.Join("k2", "Oyuncu2", 0, 0), "dönen eski sırasını alır");
            t.Leave(1);
            Assert.AreEqual(1, t.Join("k1", "Oyuncu0", 0, 0));
            Assert.AreEqual("Oyuncu0 2", t.NameOf(1), "adlar karışmaz");
            Assert.AreEqual(12, t.Data.id.Length);
        }

        [Test]
        public void SabahHerkesYatincaYaDaSaatSekizdeGelir()
        {
            var t = new Town();
            Assert.False(t.Tick(1000), "boş mahallede saat durur");
            Assert.AreEqual(CareerState.WakeMinute, t.Data.minute);
            t.Join("a", "Ali", 0, 0);
            t.Join("b", "Veli", 0, 0);
            Assert.False(t.Tick(10));
            Assert.AreEqual(CareerState.WakeMinute + 5, t.Data.minute, .01f);
            t.Sleep(0, true);
            Assert.False(t.Tick(1));
            Assert.AreEqual(1, t.Awake);
            t.Sleep(1, true);
            Assert.True(t.Tick(1));
            Assert.AreEqual(1, t.Data.day);
            Assert.AreEqual(CareerState.WakeMinute, t.Data.minute);
            Assert.False(t.Asleep(0));
            Assert.True(t.Tick(24 * 60 * 2 + 1), "kimse yatmazsa saat 08:00'de gün döner");
            t.Sleep(0, true);
            t.Leave(1);
            Assert.True(t.Tick(.1f), "uyanık kalan ayrılınca uyuyanlar sabaha kavuşur");
        }

        [Test]
        public void HavaleYoktakineSaklanir()
        {
            var t = Four();
            t.Leave(3);
            Assert.False(t.Send(0, 0, 100));
            Assert.False(t.Send(0, 1, 0));
            Assert.False(t.Send(0, 7, 5));
            Assert.True(t.Send(0, 1, 250));
            Assert.True(t.Send(0, 3, 400));
            Assert.AreEqual(250, t.Collect(1).Single().amount);
            Assert.IsEmpty(t.Collect(1));
            Assert.IsEmpty(t.Collect(3));
            t.Join("k3", "Oyuncu3", 0, 0);
            var got = t.Collect(3).Single();
            Assert.AreEqual("Oyuncu0", got.from);
            var s = new CareerState();
            Assert.False(s.Give(5000, "Ali"));
            Assert.True(s.Give(400, "Ali"));
            s.Take(got);
            Assert.AreEqual(CareerState.StartMoney, s.Money);
        }

        [Test]
        public void OrtaklikPaylariTopluYatar()
        {
            var t = Four();
            Assert.IsNull(t.Propose(0, 0, 0, 0, 90000, new int[0], out _));
            Assert.IsNull(t.Propose(0, 0, 0, 0, 90000, new[] { 0 }, out _));
            var o = t.Propose(0, 0, 0, 0, 100000, new[] { 1, 2 }, out var why);
            Assert.IsNull(why);
            Assert.AreEqual(33333, o.Cut);
            Assert.AreEqual(33334, o.FounderPart);
            Assert.IsNull(t.Propose(0, 1, 0, 0, 5000, new[] { 3 }, out _), "aynı anda tek teklif");
            Assert.False(t.Answer(o.Id, 1, true).Ready);
            Assert.True(t.Answer(o.Id, 2, true).Ready);
            Assert.IsEmpty(t.Offers);
            var p = t.Propose(3, 0, 0, 0, 100000, new[] { 0, 1, 2 }, out _);
            t.Answer(p.Id, 0, true);
            t.Answer(p.Id, 1, false);
            Assert.AreEqual(25000, t.Collect(0).Single().amount, "bozulan teklifte pay geri döner");
            Assert.IsEmpty(t.Collect(1));
            var q = t.Propose(3, 0, 0, 0, 100000, new[] { 0 }, out _);
            t.Answer(q.Id, 0, true);
            Assert.AreEqual(50000, q.Cut);
        }

        [Test]
        public void OrtakMekanKazanciBoler()
        {
            var s = new CareerState();
            s.Data.phone.model = 3;
            var spec = VenueSpec.All[0];
            s.Data.money = spec.Price;
            long paid = spec.Price / 2;
            s.Data.money -= paid;
            var v = s.BuyShared(VenueKind.Kiraathane, 0, 0, new[] { 2 }, new[] { "Veli" }, paid, out var why);
            Assert.IsNotNull(v, why);
            Assert.AreEqual(0, s.Money);
            v.D.till = 5000;
            s.Morning();
            Assert.AreEqual(1, s.SharesDue.Count);
            Assert.AreEqual(2, s.SharesDue[0].to);
            Assert.AreEqual(2500, s.SharesDue[0].amount);
            Assert.AreEqual(2500 + s.DailyIncome, s.Money);
            s.SharesDue.Clear();
            s.Morning();
            Assert.IsEmpty(s.SharesDue, "kazanç yoksa pay yok");
        }

        [Test]
        public void ArkadasinMekaniKendiBasinaYurur()
        {
            var s = new CareerState();
            s.Data.phone.model = 3;
            s.Data.money = VenueSpec.All[0].Price;
            var v = s.BuyVenue(VenueKind.Kiraathane, 1, 0, out var why);
            Assert.IsNotNull(v, why);
            v.D.open = true;
            var shadow = Venue.Shadow(v.D, 3, 600);
            int most = 0;
            for (float m = 600; m < 1300; m += .5f)
            {
                shadow.Drift(3, m);
                int n = 0;
                foreach (var t in shadow.Tables) if (t.Guests != null) n += t.Guests.Guests.Count;
                most = System.Math.Max(most, n);
            }
            Assert.Greater(most, 1, "içeride müşteri olur");
            Assert.True(shadow.D.open, "başında kimse yok diye kapanmaz");
            Assert.AreEqual(0, shadow.D.today.lost, "kimse kızıp gitmez");
            Assert.False(shadow.Follow(new VenueData { gear = shadow.D.gear, grown = shadow.D.grown, open = false, off = shadow.D.off }));
            shadow.Drift(4, 500);
            Assert.True(shadow.Tables.All(t => t.Guests == null), "kapanınca boşalır");
        }

        [Test]
        public void GecGelenHafifBaslar()
        {
            var s = CareerState.New(0);
            Assert.AreEqual(0, s.EnterTown(4, 600, true));
            Assert.AreEqual(CareerState.StartMoney, s.Money);
            Assert.AreEqual(4, s.Data.day);
            for (int i = 0; i < 3; i++) s.Morning();
            Assert.AreEqual(CareerPhase.Playing, s.Phase, "ilk pazartesi sorulmaz");
            Assert.AreEqual(CareerState.WeeklyDebt, s.Owed);
            long before = s.Money;
            Assert.AreEqual(3, s.EnterTown(10, 700, false));
            Assert.AreEqual(before + 3 * s.DailyIncome, s.Money);
            Assert.AreEqual(700, s.Data.minute, .01f);
        }
    }
}
