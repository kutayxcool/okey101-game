using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal enum FolkHands { Swing, Table, Tray, Work, Broom, Fold, Fist, Shove, Point, Sleeve, Chin, Up, Clap, Wide, Mic, Wand, Sax, Drum, Box }

    // Ayakta duran, yürüyen, oturan ve taşıyan insan. Kökü iki ayağının arasıdır, +Z önüdür.
    // Kemikler her karede dinlenme duruşundan yeniden hesaplanır; birikmiş sapma olmaz.
    internal sealed class Folk
    {
        internal readonly Transform Frame;
        readonly Transform model, hips, spine, head;
        readonly Dictionary<string, Transform> bones = new();
        readonly Quaternion spineRest, headRest;
        readonly Vector3 modelRest, hipsRest;
        readonly Limb leftLeg, rightLeg, leftArm, rightArm;
        readonly FaceRig face;
        readonly float size, seed;
        float phase, walk, sit, armed, lean, twist;
        Quaternion gaze = Quaternion.identity;
        Vector3 left, right;

        /// <summary>Oturuyor mu; geçiş yumuşaktır.</summary>
        internal bool Sitting;
        internal float Seated => sit;
        internal FolkHands Hands;
        internal Vector3? Look;          // dünyada baktığı nokta
        internal Transform Cup;          // yudumlanan bardak
        internal Vector3 CupHome;        // bardağın masadaki yeri (dünyada)
        internal float Sip = -1;         // yudumun başladığından beri geçen süre, -1: içmiyor
        internal bool Eating;            // bardak yerine lokma
        internal bool Talking;
        internal float Bend;             // işe eğilme, derece
        internal float Mood;             // -1 üzgün, 1 neşeli
        internal Vector3? Pegs;          // motorda ayak basamağı (kökün yerelinde, x yana açıklık): dizler depoyu sarar
        internal (Vector3 left, Vector3 right)? Steps;   // pedal ya da tahta: iki ayağın kendi yeri (kökün yerelinde)
        internal Vector3? RightGoal, LeftGoal; // elin özel yeri (kökün yerelinde): askılı tepsi, çay uzatma
        internal float Snap = 1;         // ellerin yerine gidiş hızı: kavgada dört kat
        Vector3 rightHeld, leftHeld;
        float rightHold, leftHold;
        internal float Walked => phase;
        internal Vector3 Mouth => head.position + Frame.rotation * gaze * new Vector3(0, FaceRig.MouthUp, FaceRig.MouthOut) * size;
        internal Vector3 HeadTop => head.position + Vector3.up * (FaceRig.Top * size);
        internal Transform Bone(string name) => bones.TryGetValue(name, out var t) ? t : null;

        sealed class Limb
        {
            readonly Transform frame, upper, lower, end;
            readonly Quaternion upperRest, lowerRest, endRest;
            readonly Vector3 upperAxis, lowerAxis;
            public readonly float A, B;
            public readonly Vector3 EndRest;
            public readonly int Side;

            public Limb(Transform frame, Dictionary<string, Transform> bones, string side, string a, string b, string c)
            {
                this.frame = frame;
                Side = side == "Left" ? -1 : 1;
                upper = bones[side + a];
                lower = bones[side + b];
                end = bones[side + c];
                var back = Quaternion.Inverse(frame.rotation);
                upperRest = back * upper.rotation;
                lowerRest = back * lower.rotation;
                endRest = back * end.rotation;
                upperAxis = back * (lower.position - upper.position);
                lowerAxis = back * (end.position - lower.position);
                A = upperAxis.magnitude;
                B = lowerAxis.magnitude;
                EndRest = frame.InverseTransformPoint(end.position);
            }

            public Vector3 Root => frame.InverseTransformPoint(upper.position);

            /// <summary>Uzvu hedefe uzatır; ucun yönü verilirse o yönde (ayak), verilmezse önkolun devamında durur.</summary>
            public void Reach(Vector3 target, Vector3 hint, Quaternion? flat = null, float roll = 0)
            {
                var root = Root;
                var joint = TwoBoneIK.Solve(root, target, hint, A, B, out var tip);
                upper.rotation = frame.rotation * Quaternion.FromToRotation(upperAxis, joint - root) * upperRest;
                lower.rotation = frame.rotation * Quaternion.FromToRotation(lowerAxis, tip - joint) * lowerRest;
                var along = (tip - joint).normalized;
                end.rotation = frame.rotation * (flat ?? Quaternion.AngleAxis(roll, along) * Quaternion.FromToRotation(lowerAxis, tip - joint)) * endRest;
            }
        }

        internal static Folk Create(Transform parent, int style, int look, int seed)
        {
            return Create(parent, RoomArt.Person(style, look), look, seed);
        }

        internal static Folk Create(Transform parent, GameObject prefab, int look, int seed, float scale = 1)
        {
            if (!prefab) return null;
            var frame = Root(parent, "Kişi");
            return new Folk(frame, Object.Instantiate(prefab, frame, false).transform, look, seed, scale);
        }

        Folk(Transform frame, Transform body, int look, int seedling, float scale)
        {
            Frame = frame;
            model = body;
            model.localScale *= scale;
            foreach (var a in model.GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            hips = bones["Hips"];
            spine = bones["Spine"];
            head = bones["Head"];
            face = FaceRig.Attach(model);
            var forward = Vector3.ProjectOnPlane(bones["LeftToes"].position - bones["LeftFoot"].position, frame.up);
            model.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward, frame.forward, frame.up), frame.up) * model.rotation;
            // Kalça tam kökün üstünde dursun.
            var off = frame.InverseTransformPoint(hips.position);
            model.localPosition -= new Vector3(off.x, 0, off.z);
            modelRest = model.localPosition;
            hipsRest = frame.InverseTransformPoint(hips.position);
            size = Vector3.Distance(head.position, hips.position) / .65f;
            seed = seedling * 1.37f % 50;
            var back = Quaternion.Inverse(frame.rotation);
            spineRest = back * spine.rotation;
            headRest = back * head.rotation;
            leftLeg = new Limb(frame, bones, "Left", "UpperLeg", "LowerLeg", "Foot");
            rightLeg = new Limb(frame, bones, "Right", "UpperLeg", "LowerLeg", "Foot");
            leftArm = new Limb(frame, bones, "Left", "UpperArm", "LowerArm", "Hand");
            rightArm = new Limb(frame, bones, "Right", "UpperArm", "LowerArm", "Hand");
            Cosmetics.Apply(model, bones, look);
            Curl();
            left = new(-.24f, .9f, .1f);
            right = new(.24f, .9f, .1f);
            // Oturunca dizler ayağın üstünde kalsın: uyluğun öne düşen boyu ayağın yerini verir.
            float drop = .47f + .089f * size - leftLeg.EndRest.y - leftLeg.B;
            footOut = -.05f + Mathf.Sqrt(Mathf.Max(.01f, leftLeg.A * leftLeg.A - drop * drop));
        }

        // Parmakların dinlenme duruşu ve kıvrılma ekseni saklanır; Grip her duruşa göre kıvırır.
        void Curl()
        {
            foreach (var side in new[] { "Left", "Right" })
            {
                int from = side == "Left" ? 0 : 8;
                if (!bones.TryGetValue(side + "Index1", out var i1) || !bones.TryGetValue(side + "Pinky1", out var p1) || !bones.TryGetValue(side + "Middle1", out var m1) || !bones.TryGetValue(side + "Middle2", out var m2)) continue;
                if (!SeatedFigure.ComputeHandBasis(bones[side + "Hand"].position, i1.position, p1.position, m1.position, m2.position, out _, out _, out _, out var axis)) continue;
                foreach (var finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                    foreach (var part in new[] { "1", "2" })
                    {
                        if (bones.TryGetValue(side + finger + part, out var b))
                        {
                            fingers[from] = b;
                            fingerRest[from] = b.localRotation;
                            fingerAxis[from] = b.parent.InverseTransformDirection(axis).normalized;
                        }
                        from++;
                    }
            }
            Fingers(0, 24, 24);
            Fingers(8, 24, 24);
        }

        readonly Transform[] fingers = new Transform[16];
        readonly Quaternion[] fingerRest = new Quaternion[16];
        readonly Vector3[] fingerAxis = new Vector3[16];
        readonly float[] bent = { -99, -99, -99, -99 }; // sol işaret, sol ötekiler, sağ işaret, sağ ötekiler
        float footOut;

        void Fingers(int from, float index, float rest)
        {
            int k = from / 4;
            if (Mathf.Abs(bent[k] - index) < .3f && Mathf.Abs(bent[k + 1] - rest) < .3f) return;
            bent[k] = index;
            bent[k + 1] = rest;
            for (int i = 0; i < 8; i++)
                if (fingers[from + i]) fingers[from + i].localRotation = Quaternion.AngleAxis((i < 2 ? index : rest) * (i % 2 == 0 ? 1 : .9f), fingerAxis[from + i]) * fingerRest[from + i];
        }

        // Duruşun el biçimi: yumruk, sap tutuş, düz avuç, işaret parmağı. Derece olarak kıvrım.
        void Shape(float ease)
        {
            var (l, r) = Hands switch
            {
                FolkHands.Table => (12f, 12f),
                FolkHands.Tray => (10f, 10f),
                FolkHands.Work => (42f, 42f),
                FolkHands.Broom => (74f, 74f),
                FolkHands.Fold => (34f, 34f),
                FolkHands.Fist => (46f, 84f),
                FolkHands.Shove => (8f, 8f),
                FolkHands.Point => (30f, 80f),
                FolkHands.Sleeve => (20f, 46f),
                FolkHands.Chin => (14f, 56f),
                FolkHands.Up => (6f, 6f),
                FolkHands.Clap => (5f, 5f),
                FolkHands.Wide => (12f, 12f),
                FolkHands.Mic => (18f, 70f),
                FolkHands.Wand => (14f, 64f),
                FolkHands.Sax => (38f, 38f),
                FolkHands.Drum => (70f, 70f),
                FolkHands.Box => (92f, 92f),
                _ => (30f, 30f)
            };
            float li = l, ri = Hands == FolkHands.Point ? 3 : r;
            if (RightGoal.HasValue && Hands != FolkHands.Box) r = ri = 62;
            if (LeftGoal.HasValue && Hands != FolkHands.Box) l = li = 40;
            if (Sip is > .3f and < 3.3f) r = ri = 54;
            Fingers(0, Mathf.Lerp(bent[0], li, ease), Mathf.Lerp(bent[1], l, ease));
            Fingers(8, Mathf.Lerp(bent[2], ri, ease), Mathf.Lerp(bent[3], r, ease));
        }

        /// <summary>Eli bu sınıfın yönetmediği gövdelerde (krupiye) parmakları hafif kıvırır.</summary>
        internal static void Relax(IReadOnlyDictionary<string, Transform> bones, float angle)
        {
            foreach (var side in new[] { "Left", "Right" })
            {
                if (!bones.TryGetValue(side + "Hand", out var hand) || !bones.TryGetValue(side + "Index1", out var i1) || !bones.TryGetValue(side + "Pinky1", out var p1) ||
                    !bones.TryGetValue(side + "Middle1", out var m1) || !bones.TryGetValue(side + "Middle2", out var m2)) continue;
                if (!SeatedFigure.ComputeHandBasis(hand.position, i1.position, p1.position, m1.position, m2.position, out _, out _, out _, out var axis)) continue;
                foreach (var finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                    foreach (var part in new[] { "1", "2" })
                        if (bones.TryGetValue(side + finger + part, out var b)) b.rotation = Quaternion.AngleAxis(angle, axis) * b.rotation;
            }
        }

        internal void Dress(int look) => Cosmetics.Apply(model, bones, look);

        GameObject gown;
        /// <summary>Gece elbisesi: parlak kumaş üst ve yere inen etek. Oturunca etek toplanır.</summary>
        internal void Evening(int rgb)
        {
            var cloth = PlaceKit.Finish(rgb, .62f, .18f);
            SalonDress.Top(model, cloth);
            var skirt = PlaceKit.Put(Frame, "Etek", SalonDress.Skirt, cloth);
            skirt.localScale = new Vector3(1, SalonDress.Waist * size, 1);
            skirt.SetParent(hips, true);
            gown = skirt.gameObject;
        }

        /// <summary>Duruşu yerleştirir. speed: kökün o anki hızı (m/sn).</summary>
        internal void Tick(float dt, float speed)
        {
            face?.Tick();
            face?.Feel(Mood);
            face?.Talk(Talking ? Mathf.Abs(Mathf.Sin(Time.time * 7.3f + seed)) * (.35f + .5f * Mathf.PerlinNoise(Time.time * 2.1f, seed)) : 0);
            float cycle = Mathf.Lerp(.95f, 1.75f, Mathf.InverseLerp(.4f, 2.4f, speed)) * size;
            phase = (phase + speed * dt / cycle) % 1;
            walk = Mathf.MoveTowards(walk, speed > .08f ? Mathf.Clamp01(speed / .7f) : 0, dt * 5);
            sit = Mathf.MoveTowards(sit, Sitting ? 1 : 0, dt / .75f);
            if (gown && gown.activeSelf != sit < .25f) gown.SetActive(sit < .25f);
            float s = Mathf.SmoothStep(0, 1, sit), time = Time.time + seed, wave = phase * 2 * Mathf.PI;

            // Gövde: adımda alçalıp yükselir, ayakta ağırlık bir bacaktan ötekine geçer.
            float idle = (1 - walk) * (1 - s), shift = (Mathf.PerlinNoise(time * .16f, seed) - .5f) * 2;
            var stand = hipsRest + new Vector3(walk * .018f * Mathf.Sin(wave) + idle * .022f * shift, -walk * (.040f + .012f * Mathf.Cos(2 * wave)) - idle * .008f, 0);
            var seat = new Vector3(0, .47f + .089f * size, -.05f);
            var at = Vector3.Lerp(stand, seat, s);
            if (s > 0 && s < 1) at.z -= .06f * Mathf.Sin(s * Mathf.PI);
            model.localPosition = modelRest + at - hipsRest;

            lean = Mathf.Lerp(lean, Bend + walk * (1.5f + speed * 1.6f) + s * 7, 1 - Mathf.Exp(-dt * 6));
            twist = Mathf.Lerp(twist, Hands == FolkHands.Broom ? 14 * Mathf.Sin(time * 3.1f) : 0, 1 - Mathf.Exp(-dt * 6));
            float breath = Mathf.Sin(time * 1.7f);
            spine.rotation = Frame.rotation * Quaternion.Euler(lean + .8f * breath, twist + walk * 6 * Mathf.Sin(wave), idle * 2 * shift - walk * 1.6f * Mathf.Sin(wave)) * spineRest;

            Leg(leftLeg, 0, cycle, s, shift, idle);
            Leg(rightLeg, .5f, cycle, s, shift, idle);
            Gaze(dt);
            Arms(dt, wave, s, time);
        }

        void Leg(Limb leg, float offset, float cycle, float s, float shift, float idle)
        {
            float p = (phase + offset) % 1, half = cycle * .30f, z, lift = 0, pitch;
            if (p < .6f)
            {
                float u = p / .6f;
                z = Mathf.Lerp(half, -half, u);
                pitch = u < .14f ? Mathf.Lerp(-14, 0, u / .14f) : u > .66f ? Mathf.SmoothStep(0, 34, (u - .66f) / .34f) : 0;
            }
            else
            {
                float u = (p - .6f) / .4f, e = Mathf.SmoothStep(0, 1, u);
                z = Mathf.Lerp(-half, half, e);
                lift = .075f * Mathf.Sin(u * Mathf.PI);
                pitch = Mathf.Lerp(34, -14, e);
            }
            pitch *= walk;
            float ankle = leg.EndRest.y, x = leg.Side * .092f * size;
            var foot = new Vector3(x, ankle + (lift + Mathf.Max(0, Mathf.Sin(pitch * Mathf.Deg2Rad)) * .12f * size) * walk, z * walk + (1 - walk) * leg.Side * .03f);
            var rest = new Vector3(leg.Side * .13f, ankle, footOut);
            var target = Vector3.Lerp(foot, rest, s);
            if (Steps is { } steps)
            {
                leg.Reach((leg.Side < 0 ? steps.left : steps.right) + Vector3.up * ankle, new Vector3(leg.Side * .10f, .12f, 1), Quaternion.Euler(6, leg.Side * 5, 0));
                return;
            }
            if (Pegs is { } peg)
            {
                leg.Reach(new Vector3(leg.Side * peg.x, peg.y + ankle, peg.z), new Vector3(leg.Side * .42f, .25f, 1), Quaternion.Euler(8, leg.Side * 9, 0));
                return;
            }
            leg.Reach(target, new Vector3(leg.Side * (.06f + .10f * s), 0, 1), Quaternion.Euler(pitch * (1 - s), leg.Side * 7, 0));
        }

        void Gaze(float dt)
        {
            var aim = Quaternion.Euler(4, 0, 0);
            if (Look is { } point)
            {
                var d = Frame.InverseTransformPoint(point) - Frame.InverseTransformPoint(head.position + Vector3.up * .08f);
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                aim = Quaternion.Euler(Mathf.Clamp(pitch, -30, 46), Mathf.Clamp(yaw, -68, 68), 0);
            }
            var ahead = (Quaternion.Inverse(gaze) * aim).eulerAngles;
            face?.Glance(new Vector2(Mathf.DeltaAngle(0, ahead.y), -Mathf.DeltaAngle(0, ahead.x)));
            gaze = Quaternion.Slerp(gaze, aim, 1 - Mathf.Exp(-dt * 4.5f));
            head.rotation = Frame.rotation * gaze * headRest;
        }

        // Ellerin hedefleri kökün yerelindedir. Oturanlarda masanın kenarı yaklaşık z = .30'dadır.
        void Arms(float dt, float wave, float s, float time)
        {
            Vector3 l, r, hintL = new(-.55f, -.7f, -.75f), hintR = new(.55f, -.7f, -.75f);
            float rollL = 0, rollR = 0;
            switch (Hands)
            {
                case FolkHands.Table:
                    l = new(-.20f + .012f * Mathf.Sin(time * .7f), .80f, .36f);
                    r = new(.21f, .80f, .35f + .012f * Mathf.Sin(time * .9f));
                    break;
                case FolkHands.Tray:
                {
                    float bob = .008f * Mathf.Sin(wave * 2) * walk;
                    l = TrayAt + new Vector3(-.135f, -.035f + bob, -.05f);
                    r = TrayAt + new Vector3(.135f, -.035f + bob, -.05f);
                    rollL = -75;
                    rollR = 75;
                    break;
                }
                case FolkHands.Work:
                    l = new(-.15f + .03f * Mathf.Sin(time * 2.7f), 1.04f + .02f * Mathf.Sin(time * 3.9f), .40f + .03f * Mathf.Sin(time * 2.1f));
                    r = new(.13f + .05f * Mathf.Sin(time * 3.3f), 1.05f + .03f * Mathf.Sin(time * 4.7f), .41f + .05f * Mathf.Sin(time * 2.9f + 1));
                    break;
                case FolkHands.Broom:
                {
                    float sway = Mathf.Sin(time * 3.1f);
                    l = new(-.02f + .10f * sway, .92f, .34f);
                    r = new(.10f + .02f * sway, 1.10f, .28f);
                    break;
                }
                case FolkHands.Fold:
                    l = new(-.10f, .84f, -.21f);
                    r = new(.10f, .83f, -.22f);
                    hintL = new(-1, -.1f, -.2f);
                    hintR = new(1, -.1f, -.2f);
                    break;
                case FolkHands.Fist:
                    l = new(-.30f, .72f, .06f);
                    r = new(.27f, 1.30f + .10f * Mathf.Sin(time * 11), .28f + .05f * Mathf.Sin(time * 11 + .7f));
                    hintR = new(1, -.6f, -.1f);
                    break;
                case FolkHands.Shove:
                    l = new(-.14f, 1.10f, .42f + .10f * Mathf.Sin(time * 8));
                    r = new(.14f, 1.12f, .42f + .10f * Mathf.Sin(time * 8 + 2.4f));
                    break;
                case FolkHands.Sleeve:                        // sağ el sol manşetin içine gider: hilecinin ele veren hareketi
                    l = new(-.10f, .84f, .34f);
                    r = new(-.03f + .035f * Mathf.Sin(time * 5.1f), .885f + .012f * Mathf.Sin(time * 6.7f), .335f);
                    break;
                case FolkHands.Chin:                          // düşünürken el çenede
                    l = new(-.16f, .80f, .33f);
                    r = new(.06f, Mathf.Lerp(1.27f, 1.12f, s) + .008f * Mathf.Sin(time * 1.9f), .25f);
                    hintR = new(.5f, -1, .2f);
                    break;
                case FolkHands.Up:
                    l = new(-.34f, 1.60f + .02f * Mathf.Sin(time * 6), .12f);
                    r = new(.34f, 1.60f + .02f * Mathf.Sin(time * 6 + 1), .12f);
                    hintL = new(-1, -.4f, -.1f);
                    hintR = new(1, -.4f, -.1f);
                    break;
                case FolkHands.Clap:
                {
                    float gap = .035f + .11f * Mathf.Abs(Mathf.Sin(time * 8.4f)), y = Mathf.Lerp(1.06f, .95f, s);
                    l = new(-gap, y, .39f);
                    r = new(gap, y + .02f, .39f);
                    rollL = -80;
                    rollR = 80;
                    break;
                }
                case FolkHands.Wide:                          // dansçının açılıp kapanan kolları
                    l = new(-.62f - .10f * Mathf.Sin(Time.time * 2.1f), 1.18f + .30f * Mathf.Sin(Time.time * 2.1f), .10f);
                    r = new(.62f + .10f * Mathf.Sin(Time.time * 2.1f), 1.18f - .30f * Mathf.Sin(Time.time * 2.1f), .10f);
                    hintL = new(-.3f, -1, -.4f);
                    hintR = new(.3f, -1, -.4f);
                    break;
                case FolkHands.Mic:
                    l = new(-.38f - .10f * Mathf.Sin(time * .9f), .98f + .16f * Mathf.Sin(time * 1.3f), .28f);
                    r = new(.07f, 1.21f, .27f);
                    hintR = new(.8f, -1, -.1f);
                    break;
                case FolkHands.Wand:                          // sihirbazın havada çizdiği yaylar
                    l = new(-.40f, 1.08f + .16f * Mathf.Sin(time * 1.7f), .30f);
                    r = new(.34f + .16f * Mathf.Sin(time * 2.3f), 1.26f + .18f * Mathf.Sin(time * 1.7f + 1), .34f);
                    hintL = new(-1, -.6f, 0);
                    hintR = new(1, -.6f, 0);
                    break;
                case FolkHands.Sax:
                    l = new(-.02f, 1.10f + .008f * Mathf.Sin(time * 8), .38f);
                    r = new(.12f, .87f + .008f * Mathf.Sin(time * 7), .38f);
                    hintR = new(.9f, -.8f, -.2f);
                    break;
                case FolkHands.Drum:                          // bageti sırayla iner
                    l = new(-.20f, .92f + .10f * Mathf.Abs(Mathf.Sin(time * 4.4f)), .44f);
                    r = new(.30f, 1.02f + .13f * Mathf.Abs(Mathf.Sin(time * 8.8f + .6f)), .42f);
                    break;
                case FolkHands.Box:                           // gard: dirsekler aşağıda, yumruklar yüzün önünde
                    l = new(-.16f, 1.34f, .32f);
                    r = new(.17f, 1.30f, .27f);
                    hintL = new(-.45f, -1, -.15f);
                    hintR = new(.45f, -1, -.15f);
                    break;
                case FolkHands.Point:
                    l = new(-.30f, .72f, .06f);
                    r = new(.20f + .04f * Mathf.Sin(time * 2.2f), 1.04f + .05f * Mathf.Sin(time * 3.1f), .40f);
                    break;
                default:
                    l = left;
                    r = right;
                    break;
            }
            armed = Mathf.MoveTowards(armed, Hands == FolkHands.Swing ? 0 : 1, dt * 3.4f);
            float ease = 1 - Mathf.Exp(-dt * 11);
            Shape(ease);
            left = Vector3.Lerp(left, l, ease);
            right = Vector3.Lerp(right, r, ease);
            float k = Mathf.SmoothStep(0, 1, armed), sw = Mathf.Sin(wave) * walk * .21f;
            var goalL = Vector3.Lerp(Hang(leftArm, sw), left, k);
            var goalR = Vector3.Lerp(Hang(rightArm, -sw), right, k);
            if (s > 0 && Hands == FolkHands.Swing)
            {
                goalL = Vector3.Lerp(goalL, new(-.14f, .63f, .24f), s);
                goalR = Vector3.Lerp(goalR, new(.14f, .63f, .24f), s);
            }
            if (Snap != 1) { ease = 1 - Mathf.Exp(-dt * 11 * Snap); dt *= Snap; }
            Own(ref goalR, RightGoal, ref rightHeld, ref rightHold, ease, dt);
            Own(ref goalL, LeftGoal, ref leftHeld, ref leftHold, ease, dt);
            if (Sip >= 0) Sipping(ref goalR, dt);
            leftArm.Reach(goalL, Vector3.Lerp(new(-.25f, 0, -1), hintL, k), null, rollL * k);
            rightArm.Reach(goalR, Vector3.Lerp(new(.25f, 0, -1), hintR, k), null, rollR * k);
        }

        static void Own(ref Vector3 goal, Vector3? special, ref Vector3 held, ref float hold, float ease, float dt)
        {
            if (special is { } to) held = hold < .01f ? to : Vector3.Lerp(held, to, ease);
            hold = Mathf.MoveTowards(hold, special.HasValue ? 1 : 0, dt * 3);
            goal = Vector3.Lerp(goal, held, Mathf.SmoothStep(0, 1, hold));
        }

        /// <summary>Avucun içi, dünyada. side: -1 sol, 1 sağ.</summary>
        internal Vector3 Grip(int side)
        {
            string s = side < 0 ? "Left" : "Right";
            var hand = bones[s + "Hand"].position;
            return bones.TryGetValue(s + "Middle1", out var m) ? Vector3.Lerp(hand, m.position, .9f) : hand;
        }

        /// <summary>İki elle taşınan tepsinin yeri, kökün yerelinde.</summary>
        internal Vector3 TrayAt => new(0, 1.02f, .42f);

        Vector3 Hang(Limb arm, float swing)
        {
            var shoulder = arm.Root;
            return shoulder + new Vector3(arm.Side * .055f, -(arm.A + arm.B) * .955f + Mathf.Abs(swing) * .10f, swing + .03f);
        }

        internal const float SipTime = 3.6f;

        // Yudum: sağ el bardağı kavrar, ağza götürür, yerine bırakır. Yemekte lokma aynı yolu izler.
        void Sipping(ref Vector3 goal, float dt)
        {
            Sip += dt;
            static float Ramp(float x, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
            float hold = Ramp(Sip, 0, .6f) * (1 - Ramp(Sip, 3.0f, 3.6f)), lift = Ramp(Sip, .7f, 1.5f) * (1 - Ramp(Sip, 2.2f, 2.95f));
            var home = Frame.InverseTransformPoint(CupHome);
            var mouth = Frame.InverseTransformPoint(Mouth);
            var tilt = Quaternion.Slerp(Quaternion.identity, gaze * Quaternion.Euler(-48, 0, 0), lift);
            var cup = Vector3.Lerp(home, mouth - tilt * new Vector3(0, .076f, -.026f), lift);
            if (Cup)
            {
                Cup.position = Frame.TransformPoint(cup);
                Cup.rotation = Frame.rotation * tilt;
            }
            var grip = Eating ? Vector3.Lerp(home + new Vector3(0, .05f, -.03f), mouth + new Vector3(.03f, -.05f, .05f), lift) : cup + new Vector3(.055f, .045f, -.045f);
            goal = Vector3.Lerp(goal, grip, hold);
            if (Sip < SipTime) return;
            Sip = -1;
            if (Cup) { Cup.position = CupHome; Cup.rotation = Frame.rotation; }
        }

        internal void Free() { if (Frame) Object.Destroy(Frame.gameObject); }

        // ---------- İşçi kıyafeti ----------

        // Kıyafet gövdeye göre biçilir: modelin gövde noktalarından açı ve yüksekliğe göre bir kalıp çıkarılır.
        const int Turns = 36, Rows = 24;
        const float Low = .42f, High = 1.52f;
        static readonly Dictionary<string, float[]> patterns = new();
        readonly List<GameObject> uniform = new();

        float[] Pattern()
        {
            string key = model.name;
            if (patterns.TryGetValue(key, out var fit)) return fit;
            fit = new float[Turns * Rows];
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                var weights = mesh.boneWeights;
                var points = mesh.vertices;
                var sockets = skin.bones;
                var bind = mesh.bindposes;
                for (int i = 0; i < points.Length && i < weights.Length; i++)
                {
                    var bone = sockets[weights[i].boneIndex0];
                    // Kollar ve yana sarkan parmaklar kalıba girmez.
                    if (!bone || !(bone.name is "Hips" or "Chest" || bone.name.Contains("Spine") || bone.name.Contains("UpperLeg"))) continue;
                    // Kalıp ilk kez, model dinlenme duruşundayken çıkarılır.
                    var p = Frame.InverseTransformPoint(bone.localToWorldMatrix.MultiplyPoint3x4(bind[weights[i].boneIndex0].MultiplyPoint3x4(points[i])));
                    int row = Mathf.FloorToInt((p.y - Low) / (High - Low) * Rows);
                    if ((uint)row >= Rows) continue;
                    int turn = Mathf.FloorToInt((Mathf.Atan2(p.x, p.z) / (2 * Mathf.PI) + 1) * Turns) % Turns;
                    float r = new Vector2(p.x, p.z).magnitude;
                    fit[row * Turns + turn] = Mathf.Max(fit[row * Turns + turn], r);
                }
            }
            // Boş kalan yerler komşularıyla dolar, sonra yumuşatılır.
            for (int pass = 0; pass < 40; pass++)
            {
                var next = (float[])fit.Clone();
                bool gap = false;
                for (int r = 0; r < Rows; r++)
                    for (int t = 0; t < Turns; t++)
                    {
                        if (fit[r * Turns + t] > 0) continue;
                        float sum = 0;
                        int n = 0;
                        void Add(int rr, int tt) { if (rr < 0 || rr >= Rows) return; float f = fit[rr * Turns + (tt + Turns) % Turns]; if (f > 0) { sum += f; n++; } }
                        Add(r, t - 1); Add(r, t + 1); Add(r - 1, t); Add(r + 1, t);
                        if (n > 0) next[r * Turns + t] = sum / n; else gap = true;
                    }
                fit = next;
                if (!gap) break;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var next = new float[fit.Length];
                for (int r = 0; r < Rows; r++)
                    for (int t = 0; t < Turns; t++)
                    {
                        float me = fit[r * Turns + t];
                        float mean = (fit[r * Turns + (t + 1) % Turns] + fit[r * Turns + (t + Turns - 1) % Turns] + fit[Mathf.Max(0, r - 1) * Turns + t] + fit[Mathf.Min(Rows - 1, r + 1) * Turns + t]) / 4;
                        next[r * Turns + t] = Mathf.Max(me, (me + mean) / 2);
                    }
                fit = next;
            }
            return patterns[key] = fit;
        }

        static float Radius(float[] fit, float degrees, float y)
        {
            float t = (degrees / 360 + 1) * Turns - .5f, r = Mathf.Clamp((y - Low) / (High - Low) * Rows - .5f, 0, Rows - 1.001f);
            int t0 = Mathf.FloorToInt(t), r0 = (int)r;
            float ft = t - t0, fr = r - r0;
            float At(int rr, int tt) => fit[rr * Turns + (tt % Turns + Turns) % Turns];
            return Mathf.Lerp(Mathf.Lerp(At(r0, t0), At(r0, t0 + 1), ft), Mathf.Lerp(At(r0 + 1, t0), At(r0 + 1, t0 + 1), ft), fr);
        }

        // Gövdeyi saran parça: her yükseklikte half(y) açısına kadar, out kadar dışarıda. from: açıklığın başladığı açı (yelek).
        void Cloth(string bone, string name, float[] fit, float y0, float y1, System.Func<float, float> half, System.Func<float, float> flare, Material m, float from = 0)
        {
            const int N = 30, K = 16;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int side = 0; side < (from > 0 ? 2 : 1); side++)
            {
                int start = v.Count;
                for (int face = 0; face < 2; face++)
                    for (int j = 0; j <= K; j++)
                        for (int i = 0; i <= N; i++)
                        {
                            float y = Mathf.Lerp(y0, y1, (float)j / K), h = half(y);
                            float a = from > 0 ? (side == 0 ? 1 : -1) * Mathf.Lerp(from, h, (float)i / N) : Mathf.Lerp(-h, h, (float)i / N);
                            float r = Radius(fit, a, y) + .016f + flare(y);
                            v.Add(new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, y, Mathf.Cos(a * Mathf.Deg2Rad) * r));
                            uv.Add(new(a / 57 * .2f / .5f, y / .5f));
                        }
                int row = N + 1, back = row * (K + 1);
                bool flip = from > 0 && side == 1;
                for (int j = 0; j < K; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int a = start + j * row + i, b = a + 1, c = a + row, d = c + 1;
                        if (flip) (a, b, c, d) = (b, a, d, c);
                        tri.AddRange(new[] { a, b, c, b, d, c, back + a, back + c, back + b, back + b, back + c, back + d });
                    }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Wear(bone, PlaceKit.Put(Frame, name, mesh, m));
        }

        void Wear(string bone, Transform piece)
        {
            piece.SetParent(bones[bone], true);
            uniform.Add(piece.gameObject);
        }

        readonly Dictionary<Renderer, Material[]> plain = new();

        /// <summary>İşçi kıyafeti: 0 önlük, 1 dükkânın renginde ceket, 2 uzun önlük, 3 papyonlu ceket. Model dinlenme duruşundayken (Tick'ten önce) çağrılır.</summary>
        internal void Uniform(int style, Material cloth, Material trim)
        {
            foreach (var u in uniform) if (u) { u.transform.SetParent(null); Object.Destroy(u); }
            uniform.Clear();
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (plain.TryGetValue(r, out var own)) r.sharedMaterials = own; else plain[r] = r.sharedMaterials;
            Rest();
            var fit = Pattern();
            float waist = hipsRest.y + .10f, chest = hipsRest.y + .40f * size;
            if (style is 0 or 2)
            {
                float hem = style == 2 ? .40f : .62f;
                Cloth("Hips", "Önlük eteği", fit, hem, waist, y => 84, y => .010f + .10f * Mathf.Pow(Mathf.InverseLerp(waist, .4f, y), 1.1f), cloth);
                Cloth("Spine", "Önlük göğsü", fit, waist - .03f, chest, y => Mathf.Lerp(78, 34, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(waist, waist + .16f, y))), y => .010f, cloth);
                Belt(fit, waist, trim, .020f);
                // Boyun askısı.
                var strap = new List<Vector3>();
                foreach (var (a, y) in new[] { (34f, chest - .02f), (40f, chest + .07f), (70f, chest + .13f) }) strap.Add(On(fit, a, y, .022f));
                strap.Add(new(.07f, chest + .16f, -.07f));
                strap.Add(new(-.07f, chest + .16f, -.07f));
                foreach (var (a, y) in new[] { (-70f, chest + .13f), (-40f, chest + .07f), (-34f, chest - .02f) }) strap.Add(On(fit, a, y, .022f));
                Wear("Spine", PlaceKit.Put(Frame, "Askı", PlaceKit.Tube(PlaceKit.Smooth(5, strap.ToArray()), .008f, 6), trim));
                Wear("Hips", PlaceKit.Put(Frame, "Cep", PlaceKit.Tube(PlaceKit.Smooth(4, On(fit, -30, waist - .12f, .035f), On(fit, 0, waist - .115f, .035f), On(fit, 30, waist - .12f, .035f)), .005f, 5), trim));
                return;
            }
            // Kendi ceketi dükkânın kumaşına boyanır; göğsüne isimlik, papyonluda yakasına papyon takılır.
            SalonDress.Top(model, cloth);
            float badge = hipsRest.y + .30f * size;
            var tag = PlaceKit.Put(Frame, "İsimlik", PlaceKit.Rounded(new(.062f, .024f, .008f), .004f), trim, On(fit, -27, badge, .006f));
            tag.localRotation = Quaternion.Euler(-8, -27, 0);
            Wear("Spine", tag);
            if (style != 3) return;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var m in r.sharedMaterials) if (m && m.name.Contains("_Tie")) return; // kravatlıya papyon takılmaz
            var knot = On(fit, 0, hipsRest.y + .405f * size, .014f);
            var dark = PlaceKit.Finish(0x1a1418, .5f);
            foreach (int s in new[] { -1, 1 })
            {
                var wing = PlaceKit.Put(Frame, "Papyon", PlaceKit.Rounded(new(.062f, .044f, .020f), .009f), dark, knot + new Vector3(s * .036f, 0, 0));
                wing.localEulerAngles = new(0, s * 14, s * 9);
                Wear("Spine", wing);
            }
            Wear("Spine", PlaceKit.Put(Frame, "Papyon", PlaceKit.Rounded(new(.022f, .028f, .026f), .008f), dark, knot));
        }

        static Vector3 On(float[] fit, float degrees, float y, float off)
        {
            float r = Radius(fit, degrees, y) + off, a = degrees * Mathf.Deg2Rad;
            return new(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }

        void Belt(float[] fit, float y, Material m, float off)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < 36; i++) path.Add(On(fit, i * 10, y, off));
            Wear("Hips", PlaceKit.Put(Frame, "Kuşak", PlaceKit.Tube(path, .011f, 6, true), m));
        }

        // Kıyafet biçilirken model dinlenme duruşunda olmalıdır.
        void Rest()
        {
            model.localPosition = modelRest;
            spine.rotation = Frame.rotation * spineRest;
            head.rotation = Frame.rotation * headRest;
        }
    }
}
