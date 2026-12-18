using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Game
{
    public sealed class Interface
    {
        readonly Bootstrap app;
        readonly Settings prefs;
        readonly Transform canvas;
        readonly Font font;
        readonly Text toast;
        Transform page, card, scores, preview, emoteWheel, radioPanel;
        GameObject resume, pauseCard, hintBox, dot;
        readonly RectTransform[] bubbles = new RectTransform[4];
        readonly Text[] bubbleTexts = new Text[4];
        readonly float[] bubbleUntil = new float[4];
        int lockedAt;
        Text top, handScoreLabel, pauseModeLabel, radioTitle, radioVolLabel, scoreboard, hint;
        Button[] radioChannelBtns = Array.Empty<Button>();
        Button next;
        float hide;
        string rackKey;
        int points, rackPairs;
        const string Cream = "FFF0D4", Gold = "F5C478", Ink = "241912", Pine = "16604E";
        public Camera Camera { get; }

        public Interface(Bootstrap bootstrap)
        {
            app = bootstrap;
            prefs = app.settings;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Camera = new GameObject("Göz", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            Camera.nearClipPlane = .018f;
            Camera.farClipPlane = 40;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = ColorOf(Ink);
            prefs.ApplyGraphics(Camera);
            new GameObject("Girdi", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var display = new GameObject("Arayüz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = display.transform;
            display.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = display.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.matchWidthOrHeight = .65f;
            var notice = Box(canvas, 0, 224, 760, 58, "8D3724");
            toast = Label(notice, "", 0, 0, 20, 742);
            notice.gameObject.SetActive(false);
            Menu();
        }

        static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        static RectTransform Rect(Transform parent, float x, float y, float w, float h)
        {
            var r = new GameObject("Öğe", typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static RectTransform Box(Transform p, float x, float y, float w, float h, string color)
        {
            var r = Rect(p, x, y, w, h);
            var image = r.gameObject.AddComponent<Image>();
            image.color = ColorOf(color);
            image.raycastTarget = false;
            return r;
        }

        Text Label(Transform p, string title, float x, float y, int size, float width = 420,
            string color = Cream, float height = 50)
        {
            var t = Rect(p, x, y, width, height).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = title;
            t.color = ColorOf(color);
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        Button Action(Transform parent, string title, float y, Action click, float x = 0,
            float w = 364, string bg = Pine)
        {
            var r = Box(parent, x, y, w, 48, bg);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = r.GetComponent<Image>();
            b.targetGraphic.raycastTarget = true;
            var colors = b.colors;
            colors.highlightedColor = ColorOf("FFD089");
            b.colors = colors;
            b.onClick.AddListener(() => click());
            Label(r, title, 0, 0, 21, w - 6);
            return b;
        }

        InputField Field(string value, int y, int width = 364, int x = 0)
        {
            var r = Box(card, x, y, width, 48, Cream);
            r.GetComponent<Image>().raycastTarget = true;
            var field = r.gameObject.AddComponent<InputField>();
            field.targetGraphic = r.GetComponent<Image>();
            field.textComponent = Label(r, "", 0, 0, 21, width - 16, Ink);
            field.characterLimit = 18;
            field.text = value;
            return field;
        }

        void Clear()
        {
            if (page) { page.gameObject.SetActive(false); UnityEngine.Object.Destroy(page.gameObject); }
            page = Rect(canvas, 0, 0, 1280, 720);
            toast.transform.parent.SetAsLastSibling();
        }

        void Panel(string title)
        {
            Clear();
            card = Box(page, 0, 0, 464, 642, "271A14F5");
            Box(card, 0, 318, 464, 6, Gold);
            Label(card, "K A H V E H A N E", 0, 266, 17, 420, Gold);
            Label(card, title, 0, 212, 39);
            Box(card, 0, 169, 364, 2, "815936");
        }

        public void Menu()
        {
            if (!preview)
            {
                preview = Shapes.Root(null, "Kahvehane");
                Room.Build(preview);
                Camera.transform.SetPositionAndRotation(new Vector3(-1, 1.84f, -2.65f), Quaternion.Euler(20, 21, 0));
                Camera.fieldOfView = 50;
            }
            Panel("OKEY 101");
            Label(card, "Hoş geldin, " + prefs.name, 0, 116, 21);
            Action(card, "Oyun Kur", 36, () => Connection(true));
            Action(card, "Oyuna Bağlan", -28, () => Connection(false));
            Action(card, "Ayarlar", -92, Options, bg: "76402A");
            Action(card, "Çıkış", -156, () => Application.Quit(), bg: "503326");
            Label(card, "YEREL AĞ     /     4 KİŞİLİK MASA", 0, -264, 15, 420, Gold);
        }

        void Connection(bool host)
        {
            Panel(host ? "Oyun Kur" : "Oyuna Bağlan");
            Label(card, host ? "Bağlantı noktası" : "Sunucu IPv4 adresi      /      Port", 0, 122, 20);
            var ip = host ? null : Field(prefs.address, 68, 236, -64);
            var port = Field(prefs.port.ToString(), 68, host ? 364 : 114, host ? 0 : 125);
            port.contentType = InputField.ContentType.IntegerNumber;
            if (host)
            {
                Label(card, "Oyun Modu", 0, 8, 19, 364, Gold);
                Button classicBtn = null, freeBtn = null;
                var desc = Label(card, "", 0, -96, 15, 410, Cream, 44);
                void RefreshMode()
                {
                    bool free = prefs.mode == RuleMode.Free;
                    classicBtn.GetComponent<Image>().color = ColorOf(free ? "54382A" : Pine);
                    freeBtn.GetComponent<Image>().color = ColorOf(free ? Pine : "54382A");
                    desc.text = free
                        ? "Yasak yok: istediğin zaman aç, taş çek/at; hileye oyuncular karar verir."
                        : "Klasik 101 kuralları ve cezalar bilgisayar tarafından denetlenir.";
                }
                classicBtn = Action(card, "Klasik Mod", -42, () => { prefs.mode = RuleMode.Strict; RefreshMode(); }, -94, 176);
                freeBtn = Action(card, "Serbest Mod", -42, () => { prefs.mode = RuleMode.Free; RefreshMode(); }, 94, 176);
                RefreshMode();
            }
            Action(card, host ? "Masayı Kur" : "Bağlan", host ? -168 : -60, () =>
            {
                if (host) prefs.Apply(true);
                app.Connect(host, ip ? ip.text : "127.0.0.1", port.text);
            });
            Action(card, "Geri", -246, Menu, bg: "503326");
        }

        void Options()
        {
            Panel("Ayarlar");
            Label(card, "Oyuncu adı", -127, 126, 18, 132);
            var name = Field(prefs.name, 126, 225, 70);
            void Cycle(int y, Func<string> read, Action change)
            {
                var b = Action(card, read(), y, change, bg: "643E2B");
                b.onClick.AddListener(() => b.GetComponentInChildren<Text>().text = read());
            }
            Cycle(68, () => "Karakter   /   " + (prefs.avatar + 1) + "   " +
                new[] { "Kasketli", "Emekli", "Genç", "Tespihli" }[prefs.avatar],
                () => prefs.avatar = (prefs.avatar + 1) % 4);
            Cycle(11, () => $"Fare hassasiyeti   /   {prefs.sensitivity:F2}",
                () => prefs.sensitivity = prefs.sensitivity >= .39f ? .05f : prefs.sensitivity + .05f);
            Cycle(-46, () => $"Ses   /   %{prefs.volume * 100:0}",
                () => prefs.volume = prefs.volume >= .99f ? 0 : prefs.volume + .1f);
            var quality = Action(card, "", -103, () => prefs.quality = (prefs.quality + 1) % 3,
                -76, 212, "643E2B");
            var aa = Action(card, "", -103, () => prefs.fxaa = !prefs.fxaa, 110, 144, "643E2B");
            void GraphicsLabels()
            {
                quality.GetComponentInChildren<Text>().text = "Grafik / " + new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality];
                aa.interactable = prefs.quality > 0;
                aa.GetComponentInChildren<Text>().text = prefs.quality == 0 ? "AA kapalı" : prefs.fxaa ? "FXAA" : "MSAA 4x";
            }
            quality.onClick.AddListener(GraphicsLabels);
            aa.onClick.AddListener(GraphicsLabels);
            GraphicsLabels();
            Cycle(-160, () => "Bot   /   " + new[] { "Kolay", "Normal", "Zor" }[(int)prefs.difficulty],
                () => prefs.difficulty = (Difficulty)(((int)prefs.difficulty + 1) % 3));
            Cycle(-217, () => "Oyun modu   /   " + (prefs.mode == RuleMode.Strict ? "Klasik" : "Serbest"),
                () => prefs.mode = prefs.mode == RuleMode.Strict ? RuleMode.Free : RuleMode.Strict);
            Action(card, "Kaydet ve Dön", -279, () =>
            {
                string n = name.text.Trim();
                if (n.Length == 0 || n.Any(c => c == '<' || c == '>' || char.IsControl(c)) ||
                    n.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase))
                { Toast("Geçerli bir ad yazın."); return; }
                prefs.name = n;
                prefs.Apply(true);
                prefs.ApplyGraphics(Camera);
                Menu();
            });
        }

        public void Connecting()
        {
            Panel("Bağlanıyor…");
            Action(card, "İptal", -246, () => app.Leave());
        }

        public void Lobby(Snapshot v)
        {
            Panel("Bekleme Odası");
            string addresses = prefs.address;
            if (app.Host)
            {
                try
                {
                    addresses = string.Join("    ", Dns.GetHostAddresses(Dns.GetHostName())
                        .Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString())
                        .DefaultIfEmpty("127.0.0.1"));
                }
                catch (SocketException) { addresses = "127.0.0.1"; }
            }
            Label(card, $"{addresses}    /    {prefs.port}", 0, 134, 17, 430, Gold, 44);
            Label(card, "Mod: " + (v.mode == RuleMode.Free ? "Serbest (Yasaksız)" : "Klasik (Kurallı)"), 0, 98, 17, 430, Cream, 32);
            for (int i = 0; i < 4; i++)
                Label(card, $"{i + 1}     {(string.IsNullOrEmpty(v.chairs[i].name) ? "Boş" : v.chairs[i].name)}" +
                    (i == v.me ? "    (sen)" : ""), 0, 58 - 47 * i, 22);
            if (app.Host) Action(card, "Başlat", -178, () => app.link.Send(Intent.Start));
            else Label(card, "Kurucunun başlatması bekleniyor", 0, -178, 18);
            Action(card, "Masadan Ayrıl", -246, () => app.Leave(), bg: "503326");
        }

        public void Play()
        {
            preview.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(preview.gameObject);
            preview = null;
            Clear();
            var screen = (RectTransform)page;
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.sizeDelta = Vector2.zero;
            var reticle = Rect(page, 0, 0, 8, 8).gameObject.AddComponent<RawImage>();
            reticle.raycastTarget = false;
            reticle.texture = Crosshair();
            dot = reticle.gameObject;
            dot.SetActive(false);
            var info = Box(page, 0, 0, 456, 52, "241912CC");
            info.anchorMin = info.anchorMax = info.pivot = new Vector2(0, 1);
            info.anchoredPosition = new Vector2(10, -10);
            top = Label(info, "", 0, 0, 16, 436, height: 48);
            top.alignment = TextAnchor.MiddleLeft;
            top.resizeTextForBestFit = true;
            top.resizeTextMinSize = 12;
            top.resizeTextMaxSize = 16;

            // Dedicated top-left hand points badge (El Puanı + Per Puanı + Seçili Taş Puanı).
            var scoreBox = Box(page, 0, 0, 456, 34, "164538E6");
            scoreBox.anchorMin = scoreBox.anchorMax = scoreBox.pivot = new Vector2(0, 1);
            scoreBox.anchoredPosition = new Vector2(10, -64);
            Box(scoreBox, 0, 16, 456, 2, Gold);
            handScoreLabel = Label(scoreBox, "", 0, -1, 16, 436, Gold, 30);
            handScoreLabel.alignment = TextAnchor.MiddleLeft;
            handScoreLabel.resizeTextForBestFit = true;
            handScoreLabel.resizeTextMinSize = 12;
            handScoreLabel.resizeTextMaxSize = 16;
            // Temporary action hint pill (hidden during normal play so the bottom stays completely clean).
            var hintRect = Box(page, 0, 0, 520, 34, "143E36E0");
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(.5f, 0);
            hintRect.anchoredPosition = new Vector2(0, 26);
            hint = Label(hintRect, "", 0, 0, 16, 506, Gold, 32);
            hintBox = hintRect.gameObject;
            hintBox.SetActive(false);

            // Esc Pause Menu overlay with Controls guide + Devam Et + Masadan Ayrıl.
            var overlay = Box(page, 0, 0, 0, 0, "11090588");
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var resumeButton = overlay.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = overlay.GetComponent<Image>();
            resumeButton.targetGraphic.raycastTarget = true;
            resumeButton.transition = Selectable.Transition.None;
            resumeButton.onClick.AddListener(Lock);
            resume = overlay.gameObject;

            var menuCard = Box(overlay, 0, 0, 650, 520, "241912F7");
            menuCard.GetComponent<Image>().raycastTarget = true;
            Box(menuCard, 0, 257, 650, 6, Gold);
            Label(menuCard, "OYUN MENÜSÜ", 0, 222, 30, 600, Cream, 42);
            pauseModeLabel = Label(menuCard, "", 0, 186, 16, 600, Gold, 28);
            Box(menuCard, 0, 164, 580, 2, "815936");
            var controlsText = Label(menuCard,
                "Sol Tık  ·  Taş al / bırak / çek        |        Sol Tık (2 sn basılı)  ·  Taşı ters çevir\n" +
                "Sağ Tık  ·  Istakaya koy / atık at / pere işle        |        Alt + Sağ Tık  ·  Okey değiştir\n" +
                "Ctrl + Sol Tık  ·  Çoklu taş seç        |        F  ·  Seçili taşları indir / işle\n" +
                "Space  ·  Kuş görünümü (Masada istediğin yere koy · R: 90° çevir · Sağ Tık: per taşı)\n" +
                "Shift  ·  Yakınlaştır ve atık yığınını yelpaze gibi aç (istediğin taşı seç)\n" +
                "E  ·  Sehpa / Radyo (Çay, Sigara, Paket, Çakmak, Tespih, 3D Radyo)\n" +
                "B  ·  Çay iç / Sigara çek (15 sn) / Tespih çek        |        Q  ·  Sigarayı küllükte söndür / fırlat        |        R  ·  Çay tazele\n" +
                "Y  ·  Radyo Paneli        |        M  ·  Kanal Değiştir        |        N / →  ·  +1 dk İleri Sar        |        - / +  ·  Radyo Sesi\n" +
                "T  ·  Kahvehane sözleri çarkı        |        C  ·  Kamerayı ortala        |        Tab  ·  Puan tablosu",
                0, 14, 15, 606, Cream, 274);
            controlsText.alignment = TextAnchor.MiddleLeft;
            controlsText.lineSpacing = 1.28f;
            controlsText.resizeTextForBestFit = true;
            controlsText.resizeTextMinSize = 11;
            controlsText.resizeTextMaxSize = 15;
            Action(menuCard, "Devam Et", -204, Lock, -196, 178, Pine);
            Action(menuCard, "Radyo (Y)", -204, () => { Lock(); if (app.View?.me == 0) app.SetRadioOpen(true); else app.Toast("Radyo 1. oyuncunun sağ arkasında; şarkıyı o değiştirir."); }, 0, 178, "7A4B26");
            Action(menuCard, "Masadan Ayrıl", -204, () => app.Leave(), 196, 178, "703522");
            pauseCard = menuCard.gameObject;

            scores = Box(page, 0, 0, 620, 454, "211710F9");
            scores.GetComponent<Image>().raycastTarget = true;
            scoreboard = Label(scores, "", 0, 26, 21, 600, Cream, 356);
            next = Action(scores, "Yeni El", -170, () => app.link.Send(Intent.NewHand));
            scores.gameObject.SetActive(false);

            // Speech bubbles (1 per seat, projected above character heads).
            for (int i = 0; i < 4; i++)
            {
                var b = Box(page, 0, 0, 224, 52, "FFF5E1F0");
                Box(b, 0, 24, 224, 4, Pine);
                bubbleTexts[i] = Label(b, "", 0, -2, 16, 212, Ink, 44);
                bubbleTexts[i].resizeTextForBestFit = true;
                bubbleTexts[i].resizeTextMinSize = 12;
                bubbleTexts[i].resizeTextMaxSize = 17;
                b.gameObject.SetActive(false);
                bubbles[i] = b;
                bubbleUntil[i] = 0;
            }

            // Radial Kahvehane Quick-Phrase Wheel (T key).
            var wheel = Rect(page, 0, 0, 560, 420);
            Box(wheel, 0, 0, 176, 48, "241912E8");
            Label(wheel, "SÖZLER (T / 1-6)", 0, 0, 15, 170, Gold, 40);
            for (int i = 0; i < Emotes.Lines.Length; i++)
            {
                float ang = (90f - i * (360f / Emotes.Lines.Length)) * Mathf.Deg2Rad;
                float bx = Mathf.Cos(ang) * 195f;
                float by = Mathf.Sin(ang) * 135f;
                int idx = i;
                Action(wheel, $"{i + 1} · {Emotes.Lines[i]}", by, () => app.SendEmote(idx), bx, 186, "2B1D15F2");
            }
            wheel.gameObject.SetActive(false);
            emoteWheel = wheel;

            BuildRadioPanel();
            Lock();
        }

        void BuildRadioPanel()
        {
            var radio = app.board?.Radio;
            var chs = radio != null ? radio.Channels : Array.Empty<Radio.Channel>();
            int totalEntries = chs.Count + 1; // +1 for Kapalı
            int cols = 2;
            int rows = Mathf.Max(1, (totalEntries + cols - 1) / cols);
            float cardH = Mathf.Clamp(320f + rows * 54f, 380f, 600f);

            var panel = Box(page, 0, 0, 520, cardH, "271A14F7");
            panel.GetComponent<Image>().raycastTarget = true;
            Box(panel, 0, cardH * .5f - 3f, 520, 6, Gold);
            Label(panel, "KAHVEHANE RADYOSU", 0, cardH * .5f - 34f, 24, 480, Gold, 36);

            // Retro amber backlit dial display.
            var dial = Box(panel, 0, cardH * .5f - 82f, 456, 48, "422914FF");
            Box(dial, 0, 23, 456, 2, Gold);
            Box(dial, 0, -23, 456, 2, Gold);
            radioTitle = Label(dial, "Kapalı", 0, 0, 20, 440, "FFD275", 42);

            // Previous / +1 min Fast-Forward / Next channel controls.
            float navY = cardH * .5f - 138f;
            Action(panel, "◀ Önceki", navY, () => { app.board?.Radio?.PrevChannel(); SyncRadioNet(); RefreshRadioPanel(); }, -154, 144, "5A3824");
            Action(panel, "+1 dk >>", navY, () =>
            {
                if (app.board?.Radio != null && app.board.Radio.SeekForward(60f))
                {
                    SyncRadioNet(seek: true);
                    RefreshRadioPanel();
                }
                else
                {
                    app.Toast("Önce bir kanal aç!");
                }
            }, 0, 144, "8C5A24");
            Action(panel, "Sonraki ▶", navY, () => { app.board?.Radio?.NextChannel(); SyncRadioNet(); RefreshRadioPanel(); }, 154, 144, "5A3824");

            // Dynamic channel buttons from Downloads & Radio/ folder (0 = Kapalı, 1..N = channels).
            var btns = new System.Collections.Generic.List<Button>();
            float listTop = navY - 56f;
            for (int i = 0; i < totalEntries; i++)
            {
                int idx = i - 1; // -1 = Kapalı, 0..N-1 = channels
                int r = i / cols, c = i % cols;
                float bx = (c == 0 ? -116f : 116f);
                float by = listTop - r * 54f;
                string label = idx < 0 ? "Kapalı" : $"{chs[idx].Name}";
                var b = Action(panel, label, by, () => { app.board?.Radio?.SelectChannel(idx); SyncRadioNet(); RefreshRadioPanel(); }, bx, 220, "472E20");
                b.GetComponentInChildren<Text>().resizeTextForBestFit = true;
                b.GetComponentInChildren<Text>().resizeTextMinSize = 12;
                b.GetComponentInChildren<Text>().resizeTextMaxSize = 18;
                btns.Add(b);
            }
            radioChannelBtns = btns.ToArray();

            if (chs.Count == 0)
                Label(panel, "İndirilenler klasöründe .mp3/.wav bulunamadı", 0, listTop - 54f, 14, 460, Cream, 32);

            // Volume controls + Close button at bottom.
            float volY = -cardH * .5f + 96f;
            Action(panel, "Ses −", volY, () => { app.board?.Radio?.ChangeVolume(-.1f); SyncRadioNet(); RefreshRadioPanel(); }, -154, 128, "5A3824");
            radioVolLabel = Label(Box(panel, 0, volY, 160, 44, "1A110CFF"), "Ses: %45", 0, 0, 18, 152, Gold, 40);
            Action(panel, "Ses +", volY, () => { app.board?.Radio?.ChangeVolume(.1f); SyncRadioNet(); RefreshRadioPanel(); }, 154, 128, "5A3824");

            Action(panel, "Kapat (Y)", -cardH * .5f + 38f, () => app.SetRadioOpen(false), 0, 220, Pine);

            panel.gameObject.SetActive(false);
            radioPanel = panel;
            RefreshRadioPanel();
        }

        void SyncRadioNet(bool seek = false)
        {
            var r = app.board?.Radio;
            if (r != null && app.link) app.link.Send(Intent.Radio, r.ChannelIndex, sub: seek ? 1 : -1, x: r.Volume, z: r.PlaybackTime);
        }

        void RefreshRadioPanel()
        {
            var radio = app.board?.Radio;
            if (radio == null || !radioTitle) return;
            radioTitle.text = radio.ChannelIndex < 0
                ? "KAPALI  ·  Kanal seç veya M'ye bas"
                : $"{radio.CurrentFreq}  ·  {radio.CurrentName}  ({radio.CurrentTimeText})";
            if (radioVolLabel) radioVolLabel.text = $"Ses: %{Mathf.RoundToInt(radio.Volume * 100)}";
            for (int i = 0; i < radioChannelBtns.Length; i++)
            {
                bool active = (i - 1) == radio.ChannelIndex;
                radioChannelBtns[i].GetComponent<Image>().color = ColorOf(active ? Pine : "472E20");
            }
        }

        public void ShowBubble(int seat, int phraseIndex)
        {
            if ((uint)seat >= 4 || (uint)phraseIndex >= Emotes.Lines.Length || bubbles[seat] == null) return;
            string who = app.View != null && (uint)seat < app.View.chairs.Length ? app.View.chairs[seat].name : "";
            bubbleTexts[seat].text = $"{who}: \"{Emotes.Lines[phraseIndex]}\"";
            bubbleUntil[seat] = Time.time + 3.8f;
            bubbles[seat].gameObject.SetActive(true);
        }

        Texture2D crosshair;
        Texture2D Crosshair()
        {
            if (crosshair) return crosshair;
            crosshair = new Texture2D(32, 32, TextureFormat.RGBA32, true);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
                crosshair.SetPixel(x, y, d < 9 ? Color.white : d < 14 ? ColorOf("21150CCD") : Color.clear);
            }
            crosshair.Apply(true, true);
            return crosshair;
        }

        static string FaceName(Face f) => new[] { "Kırmızı", "Sarı", "Mavi", "Siyah" }[(int)f.Color] + " " + f.Number;

        public void Hud(Snapshot v)
        {
            int heldSlot = v.chairs[v.me].heldSlot;
            string key = v.indicator + "/" + heldSlot + "/" + string.Join(",", v.rack);
            if (key != rackKey)
            {
                rackKey = key;
                points = Scoring.RackMeldPoints(v.rack, v.Wild, out rackPairs, heldSlot);
            }
            string modeTag = v.mode == RuleMode.Free ? "Serbest" : "Klasik";
            top.text = $"Sıra: {v.chairs[v.turn].name}   •   Deste: {v.count}   •   {modeTag}\n" +
                $"Gösterge: {FaceName(new Tile(v.indicator).Printed.Value)}    •    Okey: {FaceName(v.Wild)}";
            int selMask = v.chairs[v.me].selected;
            var selTiles = new System.Collections.Generic.List<Tile>();
            for (int j = 0; j < 30; j++)
                if ((selMask & (1 << j)) != 0 && v.rack[j] >= 0) selTiles.Add(new Tile(v.rack[j]));
            int selPts = selTiles.Count >= 3 ? (Meld.Validate(selTiles, v.Wild)?.Points ?? 0) : 0;
            if (handScoreLabel)
                handScoreLabel.text = $"El Puanı: {points} / 101" +
                    (rackPairs > 0 ? $"    •    Çift: {rackPairs}/5" : "") +
                    (selTiles.Count > 0 ? $"    •    Seçili: {selPts}" : "");
            if (pauseModeLabel)
                pauseModeLabel.text = v.mode == RuleMode.Free
                    ? "Serbest Mod  •  İstediğin zaman aç, çek, at veya Shift ile atıktan seç"
                    : "Klasik Mod  •  101 kuralları ve cezalar bilgisayar tarafından denetlenir";
            UpdateHint(v);
            bool end = v.phase == Phase.HandEnd;
            scoreboard.text = (end ? (v.winner < 0 ? "Deste bitti" : v.chairs[v.winner].name + " bitirdi") +
                (v.finalized ? "   /   Kesin" : "   /   Geçici") : "PUAN TABLOSU") + "\n\n" +
                string.Join("\n\n", v.chairs.Select(c => $"{c.name}{(c.bot ? " (bot)" : "")}     " +
                (end ? $"El {c.score}" : $"Ceza {c.penalty}") + $"     Toplam {c.total}" + (c.confirmed ? "    Onayladı" : ""))) +
                (end ? v.finalized ? "\n\nYeni el 10 saniye içinde" : "\n\nOnaylamak için K" : "");
            next.gameObject.SetActive(app.Host && v.finalized);
        }

        void UpdateHint(Snapshot v)
        {
            if (hint == null || hintBox == null || v == null) return;
            var myChair = v.chairs[v.me];
            var radio = app.board?.Radio;
            string text = null;
            if (app.ActiveRadioKnob == Spot.RadioVolume && radio != null)
                text = $"Radyo SES Ayarlanıyor: %{Mathf.RoundToInt(radio.Volume * 100)} (Fareyi sağa/sola kaydır)";
            else if (app.ActiveRadioKnob == Spot.RadioTune && radio != null)
                text = $"Radyo KANAL Aranıyor: {radio.CurrentName} ({radio.CurrentFreq})";
            else if (app.HoveredRadioKnob == Spot.RadioVolume && radio != null)
                text = $"SES Düğmesi (%{Mathf.RoundToInt(radio.Volume * 100)}) • Sol tık basılı tut + fareyi sağa/sola çevir";
            else if (app.HoveredRadioKnob == Spot.RadioTune && radio != null)
                text = $"KANAL Düğmesi ({radio.CurrentName}) • Sol tık basılı tut + fareyi sağa/sola çevir";
            else if (app.HoveredRadioKnob == Spot.RadioSkip && radio != null)
                text = $"+1 DK İleri Sar ({radio.CurrentTimeText}) • Sol tık ile 1 dakika ileri sar (N / →)";
            else if (app.FlipProgress > .02f)
                text = $"Taş ters çevriliyor… %{Mathf.RoundToInt(app.FlipProgress * 100)}";
            else if (app.MovingMeld)
                text = "Per Taşınıyor: Masada bırakmak istediğin yere tıkla (R: 90° Çevir • Space: İptal)";
            else if (app.TopDown)
                text = "Kuş Görünümü: Taş koy (Tık) • 90° Çevir (R) • Per taşı (Sağ Tık) • Çık (Space)";
            else if (myChair.prop == PropState.CigaretteUnlit)
                text = "Sigarayı yakmak için sehpadaki çakmağa bakıp E'ye bas";
            else if (myChair.prop == PropState.CigaretteLighting)
                text = "Sigara yakılıyor…";
            else if (myChair.prop == PropState.TeaClink)
                text = "Kaşık tıngırdatılıyor… Taze çay geliyor!";
            bool show = !string.IsNullOrEmpty(text) && !resume.activeSelf;
            hintBox.SetActive(show);
            if (show) hint.text = text;
        }

        void UpdateBubbles(Snapshot v)
        {
            if (app.board == null || page == null) return;
            var canvasRect = (RectTransform)page;
            for (int i = 0; i < 4; i++)
            {
                var b = bubbles[i];
                if (!b) continue;
                if (Time.time >= bubbleUntil[i])
                {
                    if (b.gameObject.activeSelf) b.gameObject.SetActive(false);
                    continue;
                }
                if (i == v.me)
                {
                    b.gameObject.SetActive(true);
                    b.anchoredPosition = new Vector2(0, 215);
                    continue;
                }
                var vp = Camera.WorldToViewportPoint(app.board.HeadWorld(i));
                bool visible = vp.z > .1f && vp.x >= .02f && vp.x <= .98f && vp.y >= .05f && vp.y <= .98f;
                b.gameObject.SetActive(visible);
                if (!visible) continue;
                var size = canvasRect.rect.size;
                b.anchoredPosition = new Vector2((vp.x - .5f) * size.x, (vp.y - .5f) * size.y + 24f);
            }
        }

        void Lock()
        {
            if (Application.isBatchMode || app.View?.phase == Phase.HandEnd || Keyboard.current?.tabKey.isPressed == true) return;
            EventSystem.current?.SetSelectedGameObject(null);
            resume.SetActive(false);
            dot.SetActive(!app.CursorFree);
            Cursor.lockState = app.CursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = app.CursorFree;
            lockedAt = Time.frameCount;
        }

        public bool Tick(Snapshot v)
        {
            bool showScores = v.phase == Phase.HandEnd || Keyboard.current?.tabKey.isPressed == true;
            scores.gameObject.SetActive(showScores);
            if (pauseCard) pauseCard.SetActive(!showScores);
            if (emoteWheel) emoteWheel.gameObject.SetActive(!resume.activeSelf && !showScores && app.EmoteOpen);
            if (radioPanel)
            {
                bool showRadio = !resume.activeSelf && !showScores && app.RadioOpen;
                if (radioPanel.gameObject.activeSelf != showRadio)
                {
                    radioPanel.gameObject.SetActive(showRadio);
                    if (showRadio) RefreshRadioPanel();
                }
                else if (showRadio && app.board?.Radio != null && radioTitle)
                {
                    var r = app.board.Radio;
                    if (r.ChannelIndex >= 0)
                        radioTitle.text = $"{r.CurrentFreq}  ·  {r.CurrentName}  ({r.CurrentTimeText})";
                }
            }
            bool freeCursor = app.CursorFree;
            if (dot) dot.SetActive(!resume.activeSelf && !freeCursor);
            UpdateHint(v);
            UpdateBubbles(v);
            bool escPressed = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            if (escPressed && app.RadioOpen)
            {
                app.SetRadioOpen(false);
                return false;
            }
            if (resume.activeSelf && escPressed && !showScores)
            {
                Lock();
                return false;
            }
            bool lostLock = !freeCursor && Cursor.lockState != CursorLockMode.Locked;
            if (!resume.activeSelf && (showScores || escPressed || !Application.isFocused || lostLock))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                dot.SetActive(false);
                if (emoteWheel) emoteWheel.gameObject.SetActive(false);
                if (radioPanel) radioPanel.gameObject.SetActive(false);
                resume.SetActive(true);
                app.board.ClearHover();
            }
            // Never pass the click that closed the overlay through to the table.
            return !resume.activeSelf && Time.frameCount > lockedAt;
        }

        public void Toast(string message)
        {
            if (app.View != null && app.View.playing && app.View.mode == RuleMode.Free)
            {
                toast.transform.parent.gameObject.SetActive(false);
                return;
            }
            toast.text = message;
            toast.transform.parent.gameObject.SetActive(true);
            hide = Time.time + 4;
            app.StartCoroutine(Hide());
        }

        System.Collections.IEnumerator Hide()
        {
            yield return new WaitUntil(() => Time.time >= hide);
            toast.transform.parent.gameObject.SetActive(false);
        }
    }
}
