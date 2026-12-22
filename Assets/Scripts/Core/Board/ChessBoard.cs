using System;
using System.Collections.Generic;

namespace Okey.Core.Board
{
    /// <summary>
    /// Satranç konumu: hamle üretimi, oynama ve geri alma. İçeride 0x88 tahtası kullanır (kare = sıra*16 + sütun),
    /// dışarıya 0..63 verir. Hamle tek sayıdır: kaynak | hedef&lt;&lt;7 | terfi&lt;&lt;14 | bayrak&lt;&lt;17.
    /// </summary>
    public sealed class ChessBoard
    {
        public const int Pawn = 1, Knight = 2, Bishop = 3, Rook = 4, Queen = 5, King = 6;
        internal const int EnPassant = 1, Castle = 2, Double = 4;

        static readonly int[] KnightSteps = { 33, 31, 18, 14, -33, -31, -18, -14 };
        static readonly int[] BishopSteps = { 17, 15, -17, -15 }, RookSteps = { 16, 1, -16, -1 };
        static readonly int[] KingSteps = { 17, 15, -17, -15, 16, 1, -16, -1 };
        static readonly ulong[,] Keys = new ulong[13, 128];
        static readonly ulong[] CastleKeys = new ulong[16], EpKeys = new ulong[8];
        static readonly ulong SideKey;

        internal readonly sbyte[] Sq = new sbyte[128];
        readonly int[] kings = new int[2]; // 0 beyaz, 1 siyah
        int castle, ep = -1;
        Undo[] past = new Undo[256];
        int depth;

        struct Undo
        {
            public int Move, Castle, Ep, Half;
            public sbyte Taken;
            public ulong Key;
        }

        /// <summary>Sırası gelen: 1 beyaz, -1 siyah.</summary>
        public int Side { get; private set; } = 1;
        /// <summary>Son taş alışından ya da piyon sürüşünden beri oynanan yarım hamle.</summary>
        public int Half { get; private set; }
        public ulong Key { get; private set; }

        static ChessBoard()
        {
            var r = new Random(20261222);
            ulong Next()
            {
                var b = new byte[8];
                r.NextBytes(b);
                return BitConverter.ToUInt64(b, 0);
            }
            for (int p = 0; p < 13; p++) for (int s = 0; s < 128; s++) Keys[p, s] = Next();
            for (int i = 0; i < 16; i++) CastleKeys[i] = Next();
            for (int i = 0; i < 8; i++) EpKeys[i] = Next();
            SideKey = Next();
        }

        public const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        public ChessBoard(string fen = Start)
        {
            var part = fen.Split(' ');
            int rank = 7, file = 0;
            foreach (char c in part[0])
            {
                if (c == '/') { rank--; file = 0; }
                else if (char.IsDigit(c)) file += c - '0';
                else
                {
                    int piece = " PNBRQK".IndexOf(char.ToUpperInvariant(c));
                    Sq[rank * 16 + file++] = (sbyte)(char.IsUpper(c) ? piece : -piece);
                }
            }
            Side = part.Length > 1 && part[1] == "b" ? -1 : 1;
            if (part.Length > 2)
                foreach (char c in part[2]) castle |= c switch { 'K' => 1, 'Q' => 2, 'k' => 4, 'q' => 8, _ => 0 };
            if (part.Length > 3 && part[3] != "-") ep = (part[3][1] - '1') * 16 + part[3][0] - 'a';
            if (part.Length > 4) Half = int.Parse(part[4]);
            for (int s = 0; s < 128; s++)
            {
                if ((s & 0x88) != 0 || Sq[s] == 0) continue;
                if (Sq[s] == King) kings[0] = s;
                if (Sq[s] == -King) kings[1] = s;
                Key ^= Keys[Sq[s] + 6, s];
            }
            Key ^= CastleKeys[castle];
            if (ep >= 0) Key ^= EpKeys[ep & 7];
            if (Side < 0) Key ^= SideKey;
        }

        /// <summary>Tekrar sayımı için geçmişi de taşıyan kopya; bot bunu ayrı iş parçacığında kullanır.</summary>
        public ChessBoard Clone()
        {
            var b = new ChessBoard("8/8/8/8/8/8/8/8 w - - 0 1");
            Array.Copy(Sq, b.Sq, 128);
            kings.CopyTo(b.kings, 0);
            b.castle = castle;
            b.ep = ep;
            b.Side = Side;
            b.Half = Half;
            b.Key = Key;
            b.past = (Undo[])past.Clone();
            b.depth = depth;
            return b;
        }

