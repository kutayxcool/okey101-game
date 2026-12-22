using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using Okey.Core.Dice;

namespace Okey.Game
{
    // Zar masaları (Büyük Zar, Barbut, Tavla) sunucu tarafı. Zarı sunucu atar; istemciler aynı sonucu fizikle oynatır.
    internal sealed partial class ParlorHost
    {
        const float RollShow = 2.1f;    // zar masada duruncaya kadar beklenen süre
        public const int DiceCueBase = 100;
        static int DiceCue(DiceEventKind kind) => DiceCueBase + (int)kind + 1;

        BuyukZarGame buyuk;
        BarbutGame barbut;
        TavlaGame tavla;
        int rollSeq, roller = -1, lastA, lastB;
        int barbutStarter = -1; // ilk atan avantajlı: ilk oyunda rastgele, sonra her oyunda bir koltuk kayar
        bool marsPaid;

        int RollDie() => random.Next(1, 7);

        void StartDice(float now)
        {
            buyuk = null; barbut = null; tavla = null;
            marsPaid = false;
            roller = -1;
            lastA = lastB = 0;
            var present = Enumerable.Range(0, n).Select(Present).ToArray();
            switch (rules.Game)
            {
                case RoomRules.BuyukZar: buyuk = new BuyukZarGame(RollDie, present); break;
                case RoomRules.Barbut:
                    barbutStarter = BarbutGame.Starter(present, barbutStarter < 0 ? random.Next(n) : barbutStarter + 1);
                    barbut = new BarbutGame(RollDie, present, barbutStarter);
                    break;
                default: tavla = new TavlaGame(RollDie); break;
            }
            DrainDice(now);
        }

        int DiceTurn => buyuk?.Turn ?? barbut?.Turn ?? tavla?.Turn ?? -1;
        bool DiceHandOver => false;
        bool DiceMatchOver => buyuk?.Over == true || barbut?.Over == true || tavla?.Over == true;
        string DiceError => buyuk?.LastError ?? barbut?.LastError ?? tavla?.LastError ?? "Bu hamle yapılamaz.";

        bool HandleDice(int s, Command cmd, float now)
        {
            bool ok;
            switch (cmd.kind)
            {
                case Intent.DiceRoll: ok = buyuk != null ? buyuk.Roll(s) : barbut != null ? barbut.Roll(s) : tavla != null && tavla.Roll(s); break;
                case Intent.DiceMove: ok = tavla != null && tavla.Move(s, cmd.value, cmd.sub); break;
                default: return false;
            }
            if (!ok) { notify(s, DiceError); return false; }
            botAt = Math.Max(botAt, now + BotDelayMin);
            DrainDice(now);
            return true;
        }

        bool TickDice(float now)
        {
            if (DiceMatchOver)
            {
                if (settled) return false;
                PayMars();
                Settle();
                return true;
            }
            int actor = DiceTurn;
            if (actor != trackedActor) { trackedActor = actor; turnStarted = now; }
            if (actor < 0) return false;
            bool timedOut = human(actor) && rules.TurnSeconds > 0 && now - turnStarted > rules.TurnSeconds;
            if (!(IsBot(actor) && now >= botAt) && !timedOut) return false;
            if (buyuk != null) BuyukZarBot.Act(buyuk, actor);
            else if (barbut != null) BarbutBot.Act(barbut, actor);
            else TavlaBot.Act(tavla, actor, timedOut ? Difficulty.Easy : difficulty, random);
            botAt = Math.Max(botAt, now + BotDelayMin + (float)random.NextDouble() * (BotDelayMax - BotDelayMin) * .6f);
            if (timedOut) { notify(actor, "Süren doldu, hamle senin yerine yapıldı."); turnStarted = now; }
            DrainDice(now);
            return true;
        }

        // Mars: kaybeden hiç pul çıkarmadıysa masa bahsini bir kez daha öder.
        void PayMars()
        {
            if (marsPaid || tavla == null || !tavla.Mars || rules.Stake <= 0) return;
            marsPaid = true;
            int loser = tavla.Winners.Length > 0 ? 1 - tavla.Winners[0] : -1;
            if (!Present(loser)) return;
            int pay = Math.Min(wallet[loser], rules.Stake);
            wallet[loser] -= pay;
            net[loser] -= pay;
            pot += pay;
        }

        int[] DiceWinners() => buyuk?.Winners ?? barbut?.Winners ?? tavla?.Winners ?? new int[0];

