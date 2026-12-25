using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    // Sokak yarışı ve kayıp okey taşları.
    public class TestRace
    {
        static CareerState Rich(long money = 200000)
        {
            var s = new CareerState();
            s.Data.money = money;
            Assert.That(s.BuyRide(0, 0, 0, 0, out _), Is.True);
            return s;
        }
        static readonly float[] Inner = { 85, 108, 102, 108, 20 }, Outer = { 85, 128, 251, 128, 160 };

        [Test]
        public void RivalsOpenOneByOne()
        {
            var s = Rich();
            var ride = s.Rides[0];
            Assert.That(s.CanRace(0, 1, ride, out _), Is.True);
            Assert.That(s.CanRace(1, 1, ride, out var why), Is.False);
            Assert.That(why, Does.Contain(CareerState.Racers[0].Name));
            Assert.That(s.StartRace(0, 1, ride), Is.True);
            s.WinRace(0, 1, 0, 60, out _);
            Assert.That(s.CanRace(1, 1, ride, out _), Is.True);
        }

        [Test]
        public void StakeLeavesAtTheStartAndDoublesOnWin()
        {
            var s = Rich();
            long had = s.Money;
            int fame = s.Data.fame;
            Assert.That(s.StartRace(0, 5, s.Rides[0]), Is.True);
            Assert.That(s.Money, Is.EqualTo(had - 500));
            Assert.That(s.Race.losses[0], Is.EqualTo(1), "bırakan kaybetmiş sayılır");
            Assert.That(s.WinRace(0, 5, 0, 61.5f, out bool record), Is.EqualTo(CareerState.Racers[0].Fame));
            Assert.That(record, Is.True);
            Assert.That(s.Money, Is.EqualTo(had + 500));
            Assert.That(s.Data.fame, Is.EqualTo(fame + CareerState.Racers[0].Fame));
            Assert.That((s.Race.wins[0], s.Race.losses[0]), Is.EqualTo((1, 0)));
            // İkinci galibiyet ün vermez, daha yavaş derece yazılmaz.
            s.StartRace(0, 1, s.Rides[0]);
            Assert.That(s.WinRace(0, 1, 0, 70, out record), Is.EqualTo(0));
            Assert.That(record, Is.False);
            Assert.That(s.Race.best[0], Is.EqualTo(61.5f));
        }

        [Test]
        public void TwoRacesADayWithTheSameRival()
        {
            var s = Rich();
            var ride = s.Rides[0];
            for (int i = 0; i < CareerState.RacesPerDay; i++) Assert.That(s.StartRace(0, 1, ride), Is.True);
            Assert.That(s.StartRace(0, 1, ride), Is.False);
            s.Morning(true);
            Assert.That(s.RacesLeft(0), Is.EqualTo(CareerState.RacesPerDay));
        }

        [Test]
        public void NoRaceWithoutMoneyFuelOrASoberDriver()
        {
            var s = Rich();
            var ride = s.Rides[0];
            Assert.That(s.CanRace(0, 1, null, out _), Is.False);
            ride.wear = 95;
            Assert.That(s.CanRace(0, 1, ride, out _), Is.False);
            ride.wear = 0;
            s.Data.money = CareerState.Racers[0].Stake * 2;
            Assert.That(s.CanRace(0, 5, ride, out _), Is.False);
            Assert.That(s.CanRace(0, 2, ride, out _), Is.True);
            Assert.That(s.Drunk, Is.LessThan(CareerState.DrunkLimit));
            s.Data.needs.drunk = CareerState.DrunkLimit + 5;
            Assert.That(s.CanRace(0, 1, ride, out _), Is.False);
        }

        // Her araçta basamaklar sırayla zorlaşır; köşeyi 7 m/sn ile dönen, düzde gazı tam açan sürücü hepsini geçebilir.
        [Test]
        public void EveryRivalIsBeatableAndHarderThanTheLast()
        {
            for (int m = 0; m < CareerState.RideModels.Length; m++)
            {
                var ride = CareerState.RideModels[m];
                foreach (var track in new[] { Inner, Outer })
                {
                    float last = 9999, mine = Human(ride.Top, ride.Pull, track);
                    for (int who = 0; who < CareerState.Racers.Length; who++)
                    {
                        float lap = CareerState.RacerLap(who, ride.Top, ride.Pull, track);
                        Assert.That(lap, Is.LessThan(last), $"{ride.Name} {who}");
                        last = lap;
                    }
                    Assert.That(mine, Is.LessThan(last), $"{ride.Name}: iyi süren {mine:F1}, şampiyon {last:F1}");
                    Assert.That(CareerState.RacerLap(0, ride.Top, ride.Pull, track), Is.GreaterThan(mine * 1.12f), $"{ride.Name}: çırak kolay");
                }
            }
        }
        static float Human(float top, float pull, float[] straights)
        {
            float t = 0, v = 0, bend = System.Math.Min(top, 8f);
            const float dt = .05f;
            for (int i = 0; i < straights.Length; i++)
            {
                bool end = i == straights.Length - 1;
                for (float s = 0; s < straights[i]; t += dt)
                {
                    float want = end ? top : System.Math.Min(top, (float)System.Math.Sqrt(bend * bend + 2 * 8 * (straights[i] - s)));
                    v = v < want ? System.Math.Min(want, v + pull * (1 - .72f * (v / top) * (v / top)) * dt) : System.Math.Max(want, v - 8.5f * dt);
                    s += v * dt;
                }
                if (!end) t += 7 / bend;
            }
            return t;
        }

        [Test]
        public void StonesPayOnceAndTheSetPaysBig()
        {
            var s = Rich();
            long had = s.Money;
            Assert.That(s.FindStone(3), Is.EqualTo(CareerState.StonePay));
            Assert.That(s.FindStone(3), Is.EqualTo(0));
            Assert.That(s.FindStone(CareerState.StoneCount), Is.EqualTo(0));
            long sum = CareerState.StonePay;
            for (int i = 0; i < CareerState.StoneCount; i++) sum += s.FindStone(i);
            Assert.That(s.Stones, Is.EqualTo(CareerState.StoneCount));
            Assert.That(s.Money, Is.EqualTo(had + sum));
            Assert.That(sum, Is.EqualTo(30 * 250 + 500 * 21 + 25000));
        }
    }
}
