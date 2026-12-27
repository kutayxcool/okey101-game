using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Kavgadan sonrası ve pusu: bayılan yerde yatar, kalkar, yerine döner ya da kaçar. Siyah İnci'nin adamı arkadan yetişir.
    internal sealed partial class CityFight
    {
        enum Mode { Down, Rise, Flee, Home }

        sealed class Rested
        {
            public Folk F;
            public FightMark Mark;
            public Mode Now;
            public float T, Y, Stay, Turn, Began;
            public Transform Stars, Pocket;
            public bool Own;        // gövde bizim: işi bitince kaldırılır
            public Vector3 Home;
        }

        readonly List<Rested> rest = new();
        /// <summary>Yerde yatan ya da dönen var mı? (Sınama için.)</summary>
        internal bool Settling => rest.Count > 0;
        /// <summary>Cebine bakılabilecek adamın yeri.</summary>
        internal Transform Down { get { foreach (var r in rest) if (r.Pocket) return r.Pocket; return null; } }

        void Fell(Side s, bool ran)
        {
            var kind = s.Mark ? s.Mark.Kind : FoeKind.Passer;
            var r = new Rested { F = s.Body, Mark = s.Mark, Y = s.Y, Now = ran ? Mode.Flee : Mode.Down, Own = kind is FoeKind.Pearl or FoeKind.Ambush, Stay = kind is FoeKind.Pearl or FoeKind.Ambush ? 14 : 7 };
            if (s.Mark && s.Mark.Home != null) r.Home = s.Mark.Home();
            rest.Add(r);
            if (ran) return;
            Sound(CitySounds.Thud, .8f, sides.IndexOf(s));
            r.Stars = Group(transform, "Yıldızlar", Vector3.zero);
            BrawlGear.Stars(r.Stars);
            foreach (var c in r.Stars.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(r.Stars, StreetBuilder.Outside);
            if (r.Own) Pocket(r, s.Mark.Who, kind == FoeKind.Ambush);
        }

        // Yalnız İnci'nin adamının cebine bakılır.
        void Pocket(Rested r, int man, bool thug)
        {
            if (!S.CanLoot(man, thug)) return;
            r.Pocket = Group(transform, "Cep", Vector3.zero);
            var hit = r.Pocket.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .35f, 0);
            hit.size = new Vector3(1.0f, .8f, 1.9f);
            var act = r.Pocket.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Ceplerini karıştır";
            act.Hold = () => 1.1f;
            act.Use = () =>
            {
                var (money, packs) = S.Loot(man, thug, UnityEngine.Random.value);
                ScreenSound.Play("kasa", .8f);
                runner.MoneyChanged();
                CareerMode.Save();
                runner.Ui.Toast(packs > 0 ? $"Cebinden {Interface.Cash(money)} ve {packs} paket mal çıktı." : $"Cebinden {Interface.Cash(money)} çıktı.");
                Debug.Log($"OKEY cep {money} {packs}");
                if (r.Pocket) Destroy(r.Pocket.gameObject);
            };
        }

        // Kazanan ya da kavgadan ayrılan yerine yürür; sahibi yürütüyorsa hemen ona bırakılır.
        void Return(Side s)
        {
            if (!s.Mark) return;
            var kind = s.Mark.Kind;
            if (kind == FoeKind.Ambush) { rest.Add(new Rested { F = s.Body, Mark = s.Mark, Y = s.Y, Now = Mode.Flee, Own = true }); return; }
            if (s.Mark.Home == null) { s.Mark.Hold(false); return; }
            rest.Add(new Rested { F = s.Body, Mark = s.Mark, Y = s.Y, Now = Mode.Home, Home = s.Mark.Home() });
        }

        void After(float dt)
        {
            for (int i = rest.Count - 1; i >= 0; i--)
            {
                var r = rest[i];
                if (r.F == null || !r.F.Frame) { Drop(r); rest.RemoveAt(i); continue; }
                r.T += dt;
                if (Live(r, dt)) continue;
                Drop(r);
                if (r.Own) r.F.Free();
                else { Rest(r.F); if (r.Mark) r.Mark.Hold(false); }
                rest.RemoveAt(i);
            }
        }

        static void Drop(Rested r)
        {
            if (r.Stars) Destroy(r.Stars.gameObject);
            if (r.Pocket) Destroy(r.Pocket.gameObject);
        }

        bool Live(Rested r, float dt)
        {
            var frame = r.F.Frame;
            float yaw = frame.localEulerAngles.y;
            if (r.T == dt) (r.Began, r.Turn) = (yaw, r.Now == Mode.Down ? Room(r, yaw) : yaw);
            switch (r.Now)
            {
                case Mode.Down:
                case Mode.Rise:
                    // Sırtüstü devrilir; kalkarken önce doğrulur.
                    bool up = r.Now == Mode.Rise;
                    float k = up ? 1 - Mathf.SmoothStep(0, 1, r.T / .9f) : Mathf.Clamp01(r.T / .5f);
                    if (!up) { k *= k; if (r.T is > .5f and < .8f) k -= .05f * Mathf.Sin((r.T - .5f) / .3f * Mathf.PI); }
                    var p = frame.localPosition;
                    frame.localPosition = new Vector3(p.x, r.Y + .15f * k, p.z);
                    frame.localRotation = Quaternion.Euler(0, up ? r.Turn : Mathf.LerpAngle(r.Began, r.Turn, r.T / .4f), 0) * Quaternion.Euler(-88 * k, 0, 0);
                    r.F.Hands = up ? FolkHands.Chin : FolkHands.Wide;
                    r.F.LeftGoal = r.F.RightGoal = null;
                    (r.F.Mood, r.F.Look, r.F.Bend) = (-1, null, 0);
                    r.F.Tick(dt, 0);
                    if (r.Stars) r.Stars.SetPositionAndRotation(r.F.HeadTop + Vector3.up * .28f, Quaternion.Euler(0, Time.time * 230, 0));
                    if (r.Pocket) r.Pocket.SetPositionAndRotation(frame.position + frame.up * .85f + Vector3.down * .15f, Quaternion.Euler(0, frame.parent.eulerAngles.y + r.Turn, 0));
                    if (!up && r.T > r.Stay) { (r.Now, r.T) = (Mode.Rise, 0); Drop(r); }
                    else if (up && r.T > .9f)
                    {
                        frame.localRotation = Quaternion.Euler(0, r.Turn, 0);
                        frame.localPosition = new Vector3(p.x, r.Y, p.z);
                        (r.Now, r.T) = (r.Own || r.Mark && r.Mark.Kind == FoeKind.Passer && r.Mark.Timid ? Mode.Flee : Mode.Home, 0);
                        if (r.Now == Mode.Home && (!r.Mark || r.Mark.Home == null)) return false;
                    }
                    return true;

                case Mode.Flee:
                    r.F.Hands = FolkHands.Up;
                    r.F.Mood = -1;
                    var me = Here;
                    var from = new Vector2(frame.localPosition.x, frame.localPosition.z);
                    var away = from - new Vector2(me.x, me.z);
                    float turn = Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg, far = away.magnitude;
                    // Önce dosdoğru, yol kapalıysa yanlara sapar.
                    foreach (float side in turns)
                    {
                        float a = (turn + side) * Mathf.Deg2Rad;
                        if (!Fits(from + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .7f, r.Y, out _)) continue;
                        turn += side;
                        break;
                    }
                    Step(r, turn, 4.4f, dt);
                    var d = frame.position - HouseMode.Eye.transform.position;
                    return r.T < 5 || r.T < 16 && far < 60 && (r.Own || far < 26) && Vector3.Angle(HouseMode.Eye.transform.forward, d) < 58;

                default:
                    var to = new Vector2(r.Home.x - frame.localPosition.x, r.Home.z - frame.localPosition.z);
                    if (to.magnitude < .12f) return false;
                    bool dark = Vector3.Angle(HouseMode.Eye.transform.forward, frame.position - HouseMode.Eye.transform.position) > 62;
                    if (r.T > 12 || r.T > 1.5f && dark) { frame.localPosition = r.Home; return false; }
                    r.F.Hands = FolkHands.Swing;
                    Step(r, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, Mathf.Min(1.5f, to.magnitude * 4), dt);
                    return true;
            }
        }

        static readonly float[] falls = { 0, 30, -30, 60, -60, 90, -90, 125, -125, 180 }, turns = { 0, 35, -35, 70, -70, 105, -105 };

        // Sırtüstü devrileceği yönde boy kadar yer arar: duvarın içine düşülmez.
        float Room(Rested r, float yaw)
        {
            const float Tall = 1.95f;
            var at = r.F.Frame.position + Vector3.up * .35f;
            float best = yaw, most = -1;
            foreach (float side in falls)
            {
                var back = r.F.Frame.parent.rotation * Quaternion.Euler(0, yaw + side, 0) * Vector3.back;
                float free = Tall;
                int n = Physics.SphereCastNonAlloc(at, .22f, back, hits, Tall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (hits[i].collider.transform != HouseMode.Walker.transform) free = Mathf.Min(free, hits[i].distance);
                if (free >= Tall) return yaw + side;
                if (free > most) (most, best) = (free, yaw + side);
            }
            return best;
        }

        void Step(Rested r, float yaw, float speed, float dt)
        {
            var frame = r.F.Frame;
            float now = Mathf.MoveTowardsAngle(frame.localEulerAngles.y, yaw, dt * 520), a = now * Mathf.Deg2Rad;
            var from = new Vector2(frame.localPosition.x, frame.localPosition.z);
            var at = Slide(from, from + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (speed * dt), ref r.Y);
            frame.localRotation = Quaternion.Euler(0, now, 0);
            frame.localPosition = new Vector3(at.x, Mathf.Lerp(frame.localPosition.y, r.Y, 1 - Mathf.Exp(-12 * dt)), at.y);
            r.F.Tick(dt, (at - from).magnitude / Mathf.Max(dt, .001f));
        }

        // ---------- Pusu ----------

        const float ChaseFor = 34, Rush = 3.75f;
        readonly List<Vector3> trail = new();
        Folk thug;
        FightMark thugMark;
        float thugAt, thugSpeed, rolled = -1;
        bool shouted;
        /// <summary>Sınama: pusu hemen kurulur.</summary>
        internal bool Trap;
        internal Folk Thug => thug;
        internal string Track => $"iz {trail.Count}, serbest {Free}, yer {Here}, son {(trail.Count > 0 ? (trail[0] - Here).magnitude : 0):F1} m";

        void Ambush(float dt)
        {
            var me = Here;
            bool walking = Free && Mathf.Abs(me.y) < 14;
            // İz: oyuncunun geçtiği yer. Gelen adam oradan yürür, duvardan geçmez.
            if (trail.Count > 0 && (trail[^1] - me).sqrMagnitude > 30) trail.Clear();
            if (walking && (trail.Count == 0 || (trail[^1] - me).sqrMagnitude > .8f)) trail.Add(me);
            if (thug == null && trail.Count > 46) trail.RemoveAt(0);
            if (thug != null) { Chase(me, dt, walking); return; }
            float now = S.Data.day * 1440 + S.Data.minute;
            if (rolled < 0 || now < rolled) rolled = now;
            if (!Trap && now - rolled < 6) return;
            float passed = Mathf.Min(30, now - rolled) / 60;
            rolled = now;
            if (!Trap && (!walking || HouseHud.Paused || S.Wanted > 0 ||  UnityEngine.Random.value * 100 > S.AmbushOdds * passed)) return;
            // On beş adım geriden, bakılmayan bir yerden çıkar.
            for (int i = 0; i < trail.Count - 13; i++)
            {
                var world = transform.TransformPoint(trail[i]);
                var eye = HouseMode.Eye.transform;
                float far = (trail[i] - me).magnitude;
                if (far is < 11 or > 40 || Vector3.Angle(eye.forward, world - eye.position) < 62) continue;
                trail.RemoveRange(0, i);
                Spring(trail[0]);
                return;
            }
        }

        void Spring(Vector3 at)
        {
            Trap = false;
            int man = S.AmbushMan, seed = UnityEngine.Random.Range(0, 999);
            var f = thug = CityPearl.Thug(transform, seed & 255);
            if (f == null) return;
            f.Frame.localPosition = at;
            f.Frame.localRotation = Quaternion.LookRotation(new Vector3(Here.x - at.x, 0, Here.z - at.z) + Vector3.forward * .001f);
            thugMark = FightMark.Put(f, FoeKind.Ambush, man, "Siyah İnci'nin adamı", S.AmbushLevel);
            thugMark.Gear = S.AmbushLevel >= 4 ? FightGear.Bat : S.AmbushLevel == 3 && seed % 2 == 0 ? FightGear.Slipper : FightGear.Fists;
            thugMark.Seed = seed & 255;
            (thugAt, thugSpeed, shouted) = (Time.time, 1.5f, false);
            Debug.Log($"OKEY pusu {(at - Here).magnitude:F0} m seviye {thugMark.Level}");
        }

        void Chase(Vector3 me, float dt, bool walking)
        {
            if (!thug.Frame) { thug = null; return; }
            var frame = thug.Frame;
            float far = (frame.localPosition - me).magnitude;
            if (FightMark.Holds(thug)) { thug = null; return; }
            // Araca binen, içeri giren ya da uzaklaşan kurtulur.
            if (!walking && !HouseHud.Paused && !CityBins.Inside || far > 48 || Time.time > thugAt + ChaseFor)
            {
                rest.Add(new Rested { F = thug, Mark = thugMark, Y = frame.localPosition.y, Now = Mode.Flee, Own = true });
                S.AmbushMissed();
                thug = null;
                return;
            }
            if (HouseHud.Paused) return;
            if (far < 9 && !shouted)
            {
                shouted = true;
                runner.Ui.Toast($"Siyah İnci'nin adamı: “{Lang.T(S.Grudge > 0 ? "Polise ötmek neymiş, gösteririm sana!" : "Burada mal satmak neymiş, gösteririm sana!")}”");
                runner.Ui.Comic("!", "FF4A3A", high: true);
                ScreenSound.Play("klik", .9f);
            }
            while (trail.Count > 1 && (trail[0] - frame.localPosition).sqrMagnitude < .5f) trail.RemoveAt(0);
            var goal = far < 3 || trail.Count == 0 ? me : trail[0];
            var d = new Vector3(goal.x - frame.localPosition.x, 0, goal.z - frame.localPosition.z);
            thugSpeed = Mathf.MoveTowards(thugSpeed, far < 16 ? Rush : 2.4f, dt * 4);
            if (d.sqrMagnitude > .01f)
            {
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(d), dt * 480);
                var p = Vector3.MoveTowards(frame.localPosition, new Vector3(goal.x, frame.localPosition.y, goal.z), thugSpeed * dt);
                p.y = Mathf.MoveTowards(p.y, Ground(new Vector2(p.x, p.z), p.y, out float y) ? y : goal.y, dt * 3);
                frame.localPosition = p;
            }
            thug.Look = HouseMode.Eye.transform.position;
            thug.Mood = -1;
            thug.Tick(dt, thugSpeed);
            if (far < 1.9f) { var m = thugMark; thug = null; Start(m); }
        }
    }
}
