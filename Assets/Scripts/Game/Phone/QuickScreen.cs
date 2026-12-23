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
            23 => on.AddComponent<BlackjackScreen>(),
            31 => on.AddComponent<KenoScreen>(),
            32 => on.AddComponent<CupsScreen>(),
            _ => on.AddComponent<RaceScreen>()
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
        Gloss goShine;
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
            Shiny.On(Panel, "l" + Id, 26, H / 2 - 76, 232, 116, 5);
            Tap music = null;
            Go = ScreenKit.Btn(Panel, 0, -H / 2 + 196, Side - 36, 84, "", ScreenKit.Hex("2FA84A"), Press, 28, 22);
            Go.Sound = null;
            goShine = Gloss.On(Go.transform, Side - 36, 84, 2.6f, .30f);
            Second = ScreenKit.Btn(Panel, 0, -H / 2 + 278, Side - 36, 60, "", ScreenKit.Hex("4A3FA8"), () => Extra(), 21, 18);
            Second.gameObject.SetActive(false);
            PurseBox(Panel, 0, -H / 2 + 46, Side - 36);
            BetBox(Panel, 0, -H / 2 + 112, Side - 36);
            BuildPanel();
            TopBar();
            music = ScreenKit.Btn(Root, -W / 2 + 46, H / 2 - 98, 56, 48, "♪", ScreenKit.Hex("0B0A1ED8"), () => { ScreenSound.MusicOn = !ScreenSound.MusicOn; music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f); }, 24, 18);
            music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f);
            Sparks = Sparks.On(Root);
            Sparks.Arrived = _ => CoinIn(PursePlate);
            Refresh();
        }

        protected override void Update()
        {
            base.Update();
            if (goShine.gameObject.activeSelf != Go.Enabled) goShine.gameObject.SetActive(Go.Enabled);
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
            // İki satırlı düğmeler daha yüksektir.
            float high = Array.Exists(names, n => n.Contains('\n')) ? 60 : 44, step = high + 6, first = high / 2 + 20;
            ScreenKit.Txt(Panel, title, 0, y, Side - 44, 26, 17, Soft, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                Tap b = null;
                b = ScreenKit.Btn(Panel, -(Side - 36) / 2 + (i % per + .5f) * w, y - first - i / per * step, w - 6, high, names[i], ScreenKit.Hex("2A2450"), () => { if (On) return; set(k); Refresh(); }, 18, 14);
                paint.Add(() => { b.Face.color = ScreenKit.Hex(get() == k ? "8A3AF0" : "2A2450"); b.Enabled = !On || get() == k; });
            }
            return y - first - (names.Length - 1) / per * step - high / 2 - 28;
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
                if (i == 0) Punch.Hit(p, .3f);
                // Eskiler bir yana kayar.
                else if (i % PastColumns != 0) StartCoroutine(Slide(p.rectTransform));
            }
        }

        static IEnumerator Slide(RectTransform r)
        {
            var to = r.anchoredPosition;
            for (float t = 0; t < 1 && r; t += Time.unscaledDeltaTime * 5) { r.anchoredPosition = to - new Vector2(94 * (1 - ScreenKit.Out(t)), 0); yield return null; }
            if (r) r.anchoredPosition = to;
        }

        /// <summary>Oyun alanının ortasında kısa sonuç yazısı.</summary>
        protected void Banner(string big, string small, Color color, float y = 0, float seconds = 1.5f)
        {
            var back = ScreenKit.Pic(Stage, "isin", 0, y, 900, 900);
            back.material = ScreenKit.Glow;
            var p = ScreenKit.Plate(Stage, 0, y, 520, 150, ScreenKit.Hex("0A0818EC"), 28);
            Gloss.On(p.transform, 520, 150, 1.2f, .26f);
            if (color == Lime || color == Amber) Sparks.Twinkle(World(0, y), 240, Color.Lerp(color, Color.white, .5f), 12, 50);
            ScreenKit.Rim(p.transform, color, 28, 4);
            if (BigNumber.Writes(big)) { var n = BigNumber.On(p.transform, 0, 24, 58, false, room: 470); n.Tint = color; n.Value = big; }
            else ScreenKit.Shade(ScreenKit.Txt(p.transform, big, 0, 22, 490, 70, 46, color, heavy: true));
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
                    back.color = new Color(color.r, color.g, color.b, .30f * g.alpha * Mathf.Clamp01(t * 5));
                    back.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 30);
                    yield return null;
                }
                Destroy(p.gameObject);
                Destroy(back.gameObject);
            }
        }

        /// <summary>Kazanç kutlaması; kazanç yoksa hiçbir şey yapmaz.</summary>
        protected IEnumerator Prize(long prize, int factor, float y = 0)
        {
            Hidden = 0;
            if (prize <= 0) yield break;
            ScreenSound.Play(factor >= 300 ? "kazan1" : factor >= 100 ? "kazan0" : "para", .9f);
            if (factor >= 100)
            {
                Sparks.Coins(new Vector2(Side / 2, y - 60), Mathf.Clamp(6 + factor / 60, 6, 40), 900, 50, .8f);
                Sparks.Fly(World(0, y), PurseAt, Mathf.Clamp(4 + factor / 80, 4, 22), 42, .25f);
                if (factor is >= 500 and < Big) for (int i = 0; i < 3; i++) Sparks.Firework(World((i - 1) * SW * .3f, H * (.18f + .1f * (i % 2))), i == 1 ? Amber : Lime, 170, 26);
                Air.Drive = 5;
            }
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
            string was = now.text;
            now.text = On ? ScreenKit.Times(Mathf.Max(100, Run.Factor)) : "–";
            if (On && Run.Step > 0 && was != now.text) { Punch.Hit(now, .4f); Punch.Hit(after, .2f); }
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

        protected override void Fresh()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i];
                ScreenKit.Wipe(t.transform);
                t.sprite = ScreenKit.Art("q_kapali");
                t.color = Color.white;
                // Kutular köşeden köşeye dalga gibi dizilir.
                StartCoroutine(Deal(t.rectTransform, (i % 5 + i / 5) * .035f));
            }
        }

        static IEnumerator Deal(RectTransform r, float wait)
        {
            for (float t = -wait; t < .3f; t += Time.unscaledDeltaTime) { r.localScale = Vector3.one * ScreenKit.Back(Mathf.Clamp01(t / .3f)); yield return null; }
            r.localScale = Vector3.one;
        }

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
                Sparks.Spray(At(k), Vector2.up, 3.14f, 12, 520, ScreenKit.Hex("8AF0FF"), 42);
                Sparks.Twinkle(At(k), cell * .45f, Color.white, 6, 44);
                StartCoroutine(After());
                return;
            }
            ScreenSound.Play("patlama");
            Shake(22);
            Sparks.Burst(At(k), ScreenKit.Hex("FF6A2A"), 120, 18);
            Sparks.Flash(At(k), ScreenKit.Hex("FFC080"), 500, .5f);
            Sparks.Wave(At(k), ScreenKit.Hex("FFB060"), 900, .7f);
            Sparks.Spray(At(k), Vector2.up, 3.14f, 34, 980, ScreenKit.Hex("FF8A3A"), 64);
            for (int i = 0; i < 6; i++) Sparks.Smoke(At(k), UnityEngine.Random.insideUnitCircle * 130, 120, 1.2f);
            StartCoroutine(Close(false));
        }

        Vector2 At(int k) => World((k % 5 - 2) * cell, (2 - k / 5) * cell - 18);

        void Reveal(int k, bool faint)
        {
            var tile = tiles[k];
            tile.sprite = ScreenKit.Art("q_acik");
            var halo = faint ? null : ScreenKit.Pic(tile.transform, "isin", 0, 0, cell * 1.7f, cell * 1.7f);
            if (halo) { halo.material = ScreenKit.Glow; halo.color = ScreenKit.Hex(G.Mine[k] ? "FF6A2A" : "5AE8F0", .5f); halo.gameObject.AddComponent<SlowTurn>().Speed = 30; }
            var p = ScreenKit.Pic(tile.transform, G.Mine[k] ? "q_mayin" : "q_elmas", 0, 0, cell * .7f, cell * .7f);
            if (faint) { p.color = new Color(.6f, .6f, .7f, .55f); p.rectTransform.sizeDelta *= .8f; }
            // Kutu kendi ekseninde döner, içindeki fırlar.
            StartCoroutine(Turn());
            IEnumerator Turn()
            {
                for (float t = 0; t < .3f && p; t += Time.unscaledDeltaTime)
                {
                    float q = t / .3f;
                    tile.rectTransform.localScale = new Vector3(Mathf.Abs(Mathf.Cos((1 - ScreenKit.Out(q)) * Mathf.PI * .5f)), 1 + .08f * Mathf.Sin(q * Mathf.PI), 1);
                    p.rectTransform.localScale = Vector3.one * ScreenKit.Back(q);
                    yield return null;
                }
                tile.rectTransform.localScale = Vector3.one;
                if (p) p.rectTransform.localScale = Vector3.one;
            }
        }

        protected override IEnumerator Ending(bool won)
        {
            // Kalanlar açılırken mayınlar sırayla patlar; kazanılınca elmaslar zıplar.
            for (int i = 0; i < tiles.Length; i++)
            {
                if (G.Opened[i]) { if (won) Punch.Hit(tiles[i], .3f); continue; }
                Reveal(i, true);
                if (!G.Mine[i]) continue;
                if (!won) { Sparks.Burst(At(i), ScreenKit.Hex("FF6A2A"), 50, 5); Sparks.Smoke(At(i), Vector2.up * 60, 70); ScreenSound.Play("dus", .4f, .7f); }
                yield return Wait(.035f);
            }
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
            // Arkadaki ay katların arasından çizgi çizgi görünmesin.
            var wall = ScreenKit.Plate(Stage, 0, 0, 790, H - 14, ScreenKit.Hex("0D0828FA"), 24);
            ScreenKit.Rim(wall.transform, ScreenKit.Hex("8A5AE8", .7f), 24, 4);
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
                if (now && lit != f) { lit = f; Punch.Hit(rows[f], .06f); }
                foreach (var d in doors[f]) if (d.sprite.name != "x") d.color = now || done || !On ? Color.white : new Color(.62f, .6f, .75f);
            }
        }

        int lit = -1;
        protected override void Fresh()
        {
            Raise();
            lit = -1;
            // Katlar aşağıdan yukarı dizilir.
            for (int f = 0; f < rows.Length; f++) StartCoroutine(Rise(rows[f].rectTransform, f * .04f));
        }

        static IEnumerator Rise(RectTransform r, float wait)
        {
            var to = r.anchoredPosition;
            for (float t = -wait; t < .28f && r; t += Time.unscaledDeltaTime) { float q = ScreenKit.Back(Mathf.Clamp01(t / .28f)); r.anchoredPosition = to - new Vector2(0, 60 * (1 - q)); r.localScale = new Vector3(.7f + .3f * q, q, 1); yield return null; }
            if (r) { r.anchoredPosition = to; r.localScale = Vector3.one; }
        }

        protected override void Refresh() { base.Refresh(); if (rows != null) Light(); }

        protected override void Update()
        {
            base.Update();
            if (rows == null || !On || Moving || Run == null || Run.Step >= rows.Length) return;
            // Sıradaki katın kapıları sırayla kıpırdar.
            float now = Time.unscaledTime;
            var line = doors[Run.Step];
            for (int d = 0; d < line.Length; d++) line[d].rectTransform.anchoredPosition = new Vector2(line[d].rectTransform.anchoredPosition.x, 3.5f * Mathf.Max(0, Mathf.Sin(now * 5 - d * .9f)));
            if (UnityEngine.Random.value < Time.unscaledDeltaTime * 7) Sparks.Twinkle(World(0, rows[Run.Step].rectTransform.anchoredPosition.y) + new Vector2(UnityEngine.Random.Range(-370f, 370f), 0), high * .4f, ScreenKit.Hex("D0A8FF"), 1, 34);
        }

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
            var door = doors[f][d].rectTransform;
            var stands = door.anchoredPosition;
            yield return Over(.2f, t => { door.anchoredPosition = stands + new Vector2(Mathf.Sin(t * 40) * 4 * (1 - t), 0); door.localScale = new Vector3(1 - .35f * t * t, 1, 1); });
            door.anchoredPosition = stands;
            door.localScale = Vector3.one;
            doors[f][d].sprite = ScreenKit.Art(good ? "q_kapi1" : "q_kapi2");
            Punch.Hit(door, .22f);
            if (good)
            {
                Sparks.Spray(At(f, d), Vector2.up, 3.14f, 16, 560, ScreenKit.Hex("FFE08A"), 44);
                Sparks.Wave(At(f, d), ScreenKit.Hex("FFE8A0"), 300);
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
            Shake(16);
            Sparks.Flash(At(f, d), ScreenKit.Hex("FF3A4A"), 420, .6f);
            Sparks.Wave(At(f, d), ScreenKit.Hex("FF5A5A"), 520, .7f);
            for (int i = 0; i < 6; i++) Sparks.Smoke(At(f, d), UnityEngine.Random.insideUnitCircle * 110, 80, 1.1f);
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
            if (!good)
            {
                Shake(14);
                Sparks.Wave(World(0, 40), Rose, 620, .7f);
                Sparks.Shed(World(0, 40), Rose, 18, 420, 26);
                StartCoroutine(Over(.5f, t => card.color = Color.Lerp(ScreenKit.Hex("FF8A94"), Color.white, t)));
                yield return Close(false);
                yield break;
            }
            Sparks.Wave(World(0, 40), Lime, 620, .6f);
            Sparks.Spray(World(0, 40), Vector2.up, 3.14f, 18, 760, Lime, 46);
            ScreenSound.Play("adim", .9f, 1 + Mathf.Min(12, Run.Step) * .05f);
            Sparks.Twinkle(World(0, 40), 180, ScreenKit.Hex("8AF0A0"), 14, 50);
            yield return After();
        }

        IEnumerator Flip(int to)
        {
            ScreenSound.Play("kart");
            // Kart desteden kalkar, havada döner, masaya vurur.
            var r = card.rectTransform;
            yield return Over(.17f, t => { r.localScale = new Vector3(1 - t, 1 + t * .14f, 1); r.anchoredPosition = new Vector2(0, 46 * ScreenKit.Out(t)); r.localRotation = Quaternion.Euler(0, 0, -7 * t); });
            card.Show(Card(shown = to));
            yield return Over(.20f, t => { r.localScale = new Vector3(ScreenKit.Out(t), 1.14f - t * .14f, 1); r.anchoredPosition = new Vector2(0, 46 * (1 - t * t)); r.localRotation = Quaternion.Euler(0, 0, -7 * (1 - t)); });
            Punch.Hit(table, .05f);
            Sparks.Spray(World(-60, -110), Vector2.left, .5f, 6, 420, new Color(.9f, .95f, 1), 30);
            Sparks.Spray(World(60, -110), Vector2.right, .5f, 6, 420, new Color(.9f, .95f, 1), 30);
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
        Image ball, keeper, shade;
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
            shade = ScreenKit.Plate(Stage, spot.x, Mathf.Max(-H / 2 + 74, spot.y) - 56, 108, 24, new Color(0, 0, 0, .42f), 12);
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
            shade.rectTransform.anchoredPosition = Home + Vector2.down * 56;
            shade.rectTransform.localScale = Vector3.one;
            shade.color = new Color(0, 0, 0, .42f);
            Stage.localScale = Vector3.one;
            keeper.sprite = ScreenKit.Art("q_kaleci0");
            keeper.rectTransform.anchoredPosition = new Vector2(goal.center.x, goal.yMin + 118);
            keeper.rectTransform.localRotation = Quaternion.identity;
            foreach (var a in aims) { a.gameObject.SetActive(true); a.color = Color.white; }
        }

        protected override void Update()
        {
            base.Update();
            // Tribünde fotoğraf makineleri çakar.
            if (UnityEngine.Random.value < Time.unscaledDeltaTime * 3.4f) Sparks.Flash(World(UnityEngine.Random.Range(-SW, SW) * .48f, UnityEngine.Random.Range(goal.yMax + 40, H / 2 - 10)), Color.white, 90, .16f);
            if (Moving) return;
            float beat = .82f + .18f * Mathf.Sin(Time.unscaledTime * 4);
            for (int i = 0; i < aims.Length; i++)
            {
                aims[i].color = On ? new Color(1, 1, 1, beat) : new Color(1, 1, 1, .4f);
                aims[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 26 + i * 40);
            }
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
            // Top gerilir, sonra fırlar.
            yield return Over(.12f, t => ball.rectTransform.localScale = new Vector3(1 + .16f * t, 1 - .18f * t, 1));
            ScreenSound.Play("vurus");
            Sparks.Spray(Home + World(0, -40), Vector2.up, 1.3f, 12, 460, ScreenKit.Hex("8AE07A"), 36);
            Sparks.Shed(Home + World(0, -50), ScreenKit.Hex("4AA84A"), 9, 300, 16);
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
                shade.rectTransform.anchoredPosition = Vector2.Lerp(Home + Vector2.down * 56, new Vector2(to.x, goal.yMin + 6), q);
                shade.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .5f, q);
                Stage.localScale = Vector3.one * (1 + .05f * ScreenKit.InOut(t));
                keeper.rectTransform.anchoredPosition = Vector2.Lerp(stand, Vector2.Lerp(stand, lean - Vector2.up * 60, .82f), ScreenKit.InOut(t * 1.1f));
                keeper.rectTransform.localRotation = Quaternion.Euler(0, 0, turn * ScreenKit.InOut(t * 1.2f));
                if (t < 1) { Sparks.Trail(ball.rectTransform.anchoredPosition + World(0, 0), new Color(1, 1, 1, .35f), 70); Sparks.Trail(ball.rectTransform.anchoredPosition + World(0, 0), ScreenKit.Hex("FFC84A", .5f), 44); }
            });
            if (good)
            {
                score[Run.Step - 1].color = Color.white;
                ScreenSound.Play("gol");
                Sparks.Confetti(W, H / 2, 40);
                Sparks.Wave(to + World(0, 0), Color.white, 260);
                Sparks.Wave(to + World(0, 0), Color.white, 440, .7f);
                Sparks.Spray(to + World(0, 0), Vector2.up, 3.14f, 22, 700, Color.white, 44);
                for (int i = 0; i < 2; i++) Sparks.Firework(World((i * 2 - 1) * SW * .34f, H * .30f), i == 0 ? Amber : Lime, 150, 24);
                for (int i = 0; i < 12; i++) Sparks.Flash(World(UnityEngine.Random.Range(-SW, SW) * .48f, UnityEngine.Random.Range(goal.yMax + 40, H / 2)), Color.white, 110, UnityEngine.Random.Range(.15f, .5f));
                Shake(8);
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
            Shake(9);
            Sparks.Spray(to + World(0, 0), Vector2.down, 1.2f, 16, 620, ScreenKit.Hex("FFD0A0"), 42);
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
        Image bird, shade;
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
                    // Farlar yolu aydınlatır.
                    var beam = QuadSheet.On(c.Pic.transform, ScreenKit.Tex("parca"), true, "Farlar");
                    beam.Begin();
                    for (int s = -1; s <= 1; s += 2) { beam.Add(s * 34, 150, 90, 190, QuadSheet.Cell(0, 4, 4), new Color(1, .93f, .7f, .30f)); beam.Add(s * 34, 104, 46, 46, QuadSheet.Cell(0, 4, 4), new Color(1, .97f, .85f, .9f)); }
                    beam.End();
                    cars.Add(c);
                }
            }
            shade = ScreenKit.Plate(road, LaneX(0), birdY - 54, 84, 24, new Color(0, 0, 0, .4f), 12);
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
                // Süspansiyon: araba giderken hafifçe sallanır, dururken öne yatar.
                bool rolls = !c.Halt && c.Wait <= 0 || c.Halt && c.Y > birdY + 240;
                c.Pic.rectTransform.anchoredPosition = new Vector2(LaneX(c.Lane) + (rolls ? Mathf.Sin(Time.unscaledTime * 17 + c.Lane) * 1.6f : 0), c.Y);
                if (rolls && UnityEngine.Random.value < Time.unscaledDeltaTime * 4) Sparks.Smoke(World(LaneX(c.Lane) + view + 28, c.Y + 124), new Vector2(0, 60), 26, .6f);
            }
            if (!Moving) { float idle = Mathf.Sin(Time.unscaledTime * 5); bird.rectTransform.localScale = new Vector3(1 - .02f * idle, 1 + .03f * idle, 1); }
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
            yield return Over(.09f, t => bird.rectTransform.localScale = new Vector3(1 + .18f * t, 1 - .24f * t, 1));
            Sparks.Smoke(from + World(view, -46), new Vector2(-60, 20), 40, .5f);
            yield return Over(.32f, t =>
            {
                float up = Mathf.Sin(t * Mathf.PI);
                bird.rectTransform.anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(t)) + Vector2.up * 78 * up;
                bird.rectTransform.localScale = new Vector3(1 - .08f * up, 1 + .16f * up, 1);
                bird.rectTransform.localRotation = Quaternion.Euler(0, 0, -12 * Mathf.Sin(t * Mathf.PI * 2));
                bird.sprite = ScreenKit.Art(t < .5f ? "q_tavuk1" : "q_tavuk2");
                shade.rectTransform.anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(t)) + Vector2.down * 54;
                shade.rectTransform.localScale = Vector3.one * (1 - .4f * up);
            });
            bird.sprite = ScreenKit.Art("q_tavuk0");
            bird.rectTransform.localRotation = Quaternion.identity;
            Sparks.Shed(to + World(view, 10), Color.white, 3, 130, 16);
            Sparks.Smoke(to + World(view - 30, -46), new Vector2(-70, 14), 36, .5f);
            Sparks.Smoke(to + World(view + 30, -46), new Vector2(70, 14), 36, .5f);
            StartCoroutine(Over(.18f, t => { float s = Mathf.Sin(t * Mathf.PI); bird.rectTransform.localScale = new Vector3(1 + .22f * s, 1 - .26f * s, 1); }));
            if (good)
            {
                ScreenSound.Play("adim", .8f, 1 + Mathf.Min(14, Run.Step) * .04f);
                Sparks.Twinkle(to + World(view, 0), 60, ScreenKit.Hex("FFE08A"), 8, 40);
                Sparks.Wave(to + World(view, 0), ScreenKit.Hex("FFD84A"), 260);
                Sparks.Spray(to + World(view, 0), Vector2.up, 3.14f, 12, 460, ScreenKit.Hex("FFD84A"), 38);
                Punch.Hit(covers[lane - 1], .3f);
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
            Sparks.Shed(to + World(view, 0), Color.white, 34, 620, 26);
            Sparks.Wave(to + World(view, 0), ScreenKit.Hex("FF8A6A"), 620, .6f);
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
