using System;
using System.Collections.Generic;

namespace Okey.Core.Sport
{
    public enum DartStage { Throwing, VisitOver, MatchOver }
    public enum DartEventKind { Thrown, Visit, Bust, Max, LegWon, NewLeg, MatchOver }

    public readonly struct DartEvent
    {
        public readonly DartEventKind Kind;
        public readonly int Seat, Value;
        public readonly string Message;

        public DartEvent(DartEventKind kind, int seat, int value, string message)
        {
            Kind = kind;
            Seat = seat;
            Value = value;
            Message = message;
        }
    }

    /// <summary>
    /// Turnuva kurallı dart: 501 ya da 301'den geriye sayılır, tam sıfıra çift halkayla (ya da tam göbekle) inilir.
    /// Sıfırın altına düşen, 1'de kalan ya da çiftsiz sıfırlayan patlar ve sayısı turun başına döner.
    /// </summary>
    public sealed class DartGame
    {
        public static readonly int[] StartOptions = { 501, 301 };
        public static readonly int[] LegOptions = { 1, 2, 3 };

        readonly int n;
        readonly List<DartHit> visit = new();
        List<DartEvent> events = new();
        int legStarter;

        public DartGame(int players, int start = 501, int legs = 1, int starter = 0)
        {
            n = Math.Max(1, players);
            Start = start;
            LegsToWin = Math.Max(1, legs);
            Score = new int[n];
            Legs = new int[n];
            Thrown = new int[n];
            Taken = new int[n];
            Best = new int[n];
            legStarter = ((starter % n) + n) % n;
            NewLeg();
        }

        public int Start { get; }
        public int LegsToWin { get; }
        /// <summary>Kalan sayı.</summary>
        public int[] Score { get; }
        public int[] Legs { get; }
        /// <summary>Maç boyunca atılan ok ve düşülen sayı: üç ok ortalaması bunlardan çıkar.</summary>
        public int[] Thrown { get; }
        public int[] Taken { get; }
        /// <summary>Tek turda düşülen en çok sayı.</summary>
        public int[] Best { get; }
        public int Leg { get; private set; }
        public int Turn { get; private set; }
        public DartStage Stage { get; private set; }
        public int Winner { get; private set; } = -1;
        public bool Busted { get; private set; }
        /// <summary>Bu tur bir leg kazandırdı mı?</summary>
        public bool LegWon { get; private set; }
        public int VisitStart { get; private set; }
        public IReadOnlyList<DartHit> Visit => visit;
        public int DartsLeft => Stage == DartStage.Throwing ? 3 - visit.Count : 0;
        public int VisitPoints => VisitStart - Score[Turn];
        public string LastError { get; private set; } = "";

        public double Average(int seat) => Thrown[seat] == 0 ? 0 : Taken[seat] * 3.0 / Thrown[seat];

        public List<DartEvent> TakeEvents()
        {
            var result = events;
            events = new List<DartEvent>();
            return result;
        }

        void NewLeg()
        {
            for (int i = 0; i < n; i++) Score[i] = Start;
            Leg++;
            Turn = legStarter;
            BeginVisit();
            if (Leg > 1) events.Add(new DartEvent(DartEventKind.NewLeg, Turn, Leg, $"{Leg}. leg"));
        }

        void BeginVisit()
        {
            visit.Clear();
            VisitStart = Score[Turn];
            Busted = LegWon = false;
            Stage = DartStage.Throwing;
        }

