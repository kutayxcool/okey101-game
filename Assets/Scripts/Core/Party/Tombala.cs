using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Party
{
    /// <summary>
    /// Tombala: herkesin üç satırlı bir kartı vardır, her satırda beş sayı. Torbadan 1–90 arası taş çekilir, kartında olan üstünü
    /// kapatır. Bir satırı ilk kapatan birinci çinkoyu, iki satırı ilk kapatan ikinci çinkoyu, bütün kartı ilk kapatan tombalayı alır.
    /// Kapatmak ve bağırmak oyuncunun işidir: gözden kaçan sayı sonradan da kapatılabilir, ama ödülü ilk bağıran alır.
    /// </summary>
    public sealed class TombalaGame : PartyGame
    {
        public const int Numbers = 90, Columns = 9, Rows = 3, PerRow = 5;
        /// <summary>Ortadaki paranın yüzde kaçı: birinci çinko, ikinci çinko, tombala.</summary>
        public static readonly int[] Shares = { 15, 25, 60 };

        readonly List<int> bag = new List<int>();
        readonly List<int> drawn = new List<int>();
        readonly int[][] cards;                            // satır * 9 + sütun, boş yer 0
        readonly bool[][] marked;
        public IReadOnlyList<int> Drawn => drawn;
        /// <summary>Ödülleri alan koltuklar, sırayla; henüz alınmadıysa -1.</summary>
        public int[] Prizes { get; } = { -1, -1, -1 };
        /// <summary>Yanlış bağıran bu kadar taş çekilene kadar bağıramaz.</summary>
        public int[] Muted { get; }

        public TombalaGame(Random random, bool[] present) : base(random, present)
        {
            cards = new int[Seats][];
            marked = new bool[Seats][];
            Muted = new int[Seats];
            for (int s = 0; s < Seats; s++)
            {
                cards[s] = Present(s) ? Card(random) : new int[Rows * Columns];
                marked[s] = new bool[Rows * Columns];
            }
            bag.AddRange(Enumerable.Range(1, Numbers));
            for (int i = bag.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
            Emit(PartyEventKind.Started, -1);
        }

        public int[] CardOf(int s) => (int[])cards[s].Clone();
        public bool[] MarksOf(int s) => (bool[])marked[s].Clone();
        public static int ColumnOf(int number) => Math.Min(Columns - 1, number / 10);

        /// <summary>Her satırda beş sayı, her sütunda en az bir sayı olan kart. Sütunlar 1–9, 10–19 … 80–90; sütunda küçük sayı üsttedir.</summary>
        public static int[] Card(Random random)
        {
            while (true)
            {
                var used = new bool[Rows * Columns];
                var perColumn = new int[Columns];
                for (int r = 0; r < Rows; r++)
                {
                    var cols = Enumerable.Range(0, Columns).OrderBy(_ => random.Next()).Take(PerRow);
                    foreach (int c in cols) { used[r * Columns + c] = true; perColumn[c]++; }
                }
                if (perColumn.Contains(0)) continue;
                var card = new int[Rows * Columns];
                for (int c = 0; c < Columns; c++)
                {
                    int from = c == 0 ? 1 : c * 10, to = c == Columns - 1 ? 90 : c * 10 + 9;
                    var picks = Enumerable.Range(from, to - from + 1).OrderBy(_ => random.Next()).Take(perColumn[c]).OrderBy(x => x).ToArray();
                    for (int r = 0, k = 0; r < Rows; r++) if (used[r * Columns + c]) card[r * Columns + c] = picks[k++];
                }
                return card;
            }
        }

        /// <summary>Torbadan bir taş çeker.</summary>
        public bool Draw()
        {
            if (Over) return Fail("Oyun bitti.");
            if (drawn.Count == Numbers) return Fail("Torba boşaldı.");
            int n = bag[drawn.Count];
            drawn.Add(n);
            for (int s = 0; s < Seats; s++) if (Muted[s] > 0) Muted[s]--;
            Emit(PartyEventKind.Drawn, -1, n, drawn.Count);
            return true;
        }

        public bool Mark(int s, int number)
        {
            if (Over || !Present(s)) return Fail("Şimdi kapatamazsın.");
            int at = Array.IndexOf(cards[s], number);
            if (number <= 0 || at < 0) return Fail("Bu sayı kartında yok.");
            if (!drawn.Contains(number)) return Fail("Bu sayı daha çekilmedi.");
            if (marked[s][at]) return Fail("Bu sayı zaten kapalı.");
            marked[s][at] = true;
            Emit(PartyEventKind.Marked, s, number, Count(s));
            return true;
        }

        public int Count(int s) => marked[s].Count(m => m);
        public int FullRows(int s)
        {
            int n = 0;
            for (int r = 0; r < Rows; r++)
            {
                bool full = true;
                for (int c = 0; c < Columns && full; c++) full = cards[s][r * Columns + c] == 0 || marked[s][r * Columns + c];
                if (full) n++;
            }
            return Present(s) ? n : 0;
        }

        /// <summary>Sıradaki ödül: 0 birinci çinko, 1 ikinci çinko, 2 tombala.</summary>
        public int NextPrize => Prizes[0] < 0 ? 0 : Prizes[1] < 0 ? 1 : 2;
        public bool CanClaim(int s) => !Over && Present(s) && Muted[s] == 0 && FullRows(s) > NextPrize;

        /// <summary>Bağırma. Sıradaki ödülün hakkı varsa alınır; boşuna bağıran beş taş boyunca susar.</summary>
        public bool Claim(int s)
        {
            if (Over || !Present(s)) return Fail("Şimdi bağıramazsın.");
            if (Muted[s] > 0) return Fail($"Boşuna bağırdın, {Muted[s]} taş daha susacaksın.");
            int prize = NextPrize;
            if (FullRows(s) <= prize)
            {
                Muted[s] = 5;
                Emit(PartyEventKind.FalseClaim, s, prize);
                return Fail(prize == 0 ? "Satırın dolmamış, beş taş boyunca susacaksın." : prize == 1 ? "İki satırın dolmamış, beş taş boyunca susacaksın." : "Kartın dolmamış, beş taş boyunca susacaksın.");
            }
            Prizes[prize] = s;
            Emit(prize == 0 ? PartyEventKind.FirstRow : prize == 1 ? PartyEventKind.SecondRow : PartyEventKind.Tombala, s, drawn.Count);
            if (prize == 2) Win(s);
            return true;
        }

        /// <summary>Ödüllerin ortadaki paradan payı; kuruşu tombalayı yapana kalır.</summary>
        public static int[] Split(int pot)
        {
            int a = (int)((long)pot * Shares[0] / 100), b = (int)((long)pot * Shares[1] / 100);
            return new[] { a, b, pot - a - b };
        }
    }
}
