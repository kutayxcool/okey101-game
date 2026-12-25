using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed partial class PlayerFigure
    {
        const int Skin = 0xd89568, Dark = 0x2e211c, Grey = 0xb2a798;
        readonly Transform root, head, right, left;
        readonly SeatedFigure figure;
        readonly Arm[] arms = new Arm[2];
        readonly Tea tea;
        readonly Cigarette cigarette;
        readonly Rosary rosary;
        float teaLift, cigaretteLift, rosaryLift, toMouth, lighterLift, lastCigActiveAt;
        static readonly Vector3 Hand = new(-.35f, 1.12f, -1.27f);
        static readonly Vector3 Lips = new(0, -.099f, .166f);
        readonly bool local;
        public Vector2 Look = new(0, -26);
        public Vector3 Aim;
        public Vector3 Reach;
        public float Until;
        public Vector3 LeftReach;
        public float LeftUntil;
        float cheerFrom, cheerUntil, sighFrom, sighUntil;
        /// <summary>Bilek güreşinde kilitli sağ kol: dirsek ve el (koltuk uzayında), eğim ve gövdenin öne yüklenmesi (derece).</summary>
        public (Vector3 elbow, Vector3 hand, float roll, float lean)? Brace;
        Vector3? leftHand; // boş duran sol elin geçici hedefi
        public Transform Grip => figure?.Grip ?? right;
        public Vector3 TileOffset => figure == null ? new(-.067f, .019f, .064f) : new(-.042f, .037f, .035f);
        public Vector3 Eye => figure?.Eye ?? Board.Eye;
        public Vector3 HeadWorld => root.TransformPoint(figure != null ? figure.HeadTop : new Vector3(0, 1.92f, -1.82f));
        public Vector3 TorsoWorld => root.TransformPoint(new Vector3(0, 1.28f, -1.78f));
        public Vector3 CigaretteWorld => cigarette.Body.position;
        public int Avatar { get; }
        readonly bool woman;
        /// <summary>Bu figür hâlâ koltuktaki kişiye uyuyor mu?</summary>
        public bool Fits(Chair c) => Avatar == c.avatar && woman == Cosmetics.Woman(c.look);
        public Transform RootObject => root;

        public PlayerFigure(Transform seat, int style, bool local, int look = 0)
        {
            this.local = local;
            Avatar = style;
            woman = Cosmetics.Woman(look);
            root = Root(seat, "Oyuncu");
            tea = new Tea(root);
            cigarette = new Cigarette(root);
            rosary = new Rosary(root);
            figure = SeatedFigure.Create(root, style, local, SeatedFigure.BodyScale, look);
            if (figure != null) return;
            style %= 4;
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

        // El sonu: kazanan arkaya yaslanıp kollarını kaldırır, kaybeden başını sallar.
        public void Cheer(float delay, float time) => (cheerFrom, cheerUntil) = (Time.time + delay, Time.time + delay + time);
        public void Sigh(float delay, float time) => (sighFrom, sighUntil) = (Time.time + delay, Time.time + delay + time);
        public void Talk(float level) => figure?.Talk(level);

        static float Mood(float from, float until) => Time.time <= from || Time.time >= until ? 0f :
            Mathf.Clamp01((Time.time - from) / .3f) * Mathf.Clamp01((until - Time.time) / .45f);

        Quaternion ViewRotation => Quaternion.Euler(-Look.y, Look.x, 0);
        Quaternion ClampedMouthGaze => Quaternion.Euler(-Mathf.Clamp(Look.y, -32f, 22f), Mathf.Clamp(Look.x, -42f, 42f), 0);

        int dressed = -1;

        // Karakterim seçimlerini figüre ve sehpadaki tesbih, paket ve dumana uygular.
        public void Dress(int look)
        {
            if (look == dressed) return;
            dressed = look;
            figure?.Dress(look);
            Cosmetics.ApplyProps(root, rosary, cigarette, look);
        }

        public void SyncProp(Chair c, Chair previous)
        {
            Dress(c.look);
            tea.Sync(c.sip);
            cigarette.Sync(c.cig, c.cigLit);
            cigarette.SetButts(c.butts);
            SyncTreat(c);
            if (previous != null)
            {
                if ((previous.sip > 0 && c.sip == 0) || (previous.prop == PropState.TeaClink && c.prop == PropState.Rest && c.sip == 0))
                    tea.PlayRefill();
                if (previous.prop != PropState.CigaretteLighting && c.prop == PropState.CigaretteLighting)
                    cigarette.PlayLighter();
                if (previous.prop != PropState.CigaretteMouth && c.prop == PropState.CigaretteMouth)
                    cigarette.PlayInhale();
                if (previous.prop != c.prop && IsCigState(c.prop))
                    lastCigActiveAt = Time.time;
            }
        }

        // Duman, sunucudan gelen Exhale/SmokeRing olaylarıyla ağızdan çıkar.
        void MouthPose(out Vector3 worldOrigin, out Vector3 worldForward)
        {
            Vector3 origin;
            Quaternion forward;
            if (local)
            {
                origin = Eye + Board.CameraLift + ViewRotation * new Vector3(0, -.10f, .24f);
                forward = ViewRotation;
            }
            else if (figure != null)
            {
                origin = figure.Mouth + figure.Gaze * new Vector3(0, -.01f, .06f);
                forward = figure.Gaze;
            }
            else
            {
                origin = head.localPosition + head.localRotation * Lips;
                forward = head.localRotation;
            }
            worldOrigin = root.TransformPoint(origin);
            worldForward = root.TransformDirection(forward * Vector3.forward);
        }

        public void Exhale(float intensity)
        {
            MouthPose(out var origin, out var forward);
            cigarette.Puff(origin, forward, intensity);
        }

        public void SmokeRing()
        {
            MouthPose(out var origin, out var forward);
            cigarette.Ring(origin, forward);
        }

        static bool IsCigState(PropState s) =>
            s is PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit or PropState.CigaretteLighting;

        static bool IsRosaryState(PropState s) =>
            s is PropState.RosaryHand or PropState.RosaryPull;

        void PositionLighter(bool lighting, float t)
        {
            lighterLift = Mathf.Lerp(lighterLift, lighting ? 1 : 0, t);
            var tipSeat = root.InverseTransformPoint(cigarette.Body.TransformPoint(cigarette.TipLocal));
            var flameTarget = tipSeat + new Vector3(.004f, -.095f, .004f);
            cigarette.Lighter.localPosition = Vector3.Lerp(Cigarette.LighterRest, flameTarget, lighterLift);
            cigarette.Lighter.localRotation = Quaternion.Slerp(Cigarette.LighterRestRotation, Quaternion.Euler(0, -15, 0), lighterLift);
        }

        void MoveProps(PropState state, float t)
        {
            bool teaHeld = state is PropState.TeaHand or PropState.TeaMouth;
            bool teaClink = state == PropState.TeaClink;
            bool cigaretteHeld = IsCigState(state);
            bool rosaryHeld = IsRosaryState(state);
            bool usingCig = state is PropState.CigaretteMouth or PropState.CigaretteLighting;
            bool usingProp = state == PropState.TeaMouth || usingCig;
            bool lighting = state == PropState.CigaretteLighting;
            teaLift = Mathf.Lerp(teaLift, teaHeld ? 1 : 0, t);
            cigaretteLift = Mathf.Lerp(cigaretteLift, cigaretteHeld ? 1 : 0, t);
            rosaryLift = Mathf.Lerp(rosaryLift, rosaryHeld ? 1 : 0, t);
            toMouth = Mathf.Lerp(toMouth, usingProp ? 1 : 0, t);

            // Blend the reach, not camera transforms. A fast turn must not sweep a prop through the eye.
            var view = local ? ViewRotation : head.localRotation;
            var offset = Vector3.Lerp(new(-.103f, -.108f, .32f), new(-.078f, -.059f, .188f),
                Mathf.InverseLerp(-50, -75, Look.y));
            var mouth = local ? Eye + Board.CameraLift + view * offset
                : head.localPosition + view * Lips;
            var sip = view * Quaternion.Euler(local ? -60 : -48, 0, 0);
            var glassCenter = local ? mouth : mouth - sip * new Vector3(0, .05f, -.03f);
            tea.Glass.localPosition = Vector3.Lerp(Tea.Rest, Vector3.Lerp(Hand, glassCenter, toMouth), teaLift);
            tea.Glass.localRotation = Quaternion.Slerp(Quaternion.identity, sip, teaLift * toMouth);
            tea.Tick(state == PropState.TeaMouth, teaClink, local);

            var cigMouth = local ? Eye + Board.CameraLift + ClampedMouthGaze * new Vector3(-.05f, -.11f, .27f) : mouth;
            var cigHand = new Vector3(-.30f, 1.15f, -1.30f);
            var rosHand = new Vector3(-.33f, 1.09f, -1.32f);

            var wrist = new Vector3(-.47f, .84f, -1.37f);
            var grip = Quaternion.Slerp(Quaternion.identity, ClampedMouthGaze, toMouth);
            if (teaHeld) wrist = tea.Glass.localPosition + grip * new Vector3(-.081f, -.012f, 0);
            else if (teaClink) wrist = Tea.Rest + new Vector3(Mathf.Cos(Time.time * 16f) * .018f, .095f, Mathf.Sin(Time.time * 16f) * .018f);
            else if (cigaretteHeld) wrist = Vector3.Lerp(cigHand, cigMouth, toMouth);
            else if (rosaryHeld) wrist = rosHand + (state == PropState.RosaryPull ? new Vector3(0, Mathf.Sin(Time.time * 14f) * .014f, 0) : default);
            arms[0].Move(wrist, usingProp ? 1 : t);

            // Anchor cigarette clearly above/between index & middle fingers so it's never hidden inside the palm.
            var fingerPinch = arms[0].palm.localPosition + new Vector3(.018f, .028f, .048f);
            var cigAngle = Quaternion.Slerp(Quaternion.Euler(-34f, 24f, 0),
                ClampedMouthGaze * Quaternion.Euler(8f, -14f, 0), toMouth);
            cigarette.Body.localPosition = Vector3.Lerp(Cigarette.Rest, fingerPinch, cigaretteLift);
            cigarette.Body.localRotation = Quaternion.Slerp(Cigarette.RestRotation, cigAngle, cigaretteLift);
            PositionLighter(lighting, t);
            cigarette.TickVisual(state);

            var rosaryGrip = arms[0].palm.localPosition + new Vector3(.015f, -.012f, .022f);
            rosary.Body.localPosition = Vector3.Lerp(Rosary.Rest, rosaryGrip, rosaryLift);
            rosary.Tick(rosaryHeld, state == PropState.RosaryPull);
        }

        void MoveSeatedProps(PropState state, float t)
        {
            bool teaHeld = state is PropState.TeaHand or PropState.TeaMouth;
            bool teaClink = state == PropState.TeaClink;
            bool drinking = state == PropState.TeaMouth;
            bool cigHeld = IsCigState(state);
            bool cigAtMouth = state is PropState.CigaretteMouth or PropState.CigaretteLighting;
            bool lighting = state == PropState.CigaretteLighting;
            bool rosaryHeld = IsRosaryState(state);

            teaLift = Mathf.Lerp(teaLift, teaHeld ? 1 : 0, t);
            cigaretteLift = Mathf.Lerp(cigaretteLift, cigHeld ? 1 : 0, t);
            rosaryLift = Mathf.Lerp(rosaryLift, rosaryHeld ? 1 : 0, t);
            toMouth = Mathf.Lerp(toMouth, (drinking || cigAtMouth) ? 1 : 0, t);

            var rest = new Vector3(-.41f, .84f, -1.36f);
            var view = local ? ViewRotation : figure.Gaze;

            // Tea: wrap fingers snugly around the ince-belli glass waist with natural inward wrist angle!
            var glass = tea.Glass;
            if (teaHeld)
            {
                var angle = Quaternion.Slerp(Quaternion.identity, figure.Gaze * Quaternion.Euler(-52, 0, 0), toMouth);
                var rim = figure.Mouth - angle * new Vector3(0, .05f, -.03f);
                var offset = Vector3.Lerp(new(.028f, .004f, .024f), new(.024f, .010f, .016f), toMouth);
                var target = Vector3.Lerp(Hand, rim, toMouth) - offset;
                if (glass.parent != figure.TeaGrip) glass.SetParent(figure.TeaGrip, true);
                figure.MoveLeft(target, t, wristRoll: 34f, wristPitch: 6f);
                glass.localPosition = Vector3.Lerp(glass.localPosition, offset, t);
                glass.localRotation = Quaternion.Slerp(glass.localRotation, angle, t);
            }
            else
            {
                if (glass.parent != root) glass.SetParent(root, true);
                glass.localPosition = Vector3.Lerp(glass.localPosition, Tea.Rest, t);
                glass.localRotation = Quaternion.Slerp(glass.localRotation, Quaternion.identity, t);
            }
            tea.Tick(drinking, teaClink, local);

            if (state != PropState.Rest) biteAt = -9;
            var treatHand = TreatHand(Time.deltaTime);
            // Solve left arm in seat space (never camera-turret rotated) so looking left/down never twists the arm backward!
            if (teaClink)
            {
                var stir = Tea.Rest + new Vector3(Mathf.Cos(Time.time * 16f) * .020f, .092f, Mathf.Sin(Time.time * 16f) * .020f);
                figure.MoveLeft(stir, Mathf.Min(1f, t * 1.8f));
            }
            else if (cigHeld)
            {
                if (cigAtMouth) lastCigActiveAt = Time.time;
                bool idleRelaxed = !cigAtMouth && Time.time - lastCigActiveAt >= 5f;
                var mouthPose = local
                    ? Eye + Board.CameraLift + ClampedMouthGaze * new Vector3(-.042f, -.155f, .265f)
                    : figure.Mouth + figure.Gaze * new Vector3(-.022f, -.035f, .025f);
                // After 5 seconds without puffing, lower the left hand with cigarette naturally to rest position.
                // While holding/smoking, turn the palm naturally toward our face (+124° holding -> +154° puffing)!
                var handPose = idleRelaxed ? new Vector3(-.41f, .86f, -1.36f) : new Vector3(-.28f, 1.15f, -1.28f);
                float cigRoll = idleRelaxed ? 36f : Mathf.Lerp(124f, 154f, toMouth);
                float cigPitch = idleRelaxed ? 0f : Mathf.Lerp(-10f, -22f, toMouth);
                figure.MoveLeft(Vector3.Lerp(handPose, mouthPose, toMouth),
                    cigAtMouth ? Mathf.Min(1f, t * 1.6f) : t * .55f, cigRoll, cigPitch);
            }
            else if (rosaryHeld)
            {
                bool pulling = state == PropState.RosaryPull;
                var rosHand = new Vector3(-.28f, 1.21f, -1.25f);
                if (pulling)
                    rosHand += new Vector3(Mathf.Sin(Time.time * 10.7f) * .010f, Mathf.Sin(Time.time * 21.4f) * .012f, 0);
                // Positive roll turns the left palm naturally inward (thumb up toward camera, NEVER backwards!).
                float roll = 48f + (pulling ? Mathf.Sin(Time.time * 21.4f) * 10f : Mathf.Sin(Time.time * 2.5f) * 3f);
                float pitch = pulling ? Mathf.Cos(Time.time * 21.4f) * 10f : 6f;
                figure.MoveLeft(rosHand, pulling ? Mathf.Min(1f, t * 1.6f) : t, roll, pitch);
            }
            else if (!teaHeld)
            {
                figure.MoveLeft(treatHand ?? leftHand ?? rest, treatHand.HasValue ? t * .8f : leftHand.HasValue ? t * .7f : t, treatHand.HasValue ? 22 : 0);
            }

            // Apply articulated finger pose for Left hand!
            var leftPose = teaHeld ? HandPose.TeaGrip
                : cigHeld ? HandPose.CigarettePinch
                : state == PropState.RosaryPull ? HandPose.RosaryPull
                : state == PropState.RosaryHand ? HandPose.RosaryHold
                : treatHand.HasValue ? HandPose.CigarettePinch
                : HandPose.Relaxed;
            figure.PoseLeftFingers(leftPose, t);

            // Anchor cigarette dead-center between the live Index & Middle finger bones!
            // With palm facing us while smoking, filter points toward palm/mouth and glowing tip points outward!
            var solvedFinger = root.InverseTransformPoint(figure.TeaGrip.position);
            var fDir = root.InverseTransformDirection(figure.LeftForearmDir).normalized;
            Vector3 fingerPinch;
            Quaternion cigAngle;
            if (figure.TryGetCigarettePinch(out var pinchW, out var backW, out var fingerW))
            {
                var pinchLocal = root.InverseTransformPoint(pinchW);
                var backLocal = root.InverseTransformDirection(backW).normalized;
                var fingerLocal = root.InverseTransformDirection(fingerW).normalized;
                var cigDir = (backLocal * .90f + fingerLocal * .43f).normalized;
                fingerPinch = pinchLocal - cigDir * .018f;
                cigAngle = Quaternion.LookRotation(cigDir, fingerLocal);
            }
            else
            {
                var thumbSide = Vector3.Cross(Vector3.up, fDir).normalized;
                fingerPinch = solvedFinger + fDir * .036f + thumbSide * .022f + Vector3.up * .006f;
                cigAngle = Quaternion.Slerp(
                    Quaternion.Euler(-52f, -38f, 0),
                    (local ? ClampedMouthGaze : figure.Gaze) * Quaternion.Euler(8f, -14f, 0), toMouth);
            }
            cigarette.Body.localPosition = Vector3.Lerp(Cigarette.Rest, fingerPinch, cigaretteLift);
            cigarette.Body.localRotation = Quaternion.Slerp(Cigarette.RestRotation, cigAngle, cigaretteLift);
            PositionLighter(lighting, t);
            cigarette.TickVisual(state);

            // Rosary draped cleanly over the front/side of the turned fingers so all beads & tassel are clearly visible!
            var rosaryAnchor = solvedFinger + fDir * .058f + new Vector3(.026f, .016f, .012f);
            rosary.Body.localPosition = Vector3.Lerp(Rosary.Rest, rosaryAnchor, rosaryLift);
            rosary.Tick(rosaryHeld, state == PropState.RosaryPull);
        }

        public void Tick(Chair c)
        {
            float t = 1 - Mathf.Exp(-Time.deltaTime * 12);
            bool lighting = c.prop == PropState.CigaretteLighting;
            bool reaching = Time.time < Until;
            var b = lighting
                ? cigarette.Lighter.localPosition + new Vector3(.045f, -.025f, -.01f)
                : reaching ? Reach : c.heldSlot >= 0 ?
                    (Aim == default ? new Vector3(.32f, 1.04f, -1.21f) : Aim + new Vector3(.088f, .094f, 0)) :
                    new Vector3(.47f, .84f, -1.37f);
            if (!lighting && !reaching && local && c.heldSlot < 0) b.z -= .07f;
            float rightBlend = reaching ? 1 - Mathf.Exp(-Time.deltaTime * 6.5f) : t;
            if (figure != null)
            {
                float cheer = Mood(cheerFrom, cheerUntil), sigh = Mood(sighFrom, sighUntil);
                figure.Feel(cheer - sigh);
                leftHand = Time.time < LeftUntil ? LeftReach : null;
                if (cheer > 0)
                {
                    float wave = Time.time * 9f;
                    if (!reaching && !lighting) b = new Vector3(.47f, 1.88f + .05f * Mathf.Sin(wave), -1.62f);
                    leftHand = new Vector3(-.47f, 1.88f + .05f * Mathf.Sin(wave + 1.4f), -1.62f);
                    if (!reaching) rightBlend = t * .7f;
                }
                var look = local ? Look : Look + new Vector2(13f * sigh * Mathf.Sin((Time.time - sighFrom) * 7.4f), 9f * cheer - 11f * sigh);
                figure.Pose(look, reaching ? rightBlend : t, reaching ? Reach : default, (local ? .4f : 1f) * (5f * sigh - 17f * cheer) + (Brace is { } held && cheer <= 0 ? held.lean : 0));
                MoveSeatedProps(c.prop, t);
                if (Brace is { } lockUp && !reaching && !lighting && cheer <= 0)
                {
                    figure.BraceRight(lockUp.elbow, lockUp.hand, lockUp.roll);
                    figure.PoseRightFingers(HandPose.Clasp, t);
                    return;
                }
                figure.MoveRight(b, rightBlend);
                figure.PoseRightFingers(c.heldSlot >= 0 || lighting ? HandPose.TileGrip : HandPose.Relaxed, t);
                return;
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, ViewRotation, t);
            MoveProps(c.prop, t);
            arms[1].Move(b, rightBlend);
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
                var wrist = SeatedFigure.ClearRackTarget(Vector3.Lerp(palm.localPosition, target, t), target, side);
                var dir = wrist - shoulder;
                // Stretch equally for the far side of the board. Bend elbows up over the rack when reaching out.
                float len = Mathf.Max(.365f, dir.magnitude * .51f);
                float height = Mathf.Sqrt(Mathf.Max(0, len * len - dir.sqrMagnitude * .25f));
                float reachOut = side > 0 ? Mathf.Clamp01(Mathf.InverseLerp(-1.28f, -0.72f, wrist.z)) : 0f;
                var hintDir = Vector3.Lerp(new Vector3(side * .68f, -1, -.32f), new Vector3(side * .65f, .55f, -.12f), reachOut);
                var normal = Vector3.ProjectOnPlane(hintDir, dir).normalized;
                var elbow = parent.TransformPoint(shoulder + dir * .5f + normal * height);
                palm.localPosition = wrist;
                Link(upper, parent.TransformPoint(shoulder), elbow, .15f);
                Link(lower, elbow, palm.position, .114f);
            }
        }
    }
}
