using System;
using System.Linq;
using Okey.Core;
using Okey.Core.Career;

namespace Okey.Game
{
    // Masadakine ısmarlanabilenler. Modeli kariyerdeki menüden gelir (VenueProps).
    internal static class Treats
    {
        internal sealed class Item
        {
            public readonly int Menu, Price;
            public readonly string Name, Use;
            /// <summary>Cümle içinde: "çay", "Türk kahvesi".</summary>
            internal string InText => Menu == VenueMenu.Coffee ? Name : Name.ToLower(ScreenKit.Turkish);
            internal Item(int menu, string name, int price, string use) => (Menu, Name, Price, Use) = (menu, name, price, use);
        }

        internal static readonly Item[] All =
        {
            new(VenueMenu.Tea, "Çay", 25, ""),
            new(VenueMenu.Coffee, "Türk kahvesi", 75, "Kahveden Yudum Al"),
            new(VenueMenu.Baklava, "Baklava", 150, "Baklavadan Al"),
            new(VenueMenu.Kunefe, "Künefe", 200, "Künefeden Al")
        };
        internal static Item Of(int number) => number > 0 && number <= All.Length ? All[number - 1] : null;
    }

    // Çay ısmarla: sipariş koltuğa yazılır, Cemal Dayı götürünce sehpaya konur; gelmezse süre dolunca konur.
    internal sealed partial class Match
    {
        internal const float TreatGap = 6, TreatWalk = 22, TreatNext = 13, BiteGap = 2.4f, PlateStay = 25;
        readonly string[] treatFrom = new string[RoomRules.MaxSeats];
        readonly float[] treatDue = new float[RoomRules.MaxSeats], nextTreat = new float[RoomRules.MaxSeats];
        readonly int[] tab = new int[RoomRules.MaxSeats]; // ısmarlanan hesabın toplamı, cüzdandan düşülür
        readonly Random treatDice = new(71);

        bool Sits(int s) => (uint)s < (uint)N && !string.IsNullOrEmpty(seats[s].name) && SeatInPlay(s);

        void OrderTreat(int s, int item, int to)
        {
            if ((uint)item >= (uint)Treats.All.Length || !Started || to == s || to >= N) return;
            if (session.Now < nextTreat[s])
            {
                if (clients[s].HasValue) session.Notify(clients[s].Value, "Cemal Dayı daha yeni sipariş aldı, biraz bekle.");
                return;
            }
            var guests = Enumerable.Range(0, N).Where(i => i != s && Sits(i) && (to < 0 || i == to) && seats[i].coming == 0).ToArray();
            if (guests.Length == 0)
            {
                if (clients[s].HasValue) session.Notify(clients[s].Value, "Onun siparişi zaten yolda.");
                return;
            }
            nextTreat[s] = session.Now + TreatGap;
            tab[s] += Treats.All[item].Price * guests.Length;
            int waiting = seats.Count(c => c.coming > 0);
            foreach (int g in guests)
            {
                seats[g].coming = (byte)(item + 1);
                treatFrom[g] = seats[s].name;
                treatDue[g] = session.Now + TreatWalk + TreatNext * waiting++;
            }
            session.Animate(new GameEvent(EventKind.Treat, s, null, item, string.Join(",", guests)));
        }

        void ServeTreat(int s)
        {
            var c = seats[s];
            if (c.coming == 0) return;
            int item = c.coming - 1;
            c.coming = 0;
            if (Treats.All[item].Menu == VenueMenu.Tea)
            {
                c.sip = 0;
                sipStart[s] = session.Now;
            }
            else
            {
                c.treat = (byte)(item + 1);
                c.bite = 2;
                treatDue[s] = session.Now + (c.bot ? 7 + treatDice.Next(6) : 0);
            }
            session.Animate(new GameEvent(EventKind.TreatServed, s, null, item, treatFrom[s]));
            if (c.bot) session.Animate(new GameEvent(EventKind.Emote, s, null, 14)); // "Eyvallah"
        }

        bool Bite(int s)
        {
            var c = seats[s];
            if (c.treat == 0 || c.bite == 0 || session.Now < treatDue[s]) return false;
            c.bite--;
            treatDue[s] = session.Now + (c.bite == 0 ? PlateStay : c.bot ? 9 + treatDice.Next(8) : BiteGap);
            return true;
        }

        void WatchTreats()
        {
            bool changed = false;
            for (int s = 0; s < N; s++)
            {
                var c = seats[s];
                if (c.coming > 0 && session.Now >= treatDue[s] && c.treat == 0 || c.coming > 0 && session.Now >= treatDue[s] + TreatWalk) { ServeTreat(s); changed = true; }
                else if (c.treat > 0 && c.coming == 0 && session.Now >= treatDue[s])
                {
                    if (c.bite == 0) { c.treat = 0; changed = true; }          // boş tabak kalkar
                    else if (c.bot && c.prop == PropState.Rest) changed |= Bite(s);
                }
            }
            if (changed) Publish();
        }
    }
}
