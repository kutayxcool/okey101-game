using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Casino;

namespace Okey.Game
{
    [Serializable]
    public class CasinoHandInfo
    {
        public int seat, bet, outcome, total;
        public int[] cards;
        public bool doubled, done, soft;
    }

    [Serializable]
    public class CasinoBetInfo
    {
        public int seat, kind, a, amount;
    }

    // Kumar masasının istemciye giden özeti. Rakiplerin kapalı kartları -1 gider.
    [Serializable]
    public class CasinoInfo
    {
        public int game, stage, round, limit, turnSeat = -1, turnHand = -1;
        public float timeLeft = -1f, stageTime;
        public int[] bank, net, pending, wallet, state;
        public bool[] ready;
        // Yirmibir
        public int[] dealer, insurance;
        public int dealerTotal;
        public CasinoHandInfo[] hands;
        public bool canDouble, canSplit, insuranceOpen;
        public bool[] insureDecided;
        // Poker
        public int[] hole, board, bets, committed, lastMove, places, scores, won;
        public int pot, button = -1, currentBet, toCall, minRaiseTo, maxRaiseTo, smallBlind, bigBlind, level, handNumber, winner = -1, buyIn, minBuyIn;
        public bool tournament, showdown;
        public int[] tells; // yalnız blöf okuyabilene: 1 rahat, -1 gergin
        // Rulet
        public int result = -1;
        public int[] history, lastWin;
        public CasinoBetInfo[] chips;
        public bool canRepeat;

        public const int Seated = 1, InHand = 2, Folded = 4, AllIn = 8, Out = 16;
        public bool Has(int seat, int flag) => state != null && (uint)seat < state.Length && (state[seat] & flag) != 0;
    }

    // Sunucudaki kumar masası: Yirmibir, Poker ya da Rulet. Zamanlama, botlar ve cüzdan burada.
    internal sealed class CasinoHost
    {
        public const float BjBetTime = 15f, BjInsureTime = 8f, BjTurnTime = 20f;
        public const float PokerTurnTime = 25f, RouletteBetTime = 20f, RouletteSpinTime = 8f, RoulettePause = 5f;
        public const int BotBank = 1_000_000;
        public const int CueDeal = 1, CueWin = 2, CueLose = 3, CueBlackjack = 4, CueBust = 5, CueSpin = 6, CueResult = 7,
            CuePokerMove = 8, CueShowdown = 9, CueAllIn = 10, CueNoMoreBets = 11, CueTournamentOver = 12, CueChips = 13,
            CueBjMove = 14, CueBetsOpen = 15;

        readonly RoomRules rules;
        readonly Random random;
        readonly Difficulty difficulty;
        readonly Chair[] seats;
        readonly Func<int, bool> human;
        readonly Action<int, string> notify;
        readonly Action<int, int, string> cue;
        readonly int n;
        readonly int[] outside, entry;
        readonly bool[] ready;
        readonly int[] tells; // botların yüzü, yeni kart açılınca silinir

        Blackjack bj;
        PokerGame poker;
        Roulette roulette;
        float deadline, botAt, pauseUntil, stageStarted;
        int lastPokerHand = -1;
        bool tournamentPaid;
        readonly HashSet<int> botsBet = new();

        public int Game => rules.Game;
        public bool Finished => poker != null && poker.Stage == PokerStage.Finished;

        public CasinoHost(RoomRules rules, Random random, Difficulty difficulty, Chair[] seats, Func<int, bool> human,
            Action<int, string> notify, Action<int, int, string> cue)
        {
            this.rules = rules;
            this.random = random;
            this.difficulty = difficulty;
            this.seats = seats;
            this.human = human;
            this.notify = notify;
            this.cue = cue;
            n = seats.Length;
            outside = new int[n];
            entry = new int[n];
            ready = new bool[n];
            tells = new int[n];
        }

