using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Cards;

namespace Okey.Game
{
    // Kart ve zar masalarının istemciye giden özeti. Rakiplerin elinden yalnızca kart sayısı gider.
    [Serializable]
    public class ParlorInfo
    {
        public int game, stage, phase, turnSeat = -1, handNumber, handsTotal, dealer, variant;
        public float timeLeft = -1f;
        public string message = "";
        // Eller
        public int[] hand = new int[0], handCounts = new int[0], legal = new int[0];
        // Levha (Batak, King): koltuk başına kart (-1 boş)
        public int[] trick = new int[0], lastTrick = new int[0];
        public int trickLeader = -1, trickWinner = -1, ledSuit = -1;
        public bool trickComplete;
        // Batak / King
        public int trump = -1, contract = -1, highBid, bidder = -1, minBid, maxBid, chooser = -1, chooseMask;
        public int[] bids = new int[0], tricks = new int[0], kitty = new int[0], cezaLeft = new int[0], kozLeft = new int[0], timesPlayed = new int[0];
        public bool teams, trumpBroken;
        // Puanlar ve maç
        public int[] scores = new int[0], lastScores = new int[0], penalties = new int[0], lastPenalties = new int[0], winners = new int[0];
        public bool[] eliminated = new bool[0];
        public int winner = -1, handWinner = -1;
        // Pis Yedili / Konken
        public int top = -1, activeSuit = -1, pendingDraw, direction = 1, stock, drawnCard = -1, discardTop = -1;
        public bool hasDrawn;
        public int[] discard = new int[0];
        public int[] meldCards = new int[0], meldStarts = new int[0], meldOwners = new int[0];
        public bool[] meldRuns = new bool[0], opened = new bool[0];
        // Zar ve tavla
        public int[] dice = new int[0], rolls = new int[0], points = new int[0], bar = new int[0], off = new int[0], moves = new int[0];
        public int rollSeq, roller = -1;
        public int[] pips = new int[0];
        public bool mars;
        // Satranç: 64 kare (artı beyaz, eksi siyah), beyazın koltuğu, kalan süreler
        public int[] board = new int[0];
        public int white, lastFrom = -1, lastTo = -1, plies, offer = -1, checkAt = -1;
        public float[] clocks = new float[0];
        public string ending = "";
        // Dart: tahtadaki oklar (x, y yüzde bir mm; dilim; kat). Bilardo: toplar (PoolTable.Pack) ve son vuruş.
        public int[] darts = new int[0], legs = new int[0], average = new int[0], best = new int[0];
        public int throwSeq, visitStart, legsToWin, starter, level;
        public bool busted, legWon;
        public int[] balls = new int[0], groups = new int[0], shot = new int[0];
        public int shotSeq, aim;
        public bool inHand, breaking, lining;
        public string foul = "";
        // Tombala: çekilen taşlar, bütün kartlar (koltuk * 27) ve kapatılanlar, ödülleri alanlar
        public int[] drawn = new int[0], card = new int[0], marks = new int[0], prizes = new int[0];
        public int muted;
        // Kızma Birader: koltuk koltuk piyonların yeri (-2 boş koltuk). Blöf: söylenen sayı ve açılan kartlar
        public int[] pawns = new int[0], shown = new int[0];
        public int rank, lastRank, lastSeat = -1, lastCount, caller = -1, emptied = -1;
        public bool honest;
        // Bilek güreşi: bileğin eğimi (artı 0 numaralı koltuk), güçler ve art arda isabetler
        public float lean;
        public float[] power = new float[0];
        public int[] streaks = new int[0];
        // Amiral Battı: kendi gemilerim, rakip denizin açık yüzü ve batan gemileri (batmamışsa -1)
        public int[] fleet = new int[0], enemy = new int[0], wrecks = new int[0];
        public bool[] ready = new bool[0];
        // Masa bahsi
        public int pot, stake;
        public int[] wallet = new int[0], net = new int[0];
    }

