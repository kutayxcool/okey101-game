using System;

namespace Okey.Core
{
    public sealed class RoomRules
    {
        private int rounds = 5;
        public int Rounds { get => rounds; set => rounds = Math.Max(1, Math.Min(20, value)); }
        public bool Teams { get; set; }
        public bool Assisted { get; set; }
        public bool Doubling { get; set; }
        public bool PartnerDoubling { get; set; }
        public bool Penalties { get; set; } = true;

        public static int Partner(int seat) => (seat + 2) % 4;
        public bool SameTeam(int a, int b) => a == b || (Teams && Partner(a) == b);
        internal RoomRules Copy() => (RoomRules)MemberwiseClone();
    }
}
