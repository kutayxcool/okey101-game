using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Sport
{
    public enum PoolVariant { EightBall, ThreeCushion }
    public enum PoolStage { Aiming, Rolling, MatchOver }
    public enum PoolGroup { Open, Solids, Stripes }
    public enum PoolEventKind { Shot, Potted, Assigned, Foul, Point, TurnChange, Won, MatchOver }

    public readonly struct PoolEvent
    {
        public readonly PoolEventKind Kind;
        public readonly int Seat, Value;
        public readonly string Message;

        public PoolEvent(PoolEventKind kind, int seat, int value, string message)
        {
            Kind = kind;
            Seat = seat;
            Value = value;
            Message = message;
        }
    }

    /// <summary>
    /// İki kişilik bilardo. Sekiz top bar kuralıyladır: ilk topu sokan o takımı alır; ıska, bantsız vuruş, önce yanlış
    /// topa değmek, rakibin topunu ya da beyazı sokmak fauldür ve rakip beyazı istediği yere koyar. Takımını bitiren
    /// siyahı sokunca kazanır, erken ya da beyazla birlikte sokan kaybeder. Üç bantta beyaz ikinci topa değmeden en az
    /// üç banda çarparsa sayı olur.
    /// </summary>
    public sealed class PoolGame
    {
        public const int PointsToWin = 5; // üç bant

        readonly Random random;
        List<PoolEvent> events = new();
        PoolRun run;
        bool breaking = true;

        public PoolGame(Random random, PoolVariant variant = PoolVariant.EightBall, int breaker = 0)
        {
            this.random = random;
            Variant = variant;
            Breaker = breaker & 1;
            Turn = Breaker;
            Balls = variant == PoolVariant.EightBall ? Rack() : Carom();
            InHand = variant == PoolVariant.EightBall;
        }

        public PoolVariant Variant { get; }
        public PoolSpec Spec => Variant == PoolVariant.EightBall ? PoolSpec.Eight : PoolSpec.Carom;
        public int Breaker { get; }
        public int Turn { get; private set; }
        public PoolStage Stage { get; private set; }
        /// <summary>Topların yeri (PoolTable.Pack): 0 beyaz, 1–7 düz, 8 siyah, 9–15 çizgili; üç bantta 0 beyaz, 1 sarı, 2 kırmızı.</summary>
        public int[] Balls { get; private set; }
        public PoolGroup[] Groups { get; } = { PoolGroup.Open, PoolGroup.Open };
        /// <summary>Sırası gelen beyazı elle koyabilir (açılışta yalnız çizginin gerisine).</summary>
        public bool InHand { get; private set; }
        public bool Breaking => breaking;
        public int[] Points { get; } = new int[2];
        public int[] Shots { get; } = new int[2];
        public PoolShot Shot { get; private set; }
        public int ShotSeq { get; private set; }
        public PoolRun Run => run;
        public string Foul { get; private set; } = "";
        public int Winner { get; private set; } = -1;
        public string Ending { get; private set; } = "";
        public string LastError { get; private set; } = "";

        /// <summary>Bu koltuğun vurduğu top.</summary>
        public int CueBall(int seat) => Variant == PoolVariant.EightBall ? 0 : seat == Breaker ? 0 : 1;

        public List<PoolEvent> TakeEvents()
        {
            var result = events;
            events = new List<PoolEvent>();
            return result;
        }

        void Emit(PoolEventKind kind, int seat, int value = 0, string message = "") => events.Add(new PoolEvent(kind, seat, value, message));

        int[] Rack()
        {
            var s = PoolSpec.Eight;
            var xy = new double[32];
            xy[0] = -s.A / 2;
            var left = Enumerable.Range(1, 15).Where(i => i != 8).OrderBy(_ => random.Next()).ToList();
            // Arka köşelerde biri düz, biri çizgili; ortada siyah.
            int solid = left.First(i => i < 8), stripe = left.First(i => i > 8);
            left.Remove(solid);
            left.Remove(stripe);
            bool flip = random.Next(2) == 0;
            int next = 0;
            double gap = s.R * 2 + .0003;
            for (int row = 0; row < 5; row++)
                for (int k = 0; k <= row; k++)
                {
                    int ball = row == 2 && k == 1 ? 8 : row == 4 && k == 0 ? (flip ? solid : stripe) : row == 4 && k == 4 ? (flip ? stripe : solid) : left[next++];
                    xy[ball * 2] = s.A / 2 + row * gap * .8660254 + (random.NextDouble() - .5) * .0002;
                    xy[ball * 2 + 1] = (k - row * .5) * gap + (random.NextDouble() - .5) * .0002;
                }
            return PoolTable.Pack(xy);
        }

        static int[] Carom()
        {
            var s = PoolSpec.Carom;
            return PoolTable.Pack(new[] { -s.A / 2, .182, -s.A / 2, 0, s.A / 2, 0 });
        }

        /// <summary>Koltuğun masada kalan topları; takım belli değilse boş. Siyah, takım bitince tek hedef olur.</summary>
        public List<int> Targets(int seat)
        {
            var list = new List<int>();
            if (Variant == PoolVariant.ThreeCushion)
            {
                for (int i = 0; i < 3; i++) if (i != CueBall(seat)) list.Add(i);
                return list;
            }
            for (int i = 1; i < 16; i++)
                if (i != 8 && PoolTable.On(Balls, i) && (Groups[seat] == PoolGroup.Open || Groups[seat] == GroupOf(i))) list.Add(i);
            if (list.Count == 0 && PoolTable.On(Balls, 8)) list.Add(8);
            return list;
        }

        public static PoolGroup GroupOf(int ball) => ball is >= 1 and <= 7 ? PoolGroup.Solids : ball >= 9 ? PoolGroup.Stripes : PoolGroup.Open;

        public int Remaining(int seat) => Groups[seat] == PoolGroup.Open ? 7 : Enumerable.Range(1, 15).Count(i => GroupOf(i) == Groups[seat] && PoolTable.On(Balls, i));

        /// <summary>Beyaz bu noktaya konabilir mi? Konamıyorsa neden.</summary>
        public bool CanPlace(double x, double y, out string why)
        {
            why = "";
            var s = Spec;
            if (Math.Abs(x) > s.A - s.R || Math.Abs(y) > s.B - s.R) why = "Top masanın dışına konamaz.";
            else if (breaking && x > -s.A / 2 + .001) why = "Açılışta beyaz çizginin gerisine konur.";
            else
                for (int i = 1; i < 16; i++)
                {
                    if (!PoolTable.On(Balls, i)) continue;
                    double dx = PoolTable.X(Balls, i) - x, dy = PoolTable.Y(Balls, i) - y;
                    if (dx * dx + dy * dy < 4 * s.R * s.R) { why = "Orada başka top var."; break; }
                }
            return why.Length == 0;
        }

        public bool Place(int seat, double x, double y)
        {
            if (Stage != PoolStage.Aiming) return Fail("Toplar duruncaya kadar bekle.");
            if (seat != Turn) return Fail("Sıra sende değil.");
            if (!InHand) return Fail("Beyaz topu şimdi elle koyamazsın.");
            if (double.IsNaN(x) || double.IsNaN(y)) return Fail("Geçersiz yer.");
            if (!CanPlace(x, y, out var why)) return Fail(why);
            Balls = (int[])Balls.Clone();
            Balls[0] = (int)Math.Round(x / PoolTable.Unit);
            Balls[1] = (int)Math.Round(y / PoolTable.Unit);
            return true;
        }

        public bool Shoot(int seat, PoolShot shot)
        {
            if (Stage != PoolStage.Aiming) return Fail("Toplar duruncaya kadar bekle.");
            if (seat != Turn) return Fail("Sıra sende değil.");
            Shot = shot;
            ShotSeq++;
            Shots[seat]++;
            Foul = "";
            run = PoolTable.Run(Spec, Balls, CueBall(seat), shot, false);
            Stage = PoolStage.Rolling;
            Emit(PoolEventKind.Shot, seat);
            return true;
        }

        /// <summary>Toplar durdu: sonuç uygulanır. Sunucu, vuruşun süresi dolunca çağırır.</summary>
        public bool Settle()
        {
            if (Stage != PoolStage.Rolling) return false;
            Stage = PoolStage.Aiming;
            var before = Balls;
            Balls = run.Final;
            if (Variant == PoolVariant.ThreeCushion) SettleCarom();
            else SettleEight(before);
            breaking = false;
            return true;
        }

        void SettleCarom()
        {
            int seat = Turn;
            if (run.TouchedBoth && run.CushionsBeforeSecond >= 3)
            {
                Points[seat]++;
                Emit(PoolEventKind.Point, seat, Points[seat], $"{run.CushionsBeforeSecond} bant, sayı!");
                if (Points[seat] >= PointsToWin) Win(seat, $"{PointsToWin} sayıya ulaştı");
                return;
            }
            Pass();
        }

        void SettleEight(int[] before)
        {
            int seat = Turn;
            bool scratch = run.Potted.Contains(0), black = run.Potted.Contains(8);
            var mine = Groups[seat];
            bool onBlack = mine != PoolGroup.Open && !Enumerable.Range(1, 15).Any(i => GroupOf(i) == mine && PoolTable.On(before, i));
            var potted = run.Potted.Where(i => i != 0 && i != 8).ToList();
            foreach (int ball in run.Potted.Where(i => i != 0)) Emit(PoolEventKind.Potted, seat, ball);

            if (black && breaking)
            {
                // Açılışta giren siyah yerine döner.
                Respot(8, Spec.A / 2, 0);
                black = false;
            }
            string foul = scratch ? "Beyaz deliğe girdi" : run.FirstHit < 0 ? "Hiçbir topa değmedi"
                : !breaking && mine != PoolGroup.Open && !onBlack && GroupOf(run.FirstHit) != mine ? run.FirstHit == 8 ? "Önce siyaha değdi" : "Önce rakibin topuna değdi"
                : !breaking && mine == PoolGroup.Open && run.FirstHit == 8 ? "Önce siyaha değdi"
                : onBlack && run.FirstHit != 8 ? "Önce rakibin topuna değdi"
                : !run.RailAfterHit ? "Hiçbir top banda değmedi" : "";

            if (black)
            {
                if (onBlack && foul.Length == 0) Win(seat, "Siyahı soktu");
                else Win(1 - seat, !onBlack ? "Rakibi siyahı erken soktu" : scratch ? "Rakibi siyahla birlikte beyazı da soktu" : "Rakibi siyahı faulle soktu");
                return;
            }
            if (mine == PoolGroup.Open && potted.Count > 0 && foul.Length == 0)
            {
                mine = Groups[seat] = GroupOf(potted[0]);
                Groups[1 - seat] = mine == PoolGroup.Solids ? PoolGroup.Stripes : PoolGroup.Solids;
                Emit(PoolEventKind.Assigned, seat, (int)mine, mine == PoolGroup.Solids ? "Düzler senin" : "Çizgililer senin");
            }
            else if (foul.Length == 0 && mine != PoolGroup.Open && potted.Count > 0 && potted.All(i => GroupOf(i) != mine)) foul = "Rakibin topunu soktu";

            if (foul.Length > 0)
            {
                Foul = foul;
                Emit(PoolEventKind.Foul, seat, 0, foul);
                if (scratch) Respot(0, -Spec.A / 2, 0);
                Pass();
                InHand = true;
                return;
            }
            InHand = false;
            if (mine != PoolGroup.Open && potted.Any(i => GroupOf(i) == mine)) return; // sokan devam eder
            Pass();
        }

        void Pass()
        {
            Turn = 1 - Turn;
            InHand = false;
            Emit(PoolEventKind.TurnChange, Turn);
        }

        // Topu noktasına, doluysa uzun eksende en yakın boş yere koyar.
        void Respot(int ball, double x, double y)
        {
            Balls = (int[])Balls.Clone();
            Balls[ball * 2] = PoolTable.Gone;
            for (int i = 0; i < 400; i++)
            {
                double px = x + ((i & 1) == 0 ? 1 : -1) * (i + 1) / 2 * .004;
                if (Math.Abs(px) > Spec.A - Spec.R) continue;
                bool free = true;
                for (int j = 0; j < 16 && free; j++)
                {
                    if (j == ball || !PoolTable.On(Balls, j)) continue;
                    double dx = PoolTable.X(Balls, j) - px, dy = PoolTable.Y(Balls, j) - y;
                    free = dx * dx + dy * dy > 4.05 * Spec.R * Spec.R;
                }
                if (!free) continue;
                Balls[ball * 2] = (int)Math.Round(px / PoolTable.Unit);
                Balls[ball * 2 + 1] = (int)Math.Round(y / PoolTable.Unit);
                return;
            }
        }

        void Win(int seat, string how)
        {
            Winner = seat;
            Ending = how;
            Stage = PoolStage.MatchOver;
            Emit(PoolEventKind.Won, seat, 0, how);
            Emit(PoolEventKind.MatchOver, seat);
        }

        /// <summary>Pes eden ya da masadan kalkan kaybeder.</summary>
        public bool Resign(int seat)
        {
            if (Stage == PoolStage.MatchOver || (seat & 1) != seat) return Fail("Maç bitti.");
            Win(1 - seat, "Rakibi pes etti");
            return true;
        }

        bool Fail(string why)
        {
            LastError = why;
            return false;
        }
    }
}
