using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // ---------- Keno ----------

    internal sealed class KenoScreen : QuickScreen
    {
        internal override void Try(int round) { if (picks.Count == 0) Quick(round == 0 ? 6 : 10); Press(); }
        const int Columns = 8;
        static readonly Color night = ScreenKit.Hex("1B2A6E"), chosen = ScreenKit.Hex("8A3AF0");
        readonly SortedSet<int> picks = new();
        readonly Image[] tiles = new Image[KenoGame.Numbers], balls = new Image[KenoGame.Numbers];
        readonly Text[] numbers = new Text[KenoGame.Numbers];
        RectTransform ladder, tube;
        Text facts;
        readonly List<Image> steps = new();
        int risk = 1, shownHits = -1;
        float cw, ch, gridY, tubeY, ladderY;

        protected override void BuildStage()
        {
            cw = Mathf.Min(150, (SW - 90) / Columns);
            ch = Mathf.Min(116, (H - 330) / 5);
            tubeY = H / 2 - 116;
            gridY = tubeY - 58 - ch * 2.5f;
            ladderY = -H / 2 + 66;
            var box = ScreenKit.Plate(Stage, 0, tubeY, KenoGame.Balls * 84 + 44, 88, ScreenKit.Hex("05081EC8"), 44);
            ScreenKit.Rim(box.transform, ScreenKit.Hex("5AA0FF", .9f), 44, 3);
            tube = box.rectTransform;
            for (int i = 0; i < KenoGame.Balls; i++) ScreenKit.Plate(tube, TubeX(i), 0, 66, 66, new Color(1, 1, 1, .07f), 33);
            for (int i = 0; i < KenoGame.Numbers; i++)
            {
                int k = i;
                var at = Spot(i);
                tiles[i] = ScreenKit.Plate(Stage, at.x, at.y, cw - 10, ch - 10, night, 18, .25f);
                ScreenKit.Rim(tiles[i].transform, new Color(1, 1, 1, .22f), 18, 2);
                numbers[i] = ScreenKit.Shade(ScreenKit.Txt(tiles[i].transform, (i + 1).ToString(), 0, 0, cw - 14, ch - 14, 38, Color.white, heavy: true));
                tiles[i].raycastTarget = true;
                var tap = Tap.On(tiles[i], () => Pick(k), null);
                tap.Sound = null;
                tap.Hover = 1.06f;
            }
            ladder = ScreenKit.Node(Stage, 0, ladderY, SW, 96, "Ödemeler");
            facts = ScreenKit.Shade(ScreenKit.Txt(Stage, "", 0, ladderY, SW - 60, 60, 26, Color.white, heavy: true));
        }

        static float TubeX(int i) => (i - (KenoGame.Balls - 1) / 2f) * 84;
        Vector2 Spot(int k) => new((k % Columns - (Columns - 1) / 2f) * cw, gridY + (2 - k / Columns) * ch);

        protected override void BuildPanel()
        {
            float y = Options("RİSK", KenoGame.Names, H / 2 - 160, () => risk, i => { risk = i; Clean(); });
            int[] quick = { 3, 5, 8, 10 };
            y = Options("RASTGELE SEÇ", Array.ConvertAll(quick, q => q.ToString()), y, () => -1, i => Quick(quick[i]));
            Info(y - 26, 60, 17).text = "En çok 10 sayı seç, 10 top çekilir. Tutan sayı arttıkça ödeme büyür.";
            Second.gameObject.SetActive(true);
        }

        void Pick(int k)
        {
            if (On) return;
            Clean();
            if (!picks.Remove(k))
            {
                if (picks.Count == KenoGame.MaxPicks) { App.Say("En çok 10 sayı seçebilirsin.", "FF9E94"); return; }
                picks.Add(k);
                Sparks.Twinkle(World(Spot(k).x, Spot(k).y), cw * .4f, ScreenKit.Hex("C89AFF"), 6, 34);
            }
            ScreenSound.Play("klik", .8f, .9f + picks.Count * .05f);
            Punch.Hit(tiles[k], .14f);
            Refresh();
        }

        void Quick(int count)
        {
            Clean();
            picks.Clear();
            while (picks.Count < count) picks.Add(UnityEngine.Random.Range(0, KenoGame.Numbers));
            int n = 0;
            foreach (int k in picks) StartCoroutine(Late(k, n++ * .04f));
            Refresh();
            IEnumerator Late(int k, float wait) { yield return new WaitForSecondsRealtime(wait); Punch.Hit(tiles[k], .2f); ScreenSound.Play("klik", .5f, 1 + k * .01f); }
        }

        protected override void Extra() { if (On) return; Clean(); picks.Clear(); ScreenSound.Play("kapat", .6f); Refresh(); }

        // Önceki çekilişin topları kalkar.
        void Clean()
        {
            shownHits = -1;
            ScreenKit.Wipe(tube);
            for (int i = 0; i < KenoGame.Balls; i++) ScreenKit.Plate(tube, TubeX(i), 0, 66, 66, new Color(1, 1, 1, .07f), 33);
            for (int i = 0; i < balls.Length; i++) { if (balls[i]) Destroy(balls[i].gameObject); balls[i] = null; if (numbers[i]) numbers[i].enabled = true; }
        }

        protected override void Refresh()
        {
            base.Refresh();
            if (!ladder) return;
            Face(Go, picks.Count > 0 ? "ÇEKİLİŞ" : "Sayı seç", picks.Count > 0 ? "2FA84A" : "3A3560", !On && picks.Count > 0);
            Face(Second, "Seçimi temizle", "4A3FA8", !On && picks.Count > 0);
            for (int i = 0; i < tiles.Length; i++) tiles[i].color = picks.Contains(i) ? chosen : night;
            facts.text = picks.Count == 0 ? "Sayılara dokunarak 1 ile 10 arası seçim yap" : "";
            ScreenKit.Wipe(ladder);
            steps.Clear();
            int n = picks.Count;
            if (n == 0) return;
            float w = Mathf.Min(118, (SW - 40) / (n + 1));
            for (int h = 0; h <= n; h++)
            {
                int f = KenoGame.FactorAt(risk, n, h);
                var p = ScreenKit.Plate(ladder, (h - n / 2f) * w, 0, w - 8, 84, ScreenKit.Hex("0B1238E0"), 16);
                ScreenKit.Rim(p.transform, new Color(1, 1, 1, f > 0 ? .3f : .12f), 16, 2);
                ScreenKit.Txt(p.transform, h + " tutan", 0, 20, w - 10, 28, 17, f > 0 ? Soft : new Color(1, 1, 1, .35f));
                ScreenKit.Txt(p.transform, f == 0 ? "–" : ScreenKit.Times(f), 0, -13, w - 10, 36, f >= 100000 ? 20 : 23, f == 0 ? new Color(1, 1, 1, .35f) : f < 100 ? Color.white : Amber, heavy: true);
                steps.Add(p);
            }
            Mark(shownHits);
        }

        void Mark(int hits)
        {
            shownHits = hits;
            for (int h = 0; h < steps.Count; h++) steps[h].color = ScreenKit.Hex(h == hits ? KenoGame.FactorAt(risk, picks.Count, h) > 0 ? "1F8A4A" : "4A2A5A" : "0B1238E0");
            if (hits >= 0) Punch.Hit(steps[hits], .16f);
        }

        protected override void Press()
        {
            if (On || picks.Count == 0 || !Take(Bet * 100L, Bet)) return;
            Clean();
            StartCoroutine(Round());
        }

        IEnumerator Round()
        {
            On = true;
            Rush = false;
            Refresh();
            var drawn = KenoGame.Draw(Luck);
            int total = KenoGame.Hits(picks, drawn), factor = KenoGame.FactorAt(risk, picks.Count, total), hits = 0;
            long prize = Okey.Core.Mobile.Quick.Prize(factor, Bet);
            Hidden = prize;
            Give(prize, factor);
            Mark(0);
            ScreenSound.Play("vin", .4f);
            for (int i = 0; i < drawn.Length; i++)
            {
                int k = drawn[i];
                bool hit = picks.Contains(k);
                string art = hit ? "q_keno2" : "q_keno0";
                Ball(tube, art, k, TubeX(i), 0, 70, true);
                var ball = balls[k] = Ball(Stage, art, k, 0, 0, ch - 12, false);
                var to = Spot(k);
                Vector2 from = new(TubeX(i), tubeY);
                ScreenSound.Play("kenotop", .8f, .9f + i * .04f);
                yield return Over(.17f, t =>
                {
                    ball.rectTransform.anchoredPosition = Vector2.Lerp(from, to, ScreenKit.InOut(t)) + Vector2.up * 40 * Mathf.Sin(t * Mathf.PI);
                    ball.rectTransform.localScale = Vector3.one * (.7f + .3f * t);
                    ball.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 * (1 - t));
                });
                numbers[k].enabled = false;
                var at = World(to.x, to.y);
                if (hit)
                {
                    Mark(++hits);
                    ScreenSound.Play("kenotut", .9f, .9f + hits * .07f);
                    Sparks.Burst(at, Lime, ch * .6f, 9);
                    Sparks.Wave(at, Lime, cw * 1.8f);
                    Sparks.Spray(at, Vector2.up, 3.14f, 14, cw * 4, Amber, 38);
                    Punch.Hit(ball, .3f);
                }
                else Sparks.Flash(at, ScreenKit.Hex("5AA0FF", .5f), cw * 1.1f, .25f);
                yield return Wait(.05f);
            }
            yield return Wait(.25f);
            Past($"{hits}/{picks.Count}", prize > 0 ? Lime : Rose);
            if (prize == 0) { ScreenSound.Play("kaybet", .6f); Banner($"{hits} tuttu", "Bu sefer ödeme yok", Rose, gridY, 1.2f); yield return Wait(.5f); }
            else
            {
                foreach (int k in picks) if (balls[k]) { Punch.Hit(balls[k], .3f); Sparks.Twinkle(World(Spot(k).x, Spot(k).y), cw * .4f, Color.white, 5, 36); }
                yield return Prize(prize, factor, gridY);
            }
            On = false;
            Refresh();
        }

        static Image Ball(Transform parent, string art, int k, float x, float y, float size, bool pop)
        {
            var b = ScreenKit.Pic(parent, art, x, y, size, size);
            ScreenKit.Txt(b.transform, (k + 1).ToString(), 0, 0, size, size, Mathf.RoundToInt(size * .33f), ScreenKit.Hex("14163A"), heavy: true);
            if (pop) Punch.Hit(b, .3f);
            return b;
        }

        internal override void Shut() => Hidden = 0;
    }

    // ---------- Bardak altı ----------

    internal sealed class CupsScreen : StepScreen
    {
        protected override void Any() => Pick(UnityEngine.Random.Range(0, cups.Count));
        int level;
        readonly List<Image> cups = new();
        readonly List<Image> balls = new();
        readonly List<Image> shades = new();
        RectTransform table;
        Text hint, tour;
        readonly Image[] lamps = new Image[CupsGame.Tours];
        float size, gap, floor;
        bool inside;                                       // bardakların altı görünmüyor
        CupsGame G => (CupsGame)Run;

        protected override string Hint => "Bir bardak seç";
        protected override StepGame Deal() => new CupsGame(level, Luck);

        protected override void BuildStage()
        {
            size = Mathf.Min(300, H * .33f);
            floor = -H * .30f;
            table = ScreenKit.Node(Stage, 0, 0, SW, H, "Tezgâh");
            var rail = ScreenKit.Plate(Stage, 0, H / 2 - 96, lamps.Length * 62 + 26, 74, ScreenKit.Hex("12061CE6"), 37);
            ScreenKit.Rim(rail.transform, Amber, 37, 2.5f);
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i] = ScreenKit.Plate(Stage, (i - (lamps.Length - 1) / 2f) * 62, H / 2 - 96, 50, 50, ScreenKit.Hex("1A0A14D8"), 25);
                ScreenKit.Rim(lamps[i].transform, Amber, 25, 2.5f);
                ScreenKit.Txt(lamps[i].transform, (i + 1).ToString(), 0, 0, 50, 50, 22, Color.white, heavy: true);
            }
            hint = ScreenKit.Shade(ScreenKit.Txt(Stage, "", 0, -H / 2 + 52, SW - 60, 60, 30, Color.white, heavy: true), -3, .8f);
            Lay();
        }

        // Seçilen zorluğun bardakları tezgâha dizilir; toplar önlerinde açıkta durur.
        void Lay()
        {
            ScreenKit.Wipe(table);
            cups.Clear();
            balls.Clear();
            shades.Clear();
            int n = CupsGame.Cups[level];
            gap = Mathf.Min(size * 1.12f, (SW - 80) / n);
            for (int i = 0; i < n; i++) shades.Add(Shade(i));
            for (int i = 0; i < CupsGame.Balls[level]; i++) balls.Add(ScreenKit.Pic(table, "q_bilye", X(n == 3 && CupsGame.Balls[level] == 2 ? i * 2 : n / 2), floor + size * .20f, size * .36f, size * .36f));
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var c = ScreenKit.Pic(table, "q_bardak", X(i), floor + size * .5f + size * .55f, size * .889f, size);
                c.raycastTarget = true;
                var tap = Tap.On(c, () => Pick(k), null);
                tap.Sound = null;
                tap.Hover = 1.05f;
                cups.Add(c);
            }
            inside = false;
        }

        Image Shade(int i)
        {
            var s = ScreenKit.Pic(table, "isin", X(i), floor + size * .06f, size * 1.1f, size * .30f, false);
            s.color = new Color(0, 0, 0, .55f);
            return s;
        }

        float X(int i) => (i - (CupsGame.Cups[level] - 1) / 2f) * gap;
        float Down => floor + size * .5f;

        protected override void BuildPanel()
        {
            base.BuildPanel();
            string[] names = new string[CupsGame.Names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = $"{CupsGame.Names[i]}\n<size=14>{CupsGame.Cups[i]} bardak, {CupsGame.Balls[i]} top</size>";
            float y = Options("ZORLUK", names, H / 2 - 160, () => level, i => { level = i; Lay(); }, 2);
            Info(y - 30, 80, 17).text = "Bardaklar dumanın içinde karışır, gözle izlenemez. Topun olduğu bardağı bul, tur tur büyüt.";
        }

        protected override void Refresh()
        {
            base.Refresh();
            if (!hint) return;
            hint.text = !On ? "Topun hangi bardağın altında olduğunu bul" : Moving ? "" : "Hangisinin altında?";
            for (int i = 0; i < lamps.Length; i++) lamps[i].color = On && Run != null && i < Run.Step ? ScreenKit.Hex("2FA84A") : On && Run != null && i == Run.Step ? ScreenKit.Hex("C8401E") : ScreenKit.Hex("1A0A14D8");
        }

        protected override void Fresh() => StartCoroutine(Mix(true));

        // Bardaklar iner, duman kaplar, yerleri değişir.
        IEnumerator Mix(bool first)
        {
            Moving = true;
            if (first) Lay();
            Refresh();
            int n = cups.Count;
            if (!inside)
            {
                ScreenSound.Play("adim", .6f);
                float from = cups[0].rectTransform.anchoredPosition.y;
                yield return Over(.30f, t => { for (int i = 0; i < n; i++) Put(cups[i], X(i), Mathf.Lerp(from, Down, t * t), 0); });
                ScreenSound.Play("dus", .7f);
                Shake(4);
                foreach (var b in balls) b.enabled = false;
                inside = true;
            }
            int swaps = 5 + Mathf.Min(5, Run.Step) + level;
            for (int s = 0; s < swaps; s++)
            {
                int a = UnityEngine.Random.Range(0, n), b = (a + UnityEngine.Random.Range(1, n)) % n;
                ScreenSound.Play("bardak", .5f, UnityEngine.Random.Range(.9f, 1.15f));
                for (int i = 0; i < n; i++) for (int k = 0; k < 2; k++) Sparks.Smoke(World(X(i) + UnityEngine.Random.Range(-60, 60), floor + size * UnityEngine.Random.Range(.1f, .7f)), UnityEngine.Random.insideUnitCircle * 90, size * .9f, .7f);
                float dur = Mathf.Max(.15f, .26f - s * .012f);
                yield return Over(dur, t =>
                {
                    float q = ScreenKit.InOut(t), arc = Mathf.Sin(q * Mathf.PI);
                    Put(cups[a], Mathf.Lerp(X(a), X(b), q), Down + size * .16f * arc, -9 * arc * Mathf.Sign(b - a));
                    Put(cups[b], Mathf.Lerp(X(b), X(a), q), Down - size * .10f * arc, 9 * arc * Mathf.Sign(b - a));
                });
                Put(cups[a], X(a), Down, 0);
                Put(cups[b], X(b), Down, 0);
            }
            yield return Wait(.12f);
            Moving = false;
            Refresh();
        }

        static void Put(Image c, float x, float y, float turn)
        {
            c.rectTransform.anchoredPosition = new Vector2(x, y);
            c.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
        }

        void Pick(int k)
        {
            if (Moving) return;
            if (!On) { Press(); return; }
            StartCoroutine(Open(k));
        }

        // Topları bardakların gerçek yerine koyar.
        void Hide()
        {
            int n = 0;
            for (int i = 0; i < G.Full.Length; i++)
            {
                if (!G.Full[i]) continue;
                balls[n].rectTransform.anchoredPosition = new Vector2(X(i), floor + size * .20f);
                balls[n].rectTransform.localScale = Vector3.one;
                balls[n++].enabled = true;
            }
        }

        IEnumerator Open(int k)
        {
            Moving = true;
            Refresh();
            bool good = G.Lift(k);
            Hide();
            ScreenSound.Play("gerilim", .4f, 1.3f);
            yield return Over(.32f, t => Put(cups[k], X(k), Down, 5 * Mathf.Sin(t * 40) * (1 - t)));
            ScreenSound.Play("vurus", .5f, 1.2f);
            yield return Over(.26f, t => Put(cups[k], X(k), Mathf.Lerp(Down, Down + size * .62f, ScreenKit.Back(t)), -14 * ScreenKit.Out(t)));
            var at = World(X(k), floor + size * .2f);
            if (good)
            {
                ScreenSound.Play("elmas", .9f, 1 + Run.Step * .05f);
                Sparks.Burst(at, Amber, size * .5f, 14);
                Sparks.Firework(at, Lime, 170, 26);
                Sparks.Spray(at, Vector2.up, 1.2f, 18, 820, Amber, 46);
                foreach (var b in balls) if (b.enabled) Punch.Hit(b, .4f);
                yield return Wait(.5f);
                Refresh();
                if (Run.Over) { Moving = false; yield return After(); yield break; }
                yield return Over(.2f, t => Put(cups[k], X(k), Mathf.Lerp(Down + size * .62f, Down, t * t), -14 * (1 - t)));
                ScreenSound.Play("dus", .6f);
                foreach (var b in balls) b.enabled = false;
                G.Shuffle();
                yield return Mix(false);
                yield break;
            }
            ScreenSound.Play("kaybet", .5f);
            Shake(12);
            Sparks.Smoke(at, Vector2.up * 60, size, 1);
            Moving = false;
            yield return Close(false);
        }

        // Tur bitince bütün bardaklar kalkar.
        protected override IEnumerator Ending(bool won)
        {
            if (inside)
            {
                Hide();
                var from = cups.ConvertAll(c => c.rectTransform.anchoredPosition.y);
                yield return Over(.4f, t => { for (int i = 0; i < cups.Count; i++) Put(cups[i], X(i), Mathf.Lerp(from[i], Down + size * .62f, ScreenKit.Out(t)), 0); });
                if (won) foreach (var b in balls) if (b.enabled) Sparks.Twinkle(World(b.rectTransform.anchoredPosition.x, b.rectTransform.anchoredPosition.y), 60, Amber, 8, 44);
            }
            inside = false;
            yield return Wait(.6f);
        }
    }

    // ---------- At yarışı ----------

    internal sealed class RaceScreen : QuickScreen
    {
        internal override void Try(int round)
        {
            for (int i = 0; i < 2; i++) Put(i + round);
            Put(RaceGame.Horses + 3);
            Put(RaceGame.Horses * 2 + 4 + round);
            Press();
        }

        internal static readonly Color[] Silks = { ScreenKit.Hex("E8303A"), ScreenKit.Hex("2A6AF0"), ScreenKit.Hex("2FB85A"), ScreenKit.Hex("F2C81E"), ScreenKit.Hex("9A3AF0"), ScreenKit.Hex("FF7A1E") };
        static readonly Vector4 plain = new(.45f, .45f, .55f, .55f); // düz renk: dokunun ortası
        const float Length = 7200;                         // yarışın boyu, ekran birimi
        RaceGame race;
        readonly long[] bets = new long[RaceGame.Spots], before = new long[RaceGame.Spots];
        readonly Image[] spots = new Image[RaceGame.Spots];
        readonly Text[] odds = new Text[RaceGame.Spots], stakes = new Text[RaceGame.Spots], names = new Text[RaceGame.Horses];
        RectTransform view, edge, board, podium, rank;
        CanvasGroup rankFade;
        readonly Image[] chips = new Image[RaceGame.Horses];
        readonly GameObject[] mine = new GameObject[RaceGame.Horses];
        QuadSheet horses, dirt, shade, dust;
        RawImage[] scenery;
        BigNumber[] tags;
        float vw, vh, ground, lane, camera, strip, zoom;
        readonly float[] at = new float[RaceGame.Horses], stride = new float[RaceGame.Horses];
        bool running;
        long Total { get { long s = 0; foreach (long b in bets) s += b; return s; } }

        protected override void BuildStage()
        {
            vw = SW;
            strip = Mathf.Round(H * .47f);
            BuildBoard(H / 2 - strip);
            // Pist bahis sırasında üstte bir şerittir, yarış başlayınca tahtanın üstüne büyür.
            view = ScreenKit.Node(Stage, 0, 0, vw, H, "Pist");
            view.gameObject.AddComponent<RectMask2D>();
            // Tribün yan yana resimlerle sonsuza kayar; tek sayılılar aynalıdır, ek yeri görünmez.
            scenery = new RawImage[5];
            for (int i = 0; i < scenery.Length; i++)
            {
                scenery[i] = ScreenKit.Node(view, 0, 0, vw, H, "Tribün").gameObject.AddComponent<RawImage>();
                scenery[i].texture = ScreenKit.Tex("b33");
                scenery[i].raycastTarget = false;
            }
            dirt = QuadSheet.On(view, ScreenKit.Tex("ekran"));
            shade = QuadSheet.On(view, ScreenKit.Tex("parca"));
            horses = QuadSheet.On(view, ScreenKit.Tex("q_atlar"));
            dust = QuadSheet.On(view, ScreenKit.Tex("parca"));
            tags = new BigNumber[RaceGame.Horses];
            for (int i = 0; i < tags.Length; i++) { tags[i] = BigNumber.On(view, 0, 0, 20, false); tags[i].Tint = ScreenKit.Hex("1A1A28"); tags[i].Value = (i + 1).ToString(); }
            edge = ScreenKit.Plate(Stage, 0, 0, SW, 5, Amber, 0).rectTransform;
            podium = ScreenKit.Node(view, 0, 0, 10, 10, "Sonuç");
            // Koşu sürerken anlık sıralama; üzerine oynanan atların çevresi altın rengidir.
            rank = ScreenKit.Plate(view, 0, 0, RaceGame.Horses * 62 + 130, 66, ScreenKit.Hex("0A120EE0"), 20).rectTransform;
            rankFade = rank.gameObject.AddComponent<CanvasGroup>();
            rankFade.blocksRaycasts = false;
            ScreenKit.Rim(rank, new Color(1, 1, 1, .3f), 20, 2);
            ScreenKit.Txt(rank, "SIRA", -RaceGame.Horses * 31 - 8, 0, 100, 40, 21, Soft, heavy: true);
            for (int i = 0; i < chips.Length; i++)
            {
                chips[i] = ScreenKit.Plate(rank, RankAt(i), 0, 48, 48, Silks[i], 13, .25f);
                ScreenKit.Shade(ScreenKit.Txt(chips[i].transform, (i + 1).ToString(), 0, 0, 48, 44, 26, Color.white, heavy: true));
                mine[i] = ScreenKit.Rim(chips[i].transform, Amber, 13, 4).gameObject;
            }
            New();
        }

        static float RankAt(int place) => (place - (RaceGame.Horses - 1) / 2f) * 62 + 48;

        // 0: bahis tahtasının üstündeki şerit, 1: bütün ekran.
        void Fit(float z)
        {
            zoom = z;
            vh = Mathf.Lerp(strip, H, z);
            view.sizeDelta = new Vector2(vw, vh);
            view.anchoredPosition = new Vector2(0, H / 2 - vh / 2);
            edge.anchoredPosition = new Vector2(0, H / 2 - vh);
            podium.anchoredPosition = new Vector2(0, vh / 2 + 96 * (1 - z));
            rank.anchoredPosition = new Vector2(0, vh / 2 - 50);
            rankFade.alpha = z * 2 - 1;
            float pw = vw * Mathf.Lerp(.5f, .85f, z), ph = pw * 9 / 16;
            ground = vh / 2 - vh * Mathf.Lerp(.42f, .45f, z);
            lane = (ground + vh / 2) * .955f / RaceGame.Horses;
            // Resimde toprak yukarıdan yüzde 76'da başlar.
            foreach (var s in scenery) { s.rectTransform.sizeDelta = new Vector2(pw, ph); s.rectTransform.anchoredPosition = new Vector2(0, ground + ph * .26f); }
        }

        IEnumerator Zoom(float to, float seconds)
        {
            float from = zoom;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * Pace / seconds) { Fit(Mathf.SmoothStep(from, to, t)); Place(); yield return null; }
            Fit(to);
            Place();
        }

        void BuildBoard(float top)
        {
            float h = top + H / 2;
            board = ScreenKit.Node(Stage, 0, -H / 2 + h / 2, SW, h, "Bahis tablosu");
            board.gameObject.AddComponent<Image>().color = ScreenKit.Hex("0C1410", .94f);
            float left = SW * .56f, row = (h - 50) / RaceGame.Horses, x0 = -SW / 2;
            float nameW = left - 424;
            ScreenKit.Txt(board, "AT", x0 + 96, h / 2 - 24, nameW, 30, 17, Soft, TextAnchor.MiddleLeft, true).rectTransform.anchoredPosition = new Vector2(x0 + 170 + nameW / 2, h / 2 - 24);
            ScreenKit.Txt(board, "BİRİNCİ", x0 + left - 232, h / 2 - 24, 140, 30, 17, Soft, heavy: true);
            ScreenKit.Txt(board, "İLK İKİ", x0 + left - 84, h / 2 - 24, 140, 30, 17, Soft, heavy: true);
            for (int i = 0; i < RaceGame.Horses; i++)
            {
                float y = h / 2 - 44 - (i + .5f) * row;
                ScreenKit.Plate(board, x0 + left / 2, y, left - 16, row - 6, new Color(1, 1, 1, i % 2 == 0 ? .07f : .04f), 12);
                var no = ScreenKit.Plate(board, x0 + 40, y, 44, Mathf.Min(44, row - 12), Silks[i], 12, .25f);
                ScreenKit.Shade(ScreenKit.Txt(no.transform, (i + 1).ToString(), 0, 0, 44, 40, 25, Color.white, heavy: true));
                var face = ScreenKit.Node(board, x0 + 115, y, row * 1.28f, row * .96f, "At").gameObject.AddComponent<RawImage>();
                face.texture = ScreenKit.Tex("q_atlar");
                face.uvRect = new Rect(2 / 8f, 1 - (i + 1) / 6f, 1 / 8f, 1 / 6f);
                face.raycastTarget = false;
                names[i] = ScreenKit.Txt(board, "", x0 + 170 + nameW / 2, y, nameW, row, 24, Color.white, TextAnchor.MiddleLeft, true);
                Spot(i, x0 + left - 232, y, 140, row - 10);
                Spot(RaceGame.Horses + i, x0 + left - 84, y, 140, row - 10);
            }
            float rx = x0 + left, rw = SW - left - 12, cw = rw / 3, ch = (h - 50) / 5;
            ScreenKit.Txt(board, "İKİLİ  ·  ilk iki at, sıra önemsiz", rx + rw / 2, h / 2 - 24, rw, 30, 17, Soft, heavy: true);
            for (int i = 0; i < RaceGame.Pairs; i++)
            {
                int spot = RaceGame.Horses * 2 + i;
                Spot(spot, rx + (i % 3 + .5f) * cw, h / 2 - 44 - (i / 3 + .5f) * ch, cw - 8, ch - 8);
            }
        }

        void Spot(int spot, float x, float y, float w, float h)
        {
            var p = spots[spot] = ScreenKit.Plate(board, x, y, w, h, ScreenKit.Hex("1E3A2C"), 12, .2f);
            ScreenKit.Rim(p.transform, new Color(1, 1, 1, .22f), 12, 2);
            float shift = 0;
            if (spot >= RaceGame.Horses * 2)
            {
                var (a, b) = RaceGame.PairOf(spot);
                shift = 34;
                for (int i = 0; i < 2; i++)
                {
                    int horse = i == 0 ? a : b;
                    var dot = ScreenKit.Plate(p.transform, -w / 2 + 22 + i * 32, 0, 30, 30, Silks[horse], 9);
                    ScreenKit.Txt(dot.transform, (horse + 1).ToString(), 0, 0, 30, 30, 18, Color.white, heavy: true);
                }
            }
            odds[spot] = ScreenKit.Txt(p.transform, "", shift, 0, w - 8 - shift * 2, h, 21, Amber, heavy: true);
            var chip = ScreenKit.Plate(p.transform, w / 2 - 24, h / 2 - 10, 62, 24, ScreenKit.Hex("E8304A"), 12, .3f);
            stakes[spot] = ScreenKit.Txt(chip.transform, "", 0, 0, 62, 24, 15, Color.white, heavy: true);
            chip.gameObject.SetActive(false);
            p.raycastTarget = true;
            var tap = Tap.On(p, () => Put(spot), null);
            tap.Sound = null;
            tap.Hover = 1.04f;
        }

        protected override void BuildPanel()
        {
            Info(H / 2 - 230, 130, 17).text = "Bahis tutarını seç, orana dokunarak koy. Birinci: at yarışı kazanır. İlk iki: at ilk ikiye girer. İkili: iki at ilk ikiyi paylaşır.";
            Second.gameObject.SetActive(true);
        }

        // Yeni koşu: yeni atlar, yeni oranlar.
        void New()
        {
            race = new RaceGame(Luck);
            running = false;
            camera = 0;
            for (int i = 0; i < RaceGame.Horses; i++) { at[i] = 0; stride[i] = i * 1.3f; if (names[i]) names[i].text = RaceGame.Names[race.Name[i]]; }
            for (int s = 0; s < RaceGame.Spots; s++) { odds[s].text = ScreenKit.Times(race.Factor(s)); spots[s].color = ScreenKit.Hex("1E3A2C"); }
            ScreenKit.Wipe(podium);
            Fit(0);
            Place();
        }

        void Put(int spot)
        {
            if (On) return;
            if (Total + Bet > Wallet.Balance) { App.Short((Total + Bet) * 100); return; }
            if (bets[spot] + Bet > SlotGame.MaxBet) { App.Say($"Bir yere en çok {ScreenKit.Cash(SlotGame.MaxBet)} konur.", "FF9E94"); return; }
            bets[spot] += Bet;
            ScreenSound.Play("klik", .8f, 1 + (spot % 6) * .04f);
            Punch.Hit(spots[spot], .08f);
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
            if (!board) return;
            long total = Total, old = 0;
            foreach (long b in before) old += b;
            Face(Go, On ? "KOŞUYORLAR" : total > 0 ? $"YARIŞI BAŞLAT\n<size=22>{ScreenKit.Cash(total)}</size>" : "Bir ata oyna", total > 0 && !On ? "2FA84A" : "3A3560", !On && total > 0);
            Face(Second, total > 0 ? "Bahisleri kaldır" : "Son bahisleri koy", "4A3FA8", !On && (total > 0 || old > 0));
            for (int s = 0; s < RaceGame.Spots; s++)
            {
                stakes[s].transform.parent.gameObject.SetActive(bets[s] > 0);
                stakes[s].text = "$" + ScreenKit.Short(bets[s]);
            }
        }

        protected override void Press()
        {
            long total = Total;
            if (On || total == 0 || !Take(total * 100, Bet)) return;
            bets.CopyTo(before, 0);
            StartCoroutine(Run(total));
        }

        IEnumerator Run(long total)
        {
            On = true;
            Rush = false;
            Refresh();
            var order = race.Run(Luck);
            long prize = race.Prize(order, bets);
            int factor = (int)(prize / total);
            Hidden = prize;
            Give(prize, factor);

            // Her atın yolu baştan bellidir: varış zamanı sırayı tutar, yol boyunca öne geçip geri düşerler.
            var arrive = new float[RaceGame.Horses];
            float clock = 7.2f;
            for (int p = 0; p < order.Length; p++) { arrive[order[p]] = clock; clock += p == 0 ? UnityEngine.Random.Range(.05f, .22f) : UnityEngine.Random.Range(.10f, .42f); }
            var sway = new Vector4[RaceGame.Horses];
            for (int i = 0; i < sway.Length; i++) sway[i] = new Vector4(UnityEngine.Random.Range(90, 210), UnityEngine.Random.Range(0, 6.28f), UnityEngine.Random.Range(40, 120), UnityEngine.Random.Range(0, 6.28f));
            for (int i = 0; i < RaceGame.Horses; i++)
            {
                chips[i].rectTransform.anchoredPosition = new Vector2(RankAt(i), 0);
                bool bet = bets[i] + bets[RaceGame.Horses + i] > 0;
                for (int s = RaceGame.Horses * 2; s < RaceGame.Spots; s++) { var (a, b) = RaceGame.PairOf(s); bet |= bets[s] > 0 && (a == i || b == i); }
                mine[i].SetActive(bet);
            }
            yield return Zoom(1, .6f);
            ScreenSound.Play("start");
            Sparks.Smoke(World(-vw / 2 + 80, H / 2 - vh * .7f), Vector2.up * 30, 200, 1);
            yield return Wait(.45f);
            running = true;
            ScreenSound.Hum("nal", .6f);
            float limit = clock + .9f;
            bool cheered = false, over = false;
            for (float t = 0; t < limit; t += Time.unscaledDeltaTime * Pace)
            {
                float lead = 0;
                for (int i = 0; i < RaceGame.Horses; i++)
                {
                    float q = t / arrive[i], old = at[i];
                    // Çıkışta hızlanma, sonra sabit koşu; bitişe yaklaşırken salınım söner.
                    float run = q < .08f ? q * q / .16f : q - .04f, wild = Mathf.Clamp01(q * 5) * Mathf.Clamp01((1 - q) * 2.4f);
                    at[i] = Length * run / .96f + wild * (sway[i].x * Mathf.Sin(q * 7 + sway[i].y) + sway[i].z * Mathf.Sin(q * 15 + sway[i].w));
                    at[i] = Mathf.Max(old, at[i]);
                    stride[i] += Mathf.Clamp((at[i] - old) / 46f, .02f, .8f);
                    lead = Mathf.Max(lead, at[i]);
                }
                // Kamera öndekileri izler, bitişte durur.
                float want = Mathf.Min(Length - vw * .24f, lead - vw * .16f);
                camera = Mathf.Max(camera, Mathf.Lerp(camera, want, Mathf.Clamp01(Time.unscaledDeltaTime * Pace * 5)));
                for (int i = 0; i < RaceGame.Horses; i++)
                {
                    int place = 0;
                    for (int k = 0; k < RaceGame.Horses; k++) if (at[k] > at[i] || at[k] == at[i] && k < i) place++;
                    var r = chips[i].rectTransform;
                    // Bitiş çizgisinden sonra sıra değişmez.
                    if (!over) r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, new Vector2(RankAt(place), 0), Mathf.Clamp01(Time.unscaledDeltaTime * Pace * 9));
                    else r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, new Vector2(RankAt(Array.IndexOf(order, i)), 0), Mathf.Clamp01(Time.unscaledDeltaTime * Pace * 9));
                }
                if (!cheered && lead > Length * .72f) { cheered = true; ScreenSound.Play("civil", .8f); }
                if (!over && lead >= Length)
                {
                    over = true;
                    ScreenSound.Play("deklansor");
                    Sparks.Flash(World(vw * .2f, H / 2 - vh / 2), Color.white, vw * 1.4f, .3f);
                    Sparks.Confetti(W, H / 2, 70);
                }
                Place();
                yield return null;
            }
            ScreenSound.Hum(null);
            running = false;
            Show(order);
            Past($"{order[0] + 1}-{order[1] + 1}", Silks[order[0]]);
            yield return Wait(1.5f);
            yield return Zoom(0, .5f);
            for (int s = 0; s < RaceGame.Spots; s++)
                if (RaceGame.Hits(s, order)) { spots[s].color = ScreenKit.Hex(bets[s] > 0 ? "2FA84A" : "3A6A4E"); if (bets[s] > 0) { Punch.Hit(spots[s], .14f); var c = spots[s].rectTransform.anchoredPosition; Sparks.Twinkle(World(c.x, c.y + board.anchoredPosition.y), 60, Amber, 8, 40); } }
            ScreenSound.Play(prize > 0 ? "kazan0" : "kaybet", .7f);
            yield return Wait(.4f);
            yield return Prize(prize, factor, -H * .22f);
            yield return Wait(prize > 0 ? 1.2f : 1.6f);
            Array.Clear(bets, 0, bets.Length);
            On = false;
            New();
            Refresh();
        }

        // Kürsü: ilk üç atın adı ve forması.
        void Show(int[] order)
        {
            ScreenKit.Wipe(podium);
            for (int p = 0; p < 3; p++)
            {
                int horse = order[p];
                var plate = ScreenKit.Plate(podium, 0, -156 - p * 66, 460 - p * 30, 58, ScreenKit.Hex("0A120EE8"), 18);
                ScreenKit.Rim(plate.transform, p == 0 ? Amber : new Color(1, 1, 1, .35f), 18, p == 0 ? 3 : 2);
                float w = 460 - p * 30;
                ScreenKit.Txt(plate.transform, p + 1 + ".", -w / 2 + 34, 0, 50, 50, 28, p == 0 ? Amber : Color.white, heavy: true);
                var no = ScreenKit.Plate(plate.transform, -w / 2 + 84, 0, 40, 40, Silks[horse], 11);
                ScreenKit.Txt(no.transform, (horse + 1).ToString(), 0, 0, 40, 40, 23, Color.white, heavy: true);
                ScreenKit.Txt(plate.transform, RaceGame.Names[race.Name[horse]], 50, 0, w - 150, 50, 27, Color.white, TextAnchor.MiddleLeft, true);
                var r = plate.rectTransform;
                float wait = p * .12f;
                StartCoroutine(Enter());
                IEnumerator Enter() { for (float t = -wait; t < .35f && r; t += Time.unscaledDeltaTime) { r.localScale = Vector3.one * ScreenKit.Back(Mathf.Clamp01(t / .35f)); yield return null; } if (r) r.localScale = Vector3.one; }
            }
        }

        // Atları, tribünü ve bitiş çizgisini kameraya göre yerleştirir.
        void Place()
        {
            float pw = scenery[0].rectTransform.sizeDelta.x, y = scenery[0].rectTransform.anchoredPosition.y, back = camera * .55f;
            int first = Mathf.FloorToInt((back - vw / 2) / pw + .5f);
            for (int i = 0; i < scenery.Length; i++)
            {
                int k = first + i;
                scenery[i].rectTransform.anchoredPosition = new Vector2(k * pw - back, y);
                scenery[i].uvRect = (k & 1) == 0 ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            }
            // Toprak ve üstündeki izler atlarla aynı hızda akar.
            dirt.Begin();
            float deep = ground + vh / 2;
            dirt.Add(0, ground - deep / 2, vw + 20, deep, plain, ScreenKit.Hex("9A6E4C"));
            for (int i = 0; i < 90; i++)
            {
                float row = (i * 37 % 90) / 90f, wide = 40 + i * 53 % 90, x = Mathf.Repeat(i * 211.3f - camera, vw + 300) - vw / 2 - 150;
                dirt.Add(x, ground - 6 - row * (deep - 12), wide * (.6f + row), 3 + 4 * row, plain, i % 3 == 0 ? new Color(1, .9f, .75f, .16f) : new Color(.25f, .12f, .05f, .20f));
            }
            for (int i = 1; i < RaceGame.Horses; i++) dirt.Add(0, ground - i * lane - 4, vw + 20, 2, plain, new Color(1, 1, 1, .13f));
            // Çıkış çizgisi, parmaklık boyunca mesafe direkleri ve bitiş takı.
            float unit = Mathf.Lerp(.5f, 1, zoom), nose = -camera - vw * .22f;
            dirt.Add(nose + 8, ground - deep / 2, 7, deep, plain, new Color(1, 1, 1, .8f));
            for (int i = 1; i < 8; i++)
                for (int k = 0; k < 5; k++) dirt.Add(nose + Length * i / 8, ground + (k + .5f) * 26 * unit, 11 * unit, 26 * unit, plain, k % 2 == 0 ? Color.white : ScreenKit.Hex("E8303A"));
            float end = nose + Length, cell = 23 * unit;
            for (int r = 0; r < 14; r++) for (int c = 0; c < 2; c++)
                dirt.Add(end + (c + .5f) * cell, ground - (r + .5f) * deep / 14, cell, deep / 14 + .5f, plain, (r + c) % 2 == 0 ? Color.white : ScreenKit.Hex("16161C"));
            dirt.Add(end + cell, ground + 118 * unit, 15 * unit, 236 * unit, plain, ScreenKit.Hex("F4F6FA"));
            for (int r = 0; r < 4; r++) for (int c = 0; c < 7; c++)
                dirt.Add(end + cell + (c + .5f) * cell, ground + 236 * unit - (r + .5f) * cell + Mathf.Sin(Time.unscaledTime * 5 - c * .7f) * c * .9f * unit, cell + .5f, cell + .5f, plain, (r + c) % 2 == 0 ? Color.white : ScreenKit.Hex("16161C"));
            dirt.End();
            shade.Begin();
            horses.Begin();
            dust.Begin();
            float now = Time.unscaledTime;
            for (int i = 0; i < RaceGame.Horses; i++)
            {
                float scale = 1.02f + i * .05f, h = lane * 2.3f * scale, w = h * 4 / 3;
                // Atın burnu yolun ölçüldüğü noktadır.
                float x = at[i] - camera - vw * .22f - w * .42f, foot = ground - (i + .92f) * lane, hy = foot + h * .47f;
                int frame = running ? (int)(stride[i] * 3) % 8 : 3;
                if (!running && at[i] == 0) frame = 0;
                shade.Add(x + w * .02f, foot + h * .03f, w * .95f, h * .22f, QuadSheet.Cell(0, 4, 4), new Color(0, 0, 0, .6f));
                horses.Add(x, hy, w, h, new Vector4(frame / 8f, 1 - (i + 1) / 6f, (frame + 1) / 8f, 1 - i / 6f), Color.white);
                ((RectTransform)tags[i].transform).anchoredPosition = new Vector2(x - w * .02f, hy + h * .03f);
                tags[i].transform.localScale = Vector3.one * (h / 150);
                if (!running) continue;
                for (int k = 0; k < 5; k++)
                {
                    float q = Mathf.Repeat(now * 2.2f + k * .2f + i * .37f, 1);
                    dust.Add(x - w * (.30f + .55f * q), foot + h * (.03f + .14f * q), h * (.16f + .42f * q), h * (.16f + .42f * q), QuadSheet.Cell(4, 4, 4), new Color(.80f, .64f, .48f, .42f * (1 - q)));
                }
            }
            shade.End();
            horses.End();
            dust.End();
        }

        internal override void Shut() { Hidden = 0; ScreenSound.Hum(null); }
    }
}
