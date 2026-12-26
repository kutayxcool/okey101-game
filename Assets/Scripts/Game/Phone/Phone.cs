using System;
using System.Collections;
using Okey.Core.Career;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Kariyerdeki telefon: elde tutulan gövde, ana ekran ve gelen mesaj bandı. T ile açılır, saat akmaya devam eder.
    /// Kurallar ve para CareerState.Phone'dadır; sayfalar bu sınıfın öteki parçalarındadır.
    /// </summary>
    internal sealed partial class Phone : MonoBehaviour
    {
        internal static Phone Current { get; private set; }
        internal CareerRunner Runner { get; private set; }
        internal bool IsOpen { get; private set; }
        static CareerState S => CareerMode.State;
        static PhoneModel Model => S.PhoneModel;

        const float BodyW = 470, BodyH = 960, Lip = 14, WideW = 1620, WideH = 774;
        static readonly Vector2 seat = new(430, 0);
        static readonly Color soft = ScreenKit.Hex("A6AECB"), card = ScreenKit.Hex("1C2239"), back0 = ScreenKit.Hex("0E1222"), green = ScreenKit.Hex("4ADE80"), red = ScreenKit.Hex("FF7A7A"), amber = ScreenKit.Hex("FFD166");

        RectTransform canvas, rig, screen, page, bar, wide, banner;
        Image shade, hand;
        Text clock, power, bannerFrom, bannerText;
        Image charge;
        Action goBack;                      // açık sayfanın geri tuşu; null: ana ekran
        float W, H, bannerUntil, slide = 1; // slide: 1 cebinde, 0 elde
        int builtModel = -1, builtCover = -1;
        bool turning;
        Coroutine motion;
        MobileCasino casino;

        internal void Init(CareerRunner runner)
        {
            Current = this;
            Runner = runner;
            canvas = BigScreen.Canvas("Telefon", 300);
            var dark = ScreenKit.Node(canvas, name: "Karartma");
            ScreenKit.Fill(dark);
            shade = dark.gameObject.AddComponent<Image>();
            shade.color = Color.clear;
            shade.raycastTarget = false;
            Banner();
            StartMusic();
        }

        void OnDestroy()
        {
            if (casino) casino.Shut();
            ScreenSound.Quiet();
            if (canvas) Destroy(canvas.gameObject);
            if (Current == this) Current = null;
        }

        /// <summary>Telefondan para harcandı ya da geldi: kayıt ve göstergeler yenilenir.</summary>
        internal void Spent() => Runner.MoneyChanged();

        // ---------- Açma ve kapama ----------

        internal void Toggle()
        {
            if (IsOpen) Close();
            else if (!HouseHud.Paused) Open();
        }

        internal void Open()
        {
            IsOpen = true;
            HouseHud.OpenModal(Back, true);
            shade.raycastTarget = true;
            Build();
            ScreenSound.Play("ac");
            Move(true);
        }

        /// <summary>Esc: sayfa, ana ekran, cep sırasıyla geri gider.</summary>
        internal void Back()
        {
            if (turning) return;
            if (casino) { casino.Back(); return; }
            if (goBack != null) { ScreenSound.Play("kapat"); goBack(); return; }
            Close();
        }

        internal void Close(bool now = false)
        {
            if (!IsOpen) return;
            IsOpen = false;
            HouseHud.CloseModal();
            shade.raycastTarget = false;
            LeaveWide();
            goBack = null;
            CareerMode.Save();
            ScreenSound.Play("kapat");
            Move(false);
            if (now) { StopCoroutine(motion); slide = 1; Place(); }
        }

        void Move(bool up)
        {
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(Go());
            IEnumerator Go()
            {
                float to = up ? 0 : 1;
                while (Mathf.Abs(slide - to) > .001f)
                {
                    slide = Mathf.MoveTowards(slide, to, Time.unscaledDeltaTime * 3.6f);
                    Place();
                    yield return null;
                }
                Place();
            }
        }

        void Place()
        {
            if (!rig) return;
            float s = ScreenKit.InOut(slide);
            rig.gameObject.SetActive(slide < 1);
            rig.anchoredPosition = seat + new Vector2(90 * s, -1180 * s);
            rig.localRotation = Quaternion.Euler(0, 0, -9 * s);
            shade.color = new Color(0, 0, 0, .34f * (1 - s));
            if (slide >= 1 && !IsOpen) { Wipe(); }
        }

        // Cebe giren telefonun sayfası ve dokuları bellekte durmasın.
        void Wipe()
        {
            if (page) Destroy(page.gameObject);
            page = null;
        }

        // ---------- Gövde ----------

        void Build()
        {
            var p = S.Phone;
            if (!rig || builtModel != p.model || builtCover != p.cover)
            {
                if (rig) Destroy(rig.gameObject);
                rig = ScreenKit.Node(canvas, seat.x, seat.y, BodyW, BodyH, "El ve telefon");
                rig.SetSiblingIndex(1);
                builtModel = p.model;
                builtCover = p.cover;
                if (Model.Smart) Smart(); else Buttons();
                rig.anchoredPosition = seat + Vector2.down * 1180;
            }
            if (Model.Smart) Home(); else Idle();
        }

        /// <summary>Çerçevenin rengi: kılıfsızsa modelin metali.</summary>
        static Color Metal() => S.Phone.model switch { 1 => ScreenKit.Hex("C4CCD8"), 2 => ScreenKit.Hex("5A6072"), _ => ScreenKit.Hex("FFCB52") };

        static Image Frame(Transform parent, string art, float w, float h, float scale, Color tint)
        {
            var i = ScreenKit.Pic(parent, art, 0, 0, w, h, false);
            i.type = Image.Type.Sliced;
            i.pixelsPerUnitMultiplier = scale;
            i.color = tint;
            return i;
        }

        static void Case(Transform parent, float w, float h, float scale)
        {
            if (S.Phone.cover > 0)
            {
                var hue = ScreenKit.Hex(PhoneShop.Covers[S.Phone.cover].hex);
                Frame(parent, "ekran", w + 20, h + 20, scale, hue * .82f + Color.black * .18f);
                Frame(parent, "kenar", w + 20, h + 20, scale, Color.Lerp(hue, Color.white, .18f));
            }
            Frame(parent, "ekran", w - 6, h - 6, scale, ScreenKit.Hex("050608"));
        }

        static void Ring(Transform parent, float w, float h, float scale)
        {
            Frame(parent, "siyah", w, h, scale, Color.white);
            Frame(parent, "kenar", w, h, scale, Metal());
        }

        void Smart()
        {
            const float scale = 1.6f;
            Case(rig, BodyW, BodyH, scale);
            // Yan tuşlar
            ScreenKit.Plate(rig, BodyW / 2 + 1, 150, 6, 96, Metal() * .8f, 3).transform.SetAsFirstSibling();
            ScreenKit.Plate(rig, -BodyW / 2 - 1, 210, 6, 70, Metal() * .8f, 3).transform.SetAsFirstSibling();
            bool old = S.Phone.model == 1;
            W = BodyW - Lip * 2;
            H = BodyH - Lip * 2 - (old ? 108 : 0);
            screen = ScreenKit.Node(rig, 0, old ? 4 : 0, W, H, "Ekran");
            var glass = screen.gameObject.AddComponent<Image>();
            glass.color = Color.black;
            if (old) screen.gameObject.AddComponent<RectMask2D>();
            else
            {
                // Kenardan kenara ekranın köşeleri yuvarlaktır.
                glass.sprite = ScreenKit.Art("ekran");
                glass.type = Image.Type.Sliced;
                glass.pixelsPerUnitMultiplier = 1.7f;
                screen.gameObject.AddComponent<Mask>();
            }
            Ring(rig, BodyW, BodyH, scale);
            if (old)
            {
                // Eski kasa: üstte hoparlör, altta ana ekran düğmesi.
                ScreenKit.Plate(rig, 0, BodyH / 2 - 38, 74, 8, ScreenKit.Hex("24262C"), 4);
                ScreenKit.Plate(rig, -62, BodyH / 2 - 38, 12, 12, ScreenKit.Hex("1A2438"), 6);
                var home = ScreenKit.Plate(rig, 0, -BodyH / 2 + 41, 50, 50, ScreenKit.Hex("0C0D10"), 25);
                home.raycastTarget = true;
                ScreenKit.Rim(home.transform, ScreenKit.Hex("8A93A6"), 25, 2.5f);
                Tap.On(home, () => { if (goBack != null) Home(); else Close(); }, null).Hover = 1;
            }
            else
            {
                var eye = ScreenKit.Plate(rig, 0, BodyH / 2 - 34, 20, 20, Color.black, 10);
                ScreenKit.Plate(eye.transform, 0, 0, 9, 9, ScreenKit.Hex("16294A"), 4);
            }
            Hand("t_el1", BodyH * 2.6f / 2.04f);
            Status();
        }

        void Hand(string art, float side) => hand = ScreenKit.Pic(rig, art, 0, 0, side, side);

        void Status()
        {
            bar = ScreenKit.Node(screen, 0, H / 2 - 21, W, 42, "Durum çubuğu");
            clock = ScreenKit.Txt(bar, "", -W / 2 + 62, 0, 90, 30, 18, Color.white, TextAnchor.MiddleLeft, true);
            power = ScreenKit.Txt(bar, "", W / 2 - 78, 0, 60, 26, 14, Color.white, TextAnchor.MiddleRight, true);
            var cell = ScreenKit.Plate(bar, W / 2 - 31, 0, 28, 14, new Color(1, 1, 1, .28f), 4);
            charge = ScreenKit.Plate(cell.transform, 0, 0, 24, 10, Color.white, 3);
            ScreenKit.Plate(cell.transform, 16, 0, 3, 6, new Color(1, 1, 1, .5f), 1);
            for (int i = 0; i < 4; i++) ScreenKit.Plate(bar, W / 2 - 136 + i * 6, -5 + (4 + i * 3) / 2f, 4, 4 + i * 3, Color.white, 1);
        }

        internal static int Battery => Mathf.Clamp(100 - (int)((S.Data.minute - CareerState.WakeMinute) * (Model.Smart ? .056f : .012f)), 4, 100);

        void Update()
        {
            if (S == null) return;
            if (IsOpen && bar)
            {
                clock.text = S.Clock;
                power.text = "%" + Battery;
                charge.rectTransform.sizeDelta = new Vector2(24 * Battery / 100f, 10);
                charge.rectTransform.anchoredPosition = new Vector2(-12 + 12 * Battery / 100f, 0);
                charge.color = Battery <= 20 ? red : Color.white;
            }
            BannerStep();
            MusicStep();
            if (IsOpen) { ButtonKeys(); CameraStep(); }
        }

        // ---------- Sayfa ----------

        /// <summary>Boş ekran; eskisi silinir. back: geri tuşunun götürdüğü yer (null: telefon cebe girer).</summary>
        RectTransform Sheet(Action back, string art = null)
        {
            if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            goBack = back;
            tick = null;
            page = ScreenKit.Node(screen, 0, 0, W, H, "Sayfa");
            page.SetAsFirstSibling();
            page.gameObject.AddComponent<Image>().color = back0;
            if (art != null) ScreenKit.Cover(page, art, W, H);
            StartCoroutine(Appear(page));
            return page;
        }

        static IEnumerator Appear(RectTransform r)
        {
            var g = r.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 6.5f)
            {
                if (!r) yield break;
                g.alpha = .35f + .65f * t;
                r.localScale = Vector3.one * (.965f + .035f * ScreenKit.Out(t));
                yield return null;
            }
            if (!r) yield break;
            r.localScale = Vector3.one;
            Destroy(g);
        }

        Action tick; // açık sayfanın her kare yaptığı iş

        void LateUpdate() { if (IsOpen && page) tick?.Invoke(); }

        /// <summary>Başlıklı uygulama sayfası ve kaydırılan içeriği.</summary>
        Column App(string title, string hue, Action back, float foot = 0, string note = null)
        {
            var p = Sheet(back);
            var glow = ScreenKit.Plate(p, 0, H / 2 - 64, W, 128, ScreenKit.Hex(hue), 0);
            glow.color = Color.Lerp(ScreenKit.Hex(hue), back0, .34f);
            ScreenKit.Btn(p, -W / 2 + 40, H / 2 - 82, 46, 46, "‹", new Color(1, 1, 1, .16f), Back, 32, 23).Sound = "kapat";
            ScreenKit.Shade(ScreenKit.Txt(p, title, 24, H / 2 - (note == null ? 82 : 72), W - 130, 40, 28, Color.white, TextAnchor.MiddleLeft, true));
            if (note != null) ScreenKit.Txt(p, note, 24, H / 2 - 101, W - 130, 24, 16, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            return new Column(p, 0, (foot - 128) / 2, W, H - 128 - foot);
        }

        /// <summary>Üstten alta dizilen kartlar.</summary>
        sealed class Column
        {
            internal readonly RectTransform Body;
            internal readonly ScrollRect Scroll;
            internal readonly float Wide;
            readonly float high;
            float y = 14;

            internal Column(Transform parent, float x, float y, float w, float h)
            {
                Scroll = ScreenKit.List(parent, x, y, w, h, h);
                Body = Scroll.content;
                Wide = w - 28;
                high = h;
            }

            RectTransform Pin(RectTransform r, float h)
            {
                r.anchorMin = r.anchorMax = new Vector2(.5f, 1);
                r.anchoredPosition = new Vector2(0, -y - h / 2);
                y += h;
                Body.sizeDelta = new Vector2(Body.sizeDelta.x, Mathf.Max(high, y + 24));
                return r;
            }

            internal RectTransform Card(float h, Color color, Action click = null, float gap = 10)
            {
                var c = ScreenKit.Plate(Body, 0, 0, Wide, h, color, 18, .1f);
                if (click != null) { c.raycastTarget = true; Tap.On(c, click, null).Hover = 1.015f; }
                Pin(c.rectTransform, h);
                y += gap;
                return c.rectTransform;
            }

            internal RectTransform Empty(float h, float gap = 10) { var r = Pin(ScreenKit.Node(Body, 0, 0, Wide, h), h); y += gap; return r; }

            internal void Title(string text)
            {
                y += 6;
                var t = ScreenKit.Txt(Body, text, 0, 0, Wide - 12, 30, 19, soft, TextAnchor.MiddleLeft, true);
                Pin(t.rectTransform, 30);
                y += 4;
            }

            internal Text Line(string text, float h, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool heavy = false)
            {
                var t = ScreenKit.Txt(Body, text, 0, 0, Wide - 12, h, size, color, align, heavy);
                Pin(t.rectTransform, h);
                y += 6;
                return t;
            }
        }

        Text snack;
        float snackUntil;

        /// <summary>Ekranın altında kısa bildirim.</summary>
        void Snack(string text, bool bad = false)
        {
            if (!page) return;
            var p = ScreenKit.Plate(page, 0, -H / 2 + 74, W - 40, 58, ScreenKit.Hex(bad ? "5A1E2AF5" : "1E4A3AF5"), 20);
            ScreenKit.Rim(p.transform, new Color(1, 1, 1, .25f), 20);
            ScreenKit.Txt(p.transform, text, 0, 0, W - 72, 50, 17, Color.white, heavy: true);
            if (bad) ScreenSound.Play("hata");
            StartCoroutine(Fade());
            IEnumerator Fade()
            {
                yield return new WaitForSecondsRealtime(2.6f);
                if (p) Destroy(p.gameObject);
            }
        }

        // ---------- Ana ekran ----------

        static string DayLine => $"{S.DayName}, {S.Data.day + 1}. gün";

        void Home()
        {
            var p = Sheet(null, "w" + S.Phone.paper);
            // Açık renkli kâğıtta beyaz yazılar okunsun.
            ScreenKit.Plate(p, 0, 0, W, H, new Color(.02f, .03f, .1f, S.Phone.paper is 2 or 5 ? .34f : .10f), 0);
            var big = ScreenKit.Shade(ScreenKit.Txt(p, S.Clock, 0, H / 2 - 112, W - 40, 96, 80, Color.white));
            // Gün satırı aynı zamanda yapılacaklar listesinin kapısıdır.
            int jobs = TodoHud.Now.Count;
            var pill = Glass(p, 0, H / 2 - 173, jobs > 0 ? 330 : 240, 34, TodoApp);
            ScreenKit.Shade(ScreenKit.Txt(pill, jobs > 0 ? $"{DayLine}  ·  {jobs} {Okey.Core.Lang.T("iş")}  ›" : DayLine, 0, 0, jobs > 0 ? 320 : 230, 30, 19, Color.white, heavy: true));
            // Hesap ve borç bir bakışta görünür.
            float top = H / 2 - 246;
            var purse = Glass(p, -W / 4 + 4, top, W / 2 - 26, 84, () => BankApp());
            ScreenKit.Txt(purse, "Hesabın", 0, 20, W / 2 - 58, 24, 15, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            ScreenKit.Txt(purse, ScreenKit.Cash(S.Money), 0, -10, W / 2 - 58, 36, 25, Color.white, TextAnchor.MiddleLeft, true);
            var debt = Glass(p, W / 4 - 4, top, W / 2 - 26, 84, S.Free || S.Owed == 0 ? () => BankApp() : () => DebtPage());
            ScreenKit.Txt(debt, S.Free || S.Owed == 0 ? "Borcun" : S.DaysLeft == 1 ? "Borç, yarın sabah" : $"Borç, {S.DaysLeft} gün", 0, 20, W / 2 - 58, 24, 15, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            ScreenKit.Txt(debt, S.Free ? "Yok" : S.Owed == 0 ? "Ödendi" : ScreenKit.Cash(S.Owed), 0, -10, W / 2 - 58, 36, 25, S.Free || S.Owed == 0 ? green : S.DaysLeft <= 2 ? red : Color.white, TextAnchor.MiddleLeft, true);

            float cell = (W - 26) / 4;
            int n = 0;
            float y0 = top - 118;
            void Icon(string art, string name, Action open, float x, float y, int badge = 0, bool named = true)
            {
                var i = ScreenKit.PicBtn(p, art, x, y, 78, 78, () => open());
                if (named) ScreenKit.Shade(ScreenKit.Txt(p, name, x, y - 54, cell + 4, 24, 15, Color.white, heavy: true), -1.5f, .7f);
                if (badge == 0) return;
                var dot = ScreenKit.Plate(i.transform, 32, 32, 28, 28, ScreenKit.Hex("FF3B4A"), 14);
                if (badge > 0) ScreenKit.Txt(dot.transform, badge > 9 ? "9+" : badge.ToString(), 0, 0, 26, 24, 16, Color.white, heavy: true);
                else ScreenKit.Plate(dot.transform, 0, 0, 10, 10, Color.white, 5);
            }
            void Grid(string art, string name, Action open, int badge = 0)
            {
                Icon(art, name, open, -W / 2 + 13 + cell * (n % 4 + .5f), y0 - n / 4 * 122, badge);
                n++;
            }
            Grid("i_alis", "Alışveriş", () => ShopApp(0));
            Grid("i_kapida", "Kapıda", FoodApp, FoodNews ? -1 : 0);
            Grid("i_taksi", "Taksi", CabApp);
            Grid("i_harita", "Harita", () => CityApp());
            Grid("i_haber", "Haberler", NewsApp, S.Phone.newsDay < S.Data.day ? -1 : 0);
            Grid("i_muzik", "Müzik", MusicApp);
            if (Model.Camera) { Grid("i_kamera", "Kamera", CameraApp); Grid("i_galeri", "Galeri", GalleryApp); }
            Grid("i_tema", "Tema", () => StyleApp(true));
            bool alarm = false;
            foreach (var v in S.Venues) alarm |= v.Asking || v.D.rentDue > 0;
            Grid("i_mekan", "Mekânlarım", VenuesApp, alarm ? -1 : 0);
            Grid("i_ev", "Evim", HomeApp);
            Grid("i_isler", "İşler", () => JobsApp());
            Grid("i_emlak", "Emlak", () => EstateApp(), EstateNews ? -1 : 0);
            Grid("i_borsa", "Borsa", MarketApp);
            Grid("i_rakip", "Rakipler", RivalsApp, RivalNews ? -1 : 0);
            Grid("i_musteri", "Müşteriler", () => BuyersApp(), OpenOrders);
            var dock = Glass(p, 0, -H / 2 + 76, W - 28, 116, null);
            float y1 = -H / 2 + 86;
            void Dock(int k, string art, string name, Action open, int badge = 0) => Icon(art, name, open, -W / 2 + 13 + cell * (k + .5f), y1, badge);
            Dock(0, "i_rehber", "Rehber", ContactsApp);
            Dock(1, "i_mesaj", "Mesajlar", MailApp, S.Unread);
            Dock(2, "i_banka", "Banka", () => BankApp());
            Dock(3, "i_kumar", "Şans Cebimde", OpenCasino, S.Mobile.WheelReady ? -1 : 0);
            tick = () => big.text = S.Clock;
        }

        static RectTransform Glass(Transform p, float x, float y, float w, float h, Action click)
        {
            var g = ScreenKit.Plate(p, x, y, w, h, new Color(.04f, .05f, .12f, .46f), 22);
            ScreenKit.Rim(g.transform, new Color(1, 1, 1, .2f), 22, 1.5f);
            if (click != null) { g.raycastTarget = true; Tap.On(g, click, null).Hover = 1.02f; }
            return g.rectTransform;
        }

        // ---------- Yatay ekran ----------

        /// <summary>Telefon elde yan döner ve büyür; ekranın içini verilen iş kurar.</summary>
        void TurnWide(bool clear, Action<RectTransform> fill)
        {
            if (turning) return;
            StartCoroutine(Go());
            IEnumerator Go()
            {
                turning = true;
                ScreenSound.Play("ac");
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 3.4f)
                {
                    float k = ScreenKit.InOut(t);
                    rig.anchoredPosition = Vector2.Lerp(seat, Vector2.zero, k);
                    rig.localRotation = Quaternion.Euler(0, 0, 90 * k);
                    rig.localScale = Vector3.one * Mathf.Lerp(1, (WideW + 46) / BodyH, k);
                    if (hand) { hand.color = new Color(1, 1, 1, 1 - k * 1.6f); hand.rectTransform.anchoredPosition = new Vector2(0, -260 * k); }
                    shade.color = new Color(0, 0, 0, Mathf.Lerp(.34f, clear ? .12f : .82f, k));
                    yield return null;
                }
                rig.gameObject.SetActive(false);
                wide = ScreenKit.Node(canvas, 0, 0, WideW + 46, WideH + 46, "Yatay telefon");
                wide.SetSiblingIndex(2);
                if (!clear) Case(wide, WideW + 46, WideH + 46, 1.2f);
                var glass = ScreenKit.Node(wide, 0, 0, WideW, WideH, "Yatay ekran");
                glass.gameObject.AddComponent<RectMask2D>();
                fill(glass);
                Ring(wide, WideW + 46, WideH + 46, 1.2f);
                turning = false;
            }
        }

        void ToPortrait()
        {
            if (!wide || turning) return;
            LeaveWide();
            StartCoroutine(Go());
            IEnumerator Go()
            {
                turning = true;
                rig.gameObject.SetActive(true);
                for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 3.8f)
                {
                    float k = ScreenKit.InOut(t);
                    rig.anchoredPosition = Vector2.Lerp(seat, Vector2.zero, k);
                    rig.localRotation = Quaternion.Euler(0, 0, 90 * k);
                    rig.localScale = Vector3.one * Mathf.Lerp(1, (WideW + 46) / BodyH, k);
                    if (hand) { hand.color = new Color(1, 1, 1, 1 - k * 1.6f); hand.rectTransform.anchoredPosition = new Vector2(0, -260 * k); }
                    shade.color = new Color(0, 0, 0, Mathf.Lerp(.34f, .82f, k));
                    yield return null;
                }
                Upright();
                turning = false;
            }
        }

        void Upright()
        {
            rig.localRotation = Quaternion.identity;
            rig.localScale = Vector3.one;
            rig.anchoredPosition = seat;
            if (hand) { hand.color = Color.white; hand.rectTransform.anchoredPosition = Vector2.zero; }
            shade.color = new Color(0, 0, 0, .34f);
        }

        // Yatay ekran kapanır: yarım tur bağlanır, kamera açısı geri döner.
        void LeaveWide()
        {
            if (casino) { casino.Shut(); Spent(); }
            casino = null;
            StopCamera();
            if (!wide) return;
            wide.gameObject.SetActive(false);
            Destroy(wide.gameObject);
            wide = null;
            turning = false;
            Upright();
            Resources.UnloadUnusedAssets();
        }

        void OpenCasino()
        {
            var bank = Bank();
            TurnWide(false, glass => casino = MobileCasino.Open(glass, WideW, WideH, S.Mobile, bank, () => { ToPortrait(); Home(); }, Runner.Touched));
        }

        /// <summary>Uygulamanın kariyer bankasıyla alışverişi; bilgisayar da bunu kullanır.</summary>
        internal MobileCasino.Bank Bank() => new() { Cash = () => S.Money, Deposit = a => { long gift = S.FundMobile(a); Spent(); return gift; }, Withdraw = a => { long got = S.DrainMobile(a); Spent(); return got; } };

        internal MobileCasino Casino => casino;

        // ---------- Gelen mesaj bandı ----------

        void Banner()
        {
            banner = ScreenKit.Node(canvas, 0, 0, 470, 92, "Mesaj bandı");
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(1, 1);
            var plate = ScreenKit.Plate(banner, 0, 0, 470, 92, ScreenKit.Hex("141830F2"), 24);
            ScreenKit.Rim(plate.transform, new Color(1, 1, 1, .22f), 24);
            ScreenKit.Pic(banner, "i_mesaj", -188, 0, 62, 62);
            bannerFrom = ScreenKit.Txt(banner, "", 34, 24, 360, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
            bannerText = ScreenKit.Txt(banner, "", 34, -14, 360, 48, 16, soft, TextAnchor.UpperLeft);
            banner.gameObject.SetActive(false);
        }

        void BannerStep()
        {
            var m = S.TakeIncoming();
            if (m != null)
            {
                bannerFrom.text = m.from;
                bannerText.text = m.text;
                bannerUntil = Time.unscaledTime + 6.5f;
                banner.gameObject.SetActive(true);
                ScreenSound.Play("bildirim", .7f);
            }
            if (!banner.gameObject.activeSelf) return;
            float left = bannerUntil - Time.unscaledTime, inn = Mathf.Clamp01((6.5f - left) * 4), outt = Mathf.Clamp01(1 - left * 4);
            banner.anchoredPosition = new Vector2(-18, -18 + 130 * (1 - ScreenKit.Out(inn)) + 130 * outt);
            if (left < 0) banner.gameObject.SetActive(false);
        }
    }
}
