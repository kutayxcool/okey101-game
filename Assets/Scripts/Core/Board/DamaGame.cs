using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Board
{
    /// <summary>
    /// İki koltuklu Türk daması. Çoklu alış adım adım oynanır: alış bitene kadar sıra aynı oyuncudadır
    /// ve yalnızca başlayan taş (Chain) sürdürebilir.
    /// </summary>
    public sealed class DamaGame : BoardGame
    {
        readonly DamaBoard board;
        readonly Dictionary<string, int> seen = new();
        List<DamaBoard.Step> steps;
        int[] legal;
        int lastWay = -1, still;

        public DamaGame(int white = 0, DamaBoard position = null) : base(white)
        {
            board = position?.Clone() ?? new DamaBoard();
            Turn = SeatOf(board.Side);
            Prepare();
            Judge();
        }

        /// <summary>Alışı süren taşın karesi; yoksa -1.</summary>
        public int Chain { get; private set; } = -1;
        public bool MustCapture => steps.Count > 0 && steps[0].Taken >= 0;
        public DamaBoard Position => board.Clone();

        public override int Cell(int square) => board.Sq[square];
        public override IReadOnlyList<int> Legal => legal;
        protected override bool CanWin(int seat) => true;

        void Prepare()
        {
            steps = board.Steps(Chain, lastWay);
            legal = steps.Select(m => EncodeMove(m.From, m.To)).Distinct().ToArray();
        }

        public override bool Move(int seat, int from, int to, int promote = 0)
        {
            if (Over) return Fail("Oyun bitti.");
            if (seat != Turn) return Fail("Sıra sende değil.");
            int i = steps.FindIndex(m => m.From == from && m.To == to);
            if (i < 0) return Fail(Chain >= 0 ? "Aynı taşla almaya devam etmelisin." : MustCapture ? "Taş almak zorunlu: en çok taş alan yolu seç." : "Bu taş oraya gidemez.");
            var step = steps[i];
            bool man = Math.Abs(board.Sq[from]) == 1;
            board.Apply(step);
            Moved(seat, from, to);
            Emit(step.Taken >= 0 ? BoardEventKind.Captured : BoardEventKind.Moved, seat, $"{SquareName(from)}-{SquareName(to)}");
            if (step.Taken >= 0 && board.Longest(to, step.Way) > 0)
            {
                Chain = to;
                lastWay = step.Way;
                Prepare();
                return true;
            }
            Chain = lastWay = -1;
            if (board.EndTurn(to)) Emit(BoardEventKind.Promoted, seat, "Dama!");
            still = step.Taken >= 0 || man ? 0 : still + 1;
            Turn = 1 - seat;
            Prepare();
            Judge();
            return true;
        }

        void Judge()
        {
            int side = board.Side, mover = SeatOf(side);
            var (men, kings) = board.Count(side);
            var (rivalMen, rivalKings) = board.Count(-side);
            if (men + kings == 0) { Win(1 - mover, "Taş kalmadı"); return; }
            if (steps.Count == 0) { Win(1 - mover, "Oynayacak hamle kalmadı"); return; }
            if (MustCapture) return;
            // Damaya karşı tek taş kalan kaybeder; tek damaya tek dama beraberedir.
            if (kings == 0 && men == 1 && rivalKings > 0) { Win(1 - mover, "Damaya karşı tek taş kaldı"); return; }
            if (rivalKings == 0 && rivalMen == 1 && kings > 0) { Win(mover, "Damaya karşı tek taş kaldı"); return; }
            if (men + rivalMen == 0 && kings == 1 && rivalKings == 1) { Draw("Dama damaya kaldı"); return; }
            if (still >= 60) { Draw("Otuz hamledir taş alınmadı"); return; }
            string key = board.Signature();
            seen.TryGetValue(key, out int times);
            seen[key] = times + 1;
            if (times >= 2) Draw("Aynı konum üç kez tekrarlandı");
        }
    }
}
