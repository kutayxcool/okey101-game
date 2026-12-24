using System;
using System.Collections.Generic;

namespace Okey.Core.Mobile
{
    // Kayda yazılan düz veri (JsonUtility; alan adları kayıt biçimidir).
    [Serializable]
    public sealed class BigWin
    {
        public string who;
        public int game, factor;                           // factor: yüzde bir kat
        public long prize;
        public bool mine;
    }

    [Serializable]
    public sealed class WalletData
    {
        public long balance;                               // uygulamadaki para
        public int cents, dayCents;                        // dolara tamamlanmayan sentler (0-99): bakiyede ve günün netinde
        public long bonus, bonusLeft;                      // kilitli hoş geldin bonusu ve açılması için oynanacak tutar
        public bool welcomed;
        public long wagered, won, deposited, withdrawn;
        public int rounds;
        public int day = -1;                               // son görülen gün
        public long dayNet;                                // o günün net sonucu
        public long cashback;                              // alınmayı bekleyen kayıp iadesi
        public int wheelDay = -1;                          // çarkın son çevrildiği gün
        public long best;                                  // en büyük tek kazanç
        public int bestGame, bestFactor;
        public int[] plays = new int[MobileWallet.Games];
        public int[] bets = new int[MobileWallet.Games];   // oyunun son bahsi
        public List<BigWin> mine = new List<BigWin>();
        public ClubData club = new ClubData();             // görevler, turnuva, tekrarlar, son oynananlar
    }

    /// <summary>
    /// Mobil kumar uygulamasının hesabı. Kariyerde para bankadan yatırılır ve geri çekilir; ana menüde purse verilir,
    /// oyunlar doğrudan oyuncunun kasasıyla oynanır. Bir dolarlık bahsin küsuratı kaybolmasın diye turların bedeli ve
    /// kazancı sent olarak işlenir; yatırma, çekme, ödüller ve sayaçlar tam dolardır.
    /// </summary>
    public sealed partial class MobileWallet
    {
        public const int Games = 58;
        public const int WelcomeCap = 5000, WelcomeTurnover = 20, MinDeposit = 1;
        public static readonly string[] Levels = { "Bronz", "Gümüş", "Altın", "Platin", "Elmas" };
        public static readonly long[] LevelAt = { 0, 250000, 1000000, 5000000, 25000000 };
        public static readonly int[] CashbackRate = { 2, 4, 6, 8, 10 };    // dünkü net kaybın yüzdesi
        public static readonly int[] WheelBoost = { 100, 150, 200, 300, 500 }; // bedava çarkın yüzde çarpanı
        public static readonly int[] WheelPrizes = { 100, 250, 150, 500, 100, 1000, 200, 5000 };
        static readonly Odds wheelOdds = new Odds(26, 16, 20, 8, 14, 3.5, 12, .5);

        public readonly WalletData Data;
        readonly Func<long> read;
        readonly Action<long> add;

        public MobileWallet(WalletData data, Func<long> read = null, Action<long> add = null)
        {
            Data = data;
            this.read = read;
            this.add = add;
            Fit(ref Data.plays);
            Fit(ref Data.bets);
            Data.mine ??= new List<BigWin>();
            Data.club ??= new ClubData();
            Settle(0);                                     // geçen sefer seçim yapılmadan kapanan tur
        }

        static void Fit(ref int[] a)
        {
            if (a != null && a.Length == Games) return;
            var b = new int[Games];
            if (a != null) Array.Copy(a, b, Math.Min(a.Length, Games));
            a = b;
        }

        /// <summary>Kasayla doğrudan oynanır; yatırma, çekme yoktur.</summary>
        public bool Direct => read != null;
        public long Balance => Direct ? read() : Data.balance;
        /// <summary>Oynanabilir paranın tamamı, sent olarak.</summary>
        public long Cents => Balance * 100 + Data.cents;

        void Move(long cents)
        {
            long whole = Carry(ref Data.cents, cents);
            if (whole == 0) return;
            if (Direct) add(whole);
            else Data.balance = Math.Max(0, Data.balance + whole);
        }

        // Senti küsurata ekler, taşan ya da eksilen tam doları verir.
        static long Carry(ref int rest, long cents)
        {
            long all = rest + cents, whole = all >= 0 ? all / 100 : (all - 99) / 100;
            rest = (int)(all - whole * 100);
            return whole;
        }

        public int Level
        {
            get
            {
                int l = LevelAt.Length - 1;
                while (Data.wagered < LevelAt[l]) l--;
                return l;
            }
        }
        /// <summary>Sıradaki seviyeye kalan oynama tutarı; en üstteyse 0.</summary>
        public long ToNextLevel => Level == LevelAt.Length - 1 ? 0 : LevelAt[Level + 1] - Data.wagered;

        /// <summary>Bankadan gelen para. İlk yatırışta aynı tutarda (en çok 5.000) kilitli bonus verilir.</summary>
        public long Deposit(long amount)
        {
            if (Direct || amount <= 0) return 0;
            Data.balance += amount;
            Data.deposited += amount;
            if (Data.welcomed) return 0;
            Data.welcomed = true;
            Data.bonus = Math.Min(WelcomeCap, amount);
            Data.bonusLeft = Data.bonus * WelcomeTurnover;
            return Data.bonus;
        }

        public long Withdraw(long amount)
        {
            if (Direct) return 0;
            amount = Math.Max(0, Math.Min(amount, Data.balance));
            Data.balance -= amount;
            Data.withdrawn += amount;
            return amount;
        }

        /// <summary>Bu tur bonusu açtıysa hesaba geçen tutar.</summary>
        public long Unlocked { get; private set; }

