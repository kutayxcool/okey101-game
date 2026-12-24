using System;

namespace Okey.Core.Career
{
    /// <summary>Bilardo salonunun hafta sonu turnuvası: sekiz kişi, üç tur. Oyuncu katılırsa sırası 0'dır.</summary>
    [Serializable]
    public sealed class OpenData
    {
        public int day = -1;                        // turnuvanın günü
        public bool joined, over;
        public int round, place;                    // 0 çeyrek final, 1 yarı final, 2 final; oyuncunun derecesi (1, 2, 4, 8)
        public string[] names = new string[0];
        public int[] who = new int[0];              // merdivendeki seviyesi; -1 başka biri
        public int[] skill = new int[0], wins = new int[0]; // wins: maçların kazananı (0–3, 4–5, 6); -1 oynanmadı
        public int poolCups, dartCups;              // alınan kupalar
    }

    // Her cumartesi bilardo, her pazar dart turnuvası. Kayıt o gün salonda yapılır; maçlar oyuncunun hızıyla ilerler.
    public sealed partial class CareerState
    {
        public const int OpenSize = 8, OpenMatches = OpenSize - 1, OpenFee = 500, OpenLast = 25 * 60;
        public static readonly string[] OpenRounds = { "Çeyrek final", "Yarı final", "Final" };
        public static readonly int[] OpenMoney = { 8000, 2500, 750 }, OpenFameWon = { 15, 6, 2 }; // birinci, ikinci, yarı finalistler

        static readonly string[] openGuests = { "Taksici Veysel", "Fırıncı İdris", "Tornacı Sıtkı", "Eczacı Müjgan", "Balıkçı Koray", "Kaptan Yaşar", "Öğretmen Nevin", "Berber Selami" };

        public OpenData Cup => Data.open ??= new OpenData();
        static bool OpenDay(int day) => day % 7 >= 5;
        /// <summary>Bugün salonda turnuva var mı?</summary>
        public bool OpenToday => OpenDay(Data.day) && Cup.day == Data.day && Cup.names.Length == OpenSize;
        /// <summary>Cumartesi bilardo, pazar dart.</summary>
        public int OpenGame => (Cup.day >= 0 ? Cup.day : Data.day) % 7 == 6 ? RoomRules.Dart : RoomRules.Bilardo;
        public string OpenTitle => OpenGame == RoomRules.Dart ? "Dart Turnuvası" : "Bilardo Turnuvası";
        /// <summary>Oyuncunun sıradaki maçı masada bekliyor.</summary>
        public bool OpenReady => OpenToday && Cup.joined && !Cup.over;

        static int OpenMatch(int round) => round switch { 0 => 0, 1 => 4, _ => 6 };

        /// <summary>Maçın iki oyuncusu; belli değilse -1.</summary>
        public (int a, int b) OpenPair(int match)
        {
            if (match < 4) return (match * 2, match * 2 + 1);
            var w = Cup.wins;
            int from = match < 6 ? (match - 4) * 2 : 4;
            return w.Length < OpenMatches ? (-1, -1) : (w[from], w[from + 1]);
        }

        int OpenRivalSeat => Cup.names.Length < OpenSize ? -1 : OpenPair(OpenMatch(Cup.round)).b;
        public string OpenRival => OpenRivalSeat is var b && b >= 0 ? Cup.names[b] : "";
        public int OpenSkill => OpenRivalSeat is var b && b >= 0 ? Cup.skill[b] : 1;
        public string OpenChampion => Cup.over && Cup.wins.Length == OpenMatches && Cup.wins[6] >= 0 ? Cup.names[Cup.wins[6]] : "";

        // Turnuvanın kendi şansı: günü tohumlar, öbür zarları bozmaz.
        Random OpenLuck => new Random(Cup.day * 6151 + Cup.round * 97 + 11);

        void OpenMorning()
        {
            var c = Cup;
            if (c.day >= 0 && c.day < Data.day && !c.over && c.names.Length == OpenSize)
            {
                if (c.joined) Receive("Bilardo Salonu", $"Dün gece {OpenRounds[c.round].ToLowerInvariant()} maçına gelmedin. {OpenRival} hükmen turu geçti.");
                OpenPlayOut();
            }
            if (OpenDay(Data.day))
            {
                DrawOpen();
                Receive("Bilardo Salonu", $"Bugün {OpenTitle.ToLowerInvariant()} var! Sekiz kişi, üç tur, birinciye {OpenMoney[0]:N0}. Kayıt {OpenFee:N0}, salon {Hour(Hours[(int)CareerVenue.Salon].open)}'da açılıyor.");
            }
            else if (Data.day % 7 == 4) Receive("Bilardo Salonu", "Yarın bilardo, pazar günü dart turnuvası. Istakanı da oklarını da hazırla.");
        }

