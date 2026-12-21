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
        const float WalkSpeed = 1.10f;
        const float TurnSpeed = 7.5f;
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

        readonly Transform root;
        readonly Transform bodyPivot, upperBody, headPivot, rightArmPivot, leftArmPivot, teaProp, leftFoot, rightFoot;
        readonly Transform leftLegPivot, leftShinPivot, rightLegPivot, rightShinPivot;
        readonly Action<int, int> onTeaServed;
        readonly AudioSource sfx;
        readonly AudioClip serveClink;
        readonly List<Vector3> path = new(10);

        int waypointIndex;
        int targetSeat = -1;
        int nextCycleSeat;
        int nextRemarkCursor;
        float lastRemarkAt = -30f;
        float stateTimer;
        float stridePhase;
        float serveBlend;
        bool teaDelivered;

        public CemalState State { get; private set; } = CemalState.WaitingInShadows;
        public int TargetSeat => targetSeat;
        public Vector3 LocalPosition => root ? root.localPosition : ShadowHome;
        public Vector3 Forward => root ? root.forward : Vector3.forward;
        public Vector3 HeadWorld => root ? root.TransformPoint(new Vector3(0f, 1.84f, 0f)) : Vector3.up * 2f;
        public Vector3 TeaWorld => teaProp ? teaProp.position : (root ? root.TransformPoint(new Vector3(0.16f, 1.18f, 0.32f)) : Vector3.forward);

        public CemalDayiNpc(Transform roomRoot, Action<int, int> onTeaServed = null)
        {
            this.onTeaServed = onTeaServed;
            root = Root(roomRoot, "CemalDayi", ShadowHome);
            root.localRotation = Quaternion.Euler(0, 180f, 0);
            root.localScale = Vector3.one * ScaleFactor;

            var prefab = RoomArt.Current ? RoomArt.Current.cemalDayi : null;
            if (prefab)
            {
                var inst = UnityEngine.Object.Instantiate(prefab, root, false).transform;
                inst.localPosition = Vector3.zero;
                inst.localRotation = Quaternion.identity;
                bodyPivot = FindDeep(inst, "BodyPivot") ?? inst;
                upperBody = FindDeep(inst, "UpperBody");
                headPivot = FindDeep(inst, "HeadPivot");
                rightArmPivot = FindDeep(inst, "RightArmPivot");
                leftArmPivot = FindDeep(inst, "LeftArmPivot");
                teaProp = FindDeep(inst, "TeaProp");
                leftFoot = FindDeep(inst, "LeftFoot");
                rightFoot = FindDeep(inst, "RightFoot");
                leftLegPivot = FindDeep(inst, "LeftLegPivot");
                leftShinPivot = FindDeep(inst, "LeftShinPivot");
                rightLegPivot = FindDeep(inst, "RightLegPivot");
                rightShinPivot = FindDeep(inst, "RightShinPivot");

                // Guarantee the character mesh faces root's local +Z forward (never walks backwards!).
                if (teaProp && root.InverseTransformPoint(teaProp.position).z < 0f)
                    inst.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                bodyPivot = Root(root, "BodyPivot");
                upperBody = Root(bodyPivot, "UpperBody", new(0, .99f, 0));
                headPivot = Root(upperBody, "HeadPivot", new(0, .46f, 0));
                rightArmPivot = Root(upperBody, "RightArmPivot", new(.21f, .34f, 0));
                leftArmPivot = Root(upperBody, "LeftArmPivot", new(-.21f, .34f, 0));
                teaProp = Root(rightArmPivot, "TeaProp", new(0, -.12f, .28f));
                if (Bootstrap.Current)
                {
                    Box(upperBody, new(0, .22f, 0), new(.36f, .44f, .22f), 0x3b3129);
                    Ball(headPivot, new(0, .11f, 0), new(.20f, .23f, .20f), 0xc79272);
                    Disc(teaProp, Vector3.zero, .09f, .012f, 0xeae5dc);
                }
            }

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
            SetTeaVisible(false);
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
                    AnimateIdle(dt);
                    if (stateTimer <= 0f)
                        BeginVisit(PickNextSeat(v));
                    break;

                case CemalState.WalkingToSeat:
                    if (AdvancePath(dt))
                    {
                        State = CemalState.ServingTea;
                        stateTimer = ServeDuration;
                        teaDelivered = false;
                    }
                    break;

                case CemalState.ServingTea:
                    stateTimer -= dt;
                    TurnToward(SeatSideTableRoomPos(targetSeat), dt * 1.4f);
                    float progress = 1f - Mathf.Clamp01(stateTimer / ServeDuration);
                    serveBlend = Mathf.Sin(progress * Mathf.PI);
                    AnimateServe(dt);
                    if (!teaDelivered && progress >= 0.46f)
                    {
                        teaDelivered = true;
                        SetTeaVisible(false);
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
                        serveBlend = 0f;
                        BuildPerimeterPath(root.localPosition, ShadowHome, returningHome: true);
                        State = CemalState.ReturningToShadows;
                    }
                    break;

                case CemalState.ReturningToShadows:
                    if (AdvancePath(dt))
                    {
                        State = CemalState.WaitingInShadows;
                        stateTimer = UnityEngine.Random.Range(20f, 32f);
                        targetSeat = -1;
                        SetTeaVisible(false);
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

        void BeginVisit(int seat)
        {
            targetSeat = seat;
            SetTeaVisible(true);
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
        public static float[] SeatYaws, SeatOffsets;
        static Vector3 SeatShift(int seat) => SeatYaws != null && SeatOffsets != null && (uint)seat < SeatOffsets.Length
            ? TableLayout.SeatShift(SeatYaws[seat], SeatOffsets[seat]) : Vector3.zero;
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

        bool AdvancePath(float dt)
        {
            if (waypointIndex >= path.Count) return true;
            Vector3 target = path[waypointIndex];
            Vector3 current = root.localPosition;
            Vector3 delta = target - current;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (dist < 0.06f)
            {
                root.localPosition = target;
                waypointIndex++;
                return waypointIndex >= path.Count;
            }

            Vector3 moveDir = delta / dist;
            TurnTowardDir(moveDir, dt);
            Vector3 flatFwd = root.forward;
            flatFwd.y = 0f;
            float align = flatFwd.sqrMagnitude > 0.001f ? Vector3.Dot(flatFwd.normalized, moveDir) : 1f;
            if (align < 0.45f)
            {
                // Pivot smoothly on his feet when turning around after serving tea instead of sliding backwards!
                AnimateWalk(dt, 0.35f);
                return false;
            }

            float speedScale = Mathf.Clamp01((align - 0.30f) / 0.55f);
            float step = Mathf.Min(dist, WalkSpeed * speedScale * dt);
            root.localPosition = current + moveDir * step;
            AnimateWalk(dt, Mathf.Max(0.45f, speedScale), step);
            return false;
        }

        void TurnToward(Vector3 roomTarget, float dt)
        {
            Vector3 dir = roomTarget - root.localPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            TurnTowardDir(dir.normalized, dt);
        }

        void TurnTowardDir(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion goal = Quaternion.LookRotation(dir.normalized, Vector3.up);
            root.localRotation = Quaternion.Slerp(root.localRotation, goal, 1f - Mathf.Exp(-TurnSpeed * dt));
        }

        void AnimateWalk(float dt, float speedRatio = 1f, float stepMeters = 0f)
        {
            // Advance stride phase in lockstep with actual ground distance (~0.82 m full cycle) so feet don't slide.
            float phaseStep = stepMeters > 0.0001f ? (stepMeters / 0.82f) * Mathf.PI * 2f : dt * 4.8f * speedRatio;
            stridePhase += phaseStep;
            float s = Mathf.Sin(stridePhase);
            float c = Mathf.Cos(stridePhase);
            float amp = Mathf.Clamp01(speedRatio);
            float smooth = Mathf.Min(1f, dt * 14f);

            // Grounded walk: zero vertical hopping, natural leg stride + knee bend + subtle arm & torso counter-swing.
            if (bodyPivot)
            {
                bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, smooth);
                bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation,
                    Quaternion.Euler(1.2f * amp, 0f, s * 0.65f * amp), smooth);
            }
            if (leftLegPivot)
                leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation,
                    Quaternion.Euler(s * 24f * amp, 0f, 0f), smooth);
            if (rightLegPivot)
                rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation,
                    Quaternion.Euler(-s * 24f * amp, 0f, 0f), smooth);
            if (leftShinPivot)
            {
                float bend = Mathf.Max(0f, -c) * 28f * amp;
                leftShinPivot.localRotation = Quaternion.Slerp(leftShinPivot.localRotation,
                    Quaternion.Euler(bend, 0f, 0f), smooth);
            }
            if (rightShinPivot)
            {
                float bend = Mathf.Max(0f, c) * 28f * amp;
                rightShinPivot.localRotation = Quaternion.Slerp(rightShinPivot.localRotation,
                    Quaternion.Euler(bend, 0f, 0f), smooth);
            }
            if (upperBody)
                upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation,
                    Quaternion.Euler(0f, -s * 2.8f * amp, 0f), smooth);
            if (headPivot)
                headPivot.localRotation = Quaternion.Euler(1.5f, s * 1.8f * amp, 0f);
            if (leftArmPivot)
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation,
                    Quaternion.Euler(-s * 14f * amp, 0f, 0f), smooth);
            if (rightArmPivot)
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation,
                    Quaternion.Euler(s * 7f * amp, 0f, 0f), smooth);
            if (leftFoot) leftFoot.localPosition = new Vector3(leftFoot.localPosition.x, 0f, s * 0.06f * amp);
            if (rightFoot) rightFoot.localPosition = new Vector3(rightFoot.localPosition.x, 0f, -s * 0.06f * amp);
        }

        void AnimateServe(float dt)
        {
            float blend = serveBlend;
            float k = Mathf.Min(1f, dt * 8f);
            if (bodyPivot)
            {
                bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, k);
                bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.Euler(blend * 7f, 0f, 0f), k);
            }
            if (leftLegPivot) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.identity, k);
            if (rightLegPivot) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, k);
            if (leftShinPivot) leftShinPivot.localRotation = Quaternion.Slerp(leftShinPivot.localRotation, Quaternion.identity, k);
            if (rightShinPivot) rightShinPivot.localRotation = Quaternion.Slerp(rightShinPivot.localRotation, Quaternion.identity, k);
            if (upperBody) upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation, Quaternion.Euler(blend * 6f, -blend * 4f, 0f), k);
            if (headPivot) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(blend * 10f, 0f, 0f), k);
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(-blend * 14f, -blend * 5f, 0f), k);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(-blend * 6f, 0f, 0f), k);
        }

        void AnimateIdle(float dt)
        {
            float k = Mathf.Min(1f, dt * 6f);
            if (bodyPivot)
            {
                bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, k);
                bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.identity, k);
            }
            if (leftLegPivot) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.identity, k);
            if (rightLegPivot) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, k);
            if (leftShinPivot) leftShinPivot.localRotation = Quaternion.Slerp(leftShinPivot.localRotation, Quaternion.identity, k);
            if (rightShinPivot) rightShinPivot.localRotation = Quaternion.Slerp(rightShinPivot.localRotation, Quaternion.identity, k);
            if (upperBody) upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation, Quaternion.identity, k);
            if (headPivot) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, k);
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, k);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.identity, k);
        }

        void SetTeaVisible(bool visible)
        {
            if (teaProp) teaProp.gameObject.SetActive(visible);
        }

        static Transform FindDeep(Transform parent, string name)
        {
            if (!parent) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeep(parent.GetChild(i), name);
                if (found) return found;
            }
            return null;
        }

        static AudioClip BuildClinkClip()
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
