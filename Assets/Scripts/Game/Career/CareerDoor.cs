using System.Collections;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    /// <summary>
    /// Evin kapısı: komşu sahanlığa gelir, kapıyı çalar, açılınca konuşur. Kim ne zaman gelir, ne ister CareerState.Neighbours.cs'tedir.
    /// </summary>
    internal sealed class CareerDoor : MonoBehaviour
    {
        static readonly Vector3 Landing = new(-6.86f, 0, .93f), Inside = new(-4.86f, 1.62f, .99f);
        CareerRunner runner;
        Transform hinge, spot;
        HouseInteractable leaf;
        System.Action swing;
        System.Func<string> usual;
        Bystander guest;
        AudioSource sound;
        Light lamp;
        float knockAt;
        int knocks;
        bool talking;
        static CareerState S => CareerMode.State;
        bool Open => Mathf.Abs(Mathf.DeltaAngle(0, hinge.localEulerAngles.y)) > 40;
        internal bool Waiting => guest && !talking;

        internal void Init(CareerRunner owner, HouseLayout home)
        {
            runner = owner;
            foreach (var d in home.RoomDoors) if (d.parent.name == "Dış kapı") hinge = d;
            spot = Root(HouseMode.Root, "Kapıdaki komşu", Landing);
            sound = KiraathanePeople.Source(spot.gameObject, 15);
            sound.minDistance = 2.4f;
            // Merdiven lambası arkada kalır: kapıya gelenin yüzünü eşikten vuran yumuşak ışık aydınlatır.
            lamp = Root(HouseMode.Root, "Eşik ışığı", new(-6.02f, 1.98f, .93f)).gameObject.AddLight();
            lamp.type = LightType.Point;
            lamp.range = 2.6f;
            lamp.intensity = 1.15f;
            lamp.color = new Color(1, .84f, .64f);
            lamp.Only(1 << Apartman.Inside);
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
            leaf = hinge.GetComponent<HouseInteractable>();
            swing = leaf.Use;
            usual = leaf.DynamicPrompt;
            leaf.DynamicPrompt = () => !Waiting ? usual() : Open ? "Kapıdaki komşuya bak" : "Kapı çalıyor, aç";
            leaf.Use = () => { if (Waiting && !runner.Busy) Answer(); else if (!talking) swing(); };
        }

        /// <summary>Saat ilerledikten sonra çağrılır; komşu gelir, bekler, açılmazsa gider.</summary>
        internal void Tick(bool atHome)
        {
            // Ortak dünyada zili kurucunun günü çalar; kapıdaki komşuyu evdeki herkes görür.
            if (S.TickDoor(atHome) || atHome && S.Ringing && !guest && !talking) Come();
            lamp.enabled = guest;
            if (guest && !talking && !S.Ringing) Go();
            if (!guest || talking || knocks == 0 || Time.time < knockAt) return;
            Knock();
        }

        void Knock()
        {
            knocks--;
            knockAt = Time.time + 8 + knocks;
            if (!Open) HouseSounds.Play(sound, HouseSounds.Cue.Knock, .9f);
        }

        void Come()
        {
            var n = Neighbours.All[S.Visitor];
            var kind = S.KnockKind;
            bool carries = kind is Okey.Core.Career.Knock.Treat or Okey.Core.Career.Knock.Dues or Okey.Core.Career.Knock.Repay;
            guest = Stand(spot, n.Name, Vector3.zero, 90, n.Style, n.Outfit, carries ? 2 : 0, n.Hair);
            if (!guest) return;
            var body = guest.transform;
            if (kind == Okey.Core.Career.Knock.Treat)
            {
                // Üstü örtülü olmayan aşure kâsesi, tabağıyla.
                var dish = Root(body, "Tabak", new(0, 1.005f, .385f));
                Put(dish, "Tabak", Turned(new Vector2(0, 8), new Vector2(60, 8), new Vector2(118, 22), new Vector2(122, 18), new Vector2(66, 0), new Vector2(0, 0)), Finish(0xf4efe4, .7f));
                Put(dish, "Kâse", Turned(new Vector2(0, 14), new Vector2(38, 14), new Vector2(74, 62), new Vector2(79, 62), new Vector2(46, 6), new Vector2(0, 6)), Finish(0x3f7fa8, .75f));
                Disc(dish, new(0, .056f, 0), .145f, .006f, 0xb98a4a);
                var r = new System.Random(7);
                for (int i = 0; i < 16; i++)
                {
                    float a = (float)r.NextDouble() * 6.28f, q = Mathf.Sqrt((float)r.NextDouble()) * .058f;
                    Ball(dish, new(Mathf.Cos(a) * q, .062f, Mathf.Sin(a) * q), Vector3.one * (.010f + i % 3 * .003f), new[] { 0xc03040, 0x7a4a22, 0xf0e2b8 }[i % 3]);
                }
            }
            else if (kind == Okey.Core.Career.Knock.Dues)
            {
                var pad = Root(body, "Defter", new(.02f, 1.03f, .40f));
                pad.localRotation = Quaternion.Euler(-28, 0, 4);
                Soft(pad, Vector3.zero, new(.21f, .016f, .28f), .006f, Finish(0x1f3a5a, .4f));
                Soft(pad, new(0, .010f, 0), new(.19f, .006f, .26f), .002f, Finish(0xf2ecdc, .1f));
            }
            else if (kind == Okey.Core.Career.Knock.Repay)
            {
                var pay = Root(body, "Para", new(.10f, 1.02f, .40f));
                pay.localRotation = Quaternion.Euler(-20, 24, 0);
                for (int i = 0; i < 4; i++) Soft(pay, new(i * .004f, i * .004f, i * .003f), new(.150f, .003f, .068f), .001f, Finish(i % 2 == 0 ? 0x6fa07a : 0x7fb08a, .15f));
            }
            StreetBuilder.SetLayer(body, Apartman.Inside);
            var talk = guest.gameObject.AddComponent<HouseInteractable>();
            talk.Prompt = n.Name + " ile konuş";
            talk.Use = () => { if (Waiting && !runner.Busy) Answer(); };
            knocks = 5;
            Knock();
            runner.Ui.Toast("Kapı çalıyor.");
            Debug.Log($"OKEY kariyer kapı {n.Name}, {kind}");
        }

        void Go()
        {
            Destroy(guest.gameObject);
            guest = null;
            if (S.Place == CareerPlace.Home && knocks == 0 && !Open) runner.Ui.Toast("Kapıdaki beklemekten vazgeçti.");
        }

        void Answer() => StartCoroutine(Greet());

        IEnumerator Greet()
        {
            talking = true;
            runner.Hold(true);
            // Kapı içeri açılır: oyuncu kanadın önünden çekilip kapıya döner.
            var walker = HouseMode.Walker;
            var eye = HouseMode.Eye.transform;
            HouseHud.SetPrompt("");
            walker.enabled = false;
            Vector3 from = HouseMode.Root.InverseTransformPoint(eye.position);
            bool indoors = from.x > -6;
            var turn = eye.rotation;
            var goal = HouseMode.Root.TransformPoint(indoors ? Inside : new Vector3(from.x, 1.62f, from.z));
            var look = Quaternion.LookRotation(spot.position + Vector3.up * 1.42f - goal);
            for (float t = 0; t < 1;)
            {
                yield return null;
                t = Mathf.Min(1, t + Time.deltaTime / .38f);
                float k = Mathf.SmoothStep(0, 1, t);
                walker.TeleportView(Vector3.Lerp(HouseMode.Root.TransformPoint(from), goal, k), Quaternion.Slerp(turn, look, k).eulerAngles);
            }
            if (!Open)
            {
                swing();
                yield return new WaitForSeconds(.55f);
            }
            walker.enabled = true;
            if (!guest || !S.Ringing) { Done(false); yield break; }
            var n = Neighbours.All[S.Visitor];
            Vector3 Face() => spot.position + Vector3.up * 1.60f;
            guest.Speak(20);
            var answers = S.KnockAnswers();
            var options = new TalkOption[answers.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                int pick = i;
                var a = answers[i];
                options[i] = new TalkOption(a.Label, () => Reply(pick), i == answers.Length - 1 && i > 0 ? "6A2A22" : null, a.Cost > 0 ? Interface.Cash(a.Cost) : null, a.Cost > S.Money);
            }
            runner.Ui.Talk(n.Name, n.Flat + ", " + n.Trait.ToLower(ScreenKit.Turkish), new[] { S.KnockLine }, Face, options);

            void Reply(int pick)
            {
                int favour = S.Favour(S.Visitor), who = S.Visitor;
                bool good = S.GoodNeighbour(who);
                long money = S.Money;
                string last = S.AnswerKnock(pick);
                if (last == null) { Done(true); return; }
                if (S.Money != money) ScreenSound.Play("para", .6f);
                runner.MoneyChanged();
                runner.Sky.Apply(S.Data.minute);
                guest.Speak(6);
                int now = S.Favour(who) - favour;
                runner.Ui.Talk(n.Name, now > 0 ? $"Hatır +{now}" : now < 0 ? $"Hatır {now}" : "", new[] { last }, Face, new TalkOption("İyi günler", () =>
                {
                    Done(true);
                    if (!good && S.GoodNeighbour(who)) runner.Ui.Toast($"{n.Name} artık senin hatırını sayar: {n.Perk.ToLower(ScreenKit.Turkish)}.");
                }));
            }
        }

        void Done(bool close)
        {
            runner.Hold(false);
            StartCoroutine(Shut());

            // Kapı kapanınca komşu iner; kapı kapanamıyorsa (oyuncu önündeyse) yine de gider.
            IEnumerator Shut()
            {
                if (close && Open)
                {
                    swing();
                    yield return new WaitForSeconds(.5f);
                }
                if (guest) Destroy(guest.gameObject);
                guest = null;
                knocks = 0;
                talking = false;
            }
        }
    }
}
