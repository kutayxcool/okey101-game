using System;
using System.Collections;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Mobil kumar uygulamasındaki bir oyunun ekranı. Sonuç tur başında çekirdekte belirlenir ve kazanç hemen hesaba yazılır;
    /// ekran onu canlandırana kadar Hidden kadarı bakiyede gösterilmez.
    /// </summary>
    internal abstract class MobileGame : MonoBehaviour
    {
        internal static readonly int[] Bets = { 1, 2, 5, 10, 20, 50, 100, 200, 300, 500, 1000, 2000, 3000, 5000, 10000, 20000, 50000 };
        internal static readonly string[] Names =
        {
            "Şeker Yağmuru", "Jöle Patlaması", "Şimşek Tanrısı", "Firavunun Kitabı", "Büyük Oltacı", "Patili Mahalle", "Bin Yol Madeni", "Altın Küp", "Kanunsuz Kasaba", "Alev Meyve", "Lokum Diyarı", "Meyve Şenliği",
            "Uçak", "Mayın Tarlası", "Plinko", "Yol Geçen Tavuk", "Kule", "Yüksek mi Alçak mı", "Zar", "Penaltı", "Kazı Kazan", "Çarkıfelek", "Canlı Rulet", "Canlı Yirmibir"
        };
        static readonly string[] tunes =
        {
            "m_seker", "m_seker", "m_epik", "m_dogu", "m_bati", "m_seker", "m_epik", "m_dogu", "m_bati", "m_retro", "m_dogu", "m_seker",
            "m_retro", "m_salon", "m_retro", "m_bati", "m_epik", "m_salon", "m_salon", "m_retro", "m_seker", "m_retro", "m_salon", "m_salon"
        };

        protected MobileCasino App;
        const int FirstBet = 10;
        protected int Id, Bet = FirstBet;
        protected RectTransform Root;                      // sarsılan her şey
        protected float W, H;
        protected Sparks Sparks;
        protected Image Backdrop;
        protected readonly Luck Luck = Luck.Fresh();
        protected long Hidden;                             // sent
        protected MobileWallet Wallet => App.Wallet;
        Text purse, betLabel;
        Tap less, more;
        long purseShown = -1;
        float shake;
        protected bool Rush;                               // ekrana dokununca canlandırma hızlanır

        internal void Init(MobileCasino app, int id)
        {
            App = app;
            Id = id;
            W = app.W;
            H = app.H;
            int last = app.Wallet.Data.bets[id];
            Bet = Array.IndexOf(Bets, last) >= 0 ? last : FirstBet;
            while (Bet > Bets[0] && Bet > app.Wallet.Balance) Bet = Bets[Array.IndexOf(Bets, Bet) - 1];
            Root = ScreenKit.Node(transform, 0, 0, W, H, "Sahne");
            Backdrop = ScreenKit.Cover(Root, "b" + id, W + 40, H + 40);
            ScreenKit.Pic(Root, "vinyet", 0, 0, W + 40, H + 40, false).color = new Color(1, 1, 1, .8f);
            Build();
            if (!Sparks) Sparks = Sparks.On(Root);
            Sparks.transform.SetAsLastSibling();
            ScreenSound.Tune(tunes[id]);
            RefreshBet();
        }

        protected abstract void Build();
        /// <summary>Tur sürüyor: bahis değişmez.</summary>
        internal abstract bool Busy { get; }
        /// <summary>Ekran kapanıyor: yarım kalan tur bağlanır.</summary>
        internal virtual void Shut() { }
        /// <summary>Boşluk ya da Enter.</summary>
        internal abstract void Hit();
        /// <summary>Otomatik oyun ve benzerini durdurur; durdurduysa true.</summary>
        internal virtual bool Halt() => false;
        protected virtual void BetChanged() { }

        // ---------- Para ----------

        /// <summary>Turun bedelini alır (sent); yetmiyorsa oyuncuya söyler.</summary>
        protected bool Take(long cost, int stake)
        {
            if (Wallet.Bet(Id, cost, stake))
            {
                App.Touch();
                if (Wallet.Unlocked > 0) App.Say($"Bonus açıldı: {ScreenKit.Cash(Wallet.Unlocked)} bakiyene geçti!", "FFC72B");
                return true;
            }
            App.Short(cost);
            return false;
        }

        protected void Give(long prize, int factor)
        {
            Wallet.Win(Id, prize, factor);
            App.Touch();
        }

        protected virtual void Update()
        {
            long now = Wallet.Cents - Hidden;
            if (purse && now != purseShown)
            {
                // Bakiye yeni değere akarak gelir.
                long step = (long)Math.Ceiling(Math.Abs(now - purseShown) * Math.Min(1, Time.unscaledDeltaTime * 9));
                purseShown = purseShown < 0 || now < purseShown ? now : Math.Min(now, purseShown + Math.Max(1, step));
                purse.text = ScreenKit.Coins(purseShown, now);
            }
            if (shake > 0)
            {
                shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 30);
                Root.anchoredPosition = UnityEngine.Random.insideUnitCircle * shake;
            }
        }

        protected void Shake(float power) => shake = Mathf.Max(shake, power);

        // ---------- Ortak düğmeler ----------

        /// <summary>Sol üstte geri düğmesi.</summary>
        protected void TopBar()
        {
            var back = ScreenKit.Btn(Root, -W / 2 + 46, H / 2 - 40, 56, 52, "‹", ScreenKit.Hex("0B0A1ED8"), App.Back, 36, 18);
            back.Sound = "kapat";
        }

        protected void PurseBox(Transform p, float x, float y, float w)
        {
            var box = ScreenKit.Plate(p, x, y, w, 56, ScreenKit.Hex("07060FD0"), 16);
            ScreenKit.Rim(box.transform, new Color(1, 1, 1, .14f));
            ScreenKit.Txt(box.transform, Wallet.Direct ? "KASA" : "BAKİYE", 0, 14, w - 28, 20, 14, ScreenKit.Hex("B9B4D8"), TextAnchor.MiddleLeft, true);
            purse = ScreenKit.Txt(box.transform, "", 0, -7, w - 28, 30, 24, Color.white, TextAnchor.MiddleLeft, true);
        }

        protected void BetBox(Transform p, float x, float y, float w)
        {
            var box = ScreenKit.Plate(p, x, y, w, 56, ScreenKit.Hex("07060FD0"), 16);
            ScreenKit.Rim(box.transform, new Color(1, 1, 1, .14f));
            ScreenKit.Txt(box.transform, "BAHİS", 0, 14, w - 110, 20, 14, ScreenKit.Hex("B9B4D8"), TextAnchor.MiddleCenter, true);
            betLabel = ScreenKit.Txt(box.transform, "", 0, -7, w - 104, 30, 24, ScreenKit.Hex("FFD873"), TextAnchor.MiddleCenter, true);
            less = ScreenKit.Btn(box.transform, -w / 2 + 28, 0, 46, 46, "−", ScreenKit.Hex("3A3560"), () => Step(-1), 30, 14);
            less.Repeat = true;
            more = ScreenKit.Btn(box.transform, w / 2 - 28, 0, 46, 46, "+", ScreenKit.Hex("3A3560"), () => Step(1), 30, 14);
            more.Repeat = true;
        }

        protected void Step(int by)
        {
            if (Busy) return;
            int i = Mathf.Clamp(Array.IndexOf(Bets, Bet) + by, 0, Bets.Length - 1);
            Bet = Bets[i];
            RefreshBet();
            BetChanged();
        }

        protected void RefreshBet()
        {
            if (!betLabel) return;
            betLabel.text = ScreenKit.Cash(Bet);
            int i = Array.IndexOf(Bets, Bet);
            less.Enabled = !Busy && i > 0;
            more.Enabled = !Busy && i < Bets.Length - 1;
        }

        // ---------- Zamanlama ----------

        protected virtual float Pace => Rush ? 4 : 1;
        protected IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.unscaledDeltaTime * Pace) yield return null; }
        protected IEnumerator Over(float seconds, Action<float> each)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime * Pace) { each(t / seconds); yield return null; }
            each(1);
        }

        // ---------- Büyük kazanç ----------

        internal const int Big = 2000, Mega = 5000, Epic = 10000; // yüzde bir kat

        /// <summary>20 katın üstündeki kazançta bütün ekran kutlar; sayı büyüdükçe yazı da büyür.</summary>
        protected IEnumerator Celebrate(long prize, int factor, bool capped = false)
        {
            if (factor < Big) yield break;
            Rush = false;
            var layer = ScreenKit.Node(Root, 0, 0, W + 60, H + 60, "Büyük kazanç");
            var dark = layer.gameObject.AddComponent<Image>();
            dark.color = new Color(.02f, .01f, .06f, 0);
            var rays = ScreenKit.Pic(layer, "isin", 0, 30, W * .95f, W * .95f);
            rays.material = ScreenKit.Glow;
            var word = ScreenKit.Pic(layer, "y0", 0, 90, 620, 310);
            var count = BigNumber.On(layer, 0, -150, 96, room: W * .86f);
            var skip = Tap.On(dark, () => Rush = true, null);
            skip.Sound = null;
            skip.Hover = 1;
            Sparks.transform.SetAsLastSibling();
            int stage = -1;
            float seconds = factor >= Epic ? 6.5f : factor >= Mega ? 4.6f : 3;
            float bump = 0, coin = 0;
            for (float t = 0; ;)
            {
                float dt = Time.unscaledDeltaTime * (Rush ? 6 : 1);
                t += dt;
                float k = Mathf.Clamp01(t / seconds), part = 1 - Mathf.Pow(1 - k, 1.6f);
                long now = (long)(prize * (double)part);
                int f = (int)(factor * part), s = k >= 1 && capped ? 3 : f >= Epic ? 2 : f >= Mega ? 1 : 0;
                if (s != stage)
                {
                    stage = s;
                    word.sprite = ScreenKit.Art(s == 3 ? "y6" : "y" + s);
                    bump = 1;
                    Shake(10 + s * 8);
                    ScreenSound.Play(s == 0 ? "kazan2" : s == 1 ? "kazan2" : "bonus", .9f, 1 + s * .06f);
                    if (s > 0) ScreenSound.Play("patlama", .55f);
                    Sparks.Wave(new Vector2(0, 90), ScreenKit.Hex("FFE08A"), W * .5f, .8f);
                    Sparks.Coins(new Vector2(-W * .3f, -H / 2), 26 + s * 14, H * 1.6f);
                    Sparks.Coins(new Vector2(W * .3f, -H / 2), 26 + s * 14, H * 1.6f);
                    if (s > 0) Sparks.Confetti(W, H / 2, 60 + s * 30);
                }
                bump = Mathf.Max(0, bump - Time.unscaledDeltaTime * 2.6f);
                dark.color = new Color(.02f, .01f, .06f, .74f * Mathf.Clamp01(t * 4));
                rays.color = new Color(1, .72f, .25f, .5f * Mathf.Clamp01(t * 2));
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 14);
                word.rectTransform.localScale = Vector3.one * (ScreenKit.Back(t * 2.4f) * (1 + .22f * bump * bump + .025f * Mathf.Sin(Time.unscaledTime * 5)));
                count.Value = ScreenKit.Coins(now, prize);
                count.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.unscaledTime * 9) * (k < 1 ? 1 : .3f));
                if (k < 1 && (coin += dt) > .09f)
                {
                    coin = 0;
                    ScreenSound.Play("say", .5f, 1 + part * .5f);
                    Sparks.Coins(new Vector2(UnityEngine.Random.Range(-W, W) * .42f, -H / 2 - 20), 4, H * 1.5f);
                }
                if (k >= 1 && t > seconds + 1.5f) break;
                yield return null;
            }
            Rush = false;
            yield return Over(.3f, k => { dark.color = new Color(.02f, .01f, .06f, .74f * (1 - k)); word.color = rays.color = new Color(1, 1, 1, 1 - k); layer.localScale = Vector3.one * (1 + k * .12f); });
            Destroy(layer.gameObject);
        }

        /// <summary>Kazancın üstüne yükselip sönen altın sayı.</summary>
        protected void Rise(Vector2 at, string text, float size = 46, Transform parent = null)
        {
            var n = BigNumber.On(parent ? parent : Root, at.x, at.y, size);
            n.Value = text;
            n.StartCoroutine(Go());
            IEnumerator Go()
            {
                var r = (RectTransform)n.transform;
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 1.1f)
                {
                    r.anchoredPosition = at + new Vector2(0, 46 * ScreenKit.Out(t));
                    r.localScale = Vector3.one * (ScreenKit.Back(t * 5) * (t > .75f ? 1 - (t - .75f) * 4 : 1));
                    yield return null;
                }
                Destroy(n.gameObject);
            }
        }
    }
}
