using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;

namespace Okey.Core.Casino
{
    public enum PokerStage { Waiting, PreFlop, Flop, Turn, River, HandOver, Finished }
    public enum PokerMove { Fold, Check, Call, Raise, AllIn }

    public sealed class PokerSeat
    {
        public bool Seated, InHand, Folded, AllIn, Acted, Out;
        public int Stack, Bet, Committed, Place;
        public readonly int[] Hole = { -1, -1 };
        public PokerMove? LastMove;
        public bool Live => InHand && !Folded;
        public bool CanAct => InHand && !Folded && !AllIn;
    }

    public sealed class PokerWin
    {
        public int Seat, Amount, Score = -1;
    }

    // Texas Hold'em, limitsiz. Nakit masa (fiş cüzdandan, istenince kalkılır) ya da turnuva
    // (herkes eşit fişle başlar, körler her HandsPerLevel elde artar, son kalan kazanır). Yan potlar desteklenir.
    public sealed class PokerGame
    {
        public const int MaxSeats = 6, HandsPerLevel = 6, TournamentChips = 1500;
        static readonly double[] LevelFactors = { 1, 1.5, 2.5, 5, 7.5, 10, 15, 20, 30, 50, 100 };
        public static readonly int[] BigBlinds = { 20, 100, 200, 1000 };

        readonly Random random;
        readonly Func<Shoe> shoeFactory;
        readonly List<int> board = new();
        readonly List<PokerWin> results = new();
        Shoe shoe;

        public PokerSeat[] Seats { get; } = Enumerable.Range(0, MaxSeats).Select(_ => new PokerSeat()).ToArray();
        public bool Tournament { get; }
        public int BaseBigBlind { get; }
        public int SmallBlind { get; private set; }
        public int BigBlind { get; private set; }
        public int Level { get; private set; }
        public int Button { get; private set; } = -1;
        public int Turn { get; private set; } = -1;
        public int CurrentBet { get; private set; }
        public int MinRaise { get; private set; }
        public int HandNumber { get; private set; }
        public PokerStage Stage { get; private set; }
        public bool Showdown { get; private set; }
        public IReadOnlyList<int> Board => board;
        public IReadOnlyList<PokerWin> Results => results;
        public int Pot => Seats.Sum(s => s.Committed);
        public bool Betting => Stage is PokerStage.PreFlop or PokerStage.Flop or PokerStage.Turn or PokerStage.River;

        public PokerGame(Random random, bool tournament, int bigBlind = 20, Func<Shoe> shoes = null)
        {
            this.random = random ?? new Random();
            Tournament = tournament;
            BaseBigBlind = Math.Max(2, bigBlind / 2 * 2);
            shoeFactory = shoes ?? (() => new Shoe(this.random));
            SetBlinds();
        }

        void SetBlinds()
        {
            double f = Tournament ? LevelFactors[Math.Min(Level, LevelFactors.Length - 1)] : 1;
            BigBlind = (int)Math.Round(BaseBigBlind * f / 2) * 2;
            SmallBlind = BigBlind / 2;
        }

        public int BuyIn => Tournament ? TournamentChips * BaseBigBlind / 20 : BaseBigBlind * 100;
        public int MinBuyIn => Tournament ? BuyIn : BaseBigBlind * 20;

        public bool Sit(int seat, int stack)
        {
            if ((uint)seat >= MaxSeats || Seats[seat].Seated || stack <= 0) return false;
            if (Tournament && HandNumber > 0) return false;
            var p = Seats[seat];
            p.Seated = true;
            p.Out = false;
            p.Stack = stack;
            p.InHand = false;
            p.Place = 0;
            return true;
        }

