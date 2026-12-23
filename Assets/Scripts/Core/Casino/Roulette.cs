using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;

namespace Okey.Core.Casino
{
    public enum RouletteBetKind { Straight, Split, Street, Trio, Corner, SixLine, Dozen, Column, Red, Black, Odd, Even, Low, High }
    public enum RouletteStage { Betting, Spinning, Result }

    // Bir bahis: tür + alan (A) + miktar. Alan anlamı:
    // Straight: sayı 0..36 · Split: küçük sayı*37 + büyük sayı (yan yana ya da alt alta, 0 ile 1/2/3)
    // Street: satır 0..11 (3r+1..3r+3) · Trio: 0 = {0,1,2}, 1 = {0,2,3} · Corner: sol üst sayı n ({n,n+1,n+3,n+4}), 0 = {0,1,2,3}
    // SixLine: satır 0..10 (iki satır) · Dozen/Column: 0..2 · diğerleri: A kullanılmaz.
    [Serializable]
    public struct RouletteBet
    {
        public RouletteBetKind Kind;
        public int A, Amount;
        public RouletteBet(RouletteBetKind kind, int a, int amount) { Kind = kind; A = a; Amount = amount; }
        public int[] Numbers => Roulette.Cover(Kind, A);
        public int Multiplier => 36 / Numbers.Length - 1;
    }

    // Tek sıfırlı (Avrupa) rulet. Kasa sınırsızdır. Sunucuda çalışır; bahis süresini Match yürütür.
    public sealed class Roulette
    {
        public const int Seats = 6;
        public static readonly int[] WheelOrder =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24,
            16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
        };
        static readonly HashSet<int> reds = new() { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        public static readonly int[] Chips = { 100, 500, 1000, 5000, 25000 };

        readonly Random random;
        readonly List<RouletteBet>[] bets = Enumerable.Range(0, Seats).Select(_ => new List<RouletteBet>()).ToArray();
        readonly List<RouletteBet>[] lastBets = Enumerable.Range(0, Seats).Select(_ => new List<RouletteBet>()).ToArray();
        readonly int[] bank = new int[Seats], lastNet = new int[Seats], lastWin = new int[Seats];
        readonly List<int> history = new();

        public RouletteStage Stage { get; private set; }
        public int Result { get; private set; } = -1;
        public int Round { get; private set; }
        public int MinBet { get; }
        public int MaxTotal { get; }
        public IReadOnlyList<int> History => history;

        public Roulette(Random random, int minBet = 100, int maxTotal = 0)
        {
            this.random = random ?? new Random();
            MinBet = Math.Max(1, minBet);
            MaxTotal = maxTotal > 0 ? maxTotal : MinBet * 1000;
        }

        public static bool IsRed(int n) => reds.Contains(n);
        public static bool IsBlack(int n) => n > 0 && !reds.Contains(n);

        public static int[] Cover(RouletteBetKind kind, int a)
        {
            switch (kind)
            {
                case RouletteBetKind.Straight: return a is >= 0 and <= 36 ? new[] { a } : null;
                case RouletteBetKind.Split:
                {
                    int x = a / 37, y = a % 37;
                    if (a < 0 || x >= y || y > 36) return null;
                    bool ok = x == 0 ? y <= 3
                        : (y == x + 1 && x % 3 != 0) || y == x + 3;
                    return ok ? new[] { x, y } : null;
                }
                case RouletteBetKind.Street: return a is >= 0 and <= 11 ? new[] { 3 * a + 1, 3 * a + 2, 3 * a + 3 } : null;
                case RouletteBetKind.Trio: return a == 0 ? new[] { 0, 1, 2 } : a == 1 ? new[] { 0, 2, 3 } : null;
                case RouletteBetKind.Corner:
                    if (a == 0) return new[] { 0, 1, 2, 3 };
                    return a is >= 1 and <= 32 && a % 3 != 0 ? new[] { a, a + 1, a + 3, a + 4 } : null;
                case RouletteBetKind.SixLine:
                    return a is >= 0 and <= 10 ? Enumerable.Range(3 * a + 1, 6).ToArray() : null;
                case RouletteBetKind.Dozen: return a is >= 0 and <= 2 ? Enumerable.Range(12 * a + 1, 12).ToArray() : null;
                case RouletteBetKind.Column:
                    return a is >= 0 and <= 2 ? Enumerable.Range(0, 12).Select(r => 3 * r + 1 + a).ToArray() : null;
                case RouletteBetKind.Red: return reds.OrderBy(n => n).ToArray();
                case RouletteBetKind.Black: return Enumerable.Range(1, 36).Where(n => !reds.Contains(n)).ToArray();
                case RouletteBetKind.Odd: return Enumerable.Range(1, 36).Where(n => n % 2 == 1).ToArray();
                case RouletteBetKind.Even: return Enumerable.Range(1, 36).Where(n => n % 2 == 0).ToArray();
                case RouletteBetKind.Low: return Enumerable.Range(1, 18).ToArray();
                case RouletteBetKind.High: return Enumerable.Range(19, 18).ToArray();
                default: return null;
            }
        }

        public int Bank(int seat) => bank[seat];
        public void SetBank(int seat, int chips) => bank[seat] = Math.Max(0, chips);
        public IReadOnlyList<RouletteBet> Bets(int seat) => bets[seat];
        public int Staked(int seat) => bets[seat].Sum(b => b.Amount);
        public int LastNet(int seat) => lastNet[seat];
        public int LastWin(int seat) => lastWin[seat];
        public bool HasLastBets(int seat) => lastBets[seat].Count > 0;

        public bool Place(int seat, RouletteBet bet)
        {
            if (Stage != RouletteStage.Betting || (uint)seat >= Seats || bet.Amount < MinBet) return false;
            if (Cover(bet.Kind, bet.A) == null) return false;
            if (bet.Amount > bank[seat] || Staked(seat) + bet.Amount > MaxTotal) return false;
            bank[seat] -= bet.Amount;
            int i = bets[seat].FindIndex(b => b.Kind == bet.Kind && b.A == bet.A);
            if (i >= 0) bets[seat][i] = new RouletteBet(bet.Kind, bet.A, bets[seat][i].Amount + bet.Amount);
            else bets[seat].Add(bet);
            return true;
        }

        public bool Clear(int seat)
        {
            if (Stage != RouletteStage.Betting || (uint)seat >= Seats) return false;
            bank[seat] += Staked(seat);
            bets[seat].Clear();
            return true;
        }

        // Önceki turun bahislerini yeniden koyar (yetecek kadar fiş varsa).
        public bool Repeat(int seat)
        {
            if (Stage != RouletteStage.Betting || (uint)seat >= Seats || lastBets[seat].Count == 0) return false;
            int need = lastBets[seat].Sum(b => b.Amount);
            if (need > bank[seat] || Staked(seat) + need > MaxTotal) return false;
            foreach (var b in lastBets[seat]) Place(seat, b);
            return true;
        }

        public bool AnyBet => bets.Any(b => b.Count > 0);

        // Bahisler kapanır, top atılır. Sonuç burada belirlenir; tekerlek animasyonu bu sayıya iner.
        public int Spin(int? forced = null)
        {
            if (Stage != RouletteStage.Betting) return Result;
            Result = forced is >= 0 and <= 36 ? forced.Value : random.Next(37);
            Stage = RouletteStage.Spinning;
            return Result;
        }

        public void Settle()
        {
            if (Stage != RouletteStage.Spinning) return;
            Round++;
            history.Insert(0, Result);
            if (history.Count > 12) history.RemoveAt(history.Count - 1);
            for (int s = 0; s < Seats; s++)
            {
                int staked = Staked(s), won = 0;
                foreach (var b in bets[s])
                    if (Array.IndexOf(b.Numbers, Result) >= 0) won += b.Amount * (b.Multiplier + 1);
                bank[s] += won;
                lastWin[s] = won;
                lastNet[s] = won - staked;
                if (bets[s].Count > 0)
                {
                    lastBets[s].Clear();
                    lastBets[s].AddRange(bets[s]);
                }
            }
            Stage = RouletteStage.Result;
        }

        public void NewRound()
        {
            if (Stage != RouletteStage.Result) return;
            foreach (var b in bets) b.Clear();
            Stage = RouletteStage.Betting;
        }

        public static string ColorName(int n) => n == 0 ? "Yeşil" : IsRed(n) ? "Kırmızı" : "Siyah";

        public static string BetName(RouletteBetKind kind, int a) => kind switch
        {
            RouletteBetKind.Straight => a.ToString(),
            RouletteBetKind.Split => $"{a / 37}-{a % 37}",
            RouletteBetKind.Street => $"Sıra {3 * a + 1}-{3 * a + 3}",
            RouletteBetKind.Trio => a == 0 ? "0-1-2" : "0-2-3",
            RouletteBetKind.Corner => a == 0 ? "0-1-2-3" : $"Köşe {a}-{a + 4}",
            RouletteBetKind.SixLine => $"Altılı {3 * a + 1}-{3 * a + 6}",
            RouletteBetKind.Dozen => $"{a + 1}. düzine",
            RouletteBetKind.Column => $"{a + 1}. sütun",
            RouletteBetKind.Red => "Kırmızı", RouletteBetKind.Black => "Siyah",
            RouletteBetKind.Odd => "Tek", RouletteBetKind.Even => "Çift",
            RouletteBetKind.Low => "1-18", RouletteBetKind.High => "19-36",
            _ => "?"
        };
    }

