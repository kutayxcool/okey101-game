using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Free: dört ödeme yapıldı, oyuncu borçsuz devam ediyor.
    public enum CareerPhase { Playing, Lost, Won, Free }

    // Kayda yazılan düz veri (JsonUtility ile saklanır; alan adları kayıt biçimidir).
    [Serializable]
    public sealed class CareerData
    {
        public int version = 1;
        public int day;                                    // 0 = ilk pazartesi
        public List<RideData> rides = new List<RideData>(); // motorlar, nereye bırakıldılarsa orada
        public float minute = CareerState.WakeMinute;      // gece yarısından beri dakika; 24:00'ten sonra artmaya devam eder
        public long money = CareerState.StartMoney;
        public int owed = CareerState.WeeklyDebt;          // bu haftanın kalan borcu
        public int paidWeeks;
        public int phase;
        public int pendingStake;                           // oturulan masada duran bahis
        public int games, wins;
        public long won, lost;
        public int coins;                                  // makinelerden kalan, dolara tamamlanmamış sentler (0-99)
        public bool cheated;                               // hile kullanıldı: puan en iyi puana yazılmaz
        public int lastStake;
        public bool introSeen;

        // Kariyer genişlemesi. Eski kayıtlarda bu alanlar yoktur ve başlangıç değerleriyle açılır.
        public int level;                                  // 0 normal, 1 zor (borç her hafta büyür)
        public int fame, streak, bestStreak;
        public int diceToday;                              // bugün oynanan zar maçı
        public int place;                                  // CareerPlace: oyuncunun bulunduğu semt
        public bool cellarSeen, casinoSeen;                // gizli alt kata ve Risk - Rich'e bir kez girildi
        public List<int> goods = new List<int>();          // satın alınan eşyalar (CareerGoods.All sırası)
        public int[] beaten = new int[CareerRegulars.Count];   // müdavim başına galibiyet
        public int[] rematch = new int[CareerRegulars.Count];  // rövanş günü + 1 (0: yok)
        public int[] rematchStake = new int[CareerRegulars.Count];
        public int quest, questTarget, questStep, questDay = -1; // Cemal Dayı'nın bugünkü işi
        public int questsDone, bestScore;
        public int finaleDay;                      // büyük finalin kutlandığı gün (1 tabanlı, 0: olmadı)
        public int casinoToday;                            // bugün ün getiren kumar masası oturumu
        public int loan, loanDay;                          // tefeciye borç (faiziyle) ve adamların geleceği gün
        public int raidDay = -1, raidMinute;               // alt katın o geceki baskını (0: yok, -1: yapıldı, mühürlü)
        public long chips, riskNight;                      // Risk - Rich'te eldeki fiş ve bu geceki net kazanç
        public int suitNight, treats;                      // kiralık takımın gecesi (gün + 1), bu gece yapılan ikram
        public int petDay;                                 // kedi ya da köpeğin son sevildiği gün + 1
        public bool vip;                                   // VIP odaya davetli
        public int jackpot;                                // kulenin ikramiyesi ve son sayıldığı an (toplam dakika)
        public float jackpotAt;
        public PhoneData phone;                            // telefon, banka ve mobil kumar (eski kayıtta yok)
        public List<VenueData> venues = new List<VenueData>(); // oyuncunun kendi mekânları
        public DecorData home;                             // evin döşemesi
        public int skills, topTitle;                       // öğrenilen yetenekler (bit) ve ulaşılan en yüksek unvan
        public int pendingGame = -1, coolDay;              // oturulan masanın oyunu; Soğukkanlı'nın son kullanıldığı gün + 1
        public List<int> badges = new List<int>();         // kazanılan başarımlar (CareerBadges.All sırası)
        public long[] deeds;                               // başarımların sayaçları (Deed sırası)
        public int[] gameWins;                             // oyun başına galibiyet (RoomRules oyun numarası)
        public MarketData market;                          // borsa
        public StoryData story;                            // Cemal Dayı'nın hikâyesi
        public NeighbourData door;                         // komşular
        public CellData cell;                              // nezarethane geceleri
        public PoliceData police;                          // trafik cezaları ve kaçışlar
        public JobsData jobs;                              // paket servis, taksicilik ve balıkçılık
        public EstateData estate;                          // evler ve satılık işyerleri
        public RaceData race;                              // sokak yarışları
        public BazaarData bazaar;
        public HillData hill;
        public StreetData street;
        public CraftData craft;
        public ContrabandData contraband;                 // kaçak mal ve kayıt dışı para
        public PearlData pearl;                           // Siyah İnci'nin şehre yayılması
        public FightData fight;                           // kavga aletleri ve son pusu
        public BikerData bikers;                          // motorcuların son uğrayışı
        public BuyerData buyers = new BuyerData();
        public QuarterData quarters = new QuarterData();
        public int stones;                                 // bulunan kayıp okey taşları, bit bit
        public TitleData city;                             // şehir şampiyonası
        public RivalData rival;                            // mahalledeki rakip patron
        public TvData tv;                                  // televizyon: son kanal ve bilgi yarışması
        public int graceDay;                               // ortak mahalleye hafta ortasında gelenin atladığı ödeme sabahı
        public int split;                                  // ortak mahallede el emeği kazancının bölüşülmesi, SplitNames sırasıyla
        public long splitPot;                              // arkadaşlara daha bölüştürülmemiş kazanç
        public string world = "";                        // ortak dünyanın kimliği; boş: arkadaşlara hiç açılmadı
        public long kasa;                                  // ortak dünyada bankadaki ortak hesap ve son hareketleri
        public List<KasaLine> kasaBook = new List<KasaLine>();
        public int worldDay, incomeDay;                    // ortak işlerin ve kendi harçlığımızın işlendiği son gün
        [NonSerialized] public List<LiveData> live;        // dükkânların içi, o an
        public long escrow;                                // cevap bekleyen ortaklık teklifi için ayrılan para
        public int[] faced, tamed;                         // seviyeli rakiplerle bugün oynanan ve kazanılan maçlar (Challengers sırası)
        public OpenData open;                              // hafta sonu turnuvası
        public NeedsData needs;                            // açlık, susuzluk, sarhoşluk, çanta ve siparişler
    }

    // Bir sabahın dökümü: ekrandaki "yeni gün" kartı bunu gösterir.
    public readonly struct MorningReport
    {
        public readonly int Allowance;
        public readonly bool DebtDay;
        public readonly int Paid;        // bu sabah kapıda alınan
        public readonly long Missing;    // ödenemeyen kısım (oyun bitti)
        public readonly CareerPhase Phase;
        public readonly IReadOnlyList<int> Seized; // hacze giden eşyalar (CareerGoods.All sırası)
        public readonly int Fame;                  // evin getirdiği günlük ün
        public readonly int LoanPaid;              // tefecinin adamlarının kapıda aldığı (-1: gelmediler)
        public readonly IReadOnlyList<string> Taken; // mekândan ve evin döşemesinden hacze giden eşya

        public MorningReport(int allowance, bool debtDay, int paid, long missing, CareerPhase phase,
            IReadOnlyList<int> seized = null, int fame = 0, int loanPaid = -1, IReadOnlyList<string> taken = null)
        {
            Taken = taken ?? Array.Empty<string>();
            LoanPaid = loanPaid;
            Seized = seized ?? Array.Empty<int>();
            Fame = fame;
            Allowance = allowance;
            DebtDay = debtDay;
            Paid = paid;
            Missing = missing;
            Phase = phase;
        }
    }

    /// <summary>
    /// Kariyer modunun kuralları: 1.000 ile pazartesi sabahı başlanır, her sabah 1.000 gelir,
    /// her pazartesi sabahı 25.000 ödenir. Dört hafta ödeyen kazanır ve isterse borçsuz sürdürür. Para yetmezse
    /// önce evdeki eşyalara haciz gelir; o da yetmezse kariyer biter.
    /// Ün ve bahis sınırları CareerState.Fame.cs, semtler ve yolculuk CareerState.Places.cs, kumar masaları,
    /// tefeci ve baskın CareerState.Casino.cs,
    /// başarımlar, yetenekler ve borsa CareerState.Badges.cs, .Skills.cs ve .Market.cs içindedir.
    /// </summary>
    public sealed partial class CareerState
    {
        public const int StartMoney = 1000, DailyMoney = 1000, WeeklyDebt = 25000, Weeks = 4, MinStake = 100, MaxStake = 100000, EarlyDays = 3;
        public static readonly int[] HardDebts = { 25000, 40000, 60000, 100000 };
        public const int WakeMinute = 8 * 60;      // sabah 08:00
        public const int RestedMinute = 7 * 60;    // sağlam yatakta uyuyan bir saat erken kalkar
        public const int CloseMinute = 26 * 60;    // kıraathane gece 02:00'de yeni masa açmaz
        public const int DayEnd = 32 * 60;         // uyumadan sabah 08:00 olursa gün kendiliğinden döner
        public static readonly string[] DayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

        public CareerData Data { get; }

        public CareerState(CareerData data = null)
        {
            Data = data ?? new CareerData();
            Data.day = Math.Max(0, Data.day);
            Data.money = Math.Max(0, Data.money);
            Data.owed = Math.Max(0, Math.Min(DebtFor(Week), Data.owed));
            Data.goods ??= new List<int>();
            CareerRegulars.Fit(ref Data.beaten);
            CareerRegulars.Fit(ref Data.rematch);
            CareerRegulars.Fit(ref Data.rematchStake);
            Data.minute = Math.Max(RestedMinute, Math.Min(DayEnd, Data.minute));
            OpenPhone();
            OpenBadges();
            OpenMarket();
        }

        /// <summary>Yeni kariyer. Zor oynayışta haftalık borç her hafta büyür.</summary>
        public static CareerState New(int level)
        {
            var s = new CareerState(new CareerData { level = Math.Max(0, Math.Min(1, level)) });
            s.Data.owed = s.DebtFor(1);
            return s;
        }

        public bool Hard => Data.level > 0;
        public int DebtFor(int week) => Hard ? HardDebts[Math.Max(1, Math.Min(Weeks, week)) - 1] : WeeklyDebt;

        public CareerPhase Phase => (CareerPhase)Data.phase;
        /// <summary>Gün dönüyor, masaya oturulabiliyor: borçlu kariyer ya da borçsuz devam.</summary>
        public bool Running => Phase is CareerPhase.Playing or CareerPhase.Free;
        public bool Free => Phase == CareerPhase.Free;
        public long Money => Data.money;
        public int Owed => Data.owed;
        public int Week => Math.Min(Weeks, Data.day / 7 + 1);
        public string DayName => DayNames[Data.day % 7];
        /// <summary>Ödeme sabahına kalan gün: pazartesi 7, pazar 1.</summary>
        public int DaysLeft => 7 - Data.day % 7 + (Graced ? 7 : 0);
        public bool Seated => Data.pendingStake > 0 || fun;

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
            RoomRules.Satranc => 40,
            RoomRules.Dama => 30,
            RoomRules.Dart => 20,
            RoomRules.Bilardo => 30,
            RoomRules.Tombala => 40,
            RoomRules.KizmaBirader => 40,
            RoomRules.Blof => 30,
            RoomRules.BilekGuresi => 15,
            RoomRules.AmiralBatti => 30,
            _ => 0
        };

        /// <summary>Kariyer masasının kuralları. Oyuncunun kayıtlı oda ayarlarına dokunmaz.</summary>
        public static RoomRules RulesFor(int game, int stake, int skill = -1, int variant = 0) => new RoomRules
        {
            Game = game, Stake = stake, Skill = skill, Rounds = 3, Assisted = true, Penalties = true,
            PistiFour = true, PistiTarget = 101, BatakVariant = 0, BatakHands = 5, TurnSeconds = 0,
            DartPlayers = 2, DartLegs = 1, DartStart = variant == 1 ? 501 : 301, PoolVariant = variant
        };

        public static readonly string[] SkillNames = { "Yeni öğreniyor", "Acemi", "Orta", "İyi", "Usta", "Çok usta" };

        /// <summary>Satranç, dama, dart, bilardo, bilek güreşi ve Amiral Battı rakibinin gücü: boş masaya her gün başka biri oturur, müdavim rövanşa çalışıp gelir.</summary>
        public int OpponentSkill(int game, int regular, bool asRematch) =>
            !RoomRules.HasSkill(game) ? -1 : facing >= 0 ? Challengers.Skills[facing % Challengers.Levels] : regular >= 0 ? asRematch ? 4 : 3 : (Data.day * 5 + 1) % 3;

        /// <summary>Bu bahisle masaya oturulabilir mi? Oturulamıyorsa sebebini söyler.</summary>
        /// <param name="floor">Kişinin kendi bahsi mekânın en küçüğünden düşükse o geçer (seviyeli rakipler).</param>
        public bool CanPlay(int game, int stake, out string reason, CareerVenue venue = CareerVenue.Cicek, int floor = int.MaxValue)
        {
            reason = null;
            int min = Math.Min(floor, MinStakeAt(venue)), cap = StakeCap(game);
            if (!Running) reason = "Kariyer bitti.";
            else if (Seated) reason = "Zaten bir masadasın.";
            else if (!Offers(venue, game)) reason = "Bu oyun burada oynanmıyor.";
            else if (!IsOpen(venue)) reason = ClosedReason(venue);
            else if (ForFun(venue, stake)) return true;
            else if (IsDice(game) && DiceLeft == 0) reason = $"Bugünlük zar hakkın bitti (günde {DiceLimit} maç). Yarın gel.";
            else if (Data.money < min) reason = $"Masaya en az {min} koymalısın. Sabahki parayı bekle.";
            else if (stake < min) reason = $"En az bahis {min}.";
            else if (stake > Data.money) reason = "Cebinde o kadar para yok.";
            else if (stake > cap) reason = IsDice(game) ? $"Zar masasında en çok {cap} oynanır. Ünün arttıkça sınır yükselir." : $"En çok bahis {cap}.";
            return reason == null;
        }

        /// <summary>
        /// Masaya oturur: bahis cepten çıkar, oyunun süresi saate eklenir. Oyun yarıda bırakılırsa
        /// (ya da uygulama kapanırsa) bahis geri gelmez.
        /// </summary>
        public bool Sit(int game, int stake, CareerVenue venue = CareerVenue.Cicek, int floor = int.MaxValue)
        {
            if (!CanPlay(game, stake, out _, venue, floor)) return false;
            if (ForFun(venue, stake)) return SitFree(game, venue);
            Data.money -= stake;
            Data.pendingStake = stake;
            Data.lastStake = stake;
            seat = venue;
            SeatNight(game);
            Spent(TableMinutes(game));
            Data.pendingGame = game;
            Data.games++;
            if (IsDice(game)) Data.diceToday++;
            return true;
        }

        /// <summary>
        /// Maç bitti: <paramref name="net"/> bahis düşülmüş net sonuçtur (kazanç artı, kayıp eksi).
        /// Tavlada mars bir bahis daha götürebilir; cep sıfırın altına inmez.
        /// </summary>
        /// <returns>Kazanılan ün.</returns>
        public int Finish(int net)
        {
            if (!Seated) return 0;
            if (fun) { fun = false; return 0; }
            int stake = Data.pendingStake;
            if (Bouting != Bout.None)
            {
                int famed = Data.fame;
                EndBout(net, false);
                return Data.fame - famed;
            }
            if (CupSeat != null)
            {
                // Turnuva maçında bahis yoktur; ortaya konan geri döner, sonuç tabloya yazılır.
                Data.money += stake;
                Data.pendingStake = 0;
                CupOver(net > 0);
                return 0;
            }
            Data.money = Math.Max(0, Data.money + stake + (long)net);
            Data.pendingStake = 0;
            int first = FaceOver(net > 0);
            if (net > 0)
            {
                Data.wins++;
                Data.won += net;
                CountGame();
                if (Data.pendingGame == RoomRules.Okey && seat == CareerVenue.Cicek) StoryHit(StoryStep.LastHand);
                Best(Deed.BoldWin, stake);
                Best(Deed.BigWin, net);
            }
            else Data.lost -= net;
            PayNight(stake, net);
            Note(net > 0 ? "Masa kazancı" : net < 0 ? "Masa kaybı" : "Masa");
            return first + CountFame(stake, net);
        }

        CareerVenue seat;                  // oturulan masanın yeri (yarım kalan maç zaten kaybedilir, kayda yazılmaz)

        void CountGame() { if ((uint)Data.pendingGame < Data.gameWins.Length) Data.gameWins[Data.pendingGame]++; }

        /// <summary>Masadan maç bitmeden kalktı: bahis masada kalır, ün düşer.</summary>
        public void Forfeit()
        {
            if (!Seated) return;
            if (fun) { fun = false; return; }
            if (Bouting != Bout.None) { EndBout(-Data.pendingStake, true); return; }
            if (CupSeat != null)
            {
                Data.money += Data.pendingStake;
                Data.pendingStake = 0;
                CupOver(false);
                return;
            }
            FaceOver(false);
            Data.lost += Data.pendingStake;
            Data.pendingStake = 0;
            Note("Yarım kalan masa");
            Data.streak = 0;
            AddFame(-FleePenalty);
        }

        /// <summary>Oyun hiç başlayamadı (bağlantı hatası): bahis ve süre geri verilir.</summary>
        public void Refund(int game)
        {
            if (!Seated) return;
            if (fun) { fun = false; Unspent(TableMinutes(game)); return; }
            if (Bouting != Bout.None) { UndoBout(); return; }
            Unface();
            int took = CupSeat != null ? CupMinutes(game) : TableMinutes(game);
            CupSeat?.CupSit(false);
            CupSeat = null;
            Data.money += Data.pendingStake;
            Data.pendingStake = 0;
            Unspent(took);
            Data.games = Math.Max(0, Data.games - 1);
            if (IsDice(game)) Data.diceToday = Math.Max(0, Data.diceToday - 1);
        }

        /// <summary>Bu haftanın borcundan öder; ödenen tutarı döndürür.</summary>
        public int Pay(long amount)
        {
            int paid = PayDebt(amount);
            if (paid > 0 && Data.owed == 0 && DaysLeft >= EarlyDays) Do(Deed.EarlyPays);
            return paid;
        }

        int PayDebt(long amount)
        {
            if (Phase != CareerPhase.Playing) return 0;
            int paid = (int)Math.Max(0, Math.Min(Math.Min(amount, Data.money), Data.owed));
            Note("Nakit");
            Data.money -= paid;
            Data.owed -= paid;
            Note("Borç ödemesi");
            return paid;
        }

        /// <summary>Dolaşırken geçen süre. Sabah olduysa true döner; çağıran Morning() ile günü döndürür.</summary>
        public bool Pass(float minutes)
        {
            if (!Running || Seated || InTown) return false;
            Data.minute = Math.Min(DayEnd, Data.minute + Math.Max(0, minutes) * WalkPace);
            return Data.minute >= DayEnd;
        }

        /// <summary>
        /// Yeni sabah: günlük para gelir, pazartesiyse borç kapıda tahsil edilir. Para yetmezse eşyalar yarı
        /// fiyatına sayılır; borç yine kapanmazsa kariyer biter ve eşyalar evde kalır.
        /// </summary>
        public MorningReport Morning(bool slept = true)
        {
            if (!Running) return new MorningReport(0, false, 0, 0, Phase);
            Forfeit();
            EndRiskNight();
            if (Joined) return OwnMorning(slept);
            CloseVenues(Data.day);
            if (InCell) slept = false; // koğuşun ranzası dinlendirmez
            SellersNight();
            Data.place = (int)HomePlace; // nerede sabahlarsa sabahlasın evinde uyanır
            Data.day++;
            Data.minute = slept && (Living != HomeKind.Flat || Owns(CareerGoods.Bed)) ? RestedMinute : WakeMinute;
            Note("Nakit");
            Data.money += DailyIncome;
            Note("Günlük para");
            while (Data.market.day < Data.day) MarketDay();
            if (!slept) Do(Deed.AllNighters);
            VenueMorning();
            PlanKnock();
            TitleMorning();
            RivalMorning();
            OpenMorning();
            NeedsMorning();
            PoliceMorning();
            RidesMorning();
            EstateMorning();
            WorksMorning();
            GardenMorning();
            QuarterMorning();
            PearlMorning();
            BikersMorning();
            Data.faced = null;
            Data.diceToday = Data.casinoToday = 0;
            AtCasino = false;
            int fame = DailyFame;
            AddFame(fame);
            if (!DebtDue)
            {
                int lender = CollectLoan();
                PhoneMorning();
                return new MorningReport(DailyIncome, false, 0, 0, Phase, null, fame, lender);
            }

            var debt = CollectDebt(fame);
            if (debt.Phase == CareerPhase.Lost) return debt;
            // Haftalık borç önce gelir, tefeci kalanla yetinir, banka en sonda çeker.
            int loanPaid = CollectLoan();
            PhoneMorning();
            return new MorningReport(DailyIncome, true, debt.Paid, 0, Phase, debt.Seized, fame, loanPaid, debt.Taken);
        }

        int DailyFame => HomeFame + Homes[(int)Living].Daily + (Has(Skill.Known) ? KnownFame : 0);
        bool DebtDue => !Free && Data.day % 7 == 0 && Data.day != Data.graceDay;

        // Haftalık borç kapıda alınır: cep, borsa, komşular, sonra haciz.
        MorningReport CollectDebt(int fame)
        {
            long sold = SellForDebt(Data.owed);
            if (sold > 0) Receive("Banka", $"Borcun için borsadaki kâğıtlarından {sold:N0} bozduruldu.");
            int paid = PayDebt(Data.owed);
            if (Data.owed > 0 && NeighboursHelp() > 0) paid += PayDebt(Data.owed);
            var seized = Seize(out var taken);
            if (Data.owed > 0)
            {
                Data.phase = (int)CareerPhase.Lost;
                return new MorningReport(DailyIncome, true, paid, Data.owed, Phase, seized, fame, -1, taken);
            }
            Data.paidWeeks++;
            if (Data.paidWeeks >= Weeks)
            {
                Data.phase = (int)CareerPhase.Won;
                RecordScore();
            }
            else Data.owed = DebtFor(Week);
            return new MorningReport(DailyIncome, true, paid, 0, Phase, seized, fame, -1, taken);
        }

        // Haciz önce mekândaki eşyaya gelir, yetmezse eve. Borcu tek başına kapatan en ucuz parça, yoksa en
        // değerlisi alınır; artan para cebe girer.
        List<int> Seize(out List<string> fromVenues)
        {
            var taken = new List<int>();
            fromVenues = new List<string>();
            if (Data.owed == 0) return taken;
            long worth = 0;
            foreach (var v in Venues) worth += v.SeizeWorth;
            foreach (int id in Data.goods) worth += CareerGoods.SeizeValue(id);
            foreach (var i in Home.items) if (!HomePieces.Is(i.id)) worth += DecorShop.Resale(i.id);
            worth += EstateWorth;
            if (worth < Data.owed) return taken;
            foreach (var v in Venues)
                while (Data.owed > 0)
                {
                    int value = v.SeizeOne(Data.owed, out string name);
                    if (value == 0) break;
                    fromVenues.Add(name);
                    Data.money += value;
                    Note("Haciz: " + name);
                    PayDebt(Data.owed);
                }
            // Evde önce sonradan alınan süs eşyası gider, sonra koltuk, televizyon.
            while (Data.owed > 0 && HomePrey(Data.owed) is { } prey)
            {
                Home.items.Remove(prey);
                fromVenues.Add(DecorShop.Items[prey.id].Name);
                Data.money += DecorShop.Resale(prey.id);
                Note("Haciz: " + DecorShop.Items[prey.id].Name);
                PayDebt(Data.owed);
            }
            while (Data.owed > 0)
            {
                int pick = -1;
                foreach (int id in Data.goods)
                {
                    int value = CareerGoods.SeizeValue(id);
                    if (value == 0) continue;
                    int best = pick < 0 ? 0 : CareerGoods.SeizeValue(pick);
                    bool covers = value >= Data.owed, bestCovers = best >= Data.owed;
                    if (pick < 0 || covers && (!bestCovers || value < best) || !covers && !bestCovers && value > best) pick = id;
                }
                // Eşya bitti: sıra işyerinde ve evde.
                if (pick < 0)
                {
                    string lost = SeizeEstate();
                    if (lost == null) break;
                    fromVenues.Add(lost);
                    PayDebt(Data.owed);
                    continue;
                }
                Data.goods.Remove(pick);
                taken.Add(pick);
                Data.money += CareerGoods.SeizeValue(pick);
                Note("Haciz: " + CareerGoods.All[pick].Name);
                PayDebt(Data.owed);
            }
            return taken;
        }

        /// <summary>Dört ödemeden sonra borçsuz devam.</summary>
        public void Continue()
        {
            if (Phase != CareerPhase.Won) return;
            Data.phase = (int)CareerPhase.Free;
            Data.owed = 0;
        }

        /// <summary>Kariyer puanı: para, ün, evin, mekânların ve borsadaki kâğıtların değeri, yenilen müdavimler ve kazanma oranı; zor oynayışta bir buçuk kat.</summary>
        public int Score
        {
            get
            {
                long total = Math.Min(Data.money, 100000000) / 100 + Data.fame * 5L + (CareerGoods.Worth(Data.goods) + HomeDecorWorth) / 50 + (VenueWorth + MarketWorth + EstateWorth) / 100
                    + RegularsBeaten * 400L + WinRate * 20L + Data.paidWeeks * 500L + (OwnsAll ? 10000 : 0) - Data.loan / 100;
                return (int)Math.Max(0, Math.Min(int.MaxValue, Hard ? total * 3 / 2 : total));
            }
        }

        public int WinRate => Data.games == 0 ? 0 : (int)Math.Round(100.0 * Data.wins / Data.games);
    }
}