        // Kalkan oyuncunun elindeki fiş geri döner. Elin ortasında kalkarsa eli bırakmış sayılır.
        public int Stand(int seat)
        {
            var p = Seats[seat];
            if (!p.Seated) return 0;
            if (Betting && p.Live)
            {
                if (Turn == seat) Act(seat, PokerMove.Fold);
                else { p.Folded = true; CheckEnd(); }
            }
            int chips = p.Stack;
            p.Stack = 0;
            p.Seated = false;
            if (Tournament && !p.Out) { p.Out = true; p.Place = Seats.Count(x => x.Seated && !x.Out) + 1; }
            return chips;
        }

        public bool AddChips(int seat, int amount)
        {
            if (Tournament || Betting || amount <= 0 || !Seats[seat].Seated) return false;
            Seats[seat].Stack += amount;
            return true;
        }

        int NextSeat(int from, Func<PokerSeat, bool> ok)
        {
            for (int i = 1; i <= MaxSeats; i++)
            {
                int s = ((from + i) % MaxSeats + MaxSeats) % MaxSeats;
                if (ok(Seats[s])) return s;
            }
            return -1;
        }

        public bool StartHand()
        {
            if (Betting || Stage == PokerStage.Finished) return false;
            var players = Enumerable.Range(0, MaxSeats).Where(s => Seats[s].Seated && Seats[s].Stack > 0 && !Seats[s].Out).ToList();
            if (players.Count < 2)
            {
                if (Tournament && HandNumber > 0 && players.Count == 1)
                {
                    Seats[players[0]].Place = 1;
                    Stage = PokerStage.Finished;
                }
                else Stage = PokerStage.Waiting;
                return false;
            }
            if (Tournament) { Level = HandNumber / HandsPerLevel; SetBlinds(); }
            HandNumber++;
            board.Clear();
            results.Clear();
            Showdown = false;
            shoe = shoeFactory();
            foreach (var p in Seats)
            {
                p.InHand = p.Seated && p.Stack > 0 && !p.Out;
                p.Folded = p.AllIn = p.Acted = false;
                p.Bet = p.Committed = 0;
                p.Hole[0] = p.Hole[1] = -1;
                p.LastMove = null;
            }
            Button = NextSeat(Button, p => p.InHand);
            int sb, bb;
            if (players.Count == 2) { sb = Button; bb = NextSeat(sb, p => p.InHand); }
            else { sb = NextSeat(Button, p => p.InHand); bb = NextSeat(sb, p => p.InHand); }
            Put(sb, SmallBlind);
            Put(bb, BigBlind);
            CurrentBet = BigBlind;
            MinRaise = BigBlind;
            for (int round = 0; round < 2; round++)
            {
                int s = Button;
                for (int k = 0; k < players.Count; k++)
                {
                    s = NextSeat(s, p => p.InHand);
                    Seats[s].Hole[round] = shoe.Draw();
                }
            }
            Stage = PokerStage.PreFlop;
            Turn = bb;
            if (!CheckEnd()) MoveTurn();
            return true;
        }

        void Put(int seat, int amount)
        {
            var p = Seats[seat];
            amount = Math.Min(amount, p.Stack);
            p.Stack -= amount;
            p.Bet += amount;
            p.Committed += amount;
            if (p.Stack == 0) p.AllIn = true;
        }

        public int ToCall(int seat) => Math.Max(0, CurrentBet - Seats[seat].Bet);
        public int MaxRaiseTo(int seat) => Seats[seat].Bet + Seats[seat].Stack;
        public int MinRaiseTo(int seat) => Math.Min(MaxRaiseTo(seat), CurrentBet + MinRaise);
        public bool CanCheck(int seat) => ToCall(seat) == 0;
        public bool CanRaise(int seat) => MaxRaiseTo(seat) > CurrentBet;

