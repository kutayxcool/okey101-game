using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestCityCare
    {
        static CareerState With(long money, int day = 3)
        {
            var c = new CareerState();
            c.Data.money = money;
            c.Data.day = day;
            return c;
        }

        [Test]
        public void WeatherDependsOnlyOnTheDayAndStartsClear()
        {
            Assert.AreEqual(CitySkies.Kind.Clear, CitySkies.Of(0));
            Assert.AreEqual(CitySkies.Kind.Clear, CitySkies.Of(1));
            var days = Enumerable.Range(2, 400).ToArray();
            CollectionAssert.AreEqual(days.Select(CitySkies.Of), days.Select(CitySkies.Of));
            Assert.That(days.Count(d => CitySkies.Of(d) == CitySkies.Kind.Rain), Is.InRange(70, 140));
            Assert.That(days.Count(d => CitySkies.Of(d) == CitySkies.Kind.Fog), Is.InRange(35, 95));
            // İlk iki haftada ikisi de görülür.
            Assert.IsTrue(days.Take(14).Any(d => CitySkies.Of(d) == CitySkies.Kind.Rain));
            Assert.IsTrue(days.Take(21).Any(d => CitySkies.Of(d) == CitySkies.Kind.Fog));
        }

        [Test]
        public void RainAndFogComeAndGoSlowly()
        {
            for (int d = 0; d < 60; d++)
                for (float m = 6 * 60; m < 28 * 60; m += 5)
                {
                    foreach (var f in new System.Func<int, float, float>[] { CitySkies.Rain, CitySkies.Fog, CitySkies.Wet, CitySkies.Cloud })
                    {
                        Assert.That(f(d, m), Is.InRange(0f, 1f));
                        if (f != CitySkies.Fog || m > 6 * 60) Assert.Less(System.Math.Abs(f(d, m + 5) - f(d, m)), .21f, $"gün {d} dakika {m}");
                    }
                    Assert.IsFalse(CitySkies.Rain(d, m) > 0 && CitySkies.Fog(d, m) > 0);
                    Assert.GreaterOrEqual(CitySkies.Wet(d, m) + .001f, CitySkies.Rain(d, m));
                }
        }

        [Test]
        public void RadarForgivesALittleThenCharges()
        {
            var c = With(10000);
            Assert.AreEqual(0, c.SpeedFine(50, 50));
            Assert.AreEqual(0, c.SpeedFine(58, 50));
            int light = c.SpeedFine(62, 50), heavy = c.SpeedFine(100, 50);
            Assert.Greater(light, 0);
            Assert.Greater(heavy, light);
            Assert.AreEqual(0, heavy % 50);
            Assert.Less(heavy, 2000); // orta zorluk: tek ceza batırmaz
        }

        [Test]
        public void AFineIsPaidOnTheSpotAndTheRestWaitsForMorning()
        {
            var c = With(300);
            Assert.AreEqual(300, c.PayStop(1000));
            Assert.AreEqual(0, c.Money);
            Assert.AreEqual(700, c.Police.ticket);
            c.Data.money = 5000;
            c.Morning();
            Assert.AreEqual(0, c.Police.ticket);
            Assert.AreEqual(5000 + c.DailyIncome - 700, c.Money);
        }

        [Test]
        public void EscapingCostsMoreAndIsRememberedForAWhile()
        {
            var c = With(10000);
            int calm = c.SpeedFine(90, 50);
            Assert.AreEqual(600, c.Escaped(400));
            Assert.AreEqual(600, c.Police.ticket);
            Assert.Greater(c.SpeedFine(90, 50), calm);
            for (int i = 0; i < 9; i++) c.Escaped(400);
            Assert.AreEqual(3, c.Police.heat);
            c.Data.money = 100000;
            for (int i = 0; i < 6; i++) c.Morning();
            Assert.AreEqual(0, c.Police.heat);
            Assert.AreEqual(calm, c.SpeedFine(90, 50));
        }

        [Test]
        public void PleadingWorksOnceADayAndCutsBothWays()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 60; i++)
            {
                var c = With(10000);
                Assert.IsTrue(c.CanPlead);
                var (heard, fine) = c.Plead(1000, new System.Random(i));
                Assert.AreEqual(heard ? 500 : 1250, fine);
                Assert.IsFalse(c.CanPlead);
                seen.Add(fine);
                c.Data.day++;
                Assert.IsTrue(c.CanPlead);
            }
            Assert.AreEqual(2, seen.Count);
        }

        [Test]
        public void DrunkCheckRunsAtNight()
        {
            var c = With(10000);
            foreach (var (hour, on) in new[] { (12f, false), (19.9f, false), (20f, true), (23f, true), (25f, true), (28.9f, true) })
            {
                c.Data.minute = hour * 60;
                Assert.AreEqual(on, c.DrunkHours, $"saat {hour}");
            }
        }

        [Test]
        public void WhoFaintsWakesAtTheHospital()
        {
            var c = With(10000);
            c.Data.place = (int)CareerPlace.Meydan;
            c.Recover(Trouble.Faint);
            Assert.AreEqual(CareerPlace.Fener, c.Place);
            Assert.AreEqual(10000 - CareerState.FaintBill, c.Money);
            var hospital = RichCity.Spots[(int)RichCity.Place.Clinic];
            Assert.AreEqual(CareerPlace.Fener, hospital.District);
        }

        [Test]
        public void TheDoctorHelpsOnlyWhoNeedsIt()
        {
            var c = With(1000);
            Assert.IsFalse(c.Weak);
            Assert.IsFalse(c.CanExamine(out _));
            _ = c.Drunk;
            var n = c.Data.needs;
            (n.food, n.water, n.drunk, n.hangover) = (12, 9, 60, true);
            Assert.IsTrue(c.Weak);
            Assert.IsTrue(c.CanExamine(out _));
            float at = c.Data.minute;
            Assert.AreEqual(CareerState.ExamFee, c.Examine());
            Assert.AreEqual(1000 - CareerState.ExamFee, c.Money);
            Assert.AreEqual(at + CareerState.ExamMinutes, c.Data.minute, .01f);
            Assert.IsFalse(c.Weak);
            Assert.Less(c.Drunk, 31);
            c.Data.money = 10;
            n.food = 5;
            Assert.IsFalse(c.CanExamine(out var why));
            Assert.IsNotNull(why);
        }
    }
}
