using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Eşya konabilen ya da konamayan dikdörtgen.</summary>
    public readonly struct FloorBox
    {
        public readonly int Level;
        public readonly float X0, X1, Z0, Z1;
        public readonly bool Sky;                  // açık hava
        public FloorBox(int level, float x0, float x1, float z0, float z1, bool sky = false) { Level = level; X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; Sky = sky; }
        public bool Holds(float x, float z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }

    /// <summary>
    /// Tablo asılabilen duvar parçası: x ya da z boyunca uzanan bir çizgi, içeriye bakan yönü ve kapı, pencere gibi
    /// boş bırakılacak aralıkları.
    /// </summary>
    public sealed class WallSpan
    {
        public int Level;
        public bool AlongX;
        public float At, From, To, Yaw;            // Yaw: asılan eşyanın içeriye baktığı yön
        public float Low = .9f, High = 3.0f;
        public (float a, float b, float lo, float hi)[] Holes = Array.Empty<(float, float, float, float)>();
        public float X(float along) => AlongX ? along : At;
        public float Z(float along) => AlongX ? At : along;
        public float Along(DecorItem i) => AlongX ? i.x : i.z;
    }

    /// <summary>
    /// Bir mekânın eşya konabilen yerleri. Eşya zeminde kalır, birbirinin ve sabit yerlerin (kapı önü, ocak,
    /// merdiven) üstüne binmez; halı her şeyin altına serilebilir; tablo duvarda boş yere asılır.
    /// </summary>
    public sealed class DecorPlan
    {
        public readonly List<FloorBox> Floors = new List<FloorBox>();
        public readonly List<FloorBox> Kept = new List<FloorBox>();
        public readonly List<WallSpan> Walls = new List<WallSpan>();

        public const float Depth = 11.7f, HallEnd = -8.3f, Front = -.35f, StairWide = 1.25f;
        public const int Roof = 1, Cellar = 2;                 // kahvehanede 1 teras, 2 gizli kat
        public const float GardenFrom = 1.0f, GardenTo = 6.3f; // kahvehanenin bahçesi
        /// <summary>Gizli katın kolonları (x, z).</summary>
        public static readonly (float x, float z)[] Pillars = { (-2.1f, -6), (2.4f, -6) };
        public static float DoorX(ShopSpec s) => s.Right - 2.05f;

        /// <summary>Katın zemininin yüksekliği.</summary>
        public static float Height(int level) => level == Cellar ? -3.5f : level * 3.5f;

        static DecorPlan Cafe(VenueData v, ShopSpec s)
        {
            var p = new DecorPlan();
            bool garden = (v.grown & 1) != 0, roof = (v.grown & 2) != 0, den = (v.grown & 4) != 0;
            float left = s.Left, right = s.Right, door = DoorX(s);
            p.Floors.Add(new FloorBox(0, left, right, HallEnd, Front));
            p.Kept.Add(new FloorBox(0, door - .75f, door + .75f, -1.6f, 0));
            p.Kept.Add(new FloorBox(0, right - StairWide - .05f, right, HallEnd, -2.3f));
            p.Kept.Add(new FloorBox(0, left, right, HallEnd, HallEnd + .75f));
            p.Kept.Add(new FloorBox(0, left, left + 1.15f, HallEnd, HallEnd + 2.0f));             // kitaplığın önü
            var windows = new List<(float, float, float, float)> { (door - .8f, door + .8f, 0, 2.6f) };
            foreach (var (a, b) in Windows(s, false)) windows.Add((a, b, .6f, 2.7f));
            p.Walls.Add(new WallSpan { AlongX = true, At = Front + .05f, From = left, To = right, Yaw = 180, Holes = windows.ToArray() });
            p.Walls.Add(new WallSpan { At = left + .001f, From = HallEnd + 2, To = Front, Yaw = 90 });
            p.Walls.Add(new WallSpan { At = right - .001f, From = -2.3f, To = Front, Yaw = -90 });
            if (garden)
            {
                p.Floors.Add(new FloorBox(0, left + .15f, right - .15f, GardenFrom, GardenTo, true));
                p.Kept.Add(new FloorBox(0, door - .75f, door + .75f, 0, GardenTo + .3f));
            }
            if (roof)
            {
                p.Floors.Add(new FloorBox(Roof, left + .25f, right - .25f, -Depth + .3f, Front - .1f, true));
                p.Kept.Add(new FloorBox(Roof, right - StairWide - .35f, right, HallEnd - 1.3f, -2.0f));  // merdiven kulesi
                p.Kept.Add(new FloorBox(Roof, right - StairWide - 1.5f, right - StairWide - .3f, HallEnd - 1.3f, HallEnd + .1f)); // kulenin kapısı
            }
            if (den)
            {
                const float back = -Depth + .2f, front = -.5f;
                p.Floors.Add(new FloorBox(Cellar, left + .15f, right - .15f, back, front));
                p.Kept.Add(new FloorBox(Cellar, left, left + 1.5f, -1.8f, 0));                      // merdivenin ağzı
                p.Kept.Add(new FloorBox(Cellar, right - 1.75f, right, back, back + 3.0f));          // kasa ve içki tezgâhı
                foreach (var (x, z) in Pillars) p.Kept.Add(new FloorBox(Cellar, x - .3f, x + .3f, z - .3f, z + .3f));
                p.Walls.Add(new WallSpan { Level = Cellar, AlongX = true, At = back + .001f, From = left + .15f, To = right - 1.75f, Yaw = 0, High = 2.7f });
                p.Walls.Add(new WallSpan { Level = Cellar, AlongX = true, At = front - .001f, From = left + 1.5f, To = right - .15f, Yaw = 180, High = 2.7f });
                p.Walls.Add(new WallSpan { Level = Cellar, At = left + .151f, From = back, To = -1.8f, Yaw = 90, High = 2.7f });
                p.Walls.Add(new WallSpan { Level = Cellar, At = right - .151f, From = back + 3, To = front, Yaw = -90, High = 2.7f });
            }
            return p;
        }

        // ---------- Kumarhane ----------

        /// <summary>Kumarhanenin ölçüleri: salonun yan duvarları ve arka duvarı, asma katın iç kenarı, VIP salonun sol duvarı.</summary>
        public const float HouseSide = 17, HouseBack = -27, HouseUp = 4.8f, Balcony = 10.6f, VipLeft = -28, VipFront = -8.6f, VipBack = -20.4f, VipDoor = -14.5f,
            StageHalf = 7.2f, StageBack = -34;
        /// <summary>Salonun sütunları (x, z); asma kat bunların üstünde durur.</summary>
        public static readonly float[] HousePillars = { -5.6f, -10.9f, -16.2f, -21.5f };
        public bool House;

        static DecorPlan Palace(VenueData v)
        {
            var p = new DecorPlan { House = true };
            bool vip = (v.grown & 1) != 0, gallery = (v.grown & 2) != 0, stage = (v.grown & 4) != 0;
            const float S = HouseSide - .05f, B = HouseBack + .05f;
            p.Floors.Add(new FloorBox(0, -S, S, B, Front));
            p.Kept.Add(new FloorBox(0, -2.6f, 2.6f, -3.6f, 0));                                   // kapı önü
            p.Kept.Add(new FloorBox(0, 10.4f, HouseSide, -5.0f, 0));                              // vezne
            p.Kept.Add(new FloorBox(0, -HouseSide, -10.4f, -5.0f, 0));                            // kamera odası
            p.Kept.Add(new FloorBox(0, 13.2f, HouseSide, -19.4f, -8.4f));                         // bar
            p.Kept.Add(new FloorBox(0, -2.3f, 2.3f, -15.8f, -11.2f));                             // ortadaki yakamoz havuzu
            foreach (float z in HousePillars) foreach (int s in new[] { -1, 1 }) p.Kept.Add(new FloorBox(0, s * Balcony - .5f, s * Balcony + .5f, z - .5f, z + .5f));
            if (stage) p.Kept.Add(new FloorBox(0, -StageHalf, StageHalf, HouseBack, HouseBack + 2.2f));
            if (gallery) foreach (int s in new[] { -1, 1 }) p.Kept.Add(new FloorBox(0, Math.Min(s * 7.6f, s * 9.9f), Math.Max(s * 7.6f, s * 9.9f), -13.4f, -4.2f)); // ikiz merdiven
            var left = new WallSpan { At = -S - .001f, From = HouseBack, To = -5.1f, Yaw = 90, High = 4.2f };
            if (vip)
            {
                left.Holes = new[] { (VipDoor - 1.3f, VipDoor + 1.3f, 0f, 3.4f) };
                p.Kept.Add(new FloorBox(0, -HouseSide, -HouseSide + 1.5f, VipDoor - 1.2f, VipDoor + 1.2f));
                p.Floors.Add(new FloorBox(0, VipLeft + .05f, -HouseSide - .35f, VipBack + .05f, VipFront - .05f));
                p.Kept.Add(new FloorBox(0, -HouseSide - 1.8f, -HouseSide - .3f, VipDoor - 1.2f, VipDoor + 1.2f));
                p.Kept.Add(new FloorBox(0, -26.5f, -23.2f, VipBack, VipBack + 1.8f));             // VIP bar
                p.Walls.Add(new WallSpan { At = VipLeft + .051f, From = VipBack, To = VipFront, Yaw = 90, High = 3.8f });
                p.Walls.Add(new WallSpan { AlongX = true, At = VipBack + .051f, From = VipLeft, To = -HouseSide - .35f, Yaw = 0, High = 3.8f });
                p.Walls.Add(new WallSpan { AlongX = true, At = VipFront - .051f, From = VipLeft, To = -HouseSide - .35f, Yaw = 180, High = 3.8f });
            }
            p.Walls.Add(left);
            p.Walls.Add(new WallSpan { At = S + .001f, From = HouseBack, To = -19.5f, Yaw = -90, High = 4.2f });
            foreach (int s in new[] { -1, 1 })
            {
                float edge = StageHalf + 1.0f;
                p.Walls.Add(new WallSpan { AlongX = true, At = B - .001f, From = s < 0 ? -HouseSide : edge, To = s < 0 ? -edge : HouseSide, Yaw = 0, High = 4.2f });
            }
            if (!gallery) return p;
            foreach (int s in new[] { -1, 1 })
            {
                p.Floors.Add(new FloorBox(1, Math.Min(s * (Balcony + .25f), s * S), Math.Max(s * (Balcony + .25f), s * S), B, Front));
                p.Kept.Add(new FloorBox(1, Math.Min(s * 7.4f, s * (Balcony + .6f)), Math.Max(s * 7.4f, s * (Balcony + .6f)), -6.0f, -3.4f)); // merdivenin başı
                p.Walls.Add(new WallSpan { Level = 1, At = s * (S + .001f), From = HouseBack, To = Front, Yaw = -s * 90, High = 3.4f });
            }
            p.Floors.Add(new FloorBox(1, -Balcony - .25f, Balcony + .25f, -4.0f, Front));
            return p;
        }

        /// <summary>Oyuncunun mekânı: kıraathanede ana dükkân, yan dükkân ve üst kat; kahvehanede salon, bahçe, teras ve gizli kat.</summary>
        public static DecorPlan Of(VenueData v)
        {
            if (v.kind == (int)VenueKind.Kahvehane) return Cafe(v, VenueSpec.All[v.kind].Shops[v.shop]);
            if (v.kind == (int)VenueKind.Kumarhane) return Palace(v);
            var p = new DecorPlan();
            var s = VenueSpec.All[v.kind].Shops[v.shop];
            bool side = (v.grown & 1) != 0, upper = (v.grown & 2) != 0;
            float left = side ? s.Left : s.Split;
            p.Floors.Add(new FloorBox(0, left, s.Right, HallEnd, Front));
            float door = DoorX(s);
            p.Kept.Add(new FloorBox(0, door - .75f, door + .75f, -1.6f, 0));                          // kapı önü
            p.Kept.Add(new FloorBox(0, s.Right - StairWide - .05f, s.Right, HallEnd, -2.3f));         // merdiven ya da depo
            p.Kept.Add(new FloorBox(0, left, s.Right, HallEnd, HallEnd + .75f));                      // tezgâhın önü
            float wall = s.Right - .001f, leftWall = left + .001f;
            var windows = new List<(float, float, float, float)> { (door - .8f, door + .8f, 0, 2.6f) };
            foreach (var (a, b) in Windows(s, side)) windows.Add((a, b, .6f, 2.7f));
            p.Walls.Add(new WallSpan { AlongX = true, At = Front + .05f, From = left, To = s.Right, Yaw = 180, Holes = windows.ToArray() });
            p.Walls.Add(new WallSpan { At = leftWall, From = HallEnd, To = Front, Yaw = 90 });
            p.Walls.Add(new WallSpan { At = wall, From = -2.3f, To = Front, Yaw = -90 });
            if (side) p.Walls.Add(new WallSpan { AlongX = true, At = HallEnd + .001f, From = left, To = s.Split, Yaw = 0 });
            if (!upper) return p;
            const float Back = -Depth + .1f;
            p.Floors.Add(new FloorBox(1, s.Split, s.Right, Back, Front));
            p.Kept.Add(new FloorBox(1, s.Right - StairWide - .1f, s.Right, HallEnd - 1.1f, -2.2f));   // merdiven boşluğu ve sahanlık
            var above = new List<(float, float, float, float)>();
            foreach (var (a, b) in UpperWindows(s)) above.Add((a, b, .8f, 2.6f));
            p.Walls.Add(new WallSpan { Level = 1, AlongX = true, At = Front + .05f, From = s.Split, To = s.Right, Yaw = 180, High = 2.8f, Holes = above.ToArray() });
            p.Walls.Add(new WallSpan { Level = 1, AlongX = true, At = Back, From = s.Split, To = s.Right, Yaw = 0, High = 2.8f });
            p.Walls.Add(new WallSpan { Level = 1, At = s.Split + .001f, From = Back, To = Front, Yaw = 90, High = 2.8f });
            p.Walls.Add(new WallSpan { Level = 1, At = wall, From = Back, To = Front, Yaw = -90, High = 2.8f });
            return p;
        }

        /// <summary>Zemin kat vitrinleri, x aralıklarıyla.</summary>
        public static List<(float a, float b)> Windows(ShopSpec s, bool side)
        {
            var list = new List<(float, float)>();
            // Geniş cephe tek cam olmaz: aralarında sütun kalan eşit vitrinlere bölünür.
            float from = s.Split + .45f, to = DoorX(s) - 1.05f;
            const float Pier = .55f;
            int n = to - from > 7 ? 3 : 1;
            float w = (to - from - (n - 1) * Pier) / n;
            for (int i = 0; i < n; i++) list.Add((from + i * (w + Pier), from + i * (w + Pier) + w));
            if (side) list.Add((s.Left + .45f, s.Split - .55f));
            return list;
        }

        public static List<(float a, float b)> UpperWindows(ShopSpec s)
        {
            var list = new List<(float, float)>();
            int n = 3;
            float step = (s.Right - s.Split) / n;
            for (int i = 0; i < n; i++) { float c = s.Split + step * (i + .5f); list.Add((c - .75f, c + .75f)); }
            return list;
        }

        // ---------- Yer denetimi ----------

        static void Corners(DecorItem i, float margin, float[] x, float[] z)
        {
            var g = DecorShop.Of(i.id);
            double a = i.yaw * Math.PI / 180;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a), w = g.Wide / 2 - margin, d = g.Deep / 2 - margin;
            for (int k = 0; k < 4; k++)
            {
                float lx = (k is 0 or 3 ? -1 : 1) * w, lz = (k < 2 ? -1 : 1) * d;
                x[k] = i.x + lx * c + lz * s;
                z[k] = i.z - lx * s + lz * c;
            }
        }

        // Ayıran eksen: iki dönük dikdörtgen üst üste biner mi?
        static bool Cross(float[] ax, float[] az, float[] bx, float[] bz)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var px = pass == 0 ? ax : bx;
                var pz = pass == 0 ? az : bz;
                for (int e = 0; e < 2; e++)
                {
                    float nx = pz[e + 1] - pz[e], nz = px[e] - px[e + 1];
                    float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
                    for (int k = 0; k < 4; k++)
                    {
                        float a = ax[k] * nx + az[k] * nz, b = bx[k] * nx + bz[k] * nz;
                        a0 = Math.Min(a0, a); a1 = Math.Max(a1, a);
                        b0 = Math.Min(b0, b); b1 = Math.Max(b1, b);
                    }
                    if (a1 <= b0 || b1 <= a0) return false;
                }
            }
            return true;
        }

        const float Slack = .04f; // göze değmeyen küçük taşmalar serbesttir

        public bool Fits(DecorItem item, IReadOnlyList<DecorItem> others, out string reason)
        {
            reason = null;
            var good = DecorShop.Of(item.id);
            if (good.Mount == DecorMount.Wall)
            {
                var wall = WallAt(item);
                if (wall == null) { reason = "Bunu bir duvara as."; return false; }
                float at = wall.Along(item), a = at - good.Wide / 2, b = at + good.Wide / 2, lo = item.y - good.Deep / 2, hi = item.y + good.Deep / 2;
                if (a < wall.From || b > wall.To || lo < wall.Low - .3f || hi > wall.High + .05f) { reason = "Duvarın dışına taşıyor."; return false; }
                foreach (var h in wall.Holes) if (a < h.b && b > h.a && lo < h.hi && hi > h.lo) { reason = "Orada cam ya da kapı var."; return false; }
                foreach (var o in others)
                {
                    if (o == item || DecorShop.Of(o.id).Mount != DecorMount.Wall || o.level != item.level || WallAt(o) != wall) continue;
                    var g = DecorShop.Of(o.id);
                    if (Math.Abs(wall.Along(o) - at) < (g.Wide + good.Wide) / 2 && Math.Abs(o.y - item.y) < (g.Deep + good.Deep) / 2) { reason = "Orada başka bir şey asılı."; return false; }
                }
                return true;
            }
            float[] x = new float[4], z = new float[4], ox = new float[4], oz = new float[4];
            Corners(item, Slack, x, z);
            for (int k = 0; k < 4; k++)
            {
                bool inside = false, sky = false;
                foreach (var f in Floors)
                    if (f.Level == item.level && f.Holds(x[k], z[k])) { inside = true; sky |= f.Sky; }
                if (!inside) { reason = "Duvara giriyor."; return false; }
                if (good.Airy && !sky) { reason = "Bu yalnız açık havaya, bahçeye ya da terasa konur."; return false; }
            }
            if (DecorShop.IsBig(item.id) && item.level != HomePieces.BackRoom) { reason = "Bu masa buraya sığmaz, arka odaya koy."; return false; }
            if (!House && good.Group == DecorGroup.Gamble && item.level != Cellar) { reason = "Kumar masası göz önünde durmaz, gizli kata koy."; return false; }
            if (good.Group == DecorGroup.Table && item.level == Cellar) { reason = "Gizli kata yalnız kumar masası konur."; return false; }
            if (good.Mount == DecorMount.Rug)
            {
                foreach (var b in Kept) if (b.Level == item.level && b.Level == 1 && Over(b, x, z)) { reason = "Merdiven boşluğu orada."; return false; }
                return true;
            }
            foreach (var b in Kept)
                if (b.Level == item.level && Over(b, x, z)) { reason = "Orası geçiş yeri, açık kalmalı."; return false; }
            foreach (var o in others)
            {
                if (o == item || o.level != item.level || DecorShop.Of(o.id).Mount != DecorMount.Floor) continue;
                Corners(o, Slack, ox, oz);
                if (Cross(x, z, ox, oz)) { reason = $"{DecorShop.Of(o.id).Name} ile üst üste biniyor."; return false; }
            }
            return true;
        }

        static bool Over(FloorBox b, float[] x, float[] z) => Cross(x, z, new[] { b.X0, b.X1, b.X1, b.X0 }, new[] { b.Z0, b.Z0, b.Z1, b.Z1 });

        /// <summary>Eşyanın asılı olduğu duvar: aynı katta, çizgisi ve yönü tutan.</summary>
        public WallSpan WallAt(DecorItem i)
        {
            foreach (var w in Walls)
            {
                if (w.Level != i.level) continue;
                float off = Math.Abs((w.AlongX ? i.z : i.x) - w.At), turn = Math.Abs((i.yaw - w.Yaw) % 360);
                if (off < .06f && (turn < 1 || turn > 359) && w.Along(i) >= w.From - .01f && w.Along(i) <= w.To + .01f) return w;
            }
            return null;
        }

        /// <summary>Verilen noktaya en yakın boş yer: yeni alınan eşya oraya konur. Yer yoksa null.</summary>
        public DecorItem Place(int id, float x, float z, int level, IReadOnlyList<DecorItem> others)
        {
            var good = DecorShop.Of(id);
            DecorItem best = null;
            float near = float.MaxValue;
            void Try(DecorItem c)
            {
                float d = (c.x - x) * (c.x - x) + (c.z - z) * (c.z - z);
                if (d >= near || !Fits(c, others, out _)) return;
                near = d;
                best = c;
            }
            if (good.Mount == DecorMount.Wall)
            {
                foreach (var w in Walls)
                    if (w.Level == level)
                        for (float a = w.From + good.Wide / 2 + .02f; a <= w.To - good.Wide / 2; a += .2f)
                            Try(new DecorItem { id = id, level = level, x = w.X(a), z = w.Z(a), y = Math.Min(1.75f, w.High - good.Deep / 2), yaw = w.Yaw });
                return best;
            }
            foreach (var f in Floors)
                if (f.Level == level)
                    for (float cx = f.X0 + .2f; cx < f.X1; cx += .2f)
                        for (float cz = f.Z0 + .2f; cz < f.Z1; cz += .2f)
                            foreach (int yaw in good.Wide == good.Deep ? new[] { 0 } : new[] { 0, 90 })
                                Try(new DecorItem { id = id, level = level, x = cx, z = cz, yaw = yaw });
            return best;
        }
    }
}
