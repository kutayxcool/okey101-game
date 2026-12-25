using System;
using System.Collections.Generic;

namespace Okey.Core.Sport
{
    /// <summary>Masanın ölçüsü (metre): oyun alanının yarı boyu (x), yarı eni (y), top yarıçapı ve delikler.</summary>
    public sealed class PoolSpec
    {
        public readonly double A, B, R;
        public readonly bool Pockets;
        public readonly int Balls;
        /// <summary>Topların masada yavaşlaması; ağır karambol topu hızlı çuhada daha uzun yuvarlanır.</summary>
        public readonly double Roll;

        PoolSpec(double a, double b, double r, bool pockets, int balls, double roll)
        {
            A = a;
            B = b;
            R = r;
            Pockets = pockets;
            Balls = balls;
            Roll = roll;
        }

        /// <summary>Yedi ayak bar masası: sekiz top.</summary>
        public static readonly PoolSpec Eight = new(.99, .495, .0286, true, 16, .0125);
        /// <summary>Deliksiz karambol masası: üç bant.</summary>
        public static readonly PoolSpec Carom = new(1.27, .635, .03075, false, 3, .0085);

        // Delik ağzı ve çukuru. Köşe ağzı bantların buluştuğu noktadan Corner kadar geride, orta ağız ortadan Side kadar açıkta başlar.
        public const double Corner = .092, Side = .069, CornerHole = .063, SideHole = .057, CornerBack = .02, SideBack = .056;
        const double JawLength = .075;

        /// <summary>Altı delik: önce x&lt;0 köşeleri, sonra orta, sonra x&gt;0.</summary>
        public (double x, double y, double r)[] Holes => holes ??= new[]
        {
            (-A - CornerBack, -B - CornerBack, CornerHole), (-A - CornerBack, B + CornerBack, CornerHole),
            (0, -B - SideBack, SideHole), (0, B + SideBack, SideHole),
            (A + CornerBack, -B - CornerBack, CornerHole), (A + CornerBack, B + CornerBack, CornerHole)
        };
        (double, double, double)[] holes;

        /// <summary>Topun gireceği nişan noktası: deliğin ağzının ortası.</summary>
        public (double x, double y) Mouth(int hole)
        {
            var h = Holes[hole];
            return h.x == 0 ? (0, Math.Sign(h.y) * (B + .012)) : (Math.Sign(h.x) * (A - .012), Math.Sign(h.y) * (B - .012));
        }

        internal readonly struct Wall
        {
            public readonly double X1, Y1, X2, Y2;
            public readonly bool Rail; // bandın kendisi; delik ağzının yanağı değil

            public Wall(double x1, double y1, double x2, double y2, bool rail)
            {
                X1 = x1;
                Y1 = y1;
                X2 = x2;
                Y2 = y2;
                Rail = rail;
            }
        }

        Wall[] walls;
        internal Wall[] Walls => walls ??= Build();