    public static class RouletteBot
    {
        // Botlar tur başına 1-3 bahis koyar: kolay botlar tek sayılara dağıtır, zorlar renk/düzine sever.
        public static IEnumerable<RouletteBet> Choose(Roulette g, int seat, Random r, Difficulty d)
        {
            int budget = Math.Min(g.Bank(seat), g.MinBet * (2 + r.Next(6)));
            if (budget < g.MinBet) yield break;
            int count = 1 + r.Next(3);
            for (int i = 0; i < count && budget >= g.MinBet; i++)
            {
                int amount = Math.Max(g.MinBet, budget / (count - i) / g.MinBet * g.MinBet);
                budget -= amount;
                int roll = r.Next(10);
                if (d == Difficulty.Easy || roll < 3)
                    yield return new RouletteBet(RouletteBetKind.Straight, r.Next(37), amount);
                else if (roll < 6)
                    yield return new RouletteBet(r.Next(2) == 0 ? RouletteBetKind.Red : RouletteBetKind.Black, 0, amount);
                else if (roll < 8)
                    yield return new RouletteBet(RouletteBetKind.Dozen, r.Next(3), amount);
                else
                    yield return new RouletteBet(RouletteBetKind.Corner, new[] { 1, 5, 13, 17, 26, 29 }[r.Next(6)], amount);
            }
        }
    }
}
