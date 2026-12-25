using System;

namespace Okey.Core.Career
{
    /// <summary>Bir şampiyona: on altı kişi, dört tur. Oyuncu katılırsa sırası 0'dır.</summary>
    [Serializable]
    public sealed class TitleData
    {
        public int day = -1, game;                  // hangi günün şampiyonası, hangi oyun
        public bool joined, begun, over;
        public int round;                           // 0 son on altı, 1 çeyrek final, 2 yarı final, 3 final
        public int mine;                            // bu turda oyuncunun maçı: 0 bekliyor, 1 kazandı, -1 elendi
        public float roundAt;                       // turun başladığı dakika
        public string[] names = new string[0];
        public int[] skill = new int[0], wins = new int[0]; // wins: maçların kazananı (0–7, 8–11, 12–13, 14); -1 oynanmadı
        public int held, titles, finals;            // şimdiye kadar kaç şampiyona yapıldı, kaçını aldı, kaç final gördü
        public int place;                           // oyuncunun son derecesi (1, 2, 4, 8, 16; 0 katılmadı)
    }

    // Şehir şampiyonası: ayda bir cumartesi akşamı Çınaraltı Meydanı'nda. Kayıt o hafta açılır.
    public sealed partial class CareerState
    {
        public const int TitleFirst = 19, TitleGap = 28, TitleNotice = 5, TitleStart = 19 * 60, TitleSize = 16, TitleFee = 2500;
        public const int TitleWait = 75, TitleRest = 30, TitleMatches = TitleSize - 1;
        public static readonly int[] TitleGames = { RoomRules.Okey, RoomRules.Tavla, RoomRules.Pisti, RoomRules.Satranc, RoomRules.Dama };
        public static readonly string[] TitleRounds = { "Son on altı", "Çeyrek final", "Yarı final", "Final" };
        public static readonly int[] TitleMoney = { 60000, 20000, 7500 }, TitleFameWon = { 40, 15, 6 }; // birinci, ikinci, yarı finalistler

        static readonly string[] challengers =
        {
            "Kasımpaşalı Necmi", "Üsküdarlı Şadi", "Taksici Veysel", "Kuyumcu Garbis", "Berber Selami", "Eczacı Müjgan", "Fırıncı İdris", "Muhtar Saffet", "Bakkal Remzi",
            "Postacı Turgut", "Kaptan Yaşar", "Terzi Agop", "Öğretmen Nevin", "Manav Cevdet", "Kasap Halis", "Tornacı Sıtkı", "Çiçekçi Gülsüm", "Emekli Albay Refik",
            "Sucu Bekir", "Hallaç Mustafa", "Balıkçı Koray", "Aşçı Mebrure", "Kömürcü Tevfik", "Sahaf İhsan"
        };

        // Kuranın ve öbür maçların kendi şansı: kaydı yeniden açmak sonucu değiştirmez, başka zarları da bozmaz.
        Random titleLuck;
        Random TitleLuck => titleLuck ??= new Random(City.day * 7919 + City.held * 31 + Data.games);
        public void SeedTitle(int seed) => titleLuck = new Random(seed);

        public TitleData City => Data.city ??= new TitleData();

        /// <summary>Bu günün ya da sıradakinin şampiyona günü.</summary>
        public int NextTitle { get { int d = TitleFirst; while (d < Data.day) d += TitleGap; return d; } }
        /// <summary>Kayıtların açık olduğu ya da oynandığı hafta mı?</summary>
        public bool TitleWeek => City.day >= Data.day && City.names.Length == TitleSize;
        public bool TitleToday => TitleWeek && City.day == Data.day;
        /// <summary>Oyuncunun maçı onu bekliyor.</summary>
        public bool TitleReady => TitleToday && City.begun && !City.over && City.joined && City.mine == 0;
        public bool TitleAlive => TitleToday && City.joined && !City.over && City.mine >= 0;

        static int TitleMatch(int round) => round switch { 0 => 0, 1 => 8, 2 => 12, _ => 14 };

        /// <summary>Maçın iki oyuncusu; belli değilse -1.</summary>
        public (int a, int b) TitlePair(int match)
        {
            if (match < 8) return (match * 2, match * 2 + 1);
            int round = match < 12 ? 1 : match < 14 ? 2 : 3, from = TitleMatch(round - 1) + (match - TitleMatch(round)) * 2;
            var w = City.wins;
            return w.Length < TitleMatches ? (-1, -1) : (w[from], w[from + 1]);
        }

        public string TitleRival
        {
            get
            {
                int b = City.names.Length < TitleSize ? -1 : TitlePair(TitleMatch(City.round)).b;
                return b < 0 ? "" : City.names[b];
            }
        }

        // Her sabah: beş gün kala kura çekilir ve duyurulur; günü geçen şampiyona kapanır.
        void TitleMorning()
        {
            var t = City;
            if (t.day >= 0 && t.day < Data.day && !t.over)
            {
                if (t.joined && t.mine == 0) Receive("Belediye", $"Dün akşam {TitleRounds[t.round].ToLowerInvariant()} maçına gelmedin. {TitleRival} hükmen turu geçti.");
                t.begun = true;
                TitlePlayOut();
            }
            int next = NextTitle;
            if (t.day != next && next - Data.day <= TitleNotice)
            {
                Draw(next);
                Receive("Belediye", $"Şehir şampiyonası cumartesi 19:00'da Çınaraltı Meydanı'nda. Oyun: {RoomRules.GameNames[City.game]}. Birinciye {TitleMoney[0]:N0} ve kupa. Kayıt {TitleFee:N0}.");
            }
            else if (t.day == Data.day && !t.over && t.names.Length == TitleSize)
                Receive("Belediye", t.joined ? $"Bu akşam 19:00'da meydandayız. İlk rakibin {TitleRival}." : "Şampiyona bu akşam. Kayıt 19:00'a kadar açık.");
        }

