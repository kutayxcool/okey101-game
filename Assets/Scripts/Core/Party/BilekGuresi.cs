using System;

namespace Okey.Core.Party
{
    /// <summary>
    /// Bilek güreşi: iki kişi, üçte iki alan kazanır. Göstergede bir ibre gidip gelir, ortadaki yeşil dilimde basan bileği iter; dilim her
    /// itişte daralır, ibre hızlanır. Kaçıran gücünden yer. Bilek yüzde yüze varınca ya da süre dolunca raundu öndeki alır.
    /// Vuruşun yeri oyuncunun ekranında ölçülür, sunucu yalnız zamanını ve sınırını denetler.
    /// </summary>
    public sealed class BilekGame : PartyGame
    {
        public const double Goal = 100, RoundTime = 30, MinGap = .28;
        public const int Rounds = 2;                       // kazanmak için alınacak raunt
        readonly double[] last = { -9, -9 };
        double strain;
        public double Lean { get; private set; }           // artı: 0 numaralı koltuk önde, eksi: 1 numaralı
        public double[] Power { get; } = { 1, 1 };         // kalan güç, 0–1
        public int[] Streak { get; } = new int[2];
        public int[] Won { get; } = new int[2];
        public int Round { get; private set; } = 1;
        public double Clock { get; private set; }
        public double Wait { get; private set; } = 3;      // raunt başlamadan geri sayım
        public int LastWinner { get; private set; } = -1;
        public bool Fighting => !Over && Wait <= 0;

        public BilekGame(Random random) : base(random, new[] { true, true }) => Emit(PartyEventKind.Started, -1, Round);

        /// <summary>İbrenin gidiş geliş süresi (saniye) ve yeşil dilimin yarı genişliği (göstergenin yarısı 1).</summary>
        public static double PeriodFor(int streak) => Math.Max(.95, 1.7 - .07 * streak);
        public static double ZoneFor(int streak) => Math.Max(.13, .30 - .018 * streak);
        public const double Core = .35;                    // dilimin tam ortası sayılan payı
        public double Zone(int s) => ZoneFor(Streak[s]);

        /// <summary>Zamanı ilerletir. Bırakılan bilek yavaşça ortaya döner.</summary>
        public void Step(double dt)
        {
            if (Over) return;
            if (Wait > 0) { Wait = Math.Max(0, Wait - dt); return; }
            Clock += dt;
            strain += dt;
            for (int s = 0; s < 2; s++) Power[s] = Math.Min(1, Power[s] + dt * .055);
            if (strain > 1.2) Lean -= Math.Sign(Lean) * Math.Min(Math.Abs(Lean), dt * 3);
            if (Clock >= RoundTime) EndRound(Lean > 0 ? 0 : Lean < 0 ? 1 : random.Next(2));
        }

        /// <summary>Oyuncu bastı: at, ibrenin ortadan uzaklığıdır (0 tam orta, 1 uç).</summary>
        public bool Push(int s, double at)
        {
            if (!Fighting || (uint)s > 1) return Fail("Raunt daha başlamadı.");
            if (Clock - last[s] < MinGap) return Fail("Nefes al, bu kadar sık basılmaz.");
            last[s] = Clock;
            at = Math.Min(1, Math.Abs(at));
            double zone = Zone(s);
            if (at > zone)
            {
                Streak[s] = 0;
                Power[s] = Math.Max(.25, Power[s] - .16);
                Emit(PartyEventKind.Slipped, s, (int)(at * 100));
                return true;
            }
            bool perfect = at < zone * Core;
            // Yorulan az iter; köşeye sıkışan bilek biraz daha dirençlidir.
            double push = (perfect ? 15 : 9.5) * (.55 + .45 * Power[s]);
            double lead = s == 0 ? Lean : -Lean;
            if (lead > 55) push *= .8;
            Power[s] = Math.Max(.25, Power[s] - .05);
            Streak[s]++;
            strain = 0;
            Lean += s == 0 ? push : -push;
            Emit(PartyEventKind.Pushed, s, perfect ? 2 : 1, (int)Math.Round(Lean));
            if (Math.Abs(Lean) >= Goal) EndRound(Lean > 0 ? 0 : 1);
            return true;
        }

        void EndRound(int winner)
        {
            LastWinner = winner;
            Won[winner]++;
            Emit(PartyEventKind.RoundWon, winner, Round, Won[winner]);
            if (Won[winner] == Rounds) { Win(winner); return; }
            Round++;
            Lean = Clock = strain = 0;
            Wait = 4;
            for (int s = 0; s < 2; s++) { Power[s] = 1; Streak[s] = 0; last[s] = -9; }
        }
    }

    /// <summary>Rakibin eli: gücüne göre dilimi tutturma payı ve basma sıklığı.</summary>
    public sealed class BilekBot
    {
        // 0 acemi … 5 usta: isabet payı ve iki basış arası (saniye).
        static readonly (double hit, double gap)[] levels = { (.50, 1.35), (.58, 1.22), (.66, 1.12), (.74, 1.02), (.81, .95), (.88, .88) };
        readonly Random random;
        readonly int level;
        double next = 1;
        public BilekBot(int level, Random random) { this.level = Math.Max(0, Math.Min(5, level)); this.random = random; }

        public void Tick(BilekGame g, int s)
        {
            if (!g.Fighting) { next = 1; return; }
            if (g.Clock < next) return;
            var (hit, gap) = levels[level];
            next = g.Clock + gap * (.75 + .5 * random.NextDouble());
            double zone = g.Zone(s);
            g.Push(s, random.NextDouble() < hit ? zone * random.NextDouble() : zone + .05 + random.NextDouble() * .5);
        }
    }
}
