using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// "Şans Cebimde": yirmi dört mobil oyunun uygulaması. Telefonda yatay ekranda, bilgisayarda ve ana menüde büyük ekranda
    /// aynı kod çalışır; ölçüyü açan verir.
    /// </summary>
    internal sealed partial class MobileCasino : MonoBehaviour
    {
        /// <summary>Kariyerde bankayla para alışverişi; ana menüde yoktur (kasa doğrudan kullanılır).</summary>
        internal sealed class Bank { public Func<long> Cash; public Func<long, long> Deposit, Withdraw; }

        internal const string AppName = "Şans Cebimde";
        internal MobileWallet Wallet { get; private set; }
        internal float W, H;
        internal MobileGame Game { get; private set; }
        Bank bank;
        Action leave, changed;
        RectTransform lobby, pop, notice;
        Text purse, noticeText, level;
        float noticeUntil;
        int tab;
        float listAt = 1;
        ScreenAir air;
        bool entered;                                      // kartlar ilk açılışta sırayla gelir

        internal static MobileCasino Open(RectTransform screen, float w, float h, MobileWallet wallet, Bank bank, Action leave, Action changed)
        {
            var root = ScreenKit.Node(screen, 0, 0, w, h, AppName);
            root.gameObject.AddComponent<RectMask2D>();
            var a = root.gameObject.AddComponent<MobileCasino>();
            a.Wallet = wallet;
            a.W = w;
            a.H = h;
            a.bank = bank;
            a.leave = leave;
            a.changed = changed;
            a.cover = ScreenKit.Cover(root, "lobi", w, h);
            a.cover.raycastTarget = true; // arkaya tıklama geçmesin
            a.air = ScreenAir.On(root, a.cover, 14, w, h);
            a.notice = ScreenKit.Plate(root, 0, h / 2 - 62, 760, 60, ScreenKit.Hex("0A0818F2"), 24).rectTransform;
            ScreenKit.Rim(a.notice, ScreenKit.Hex("FFD873", .8f), 24, 2);
            a.noticeText = ScreenKit.Txt(a.notice, "", 0, 0, 720, 50, 24, Color.white, heavy: true);
            a.notice.gameObject.SetActive(false);
            a.Lobby();
            return a;
        }

        internal void Touch() => changed?.Invoke();

        internal void Say(string text, string hex = "FFFFFF")
        {
            noticeText.text = text;
            noticeText.color = ScreenKit.Hex(hex);
            notice.gameObject.SetActive(true);
            notice.SetAsLastSibling();
            noticeUntil = Time.unscaledTime + 3.4f;
        }

        void Update()
        {
            if (notice.gameObject.activeSelf)
            {
                float left = noticeUntil - Time.unscaledTime;
                notice.anchoredPosition = new Vector2(0, H / 2 - 62 + 90 * Mathf.Clamp01(1 - left * 5));
                if (left < 0) notice.gameObject.SetActive(false);
            }
            if (purse) purse.text = ScreenKit.Coins(Wallet.Cents);
            var k = Keyboard.current;
            if (k != null && Game && !pop && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Game.Hit();
        }

        // ---------- Gezinme ----------

        /// <summary>Esc ve geri düğmesi: açık sayfa, oyun, uygulama sırasıyla kapanır.</summary>
        internal void Back()
        {
            if (pop) { ClosePop(); return; }
            if (Game && Game.Halt()) return;
            if (Game) { CloseGame(); Lobby(); return; }
            ScreenSound.Quiet();
            leave?.Invoke();
        }

        /// <summary>Uygulama dışarıdan kapanıyor: yarım tur bağlanır, para kaybolmaz.</summary>
        internal void Shut()
        {
            if (Game) CloseGame();
            ScreenSound.Quiet();
            Touch();
        }

        void OnDestroy() { if (Game) Game.Shut(); }

        void CloseGame()
        {
            Game.Shut();
            Game.StopAllCoroutines();
            Game.gameObject.SetActive(false);
            Destroy(Game.gameObject);
            Game = null;
            ScreenSound.Hum(null);
            Touch();
        }

        internal void Play(int id)
        {
            ClosePop();
            if (Game) CloseGame();
            if (lobby) { Destroy(lobby.gameObject); lobby = null; purse = null; }
            air.gameObject.SetActive(false);
            var root = ScreenKit.Node(transform, 0, 0, W, H, GameList.Of(id).Name);
            Game = SlotLibrary.Has(id) ? root.gameObject.AddComponent<SlotScreen>() : QuickScreens.Add(root.gameObject, id);
            Game.Init(this, id);
            notice.SetAsLastSibling();
            ScreenSound.Play("vin", .7f);
            StartCoroutine(Fade(root));
            StartCoroutine(Splash(id));
        }

        // Açılış: oyunun logosu ışık tünelinden gelir, perde ortadan açılır.
        IEnumerator Splash(int id)
        {
            var layer = ScreenKit.Node(transform, 0, 0, W + 40, H + 40, "Açılış");
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var pic = ScreenKit.Cover(layer, "b" + id, W + 40, H + 40);
            pic.color = new Color(.42f, .40f, .50f);
            var tone = ScreenKit.Hex(GameList.Of(id).Tone);
            var rays = ScreenKit.Pic(layer, "isin", 0, 0, W * .8f, W * .8f);
            rays.material = ScreenKit.Glow;
            var warp = Warp.On(layer, tone, W * .62f, count: 60);
            var logo = Shiny.On(layer, "l" + id, 0, 0, Mathf.Min(760, W * .46f), Mathf.Min(420, H * .5f), 9);
            const float hold = .95f, open = .35f;
            for (float t = 0; t < hold + open && layer; t += Time.unscaledDeltaTime)
            {
                float q = Mathf.Clamp01(t / .42f), o = ScreenKit.InOut(Mathf.Clamp01((t - hold) / open));
                if (t > .34f && logo.Phase == 0 && o == 0) logo.Glint();
                logo.Rect.localScale = Vector3.one * (ScreenKit.Back(q) + o * .9f);
                rays.color = new Color(tone.r, tone.g, tone.b, .5f * q);
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 50);
                warp.Power = q;
                pic.rectTransform.localScale = Vector3.one * (1.12f - .06f * t + o * .3f);
                group.alpha = 1 - o;
                yield return null;
            }
            if (layer) Destroy(layer.gameObject);
        }

        IEnumerator Fade(RectTransform r)
        {
            var g = r.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < 1 && r; t += Time.unscaledDeltaTime * 4) { g.alpha = t; r.localScale = Vector3.one * (1.06f - .06f * ScreenKit.Out(t)); yield return null; }
            if (!r) yield break;
            r.localScale = Vector3.one;
            Destroy(g);
        }

        // ---------- Sayfa ----------

        internal bool Popped => pop;

        internal RectTransform Pop(float w, float h, string title)
        {
            ClosePop();
            pop = ScreenKit.Node(transform, 0, 0, W, H, "Sayfa");
            var shade = pop.gameObject.AddComponent<Image>();
            shade.color = new Color(.02f, .01f, .06f, .72f);
            var tap = Tap.On(shade, ClosePop, null);
            tap.Hover = 1;
            tap.Sound = null;
            var card = ScreenKit.Plate(pop, 0, 0, w, h, ScreenKit.Hex("181430FA"), 28);
            card.raycastTarget = true;
            card.gameObject.AddComponent<CatchClicks>();
            ScreenKit.Rim(card.transform, ScreenKit.Hex("8A7AE8", .7f), 28, 2.5f);
            if (title != null)
            {
                ScreenKit.Txt(card.transform, title, 0, h / 2 - 42, w - 160, 50, 30, Color.white, heavy: true);
                ScreenKit.Btn(card.transform, w / 2 - 44, h / 2 - 42, 52, 52, "×", ScreenKit.Hex("4A4468"), ClosePop, 32, 18).Sound = "kapat";
            }
            StartCoroutine(Grow(card.rectTransform));
            notice.SetAsLastSibling();
            return card.rectTransform;
        }

        static IEnumerator Grow(RectTransform r)
        {
            for (float t = 0; t < 1 && r; t += Time.unscaledDeltaTime * 6) { r.localScale = Vector3.one * (.9f + .1f * ScreenKit.Back(t)); yield return null; }
            if (r) r.localScale = Vector3.one;
        }

        internal void ClosePop()
        {
            if (!pop) return;
            pop.gameObject.SetActive(false);
            Destroy(pop.gameObject);
            pop = null;
        }

        /// <summary>Bahis (sent) bakiyeyi aşıyor.</summary>
        internal void Short(long cost)
        {
            ScreenSound.Play("hata");
            if (bank == null) { Say($"Kasan yetmiyor: {ScreenKit.Coins(cost)} gerekiyor.", "FF9E94"); return; }
            if (bank.Cash() >= MobileWallet.MinDeposit) { MoneyPanel(true); Say($"Bakiye yetmiyor: {ScreenKit.Coins(cost)} gerekiyor.", "FF9E94"); }
            else Say("Bakiyen de bankadaki paran da yetmiyor.", "FF9E94");
        }

        // ---------- Lobi ----------

        static readonly Color ink = ScreenKit.Hex("0D0A22"), soft = ScreenKit.Hex("BDB6E0"), amber = ScreenKit.Hex("FFD873");

        void Lobby()
        {
            if (lobby) Destroy(lobby.gameObject);
            Dress();
            lobby = ScreenKit.Node(transform, 0, 0, W, H, "Lobi");
            notice.SetAsLastSibling();
            ScreenSound.Tune("m_salon");
            const float head = 88, side = 372;
            var bar = ScreenKit.Plate(lobby, 0, H / 2 - head / 2, W, head, new Color(ink.r, ink.g, ink.b, .90f), 0);
            ScreenKit.Plate(bar.transform, 0, -head / 2, W, 3, ScreenKit.Hex("8A4AF0"), 0);
            ScreenKit.Btn(bar.transform, -W / 2 + 46, 0, 56, 52, "‹", ScreenKit.Hex("2A2450"), Back, 36, 18).Sound = "kapat";
            ScreenKit.Pic(bar.transform, "i_kumar", -W / 2 + 116, 0, 64, 64);
            ScreenKit.Txt(bar.transform, AppName, -W / 2 + 320, 12, 320, 40, 31, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(bar.transform, $"{GameList.Count} oyun, her biri %96,5 geri öder", -W / 2 + 320, -21, 320, 26, 17, soft, TextAnchor.MiddleLeft);
            string[] tabs = { "Hepsi", "Slotlar", "Hızlı oyunlar", "Canlı masalar" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                ScreenKit.Btn(bar.transform, -W / 2 + 580 + i * 150, 0, 142, 50, tabs[i], tab == i ? ScreenKit.Hex("8A3AF0") : ScreenKit.Hex("241E48"), () => { tab = t; listAt = 1; Lobby(); }, 20, 24);
            }
            NightButton(bar.transform, -W / 2 + 1139);
            // Bakiye ve seviye
            bool direct = Wallet.Direct;
            var money = ScreenKit.Plate(bar.transform, W / 2 - (direct ? 150 : 218), 0, direct ? 268 : 404, 60, ScreenKit.Hex("050410E0"), 20);
            ScreenKit.Rim(money.transform, ScreenKit.Hex("FFD873", .6f), 20, 2);
            float mw = direct ? 236 : 210;
            ScreenKit.Txt(money.transform, direct ? "KASA" : "BAKİYE", direct ? 0 : -82, 15, mw, 20, 14, soft, TextAnchor.MiddleLeft, true);
            purse = ScreenKit.Txt(money.transform, "", direct ? 0 : -82, -6, mw, 32, 26, amber, TextAnchor.MiddleLeft, true);
            if (!direct)
            {
                ScreenKit.Btn(money.transform, 74, 0, 104, 46, "Yatır", ScreenKit.Hex("2FA84A"), () => MoneyPanel(true), 21, 16);
                ScreenKit.Btn(money.transform, 156, 0, 78, 46, "Çek", ScreenKit.Hex("4A4478"), () => MoneyPanel(false), 21, 16);
            }

            // Oyun kartları
            float listW = W - side - 30, listH = H - head - 8;
            int columns = listW > 1280 ? 6 : 4;
            float cw = (listW - 24) / columns, card = cw - 18, high = card * 2 / 3f, y = -14;
            var list = ScreenKit.List(lobby, -W / 2 + listW / 2 + 12, -head / 2 - 2, listW, listH, 100);
            void Section(string title, List<GameList> games)
            {
                var t = ScreenKit.Txt(list.content, title, 0, 0, listW - 40, 40, 25, Color.white, TextAnchor.MiddleLeft, true);
                Pin(t.rectTransform, 0, y - 20);
                ScreenKit.Shade(t);
                y -= 46;
                for (int k = 0; k < games.Count; k++)
                {
                    var g = games[k];
                    int id = g.Id;
                    float x = -listW / 2 + 12 + (k % columns + .5f) * cw, cy = y - high / 2 - k / columns * (high + 18);
                    var p = RoundPic.On(list.content, "k" + id, 0, 0, card, high, 18);
                    p.raycastTarget = true;
                    if (Night) p.color = new Color(.62f, .62f, .68f);
                    Pin(p.rectTransform, x, cy);
                    ScreenKit.Rim(p.transform, new Color(1, 1, 1, .35f), 18, 2.4f);
                    // Işık kartların üstünden sırayla geçer.
                    if (!Night) Gloss.On(p.transform, card, high, 7, .26f).Hold(1.2f + (k % columns) * .16f + k / columns * .3f);
                    p.gameObject.AddComponent<Lift>().Enter(entered ? -1 : (k % columns) * .05f + k / columns * .09f);
                    var tap = Tap.On(p, () => { listAt = list.verticalNormalizedPosition; Play(id); }, null);
                    tap.Hover = 1.05f;
                    var badge = ScreenKit.Plate(p.transform, card / 2 - 45, high / 2 - 20, 80, 28, ScreenKit.Hex("000000B8"), 13);
                    ScreenKit.Txt(badge.transform, g.Top, 0, 0, 74, 26, 16, amber, heavy: true);
                    if (g.Fresh) ScreenKit.Txt(ScreenKit.Plate(p.transform, -card / 2 + 38, high / 2 - 20, 64, 28, ScreenKit.Hex("E8304A"), 13, .3f).transform, "YENİ", 0, 0, 62, 26, 16, Color.white, heavy: true);
                }
                y -= ((games.Count + columns - 1) / columns) * (high + 18) + 8;
            }
            if (tab == 0)
            {
                y -= Banners(list.content, y, listW);
                var recent = Wallet.Club.recent;
                if (recent.Count > 0) Section("Son oynananlar", recent.GetRange(0, Mathf.Min(columns, recent.Count)).ConvertAll(GameList.Of));
            }
            if (tab is 0 or 1) Section("Slotlar", GameList.In(GameKind.Slot));
            if (tab is 0 or 2) Section("Hızlı oyunlar", GameList.In(GameKind.Quick));
            if (tab is 0 or 3) Section("Canlı masalar", GameList.In(GameKind.Live));
            list.content.sizeDelta = new Vector2(listW, Mathf.Max(listH, -y + 6));
            list.verticalNormalizedPosition = listAt;
            entered = true;

            // Sağ sütun: seviye, çark, iade, kazananlar
            float sx = W / 2 - side / 2 - 4, sy = H / 2 - head - 12;
            RectTransform Card(float height, string hex, Action click)
            {
                var c = ScreenKit.Plate(lobby, sx, sy - height / 2, side - 16, height, Lit(hex), 22, .25f);
                ScreenKit.Rim(c.transform, new Color(1, 1, 1, .22f), 22, 2);
                sy -= height + 10;
                if (click != null) { c.raycastTarget = true; Tap.On(c, click, null).Hover = 1.02f; }
                return c.rectTransform;
            }
            float cwid = side - 16;
            int l = Wallet.Level;
            string[] metal = { "8A5A32", "7A8496", "B8821A", "3A8A9A", "5A4AE0" };
            var vip = Card(94, metal[l], VipPanel);
            ScreenKit.Shade(ScreenKit.Txt(vip, MobileWallet.Levels[l] + " üye", -20, 24, cwid - 80, 34, 25, Color.white, TextAnchor.MiddleLeft, true));
            long next = Wallet.ToNextLevel;
            float full = next == 0 ? 1 : 1 - (float)next / (MobileWallet.LevelAt[l + 1] - MobileWallet.LevelAt[l]);
            ScreenKit.Plate(vip, 0, -4, cwid - 40, 12, new Color(0, 0, 0, .4f), 6);
            float barW = Mathf.Max(12, (cwid - 40) * full);
            ScreenKit.Plate(vip, -(cwid - 40) / 2 + barW / 2, -4, barW, 12, amber, 6);
            Gloss.On(vip, cwid, 94, 6, .22f);
            ScreenKit.Txt(vip, next == 0 ? "En üst seviyedesin" : $"{MobileWallet.Levels[l + 1]} için {ScreenKit.Cash(next)} daha oyna", 0, -29, cwid - 40, 26, 17, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);
            ScreenKit.Txt(vip, "›", cwid / 2 - 24, 22, 30, 40, 32, Color.white);

            var wheel = Card(98, Wallet.WheelReady ? "C81A78" : "3A2A58", WheelPanel);
            if (Wallet.WheelReady) Gloss.On(wheel, cwid, 98, 2.4f, .34f);
            var pic = ScreenKit.Pic(wheel, "q_cark", -cwid / 2 + 56, 0, 88, 88);
            if (Wallet.WheelReady) pic.gameObject.AddComponent<SlowTurn>();
            ScreenKit.Shade(ScreenKit.Txt(wheel, "Günlük bedava çark", 44, 18, cwid - 130, 34, 23, Color.white, TextAnchor.MiddleLeft, true));
            ScreenKit.Txt(wheel, Wallet.WheelReady ? $"Çevir, {ScreenKit.Cash(Wallet.WheelPrize(7))} kazanabilirsin" : "Bugün çevirdin, yarın yine gel", 44, -16, cwid - 130, 28, 17, new Color(1, 1, 1, .85f), TextAnchor.MiddleLeft);

            var back = Card(84, Wallet.Data.cashback > 0 ? "1F8A4A" : "1C1838", Wallet.Data.cashback > 0 ? TakeBack : null);
            if (Wallet.Data.cashback > 0) Gloss.On(back, cwid, 84, 2.4f, .34f);
            ScreenKit.Pic(back, "q_altin", -cwid / 2 + 46, 0, 58, 58);
            string saved = Wallet.Data.cashback > 0 ? $"{ScreenKit.Cash(Wallet.Data.cashback)} iaden hazır" : Wallet.Data.bonus > 0 ? $"Bonus {ScreenKit.Cash(Wallet.Data.bonus)}" : $"Kayıp iadesi %{MobileWallet.CashbackRate[l]}";
            string note = Wallet.Data.cashback > 0 ? "Almak için dokun" : Wallet.Data.bonus > 0 ? $"Açılması için {ScreenKit.Cash(Wallet.Data.bonusLeft)} daha oyna"
                : !direct && !Wallet.Data.welcomed ? $"İlk yatırdığın kadar, en çok {ScreenKit.Cash(MobileWallet.WelcomeCap)} bonus" : "Dünkü net kaybından her sabah";
            ScreenKit.Txt(back, saved, 38, 15, cwid - 116, 32, 22, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(back, note, 38, -15, cwid - 116, 26, 16, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);

            var again = Card(54, "3A1E78", ReplayPanel);
            ScreenKit.Txt(again, "Büyük kazançlarını yeniden izle", -10, 0, cwid - 60, 34, 20, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(again, "›", cwid / 2 - 24, 2, 30, 40, 30, Color.white);

            float rest = sy + H / 2 - 10;
            var winners = Card(rest, "120E2AF0", null);
            ScreenKit.Txt(winners, "Bugünün büyük kazananları", 0, rest / 2 - 24, cwid - 36, 34, 21, amber, TextAnchor.MiddleLeft, true);
            int rows = Mathf.FloorToInt((rest - 52) / 50);
            var best = Wallet.Winners(Mathf.Clamp(rows, 3, 12));
            for (int i = 0; i < best.Count; i++)
            {
                var b = best[i];
                float ry = rest / 2 - 68 - i * 50;
                if (b.mine) ScreenKit.Plate(winners, 0, ry, cwid - 14, 46, ScreenKit.Hex("8A3AF0", .55f), 14);
                RoundPic.On(winners, "k" + b.game, -cwid / 2 + 44, ry, 60, 40, 8);
                ScreenKit.Txt(winners, b.who, -cwid / 2 + 150, ry + 10, 136, 24, 17, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(winners, GameList.Of(b.game).Name, -cwid / 2 + 150, ry - 11, 136, 20, 14, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(winners, ScreenKit.Cash(b.prize), cwid / 2 - 74, ry + 10, 120, 24, 18, ScreenKit.Hex("8AF0A0"), TextAnchor.MiddleRight, true);
                ScreenKit.Txt(winners, ScreenKit.Times(b.factor), cwid / 2 - 74, ry - 11, 120, 20, 14, soft, TextAnchor.MiddleRight);
            }
        }

        static void Pin(RectTransform r, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(.5f, 1);
            r.anchoredPosition = new Vector2(x, y);
        }

        void TakeBack()
        {
            long back = Wallet.TakeCashback();
            Touch();
            ScreenSound.Play("cek");
            Say($"{ScreenKit.Cash(back)} kayıp iaden bakiyene geçti.", "8AF0A0");
            Lobby();
        }

        // ---------- Para yatırma ve çekme ----------

        void MoneyPanel(bool deposit)
        {
            if (bank == null) return;
            var p = Pop(760, 520, deposit ? "Bankadan Yatır" : "Bankaya Çek");
            long max = deposit ? bank.Cash() : Wallet.Balance, amount = deposit ? Math.Min(max, 1000) : max;
            ScreenKit.Txt(p, deposit ? $"Bankandaki para  {ScreenKit.Cash(max)}" : $"Uygulamadaki bakiyen  {ScreenKit.Cash(max)}", 0, 152, 660, 36, 22, soft, heavy: true);
            var number = BigNumber.On(p, 0, 80, 70, room: 640);
            Tap go = null;
            var note = ScreenKit.Txt(p, "", 0, -122, 680, 32, 18, soft);
            void Paint()
            {
                amount = Math.Max(0, Math.Min(amount, max));
                number.Value = ScreenKit.Cash(amount);
                go.Enabled = amount >= (deposit ? MobileWallet.MinDeposit : 1);
                note.text = !deposit ? "Çekilen para hemen bankana geçer." : Wallet.Data.welcomed ? $"En az {ScreenKit.Cash(MobileWallet.MinDeposit)} yatırılır."
                    : $"Hoş geldin bonusu: {ScreenKit.Cash(Math.Min(amount, MobileWallet.WelcomeCap))}. Bonusun {MobileWallet.WelcomeTurnover} katı oynanınca açılır.";
            }
            long[] adds = { 10, 100, 1000, 5000, 25000, 100000 };
            for (int i = 0; i < adds.Length; i++)
            {
                long a = adds[i];
                ScreenKit.Btn(p, (i - 2.5f) * 116, -8, 108, 56, "+" + a.ToString("N0", ScreenKit.Turkish), ScreenKit.Hex("3A3468"), () => { amount += a; Paint(); }, 20, 16);
            }
            ScreenKit.Btn(p, -118, -74, 220, 52, "Sıfırla", ScreenKit.Hex("2A2648"), () => { amount = 0; Paint(); }, 20, 16);
            ScreenKit.Btn(p, 118, -74, 220, 52, "Hepsi", ScreenKit.Hex("2A2648"), () => { amount = max; Paint(); }, 20, 16);
            go = ScreenKit.Btn(p, 0, -196, 340, 74, deposit ? "YATIR" : "ÇEK", ScreenKit.Hex(deposit ? "2FA84A" : "2A6FE8"), () =>
            {
                long done = deposit ? bank.Deposit(amount) : bank.Withdraw(amount);
                Touch();
                ClosePop();
                ScreenSound.Play("para");
                Say(deposit ? done > 0 ? $"{ScreenKit.Cash(amount)} yatırıldı, {ScreenKit.Cash(done)} hoş geldin bonusun kilitli bekliyor." : $"{ScreenKit.Cash(amount)} yatırıldı. Bol şans!" : $"{ScreenKit.Cash(done)} bankana geçti.", "8AF0A0");
                if (!Game) Lobby();
            }, 28, 22);
            Paint();
        }

        // ---------- Günlük çark ----------

        static readonly Color[] slices = { ScreenKit.Hex("E8304A"), ScreenKit.Hex("8A3AF0"), ScreenKit.Hex("2A8AF0"), ScreenKit.Hex("2FB85A"), ScreenKit.Hex("E8304A"), ScreenKit.Hex("FF8A1E"), ScreenKit.Hex("2A8AF0"), ScreenKit.Hex("F2B81E") };

        void WheelPanel()
        {
            var p = Pop(1040, Mathf.Min(690, H - 40), null);
            float r = Mathf.Min(290, H / 2 - 60);
            var holder = ScreenKit.Node(p, -230, 0, r * 2, r * 2);
            var rays = ScreenKit.Pic(holder, "isin", 0, 0, r * 3.2f, r * 3.2f);
            rays.material = ScreenKit.Glow;
            rays.color = ScreenKit.Hex("FFB03A", .35f);
            rays.gameObject.AddComponent<SlowTurn>().Speed = -12;
            ScreenKit.Pic(holder, "q_kapak", 0, 0, r * 2 + 62, r * 2 + 62).color = ScreenKit.Hex("FFC84A");
            var spin = ScreenKit.Node(holder);
            Pie.On(spin, r, 0, slices);
            for (int i = 0; i < 8; i++)
            {
                float a = Pie.Angle(i, 8);
                var n = BigNumber.On(spin, Mathf.Cos(a) * r * .66f, Mathf.Sin(a) * r * .66f, 34);
                n.Value = Wallet.WheelPrize(i).ToString("N0", ScreenKit.Turkish);
                n.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }
            var bulbs = LightRing.Round(holder, 0, 0, r + 16, 32, amber, 12);
            ScreenKit.Pic(holder, "q_altin", 0, 0, 96, 96);
            ScreenKit.Pic(holder, "q_ok", 0, r + 8, 76, 76);
            var sparks = Sparks.On(p);
            ScreenKit.Txt(p, "Günlük Bedava Çark", 270, 210, 440, 60, 36, Color.white, heavy: true);
            var text = ScreenKit.Txt(p, Wallet.WheelReady ? $"{MobileWallet.Levels[Wallet.Level]} üyesin: bütün ödüller %{MobileWallet.WheelBoost[Wallet.Level]} değerinde." : "Bugün çevirdin. Yarın yeni bir hakkın olacak.", 270, 130, 420, 80, 22, soft);
            var won = BigNumber.On(p, 270, 30, 76, room: 420);
            Tap go = null;
            go = ScreenKit.Btn(p, 270, -110, 320, 88, "ÇEVİR", ScreenKit.Hex("E8304A"), () =>
            {
                go.Enabled = false;
                int slot = Wallet.SpinWheel(Luck.Fresh(), out long prize);
                Touch();
                if (slot >= 0) StartCoroutine(Turn(slot, prize));
            }, 34, 26);
            go.Enabled = Wallet.WheelReady;
            ScreenKit.Btn(p, 270, -210, 220, 60, "Kapat", ScreenKit.Hex("4A4468"), () => { ClosePop(); if (!Game) Lobby(); }, 22, 18);

            IEnumerator Turn(int slot, long prize)
            {
                float to = 360 * 6 + (slot + .5f) * 45 + UnityEngine.Random.Range(-16f, 16f), tick = 0;
                bulbs.Now = LightRing.Beat.Spin;
                ScreenSound.Play("vin", .5f);
                for (float t = 0; t < 1 && spin; t += Time.unscaledDeltaTime / 5.2f)
                {
                    float at = to * (1 - Mathf.Pow(1 - t, 3.2f));
                    spin.localRotation = Quaternion.Euler(0, 0, at);
                    if (Mathf.Floor(at / 45) != tick) { tick = Mathf.Floor(at / 45); ScreenSound.Play("cita", .6f); sparks.Spray(new Vector2(-230, r - 20), new Vector2(-1, .2f), .5f, 3, 380, amber, 34); }
                    yield return null;
                }
                if (!spin) yield break;
                spin.localRotation = Quaternion.Euler(0, 0, to);
                bulbs.Now = LightRing.Beat.Win;
                Punch.Hit(holder, .06f);
                for (int i = 0; i < 4; i++) sparks.Firework(new Vector2(-380 + i * 250, 150 + 60 * (i % 2)), slices[i], 170, 28);
                Punch.Hit(won, .3f);
                won.Value = ScreenKit.Cash(prize);
                text.text = "Bakiyene geçti!";
                ScreenSound.Play(prize >= 1000 ? "kazan2" : "kazan1");
                sparks.Coins(new Vector2(270, -160), 40, 900, 48, .7f);
                sparks.Confetti(900, 330, 70);
            }
        }

        // ---------- VIP ----------

        void VipPanel()
        {
            var p = Pop(1000, 560, "Üyelik Seviyeleri");
            string[] heads = { "Seviye", "Toplam oynama", "Günlük kayıp iadesi", "Bedava çark" };
            float[] xs = { -360, -120, 130, 360 };
            for (int i = 0; i < 4; i++) ScreenKit.Txt(p, heads[i], xs[i], 172, 230, 34, 19, soft, heavy: true);
            for (int l = 0; l < MobileWallet.Levels.Length; l++)
            {
                float y = 118 - l * 66;
                bool now = l == Wallet.Level;
                ScreenKit.Plate(p, 0, y, 940, 58, now ? ScreenKit.Hex("8A3AF0") : ScreenKit.Hex("221C44"), 18);
                string[] cells = { MobileWallet.Levels[l] + (now ? "  (sen)" : ""), ScreenKit.Cash(MobileWallet.LevelAt[l]), "%" + MobileWallet.CashbackRate[l], $"%{MobileWallet.WheelBoost[l]} ödül" };
                for (int i = 0; i < 4; i++) ScreenKit.Txt(p, cells[i], xs[i], y, 230, 40, 23, Color.white, heavy: i == 0 || now);
            }
            var d = Wallet.Data;
            ScreenKit.Txt(p, $"Toplam oynadığın {ScreenKit.Cash(d.wagered)}   ·   {d.rounds:N0} tur   ·   En büyük kazancın {ScreenKit.Cash(d.best)}" + (d.best > 0 ? $" ({GameList.Of(d.bestGame).Name})" : ""), 0, -224, 920, 40, 20, amber);
        }
    }

    /// <summary>Sayfanın kendisine dokunmak arkadaki kapatma alanına geçmesin.</summary>
    internal sealed class CatchClicks : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { }
    }

    internal sealed class SlowTurn : MonoBehaviour
    {
        internal float Speed = 24;
        void Update() => transform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * Speed);
    }
}
