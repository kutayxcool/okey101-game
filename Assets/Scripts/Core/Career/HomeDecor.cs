using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>
    /// Evin kendi eşyası: satılmaz ama yeri değişir. Eskisi de katalogdan alınan yenisi de aynı yerde durur, bu
    /// yüzden kayıtta tek bir yer tutar. Sıra kayıt biçimidir: yeni parça sona eklenir.
    /// </summary>
    public static class HomePieces
    {
        public const int First = 1000;
        public const int Tv = 0, Sofa = 1, Armchair = 2, Coffee = 3, FloorLamp = 4, Palm = 5, Carpet = 6, Books = 7, Phone = 8, Stereo = 9, Dining = 10,
            Bed = 11, LeftStand = 12, RightStand = 13, Dresser = 14, BigWardrobe = 15, SmallWardrobe = 16, IronBed = 17, Desk = 18, Chair = 19, Trophies = 20;

        public readonly struct Piece
        {
            public readonly DecorGood Good;
            public readonly float X, Z, Yaw;
            public readonly int Needs;      // hangi eşya alınınca eve gelir (-1: baştan var)
            public Piece(string name, float wide, float deep, float x, float z, float yaw, int needs = -1, DecorMount mount = DecorMount.Floor)
            {
                Good = new DecorGood(name, DecorGroup.Seat, mount, 0, wide, deep);
                X = x; Z = z; Yaw = yaw; Needs = needs;
            }
        }

        public static readonly Piece[] All =
        {
            new Piece("Televizyon", 1.52f, .56f, -5.60f, -2.2f, 90),
            new Piece("Kanepe", 2.26f, .96f, -1.6f, -2.2f, 270),
            new Piece("Berjer", 1.04f, .96f, -3.86f, -3.70f, 322),
            new Piece("Sehpa", 1.06f, .60f, -2.5f, -2.2f, 90),
            new Piece("Lambader", .44f, .44f, -1.42f, -3.82f, 0, CareerGoods.Sofa),
            new Piece("Salon palmiyesi", .56f, .56f, -5.62f, -4.08f, 0, CareerGoods.Sofa),
            new Piece("Salon halısı", 2.2f, 3.1f, -3.22f, -2.2f, 0, -1, DecorMount.Rug),
            new Piece("Kitaplık", 1.24f, .48f, -5.14f, -.02f, 0),
            new Piece("Telefon sehpası", .62f, .36f, -.45f, .03f, 180),
            new Piece("Müzik seti", 2.14f, .48f, .88f, -3.1f, 270, CareerGoods.Stereo),
            new Piece("Yemek masası", 2.15f, 1.35f, 3.42f, -2.66f, 0),
            new Piece("Çift kişilik yatak", 1.80f, 2.06f, -3.0f, 3.40f, 0),
            new Piece("Komodin", .54f, .46f, -4.20f, 4.12f, 0, CareerGoods.Bed),
            new Piece("Komodin", .57f, .52f, -1.80f, 4.12f, 0),
            new Piece("Şifonyer", 1.20f, .54f, -.37f, 3.57f, 270),
            new Piece("Büyük gardırop", 1.46f, .60f, -5.60f, 2.61f, 90),
            new Piece("Küçük gardırop", .74f, .60f, 5.59f, 2.14f, 270),
            new Piece("Karyola", 2.06f, .98f, 4.76f, 3.82f, 0),
            new Piece("Çalışma masası", 1.54f, .76f, 2.59f, 4.0f, 180),
            new Piece("Sandalye", .48f, .48f, 2.84f, 3.13f, 345),
            new Piece("Kupa vitrini", 1.0f, .38f, -.42f, -4.24f, 0),
        };

        public static bool Is(int id) => id >= First && id < First + All.Length;
        public static DecorItem Default(int piece) => new DecorItem { id = First + piece, x = All[piece].X, z = All[piece].Z, yaw = All[piece].Yaw };

        // ---------- Evin planı ----------

        /// <summary>Odaların duvardan duvara içi: salon, mutfak, koridor, yatak odası, ikinci oda.</summary>
        public static readonly FloorBox[] Rooms =
        {
            new FloorBox(0, -5.94f, 1.14f, -4.44f, .24f), new FloorBox(0, 1.26f, 5.94f, -4.44f, .24f), new FloorBox(0, -5.94f, 5.94f, .36f, 1.44f),
            new FloorBox(0, -5.94f, -.06f, 1.56f, 4.44f), new FloorBox(0, .06f, 5.94f, 1.56f, 4.44f)
        };
        public static readonly string[] RoomNames = { "Salon", "Mutfak", "Koridor", "Yatak odası", "İkinci oda" };

        /// <summary>Koridorun ucundaki arka oda. Ayrı bir kat sayılır (yüksekliği aynıdır): kendi kuş bakışı ve kendi masaları vardır.</summary>
        public const int BackRoom = 3;
        public static readonly FloorBox Back = new FloorBox(BackRoom, 6.22f, 13.94f, -4.42f, 4.42f);

        /// <summary>Kapı boşlukları (duvar kalınlığı boyunca).</summary>
        public static readonly FloorBox[] Doorways =
        {
            new FloorBox(0, -2.6f, -1.3f, .24f, .36f), new FloorBox(0, 3.6f, 4.5f, .24f, .36f), new FloorBox(0, 1.14f, 1.26f, -1.7f, -.7f),
            new FloorBox(0, -1.6f, -.7f, 1.44f, 1.56f), new FloorBox(0, 1f, 1.9f, 1.44f, 1.56f)
        };

        /// <summary>Pencereler: hangi duvarda (−1 güney, 1 kuzey), ortası, eni.</summary>
        public static readonly (int side, float x, float wide)[] Windows = { (-1, -3.6f, 2), (-1, 3.7f, 1.4f), (1, -3.4f, 1.6f), (1, 3.1f, 1.4f) };

        static DecorPlan plan;
        public static DecorPlan Plan => plan ??= Draw();

        static DecorPlan Draw()
        {
            const float Skin = .012f, High = 2.55f; // duvar kaplamasının üstüne asılır
            var p = new DecorPlan();
            p.Floors.AddRange(Rooms);
            void Keep(float x0, float x1, float z0, float z1) => p.Kept.Add(new FloorBox(0, x0, x1, z0, z1));
            Keep(-5.94f, 5.94f, .36f, 1.44f);                                     // koridor
            Keep(-2.7f, -1.2f, -.5f, .24f);                                       // salonun kapısı
            Keep(.5f, 1.14f, -1.75f, -.65f); Keep(1.26f, 1.95f, -1.75f, -.65f);   // salonla mutfak arası
            Keep(3.5f, 4.55f, -.5f, .24f);                                        // mutfağın kapısı
            Keep(-1.75f, -.55f, 1.56f, 2.5f); Keep(.9f, 2.0f, 1.56f, 2.5f);       // oda kapılarının açıldığı yer
            Keep(4.55f, 5.94f, -1.05f, .24f);                                     // buzdolabı ve kapağı
            Keep(4.75f, 5.94f, -4.44f, -1.15f); Keep(1.26f, 5.94f, -4.44f, -3.42f); // tezgâhların önü
            void Wall(bool alongX, float at, float yaw, float from, float to, params (float, float, float, float)[] holes) =>
                p.Walls.Add(new WallSpan { AlongX = alongX, At = at, Yaw = yaw, From = from, To = to, Low = .55f, High = High, Holes = holes });
            // Dış duvarlar; pencerelerin perdesiyle beraber boş kalan yeri vardır.
            const float South = -4.44f + Skin, North = 4.44f - Skin, West = -5.94f + Skin, East = 5.94f - Skin;
            Wall(true, South, 0, -5.94f, 1.14f, (-5.0f, -2.2f, 0, 2.7f));
            Wall(true, South, 0, 1.26f, 5.94f, (2.6f, 4.8f, 0, 2.7f), (1.26f, 5.94f, 0, 1.45f));
            Wall(true, North, 180, -5.94f, -.06f, (-4.6f, -2.2f, 0, 2.7f));
            Wall(true, North, 180, .06f, 5.94f, (2.0f, 4.2f, 0, 2.7f));
            Wall(false, West, 90, -4.44f, .24f, (-3.24f, -2.7f, 1.55f, 2.35f));   // duvar saati
            Wall(false, West, 90, 1.56f, 4.44f);
            Wall(false, East, 270, -4.44f, .24f, (-3.9f, -1.15f, 0, 2.7f), (-.8f, .1f, 0, 1.9f)); // dolaplar, buzdolabı
            Wall(false, East, 270, 1.56f, 4.44f);
            // İç duvarların iki yüzü.
            Wall(false, 1.14f - Skin, 270, -4.44f, -1.75f); Wall(false, 1.14f - Skin, 270, -.65f, .24f);
            Wall(false, 1.26f + Skin, 90, -3.42f, -1.75f); Wall(false, 1.26f + Skin, 90, -.65f, .24f);
            Wall(true, .24f - Skin, 180, -5.94f, -2.65f, (-4.2f, -3.12f, 1.25f, 2.12f)); // manzara
            Wall(true, .24f - Skin, 180, -1.25f, 1.14f);
            Wall(true, .24f - Skin, 180, 1.26f, 3.55f); Wall(true, .24f - Skin, 180, 4.55f, 5.94f);
            Wall(true, .36f + Skin, 0, -5.94f, -2.65f); Wall(true, .36f + Skin, 0, -1.25f, 3.55f, (2.42f, 3.08f, 1.35f, 2.15f)); // sigorta kutusu
            Wall(true, .36f + Skin, 0, 4.55f, 5.94f);
            Wall(true, 1.44f - Skin, 180, -5.94f, -1.65f, (-3.85f, -2.87f, .4f, 2.3f)); // boy aynası
            Wall(true, 1.44f - Skin, 180, -.65f, .95f); Wall(true, 1.44f - Skin, 180, 1.95f, 5.94f, (4.45f, 5.94f, .6f, 2.1f)); // portmanto
            Wall(true, 1.56f + Skin, 0, -5.94f, -1.65f, (-4.6f, -3.7f, 0, 2.05f)); // takım elbise askısı
            Wall(true, 1.56f + Skin, 0, 1.95f, 5.94f);
            Wall(false, -.06f - Skin, 270, 1.56f, 4.44f); Wall(false, .06f + Skin, 90, 1.56f, 4.44f);

            // Arka oda: kapının açıldığı yer, köşe koltuğu, kitaplık ve doğu duvarındaki atölye şeridi boş kalır.
            p.Floors.Add(Back);
            void Shut(float x0, float x1, float z0, float z1) => p.Kept.Add(new FloorBox(BackRoom, x0, x1, z0, z1));
            Shut(6.18f, 7.45f, .2f, 1.62f); Shut(6.18f, 7.3f, 2.1f, 4.5f); Shut(6.18f, 6.62f, -1.28f, -.06f); Shut(12.95f, 13.98f, -4.5f, 4.5f);
            void Hang(bool alongX, float at, float yaw, float from, float to, params (float, float, float, float)[] holes) =>
                p.Walls.Add(new WallSpan { Level = BackRoom, AlongX = alongX, At = at, Yaw = yaw, From = from, To = to, Low = 1.25f, High = High, Holes = holes });
            Hang(true, 4.42f, 180, 6.22f, 13.94f, (7.6f, 9.56f, 0, 2.7f), (9.66f, 11.34f, 1.0f, 2.25f));                       // pencere, skor tahtası
            Hang(true, -4.42f, 0, 6.22f, 13.94f, (7.2f, 9.16f, 0, 2.7f), (10.8f, 12.76f, 0, 2.7f), (9.66f, 10.3f, 1.45f, 2.15f)); // pencereler, saat
            Hang(false, 6.192f, 90, -4.42f, -1.4f); Hang(false, 6.192f, 90, -1.4f, .3f, (-1.3f, 0, 0, 1.4f));
            return p;
        }
    }

    // Evi döşemek: katalogdaki her eşya eve de alınır, evin kendi eşyası taşınır, zemin, duvar, tavan ve perde değişir.
    public sealed partial class CareerState
    {
        public const int MaxHomeDecor = 80;

        /// <summary>Evin döşemesi; evde bulunan kendi parçaları her zaman listededir.</summary>
        public DecorData Home
        {
            get
            {
                Data.home ??= new DecorData();
                var d = Data.home;
                if (!d.ready)
                {
                    d.ready = true;
                    for (int f = 0; f < DecorShop.FaceCount; f++) { d.hue[f] = d.hue2[f] = -1; d.owned[f] = 1; }
                }
                DecorShop.Fit(d, true);
                return d;
            }
        }

        /// <summary>Eve yeni gelen parçaya yer açar, gideni listeden düşürür.</summary>
        public DecorData SyncHome()
        {
            var d = Home;
            if (Follows) return d; // ortak dünyada parçaları kurucu yerleştirir
            for (int k = 0; k < HomePieces.All.Length; k++)
            {
                var piece = HomePieces.All[k];
                int id = HomePieces.First + k;
                bool here = piece.Needs < 0 || Owns(piece.Needs);
                var had = d.items.Find(i => i.id == id);
                if (here == (had != null)) continue;
                if (!here) { d.items.Remove(had); continue; }
                var item = HomePieces.Default(k);
                // Oyuncu oraya başka bir şey koyduysa en yakın boş yere; yer yoksa yine kendi yerine.
                if (!Untouched(d) && !HomePieces.Plan.Fits(item, d.items, out _)) item = HomePieces.Plan.Place(id, item.x, item.z, 0, d.items) ?? item;
                d.items.Add(item);
            }
            return d;
        }

        // Hiçbir şey alınmamış ve hiçbir parça yerinden oynamamışsa ev ilk düzenindedir.
        static bool Untouched(DecorData d)
        {
            foreach (var i in d.items) if (!HomePieces.Is(i.id) || Moved(i)) return false;
            return true;
        }

        /// <summary>Evin parçası ilk yerinden oynamış mı?</summary>
        public static bool Moved(DecorItem i)
        {
            var p = HomePieces.All[i.id - HomePieces.First];
            float turn = Math.Abs((i.yaw - p.Yaw) % 360);
            return Math.Abs(i.x - p.X) > .02f || Math.Abs(i.z - p.Z) > .02f || turn > 1 && turn < 359;
        }

        int HomeBought { get { int n = 0; foreach (var i in Home.items) if (!HomePieces.Is(i.id)) n++; return n; } }

        bool PayHome(long price, string what, out string reason)
        {
            reason = Data.money < price ? "Paran yetmiyor." : null;
            if (reason != null) return false;
            Note("Nakit");
            Data.money -= price;
            Note(what);
            return true;
        }

        public bool CanBuyHome(int id, out string reason)
        {
            reason = HomePieces.Is(id) ? "Bu zaten evin eşyası." : HomeBought >= MaxHomeDecor ? "Ev tıklım tıklım. Önce bir şeyler kaldır."
                : Data.money < Haggled(DecorShop.Items[id].Price) ? "Paran yetmiyor." : null;
            return reason == null;
        }

        public bool BuyHome(DecorItem item, out string reason)
        {
            if (!CanBuyHome(item.id, out reason) || !PayHome(Haggled(DecorShop.Items[item.id].Price), DecorShop.Items[item.id].Name, out reason)) return false;
            Home.items.Add(item);
            return true;
        }

        /// <summary>Alınan eşyayı yarı fiyatına geri verir; evin kendi parçası satılmaz.</summary>
        public bool SellHome(DecorItem item, out string reason)
        {
            reason = HomePieces.Is(item.id) ? "Bu evin eşyası, satılmaz." : null;
            if (reason != null || !Home.items.Remove(item)) return false;
            Note("Nakit");
            Data.money += DecorShop.Resale(item.id);
            Note("Satılan eşya");
            return true;
        }

        public bool BuyHomeFace(DecorFace face, int style, out string reason)
        {
            var d = Home;
            int f = (int)face;
            reason = face == DecorFace.Wall && style > 0 && !Owns(CareerGoods.Walls) ? "Önce katalogdan duvarları sıvat, rutubet geçsin." : null;
            if (reason != null) return false;
            if ((d.owned[f] >> style & 1) == 0)
            {
                var it = DecorShop.Faces[f][style];
                if (!PayHome(Haggled(it.Price), $"Ev, {DecorShop.FaceNames[f].ToLowerInvariant()}: {it.Name}", out reason)) return false;
                d.owned[f] |= 1 << style;
            }
            if (d.style[f] != style) d.hue[f] = d.hue2[f] = -1;
            d.style[f] = style;
            return true;
        }

        /// <summary>Eve alınan döşemenin değeri (kariyer puanına ev eşyası gibi girer).</summary>
        public long HomeDecorWorth { get { long n = 0; foreach (var i in Home.items) if (!HomePieces.Is(i.id)) n += DecorShop.Items[i.id].Price; return n; } }

        // Haciz: evdeki döşemeden bir parça. Borcu tek başına kapatan en ucuzu, yoksa en değerlisi.
        DecorItem HomePrey(long owed)
        {
            DecorItem best = null;
            foreach (var i in Home.items)
            {
                if (HomePieces.Is(i.id)) continue;
                int v = DecorShop.Resale(i.id), b = best == null ? 0 : DecorShop.Resale(best.id);
                if (best == null || (v >= owed ? b < owed || v < b : b < owed && v > b)) best = i;
            }
            return best;
        }
    }
}
