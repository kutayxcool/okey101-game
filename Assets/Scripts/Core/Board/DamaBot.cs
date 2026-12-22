using System;
using System.Collections.Generic;
using Okey.Core.Bot;

namespace Okey.Core.Board
{
    /// <summary>Dama rakibi: tam hamleler üzerinde alfa-beta. Güç 0..5, ChessBot ile aynı ölçekte.</summary>
    public sealed class DamaBot
    {
        const int Lost = 100000;
        static readonly (int depth, int nodes, int noise, double slip)[] Levels =
        {
            (1, 1500, 60, .30), (2, 4000, 40, .14), (3, 9000, 20, .06), (4, 20000, 8, .02), (6, 60000, 3, 0), (8, 140000, 0, 0)
        };

        readonly DamaBoard board;
        int nodes, limit;
        bool stop;

        DamaBot(DamaBoard position) => board = position;

        /// <returns>Oynanacak adımlar (EncodeMove); hamle yoksa boş.</returns>
        public static int[] Choose(DamaBoard position, int level, Random random) => new DamaBot(position).Pick(level, random);

        int[] Pick(int level, Random random)
        {
            var (depth, cap, noise, slip) = Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];
            var turns = board.Turns().ToArray();
            if (turns.Length == 0) return Array.Empty<int>();
            limit = cap;
            var value = new int[turns.Length];
            for (int d = 1; d <= depth && !stop && turns.Length > 1; d++)
            {
                int alpha = -Lost * 2;
                var fresh = new int[turns.Length];
                for (int i = 0; i < turns.Length && !stop; i++)
                {
                    var taken = Play(turns[i], out bool crowned);
                    fresh[i] = -Search(d - 1, -Lost * 2, noise > 0 ? Lost * 2 : -alpha, 1);
                    Undo(turns[i], taken, crowned);
                    alpha = Math.Max(alpha, fresh[i]);
                }
                if (stop && d > 1) break;
                for (int i = 0; i < fresh.Length; i++) value[i] = -fresh[i];
                Array.Sort(value, turns);
                for (int i = 0; i < value.Length; i++) value[i] = -value[i];
            }
            int top = 0;
            if (noise > 0 && turns.Length > 1)
            {
                if (random.NextDouble() < slip) top = random.Next(Math.Min(4, turns.Length));
                else
                    for (int i = 0, best = int.MinValue; i < turns.Length; i++)
                    {
                        int v = value[i] + random.Next(-noise, noise + 1);
                        if (v > best) { best = v; top = i; }
                    }
            }
            return Array.ConvertAll(turns[top], m => BoardGame.EncodeMove(m.From, m.To));
        }

        int[] Play(DamaBoard.Step[] turn, out bool crowned)
        {
            var taken = new int[turn.Length];
            for (int i = 0; i < turn.Length; i++) taken[i] = board.Apply(turn[i]);
            crowned = board.EndTurn(turn[turn.Length - 1].To);
            return taken;
        }

        void Undo(DamaBoard.Step[] turn, int[] taken, bool crowned)
        {
            board.Side = -board.Side;
            if (crowned) board.Sq[turn[turn.Length - 1].To] = (sbyte)board.Side;
            for (int i = turn.Length - 1; i >= 0; i--) board.Revert(turn[i], taken[i]);
        }

        int Search(int depth, int alpha, int beta, int ply)
        {
            if (++nodes > limit) { stop = true; return 0; }
            var turns = board.Turns();
            if (turns.Count == 0) return -Lost + ply;
            // Alış bitmeden durulmaz: zorunlu alışlar bir kat daha derine bakılır.
            bool capture = turns[0][0].Taken >= 0;
            if (depth <= 0 && (!capture || ply > 14)) return Evaluate();
            if (capture) turns.Sort((a, b) => b.Length - a.Length);
            foreach (var turn in turns)
            {
                var taken = Play(turn, out bool crowned);
                int v = -Search(depth - 1, -beta, -alpha, ply + 1);
                Undo(turn, taken, crowned);
                if (stop) return 0;
                if (v > alpha) alpha = v;
                if (alpha >= beta) break;
            }
            return alpha;
        }

        int Evaluate()
        {
            int score = 0, men = 0;
            for (int s = 0; s < 64; s++)
            {
                int p = board.Sq[s];
                if (p == 0) continue;
                men++;
                int side = Math.Sign(p), rank = side > 0 ? s / 8 : 7 - s / 8, file = s % 8;
                if (Math.Abs(p) == 2) { score += side * 480; continue; }
                // İlerleyen taş değerlenir; kenardaki taş zor alınır.
                score += side * (100 + rank * rank + (file is 0 or 7 ? 6 : 0));
            }
            // Öndeyken taş değişmek iyidir.
            if (Math.Abs(score) > 90) score += Math.Sign(score) * (32 - men) * 2;
            return score * board.Side;
        }
    }
}
