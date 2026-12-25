using System;
using System.Collections.Generic;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Yan işler: paket servis, taksicilik, balıkçılık ve "geç" tuşu.
    public class TestCityJobs
    {
        static CareerState With(long money = 1000)
        {
            var c = new CareerState();
            c.Data.money = money;
            return c;
        }

        // Bütün yolların iki yanına dizilmiş kapılar.
        static List<(float x, float z)> Doors()
        {
            var list = new List<(float, float)>();
            foreach (var road in RichCity.Roads)
            {
                if (road.Foot) continue;
                var (ax, az) = RichCity.Nodes[road.A];
                var (bx, bz) = RichCity.Nodes[road.B];
                float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)), ux = (bx - ax) / len, uz = (bz - az) / len;
                for (float t = 12; t < len - 12; t += 14)
                    foreach (int s in new[] { -1, 1 }) list.Add((ax + ux * t - uz * s * 5.5f, az + uz * t + ux * s * 5.5f));
            }
            return list;
        }

        [Test]
        public void CourierJobsAreRepeatableReachableAndPayForDistance()
        {
            var doors = Doors();
            double[] sum = new double[3], pace = new double[3];
            for (int seed = 0; seed < 200; seed++)
                for (int size = 0; size < 3; size++)
                {
                    var a = CourierJob.Make(seed, size, doors);
                    var b = CourierJob.Make(seed, size, doors);
                    Assert.AreEqual((a.Pay, a.Metres, a.Cargo.Name), (b.Pay, b.Metres, b.Cargo.Name));
                    Assert.AreEqual(size + 1, a.Doors.Length);
                    Assert.AreEqual(size + 1, new HashSet<string>(a.Names).Count, "aynı soyadı iki kapıda olmaz");
                    Assert.AreEqual(size + 1, new HashSet<(float, float)>(a.Doors).Count);
                    Assert.That(a.Pay, Is.InRange(60, 700), $"tohum {seed} boy {size} {a.Metres:F0} m");
                    Assert.Greater(a.Seconds, a.Metres / 8);
                    sum[size] += a.Pay;
                    pace[size] += a.Pay / (a.Metres / 9 + 20 * (size + 1)); // saniyede dokuz metre giden, kapıda yirmi saniye harcayan
                }
            Assert.Less(sum[0], sum[1]);
            Assert.Less(sum[1], sum[2]);
            foreach (double p in pace) Assert.That(p / 200 * 60, Is.InRange(90, 260), "dakikada kazanılan");
        }

        [Test]
        public void AParcelPaysByItsStateAndTime()
        {
            Assert.AreEqual((100, 35), CourierJob.Settle(100, 100, false, 0));
            Assert.AreEqual(0, CourierJob.Settle(100, 100, false, 2).tip, "iki yanlış zil bahşişi bitirir");
            Assert.AreEqual((70, 0), CourierJob.Settle(100, 100, true, 0));
            Assert.AreEqual((50, 0), CourierJob.Settle(100, 40, false, 0));
            Assert.AreEqual((0, 0), CourierJob.Settle(100, 10, false, 0));
            var china = new CourierJob { Cargo = CourierJob.Cargos[7] };
            var paper = new CourierJob { Cargo = CourierJob.Cargos[6] };
            Assert.AreEqual(0, china.Shake(2));
            Assert.Greater(china.Shake(9), 35);
            Assert.AreEqual(0, paper.Shake(20));
        }

        [Test]
        public void TheRightBellIsAlwaysOnThePanel()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                string name = CourierJob.Surnames[seed % CourierJob.Surnames.Length];
                var bells = CourierJob.Bells(name, seed);
                Assert.AreEqual(8, new HashSet<string>(bells).Count);
                Assert.Contains(name, bells);
            }
        }

        [Test]
        public void PassengersGoSomewhereRealAndHaveTwoQuestions()
        {
            var doors = Doors();
            var kinds = new HashSet<RiderKind>();
            double fare = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                var r = CabRide.Make(seed, (RichCity.East, 20), doors);
                kinds.Add(r.Kind);
                Assert.That(r.Metres, Is.InRange(120, 1100), $"tohum {seed} {r.Where}");
                Assert.AreEqual(2, r.Asks.Length);
                Assert.AreNotEqual(r.Asks[0].Line, r.Asks[1].Line);
                foreach (var a in r.Asks) { Assert.AreEqual(r.Kind, a.Kind); Assert.AreEqual(3, a.Answers.Length); }
                if (r.Kind == RiderKind.Gambler) Assert.AreEqual("Risk - Rich", r.Where);
                fare += r.Fare;
            }
            Assert.AreEqual(5, kinds.Count);
            Assert.That(fare / 300, Is.InRange(120, 320));
        }

        [Test]
        public void ASmoothRideTipsAndARoughOneDoesNot()
        {
            CabRide Ride(RiderKind kind) => new CabRide { Kind = kind, Fare = 200, Metres = 400, Asks = new[] { CabRide.Talks[0], CabRide.Talks[1] } };
            var calm = Ride(RiderKind.Talker);
            for (int i = 0; i < 60 * 40; i++) calm.Feel(1 / 60f, 2, 2, 45);
            Assert.Greater(calm.Joy, 80);
            var (fare, tip) = calm.Settle(false, false);
            Assert.AreEqual(200, fare);
            Assert.Greater(tip, 60);
            var rough = Ride(RiderKind.Queasy);
            rough.Bump(12);
            rough.Bump(14);
            for (int i = 0; i < 60 * 10; i++) rough.Feel(1 / 60f, 11, 9, 80);
            Assert.AreEqual((100, 0), rough.Settle(false, false), "çok kötü sürüş ücreti de yarılar");
            // Aceleci hız ister.
            var slow = Ride(RiderKind.Hurry);
            for (int i = 0; i < 600; i++) slow.Feel(1 / 60f, 0, 0, 5);
            Assert.Less(slow.Joy, 60);
            // Kumarcı ya iki kat verir ya hiç.
            var bet = Ride(RiderKind.Gambler);
            Assert.AreEqual(0, bet.Settle(false, false).tip);
            Assert.Greater(bet.Settle(false, true).tip, 80);
        }

        [Test]
        public void EveryTalkHasAnswersWorthThinkingAbout()
        {
            foreach (var t in CabRide.Talks)
            {
                Assert.AreEqual(3, t.Answers.Length, t.Line);
                int best = Math.Max(t.Joy[0], Math.Max(t.Joy[1], t.Joy[2])), worst = Math.Min(t.Joy[0], Math.Min(t.Joy[1], t.Joy[2]));
                Assert.Greater(best, 5, t.Line);
                Assert.Less(worst, 5, t.Line);
            }
            foreach (RiderKind k in Enum.GetValues(typeof(RiderKind))) Assert.GreaterOrEqual(Array.FindAll(CabRide.Talks, t => t.Kind == k).Length, 2);
        }

        [Test]
        public void SkippingPaysLessTakesTimeAndRunsOut()
        {
            var c = With();
            float minute = c.Data.minute;
            Assert.AreEqual(150, c.SkipJob(JobKind.Courier, 300));
            Assert.AreEqual(1150, c.Money);
            Assert.AreEqual(minute + CareerState.SkipMinutes(JobKind.Courier), c.Data.minute, .01f);
            Assert.AreEqual(0, c.Jobs.done[0], "geçilen iş ustalık vermez");
            for (int i = 1; i < CareerState.SkipsPerDay; i++) Assert.Greater(c.SkipJob(JobKind.Taxi, 200), 0);
            Assert.AreEqual(0, c.SkipsLeft);
            Assert.AreEqual(0, c.SkipJob(JobKind.Taxi, 200));
            c.Data.day++;
            Assert.AreEqual(CareerState.SkipsPerDay, c.SkipsLeft);
        }

        [Test]
        public void WorkBringsRankAndRankBringsMoney()
        {
            var c = With(0);
            Assert.AreEqual(100, c.JobPay(JobKind.Taxi, 100));
            string rank = null;
            for (int i = 0; i < CareerState.JobSteps[0]; i++) rank = c.EarnJob(JobKind.Taxi, 100);
            Assert.AreEqual(CareerState.JobRanks[1], rank);
            Assert.AreEqual(1, c.JobRank(JobKind.Taxi));
            Assert.AreEqual(0, c.JobRank(JobKind.Courier));
            Assert.AreEqual(110, c.JobPay(JobKind.Taxi, 100));
            Assert.AreEqual(500, c.Money);
            Assert.AreEqual(500, c.Jobs.earned[(int)JobKind.Taxi]);
            Assert.AreEqual(CareerState.JobSteps[1] - CareerState.JobSteps[0], c.JobsToRank(JobKind.Taxi));
        }

        [Test]
        public void TheCreelHoldsFishAndHacerBuysThem()
        {
            var c = With(0);
            Assert.AreEqual((0, (string)null), c.SellFish());
            Assert.IsTrue(c.Land(0, 100), "ilk balık rekordur");
            Assert.IsFalse(c.Land(0, 80));
            Assert.IsTrue(c.Land(7, 1000));
            Assert.IsFalse(c.Land(14, 900), "çizmenin rekoru olmaz");
            int worth = FishBook.Price(0, 100) + FishBook.Price(0, 80) + FishBook.Price(7, 1000) + FishBook.Price(14, 900);
            Assert.AreEqual(worth, c.CreelWorth, 3);
            Assert.AreEqual(2, c.AlbumCount);
            var (paid, _) = c.SellFish();
            Assert.AreEqual(paid, c.Money);
            Assert.AreEqual(3, c.Jobs.done[(int)JobKind.Fishing], "çizme sayılmaz");
            Assert.AreEqual(0, c.Jobs.creel.Count);
            for (int i = 0; i < CareerState.CreelLimit; i++) c.Land(1, 50);
            Assert.IsFalse(c.Land(1, 60), "kova doldu");
            Assert.AreEqual(CareerState.CreelLimit, c.Jobs.creel.Count);
        }

        [Test]
        public void HoursWeatherAndCastChangeTheCatch()
        {
            double Mean(float hour, float rain, float cast, Func<int, int, double> of)
            {
                var r = new Random(4);
                double sum = 0;
                for (int i = 0; i < 6000; i++) { var (f, g) = FishBook.Bite(r, hour, rain, cast); Assert.That(g, Is.InRange(FishBook.All[f].Least, FishBook.All[f].Most)); sum += of(f, g); }
                return sum / 6000;
            }
            double Money(int f, int g) => FishBook.Price(f, g);
            Assert.That(Mean(12, 0, .5f, Money), Is.InRange(22, 60));
            Assert.Greater(Mean(12, 0, 1, Money), Mean(12, 0, 0, Money) * 1.25);
            Assert.Greater(Mean(20, 1, .5f, (f, _) => f == 7 ? 1 : 0), Mean(20, 0, .5f, (f, _) => f == 7 ? 1 : 0));
            Assert.Greater(Mean(20, 0, .5f, (f, _) => f == 7 ? 1 : 0), Mean(10, 0, .5f, (f, _) => f == 7 ? 1 : 0) * 2);
        }

        // Gerginliğe bakıp saran bir oyuncu küçük balığı hep, irisini çoğunlukla çeker; durmadan saran irisini koparır.
        [Test]
        public void AFishIsLandedWithCareAndLostWithoutIt()
        {
            (double won, double seconds) Try(int fish, Func<FishFight, bool, bool> play)
            {
                int won = 0;
                double time = 0;
                for (int seed = 0; seed < 120; seed++)
                {
                    var f = new FishFight(fish, (FishBook.All[fish].Least + FishBook.All[fish].Most) / 2, new Random(seed));
                    bool reel = false;
                    float t = 0;
                    for (; !f.Over && t < 90; t += 1 / 60f)
                    {
                        // Oyuncu saniyede altı kez karar verir.
                        if ((int)(t * 6) != (int)((t - 1 / 60f) * 6)) reel = play(f, reel);
                        f.Tick(1 / 60f, reel);
                    }
                    if (f.Landed) won++;
                    time += t;
                }
                return (won / 120.0, time / 120);
            }
            bool Careful(FishFight f, bool was) => f.Tension < (f.Pull > .35f ? .45f : .7f) || was && f.Tension < .74f && f.Pull < .3f;
            var small = Try(0, Careful);
            var blue = Try(7, Careful);
            var tuna = Try(13, Careful);
            string all = $"istavrit {small}, lüfer {blue}, orkinos {tuna}";
            Assert.Greater(small.won, .97, all);
            Assert.That(small.seconds, Is.InRange(2, 9), all);
            Assert.Greater(blue.won, .8, all);
            Assert.That(blue.seconds, Is.InRange(5, 22), all);
            Assert.Greater(tuna.won, .45, all);
            Assert.Less(tuna.seconds, 45, all);
            Assert.Less(Try(7, (_, _) => true).won, .15, "durmadan saran misinayı koparır");
            Assert.AreEqual(0, Try(0, (_, _) => false).won, "sarmayan balığı kaçırır");
        }
    }
}
