namespace Okey.Core.Career
{
    // Evde eğlencesine oyun: bahis konmaz, para ve ün değişmez. Kumar masalarında para yerine fasulye döner.
    // Hiçbiri kayda yazılmaz: uygulama yarıda kapanırsa kaybedilen bir şey yoktur.
    public sealed partial class CareerState
    {
        /// <summary>Kumar masasına oturan herkesin fasulyesi ve en küçük bahis.</summary>
        public const int BeanBag = 1000, BeanBet = 10;

        bool fun;
        long beans;
        int beansOut;       // masada duran fasulye

        /// <summary>Şu an bahissiz bir maçta mı?</summary>
        public bool Fun => fun;
        /// <summary>Kumar masasında fasulyeyle mi oynanıyor?</summary>
        public bool Beans { get; private set; }

        static bool ForFun(CareerVenue venue, int stake) => venue == CareerVenue.Ev && stake == 0;

        bool SitFree(int game, CareerVenue venue)
        {
            fun = true;
            seat = venue;
            Data.lastStake = 0;
            Data.pendingGame = game;
            Spent(TableMinutes(game));
            return true;
        }

        /// <summary>Bu elde masada duran para ya da fasulye.</summary>
        public int InPlay
        {
            get => Beans ? beansOut : Data.pendingStake;
            private set { if (Beans) beansOut = value; else Data.pendingStake = value; }
        }

        public int CasinoFloor(CareerVenue venue) => venue == CareerVenue.Ev ? BeanBet : MinStakeAt(venue);
        /// <summary>O mekânın masasına oturulan para: evde herkese aynı fasulye.</summary>
        public long PurseAt(CareerVenue venue) => venue == CareerVenue.Ev ? BeanBag : Purse;
    }
}
