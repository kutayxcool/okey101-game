using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Bot
{
    public enum Difficulty { Easy, Normal, Hard }
    public enum ActionKind { Wait, Draw, TakeDiscard, Open, Add, Swap, Discard, Confirm }

    public sealed class BotAction
    {
        public ActionKind Kind { get; }
        public int Seat { get; }
        public int TileId { get; }
        public int MeldIndex { get; }
        public int[][] Groups { get; }

        internal BotAction(ActionKind kind, int seat, int id = -1, int index = -1, int[][] groups = null)
        {
            Kind = kind;
            Seat = seat;
            TileId = id;
            MeldIndex = index;
            Groups = groups;
        }

        public Result Execute(GameState game) => Kind switch
        {
            ActionKind.Draw => game.DrawFromStack(Seat),
            ActionKind.TakeDiscard => game.TakeDiscard(Seat),
            ActionKind.Open => game.OpenMelds(Seat, Groups),
            ActionKind.Add => game.AddToMeld(Seat, MeldIndex, TileId),
            ActionKind.Swap => game.AddToMeld(Seat, MeldIndex, TileId, swap: true),
            ActionKind.Discard => game.Discard(Seat, TileId),
            ActionKind.Confirm => game.ConfirmEnd(Seat),
            _ => new Result(false, "Hamle bekleniyor.")
        };
    }

    public sealed class BotPlayer
    {
        private readonly Difficulty difficulty;
        public BotPlayer(Difficulty difficulty = Difficulty.Normal) => this.difficulty = difficulty;

        public static int[] TilesToFlip(GameView v) =>
            v.Hand.Where(t => t.IsJoker(v.Okey)).Select(t => t.Id).ToArray();

        public BotAction DecideAction(GameView view)
        {
            int seat = view.Seat;
            if (view.Phase == Phase.HandEnd && !view.Seats[seat].Confirmed)
                return new BotAction(ActionKind.Confirm, seat);
            if (view.Turn != seat || view.Phase == Phase.HandEnd)
                return new BotAction(ActionKind.Wait, seat);
            if (view.Phase == Phase.MustDraw)
                return new BotAction(ShouldTakeDiscard(view) ? ActionKind.TakeDiscard : ActionKind.Draw, seat);
            if (view.DiscardHistory.Length != 0)
            {
                var play = Play(view, view.Hand.ToArray(), view.Taken);
                if (play != null) return play;
            }
            return new BotAction(ActionKind.Discard, seat, ChooseDiscard(view).Id);
        }

        public bool ShouldTakeDiscard(GameView view)
        {
            var pile = view.Seats[view.Previous].Discards;
            if (view.MustDrawStack || view.StackCount == 0 || pile.Length == 0) return false;
            var top = pile[pile.Length - 1];
            return Play(view, view.Hand.Append(top).ToArray(), top) != null;
        }

        // Preview and actual play share the same legality and discard-reservation checks.
        private BotAction Play(GameView v, Tile[] hand, Tile? required)
        {
            var opening = v.Seats[v.Seat].Opening;
            bool first = opening == Opening.None;
            if (opening != Opening.Pairs && hand.Length >= 4)
            {
                var plan = HandPlanner.PlanHand(hand, v.Okey, required?.Id, true);
                int threshold = v.OpenThreshold + (difficulty == Difficulty.Easy ? 14 : 0);
                if (plan.Points >= (first ? threshold : 1) && SafeRemainder(hand, plan.Groups, v.Okey))
                    return new BotAction(ActionKind.Open, v.Seat, groups: plan.Groups);
            }

            bool allowPairs = first ? difficulty == Difficulty.Hard :
                v.Seats.Any(s => s.Opening == Opening.Pairs);
            if (allowPairs)
            {
                var pairs = HandPlanner.BestPairs(hand, v.Okey, required?.Id);
                int count = first ? 5 : 1;
                if (pairs.Length >= count && (!required.HasValue || pairs[0].Contains(required.Value.Id)))
                {
                    var groups = pairs.Take(count).ToArray();
                    if (SafeRemainder(hand, groups, v.Okey))
                        return new BotAction(ActionKind.Open, v.Seat, groups: groups);
                }
            }
            if (first) return null;
            return Layoffs(v, hand, required).FirstOrDefault();
        }

        // Leaving a lone joker after discarding would force a joker discard if the
        // next draw is its other copy. Two remaining jokers cannot draw a third.
        private static bool SafeRemainder(Tile[] hand, int[][] groups, Face okey)
        {
            var used = new HashSet<int>(groups.SelectMany(g => g));
            int left = hand.Length - used.Count;
            int natural = hand.Count(t => !used.Contains(t.Id) && !t.IsJoker(okey));
            return natural > 0 && !(left == 2 && natural == 1);
        }

        public IEnumerable<BotAction> FindLayoffs(GameView view) =>
            Layoffs(view, view.Hand.ToArray(), view.Taken);

        private static IEnumerable<BotAction> Layoffs(GameView v, Tile[] hand, Tile? required)
        {
            var opening = v.Seats[v.Seat].Opening;
            if (opening == Opening.None) yield break;
            int naturals = hand.Count(t => !t.IsJoker(v.Okey));
            foreach (var tile in hand.OrderBy(t => t.IsJoker(v.Okey)))
            {
                if (required.HasValue && tile.Id != required.Value.Id) continue;
                int remainingNatural = naturals - (tile.IsJoker(v.Okey) ? 0 : 1);
                if (remainingNatural == 0 || (hand.Length == 3 && remainingNatural == 1)) continue;
                for (int i = 0; i < v.Table.Length; i++)
                {
                    var meld = v.Table[i];
                    if (meld.Extend(tile, v.Okey) != null)
                        yield return new BotAction(ActionKind.Add, v.Seat, tile.Id, i);
                    // Keep a natural tile after discard so the bot never has to throw a joker.
                    else if (naturals >= 3 && meld.SwapIndex(tile, v.Okey) >= 0)
                        yield return new BotAction(ActionKind.Swap, v.Seat, tile.Id, i);
                }
            }
        }

        private static bool Related(Face a, Face b) =>
            (a.Number == b.Number && a.Color != b.Color) ||
            (a.Color == b.Color && a.Number != b.Number && Math.Abs(a.Number - b.Number) <= 2);

        private static bool StrongRelated(Face a, Face b) =>
            (a.Number == b.Number && a.Color != b.Color) ||
            (a.Color == b.Color && Math.Abs(a.Number - b.Number) == 1);

        public Tile ChooseDiscard(GameView v)
        {
            var hand = v.Hand.ToArray();
            var used = new HashSet<int>(HandPlanner.PlanHand(hand, v.Okey).Groups.SelectMany(g => g));
            var history = v.DiscardHistory.Where(e => e.Seat == v.Next).ToArray();
            var myOpening = v.Seats[v.Seat].Opening;
            bool opened = myOpening != Opening.None;
            bool pairsMode = myOpening == Opening.Pairs;
            bool nextOpened = v.Seats[v.Next].Opening != Opening.None;
            bool considerPairs = pairsMode || (!opened && difficulty == Difficulty.Hard &&
                HandPlanner.BestPairs(hand, v.Okey).Length >= 3);

            int Cost(Tile t)
            {
                var face = t.Resolve(v.Okey);
                // Never break a formed meld if any loose tile exists.
                int cost = used.Contains(t.Id) ? 320 : 0;

                // Never throw an işlek tile (playable onto ANY open meld on the table).
                bool islekAny = false, islekNext = false;
                for (int i = 0; i < v.Table.Length; i++)
                {
                    var m = v.Table[i];
                    if (m.Extend(t, v.Okey) != null || m.SwapIndex(t, v.Okey) >= 0)
                    {
                        islekAny = true;
                        if (m.Owner == v.Next) islekNext = true;
                    }
                }
                if (islekAny) cost += 650;
                if (islekNext) cost += 150;

                foreach (var other in hand)
                {
                    if (other.Id == t.Id) continue;
                    var f = other.Resolve(v.Okey);
                    bool free = !used.Contains(other.Id);
                    if (f.Equals(face))
                    {
                        if (considerPairs) cost += pairsMode ? 220 : 34;
                        else cost -= 12; // Duplicate loose tile has no meld value outside pair mode.
                    }
                    else if (StrongRelated(face, f)) cost += free ? 18 : 5;
                    else if (Related(face, f)) cost += free ? 8 : 2;
                }
                foreach (var e in history)
                {
                    var seen = new Tile(e.TileId.Value).Resolve(v.Okey);
                    if (e.Kind == EventKind.TakeDiscard && Related(face, seen)) cost += 26;
                    if (e.Kind == EventKind.Discard && face.Equals(seen)) cost -= 14;
                }

                // Value curve:
                // - Before opening: strongly protect high tiles (10..13) needed for 101+ and avoid feeding them.
                // - After opening: still avoid recklessly throwing high tiles when next player hasn't opened yet,
                //   while gently preferring to shed low/medium isolated deadwood.
                if (!opened)
                {
                    cost += face.Number * 4;
                    if (face.Number >= 10) cost += (face.Number - 9) * 6;
                }
                else
                {
                    cost += face.Number;
                    if (!nextOpened && face.Number >= 10) cost += (face.Number - 9) * 4;
                }
                return cost;
            }
            return hand.Where(t => !t.IsJoker(v.Okey)).OrderBy(Cost).First();
        }
    }
}
