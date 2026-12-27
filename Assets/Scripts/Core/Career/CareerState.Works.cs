using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Malın pişirildiği yer. Sırası kayıttaki bit sırasıdır.</summary>
    public enum CraftPlace { Kitchen, Cage, Sweet, Works }

    public readonly struct CraftSite
    {
        public readonly string Name, Line;
        public readonly int Price, Fame, Packs, Room;   // Packs: bir partiden çıkan paket; Room: zulaya kattığı yer
        public CraftSite(string name, int price, int fame, int packs, int room, string line) => (Name, Price, Fame, Packs, Room, Line) = (name, price, fame, packs, room, line);
    }

    public readonly struct BagKind
    {
        public readonly string Name;
        public readonly int Room, Price;
        public BagKind(string name, int room, int price) => (Name, Room, Price) = (name, room, price);
    }

    // Küçükten büyüğe dört üretim yeri, hepsinin ortak zulası, elde taşınan çanta ve imalathanenin ustası.
    public sealed partial class CareerState
    {
        public const int ForemanWage = 250, ForemanBatches = 2, ForemanGrade = 1;

        /// <summary>CraftPlace sırasıyla. Büyük ocak aynı malzemeden daha çok paket çıkarır.</summary>
        public static readonly CraftSite[] CraftSites =
        {
            new CraftSite("Evin mutfağı", 0, 0, 8, 48, "Tek tencere, küçük tezgâh."),
            new CraftSite("Depodaki kafes", 9000, 12, 12, 48, "Kimsenin sormadığı bir köşe, iki göz ocak."),
            new CraftSite("Eski Şekerci", 38000, 30, 16, 72, "Tuğla ocak, mermer tezgâh, caddeye bakan vitrin."),
            new CraftSite("İmalathane", 120000, 55, 24, 144, "Dört kazan, paketleme bandı ve kendi ustası."),
        };

        /// <summary>Çantalar küçükten büyüğe; her biri bir öncekinin yerine geçer.</summary>
        public static readonly BagKind[] Satchels =
        {
            new BagKind("Bez torba", 12, 0), new BagKind("Sırt çantası", 20, 1200), new BagKind("Kurye çantası", 32, 5000), new BagKind("Gizli gözlü bavul", 44, 18000),
        };

        // ---------- Yerler ----------

        public bool HasSite(CraftPlace p) => p == CraftPlace.Kitchen || (Craft.places >> (int)p & 1) == 1;
        public bool SiteOpen(CraftPlace p) => Data.fame >= CraftSites[(int)p].Fame;
        public int SiteCount { get { int n = 0; for (int i = 0; i < CraftSites.Length; i++) if (HasSite((CraftPlace)i)) n++; return n; } }
        /// <summary>Zula hepsinde aynıdır; her yeni yer rafını ekler.</summary>
        public int StashRoom { get { int n = 0; for (int i = 0; i < CraftSites.Length; i++) if (HasSite((CraftPlace)i)) n += CraftSites[i].Room; return n; } }

        public bool BuySite(CraftPlace p)
        {
            int cost = CraftSites[(int)p].Price;
            if (!Running || HasSite(p) || !SiteOpen(p) || Data.money < cost) return false;
            Note("Nakit");
            Data.money -= cost;
            Note("Üretim yeri");
            Craft.places |= 1 << (int)p;
            return true;
        }

        // ---------- Çanta ----------

        /// <summary>Üstümüzdeki mal. Müşteriye, toptancıya ve adamlara yalnız çantadan verilir.</summary>
        public IReadOnlyList<Packs> Carry => Craft.bag;
        public int CarryCount { get { int n = 0; foreach (var p in Craft.bag) n += p.count; return n; } }
        public int CarryRoom => Satchels[Craft.satchel].Room;
        public int Satchel => Craft.satchel;
        public Packs Carried(int recipe, int grade) => Craft.bag.Find(o => o.recipe == recipe && o.grade == grade);

        /// <summary>Zuladan çantaya; yer kadar. Dönen: geçen paket.</summary>
        public int Load(int recipe, int grade, int count)
        {
            var p = Craft.stock.Find(o => o.recipe == recipe && o.grade == grade);
            count = p == null ? 0 : Math.Min(count, Math.Min(p.count, CarryRoom - CarryCount));
            if (!Running || count < 1) return 0;
            Move(Craft.stock, recipe, grade, -count);
            Move(Craft.bag, recipe, grade, count);
            return count;
        }

        /// <summary>Çantadan zulaya; yer kadar.</summary>
        public int Unload(int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            count = p == null ? 0 : Math.Min(count, Math.Min(p.count, StashRoom - StockCount));
            if (!Running || count < 1) return 0;
            Move(Craft.bag, recipe, grade, -count);
            Move(Craft.stock, recipe, grade, count);
            return count;
        }

        public bool BuySatchel()
        {
            int next = Craft.satchel + 1;
            if (!Running || next >= Satchels.Length || Data.money < Satchels[next].Price) return false;
            Note("Nakit");
            Data.money -= Satchels[next].Price;
            Note("Çanta");
            Craft.satchel = next;
            return true;
        }

        internal int Shelve(List<Packs> to, int room, int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            count = p == null ? 0 : Math.Min(count, Math.Min(p.count, room));
            if (!Running || count < 1) return 0;
            Move(Craft.bag, recipe, grade, -count);
            Move(to, recipe, grade, count);
            return count;
        }
        internal int Unshelve(List<Packs> from, int recipe, int grade, int count)
        {
            var p = from.Find(o => o.recipe == recipe && o.grade == grade);
            count = p == null ? 0 : Math.Min(count, Math.Min(p.count, CarryRoom - CarryCount));
            if (!Running || count < 1) return 0;
            Move(from, recipe, grade, -count);
            Move(Craft.bag, recipe, grade, count);
            return count;
        }

        // Paket ekler ya da eksiltir; biten sıra silinir.
        static void Move(List<Packs> list, int recipe, int grade, int by)
        {
            var p = list.Find(o => o.recipe == recipe && o.grade == grade);
            if (p == null) list.Add(p = new Packs { recipe = recipe, grade = grade });
            p.count += by;
            if (p.count <= 0) list.Remove(p);
        }

        bool TakeCarried(int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            if (p == null || count < 1 || p.count < count) return false;
            Move(Craft.bag, recipe, grade, -count);
            return true;
        }

        // ---------- Usta ----------

        /// <summary>Ustanın pişirdiği tarif; −1: boşta.</summary>
        public int ForemanRecipe => Craft.foreman - 1;
        /// <summary>Bu sabah ustanın rafa koyduğu paket ve durduysa nedeni.</summary>
        public int ForemanMade => Craft.foremanMade;
        public string ForemanStop => string.IsNullOrEmpty(Craft.foremanStop) ? null : Craft.foremanStop;

        /// <summary>Usta kaçak iş yapmaz, saksıda yetişen malzemeyi de kendi bulamaz.</summary>
        public bool ForemanCan(int recipe)
        {
            var r = Craft.book[recipe];
            return !r.hot && r.wrap == 0 && !GrownOnly((Brew)r.brew) && !Array.Exists(r.mix, m => m >= FirstGrown);
        }

        public bool SetForeman(int recipe)
        {
            if (!Running || !HasSite(CraftPlace.Works) || recipe < -1 || recipe >= Craft.book.Count || recipe >= 0 && !ForemanCan(recipe)) return false;
            Craft.foreman = recipe + 1;
            return true;
        }

        /// <summary>Ustanın bir partisinin malzeme gideri: liste fiyatından.</summary>
        public int ForemanCost(int recipe)
        {
            var r = Craft.book[recipe];
            int n = BrewCost[r.brew];
            foreach (int m in r.mix) n += Extras[m].Price;
            return n;
        }

        // Sabah: usta yevmiyesini alır, seçilen tariften iki parti pişirir. Para ya da yer yetmezse durur.
        void WorksMorning()
        {
            var c = Craft;
            (c.foremanMade, c.foremanStop) = (0, "");
            if (!HasSite(CraftPlace.Works) || c.foreman < 1) return;
            int recipe = c.foreman - 1, cost = ForemanCost(recipe), packs = CraftSites[(int)CraftPlace.Works].Packs;
            if (Data.money < ForemanWage + cost) { c.foremanStop = "Yevmiyeyi ve malzemeyi karşılayacak para yok."; return; }
            Note("Nakit");
            Data.money -= ForemanWage;
            for (int i = 0; i < ForemanBatches; i++)
            {
                if (StockCount + packs > StashRoom) { c.foremanStop = "Zula doldu."; break; }
                if (Data.money < cost) { c.foremanStop = "Malzeme parası bitti."; break; }
                Data.money -= cost;
                Move(c.stock, recipe, ForemanGrade, packs);
                c.book[recipe].made += packs;
                c.foremanMade += packs;
            }
            Note("İmalathane");
        }
    }
}
