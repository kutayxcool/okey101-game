using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Oyuncunun bir aracı: nereye bırakıldıysa orada durur.
    [Serializable]
    public sealed class RideData
    {
        public int model;
        public float x, z, yaw;       // evin yerelinde
        public float wear;            // 0 yeni gibi, 100 hurda
        public float metres;          // kat edilen yol
        public float burnt;           // depodan yakılan ya da pilden giden, yüzde: 0 dolu (eski kayıtta alan yoktur, dolu sayılır)
        public int paint, stripe, neon; // RideLook: 0 fabrika rengi ya da neonsuz
        public string plate;          // null: fabrika plakası
    }

    public enum RideKind { Motor, Bicycle, Scooter, Car }

    public sealed class RideModel
    {
        public readonly string Name, Note, Plate;
        public readonly int Price;
        public readonly float Top, Pull;     // en yüksek hız (m/sn) ve kalkış ivmesi
        public readonly float Tank, Range;   // depo (litre; 0: benzin yakmaz) ve bir dolumla gidilen yol (km; 0: tükenmez)
        public readonly RideKind Kind;
        public readonly int Shape;           // arabanın kasası: 0 spor, 1 sedan, 2 küçük
        public readonly bool Lux;            // Altın Galeri'de satılır; öbürleri Veysel Usta'dadır
        public RideModel(string name, int price, float top, float pull, float tank, float range, string plate, string note, RideKind kind = RideKind.Motor, int shape = 0, bool lux = false) =>
            (Name, Price, Top, Pull, Tank, Range, Plate, Note, Kind, Shape, Lux) = (name, price, top, pull, tank, range, plate, note, kind, shape, lux);
        public int Kmh => (int)Math.Round(Top * 3.6);
        public bool Car => Kind == RideKind.Car;
        /// <summary>Benzin alır mı; elektrikli scooter gece dolar, bisiklet hiç istemez.</summary>
        public bool Petrol => Tank > 0;
        public bool Plated => Kind == RideKind.Motor || Car;
        /// <summary>Tamir ve süsleme ücretlerinin dayandığı değer: pahalı arabada fiyatla aynı hızda artmaz.</summary>
        public int Worth => Price <= 40000 ? Price : 40000 + (int)((Price - 40000) * .3f);
    }

    // Araçlar: Veysel Usta'dan ya da galeriden alma, geri satma, tamir ve bulunduğu yerden getirtme.
    public sealed partial class CareerState
    {
        public const int FetchPrice = 100;          // çırağın aracı evin önüne getirmesi
        public const float RoadPace = .4f;          // yolda saat bu oranda akar

        /// <summary>Sıra kayıt biçimidir: yenisi sona eklenir.</summary>
        public static readonly RideModel[] RideModels =
        {
            new("Serçe 100", 7500, 17.8f, 4.4f, 8, 12, "34 SRÇ 07", "Yaşlı ama inatçı. İlk motor diye herkes bunu alır."),
            new("Martı 125", 16000, 22.8f, 5.8f, 11, 10, "34 MRT 53", "Kromu parlak, sesi tok. Kaptan Orhan'dan yadigâr."),
            new("Doğan 250", 38000, 28.9f, 7.6f, 15, 8, "34 DĞN 61", "Mahallenin en hızlısı. Gaza dikkat, köşeler çabuk gelir."),
            new("Kırlangıç", 900, 8.9f, 2.6f, 0, 0, "", "Vitesli mahalle bisikleti. Benzin istemez, zili çalışır.", RideKind.Bicycle),
            new("Çekirge", 2500, 9.7f, 3.4f, 0, 6, "", "Elektrikli scooter. Pili altı kilometre gider, gece dolar.", RideKind.Scooter),
            new("Leylek 1400", 24000, 26.4f, 4.6f, 40, 14, "34 LYL 82", "Küçük, eski, vefalı. Kaloriferi yazın da çalışır.", RideKind.Car, 2),
            new("Turna 1600", 45000, 31.1f, 5.6f, 50, 13, "34 TRN 16", "Aile arabası. Koltuğu geniş, bagajı pazar arabası gibi.", RideKind.Car, 1),
            new("Albatros 300", 130000, 36.7f, 7.4f, 65, 12, "34 ALB 30", "Makam arabası. Yola oturur, içi salon gibi sessizdir.", RideKind.Car, 1, true),
            new("Atmaca GT", 290000, 41.7f, 9.6f, 60, 10, "34 ATM 01", "İki kapı, alçak tavan. Sokağa girince camlar titrer.", RideKind.Car, 0, true),
            new("Anka V12", 550000, 46.7f, 11.8f, 70, 9, "34 ANK 12", "Şehirde bir tane var. O da burada.", RideKind.Car, 0, true)
        };

        public List<RideData> Rides => Data.rides ??= new List<RideData>();
        public RideData RideOf(int model) => Rides.Find(r => r.model == model);

        public bool BuyRide(int model, float x, float z, float yaw, out string why)
        {
            var m = RideModels[model];
            why = RideOf(model) != null ? $"{m.Name} zaten senin."
                : Data.money < RidePrice(model) ? $"{m.Name} için {RidePrice(model) - Data.money} daha lazım." : null;
            if (why != null || !Running) return false;
            Note("Nakit");
            Data.money -= RidePrice(model);
            Note("Araç");
            // Galeriden sıfır araba çıkar; ikinci el biraz yorgundur.
            Rides.Add(new RideData { model = model, x = x, z = z, yaw = yaw, wear = m.Lux ? 0 : 12, burnt = m.Range == 0 ? 0 : m.Lux ? 5 : 35 });
            return true;
        }

        /// <summary>Tamirin bedeli: hurda aracı toparlamak değerinin beşte biridir.</summary>
        public static int RepairPrice(RideData r) => r.wear < 1 ? 0 : Math.Max(50, (int)(RideModels[r.model].Worth * .2f * r.wear / 100) / 10 * 10);

        public bool RepairRide(RideData r)
        {
            int price = RepairPrice(r);
            if (!Running || price == 0 || Data.money < price) return false;
            Note("Nakit");
            Data.money -= price;
            Note("Tamir");
            r.wear = 0;
            return true;
        }

        /// <summary>Geri alış fiyatı: yarısı, yıprandıkça daha azı.</summary>
        public static int ResalePrice(RideData r) => (int)(RideModels[r.model].Price * .5f * (1 - .5f * r.wear / 100)) / 50 * 50;

        public bool SellRide(RideData r)
        {
            if (!Running || !Rides.Remove(r)) return false;
            Note("Nakit");
            Data.money += ResalePrice(r);
            Note("Araç satışı");
            return true;
        }

        /// <summary>Çırak aracı istenen yere getirir; deposu boşsa bir şişe yakıt da koyar. Sanayideki garaja çekmek bedavadır.</summary>
        public bool FetchRide(RideData r, float x, float z, float yaw, bool free = false)
        {
            if (!Running || !free && Data.money < FetchPrice) return false;
            if (!free)
            {
                Note("Nakit");
                Data.money -= FetchPrice;
                Note("Araç getirtme");
            }
            (r.x, r.z, r.yaw) = (x, z, yaw);
            r.burnt = Math.Min(r.burnt, 100 - FetchedFuel);
            return true;
        }

        /// <summary>Kat edilen yol aracı ağır ağır yıpratır (elli kilometrede yirmi puan) ve depoyu ya da pili boşaltır.</summary>
        public static void Roll(RideData r, float metres, float thirst = 1)
        {
            r.metres += metres;
            r.wear = Math.Min(100, r.wear + metres * .0004f);
            float range = RideModels[r.model].Range;
            if (range > 0) r.burnt = Math.Min(100, r.burnt + metres / (range * 10) * thirst);
        }

        // Gece olunca scooter'ların pili dolar.
        void RidesMorning()
        {
            foreach (var r in Rides)
            {
                var m = RideModels[r.model];
                if (!m.Petrol && m.Range > 0) r.burnt = 0;
            }
        }

        /// <summary>Çarpma: hızın karesiyle büyüyen hasar. Hafif sürtmeler sayılmaz.</summary>
        public static float Crash(RideData r, float speed)
        {
            float hurt = speed < 3 ? 0 : Math.Min(45, speed * speed * .16f);
            r.wear = Math.Min(100, r.wear + hurt);
            return hurt;
        }

        /// <summary>Yıpranan araç yavaşlar; hurdası da deposu boşu da ancak eve kadar götürür.</summary>
        public static float TopSpeed(RideData r)
        {
            float top = RideModels[r.model].Top * (r.wear < 40 ? 1 : r.wear < 100 ? 1 - .45f * (r.wear - 40) / 60 : .3f);
            return Dry(r) ? Math.Min(top, ReserveSpeed) : top;
        }

        /// <summary>Yürüyerek ya da motorla semt değişti: ne para ne saat ister. Yalnız birbirine bağlı semtlerde olur.</summary>
        public bool Stroll(CareerPlace to)
        {
            if (to == Place || !RichCity.Joined(to) || !RichCity.Joined(Place)) return false;
            if (InRisk) EndRiskNight(); // kalan fiş veznede bozulur
            Data.place = (int)to;
            return true;
        }
    }
}
