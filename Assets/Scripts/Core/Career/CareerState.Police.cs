using System;

namespace Okey.Core.Career
{
    /// <summary>Polisle ilgili kayıt: sabah kesilecek ceza ve kaçışların bıraktığı iz.</summary>
    [Serializable]
    public sealed class PoliceData
    {
        public int ticket;          // plakaya yazılan, sabah ödenecek ceza
        public int stops, escapes;
        public float heat;          // 0–3: kaçtıkça artar, her sabah azalır; çarpan ceza ve kovalamacadır
        public int plead = -1;      // son rica edilen gün: günde bir kez
        [NonSerialized] public bool towed; // aramada mal çıktı: araç çekilecek
    }

    public enum StopKind { Speed, Drunk, Goods }

    // Şehrin polisi: radar, akşam alkol çevirmesi, kaçınca kovalamaca.
    public sealed partial class CareerState
    {
        public const int SpeedSlack = 8;            // km/sa: bu kadarı görmezden gelinir
        public const int DrunkLimit = 25, CellDrunk = 70, DrunkFine = 3000, TowFee = 500;
        public const float ChaseFor = 40, ChaseFree = 95; // saniye ve metre: bu kadar dayanan ya da bu kadar açılan kurtulur

        public PoliceData Police => Data.police ??= new PoliceData();

        /// <summary>Hız cezası: aşılan her km için artar, kaçmış plakaya daha ağır yazılır. Sınırın biraz üstü 0'dır.</summary>
        public int SpeedFine(float kmh, int limit)
        {
            float over = kmh - limit - SpeedSlack;
            if (over <= 0) return 0;
            return (int)Math.Round((250 + over * 25) * (1 + Police.heat * .5f) / 50) * 50;
        }

        /// <summary>Alkol çevirmesi akşam 20.00'den sabaha kadardır.</summary>
        public bool DrunkHours { get { float h = Data.minute / 60 % 24; return h is >= 20 or < 5; } }

        public bool OverDrunk => Drunk >= DrunkLimit;

        /// <summary>Durunca kesilen ceza.</summary>
        public int StopFine(StopKind kind, float kmh, int limit) => kind == StopKind.Goods ? HotFine : kind == StopKind.Drunk ? (int)Math.Round(DrunkFine * (1 + Police.heat * .5f) / 50) * 50 : SpeedFine(kmh, limit);

        /// <summary>Ceza yerinde ödenir; cepte yoksa kalanı plakaya yazılır ve sabah kesilir. Dönen: peşin ödenen.</summary>
        public int PayStop(int fine, string what = "Trafik cezası")
        {
            int paid = (int)Math.Min(fine, Math.Max(0, Data.money));
            if (paid > 0)
            {
                Note("Nakit");
                Data.money -= paid;
                Note(what);
            }
            Police.ticket += fine - paid;
            Police.stops++;
            return paid;
        }

        /// <summary>Rica: tutarsa ceza yarıya iner, tutmazsa dörtte bir artar. Ünlünün hatırı sayılır. Günde bir kez.</summary>
        public bool CanPlead => Police.plead != Data.day;
        public int PleadChance => Math.Min(70, 35 + 6 * Title);
        public (bool heard, int fine) Plead(int fine, Random luck)
        {
            Police.plead = Data.day;
            bool heard = luck.Next(100) < PleadChance;
            return (heard, (int)Math.Round((heard ? .5 : 1.25) * fine / 50) * 50);
        }

        /// <summary>Kaçtı: ceza plakaya bir buçuk kat yazılır, polis onu bir süre unutmaz.</summary>
        public int Escaped(int fine)
        {
            int written = (int)Math.Round(fine * 1.5 / 50) * 50;
            Police.ticket += written;
            Police.escapes++;
            Police.heat = Math.Min(3, Police.heat + 1);
            return written;
        }

        /// <summary>Sabah: plakaya yazılan ceza cepten kesilir (yetmezse kalan durur), iz soğur.</summary>
        int PoliceMorning()
        {
            Police.heat = Math.Max(0, Police.heat - .5f);
            int paid = (int)Math.Min(Police.ticket, Math.Max(0, Data.money));
            if (paid == 0) return 0;
            Note("Nakit");
            Data.money -= paid;
            Note("Trafik cezası");
            Police.ticket -= paid;
            return paid;
        }
    }
}
