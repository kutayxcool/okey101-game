using System;
using System.Linq;
using System.Threading.Tasks;
using Okey.Core;
using Okey.Core.Sport;

namespace Okey.Game
{
    // Dart ve bilardonun sunucu tarafı. Atışın yerini ve vuruşun ayarını istemci bildirir; sayıyı, topların
    // yolunu ve kuralları sunucu hesaplar. İstemciler aynı vuruşu aynı kodla yeniden hesaplayıp oynatır.
    internal sealed partial class ParlorHost
    {
        public const int DartCueBase = 300, PoolCueBase = 340;
        public const float VisitPause = 2.1f, LegPause = 4f, StrokeTime = .45f, RestTime = .7f;

        DartGame dart;
        PoolGame pool;
        int firstSeat = -1, throwSeq, aim;
        float sportAt;
        bool lining; // bot yerine yürüyor, vuracağı yön belli
        PoolPlan plan;
        Task<PoolPlan> planning;

        bool IsSport => RoomRules.IsSportGame(rules.Game);
        int Level => rules.Skill >= 0 ? rules.Skill : rules.Game == RoomRules.Dart ? DartBot.LevelFor(difficulty) : PoolBot.LevelFor(difficulty);

        void StartSport(float now)
        {
            // Botlara karşı tek insan varsa ilk maça o başlar; sonra başlayan her maçta değişir.
            int people = Enumerable.Range(0, n).Count(human);
            firstSeat = firstSeat >= 0 ? (firstSeat + 1) % n : people == 1 ? Enumerable.Range(0, n).First(human) : random.Next(n);
            planning = null;
            lining = false;
            aim = 0;
            if (rules.Game == RoomRules.Dart) dart = new DartGame(n, rules.DartStart, rules.DartLegs, firstSeat);
            else pool = new PoolGame(random, (PoolVariant)rules.PoolVariant, firstSeat);
            sportAt = now + 2.2f;
        }

        int SportTurn => dart != null ? dart.Stage == DartStage.Throwing ? dart.Turn : -1 : pool != null && pool.Stage == PoolStage.Aiming ? pool.Turn : -1;
        bool SportOver => dart?.Stage == DartStage.MatchOver || pool?.Stage == PoolStage.MatchOver;
        int[] SportWinners() => dart != null ? new[] { dart.Winner } : pool != null ? new[] { pool.Winner } : new int[0];

        bool HandleSport(int s, Command cmd, float now)
        {
            bool ok;
            int[] a = cmd.ids ?? new int[0];
            switch (cmd.kind)
            {
                case Intent.DartThrow when dart != null && a.Length == 2:
                    ok = dart.Throw(s, a[0] / 100.0, a[1] / 100.0);
                    if (ok) Thrown(now);
                    break;
                case Intent.PoolAim when pool != null:
                    // Yalnız görüntü içindir: rakibin ıstakası döner.
                    if (pool.Stage != PoolStage.Aiming || s != pool.Turn || aim == cmd.value) return false;
                    aim = cmd.value;
                    return true;
                case Intent.PoolPlace when pool != null && a.Length == 2:
                    ok = pool.Place(s, a[0] * PoolTable.Unit, a[1] * PoolTable.Unit);
                    break;
                case Intent.PoolShoot when pool != null && a.Length == 4:
                    ok = pool.Shoot(s, new PoolShot(a[0], a[1], a[2], a[3]));
                    if (ok) Shot(now, 0);
                    break;
                case Intent.SportResign:
                    ok = pool != null ? pool.Resign(s) : false;
                    break;
                default: return false;
            }
            if (!ok) { notify(s, dart != null ? dart.LastError : pool?.LastError ?? "Şimdi olmaz."); return false; }
            DrainSport();
            return true;
        }

        void Thrown(float now)
        {
            throwSeq++;
            sportAt = now + (dart.Stage == DartStage.VisitOver ? dart.LegWon ? LegPause : VisitPause : 1f + (float)random.NextDouble() * .6f);
        }

        // Vuruşun süresi bellidir: toplar durana kadar sıra ilerlemez.
        void Shot(float now, float stroke)
        {
            aim = pool.Shot.Angle;
            lining = false;
            sportAt = now + stroke + (float)pool.Run.Duration + RestTime;
        }

        bool TickSport(float now)
        {
            if (SportOver)
            {
                if (settled) return false;
                Settle();
                return true;
            }
            int actor = SportTurn;
            if (actor != trackedActor) { trackedActor = actor; turnStarted = now; }
            bool late = actor >= 0 && human(actor) && rules.TurnSeconds > 0 && now - turnStarted > rules.TurnSeconds;
            return dart != null ? TickDart(now, actor, late) : TickPool(now, actor, late);
        }

