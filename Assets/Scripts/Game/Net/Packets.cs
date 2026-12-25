using System;
using System.Linq;
using Okey.Core;

namespace Okey.Game
{
    public static class Emotes
    {
        public static readonly string[] Lines =
        {
            "Evet",
            "Hayır",
            "Olur",
            "Bilmem",
            "Bekle biraz",
            "Hadi oyna!",
            "Çaylar geldi!",
            "Okey döner mi?",
            "Hile var!",
            "Helal olsun!",
            "Bittim!",
            "Şansına küs",
            "Bu el benim",
            "Yazık oldu",
            "Eyvallah",
            "Bir çay daha!"
        };

        public static readonly string[] PistiLines =
        {
            "Pişti geldi!",
            "Vale sakladın ha!",
            "Kart mı sayıyorsun?",
            "Ortayı süpürdüm!",
            "Sinek 2'li bende!",
            "Karo 10'lu gitti!"
        };

        public static int TotalCount => Lines.Length + PistiLines.Length;
        public static string Text(int index)
        {
            if (index >= 0 && index < Lines.Length) return Lines[index];
            int p = index - Lines.Length;
            if (p >= 0 && p < PistiLines.Length) return PistiLines[p];
            return "";
        }

        // Cemal Dayı konuşunca oyuncunun F1/F2/F3 ile verebileceği cevaplar (Lines içindeki sıralar; sesli)
        // ve Cemal Dayı'nın bunlara karşılığı. "Bir çay daha!" cevabında Cemal Dayı o oyuncuya çay getirir.
        public static readonly int[] CemalReplies = { 14, 9, 15 };
        public static readonly string[] CemalAnswers =
        {
            "Eyvallah evlat, rastgele.",
            "Sağ ol aslanım, afiyet olsun.",
            "Hemen getiriyorum, tavşan kanı!"
        };
        public const int CemalTeaReply = 2;

        public static readonly string[] CemalLines =
        {
            "Çaylar taze gençler!",
            "Tavşan kanı geldi, afiyet olsun.",
            "Rastgele, iyi oyunlar.",
            "Yeni demledim, soğutmadan için.",
            "Boşları tazeleyelim bakalım.",
            "Afiyet olsun ağalar."
        };
    }

    // Oynanabilir karakterler; sıra CharacterSetup.Styles ile aynıdır. Botlar boştaki ilk karakteri alır.
    public static class Avatars
    {
        public static readonly string[] Names =
            { "Kasketli", "Emekli", "Genç", "Tespihli", "Hoca", "Bakkal", "Muhtar", "Delikanlı" };
        public static readonly string[] BotNames =
            { "Hasan", "Nihat", "Can", "Ali", "Hüseyin", "Ramazan", "Necati", "Emre" };
        public static int Count => Names.Length;
        public static int Clamp(int avatar) => avatar < 0 || avatar >= Count ? 0 : avatar;
    }

    public enum PropState
    {
        Rest = 0, TeaHand = 1, TeaMouth = 2, CigaretteHand = 3, CigaretteMouth = 4,
        CigaretteUnlit = 5, CigaretteLighting = 6, TeaClink = 7, RosaryHand = 8, RosaryPull = 9,
        Treat = 10 // ısmarlanan kahve ya da tatlıdan alma isteği; koltuğun durumu olmaz
    }

    public enum Intent
    {
        Start, Pick, DrawStack, TakeDiscard, Drop, Discard, Meld, Swap, Select, OpenMelds,
        MoveRack, Prop, ConfirmEnd, NewHand, TakeFromMeld, MoveMeld, Emote, Reach, FlipTile, Radio,
        StubCigarette, FlickCigarette, SmokeRing, AutoArrange, NewMatch, AutoOpen, AutoLayoff, ServeTea, CemalReply, PlayCard,
        Chat, ChangeSeat,
        CasinoBet, CasinoReady, CasinoInsure, CasinoMove, RouletteBet, RouletteClear, RouletteRepeat, CasinoRebuy,
        // Kart masaları (Batak, King, Pis Yedili, Konken), zar masaları ve Türk Daması.
        CardPlay, CardBid, CardChoose, CardBury, CardDraw, CardPass, CardTakeDiscard, CardUndo, CardOpen, CardMeld, CardLayOff, CardDiscard,
        DiceRoll, DiceMove, DamaMove,
        BoardMove, BoardResign, BoardDraw,
        // Dart ve bilardo
        DartThrow, PoolAim, PoolPlace, PoolShoot, SportResign,
        // Tombala, Kızma Birader, Blöf, bilek güreşi, Amiral Battı
        PartyMark, PartyClaim, PartyMove, PartyLay, PartyPass, PartyCall, PartyPush, PartyPlace, PartyShoot,
        // Kopan oyuncunun koltuğu beklenmesin
        StopWaiting,
        Treat
    }

