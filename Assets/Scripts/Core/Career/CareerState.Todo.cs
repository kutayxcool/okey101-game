using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum TodoKind { Debt, Loan, Order, NewOrders, Seller, Bikers, Pearl, Invite, Story }

    /// <summary>Yapılacaklar listesinin bir satırı. Yeri olan satır haritada da işaretlenir.</summary>
    public sealed class Todo
    {
        public TodoKind Kind;
        public string Title, Note, Goal;                   // Goal: yol tarifinin adı
        public float X, Z;
        public bool Placed, Urgent;
        public int Color;
    }

    // Yapılacaklar: oyuncunun bugünkü işleri, acil olan önde. Kayda bir şey yazmaz, her soruşta yeniden çıkarılır.
    public sealed partial class CareerState
    {
        public List<Todo> Todos()
        {
            var list = new List<Todo>();
            if (!Running) return list;
            Todo Add(TodoKind kind, string title, string note, int color, bool urgent = false)
            {
                var t = new Todo { Kind = kind, Title = title, Note = note, Color = color, Urgent = urgent };
                list.Add(t);
                return t;
            }
            Todo At(Todo t, string goal, float x, float z) { (t.Goal, t.X, t.Z, t.Placed) = (goal, x, z, true); return t; }

            if (!Free && Owed > 0 && DaysLeft <= 3)
                Add(TodoKind.Debt, $"Haftalık borç: {Owed:N0} dolar", DaysLeft == 1 ? "Yarın sabah tahsil edilecek" : $"{DaysLeft} gün kaldı", 0xe0523e, DaysLeft == 1 && Money < Owed);
            if (Loan > 0) Add(TodoKind.Loan, $"Tefeciye borç: {Loan:N0} dolar", LoanDaysLeft == 0 ? "Süresi doldu" : $"{LoanDaysLeft} gün kaldı", 0xe0523e, LoanDaysLeft <= 1);

            // Alınan siparişler, saati yakın olan önde.
            var orders = new List<BuyerOrder>();
            int fresh = 0;
            foreach (var o in PhoneOrders) if (o.taken) orders.Add(o); else if (!OrderLate(o)) fresh++;
            orders.Sort((a, b) => a.until.CompareTo(b.until));
            foreach (var o in orders)
            {
                var b = Buyers[o.buyer];
                int left = o.until - (int)Data.minute;
                At(Add(TodoKind.Order, $"{b.Name}: {o.count} paket {BrewNames[o.brew]}", left < 0 ? "Geç kaldın, yine de bekliyor" : $"Saat {o.until / 60 % 24:00}.{o.until % 60:00} olmadan götür", 0xe8a83a, left < 60), b.Name, b.X, b.Z);
            }

            if (BikersToday && BikerRoom > 0 && Data.minute < BikerTo * 60)
                At(Add(TodoKind.Bikers, $"Motorcular {BikersAt.Name} tarafında", BikersOut ? $"{BikerRoom} paket daha alırlar, saat {BikerTo}.00 olunca giderler" : $"Saat {BikerFrom}.00 gibi gelirler", 0x3aa0b8), BikerClub, BikersAt.X, BikersAt.Z);

            for (int i = 0; i < Sellers.Length; i++)
            {
                if (!Works(i)) continue;
                var d = Turf.sellers[i];
                long cash = d.owed + d.under;
                bool empty = SellerStock(i) == 0;
                if (cash <= 0 && !empty) continue;
                if (!empty && cash < 500) continue;
                var t = Add(TodoKind.Seller, cash > 0 ? $"{Sellers[i].Name}: {cash:N0} dolar hazır" : $"{Sellers[i].Name} mal bekliyor", empty ? "Malı bitti, uğrayıp bırak" : "Uğrayıp hesabı al", 0x4fae6a);
                if (i == Counter) { var s = RichCity.Spots[(int)RichCity.Place.Sweet]; At(t, s.Name, s.X, s.Z); }
                else At(t, Sellers[i].Name, Sellers[i].X, Sellers[i].Z);
            }

            if (Inviter >= 0)
            {
                var s = RichCity.Spots[(int)(InviteVenue switch { CareerVenue.RiskRich => RichCity.Place.Rich, CareerVenue.Beylerbeyi => RichCity.Place.Beylerbeyi, _ => RichCity.Place.Cicek })];
                At(Add(TodoKind.Invite, $"{Buyers[Inviter].Name} seni masaya bekliyor", $"Bir masa kazan, üstüne {InvitePrize:N0} dolar al", 0xb8892e), s.Name, s.X, s.Z);
            }
            if (PearlOffer) At(Add(TodoKind.Pearl, "Siyah İnci anlaşma teklif ediyor", "Açık bir tezgâha uğrayıp konuş", 0x9a5ac8), Venue.RivalName, PearlDoor.X, PearlDoor.Z);
            if (fresh > 0) Add(TodoKind.NewOrders, fresh == 1 ? "Yeni bir sipariş var" : $"{fresh} yeni sipariş var", "Telefonda Müşteriler'den al", 0x5b8fd8);
            if (Running && !StoryDone && Story.step == 1) Add(TodoKind.Story, Chapter.Goal, Chapter.Place, 0xc8703a);
            return list;
        }

        // Anlaşma için ilk açık tezgâh.
        PearlMan PearlDoor { get { for (int q = 0; q < QuarterCount; q++) if (StandOpen((Quarter)q)) return PearlMen[q]; return PearlMen[0]; } }
    }
}
