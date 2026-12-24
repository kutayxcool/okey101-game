using System;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Party;

namespace Okey.Game
{
    // Tombala, Kızma Birader, Blöf, bilek güreşi ve Amiral Battı'nın sunucu tarafı. Taşı, zarı ve gizli gemileri sunucu bilir;
    // istemciye yalnız kendi kartı, eli ve gemileri gider.
    internal sealed partial class ParlorHost
    {
        public const int PartyCueBase = 400;
        public const float DrawEvery = 4.2f, FirstDraw = 6f, CallShow = 3.4f, ShotShow = 1.5f, PlaceTime = 90f;
        internal static float DrawHurry = 1;            // geliştirici testinde taşlar daha sık çekilir
        static int PartyCue(PartyEventKind kind) => PartyCueBase + (int)kind + 1;

        TombalaGame tombala;
        KizmaGame kizma;
        BlofGame blof;
        BilekGame bilek;
        AmiralGame amiral;
        BilekBot[] arms;
        int partyStarter = -1, shotBy = -1;
        float partyAt, partyStarted, stepAt, leanAt;
        float[] thinkAt = new float[0], shoutAt = new float[0];

        bool IsParty => RoomRules.IsPartyGame(rules.Game);
        PartyGame Party => tombala ?? kizma ?? blof ?? (PartyGame)bilek ?? amiral;
        int PartyTurn => Party?.Turn ?? -1;
        bool PartyOver => Party?.Over == true;
        int[] PartyWinners() => Party?.Winners ?? new int[0];
        int PartyLevel => rules.Skill >= 0 ? rules.Skill / 2 : difficulty == Difficulty.Easy ? 0 : difficulty == Difficulty.Normal ? 1 : 2;
        // Bilek güreşi beş güçlüdür: masanın zorluğu ikişer basamak atlar.
        int ArmLevel => rules.Skill >= 0 ? Math.Min(5, rules.Skill + 1) : difficulty == Difficulty.Easy ? 0 : difficulty == Difficulty.Normal ? 1 : 3;

        void StartParty(float now)
        {
            tombala = null; kizma = null; blof = null; bilek = null; amiral = null;
            var present = Enumerable.Range(0, n).Select(Present).ToArray();
            partyStarter = partyStarter < 0 ? random.Next(n) : (partyStarter + 1) % n;
            partyStarted = stepAt = now;
            shotBy = -1;
            rollSeq = 0; roller = -1; lastA = lastB = 0;
            thinkAt = new float[n];
            shoutAt = new float[n];
            switch (rules.Game)
            {
                case RoomRules.Tombala: tombala = new TombalaGame(random, present); partyAt = now + FirstDraw; break;
                case RoomRules.KizmaBirader: kizma = new KizmaGame(RollDie, random, present, rules.KizmaPawns, partyStarter); break;
                case RoomRules.Blof: blof = new BlofGame(random, present, partyStarter); break;
                case RoomRules.BilekGuresi:
                    bilek = new BilekGame(random);
                    arms = Enumerable.Range(0, 2).Select(_ => new BilekBot(ArmLevel, new Random(random.Next()))).ToArray();
                    break;
                default: amiral = new AmiralGame(random); break;
            }
            DrainParty(now);
        }