        void DrawOpen()
        {
            var c = Cup;
            c.day = Data.day;
            c.joined = c.over = false;
            c.round = c.place = 0;
            c.wins = new int[OpenMatches];
            for (int i = 0; i < OpenMatches; i++) c.wins[i] = -1;
            c.names = new string[OpenSize];
            c.who = new int[OpenSize];
            c.skill = new int[OpenSize];
            // Oyuncunun kanadında kolaylar, öbür kanatta zorlar vardır: rakip turdan tura güçlenir, finalde bile yenilebilir.
            var luck = OpenLuck;
            int[] seat = { -1, 1, 2, 0, 3, -1, 4, -1 }, skill = { 2, 1, 2, 1, 3, 2, 4, 2 };
            int guest = luck.Next(openGuests.Length);
            for (int i = 0; i < OpenSize; i++)
            {
                c.who[i] = seat[i];
                c.skill[i] = skill[i];
                c.names[i] = seat[i] >= 0 ? Challengers.Of(OpenGame, seat[i]).Name : openGuests[guest++ % openGuests.Length];
            }
        }

        public bool CanJoinOpen(out string reason)
        {
            reason = !OpenToday ? "Bugün turnuva yok." : Cup.joined ? "Zaten kayıtlısın." : Cup.over ? "Turnuva bitti." : Seated ? "Zaten bir masadasın."
                : !IsOpen(CareerVenue.Salon) ? ClosedReason(CareerVenue.Salon) : Data.minute > OpenLast - 120 ? "Bu saatte üç tur yetişmez, kayıt kapandı."
                : Data.money < OpenFee ? $"Kayıt parası {OpenFee:N0}." : null;
            return reason == null;
        }

        public bool JoinOpen()
        {
            if (!CanJoinOpen(out _)) return false;
            Note("Nakit");
            Data.money -= OpenFee;
            Note("Turnuva kaydı");
            Cup.joined = true;
            Cup.names[0] = "Sen";
            Cup.who[0] = -1;
            return true;
        }

        void OpenResult(bool won)
        {
            var c = Cup;
            if (!c.joined || c.over) return;
            var (a, b) = OpenPair(OpenMatch(c.round));
            c.wins[OpenMatch(c.round)] = won ? a : b;
            c.place = won ? c.round == 2 ? 1 : OpenSize >> c.round + 1 : OpenSize >> c.round;
            OpenRound();
            if (!won) while (!c.over) OpenRound();
        }

        // Turun oynanmayan maçlarını sonuçlandırır, sonraki tura geçer.
        void OpenRound()
        {
            var c = Cup;
            var luck = OpenLuck;
            int from = OpenMatch(c.round), count = OpenSize >> c.round + 1;
            for (int m = from; m < from + count; m++)
            {
                if (c.wins[m] >= 0) continue;
                var (a, b) = OpenPair(m);
                c.wins[m] = luck.Next((c.skill[a] + c.skill[b]) * 2 + 2) <= c.skill[a] * 2 ? a : b;
            }
            if (c.round < 2) { c.round++; return; }
            c.over = true;
            int rank = !c.joined ? -1 : c.place switch { 1 => 0, 2 => 1, 4 => 2, _ => -1 };
            if (rank < 0) return;
            if (rank == 0) { if (OpenGame == RoomRules.Dart) c.dartCups++; else c.poolCups++; }
            Note("Nakit");
            Data.money += OpenMoney[rank];
            Data.won += OpenMoney[rank];
            Note("Turnuva ödülü");
            AddFame(OpenFameWon[rank]);
            Receive("Bilardo Salonu", rank == 0 ? $"{OpenTitle} senin! {OpenMoney[0]:N0} cebinde, adın duvardaki tahtada." : rank == 1 ? $"Final oynadın, ikinci oldun: {OpenMoney[1]:N0}." : $"Yarı finalde kaldın: {OpenMoney[2]:N0}.");
        }

        void OpenPlayOut()
        {
            var c = Cup;
            if (c.joined) { OpenResult(false); return; }
            while (!c.over) OpenRound();
        }
    }
}
