using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Party
{
    /// <summary>
    /// Kızma Birader: kırk haneli yol, herkesin dört (kısa oyunda iki) piyonu. Altı atan piyonunu yola çıkarır ve bir daha atar; rakibin
    /// üstüne gelen onu başa yollar. Bütün piyonlarını evine sokan kazanır. Yola piyonu çıkmamış oyuncu altı için üç kez atar.
    /// </summary>
    public sealed class KizmaGame : PartyGame
    {
        public const int Track = 40, HomeCells = 4, Side = 10;
        public const int Yard = -1;                        // yer: -1 bekleme, 0–39 kendi başlangıcından sayılan yol, 40–43 ev
        readonly Func<int> die;
        readonly int[][] pawns;
        public int Pawns { get; }
        public int Die { get; private set; }               // atıldı, oynanmayı bekliyor; yoksa 0
        public int Tries { get; private set; }
        public int LastRoll { get; private set; }
        public bool Rolled => Die > 0;

        public KizmaGame(Func<int> die, Random random, bool[] present, int pawns, int starter = -1) : base(random, present)
        {
            this.die = die;
            Pawns = pawns == 2 ? 2 : 4;
            this.pawns = Enumerable.Range(0, Seats).Select(_ => Enumerable.Repeat(Yard, Pawns).ToArray()).ToArray();
            // Kısa oyunda birer piyon yolda başlar.
            if (Pawns == 2) for (int s = 0; s < Seats; s++) if (Present(s)) this.pawns[s][0] = 0;
            Turn = NextSeat(starter >= 0 ? (starter + Seats - 1) % Seats : random.Next(Seats));
            Emit(PartyEventKind.Started, Turn);
        }

        public int[] PawnsOf(int s) => (int[])pawns[s].Clone();
        /// <summary>Koltuğun yolundaki yer, bütün masanın ortak hanesi olarak (0–39); yolda değilse -1.</summary>
        public static int Cell(int seat, int at) => at < 0 || at >= Track ? -1 : (seat * Side + at) % Track;
        public int Done(int s) => pawns[s].Count(p => p >= Track);

        // En öndeki boş ev hanesi doldukça bitmiş sayılır: evdeki son yerlere oturan piyonlar artık oynamaz.
        bool OnlyYardOrParked(int s)
        {
            int parked = 0;
            for (int cell = Track + HomeCells - 1; cell >= Track && pawns[s].Contains(cell); cell--) parked++;
            return pawns[s].Count(p => p == Yard) + parked == Pawns;
        }

        public bool Roll(int s)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            if (Rolled) return Fail("Önce piyonunu oyna.");
            Die = LastRoll = die();
            Emit(PartyEventKind.Rolled, s, Die);
            if (Moves().Length > 0) return true;
            // Bütün piyonları bekleyen, altı için üç kez atar.
            bool again = OnlyYardOrParked(s) && ++Tries < 3;
            Die = 0;
            if (again) return true;
            Emit(PartyEventKind.NoMove, s);
            Pass();
            return true;
        }

        void Pass()
        {
            Die = Tries = 0;
            Turn = NextSeat(Turn);
        }

        int Target(int s, int pawn)
        {
            int p = pawns[s][pawn];
            if (p == Yard) return Die == 6 ? 0 : -1;
            int to = p + Die;
            return to < Track + HomeCells ? to : -1;
        }

        /// <summary>Bu zarla oynanabilen piyonlar.</summary>
        public int[] Moves()
        {
            if (!Rolled || Over) return new int[0];
            int s = Turn;
            var ok = new List<int>();
            for (int i = 0; i < Pawns; i++)
            {
                int to = Target(s, i);
                if (to < 0 || pawns[s].Contains(to)) continue;                         // kendi piyonunun üstüne gelinmez
                if (pawns[s][i] != Yard && to > Track && Enumerable.Range(Track, to - Track).Any(c => c > pawns[s][i] && pawns[s].Contains(c))) continue; // evde atlanmaz
                if (pawns[s][i] == Yard && Array.IndexOf(pawns[s], Yard) != i) continue; // bekleyenlerin hepsi aynıdır, biri yeter
                ok.Add(i);
            }
            return ok.ToArray();
        }

        public int TargetOf(int pawn) => Rolled ? Target(Turn, pawn) : -1;

        public bool Move(int s, int pawn)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            if (!Rolled) return Fail("Önce zarı at.");
            if (!Moves().Contains(pawn)) return Fail("Bu piyon bu zarla oynanamaz.");
            int from = pawns[s][pawn], to = Target(s, pawn), rolled = Die;
            pawns[s][pawn] = to;
            Emit(from == Yard ? PartyEventKind.Entered : to >= Track ? PartyEventKind.Home : PartyEventKind.Moved, s, pawn, to);
            int cell = Cell(s, to);
            if (cell >= 0)
                for (int o = 0; o < Seats; o++)
                    if (o != s)
                        for (int i = 0; i < Pawns; i++)
                            if (Cell(o, pawns[o][i]) == cell) { pawns[o][i] = Yard; Emit(PartyEventKind.Kicked, o, i, s); }
            Die = Tries = 0;
            if (Done(s) == Pawns) { Win(s); return true; }
            if (rolled != 6) Pass();
            return true;
        }
    }

    public static class KizmaBot
    {
        public static void Act(KizmaGame g, int s, int level, Random random)
        {
            if (g.Turn != s) return;
            if (!g.Rolled) { g.Roll(s); return; }
            var moves = g.Moves();
            if (level == 0 && random.Next(3) == 0) { g.Move(s, moves[random.Next(moves.Length)]); return; }
            g.Move(s, moves.OrderByDescending(m => Worth(g, s, m, level)).First());
        }

        // Kırmak, eve girmek, yola çıkmak, tehlikeden kaçmak; rakibin zar mesafesine girmek eksi yazar.
        static double Worth(KizmaGame g, int s, int pawn, int level)
        {
            int from = g.PawnsOf(s)[pawn], to = g.TargetOf(pawn);
            double v = to * .1;
            if (to >= KizmaGame.Track) return v + (from < KizmaGame.Track ? 30 : 2);
            if (from == KizmaGame.Yard) v += 14;
            int cell = KizmaGame.Cell(s, to);
            for (int o = 0; o < g.Seats; o++)
                if (o != s) foreach (int p in g.PawnsOf(o)) if (p >= 0 && KizmaGame.Cell(o, p) == cell) v += 20 + p * .5;
            return level == 0 ? v : v - Danger(g, s, to) * (6 + to * .3) + Danger(g, s, from) * (4 + Math.Max(0, from) * .3);
        }

        static int Danger(KizmaGame g, int s, int at)
        {
            int cell = KizmaGame.Cell(s, at), n = 0;
            if (cell < 0) return 0;
            for (int o = 0; o < g.Seats; o++)
                if (o != s)
                    foreach (int p in g.PawnsOf(o))
                    {
                        if (p < 0 || p >= KizmaGame.Track) continue;
                        int gap = (cell - KizmaGame.Cell(o, p) + KizmaGame.Track) % KizmaGame.Track;
                        if (gap >= 1 && gap <= 6 && p + gap < KizmaGame.Track) n++;
                    }
            return n;
        }
    }
}
