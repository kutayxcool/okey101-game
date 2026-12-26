using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Oyuncunun mekânları: satın alma, saatle birlikte yürüme, sabah hesabı ve haciz.
    public sealed partial class CareerState
    {
        List<Venue> venues;
        Random venueLuck = new Random();

        /// <summary>Denemelerde aynı günü yeniden oynatmak için.</summary>
        public void SeedVenues(int seed) { venueLuck = new Random(seed); venues = null; }

        public IReadOnlyList<Venue> Venues
        {
            get
            {
                if (venues != null) return venues;
                Data.venues ??= new List<VenueData>();
                venues = new List<Venue>();
                foreach (var v in Data.venues) venues.Add(new Venue(v, this, venueLuck));
                return venues;
            }
        }

        public Venue VenueOf(VenueKind kind)
        {
            foreach (var v in Venues) if (v.Kind == kind) return v;
            return null;
        }

        public bool CanBuyVenue(VenueKind kind, out string reason)
        {
            reason = !Running ? "Kariyer bitti."
                : (int)kind >= VenueSpec.All.Length ? "Burası henüz satılık değil."
                : VenueOf(kind) != null ? "Zaten bir tane işletiyorsun."
                : !PhoneModel.Smart ? "Dükkân işleri telefondan yürür. Önce akıllı bir telefon al."
                : Data.money < VenueSpec.All[(int)kind].Price ? $"Bu iş {VenueSpec.All[(int)kind].Price:N0} ister." : null;
            return reason == null;
        }

        /// <summary>Dükkânı devralır: birkaç masa, biraz stok ve kapalı bir kepenkle.</summary>
        public Venue BuyVenue(VenueKind kind, int shop, int title, out string reason)
        {
            if (!CanBuyVenue(kind, out reason)) return null;
            var spec = VenueSpec.All[(int)kind];
            shop = Math.Max(0, Math.Min(spec.Shops.Length - 1, shop));
            Note("Nakit");
            Data.money -= spec.Price;
            var data = new VenueData { kind = (int)kind, shop = shop, title = title, boughtDay = Data.day, day = Data.day, clock = Clock24, racketDay = Data.day + 5 };
            if (kind == VenueKind.Kumarhane) { data.house.licence = Data.day + Venue.LicenceDays; data.rating = 55; }
            data.today.ratingWas = (int)data.rating;
            DecorShop.Furnish(data.decor, FirstTables(kind, spec.Shops[shop]), (int)kind);
            _ = Venues;
            Data.venues.Add(data);
            var v = new Venue(data, this, venueLuck);
            Note(v.Name);
            if (kind == VenueKind.Kumarhane)
            {
                venues.Add(v);
                AddFame(80);
                return v;
            }
            // Eski sahibinden kalan mal.
            data.stock[VenueMenu.Tea] = 72;
            data.stock[VenueMenu.Coffee] = data.stock[VenueMenu.Oralet] = data.stock[VenueMenu.Soda] = data.stock[VenueMenu.Gazoz] = 20;
            data.stock[VenueMenu.Simit] = 20;
            if (kind == VenueKind.Kahvehane) data.stock[VenueMenu.Tea] = 144;
            venues.Add(v);
            AddFame(kind == VenueKind.Kahvehane ? 40 : 20);
            return v;
        }

        static List<(float, float)> FirstTables(VenueKind kind, ShopSpec s)
        {
            if (kind == VenueKind.Kumarhane) return new List<(float, float)>();
            float x = s.Split + 1.25f;
            if (kind == VenueKind.Kahvehane) return new List<(float, float)> { (x, -2.2f), (x + 2.9f, -2.2f), (x + 5.8f, -2.2f), (x + 1.4f, -5.4f), (x + 4.4f, -5.4f), (x + 7.4f, -5.4f) };
            return new List<(float, float)> { (x, -2.0f), (x + 2.6f, -3.6f), (x, -4.5f), (x + 2.6f, -6.2f) };
        }

        /// <summary>Saat ilerledikçe çağrılır: mekânlar aynı ana kadar yürür.</summary>
        public void RunVenues()
        {
            Ours(() => { foreach (var v in Venues) v.Run(Clock24); });
        }

        // Günün son saatleri de işlesin: uyuyan oyuncunun dükkânı kapanışa kadar açık kalır.
        void CloseVenues(int endedDay)
        {
            foreach (var v in Venues)
            {
                v.Present = false;
                v.Run(endedDay * 1440f + CloseMinute + 1);
            }
        }

        void VenueMorning()
        {
            foreach (var v in Venues)
            {
                v.D.clock = Clock24;
                v.Morning(Data.day % 7 == 0);
                Do(Deed.Guests, v.D.last.guests);
                Best(Deed.BestDay, v.D.last.sales);
                string report = v.Report();
                if (report != null) Receive(v.Name, report);
            }
        }

        /// <summary>Kıraathane, kahvehane ve kumarhane: üçü de oyuncunun.</summary>
        public bool OwnsAll { get { foreach (VenueKind k in Enum.GetValues(typeof(VenueKind))) if (VenueOf(k) == null && (PartnerIn >> (int)k & 1) == 0) return false; return true; } }
        /// <summary>Büyük final bir kez kutlanır: üç mekân da alınınca.</summary>
        public bool FinaleReady => OwnsAll && Data.finaleDay == 0;
        public bool TakeFinale()
        {
            if (!FinaleReady) return false;
            Data.finaleDay = Data.day + 1;
            AddFame(100);
            // Şehrin patronunun kalan borcu sorulmaz; oyun serbestçe sürer.
            Data.phase = (int)CareerPhase.Free;
            Data.owed = 0;
            RecordScore();
            return true;
        }

        public long VenueWorth { get { long n = 0; foreach (var v in Venues) n += v.Worth; return n; } }
    }
}