    // Sunucudaki kart masası: Batak, King, Pis Yedili ya da Konken. Zamanlama, botlar ve masa bahsi burada.
    internal sealed partial class ParlorHost
    {
        public const float BotDelayMin = .8f, BotDelayMax = 1.6f, TrickShow = 1.5f, HandPause = 8f;
        public const int BotBank = 1_000_000;
        public const int MinStake = 100, MaxStake = 100000; // kart ve zar masalarının para sınırı
        // İstemcide ses ve söz için olay kodları (CardEventKind + 1).
        public static int Cue(CardEventKind k) => (int)k + 1;

        readonly RoomRules rules;
        readonly Random random;
        readonly Difficulty difficulty;
        readonly Chair[] seats;
        readonly Func<int, bool> human;
        readonly Action<int, string> notify;
        readonly Action<int, int, string> cue;
        readonly int n;
        readonly int[] wallet, net;
        int pot;
        bool settled;

        BatakGame batak;
        KingGame king;
        PisYediliGame pis;
        KonkenGame konken;

        float botAt, trickAt, handAt, turnStarted;
        int trackedActor = -2;

        public ParlorHost(RoomRules rules, Random random, Difficulty difficulty, Chair[] seats, Func<int, bool> human,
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
            wallet = new int[n];
            net = new int[n];
        }

        bool Present(int s) => s >= 0 && s < n && seats[s].name != null;
        bool IsBot(int s) => Present(s) && !human(s);
        public int Wallet(int s) => (uint)s < n ? wallet[s] : 0;
        bool IsDice => RoomRules.IsDiceGame(rules.Game);
        bool IsBoard => RoomRules.IsBoardGame(rules.Game);

        public void Start(int[] brought, float now)
        {
            for (int s = 0; s < n; s++) wallet[s] = !Present(s) ? 0 : human(s) ? Math.Max(0, brought[s]) : BotBank;
            NewMatch(now);
        }

        void NewMatch(float now)
        {
            settled = false;
            pot = 0;
            Array.Clear(net, 0, n);
            if (rules.Stake > 0)
                for (int s = 0; s < n; s++)
                {
                    if (!Present(s)) continue;
                    int pay = Math.Min(wallet[s], rules.Stake);
                    if (pay < rules.Stake && human(s)) notify(s, "Cüzdanın masa bahsine yetmedi; Ayarlar'dan fiş ekleyebilirsin.");
                    wallet[s] -= pay;
                    net[s] -= pay;
                    pot += pay;
                }
            batak = null; king = null; pis = null; konken = null; dart = null; pool = null;
            switch (rules.Game)
            {
                case RoomRules.Batak: batak = new BatakGame(random, (BatakVariant)rules.BatakVariant, rules.BatakHands); break;
                case RoomRules.King: king = new KingGame(random); break;
                case RoomRules.PisYedili: pis = new PisYediliGame(random, n, null, !rules.HouseRules); break;
                case RoomRules.Konken: konken = new KonkenGame(random, n); break;
                case RoomRules.Satranc: StartBoard(now); break;
                case RoomRules.Dart: case RoomRules.Bilardo: StartSport(now); break;
                case RoomRules.Tombala: case RoomRules.KizmaBirader: case RoomRules.Blof: case RoomRules.BilekGuresi: case RoomRules.AmiralBatti: StartParty(now); break;
                default: StartDice(now); break;
            }
            botAt = now + 2f;
            trickAt = handAt = 0;
            trackedActor = -2;
            Drain();
        }

        // Şu an hamle bekleyen koltuk.
        public int Turn
        {
            get
            {
                if (batak != null)
                {
                    if (batak.Stage is BatakStage.Burying or BatakStage.ChoosingTrump) return batak.Bidder;
                    return batak.Stage is BatakStage.Bidding or BatakStage.Playing ? batak.Turn : -1;
                }
                if (king != null)
                    return king.Stage == KingStage.Choosing ? king.Chooser : king.Stage == KingStage.Playing ? king.Turn : -1;
                if (pis != null) return pis.Stage == PisStage.Playing ? pis.Turn : -1;
                if (konken != null) return konken.Stage == KonkenStage.Playing ? konken.Turn : -1;
                return IsParty ? PartyTurn : IsSport ? SportTurn : boardGame != null ? boardGame.Turn : DiceTurn;
            }
        }

