using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    // Kavganın görüntüsü: oyuncunun kolları ve elindeki alet, karşısındakinin duruşu, havada uçan şeyler.
    internal sealed partial class CityFight
    {
        const int Skin = 0xc98f72, Cloth = 0x254661;
        Transform hands, burst, leg, ball;
        readonly Transform[] arm = new Transform[2], sleeve = new Transform[2];
        FightKit.Sling sling;
        FightGear? holding;
        float clip, bursting = 1, falling;
        Vector2 jolt;                       // başın sarsılması: yunuslama ve yatma, derece

        // ---------- Hamlenin evresi ----------

        /// <summary>Hamlenin gerilme ve vuruş payı, 0–1.</summary>
        static (float wind, float hit) Phase(Fighter f)
        {
            if (f.Holding) return (.3f + .7f * f.Charge, 0);
            if (f.Now is not { } move) return (0, 0);
            var m = StreetFight.Moves[(int)move];
            float t = f.Elapsed, turn = m.Prep * .6f;
            if (t < turn) return (Mathf.SmoothStep(0, 1, t / turn), 0);
            if (t < m.Prep) { float k = (t - turn) / (m.Prep - turn); return (1 - k, k * k); }
            if (t < m.Prep + m.Active) return (0, 1);
            return (0, 1 - Mathf.SmoothStep(0, 1, (t - m.Prep - m.Active) / m.Recovery));
        }

        // ---------- Oyuncunun kolları ----------

        void Arms(bool on)
        {
            var cam = HouseMode.Eye;
            if (!on)
            {
                if (hands) Destroy(hands.gameObject);
                (hands, holding, sling) = (null, null, null);
                if (cam && clip > 0) cam.nearClipPlane = clip;
                clip = 0;
                return;
            }
            hands = Group(cam.transform, "Kavgacı kolları", Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                arm[i] = Group(hands, i == 0 ? "Sol" : "Sağ", Vector3.zero);
                BrawlGear.Fist(arm[i], i * 2 - 1, Skin, Cloth);
                sleeve[i] = Shapes.Ball(hands, Vector3.zero, Vector3.one, Cloth);
            }
            // Tekme atan bacak: paça ve ayakkabı.
            leg = Group(hands, "Bacak", Vector3.zero);
            Shapes.Ball(leg, new Vector3(0, 0, -.30f), new Vector3(.19f, .19f, .86f), 0x2c3242);
            Shapes.Ball(leg, new Vector3(0, 0, .11f), new Vector3(.17f, .17f, .12f), 0x232838);
            Shapes.Ball(leg, new Vector3(0, .07f, .19f), new Vector3(.13f, .30f, .13f), 0x3a2418);
            Shapes.Ball(leg, new Vector3(0, .07f, .235f), new Vector3(.125f, .30f, .05f), 0x17110d);
            burst = Group(hands, "Vuruş", Vector3.zero, 180);
            BrawlGear.Burst(burst);
            burst.gameObject.SetActive(false);
            foreach (var c in hands.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(hands, StreetBuilder.Outside);
            clip = cam.nearClipPlane;
            cam.nearClipPlane = Mathf.Min(clip, .035f);
            (bursting, jolt) = (1, default);
        }

        void Hold(FightGear g)
        {
            if (holding == g) return;
            holding = g;
            if (ball) Destroy(ball.gameObject);
            (ball, sling) = (null, null);
            switch (g)
            {
                case FightGear.Bat: ball = Group(arm[1], "Sopa", new Vector3(0, -.01f, .055f)); FightKit.Bat(ball); break;
                case FightGear.Slingshot: ball = Group(arm[0], "Sapan", new Vector3(0, .02f, .06f)); sling = FightKit.Slingshot(ball); break;
                case FightGear.Tomato: ball = Group(arm[1], "Domates", new Vector3(0, .055f, .075f)); FightKit.Tomato(ball); break;
                case FightGear.Egg: ball = Group(arm[1], "Yumurta", new Vector3(0, .05f, .075f)); FightKit.Egg(ball); break;
                case FightGear.Slipper: ball = Group(arm[1], "Terlik", new Vector3(0, .03f, .14f)); FightKit.Slipper(ball); break;
            }
            if (!ball) return;
            foreach (var c in ball.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(ball, StreetBuilder.Outside);
        }

        // Yürüyüş gözü yerine koyduktan sonra: sarsıntı, kollar ve düşüş.
        void LateUpdate()
        {
            if (!HouseMode.Eye) return;
            var eye = HouseMode.Eye.transform;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (falling > 0)
            {
                falling += dt;
                float k = Mathf.Clamp01(falling / .8f);
                k = k * k;
                eye.localPosition = new Vector3(0, Mathf.Lerp(1.62f, .24f, k), -.35f * k);
                eye.localRotation = Quaternion.Euler(-62 * k, 0, 16 * k);
                return;
            }
            jolt *= Mathf.Exp(-9 * dt);
            if (fight == null || !hands) return;
            eye.localRotation *= Quaternion.Euler(jolt.x, 0, jolt.y);
            var body = me;
            Hold(body.Gear);
            var (wind, hit) = Phase(body);
            var move = body.Now ?? (body.Holding ? FightMove.Heavy : FightMove.Jab);
            bool swings = body.Now != null || body.Holding;
            float t = Time.time, spread = Mathf.Min(.22f, .28f * HouseMode.Eye.aspect);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                bool mine = swings && move is FightMove.Jab or FightMove.Heavy ? sides[0].Arm == side : swings && move is FightMove.Swing or FightMove.Throw && side == 1;
                float w = mine ? wind : 0, h = mine ? hit : 0;
                var at = new Vector3(side * spread, -.150f + .008f * Mathf.Sin(t * 3.6f + side), .38f);
                var turn = new Vector3(-23, -side * 13, side * 21);
                if (body.Guarding) (at, turn) = (new Vector3(side * .115f, -.035f, .34f), new Vector3(-58, -side * 16, side * 30));
                if (body.Stun > 0) at += new Vector3(.03f * Mathf.Sin(t * 13 + i), -.09f, 0);
                if (mine && move is FightMove.Jab or FightMove.Heavy)
                {
                    bool big = move == FightMove.Heavy;
                    float shake = body.Holding ? body.Charge * .004f * Mathf.Sin(t * 60) : 0;
                    at = Vector3.Lerp(at, new Vector3(side * (big ? .29f : .25f) + shake, big ? -.10f : -.14f, big ? .20f : .30f), w);
                    at = Vector3.Lerp(at, new Vector3(side * .045f, -.03f, big ? .80f : .74f), h);
                    turn = Vector3.Lerp(turn, new Vector3(-6, -side * 17, side * 4), h);
                }
                else if (body.Gear == FightGear.Bat && side == 1)
                {
                    // Omuzun üstünden geriye alınır, soldan aşağı savrulur.
                    (at, turn) = (new Vector3(.25f, -.19f, .42f), new Vector3(-8, -14, -16));
                    at = Vector3.Lerp(at, new Vector3(.36f, .02f, .24f), w);
                    turn = Vector3.Lerp(turn, new Vector3(-34, 30, -52), w);
                    at = Vector3.Lerp(at, new Vector3(-.10f, -.11f, .60f), h);
                    turn = Vector3.Lerp(turn, new Vector3(38, -34, 58), h);
                }
                else if (body.Gear == FightGear.Slingshot)
                {
                    if (side == -1) (at, turn) = (new Vector3(-.035f, -.155f, .56f), new Vector3(-6, 6, 0));
                    else
                    {
                        float draw = Mathf.Max(w, .12f);
                        at = new Vector3(.03f, -.035f, .50f - .30f * draw);
                        turn = new Vector3(-4, -10, 24);
                    }
                }
                else if (mine && move == FightMove.Throw)
                {
                    at = Vector3.Lerp(at, new Vector3(.27f, .13f, .16f), w);
                    turn = Vector3.Lerp(turn, new Vector3(-74, 0, 14), w);
                    at = Vector3.Lerp(at, new Vector3(.03f, -.02f, .74f), h);
                    turn = Vector3.Lerp(turn, new Vector3(16, -14, 6), h);
                }
                arm[i].localPosition = Vector3.Lerp(arm[i].localPosition, at, 1 - Mathf.Exp(-34 * dt));
                arm[i].localRotation = Quaternion.Slerp(arm[i].localRotation, Quaternion.Euler(turn), 1 - Mathf.Exp(-34 * dt));
                // Manşet ileri uzanırken dirseğin arkasını da omuza kadar kapatır.
                var elbow = arm[i].localPosition + arm[i].localRotation * (Vector3.back * .37f);
                var shoulder = new Vector3(side * .27f, -.32f, -.03f);
                sleeve[i].localPosition = (elbow + shoulder) * .5f;
                sleeve[i].localRotation = Quaternion.LookRotation(elbow - shoulder);
                sleeve[i].localScale = new Vector3(.139f, .139f, Vector3.Distance(elbow, shoulder) + .16f);
            }
            sling?.Draw(swings ? wind : .1f);
            sling?.Loaded(!swings || hit < .01f);
            // Atılan şey elden çıkınca yenisi toparlanınca gelir.
            if (ball && sling == null && body.Gear != FightGear.Bat) ball.gameObject.SetActive(!(move == FightMove.Throw && body.Now != null && hit > .6f || body.Now != null && body.Elapsed > StreetFight.Moves[(int)FightMove.Throw].Prep));
            float kick = move == FightMove.Kick && body.Now != null ? Mathf.Max(hit, wind * .25f) : 0;
            leg.gameObject.SetActive(kick > .02f);
            leg.localPosition = Vector3.Lerp(new Vector3(.12f, -.80f, .20f), new Vector3(.05f, -.24f, .92f), kick);
            leg.localRotation = Quaternion.Euler(Mathf.Lerp(-10, -16, kick), -4, 0);
            bursting += dt / .17f;
            burst.gameObject.SetActive(bursting < 1);
            burst.localScale = Vector3.one * (.55f + bursting * .5f);
            burst.localRotation = Quaternion.Euler(0, 180, bursting * 40);
        }

        void Spark(Side s)
        {
            if (!hands) return;
            var at = HouseMode.Eye.transform.InverseTransformPoint(s.Body.Frame.position + Vector3.up * 1.42f);
            burst.localPosition = at.z > .2f ? at.normalized * Mathf.Min(at.magnitude - .3f, 1.1f) : new Vector3(0, 0, .8f);
            bursting = 0;
        }

        // ---------- Karşıdakinin duruşu ----------

        void Pose(Side s, float dt)
        {
            var (f, b) = (s.F, s.Body);
            var (wind, hit) = Phase(f);
            var move = f.Now ?? FightMove.Jab;
            float t = Time.time;
            s.Hurt = Mathf.MoveTowards(s.Hurt, 0, dt * 3.4f);
            s.Look = Mathf.MoveTowardsAngle(s.Look, f.Yaw, dt * 420);
            if (f.Away)
            {
                // Uzaktakinin gövdesini kendi yansıması yürütür; burada yalnız bizim vuruşun izi durur.
                if (s.Stain && (s.Blink -= dt) <= 0) { Destroy(s.Stain.gameObject); s.Stain = null; }
                return;
            }
            b.Frame.localRotation = Quaternion.Euler(0, s.Look + (move == FightMove.Heavy || move == FightMove.Swing ? -24 * wind + 22 * hit : 0), 0);
            Held(s);
            Stance(b, f, s.Arm, wind, hit, t, f.Stun > 0, f.Blind > 0);
            if (f.Stun > 0 || f.Blind > 0) b.Bend = 7 * Mathf.Sin(t * 7);
            b.Bend -= 12 * s.Hurt;
            b.Mood = -1;
            b.Look = f.Blind > 0 ? null : HouseMode.Eye.transform.position;
            Dizzy(s, f.Stun > 0);
            if (s.Stain && f.Blind <= 0) { Destroy(s.Stain.gameObject); s.Stain = null; }
            b.Tick(dt, s.Speed);
        }

        /// <summary>Kavgacının kolları ve bacağı; arkadaşın gövdesi de buradan durur.</summary>
        internal static void Stance(Folk b, Fighter f, int side, float wind, float hit, float t, bool stunned, bool blind)
        {
            var move = f.Now ?? (f.Holding ? FightMove.Heavy : FightMove.Jab);
            b.Hands = FolkHands.Box;
            b.Snap = 4;
            b.Steps = null;
            b.Bend = 4;
            float bob = .018f * Mathf.Sin(t * 6);
            Vector3 l = new(-.17f, 1.36f + bob, .34f), r = new(.18f, 1.31f - bob, .28f);
            if (f.Guarding) (l, r) = (new(-.11f, 1.50f, .30f), new(.11f, 1.52f, .28f));
            else if (stunned) (l, r) = (new(-.24f, .95f, .20f), new(.10f, 1.45f, .22f));
            else if (blind) (l, r) = (new(-.12f, 1.52f, .24f), new(.36f + .1f * Mathf.Sin(t * 9), 1.30f, .42f));
            else if (f.Now != null || f.Holding)
                switch (move)
                {
                    case FightMove.Jab:
                    case FightMove.Heavy:
                        bool big = move == FightMove.Heavy;
                        ref var one = ref side > 0 ? ref r : ref l;
                        one = Vector3.Lerp(one, new Vector3(side * (big ? .44f : .32f), big ? 1.36f : 1.22f, big ? -.20f : .02f), wind);
                        one = Vector3.Lerp(one, new Vector3(side * .03f, 1.42f, .80f), hit);
                        b.Bend = 4 - (big ? 6 : 2) * wind + 9 * hit;
                        break;
                    case FightMove.Kick:
                        b.Steps = (new Vector3(-.12f, 0, -.04f), Vector3.Lerp(Vector3.Lerp(new Vector3(.13f, 0, 0), new Vector3(.15f, .34f, -.26f), wind), new Vector3(.05f, .88f, .80f), hit));
                        b.Bend = 4 - 15 * hit;
                        (l, r) = (l + new Vector3(-.1f, -.1f, 0) * hit, r + new Vector3(.12f, -.2f, -.1f) * hit);
                        break;
                    case FightMove.Swing:
                        r = Vector3.Lerp(r, new Vector3(.46f, 1.52f, -.12f), wind);
                        r = Vector3.Lerp(r, new Vector3(-.20f, 1.16f, .60f), hit);
                        b.Bend = 4 + 10 * hit;
                        break;
                    case FightMove.Throw:
                        if (f.Gear == FightGear.Slingshot) (l, r) = (new(-.04f, 1.44f, .62f), new(.05f, 1.46f, .54f - .40f * wind));
                        else
                        {
                            r = Vector3.Lerp(r, new Vector3(.36f, 1.70f, -.16f), wind);
                            r = Vector3.Lerp(r, new Vector3(.10f, 1.48f, .68f), hit);
                        }
                        break;
                }
            else if (f.Gear == FightGear.Slingshot) (l, r) = (new(-.10f, 1.18f, .46f), new(.12f, 1.14f, .34f));
            (b.LeftGoal, b.RightGoal) = (l, r);
        }

        // Elindeki alet: avucun içinde, kolun sallandığı yöne eğik.
        void Held(Side s)
        {
            if (s.Shown != s.F.Gear)
            {
                s.Shown = s.F.Gear;
                if (s.Held) Destroy(s.Held.gameObject);
                s.Held = null;
                if (s.Shown == FightGear.Fists) return;
                var g = s.Held = Group(s.Body.Frame, "Elindeki", Vector3.zero);
                switch (s.Shown)
                {
                    case FightGear.Bat: FightKit.Bat(g); break;
                    case FightGear.Slingshot: FightKit.Slingshot(g); break;
                    case FightGear.Tomato: FightKit.Tomato(g); break;
                    case FightGear.Egg: FightKit.Egg(g); break;
                    case FightGear.Slipper: FightKit.Slipper(g); break;
                }
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            }
            if (!s.Held) return;
            var (wind, hit) = Phase(s.F);
            bool left = s.Shown == FightGear.Slingshot;
            // Terlik topuğundan tutulur: burnu yukarıda, tabanı karşıya bakar.
            bool slipper = s.Shown == FightGear.Slipper;
            s.Held.position = s.Body.Grip(left ? -1 : 1) + Vector3.up * (slipper ? .10f : 0);
            s.Held.localRotation = slipper ? Quaternion.Euler(-78 - 30 * wind + 70 * hit, 0, 0) : s.Shown == FightGear.Bat ? Quaternion.Euler(Mathf.Lerp(18, -34, wind) + 62 * hit, 0, Mathf.Lerp(-14, -38, wind) + 82 * hit) : Quaternion.identity;
        }

        void Dizzy(Side s, bool on)
        {
            if (on && !s.Stars)
            {
                s.Stars = Group(s.Body.Frame, "Yıldızlar", Vector3.zero);
                BrawlGear.Stars(s.Stars);
                foreach (var c in s.Stars.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(s.Stars, StreetBuilder.Outside);
            }
            if (!s.Stars) return;
            if (s.Stars.gameObject.activeSelf != on) s.Stars.gameObject.SetActive(on);
            if (on) s.Stars.SetPositionAndRotation(s.Body.HeadTop + Vector3.up * .10f, Quaternion.Euler(0, Time.time * 270, 0));
        }

        void Smear(Side s, int kind)
        {
            var head = s.Body.Bone("Head");
            if (!head) return;
            if (s.Stain) Destroy(s.Stain.gameObject);
            s.Stain = Group(s.Body.Frame, "Yüzündeki", Vector3.zero);
            FightKit.FaceSplat(s.Stain, kind);
            foreach (var c in s.Stain.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(s.Stain, StreetBuilder.Outside);
            s.Stain.SetPositionAndRotation(s.Body.Mouth + s.Body.Frame.forward * .05f + Vector3.up * .07f, s.Body.Frame.rotation);
            s.Stain.SetParent(head, true);
            s.Blink = 3;
        }

        void Clean(Side s)
        {
            if (s.Stars) Destroy(s.Stars.gameObject);
            if (s.Stain) Destroy(s.Stain.gameObject);
            if (s.Held) Destroy(s.Held.gameObject);
            (s.Stars, s.Stain, s.Held, s.Shown) = (null, null, null, FightGear.Fists);
            if (s.Body == null || !s.Body.Frame) return;
            Rest(s.Body);
        }

        internal static void Rest(Folk b)
        {
            b.Hands = FolkHands.Swing;
            b.LeftGoal = b.RightGoal = null;
            b.Steps = null;
            (b.Bend, b.Mood, b.Snap, b.Look) = (0, 0, 1, null);
        }

        // ---------- Havada uçanlar ----------

        void Toss(int from, FightGear gear)
        {
            var s = sides[from];
            var eye = HouseMode.Eye.transform;
            Vector3 start = from == 0 ? eye.TransformPoint(new Vector3(.06f, -.03f, .72f)) : s.Body.Grip(1), goal;
            bool hits = false;
            Side target = null;
            foreach (var h in fight.Hits) if (h.From == from && h.Move == FightMove.Throw) (hits, target) = (true, sides[h.To]);
            if (hits) goal = target.Body == null ? eye.position + eye.forward * .35f : target.Body.Mouth;
            else
            {
                var way = from == 0 ? eye.forward : s.Body.Frame.forward;
                goal = Physics.Raycast(start, way, out var wall, 16, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? wall.point : start + way * 14 + Vector3.down * 2.5f;
            }
            FightThrow.At(transform, gear, start, goal, Flight, !hits);
        }
    }

    /// <summary>Atılan şey: hafif bir yay çizer, dönerek gider; boşa giderse değdiği yerde iz bırakır.</summary>
    internal sealed class FightThrow : MonoBehaviour
    {
        Vector3 from, to;
        float t, time;
        bool miss;
        FightGear gear;

        internal static void At(Transform parent, FightGear gear, Vector3 from, Vector3 to, float speed, bool miss)
        {
            var g = Group(parent, "Atılan", Vector3.zero);
            switch (gear)
            {
                case FightGear.Slingshot: FightKit.Pebble(g); break;
                case FightGear.Tomato: FightKit.Tomato(g); break;
                case FightGear.Egg: FightKit.Egg(g); break;
                default: FightKit.Slipper(g); break;
            }
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            g.position = from;
            var f = g.gameObject.AddComponent<FightThrow>();
            (f.from, f.to, f.time, f.miss, f.gear) = (from, to, Mathf.Max(.05f, Vector3.Distance(from, to) / speed), miss, gear);
        }

        void Update()
        {
            t += Time.deltaTime / time;
            if (t >= 1)
            {
                if (miss && gear is FightGear.Tomato or FightGear.Egg && Physics.Raycast(from, to - from, out var h, Vector3.Distance(from, to) + .4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var mark = FightKit.Splat(transform.parent, gear == FightGear.Egg ? 1 : 0);
                    mark.SetPositionAndRotation(h.point + h.normal * .01f, Quaternion.FromToRotation(Vector3.up, h.normal));
                    foreach (var c in mark.GetComponentsInChildren<Collider>()) Destroy(c);
                    StreetBuilder.SetLayer(mark, StreetBuilder.Outside);
                    Destroy(mark.gameObject, 25);
                }
                Destroy(gameObject);
                return;
            }
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (.22f * time * 4 * t * (1 - t));
            transform.Rotate(720 * Time.deltaTime, 160 * Time.deltaTime, 0, Space.Self);
        }
    }
}
