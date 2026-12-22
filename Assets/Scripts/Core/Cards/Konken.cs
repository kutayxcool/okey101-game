using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;
using static Okey.Core.Cards.CardRules;

namespace Okey.Core.Cards
{
    public enum KonkenStage
    {
        Playing,
        HandOver,
        MatchOver
    }

    public enum KonkenPhase
    {
        Draw,
        Act
    }

    public sealed class KonkenMeld
    {
        public int Owner;
        public bool Run;
        public List<int> Cards;
        public int[] Represents;
    }

    public sealed class KonkenGame : EliminationGame
    {
        readonly List<int> pile = new();
        readonly List<KonkenMeld> table = new();
        public const int MaxReshuffles = 3;
        int taken = -1, reshuffles;
        bool wasOpen;
        int[] original;
        KonkenMeld[] snapshot;
        public KonkenStage Stage { get; private set; }
        public KonkenPhase Phase { get; private set; }
        public int DiscardTop => pile.Count == 0 ? -1 : pile[pile.Count - 1];
        public IReadOnlyList<int> DiscardPile => pile.AsReadOnly();
        public bool[] Opened { get; }
        public IReadOnlyList<KonkenMeld> Melds => table.AsReadOnly();

        public KonkenGame(Random random, int players = 4, Func<int, int[]> deckFor = null) : base(random, players, deckFor)
        {
            Opened = new bool[players];
            Reset();
        }

        void Reset()
        {
            Begin(14, true);
            Give(Turn, Pop());
            Phase = KonkenPhase.Act;
            Stage = KonkenStage.Playing;
            pile.Clear();
            table.Clear();
            Array.Clear(Opened, 0, Players);
            taken = -1;
            reshuffles = 0;
        }

        public bool NextHand()
        {
            if (Stage != KonkenStage.HandOver)
                return Fail();
            Reset();
            return true;
        }

        bool Active(int s, KonkenPhase phase = KonkenPhase.Act) => Stage == KonkenStage.Playing && s == Turn && Phase == phase;
        public bool DrawStock(int seat)
        {
            if (!Active(seat, KonkenPhase.Draw))
                return Fail();
            if (StockCount == 0)
            {
                // Deste bitince üstteki kart yerde kalır, ötekiler karılıp yeniden deste olur.
                // Karılacak kart yoksa ya da el çok uzadıysa el kazanansız biter ve herkes elindekini ceza yazar.
                if (pile.Count < 2 || reshuffles == MaxReshuffles)
                {
                    End(-1);
                    return true;
                }

                reshuffles++;
                Recycle(pile.Take(pile.Count - 1));
                pile.RemoveRange(0, pile.Count - 1);
                Emit(CardEventKind.Reshuffled, seat, value: StockCount);
            }

            int c = Pop();
            Give(seat, c);
            Emit(CardEventKind.Drew, seat, c);
            Phase = KonkenPhase.Act;
            return true;
        }

        public bool TakeDiscard(int seat)
        {
            if (!Active(seat, KonkenPhase.Draw) || DiscardTop < 0)
                return Fail();
            // Geri alma, bu tur yapılan işlemeleri de geri sarar.
            original = hands[seat].ToArray();
            snapshot = table.ToArray();
            wasOpen = Opened[seat];
            taken = DiscardTop;
            pile.RemoveAt(pile.Count - 1);
            Give(seat, taken);
            Phase = KonkenPhase.Act;
            Emit(CardEventKind.TookDiscard, seat, taken);
            return true;
        }

        public bool UndoTakeDiscard(int seat)
        {
            if (!Active(seat) || taken < 0)
                return Fail();
            hands[seat].Clear();
            hands[seat].AddRange(original);
            table.Clear();
            table.AddRange(snapshot);
            Opened[seat] = wasOpen;
            pile.Add(taken);
            taken = -1;
            Phase = KonkenPhase.Draw;
            return true;
        }

        public bool Discard(int seat, int card)
        {
            if (!Active(seat) || !hands[seat].Contains(card))
                return Fail();
            if (taken >= 0)
                return Fail("Yerden aldığın kartı kullanmalısın");
            hands[seat].Remove(card);
            pile.Add(card);
            Emit(CardEventKind.Discarded, seat, card);
            if (hands[seat].Count == 0)
                End(seat);
            else
            {
                Turn = Next(seat);
                Phase = KonkenPhase.Draw;
            }

            return true;
        }

        void End(int seat)
        {
            int Cost(int s)
            {
                int sum = hands[s].Sum(Points);
                return Opened[s] ? sum : Math.Min(100, 2 * sum);
            }

            Stage = Finish(seat, Cost) ? KonkenStage.MatchOver : KonkenStage.HandOver;
        }