        Difficulty BotLevel(int seat) => difficulty;
        bool IsBot(int s) => seats[s].name != null && !human(s);
        bool Present(int s) => seats[s].name != null;

        // Masaya otururken her oyuncunun getirdiği cüzdan. Botların kasası sınırsız sayılır.
        public void Start(int[] wallets, float now)
        {
            for (int s = 0; s < n; s++)
            {
                if (!Present(s)) continue;
                int w = human(s) ? Math.Max(0, wallets[s]) : BotBank;
                outside[s] = w;
            }
            switch (rules.Game)
            {
                case RoomRules.Blackjack:
                    bj = new Blackjack(random, rules.CasinoLimit);
                    for (int s = 0; s < n; s++) { bj.SetBank(s, outside[s]); outside[s] = 0; }
                    BeginBetting(now);
                    break;
                case RoomRules.Roulette:
                    roulette = new Roulette(random, rules.CasinoLimit);
                    for (int s = 0; s < n; s++) { roulette.SetBank(s, outside[s]); outside[s] = 0; }
                    BeginBetting(now);
                    break;
                default:
                    poker = new PokerGame(random, rules.PokerTournament, Math.Max(20, rules.CasinoLimit / 5));
                    StartPoker(now);
                    break;
            }
        }

        void StartPoker(float now)
        {
            tournamentPaid = false;
            for (int s = 0; s < n; s++)
            {
                if (!Present(s)) continue;
                int buy = poker.Tournament ? poker.BuyIn : Math.Min(outside[s], poker.BuyIn);
                if (outside[s] < (poker.Tournament ? poker.BuyIn : poker.MinBuyIn))
                {
                    if (human(s)) notify(s, $"Masaya oturmak için en az {Money(poker.Tournament ? poker.BuyIn : poker.MinBuyIn)} gerekli.{AddHint}");
                    continue;
                }
                outside[s] -= buy;
                entry[s] = buy;
                poker.Sit(s, buy);
            }
            pauseUntil = now + 2f;
        }

        static string AddHint => CareerMode.AtTable ? "" : " Ayarlar'dan fiş ekleyebilirsin.";
        // Kariyerde para birimi dolardır; masa yalnızca bu bilgisayarda açıktır.
        // Evde fasulyeyle oynanan masada para işareti yazılmaz.
        public static string Money(long v) => (!CareerMode.AtTable ? "₺" : CareerMode.State.Beans ? "" : "$") + v.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

        public int Wallet(int s)
        {
            if (bj != null) return bj.Bank(s);
            if (roulette != null) return roulette.Bank(s);
            if (poker == null) return outside[s];
            var p = poker.Seats[s];
            return outside[s] + (poker.Tournament ? 0 : p.Stack);
        }

        // Ekranda turu bekleyen koltuk (çay/sigara botları bunu kullanır).
        public int Turn => bj != null ? bj.TurnSeat : poker != null && poker.Betting ? poker.Turn : -1;

        void BeginBetting(float now)
        {
            cue(-1, CueBetsOpen, null);
            Array.Clear(ready, 0, n);
            botsBet.Clear();
            stageStarted = now;
            deadline = now + (bj != null ? BjBetTime : RouletteBetTime);
            botAt = now + 1.2f + (float)random.NextDouble();
        }

        float BotDelay => .8f + (float)random.NextDouble() * .9f;

        public bool Handle(int s, Command cmd, float now)
        {
            if ((uint)s >= n) return false;
            if (bj != null) return HandleBlackjack(s, cmd, now);
            if (roulette != null) return HandleRoulette(s, cmd, now);
            return HandlePoker(s, cmd, now);
        }