        Wall[] Build()
        {
            var list = new List<Wall>();
            if (!Pockets)
            {
                list.Add(new Wall(-A, -B, A, -B, true));
                list.Add(new Wall(-A, B, A, B, true));
                list.Add(new Wall(-A, -B, -A, B, true));
                list.Add(new Wall(A, -B, A, B, true));
                return list.ToArray();
            }
            // Yanaklar deliğe doğru daralır: köşede banttan 38, ortada 76 derece döner.
            const double cx = .788, cy = .616, sx = .242, sy = .970;
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                {
                    // Uzun bandın yarısı
                    list.Add(new Wall(end * Side, side * B, end * (A - Corner), side * B, true));
                    list.Add(new Wall(end * (A - Corner), side * B, end * (A - Corner + cx * JawLength), side * (B + cy * JawLength), false));
                    list.Add(new Wall(end * Side, side * B, end * (Side - sx * JawLength), side * (B + sy * JawLength), false));
                }
                // Kısa bant (side burada x yönü)
                list.Add(new Wall(side * A, -(B - Corner), side * A, B - Corner, true));
                foreach (int end in new[] { -1, 1 })
                    list.Add(new Wall(side * A, end * (B - Corner), side * (A + cy * JawLength), end * (B - Corner + cx * JawLength), false));
            }
            return list.ToArray();
        }
    }

    public enum PoolSound { Cue, Ball, Rail, Pocket }

    /// <summary>Bir vuruşun içindeki an: çarpışma, bant ya da delik. View sesi ve kuralı bundan okur.</summary>
    public readonly struct PoolMoment
    {
        public readonly double Time;
        public readonly PoolSound Kind;
        public readonly int Ball, Other; // Other: çarpılan top ya da delik numarası
        public readonly double Power;

        public PoolMoment(double time, PoolSound kind, int ball, int other, double power)
        {
            Time = time;
            Kind = kind;
            Ball = ball;
            Other = other;
            Power = power;
        }
    }

    /// <summary>Istaka vuruşu. Ağdan tamsayılarla gider; sunucu ve istemciler aynı sayılardan aynı sonucu hesaplar.</summary>
    public readonly struct PoolShot
    {
        public const int FullTurn = 360000, Scale = 1000;
        public readonly int Angle, Power, Side, Top; // binde bir derece; 0..1000; -1000..1000 (sağ, üst)

        public PoolShot(int angle, int power, int side, int top)
        {
            Angle = ((angle % FullTurn) + FullTurn) % FullTurn;
            Power = Math.Max(10, Math.Min(Scale, power));
            Side = Math.Max(-Scale, Math.Min(Scale, side));
            Top = Math.Max(-Scale, Math.Min(Scale, top));
        }

        public static PoolShot To(double dx, double dy, double power, double side = 0, double top = 0) =>
            new((int)Math.Round(Math.Atan2(dy, dx) * 180 / Math.PI * 1000), (int)Math.Round(power * Scale), (int)Math.Round(side * Scale), (int)Math.Round(top * Scale));

        /// <summary>Beyaz topun ilk hızı (m/sn): yumuşak dokunuşlar kolay ayarlansın diye eğri artar.</summary>
        public double Speed { get { double p = Power / (double)Scale; return .25 + p * (1.55 + 5.6 * p); } }
    }

    /// <summary>Bir vuruşun bütün sonucu: saniyede 120 kare konum, anlar ve topların son yeri.</summary>
    public sealed class PoolRun
    {
        public const int Rate = 120;
        public readonly List<float[]> Frames = new(); // top başına x, y; delikte NaN
        public readonly List<PoolMoment> Moments = new();
        public double Duration;
        public int[] Final; // PoolTable.Pack
        public int FirstHit = -1;
        public bool RailAfterHit;
        public readonly List<int> Potted = new();
        public readonly List<int> PottedIn = new();
        /// <summary>Beyaz, ikinci topa değmeden önce kaç banda çarptı? (üç bant)</summary>
        public int CushionsBeforeSecond;
        public bool TouchedBoth;
    }

    /// <summary>
    /// Bilardo topları: kayma, yuvarlanma, falso ve bant. Yalnız toplama, çarpma, bölme ve karekök kullanır (açının
    /// sinüsü de burada hesaplanır); aynı başlangıç her bilgisayarda aynı sonucu verir.
    /// </summary>
    public static class PoolTable
    {
        const double Step = 1.0 / 480, Gravity = 9.81, Slide = .2, SpinDrag = 9.0, BallBounce = .95, RailBounce = .78, RailGrip = .17, Tip = .45;
        /// <summary>Konumlar ağda ve hesapta yüzde bir milimetreye yuvarlanır. Deliğe düşen topun x'i Gone'dur.</summary>
        public const double Unit = 1e-5;
        public const int Gone = int.MinValue;

        struct Ball
        {
            public double X, Y, VX, VY, WX, WY, WZ; // W: açısal hız; WZ dik eksen (yan falso)
            public bool On, Moving;
        }

        /// <summary>Sinüs ve kosinüs; işletim sisteminin kitaplığına bağlı kalmaz.</summary>
        public static (double sin, double cos) Direction(int angle)
        {
            double a = (angle % PoolShot.FullTurn) / 1000.0;
            int quarter = (int)Math.Floor(a / 90 + .5);
            double t = (a - quarter * 90) * 0.017453292519943295, q = t * t;
            double s = t * (1 - q / 6 * (1 - q / 20 * (1 - q / 42 * (1 - q / 72 * (1 - q / 110)))));
            double c = 1 - q / 2 * (1 - q / 12 * (1 - q / 30 * (1 - q / 56 * (1 - q / 90 * (1 - q / 132)))));
            return (quarter & 3) switch { 0 => (s, c), 1 => (c, -s), 2 => (-s, -c), _ => (-c, s) };
        }

        public static int[] Pack(double[] xy)
        {
            var p = new int[xy.Length];
            for (int i = 0; i < p.Length; i++) p[i] = double.IsNaN(xy[i]) ? Gone : (int)Math.Round(xy[i] / Unit);
            return p;
        }

        public static bool On(int[] balls, int i) => i * 2 < balls.Length && balls[i * 2] != Gone;
        public static double X(int[] balls, int i) => balls[i * 2] * Unit;
        public static double Y(int[] balls, int i) => balls[i * 2 + 1] * Unit;

        /// <param name="record">Kareler çizim içindir; kural ve bot yalnız sonucu ister.</param>
        public static PoolRun Run(PoolSpec spec, int[] start, int cue, PoolShot shot, bool record = true)
        {
            int n = start.Length / 2;
            var b = new Ball[n];
            for (int i = 0; i < n; i++)
                if (On(start, i)) { b[i].On = true; b[i].X = X(start, i); b[i].Y = Y(start, i); }
            var run = new PoolRun();
            double R = spec.R, D2 = 4 * R * R;
            var (sin, cos) = Direction(shot.Angle);
            double speed = shot.Speed;
            b[cue].VX = cos * speed;
            b[cue].VY = sin * speed;
            // Istakanın topa değdiği nokta: üstü takip, altı çekme, yanı falso verir. Düz yuvarlanmada w = (-vy, vx)/R.
            double follow = 2.5 * speed * (shot.Top / 1000.0 * Tip) / R;
            b[cue].WX = -sin * follow;
            b[cue].WY = cos * follow;
            b[cue].WZ = 2.5 * speed * (shot.Side / 1000.0 * Tip) / R;
            b[cue].Moving = true;
            run.Moments.Add(new PoolMoment(0, PoolSound.Cue, cue, -1, speed));

            double time = 0;
            int second = -1, cushions = 0, tick = 0;
            var holes = spec.Pockets ? spec.Holes : null;
            void Snap()
            {
                var f = new float[n * 2];
                for (int i = 0; i < n; i++)
                {
                    f[i * 2] = b[i].On ? (float)b[i].X : float.NaN;
                    f[i * 2 + 1] = b[i].On ? (float)b[i].Y : float.NaN;
                }
                run.Frames.Add(f);
            }
            if (record) Snap();

            while (time < 24)
            {
                bool any = false;
                for (int i = 0; i < n; i++)
                    if (b[i].Moving) { Friction(ref b[i], spec, Step); any |= b[i].Moving; }
                if (!any) break;

                // Adım içinde çarpışmalar sırayla çözülür; hızlı top ötekinin içinden geçmez.
                double left = Step;
                for (int guard = 0; guard < 24 && left > 1e-9; guard++)
                {
                    double first = left;
                    int p = -1, q = -1;
                    for (int i = 0; i < n; i++)
                    {
                        if (!b[i].On) continue;
                        for (int j = i + 1; j < n; j++)
                        {
                            if (!b[j].On || !b[i].Moving && !b[j].Moving) continue;
                            double dx = b[j].X - b[i].X, dy = b[j].Y - b[i].Y, vx = b[j].VX - b[i].VX, vy = b[j].VY - b[i].VY;
                            double along = dx * vx + dy * vy;
                            if (along >= 0) continue; // uzaklaşıyorlar
                            double c = dx * dx + dy * dy - D2, a = vx * vx + vy * vy;
                            double t = 0;
                            if (c > 0)
                            {
                                double disc = along * along - a * c;
                                if (disc < 0) continue;
                                t = (-along - Math.Sqrt(disc)) / a;
                            }
                            if (t < first) { first = t; p = i; q = j; }
                        }
                    }
                    for (int i = 0; i < n; i++)
                        if (b[i].Moving) { b[i].X += b[i].VX * first; b[i].Y += b[i].VY * first; }
                    left -= first;
                    time += first;
                    if (p >= 0)
                    {
                        double power = Hit(ref b[p], ref b[q], R);
                        run.Moments.Add(new PoolMoment(time, PoolSound.Ball, p, q, power));
                        if (p == cue || q == cue)
                        {
                            int other = p == cue ? q : p;
                            if (run.FirstHit < 0) run.FirstHit = other;
                            else if (second < 0 && other != run.FirstHit)
                            {
                                second = other;
                                run.TouchedBoth = true;
                                run.CushionsBeforeSecond = cushions;
                            }
                        }
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if (!b[i].Moving || Math.Abs(b[i].X) < spec.A - R - .001 && Math.Abs(b[i].Y) < spec.B - R - .001) continue;
                        if (holes != null)
                        {
                            int fell = -1;
                            for (int h = 0; h < holes.Length; h++)
                            {
                                double dx = b[i].X - holes[h].x, dy = b[i].Y - holes[h].y;
                                if (dx * dx + dy * dy < holes[h].r * holes[h].r) fell = h;
                            }
                            // Çok sert vurulan top yanaktan sekip masadan çıkmasın: en yakın deliğe düşer.
                            if (fell < 0 && (Math.Abs(b[i].X) > spec.A + .07 || Math.Abs(b[i].Y) > spec.B + .07))
                            {
                                double best = double.MaxValue;
                                for (int h = 0; h < holes.Length; h++)
                                {
                                    double dx = b[i].X - holes[h].x, dy = b[i].Y - holes[h].y, d = dx * dx + dy * dy;
                                    if (d < best) { best = d; fell = h; }
                                }
                            }
                            if (fell >= 0)
                            {
                                double v = Math.Sqrt(b[i].VX * b[i].VX + b[i].VY * b[i].VY);
                                b[i] = default;
                                run.Potted.Add(i);
                                run.PottedIn.Add(fell);
                                run.Moments.Add(new PoolMoment(time, PoolSound.Pocket, i, fell, v));
                                continue;
                            }
                        }
                        foreach (var w in spec.Walls)
                        {
                            double power = Rebound(ref b[i], w, R);
                            if (power <= 0) continue;
                            run.Moments.Add(new PoolMoment(time, PoolSound.Rail, i, w.Rail ? 0 : 1, power));
                            if (run.FirstHit >= 0) run.RailAfterHit = true;
                            if (i == cue && w.Rail) cushions++;
                        }
                    }
                }
                tick++;
                if (record && tick % (int)(1 / Step / PoolRun.Rate) == 0) Snap();
            }
            if (record) Snap();
            run.Duration = time;
            if (run.Potted.Count > 0) run.RailAfterHit = true;
            var final = new double[n * 2];
            for (int i = 0; i < n; i++)
            {
                final[i * 2] = b[i].On ? b[i].X : double.NaN;
                final[i * 2 + 1] = b[i].On ? b[i].Y : double.NaN;
            }
            run.Final = Pack(final);
            return run;
        }

        // Çuha sürtünmesi: önce kayar, değme noktası durunca yuvarlanır.
        static void Friction(ref Ball b, PoolSpec spec, double dt)
        {
            double R = spec.R;
            // Değme noktasının hızı: v + w × (0,0,-R) = (vx - wy R, vy + wx R)
            double ux = b.VX - b.WY * R, uy = b.VY + b.WX * R, u = Math.Sqrt(ux * ux + uy * uy);
            double drop = Slide * Gravity * dt;
            if (u > 3.5 * drop)
            {
                double fx = ux / u, fy = uy / u;
                b.VX -= fx * drop;
                b.VY -= fy * drop;
                double turn = 2.5 * drop / R;
                b.WY += fx * turn;
                b.WX -= fy * turn;
            }
            else
            {
                double v = Math.Sqrt(b.VX * b.VX + b.VY * b.VY), slow = spec.Roll * Gravity * dt;
                if (v <= slow * 1.5) { b.VX = b.VY = b.WX = b.WY = 0; if (Math.Abs(b.WZ) < 1.5) b.WZ = 0; }
                else
                {
                    double k = (v - slow) / v;
                    b.VX *= k;
                    b.VY *= k;
                    b.WX = -b.VY / R;
                    b.WY = b.VX / R;
                }
            }
            double spin = SpinDrag * dt;
            b.WZ = Math.Abs(b.WZ) <= spin ? 0 : b.WZ - Math.Sign(b.WZ) * spin;
            // Yerinde dönen beyaz top oyunu bekletmez.
            b.Moving = b.VX != 0 || b.VY != 0 || b.WX != 0 || b.WY != 0;
            if (!b.Moving) b.WZ = 0;
        }

        static double Hit(ref Ball a, ref Ball c, double R)
        {
            double dx = c.X - a.X, dy = c.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-9) { dx = 1; dy = 0; d = 1; }
            dx /= d;
            dy /= d;
            double closing = (a.VX - c.VX) * dx + (a.VY - c.VY) * dy;
            double push = closing * (1 + BallBounce) / 2;
            a.VX -= push * dx;
            a.VY -= push * dy;
            c.VX += push * dx;
            c.VY += push * dy;
            // Yan falso öteki topu çok az saptırır.
            double tx = -dy, ty = dx, rub = (a.VX - c.VX) * tx + (a.VY - c.VY) * ty + R * (a.WZ + c.WZ);
            double most = .05 * push, side = Math.Max(-most, Math.Min(most, rub / 7));
            a.VX -= side * tx;
            a.VY -= side * ty;
            c.VX += side * tx;
            c.VY += side * ty;
            a.Moving = c.Moving = true;
            return closing;
        }

        static double Rebound(ref Ball b, in PoolSpec.Wall w, double R)
        {
            double ex = w.X2 - w.X1, ey = w.Y2 - w.Y1, len = ex * ex + ey * ey;
            double t = ((b.X - w.X1) * ex + (b.Y - w.Y1) * ey) / len;
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            double nx = b.X - (w.X1 + ex * t), ny = b.Y - (w.Y1 + ey * t), d = Math.Sqrt(nx * nx + ny * ny);
            if (d >= R || d < 1e-9) return 0;
            nx /= d;
            ny /= d;
            b.X += nx * (R - d);
            b.Y += ny * (R - d);
            double into = -(b.VX * nx + b.VY * ny);
            if (into <= 0) return 0;
            double bounce = RailBounce - .025 * Math.Min(into, 6);
            b.VX += nx * into * (1 + bounce);
            b.VY += ny * into * (1 + bounce);
            // Falso bantta açıyı değiştirir.
            double tx = -ny, ty = nx, rub = b.VX * tx + b.VY * ty - R * b.WZ;
            double most = RailGrip * into * (1 + bounce), grip = Math.Max(-most, Math.Min(most, rub * 2 / 7));
            b.VX -= grip * tx;
            b.VY -= grip * ty;
            b.WZ += 2.5 * grip / R;
            // Bant, topu yuvarlayan dönüşün çoğunu alır.
            b.WX *= .35;
            b.WY *= .35;
            return into;
        }
    }
}
