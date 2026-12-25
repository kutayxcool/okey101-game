using System;
using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Bilardo: sunucunun bildirdiği vuruş aynı kodla yeniden hesaplanıp oynatılır, sonunda sunucunun yerlerine oturur.
    // Nişan (yön, güç, falso) yalnız bu bilgisayardadır; vurunca dört tam sayı olarak gönderilir.
    internal sealed partial class SportTable
    {
        const float Y = SportKit.Height;
        PoolSpec spec;
        readonly Transform[] balls = new Transform[16];
        readonly Vector2[] spots = new Vector2[16];
        readonly bool[] on = new bool[16];
        readonly float[] sinking = new float[16];   // deliğe düşeli geçen süre; -1: düşmüyor
        readonly Vector2[] holeOf = new Vector2[16];
        readonly Transform[] cues = new Transform[RoomRules.MaxSeats];
        readonly float[] held = new float[RoomRules.MaxSeats];     // 0: dik tutuyor, 1: vuruş duruşunda
        readonly float[] ring = new float[RoomRules.MaxSeats];     // masanın çevresindeki yeri (metre)
        readonly Vector3[] walkAt = new Vector3[RoomRules.MaxSeats];
        LineRenderer aimLine, targetLine, driftLine, ghost, placeRing;

        PoolRun run;
        float runAt, strokeAt = -9, struckPull;
        int moment, shotSeen = -1, shooter = -1;
        float shotAngle;

        // Oyuncunun nişanı.
        internal float Aim, Tilt = .34f, Pull, Side, Top;
        internal bool Placing;
        internal Vector2 PlaceAt;
        internal bool PlaceFits;
        bool placeAsked;
        float sentAt, watchAim;

        internal PoolSpec Spec => spec;
        internal bool Rolling => run != null || info != null && info.stage == (int)PoolStage.Rolling;
        internal bool Aiming => !IsDart && MyTurn && info.stage == (int)PoolStage.Aiming && !Rolling;
        /// <summary>Fare yön veriyor: imleç kilitlenir.</summary>
        internal bool Steering => IsDart ? CanThrow : Aiming && !Placing;
        internal int CueBall(int seat) => spec.Pockets ? 0 : seat == info.starter ? 0 : 1;
        internal Vector2 CueSpot => spots[CueBall(me)];

        void BuildPool(PoolSpec s)
        {
            spec = s;
            for (int i = 0; i < s.Balls; i++)
            {
                balls[i] = SportKit.Ball(table, s, i);
                balls[i].localRotation = UnityEngine.Random.rotationUniform;
                sinking[i] = -1;
            }
            aimLine = Line("Nişan", .0035f, 0xf4f1e2, 2);
            targetLine = Line("Hedef yönü", .0045f, 0xffd257, 2);
            driftLine = Line("Beyazın yolu", .0025f, 0xb9c6d8, 2);
            ghost = Line("Temas", .0028f, 0xf4f1e2, 28, true);
            placeRing = Line("Beyazın yeri", .005f, 0x63e08a, 36, true);
            cues[me] = SportKit.Cue(root);
            cues[me].gameObject.SetActive(false);
        }

        // Çuha düzlemindeki noktanın kökün yerelindeki yeri.
        Vector3 Flat(Vector2 p, float up = .004f) => P(p.x, Y + up, p.y);

        void RefreshPool(ParlorInfo before)
        {
            if (info.balls.Length == 0) return;
            bool fresh = before == null || before.balls.Length != info.balls.Length;
            if (fresh)
            {
                shotSeen = info.shotSeq;
                Aim = DefaultAim();
            }
            if (info.shotSeq < shotSeen) shotSeen = info.shotSeq; // yeni maç
            if (info.shotSeq > shotSeen && info.stage == (int)PoolStage.Rolling)
            {
                shotSeen = info.shotSeq;
                shooter = info.turnSeat;
                var shot = new PoolShot(info.shot[0], info.shot[1], info.shot[2], info.shot[3]);
                Snap();
                run = PoolTable.Run(spec, info.balls, CueBall(shooter), shot);
                moment = 0;
                shotAngle = shot.Angle / 1000f;
                bool mine = shooter == me;
                if (!mine) { strokeAt = Time.time; struckPull = shot.Power / 1000f; }
                runAt = Time.time + (mine ? .02f : .40f);
                Placing = false;
                Pull = 0;
            }
            if (run == null) Snap();
            bool turned = before == null || before.turnSeat != info.turnSeat || before.stage != info.stage;
            if (turned && Aiming)
            {
                // Faulden sonra beyaz elle konur; açılışta yeri hazırdır, istenirse F ile taşınır.
                Placing = info.inHand && !info.breaking;
                PlaceAt = CueSpot;
                Side = Top = Pull = 0;
                Aim = DefaultAim();
            }
            if (!Aiming) Placing = false;
            placeAsked = false;
        }

        // Beyazdan en yakın uygun topa bakan başlangıç yönü.
        float DefaultAim()
        {
            int cue = CueBall(me);
            var from = At(info.balls, cue);
            float best = float.MaxValue, angle = 0;
            int mine = info.groups.Length > me ? info.groups[me] : 0;
            for (int i = 0; i < spec.Balls; i++)
            {
                if (i == cue || !PoolTable.On(info.balls, i)) continue;
                if (spec.Pockets && !info.breaking && mine != 0 && (int)PoolGame.GroupOf(i) != mine && !(i == 8 && Left(me) == 0)) continue;
                var d = At(info.balls, i) - from;
                if (d.sqrMagnitude >= best) continue;
                best = d.sqrMagnitude;
                angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            }
            return angle;
        }

        /// <summary>Koltuğun masada kalan top sayısı; takım belli değilse 7.</summary>
        internal int Left(int seat)
        {
            int mine = info.groups.Length > seat ? info.groups[seat] : 0;
            if (mine == 0) return 7;
            int left = 0;
            for (int i = 1; i < 16; i++) if ((int)PoolGame.GroupOf(i) == mine && PoolTable.On(info.balls, i)) left++;
            return left;
        }

        static Vector2 At(int[] packed, int i) => new((float)PoolTable.X(packed, i), (float)PoolTable.Y(packed, i));

        // Toplar sunucunun bildirdiği yerlere oturur.
        void Snap()
        {
            for (int i = 0; i < spec.Balls; i++)
            {
                bool here = PoolTable.On(info.balls, i);
                if (here) Move(i, At(info.balls, i));
                if (here || sinking[i] < 0) Show(i, here);
            }
        }

        void Show(int i, bool here)
        {
            on[i] = here;
            if (here) sinking[i] = -1;
            if (balls[i].gameObject.activeSelf != here) balls[i].gameObject.SetActive(here);
        }

        // Topu yeni yerine götürür; yolu kadar yuvarlanır.
        void Move(int i, Vector2 to)
        {
            var d = to - spots[i];
            float far = d.magnitude;
            if (far > 1e-6f && far < .25f)
                balls[i].localRotation = Quaternion.AngleAxis(far / (float)spec.R * Mathf.Rad2Deg, new Vector3(d.y, 0, -d.x) / far) * balls[i].localRotation;
            spots[i] = to;
            balls[i].localPosition = P(to.x, (float)spec.R, to.y);
        }

        void TickPool(float dt)
        {
            Calm();
            Replay(dt);
            // Sarhoş el ıstakayı tutamaz: nişan kendiliğinden kayar.
            if (Aiming && CareerNeeds.Reel > .02f) Aim += (Mathf.Sin(Time.time * 1.7f) + Mathf.Sin(Time.time * 4.3f) * .8f) * CareerNeeds.Reel * 2.6f * dt;
            for (int i = 0; i < spec.Balls; i++)
            {
                if (sinking[i] < 0) continue;
                sinking[i] += dt;
                float t = sinking[i];
                var p = Vector2.Lerp(spots[i], holeOf[i], Mathf.Clamp01(t * 12));
                balls[i].localPosition = P(p.x, (float)spec.R - Mathf.Min(.12f, 4.9f * t * t + .15f * t), p.y);
                if (t > .16f) { sinking[i] = -1; Show(i, false); }
            }
            Guide();
            for (int s = 0; s < n; s++)
            {
                if (s == me) MyCue();
                else if (folk[s] != null) Player(s, dt);
            }
            // Karşıdakiler nişanı görsün: saniyede en çok beş kez.
            if (Steering && app.link && Time.time >= sentAt && Mathf.Abs(Mathf.DeltaAngle(watchAim, Aim)) > .3f && People() > 1)
            {
                sentAt = Time.time + .2f;
                watchAim = Aim;
                app.link.Send(Intent.PoolAim, Milli(Aim));
            }
        }

        int People()
        {
            int k = 0;
            foreach (var c in view.chairs) if (c.name != null && !c.bot) k++;
            return k;
        }

        static int Milli(float degrees) => Mathf.RoundToInt(Mathf.Repeat(degrees, 360) * 1000) % PoolShot.FullTurn;

        void Replay(float dt)
        {
            if (run == null || Time.time < runAt) return;
            float t = Time.time - runAt;
            float at = t * PoolRun.Rate;
            int a = Mathf.Min((int)at, run.Frames.Count - 1), b = Mathf.Min(a + 1, run.Frames.Count - 1);
            float f = Mathf.Clamp01(at - a);
            while (moment < run.Moments.Count && run.Moments[moment].Time <= t)
            {
                var m = run.Moments[moment++];
                float power = (float)m.Power;
                switch (m.Kind)
                {
                    case PoolSound.Cue: Play(SportKit.Tone.Cue, .35f + power * .09f); break;
                    case PoolSound.Ball: Play(SportKit.Tone.Clack, Mathf.Clamp(power * .22f, .03f, .95f)); break;
                    case PoolSound.Rail: Play(SportKit.Tone.Rail, Mathf.Clamp(power * .13f, .03f, .6f)); break;
                    case PoolSound.Pocket:
                        Play(SportKit.Tone.Pocket, .75f);
                        var h = spec.Holes[Mathf.Clamp(m.Other, 0, 5)];
                        holeOf[m.Ball] = new Vector2((float)h.x, (float)h.y);
                        sinking[m.Ball] = 0;
                        on[m.Ball] = false;
                        break;
                }
            }
            for (int i = 0; i < spec.Balls; i++)
            {
                if (!on[i] || sinking[i] >= 0) continue;
                float x = run.Frames[a][i * 2], y = run.Frames[a][i * 2 + 1], x2 = run.Frames[b][i * 2], y2 = run.Frames[b][i * 2 + 1];
                if (float.IsNaN(x)) continue;
                Move(i, float.IsNaN(x2) ? new Vector2(x, y) : Vector2.Lerp(new Vector2(x, y), new Vector2(x2, y2), f));
            }
            if (t < run.Duration + .12f) return;
            // Sunucu sonucu bildirdiyse yerler oradan, bildirmediyse hesaplanan son yerlerden sürer.
            run = null;
            if (info.stage != (int)PoolStage.Rolling)
            {
                Snap();
                if (Aiming) { PlaceAt = CueSpot; Aim = DefaultAim(); Placing = info.inHand && !info.breaking; }
            }
        }

        // ---------- Nişan çizgisi ----------

        // Beyazın gittiği yönde ilk değdiği şey: top numarası ya da -1 (bant).
        (float far, int ball, Vector2 normal) Cast(Vector2 from, Vector2 d, int skip)
        {
            float r = (float)spec.R, best = 9;
            int hit = -1;
            var normal = Vector2.zero;
            float ax = (float)spec.A - r, by = (float)spec.B - r;
            if (Mathf.Abs(d.x) > 1e-5f)
            {
                float t = (Mathf.Sign(d.x) * ax - from.x) / d.x;
                if (t > 0 && t < best) { best = t; normal = new(-Mathf.Sign(d.x), 0); }
            }
            if (Mathf.Abs(d.y) > 1e-5f)
            {
                float t = (Mathf.Sign(d.y) * by - from.y) / d.y;
                if (t > 0 && t < best) { best = t; normal = new(0, -Mathf.Sign(d.y)); }
            }
            for (int i = 0; i < spec.Balls; i++)
            {
                if (i == skip || !on[i]) continue;
                var c = spots[i] - from;
                float along = Vector2.Dot(c, d), off = c.sqrMagnitude - along * along, gap = 4 * r * r - off;
                if (along <= 0 || gap < 0) continue;
                float t = along - Mathf.Sqrt(gap);
                if (t < 0 || t >= best) continue;
                best = t;
                hit = i;
                normal = (from + d * t - spots[i]).normalized;
            }
            return (best, hit, normal);
        }

        void Guide()
        {
            bool shown = Steering;
            aimLine.enabled = ghost.enabled = shown;
            targetLine.enabled = driftLine.enabled = false;
            placeRing.enabled = Placing;
            float r = (float)spec.R;
            if (Placing)
            {
                Move(CueBall(me), PlaceAt);
                placeRing.sharedMaterial = Paint(PlaceFits ? 0x63e08a : 0xf05a4a, true);
                Circle(placeRing, PlaceAt, r * 1.7f);
                return;
            }
            if (!shown) return;
            var from = CueSpot;
            var d = new Vector2(Mathf.Cos(Aim * Mathf.Deg2Rad), Mathf.Sin(Aim * Mathf.Deg2Rad));
            var (far, ball, normal) = Cast(from, d, CueBall(me));
            var stop = from + d * far;
            aimLine.SetPosition(0, Flat(from + d * (r * 1.15f), r));
            aimLine.SetPosition(1, Flat(stop - d * r, r));
            Circle(ghost, stop, r, r);
            if (ball >= 0)
            {
                // Vurulan topun yönü, sonra beyazın sapması. Çizgiler bilerek kısadır: yönü sezdirir, deliği göstermez.
                targetLine.enabled = true;
                float cut = Mathf.Clamp01(-Vector2.Dot(d, normal));
                targetLine.SetPosition(0, Flat(spots[ball] - normal * r, r));
                targetLine.SetPosition(1, Flat(spots[ball] - normal * (r + .025f + .075f * cut), r));
                var side = d + normal * cut;
                if (side.sqrMagnitude < .0004f) return;
                driftLine.enabled = true;
                driftLine.SetPosition(0, Flat(stop, r));
                driftLine.SetPosition(1, Flat(stop + side * .065f, r));
            }
            else
            {
                var back = d - 2 * Vector2.Dot(d, normal) * normal;
                driftLine.enabled = true;
                driftLine.SetPosition(0, Flat(stop, r));
                driftLine.SetPosition(1, Flat(stop + back * (spec.Pockets ? .055f : .1375f), r));
            }
        }

        void Circle(LineRenderer l, Vector2 c, float r, float up = .003f)
        {
            for (int i = 0; i < l.positionCount; i++)
            {
                float a = i * 2 * Mathf.PI / l.positionCount;
                l.SetPosition(i, Flat(c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), up));
            }
        }

        // ---------- Elle koyma ----------

        /// <summary>İmlecin çuhadaki yeri; ışın masayı kesmiyorsa boş.</summary>
        internal Vector2? OnCloth(Ray world)
        {
            var o = root.InverseTransformPoint(world.origin);
            var d = root.InverseTransformDirection(world.direction);
            if (d.y > -.01f) return null;
            var p = o + d * ((Y + (float)spec.R - o.y) / d.y);
            return new Vector2(p.x, p.z);
        }

        internal void Hover(Vector2 p)
        {
            float a = (float)(spec.A - spec.R), b = (float)(spec.B - spec.R);
            PlaceAt = new(Mathf.Clamp(p.x, -a, info.breaking ? -(float)spec.A / 2 : a), Mathf.Clamp(p.y, -b, b));
            PlaceFits = true;
            for (int i = 1; i < spec.Balls; i++)
                if (on[i] && (spots[i] - PlaceAt).magnitude < 2 * spec.R + .0004f) PlaceFits = false;
        }

        internal bool Drop()
        {
            if (!PlaceFits || placeAsked) return false;
            placeAsked = true;
            Placing = false;
            app.link.Send(Intent.PoolPlace, ids: new[] { Mathf.RoundToInt(PlaceAt.x / (float)PoolTable.Unit), Mathf.RoundToInt(PlaceAt.y / (float)PoolTable.Unit) });
            Aim = DefaultAimFrom(PlaceAt);
            return true;
        }

        float DefaultAimFrom(Vector2 p)
        {
            info.balls[0] = Mathf.RoundToInt(p.x / (float)PoolTable.Unit);
            info.balls[1] = Mathf.RoundToInt(p.y / (float)PoolTable.Unit);
            return DefaultAim();
        }

        internal void Strike(float power)
        {
            if (!Steering) return;
            struckPull = Pull;
            strokeAt = Time.time;
            app.link.Send(Intent.PoolShoot, ids: new[] { Milli(Aim), Mathf.RoundToInt(Mathf.Clamp01(power) * PoolShot.Scale), Mathf.RoundToInt(Side * PoolShot.Scale), Mathf.RoundToInt(Top * PoolShot.Scale) });
            Pull = 0;
        }

        // ---------- Istaka ----------

        // Istakanın duruşu: ucu topun gerisinde, sapı bandın üstünden geçecek kadar kalkık.
        (Vector3 tip, Quaternion rot) CuePose(Vector2 ball, float angle, float back, float side, float top)
        {
            var d = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float r = (float)spec.R;
            // Geriye doğru bandın burnuna kalan yol.
            float room = 9;
            if (Mathf.Abs(d.x) > 1e-4f) room = Mathf.Min(room, (Mathf.Sign(-d.x) * (float)spec.A - ball.x) / -d.x);
            if (Mathf.Abs(d.y) > 1e-4f) room = Mathf.Min(room, (Mathf.Sign(-d.y) * (float)spec.B - ball.y) / -d.y);
            float lift = Mathf.Clamp(Mathf.Atan2(.036f, Mathf.Max(.02f, room)) * Mathf.Rad2Deg, 2.6f, 30);
            var forward = P(d.x, 0, d.y);
            var right = Vector3.Cross(Vector3.up, forward);
            var rot = Quaternion.LookRotation(forward) * Quaternion.Euler(lift, 0, 0);
            var center = P(ball.x, Y + r, ball.y) + right * (side * r * .52f) + rot * Vector3.up * (top * r * .52f);
            return (center - rot * Vector3.forward * (r + back), rot);
        }

        // Vuruştan sonra ıstaka: ileri sürülür, az izler, çekilir. Dönen değer topa uzaklığı.
        float Stroke(float t, float pulled, float wind)
        {
            float far = .03f + pulled * .26f;
            if (t < wind) return Mathf.Lerp(.03f, far, Mathf.SmoothStep(0, 1, t / wind));
            t -= wind;
            if (t < .07f) return Mathf.Lerp(far, .001f, t / .07f);
            return Mathf.Lerp(.001f, -.05f - .06f * pulled, Mathf.Clamp01((t - .07f) / .09f));
        }

        void MyCue()
        {
            var cue = cues[me];
            float t = Time.time - strokeAt;
            bool swinging = t < .55f && shooter == me || t < .25f && !Rolling;
            bool shown = Steering || swinging;
            if (cue.gameObject.activeSelf != shown) cue.gameObject.SetActive(shown);
            if (!shown) return;
            bool after = swinging && !Steering;
            var ball = after && run != null ? At(info.balls, CueBall(me)) : CueSpot;
            float breath = .004f * Mathf.Sin(Time.time * 1.9f);
            var (tip, rot) = CuePose(ball, after ? shotAngle : Aim, after ? Stroke(t, struckPull, 0) : .03f + breath + Pull * .26f, Side, Top);
            if (after && run == null) (tip, rot) = CuePose(ball, Aim, Stroke(t, struckPull, 0), Side, Top);
            cue.localPosition = tip;
            cue.localRotation = rot;
        }

        void LoseCue(int s)
        {
            if (cues[s]) UnityEngine.Object.Destroy(cues[s].gameObject);
            cues[s] = null;
        }

        // ---------- Rakibin yürüyüşü ve duruşu ----------

        Vector2 Lane => new((float)spec.A + SportKit.Rail + .36f, (float)spec.B + SportKit.Rail + .36f);

        // Masanın çevresindeki yol: dikdörtgenin çevresinde s metre ilerideki nokta.
        Vector2 Around(float s)
        {
            var h = Lane;
            float w = 2 * h.x, d = 2 * h.y;
            s = Mathf.Repeat(s, 2 * (w + d));
            if (s < w) return new(-h.x + s, -h.y);
            s -= w;
            if (s < d) return new(h.x, -h.y + s);
            s -= d;
            if (s < w) return new(h.x - s, h.y);
            return new(-h.x, h.y - (s - w));
        }

        float RingAt(Vector2 p)
        {
            float best = float.MaxValue, at = 0, all = 4 * (Lane.x + Lane.y);
            for (float s = 0; s < all; s += .05f)
            {
                float d = (Around(s) - p).sqrMagnitude;
                if (d < best) { best = d; at = s; }
            }
            return at;
        }

        void PlacePlayer(int s)
        {
            if (!cues[s]) cues[s] = SportKit.Cue(root, new[] { 0x3a1210, 0x14233e, 0x16382a, 0x4a2c12 }[s & 3]);
            ring[s] = RingAt(new Vector2(Lane.x, .3f));
            var p = Around(ring[s]);
            folk[s].Frame.localPosition = walkAt[s] = P(p.x, 0, p.y);
            folk[s].Frame.localRotation = Quaternion.LookRotation(P(-p.x, 0, -p.y));
            held[s] = 0;
        }

        void Player(int s, float dt)
        {
            var f = folk[s];
            bool turn = info.turnSeat == s && info.winners.Length == 0;
            bool struck = shooter == s && Time.time - strokeAt < 1.2f;
            bool ready = turn && !Rolling && (info.lining || !view.chairs[s].bot) || struck;
            var ball = struck && run != null ? At(info.balls, CueBall(s)) : spots[CueBall(s)];
            float angle = struck ? shotAngle : info.aim / 1000f;
            var d = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var side = new Vector2(d.y, -d.x); // sağ taraf
            // Duruş yeri: vuruş çizgisinin masadan çıktığı nokta, biraz solunda (ıstaka sağ kalçanın yanından geçer).
            float ax = (float)spec.A + SportKit.Rail + .13f, by = (float)spec.B + SportKit.Rail + .13f, exit = 9;
            if (Mathf.Abs(d.x) > 1e-4f) exit = Mathf.Min(exit, (Mathf.Sign(-d.x) * ax - ball.x) / -d.x);
            if (Mathf.Abs(d.y) > 1e-4f) exit = Mathf.Min(exit, (Mathf.Sign(-d.y) * by - ball.y) / -d.y);
            exit = Mathf.Max(exit, .62f);
            var stance = ball - d * exit - side * .19f;

            var here = new Vector2(f.Frame.localPosition.x, f.Frame.localPosition.z);
            Vector2 goal;
            if (ready)
            {
                float to = RingAt(stance), all = 4 * (Lane.x + Lane.y);
                float way = Mathf.Repeat(to - ring[s] + all / 2, all) - all / 2;
                if (Mathf.Abs(way) > .12f && (here - stance).magnitude > .32f)
                {
                    ring[s] += Mathf.Clamp(way, -1.9f * dt, 1.9f * dt);
                    goal = Around(ring[s]);
                }
                else { goal = stance; ring[s] = to; }
            }
            else
            {
                // Sırası değilse bir adım çekilip seyreder; nişan alanın arkasında durmaz, masanın öbür yanına geçer.
                ring[s] = RingAt(here);
                if (Aiming && !Placing)
                {
                    var from = new Vector2(Mathf.Cos(Aim * Mathf.Deg2Rad), Mathf.Sin(Aim * Mathf.Deg2Rad));
                    float all = 4 * (Lane.x + Lane.y), way = Mathf.Repeat(ring[s] - RingAt(CueSpot - from * 1.6f) + all / 2, all) - all / 2;
                    if (Mathf.Abs(way) < 2.1f) ring[s] += (way < 0 ? -1 : 1) * Mathf.Min(1.7f * dt, 2.1f - Mathf.Abs(way));
                }
                goal = Around(ring[s]);
            }
            var next = Vector2.MoveTowards(here, goal, 1.9f * dt);
            float speed = (next - here).magnitude / Mathf.Max(dt, .001f);
            f.Frame.localPosition = P(next.x, 0, next.y);
            bool set = ready && (next - stance).magnitude < .05f;
            held[s] = Mathf.MoveTowards(held[s], set ? 1 : 0, dt * (struck ? 6 : 2.6f));
            float w = Mathf.SmoothStep(0, 1, held[s]);
            var face = set ? P(d.x, 0, d.y) : speed > .3f ? P(next.x - here.x, 0, next.y - here.y) : P(-next.x, 0, -next.y);
            if (face.sqrMagnitude > 1e-6f)
                f.Frame.localRotation = Quaternion.Slerp(f.Frame.localRotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * 9));
            f.Bend = 58 * w;

            float t = Time.time - strokeAt;
            float back = struck ? Stroke(t, struckPull, .33f) : .05f + .05f * Mathf.Abs(Mathf.Sin(Time.time * 2.6f)); // topa ölçü alır
            var (tip, rot) = CuePose(ball, angle, back, 0, 0);
            var hold = f.Frame.localRotation * P(.33f, 0, .20f) + f.Frame.localPosition;
            var up = Quaternion.LookRotation(Vector3.up, f.Frame.localRotation * Vector3.back);
            var cue = cues[s];
            cue.localPosition = Vector3.Lerp(hold + Vector3.up * (SportKit.CueLength + .02f), tip, w);
            cue.localRotation = Quaternion.Slerp(up, rot, w);
            Vector3 Hand(float along) => f.Frame.InverseTransformPoint(root.TransformPoint(cue.localPosition - cue.localRotation * Vector3.forward * along));
            // Köprü eli topun gerisinde, yetişebildiği yerde; kavrama eli sapta.
            float reach = Mathf.Clamp(exit - .74f, .20f, .9f);
            f.RightGoal = w > .3f ? Hand(Mathf.Min(SportKit.CueLength - .12f, exit + .06f)) + P(0, -.02f, 0) : P(.33f, 1.08f, .20f);
            f.LeftGoal = w > .3f ? Hand(reach) + P(-.01f, .0f, 0) : (Vector3?)null;
            f.Look = root.TransformPoint(set ? P(ball.x + d.x * .6f, Y, ball.y + d.y * .6f) : P(spots[0].x, Y, spots[0].y));
            f.Tick(dt, speed);
        }

        // ---------- Kamera ----------

        float dodge;
        (Vector3 at, Vector3 look, Vector3 up, float fov, float ease) PoolEye(float topDown)
        {
            float wide = (float)spec.B + .28f;
            if (Placing || topDown > .5f)
            {
                float high = 2.98f, fov = Mathf.Max(2 * Mathf.Atan(wide / (high - Y)), 2 * Mathf.Atan(((float)spec.A + .28f) / app.MainCamera.aspect / (high - Y))) * Mathf.Rad2Deg;
                return (P(0, high, -.001f), P(0, Y, 0), Vector3.forward, fov, 9);
            }
            if (Steering || Time.time - strokeAt < .5f && shooter == me)
            {
                bool after = !Steering;
                float angle = (after ? shotAngle : Aim) * Mathf.Deg2Rad;
                var ball = after ? At(info.balls, CueBall(me)) : CueSpot;
                var d = P(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var c = P(ball.x, Y, ball.y);
                float t = Mathf.Clamp01(Tilt);
                bool near = app.board != null && app.board.Zooming;
                float far = Mathf.Lerp(.66f, 1.25f, t) * (near ? .72f : 1), high = Mathf.Lerp(.20f, .92f, t) * (near ? .8f : 1);
                return (c - d * far + Vector3.up * high, c + d * Mathf.Lerp(.55f, .30f, t) + Vector3.up * .03f, Vector3.up, 50, 16);
            }
            if (Rolling && shooter == me)
            {
                float angle = shotAngle * Mathf.Deg2Rad;
                var d = P(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                return (-d * 1.75f + P(0, Y + 1.32f, 0), P(0, Y - .05f, 0) + d * .1f, Vector3.up, 54, 2.6f);
            }
            // Seyir: rakip kameranın önüne gelirse kamera masanın çevresinde ondan uzağa kayar.
            float push = 0;
            for (int s = 0; s < n; s++)
            {
                if (folk[s] == null) continue;
                var p = folk[s].Frame.localPosition;
                float apart = Mathf.DeltaAngle(Mathf.Atan2(-p.z, p.x) * Mathf.Rad2Deg, Orbit);
                if (Mathf.Abs(apart) < 62) push = (apart < 0 ? -1 : 1) * (62 - Mathf.Abs(apart));
            }
            dodge = Mathf.MoveTowards(dodge, push, 110 * Time.deltaTime);
            float o = (Orbit + dodge) * Mathf.Deg2Rad, r = (float)spec.A + 1.05f;
            return (P(Mathf.Cos(o) * r, OrbitHeight, -Mathf.Sin(o) * r * .92f), P(0, Y + .02f, 0), Vector3.up, 48, 4);
        }
    }
}