        internal static int Points(int c) => c == 52 ? 25 : Rank(c) == 1 ? 11 : Math.Min(10, Rank(c));
        public static int Value(KonkenMeld m) => m.Represents.Sum(Points) - (m.Run && Rank(m.Represents[0]) == 1 ? 10 : 0);
        internal static int Id(int suit, int p) => 13 * suit + (p == 14 ? 0 : p - 1);
        public static bool TryMeld(IReadOnlyList<int> cards, out KonkenMeld meld)
        {
            meld = null;
            if (cards == null || cards.Count < 3 || cards.Count > 13 || cards.Any(c => (uint)c > 52))
                return false;
            var real = cards.Where(c => c != 52).ToArray();
            if (real.Length == 0 || real.Distinct().Count() != real.Length)
                return false;
            int rank = Rank(real[0]), suit = Suit(real[0]);
            int[] ids = null;
            bool run = cards.Count > 4 || real.Any(c => Rank(c) != rank);
            if (!run)
            {
                ids = real.Concat(Enumerable.Range(0, 4).Select(s => Id(s, rank)).Except(real)).Take(cards.Count).OrderBy(c => c).ToArray();
            }
            else
            {
                if (real.Any(c => Suit(c) != suit))
                    return false;
                // Birden çok yorum varsa en yüksek puanlı sırayı seç.
                for (int start = 15 - cards.Count; start >= 1; start--)
                {
                    var seq = Enumerable.Range(start, cards.Count).Select(p => Id(suit, p)).ToArray();
                    if (real.All(seq.Contains))
                    {
                        ids = seq;
                        break;
                    }
                }

                if (ids == null)
                    return false;
            }

            meld = new KonkenMeld
            {
                Owner = -1,
                Run = run,
                Represents = ids,
                Cards = ids.Select(c => real.Contains(c) ? c : 52).ToList()
            };
            return true;
        }

        static KonkenMeld Extend(KonkenMeld m, int card)
        {
            if (m == null || (uint)card > 52)
                return null;
            var ids = m.Represents.ToList();
            var cards = m.Cards.ToList();
            int pos = ids.Count, id = card;
            if (!m.Run)
            {
                if (pos >= 4)
                    return null;
                int rank = Rank(ids[0]);
                if (card == 52)
                    id = Enumerable.Range(0, 4).Select(s => Id(s, rank)).First(c => !ids.Contains(c));
                if (Rank(id) != rank || ids.Contains(id))
                    return null;
            }
            else
            {
                if (pos >= 13)
                    return null;
                int suit = Suit(ids[0]), lo = Rank(ids[0]), hi = lo + pos - 1;
                if (hi < 14 && (card == 52 || card == Id(suit, hi + 1)))
                    id = Id(suit, hi + 1);
                else if (lo > 1 && (card == 52 || card == Id(suit, lo - 1)))
                {
                    id = Id(suit, lo - 1);
                    pos = 0;
                }
                else
                    return null;
            }

            ids.Insert(pos, id);
            cards.Insert(pos, card);
            return new KonkenMeld
            {
                Owner = m.Owner,
                Run = m.Run,
                Cards = cards,
                Represents = ids.ToArray()
            };
        }

        public static bool CanLayOff(KonkenMeld m, int card) => Extend(m, card) != null;
        void Consume(int seat, int c)
        {
            hands[seat].Remove(c);
            if (c == taken)
                taken = -1;
        }

        bool Add(int seat, List<int[]> groups, bool opening)
        {
            if (!Active(seat) || Opened[seat] == opening || groups == null || groups.Count == 0)
                return Fail();
            var remaining = new List<int>(hands[seat]);
            var valid = new List<KonkenMeld>();
            foreach (var group in groups)
            {
                if (!TryMeld(group, out var m) || !group.All(remaining.Remove))
                    return Fail("Geçersiz per.");
                m.Owner = seat;
                valid.Add(m);
            }

            if (opening && valid.Sum(Value) < 51)
                return Fail("Açmak için en az 51 puan gerekir.");
            Opened[seat] = true;
            foreach (var m in valid)
            {
                foreach (int c in m.Cards)
                    Consume(seat, c);
                table.Add(m);
                Emit(CardEventKind.Melded, seat, value: table.Count - 1);
            }

            if (remaining.Count == 0)
                End(seat);
            return true;
        }

        public bool Open(int seat, List<int[]> melds) => Add(seat, melds, true);
        public bool Meld(int seat, int[] cards) => Add(seat, new List<int[]> { cards }, false);
        public bool LayOff(int seat, int meldIndex, int card)
        {
            if (!Active(seat) || !Opened[seat] || (uint)meldIndex >= table.Count || !hands[seat].Contains(card))
                return Fail();
            var updated = Extend(table[meldIndex], card);
            if (updated == null)
                return Fail();
            table[meldIndex] = updated;
            Consume(seat, card);
            Emit(CardEventKind.LaidOff, seat, card, meldIndex);
            if (hands[seat].Count == 0)
                End(seat);
            return true;
        }
    }

