using System;

namespace Okey.Core.Career
{
    public enum CareerPhase { Playing, Lost, Won }

    // Kayda yazılan düz veri (JsonUtility ile saklanır; alan adları kayıt biçimidir).
    [Serializable]
    public sealed class CareerData
    {
        public int version = 1;
        public int day;                                    // 0 = ilk pazartesi
        public float minute = CareerState.WakeMinute;      // gece yarısından beri dakika; 24:00'ten sonra artmaya devam eder
        public long money = CareerState.StartMoney;
        public int owed = CareerState.WeeklyDebt;          // bu haftanın kalan borcu
        public int paidWeeks;
        public int phase;
        public int pendingStake;                           // oturulan masada duran bahis
        public int games, wins;
        public long won, lost;
        public int lastStake;
        public bool introSeen;
    }

    // Bir sabahın dökümü: ekrandaki "yeni gün" kartı bunu gösterir.
    public readonly struct MorningReport
    {
        public readonly int Allowance;
        public readonly bool DebtDay;
        public readonly int Paid;        // bu sabah kapıda alınan
        public readonly long Missing;    // ödenemeyen kısım (oyun bitti)
        public readonly CareerPhase Phase;

        public MorningReport(int allowance, bool debtDay, int paid, long missing, CareerPhase phase)
        {
            Allowance = allowance;
            DebtDay = debtDay;
            Paid = paid;
            Missing = missing;
            Phase = phase;
        }
    }

    /// <summary>
    /// Kariyer modunun kuralları: 1.000 ile pazartesi sabahı başlanır, her sabah 1.000 gelir,
    /// her pazartesi sabahı 25.000 ödenir. Dört hafta ödeyen kazanır, bir kez ödeyemeyen kaybeder.
    /// </summary>
    public sealed class CareerState
    {
        public const int StartMoney = 1000, DailyMoney = 1000, WeeklyDebt = 25000, Weeks = 4, MinStake = 500;
        public const int WakeMinute = 8 * 60;      // sabah 08:00
        public const int CloseMinute = 26 * 60;    // kıraathane gece 02:00'de yeni masa açmaz
        public const int DayEnd = 32 * 60;         // uyumadan sabah 08:00 olursa gün kendiliğinden döner
        public static readonly string[] DayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

        public CareerData Data { get; }

        public CareerState(CareerData data = null)
        {
            Data = data ?? new CareerData();
            Data.day = Math.Max(0, Data.day);
            Data.money = Math.Max(0, Data.money);
            Data.owed = Math.Max(0, Math.Min(WeeklyDebt, Data.owed));
            Data.minute = Math.Max(WakeMinute, Math.Min(DayEnd, Data.minute));
        }

        public CareerPhase Phase => (CareerPhase)Data.phase;
        public long Money => Data.money;
        public int Owed => Data.owed;
        public int Week => Math.Min(Weeks, Data.day / 7 + 1);
        public string DayName => DayNames[Data.day % 7];
        /// <summary>Ödeme sabahına kalan gün: pazartesi 7, pazar 1.</summary>
        public int DaysLeft => 7 - Data.day % 7;
        public bool Seated => Data.pendingStake > 0;

        public string Clock
        {
            get
            {
                int m = (int)Data.minute % (24 * 60);
                return $"{m / 60:00}:{m % 60:00}";
            }
        }

        /// <summary>Oyunun kaç dakika sürdüğü (RoomRules oyun numarası). Kıraathanede oynanmayan oyun 0.</summary>
        public static int Duration(int game) => game switch
        {
            RoomRules.Okey => 120,
            RoomRules.Pisti => 75,
            RoomRules.Batak => 75,
            RoomRules.Tavla => 45,
            RoomRules.BuyukZar => 15,
            RoomRules.Barbut => 15,
            _ => 0
        };

        /// <summary>Kariyer masasının kuralları. Oyuncunun kayıtlı oda ayarlarına dokunmaz.</summary>
        public static RoomRules RulesFor(int game, int stake) => new RoomRules
        {
            Game = game, Stake = stake, Rounds = 3, Assisted = true, Penalties = true,
            PistiFour = true, PistiTarget = 101, BatakVariant = 0, BatakHands = 5, TurnSeconds = 0
        };

        public bool Open => Data.minute < CloseMinute;