    [Serializable]
    public class Group
    {
        public int[] ids;
        public int owner;
        public int[] faces;
        public bool hasPos;
        public float x, z;
        public int rotation;
        public int flippedMask;
    }

    [Serializable]
    public class Command
    {
        public Intent kind;
        public int value;
        public int seat = -1;
        public int sub = -1;
        public float x, z;
        public string text;
        public int[] ids;
        public Group[] groups;
    }

    // Wire types are an allowlist. Rack IDs encode faces, so only send slot masks for peers.
    [Serializable]
    public class Chair
    {
        public string name;
        public int avatar, selected, occupied, flippedMask, heldSlot = -1;
        public int look; // Karakterim seçimleri (Cosmetics paketli değer: kıyafet, kolye, takı, saat, tesbih, paket, duman).
        public int finishMove; // 0 sağa vur, 1 sola vur, 2 ikisi birden (el bitirince komşu ıstakaya vurma).
        public PropState prop;
        public byte sip; // Tenths of a second consumed, including the current sip.
        public const byte Empty = 120;
        public byte cig; // Tenths of a second inhaled; reaches CigEmpty (15s) when burned out.
        public bool cigLit = true;
        public byte butts; // Küllükteki izmarit sayısı (oturum boyunca birikir, en çok ButtMax).
        public const byte ButtMax = 14;
        public byte coming, treat, bite; // yolda olan ve sehpada duran ikram (Treats sırası + 1), kalan lokma
        public const byte CigEmpty = 150; // Exact 15 seconds of holding B to finish a cigarette.
        public bool bot, confirmed;
        public int away; // bağlantısı koptuysa koltuğun daha kaç saniye bekleyeceği
        public int[] discards;
        public int[] remains; // elde kalan taşlar, yalnızca el bitince gönderilir
        public int score, total, teamTotal, penalty;
        public int wallet, matchRank, matchPayout, matchNet;
        public Opening opening;
    }

    [Serializable]
    public class PistiInfo
    {
        public int[] hand, handCounts, pile, captured, sideCards, sidePistis, totals, players;
        public int[] lastCards, lastCardPoints, lastPistiPoints, lastMajority;
        public int deck, stage, winner = -1, lastCapturer = -1, dealer, target;
        // Taraf: 4 kişide koltuk % 2, 2 kişide koltuk 0 → 0, koltuk 2 → 1.
        public int Side(int seat) => Math.Max(0, Array.IndexOf(players, seat)) % 2;
        public bool Plays(int seat) => Array.IndexOf(players, seat) >= 0;
    }

    [Serializable]
    public class DamaInfo
    {
        public int[] board; // 64 kare: 0 boş, 1 beyaz yoz, 2 beyaz dama, -1 siyah yoz, -2 siyah dama
        public int[] players; // { 0, 2 } -> taraf 0 Beyaz (koltuk 0), taraf 1 Siyah (koltuk 2)
        public int[] movable; // hamle yapabilecek kareler (zorunlu yeme vurgusu için)
        public int[] legalMoves; // paketlenmiş (from * 64 + to) geçerli tek adım hamleler
        public int turnSide, stage, winnerSide = -1, endReason;
        public int whiteCount, blackCount, whiteDamas, blackDamas, whiteWins, blackWins, moveCount;
        public int chainSquare = -1, lastFrom = -1, lastTo = -1, lastCaptured = -1;
        public bool mandatoryCapture, maxCapture, oneVsOneDraw;

        public int Side(int seat) => seat == 2 ? 1 : 0;
        public int SeatOf(int side) => side == 1 ? 2 : 0;
        public bool Plays(int seat) => seat == 0 || seat == 2;
    }

    [Serializable]
    public class Snapshot
    {
        public const string FlipWarning = "Bu taş okey değil; yalnızca okey ters çevrilebilir.";
        public Chair[] chairs;
        public int me, dealer, turn, count, indicator, held, taken, winner, turns;
        public int[] rack;
        public bool playing, finalized, matchOver, mustDrawStack;
        public int rounds, handNumber, openThreshold, stake, map, tableSpot, turnSeconds;
        public float turnRemaining = -1f;
        public int[] handScoresFlat;
        public bool teams, assisted, doubling, partnerDoubling, penalties, houseRules;

