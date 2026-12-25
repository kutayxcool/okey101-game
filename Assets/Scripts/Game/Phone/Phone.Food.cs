using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Kapıda: yemek, içecek, bira, sigara ve küçük işler; kurye bulunduğun yere getirir.
    internal sealed partial class Phone
    {
        const string foodTone = "D8402E";
        static readonly string[] foodTabs = { "Yemek", "İçecek", "Bira, sigara", "Diğer" };
        readonly List<int> basket = new();
        int foodTab;

        /// <summary>Uygulamanın köşesindeki nokta: yolda sipariş var ya da karnın aç.</summary>
        static bool FoodNews => S.Orders.Count > 0 || Mathf.Min(S.Food, S.Thirst) < CareerState.LowNeed;

        void FoodApp() => FoodApp(0);

        void FoodApp(float at)
        {
            const float Foot = 92;
            var c = App("Kapıda", foodTone, Home, Foot, "Kurye bulunduğun yere getirir");
            // Açlık, susuzluk, sarhoşluk bir bakışta.
            var top = c.Card(74, ScreenKit.Hex("2A1A24"));
            float w = (c.Wide - 28) / 3;
            void Meter(int i, string name, float value, Color tone)
            {
                float x = (i - 1) * w;
                ScreenKit.Txt(top, name, x, 14, w - 14, 24, 15, soft, TextAnchor.MiddleLeft, true);
                ScreenKit.Plate(top, x, -12, w - 14, 10, new Color(1, 1, 1, .14f), 5);
                float k = Mathf.Max(8, (w - 14) * Mathf.Clamp01(value / 100));
                ScreenKit.Plate(top, x - (w - 14) / 2 + k / 2, -12, k, 10, tone, 5);
            }
            Color Need(float v, Color full) => v < CareerState.DireNeed ? red : v < CareerState.LowNeed ? amber : full;
            Meter(0, $"Tokluk %{S.Food:0}", S.Food, Need(S.Food, ScreenKit.Hex("E8B45A")));
            Meter(1, $"Su %{S.Thirst:0}", S.Thirst, Need(S.Thirst, ScreenKit.Hex("5AB8F0")));
            string mood = CareerState.DrunkNames[S.DrunkStage];
            Meter(2, char.ToUpper(mood[0], ScreenKit.Turkish) + mood.Substring(1), S.Drunk, S.DrunkStage > 1 ? red : green);

            foreach (var o in S.Orders)
            {
                var row = c.Card(64, ScreenKit.Hex("1E4A3A"), null, 8);
                ScreenKit.Pic(row, "i_kapida", -c.Wide / 2 + 36, 0, 46, 46);
                ScreenKit.Txt(row, $"Kurye yolda, {S.OrderMinutes(o)} dakika", 30, 12, c.Wide - 96, 26, 17, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, Listed(o.items), 30, -12, c.Wide - 96, 22, 14, soft, TextAnchor.MiddleLeft);
            }

            var tabs = c.Empty(44, 8);
            float tw = (c.Wide + 8) / foodTabs.Length;
            for (int i = 0; i < foodTabs.Length; i++)
            {
                int n = i;
                ScreenKit.Btn(tabs, (i - (foodTabs.Length - 1) * .5f) * tw, 0, tw - 8, 40, foodTabs[i], i == foodTab ? ScreenKit.Hex(foodTone) : ScreenKit.Hex("262C48"), () => { foodTab = n; FoodApp(); }, 15, 14);
            }
            foreach (int id in Dishes.Menu)
            {
                var d = Dishes.All[id];
                if ((int)d.Kind != foodTab) continue;
                int dish = id, count = basket.FindAll(b => b == id).Count;
                var row = c.Card(86, card, null, 8);
                ScreenKit.Pic(row, Interface.DishArt[id], -c.Wide / 2 + 46, 0, 68, 68);
                ScreenKit.Txt(row, d.Name, 14, 23, c.Wide - 196, 26, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, d.Note, 14, 1, c.Wide - 196, 22, 14, soft, TextAnchor.MiddleLeft);
                string effect = Interface.Effect(d);
                ScreenKit.Txt(row, effect == d.Note ? "" : effect, 14, -22, c.Wide - 196, 22, 14, amber, TextAnchor.MiddleLeft);
                float right = c.Wide / 2 - 54;
                ScreenKit.Txt(row, ScreenKit.Cash(d.Price), right, 22, 92, 26, 18, green, heavy: true);
                if (count == 0) ScreenKit.Btn(row, right, -16, 84, 36, "Ekle", ScreenKit.Hex(foodTone), () => Put(dish, 1, c), 16, 14);
                else
                {
                    ScreenKit.Btn(row, right - 32, -16, 34, 34, "−", ScreenKit.Hex("3A2A3A"), () => Put(dish, -1, c), 22, 17);
                    ScreenKit.Txt(row, count.ToString(), right, -16, 30, 30, 18, Color.white, heavy: true);
                    ScreenKit.Btn(row, right + 32, -16, 34, 34, "+", ScreenKit.Hex(foodTone), () => Put(dish, 1, c), 22, 17);
                }
            }
            c.Line($"Kurye ücreti {ScreenKit.Cash(CareerState.CourierFee)}. Gelenler çantana girer, C ile açılır.", 40, 14, soft, TextAnchor.MiddleCenter);
            Canvas.ForceUpdateCanvases();
            c.Body.anchoredPosition = new Vector2(c.Body.anchoredPosition.x, at);

            // Sepet çubuğu
            var bar = ScreenKit.Plate(page, 0, -H / 2 + Foot / 2, W, Foot, ScreenKit.Hex("171C30"), 0);
            bool ok = S.CanSendFood(basket, out var why);
            int total = CareerState.BasketPrice(basket);
            ScreenKit.Txt(bar.transform, basket.Count == 0 ? "Sepetin boş" : $"{basket.Count} parça  ·  {ScreenKit.Cash(total)}", -W / 2 + 116, 16, 200, 28, 18, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(bar.transform, basket.Count == 0 ? $"Çantanda {S.BagTotal} parça var" : ok ? $"Hesabın {ScreenKit.Cash(S.Money)}" : why, -W / 2 + 126, -10, 220, 24, 14, basket.Count > 0 && !ok ? red : soft, TextAnchor.MiddleLeft);
            var send = ScreenKit.Btn(bar.transform, W / 2 - 92, 4, 156, 50, "Sipariş Ver", ok ? ScreenKit.Hex("1FA45A") : ScreenKit.Hex("3A405A"), () =>
            {
                if (!S.SendFood(basket)) { S.CanSendFood(basket, out var no); Snack(no, true); return; }
                basket.Clear();
                Spent();
                ScreenSound.Play("para", .6f);
                FoodApp();
                Snack("Siparişin alındı, kurye yola çıktı.");
            }, 19, 18);
            int shown = -1;
            tick = () =>
            {
                int left = S.Orders.Count == 0 ? -1 : S.OrderMinutes(S.Orders[0]) + S.Orders.Count * 1000;
                if (shown == -1) { shown = left; return; }
                if (left != shown) FoodApp(c.Body.anchoredPosition.y);
            };
        }

        void Put(int dish, int by, Column c)
        {
            if (by > 0) basket.Add(dish);
            else basket.Remove(dish);
            ScreenSound.Play("klik", .7f);
            FoodApp(c.Body.anchoredPosition.y);
        }

        internal static string Listed(int[] items)
        {
            var parts = new List<string>();
            var seen = new HashSet<int>();
            foreach (int i in items)
            {
                if (!seen.Add(i)) continue;
                int n = 0;
                foreach (int k in items) if (k == i) n++;
                parts.Add((n > 1 ? n + " " : "") + Dishes.All[i].Name);
            }
            return string.Join(", ", parts);
        }
    }
}
