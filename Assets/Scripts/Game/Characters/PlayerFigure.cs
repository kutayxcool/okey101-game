using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class PlayerFigure
    {
        const int Skin = 0xd89568, Dark = 0x2e211c, Grey = 0xb2a798;
        readonly Transform root, head, right, left;
        readonly SeatedFigure figure;
        readonly Arm[] arms = new Arm[2];
        readonly Tea tea;
        readonly Cigarette cigarette;
        float teaLift, cigaretteLift, toMouth;
        static readonly Vector3 Hand = new(-.35f, 1.12f, -1.27f);
        static readonly Vector3 Lips = new(0, -.099f, .166f);
        readonly bool local;
        public Vector2 Look = new(0, -26);
        public Vector3 Aim;
        public Vector3 Reach;
        public float Until;
        public Transform Grip => figure?.Grip ?? right;
        public Vector3 TileOffset => figure == null ? new(-.067f, .019f, .064f) : new(-.042f, .037f, .035f);
        public Vector3 Eye => figure?.Eye ?? Board.Eye;
        public int Avatar { get; }
        public Transform RootObject => root;

        public PlayerFigure(Transform seat, int style, bool local)
        {
            this.local = local;
            Avatar = style;
            root = Root(seat, "Oyuncu");
            tea = new Tea(root);
            cigarette = new Cigarette(root);
            figure = SeatedFigure.Create(root, style, local);
            if (figure != null) return;
            int jacket = new[] { 0x614331, 0x314057, 0x21606b, 0x242225 }[style];
            int sleeve = style == 0 ? 0xe6cca6 : jacket;
            int hair = style == 1 ? Grey : Dark;
            float belly = style == 1 ? .62f : .47f;
            Ball(root, new(0, .95f, -1.87f), new(belly, .87f, belly * .78f), jacket);
            Box(root, new(0, 1.22f, -1.832f), new(.51f, .28f, .25f), jacket);
            Box(root, new(0, 1.17f, -1.66f), new(.16f, .38f, .06f), style == 2 ? jacket : 0xf3dec0);
            Box(root, new(0, 1.19f, -1.62f), new(style == 1 ? .06f : .012f, .38f, .018f), style == 1 ? 0x9b352b : Grey);
            Disc(root, new(0, 1.4f, -1.84f), .17f, .22f, Skin);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                var leg = new Vector3(side * .16f, .575f, -1.56f);
                Ball(root, leg, new(.238f, .21f, .68f), jacket);
                Box(root, new(leg.x, .33f, -1.32f), new(.18f, .52f, .19f), jacket);
                Ball(root, new(leg.x, .084f, -1.25f), new(.205f, .161f, .34f), Dark);
                arms[i] = new Arm(root, side, sleeve, style == 2);
            }
            left = arms[0].palm;
            right = arms[1].palm;
            if (style == 3)
                for (int i = 0; i < 18; i++)
                    Ball(left, new(.038f * Mathf.Sin(i * Mathf.PI / 9), -.079f + .09f * Mathf.Cos(i * Mathf.PI / 9), .04f),
                        Vector3.one * .022f, 0xb75819);
            head = Root(root, "Baş", new(0, 1.57f, -1.82f));
            Ball(head, default, new(.305f, .38f, .324f), Skin);
            Ball(head, new(0, -.067f, .028f), new(.27f, .24f, .269f), style == 2 ? 0x77503d : Skin);
            Ball(head, new(0, -.026f, .157f), new(.056f, .079f, .068f), Skin);
            Box(head, new(0, -.099f, .15f), new(.083f, .014f, .014f), 0x723c30);
            for (int i = -1; i <= 1; i += 2)
            {
                Ball(head, new(.15f * i, -.013f, 0), new(.058f, .092f, .05f), Skin);
                Ball(head, new(.061f * i, .017f, .15f), new(.048f, .03f, .018f), 0xffefda);
                Ball(head, new(.061f * i, .016f, .16f), new(.021f, .026f, .012f), Dark);
                Box(head, new(.061f * i, .052f, .149f), new(.068f, .014f, .013f), hair);
                if (style == 0)
                    Ball(head, new(.039f * i, -.074f, .157f), new(.103f, .043f, .032f), Dark)
                        .localRotation = Quaternion.Euler(0, 0, -i * 18);
                if (style == 1)
                {
                    Box(head, new(.063f * i, .02f, .176f), new(.109f, .079f, .008f), Dark);
                    Box(head, new(.063f * i, .02f, .181f), new(.095f, .064f, .006f), 0x62757a);
                    Box(head, new(0, .025f, .177f), new(.04f, .01f, .009f), Dark);
                }
            }
            if (style != 3) Ball(head, new(0, .093f, -.034f), new(.319f, .233f, .329f), hair);
            if (style == 0)
            {
                Ball(head, new(0, .15f, .01f), new(.36f, .195f, .37f), 0x755b3a);
                Ball(head, new(0, .108f, .138f), new(.323f, .036f, .241f), 0x4f3924);
            }
            head.gameObject.SetActive(!local);
        }

        Quaternion ViewRotation => Quaternion.Euler(-Look.y, Look.x, 0);

        public void SyncProp(Chair c, Chair previous)
        {
            tea.Sync(c.sip);
            if (figure != null) return;
            if (previous?.prop != PropState.CigaretteMouth || c.prop != PropState.CigaretteHand) return;
            var origin = local ? Board.Eye + ViewRotation * new Vector3(0, -.11f, .23f)
                : head.localPosition + head.localRotation * Lips;
            var forward = local ? ViewRotation : head.localRotation;
            cigarette.Puff(root.TransformPoint(origin), root.TransformDirection(forward * Vector3.forward));
        }

        void MoveProps(PropState state, float t)
        {
            bool teaHeld = state is PropState.TeaHand or PropState.TeaMouth;
            bool cigaretteHeld = state is PropState.CigaretteHand or PropState.CigaretteMouth;
            bool usingProp = state is PropState.TeaMouth or PropState.CigaretteMouth;
            teaLift = Mathf.Lerp(teaLift, teaHeld ? 1 : 0, t);
            cigaretteLift = Mathf.Lerp(cigaretteLift, cigaretteHeld ? 1 : 0, t);
            toMouth = Mathf.Lerp(toMouth, usingProp ? 1 : 0, t);

            // Blend the reach, not camera transforms. A fast turn must not sweep a prop through the eye.
            var view = local ? ViewRotation : head.localRotation;
            // Bring the grip above the chest when looking straight down.
            var offset = Vector3.Lerp(new(-.103f, -.108f, .32f), new(-.078f, -.059f, .188f),
                Mathf.InverseLerp(-50, -75, Look.y));
            var mouth = local ? Board.Eye + view * offset
                : head.localPosition + view * Lips;
            var sip = view * Quaternion.Euler(local ? -60 : -48, 0, 0);
            var glassCenter = local ? mouth : mouth - sip * new Vector3(0, .05f, -.03f);
            tea.Glass.localPosition = Vector3.Lerp(Tea.Rest, Vector3.Lerp(Hand, glassCenter, toMouth), teaLift);
            tea.Glass.localRotation = Quaternion.Slerp(Quaternion.identity, sip, teaLift * toMouth);
            tea.Tick(state == PropState.TeaMouth);

            var angle = Quaternion.Slerp(Quaternion.Euler(0, -40, 0),
                view * Quaternion.Euler(12, local ? -58 : -26, 0), toMouth);
            cigarette.Body.localPosition = Vector3.Lerp(Cigarette.Rest, Vector3.Lerp(Hand, mouth, toMouth), cigaretteLift);
            cigarette.Body.localRotation = Quaternion.Slerp(Cigarette.RestRotation, angle, cigaretteLift);
            cigarette.Glow(state == PropState.CigaretteMouth);

            var wrist = new Vector3(-.47f, .84f, -1.37f);
            var grip = Quaternion.Slerp(Quaternion.identity, view, toMouth);
            if (teaHeld) wrist = tea.Glass.localPosition + grip * new Vector3(-.081f, -.012f, 0);
            if (cigaretteHeld) wrist = cigarette.Body.localPosition + grip * new Vector3(-.071f, -.052f, .004f);
            arms[0].Move(wrist, usingProp ? 1 : t);
        }

        void MoveTea(PropState state, float t)
        {
            bool held = state is PropState.TeaHand or PropState.TeaMouth;
            bool drinking = state == PropState.TeaMouth;
            toMouth = Mathf.Lerp(toMouth, drinking ? 1 : 0, t);
            var angle = Quaternion.Slerp(Quaternion.identity,
                figure.Gaze * Quaternion.Euler(-52, 0, 0), toMouth);
            var rim = figure.Mouth - angle * new Vector3(0, .05f, -.03f);
            var offset = Vector3.Lerp(new(.058f, .008f, 0), new(.049f, .015f, -.008f), toMouth);
            var rest = new Vector3(-.41f, .84f, -1.36f);
            var target = Vector3.Lerp(Hand, rim, toMouth) - offset;
            var glass = tea.Glass;
            if (held)
            {
                if (glass.parent != figure.TeaGrip) glass.SetParent(figure.TeaGrip, true);
                figure.MoveLeft(target, t);
                glass.localPosition = Vector3.Lerp(glass.localPosition, offset, t);
                glass.localRotation = Quaternion.Slerp(glass.localRotation, angle, t);
            }
            else
            {
                if (glass.parent != root) glass.SetParent(root, true);
                glass.localPosition = Vector3.Lerp(glass.localPosition, Tea.Rest, t);
                glass.localRotation = Quaternion.Slerp(glass.localRotation, Quaternion.identity, t);
                figure.MoveLeft(rest, t);
            }
            tea.Tick(drinking);
        }

        public void Tick(Chair c)
        {
            float t = 1 - Mathf.Exp(-Time.deltaTime * 12);
            var b = Time.time < Until ? Reach : c.heldSlot >= 0 ?
                (Aim == default ? new Vector3(.32f, 1.04f, -1.21f) : Aim + new Vector3(.088f, .094f, 0)) :
                new Vector3(.47f, .84f, -1.37f);
            if (local && Time.time >= Until && c.heldSlot < 0) b.z -= .07f;
            if (figure != null)
            {
                figure.Pose(Look, t);
                figure.MoveRight(b, t);
                MoveTea(c.prop, t);
                return;
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, ViewRotation, t);
            MoveProps(c.prop, t);
            arms[1].Move(b, t);
        }

        sealed class Arm
        {
            readonly Transform upper, lower, parent;
            readonly int side;
            public readonly Transform palm;
            public Arm(Transform root, int side, int color, bool stripe)
            {
                parent = root;
                this.side = side;
                upper = Disc(root, default, .12f, .35f, color);
                lower = Disc(root, default, .11f, .35f, color);
                if (stripe) Box(upper, new(.49f * side, 0, 0), new(.04f, 1.9f, .22f), 0xf9eed2);
                palm = Root(root, "El", new(.34f * side, .9f, -1.44f));
                Ball(palm, default, new(.124f, .084f, .148f), Skin);
                Ball(palm, new(-.054f * side, .01f, .022f), new(.052f, .05f, .09f), Skin);
            }

            public void Move(Vector3 target, float t)
            {
                var shoulder = new Vector3(side * .252f, 1.265f, -1.82f);
                var wrist = Vector3.Lerp(palm.localPosition, target, t);
                var dir = wrist - shoulder;
                // Stretch equally for the far side of the board. Bend elbows down and out.
                float len = Mathf.Max(.365f, dir.magnitude * .51f);
                float height = Mathf.Sqrt(Mathf.Max(0, len * len - dir.sqrMagnitude * .25f));
                var normal = Vector3.ProjectOnPlane(new Vector3(side * .68f, -1, -.32f), dir).normalized;
                var elbow = parent.TransformPoint(shoulder + dir * .5f + normal * height);
                palm.localPosition = wrist;
                Link(upper, parent.TransformPoint(shoulder), elbow, .15f);
                Link(lower, elbow, palm.position, .114f);
            }
        }
    }
}
