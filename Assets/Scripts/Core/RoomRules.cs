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
        public static readonly string[] MapNames = { "Mahalle Kahvesi", "Cerrahpaşalılar Kahvehanesi" };
        private int map;
        public int Map { get => map; set => map = Math.Max(0, Math.Min(MapNames.Length - 1, value)); }

        public static int Partner(int seat) => (seat + 2) % 4;
        public bool SameTeam(int a, int b) => a == b || (Teams && Partner(a) == b);
        internal RoomRules Copy() => (RoomRules)MemberwiseClone();
    }
}