        /// <summary>Turun bedelini (sent) hesaptan alır. Para yetmiyorsa hiçbir şey olmaz.</summary>
        public bool Bet(int game, long cents, int stake)
        {
            Unlocked = 0;
            if (cents <= 0 || cents > Cents) return false;
            long cost = cents / 100;
            Move(-cents);
            Data.wagered += cost;
            Data.dayNet += Carry(ref Data.dayCents, -cents);
            Data.rounds++;
            Data.plays[game]++;
            Data.bets[game] = stake;
            ClubBet(game);
            if (Data.bonus > 0 && (Data.bonusLeft -= cost) <= 0)
            {
                Unlocked = Data.bonus;
                Move(Unlocked * 100);
                Data.bonus = Data.bonusLeft = 0;
            }
            return true;
        }

        /// <summary>Turun kazancını (sent) yatırır. factor: ana bahsin yüzde bir katı.</summary>
        public void Win(int game, long cents, int factor)
        {
            if (cents <= 0) return;
            ClubWin(factor);
            long prize = cents / 100;
            Move(cents);
            Data.won += prize;
            Data.dayNet += Carry(ref Data.dayCents, cents);
            if (prize > Data.best) { Data.best = prize; Data.bestGame = game; Data.bestFactor = factor; }
            if (factor < 5000 && prize < 100000) return;
            Data.mine.Insert(0, new BigWin { who = "Sen", game = game, factor = factor, prize = prize, mine = true });
            if (Data.mine.Count > 12) Data.mine.RemoveAt(12);
        }

        public const int DoubleSteps = 5;
        /// <summary>Kupa ve karo kırmızıdır (kart sırası: maça, kupa, karo, sinek).</summary>
        public static bool Red(int card) => card / 13 is 1 or 2;

        /// <summary>
        /// İkiye katlama: son kazanç (sent) kapalı kartın rengine konur; bilen iki katını alır, bilemeyen kazancı kaybeder.
        /// card: açılan kart, 0-51. Para yetmiyorsa -1. Oynanan tutara sayılmaz.
        /// </summary>
        public bool Double(long cents, bool red, Luck luck, out int card)
        {
            card = -1;
            if (cents <= 0 || cents > Cents) return false;
            card = luck.Next(52);
            bool won = Red(card) == red;
            Move(won ? cents : -cents);
            Data.dayNet += Carry(ref Data.dayCents, won ? cents : -cents);
            if (won) Data.won += cents / 100;
            return won;
        }

        /// <summary>Henüz sonucu belli olmayan tur bozuldu (uygulama kapandı): bahis (sent) geri verilir.</summary>
        public void Undo(int game, long cents)
        {
            Move(cents);
            Data.wagered = Math.Max(0, Data.wagered - cents / 100);
            Data.dayNet += Carry(ref Data.dayCents, cents);
        }

        /// <summary>Yeni gün: dünkü net kaybın seviyeye göre bir kısmı iade olarak bekler.</summary>
        public long NewDay(int day)
        {
            ClubDay(day);
            if (Data.day == day) return 0;
            long back = Data.day >= 0 && Data.dayNet < 0 ? -Data.dayNet * CashbackRate[Level] / 100 : 0;
            Data.cashback += back;
            Data.day = day;
            Data.dayNet = Data.dayCents = 0;
            return back;
        }

        public long TakeCashback()
        {
            long back = Data.cashback;
            Data.cashback = 0;
            if (back > 0) Move(back * 100);
            return back;
        }

        public bool WheelReady => Data.wheelDay != Data.day;

        /// <summary>Günlük bedava çark. Durduğu dilimi verir, ödülü hesaba yatırır.</summary>
        public int SpinWheel(Luck luck, out long prize)
        {
            prize = 0;
            if (!WheelReady) return -1;
            Data.wheelDay = Data.day;
            int slot = wheelOdds.Pick(luck);
            prize = WheelPrize(slot);
            Move(prize * 100);
            return slot;
        }

        public long WheelPrize(int slot) => WheelPrizes[slot] * (long)WheelBoost[Level] / 100;

        // ---------- Büyük kazananlar ----------

        static readonly string[] names = { "bozkurt55", "çaycı_hüseyin", "mavi.vosvos", "karadenizli61", "şansınkızı", "nane.limon", "abi_06", "simitsarayı", "gececi",
            "çeyrekaltın", "hamsi.tava", "kaptan_35", "dolmuşçu", "efsane.nuri", "pamukşeker", "ustabaşı", "kestaneci", "yedi.yıldız", "fırtına", "tavlacı42" };

        /// <summary>O günün listesi: oyunun kurgu oyuncuları ve oyuncunun kendi büyük kazançları, büyükten küçüğe.</summary>
        public List<BigWin> Winners(int count)
        {
            var luck = new Luck((ulong)(Data.day + 17) * 7919);
            var list = new List<BigWin>();
            for (int i = 0; i < count; i++)
            {
                int game = luck.Next(Games), bet = 100 * (1 + luck.Next(20));
                int factor = (int)(5000 * Math.Pow(1 - luck.Unit() * .97, -1.1));
                if (SlotLibrary.Has(game)) factor = (int)Math.Min(factor, SlotLibrary.Get(game).MaxWin * 100L);
                string who = names[luck.Next(names.Length)];
                list.Add(new BigWin { who = who.Substring(0, 3) + "***" + who.Substring(who.Length - 2), game = game, factor = factor, prize = (long)bet * factor / 100 });
            }
            list.AddRange(Data.mine);
            list.Sort((a, b) => b.prize.CompareTo(a.prize));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }
    }
}