        void Draw(int day)
        {
            var t = City;
            t.day = day;
            t.game = TitleGames[t.held % TitleGames.Length];
            t.held++;
            t.joined = t.begun = t.over = false;
            t.round = t.mine = t.place = 0;
            t.names = new string[TitleSize];
            t.skill = new int[TitleSize];
            t.wins = new int[TitleMatches];
            for (int i = 0; i < TitleMatches; i++) t.wins[i] = -1;
            var luck = TitleLuck;
            var pool = new System.Collections.Generic.List<string>(challengers);
            for (int i = 0; i < TitleSize; i++)
            {
                int k = luck.Next(pool.Count);
                t.names[i] = pool[k];
                t.skill[i] = 1 + luck.Next(5);
                pool.RemoveAt(k);
            }
            // Oyunun müdavimi ve mahalledeki rakip patron da yazılır; ikisi de tablonun öbür yarısındadır.
            foreach (var r in CareerRegulars.All) if (r.Game == t.game) { t.names[9] = r.Name; t.skill[9] = 5; }
            if (RivalHere) { t.names[14] = RivalName; t.skill[14] = 5; }
        }

        public bool CanJoinTitle(out string reason)
        {
            reason = !TitleWeek ? "Şu an açık bir kayıt yok." : City.joined ? "Zaten kayıtlısın." : City.begun || City.over ? "Kayıtlar kapandı."
                : Data.money < TitleFee ? $"Kayıt parası {TitleFee:N0}." : null;
            return reason == null;
        }

        public bool JoinTitle()
        {
            if (!CanJoinTitle(out _)) return false;
            Note("Nakit");
            Data.money -= TitleFee;
            Note("Şampiyona kaydı");
            City.joined = true;
            City.names[0] = "Sen";
            City.skill[0] = 0;
            return true;
        }

        /// <summary>Saat ilerledikçe çağrılır. Tur atladıysa ya da şampiyona bittiyse true döner; ekran yenilenir.</summary>
        public bool TitleTick()
        {
            var t = City;
            if (!TitleToday || t.over || Seated || Data.minute < TitleStart) return false;
            if (!t.begun)
            {
                t.begun = true;
                t.roundAt = Data.minute;
                if (t.joined) Receive("Belediye", $"Şampiyona başladı! {TitleRounds[0]}: rakibin {TitleRival}. Sahnede bekleniyorsun.");
                return true;
            }
            if (TitleReady)
            {
                if (Data.minute < t.roundAt + TitleWait) return false;
                Receive("Belediye", $"{TitleRounds[t.round]} maçına gelmedin. {TitleRival} hükmen turu geçti.");
                TitleResult(false);
                return true;
            }
            if (Data.minute < t.roundAt + TitleRest) return false;
            NextRound();
            return true;
        }

        // Oyuncunun maçı bitti; kazandıysa turun öbür maçları da biter ve sıradaki rakip belli olur.
        void TitleResult(bool won)
        {
            var t = City;
            if (!t.begun || t.over || !t.joined || t.mine != 0) return;
            var (a, b) = TitlePair(TitleMatch(t.round));
            t.wins[TitleMatch(t.round)] = won ? a : b;
            t.mine = won ? 1 : -1;
            t.roundAt = Data.minute;
            t.place = won ? t.round == 3 ? 1 : TitleSize >> t.round + 1 : TitleSize >> t.round;
            if (t.round == 3) t.finals++;
            if (won || t.round == 3) NextRound();
        }

        // Turun oynanmayan maçlarını sonuçlandırır, sonraki tura geçer.
        void NextRound()
        {
            var t = City;
            int from = TitleMatch(t.round), count = TitleSize >> t.round + 1;
            for (int m = from; m < from + count; m++)
            {
                if (t.wins[m] >= 0) continue;
                var (a, b) = TitlePair(m);
                t.wins[m] = TitleLuck.Next(t.skill[a] + t.skill[b] + 2) <= t.skill[a] ? a : b;
            }
            t.roundAt = Data.minute;
            if (t.round == 3) { Crown(); return; }
            t.round++;
            if (t.mine > 0) t.mine = 0;
        }

        void TitlePlayOut()
        {
            if (City.joined && City.mine == 0) TitleResult(false);
            while (!City.over) NextRound();
        }

        void Crown()
        {
            var t = City;
            t.over = true;
            if (!t.joined) return;
            int rank = t.place == 1 ? 0 : t.place == 2 ? 1 : t.place == 4 ? 2 : -1;
            if (rank == 0) t.titles++;
            if (rank < 0) return;
            Note("Nakit");
            Data.money += TitleMoney[rank];
            Data.won += TitleMoney[rank];
            Note("Şampiyona ödülü");
            AddFame(TitleFameWon[rank]);
            Receive("Belediye", rank == 0 ? $"Şehrin şampiyonu sensin! {TitleMoney[0]:N0} hesabında, kupan vitrininde." : rank == 1 ? $"Şehir ikincisi oldun. {TitleMoney[1]:N0} hesabında."
                : $"Yarı finalist olarak {TitleMoney[2]:N0} kazandın.");
        }

        public string TitleChampion => City.over && City.wins.Length == TitleMatches && City.wins[14] >= 0 ? City.names[City.wins[14]] : "";
    }
}
