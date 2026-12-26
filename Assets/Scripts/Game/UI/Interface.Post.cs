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
                postStrip = Surface(careerRoot, 0, 0, 380, 28, "0A0E0CA8", radius: 14, rimHex: "FFFFFF14", gradient: .03f);
                postStrip.anchorMin = postStrip.anchorMax = postStrip.pivot = new Vector2(.5f, 1);
                postStrip.anchoredPosition = new Vector2(0, -12);
                postLine = Label(postStrip, "", 0, 0, 13, 356, Cream, 26, FontStyle.Bold);
                postLine.resizeTextForBestFit = true;
                (postLine.resizeTextMinSize, postLine.resizeTextMaxSize) = (9, 13);
            }
            postStrip.gameObject.SetActive(true);
            postStrip.localScale = Vector3.one * GraphicsLook.HudScale;
            if (postLine.Said() == text) return;
            postLine.text = text;
            postLine.color = ColorOf(text.Contains("geç kaldın") ? "FF9E94" : Cream);
        }
    }
}
