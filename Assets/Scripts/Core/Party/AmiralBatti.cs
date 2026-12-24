using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Party
{
    /// <summary>
    /// Amiral Battı: on onluk denize beş gemi dizilir, sırayla atış yapılır. Vuran bir daha atar; bütün gemileri batıran kazanır.
    /// Gemiler yan yana ve köşe köşeye değemez. Rakibin gemileri yalnız batınca görünür.
    /// </summary>
    public sealed class AmiralGame : PartyGame
    {
        public const int Size = 10, Cells = Size * Size;
        public static readonly int[] Fleet = { 5, 4, 3, 3, 2 };
        public static readonly string[] ShipNames = { "Uçak Gemisi", "Zırhlı", "Kruvazör", "Muhrip", "Denizaltı" };
        readonly int[][] sea;                              // hücredeki geminin sırası + 1; boş 0
        readonly bool[][] shot;
        readonly int[][] ships;                            // gemi başına ilk hücre * 2 + dikey
        public bool[] Ready { get; } = new bool[2];
        public int LastCell { get; private set; } = -1;
        public int Shots { get; private set; }
        public bool Placing => !Over && !(Ready[0] && Ready[1]);

        public AmiralGame(Random random) : base(random, new[] { true, true })
        {
            sea = new[] { new int[Cells], new int[Cells] };
            shot = new[] { new bool[Cells], new bool[Cells] };
            ships = new[] { Shuffle(random), Shuffle(random) };
            Emit(PartyEventKind.Started, -1);
        }

        public static IEnumerable<int> CellsOf(int ship, int spot)
        {
            int at = spot / 2, step = spot % 2 == 1 ? Size : 1;
            for (int i = 0; i < Fleet[ship]; i++) yield return at + i * step;
        }

        static bool Fits(int ship, int spot)
        {
            if (spot < 0 || spot / 2 >= Cells) return false;
            int x = spot / 2 % Size, y = spot / 2 / Size, end = Fleet[ship] - 1;
            return spot % 2 == 1 ? y + end < Size : x + end < Size;
        }

        /// <summary>Dizilişin kurala uyup uymadığı: hepsi denizde, hiçbiri ötekine değmiyor.</summary>
        public static bool Valid(int[] spots)
        {
            if (spots == null || spots.Length != Fleet.Length) return false;
            var near = new bool[Cells];
            for (int k = 0; k < spots.Length; k++)
            {
                if (!Fits(k, spots[k])) return false;
                var cells = CellsOf(k, spots[k]).ToArray();
                if (cells.Any(c => near[c])) return false;
                foreach (int c in cells) foreach (int o in Around(c)) near[o] = true;
            }
            return true;
        }

        static IEnumerable<int> Around(int c)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = c % Size + dx, y = c / Size + dy;
                    if (x >= 0 && x < Size && y >= 0 && y < Size) yield return y * Size + x;
                }
        }

        public static int[] Shuffle(Random random)
        {
            while (true)
            {
                var spots = Enumerable.Range(0, Fleet.Length).Select(_ => random.Next(Cells * 2)).ToArray();
                if (Valid(spots)) return spots;
            }
        }

        public bool Place(int s, int[] spots)
        {
            if ((uint)s > 1 || !Placing || Ready[s]) return Fail("Gemiler artık yerleştirilemez.");
            if (!Valid(spots)) return Fail("Gemiler birbirine değemez ve denizin dışına taşamaz.");
            ships[s] = (int[])spots.Clone();
            for (int k = 0; k < spots.Length; k++) foreach (int c in CellsOf(k, spots[k])) sea[s][c] = k + 1;
            Ready[s] = true;
            Emit(PartyEventKind.Placed, s);
            if (!Placing) { Turn = random.Next(2); Emit(PartyEventKind.Turn, Turn); }
            return true;
        }

        public int[] Ships(int s) => (int[])ships[s].Clone();
        public int Left(int s) => Enumerable.Range(0, Fleet.Length).Count(k => !Sunk(s, k));
        public bool Sunk(int s, int ship) => Ready[s] && CellsOf(ship, ships[s][ship]).All(c => shot[s][c]);

        public bool Shoot(int s, int cell)
        {
            if (Over || s != Turn) return Fail("Sıra sende değil.");
            int o = 1 - s;
            if ((uint)cell >= Cells) return Fail("Orası denizin dışı.");
            if (shot[o][cell]) return Fail("Oraya zaten atıldı.");
            shot[o][cell] = true;
            LastCell = cell;
            Shots++;
            int ship = sea[o][cell] - 1;
            if (ship < 0) { Emit(PartyEventKind.Miss, s, cell); Turn = o; return true; }
            if (!Sunk(o, ship)) { Emit(PartyEventKind.Hit, s, cell); return true; }
            // Batan geminin çevresi boştur: işaretlenir, oraya bir daha atılmaz.
            foreach (int c in CellsOf(ship, ships[o][ship])) foreach (int a in Around(c)) shot[o][a] = true;
            Emit(PartyEventKind.Sunk, s, cell, ship);
            if (Left(o) == 0) Win(s);
            return true;
        }

        /// <summary>Denizin herkese açık hali: 0 bilinmiyor, 1 boş, 2 isabet, 3 batmış gemi.</summary>
        public int[] Face(int s)
        {
            var f = new int[Cells];
            for (int c = 0; c < Cells; c++) f[c] = !shot[s][c] ? 0 : sea[s][c] == 0 ? 1 : Sunk(s, sea[s][c] - 1) ? 3 : 2;
            return f;
        }
    }

    /// <summary>Rakip yalnız denizin açık halini görür: isabetin yanını yoklar, yoksa en çok geminin sığdığı yere atar.</summary>
    public static class AmiralBot
    {
        public static void Act(AmiralGame g, int s, int level, Random random)
        {
            if (g.Placing) { if (!g.Ready[s]) g.Place(s, AmiralGame.Shuffle(random)); return; }
            if (g.Turn != s) return;
            var face = g.Face(1 - s);
            var open = Enumerable.Range(0, AmiralGame.Cells).Where(c => face[c] == 0).ToArray();
            var hits = Enumerable.Range(0, AmiralGame.Cells).Where(c => face[c] == 2).ToArray();
            // Acemi arada bir işi unutup rastgele atar.
            if (random.NextDouble() < (level == 0 ? .30 : level == 1 ? .10 : 0)) { g.Shoot(s, open[random.Next(open.Length)]); return; }
            var left = Enumerable.Range(0, AmiralGame.Fleet.Length).Where(k => !g.Sunk(1 - s, k)).ToArray();
            var worth = new double[AmiralGame.Cells];
            foreach (int k in left)
                for (int spot = 0; spot < AmiralGame.Cells * 2; spot++)
                {
                    int x = spot / 2 % AmiralGame.Size, y = spot / 2 / AmiralGame.Size, end = AmiralGame.Fleet[k] - 1;
                    if (spot % 2 == 1 ? y + end >= AmiralGame.Size : x + end >= AmiralGame.Size) continue;
                    var cells = AmiralGame.CellsOf(k, spot).ToArray();
                    if (cells.Any(c => face[c] == 1 || face[c] == 3)) continue;
                    int on = cells.Count(c => face[c] == 2);
                    if (hits.Length > 0 && on == 0) continue;
                    foreach (int c in cells) if (face[c] == 0) worth[c] += Math.Pow(12, on);
                }
            double best = open.Max(c => worth[c]);
            // Usta en iyi yeri, orta güç iyi yerlerden birini seçer.
            var good = open.Where(c => worth[c] >= best * (level >= 2 ? .98 : .6)).ToArray();
            g.Shoot(s, good[random.Next(good.Length)]);
        }
    }
}
