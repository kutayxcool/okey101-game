using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Sport;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Dart: önce dikey çubuk sağa sola, durdurunca yatay çubuk aşağı yukarı kayar; kesiştikleri yere ok saplanır.
    internal sealed partial class SportTable
    {
        internal enum Sweep { Off, Across, Down, Sent }

        // Çubuğun hızı (mm/sn), rakibin gücüne göre: masanın zorluğu iki tarafa da işler.
        static readonly float[] SweepSpeed = { 300, 350, 420, 480, 560, 640 };
        internal const float SweepRange = 186;
        static readonly int[] FlightColors = { 0xd23a2e, 0x2f6fc8, 0x2f9a52, 0xe0a52a };

        sealed class Flying
        {
            public Transform Dart;
            public Vector3 From, To;
            public float Start, Time;
            public bool Falls, Landed;
        }

        Transform barX, barY, barFrame;
        readonly List<Transform> stuck = new();
        readonly List<Flying> flying = new();
        Transform handDart;
        int throwSeen = -1, visitOf = -1;
        float sweepFrom, sentWait, throwAt = -9, sweepReady;
        internal Sweep Phase { get; private set; }
        internal float AimX { get; private set; }
        internal float AimY { get; private set; }

        void BuildDart()
        {
            // table: tahta (+Z atana bakar, x'i oyuncunun solu). Çubuklar yüzün 2 cm önünde.
            barFrame = Root(table, "Çubuklar", P(0, 0, .022f));
            barX = Box(barFrame, default, P(.0042f, .47f, .0015f), 0xffc83a, true);
            barY = Box(barFrame, default, P(.47f, .0042f, .0015f), 0xffc83a, true);
            barX.gameObject.SetActive(false);
            barY.gameObject.SetActive(false);
        }

        static Vector3 OnBoard(double x, double y) => new(-(float)x / 1000, (float)y / 1000, 0);

        void RefreshDart(ParlorInfo before)
        {
            bool fresh = before == null;
            if (fresh || info.throwSeq < throwSeen)
            {
                throwSeen = info.throwSeq;
                Clear();
                for (int i = 0; i + 3 < info.darts.Length; i += 4) Stick(info.darts[i] / 100.0, info.darts[i + 1] / 100.0, info.turnSeat);
                visitOf = info.turnSeat;
            }
            else if (info.throwSeq > throwSeen)
            {
                throwSeen = info.throwSeq;
                int k = info.darts.Length - 4;
                if (k >= 0) Launch(info.darts[k] / 100.0, info.darts[k + 1] / 100.0, visitOf >= 0 ? visitOf : info.turnSeat);
                if (Phase == Sweep.Sent) Phase = Sweep.Off;
            }
            // Oklar toplandı: sıra değişti ya da yeni tur.
            if (info.darts.Length == 0 && stuck.Count + flying.Count > 0) Collect();
            visitOf = info.turnSeat;
            if (!CanThrow) Phase = Sweep.Off;
        }

        bool CanThrow => MyTurn && info.stage == (int)DartStage.Throwing;

        void Stick(double x, double y, int seat)
        {
            var dart = SportKit.Dart(table, FlightColors[Mathf.Clamp(seat, 0, 3)]);
            dart.localPosition = OnBoard(x, y) + Vector3.back * .012f;
            dart.localRotation = Lean(x, y);
            stuck.Add(dart);
        }

        // Ok hafif yukarıdan ve rastgele yana yatık saplanır (gövdesi atana uzanır).
        static Quaternion Lean(double x, double y) => Quaternion.Euler(-13 + (float)(x * 7.3 % 5), (float)(y * 5.7 % 10), 0);

        void Launch(double x, double y, int seat)
        {
            var dart = SportKit.Dart(table, FlightColors[Mathf.Clamp(seat, 0, 3)]);
            var hand = seat == me ? P(.10f, 1.60f, .34f) : seat >= 0 && folk[seat] != null ? root.InverseTransformPoint(folk[seat].Grip(1)) + P(0, .02f, .05f) : P(.15f, 1.62f, .35f);
            var f = new Flying
            {
                Dart = dart, From = table.InverseTransformPoint(root.TransformPoint(hand)), To = OnBoard(x, y) + Vector3.back * .012f,
                Start = Time.time, Time = .24f, Falls = x * x + y * y > DartBoard.Edge * DartBoard.Edge
            };
            if (seat != me) f.Start += .16f; // kolun ileri uzanması
            dart.localPosition = f.From;
            dart.localRotation = Lean(x, y);
            dart.gameObject.SetActive(false);
            flying.Add(f);
            throwAt = Time.time;
            sweepReady = f.Start + f.Time + .35f;
        }

        void Collect()
        {
            foreach (var d in stuck) if (d) Object.Destroy(d.gameObject);
            if (stuck.Count > 0) Play(SportKit.Tone.Pull, .5f);
            stuck.Clear();
            foreach (var f in flying) if (f.Dart) Object.Destroy(f.Dart.gameObject);
            flying.Clear();
        }

        void Clear()
        {
            Collect();
            Phase = Sweep.Off;
        }

        /// <summary>Çubuğu durdurur; ikincisinde ok atılır.</summary>
        internal void StopBar()
        {
            if (Phase == Sweep.Across)
            {
                AimX = BarAt();
                Phase = Sweep.Down;
                sweepFrom = Time.time - Random.value * 2 * SweepRange * 2 / Speed;
                Play(SportKit.Tone.Tick, .8f);
            }
            else if (Phase == Sweep.Down)
            {
                AimY = BarAt();
                Phase = Sweep.Sent;
                sentWait = Time.time + 2.5f;
                Play(SportKit.Tone.Tick, .8f);
                app.link.Send(Intent.DartThrow, ids: new[] { Mathf.RoundToInt(AimX * 100), Mathf.RoundToInt(AimY * 100) });
            }
        }

        float Speed => SweepSpeed[Mathf.Clamp(info.level, 0, SweepSpeed.Length - 1)];
        // İçki çubuğu da titretir.
        float BarAt()
        {
            float at = Mathf.PingPong((Time.time - sweepFrom) * Speed, 2 * SweepRange) - SweepRange, reel = CareerNeeds.Reel;
            return reel < .02f ? at : Mathf.Clamp(at + (Mathf.Sin(Time.time * 7.3f) * 16 + Mathf.Sin(Time.time * 17.9f) * 9) * reel, -SweepRange, SweepRange);
        }

        void TickDart(float dt)
        {
            Calm();
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var f = flying[i];
                float t = (Time.time - f.Start) / f.Time;
                if (t < 0) continue;
                if (!f.Dart.gameObject.activeSelf) f.Dart.gameObject.SetActive(true);
                if (t < 1)
                {
                    var p = Vector3.Lerp(f.From, f.To, t);
                    p.y += .10f * t * (1 - t) * 4 * .35f;
                    f.Dart.localPosition = p;
                    continue;
                }
                if (!f.Landed)
                {
                    f.Landed = true;
                    Play(f.Falls ? SportKit.Tone.Wire : SportKit.Tone.Thud, .9f);
                    f.Dart.localPosition = f.To;
                    if (!f.Falls) { stuck.Add(f.Dart); flying.RemoveAt(i); continue; }
                }
                // Tahtayı tutturamayan ok duvardan düşer.
                float down = Time.time - f.Start - f.Time;
                f.Dart.localPosition = f.To + P(0, -4.9f * down * down, .08f + down * .5f);
                f.Dart.localRotation = Quaternion.Euler(-7 + down * 160, 0, 0);
                if (down > .57f) { stuck.Add(f.Dart); flying.RemoveAt(i); f.Dart.localPosition = new(f.To.x, -SportKit.BoardHeight + .008f, .36f); f.Dart.localRotation = Quaternion.Euler(0, 40, 0); }
            }

            if (CanThrow && !Application.isBatchMode)
            {
                if (Phase == Sweep.Off && flying.Count == 0 && Time.time > sweepReady)
                {
                    Phase = Sweep.Across;
                    sweepFrom = Time.time - Random.value * 2 * SweepRange * 2 / Speed;
                }
                else if (Phase == Sweep.Sent && Time.time > sentWait) Phase = Sweep.Off; // yanıt gelmedi
            }
            bool x = Phase != Sweep.Off, y = Phase is Sweep.Down or Sweep.Sent;
            if (barX.gameObject.activeSelf != x) barX.gameObject.SetActive(x);
            if (barY.gameObject.activeSelf != y) barY.gameObject.SetActive(y);
            if (x)
            {
                barX.localPosition = P(-(Phase == Sweep.Across ? BarAt() : AimX) / 1000, 0, 0);
                barX.GetComponent<Renderer>().sharedMaterial = Paint(Phase == Sweep.Across ? 0xffc83a : 0x5be08a, true);
            }
            if (y)
            {
                barY.localPosition = P(0, (Phase == Sweep.Down ? BarAt() : AimY) / 1000, .001f);
                barY.GetComponent<Renderer>().sharedMaterial = Paint(Phase == Sweep.Down ? 0xffc83a : 0x5be08a, true);
            }
            for (int s = 0; s < n; s++) if (folk[s] != null) Darter(s, dt);
        }

        // ---------- Rakipler ----------

        Vector3 DarterSpot(int s)
        {
            bool turn = info != null && info.turnSeat == s && info.winners.Length == 0;
            if (turn) return P(.02f, 0, -.10f);
            int k = 0;
            for (int i = 0; i < s; i++) if (i != me && folk[i] != null) k++;
            return P(-1.02f - k * .12f, 0, -.35f - k * .72f);
        }

        void PlaceDarter(int s)
        {
            folk[s].Frame.localPosition = DarterSpot(s);
            folk[s].Frame.localRotation = Quaternion.Euler(0, 20, 0);
        }

        void Darter(int s, float dt)
        {
            var f = folk[s];
            bool turn = info.turnSeat == s && info.winners.Length == 0;
            var here = f.Frame.localPosition;
            var goal = DarterSpot(s);
            var next = Vector3.MoveTowards(here, goal, 1.3f * dt);
            float speed = (next - here).magnitude / Mathf.Max(dt, .001f);
            f.Frame.localPosition = next;
            var face = speed > .2f ? next - here : turn ? Quaternion.Euler(0, 26, 0) * Vector3.forward : P(0, SportKit.BoardHeight, SportKit.Oche) - next;
            face.y = 0;
            f.Frame.localRotation = Quaternion.Slerp(f.Frame.localRotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * 7));
            f.Look = root.TransformPoint(P(0, SportKit.BoardHeight, SportKit.Oche));
            float t = Time.time - throwAt;
            bool set = turn && speed < .2f && info.stage == (int)DartStage.Throwing;
            if (turn && t < .5f && speed < .2f)
            {
                // Geri çeker, ileri fırlatır, kolu tahtada kalır.
                float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .16f));
                f.RightGoal = Vector3.Lerp(P(.16f, 1.56f, .16f), P(.03f, 1.66f, .62f), u);
            }
            else f.RightGoal = set ? P(.13f, 1.55f + .008f * Mathf.Sin(Time.time * 3), .22f + .03f * Mathf.Sin(Time.time * 4.2f)) : null;
            f.Hands = !turn && Mathf.Repeat(Time.time * .05f + s * .37f, 1) < .6f ? FolkHands.Fold : FolkHands.Swing;
            f.Tick(dt, speed);
        }

        (Vector3, Vector3, Vector3, float, float) DartEye()
        {
            var board = P(0, SportKit.BoardHeight, SportKit.Oche);
            bool mine = info.turnSeat == me && info.winners.Length == 0;
            if (mine) return (P(0, 1.69f, .12f), board, Vector3.up, app.board != null && app.board.Zooming ? 9.5f : 16.5f, 5);
            float o = (Orbit - 34) * .012f;
            return (P(.98f + o, OrbitHeight + .06f, -.92f), P(.16f, 1.60f, 1.9f), Vector3.up, 33, 3);
        }
    }
}
