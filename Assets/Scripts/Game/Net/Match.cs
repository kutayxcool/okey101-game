using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Pisti;
using Okey.Core.Casino;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Okey.Tests.Game")]

namespace Okey.Game
{
    internal interface IMatchOutput
    {
        float Now { get; }
        void Deliver(ulong id, Snapshot state);
        void Animate(GameEvent action);
        void Notify(ulong id, string message);
        void Log(string message);
        /// <summary>Aynı oyuncunun geride kalan eski bağlantısını keser.</summary>
        void Drop(ulong id) { }
    }

    // This object exists only on the server. Never serialize it.
    internal sealed partial class Match
    {
        readonly RuleMode mode;
        readonly RoomRules rules;
        readonly Random random;
        readonly BotPlayer bot;
        readonly Chair[] seats;
        internal void ShowAvatar(int seat, int avatar) { seats[seat].avatar = avatar; Publish(); } // hareket kaydı
        int N => seats.Length;
        readonly ulong?[] clients = new ulong?[RoomRules.MaxSeats];
        readonly float[] sipStart = new float[RoomRules.MaxSeats];
        internal const float MinimumSip = 1f, TeaReturn = .35f;
        // Tek çekiş DizzyPuff saniyeyi geçerse ya da yakın çekişler DizzyLoad'a ulaşırsa baş döner.
        internal const float RingLock = 1f, DizzyPuff = 4f, DizzyLoad = 7f, LoadDecay = .25f;
        readonly float[] sipUntil = new float[RoomRules.MaxSeats], nextSip = new float[RoomRules.MaxSeats];
        readonly PropState?[] pendingTea = new PropState?[RoomRules.MaxSeats];
        // Sigara: her çekiş en az MinimumSip sürer; halka ve dönüş sırasında yeni çekiş başlamaz.
        readonly float[] puffUntil = new float[RoomRules.MaxSeats], nextPuff = new float[RoomRules.MaxSeats], puffBegan = new float[RoomRules.MaxSeats];
        readonly float[] smokeLoad = new float[RoomRules.MaxSeats], loadAt = new float[RoomRules.MaxSeats];
        readonly PropState?[] pendingCig = new PropState?[RoomRules.MaxSeats];
        readonly float[] puffStart = new float[RoomRules.MaxSeats];
        readonly float[] lightEnd = new float[RoomRules.MaxSeats];
        readonly float[] clinkEnd = new float[RoomRules.MaxSeats];
        readonly float[] lastEmote = new float[RoomRules.MaxSeats];
        readonly float[] lastChat = new float[RoomRules.MaxSeats];
        readonly int[] pistiWallets = { StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet, StakeLedger.DefaultStartingWallet };
        bool pistiSettled;
        int trackedTurn = -1, trackedHand = -1;
        float turnDeadline, nextTimerBroadcast;
        readonly HashSet<int> flippedTiles = new();
        readonly HashSet<int> botFlipped = new();
        readonly IMatchOutput session;
        GameState game;
        PistiGame pisti;
        readonly bool easyBots;
        CasinoHost casino;
        readonly int[] brought = new int[RoomRules.MaxSeats];
        readonly Difficulty difficulty;
        float nextCasinoPublish;
        ParlorHost parlor;
        internal int[] DevFleet(int seat) => parlor?.DevFleet(seat);    // yalnız geliştirici testi kullanır
        DamaHost dama;
        // Duman testinde kart ve zar masalarındaki insanların hamlesini sunucu (bot mantığıyla) yapar.
        public static bool AutoplayHumans;
        public static bool AutoplayOkey; // hareket kaydı: Okey'de insan koltuğunu da bot oynar
        bool Started => game != null || pisti != null || casino != null || parlor != null || dama != null;
        bool IsPisti => rules.Game == RoomRules.Pisti;
        bool IsDama => rules.Game == RoomRules.Dama;
        // 2 kişilik piştide ve Türk Damasında oyuncular karşılıklı 0 ve 2 numaralı koltuklara oturur.
        bool SeatInPlay(int s) => s < N && ((!IsPisti || rules.PistiFour || s % 2 == 0) && (!IsDama || s % 2 == 0));
        int turns, radioChannel = -1, radioSeekSeq;
        float radioVolume = .45f, radioTime = -1f;
        BotAction pending;
        float next, restart, teaAt;
        int drinking = -1;
        float Delay => .8f + (float)random.NextDouble() * 1.2f;

        public Match(IMatchOutput session, RuleMode mode, Difficulty difficulty, Random random)
            : this(session, mode, difficulty, random, new RoomRules()) { }

        public Match(IMatchOutput session, RuleMode mode, Difficulty difficulty, Random random, RoomRules rules)
        {
            this.rules = new RoomRules
            {
                Rounds = rules.Rounds, Stake = rules.Stake, Teams = rules.Teams, Assisted = rules.Assisted,
                Doubling = rules.Doubling, Penalties = rules.Penalties, Map = rules.Map,
                TableSpot = rules.TableSpot, TurnSeconds = rules.TurnSeconds, HouseRules = rules.HouseRules,
                Game = rules.Game, PistiTarget = rules.PistiTarget, PistiFour = rules.PistiFour,
                CasinoLimit = rules.CasinoLimit, PokerTournament = rules.PokerTournament, Tells = rules.Tells,
                BatakVariant = rules.BatakVariant, BatakHands = rules.BatakHands, Skill = rules.Skill,
                DamaMaxCapture = rules.DamaMaxCapture, DamaOneVsOneDraw = rules.DamaOneVsOneDraw,
                DartPlayers = rules.DartPlayers, DartStart = rules.DartStart, DartLegs = rules.DartLegs, PoolVariant = rules.PoolVariant, KizmaPawns = rules.KizmaPawns,
                PartnerDoubling = rules.Teams && rules.Doubling && rules.PartnerDoubling
            };
            seats = Enumerable.Range(0, this.rules.SeatCount).Select(_ => new Chair()).ToArray();
            this.difficulty = difficulty;
            this.session = session;
            this.mode = mode;
            this.random = random;
            bot = new BotPlayer(difficulty);
            easyBots = difficulty == Difficulty.Easy;
        }

        ulong? hostClient;
        bool IsHostSeat(int s) => (uint)s < N && clients[s].HasValue && hostClient.HasValue && clients[s].Value == hostClient.Value;

        public int Seat(ulong id) => Array.IndexOf(clients, (ulong?)id);
        public const string CemalReplyTag = "cemal";
        float cemalSpokeAt = -100f;

