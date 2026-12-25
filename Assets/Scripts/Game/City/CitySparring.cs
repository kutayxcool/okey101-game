using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.HouseRoom;
using Round = Okey.Core.Career.PearlPractice;

namespace Okey.Game
{
    // Mahallede ücretsiz refleks antrenmanı. Bir seferde yalnızca en yakın antrenör sahnede.
    internal sealed class CitySparring : MonoBehaviour
    {
        static readonly (string name, float x, float z, int style, int level)[] coaches =
        {
            ("Çakal Nuri", RichCity.Home - 5.3f, 34, 5, 0),
            ("Kısa Tayfun", RichCity.HillX - 9, RichCity.HillZ - 5.4f, 6, 1),
            ("Kantar Sabri", 82, RichCity.DepotZ - 5.6f, 3, 2),
            ("Dalga Metin", 26, RichCity.Coast - 5.2f, 1, 3),
            ("Kadife Ferit", 96, RichCity.South + 5.4f, 4, 4)
        };

        int index = -1;
        float scan, lean, guard, clock, impact;
        bool scored;
        Folk partner;
        Round round;
        Transform eye, hands, left, right, leftSleeve, rightSleeve, stars, burst;
        Vector3 savedPos, seat;
        Quaternion savedRot, facing;
        float savedClip, savedFov;
        Camera cam;
        GUIStyle label;
        string score;
        static readonly Color gold = new(1, .8f, .31f);
        static readonly Color cyan = new(.41f, .97f, .91f);

