using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Yürürken ekranda duran küçük kartlar: sol üstte alt alta dizilir, boyları Esc → Grafik'ten seçilir.
    public sealed partial class Interface
    {
        const float HudW = 204;
        static readonly string[] ShortDays = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };
        // Kısa gün adı sözlükten geçmez: "Per" kartlarda çift demektir.
        static string ShortDay(CareerState s) => Lang.On ? Lang.T(s.DayName)[..3] : ShortDays[s.Data.day % 7];
        RectTransform hintPill, moodPill;
        Text moodText;

        sealed class HudStack : MonoBehaviour
        {
            internal Interface Ui;
            void LateUpdate() => Ui.StackHud();
        }

        /// <summary>Yürürken Esc: devam, ayarlar, ana menü ve kısa tuş listesi.</summary>
        internal RectTransform PauseCard(Transform root, Action resume, Action settings, Action leave)
        {
            var p = Surface(root, 0, 0, 268, 256, "0C100EF2", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            p.name = "Duraklat";
            p.GetComponent<Image>().raycastTarget = true;
            Label(p, "Duraklatıldı", 0, 101, 17, 240, HudText, 26, FontStyle.Bold);
            Box(p, 0, 82, 228, 1f, "FFFFFF1E");
            Action(p, "Devam Et", 52, resume, w: 228, bg: Pine, h: 40, fontSize: 15);
            Action(p, "Ayarlar ve Grafik", 6, settings, w: 228, bg: "363D47", h: 40, accentHex: SoftGold, fontSize: 15);
            Action(p, "Ana Menüye Dön", -40, leave, w: 228, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 15);
            Box(p, 0, -72, 228, 1f, "FFFFFF1E");
            Label(p, "T Telefon     Tab Defter", 0, -87, 11, 240, HudMuted, 18);
            Label(p, "C Çanta     H Eve dön", 0, -105, 11, 240, HudMuted, 18);
            return p;
        }

        RectTransform HudCard(string name, float h)
        {
            var card = Surface(careerRoot, 0, 0, HudW, h, "0A0E0C96", radius: 10, rimHex: "FFFFFF14", gradient: .03f);
            card.name = name;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0, 1);
            card.anchoredPosition = new Vector2(12, -12);
            card.SetAsFirstSibling();
            return card;
        }

        /// <summary>Karttaki bir yazı; top kartın üst kenarından ölçülür, right sağa yaslar.</summary>
        Text HudLine(RectTransform card, float top, int size, string color, float w, bool right = false, FontStyle style = FontStyle.Normal)
        {
            float edge = HudW / 2 - 12 - w / 2;
            var t = Label(card, "", right ? edge : -edge, 0, size, w, color, size + 9, style);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(.5f, 1);
            t.rectTransform.anchoredPosition = new Vector2(right ? edge : -edge, -top);
            t.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            return t;
        }

        /// <summary>İnce doluluk çubuğu; dönen parçanın genişliği değiştirilir.</summary>
        Image HudBar(RectTransform card, float top, float x, float w)
        {
            RectTransform One(string color)
            {
                var r = Surface(card, 0, 0, w, 3, color, radius: 1, rimHex: null, gradient: 0);
                r.anchorMin = r.anchorMax = new Vector2(.5f, 1);
                r.pivot = new Vector2(0, .5f);
                r.anchoredPosition = new Vector2(x, -top);
                return r;
            }
            One("FFFFFF24");
            return One("FFFFFFFF").GetComponent<Image>();
        }

        void BuildHud()
        {
            careerRoot.gameObject.AddComponent<HudStack>().Ui = this;
            careerCard = HudCard("Durum", 80);
            careerMoney = HudLine(careerCard, 17, 18, Cream, 122, false, FontStyle.Bold);
            careerClock = HudLine(careerCard, 17, 15, HudText, 58, true, FontStyle.Bold);
            careerDay = HudLine(careerCard, 36, 11, HudMuted, 96);
            careerUnder = HudLine(careerCard, 36, 11, "8FE0B0", 96, true, FontStyle.Bold);
            careerDebt = HudLine(careerCard, 51, 11, HudText, 124);
            careerFame = HudLine(careerCard, 51, 11, HudAccent, 60, true, FontStyle.Bold);
            for (int i = 0; i < 3; i++)
            {
                float x = -HudW / 2 + 12 + i * 62;
                var pic = Rect(careerCard, x + 7, 0, 14, 14).gameObject.AddComponent<RawImage>();
                pic.texture = ScreenKit.Tex(new[] { "y_simit", "y_su", "y_bira" }[i]);
                pic.raycastTarget = false;
                pic.rectTransform.anchorMin = pic.rectTransform.anchorMax = new Vector2(.5f, 1);
                pic.rectTransform.anchoredPosition = new Vector2(x + 7, -67);
                needBars[i] = HudBar(careerCard, 67, x + 18, NeedWide);
            }
            hintPill = HudCard("Tuşlar", 22);
            var keys = HudLine(hintPill, 11, 10, HudMuted, HudW - 20);
            keys.alignment = TextAnchor.MiddleCenter;
            keys.resizeTextForBestFit = true;
            (keys.resizeTextMinSize, keys.resizeTextMaxSize) = (8, 10);
            keys.text = "T Telefon    Tab Defter    C Çanta    H Ev";
            moodPill = HudCard("Hâl", 22);
            moodText = HudLine(moodPill, 11, 11, "FFB03A", HudW - 24, false, FontStyle.Bold);
        }

        // Açık kartlar üstten aşağı sıkışık dizilir; biri kapanınca altındaki yukarı çıkar.
        void StackHud()
        {
            if (!careerCard) return;
            bool on = careerCard.gameObject.activeSelf;
            void Only(RectTransform r, bool show) { if (r && r.gameObject.activeSelf != show) r.gameObject.SetActive(show); }
            // Tuşlar ilk üç gün gösterilir, sonra Esc sayfasında durur.
            Only(hintPill, on && CareerMode.State.Data.day < 3);
            Only(moodPill, on && moodText.text.Length > 0);
            Only(tripCard, on);
            float k = GraphicsLook.HudScale, y = -12;
            foreach (var r in new[] { careerCard, townChip, hintPill, moodPill, tripCard, venueCard, houseCard })
            {
                if (!r || !r.gameObject.activeSelf) continue;
                r.localScale = new Vector3(k, k, 1);
                r.anchoredPosition = new Vector2(12, y);
                y -= r.sizeDelta.y * k + 5;
            }
        }
    }
}