        bool HandOverNow => batak?.Stage == BatakStage.HandOver || king?.Stage == KingStage.HandOver ||
            pis?.Stage == PisStage.HandOver || konken?.Stage == KonkenStage.HandOver || DiceHandOver;
        public bool MatchOver => MatchOverNow;
        bool MatchOverNow => batak?.Stage == BatakStage.MatchOver || king?.Stage == KingStage.MatchOver ||
            pis?.Stage == PisStage.MatchOver || konken?.Stage == KonkenStage.MatchOver || boardGame?.Over == true || SportOver || PartyOver || DiceMatchOver;
        bool TrickComplete => batak != null ? batak.TrickComplete : king != null && king.TrickComplete;

        string LastError => batak?.LastError ?? king?.LastError ?? pis?.LastError ?? konken?.LastError ?? "Bu hamle yapılamaz.";

        public bool Handle(int s, Command cmd, float now)
        {
            if (cmd.kind == Intent.NewMatch)
            {
                if (!MatchOverNow) return false;
                NewMatch(now);
                return true;
            }
            if (IsDice) return HandleDice(s, cmd, now);
            if (IsBoard) return HandleBoard(s, cmd, now);
            if (IsSport) return HandleSport(s, cmd, now);
            if (IsParty) return HandleParty(s, cmd, now);
            bool ok = false;
            int[] ids = cmd.ids ?? new int[0];
            switch (cmd.kind)
            {
                case Intent.CardPlay:
                    if (batak != null) ok = batak.Play(s, cmd.value);
                    else if (king != null) ok = king.Play(s, cmd.value);
                    else if (pis != null) ok = pis.Play(s, cmd.value, cmd.sub);
                    break;
                case Intent.CardBid: if (batak != null) ok = batak.PlaceBid(s, cmd.value); break;
                case Intent.CardChoose:
                    if (batak != null) ok = batak.ChooseTrump(s, cmd.value);
                    else if (king != null) ok = king.Choose(s, (KingContract)cmd.value, cmd.sub);
                    break;
                case Intent.CardBury: if (batak != null) ok = batak.Bury(s, ids); break;
                case Intent.CardDraw:
                    if (pis != null) ok = pis.Draw(s);
                    else if (konken != null) ok = konken.DrawStock(s);
                    break;
                case Intent.CardPass: if (pis != null) ok = pis.Pass(s); break;
                case Intent.CardTakeDiscard: if (konken != null) ok = konken.TakeDiscard(s); break;
                case Intent.CardUndo: if (konken != null) ok = konken.UndoTakeDiscard(s); break;
                case Intent.CardOpen:
                    if (konken != null && cmd.groups != null) ok = konken.Open(s, cmd.groups.Where(g => g?.ids != null && g.ids.Length > 0).Select(g => g.ids).ToList());
                    break;
                case Intent.CardMeld: if (konken != null) ok = konken.Meld(s, ids); break;
                case Intent.CardLayOff: if (konken != null) ok = konken.LayOff(s, cmd.value, cmd.sub); break;
                case Intent.CardDiscard: if (konken != null) ok = konken.Discard(s, cmd.value); break;
                default: return false;
            }
            if (!ok) { notify(s, LastError); return false; }
            botAt = Math.Max(botAt, now + BotDelayMin);
            Drain();
            return true;
        }

