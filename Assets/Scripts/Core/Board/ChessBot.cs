using System;
using Okey.Core.Bot;

namespace Okey.Core.Board
{
    /// <summary>
    /// Satranç rakibi: yinelemeli derinleşen alfa-beta. Güç 0..5; düşük güç az bakar, değerlendirmesine hata katar ve arada
    /// rakibin cevabını gözden kaçırır.
    /// Konumun kopyasıyla çalışır, bu yüzden ayrı iş parçacığında çağrılabilir.
    /// </summary>
    public sealed class ChessBot
    {
        const int Mate = 100000, MaxPly = 40;
        // Güç başına: derinlik, düğüm sınırı, değerlendirme hatası, gözden kaçırma olasılığı ve bir gafın en çok kaça patladığı (yüzde piyon).
        static readonly (int depth, int nodes, int noise, double miss, int worst)[] Levels =
        {
            (1, 4000, 110, .75, 900), (1, 4000, 90, .55, 700), (1, 4000, 70, .38, 550), (2, 12000, 55, .22, 450), (2, 12000, 40, .10, 350), (3, 40000, 20, .03, 250)
        };
        static readonly int[] Worth = { 0, 100, 320, 330, 500, 900, 0 };

        public static int LevelFor(Difficulty d) => d == Difficulty.Easy ? 0 : d == Difficulty.Hard ? 4 : 2;

        readonly ChessBoard board;
        readonly int[][] lists = new int[MaxPly + 2][];
        readonly int[][] scores = new int[MaxPly + 2][];
        readonly int[,] killers = new int[MaxPly + 2, 2];
        readonly int[,] history = new int[128, 128];
        int nodes, nodeLimit;
        bool stop;

        ChessBot(ChessBoard position)
        {
            board = position;
            for (int i = 0; i < lists.Length; i++) { lists[i] = new int[256]; scores[i] = new int[256]; }
        }

        /// <returns>BoardGame.EncodeMove biçiminde hamle; hamle yoksa -1.</returns>
        public static int Choose(ChessBoard position, int level, Random random) => new ChessBot(position).Pick(level, random);

        int Pick(int level, Random random)
        {
            var (depth, limit, noise, miss, worst) = Levels[Math.Max(0, Math.Min(Levels.Length - 1, level))];
            var moves = board.LegalMoves();
            if (moves.Count == 0) return -1;
            if (moves.Count == 1) return Encode(moves[0]);
            nodeLimit = limit;
            var value = new int[moves.Count];
            var order = moves.ToArray();
            int best = order[0];
            for (int d = 1; d <= depth && !stop; d++)
            {
                int alpha = -Mate * 2;
                int found = best;
                for (int i = 0; i < order.Length && !stop; i++)
                {
                    board.Make(order[i]);
                    // Zayıf bot kök hamlelerini hatalı görür: pencere açık tutulur ki her hamlenin gerçek değeri çıksın.
                    int v = board.Half >= 100 || board.Seen() >= 1 ? 0 : -Search(d - 1, -Mate * 2, noise > 0 ? Mate * 2 : -alpha, 1);
                    board.Unmake();
                    if (stop) break;
                    value[i] = v;
                    if (v > alpha) { alpha = v; found = order[i]; }
                }
                if (stop && d > 1) break;
                best = found;
                Array.Sort(value, order);
                Array.Reverse(value);
                Array.Reverse(order);
                if (alpha > Mate - 100 || alpha < -Mate + 100) break;
            }
            if (noise == 0) return Encode(best);
            int top = 0, topValue = int.MinValue;
            for (int i = 0; i < order.Length; i++)
            {
                int v = value[i];
                // Gözden kaçırma: hamleye yalnız kendi gözüyle bakar, rakibin cevabını görmez. İnsan gibi taş kaptırır, fırsat atlar.
                if (random.NextDouble() < miss) v = Glance(order[i], v, worst);
                v += random.Next(-noise, noise + 1);
                if (v > topValue) { topValue = v; top = i; }
            }
            return Encode(order[top]);
        }

        // Hamleden sonraki görüntü, rakibin cevabı düşünülmeden. Veziri kaptırmak ya da matı görmemek daha seyrek olur.
        int Glance(int move, int real, int worst)
        {
            board.Make(move);
            int seen = -Evaluate();
            board.Unmake();
            return Math.Max(real - worst, Math.Min(real + worst, seen));
        }

        static int Encode(int m) => BoardGame.EncodeMove(ChessBoard.From(m), ChessBoard.To(m), ChessBoard.Promotion(m));

