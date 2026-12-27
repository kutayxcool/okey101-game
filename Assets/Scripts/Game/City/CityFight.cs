using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    internal enum FightEnd { Won, Lost, Fled }

    /// <summary>Sataşılabilen kişi. Kavga sürerken gövdeyi CityFight yürütür, sahibi dokunmaz.</summary>
    internal sealed class FightMark : MonoBehaviour
    {
        static readonly HashSet<Folk> held = new();
        static readonly List<FightMark> marks = new();
        internal Folk F;
        internal FoeKind Kind;
        internal int Who, Level, Seed;
        /// <summary>Kimin yayası: −1 bizim, değilse arkadaşın sırası.</summary>
        internal int From = -1;
        internal string Name;
        internal FightGear Gear;
        /// <summary>Yarı canına inince kavgayı bırakıp kaçar.</summary>
        internal bool Timid;
        internal Func<bool> Can;
        internal Func<Vector3> Home;                 // kavgadan sonra döneceği yer, şehrin uzayında; null: sahibi yürütür
        internal Action Began;
        internal Action<FightEnd> Done;

        internal static FightMark Put(Folk f, FoeKind kind, int who, string name, int level)
        {
            var m = f.Frame.gameObject.AddComponent<FightMark>();
            (m.F, m.Kind, m.Who, m.Name, m.Level) = (f, kind, who, name, Mathf.Clamp(level, 1, 5));
            marks.Add(m);
            return m;
        }

        internal static FightMark Find(FoeKind kind, int who, int from)
        {
            foreach (var m in marks) if (m && m.Kind == kind && m.Who == who && m.F != null && m.F.Frame && (kind is not (FoeKind.Passer or FoeKind.Officer) || m.From == from)) return m;
            return null;
        }

        internal static bool Holds(Folk f) => held.Count > 0 && held.Contains(f);
        internal void Hold(bool on) { if (on) held.Add(F); else held.Remove(F); }
        void OnDestroy() { held.Remove(F); marks.Remove(this); }
    }

    /// <summary>
    /// Sokak kavgası: herkese F basılı tutularak sataşılır, oyuncu kavga boyunca serbestçe yürür. Kuralları StreetFight.cs'te, sokağa ve cebe
    /// etkisi CareerState.Fight.cs'tedir; kollar ve duruşlar CityFight.Pose.cs'te, bayılan ve pusu CityFight.After.cs'tedir.
    /// </summary>
    internal sealed partial class CityFight : MonoBehaviour
    {
        internal static CityFight Current { get; private set; }
        internal static bool On => Current && Current.fight != null;
        /// <summary>Dövüştüğümüz arkadaş; yoksa −1. Adı zaten can çubuğunda yazar.</summary>
        internal static int Against => On ? Current.sides[1].Member : -1;
        static CareerState S => CareerMode.State;
        const float DareFor = .45f, Escape = 17, Flight = 17;

        internal sealed class Side
        {
            public Fighter F;
            public Folk Body;
            public FightMark Mark;
            public float Y, Speed, Look, Hurt, Blink;
            public Vector2 Push;
            public Transform Stars, Stain, Held;
            public FightGear Shown;
            public FightMove? Was;
            public int Arm = 1, Member = -1;
        }

        CareerRunner runner;
        StreetFight fight;
        readonly List<Side> sides = new();
        Fighter me;
        FightMark aim;
        float dare, health = StreetFight.Full, healthAt, began, hopeless;
        bool struck, seen;
        /// <summary>Bakılan kişinin yanında çıkan kısa yazı.</summary>
        internal string Offer { get; private set; }
        internal StreetFight Now => fight;
        internal Side Foe => sides.Count > 1 ? sides[1] : null;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            Current = Group(root, "Kavga", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityFight>();
            Current.runner = runner;
        }

        // ---------- Sataşma ----------

        static readonly RaycastHit[] hits = new RaycastHit[24];

        bool Free => CareerMode.Active && !HouseHud.Paused && !runner.Phone.IsOpen && !CareerMode.AtTable && CityRides.Riding == null && !CityBins.Inside && !HouseInteraction.Idle
            && HouseInteraction.Instance is { Busy: false } && HouseMode.Walker && HouseMode.Walker.isActiveAndEnabled && HouseMode.Walker.InputEnabled;

        void Aim(float dt)
        {
            FightMark found = null;
            if (Free)
            {
                var eye = HouseMode.Eye.transform;
                int n = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, 2.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (hits[i].distance >= best || hits[i].collider.transform == HouseMode.Walker.transform) continue;
                    var m = hits[i].collider.GetComponentInParent<FightMark>();
                    if (!m && hits[i].collider.isTrigger) continue;
                    (best, found) = (hits[i].distance, m);
                }
                // Arkadaşın kavga ettiği kişiye yardım için vurulur.
                if (found && (FightMark.Holds(found.F) ? ShadowOf(found) == null : found.Can?.Invoke() == false)) found = null;
                // Yerde yatan arkadaşa sataşılmaz.
                if (found && found.Kind == FoeKind.Friend && friends.TryGetValue(found.Who, out var lying) && lying.Down > 0) found = null;
            }
            if (found != aim) dare = 0;
            aim = found;
            Offer = aim ? FightMark.Holds(aim.F) ? "[F] basılı tut: yardım et" : aim.Kind == FoeKind.Coach ? "[F] basılı tut: antrenman" : "[F] basılı tut: sataş" : null;
            if (!aim) return;
            bool hold = Daring ?? Keyboard.current is { } k && k.fKey.isPressed;
            dare = hold ? dare + dt : 0;
            if (dare > 0) HouseHud.Progress(dare / DareFor);
            if (dare >= DareFor) Start(aim);
        }

        /// <summary>Sınama: F basılı tutuluyor.</summary>
        internal bool? Daring;

        // ---------- Başlangıç ve son ----------

        Vector3 Here => transform.InverseTransformPoint(HouseMode.Walker.transform.position);

        /// <summary>called: kavgayı arkadaş başlattı.</summary>
        internal void Start(FightMark foe, bool called = false)
        {
            if (fight != null || !foe || foe.F == null || !foe.F.Frame) return;
            var aid = ShadowOf(foe);
            bool friend = foe.Kind == FoeKind.Friend, own = !friend && aid == null;
            var p = Here;
            var at = transform.InverseTransformPoint(foe.F.Frame.position);
            float to = Mathf.Atan2(p.x - at.x, p.z - at.z) * Mathf.Rad2Deg;
            // Az önceki kavganın yarası geçmeden yenisine eksik canla girilir.
            int have = Mathf.RoundToInt(Mathf.Min(StreetFight.Full, health + (Time.time - healthAt) * 2));
            if (foe.Kind == FoeKind.Coach) have = StreetFight.Full;
            me = new Fighter(0, p.x, p.z, 0, have);
            var him = new Fighter(1, at.x, at.z, to);
            if (own) him.Brain = new FightBrain(foe.Level, new System.Random(Environment.TickCount));
            else him.Away = true;
            helping = aid?.Owner ?? -1;
            left = false;
            fight = new StreetFight(me, him) { Clear = Open };
            if (own && foe.Gear != FightGear.Fists) fight.Pick(1, foe.Gear);
            if (own) { foe.Hold(true); foe.Began?.Invoke(); }
            if (friend && !called) Post(Word.Dare, foe.Who, false, have);
            sides.Clear();
            sides.Add(new Side { F = me, Y = p.y });
            sides.Add(new Side { F = him, Body = foe.F, Mark = foe, Y = at.y, Look = foe.F.Frame.localEulerAngles.y, Member = friend ? foe.Who : -1 });
            (told, toldFoe, foeMove, said) = (0, 0, null, default);
            (dare, aim, Offer, struck, seen, began, hopeless) = (0, null, null, false, false, Time.time, 0);
            later.Clear();
            HouseHud.Progress(0);
            HouseHud.SetPrompt("");
            HouseVices.Current?.PutAway(); // sigara ve bardak cebe
            Arms(true);
            runner.Ui.FightShow(foe.Name, foe.Kind == FoeKind.Coach);
            ScreenSound.Play("klik", .7f);
            Debug.Log($"OKEY kavga {foe.Kind} {foe.Name} seviye {foe.Level} can {have}");
        }

        bool left;      // karşı taraf ayrıldı: ona haber gitmez

        void Finish(FightEnd end)
        {
            if (fight == null) return;
            bool aided = sides[1].F.Away && sides[1].Member < 0;
            if (sides[1].Body != null && sides[1].Body.Frame) Report(true);
            if (end == FightEnd.Fled && !left && sides[1].Member >= 0) Post(Word.End, sides[1].Member, false, 0);
            HouseWalker.Fight = 1;
            var foe = sides[1];
            var kind = foe.Mark ? foe.Mark.Kind : FoeKind.Passer;
            if (kind != FoeKind.Coach) (health, healthAt) = (Mathf.Max(20, me.Health), Time.time);
            fight = null;
            Arms(false);
            runner.Ui.FightHide();
            foreach (var s in sides) Clean(s);
            Debug.Log($"OKEY kavga bitti {kind} {end} can {me.Health} süre {Time.time - began:F0}");
            helping = -1;
            // Yardım eden için kavganın sonucu yoktur: kişi arkadaşın kavgasındadır.
            if (aided) return;
            if (end != FightEnd.Fled) S.FightDone(kind, end == FightEnd.Won);
            var mark = foe.Mark;
            if (foe.Body != null && foe.Body.Frame && kind != FoeKind.Friend)
            {
                if (end == FightEnd.Won) Fell(foe, foe.F.Health > 0);
                else Return(foe);
            }
            if (mark) mark.Done?.Invoke(end);
            if (end == FightEnd.Lost && kind != FoeKind.Coach) StartCoroutine(Drop(kind));
            else if (kind != FoeKind.Coach) CareerMode.Save();
        }

        void OnDisable()
        {
            if (falling > 0 && HouseMode.Walker) (falling, HouseMode.Walker.InputEnabled) = (0, true);
            if (fight == null) return;
            HouseWalker.Fight = 1;
            fight = null;
            Arms(false);
            foreach (var s in sides) { Clean(s); if (s.Mark && !s.F.Away) s.Mark.Hold(false); }
            if (runner && runner.Ui != null) runner.Ui.FightHide();
        }

        // ---------- Akış ----------

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) { if (fight != null) Finish(FightEnd.Fled); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f);
            After(dt);
            Shadows(dt);
            if (fight == null) { Aim(dt); Ambush(dt); return; }
            if (HouseHud.Paused) return;
            // Kapıdan geçen, araca binen, ışınlanan ya da memura yakalanan kavgadan çıkmıştır.
            var foe = sides[1];
            if (foe.Body == null || !foe.Body.Frame || !Free || (sides[0].Body == null && Mathf.Abs(Here.y - sides[0].Y) > 8)) { Finish(FightEnd.Fled); return; }
            Run(dt);
        }

        Vector2[] from = new Vector2[2];
        (FightGear gear, int shots)[] had = new (FightGear, int)[2];

        void Run(float dt)
        {
            var p = Here;
            var ahead = transform.InverseTransformDirection(HouseMode.Eye.transform.forward);
            (me.X, me.Z, me.Yaw, sides[0].Y) = (p.x, p.z, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, p.y);
            Keys();
            if (sides[1].F.Away)
            {
                var t = sides[1].Body.Frame;
                var there = transform.InverseTransformPoint(t.position);
                (sides[1].F.X, sides[1].F.Z, sides[1].F.Yaw, sides[1].Y) = (there.x, there.z, t.eulerAngles.y - transform.eulerAngles.y, there.y);
            }
            if (from.Length < sides.Count) (from, had) = (new Vector2[sides.Count], new (FightGear, int)[sides.Count]);
            for (int i = 0; i < sides.Count; i++) (from[i], had[i]) = (new Vector2(sides[i].F.X, sides[i].F.Z), (sides[i].F.Gear, sides[i].F.Shots));
            fight.Tick(dt);
            for (int i = 0; i < sides.Count; i++)
            {
                var s = sides[i];
                if (s.F.Now != s.Was)
                {
                    s.Was = s.F.Now;
                    if (s.Was is { } move)
                    {
                        if (move is FightMove.Jab or FightMove.Heavy) s.Arm = move == FightMove.Heavy ? 1 : -s.Arm;
                        Sound(CitySounds.Swipe, i == 0 ? .30f : .22f, i);
                        if (i == 0) Tell(move);
                    }
                }
                if (had[i].shots > 0 && s.F.Shots < had[i].shots)
                {
                    if (i == 0) S.SpendGear(had[i].gear);
                    Toss(i, had[i].gear);
                }
            }
            while (fight.Hits.Count > 0)
            {
                var h = fight.Hits.Dequeue();
                float wait = h.Move == FightMove.Throw ? Vector2.Distance(from[h.From], from[h.To]) / Flight : 0;
                later.Add((Time.time + wait, h));
            }
            for (int i = 0; i < later.Count; i++)
            {
                if (later[i].at > Time.time) continue;
                Land(later[i].hit);
                later.RemoveAt(i--);
                if (fight == null) return;
            }
            for (int i = 1; i < sides.Count; i++) if (!sides[i].F.Away) Walk(sides[i], from[i], dt);
            HouseWalker.Fight = me.Stun > 0 ? .22f : me.Guarding ? .5f : me.Holding ? .72f : me.Pace;
            var foe = sides[1];
            for (int i = 1; i < sides.Count; i++) Pose(sides[i], dt);
            Report();
            runner.Ui.FightBars(me, foe.F, S);
            float far = Vector2.Distance(new Vector2(me.X, me.Z), new Vector2(foe.F.X, foe.F.Z));
            // Korkak kaçar, uzaklaşan kurtulur, duvarın ardında kalan peşini bırakır.
            hopeless = far > 6 && !Open(me, foe.F) ? hopeless + dt : 0;
            if (fight.Over) { if (later.Count == 0) Finish(fight.Winner == 0 ? FightEnd.Won : FightEnd.Lost); }
            else if (foe.Mark.Timid && foe.F.Health <= 50 && !foe.F.Out) { Say(foe, "Tamam tamam! İmdat!"); Finish(FightEnd.Won); }
            else if (far > Escape || hopeless > 7) { runner.Ui.Toast(foe.Mark.Kind == FoeKind.Friend ? "Araya mesafe girdi, kavga bitti." : "Peşini bıraktı."); Finish(FightEnd.Fled); }
        }

        /// <summary>Sınama: tuşların yerine geçer. x vuruş, y gard, z tekme.</summary>
        internal (bool hit, bool guard, bool kick)? Force;
        bool wasHit;

        void Keys()
        {
            var (k, m) = (Keyboard.current, Mouse.current);
            bool hit = m != null && m.leftButton.isPressed, guard = m != null && m.rightButton.isPressed, kick = k != null && k.fKey.wasPressedThisFrame;
            // Sataşırken basılı kalan F tekme sayılmaz.
            if (Time.time < began + .35f) kick = false;
            if (Force is { } f) (hit, guard, kick) = f;
            bool was = me.Guarding;
            if (hit && !wasHit) fight.Press(0);
            if (!hit && me.Holding) fight.Release(0);
            wasHit = hit;
            fight.Guard(0, guard && !hit);
            if (kick) fight.Kick(0);
            if (Force != null) return;
            int step = m == null ? 0 : m.scroll.ReadValue().y is var y && y > .1f ? 1 : y < -.1f ? -1 : 0;
            if (step != 0) Cycle(step);
            if (k == null) return;
            for (int g = 0; g < StreetFight.Gears.Length; g++) if (k[Key.Digit1 + g].wasPressedThisFrame) Take((FightGear)g);
        }

        void Cycle(int step)
        {
            int n = StreetFight.Gears.Length;
            for (int i = 1; i < n; i++)
            {
                int g = (((int)me.Gear + step * i) % n + n) % n;
                if (S.GearLeft((FightGear)g) > 0) { Take((FightGear)g); return; }
            }
        }

        internal void Take(FightGear g)
        {
            if (fight == null || g == me.Gear || S.GearLeft(g) <= 0) return;
            if (fight.Pick(0, g, g is FightGear.Fists or FightGear.Bat ? 0 : S.GearLeft(g))) ScreenSound.Play("klik", .5f);
        }

        // ---------- Yer ----------

        static readonly Collider[] near = new Collider[12];

        // İki kavgacının arasında duvar var mı?
        bool Open(Fighter a, Fighter b)
        {
            float Up(Fighter f) { foreach (var s in sides) if (s.F == f) return s.Y; return 0; }
            Vector3 x = transform.TransformPoint(new Vector3(a.X, Up(a) + 1.25f, a.Z)), y = transform.TransformPoint(new Vector3(b.X, Up(b) + 1.25f, b.Z)), d = y - x;
            int n = Physics.RaycastNonAlloc(x, d.normalized, hits, d.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (hits[i].collider.transform != HouseMode.Walker.transform) return false;
            return true;
        }

        bool Ground(Vector2 p, float from, out float y)
        {
            y = from;
            if (!Physics.Raycast(transform.TransformPoint(new Vector3(p.x, from + 1.0f, p.y)), Vector3.down, out var h, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            y = transform.InverseTransformPoint(h.point).y;
            return true;
        }

        bool Fits(Vector2 p, float from, out float y)
        {
            if (!Ground(p, from, out y) || Mathf.Abs(y - from) > .42f) return false;
            int n = Physics.OverlapCapsuleNonAlloc(transform.TransformPoint(new Vector3(p.x, y + .5f, p.y)), transform.TransformPoint(new Vector3(p.x, y + 1.5f, p.y)), .26f, near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (near[i].transform != HouseMode.Walker.transform) return false;
            return true;
        }

        // Duvara gelen, duvar boyunca kayar. Dönen: gerçekten bastığı yer.
        Vector2 Slide(Vector2 from, Vector2 to, ref float y)
        {
            float g;
            if (Fits(to, y, out g)) { y = g; return to; }
            var side = new Vector2(to.x, from.y);
            if (Fits(side, y, out g)) { y = g; return side; }
            side = new Vector2(from.x, to.y);
            if (Fits(side, y, out g)) { y = g; return side; }
            return from;
        }

        void Walk(Side s, Vector2 from, float dt)
        {
            var to = new Vector2(s.F.X, s.F.Z) + s.Push * dt;
            s.Push *= Mathf.Exp(-7 * dt);
            // Burun buruna gelince iç içe girilmez.
            var gap = to - new Vector2(me.X, me.Z);
            if (gap.magnitude < .82f) to = new Vector2(me.X, me.Z) + (gap.sqrMagnitude > .0001f ? gap.normalized : Vector2.up) * .82f;
            var at = (to - from).sqrMagnitude < 1e-8f ? from : Slide(from, to, ref s.Y);
            (s.F.X, s.F.Z) = (at.x, at.y);
            // Arkasında duvar olan geri çekilemez: oyuncu geri itilir.
            if ((at - new Vector2(me.X, me.Z)).magnitude < .7f) HouseWalker.Shove += transform.TransformDirection(new Vector3(me.X - at.x, 0, me.Z - at.y)).normalized * (dt * 14);
            s.Speed = Mathf.Lerp(s.Speed, (at - from).magnitude / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-10 * dt));
            var p = s.Body.Frame.localPosition;
            s.Body.Frame.localPosition = new Vector3(at.x, Mathf.Lerp(p.y, s.Y, 1 - Mathf.Exp(-12 * dt)), at.y);
        }

        // ---------- Vuruşlar ----------

        readonly List<(float at, FightHit hit)> later = new();
        static readonly string[] words = { "KÜT!", "PAT!", "ÇAT!", "GÜM!", "TAK!" }, ouch = { "UF!", "AY!", "OF!" };
        AudioSource sound;

        void Sound(AudioClip clip, float gain, int from)
        {
            if (!sound) sound = HouseSounds.Source(Group(transform, "Kavga sesi", Vector3.zero));
            sound.spatialBlend = from == 0 ? 0 : .6f;
            sound.transform.position = from == 0 ? HouseMode.Eye.transform.position : sides[from].Body.Frame.position + Vector3.up;
            sound.PlayOneShot(clip, gain * KiraathanePeople.Volume);
        }

        void Say(Side s, string line) => runner.Ui.Toast($"{Okey.Core.Lang.T(s.Mark.Name)}: “{Okey.Core.Lang.T(line)}”");

        void Land(FightHit h)
        {
            var (a, b) = (sides[h.From], sides[h.To]);
            var way = new Vector2(b.F.X - a.F.X, b.F.Z - a.F.Z).normalized;
            float push = StreetFight.Moves[(int)h.Move].Push * (h.Blocked ? .35f : 1) * 7;
            if (h.To == 0) HouseWalker.Shove += transform.TransformDirection(new Vector3(way.x, 0, way.y)) * push;
            else b.Push += way * push;
            Sound(h.Blocked ? CitySounds.Thud : h.Move == FightMove.Throw && h.Gear is FightGear.Tomato or FightGear.Egg ? CitySounds.Plop : CitySounds.Smack, h.Blocked ? .55f : .9f, h.To);
            if (h.Blocked)
            {
                if (h.Parry) runner.Ui.Comic(h.To == 0 ? "GARD!" : "SAVDI!", h.To == 0 ? "6AF2D8" : "FF8A6A", high: true);
                if (h.To == 0) jolt += new Vector2(2.5f, 0);
            }
            else if (h.To == 0)
            {
                runner.Ui.Comic(ouch[UnityEngine.Random.Range(0, ouch.Length)], "FF6A4A", high: true);
                runner.Ui.FightHurt(h.Power / 24f);
                jolt += new Vector2(-4 - h.Power * .25f, UnityEngine.Random.Range(-1f, 1f) * h.Power * .4f);
                if (StreetFight.Gears[(int)h.Gear].Blind > 0 && h.Move == FightMove.Throw) runner.Ui.FightBlind(h.Gear == FightGear.Egg, StreetFight.Gears[(int)h.Gear].Blind);
            }
            else
            {
                b.Hurt = 1;
                runner.Ui.Comic(words[UnityEngine.Random.Range(0, words.Length)], "FFD23A", high: true);
                if (h.Move != FightMove.Throw) Spark(b);
                if (StreetFight.Gears[(int)h.Gear].Blind > 0 && h.Move == FightMove.Throw) Smear(b, h.Gear == FightGear.Egg ? 1 : 0);
                if (h.From == 0 && !h.Aid) Strike(b, h);
            }
            if (h.To == 0 || h.From == 0) Told(h);
        }

        // İlk isabet: gören varsa polis duyar, müşteri darılır. Antrenmanda ve arkadaşta kimse karışmaz.
        void Strike(Side b, FightHit h)
        {
            if (struck) return;
            struck = true;
            var kind = b.Mark.Kind;
            if (kind is FoeKind.Coach or FoeKind.Friend || b.F.Away) return;
            seen = Witness();
            int was = S.Wanted;
            S.Struck(kind, b.Mark.Who, seen);
            if (S.Wanted > was) runner.Ui.Toast(kind == FoeKind.Officer ? "Memura el kaldırdın! Bütün devriye peşinde." : "Biri kavgayı polise haber verdi.");
            else if (kind == FoeKind.Buyer) runner.Ui.Toast($"{b.Mark.Name} sana darıldı, bugün senden mal almaz.");
            if (S.Wanted > was) CityWatch.Current?.Tip();
        }

        // Memur görürse kesin, yakındaki yaya görürse yarı yarıya haber verir.
        bool Witness()
        {
            var eye = HouseMode.Eye.transform.position;
            var crowd = CityCrowd.Current;
            if (!crowd) return false;
            if (crowd.OfficerAt is { } cop && CityCrowd.Sight(cop + Vector3.up * 1.6f, eye)) return true;
            foreach (var f in crowd.Folks)
                if (!FightMark.Holds(f) && (f.Frame.position - eye).magnitude < 18 && CityCrowd.Sight(f.Frame.position + Vector3.up * 1.6f, eye)) return UnityEngine.Random.value < .5f;
            return false;
        }

        // Hastane ya da karakol: önce yere düşülür, sonra ekran kararır.
        System.Collections.IEnumerator Drop(FoeKind kind)
        {
            var walker = HouseMode.Walker;
            walker.InputEnabled = false;
            falling = .001f;
            Sound(CitySounds.Thud, .8f, 0);
            yield return new WaitForSeconds(1.5f);
            int packs = kind == FoeKind.Ambush ? S.AmbushTakes() : 0;
            var lay = walker.transform.position;
            if (kind == FoeKind.Officer) runner.Arrest(S.Subdue());
            else runner.StartCoroutine(runner.Collapse(Trouble.Beaten));
            // Ekran karanlıkken yer değişince ayağa kalkmış olur.
            for (float t = 0; t < 9 && (walker.transform.position - lay).sqrMagnitude < 9; t += Time.unscaledDeltaTime) yield return null;
            falling = 0;
            walker.InputEnabled = true;
            while (runner.Busy) yield return null;
            if (packs > 0) runner.Ui.Toast($"Pusu kuran, çantandan {packs} paket almış.");
            CareerMode.Save();
        }
    }
}
