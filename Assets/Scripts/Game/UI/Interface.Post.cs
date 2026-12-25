using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Elinde paket varken üstte duran şerit: nereye, kaç dakika kaldı, kaç metre.
    public sealed partial class Interface
    {
        RectTransform postStrip;
        Text postLine;

        internal void PostGuide(string text)
        {
            bool on = !string.IsNullOrEmpty(text) && careerRoot && careerCard.gameObject.activeSelf;
            if (!on) { if (postStrip) postStrip.gameObject.SetActive(false); return; }
            if (!postStrip)
            {
                postStrip = Surface(careerRoot, 0, 0, 470, 44, HudGlass, radius: 12, rimHex: HudRim, gradient: .04f);
                postStrip.anchorMin = postStrip.anchorMax = postStrip.pivot = new Vector2(.5f, 1);
                postStrip.anchoredPosition = new Vector2(0, -16);
                Surface(postStrip, -226, 0, 4, 24, "E0862C", radius: 2, rimHex: null, gradient: 0f);
                postLine = Label(postStrip, "", 0, 0, 17, 440, Cream, 34, FontStyle.Bold);
            }
            postStrip.gameObject.SetActive(true);
            if (postLine.Said() == text) return;
            postLine.text = text;
            postLine.color = ColorOf(text.Contains("geç kaldın") ? "FF9E94" : Cream);
        }
    }
}
