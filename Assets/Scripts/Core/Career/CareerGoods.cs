using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum GoodsKind { Repair, Furniture, Electronics, Wear, Car, Pet }

    public readonly struct Goods
    {
        public readonly string Name, Note;
        public readonly GoodsKind Kind;
        public readonly int Price, Fame; // Fame: sahibine her sabah kazandırdığı ün

        public Goods(string name, GoodsKind kind, int price, int fame, string note)
        {
            Name = name;
            Kind = kind;
            Price = price;
            Fame = fame;
            Note = note;
        }

        // Tamirat duvardan sökülmez, hayvanlara ve giyilen takıma dokunulmaz.
        public bool Seizable => Kind is GoodsKind.Furniture or GoodsKind.Electronics or GoodsKind.Car || Name == CareerGoods.WatchName;
    }

    /// <summary>Evdeki katalog. Sıra kayıt biçimidir: yeni eşya sona eklenir.</summary>
    public static class CareerGoods
    {
        public const int Glass = 0, Walls = 1, Plumbing = 2, Wiring = 3, Sofa = 4, Bed = 5, Kitchen = 6, Rug = 7,
            Tv = 8, Stereo = 9, Suit = 10, Watch = 11, Car = 12, Cat = 13, Dog = 14, Computer = 15;
        internal const string WatchName = "Altın kol saati";

        public static readonly Goods[] All =
        {
            new Goods("Camları değiştir", GoodsKind.Repair, 2500, 0, "Çatlak ve bantlı camlar gider"),
            new Goods("Duvarları sıvat, boyat", GoodsKind.Repair, 4000, 1, "Rutubet ve dökülen sıva biter"),
            new Goods("Su tesisatını onart", GoodsKind.Repair, 3000, 0, "Musluk damlamaz"),
            new Goods("Elektriği yenilet", GoodsKind.Repair, 3000, 0, "Lambalar titremez"),
            new Goods("Koltuk takımı", GoodsKind.Furniture, 6000, 1, "Yırtık koltuğun yerine"),
            new Goods("Sağlam karyola ve yatak", GoodsKind.Furniture, 5000, 1, "Rahat uyku: 07:00'de dinç kalkarsın"),
            new Goods("Mutfak takımı", GoodsKind.Furniture, 7000, 1, "Yeni dolap ve tezgâh"),
            new Goods("Halı ve perdeler", GoodsKind.Furniture, 3500, 0, "Salon ve yatak odası için"),
            new Goods("Renkli televizyon", GoodsKind.Electronics, 8000, 1, "Karlanmayan ekran"),
            new Goods("Müzik seti", GoodsKind.Electronics, 5000, 0, "Kasetçalar ve iki hoparlör"),
            new Goods("Takım elbise", GoodsKind.Wear, 10000, 1, "Risk - Rich kapısında aranır"),
            new Goods(WatchName, GoodsKind.Wear, 15000, 2, "Masada herkes fark eder"),
            new Goods("İkinci el araba", GoodsKind.Car, 60000, 3, "Otobüs ve taksi beklemezsin"),
            new Goods("Sokak kedisi", GoodsKind.Pet, 1000, 0, "Kanepenin yeni sahibi. Günün ilk sevgisi +1 ün"),
            new Goods("Köpek", GoodsKind.Pet, 1500, 0, "Kapıda karşılar. Günün ilk sevgisi +1 ün"),
            new Goods("Bilgisayar", GoodsKind.Electronics, 20000, 1, "Şans Cebimde büyük ekranda açılır"),
        };

        public static int SeizeValue(int id) => (uint)id < All.Length && All[id].Seizable ? All[id].Price / 2 : 0;

        public static long Worth(IReadOnlyList<int> goods)
        {
            long total = 0;
            foreach (int id in goods) if ((uint)id < All.Length) total += All[id].Price;
            return total;
        }
    }

    public sealed partial class CareerState
    {
        public bool Owns(int goods) => Data.goods.Contains(goods);

        /// <summary>Evin ve üst başın her sabah getirdiği ün.</summary>
        public int HomeFame
        {
            get
            {
                int total = 0;
                foreach (int id in Data.goods) if ((uint)id < CareerGoods.All.Length) total += CareerGoods.All[id].Fame;
                return total;
            }
        }

        public int PriceOfGoods(int id) => Mended(id, Haggled(CareerGoods.All[id].Price));

        public bool Buy(int id, out string reason)
        {
            if (!CanBuy(id, out reason)) return false;
            Note("Nakit");
            Data.money -= PriceOfGoods(id);
            Note(CareerGoods.All[id].Name);
            Data.goods.Add(id);
            return true;
        }
    }
}