        public Phase phase;
        public RuleMode mode;
        public Group[] table;
        public int radioChannel = -1;
        public float radioVolume = .45f;
        public float radioTime = -1f;
        public int radioSeekSeq;
        public int game; // RoomRules.Okey / RoomRules.Pisti
        public int pistiTarget;
        public bool pistiFour;
        public PistiInfo pisti;
        public bool IsPisti => game == RoomRules.Pisti;
        public int casinoLimit;
        public bool pokerTournament;
        public CasinoInfo casino;
        public bool IsCasino => RoomRules.IsCasinoGame(game);
        public int batakVariant, batakHands, dartStart, dartLegs, poolVariant, kizmaPawns;
        public ParlorInfo parlor;
        public bool IsParlor => RoomRules.IsParlorGame(game);
        public bool damaMaxCapture = true, damaOneVsOneDraw = true;
        public DamaInfo dama;
        public bool IsDama => RoomRules.IsDamaGame(game);
        public Face Wild => new Tile(indicator).IndicatorOkey();

        internal void SetRules(RoomRules rules)
        {
            rounds = rules.Rounds;
            stake = rules.Stake;
            teams = rules.Teams;
            assisted = rules.Assisted;
            doubling = rules.Doubling;
            partnerDoubling = rules.PartnerDoubling;
            penalties = rules.Penalties;
            houseRules = rules.HouseRules;
            map = rules.Map;
            tableSpot = rules.TableSpot;
            turnSeconds = rules.TurnSeconds;
            game = rules.Game;
            pistiTarget = rules.PistiTarget;
            pistiFour = rules.PistiFour;
            casinoLimit = rules.CasinoLimit;
            pokerTournament = rules.PokerTournament;
            batakVariant = rules.BatakVariant;
            batakHands = rules.BatakHands;
            dartStart = rules.DartStart;
            dartLegs = rules.DartLegs;
            poolVariant = rules.PoolVariant;
            kizmaPawns = rules.KizmaPawns;
            damaMaxCapture = rules.DamaMaxCapture;
            damaOneVsOneDraw = rules.DamaOneVsOneDraw;
        }

        // Türk Daması masası: oyun durumu dama içinde gider; 2 oyuncu (koltuk 0 Beyaz, koltuk 2 Siyah).
        internal static Snapshot FromDama(DamaInfo info, int me, Chair[] chairs, int turns, int handNumber, RoomRules rules)
        {
            foreach (var c in chairs) c.discards ??= new int[0];
            bool finished = info.stage != 0;
            var state = new Snapshot
            {
                chairs = chairs, me = me, playing = true, turn = info.SeatOf(info.turnSide), turns = turns,
                handNumber = handNumber, count = info.whiteCount + info.blackCount, held = -1, taken = -1,
                winner = info.winnerSide >= 0 ? info.SeatOf(info.winnerSide) : -1,
                phase = Phase.MustDiscard, finalized = finished, matchOver = finished,
                rack = Enumerable.Repeat(-1, 30).ToArray(), table = new Group[0], handScoresFlat = new int[0], dama = info
            };
            state.SetRules(rules);
            return state;
        }

        // Kart ve zar masaları: oyun durumu parlor içinde gider.
        internal static Snapshot FromParlor(ParlorInfo info, int me, Chair[] chairs, int turns, RoomRules rules)
        {
            foreach (var c in chairs) c.discards ??= new int[0];
            var state = new Snapshot
            {
                chairs = chairs, me = me, playing = true, turn = info.turnSeat, turns = turns, held = -1, taken = -1, winner = -1,
                phase = Phase.MustDiscard, rack = Enumerable.Repeat(-1, 30).ToArray(), table = new Group[0],
                handScoresFlat = new int[0], parlor = info
            };
            state.SetRules(rules);
            return state;
        }

        // Kumar masası: okey alanları boş kalır, oyun durumu casino içinde gider.
        internal static Snapshot FromCasino(CasinoInfo info, int me, Chair[] chairs, int turns, RoomRules rules)
        {
            foreach (var c in chairs) c.discards ??= new int[0];
            var state = new Snapshot
            {
                chairs = chairs, me = me, playing = true, turn = info.turnSeat, turns = turns, held = -1, taken = -1, winner = -1,
                phase = Phase.MustDiscard, rack = Enumerable.Repeat(-1, 30).ToArray(), table = new Group[0],
                handScoresFlat = new int[0], casino = info
            };
            state.SetRules(rules);
            return state;
        }

