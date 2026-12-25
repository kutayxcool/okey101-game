using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Borsa: günlük haber, elindekiler, sekiz kâğıt ve otuz günlük grafik.
    internal sealed partial class Phone
    {
        const string marketTone = "0E7A5A";

        static string Lira(int cents) => "$" + (cents / 100m).ToString("N2", ScreenKit.Turkish);
        static string Drift(int permille) => (permille > 0 ? "+" : permille < 0 ? "−" : "") + "%" + (Math.Abs(permille) / 10m).ToString("0.0", ScreenKit.Turkish);
        static Color Moved(long by) => by > 0 ? green : by < 0 ? red : soft;

        // Kâğıdın kodunu taşıyan renkli pul.
        static void Coin(Transform p, int share, float x, float y, float size)
        {
            var s = CareerState.Shares[share];
            var c = ScreenKit.Plate(p, x, y, size, size, ScreenKit.Hex(s.Color), (int)(size / 2), .3f);
            ScreenKit.Rim(c.transform, new Color(1, 1, 1, .35f), (int)(size / 2), 2);
            ScreenKit.Shade(ScreenKit.Txt(c.transform, s.Code.Substring(0, 1), 0, 0, size, size, (int)(size * .5f), Color.white, heavy: true), -2, .4f);
        }

        void MarketApp()
        {
            var c = App("Borsa", marketTone, Home, note: "Fiyatlar her sabah değişir");
            long worth = S.MarketWorth, gain = 0;
            for (int i = 0; i < CareerState.Shares.Length; i++) gain += S.OpenGain(i);
            var top = c.Card(132, ScreenKit.Hex("10664E"));
            ScreenKit.Rim(top, new Color(1, 1, 1, .25f), 18);
            ScreenKit.Txt(top, "Kâğıtların", 0, 42, c.Wide - 44, 26, 17, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            BigNumber.On(top, -c.Wide / 2 + 22, 0, 40, align: -1, room: c.Wide - 44).Value = ScreenKit.Cash(worth);
            ScreenKit.Txt(top, worth == 0 ? "Henüz kâğıdın yok" : gain == 0 ? "Başa baş" : gain > 0 ? $"Bugün satsan {ScreenKit.Cash(gain)} kârdasın" : $"Bugün satsan {ScreenKit.Cash(-gain)} zarardasın",
                0, -42, c.Wide - 44, 26, 16, worth == 0 ? new Color(1, 1, 1, .8f) : gain >= 0 ? ScreenKit.Hex("A8F5C8") : ScreenKit.Hex("FFC0B8"), TextAnchor.MiddleLeft, true);

            var tip = c.Card(92, ScreenKit.Hex("2A2440"), () => SharePage(S.Market.tip));
            ScreenKit.Plate(tip, -c.Wide / 2 + 5, 0, 5, 66, ScreenKit.Hex("F5C04A"), 2);
            ScreenKit.Txt(tip, "BORSA HABERİ", 8, 28, c.Wide - 44, 20, 13, amber, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(tip, $"{CareerState.Shares[S.Market.tip].Name}: {S.MarketTip}.", 8, -9, c.Wide - 44, 48, 17, Color.white, TextAnchor.MiddleLeft);

            c.Title("Kâğıtlar");
            for (int i = 0; i < CareerState.Shares.Length; i++)
            {
                int id = i, move = S.ChangeOf(i);
                var s = CareerState.Shares[i];
                var row = c.Card(76, card, () => SharePage(id), 8);
                Coin(row, i, -c.Wide / 2 + 38, 0, 46);
                ScreenKit.Txt(row, s.Name, -c.Wide / 2 + 72 + 72, 13, 144, 26, 17, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, S.Held(i) > 0 ? $"{S.Held(i):N0} {s.Unit}" : s.Code, -c.Wide / 2 + 72 + 72, -13, 144, 22, 14, S.Held(i) > 0 ? amber : soft, TextAnchor.MiddleLeft);
                PriceLine.On(row, c.Wide / 2 - 148, 0, 84, 40, S.Market.shares[i].past, 14, Moved(move), false);
                ScreenKit.Txt(row, Lira(S.PriceOf(i)), c.Wide / 2 - 56, 13, 92, 26, 17, Color.white, TextAnchor.MiddleRight, true);
                ScreenKit.Txt(row, Drift(move), c.Wide / 2 - 56, -13, 92, 22, 15, Moved(move), TextAnchor.MiddleRight, true);
            }
            c.Line(S.Has(Skill.MarketWolf) ? "Borsa Kurdu: komisyon yok, haberlerin çoğu doğru çıkar." : $"Her alış ve satışta %{CareerState.MarketFee} komisyon var. Haberler her zaman doğru çıkmaz.", 48, 15, soft, TextAnchor.MiddleCenter);
        }

        void SharePage(int id)
        {
            var s = CareerState.Shares[id];
            var past = S.Market.shares[id].past;
            int move = S.ChangeOf(id), held = S.Held(id);
            var c = App(s.Name, marketTone, MarketApp, note: s.Code);
            var top = c.Card(92, card);
            Coin(top, id, -c.Wide / 2 + 46, 0, 58);
            ScreenKit.Txt(top, Lira(S.PriceOf(id)), 28, 14, c.Wide - 150, 40, 31, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, $"{Drift(move)} dünden bugüne  ·  1 {s.Unit}", 28, -20, c.Wide - 150, 24, 15, Moved(move), TextAnchor.MiddleLeft, true);

            var plot = c.Card(196, ScreenKit.Hex("12182C"));
            int low = int.MaxValue, high = 0;
            foreach (int v in past) { low = Math.Min(low, v); high = Math.Max(high, v); }
            for (int i = 0; i < 3; i++) ScreenKit.Plate(plot, 0, 62 - i * 58, c.Wide - 28, 1.5f, new Color(1, 1, 1, .08f), 0);
            PriceLine.On(plot, 0, 4, c.Wide - 36, 124, past, CareerState.MarketDays, Moved(past[^1] - past[0]), true);
            ScreenKit.Txt(plot, Lira(high), 0, 84, c.Wide - 34, 20, 13, soft, TextAnchor.MiddleRight);
            ScreenKit.Txt(plot, Lira(low), 0, -70, c.Wide - 34, 20, 13, soft, TextAnchor.MiddleRight);
            ScreenKit.Txt(plot, "Son 30 gün", 0, -86, c.Wide - 34, 20, 13, soft, TextAnchor.MiddleLeft);

            if (S.Market.tip == id) c.Line($"Haber: {S.MarketTip}.", 48, 16, amber, TextAnchor.MiddleCenter, true);
            var own = c.Card(70, card);
            long gain = S.OpenGain(id);
            ScreenKit.Txt(own, held == 0 ? $"Elinde {s.Name} yok" : $"Elinde {held:N0} {s.Unit}", 0, 13, c.Wide - 40, 26, 18, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(own, held == 0 ? $"Hesabında {ScreenKit.Cash(S.Money)} var" : $"Değeri {ScreenKit.Cash(S.SaleOf(id, held))}", 0, -14, c.Wide - 40, 24, 15, soft, TextAnchor.MiddleLeft);
            if (held > 0) ScreenKit.Txt(own, (gain > 0 ? "+" : gain < 0 ? "−" : "") + ScreenKit.Cash(Math.Abs(gain)), 0, 0, c.Wide - 40, 30, 21, Moved(gain), TextAnchor.MiddleRight, true);

            int most = S.MostShares(id);
            var pair = c.Empty(66);
            var buy = ScreenKit.Btn(pair, -(c.Wide + 10) / 4, 0, (c.Wide - 10) / 2, 60, "Al", ScreenKit.Hex("2FA84A"), () => Trade(id, true), 24, 20);
            var sell = ScreenKit.Btn(pair, (c.Wide + 10) / 4, 0, (c.Wide - 10) / 2, 60, "Sat", ScreenKit.Hex("C8384A"), () => Trade(id, false), 24, 20);
            buy.Enabled = most > 0;
            sell.Enabled = held > 0;
            if (most == 0 && held == 0) c.Line("Bir tane almaya paran yetmiyor.", 30, 15, soft, TextAnchor.MiddleCenter);
        }

        // Adet seçilir, tutar altında yazar.
        void Trade(int id, bool buying)
        {
            var s = CareerState.Shares[id];
            int most = buying ? S.MostShares(id) : S.Held(id), count = buying ? Math.Max(1, most / 4) : most;
            var c = App(buying ? "Al" : "Sat", marketTone, () => SharePage(id), note: s.Name);
            c.Scroll.enabled = false;
            c.Line(buying ? $"1 {s.Unit} {Lira(S.PriceOf(id))}. Hesabındaki {ScreenKit.Cash(S.Money)} ile en çok {most:N0} alabilirsin."
                : $"1 {s.Unit} {Lira(S.PriceOf(id))}. Elinde {most:N0} {s.Unit} var.", 62, 17, soft, TextAnchor.MiddleCenter);
            var number = BigNumber.On(c.Empty(92), 0, 0, 58, room: c.Wide - 20);
            var sum = c.Line("", 34, 20, Color.white, TextAnchor.MiddleCenter, true);
            Tap go = null;
            void Paint()
            {
                count = Math.Max(0, Math.Min(most, count));
                number.Value = count.ToString("N0", ScreenKit.Turkish);
                sum.text = buying ? $"Ödeyeceğin {ScreenKit.Cash(S.CostOf(id, count))}" : $"Alacağın {ScreenKit.Cash(S.SaleOf(id, count))}";
                go.Enabled = count > 0;
            }
            int[] adds = { 1, 10, 50, 100, 500, 1000 };
            var pad = c.Empty(196);
            float cw = (c.Wide - 20) / 3;
            for (int i = 0; i < 6; i++)
            {
                int a = adds[i];
                ScreenKit.Btn(pad, (i % 3 - 1) * (cw + 10), 66 - i / 3 * 66, cw, 56, "+" + a.ToString("N0", ScreenKit.Turkish), ScreenKit.Hex("2A3354"), () => { count += a; Paint(); }, 20, 16);
            }
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                ScreenKit.Btn(pad, (i - 1) * (cw + 10), -66, cw, 56, new[] { "Sıfırla", "Yarısı", "Hepsi" }[i], ScreenKit.Hex("1C2239"), () => { count = k == 0 ? 0 : k == 1 ? most / 2 : most; Paint(); }, 20, 16);
            }
            c.Empty(10);
            go = ScreenKit.Btn(c.Empty(72), 0, 0, c.Wide, 68, buying ? "Satın Al" : "Sat", ScreenKit.Hex(buying ? "2FA84A" : "C8384A"), () =>
            {
                string note;
                bool bad = false;
                if (buying)
                {
                    long cost = S.CostOf(id, count);
                    bad = !S.BuyShare(id, count, out var why);
                    note = bad ? why : $"{count:N0} {s.Unit} {s.Name} aldın, {ScreenKit.Cash(cost)} ödedin.";
                }
                else note = $"{ScreenKit.Cash(S.SellShare(id, count))} hesabına geçti.";
                ScreenSound.Play(bad ? "hata" : "para");
                Spent();
                SharePage(id);
                Snack(note, bad);
            }, 26, 22);
            Paint();
        }
    }

    /// <summary>Fiyat çizgisi: son günler soldan sağa, istenirse altı renkli dolgu.</summary>
    internal sealed class PriceLine : MaskableGraphic
    {
        IReadOnlyList<int> past;
        int days;
        bool fill;

        internal static PriceLine On(Transform parent, float x, float y, float w, float h, IReadOnlyList<int> past, int days, Color tint, bool fill)
        {
            var l = ScreenKit.Node(parent, x, y, w, h, "Grafik").gameObject.AddComponent<PriceLine>();
            l.past = past;
            l.days = days;
            l.fill = fill;
            l.color = tint;
            l.raycastTarget = false;
            return l;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = past == null ? 0 : Mathf.Min(days, past.Count);
            if (n < 2) return;
            var r = rectTransform.rect;
            float low = float.MaxValue, high = 0, thick = fill ? 2.4f : 1.7f;
            for (int i = 0; i < n; i++) { low = Mathf.Min(low, past[past.Count - n + i]); high = Mathf.Max(high, past[past.Count - n + i]); }
            Vector2 At(int i) => new(r.xMin + r.width * i / (n - 1), r.yMin + r.height * (high <= low ? .5f : (past[past.Count - n + i] - low) / (high - low)));
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 up, Color32 down)
            {
                int k = vh.currentVertCount;
                vh.AddVert(a, up, Vector4.zero); vh.AddVert(b, up, Vector4.zero); vh.AddVert(c, down, Vector4.zero); vh.AddVert(d, down, Vector4.zero);
                vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
            }
            var full = color;
            for (int i = 0; i + 1 < n; i++)
            {
                Vector2 a = At(i), b = At(i + 1), side = Vector2.Perpendicular((b - a).normalized) * thick;
                if (fill)
                {
                    Color32 Under(float y) => new Color(full.r, full.g, full.b, .34f * (y - r.yMin) / Mathf.Max(1, r.height) + .04f);
                    int k = vh.currentVertCount;
                    vh.AddVert(a, Under(a.y), Vector4.zero); vh.AddVert(b, Under(b.y), Vector4.zero);
                    vh.AddVert(new Vector2(b.x, r.yMin - 8), new Color(full.r, full.g, full.b, 0), Vector4.zero); vh.AddVert(new Vector2(a.x, r.yMin - 8), new Color(full.r, full.g, full.b, 0), Vector4.zero);
                    vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
                }
                Quad(a + side, b + side, b - side, a - side, full, full);
                // Köşelerin arası açık kalmasın.
                Dot(b, thick);
            }
            Dot(At(n - 1), fill ? 5.5f : 3.4f);

            void Dot(Vector2 at, float size)
            {
                int k = vh.currentVertCount;
                vh.AddVert(at, full, Vector4.zero);
                for (int j = 0; j <= 10; j++) vh.AddVert(at + new Vector2(Mathf.Cos(j * Mathf.PI / 5), Mathf.Sin(j * Mathf.PI / 5)) * size, full, Vector4.zero);
                for (int j = 0; j < 10; j++) vh.AddTriangle(k, k + 1 + j, k + 2 + j);
            }
        }
    }
}