        public int Piece(int square) => Sq[To88(square)];
        internal static int To88(int s) => (s >> 3) * 16 + (s & 7);
        internal static int To64(int s) => (s >> 4) * 8 + (s & 7);
        public static int From(int move) => To64(move & 127);
        public static int To(int move) => To64(move >> 7 & 127);
        public static int Promotion(int move) => move >> 14 & 7;
        internal static int Flags(int move) => move >> 17;
        /// <summary>Alınan taşın türü (geçerken almada piyon); hamle henüz oynanmamışken sorulur.</summary>
        internal int Victim(int move) => Flags(move) == EnPassant ? Pawn : Math.Abs(Sq[move >> 7 & 127]);
        internal int Mover(int move) => Math.Abs(Sq[move & 127]);

        public bool InCheck => Attacked(kings[Side > 0 ? 0 : 1], -Side);

        internal bool Attacked(int s, int by)
        {
            // Piyon: 'by' beyazsa kareye aşağıdan çaprazdan bakar.
            int down = by > 0 ? -16 : 16;
            for (int d = -1; d <= 1; d += 2)
            {
                int f = s + down + d;
                if ((f & 0x88) == 0 && Sq[f] == by * Pawn) return true;
            }
            foreach (int d in KnightSteps)
            {
                int f = s + d;
                if ((f & 0x88) == 0 && Sq[f] == by * Knight) return true;
            }
            foreach (int d in KingSteps)
            {
                int f = s + d;
                if ((f & 0x88) == 0 && Sq[f] == by * King) return true;
            }
            return Slides(s, by, BishopSteps, Bishop) || Slides(s, by, RookSteps, Rook);
        }

        bool Slides(int s, int by, int[] steps, int piece)
        {
            foreach (int d in steps)
                for (int f = s + d; (f & 0x88) == 0; f += d)
                {
                    int p = Sq[f];
                    if (p == 0) continue;
                    if (p == by * piece || p == by * Queen) return true;
                    break;
                }
            return false;
        }

        // ---------- Hamle üretimi ----------

        // Şahı açıkta bırakan hamleleri de içerir; Make sonrası denetlenir.
        internal int Generate(int[] list, bool capturesOnly)
        {
            int n = 0;
            for (int s = 0; s < 128; s++)
            {
                if ((s & 0x88) != 0) { s += 7; continue; }
                int p = Sq[s] * Side;
                if (p <= 0) continue;
                switch (p)
                {
                    case Pawn: Pawns(s, list, ref n, capturesOnly); break;
                    case Knight: Steps(s, KnightSteps, false, list, ref n, capturesOnly); break;
                    case Bishop: Steps(s, BishopSteps, true, list, ref n, capturesOnly); break;
                    case Rook: Steps(s, RookSteps, true, list, ref n, capturesOnly); break;
                    case Queen: Steps(s, KingSteps, true, list, ref n, capturesOnly); break;
                    default:
                        Steps(s, KingSteps, false, list, ref n, capturesOnly);
                        if (!capturesOnly) Castles(s, list, ref n);
                        break;
                }
            }
            return n;
        }

        void Steps(int s, int[] steps, bool slide, int[] list, ref int n, bool capturesOnly)
        {
            foreach (int d in steps)
                for (int t = s + d; (t & 0x88) == 0; t += d)
                {
                    int target = Sq[t] * Side;
                    if (target > 0) break;
                    if (target < 0 || !capturesOnly) list[n++] = s | t << 7;
                    if (target < 0 || !slide) break;
                }
        }

        void Pawns(int s, int[] list, ref int n, bool capturesOnly)
        {
            int up = 16 * Side, rank = s >> 4;
            bool promotes = rank == (Side > 0 ? 6 : 1);
            int t = s + up;
            if (Sq[t] == 0 && (!capturesOnly || promotes))
            {
                AddPawn(s, t, promotes, list, ref n);
                if (rank == (Side > 0 ? 1 : 6) && Sq[t + up] == 0 && !capturesOnly) list[n++] = s | t + up << 7 | Double << 17;
            }
            for (int d = -1; d <= 1; d += 2)
            {
                t = s + up + d;
                if ((t & 0x88) != 0) continue;
                if (Sq[t] * Side < 0) AddPawn(s, t, promotes, list, ref n);
                else if (t == ep) list[n++] = s | t << 7 | EnPassant << 17;
            }
        }

        static void AddPawn(int s, int t, bool promotes, int[] list, ref int n)
        {
            if (!promotes) { list[n++] = s | t << 7; return; }
            for (int p = Queen; p >= Knight; p--) list[n++] = s | t << 7 | p << 14;
        }

        void Castles(int s, int[] list, ref int n)
        {
            int right = castle >> (Side > 0 ? 0 : 2) & 3;
            if (right == 0 || Attacked(s, -Side)) return;
            if ((right & 1) != 0 && Sq[s + 1] == 0 && Sq[s + 2] == 0 && !Attacked(s + 1, -Side)) list[n++] = s | s + 2 << 7 | Castle << 17;
            if ((right & 2) != 0 && Sq[s - 1] == 0 && Sq[s - 2] == 0 && Sq[s - 3] == 0 && !Attacked(s - 1, -Side)) list[n++] = s | s - 2 << 7 | Castle << 17;
        }

