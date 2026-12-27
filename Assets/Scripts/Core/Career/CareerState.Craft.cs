using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Elle yapılan malın ailesi.</summary>
    public enum Brew { Tea, Coffee, Lokum, Candy, Tobacco }

    /// <summary>Malın yiyende ve içende bıraktığı tuhaf hâl. Sırası kayıttaki bit sırasıdır; yalnız sona eklenir.</summary>
    public enum Trip { Feather, Tiny, Giant, Rainbow, Slow, Giggle, Upside, Meow, Glitter, Disco, Hiccup, Bouncy, Eagle, Dragon, Frost, Retro, Bubble, Deep, Snore, Gossip, Tickle }

    /// <summary>Bulunmuş tarif: ana malzeme, katılanlar, ortaya çıkan hâller ve bizim koyduğumuz ad.</summary>
    [Serializable]
    public sealed class Recipe
    {
        public string name;
        public int brew;
        public int[] mix = new int[0];
        public int trips;           // Trip bitleri
        public int made;            // bugüne dek yapılan paket
        public bool hot;            // kaçak ana malzemeden: ayrı tarif sayılır
        public int wrap;            // Pack: kavanozlu ve kutulu mal deftere ayrı yazılır, sayfada görünmez
    }

    /// <summary>Aynı tariften, aynı kalitede duran paketler.</summary>
    [Serializable]
    public sealed class Packs { public int recipe, grade, count; }

    [Serializable]
    public sealed class CraftData
    {
        public List<Recipe> book = new List<Recipe>();
        public List<Packs> stock = new List<Packs>();
        public int[] shelf;         // malzemeler, Extras sırasıyla
        public int[] leaf;          // ana malzemeler, Brew sırasıyla
        public int[] skill;         // Brew sırasıyla yapılan parti
        public int trips;           // şu an üstümüzdeki hâller
        public float tripDay, tripEnd; // hâllerin bittiği an: gün ve dakika
        public int tasted;          // bir kez olsun denenmiş hâller
        public int soldDay = -1, sold; // toptancıya bugün bırakılan
        public int places;          // alınan üretim yerleri, CraftPlace bitleri
        public int satchel;         // çantanın boyu, Satchels sırasıyla
        public List<Packs> bag = new List<Packs>();   // üstümüzdeki mal
        public int foreman, foremanMade; // ustanın tarifi (sıra + 1) ve bu sabahki işi
        public string foremanStop;
        public GardenData garden;   // saksılar, tohumlar, yardımcılar
    }

    public readonly struct TripInfo
    {
        public readonly string Name, Feel;
        public readonly float Worth;        // paketin fiyatına kattığı pay
        public readonly int Color;
        public TripInfo(string name, string feel, float worth, int color) => (Name, Feel, Worth, Color) = (name, feel, worth, color);
    }

    public readonly struct Extra
    {
        public readonly string Name;
        public readonly int Price, Fame, Color;
        public readonly Trip Gives;
        /// <summary>Kapta bu hâl varsa malzeme onu başka bir hâle çevirir.</summary>
        public readonly (Trip from, Trip to)[] Turns;
        public Extra(string name, int price, int fame, int color, Trip gives, params (Trip, Trip)[] turns) => (Name, Price, Fame, Color, Gives, Turns) = (name, price, fame, color, gives, turns);
    }

    // Üretim: çay ve kahve harmanı, lokum ve şeker. Katılan her malzeme bir hâl ekler, kaptaki bazı hâlleri de çevirir; tarif böyle keşfedilir.
    public sealed partial class CareerState
    {
        public const int CookMinutes = 20;
        public const int MostMix = 5, MostTrips = 5, BatchPacks = 8, TripMinutes = 25, WholesalePerDay = 16, Grades = 4;
        public const float WholesaleShare = .6f;

        public static readonly string[] BrewNames = { "Çay harmanı", "Kahve harmanı", "Lokum", "Akide şekeri", "Tütün harmanı" };
        public static readonly string[] BrewLeaves = { "Çay yaprağı", "Çiğ kahve", "Lokum hamuru", "Şeker şurubu", "Tütün yaprağı" };
        public static readonly int[] BrewCost = { 90, 130, 170, 150, 160 };      // bir partilik ana malzeme
        public static readonly int[] BrewPrice = { 40, 55, 70, 62, 66 };        // hâlsiz, orta kalite paketin satış fiyatı
        public static readonly int[] BrewFame = { 0, 10, 20, 30, 20 };
        public static readonly string[] GradeNames = { "Sıradan", "İyi", "Usta işi", "Efsane" };
        public static readonly float[] GradeWorth = { .8f, 1, 1.25f, 1.6f };

        /// <summary>Trip sırasıyla: adı, denenince olan ve paketin fiyatına kattığı pay.</summary>
        public static readonly TripInfo[] Trips =
        {
            new TripInfo("Kuş Gibi", "Ayakların yere zor değer, koşar gibi yürürsün", .28f, 0x9fd8ff),
            new TripInfo("Cüce", "Boyun diz hizasına iner, dünya devleşir", .30f, 0xc8a070),
            new TripInfo("Dev", "Tavana değersin, herkes aşağıda kalır", .34f, 0x7a9a5a),
            new TripInfo("Gökkuşağı", "Renkler durmadan yer değiştirir", .40f, 0xff7ad0),
            new TripInfo("Ağır Çekim", "Başını çevirmen bile film gibi yavaşlar", .22f, 0xe0b040),
            new TripInfo("Kahkaha", "Olmadık yerde gülme tutar", .18f, 0xffd23a),
            new TripInfo("Baş Aşağı", "Dünya tepetaklak döner", .46f, 0xb070ff),
            new TripInfo("Miyav", "Konuşunca miyavlarsın, sokağın kedileri peşine düşer", .36f, 0xffa860),
            new TripInfo("Simli", "Attığın her adımda sim dökülür", .32f, 0xffe89a),
            new TripInfo("Disko", "Işıklar senin için yanıp söner", .42f, 0xff5a8a),
            new TripInfo("Hıçkırık", "Üç adımda bir hık", .10f, 0x8ad0a0),
            new TripInfo("Zıpzıp", "Yürüdükçe zıplarsın", .26f, 0x70e070),
            new TripInfo("Kartal Göz", "Kayıp taşlar ve boş şişeler uzaktan parlar", .38f, 0xd8a048),
            new TripInfo("Ejderha", "Nefesin alev alev çıkar", .50f, 0xff5a2a),
            new TripInfo("Buz Gibi", "Ağzından buhar çıkar, kenarlar buz tutar", .20f, 0xa0e8ff),
            new TripInfo("Eski Film", "Her şey siyah beyaz, çizik çizik", .24f, 0xb8b0a0),
            new TripInfo("Baloncuk", "Ağzından köpük köpük baloncuk çıkar", .30f, 0xc0f0ff),
            new TripInfo("Su Altı", "Sesler boğuklaşır, dünya dalgalanır", .33f, 0x4090d0),
            new TripInfo("Horultu", "Gözlerin kapanır, ayakta horlarsın", .27f, 0x7a86c0),
            new TripInfo("Dedikodu", "Mahallede kim ne demiş, hepsi kulağına gelir", .35f, 0xc070d0),
            new TripInfo("Gıdık", "Yer ayağını gıdıklar, hoplayıp durursun", .29f, 0x9ae05a)
        };

        /// <summary>Katılan malzemeler. Sırası kayıttaki sıradır; yalnız sona eklenir.</summary>
        public static readonly Extra[] Extras =
        {
            new Extra("Nane", 20, 0, 0x4aa85a, Trip.Frost, (Trip.Dragon, Trip.Bubble), (Trip.Slow, Trip.Feather)),
            new Extra("Limon", 20, 0, 0xf2e04a, Trip.Bouncy, (Trip.Frost, Trip.Glitter), (Trip.Hiccup, Trip.Giggle)),
            new Extra("Bal", 30, 0, 0xe0a030, Trip.Slow, (Trip.Bouncy, Trip.Giant), (Trip.Giggle, Trip.Retro)),
            new Extra("Zencefil", 25, 0, 0xd8b078, Trip.Hiccup, (Trip.Frost, Trip.Dragon), (Trip.Retro, Trip.Upside)),
            new Extra("Tarçın", 30, 0, 0x9a5228, Trip.Dragon, (Trip.Slow, Trip.Disco), (Trip.Bubble, Trip.Rainbow)),
            new Extra("Gazoz", 25, 0, 0xd8ecf0, Trip.Giggle, (Trip.Tiny, Trip.Bubble), (Trip.Dragon, Trip.Hiccup)),
            new Extra("Gül suyu", 40, 5, 0xf0a0b8, Trip.Retro, (Trip.Giggle, Trip.Glitter), (Trip.Giant, Trip.Slow)),
            new Extra("Damla sakızı", 45, 5, 0xf4f0e0, Trip.Bubble, (Trip.Hiccup, Trip.Bouncy), (Trip.Retro, Trip.Deep)),
            new Extra("Kakule", 45, 10, 0x8ab070, Trip.Feather, (Trip.Giant, Trip.Upside), (Trip.Glitter, Trip.Rainbow)),
            new Extra("Karanfil", 35, 10, 0x6a3a22, Trip.Tiny, (Trip.Feather, Trip.Meow), (Trip.Disco, Trip.Retro)),
            new Extra("Antep fıstığı", 60, 15, 0x9ab84a, Trip.Giant, (Trip.Tiny, Trip.Eagle), (Trip.Bubble, Trip.Feather)),
            new Extra("Havuç özü", 40, 15, 0xf08a2a, Trip.Eagle, (Trip.Upside, Trip.Giant), (Trip.Deep, Trip.Glitter)),
            new Extra("Deniz tuzu", 35, 20, 0xe8ecf0, Trip.Deep, (Trip.Bubble, Trip.Frost), (Trip.Meow, Trip.Giggle)),
            new Extra("Hindistan cevizi", 60, 25, 0xf4ece0, Trip.Upside, (Trip.Deep, Trip.Disco), (Trip.Bouncy, Trip.Tiny)),
            new Extra("Kedi otu", 65, 30, 0x7a9a6a, Trip.Meow, (Trip.Eagle, Trip.Bouncy), (Trip.Rainbow, Trip.Glitter)),
            new Extra("Acı biber", 55, 35, 0xd02a1a, Trip.Disco, (Trip.Glitter, Trip.Dragon), (Trip.Meow, Trip.Upside)),
            new Extra("Safran", 110, 45, 0xe06a10, Trip.Glitter, (Trip.Disco, Trip.Rainbow), (Trip.Frost, Trip.Eagle)),
            new Extra("Mavi kelebek çiçeği", 120, 55, 0x4a50c8, Trip.Rainbow, (Trip.Dragon, Trip.Disco), (Trip.Slow, Trip.Deep)),
            // Bundan sonrakiler satılmaz, yalnız saksıda yetişir (FirstGrown).
            new Extra("Adaçayı", 40, 5, 0x92b9a3, Trip.Retro, (Trip.Bouncy, Trip.Slow), (Trip.Disco, Trip.Frost)),
            new Extra("Mantar", 60, 15, 0xc8ab95, Trip.Tiny, (Trip.Giant, Trip.Upside), (Trip.Feather, Trip.Rainbow)),
            new Extra("Fısıldayan Nane", 70, 20, 0x48af84, Trip.Frost, (Trip.Deep, Trip.Gossip), (Trip.Hiccup, Trip.Meow)),
            new Extra("Horlayan Kaktüs", 75, 30, 0x82a244, Trip.Snore, (Trip.Slow, Trip.Giant), (Trip.Dragon, Trip.Bubble)),
            new Extra("Gıdıklanan Fesleğen", 90, 40, 0x87ca51, Trip.Tickle, (Trip.Giggle, Trip.Disco), (Trip.Snore, Trip.Bouncy)),
            new Extra("Dedikoducu Kekik", 110, 60, 0xb580ca, Trip.Gossip, (Trip.Retro, Trip.Eagle), (Trip.Tickle, Trip.Rainbow))
        };

        /// <summary>Bu sıradan sonraki katkılar satılmaz, saksıda yetişir.</summary>
        public const int FirstGrown = 18;
        /// <summary>Ana malzemesi satılmayan aile: yaprağı yalnız saksıdan gelir.</summary>
        public static bool GrownOnly(Brew brew) => brew == Brew.Tobacco;

        CraftData Craft
        {
            get
            {
                var c = Data.craft ??= new CraftData();
                Fill(ref c.shelf, Extras.Length);
                Fill(ref c.leaf, BrewNames.Length);
                Fill(ref c.skill, BrewNames.Length);
                c.book ??= new List<Recipe>();
                c.stock ??= new List<Packs>();
                c.bag ??= new List<Packs>();
                return c;
            }
        }
        public IReadOnlyList<Recipe> RecipeBook => Craft.book;
        public IReadOnlyList<Packs> Stock => Craft.stock;
        public int StockCount { get { int n = 0; foreach (var p in Craft.stock) n += p.count; return n; } }
        public int Shelf(int extra) => Craft.shelf[extra];
        public int Leaves(Brew brew) => Craft.leaf[(int)brew];
        public bool ExtraOpen(int extra) => Data.fame >= Extras[extra].Fame;
        public bool BrewOpen(Brew brew) => Data.fame >= BrewFame[(int)brew];

        /// <summary>Kaptaki hâller: malzemeler sırayla girer, her biri önce var olanları çevirir, sonra kendi hâlini ekler.</summary>
        public static int Mix(Brew brew, IReadOnlyList<int> mix)
        {
            int on = 0;
            foreach (int i in mix)
            {
                var e = Extras[i];
                int was = on;
                foreach (var (from, to) in e.Turns)
                {
                    // İki hâl aynı yerde birleşmez: hedef zaten varsa dönüşüm olmaz.
                    if ((was >> (int)from & 1) == 0 || (on >> (int)to & 1) == 1) continue;
                    on = on & ~(1 << (int)from) | 1 << (int)to;
                }
                if (CountTrips(on) < MostTrips) on |= 1 << (int)e.Gives;
            }
            return on;
        }

        public static int CountTrips(int mask) { int n = 0; for (; mask != 0; mask &= mask - 1) n++; return n; }

        /// <summary>Paketin tezgâhtaki fiyatı; beşin katıdır.</summary>
        public static int PackPrice(Brew brew, int trips, int grade)
        {
            float k = 1;
            for (int i = 0; i < Trips.Length; i++) if ((trips >> i & 1) == 1) k += Trips[i].Worth;
            return Math.Max(5, (int)Math.Round(BrewPrice[(int)brew] * k * GradeWorth[grade] / 5) * 5);
        }
        public int PackPrice(Packs p)
        {
            var r = Craft.book[p.recipe];
            float price = PackPrice((Brew)r.brew, r.trips, p.grade) * WrapWorth[r.wrap] * (r.hot ? HotWorth : 1);
            return (int)Math.Round(price / 5) * 5;
        }

        // ---------- Malzeme ----------

        /// <summary>Katkının fiyatı: aktarda liste fiyatı, kuryeyle eve gelince dörtte bir fazlası.</summary>
        public int ExtraPrice(int extra, bool courier = false) => courier ? (Extras[extra].Price * 5 / 4 + 4) / 5 * 5 : Extras[extra].Price;

        public bool BuyExtra(int extra, int count = 1, bool courier = false)
        {
            long cost = (long)ExtraPrice(extra, courier) * count;
            if (!Running || count < 1 || extra >= FirstGrown || !ExtraOpen(extra) || Data.money < cost) return false;
            Note("Nakit");
            Data.money -= cost;
            Note("Malzeme");
            Craft.shelf[extra] += count;
            return true;
        }

        public bool BuyLeaves(Brew brew, int count = 1)
        {
            int cost = BrewCost[(int)brew] * count;
            if (!Running || count < 1 || GrownOnly(brew) || !BrewOpen(brew) || Data.money < cost) return false;
            Note("Nakit");
            Data.money -= cost;
            Note("Malzeme");
            Craft.leaf[(int)brew] += count;
            return true;
        }

        // ---------- Ocak ----------

        public bool CanCook(Brew brew, IReadOnlyList<int> mix, out string reason, CraftPlace place = CraftPlace.Kitchen, bool hot = false)
        {
            reason = null;
            if ((hot ? Hot.leaf : Craft.leaf)[(int)brew] < 1) reason = $"{BrewLeaves[(int)brew]} kalmadı.";
            else if (mix.Count > MostMix) reason = "Kap doldu.";
            else if (!HasSite(place)) reason = "Burası henüz senin değil.";
            else if (StockCount + CraftSites[(int)place].Packs > StashRoom) reason = "Zula dolu: önce mal sat.";
            else
                for (int i = 0; i < Extras.Length && reason == null; i++)
                {
                    int n = 0;
                    foreach (int m in mix) if (m == i) n++;
                    if (n > Craft.shelf[i]) reason = $"{Extras[i].Name} yetmiyor.";
                }
            return Running && reason == null;
        }

        /// <summary>Mini oyunun puanı (0–1) kaliteyi verir; ustalık biraz yardım eder. Geçilen iş sıradan çıkar.</summary>
        public int GradeOf(Brew brew, float score, bool hot = false)
        {
            // Evde özenle yetişen yaprak da kaliteyi yükseltir.
            float k = score + Math.Min(.12f, Craft.skill[(int)brew] * .01f) + (hot ? 0 : LeafGood(brew) * .07f);
            return k >= .92f ? 3 : k >= .7f ? 2 : k >= .4f ? 1 : 0;
        }

        /// <summary>Partiyi pişirir: malzeme gider, yerin ocağı kadar paket zulaya girer. Dönen: tarifin sırası; yeni bulunduysa fresh doğrudur.</summary>
        public int Cook(Brew brew, IReadOnlyList<int> mix, float score, out bool fresh, CraftPlace place = CraftPlace.Kitchen, bool hot = false)
        {
            fresh = false;
            if (!CanCook(brew, mix, out _, place, hot)) return -1;
            var c = Craft;
            int grade = GradeOf(brew, score, hot);
            if (!hot) UseLeaf(brew);
            (hot ? Hot.leaf : c.leaf)[(int)brew]--;
            foreach (int m in mix) c.shelf[m]--;
            int id = c.book.FindIndex(r => r.brew == (int)brew && r.hot == hot && r.wrap == 0 && Same(r.mix, mix));
            if (id < 0)
            {
                fresh = true;
                id = c.book.Count;
                var copy = new int[mix.Count];
                for (int i = 0; i < copy.Length; i++) copy[i] = mix[i];
                c.book.Add(new Recipe { brew = (int)brew, mix = copy, trips = Mix(brew, mix), hot = hot, name = (hot ? "Kaçak " : "") + Suggest(brew, Mix(brew, mix)) });
            }
            int packs = CraftSites[(int)place].Packs;
            c.book[id].made += packs;
            c.skill[(int)brew]++;
            Move(c.stock, id, grade, packs);
            return id;
        }

        static bool Same(int[] a, IReadOnlyList<int> b)
        {
            if (a.Length != b.Count) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        bool TakePacks(int recipe, int grade, int count)
        {
            var p = Craft.stock.Find(o => o.recipe == recipe && o.grade == grade);
            if (p == null || p.count < count) return false;
            Move(Craft.stock, recipe, grade, -count);
            return true;
        }

        /// <summary>Ad konmamış tarife önerilen ad: en değerli hâlin adı ve malın ailesi.</summary>
        public static string Suggest(Brew brew, int trips)
        {
            int best = -1;
            for (int i = 0; i < Trips.Length; i++) if ((trips >> i & 1) == 1 && (best < 0 || Trips[i].Worth > Trips[best].Worth)) best = i;
            return best < 0 ? BrewNames[(int)brew] : $"{Trips[best].Name} {BrewShort[(int)brew]}";
        }
        static readonly string[] BrewShort = { "Çay", "Kahve", "Lokum", "Akide", "Tütün" };

        public bool NameRecipe(int recipe, string name)
        {
            name = (name ?? "").Trim();
            if (recipe < 0 || recipe >= Craft.book.Count || name.Length < 2) return false;
            var r = Craft.book[recipe];
            name = name.Length > 24 ? name.Substring(0, 24).TrimEnd() : name;
            foreach (var o in Craft.book) if (o.brew == r.brew && o.hot == r.hot && Same(o.mix, r.mix)) o.name = name; // kavanozlu ve kutulu hâli de
            return true;
        }

        // ---------- Deneme ----------

        float Now => Data.day * 1440f + Data.minute;
        /// <summary>Üstümüzdeki hâller; süresi dolduysa 0.</summary>
        public int TripsNow => Craft.trips != 0 && Now < Craft.tripDay * 1440f + Craft.tripEnd ? Craft.trips : 0;
        public bool Feels(Trip t) => (TripsNow >> (int)t & 1) == 1;
        /// <summary>Hâllerin bitmesine kalan oyun dakikası.</summary>
        public float TripLeft => TripsNow == 0 ? 0 : Craft.tripDay * 1440f + Craft.tripEnd - Now;
        public int Tasted => Craft.tasted;

        /// <summary>Çantadan, orada yoksa zuladan bir paket denenir: hâlleri üstümüze geçer. Dönen: yeni öğrenilen hâller, deneme olmadıysa -1.</summary>
        public int Taste(int recipe, int grade)
        {
            if (!Running || !TakeCarried(recipe, grade, 1) && !TakePacks(recipe, grade, 1)) return -1;
            var c = Craft;
            var r = c.book[recipe];
            c.trips = r.trips;
            (c.tripDay, c.tripEnd) = (Data.day, Data.minute + TripMinutes);
            int fresh = r.trips & ~c.tasted;
            c.tasted |= r.trips;
            Take((Brew)r.brew is Brew.Lokum or Brew.Candy ? 8 : 0, (Brew)r.brew is Brew.Tea or Brew.Coffee ? 12 : 0, 0);
            return fresh;
        }

        public void Sober() => Craft.trips = 0;

        // ---------- Satış ----------

        /// <summary>Toptancı günde on altı paket alır, tezgâh fiyatının yüzde altmışını verir.</summary>
        public int WholesaleLeft => Craft.soldDay == Data.day ? WholesalePerDay - Craft.sold : WholesalePerDay;
        public int WholesalePrice(Packs p) => Math.Max(5, (int)Math.Round(PackPrice(p) * WholesaleShare / 5) * 5);

        public int SellWholesale(int recipe, int grade, int count)
        {
            var p = Carried(recipe, grade);
            if (!Running || p == null || IsHot(recipe)) return 0; // toptancı fatura ister
            count = Math.Min(count, Math.Min(p.count, WholesaleLeft));
            if (count < 1) return 0;
            int pay = WholesalePrice(p) * count;
            TakeCarried(recipe, grade, count);
            if (Craft.soldDay != Data.day) (Craft.soldDay, Craft.sold) = (Data.day, 0);
            Craft.sold += count;
            Note("Nakit");
            Data.money += pay;
            Note("El emeği");
            return pay;
        }
    }
}
