using System;

namespace Okey.Core.Career
{
    /// <summary>Hazır malın kabı. Kayıttaki sıradır; yalnız sona eklenir.</summary>
    public enum Pack { Bag, Jar, Box }

    /// <summary>Üstünde el işi yapılan tezgâh; aynı anda tek kişi çalışır.</summary>
    public class WorkSpot
    {
        public int Owner;
        public bool Hold(int id)
        {
            if (id == 0 || Owner != 0 && Owner != id) return false;
            Owner = id;
            return true;
        }
        public void Release(int id) { if (Owner == id) Owner = 0; }
        internal bool Mine(int id) => id != 0 && Owner == id;
    }

    /// <summary>Karıştırılan kâse.</summary>
    public sealed class MixBowl : WorkSpot
    {
        public float Progress, Spilled, LastSpeed;   // Spilled: hızlı karıştırınca dökülen, 0–1
        /// <summary>Karışımın puanı: dökmeden bitiren tam alır.</summary>
        public float Score => Math.Max(0, 1 - Spilled);
    }

    /// <summary>Tartılan, kapatılan ve etiketlenen paket.</summary>
    public sealed class PackBench : WorkSpot
    {
        public Pack Package;
        public float Grams, Pull;
        public bool Closed, Labeled, Skipped;
        public int Target => Package == Pack.Bag ? 50 : Package == Pack.Jar ? 100 : 250;
        public bool Perfect => Math.Abs(Grams - Target) <= Target * .03f;
    }

    // Elle karıştırma ve paketleme: kâsede düzenli daireler, terazide tam gram, kapakta sonuna kadar çekiş.
    public static class Packing
    {
        /// <summary>speed: tur/saniye, circle: dairesellik 0–1.</summary>
        public static bool Stir(MixBowl b, int id, float speed, float circle, float seconds)
        {
            if (!b.Mine(id) || b.Progress >= 1 || !(speed >= 0 && speed < float.PositiveInfinity && circle >= 0 && circle <= 1 && seconds > 0 && seconds <= 1)) return false;
            if (speed > 2) b.Spilled = Math.Min(1, b.Spilled + seconds * .5f);
            else
            {
                float smooth = b.LastSpeed == 0 ? 1 : Math.Max(0, 1 - Math.Abs(speed - b.LastSpeed));
                b.Progress = Math.Min(1, b.Progress + seconds * speed * circle * smooth / 6);
            }
            b.LastSpeed = speed;
            return true;
        }

        /// <summary>Geçilen karıştırma sıradan mal verir.</summary>
        public static bool SkipStir(MixBowl b, int id)
        {
            if (!b.Mine(id) || b.Progress >= 1) return false;
            (b.Progress, b.Spilled) = (1, .9f);
            return true;
        }

        static bool Open(PackBench w, int id) => w.Mine(id) && !w.Closed;
        public static bool Weigh(PackBench w, int id, float delta)
        {
            if (!Open(w, id) || !(w.Grams + delta >= 0 && w.Grams + delta <= 2 * w.Target)) return false;
            w.Grams += delta;
            w.Pull = 0;
            return true;
        }
        public static bool Seal(PackBench w, int id, float pull)
        {
            if (!Open(w, id) || w.Grams <= 0 || !(pull > 0 && pull <= 1)) return false;
            w.Pull = Math.Min(1, w.Pull + pull);
            w.Closed = w.Pull >= 1;
            return true;
        }
        public static bool Label(PackBench w, int id)
        {
            if (!w.Mine(id) || !w.Closed || w.Labeled) return false;
            return w.Labeled = true;
        }

        public static bool SkipWeigh(PackBench w, int id) => Weigh(w, id, w.Target - w.Grams) && (w.Skipped = true);
        public static bool SkipSeal(PackBench w, int id) => Seal(w, id, 1) && (w.Skipped = true);
        public static bool SkipLabel(PackBench w, int id) => Label(w, id) && (w.Skipped = true);
    }
}
