using System;

namespace Okey.Core.Career
{
    // Şehir Hastanesi: muayene toparlar, bayılan burada uyanır.
    public sealed partial class CareerState
    {
        public const int ExamFee = 300, ExamMinutes = 40;

        /// <summary>Ayakta zor duran: aç, susuz ya da akşamdan kalma.</summary>
        public bool Weak { get { NeedsNow(); return Needs.food < LowNeed || Needs.water < LowNeed || Hungover; } }

        /// <summary>Doktor yalnız işi olana bakar.</summary>
        public bool CanExamine(out string why)
        {
            NeedsNow();
            why = Needs.food >= 60 && Needs.water >= 60 && Needs.drunk < 10 && !Hungover ? "Doktor Nihal: “Sapasağlamsın. Boşuna para verme.”"
                : Data.money < ExamFee ? $"Doktor Nihal: “Muayene {ExamFee} dolar. Paran olunca gel.”" : null;
            return why == null;
        }

        /// <summary>Serum: açlık ve susuzluk toparlanır, sarhoşluk yarıya iner, akşamdan kalmalık geçer; kırk dakika sürer. Dönen: ücret.</summary>
        public int Examine()
        {
            Note("Nakit");
            Data.money -= ExamFee;
            Note("Muayene");
            Spent(ExamMinutes);
            NeedsNow();
            var n = Needs;
            n.food = Math.Max(n.food, 70);
            n.water = Math.Max(n.water, 85);
            n.drunk *= .5f;
            n.hangover = false;
            n.empty = 0;
            return ExamFee;
        }
    }
}