        public bool Tick(float now)
        {
            if (IsDice) return TickDice(now);
            if (IsBoard) return TickBoard(now);
            if (IsSport) return TickSport(now);
            if (IsParty) return TickParty(now);
            bool changed = false;
            if (MatchOverNow)
            {
                if (!settled) { Settle(); changed = true; }
                return changed;
            }
            if (TrickComplete)
            {
                if (trickAt == 0) trickAt = now + TrickShow;
                else if (now >= trickAt)
                {
                    trickAt = 0;
                    if (batak != null) batak.CollectTrick(); else king.CollectTrick();
                    botAt = now + BotDelayMin;
                    Drain();
                    return true;
                }
                return false;
            }
            if (HandOverNow)
            {
                if (handAt == 0) handAt = now + HandPause;
                else if (now >= handAt)
                {
                    handAt = 0;
                    if (batak != null) batak.NextHand();
                    else if (king != null) king.NextHand();
                    else if (pis != null) pis.NextHand();
                    else konken?.NextHand();
                    botAt = now + 2.2f;
                    Drain();
                    return true;
                }
                return false;
            }
            int actor = Turn;
            if (actor != trackedActor) { trackedActor = actor; turnStarted = now; }
            if (actor < 0) return false;
            bool timedOut = human(actor) && rules.TurnSeconds > 0 && now - turnStarted > rules.TurnSeconds;
            if ((IsBot(actor) && now >= botAt) || timedOut)
            {
                var level = timedOut ? Difficulty.Easy : difficulty;
                if (batak != null)
                {
                    // Süresi dolan oyuncunun adına ihale artırılmaz; geçebiliyorsa pas denir.
                    if (!(timedOut && batak.Stage == BatakStage.Bidding && batak.CanPass && batak.PlaceBid(actor, 0)))
                        BatakBot.Act(batak, actor, level, random);
                }
                else if (king != null) KingBot.Act(king, actor, level, random);
                else if (pis != null) PisYediliBot.Act(pis, actor, level, random);
                else if (konken != null) KonkenBot.TakeTurn(konken, actor, level, random);
                botAt = now + BotDelayMin + (float)random.NextDouble() * (BotDelayMax - BotDelayMin);
                if (timedOut) { notify(actor, "Süren doldu, hamle senin yerine yapıldı."); turnStarted = now; }
                Drain();
                changed = true;
            }
            return changed;
        }

        public float TimeLeft(float now)
        {
            if (rules.TurnSeconds <= 0 || IsBoard || Turn < 0 || !human(Turn)) return -1f;
            return Math.Max(0f, rules.TurnSeconds - (now - turnStarted));
        }

        int[] Winners()
        {
            if (batak != null) return batak.Winners ?? new int[0];
            if (king != null) return king.Winners ?? new int[0];
            if (pis != null) return pis.Winner >= 0 ? new[] { pis.Winner } : new int[0];
            if (konken != null) return konken.Winner >= 0 ? new[] { konken.Winner } : new int[0];
            return IsParty ? PartyWinners() : IsSport ? SportWinners() : boardGame != null ? boardGame.Winners : DiceWinners();
        }

        void Settle()
        {
            settled = true;
            var w = Winners().Where(Present).ToArray();
            if (pot > 0 && w.Length > 0)
            {
                int share = pot / w.Length, rest = pot - share * w.Length;
                for (int i = 0; i < w.Length; i++)
                {
                    int got = share + (i == 0 ? rest : 0);
                    wallet[w[i]] += got;
                    net[w[i]] += got;
                }
            }
            pot = 0;
            string names = string.Join(", ", w.Select(s => seats[s].name));
            cue(w.Length > 0 ? w[0] : -1, Cue(CardEventKind.MatchOver), names);
        }

        void Drain()
        {
            IEnumerable<CardEvent> events = batak?.TakeEvents() ?? king?.TakeEvents() ?? pis?.TakeEvents() ?? konken?.TakeEvents() ?? Enumerable.Empty<CardEvent>();
            foreach (var e in events)
            {
                if (e.Kind == CardEventKind.MatchOver) continue; // Settle bildirir.
                cue(e.Seat, Cue(e.Kind), e.Message ?? Describe(e));
            }
        }

        static readonly string[] Suits = { "♠ Maça", "♥ Kupa", "♦ Karo", "♣ Sinek" };
        static readonly string[] Contracts = { "El Almaz", "Kupa Almaz", "Erkek Almaz", "Kız Almaz", "Rıfkı", "Son İki", "Koz" };