        void FindCoach(Vector3 position)
        {
            Vector3 here = transform.InverseTransformPoint(position);
            int found = -1;
            float best = 32 * 32;
            for (int i = 0; i < coaches.Length; i++)
            {
                var c = coaches[i];
                float dx = c.x - here.x, dz = c.z - here.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; found = i; }
            }
            if (index == found && partner != null && partner.Frame) return;
            if (index != found) ClearCoach();
            if (found < 0) return;
            var coach = coaches[found];
            seat = CityBuyers.Settle(transform, coach.x, coach.z);
            if (seat.y < -.02f) return; // Şehir parçası henüz hazır olmayabilir.
            partner = Folk.Create(transform, coach.style, 0, 830 + found);
            if (partner == null) return;
            index = found;
            var frame = partner.Frame;
            frame.name = coach.name;
            frame.localPosition = seat;
            var trigger = frame.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0, .95f, 0);
            trigger.size = new Vector3(.7f, 1.85f, .7f);
            var action = frame.gameObject.AddComponent<HouseInteractable>();
            action.Prompt = coach.name + "  ·  Refleks antrenmanı  " + (coach.level + 1) + "/5";
            action.Use = StartRound;
            StreetBuilder.SetLayer(frame, StreetBuilder.Outside);
        }

        void StartRound()
        {
            if (round != null || partner == null || !partner.Frame || HouseHud.Paused || !HouseMode.Eye) return;
            cam = HouseMode.Eye;
            eye = cam.transform;
            savedPos = eye.localPosition;
            savedRot = eye.localRotation;
            savedClip = cam.nearClipPlane;
            savedFov = cam.fieldOfView;
            Vector3 to = eye.position - partner.Frame.position;
            to.y = 0;
            facing = to.sqrMagnitude > .01f ? Quaternion.LookRotation(to) : partner.Frame.rotation;
            hands = Group(eye, "Antrenman", Vector3.zero);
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
            HouseHud.OpenModal(Leave);
            Restart();
            Pose(0);
        }

        void Restart()
        {
            round = new Round(coaches[index].level, System.Environment.TickCount);
            guard = lean = clock = impact = 0;
            scored = false;
            SetScore();
        }

        void SetScore() => score = "SEN    " + round.Hero + "     /     " + round.Rival +
            "    " + coaches[index].name + "      ·      İlk 5";

        void Leave()
        {
            if (round == null) return;
            round = null;
            if (hands) Destroy(hands.gameObject);
            if (stars) Destroy(stars.gameObject);
            if (partner != null && partner.Frame)
            {
                partner.Frame.localPosition = seat;
                partner.LeftGoal = partner.RightGoal = null;
                partner.Hands = FolkHands.Swing;
                partner.Bend = 0;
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
            Leave();
            partner?.Free();
            partner = null;
            index = -1;
        }

        void OnDisable() => ClearCoach();

        void Update()
        {
            if (!HouseMode.Eye || !HouseMode.Eye.isActiveAndEnabled || !CareerMode.Active)
            {
                if (partner != null) ClearCoach();
                return;
            }
            if (round == null)
            {
                if (HouseHud.Paused) return;
                Vector3 view = HouseMode.Eye.transform.position;
                if (Time.time >= scan) { FindCoach(view); scan = Time.time + .45f; }
                if (partner == null || !partner.Frame) return;
                Vector3 delta = view - partner.Frame.position;
                delta.y = 0;
                if (delta.sqrMagnitude > .01f && delta.sqrMagnitude < 49)
                    partner.Frame.rotation = Quaternion.RotateTowards(partner.Frame.rotation,
                        Quaternion.LookRotation(delta), Time.deltaTime * 190);
                partner.Look = delta.sqrMagnitude < 25 ? view : (Vector3?)null;
                partner.Tick(Time.deltaTime, 0);
                return;
            }

            if (cam != HouseMode.Eye || !partner.Frame || !HouseHud.Paused) { Leave(); return; }
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || !Application.isFocused) return;
            if (round.Phase == Round.Step.Finished && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Restart();
            bool a = k.aKey.isPressed, d = k.dKey.isPressed;
            var move = k.spaceKey.isPressed ? Round.Move.Guard : a && d ? Round.Move.Both :
                a ? Round.Move.Left : d ? Round.Move.Right : Round.Move.Wait;
            int punch = m != null && m.leftButton.wasPressedThisFrame ? -1 :
                m != null && m.rightButton.wasPressedThisFrame ? 1 : 0;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            int before = round.Hero + round.Rival;
            round.Tick(dt, move, punch);
            guard = Mathf.MoveTowards(guard, move == Round.Move.Guard ? 1 : 0, 10 * dt);
            lean = Mathf.MoveTowards(lean, move == Round.Move.Left ? -1 : move == Round.Move.Right ? 1 : 0, 9 * dt);
            clock += dt;
            impact = Mathf.Max(0, impact - dt);
            if (before != round.Hero + round.Rival)
            {
                impact = .55f;
                scored = round.Hit;
                SetScore();
            }
            Pose(dt);
        }


        void Pose(float dt)
        {
            float t = .55f - impact;
            float recoil = Mathf.Sin(Mathf.Clamp01(t / .32f) * Mathf.PI);
            float lunge = round.Phase == Round.Step.Signal ? Mathf.SmoothStep(0, 1, (round.Progress - .72f) / .28f)
                : round.Phase == Round.Step.Opening ? 1 - Mathf.SmoothStep(0, 1, round.Progress * 4)
                : !scored ? 1 - Mathf.Clamp01(t * 5) : 0;
            var frame = partner.Frame;
            frame.rotation = facing;
            frame.localPosition = seat;
            Vector3 at = frame.position;
            Vector3 front = frame.forward;
            eye.SetPositionAndRotation(at + front * (1.04f + (scored ? 0 : recoil * .075f))
                + Vector3.up * 1.55f + frame.right * (-.19f * lean),
                Quaternion.LookRotation(-front) * Quaternion.Euler(6, -7 * lean, -6 * lean + (scored ? 0 : round.Side * recoil * 4)));
            frame.position = at + front * (.11f * lunge - (scored ? .16f * recoil : 0));
            partner.Hands = FolkHands.Fist;
            partner.Look = eye.position;
            partner.Mood = scored ? -recoil : .3f;
            partner.Bend = lunge * 10 - (scored ? 9 * recoil : 0);
            partner.LeftGoal = new Vector3(-.22f, 1.34f, .24f + (round.Side > 0 ? .47f * lunge : 0));
            partner.RightGoal = new Vector3(.22f, 1.34f, .24f + (round.Side < 0 ? .47f * lunge : 0));
            partner.Tick(dt, 0);
            float swing = round.Phase == Round.Step.Swing ? round.Progress * round.Progress :
                round.Phase == Round.Step.Reset && round.Hit ? 1 - Mathf.SmoothStep(0, 1, t / .26f) : 0;
            Arm(left, -1, round.Hand == -1 ? swing : 0);
            Arm(right, 1, round.Hand == 1 ? swing : 0);
            stars.gameObject.SetActive(scored && impact > 0);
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
            Vector3 elbow = arm.localPosition + arm.localRotation * (Vector3.back * .37f);
            Vector3 shoulder = new Vector3(side * .27f, -.32f, -.03f);
            sleeve.localPosition = (elbow + shoulder) * .5f;
            sleeve.localRotation = Quaternion.LookRotation(elbow - shoulder);
            sleeve.localScale = new Vector3(.139f, .139f, Vector3.Distance(elbow, shoulder) + .16f);
        }

        void Panel(float y, float width, string text, Color ink, int size)
        {
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 600f);
            var rect = new Rect((Screen.width - width * scale) * .5f, y, width * scale, (size + 22) * scale);
            GUI.color = new Color(.035f, .07f, .12f, .92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * scale));
            label.normal.textColor = ink;
            GUI.Label(rect, text, label);
        }

        void OnGUI()
        {
            if (round == null || Event.current.type != EventType.Repaint) return;
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            Color was = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -200;
            Panel(Screen.height * .05f, 540, score, gold, 21);
            string line = round.Phase switch
            {
                Round.Step.Ready => "HAZIRLAN",
                Round.Step.Signal => round.Side < 0 ? "D   ›   SAĞA KAÇ" : "A   ‹   SOLA KAÇ",
                Round.Step.Opening => round.Perfect ? "TAM ZAMANINDA  ·  TIKLA   +2" : "ŞİMDİ TIKLA",
                Round.Step.Swing => "VUR!",
                Round.Step.Reset => round.Hit ? (round.Perfect ? "HARİKA!   +2" : "İSABET   +1")
                    : impact > 0 ? "RAKİP   +1" : "HAZIR",
                _ => round.Hero == Round.Goal ? "KAZANDIN!" : "TUR BİTTİ"
            };
            Panel(Screen.height * .70f, 500, line, round.Phase == Round.Step.Opening ? cyan : Color.white, 26);
            if (round.Phase == Round.Step.Signal || round.Phase == Round.Step.Opening)
            {
                float width = Mathf.Min(Screen.width / 960f, Screen.height / 600f) * 500;
                GUI.color = round.Phase == Round.Step.Signal ? gold : cyan;
                GUI.DrawTexture(new Rect((Screen.width - width) * .5f, Screen.height * .70f + width * .096f,
                    width * (1 - round.Progress), 5), Texture2D.whiteTexture);
            }
            Panel(Screen.height * .87f, 830, round.Phase == Round.Step.Finished ?
                "Enter   Tekrar oyna       Esc   Ayrıl" :
                "A / D   Sıyrıl       Boşluk   Son anda gard       Sol / sağ tık   Karşılık ver       Esc   Ayrıl", gold, 17);
            GUI.color = was;
            GUI.depth = depth;
        }
    }
}
