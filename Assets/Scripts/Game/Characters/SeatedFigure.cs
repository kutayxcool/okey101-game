using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Okey.Game
{
    // Bone transforms are driven directly. Pose calculations use the seat's +Z toward the table.
    internal sealed class SeatedFigure
    {
        readonly Transform seat, spine, head;
        readonly Quaternion spineRest, headRest;
        readonly Arm left, right;
        readonly float scale, phase;
        internal const float BodyScale = 1.18f;
        Quaternion gaze = Quaternion.identity;
        public Transform Grip => right.Socket;
        public Transform TeaGrip => left.Socket;
        public Vector3 Eye => Landmark(.092f, .084f);
        public Vector3 Mouth => Landmark(.033f, .097f);
        public Quaternion Gaze => gaze;

        static readonly string[] Required =
        {
            "Hips", "Spine", "Head", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
            "RightUpperLeg", "RightLowerLeg", "RightFoot", "LeftUpperArm", "LeftLowerArm",
            "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand"
        };

        public static SeatedFigure Create(Transform seat, int style, bool local)
        {
            var catalog = RoomArt.Current;
            var entries = catalog ? catalog.characters : null;
            if (entries == null || (uint)style >= entries.Length || !entries[style]) return null;
            var model = Object.Instantiate(entries[style], seat, false);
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
            return new SeatedFigure(seat, model.transform, bones);
        }

        SeatedFigure(Transform seat, Transform model, Dictionary<string, Transform> bones)
        {
            this.seat = seat;
            spine = bones["Spine"];
            head = bones["Head"];
            var hips = bones["Hips"];
            // Measure forward from the shoe so the FBX root's axis conversion is immaterial.
            var forward = Vector3.ProjectOnPlane(bones["LeftToes"].position - bones["LeftFoot"].position, seat.up);
            float yaw = Vector3.SignedAngle(forward, seat.forward, seat.up);
            model.rotation = Quaternion.AngleAxis(yaw, seat.up) * model.rotation;
            // Masa gerçekte olduğundan büyük (2,56 m); karakterleri ona oranlı göstermek için büyüt.
            model.localScale *= BodyScale;
            scale = Vector3.Distance(head.position, hips.position) / .65f;
            phase = seat.eulerAngles.y * Mathf.Deg2Rad;
            float ankleHeight = seat.InverseTransformPoint(bones["LeftFoot"].position).y;
            // Painted chair seat at 47 cm. Leave room for the back of the thigh above it.
            model.position += seat.TransformPoint(new Vector3(0, .47f + .089f * scale, -1.845f)) - hips.position;
            Sit(bones, "Left", -1, ankleHeight);
            Sit(bones, "Right", 1, ankleHeight);
            spineRest = Quaternion.Inverse(seat.rotation) * spine.rotation;
            headRest = Quaternion.Inverse(seat.rotation) * head.rotation;
            left = new Arm(seat, bones, "Left", -1, scale);
            right = new Arm(seat, bones, "Right", 1, scale);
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

        public void Pose(Vector2 look, float blend)
        {
            float time = Time.time * 1.73f + phase;
            spine.rotation = seat.rotation * Quaternion.Euler(11 + .48f * Mathf.Sin(time),
                0, .43f * Mathf.Sin(.57f * time)) * spineRest;
            var aim = Quaternion.Euler(-Mathf.Clamp(look.y, -49, 31), Mathf.Clamp(look.x, -72, 72), 0);
            gaze = Quaternion.Slerp(gaze, aim, blend);
            head.rotation = seat.rotation * gaze * headRest;
        }

        public void MoveRight(Vector3 target, float blend) => right.Move(target, blend);
        public void MoveLeft(Vector3 target, float blend) => left.Move(target, blend);

        sealed class Arm
        {
            readonly Transform seat, upper, lower, hand;
            readonly Quaternion upperRest, lowerRest, handRest;
            readonly Vector3 upperAxis, lowerAxis, hint;
            readonly float upperLength, lowerLength, palm;
            readonly int sign;
            public readonly Transform Socket;
            Vector3 goal;

            public Arm(Transform seat, Dictionary<string, Transform> bones, string side, int sign, float scale)
            {
                this.seat = seat;
                this.sign = sign;
                upper = bones[side + "UpperArm"];
                lower = bones[side + "LowerArm"];
                hand = bones[side + "Hand"];
                var inverse = Quaternion.Inverse(seat.rotation);
                upperRest = inverse * upper.rotation;
                lowerRest = inverse * lower.rotation;
                handRest = inverse * hand.rotation;
                upperAxis = inverse * (lower.position - upper.position);
                lowerAxis = inverse * (hand.position - lower.position);
                upperLength = upperAxis.magnitude;
                lowerLength = lowerAxis.magnitude;
                hint = new Vector3(sign * .7f, -1, -.38f);
                palm = .081f * scale;
                // Preserve metre units even when the importer applies a scale on the armature.
                Socket = Shapes.Root(null, "Avuç");
                Socket.SetParent(hand, true);
            }

            public void Move(Vector3 target, float blend)
            {
                goal = Vector3.Lerp(goal, target, blend);
                var shoulder = seat.InverseTransformPoint(upper.position);
                var elbow = TwoBoneIK.Solve(shoulder, goal, hint, upperLength, lowerLength + palm, out var grip);
                var forearm = grip - elbow;
                upper.rotation = seat.rotation * Quaternion.FromToRotation(upperAxis, elbow - shoulder) * upperRest;
                lower.rotation = seat.rotation * Quaternion.FromToRotation(lowerAxis, forearm) * lowerRest;
                var fingers = new Vector3(sign * .65f, -.76f, .13f);
                hand.rotation = seat.rotation * Quaternion.FromToRotation(fingers, forearm) * handRest;
                Socket.SetPositionAndRotation(hand.position + seat.TransformDirection(forearm.normalized * palm), seat.rotation);
            }
        }
    }
}
