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
            public Spot(string name, float x, float z, int color, CareerPlace district) => (Name, X, Z, Color, District) = (name, x, z, color, district);
        }

        public const float West = -135.9f, Home = -13.9f, North = -49, South = -165.5f; // halkanın dört yolunun orta çizgisi
        public const float SquareX = -74.9f, SquareZ = -202.5f;                         // meydanın kökü
        public const float Border = -148;                                               // bunun güneyi Çınaraltı

        public static readonly (float x, float z)[] Nodes =
        {
            (Home, 18), (Home, North), (Home, South), (West, South), (West, North),
            (SquareX + 4.55f, South), (SquareX + 4.55f, SquareZ + 20), (SquareX + 4.55f, SquareZ + 6)
        };

        public static readonly Road[] Roads =
        {
            new(0, 1, 3.5f, "Bizim Sokak"), new(1, 2, 3.5f, "Bizim Sokak"), new(2, 5, 3.5f, "Çınaraltı Caddesi"), new(5, 3, 3.5f, "Çınaraltı Caddesi"),
            new(3, 4, 3.5f, "Bahçe Sokağı"), new(4, 1, 3, "Çiçek Sokağı"), new(5, 6, 0, "Çınaraltı Meydanı"), new(6, 7, 0, "Çınaraltı Meydanı")
        };

        public enum Place { Home, Salon, Cicek, Dealer, Square }

        /// <summary>Yol tarifi istenebilen yerler: kapılarının önündeki nokta.</summary>
        public static readonly Spot[] Spots =
        {
            new("Evin", -10.4f, .9f, 0x4A8AF0, CareerPlace.Home),
            new("Bilardo Salonu", -18.4f, -22.5f, 0x3AB8D8, CareerPlace.Home),
            new("Çiçek Kıraathanesi", -18.4f, -56.5f, 0x3EBA6A, CareerPlace.Home),
            new("Veysel Usta", Home - 4.5f, -120, 0xE0602A, CareerPlace.Home),
            new("Çınaraltı Meydanı", SquareX + 4.55f, SquareZ + 27, 0x9A5AF0, CareerPlace.Meydan),
        };

        /// <summary>Evin ve meydanın sokakları birbirine bağlıdır: aralarında yürünür, ekran kararmaz.</summary>
        public static bool Joined(CareerPlace place) => place is CareerPlace.Home or CareerPlace.Meydan;

        /// <summary>Bulunulan noktanın semti. Sınırda gidip gelince titremesin diye iki yanda dörder metre pay vardır.</summary>
        public static CareerPlace District(CareerPlace now, float z) =>
            now == CareerPlace.Meydan ? z > Border + 4 ? CareerPlace.Home : CareerPlace.Meydan : z < Border - 4 ? CareerPlace.Meydan : CareerPlace.Home;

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

        /// <summary>
        /// İki nokta arasında yollardan giden en kısa yol; ilk ve son nokta verilen yerlerdir.
        /// </summary>
        public static List<(float x, float z)> Route(float x0, float z0, float x1, float z1)
        {
            int from = Nearest(x0, z0, out var ax, out var az), to = Nearest(x1, z1, out var bx, out var bz);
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
                        if (v < 0) continue;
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

        public static float Length(IReadOnlyList<(float x, float z)> way)
        {
            float sum = 0;
            for (int i = 1; i < way.Count; i++) sum += Dist(way[i - 1].x, way[i - 1].z, way[i].x, way[i].z);
            return sum;
        }
    }
}
