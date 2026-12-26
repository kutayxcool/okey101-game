using System;

namespace Okey.Core.Career
{
    /// <summary>Otobüsle gidilen semtler; Cell (nezarethane) yalnız baskında yakalanınca görülür.</summary>
    public enum CareerPlace { Home, Beylerbeyi, RiskRich, Meydan, Fener, Cell }

    /// <summary>Oyun oynanan yerler. Alt kat Beylerbeyi'nin altındadır; Own oyuncunun kendi mekânıdır.</summary>
    public enum CareerVenue { Cicek, Beylerbeyi, Cellar, RiskRich, RiskVip, Own, Salon, Ev }

    // Semtler, çalışma saatleri ve yolculuk.
    public sealed partial class CareerState
    {
        public const int BusFare = 50, TaxiFare = 500;
        public const int NightStart = 24 * 60;          // bu saatten sonra otobüs yok
        public const int CasinoEntry = 100000;          // Risk - Rich'e ilk girişte cepte görülmesi gereken para

        public static readonly string[] PlaceNames = { "Bizim Sokak", "Beylerbeyi Kahvehanesi", "Risk - Rich", "Çınaraltı Meydanı", "Fener Burnu", "Nezarethane" };
        public static readonly string[] VenueNames =
            { "Çiçek Kıraathanesi", "Beylerbeyi Kahvehanesi", "Beylerbeyi'nin alt katı", "Risk - Rich", "Risk - Rich VIP", "Senin mekânın", "Bilardo Salonu", "Evin" };

        // Açılış ve kapanış, günün 08:00'inden sayılan dakikayla (24:00'ten sonra artmaya devam eder).
        static readonly (int open, int close)[] Hours =
            { (0, CloseMinute), (0, CloseMinute), (18 * 60, 28 * 60), (20 * 60, 29 * 60), (20 * 60, 29 * 60), (0, CloseMinute), (10 * 60, 26 * 60), (0, DayEnd + 1) };
        static readonly int[] MinStakes = { MinStake, MinStake, 250, 500, 5000, MinStake, MinStake, MinStake };

        static readonly int[][] Offered =
        {
            new[] { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.Tavla, RoomRules.BuyukZar, RoomRules.Barbut,
                RoomRules.Tombala, RoomRules.KizmaBirader, RoomRules.Blof },
            new[] { RoomRules.Satranc, RoomRules.Dama, RoomRules.Okey, RoomRules.Pisti, RoomRules.Tavla, RoomRules.BuyukZar, RoomRules.Barbut,
                RoomRules.Tombala, RoomRules.Blof, RoomRules.BilekGuresi, RoomRules.AmiralBatti },
            new[] { RoomRules.Blackjack, RoomRules.Poker, RoomRules.Roulette },
            new[] { RoomRules.Blackjack, RoomRules.Poker, RoomRules.Roulette },
            new[] { RoomRules.Blackjack, RoomRules.Poker, RoomRules.Roulette },
            new[] { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.Tavla, RoomRules.Satranc, RoomRules.Dama, RoomRules.BuyukZar, RoomRules.Barbut, RoomRules.Poker,
                RoomRules.Tombala, RoomRules.KizmaBirader, RoomRules.Blof, RoomRules.BilekGuresi, RoomRules.AmiralBatti },
            new[] { RoomRules.Bilardo, RoomRules.Dart },
            // Evde eğlencesine oynanır; bahis yalnız arkadaşlar arasında konur.
            new[] { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.Tavla, RoomRules.Satranc, RoomRules.Dama, RoomRules.BuyukZar, RoomRules.Barbut, RoomRules.Tombala,
                RoomRules.KizmaBirader, RoomRules.Blof, RoomRules.BilekGuresi, RoomRules.AmiralBatti,
                RoomRules.Bilardo, RoomRules.Dart, RoomRules.Poker, RoomRules.Blackjack, RoomRules.Roulette } // son beşi arka odanın kendi masalarında
        };

        /// <summary>Oyuncunun kendi masasında kurabildiği oyunlar. Poker yalnız gizli kattadır.</summary>
        public static readonly int[] OwnGames = { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.Tavla, RoomRules.Satranc, RoomRules.Dama, RoomRules.BuyukZar, RoomRules.Barbut,
            RoomRules.Tombala, RoomRules.KizmaBirader, RoomRules.Blof, RoomRules.BilekGuresi, RoomRules.AmiralBatti };

        public static bool Offers(CareerVenue venue, int game) => Array.IndexOf(Offered[(int)venue], game) >= 0;
        public CareerPlace Place => (CareerPlace)Math.Max(0, Math.Min(PlaceNames.Length - 1, Data.place));
        public int MinStakeAt(CareerVenue venue) => MinStakes[(int)venue];
        public bool Open => IsOpen(CareerVenue.Cicek);
        public static int ClosingAt(CareerVenue venue) => Hours[(int)venue].close;

