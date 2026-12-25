using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Dama;

namespace Okey.Game
{
    /// <summary>
    /// Host-otoriter Türk Daması oturum yöneticisi.
    /// Koltuk 0 = Beyaz (taraf 0), Koltuk 2 = Siyah (taraf 1). Bot çoklu yeme zincirlerini adım adım oynar.
    /// </summary>
    internal sealed class DamaHost
    {
        public const int CueMove = 1, CueCapture = 2, CuePromote = 3, CueEnd = 4;

        readonly RoomRules rules;
        readonly Random random;
        readonly Difficulty difficulty;
        readonly Chair[] seats;
        readonly Func<int, bool> isHuman;
        readonly Action<int, string> notify;
        readonly Action<int, int, string> cue;
        readonly int[] wallets = { StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet };
        readonly Queue<DamaStep> botQueue = new();

        public DamaGame Game { get; private set; }
        public int MatchNumber { get; private set; }
        public int TurnSeat => Game != null ? (Game.Turn == DamaGame.Black ? 2 : 0) : 0;
        public bool Finished => Game != null && Game.Stage == DamaStage.Finished;

        bool settled;
        float nextBotAt;

        public DamaHost(RoomRules rules, Random random, Difficulty difficulty, Chair[] seats,
            Func<int, bool> isHuman, Action<int, string> notify, Action<int, int, string> cue)
        {
            this.rules = rules;
            this.random = random;
            this.difficulty = difficulty;
            this.seats = seats;
            this.isHuman = isHuman;
            this.notify = notify;
            this.cue = cue;
        }

        public int Wallet(int seat) => (uint)seat < wallets.Length ? wallets[seat] : StakeLedger.DefaultStartingWallet;

        public void Start(int[] brought, float now)
        {
            for (int s = 0; s < 4; s++)
                if (brought != null && s < brought.Length && brought[s] > 0) wallets[s] = brought[s];
            Game = new DamaGame(rules.DamaMaxCapture, rules.DamaOneVsOneDraw);
            BeginMatch(now, resetScores: true);
        }

        public void NewMatch(float now)
        {
            if (Game == null) Game = new DamaGame(rules.DamaMaxCapture, rules.DamaOneVsOneDraw);
            else Game.ResetBoard(resetMatchScores: false);
            BeginMatch(now, resetScores: false);
        }

        void BeginMatch(float now, bool resetScores)
        {
            if (resetScores) Game.ResetBoard(resetMatchScores: true);
            MatchNumber++;
            settled = false;
            botQueue.Clear();
            nextBotAt = now + .75f;
            for (int s = 0; s < 4; s++)
            {
                seats[s].matchRank = 0;
                seats[s].matchPayout = 0;
                seats[s].matchNet = 0;
                if ((s == 0 || s == 2) && rules.Stake > 0) wallets[s] = Math.Max(0, wallets[s] - rules.Stake);
                seats[s].wallet = wallets[s];
            }
        }

        public bool HandleMove(int seat, int from, int to, float now)
        {
            if (Game == null || (seat != 0 && seat != 2)) return false;
            int side = seat == 2 ? DamaGame.Black : DamaGame.White;
            bool ok = Game.ApplyStep(side, from, to);
            DrainEvents(now);
            if (ok)
            {
                botQueue.Clear();
                if (!Finished) nextBotAt = now + .58f + (float)random.NextDouble() * .24f;
            }
            return ok;
        }

        public bool PlayTimeout(int seat, float now)
        {
            if (Game == null || Finished || seat != TurnSeat) return false;
            var move = DamaBot.ChooseMove(Game, Difficulty.Normal, random);
            if (move == null || move.Steps.Count == 0) return false;
            var step = move.Steps[0];
            bool ok = Game.ApplyStep(Game.Turn, step.From, step.To);
            DrainEvents(now);
            if (ok && !Finished) nextBotAt = now + .58f;
            return ok;
        }

