using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Okey.Game
{
    // ---------- Uçak ----------

    /// <summary>Çarpan büyürken uçak yükselir; uçup gitmeden çekilmek gerekir. Uçağın gideceği an tur başında bellidir.</summary>
    internal sealed class PlaneScreen : QuickScreen
    {
        internal override void Try(int round) { auto = round == 0 ? 0 : 1; Press(); if (round == 0) StartCoroutine(Out()); IEnumerator Out() { yield return new WaitForSecondsRealtime(3.5f); if (On && left == 0) Press(); } }
        static readonly int[] autos = { 0, 150, 200, 300, 500, 1000, 2500, 10000 };
        static readonly string[] rivals = { "Rıza", "Hatice", "Selim", "Nuri", "Gülay", "Hamdi", "Şükran", "İdris", "Feride", "Kenan", "Zeliha", "Tarık" };
        int auto, point, stake, left;
        float time;
        bool gone;
        QuadSheet curve, light, clouds, stars;
        readonly Vector3[] drift = new Vector3[52];        // yer ve yakınlık
        float speed;
        Image plane;
        BigNumber big;
        Color bigTone = Color.white;
        Text small;
        readonly List<(float at, string who)> others = new();

        protected override void BuildStage()
        {
            var sky = ScreenKit.Plate(Stage, 0, 0, SW, H, new Color(.05f, .02f, .16f, .42f), 0);
            sky.raycastTarget = false;
            for (int i = 1; i < 7; i++)
            {
                ScreenKit.Plate(Stage, 0, -H / 2 + 60 + i * (H - 120) / 7, SW - 80, 1.5f, new Color(1, 1, 1, .10f), 0);
                ScreenKit.Plate(Stage, -SW / 2 + 40 + i * (SW - 80) / 7, 0, 1.5f, H - 100, new Color(1, 1, 1, .07f), 0);
            }
            clouds = QuadSheet.On(Stage, ScreenKit.Tex("parca"));
            stars = QuadSheet.On(Stage, ScreenKit.Tex("parca"), true);
            for (int i = 0; i < drift.Length; i++) drift[i] = new Vector3(UnityEngine.Random.Range(-.6f, .6f) * SW, UnityEngine.Random.Range(-.6f, .6f) * H, UnityEngine.Random.Range(.35f, 1));
            curve = QuadSheet.On(Stage, ScreenKit.Tex("ekran"));
            light = QuadSheet.On(Stage, ScreenKit.Tex("parca"), true);
            plane = ScreenKit.Pic(Stage, "q_ucak", -SW / 2 + 120, -H / 2 + 90, 230, 130);
            big = BigNumber.On(Stage, 0, 84, 150, false, room: SW * .8f);
            big.Value = "1,00x";
            small = ScreenKit.Shade(ScreenKit.Txt(Stage, "Uçak pistte, bahsini koy", 0, -62, SW, 50, 30, Color.white, heavy: true), -3, .7f);
        }

        // Gökyüzü: bulutlar uçağın hızıyla geriye akar, hız arttıkça yıldızlar çizgiye döner.
        protected override void Update()
        {
            base.Update();
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            speed = Mathf.Lerp(speed, On ? 1 + Mathf.Min(5, time * .32f) : .22f, 1 - Mathf.Exp(-dt * 2.2f));
            var way = new Vector2(-1, -.42f);
            clouds.Begin();
            stars.Begin();
            for (int i = 0; i < drift.Length; i++)
            {
                ref var d = ref drift[i];
                bool cloud = i < 14;
                float v = (cloud ? 120 : 260) * d.z * speed * dt, edge = cloud ? 340 : 90;
                d.x += way.x * v;
                d.y += way.y * v;
                if (d.x < -SW / 2 - edge) d = new Vector3(SW / 2 + edge, UnityEngine.Random.Range(-.4f, .9f) * H, d.z);
                if (d.y < -H / 2 - edge) d = new Vector3(UnityEngine.Random.Range(-.3f, .6f) * SW, H / 2 + edge, d.z);
                if (cloud) clouds.Add(d.x, d.y, 560 * d.z, 300 * d.z, QuadSheet.Cell(4, 4, 4), new Color(.72f, .68f, 1, .16f * d.z), i);
                else
                {
                    float len = 5 + v / Mathf.Max(.001f, dt) * .055f * Mathf.Clamp01(speed - 1);
                    var at = new Vector2(d.x, d.y);
                    stars.Beam(at, at - way.normalized * len, 2.4f * d.z, new Color(.85f, .9f, 1, .25f + .45f * d.z));
                }
            }
            clouds.End();
            stars.End();
        }

        protected override void BuildPanel()
        {
            float y = Options("OTOMATİK ÇEKİL", Array.ConvertAll(autos, a => a == 0 ? "Kapalı" : (a / 100f).ToString("0.#", ScreenKit.Turkish) + "x"), H / 2 - 160, () => auto, i => auto = i, 4);
            Info(y - 10, 80, 17).text = "Çarpan büyürken istediğin an çekil. Uçak gözden kaybolursa bahis gider.";
        }

        protected override void Press()
        {
            if (On && left > 0) return;
            if (On) { Leave(PlaneGame.At(time)); return; }
            if (gone || !Take(Bet * 100L, Bet)) return;
            stake = Bet;
            point = PlaneGame.Point(Luck);
            left = 0;
            time = 0;
            On = true;
            others.Clear();
            for (int i = 0; i < 7; i++) others.Add((UnityEngine.Random.Range(1.3f, 16f) * UnityEngine.Random.Range(.3f, 1), rivals[UnityEngine.Random.Range(0, rivals.Length)]));
            others.Sort((a, b) => b.at.CompareTo(a.at));
            ScreenSound.Play("motor", .8f);
            ScreenSound.Hum("motor", .35f);
            small.text = "";
            Refresh();
            StartCoroutine(Fly());
        }

        void Leave(int factor)
        {
            if (!On || left > 0 || factor < 101) return;
            left = Math.Min(factor, point);
            long prize = PlaneGame.Prize(left, point, stake);
            Give(prize, left);
            StartCoroutine(Prize(prize, left, 268));
            ScreenSound.Play("cek");
            Refresh();
        }

        IEnumerator Fly()
        {
            float end = PlaneGame.Seconds(point);
            int last = 0;
            while (time < end)
            {
                // Çekildikten sonra uçuş hızla sonlanır.
                float speed = left > 0 ? 1 + 3 * Mathf.Clamp01((PlaneGame.At(time) - left) / 60f) + (time > 30 ? 6 : 0) : 1;
                time = Mathf.Min(end, time + Time.unscaledDeltaTime * speed);
                int now = Math.Min(point, PlaneGame.At(time));
                if (left == 0 && autos[auto] > 0 && now >= autos[auto] && autos[auto] <= point) Leave(autos[auto]);
                big.Value = ScreenKit.Times(now);
                big.Paint(bigTone = left > 0 ? Lime : Color.Lerp(Color.white, Amber, Mathf.Clamp01((now - 200) / 800f)));
                if (now / 100 != last) { last = now / 100; if (last > 1) { ScreenSound.Play("say", .5f, 1 + Mathf.Min(1, last * .04f)); big.transform.localScale = Vector3.one * 1.22f; Sparks.Wave(World(0, 70), bigTone, 620, .6f); } }
                big.transform.localScale = Vector3.Lerp(big.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 8);
                while (others.Count > 0 && others[^1].at < time)
                {
                    StartCoroutine(Gone(others[^1].who, now));
                    others.RemoveAt(others.Count - 1);
                }
                if (left == 0) Go.Label.text = $"ÇEKİL\n<size=24>{ScreenKit.Coins(Quick.Prize(Math.Max(100, now), stake))}</size>";
                Paint(1);
                yield return null;
            }
            ScreenSound.Hum(null);
            gone = true;
            bool won = left > 0;
            On = false;
            Past(ScreenKit.Times(point), point < 200 ? Rose : point < 1000 ? Lime : Amber);
            ScreenSound.Play(won ? "simsek" : "patlama", .45f);
            big.Paint(ScreenKit.Hex("FF6A7A"));
            big.Value = ScreenKit.Times(point);
            big.transform.localScale = Vector3.one * 1.3f;
            Sparks.Wave(World(0, 70), Rose, 900, .7f);
            if (!won) { Sparks.Flash(World(0, 0), new Color(1, .2f, .3f, .5f), SW * 1.4f, .45f, 0); Sparks.Spray(World(0, 70), Vector2.up, 3.14f, 26, 900, Rose, 54); }
            small.text = won ? $"Uçak gitti, sen {ScreenKit.Times(left)} çektin" : "UÇUP GİTTİ!";
            if (!won) Shake(14);
            Refresh();
            var from = plane.rectTransform.anchoredPosition;
            yield return Over(.5f, t =>
            {
                big.transform.localScale = Vector3.one * (1.3f - .3f * ScreenKit.Out(t));
                plane.rectTransform.anchoredPosition = from + new Vector2(SW, H * .7f) * t * t;
                plane.rectTransform.localScale = new Vector3(1 + .5f * t, 1 - .2f * t, 1);
                Sparks.Trail(plane.rectTransform.anchoredPosition + World(-90, -20), ScreenKit.Hex("FF9A3A", .8f), 90);
                Sparks.Trail(plane.rectTransform.anchoredPosition + World(-60, -10), new Color(1, 1, 1, .5f), 60);
                Paint(1 - t);
            });
            yield return Wait(.7f);
            gone = false;
            Refresh();
            // Uçak piste döner.
            if (On) yield break;
            curve.Clear();
            light.Clear();
            plane.rectTransform.localScale = Vector3.one;
            yield return Over(.45f, t => { if (!On) plane.rectTransform.anchoredPosition = new Vector2(-SW / 2 - 140 + 260 * ScreenKit.Out(t), -H / 2 + 90); });
        }

        IEnumerator Gone(string who, int factor)
        {
            var at = plane.rectTransform.anchoredPosition;
            var p = ScreenKit.Plate(Stage, at.x - 60, at.y - 60, 190, 38, new Color(.04f, .03f, .1f, .8f), 16);
            ScreenKit.Txt(p.transform, $"{who}  <color=#8AF0A0>{ScreenKit.Times(factor)}</color>", 0, 0, 180, 34, 18, Color.white, heavy: true);
            var g = p.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * .6f)
            {
                g.alpha = Mathf.Clamp01((1 - t) * 2);
                p.rectTransform.anchoredPosition = new Vector2(at.x - 60 - 120 * t, at.y - 60 - 150 * t);
                yield return null;
            }
            Destroy(p.gameObject);
        }

        // Eğri: yatayda zaman, dikeyde çarpan; uçak sağ üste yaklaşınca ölçek küçülür.
        void Paint(float alpha)
        {
            float x0 = -SW / 2 + 40, y0 = -H / 2 + 50, wide = SW - 300, tall = H - 260;
            float span = Mathf.Max(7, time), top = Mathf.Max(1.2f, Mathf.Exp(time * .11f) - 1);
            Vector2 On(float t) => new(x0 + wide * t / span, y0 + tall * Mathf.Pow((Mathf.Exp(t * .11f) - 1) / top, 1) * Mathf.Clamp01(.18f + time / 9));
            curve.Begin();
            light.Begin();
            const int n = 56;
            var solid = new Vector4(.45f, .45f, .55f, .55f);
            var last = On(0);
            // Çizginin rengi çarpanla ısınır; üstünden ışık akar.
            float heat = Mathf.Clamp01(time / 14), run = Mathf.Repeat(Time.unscaledTime * 1.1f, 1.25f);
            var tone = Color.Lerp(ScreenKit.Hex("FF4A6A"), ScreenKit.Hex("FFB03A"), heat);
            for (int i = 1; i <= n; i++)
            {
                var p = On(time * i / n);
                float w = p.x - last.x, mid = (p.y + last.y) / 2, near = Mathf.Clamp01(1 - Mathf.Abs(i / (float)n - run) * 9);
                curve.Add((p.x + last.x) / 2, (mid + y0) / 2, w + .8f, Mathf.Max(1, mid - y0), solid, new Color(tone.r, tone.g, tone.b, (.16f + .22f * i / n) * alpha));
                light.Beam(last, p, 24 + 16 * near, new Color(tone.r, tone.g, tone.b, .5f * alpha));
                light.Beam(last, p, 7 + 5 * near, new Color(1, .9f - .3f * (1 - near), .85f - .4f * (1 - near), alpha));
                last = p;
            }
            light.Add(last.x, last.y, 210, 210, QuadSheet.Cell(0, 4, 4), new Color(tone.r, tone.g, tone.b, .55f * alpha));
            curve.End();
            light.End();
            if (alpha < 1) return;
            plane.rectTransform.anchoredPosition = last + new Vector2(76, 26 + Mathf.Sin(Time.unscaledTime * 3) * 7);
            plane.rectTransform.localRotation = Quaternion.Euler(0, 0, 6 + Mathf.Sin(Time.unscaledTime * 2) * 3);
            if (UnityEngine.Random.value < Time.unscaledDeltaTime * 40) Sparks.Smoke(last + World(-30, 20), new Vector2(-180 - 60 * speed, -40), 46, .7f);
            if (UnityEngine.Random.value < Time.unscaledDeltaTime * 14 * speed) Sparks.Spray(last + World(-24, 16), new Vector2(-1, -.35f), .3f, 1, 520, tone, 46);
        }

        protected override void Refresh()
        {
            base.Refresh();
            if (!On) Face(Go, gone ? "Bekle…" : "UÇUR", gone ? "3A3560" : "2FA84A", !gone);
            else if (left > 0) Face(Go, "Çekildin", "3A3560", false);
            else Face(Go, "ÇEKİL", "F0901A");
        }

        internal override void Shut()
        {
            Hidden = 0;
            ScreenSound.Hum(null);
            if (!On || left > 0) return;
            On = false;
            int now = Math.Min(point, PlaneGame.At(time));
            if (now >= 101) Wallet.Win(Id, PlaneGame.Prize(now, point, stake), now);
        }
    }

    // ---------- Plinko ----------

    internal sealed class PlinkoScreen : QuickScreen
    {
        internal override void Try(int round) { for (int i = 0; i < 6; i++) Invoke(nameof(Press), i * .2f); Press(); }
        int size = 1, risk = 1, balls;
        float gap, top, nextAuto;
        bool auto;
        RectTransform bins;
        Image[] slots;
        QuadSheet pegs, glow;
        readonly List<(Vector2 at, float t)> hits = new();
        readonly List<RectTransform> flying = new();
        readonly List<(float x, float t, Color tone)> beams = new();
        bool lit;
        int Rows => PlinkoGame.RowChoices[size];

        protected override void BuildStage()
        {
            glow = QuadSheet.On(Stage, ScreenKit.Tex("parca"), true);
            pegs = QuadSheet.On(Stage, ScreenKit.Tex("q_civi"));
            bins = ScreenKit.Node(Stage, 0, 0, SW, H, "Gözler");
        }

        protected override void BuildPanel()
        {
            float y = Options("SIRA", Array.ConvertAll(PlinkoGame.RowChoices, r => r.ToString()), H / 2 - 160, () => size, i => { size = i; Lay(); });
            Options("RİSK", PlinkoGame.Names, y, () => risk, i => { risk = i; Lay(); });
            Second.gameObject.SetActive(true);
            Lay();
        }

        float X(int row, int right) => (right - row / 2f) * gap;
        float Y(int row) => top - row * gap * .86f;

        void Lay()
        {
            int n = Rows;
            gap = Mathf.Min((H - 200) / ((n + 1) * .86f), (SW - 80) / (n + 2f));
            top = H / 2 - 92;
            pegs.Begin();
            float d = Mathf.Clamp(gap * .26f, 10, 22);
            for (int r = 0; r < n; r++)
                for (int i = 0; i < r + 3; i++)
                    pegs.Add((i - (r + 2) / 2f) * gap, Y(r) - gap * .3f, d, d, new Vector4(0, 0, 1, 1), Color.white);
            pegs.End();
            ScreenKit.Wipe(bins);
            slots = new Image[n + 1];
            for (int i = 0; i <= n; i++)
            {
                int f = PlinkoGame.FactorAt(size, risk, i);
                float edge = Mathf.Abs(i - n / 2f) / (n / 2f);
                slots[i] = ScreenKit.Plate(bins, X(n, i), Y(n) - 14, gap - 6, 48, Color.Lerp(ScreenKit.Hex("FFC02B"), ScreenKit.Hex("E81E4A"), edge), 12, .3f);
                string text = f >= 1000 ? (f / 100).ToString("N0", ScreenKit.Turkish) : (f / 100f).ToString("0.#", ScreenKit.Turkish);
                ScreenKit.Shade(ScreenKit.Txt(slots[i].transform, text, 0, 0, gap - 4, 44, Mathf.Clamp((int)(gap * .30f), 13, 24), Color.white, heavy: true), -2, .5f);
            }
        }

        protected override void Press()
        {
            if (balls >= 30 || !Take(Bet * 100L, Bet)) return;
            On = true;
            balls++;
            var path = PlinkoGame.Drop(size, Luck);
            int factor = PlinkoGame.FactorAt(size, risk, PlinkoGame.Bin(path));
            long prize = Quick.Prize(factor, Bet);
            Hidden += prize;
            Give(prize, factor);
            Refresh();
            StartCoroutine(Fall(path, prize, factor));
        }

        protected override void Extra() { auto = !auto; nextAuto = 0; Refresh(); }
        internal override bool Halt() { if (!auto) return false; auto = false; Refresh(); return true; }

        IEnumerator Fall(bool[] path, long prize, int factor)
        {
            float side = Mathf.Clamp(gap * .46f, 18, 38);
            var ball = ScreenKit.Pic(Stage, "q_top", 0, H / 2, side, side);
            Vector2 at = new(UnityEngine.Random.Range(-6f, 6f), H / 2 + 10);
            flying.Add(ball.rectTransform);
            int right = 0;
            for (int r = 0; r <= path.Length; r++)
            {
                if (r > 0 && path[r - 1]) right++;
                bool last = r == path.Length;
                Vector2 from = at, to = new(X(r, right) + (last ? 0 : UnityEngine.Random.Range(-.06f, .06f) * gap), Y(r) + (last ? 0 : side * .28f));
                float hop = r == 0 ? 0 : gap * .30f, seconds = r == 0 ? .22f : .16f;
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
                {
                    float fall = r == 0 ? t * t : t * t * .55f + t * .45f;
                    ball.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(from.x, to.x, t), Mathf.Lerp(from.y, to.y, fall) + hop * Mathf.Sin(t * Mathf.PI) * (1 - t * .4f));
                    ball.rectTransform.localRotation = Quaternion.Euler(0, 0, -(to.x - from.x) * t * 5);
                    // Çiviye çarpınca ezilir, düşerken uzar.
                    float squash = r == 0 ? 0 : Mathf.Max(0, 1 - t * 4) * .28f;
                    ball.rectTransform.localScale = new Vector3(1 + squash - .06f * t, 1 - squash + .10f * t, 1);
                    yield return null;
                }
                at = to;
                if (!last) { hits.Add((to - new Vector2(0, gap * .3f + side * .28f), 1)); ScreenSound.Play("civi", .28f, .9f + r * .05f); if (balls < 8) Sparks.Spray(to + World(0, -side * .4f), Vector2.up, 1.2f, 3, gap * 4, ScreenKit.Hex("FFA8E0"), gap * .3f); }
            }
            int bin = right;
            flying.Remove(ball.rectTransform);
            Destroy(ball.gameObject);
            if (bin < slots.Length && slots[bin])
            {
                beams.Add((slots[bin].rectTransform.anchoredPosition.x, 1, slots[bin].color));
                Sparks.Spray(slots[bin].rectTransform.anchoredPosition + World(0, 20), Vector2.up, .7f, 8 + Mathf.Min(16, factor / 40), gap * 8, slots[bin].color, gap * .6f);
                Punch.Hit(slots[bin], .22f);
                if (factor >= 500) { Shake(6); Sparks.Fly(slots[bin].rectTransform.anchoredPosition + World(0, 0), PurseAt, Mathf.Clamp(factor / 100, 4, 20), 40); }
            }
            Hidden = Math.Max(0, Hidden - prize);
            balls--;
            On = balls > 0;
            Past(ScreenKit.Times(factor), factor >= 100 ? factor >= 500 ? Amber : Lime : Rose);
            ScreenSound.Play(factor >= 500 ? "kazan1" : factor >= 100 ? "elmas" : "dus", .6f, factor >= 100 ? 1 : .8f);
            if (bin < slots.Length && slots[bin])
            {
                var s = slots[bin].rectTransform;
                Sparks.Flash((Vector2)s.anchoredPosition + World(0, 0), slots[bin].color, gap * 2.4f);
                if (factor >= 300) { Sparks.Coins((Vector2)s.anchoredPosition + World(0, 0), Mathf.Clamp(factor / 60, 5, 40), 900); Rise(World(s.anchoredPosition.x, s.anchoredPosition.y + 70), ScreenKit.Coins(prize), 54); }
                StartCoroutine(Over(.24f, t => { if (s) s.anchoredPosition = new Vector2(s.anchoredPosition.x, Y(Rows) - 14 - 14 * Mathf.Sin(t * Mathf.PI)); }));
            }
            if (factor >= Big && balls == 0) yield return Celebrate(prize, factor);
            Refresh();
        }

        protected override void Update()
        {
            base.Update();
            if (auto && Time.unscaledTime > nextAuto)
            {
                nextAuto = Time.unscaledTime + .42f;
                if (balls < 30) { int before = balls; Press(); if (balls == before) { auto = false; Refresh(); } }
            }
            if (hits.Count + flying.Count + beams.Count == 0) { if (lit) { glow.Clear(); lit = false; } return; }
            lit = true;
            glow.Begin();
            // Topların ışığı ve gözden yükselen ışık sütunu
            foreach (var b in flying)
            {
                var p = b.anchoredPosition;
                glow.Add(p.x, p.y, gap * 1.5f, gap * 1.5f, QuadSheet.Cell(0, 4, 4), new Color(1, .45f, .75f, .55f));
                if (UnityEngine.Random.value < Time.unscaledDeltaTime * 30) Sparks.Trail(p + World(0, 0), new Color(1, .55f, .8f, .5f), gap * .5f);
            }
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                var (x, t, tone) = beams[i];
                var foot = new Vector2(x, Y(Rows));
                glow.Beam(foot, foot + Vector2.up * H * .42f * (1.3f - t * .3f), gap * .8f, new Color(tone.r, tone.g, tone.b, t * .5f));
                t -= Time.unscaledDeltaTime * 2.4f;
                if (t <= 0) beams.RemoveAt(i); else beams[i] = (x, t, tone);
            }
            for (int i = hits.Count - 1; i >= 0; i--)
            {
                var (at, t) = hits[i];
                glow.Add(at.x, at.y, gap * (1.4f - t * .5f), gap * (1.4f - t * .5f), QuadSheet.Cell(0, 4, 4), new Color(1, .6f, .85f, t));
                t -= Time.unscaledDeltaTime * 4;
                if (t <= 0) hits.RemoveAt(i); else hits[i] = (at, t);
            }
            glow.End();
        }

        protected override void Refresh()
        {
            base.Refresh();
            Face(Go, "TOPU BIRAK", "2FA84A", balls < 30);
            Face(Second, auto ? "Otomatiği durdur" : "Otomatik bırak", auto ? "C8303E" : "4A3FA8");
        }

        internal override void Shut() { auto = false; Hidden = 0; }
    }

    // ---------- Zar ----------

    /// <summary>Çubuğa basılan ya da sürüklenen yeri 0-1 arasında bildirir.</summary>
    internal sealed class DragBar : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        internal Action<Vector2> Moved;
        void Tell(PointerEventData e)
        {
            var r = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) Moved?.Invoke(p);
        }
        public void OnPointerDown(PointerEventData e) => Tell(e);
        public void OnDrag(PointerEventData e) => Tell(e);
    }

    internal sealed class DiceScreen : QuickScreen
    {
        int chance = 48;
        bool under = true;
        float bar;
        RectTransform track, low, high, knob, mark;
        BigNumber number;
        Text facts, markText;
        Image dice;
        bool rolling;

        protected override void BuildStage()
        {
            dice = ScreenKit.Pic(Stage, "q_zar", 0, 240, 176, 176);
            number = BigNumber.On(Stage, 0, 104, 112, false);
            number.Value = "50,00";
            bar = SW - 200;
            var box = ScreenKit.Plate(Stage, 0, -90, bar + 70, 92, ScreenKit.Hex("05040CC8"), 40);
            ScreenKit.Rim(box.transform, new Color(1, 1, 1, .25f), 40, 3);
            box.raycastTarget = true;
            track = ScreenKit.Node(box.transform, 0, 0, bar, 26);
            low = ScreenKit.Plate(track, 0, 0, 10, 26, ScreenKit.Hex("2FC85A"), 13).rectTransform;
            high = ScreenKit.Plate(track, 0, 0, 10, 26, ScreenKit.Hex("E83A4A"), 13).rectTransform;
            knob = ScreenKit.Plate(track, 0, 0, 40, 62, Color.white, 14, .15f).rectTransform;
            ScreenKit.Txt(knob, "≡", 0, 0, 40, 50, 30, ScreenKit.Hex("5A5478"), heavy: true);
            for (int i = 0; i <= 4; i++) ScreenKit.Txt(Stage, (i * 25).ToString(), -bar / 2 + bar * i / 4, -158, 80, 30, 20, Soft, heavy: true);
            mark = ScreenKit.Node(track, 0, 0, 10, 10);
            ScreenKit.Pic(mark, "q_ok", 0, 54, 46, 46);
            var tag = ScreenKit.Plate(mark, 0, 96, 106, 36, ScreenKit.Hex("0A0818F0"), 16);
            markText = ScreenKit.Txt(tag.transform, "", 0, 0, 104, 36, 23, Color.white, heavy: true);
            mark.gameObject.SetActive(false);
            box.gameObject.AddComponent<DragBar>().Moved = p =>
            {
                if (rolling) return;
                float at = Mathf.Clamp01(p.x / bar + .5f) * 100;
                Set(Mathf.RoundToInt(under ? at : 100 - at));
            };
            facts = ScreenKit.Shade(ScreenKit.Txt(Stage, "", 0, -236, SW, 80, 27, Color.white, heavy: true));
        }

        protected override void BuildPanel()
        {
            float y = Options("ZAR NEREYE GELSİN?", new[] { "Altında", "Üstünde" }, H / 2 - 160, () => under ? 0 : 1, i => under = i == 0);
            int[] quick = { 10, 25, 50, 75, 90 };
            Options("KAZANMA ŞANSI", Array.ConvertAll(quick, q => "%" + q), y, () => Array.IndexOf(quick, chance), i => Set(quick[i]));
        }

        void Set(int c)
        {
            c = Mathf.Clamp(c, DiceGame.MinChance, DiceGame.MaxChance);
            if (c == chance) return;
            chance = c;
            ScreenSound.Play("cita", .3f, .8f + c * .006f);
            Refresh();
        }

        protected override void Refresh()
        {
            base.Refresh();
            Face(Go, "ZARI AT", "2FA84A", !rolling);
            if (!track) return;
            float cut = under ? chance : 100 - chance, x = (cut / 100 - .5f) * bar;
            void Part(RectTransform r, float a, float b, bool good) { r.anchoredPosition = new Vector2((a + b) / 2, 0); r.sizeDelta = new Vector2(Mathf.Max(6, b - a - 4), 26); r.GetComponent<Image>().color = ScreenKit.Hex(good ? "2FC85A" : "E83A4A"); }
            Part(low, -bar / 2, x, under);
            Part(high, x, bar / 2, !under);
            knob.anchoredPosition = new Vector2(x, 0);
            int f = DiceGame.Factor(chance);
            facts.text = $"Zar <color=#FFD873>{(under ? chance : 100 - chance)}</color> sayısının {(under ? "altında" : "üstünde")} gelirse kazanırsın\n<size=24>Şans <color=#FFD873>%{chance}</color>    Çarpan <color=#8AF0A0>{ScreenKit.Times(f)}</color>    Kazanç <color=#8AF0A0>{ScreenKit.Coins(Quick.Prize(f, Bet))}</color></size>";
        }

        internal override bool Busy => rolling;

        protected override void Press()
        {
            if (rolling || !Take(Bet * 100L, Bet)) return;
            StartCoroutine(Roll());
        }

        IEnumerator Roll()
        {
            rolling = On = true;
            int roll = DiceGame.Roll(Luck), factor = DiceGame.Factor(chance);
            bool won = DiceGame.Wins(roll, chance, under);
            long prize = won ? Quick.Prize(factor, Bet) : 0;
            Hidden = prize;
            Give(prize, won ? factor : 0);
            Refresh();
            mark.gameObject.SetActive(true);
            float from = mark.anchoredPosition.x, to = (roll / 10000f - .5f) * bar;
            ScreenSound.Play("zar");
            int tick = 0;
            number.Paint(Color.white);
            markText.color = Color.white;
            bool half = false;
            yield return Over(.74f, t =>
            {
                float q = ScreenKit.Out(t), up = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2)) * (1 - t), press = Mathf.Max(0, 1 - Mathf.Abs(t - .5f) * 14);
                dice.rectTransform.localRotation = Quaternion.Euler(0, 0, 900 * q);
                dice.rectTransform.anchoredPosition = new Vector2(-150 * Mathf.Sin(q * Mathf.PI), 240 + 96 * up);
                dice.rectTransform.localScale = new Vector3(1 + .22f * press, 1 - .26f * press, 1);
                if (!half && t > .5f) { half = true; Sparks.Spray(dice.rectTransform.anchoredPosition + World(0, -80), Vector2.up, 1.4f, 10, 460, new Color(.9f, .95f, 1), 36); }
                if (t < .8f) Sparks.Trail(mark.anchoredPosition + World(0, -90), new Color(1, 1, 1, .4f), 54);
                mark.anchoredPosition = new Vector2(Mathf.Lerp(from, to, q), 0);
                int show = t >= 1 ? roll : (roll + (tick++ * 1873)) % 10000;
                number.Value = markText.text = (show / 100f).ToString("0.00", ScreenKit.Turkish);
            });
            markText.color = won ? Lime : Rose;
            number.Paint(won ? Lime : ScreenKit.Hex("FF7A88"));
            Punch.Hit(number, .22f);
            Punch.Hit(mark, .4f);
            Punch.Hit(dice, .14f);
            var spotAt = mark.anchoredPosition + World(0, -90);
            Sparks.Spray(spotAt, Vector2.up, 3.14f, 18, 620, won ? Lime : Rose, 44);
            Sparks.Wave(spotAt, won ? Lime : Rose, 260);
            Past((roll / 100f).ToString("0.00", ScreenKit.Turkish), won ? Lime : Rose);
            if (won) Sparks.Wave(World(0, 40), Lime, 460);
            else { ScreenSound.Play("kaybet", .6f); Shake(5); }
            On = false;
            if (won) { Hidden = 0; Sparks.Coins(World(0, -60), Mathf.Clamp(6 + factor / 80, 6, 40), 900); Sparks.Fly(spotAt, PurseAt, Mathf.Clamp(4 + factor / 80, 4, 20), 42, .1f); ScreenSound.Play("kazan0"); Rise(World(Mathf.Min(370, SW * .32f), 236), "+" + ScreenKit.Coins(prize), 60); if (factor >= Big) yield return Celebrate(prize, factor); }
            else yield return Wait(.12f);
            rolling = false;
            Refresh();
        }

        internal override void Shut() => Hidden = 0;
    }

    // ---------- Kazı kazan ----------

    internal sealed class ScratchScreen : QuickScreen
    {
        internal override void Try(int round) { Press(); StartCoroutine(Hand()); IEnumerator Hand() { for (int k = 0; k < 40; k++) { Rub(new Vector2(-cell * 1.4f + (k % 10) * cell * .3f, cell * 1.4f - k / 10 * cell * .3f)); yield return null; } yield return new WaitForSecondsRealtime(1); if (On && opened < 9) Press(); } }
        const int Px = 128;                                // kutu başına kaplama çözünürlüğü
        float cell;
        RectTransform card;
        readonly RectTransform[] boxes = new RectTransform[9];
        readonly RawImage[] foils = new RawImage[9];
        readonly Texture2D[] coats = new Texture2D[9];
        readonly Color32[][] pixels = new Color32[9][];
        readonly int[] gone = new int[9];
        static Color32[] silver;
        int[] ticket;
        long prize;
        int stake, opened;
        Vector2 last;
        float heard;
        RectTransform table;

        protected override void BuildStage()
        {
            cell = Mathf.Min(190, (H - 190) / 3);
            float w = cell * 3 + 60;
            card = ScreenKit.Plate(Stage, -130, -18, w, cell * 3 + 140, ScreenKit.Hex("C8182E"), 30, .35f).rectTransform;
            ScreenKit.Rim(card, ScreenKit.Hex("FFD873"), 30, 6);
            ScreenKit.Shade(ScreenKit.Txt(card, "ÜÇ AYNI KAZANDIRIR", 0, cell * 1.5f + 36, w - 40, 50, 34, ScreenKit.Hex("FFE48A"), heavy: true), -3, .6f);
            for (int i = 0; i < 9; i++)
            {
                var b = ScreenKit.Plate(card, (i % 3 - 1) * (cell + 6), (1 - i / 3) * (cell + 6) - 30, cell, cell, ScreenKit.Hex("FFF6E0"), 18);
                boxes[i] = b.rectTransform;
                foils[i] = ScreenKit.Node(card, b.rectTransform.anchoredPosition.x, b.rectTransform.anchoredPosition.y, cell, cell, "Kaplama").gameObject.AddComponent<RawImage>();
                coats[i] = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                foils[i].texture = coats[i];
                foils[i].raycastTarget = false;
            }
            // Kartın üstündeki görünmez alan kazımayı dinler.
            var pad = ScreenKit.Node(card, 0, -30, cell * 3 + 20, cell * 3 + 20, "Kazıma").gameObject.AddComponent<Image>();
            pad.color = Color.clear;
            pad.gameObject.AddComponent<DragBar>().Moved = Rub;
            Gloss.On(card, w, cell * 3 + 140, 3.4f, .22f);
            LightRing.On(card, w + 6, cell * 3 + 146, 30, Amber, 44, 10);
            table = ScreenKit.Plate(Stage, SW / 2 - 156, -18, 268, cell * 3 + 140, ScreenKit.Hex("140A2AE0"), 26).rectTransform;
            ScreenKit.Rim(table, new Color(1, 1, 1, .2f), 26, 2);
            Coat();
        }

        protected override void BuildPanel() => Info(H / 2 - 230, 150, 19).text = "Bileti al, parmağınla ya da fareyle kazı. Dokuz kutuda aynı ödülden üç tane çıkarsa o ödül senin.";

        // Gümüş kaplama: ince çizgili, benekli; her yeni bilette tazelenir.
        void Coat()
        {
            if (silver == null)
            {
                silver = new Color32[Px * Px];
                var r = new System.Random(7);
                for (int y = 0; y < Px; y++)
                    for (int x = 0; x < Px; x++)
                    {
                        float v = .70f + .10f * Mathf.Sin((x + y) * .11f) + (float)r.NextDouble() * .07f + ((x + y) / 8 % 2 == 0 ? .04f : 0);
                        float ex = Mathf.Max(0, Mathf.Abs(x - 63.5f) - 46), ey = Mathf.Max(0, Mathf.Abs(y - 63.5f) - 46), corner = Mathf.Clamp01(18.5f - Mathf.Sqrt(ex * ex + ey * ey));
                        float ring = Mathf.Abs(Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)) - 30);
                        if (ring < 3) v -= .12f;
                        silver[y * Px + x] = new Color(v, v, v * 1.05f, corner);
                    }
            }
            for (int i = 0; i < 9; i++)
            {
                pixels[i] = (Color32[])silver.Clone();
                coats[i].SetPixels32(pixels[i]);
                coats[i].Apply(false);
                foils[i].color = Color.white;
                gone[i] = 0;
            }
        }

        protected override void Refresh()
        {
            base.Refresh();
            Face(Go, On ? "HEPSİNİ AÇ" : "BİLET AL", On ? "F0901A" : "2FA84A", opened < 9);
            if (!table) return;
            ScreenKit.Wipe(table);
            float h = table.sizeDelta.y, row = (h - 70) / 7;
            ScreenKit.Txt(table, "ÖDÜLLER", 0, h / 2 - 32, 240, 40, 24, Amber, heavy: true);
            for (int i = 0; i < 7; i++)
            {
                int k = 6 - i;
                float y = h / 2 - 62 - (i + .5f) * row;
                Sign(table, k, -92, y, row * .78f);
                ScreenKit.Txt(table, ScreenKit.Cash((long)ScratchGame.Prizes[k] * (On ? stake : Bet)), 42, y, 170, row, 23, Color.white, TextAnchor.MiddleLeft, true);
            }
        }

        // Ödül simgeleri: altın, hediye, elmas...
        static readonly string[] art = { "q_civi", "q_top", "q_cip", "q_hediye2", "q_elmas", "q_altin", "q_kilit" };
        static void Sign(Transform p, int k, float x, float y, float s) => ScreenKit.Pic(p, art[k], x, y, s, s);

        protected override void Press()
        {
            if (On) { StartCoroutine(OpenAll()); return; }
            if (!Take(Bet * 100L, Bet)) return;
            stake = Bet;
            On = true;
            opened = 0;
            ticket = ScratchGame.Ticket(Luck);
            int factor = ScratchGame.Factor(ticket);
            Hidden = prize = Quick.Prize(factor, stake);
            Give(prize, factor);
            Coat();
            for (int i = 0; i < 9; i++)
            {
                ScreenKit.Wipe(boxes[i]);
                boxes[i].GetComponent<Image>().color = ScreenKit.Hex("FFF6E0");
                Sign(boxes[i], ticket[i], 0, cell * .12f, cell * .56f);
                ScreenKit.Txt(boxes[i], ScreenKit.Cash((long)ScratchGame.Prizes[ticket[i]] * stake), 0, -cell * .34f, cell - 10, 40, Mathf.RoundToInt(cell * .15f), ScreenKit.Hex("5A1020"), heavy: true);
            }
            ScreenSound.Play("ac");
            // Yeni bilet yukarıdan kayıp masaya oturur.
            StartCoroutine(Over(.42f, t => { float q = ScreenKit.Back(t); card.localScale = Vector3.one * (.86f + .14f * q); card.anchoredPosition = new Vector2(-130, -18 + 260 * (1 - q)); card.localRotation = Quaternion.Euler(0, 0, 7 * (1 - q)); }));
            last = new Vector2(9999, 0);
            Refresh();
        }

        void Rub(Vector2 at)
        {
            if (!On || opened == 9) { if (!On && opened == 0) Press(); return; }
            // İki dokunuş arası da kazınır.
            if ((at - last).sqrMagnitude > 200 * 200) last = at;
            int n = Mathf.Max(1, Mathf.CeilToInt((at - last).magnitude / 12));
            var touched = new HashSet<int>();
            for (int k = 1; k <= n; k++)
            {
                var p = Vector2.Lerp(last, at, k / (float)n);
                for (int i = 0; i < 9; i++)
                {
                    var c = boxes[i].anchoredPosition + new Vector2(0, 30);
                    if (Mathf.Abs(p.x - c.x) > cell * .7f || Mathf.Abs(p.y - c.y) > cell * .7f || gone[i] < 0) continue;
                    Erase(i, (p - c) / cell + Vector2.one * .5f);
                    touched.Add(i);
                }
            }
            last = at;
            foreach (int i in touched) { coats[i].SetPixels32(pixels[i]); coats[i].Apply(false); if (gone[i] > Px * Px * .5f) Clean(i); }
            if (touched.Count > 0 && Time.unscaledTime > heard) { heard = Time.unscaledTime + .09f; ScreenSound.Play("kazi", .5f, UnityEngine.Random.Range(.9f, 1.15f)); }
            if (touched.Count > 0) { Sparks.Shed(at + card.anchoredPosition + World(0, -30), new Color(.82f, .82f, .88f), 3, 210, 13); Sparks.Spray(at + card.anchoredPosition + World(0, -30), Vector2.up, 1.6f, 1, 300, Color.white, 26); }
        }

        void Erase(int i, Vector2 uv)
        {
            const float r = Px * .17f;
            int cx = (int)(uv.x * Px), cy = (int)(uv.y * Px);
            for (int y = Mathf.Max(0, cy - (int)r); y < Mathf.Min(Px, cy + (int)r); y++)
                for (int x = Mathf.Max(0, cx - (int)r); x < Mathf.Min(Px, cx + (int)r); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > r) continue;
                    ref var p = ref pixels[i][y * Px + x];
                    byte a = (byte)(255 * Mathf.Clamp01((d - r + 5) / 5));
                    if (p.a <= a) continue;
                    if (p.a > 20 && a <= 20) gone[i]++;
                    p.a = a;
                }
        }

        void Clean(int i)
        {
            if (gone[i] < 0) return;
            gone[i] = -1;
            opened++;
            ScreenSound.Play("sacilim" + Mathf.Min(4, ticket[i] / 2 + (Twin(i) ? 1 : 0)), .5f);
            var f = foils[i];
            StartCoroutine(Over(.25f, t => { if (f) { f.color = new Color(1, 1, 1, 1 - t); f.rectTransform.localScale = Vector3.one * (1 + .22f * t); } }));
            StartCoroutine(Over(.3f, t => { if (f && t >= 1) f.rectTransform.localScale = Vector3.one; }));
            var mid = boxes[i].anchoredPosition + card.anchoredPosition + World(0, 0);
            Sparks.Shed(mid, new Color(.82f, .82f, .88f), 10, 300, 18);
            Punch.Hit(boxes[i], .16f);
            // Aynısı ikinci kez çıkınca ikisi birden parlar.
            if (Twin(i)) for (int j = 0; j < 9; j++) if (gone[j] < 0 && ticket[j] == ticket[i]) { Punch.Hit(boxes[j], .2f); Sparks.Twinkle(boxes[j].anchoredPosition + card.anchoredPosition + World(0, 0), cell * .4f, ScreenKit.Hex("FFE08A"), 7, 46); }
            if (opened == 9) StartCoroutine(Finish());
        }

        // Açılmışlar arasında bununla aynı ödülden var mı?
        bool Twin(int i) { for (int j = 0; j < 9; j++) if (j != i && gone[j] < 0 && ticket[j] == ticket[i]) return true; return false; }

        IEnumerator OpenAll()
        {
            for (int i = 0; i < 9; i++) if (gone[i] >= 0) { Clean(i); yield return Wait(.09f); }
        }

        IEnumerator Finish()
        {
            Refresh();
            yield return Wait(.35f);
            int won = ScratchGame.Won(ticket);
            Past(won < 0 ? "0" : ScreenKit.Cash((long)ScratchGame.Prizes[won] * stake), won < 0 ? Rose : Lime);
            if (won >= 0)
            {
                for (int i = 0; i < 9; i++)
                {
                    if (ticket[i] != won) continue;
                    boxes[i].GetComponent<Image>().color = ScreenKit.Hex("FFD84A");
                    var at = boxes[i].anchoredPosition + card.anchoredPosition + World(0, 0);
                    Sparks.Flash(at, ScreenKit.Hex("FFE08A"), cell * 2);
                    Sparks.Burst(at, ScreenKit.Hex("FFC72B"), 80, 8);
                    Sparks.Fly(at, PurseAt, 5, 44, .3f);
                    var b = boxes[i];
                    StartCoroutine(Over(.7f, t => b.localScale = Vector3.one * (1 + .12f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2)))));
                }
                yield return Wait(.5f);
                yield return Prize(prize, ScratchGame.Prizes[won] * 100);
            }
            else { ScreenSound.Play("kaybet", .7f); Banner("Bu sefer olmadı", "Üç aynı ödül çıkmadı", Rose, 0, 1.2f); yield return Wait(.6f); }
            On = false;
            opened = 0;
            Refresh();
        }

        internal override void Shut() => Hidden = 0;
        void OnDestroy() { foreach (var t in coats) if (t) Destroy(t); }
    }

    // ---------- Çarkıfelek ----------

    internal sealed class WheelScreen : QuickScreen
    {
        internal override void Try(int round) { for (int k = 0; k < WheelGame.Kinds; k++) Put(k); Press(); if (gift < 0) StartCoroutine(Pick()); IEnumerator Pick() { yield return new WaitForSecondsRealtime(11); if (gift < 0) gift = 1; } }
        static readonly Color[] tones = { ScreenKit.Hex("2A8AF0"), ScreenKit.Hex("F2B81E"), ScreenKit.Hex("2FB85A"), ScreenKit.Hex("E8304A"), ScreenKit.Hex("8A3AF0"), ScreenKit.Hex("FF6A1E"), ScreenKit.Hex("FF4AA8") };
        static string Name(int k) => k == WheelGame.Gift ? "HEDİYE" : WheelGame.Returns[k] + "x";
        readonly long[] bets = new long[WheelGame.Kinds], before = new long[WheelGame.Kinds];
        readonly Text[] amounts = new Text[WheelGame.Kinds];
        readonly Image[] tiles = new Image[WheelGame.Kinds];
        RectTransform wheel, boost;
        LightRing bulbs;
        Text boostKind;
        BigNumber boostBy;
        Image arrow;
        Wedge wedge;
        float turn, r;
        int gift = -1;
        long Total { get { long s = 0; foreach (long b in bets) s += b; return s; } }

        protected override void BuildStage()
        {
            r = Mathf.Min(330, (H - 236) / 2);
            float x = -60, y = H / 2 - r - 62;
            var rays = ScreenKit.Pic(Stage, "isin", x, y, r * 3.4f, r * 3.4f);
            rays.material = ScreenKit.Glow;
            rays.color = ScreenKit.Hex("FFB03A", .22f);
            rays.gameObject.AddComponent<SlowTurn>().Speed = -8;
            var rim = ScreenKit.Pic(Stage, "q_kapak", x, y, r * 2 + 66, r * 2 + 66);
            rim.color = ScreenKit.Hex("FFC84A");
            wheel = ScreenKit.Node(Stage, x, y, r * 2, r * 2, "Çark");
            bulbs = LightRing.Round(Stage, x, y, r + 17, 36, Amber, 13);
            var ring = WheelGame.Ring;
            Pie.On(wheel, r, r * .30f, Array.ConvertAll(ring, k => tones[k]));
            for (int i = 0; i < ring.Length; i++)
            {
                float a = Pie.Angle(i, ring.Length);
                var t = ScreenKit.Txt(wheel, ring[i] == WheelGame.Gift ? "★" : WheelGame.Returns[ring[i]].ToString(), Mathf.Cos(a) * r * .87f, Mathf.Sin(a) * r * .87f, 40, 34, r > 250 ? 23 : 19, Color.white, heavy: true);
                t.rectTransform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90);
                ScreenKit.Shade(t, -1, .6f);
            }
            wedge = Wedge.On(wheel, r, r * .30f, 360f / ring.Length);
            ScreenKit.Pic(Stage, "q_altin", x, y, r * .62f, r * .62f);
            arrow = ScreenKit.Pic(Stage, "q_ok", x, y + r + 14, 74, 74);
            // Güçlenen dilim göstergesi
            boost = ScreenKit.Plate(Stage, SW / 2 - 150, y + 20, 250, 290, ScreenKit.Hex("120A2AE8"), 26).rectTransform;
            ScreenKit.Rim(boost, Amber, 26, 3);
            ScreenKit.Txt(boost, "GÜÇLENEN DİLİM", 0, 114, 230, 34, 20, Soft, heavy: true);
            boostKind = ScreenKit.Shade(ScreenKit.Txt(boost, "?", 0, 60, 230, 70, 46, Color.white, heavy: true));
            boostBy = BigNumber.On(boost, 0, -22, 78, room: 220);
            ScreenKit.Txt(boost, "Bazı turlarda bir dilim\nkatlanarak öder", 0, -110, 230, 44, 17, Soft);
            float w = (SW - 60) / WheelGame.Kinds;
            for (int k = 0; k < WheelGame.Kinds; k++)
            {
                int kind = k;
                tiles[k] = ScreenKit.Plate(Stage, (k - 3) * w, -H / 2 + 62, w - 10, 100, tones[k], 20, .35f);
                ScreenKit.Rim(tiles[k].transform, new Color(1, 1, 1, .4f), 20, 2.5f);
                ScreenKit.Shade(ScreenKit.Txt(tiles[k].transform, Name(k), 0, 20, w - 14, 46, k == WheelGame.Gift ? 26 : 34, Color.white, heavy: true));
                amounts[k] = ScreenKit.Txt(tiles[k].transform, "", 0, -25, w - 14, 32, 20, Color.white, heavy: true);
                tiles[k].raycastTarget = true;
                Tap.On(tiles[k], () => Put(kind), null).Sound = null;
            }
        }

        protected override void BuildPanel()
        {
            Info(H / 2 - 216, 110, 18).text = "Bahis tutarını seç, dilimlere dokunarak dağıt. Hediye diliminde üç kutudan birini açarsın: 10 kattan 100 kata.";
            Second.gameObject.SetActive(true);
        }

        void Put(int k)
        {
            if (On) return;
            if (Total + Bet > Wallet.Balance) { App.Short((Total + Bet) * 100); return; }
            if (bets[k] + Bet > SlotGame.MaxBet) { App.Say($"Bir dilime en çok {ScreenKit.Cash(SlotGame.MaxBet)} konur.", "FF9E94"); return; }
            bets[k] += Bet;
            ScreenSound.Play("klik", .8f, 1 + k * .05f);
            Refresh();
        }

        protected override void Extra()
        {
            if (On) return;
            if (Total > 0) Array.Clear(bets, 0, bets.Length);
            else
            {
                long need = 0;
                foreach (long b in before) need += b;
                if (need > Wallet.Balance) { App.Short(need * 100); return; }
                before.CopyTo(bets, 0);
            }
            Refresh();
        }

        protected override void Refresh()
        {
            base.Refresh();
            long total = Total, old = 0;
            foreach (long b in before) old += b;
            Face(Go, total > 0 ? $"ÇEVİR\n<size=22>{ScreenKit.Cash(total)}</size>" : "Dilim seç", total > 0 ? "E8304A" : "3A3560", !On && total > 0);
            Face(Second, total > 0 ? "Bahisleri kaldır" : "Son bahisleri koy", "4A3FA8", !On && (total > 0 || old > 0));
            for (int k = 0; k < amounts.Length; k++)
            {
                amounts[k].text = bets[k] > 0 ? ScreenKit.Cash(bets[k]) : "bahis koy";
                amounts[k].color = bets[k] > 0 ? Color.white : new Color(1, 1, 1, .6f);
            }
        }

        protected override void Press()
        {
            if (On) return;
            long total = Total;
            if (total == 0) return;
            if (!Take(total * 100, Bet)) return;
            bets.CopyTo(before, 0);
            StartCoroutine(Turn(total));
        }

        IEnumerator Turn(long total)
        {
            On = true;
            Refresh();
            var t = WheelGame.Spin(Luck);
            long prize = WheelGame.Prize(t, bets);
            int factor = (int)(prize / total);
            Hidden = prize;
            Give(prize, factor);
            // Önce güçlenme kutusu döner.
            boostBy.Value = "";
            for (int i = 0; i < 12; i++)
            {
                int k = UnityEngine.Random.Range(0, WheelGame.Kinds);
                boostKind.text = Name(k);
                boostKind.color = tones[k];
                ScreenSound.Play("cita", .35f);
                yield return Wait(.05f + i * .006f);
            }
            if (t.Boosted >= 0)
            {
                boostKind.text = Name(t.Boosted);
                boostKind.color = tones[t.Boosted];
                boostBy.Value = "x" + t.Boost;
                ScreenSound.Play("carpan");
                Sparks.Flash(boost.anchoredPosition + World(0, 0), Amber, 420);
                StartCoroutine(Over(.35f, q => boostBy.transform.localScale = Vector3.one * ScreenKit.Back(q)));
            }
            else { boostKind.text = "YOK"; boostKind.color = Soft; }
            float each = 360f / WheelGame.Slots, from = turn % 360, to = 360 * 5 + (t.Slot + .5f) * each + UnityEngine.Random.Range(-.36f, .36f) * each;
            if (to - from < 360 * 4) to += 360;
            int tick = 0;
            bulbs.Now = LightRing.Beat.Spin;
            wedge.color = Color.clear;
            ScreenSound.Play("vin", .5f);
            yield return Over(6.2f, q =>
            {
                if (q > .72f) bulbs.Now = LightRing.Beat.Hot;
                turn = Mathf.Lerp(from, to, 1 - Mathf.Pow(1 - q, 3.4f));
                wheel.localRotation = Quaternion.Euler(0, 0, turn);
                int now = Mathf.FloorToInt(turn / each);
                if (now != tick) { tick = now; ScreenSound.Play("cita", .4f, UnityEngine.Random.Range(.95f, 1.05f)); arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 22); if (q > .35f) Sparks.Spray((Vector2)arrow.rectTransform.anchoredPosition + World(0, -34), new Vector2(-1, .2f), .5f, 3, 380, Amber, 34); }
                arrow.rectTransform.localRotation = Quaternion.Slerp(arrow.rectTransform.localRotation, Quaternion.identity, Time.unscaledDeltaTime * 14);
            });
            arrow.rectTransform.localRotation = Quaternion.identity;
            int kind = t.Kind;
            bulbs.Now = LightRing.Beat.Win;
            Punch.Hit(wheel, .04f);
            Shake(5);
            wedge.transform.localRotation = Quaternion.Euler(0, 0, Pie.Angle(t.Slot, WheelGame.Slots) * Mathf.Rad2Deg - 90);
            StartCoroutine(Over(2.4f, q => wedge.color = new Color(1, 1, 1, q >= 1 ? 0 : .55f * Mathf.Pow(Mathf.Sin(q * Mathf.PI * 5), 2))));
            Sparks.Spray((Vector2)arrow.rectTransform.anchoredPosition + World(0, -30), Vector2.up, 3.14f, 24, 640, tones[kind], 50);
            if (prize > 0) for (int i = 0; i < 2; i++) Sparks.Firework(World((i * 2 - 1) * SW * .36f - 40, H * .22f), i == 0 ? tones[kind] : Amber, 160, 26);
            Past(Name(kind) == "HEDİYE" ? "★" : Name(kind), tones[kind]);
            Sparks.Wave((Vector2)wheel.anchoredPosition + World(0, r), tones[kind], 400);
            var tile = tiles[kind].rectTransform;
            StartCoroutine(Over(.9f, q => tile.localScale = Vector3.one * (1 + .12f * Mathf.Abs(Mathf.Sin(q * Mathf.PI * 3)))));
            if (kind == WheelGame.Gift && bets[kind] > 0) yield return Gifts(t);
            else if (prize == 0) { ScreenSound.Play("kaybet", .6f); Banner(Name(kind), kind == WheelGame.Gift ? "Hediyeye bahis yoktu" : "Bu dilime bahis yoktu", tones[kind], 70, 1.4f); yield return Wait(.8f); }
            yield return Prize(prize, factor, 70);
            Array.Clear(bets, 0, bets.Length);
            On = false;
            bulbs.Now = LightRing.Beat.Idle;
            Refresh();
        }

        // Üç kutudan biri açılır; açılan her zaman ilk değerdir, öbürleri ne kaçtığını gösterir.
        IEnumerator Gifts(WheelGame.Turn t)
        {
            ScreenSound.Play("bonus");
            var layer = ScreenKit.Node(Stage, 0, 0, SW, H, "Hediyeler");
            layer.gameObject.AddComponent<Image>().color = ScreenKit.Hex("0A0420", .86f);
            ScreenKit.Shade(ScreenKit.Txt(layer, "Bir kutu seç", 0, 210, SW, 70, 48, Color.white, heavy: true));
            var pics = new Image[3];
            gift = -1;
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                pics[i] = ScreenKit.Pic(layer, "q_hediye" + i, (i - 1) * 300, 0, 240, 240);
                pics[i].raycastTarget = true;
                Tap.On(pics[i], () => { if (gift < 0) gift = k; }, null).Hover = 1.1f;
            }
            for (float w = 0; gift < 0 && w < 20; w += Time.unscaledDeltaTime)
            {
                // Kutular sırayla zıplar, seçilmeyi bekler.
                for (int i = 0; i < 3; i++)
                {
                    float hop = Mathf.Max(0, Mathf.Sin(w * 4.4f - i * 1.1f));
                    pics[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 300, 26 * hop);
                    pics[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 5 * hop * Mathf.Sin(w * 22));
                }
                yield return null;
            }
            for (int i = 0; i < 3; i++) { pics[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 300, 0); pics[i].rectTransform.localRotation = Quaternion.identity; }
            if (gift < 0) gift = 0;
            int other = 1;
            for (int n = 0; n < 3; n++)
            {
                int i = n == 0 ? gift : (gift + n) % 3;
                var at = new Vector2((i - 1) * 300, 0);
                ScreenSound.Play(n == 0 ? "kutuac" : "tik");
                var p = pics[i];
                if (n == 0) yield return Over(.5f, q => p.rectTransform.localRotation = Quaternion.Euler(0, 0, 10 * Mathf.Sin(q * 40) * (1 - q)));
                p.color = new Color(1, 1, 1, .16f);
                var v = BigNumber.On(layer, at.x, at.y, n == 0 ? 96 : 60, n == 0);
                v.Value = t.Gifts[n == 0 ? 0 : other++] + "x";
                if (n == 0) { Sparks.Burst(at + World(0, 0), Amber, 200, 24); Sparks.Coins(at + World(0, -80), 26, 1000); Shake(10); yield return Over(.35f, q => v.transform.localScale = Vector3.one * ScreenKit.Back(q)); yield return Wait(.5f); }
            }
            yield return Wait(1.1f);
            Destroy(layer.gameObject);
        }

        internal override void Shut() => Hidden = 0;
    }
}
