using System;
using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Aranma: suç işledikçe üç kademeye çıkar, gözden uzakta söner; barikatlar yolları keser, kuytular müşteriye yakındır.
    public class TestWanted
    {
        static CareerState Fresh() => new CareerState(new CareerData { introSeen = true, money = 5000, minute = 12 * 60 });

        [Test]
        public void DeedsClimbThreeSteps()
        {
            var s = Fresh();
            Assert.AreEqual(0, s.Wanted);
            Assert.AreEqual(0, s.WantedLeft);
            for (int i = 1; i <= 5; i++)
            {
                s.Commit(Crime.Flee);
                Assert.AreEqual(Math.Min(3, i), s.Wanted);
            }
            Assert.AreEqual(CareerState.WantedMost, s.Police.wanted);
            Assert.AreEqual(1, s.WantedLeft, .001f);
        }

        [Test]
        public void CoolsOnlyOutOfSight()
        {
            var s = Fresh();
            s.Commit(Crime.Sale);
            float was = s.Police.wanted;
            Assert.IsFalse(s.Cool(1, true, false));
            Assert.Greater(s.Police.wanted, was, "göz önündeyken artar");
            var open = Fresh();
            var hidden = Fresh();
            open.Commit(Crime.Sale);
            hidden.Commit(Crime.Sale);
            open.Cool(1, false, false);
            hidden.Cool(1, false, true);
            Assert.Less(hidden.Police.wanted, open.Police.wanted, "saklanan daha çabuk unutulur");
        }

        [Test]
        public void SlipsExactlyOnce()
        {
            var s = Fresh();
            s.Commit(Crime.Flee);
            s.Commit(Crime.Block);
            float heat = s.Police.heat;
            int gone = 0;
            float took = 0;
            for (int i = 0; i < 1200; i++)
            {
                if (!s.Cool(.1f, false, true)) continue;
                gone++;
                took = i * .1f;
            }
            Assert.AreEqual(1, gone);
            Assert.AreEqual(1, s.HotEscapes);
            Assert.Greater(s.Police.heat, heat, "polis yüzünü unutmaz");
            Assert.That(took, Is.InRange(8, 25), "iki kademe konteynerde on beş saniyede söner");
        }

        [Test]
        public void RoadBlocksRingTheSpot()
        {
            // Şehrin her yerinde: yolların üstünde, birbirinden ayrı, çok uzakta değil.
            foreach (var n in RichCity.Nodes)
            {
                // Yaya yollarındaki uçlar en yakın araç yoluna taşınır: uzaklık oradan sayılır.
                RichCity.Nearest(n.x, n.z, out float cx, out float cz, true);
                var cuts = RichCity.Around(n.x, n.z, 44);
                Assert.LessOrEqual(cuts.Count, 12);
                foreach (var (x, z, _, half) in cuts)
                {
                    Assert.Greater(half, 1);
                    RichCity.Nearest(x, z, out float px, out float pz, true);
                    Assert.Less(Math.Abs(px - x) + Math.Abs(pz - z), .1f, "barikat araç yolunda");
                    Assert.Less(Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)), 44 + 9.1f, "kavşaktan en çok dokuz metre kayar");
                }
            }
            Assert.Greater(RichCity.Around(RichCity.Home, -40, 44).Count, 0);
        }

        [Test]
        public void WheelsStayOffTheStairs()
        {
            var foot = RichCity.Roads.Where(r => r.Foot).ToArray();
            Assert.Greater(foot.Length, 0);
            foreach (var a in RichCity.Nodes)
                foreach (var b in RichCity.Nodes)
                {
                    var way = RichCity.Route(a.x, a.z, b.x, b.z, true);
                    for (int i = 1; i < way.Count; i++)
                    {
                        float mx = (way[i - 1].x + way[i].x) / 2, mz = (way[i - 1].z + way[i].z) / 2;
                        RichCity.Nearest(mx, mz, out float px, out float pz, true);
                        Assert.Less(Math.Abs(px - mx) + Math.Abs(pz - mz), .6f, $"{a} → {b} araç yolundan çıktı");
                    }
                }
        }

        [Test]
        public void NooksStayClearOfPeople()
        {
            foreach (var n in RichCity.Nooks)
            {
                foreach (var b in CareerState.Buyers) Away(b.X, b.Z, b.Name, 2.4);
                foreach (var m in CareerState.PearlMen) Away(m.X, m.Z, m.Name, 5);
                foreach (var k in CareerState.Sellers) Away(k.X, k.Z, k.Name, 2.4);

                void Away(float x, float z, string who, double least) => Assert.Greater(Math.Sqrt((n.x - x) * (n.x - x) + (n.z - z) * (n.z - z)), least, $"{who} konteynerin ({n.x:F0}, {n.z:F0}) dibinde");
            }
        }

        [Test]
        public void EveryBuyerHasANookNearby()
        {
            for (int i = 0; i < CareerState.BuyerCount; i++)
            {
                var b = CareerState.Buyers[i];
                var n = RichCity.Nooks[RichCity.NookBy(b.X, b.Z)];
                double far = Math.Sqrt((n.x - b.X) * (n.x - b.X) + (n.z - b.Z) * (n.z - b.Z));
                Assert.Less(far, 75, $"{b.Name}: kuytu {far:F0} m");
            }
        }
    }
}
