using System;
using System.Linq;
using static Okey.Core.Dice.DiceEventKind;

namespace Okey.Core.Dice
{
    // Barbut: sırayla iki zar atılır. 6-6, 5-5, 3-3 ve 6-5 atanı kazandırır; 1-1, 2-2 ve 1-2 atanı yakar.
    // Öteki atışlarda sıra sonraki oyuncuya geçer. Herkes yanarsa son kalan kazanır.
    public sealed class BarbutGame : DiceGame
    {
        public int[] LastA { get; }
        public int[] LastB { get; }
        public bool[] Out { get; }
        public int Throws { get; private set; }

        // first: atışa başlayacak koltuk (boşsa ondan sonraki dolu koltuk). İlk atan avantajlıdır; sunucu her oyunda bir koltuk kaydırır.
        public BarbutGame(Func<int> die, bool[] present, int first = 0) : base(die)
        {
            if (present.Length < 2 || present.Length > 4 || present.Count(x => x) < 2) throw new ArgumentException(nameof(present));
            Out = present.Select(p => !p).ToArray();
            LastA = new int[present.Length];
            LastB = new int[present.Length];
            Turn = Starter(present, first);
        }

        public static int Starter(bool[] present, int first)
        {
            int n = present.Length;
            for (int i = 0; i < n; i++)
                if (present[(first % n + n + i) % n]) return (first % n + n + i) % n;
            return -1;
        }

        public static bool Wins(int a, int b) => a == b ? a is 6 or 5 or 3 : a + b == 11;
        public static bool Loses(int a, int b) => a == b ? a is 1 or 2 : a + b == 3;

        public bool Roll(int seat)
        {
            if (Over || seat != Turn) return Fail(seat);
            int a = die(), b = die();
            LastA[seat] = a;
            LastB[seat] = b;
            Throws++;
            Emit(Rolled, a, b);
            if (Wins(a, b)) { Win(); return true; }
            if (Loses(a, b))
            {
                Emit(Lost);
                Out[seat] = true;
                if (Out.Count(x => !x) == 1) { Turn = Array.IndexOf(Out, false); Win(); return true; }
            }
            else Emit(NoDecision);
            do Turn = (Turn + 1) % Out.Length; while (Out[Turn]);
            return true;
        }
    }

    public static class BarbutBot
    {
        public static bool Act(BarbutGame g, int seat) => !g.Over && seat == g.Turn && g.Roll(seat);
    }
}
