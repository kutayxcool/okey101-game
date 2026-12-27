using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kavganın ekranı: altta kendi canın, nefesin ve aletlerin, üstte karşındakinin canı. Yüzüne gelen domates ve yumurta görüşü kapatır.
    public sealed partial class Interface
    {
        RectTransform fightHud, fightMine, fightFoe, fightBlot;
        Image fightHealth, fightBreath, fightLost, fightRival, fightRed;
        Text fightKeys;
        readonly Image[] fightCells = new Image[6];
        readonly Text[] fightShots = new Text[6];
        float fightBlind, fightHurt, fightWas, fightSince;
        static readonly string[] gearMarks = { "✊", "Sopa", "Sapan", "Domates", "Yumurta", "Terlik" };

        const float FightW = 236;

        internal void FightShow(string rival, bool practice)
        {
            FightHide();
            fightHud = Rect(careerRoot, 0, 0, 0, 0);
            Stretch(fightHud);
            fightHud.name = "Kavga";
            var red = Rect(fightHud, 0, 0, 0, 0);
            Stretch(red);
            fightRed = red.gameObject.AddComponent<Image>();
            fightRed.sprite = FightEdge();
            fightRed.raycastTarget = false;
            fightRed.color = new Color(.85f, .06f, .04f, 0);

            fightFoe = Surface(fightHud, 0, 0, 300, 38, "0A0E0CB4", radius: 10, rimHex: "FFFFFF1C", gradient: .03f);
            Pin(fightFoe, .5f, 1, 0, -80);
            Fit(Label(fightFoe, rival, 0, 7, 14, 276, Cream, 20, FontStyle.Bold), 10);
            fightRival = Bar(fightFoe, 0, -10, 276, 5, "E8543C");

            fightMine = Surface(fightHud, 0, 0, FightW, 40, "0A0E0CB4", radius: 10, rimHex: "FFFFFF1C", gradient: .03f);
            Pin(fightMine, .5f, 0, 0, 62);
            Label(fightMine, "Can", -FightW / 2 + 26, 8, 11, 40, HudMuted, 16);
            Label(fightMine, "Nefes", -FightW / 2 + 26, -9, 11, 40, HudMuted, 16);
            fightLost = Bar(fightMine, 22, 8, FightW - 66, 6, "FFE2A8");
            fightHealth = Bar(fightMine, 22, 8, FightW - 66, 6, "6BD08A", false);
            fightBreath = Bar(fightMine, 22, -9, FightW - 66, 4, "7FC4F0");

            for (int i = 0; i < fightCells.Length; i++)
            {
                var c = Surface(fightHud, 0, 0, 58, 30, "0A0E0CB4", radius: 8, rimHex: "FFFFFF1C", gradient: .03f);
                Pin(c, .5f, 0, (i - 2.5f) * 62, 26);
                fightCells[i] = c.GetComponent<Image>();
                Label(c, (i + 1).ToString(), -21, 7, 9, 14, HudMuted, 12);
                Fit(Label(c, i == 0 ? "Yumruk" : gearMarks[i], 0, 0, 11, 50, HudText, 16, FontStyle.Bold), 8);
                fightShots[i] = Label(c, "", 19, -8, 9, 18, HudAccent, 12, FontStyle.Bold);
            }
            fightKeys = Label(fightHud, practice ? "Sol tık vur, basılı tut güçlensin   ·   Sağ tık gard   ·   F tekme   ·   Uzaklaşınca biter" : "Sol tık vur, basılı tut güçlensin   ·   Sağ tık gard   ·   F tekme   ·   Tekerlek alet   ·   Kaçmak için uzaklaş", 0, 0, 12, 900, HudText, 20);
            Pin(fightKeys.rectTransform, .5f, 0, 0, 4);
            fightKeys.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            (fightBlind, fightHurt, fightWas, fightSince) = (0, 0, 1, Time.time);
            Heat(null, 0);
            careerFade.transform.SetAsLastSibling();

            Image Bar(RectTransform p, float x, float y, float w, float h, string hue, bool back = true)
            {
                if (back) Surface(p, x, y, w, h, "FFFFFF22", radius: 2, rimHex: null, gradient: 0);
                var b = Surface(p, x - w / 2, y, w, h, "FFFFFFFF", radius: 2, rimHex: null, gradient: 0);
                b.pivot = new Vector2(0, .5f);
                b.anchoredPosition = new Vector2(x - w / 2, y);
                var i = b.GetComponent<Image>();
                i.color = ColorOf(hue);
                return i;
            }
        }

        internal void FightBars(Fighter me, Fighter foe, CareerState s)
        {
            if (!fightHud) return;
            float w = FightW - 66, k = me.Health / 100f, dt = Time.deltaTime;
            fightWas = Mathf.MoveTowards(Mathf.Max(fightWas, k), k, dt * .5f);
            Wide(fightLost, w * fightWas);
            Wide(fightHealth, w * k);
            fightHealth.color = ColorOf(k < .3f ? "FF6A4A" : k < .6f ? "FFC24A" : "6BD08A");
            Wide(fightBreath, w * me.Breath / 100);
            Wide(fightRival, 276 * foe.Health / 100f);
            for (int i = 0; i < fightCells.Length; i++)
            {
                var g = (FightGear)i;
                int left = g == me.Gear && me.Shots > 0 ? me.Shots : s.GearLeft(g);
                bool have = left > 0;
                fightCells[i].gameObject.SetActive(have);
                fightCells[i].color = g == me.Gear ? ColorOf("2E7A5AE6") : ColorOf("0A0E0CB4");
                fightShots[i].text = i > 1 ? left.ToString() : "";
            }
            // Tuşlar kavganın başında görünür, öğrenince çekilir.
            var c = fightKeys.color;
            c.a = Mathf.Clamp01(s.FightCount < 4 ? 1 : 6 - (Time.time - fightSince));
            fightKeys.color = c;
            fightHurt = Mathf.MoveTowards(fightHurt, 0, dt * 1.6f);
            fightRed.color = new Color(.85f, .06f, .04f, Mathf.Clamp01(fightHurt * .75f + (k < .3f ? .18f + .08f * Mathf.Sin(Time.time * 5) : 0)));
            if (fightBlot)
            {
                fightBlind -= dt;
                if (fightBlind <= 0) { UnityEngine.Object.Destroy(fightBlot.gameObject); fightBlot = null; }
                else
                {
                    fightBlot.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(fightBlind / .8f);
                    fightBlot.anchoredPosition += Vector2.down * (dt * 26);
                }
            }

            static void Wide(Image b, float width) => b.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, width), b.rectTransform.sizeDelta.y);
        }

        internal void FightHurt(float k) => fightHurt = Mathf.Max(fightHurt, .35f + .65f * Mathf.Clamp01(k));

        /// <summary>Yüze gelen domates ya da yumurta: lekeler ekranda aşağı kayar, süre dolunca silinir.</summary>
        internal void FightBlind(bool egg, float seconds)
        {
            if (!fightHud) return;
            if (fightBlot) UnityEngine.Object.Destroy(fightBlot.gameObject);
            fightBlot = Rect(fightHud, 0, 0, 0, 0);
            fightBlot.name = "Leke";
            fightBlot.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            fightBlind = seconds;
            var dice = new System.Random();
            for (int i = 0; i < 9; i++)
            {
                float r = 150 + dice.Next(230), x = dice.Next(-520, 520), y = dice.Next(-190, 300);
                if (i == 0) (r, x, y) = (430, dice.Next(-90, 90), 60);
                Drop(x, y, r, egg ? "FFF4D8" : "D8321E");
                Drop(x - r * .12f, y + r * .10f, r * .55f, egg ? "FFB020" : "F2583A");
                Drop(x + r * .3f, y - r * .55f, r * .22f, egg ? "FFF4D8" : "D8321E");
            }
            void Drop(float x, float y, float r, string hue)
            {
                var d = Rect(fightBlot, x, y, r, r * (.8f + .4f * (float)dice.NextDouble())).gameObject.AddComponent<Image>();
                d.sprite = FightBlob();
                d.color = ColorOf(hue + "F2");
                d.raycastTarget = false;
                d.rectTransform.localEulerAngles = new Vector3(0, 0, dice.Next(360));
            }
        }

        internal void FightHide()
        {
            if (fightHud) UnityEngine.Object.Destroy(fightHud.gameObject);
            (fightHud, fightBlot) = (null, null);
        }

        static void Pin(RectTransform r, float x, float y, float dx, float dy)
        {
            r.anchorMin = r.anchorMax = new Vector2(x, y);
            r.pivot = new Vector2(.5f, y);
            r.anchoredPosition = new Vector2(dx, dy);
        }

        static Sprite fightEdge, fightBlob;

        static float Soft(float a, float b, float k) { float h = Mathf.Clamp01(.5f + .5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1 - h); }

        // Kenarlardan içeri sızan kızarıklık.
        static Sprite FightEdge()
        {
            if (fightEdge) return fightEdge;
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs(x / (n - 1f) * 2 - 1), v = Mathf.Abs(y / (n - 1f) * 2 - 1), d = Mathf.Pow(Mathf.Pow(u, 4) + Mathf.Pow(v, 4), .25f);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (d - .62f) / .5f)));
                }
            t.Apply();
            return fightEdge = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }

        // Ezilmiş bir sıçrama: yuvarlak gövde, uçları topak topak kollar, aşağı süzülen iki damla.
        static Sprite FightBlob()
        {
            if (fightBlob) return fightBlob;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x / (n - 1f) * 2 - 1, y / (n - 1f) * 2 - 1);
                    float d = p.magnitude - .50f;
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * .698f + .3f * Mathf.Sin(i * 2.7f), far = .60f + .22f * Mathf.Repeat(Mathf.Sin(i * 12.9f) * 43.7f, 1);
                        var to = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far;
                        float along = Mathf.Clamp01(Vector2.Dot(p, to) / to.sqrMagnitude), arm = (p - to * along).magnitude - Mathf.Lerp(.16f, .045f, along), tip = (p - to).magnitude - (.06f + .055f * Mathf.Repeat(i * .37f, 1));
                        d = Soft(Soft(d, arm, .10f), tip, .03f);
                    }
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(.5f - d * 40)));
                }
            t.Apply();
            return fightBlob = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }

        /// <summary>Zeliha'nın kasası: sopa, sapan ve atılacak şeyler.</summary>
        internal void GearPage()
        {
            var s = CareerMode.State;
            var p = CareerPaper(720, 540, "Zeliha'nın Kasası", CloseCareerPage);
            NoteLabel(p, "“Kavga iyi şey değil. Ama gideceksen eli boş gitme.”", 0, 158, 18, 600, NotebookInk, 30, FontStyle.Italic);
            for (int i = 1; i < StreetFight.Gears.Length; i++)
            {
                var g = (FightGear)i;
                var info = StreetFight.Gears[i];
                float y = 108 - (i - 1) * 60;
                int left = s.GearLeft(g);
                var name = Label(p, info.Name, -200, y + 9, 19, 240, NotebookInk, 26, FontStyle.Bold);
                name.alignment = TextAnchor.MiddleLeft;
                var about = Label(p, info.Info + (info.Shots > 0 ? $"  {info.Shots} atımlık." : ""), -100, y - 14, 14, 440, NotebookMuted, 20);
                about.alignment = TextAnchor.MiddleLeft;
                if (left > 0) Label(p, g == FightGear.Bat ? "sende var" : $"sende {left}", 118, y + 9, 14, 110, NotebookGreen, 20, FontStyle.Bold);
                bool full = s.GearFull(g);
                Action(p, full ? g == FightGear.Bat ? "Alındı" : "Cebin dolu" : Cash(info.Price), y, () =>
                {
                    if (!s.BuyGear(g)) { Toast("Bu kadar paran yok."); return; }
                    ScreenSound.Play("kasa", .8f);
                    careerRunner.MoneyChanged();
                    CareerMode.Save();
                    GearPage();
                }, x: 246, w: 130, bg: Pine, h: 42, fontSize: 17).interactable = !full;
            }
            Action(p, "Kapat", -212, CloseCareerPage, x: 0, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }
    }
}
