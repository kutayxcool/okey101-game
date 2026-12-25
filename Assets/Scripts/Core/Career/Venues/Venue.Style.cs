using System;

namespace Okey.Core.Career
{
    /// <summary>Kumarhanenin kendi takımı: logo, çiplerin renkleri ve kenar deseni, kart sırtı. Sayılar çizim listesinin sırasıdır.</summary>
    [Serializable]
    public sealed class HouseStyle
    {
        public bool made;                                  // en az bir kez basıldı
        public int badge = 1, ink, tones, edge, back, backTone;
        public int prints, gifts;                          // kaç kez basıldı; hatıra diye cepte giden çip

        public const int Badges = 12, Inks = 8, Tones = 8, Edges = 6, Backs = 6, BackTones = 8;

        public HouseStyle Copy() => (HouseStyle)MemberwiseClone();
        public bool Looks(HouseStyle o) => badge == o.badge && ink == o.ink && tones == o.tones && edge == o.edge && back == o.back && backTone == o.backTone;
        /// <summary>Bozuk ya da daha yeni sürümden kalan kayıt ilk seçeneğe döner.</summary>
        public void Mend()
        {
            static int In(int v, int n) => v >= 0 && v < n ? v : 0;
            badge = In(badge, Badges); ink = In(ink, Inks); tones = In(tones, Tones); edge = In(edge, Edges); back = In(back, Backs); backTone = In(backTone, BackTones);
        }
    }

    // Kendi çiplerin: takım basılır, salonun her masasında ve tabelada görünür. Adı çıkan salona gelen artar,
    // bazı misafirler cebinde bir çiple gider; o çip bozdurulmaz, parası kasada kalır.
    public sealed partial class Venue
    {
        public const long StylePrice = 20000, StyleReprint = 8000;
        public const float StyleDraw = 1.04f;
        static readonly int[] giftPrice = { 25, 50, 100, 250 };     // bahis boyuna göre hatıra çipin değeri

        public HouseStyle Look => D.house.look;
        public bool Branded => IsHouse && Look.made;
        public long PrintPrice => Look.made ? StyleReprint : StylePrice;
        float BrandDraw => Branded ? StyleDraw : 1;

        /// <summary>Seçilen takımı bastırır ve salona dağıtır.</summary>
        public bool PrintStyle(HouseStyle want, out string reason)
        {
            reason = !IsHouse ? "Kendi çipi yalnız kumarhanenin olur." : Look.made && Look.Looks(want) ? "Salonda zaten bu takım var." : null;
            if (reason != null || !Pay(PrintPrice, "Çip ve kart takımı", out reason)) return false;
            D.today.spent += PrintPrice;
            var next = want.Copy();
            next.Mend();
            next.made = true;
            next.prints = Look.prints + 1;
            next.gifts = Look.gifts;
            D.house.look = next;
            return true;
        }

        float giftTick;
        // Yaklaşık her on beş misafirden biri giderken bir çip saklar.
        void GiftStep()
        {
            if (!Branded) return;
            giftTick += H.guests / 95f / 15f;
            while (giftTick >= 1)
            {
                giftTick -= 1;
                Look.gifts++;
                TakeHouse(giftPrice[Math.Max(0, Math.Min(giftPrice.Length - 1, H.tier))], 0);
            }
        }
    }
}
