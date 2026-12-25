using System;

namespace Okey.Core.Career
{
    [Serializable]
    public sealed class StreetData
    {
        public int fedDay = -1;     // sokak hayvanının son doyurulduğu gün
        public int friends;         // bir kez olsun doyurulan hayvanlar, bit bit
        public int greetDay = -1, greeted; // bugünkü selamlar
    }

    // Sokağın kendisi: beslenen kediler ve köpekler, selam verilen yayalar.
    public sealed partial class CareerState
    {
        public const int StreetPets = 12, GreetsForFame = 5;

        StreetData Street => Data.street ??= new StreetData();
        public bool PetFriend(int pet) => (Street.friends >> pet & 1) == 1;
        public int PetFriends { get { int n = 0; for (int i = 0; i < StreetPets; i++) if (PetFriend(i)) n++; return n; } }

        /// <summary>Çantada hayvana verilecek en ucuz yiyecek; yoksa -1. İçecek ve turşu verilmez.</summary>
        public int PetFood()
        {
            int best = -1;
            for (int i = 0; i < Dishes.All.Length; i++)
                if (BagCount(i) > 0 && Dishes.All[i].Food >= 15 && Dishes.All[i].Drunk == 0 && Array.IndexOf(Dishes.Pickles, i) < 0 && (best < 0 || Dishes.All[i].Price < Dishes.All[best].Price)) best = i;
            return best;
        }

        /// <summary>Çantadaki yiyecekle besler; günün ilk doyurduğu +1 ün getirir. Dönen: verilen yiyecek, yoksa -1.</summary>
        public int FeedPet(int pet)
        {
            int dish = PetFood();
            if (!Running || dish < 0 || pet < 0 || pet >= StreetPets) return -1;
            Needs.bag[dish]--;
            Street.friends |= 1 << pet;
            if (Street.fedDay != Data.day) AddFame(1);
            Street.fedDay = Data.day;
            return dish;
        }

        public int Greeted => Street.greetDay == Data.day ? Street.greeted : 0;
        /// <summary>Selam verir; günün beşinci selamı +1 ün getirir. Dönen: ün geldi mi.</summary>
        public bool Greet()
        {
            if (Street.greetDay != Data.day) (Street.greetDay, Street.greeted) = (Data.day, 0);
            if (++Street.greeted != GreetsForFame) return false;
            AddFame(1);
            return true;
        }
    }
}