        bool HandleBlackjack(int s, Command cmd, float now)
        {
            switch (cmd.kind)
            {
                case Intent.CasinoBet:
                    if (!bj.PlaceBet(s, Math.Max(0, cmd.value))) { notify(s, $"Bahis {Money(bj.MinBet)} ile {Money(bj.MaxBet)} arasında olmalı ve fişin yetmeli."); return true; }
                    cue(s, CueChips, null);
                    return true;
                case Intent.CasinoReady:
                    if (bj.Stage != BjStage.Betting) return false;
                    ready[s] = true;
                    return true;
                case Intent.CasinoInsure:
                    return bj.Insure(s, cmd.value != 0);
                case Intent.CasinoMove:
                    if (bj.TurnSeat != s) return false;
                    bool ok = Move(s, (BlackjackBot.Move)cmd.value);
                    if (ok) AfterBjAction(now);
                    return ok;
            }
            return false;
        }

        bool Move(int s, BlackjackBot.Move m)
        {
            bool ok = m switch
            {
                BlackjackBot.Move.Hit => bj.Hit(s),
                BlackjackBot.Move.Double => bj.Double(s),
                BlackjackBot.Move.Split => bj.Split(s),
                _ => bj.Stand(s)
            };
            if (ok) cue(s, CueBjMove, m switch
            {
                BlackjackBot.Move.Hit => "Kart", BlackjackBot.Move.Double => "Katla", BlackjackBot.Move.Split => "Böl", _ => "Dur"
            });
            return ok;
        }

        void AfterBjAction(float now)
        {
            botAt = now + BotDelay;
            if (bj.Stage == BjStage.Playing) deadline = now + BjTurnTime;
            if (bj.Stage == BjStage.Settled) OnBjSettled(now);
        }

        void OnBjSettled(float now)
        {
            // Krupiyenin açtığı her kart için istemcide kısa bir animasyon oynar; sonuçları bekletip yeni tura geç.
            pauseUntil = now + 3.5f + .75f * Math.Max(0, bj.Dealer.Count - 2);
            for (int s = 0; s < n; s++)
            {
                if (!bj.InRound(s)) continue;
                var hs = bj.Hands(s);
                int code = hs.Any(h => h.Outcome == BjOutcome.Blackjack) ? CueBlackjack
                    : bj.LastNet(s) > 0 ? CueWin : hs.All(h => h.Outcome == BjOutcome.Bust) ? CueBust : bj.LastNet(s) < 0 ? CueLose : 0;
                if (code != 0) cue(s, code, bj.LastNet(s) == 0 ? "Berabere" : (bj.LastNet(s) > 0 ? "+" : "−") + Money(Math.Abs(bj.LastNet(s))));
            }
        }

        bool HandleRoulette(int s, Command cmd, float now)
        {
            switch (cmd.kind)
            {
                case Intent.RouletteBet:
                {
                    if (cmd.ids == null || cmd.ids.Length < 3) return false;
                    var bet = new RouletteBet((RouletteBetKind)cmd.ids[0], cmd.ids[1], cmd.ids[2]);
                    if (!roulette.Place(s, bet)) { notify(s, roulette.Stage != RouletteStage.Betting ? "Bahisler kapandı." : "Bu bahis için fişin yetmiyor ya da masa limiti aşıldı."); return true; }
                    cue(s, CueChips, null);
                    return true;
                }
                case Intent.RouletteClear: return roulette.Clear(s);
                case Intent.RouletteRepeat:
                    if (!roulette.Repeat(s)) notify(s, "Tekrarlanacak bahis yok ya da fişin yetmiyor.");
                    return true;
                case Intent.CasinoReady:
                    if (roulette.Stage != RouletteStage.Betting) return false;
                    ready[s] = true;
                    return true;
            }
            return false;
        }