        bool HandleParty(int s, Command cmd, float now)
        {
            bool ok;
            int[] ids = cmd.ids ?? new int[0];
            switch (cmd.kind)
            {
                case Intent.PartyMark: ok = tombala != null && tombala.Mark(s, cmd.value); break;
                case Intent.PartyClaim: ok = tombala != null && tombala.Claim(s); break;
                case Intent.DiceRoll: ok = kizma != null && kizma.Roll(s); break;
                case Intent.PartyMove: ok = kizma != null && kizma.Move(s, cmd.value); break;
                case Intent.PartyLay: ok = blof != null && blof.Lay(s, ids, cmd.value); break;
                case Intent.PartyPass: ok = blof != null && blof.Pass(s); break;
                case Intent.PartyCall: ok = blof != null && blof.Call(s); break;
                case Intent.PartyPush: ok = bilek != null && bilek.Push(s, cmd.value / 1000.0); break;
                case Intent.PartyPlace: ok = amiral != null && amiral.Place(s, ids); break;
                case Intent.PartyShoot:
                    if (amiral != null && now < partyAt) return false;                 // gülle daha havada
                    ok = amiral != null && amiral.Shoot(s, cmd.value);
                    break;
                default: return false;
            }
            DrainParty(now);
            if (!ok) { notify(s, Party?.LastError ?? "Bu hamle yapılamaz."); return tombala != null && cmd.kind == Intent.PartyClaim; }
            botAt = Math.Max(botAt, now + BotDelayMin);
            return true;
        }

        internal int[] DevFleet(int seat) => amiral?.Ships(seat);

        bool TickParty(float now)
        {
            if (PartyOver)
            {
                if (settled) return false;
                Settle();
                return true;
            }
            if (tombala != null) return TickTombala(now);
            if (bilek != null) return TickArms(now);
            if (amiral != null && amiral.Placing) return TickFleet(now);
            int actor = PartyTurn;
            if (actor != trackedActor) { trackedActor = actor; turnStarted = now; }
            if (actor < 0 || amiral != null && now < partyAt) return false;
            bool late = human(actor) && rules.TurnSeconds > 0 && now - turnStarted > rules.TurnSeconds;
            if (!(IsBot(actor) && now >= botAt) && !late) return false;
            int level = late ? 0 : PartyLevel;
            if (kizma != null) KizmaBot.Act(kizma, actor, level, random);
            else if (blof != null) { if (late && !blof.Opening && blof.Emptied < 0) blof.Pass(actor); else BlofBot.Act(blof, actor, level, random); }
            else AmiralBot.Act(amiral, actor, Math.Min(2, level), random);
            botAt = Math.Max(botAt, now + BotDelayMin + (float)random.NextDouble() * (BotDelayMax - BotDelayMin) * (kizma != null ? .5f : 1.3f));
            if (late) { notify(actor, "Süren doldu, hamle senin yerine yapıldı."); turnStarted = now; }
            DrainParty(now);
            return true;
        }

        // Taş belli aralıkla çekilir. Botlar kartına bakar, kapatır, dolduran bir an sonra bağırır.
        bool TickTombala(float now)
        {
            bool changed = false;
            float slow = difficulty == Difficulty.Easy ? 1.6f : difficulty == Difficulty.Normal ? 1.15f : .8f;
            for (int s = 0; s < n && !tombala.Over; s++)
            {
                if (!IsBot(s)) continue;
                if (now >= thinkAt[s])
                {
                    thinkAt[s] = now + (.7f + (float)random.NextDouble() * 1.9f) * slow;
                    var card = tombala.CardOf(s);
                    var marks = tombala.MarksOf(s);
                    int at = Array.FindIndex(card, x => x > 0 && !marks[Array.IndexOf(card, x)] && tombala.Drawn.Contains(x));
                    if (at >= 0) { tombala.Mark(s, card[at]); changed = true; }
                }
                if (!tombala.CanClaim(s)) { shoutAt[s] = 0; continue; }
                if (shoutAt[s] == 0) shoutAt[s] = now + (.9f + (float)random.NextDouble() * 1.4f) * slow;
                else if (now >= shoutAt[s]) { shoutAt[s] = 0; tombala.Claim(s); changed = true; }
            }
            if (!tombala.Over && now >= partyAt && tombala.Drawn.Count < TombalaGame.Numbers) { tombala.Draw(); partyAt = now + DrawEvery / DrawHurry; changed = true; }
            if (changed) DrainParty(now);
            return changed;
        }

