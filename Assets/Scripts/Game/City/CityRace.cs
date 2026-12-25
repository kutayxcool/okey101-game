using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// Bahisli sokak yarışı. Bizim Sokak'taki takın altında Bayrakçı Sami bahsi yazar; rakip, oyuncunun aracının sınıfından bir araçla gelir.
    /// Yarış boyunca yol trafiğe kapanır, polis karışmaz. Kurallar CareerState.Race'tedir.
    /// </summary>
    internal sealed class CityRace : MonoBehaviour
    {
        internal enum Step { Idle, Line, Count, Run, Done }
        internal static CityRace Current { get; private set; }
        /// <summary>Çizgiye çıkıldıysa bitene kadar.</summary>
        internal static bool On => Current && Current.Now is Step.Line or Step.Count or Step.Run;

        const float LineZ = RichCity.RaceZ, Lane = 1.25f;                  // başlangıç çizgisi ve iki yarışçının yol ortasına uzaklığı
        static readonly int[] motors = { 0, 1, 1, 2, 2 }, cars = { 5, 6, 7, 8, 9 };

        CareerRunner runner;
        Bystander flagman;
        Transform gate, arrows, flag;
        AudioSource voice;
        CareerState S => CareerMode.State;

        internal Step Now { get; private set; }
        internal int Who { get; private set; }
        internal int Track { get; private set; }
        internal int Times { get; private set; }
        internal float Clock { get; private set; }
        internal float Mine { get; private set; }               // alınan yol, metre
        internal float Theirs { get; private set; }
        internal float Length => ring?.Length ?? 1;
        internal int Beat { get; private set; } = -1;           // geri sayım: 3, 2, 1, 0
        internal bool Astray { get; private set; }
        internal (bool won, float time, long pay, int fame, bool record) Result { get; private set; }

        CityTraffic.Ring ring;
        float start, since, fast, lane, aimAt;
        // Rakip
        Vehicle bike;
        Folk rider;
        readonly RiderHelmet helmet = new();
        AudioSource engine;
        float theirYaw;
        Vector3 from;
        float fromYaw;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static float X(float x) => x - StreetBuilder.Offset.x;
        internal static Vector3 Spot => new(RichCity.Home + 4.6f, Apartman.StreetY + .12f, LineZ - .6f);

        internal static void Begin(Transform root, CareerRunner owner)
        {
            var r = Shapes.Root(root, "Yarış");
            var me = r.gameObject.AddComponent<CityRace>();
            me.runner = owner;
            me.Gate(r);
            StreetBuilder.SetLayer(r, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { Leave(); if (Current == this) Current = null; }

        // ---------- Görünüm ----------

        // Sokağın üstünde damalı bez tak, asfaltta damalı çizgi, kaldırımda bayrakçı ve kara tahtası.
        void Gate(Transform r)
        {
            gate = Group(r, "Yarış takı", P(X(RichCity.Home), 0, LineZ), 180);
            foreach (int s in new[] { -1, 1 })
            {
                Disc(gate, P(s * 4.5f, 2.6f, 0), .13f, 5.0f, 0xb8322a);
                Disc(gate, P(s * 4.5f, .2f, 0), .34f, .20f, 0x2a2d31);
                Ball(gate, P(s * 4.5f, 5.16f, 0), Vector3.one * .24f, 0xf2b81c);
                Blocker(gate, P(s * 4.5f, 1.2f, 0), P(.26f, 2.4f, .26f));
            }
            Line(gate, P(-4.5f, 4.98f, 0), P(4.5f, 4.98f, 0), .05f, 0x2a2d31);
            Box(gate, P(0, 4.5f, 0), P(8.7f, .86f, .05f), 0xf2efe6);
            for (int i = 0; i < 29; i++)
                for (int j = 0; j < 2; j++)
                {
                    if ((i + j) % 2 != 0) continue;
                    foreach (float y in new[] { 4.84f, 4.10f }) Box(gate, P(-4.2f + i * .3f, y - j * .11f + .05f, 0), P(.3f, .11f, .058f), 0x16181b);
                }
            foreach (int s in new[] { 0, 180 })
            {
                var face = Group(gate, "Yazı", P(0, 4.47f, 0), s);
                Sign(face, "RICHCITY YARIŞI", P(0, 0, .033f), .40f, Rgb(0xb8322a), 180);
            }
            // Çizgi: üç sıra dama.
            for (int i = 0; i < 14; i++)
                for (int j = 0; j < 3; j++) Box(gate, P(-3.25f + i * .5f, .009f, (j - 1) * .5f), P(.5f, .006f, .5f), (i + j) % 2 == 0 ? 0x16181b : 0xf2efe6);
            // Kara tahta: günün bahsi.
            var board = Group(r, "Yarış tahtası", P(X(RichCity.Home) + 4.7f, .12f, LineZ - 2.1f), -90);
            foreach (int s in new[] { -1, 1 }) Line(board, P(s * .36f, 0, -.16f), P(s * .30f, 1.5f, 0), .045f, 0x7a4a2a);
            Soft(board, P(0, .92f, .035f), P(.86f, .98f, .05f), .02f, Finish(0x7a4a2a, .3f));
            Box(board, P(0, .92f, .065f), P(.76f, .88f, .008f), 0x26332c);
            Sign(board, "YARIŞ", P(0, 1.20f, .072f), .17f, Rgb(0xf2d06a), 180);
            Sign(board, "iki halka, beş rakip", P(0, .97f, .072f), .075f, Color.white, 180);
            Sign(board, "aracınla çizgiye gel", P(0, .84f, .072f), .075f, Color.white, 180);
            Sign(board, "KAZANAN İKİ KATINI ALIR", P(0, .62f, .072f), .058f, Rgb(0x9fdca8), 180);
            Blocker(board, P(0, .75f, 0), P(.9f, 1.5f, .3f));
            flagman = Stand(r, "Bayrakçı Sami", P(X(RichCity.Home) + 4.6f, .12f, LineZ - .6f), -90, 2, 2, 1);
            if (flagman)
            {
                var act = flagman.gameObject.AddComponent<HouseInteractable>();
                act.Prompt = "Bayrakçı Sami'yle konuş";
                act.Blocked = () => On ? "Yarış sürüyor" : null;
                act.Use = () => { flagman.Speak(3); runner.Ui.RacePage(); };
                // Elindeki damalı bayrak kalkışta iner.
                flag = Shapes.Root(flagman.transform, "Bayrak", P(.34f, 1.05f, .22f));
                Disc(flag, P(0, .30f, 0), .026f, .95f, 0xc8a064);
                for (int i = 0; i < 6; i++)
                    for (int j = 0; j < 4; j++) Box(flag, P(.05f + i * .085f, .72f - j * .085f, 0), P(.085f, .085f, .012f), (i + j) % 2 == 0 ? 0x16181b : 0xf2efe6);
                flag.localRotation = Quaternion.Euler(0, 0, -18);
            }
            // Köşe levhaları yalnız yarışta çıkar.
            arrows = Shapes.Root(r, "Köşe okları");
            arrows.gameObject.SetActive(false);
            voice = CitySounds.Loop(gate.gameObject, null, 40);
            voice.loop = false;
        }

        // Pistin her köşesinde, dönüşün dışında kırmızı beyaz ok levhası.
        void Corners(Vector3[] c)
        {
            for (int i = arrows.childCount - 1; i >= 0; i--) Destroy(arrows.GetChild(i).gameObject);
            for (int i = 0; i < c.Length; i++)
            {
                Vector3 into = (c[i] - c[(i + c.Length - 1) % c.Length]).normalized, away = (c[(i + 1) % c.Length] - c[i]).normalized;
                bool right = Vector3.Cross(into, away).y > 0;
                foreach (float side in new[] { -1.7f, 1.7f })
                {
                    // Levha geleni karşılar: düz gidilse çarpılacak kaldırımın kenarında.
                    var g = Group(arrows, "Ok", c[i] + into * 4.6f + Vector3.Cross(Vector3.up, into) * side + Vector3.up * .12f, Mathf.Atan2(-into.x, -into.z) * Mathf.Rad2Deg);
                    foreach (int s in new[] { -1, 1 }) Disc(g, P(s * .55f, .5f, -.03f), .05f, 1.0f, 0x6a6e72);
                    Soft(g, P(0, 1.15f, 0), P(1.5f, .62f, .05f), .02f, Finish(0xf2f2ec, .4f));
                    // Geleni karşılayan yüzden bakınca sağ, levhanın −X'idir.
                    for (int k = 0; k < 3; k++)
                        for (int h = -1; h <= 1; h += 2)
                        {
                            float d = right ? -1 : 1;
                            var bar = Box(g, P(d * (-.42f + k * .42f), 1.15f + h * .115f, .032f), P(.32f, .10f, .012f), 0xd03020);
                            bar.localRotation = Quaternion.Euler(0, 0, -d * h * 45);
                        }
                }
            }
            foreach (var x in arrows.GetComponentsInChildren<Collider>(true)) Destroy(x);
            StreetBuilder.SetLayer(arrows, StreetBuilder.Outside);
        }

        // ---------- Akış ----------

        /// <summary>Aracıyla çizgiye yanaşana R ile yarış defteri açılır.</summary>
        internal (string prompt, System.Action go)? Serve(RideData d)
        {
            if (Now is not (Step.Idle or Step.Done) || Mathf.Abs(d.z - LineZ) > 9 || Mathf.Abs(d.x - RichCity.Home) > 6) return null;
            return ("Yarış", () => { if (flagman) flagman.Speak(3); runner.Ui.RacePage(); });
        }

        static Vector3[] Path(int track)
        {
            float home = X(RichCity.Home), west = X(RichCity.West), east = X(RichCity.East);
            return track == 0 ? new Vector3[] { new(home, 0, RichCity.North), new(home, 0, RichCity.South), new(west, 0, RichCity.South), new(west, 0, RichCity.North) }
                : new Vector3[] { new(home, 0, RichCity.Coast), new(home, 0, RichCity.South), new(east, 0, RichCity.South), new(east, 0, RichCity.Coast) };
        }

        /// <summary>Bahis kesilir, iki araç çizgiye dizilir. Dönen: olmadıysa sebebi.</summary>
        internal string Go(int who, int times, int track)
        {
            var ride = CityRides.Riding;
            if (CityJobs.Current && (CityJobs.Current.OnShift || CityJobs.Current.Parcel != null)) return "Önce elindeki işi bitir, sonra yarışırsın.";
            if (ride != null && ride == CityRides.Current.Loan) ride = null;
            if (!S.CanRace(who, times, ride, out var why)) return why;
            S.StartRace(who, times, ride);
            CareerMode.Save();
            runner.MoneyChanged();
            (Who, Times, Track) = (who, times, track);
            var path = Path(track);
            ring = new CityTraffic.Ring(_ => 0, path);
            start = Find(P(path[0].x, 0, LineZ), 0, ring.Length, out _);
            Corners(path);
            arrows.gameObject.SetActive(true);
            Rival(ride);
            Mine = Theirs = Clock = 0;
            fast = 0;
            lane = Lane;
            Beat = -1;
            Astray = false;
            (from, fromYaw) = (CityRides.Current.At, CityRides.Current.Heading);
            CityRides.Current.Locked = true;
            CityTraffic.Current.Open = false;
            CityMap.Forget();
            since = Time.time;
            Now = Step.Line;
            Pose(0, 0);
            Debug.Log($"OKEY yarış {CareerState.Racers[who].Name} pist {track} bahis {CareerState.Racers[who].Stake * times}");
            return null;
        }

        // Ortadan geçen yolda en yakın nokta.
        float Find(Vector3 p, float a, float b, out float off)
        {
            float best = a;
            off = float.MaxValue;
            for (float s = a; s <= b; s += .5f)
            {
                var q = ring.Sample(s, out _, out _) - p;
                q.y = 0;
                if (q.sqrMagnitude < off) (off, best) = (q.sqrMagnitude, s);
            }
            off = Mathf.Sqrt(off);
            return best;
        }

        void Rival(RideData mine)
        {
            Leave();
            var r = CareerState.Racers[Who];
            var kind = CareerState.RideModels[mine.model].Kind;
            int model = kind switch { RideKind.Car => cars[Who], RideKind.Motor => motors[Who], _ => mine.model };
            var look = new RideLook { Paint = r.Paint, Stripe = r.Stripe, Neon = r.Neon, Plate = "" };
            bike = Vehicle.Make(transform, model, look);
            bike.Solid = false;
            bike.Down(false);
            if (!bike.Car)
            {
                rider = Folk.Create(bike.Lean, Who is 1 or 3 ? 3 : 0, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1 + Who), 131 + Who * 17);
                if (rider != null)
                {
                    rider.Frame.localPosition = bike.SeatAt;
                    rider.Sitting = !bike.Stands;
                    foreach (var c in rider.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    if (kind == RideKind.Motor) helmet.Wear(rider, true, Motor.StripeOf(model, look), Motor.PaintOf(model, look));
                    Limbs();
                    for (int i = 0; i < 4; i++) rider.Tick(.4f, 0);
                }
            }
            engine = CitySounds.Loop(bike.Root.gameObject, CitySounds.Drive(model), 45);
            engine.Play();
            StreetBuilder.SetLayer(bike.Root, StreetBuilder.Outside);
        }

        void Limbs()
        {
            (rider.LeftGoal, rider.RightGoal) = (bike.Hand(-1), bike.Hand(1));
            rider.Steps = bike.Steps;
            rider.Pegs = rider.Steps == null ? bike.PegAt - bike.SeatAt : null;
        }

        void Leave()
        {
            if (rider != null) { helmet.Wear(rider, false, 0, 0); rider.Free(); rider = null; }
            if (bike != null && bike.Root) Destroy(bike.Root.gameObject);
            bike = null;
        }

        void Pose(float dt, float metres)
        {
            var at = ring.Sample(start + Theirs, out _, out _);
            Vector3 front = ring.Sample(start + Theirs + 1.2f, out _, out _), back = ring.Sample(start + Theirs - 1.2f, out _, out _), dir = (front - back).normalized;
            at += Vector3.Cross(Vector3.up, dir) * lane;
            float was = theirYaw;
            theirYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float turned = dt > 0 ? Mathf.DeltaAngle(was, theirYaw) / dt : 0, want = Mathf.Atan(fast * turned * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg;
            lean = Mathf.Lerp(lean, bike.Car ? Mathf.Clamp(want * .1f, -2.4f, 2.4f) : -Mathf.Clamp(want, -36, 36), dt > 0 ? 1 - Mathf.Exp(-dt * 7) : 1);
            bike.Root.localPosition = at;
            bike.Root.localRotation = Quaternion.Euler(0, theirYaw, 0);
            bike.Pose(Mathf.Clamp(turned * .3f, -24, 24), lean, fast / 33);
            bike.Roll(metres);
            bike.Lamp(Motor.Dark);
            bike.Neon(Motor.Dark);
            if (rider != null)
            {
                Limbs();
                rider.Bend = bike.Spec.Kind switch { RideKind.Bicycle => 21, RideKind.Scooter => 3, _ => 9 + fast * .3f };
                rider.Tick(dt, 0);
            }
        }
        float lean;

        void Update()
        {
            if (flag) flag.localRotation = Quaternion.Euler(0, 0, Now == Step.Count && Beat > 0 ? 22 + 4 * Mathf.Sin(Time.time * 5) : Now == Step.Run && Clock < 1.2f ? -95 : -18 + 3 * Mathf.Sin(Time.time * 1.3f));
            if (Now == Step.Idle || bike == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var rides = CityRides.Current;
            if (Now is Step.Line or Step.Count or Step.Run && CityRides.Riding == null) { Lost(true); return; }
            switch (Now)
            {
                case Step.Line:
                {
                    float t = Mathf.SmoothStep(0, 1, (Time.time - since) / 1.1f);
                    var to = ring.Sample(start, out var dir, out _) - Vector3.Cross(Vector3.up, dir) * Lane + StreetBuilder.Offset;
                    to.y = from.y;
                    rides.Put(Vector3.Lerp(from, to, t), Mathf.LerpAngle(fromYaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, t));
                    Pose(dt, 0);
                    if (t >= 1 && Time.time > since + 1.5f) { Now = Step.Count; since = Time.time; }
                    break;
                }
                case Step.Count:
                {
                    int left = 3 - Mathf.FloorToInt((Time.time - since) / .9f);
                    if (left != Beat)
                    {
                        Beat = left;
                        if (!KiraathanePeople.Quiet) voice.PlayOneShot(left > 0 ? CitySounds.Ready : CitySounds.Go, .8f * KiraathanePeople.Volume);
                    }
                    Pose(dt, 0);
                    if (left > 0) break;
                    rides.Locked = false;
                    Now = Step.Run;
                    since = Time.time;
                    break;
                }
                case Step.Run: Race(dt, rides); break;
                case Step.Done:
                    // Yarış bitti: rakip gazı kesip uzaklaşır, gözden kaybolunca kalkar.
                    Move(dt, 0, 9);
                    if (Time.time > since + 6 && (bike.Root.localPosition + StreetBuilder.Offset - Me).sqrMagnitude > 55 * 55 || Time.time > since + 40) { Leave(); Now = Step.Idle; }
                    break;
            }
            if (bike != null)
            {
                float revs = CitySounds.Revs(fast / bike.Spec.Top, fast > 1);
                engine.pitch = Mathf.Lerp(engine.pitch, bike.Spec.Petrol ? .72f + revs * (bike.Car ? 1.45f : 1.75f) : .45f + 1.25f * fast / bike.Spec.Top, 1 - Mathf.Exp(-dt * 8));
                engine.volume = KiraathanePeople.Quiet ? 0 : (.20f + .2f * revs) * KiraathanePeople.Volume;
            }
        }

        static Vector3 Me => HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);

        void Race(float dt, CityRides rides)
        {
            Clock += dt;
            var me = Me - StreetBuilder.Offset;
            float s = Find(me, start + Mine - 4, start + Mine + 26, out float off) - start;
            // Pistten ayrılan ilerlemez; kestirme sayılmaz.
            Astray = off > 13;
            if (!Astray) Mine = Mathf.Max(Mine, s);
            float gap = Theirs - Mine;
            // Yan yana gelince iç içe girmez: rakip kendi şeridine, dar kalırsa karşıya açılır.
            float side = Side(me), want = Lane;
            if (Mathf.Abs(gap) < 9) want = side > .2f ? Mathf.Max(-1.5f, side - 2.3f) : Mathf.Min(1.7f, side + 2.3f);
            lane = Mathf.MoveTowards(lane, want, dt * 2.6f);
            Move(dt, gap, 0);
            // Önündeki köşe haritada görünür.
            if (Time.time > aimAt)
            {
                aimAt = Time.time + .4f;
                var c = Next();
                CityMap.Aim("Köşe", c.x + StreetBuilder.Offset.x, c.z);
            }
            if (Mine >= ring.Length - .5f) Won();
            else if (Theirs >= ring.Length) Lost(false);
            else if (Clock > 420) Lost(true);
        }

        // Oyuncunun yolun ortasından sağa uzaklığı.
        float Side(Vector3 me)
        {
            var p = ring.Sample(start + Mine, out var dir, out _);
            return Vector3.Dot(me - p, Vector3.Cross(Vector3.up, dir));
        }

        Vector3 Next()
        {
            // Yayın ortası: bükülen parçanın ilk ve son noktasının arası.
            for (float s = Mine + 6; s < ring.Length; s += 1.5f)
            {
                var p = ring.Sample(start + s, out _, out bool bend);
                if (bend) return ring.Sample(start + s + 3.5f, out _, out _);
            }
            return ring.Sample(start, out _, out _);
        }

        void Move(float dt, float gap, float limit)
        {
            float corner = 60;
            for (float d = 0; d < 60; d += 2) { ring.Sample(start + Theirs + d, out _, out bool bend); if (bend) { corner = d; break; } }
            var mine = CityRides.Riding is { } r ? CareerState.RideModels[r.model] : bike.Spec;
            float top = CityRides.Riding is { } own ? CareerState.TopSpeed(own) : bike.Spec.Top;
            fast = limit > 0 ? Mathf.MoveTowards(fast, limit, dt * 6) : CareerState.RacerSpeed(Who, fast, top, mine.Pull, corner, gap, dt);
            Theirs += fast * dt;
            Pose(dt, fast * dt);
        }

        void Won()
        {
            long pay = 2L * CareerState.Racers[Who].Stake * Times;
            int fame = S.WinRace(Who, Times, Track, Clock, out bool record);
            Result = (true, Clock, pay, fame, record);
            if (!KiraathanePeople.Quiet) voice.PlayOneShot(CitySounds.Go, .8f * KiraathanePeople.Volume);
            Over();
        }

        void Lost(bool quit)
        {
            Result = (false, 0, 0, 0, false);
            Over();
            Quit = quit;
        }

        void Over()
        {
            Now = Step.Done;
            since = Time.time;
            if (CityMap.GoalName == "Köşe") CityMap.Forget();
            if (CityRides.Current) CityRides.Current.Locked = false;
            CityTraffic.Current.Open = true;
            arrows.gameObject.SetActive(false);
            CareerMode.Save();
            runner.MoneyChanged();
            Debug.Log($"OKEY yarış bitti kazandı={Result.won} süre={Clock:F1} ben={Mine:F0} o={Theirs:F0} boy={ring.Length:F0}");
        }

        internal bool Quit { get; private set; }
        internal bool Card => Now == Step.Done && Time.time < since + 9;
    }
}
