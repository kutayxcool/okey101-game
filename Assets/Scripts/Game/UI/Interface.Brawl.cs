using Okey.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Yumruk kavgasının ekranı: iki yanda sayılar, ortada ne yapılacağı ve süresi, altta tuşlar.
    public sealed partial class Interface
    {
        RectTransform brawl, brawlFill, brawlPlate;
        Text brawlCue, brawlLeft, brawlRight;
        Image[] brawlMine, brawlHis;
        string brawlWas;

        internal void BrawlShow(string rival, int goal, bool stakes)
        {
            BrawlHide();
            brawl = Rect(careerRoot, 0, 0, 0, 0);
            Stretch(brawl);
            brawl.name = "Kavga";
            var top = Surface(brawl, 0, 0, 640, 84, "1A1420F2", radius: 16, rimHex: "C8985588", shadow: true, gradient: .12f);
            Pin(top, .5f, 1, 0, -18);
            Label(top, "Sen", -196, 18, 20, 200, "9BE3FF", 28, FontStyle.Bold);
            Fit(Label(top, rival, 196, 18, 20, 220, "E0A8FF", 28, FontStyle.Bold), 13);
            var mid = Surface(top, 0, 0, 58, 58, "7A2418FF", radius: 29, rimHex: "FFD79A99", gradient: .2f);
            Label(mid, "VS", 0, 1, 20, 56, "FFF1D6", 34, FontStyle.Bold);
            brawlMine = new Image[goal];
            brawlHis = new Image[goal];
            for (int i = 0; i < goal; i++)
            {
                brawlMine[i] = Pip(top, -196 + (i - (goal - 1) / 2f) * 32);
                brawlHis[i] = Pip(top, 196 + (i - (goal - 1) / 2f) * 32);
            }
            brawlPlate = Surface(brawl, 0, 0, 520, 78, "14101CEE", radius: 18, rimHex: "FFFFFF33", shadow: true, gradient: .1f);
            Pin(brawlPlate, .5f, .5f, 0, -168);
            brawlCue = Label(brawlPlate, "", 0, 8, 30, 496, "FFF6E0", 44, FontStyle.Bold);
            Surface(brawlPlate, 0, -27, 460, 8, "FFFFFF22", radius: 4, rimHex: null, gradient: 0);
            brawlFill = Surface(brawlPlate, -230, -27, 460, 8, "FFFFFFFF", radius: 4, rimHex: null, gradient: 0);
            brawlFill.pivot = new Vector2(0, .5f);
            brawlFill.anchoredPosition = new Vector2(-230, -27);
            // Kaçılacak yanda iri ok.
            brawlLeft = Label(brawl, "‹", -400, 0, 150, 160, "FFD23A", 200, FontStyle.Bold);
            brawlRight = Label(brawl, "›", 400, 0, 150, 160, "FFD23A", 200, FontStyle.Bold);
            foreach (var t in new[] { brawlLeft, brawlRight })
            {
                var edge = t.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(.10f, .05f, .03f, .9f);
                edge.effectDistance = new Vector2(4, -4);
                t.gameObject.SetActive(false);
            }
            var keys = Surface(brawl, 0, 0, stakes ? 960 : 860, 42, "14101CDD", radius: 12, rimHex: "FFFFFF22", gradient: .06f);
            Pin(keys, .5f, 0, 0, 24);
            Fit(Label(keys, stakes ? "A / D  Sıyrıl     Boşluk  Son anda gard     Sol / sağ tık  Vur     G  Geç     Esc  Pes et"
                : "A / D  Sıyrıl     Boşluk  Son anda gard     Sol / sağ tık  Vur     Enter  Yeni tur     Esc  Ayrıl", 0, 0, 17, (stakes ? 960 : 860) - 24, "FFE2A8", 30), 12);
            careerFade.transform.SetAsLastSibling();
            brawlWas = null;

            Image Pip(RectTransform p, float x)
            {
                Surface(p, x, -18, 24, 24, "FFFFFF1E", radius: 12, rimHex: "FFFFFF44", gradient: 0);
                var full = Surface(p, x, -18, 18, 18, "FFFFFFFF", radius: 9, rimHex: null, gradient: .2f).GetComponent<Image>();
                full.gameObject.SetActive(false);
                return full;
            }
        }

        static void Pin(RectTransform r, float x, float y, float dx, float dy)
        {
            r.anchorMin = r.anchorMax = new Vector2(x, y);
            r.pivot = new Vector2(.5f, y);
            r.anchoredPosition = new Vector2(dx, dy);
        }

        internal void BrawlScore(int mine, int his)
        {
            if (!brawl) return;
            for (int i = 0; i < brawlMine.Length; i++)
            {
                brawlMine[i].gameObject.SetActive(i < mine);
                brawlMine[i].color = ColorOf("6AD8FF");
                brawlHis[i].gameObject.SetActive(i < his);
                brawlHis[i].color = ColorOf("D06AFF");
            }
        }

        /// <summary>Ne yapılacağı. left: kalan süre 0–1; side: kaçılacak yan (-1 sol, 1 sağ).</summary>
        internal void BrawlCue(string text, string hue, float left, int side = 0)
        {
            if (!brawl) return;
            if (brawlWas != text)
            {
                brawlCue.text = Lang.T(brawlWas = text);
                brawlCue.color = ColorOf(hue);
                brawlFill.GetComponent<Image>().color = ColorOf(hue);
                brawlLeft.gameObject.SetActive(side < 0);
                brawlRight.gameObject.SetActive(side > 0);
            }
            brawlFill.gameObject.SetActive(left > 0);
            brawlFill.sizeDelta = new Vector2(Mathf.Max(8, 460 * left), 8);
            float beat = 1 + .10f * Mathf.Sin(Time.unscaledTime * 14);
            brawlLeft.transform.localScale = brawlRight.transform.localScale = new Vector3(beat, beat, 1);
        }

        internal void BrawlHide()
        {
            if (brawl) UnityEngine.Object.Destroy(brawl.gameObject);
            brawl = null;
        }
    }
}
