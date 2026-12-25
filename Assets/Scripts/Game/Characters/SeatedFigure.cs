using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    internal enum HandPose { Relaxed, Clasp, TeaGrip, CigarettePinch, RosaryHold, RosaryPull, TileGrip }

    // Bone transforms are driven directly. Pose calculations use the seat's +Z toward the table.
    internal sealed class SeatedFigure
    {
        readonly Transform seat, spine, head;
        readonly Quaternion spineRest, headRest;
        readonly Arm left, right;
        readonly HandFingers leftFingers, rightFingers;
        readonly float scale, phase, idle;
        readonly FaceRig face;
        internal const float BodyScale = 1.18f;
        // Kalçanın seat orijinine göre derinliği (masanın içinden sandalyeye).
        internal const float HipDepth = 1.845f;
        Quaternion gaze = Quaternion.identity;
        float leanPitch, leanYaw;
        public Transform Grip => right.Socket;
        public Transform TeaGrip => left.Socket;
        public Vector3 LeftForearmDir => left.ForearmWorld;
        // Kendi gözümüz kameradır: baş görünmez, ekranı eller ve masa doldurur.
        public Vector3 Eye => face == null ? Landmark(.092f, .084f) : Landmark(FaceRig.EyeUp, FaceRig.EyeOut);
        public Vector3 Mouth => face == null ? Landmark(.033f, .097f) : Landmark(FaceRig.MouthUp, FaceRig.MouthOut);
        public Vector3 HeadTop => seat.InverseTransformPoint(head.position) + Vector3.up * (FaceRig.Top * scale);
        public Quaternion Gaze => gaze;

        static readonly string[] Required =
        {
            "Hips", "Spine", "Head", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
            "RightUpperLeg", "RightLowerLeg", "RightFoot", "LeftUpperArm", "LeftLowerArm",
            "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand"
        };

        public static SeatedFigure Create(Transform seat, int style, bool local, float bodyScale = BodyScale, int look = 0)
        {
            var entry = RoomArt.Person(style, look);
            if (!entry) return null;
            var model = Object.Instantiate(entry, seat, false);
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            foreach (var key in Required)
                if (!bones.ContainsKey(key))
                {
                    Debug.LogWarning($"Karakter kemiği bulunamadı. {model.name} / {key}");
                    model.SetActive(false);
                    Object.Destroy(model);
                    return null;
                }
            if (local)
                foreach (var part in model.GetComponentsInChildren<Renderer>())
                    if (part.name.Contains("_Portrait") ||
                        (part is SkinnedMeshRenderer skin && skin.sharedMesh && skin.sharedMesh.name.Contains("_Portrait")))
                        part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            // Kendi yüzümüzü görmeyiz; kamera da gövdeyle sallanmasın.
            var face = local ? null : FaceRig.Attach(model.transform);
            return new SeatedFigure(seat, model.transform, bones, bodyScale, face, local ? .4f : 1f);
        }

        readonly Transform body;
        readonly Dictionary<string, Transform> boneMap;

        // Karakterim aksesuarlarını kemiklere takar ve kıyafet rengini uygular.
        public void Dress(int look) => Cosmetics.Apply(body, boneMap, look);

        SeatedFigure(Transform seat, Transform model, Dictionary<string, Transform> bones, float bodyScale, FaceRig face, float idle)
        {
            this.face = face;
            this.idle = idle;
            body = model;
            boneMap = bones;
            this.seat = seat;
            spine = bones["Spine"];
            head = bones["Head"];
            var hips = bones["Hips"];
            // Measure forward from the shoe so the FBX root's axis conversion is immaterial.
            var forward = Vector3.ProjectOnPlane(bones["LeftToes"].position - bones["LeftFoot"].position, seat.up);
            float yaw = Vector3.SignedAngle(forward, seat.forward, seat.up);
            model.rotation = Quaternion.AngleAxis(yaw, seat.up) * model.rotation;
            // Masa gerçekte olduğundan büyük (2,56 m); karakterleri ona oranlı göstermek için büyüt.
            model.localScale *= bodyScale;
            scale = Vector3.Distance(head.position, hips.position) / .65f;
            phase = seat.eulerAngles.y * Mathf.Deg2Rad;
            float ankleHeight = seat.InverseTransformPoint(bones["LeftFoot"].position).y;
            // Painted chair seat at 47 cm. Leave room for the back of the thigh above it.
            model.position += seat.TransformPoint(new Vector3(0, .47f + .089f * scale, -HipDepth)) - hips.position;
            Sit(bones, "Left", -1, ankleHeight);
            Sit(bones, "Right", 1, ankleHeight);
            spineRest = Quaternion.Inverse(seat.rotation) * spine.rotation;
            headRest = Quaternion.Inverse(seat.rotation) * head.rotation;
            left = new Arm(seat, bones, "Left", -1, scale);
            right = new Arm(seat, bones, "Right", 1, scale);
            leftFingers = new HandFingers(bones, "Left");
            rightFingers = new HandFingers(bones, "Right");
            Pose(new Vector2(0, -26), 1);
            left.Move(new Vector3(-.39f, .84f, -1.36f), 1);
            right.Move(new Vector3(.39f, .84f, -1.36f), 1);
        }

        void Sit(Dictionary<string, Transform> bones, string side, int sign, float ankleHeight)
        {
            var thigh = bones[side + "UpperLeg"];
            var knee = bones[side + "LowerLeg"];
            var foot = bones[side + "Foot"];
            var flat = foot.rotation;
            float length = Vector3.Distance(thigh.position, knee.position);
            float calf = Vector3.Distance(knee.position, foot.position);
            float drop = seat.InverseTransformPoint(thigh.position).y - ankleHeight - calf;
            var across = new Vector3(sign * .12f, 0, 1).normalized;
            var direction = across * Mathf.Sqrt(Mathf.Max(0, length * length - drop * drop)) - Vector3.up * drop;
            thigh.rotation = Quaternion.FromToRotation(knee.position - thigh.position,
                seat.TransformDirection(direction)) * thigh.rotation;
            knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, -seat.up) * knee.rotation;
            foot.rotation = flat;
        }

        Vector3 Landmark(float height, float depth) =>
            seat.InverseTransformPoint(head.position) + gaze * new Vector3(0, height, depth) * scale;

        public void Talk(float level) => face?.Talk(level);
        public void Feel(float mood) => face?.Feel(mood);

        // lean: gövdenin ek öne eğilmesi (derece); eksi değer arkaya yaslanma.
        public void Pose(Vector2 look, float blend, Vector3 reachTarget = default, float lean = 0f)
        {
            face?.Tick();
            float time = Time.time * 1.73f + phase;
            float targetLean = reachTarget != default ? Mathf.Clamp01((reachTarget.z + 1.05f) / 1.65f) : 0f;
            float targetTwist = targetLean > .02f ? Mathf.Clamp(reachTarget.x / 1.25f, -1f, 1f) * 22f * targetLean : 0f;
            leanPitch = Mathf.Lerp(leanPitch, targetLean * 32f + lean, blend);
            leanYaw = Mathf.Lerp(leanYaw, targetTwist, blend);
            // Nefes (yaklaşık 3,6 sn) ve ağır ağır yer değiştiren ağırlık; kollar IK ile bunun üstüne oturur.
            float breath = Mathf.Sin(time) + .22f * Mathf.Sin(2f * time + .6f);
            float shift = (Mathf.PerlinNoise(Time.time * .13f, phase * 3.1f) - .5f) * 2f;
            float turn = (Mathf.PerlinNoise(phase * 5.7f, Time.time * .10f) - .5f) * 2f;
            spine.rotation = seat.rotation * Quaternion.Euler(11 + leanPitch + idle * (1.05f * breath + 1.2f * shift),
                leanYaw + idle * 3.2f * turn, idle * (.5f * Mathf.Sin(.57f * time) + 2.3f * shift)) * spineRest;
            var aim = Quaternion.Euler(-Mathf.Clamp(look.y, -49, 31), Mathf.Clamp(look.x, -72, 72), 0);
            if (face != null)
            {
                var ahead = (Quaternion.Inverse(gaze) * aim).eulerAngles;
                face.Glance(new Vector2(Mathf.DeltaAngle(0, ahead.y), -Mathf.DeltaAngle(0, ahead.x)));
            }
            gaze = Quaternion.Slerp(gaze, aim, blend);
            head.rotation = seat.rotation * gaze * headRest;
        }

        public void MoveRight(Vector3 target, float blend) => right.Move(target, blend, 0f, 0f);
        public void BraceRight(Vector3 elbow, Vector3 grip, float roll) => right.Brace(elbow, grip, roll);
        public void MoveLeft(Vector3 target, float blend, float wristRoll = 0f, float wristPitch = 0f) =>
            left.Move(target, blend, wristRoll, wristPitch);
        public void PoseLeftFingers(HandPose pose, float blend) => leftFingers.Apply(pose, blend);
        public void PoseRightFingers(HandPose pose, float blend) => rightFingers.Apply(pose, blend);
        public bool TryGetCigarettePinch(out Vector3 worldPos, out Vector3 worldBackOfHand, out Vector3 worldFingerDir) =>
            leftFingers.TryGetCigarettePinch(out worldPos, out worldBackOfHand, out worldFingerDir);

        internal static bool ComputeHandBasis(Vector3 handPos, Vector3 index1Pos, Vector3 pinky1Pos,
            Vector3 mid1Pos, Vector3 mid2Pos, out Vector3 fwd, out Vector3 across, out Vector3 palmIn, out Vector3 curlWorld)
        {
            fwd = across = palmIn = curlWorld = Vector3.zero;
            Vector3 knuckleCenter = (index1Pos + pinky1Pos) * .5f;
            fwd = knuckleCenter - handPos;
            if (fwd.sqrMagnitude < 1e-8f) return false;
            fwd.Normalize();

            across = pinky1Pos - index1Pos;
            across -= Vector3.Project(across, fwd);
            if (across.sqrMagnitude < 1e-8f) return false;
            across.Normalize();

            Vector3 midVec = mid2Pos - mid1Pos;
            palmIn = midVec - Vector3.Project(midVec, fwd) - Vector3.Project(midVec, across);
            if (palmIn.sqrMagnitude < 1e-8f) return false;
            palmIn.Normalize();

            // In Unity's left-handed basis, rotating +angle around Cross(fwd, palmIn) swings fwd straight into palmIn.
            curlWorld = Vector3.Cross(fwd, palmIn);
            if (curlWorld.sqrMagnitude < 1e-8f) return false;
            curlWorld.Normalize();
            return true;
        }

        sealed class HandFingers
        {
            readonly Transform hand;
            readonly Transform[] b1 = new Transform[4], b2 = new Transform[4];
            readonly Quaternion[] r1 = new Quaternion[4], r2 = new Quaternion[4];
            readonly Vector3[] axis1 = new Vector3[4], axis2 = new Vector3[4];
            readonly Vector3 palmInLocal;
            readonly Transform th1, th2;
            readonly Quaternion thR1, thR2, thOppose;
            readonly Vector3 thAxis2;
            readonly bool valid;
            readonly float[] cur1 = new float[4], cur2 = new float[4];
            float curTh1, curTh2;

            static readonly string[] Names = { "Index", "Middle", "Ring", "Pinky" };

            public HandFingers(Dictionary<string, Transform> bones, string side)
            {
                if (!bones.TryGetValue(side + "Hand", out hand) ||
                    !bones.TryGetValue(side + "Index1", out var idx1) ||
                    !bones.TryGetValue(side + "Pinky1", out var pnk1) ||
                    !bones.TryGetValue(side + "Middle1", out var mid1) ||
                    !bones.TryGetValue(side + "Middle2", out var mid2))
                    return;

                // Derive exact orthogonal hand basis (fwd, across, pure inward palmIn) so fingers hinge straight
                // into the palm with zero sideways splay on both Left and Right hands.
                if (!ComputeHandBasis(hand.position, idx1.position, pnk1.position, mid1.position, mid2.position,
                    out var fwd, out var across, out var palmIn, out var curlWorld))
                    return;

                palmInLocal = hand.InverseTransformDirection(palmIn).normalized;

                for (int i = 0; i < 4; i++)
                {
                    if (!bones.TryGetValue(side + Names[i] + "1", out b1[i]) ||
                        !bones.TryGetValue(side + Names[i] + "2", out b2[i]))
                        return;
                    r1[i] = b1[i].localRotation;
                    r2[i] = b2[i].localRotation;
                    axis1[i] = b1[i].parent.InverseTransformDirection(curlWorld).normalized;
                    axis2[i] = b2[i].parent.InverseTransformDirection(curlWorld).normalized;
                }

                if (bones.TryGetValue(side + "Thumb1", out th1) && bones.TryGetValue(side + "Thumb2", out th2))
                {
                    thR1 = th1.localRotation;
                    thR2 = th2.localRotation;
                    Vector3 tDir = (th2.position - th1.position).normalized;
                    // Swing thumb cleanly inward across the palm (toward palmIn + across) to oppose fingers naturally.
                    Vector3 opposeDir = (fwd * .42f + across * .54f + palmIn * .73f).normalized;
                    var worldOpp = Quaternion.FromToRotation(tDir, opposeDir);
                    worldOpp.ToAngleAxis(out float ang, out Vector3 worldAxis);
                    Vector3 localAxis = th1.parent.InverseTransformDirection(worldAxis).normalized;
                    thOppose = Quaternion.AngleAxis(Mathf.Min(ang, 54f), localAxis);

                    Vector3 th2FlexDir = (palmIn * .82f + across * .57f).normalized;
                    Quaternion.FromToRotation(tDir, th2FlexDir).ToAngleAxis(out _, out Vector3 wAx2);
                    thAxis2 = th2.parent.InverseTransformDirection(wAx2).normalized;
                }
                valid = true;
            }

            public bool TryGetCigarettePinch(out Vector3 worldPos, out Vector3 worldBackOfHand, out Vector3 worldFingerDir)
            {
                if (!valid || !hand)
                {
                    worldPos = worldBackOfHand = worldFingerDir = Vector3.zero;
                    return false;
                }
                Vector3 iPos = Vector3.Lerp(b1[0].position, b2[0].position, .72f);
                Vector3 mPos = Vector3.Lerp(b1[1].position, b2[1].position, .72f);
                worldPos = (iPos + mPos) * .5f;
                worldBackOfHand = -hand.TransformDirection(palmInLocal).normalized;
                worldFingerDir = ((b2[0].position - b1[0].position) + (b2[1].position - b1[1].position)).normalized;
                return true;
            }

            public void Apply(HandPose pose, float blend)
            {
                if (!valid) return;
                float i1, i2, m1, m2, rg1, rg2, p1, p2, t1, t2;
                switch (pose)
                {
                    case HandPose.TeaGrip:
                        i1 = 58f; i2 = 54f; m1 = 64f; m2 = 60f; rg1 = 68f; rg2 = 62f; p1 = 66f; p2 = 58f;
                        t1 = .72f; t2 = 30f;
                        break;
                    case HandPose.CigarettePinch:
                        i1 = 6f; i2 = 6f; m1 = 8f; m2 = 8f; rg1 = 76f; rg2 = 72f; p1 = 80f; p2 = 74f;
                        t1 = .52f; t2 = 22f;
                        break;
                    case HandPose.RosaryHold:
                        i1 = 36f; i2 = 32f; m1 = 56f; m2 = 52f; rg1 = 66f; rg2 = 60f; p1 = 70f; p2 = 62f;
                        t1 = .56f; t2 = 24f;
                        break;
                    case HandPose.RosaryPull:
                    {
                        float flick = .5f + .5f * Mathf.Sin(Time.time * 21.4f);
                        i1 = 38f + flick * 12f; i2 = 34f + flick * 14f;
                        m1 = 58f; m2 = 54f; rg1 = 68f; rg2 = 62f; p1 = 72f; p2 = 64f;
                        t1 = .40f + flick * .46f; t2 = 16f + flick * 28f;
                        break;
                    }
                    case HandPose.Clasp:
                        i1 = 44f; i2 = 46f; m1 = 48f; m2 = 50f; rg1 = 52f; rg2 = 52f; p1 = 54f; p2 = 50f;
                        t1 = .62f; t2 = 26f;
                        break;
                    case HandPose.TileGrip:
                        i1 = 32f; i2 = 28f; m1 = 36f; m2 = 32f; rg1 = 44f; rg2 = 40f; p1 = 48f; p2 = 42f;
                        t1 = .46f; t2 = 20f;
                        break;
                    default: // Relaxed
                        i1 = 12f; i2 = 10f; m1 = 16f; m2 = 14f; rg1 = 20f; rg2 = 16f; p1 = 24f; p2 = 18f;
                        t1 = .14f; t2 = 8f;
                        break;
                }
                float[] tgt1 = { i1, m1, rg1, p1 };
                float[] tgt2 = { i2, m2, rg2, p2 };
                for (int k = 0; k < 4; k++)
                {
                    cur1[k] = Mathf.Lerp(cur1[k], tgt1[k], blend);
                    cur2[k] = Mathf.Lerp(cur2[k], tgt2[k], blend);
                    b1[k].localRotation = Quaternion.AngleAxis(cur1[k], axis1[k]) * r1[k];
                    b2[k].localRotation = Quaternion.AngleAxis(cur2[k], axis2[k]) * r2[k];
                }
                if (th1 && th2)
                {
                    curTh1 = Mathf.Lerp(curTh1, t1, blend);
                    curTh2 = Mathf.Lerp(curTh2, t2, blend);
                    th1.localRotation = Quaternion.Slerp(Quaternion.identity, thOppose, curTh1) * thR1;
                    th2.localRotation = Quaternion.AngleAxis(curTh2, thAxis2) * thR2;
                }
            }
        }

        // Istaka (z ≈ -1.055, üst kenar + taşlar y ≈ 1.07, |x| ≤ 0.65) üstünden kol ve elin çarpmadan geçmesi için
        // hem el hedefini hem de dirsek ipucunu (hint) yükselterek temiz bir kavis hesaplar.
        internal static Vector3 ClearRackTarget(Vector3 goal, Vector3 target, int sign)
        {
            if (sign <= 0) return goal;
            bool crossesRackZ = (goal.z > -1.38f && goal.z < -0.62f) ||
                (target.z > -1.04f && goal.z < -0.62f) ||
                (goal.z > -1.04f && target.z < -1.12f);
            bool overRackX = Mathf.Abs(goal.x) < 0.78f || Mathf.Abs(target.x) < 0.78f;
            if (!crossesRackZ || !overRackX) return goal;
            float u = Mathf.Clamp01(Mathf.InverseLerp(-1.38f, -0.62f, goal.z));
            float arc = Mathf.Sin(u * Mathf.PI);
            float minClearY = 1.14f + arc * .11f;
            if (goal.y < minClearY)
                goal.y = Mathf.Lerp(goal.y, minClearY, Mathf.Max(arc, .45f));
            return goal;
        }

        internal static bool SegmentHitsRack(Vector3 a, Vector3 b, out float deficit)
        {
            deficit = 0f;
            const float rackMinZ = -1.18f, rackMaxZ = -0.90f, rackHalfX = 0.70f, rackTopY = 1.13f;
            float dz = b.z - a.z;
            for (int step = 0; step <= 6; step++)
            {
                float t = step / 6f;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (p.z >= rackMinZ && p.z <= rackMaxZ && Mathf.Abs(p.x) <= rackHalfX && p.y < rackTopY)
                    deficit = Mathf.Max(deficit, rackTopY - p.y);
            }
            if (Mathf.Abs(dz) > 1e-4f)
            {
                float tz = (-1.04f - a.z) / dz;
                if (tz >= 0f && tz <= 1f)
                {
                    Vector3 p = Vector3.Lerp(a, b, tz);
                    if (Mathf.Abs(p.x) <= rackHalfX && p.y < rackTopY)
                        deficit = Mathf.Max(deficit, rackTopY - p.y);
                }
            }
            return deficit > 0f;
        }

        sealed class Arm
        {
            readonly Transform seat, upper, lower, hand;
            readonly Quaternion upperRest, lowerRest, handRest;
            readonly Vector3 upperAxis, lowerAxis, hint, lowerRestPos, handRestPos;
            readonly float upperLength, lowerLength, palm;
            readonly int sign;
            public readonly Transform Socket;
            public Vector3 ForearmWorld { get; private set; }
            Vector3 goal;
            float stretch = 1f, rollCur, pitchCur;

            public Arm(Transform seat, Dictionary<string, Transform> bones, string side, int sign, float scale)
            {
                this.seat = seat;
                this.sign = sign;
                upper = bones[side + "UpperArm"];
                lower = bones[side + "LowerArm"];
                hand = bones[side + "Hand"];
                lowerRestPos = lower.localPosition;
                handRestPos = hand.localPosition;
                var inverse = Quaternion.Inverse(seat.rotation);
                upperRest = inverse * upper.rotation;
                lowerRest = inverse * lower.rotation;
                handRest = inverse * hand.rotation;
                upperAxis = inverse * (lower.position - upper.position);
                lowerAxis = inverse * (hand.position - lower.position);
                upperLength = upperAxis.magnitude;
                lowerLength = lowerAxis.magnitude;
                hint = new Vector3(sign * .7f, -1, -.38f);
                palm = bones.TryGetValue(side + "Middle1", out var knuckle) ? 1.04f * Vector3.Distance(hand.position, knuckle.position) : .081f * scale;
                // Preserve metre units even when the importer applies a scale on the armature.
                Socket = Shapes.Root(null, "Avuç");
                Socket.SetParent(hand, true);
            }

            /// <summary>Dirseği ve eli verilen yere oturtur (bilek güreşi). Kemikler aradaki uzaklığa göre az uzar ya da kısalır.</summary>
            public void Brace(Vector3 elbow, Vector3 grip, float roll)
            {
                var shoulder = seat.InverseTransformPoint(upper.position);
                // Avuç dik durur ve eğimle yatar; bilek, dirsekten gelen kolla elin arasında kalır.
                var tilt = Quaternion.Euler(0, 0, roll);
                var up = Vector3.Slerp((grip - elbow).normalized, tilt * Vector3.up, .55f).normalized;
                var forearm = grip - up * palm - elbow;
                lower.localPosition = lowerRestPos * (Vector3.Distance(shoulder, elbow) / upperLength);
                hand.localPosition = handRestPos * (forearm.magnitude / lowerLength);
                ForearmWorld = seat.TransformDirection(forearm.normalized);
                upper.rotation = seat.rotation * Quaternion.FromToRotation(upperAxis, elbow - shoulder) * upperRest;
                lower.rotation = seat.rotation * Quaternion.FromToRotation(lowerAxis, forearm) * lowerRest;
                // Dinlenen elde parmakların ve elin sırtının yönü (Tools/Blender/cizgi/kisi.py: HA, EL); sırt dışarı bakar, avuç rakibin avucuna.
                var rest = Quaternion.LookRotation(new Vector3(sign * .65f, -.76f, .13f), new Vector3(sign * .486f, .416f, .77f));
                hand.rotation = seat.rotation * Quaternion.LookRotation(up, tilt * new Vector3(sign, 0, 0)) * Quaternion.Inverse(rest) * handRest;
                goal = grip;
                stretch = 1;
                Socket.SetPositionAndRotation(hand.position + seat.TransformDirection(up) * palm, seat.rotation);
            }

            public void Move(Vector3 target, float blend, float wristRoll = 0f, float wristPitch = 0f)
            {
                var shoulder = seat.InverseTransformPoint(upper.position);
                // Prevent the arm from ever folding backward behind the shoulder or into the camera.
                if (target.z < shoulder.z + .09f) target.z = shoulder.z + .09f;
                goal = Vector3.Lerp(goal, target, blend);

                // Keep reaching hand/forearm cleanly OVER the wooden Okey rack (both reaching out and pulling back).
                var solvedGoal = ClearRackTarget(goal, target, sign);

                float dist = Vector3.Distance(shoulder, solvedGoal);
                float natural = (upperLength + lowerLength + palm) * .98f;
                float wantStretch = dist > natural ? Mathf.Min(3.4f, dist / natural) : 1f;
                stretch = Mathf.Lerp(stretch, wantStretch, Mathf.Min(1f, blend * 1.4f));
                lower.localPosition = lowerRestPos * stretch;
                hand.localPosition = handRestPos * stretch;

                // Raise the elbow hint smoothly whenever reaching forward past the rack so upper/lower arm clear the top.
                float reachOut = sign > 0 ? Mathf.Clamp01(Mathf.InverseLerp(-1.28f, -0.72f, solvedGoal.z)) : 0f;
                var activeHint = Vector3.Lerp(hint, new Vector3(sign * .68f, .52f, -.15f), reachOut);
                var elbow = TwoBoneIK.Solve(shoulder, solvedGoal, activeHint, upperLength * stretch, (lowerLength + palm) * stretch, out var grip);

                // Final geometric clearance check: if forearm or elbow would still intersect the rack, lift elbow/hand above it.
                if (sign > 0 && (SegmentHitsRack(shoulder, elbow, out float d1) || SegmentHitsRack(elbow, grip, out float d2)))
                {
                    float lift = Mathf.Max(SegmentHitsRack(shoulder, elbow, out d1) ? d1 : 0f,
                        SegmentHitsRack(elbow, grip, out d2) ? d2 : 0f);
                    var highHint = new Vector3(sign * .55f, 1.1f, -.05f);
                    var liftedGoal = solvedGoal + Vector3.up * Mathf.Clamp(lift * .85f, .04f, .24f);
                    elbow = TwoBoneIK.Solve(shoulder, liftedGoal, highHint, upperLength * stretch, (lowerLength + palm) * stretch, out grip);
                }

                var forearm = grip - elbow;
                var foreDir = forearm.normalized;
                ForearmWorld = seat.TransformDirection(foreDir);
                upper.rotation = seat.rotation * Quaternion.FromToRotation(upperAxis, elbow - shoulder) * upperRest;
                lower.rotation = seat.rotation * Quaternion.FromToRotation(lowerAxis, forearm) * lowerRest;
                var fingers = new Vector3(sign * .65f, -.76f, .13f);
                rollCur = Mathf.Lerp(rollCur, wristRoll, blend);
                pitchCur = Mathf.Lerp(pitchCur, wristPitch, blend);
                var baseHand = Quaternion.FromToRotation(fingers, forearm) * handRest;
                var twist = Quaternion.AngleAxis(rollCur, foreDir) * Quaternion.AngleAxis(pitchCur, Vector3.Cross(Vector3.up, foreDir).normalized);
                hand.rotation = seat.rotation * twist * baseHand;
                Socket.SetPositionAndRotation(hand.position + ForearmWorld * palm, seat.rotation);
            }
        }
    }
}
