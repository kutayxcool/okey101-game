using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Üç hücrelik dev simge ve dolunay turu (Kurt Gecesi), yandaki çarpan makarası (Aztek Taşları), kazancı ikiye katlama.
    internal sealed partial class SlotScreen
    {
        // ---------- Dev simge: orta üç makarayı tek resim kaplar ----------

        int giant = -1, oldGiant = -1;
        const int GiantFrom = 1, GiantTo = 3;
        static bool Middle(int c) => c is >= GiantFrom and <= GiantTo;
        float GiantSide => Mathf.Min(cw * 3, bh) * .97f;

        /// <summary>Dev simgeyi dokuz parçasının en parlağının haliyle, tam ortada çizer.</summary>
        void Giant()
        {
            Piece lead = null;
            for (int i = GiantFrom * G.Rows; i < (GiantTo + 1) * G.Rows; i++)
                if (grid[i] != null && (lead == null || grid[i].Dim > lead.Dim)) lead = grid[i];
            if (lead == null) return;
            var (at, to, side, scale, value) = (lead.At, lead.To, lead.Side, lead.Scale, lead.Value);
            (lead.At, lead.To, lead.Side, lead.Scale, lead.Value) = (default, default, GiantSide, 1 + (scale - 1) * .4f, 0);
            Draw(lead);
            (lead.At, lead.To, lead.Side, lead.Scale, lead.Value) = (at, to, side, scale, value);
        }

        // Üç makara birlikte döner: şeridi üçer sıralık dev simgelerdir.
        void GiantTape(Tape t, float blur)
        {
            float high = ch * 3;
            int from = Mathf.FloorToInt(t.P / high) - 1;
            for (int j = Mathf.Max(0, from); j <= from + 3; j++)
            {
                int symbol = j == 0 ? oldGiant : giant < 0 ? -1 : t.Land >= 0 && j == t.Land / 3 ? giant : strip[(j * 11 + 3) & 63];
                float y = -bh / 2 + (j + .5f) * high - t.P;
                if (symbol < 0 || Mathf.Abs(y) > bh / 2 + high / 2) continue;
                Symbol(look.Face(symbol, 0), 0, y, GiantSide, GiantSide, 1, 1, 0, new Vector4(blur * .45f, 0, 0, 0));
            }
        }

        void GiantDown()
        {
            var tone = look.Tint(giant);
            Kick(-12);
            Shake(7);
            Sparks.Wave(World(default), tone, bh * 1.2f, .55f);
            Sparks.Flash(World(default), Color.Lerp(tone, Color.white, .4f), bh * 1.1f, .4f);
            Sparks.Spray(World(new Vector2(0, -bh / 2)), Vector2.up, 1.5f, 18, bh * 1.4f, tone, cw * .28f);
            if (giant == G.Wild) { ScreenSound.Play("uluma", .8f); Sparks.Firework(World(default), ScreenKit.Hex("BFD8FF"), 210, 26); }
            else if (giant == G.Scatter) ScreenSound.Play("sacilim3", .9f);
            else if (giant == G.Special) ScreenSound.Play("gerilim", .7f);
            else ScreenSound.Play("boynuz", .4f);
        }

        /// <summary>Dev kurt çarpanı bir artırır; ışığı çarpan kutusuna gider.</summary>
        IEnumerator WolfFactor(int factor)
        {
            if (giant != G.Wild) { Badge(factor); yield break; }
            yield return Comet(World(default), badge.anchoredPosition, .34f, ScreenKit.Hex("BFD8FF", .9f), 60);
            Badge(factor, true);
            ScreenSound.Play("carpan", .8f);
            Rise(World(new Vector2(0, bh * .18f)), "x" + factor, 110, over);
            yield return Wait(.3f);
        }

        // ---------- Dolunay turu ----------

        /// <summary>Altı ay göründü: kurt ulur, ötekiler solar, haklar yazılır.</summary>
        IEnumerator Howl()
        {
            Rush = false;
            ScreenSound.Play("uluma");
            Air.Drive = 5;
            Say("DOLUNAY TURU", "DCE8FF");
            if (giant >= 0)
            {
                // Dev ay dokuz küçük aya bölünür.
                giant = -1;
                Shake(14);
                ScreenSound.Play("patlama", .5f);
                Sparks.Wave(World(default), Color.white, bh * 1.3f, .6f);
            }
            foreach (var p in grid) if (p != null && p.Symbol == G.Special) { StartCoroutine(Hop(p.Cell)); Sparks.Twinkle(World(p.At), cw * .5f, Color.white, 7, cw * .4f); }
            yield return Over(1.1f, t =>
            {
                foreach (var p in grid) if (p != null && p.Symbol != G.Special) { p.Dim = Mathf.Lerp(1, .42f, t * 3); p.Grey = Mathf.Clamp01(t * 3) * .7f; }
            });
            Chances(WolfSlot.Respins, true);
        }

        void Chances(int left, bool pop = false)
        {
            badge.gameObject.SetActive(true);
            badgeTitle.text = "KALAN HAK";
            badgeNote.text = "her yeni ay hakları tazeler";
            badgeNumber.Value = left.ToString();
            if (pop) { Punch.Hit(badgeNumber, .4f); Sparks.Flash(badge.anchoredPosition, ScreenKit.Hex("BFD8FF", .8f), 260); }
        }

        // Bir hak harcanır, boş yerler döner; yeni ay geldiyse haklar tazelenir.
        IEnumerator Chance(SlotFrame f, SlotFrame before)
        {
            int left = before.Move == FrameMove.Respin ? before.Meter : WolfSlot.Respins;
            yield return Wait(.12f);
            Chances(left - 1);
            yield return Reel(f, true);
            foreach (var p in grid) if (p != null && p.Symbol != G.Special) { p.Dim = .42f; p.Grey = .7f; }
            if (f.Meter < left) yield break;
            Chances(f.Meter, true);
            ScreenSound.Play("civil", .5f);
        }

        IEnumerator Moonrise(SlotSpin spin, SlotFrame f)
        {
            yield return Wait(.3f);
            yield return Pay((int)spin.Prize);
            roundPay += f.Pay;
            ShowWin(roundPay);
            yield return Wait(.35f);
            badge.gameObject.SetActive(false);
            if (free && spin.Meter > 1) Badge(spin.Meter);
        }

        // ---------- Çarpan makarası ----------

        int side = -1;                                     // yandaki makaranın sütunu
        float gap;
        float ColX(int c) => -bw / 2 + (c + .5f) * cw + (c == side ? gap : 0);

        void SideFrame()
        {
            // Yandaki makaranın kendi altın çerçevesi ve ödeyen orta gözü.
            var pit = ScreenKit.Plate(board, ColX(side), 0, cw + 4, bh + 4, ScreenKit.Hex("FFC84A", .13f), 16);
            ScreenKit.Rim(pit.transform, ScreenKit.Hex("FFC84A", .9f), 16, 3);
        }

        void SideMark()
        {
            var eye = ScreenKit.Node(board, ColX(side), 0, cw + 8, ch + 2, "Ödeyen göz");
            ScreenKit.Rim(eye, ScreenKit.Hex("FFE08A"), 18, 6);
            ScreenKit.Rim(eye, Color.white, 18, 1.6f);
            foreach (int way in new[] { -1, 1 })
            {
                // Aşağı bakan ok yana yatırılır: iki yandan ödeyen göze bakar.
                var arrow = ScreenKit.Pic(eye, "q_ok", way * (cw / 2 + 10), 0, 54, 54);
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 * way);
            }
        }

        int StripValue(int i) { var v = ((GemsSlot)G).Values; return v[(strip[i & 63] + i) % v.Length]; }

        /// <summary>Orta gözdeki taş kazancı çarpar; bedava dönüşte önce toplam çarpana eklenir.</summary>
        IEnumerator Stone(SlotSpin spin, long after)
        {
            var p = grid[side * G.Rows + 1];
            bool wins = roundPay < after;
            if (p == null || !free && !wins) yield break;
            var from = World(p.At);
            var tone = ScreenKit.Hex("FFD873");
            ScreenSound.Play("carpan", .8f);
            Sparks.Wave(from, tone, cw * 2.4f, .5f);
            Sparks.Spray(from, Vector2.up, 3.14f, 12, cw * 4, tone, cw * .3f);
            yield return Over(.3f, t => { p.Dim = 1; p.Grey = 0; p.Scale = 1 + .24f * Mathf.Sin(t * Mathf.PI); p.Glow = 1 - .4f * t; p.Flash = 1 - t; });
            if (free)
            {
                yield return Comet(from, badge.gameObject.activeSelf ? badge.anchoredPosition : new Vector2(badge.anchoredPosition.x, from.y), .32f, ScreenKit.Hex("FFD873", .9f), 52);
                Badge(spin.Meter, true);
                from = badge.anchoredPosition;
                if (!wins) yield break;
                yield return Wait(.12f);
            }
            var fly = BigNumber.On(over, from.x, from.y, 70, true, 0, bw * .7f);
            fly.Value = "x" + spin.Factor;
            var mid = World(new Vector2(side < 0 ? 0 : -(cw + gap) / 2, 0));
            yield return Over(.36f, t =>
            {
                ((RectTransform)fly.transform).anchoredPosition = Vector2.Lerp(from, mid, ScreenKit.InOut(t)) + Vector2.up * 70 * Mathf.Sin(t * Mathf.PI);
                fly.transform.localScale = Vector3.one * (1 + t);
                if (t < 1) Sparks.Trail(((RectTransform)fly.transform).anchoredPosition, new Color(1, .8f, .3f, .6f), 60);
            });
            ScreenSound.Play("bomba", .6f, 1.1f);
            Shake(4 + Mathf.Min(14, spin.Factor));
            Sparks.Wave(mid, tone, bw * .6f);
            Sparks.Firework(mid, tone, 190, 24);
            ShowWin(after);
            roundPay = after;
            Rise(mid + new Vector2(0, -ch * .62f), ScreenKit.Coins(spin.Pay * Bet), 74, over);
            Sparks.Fly(mid, WinAt, Mathf.Clamp(5 + spin.Factor / 2, 5, 22), 44);
            yield return Wait(.45f);
            yield return Over(.2f, t => fly.transform.localScale = Vector3.one * (2 * (1 - t)));
            Destroy(fly.gameObject);
        }

        // ---------- İkiye katla ----------

        Tap doubleButton;
        Text doubleText;
        long doubling;                                     // masadaki kazanç (sent); 0: katlanacak kazanç yok
        int doubled;
        static readonly List<int> opened = new();          // son açılan kartlar

        void DoubleOffer(long prize)
        {
            doubling = prize;
            doubled = 0;
        }

        void RefreshDouble()
        {
            if (!doubleButton) return;
            bool can = !running && auto == 0 && doubling > 0 && doubled < MobileWallet.DoubleSteps && doubling <= (long)G.MaxWin * Bet * 100 && Wallet.Cents >= doubling;
            doubleButton.gameObject.SetActive(can);
            if (can) doubleText.text = ScreenKit.Coins(doubling) + " → " + ScreenKit.Coins(doubling * 2);
        }

        void DoublePanel()
        {
            if (running || doubling <= 0) return;
            var p = App.Pop(900, 640, "İkiye Katla");
            var note = ScreenKit.Txt(p, "Kapalı kartın rengini bil, kazancın ikiye katlansın. Bilemezsen kazanç gider.", 0, 226, 820, 34, 20, ScreenKit.Hex("D8D2F4"));
            var glow = ScreenKit.Pic(p, "isin", 0, 40, 520, 520);
            glow.material = ScreenKit.Glow;
            glow.color = ScreenKit.Hex("FFD873", .22f);
            const float high = 226;
            var card = RoundPic.On(p, "q_sirt", 0, 36, high * .7f, high, high * .05f);
            card.raycastTarget = false;
            var now = BigNumber.On(p, 0, -122, 52, room: 420);
            var steps = ScreenKit.Txt(p, "", 0, -166, 420, 28, 18, ScreenKit.Hex("B9B4D8"));
            var past = ScreenKit.Node(p, 0, 194, 820, 40, "Açılanlar");
            Tap red = null, black = null, take = null;
            bool busy = false;

            void Paint()
            {
                now.Value = ScreenKit.Coins(doubling);
                steps.text = doubled < MobileWallet.DoubleSteps ? $"{doubled + 1}. el  ·  en çok {MobileWallet.DoubleSteps} kez" : "En çok bu kadar katlanır";
                bool can = !busy && doubling > 0 && doubled < MobileWallet.DoubleSteps && Wallet.Cents >= doubling;
                red.Enabled = black.Enabled = can;
                take.Label.text = doubling > 0 ? "KAZANCI AL" : "KAPAT";
                ScreenKit.Wipe(past);
                for (int i = 0; i < opened.Count; i++)
                {
                    bool r = MobileWallet.Red(opened[^(i + 1)]);
                    ScreenKit.Plate(past, (i - (opened.Count - 1) / 2f) * 34, -6, 26, 26, ScreenKit.Hex(r ? "E8364A" : "2A2A3A", 1 - i * .07f), 13);
                }
            }

            IEnumerator Turn(bool guess)
            {
                busy = running = true;
                long stake = doubling;
                bool won = Wallet.Double(stake, guess, Luck, out int face);
                if (face < 0) { busy = running = false; Paint(); yield break; }
                App.Touch();
                Hidden = won ? stake : -stake;             // sonuç kart açılınca bakiyeye yansır
                Paint();
                ScreenSound.Play("gerilim", .5f);
                yield return Over(.55f, t => { if (card) card.rectTransform.localRotation = Quaternion.Euler(0, 0, 3 * Mathf.Sin(t * 40) * t); });
                yield return Over(.13f, t => { if (card) card.rectTransform.localScale = new Vector3(1 - t, 1.06f, 1); });
                if (card) card.Show(QuickScreen.Card(face));
                ScreenSound.Play("kart", .9f);
                yield return Over(.15f, t => { if (card) card.rectTransform.localScale = new Vector3(t, 1.06f - .06f * t, 1); });
                Hidden = 0;
                opened.Add(face);
                if (opened.Count > 12) opened.RemoveAt(0);
                doubled++;
                doubling = won ? stake * 2 : 0;
                ShowWin(doubling / Bet, !won);
                if (won)
                {
                    ScreenSound.Play("kazan1", .9f, 1 + .06f * doubled);
                    ScreenSound.Play("para", .7f);
                    Sparks.Fly(new Vector2(0, 40), WinAt, 10 + 3 * doubled, 46);
                }
                else ScreenSound.Play("kaybet", .8f);
                if (card)
                {
                    glow.color = won ? ScreenKit.Hex("8AF0A0", .5f) : ScreenKit.Hex("FF4A4A", .35f);
                    note.text = won ? "Bildin! İstersen bir daha katla, istersen al." : "Bilemedin, kazanç gitti.";
                    note.color = ScreenKit.Hex(won ? "8AF0A0" : "FF9E94");
                    Paint();
                    Punch.Hit(now, won ? .3f : .1f);
                }
                yield return Wait(.9f);
                if (card && won && doubled < MobileWallet.DoubleSteps)
                {
                    yield return Over(.12f, t => { if (card) card.rectTransform.localScale = new Vector3(1 - t, 1, 1); });
                    if (card) card.Show(QuickScreen.Card(QuickScreen.Closed));
                    yield return Over(.12f, t => { if (card) card.rectTransform.localScale = new Vector3(t, 1, 1); });
                }
                busy = running = false;
                if (card) Paint();
                Refresh();
            }

            red = ScreenKit.Btn(p, -290, 44, 220, 150, "KIRMIZI", ScreenKit.Hex("D82A3E"), () => StartCoroutine(Turn(true)), 30, 26);
            black = ScreenKit.Btn(p, 290, 44, 220, 150, "SİYAH", ScreenKit.Hex("20202C"), () => StartCoroutine(Turn(false)), 30, 26);
            ScreenKit.Rim(red.transform, ScreenKit.Hex("FFB0B8"), 26, 3);
            ScreenKit.Rim(black.transform, ScreenKit.Hex("B8C0D8"), 26, 3);
            take = ScreenKit.Btn(p, 0, -240, 320, 72, "", ScreenKit.Hex("2FA84A"), App.ClosePop, 26, 20);
            Paint();
            guess = r => StartCoroutine(Turn(r));
        }

        Action<bool> guess;
        /// <summary>Geliştirici denemesi: katlama sayfasında bir renk seçer.</summary>
        internal void TryDouble(bool red) => guess?.Invoke(red);
    }
}
