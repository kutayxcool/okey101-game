using System;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.HouseRoom;
using Round = Okey.Core.Career.PearlPractice;

namespace Okey.Game
{
    // Yumruk kavgasının sahnesi. Siyah İnci şehre yayılmadan önce ve şehri bıraktıktan sonra beş semtte ücretsiz antrenmandır; arada
    // CityPearl aynı sahneyi tezgâhın başında, semt için kurar. Kuralları PearlPractice.cs'tedir.
    internal sealed class CitySparring : MonoBehaviour
    {
        internal static CitySparring Current { get; private set; }
        static CareerState S => CareerMode.State;

        int index = -1, rival;
        float scan, lean, guard, clock, impact;
        bool scored, stakes;
        Action<bool, bool> done;            // kazandı mı, geçti mi
        Folk coach, partner;
        Round round;
        Transform eye, hands, left, right, leftSleeve, rightSleeve, stars, burst;
        Vector3 savedPos, coachSeat, seat;
        Quaternion savedRot, facing;
        float savedClip, savedFov, over;
        Camera cam;
        AudioSource sound;
        /// <summary>Sınama: kavganın içindeki hareket ve yumruk.</summary>
        internal (Round.Move move, int punch)? Force;
        internal Round Now => round;
        internal Folk Coach => coach;

        void Awake() => Current = this;

        void FindCoach(Vector3 position)
        {
            var here = transform.InverseTransformPoint(position);
            int found = -1;
            float best = 32 * 32;
            // Şehirde Siyah İnci varken bu adamlar tezgâhlarının başındadır.
            if (!S.PearlOn)
                for (int i = 0; i < CareerState.PearlMen.Length; i++)
                {
                    var c = CareerState.PearlMen[i];
                    float dx = c.X - here.x, dz = c.Z - here.z, d = dx * dx + dz * dz;
                    if (d < best) { best = d; found = i; }
                }
            if (index == found && coach != null && coach.Frame) return;
            if (index != found) ClearCoach();
            if (found < 0) return;
            var man = CareerState.PearlMen[found];
            coachSeat = CityBuyers.Settle(transform, man.X, man.Z);
            if (coachSeat.y < -.02f) return; // Şehir parçası henüz hazır olmayabilir.
            coach = CityPearl.Dress(transform, found);
            if (coach == null) return;
            index = found;
            coach.Frame.localPosition = coachSeat;
            coach.Frame.localRotation = Quaternion.Euler(0, man.Yaw, 0);
            var action = coach.Frame.gameObject.AddComponent<HouseInteractable>();
            action.Prompt = $"{man.Name}  ·  yumruk antrenmanı  {man.Level + 1}/5";
            action.Use = () =>
            {
                if (round != null || coach == null || !coach.Frame || HouseHud.Paused) return;
                var to = HouseMode.Eye.transform.position - coach.Frame.position;
                to.y = 0;
                Begin(coach, found, to.sqrMagnitude > .01f ? Quaternion.LookRotation(to) : coach.Frame.rotation, null);
            };
        }