        public bool Act(int seat, PokerMove move, int raiseTo = 0)
        {
            if (!Betting || seat != Turn) return false;
            var p = Seats[seat];
            if (!p.CanAct) return false;
            switch (move)
            {
                case PokerMove.Fold:
                    p.Folded = true;
                    break;
                case PokerMove.Check:
                    if (ToCall(seat) > 0) return false;
                    break;
                case PokerMove.Call:
                    if (ToCall(seat) == 0) move = PokerMove.Check;
                    else Put(seat, ToCall(seat));
                    break;
                case PokerMove.AllIn:
                    raiseTo = MaxRaiseTo(seat);
                    if (raiseTo <= CurrentBet) { Put(seat, p.Stack); break; }
                    RaiseTo(seat, raiseTo);
                    break;
                case PokerMove.Raise:
                    if (!CanRaise(seat)) return false;
                    if (raiseTo >= MaxRaiseTo(seat)) { raiseTo = MaxRaiseTo(seat); move = PokerMove.AllIn; }
                    else if (raiseTo < MinRaiseTo(seat)) return false;
                    RaiseTo(seat, raiseTo);
                    break;
            }
            p.Acted = true;
            p.LastMove = move;
            if (p.Stack == 0 && move != PokerMove.Fold) p.AllIn = true;
            if (!CheckEnd()) MoveTurn();
            return true;
        }

        void RaiseTo(int seat, int to)
        {
            int size = to - CurrentBet;
            Put(seat, to - Seats[seat].Bet);
            if (size >= MinRaise)
            {
                MinRaise = size;
                foreach (var o in Seats) if (o != Seats[seat]) o.Acted = false;
            }
            CurrentBet = Math.Max(CurrentBet, to);
        }

        bool BettingDone()
        {
            var able = Seats.Where(s => s.CanAct).ToList();
            if (able.Count == 0) return true;
            if (able.Count == 1 && able[0].Bet >= Seats.Where(s => s.Live).Max(s => s.Bet)) return true;
            return able.All(s => s.Acted && s.Bet == CurrentBet);
        }

        // Elin bitip bitmediğine bakar; bittiyse ya da sokak kapandıysa ilerletir.
        bool CheckEnd()
        {
            var live = Enumerable.Range(0, MaxSeats).Where(s => Seats[s].Live).ToList();
            if (live.Count == 1)
            {
                var w = new PokerWin { Seat = live[0], Amount = Pot };
                Seats[live[0]].Stack += w.Amount;
                results.Add(w);
                FinishHand();
                return true;
            }
            if (!BettingDone()) return false;
            while (true)
            {
                foreach (var p in Seats) { p.Bet = 0; p.Acted = false; }
                CurrentBet = 0;
                MinRaise = BigBlind;
                if (Stage == PokerStage.River) { ResolveShowdown(); return true; }
                Stage++;
                int deal = Stage == PokerStage.Flop ? 3 : 1;
                for (int i = 0; i < deal; i++) board.Add(shoe.Draw());
                if (Seats.Count(s => s.CanAct) >= 2) break;
            }
            Turn = Button;
            MoveTurn();
            return true;
        }

        void MoveTurn()
        {
            Turn = NextSeat(Turn, p => p.CanAct && (!p.Acted || p.Bet < CurrentBet));
        }

        void ResolveShowdown()
        {
            Showdown = true;
            var live = Enumerable.Range(0, MaxSeats).Where(s => Seats[s].Live).ToList();
            var scores = new Dictionary<int, int>();
            foreach (int s in live)
                scores[s] = PokerHand.Best(board.Concat(Seats[s].Hole).ToList());
            var remaining = Seats.Select(s => s.Committed).ToArray();
            var won = new int[MaxSeats];
            int[] lastWinners = null;
            while (live.Any(s => remaining[s] > 0))
            {
                int level = live.Where(s => remaining[s] > 0).Min(s => remaining[s]);
                var eligible = live.Where(s => remaining[s] > 0).ToList();
                int pot = 0;
                for (int s = 0; s < MaxSeats; s++)
                {
                    int take = Math.Min(remaining[s], level);
                    remaining[s] -= take;
                    pot += take;
                }
                int best = eligible.Max(s => scores[s]);
                var winners = eligible.Where(s => scores[s] == best).ToArray();
                Split(pot, winners, won);
                lastWinners = winners;
            }
            int leftover = remaining.Sum();
            if (leftover > 0 && lastWinners != null) Split(leftover, lastWinners, won);
            for (int s = 0; s < MaxSeats; s++)
            {
                if (won[s] == 0 && !live.Contains(s)) continue;
                Seats[s].Stack += won[s];
                results.Add(new PokerWin { Seat = s, Amount = won[s], Score = live.Contains(s) ? scores[s] : -1 });
            }
            FinishHand();
        }