        bool TickDart(float now, int actor, bool late)
        {
            if (dart.Stage == DartStage.VisitOver)
            {
                if (now < sportAt) return false;
                dart.Next();
                sportAt = now + 1.5f;
                DrainSport();
                return true;
            }
            if (!IsBot(actor) && !late || now < sportAt) return false;
            var (x, y) = DartBot.Throw(dart, late ? 0 : Level, random);
            dart.Throw(actor, x, y);
            if (late) { notify(actor, "Süren doldu, ok senin yerine atıldı."); turnStarted = now; }
            Thrown(now);
            DrainSport();
            return true;
        }

        bool TickPool(float now, int actor, bool late)
        {
            if (pool.Stage == PoolStage.Rolling)
            {
                if (now < sportAt) return false;
                pool.Settle();
                sportAt = now + .9f;
                planning = null;
                DrainSport();
                return true;
            }
            if (!IsBot(actor) && !late) { planning = null; lining = false; return false; }
            if (lining)
            {
                if (now < sportAt) return false;
                if (!pool.Shoot(actor, plan.Shot)) { lining = false; planning = null; return false; }
                Shot(now, StrokeTime);
                DrainSport();
                return true;
            }
            if (planning == null)
            {
                int level = late ? 0 : Level, seed = random.Next();
                var game = pool;
                planning = Task.Run(() => PoolBot.Choose(game, level, new Random(seed)));
                if (late) notify(actor, "Süren doldu, vuruş senin yerine yapılıyor.");
                return false;
            }
            if (!planning.IsCompleted || now < sportAt) return false;
            plan = planning.Status == TaskStatus.RanToCompletion ? planning.Result : new PoolPlan(false, 0, 0, new PoolShot(random.Next(PoolShot.FullTurn), 400, 0, 0));
            planning = null;
            if (pool.InHand && plan.Placed) pool.Place(actor, plan.X, plan.Y);
            // Önce masanın çevresinden dolaşıp eğilir, sonra vurur.
            aim = plan.Shot.Angle;
            lining = true;
            sportAt = now + (late ? .8f : 2f + (float)random.NextDouble() * 1.1f);
            return true;
        }

        void DrainSport()
        {
            if (dart != null)
                foreach (var e in dart.TakeEvents())
                    if (e.Kind != DartEventKind.MatchOver) cue(e.Seat, DartCueBase + (int)e.Kind + 1, e.Kind == DartEventKind.Thrown ? e.Value + "|" + e.Message : e.Message);
            if (pool != null)
                foreach (var e in pool.TakeEvents())
                    if (e.Kind != PoolEventKind.MatchOver) cue(e.Seat, PoolCueBase + (int)e.Kind + 1, e.Kind == PoolEventKind.Potted ? e.Value.ToString() : e.Message);
        }

        void FillSport(ParlorInfo info)
        {
            info.starter = firstSeat;
            info.level = Level;
            if (dart != null)
            {
                info.stage = (int)dart.Stage;
                info.turnSeat = dart.Stage == DartStage.MatchOver ? -1 : dart.Turn;
                info.scores = (int[])dart.Score.Clone();
                info.legs = (int[])dart.Legs.Clone();
                info.legsToWin = dart.LegsToWin;
                info.handNumber = dart.Leg;
                info.average = Enumerable.Range(0, n).Select(s => (int)Math.Round(dart.Average(s) * 10)).ToArray();
                info.best = (int[])dart.Best.Clone();
                info.throwSeq = throwSeq;
                info.visitStart = dart.VisitStart;
                info.busted = dart.Busted;
                info.legWon = dart.LegWon;
                info.darts = dart.Visit.SelectMany(h => new[] { (int)Math.Round(h.X * 100), (int)Math.Round(h.Y * 100), h.Number, h.Times }).ToArray();
                return;
            }
            info.stage = (int)pool.Stage;
            info.variant = (int)pool.Variant;
            info.turnSeat = pool.Stage == PoolStage.MatchOver ? -1 : pool.Turn;
            info.balls = (int[])pool.Balls.Clone();
            info.groups = pool.Groups.Select(g => (int)g).ToArray();
            info.scores = (int[])pool.Points.Clone();
            info.inHand = pool.InHand;
            info.breaking = pool.Breaking;
            info.foul = pool.Foul;
            info.shotSeq = pool.ShotSeq;
            info.shot = new[] { pool.Shot.Angle, pool.Shot.Power, pool.Shot.Side, pool.Shot.Top };
            info.aim = aim;
            info.lining = lining;
            info.ending = pool.Ending;
        }
    }
}