        public bool Join(ulong id, string name, int avatar, int finishMove = 0, int look = 0, int wallet = StakeLedger.DefaultStartingWallet, string key = null)
        {
            if (Seat(id) >= 0) return true;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 18 || name.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase) ||
                name.Any(c => char.IsControl(c) || c == '<' || c == '>')) return false;
            int s = Array.FindIndex(seats, p => string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase));
            if (s < 0 && !Started) s = Enumerable.Range(0, N).Where(i => !clients[i].HasValue && SeatInPlay(i)).DefaultIfEmpty(-1).First();
            if (s < 0) return false;
            bool owner = !string.IsNullOrEmpty(key) && keys[s] == key;
            if (clients[s].HasValue)
            {
                // Sunucu eski kopuşu henüz fark etmemiş olabilir: aynı oyuncu yeni bağlantısıyla yerine oturur.
                if (!owner) return false;
                session.Drop(clients[s].Value);
            }
            else if (Away(s) && !owner) return false;
            EndWait(s);
            goodbye[s] = false;
            keys[s] = key;
            clients[s] = id;
            brought[s] = Math.Max(0, wallet);
            if (!hostClient.HasValue) hostClient = id;
            seats[s].bot = false;
            seats[s].name = name;
            seats[s].avatar = Avatars.Clamp(avatar);
            seats[s].finishMove = Math.Max(0, Math.Min(finishMove, 2));
            seats[s].look = Cosmetics.Sanitize(look);
            if (pending?.Seat == s) pending = null;
            if (drinking == s)
            {
                drinking = -1;
                SetProp(s, PropState.Rest);
            }
            session.Log($"OKEY connected {name} seat={s} humans={clients.Count(x => x.HasValue)}");
            Publish();
            return true;
        }

        public void Leave(ulong id)
        {
            int s = Seat(id);
            if (s < 0) return;
            clients[s] = null;
            if (!Started) seats[s] = new Chair();
            else
            {
                seats[s].selected = 0;
                SetProp(s, PropState.Rest);
                if (!Hold(s)) TakeOver(s);
            }
            Publish();
        }

        /// <summary>Kariyerde masanın müdavimi: insanın karşısındaki koltuğa adıyla oturur.</summary>
        internal Chair Guest;

        void SeatBots()
        {
            int host = Array.FindIndex(clients, c => c.HasValue), across = (Math.Max(0, host) + N / 2) % N;
            for (int s = 0; s < N; s++)
            {
                if (Human(s)) continue;
                if (!SeatInPlay(s)) { seats[s] = new Chair { discards = new int[0] }; continue; }
                if (Guest != null && s == across)
                {
                    seats[s] = new Chair { name = Guest.name, bot = true, avatar = Guest.avatar, look = Guest.look };
                    continue;
                }
                int avatar = Enumerable.Range(0, Avatars.Count).Where(a => a != Guest?.avatar && !seats.Any(c => c.name != null && c.avatar == a)).DefaultIfEmpty(s % Avatars.Count).First();
                seats[s] = new Chair { name = "Bot · " + Avatars.BotNames[avatar],
                    bot = true, avatar = avatar, look = Cosmetics.Random(new Random(avatar * 7919 + s)) }; // Ayrı kaynak: dağıtımın rastgele akışını değiştirmez.
            }
        }

        /// <summary>Kurucu yeni maçı başka bahisle açabilir. 0 gönderirse eski bahis kalır; bahissiz masa bahissiz kalır.</summary>
        void Restake(int stake)
        {
            if (stake > 0 && rules.Stake > 0) rules.Stake = Math.Max(ParlorHost.MinStake, Math.Min(ParlorHost.MaxStake, stake));
        }

        void Deal(bool newMatch = false)
        {
            if (rules.IsParlor)
            {
                if (parlor == null)
                {
                    SeatBots();
                    if (rules.Stake < ParlorHost.MinStake) rules.Stake = ParlorHost.MinStake; // her kart/zar masasında para limiti
                    parlor = new ParlorHost(rules, random, difficulty, seats, s => Human(s) && !AutoplayHumans,
                        (s, m) => { if ((uint)s < N && clients[s].HasValue) session.Notify(clients[s].Value, m); },
                        (s, code, m) => session.Animate(new GameEvent(EventKind.ParlorCue, s, null, code, m ?? "")));
                    parlor.Start(brought, session.Now);
                    for (int s = 0; s < N; s++) { SetProp(s, PropState.Rest); seats[s].wallet = Math.Max(0, parlor.Wallet(s) - tab[s]); }
                    teaAt = session.Now + 12;
                }
                Publish();
                return;
            }
            if (rules.IsCasino)
            {
                if (casino == null)
                {
                    SeatBots();
                    casino = new CasinoHost(rules, random, difficulty, seats, Human,
                        (s, m) => { if ((uint)s < N && clients[s].HasValue) session.Notify(clients[s].Value, m); },
                        (s, code, m) => session.Animate(new GameEvent(EventKind.CasinoCue, s, null, code, m ?? "")));
                    casino.Start(brought, session.Now);
                    for (int s = 0; s < N; s++) { SetProp(s, PropState.Rest); seats[s].wallet = Math.Max(0, casino.Wallet(s) - tab[s]); }
                    teaAt = session.Now + 12;
                }
                Publish();
                return;
            }
            if (IsDama)
            {
                if (dama == null)
                {
                    SeatBots();
                    dama = new DamaHost(rules, random, difficulty, seats, Human,
                        (s, m) => { if ((uint)s < N && clients[s].HasValue) session.Notify(clients[s].Value, m); },
                        (s, code, m) => session.Animate(new GameEvent(EventKind.DamaCue, s, null, code, m ?? "")));
                    dama.Start(brought, session.Now);
                }
                else
                {
                    dama.NewMatch(session.Now);
                }
                for (int s = 0; s < seats.Length; s++)
                {
                    seats[s].selected = 0;
                    seats[s].cig = 0;
                    seats[s].cigLit = true;
                    SetProp(s, PropState.Rest);
                    seats[s].sip = 0;
                    nextSip[s] = 0;
                    nextPuff[s] = smokeLoad[s] = 0;
                    pendingCig[s] = null;
                }
                turns = 0;
                drinking = -1;
                teaAt = session.Now + 12;
                trackedTurn = -1;
                trackedHand = -1;
                ResetTurnTimer();
                Publish();
                return;
            }
            if (IsPisti)
            {
                bool startingMatch = pisti == null || newMatch;
                if (pisti == null)
                {
                    SeatBots();
                    pisti = new PistiGame(random, rules.PistiFour, rules.PistiTarget);
                }
                else if (newMatch) pisti.NewMatch();
                else pisti.NewHand();

                if (startingMatch)
                {
                    pistiSettled = false;
                    for (int s = 0; s < 4; s++)
                    {
                        seats[s].matchRank = 0;
                        seats[s].matchPayout = 0;
                        seats[s].matchNet = 0;
                        if (SeatInPlay(s) && rules.Stake > 0) pistiWallets[s] -= rules.Stake;
                        seats[s].wallet = pistiWallets[s];
                    }
                }
            }
            else if (game == null)
            {
                SeatBots();
                game = new GameState(random, rules, mode);
            }
            else if (newMatch) game.NewMatch();
            else game.NewHand();
            for (int s = 0; s < seats.Length; s++)
            {
                seats[s].selected = 0;
                seats[s].flippedMask = 0;
                if (seats[s].bot) seats[s].finishMove = random.Next(3);
                seats[s].cig = 0;
                seats[s].cigLit = true;
                SetProp(s, PropState.Rest);
                seats[s].sip = 0;
                nextSip[s] = 0;
                nextPuff[s] = smokeLoad[s] = 0;
                pendingCig[s] = null;
            }
            flippedTiles.Clear();
            botFlipped.Clear();
            turns = 0;
            pending = null;
            drinking = -1;
            teaAt = session.Now + 12;
            next = session.Now + Delay + (IsPisti ? 3.5f : 2.4f); // karıştırma ve dağıtım gösterisi bitsin
            trackedTurn = -1;
            trackedHand = -1;
            ResetTurnTimer();
            Publish();
        }

        void ResetTurnTimer()
        {
            if (rules.TurnSeconds <= 0) { turnDeadline = 0f; return; }
            turnDeadline = session.Now + rules.TurnSeconds;
            nextTimerBroadcast = session.Now + 1f;
        }

        public static string SanitizeChat(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new System.Text.StringBuilder(Math.Min(raw.Length, 140));
            foreach (char ch in raw.Trim())
            {
                if (char.IsControl(ch) || ch == '<' || ch == '>') continue;
                sb.Append(ch);
                if (sb.Length >= 140) break;
            }
            return sb.ToString().Trim();
        }

        void HandleChat(int s, string raw)
        {
            if (session.Now - lastChat[s] < 0.6f) return;
            string clean = SanitizeChat(raw);
            if (clean.Length == 0) return;
            lastChat[s] = session.Now;
            session.Animate(new GameEvent(EventKind.Chat, s, null, -1, clean));
        }

        void ChangeSeat(int from, int to)
        {
            if (Started || (uint)from >= N || (uint)to >= N || from == to || !SeatInPlay(to) || clients[to].HasValue) return;
            clients[to] = clients[from];
            clients[from] = null;
            seats[to] = seats[from];
            seats[from] = new Chair();
            Publish();
        }

        public void Handle(int s, Command cmd)
        {
            if (s < 0 || cmd == null) return;
            if (cmd.kind == Intent.Chat) { HandleChat(s, cmd.text); return; }
            if (cmd.kind == Intent.StopWaiting) { if (IsHostSeat(s)) StopWaiting(); return; }
            if (!Started)
            {
                if (IsHostSeat(s) && cmd.kind == Intent.Start) Deal();
                else if (cmd.kind == Intent.ChangeSeat) ChangeSeat(s, cmd.value);
                return;
            }
            if (parlor != null)
            {
                switch (cmd.kind)
                {
                    case Intent.CardPlay: case Intent.CardBid: case Intent.CardChoose: case Intent.CardBury: case Intent.CardDraw:
                    case Intent.CardPass: case Intent.CardTakeDiscard: case Intent.CardUndo: case Intent.CardOpen: case Intent.CardMeld:
                    case Intent.CardLayOff: case Intent.CardDiscard: case Intent.DiceRoll: case Intent.DiceMove:
                    case Intent.BoardMove: case Intent.BoardResign: case Intent.BoardDraw:
                    case Intent.DartThrow: case Intent.PoolAim: case Intent.PoolPlace: case Intent.PoolShoot: case Intent.SportResign:
                    case Intent.PartyMark: case Intent.PartyClaim: case Intent.PartyMove: case Intent.PartyLay: case Intent.PartyPass:
                    case Intent.PartyCall: case Intent.PartyPush: case Intent.PartyPlace: case Intent.PartyShoot:
                        if (parlor.Handle(s, cmd, session.Now)) Publish();
                        return;
                    case Intent.NewMatch:
                        if (!IsHostSeat(s) || !parlor.MatchOver) return;
                        Restake(cmd.value);
                        if (parlor.Handle(s, cmd, session.Now)) Publish();
                        return;
                    case Intent.ServeTea: case Intent.Prop: case Intent.SmokeRing: case Intent.CemalReply: case Intent.Emote: case Intent.Treat:
                    case Intent.Reach: case Intent.Radio: case Intent.StubCigarette: case Intent.FlickCigarette:
                        break;
                    default: return;
                }
            }
            if (casino != null)
            {
                switch (cmd.kind)
                {
                    case Intent.CasinoBet: case Intent.CasinoReady: case Intent.CasinoInsure: case Intent.CasinoMove:
                    case Intent.RouletteBet: case Intent.RouletteClear: case Intent.RouletteRepeat: case Intent.CasinoRebuy:
                        if (casino.Handle(s, cmd, session.Now)) Publish();
                        return;
                    case Intent.NewMatch:
                        if (IsHostSeat(s) && casino.Handle(s, cmd, session.Now)) Publish();
                        return;
                    case Intent.ServeTea: case Intent.Prop: case Intent.SmokeRing: case Intent.CemalReply: case Intent.Emote: case Intent.Treat:
                    case Intent.Reach: case Intent.Radio: case Intent.StubCigarette: case Intent.FlickCigarette:
                        break;
                    default: return;
                }
            }
            if (dama != null)
            {
                switch (cmd.kind)
                {
                    case Intent.DamaMove:
                        if (dama.HandleMove(s, cmd.value, cmd.sub, session.Now)) turns++;
                        Publish();
                        return;
                    case Intent.NewHand:
                    case Intent.NewMatch:
                        if (!IsHostSeat(s) || !dama.Finished) return;
                        Restake(cmd.value);
                        Deal(true);
                        return;
                    case Intent.ServeTea: case Intent.Prop: case Intent.SmokeRing: case Intent.CemalReply: case Intent.Emote: case Intent.Treat:
                    case Intent.Reach: case Intent.Radio: case Intent.StubCigarette: case Intent.FlickCigarette:
                        break; // çay, sigara, tespih, radyo ve sözler damada da aynı
                    default: return;
                }
            }
            if (pisti != null)
            {
                switch (cmd.kind)
                {
                    case Intent.PlayCard:
                        pisti.Play(s, cmd.value);
                        Publish();
                        return;
                    case Intent.NewHand:
                        if (IsHostSeat(s) && pisti.Stage == PistiStage.HandEnd) Deal();
                        return;
                    case Intent.NewMatch:
                        if (!IsHostSeat(s) || pisti.Stage != PistiStage.MatchOver) return;
                        Restake(cmd.value);
                        Deal(true);
                        return;
                    case Intent.ServeTea: case Intent.Prop: case Intent.SmokeRing: case Intent.CemalReply: case Intent.Emote: case Intent.Treat:
                    case Intent.Reach: case Intent.Radio: case Intent.StubCigarette: case Intent.FlickCigarette:
                        break; // çay, sigara, tespih, radyo ve sözler piştide de aynı
                    default: return;
                }
            }
            var v = game?.View(s);
            int held = v?.Held?.Id ?? -1;
            int x = cmd.value;
            var c = seats[s];
            switch (cmd.kind)
            {
                case Intent.NewHand:
                    if (s == 0 && game.Finalized && !game.MatchOver) Deal();
                    return;
                case Intent.NewMatch:
                    if (s != 0 || !game.MatchOver) return;
                    Restake(cmd.value);
                    Deal(true);
                    return;
                case Intent.AutoArrange:
                    if (!rules.Assisted)
                    {
                        if (clients[s].HasValue) session.Notify(clients[s].Value, "Bu odada yardım kapalı.");
                        return;
                    }
                    if (v.Phase == Phase.HandEnd || (uint)x > 1) return;
                    if (v.Held.HasValue) game.Drop(s);
                    c.selected = 0;
                    var view = game.View(s);
                    game.ArrangeRack(s, x == 0 ? RackLayout.BestMelds(view) : RackLayout.Pairs(view));
                    break;
                case Intent.AutoOpen:
                {
                    if (v.Held.HasValue) game.Drop(s);
                    var openView = game.View(s);
                    var autoGroups = RackLayout.ArrangedGroups(openView, out string autoErr);
                    if (autoGroups == null)
                    {
                        if (clients[s].HasValue && !string.IsNullOrEmpty(autoErr))
                            session.Notify(clients[s].Value, autoErr);
                        Publish();
                        return;
                    }
                    if (game.OpenMelds(s, autoGroups).Ok) c.selected = 0;
                    break;
                }
                case Intent.AutoLayoff:
                {
                    if (v.Held.HasValue) game.Drop(s);
                    int laid = 0;
                    bool swapped = false;
                    for (int guard = 0; guard < 30; guard++)
                    {
                        var cur = game.View(s);
                        if (!RackLayout.TryFindAutoLayoff(cur, out int mIdx, out int tId, out bool isSwap)) break;
                        if (!game.AddToMeld(s, mIdx, tId, swap: isSwap).Ok) break;
                        laid++;
                        if (isSwap) swapped = true;
                    }
                    if (laid > 0)
                    {
                        c.selected = 0;
                        if (clients[s].HasValue)
                            session.Notify(clients[s].Value, swapped
                                ? (laid == 1 ? "Okey değiştirildi!" : $"Okey değiştirildi ve {laid - 1} taş işlendi.")
                                : $"{laid} taş otomatik işlendi.");
                    }
                    else if (clients[s].HasValue)
                    {
                        session.Notify(clients[s].Value, "Masaya işlenecek uygun taş yok.");
                    }
                    break;
                }
                case Intent.ServeTea:
                {
                    if (s != 0 || (uint)cmd.seat >= N) return;
                    int ts = cmd.seat;
                    seats[ts].sip = 0;
                    if (seats[ts].prop == PropState.TeaClink) seats[ts].prop = PropState.Rest;
                    else if (seats[ts].prop == PropState.TeaMouth) sipStart[ts] = session.Now;
                    int lineIdx = cmd.value >= 0 && cmd.value < Emotes.CemalLines.Length ? cmd.value : -1;
                    if (lineIdx >= 0) cemalSpokeAt = session.Now;
                    session.Animate(new GameEvent(EventKind.TeaServed, ts, null, lineIdx));
                    ServeTreat(ts);
                    break;
                }
                case Intent.Treat: OrderTreat(s, x, cmd.seat); break;
                case Intent.Prop:
                    if ((PropState)x == PropState.Treat)
                    {
                        if (c.prop != PropState.Rest || !Bite(s)) return;
                        break;
                    }
                    if (c.prop == PropState.TeaMouth && session.Now < sipUntil[s] &&
                        (PropState)x is PropState.TeaHand or PropState.Rest)
                    {
                        if (pendingTea[s] != PropState.Rest) pendingTea[s] = (PropState)x;
                        return;
                    }
                    if (c.prop == PropState.CigaretteMouth && session.Now < puffUntil[s] &&
                        (PropState)x is PropState.CigaretteHand or PropState.Rest)
                    {
                        if (pendingCig[s] != PropState.Rest) pendingCig[s] = (PropState)x;
                        return;
                    }
                    if (!SetProp(s, (PropState)x)) return;
                    break;
                case Intent.SmokeRing:
                    UpdateProps(s);
                    if (c.prop != PropState.CigaretteHand || !c.cigLit || c.cig >= Chair.CigEmpty ||
                        session.Now < nextPuff[s]) return;
                    nextPuff[s] = session.Now + RingLock;
                    c.cig = (byte)Math.Min(Chair.CigEmpty, c.cig + 3);
                    session.Animate(new GameEvent(EventKind.SmokeRing, s));
                    break;
                case Intent.ConfirmEnd: game.ConfirmEnd(s); break;
                case Intent.Pick:
                    if (game.Pick(s, x).Ok) c.selected = 0;
                    break;
                case Intent.Drop: game.Drop(s); break;
                case Intent.DrawStack:
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    Draw(s, false, pick: cmd.value != 1);
                    break;
                case Intent.TakeDiscard:
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    Draw(s, true, cmd.seat >= 0 ? cmd.seat : (s + 3) % 4, cmd.sub, pick: cmd.value != 1);
                    break;
                case Intent.Discard:
                {
                    int tileId = held >= 0 ? held : (cmd.ids != null && cmd.ids.Length == 1 ? cmd.ids[0] : -1);
                    int targetSeat = cmd.seat >= 0 ? cmd.seat : s;
                    if (game.Discard(s, tileId, targetSeat).Ok)
                    {
                        c.selected = 0;
                        if (mode == RuleMode.Strict && targetSeat != s && clients[s].HasValue)
                            session.Notify(clients[s].Value, "Taş sola geri kondu; şimdi ortadan çek.");
                    }
                    break;
                }
                case Intent.Meld:
                case Intent.Swap:
                {
                    int tileId = held >= 0 ? held : (cmd.ids != null && cmd.ids.Length == 1 ? cmd.ids[0] : -1);
                    if (game.AddToMeld(s, x, tileId, cmd.kind == Intent.Swap, cmd.sub == 1).Ok) c.selected = 0;
                    break;
                }
                case Intent.TakeFromMeld:
                {
                    if (!c.bot && v.Held.HasValue) { NotifyHeld(s); return; }
                    var rack = game.View(s).Rack;
                    if (game.TakeFromMeld(s, x, cmd.sub).Ok)
                    {
                        int slot = Array.IndexOf(rack, null);
                        if (slot >= 0 && game.View(s).Rack[slot].HasValue)
                            game.Pick(s, game.View(s).Rack[slot].Value.Id);
                        c.selected = 0;
                    }
                    break;
                }
                case Intent.Select:
                case Intent.MoveRack:
                    var ids = cmd.ids;
                    if (ids == null || ids.Length > 30 || ids.Distinct().Count() != ids.Length) return;
                    int mask = 0;
                    foreach (int id in ids)
                    {
                        int index = Array.FindIndex(v.Rack, t => t?.Id == id);
                        if (index < 0) return;
                        mask |= 1 << index;
                    }
                    if (cmd.kind == Intent.Select)
                    {
                        if (v.Held.HasValue) game.Drop(s);
                        c.selected = mask;
                    }
                    else
                    {
                        if (x < 0 || x > 30 - ids.Length)
                        {
                            session.Notify(clients[s].Value, "Seçim bu yuvadan itibaren sığmıyor.");
                            return;
                        }
                        foreach (int id in ids)
                        {
                            game.MoveRackTile(s, id, x / 15, x % 15);
                            x++;
                        }
                        c.selected = 0;
                    }
                    break;
                case Intent.OpenMelds:
                    if (cmd.groups == null || cmd.groups.Any(g => g?.ids == null)) return;
                    if (game.OpenMelds(s, cmd.groups.Select(g => g.ids),
                        cmd.groups.Select(g => (g.hasPos, g.x, g.z, g.rotation))).Ok) c.selected = 0;
                    break;
                case Intent.MoveMeld:
                    game.MoveMeld(s, x, cmd.x, cmd.z, cmd.sub);
                    break;
                case Intent.CemalReply:
                    // Cemal Dayı'nın son sözünden sonraki 8 saniye içinde cevap verilebilir.
                    if ((uint)x >= Emotes.CemalReplies.Length || session.Now - cemalSpokeAt > 8f ||
                        session.Now - lastEmote[s] < 1.2f) return;
                    lastEmote[s] = session.Now;
                    session.Animate(new GameEvent(EventKind.Emote, s, null, x, CemalReplyTag));
                    return;
                case Intent.Emote:
                    if ((uint)x >= Emotes.TotalCount || session.Now - lastEmote[s] < 1.2f) return;
                    lastEmote[s] = session.Now;
                    session.Animate(new GameEvent(EventKind.Emote, s, null, x, ""));
                    return;
                case Intent.Reach:
                {
                    float rx = Math.Max(-1.6f, Math.Min(1.6f, cmd.x));
                    float rz = Math.Max(-2.2f, Math.Min(1.6f, cmd.z));
                    string coords = rx.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ";" +
                                    rz.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    session.Animate(new GameEvent(EventKind.Reach, s, null, -1, coords));
                    return;
                }
                case Intent.FlipTile:
                {
                    bool allowed = Array.FindIndex(v.Rack, t => t?.Id == x) >= 0;
                    if (!allowed)
                    {
                        for (int m = 0; m < v.Table.Length; m++)
                        {
                            if ((mode == RuleMode.Free || v.Table[m].Owner == s) &&
                                v.Table[m].Tiles.Any(t => t.Id == x))
                            {
                                allowed = true;
                                break;
                            }
                        }
                    }
                    if (!allowed) return;
                    if (mode == RuleMode.Strict && !new Tile(x).IsJoker(v.Okey))
                    {
                        if (clients[s].HasValue) session.Notify(clients[s].Value, Snapshot.FlipWarning);
                        return;
                    }
                    bool nowFlipped = flippedTiles.Add(x);
                    if (!nowFlipped) flippedTiles.Remove(x);
                    session.Animate(new GameEvent(EventKind.MoveRack, s));
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, nowFlipped ? "Taş ters çevrildi." : "Taş düz çevrildi.");
                    break;
                }
                case Intent.Radio:
                    if ((uint)s >= 4) return;
                    radioChannel = Math.Max(-1, Math.Min(64, x));
                    radioVolume = Math.Max(0f, Math.Min(1f, cmd.x));
                    if (cmd.sub == 1 && cmd.z >= 0f)
                    {
                        radioTime = cmd.z;
                        radioSeekSeq++;
                    }
                    break;
                case Intent.StubCigarette:
                {
                    if (c.prop is not (PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit or PropState.CigaretteLighting))
                        return;
                    c.prop = PropState.Rest;
                    c.cigLit = false;
                    c.cig = Chair.CigEmpty;
                    if (clients[s].HasValue) session.Notify(clients[s].Value, "Sigara küllükte söndürüldü.");
                    break;
                }
                case Intent.FlickCigarette:
                {
                    if (c.prop is not (PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit or PropState.CigaretteLighting))
                        return;
                    bool wasLit = c.cigLit && c.cig < Chair.CigEmpty;
                    c.prop = PropState.Rest;
                    c.cigLit = false;
                    c.cig = Chair.CigEmpty;
                    float tx = Math.Max(-6f, Math.Min(6f, cmd.x));
                    float ty = Math.Max(0f, Math.Min(4f, cmd.value * .01f));
                    float tz = Math.Max(-6f, Math.Min(6f, cmd.z));
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    string payload = $"{tx.ToString("F3", inv)};{ty.ToString("F3", inv)};{tz.ToString("F3", inv)}";
                    session.Animate(new GameEvent(EventKind.FlickCigarette, s, null, wasLit ? 1 : 0, payload));
                    break;
                }
                default: return;
            }
            Publish();
        }

        void NotifyHeld(int s)
        {
            if (clients[s].HasValue)
                session.Notify(clients[s].Value, "Elinde taş varken 2. taşı alamazsın; önce elindeki taşı bırak.");
        }

        void UpdateSip(int s)
        {
            if (seats[s].prop == PropState.TeaMouth)
            {
                float end = pendingTea[s].HasValue ? Math.Min(session.Now, sipUntil[s]) : session.Now;
                seats[s].sip = (byte)Math.Min(Chair.Empty, Math.Round((end - sipStart[s]) * 10));
            }
        }

        bool UpdateProps(int s)
        {
            var c = seats[s];
            bool changed = false;
            if (pendingTea[s] is PropState target && session.Now >= sipUntil[s])
            {
                UpdateSip(s);
                c.prop = target;
                pendingTea[s] = null;
                nextSip[s] = session.Now + TeaReturn;
                changed = true;
            }
            if (pendingCig[s] is PropState cigTarget && session.Now >= puffUntil[s])
            {
                if (c.cigLit && c.prop == PropState.CigaretteMouth)
                    c.cig = (byte)Math.Min(Chair.CigEmpty, Math.Round((puffUntil[s] - puffStart[s]) * 10));
                pendingCig[s] = null;
                if (c.prop == PropState.CigaretteMouth)
                {
                    EndPuff(s, puffUntil[s]);
                    c.prop = cigTarget;
                    changed = true;
                }
            }
            if (c.prop == PropState.CigaretteMouth && c.cigLit)
            {
                c.cig = (byte)Math.Min(Chair.CigEmpty, Math.Round((session.Now - puffStart[s]) * 10));
                if (c.cig >= Chair.CigEmpty)
                {
                    pendingCig[s] = null;
                    EndPuff(s, session.Now);
                    c.cigLit = false;
                    c.prop = PropState.Rest;
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Sigaran bitti! Paketten yeni sigara al (E) ve çakmakla yak (E).");
                    changed = true;
                }
            }
            if (c.prop == PropState.CigaretteLighting && session.Now >= lightEnd[s])
            {
                c.cigLit = true;
                c.cig = 0;
                c.prop = PropState.CigaretteHand;
                changed = true;
            }
            if (c.prop == PropState.TeaClink && session.Now >= clinkEnd[s])
            {
                c.sip = 0;
                c.prop = PropState.Rest;
                if (clients[s].HasValue)
                    session.Notify(clients[s].Value, "Taze çay geldi!");
                changed = true;
            }
            return changed;
        }

        bool SetProp(int s, PropState state)
        {
            var c = seats[s];
            UpdateSip(s);
            bool hadPendingSip = pendingTea[s].HasValue || pendingCig[s].HasValue;
            UpdateProps(s);
            bool valid = state switch
            {
                PropState.Rest => c.prop != PropState.Rest,
                PropState.TeaHand => (c.prop == PropState.Rest && c.sip < Chair.Empty) || c.prop == PropState.TeaMouth,
                PropState.TeaMouth => c.prop == PropState.TeaHand && c.sip < Chair.Empty && session.Now >= nextSip[s],
                PropState.TeaClink => c.prop == PropState.Rest,
                PropState.CigaretteHand => (c.prop == PropState.Rest && c.cigLit && c.cig < Chair.CigEmpty) ||
                    c.prop is PropState.CigaretteMouth or PropState.CigaretteLighting,
                PropState.CigaretteMouth => c.prop == PropState.CigaretteHand && c.cigLit && c.cig < Chair.CigEmpty &&
                    session.Now >= nextPuff[s],
                PropState.CigaretteUnlit => c.prop == PropState.Rest,
                PropState.CigaretteLighting => c.prop == PropState.CigaretteUnlit,
                PropState.RosaryHand => c.prop is PropState.Rest or PropState.RosaryPull,
                PropState.RosaryPull => c.prop == PropState.RosaryHand,
                _ => false
            };
            if (!valid)
            {
                if (hadPendingSip && !pendingTea[s].HasValue && !pendingCig[s].HasValue) Publish();
                if (state == PropState.TeaHand && c.prop == PropState.Rest && c.sip >= Chair.Empty)
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Çay bitti! Tabağa bakıp kaşıkla tıngırdat (E) ki taze çay gelsin.");
                }
                else if (state == PropState.CigaretteHand && c.prop == PropState.Rest && (!c.cigLit || c.cig >= Chair.CigEmpty))
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, "Sigara bitti! Paketten yeni sigara al (E).");
                }
                else if (state == PropState.CigaretteLighting && c.prop != PropState.CigaretteUnlit)
                {
                    if (clients[s].HasValue)
                        session.Notify(clients[s].Value, c.prop is PropState.CigaretteHand or PropState.CigaretteMouth
                            ? "Sigaran zaten yanıyor." : "Önce paketten yeni sigara al (E).");
                }
                return false;
            }
            if (state == PropState.Rest)
            {
                if (c.prop is PropState.CigaretteUnlit or PropState.CigaretteLighting) c.cigLit = false;
            }
            if (c.prop == PropState.TeaMouth)
            {
                pendingTea[s] = null;
                nextSip[s] = session.Now + TeaReturn;
            }
            if (state == PropState.TeaMouth)
            {
                sipStart[s] = session.Now - c.sip * .1f;
                sipUntil[s] = session.Now + MinimumSip;
            }
            if (state == PropState.TeaClink) clinkEnd[s] = session.Now + 1.9f;
            if (c.prop == PropState.CigaretteMouth && state != PropState.CigaretteMouth)
            {
                pendingCig[s] = null;
                EndPuff(s, session.Now);
            }
            if (state == PropState.CigaretteMouth)
            {
                puffStart[s] = session.Now - c.cig * .1f;
                puffBegan[s] = session.Now;
                puffUntil[s] = session.Now + MinimumSip;
            }
            if (state == PropState.CigaretteUnlit)
            {
                // Yeni sigara alınırken içilmiş olan küllüğe bırakılır.
                if (c.cig > 0 && c.butts < Chair.ButtMax) c.butts++;
                c.cig = 0;
                c.cigLit = false;
            }
            if (state == PropState.CigaretteLighting) lightEnd[s] = session.Now + 1.35f;
            c.prop = state;
            return true;
        }

        // Nefes verme: duman miktarı çekiş süresiyle artar. Uzun ya da üst üste çekişte baş döner.
        void EndPuff(int s, float end)
        {
            float duration = Math.Max(0f, end - puffBegan[s]);
            float intensity = Math.Max(0f, Math.Min(1f, (duration - .3f) / 3.7f));
            smokeLoad[s] = Math.Max(0f, smokeLoad[s] - (session.Now - loadAt[s]) * LoadDecay) + duration;
            loadAt[s] = session.Now;
            bool dizzy = duration >= DizzyPuff || smokeLoad[s] >= DizzyLoad;
            if (dizzy) smokeLoad[s] = 0;
            nextPuff[s] = Math.Max(nextPuff[s], session.Now + TeaReturn);
            session.Animate(new GameEvent(EventKind.Exhale, s, null, (int)Math.Round(intensity * 100), dizzy ? "dizzy" : ""));
        }

        void Draw(int s, bool pile, int fromSeat = -1, int tileIndex = -1, bool pick = true)
        {
            var rack = game.View(s).Rack;
            var result = pile
                ? game.TakeDiscard(s, fromSeat < 0 ? (s + 3) % 4 : fromSeat, tileIndex)
                : game.DrawFromStack(s);
            if (!result.Ok) return;
            if (pick)
            {
                int empty = Array.IndexOf(rack, null);
                if (empty >= 0 && game.View(s).Rack[empty].HasValue)
                    game.Pick(s, game.View(s).Rack[empty].Value.Id);
            }
            seats[s].selected = 0;
        }

        public void Tick(bool autoStart)
        {
            if (!Started)
            {
                if (autoStart && clients.Count(x => x.HasValue) >= 2) Deal();
                return;
            }
            WatchAway();
            bool propChanged = false;
            for (int i = 0; i < N; i++) propChanged |= UpdateProps(i);
            if (propChanged) Publish();
            WatchTreats();
            if (parlor != null)
            {
                BotTea(parlor.Turn);
                if (parlor.Tick(session.Now) || session.Now >= nextCasinoPublish) Publish();
                return;
            }
            if (casino != null)
            {
                BotTea(casino.Turn);
                if (casino.Tick(session.Now) || session.Now >= nextCasinoPublish) Publish();
                return;
            }
            if (dama != null)
            {
                if (dama.Finished) return;
                BotTea(dama.TurnSeat);
                int ts = dama.TurnSeat;
                if (!seats[ts].bot)
                {
                    TickTurnTimer(ts);
                    return;
                }
                if (dama.Tick(session.Now)) { turns++; Publish(); }
                return;
            }
            if (pisti != null)
            {
                TickPisti();
                return;
            }
            if (game.Finalized)
            {
                if (!game.MatchOver && session.Now >= restart) Deal();
                return;
            }
            if (game.Phase == Phase.HandEnd)
            {
                pending = null;
                bool changed = false;
                for (int i = 0; i < 4; i++)
                    if ((seats[i].bot || Away(i)) && !seats[i].confirmed) changed |= game.ConfirmEnd(i).Ok;
                if (changed) Publish();
                return;
            }

            BotTea(game.Turn);
            int s = game.Turn;
            if (!seats[s].bot && !AutoplayOkey)
            {
                TickTurnTimer(s);
                return;
            }
            if (session.Now < next) return;
            next = session.Now + Delay;
            if (pending != null)
            {
                pending.Execute(game);
                pending = null;
            }
            else
            {
                var v = game.View(s);
                // A departing human may have left only jokers, unlike a bot-planned hand.
                if (v.Phase == Phase.MustDiscard && v.Hand.All(t => t.IsJoker(v.Okey)))
                {
                    if (v.Held.HasValue) game.Discard(s, v.Held.Value.Id);
                    else game.Pick(s, v.Hand.First().Id);
                }
                else
                {
                    var a = bot.DecideAction(v);
                    switch (a.Kind)
                    {
                        case ActionKind.Draw:
                        case ActionKind.TakeDiscard:
                            Draw(s, a.Kind == ActionKind.TakeDiscard);
                            break;
                        case ActionKind.Discard:
                        case ActionKind.ReturnDiscard:
                        case ActionKind.Swap:
                        case ActionKind.Add:
                            game.Pick(s, a.TileId);
                            pending = a;
                            break;
                        default: a.Execute(game); break;
                    }
                }
            }
            Publish();
        }

        // Sırası olmayan bir bot ara ara çayından yudum alır.
        void BotTea(int turn)
        {
            if (session.Now < teaAt) return;
            if (drinking < 0)
            {
                drinking = Array.FindIndex(seats, c => c.bot && ((uint)turn >= (uint)N || c != seats[turn]));
                if (drinking >= 0) SetProp(drinking, PropState.TeaHand);
            }
            else if (seats[drinking].prop == PropState.TeaHand) SetProp(drinking, PropState.TeaMouth);
            else
            {
                SetProp(drinking, PropState.Rest);
                drinking = -1;
            }
            teaAt = session.Now + (drinking < 0 ? random.Next(15, 32) : Delay);
            if (drinking >= 0 && seats[drinking].prop == PropState.TeaMouth)
                teaAt = Math.Max(teaAt, sipUntil[drinking]);
            if (seats.Any(c => c.bot)) Publish();
        }

        void TickTurnTimer(int activeSeat)
        {
            if (rules.TurnSeconds <= 0) return;
            if (turnDeadline <= 0f) ResetTurnTimer();
            // Sıradaki kopmuşsa süre işlemez; dönünce düşünecek payı kalır.
            if (Away(activeSeat)) { turnDeadline = Math.Max(turnDeadline, session.Now + Math.Min(12, rules.TurnSeconds)); return; }
            if (session.Now >= turnDeadline)
            {
                if (dama != null)
                {
                    if (dama.PlayTimeout(activeSeat, session.Now)) turns++;
                }
                else if (pisti != null)
                {
                    int card = PistiBot.Choose(pisti, activeSeat, random, easyBots);
                    pisti.Play(activeSeat, card);
                }
                else if (game != null && game.Phase != Phase.HandEnd)
                {
                    seats[activeSeat].selected = 0;
                    game.PlayTimeout(activeSeat);
                }
                if (clients[activeSeat].HasValue)
                    session.Notify(clients[activeSeat].Value, "Süre doldu; otomatik hamle yapıldı.");
                ResetTurnTimer();
                Publish();
                return;
            }
            if (session.Now >= nextTimerBroadcast)
            {
                nextTimerBroadcast = session.Now + 1f;
                Publish();
            }
        }

        void TickPisti()
        {
            if (pisti.Stage == PistiStage.HandEnd)
            {
                if (session.Now >= restart) Deal();
                return;
            }
            if (pisti.Stage == PistiStage.MatchOver) return;
            BotTea(pisti.Turn);
            int s = pisti.Turn;
            if (!seats[s].bot)
            {
                TickTurnTimer(s);
                return;
            }
            if (session.Now < next) return;
            next = session.Now + Delay;
            pisti.Play(s, PistiBot.Choose(pisti, s, random, easyBots));
            Publish();
        }

        void PublishPisti()
        {
            bool capturedInBatch = false;
            while (pisti.TryDequeue(out var e))
            {
                switch (e.Kind)
                {
                    case PistiEventKind.Error:
                        if (e.Seat >= 0 && clients[e.Seat].HasValue) session.Notify(clients[e.Seat].Value, e.Message);
                        break;
                    case PistiEventKind.Played:
                        turns++;
                        next = session.Now + Delay;
                        session.Animate(new GameEvent(EventKind.CardPlayed, e.Seat, null, e.CardId));
                        break;
                    case PistiEventKind.Captured:
                        capturedInBatch = true;
                        next += .85f;
                        session.Animate(new GameEvent(EventKind.CardCaptured, e.Seat, null, e.Count));
                        break;
                    case PistiEventKind.Pisti:
                        capturedInBatch = true;
                        next += 1.4f;
                        session.Animate(new GameEvent(EventKind.CardPisti, e.Seat, null, e.Points));
                        break;
                    case PistiEventKind.Dealt:
                        next = Math.Max(next, session.Now + (capturedInBatch ? 2.9f : 2.1f));
                        session.Animate(new GameEvent(EventKind.CardDeal, e.Seat, null, e.Count));
                        break;
                    case PistiEventKind.HandEnd:
                        restart = session.Now + 12;
                        break;
                    case PistiEventKind.MatchOver:
                        SettlePistiStake();
                        break;
                }
            }
            if (pisti.Stage == PistiStage.MatchOver && !pistiSettled) SettlePistiStake();
            for (int s = 0; s < 4; s++)
            {
                UpdateSip(s);
                UpdateProps(s);
                seats[s].wallet = pistiWallets[s];
            }
        }

        void SettlePistiStake()
        {
            if (pistiSettled || pisti == null || pisti.Stage != PistiStage.MatchOver) return;
            pistiSettled = true;
            int winSide = pisti.Winner;
            int stake = rules.Stake;
            for (int s = 0; s < 4; s++)
            {
                if (!SeatInPlay(s)) continue;
                bool won = pisti.Side(s) == winSide;
                seats[s].matchRank = won ? 1 : 2;
                int payout = stake > 0 && won ? stake * 2 : 0;
                seats[s].matchPayout = payout;
                seats[s].matchNet = stake > 0 ? payout - stake : 0;
                if (payout > 0) pistiWallets[s] += payout;
                seats[s].wallet = pistiWallets[s];
            }
        }

        void Publish()
        {
            if (pisti != null) PublishPisti();
            if (game != null)
            {
                while (game.TryDequeue(out var e))
                {
                    if (e.Kind == EventKind.Discard)
                    {
                        if (e.TileId.HasValue) flippedTiles.Remove(e.TileId.Value);
                        turns++;
                        next = session.Now + Delay;
                    }
                    if (e.Kind == EventKind.HandEnd)
                    {
                        for (int i = 0; i < 4; i++)
                            if (seats[i].bot) game.ArrangeBotRackAtEnd(i);
                    }
                    if (e.Kind == EventKind.Finalized) restart = session.Now + 10;
                    if (e.Kind == EventKind.Error)
                    {
                        if (e.Seat >= 0 && clients[e.Seat].HasValue) session.Notify(clients[e.Seat].Value, e.Message);
                        continue;
                    }
                    session.Animate(e);
                }
                botFlipped.RemoveWhere(id =>
                {
                    bool inRack = Enumerable.Range(0, 4).Any(i => game.View(i).Rack.Any(t => t?.Id == id));
                    if (!inRack) flippedTiles.Remove(id);
                    return !inRack;
                });
                for (int s = 0; s < 4; s++)
                {
                    UpdateSip(s);
                    UpdateProps(s);
                    var v = game.View(s);
                    if (seats[s].bot)
                    {
                        foreach (int id in BotPlayer.TilesToFlip(v))
                            if (flippedTiles.Add(id)) botFlipped.Add(id);
                    }
                    seats[s].heldSlot = v.Held.HasValue ? Array.FindIndex(v.Rack, t => t?.Id == v.Held.Value.Id) : -1;
                    int fmask = 0;
                    for (int j = 0; j < 30; j++)
                        if (v.Rack[j].HasValue && flippedTiles.Contains(v.Rack[j].Value.Id)) fmask |= 1 << j;
                    seats[s].flippedMask = fmask;
                }
            }
            if (casino != null)
            {
                nextCasinoPublish = session.Now + 1f;
                for (int s = 0; s < N; s++) seats[s].wallet = Math.Max(0, casino.Wallet(s) - tab[s]);
            }
            if (parlor != null)
            {
                nextCasinoPublish = session.Now + 1f;
                for (int s = 0; s < N; s++) seats[s].wallet = Math.Max(0, parlor.Wallet(s) - tab[s]);
            }
            if (Started && casino == null && parlor == null)
            {
                int curTurn = dama != null ? dama.TurnSeat : pisti != null ? pisti.Turn : game.Turn;
                int curHand = dama != null ? dama.MatchNumber : pisti != null ? pisti.HandNumber : game.HandNumber;
                bool activePlay = dama != null ? !dama.Finished : pisti != null ? pisti.Stage == PistiStage.Playing : game.Phase != Phase.HandEnd;
                if (!activePlay) { trackedTurn = -1; turnDeadline = 0f; }
                else if (curTurn != trackedTurn || curHand != trackedHand)
                {
                    trackedTurn = curTurn;
                    trackedHand = curHand;
                    ResetTurnTimer();
                }
            }
            float remaining = rules.TurnSeconds > 0 && turnDeadline > 0f && Started
                ? Math.Max(0f, turnDeadline - session.Now) : -1f;
            for (int s = 0; s < N; s++)
            {
                if (!clients[s].HasValue) continue;
                var state = parlor != null ? Snapshot.FromParlor(parlor.View(s, session.Now), s, seats, turns, rules)
                    : casino != null ? Snapshot.FromCasino(casino.View(s, session.Now), s, seats, turns, rules)
                    : dama != null ? Snapshot.FromDama(dama.BuildInfo(), s, seats, turns, dama.MatchNumber, rules)
                    : pisti != null ? Snapshot.FromPisti(pisti, s, seats, turns, rules)
                    : game == null ? new Snapshot { chairs = seats, me = s, mode = mode } : Snapshot.From(game.View(s), seats, turns);
                if (!Started) state.SetRules(rules);
                state.turnRemaining = remaining;
                state.radioChannel = radioChannel;
                state.radioVolume = radioVolume;
                state.radioTime = radioTime;
                state.radioSeekSeq = radioSeekSeq;
                if (state.table != null && flippedTiles.Count > 0)
                {
                    foreach (var g in state.table)
                    {
                        int gm = 0;
                        for (int ti = 0; ti < g.ids.Length; ti++)
                            if (flippedTiles.Contains(g.ids[ti])) gm |= 1 << ti;
                        g.flippedMask = gm;
                    }
                }
                session.Deliver(clients[s].Value, state);
            }
        }
    }
}
