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
    /// Controls the coffeehouse tea-server NPC ("Cemal Dayı"): emerges periodically (or on TeaClink)
    /// from the dim tea hearth, walks around the table perimeter to serve/refill a player's tea glass
    /// without obstructing gameplay, then retreats smoothly back into the shadows.
    /// </summary>
    public sealed class CemalDayiNpc
    {
        const float ScaleFactor = 1.12f;
        const float WalkSpeed = 1.08f;
        const float TurnSpeed = 5.5f;
        const float ServeDuration = 2.6f;
        const float CorridorRadius = 2.52f;

        static readonly Vector3 ShadowHome = new(1.65f, 0f, 4.55f);

        readonly Transform root;
        readonly Transform bodyPivot, upperBody, headPivot, rightArmPivot, leftArmPivot, teaProp, leftFoot, rightFoot;
        readonly AudioSource sfx;
        readonly AudioClip serveClink;
        readonly List<Vector3> path = new(8);

        int waypointIndex;
        int targetSeat = -1;
        int nextCycleSeat;
        float stateTimer;
        float stridePhase;
        float serveBlend;
        bool teaDelivered;

        public CemalState State { get; private set; } = CemalState.WaitingInShadows;
        public int TargetSeat => targetSeat;
        public Vector3 LocalPosition => root ? root.localPosition : ShadowHome;

        public CemalDayiNpc(Transform roomRoot)
        {
            root = Root(roomRoot, "CemalDayi", ShadowHome);
            root.localRotation = Quaternion.Euler(0, 180f, 0);
            root.localScale = Vector3.one * ScaleFactor;

            var prefab = RoomArt.Current ? RoomArt.Current.cemalDayi : null;
            if (prefab)
            {
                var inst = Object.Instantiate(prefab, root, false).transform;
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
            }
            else
            {
                // Minimal lightweight fallback if prefab is absent in unit tests / stripped setups.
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

            // First atmospheric tea round begins ~9 seconds after match start.
            stateTimer = 9.5f;
            SetTeaVisible(false);
        }

        public void RequestServiceForSeat(int seat)
        {
            if ((uint)seat >= 4) return;
            if (State == CemalState.WaitingInShadows)
            {
                BeginVisit(seat);
            }
            else if (State == CemalState.ReturningToShadows && seat != targetSeat)
            {
                BeginVisit(seat);
            }
        }

        public void Tick(float dt, Snapshot v)
        {
            if (!root || dt <= 0f) return;

            // Respond promptly when any player clinks an empty tea glass for a refill.
            if (v?.chairs != null && State == CemalState.WaitingInShadows)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (v.chairs[i].prop == PropState.TeaClink)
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
                    {
                        int chosen = PickNextSeat(v);
                        BeginVisit(chosen);
                    }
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
                    Vector3 faceTarget = SeatSideTableRoomPos(targetSeat);
                    TurnToward(faceTarget, dt * 1.15f);
                    float progress = 1f - Mathf.Clamp01(stateTimer / ServeDuration);
                    serveBlend = Mathf.Sin(progress * Mathf.PI);
                    AnimateServe(dt);
                    if (!teaDelivered && progress >= 0.48f)
                    {
                        teaDelivered = true;
                        SetTeaVisible(false);
                        if (sfx && serveClink) sfx.PlayOneShot(serveClink, .75f);
                    }
                    if (stateTimer <= 0f)
                    {
                        serveBlend = 0f;
                        BuildReturnPath(targetSeat);
                        State = CemalState.ReturningToShadows;
                    }
                    break;

                case CemalState.ReturningToShadows:
                    if (AdvancePath(dt))
                    {
                        State = CemalState.WaitingInShadows;
                        stateTimer = UnityEngine.Random.Range(24f, 36f);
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
                int maxSip = 35;
                for (int i = 0; i < 4; i++)
                {
                    if (v.chairs[i].sip > maxSip)
                    {
                        maxSip = v.chairs[i].sip;
                        best = i;
                    }
                }
                if (best >= 0) return best;
            }
            int seat = nextCycleSeat % 4;
            nextCycleSeat = (nextCycleSeat + 1) % 4;
            return seat;
        }

        void BeginVisit(int seat)
        {
            targetSeat = seat;
            SetTeaVisible(true);
            BuildApproachPath(seat);
            State = CemalState.WalkingToSeat;
        }

        void BuildApproachPath(int seat)
        {
            path.Clear();
            waypointIndex = 0;
            Vector3 servePos = SeatServeStandingPos(seat);
            Vector3 northEntry = new(1.65f, 0f, CorridorRadius);
            path.Add(northEntry);

            // Walk cleanly around the obstacle-free perimeter ring based on which side of the table the seat sits.
            switch (seat)
            {
                case 0: // South seat (-Z): go down East corridor then south-west to left side table
                    path.Add(new Vector3(CorridorRadius, 0f, CorridorRadius));
                    path.Add(new Vector3(CorridorRadius, 0f, -CorridorRadius));
                    path.Add(new Vector3(-1.15f, 0f, -CorridorRadius));
                    break;
                case 1: // West seat (-X): go across North corridor to West side
                    path.Add(new Vector3(-CorridorRadius, 0f, CorridorRadius));
                    break;
                case 2: // North seat (+Z): right beside the north entry!
                    break;
                case 3: // East seat (+X): step down East corridor
                    path.Add(new Vector3(CorridorRadius, 0f, CorridorRadius));
                    break;
            }
            path.Add(servePos);
        }

        void BuildReturnPath(int seat)
        {
            path.Clear();
            waypointIndex = 0;
            switch (seat)
            {
                case 0:
                    path.Add(new Vector3(-1.15f, 0f, -CorridorRadius));
                    path.Add(new Vector3(CorridorRadius, 0f, -CorridorRadius));
                    path.Add(new Vector3(CorridorRadius, 0f, CorridorRadius));
                    break;
                case 1:
                    path.Add(new Vector3(-CorridorRadius, 0f, CorridorRadius));
                    break;
                case 2:
                    break;
                case 3:
                    path.Add(new Vector3(CorridorRadius, 0f, CorridorRadius));
                    break;
            }
            path.Add(new Vector3(1.65f, 0f, CorridorRadius));
            path.Add(ShadowHome);
        }

        // Seat i local rotation is Quaternion.Euler(0, -90 * i, 0).
        // Each player's left side table is around local (-0.77, 0, -1.66); Cemal stands respectfully outside it.
        public static Vector3 SeatServeStandingPos(int seat)
        {
            var rot = Quaternion.Euler(0, -90f * seat, 0);
            return rot * new Vector3(-1.18f, 0f, -2.14f);
        }

        public static Vector3 SeatSideTableRoomPos(int seat)
        {
            var rot = Quaternion.Euler(0, -90f * seat, 0);
            return rot * new Vector3(-.77f, 0f, -1.66f);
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

            float step = Mathf.Min(dist, WalkSpeed * dt);
            root.localPosition = current + (delta / dist) * step;
            TurnToward(target, dt);
            AnimateWalk(dt);
            return false;
        }

        void TurnToward(Vector3 roomTarget, float dt)
        {
            Vector3 dir = roomTarget - root.localPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0004f) return;
            Quaternion goal = Quaternion.LookRotation(dir.normalized, Vector3.up);
            root.localRotation = Quaternion.Slerp(root.localRotation, goal, 1f - Mathf.Exp(-TurnSpeed * dt));
        }

        void AnimateWalk(float dt)
        {
            stridePhase += dt * 5.8f;
            float s = Mathf.Sin(stridePhase);
            float c = Mathf.Cos(stridePhase);

            if (bodyPivot)
            {
                bodyPivot.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.026f, 0f);
                bodyPivot.localRotation = Quaternion.Euler(2.5f, 0f, s * 1.8f);
            }
            if (upperBody) upperBody.localRotation = Quaternion.Euler(0f, -s * 3.5f, 0f);
            if (headPivot) headPivot.localRotation = Quaternion.Euler(3f, s * 2.5f, 0f);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Euler(s * 18f, 0f, 0f);
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Euler(-4f + c * 2.5f, 0f, 0f);
            if (leftFoot) leftFoot.localPosition = new Vector3(leftFoot.localPosition.x, Mathf.Max(0f, s) * 0.045f, s * 0.07f);
            if (rightFoot) rightFoot.localPosition = new Vector3(rightFoot.localPosition.x, Mathf.Max(0f, -s) * 0.045f, -s * 0.07f);
        }

        void AnimateServe(float dt)
        {
            float blend = serveBlend;
            if (bodyPivot)
            {
                bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, dt * 8f);
                bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.Euler(blend * 10f, 0f, 0f), dt * 8f);
            }
            if (upperBody) upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation, Quaternion.Euler(blend * 8f, -blend * 6f, 0f), dt * 8f);
            if (headPivot) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(blend * 14f, 0f, 0f), dt * 8f);
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(blend * 26f, -blend * 8f, 0f), dt * 8f);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(-blend * 10f, 0f, 0f), dt * 8f);
        }

        void AnimateIdle(float dt)
        {
            if (bodyPivot)
            {
                bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, Vector3.zero, dt * 5f);
                bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.identity, dt * 5f);
            }
            if (upperBody) upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation, Quaternion.identity, dt * 5f);
            if (headPivot) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, dt * 5f);
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, dt * 5f);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.identity, dt * 5f);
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
