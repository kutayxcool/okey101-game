using System;

namespace Okey.Core.Career
{
    // Alt katın ve Risk - Rich'in kuralları: masa oturumu, makineler, tefeci ve polis baskını.
    public sealed partial class CareerState
    {
        // ---------- Masa oturumu ----------
        // Kumar masasında maç yoktur: oyuncu cebindekiyle oturur, istediği kadar el oynar, kalkınca hesap kapanır.

        public const int PaidSessions = 3;      // günde en çok bu kadar kârlı oturum ün getirir
        public const int RegularRounds = 3;     // müdavimle en az bu kadar el oynanmalı

        /// <summary>Şu an kumar masasında mı? Bahis yatırılmadan da oturuluyor olabilir.</summary>
        public bool AtCasino { get; private set; }
        public int SessionRounds { get; private set; }
        /// <summary>Bu oturumda tek elde masada duran en yüksek para.</summary>
        public int SessionPeak { get; private set; }
        long sessionStart;
        public long SessionNet => AtCasino ? Purse + InPlay - sessionStart : 0;

        /// <summary>Oturmak için gereken en az para: poker masasında yirmi büyük kör, diğerlerinde bir bahis.</summary>
        public int CasinoMinimum(int game, CareerVenue venue) => CasinoFloor(venue) * (game == RoomRules.Poker ? 4 : 1);

        /// <summary>Bir elin oyun saatinde kaç dakika sürdüğü.</summary>
        public static int RoundMinutes(int game) => game switch
        {
            RoomRules.Blackjack => 3,
            RoomRules.Roulette => 3,
            RoomRules.Poker => 5,
            _ => 0
        };

        public bool CanJoin(int game, CareerVenue venue, out string reason)
        {
            int min = CasinoMinimum(game, venue);
            reason = !Running ? "Kariyer bitti."
                : Seated || AtCasino ? "Zaten bir masadasın."
                : !Offers(venue, game) || !RoomRules.IsCasinoGame(game) ? "Bu oyun burada oynanmıyor."
                : !IsOpen(venue) ? ClosedReason(venue)
                : PurseAt(venue) < min ? $"Bu masaya en az {min} ile oturulur." : null;
            return reason == null;
        }

        /// <summary>Masanın kuralları: yirmibir ve rulette en az bahis, pokerde büyük körün beş katı masa sınırıdır.</summary>
        public RoomRules CasinoRules(int game, CareerVenue venue) => new RoomRules { Game = game, CasinoLimit = CasinoFloor(venue), PokerTournament = false, Assisted = true, Tells = Has(Skill.BluffReader) };

        public bool Join(int game, CareerVenue venue)
        {
            if (!CanJoin(game, venue, out _)) return false;
            AtCasino = true;
            Beans = venue == CareerVenue.Ev;
            beans = BeanBag;
            beansOut = 0;
            SessionRounds = SessionPeak = 0;
            sessionStart = Purse;
            return true;
        }

        /// <summary>
        /// Masadaki para: <paramref name="total"/> oyuncunun bütün parası, <paramref name="inPlay"/> bunun şu an bahiste
        /// duran kısmı. Uygulama o anda kapanırsa bahisteki para masada kalır.
        /// </summary>
        public void Track(long total, int inPlay)
        {
            if (!AtCasino) return;
            inPlay = (int)Math.Max(0, Math.Min(inPlay, total));
            InPlay = inPlay;
            Purse = Math.Max(0, total) - inPlay;
            SessionPeak = Math.Max(SessionPeak, inPlay);
        }

        /// <summary>Oyuncunun katıldığı bir el bitti; saat ilerler.</summary>
        public void RoundOver(int game)
        {
            if (!AtCasino) return;
            SessionRounds++;
            Spent(RoundMinutes(game));
        }

        /// <summary>
        /// Kumar masasından kalkar. Bahis masadayken kalkmak kaçmaktır: para masada kalır, ün düşer.
        /// </summary>
        /// <returns>Kazanılan ün.</returns>
        public int LeaveCasino(out long net, out bool fled)
        {
            net = 0;
            fled = false;
            if (!AtCasino) return 0;
            if (Beans)
            {
                // Fasulyeyle oynanan el: ne para ne ün; yarım bırakmanın da bedeli yok.
                net = SessionNet;
                Beans = AtCasino = false;
                return 0;
            }
            fled = Seated;
            if (fled)
            {
                Data.pendingStake = 0;
                AddFame(-FleePenalty);
            }
            net = Purse - sessionStart;
            CountNight(net);
            AtCasino = false;
            if (!InRisk) Note("Kumar masası");
            if (net == 0 && SessionRounds == 0) return 0;
            Data.games++;
            Data.lastStake = Math.Max(SessionPeak, Data.lastStake);
            if (net > 0) { Data.wins++; Data.won += net; BigTable(net, SessionPeak); }
            else Data.lost -= net;
            if (fled) Data.streak = 0;
            else if (net < 0) BreakStreak();
            if (fled || net <= 0 || Data.casinoToday >= PaidSessions) return 0;
            Data.casinoToday++;
            // Tek elde ne kadar koyduysa o kadar konuşulur; kazancından fazlası sayılmaz.
            return CountFame((int)Math.Min(SessionPeak, net), 1);
        }