        // Bilek saniyede yirmi adımda ilerler; ekranlar aradaki hareketi kendileri sürdürür.
        bool TickArms(float now)
        {
            const float step = .05f;
            bool changed = false;
            if (now - stepAt > 1) stepAt = now - 1;
            while (stepAt + step <= now && !bilek.Over)
            {
                stepAt += step;
                int round = bilek.Round, first = random.Next(2);
                bool waited = bilek.Wait > 0;
                bilek.Step(step);
                for (int k = 0; k < 2 && !bilek.Over; k++) { int s = (first + k) % 2; if (IsBot(s)) arms[s].Tick(bilek, s); }
                changed |= round != bilek.Round || waited && bilek.Wait <= 0;
            }
            // İtişler arasında yorgunluk ve bileğin ortaya dönüşü de görünsün.
            if (now >= leanAt) { leanAt = now + .4f; changed = true; }
            return DrainParty(now) || changed;
        }

        bool TickFleet(float now)
        {
            bool changed = false;
            for (int s = 0; s < 2; s++)
            {
                if (amiral.Ready[s]) continue;
                bool late = human(s) && now - partyStarted > PlaceTime;
                if (!late && !(IsBot(s) && now - partyStarted > 3.5f)) continue;
                amiral.Place(s, AmiralGame.Shuffle(random));
                if (late) notify(s, "Süre doldu, gemilerin rastgele dizildi.");
                changed = true;
            }
            if (changed) { botAt = now + 2; DrainParty(now); }
            return changed;
        }

        // Çinkoların payı hemen ödenir, tombalanınki maç bitince.
        void PayRow(int s, int prize)
        {
            if (rules.Stake <= 0 || !Present(s)) return;
            int all = rules.Stake * Enumerable.Range(0, n).Count(Present), part = Math.Min(pot, TombalaGame.Split(all)[prize]);
            pot -= part;
            wallet[s] += part;
            net[s] += part;
        }