        public bool IsOpen(CareerVenue venue)
        {
            var (open, close) = Hours[(int)venue];
            return Data.minute >= open && Data.minute < close && !(venue == CareerVenue.Cellar && CellarSealed);
        }

        static string Hour(int minute) => $"{minute / 60 % 24:00}:{minute % 60:00}";

        /// <summary>Açılış ve kapanış saati, "20:00 - 05:00" gibi.</summary>
        public static string HoursOf(CareerVenue venue) => $"{Hour(Math.Max(WakeMinute, Hours[(int)venue].open))} - {Hour(Hours[(int)venue].close)}";

        public string ClosedReason(CareerVenue venue)
        {
            var (open, close) = Hours[(int)venue];
            if (venue == CareerVenue.Cellar && CellarSealed) return "Polis alt katı bu gece mühürledi. Yarın akşam yine açılır.";
            return Data.minute < open ? $"{VenueNames[(int)venue]} {Hour(open)}'de açılır."
                : $"{VenueNames[(int)venue]} {Hour(close)}'den sonra yeni masa açmaz.";
        }

        // ---------- Giriş şartları ----------

        /// <summary>Alt kata inebilir mi? Ünü yeten bir kez girince kapı ona hep açıktır.</summary>
        public bool CanEnterCellar => Data.cellarSeen || Title >= CellarTitle;

        /// <summary>Risk - Rich'in kapısı: takım elbise her zaman, 100.000 yalnızca ilk girişte aranır (para alınmaz).</summary>
        public bool CanEnterCasino(out string reason)
        {
            reason = !WearsSuit ? "Takım elbisesiz içeri alınmıyorsun."
                : !Data.casinoSeen && Data.money < CasinoEntry ? $"İlk giriş için cebinde {CasinoEntry} görünmeli."
                : !IsOpen(CareerVenue.RiskRich) ? ClosedReason(CareerVenue.RiskRich) : null;
            return reason == null;
        }

        public bool EnterCasino()
        {
            if (!CanEnterCasino(out _)) return false;
            Data.casinoSeen = true;
            return true;
        }

        // ---------- Yolculuk ----------

        public bool BusRuns => Data.minute < NightStart;
        public bool OwnsCar => Owns(CareerGoods.Car);

        /// <summary>Ev ile Beylerbeyi 20, ev ile Risk - Rich 40, ikisinin arası 30 dakika; meydan eve 15, Beylerbeyi'ne 25, Risk - Rich'e 35. Araba ve taksi dörtte bir daha hızlı.</summary>
        public static int RideMinutes(CareerPlace from, CareerPlace to, bool fast)
        {
            if (from == to) return 0;
            bool Between(CareerPlace a, CareerPlace b) => from == a && to == b || from == b && to == a;
            // Fener Burnu sahil yolunun ucundadır: Risk - Rich'e yakın, mahalleye uzak.
            bool cape = from == CareerPlace.Fener || to == CareerPlace.Fener;
            int m = cape ? Between(CareerPlace.Fener, CareerPlace.RiskRich) ? 20 : Between(CareerPlace.Fener, CareerPlace.Home) ? 45 : 35
                : Between(CareerPlace.Meydan, CareerPlace.Home) ? 15 : Between(CareerPlace.Meydan, CareerPlace.Beylerbeyi) ? 25 : Between(CareerPlace.Meydan, CareerPlace.RiskRich) ? 35
                : from != CareerPlace.Home && to != CareerPlace.Home ? 30 : from == CareerPlace.RiskRich || to == CareerPlace.RiskRich ? 40 : 20;
            return fast ? m * 3 / 4 : m;
        }

        /// <summary>Ödenecek ücret. Araba bedava. Parası yetmeyen yolda kalmaz: şoför cepte ne varsa onu alır.</summary>
        public int RideFare => OwnsCar ? 0 : (int)Math.Min(Data.money, BusRuns ? BusPrice : NightTaxi);

        public bool Ride(CareerPlace to)
        {
            if (!Running || Seated || to == Place || InCell || to == CareerPlace.Cell) return false;
            int minutes = RideMinutes(Place, to, OwnsCar || !BusRuns);
            if (InRisk) EndRiskNight(); // kalan fiş veznede bozulur
            Note("Nakit");
            Data.money -= RideFare;
            Note("Yol parası");
            Do(Deed.Rides);
            Spent(minutes);
            Data.place = (int)to;
            return true;
        }
    }
}
