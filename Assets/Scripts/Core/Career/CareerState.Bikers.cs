using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Motorcuların mola yeri; Seat grubun ortası, Yaw motorların burnu.</summary>
    public readonly struct BikerStop
    {
        public readonly string Name;
        public readonly float X, Z, Yaw;
        public readonly Quarter Area;
        public BikerStop(string name, float x, float z, float yaw, Quarter area) => (Name, X, Z, Yaw, Area) = (name, x, z, yaw, area);
    }

    [Serializable]
    public sealed class BikerData
    {
        public int day = -1, wish, bought;                 // haber verdikleri gün, o gün aradıkları hâl ve aldıkları paket
        public int visits, total;
        public long paid;
    }

    // Motorcular: üç günde bir şehrin başka bir yerinde mola verir, elden toplu mal alırlar. Pazarlık yoktur; aradıkları hâl varsa fazla öderler.
    public sealed partial class CareerState
    {
        public const int BikerFame = 8, BikerSold = 10, BikerEvery = 3, BikerMost = 16, BikerFrom = 14, BikerTo = 22;
        public const float BikerLove = 1.2f, BikerPlain = .9f;
        public const string BikerClub = "Rüzgâr Kardeşliği";
        public static readonly string[] BikerNames = { "Kartal Rüstem", "Rüzgâr Selda", "Bıyık Cengiz" };

        public static readonly BikerStop[] BikerStops =
        {
            new BikerStop("Sahil Kordonu", 30, RichCity.Coast + 6.2f, 180, Quarter.Sahil),
            new BikerStop("Çınaraltı Meydanı", RichCity.SquareX + 14, RichCity.SquareZ + 27, 0, Quarter.Yokus),
            new BikerStop("Altın Cadde", 72, RichCity.South + 7.4f, 180, Quarter.Altin),
            new BikerStop("Depolar", RichCity.DepotX + 8, RichCity.DepotZ - 3, 90, Quarter.Carsi),
        };

        BikerData Gang => Data.bikers ??= new BikerData();

        public bool BikersKnown => Data.fame >= BikerFame && HandSold >= BikerSold;
        /// <summary>Bugün şehirdeler mi? Sabah haber verirler.</summary>
        public bool BikersToday => Running && Gang.day == Data.day;
        public bool BikersOut { get { int h = (int)Data.minute / 60; return BikersToday && h >= BikerFrom && h < BikerTo; } }
        public int BikerPlace => Data.day / BikerEvery % BikerStops.Length;
        public BikerStop BikersAt => BikerStops[BikerPlace];
        public Trip BikerWish => (Trip)Gang.wish;
        /// <summary>Bugün daha kaç paket alırlar.</summary>
        public int BikerRoom => BikersToday ? Math.Max(0, BikerMost - Gang.bought) : 0;
        public int BikerTotal => Gang.total;

        void BikersMorning()
        {
            if (!BikersKnown || Data.day % BikerEvery != BikerEvery - 1) return;
            var g = Gang;
            var dice = new Random(Data.day * 4513 + 11);
            // Bildiğin tariflerden bir hâl isterler; tarifin yoksa ne bulurlarsa alırlar.
            var known = new List<int>();
            for (int t = 0; t < Trips.Length; t++) foreach (var r in Craft.book) if ((r.trips >> t & 1) == 1) { known.Add(t); break; }
            (g.day, g.bought, g.wish) = (Data.day, 0, known.Count > 0 ? known[dice.Next(known.Count)] : 0);
            g.visits++;
            Receive(BikerClub, $"Bugün {BikersAt.Name} tarafında mola veriyoruz, {BikerFrom}.00 ile {BikerTo}.00 arası oradayız. {Trips[g.wish].Name} hâli olan malı iyi paraya alırız, {BikerMost} paket yeter.");
        }

        public bool BikersLike(Packs p) => (Craft.book[p.recipe].trips >> Gang.wish & 1) == 1;
        /// <summary>Paket başına verdikleri; pazarlık etmezler.</summary>
        public int BikerPrice(Packs p) => Math.Max(5, (int)Math.Round(PackPrice(p) * (BikersLike(p) ? BikerLove : BikerPlain) * SwayWorth(BikersAt.Area) / 5) * 5);

        /// <summary>Çantadan motorculara mal. Dönen ödeme; satılamadıysa 0.</summary>
        public int SellBikers(int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            count = p == null ? 0 : Math.Min(Math.Min(count, p.count), BikerRoom);
            if (!BikersOut || count < 1) return 0;
            var g = Gang;
            int pay = BikerPrice(p) * count;
            TakeCarried(recipe, grade, count);
            Earn(recipe, pay);
            g.bought += count;
            g.total += count;
            g.paid += pay;
            Shoppers.sold += count;
            Spread(BikersAt.Area, Math.Min(4, (count + 1) / 2));
            if (g.bought == BikerMost) AddFame(1);
            return pay;
        }
    }
}