        // Pişti masası: okey alanları boş/nötr kalır, oyun durumu pisti içinde gider. Rakiplerin kartlarından yalnızca sayı.
        internal static Snapshot FromPisti(Okey.Core.Pisti.PistiGame g, int me, Chair[] chairs, int turns, RoomRules rules)
        {
            var info = new PistiInfo
            {
                hand = g.Plays(me) ? g.Hand(me).ToArray() : new int[0],
                handCounts = Enumerable.Range(0, 4).Select(s => g.Plays(s) ? g.Hand(s).Count : 0).ToArray(),
                pile = g.Pile.Select((id, i) => i < g.PileFaceDown ? -1 : id).ToArray(),
                captured = Enumerable.Range(0, 4).Select(g.Captured).ToArray(),
                sideCards = new[] { g.SideCards(0), g.SideCards(1) },
                sidePistis = new[] { g.SidePistis(0), g.SidePistis(1) },
                totals = new[] { g.Total(0), g.Total(1) },
                players = g.Players.ToArray(),
                deck = g.DeckCount, stage = (int)g.Stage, winner = g.Winner, lastCapturer = g.LastCapturer,
                dealer = g.Dealer, target = g.Target
            };
            var r = g.LastHand;
            if (r != null)
            {
                info.lastCards = r.Cards.ToArray();
                info.lastCardPoints = r.CardPoints.ToArray();
                info.lastPistiPoints = r.PistiPoints.ToArray();
                info.lastMajority = r.Majority.ToArray();
            }
            foreach (var c in chairs) c.discards ??= new int[0];
            var state = new Snapshot
            {
                chairs = chairs, me = me, playing = true, turn = g.Turn, turns = turns, dealer = g.Dealer,
                handNumber = g.HandNumber, count = g.DeckCount, held = -1, taken = -1, winner = -1,
                phase = Phase.MustDiscard, finalized = g.Stage != Okey.Core.Pisti.PistiStage.Playing,
                matchOver = g.Stage == Okey.Core.Pisti.PistiStage.MatchOver,
                rack = Enumerable.Repeat(-1, 30).ToArray(), table = new Group[0], handScoresFlat = new int[0], pisti = info
            };
            state.SetRules(rules);
            return state;
        }


        public static Snapshot From(GameView v, Chair[] chairs, int turns)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = v.Seats[i];
                var c = chairs[i];
                c.occupied = 0;
                for (int j = 0; j < 30; j++) if (p.Occupied[j]) c.occupied |= 1 << j;
                c.selected &= c.occupied;
                c.discards = p.Discards.Select(t => t.Id).ToArray();
                c.remains = p.Remains?.Select(t => t?.Id ?? -1).ToArray();
                c.score = p.HandScore ?? 0;
                c.total = p.Total;
                c.teamTotal = p.TeamTotal;
                c.penalty = p.Penalties;
                c.wallet = p.Wallet;
                c.matchRank = p.MatchRank;
                c.matchPayout = p.MatchPayout;
                c.matchNet = p.MatchNet;
                c.confirmed = p.Confirmed;
                c.opening = p.Opening;
            }
            int completedHands = v.HandHistory?.Length ?? 0;
            var flatHistory = new int[completedHands * 4];
            for (int h = 0; h < completedHands; h++)
                for (int s = 0; s < 4; s++)
                    flatHistory[h * 4 + s] = v.HandHistory[h][s];
            var state = new Snapshot
            {
                handNumber = v.HandNumber, matchOver = v.MatchOver,
                openThreshold = v.OpenThreshold, mustDrawStack = v.MustDrawStack,
                handScoresFlat = flatHistory,
                chairs = chairs, playing = true, me = v.Seat, turn = v.Turn, turns = turns,
                dealer = v.Dealer, phase = v.Phase, mode = v.Mode, count = v.StackCount,
                indicator = v.Indicator.Id, held = v.Held?.Id ?? -1, taken = v.Taken?.Id ?? -1,
                winner = v.Finisher ?? -1, finalized = v.Finalized,
                rack = v.Rack.Select(t => t?.Id ?? -1).ToArray(),
                table = v.Table.Select(m => new Group { owner = m.Owner,
                    ids = m.Tiles.Select(t => t.Id).ToArray(), faces = m.Faces.Select(f => f.Index).ToArray(),
                    hasPos = m.HasPosition, x = m.X, z = m.Z, rotation = m.Rotation
                }).ToArray()
            };
            state.SetRules(v.Rules);
            return state;
        }
    }
}
