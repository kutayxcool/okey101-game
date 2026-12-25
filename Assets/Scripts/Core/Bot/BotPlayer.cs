using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Bot
{
    public enum Difficulty { Easy, Normal, Hard }
    public enum ActionKind { Wait, Draw, TakeDiscard, Open, Add, Swap, Discard, ReturnDiscard, Confirm }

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
            ActionKind.ReturnDiscard => game.Discard(Seat, TileId, (Seat + 3) % 4),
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
            var play = Play(view, view.Hand.ToArray(), view.Taken);
            if (play != null) return play;
            if (view.Taken.HasValue)
                return new BotAction(ActionKind.ReturnDiscard, seat, view.Taken.Value.Id);
            return new BotAction(ActionKind.Discard, seat, ChooseDiscard(view).Id);
        }

        public bool ShouldTakeDiscard(GameView view)
        {
            var pile = view.Seats[view.Previous].Discards;
            if (view.MustDrawStack || view.StackCount == 0 || pile.Length == 0) return false;
            var top = pile[pile.Length - 1];
            var nextHand = view.Hand.Append(top).ToArray();
            var action = Play(view, nextHand, top);
            return action != null && CanLegallyUseTaken(view, nextHand, top, action);
        }

        // Soldan alınan taşın aynı turda yasal olarak açılabileceğini veya işlenebileceğini kesin doğrular.
        private static bool CanLegallyUseTaken(GameView v, Tile[] hand, Tile taken, BotAction action)
        {
            var opening = v.Seats[v.Seat].Opening;
            switch (action.Kind)
            {
                case ActionKind.Open:
                {
                    if (action.Groups == null || action.Groups.Length == 0) return false;
                    var ids = action.Groups.SelectMany(g => g).ToArray();
                    if (!ids.Contains(taken.Id) || ids.Length >= hand.Length) return false;
                    bool pairs = action.Groups.All(g => g.Length == 2);
                    bool hasPair = action.Groups.Any(g => g.Length == 2);
                    var melds = action.Groups
                        .Select(g => Meld.Validate(g.Select(id => new Tile(id)).ToArray(), v.Okey, v.Seat))
                        .ToArray();
                    if (melds.Any(m => m == null)) return false;
                    bool first = opening == Opening.None;
                    if (first && hasPair && (!pairs || action.Groups.Length < 5)) return false;
                    if (first && !pairs && melds.Sum(m => m.Points) < v.OpenThreshold) return false;
                    if (opening == Opening.Pairs && !pairs) return false;
                    if (opening == Opening.Normal && hasPair) return false;
                    if (!first && hasPair && !v.Seats.Any(s => s.Opening == Opening.Pairs)) return false;
                    return true;
                }
                case ActionKind.Add:
                    return opening != Opening.None && action.TileId == taken.Id && hand.Length >= 2 &&
                        (uint)action.MeldIndex < v.Table.Length &&
                        v.Table[action.MeldIndex].Extend(taken, v.Okey) != null;
                case ActionKind.Swap:
                    return opening != Opening.None && action.TileId == taken.Id &&
                        (uint)action.MeldIndex < v.Table.Length &&
                        v.Table[action.MeldIndex].SwapIndex(taken, v.Okey) >= 0;
                default:
                    return false;
            }
        }

        // Preview and actual play share the same legality and discard-reservation checks.
        private BotAction Play(GameView v, Tile[] hand, Tile? required)
        {
            var opening = v.Seats[v.Seat].Opening;
            bool first = opening == Opening.None;
            if (v.MustUseOkey is { } okey) return UseOkey(v, hand, okey);
            if (opening != Opening.Pairs && hand.Length >= 4)
            {
                int threshold = first ? v.OpenThreshold + (difficulty == Difficulty.Easy ? 14 : 0) : 1;
                var plan = HandPlanner.PlanHand(hand, v.Okey, required?.Id, true);
                if (first && difficulty != Difficulty.Easy && plan.Points >= threshold &&
                    hand.Any(t => t.IsJoker(v.Okey)) && !(required?.IsJoker(v.Okey) ?? false))
                {
                    // Okeysiz de açılabiliyorsa okeyi perine koyma: rakip alırsa ceza sana yazılır.
                    // Okey aynı turda başkasının perine işlenir ya da eli okeyle bitirmek için kalır.
                    var plain = HandPlanner.PlanHand(hand.Where(t => !t.IsJoker(v.Okey)), v.Okey, required?.Id, true);
                    if (plain.Points >= threshold) plan = plain;
                    else if (difficulty == Difficulty.Hard && !required.HasValue) plan = SaferOkey(v, hand, plan, threshold);
                }
                if (plan.Points >= threshold && SafeRemainder(hand, plan.Groups, v.Okey))
                    return new BotAction(ActionKind.Open, v.Seat, groups: plan.Groups);
            }

            // Aynı elde hem per hem çift açılmaz: perle açan çift ekleyemez.
            bool allowPairs = first ? difficulty != Difficulty.Easy : v.Seats[v.Seat].Opening == Opening.Pairs;
            if (allowPairs)
            {
                var pairs = HandPlanner.BestPairs(hand, v.Okey, required?.Id);
                if (!required.HasValue || (pairs.Length > 0 && pairs[0].Contains(required.Value.Id)))
                    for (int count = pairs.Length; count >= (first ? 5 : 1); count--)
                    {
                        var groups = pairs.Take(count).ToArray();
                        if (SafeRemainder(hand, groups, v.Okey))
                            return new BotAction(ActionKind.Open, v.Seat, groups: groups);
                    }
            }
            if (first) return null;
            return Layoffs(v, hand, required).FirstOrDefault();
        }

        // Okey açılışta gerekiyorsa gerçek taşı görünmüş (ya da az kalmış) bir yere koy: taş rakipteyse okey gider, +101 yazılır.
        private static HandPlan SaferOkey(GameView v, Tile[] hand, HandPlan plan, int threshold)
        {
            double Cost(HandPlan p)
            {
                double cost = -p.Points;
                foreach (var g in p.Groups)
                {
                    var meld = Meld.Validate(g.Select(id => new Tile(id)).ToList(), v.Okey);
                    if (meld == null) return double.MaxValue;
                    for (int i = 0; i < meld.Tiles.Count; i++)
                        if (meld.Tiles[i].IsJoker(v.Okey)) cost += K[8] * Unseen(v, meld.Faces[i]);
                }
                return cost;
            }
            double best = Cost(plan);
            foreach (var skip in hand)
            {
                if (skip.IsJoker(v.Okey)) continue;
                var other = HandPlanner.PlanHand(hand.Where(t => t.Id != skip.Id), v.Okey, null, true);
                if (other.Points < threshold) continue;
                double c = Cost(other);
                if (c < best) (best, plan) = (c, other);
            }
            return plan;
        }

        // Atıştan sonra elde yalnızca okey kalabilir: sonraki tur ya bir pere işlenir ya da atılarak el okeyle bitirilir.
        // Yeter ki bu tur atılacak bir taş olsun; tek kalan taş okeyse o da bitiş taşıdır.
        private static bool SafeRemainder(Tile[] hand, int[][] groups, Face okey)
        {
            var used = new HashSet<int>(groups.SelectMany(g => g));
            int left = hand.Length - used.Count;
            return left == 1 || hand.Any(t => !used.Contains(t.Id) && !t.IsJoker(okey));
        }

        public IEnumerable<BotAction> FindLayoffs(GameView view) =>
            Layoffs(view, view.Hand.ToArray(), view.Taken);

        private static IEnumerable<BotAction> Layoffs(GameView v, Tile[] hand, Tile? required)
        {
            var opening = v.Seats[v.Seat].Opening;
            if (opening == Opening.None || hand.Length < 2) yield break;
            int naturals = hand.Count(t => !t.IsJoker(v.Okey));
            foreach (var tile in hand.OrderBy(t => t.IsJoker(v.Okey)))
            {
                if (required.HasValue && tile.Id != required.Value.Id) continue;
                bool joker = tile.IsJoker(v.Okey);
                // Bitiş dışında okey atılmaz: işledikten sonra ya tek taş kalmalı ya da elde sıradan bir taş olmalı.
                if (hand.Length > 2 && naturals - (joker ? 0 : 1) == 0) continue;
                if (joker)
                {
                    int best = OkeySpot(v, tile);
                    if (best >= 0) yield return new BotAction(ActionKind.Add, v.Seat, tile.Id, best);
                    continue;
                }
                for (int i = 0; i < v.Table.Length; i++)
                {
                    var meld = v.Table[i];
                    if (meld.SwapIndex(tile, v.Okey) >= 0)
                        yield return new BotAction(ActionKind.Swap, v.Seat, tile.Id, i);
                    else if (meld.Extend(tile, v.Okey) != null)
                        yield return new BotAction(ActionKind.Add, v.Seat, tile.Id, i);
                }
            }
        }

        // Okeyi, gerçek taşı artık çıkamayacak ya da başkasına ait bir pere koy: alınırsa ceza perin sahibine yazılır.
        private static int OkeySpot(GameView v, Tile okey)
        {
            int best = -1, bestRisk = int.MaxValue;
            for (int i = 0; i < v.Table.Length; i++)
            {
                var next = v.Table[i].Extend(okey, v.Okey);
                if (next == null) continue;
                int slot = 0;
                while (next.Tiles[slot].Id != okey.Id) slot++;
                int risk = v.Rules.SameTeam(v.Table[i].Owner, v.Seat) ? Unseen(v, next.Faces[slot]) : 0;
                if (risk < bestRisk) (best, bestRisk) = (i, risk);
            }
            return best;
        }

        private static BotAction UseOkey(GameView v, Tile[] hand, Tile okey)
        {
            if (v.Seats[v.Seat].Opening == Opening.Normal && hand.Length >= 4)
            {
                var plan = HandPlanner.PlanHand(hand, v.Okey, okey.Id, true);
                if (plan.Points > 0 && SafeRemainder(hand, plan.Groups, v.Okey))
                    return new BotAction(ActionKind.Open, v.Seat, groups: plan.Groups);
            }
            int spot = OkeySpot(v, okey);
            if (spot >= 0) return new BotAction(ActionKind.Add, v.Seat, okey.Id, spot);
            var mate = hand.Where(t => t.Id != okey.Id).OrderByDescending(t => t.IsJoker(v.Okey) ? 0 : t.Resolve(v.Okey).Number).First();
            return new BotAction(ActionKind.Open, v.Seat, groups: new[] { new[] { mate.Id, okey.Id } });
        }

        // Bu yüzden kaç taş hâlâ görünmüyor (destede ya da bir ıstakada)?
        private static int Unseen(GameView v, Face face)
        {
            int seen = 0;
            bool Same(Tile t) => !t.IsJoker(v.Okey) && t.Resolve(v.Okey).Equals(face);
            foreach (var t in v.Hand) if (Same(t)) seen++;
            foreach (var m in v.Table) foreach (var t in m.Tiles) if (Same(t)) seen++;
            foreach (var s in v.Seats) foreach (var t in s.Discards) if (Same(t)) seen++;
            if (Same(v.Indicator)) seen++;
            return Math.Max(0, 2 - seen);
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
            var naturals = hand.Where(t => !t.IsJoker(v.Okey)).ToArray();
            if (naturals.Length == 0) return hand[0];
            if (naturals.Length == 1) return naturals[0];
            var plan = HandPlanner.PlanHand(hand, v.Okey);
            var used = new HashSet<int>(plan.Groups.SelectMany(g => g));
            var history = v.DiscardHistory.Where(e => e.Seat == v.Next).ToArray();
            var opening = v.Seats[v.Seat].Opening;
            bool pairsMode = opening == Opening.Pairs, opened = opening != Opening.None;
            bool nextOpened = v.Seats[v.Next].Opening != Opening.None;
            var worth = difficulty == Difficulty.Easy ? null : Worth(v, hand, plan);
            // Zor bot sıradakini açtırmamaya çok dikkat eder, Orta bot daha az: daha çok el açılır ama daha çok ceza yer.
            double care = difficulty == Difficulty.Hard ? 1 : .35;
            bool feeds = v.Rules.Penalties && difficulty != Difficulty.Easy &&
                !nextOpened && !v.Rules.SameTeam(v.Seat, v.Next);
            double Cost(Tile t)
            {
                var face = t.Resolve(v.Okey);
                // Never break a formed meld if any loose tile exists.
                double cost = used.Contains(t.Id) && !pairsMode ? 320 : 0;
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
                        if (pairsMode) cost += 220;
                        else cost -= 12; // Duplicate loose tile has no meld value outside pair mode.
                    }
                    else
                    {
                        double near = StrongRelated(face, f) ? free ? 16 : 4 : Related(face, f) ? free ? 8 : 2 : 0;
                        cost += worth == null ? near : near * K[0];
                    }
                }
                foreach (var e in history)
                {
                    var seen = new Tile(e.TileId.Value).Resolve(v.Okey);
                    if (e.Kind == EventKind.TakeDiscard && Related(face, seen)) cost += 26;
                    if (e.Kind == EventKind.Discard && face.Equals(seen)) cost -= 14;
                }
                if (worth == null)
                {
                    // Easy bot: protect high tiles before opening so it doesn't recklessly discard 10..13.
                    double easyVal = !opened
                        ? face.Number * 3 + (face.Number >= 10 ? (face.Number - 9) * 5 : 0)
                        : face.Number;
                    return cost + easyVal;
                }
                cost += worth[t.Id];
                // Sıradaki açmadıysa: elini açtıracak canlı bir taş bana sayısının on katını yazdırır.
                if (feeds) cost += care * Live(v, face) * (K[1] + K[7] * face.Number / 13);
                // Açmadan önce yüksek taş (10..13) açılışa yarar ve rakibe verilmemeli; açtıktan sonra elde kalan sayı cezadır.
                double highGuard = !opened && face.Number >= 10 ? (face.Number - 9) * 4.0 : 0.0;
                return cost + highGuard + face.Number * (opened ? -K[2] : K[3]);
            }
            return naturals.OrderBy(Cost).First();
        }

        // Katsayılar binlerce elle ayarlandı: komşuluk, canlı taş, açık/kapalı elde sayı, açılış, puan, işleme, yüksek canlı taş, okeyin gideceği yer.
        internal static double[] K = { .14, 3, 3, .4, 120, 1, 60, 25, 20 };

        // Gelecek taşa göre her taşın değeri: görünmeyen her yüz için "bu gelirse elim ne olur" sorusunu tek tek çözer,
        // o eldeki perlere (ya da beş çifte) giren taşlara gelme olasılığı kadar pay yazar.
        private Dictionary<int, double> Worth(GameView v, Tile[] hand, HandPlan now)
        {
            var worth = hand.ToDictionary(t => t.Id, _ => 0.0);
            var opening = v.Seats[v.Seat].Opening;
            bool first = opening == Opening.None;
            var seen = new HashSet<int>(hand.Select(t => t.Id)) { v.Indicator.Id };
            foreach (var m in v.Table) foreach (var t in m.Tiles) seen.Add(t.Id);
            foreach (var s in v.Seats) foreach (var t in s.Discards) seen.Add(t.Id);
            var unseen = Enumerable.Range(0, Tile.Count).Where(id => !seen.Contains(id)).Select(id => new Tile(id)).ToArray();
            if (unseen.Length == 0) return worth;
            int pairsNow = HandPlanner.BestPairs(hand, v.Okey).Length;
            foreach (var group in unseen.GroupBy(t => t.IsJoker(v.Okey) ? -1 : t.Resolve(v.Okey).Index))
            {
                double p = group.Count() / (double)unseen.Length;
                var drawn = group.First();
                var next = hand.Append(drawn).ToArray();
                if (opening != Opening.Pairs)
                {
                    var plan = HandPlanner.PlanHand(next, v.Okey);
                    double gain = first
                        ? (plan.Points >= v.OpenThreshold && now.Points < v.OpenThreshold ? K[4] : 0) + (plan.Points - now.Points) * K[5]
                        : plan.Points > now.Points ? K[6] : 0;
                    if (gain > 0)
                        foreach (int id in plan.Groups.SelectMany(g => g))
                            if (worth.ContainsKey(id)) worth[id] += p * gain;
                }
                if (first && pairsNow >= 3)
                {
                    var pairs = HandPlanner.BestPairs(next, v.Okey);
                    if (pairs.Length > pairsNow)
                        foreach (int id in pairs.SelectMany(x => x))
                            if (worth.ContainsKey(id)) worth[id] += p * (pairs.Length >= 5 ? K[4] : K[4] * .25);
                }
            }
            return worth;
        }

        // Taşın rakipte perle birleşebileceği yollar, eksik iki taşın kaçar tane göründüğüyle ağırlıklı (0: ölü, 6: hepsi açık).
        private static double Live(GameView v, Face f)
        {
            int U(int c, int n) => n < 1 || n > 13 ? 0 : Unseen(v, new Face((TileColor)c, n));
            double ways = 0;
            int color = (int)f.Color, n = f.Number;
            for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                    if (a != color && b != color) ways += U(a, n) * U(b, n);
            ways += U(color, n - 2) * U(color, n - 1) + U(color, n - 1) * U(color, n + 1) + U(color, n + 1) * U(color, n + 2);
            return ways / 4;
        }
    }
}
