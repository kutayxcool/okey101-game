using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Tokluk, su ve sarhoşluk göstergesi; çanta; çay ocağı ve barın tezgâhı.
    public sealed partial class Interface
    {
        internal static readonly string[] DishArt =
        {
            "y_simit", "y_tost", "y_corba", "y_lahmacun", "y_doner", "y_pide", "y_adana", "y_kahvalti", "y_su", "y_ayran", "y_gazoz", "y_soda", "y_kahve", "y_bira", "y_altili",
            "y_sigara", "y_iskembe", "y_enerji", "y_baklava", "y_kurabiye", "y_ilac", "y_cay",
            "y_nane", "y_zencefil", "y_kuruyemis", "y_gullokum", "y_fistiklokum", "y_akide", "y_demirhindi", "y_pogaca", "y_aycoregi", "y_ekmek", "y_tursusuyu", "y_tursu", "y_midye", "y_balikekmek", "y_dondurma"
        };
        readonly (RectTransform fill, Image color, Text name)[] needBars = new (RectTransform, Image, Text)[3];
        const float NeedWide = 72;

        void BuildNeeds(float y)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = -81 + i * 83;
                var t = Label(careerCard, new[] { "Tokluk", "Su", "Ayık" }[i], x, y + 9, 11, NeedWide, HudMuted, 16);
                t.alignment = TextAnchor.MiddleLeft;
                var rail = Surface(careerCard, x, y - 5, NeedWide, 7, "FFFFFF22", radius: 3, rimHex: null, gradient: 0);
                var fill = Surface(rail, 0, 0, NeedWide, 7, "FFFFFF", radius: 3, rimHex: null, gradient: 0);
                fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0, .5f);
                fill.anchoredPosition = Vector2.zero;
                needBars[i] = (fill, fill.GetComponent<Image>(), t);
            }
        }

        void ShowNeeds()
        {
            var s = CareerMode.State;
            if (!needBars[0].fill) return;
            void Bar(int i, float value, string tone)
            {
                needBars[i].fill.sizeDelta = new Vector2(Mathf.Max(3, NeedWide * Mathf.Clamp01(value / 100)), 7);
                needBars[i].color.color = ColorOf(tone);
            }
            string Tone(float v, string full) => v < CareerState.DireNeed ? "FF5A4A" : v < CareerState.LowNeed ? "FFB03A" : full;
            Bar(0, s.Food, Tone(s.Food, "E8B45A"));
            Bar(1, s.Thirst, Tone(s.Thirst, "5AB8F0"));
            int stage = s.DrunkStage;
            Bar(2, s.Drunk, new[] { "7CD08A", "E8D25A", "FFA03A", "FF6A3A", "FF3A4A" }[stage]);
            string mood = stage == 0 && s.Hungover ? "akşamdan kalma" : CareerState.DrunkNames[stage];
            needBars[2].name.text = char.ToUpper(mood[0], Turkish) + mood.Substring(1);
        }

        RawImage DishPic(Transform p, int dish, float x, float y, float size)
        {
            var pic = Rect(p, x, y, size, size).gameObject.AddComponent<RawImage>();
            pic.texture = ScreenKit.Tex(DishArt[dish]);
            pic.raycastTarget = false;
            return pic;
        }

        // ---------- Çanta ----------

        internal void ToggleBag()
        {
            if (bagOpen) { CloseCareerPage(); return; }
            if (!HouseHud.Paused) BagPage();
        }
        bool bagOpen;

        internal void BagPage(string note = null)
        {
            var s = CareerMode.State;
            var list = new List<int>();
            for (int i = 0; i < Dishes.All.Length; i++) if (s.BagCount(i) > 0) list.Add(i);
            if (s.Smokes > 0) list.Add(Dishes.Cigarettes);
            int rows = Mathf.Max(1, (list.Count + 3) / 4);
            float high = 260 + rows * 136;
            var p = CareerPaper(760, high, "Çantan", CloseCareerPage);
            bagOpen = true;
            float y = high / 2 - 112;
            CareerLine(p, note ?? $"Tokluk %{s.Food:0}  ·  su %{s.Thirst:0}  ·  {CareerState.DrunkNames[s.DrunkStage]}" + (s.Hungover ? ", akşamdan kalma" : ""), y, 20, 640, note != null ? NotebookGreen : NotebookDeep, FontStyle.Bold);
            y -= 82;
            if (list.Count == 0) CareerLine(p, "Çantan boş. Telefondaki Kapıda uygulamasından sipariş verebilirsin.", y, 20, 620, NotebookMuted);
            for (int i = 0; i < list.Count; i++)
            {
                int dish = list[i];
                float x = 14 + (i % 4 - 1.5f) * 160, at = y - i / 4 * 136;
                var cell = Surface(p, x, at, 150, 126, "F3E7CBFF", radius: 12, rimHex: "8A6A4488", gradient: .03f);
                DishPic(cell, dish, 0, 20, 74);
                int count = dish == Dishes.Cigarettes ? s.Smokes : s.BagCount(dish);
                var chip = Surface(cell, 56, 46, 34, 24, NotebookRed, radius: 12, rimHex: null, gradient: .1f);
                Label(chip, count.ToString(), 0, 1, 14, 34, Cream, 22, FontStyle.Bold);
                var d = Dishes.All[dish];
                string act = dish == Dishes.Beer ? "Aç" : dish == Dishes.Cigarettes ? "Yak" : d.Food > 0 ? "Ye" : d.Kind == DishKind.Extra && dish != Dishes.Energy ? "Kullan" : "İç";
                Action(cell, $"{act}: {(dish == Dishes.Cigarettes ? "sigara" : dish == Dishes.Pill ? "hap" : d.Name)}", -44, () => careerRunner.Needs.Use(dish), x: 0, w: 142, bg: Pine, h: 30, fontSize: 13);
            }
            bool goods = s.CarryCount > 0;
            Action(p, "Kapat", -high / 2 + 48, CloseCareerPage, x: goods ? 114 : 14, w: 170, bg: Crimson, h: 40, fontSize: 17);
            if (goods) Action(p, $"El emeğin  ·  {s.CarryCount}", -high / 2 + 48, () => StockPage(() => BagPage()), x: -86, w: 200, bg: Teal, h: 40, fontSize: 17);
        }

        // ---------- Tezgâh ----------

        /// <summary>Çay ocağı ya da bar: alınan hemen yenir, içilir; bira ve sigara çantaya girer. pack: market, hepsi çantaya konur.</summary>
        internal void CounterPage(string title, string hello, int[] menu, System.Action back = null, string note = null, bool pack = false)
        {
            var s = CareerMode.State;
            var p = CareerPaper(660, 230 + menu.Length * 62, title, CloseCareerPage);
            float y = (230 + menu.Length * 62) / 2f - 112;
            CareerLine(p, note ?? $"“{hello}”", y, 20, 560, note != null ? NotebookGreen : NotebookInk, note != null ? FontStyle.Bold : FontStyle.Italic);
            y -= 54;
            foreach (int dish in menu)
            {
                int pick = dish;
                var d = Dishes.All[dish];
                DishPic(p, dish, -238, y, 54);
                NoteLabel(p, d.Name, -58, y + 11, 22, 290, NotebookInk, 30, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(p, Effect(d), -58, y - 14, 16, 290, NotebookMuted, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
                var b = Action(p, Cash(d.Price), y, () =>
                {
                    string said = s.BuyDish(pick, pack);
                    if (said == null) return;
                    if (!pack) careerRunner.Needs.Sound(pick);
                    careerRunner.MoneyChanged();
                    CounterPage(title, hello, menu, back, said, pack);
                }, x: 212, w: 130, bg: Pine, h: 40, fontSize: 18);
                b.interactable = s.CanBuyDish(dish, out _, pack);
                NoteRule(p, y - 32, 540, "A8231B22");
                y -= 62;
            }
            float foot = -(230 + menu.Length * 62) / 2f + 46;
            Action(p, back == null ? "Kapat" : "Geri", foot, () => { if (back != null) back(); else CloseCareerPage(); }, x: 14, w: 170, bg: Crimson, h: 40, fontSize: 17);
        }

        internal static string Effect(Dish d)
        {
            var parts = new List<string>();
            if (d.Food > 0) parts.Add($"tokluk +{d.Food}");
            if (d.Water > 0) parts.Add($"su +{d.Water}");
            if (d.Drunk > 0) parts.Add("sarhoş eder");
            if (d.Drunk <= -10) parts.Add("ayıltır");
            return parts.Count == 0 ? d.Note : string.Join("  ·  ", parts);
        }
    }
}
