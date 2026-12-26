using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Okey.Game
{
    // Geliştirici testi (-okeyCareerPart zar): zar masasında düğmelere gerçek fare olaylarıyla basar.
    internal static partial class CareerShots
    {
        static string PathOf(Transform t)
        {
            string s = "";
            for (int i = 0; t && i < 5; i++, t = t.parent) s = "/" + t.name + (t.GetComponent<Text>() is { } x ? $"[{x.text}]" : "") + s;
            return s;
        }

        static Button ButtonNamed(string label) => Object.FindObjectsByType<Button>()
            .FirstOrDefault(b => b.isActiveAndEnabled && b.GetComponentInChildren<Text>() is { } t && t.Said().Contains(label));

        // Denemenin kendi faresi: pencere arkadayken de çalışır, bilgisayar başındakinin faresi araya giremez.
        static Mouse hand;
        static void Hands()
        {
            if (hand != null) return;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (Keyboard.current != null) InputSystem.EnableDevice(Keyboard.current);
            var real = Mouse.current;
            hand = InputSystem.AddDevice<Mouse>("DenemeFaresi");
            if (real != null) InputSystem.DisableDevice(real);
            hand.MakeCurrent();
        }

        static void Point(Vector2 at, bool down)
        {
            Hands();
            var state = new MouseState { position = at };
            if (down) state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(hand, state);
        }

        // Düğmenin ortasına gider, basar, bırakır; tıklama düğmeye ulaştı mı?
        static IEnumerator Press(string label)
        {
            // Konuşma sürüyorsa cevaplar gelene kadar geçilir.
            for (int i = 0; i < 12 && Object.FindFirstObjectByType<TalkBox>() is { } talk && talk && !talk.Asking; i++) { talk.Next(); yield return new WaitForSecondsRealtime(.2f); }
            var b = ButtonNamed(label);
            Check(b, $"“{label}” düğmesi ekranda");
            if (!b) yield break;
            var rt = (RectTransform)b.transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            Point(at, false);
            yield return new WaitForSecondsRealtime(.15f);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
            Debug.Log($"OKEY kariyer tıklama “{label}” yer={at} imleç={Cursor.lockState} üstte={(hits.Count > 0 ? PathOf(hits[0].gameObject.transform) : "boş")} toplam={hits.Count}");
            bool fired = false;
            b.onClick.AddListener(() => fired = true);
            for (int i = 0; i < 4 && !fired && b; i++)
            {
                Point(at, false);
                yield return null;
                Point(at, true);
                yield return new WaitForSecondsRealtime(.1f);
                Point(at, false);
                yield return new WaitForSecondsRealtime(.15f);
            }
            Check(fired, $"“{label}” düğmesine basıldı");
        }

        static IEnumerator Tap(Key key)
        {
            Hands();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            yield return new WaitForSecondsRealtime(.1f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return new WaitForSecondsRealtime(.3f);
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
            Check(done(), what);
        }

        // Bahis kutusuna yazıp onaylar.
        static IEnumerator Stake(int amount)
        {
            var field = Object.FindObjectsByType<InputField>().FirstOrDefault(f => f.isActiveAndEnabled && f.contentType == InputField.ContentType.IntegerNumber);
            Check(field, "bahis kutusu ekranda");
            if (!field) yield break;
            field.text = amount.ToString();
            field.onEndEdit.Invoke(field.text);
            yield return new WaitForSecondsRealtime(.2f);
        }

        static IEnumerator DiceTable()
        {
            var app = Bootstrap.Current;
            var data = CareerMode.State.Data;
            Hands();
            int spot = Runner.Tables.ToList().FindIndex(t => t.Game == RoomRules.BuyukZar);
            bool MyTurn() => app.View?.parlor != null && app.View.parlor.turnSeat == app.View.me && ButtonNamed("Zar At");

            data.minute = 14 * 60;
            data.money = 6000;
            Runner.Sit(spot, 500);
            yield return Seated();
            yield return Until(MyTurn, 20, "sıra oyuncuda");
            yield return Shot("80_zar_sira");
            yield return Tap(Key.Escape);
            yield return Shot("81_zar_menu");
            yield return Press("Devam Et");
            yield return Press("Zar At");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Shot("82_zar_atildi");
            while (CareerMode.State.Seated)
            {
                if (MyTurn()) yield return Press("Zar At"); // beraberlikte yeniden
                yield return null;
            }
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Shot("83_zar_sonuc");
            long before = CareerMode.State.Money;
            yield return Stake(250);
            yield return Press("Bir Maç Daha");
            yield return Until(MyTurn, 20, "ikinci maçta sıra oyuncuda");
            Check(app.View.parlor.stake == 250 && CareerMode.State.Money == before - 250, $"bahis 250'ye indi, masada {app.View.parlor.stake}, cep {before} → {CareerMode.State.Money}");
            yield return Tap(Key.Escape);
            yield return Press("Masadan Kalk");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!CareerMode.AtTable, "menüden masadan kalkıldı");
            yield return Seated();

            Runner.Sit(spot, 100);
            yield return Seated();
            yield return Until(MyTurn, 20, "yeniden oturunca düğme ekranda");
            while (CareerMode.State.Seated)
            {
                if (MyTurn()) yield return Press("Zar At");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Press("Masadan Kalk");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(!CareerMode.AtTable, "sonuç çubuğundan masadan kalkıldı");
            yield return Seated();
        }

        // Kariyer dışında, ana menüden kurulan masa.
        static IEnumerator DiceRoom()
        {
            var app = Bootstrap.Current;
            var rules = app.settings.rules;
            int game = rules.Game, stake = rules.Stake;
            rules.Game = RoomRules.BuyukZar;
            rules.Stake = 500;
            app.Connect(true, "127.0.0.1", "8391");
            yield return Until(() => app.View != null && app.link, 20, "masa açıldı");
            app.link.Send(Intent.Start);
            bool MyTurn() => app.View?.parlor != null && app.View.parlor.turnSeat == app.View.me && ButtonNamed("Zar At");
            yield return Until(MyTurn, 20, "sıra oyuncuda");
            while (app.View.parlor.winners.Length == 0)
            {
                if (MyTurn()) yield return Press("Zar At");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Shot("84_oda_sonuc");
            yield return Stake(1500);
            yield return Press("Yeni Maç");
            yield return Until(MyTurn, 20, "odada ikinci maç");
            Check(app.View.parlor.stake == 1500, $"odada bahis 1.500 oldu ({app.View.parlor.stake})");
            while (app.View.parlor.winners.Length == 0)
            {
                if (MyTurn()) yield return Press("Zar At");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("85_oda_yakin");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Press("Masadan Kalk");
            yield return new WaitForSecondsRealtime(1.5f);
            Check(app.View == null, "odadan çıkıldı");
            rules.Game = game;
            rules.Stake = stake;
        }
    }
}