        bool HandlePoker(int s, Command cmd, float now)
        {
            switch (cmd.kind)
            {
                case Intent.CasinoMove:
                {
                    if (!poker.Betting || poker.Turn != s) return false;
                    var move = (PokerMove)Math.Max(0, Math.Min(4, cmd.value));
                    if (!poker.Act(s, move, cmd.sub)) { notify(s, "Bu hamle şu an yapılamaz."); return true; }
                    AfterPokerAction(s, move, now);
                    return true;
                }
                case Intent.CasinoRebuy:
                {
                    if (poker.Tournament || poker.Betting) { notify(s, "Fiş yalnızca eller arasında alınır."); return true; }
                    var p = poker.Seats[s];
                    int want = Math.Min(outside[s], poker.BuyIn - p.Stack);
                    if (want <= 0) { notify(s, "Cüzdanında fiş kalmadı." + AddHint); return true; }
                    outside[s] -= want;
                    if (p.Seated) poker.AddChips(s, want);
                    else poker.Sit(s, want);
                    cue(s, CueChips, null);
                    return true;
                }
                case Intent.NewMatch:
                    if (!Finished) return false;
                    poker = new PokerGame(random, true, poker.BaseBigBlind);
                    StartPoker(now);
                    return true;
            }
            return false;
        }

        void AfterPokerAction(int s, PokerMove move, float now)
        {
            cue(s, move == PokerMove.AllIn ? CueAllIn : CuePokerMove, PokerGame.MoveText(move));
            botAt = now + BotDelay;
            deadline = now + PokerTurnTime;
            if (poker.Stage is PokerStage.HandOver or PokerStage.Finished) OnPokerHandOver(now);
        }

        void OnPokerHandOver(float now)
        {
            pauseUntil = now + (poker.Showdown ? 6.5f : 3f) + (poker.Showdown ? 1.2f * Math.Max(0, 5 - PreShowdownBoard) : 0);
            foreach (var w in poker.Results.Where(w => w.Amount > 0))
                cue(w.Seat, poker.Showdown ? CueShowdown : CueWin,
                    (w.Score >= 0 ? PokerHand.Name(w.Score) + " · " : "") + "+" + Money(w.Amount));
            if (poker.Stage == PokerStage.Finished) PayTournament();
        }

        int PreShowdownBoard;

        void PayTournament()
        {
            if (tournamentPaid || !poker.Tournament) return;
            tournamentPaid = true;
            int players = poker.Seats.Count(p => p.Place > 0);
            long pool = entry.Sum(x => (long)x);
            int first = players >= 4 ? (int)(pool * 65 / 100) : (int)pool;
            int second = players >= 4 ? (int)(pool - first) : 0;
            for (int s = 0; s < n; s++)
            {
                int place = poker.Seats[s].Place;
                int prize = place == 1 ? first : place == 2 ? second : 0;
                outside[s] += prize;
                if (prize > 0) cue(s, CueTournamentOver, $"{place}. oldu · +{Money(prize)}");
            }
        }

        // Saniyede birkaç kez çağrılır; durum değiştiyse true döner.
        public bool Tick(float now)
        {
            if (bj != null) return TickBlackjack(now);
            if (roulette != null) return TickRoulette(now);
            return TickPoker(now);
        }

        bool AllHumansReady(Func<int, bool> done)
        {
            bool any = false;
            for (int s = 0; s < n; s++)
            {
                if (!Present(s) || !human(s)) continue;
                any = true;
                if (!done(s)) return false;
            }
            return any;
        }

