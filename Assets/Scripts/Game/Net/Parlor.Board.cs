using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Okey.Core.Board;

namespace Okey.Game
{
    // Tahta masaları (Satranç, Türk daması) sunucu tarafı: hamle denetimi, kişi başı süre ve botlar.
    // Bot konumun kopyasıyla ayrı iş parçacığında düşünür; oyun karesi beklemez.
    internal sealed partial class ParlorHost
    {
        public const int BoardCueBase = 200;
        static int BoardCue(BoardEventKind kind) => BoardCueBase + (int)kind + 1;

        BoardGame boardGame;
        int whiteSeat = -1; // ilk oyunda rastgele, sonraki her oyunda renkler değişir
        Task<int[]> thinking;
        readonly Queue<int> planned = new();
        float boardClock, answerAt;

        void StartBoard(float now)
        {
            whiteSeat = whiteSeat < 0 ? random.Next(2) : 1 - whiteSeat;
            boardGame = rules.Game == Okey.Core.RoomRules.Satranc ? new ChessGame(whiteSeat) : new DamaGame(whiteSeat);
            thinking = null;
            planned.Clear();
            boardClock = now;
            answerAt = 0;
        }

        bool HandleBoard(int s, Command cmd, float now)
        {
            bool ok;
            switch (cmd.kind)
            {
                case Intent.BoardMove:
                    var (from, to, promote) = BoardGame.DecodeMove(cmd.value);
                    ok = boardGame.Move(s, from, to, promote);
                    break;
                case Intent.BoardResign: ok = boardGame.Resign(s); break;
                case Intent.BoardDraw: ok = cmd.value > 0 ? boardGame.OfferDraw(s) : boardGame.DeclineDraw(s); break;
                default: return false;
            }
            if (!ok) { notify(s, boardGame.LastError); return false; }
            if (boardGame.DrawOffer == s && IsBot(1 - s)) answerAt = now + 1.4f;
            botAt = Math.Max(botAt, now + .5f);
            DrainBoard();
            return true;
        }

        bool TickBoard(float now)
        {
            if (boardGame.Over)
            {
                if (settled) return false;
                Settle();
                return true;
            }
            float spent = now - boardClock;
            boardClock = now;
            if (boardGame.Spend(spent)) { DrainBoard(); return true; }

            int actor = boardGame.Turn;
            if (answerAt > 0 && now >= answerAt && boardGame.DrawOffer >= 0)
            {
                // Bot yalnızca kendisi önde değilse ve oyun ilerlemişse berabereliği kabul eder.
                answerAt = 0;
                int bot = 1 - boardGame.DrawOffer;
                if (boardGame.Plies >= 30 && Lead(bot) <= 0) boardGame.OfferDraw(bot); else boardGame.DeclineDraw(bot);
                DrainBoard();
                return true;
            }
            if (!IsBot(actor)) return false;
            if (planned.Count == 0)
            {
                if (thinking == null)
                {
                    int level = rules.Skill >= 0 ? rules.Skill : ChessBot.LevelFor(difficulty), seed = random.Next();
                    if (boardGame is ChessGame chess)
                    {
                        var position = chess.Position;
                        thinking = Task.Run(() => new[] { ChessBot.Choose(position, level, new Random(seed)) });
                    }
                    else
                    {
                        var position = ((DamaGame)boardGame).Position;
                        thinking = Task.Run(() => DamaBot.Choose(position, level, new Random(seed)));
                    }
                    // Açılışta hızlı, ortada düşünerek oynar.
                    botAt = Math.Max(botAt, now + 1.1f + (float)random.NextDouble() * Math.Min(3.2f, .8f + boardGame.Plies * .12f));
                    return false;
                }
                if (!thinking.IsCompleted) return false;
                foreach (int m in thinking.Status == TaskStatus.RanToCompletion ? thinking.Result : new int[0]) planned.Enqueue(m);
                thinking = null;
                if (planned.Count == 0) planned.Enqueue(boardGame.Legal[random.Next(boardGame.Legal.Count)]);
            }
            if (now < botAt) return false;
            var (f, t, p) = BoardGame.DecodeMove(planned.Dequeue());
            if (!boardGame.Move(actor, f, t, p)) { planned.Clear(); return false; }
            botAt = now + .55f; // çoklu alışta adımlar arası
            DrainBoard();
            return true;
        }

        // Taş üstünlüğü, yüzde piyon/taş cinsinden.
        int Lead(int seat)
        {
            int[] worth = boardGame is ChessGame ? new[] { 0, 1, 3, 3, 5, 9, 0 } : new[] { 0, 1, 4 };
            int sum = 0;
            for (int i = 0; i < 64; i++)
            {
                int c = boardGame.Cell(i);
                sum += Math.Sign(c) * worth[Math.Abs(c)];
            }
            return seat == boardGame.White ? sum : -sum;
        }

        void DrainBoard()
        {
            foreach (var e in boardGame.TakeEvents())
                if (e.Kind != BoardEventKind.MatchOver) cue(e.Seat, BoardCue(e.Kind), e.Message);
        }

        void FillBoard(ParlorInfo info, int me) => FillBoard(info, boardGame, me);

        internal static void FillBoard(ParlorInfo info, BoardGame boardGame, int me)
        {
            info.board = Enumerable.Range(0, 64).Select(boardGame.Cell).ToArray();
            info.white = boardGame.White;
            info.clocks = (float[])boardGame.Clock.Clone();
            info.lastFrom = boardGame.LastFrom;
            info.lastTo = boardGame.LastTo;
            info.plies = boardGame.Plies;
            info.offer = boardGame.DrawOffer;
            info.ending = boardGame.Ending;
            info.legal = boardGame.Turn == me ? boardGame.Legal.ToArray() : new int[0];
            info.checkAt = (boardGame as ChessGame)?.CheckedKing ?? -1;
            info.chain = (boardGame as DamaGame)?.Chain ?? -1;
        }
    }
}