        void DrainDice(float now)
        {
            var events = buyuk?.TakeEvents() ?? barbut?.TakeEvents() ?? tavla?.TakeEvents() ?? new List<DiceEvent>();
            foreach (var e in events)
            {
                if (e.Kind == DiceEventKind.Rolled)
                {
                    // Her atış istemcide bir fizik atışı başlatır; sonuç masaya düşene kadar botlar bekler.
                    rollSeq++;
                    roller = e.Seat;
                    lastA = e.A;
                    lastB = e.B;
                    botAt = Math.Max(botAt, now + RollShow + .4f);
                }
                if (e.Kind == DiceEventKind.MatchOver) continue;
                cue(e.Seat, DiceCue(e.Kind), e.Message ?? DiceText(e));
            }
        }

        string DiceText(DiceEvent e)
        {
            string who = Present(e.Seat) ? seats[e.Seat].name : "";
            switch (e.Kind)
            {
                case DiceEventKind.Rolled: return e.B > 0 ? $"{e.A}-{e.B}" : e.A.ToString();
                case DiceEventKind.Won: return tavla != null && tavla.Mars ? "Mars!" : "Kazandı";
                case DiceEventKind.Lost: return "Yandı";
                case DiceEventKind.Tie: return "Berabere, yeniden atılacak";
                case DiceEventKind.NoMoves: return "Oynayacak hamle yok";
                case DiceEventKind.Hit: return "Kırdı";
                default: return "";
            }
        }

        void FillDice(ParlorInfo info, int me)
        {
            info.rollSeq = rollSeq;
            info.dice = lastA > 0 ? (lastB > 0 ? new[] { lastA, lastB } : new[] { lastA }) : new int[0];
            info.roller = roller;
            info.eliminated = new bool[n];
            info.rolls = new int[n];
            if (buyuk != null)
            {
                info.handNumber = buyuk.Round;
                for (int s = 0; s < n; s++)
                {
                    info.rolls[s] = buyuk.DieA[s] > 0 ? buyuk.DieA[s] * 10 + buyuk.DieB[s] : 0;
                    info.eliminated[s] = !buyuk.Contenders[s];
                }
            }
            else if (barbut != null)
            {
                info.handNumber = barbut.Throws;
                for (int s = 0; s < n; s++)
                {
                    info.rolls[s] = barbut.LastA[s] > 0 ? barbut.LastA[s] * 10 + barbut.LastB[s] : 0;
                    info.eliminated[s] = barbut.Out[s];
                }
            }
            else if (tavla != null)
            {
                info.stage = (int)tavla.Stage;
                info.points = (int[])tavla.Points.Clone();
                info.bar = (int[])tavla.Bar.Clone();
                info.off = (int[])tavla.Off.Clone();
                info.moves = tavla.Remaining.ToArray();
                for (int s = 0; s < 2 && s < n; s++) info.rolls[s] = tavla.OpeningRoll[s];
                info.mars = tavla.Over && tavla.Mars;
                info.legal = tavla.Turn == me && tavla.Stage == TavlaStage.Moving ? TavlaLegal() : new int[0];
                info.pips = new[] { tavla.Pips(0), tavla.Pips(1) };
            }
        }

        // Yasal hamle araması çift zarda ağırdır; konum değişmedikçe bir kez hesaplanır.
        int legalKey = int.MinValue;
        int[] legalCache = new int[0];
        int[] TavlaLegal()
        {
            int key = tavla.Turn * 7919 + tavla.Remaining.Length * 104729 + tavla.Bar[0] * 31 + tavla.Bar[1] * 37 + tavla.Off[0] * 41 + tavla.Off[1] * 43;
            foreach (int p in tavla.Points) key = key * 31 + p;
            foreach (int r in tavla.Remaining) key = key * 13 + r;
            if (key == legalKey) return legalCache;
            legalKey = key;
            return legalCache = tavla.LegalMoves().Select(m => EncodeMove(m.From, m.To, m.Die)).ToArray();
        }

        // Tavla hamlesi istemciye tek sayı olarak gider: kaynak*1000 + (hedef+2)*10 + zar.
        public static int EncodeMove(int from, int to, int die) => from * 1000 + (to + 2) * 10 + die;
        public static (int from, int to, int die) DecodeMove(int v) => (v / 1000, v / 10 % 100 - 2, v % 10);
    }
}
