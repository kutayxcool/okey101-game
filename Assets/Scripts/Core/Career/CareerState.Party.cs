using System;

namespace Okey.Core.Career
{
    // Kariyerde eğlence masaları ve cumartesi akşamlarının tombala gecesi.
    public sealed partial class CareerState
    {
        public const int NightFrom = 19 * 60, NightMost = 5000;

        /// <summary>Boş bir masada, masanın kendi oyunu yerine açılabilen oyunlar.</summary>
        public static int[] SideGames(CareerVenue venue) => venue switch
        {
            CareerVenue.Cicek => new[] { RoomRules.Tombala, RoomRules.KizmaBirader, RoomRules.Blof },
            CareerVenue.Beylerbeyi => new[] { RoomRules.Satranc, RoomRules.Dama, RoomRules.BilekGuresi, RoomRules.AmiralBatti, RoomRules.Tombala, RoomRules.Blof },
            _ => new int[0]
        };

        /// <summary>Cumartesi akşamı tombalayı alana kahveden ayrıca ödül çıkar.</summary>
        public bool TombalaNight => Data.day % 7 == 5 && Data.minute >= NightFrom;
        public static int NightPrize(int stake) => Math.Min(NightMost, Math.Max(0, stake));

        // Maçın süresi saate önce eklenir; gecenin ödülü oturulduğu andaki saate bakar.
        bool nightSeat;
        /// <summary>Son maçta alınan gece ödülü.</summary>
        public int LastPrize { get; private set; }

        void SeatNight(int game) => nightSeat = game == RoomRules.Tombala && TombalaNight;

        void PayNight(int stake, int net)
        {
            LastPrize = nightSeat && net > 0 ? NightPrize(stake) : 0;
            nightSeat = false;
            if (LastPrize == 0) return;
            Data.money += LastPrize;
            Data.won += LastPrize;
        }
    }
}