        bool TickBlackjack(float now)
        {
            switch (bj.Stage)
            {
                case BjStage.Betting:
                {
                    bool changed = BotBets(now, s =>
                    {
                        bj.PlaceBet(s, BlackjackBot.ChooseBet(bj, s, random, BotLevel(s)));
                        cue(s, CueChips, null);
                    });
                    bool allIn = AllHumansReady(s => ready[s] || bj.Bank(s) + bj.PendingBet(s) < bj.MinBet);
                    if ((now >= deadline || allIn) && botsBet.Count >= BotCount())
                    {
                        if (!bj.AnyBet) { deadline = now + BjBetTime; return changed; }
                        bj.ClearTable();
                        bj.Deal();
                        cue(-1, CueDeal, null);
                        deadline = now + (bj.Stage == BjStage.Insurance ? BjInsureTime : BjTurnTime);
                        botAt = now + 1.6f;
                        if (bj.Stage == BjStage.Settled) OnBjSettled(now);
                        return true;
                    }
                    return changed;
                }
                case BjStage.Insurance:
                {
                    if (now < botAt) return false;
                    bool changed = false;
                    for (int s = 0; s < n; s++)
                        if (!bj.InsuranceDecided(s) && (IsBot(s) || now >= deadline))
                            changed |= bj.Insure(s, IsBot(s) && BlackjackBot.TakeInsurance(BotLevel(s), random));
                    if (bj.Stage == BjStage.Playing) deadline = now + BjTurnTime;
                    if (bj.Stage == BjStage.Settled) OnBjSettled(now);
                    return changed;
                }
                case BjStage.Playing:
                {
                    int s = bj.TurnSeat;
                    if (s < 0) return false;
                    if (IsBot(s))
                    {
                        if (now < botAt) return false;
                        Move(s, BlackjackBot.Choose(bj, s, random, BotLevel(s)));
                        AfterBjAction(now);
                        return true;
                    }
                    if (now < deadline) return false;
                    bj.Stand(s);
                    notify(s, "Süre doldu; durdun.");
                    AfterBjAction(now);
                    return true;
                }
                case BjStage.Settled:
                    if (now < pauseUntil) return false;
                    bj.NewRound();
                    BeginBetting(now);
                    return true;
            }
            return false;
        }

        int BotCount() => Enumerable.Range(0, n).Count(IsBot);

        // Bahis aşamasında botlar teker teker bahis koyar.
        bool BotBets(float now, Action<int> place)
        {
            if (now < botAt) return false;
            for (int s = 0; s < n; s++)
            {
                if (!IsBot(s) || botsBet.Contains(s)) continue;
                botsBet.Add(s);
                place(s);
                botAt = now + .5f + (float)random.NextDouble() * .8f;
                return true;
            }
            return false;
        }

        bool TickRoulette(float now)
        {
            switch (roulette.Stage)
            {
                case RouletteStage.Betting:
                {
                    bool changed = BotBets(now, s =>
                    {
                        foreach (var b in RouletteBot.Choose(roulette, s, random, BotLevel(s))) roulette.Place(s, b);
                        cue(s, CueChips, null);
                    });
                    bool allReady = AllHumansReady(s => ready[s]);
                    if ((now >= deadline || allReady) && botsBet.Count >= BotCount())
                    {
                        roulette.Spin();
                        stageStarted = now;
                        pauseUntil = now + RouletteSpinTime;
                        cue(-1, CueNoMoreBets, "Bahisler kapandı");
                        return true;
                    }
                    return changed;
                }
                case RouletteStage.Spinning:
                    if (now < pauseUntil) return false;
                    roulette.Settle();
                    pauseUntil = now + RoulettePause;
                    cue(-1, CueResult, $"{roulette.Result} {Roulette.ColorName(roulette.Result)}");
                    for (int s = 0; s < n; s++)
                        if (roulette.LastWin(s) > 0) cue(s, CueWin, "+" + Money(roulette.LastWin(s)));
                    return true;
                case RouletteStage.Result:
                    if (now < pauseUntil) return false;
                    roulette.NewRound();
                    BeginBetting(now);
                    return true;
            }
            return false;
        }

