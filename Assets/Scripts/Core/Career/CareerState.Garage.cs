using System;
using System.Collections.Generic;
using System.Text;

namespace Okey.Core.Career
{
    // Benzinlik ve sanayi: depo, boya, şerit, plaka ve neon.
    public sealed partial class CareerState
    {
        // ---------- Yakıt ----------

        public const int LitrePrice = 30;
        public const float LowFuel = 15;            // yüzde; altında uyarı verilir
        public const float ReserveSpeed = 6.5f;     // depo boşken yedekle gidilen hız (m/sn): yolda kalınmaz
        public const float FetchedFuel = 10;        // çırağın getirdiği motorda en az bu kadar yakıt olur

        public static float Fuel(RideData r) => 100 - r.burnt;
        public static bool Dry(RideData r) => r.burnt >= 100;

        /// <summary>Depoyu doldurmaya yeten yakıt, litre.</summary>
        public static float Missing(RideData r) => RideModels[r.model].Tank * r.burnt / 100;
        public static int FillPrice(RideData r) => r.burnt < 1 ? 0 : (int)Math.Ceiling(Missing(r) * LitrePrice);

        /// <summary>Depoyu doldurur; para yetmezse yettiği kadar. most: tabanca erken bırakılırsa akan litre. Dönen: alınan litre ve ödenen.</summary>
        public (float litres, int paid) Refuel(RideData r, float most = float.MaxValue)
        {
            if (Running && Litre == 0 && r.burnt >= 1)
            {
                float own = Math.Min(most, Missing(r));
                r.burnt = own >= Missing(r) ? 0 : Math.Max(0, r.burnt - own / RideModels[r.model].Tank * 100);
                return (own, 0);
            }
            int full = r.burnt < 1 ? 0 : (int)Math.Ceiling(Math.Min(most, Missing(r)) * LitrePrice);
            if (!Running || full <= 0 || Data.money <= 0) return (0, 0);
            int pay = (int)Math.Min(full, Data.money);
            float litres = pay == full ? Math.Min(most, Missing(r)) : pay / (float)LitrePrice;
            Note("Nakit");
            Data.money -= pay;
            Note("Yakıt");
            r.burnt = litres >= Missing(r) ? 0 : Math.Max(0, r.burnt - litres / RideModels[r.model].Tank * 100);
            return (litres, pay);
        }

        // ---------- Boya, şerit, neon, plaka ----------

        /// <summary>Sıra kayıt biçimidir: yenisi sona eklenir. Kayıtta 0 fabrika rengi, 1 listenin ilki.</summary>
        public static readonly (string Name, int Rgb)[] RidePaints =
        {
            ("Vişne", 0x8E1B2C), ("Ateş kırmızısı", 0xC8261C), ("Turuncu", 0xE0681A), ("Hardal", 0xD9A21E), ("Limon", 0xE6D43A), ("Fıstık", 0x7FB23A), ("Çam yeşili", 0x1E5A3A), ("Turkuaz", 0x1FA39A),
            ("Boğaz mavisi", 0x2470B8), ("Lacivert", 0x182A5C), ("Eflatun", 0x6E3A9A), ("Pembe", 0xD9578E), ("Krem", 0xEADFC6), ("İnci beyazı", 0xF4F3EE), ("Gümüş", 0xA9AFB5), ("Gece siyahı", 0x121316)
        };

        public static readonly (string Name, int Rgb)[] RideNeons =
        {
            ("Buz mavisi", 0x38C8FF), ("Mavi", 0x2A4CFF), ("Mor", 0x9A3CFF), ("Pembe", 0xFF3CB4), ("Kırmızı", 0xFF2A2A), ("Turuncu", 0xFF8A1E), ("Yeşil", 0x32FF6A), ("Beyaz", 0xF2F4FF)
        };

        public const int PlatePrice = 300, PlateLength = 9;

        static int Round50(double v) => Math.Max(50, (int)Math.Round(v / 50, MidpointRounding.AwayFromZero) * 50);
        public static int PaintPrice(int model) => Round50(RideModels[model].Worth * .06);
        public static int StripePrice(int model) => Round50(RideModels[model].Worth * .03);
        public static int NeonPrice(int model) => Round50(RideModels[model].Worth * .10);