        int Search(int depth, int alpha, int beta, int ply)
        {
            if (++nodes > nodeLimit) { stop = true; return 0; }
            if (board.Half >= 100 || board.Seen() >= 1 || board.DeadDraw) return 0;
            bool check = board.InCheck;
            if (check) depth++;
            if (depth <= 0 || ply >= MaxPly) return Quiet(alpha, beta, ply);
            var list = lists[ply];
            int n = board.Generate(list, false);
            Order(list, n, ply);
            int legal = 0;
            for (int i = 0; i < n; i++)
            {
                Next(list, scores[ply], i, n);
                int m = list[i];
                bool quiet = board.Victim(m) == 0 && ChessBoard.Promotion(m) == 0;
                if (!board.Make(m)) continue;
                legal++;
                int v;
                // Geç sıradaki sessiz hamlelere önce bir kat az bakılır.
                if (quiet && legal > 4 && depth >= 3 && !check)
                {
                    v = -Search(depth - 2, -alpha - 1, -alpha, ply + 1);
                    if (v > alpha) v = -Search(depth - 1, -beta, -alpha, ply + 1);
                }
                else v = -Search(depth - 1, -beta, -alpha, ply + 1);
                board.Unmake();
                if (stop) return 0;
                if (v > alpha) alpha = v;
                if (alpha < beta) continue;
                if (quiet)
                {
                    if (killers[ply, 0] != m) { killers[ply, 1] = killers[ply, 0]; killers[ply, 0] = m; }
                    history[m & 127, m >> 7 & 127] += depth * depth;
                }
                return alpha;
            }
            return legal == 0 ? check ? -Mate + ply : 0 : alpha;
        }

        // Taş alışları bitene kadar bakar; yarım kalan değişimi yanlış değerlendirmesin.
        int Quiet(int alpha, int beta, int ply)
        {
            if (++nodes > nodeLimit) { stop = true; return 0; }
            int stand = Evaluate();
            if (stand >= beta || ply >= MaxPly) return stand;
            if (stand > alpha) alpha = stand;
            var list = lists[ply];
            int n = board.Generate(list, true);
            Order(list, n, ply);
            for (int i = 0; i < n; i++)
            {
                Next(list, scores[ply], i, n);
                if (stand + Worth[board.Victim(list[i])] + 200 < alpha && ChessBoard.Promotion(list[i]) == 0) continue;
                if (!board.Make(list[i])) continue;
                int v = -Quiet(-beta, -alpha, ply + 1);
                board.Unmake();
                if (stop) return 0;
                if (v > alpha) alpha = v;
                if (alpha >= beta) return alpha;
            }
            return alpha;
        }

        void Order(int[] list, int n, int ply)
        {
            var score = scores[ply];
            for (int i = 0; i < n; i++)
            {
                int m = list[i], victim = board.Victim(m), promo = ChessBoard.Promotion(m);
                score[i] = victim > 0 ? 1000000 + victim * 100 - board.Mover(m) : m == killers[ply, 0] ? 900000 : m == killers[ply, 1] ? 890000
                    : Math.Min(800000, history[m & 127, m >> 7 & 127]);
                if (promo > 0) score[i] += 950000 + promo;
            }
        }

        static void Next(int[] list, int[] score, int i, int n)
        {
            int top = i;
            for (int j = i + 1; j < n; j++) if (score[j] > score[top]) top = j;
            if (top == i) return;
            (list[i], list[top]) = (list[top], list[i]);
            (score[i], score[top]) = (score[top], score[i]);
        }

        // ---------- Değerlendirme (sırası gelene göre, yüzde piyon) ----------