        public bool Tick(float now)
        {
            if (Game == null || Finished) return false;
            int seat = TurnSeat;
            if (isHuman(seat)) return false;
            if (now < nextBotAt) return false;

            if (botQueue.Count == 0)
            {
                var best = DamaBot.ChooseMove(Game, rules.Skill >= 0 ? rules.Skill : DamaBot.LevelFor(difficulty), random);
                if (best == null || best.Steps.Count == 0) return false;
                for (int i = 0; i < best.Steps.Count; i++) botQueue.Enqueue(best.Steps[i]);
            }

            var step = botQueue.Dequeue();
            bool ok = Game.ApplyStep(Game.Turn, step.From, step.To);
            if (!ok)
            {
                botQueue.Clear();
                var fallback = Game.GetLegalSteps();
                if (fallback.Count > 0)
                    ok = Game.ApplyStep(Game.Turn, fallback[0].From, fallback[0].To);
            }
            DrainEvents(now);

            // Çoklu yeme zincirindeysek sonraki sıçrama için net izlenebilir kısa aralık (0.46 sn).
            if (Game.ChainSquare >= 0 && botQueue.Count > 0)
                nextBotAt = now + .46f;
            else
            {
                botQueue.Clear();
                nextBotAt = now + .60f + (float)random.NextDouble() * .25f;
            }
            return ok;
        }

        void DrainEvents(float now)
        {
            while (Game.TryDequeue(out var e))
            {
                int seat = e.Side == DamaGame.Black ? 2 : 0;
                switch (e.Kind)
                {
                    case DamaEventKind.Error:
                        notify(seat, e.Message);
                        break;
                    case DamaEventKind.Moved:
                        cue(seat, CueMove, $"{e.From};{e.To}");
                        break;
                    case DamaEventKind.Captured:
                        cue(seat, CueCapture, $"{e.From};{e.To};{e.CapturedSq}");
                        break;
                    case DamaEventKind.Promoted:
                        cue(seat, CuePromote, $"{e.To}");
                        break;
                    case DamaEventKind.GameOver:
                        Settle();
                        cue(e.Side < 0 ? -1 : seat, CueEnd, ((int)Game.EndReason).ToString());
                        break;
                }
            }
            if (Finished && !settled) Settle();
            for (int s = 0; s < 4; s++) seats[s].wallet = wallets[s];
        }

        void Settle()
        {
            if (settled || Game == null || Game.Stage != DamaStage.Finished) return;
            settled = true;
            int stake = rules.Stake;
            bool draw = Game.Winner < 0;
            for (int s = 0; s < 4; s++)
            {
                if (s != 0 && s != 2) continue;
                int side = s == 2 ? DamaGame.Black : DamaGame.White;
                if (draw)
                {
                    seats[s].matchRank = 1;
                    seats[s].matchPayout = stake;
                    seats[s].matchNet = 0;
                    if (stake > 0) wallets[s] += stake;
                }
                else
                {
                    bool won = Game.Winner == side;
                    seats[s].matchRank = won ? 1 : 2;
                    int payout = stake > 0 && won ? stake * 2 : 0;
                    seats[s].matchPayout = payout;
                    seats[s].matchNet = stake > 0 ? payout - stake : 0;
                    if (payout > 0) wallets[s] += payout;
                }
                seats[s].wallet = wallets[s];
            }
        }

        public DamaInfo BuildInfo() => InfoOf(Game);

        internal static DamaInfo InfoOf(DamaGame game)
        {
            game.CountPieces(out int wm, out int wd, out int bm, out int bd);
            var steps = game.GetLegalSteps();
            var packed = new int[steps.Count];
            for (int i = 0; i < steps.Count; i++) packed[i] = steps[i].From * DamaGame.Squares + steps[i].To;
            return new DamaInfo
            {
                board = game.ExportBoardInts(),
                players = new[] { 0, 2 },
                movable = game.GetMovableSquares(),
                legalMoves = packed,
                turnSide = game.Turn,
                stage = (int)game.Stage,
                winnerSide = game.Winner,
                endReason = (int)game.EndReason,
                whiteCount = wm + wd,
                blackCount = bm + bd,
                whiteDamas = wd,
                blackDamas = bd,
                whiteWins = game.WhiteWins,
                blackWins = game.BlackWins,
                moveCount = game.MoveCount,
                chainSquare = game.ChainSquare,
                lastFrom = game.LastFrom,
                lastTo = game.LastTo,
                lastCaptured = game.LastCaptured,
                mandatoryCapture = game.MandatoryCaptureActive,
                maxCapture = game.MaxCaptureRule,
                oneVsOneDraw = game.OneVsOneDraw
            };
        }
    }
}