        bool TickPoker(float now)
        {
            if (poker.Stage == PokerStage.Finished) return false;
            if (!poker.Betting)
            {
                if (now < pauseUntil) return false;
                // Nakit masada fişi biten botlar yeniden alır.
                if (!poker.Tournament)
                    for (int s = 0; s < n; s++)
                        if (IsBot(s) && poker.Seats[s].Seated && poker.Seats[s].Stack < poker.BigBlind)
                            poker.AddChips(s, poker.BuyIn - poker.Seats[s].Stack);
                if (!poker.StartHand())
                {
                    if (poker.Stage == PokerStage.Finished) { OnPokerHandOver(now); return true; }
                    pauseUntil = now + 2f;
                    return false;
                }
                cue(-1, CueDeal, null);
                Array.Clear(tells, 0, n);
                deadline = now + PokerTurnTime;
                botAt = now + 1.8f;
                PreShowdownBoard = 0;
                if (!poker.Betting) { PreShowdownBoard = 0; OnPokerHandOver(now); }
                return true;
            }
            PreShowdownBoard = poker.Board.Count;
            int t = poker.Turn;
            if (t < 0) return false;
            if (IsBot(t) || !Present(t))
            {
                if (now < botAt) return false;
                var (m, to) = PokerBot.Choose(poker, t, random, BotLevel(t));
                if (!poker.Act(t, m, to)) poker.Act(t, poker.CanCheck(t) ? PokerMove.Check : PokerMove.Fold);
                // Blöf okuyan oyuncuya yüz ifadesi: her hamlede değil, ara sıra.
                if (rules.Tells && IsBot(t) && m != PokerMove.Fold && poker.Betting) tells[t] = random.Next(100) < 55 ? PokerBot.Tell(poker, t, random) : 0;
                AfterPokerAction(t, m, now);
                return true;
            }
            if (now < deadline) return false;
            var auto = poker.CanCheck(t) ? PokerMove.Check : PokerMove.Fold;
            poker.Act(t, auto);
            notify(t, "Süre doldu; " + (auto == PokerMove.Check ? "kontrol edildi." : "pas geçildi."));
            AfterPokerAction(t, auto, now);
            return true;
        }

        public CasinoInfo View(int me, float now)
        {
            var v = new CasinoInfo
            {
                game = rules.Game, limit = rules.CasinoLimit,
                bank = new int[n], net = new int[n], pending = new int[n], wallet = new int[n], state = new int[n],
                ready = ready.ToArray()
            };
            for (int s = 0; s < n; s++) v.wallet[s] = Wallet(s);
            if (bj != null) FillBlackjack(v, me, now);
            else if (roulette != null) FillRoulette(v, now);
            else FillPoker(v, me, now);
            return v;
        }

        void FillBlackjack(CasinoInfo v, int me, float now)
        {
            v.stage = (int)bj.Stage;
            v.round = bj.Round;
            v.turnSeat = bj.TurnSeat;
            v.turnHand = bj.TurnSeat >= 0 ? bj.TurnHand : -1;
            v.timeLeft = bj.Stage == BjStage.Settled ? -1 : Math.Max(0, deadline - now);
            v.dealer = bj.Dealer.Select((c, i) => i == 1 && bj.HoleHidden ? -1 : c).ToArray();
            v.dealerTotal = bj.DealerTotal;
            v.insurance = new int[n];
            v.insureDecided = new bool[n];
            v.insuranceOpen = bj.Stage == BjStage.Insurance;
            var hands = new List<CasinoHandInfo>();
            for (int s = 0; s < n; s++)
            {
                v.bank[s] = bj.Bank(s);
                v.pending[s] = bj.PendingBet(s);
                v.net[s] = bj.LastNet(s);
                v.insurance[s] = bj.Insurance(s);
                v.insureDecided[s] = bj.InsuranceDecided(s);
                if (Present(s)) v.state[s] |= CasinoInfo.Seated;
                if (bj.InRound(s)) v.state[s] |= CasinoInfo.InHand;
                foreach (var h in bj.Hands(s))
                    hands.Add(new CasinoHandInfo
                    {
                        seat = s, bet = h.Bet, outcome = (int)h.Outcome, total = h.Total, soft = h.Soft,
                        cards = h.Cards.ToArray(), doubled = h.Doubled, done = h.Done
                    });
            }
            v.hands = hands.ToArray();
            v.canDouble = (uint)me < Blackjack.Seats && bj.CanDouble(me);
            v.canSplit = (uint)me < Blackjack.Seats && bj.CanSplit(me);
        }

