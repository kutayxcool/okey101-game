using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Gecenin konukları: hatırlı misafir ve koruması, maskeli soyguncular, polis, denetçi. Büyük ikramiye kutlaması.
    internal sealed partial class PalaceLife
    {
        // Senaryolu yürüyen: duraklarını sırayla gezer, sonunda çıkıp gider.
        sealed class Extra
        {
            public FolkWalker W;
            public readonly List<(Vector3 at, float yaw, float stay)> Tour = new();
            public int Stop;
            public float Until;
            public bool Going;
            public Transform Thing;
        }

        readonly List<Extra> robbers = new(), police = new();
        Extra inspector;
        Transform car;

        // ---------- Hatırlı misafir ----------

        FolkWalker vip, shadow;                          // misafir ve arkasında duran koruması
        Chair vipChair;
        Balloon balloon;
        int vipShown = -1;
        internal DecorBody VipTable => vipChair?.Body;
        FolkWalker VipHere => vip;
        Chair VipChair => vip != null ? vipChair : null;
        /// <summary>Misafir oturdu: konuşmayı açacak olan bağlanır.</summary>
        internal System.Action<Transform> VipCame, InspectorCame;

        // Sevdiği oyunun masası; varsa VIP salondaki.
        Chair Favourite(int game)
        {
            Chair best = null;
            foreach (var c in all)
            {
                if (!c.Body || c.Body.Item.id != game || c.Seat != 1) continue;
                if (best == null || c.At.x < -17 && best.At.x > -17) best = c;
            }
            return best;
        }

        void Guest(float dt)
        {
            int who = V.VipInside ? V.H.vip : -1;
            if (who != vipShown && vip != null)
            {
                // Gidiyor: kalkar, koruması ardından yürür.
                balloon?.Free();
                balloon = null;
                foreach (var w in new[] { vip, shadow })
                {
                    if (w == null) continue;
                    w.Folk.Sitting = false;
                    var r = new Roamer { W = w };
                    if (vipChair != null && w == vip) w.At = vipChair.Side;
                    roamers.Add(r);
                    Leave(r);
                }
                vip = shadow = null;
                vipChair = null;
            }
            if (who < 0) { vipShown = -1; return; }
            if (vip == null)
            {
                var v = HouseVip.All[who];
                var chair = Favourite(v.Game);
                var at = chair != null ? chair.At : palace.Vip ? Palace.VipMid : P(-6, 0, -6);
                if (Seen(at)) return;
                if (chair != null && chair.W != null) Clear(chair);
                var (style, look) = OwnLife.Looks(v.Face);
                var f = Folk.Create(palace.Live, style, Cosmetics.Set(look, Cosmetics.Slot.Jewelry, 1), v.Face);
                var g = Folk.Create(palace.Live, 0, Cosmetics.Set(0, Cosmetics.Slot.Outfit, Cosmetics.BlackSuit), 971);
                if (f == null || g == null) return;
                SalonDress.Formal(f.Frame);
                SalonDress.Formal(g.Frame);
                if (Cosmetics.Get(look, Cosmetics.Slot.Hair) > 0) f.Evening(who % 2 == 0 ? 0x5a1a5e : 0x8a1230);
                vipShown = who;
                vipChair = chair;
                vip = new FolkWalker { Folk = f, Pace = 1.15f };
                shadow = new FolkWalker { Folk = g, Pace = 1.15f };
                if (chair != null) { Aside(chair); vip.At = chair.At; vip.Facing = Quaternion.Euler(0, chair.Yaw, 0); f.Sitting = true; f.Hands = FolkHands.Table; }
                else { vip.At = Nav.Nearest(at); vip.Facing = Quaternion.Euler(0, 90, 0); f.Hands = FolkHands.Fold; }
                for (int i = 0; i < 12; i++) f.Tick(.1f, 0);
                var back = vip.Facing * P(.75f, 0, -1.15f);
                shadow.At = Nav.Nearest(P(vip.At.x, vip.At.y > 4 ? Palace.Up : 0, vip.At.z) + back);
                shadow.Facing = vip.Facing;
                g.Hands = FolkHands.Fold;
                VipCame?.Invoke(f.Frame);
            }
            bool wish = V.H.vipWish >= 0;
            if (wish && balloon == null) balloon = Balloon.Make(palace.Live, -1);
            else if (!wish && balloon != null) { balloon.Free(); balloon = null; }
            float now = Time.time;
            var face = vip.Folk;
            face.Look = Scared ? Threat : (HouseMode.Eye.transform.position - face.Frame.position).sqrMagnitude < 9 ? HouseMode.Eye.transform.position : vip.Folk.Frame.TransformPoint(P(Mathf.Sin(now * .5f) * .5f, .85f, .9f));
            face.Talking = wish && (int)(now * .6f) % 2 == 0;
            face.Hands = Scared ? FolkHands.Up : wish ? FolkHands.Point : (int)(now * .21f) % 4 == 0 ? FolkHands.Chin : vipChair != null ? FolkHands.Table : FolkHands.Fold;
            vip.Pose(dt, Every(vip.At));
            shadow.Folk.Look = shadow.Folk.Frame.TransformPoint(P(Mathf.Sin(now * .3f) * 3, 1.4f, 3));
            shadow.Pose(dt, Every(shadow.At));
            balloon?.Tick(face.HeadTop + Vector3.up * .20f, null, V);
        }

        // ---------- Soygun ----------

        bool Robbing => V.Robbed;
        bool Threatened => V.RobberyComing || V.Robbed;
        /// <summary>Maskeliler içeride: herkes ellerini kaldırır.</summary>
        bool Scared => V.Robbed && robbers.Count > 0;
        Vector3 Threat => robbers.Count > 0 ? robbers[0].W.Folk.HeadTop : palace.transform.TransformPoint(Palace.Teller);
        internal int Robbers => robbers.Count;
        internal int Officers => police.Count;
        bool wasRobbed, held;

        void Heist(float dt)
        {
            // Uyarı: kapının önünde farları sönük siyah bir araba.
            if (Threatened != (bool)car)
            {
                if (car) { Destroy(car.gameObject); car = null; }
                else { car = Root(palace.Live, "Kaçış arabası"); Automobile(car, P(7.6f, 0, 12.0f), 40, 0x0a0a0c, CarStyle.Sedan); StreetBuilder.SetLayer(car, StreetBuilder.Outside); }
            }
            if (V.Robbed)
            {
                wasRobbed = true;
                held = V.H.locked && V.H.alarmed;
                if (robbers.Count == 0)
                    for (int i = 0; i < 3; i++)
                    {
                        var e = Bring(new[] { 3, 1, 3 }[i], Cosmetics.BlackSuit, 800 + i, P(6.4f - i * .9f, 0, 10.0f + i * .5f), 2.9f);
                        if (e == null) return;
                        Mask(e.W.Folk);
                        e.Thing = Bag(e.W.Folk.Frame);
                        e.Tour.Add((i switch { 0 => P(12.1f, 0, -6.05f), 1 => P(13.8f, 0, -6.05f), _ => P(9.0f, 0, -7.4f) }, i == 2 ? 230 : 0, 999));
                        Send(e);
                        robbers.Add(e);
                    }
            }
            else if (wasRobbed)
            {
                wasRobbed = false;
                foreach (var r in robbers)
                {
                    r.Going = true;
                    if (held) continue;                  // yakalandılar: polis onları alıp götürür
                    r.W.Pace = 3.1f;
                    r.W.Go(Nav.Path(r.W.At, P(8, 0, 9.4f)));
                    r.W.Path.Add(P(17, 0, 27));
                }
                if (held)
                    for (int i = 0; i < 3; i++)
                    {
                        var e = Bring(i == 1 ? 7 : i == 0 ? 0 : 3, 1, 900 + i, P(-5 + i * .8f, 0, 10 + i * .3f), 2.7f);
                        if (e == null) break;
                        OwnDen.Cap(e.W.Folk);
                        var by = robbers[Mathf.Min(i, robbers.Count - 1)].W.At;
                        e.Tour.Add((Nav.Nearest(by + P(-.9f, 0, -.9f)), 40, 3.4f));
                        Send(e);
                        police.Add(e);
                    }
            }
            for (int i = robbers.Count - 1; i >= 0; i--)
            {
                var r = robbers[i];
                var f = r.W.Folk;
                r.W.Move(dt, r.Going ? P(99, 0, 99) : eye, walking);
                bool caught = r.Going && held;
                if (r.W.There)
                {
                    if (r.Going && !held) { r.W.Free(); robbers.RemoveAt(i); continue; }
                    if (r.Tour.Count > 0) r.W.Turn(r.Tour[0].yaw, dt, 300);
                }
                f.Hands = caught ? FolkHands.Up : !r.W.There ? FolkHands.Swing : i == 2 ? FolkHands.Point : FolkHands.Shove;
                f.Talking = !caught && r.W.There;
                f.Look = i == 2 ? HouseMode.Eye.transform.position : null;
                f.Tick(dt, r.W.Speed);
                Sun(f.Frame);
            }
            for (int i = police.Count - 1; i >= 0; i--)
            {
                var c = police[i];
                c.W.Move(dt, P(99, 0, 99), walking);
                if (c.W.There)
                {
                    if (c.Going) { c.W.Free(); police.RemoveAt(i); continue; }
                    c.W.Turn(c.Tour[0].yaw, dt);
                    if (c.Until == 0) c.Until = Time.time + c.Tour[0].stay;
                    if (Time.time > c.Until)
                    {
                        // Birer maskeliyi önüne katıp çıkar.
                        c.Going = true;
                        c.W.Pace = 1.4f;
                        c.W.Go(Nav.Path(c.W.At, P(-8, 0, 9.4f)));
                        c.W.Path.Add(P(-17, 0, 27));
                        if (i < robbers.Count) { var r = robbers[i]; r.W.Pace = 1.45f; r.W.Go(Nav.Path(r.W.At, P(-8, 0, 9.4f))); r.W.Path.Add(P(-17, 0, 27)); r.Until = 1; }
                    }
                }
                c.W.Folk.Hands = c.W.There ? FolkHands.Point : FolkHands.Swing;
                c.W.Folk.Tick(dt, c.W.Speed);
                Sun(c.W.Folk.Frame);
            }
            if (held && police.Count == 0 && !V.Robbed && robbers.Count > 0 && robbers.TrueForAll(r => r.Going && r.W.There)) { foreach (var r in robbers) r.W.Free(); robbers.Clear(); held = false; }
        }

        Extra Bring(int style, int outfit, int seed, Vector3 from, float pace)
        {
            var f = Folk.Create(palace.Live, style, Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), seed);
            if (f == null) return null;
            var e = new Extra { W = new FolkWalker { Folk = f, Pace = pace } };
            e.W.At = from;
            e.W.Facing = Quaternion.Euler(0, 180, 0);
            return e;
        }

        void Send(Extra e) => e.W.Go(Nav.Path(e.W.At, e.Tour[e.Stop].at));

        // Kar maskesi: baş ve eller koyu yün, yalnız gözleri açıkta.
        internal static void Mask(Folk f)
        {
            SalonDress.Woollen(f.Frame, 0x39425c); // kapkara yüz ışıkta kaybolur: lacivert yün
            var head = f.Bone("Head");
            if (!head) return;
            var m = Root(f.Frame, "Bere");
            m.position = head.position + Vector3.up * .285f;
            Put(m, "Tepe", Turned(new Vector2(0, 140), new Vector2(60, 134), new Vector2(120, 106), new Vector2(160, 52), new Vector2(172, 0), new Vector2(160, -4)), Finish(0x24252c, .12f));
            Put(m, "Kıvrık kenar", Tube(RiskRich.Hoop(P(0, .004f, 0), .170f, 36), .022f, 8, true), Finish(0x8a1f24, .12f));
            m.SetParent(head, true);
        }

        static Transform Bag(Transform frame)
        {
            var b = Root(frame, "Çanta", P(-.30f, .62f, .10f));
            Soft(b, default, P(.16f, .30f, .46f), .06f, Finish(0x2a2c30, .15f));
            Soft(b, P(-.082f, .02f, 0), P(.01f, .16f, .16f), .004f, Finish(0xe8dcc0, .1f));
            StreetKit.Sign(b, "$", P(-.09f, .02f, 0), .13f, new Color(.1f, .1f, .1f), -90);
            return b;
        }

        // ---------- Denetçi ----------

        void Audit(float dt)
        {
            if (V.Audited && inspector == null)
            {
                inspector = Bring(6, 1, 706, P(-8.2f, 0, 9.0f), 1.35f);
                if (inspector == null) return;
                inspector.Tour.Add((P(12.1f, 0, -6.1f), 0, 5));
                var seats = V.HouseSeats();
                if (seats.Count > 0 && chairs.TryGetValue(seats[0], out var c)) inspector.Tour.Add((Nav.Nearest(P(c.At.x, 0, c.At.z) + P(1.3f, 0, 1.3f)), 225, 6));
                if (machines.Count > 0) { var at = machines[0].Body.transform.localPosition; inspector.Tour.Add((Nav.Nearest(at + machines[0].Body.transform.localRotation * P(.8f, 0, 1.3f)), Yaw(default, -(machines[0].Body.transform.localRotation * Vector3.forward)), 6)); }
                inspector.Tour.Add((P(-9.6f, 0, -7.6f), 300, 6));
                inspector.Tour.Add((P(0, 0, -6.6f), 180, 90));
                inspector.Thing = Put(inspector.W.Folk.Frame, "Tutanak", Rounded(P(.21f, .30f, .012f), .005f), Finish(0x6a4022, .5f));
                Soft(inspector.Thing, P(0, -.005f, .008f), P(.18f, .25f, .004f), .001f, Finish(0xf6f2e6, .1f));
                Send(inspector);
                InspectorCame?.Invoke(inspector.W.Folk.Frame);
            }
            if (inspector == null) return;
            var e = inspector;
            var f = e.W.Folk;
            if (!V.Audited && !e.Going) { e.Going = true; e.W.Go(Nav.Path(e.W.At, P(-9, 0, 7.6f))); for (int i = 3; i >= 0; i--) e.W.Path.Add(Way(i, -1)); }
            e.W.Move(dt, eye, walking);
            if (e.W.There)
            {
                if (e.Going) { e.W.Free(); inspector = null; return; }
                var stop = e.Tour[Mathf.Min(e.Stop, e.Tour.Count - 1)];
                e.W.Turn(stop.yaw, dt);
                if (e.Until == 0) e.Until = Time.time + stop.stay;
                if (Time.time > e.Until && e.Stop + 1 < e.Tour.Count) { e.Stop++; e.Until = 0; Send(e); }
                f.Look = (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 9 ? HouseMode.Eye.transform.position : (int)(Time.time * .4f) % 2 == 0 ? f.Frame.TransformPoint(f.TrayAt) : f.Frame.TransformPoint(P(Mathf.Sin(Time.time) * .8f, 1.3f, 2));
            }
            else f.Look = null;
            f.Hands = FolkHands.Tray;
            f.Tick(dt, e.W.Speed);
            Sun(f.Frame);
            e.Thing.localPosition = f.TrayAt + P(0, .06f, -.04f);
            e.Thing.localEulerAngles = P(-58, 180, 0);
        }

        // ---------- Büyük ikramiye ----------

        ParticleSystem coins;
        /// <summary>Oynanan makinelerden biri çalar: lambası döner, altın yağar, yakındakiler alkışlar.</summary>
        internal void Jackpot()
        {
            Machine hit = null;
            float near = float.MaxValue;
            foreach (var m in machines)
            {
                if (m.Chair?.W == null || !m.Works) continue;
                float d = (m.Body.transform.localPosition - eye).sqrMagnitude;
                if (d < near) { near = d; hit = m; }
            }
            if (hit == null) return;
            hit.Start = Time.time;
            hit.Cheer = Time.time + 1.8f;
            hit.Next = Time.time + 9;
            chime.transform.localPosition = hit.Body.transform.localPosition + Vector3.up;
            chime.maxDistance = 45;
            MachineSounds.Play(chime, MachineSounds.Cue.Jackpot, .5f);
            if (!coins)
            {
                coins = Root(palace.Live, "Altın yağmuru").gameObject.AddComponent<ParticleSystem>();
                coins.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = coins.main;
                main.duration = 3;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = 1.7f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
                main.startSize = .05f;
                main.gravityModifier = 1;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var emit = coins.emission;
                emit.rateOverTime = 70;
                var shape = coins.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 24;
                shape.radius = .12f;
                shape.rotation = P(-90, 0, 0);
                var turn = coins.rotationOverLifetime;
                turn.enabled = true;
                turn.separateAxes = true;
                turn.x = turn.y = 9;
                var draw = coins.GetComponent<ParticleSystemRenderer>();
                draw.renderMode = ParticleSystemRenderMode.Mesh;
                draw.mesh = Turned(new Vector2(0, 60), new Vector2(480, 60), new Vector2(500, 0), new Vector2(480, -60), new Vector2(0, -60));
                draw.sharedMaterial = Gold;
            }
            coins.transform.localPosition = hit.Body.transform.localPosition + P(0, 2.1f, 0);
            coins.Play();
            foreach (var c in all) if (c.W != null && c != hit.Chair && (c.At - hit.Chair.At).sqrMagnitude < 40 && c.Stage == Stage.Seated) { c.W.Folk.Hands = FolkHands.Clap; c.W.Folk.Look = hit.Body.transform.position + Vector3.up * 1.5f; c.NextMove = c.NextLook = Time.time + R(3, 5); }
        }

        void DropNight()
        {
            balloon?.Free();
            balloon = null;
            vip?.Free();
            shadow?.Free();
            vip = shadow = null;
            vipChair = null;
            vipShown = -1;
            foreach (var e in robbers) e.W.Free();
            foreach (var e in police) e.W.Free();
            robbers.Clear();
            police.Clear();
            inspector?.W.Free();
            inspector = null;
            if (car) Destroy(car.gameObject);
            car = null;
            wasRobbed = held = false;
        }

        void Night(float dt)
        {
            Guest(dt);
            Heist(dt);
            Audit(dt);
        }
    }
}
