using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kopan bağlantının iki yüzü: kopan oyuncuda geri dönüş perdesi, masada kalanlarda bekleyen koltuğun şeridi.
    public sealed partial class Interface
    {
        RectTransform rejoinVeil, awayStrip;
        Text rejoinLine, awayLine;
        RectTransform rejoinBar;
        CursorLockMode rejoinLock;

        internal void ShowRejoin(Rejoin r)
        {
            HideRejoin();
            rejoinLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            rejoinVeil = Rect(canvas, 0, 0, 0, 0);
            rejoinVeil.name = "Geri dönüş";
            rejoinVeil.anchorMin = Vector2.zero;
            rejoinVeil.anchorMax = Vector2.one;
            rejoinVeil.sizeDelta = Vector2.zero;
            var dim = rejoinVeil.gameObject.AddComponent<Image>();
            dim.color = new Color(.02f, .015f, .01f, .74f);
            var c = Surface(rejoinVeil, 0, 0, 620, 290, HudGlass, radius: 18, rimHex: HudRim, shadow: true, gradient: .06f);
            Label(c, "Bağlantın koptu", 0, 88, 34, 560, Cream, 48, FontStyle.Bold);
            Label(c, "Koltuğun ve elin seni bekliyor, masaya geri dönülüyor.", 0, 42, 19, 560, Cream, 30);
            rejoinLine = Label(c, "", 0, 8, 17, 560, "E9C47E", 28, FontStyle.Bold);
            Surface(c, 0, -24, 420, 6, "FFFFFF22", radius: 3, rimHex: null, gradient: 0);
            rejoinBar = Surface(c, 0, -24, 90, 6, "E9C47E", radius: 3, rimHex: null, gradient: 0);
            Action(c, "Masadan Ayrıl", -92, () => app.Leave(), w: 260);
            rejoinVeil.gameObject.AddComponent<RejoinPulse>().Tick = () =>
            {
                if (!r || !r.On) return;
                rejoinLine.text = $"{Mathf.Max(1, r.Tries)}. deneme  ·  {r.Left} sn";
                rejoinBar.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 2.4f) * 165, -24);
            };
        }

        internal void HideRejoin()
        {
            if (!rejoinVeil) return;
            UnityEngine.Object.Destroy(rejoinVeil.gameObject);
            rejoinVeil = null;
            if (rejoinLock != CursorLockMode.Locked || app.CursorFree) return;
            Cursor.lockState = rejoinLock;
            Cursor.visible = false;
        }

        sealed class RejoinPulse : MonoBehaviour
        {
            internal System.Action Tick;
            void Update() => Tick?.Invoke();
        }

        // Masada kalanlar: kimin koltuğu kaç saniye bekliyor. Kurucu beklemeyi kesebilir.
        void AwayStrip(Snapshot v)
        {
            Chair gone = null;
            for (int s = 0; s < v.chairs.Length; s++) if (v.chairs[s].away > 0 && s != v.me) { gone = v.chairs[s]; break; }
            if (gone == null) { if (awayStrip) awayStrip.gameObject.SetActive(false); return; }
            if (!awayStrip)
            {
                awayStrip = Surface(page, 0, 0, 620, 44, HudGlass, radius: 12, rimHex: "E0862C88", gradient: .04f);
                awayStrip.anchorMin = awayStrip.anchorMax = awayStrip.pivot = new Vector2(.5f, 1);
                Surface(awayStrip, -298, 0, 4, 24, "E0862C", radius: 2, rimHex: null, gradient: 0);
                awayLine = Label(awayStrip, "", 0, 0, 16, 590, Cream, 34, FontStyle.Bold);
            }
            bool fresh = !awayStrip.gameObject.activeSelf || awayStrip.anchoredPosition.y > -1;
            awayStrip.gameObject.SetActive(true);
            // Cemal Dayı'nın sözü üstte, bildirim onun altında çıkar; şerit ikisini de örtmez.
            float down = toast.transform.parent.gameObject.activeSelf ? 188 : 136;
            awayStrip.anchoredPosition = new Vector2(0, fresh ? -down : Mathf.MoveTowards(awayStrip.anchoredPosition.y, -down, Time.unscaledDeltaTime * 260));
            string text = $"{gone.name} bağlantısını kaybetti, koltuğu {gone.away} sn bekliyor" + (app.Host ? "   ·   [J] beklemeden devam" : "");
            if (awayLine.text != text) awayLine.text = text;
            if (app.Host && !ChatOpen && Keyboard.current?.jKey.wasPressedThisFrame == true) app.link?.Send(Intent.StopWaiting);
        }
    }
}