        public List<int> LegalMoves()
        {
            var list = new int[256];
            int n = Generate(list, false);
            var legal = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                if (!Make(list[i])) continue;
                Unmake();
                legal.Add(list[i]);
            }
            return legal;
        }

        // ---------- Oynama ----------

        static int Rights(int s) => s switch { 0x00 => 2, 0x07 => 1, 0x04 => 3, 0x70 => 8, 0x77 => 4, 0x74 => 12, _ => 0 };

        void Put(int s, int piece)
        {
            if (Sq[s] != 0) Key ^= Keys[Sq[s] + 6, s];
            Sq[s] = (sbyte)piece;
            if (piece != 0) Key ^= Keys[piece + 6, s];
        }

        /// <returns>Hamle kendi şahını açıkta bırakıyorsa oynanmaz ve false döner.</returns>
        internal bool Make(int move)
        {
            int from = move & 127, to = move >> 7 & 127, promo = move >> 14 & 7, flags = move >> 17;
            int piece = Sq[from];
            if (depth == past.Length) Array.Resize(ref past, depth * 2);
            int takenAt = flags == EnPassant ? to - 16 * Side : to;
            past[depth++] = new Undo { Move = move, Castle = castle, Ep = ep, Half = Half, Taken = Sq[takenAt], Key = Key };

            Half = Math.Abs(piece) == Pawn || Sq[takenAt] != 0 ? 0 : Half + 1;
            if (flags == EnPassant) Put(takenAt, 0);
            Put(from, 0);
            Put(to, promo > 0 ? promo * Side : piece);
            if (flags == Castle)
            {
                int rook = to > from ? from + 3 : from - 4, stands = to > from ? from + 1 : from - 1;
                Put(stands, Sq[rook]);
                Put(rook, 0);
            }
            if (piece == King) kings[0] = to;
            if (piece == -King) kings[1] = to;
            if (ep >= 0) Key ^= EpKeys[ep & 7];
            ep = flags == Double ? from + 16 * Side : -1;
            if (ep >= 0) Key ^= EpKeys[ep & 7];
            Key ^= CastleKeys[castle];
            castle &= ~(Rights(from) | Rights(to));
            Key ^= CastleKeys[castle] ^ SideKey;
            Side = -Side;
            if (!Attacked(kings[Side > 0 ? 1 : 0], Side)) return true;
            Unmake();
            return false;
        }

        internal void Unmake()
        {
            var u = past[--depth];
            Side = -Side;
            int from = u.Move & 127, to = u.Move >> 7 & 127, flags = u.Move >> 17;
            int piece = Promotion(u.Move) > 0 ? Pawn * Side : Sq[to];
            Sq[to] = 0;
            Sq[from] = (sbyte)piece;
            Sq[flags == EnPassant ? to - 16 * Side : to] = u.Taken;
            if (flags == Castle)
            {
                int rook = to > from ? from + 3 : from - 4, stands = to > from ? from + 1 : from - 1;
                Sq[rook] = Sq[stands];
                Sq[stands] = 0;
            }
            if (piece == King) kings[0] = from;
            if (piece == -King) kings[1] = from;
            castle = u.Castle;
            ep = u.Ep;
            Half = u.Half;
            Key = u.Key;
        }

        /// <summary>Bu konum daha önce kaç kez görüldü (şimdiki hariç)?</summary>
        internal int Seen()
        {
            int n = 0;
            for (int i = depth - 2; i >= 0 && i >= depth - Half; i -= 2) if (past[i].Key == Key) n++;
            return n;
        }

        /// <summary>İki taraf da mat edemez: tek şah, ya da tek at/fil; aynı renk karedeki filler.</summary>
        public bool DeadDraw
        {
            get
            {
                int minors = 0, light = 0, dark = 0;
                for (int s = 0; s < 128; s++)
                {
                    if ((s & 0x88) != 0) continue;
                    int p = Math.Abs(Sq[s]);
                    if (p is 0 or King) continue;
                    if (p is Pawn or Rook or Queen) return false;
                    minors++;
                    if (p == Bishop) { if (((s >> 4) + s & 1) == 0) dark++; else light++; }
                }
                return minors <= 1 || light + dark == minors && (light == 0 || dark == 0);
            }
        }

        /// <summary>Tarafın şahından başka taşı var mı?</summary>
        internal bool HasForce(int side)
        {
            for (int s = 0; s < 128; s++)
                if ((s & 0x88) == 0 && Sq[s] * side > 0 && Sq[s] * side != King) return true;
            return false;
        }

        public long Perft(int d)
        {
            var list = new int[256];
            int n = Generate(list, false);
            long total = 0;
            for (int i = 0; i < n; i++)
            {
                if (!Make(list[i])) continue;
                total += d <= 1 ? 1 : Perft(d - 1);
                Unmake();
            }
            return total;
        }
    }
}
