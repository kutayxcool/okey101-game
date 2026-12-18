using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core
{
    public sealed class GameState
    {
        private sealed class Player
        {
            public readonly Tile?[] Rack = new Tile?[30];
            public readonly List<Tile> Discards = new();
            public Tile? Held;
            public Opening Opening;
            public int Penalties;
            public bool Confirmed;
            public int? Score;
            public int Count => Rack.Count(t => t.HasValue);
            public int Find(int id) => Array.FindIndex(Rack, t => t?.Id == id);
            public void Put(Tile tile) => Rack[Array.IndexOf(Rack, null)] = tile;
        }

        private readonly Random random;
        private readonly Player[] players = new Player[4];
        private readonly int[] totals = new int[4];
        private readonly Stack<Tile> stack = new();
        private readonly List<Meld> table = new();
        private readonly Queue<GameEvent> events = new();
        private readonly List<GameEvent> history = new();
        private Tile? taken;
        private bool misuseCharged;
        private bool fromHand;
        private bool initialDiscard;

        public int Dealer { get; private set; }
        public int Turn { get; private set; }
        public Phase Phase { get; private set; }
        public RuleMode Mode { get; }
        public Tile Indicator { get; private set; }
        public Face Okey => Indicator.IndicatorOkey();
        public int? Finisher { get; private set; }
        public bool Finalized { get; private set; }

        public GameState(int seed, RuleMode mode = RuleMode.Strict) : this(new Random(seed), mode) { }

        public GameState(Random random, RuleMode mode = RuleMode.Strict)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            Mode = mode;
            Dealer = random.Next(4);
            Deal();
        }

        private void Deal()
        {
            stack.Clear();
            table.Clear();
            history.Clear();
            taken = null;
            Finisher = null;
            Finalized = fromHand = misuseCharged = false;
            Turn = (Dealer + 1) % 4;
            initialDiscard = true;
            Phase = Phase.MustDiscard;
            var deck = Tile.Deck();
            for (int i = deck.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            int indicator = Array.FindIndex(deck, t => !t.FakeOkey);
            Indicator = deck[indicator];
            for (int i = deck.Length - 1; i >= 0; i--)
                if (i != indicator) stack.Push(deck[i]);
            for (int s = 0; s < 4; s++)
            {
                players[s] = new Player();
                for (int i = 0; i < (s == Turn ? 22 : 21); i++) players[s].Put(stack.Pop());
            }
            Emit(EventKind.Deal, Dealer, Indicator.Id);
        }

        public Result NewHand()
        {
            if (!Finalized) return Error(-1, "Önce herkes el sonunu onaylamalı.");
            Dealer = (Dealer + 1) % 4;
            Deal();
            return Success;
        }

        public GameView View(int seat)
        {
            if ((uint)seat >= 4) throw new ArgumentOutOfRangeException(nameof(seat));
            return new GameView
            {
                Seat = seat, Turn = Turn, Dealer = Dealer, Phase = Phase, Mode = Mode,
                StackCount = stack.Count, Indicator = Indicator, Table = table.ToArray(),
                Finisher = Finisher, Finalized = Finalized, DiscardHistory = history.ToArray(),
                Rack = players[seat].Rack.ToArray(), Held = players[seat].Held,
                Taken = seat == Turn ? taken : null,
                Seats = players.Select((p, i) => new SeatView
                {
                    Occupied = p.Rack.Select(t => t.HasValue).ToArray(), Holding = p.Held.HasValue,
                    Discards = p.Discards.ToArray(), Opening = p.Opening, Penalties = p.Penalties,
                    Confirmed = p.Confirmed, Total = totals[i], HandScore = p.Score
                }).ToArray()
            };
        }

        public bool TryDequeue(out GameEvent item)
        {
            item = default;
            if (events.Count == 0) return false;
            item = events.Dequeue();
            return true;
        }

        private void Emit(EventKind kind, int seat, int? id = null, int? index = null, string message = "")
        {
            var item = new GameEvent(kind, seat, id, index, message);
            events.Enqueue(item);
            if (kind == EventKind.Discard || kind == EventKind.TakeDiscard) history.Add(item);
        }

        private static Result Success => new(true);
        private Result Error(int seat, string message)
        {
            Emit(EventKind.Error, seat, message: message);
            return new Result(false, message);
        }

        private Result Warn(int seat, string message)
        {
            Emit(EventKind.Warning, seat, message: message);
            return new Result(true, message);
        }

        private bool CanPlay(int seat) => seat == Turn && Phase == Phase.MustDiscard && !initialDiscard;

        public Result Pick(int seat, int id)
        {
            if ((uint)seat >= 4 || players[seat].Find(id) < 0) return Error(seat, "Taş ıstakada yok.");
            players[seat].Held = new Tile(id);
            Emit(EventKind.Pick, seat);
            return Success;
        }

        public Result Drop(int seat)
        {
            if ((uint)seat >= 4 || !players[seat].Held.HasValue) return Error(seat, "Elde taş yok.");
            players[seat].Held = null;
            Emit(EventKind.Drop, seat);
            return Success;
        }

        public Result MoveRackTile(int seat, int id, int row, int col)
        {
            if ((uint)seat >= 4 || (uint)row >= 2 || (uint)col >= 15)
                return Error(seat, "Geçersiz koltuk veya yuva.");
            var p = players[seat];
            int a = p.Find(id), b = row * 15 + col;
            if (a < 0) return Error(seat, "Taş ıstakada yok.");
            (p.Rack[a], p.Rack[b]) = (p.Rack[b], p.Rack[a]);
            p.Held = null;
            Emit(EventKind.MoveRack, seat);
            return Success;
        }

        public Result DrawFromStack(int seat)
        {
            if (seat != Turn || Phase != Phase.MustDraw) return Error(seat, "Taş çekme sırası sizde değil.");
            players[seat].Put(stack.Pop());
            Phase = Phase.MustDiscard;
            Emit(EventKind.Draw, seat);
            return Success;
        }

        public Result TakeDiscard(int seat)
        {
            if (seat != Turn || Phase != Phase.MustDraw) return Error(seat, "Taş alma sırası sizde değil.");
            var pile = players[(seat + 3) % 4].Discards;
            if (pile.Count == 0) return Error(seat, "Solda atık yok.");
            taken = pile[pile.Count - 1];
            pile.RemoveAt(pile.Count - 1);
            players[seat].Put(taken.Value);
            Phase = Phase.MustDiscard;
            Emit(EventKind.TakeDiscard, seat, taken.Value.Id);
            return Success;
        }

        private void Remove(Player p, int id)
        {
            p.Rack[p.Find(id)] = null;
            if (p.Held?.Id == id) p.Held = null;
            if (taken?.Id == id) taken = null;
        }

        public Result OpenMelds(int seat, IEnumerable<IEnumerable<int>> groups)
        {
            if (!CanPlay(seat)) return Error(seat, "Şu anda per açılamaz.");
            var p = players[seat];
            var sets = groups?.Select(g => g?.ToArray()).ToArray();
            if (sets == null || sets.Length == 0 || sets.Any(g => g == null || g.Length == 0))
                return Error(seat, "Boş per seçilemez.");
            var ids = sets.SelectMany(g => g).ToArray();
            if (ids.Distinct().Count() != ids.Length || ids.Any(id => p.Find(id) < 0))
                return Error(seat, "Taş eksik veya birden fazla seçilmiş.");
            if (ids.Length >= p.Count) return Error(seat, "Atmak için bir taş bırakın.");
            bool first = p.Opening == Opening.None;
            if (first && taken.HasValue && !ids.Contains(taken.Value.Id) && Mode == RuleMode.Strict)
                return Error(seat, "Soldan alınan taşı açılışta kullanın.");

            var melds = sets.Select(g =>
            {
                var tiles = g.Select(id => new Tile(id)).ToArray();
                return Meld.Validate(tiles, Okey, seat) ??
                    new Meld(seat, MeldKind.Invalid, tiles, tiles.Select(t => t.Resolve(Okey)).ToArray());
            }).ToArray();
            bool pairs = sets.All(g => g.Length == 2);
            bool hasPair = sets.Any(g => g.Length == 2);
            string issue = null;
            if (melds.Any(m => m.Kind == MeldKind.Invalid)) issue = "Geçersiz per.";
            else if (first && hasPair && (!pairs || sets.Length != 5)) issue = "Tam beş çiftle açılmalı.";
            else if (first && !pairs && melds.Sum(m => m.Points) < 101) issue = "Açılış için en az 101 puan gerekli.";
            else if (p.Opening == Opening.Pairs && !pairs) issue = "Çift açan yalnızca çift ekleyebilir.";
            else if (!first && hasPair && !players.Any(x => x.Opening == Opening.Pairs))
                issue = "Henüz çift açan yok.";
            if (issue != null && Mode == RuleMode.Strict) return Error(seat, issue);

            if (first) p.Opening = pairs ? Opening.Pairs : Opening.Normal;
            fromHand = first && ids.Length == p.Count - 1;
            foreach (int id in ids) Remove(p, id);
            foreach (var meld in melds)
            {
                table.Add(meld);
                Emit(EventKind.Open, seat, index: table.Count - 1);
            }
            return issue == null ? Success : Warn(seat, issue);
        }

        public Result AddToMeld(int seat, int index, int id, bool swap = false, bool preferLeft = false)
        {
            if (!CanPlay(seat) || (uint)index >= table.Count) return Error(seat, "Şu anda bu pere işlenemez.");
            var p = players[seat];
            if (p.Opening == Opening.None) return Error(seat, "Önce el açın.");
            if (p.Find(id) < 0 || (!swap && p.Count == 1)) return Error(seat, "İşlenecek taş yok.");
            var meld = table[index];
            if (p.Opening == Opening.Pairs && meld.Kind != MeldKind.Pair)
                return Error(seat, "Çift açan yalnızca çifte işleyebilir.");
            var tile = new Tile(id);
            if (swap)
            {
                int slot = meld.SwapIndex(tile, Okey);
                if (slot < 0) return Error(seat, "Taş okeyin yerini tutmuyor.");
                Remove(p, id);
                p.Put(meld.Tiles[slot]);
                table[index] = meld.Replace(slot, tile);
                Emit(EventKind.Swap, seat, id, index);
                return Success;
            }
            var next = meld.Extend(tile, Okey, preferLeft);
            if (next == null) return Error(seat, "Bu taş pere uymuyor.");
            Remove(p, id);
            table[index] = next;
            Emit(EventKind.AddToMeld, seat, id, index);
            return Success;
        }

        private void Charge(int seat, string reason)
        {
            players[seat].Penalties += 101;
            Emit(EventKind.Penalty, seat, message: reason);
        }

        public Result Discard(int seat, int id)
        {
            if (seat != Turn || Phase != Phase.MustDiscard) return Error(seat, "Taş atma sırası sizde değil.");
            var p = players[seat];
            if (p.Find(id) < 0) return Error(seat, "Taş ıstakada yok.");
            var result = Success;
            if (taken.HasValue)
            {
                const string reason = "Soldan alınan taş aynı turda kullanılmalı.";
                if (Mode == RuleMode.Strict)
                {
                    // İlk denemede uyar ve cezalandır; oyuncu yine de açamıyorsa ikinci denemede
                    // atışa izin ver ki oyun kilitlenmesin.
                    if (!misuseCharged)
                    {
                        Charge(seat, reason);
                        misuseCharged = true;
                        return Error(seat, reason + " (+101 ceza) Kullanamıyorsanız tekrar atın.");
                    }
                }
                result = Warn(seat, reason);
            }
            int next = (seat + 1) % 4;
            var tile = new Tile(id);
            if (tile.IsJoker(Okey))
            {
                if (p.Count > 1) Charge(seat, "Okey atıldı.");
            }
            else if (table.Any(m => m.Owner == next && m.Extend(tile, Okey) != null))
                Charge(seat, "İşler taş atıldı.");
            Remove(p, id);
            p.Discards.Add(tile);
            Emit(EventKind.Discard, seat, id);
            taken = null;
            initialDiscard = misuseCharged = false;
            if (p.Count == 0) End(seat, tile.IsJoker(Okey));
            else
            {
                Turn = next;
                Phase = Phase.MustDraw;
                if (stack.Count == 0) End(null, false);
            }
            fromHand = false;
            return result;
        }

        private void End(int? winner, bool lastOkey)
        {
            Phase = Phase.HandEnd;
            Finisher = winner;
            bool pairWinner = winner.HasValue && players[winner.Value].Opening == Opening.Pairs;
            for (int s = 0; s < 4; s++)
            {
                var p = players[s];
                p.Score = Scoring.Score(p.Rack.Where(t => t.HasValue).Select(t => t.Value),
                    Okey, p.Opening, p.Penalties, s == winner, lastOkey, fromHand, pairWinner);
            }
            Emit(EventKind.HandEnd, winner ?? -1);
        }

        public Result ConfirmEnd(int seat)
        {
            if ((uint)seat >= 4 || Phase != Phase.HandEnd || players[seat].Confirmed)
                return Error(seat, "El sonu onaylanamaz.");
            players[seat].Confirmed = true;
            Emit(EventKind.Confirm, seat);
            if (players.All(p => p.Confirmed))
            {
                for (int s = 0; s < 4; s++) totals[s] += players[s].Score.Value;
                Finalized = true;
                Emit(EventKind.Finalized, -1);
            }
            return Success;
        }
    }
}