        void Split(int pot, int[] winners, int[] won)
        {
            int share = pot / winners.Length, odd = pot - share * winners.Length;
            foreach (int w in winners) won[w] += share;
            // Artan fiş, düğmeden sonraki ilk kazanana.
            for (int i = 1; i <= MaxSeats && odd > 0; i++)
            {
                int s = (Button + i) % MaxSeats;
                if (Array.IndexOf(winners, s) >= 0) { won[s] += odd; odd = 0; }
            }
        }

        void FinishHand()
        {
            Stage = PokerStage.HandOver;
            Turn = -1;
            if (!Tournament) return;
            var busted = Enumerable.Range(0, MaxSeats).Where(s => Seats[s].InHand && Seats[s].Stack == 0 && !Seats[s].Out).ToList();
            int alive = Seats.Count(p => p.Seated && !p.Out && p.Stack > 0);
            foreach (int s in busted)
            {
                Seats[s].Out = true;
                Seats[s].Place = alive + 1;
            }
            if (alive == 1)
            {
                int w = Array.FindIndex(Seats, p => p.Seated && !p.Out && p.Stack > 0);
                Seats[w].Place = 1;
                Stage = PokerStage.Finished;
            }
        }

        public int Winner => Stage == PokerStage.Finished ? Array.FindIndex(Seats, p => p.Place == 1) : -1;

        public static string MoveText(PokerMove m) => m switch
        {
            PokerMove.Fold => "Pas", PokerMove.Check => "Kontrol", PokerMove.Call => "Gör",
            PokerMove.Raise => "Artır", PokerMove.AllIn => "Hepsi", _ => ""
        };
    }

    // Poker botu. Kolay: sık görür, nadiren artırır. Orta: el gücü + pot oranı. Zor: Monte Carlo eşitlik ve ara sıra blöf.
    public static class PokerBot
    {
        public static (PokerMove move, int raiseTo) Choose(PokerGame g, int seat, Random r, Difficulty d)
        {
            var me = g.Seats[seat];
            int toCall = g.ToCall(seat), pot = g.Pot;
            int opponents = Math.Max(1, g.Seats.Count(s => s.Live) - 1);
            double strength = Strength(g, seat, r, d, opponents);
            double odds = toCall == 0 ? 0 : toCall / (double)(pot + toCall);
            double noise = d switch { Difficulty.Easy => .25, Difficulty.Normal => .1, _ => .05 };
            strength = Math.Max(0, Math.Min(1, strength + (r.NextDouble() * 2 - 1) * noise));

            double raiseAt = d == Difficulty.Easy ? .8 : g.Stage == PokerStage.PreFlop ? .62 : .7;
            bool bluff = d == Difficulty.Hard && toCall == 0 && r.NextDouble() < .08;
            if ((strength >= raiseAt || bluff) && g.CanRaise(seat))
            {
                double frac = .5 + r.NextDouble() * .5;
                int target = g.CurrentBet + Math.Max(g.MinRaise, (int)(Math.Max(pot, g.BigBlind * 2) * frac));
                target = Math.Max(target, g.MinRaiseTo(seat));
                if (strength > .93 && r.NextDouble() < .35) target = g.MaxRaiseTo(seat);
                target = target / Math.Max(1, g.SmallBlind) * Math.Max(1, g.SmallBlind);
                if (target < g.MinRaiseTo(seat)) target = g.MinRaiseTo(seat);
                return target >= g.MaxRaiseTo(seat) ? (PokerMove.AllIn, 0) : (PokerMove.Raise, target);
            }
            if (toCall == 0) return (PokerMove.Check, 0);
            double margin = d switch { Difficulty.Easy => -.15, Difficulty.Normal => .02, _ => .0 };
            // Elindeki fişin büyük kısmını isteyen bahislerde daha seçici ol.
            if (toCall > me.Stack / 2) margin += .12;
            return strength >= odds + margin ? (PokerMove.Call, 0) : (PokerMove.Fold, 0);
        }

