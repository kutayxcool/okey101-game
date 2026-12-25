using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Bot;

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
            public int OpeningPoints;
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
        private readonly int[] wallets =
        {
            StakeLedger.DefaultStartingWallet,
            StakeLedger.DefaultStartingWallet,
            StakeLedger.DefaultStartingWallet,
            StakeLedger.DefaultStartingWallet
        };
        private readonly List<int[]> handHistory = new();
        private MatchSettlement lastSettlement;
        private readonly Stack<Tile> stack = new();
        private readonly List<Meld> table = new();
        private readonly Queue<GameEvent> events = new();
        private readonly List<GameEvent> history = new();
        private Tile? taken;
        private bool misuseWarned;
        private bool playedMeld;
        private bool returned;
        private int? swappedOkey;
        private bool automatic; // süre dolunca yapılan hamlede ceza yazılmaz
        private readonly RoomRules rules;
        public RoomRules Rules => rules.Copy();
        public int HandNumber { get; private set; } = 1;
        public bool MatchOver => Finalized && HandNumber == rules.Rounds;

        public int TeamTotal(int seat) => totals[seat] + (rules.Teams ? totals[RoomRules.Partner(seat)] : 0);

        public int OpenThreshold(int seat)
        {
            int threshold = 101;
            if (!rules.Doubling) return threshold;
            for (int i = 0; i < 4; i++)
                if (i != seat && (rules.PartnerDoubling || !rules.SameTeam(i, seat)))
                    threshold = Math.Max(threshold, players[i].OpeningPoints + 1);
            return threshold;
        }
        private bool fromHand;

        public int Dealer { get; private set; }
        public int Turn { get; private set; }
        public Phase Phase { get; private set; }
        public RuleMode Mode { get; }
        public Tile Indicator { get; private set; }
        public Face Okey => Indicator.IndicatorOkey();
        public int? Finisher { get; private set; }
        public bool Finalized { get; private set; }

        public GameState(int seed, RuleMode mode = RuleMode.Strict) : this(new Random(seed), mode) { }

        public GameState(Random random, RuleMode mode = RuleMode.Strict) : this(random, new RoomRules(), mode) { }

        public GameState(int seed, RoomRules rules, RuleMode mode = RuleMode.Strict)
            : this(new Random(seed), rules, mode) { }

        public GameState(Random random, RoomRules rules, RuleMode mode = RuleMode.Strict)
        {
            this.rules = rules?.Copy() ?? throw new ArgumentNullException(nameof(rules));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            Mode = mode;
            Dealer = random.Next(4);
            DeductEntryStakes();
            Deal();
        }

        private void DeductEntryStakes()
        {
            handHistory.Clear();
            lastSettlement = null;
            if (rules.Stake <= 0) return;
            for (int i = 0; i < 4; i++) wallets[i] -= rules.Stake;
        }

        private void Deal()
        {
            stack.Clear();
            table.Clear();
            history.Clear();
            taken = null;
            swappedOkey = null;
            Finisher = null;
            Finalized = fromHand = misuseWarned = playedMeld = returned = false;
            Turn = (Dealer + 1) % 4;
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

        public Result NewMatch()
        {
            if (!MatchOver) return Error(-1, "Maç henüz bitmedi.");
            Array.Clear(totals, 0, totals.Length);
            HandNumber = 1;
            Dealer = random.Next(4);
            DeductEntryStakes();
            Deal();
            return Success;
        }

        public Result NewHand()
        {
            if (!Finalized) return Error(-1, "Önce herkes el sonunu onaylamalı.");
            if (MatchOver) return Error(-1, "Maç bitti. Yeni maç başlatın.");
            HandNumber++;
            Dealer = (Dealer + 1) % 4;
            Deal();
            return Success;
        }

        public GameView View(int seat)
        {
            if ((uint)seat >= 4) throw new ArgumentOutOfRangeException(nameof(seat));
            return new GameView
            {
                Rules = Rules, HandNumber = HandNumber, MatchOver = MatchOver,
                OpenThreshold = OpenThreshold(seat), MustDrawStack = seat == Turn && returned,
                Seat = seat, Turn = Turn, Dealer = Dealer, Phase = Phase, Mode = Mode,
                StackCount = stack.Count, Indicator = Indicator, Table = table.ToArray(),
                Finisher = Finisher, Finalized = Finalized, DiscardHistory = history.ToArray(),
                HandHistory = handHistory.Select(row => (int[])row.Clone()).ToArray(),
                Rack = players[seat].Rack.ToArray(), Held = players[seat].Held,
                Taken = seat == Turn ? taken : null,
                MustUseOkey = seat == Turn ? OkeyToUse(players[seat]) : null,
                Seats = players.Select((p, i) => new SeatView
                {
                    Occupied = p.Rack.Select(t => t.HasValue).ToArray(), Holding = p.Held.HasValue,
                    Remains = Phase == Phase.HandEnd ? p.Rack.ToArray() : null,
                    Discards = p.Discards.ToArray(), Opening = p.Opening, Penalties = p.Penalties,
                    Confirmed = p.Confirmed, Total = totals[i], TeamTotal = TeamTotal(i), HandScore = p.Score,
                    Wallet = wallets[i],
                    MatchRank = lastSettlement != null ? lastSettlement.Ranks[i] : 0,
                    MatchPayout = lastSettlement != null ? lastSettlement.Payouts[i] : 0,
                    MatchNet = lastSettlement != null ? lastSettlement.NetChanges[i] : 0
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

        private bool CanPlay(int seat) => seat == Turn && Phase == Phase.MustDiscard;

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

        public Result ArrangeRack(int seat, int[] layout)
        {
            if ((uint)seat >= 4 || Phase == Phase.HandEnd || layout == null || layout.Length != 30)
                return Error(seat, "Istaka düzenlenemez.");
            var p = players[seat];
            var ids = new HashSet<int>(p.Rack.Where(t => t.HasValue).Select(t => t.Value.Id));
            if (layout.Any(id => id != -1 && !ids.Remove(id)) || ids.Count != 0)
                return Error(seat, "Düzen ıstakadaki taşlarla eşleşmiyor.");
            for (int i = 0; i < layout.Length; i++)
                p.Rack[i] = layout[i] == -1 ? (Tile?)null : new Tile(layout[i]);
            p.Held = null;
            Emit(EventKind.MoveRack, seat);
            return Success;
        }

        private bool Free => Mode == RuleMode.Free;

        public Result DrawFromStack(int seat)
        {
            if ((uint)seat >= 4 || Phase == Phase.HandEnd) return Error(seat, "Şu anda taş çekilemez.");
            if (!Free && (seat != Turn || Phase != Phase.MustDraw)) return Error(seat, "Taş çekme sırası sizde değil.");
            if (stack.Count == 0)
            {
                if (seat == Turn && Phase == Phase.MustDraw) { End(null, false); return Success; }
                return Error(seat, "Ortada taş kalmadı.");
            }
            if (players[seat].Count >= 30) return Error(seat, "Istaka dolu.");
            players[seat].Put(stack.Pop());
            if (seat == Turn && Phase == Phase.MustDraw) Phase = Phase.MustDiscard;
            Emit(EventKind.Draw, seat);
            return Success;
        }

        public Result TakeDiscard(int seat) => TakeDiscard(seat, (seat + 3) % 4, -1);

        public Result TakeDiscard(int seat, int fromSeat, int tileIndex = -1)
        {
            if ((uint)seat >= 4 || (uint)fromSeat >= 4 || Phase == Phase.HandEnd)
                return Error(seat, "Şu anda taş alınamaz.");
            if (!Free)
            {
                if (seat != Turn || Phase != Phase.MustDraw) return Error(seat, "Taş alma sırası sizde değil.");
                if (stack.Count == 0) { End(null, false); return Error(seat, "Ortada taş kalmadı; el bitti."); }
                if (returned) return Error(seat, "Geri koyduğun taşı tekrar alamazsın; ortadan çek.");
                if (fromSeat != (seat + 3) % 4) return Error(seat, "Klasik modda yalnızca soldaki atık alınabilir.");
            }
            var pile = players[fromSeat].Discards;
            if (pile.Count == 0) return Error(seat, fromSeat == (seat + 3) % 4 ? "Solda atık yok." : "Bu yığında taş yok.");
            if (players[seat].Count >= 30) return Error(seat, "Istaka dolu.");
            int idx = tileIndex < 0 ? pile.Count - 1 : tileIndex;
            if (!Free && idx != pile.Count - 1) return Error(seat, "Klasik modda yalnızca en üstteki atık alınabilir.");
            if ((uint)idx >= pile.Count) return Error(seat, "Seçilen taş yığında yok.");
            var picked = pile[idx];
            pile.RemoveAt(idx);
            players[seat].Put(picked);
            if (seat == Turn && Phase == Phase.MustDraw)
            {
                taken = picked;
                Phase = Phase.MustDiscard;
            }
            Emit(EventKind.TakeDiscard, seat, picked.Id, fromSeat);
            return Success;
        }

        private void Remove(Player p, int id)
        {
            p.Rack[p.Find(id)] = null;
            if (p.Held?.Id == id) p.Held = null;
            if (taken?.Id == id) taken = null;
            if (swappedOkey == id) swappedOkey = null;
        }

        // Soldan alınan taş (okey dahil) aynı turda kullanılmalı; masadaki perden alınan okey ise elde tutulabilir.
        private Tile? OkeyToUse(Player p) => null;

        private static float ClampCoord(float v) => v < -1.18f ? -1.18f : v > 1.18f ? 1.18f : v;

        public Result OpenMelds(int seat, IEnumerable<IEnumerable<int>> groups) =>
            OpenMelds(seat, groups, (IEnumerable<(bool, float, float, int)>)null);

        public Result OpenMelds(int seat, IEnumerable<IEnumerable<int>> groups,
            IEnumerable<(bool hasPos, float x, float z)> positions) =>
            OpenMelds(seat, groups, positions?.Select(p => (p.hasPos, p.x, p.z, 0)));

        public Result OpenMelds(int seat, IEnumerable<IEnumerable<int>> groups,
            IEnumerable<(bool hasPos, float x, float z, int rotation)> positions)
        {
            if ((uint)seat >= 4 || Phase == Phase.HandEnd) return Error(seat, "Şu anda per açılamaz.");
            if (!Free && !CanPlay(seat)) return Error(seat, "Şu anda per açılamaz.");
            var p = players[seat];
            var sets = groups?.Select(g => g?.ToArray()).ToArray();
            if (sets == null || sets.Length == 0 || sets.Any(g => g == null || g.Length == 0))
                return Error(seat, "Boş per seçilemez.");
            var ids = sets.SelectMany(g => g).ToArray();
            if (ids.Distinct().Count() != ids.Length || ids.Any(id => p.Find(id) < 0))
                return Error(seat, "Taş eksik veya birden fazla seçilmiş.");
            if (!Free && ids.Length >= p.Count) return Error(seat, "Atmak için bir taş bırakın.");
            bool first = p.Opening == Opening.None;
            if (taken.HasValue && !ids.Contains(taken.Value.Id) && !Free)
                return Error(seat, "Soldan alınan taşı bu açılışta kullanmalısınız.");

            var posList = positions?.ToArray();
            var melds = sets.Select((g, idx) =>
            {
                var tiles = g.Select(id => new Tile(id)).ToArray();
                var m = Meld.Validate(tiles, Okey, seat) ??
                    new Meld(seat, MeldKind.Invalid, tiles, tiles.Select(t => t.Resolve(Okey)).ToArray());
                if (posList != null && idx < posList.Length && posList[idx].hasPos)
                    m = m.WithPosition(ClampCoord(posList[idx].x), ClampCoord(posList[idx].z), posList[idx].rotation);
                return m;
            }).ToArray();
            bool pairs = sets.All(g => g.Length == 2);
            bool hasPair = sets.Any(g => g.Length == 2);
            int points = melds.Sum(m => m.Points);
            int threshold = OpenThreshold(seat);
            string issue = null;
            if (melds.Any(m => m.Kind == MeldKind.Invalid)) issue = "Geçersiz per.";
            else if (first && hasPair && (!pairs || sets.Length < 5)) issue = "En az beş çiftle açılmalı.";
            else if (first && !pairs && points < threshold) issue = $"Açılış için en az {threshold} puan gerekli.";
            else if (p.Opening == Opening.Pairs && !pairs) issue = "Elini çiftle açtın, bu elde per açamazsın.";
            else if (p.Opening == Opening.Normal && hasPair) issue = "Elini perle açtın, bu elde çift açamazsın.";
            if (issue != null && !Free) return Error(seat, issue);

            if (first)
            {
                p.Opening = pairs ? Opening.Pairs : Opening.Normal;
                if (!pairs) p.OpeningPoints = points;
                if (taken.HasValue && ids.Contains(taken.Value.Id))
                {
                    // Taşı atan, taşın üstündeki sayının on katını yazar.
                    int fine = 10 * taken.Value.Resolve(Okey).Number;
                    Charge((seat + 3) % 4, fine, "Attığın taşla el açıldığı", "attığı taşla el açıldığı");
                }
            }
            playedMeld = true;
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
            if ((uint)seat >= 4 || Phase == Phase.HandEnd || (uint)index >= table.Count)
                return Error(seat, "Şu anda bu pere işlenemez.");
            if (!Free && !CanPlay(seat)) return Error(seat, "Şu anda bu pere işlenemez.");
            var p = players[seat];
            if (!Free && p.Opening == Opening.None) return Error(seat, "Önce el açın.");
            if (!Free && taken.HasValue && id != taken.Value.Id)
                return Error(seat, "Önce soldan aldığınız taşı kullanmalısınız.");
            var meld = table[index];
            var tile = new Tile(id);
            bool autoSwap = !swap && meld.SwapIndex(tile, Okey) >= 0;
            bool doSwap = swap || autoSwap;
            if (p.Find(id) < 0 || (!Free && !doSwap && p.Count == 1)) return Error(seat, "İşlenecek taş yok.");
            if (doSwap)
            {
                int slot = meld.SwapIndex(tile, Okey);
                if (slot < 0 && Free)
                {
                    for (int i = 0; i < meld.Tiles.Count; i++)
                        if (meld.Tiles[i].IsJoker(Okey)) { slot = i; break; }
                }
                if (slot < 0) return Error(seat, "Taş okeyin yerini tutmuyor.");
                Remove(p, id);
                p.Put(meld.Tiles[slot]);
                if (seat == Turn) swappedOkey = meld.Tiles[slot].Id;
                table[index] = meld.Replace(slot, tile, Okey);
                playedMeld = true;
                Emit(EventKind.Swap, seat, id, index);
                if (!rules.SameTeam(seat, meld.Owner))
                    Charge(meld.Owner, 101, "Perindeki okey alındığı", "perindeki okey alındığı");
                return Success;
            }
            var next = meld.Extend(tile, Okey, preferLeft);
            if (next == null)
            {
                if (!Free) return Error(seat, "Bu taş pere uymuyor.");
                next = meld.AppendRaw(tile, Okey, preferLeft);
                if (next == null) return Error(seat, "Bu taş pere eklenemedi.");
            }
            Remove(p, id);
            playedMeld = true;
            table[index] = next;
            Emit(EventKind.AddToMeld, seat, id, index);
            return Success;
        }

        public Result TakeFromMeld(int seat, int index, int tileIndex = -1)
        {
            if (!Free) return Error(seat, "Klasik modda masadan taş alınamaz.");
            if ((uint)seat >= 4 || Phase == Phase.HandEnd || (uint)index >= table.Count)
                return Error(seat, "Bu perden taş alınamaz.");
            var p = players[seat];
            if (p.Count >= 30) return Error(seat, "Istaka dolu.");
            var meld = table[index];
            int slot = tileIndex < 0 ? meld.Tiles.Count - 1 : tileIndex;
            if ((uint)slot >= meld.Tiles.Count) return Error(seat, "Taş bulunamadı.");
            var tile = meld.Tiles[slot];
            p.Put(tile);
            var updated = meld.RemoveAt(slot, Okey);
            if (updated == null) table.RemoveAt(index);
            else table[index] = updated;
            Emit(EventKind.TakeFromMeld, seat, tile.Id, index);
            return Success;
        }

        public Result MoveMeld(int seat, int index, float x, float z, int rotation = -1)
        {
            if ((uint)seat >= 4 || Phase == Phase.HandEnd || (uint)index >= table.Count)
                return Error(seat, "Bu per taşınamaz.");
            if (!Free && table[index].Owner != seat)
                return Error(seat, "Klasik modda yalnızca kendi perinizi taşıyabilirsiniz.");
            int rot = rotation >= 0 ? rotation : table[index].Rotation;
            table[index] = table[index].WithPosition(ClampCoord(x), ClampCoord(z), rot);
            Emit(EventKind.MoveMeld, seat, index: index);
            return Success;
        }

        // Bildirimin iki hâli vardır: cezayı yiyene "yedin", ötekilere adıyla "yedi" ({0} yerine oyuncunun adı gelir).
        private void Charge(int seat, int amount, string mine, string theirs)
        {
            if (Free || automatic || !rules.Penalties) return;
            players[seat].Penalties += amount;
            Emit(EventKind.Penalty, seat, message: $"{mine} için {amount} ceza yedin.|{{0}}, {theirs} için {amount} ceza yedi.");
        }

        /// <summary>Ceza bildirimini okuyana göre yazar.</summary>
        public static string PenaltyText(string message, bool mine, string name)
        {
            var both = message.Split('|');
            return mine || both.Length < 2 ? both[0] : string.Format(both[1], name);
        }

        public Result Discard(int seat, int id) => Discard(seat, id, seat);

        public Result Discard(int seat, int id, int targetSeat)
        {
            if ((uint)seat >= 4 || (uint)targetSeat >= 4 || Phase == Phase.HandEnd) return Error(seat, "Şu anda taş atılamaz.");
            if (!Free && (seat != Turn || Phase != Phase.MustDiscard))
                return Error(seat, "Taş atma sırası sizde değil.");
            var p = players[seat];
            if (p.Find(id) < 0) return Error(seat, "Taş ıstakada yok.");
            var result = Success;
            bool myTurn = seat == Turn;
            bool returnedLeft = targetSeat != seat;
            if (!Free && returnedLeft && (targetSeat != (seat + 3) % 4 || taken?.Id != id || playedMeld))
                return Error(seat, "Yalnızca soldan aldığınız taşı işlem yapmadan geri koyabilirsiniz.");
            if (myTurn && !returnedLeft && taken.HasValue)
            {
                const string reason = "Soldan alınan taş aynı turda açılışta veya işlemede kullanılmalı.";
                if (!Free)
                {
                    if (!playedMeld)
                    {
                        var takenTile = taken.Value;
                        int leftSeat = (seat + 3) % 4;
                        Remove(p, takenTile.Id);
                        players[leftSeat].Discards.Add(takenTile);
                        returned = true;
                        Phase = Phase.MustDraw;
                        Emit(EventKind.Discard, seat, takenTile.Id, leftSeat);
                        return Error(seat, reason + " Taş sol yığına geri bırakıldı; ortadan taş çekin.");
                    }
                    return Error(seat, reason);
                }
                result = Warn(seat, reason);
            }
            if (!returnedLeft && OkeyToUse(p).HasValue)
                return Error(seat, "Masadan aldığın okeyi bu tur bir perde kullanmalısın.");
            int next = (seat + 1) % 4;
            var tile = new Tile(id);
            if (!Free && !returnedLeft && rules.Penalties && p.Count > 1)
            {
                if (tile.IsJoker(Okey))
                {
                    Charge(seat, 101, "Okey attığın", "okey attığı");
                }
                // Bitiş taşı cezasızdır; soldan alınıp kullanılmayan taşın cezası yukarıda yazıldı.
                // Yaygın kuralda masadaki her per, ev kuralında yalnızca sıradakinin perleri sayılır.
                else if (taken?.Id != id && table.Any(m => (!rules.HouseRules || m.Owner == next) &&
                    (m.Extend(tile, Okey) != null || m.SwapIndex(tile, Okey) >= 0)))
                {
                    Charge(seat, 101, "İşlek taş attığın", "işlek taş attığı");
                }
            }
            bool wasTaken = taken?.Id == id;
            Remove(p, id);
            players[targetSeat].Discards.Add(tile);
            Emit(EventKind.Discard, seat, id, targetSeat);
            if (returnedLeft)
            {
                if (!Free) returned = true;
                if (myTurn && wasTaken && targetSeat == (seat + 3) % 4 && Phase == Phase.MustDiscard)
                    Phase = Phase.MustDraw;
                if (p.Count == 0) End(seat, tile.IsJoker(Okey));
                else if (!Free && stack.Count == 0) End(null, false);
            }
            else if (myTurn)
            {
                taken = null;
                swappedOkey = null;
                misuseWarned = playedMeld = returned = false;
                if (p.Count == 0) End(seat, tile.IsJoker(Okey));
                else
                {
                    Turn = next;
                    Phase = Phase.MustDraw;
                    // Deste boşken son oyuncu taşını attığı anda el derhâl biter; sıradaki bot/oyuncu atılan taşı alamaz.
                    if (stack.Count == 0) End(null, false);
                }
                fromHand = false;
            }
            else if (p.Count == 0)
            {
                End(seat, tile.IsJoker(Okey));
            }
            return result;
        }

        // Sıradaki oyuncu solundaki son atığı alıp hemen bir perde kullanabilir mi?
        private bool CanUseDiscard(int seat)
        {
            var pile = players[(seat + 3) % 4].Discards;
            if (pile.Count == 0) return false;
            var p = players[seat];
            var top = pile[pile.Count - 1];
            var hand = p.Rack.Where(t => t.HasValue).Select(t => t.Value).Append(top).ToArray();
            if (p.Opening != Opening.None &&
                table.Any(m => m.Extend(top, Okey) != null || m.SwapIndex(top, Okey) >= 0)) return true;
            if (p.Opening != Opening.Pairs &&
                HandPlanner.PlanHand(hand, Okey, top.Id, true).Points >= (p.Opening == Opening.None ? OpenThreshold(seat) : 1)) return true;
            if (p.Opening == Opening.Normal) return false;
            var pairs = HandPlanner.BestPairs(hand, Okey, top.Id);
            int need = p.Opening == Opening.None ? 5 : 1;
            return pairs.Length >= need && pairs[0].Contains(top.Id) && need * 2 < hand.Length;
        }

        /// <summary>
        /// Süresi dolan oyuncunun yerine en zararsız hamleyi yapar ve hiç ceza yazmaz: soldan alınıp kullanılmayan
        /// taş yerine döner, ortadan çekilir, masadan alınan okey bir pere konur ve botun seçeceği taş atılır.
        /// </summary>
        public bool PlayTimeout(int seat)
        {
            if (seat != Turn || Phase == Phase.HandEnd) return false;
            automatic = true;
            try
            {
                var p = players[seat];
                if (p.Held.HasValue) Drop(seat);
                if (!Free && Phase == Phase.MustDiscard && taken is { } tile)
                {
                    int left = (seat + 3) % 4;
                    Remove(p, tile.Id);
                    players[left].Discards.Add(tile);
                    returned = true;
                    Phase = Phase.MustDraw;
                    Emit(EventKind.Discard, seat, tile.Id, left);
                }
                if (Phase == Phase.MustDraw)
                {
                    DrawFromStack(seat);
                    if (Phase != Phase.MustDiscard) return true;
                }
                if (OkeyToUse(p) is { } okey)
                {
                    int meld = table.FindIndex(m => m.Extend(okey, Okey) != null);
                    if (meld >= 0) AddToMeld(seat, meld, okey.Id);
                    else OpenMelds(seat, new[] { new[] { okey.Id, p.Rack.First(t => t.HasValue && !t.Value.IsJoker(Okey)).Value.Id } });
                }
                return Discard(seat, new BotPlayer().ChooseDiscard(View(seat)).Id).Ok;
            }
            finally
            {
                automatic = false;
            }
        }

        private void End(int? winner, bool lastOkey)
        {
            Phase = Phase.HandEnd;
            Finisher = winner;
            bool pairWinner = winner.HasValue && players[winner.Value].Opening == Opening.Pairs;
            bool doubled = winner.HasValue && !rules.HouseRules && (lastOkey || fromHand);
            for (int s = 0; s < 4; s++)
            {
                var p = players[s];
                p.Score = Scoring.Score(p.Rack.Where(t => t.HasValue).Select(t => t.Value),
                    Okey, p.Opening, p.Penalties, s == winner, lastOkey, fromHand, pairWinner, doubled);
            }
            Emit(EventKind.HandEnd, winner ?? -1);
        }

        public void ArrangeBotRackAtEnd(int seat)
        {
            if (Phase != Phase.HandEnd || (uint)seat >= 4) return;
            var p = players[seat];
            var v = View(seat);
            if (!v.Hand.Any()) return;
            var layout = p.Opening == Opening.Pairs ? RackLayout.Pairs(v) : RackLayout.BestMelds(v);
            for (int i = 0; i < layout.Length && i < p.Rack.Length; i++)
                p.Rack[i] = layout[i] == -1 ? (Tile?)null : new Tile(layout[i]);
        }

        public Result ConfirmEnd(int seat)
        {
            if ((uint)seat >= 4 || Phase != Phase.HandEnd || players[seat].Confirmed)
                return Error(seat, "El sonu onaylanamaz.");
            players[seat].Confirmed = true;
            Emit(EventKind.Confirm, seat);
            if (players.All(p => p.Confirmed))
            {
                var handRow = new int[4];
                for (int s = 0; s < 4; s++)
                {
                    handRow[s] = players[s].Score.Value;
                    totals[s] += handRow[s];
                }
                handHistory.Add(handRow);
                Finalized = true;
                if (MatchOver)
                {
                    lastSettlement = StakeLedger.Settle(rules.Stake, totals, rules.Teams,
                        new[] { TeamTotal(0), TeamTotal(1), TeamTotal(2), TeamTotal(3) });
                    for (int s = 0; s < 4; s++) wallets[s] += lastSettlement.Payouts[s];
                }
                Emit(EventKind.Finalized, -1);
            }
            return Success;
        }
    }
}
