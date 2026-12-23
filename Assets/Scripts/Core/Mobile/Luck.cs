using System;

namespace Okey.Core.Mobile
{
    /// <summary>Mobil oyunların zarı: hızlı, tohumlanabilir (testler için) ve her tur baştan bağımsızdır.</summary>
    public sealed class Luck
    {
        ulong state;

        public Luck(ulong seed) { state = seed; }
        public static Luck Fresh()
        {
            var b = Guid.NewGuid().ToByteArray();
            return new Luck(BitConverter.ToUInt64(b, 0) ^ BitConverter.ToUInt64(b, 8));
        }

        /// <summary>Yeni bir tohum: aynı tohum aynı turu kurar (kazanç tekrarı).</summary>
        public ulong Seed() => Raw();

        ulong Raw()
        {
            ulong z = state += 0x9E3779B97F4A7C15;
            z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9;
            z = (z ^ z >> 27) * 0x94D049BB133111EB;
            return z ^ z >> 31;
        }

        public int Next(int count) => (int)((Raw() >> 32) * (ulong)count >> 32);
        public double Unit() => (Raw() >> 11) * (1.0 / (1UL << 53));
        public bool Chance(double p) => Unit() < p;
        public void Shuffle<T>(T[] a)
        {
            for (int i = a.Length - 1; i > 0; i--) { int j = Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
        }
    }

    /// <summary>Ağırlıklı seçim: Pick, ağırlığıyla orantılı olasılıkla bir sıra numarası verir.</summary>
    public sealed class Odds
    {
        readonly double[] edge;

        public Odds(params double[] weights)
        {
            edge = new double[weights.Length];
            double sum = 0, at = 0;
            foreach (double w in weights) sum += w;
            for (int i = 0; i < weights.Length; i++) edge[i] = (at += weights[i]) / sum;
            edge[weights.Length - 1] = 1;
        }

        /// <summary>Simgeler: ilk (en değerli) en seyrek, sonuncu en sık. tilt büyüdükçe ucuz simgeler çoğalır.</summary>
        public static Odds Tilted(int count, double tilt)
        {
            var w = new double[count];
            for (int i = 0; i < count; i++) w[i] = Math.Exp(tilt * i / (count - 1));
            return new Odds(w);
        }

        public int Pick(Luck luck)
        {
            double u = luck.Unit();
            int i = 0;
            while (u >= edge[i]) i++;
            return i;
        }
    }
}