        bool DrainParty(float now)
        {
            var events = Party?.TakeEvents();
            if (events == null || events.Count == 0) return false;
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case PartyEventKind.Rolled:
                        rollSeq++;
                        roller = e.Seat;
                        lastA = e.A;
                        botAt = Math.Max(botAt, now + 1.55f);
                        break;
                    case PartyEventKind.Entered: case PartyEventKind.Moved: case PartyEventKind.Home: botAt = Math.Max(botAt, now + 1.2f); break;
                    case PartyEventKind.Kicked: botAt = Math.Max(botAt, now + 1.9f); break;
                    case PartyEventKind.FirstRow: PayRow(e.Seat, 0); partyAt = Math.Max(partyAt, now + 5); break;
                    case PartyEventKind.SecondRow: PayRow(e.Seat, 1); partyAt = Math.Max(partyAt, now + 5); break;
                    case PartyEventKind.Called: botAt = Math.Max(botAt, now + CallShow + .8f); break;
                    case PartyEventKind.Swept: botAt = Math.Max(botAt, now + 1.6f); break;
                    case PartyEventKind.Hit: case PartyEventKind.Miss: case PartyEventKind.Sunk:
                        shotBy = e.Seat;
                        partyAt = now + ShotShow;
                        botAt = Math.Max(botAt, partyAt + (e.Kind == PartyEventKind.Sunk ? 1.6f : .5f));
                        break;
                    case PartyEventKind.Won: continue;             // Settle bildirir
                }
                cue(e.Seat, PartyCue(e.Kind), PartyText(e));
            }
            return true;
        }

        string PartyText(PartyEvent e) => e.Kind switch
        {
            PartyEventKind.Drawn or PartyEventKind.Marked => e.A.ToString(),
            PartyEventKind.FirstRow => "Birinci çinko!",
            PartyEventKind.SecondRow => "İkinci çinko!",
            PartyEventKind.Tombala => "Tombala!",
            PartyEventKind.FalseClaim => "Boşuna bağırdı",
            PartyEventKind.Rolled => e.A.ToString(),
            PartyEventKind.NoMove => "Oynayacak piyonu yok",
            PartyEventKind.Kicked => $"{(Present(e.B) ? seats[e.B].name : "Rakip")} kırdı",
            PartyEventKind.Home => "Eve girdi",
            PartyEventKind.Laid => $"{e.A}|{e.B}",
            PartyEventKind.Passed => "Pas",
            PartyEventKind.Called => "Blöf!",
            PartyEventKind.Caught or PartyEventKind.Honest => $"{e.A} kart aldı",
            PartyEventKind.Swept => "Yığın kenara",
            PartyEventKind.Emptied => "Eli bitti!",
            PartyEventKind.Pushed or PartyEventKind.Slipped => e.A.ToString(),
            PartyEventKind.RoundWon => $"{e.A}. raunt",
            PartyEventKind.Hit or PartyEventKind.Miss => e.A.ToString(),
            PartyEventKind.Sunk => $"{e.A}|{e.B}",
            _ => ""
        };

        void FillParty(ParlorInfo info, int me)
        {
            info.starter = partyStarter;
            if (tombala != null)
            {
                info.drawn = tombala.Drawn.ToArray();
                info.card = Enumerable.Range(0, n).SelectMany(tombala.CardOf).ToArray();
                info.marks = Enumerable.Range(0, n).SelectMany(tombala.MarksOf).Select(m => m ? 1 : 0).ToArray();
                info.handCounts = Enumerable.Range(0, n).Select(s => Present(s) ? tombala.Count(s) : 0).ToArray();
                info.prizes = (int[])tombala.Prizes.Clone();
                info.muted = tombala.Muted[me];
                info.scores = Enumerable.Range(0, n).Select(tombala.FullRows).ToArray();
            }
            else if (kizma != null)
            {
                info.pawns = Enumerable.Range(0, n).SelectMany(s => Present(s) ? kizma.PawnsOf(s) : Enumerable.Repeat(-2, kizma.Pawns)).ToArray();
                info.variant = kizma.Pawns;
                info.stage = kizma.Rolled ? 1 : 0;
                info.dice = kizma.LastRoll > 0 ? new[] { kizma.LastRoll } : new int[0];
                info.rollSeq = rollSeq;
                info.roller = roller;
                info.legal = kizma.Turn == me ? kizma.Moves() : new int[0];
                info.scores = Enumerable.Range(0, n).Select(kizma.Done).ToArray();
            }
            else if (blof != null)
            {
                info.hand = blof.Hand(me);
                info.handCounts = Enumerable.Range(0, n).Select(blof.Count).ToArray();
                info.stock = blof.PileCount;
                info.rank = blof.Rank;
                info.lastRank = blof.LastRank;
                info.lastSeat = blof.LastSeat;
                info.lastCount = blof.LastCount;
                info.shown = (int[])blof.Shown.Clone();
                info.caller = blof.Caller;
                info.honest = blof.ShownTrue;
                info.emptied = blof.Emptied;
            }
            else if (bilek != null)
            {
                info.lean = (float)bilek.Lean;
                info.power = bilek.Power.Select(p => (float)p).ToArray();
                info.streaks = (int[])bilek.Streak.Clone();
                info.scores = (int[])bilek.Won.Clone();
                info.handNumber = bilek.Round;
                info.clocks = new[] { (float)bilek.Clock, (float)bilek.Wait };
                info.winner = bilek.LastWinner;
            }
            else
            {
                int o = 1 - me;
                info.stage = amiral.Placing ? 0 : 1;
                info.ready = (bool[])amiral.Ready.Clone();
                info.fleet = amiral.Ships(me);
                info.board = amiral.Face(me);
                info.enemy = amiral.Face(o);
                // Rakibin yalnız batan gemilerinin yeri gider; maç bitince hepsi açılır.
                info.wrecks = amiral.Ships(o).Select((spot, k) => amiral.Over || amiral.Sunk(o, k) ? spot : -1).ToArray();
                info.lastTo = amiral.LastCell;
                info.roller = shotBy;
                info.throwSeq = amiral.Shots;
                info.scores = new[] { amiral.Left(0), amiral.Left(1) };
            }
        }
    }
}
