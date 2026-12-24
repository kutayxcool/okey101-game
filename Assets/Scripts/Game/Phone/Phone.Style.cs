using System;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kumarhanenin takım tasarımı: logo, çip renkleri, kenar deseni ve kart sırtı. Üstte canlı örnek, altta seçimler, en altta basım.
    internal sealed partial class Phone
    {
        HouseStyle sketch;

        static RawImage Art(Transform p, Texture2D tex, float x, float y, float w, float h, float turn = 0)
        {
            var r = ScreenKit.Node(p, x, y, w, h, "Örnek").gameObject.AddComponent<RawImage>();
            r.texture = tex;
            r.raycastTarget = false;
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            return r;
        }

        static string StyleNote(Venue v) => v.Branded ? $"Logon {HouseArt.BadgeNames[v.Look.badge]}, {v.Look.gifts} hatıra çip gitti" : "Kendi çipini ve kartını bastır";

        void StylePage(Venue v, Action back)
        {
            sketch = v.Look.Copy();
            sketch.Mend();
            StyleSheet(v, back, 1);
        }

        void StyleSheet(Venue v, Action back, float at)
        {
            HouseArt.Forget();
            var s = sketch;
            // Seçim yapınca sayfa olduğu yerde kalır.
            ScrollRect scroll = null;
            float Place() => scroll ? scroll.verticalNormalizedPosition : 1;
            var c = App("Çip, Kart ve Logo", "7A3A8A", back, note: v.Branded ? $"{v.Look.gifts} misafir hatıra diye çip sakladı" : "Salonun kendi takımı");
            // Canlı örnek: çuha üstünde beş çip, iki kart ve logo.
            var top = c.Card(246, ScreenKit.Hex("0F3D2C"));
            ScreenKit.Rim(top, ScreenKit.Hex("D6A64088"), 18);
            Art(top, HouseArt.BackPic(s), c.Wide / 2 - 128, 34, 92, 130, 9);
            Art(top, HouseArt.BackPic(s), c.Wide / 2 - 66, 26, 92, 130, -8);
            Art(top, HouseArt.BadgePic(s.badge, s.ink), -c.Wide / 2 + 70, 44, 104, 104);
            ScreenKit.Txt(top, v.Name.LastIndexOf(' ') is var cut && cut > 0 ? v.Name[..cut] + "\n" + v.Name[(cut + 1)..] : v.Name, -c.Wide / 2 + 186, 70, 124, 56, 19, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, HouseArt.BadgeNames[s.badge] + "\n" + HouseArt.InkNames[s.ink], -c.Wide / 2 + 186, 16, 124, 46, 15, soft, TextAnchor.MiddleLeft);
            for (int i = 0; i < 5; i++) Art(top, HouseArt.ChipPic(s, HouseArt.Tones[s.tones][i]), (i - 2) * 84, -76, 76, 76, i * 17 - 30);

            void Redo(float keep) => StyleSheet(v, back, keep);
            // Örnekli seçim ızgarası.
            void Pick(string title, string now, int n, int perRow, int on, Func<int, Transform, float, float, Graphic> draw, Action<int> set, float h = 62)
            {
                c.Title($"{title}   ·   {now}");
                float w = c.Wide / perRow;
                for (int from = 0; from < n; from += perRow)
                {
                    var row = c.Empty(h + 8, 4);
                    for (int i = from; i < Mathf.Min(n, from + perRow); i++)
                    {
                        int id = i;
                        float x = (i - from - (perRow - 1) / 2f) * w;
                        var b = ScreenKit.Btn(row, x, 0, w - 8, h, "", id == on ? ScreenKit.Hex("6A4A1C") : card, () => { set(id); Redo(Place()); }, 12, 12);
                        draw(id, b.transform, w - 8, h);
                        if (id == on) ScreenKit.Rim(b.transform, ScreenKit.Hex("FFD27A"), 14, 3);
                    }
                }
            }
            Graphic Swatch(Transform p, int rgb) { var i = ScreenKit.Plate(p, 0, 0, 34, 34, ScreenKit.Hex(rgb.ToString("X6")), 17); ScreenKit.Rim(i.transform, new Color(1, 1, 1, .35f), 17, 1.5f); i.raycastTarget = false; return i; }
            HouseStyle With(Action<HouseStyle> change) { var o = s.Copy(); change(o); return o; }

            Pick("Logo", HouseArt.BadgeNames[s.badge], HouseStyle.Badges, 6, s.badge, (i, p, _, _) => Art(p, HouseArt.BadgePic(i, s.ink == 7 ? 3 : s.ink), 0, 0, 46, 46), i => s.badge = i);
            Pick("Logonun rengi", HouseArt.InkNames[s.ink], HouseStyle.Inks, 8, s.ink, (i, p, _, _) => Swatch(p, HouseArt.Inks[i]), i => s.ink = i, 46);
            Pick("Çip renkleri", HouseArt.ToneNames[s.tones], HouseStyle.Tones, 4, s.tones, (i, p, w, _) =>
            {
                Image last = null;
                for (int k = 0; k < 5; k++) { last = ScreenKit.Plate(p, (k - 2) * (w - 14) / 5, 0, (w - 14) / 5 - 2, 30, ScreenKit.Hex(HouseArt.Tones[i][k].ToString("X6")), 6); last.raycastTarget = false; }
                return last;
            }, i => s.tones = i, 46);
            Pick("Çipin kenarı", HouseArt.EdgeNames[s.edge], HouseStyle.Edges, 6, s.edge, (i, p, _, _) => Art(p, HouseArt.ChipPic(With(o => o.edge = i), HouseArt.Tones[s.tones][0]), 0, 0, 52, 52), i => s.edge = i);
            Pick("Kart sırtı", HouseArt.BackNames[s.back], HouseStyle.Backs, 6, s.back, (i, p, _, h) => Art(p, HouseArt.BackPic(With(o => o.back = i)), 0, 0, (h - 10) * .71f, h - 10), i => s.back = i, 92);
            Pick("Kartın rengi", HouseArt.BackToneNames[s.backTone], HouseStyle.BackTones, 8, s.backTone, (i, p, _, _) => Swatch(p, HouseArt.BackTones[i]), i => s.backTone = i, 46);

            bool same = v.Branded && v.Look.Looks(s);
            ScreenKit.Btn(c.Empty(74), 0, 0, c.Wide, 62, same ? "Salonda bu takım kullanılıyor" : $"Bastır ve dağıt   {ScreenKit.Cash(v.PrintPrice)}", same ? dull : S.Money >= v.PrintPrice ? leaf : dull, () =>
            {
                if (!v.PrintStyle(s, out var why)) { Snack(why, true); return; }
                Spent();
                ScreenSound.Play("kazan1", .6f);
                Runner.Venues.Rebuilt(v);
                StylePage(v, back);
                Snack("Yeni takım bütün masalara dağıtıldı.");
            }, 21, 18);
            c.Line($"Tabelada, çuhalarda, çiplerde ve kartlarda görünür. Adı çıkan salona biraz daha çok misafir gelir. Yeniden basmak {ScreenKit.Cash(Venue.StyleReprint)}.", 62, 16, soft, TextAnchor.MiddleCenter);

            scroll = page ? page.GetComponentInChildren<ScrollRect>() : null;
            if (scroll && at < 1) { Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = at; }
        }

        /// <summary>Deneme: tasarım sayfasının üstü ve altı; istenen takımı da seçer.</summary>
        internal System.Collections.IEnumerator StyleTour(Venue v, HouseStyle want, Func<string, System.Collections.IEnumerator> shot)
        {
            S.Data.phone.model = 2;
            Toggle();
            yield return new WaitForSecondsRealtime(.8f);
            HousePage(v, VenuesApp);
            yield return new WaitForSecondsRealtime(.5f);
            foreach (var s in rig.GetComponentsInChildren<ScrollRect>()) s.verticalNormalizedPosition = 0;
            yield return new WaitForSecondsRealtime(.3f);
            yield return shot("cs_mekan");
            StylePage(v, VenuesApp);
            sketch = want.Copy();
            StyleSheet(v, VenuesApp, 1);
            yield return new WaitForSecondsRealtime(.5f);
            yield return shot("cs_ust");
            StyleSheet(v, VenuesApp, 0);
            yield return new WaitForSecondsRealtime(.5f);
            yield return shot("cs_alt");
            Close(true);
        }
    }
}