        public const int TellRight = 75; // yüz ifadesinin doğru söyleme yüzdesi

        /// <summary>Botun yüzü: 1 rahat (eli iyi), -1 gergin (eli zayıf), 0 bir şey belli etmiyor. Her zaman doğru değildir.</summary>
        public static int Tell(PokerGame g, int seat, Random r)
        {
            int opponents = Math.Max(1, g.Seats.Count(s => s.Live) - 1);
            double strength = Strength(g, seat, r, Difficulty.Hard, opponents);
            // Orta karar elde yüz bir şey söylemez.
            int real = strength >= .60 ? 1 : strength <= .36 ? -1 : 0;
            return real == 0 ? 0 : r.Next(100) < TellRight ? real : -real;
        }

        static double Strength(PokerGame g, int seat, Random r, Difficulty d, int opponents)
        {
            var hole = g.Seats[seat].Hole;
            if (g.Board.Count == 0)
            {
                double pre = PokerHand.Preflop(hole[0], hole[1]);
                return Math.Pow(pre, .6 + .15 * (opponents - 1));
            }
            if (d == Difficulty.Hard) return Equity(g.Board, hole, opponents, 240, r);
            var cards = g.Board.Concat(hole).ToList();
            int score = PokerHand.Best(cards);
            int boardScore = g.Board.Count >= 5 ? PokerHand.Best(g.Board.ToList()) : -1;
            int cat = PokerHand.Category(score);
            if (boardScore >= 0 && PokerHand.Category(boardScore) == cat) cat = Math.Max(0, cat - 1);
            return cat switch { 0 => .18, 1 => .5, 2 => .7, 3 => .8, 4 => .86, 5 => .9, _ => .97 };
        }

        public static double Equity(IReadOnlyList<int> board, int[] hole, int opponents, int samples, Random r)
        {
            var known = new HashSet<int>(board.Concat(hole));
            var deck = Enumerable.Range(0, 52).Where(c => !known.Contains(c)).ToArray();
            double wins = 0;
            var full = new List<int>(7);
            for (int i = 0; i < samples; i++)
            {
                // Kısmi karıştırma: gerekli kart kadar.
                int need = (5 - board.Count) + opponents * 2;
                for (int k = 0; k < need; k++)
                {
                    int j = k + r.Next(deck.Length - k);
                    (deck[k], deck[j]) = (deck[j], deck[k]);
                }
                var b = board.Concat(deck.Take(5 - board.Count)).ToList();
                full.Clear(); full.AddRange(b); full.AddRange(hole);
                int mine = PokerHand.Best(full);
                int idx = 5 - board.Count, best = 0, ties = 0;
                bool lost = false;
                for (int o = 0; o < opponents && !lost; o++)
                {
                    full.Clear(); full.AddRange(b); full.Add(deck[idx++]); full.Add(deck[idx++]);
                    int s = PokerHand.Best(full);
                    if (s > mine) lost = true;
                    else if (s == mine) ties++;
                    best = Math.Max(best, s);
                }
                if (!lost) wins += ties > 0 ? 1.0 / (ties + 1) : 1;
            }
            return wins / samples;
        }
    }
}
