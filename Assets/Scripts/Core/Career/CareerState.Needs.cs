using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum DishKind { Food, Drink, Bar, Extra }

    /// <summary>Kapıda uygulamasında satılan şey. Food ve Water doyurur, Drunk sarhoşluğa eklenir (eksi: ayıltır).</summary>
    public readonly struct Dish
    {
        public readonly string Name, Note;
        public readonly DishKind Kind;
        public readonly int Price, Food, Water, Drunk;
        public Dish(string name, DishKind kind, int price, int food, int water, int drunk, string note)
        {
            Name = name; Kind = kind; Price = price; Food = food; Water = water; Drunk = drunk; Note = note;
        }
    }

    /// <summary>Sipariş listesi. Sıra kayıt biçimidir: yenisi sona eklenir.</summary>
    public static class Dishes
    {
        public const int Simit = 0, Tost = 1, Soup = 2, Water = 8, Ayran = 9, Soda = 11, Coffee = 12, Beer = 13, SixPack = 14, Cigarettes = 15, Tripe = 16, Energy = 17, Baklava = 18, Cookie = 19, Pill = 20, Tea = 21;
        public static readonly Dish[] All =
        {
            new Dish("Simit", DishKind.Food, 30, 18, 0, 0, "Çıtır, susamlı"),
            new Dish("Kaşarlı tost", DishKind.Food, 90, 32, 0, 0, "Yanında turşu"),
            new Dish("Mercimek çorbası", DishKind.Food, 110, 36, 12, 0, "Limonlu, sıcak"),
            new Dish("Lahmacun ve ayran", DishKind.Food, 160, 46, 22, 0, "İki tane, bol yeşillik"),
            new Dish("Döner dürüm", DishKind.Food, 220, 62, 0, 0, "Bir buçuk porsiyon"),
            new Dish("Karışık pide", DishKind.Food, 280, 74, 0, 0, "Odun ateşinde"),
            new Dish("Adana kebap", DishKind.Food, 420, 95, 0, 0, "Közlenmiş biberle"),
            new Dish("Serpme kahvaltı", DishKind.Food, 350, 80, 25, 0, "Çayı içinde"),
            new Dish("Su", DishKind.Drink, 15, 0, 35, 0, "Yarım litre"),
            new Dish("Ayran", DishKind.Drink, 35, 6, 28, 0, "Köpüklü"),
            new Dish("Gazoz", DishKind.Drink, 40, 0, 24, 0, "Soğuk şişe"),
            new Dish("Sade soda", DishKind.Drink, 30, 0, 26, -6, "Biraz da ayıltır"),
            new Dish("Türk kahvesi", DishKind.Drink, 70, 0, 8, -12, "Ayıltır"),
            new Dish("Soğuk bira", DishKind.Bar, 120, 0, 6, 17, "Şişe; elinde içersin"),
            new Dish("Altılı bira", DishKind.Bar, 600, 0, 0, 0, "Altı şişe, bir şişelik indirimli"),
            new Dish("Sigara paketi", DishKind.Bar, 150, 0, 0, 0, "20 dal; her yerde yakarsın"),
            new Dish("İşkembe çorbası", DishKind.Food, 180, 30, 12, -35, "Sarhoşluğun ilacı"),
            new Dish("Enerji içeceği", DishKind.Extra, 160, 0, 15, 0, "İki saat daha hızlı yürürsün"),
            new Dish("Komşulara baklava", DishKind.Extra, 400, 0, 0, 0, "Kapı kapı dağıtılır: günde bir kez +2 ün"),
            new Dish("Şans kurabiyesi", DishKind.Extra, 60, 6, 0, 0, "İçinden söz çıkar, bazen para"),
            new Dish("Ağrı kesici", DishKind.Extra, 50, 0, 0, 0, "Akşamdan kalmalığı geçirir"),
            new Dish("Çay", DishKind.Drink, 10, 0, 14, -2, "Tavşan kanı"),
            new Dish("Nane limon", DishKind.Drink, 45, 0, 24, -16, "Aktardan, sıcak; ayıltır"),
            new Dish("Zencefil macunu", DishKind.Extra, 130, 12, 0, -28, "Bir kaşığı ayağa kaldırır"),
            new Dish("Kuru yemiş külahı", DishKind.Food, 85, 27, 0, 0, "Leblebi, fındık, kuru üzüm"),
            new Dish("Güllü lokum", DishKind.Food, 70, 24, 0, 0, "Çifte kavrulmuş"),
            new Dish("Fıstıklı lokum", DishKind.Food, 120, 38, 0, 0, "Antep fıstığı bol"),
            new Dish("Akide şekeri", DishKind.Food, 35, 12, 0, 0, "Tarçınlı, karanfilli"),
            new Dish("Demirhindi şerbeti", DishKind.Drink, 60, 4, 42, 0, "Bakır güğümden, buz gibi"),
            new Dish("Peynirli poğaça", DishKind.Food, 40, 21, 0, 0, "Fırından yeni çıktı"),
            new Dish("Ay çöreği", DishKind.Food, 55, 26, 0, 0, "Cevizli, tarçınlı"),
            new Dish("Köy ekmeği", DishKind.Food, 60, 36, 0, 0, "Taş fırından, dumanı üstünde"),
            new Dish("Turşu suyu", DishKind.Drink, 50, 0, 24, -24, "Acılısı dünü unutturur"),
            new Dish("Karışık turşu", DishKind.Food, 65, 16, 6, -8, "Küçük bir kavanoz"),
            new Dish("Midye dolma", DishKind.Food, 90, 28, 0, 0, "On tane, bol limonlu"),
            new Dish("Balık ekmek", DishKind.Food, 150, 47, 0, 0, "Izgara uskumru, soğanlı"),
            new Dish("Maraş dondurması", DishKind.Food, 80, 15, 14, 0, "Külahı kapmak marifet ister")
        };
        /// <summary>Uygulamada satılanlar; çay yalnız ocakta içilir.</summary>
        public static readonly int[] Menu = { 0, 1, 2, 3, 4, 5, 6, 7, 16, 8, 9, 10, 11, 12, 13, 14, 15, 17, 18, 19, 20 };
        public static readonly int[] TeaHouse = { Tea, Coffee, Water, Soda, Simit, Tost };
        public static readonly int[] Bar = { Beer, Water, Soda, Coffee, Tost, Cigarettes };
        /// <summary>Benzinliğin marketi: alınan çantaya girer.</summary>
        public static readonly int[] Market = { Water, Ayran, Energy, Simit, Beer, Cigarettes, Pill };
        /// <summary>Hastanenin eczanesi.</summary>
        public static readonly int[] Chemist = { Pill, Water, Soda, Energy };

        /// <summary>Kapalı Çarşı'nın aktarı ve lokumcusu.</summary>
        public static readonly int[] Herbs = { 22, 23, 24, Tea };
        public static readonly int[] Sweets = { 25, 26, 27, 28 };
        /// <summary>Yokuş mahallesinin fırını ve turşucusu, kordonun satıcıları.</summary>
        public static readonly int[] Bakery = { 29, 30, 31, Simit };
        public static readonly int[] Pickles = { 32, 33, Ayran };
        public static readonly int[] SimitCart = { Simit, 29, Tea };
        public static readonly int[] QuayTea = { Tea, Coffee, 30, Water };
        public static readonly int[] Mussels = { 34 };
        public static readonly int[] FishBread = { 35, 32, Ayran };
        public static readonly int[] IceCream = { 36, Water };

        public static readonly string[] Fortunes =
        {
            "“Zarı değil, masayı seç.”", "“Bugün aldığın çay yarın kapını çalar.”", "“Kalkmasını bilen, oturmasını da bilir.”", "“Kolay rakip yoktur, yorgun rakip vardır.”",
            "“Son taş hep cebinde sanırsın, yerdedir.”", "“Borç uykudan önce kalkar.”", "“Eski dost bir gün masana oturacak.”", "“Aç karnına bahis tutma.”"
        };
    }

    [Serializable]
    public sealed class FoodOrder
    {
        public int[] items = new int[0];
        public int day;
        public float minute;    // kuryenin geleceği an
    }

    [Serializable]
    public sealed class NeedsData
    {
        public float food = 85, water = 85, drunk;
        public int day = -1;                // son hesaplandığı an
        public float minute;
        public float empty;                 // açlık ya da susuzluk sıfırdayken geçen süre
        public bool hangover;
        public float boost;                 // enerji içeceğinin kalan dakikası
        public int leftovers = -1, gift = -1;   // dolaptaki yemek ve komşulara baklava: son yapıldığı gün
        public int smokes, beers;           // cepteki sigara; içilen toplam bira
        public int[] bag = new int[0];
        public List<FoodOrder> orders = new List<FoodOrder>();
    }

    public enum Trouble { None, Faint, PassOut, Beaten }

    // Açlık, susuzluk, sarhoşluk ve kapıya sipariş. Oyunun saatiyle ilerler: tok ve suya kanmış birinin tokluğu 26, suyu 18 saatte biter.
    public sealed partial class CareerState
    {
        public const float FoodPerMinute = 100f / (26 * 60), WaterPerMinute = 100f / (18 * 60), SoberPerMinute = 10f / 60;
        public const int LowNeed = 25, DireNeed = 10, FaintAfter = 240, FaintBill = 750, PassOutLoss = 300, CourierFee = 20, MaxOrders = 2, BagLimit = 24, SmokesPerPack = 20, BoostMinutes = 120;
        public static readonly string[] DrunkNames = { "ayık", "çakırkeyif", "sarhoş", "küfelik", "sızmak üzere" };

        NeedsData Needs => Data.needs ??= new NeedsData();
        public float Food { get { NeedsNow(); return Needs.food; } }
        public float Thirst { get { NeedsNow(); return Needs.water; } }
        public float Drunk { get { NeedsNow(); return Needs.drunk; } }
        /// <summary>0 ayık, 1 çakırkeyif, 2 sarhoş, 3 küfelik, 4 sızmak üzere.</summary>
        public int DrunkStage => Drunk switch { < 12 => 0, < 35 => 1, < 60 => 2, < 85 => 3, _ => 4 };
        public bool Hungover => Needs.hangover;
        public int Smokes => Needs.smokes;
        public IReadOnlyList<FoodOrder> Orders => Needs.orders;
        public int BagCount(int dish) => dish < Needs.bag.Length ? Needs.bag[dish] : 0;
        public int BagTotal { get { int n = 0; foreach (int b in Needs.bag) n += b; return n; } }

        /// <summary>Yürüyüş hızının çarpanı: aç, susuz ya da akşamdan kalma yavaşlar; enerji içeceği hızlandırır.</summary>
        public float WalkSpeed
        {
            get
            {
                float worst = Math.Min(Food, Thirst);
                return (worst < DireNeed ? .74f : worst < LowNeed ? .88f : 1) * (Needs.hangover ? .92f : 1) * (Needs.boost > 0 ? 1.25f : 1) * (HasBook(BookSteps) ? 1.08f : 1);
            }
        }

        // Son bakıştan bu yana geçen oyun süresini işler. Gün değiştiyse sabah ayrıca hesaplanır.
        void NeedsNow()
        {
            var n = Needs;
            if (n.day != Data.day || n.minute > Data.minute) { n.day = Data.day; n.minute = Data.minute; return; }
            float m = Data.minute - n.minute;
            if (m <= 0) return;
            n.minute = Data.minute;
            float floor = InCell ? 20 : 0; // koğuşta tas tas çorba dağıtılır
            float calm = HasBook(BookCalm) ? .8f : 1, food = FoodPerMinute * calm, water = WaterPerMinute * calm;
            // Yalnız sıfırda geçen süre sayılır; uzun bir maçın ya da yolun tamamı değil.
            float dry = InCell ? 0 : m - Math.Min(n.food / food, n.water / water);
            n.food = Math.Max(Math.Min(floor, n.food), n.food - m * food);
            n.water = Math.Max(Math.Min(floor, n.water), n.water - m * water);
            n.drunk = Math.Max(0, n.drunk - m * SoberPerMinute);
            n.boost = Math.Max(0, n.boost - m);
            if (n.hangover && Data.minute >= 12 * 60) n.hangover = false;
            n.empty = n.food <= 0 || n.water <= 0 ? n.empty + Math.Max(0, dry) : 0;
        }

        void NeedsMorning()
        {
            var n = Needs;
            n.hangover = n.drunk >= 45;
            // Evde her zaman bir lokma ekmek, bir bardak su vardır: yeni gün sıfırdan başlamaz.
            n.food = Math.Max(60, n.food - 12);
            n.water = Math.Max(n.hangover ? 45 : 60, n.water - (n.hangover ? 35 : 15));
            n.drunk = n.empty = n.boost = 0;
            n.day = Data.day;
            n.minute = Data.minute;
            foreach (var o in n.orders) { o.day = Data.day; o.minute = Data.minute + 5; }
        }

        void Take(float food, float water, float drunk)
        {
            var n = Needs;
            NeedsNow();
            // Tok karnına içki daha az çarpar.
            if (drunk > 0 && n.food > 60) drunk *= .8f;
            n.food = Math.Min(100, n.food + food);
            n.water = Math.Min(100, n.water + water);
            n.drunk = Math.Max(0, Math.Min(100, n.drunk + drunk));
            if (n.food > 0 && n.water > 0) n.empty = 0;
        }

        /// <summary>Bira şişesinden içilen pay (1: şişenin tamamı).</summary>
        public void DrinkBeer(float part)
        {
            var d = Dishes.All[Dishes.Beer];
            Take(0, d.Water * part, d.Drunk * part);
        }
        public void BeerDone() => Needs.beers++;
        /// <summary>Masadaki çaydan bir yudum.</summary>
        public void SipTea() => Take(0, 2.5f, -.3f);
        public void DrinkTap() => Take(0, 22, -2);

        public bool LeftoversReady => Needs.leftovers != Data.day;
        /// <summary>Dolaptaki ev yemeği: günde bir tabak, bedava.</summary>
        public bool EatLeftovers()
        {
            if (!LeftoversReady) return false;
            Needs.leftovers = Data.day;
            Take(35, 5, 0);
            return true;
        }

        // ---------- Çanta ----------

        void PutInBag(int dish, int count = 1)
        {
            var n = Needs;
            n.bag = Fit(n.bag, Dishes.All.Length);
            if (dish == Dishes.SixPack) { dish = Dishes.Beer; count *= 6; }
            if (dish == Dishes.Cigarettes) { n.smokes += SmokesPerPack * count; return; }
            if (dish == Dishes.Baklava)
            {
                if (n.gift != Data.day) AddFame(2);
                n.gift = Data.day;
                return;
            }
            n.bag[dish] += count;
        }

        /// <summary>Çantadakini yer, içer ya da kullanır; dönen söz ekranda gösterilir. Birayı oyun ele verir (TakeBeer).</summary>
        public string Use(int dish)
        {
            if (BagCount(dish) == 0) return null;
            Needs.bag[dish]--;
            return Consume(dish);
        }

        string Consume(int dish)
        {
            var d = Dishes.All[dish];
            Take(d.Food, d.Water, d.Drunk);
            switch (dish)
            {
                case Dishes.Energy: Needs.boost = BoostMinutes; return "Gözün açıldı: iki saat daha hızlı yürürsün.";
                case Dishes.Pill:
                    bool had = Needs.hangover;
                    Needs.hangover = false;
                    return had ? "Baş ağrın geçti." : "Başın zaten ağrımıyordu.";
                case Dishes.Cookie:
                    int luck = lifeLuck.Next(Dishes.Fortunes.Length * 12);
                    if (luck % 12 == 0)
                    {
                        Note("Nakit");
                        Data.money += 300;
                        Note("Şans kurabiyesi");
                        return "Kurabiyenin içinden katlanmış 300 çıktı!";
                    }
                    return Dishes.Fortunes[luck / 12];
            }
            return d.Food > 0 ? "Afiyet olsun." : d.Drunk < -10 ? "Kafan biraz toparlandı." : "Oh, iyi geldi.";
        }

        public bool TakeBeer()
        {
            if (BagCount(Dishes.Beer) == 0) return false;
            Needs.bag[Dishes.Beer]--;
            return true;
        }
        public bool TakeSmoke()
        {
            if (Needs.smokes == 0) return false;
            Needs.smokes--;
            return true;
        }

        // ---------- Tezgâh: çay ocağı ve bar ----------

        public bool CanBuyDish(int dish, out string reason, bool pack = false)
        {
            reason = Data.money < Dishes.All[dish].Price ? "Paran yetmiyor." : pack && dish != Dishes.Cigarettes && BagTotal >= BagLimit ? "Çantanda yer kalmadı." : null;
            return reason == null;
        }

        /// <summary>Tezgâhtan alınan hemen yenir, içilir; bira ve sigara cebe girer. pack: hepsi çantaya konur (market).</summary>
        public string BuyDish(int dish, bool pack = false)
        {
            if (!CanBuyDish(dish, out _, pack)) return null;
            var d = Dishes.All[dish];
            Note("Nakit");
            Data.money -= d.Price;
            Note(d.Name);
            if (pack || dish is Dishes.Beer or Dishes.Cigarettes) { PutInBag(dish); return $"{d.Name} çantanda."; }
            return Consume(dish);
        }

        // ---------- Sipariş ----------

        public static int BasketPrice(IReadOnlyList<int> basket)
        {
            int total = basket.Count > 0 ? CourierFee : 0;
            foreach (int i in basket) total += Dishes.All[i].Price;
            return total;
        }

        public bool CanSendFood(IReadOnlyList<int> basket, out string reason)
        {
            int coming = 0;
            foreach (var o in Needs.orders) coming += o.items.Length;
            bool gift = false, twice = false;
            foreach (int i in basket) if (i == Dishes.Baklava) { twice |= gift || Needs.gift == Data.day; gift = true; }
            reason = !Running ? "Kariyer bitti." : InCell ? "Koğuşa kurye giremez." : basket.Count == 0 ? "Sepetin boş." : Needs.orders.Count >= MaxOrders ? "İki siparişin yolda, birini bekle."
                : BagTotal + coming + basket.Count > BagLimit ? "Çantanda yer kalmadı." : twice ? "Komşular bugünlük baklavasını yedi." : Data.money < BasketPrice(basket) ? "Paran yetmiyor." : null;
            return reason == null;
        }

        /// <summary>Sepeti yollar; kurye 15–35 oyun dakikası sonra gelir.</summary>
        public bool SendFood(IReadOnlyList<int> basket)
        {
            if (!CanSendFood(basket, out _)) return false;
            Note("Nakit");
            Data.money -= BasketPrice(basket);
            Note("Kapıda siparişi");
            var items = new int[basket.Count];
            for (int i = 0; i < items.Length; i++) items[i] = basket[i];
            Needs.orders.Add(new FoodOrder { items = items, day = Data.day, minute = Data.minute + 15 + lifeLuck.Next(21) });
            return true;
        }

        public int OrderMinutes(FoodOrder o) => o.day > Data.day ? 5 : Math.Max(0, (int)Math.Ceiling(o.minute - Data.minute));

        /// <summary>Gelen siparişi teslim alır: eşyalar çantaya girer. Yoksa null.</summary>
        public FoodOrder ArrivedFood()
        {
            if (InCell) return null;
            var n = Needs;
            for (int i = 0; i < n.orders.Count; i++)
            {
                var o = n.orders[i];
                if (o.day > Data.day || o.day == Data.day && o.minute > Data.minute && Data.minute < DayEnd - 1) continue;
                n.orders.RemoveAt(i);
                foreach (int dish in o.items) PutInBag(dish);
                return o;
            }
            return null;
        }

        // ---------- Fazlası ----------

        /// <summary>Uzun süre aç ya da susuz kalan bayılır, çok içen sızar. Kavgada bayılmak buradan sorulmaz, sahne bildirir.</summary>
        public Trouble InTrouble { get { NeedsNow(); return !Running || Seated || InCell ? Trouble.None : Needs.drunk >= 99.5f ? Trouble.PassOut : Needs.empty >= FaintAfter ? Trouble.Faint : Trouble.None; } }

        /// <summary>Bayılan ve dayak yiyen hastanede, sızan yatağında kendine gelir: birkaç saat gider, cepten biraz para eksilir. Dönen: giden para.</summary>
        public int Recover(Trouble t)
        {
            var n = Needs;
            bool ward = t != Trouble.PassOut; // hastanede uyanır
            int cost = (int)Math.Min(Data.money, t == Trouble.Beaten ? BeatenBill : ward ? FaintBill : PassOutLoss);
            Note("Nakit");
            Data.money -= cost;
            Note(ward ? "Acil servis" : "Sızınca eksilen");
            Spent(t == Trouble.Beaten ? BeatenMinutes : 180);
            Data.place = (int)(ward ? CareerPlace.Fener : HomePlace);
            n.day = Data.day;
            n.minute = Data.minute;
            n.empty = 0;
            n.food = Math.Max(n.food, ward ? 55 : 25);
            n.water = Math.Max(n.water, ward ? 55 : 25);
            n.drunk = ward ? 0 : 40;
            return cost;
        }
    }
}