        // Olayın ekranda görünecek kısa Türkçe açıklaması.
        string Describe(CardEvent e)
        {
            string who = Present(e.Seat) ? seats[e.Seat].name : "";
            switch (e.Kind)
            {
                case CardEventKind.Trump: return (uint)e.Value < 4 ? "Koz " + Suits[e.Value] : "";
                case CardEventKind.SuitChosen: return (uint)e.Value < 4 ? "Renk " + Suits[e.Value] : "";
                case CardEventKind.Contract:
                    return (uint)e.Value < Contracts.Length ? Contracts[e.Value] + (king != null && e.Value == 6 && king.Trump >= 0 ? " " + Suits[king.Trump] : "") : "";
                case CardEventKind.Eliminated: return "Elendi";
                case CardEventKind.HandOver:
                    return e.Seat >= 0 && Present(e.Seat) ? $"{who} eli bitirdi"
                        : konken != null ? "Deste bitti: herkes elindekini ceza yazdı" : "El bitti";
                case CardEventKind.Reshuffled: return "Deste bitti, yerdeki kartlar yeniden karıldı";
                case CardEventKind.Bid: return e.Value.ToString();
                case CardEventKind.Drew: return e.Value.ToString();
                default: return e.Card >= 0 ? e.Card.ToString() : e.Value.ToString();
            }
        }

        public ParlorInfo View(int me, float now)
        {
            var info = new ParlorInfo
            {
                game = rules.Game, turnSeat = Turn, timeLeft = TimeLeft(now), pot = pot, stake = CareerRunner.FunNow ? 0 : rules.Stake, // evdeki eğlence masasında bahis yazılmaz
                wallet = (int[])wallet.Clone(), net = (int[])net.Clone(), winners = MatchOverNow ? Winners() : new int[0]
            };
            if (IsDice) { FillDice(info, me); return info; }
            if (IsBoard) { FillBoard(info, me); return info; }
            if (IsSport) { FillSport(info); return info; }
            if (IsParty) { FillParty(info, me); return info; }
            info.handCounts = new int[n];
            if (batak != null) FillBatak(info, me);
            else if (king != null) FillKing(info, me);
            else if (pis != null) FillPis(info, me);
            else if (konken != null) FillKonken(info, me);
            return info;
        }

        int[] TrickArray(IReadOnlyList<(int seat, int card)> trick)
        {
            var a = Enumerable.Repeat(-1, n).ToArray();
            if (trick != null) foreach (var (seat, card) in trick) if ((uint)seat < n) a[seat] = card;
            return a;
        }

        void FillBatak(ParlorInfo i, int me)
        {
            var g = batak;
            i.stage = (int)g.Stage; i.variant = (int)g.Variant; i.handNumber = g.HandNumber; i.handsTotal = g.HandsTotal; i.dealer = g.Dealer;
            i.hand = g.Hand(me).ToArray();
            for (int s = 0; s < n; s++) i.handCounts[s] = g.Hand(s).Count;
            i.legal = g.Stage == BatakStage.Playing && !g.TrickComplete ? g.LegalPlays(me).ToArray() : new int[0];
            i.trick = TrickArray(g.Trick); i.lastTrick = TrickArray(g.LastTrick);
            i.trickLeader = g.Leader; i.trickComplete = g.TrickComplete; i.trickWinner = g.TrickComplete ? g.TrickWinner : -1; i.ledSuit = g.LedSuit;
            i.trump = g.Trump; i.trumpBroken = g.TrumpBroken; i.highBid = g.HighBid; i.bidder = g.Bidder; i.minBid = g.MinBid; i.maxBid = g.MaxBid;
            i.bids = (int[])g.Bids.Clone(); i.tricks = (int[])g.TricksTaken.Clone(); i.scores = (int[])g.Scores.Clone();
            i.lastScores = (int[])(g.LastHandScores ?? new int[n]).Clone(); i.teams = g.Teams;
            i.kitty = g.Stage == BatakStage.Burying && g.Bidder == me ? g.Kitty.ToArray() : new int[0];
        }

