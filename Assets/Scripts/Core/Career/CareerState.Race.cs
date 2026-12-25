using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Sokak yarışçısı: kendi sınıfından bir araçla gelir, hızı oyuncunun aracına göre ölçülür.</summary>
    public sealed class Racer
    {
        public readonly string Name, Note, Before, Won, Lost;   // Won: oyuncu kazanınca, Lost: kaybedince söylediği
        public readonly int Stake, Fame;                        // en küçük bahis ve ilk yenilgisinin ünü
        public readonly float Pace, Bend;                       // düz yolda oyuncunun son hızına oranı, köşedeki hızı (m/sn)
        public readonly int Paint, Stripe, Neon;
        public Racer(string name, int stake, int fame, float pace, float bend, int paint, int stripe, int neon, string note, string before, string won, string lost) =>
            (Name, Stake, Fame, Pace, Bend, Paint, Stripe, Neon, Note, Before, Won, Lost) = (name, stake, fame, pace, bend, paint, stripe, neon, note, before, won, lost);
    }

    [Serializable]
    public sealed class RaceData
    {
        public int[] wins, losses, today;                       // yarışçı sırasıyla
        public int day = -1;
        public float[] best;                                    // pist başına en iyi derece, sn; 0: yok
        public long earned;
    }

    // Bahisli sokak yarışı: beş rakip, iki pist. Bahis çıkışta kesilir, kazanan iki katını alır.
    public sealed partial class CareerState
    {
        public const int RacesPerDay = 2;                       // aynı yarışçıyla günde
        public static readonly int[] RaceStakes = { 1, 2, 5 };
        public static readonly string[] RaceTracks = { "İç halka", "Dış halka" };

        public static readonly Racer[] Racers =
        {
            new("Çırak Emre", 100, 4, .70f, 5.4f, 6, 0, 0, "Veysel Usta'nın çırağı. Frene erken basar.", "Abi yavaş git, ustanın motoru bu.", "Helal abi, tozunu yuttum.", "Gördün mü? Usta duymasın!"),
            new("Kurye Aslı", 300, 6, .77f, 6.1f, 3, 15, 0, "Bütün gün paket taşır, sokakları ezbere bilir.", "Paketleri bıraktım, gerisi kolay.", "Bugün zili sen çaldın.", "Siparişin teslim edildi."),
            new("Kaptan Rasim", 1000, 10, .83f, 6.8f, 9, 1, 2, "Otuz yıl dolmuş sürdü. Virajda gaz kesmez.", "Tutunun, kalkıyoruz.", "Durakta inecek var, o da benmişim.", "Son durak, inelim."),
            new("Gece Kuşu Selda", 3000, 15, .88f, 7.5f, 14, 8, 5, "Neonları yanınca sokak susar.", "Arkamdaki ışığı takip et.", "Bu gece yıldız sensin.", "Işığım gözünü mü aldı?"),
            new("Şampiyon Tuna", 10000, 25, .93f, 8.2f, 15, 5, 3, "Üç yıldır yenilmedi. Kupaları arabaya sığmıyor.", "Kaybetmeyi hatırlamıyorum.", "Demek böyle bir şeymiş. Kupa senin.", "Bir kupa daha. Yer kalmadı."),
        };

        public RaceData Race
        {
            get
            {
                var r = Data.race ??= new RaceData();
                Fill(ref r.wins, Racers.Length);
                Fill(ref r.losses, Racers.Length);
                Fill(ref r.today, Racers.Length);
                Fill(ref r.best, RaceTracks.Length);
                return r;
            }
        }

        /// <summary>İlk yarışçı hep açıktır; sonraki, öncekini yenince kabul eder.</summary>
        public bool RacerOpen(int who) => who == 0 || Race.wins[who - 1] > 0;
        public int RacesLeft(int who) => Race.day == Data.day ? Math.Max(0, RacesPerDay - Race.today[who]) : RacesPerDay;

        public bool CanRace(int who, int times, RideData ride, out string why)
        {
            why = !Running ? "Kariyer bitti."
                : ride == null ? "Yarışa kendi aracınla gir: üstüne bin, çizgiye yanaş."
                : !RacerOpen(who) ? $"{Racers[who].Name} önce {Racers[who - 1].Name} yenilsin diyor."
                : RacesLeft(who) == 0 ? "Bugünlük bu kadar. Yarın yine gel."
                : OverDrunk ? "Bu kafayla çizgiye çıkılmaz. Ayıl da gel."
                : ride.wear >= 90 ? "Araç bu hâlde yarış çıkarmaz. Önce ustaya götür."
                : Dry(ride) ? "Depo boş, bu yakıtla ilk köşeyi dönemezsin."
                : Data.money < Racers[who].Stake * times ? "Bahse paran yetmiyor." : null;
            return why == null;
        }

        /// <summary>Bahsi keser. Yarıda bırakan kaybetmiş sayılır.</summary>
        public bool StartRace(int who, int times, RideData ride)
        {
            if (!CanRace(who, times, ride, out _)) return false;
            if (Race.day != Data.day) (Race.day, Race.today) = (Data.day, new int[Racers.Length]);
            Race.today[who]++;
            Race.losses[who]++;
            long stake = Racers[who].Stake * times;
            Race.earned -= stake;
            Note("Nakit");
            Data.money -= stake;
            Note("Yarış");
            return true;
        }

        /// <summary>Kazanılan yarış: bahsin iki katı döner. Dönen: ilk galibiyetin ünü.</summary>
        public int WinRace(int who, int times, int track, float seconds, out bool record)
        {
            record = false;
            if (!Running) return 0;
            var r = Race;
            r.losses[who]--;
            bool first = r.wins[who]++ == 0;
            long pay = 2L * Racers[who].Stake * times;
            r.earned += pay;
            Note("Nakit");
            Data.money += pay;
            Note("Yarış");
            record = Clocked(track, seconds);
            if (!first) return 0;
            AddFame(Racers[who].Fame);
            return Racers[who].Fame;
        }

        /// <summary>Bitirilen turun derecesi; en iyisiyse yazılır.</summary>
        public bool Clocked(int track, float seconds)
        {
            var r = Race;
            if (seconds <= 0 || r.best[track] > 0 && r.best[track] <= seconds) return false;
            r.best[track] = seconds;
            return true;
        }

        /// <summary>
        /// Rakibin bir sonraki hızı. gap: önündeyse artı, metre. Çok öne geçen biraz bekler, geride kalan biraz asılır.
        /// </summary>
        public static float RacerSpeed(int who, float now, float top, float pull, float corner, float gap, float dt)
        {
            var r = Racers[who];
            float best = top * r.Pace * (gap > 25 ? .90f : gap < -25 ? 1.05f : 1);
            // corner: önündeki köşenin uzaklığı; köşede 0.
            float bend = Math.Min(best, r.Bend), want = Math.Min(best, (float)Math.Sqrt(bend * bend + 2 * 6.5f * Math.Max(0, corner)));
            float push = pull * .92f * (1 - .72f * (now / Math.Max(1, top)) * (now / Math.Max(1, top)));
            return now < want ? Math.Min(want, now + push * dt) : Math.Max(want, now - 9 * dt);
        }

        /// <summary>Rakibin bir turu yalnız başına bitirme süresi: köşeler arası düz uzunluklar verilir.</summary>
        public static float RacerLap(int who, float top, float pull, params float[] straights)
        {
            float t = 0, v = 0;
            const float dt = .05f, bend = 7;                    // köşe yayının boyu
            for (int i = 0; i < straights.Length; i++)
            {
                for (float s = 0; s < straights[i]; t += dt) s += (v = RacerSpeed(who, v, top, pull, i == straights.Length - 1 ? 999 : straights[i] - s, 0, dt)) * dt;
                if (i < straights.Length - 1) for (float s = 0; s < bend; t += dt) s += (v = RacerSpeed(who, v, top, pull, 0, 0, dt)) * dt;
            }
            return t;
        }

        // ---------- Kayıp okey taşları ----------

        public const int StoneCount = 30;
        public const int StonePay = 250, StoneSet = 25000, StoneFame = 40;
        /// <summary>Her beşinci taşın ek ödülü.</summary>
        public static int StoneBonus(int found) => found % 5 == 0 ? 500 * (found / 5) : 0;

        public bool HasStone(int i) => (Data.stones >> i & 1) != 0;
        public int Stones
        {
            get { int n = 0; for (int i = 0; i < StoneCount; i++) if (HasStone(i)) n++; return n; }
        }

        /// <summary>Taşı cebe atar. Dönen: gelen para; daha önce bulunduysa 0.</summary>
        public int FindStone(int i)
        {
            if (!Running || (uint)i >= StoneCount || HasStone(i)) return 0;
            Data.stones |= 1 << i;
            int n = Stones, pay = StonePay + StoneBonus(n) + (n == StoneCount ? StoneSet : 0);
            Note("Nakit");
            Data.money += pay;
            Note("Kayıp taşlar");
            if (n % 5 == 0) AddFame(2);
            if (n == StoneCount) AddFame(StoneFame);
            return pay;
        }
    }
}