        /// <summary>Bu bahisle masaya oturulabilir mi? Oturulamıyorsa sebebini söyler.</summary>
        public bool CanPlay(int game, int stake, out string reason)
        {
            reason = null;
            if (Phase != CareerPhase.Playing) reason = "Kariyer bitti.";
            else if (Seated) reason = "Zaten bir masadasın.";
            else if (Duration(game) == 0) reason = "Bu oyun kıraathanede oynanmıyor.";
            else if (!Open) reason = "Kıraathane kapanıyor, yeni masa açılmaz. Eve gidip uyu.";
            else if (Data.money < MinStake) reason = "Masaya en az 500 koymalısın. Sabahki parayı bekle.";
            else if (stake < MinStake) reason = "En az bahis 500.";
            else if (stake > Data.money) reason = "Cebinde o kadar para yok.";
            return reason == null;
        }

        /// <summary>
        /// Masaya oturur: bahis cepten çıkar, oyunun süresi saate eklenir. Oyun yarıda bırakılırsa
        /// (ya da uygulama kapanırsa) bahis geri gelmez.
        /// </summary>
        public bool Sit(int game, int stake)
        {
            if (!CanPlay(game, stake, out _)) return false;
            Data.money -= stake;
            Data.pendingStake = stake;
            Data.lastStake = stake;
            Data.minute = Math.Min(DayEnd, Data.minute + Duration(game));
            Data.games++;
            return true;
        }

        /// <summary>
        /// Maç bitti: <paramref name="net"/> bahis düşülmüş net sonuçtur (kazanç artı, kayıp eksi).
        /// Tavlada mars bir bahis daha götürebilir; cep sıfırın altına inmez.
        /// </summary>
        public void Finish(int net)
        {
            if (!Seated) return;
            Data.money = Math.Max(0, Data.money + Data.pendingStake + (long)net);
            Data.pendingStake = 0;
            if (net > 0) { Data.wins++; Data.won += net; }
            else Data.lost -= net;
        }

        /// <summary>Masadan maç bitmeden kalktı: bahis masada kalır.</summary>
        public void Forfeit()
        {
            if (!Seated) return;
            Data.lost += Data.pendingStake;
            Data.pendingStake = 0;
        }

        /// <summary>Oyun hiç başlayamadı (bağlantı hatası): bahis ve süre geri verilir.</summary>
        public void Refund(int game)
        {
            if (!Seated) return;
            Data.money += Data.pendingStake;
            Data.pendingStake = 0;
            Data.minute = Math.Max(WakeMinute, Data.minute - Duration(game));
            Data.games = Math.Max(0, Data.games - 1);
        }

        /// <summary>Bu haftanın borcundan öder; ödenen tutarı döndürür.</summary>
        public int Pay(long amount)
        {
            if (Phase != CareerPhase.Playing) return 0;
            int paid = (int)Math.Max(0, Math.Min(Math.Min(amount, Data.money), Data.owed));
            Data.money -= paid;
            Data.owed -= paid;
            return paid;
        }

        /// <summary>Dolaşırken geçen süre. Sabah olduysa true döner; çağıran Morning() ile günü döndürür.</summary>
        public bool Pass(float minutes)
        {
            if (Phase != CareerPhase.Playing || Seated) return false;
            Data.minute = Math.Min(DayEnd, Data.minute + Math.Max(0, minutes));
            return Data.minute >= DayEnd;
        }

        /// <summary>Yeni sabah: günlük para gelir, pazartesiyse borç kapıda tahsil edilir.</summary>
        public MorningReport Morning()
        {
            if (Phase != CareerPhase.Playing) return new MorningReport(0, false, 0, 0, Phase);
            Forfeit();
            Data.day++;
            Data.minute = WakeMinute;
            Data.money += DailyMoney;
            if (Data.day % 7 != 0) return new MorningReport(DailyMoney, false, 0, 0, Phase);

            int paid = Pay(Data.owed);
            if (Data.owed > 0)
            {
                Data.phase = (int)CareerPhase.Lost;
                return new MorningReport(DailyMoney, true, paid, Data.owed, Phase);
            }
            Data.paidWeeks++;
            if (Data.paidWeeks >= Weeks) Data.phase = (int)CareerPhase.Won;
            else Data.owed = WeeklyDebt;
            return new MorningReport(DailyMoney, true, paid, 0, Phase);
        }
    }
}
