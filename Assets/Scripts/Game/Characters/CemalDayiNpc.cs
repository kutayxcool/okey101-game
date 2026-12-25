using System;
using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    public enum CemalState
    {
        WaitingInShadows,
        WalkingToSeat,
        ServingTea,
        ReturningToShadows
    }

    /// <summary>
    /// Coffeehouse tea-server NPC ("Cemal Dayı"): emerges periodically (or immediately on TeaClink)
    /// from the dim tea hearth, navigates cleanly around an 8-node outer perimeter ring (never clipping
    /// through the Okey table or chairs), faces forward along his movement vector, refills the target
    /// player's tea glass, shares occasional Turkish coffeehouse remarks, and walks back into the shadows.
    /// </summary>
    public sealed class CemalDayiNpc
    {
        const float ScaleFactor = 1.12f;
        const float ServeDuration = 2.6f;

        static readonly Vector3 ShadowHome = new(2.25f, 0f, 4.25f);

        // 8-node octagonal perimeter ring around the Okey table (every edge stays >= 2.36m from table center (0,0)).
        static readonly Vector3[] PerimeterRing =
        {
            new( 2.36f, 0f,  2.36f), // 0: NE
            new( 2.58f, 0f,  0.00f), // 1: E
            new( 2.36f, 0f, -2.36f), // 2: SE
            new( 0.00f, 0f, -2.58f), // 3: S
            new(-2.36f, 0f, -2.36f), // 4: SW
            new(-2.58f, 0f,  0.00f), // 5: W
            new(-2.36f, 0f,  2.36f), // 6: NW
            new( 0.00f, 0f,  2.58f)  // 7: N
        };

        readonly CemalBody body;
        readonly Transform root;
        readonly Action<int, int> onTeaServed;
        readonly AudioSource sfx;
        readonly AudioClip serveClink;
        static AudioClip plateClink;
        internal static AudioClip ServeClink => plateClink ? plateClink : plateClink = BuildClinkClip();
        int servedSeat = -1;
        float servedAt = -99;
        readonly List<Vector3> path = new(10);

        int waypointIndex;
        int targetSeat = -1;
        int nextCycleSeat;
        int nextRemarkCursor;
        float lastRemarkAt = -30f;
        float stateTimer;
        bool teaDelivered;

        public CemalState State { get; private set; } = CemalState.WaitingInShadows;
        public int TargetSeat => targetSeat;
        public Vector3 LocalPosition => root ? root.localPosition : ShadowHome;
        public Vector3 Forward => root ? root.forward : Vector3.forward;
        public Vector3 HeadWorld => root ? body.HeadWorld : Vector3.up * 2f;
        public Vector3 TeaWorld => root ? body.TeaWorld : Vector3.forward;

        public CemalDayiNpc(Transform roomRoot, Action<int, int> onTeaServed = null)
        {
            this.onTeaServed = onTeaServed;
            body = new CemalBody(roomRoot, ShadowHome, 180f, ScaleFactor);
            root = body.Frame;

            if (!Application.isBatchMode)
            {
                sfx = root.gameObject.AddComponent<AudioSource>();
                sfx.spatialBlend = 1f;
                sfx.minDistance = 1.2f;
                sfx.maxDistance = 8.5f;
                sfx.volume = .34f;
                serveClink = BuildClinkClip();
            }

            stateTimer = 8.5f;
            body.ShowTea(false);
        }

        public void RequestServiceForSeat(int seat)
        {
            if ((uint)seat >= 4) return;
            if (State == CemalState.WaitingInShadows || (State == CemalState.ReturningToShadows && seat != targetSeat))
                BeginVisit(seat);
        }

        public void Tick(float dt, Snapshot v)
        {
            if (!root || dt <= 0f) return;

            // Ismarlanan ikram önce gelir; dönüş yolundaysa ocağa uğramadan götürür.
            if (v?.chairs != null && State is CemalState.WaitingInShadows or CemalState.ReturningToShadows)
                for (int i = 0; i < v.chairs.Length; i++)
                {
                    var ordered = Treats.Of(v.chairs[i].coming);
                    if (ordered == null || i == servedSeat && Time.time < servedAt + 12) continue;
                    BeginVisit(i, ordered.Menu);
                    break;
                }

            if (v?.chairs != null && State == CemalState.WaitingInShadows)
            {
                for (int i = 0; i < v.chairs.Length; i++)
                {
                    if (v.chairs[i].name == null) continue;
                    if (v.chairs[i].prop == PropState.TeaClink || v.chairs[i].sip >= Chair.Empty)
                    {
                        BeginVisit(i);
                        break;
                    }
                }
            }

            switch (State)
            {
                case CemalState.WaitingInShadows:
                    stateTimer -= dt;
                    body.Idle(dt);
                    if (stateTimer <= 0f)
                        BeginVisit(PickNextSeat(v));
                    break;

                case CemalState.WalkingToSeat:
                    if (body.Walk(path, ref waypointIndex, dt))
                    {
                        State = CemalState.ServingTea;
                        stateTimer = ServeDuration;
                        teaDelivered = false;
                    }
                    break;

                case CemalState.ServingTea:
                    stateTimer -= dt;
                    body.TurnTo(SeatSideTableRoomPos(targetSeat), dt * 1.4f);
                    float progress = 1f - Mathf.Clamp01(stateTimer / ServeDuration);
                    body.Serve(dt, Mathf.Sin(progress * Mathf.PI));
                    if (!teaDelivered && progress >= 0.46f)
                    {
                        teaDelivered = true;
                        (servedSeat, servedAt) = (targetSeat, Time.time);
                        body.ShowTea(false);
                        if (sfx) sfx.PlayOneShot(SoundBank.Pick("Sounds/Ambience", "cay_") ?? serveClink, .75f);

                        int remarkIdx = -1;
                        float now = Application.isPlaying ? Time.unscaledTime : lastRemarkAt + 25f;
                        if (now - lastRemarkAt >= 18f)
                        {
                            lastRemarkAt = now;
                            remarkIdx = nextRemarkCursor % Emotes.CemalLines.Length;
                            nextRemarkCursor++;
                        }
                        onTeaServed?.Invoke(targetSeat, remarkIdx);
                    }
                    if (stateTimer <= 0f)
                    {
                        BuildPerimeterPath(root.localPosition, ShadowHome, returningHome: true);
                        State = CemalState.ReturningToShadows;
                    }
                    break;

                case CemalState.ReturningToShadows:
                    if (body.Walk(path, ref waypointIndex, dt))
                    {
                        State = CemalState.WaitingInShadows;
                        stateTimer = UnityEngine.Random.Range(20f, 32f);
                        targetSeat = -1;
                        body.ShowTea(false);
                        body.DropTray();
                    }
                    break;
            }
        }

        int PickNextSeat(Snapshot v)
        {
            if (v?.chairs != null)
            {
                int best = -1;
                int maxSip = 20;
                for (int i = 0; i < v.chairs.Length; i++)
                {
                    if (v.chairs[i].name != null && v.chairs[i].sip > maxSip)
                    {
                        maxSip = v.chairs[i].sip;
                        best = i;
                    }
                }
                if (best >= 0) return best;
            }
            int count = Mathf.Max(1, v?.chairs?.Length ?? 4);
            int seat = nextCycleSeat % count;
            nextCycleSeat = (nextCycleSeat + 1) % count;
            if (v?.chairs != null && v.chairs[seat].name == null) seat = 0;
            return seat;
        }

        void BeginVisit(int seat, int menu = -1)
        {
            targetSeat = seat;
            body.Load(menu == Okey.Core.Career.VenueMenu.Tea ? -1 : menu);
            body.ShowTea(true);
            BuildPerimeterPath(root.localPosition, SeatServeStandingPos(seat), returningHome: false);
            State = CemalState.WalkingToSeat;
        }

        void BuildPerimeterPath(Vector3 from, Vector3 destination, bool returningHome)
        {
            path.Clear();
            waypointIndex = 0;

            int startNode = NearestRingNode(from);
            int endNode = returningHome ? 0 : NearestRingNode(destination); // Node 0 (NE) leads cleanly to ShadowHome (2.25, 4.25)

            path.Add(PerimeterRing[startNode]);

            int cwSteps = (endNode - startNode + PerimeterRing.Length) % PerimeterRing.Length;
            int ccwSteps = (startNode - endNode + PerimeterRing.Length) % PerimeterRing.Length;
            int dir = cwSteps <= ccwSteps ? 1 : -1;
            int steps = Math.Min(cwSteps, ccwSteps);

            int cur = startNode;
            for (int i = 0; i < steps; i++)
            {
                cur = (cur + dir + PerimeterRing.Length) % PerimeterRing.Length;
                path.Add(PerimeterRing[cur]);
            }

            path.Add(destination);
        }

        static int NearestRingNode(Vector3 p)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < PerimeterRing.Length; i++)
            {
                float d = (PerimeterRing[i] - p).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        // Kumar masalarında koltuklar farklı açılarda durur (Board ayarlar).
        public static float[] SeatYaws;
        public static Vector3[] SeatShifts;
        static Vector3 SeatShift(int seat) => SeatShifts != null && (uint)seat < SeatShifts.Length ? SeatShifts[seat] : Vector3.zero;
        static Quaternion SeatRot(int seat) => Quaternion.Euler(0, SeatYaws != null && (uint)seat < SeatYaws.Length ? SeatYaws[seat] : -90f * seat, 0);

        public static Vector3 SeatServeStandingPos(int seat)
        {
            var rot = SeatRot(seat);
            return SeatShift(seat) + rot * new Vector3(-1.35f, 0f, -2.22f);
        }

        public static Vector3 SeatSideTableRoomPos(int seat)
        {
            var rot = SeatRot(seat);
            return SeatShift(seat) + rot * new Vector3(-.77f, 0f, -1.66f);
        }

        internal static AudioClip BuildClinkClip()
        {
            const int sr = 32000;
            int len = sr / 3;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float a = (Mathf.Sin(2f * Mathf.PI * 2420f * t) * .5f + Mathf.Sin(2f * Mathf.PI * 4280f * t) * .25f) * Mathf.Exp(-26f * t);
                float t2 = t - 0.11f;
                float b = t2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 2580f * t2) * .45f + Mathf.Sin(2f * Mathf.PI * 4500f * t2) * .20f) * Mathf.Exp(-28f * t2) : 0f;
                data[i] = (a + b) * .30f;
            }
            var clip = AudioClip.Create("CemalCaySesi", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
