using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>Selam verilebilen yaya: durur, döner, el sallar ve karşılık verir. Aynı kişiye bir kez selam verilir.</summary>
    internal sealed class Greeting : MonoBehaviour
    {
        static CareerState S => CareerMode.State;
        Folk who;
        float until = -1;
        int seed;
        bool done;
        /// <summary>Görevdeki memura selam verilmez.</summary>
        internal bool Off;
        internal bool Busy => Time.time < until;

        internal static Greeting Attach(Folk who, int seed)
        {
            var g = who.Frame.gameObject.AddComponent<Greeting>();
            (g.who, g.seed) = (who, seed);
            var hit = who.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.62f, 1.8f, .62f);
            var act = who.Frame.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Selam ver";
            act.Available = () => !g.done && !g.Off && !FightMark.Holds(who);
            act.Use = g.Hello;
            return g;
        }

        static readonly string[] known = { "Vay, kimleri görüyorum! Masada görüşürüz.", "Selam! Adın bizim kahvede dilden düşmüyor.", "Selamlar üstat, bir gün bir el de bizimle oyna." };
        static readonly string[] plain =
        {
            "Selam selam, kolay gelsin.", "Selam! Hava da oyunluk hava.", "Aleykümselam, hayırlı işler.", "Selam komşu, acelem var ama sevindim.", "Merhaba! Yokuşun fırınından geliyorum, ekmek sıcak.",
            "Selam! Kordonda martılar yine simidimi kaptı.", "Merhaba, çarşıda kuyumcunun önü yine kalabalık."
        };

        internal void Hello()
        {
            if (done) return;
            done = true;
            until = Time.time + 3;
            who.Mood = 1;
            float hour = S.Data.minute / 60 % 24;
            string say = seed % 3 == 0 ? hour is > 5 and < 11 ? "Günaydın, hayırlı sabahlar!" : hour is > 18 or < 4 ? "İyi akşamlar, iyi oyunlar!" : "İyi günler, sağ ol!"
                : S.Data.fame >= 40 && seed % 2 == 0 ? known[seed % known.Length] : plain[seed % plain.Length];
            bool fame = S.Greet();
            Bootstrap.Current.UI.Toast($"“{Lang.T(say)}”" + (fame ? "  " + Lang.T("Mahalle seni sevdi: +1 ün") : ""));
            if (fame) CareerMode.Save();
        }

        // Duruşu yürüten sınıf her karede çağırır: el havada sallanır.
        internal void Wave()
        {
            if (Busy)
            {
                float k = until - Time.time;
                who.RightGoal = k > .5f ? new Vector3(.36f + .09f * Mathf.Sin(Time.time * 9), 1.62f, .24f) : null;
                who.Look = HouseMode.Eye ? HouseMode.Eye.transform.position : null;
            }
            else if (done) { who.RightGoal = null; who.Mood = .3f; }
        }
    }

    /// <summary>
    /// Şehrin yayaları: oyuncunun çevresindeki kaldırımlarda ve yaya yollarında görünmeden belirir, yürür, uzaklaşınca kaybolur.
    /// Direkten, banktan ve park etmiş araçtan dolanır; kendi yayası olan meydanlara girmez.
    /// </summary>
    internal sealed partial class CityCrowd : MonoBehaviour
    {
        internal static CityCrowd Current { get; private set; }
        static CareerState S => CareerMode.State;

        sealed class One
        {
            public Folk F;
            public Greeting Hello;
            public int Road, Dir, Side, Id, Seed;
            public float At, Pace, Speed, Want, Shift, Y, Think, Turned = -9, Owed;
            public bool Cop, Halt;
        }

        // Kaldırımın ortasından kaçılabilecek yerler: artı duvara, eksi yola doğru.
        static readonly float[] walkway = { 0, -.45f, .28f, -.85f }, path = { 0, .4f, -.4f, -.9f };
        readonly List<One> all = new();
        readonly System.Random dice = new(977);
        float next;
        internal bool Open = true;
        internal int Count => all.Count;
        internal IEnumerable<Folk> Folks { get { foreach (var o in all) yield return o.F; } }

        internal static void Begin(Transform root)
        {
            Current = Group(root, "Şehrin yayaları", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityCrowd>();
        }

        internal static int Want(float hour, bool wet) => Mathf.Max(1, (hour is > 8 and < 20 ? 7 : hour is >= 20 or < 1 ? 5 : 2) - (wet ? 3 : 0));

        static (Vector2 a, Vector2 way, float length) Line(int road)
        {
            var r = RichCity.Roads[road];
            Vector2 a = new(RichCity.Nodes[r.A].x, RichCity.Nodes[r.A].z), b = new(RichCity.Nodes[r.B].x, RichCity.Nodes[r.B].z);
            float n = (b - a).magnitude;
            return (a, (b - a) / n, n);
        }

        static Vector2 Spot(int road, float at, int side, float shift)
        {
            var (a, way, _) = Line(road);
            float half = RichCity.Roads[road].Half;
            return a + way * at + new Vector2(way.y, -way.x) * (side * ((half > 0 ? half + 1.45f : .55f) + shift));
        }

        // Köşede yol kesişir: kaldırımdaki yaya kavşağa birkaç adım kala döner. Aynı adlı yol dosdoğru sürüyorsa durmaz.
        static float Trim(int road) => RichCity.Roads[road].Foot ? .6f : 6.2f;

        static (int road, bool same) On(int road, int dir)
        {
            var r = RichCity.Roads[road];
            int node = dir > 0 ? r.B : r.A;
            var way = Line(road).way * dir;
            for (int i = 0; i < RichCity.Roads.Length; i++)
            {
                var o = RichCity.Roads[i];
                if (i == road || o.Foot != r.Foot || o.Name != r.Name || o.A != node && o.B != node) continue;
                bool same = o.A == node;
                if (r.Foot || Vector2.Dot(Line(i).way * (same ? 1 : -1), way) > .97f) return (i, same);
            }
            return (-1, false);
        }

        // Çınaraltı Meydanı ile Fener Burnu'nun kendi yayaları vardır; Beylerbeyi ile Risk - Rich'in önü mekâna aittir.
        static bool Closed(Vector2 p) => RichCity.District(CareerPlace.Home, p.x, p.y) switch
        {
            CareerPlace.Home => false,
            CareerPlace.Fener => Mathf.Abs(p.x - RichCity.FenerX) < 60,
            _ => true
        };

        bool Ground(Vector2 p, float from, out float y)
        {
            y = 0;
            if (!Physics.Raycast(transform.TransformPoint(new Vector3(p.x, from + 1.1f, p.y)), Vector3.down, out var h, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            y = transform.InverseTransformPoint(h.point).y;
            return true;
        }

        bool Free(Vector2 p, float y) =>
            !Physics.CheckCapsule(transform.TransformPoint(new Vector3(p.x, y + .55f, p.y)), transform.TransformPoint(new Vector3(p.x, y + 1.5f, p.y)), .27f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        void Update()
        {
            if (!HouseMode.Eye || !CareerMode.Active) { Clear(); return; }
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            float hour = S.Data.minute / 60 % 24;
            if (Time.time > next && Open)
            {
                next = Time.time + .35f;
                if (CopDue(hour)) Enter(me, eye, true);
                else if (all.Count + Near(me) < Want(hour, CitySkies.Of(S.Data.day) == CitySkies.Kind.Rain)) Enter(me, eye);
            }
            Guests(me, eye);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var o = all[i];
                if (FightMark.Holds(o.F) || (o.Cop ? Patrol(o, me, eye) : Step(o, me, eye))) continue;
                o.F.Free();
                all.RemoveAt(i);
                if (o.Cop) CopGone();
            }
        }

        void Clear()
        {
            foreach (var o in all) o.F.Free();
            all.Clear();
            Alone();
            if (cop != null) CopGone();
        }
        void OnDisable() => Clear();

        static bool Seen(Vector3 world, Transform eye)
        {
            var d = world - eye.position;
            return d.magnitude < 60 && Vector3.Angle(eye.forward, d) < 58;
        }

        void Enter(Vector3 me, Transform eye, bool officer = false)
        {
            for (int k = 0; k < 28; k++)
            {
                int road = dice.Next(RichCity.Roads.Length), side = dice.Next(2) * 2 - 1;
                // Yolun oyuncuya en yakın yerinin iki yanından bir nokta: uzun yolda boşuna uzak yer denenmez.
                var (a, dir, n) = Line(road);
                float trim = Trim(road), at = Vector2.Dot(new Vector2(me.x, me.z) - a, dir) + ((float)dice.NextDouble() * 2 - 1) * 55;
                if (at < trim || at > n - trim) continue;
                var p = Spot(road, at, side, 0);
                float far = new Vector2(p.x - me.x, p.y - me.z).magnitude;
                if (far is < 16 or > 55 || Closed(p)) continue;
                float from = RichCity.Roads[road].Foot && CityHill.Over(new Vector3(p.x, Apartman.StreetY, p.y)) ? CityHill.High(p.x, p.y) : .12f;
                if (!Ground(p, from, out float y) || !Free(p, y)) continue;
                if (far < 45 && Seen(transform.TransformPoint(new Vector3(p.x, y + 1, p.y)), eye)) continue;
                int seed = (dice.Next(1000) + (TownLife.Shared ? TownLife.Current.Me * 137 : 0)) % 1000;
                var f = Dress(seed, officer);
                if (f == null) return;
                f.Frame.localPosition = new Vector3(p.x, y, p.y);
                var o = new One { Id = nextId++ & 255, Seed = seed, F = f, Hello = Greeting.Attach(f, seed), Road = road, Dir = dice.Next(2) * 2 - 1, Side = side, At = at, Y = y, Pace = 1.05f + seed % 6 * .07f };
                var way = Line(road).way * o.Dir;
                f.Frame.localRotation = Quaternion.LookRotation(new Vector3(way.x, 0, way.y));
                StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
                Dare(o, officer);
                all.Add(o);
                if (officer) (cop, o.Cop, Duty, Doubt, packs) = (o, true, Beat.Walk, 0, S.CarryCount);
                return;
            }
        }

        // Yayaya da memura da sataşılır. Beşte ikisi yarı canında kaçar, bazılarının elinde terlik ya da domates vardır.
        void Dare(One o, bool officer)
        {
            var m = Dare(o.F, officer, o.Id, o.Seed);
            m.Can = () => all.Contains(o) && (!o.Cop || Duty != Beat.Talk);
            if (officer) { m.Done = end => { if (cop == o) Halted(); Duty = Beat.Back; calm = Time.time + 25; }; return; }
            // Yolunda durduğu yere döner.
            var stood = o.F.Frame.localPosition;
            m.Began = () => stood = o.F.Frame.localPosition;
            m.Home = () => stood;
        }

        // Arkadaşın yayasına da sataşılır: gövde, kavga bitince yine onun gösterdiği yerden yürür.
        static FightMark Dare(Folk f, bool officer, int id, int seed)
        {
            var m = FightMark.Put(f, officer ? FoeKind.Officer : FoeKind.Passer, id, officer ? Officer : Names[seed % Names.Length], officer ? 4 : 1 + seed % 3);
            if (officer) return m;
            m.Timid = seed % 5 < 2;
            m.Gear = (seed % 7) switch { 0 => FightGear.Slipper, 1 => FightGear.Tomato, 2 => FightGear.Egg, _ => FightGear.Fists };
            return m;
        }
        static readonly string[] Names = { "Yoldan geçen", "Mahalleli", "Aceleci yolcu", "Pazarcı", "Emekli", "Delikanlı", "Komşu" };

        void Back(One o)
        {
            o.Dir = -o.Dir;
            o.Turned = Time.time;
        }

        bool Step(One o, Vector3 me, Transform eye)
        {
            var frame = o.F.Frame;
            var p = frame.localPosition;
            float far = (p - me).magnitude, dt = Time.deltaTime;
            bool held = TownLife.Shared && TownLife.Current.Watched(frame.position), seen = held || Seen(frame.position + Vector3.up, eye);
            if (!held && (far > 75 || far > 50 && !seen)) return false;
            var flat = new Vector2(me.x - p.x, me.z - p.z);
            var face = frame.localRotation * Vector3.forward;
            // Oyuncunun içinden geçilmez: önündeyken durup bakar. Selamlaşan da durur.
            bool met = flat.sqrMagnitude < 1.2f && Mathf.Abs(me.y - 1.62f - p.y) < 1.5f && face.x * flat.x + face.z * flat.y > 0;
            o.Speed = Mathf.MoveTowards(o.Speed, met || o.Hello.Busy || o.Halt ? 0 : o.Pace, dt * 4);

            if (Time.time > o.Think)
            {
                o.Think = Time.time + .22f;
                var turns = RichCity.Roads[o.Road].Foot ? path : walkway;
                bool found = false;
                foreach (float w in turns)
                {
                    if (!Free(Spot(o.Road, o.At + o.Dir * .75f, o.Side, w), o.Y) || !Free(Spot(o.Road, o.At + o.Dir * 1.5f, o.Side, w), o.Y)) continue;
                    (o.Want, found) = (w, true);
                    break;
                }
                bool solid = Ground(Spot(o.Road, o.At + o.Dir * .8f, o.Side, o.Want), o.Y, out float ahead) && Mathf.Abs(ahead - o.Y) < .8f;
                if (Ground(new Vector2(p.x, p.z), o.Y, out float y) && Mathf.Abs(y - o.Y) < .7f) o.Y = y;
                if ((!found && !met || !solid) && !o.Hello.Busy && !o.Halt)
                {
                    if (Time.time < o.Turned + 3) { if (!seen) return false; o.Speed = 0; }
                    else Back(o);
                }
            }
            o.At += o.Dir * o.Speed * dt;
            float n = Line(o.Road).length;
            if (o.Dir > 0 ? o.At > n - Trim(o.Road) : o.At < Trim(o.Road))
            {
                var (to, same) = On(o.Road, o.Dir);
                if (to >= 0)
                {
                    if (o.Dir > 0 ? o.At > n : o.At < 0)
                    {
                        int dir = same ? 1 : -1;
                        // Yolun yönü ters çizilmişse kaldırımın adı da ters döner.
                        if (dir != o.Dir) o.Side = -o.Side;
                        (o.Road, o.Dir, o.At) = (to, dir, same ? 0 : Line(to).length);
                    }
                }
                else if (!seen && far > 24) return false;
                else if (Time.time > o.Turned + 2) Back(o);
            }
            if (Closed(new Vector2(p.x, p.z)) || Closed(Spot(o.Road, o.At + o.Dir * 3, o.Side, 0)) && Time.time > o.Turned + 4) { if (!seen) return false; Back(o); }

            o.Shift = Mathf.MoveTowards(o.Shift, o.Want, dt * Mathf.Max(.25f, o.Speed * .8f));
            var goal = Spot(o.Road, o.At, o.Side, o.Shift);
            var step = new Vector3(goal.x - p.x, 0, goal.y - p.z);
            float reach = o.Speed * 1.35f * dt;
            if (step.magnitude > reach) step = step.normalized * reach;
            var way = Line(o.Road).way * o.Dir;
            var look = o.Hello.Busy || o.Halt ? new Vector3(flat.x, 0, flat.y) : step.magnitude > .2f * reach && o.Speed > .2f ? step + new Vector3(way.x, 0, way.y) * reach : new Vector3(way.x, 0, way.y);
            if (look.sqrMagnitude > 1e-6f) frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(look), dt * 210);
            p += step;
            p.y = Mathf.Lerp(p.y, o.Y, 1 - Mathf.Exp(-11 * dt));
            frame.localPosition = p;

            // Uzaktakinin ve arkadakinin duruşu seyrek hesaplanır.
            o.F.Look = far < 3.2f || o.Halt ? eye.position : null;
            o.Hello.Wave();
            o.Owed += dt;
            int every = !seen ? 6 : far > 28 ? 3 : far > 15 ? 2 : 1;
            if ((Time.frameCount + o.Road) % every != 0) return true;
            o.F.Tick(o.Owed, o.Speed);
            o.Owed = 0;
            return true;
        }
    }
}
