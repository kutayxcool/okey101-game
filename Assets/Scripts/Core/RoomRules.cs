using System;
using System.Linq;

namespace Okey.Core
{
    public sealed class RoomRules
    {
        public const int MaxRounds = 7;
        public static readonly int[] StakePresets = { 0, 100, 250, 500, 1000, 2500, 5000, 10000 };

        private int rounds = 5;
        private int stake = 1000;
        public int Rounds { get => rounds; set => rounds = Math.Max(1, Math.Min(MaxRounds, value)); }
        public int Stake { get => stake; set => stake = Math.Max(0, Math.Min(100000, value)); }
        public bool Teams { get; set; }
        // Yalnız kariyerde: oyuncu pokerde rakibin yüzünü okuyabiliyor (sunucuda kalır, odaya yazılmaz).
        public bool Tells { get; set; }
        public bool Assisted { get; set; }
        public bool Doubling { get; set; }
        public bool PartnerDoubling { get; set; }
        public bool Penalties { get; set; } = true;
        // Kural seti. Yaygın: işlek cezası masadaki her per için, okeyle/elden bitişte ötekiler iki kat yazar;
        // Pis Yedili'de As da 8 de atlatır.
        // Ev kuralları: işlek yalnızca sıradakinin perine bakar, bitişler katlamaz; yalnızca 8 atlatır.
        public static readonly string[] RuleSetNames = { "Yaygın", "Ev Kuralları" };
        public bool HouseRules { get; set; }
        public string RuleSetName => RuleSetNames[HouseRules ? 1 : 0];
        // Masanın kurulduğu kahvehane (oyun kuralı değil, yalnızca ortam). Adlar MapNames'te.
        public static readonly string[] MapNames = { "Mahalle Kahvesi", "Cerrahpaşalılar Kahvehanesi", "Yazlık Çay Bahçesi" };
        private int map;
        public int Map { get => map; set => map = Math.Max(0, Math.Min(MapNames.Length - 1, value)); }

        // Mekân içinde oturulacak masa konumu: her haritada oyuncular dilediği masaya oturabilir.
        public static readonly string[] TableSpotNames = { "Orta Masa", "Pencere Kenarı", "Çay Ocağı Yanı", "Köşe Masası" };
        private int tableSpot;
        public int TableSpot { get => tableSpot; set => tableSpot = Math.Max(0, Math.Min(TableSpotNames.Length - 1, value)); }

        // İsteğe bağlı sıra süresi (saniye): 0 = kapalı, 30 / 45 / 60 sn.
        public static readonly int[] TurnTimerPresets = { 0, 30, 45, 60 };
        private int turnSeconds;
        public int TurnSeconds { get => turnSeconds; set => turnSeconds = value <= 0 ? 0 : Math.Max(15, Math.Min(120, value)); }