        public bool Throw(int seat, double x, double y)
        {
            if (Stage != DartStage.Throwing) return Fail("Oklar tahtadan toplanıyor.");
            if (seat != Turn) return Fail("Sıra sende değil.");
            if (double.IsNaN(x) || double.IsNaN(y)) return Fail("Geçersiz atış.");
            x = Math.Max(-260, Math.Min(260, x));
            y = Math.Max(-260, Math.Min(260, y));
            var hit = DartBoard.Hit(x, y);
            visit.Add(hit);
            Thrown[seat]++;
            int left = Score[seat] - hit.Points;
            events.Add(new DartEvent(DartEventKind.Thrown, seat, hit.Points, hit.Name));
            if (left < 0 || left == 1 || left == 0 && !hit.Double)
            {
                // Bu turda düşülenler geri gelir.
                Taken[seat] -= VisitStart - Score[seat];
                Score[seat] = VisitStart;
                Busted = true;
                Stage = DartStage.VisitOver;
                events.Add(new DartEvent(DartEventKind.Bust, seat, 0, left == 0 ? "Patladı: çiftle bitmeli" : "Patladı"));
                return true;
            }
            Score[seat] = left;
            Taken[seat] += hit.Points;
            if (left == 0)
            {
                Finish(seat);
                return true;
            }
            if (visit.Count == 3) EndOfVisit(seat);
            return true;
        }

        void EndOfVisit(int seat)
        {
            int points = VisitStart - Score[seat];
            Best[seat] = Math.Max(Best[seat], points);
            Stage = DartStage.VisitOver;
            events.Add(new DartEvent(points == 180 ? DartEventKind.Max : DartEventKind.Visit, seat, points, points == 180 ? "YÜZ SEKSEN!" : points.ToString()));
        }

        void Finish(int seat)
        {
            Best[seat] = Math.Max(Best[seat], VisitStart);
            Legs[seat]++;
            LegWon = true;
            events.Add(new DartEvent(DartEventKind.LegWon, seat, VisitStart, $"{VisitStart} ile bitirdi"));
            if (Legs[seat] >= LegsToWin)
            {
                Winner = seat;
                Stage = DartStage.MatchOver;
                events.Add(new DartEvent(DartEventKind.MatchOver, seat, 0, ""));
            }
            else Stage = DartStage.VisitOver;
        }

        /// <summary>Oklar toplandı: sıra geçer ya da yeni leg başlar (başlayan her legde değişir).</summary>
        public bool Next()
        {
            if (Stage != DartStage.VisitOver) return false;
            if (LegWon)
            {
                legStarter = (legStarter + 1) % n;
                NewLeg();
                return true;
            }
            Turn = (Turn + 1) % n;
            BeginVisit();
            return true;
        }

        bool Fail(string why)
        {
            LastError = why;
            return false;
        }
    }

    /// <summary>Dart botu: 0–5 arası altı güç. Hedefi bilir, eli titrer.</summary>
    public static class DartBot
    {
        /// <summary>Oka sapma veren titremenin yarıçapı (mm).</summary>
        public static readonly double[] Spread = { 52, 41, 32, 24, 17.5, 12 };

        public static int LevelFor(Bot.Difficulty difficulty) => difficulty == Bot.Difficulty.Easy ? 0 : difficulty == Bot.Difficulty.Hard ? 4 : 2;

        public static (int number, int times) Target(int score, int darts, int level)
        {
            level = Math.Max(0, Math.Min(5, level));
            var road = DartBoard.Checkout(score, darts);
            if (road != null && (road.Length == 1 || level >= 1 || score <= 60)) return road[0];
            if (score <= 60)
            {
                // Bu okla bitmez: tek sayıysa çifte, 40'tan çoksa 40'a indir.
                if (score % 2 == 1) return (score - 32 is > 0 and <= 20 ? score - 32 : 1, 1);
                if (score > 40) return (score - 40, 1);
            }
            return level >= 2 ? (20, 3) : level == 1 ? (20, 1) : (25, 1);
        }

        public static (double x, double y) Throw(DartGame game, int level, Random random)
        {
            level = Math.Max(0, Math.Min(5, level));
            var aim = Target(game.Score[game.Turn], game.DartsLeft, level);
            var (x, y) = DartBoard.Middle(aim.number, aim.times);
            double r = Spread[level] * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * .75, a = random.NextDouble() * Math.PI * 2;
            return (x + Math.Cos(a) * r, y + Math.Sin(a) * r);
        }
    }
}