        /// <summary>Kavgayı kurar. finish verilirse sonucu ona bildirir ve bir tur sürer; verilmezse antrenmandır.</summary>
        internal void Begin(Folk man, int quarter, Quaternion look, Action<bool, bool> finish)
        {
            if (round != null || man == null || !man.Frame || !HouseMode.Eye) return;
            (partner, rival, facing, done, stakes) = (man, quarter, look, finish, finish != null);
            seat = man.Frame.localPosition;
            cam = HouseMode.Eye;
            eye = cam.transform;
            savedPos = eye.localPosition;
            savedRot = eye.localRotation;
            savedClip = cam.nearClipPlane;
            savedFov = cam.fieldOfView;
            hands = Group(eye, "Yumruklar", Vector3.zero);
            left = Group(hands, "Sol", Vector3.zero);
            right = Group(hands, "Sağ", Vector3.zero);
            BrawlGear.Fist(left, -1, 0xcf925f, 0x254661);
            BrawlGear.Fist(right, 1, 0xcf925f, 0x254661);
            leftSleeve = Shapes.Ball(hands, Vector3.zero, Vector3.one, 0x254661);
            rightSleeve = Shapes.Ball(hands, Vector3.zero, Vector3.one, 0x254661);
            stars = Group(partner.Frame, "Yıldızlar", new Vector3(0, 1.9f, 0));
            burst = Group(hands, "Vuruş", new Vector3(0, -.025f, .68f), 180);
            BrawlGear.Stars(stars);
            BrawlGear.Burst(burst);
            StreetBuilder.SetLayer(stars, StreetBuilder.Outside);
            StreetBuilder.SetLayer(hands, StreetBuilder.Outside);
            cam.nearClipPlane = Mathf.Min(savedClip, .035f);
            cam.fieldOfView = 62;
            HouseHud.OpenModal(() => Quit(false), true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Bootstrap.Current.UI.BrawlShow(CareerState.PearlMen[quarter].Name, Round.Goal, stakes);
            Restart();
            Pose(0);
        }

        void Restart()
        {
            round = new Round(CareerState.PearlMen[rival].Level, Environment.TickCount);
            guard = lean = clock = impact = over = 0;
            scored = false;
            Bootstrap.Current.UI.BrawlScore(0, 0);
        }

        // Kavgadan çıkış: antrenmanda ayrılmak, semt kavgasında pes etmek ya da geçmek.
        void Quit(bool skipped)
        {
            if (round == null) return;
            bool won = skipped ? UnityEngine.Random.Range(0, 100) < S.BrawlOdds((Quarter)rival) : round.Phase == Round.Step.Finished && round.Hero == Round.Goal;
            var tell = done;
            Leave();
            tell?.Invoke(won, skipped);
        }
        /// <summary>Sınama: kavga geçilir.</summary>
        internal void Skip() => Quit(true);

        void Leave()
        {
            if (round == null) return;
            round = null;
            done = null;
            Bootstrap.Current.UI.BrawlHide();
            if (hands) Destroy(hands.gameObject);
            if (stars) Destroy(stars.gameObject);
            if (partner != null && partner.Frame)
            {
                partner.Frame.localPosition = seat;
                partner.LeftGoal = partner.RightGoal = null;
                partner.Hands = FolkHands.Swing;
                partner.Bend = partner.Mood = 0;
            }
            if (cam)
            {
                cam.nearClipPlane = savedClip;
                cam.fieldOfView = savedFov;
                eye.SetLocalPositionAndRotation(savedPos, savedRot);
            }
            if (HouseHud.Paused && HouseMode.Active) HouseHud.CloseModal();
        }

        void ClearCoach()
        {
            if (partner == coach) Leave();
            coach?.Free();
            coach = null;
            index = -1;
        }

        void OnDisable()
        {
            Leave();
            ClearCoach();
        }

        void Update()
        {
            if (!HouseMode.Eye || !HouseMode.Eye.isActiveAndEnabled || !CareerMode.Active || S == null)
            {
                Leave();
                if (coach != null) ClearCoach();
                return;
            }
            if (round == null)
            {
                if (HouseHud.Paused) return;
                var view = HouseMode.Eye.transform.position;
                if (Time.time >= scan) { FindCoach(view); scan = Time.time + .45f; }
                if (coach == null || !coach.Frame) return;
                var delta = view - coach.Frame.position;
                delta.y = 0;
                if (delta.sqrMagnitude is > .01f and < 49) coach.Frame.rotation = Quaternion.RotateTowards(coach.Frame.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 190);
                coach.Look = delta.sqrMagnitude < 25 ? view : null;
                coach.Tick(Time.deltaTime, 0);
                return;
            }
            if (cam != HouseMode.Eye || partner == null || !partner.Frame || !HouseHud.Paused) { Quit(false); return; }
            var k = Keyboard.current;
            var m = Mouse.current;
            if (Force == null && (k == null || !Application.isFocused)) return;
            bool a = false, d = false, space = false;
            int punch = 0;
            if (k != null)
            {
                (a, d, space) = (k.aKey.isPressed || k.leftArrowKey.isPressed, k.dKey.isPressed || k.rightArrowKey.isPressed, k.spaceKey.isPressed);
                if (round.Phase == Round.Step.Finished && !stakes && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Restart();
                if (stakes && round.Phase != Round.Step.Finished && k.gKey.wasPressedThisFrame) { Quit(true); return; }
            }
            if (m != null) punch = m.leftButton.wasPressedThisFrame ? -1 : m.rightButton.wasPressedThisFrame ? 1 : 0;
            var move = space ? Round.Move.Guard : a && d ? Round.Move.Both : a ? Round.Move.Left : d ? Round.Move.Right : Round.Move.Wait;
            if (Force is { } f) (move, punch) = f;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            int before = round.Hero + round.Rival;
            var was = round.Phase;
            round.Tick(dt, move, punch);
            if (was != round.Phase) Turn();
            guard = Mathf.MoveTowards(guard, move == Round.Move.Guard ? 1 : 0, 10 * dt);
            lean = Mathf.MoveTowards(lean, move == Round.Move.Left ? -1 : move == Round.Move.Right ? 1 : 0, 9 * dt);
            clock += dt;
            impact = Mathf.Max(0, impact - dt);
            if (before != round.Hero + round.Rival)
            {
                impact = .55f;
                scored = round.Hit;
                Sound(CitySounds.Smack, scored ? .9f : .7f);
                Bootstrap.Current.UI.BrawlScore(round.Hero, round.Rival);
                Bootstrap.Current.UI.Comic(scored ? words[round.Hero % words.Length] : ouch[round.Rival % ouch.Length], scored ? "FFD23A" : "FF6A4A", high: true);
            }
            Pose(dt);
            Cue();
            if (round.Phase != Round.Step.Finished || !stakes) return;
            over += dt;
            if (over > 1.5f) Quit(false);
        }

        static readonly string[] words = { "KÜT!", "PAT!", "ÇAT!", "GÜM!", "TAK!" }, ouch = { "UF!", "AY!", "OF!" };

        void Turn()
        {
            if (round.Phase == Round.Step.Swing) Sound(CitySounds.Swipe, .5f);
            if (round.Phase == Round.Step.Finished) ScreenSound.Play(round.Hero == Round.Goal ? "kazan2" : "klik", .9f);
        }

        void Sound(AudioClip clip, float gain)
        {
            if (!sound) { sound = HouseSounds.Source(transform); sound.spatialBlend = 0; }
            sound.PlayOneShot(clip, gain * KiraathanePeople.Volume);
        }

        void Cue()
        {
            var ui = Bootstrap.Current.UI;
            float left = round.Phase is Round.Step.Signal or Round.Step.Opening ? 1 - round.Progress : 0;
            switch (round.Phase)
            {
                case Round.Step.Ready: ui.BrawlCue("Hazırlan", "FFF6E0", left); break;
                case Round.Step.Signal: ui.BrawlCue(round.Side < 0 ? "D  ›  sağa kaç" : "A  ‹  sola kaç", "FFD23A", left, round.Side < 0 ? 1 : -1); break;
                case Round.Step.Opening: ui.BrawlCue(round.Perfect ? "Tam zamanında!  Vur, iki sayı" : "Şimdi vur!", "6AF2D8", left); break;
                case Round.Step.Swing: ui.BrawlCue("Şimdi vur!", "6AF2D8", 0); break;
                case Round.Step.Reset: ui.BrawlCue(round.Hit ? round.Perfect ? "Harika!  +2" : "İsabet  +1" : impact > 0 ? "Yedin!" : "Toparlan", round.Hit ? "9BE36A" : impact > 0 ? "FF8A6A" : "FFF6E0", 0); break;
                default: ui.BrawlCue(round.Hero == Round.Goal ? "Kazandın!" : "Yere serildin!", round.Hero == Round.Goal ? "9BE36A" : "FF8A6A", 0); break;
            }
        }

        void Pose(float dt)
        {
            float t = .55f - impact;
            float recoil = Mathf.Sin(Mathf.Clamp01(t / .32f) * Mathf.PI);
            float lunge = round.Phase == Round.Step.Signal ? Mathf.SmoothStep(0, 1, (round.Progress - .72f) / .28f)
                : round.Phase == Round.Step.Opening ? 1 - Mathf.SmoothStep(0, 1, round.Progress * 4)
                : !scored ? 1 - Mathf.Clamp01(t * 5) : 0;
            // Son: yenilen sersemler ve çöker, yeniliyorsan sen geriye savrulursun.
            bool ended = round.Phase == Round.Step.Finished, won = ended && round.Hero == Round.Goal;
            float fall = Mathf.SmoothStep(0, 1, over / .9f);
            var frame = partner.Frame;
            frame.rotation = facing;
            frame.localPosition = seat;
            var at = frame.position;
            var front = frame.forward;
            float down = ended && !won ? fall : 0;
            eye.SetPositionAndRotation(at + front * (1.04f + (scored ? 0 : recoil * .075f) + down * .5f) + Vector3.up * (1.55f - down * 1.05f) + frame.right * (-.19f * lean),
                Quaternion.LookRotation(-front) * Quaternion.Euler(6 - down * 48, -7 * lean, -6 * lean + (scored ? 0 : round.Side * recoil * 4) + down * 11));
            frame.position = at + front * (.11f * lunge - (scored ? .16f * recoil : 0) - (won ? .12f * fall : 0));
            partner.Hands = FolkHands.Fist;
            partner.Look = eye.position;
            partner.Mood = scored || won ? -1 : .3f;
            partner.Bend = lunge * 10 - (scored ? 9 * recoil : 0) + (won ? 26 * fall + 5 * Mathf.Sin(clock * 5) * fall : 0);
            if (won) partner.LeftGoal = partner.RightGoal = null;
            else
            {
                partner.LeftGoal = new Vector3(-.22f, 1.34f, .24f + (round.Side > 0 ? .47f * lunge : 0));
                partner.RightGoal = new Vector3(.22f, 1.34f, .24f + (round.Side < 0 ? .47f * lunge : 0));
            }
            if (won) partner.Hands = FolkHands.Chin;
            partner.Tick(dt, 0);
            float swing = round.Phase == Round.Step.Swing ? round.Progress * round.Progress :
                round.Phase == Round.Step.Reset && round.Hit ? 1 - Mathf.SmoothStep(0, 1, t / .26f) : 0;
            Arm(left, -1, round.Hand == -1 ? swing : 0);
            Arm(right, 1, round.Hand == 1 ? swing : 0);
            stars.gameObject.SetActive(scored && impact > 0 || won);
            stars.localRotation = Quaternion.Euler(0, clock * 270, 0);
            burst.gameObject.SetActive(scored && t < .16f);
            burst.localScale = Vector3.one * (.6f + t * 2);
            burst.localRotation = Quaternion.Euler(0, 180, round.Hand * 150 * t);
        }

        void Arm(Transform arm, int side, float swing)
        {
            float bob = Mathf.Sin(clock * 4 + side) * .009f;
            float block = guard * (1 - swing);
            float spread = Mathf.Min(.21f, .27f * cam.aspect);
            arm.localPosition = new Vector3(side * Mathf.Lerp(spread, .055f, swing) - side * block * .094f,
                Mathf.Lerp(-.145f + bob, -.02f, swing) + block * .11f, .38f + swing * .35f);
            arm.localRotation = Quaternion.Euler(-23 - block * 30 + swing * 17,
                -side * (13 + swing * 5), side * (21 + block * 12 - swing * 19));
            // Manşet ileri uzanırken dirseğin arkasını da omuza kadar kapat.
            var sleeve = side < 0 ? leftSleeve : rightSleeve;
            var elbow = arm.localPosition + arm.localRotation * (Vector3.back * .37f);
            var shoulder = new Vector3(side * .27f, -.32f, -.03f);
            sleeve.localPosition = (elbow + shoulder) * .5f;
            sleeve.localRotation = Quaternion.LookRotation(elbow - shoulder);
            sleeve.localScale = new Vector3(.139f, .139f, Vector3.Distance(elbow, shoulder) + .16f);
        }
    }
}
