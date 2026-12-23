using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    internal static class QuickScreens
    {
        internal static MobileGame Add(GameObject on, int id) => id switch
        {
            12 => on.AddComponent<PlaneScreen>(),
            13 => on.AddComponent<MinesScreen>(),
            14 => on.AddComponent<PlinkoScreen>(),
            15 => on.AddComponent<ChickenScreen>(),
            16 => on.AddComponent<TowerScreen>(),
            17 => on.AddComponent<HiLoScreen>(),
            18 => on.AddComponent<DiceScreen>(),
            19 => on.AddComponent<PenaltyScreen>(),
            20 => on.AddComponent<ScratchScreen>(),
            21 => on.AddComponent<WheelScreen>(),
            22 => on.AddComponent<RouletteScreen>(),
            _ => on.AddComponent<BlackjackScreen>()
        };
    }

    /// <summary>Hızlı oyunların ortak düzeni: solda ayarlar, bahis ve büyük düğme; sağda oyun alanı.</summary>
    internal abstract class QuickScreen : MobileGame
    {
        protected const float Side = 356;
        protected static readonly Color Soft = ScreenKit.Hex("BDB6E0"), Amber = ScreenKit.Hex("FFD873"), Lime = ScreenKit.Hex("8AF0A0"), Rose = ScreenKit.Hex("FF8A94");
        protected RectTransform Panel, Stage;
        protected float SW;
        protected Tap Go, Second;
        protected bool On;                                 // tur sürüyor
        readonly List<Action> paint = new();
        protected RectTransform history;
        protected virtual int PastColumns => 12;
        protected virtual int PastRows => 1;
        readonly List<(string text, Color color)> past = new();
        internal override bool Busy => On;

        protected override void Build()
        {
            SW = W - Side;
            Stage = ScreenKit.Node(Root, Side / 2, 0, SW, H, "Oyun alanı");
            Stage.gameObject.AddComponent<RectMask2D>();
            BuildStage();
            history = ScreenKit.Node(Stage, 0, H / 2 - 34, SW, 50, "Geçmiş");
            var plate = ScreenKit.Plate(Root, -W / 2 + Side / 2 - 4, 0, Side, H + 20, ScreenKit.Hex("0E0B24"), 0);
            plate.raycastTarget = true;
            Panel = plate.rectTransform;
            ScreenKit.Plate(Panel, Side / 2, 0, 3, H + 20, new Color(1, 1, 1, .16f), 0);
            ScreenKit.Pic(Panel, "l" + Id, 26, H / 2 - 76, 232, 116);
            Tap music = null;
            Go = ScreenKit.Btn(Panel, 0, -H / 2 + 196, Side - 36, 84, "", ScreenKit.Hex("2FA84A"), Press, 28, 22);
            Go.Sound = null;
            Second = ScreenKit.Btn(Panel, 0, -H / 2 + 278, Side - 36, 60, "", ScreenKit.Hex("4A3FA8"), () => Extra(), 21, 18);
            Second.gameObject.SetActive(false);
            PurseBox(Panel, 0, -H / 2 + 46, Side - 36);
            BetBox(Panel, 0, -H / 2 + 112, Side - 36);
            BuildPanel();
            TopBar();
            music = ScreenKit.Btn(Root, -W / 2 + 46, H / 2 - 98, 56, 48, "♪", ScreenKit.Hex("0B0A1ED8"), () => { ScreenSound.MusicOn = !ScreenSound.MusicOn; music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f); }, 24, 18);
            music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f);
            Refresh();
        }

        protected abstract void BuildStage();
        protected abstract void BuildPanel();
        protected abstract void Press();
        protected virtual void Extra() { }
        internal override void Hit() { if (!App.Popped && Go.Enabled) Press(); }
        /// <summary>Geliştirici denemesi: bir turu kendi kendine oynar.</summary>
        internal virtual void Try(int round) => Press();
        /// <summary>Düğmeleri oyunun durumuna göre yazar.</summary>
        protected virtual void Refresh() { RefreshBet(); foreach (var p in paint) p(); }
        protected override void BetChanged() => Refresh();

        protected void Face(Tap b, string text, string hex, bool enabled = true)
        {
            b.Label.text = text;
            b.Face.color = ScreenKit.Hex(hex);
            b.Enabled = enabled;
        }

        /// <summary>Soldaki seçenek satırı. perRow: bir sıradaki düğme sayısı.</summary>
        protected float Options(string title, string[] names, float y, Func<int> get, Action<int> set, int perRow = 0)
        {
            int per = perRow > 0 ? perRow : names.Length;
            float w = (Side - 36) / per;
            ScreenKit.Txt(Panel, title, 0, y, Side - 44, 26, 17, Soft, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                Tap b = null;
                b = ScreenKit.Btn(Panel, -(Side - 36) / 2 + (i % per + .5f) * w, y - 42 - i / per * 50, w - 6, 44, names[i], ScreenKit.Hex("2A2450"), () => { if (On) return; set(k); Refresh(); }, 18, 14);
                paint.Add(() => { b.Face.color = ScreenKit.Hex(get() == k ? "8A3AF0" : "2A2450"); b.Enabled = !On || get() == k; });
            }
            return y - 42 - (names.Length - 1) / per * 50 - 50;
        }

        protected Text Info(float y, float h = 60, int size = 18) => ScreenKit.Txt(Panel, "", 0, y, Side - 44, h, size, Soft);

        /// <summary>Üstteki son sonuçlar şeridi.</summary>
        protected void Past(string text, Color color)
        {
            past.Insert(0, (text, color));
            if (past.Count > 12) past.RemoveAt(12);
            ScreenKit.Wipe(history);
            for (int i = 0; i < past.Count && i < PastColumns * PastRows; i++)
            {
                var p = ScreenKit.Plate(history, -SW / 2 + 58 + i % PastColumns * 94, -i / PastColumns * 42, 86, 36, new Color(0, 0, 0, i == 0 ? .8f : .55f), 16);
                if (i == 0) ScreenKit.Rim(p.transform, past[i].color, 16, 2);
                ScreenKit.Txt(p.transform, past[i].text, 0, 0, 78, 32, 18, past[i].color, heavy: true);
            }
        }

        /// <summary>Oyun alanının ortasında kısa sonuç yazısı.</summary>
        protected void Banner(string big, string small, Color color, float y = 0, float seconds = 1.5f)
        {
            var p = ScreenKit.Plate(Stage, 0, y, 520, 150, ScreenKit.Hex("0A0818EC"), 28);
            ScreenKit.Rim(p.transform, color, 28, 4);
            ScreenKit.Shade(ScreenKit.Txt(p.transform, big, 0, 22, 490, 70, 46, color, heavy: true));
            ScreenKit.Txt(p.transform, small, 0, -38, 490, 40, 24, Color.white, heavy: true);
            var g = p.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            StartCoroutine(Show());
            IEnumerator Show()
            {
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
                {
                    p.rectTransform.localScale = Vector3.one * ScreenKit.Back(t * 5);
                    g.alpha = Mathf.Clamp01((seconds - t) * 4);
                    yield return null;
                }
                Destroy(p.gameObject);
            }
        }

        /// <summary>Kazanç kutlaması; kazanç yoksa hiçbir şey yapmaz.</summary>
        protected IEnumerator Prize(long prize, int factor, float y = 0)
        {
            Hidden = 0;
            if (prize <= 0) yield break;
            ScreenSound.Play(factor >= 300 ? "kazan1" : factor >= 100 ? "kazan0" : "para", .9f);
            if (factor >= 100) Sparks.Coins(new Vector2(Side / 2, y - 60), Mathf.Clamp(8 + factor / 60, 8, 40), 900, 50, .8f);
            if (factor >= Big) yield return Celebrate(prize, factor);
            else if (factor < 100) Banner(ScreenKit.Coins(prize), "geri döndü, bahsin altında", Amber, y);
            else Banner("+" + ScreenKit.Coins(prize), ScreenKit.Times(factor), Lime, y);
        }

        protected Vector2 World(float x, float y) => new(x + Side / 2, y);
        protected static readonly Dictionary<int, Texture2D> faces = new();
        /// <summary>İskambil yüzü; Closed kartın sırtıdır.</summary>
        internal const int Closed = 52;
        internal static Texture2D Card(int id) => id == Closed ? ScreenKit.Tex("q_sirt") : faces.TryGetValue(id, out var t) && t ? t : faces[id] = Resources.Load<Texture2D>($"Cards/Faces/k{id:00}");
        protected static RoundPic CardPic(Transform parent, int id, float x, float y, float h)
        {
            var i = RoundPic.On(parent, "q_sirt", x, y, h * .7f, h, h * .045f);
            i.Show(Card(id));
            i.raycastTarget = false;
            var s = i.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, .5f);
            s.effectDistance = new Vector2(3, -4);
            return i;
        }
    }

    /// <summary>Adım adım büyüyen oyunların ekranı: başla, adım at, istediğin an çekil.</summary>
    internal abstract class StepScreen : QuickScreen
    {
        protected StepGame Run;
        protected bool Moving;                             // canlandırma sürüyor, dokunuş beklenir
        int stake;
        RectTransform score;
        Text now, after;

        /// <summary>Denemede bir adım.</summary>
        protected abstract void Any();
        internal override void Try(int round) => StartCoroutine(Demo(round == 0 ? 3 : 1));
        IEnumerator Demo(int steps)
        {
            Press();
            for (int i = 0; i < steps && On; i++) { Any(); yield return new WaitForSecondsRealtime(.6f); while (Moving) yield return null; }
            if (On) Press();
        }

        protected abstract StepGame Deal();
        protected abstract void Fresh();
        protected abstract IEnumerator Ending(bool won);
        protected virtual string Hint => "Bir adım at";

        protected override void BuildPanel()
        {
            var box = ScreenKit.Plate(Panel, 0, 0, Side - 36, 92, ScreenKit.Hex("07060FD0"), 18);
            ScreenKit.Rim(box.transform, new Color(1, 1, 1, .14f), 18);
            score = box.rectTransform;
            float x = (Side - 36) / 4;
            ScreenKit.Txt(score, "ŞİMDİ", -x, 24, 150, 24, 15, Soft, heavy: true);
            ScreenKit.Txt(score, "SONRAKİ", x, 24, 150, 24, 15, Soft, heavy: true);
            ScreenKit.Plate(score, 0, 0, 2, 60, new Color(1, 1, 1, .16f), 0);
            now = ScreenKit.Txt(score, "", -x, -12, 158, 44, 28, Lime, heavy: true);
            after = ScreenKit.Txt(score, "", x, -12, 158, 44, 28, Amber, heavy: true);
        }

        protected override void Press()
        {
            if (Moving) return;
            if (On) { if (Run.CanCash) StartCoroutine(Close(true)); return; }
            if (!Take(Bet * 100L, Bet)) return;
            stake = Bet;
            Run = Deal();
            On = true;
            ScreenSound.Play("ac");
            Fresh();
            Refresh();
        }

        protected override void Refresh()
        {
            base.Refresh();
            if (!On) Face(Go, "BAŞLA", "2FA84A", !Moving);
            else if (Run.CanCash) Face(Go, $"ÇEKİL\n<size=24>{ScreenKit.Coins(Quick.Prize(Run.Factor, Bet))}</size>", "F0901A", !Moving);
            else Face(Go, Hint, "3A3560", false);
            if (!score) return;
            score.anchoredPosition = new Vector2(0, -H / 2 + (Second.gameObject.activeSelf ? 364 : 296));
            now.text = On ? ScreenKit.Times(Mathf.Max(100, Run.Factor)) : "–";
            after.text = On ? ScreenKit.Times(Run.Next) : "–";
        }

        /// <summary>Doğru adım oynandı: tur kendiliğinden bittiyse öder.</summary>
        protected IEnumerator After()
        {
            Refresh();
            if (Run.Over) yield return Close(true);
        }

        protected IEnumerator Close(bool won)
        {
            int factor = 0;
            long prize = 0;
            if (won)
            {
                if (!Run.Cashed) Run.Cash();
                factor = Run.Factor;
                Hidden = prize = Quick.Prize(factor, stake);
                Give(prize, factor);
            }
            On = false;
            Moving = true;
            Past(won ? ScreenKit.Times(factor) : "0,00x", won ? Lime : Rose);
            Refresh();
            ScreenSound.Play(won ? "cek" : "kaybet", .8f);
            if (won) StartCoroutine(Prize(prize, factor));
            yield return Ending(won);
            Moving = false;
            Refresh();
        }

        internal override void Shut()
        {
            Hidden = 0;
            if (!On || Run == null || Run.Over) return;
            On = false;
            if (Run.CanCash) { int f = Run.Cash(); Wallet.Win(Id, Quick.Prize(f, stake), f); }
            else Wallet.Undo(Id, stake * 100L);
        }
    }

    // ---------- Mayın tarlası ----------

    internal sealed class MinesScreen : StepScreen
    {
        protected override void Any() { int k; do k = UnityEngine.Random.Range(0, MinesGame.Cells); while (G.Opened[k]); Open(k); }
        static readonly int[] counts = { 1, 3, 5, 8, 10, 15, 20, 24 };
        int pick = 1;
        readonly Image[] tiles = new Image[MinesGame.Cells];
        readonly Tap[] taps = new Tap[MinesGame.Cells];
        float cell;
        MinesGame G => (MinesGame)Run;

        protected override string Hint => "Bir kutu aç";
        protected override StepGame Deal() => new MinesGame(counts[pick], Luck);

        protected override void BuildStage()
        {
            cell = Mathf.Min(132, (H - 110) / 5);
            var plate = ScreenKit.Plate(Stage, 0, -18, cell * 5 + 44, cell * 5 + 44, ScreenKit.Hex("061438C8"), 30);
            ScreenKit.Rim(plate.transform, ScreenKit.Hex("3AB8E8", .9f), 30, 4);
            for (int i = 0; i < tiles.Length; i++)
            {
                int k = i;
                tiles[i] = ScreenKit.Pic(plate.transform, "q_kapali", (i % 5 - 2) * cell, (2 - i / 5) * cell, cell - 8, cell - 8);
                tiles[i].raycastTarget = true;
                taps[i] = Tap.On(tiles[i], () => Open(k), null);
                taps[i].Sound = null;
                taps[i].Hover = 1.05f;
            }
        }

        protected override void BuildPanel()
        {
            base.BuildPanel();
            Options("MAYIN SAYISI", Array.ConvertAll(counts, c => c.ToString()), H / 2 - 160, () => pick, i => pick = i, 4);
        }

        protected override void Fresh() { foreach (var t in tiles) { ScreenKit.Wipe(t.transform); t.sprite = ScreenKit.Art("q_kapali"); t.color = Color.white; } }

        void Open(int k)
        {
            if (Moving) return;
            if (!On) { Press(); if (!On) return; }
            if (G.Opened[k]) return;
            bool good = G.Open(k);
            Reveal(k, false);
            if (good)
            {
                ScreenSound.Play("elmas", .8f, 1 + Run.Step * .035f);
                Sparks.Burst(At(k), ScreenKit.Hex("5AE8F0"), 60, 7);
                StartCoroutine(After());
                return;
            }
            ScreenSound.Play("patlama");
            Shake(22);
            Sparks.Burst(At(k), ScreenKit.Hex("FF6A2A"), 120, 18);
            Sparks.Flash(At(k), ScreenKit.Hex("FFC080"), 500, .5f);
            for (int i = 0; i < 6; i++) Sparks.Smoke(At(k), UnityEngine.Random.insideUnitCircle * 130, 120, 1.2f);
            StartCoroutine(Close(false));
        }

        Vector2 At(int k) => World((k % 5 - 2) * cell, (2 - k / 5) * cell - 18);

        void Reveal(int k, bool faint)
        {
            tiles[k].sprite = ScreenKit.Art("q_acik");
            var p = ScreenKit.Pic(tiles[k].transform, G.Mine[k] ? "q_mayin" : "q_elmas", 0, 0, cell * .7f, cell * .7f);
            if (faint) { p.color = new Color(.6f, .6f, .7f, .55f); p.rectTransform.sizeDelta *= .8f; return; }
            StartCoroutine(Over(.28f, t => { if (p) p.rectTransform.localScale = Vector3.one * ScreenKit.Back(t); }));
        }

        protected override IEnumerator Ending(bool won)
        {
            for (int i = 0; i < tiles.Length; i++) if (!G.Opened[i]) Reveal(i, true);
            yield return Wait(.6f);
        }
    }

    // ---------- Kule ----------

    internal sealed class TowerScreen : StepScreen
    {
        protected override void Any() => Open(Run.Step, 0);
        int level;
        RectTransform tower;
        readonly List<Image[]> doors = new();
        Image[] rows;
        float high;
        TowerGame G => (TowerGame)Run;

        protected override string Hint => "Bir kapı seç";
        protected override StepGame Deal() => new TowerGame(level, Luck);

        protected override void BuildStage()
        {
            high = (H - 40) / TowerGame.Floors;
            tower = ScreenKit.Node(Stage, 0, 0, 760, H, "Kule");
        }

        protected override void BuildPanel()
        {
            base.BuildPanel();
            float y = Options("ZORLUK", TowerGame.Names, H / 2 - 160, () => level, i => { level = i; Raise(); }, 2);
            var t = Info(y - 6, 70, 17);
            t.text = "Her katta sağlam kapıyı bul, tırmandıkça kazancın büyür. 9 kat var.";
            Raise();
        }

        void Raise()
        {
            ScreenKit.Wipe(tower);
            doors.Clear();
            var sample = new TowerGame(level, new Luck(1));
            int n = TowerGame.Doors[level];
            rows = new Image[TowerGame.Floors];
            float w = Mathf.Min(176, 600f / n), dh = high - 8;
            for (int f = 0; f < TowerGame.Floors; f++)
            {
                float y = -H / 2 + 26 + (f + .5f) * high - 6;
                rows[f] = ScreenKit.Plate(tower, 0, y, 760, high - 4, ScreenKit.Hex("1A1240E8"), 16);
                ScreenKit.Txt(rows[f].transform, ScreenKit.Times(sample.FactorAt(f + 1)), -312, 0, 120, high - 10, 23, Amber, heavy: true);
                var line = new Image[n];
                for (int d = 0; d < n; d++)
                {
                    int fl = f, k = d;
                    line[d] = ScreenKit.Pic(rows[f].transform, "q_kapi0", 62 + (d - (n - 1) / 2f) * w, 0, dh, dh);
                    line[d].raycastTarget = true;
                    var tap = Tap.On(line[d], () => Open(fl, k), null);
                    tap.Sound = null;
                    tap.Hover = 1.08f;
                }
                doors.Add(line);
            }
            Light();
        }

        void Light()
        {
            for (int f = 0; f < rows.Length; f++)
            {
                bool now = On && !Moving && Run != null && f == Run.Step, done = On && Run != null && f < Run.Step;
                rows[f].color = ScreenKit.Hex(now ? "6A3AD8F2" : done ? "1F7A4AF0" : "1A1240E8");
                foreach (var d in doors[f]) if (d.sprite.name != "x") d.color = now || done || !On ? Color.white : new Color(.62f, .6f, .75f);
            }
        }

        protected override void Fresh() { Raise(); }
        protected override void Refresh() { base.Refresh(); if (rows != null) Light(); }

        Vector2 At(int f, int d) => (Vector2)doors[f][d].rectTransform.anchoredPosition + rows[f].rectTransform.anchoredPosition + World(0, 0);

        void Open(int f, int d)
        {
            if (Moving) return;
            if (!On) { if (f != 0) return; Press(); if (!On) return; }
            if (f != Run.Step) return;
            bool good = G.Open(d);
            ScreenSound.Play("kapi", .7f);
            StartCoroutine(Go(f, d, good));
        }

        new IEnumerator Go(int f, int d, bool good)
        {
            Moving = true;
            yield return Wait(.16f);
            doors[f][d].sprite = ScreenKit.Art(good ? "q_kapi1" : "q_kapi2");
            if (good)
            {
                ScreenSound.Play("adim", .9f, 1 + f * .06f);
                Sparks.Flash(At(f, d), ScreenKit.Hex("FFE08A"), 220, .5f);
                Sparks.Twinkle(At(f, d), 60, ScreenKit.Hex("FFE8A0"), 10, 44);
                Moving = false;
                yield return After();
                yield break;
            }
            var skull = ScreenKit.Pic(doors[f][d].transform, "q_kuru", 0, 0, high * .66f, high * .66f);
            StartCoroutine(Over(.3f, t => { if (skull) skull.rectTransform.localScale = Vector3.one * ScreenKit.Back(t); }));
            ScreenSound.Play("kahkaha", .8f);
            Shake(14);
            yield return Close(false);
        }

        protected override IEnumerator Ending(bool won)
        {
            // Öbür kapıların ardı da görünür.
            for (int f = 0; f < TowerGame.Floors; f++)
                for (int d = 0; d < doors[f].Length; d++)
                {
                    if (G.Picked[f] == d) continue;
                    doors[f][d].sprite = ScreenKit.Art(G.Safe[f][d] ? "q_kapi1" : "q_kapi2");
                    doors[f][d].color = new Color(.55f, .55f, .65f, .75f);
                }
            yield return Wait(1.1f);
        }
    }

    // ---------- Yüksek mi alçak mı ----------

    internal sealed class HiLoScreen : StepScreen
    {
        protected override void Any() => Guess(Okey.Core.Casino.Cards.Rank(G.Card) < 7);
        RectTransform table, strip;
        RoundPic card;
        Tap high, low;
        int shown;
        readonly List<int> seen = new();
        HiLoGame G => (HiLoGame)Run;
        protected override string Hint => "Yüksek mi alçak mı?";
        protected override StepGame Deal() => new HiLoGame(Luck);

        protected override void BuildStage()
        {
            table = ScreenKit.Node(Stage, 0, 40, 10, 10);
            for (int i = 3; i >= 1; i--) CardPic(table, Closed, i * 4, i * 4, 330);
            shown = Luck.Next(52);
            card = CardPic(table, shown, 0, 0, 330);
            Tap Side(float x, string hex, Action a)
            {
                var b = ScreenKit.Btn(Stage, x, 40, 270, 200, "", ScreenKit.Hex(hex), a, 30, 30);
                ScreenKit.Rim(b.transform, new Color(1, 1, 1, .4f), 30, 3);
                return b;
            }
            low = Side(-330, "C8303E", () => Guess(false));
            high = Side(330, "1F8A5A", () => Guess(true));
            strip = ScreenKit.Node(Stage, 0, -H / 2 + 90, SW, 130, "Geçen kartlar");
        }

        protected override void BuildPanel()
        {
            base.BuildPanel();
            var t = Info(H / 2 - 220, 130, 18);
            t.text = "Sıradaki kart açık karttan yüksek mi, alçak mı? Eşitlik senden yana. As en küçük, papaz en büyüktür.";
            Second.gameObject.SetActive(true);
        }

        protected override void Extra()
        {
            if (!On || Moving) return;
            int old = G.Card;
            if (!G.Skip()) return;
            StartCoroutine(Turn(old, true, true));
        }

        protected override void Fresh()
        {
            seen.Clear();
            StartCoroutine(Flip(G.Card));
            PaintStrip();
        }

        protected override void Refresh()
        {
            base.Refresh();
            bool can = On && !Moving;
            void Side(Tap b, bool up)
            {
                b.Enabled = can;
                string chance = On && Run != null && !Run.Over ? $"\n<size=24>%{G.Chance(up) * 100:0.#}</size>\n<size=26><color=#FFE48A>{ScreenKit.Times(G.After(up))}</color></size>" : "";
                b.Label.text = (up ? "▲ YÜKSEK" : "▼ ALÇAK") + chance;
            }
            Side(high, true);
            Side(low, false);
            // Bir önceki yükseklikten ayrılınca not üstteki düğmeye taşınır.
            Face(Second, On ? $"Kartı geç ({G.Skips})" : "Kartı geç", "4A3FA8", can && G.Skips > 0);
        }

        void Guess(bool up)
        {
            if (!On || Moving) return;
            int old = G.Card;
            bool good = G.Guess(up);
            StartCoroutine(Turn(old, good, false));
        }

        IEnumerator Turn(int old, bool good, bool skipped)
        {
            Moving = true;
            Refresh();
            seen.Insert(0, old);
            PaintStrip();
            yield return Flip(G.Card);
            Moving = false;
            if (skipped) { Refresh(); yield break; }
            if (!good) { Shake(12); yield return Close(false); yield break; }
            ScreenSound.Play("adim", .9f, 1 + Mathf.Min(12, Run.Step) * .05f);
            Sparks.Twinkle(World(0, 40), 180, ScreenKit.Hex("8AF0A0"), 14, 50);
            yield return After();
        }

        IEnumerator Flip(int to)
        {
            ScreenSound.Play("kart");
            yield return Over(.13f, t => card.rectTransform.localScale = new Vector3(1 - t, 1 + t * .05f, 1));
            card.Show(Card(shown = to));
            yield return Over(.16f, t => card.rectTransform.localScale = new Vector3(t, 1.05f - t * .05f, 1));
        }

        void PaintStrip()
        {
            ScreenKit.Wipe(strip);
            for (int i = 0; i < seen.Count && i < 11; i++) CardPic(strip, seen[i], (i - Mathf.Min(10, seen.Count - 1) / 2f) * 96, 0, 122).color = new Color(1, 1, 1, 1 - i * .06f);
        }

        protected override IEnumerator Ending(bool won) { yield return Wait(.7f); }
    }

    // ---------- Penaltı ----------

    internal sealed class PenaltyScreen : StepScreen
    {
        protected override void Any() => Shoot(UnityEngine.Random.Range(0, 6));
        int level;
        Image ball, keeper;
        readonly Image[] aims = new Image[PenaltyGame.Corners];
        readonly Image[] score = new Image[PenaltyGame.Shots];
        Rect goal;
        static readonly Vector2 spot = new(0, -300);
        PenaltyGame G => (PenaltyGame)Run;
        protected override string Hint => "Bir köşe seç";
        protected override StepGame Deal() => new PenaltyGame(level, Luck);

        protected override void BuildStage()
        {
            // Kale oyun alanına ortalanır; ölçüler arka plan resmindeki direklerdir.
            float w = W + 40 + Side, h = w * 576 / 1024, up = 62;
            Backdrop.rectTransform.sizeDelta = new Vector2(w, h);
            Backdrop.rectTransform.anchoredPosition = new Vector2(Side / 2, up);
            goal = Rect.MinMaxRect(-.305f * w, -.352f * h + up, .312f * w, .058f * h + up);
            for (int i = 0; i < aims.Length; i++)
            {
                int k = i;
                var at = Corner(i);
                aims[i] = ScreenKit.Pic(Stage, "q_hedef", at.x, at.y, 104, 104);
                aims[i].raycastTarget = true;
                var tap = Tap.On(aims[i], () => Shoot(k), null);
                tap.Sound = null;
                tap.Hover = 1.18f;
            }
            keeper = ScreenKit.Pic(Stage, "q_kaleci0", goal.center.x, goal.yMin + 118, 210, 262);
            ball = ScreenKit.Pic(Stage, "q_futbol", spot.x, Mathf.Max(-H / 2 + 74, spot.y), 124, 124);
            var plate = ScreenKit.Plate(Stage, 0, H / 2 - 100, 420, 62, ScreenKit.Hex("07060FC8"), 24);
            for (int i = 0; i < score.Length; i++) score[i] = ScreenKit.Pic(plate.transform, "q_futbol", (i - 2) * 76, 0, 46, 46);
            foreach (var s in score) s.color = new Color(1, 1, 1, .22f);
        }

        Vector2 Corner(int i) => new(goal.xMin + goal.width * (i % 3 * .36f + .14f), goal.yMin + goal.height * (i < 3 ? .74f : .26f));
        Vector2 Home => new(spot.x, Mathf.Max(-H / 2 + 74, spot.y));

        protected override void BuildPanel()
        {
            base.BuildPanel();
            float y = Options("KALECİ", PenaltyGame.Names, H / 2 - 160, () => level, i => level = i, 1);
            Info(y - 2, 50, 17).text = "Beş gol turu bitirir. Kaleci iyileştikçe daha çok köşe kapanır.";
        }

        protected override void Fresh() { foreach (var s in score) s.color = new Color(1, 1, 1, .22f); Reset(); ScreenSound.Play("duduk", .6f); }

        void Reset()
        {
            ball.rectTransform.anchoredPosition = Home;
            ball.rectTransform.localScale = Vector3.one;
            keeper.sprite = ScreenKit.Art("q_kaleci0");
            keeper.rectTransform.anchoredPosition = new Vector2(goal.center.x, goal.yMin + 118);
            keeper.rectTransform.localRotation = Quaternion.identity;
            foreach (var a in aims) { a.gameObject.SetActive(true); a.color = Color.white; }
        }

        protected override void Update()
        {
            base.Update();
            if (Moving) return;
            float beat = .82f + .18f * Mathf.Sin(Time.unscaledTime * 4);
            foreach (var a in aims) a.color = On ? new Color(1, 1, 1, beat) : new Color(1, 1, 1, .4f);
            keeper.rectTransform.anchoredPosition = new Vector2(goal.center.x + Mathf.Sin(Time.unscaledTime * 1.7f) * 46, goal.yMin + 118 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.4f)) * 7);
        }

        void Shoot(int k)
        {
            if (Moving) return;
            if (!On) { Press(); if (!On) return; }
            bool good = G.Shoot(k);
            StartCoroutine(Fly(k, good));
        }

        IEnumerator Fly(int k, bool good)
        {
            Moving = true;
            Refresh();
            foreach (var a in aims) a.gameObject.SetActive(false);
            ScreenSound.Play("vurus");
            Vector2 from = Home, to = Corner(k), stand = keeper.rectTransform.anchoredPosition;
            // Kaleci kurtarıyorsa topa, kurtaramıyorsa kapattığı başka köşeye uzanır.
            int dive = k;
            if (good) for (int i = 0; i < 6; i++) { int c = (k + 3 + i) % 6; if (G.Covered[c]) { dive = c; break; } }
            Vector2 lean = Corner(dive);
            keeper.sprite = ScreenKit.Art("q_kaleci1");
            float turn = Mathf.Clamp((stand.x - lean.x) / goal.width * 150, -74, 74);
            yield return Over(.46f, t =>
            {
                float q = ScreenKit.Out(t);
                ball.rectTransform.anchoredPosition = Vector2.Lerp(from, to, q) + Vector2.up * 70 * Mathf.Sin(t * Mathf.PI);
                ball.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .5f, q);
                ball.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 900);
                keeper.rectTransform.anchoredPosition = Vector2.Lerp(stand, Vector2.Lerp(stand, lean - Vector2.up * 60, .82f), ScreenKit.InOut(t * 1.1f));
                keeper.rectTransform.localRotation = Quaternion.Euler(0, 0, turn * ScreenKit.InOut(t * 1.2f));
                if (t < 1) Sparks.Trail(ball.rectTransform.anchoredPosition + World(0, 0), new Color(1, 1, 1, .35f), 60);
            });
            if (good)
            {
                score[Run.Step - 1].color = Color.white;
                ScreenSound.Play("gol");
                Sparks.Confetti(W, H / 2, 40);
                Sparks.Wave(to + World(0, 0), Color.white, 260);
                Shake(6);
                Banner("GOL!", ScreenKit.Times(Run.Factor), Lime, 60, 1.1f);
                yield return Over(.5f, t => ball.rectTransform.anchoredPosition = to + Vector2.down * (to.y - goal.yMin - 34) * ScreenKit.Bounce(t));
                yield return Wait(.5f);
                Moving = false;
                Reset();
                yield return After();
                yield break;
            }
            ScreenSound.Play("direk", .5f);
            ScreenSound.Play("kacti");
            Sparks.Wave(to + World(0, 0), Rose, 220);
            Banner("KURTARDI", "Kaleci köşeyi bildi", Rose, 60, 1.4f);
            yield return Over(.45f, t => ball.rectTransform.anchoredPosition = Vector2.Lerp(to, new Vector2(to.x * .7f, -H / 2 + 60), ScreenKit.InOut(t)));
            yield return Close(false);
        }

        protected override IEnumerator Ending(bool won) { yield return Wait(won ? 1 : .7f); Reset(); }
    }

    // ---------- Yol geçen tavuk ----------

    internal sealed class ChickenScreen : StepScreen
    {
        protected override void Any() => Extra();
        const float Lane = 168, Kerb = 210;
        sealed class Car { public Image Pic; public int Lane; public float Y, Speed, Wait; public bool Halt; }
        int level;
        RectTransform road;
        Image bird;
        readonly List<Image> covers = new();
        readonly List<Text> tags = new();
        readonly List<Car> cars = new();
        float birdY, view;
        ChickenGame G => (ChickenGame)Run;
        protected override string Hint => "Karşıya geç";
        protected override StepGame Deal() => new ChickenGame(level, Luck);

        protected override void BuildStage() { road = ScreenKit.Node(Stage, 0, 0, 10, H, "Yol"); birdY = -40; }

        protected override void BuildPanel()
        {
            base.BuildPanel();
            float y = Options("ZORLUK", ChickenGame.Names, H / 2 - 160, () => level, i => { level = i; Lay(); }, 2);
            Info(y - 4, 50, 17).text = "Her şeritte araba gelebilir. Şeridi geçtikçe kazancın büyür.";
            Second.gameObject.SetActive(true);
            Second.Sound = null;
            Lay();
        }

        float LaneX(int step) => step == 0 ? -SW / 2 + Kerb * .55f : -SW / 2 + Kerb + (step - .5f) * Lane;

        void Lay()
        {
            ScreenKit.Wipe(road);
            covers.Clear();
            tags.Clear();
            cars.Clear();
            var sample = new ChickenGame(level, new Luck(3));
            int n = sample.Steps;
            float left = -SW / 2 + Kerb;
            ScreenKit.Plate(road, left + n * Lane / 2, 0, n * Lane, H, ScreenKit.Hex("3A3D4C"), 0);
            ScreenKit.Plate(road, left - 9, 0, 18, H, ScreenKit.Hex("C8CCD8"), 0);
            ScreenKit.Plate(road, left + n * Lane + 9, 0, 18, H, ScreenKit.Hex("C8CCD8"), 0);
            for (int i = 0; i < n; i++)
            {
                float x = left + (i + .5f) * Lane;
                if (i > 0) for (float y = -H / 2 + 40; y < H / 2; y += 92) ScreenKit.Plate(road, x - Lane / 2, y, 6, 50, new Color(1, 1, 1, .55f), 3);
                covers.Add(ScreenKit.Pic(road, "q_kapak", x, birdY, 118, 118));
                tags.Add(ScreenKit.Shade(ScreenKit.Txt(road, ScreenKit.Times(sample.FactorAt(i + 1)), x, birdY, 110, 40, 24, Color.white, heavy: true)));
                for (int k = 0; k < 1; k++)
                {
                    var c = new Car { Lane = i + 1, Y = UnityEngine.Random.Range(-H, H), Wait = UnityEngine.Random.value * 2, Speed = UnityEngine.Random.Range(420f, 720f) };
                    c.Pic = ScreenKit.Pic(road, "q_araba" + UnityEngine.Random.Range(0, 5), x, c.Y, 116, 232);
                    c.Pic.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                    cars.Add(c);
                }
            }
            bird = ScreenKit.Pic(road, "q_tavuk0", LaneX(0), birdY, 138, 138);
            view = 0;
            road.anchoredPosition = Vector2.zero;
        }

        protected override void Fresh() => Lay();

        protected override void Refresh()
        {
            base.Refresh();
            Face(Second, "GEÇ  ›", "2A8AE8", !Moving && !Bumped);
            for (int i = 0; i < covers.Count; i++)
            {
                bool done = On && Run != null && i < Run.Step;
                covers[i].sprite = ScreenKit.Art(done ? "q_altin" : "q_kapak");
                tags[i].gameObject.SetActive(!done);
                tags[i].color = On && Run != null && i == Run.Step ? Amber : Color.white;
            }
        }

        bool Bumped => On && Run != null && Run.Over;
        protected override void Extra() { if (Moving) return; if (!On) { Press(); if (!On) return; } StartCoroutine(Step()); }
        internal override void Hit() { if (!App.Popped) Extra(); }

        protected override void Update()
        {
            base.Update();
            if (!road || !bird) return;
            int step = On || Moving ? Run?.Step ?? 0 : 0;
            float to = -Mathf.Max(0, LaneX(step) - LaneX(0) - Lane * 1.4f);
            view = Mathf.Lerp(view, to, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
            road.anchoredPosition = new Vector2(view, 0);
            foreach (var c in cars)
            {
                if (c.Halt) { c.Y = Mathf.MoveTowards(c.Y, birdY + 236, c.Speed * Time.unscaledDeltaTime); }
                else if (c.Wait > 0) c.Wait -= Time.unscaledDeltaTime;
                else
                {
                    c.Y -= c.Speed * Time.unscaledDeltaTime;
                    // Tavuğun durduğu şeride yeni araba girmez; gelen araba önünde durur.
                    if (c.Y < -H / 2 - 160) { c.Y = H / 2 + 160; c.Wait = UnityEngine.Random.Range(.2f, 2.2f); }
                }
                c.Pic.rectTransform.anchoredPosition = new Vector2(LaneX(c.Lane), c.Y);
            }
        }

        new IEnumerator Step()
        {
            Moving = true;
            int lane = Run.Step + 1;
            bool good = G.Go();
            Refresh();
            var car = cars[lane - 1];
            if (good) { if (car.Y > birdY - 60 || car.Wait > 0) { car.Halt = true; if (car.Y < birdY + 236) car.Y = Mathf.Max(car.Y, birdY + 236); } }
            else { car.Halt = false; car.Wait = 99; car.Y = H / 2 + 200; }
            ScreenSound.Play("gidak", .6f, UnityEngine.Random.Range(.95f, 1.1f));
            Vector2 from = new(LaneX(lane - 1), birdY), to = new(LaneX(lane), birdY);
            yield return Over(.30f, t =>
            {
                bird.rectTransform.anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(t)) + Vector2.up * 52 * Mathf.Sin(t * Mathf.PI);
                bird.sprite = ScreenKit.Art(t < .5f ? "q_tavuk1" : "q_tavuk2");
            });
            bird.sprite = ScreenKit.Art("q_tavuk0");
            if (good)
            {
                ScreenSound.Play("adim", .8f, 1 + Mathf.Min(14, Run.Step) * .04f);
                Sparks.Twinkle(to + World(view, 0), 60, ScreenKit.Hex("FFE08A"), 8, 40);
                Moving = false;
                yield return After();
                yield break;
            }
            ScreenSound.Play("korna", .7f);
            float start = H / 2 + 200;
            yield return Over(.26f, t => car.Y = Mathf.Lerp(start, birdY + 40, t * t));
            ScreenSound.Play("ezil");
            Shake(24);
            bird.sprite = ScreenKit.Art("q_ezik");
            Sparks.Burst(to + World(view, 0), Color.white, 110, 20);
            for (int i = 0; i < 8; i++) Sparks.Smoke(to + World(view, 0), UnityEngine.Random.insideUnitCircle * 200, 80, 1);
            StartCoroutine(Over(.4f, t => car.Y = Mathf.Lerp(birdY + 40, -H / 2 - 260, t)));
            yield return Close(false);
        }

        protected override IEnumerator Ending(bool won)
        {
            yield return Wait(won ? 1 : 1.2f);
            Lay();
        }
    }
}
