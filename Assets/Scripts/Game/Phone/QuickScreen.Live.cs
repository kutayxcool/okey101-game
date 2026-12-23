using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Casino;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>Canlı masaların ortak yayını: krupiye, canlı işareti, izleyen sayısı ve krupiyenin sözleri.</summary>
    internal abstract class LiveScreen : QuickScreen
    {
        Image dealer;
        Text viewers, words;
        CanvasGroup bubble;
        float blink, poseUntil, talkUntil, nextCount;
        int pose, crowd;
        Vector2 stand;

        protected void Broadcast(float x, float y, float size)
        {
            stand = new Vector2(x, y);
            dealer = ScreenKit.Pic(Stage, "q_krupiye0", x, y, size, size);
            ScreenKit.Shade(dealer, -6, .4f);
            var live = ScreenKit.Plate(Stage, -SW / 2 + 110, H / 2 - 34, 190, 42, ScreenKit.Hex("07060FD8"), 18);
            var dot = ScreenKit.Plate(live.transform, -74, 0, 14, 14, ScreenKit.Hex("FF3040"), 7);
            dot.gameObject.AddComponent<Beat>();
            viewers = ScreenKit.Txt(live.transform, "", 14, 0, 150, 36, 18, Color.white, heavy: true);
            crowd = UnityEngine.Random.Range(180, 900);
            var talk = ScreenKit.Plate(Stage, x + size * .30f + 128, y + size * .30f, 250, 62, Color.white, 22);
            words = ScreenKit.Txt(talk.transform, "", 0, 0, 236, 56, 20, ScreenKit.Hex("2A1030"), heavy: true);
            bubble = talk.gameObject.AddComponent<CanvasGroup>();
            bubble.alpha = 0;
            bubble.blocksRaycasts = false;
        }

        // Son sonuçlar yayın işaretinin altında durur.
        protected override void BuildPanel() => history.anchoredPosition += Vector2.down * 50;

        protected void Pose(int p, float seconds) { pose = p; poseUntil = Time.unscaledTime + seconds; }

        protected void Talk(string text, string voice = null, float seconds = 2.2f)
        {
            words.text = text;
            talkUntil = Time.unscaledTime + seconds;
            if (voice != null) ScreenSound.Voice("krupiye/" + voice);
        }

        protected override void Update()
        {
            base.Update();
            float now = Time.unscaledTime;
            if (now > nextCount) { nextCount = now + UnityEngine.Random.Range(1.5f, 4); crowd = Mathf.Max(120, crowd + UnityEngine.Random.Range(-9, 11)); viewers.text = $"CANLI   {crowd} kişi"; }
            if (now > blink + .14f) blink = now + UnityEngine.Random.Range(1.6f, 4.5f);
            int show = now < poseUntil ? pose : now > blink ? 2 : 0;
            dealer.sprite = ScreenKit.Art("q_krupiye" + show);
            dealer.rectTransform.anchoredPosition = stand + new Vector2(Mathf.Sin(now * .9f) * 2.5f, Mathf.Sin(now * 1.7f) * 3);
            bubble.alpha = Mathf.MoveTowards(bubble.alpha, now < talkUntil ? 1 : 0, Time.unscaledDeltaTime * 6);
        }
    }

    internal sealed class Beat : MonoBehaviour
    {
        void Update() => transform.localScale = Vector3.one * (1 + .22f * Mathf.Sin(Time.unscaledTime * 5));
    }

    // ---------- Canlı rulet ----------

    /// <summary>Rulet tahtasında fare ya da parmağın yerini bildirir.</summary>
    internal sealed class BoardPad : MonoBehaviour, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler
    {
        internal Action<Vector2, bool> At;                 // yer, tıklandı mı
        internal Action Left;
        void Tell(PointerEventData e, bool click)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.enterEventCamera ? e.enterEventCamera : e.pressEventCamera, out var p)) At?.Invoke(p, click);
        }
        public void OnPointerClick(PointerEventData e) => Tell(e, true);
        public void OnPointerMove(PointerEventData e) => Tell(e, false);
        public void OnPointerExit(PointerEventData e) => Left?.Invoke();
    }

    internal sealed class RouletteScreen : LiveScreen
    {
        protected override int PastColumns => 4;
        protected override int PastRows => 2;
        internal override void Try(int round) { Sync(); foreach (var (k, a) in new[] { (RouletteBetKind.Red, 0), (RouletteBetKind.Straight, 17), (RouletteBetKind.Corner, 8), (RouletteBetKind.Split, 20 * 37 + 23), (RouletteBetKind.Dozen, 1), (RouletteBetKind.SixLine, 5), (RouletteBetKind.Column, 2) }) table.Place(0, new RouletteBet(k, a, Bet)); PaintChips(); Refresh(); Press(); }
        const int MostStaked = 100000;
        Roulette table;
        float cw, ch;                                      // sayı kutusu
        RectTransform board, chips, wheel;
        Image ball;
        QuadSheet shine, trail;
        LightRing bulbs;
        Text hint;
        float spin, ballTurn, ballR, wheelR, ballWas, tail;
        bool resting = true;
        int rest;

        protected override void BuildStage()
        {
            table = new Roulette(new System.Random(Luck.Next(int.MaxValue)), SlotGame.MinBet, MostStaked);
            cw = (SW - 60) / 14.2f;
            ch = Mathf.Min(66, (H - 370) / 5f);
            float bh = ch * 5, by = -H / 2 + bh / 2 + 46;
            wheelR = Mathf.Min(168, (H - bh - 80) / 2);
            float wy = H / 2 - wheelR - 24, wx = SW / 2 - wheelR - 40;
            wheel = ScreenKit.Pic(Stage, "q_rulet", wx, wy, wheelR * 2, wheelR * 2).rectTransform;
            trail = QuadSheet.On(Stage, ScreenKit.Tex("parca"), true, "Topun izi");
            ball = ScreenKit.Pic(Stage, "q_civi", wx, wy, wheelR * .085f, wheelR * .085f);
            bulbs = LightRing.Round(Stage, wx, wy, wheelR + 11, 30, Amber, 9);
            rest = Luck.Next(37);
            float edge = by + bh / 2 + 12, tall = Mathf.Min(390, (H / 2 - edge) * 1.02f);
            Broadcast(-40, edge + tall * .42f, tall);

            board = ScreenKit.Plate(Stage, 0, by, cw * 14 + 24, bh + 24, ScreenKit.Hex("0A4A30"), 22).rectTransform;
            ScreenKit.Rim(board, ScreenKit.Hex("E8C060"), 22, 4);
            void Cell(float x, float y, float w, float h, string text, Color c, int size)
            {
                ScreenKit.Plate(board, x, y, w - 4, h - 4, c, 8);
                ScreenKit.Txt(board, text, x, y, w - 6, h - 6, size, Color.white, heavy: true);
            }
            Color red = ScreenKit.Hex("C81E32"), black = ScreenKit.Hex("17151F"), green = ScreenKit.Hex("118A4A"), felt = ScreenKit.Hex("0E5E3E");
            Cell(-6.5f * cw, ch, cw, ch * 3, "0", green, 32);
            for (int n = 1; n <= 36; n++) { var p = Num(n); Cell(p.x, p.y, cw, ch, n.ToString(), Roulette.IsRed(n) ? red : black, 27); }
            for (int c = 0; c < 3; c++) Cell(6.5f * cw, ch * c, cw, ch, "2:1", felt, 21);
            for (int d = 0; d < 3; d++) Cell((-4 + d * 4) * cw, -ch, cw * 4, ch, $"{d + 1}. DÜZİNE", felt, 21);
            string[] outs = { "1-18", "ÇİFT", "KIRMIZI", "SİYAH", "TEK", "19-36" };
            for (int i = 0; i < 6; i++) Cell((-5 + i * 2) * cw, -2 * ch, cw * 2, ch, outs[i], i == 2 ? red : i == 3 ? black : felt, 21);
            shine = QuadSheet.On(board, ScreenKit.Tex("ekran"));
            chips = ScreenKit.Node(board, 0, 0, 10, 10, "Fişler");
            var pad = ScreenKit.Node(board, 0, 0, cw * 14, bh, "Bahis alanı").gameObject.AddComponent<Image>();
            pad.color = Color.clear;
            var b = pad.gameObject.AddComponent<BoardPad>();
            b.At = Touch;
            b.Left = () => { shine.Clear(); hint.text = ""; };
            hint = ScreenKit.Shade(ScreenKit.Txt(Stage, "", -SW / 2 + 200, by + bh / 2 + 62, 360, 80, 22, Color.white, heavy: true));
        }

        // Sayının tahtadaki yeri: sütunlar soldan sağa, 1-2-3 alttan üste.
        Vector2 Num(int n) => n == 0 ? new Vector2(-6.5f * cw, ch) : new Vector2((-5.5f + (n - 1) / 3) * cw, (n - 1) % 3 * ch);

        protected override void BuildPanel()
        {
            Info(H / 2 - 222, 130, 18).text = "Bahis tutarını seç, tahtaya dokun. Kutuların arasına dokunursan iki, köşeye dokunursan dört sayıya birden oynarsın.";
            base.BuildPanel();
            Second.gameObject.SetActive(true);
            Talk("Hoş geldin! Bahisler açık.", "bahisler", 3);
        }

        // Dokunulan yerin bahsi: kenara yakınsa komşu sayılarla birleşir.
        (bool found, RouletteBetKind kind, int a) Find(Vector2 p)
        {
            RouletteBetKind kind = default;
            int a = 0;
            float x = p.x / cw + 6, y = p.y / ch + .5f;    // x: 0-12 sayı sütunları, y: 0-3 sayı sıraları
            if (y < -1) { int i = Mathf.Clamp(Mathf.FloorToInt(x / 2), 0, 5); if (x < 0 || x > 12) return (false, kind, a); kind = i switch { 0 => RouletteBetKind.Low, 1 => RouletteBetKind.Even, 2 => RouletteBetKind.Red, 3 => RouletteBetKind.Black, 4 => RouletteBetKind.Odd, _ => RouletteBetKind.High }; return (true, kind, a); }
            if (y < 0) { if (x < 0 || x > 12) return (false, kind, a); kind = RouletteBetKind.Dozen; a = Mathf.Clamp((int)(x / 4), 0, 2); return (Edge(), kind, a); }
            if (x > 12) { kind = RouletteBetKind.Column; a = Mathf.Clamp((int)y, 0, 2); return (true, kind, a); }
            if (x < -.18f) return (true, kind, a);                    // sıfır
            return (Edge(), kind, a);

            bool Edge()
            {
                int col = Mathf.Clamp(Mathf.FloorToInt(x), 0, 11), row = Mathf.Clamp(Mathf.FloorToInt(y), 0, 2);
                float fx = x - col, fy = y - row;
                const float near = .2f;
                bool left = fx < near, right = fx > 1 - near && col < 11, low = fy < near, high = fy > 1 - near && row < 2;
                if (y < 0 ? y < -near : false) return true; // düzine
                int n = 3 * col + row + 1;
                if (low && row == 0 || y < 0)              // alt kenar: üçlü sıra, iki sıra arası altılı
                {
                    if (left && col > 0 || right) { kind = RouletteBetKind.SixLine; a = right ? col : col - 1; return true; }
                    if (left) { kind = RouletteBetKind.Corner; a = 0; return true; }
                    kind = RouletteBetKind.Street;
                    a = col;
                    return true;
                }
                if (left && col == 0)                      // sıfırla komşular
                {
                    if (low || high) { kind = RouletteBetKind.Trio; a = (high ? row : row - 1); return true; }
                    kind = RouletteBetKind.Split;
                    a = n;
                    return true;
                }
                if ((left || right) && (low || high))
                {
                    kind = RouletteBetKind.Corner;
                    a = 3 * (right ? col : col - 1) + (high ? row : row - 1) + 1;
                    return true;
                }
                if (left || right) { int m = right ? n : n - 3; kind = RouletteBetKind.Split; a = m * 37 + m + 3; return true; }
                if (low || high) { int m = high ? n : n - 1; kind = RouletteBetKind.Split; a = m * 37 + m + 1; return true; }
                kind = RouletteBetKind.Straight;
                a = n;
                return true;
            }
        }

        // Bahsin fişinin durduğu yer.
        Vector2 Spot(RouletteBetKind kind, int a)
        {
            switch (kind)
            {
                case RouletteBetKind.Column: return new Vector2(6.5f * cw, ch * a);
                case RouletteBetKind.Dozen: return new Vector2((-4 + a * 4) * cw, -ch);
                case RouletteBetKind.Low: return new Vector2(-5 * cw, -2 * ch);
                case RouletteBetKind.Even: return new Vector2(-3 * cw, -2 * ch);
                case RouletteBetKind.Red: return new Vector2(-cw, -2 * ch);
                case RouletteBetKind.Black: return new Vector2(cw, -2 * ch);
                case RouletteBetKind.Odd: return new Vector2(3 * cw, -2 * ch);
                case RouletteBetKind.High: return new Vector2(5 * cw, -2 * ch);
                case RouletteBetKind.Street: return new Vector2((-5.5f + a) * cw, -ch * .5f);
                case RouletteBetKind.SixLine: return new Vector2((-5 + a) * cw, -ch * .5f);
                case RouletteBetKind.Trio: return new Vector2(-6 * cw, ch * (a + .5f));
                case RouletteBetKind.Corner when a == 0: return new Vector2(-6 * cw, -ch * .5f);
                case RouletteBetKind.Split when a < 37: return new Vector2(-6 * cw, ch * (a - 1));
            }
            Vector2 sum = default;
            var numbers = Roulette.Cover(kind, a);
            foreach (int n in numbers) sum += Num(n);
            return sum / numbers.Length;
        }

        void Touch(Vector2 p, bool click)
        {
            var (found, kind, a) = Find(p);
            if (On || !found || Roulette.Cover(kind, a) == null) { shine.Clear(); return; }
            var numbers = Roulette.Cover(kind, a);
            Light(numbers, new Color(1, 1, 1, .34f));
            hint.text = $"{Roulette.BetName(kind, a)}\n<size=19><color=#8AF0A0>{36 / numbers.Length} kat döner</color></size>";
            if (!click) return;
            Sync();
            if (table.Place(0, new RouletteBet(kind, a, Bet))) { ScreenSound.Play("klik", .8f, UnityEngine.Random.Range(.95f, 1.08f)); PaintChips(); Refresh(); if (chips.childCount > 0) Punch.Hit(chips.GetChild(chips.childCount - 1), .4f); Sparks.Wave(Spot(kind, a) + board.anchoredPosition + World(0, 0), Amber, 110, .35f); }
            else if (table.Staked(0) + Bet > Wallet.Balance) App.Short((table.Staked(0) + Bet) * 100L);
            else App.Say($"Bir turda en çok {ScreenKit.Cash(MostStaked)} oynanır.", "FF9E94");
        }

        void Light(int[] numbers, Color c)
        {
            shine.Begin();
            foreach (int n in numbers) { var at = Num(n); shine.Add(at.x, at.y, cw - 4, n == 0 ? ch * 3 - 4 : ch - 4, new Vector4(0, 0, 1, 1), c); }
            shine.End();
        }

        void Sync() => table.SetBank(0, (int)Math.Min(int.MaxValue / 2, Math.Max(0, Wallet.Balance - table.Staked(0))));

        void PaintChips()
        {
            ScreenKit.Wipe(chips);
            foreach (var b in table.Bets(0))
            {
                var at = Spot(b.Kind, b.A);
                var c = ScreenKit.Pic(chips, "q_cip", at.x, at.y, 46, 46);
                ScreenKit.Shade(c, -3, .5f);
                ScreenKit.Shade(ScreenKit.Txt(c.transform, ScreenKit.Short(b.Amount), 0, 0, 46, 30, b.Amount >= 10000 ? 12 : 14, Color.white, heavy: true), -1, .8f);
            }
        }

        protected override void Extra()
        {
            if (On) return;
            if (table.Staked(0) > 0) table.Clear(0);
            else { Sync(); if (!table.Repeat(0)) App.Say("Son bahislerine bakiyen yetmiyor.", "FF9E94"); }
            ScreenSound.Play("klik");
            PaintChips();
            Refresh();
        }

        protected override void Refresh()
        {
            base.Refresh();
            int staked = table.Staked(0);
            Face(Go, staked > 0 ? $"ÇEVİR\n<size=22>{ScreenKit.Cash(staked)}</size>" : "Bahis koy", staked > 0 ? "2FA84A" : "3A3560", !On && staked > 0);
            Face(Second, staked > 0 ? "Bahisleri kaldır" : "Son bahisleri koy", "4A3FA8", !On && (staked > 0 || table.HasLastBets(0)));
        }

        protected override void Press()
        {
            int staked = table.Staked(0);
            if (On || staked == 0 || !Take(staked * 100L, Bet)) return;
            StartCoroutine(Turn(staked));
        }

        IEnumerator Turn(int staked)
        {
            On = true;
            Refresh();
            shine.Clear();
            hint.text = "";
            int result = table.Spin();
            table.Settle();
            long prize = table.LastWin(0) * 100L;
            int factor = (int)(prize / staked);
            Hidden = prize;
            Give(prize, factor);
            Talk("Bahisler kapandı.", "kapandi");
            Pose(1, 1.6f);
            bulbs.Now = LightRing.Beat.Spin;
            ScreenSound.Play("top_doner", .7f);
            resting = false;
            // Top tekerleğin tersine döner, yavaşlayınca sonuç gözüne düşer.
            float from = ballTurn, slot = Pocket(result);
            const float seconds = 6.4f;
            float wheelEnd = spin + 300 * seconds * .55f;
            float land = Mathf.Repeat(wheelEnd - slot, 360) - Mathf.Repeat(from, 360);
            float go = -360 * 9 + (land > 0 ? land - 360 : land);
            float wheelFrom = spin;
            bool dropped = false;
            yield return Over(seconds, t =>
            {
                spin = Mathf.Lerp(wheelFrom, wheelEnd, 1 - Mathf.Pow(1 - t, 1.6f));
                ballTurn = from + go * (1 - Mathf.Pow(1 - t, 2.3f));
                float fall = Mathf.Clamp01((t - .74f) / .2f);
                ballR = Mathf.Lerp(.93f, .72f, fall) + .045f * Mathf.Abs(Mathf.Sin(fall * Mathf.PI * 3)) * (1 - fall);
                if (fall > 0 && !dropped) { dropped = true; bulbs.Now = LightRing.Beat.Hot; ScreenSound.Play("top_duser", .8f); }
                if (fall is > 0 and < 1 && UnityEngine.Random.value < Time.unscaledDeltaTime * 24) Sparks.Spray(ball.rectTransform.anchoredPosition + World(0, 0), Vector2.up, 3.14f, 2, 240, Color.white, 22);
            });
            rest = result;
            resting = true;
            Color c = result == 0 ? ScreenKit.Hex("3AE07A") : Roulette.IsRed(result) ? ScreenKit.Hex("FF5A6A") : ScreenKit.Hex("E6E2F4");
            Past(result.ToString(), c);
            Talk($"{result}, {Roulette.ColorName(result).ToLower(ScreenKit.Turkish)}.", null, 3);
            bulbs.Now = LightRing.Beat.Win;
            Sparks.Wave((Vector2)wheel.anchoredPosition + World(0, 0), c, wheelR * 3);
            var cell = board.anchoredPosition + Num(result) + World(0, 0);
            Sparks.Wave(cell, ScreenKit.Hex("FFE08A"), 300, .6f);
            Sparks.Spray(cell, Vector2.up, 3.14f, 18, 520, ScreenKit.Hex("FFE08A"), 40);
            // Kazanan fişler parlar, kaybedenler krupiyeye süpürülür.
            var swept = new List<(RectTransform chip, Vector2 at)>();
            for (int i = 0; i < chips.childCount && i < table.Bets(0).Count; i++)
            {
                var b = table.Bets(0)[i];
                var chip = (RectTransform)chips.GetChild(i);
                if (Array.IndexOf(Roulette.Cover(b.Kind, b.A), result) < 0) { swept.Add((chip, chip.anchoredPosition)); continue; }
                Punch.Hit(chip, .5f);
                Sparks.Twinkle(chip.anchoredPosition + board.anchoredPosition + World(0, 0), 30, ScreenKit.Hex("FFE08A"), 6, 38);
                Sparks.Fly(chip.anchoredPosition + board.anchoredPosition + World(0, 0), PurseAt, 5, 40, .5f);
            }
            StartCoroutine(Over(.55f, t => { foreach (var (chip, at) in swept) if (chip) { chip.anchoredPosition = Vector2.Lerp(at, new Vector2(-40, ch * 4.2f), t * t); chip.localScale = Vector3.one * (1 - t); } }));
            for (int i = 0; i < 6; i++) { Light(new[] { result }, new Color(1, .9f, .3f, i % 2 == 0 ? .75f : .2f)); yield return Wait(.13f); }
            Light(new[] { result }, new Color(1, .9f, .3f, .6f));
            if (prize > 0) { Pose(3, 2.2f); yield return Prize(prize, factor, 60); yield return Wait(.6f); }
            else { ScreenSound.Play("kaybet", .5f); Banner(result.ToString(), Roulette.ColorName(result) + "  ·  bu sefer olmadı", c, 60, 1.4f); yield return Wait(1); }
            table.NewRound();
            PaintChips();
            shine.Clear();
            On = false;
            bulbs.Now = LightRing.Beat.Idle;
            Refresh();
            Talk("Bahisler açık.", "bahisler");
        }

        // Tekerlek düzken sayının üstten saat yönüne açısı.
        static float Pocket(int n) => Array.IndexOf(Roulette.WheelOrder, n) * 360f / 37;

        protected override void Update()
        {
            base.Update();
            if (resting) { spin += Time.unscaledDeltaTime * 14; ballTurn = spin - Pocket(rest); ballR = .72f; }
            wheel.localRotation = Quaternion.Euler(0, 0, spin);
            float a = (90 + ballTurn) * Mathf.Deg2Rad;
            ball.rectTransform.anchoredPosition = wheel.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * wheelR * ballR;
            // Hızlı dönerken topun arkasında ışık kuyruğu kalır.
            float moved = Mathf.Clamp(Mathf.DeltaAngle(ballWas, ballTurn), -40, 40);
            ballWas = ballTurn;
            tail = Mathf.Lerp(tail, resting ? 0 : Mathf.Abs(moved) / Mathf.Max(.001f, Time.unscaledDeltaTime) * .12f, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 8));
            trail.Begin();
            if (tail > 2)
                for (int i = 1; i <= 12; i++)
                {
                    float b = a + Mathf.Min(90, tail) * i / 12 * Mathf.Deg2Rad, c = a + Mathf.Min(90, tail) * (i - 1) / 12 * Mathf.Deg2Rad;
                    trail.Beam(wheel.anchoredPosition + new Vector2(Mathf.Cos(c), Mathf.Sin(c)) * wheelR * ballR, wheel.anchoredPosition + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * wheelR * ballR, wheelR * .06f * (1 - i / 14f), new Color(1, 1, 1, .7f * (1 - i / 12f)));
                }
            trail.End();
        }

        internal override void Shut() => Hidden = 0;
    }

    // ---------- Canlı yirmibir ----------

    internal sealed class BlackjackScreen : LiveScreen
    {
        protected override int PastColumns => 2;
        protected override int PastRows => 4;
        internal override void Try(int round) { Press(); StartCoroutine(Hand()); IEnumerator Hand() { while (On) { answer ??= round == 1; if (Playing && !dealing) { var h = game.Hands(0)[game.TurnHand]; Do(game.CanSplit(0) ? 3 : h.Total is 10 or 11 && game.CanDouble(0) ? 2 : h.Total < 16 ? 0 : 1); } yield return null; } } }
        sealed class View { public RoundPic Pic; public Vector2 To; public float Turn; public bool Down; }

        Shoe shoe;
        Blackjack game;
        int spent;                                         // bu elde hesaptan çıkan toplam
        long bank;                                         // oyunun kasasında olması gereken
        RectTransform felt;
        Tap hit, stand, twice, split;
        readonly List<List<View>> mine = new();
        readonly List<View> house = new();
        readonly List<Text> labels = new();
        Text houseLabel;
        bool dealing;
        bool? answer;                                      // sigorta cevabı
        const float CardH = 176;

        protected override void BuildStage()
        {
            shoe = new Shoe(new System.Random(Luck.Next(int.MaxValue)), 6, 78);
            float edge = H / 2 - 262;                      // masanın kenarı
            Broadcast(-SW * .24f, edge + 132, 310);
            float deep = edge + H / 2;
            ScreenKit.Pic(Stage, "b17", 0, edge - deep / 2, SW, deep, false);
            ScreenKit.Plate(Stage, 0, edge, SW + 40, 30, ScreenKit.Hex("5A2A12"), 0, .5f);
            ScreenKit.Plate(Stage, 0, edge + 13, SW + 40, 3, ScreenKit.Hex("E8B870", .7f), 0);
            ScreenKit.Shade(ScreenKit.Txt(Stage, "BLACKJACK 3 : 2 ÖDER", 0, 2, SW, 46, 32, ScreenKit.Hex("E8D28A", .8f), heavy: true));
            ScreenKit.Txt(Stage, "Krupiye 17'de durur  ·  Sigorta 2 : 1", 0, -28, SW, 30, 20, ScreenKit.Hex("E8D28A", .6f));
            // Kart dağıtma kutusu
            CardPic(Stage, Closed, SW / 2 - 110, H / 2 - 108, 130).rectTransform.localRotation = Quaternion.Euler(0, 0, 24);
            CardPic(Stage, Closed, SW / 2 - 106, H / 2 - 104, 130).rectTransform.localRotation = Quaternion.Euler(0, 0, 24);
            felt = ScreenKit.Node(Stage, 0, 0, SW, H, "Kartlar");
            houseLabel = Tag(0, 0);
            Tap Move(int i, string text, string hex, Action a)
            {
                var b = ScreenKit.Btn(Stage, (i - 1.5f) * 216, -H / 2 + 46, 204, 66, text, ScreenKit.Hex(hex), a, 24, 22);
                ScreenKit.Rim(b.transform, new Color(1, 1, 1, .35f), 22, 2);
                return b;
            }
            hit = Move(0, "KART ÇEK", "2FA84A", () => Do(0));
            stand = Move(1, "DUR", "C8303E", () => Do(1));
            twice = Move(2, "KATLA", "E8901A", () => Do(2));
            split = Move(3, "BÖL", "2A7AE8", () => Do(3));
        }

        Text Tag(float x, float y)
        {
            var p = ScreenKit.Plate(felt, x, y, 96, 40, ScreenKit.Hex("07060FE0"), 18);
            var t = ScreenKit.Txt(p.transform, "", 0, 0, 200, 36, 22, Color.white, heavy: true);
            p.gameObject.SetActive(false);
            return t;
        }

        protected override void BuildPanel()
        {
            Info(H / 2 - 222, 130, 18).text = "21'e en çok yaklaşan kazanır. As 1 ya da 11, resimli kartlar 10 sayılır.";
            base.BuildPanel();
            Talk("Hoş geldin! Bahsini koy.", "bahisler", 3);
        }

        bool Playing => On && game != null && game.Stage == BjStage.Playing;

        protected override void Refresh()
        {
            base.Refresh();
            Face(Go, "KART DAĞIT", "2FA84A", !On);
            bool can = Playing && !dealing;
            hit.Enabled = stand.Enabled = can;
            twice.Enabled = can && game.CanDouble(0);
            split.Enabled = can && game.CanSplit(0);
        }

        internal override void Hit() { if (App.Popped) return; if (Playing) Do(0); else if (!On) Press(); }

        protected override void Press()
        {
            // Masa sentle oynar: bir dolarlık elde 3:2 ödeme ve sigorta küsuratını yitirmez.
            int stake = Bet * 100;
            if (On || !Take(stake, Bet)) return;
            // Her el için en küçük bahis o elin bahsidir; deste eller arasında sürer.
            game = new Blackjack(null, stake, shoe);
            spent = stake;
            game.SetBank(0, stake + Room());
            game.PlaceBet(0, stake);
            game.Deal();
            bank = Room();
            On = true;
            foreach (var h in mine) foreach (var v in h) Destroy(v.Pic.gameObject);
            foreach (var v in house) Destroy(v.Pic.gameObject);
            foreach (var l in labels) Destroy(l.transform.parent.gameObject);
            mine.Clear();
            house.Clear();
            labels.Clear();
            houseLabel.transform.parent.gameObject.SetActive(false);
            StartCoroutine(Run());
        }

        // Katlama ve bölme için oyunun gördüğü para: gerçek bakiye.
        int Room() => (int)Math.Min(1000000000, Wallet.Cents);

        void Do(int move)
        {
            if (!Playing || dealing) return;
            int stake = game.Hands(0)[game.TurnHand].Bet;
            if (move >= 2)
            {
                if (move == 2 ? !game.CanDouble(0) : !game.CanSplit(0)) return;
                if (!Take(stake, Bet)) return;
                spent += stake;
                bank -= stake;
            }
            string voice = move switch { 0 => "kart", 1 => "dur", 2 => "katla", _ => null };
            Talk(move switch { 0 => "Kart geliyor.", 1 => "Duruyorsun.", 2 => "Katladın, tek kart.", _ => "Böldün, bol şans." }, voice, 1.4f);
            _ = move switch { 0 => game.Hit(0), 1 => game.Stand(0), 2 => game.Double(0), _ => game.Split(0) };
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            dealing = true;
            Refresh();
            long prize = 0;
            if (game.Stage == BjStage.Settled) prize = Settle();
            yield return Show();
            if (game.Stage == BjStage.Insurance)
            {
                answer = null;
                int cost = Bet * 50;
                var box = ScreenKit.Plate(Stage, 0, 30, 560, 190, ScreenKit.Hex("0A0818F4"), 28);
                ScreenKit.Rim(box.transform, Amber, 28, 3);
                ScreenKit.Txt(box.transform, $"Krupiyenin açık kartı as.\nSigorta ister misin?  ({ScreenKit.Coins(cost)})", 0, 42, 520, 70, 25, Color.white, heavy: true);
                ScreenKit.Btn(box.transform, -120, -46, 210, 62, "Sigorta al", ScreenKit.Hex("2FA84A"), () => answer = true, 23);
                ScreenKit.Btn(box.transform, 120, -46, 210, 62, "İstemem", ScreenKit.Hex("C8303E"), () => answer = false, 23);
                while (answer == null) yield return null;
                Destroy(box.gameObject);
                bool take = answer.Value && Take(cost, Bet);
                if (take) { spent += cost; bank -= cost; }
                game.Insure(0, take);
                if (game.Stage == BjStage.Settled) { prize = Settle(); yield return Show(); }
            }
            dealing = false;
            Refresh();
            if (game.Stage != BjStage.Settled) yield break;
            // Sonuç
            for (int i = 0; i < game.Hands(0).Count; i++)
            {
                var h = game.Hands(0)[i];
                bool win = h.Outcome is BjOutcome.Win or BjOutcome.Blackjack;
                Punch.Hit(labels[i].transform.parent, .3f);
                Vector2 hand = default;
                foreach (var v in mine[i]) hand += v.To / mine[i].Count;
                if (win)
                {
                    Sparks.Wave(hand + World(0, 0), Lime, 420, .6f);
                    Sparks.Twinkle(hand + World(0, 0), 130, ScreenKit.Hex("FFE8A0"), 14, 54);
                    Sparks.Fly(hand + World(0, 0), PurseAt, 8, 42, .3f);
                    foreach (var v in mine[i]) Punch.Hit(v.Pic, .14f);
                }
                else if (h.Outcome != BjOutcome.Push) foreach (var v in mine[i]) { var pic = v.Pic; StartCoroutine(Over(.4f, t => { if (pic) pic.color = Color.Lerp(Color.white, new Color(.72f, .55f, .58f), t); })); }
                labels[i].text = Blackjack.OutcomeText(h.Outcome);
                labels[i].color = win ? Lime : h.Outcome == BjOutcome.Push ? Amber : Rose;
                ((RectTransform)labels[i].transform.parent).sizeDelta = new Vector2(170, 44);
            }
            long net = prize - spent;
            bool natural = game.Hands(0)[0].Outcome == BjOutcome.Blackjack;
            Past(net > 0 ? "+" + Brief(net) : net == 0 ? "0" : "−" + Brief(-net), net > 0 ? Lime : net == 0 ? Amber : Rose);
            if (natural)
            {
                Shake(8);
                for (int i = 0; i < 4; i++) Sparks.Firework(World((i - 1.5f) * SW * .24f, H * (.1f + .12f * (i % 2))), i % 2 == 0 ? Amber : Lime, 180, 28);
            }
            if (natural) Talk("Blackjack! Tebrikler.", "blackjack");
            else if (net > 0) Talk(Blackjack.Value(game.Dealer).total > 21 ? "Battım, kazandın." : "Kazandın, tebrikler!", Blackjack.Value(game.Dealer).total > 21 ? "battim" : "bol");
            else if (net == 0) Talk("Berabere, bahsin sende.", "tuttu");
            else Talk("Bu el bende.", null);
            if (net > 0) { Pose(3, 2); yield return Prize(prize, (int)(prize * 100 / spent), 20); }
            else { Hidden = 0; if (net < 0) ScreenSound.Play("kaybet", .5f); }
            yield return Wait(.5f);
            On = false;
            Refresh();
        }

        static string Brief(long cents) => cents % 100 == 0 ? ScreenKit.Short(cents / 100) : (cents / 100m).ToString("N2", ScreenKit.Turkish);

        long Settle()
        {
            long prize = Math.Max(0, game.Bank(0) - bank);
            Hidden = prize;
            Give(prize, (int)(prize * 100 / Math.Max(1, spent)));
            return prize;
        }

        // Ekrandaki kartları oyunun durumuna getirir; eksik kartlar sırayla dağıtılır.
        IEnumerator Show()
        {
            var hands = game.Hands(0);
            // Bölünmede ikinci kart yeni ele kayar.
            if (mine.Count > 0 && mine.Count < hands.Count)
            {
                int from = 0;
                while (from < mine.Count - 1 && mine[from].Count <= hands[from].Cards.Count && Same(mine[from], hands[from])) from++;
                var moved = mine[from][1];
                mine[from].RemoveAt(1);
                mine.Insert(from + 1, new List<View> { moved });
                labels.Insert(from + 1, Tag(0, 0));
                Place();
                yield return Wait(.35f);
            }
            while (mine.Count < hands.Count) { mine.Add(new List<View>()); labels.Add(Tag(0, 0)); }
            for (int n = 0; n < 12; n++)
            {
                for (int h = 0; h < hands.Count; h++)
                    while (mine[h].Count <= n && mine[h].Count < hands[h].Cards.Count) { Deal(mine[h], hands[h].Cards[mine[h].Count]); Place(); yield return Wait(.32f); Totals(); }
                if (n < 2 && house.Count == n) { Deal(house, n == 1 ? Closed : game.Dealer[0]); Place(); yield return Wait(.32f); Totals(); }
            }
            if (game.HoleHidden) { Turn(); yield break; }
            // Krupiye kapalı kartını açar, gerekirse çeker.
            Pose(1, 1);
            yield return Wait(.25f);
            var hole = house[1].Pic;
            ScreenSound.Play("kart");
            yield return Over(.14f, t => hole.rectTransform.localScale = new Vector3(1 - t, 1, 1));
            hole.Show(Card(game.Dealer[1]));
            yield return Over(.14f, t => hole.rectTransform.localScale = new Vector3(t, 1, 1));
            Totals();
            while (house.Count < game.Dealer.Count) { yield return Wait(.3f); Deal(house, game.Dealer[house.Count]); Place(); yield return Wait(.36f); Totals(); }
            yield return Wait(.25f);
        }

        bool Same(List<View> v, BjHand h) { for (int i = 0; i < v.Count; i++) if (v[i].Pic.Art != Card(h.Cards[i])) return false; return true; }

        void Deal(List<View> to, int id)
        {
            var c = CardPic(felt, id, SW / 2 - 110, H / 2 - 108, CardH);
            c.rectTransform.localRotation = Quaternion.Euler(0, 0, 24);
            to.Add(new View { Pic = c, Turn = 24 });
            ScreenSound.Play("kart", .8f, UnityEngine.Random.Range(.95f, 1.06f));
        }

        // Kartların ve yazıların yerleri: eller yan yana, kartlar üst üste biner.
        void Place()
        {
            float y = -H / 2 + 200, wide = Mathf.Min(320, (SW - 60) / Mathf.Max(1, mine.Count));
            for (int h = 0; h < mine.Count; h++)
            {
                float x = (h - (mine.Count - 1) / 2f) * wide;
                float gap = Mathf.Min(CardH * .7f + 8, (wide - CardH * .7f - 20) / Mathf.Max(1, mine[h].Count - 1));
                for (int i = 0; i < mine[h].Count; i++) mine[h][i].To = new Vector2(x + (i - (mine[h].Count - 1) / 2f) * gap, y);
                ((RectTransform)labels[h].transform.parent).anchoredPosition = new Vector2(x, y + CardH / 2 + 28);
            }
            float g = Mathf.Min(CardH * .7f + 8, 420f / Mathf.Max(1, house.Count - 1));
            for (int i = 0; i < house.Count; i++) house[i].To = new Vector2(90 + (i - (house.Count - 1) / 2f) * g, H / 2 - 226);
            ((RectTransform)houseLabel.transform.parent).anchoredPosition = new Vector2(90, H / 2 - 226 - CardH / 2 - 24);
        }

        void Totals()
        {
            for (int h = 0; h < mine.Count; h++)
            {
                var seen = game.Hands(0)[h].Cards.GetRange(0, Mathf.Min(mine[h].Count, game.Hands(0)[h].Cards.Count));
                if (seen.Count == 0) continue;
                var (total, soft) = Blackjack.Value(seen);
                labels[h].text = soft && total < 21 ? $"{total - 10}/{total}" : total.ToString();
                labels[h].color = total > 21 ? Rose : total == 21 ? Lime : Color.white;
                labels[h].transform.parent.gameObject.SetActive(true);
            }
            if (house.Count == 0) return;
            bool hidden = house.Count > 1 && house[1].Pic.Art == Card(Closed);
            var open = new List<int>();
            for (int i = 0; i < house.Count && i < game.Dealer.Count; i++) if (i != 1 || !hidden) open.Add(game.Dealer[i]);
            houseLabel.text = Blackjack.Value(open).total.ToString();
            houseLabel.transform.parent.gameObject.SetActive(true);
        }

        // Sırası gelen el parlar.
        void Turn()
        {
            for (int h = 0; h < mine.Count; h++) foreach (var v in mine[h]) v.Pic.color = mine.Count == 1 || h == game.TurnHand ? Color.white : new Color(.6f, .6f, .68f);
        }

        protected override void Update()
        {
            base.Update();
            float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 13);
            void Glide(View v)
            {
                v.Pic.rectTransform.anchoredPosition = Vector2.Lerp(v.Pic.rectTransform.anchoredPosition, v.To, k);
                v.Turn = Mathf.Lerp(v.Turn, 0, k);
                v.Pic.rectTransform.localRotation = Quaternion.Euler(0, 0, v.Turn);
                float far = (v.Pic.rectTransform.anchoredPosition - v.To).magnitude;
                // Havadaki kart büyük görünür, masaya değince küçük bir toz kaldırır.
                if (v.Down) return;
                v.Pic.rectTransform.localScale = Vector3.one * (1 + .22f * Mathf.Clamp01(far / 420));
                if (far > 14) return;
                v.Down = true;
                v.Pic.rectTransform.localScale = Vector3.one;
                Punch.Hit(v.Pic, .06f);
                Sparks.Spray(v.To + World(0, -CardH * .45f), Vector2.left, .4f, 4, 260, new Color(.8f, 1, .85f), 24);
                Sparks.Spray(v.To + World(0, -CardH * .45f), Vector2.right, .4f, 4, 260, new Color(.8f, 1, .85f), 24);
            }
            foreach (var h in mine) foreach (var v in h) Glide(v);
            foreach (var v in house) Glide(v);
        }

        // Yarım kalan el durarak bağlanır.
        internal override void Shut()
        {
            Hidden = 0;
            if (!On || game == null || game.Stage is BjStage.Settled or BjStage.Betting) return;
            if (game.Stage == BjStage.Insurance) game.Insure(0, false);
            for (int i = 0; i < 8 && game.Stage == BjStage.Playing; i++) game.Stand(0);
            if (game.Stage == BjStage.Settled) Settle();
            Hidden = 0;
            On = false;
        }
    }
}