        // Masada oynanan oyun: Okey 101, Pişti, kumar/kart/zar masaları ve Türk Daması.
        public const int Okey = 0, Pisti = 1, Blackjack = 2, Poker = 3, Roulette = 4,
            Batak = 5, King = 6, PisYedili = 7, Konken = 8, BuyukZar = 9, Barbut = 10, Tavla = 11, Dama = 12, Satranc = 13,
            Dart = 14, Bilardo = 15, Tombala = 16, KizmaBirader = 17, Blof = 18, BilekGuresi = 19, AmiralBatti = 20;
        public static readonly string[] GameNames = { "Okey 101", "Pişti", "Yirmibir", "Poker", "Rulet",
            "Batak", "King", "Pis Yedili", "Konken", "Büyük Zar", "Barbut", "Tavla", "Dama", "Satranç", "Dart", "Bilardo",
            "Tombala", "Kızma Birader", "Blöf", "Bilek Güreşi", "Amiral Battı" };
        private int game, pistiTarget = 151;
        public int Game { get => game; set => game = value >= 0 && value < GameNames.Length ? value : Okey; }
        public bool IsCasino => IsCasinoGame(game);
        public static bool IsCasinoGame(int game) => game is Blackjack or Poker or Roulette;
        // Kart (Batak, King, Pis Yedili, Konken), zar (Büyük Zar, Barbut, Tavla) masaları, satranç, dart, bilardo ve eğlence masaları.
        public bool IsParlor => IsParlorGame(game);
        public static bool IsParlorGame(int game) => game >= Batak && game <= Tavla || game is Satranc or Dart or Bilardo || IsPartyGame(game);
        public static bool IsDiceGame(int game) => game >= BuyukZar && game <= Tavla;
        public static bool IsBoardGame(int game) => game == Satranc;
        /// <summary>Ayakta oynananlar: masa ve sandalye yerine bilardo salonu kurulur.</summary>
        public static bool IsSportGame(int game) => game is Dart or Bilardo;
        /// <summary>Eğlence masaları: Tombala, Kızma Birader, Blöf, bilek güreşi, Amiral Battı.</summary>
        public static bool IsPartyGame(int game) => game >= Tombala && game <= AmiralBatti;
        /// <summary>Rakibin gücü kişiye göre ayarlanabilen (0..5) oyunlar.</summary>
        public static bool HasSkill(int game) => game is Satranc or Dama or Dart or Bilardo or BilekGuresi or AmiralBatti;
        public bool IsDama => game == Dama;
        public static bool IsDamaGame(int game) => game == Dama;
        // Türk Daması kuralları: varsayılan resmi kurallar (en çok taş alma zorunlu, 1'e 1 otomatik beraberlik).
        public bool DamaMaxCapture { get; set; } = true;
        public bool DamaOneVsOneDraw { get; set; } = true;
        // Poker, rulet ve tombala 6 kişilik masada; tavla, satranç, bilek güreşi ve Amiral Battı 2 kişilik; diğer oyunlar 4 koltuk (dama 0 ve 2 numaralı koltuklarda oynanır).
        public static int SeatsFor(int game) => game is Poker or Roulette or Tombala ? 6 : game is Tavla or Satranc or Dart or Bilardo or BilekGuresi or AmiralBatti ? 2 : 4;
        // Dartta oyuncu sayısını kurucu seçer.
        public int SeatCount => game == Dart ? dartPlayers : SeatsFor(game);
        public const int MaxSeats = 6;

        // Kumar masaları: masa limiti (en düşük bahis ya da poker büyük körü) ve poker türü.
        public static readonly int[] CasinoLimits = { 100, 250, 500, 1000, 5000 };
        private int casinoLimit = 100;
        public int CasinoLimit { get => casinoLimit; set => casinoLimit = CasinoLimits.Contains(value) ? value : CasinoLimits[0]; }
        public bool PokerTournament { get; set; }
        // Tahta oyunlarında bot gücü 0..5 (kariyerde rakibe göre değişir); -1 ise bot zorluğundan gelir.
        public int Skill { get; set; } = -1;

        // Batak: çeşit (kurucu seçer) ve maç uzunluğu (el sayısı).
        public static readonly string[] BatakVariantNames = { "İhaleli Tekli", "İhaleli Eşli", "Gömmeli", "Koz Maça" };
        public static readonly int[] BatakHandOptions = { 5, 11, 21 };
        private int batakVariant, batakHands = 11;
        public int BatakVariant { get => batakVariant; set => batakVariant = Math.Max(0, Math.Min(BatakVariantNames.Length - 1, value)); }
        public int BatakHands { get => batakHands; set => batakHands = BatakHandOptions.Contains(value) ? value : 11; }
        public int PistiTarget { get => pistiTarget; set => pistiTarget = value <= 51 ? 51 : value <= 101 ? 101 : 151; }
        public bool PistiFour { get; set; } = true;

        // Dart: oyuncu sayısı, başlangıç sayısı (501, 301) ve kazanılacak leg. Bilardo: sekiz top ya da üç bant.
        private int dartPlayers = 2, dartStart = 501, dartLegs = 1, poolVariant;
        public int DartPlayers { get => dartPlayers; set => dartPlayers = Math.Max(2, Math.Min(4, value)); }
        public int DartStart { get => dartStart; set => dartStart = value == 301 ? 301 : 501; }
        public int DartLegs { get => dartLegs; set => dartLegs = Math.Max(1, Math.Min(3, value)); }
        public static readonly string[] PoolVariantNames = { "Sekiz Top", "Üç Bant" };
        public int PoolVariant { get => poolVariant; set => poolVariant = value == 1 ? 1 : 0; }
        // Kızma Birader: herkesin piyonu, uzun oyunda dört, kısa oyunda iki.
        private int kizmaPawns = 2;
        public int KizmaPawns { get => kizmaPawns; set => kizmaPawns = value == 4 ? 4 : 2; }

        public static int Partner(int seat) => (seat + 2) % 4;
        public bool SameTeam(int a, int b) => a == b || (Teams && Partner(a) == b);
        internal RoomRules Copy() => (RoomRules)MemberwiseClone();
    }
}
