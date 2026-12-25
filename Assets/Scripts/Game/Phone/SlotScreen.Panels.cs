using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Slot ekranının yan panelleri: satın alma, çevirme düğmesi, bedava dönüş sayacı, ödeme tablosu.
    internal sealed partial class SlotScreen
    {
        RectTransform normal, bonus, badge, chosenBox;
        Image mood, spinFace, spinGlow, winGlow;
        LightRing spinRing;
        float spinTurn;
        Tap spinButton, turboButton, autoButton, freeButton, superButton, anteButton;
        Text autoLabel, freePrice, superPrice, anteText, badgeTitle, badgeNote;
        BigNumber win, badgeNumber, leftNumber, totalNumber;
        Text leftTitle;
        long winShown, winTo;

        void BuildSides(float left, float right, float foot)
        {
            TopBar();
            float x = -W / 2 + left / 2 + 4, top = H / 2;
            // Logo
            normal = ScreenKit.Node(Root, x, 0, left, H, "Sol");
            Shiny.On(normal, "l" + Id, 36, top - 82, 214, 136, 5);
            Tap Buy(float y, string title, string hex, Action click, out Text price)
            {
                var b = ScreenKit.Btn(normal, 0, y, 268, 88, "", ScreenKit.Hex(hex), click, 22, 20);
                ScreenKit.Rim(b.transform, ScreenKit.Hex("FFD873", .9f), 20, 3);
                ScreenKit.Shade(ScreenKit.Txt(b.transform, title, 0, 19, 246, 30, 21, Color.white, heavy: true));
                price = ScreenKit.Shade(ScreenKit.Txt(b.transform, "", 0, -16, 246, 36, 28, ScreenKit.Hex("FFE48A"), heavy: true));
                Gloss.On(b.transform, 268, 88, 5);
                return b;
            }
            freeButton = Buy(top - 212, Locks ? "KİLİTLE KAZAN AL" : "BEDAVA DÖNÜŞ AL", "C8286AF2", () => BuyPanel(BuyKind.Free), out freePrice);
            superButton = Buy(top - 312, Locks ? "SÜPER KİLİTLE KAZAN" : "SÜPER BEDAVA DÖNÜŞ", "7A2AD8F2", () => BuyPanel(BuyKind.Super), out superPrice);
            anteButton = ScreenKit.Btn(normal, 0, top - 398, 268, 62, "", ScreenKit.Hex("14122EE0"), () => { ante = !ante; Refresh(); }, 18, 18);
            anteText = ScreenKit.Txt(anteButton.transform, "", 0, 0, 244, 54, 17, Color.white, heavy: true);

            if (look.Doubles)
            {
                // Bekleyen kazanç varken görünür.
                doubleButton = ScreenKit.Btn(normal, 0, top - 482, 268, 78, "", ScreenKit.Hex("1F8A4AF2"), DoublePanel, 20, 18);
                ScreenKit.Rim(doubleButton.transform, ScreenKit.Hex("B8FFC8", .9f), 18, 3);
                ScreenKit.Shade(ScreenKit.Txt(doubleButton.transform, "İKİYE KATLA", 0, 16, 246, 30, 22, Color.white, heavy: true));
                doubleText = ScreenKit.Shade(ScreenKit.Txt(doubleButton.transform, "", 0, -16, 246, 30, 20, ScreenKit.Hex("FFE48A"), heavy: true));
                Gloss.On(doubleButton.transform, 268, 78, 3);
                doubleButton.gameObject.SetActive(false);
            }

            // Bedava dönüş sayacı
            bonus = ScreenKit.Node(Root, x, 0, left, H, "Bedava");
            Shiny.On(bonus, Locks ? "y7" : "y3", 34, top - 84, 212, 124, 2.5f);
            var box = ScreenKit.Plate(bonus, 0, top - 292, 268, 270, ScreenKit.Hex(look.Panel, .88f), 22);
            ScreenKit.Rim(box.transform, ScreenKit.Hex(accent), 22, 3);
            leftTitle = ScreenKit.Txt(box.transform, "KALAN DÖNÜŞ", 0, 106, 240, 30, 19, ScreenKit.Hex("E6E0FF"), heavy: true);
            leftNumber = BigNumber.On(box.transform, 0, 48, 72, false);
            ScreenKit.Plate(box.transform, 0, -14, 220, 2, new Color(1, 1, 1, .2f), 0);
            ScreenKit.Txt(box.transform, "TOPLAM KAZANÇ", 0, -40, 240, 30, 19, ScreenKit.Hex("E6E0FF"), heavy: true);
            totalNumber = BigNumber.On(box.transform, 0, -88, 42, room: 240);
            bonus.gameObject.SetActive(false);

            // Çarpan göstergesi
            badge = ScreenKit.Node(Root, x, top - H + foot + 116, 268, 176, "Çarpan");
            var plate = ScreenKit.Plate(badge, 0, 0, 268, 176, ScreenKit.Hex("0A0818D8"), 22);
            ScreenKit.Rim(plate.transform, ScreenKit.Hex("FFD873"), 22, 3);
            badgeTitle = ScreenKit.Txt(badge, "ÇARPAN", 0, 62, 240, 28, 18, ScreenKit.Hex("FFE8B0"), heavy: true);
            badgeNumber = BigNumber.On(badge, 0, 4, 74, room: 230);
            badgeNote = ScreenKit.Txt(badge, "", 0, -62, 246, 30, 17, ScreenKit.Hex("CFC8F0"));
            chosenBox = ScreenKit.Node(badge, 0, 0, 120, 120, "Seçilen");
            badge.gameObject.SetActive(false);

            // Sağ: çevirme, hız, otomatik
            float rx = W / 2 - right / 2 - 4;
            spinGlow = ScreenKit.Pic(Root, "isin", rx, -34, 330, 330);
            spinGlow.material = ScreenKit.Glow;
            spinRing = LightRing.Round(Root, rx, -34, 101, 20, ScreenKit.Hex(accent), 8);
            spinButton = ScreenKit.PicBtn(Root, "d_cevir", rx, -34, 186, 186, Hit);
            spinFace = (Image)spinButton.Face;
            spinButton.Sound = null;
            spinButton.Hover = 1.06f;
            turboButton = ScreenKit.PicBtn(Root, "d_hiz", rx - 54, 112, 92, 92, () => { turbo = !turbo; PlayerPrefs.SetInt("okey_mobil_hizli", turbo ? 1 : 0); Refresh(); });
            autoButton = ScreenKit.PicBtn(Root, "d_oto", rx + 54, 112, 92, 92, () => { if (auto > 0) Halt(); else AutoPanel(); });
            autoLabel = ScreenKit.Shade(ScreenKit.Txt(Root, "", rx, -150, 216, 32, 20, ScreenKit.Hex("FFE48A"), heavy: true));
            Tap Small(float dx, string label, Action click) => ScreenKit.Btn(Root, rx + dx, top - 46, 62, 58, label, ScreenKit.Hex("0B0A1ED8"), click, 26, 18);
            Small(-36, "i", InfoPanel);
            Tap music = null;
            music = Small(36, "♪", () => { ScreenSound.MusicOn = !ScreenSound.MusicOn; music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f); });
            music.Label.color = ScreenSound.MusicOn ? Color.white : new Color(1, 1, 1, .35f);

            // Alt çubuk
            float y = -H / 2 + foot / 2;
            ScreenKit.Plate(Root, 0, y, W + 40, foot, ScreenKit.Hex("05040CB8"), 0);
            PurseBox(Root, -W / 2 + 164, y, 292);
            winBox = ScreenKit.Plate(Root, (left - right) / 2, y, 480, 62, ScreenKit.Hex("07060FE0"), 18).rectTransform;
            winGlow = ScreenKit.Rim(winBox, ScreenKit.Hex(accent, .8f), 18, 2.4f);
            ScreenKit.Txt(winBox, "KAZANÇ", -186, 0, 90, 40, 17, ScreenKit.Hex("B9B4D8"), heavy: true);
            win = BigNumber.On(winBox, 34, 0, 34, room: 340);
            BetBox(Root, W / 2 - 146, y, 258);
        }

        protected override void Update()
        {
            base.Update();
            if (winShown != winTo)
            {
                long step = Math.Max(1, (long)((winTo - winShown) * Math.Min(1.0, Time.unscaledDeltaTime * 9)));
                winShown = winTo < winShown ? winTo : Math.Min(winTo, winShown + step);
                PaintWin();
            }
            if (mood.color.a > .01f) mood.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 5);
            // Çevirme düğmesi: beklerken soluk alır ve ok ağır ağır döner, basılınca hızla döner.
            float now = Time.unscaledTime;
            spinTurn = running ? 0 : spinTurn - Time.unscaledDeltaTime * (22 + 60 * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * .9f)), 8) * 4);
            spinFace.rectTransform.localRotation = Quaternion.Euler(0, 0, spinTurn);
            spinGlow.rectTransform.localRotation = Quaternion.Euler(0, 0, now * 18);
            spinGlow.color = ScreenKit.Hex(running ? "FF4A4A" : "8AF0A0", running ? .22f : .26f + .14f * Mathf.Sin(now * 3.2f));
            spinRing.Now = running ? LightRing.Beat.Spin : LightRing.Beat.Idle;
            bool counting = winShown != winTo;
            winGlow.color = counting ? Color.Lerp(ScreenKit.Hex("FFD873"), Color.white, .5f + .5f * Mathf.Sin(now * 24)) : ScreenKit.Hex(accent, .8f);
        }

        void PaintWin()
        {
            win.Value = winShown == 0 ? "" : ScreenKit.Coins(winShown, winTo);
            if (bonus.gameObject.activeSelf) totalNumber.Value = ScreenKit.Coins(winShown, winTo);
        }

        /// <summary>pay: bahsin yüzde biri cinsinden toplam.</summary>
        void ShowWin(long pay, bool now = false)
        {
            winTo = pay * Bet;
            if (!now) return;
            winShown = winTo;
            PaintWin();
        }

        void Refresh()
        {
            bool idle = !running;
            RefreshBet();
            spinFace.sprite = ScreenKit.Art(running ? "d_dur" : "d_cevir");
            if (running) spinFace.rectTransform.localRotation = Quaternion.identity;
            turboButton.Face.color = turbo ? Color.white : new Color(.55f, .55f, .62f);
            ((Image)autoButton.Face).sprite = ScreenKit.Art(auto > 0 ? "d_dur" : "d_oto");
            RefreshDouble();
            autoLabel.text = auto > 0 ? $"{auto} çevirme kaldı" : "";
            freeButton.Enabled = superButton.Enabled = idle && auto == 0;
            anteButton.Enabled = idle;
            freePrice.text = ScreenKit.Coins(SlotGame.Cost(BuyKind.Free, Bet));
            superPrice.text = ScreenKit.Coins(SlotGame.Cost(BuyKind.Super, Bet));
            anteText.text = (ante ? "<color=#8AF0A0>AÇIK</color>  " : "<color=#FFD873>KAPALI</color>  ") + $"İki kat bonus şansı\n<size=15><color=#CFC8F0>Çevirme {ScreenKit.Coins(SlotGame.Cost(BuyKind.Ante, Bet))}</color></size>";
        }

        protected override void BetChanged() { DoubleOffer(0); ShowWin(0, true); StopCycle(); Refresh(); }

        void Badge(int factor, bool pop = false)
        {
            if (G is FishingSlot or BookSlot or HerdSlot && free || G is LadderSlot) return;
            badge.gameObject.SetActive(true);
            badgeTitle.text = G is AnywhereSlot a && a.Extra == AnywhereExtra.Orbs && free ? "TOPLAM ÇARPAN" : G is FruitSlot ? "HER KAZANÇ" : "ÇARPAN";
            if (G is PortalSlot) badgeTitle.text = "EN BÜYÜK GEÇİT";
            if (G is GemsSlot) badgeTitle.text = "TOPLAM ÇARPAN";
            badgeNote.text = G is SharkSlot ? "yosun kaydıkça +1" : G is CakeSlot ? "en uzun makara +1" : G is StickSlot ? "her yapışma +1" : G is TouchSlot ? "altın jokerlerin toplamı" : G is JewelSlot j ? $"her {j.FeverStep} taş +{j.FeverPlus}" : G is WolfSlot ? "her dev kurt +1" : G is GemsSlot ? "yandaki makara ekler" : G is FruitSlot ? "bu katla ödenir" : G is WaysSlot { WheelSpins: not null } ? "çarktan gelen çarpan" : G is WaysSlot { WildSets: not null } ? "bütün kazançlar" : G is WaysSlot ? "her patlama +1" : G is TikiSlot ? "her maske +1" : G is PortalSlot ? "her atlayış +1" : G is NudgeSlot ? "her itiş +1" : G is StarSlot ? "her yıldız +1" : G is ClusterSlot ? "her lazer +1" : "";
            if (free && G.Choices > 1) PackFace(false);
            badgeNumber.Value = "x" + factor;
            StartCoroutine(Go());
            IEnumerator Go()
            {
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 3.2f) { badgeNumber.transform.localScale = Vector3.one * (1 + .35f * Mathf.Sin(t * Mathf.PI)); yield return null; }
                badgeNumber.transform.localScale = Vector3.one;
            }
            if (pop) Sparks.Flash(badge.anchoredPosition, new Color(1, .8f, .3f, .8f), 300);
        }

        // Balıkçı sayacı ve seçilen simge aynı kutuda durur.
        void Meter(SlotSpin spin)
        {
            if (G is not (FishingSlot or PirateSlot)) return;
            badge.gameObject.SetActive(true);
            if (G is PirateSlot)
            {
                int done = spin.Meter / PirateSlot.MapNeed;
                badgeTitle.text = "HARİTA";
                badgeNumber.Value = $"{spin.Meter % PirateSlot.MapNeed}/{PirateSlot.MapNeed}";
                badgeNote.text = done == 0 ? "üç parça bir sandık açar" : done + " sandık açıldı";
                return;
            }
            int level = Mathf.Min(3, spin.Meter / FishingSlot.LevelUp), next = (level + 1) * FishingSlot.LevelUp;
            badgeTitle.text = "BALIKÇI";
            badgeNumber.Value = level == 3 ? "x10" : $"{spin.Meter}/{next}";
            badgeNote.text = level == 3 ? "ağ en üst seviyede" : $"ağ {FishingSlot.LevelFactor[level]} kat, sonra {FishingSlot.LevelFactor[level + 1]} kat";
        }

        void FreeCount(SlotSpin spin)
        {
            if (!free) return;
            leftNumber.Value = gold || G is SharkSlot ? spin.Index.ToString() : (spin.Of - spin.Index).ToString();
        }

        IEnumerator More(int added)
        {
            ScreenSound.Play("bonus", .8f);
            Sparks.Confetti(W, H / 2, 60);
            Sparks.Firework(World(new Vector2(-bw * .3f, 40)), ScreenKit.Hex(accent), 190);
            Sparks.Firework(World(new Vector2(bw * .3f, 40)), ScreenKit.Hex("FFD873"), 190);
            var at = World(default);
            var box = ScreenKit.Node(over, at.x, at.y, 10, 10, "Yeni dönüşler");
            var group = box.gameObject.AddComponent<CanvasGroup>();
            var rays = ScreenKit.Pic(box, "isin", 0, 0, 900, 900);
            rays.material = ScreenKit.Glow;
            rays.color = ScreenKit.Hex(accent, .5f);
            var word = Shiny.On(box, "y3", 0, -84, 380, 190, .5f);
            word.Flash = 1;
            BigNumber.On(box, 0, 92, 150).Value = "+" + added;
            leftNumber.Value = (int.Parse(leftNumber.Value) + added).ToString();
            Punch.Hit(leftNumber, .5f);
            yield return Over(1.6f, t =>
            {
                float gone = Mathf.Clamp01((t - .85f) / .15f);
                box.localScale = Vector3.one * (ScreenKit.Back(t * 5) + gone * .25f);
                group.alpha = 1 - gone;
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 50);
            });
            Destroy(box.gameObject);
        }

        // ---------- Bedava dönüş kapısı ----------

        RectTransform Curtain(out Image dark, out Image rays, float strength = .8f)
        {
            var layer = ScreenKit.Node(Root, 0, 0, W + 60, H + 60, "Perde");
            dark = layer.gameObject.AddComponent<Image>();
            dark.color = ScreenKit.Hex(look.Panel, strength);
            rays = ScreenKit.Pic(layer, "isin", 0, 20, W, W);
            rays.material = ScreenKit.Glow;
            rays.color = ScreenKit.Hex(accent, .55f);
            var second = ScreenKit.Pic(layer, "isin", 0, 20, W * 1.2f, W * 1.2f);
            second.material = ScreenKit.Glow;
            second.color = ScreenKit.Hex("FFD873", .22f);
            second.gameObject.AddComponent<SlowTurn>().Speed = -9;
            Warp.On(layer, ScreenKit.Hex(accent), W * .62f, count: 46).Power = .35f;
            Sparks.transform.SetAsLastSibling();
            return layer;
        }

        IEnumerator Pause(RectTransform layer, Graphic hit, Image rays, float seconds)
        {
            bool go = false;
            var tap = Tap.On(hit, () => go = true, null);
            tap.Hover = 1;
            Rush = false;
            for (float t = 0; t < seconds && !go && !Rush; t += Time.unscaledDeltaTime)
            {
                rays.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 16);
                yield return null;
            }
            Rush = false;
        }

        IEnumerator EnterFree()
        {
            // Saçılımlar zıplar, sonra perde açılır.
            int key = gold ? G.Special : G.Scatter;
            ScreenSound.Play("bonus");
            foreach (var p in grid) if (p != null) { p.Dim = p.Symbol == key ? 1 : .35f; if (p.Symbol == key) Sparks.Twinkle(World(p.At), cw * .5f, Color.white, 8, cw * .5f); }
            Rush = false;
            cheer = true;
            yield return Over(1.3f, t =>
            {
                foreach (var p in grid)
                {
                    if (p == null) continue;
                    if (p.Symbol != key) { p.Grey = Mathf.Clamp01(t * 4) * .7f; continue; }
                    p.Scale = 1 + .26f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3));
                    p.Turn = .16f * Mathf.Sin(t * Mathf.PI * 6);
                    p.Shine = Mathf.Repeat(t * 3, 1);
                    p.Glow = .9f;
                }
            });
            cheer = false;
            yield return Tunnel();
            if (asking) yield return Pick();
            if (G is TrainSlot) gold = true;               // ana oyunu çizgili, özelliği kilitle ve kazan

            bool super = round.Buy == BuyKind.Super;
            var layer = Curtain(out var dark, out var rays);
            var word = Shiny.On(layer, gold ? "y7" : super ? "y5" : "y3", 0, 130, 640, 320, 1.4f);
            word.Flash = 1;
            int count = gold ? GoldSlot.Respins : round.Spins[1].Of;
            bool wheel = round.WheelSpins > 0;             // dönüş sayısını çark söyleyecek
            bool dive = G is SharkSlot;                    // dönüş sayısı baştan belli değil
            var number = BigNumber.On(layer, 0, -90, 130);
            number.Value = wheel || dive ? "" : count.ToString();
            ScreenKit.Shade(ScreenKit.Txt(layer, wheel ? "KADER ÇARKI SENİ BEKLİYOR" : dive ? "YOSUN BİTENE KADAR DALIŞ" : gold ? "HAK  ·  " + look.Refill : "BEDAVA DÖNÜŞ KAZANDIN", 0, -196, 900, 50, 34, Color.white, heavy: true), -3, .7f);
            ScreenKit.Txt(layer, "Başlamak için dokun", 0, -270, 600, 40, 22, new Color(1, 1, 1, .7f));
            Sparks.Confetti(W, H / 2, 110);
            Sparks.Coins(new Vector2(-W * .34f, -H / 2), 26, H * 1.6f);
            Sparks.Coins(new Vector2(W * .34f, -H / 2), 26, H * 1.6f);
            for (int i = 0; i < 4; i++) Sparks.Firework(new Vector2((i - 1.5f) * W * .24f, H * (.16f + .1f * (i % 2))), papers[i], 200);
            Shake(16);
            yield return Over(.5f, t => { word.Rect.localScale = Vector3.one * ScreenKit.Back(t); number.transform.localScale = Vector3.one * ScreenKit.Back(t * 1.6f - .6f); });
            yield return Pause(layer, dark, rays, auto > 0 ? 2 : 3.6f);

            free = true;
            normal.gameObject.SetActive(false);
            bonus.gameObject.SetActive(true);
            badge.gameObject.SetActive(false);
            leftTitle.text = gold ? "KALAN HAK" : dive ? "DALIŞ" : "KALAN DÖNÜŞ";
            leftNumber.Value = count.ToString();
            totalNumber.Value = ScreenKit.Coins(winShown);
            mood.color = ScreenKit.Hex(accent, .30f);
            Settle();
            if (G is ManorSlot && round.Choice == ManorSlot.Count) tumbles = true; // Kont'un gecesinde kazananlar düşer
            if (G is ClusterSlot { Spots: true }) spots = round.Spins[1].Frames[0].Spots;
            if (gold) for (int i = 0; i < grid.Length; i++) if (grid[i] != null && grid[i].Symbol != G.Special) grid[i] = null;
            ShowChips(true, super && G is GiftSlot gift ? gift.SuperStart : 0);
            if (G is TomeSlot) Book(0);
            if (G is FruitSlot) Badge(super ? 10 : 3);
            int start = !super ? 1 : G is WolfSlot v ? v.SuperStart : G is GemsSlot e ? e.SuperStart : G is WaysSlot w ? w.SuperStart : G is NudgeSlot n ? n.SuperStart : G is StarSlot s ? s.SuperStart : G is ClusterSlot { Lasers: true } c ? c.SuperStart : G is TikiSlot k ? k.SuperStart : dive ? 5 : 1;
            if (G.Choices > 1) PackFace(true);
            if (start > 1) Badge(start);
            Meter(new SlotSpin { Meter = super && G is FishingSlot ? FishingSlot.LevelUp : 0 });
            yield return Over(.3f, t => { layer.localScale = Vector3.one * (1 + t * .15f); dark.color = ScreenKit.Hex(look.Panel, .8f * (1 - t)); rays.color = new Color(1, 1, 1, 1 - t); word.Alpha = 1 - t; word.Draw(); });
            Destroy(layer.gameObject);
            if (round.Chosen >= 0) yield return Choose();
            if (wheel) yield return Wheel();
        }

        // Bedava dönüşe geçiş: simgeler ışık tünelinden üstüne üstüne gelir.
        IEnumerator Tunnel()
        {
            var layer = ScreenKit.Node(Root, 0, 0, W + 60, H + 60, "Geçiş");
            var dark = layer.gameObject.AddComponent<Image>();
            var warp = Warp.On(layer, ScreenKit.Hex(accent), W * .62f, art.mainTexture, G.Regular);
            var core = ScreenKit.Pic(layer, "isin", 0, 0, W * .8f, W * .8f);
            core.material = ScreenKit.Glow;
            ScreenSound.Play("vin");
            Air.Drive = 6;
            yield return Over(1.25f, t =>
            {
                dark.color = ScreenKit.Hex(look.Panel, Mathf.Clamp01(t * 3) * .92f);
                warp.Power = ScreenKit.InOut(t * 1.7f);
                core.color = Color.Lerp(ScreenKit.Hex(accent), Color.white, t) * new Color(1, 1, 1, .8f * t);
                core.rectTransform.localScale = Vector3.one * (.3f + 1.5f * t * t);
                core.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 200);
            });
            ScreenSound.Play("patlama", .5f);
            Destroy(layer.gameObject);
        }

        // Kitap açılır, simgeler hızla geçer ve biri seçilir.
        IEnumerator Choose()
        {
            var layer = Curtain(out var dark, out var rays);
            ScreenKit.Pic(layer, "l" + Id, 0, 250, 340, 160);
            var plate = ScreenKit.Plate(layer, 0, 0, 280, 280, ScreenKit.Hex("1A0E04F2"), 32);
            ScreenKit.Rim(plate.transform, ScreenKit.Hex("FFD873"), 32, 5);
            var face = Symbol(plate.transform, Id, 0, 0, 0, 230);
            var text = ScreenKit.Shade(ScreenKit.Txt(layer, "Simge seçiliyor…", 0, -200, 900, 60, 36, Color.white, heavy: true), -3, .7f);
            for (int i = 0; i < 26; i++)
            {
                Punch.Hit(plate, .02f);
                Show(face, Id, i == 25 ? round.Chosen : (i * 4 + 1) % G.Regular);
                ScreenSound.Play("cita", .6f, 1 + i * .02f);
                yield return Wait(.045f + i * i * .0005f);
            }
            text.text = G.Symbols[round.Chosen] + " makaraları kaplayacak";
            ScreenSound.Play("kazan1");
            Sparks.Burst(Vector2.zero, look.Tint(round.Chosen), 160, 24);
            Sparks.Wave(Vector2.zero, ScreenKit.Hex("FFD873"), 700, .7f);
            yield return Over(.4f, t => plate.rectTransform.localScale = Vector3.one * (1 + .25f * Mathf.Sin(t * Mathf.PI)));
            yield return Pause(layer, dark, rays, 1.6f);
            Destroy(layer.gameObject);
            badge.gameObject.SetActive(true);
            badgeTitle.text = "SEÇİLEN SİMGE";
            badgeNumber.Value = "";
            badgeNote.text = G.Symbols[round.Chosen];
            ScreenKit.Wipe(chosenBox);
            Symbol(chosenBox, Id, round.Chosen, 0, 2, 104);
        }

        IEnumerator LeaveFree()
        {
            Rush = false;
            Hidden = 0;
            yield return Wait(.5f);
            yield return Celebrate(round.Prize(Bet), (int)round.Pay, round.Capped);
            var layer = Curtain(out var dark, out var rays, .86f);
            var word = Shiny.On(layer, "y4", 0, 170, 640, 150, 1.6f);
            ScreenKit.Shade(ScreenKit.Txt(layer, "KAZANDIN", 0, 62, 600, 50, 32, ScreenKit.Hex("E6E0FF"), heavy: true));
            var number = BigNumber.On(layer, 0, -36, 110, room: W * .8f);
            string note = gold ? $"{round.FreeSpins} çevirmede" : $"{round.FreeSpins} bedava dönüşte";
            ScreenKit.Txt(layer, $"{note}  ·  bahsin {ScreenKit.Times((int)round.Pay)}", 0, -140, 900, 44, 28, Color.white, heavy: true);
            ScreenKit.Txt(layer, "Devam etmek için dokun", 0, -240, 600, 40, 22, new Color(1, 1, 1, .7f));
            ScreenSound.Play("ozet");
            long prize = round.Prize(Bet);
            if (prize > 0) Sparks.Confetti(W, H / 2, 90);
            if (round.Pay >= Big) for (int i = 0; i < 5; i++) Sparks.Firework(new Vector2((i - 2) * W * .2f, H * (.2f + .1f * (i % 2))), papers[i], 200);
            float ticked = 0;
            yield return Over(1.1f, t =>
            {
                word.Rect.localScale = Vector3.one * ScreenKit.Back(t * 2);
                number.Value = ScreenKit.Coins((long)(prize * (double)ScreenKit.Out(t)), prize);
                if (t < ticked || prize == 0) return;
                ticked = t + .07f;
                ScreenSound.Play("say", .5f, 1 + t * .5f);
                Punch.Hit(number, .02f);
            });
            if (prize > 0) { Punch.Hit(number, .12f); Sparks.Wave(new Vector2(0, -36), ScreenKit.Hex("FFD873"), W * .4f, .7f); }
            yield return Pause(layer, dark, rays, auto > 0 ? 2 : 6);
            free = false;
            if (G is ManorSlot) tumbles = false;
            Uncoil();
            vaults = 0;
            held.Clear();
            spots = null;
            mood.color = Color.clear;
            bonus.gameObject.SetActive(false);
            normal.gameObject.SetActive(true);
            badge.gameObject.SetActive(false);
            ShowChips(false, 0);
            ScreenKit.Wipe(chosenBox);
            if (gold)
            {
                // Boş kalan hücreler ana oyuna dönerken simgeyle dolar.
                for (int i = 0; i < grid.Length; i++) if (grid[i] == null) { var at = Spot(i); grid[i] = new Piece { Symbol = strip[i], Cell = i, At = at, To = at, Side = cw * .95f }; }
            }
            if (G is TrainSlot) gold = false;
            Destroy(layer.gameObject);
        }

        // ---------- Sayfalar ----------

        internal static RawImage Symbol(Transform parent, int game, int symbol, float x, float y, float size)
        {
            var i = ScreenKit.Node(parent, x, y, size, size, "Simge").gameObject.AddComponent<RawImage>();
            i.raycastTarget = false;
            Show(i, game, symbol);
            return i;
        }

        static void Show(RawImage i, int game, int symbol)
        {
            var t = ScreenKit.Tex("s" + game);
            i.texture = t;
            var c = QuadSheet.Cell(SlotLook.Of(game).Face(symbol, 0), 4, AtlasRows(t));
            i.uvRect = new Rect(c.x, c.y, c.z - c.x, c.w - c.y);
        }

        void BuyPanel(BuyKind kind)
        {
            if (running) return;
            bool super = kind == BuyKind.Super;
            var p = App.Pop(760, 560, null);
            ScreenKit.Pic(p, Locks ? "y7" : super ? "y5" : "y3", 0, 160, 420, 190);
            var line = ScreenKit.Txt(p, "", 0, 36, 660, 60, 22, ScreenKit.Hex("D8D2F4"));
            line.text = super ? look.Super + "." : Locks ? look.Lock : "Özellik hemen başlar; kaç saçılım geldiği şansına kalmış.";
            var price = BigNumber.On(p, 0, -48, 64, room: 640);
            var bet = ScreenKit.Txt(p, "", 0, -116, 300, 40, 24, ScreenKit.Hex("FFD873"), heavy: true);
            Tap go = null;
            void Paint()
            {
                price.Value = ScreenKit.Coins(SlotGame.Cost(kind, Bet));
                bet.text = $"Bahis {ScreenKit.Cash(Bet)}";
                go.Label.text = Wallet.Cents >= SlotGame.Cost(kind, Bet) ? "SATIN AL" : "BAKİYE YETMİYOR";
            }
            go = ScreenKit.Btn(p, 130, -206, 280, 72, "", ScreenKit.Hex("2FA84A"), () => { App.ClosePop(); StartCoroutine(Loop(kind)); }, 26, 20);
            ScreenKit.Btn(p, -170, -206, 220, 72, "Vazgeç", ScreenKit.Hex("4A4468"), App.ClosePop, 24, 20);
            ScreenKit.Btn(p, -190, -116, 60, 52, "−", ScreenKit.Hex("3A3560"), () => { Step(-1); Paint(); }, 30).Repeat = true;
            ScreenKit.Btn(p, 190, -116, 60, 52, "+", ScreenKit.Hex("3A3560"), () => { Step(1); Paint(); }, 30).Repeat = true;
            Paint();
        }

        void AutoPanel()
        {
            if (running) return;
            var p = App.Pop(700, 440, "Otomatik Çevirme");
            ScreenKit.Txt(p, "Kaç kez çevrilsin?", 0, 96, 600, 40, 24, ScreenKit.Hex("D8D2F4"));
            int[] counts = { 10, 25, 50, 100, 250 };
            for (int i = 0; i < counts.Length; i++)
            {
                int n = counts[i];
                ScreenKit.Btn(p, (i - 2) * 124, 20, 112, 80, n.ToString(), ScreenKit.Hex("6A3AD8"), () => { App.ClosePop(); auto = n; StartCoroutine(Loop(BuyKind.None)); }, 32, 20);
            }
            Tap stop = null;
            string Label() => stopAtBonus ? "Bonus gelince dur:  AÇIK" : "Bonus gelince dur:  KAPALI";
            stop = ScreenKit.Btn(p, 0, -84, 420, 62, Label(), ScreenKit.Hex("2A2648"), () => { stopAtBonus = !stopAtBonus; stop.Label.text = Label(); }, 21, 18);
            ScreenKit.Txt(p, "Bakiyen yetmeyince kendiliğinden durur.", 0, -152, 600, 36, 18, ScreenKit.Hex("9A94C0"));
        }

        void InfoPanel()
        {
            var p = App.Pop(W * .86f, H * .92f, G.Name + "  ·  " + G.Tagline);
            float w = W * .86f - 60, h = H * .92f - 100;
            var list = ScreenKit.List(p, 0, -34, w, h, 100);
            var body = list.content;
            float y = -8;
            Text Line(string text, float height, int size, Color c, bool heavy = false, float dx = 0, float width = 0)
            {
                var t = ScreenKit.Txt(body, text, 0, 0, width > 0 ? width : w - 30, height, size, c, TextAnchor.MiddleLeft, heavy);
                Top(t.rectTransform, dx, y - height / 2);
                return t;
            }
            void Top(RectTransform r, float x, float at) { r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.anchoredPosition = new Vector2(x, at); }
            string dots = new string('●', G.Volatility) + new string('○', 5 - G.Volatility);
            Line($"Geri ödeme %96,5   ·   En çok {G.MaxWin:N0} kat   ·   Dalgalanma {dots}", 40, 22, ScreenKit.Hex("FFD873"), true);
            y -= 46;
            foreach (string rule in look.Rules) { Line("•  " + rule, 40, 21, ScreenKit.Hex("E6E0FF")); y -= 42; }
            y -= 10;
            // Özel simgeler
            var special = new List<int>();
            for (int s = G.Regular; s < G.Symbols.Length; s++) special.Add(s);
            int across = special.Count > 4 ? 4 : Mathf.Max(3, special.Count);
            for (int i = 0; i < special.Count; i++)
            {
                if (i > 0 && i % across == 0) y -= 112;
                float x = -w / 2 + 70 + i % across * (w / across);
                Top(Symbol(body, Id, special[i], 0, 0, 92).rectTransform, x, y - 50);
                var t = ScreenKit.Txt(body, G.Symbols[special[i]] + "\n<size=16><color=#B9B4D8>" + (look.Notes?[i] ?? (special[i] == G.Wild && special[i] == G.Scatter ? "joker ve saçılım" : special[i] == G.Wild ? "joker" : special[i] == G.Scatter ? $"{G.ScatterNeed} tanesi özelliği açar" : G is GoldSlot g && special[i] == g.Boss ? "bütün değerleri toplar" : look.Special)) + "</color></size>", 0, 0, 240, 70, 21, Color.white, TextAnchor.MiddleLeft, true);
                Top(t.rectTransform, x + 176, y - 50);
            }
            y -= 118;
            Line($"Ödemeler, {ScreenKit.Cash(Bet)} bahisle", 36, 22, ScreenKit.Hex("FFD873"), true);
            y -= 46;
            const int each = 4;
            int tall = 0;
            for (int s = 0; s < G.Regular; s++)
            {
                float x = -w / 2 + (s % each + .5f) * (w / each);
                var pays = new List<string>();
                foreach (var (count, pay) in G.PayTable(s)) pays.Add($"<color=#B9B4D8>{count}</color>   {ScreenKit.Coins((long)pay * Bet)}");
                tall = Mathf.Max(tall, pays.Count);
                float high = Mathf.Max(112, pays.Count * 26 + 16);
                var plate = ScreenKit.Plate(body, 0, 0, w / each - 14, high, ScreenKit.Hex("1C1838D0"), 18);
                Top(plate.rectTransform, x, y - high / 2);
                Symbol(plate.transform, Id, s, -(w / each) / 2 + 66, 0, 92);
                ScreenKit.Txt(plate.transform, string.Join("\n", pays), 56, 0, w / each - 150, high - 10, 19, Color.white, TextAnchor.MiddleLeft, true);
                if (s % each == each - 1 || s == G.Regular - 1) y -= Mathf.Max(112, tall * 26 + 16) + 12;
            }
            Line("Sonuç çevirmeye basınca belli olur; hız, durdurma ya da önceki turlar sonucu değiştirmez.", 40, 18, ScreenKit.Hex("9A94C0"));
            y -= 50;
            body.sizeDelta = new Vector2(w, -y + 10);
        }
    }
}