    public static class KonkenBot
    {
        // Aynı kimliğin iki kopyasını ayrı bitlerle izle.
        static List<int[]> Plan(int[] hand)
        {
            int n = hand.Length;
            var choices = new List<(int mask, int score, int[] cards)>[n];
            for (int i = 0; i < n; i++)
                choices[i] = new();
            void Search(int start, int mask, List<int> group, bool set, bool run, int first)
            {
                if (group.Count >= 3 && KonkenGame.TryMeld(group, out var m))
                {
                    int score = KonkenGame.Value(m);
                    for (int i = 0; i < n; i++)
                        if ((mask & (1 << i)) != 0)
                            choices[i].Add((mask, score, group.ToArray()));
                }

                for (int i = start; i < n; i++)
                {
                    int c = hand[i];
                    if (group.Contains(c) && c != 52)
                        continue;
                    bool same = set && group.Count < 4 && (first < 0 || c == 52 || Rank(first) == Rank(c));
                    bool line = run && group.Count < 13 && (first < 0 || c == 52 || Suit(first) == Suit(c));
                    if (!same && !line)
                        continue;
                    group.Add(c);
                    Search(i + 1, mask | (1 << i), group, same, line, c == 52 ? first : first < 0 ? c : first);
                    group.RemoveAt(group.Count - 1);
                }
            }

            Search(0, 0, new List<int>(), true, true, -1);
            var memo = new Dictionary<int, (int score, int next, int[] cards)>();
            int Best(int mask)
            {
                if (mask == 0)
                    return 0;
                if (memo.TryGetValue(mask, out var cached))
                    return cached.score;
                int i = 0;
                while ((mask & (1 << i)) == 0)
                    i++;
                int next = mask ^ (1 << i), score = Best(next);
                int[] cards = null;
                foreach (var a in choices[i])
                {
                    if ((mask & a.mask) != a.mask)
                        continue;
                    int value = a.score + Best(mask ^ a.mask);
                    if (value > score)
                    {
                        score = value;
                        next = mask ^ a.mask;
                        cards = a.cards;
                    }
                }

                memo[mask] = (score, next, cards);
                return score;
            }

            var result = new List<int[]>();
            int left = (1 << n) - 1;
            Best(left);
            while (left != 0)
            {
                var a = memo[left];
                if (a.cards != null)
                    result.Add(a.cards);
                left = a.next;
            }

            return result;
        }

        static int Score(int[] cards)
        {
            KonkenGame.TryMeld(cards, out var m);
            return KonkenGame.Value(m);
        }

        public static void TakeTurn(KonkenGame g, int seat, Difficulty d, Random r)
        {
            if (seat < 0 || seat != g.Turn)
                return;
            bool easy = d == Difficulty.Easy;
            var h = g.Hand(seat);
            List<int[]> plan = null;
            if (g.Phase == KonkenPhase.Draw)
            {
                int top = g.DiscardTop;
                if (!easy && top >= 0)
                {
                    var possible = Plan(h.Append(top).ToArray());
                    if (possible.Any(a => a.Contains(top)) && (g.Opened[seat] || possible.Sum(Score) >= 51))
                    {
                        g.TakeDiscard(seat);
                        plan = possible;
                    }
                    else if (g.Opened[seat])
                    {
                        for (int i = 0; i < g.Melds.Count; i++)
                            if (KonkenGame.CanLayOff(g.Melds[i], top))
                            {
                                g.TakeDiscard(seat);
                                g.LayOff(seat, i, top);
                                break;
                            }
                    }
                }

                if (g.Phase == KonkenPhase.Draw)
                    g.DrawStock(seat);
                if (g.Turn != seat)
                    return;
            }

            plan ??= Plan(h.ToArray());
            if (!g.Opened[seat])
            {
                if (plan.Sum(Score) >= 51)
                    g.Open(seat, plan);
            }
            else
                foreach (var a in plan)
                    g.Meld(seat, a);
            if (g.Turn != seat)
                return;
            var free = h.ToList();
            if (g.Opened[seat])
            {
                bool changed;
                do
                {
                    changed = false;
                    foreach (int c in h.ToArray())
                    {
                        for (int i = 0; i < g.Melds.Count; i++)
                            if (KonkenGame.CanLayOff(g.Melds[i], c))
                            {
                                g.LayOff(seat, i, c);
                                changed = true;
                                break;
                            }

                        if (g.Turn != seat)
                            return;
                    }
                }
                while (changed);
                free = h.ToList();
            }
            else
                foreach (var a in plan)
                    foreach (int c in a)
                        free.Remove(c);
            if (free.Count == 0)
                free = h.ToList();
            // Kolay bot rastgele atar ama hazır perini bozmaz.
            g.Discard(seat, easy ? free.Pick(r) : free.OrderByDescending(KonkenGame.Points).First());
        }
    }
}
