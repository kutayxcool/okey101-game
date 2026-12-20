using System;

namespace Okey.Core
{
    public sealed class RoomRules
    {
        public const int MaxRounds = 7;
        public static readonly int[] StakePresets = { 0, 500, 1000, 2500, 5000, 10000 };

        private int rounds = 5;
        private int stake = 1000;
        public int Rounds { get => rounds; set => rounds = Math.Max(1, Math.Min(MaxRounds, value)); }
        public int Stake { get => stake; set => stake = Math.Max(0, Math.Min(100000, value)); }
        public bool Teams { get; set; }
        public bool Assisted { get; set; }
        public bool Doubling { get; set; }
        public bool PartnerDoubling { get; set; }
        public bool Penalties { get; set; } = true;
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

        // Masada oynanan oyun: Okey 101 ya da Pişti. Pişti 2 kişi (karşılıklı) veya 4 kişi (eşli) oynanır.
        public const int Okey = 0, Pisti = 1;
        public static readonly string[] GameNames = { "Okey 101", "Pişti" };
        private int game, pistiTarget = 151;
        public int Game { get => game; set => game = value == Pisti ? Pisti : Okey; }
        public int PistiTarget { get => pistiTarget; set => pistiTarget = value <= 51 ? 51 : value <= 101 ? 101 : 151; }
        public bool PistiFour { get; set; } = true;

        public static int Partner(int seat) => (seat + 2) % 4;
        public bool SameTeam(int a, int b) => a == b || (Teams && Partner(a) == b);
        internal RoomRules Copy() => (RoomRules)MemberwiseClone();
    }
}
