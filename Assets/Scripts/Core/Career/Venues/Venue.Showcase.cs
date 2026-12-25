using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // El emeği vitrini: oyuncunun pişirdiği mal kendi mekânında, gelen müşteriye satılır. Eşya olarak alınıp yerleştirilir.
    public sealed partial class Venue
    {
        public const int CaseRoom = 36;

        public bool HasCase { get { foreach (var i in D.decor.items) if (i.id == DecorShop.Showcase) return true; return false; } }
        public IReadOnlyList<Packs> Case => D.showcase ??= new List<Packs>();
        public int CaseCount { get { int n = 0; foreach (var p in Case) n += p.count; return n; } }
        /// <summary>Oturan müşteri sokaktakinden fazlasını öder; kumarhanede daha da fazlasını.</summary>
        public int CasePrice(Packs p) => Math.Max(5, (int)Math.Round(S.PackPrice(p) * (IsHouse ? 1.5f : 1.2f) / 5) * 5);

        /// <summary>Çantadan vitrine; yer kadar. Kaçak mal vitrine konmaz.</summary>
        public int FillCase(int recipe, int grade, int count) => HasCase && !S.IsHot(recipe) ? S.Shelve(D.showcase ??= new List<Packs>(), CaseRoom - CaseCount, recipe, grade, count) : 0;
        public int EmptyCase(int recipe, int grade, int count) => S.Unshelve(D.showcase ??= new List<Packs>(), recipe, grade, count);

        // Kalkan müşteri ya da dolaşan misafir vitrinden bir paket alır; parası kasaya girer.
        void SellCase()
        {
            var p = D.showcase[luck.Next(D.showcase.Count)];
            int price = CasePrice(p), trips = S.RecipeBook[p.recipe].trips;
            string name = S.RecipeBook[p.recipe].name;
            if (--p.count <= 0) D.showcase.Remove(p);
            D.till += price;
            D.today.sales += price;
            D.today.crafts++;
            D.today.crafted += price;
            Tell(VenueNews.Craft, null, trips, $"Vitrinden bir {name} gitti: {price:N0} dolar kasada.");
        }
    }
}