        /// <summary>Plakanın düzgün hali: büyük harf, rakam ve tek boşluk. Boş ya da çok kısaysa null: fabrika plakası.</summary>
        public static string CleanPlate(string text)
        {
            var b = new StringBuilder();
            int marks = 0;
            foreach (char raw in text ?? "")
            {
                char c = raw == 'i' ? 'İ' : raw == 'ı' ? 'I' : char.ToUpperInvariant(raw);
                bool mark = c is >= 'A' and <= 'Z' or >= '0' and <= '9' || "ÇĞİÖŞÜ".IndexOf(c) >= 0;
                if (!mark && (c != ' ' || b.Length == 0 || b[^1] == ' ')) continue;
                if (b.Length == PlateLength) break;
                b.Append(c);
                if (mark) marks++;
            }
            string s = b.ToString().TrimEnd();
            return marks < 2 ? null : s;
        }

        public static string PlateOf(RideData r) => string.IsNullOrEmpty(r.plate) ? RideModels[r.model].Plate : r.plate; // kayıt null'ı boş yazar

        /// <summary>Seçilen görünüşün bedeli: yalnız değişen işler ödenir, neonu sökmek bedavadır.</summary>
        public static int WorkshopPrice(RideData r, RideLook to)
        {
            int sum = 0;
            if (to.Paint != r.paint) sum += PaintPrice(r.model);
            if (to.Stripe != r.stripe) sum += StripePrice(r.model);
            if (to.Neon != r.neon && to.Neon > 0) sum += NeonPrice(r.model);
            if (RideModels[r.model].Plated && (CleanPlate(to.Plate) ?? RideModels[r.model].Plate) != PlateOf(r)) sum += PlatePrice;
            return sum;
        }

        public bool Restyle(RideData r, RideLook to)
        {
            int price = WorkshopPrice(r, to);
            if (!Running || !Rides.Contains(r) || Data.money < price || to.Equals(new RideLook(r))) return false;
            if (price > 0)
            {
                Note("Nakit");
                Data.money -= price;
                Note("Araç süsleme");
            }
            (r.paint, r.stripe, r.neon) = (Pick(to.Paint, RidePaints.Length), Pick(to.Stripe, RidePaints.Length), Pick(to.Neon, RideNeons.Length));
            string plate = RideModels[r.model].Plated ? CleanPlate(to.Plate) : null;
            r.plate = plate == RideModels[r.model].Plate ? null : plate;
            return true;
        }

        static int Pick(int i, int count) => i < 0 || i > count ? 0 : i;
    }

    /// <summary>Bir aracın görünüşü: 0 fabrika rengi ya da neonsuz, yoksa listedeki sırası + 1.</summary>
    [Serializable]
    public struct RideLook : IEquatable<RideLook>
    {
        public int Paint, Stripe, Neon;
        public string Plate;

        public RideLook(RideData r) => (Paint, Stripe, Neon, Plate) = (r.paint, r.stripe, r.neon, r.plate);

        static int? Tone((string, int Rgb)[] list, int i) => i > 0 && i <= list.Length ? list[i - 1].Rgb : (int?)null;
        public int? PaintRgb => Tone(CareerState.RidePaints, Paint);
        public int? StripeRgb => Tone(CareerState.RidePaints, Stripe);
        public int? NeonRgb => Tone(CareerState.RideNeons, Neon);
        /// <summary>Arkadaştan gelen görünüş: bilinmeyen renk fabrika rengine, bozuk plaka fabrika plakasına döner.</summary>
        public RideLook Clean() => new RideLook { Paint = PaintRgb == null ? 0 : Paint, Stripe = StripeRgb == null ? 0 : Stripe, Neon = NeonRgb == null ? 0 : Neon, Plate = CareerState.CleanPlate(Plate) };

        public bool Equals(RideLook o) => Paint == o.Paint && Stripe == o.Stripe && Neon == o.Neon && (Plate ?? "") == (o.Plate ?? "");
        public override bool Equals(object o) => o is RideLook l && Equals(l);
        public override int GetHashCode() => (Paint, Stripe, Neon, Plate ?? "").GetHashCode();
    }
}
