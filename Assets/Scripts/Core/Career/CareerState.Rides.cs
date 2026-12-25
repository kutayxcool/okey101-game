using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    // Oyuncunun bir motoru: nereye bırakıldıysa orada durur.
    [Serializable]
    public sealed class RideData
    {
        public int model;
        public float x, z, yaw;       // evin yerelinde
        public float wear;            // 0 yeni gibi, 100 hurda
        public float metres;          // kat edilen yol
        public float burnt;           // depodan yakılan, yüzde: 0 dolu (eski kayıtta alan yoktur, dolu sayılır)
        public int paint, stripe, neon; // RideLook: 0 fabrika rengi ya da neonsuz
        public string plate;          // null: fabrika plakası
    }

    public sealed class RideModel
    {
        public readonly string Name, Note, Plate;
        public readonly int Price;
        public readonly float Top, Pull;     // en yüksek hız (m/sn) ve kalkış ivmesi
        public readonly float Tank, Range;   // depo (litre) ve bir depoyla gidilen yol (km)
        public RideModel(string name, int price, float top, float pull, float tank, float range, string plate, string note) =>
            (Name, Price, Top, Pull, Tank, Range, Plate, Note) = (name, price, top, pull, tank, range, plate, note);
        public int Kmh => (int)Math.Round(Top * 3.6);
    }

    // Motorlar: Veysel Usta'dan alma, geri satma, tamir ve bulunduğu yerden getirtme.
    public sealed partial class CareerState
    {
        public const int FetchPrice = 100;          // çırağın motoru evin önüne getirmesi
        public const float RoadPace = .4f;          // yolda saat bu oranda akar

        public static readonly RideModel[] RideModels =
        {
            new("Serçe 100", 7500, 17.8f, 4.4f, 8, 12, "34 SRÇ 07", "Yaşlı ama inatçı. İlk motor diye herkes bunu alır."),
            new("Martı 125", 16000, 22.8f, 5.8f, 11, 10, "34 MRT 53", "Kromu parlak, sesi tok. Kaptan Orhan'dan yadigâr."),
            new("Doğan 250", 38000, 28.9f, 7.6f, 15, 8, "34 DĞN 61", "Mahallenin en hızlısı. Gaza dikkat, köşeler çabuk gelir.")
        };

        public List<RideData> Rides => Data.rides ??= new List<RideData>();
        public RideData RideOf(int model) => Rides.Find(r => r.model == model);

        public bool BuyRide(int model, float x, float z, float yaw, out string why)
        {
            var m = RideModels[model];
            why = RideOf(model) != null ? $"{m.Name} zaten senin."
                : Data.money < m.Price ? $"{m.Name} için {m.Price - Data.money} daha lazım." : null;
            if (why != null || !Running) return false;
            Note("Nakit");
            Data.money -= m.Price;
            Note("Motor");
            Rides.Add(new RideData { model = model, x = x, z = z, yaw = yaw, wear = 12, burnt = 35 });
            return true;
        }

        /// <summary>Tamirin bedeli: hurda motoru toparlamak fiyatının beşte biridir.</summary>
        public static int RepairPrice(RideData r) => r.wear < 1 ? 0 : Math.Max(50, (int)(RideModels[r.model].Price * .2f * r.wear / 100) / 10 * 10);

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

        /// <summary>Veysel Usta'nın geri alış fiyatı: yarısı, yıprandıkça daha azı.</summary>
        public static int ResalePrice(RideData r) => (int)(RideModels[r.model].Price * .5f * (1 - .5f * r.wear / 100)) / 50 * 50;

        public bool SellRide(RideData r)
        {
            if (!Running || !Rides.Remove(r)) return false;
            Note("Nakit");
            Data.money += ResalePrice(r);
            Note("Motor satışı");
            return true;
        }

        /// <summary>Çırak motoru istenen yere getirir; deposu boşsa bir şişe yakıt da koyar. Sanayideki garaja çekmek bedavadır.</summary>
        public bool FetchRide(RideData r, float x, float z, float yaw, bool free = false)
        {
            if (!Running || !free && Data.money < FetchPrice) return false;
            if (!free)
            {
                Note("Nakit");
                Data.money -= FetchPrice;
                Note("Motor getirtme");
            }
            (r.x, r.z, r.yaw) = (x, z, yaw);
            r.burnt = Math.Min(r.burnt, 100 - FetchedFuel);
            return true;
        }

        /// <summary>Kat edilen yol motoru ağır ağır yıpratır (elli kilometrede yirmi puan) ve depoyu boşaltır.</summary>
        public static void Roll(RideData r, float metres)
        {
            r.metres += metres;
            r.wear = Math.Min(100, r.wear + metres * .0004f);
            r.burnt = Math.Min(100, r.burnt + metres / (RideModels[r.model].Range * 10));
        }

        /// <summary>Çarpma: hızın karesiyle büyüyen hasar. Hafif sürtmeler sayılmaz.</summary>
        public static float Crash(RideData r, float speed)
        {
            float hurt = speed < 3 ? 0 : Math.Min(45, speed * speed * .16f);
            r.wear = Math.Min(100, r.wear + hurt);
            return hurt;
        }

        /// <summary>Yıpranan motor yavaşlar; hurdası da deposu boşu da ancak eve kadar götürür.</summary>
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
