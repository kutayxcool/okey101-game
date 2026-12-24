using System;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Bahis miktarı seçici: çubuğu sürükleyerek ya da kutuya yazarak. En az masa limiti, en çok tüm cüzdan.
    public sealed partial class Interface
    {
        InputField betField;
        int betEditFrame = -10;

        // Bahis kutusuna yazarken oyun tuşları (1-5, Y, T…) çalışmasın.
        public bool Typing => ChatOpen || (betField && betField.isFocused) || BookletOpen;

        // Çubuk logaritmik: küçük tutarlarda ince, büyüklerde hızlı artar.
        static int BetFromSlider(float t, int min, int max) =>
            max <= min ? min : NiceBet(Mathf.RoundToInt(min * Mathf.Pow(max / (float)min, Mathf.Clamp01(t))), min, max);

        static float SliderFromBet(int bet, int min, int max) =>
            max <= min ? 1f : Mathf.Clamp01(Mathf.Log(Mathf.Max(bet, min) / (float)min) / Mathf.Log(max / (float)min));

        // Okunaklı yuvarlama (ör. 1.237 → 1.250); uçlar tam kalır.
        static int NiceBet(int v, int min, int max)
        {
            if (v >= max) return max;
            if (v <= min) return min;
            int step = v < 100 ? 5 : v < 1000 ? 10 : v < 10000 ? 50 : v < 100000 ? 500 : 5000;
            return Mathf.Clamp((int)Math.Round(v / (double)step) * step, min, max);
        }

        void AmountPicker(Transform bar, float x, float y, float width, int min, int max,
            string title = "Bahis", string source = "cüzdan", Func<long, string> money = null)
        {
            min = Mathf.Max(1, min);
            max = Mathf.Max(min, max);
            string limitMin = money != null ? money(min) : ShortMoney(min), limitMax = money != null ? money(max) : ShortMoney(max);
            money ??= M;
            app.casinoChip = Mathf.Clamp(app.casinoChip, min, max);

            var row = Surface(bar, x, y, width, 44, "111815EE", radius: 9, rimHex: "E9C47E40", gradient: .04f);
            float sliderW = width - 150;
            var minLbl = Label(row, title, -width * .5f + 30, 0, 12, 56, HudMuted, 30, FontStyle.Bold);
            minLbl.alignment = TextAnchor.MiddleCenter;

            // Çubuk
            var sliderRoot = Rect(row, -width * .5f + 62 + sliderW * .5f, 5, sliderW, 20);
            var hit = sliderRoot.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var track = Surface(sliderRoot, 0, 0, 0, 8, "05080799", radius: 4, rimHex: "F5C47826", gradient: 0f);
            track.anchorMin = new Vector2(0, .5f); track.anchorMax = new Vector2(1, .5f); track.sizeDelta = new Vector2(0, 8);
            var fillArea = Rect(sliderRoot, 0, 0, 0, 8);
            fillArea.anchorMin = new Vector2(0, .5f); fillArea.anchorMax = new Vector2(1, .5f); fillArea.sizeDelta = new Vector2(-4, 6);
            var fill = Surface(fillArea, 0, 0, 0, 0, "1F7A45", radius: 3, rimHex: null, gradient: .2f);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.sizeDelta = Vector2.zero;
            var handleArea = Rect(sliderRoot, 0, 0, 0, 20);
            handleArea.anchorMin = new Vector2(0, .5f); handleArea.anchorMax = new Vector2(1, .5f); handleArea.sizeDelta = new Vector2(-18, 20);
            var handle = Surface(handleArea, 0, 0, 18, 0, Gold, radius: 9, rimHex: "FFF6E0AA", gradient: .24f);
            handle.sizeDelta = new Vector2(18, 0);
            var handleImg = handle.GetComponent<Image>();
            handleImg.raycastTarget = true;
            var slider = sliderRoot.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.minValue = 0; slider.maxValue = 1;
            slider.SetValueWithoutNotify(SliderFromBet(app.casinoChip, min, max));

            // Yazma kutusu
            var box = Surface(row, width * .5f - 50, 0, 92, 28, "0A0E0CF4", radius: 7, rimHex: "E9C47E66", gradient: .04f);
            box.GetComponent<Image>().raycastTarget = true;
            betField = box.gameObject.AddComponent<InputField>();
            betField.targetGraphic = box.GetComponent<Image>();
            var txt = Label(box, "", 0, 0, 14, 84, Cream, 26, FontStyle.Bold);
            betField.textComponent = txt.Plain();
            var ph = Label(box, "Yaz…", 0, 0, 12, 84, HudMuted, 26, FontStyle.Italic);
            betField.placeholder = ph;
            betField.contentType = InputField.ContentType.IntegerNumber;
            betField.characterLimit = 9;
            betField.SetTextWithoutNotify(app.casinoChip.ToString());

            var limits = Label(row, $"en az {limitMin}  ·  en çok {limitMax} ({source})", -width * .5f + 62 + sliderW * .5f, -13, 10, sliderW, HudMuted, 14);
            limits.alignment = TextAnchor.MiddleCenter;

            slider.onValueChanged.AddListener(t =>
            {
                app.casinoChip = BetFromSlider(t, min, max);
                betField.SetTextWithoutNotify(app.casinoChip.ToString());
            });
            betField.onEndEdit.AddListener(text =>
            {
                betEditFrame = Time.frameCount;
                if (!long.TryParse(text, out long typed)) typed = app.casinoChip;
                int bet = (int)Math.Max(min, Math.Min(max, typed));
                if (typed < min) Toast($"En az {money(min)}.");
                else if (typed > max) Toast($"En çok {money(max)} olabilir.");
                app.casinoChip = bet;
                betField.SetTextWithoutNotify(bet.ToString());
                slider.SetValueWithoutNotify(SliderFromBet(bet, min, max));
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            });
        }
    }
}
