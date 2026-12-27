using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>
    /// RichCity'nin yol ağı: köşe haritası, yol tarifi, trafik ve sokakların kendisi hep buradan okur.
    /// Bütün noktalar evin yerelinde metre cinsinden (x, z); -z güney, -x batıdır.
    /// </summary>
    public static class RichCity
    {
        public readonly struct Road
        {
            public readonly int A, B;
            public readonly float Half;      // yolun yarı eni; 0: yaya yolu
            public readonly string Name;
            public Road(int a, int b, float half, string name) => (A, B, Half, Name) = (a, b, half, name);
            public bool Foot => Half == 0;
        }

        public readonly struct Spot
        {
            public readonly string Name;
            public readonly float X, Z;
            public readonly int Color;
            public readonly CareerPlace District;
            public readonly bool Cab;        // taksi kapısına bırakır
            public Spot(string name, float x, float z, int color, CareerPlace district, bool cab = true) => (Name, X, Z, Color, District, Cab) = (name, x, z, color, district, cab);
        }

        public const float West = -135.9f, Home = -13.9f, East = 128;                   // kuzey güney yolları
        public const float South = -165.5f, North = -49, Coast = 100;                   // doğu batı yolları; Coast sahil yoludur
        public const float SquareX = -74.9f, SquareZ = -202.5f;                         // meydanın kökü
        public const float KahveX = -70, RichX = 40, FenerX = 64;                       // Beylerbeyi, Risk - Rich ve Fener Burnu'nun kökleri
        public const float Border = -148;                                               // bunun güneyi Çınaraltı
        public const float WestEnd = KahveX - 22;                                       // sahil yolunun batı ucu
        public const float StationFrom = -20, StationTo = 6, WorksFrom = -98, WorksTo = -70; // Fener Yolu'nun batısındaki benzinlik ve sanayi, z
        public const float ClinicFrom = -44, ClinicTo = -8;                             // doğusundaki hastane
        public const float CabsFrom = 14, CabsTo = 32;                                  // hastanenin kuzeyindeki taksi durağı
        public const float EstateFrom = 14, EstateTo = 28;                              // durağın karşısındaki emlak ofisi
        public const float SweetFrom = EastTo, SweetTo = StationFrom;                    // Doğu Geçidi'yle benzinliğin arasındaki eski şekerci
        public const float SmallFrom = -60, SmallTo = -44, GardenFrom = 44, GardenTo = 66; // Fener Yolu'ndaki satılık evler
        public const float VillaFrom = Coast + 9 - 34, VillaTo = Coast + 9;             // Sahil Yolu'nun ucundaki villa; kuzeyi denizdir
        public const float HarbourX = -8, HarbourHalf = 14;                             // evin sokağının ucundaki balıkçı limanı
        public const float GalleryFrom = RichX + 56, GalleryTo = GalleryFrom + 28;      // Altın Cadde'nin güneyindeki araba galerisi, x

        public const float BazaarX = 64, BazaarZ = -41.5f;                              // Kapalı Çarşı'nın ortası
        public const float DepotX = 67, DepotZ = -92;                                   // Depolar'ın avlusu
        public const float PassFrom = -95, PassTo = -90.6f;                             // Bizim Sokak'tan çarşıya giden geçidin ağzı, z
        public const float EastFrom = -44, EastTo = -39.6f;                             // Fener Yolu'ndan çarşıya giden geçit, z
        public const float DepotRoad = 106.8f, Lane = 30.8f;                            // depoların araç yolu ve arka geçit, x
        public const float HillX = -75.9f, HillZ = -107;                                // Eski Yokuş'un tepesindeki meydan
        public const float RaceZ = -76;                                                 // yarış çizgisi

        public static readonly (float x, float z)[] Nodes =
        {
            (Home, Coast), (Home, North), (Home, South), (West, South), (West, North),
            (SquareX + 4.55f, South), (SquareX + 4.55f, SquareZ + 20), (SquareX + 4.55f, SquareZ + 6),
            (WestEnd, Coast), (East, Coast), (East, South), (FenerX, Coast), (FenerX, Coast - 21),
            (Home, (PassFrom + PassTo) / 2), (Lane, (PassFrom + PassTo) / 2), (33.8f, BazaarZ), (BazaarX, BazaarZ), (East, (EastFrom + EastTo) / 2),
            (BazaarX, DepotZ - 2), (DepotRoad, DepotZ - 12.5f), (DepotRoad, South), (BazaarX, -13),
            (Lane, -71.4f), (35.1f, -71.4f), (35.1f, -52), (33.8f, -52),
            // Eski Yokuş: üç ağız, meydan, halkanın üç kesişimi ve dört köşesi.
            (HillX, South), (West, HillZ + 4), (Home, HillZ + 4), (HillX, HillZ - 4), (HillX, HillZ - 31), (HillX - 33, HillZ + 4), (HillX + 33, HillZ + 4),
            (HillX - 27, HillZ - 25), (HillX + 27, HillZ - 25), (HillX - 27, HillZ + 25), (HillX + 27, HillZ + 25), (HillX, HillZ + 31)
        };

        public static readonly Road[] Roads =
        {
            new(0, 1, 3.5f, "Bizim Sokak"), new(1, 13, 3.5f, "Bizim Sokak"), new(13, 28, 3.5f, "Bizim Sokak"), new(28, 2, 3.5f, "Bizim Sokak"), new(2, 5, 3.5f, "Çınaraltı Caddesi"), new(5, 26, 3.5f, "Çınaraltı Caddesi"), new(26, 3, 3.5f, "Çınaraltı Caddesi"),
            new(3, 27, 3.5f, "Bahçe Sokağı"), new(27, 4, 3.5f, "Bahçe Sokağı"), new(4, 1, 3, "Çiçek Sokağı"), new(5, 6, 0, "Çınaraltı Meydanı"), new(6, 7, 0, "Çınaraltı Meydanı"),
            new(0, 8, 3.4f, "Sahil Yolu"), new(0, 11, 3.4f, "Sahil Yolu"), new(11, 9, 3.4f, "Sahil Yolu"), new(9, 17, 3.5f, "Fener Yolu"), new(17, 10, 3.5f, "Fener Yolu"), new(10, 20, 3.7f, "Altın Cadde"), new(20, 2, 3.7f, "Altın Cadde"),
            new(11, 12, 0, "Fener Burnu"),
            new(13, 14, 0, "Kervan Geçidi"), new(14, 22, 0, "Kervan Geçidi"), new(22, 23, 0, "Kervan Geçidi"), new(23, 24, 0, "Kervan Geçidi"), new(24, 25, 0, "Kervan Geçidi"), new(25, 15, 0, "Kervan Geçidi"), new(15, 16, 0, "Kapalı Çarşı"), new(16, 17, 0, "Kapalı Çarşı"),
            new(16, 18, 0, "Kapalı Çarşı"), new(18, 19, 3.4f, "Depolar"), new(19, 20, 3.4f, "Depo Yolu"), new(16, 21, 0, "Çeşme Avlusu"),
            new(26, 30, 0, "Eski Yokuş"), new(30, 29, 0, "Eski Yokuş"), new(27, 31, 0, "Kırk Merdiven"), new(31, 29, 0, "Kırk Merdiven"), new(28, 32, 0, "Sahaf Yokuşu"), new(32, 29, 0, "Sahaf Yokuşu"),
            new(30, 33, 0, "Halka Sokağı"), new(33, 31, 0, "Halka Sokağı"), new(31, 35, 0, "Halka Sokağı"), new(35, 37, 0, "Halka Sokağı"), new(37, 36, 0, "Halka Sokağı"), new(36, 32, 0, "Halka Sokağı"), new(32, 34, 0, "Halka Sokağı"), new(34, 30, 0, "Halka Sokağı")
        };

        public enum Place { Home, Salon, Cicek, Dealer, Square, Beylerbeyi, Rich, Fener, Station, Works, Clinic, Gallery, Harbour, Cabs, Estate, Small, Garden, Villa, Race, Bazaar, Depots, Hill, Quay, Sweet }

        /// <summary>Yol tarifi istenebilen yerler: kapılarının önündeki nokta.</summary>
        public static readonly Spot[] Spots =
        {
            new("Evin", -10.4f, .9f, 0x4A8AF0, CareerPlace.Home),
            new("Bilardo Salonu", -18.4f, -22.5f, 0x3AB8D8, CareerPlace.Home),
            new("Çiçek Kıraathanesi", -18.4f, -56.5f, 0x3EBA6A, CareerPlace.Home),
            new("Veysel Usta", Home - 4.5f, -120, 0xE0602A, CareerPlace.Home),
            new("Çınaraltı Meydanı", SquareX + 4.55f, SquareZ + 27, 0x9A5AF0, CareerPlace.Meydan),
            new("Beylerbeyi", KahveX + 9, Coast + 4.4f, 0xE08A2A, CareerPlace.Beylerbeyi),
            new("Risk - Rich", RichX + 20, South + 5.6f, 0xD8B43A, CareerPlace.RiskRich),
            new("Fener Burnu", FenerX, Coast - 5.4f, 0xE0507A, CareerPlace.Fener),
            new("Benzinlik", East - 7, (StationFrom + StationTo) / 2, 0xD83A2E, CareerPlace.Fener, false),
            new("Sanayi", East - 7, (WorksFrom + WorksTo) / 2, 0x8A94A0, CareerPlace.RiskRich, false),
            new("Hastane", East + 7, (ClinicFrom + ClinicTo) / 2 - 3, 0x2AA0A0, CareerPlace.Fener, false),
            new("Altın Galeri", (GalleryFrom + GalleryTo) / 2, South - 5.4f, 0xB8763A, CareerPlace.RiskRich, false),
            new("Balıkçı Limanı", HarbourX + 3.9f, Coast + 6, 0x2E6FA8, CareerPlace.Home, false),
            new("Taksi Durağı", East + 7, (CabsFrom + CabsTo) / 2 - 3, 0xE0A81C, CareerPlace.Fener, false),
            new("Emlak Ofisi", East - 7, (EstateFrom + EstateTo) / 2, 0x1F6A50, CareerPlace.Fener, false),
            new("Küçük Ev", East - 7, (SmallFrom + SmallTo) / 2, 0xD8A860, CareerPlace.Fener, false),
            new("Bahçeli Ev", East + 7, (GardenFrom + GardenTo) / 2, 0x6A9A4A, CareerPlace.Fener, false),
            new("Boğaz Villası", East + 7, (VillaFrom + VillaTo) / 2, 0x4A9AC8, CareerPlace.Fener, false),
            new("Yarış Çizgisi", Home + 4.4f, RaceZ, 0xB8322A, CareerPlace.Home, false),
            new("Kapalı Çarşı", BazaarX, BazaarZ + 2, 0xC8862A, CareerPlace.Home, false),
            new("Depolar", DepotX + 30, DepotZ - 12.5f, 0x4E7A8A, CareerPlace.RiskRich, false),
            new("Eski Yokuş", HillX, HillZ - 7, 0xB0583A, CareerPlace.Home, false),
            new("Sahil Kordonu", 100, Coast + 6, 0x3F8FA8, CareerPlace.Fener),
            new("Eski Şekerci", East - 7, (SweetFrom + SweetTo) / 2, 0xD0708A, CareerPlace.Fener, false),
        };

        /// <summary>Bütün semtler aynı şehirdedir: aralarında yürünür, ekran kararmaz. Yalnız nezarethane ayrı durur.</summary>
        public static bool Joined(CareerPlace place) => place != CareerPlace.Cell;

        // ---------- Semtlerin sınırları ----------

        const float Far = 9999;
        static readonly (CareerPlace place, float x0, float x1, float z0, float z1)[] Lands =
        {
            (CareerPlace.Meydan, -Far, 6, -Far, Border),
            (CareerPlace.RiskRich, 6, Far, -Far, -115), (CareerPlace.RiskRich, 90, Far, -115, -60),
            (CareerPlace.Fener, 6, Far, 80, Far), (CareerPlace.Fener, 20, Far, 46, 80), (CareerPlace.Fener, 90, Far, -60, 46),
            (CareerPlace.Beylerbeyi, -Far, -24, 62, Far),
            (CareerPlace.Home, -Far, 6, Border, 62), (CareerPlace.Home, 6, 20, -115, 80), (CareerPlace.Home, 20, 90, -115, 46), (CareerPlace.Home, -24, 6, 62, Far)
        };

        /// <summary>Noktanın bir semte uzaklığı; içindeyse 0.</summary>
        public static float Away(CareerPlace place, float x, float z)
        {
            float least = float.MaxValue;
            foreach (var l in Lands)
            {
                if (l.place != place) continue;
                float dx = Math.Max(0, Math.Max(l.x0 - x, x - l.x1)), dz = Math.Max(0, Math.Max(l.z0 - z, z - l.z1));
                least = Math.Min(least, (float)Math.Sqrt(dx * dx + dz * dz));
            }
            return least;
        }

        /// <summary>Bulunulan noktanın semti. Sınırda gidip gelince titremesin diye dört metre pay vardır.</summary>
        public static CareerPlace District(CareerPlace now, float x, float z)
        {
            if (Joined(now) && Away(now, x, z) < 4) return now;
            foreach (var l in Lands) if (x >= l.x0 && x <= l.x1 && z >= l.z0 && z <= l.z1) return l.place;
            return now;
        }

        /// <summary>Semtin göğünün bu noktadaki payı; toplamı 1'dir, sınırda iki semt yarı yarıyadır.</summary>
        public static float Share(CareerPlace place, float x, float z)
        {
            float sum = 0, mine = 0;
            for (var p = CareerPlace.Home; p < CareerPlace.Cell; p++)
            {
                float k = Math.Max(0, 1 - Away(p, x, z) / 45);
                k *= k;
                sum += k;
                if (p == place) mine = k;
            }
            return sum > 0 ? mine / sum : 0;
        }

        /// <summary>Mekânların önünden uzakta, iki semt arasındaki yollarda mı? Saat orada yavaş akar.</summary>
        public static bool Between(float x, float z) =>
            x < 6 ? z < -84 && z > South - 4 || x < -54 && z > South && z < 60 || z > 24 && z < 86
            : x > 104 || z < -115 && x < 20;

        static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        /// <summary>En yakın yol ve onun üstündeki izdüşüm.</summary>
        public static int Nearest(float x, float z, out float px, out float pz, bool wheels = false)
        {
            int best = -1;
            float least = float.MaxValue;
            px = x;
            pz = z;
            for (int i = 0; i < Roads.Length; i++)
            {
                if (wheels && Roads[i].Foot) continue;
                var (ax, az) = Nodes[Roads[i].A];
                var (bx, bz) = Nodes[Roads[i].B];
                float dx = bx - ax, dz = bz - az, t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)));
                float qx = ax + dx * t, qz = az + dz * t, d = Dist(x, z, qx, qz);
                if (d >= least) continue;
                (least, best, px, pz) = (d, i, qx, qz);
            }
            return best;
        }

        /// <summary>Üstünde durulan yolun adı; yoldan uzaktaysa null.</summary>
        public static string NameAt(float x, float z)
        {
            int i = Nearest(x, z, out var px, out var pz);
            return Dist(x, z, px, pz) < Math.Max(9, Roads[i].Half + 4) ? Roads[i].Name : null;
        }

        /// <summary>İki nokta arasındaki yolun boyu, metre.</summary>
        public static float Along(float x0, float z0, float x1, float z1) => Length(Route(x0, z0, x1, z1));

        /// <summary>
        /// İki nokta arasında yollardan giden en kısa yol; ilk ve son nokta verilen yerlerdir. wheels: yalnız araç yolları, uçlar yolun üstündedir.
        /// </summary>
        public static List<(float x, float z)> Route(float x0, float z0, float x1, float z1, bool wheels = false)
        {
            int from = Nearest(x0, z0, out var ax, out var az, wheels), to = Nearest(x1, z1, out var bx, out var bz, wheels);
            if (wheels) (x0, z0, x1, z1) = (ax, az, bx, bz);
            var way = new List<(float, float)> { (x0, z0) };
            void Add(float x, float z)
            {
                var (lx, lz) = way[^1];
                if (Dist(lx, lz, x, z) > .5f) way.Add((x, z));
            }
            Add(ax, az);
            if (from != to)
            {
                int n = Nodes.Length;
                var cost = new float[n];
                var back = new int[n];
                var done = new bool[n];
                for (int i = 0; i < n; i++) (cost[i], back[i]) = (float.MaxValue, -1);
                foreach (int e in new[] { Roads[from].A, Roads[from].B }) cost[e] = Dist(ax, az, Nodes[e].x, Nodes[e].z);
                while (true)
                {
                    int u = -1;
                    for (int i = 0; i < n; i++) if (!done[i] && cost[i] < float.MaxValue && (u < 0 || cost[i] < cost[u])) u = i;
                    if (u < 0) break;
                    done[u] = true;
                    foreach (var r in Roads)
                    {
                        int v = r.A == u ? r.B : r.B == u ? r.A : -1;
                        if (v < 0 || wheels && r.Foot) continue;
                        float c = cost[u] + Dist(Nodes[u].x, Nodes[u].z, Nodes[v].x, Nodes[v].z);
                        if (c < cost[v]) (cost[v], back[v]) = (c, u);
                    }
                }
                int a = Roads[to].A, b = Roads[to].B;
                int at = cost[a] + Dist(bx, bz, Nodes[a].x, Nodes[a].z) <= cost[b] + Dist(bx, bz, Nodes[b].x, Nodes[b].z) ? a : b;
                var turns = new List<int>();
                for (; at >= 0; at = back[at]) turns.Insert(0, at);
                foreach (int i in turns) Add(Nodes[i].x, Nodes[i].z);
            }
            Add(bx, bz);
            Add(x1, z1);
            return way;
        }

        /// <summary>
        /// Noktadan araç yollarıyla verilen uzaklıktaki bütün kesitler: yollar burada tutulursa araçla çıkış kalmaz. yaw dışarı bakar;
        /// kavşağa denk gelen kesit köşeyi açık bırakmasın diye birkaç metre kayar.
        /// </summary>
        public static List<(float x, float z, float yaw, float half)> Around(float x, float z, float metres)
        {
            var found = new List<(float, float, float, float)>();
            int on = Nearest(x, z, out var px, out var pz, true);
            int n = Nodes.Length;
            var cost = new float[n];
            for (int i = 0; i < n; i++) cost[i] = float.MaxValue;
            foreach (int e in new[] { Roads[on].A, Roads[on].B }) cost[e] = Dist(px, pz, Nodes[e].x, Nodes[e].z);
            // Pay şarttır: Unity'nin Mono'su toplamı çift duyarlıkla karşılaştırır, paysız döngü hiç bitmez.
            for (bool again = true; again;)
            {
                again = false;
                foreach (var r in Roads)
                {
                    if (r.Foot) continue;
                    float d = Dist(Nodes[r.A].x, Nodes[r.A].z, Nodes[r.B].x, Nodes[r.B].z);
                    if (cost[r.A] < float.MaxValue && cost[r.A] + d < cost[r.B] - .01f) (cost[r.B], again) = (cost[r.A] + d, true);
                    if (cost[r.B] < float.MaxValue && cost[r.B] + d < cost[r.A] - .01f) (cost[r.A], again) = (cost[r.B] + d, true);
                }
            }
            void Cut(Road r, float fromX, float fromZ, int to, float gone)
            {
                float len = Dist(fromX, fromZ, Nodes[to].x, Nodes[to].z), left = metres - gone;
                // Öteki uçtan daha önce varılan kesit bu yolun değildir.
                if (left <= 0 || left >= len || cost[to] < float.MaxValue && gone > 0 && cost[to] + (len - left) < metres - .1f) return;
                left = Math.Max(gone > 0 ? 9 : 0, Math.Min(left, len - 9));
                if (left <= 0) return;
                float dx = (Nodes[to].x - fromX) / len, dz = (Nodes[to].z - fromZ) / len;
                found.Add((fromX + dx * left, fromZ + dz * left, (float)(Math.Atan2(dx, dz) * 180 / Math.PI), r.Half));
            }
            Cut(Roads[on], px, pz, Roads[on].A, 0);
            Cut(Roads[on], px, pz, Roads[on].B, 0);
            for (int i = 0; i < Roads.Length; i++)
            {
                var r = Roads[i];
                if (r.Foot || i == on) continue;
                if (cost[r.A] < metres) Cut(r, Nodes[r.A].x, Nodes[r.A].z, r.B, Math.Max(.01f, cost[r.A]));
                if (cost[r.B] < metres) Cut(r, Nodes[r.B].x, Nodes[r.B].z, r.A, Math.Max(.01f, cost[r.B]));
            }
            return found;
        }

        // ---------- Kuytular ----------

        /// <summary>Çöp konteynerleri: arkasına saklanılır, yanında müşteriyle buluşulur. yaw sırtını verdiği duvardan dışarı bakar.</summary>
        public static readonly (float x, float z, float yaw)[] Nooks =
        {
            (12, -91.2f, 180), (29.0f, -80, 90), (36.9f, -60, 270), (106, -43.3f, 0), (BazaarX - 7.6f, -10, 90),
            (Home - 4.75f, -38, 90), (East - 4.75f, 9.6f, 90), (West + 4.75f, -64, 270), (102, South + 4.95f, 180), (20, Coast - 4.75f, 0),
            (Home - 4.75f, 22, 90), (Home + 4.75f, -122, 270), (-54, South + 4.95f, 180), (-101, South + 4.95f, 180), (HillX + 9, HillZ - 17, 270),
            (-40, Coast - 4.75f, 0), (82, Coast - 4.75f, 0), (East - 4.75f, 60, 90), (East - 4.75f, -124, 90), (36, South + 4.95f, 180), (DepotX - 32.1f, DepotZ - 3, 90)
        };

        /// <summary>Noktaya yürüyerek en yakın kuytu.</summary>
        public static int NookBy(float x, float z)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Nooks.Length; i++)
            {
                if (Dist(x, z, Nooks[i].x, Nooks[i].z) >= least) continue;
                float d = Along(x, z, Nooks[i].x, Nooks[i].z);
                if (d < least) (least, best) = (d, i);
            }
            return best;
        }

        public static float Length(IReadOnlyList<(float x, float z)> way)
        {
            float sum = 0;
            for (int i = 1; i < way.Count; i++) sum += Dist(way[i - 1].x, way[i - 1].z, way[i].x, way[i].z);
            return sum;
        }
    }
}