        // Yüksek bahisle kazanmak: tek elde konan para, kazancından fazlası sayılmaz.
        void BigTable(long net, int peak)
        {
            Best(Deed.BigWin, net);
            Best(Deed.BoldWin, Math.Min(peak, net));
        }

        // ---------- Makineler ----------

        public static readonly int[] MachineBets = { 1, 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000 };

        /// <summary>Makineye para atar: bahis cepten çıkar, bir dakika geçer.</summary>
        public bool PayMachine(int bet, int minutes = 1)
        {
            if (!Running || Seated || AtCasino || bet <= 0 || bet > Purse) return false;
            Purse -= bet;
            standPeak = Math.Max(standPeak, bet);
            Spent(minutes);
            return true;
        }

        /// <summary>
        /// Makinenin ödediği, sent olarak. Dolara tamamlanmayan bozukluk (Data.coins) sonraki ödemelerle birleşir.
        /// Makineler ün kazandırmaz; kazanma oranına da yazılmaz.
        /// </summary>
        public void CollectMachine(int bet, long cents)
        {
            long all = Data.coins + Math.Max(0, cents), prize = all / 100;
            Data.coins = (int)(all % 100);
            Purse += prize;
            if (!InRisk) Note("Kumar makinesi");
            CountNight(prize - bet);
            Best(Deed.MachineWin, prize);
            if (prize > bet) Data.won += prize - bet;
            else Data.lost += bet - prize;
        }

        // ---------- Tefeci ----------

        public const int LoanDays = 3, LoanInterest = 25;
        static readonly int[] LoanCaps = { 10000, 10000, 10000, 20000, 40000 };

        public int LoanCap => LoanCaps[Title];
        public int Loan => Data.loan;
        /// <summary>Adamların kapıya gelmesine kalan gün.</summary>
        public int LoanDaysLeft => Data.loan == 0 ? 0 : Math.Max(0, Data.loanDay - Data.day);
        public static int WithInterest(int amount, int rate = LoanInterest) => (int)Math.Ceiling(amount * (100 + rate) / 100.0);

        public bool Borrow(int amount)
        {
            if (!Running || Data.loan > 0 || amount <= 0 || amount > LoanCap) return false;
            Note("Nakit");
            Data.money += amount;
            Note("Tefeci");
            Data.loan = WithInterest(amount, LoanRate);
            Data.loanDay = Data.day + LoanTerm;
            return true;
        }

        public int RepayLoan(long amount)
        {
            int paid = (int)Math.Max(0, Math.Min(Math.Min(amount, Data.money), Data.loan));
            Note("Nakit");
            Data.money -= paid;
            Data.loan -= paid;
            Note("Tefeciye ödeme");
            if (paid > 0 && Data.loan == 0) Do(Deed.DebtsCleared);
            return paid;
        }

        // Günü gelen borcu adamlar sabah kapıda alır. Kalanına yeniden faiz biner, ertesi sabah yine gelirler.
        int CollectLoan()
        {
            if (Data.loan == 0 || Data.day < Data.loanDay) return -1;
            int paid = RepayLoan(Data.loan);
            if (Data.loan > 0)
            {
                Data.loan = WithInterest(Data.loan, LoanRate);
                Data.loanDay = Data.day + 1;
            }
            return paid;
        }

        // ---------- Polis baskını ----------

        public const int RaidOdds = 4;                  // dört gecede bir
        public const int RaidFine = 30, RaidFineCap = 50000;
        const int Sealed = -1;

        /// <summary>Bu gece baskın yapıldı, alt kat sabaha kadar mühürlü.</summary>
        public bool CellarSealed => Data.raidDay == Data.day && Data.raidMinute == Sealed;
        public bool RaidDue => Data.raidDay == Data.day && Data.raidMinute > 0 && Data.minute >= Data.raidMinute && IsOpen(CareerVenue.Cellar);

        /// <summary>Alt kata girdi. O geceki baskın ilk girişte belirlenir; ilk ziyaret gecesi hiç baskın olmaz.</summary>
        public void EnterCellar(Random luck)
        {
            if (!CanEnterCellar) return;
            bool first = !Data.cellarSeen;
            Data.cellarSeen = true;
            if (Data.raidDay == Data.day) return;
            Data.raidDay = Data.day;
            Data.raidMinute = !first && luck.Next(RaidOdds) == 0 ? Math.Max((int)Data.minute + 20, 21 * 60) + luck.Next(150) : 0;
        }

        /// <summary>Baskın bitti. Yakalanan cebindekinin %30'unu (en çok 50.000) ceza öder; ün düşmez.</summary>
        public int RaidOver(bool caught)
        {
            Data.raidDay = Data.day;
            Data.raidMinute = Sealed;
            Do(caught ? Deed.RaidsCaught : Deed.RaidsEscaped);
            Cell.tip = false; // koğuşta alınan tüyo bir baskında işe yarar
            if (!caught) return 0;
            int fine = (int)Math.Min(RaidFineCap, Data.money * FinePercent / 100);
            Data.money -= fine;
            Data.lost += fine;
            Note("Baskın cezası");
            return fine;
        }
    }
}