        void FillRoulette(CasinoInfo v, float now)
        {
            v.stage = (int)roulette.Stage;
            v.round = roulette.Round;
            v.result = roulette.Stage == RouletteStage.Betting ? -1 : roulette.Result;
            v.timeLeft = roulette.Stage == RouletteStage.Betting ? Math.Max(0, deadline - now) : Math.Max(0, pauseUntil - now);
            v.stageTime = now - stageStarted;
            v.history = roulette.History.ToArray();
            v.lastWin = new int[n];
            var chips = new List<CasinoBetInfo>();
            for (int s = 0; s < n; s++)
            {
                v.bank[s] = roulette.Bank(s);
                v.net[s] = roulette.LastNet(s);
                v.lastWin[s] = roulette.LastWin(s);
                v.pending[s] = roulette.Staked(s);
                if (Present(s)) v.state[s] |= CasinoInfo.Seated;
                foreach (var b in roulette.Bets(s))
                    chips.Add(new CasinoBetInfo { seat = s, kind = (int)b.Kind, a = b.A, amount = b.Amount });
            }
            v.chips = chips.ToArray();
        }

        void FillPoker(CasinoInfo v, int me, float now)
        {
            v.stage = (int)poker.Stage;
            v.tournament = poker.Tournament;
            v.showdown = poker.Showdown;
            v.turnSeat = poker.Betting ? poker.Turn : -1;
            v.timeLeft = poker.Betting ? Math.Max(0, deadline - now) : -1;
            v.board = poker.Board.ToArray();
            v.pot = poker.Pot;
            v.button = poker.Button;
            v.currentBet = poker.CurrentBet;
            v.smallBlind = poker.SmallBlind;
            v.bigBlind = poker.BigBlind;
            v.level = poker.Level;
            v.handNumber = poker.HandNumber;
            v.winner = poker.Winner;
            v.buyIn = poker.BuyIn;
            v.minBuyIn = poker.MinBuyIn;
            v.hole = Enumerable.Repeat(-1, n * 2).ToArray();
            if (rules.Tells && (uint)me < n && human(me)) v.tells = tells.ToArray();
            v.bets = new int[n]; v.committed = new int[n]; v.lastMove = new int[n]; v.places = new int[n];
            v.scores = Enumerable.Repeat(-1, n).ToArray();
            v.won = new int[n];
            foreach (var w in poker.Results) { v.won[w.Seat] += w.Amount; v.scores[w.Seat] = w.Score; }
            bool reveal = poker.Showdown && poker.Stage is PokerStage.HandOver or PokerStage.Finished;
            for (int s = 0; s < n; s++)
            {
                var p = poker.Seats[s];
                v.bank[s] = p.Stack;
                v.bets[s] = p.Bet;
                v.committed[s] = p.Committed;
                v.lastMove[s] = p.LastMove.HasValue ? (int)p.LastMove.Value : -1;
                v.places[s] = p.Place;
                if (p.Seated) v.state[s] |= CasinoInfo.Seated;
                if (p.InHand) v.state[s] |= CasinoInfo.InHand;
                if (p.Folded) v.state[s] |= CasinoInfo.Folded;
                if (p.AllIn) v.state[s] |= CasinoInfo.AllIn;
                if (p.Out) v.state[s] |= CasinoInfo.Out;
                bool show = s == me || (reveal && p.Live);
                if (p.InHand && show) { v.hole[s * 2] = p.Hole[0]; v.hole[s * 2 + 1] = p.Hole[1]; }
                else if (p.InHand && !p.Folded) { v.hole[s * 2] = v.hole[s * 2 + 1] = -2; } // kapalı kart
            }
            if ((uint)me < n && poker.Betting && poker.Turn == me)
            {
                v.toCall = poker.ToCall(me);
                v.minRaiseTo = poker.MinRaiseTo(me);
                v.maxRaiseTo = poker.MaxRaiseTo(me);
            }
        }
    }
}