        void FillKing(ParlorInfo i, int me)
        {
            var g = king;
            i.stage = (int)g.Stage; i.handNumber = g.HandNumber; i.handsTotal = 20; i.dealer = g.Dealer; i.chooser = g.Chooser;
            i.contract = g.Stage == KingStage.Choosing ? -1 : (int)g.Contract; i.trump = g.Trump;
            i.hand = g.Hand(me).ToArray();
            for (int s = 0; s < n; s++) i.handCounts[s] = g.Hand(s).Count;
            i.legal = g.Stage == KingStage.Playing && !g.TrickComplete ? g.LegalPlays(me).ToArray() : new int[0];
            i.trick = TrickArray(g.Trick); i.lastTrick = TrickArray(g.LastTrick);
            i.trickLeader = g.Leader; i.trickComplete = g.TrickComplete; i.trickWinner = g.TrickComplete ? g.TrickWinner : -1; i.ledSuit = g.LedSuit;
            i.tricks = (int[])g.TricksTaken.Clone(); i.scores = (int[])g.Scores.Clone(); i.lastScores = (int[])(g.HandPoints ?? new int[n]).Clone();
            i.cezaLeft = Enumerable.Range(0, n).Select(g.CezaLeft).ToArray();
            i.kozLeft = Enumerable.Range(0, n).Select(g.KozLeft).ToArray();
            i.timesPlayed = Enum.GetValues(typeof(KingContract)).Cast<KingContract>().Select(g.TimesPlayed).ToArray();
            if (g.Stage == KingStage.Choosing && g.Chooser == me)
                foreach (KingContract c in Enum.GetValues(typeof(KingContract)))
                    if (g.CanChoose(me, c)) i.chooseMask |= 1 << (int)c;
        }

        void FillPis(ParlorInfo i, int me)
        {
            var g = pis;
            i.stage = (int)g.Stage; i.handNumber = g.HandNumber;
            i.hand = g.Hand(me).ToArray();
            for (int s = 0; s < n; s++) i.handCounts[s] = g.Hand(s).Count;
            i.legal = g.Stage == PisStage.Playing && g.Turn == me ? g.LegalPlays(me).ToArray() : new int[0];
            i.top = g.Top; i.activeSuit = g.ActiveSuit; i.pendingDraw = g.PendingDraw; i.direction = g.Direction; i.stock = g.StockCount;
            i.hasDrawn = g.HasDrawn; i.drawnCard = g.Turn == me ? g.DrawnCard : -1;
            i.penalties = (int[])g.Penalties.Clone(); i.lastPenalties = (int[])(g.LastHandPenalty ?? new int[n]).Clone();
            i.eliminated = (bool[])g.Eliminated.Clone(); i.winner = g.Winner; i.handWinner = g.HandWinner;
        }

        void FillKonken(ParlorInfo i, int me)
        {
            var g = konken;
            i.stage = (int)g.Stage; i.phase = (int)g.Phase; i.handNumber = g.HandNumber;
            i.hand = g.Hand(me).ToArray();
            for (int s = 0; s < n; s++) i.handCounts[s] = g.Hand(s).Count;
            i.stock = g.StockCount; i.discardTop = g.DiscardTop; i.discard = g.DiscardPile.Skip(Math.Max(0, g.DiscardPile.Count - 6)).ToArray();
            i.opened = (bool[])g.Opened.Clone();
            var cards = new List<int>();
            var starts = new List<int>();
            foreach (var m in g.Melds) { starts.Add(cards.Count); cards.AddRange(m.Cards); }
            i.meldCards = cards.ToArray(); i.meldStarts = starts.ToArray();
            i.meldOwners = g.Melds.Select(m => m.Owner).ToArray(); i.meldRuns = g.Melds.Select(m => m.Run).ToArray();
            i.penalties = (int[])g.Penalties.Clone(); i.lastPenalties = (int[])(g.LastHandPenalty ?? new int[n]).Clone();
            i.eliminated = (bool[])g.Eliminated.Clone(); i.winner = g.Winner; i.handWinner = g.HandWinner;
        }
    }
}
