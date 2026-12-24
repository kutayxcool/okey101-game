using System;
using Okey.Core;

namespace Okey.Game
{
    // Bağlantısı kopan oyuncunun koltuğu bir süre boş bekler, süre dolunca yerine bot oturur. Kendi isteğiyle kalkanın yerine bot hemen geçer.
    internal sealed partial class Match
    {
        /// <summary>Tek kopuşta ve bir masa boyunca bir oyuncu için en çok beklenen saniye.</summary>
        internal const float SeatWait = 45, SeatPatience = 120;
        /// <summary>Sahibi bağlı değilken insansız denemeler (duman testi) beklemez; geri dönme denemesi bunu açar.</summary>
        internal static bool HoldInTests;

        readonly float[] awayUntil = new float[RoomRules.MaxSeats], awayFrom = new float[RoomRules.MaxSeats], waited = new float[RoomRules.MaxSeats];
        readonly string[] keys = new string[RoomRules.MaxSeats];
        readonly bool[] goodbye = new bool[RoomRules.MaxSeats];

        bool Away(int s) => (uint)s < (uint)N && awayUntil[s] > 0;
        /// <summary>Koltuğun sahibi var mı: bağlı ya da kopmuş ama hâlâ bekleniyor.</summary>
        bool Human(int s) => clients[s].HasValue || Away(s);

        /// <summary>Oyuncu masadan kendi isteğiyle kalkıyor; koltuğu beklenmez.</summary>
        public void Bye(ulong id)
        {
            int s = Seat(id);
            if (s >= 0) goodbye[s] = true;
        }

        // Koltuğu bekletir; beklenmeyecekse false.
        bool Hold(int s)
        {
            float wait = Math.Min(SeatWait, SeatPatience - waited[s]);
            if (goodbye[s] || wait < 5 || AutoplayHumans && !HoldInTests) return false;
            awayFrom[s] = session.Now;
            awayUntil[s] = session.Now + wait;
            seats[s].away = (int)Math.Ceiling(wait);
            session.Log($"OKEY seat waiting seat={s}");
            return true;
        }

        void EndWait(int s)
        {
            if (!Away(s)) return;
            waited[s] += session.Now - awayFrom[s];
            awayUntil[s] = 0;
            seats[s].away = 0;
        }

        void TakeOver(int s)
        {
            EndWait(s);
            seats[s].bot = true;
            next = session.Now + Delay;
            session.Log($"OKEY bot takeover seat={s}");
        }

        void WatchAway()
        {
            bool changed = false;
            for (int s = 0; s < N; s++)
            {
                if (!Away(s)) continue;
                int left = (int)Math.Ceiling(awayUntil[s] - session.Now);
                if (left <= 0) TakeOver(s);
                else if (left == seats[s].away) continue;
                else seats[s].away = left;
                changed = true;
            }
            if (changed) Publish();
        }

        // Kurucu beklemek istemedi: boş koltuklara botlar geçer.
        void StopWaiting()
        {
            bool changed = false;
            for (int s = 0; s < N; s++) if (Away(s)) { TakeOver(s); changed = true; }
            if (changed) Publish();
        }
    }
}