        // Beyazın gözünden, 8. sıradan başlayarak.
        static readonly int[][] Place =
        {
            null,
            new[] { 0,0,0,0,0,0,0,0, 50,50,50,50,50,50,50,50, 10,10,20,30,30,20,10,10, 5,5,10,25,25,10,5,5, 0,0,0,20,20,0,0,0, 5,-5,-10,0,0,-10,-5,5, 5,10,10,-20,-20,10,10,5, 0,0,0,0,0,0,0,0 },
            new[] { -50,-40,-30,-30,-30,-30,-40,-50, -40,-20,0,0,0,0,-20,-40, -30,0,10,15,15,10,0,-30, -30,5,15,20,20,15,5,-30, -30,0,15,20,20,15,0,-30, -30,5,10,15,15,10,5,-30, -40,-20,0,5,5,0,-20,-40, -50,-40,-30,-30,-30,-30,-40,-50 },
            new[] { -20,-10,-10,-10,-10,-10,-10,-20, -10,0,0,0,0,0,0,-10, -10,0,5,10,10,5,0,-10, -10,5,5,10,10,5,5,-10, -10,0,10,10,10,10,0,-10, -10,10,10,10,10,10,10,-10, -10,5,0,0,0,0,5,-10, -20,-10,-10,-10,-10,-10,-10,-20 },
            new[] { 0,0,0,0,0,0,0,0, 5,10,10,10,10,10,10,5, -5,0,0,0,0,0,0,-5, -5,0,0,0,0,0,0,-5, -5,0,0,0,0,0,0,-5, -5,0,0,0,0,0,0,-5, -5,0,0,0,0,0,0,-5, 0,0,0,5,5,0,0,0 },
            new[] { -20,-10,-10,-5,-5,-10,-10,-20, -10,0,0,0,0,0,0,-10, -10,0,5,5,5,5,0,-10, -5,0,5,5,5,5,0,-5, 0,0,5,5,5,5,0,-5, -10,5,5,5,5,5,0,-10, -10,0,5,0,0,0,0,-10, -20,-10,-10,-5,-5,-10,-10,-20 },
            new[] { -30,-40,-40,-50,-50,-40,-40,-30, -30,-40,-40,-50,-50,-40,-40,-30, -30,-40,-40,-50,-50,-40,-40,-30, -30,-40,-40,-50,-50,-40,-40,-30, -20,-30,-30,-40,-40,-30,-30,-20, -10,-20,-20,-20,-20,-20,-20,-10, 20,20,0,0,0,0,20,20, 20,30,10,0,0,10,30,20 }
        };
        static readonly int[] KingEnd = { -50,-40,-30,-20,-20,-30,-40,-50, -30,-20,-10,0,0,-10,-20,-30, -30,-10,20,30,30,20,-10,-30, -30,-10,30,40,40,30,-10,-30, -30,-10,30,40,40,30,-10,-30, -30,-10,20,30,30,20,-10,-30, -30,-30,0,0,0,0,-30,-30, -50,-30,-30,-30,-30,-30,-30,-50 };

        int Evaluate()
        {
            int score = 0, force = 0, white = 0, black = 0, whiteBishops = 0, blackBishops = 0;
            Span<int> whitePawns = stackalloc int[8], blackPawns = stackalloc int[8];
            var sq = board.Sq;
            for (int s = 0; s < 128; s++)
            {
                if ((s & 0x88) != 0) { s += 7; continue; }
                int p = sq[s];
                if (p == 0) continue;
                int file = s & 7, rank = s >> 4;
                if (p > 0)
                {
                    if (p == ChessBoard.King) { white = (7 - rank) * 8 + file; continue; }
                    score += Worth[p] + Place[p][(7 - rank) * 8 + file];
                    if (p == ChessBoard.Pawn) whitePawns[file]++; else force += Worth[p];
                    if (p == ChessBoard.Bishop) whiteBishops++;
                }
                else
                {
                    p = -p;
                    if (p == ChessBoard.King) { black = rank * 8 + file; continue; }
                    score -= Worth[p] + Place[p][rank * 8 + file];
                    if (p == ChessBoard.Pawn) blackPawns[file]++; else force += Worth[p];
                    if (p == ChessBoard.Bishop) blackBishops++;
                }
            }
            for (int f = 0; f < 8; f++)
            {
                if (whitePawns[f] > 1) score -= 15 * (whitePawns[f] - 1);
                if (blackPawns[f] > 1) score += 15 * (blackPawns[f] - 1);
            }
            if (whiteBishops > 1) score += 30;
            if (blackBishops > 1) score -= 30;
            // Şah oyun ortasında köşede, sonunda ortada iyi durur.
            int mid = Math.Min(4000, force);
            score += (Place[6][white] * mid + KingEnd[white] * (4000 - mid)) / 4000;
            score -= (Place[6][black] * mid + KingEnd[black] * (4000 - mid)) / 4000;
            // Mat için: üstün taraf rakip şahı kenara iter ve kendi şahını yaklaştırır.
            if (force < 2000 && Math.Abs(score) > 300)
            {
                int loser = score > 0 ? 63 - (black ^ 7) : white, winner = score > 0 ? white : 63 - (black ^ 7);
                int lf = loser % 8, lr = loser / 8, wf = winner % 8, wr = winner / 8;
                int edge = Math.Max(3 - lf, lf - 4) + Math.Max(3 - lr, lr - 4);
                int near = 14 - Math.Abs(lf - wf) - Math.Abs(lr - wr);
                score += Math.Sign(score) * (edge * 10 + near * 4);
            }
            return score * board.Side;
        }
    }
}
