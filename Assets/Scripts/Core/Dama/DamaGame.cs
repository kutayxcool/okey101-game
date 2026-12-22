using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Dama
{
    public enum DamaPiece : sbyte
    {
        Empty = 0,
        WhiteMan = 1,
        WhiteDama = 2,
        BlackMan = -1,
        BlackDama = -2
    }

    public enum DamaStage { Playing = 0, Finished = 1 }

    public enum DamaEndReason
    {
        None = 0,
        Elimination = 1,
        Stalemate = 2,
        OneVsOneDraw = 3,
        MoveLimitDraw = 4
    }

    public enum DamaEventKind { Moved, Captured, Promoted, GameOver, Error }

    public readonly struct DamaStep : IEquatable<DamaStep>
    {
        public readonly int From, To, CapturedSq, Direction;
        public bool IsCapture => CapturedSq >= 0;

        public DamaStep(int from, int to, int capturedSq = -1, int direction = -1)
        {
            From = from;
            To = to;
            CapturedSq = capturedSq;
            Direction = direction;
        }

        public bool Equals(DamaStep other) => From == other.From && To == other.To && CapturedSq == other.CapturedSq;
        public override bool Equals(object obj) => obj is DamaStep s && Equals(s);
        public override int GetHashCode() => (From * 64 + To) * 65 + (CapturedSq + 1);
        public override string ToString() => IsCapture ? $"{DamaGame.SquareName(From)}x{DamaGame.SquareName(To)}" : $"{DamaGame.SquareName(From)}-{DamaGame.SquareName(To)}";
    }

    public sealed class DamaTurnMove
    {
        public readonly List<DamaStep> Steps;
        public bool IsCapture => Steps.Count > 0 && Steps[0].IsCapture;
        public int CaptureCount => IsCapture ? Steps.Count : 0;
        public int From => Steps[0].From;
        public int To => Steps[Steps.Count - 1].To;

        public DamaTurnMove(List<DamaStep> steps) => Steps = steps;
    }

    public readonly struct DamaEvent
    {
        public readonly DamaEventKind Kind;
        public readonly int Side, From, To, CapturedSq;
        public readonly string Message;

        public DamaEvent(DamaEventKind kind, int side, int from = -1, int to = -1, int capturedSq = -1, string message = null)
        {
            Kind = kind;
            Side = side;
            From = from;
            To = to;
            CapturedSq = capturedSq;
            Message = message;
        }
    }

    /// <summary>
    /// Saf C# Türk Daması (Turkish Checkers) kural motoru.
    /// 8×8 tahta (64 kare), 2. ve 3. sıralarda 16'şar taş, düz hareket/yeme, zorunlu ve maksimum yeme,
    /// anında taş kaldırma, Dama terfisi, çoklu yemede 180° geri dönüş yasağı ve 1'e 1 otomatik beraberlik.
    /// </summary>
    public sealed class DamaGame
    {
        public const int Size = 8, Squares = 64;
        public const int White = 0, Black = 1;

        // Yönler: 0 = Yukarı (+1 satır, Beyaz ileri), 1 = Aşağı (-1 satır, Siyah ileri), 2 = Sol (-1 sütun), 3 = Sağ (+1 sütun).
        public static readonly int[] DR = { 1, -1, 0, 0 };
        public static readonly int[] DC = { 0, 0, -1, 1 };
        public static int OppositeDir(int dir) => dir >= 0 ? (dir ^ 1) : -1;

        readonly DamaPiece[] board = new DamaPiece[Squares];
        readonly Queue<DamaEvent> events = new();
        readonly List<DamaStep> cachedLegalSteps = new();
        bool cacheDirty = true;

        public bool MaxCaptureRule { get; }
        public bool OneVsOneDraw { get; }
        public int Turn { get; private set; } // 0 = Beyaz, 1 = Siyah
        public DamaStage Stage { get; private set; }
        public int Winner { get; private set; } = -1; // -1 = yok/berabere, 0 = Beyaz, 1 = Siyah
        public DamaEndReason EndReason { get; private set; }
        public int ChainSquare { get; private set; } = -1;
        public int ChainLastDir { get; private set; } = -1;
        public int LastFrom { get; private set; } = -1;
        public int LastTo { get; private set; } = -1;
        public int LastCaptured { get; private set; } = -1;
        public int MoveCount { get; private set; }
        public int QuietPlies { get; private set; }
        public int WhiteWins { get; private set; }
        public int BlackWins { get; private set; }
        public bool MandatoryCaptureActive { get; private set; }

        public DamaGame(bool maxCaptureRule = true, bool oneVsOneDraw = true)
        {
            MaxCaptureRule = maxCaptureRule;
            OneVsOneDraw = oneVsOneDraw;
            ResetBoard();
        }

        public static int Sq(int row, int col) => row * Size + col;
        public static int Row(int sq) => sq >> 3;
        public static int Col(int sq) => sq & 7;
        public static bool InBounds(int r, int c) => (uint)r < Size && (uint)c < Size;
        public static int Owner(DamaPiece p) => p > 0 ? White : p < 0 ? Black : -1;
        public static bool IsDama(DamaPiece p) => p == DamaPiece.WhiteDama || p == DamaPiece.BlackDama;
        public static DamaPiece ManOf(int side) => side == White ? DamaPiece.WhiteMan : DamaPiece.BlackMan;
        public static DamaPiece DamaOf(int side) => side == White ? DamaPiece.WhiteDama : DamaPiece.BlackDama;
        public static int PromotionRow(int side) => side == White ? 7 : 0;
        public static string SquareName(int sq) => (uint)sq < Squares ? $"{(char)('a' + Col(sq))}{Row(sq) + 1}" : "?";

        public DamaPiece At(int sq) => (uint)sq < Squares ? board[sq] : DamaPiece.Empty;
        public DamaPiece At(int row, int col) => InBounds(row, col) ? board[Sq(row, col)] : DamaPiece.Empty;

        public DamaPiece[] CopyBoard()
        {
            var copy = new DamaPiece[Squares];
            Array.Copy(board, copy, Squares);
            return copy;
        }

        public int[] ExportBoardInts()
        {
            var arr = new int[Squares];
            for (int i = 0; i < Squares; i++) arr[i] = (int)board[i];
            return arr;
        }

        public void CountPieces(out int whiteMen, out int whiteDamas, out int blackMen, out int blackDamas)
        {
            whiteMen = whiteDamas = blackMen = blackDamas = 0;
            for (int i = 0; i < Squares; i++)
            {
                switch (board[i])
                {
                    case DamaPiece.WhiteMan: whiteMen++; break;
                    case DamaPiece.WhiteDama: whiteDamas++; break;
                    case DamaPiece.BlackMan: blackMen++; break;
                    case DamaPiece.BlackDama: blackDamas++; break;
                }
            }
        }

        public int PieceCount(int side)
        {
            int count = 0;
            for (int i = 0; i < Squares; i++)
                if (Owner(board[i]) == side) count++;
            return count;
        }

        public bool TryDequeue(out DamaEvent e)
        {
            if (events.Count > 0) { e = events.Dequeue(); return true; }
            e = default;
            return false;
        }

        public void ResetBoard(bool resetMatchScores = false)
        {
            Array.Clear(board, 0, Squares);
            // Beyaz: 2. ve 3. sıralar (indis 1 ve 2). Arka sıra (0) boş.
            for (int c = 0; c < Size; c++)
            {
                board[Sq(1, c)] = DamaPiece.WhiteMan;
                board[Sq(2, c)] = DamaPiece.WhiteMan;
                // Siyah: kendi 2. ve 3. sıraları (indis 6 ve 5). Arka sıra (7) boş.
                board[Sq(5, c)] = DamaPiece.BlackMan;
                board[Sq(6, c)] = DamaPiece.BlackMan;
            }
            if (resetMatchScores) WhiteWins = BlackWins = 0;
            Turn = White;
            Stage = DamaStage.Playing;
            Winner = -1;
            EndReason = DamaEndReason.None;
            ChainSquare = -1;
            ChainLastDir = -1;
            LastFrom = LastTo = LastCaptured = -1;
            MoveCount = 0;
            QuietPlies = 0;
            events.Clear();
            cacheDirty = true;
            EnsureLegalCache();
        }

        /// <summary>Birim testleri ve özel konum kurulumu için tahtayı doğrudan ayarlar.</summary>
        public void LoadPosition(DamaPiece[] customBoard, int turn = White)
        {
            if (customBoard == null || customBoard.Length != Squares)
                throw new ArgumentException("Tahta 64 kare olmalı.", nameof(customBoard));
            Array.Copy(customBoard, board, Squares);
            Turn = turn == Black ? Black : White;
            Stage = DamaStage.Playing;
            Winner = -1;
            EndReason = DamaEndReason.None;
            ChainSquare = -1;
            ChainLastDir = -1;
            LastFrom = LastTo = LastCaptured = -1;
            MoveCount = 0;
            QuietPlies = 0;
            events.Clear();
            cacheDirty = true;
            CheckImmediateEndAfterSetup();
        }

        void CheckImmediateEndAfterSetup()
        {
            int w = PieceCount(White), b = PieceCount(Black);
            if (w == 0) { Finish(Black, DamaEndReason.Elimination); return; }
            if (b == 0) { Finish(White, DamaEndReason.Elimination); return; }
            if (OneVsOneDraw && w == 1 && b == 1) { Finish(-1, DamaEndReason.OneVsOneDraw); return; }
            EnsureLegalCache();
            if (cachedLegalSteps.Count == 0) Finish(1 - Turn, DamaEndReason.Stalemate);
        }

        void EnsureLegalCache()
        {
            if (!cacheDirty) return;
            cacheDirty = false;
            cachedLegalSteps.Clear();
            MandatoryCaptureActive = false;
            if (Stage != DamaStage.Playing) return;

            var chains = GenerateLegalTurnMoves(board, Turn, MaxCaptureRule, ChainSquare, ChainLastDir);
            if (chains.Count == 0) return;
            MandatoryCaptureActive = chains[0].IsCapture;
            var seen = new HashSet<int>();
            foreach (var ch in chains)
            {
                var step = ch.Steps[0];
                int key = step.From * Squares + step.To;
                if (seen.Add(key)) cachedLegalSteps.Add(step);
            }
        }

        public IReadOnlyList<DamaStep> GetLegalSteps()
        {
            EnsureLegalCache();
            return cachedLegalSteps;
        }

        public List<DamaTurnMove> GetLegalTurnMoves()
        {
            if (Stage != DamaStage.Playing) return new List<DamaTurnMove>();
            return GenerateLegalTurnMoves(board, Turn, MaxCaptureRule, ChainSquare, ChainLastDir);
        }

        public int[] GetMovableSquares()
        {
            EnsureLegalCache();
            return cachedLegalSteps.Select(s => s.From).Distinct().OrderBy(x => x).ToArray();
        }

        public int[] GetLegalTargets(int fromSq)
        {
            EnsureLegalCache();
            return cachedLegalSteps.Where(s => s.From == fromSq).Select(s => s.To).ToArray();
        }

        public bool ApplyStep(int side, int from, int to)
        {
            if (Stage != DamaStage.Playing) return Fail(side, "Oyun bitti.");
            if (side != Turn) return Fail(side, "Sıra sende değil.");
            EnsureLegalCache();

            DamaStep? chosen = null;
            for (int i = 0; i < cachedLegalSteps.Count; i++)
            {
                if (cachedLegalSteps[i].From == from && cachedLegalSteps[i].To == to)
                {
                    chosen = cachedLegalSteps[i];
                    break;
                }
            }
            if (!chosen.HasValue)
            {
                string msg = MandatoryCaptureActive
                    ? (MaxCaptureRule ? "Zorunlu yeme var: en çok taş yiyen hamleyi yapmalısın." : "Zorunlu yeme var.")
                    : "Geçersiz hamle.";
                return Fail(side, msg);
            }

            var step = chosen.Value;
            var piece = board[step.From];
            board[step.From] = DamaPiece.Empty;
            board[step.To] = piece;
            LastFrom = step.From;
            LastTo = step.To;
            LastCaptured = step.CapturedSq;

            if (step.IsCapture)
            {
                // Anında taş kaldırma (Immediate Removal): üzerinden atlanan taş hemen tahtadan alınır.
                board[step.CapturedSq] = DamaPiece.Empty;
                QuietPlies = 0;
                events.Enqueue(new DamaEvent(DamaEventKind.Captured, side, step.From, step.To, step.CapturedSq));

                // Aynı taşla devam eden zorunlu yeme zinciri var mı?
                var nextChains = new List<List<DamaStep>>();
                var work = CopyBoard();
                CollectCaptureChains(work, side, step.To, step.Direction, new List<DamaStep>(), nextChains);
                if (nextChains.Count > 0)
                {
                    ChainSquare = step.To;
                    ChainLastDir = step.Direction;
                    cacheDirty = true;
                    EnsureLegalCache();
                    return true;
                }
            }
            else
            {
                QuietPlies++;
                events.Enqueue(new DamaEvent(DamaEventKind.Moved, side, step.From, step.To));
            }

            // Hamle / zincir tamamlandı.
            ChainSquare = -1;
            ChainLastDir = -1;
            MoveCount++;

            // Terfi (Dama olma): normal taş rakibin arka sırasına ulaşınca Dama olur.
            if (!IsDama(piece) && Row(step.To) == PromotionRow(side))
            {
                board[step.To] = DamaOf(side);
                QuietPlies = 0;
                events.Enqueue(new DamaEvent(DamaEventKind.Promoted, side, step.From, step.To));
            }

            // Oyun sonu ve beraberlik denetimleri.
            int whiteCount = PieceCount(White);
            int blackCount = PieceCount(Black);
            if (whiteCount == 0)
            {
                Finish(Black, DamaEndReason.Elimination);
                return true;
            }
            if (blackCount == 0)
            {
                Finish(White, DamaEndReason.Elimination);
                return true;
            }
            if (OneVsOneDraw && whiteCount == 1 && blackCount == 1)
            {
                Finish(-1, DamaEndReason.OneVsOneDraw);
                return true;
            }

            Turn = 1 - Turn;
            cacheDirty = true;
            EnsureLegalCache();

            if (cachedLegalSteps.Count == 0)
            {
                Finish(1 - Turn, DamaEndReason.Stalemate);
                return true;
            }
            if (QuietPlies >= 80)
            {
                Finish(-1, DamaEndReason.MoveLimitDraw);
                return true;
            }
            return true;
        }

        void Finish(int winnerSide, DamaEndReason reason)
        {
            Stage = DamaStage.Finished;
            Winner = winnerSide;
            EndReason = reason;
            ChainSquare = -1;
            ChainLastDir = -1;
            if (winnerSide == White) WhiteWins++;
            else if (winnerSide == Black) BlackWins++;
            cacheDirty = true;
            cachedLegalSteps.Clear();
            MandatoryCaptureActive = false;
            events.Enqueue(new DamaEvent(DamaEventKind.GameOver, winnerSide));
        }

        bool Fail(int side, string message)
        {
            events.Enqueue(new DamaEvent(DamaEventKind.Error, side, message: message));
            return false;
        }

        // ---------- Statik hamle üretici (DamaGame ve DamaBot tarafından ortak kullanılır) ----------

        public static List<DamaTurnMove> GenerateLegalTurnMoves(
            DamaPiece[] b, int side, bool maxCaptureRule = true, int chainSquare = -1, int chainLastDir = -1)
        {
            var captureChains = new List<List<DamaStep>>();
            var work = new DamaPiece[Squares];
            Array.Copy(b, work, Squares);

            if (chainSquare >= 0)
            {
                if (Owner(work[chainSquare]) == side)
                    CollectCaptureChains(work, side, chainSquare, chainLastDir, new List<DamaStep>(), captureChains);
            }
            else
            {
                for (int sq = 0; sq < Squares; sq++)
                {
                    if (Owner(work[sq]) != side) continue;
                    CollectCaptureChains(work, side, sq, -1, new List<DamaStep>(), captureChains);
                }
            }

            var result = new List<DamaTurnMove>();
            if (captureChains.Count > 0)
            {
                int maxLen = 0;
                for (int i = 0; i < captureChains.Count; i++)
                    if (captureChains[i].Count > maxLen) maxLen = captureChains[i].Count;

                for (int i = 0; i < captureChains.Count; i++)
                {
                    if (!maxCaptureRule || captureChains[i].Count == maxLen)
                        result.Add(new DamaTurnMove(captureChains[i]));
                }
                return result;
            }

            if (chainSquare >= 0) return result;

            // Yeme yoksa normal/Dama sessiz hamleler.
            int forwardDir = side == White ? 0 : 1;
            for (int sq = 0; sq < Squares; sq++)
            {
                var p = b[sq];
                if (Owner(p) != side) continue;
                int r = Row(sq), c = Col(sq);
                if (!IsDama(p))
                {
                    // Yoz taş: yalnızca ileri, sola veya sağa 1 kare (geri ve çapraz yok).
                    for (int k = 0; k < 3; k++)
                    {
                        int dir = k == 0 ? forwardDir : (k == 1 ? 2 : 3);
                        int nr = r + DR[dir], nc = c + DC[dir];
                        if (InBounds(nr, nc) && b[Sq(nr, nc)] == DamaPiece.Empty)
                            result.Add(new DamaTurnMove(new List<DamaStep> { new(sq, Sq(nr, nc), -1, dir) }));
                    }
                }
                else
                {
                    // Dama: 4 dik yönde boş kareler boyunca istenen mesafe (satranç kalesi gibi).
                    for (int dir = 0; dir < 4; dir++)
                    {
                        int nr = r + DR[dir], nc = c + DC[dir];
                        while (InBounds(nr, nc) && b[Sq(nr, nc)] == DamaPiece.Empty)
                        {
                            result.Add(new DamaTurnMove(new List<DamaStep> { new(sq, Sq(nr, nc), -1, dir) }));
                            nr += DR[dir];
                            nc += DC[dir];
                        }
                    }
                }
            }
            return result;
        }

        // Özyinelemeli çoklu yeme ağacı (anında taş kaldırma + Damada 180° geri dönüş yasağı).
        static void CollectCaptureChains(
            DamaPiece[] b, int side, int sq, int lastDir, List<DamaStep> path, List<List<DamaStep>> results)
        {
            var piece = b[sq];
            int enemy = 1 - side;
            int r = Row(sq), c = Col(sq);
            bool extended = false;

            if (!IsDama(piece))
            {
                int forwardDir = side == White ? 0 : 1;
                for (int k = 0; k < 3; k++)
                {
                    int dir = k == 0 ? forwardDir : (k == 1 ? 2 : 3);
                    int mr = r + DR[dir], mc = c + DC[dir];
                    int lr = mr + DR[dir], lc = mc + DC[dir];
                    if (!InBounds(lr, lc)) continue;
                    int midSq = Sq(mr, mc), landSq = Sq(lr, lc);
                    if (Owner(b[midSq]) != enemy || b[landSq] != DamaPiece.Empty) continue;

                    extended = true;
                    var captured = b[midSq];
                    b[sq] = DamaPiece.Empty;
                    b[midSq] = DamaPiece.Empty; // Anında taş kaldırma
                    b[landSq] = piece;
                    path.Add(new DamaStep(sq, landSq, midSq, dir));

                    CollectCaptureChains(b, side, landSq, dir, path, results);

                    path.RemoveAt(path.Count - 1);
                    b[landSq] = DamaPiece.Empty;
                    b[midSq] = captured;
                    b[sq] = piece;
                }
            }
            else
            {
                int forbiddenDir = OppositeDir(lastDir);
                for (int dir = 0; dir < 4; dir++)
                {
                    if (dir == forbiddenDir) continue; // Çoklu yemede 180° geri dönüş yasak
                    int dr = DR[dir], dc = DC[dir];
                    int nr = r + dr, nc = c + dc;
                    // İlk taşa kadar boş kareleri geç.
                    while (InBounds(nr, nc) && b[Sq(nr, nc)] == DamaPiece.Empty)
                    {
                        nr += dr;
                        nc += dc;
                    }
                    if (!InBounds(nr, nc)) continue;
                    int midSq = Sq(nr, nc);
                    if (Owner(b[midSq]) != enemy) continue;

                    // Rakip taşın arkasındaki HER boş kare geçerli iniş adayıdır.
                    int lr = nr + dr, lc = nc + dc;
                    while (InBounds(lr, lc) && b[Sq(lr, lc)] == DamaPiece.Empty)
                    {
                        int landSq = Sq(lr, lc);
                        extended = true;
                        var captured = b[midSq];
                        b[sq] = DamaPiece.Empty;
                        b[midSq] = DamaPiece.Empty; // Anında taş kaldırma
                        b[landSq] = piece;
                        path.Add(new DamaStep(sq, landSq, midSq, dir));

                        CollectCaptureChains(b, side, landSq, dir, path, results);

                        path.RemoveAt(path.Count - 1);
                        b[landSq] = DamaPiece.Empty;
                        b[midSq] = captured;
                        b[sq] = piece;

                        lr += dr;
                        lc += dc;
                    }
                }
            }

            if (!extended && path.Count > 0)
                results.Add(new List<DamaStep>(path));
        }
    }
}
