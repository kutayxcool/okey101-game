using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Cemal Dayı'nın gövdesi: modeli kurar, verilen yolda yürütür, çay uzatma ve bekleme duruşlarını verir.
    // Okey masasında CemalDayiNpc, Çiçek Kıraathanesi'nde TeaMan kullanır. Yol ve hedefler üst nesnenin yerelindedir.
    internal sealed class CemalBody
    {
        const float WalkSpeed = 1.10f;
        const float TurnSpeed = 7.5f;

        public readonly Transform Frame;
        readonly Transform bodyPivot, upperBody, headPivot, rightArmPivot, leftArmPivot, teaProp, leftFoot, rightFoot;
        readonly Transform leftLegPivot, leftShinPivot, rightLegPivot, rightShinPivot;
        readonly Transform tray, glasses; // sağ elinden sarkan askılı çay tepsisi
        readonly float facing = 1;
        float stridePhase, carry;
        static readonly Vector3 Palm = new(.14f, -.54f, 0); // kol ekleminin yerelinde avuç içi

        public Vector3 HeadWorld => Frame.TransformPoint(new Vector3(0f, 1.84f, 0f));
        public Vector3 TeaWorld => teaProp ? teaProp.position : Frame.TransformPoint(new Vector3(0.16f, 1.18f, 0.32f));

        public CemalBody(Transform parent, Vector3 at, float yaw, float scale)
        {
            Frame = Root(parent, "CemalDayi", at);
            Frame.localRotation = Quaternion.Euler(0, yaw, 0);
            Frame.localScale = Vector3.one * scale;

            var prefab = RoomArt.Current ? RoomArt.Current.cemalDayi : null;
            if (prefab)
            {
                var inst = Object.Instantiate(prefab, Frame, false).transform;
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

                // Guarantee the character mesh faces Frame's local +Z forward (never walks backwards!).
                if (teaProp && Frame.InverseTransformPoint(teaProp.position).z < 0f)
                    inst.localRotation = Quaternion.Euler(0f, 180f, 0f);
                facing = inst.localRotation.y > .5f ? -1 : 1;
                Matte(inst);
            }
            else
            {
                bodyPivot = Root(Frame, "BodyPivot");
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

            if (!Bootstrap.Current) return;
            tray = Tray(Frame, out glasses);
            tray.gameObject.SetActive(false);
        }

        // Modelin kumaşı ve teni lambaların altında ıslak gibi parlamasın.
        static void Matte(Transform model)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials;
                foreach (var m in mats)
                    foreach (var (key, value) in new[] { ("_Smoothness", .12f), ("roughnessFactor", 1f), ("_Metallic", 0f), ("metallicFactor", 0f) })
                        if (m && m.HasProperty(key)) m.SetFloat(key, value);
                r.materials = mats;
            }
        }

        static Transform Tray(Transform parent, out Transform glasses)
        {
            const int Steel = 0xaeb4b8;
            var t = Root(parent, "Askılı tepsi");
            Disc(t, new(0, -.33f, 0), .32f, .008f, Steel);
            for (int i = 0; i < 3; i++)
            {
                var edge = Quaternion.Euler(0, i * 120 + 30, 0) * new Vector3(0, -.33f, .15f);
                HouseRoom.Line(t, edge, new Vector3(0, -.03f, 0), .007f, Steel);
            }
            Ball(t, new(0, -.015f, 0), new(.035f, .035f, .035f), Steel);
            glasses = Root(t, "Bardaklar", new(0, -.326f, 0));
            for (int i = 0; i < 4; i++)
            {
                var at = Quaternion.Euler(0, i * 90 + 15, 0) * new Vector3(0, 0, .085f);
                Disc(glasses, at + new Vector3(0, .003f, 0), .085f, .006f, 0xeeeeee);
                Disc(glasses, at + new Vector3(0, .034f, 0), .042f, .056f, 0x8a2a10);
                Disc(glasses, at + new Vector3(0, .07f, 0), .044f, .018f, 0xd6dcd8);
            }
            return t;
        }

        // Tepsi avuçtan sarkar, kol sallansa da düz durur.
        void Hang(float dt)
        {
            carry = Mathf.MoveTowards(carry, tray && tray.gameObject.activeSelf ? 1 : 0, dt * 3);
            if (!tray || !rightArmPivot) return;
            tray.position = rightArmPivot.TransformPoint(Palm);
            tray.localRotation = Quaternion.Euler(1.5f * Mathf.Sin(stridePhase), 0, 1.2f * Mathf.Cos(stridePhase));
        }

        float CarryPitch => -26 * carry * facing;

        public void DropTray()
        {
            if (tray) tray.gameObject.SetActive(false);
        }

        public bool Walk(List<Vector3> path, ref int index, float dt)
        {
            if (index >= path.Count) return true;
            Vector3 target = path[index];
            Vector3 current = Frame.localPosition;
            Vector3 delta = target - current;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (dist < 0.06f)
            {
                Frame.localPosition = target;
                index++;
                return index >= path.Count;
            }

            Vector3 moveDir = delta / dist;
            TurnTowardDir(moveDir, dt);
            Vector3 flatFwd = Frame.localRotation * Vector3.forward; // yol gibi üst nesnenin yerelinde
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
            Frame.localPosition = current + moveDir * step;
            AnimateWalk(dt, Mathf.Max(0.45f, speedScale), step);
            return false;
        }

        public void TurnTo(Vector3 roomTarget, float dt)
        {
            Vector3 dir = roomTarget - Frame.localPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            TurnTowardDir(dir.normalized, dt);
        }

        void TurnTowardDir(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion goal = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Frame.localRotation = Quaternion.Slerp(Frame.localRotation, goal, 1f - Mathf.Exp(-TurnSpeed * dt));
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
                    Quaternion.Euler(CarryPitch + s * 7f * amp, 0f, 0f), smooth);
            if (leftFoot) leftFoot.localPosition = new Vector3(leftFoot.localPosition.x, 0f, s * 0.06f * amp);
            if (rightFoot) rightFoot.localPosition = new Vector3(rightFoot.localPosition.x, 0f, -s * 0.06f * amp);
            Hang(dt);
        }

        public void Serve(float dt, float blend)
        {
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
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(CarryPitch - blend * 14f, -blend * 5f, 0f), k);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(-blend * 6f, 0f, 0f), k);
            Hang(dt);
        }

        public void Idle(float dt)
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
            if (rightArmPivot) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(CarryPitch, 0, 0), k);
            if (leftArmPivot) leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.identity, k);
            Hang(dt);
        }

        public void ShowTea(bool visible)
        {
            if (teaProp) teaProp.gameObject.SetActive(visible);
            if (!tray) return;
            glasses.gameObject.SetActive(visible);
            if (visible) tray.gameObject.SetActive(true); // boşalan tepsi ocağa dönene kadar elinde kalır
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
    }
}
