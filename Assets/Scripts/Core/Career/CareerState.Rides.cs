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
    }

    public sealed class RideModel
    {
        public readonly string Name, Note;
        public readonly int Price;
        public readonly float Top, Pull;     // en yüksek hız (m/sn) ve kalkış ivmesi
        public RideModel(string name, int price, float top, float pull, string note) => (Name, Price, Top, Pull, Note) = (name, price, top, pull, note);
        public int Kmh => (int)Math.Round(Top * 3.6);
    }

    // Motorlar: Veysel Usta'dan alma, geri satma, tamir ve bulunduğu yerden getirtme.
    public sealed partial class CareerState
    {
        public const int FetchPrice = 100;          // çırağın motoru evin önüne getirmesi
        public const float RoadPace = .4f;          // yolda saat bu oranda akar

        public static readonly RideModel[] RideModels =
        {
            new("Serçe 100", 7500, 17.8f, 4.4f, "Yaşlı ama inatçı. İlk motor diye herkes bunu alır."),
            new("Martı 125", 16000, 22.8f, 5.8f, "Kromu parlak, sesi tok. Kaptan Orhan'dan yadigâr."),
            new("Doğan 250", 38000, 28.9f, 7.6f, "Mahallenin en hızlısı. Gaza dikkat, köşeler çabuk gelir.")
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
            Rides.Add(new RideData { model = model, x = x, z = z, yaw = yaw, wear = 12 });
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

        /// <summary>Çırak motoru istenen yere getirir.</summary>
        public bool FetchRide(RideData r, float x, float z, float yaw)
        {
            if (!Running || Data.money < FetchPrice) return false;
            Note("Nakit");
            Data.money -= FetchPrice;
            Note("Motor getirtme");
            (r.x, r.z, r.yaw) = (x, z, yaw);
            return true;
        }

        /// <summary>Kat edilen yol motoru ağır ağır yıpratır: elli kilometrede yirmi puan.</summary>
        public static void Roll(RideData r, float metres)
        {
            r.metres += metres;
            r.wear = Math.Min(100, r.wear + metres * .0004f);
        }

        /// <summary>Çarpma: hızın karesiyle büyüyen hasar. Hafif sürtmeler sayılmaz.</summary>
        public static float Crash(RideData r, float speed)
        {
            float hurt = speed < 3 ? 0 : Math.Min(45, speed * speed * .16f);
            r.wear = Math.Min(100, r.wear + hurt);
            return hurt;
        }

        /// <summary>Yıpranan motor yavaşlar; hurdası ancak eve kadar götürür.</summary>
        public static float TopSpeed(RideData r) => RideModels[r.model].Top * (r.wear < 40 ? 1 : r.wear < 100 ? 1 - .45f * (r.wear - 40) / 60 : .3f);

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
