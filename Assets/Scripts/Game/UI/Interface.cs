using System;
using System.Collections.Generic;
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
using Okey.Game.Updating;

namespace Okey.Game
{
    public sealed class Interface
    {
        readonly Bootstrap app;
        readonly Settings prefs;
        readonly Transform canvas;
        readonly Font font;
        readonly Text toast;
        readonly MenuCameraDrift cameraDrift;
        Transform page, card, scores, preview, emoteWheel, radioPanel;
        GameObject resume, pauseCard, inGameSettingsCard, exitConfirmPopup, hintBox, dot;
        Button menuUpdateBtn;
        Text menuUpdateText;
        MenuNotebook notebook;
        int optionsTab;
        bool announcedAutoUpdate;
        RectTransform friendNotice;
        float friendNoticeUntil;
        // Oyun içi sıra süresi göstergesi, sohbet ve Pişti kutlama bandı
        RectTransform turnTimerBox, turnTimerFill, chatPanel, pistiBanner;
        Text turnTimerLabel, chatLogText, pistiBannerTitle, pistiBannerSub;
        InputField chatInput;
        CanvasGroup chatLogGroup, pistiBannerGroup;
        readonly List<string> chatMessages = new(8);
        float chatVisibleUntil, pistiBannerUntil, pistiBannerStart;
        int lastTickSecond = -1;
        public bool ChatOpen { get; private set; }
        readonly RectTransform[] bubbles = new RectTransform[4];
        readonly Text[] bubbleTexts = new Text[4];
        readonly float[] bubbleUntil = new float[4];
        readonly System.Collections.Generic.List<Transform> previewTiles = new(64);
        int lockedAt;
        Text top, handScoreLabel, pauseModeLabel, radioTitle, scoreboard, hint, pauseControls;
        Slider radioVolSlider;
        float nextRadioSliderSync;
        int builtRadioChannelCount = -1;
        bool wasFocused = true;
        RectTransform cemalBubble;
        Text cemalBubbleText;
        float cemalBubbleUntil;
        RectTransform cemalReplies;
        Transform yazBoz;
        Text yazBozTitle, yazBozSub, yazBozRowLabels, yazBozSummaryLabels, yazBozFooter;
        readonly Text[] yazBozNameCols = new Text[4];
        readonly Text[] yazBozScoreCols = new Text[4];
        readonly Text[] yazBozSummaryCols = new Text[4];
        Button[] radioChannelBtns = Array.Empty<Button>();
        Button next, yazBozNext, sortRunsBtn, sortPairsBtn, autoOpenBtn;
        RectTransform helpers;
        float hide;
        string rackKey;
        int points, rackPairs;

        const string Cream = "FFF2DC", MutedCream = "D7C3A5", Gold = "F5C478", SoftGold = "C89F62";
        // Oyun içi HUD paleti: koyu cam, ince açık kenar, kırık beyaz yazı ve yumuşak altın vurgu.
        const string HudGlass = "0A0E0CC4", HudGlassSoft = "0A0E0CA6", HudRim = "FFFFFF1C", HudText = "EEE9E0",
            HudMuted = "B5AEA2", HudAccent = "E9C47E";
        const string Ink = "221710", CardBg = "1D130EF6", InsetBg = "140D09EB";
        const string NotebookInk = "1E2E4A", NotebookMuted = "4D463E", NotebookRed = "9E241C";
        const string Pine = "196B56", Teal = "1F505E", Amber = "633D22", Walnut = "3D271C", Crimson = "542621";
        static string[] AvatarNames => Avatars.Names;

        public Camera Camera { get; }

        public Interface(Bootstrap bootstrap, bool deferMenu = false)
        {
            app = bootstrap;
            prefs = app.settings;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Camera = new GameObject("Göz", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            Camera.nearClipPlane = .018f;
            Camera.farClipPlane = 40;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = ColorOf(Ink);
            cameraDrift = Camera.gameObject.AddComponent<MenuCameraDrift>();
            prefs.ApplyGraphics(Camera);
            new GameObject("Girdi", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var display = new GameObject("Arayüz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = display.transform;
            display.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = display.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.matchWidthOrHeight = .65f;
            var notice = Surface(canvas, 0, 200, 540, 38, "0E1311F2", radius: 19, rimHex: "E9C47E55", shadow: true, gradient: .03f);
            toast = Label(notice, "", 0, 0, 14, 510, "F4EFE6", 34);
            toast.resizeTextForBestFit = true;
            toast.resizeTextMinSize = 10;
            toast.resizeTextMaxSize = 14;
            notice.gameObject.SetActive(false);
            if (!deferMenu) Menu();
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

        static RectTransform Surface(Transform p, float x, float y, float w, float h, string color,
            int radius = 12, string rimHex = "F5C4782E", bool shadow = false, float gradient = 0.16f)
        {
            var r = Rect(p, x, y, w, h);
            if (shadow)
            {
                var sh = Rect(r, 0, -6, w + 34, h + 34);
                var shImg = sh.gameObject.AddComponent<Image>();
                shImg.sprite = MenuVisuals.SoftShadow();
                shImg.type = Image.Type.Sliced;
                shImg.color = new Color(0f, 0f, 0f, 0.56f);
                shImg.raycastTarget = false;
            }

            var fill = r.gameObject.AddComponent<Image>();
            fill.sprite = MenuVisuals.RoundedFill(radius, gradient);
            fill.type = Image.Type.Sliced;
            fill.color = ColorOf(color);
            fill.raycastTarget = false;

            if (!string.IsNullOrEmpty(rimHex))
            {
                var rimRect = Rect(r, 0, 0, 0, 0);
                rimRect.anchorMin = Vector2.zero;
                rimRect.anchorMax = Vector2.one;
                var rim = rimRect.gameObject.AddComponent<Image>();
                rim.sprite = MenuVisuals.RoundedRim(radius, 1.6f);
                rim.type = Image.Type.Sliced;
                rim.color = ColorOf(rimHex);
                rim.raycastTarget = false;
                rimRect.gameObject.name = "Rim";
            }
            return r;
        }

        Text Label(Transform p, string title, float x, float y, int size, float width = 420,
            string color = Cream, float height = 50, FontStyle style = FontStyle.Normal)
        {
            var t = Rect(p, x, y, width, height).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = title;
            t.color = ColorOf(color);
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        Button Action(Transform parent, string title, float y, Action click, float x = 0,
            float w = 420, string bg = Pine, float h = 46, string accentHex = Gold, int fontSize = 19)
        {
            var r = Surface(parent, x, y, w, h, bg, radius: 10, rimHex: "FFE2B02B", shadow: false, gradient: 0.18f);
            var fill = r.GetComponent<Image>();
            fill.raycastTarget = true;

            var rimTf = r.Find("Rim");
            var rimImg = rimTf ? rimTf.GetComponent<Image>() : null;

            Image accentImg = null;
            if (!string.IsNullOrEmpty(accentHex))
            {
                var acc = Rect(r, -w * 0.5f + 8f, 0, 4f, h * 0.44f);
                accentImg = acc.gameObject.AddComponent<Image>();
                accentImg.sprite = MenuVisuals.RoundedFill(2, 0f);
                accentImg.type = Image.Type.Sliced;
                accentImg.color = ColorOf(accentHex);
                accentImg.raycastTarget = false;
            }

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var lbl = Label(r, title, 0, 0, fontSize, w < 80 ? w - 4 : w - 28, Cream, h - 4, FontStyle.Bold);
            var shadow = lbl.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.42f);
            shadow.effectDistance = new Vector2(0f, -1f);

            var motion = r.gameObject.AddComponent<ModernButtonMotion>();
            motion.Configure(b, fill, rimImg, accentImg, null, ColorOf(bg),
                ColorOf("FFE2B02B"), ColorOf(string.IsNullOrEmpty(accentHex) ? Gold : accentHex),
                h * 0.42f, h * 0.68f);
            return b;
        }

        Button HeroAction(Transform parent, string title, string subtitle, float y, Action click,
            string bg, string accentHex = Gold, string badgeText = null, float h = 64, float w = 428)
        {
            var r = Surface(parent, 0, y, w, h, bg, radius: 12, rimHex: "FFE3B338", shadow: true, gradient: 0.20f);
            var fill = r.GetComponent<Image>();
            fill.raycastTarget = true;

            var rimTf = r.Find("Rim");
            var rimImg = rimTf ? rimTf.GetComponent<Image>() : null;

            var acc = Rect(r, -w * 0.5f + 10f, 0, 5f, h * 0.48f);
            var accentImg = acc.gameObject.AddComponent<Image>();
            accentImg.sprite = MenuVisuals.RoundedFill(2, 0f);
            accentImg.type = Image.Type.Sliced;
            accentImg.color = ColorOf(accentHex);
            accentImg.raycastTarget = false;

            var titleText = Label(r, title, -8, 10, 21, w - 84, Cream, 28, FontStyle.Bold);
            titleText.alignment = TextAnchor.MiddleLeft;
            var titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.48f);
            titleShadow.effectDistance = new Vector2(0f, -1f);

            var subText = Label(r, subtitle, -8, -13, 13, w - 84, MutedCream, 20);
            subText.alignment = TextAnchor.MiddleLeft;

            RectTransform chevronRect = null;
            if (!string.IsNullOrEmpty(badgeText))
            {
                var pill = Surface(r, w * 0.5f - 46f, 0, 66f, 24f, "140D09AA", radius: 8, rimHex: "F5C47844", gradient: 0f);
                Label(pill, badgeText, 0, 0, 12, 60f, Gold, 22, FontStyle.Bold);
                chevronRect = pill;
            }
            else
            {
                var chev = Label(r, "›", w * 0.5f - 24f, 1, 28, 28f, Gold, 36, FontStyle.Bold);
                chevronRect = chev.rectTransform;
            }

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var motion = r.gameObject.AddComponent<ModernButtonMotion>();
            motion.Configure(b, fill, rimImg, accentImg, chevronRect, ColorOf(bg),
                ColorOf("FFE3B338"), ColorOf(accentHex), h * 0.46f, h * 0.72f);
            return b;
        }

        static void SetButtonTint(Button b, string hex)
        {
            if (!b) return;
            var c = ColorOf(hex);
            var motion = b.GetComponent<ModernButtonMotion>();
            if (motion) motion.SetBaseColor(c);
            else
            {
                var img = b.GetComponent<Image>();
                if (img) img.color = c;
            }
        }

        static void SetButtonStyle(Button b, string bgHex, string accentHex)
        {
            if (!b) return;
            var bg = ColorOf(bgHex);
            var acc = ColorOf(accentHex);
            var motion = b.GetComponent<ModernButtonMotion>();
            if (motion) motion.SetBaseColor(bg, accentOverride: acc);
            else
            {
                var img = b.GetComponent<Image>();
                if (img) img.color = bg;
            }
        }

        static string FormatMoney(int amount) =>
            "$" + amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

        Slider CreateSlider(Transform parent, string title, float x, float y, float w, float h,
            float min, float max, float initial, bool wholeNumbers, Func<float, string> formatValue,
            Action<float> onChanged, string fillHex = Pine, string bgHex = "241710EB")
        {
            var row = Surface(parent, x, y, w, h, bgHex, radius: 10, rimHex: "FFE2B02B", shadow: false, gradient: 0.12f);

            var titleLbl = Label(row, title, 0, h * 0.22f, 14, w - 28f, MutedCream, 20, FontStyle.Bold);
            titleLbl.alignment = TextAnchor.MiddleLeft;

            var valueLbl = Label(row, "", 0, h * 0.22f, 15, w - 28f, Gold, 20, FontStyle.Bold);
            valueLbl.alignment = TextAnchor.MiddleRight;

            var sliderRoot = Rect(row, 0, -h * 0.21f, w - 28f, 18f);
            var hitImg = sliderRoot.gameObject.AddComponent<Image>();
            hitImg.color = Color.clear;
            hitImg.raycastTarget = true;

            var track = Surface(sliderRoot, 0, 0, 0, 10f, "120B07F2", radius: 5, rimHex: "F5C47826", gradient: 0f);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, 10f);

            var fillArea = Rect(sliderRoot, 0, 0, 0, 10f);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-4f, 8f);

            var fill = Surface(fillArea, 0, 0, 0, 0, fillHex, radius: 4, rimHex: null, gradient: 0.22f);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.sizeDelta = Vector2.zero;

            var handleArea = Rect(sliderRoot, 0, 0, 0, 18f);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.sizeDelta = new Vector2(-18f, 18f);

            var handle = Surface(handleArea, 0, 0, 18f, 0f, Gold, radius: 9, rimHex: "FFF6E0AA", shadow: false, gradient: 0.24f);
            handle.sizeDelta = new Vector2(18f, 0f);
            var handleImg = handle.GetComponent<Image>();
            handleImg.raycastTarget = true;

            var slider = sliderRoot.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = wholeNumbers;
            slider.minValue = min;
            slider.maxValue = max;
            float clamped = Mathf.Clamp(initial, min, max);
            if (wholeNumbers) clamped = Mathf.Round(clamped);
            slider.SetValueWithoutNotify(clamped);
            valueLbl.text = formatValue(slider.value);

            slider.onValueChanged.AddListener(v =>
            {
                valueLbl.text = formatValue(v);
                onChanged?.Invoke(v);
            });
            return slider;
        }

        void AddMiniTileEmblem(Transform parent, float x, float y, float angle, string numText, string inkHex)
        {
            var tile = Surface(parent, x, y, 28, 38, "ECE2CE", radius: 5, rimHex: "B69E7BAA", shadow: true, gradient: 0.14f);
            tile.localRotation = Quaternion.Euler(0f, 0f, angle);
            Label(tile, numText, 0, 6, 13, 24, inkHex, 18, FontStyle.Bold);
            var pip = Surface(tile, 0, -9, 6, 6, inkHex, radius: 3, rimHex: null, gradient: 0f);
            pip.GetComponent<Image>().raycastTarget = false;
        }

        Button TablePlaqueAction(Transform parent, string icon, string title, string subtitle, float y, Action click,
            string bgHex, string accentHex = Gold, string badgeText = null, float h = 62, float w = 448)
        {
            var r = Surface(parent, 0, y, w, h, bgHex, radius: 13, rimHex: "E8B96A5C", shadow: true, gradient: 0.22f);
            var fill = r.GetComponent<Image>();
            fill.raycastTarget = true;

            var rimTf = r.Find("Rim");
            var rimImg = rimTf ? rimTf.GetComponent<Image>() : null;

            var acc = Rect(r, -w * 0.5f + 9f, 0, 4f, h * 0.50f);
            var accentImg = acc.gameObject.AddComponent<Image>();
            accentImg.sprite = MenuVisuals.RoundedFill(2, 0f);
            accentImg.type = Image.Type.Sliced;
            accentImg.color = ColorOf(accentHex);
            accentImg.raycastTarget = false;

            var medal = Surface(r, -w * 0.5f + 36f, 0, 34f, 34f, "110B07C8", radius: 9, rimHex: "F5C47840", gradient: 0.12f);
            Label(medal, icon, 0, 0, 16, 30f, accentHex, 30f, FontStyle.Bold);

            var titleText = Label(r, title, 16f, 9f, 20, w - 128f, Cream, 26, FontStyle.Bold);
            titleText.alignment = TextAnchor.MiddleLeft;
            var titleOutline = titleText.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.05f, 0.03f, 0.01f, 0.65f);
            titleOutline.effectDistance = new Vector2(1f, -1f);

            var subText = Label(r, subtitle, 16f, -12f, 12, w - 128f, MutedCream, 18);
            subText.alignment = TextAnchor.MiddleLeft;

            RectTransform chevronRect;
            if (!string.IsNullOrEmpty(badgeText))
            {
                var pill = Surface(r, w * 0.5f - 46f, 0, 68f, 24f, "120B07D8", radius: 8, rimHex: "F5C47855", gradient: 0f);
                Label(pill, badgeText, 0, 0, 12, 62f, Gold, 22, FontStyle.Bold);
                chevronRect = pill;
            }
            else
            {
                var chev = Label(r, "▸", w * 0.5f - 24f, 0, 20, 26f, accentHex, 32, FontStyle.Bold);
                chevronRect = chev.rectTransform;
            }

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var motion = r.gameObject.AddComponent<ModernButtonMotion>();
            motion.Configure(b, fill, rimImg, accentImg, chevronRect, ColorOf(bgHex),
                ColorOf("E8B96A5C"), ColorOf(accentHex), h * 0.48f, h * 0.74f);
            return b;
        }

        InputField Field(string value, int y, int width = 364, int x = 0, int charLimit = 18,
            int height = 44, bool password = false, string placeholderText = "")
        {
            var r = Surface(card, x, y, width, height, "F6E7CE", radius: 9, rimHex: "C5965688", gradient: 0.06f);
            r.GetComponent<Image>().raycastTarget = true;
            var field = r.gameObject.AddComponent<InputField>();
            field.targetGraphic = r.GetComponent<Image>();
            field.textComponent = Label(r, "", 0, 0, 19, width - 20, Ink, height - 4, FontStyle.Bold);
            if (!string.IsNullOrEmpty(placeholderText))
            {
                var ph = Label(r, placeholderText, 0, 0, 14, width - 20, "7A6652", height - 4, FontStyle.Italic);
                field.placeholder = ph;
            }
            field.characterLimit = charLimit;
            if (password) field.contentType = InputField.ContentType.Password;
            field.text = value ?? string.Empty;
            return field;
        }

        void Clear()
        {
            ChatOpen = false;
            menuUpdateBtn = null;
            menuUpdateText = null;
            exitConfirmPopup = null;
            inGameSettingsCard = null;
            if (notebook) { UnityEngine.Object.Destroy(notebook.gameObject); notebook = null; }
            if (page) { page.gameObject.SetActive(false); UnityEngine.Object.Destroy(page.gameObject); }
            page = Rect(canvas, 0, 0, 1280, 720);
            var screen = (RectTransform)page;
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.sizeDelta = Vector2.zero;
            if (friendNotice) friendNotice.SetAsLastSibling();
            toast.transform.parent.SetAsLastSibling();
        }

        string PlayerBalanceText =>
            $"Kasa: {FormatMoney((int)Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? StakeLedger.DefaultStartingWallet))}";

        void NotebookPanel(string title, string subtitle, Action onBack)
        {
            EnsureMenuPreview();
            app.MenuMusic?.SetMenuActive(true);
            Clear();
            notebook = MenuNotebook.CreatePage(preview, Camera, title, PlayerBalanceText, onBack);
            card = notebook.ContentRoot;
            RefreshNotebookFooter();
            if (!string.IsNullOrEmpty(subtitle))
                Label(card, subtitle, 0, 188, 13, 448, NotebookMuted, 22, FontStyle.Bold);
        }

        void Panel(string title, string subtitle = "K A H V E H A N E")
        {
            Clear();
            card = Surface(page, 0, 0, 504, 660, "14100DEA", radius: 22, rimHex: "EBC27848", shadow: true, gradient: 0.10f);
            card.gameObject.AddComponent<MenuPageEntrance>().Play(0.30f, 14f);

            // Top warm gold accent pill
            var topAccent = Surface(card, 0, 316, 136, 4, Gold, radius: 2, rimHex: null, gradient: 0f);
            topAccent.GetComponent<Image>().raycastTarget = false;

            Label(card, subtitle, 0, 282, 13, 440, Gold, 24, FontStyle.Bold);
            var titleLbl = Label(card, title, 0, 232, 38, 448, Cream, 50, FontStyle.Bold);
            var titleShadow = titleLbl.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.52f);
            titleShadow.effectDistance = new Vector2(0f, -2f);

            // Subtle ornamental divider line with center diamond
            Box(card, -112, 168, 176, 1.2f, "E8B96A44");
            Box(card, 112, 168, 176, 1.2f, "E8B96A44");
            Label(card, "◆", 0, 168, 12, 28, Gold, 20);
        }

        string CurrentVersionTag =>
            app.Updater != null ? app.Updater.CurrentVersion.ToTagString() : "v" + Application.version;

        void EnsureMenuPreview()
        {
            if (!preview)
            {
                preview = Shapes.Root(null, "Kahvehane");
                Room.Build(preview, prefs.rules.Map);

                // Hide the hanging center lamp shade so the top-down bird's-eye camera has a 100% clear view of the felt,
                // while keeping the overhead spotlight Light active to illuminate the green table dramatically.
                var lamp = preview.Find("Sarkıt");
                if (lamp)
                {
                    foreach (var r in lamp.GetComponentsInChildren<Renderer>(true))
                        r.enabled = false;
                }

                // Dress the green Okey table with natural scattered Okey tiles and subtle atmospheric motion.
                DecorateMenuTable(preview);
            }
            if (cameraDrift) cameraDrift.Active = true;
            else
            {
                Camera.transform.SetPositionAndRotation(new Vector3(0f, 2.74f, 0f), Quaternion.Euler(90f, 0f, 0f));
                Camera.fieldOfView = 56f;
            }
        }

        void RebuildMenuPreview()
        {
            if (preview)
            {
                preview.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(preview.gameObject);
                preview = null;
            }
            EnsureMenuPreview();
        }

        void DecorateMenuTable(Transform root)
        {
            Tiles.ReleaseList(previewTiles);
            var existing = root.Find("MenuMasaSusu");
            if (existing) UnityEngine.Object.Destroy(existing.gameObject);
            var decor = Shapes.Root(root, "MenuMasaSusu");

            // Natural coffeehouse table composition around the outer green baize:
            // small tidy run on the left, matching trio on the right, scattered ivory tiles, and gentle breathing motion.
            const float tileW = .084f;
            float y = .761f + tileW * Tiles.ThicknessRatio * .5f;
            (float x, float z, float yaw, int id)[] scattered =
            {
                // Sol kenar: küçük kırmızı 7-8-9 serisi + birkaç serbest taş
                (-1.02f,  0.54f, -12f,  12), // Kırmızı 7
                (-0.93f,  0.52f, -11f,  14), // Kırmızı 8
                (-0.84f,  0.50f, -13f,  16), // Kırmızı 9
                (-1.04f, -0.08f,  36f,  -1), // Ters fildişi taş
                (-0.91f, -0.52f, -26f,  76), // Mavi 13
                (-0.76f, -0.66f,  11f, 104), // Sahte Okey
                // Sağ kenar: küçük 13'lü per + serbest taşlar
                ( 0.85f,  0.58f,  16f,  24), // Kırmızı 13
                ( 0.94f,  0.55f,  18f,  50), // Sarı 13
                ( 1.03f,  0.52f,  14f, 102), // Siyah 13
                ( 1.04f,  0.14f, -34f,  -1), // Ters fildişi taş
                ( 0.88f, -0.36f, -15f,  62), // Mavi 6
                ( 0.99f, -0.60f,  24f,  98), // Siyah 11
            };

            for (int i = 0; i < scattered.Length; i++)
            {
                var s = scattered[i];
                var t = Tiles.Make(decor, new Vector3(s.x, y, s.z), s.id, tileW, flat: true);
                t.localRotation = Quaternion.Euler(90f, s.yaw, 0f);
                previewTiles.Add(t);
            }

            // Köşede zarif ince belli çay bardağı ve pirinç tabak silüeti (kahvehane sıcaklığı)
            var cup = Shapes.Root(decor, "MenuCay", new Vector3(-0.98f, 0.761f, 0.90f));
            Shapes.Disc(cup, new Vector3(0, 0.004f, 0), 0.115f, 0.008f, 0xd8d0c4);
            Shapes.Disc(cup, new Vector3(0, 0.044f, 0), 0.056f, 0.080f, 0x8e2c10);
            Shapes.Disc(cup, new Vector3(0, 0.084f, 0), 0.062f, 0.006f, 0xe8ddc8);

            var lampLight = root.Find("Sarkıt/Işık")?.GetComponent<Light>();
            var atmos = decor.gameObject.AddComponent<MenuTableAtmosphere>();
            atmos.Init(lampLight, previewTiles.ToArray());
        }

        public void OnAutoUpdateChecked(UpdateCheckResult result)
        {
            RefreshMenuUpdateBanner();
            if (result != null && result.Status == UpdateCheckStatus.UpdateAvailable && result.LatestRelease != null && !announcedAutoUpdate)
            {
                announcedAutoUpdate = true;
                Toast($"★ Yeni sürüm mevcut: {result.LatestRelease.Version.ToTagString()} — Menüden tek tıkla güncelleyebilirsin.");
            }
        }

        void RefreshMenuUpdateBanner()
        {
            RefreshNotebookFooter();
            if (!menuUpdateBtn || !menuUpdateText) return;
            var res = app.LastUpdateCheck;
            if (app.AutoUpdateChecking && res == null)
            {
                menuUpdateText.text = $"⟳  Güncellemeler kontrol ediliyor…   ({CurrentVersionTag})";
                SetButtonStyle(menuUpdateBtn, "122920D4", SoftGold);
                return;
            }
            if (res == null)
            {
                menuUpdateText.text = $"★  Güncellemeleri Kontrol Et   ·   {CurrentVersionTag}";
                SetButtonStyle(menuUpdateBtn, "1E1712DA", Gold);
                return;
            }
            switch (res.Status)
            {
                case UpdateCheckStatus.UpdateAvailable:
                    string tag = res.LatestRelease != null ? res.LatestRelease.Version.ToTagString() : "Yeni";
                    menuUpdateText.text = $"★  Yeni Sürüm Var: {tag}   —   İndirmek için tıkla";
                    SetButtonStyle(menuUpdateBtn, "165E44F0", "FFD166");
                    var pulse = menuUpdateBtn.GetComponent<MenuPulseGlow>() ?? menuUpdateBtn.gameObject.AddComponent<MenuPulseGlow>();
                    var rimImg = menuUpdateBtn.transform.Find("Rim")?.GetComponent<Image>();
                    if (rimImg) pulse.Configure(rimImg, 0.35f, 0.95f, 1.9f);
                    break;
                case UpdateCheckStatus.UpToDate:
                    menuUpdateText.text = $"✓  Oyun Güncel ({CurrentVersionTag})   ·   Sürüm Notları";
                    SetButtonStyle(menuUpdateBtn, "103326CC", "7CE6B8");
                    break;
                case UpdateCheckStatus.AuthRequired:
                    menuUpdateText.text = $"ⓘ  Güncelleme için GitHub girişi gerekli   ·   {CurrentVersionTag}";
                    SetButtonStyle(menuUpdateBtn, "3B2814D8", "F5C478");
                    break;
                default:
                    menuUpdateText.text = $"ⓘ  Güncelleme kontrol edilemedi — Tekrar dene ({CurrentVersionTag})";
                    SetButtonStyle(menuUpdateBtn, "2A1A14D8", SoftGold);
                    break;
            }
        }

        public void ShowFriendNotice(FriendView friend)
        {
            if (Application.isBatchMode) return;
            if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }
            bool hasCode = !string.IsNullOrEmpty(friend.code);
            float w = hasCode ? 344f : 284f;
            var box = Surface(canvas, 0, 0, w, 58, "0C1814EB", radius: 14, rimHex: "7CE6B866", shadow: true, gradient: 0.08f);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 1f);
            box.anchoredPosition = new Vector2(-18f, -18f);
            box.gameObject.AddComponent<MenuPageEntrance>().Play(0.28f, -12f);

            Label(box, "●", -w * 0.5f + 18f, 0, 14, 18, "5BE38A", 24);
            var title = Label(box, friend.name, hasCode ? -34f : 8f, 10f, 14, w - (hasCode ? 124f : 44f), Cream, 22, FontStyle.Bold);
            title.alignment = TextAnchor.MiddleLeft;
            string detail = hasCode ? $"Online masada ({friend.code})" : (string.IsNullOrEmpty(friend.status) ? "Çevrimiçi oldu" : friend.status);
            var sub = Label(box, detail, hasCode ? -34f : 8f, -10f, 12, w - (hasCode ? 124f : 44f), "9BE3B0", 18);
            sub.alignment = TextAnchor.MiddleLeft;

            if (hasCode && app.View == null)
            {
                string joinCode = friend.code;
                Action(box, "Katıl", 0, () =>
                {
                    if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }
                    app.ConnectOnline(false, joinCode);
                }, x: w * 0.5f - 46f, w: 68f, bg: Pine, h: 32f, accentHex: null, fontSize: 13);
            }

            friendNotice = box;
            friendNoticeUntil = Time.unscaledTime + 6.5f;
            app.StartCoroutine(HideFriendNotice());
        }

        System.Collections.IEnumerator HideFriendNotice()
        {
            var target = friendNotice;
            yield return new WaitUntil(() => Time.unscaledTime >= friendNoticeUntil || !target);
            if (target && target == friendNotice)
            {
                target.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(target.gameObject);
                friendNotice = null;
            }
        }

        public void Menu()
        {
            CloseShowcase();
            app.Friends?.BeginIfIdle(prefs.name);
            EnsureMenuPreview();
            app.MenuMusic?.SetMenuActive(true);
            Clear();

            // Ana menü masanın ortasındaki yaz-boz defteridir (MenuNotebook).
            int requests = Math.Max(DebugFriendBadge, app.Friends != null ? app.Friends.Incoming().Count : 0);
            var entries = new List<MenuNotebook.Entry>
            {
                new() { Text = "Yerel ağ", Act = LanMenu },
                new() { Text = "Online", Act = OnlineMenu },
                new() { Text = "Arkadaşlar", Badge = requests, Act = FriendsPage },
                new() { Text = "Karakterim", Act = CharacterPage },
                new() { Text = "Profilim", Act = ProfilePage },
            };
            notebook = MenuNotebook.Create(preview, Camera, prefs.name, ProfilePage, entries, PlayerBalanceText);
            RefreshNotebookFooter();

            // Sağ alt köşede belirgin, okunaklı simgeler: çıkış (+ onay penceresi), ayarlar, müzik.
            BuildExitConfirmPopover();
            CornerIcon("✕", 0, () => "Çıkış", ToggleExitConfirm, "4A1D19F0", "FF9E94AA");
            CornerIcon("⚙", 1, () => "Ayarlar", () => Options(0), "241A13F0", "F5C478AA");
            Text music = null;
            music = CornerIcon("♪", 2, () => prefs.menuMusic ? "Müzik açık" : "Müzik kapalı", () =>
            {
                prefs.menuMusic = !prefs.menuMusic;
                prefs.Apply(true);
                app.MenuMusic?.SetEnabled(prefs.menuMusic);
                music.color = ColorOf(prefs.menuMusic ? Cream : "8A7B6A");
            }, "182821F0", "7CE6B8AA");
            music.color = ColorOf(prefs.menuMusic ? Cream : "8A7B6A");
        }

        void BuildExitConfirmPopover()
        {
            var pop = Surface(page, 0, 0, 224, 102, "16100DF5", radius: 14, rimHex: "F5C47899", shadow: true, gradient: 0.10f);
            pop.anchorMin = pop.anchorMax = new Vector2(1f, 0f);
            pop.pivot = new Vector2(1f, 0f);
            pop.anchoredPosition = new Vector2(-22f, 96f);
            pop.GetComponent<Image>().raycastTarget = true;
            Label(pop, "Emin misiniz?", 0, 24, 16, 200, Cream, 26, FontStyle.Bold);
            Action(pop, "Evet", -22, () => Application.Quit(), x: -52, w: 92, bg: Crimson, h: 34, accentHex: "FF9E94", fontSize: 14);
            Action(pop, "Hayır", -22, () => { if (exitConfirmPopup) exitConfirmPopup.SetActive(false); }, x: 52, w: 92, bg: Walnut, h: 34, accentHex: SoftGold, fontSize: 14);
            pop.gameObject.SetActive(false);
            exitConfirmPopup = pop.gameObject;
        }

        void ToggleExitConfirm()
        {
            if (exitConfirmPopup) exitConfirmPopup.SetActive(!exitConfirmPopup.activeSelf);
        }

        void RefreshNotebookFooter()
        {
            if (!notebook) return;
            var res = app.LastUpdateCheck;
            string tag = CurrentVersionTag;
            if (res != null && res.Status == UpdateCheckStatus.UpdateAvailable)
                notebook.SetFooter($"Yeni sürüm var: {(res.LatestRelease != null ? res.LatestRelease.Version.ToTagString() : "")}  →", true, UpdateScreen);
            else if (app.AutoUpdateChecking && res == null)
                notebook.SetFooter($"{tag} · bakılıyor…", false, UpdateScreen);
            else if (res != null && res.Status == UpdateCheckStatus.UpToDate)
                notebook.SetFooter($"{tag} · güncel", false, UpdateScreen);
            else
                notebook.SetFooter(tag, false, UpdateScreen);
        }

        // Sağ alt köşedeki belirgin, yüksek kontrastlı yuvarlak düğmeler; üzerine gelince parlaklık + etiket belirir.
        Text CornerIcon(string glyph, int slot, Func<string> tip, Action click, string bgHex = "1C140FF0", string rimHex = "F5C478AA")
        {
            float rx = -46f - slot * 66f, ry = 46f;
            var r = Surface(page, 0, 0, 54, 54, bgHex, radius: 27, rimHex: rimHex, shadow: true, gradient: 0.16f);
            r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(rx, ry);
            var img = r.GetComponent<Image>();
            img.raycastTarget = true;
            var rimImg = r.Find("Rim")?.GetComponent<Image>();
            var icon = Label(r, glyph, 0, 1, 25, 54, Cream, 54, FontStyle.Bold);
            var shadow = icon.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -1.5f);
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;

            var motion = r.gameObject.AddComponent<ModernButtonMotion>();
            motion.Configure(button, img, rimImg, null, null, ColorOf(bgHex), ColorOf(rimHex), ColorOf(Gold), 0f, 0f);

            var tipPill = Surface(page, 0, 0, 118, 28, "120D0AF2", radius: 10, rimHex: "F5C47866", shadow: true, gradient: 0.06f);
            tipPill.anchorMin = tipPill.anchorMax = new Vector2(1f, 0f);
            tipPill.pivot = new Vector2(0.5f, 0.5f);
            tipPill.anchoredPosition = new Vector2(rx, ry + 48f);
            var tipLabel = Label(tipPill, "", 0, 0, 13, 110, Cream, 24, FontStyle.Bold);
            tipPill.gameObject.SetActive(false);

            button.onClick.AddListener(() => { click(); if (tipLabel) tipLabel.text = tip(); });
            var trigger = r.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (!tipPill) return;
                if (slot == 0 && exitConfirmPopup && exitConfirmPopup.activeSelf) return;
                tipLabel.text = tip();
                tipPill.gameObject.SetActive(true);
            });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { if (tipPill) tipPill.gameObject.SetActive(false); });
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
            return icon;
        }

        /// <summary>Geliştirici görüntü testi: arkadaşlık isteği rozetini zorla gösterir.</summary>
        internal static int DebugFriendBadge;

        /// <summary>Geliştirici görüntü testi: defterde bir satırı seçili gösterir.</summary>
        internal void DebugMenuHover(int index)
        {
            if (notebook) notebook.SetHover(index);
        }

        void ProfilePage()
        {
            NotebookPanel("Profilim", "KAHVEHANE İSTATİSTİKLERİ", Menu);
            var s = app.Stats?.Data ?? new PlayerStatsData();
            string avatar = AvatarNames[Mathf.Clamp(prefs.avatar, 0, AvatarNames.Length - 1)];

            var headPill = Surface(card, 0, 126, 432, 46, "0E2B20EC", radius: 12, rimHex: "7CE6B866", gradient: 0.08f);
            Label(headPill, $"{prefs.name}   •   {avatar}", 0, 9, 17, 410, Cream, 24, FontStyle.Bold);
            Label(headPill, $"Toplam {app.Stats?.TotalMatches ?? 0} maç  ·  {app.Stats?.TotalWins ?? 0} galibiyet  ·  Başarı %{app.Stats?.WinRatePercent ?? 0}",
                0, -11, 12, 410, "9BE3B0", 18);

            void StatCard(float x, float y, float w, string title, string value, string accent)
            {
                var box = Surface(card, x, y, w, 64, "191410EB", radius: 12, rimHex: "E8C07844", gradient: 0.10f);
                Label(box, title, 0, 16, 12, w - 16, MutedCream, 18, FontStyle.Bold);
                Label(box, value, 0, -10, 20, w - 16, accent, 28, FontStyle.Bold);
            }

            StatCard(-110, 56, 208, "OKEY 101 MAÇ / GALİBİYET", $"{s.okeyMatches}  /  {s.okeyWins}", Gold);
            StatCard( 110, 56, 208, "OKEY EL / EN İYİ AÇILIŞ", $"{s.okeyHands}  /  {s.bestOpenPoints}", "7CE6B8");
            StatCard(-110, -20, 208, "PİŞTİ MAÇ / GALİBİYET", $"{s.pistiMatches}  /  {s.pistiWins}", "F59A9A");
            StatCard( 110, -20, 208, "PİŞTİ / VALE PİŞTİSİ", $"{s.pistiCount}  /  {s.jackPistiCount}", "FFD166");

            string netStr = s.netEarnings == 0 ? "$0"
                : s.netEarnings > 0 ? $"+${s.netEarnings:N0}" : $"-${-s.netEarnings:N0}";
            string netCol = s.netEarnings > 0 ? "6EF2B5" : s.netEarnings < 0 ? "FF8B80" : Cream;
            StatCard(0, -96, 428, "TOPLAM BAHİS NET KÂR / ZARAR", netStr, netCol);

            bool armedReset = false;
            Button resetBtn = null;
            resetBtn = Action(card, "İstatistikleri Sıfırla", -172, () =>
            {
                if (!armedReset)
                {
                    armedReset = true;
                    resetBtn.GetComponentInChildren<Text>().text = "Emin misin? Tekrar tıkla";
                    SetButtonStyle(resetBtn, Crimson, "FF8B80");
                    return;
                }
                app.Stats?.Reset();
                Toast("İstatistiklerin sıfırlandı.");
                ProfilePage();
            }, x: 0, w: 428, bg: "2A1A15EB", h: 40, accentHex: SoftGold, fontSize: 15);

            Action(card, "← Geri", -236, Menu, w: 428, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 18);
        }

        // Arkadaşlar: kendi kodun, kodla ekleme, gelen/giden istekler, çevrimiçi durumu ve son görülme.
        void FriendsPage()
        {
            NotebookPanel("Arkadaşlar", "KODLA ARKADAŞ EKLE", Menu);
            var hub = app.Friends;
            if (hub != null && hub.Status != FriendsHub.State.Starting && hub.Status != FriendsHub.State.Ready) hub.Begin(prefs.name);

            Label(card, "Senin kodun", -150, 134, 14, 120, NotebookMuted, 26, FontStyle.Bold);
            var myCode = Label(card, "", 10, 134, 18, 220, NotebookRed, 28, FontStyle.Bold);
            Action(card, "Kopyala", 134, () =>
            {
                if (string.IsNullOrEmpty(hub?.MyCode)) return;
                GUIUtility.systemCopyBuffer = hub.MyCode;
                Toast("Kodun kopyalandı. Arkadaşına gönder.");
            }, x: 176, w: 96, bg: Walnut, h: 32, accentHex: SoftGold, fontSize: 13);

            var input = Field("", 90, 290, -66, charLimit: 60, height: 40, placeholderText: "Arkadaşının kodu (Ad#1234)");
            Action(card, "İstek Gönder", 90, async () =>
            {
                if (hub == null) return;
                string error = await hub.Add(input.text);
                if (error != null) { Toast(error); return; }
                input.text = "";
                Toast("Arkadaşlık isteği gönderildi.");
            }, x: 160, w: 128, bg: Pine, h: 40, accentHex: Gold, fontSize: 14);

            var info = Label(card, "", 0, 54, 13, 440, NotebookInk, 22, FontStyle.Bold);
            Transform list = null;
            int pageIndex = 0;
            Button prev = null, next = null;
            const int perPage = 6;

            void Render()
            {
                if (!card) return;
                myCode.text = hub?.MyCode ?? (hub?.Status == FriendsHub.State.Failed ? "—" : "alınıyor...");
                if (list) { list.gameObject.SetActive(false); UnityEngine.Object.Destroy(list.gameObject); }
                list = Rect(card, 0, -84, 440, 250);
                if (hub == null || hub.Status != FriendsHub.State.Ready)
                {
                    info.text = hub?.Status == FriendsHub.State.Failed ? hub.Error : "Arkadaş servisine bağlanılıyor...";
                    prev.gameObject.SetActive(false);
                    next.gameObject.SetActive(false);
                    return;
                }
                var rows = new List<(FriendView v, int kind)>();
                rows.AddRange(hub.Incoming().Select(v => (v, 0)));
                var friends = hub.Friends();
                rows.AddRange(friends.Select(v => (v, 1)));
                rows.AddRange(hub.Outgoing().Select(v => (v, 2)));
                info.text = rows.Count == 0 ? "Henüz arkadaşın yok. Kodunu paylaş ya da arkadaşının kodunu yaz."
                    : $"Arkadaş: {friends.Count}   •   Çevrimiçi: {friends.Count(f => f.online)}";
                int pages = Mathf.Max(1, (rows.Count + perPage - 1) / perPage);
                pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
                prev.gameObject.SetActive(pages > 1);
                next.gameObject.SetActive(pages > 1);
                var shown = rows.Skip(pageIndex * perPage).Take(perPage).ToList();
                for (int i = 0; i < shown.Count; i++)
                    FriendRow(list, 104 - i * 41, shown[i].v, shown[i].kind, hub);
            }

            prev = Action(card, "<", -196, () => { pageIndex--; Render(); }, x: -196, w: 36, bg: Walnut, h: 30, accentHex: null, fontSize: 15);
            next = Action(card, ">", -196, () => { pageIndex++; Render(); }, x: 196, w: 36, bg: Walnut, h: 30, accentHex: null, fontSize: 15);
            Action(card, "← Geri", -240, Menu, x: -70, w: 290, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 17);
            Action(card, "Yenile", -240, async () =>
            {
                if (hub == null) return;
                if (hub.Status != FriendsHub.State.Ready) { hub.Begin(prefs.name); return; }
                string error = await hub.Refresh();
                if (error != null) Toast(error);
            }, x: 150, w: 128, bg: Teal, h: 44, accentHex: Gold, fontSize: 16);

            Render();
            var updater = card.gameObject.AddComponent<FriendsPageUpdater>();
            updater.Init(hub, Render);
        }

        void FriendRow(Transform parent, float y, FriendView v, int kind, FriendsHub hub)
        {
            var row = Surface(parent, 0, y, 430, 36, kind == 0 ? "3A2A10C8" : "0D241BC8", radius: 8, rimHex: "E8B96A30", gradient: .06f);
            string dotColor = kind == 0 ? "FFD166" : kind == 2 ? "93775C" : v.online ? "5BE38A" : "7A6A5A";
            Label(row, "●", -198, 0, 14, 20, dotColor, 30);
            var name = Label(row, v.name, -70, 7, 14, 240, Cream, 20, FontStyle.Bold);
            name.alignment = TextAnchor.MiddleLeft;
            string sub = kind == 0 ? "sana arkadaşlık isteği gönderdi" : kind == 2 ? "istek gönderildi, bekleniyor"
                : v.online ? "çevrimiçi • " + v.status + (string.IsNullOrEmpty(v.code) ? "" : " • " + v.code) : v.lastSeen;
            var status = Label(row, sub, -70, -8, 11, 240, v.online ? "9BE3B0" : MutedCream, 18);
            status.alignment = TextAnchor.MiddleLeft;

            async void Do(Func<System.Threading.Tasks.Task<string>> action, string done)
            {
                string error = await action();
                Toast(error ?? done);
            }
            if (kind == 0)
            {
                Action(row, "Kabul", 0, () => Do(() => hub.Accept(v.id), "Artık arkadaşsınız."), x: 116, w: 72, bg: Pine, h: 26, accentHex: null, fontSize: 12);
                Action(row, "Reddet", 0, () => Do(() => hub.Decline(v.id), "İstek reddedildi."), x: 180, w: 56, bg: "3D1814EB", h: 26, accentHex: null, fontSize: 11);
            }
            else if (kind == 2)
                Action(row, "İptal", 0, () => Do(() => hub.Cancel(v.id), "İstek geri çekildi."), x: 180, w: 56, bg: Walnut, h: 26, accentHex: null, fontSize: 12);
            else
            {
                if (v.online && !string.IsNullOrEmpty(v.code))
                    Action(row, "Katıl", 0, () => app.ConnectOnline(false, v.code), x: 116, w: 72, bg: Teal, h: 26, accentHex: null, fontSize: 12);
                Button remove = null;
                bool armed = false;
                remove = Action(row, "Sil", 0, () =>
                {
                    if (!armed) { armed = true; remove.GetComponentInChildren<Text>().text = "Emin?"; return; }
                    Do(() => hub.Remove(v.id), "Arkadaşlıktan çıkarıldı.");
                }, x: 180, w: 56, bg: "3D1814EB", h: 26, accentHex: null, fontSize: 11);
            }
        }

        // Masa kurarken önce oyun seçilir: Okey 101 ya da Pişti.
        void GameChoice(bool online)
        {
            Action back = () => { if (online) OnlineMenu(); else LanMenu(); };
            NotebookPanel("Hangi Oyun?", online ? "ONLINE MASA" : "YEREL AĞ MASASI", back);
            Label(card, "Masada ne oynanacağını seç; kuralları sonraki ekranda belirlersin.", 0, 136, 14, 440, NotebookInk, 24, FontStyle.Bold);
            TablePlaqueAction(card, "◆", "Okey 101", "Klasik veya serbest 101, tekli ya da eşli, bahisli", 64,
                () => { prefs.rules.Game = RoomRules.Okey; Connection(true, online); }, bgHex: "103D2DF2", accentHex: Gold, h: 62, w: 428);
            TablePlaqueAction(card, "♠", "Pişti", "2 kişi karşılıklı ya da 4 kişi eşli; 51, 101 veya 151 sayıya", -12,
                () => { prefs.rules.Game = RoomRules.Pisti; Connection(true, online); }, bgHex: "3A1418F2", accentHex: "F59A9A", h: 62, w: 428);
            Action(card, "← Geri", -236, back, w: 428, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 18);
        }

        // Yerel ağ: masa kurma ve IP ile katılma tek menüde.
        void LanMenu()
        {
            NotebookPanel("Yerel Ağ (LAN)", "AYNI AĞDA OYNA", Menu);
            Label(card, "Aynı Wi-Fi veya kablolu ağdaki arkadaşlarınla oyna.", 0, 136, 14, 440, NotebookInk, 24, FontStyle.Bold);
            TablePlaqueAction(card, "◆", "Masa Kur", "Kuralları, haritayı ve bahsi belirleyip masayı aç", 64,
                () => GameChoice(false), bgHex: "103D2DF2", accentHex: Gold, h: 62, w: 428);
            TablePlaqueAction(card, "◈", "Masaya Katıl", "Kuran arkadaşının IP adresini yazarak otur", -12,
                () => Connection(false), bgHex: "162C33F2", accentHex: "9ADAE0", h: 62, w: 428);
            Label(card, "IP adresini masayı kuran kişinin bekleme odasında görebilirsin.", 0, -84, 12, 428, NotebookMuted, 20, FontStyle.Bold);
            Action(card, "← Geri", -236, Menu, w: 428, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 18);
        }

        public void OnlineMenu()
        {
            NotebookPanel("Online Masa", "MASA KODU • UNITY RELAY", Menu);
            Label(card, "İnternet üzerinden port açmadan, VPN olmadan arkadaşlarınla oyna.", 0, 136, 14, 440, NotebookInk, 24, FontStyle.Bold);
            Label(card, "Oyuncu adı", -142, 92, 16, 144, NotebookInk, 28, FontStyle.Bold);
            var name = Field(prefs.name, 92, 272, 78, height: 42);

            bool SaveName()
            {
                string n = name.text.Trim();
                if (n.Length == 0 || n.Any(c => c == '<' || c == '>' || char.IsControl(c)) ||
                    n.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase))
                { Toast("Geçerli bir ad yazın."); return false; }
                prefs.name = n;
                prefs.Apply(true);
                return true;
            }

            Action(card, "◆  Masa Kur (Oyunu Seç)", 34, () => { if (SaveName()) GameChoice(true); },
                w: 428, bg: Pine, h: 50, accentHex: Gold, fontSize: 19);

            Box(card, -118, -12, 186, 1.5f, "6A564088");
            Box(card, 118, -12, 186, 1.5f, "6A564088");
            Label(card, "veya", 0, -12, 13, 60, NotebookRed, 20, FontStyle.Bold);

            Label(card, "Masa Kodu", 0, -44, 15, 428, NotebookInk, 22, FontStyle.Bold);
            var code = Field("", -86, 428, 0, charLimit: 12, height: 50, placeholderText: "Örn. K7M2P9");
            code.textComponent.fontSize = 26;
            code.onValueChanged.AddListener(t =>
            {
                string n = RelayConnector.NormalizeCode(t);
                if (n != t) code.SetTextWithoutNotify(n);
            });
            Action(card, "❂  Masaya Katıl", -150, () => { if (SaveName()) app.ConnectOnline(false, code.text); },
                w: 428, bg: Teal, h: 50, accentHex: "9ADAE0", fontSize: 19);
            Action(card, "← Geri", -236, Menu, w: 428, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 18);
        }

        void Connection(bool host, bool online = false)
        {
            bool pistiHost = host && prefs.rules.Game == RoomRules.Pisti;
            Action back = () => { if (host) GameChoice(online); else if (online) OnlineMenu(); else LanMenu(); };
            NotebookPanel(online ? (pistiHost ? "Online Pişti" : "Online Kur") : host ? (pistiHost ? "Pişti Kur" : "Oyun Kur") : "Oyuna Bağlan", null, back);
            if (online)
                Label(card, "Masa kodu kurulumdan sonra bekleme odasında görünür.", 0, 128, 15, 428, NotebookInk, 26, FontStyle.Bold);
            else
                Label(card, host ? "UDP Port" : "Sunucu IPv4 adresi      /      Port", host ? -112 : 0, 128, 17, host ? 190 : 428, NotebookInk, 28, FontStyle.Bold);
            var ip = host ? null : Field(prefs.address, 74, 272, -78, height: 46);
            var port = online ? null : Field(prefs.port.ToString(), host ? 128 : 74, host ? 208 : 140, host ? 110 : 144, height: 42);
            if (port) port.contentType = InputField.ContentType.IntegerNumber;
            if (host)
            {
                var rules = prefs.rules;
                rules.Rounds = Mathf.Clamp(rules.Rounds, 1, RoomRules.MaxRounds);
                Button partner = null;
                void RefreshPartner()
                {
                    if (partner) partner.gameObject.SetActive(rules.Teams && rules.Doubling);
                }

                Button StyledToggle(float x, float y, float w, Func<string> title, Func<bool> active,
                    string onBg, string onAccent, string offBg, string offAccent, Action change)
                {
                    bool initOn = active();
                    var button = Action(card, title(), y, change, x, w, initOn ? onBg : offBg, 40,
                        accentHex: initOn ? onAccent : offAccent, fontSize: 15);
                    button.onClick.AddListener(() =>
                    {
                        bool on = active();
                        button.GetComponentInChildren<Text>().text = title();
                        SetButtonStyle(button, on ? onBg : offBg, on ? onAccent : offAccent);
                        RefreshPartner();
                    });
                    return button;
                }

                if (pistiHost)
                {
                    StyledToggle(-110, 76, 208,
                        () => rules.PistiFour ? "◆ 4 Kişi (Eşli)" : "○ 2 Kişi (Karşılıklı)",
                        () => rules.PistiFour,
                        "1C6A73", "7CEAF5", "463227", SoftGold,
                        () => rules.PistiFour = !rules.PistiFour);
                    StyledToggle(110, 76, 208,
                        () => $"Hedef: {rules.PistiTarget} Sayı",
                        () => true,
                        "9E6316", "FFD166", "9E6316", "FFD166",
                        () => rules.PistiTarget = rules.PistiTarget == 51 ? 101 : rules.PistiTarget == 101 ? 151 : 51);
                    Label(card, "Pişti 10, Vale piştisi 20 puan  •  As ve Vale 1, Sinek 2'li 2, Karo 10'lu 3\n" +
                        "En çok kartı alan +3  •  Vale yerdeki bütün kartları alır  •  Boş koltuklara bot oturur",
                        0, 20, 12, 440, NotebookMuted, 48, FontStyle.Bold);
                }
                else
                {
                    // Klasik (emerald) vs Serbest (deep slate blue)
                    StyledToggle(-110, 76, 208,
                        () => prefs.mode == RuleMode.Free ? "◈ Serbest Mod" : "◆ Klasik 101",
                        () => prefs.mode == RuleMode.Strict,
                        "196B56", Gold, "225275", "8BE0E8",
                        () => prefs.mode = prefs.mode == RuleMode.Free ? RuleMode.Strict : RuleMode.Free);

                    // Tur Sayısı (1..7) with both decrease (−) and increase (+) buttons
                    var roundsBox = Surface(card, 110, 76, 208, 40, "253344EB", radius: 10, rimHex: "FFE2B02B", gradient: 0.14f);
                    var roundsLbl = Label(roundsBox, "", 0, 0, 15, 122, Cream, 36, FontStyle.Bold);
                    Button decRoundBtn = null, incRoundBtn = null;
                    void RefreshRoundsUi()
                    {
                        roundsLbl.text = $"Tur: {rules.Rounds} / {RoomRules.MaxRounds}";
                        if (decRoundBtn) decRoundBtn.interactable = rules.Rounds > 1;
                        if (incRoundBtn) incRoundBtn.interactable = rules.Rounds < RoomRules.MaxRounds;
                    }
                    decRoundBtn = Action(roundsBox, "−", 0, () =>
                    {
                        rules.Rounds = Mathf.Max(1, rules.Rounds - 1);
                        RefreshRoundsUi();
                    }, x: -82, w: 36, bg: Walnut, h: 32, accentHex: null, fontSize: 19);
                    incRoundBtn = Action(roundsBox, "+", 0, () =>
                    {
                        rules.Rounds = Mathf.Min(RoomRules.MaxRounds, rules.Rounds + 1);
                        RefreshRoundsUi();
                    }, x: 82, w: 36, bg: Pine, h: 32, accentHex: null, fontSize: 19);
                    RefreshRoundsUi();

                    // Eşli vs Tekli
                    StyledToggle(-110, 26, 208,
                        () => rules.Teams ? "◆ Eşli (2v2)" : "○ Tekli",
                        () => rules.Teams,
                        "1C6A73", "7CEAF5", "463227", SoftGold,
                        () => rules.Teams = !rules.Teams);

                    // Yardımlı (Green) vs Yardımsız (Red)
                    StyledToggle(110, 26, 208,
                        () => rules.Assisted ? "✓ Yardımlı" : "✕ Yardımsız",
                        () => rules.Assisted,
                        "1C7C54", "6EF2B5", "8E2A24", "FF8B80",
                        () => rules.Assisted = !rules.Assisted);

                    // Katlamalı (Gold-Amber) vs Katlamasız (Cool Slate)
                    StyledToggle(-110, -24, 208,
                        () => rules.Doubling ? "● Katlamalı" : "○ Katlamasız",
                        () => rules.Doubling,
                        "9E6316", "FFD166", "363D47", "9EA8B8",
                        () => rules.Doubling = !rules.Doubling);

                    // Cezalı (Copper-Red) vs Cezasız (Sage-Green)
                    StyledToggle(110, -24, 208,
                        () => rules.Penalties ? "● Cezalı" : "○ Cezasız",
                        () => rules.Penalties,
                        "873524", "F59A78", "1E6B59", "7CE6C2",
                        () => rules.Penalties = !rules.Penalties);
                }

                // Masa Bahsi (Draggable Slider: $0 .. $10.000 in $500 steps — hem Okey hem Pişti)
                int initStep = Mathf.Clamp(Mathf.RoundToInt(rules.Stake / 500f), 0, 20);
                rules.Stake = initStep * 500;
                CreateSlider(card, "Masa Bahsi (Kişi Başı)", 0, -76, 428, 48,
                    min: 0f, max: 20f, initial: initStep, wholeNumbers: true,
                    formatValue: v =>
                    {
                        int amt = Mathf.RoundToInt(v) * 500;
                        int mult = pistiHost && !rules.PistiFour ? 2 : 4;
                        return amt <= 0 ? "Bahissiz ($0)" : $"{FormatMoney(amt)}  (Pot: {FormatMoney(amt * mult)})";
                    },
                    onChanged: v => rules.Stake = Mathf.RoundToInt(v) * 500,
                    fillHex: "1E6B47", bgHex: "221813EB");

                // Kahvehane (harita) seçimi ve opsiyonel Sıra Süresi (Kapalı / 30 / 45 / 60 sn)
                var mapBtn = Action(card, "", -130, () => { }, -110, 208, Walnut, 38, accentHex: SoftGold, fontSize: 13);
                void MapLabel() => mapBtn.GetComponentInChildren<Text>().text = "⌂ " + RoomRules.MapNames[rules.Map];
                mapBtn.onClick.AddListener(() =>
                {
                    rules.Map = (rules.Map + 1) % RoomRules.MapNames.Length;
                    MapLabel();
                    RebuildMenuPreview();
                    Connection(host, online);
                });
                MapLabel();

                var timerBtn = Action(card, "", -130, () => { }, 110, 208, Walnut, 38, accentHex: SoftGold, fontSize: 13);
                void TimerLabel()
                {
                    timerBtn.GetComponentInChildren<Text>().text = rules.TurnSeconds <= 0
                        ? "⏱ Sıra Süresi: Kapalı" : $"⏱ Sıra Süresi: {rules.TurnSeconds} sn";
                    SetButtonStyle(timerBtn, rules.TurnSeconds > 0 ? "1C5866" : Walnut, rules.TurnSeconds > 0 ? "7CEAF5" : SoftGold);
                }
                timerBtn.onClick.AddListener(() =>
                {
                    var presets = RoomRules.TurnTimerPresets;
                    int idx = Array.IndexOf(presets, rules.TurnSeconds);
                    rules.TurnSeconds = presets[(idx + 1) % presets.Length];
                    TimerLabel();
                });
                TimerLabel();

                if (!pistiHost) partner = StyledToggle(0, -172, 428,
                    () => "Eşe Katlama: " + (rules.PartnerDoubling ? "Açık" : "Kapalı"),
                    () => rules.PartnerDoubling,
                    "25734A", "6EF2B5", "363D47", "9EA8B8",
                    () => rules.PartnerDoubling = !rules.PartnerDoubling);

                RefreshPartner();
            }
            Action(card, online ? "Masayı Kur ve Kodu Al" : host ? "Masayı Kur" : "Masaya Bağlan", host ? -216 : -46, () =>
            {
                if (host) prefs.Apply(true);
                if (online) app.ConnectOnline(true);
                else app.Connect(host, ip ? ip.text : "127.0.0.1", port.text);
            }, w: 428, bg: Pine, h: 46, fontSize: 19);
            Action(card, "← Geri", -268, back, w: 428, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 17);
        }

        void Options(int tab = -1)
        {
            if (tab >= 0) optionsTab = Mathf.Clamp(tab, 0, 2);
            InputField nameField = null;

            bool TrySavePrefs()
            {
                if (nameField)
                {
                    string n = nameField.text.Trim();
                    if (n.Length == 0 || n.Any(c => c == '<' || c == '>' || char.IsControl(c)) ||
                        n.StartsWith("Bot · ", StringComparison.OrdinalIgnoreCase))
                    { Toast("Geçerli bir ad yazın."); return false; }
                    prefs.name = n;
                }
                prefs.Apply(true);
                prefs.ApplyGraphics(Camera);
                return true;
            }

            Action saveAndBack = () => { if (TrySavePrefs()) Menu(); };
            NotebookPanel("Ayarlar", null, saveAndBack);

            // 3 temiz kategori sekmesi: Genel, Ses, Görüntü.
            string[] tabNames = { "Genel", "Ses", "Görüntü" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                int idx = i;
                bool active = optionsTab == idx;
                Action(card, tabNames[i], 144, () =>
                {
                    if (TrySavePrefs()) Options(idx);
                }, x: (i - 1) * 146f, w: 136, bg: active ? Pine : Walnut, h: 36,
                    accentHex: active ? Gold : SoftGold, fontSize: 15);
            }

            if (optionsTab == 0)
            {
                // ---- GENEL ----
                Label(card, "Oyuncu adı", -142, 88, 16, 144, NotebookInk, 28, FontStyle.Bold);
                nameField = Field(prefs.name, 88, 272, 78, height: 40);

                var avatarBtn = Action(card, "Karakter: " + (prefs.avatar + 1) + " · " + AvatarNames[prefs.avatar], 36,
                    () => { prefs.avatar = (prefs.avatar + 1) % Avatars.Count; prefs.Apply(true); },
                    x: 0, w: 428, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 15);
                avatarBtn.onClick.AddListener(() =>
                    avatarBtn.GetComponentInChildren<Text>().text = "Karakter: " + (prefs.avatar + 1) + " · " + AvatarNames[prefs.avatar]);

                CreateSlider(card, "Fare Hassasiyeti", 0, -22, 428, 52,
                    min: 0.05f, max: 0.45f, initial: prefs.sensitivity, wholeNumbers: false,
                    formatValue: v => $"{v:F2}",
                    onChanged: v => prefs.sensitivity = v,
                    fillHex: Teal, bgHex: Walnut);

                var botBtn = Action(card, "Bot Zorluğu: " + new[] { "Kolay", "Normal", "Zor" }[(int)prefs.difficulty], -82,
                    () => { prefs.difficulty = (Difficulty)(((int)prefs.difficulty + 1) % 3); prefs.Apply(true); },
                    x: -110, w: 208, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 14);
                botBtn.onClick.AddListener(() =>
                    botBtn.GetComponentInChildren<Text>().text = "Bot Zorluğu: " + new[] { "Kolay", "Normal", "Zor" }[(int)prefs.difficulty]);

                var modeBtn = Action(card, "Mod: " + (prefs.mode == RuleMode.Strict ? "Klasik 101" : "Serbest"), -82,
                    () => { prefs.mode = prefs.mode == RuleMode.Strict ? RuleMode.Free : RuleMode.Strict; prefs.Apply(true); },
                    x: 110, w: 208, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 14);
                modeBtn.onClick.AddListener(() =>
                    modeBtn.GetComponentInChildren<Text>().text = "Mod: " + (prefs.mode == RuleMode.Strict ? "Klasik 101" : "Serbest"));

                var finishBtn = Action(card, "El Bitişi: " + Settings.FinishMoves[prefs.finishMove], -134,
                    () => { prefs.finishMove = (prefs.finishMove + 1) % 3; prefs.Apply(true); },
                    x: -110, w: 208, bg: Walnut, h: 40, accentHex: SoftGold, fontSize: 14);
                finishBtn.onClick.AddListener(() =>
                    finishBtn.GetComponentInChildren<Text>().text = "El Bitişi: " + Settings.FinishMoves[prefs.finishMove]);

                Action(card, "★  Güncellemeler", -134, () => { if (TrySavePrefs()) UpdateScreen(); },
                    x: 110, w: 208, bg: Amber, h: 40, accentHex: Gold, fontSize: 15);
            }
            else if (optionsTab == 1)
            {
                // ---- SES ----
                CreateSlider(card, "Ana Ses Seviyesi", 0, 86, 428, 48,
                    min: 0f, max: 1f, initial: prefs.volume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.volume = v; prefs.ApplyAudio(); },
                    fillHex: Pine, bgHex: Walnut);

                CreateSlider(card, "Müzik Seviyesi", 0, 30, 428, 48,
                    min: 0f, max: 1f, initial: prefs.musicVolume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.musicVolume = v; prefs.ApplyAudio(); },
                    fillHex: Teal, bgHex: Walnut);

                CreateSlider(card, "Efekt Seviyesi (SFX)", 0, -26, 428, 48,
                    min: 0f, max: 1f, initial: prefs.sfxVolume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.sfxVolume = v; prefs.ApplyAudio(); },
                    fillHex: Amber, bgHex: Walnut);

                Button AudioToggle(float x, float y, float w, Func<string> label, Func<bool> isOn, Action toggle)
                {
                    bool on = isOn();
                    var btn = Action(card, label(), y, () => { toggle(); prefs.Apply(true); },
                        x, w, on ? Pine : "363D47", 40, accentHex: on ? "7CE6B8" : "9EA8B8", fontSize: 14);
                    btn.onClick.AddListener(() =>
                    {
                        bool nowOn = isOn();
                        btn.GetComponentInChildren<Text>().text = label();
                        SetButtonStyle(btn, nowOn ? Pine : "363D47", nowOn ? "7CE6B8" : "9EA8B8");
                    });
                    return btn;
                }

                AudioToggle(-110, -82, 208,
                    () => "Menü Müziği: " + (prefs.menuMusic ? "Açık" : "Kapalı"),
                    () => prefs.menuMusic,
                    () => prefs.menuMusic = !prefs.menuMusic);

                AudioToggle(110, -82, 208,
                    () => "Ortam Sesi: " + (prefs.ambientAudio ? "Açık" : "Kapalı"),
                    () => prefs.ambientAudio,
                    () => prefs.ambientAudio = !prefs.ambientAudio);

                AudioToggle(-110, -134, 208,
                    () => "Rastgele Efektler: " + (prefs.randomAmbientSfx ? "Açık" : "Kapalı"),
                    () => prefs.randomAmbientSfx,
                    () => prefs.randomAmbientSfx = !prefs.randomAmbientSfx);

                Action(card, "♪  Radyo Klasörü", -134, () =>
                {
                    Radio.OpenMusicFolder();
                    app.board?.Radio?.RefreshChannels();
                    Toast("RadioMusic klasörü açıldı (.mp3 / .wav / .ogg ekleyebilirsiniz).");
                }, x: 110, w: 208, bg: Teal, h: 40, accentHex: Gold, fontSize: 14);
            }
            else
            {
                // ---- GÖRÜNTÜ ----
                var resolutions = Settings.AvailableResolutions();
                int resIdx = Array.FindIndex(resolutions, r => r.x == (prefs.resWidth > 0 ? prefs.resWidth : Screen.width) &&
                    r.y == (prefs.resHeight > 0 ? prefs.resHeight : Screen.height));
                if (resIdx < 0) resIdx = resolutions.Length - 1;

                var resBtn = Action(card, $"Çözünürlük: {resolutions[resIdx].x} × {resolutions[resIdx].y}", 86, () =>
                {
                    resIdx = (resIdx + 1) % resolutions.Length;
                    prefs.resWidth = resolutions[resIdx].x;
                    prefs.resHeight = resolutions[resIdx].y;
                    prefs.ApplyDisplay(true);
                    prefs.Apply(true);
                }, x: 0, w: 428, bg: Walnut, h: 42, accentHex: SoftGold, fontSize: 15);
                resBtn.onClick.AddListener(() =>
                    resBtn.GetComponentInChildren<Text>().text = $"Çözünürlük: {resolutions[resIdx].x} × {resolutions[resIdx].y}");

                var fsBtn = Action(card, "Ekran Modu: " + (prefs.fullscreen ? "Tam Ekran" : "Pencereli"), 34, () =>
                {
                    prefs.fullscreen = !prefs.fullscreen;
                    prefs.ApplyDisplay(true);
                    prefs.Apply(true);
                }, x: 0, w: 428, bg: prefs.fullscreen ? Pine : Walnut, h: 42, accentHex: prefs.fullscreen ? Gold : SoftGold, fontSize: 15);
                fsBtn.onClick.AddListener(() =>
                {
                    fsBtn.GetComponentInChildren<Text>().text = "Ekran Modu: " + (prefs.fullscreen ? "Tam Ekran" : "Pencereli");
                    SetButtonStyle(fsBtn, prefs.fullscreen ? Pine : Walnut, prefs.fullscreen ? Gold : SoftGold);
                });

                var quality = Action(card, "", -20, () =>
                {
                    prefs.quality = (prefs.quality + 1) % 3;
                    prefs.ApplyGraphics(Camera);
                    prefs.Apply(true);
                }, -84, 260, Walnut, h: 42, accentHex: SoftGold, fontSize: 15);
                var aa = Action(card, "", -20, () =>
                {
                    prefs.fxaa = !prefs.fxaa;
                    prefs.ApplyGraphics(Camera);
                    prefs.Apply(true);
                }, 136, 156, Walnut, h: 42, accentHex: SoftGold, fontSize: 14);
                void GraphicsLabels()
                {
                    quality.GetComponentInChildren<Text>().text = "Grafik: " + new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality];
                    aa.interactable = prefs.quality > 0;
                    aa.GetComponentInChildren<Text>().text = prefs.quality == 0 ? "AA Kapalı" : prefs.fxaa ? "FXAA" : "MSAA 4x";
                }
                quality.onClick.AddListener(GraphicsLabels);
                aa.onClick.AddListener(GraphicsLabels);
                GraphicsLabels();

                var vsyncBtn = Action(card, "VSync: " + (prefs.vsync ? "Açık" : "Kapalı"), -74, () =>
                {
                    prefs.vsync = !prefs.vsync;
                    prefs.ApplyDisplay(false);
                    prefs.Apply(true);
                }, x: -110, w: 208, bg: prefs.vsync ? Pine : "363D47", h: 42, accentHex: prefs.vsync ? "7CE6B8" : "9EA8B8", fontSize: 15);
                vsyncBtn.onClick.AddListener(() =>
                {
                    vsyncBtn.GetComponentInChildren<Text>().text = "VSync: " + (prefs.vsync ? "Açık" : "Kapalı");
                    SetButtonStyle(vsyncBtn, prefs.vsync ? Pine : "363D47", prefs.vsync ? "7CE6B8" : "9EA8B8");
                });

                var fpsBtn = Action(card, "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString()), -74, () =>
                {
                    int idx = Array.IndexOf(Settings.FpsCaps, prefs.fpsCap);
                    prefs.fpsCap = Settings.FpsCaps[(idx + 1) % Settings.FpsCaps.Length];
                    prefs.ApplyDisplay(false);
                    prefs.Apply(true);
                }, x: 110, w: 208, bg: Walnut, h: 42, accentHex: SoftGold, fontSize: 15);
                fpsBtn.onClick.AddListener(() =>
                    fpsBtn.GetComponentInChildren<Text>().text = "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString()));

                Label(card, "Görüntü değişiklikleri anında uygulanır ve kaydedilir.", 0, -130, 12, 428, NotebookMuted, 22, FontStyle.Bold);
            }

            Action(card, "← Geri", -212, saveAndBack, x: -114, w: 200, bg: Walnut, h: 44, accentHex: SoftGold, fontSize: 17);
            Action(card, "Kaydet ve Dön", -212, saveAndBack, x: 106, w: 216, bg: Pine, h: 44, accentHex: Gold, fontSize: 17);
            Label(card, $"Sürüm {CurrentVersionTag}   •   kutayxcool/okey101-game", 0, -258, 12, 428, NotebookMuted, 20, FontStyle.Bold);
        }

        Showcase showcase;

        public void OpenCharacterPage() => CharacterPage();
        public void OpenLanMenu() => LanMenu();
        public void OpenFriendsPage() => FriendsPage();

        void CloseShowcase()
        {
            if (showcase) showcase.Close();
            showcase = null;
        }

        // Karakterim: karakter ve 7 aksesuar yuvası seçilir; sağda tam boy vitrin önizlemesi.
        void CharacterPage()
        {
            if (cameraDrift) cameraDrift.Active = false;
            Panel("Karakterim", "K A R A K T E R   V E   A K S E S U A R");
            ((RectTransform)card).anchoredPosition = new Vector2(-352, 0);
            Action(card, "← Geri", 282, Menu, x: -176, w: 96, bg: Walnut, h: 32, accentHex: SoftGold, fontSize: 13);
            if (!showcase) showcase = Showcase.Open();
            Camera.transform.SetPositionAndRotation(Showcase.CameraPosition, Showcase.CameraRotation);
            Camera.fieldOfView = 50f;
            int avatar = Avatars.Clamp(prefs.avatar), look = Cosmetics.Sanitize(prefs.look);

            Text Row(float y, string label, Action<int> step)
            {
                Label(card, label, -150, y, 15, 120, MutedCream, 30, FontStyle.Bold);
                var value = Label(card, "", 60, y, 16, 196, Cream, 30, FontStyle.Bold);
                Action(card, "<", y, () => step(-1), x: -52, w: 36, bg: Walnut, h: 32, accentHex: null, fontSize: 15);
                Action(card, ">", y, () => step(1), x: 176, w: 36, bg: Walnut, h: 32, accentHex: null, fontSize: 15);
                return value;
            }

            var labels = new Text[Cosmetics.Count + 1];
            void Refresh()
            {
                labels[0].text = Avatars.Names[avatar];
                for (int i = 0; i < Cosmetics.Count; i++)
                    labels[i + 1].text = Cosmetics.Options[i][Cosmetics.Get(look, (Cosmetics.Slot)i)];
                showcase.Show(avatar, look);
            }
            labels[0] = Row(130, "Karakter", d => { avatar = (avatar + d + Avatars.Count) % Avatars.Count; Refresh(); });
            for (int i = 0; i < Cosmetics.Count; i++)
            {
                var slot = (Cosmetics.Slot)i;
                int count = Cosmetics.Options[i].Length;
                labels[i + 1] = Row(84 - i * 42, Cosmetics.SlotNames[i], d =>
                {
                    look = Cosmetics.Set(look, slot, (Cosmetics.Get(look, slot) + d + count) % count);
                    Refresh();
                });
            }
            Refresh();

            Action(card, "Rastgele", -232, () =>
            {
                avatar = UnityEngine.Random.Range(0, Avatars.Count);
                look = Cosmetics.Random(new System.Random(UnityEngine.Random.Range(0, int.MaxValue)));
                Refresh();
            }, x: -114, w: 200, bg: Amber, h: 46, accentHex: Gold, fontSize: 17);
            Action(card, "Kaydet ve Dön", -232, () =>
            {
                prefs.avatar = avatar;
                prefs.look = look;
                prefs.Apply(true);
                Toast("Karakterin kaydedildi. Bir sonraki masada böyle oturacaksın.");
                Menu();
            }, x: 106, w: 216, bg: Pine, h: 46, accentHex: Gold, fontSize: 18);
            Label(card, "Seçimlerin masadaki herkes tarafından görülür.", 0, -286, 12, 428, "93775C", 20);
        }

        void UpdateScreen()
        {
            var updater = app.Updater;
            NotebookPanel("Güncellemeler", "GITHUB RELEASES", Menu);

            string repoLabel = updater != null ? updater.Repository.ToString() : "kutayxcool/okey101-game";
            var verPill = Surface(card, 0, 126, 428, 36, "2B1C14EB", radius: 9, rimHex: "F5C47828", gradient: 0.08f);
            Label(verPill, $"Mevcut Sürüm: {CurrentVersionTag}   •   {repoLabel}", 0, 0, 14, 410, Gold, 32, FontStyle.Bold);

            var statusBox = Surface(card, 0, 66, 428, 54, Walnut, radius: 10, rimHex: "F5C47838", gradient: 0.14f);
            var statusImg = statusBox.GetComponent<Image>();
            var statusText = Label(statusBox, "GitHub Releases kontrol ediliyor…", 0, 0, 16, 404, Cream, 48, FontStyle.Bold);
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 12;
            statusText.resizeTextMaxSize = 17;

            var notesBox = Surface(card, 0, -30, 428, 112, InsetBg, radius: 10, rimHex: "F5C47822", gradient: 0f);
            var notesText = Label(notesBox, "Sunucudan en güncel sürüm ve paket bilgileri alınıyor…",
                0, 0, 14, 398, MutedCream, 98);
            notesText.alignment = TextAnchor.UpperLeft;
            notesText.resizeTextForBestFit = true;
            notesText.resizeTextMinSize = 11;
            notesText.resizeTextMaxSize = 14;

            // Masked token input (only shown if private repo requires authentication and gh CLI isn't logged in)
            var tokenField = Field("", -114, 428, 0, charLimit: 140, height: 38, password: true,
                placeholderText: "GitHub Token (ghp_... — yalnızca bu bilgisayarda saklanır)");
            tokenField.gameObject.SetActive(false);

            // Download progress bar (only shown while downloading an update package)
            var progressTrack = Surface(card, 0, -114, 428, 30, "140D09F2", radius: 8, rimHex: "F5C47833", gradient: 0f);
            var progressFill = Surface(progressTrack, 0, 0, 0, 26, Pine, radius: 7, rimHex: null, gradient: 0.18f);
            progressFill.anchorMin = new Vector2(0, 0.5f);
            progressFill.anchorMax = new Vector2(0, 0.5f);
            progressFill.pivot = new Vector2(0, 0.5f);
            progressFill.anchoredPosition = new Vector2(2, 0);
            var progressLabel = Label(progressTrack, "", 0, 0, 13, 412, Cream, 26, FontStyle.Bold);
            progressTrack.gameObject.SetActive(false);

            ReleaseInfo activeRelease = null;
            UpdateCheckStatus lastStatus = UpdateCheckStatus.Error;
            Button primaryBtn = null;
            Button githubBtn = null;
            Button backBtn = null;
            Button clearTokenBtn = null;

            void SetPrimaryLabel(string text, string tintHex, bool interactable = true)
            {
                if (!primaryBtn) return;
                primaryBtn.interactable = interactable;
                primaryBtn.GetComponentInChildren<Text>().text = text;
                SetButtonTint(primaryBtn, tintHex);
            }

            void RefreshClearTokenVisibility()
            {
                if (clearTokenBtn)
                    clearTokenBtn.gameObject.SetActive(updater != null && updater.HasSavedManualToken);
            }

            void StartDownload()
            {
                if (updater == null || activeRelease == null) return;
                tokenField.gameObject.SetActive(false);
                progressTrack.gameObject.SetActive(true);
                progressFill.sizeDelta = new Vector2(4f, 26f);
                progressLabel.text = "İndirme başlatılıyor…";
                SetPrimaryLabel("İndiriliyor…", Walnut, interactable: false);
                if (backBtn) backBtn.interactable = false;

                updater.DownloadAndApply(activeRelease,
                    (ratio, progressMsg) =>
                    {
                        if (!statusBox) return;
                        float barWidth = Mathf.Max(6f, 424f * Mathf.Clamp01(ratio));
                        progressFill.sizeDelta = new Vector2(barWidth, 26f);
                        progressLabel.text = progressMsg;
                    },
                    (ok, doneMsg) =>
                    {
                        if (!statusBox) return;
                        if (backBtn) backBtn.interactable = true;
                        statusImg.color = ColorOf(ok ? Pine : Amber);
                        statusText.text = ok ? "Güncelleme Kuruluyor…" : "Bilgi";
                        notesText.text = doneMsg;
                        if (!ok)
                        {
                            progressTrack.gameObject.SetActive(false);
                            SetPrimaryLabel("Tekrar Dene", Pine, interactable: true);
                        }
                    });
            }

            void ApplyResult(UpdateCheckResult result)
            {
                if (!statusBox || result == null) return;
                lastStatus = result.Status;
                activeRelease = result.LatestRelease;
                RefreshClearTokenVisibility();

                switch (result.Status)
                {
                    case UpdateCheckStatus.UpdateAvailable:
                        statusImg.color = ColorOf(Pine);
                        statusText.text = $"★ Yeni Güncelleme Mevcut: {activeRelease.Version.ToTagString()}";
                        string sizeInfo = activeRelease.PrimaryAsset != null
                            ? $"Paket: {activeRelease.PrimaryAsset.Name} ({activeRelease.PrimaryAsset.SizeMegabytes:F1} MB)"
                            : "Paket: GitHub sayfasından indirilebilir";
                        notesText.text = $"{activeRelease.Title}   •   {sizeInfo}\n{activeRelease.Notes}";
                        string cta = updater.CanSelfInstall && activeRelease.PrimaryAsset != null && activeRelease.PrimaryAsset.IsZipArchive
                            ? $"İndir ve Otomatik Güncelle ({activeRelease.Version.ToTagString()})"
                            : $"Sürüm Sayfasını Aç ({activeRelease.Version.ToTagString()})";
                        SetPrimaryLabel(cta, Pine, interactable: true);
                        break;

                    case UpdateCheckStatus.UpToDate:
                        statusImg.color = ColorOf("175443");
                        statusText.text = $"✓ Oyununuz Güncel ({result.CurrentVersion.ToTagString()})";
                        notesText.text = activeRelease != null
                            ? $"Son Yayınlanan Sürüm: {activeRelease.Title} ({activeRelease.Version.ToTagString()})\n{activeRelease.Notes}"
                            : result.Message;
                        SetPrimaryLabel("Tekrar Kontrol Et", Teal, interactable: true);
                        break;

                    case UpdateCheckStatus.NoReleaseFound:
                        statusImg.color = ColorOf(Walnut);
                        statusText.text = "Henüz Yayınlanmış Sürüm Yok";
                        notesText.text = result.Message;
                        SetPrimaryLabel("Tekrar Kontrol Et", Teal, interactable: true);
                        break;

                    case UpdateCheckStatus.AuthRequired:
                        statusImg.color = ColorOf(Amber);
                        statusText.text = "Gizli Depo (Private) — Erişim Anahtarı Gerekli";
                        notesText.text =
                            "Depo şu an gizli olduğu için kişisel bir GitHub Token (repo okuma yetkili) girebilir veya " +
                            "bilgisayarınızda 'gh auth login' yapabilirsiniz. Anahtar yalnızca bu bilgisayarda yerel saklanır.";
                        tokenField.gameObject.SetActive(true);
                        SetPrimaryLabel("Anahtarı Kaydet ve Kontrol Et", Amber, interactable: true);
                        break;

                    default:
                        statusImg.color = ColorOf(Crimson);
                        statusText.text = "Güncelleme Kontrolü Başarısız";
                        notesText.text = result.Message;
                        SetPrimaryLabel("Tekrar Dene", Amber, interactable: true);
                        break;
                }
            }

            void RunCheck()
            {
                if (updater == null)
                {
                    statusImg.color = ColorOf(Crimson);
                    statusText.text = "Güncelleme servisi başlatılamadı.";
                    return;
                }

                activeRelease = null;
                tokenField.gameObject.SetActive(false);
                progressTrack.gameObject.SetActive(false);
                statusImg.color = ColorOf(Walnut);
                statusText.text = "GitHub Releases kontrol ediliyor…";
                notesText.text = "kutayxcool/okey101-game deposundaki yayınlanmış sürümler sorgulanıyor…";
                SetPrimaryLabel("Kontrol Ediliyor…", Walnut, interactable: false);
                RefreshClearTokenVisibility();

                updater.CheckForUpdates(result =>
                {
                    if (!statusBox) return; // User navigated back before async completion
                    ApplyResult(result);
                });
            }

            primaryBtn = Action(card, "Kontrol Ediliyor…", -172, () =>
            {
                if (updater == null || updater.IsBusy) return;
                if (lastStatus == UpdateCheckStatus.UpdateAvailable && activeRelease != null)
                {
                    StartDownload();
                    return;
                }
                if (lastStatus == UpdateCheckStatus.AuthRequired && tokenField.gameObject.activeSelf)
                {
                    string entered = tokenField.text.Trim();
                    if (entered.Length == 0)
                    {
                        Toast("Lütfen geçerli bir GitHub erişim anahtarı girin.");
                        return;
                    }
                    updater.SaveManualToken(entered);
                    tokenField.text = string.Empty;
                }
                RunCheck();
            }, w: 428, bg: Pine, h: 50, accentHex: Gold, fontSize: 18);

            githubBtn = Action(card, "GitHub'da Aç", -234, () =>
            {
                string url = activeRelease != null && !string.IsNullOrWhiteSpace(activeRelease.HtmlUrl)
                    ? activeRelease.HtmlUrl
                    : updater != null ? updater.Repository.ReleasesWebUrl : "https://github.com/kutayxcool/okey101-game/releases";
                Application.OpenURL(url);
            }, x: -110, w: 208, bg: Teal, h: 46, accentHex: "8BE0E8", fontSize: 17);

            backBtn = Action(card, "← Geri", -234, Menu,
                x: 110, w: 208, bg: Walnut, h: 46, accentHex: SoftGold, fontSize: 17);

            clearTokenBtn = Action(card, "Kayıtlı Yerel Anahtarı Sil", -288, () =>
            {
                updater?.SaveManualToken(string.Empty);
                RefreshClearTokenVisibility();
                Toast("Yerel GitHub erişim anahtarı temizlendi.");
            }, w: 248, bg: Crimson, h: 32, accentHex: null, fontSize: 13);

            if (app.LastUpdateCheck != null) ApplyResult(app.LastUpdateCheck);
            else RunCheck();
        }

        public void Connecting(string message = "Masaya bağlantı kuruluyor, lütfen bekleyin…")
        {
            NotebookPanel("Bağlanıyor…", null, () => app.Leave());
            Label(card, message, 0, 42, 17, 420, NotebookInk, 36, FontStyle.Bold);
            Action(card, "← İptal", -236, () => app.Leave(), w: 428, bg: Crimson, h: 46);
        }

        public void Lobby(Snapshot v)
        {
            NotebookPanel("Bekleme Odası", null, () => app.Leave());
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
            if (app.Online && !string.IsNullOrEmpty(app.TableCode))
            {
                var codePill = Surface(card, -64, 134, 300, 44, "2B1C14EB", radius: 10, rimHex: "F5C47880", gradient: 0.10f);
                Label(codePill, "MASA KODU", -98, 0, 11, 90, MutedCream, 20, FontStyle.Bold);
                Label(codePill, app.TableCode, 40, 0, 26, 200, Gold, 40, FontStyle.Bold);
                Button copyBtn = null;
                copyBtn = Action(card, "Kodu Kopyala", 134, () =>
                {
                    GUIUtility.systemCopyBuffer = app.TableCode;
                    var lbl = copyBtn.GetComponentInChildren<Text>();
                    lbl.text = "Kopyalandı!";
                    SetButtonStyle(copyBtn, Pine, Gold);
                    app.StartCoroutine(ResetCopyLabel(lbl));
                }, x: 160, w: 128, bg: Teal, h: 44, accentHex: "9ADAE0", fontSize: 15);
            }
            else
            {
                var ipPill = Surface(card, 0, 134, 428, 36, "2B1C14EB", radius: 9, rimHex: "F5C47830", gradient: 0.08f);
                Label(ipPill, $"{addresses}    /    Port {prefs.port}", 0, 0, 16, 412, Gold, 32, FontStyle.Bold);
            }
            string partner = v.teams && v.doubling ? "  •  Eşe katlama: " + (v.partnerDoubling ? "Açık" : "Kapalı") : "";
            int stakeMult = v.IsPisti && !v.pistiFour ? 2 : 4;
            string stakeInfo = v.stake > 0 ? $"  •  Bahis: {FormatMoney(v.stake)} (Pot: {FormatMoney(v.stake * stakeMult)})" : "  •  Bahissiz";
            string timerInfo = v.turnSeconds > 0 ? $"  •  ⏱ {v.turnSeconds} sn" : "";
            string mapName = RoomRules.MapNames[Mathf.Clamp(v.map, 0, RoomRules.MapNames.Length - 1)];
            if (v.IsPisti)
                Label(card, $"⌂ {mapName}  •  ♠ Pişti  •  {(v.pistiFour ? "4 kişi, eşli" : "2 kişi, karşılıklı")}{timerInfo}\n" +
                    $"Hedef: {v.pistiTarget} sayı  •  Pişti 10, Vale piştisi 20{stakeInfo}", 0, 89, 13, 448, NotebookInk, 46, FontStyle.Bold);
            else
            Label(card, $"⌂ {mapName}  •  " +
                $"{(v.mode == RuleMode.Free ? "Serbest" : "Klasik")}  •  {v.rounds} tur  •  " +
                $"{(v.teams ? "Eşli" : "Tekli")}  •  {(v.assisted ? "Yardımlı" : "Yardımsız")}{timerInfo}\n" +
                $"{(v.doubling ? "Katlamalı" : "Katlamasız")}{partner}  •  {(v.penalties ? "Cezalı" : "Cezasız")}{stakeInfo}",
                0, 89, 13, 448, NotebookInk, 46, FontStyle.Bold);
            for (int i = 0; i < 4; i++)
            {
                bool occupied = !string.IsNullOrEmpty(v.chairs[i].name);
                var row = Surface(card, 0, 38 - 46 * i, 428, 38, occupied ? "2A1E16F0" : "18120EE2",
                    radius: 8, rimHex: i == v.me ? "F5C47866" : "F5C4781C", gradient: 0.06f);
                bool unused = v.IsPisti && !v.pistiFour && i % 2 == 1;
                string seatText = unused ? $"{i + 1}. Koltuk   ·   2 kişilik piştide boş kalır" :
                    $"{i + 1}. Koltuk   ·   {(occupied ? v.chairs[i].name : "[Bot]  Boş koltuk (botla dolacak)")}" +
                    (i == 0 && occupied ? "   ★ Kurucu" : "") + (i == v.me ? "   (Sen)" : "");
                Label(row, seatText, 0, 0, 17, 404, occupied ? Cream : "9D866E", 34, i == v.me ? FontStyle.Bold : FontStyle.Normal);
            }
            if (app.Host) Action(card, "Oyunu Başlat", -178, () => app.link.Send(Intent.Start), w: 428, bg: Pine, h: 52, fontSize: 20);
            else Label(card, "Kurucunun oyunu başlatması bekleniyor…", 0, -178, 16, 428, NotebookRed, 28, FontStyle.Bold);
            Action(card, "← Masadan Ayrıl", -242, () => app.Leave(), w: 428, bg: Crimson, h: 44);
        }

        static System.Collections.IEnumerator ResetCopyLabel(Text lbl)
        {
            yield return new WaitForSecondsRealtime(1.6f);
            if (lbl) lbl.text = "Kodu Kopyala";
        }

        public void Play()
        {
            if (cameraDrift) cameraDrift.Active = false;
            app.MenuMusic?.SetMenuActive(false);
            Tiles.ReleaseList(previewTiles);
            if (preview)
            {
                preview.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(preview.gameObject);
                preview = null;
            }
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
            // Modern oyun içi göstergeler: köşede ince, yarı saydam cam paneller ve küçük yazı.
            var info = Surface(page, 0, 0, 360, 42, HudGlass, radius: 10, rimHex: HudRim, gradient: .04f);
            info.anchorMin = info.anchorMax = info.pivot = new Vector2(0, 1);
            info.anchoredPosition = new Vector2(12, -12);
            Surface(info, -177, 0, 3, 26, HudAccent, radius: 1, rimHex: null, gradient: 0f);
            top = Label(info, "", 6, 0, 13, 330, HudText, 38);
            top.alignment = TextAnchor.MiddleLeft;
            top.lineSpacing = 1.05f;
            top.resizeTextForBestFit = true;
            top.resizeTextMinSize = 10;
            top.resizeTextMaxSize = 13;

            // Dedicated top-left hand points badge (El Puanı + Per Puanı + Seçili Taş Puanı).
            var scoreBox = Surface(page, 0, 0, 360, 26, HudGlassSoft, radius: 8, rimHex: HudRim, gradient: .03f);
            scoreBox.anchorMin = scoreBox.anchorMax = scoreBox.pivot = new Vector2(0, 1);
            scoreBox.anchoredPosition = new Vector2(12, -58);
            handScoreLabel = Label(scoreBox, "", 0, 0, 12, 340, HudAccent, 24);
            handScoreLabel.alignment = TextAnchor.MiddleLeft;
            handScoreLabel.resizeTextForBestFit = true;
            handScoreLabel.resizeTextMinSize = 9;
            handScoreLabel.resizeTextMaxSize = 12;
            helpers = Rect(scoreBox, 0, -32, 360, 28);
            sortRunsBtn = Action(helpers, "Perleri Diz  G", 0, () => app.Arrange(0), -122, 116, "143B2DD9", 28, accentHex: null, fontSize: 12);
            sortPairsBtn = Action(helpers, "Çiftleri Diz  H", 0, () => app.Arrange(1), 0, 116, "15343BD9", 28, accentHex: null, fontSize: 12);
            autoOpenBtn = Action(helpers, "Yere Ser  V", 0, () => app.AutoOpen(), 122, 116, "4A3412D9", 28, accentHex: null, fontSize: 12);

            // Opsiyonel Sıra Süresi çubuğu (sol üst HUD'un hemen sağında)
            turnTimerBox = Surface(page, 0, 0, 148, 42, HudGlass, radius: 10, rimHex: HudRim, gradient: .04f);
            turnTimerBox.anchorMin = turnTimerBox.anchorMax = turnTimerBox.pivot = new Vector2(0, 1);
            turnTimerBox.anchoredPosition = new Vector2(380, -12);
            turnTimerLabel = Label(turnTimerBox, "⏱ 30 sn", 0, 7, 13, 134, HudAccent, 20, FontStyle.Bold);
            var track = Surface(turnTimerBox, 0, -11, 128, 6, "050807CC", radius: 3, rimHex: null, gradient: 0f);
            turnTimerFill = Surface(track, 0, 0, 128, 6, Pine, radius: 3, rimHex: null, gradient: 0f);
            turnTimerFill.anchorMin = new Vector2(0f, 0.5f);
            turnTimerFill.anchorMax = new Vector2(0f, 0.5f);
            turnTimerFill.pivot = new Vector2(0f, 0.5f);
            turnTimerFill.anchoredPosition = Vector2.zero;
            turnTimerBox.gameObject.SetActive(false);
            lastTickSecond = -1;

            // Pişti / Vale Piştisi büyük kutlama bandı (ekran üst-orta)
            pistiBanner = Surface(page, 0, 184, 420, 76, "1A0E09E8", radius: 18, rimHex: "FFD166AA", shadow: true, gradient: 0.16f);
            pistiBannerGroup = pistiBanner.gameObject.AddComponent<CanvasGroup>();
            pistiBannerTitle = Label(pistiBanner, "★ PİŞTİ!  +10", 0, 13, 28, 396, "FFD166", 34, FontStyle.Bold);
            pistiBannerTitle.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.75f);
            pistiBannerSub = Label(pistiBanner, "", 0, -18, 14, 396, Cream, 22, FontStyle.Bold);
            pistiBanner.gameObject.SetActive(false);
            pistiBannerUntil = 0f;

            // Masa içi sohbet akışı ve giriş kutusu (sol alt köşe)
            BuildChatPanel();

            // Context-sensitive universal interaction prompt & action hint pill at bottom-center.
            var hintRect = Surface(page, 0, 0, 560, 30, HudGlass, radius: 15, rimHex: HudRim, gradient: .03f);
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(.5f, 0);
            hintRect.anchoredPosition = new Vector2(0, 20);
            hint = Label(hintRect, "", 0, 0, 13, 536, HudText, 26);
            hint.resizeTextForBestFit = true;
            hint.resizeTextMinSize = 10;
            hint.resizeTextMaxSize = 13;
            hintBox = hintRect.gameObject;
            hintBox.SetActive(false);

            // Esc Pause Menu overlay with Controls guide + Devam Et + Radyo + Masadan Ayrıl.
            var overlay = Box(page, 0, 0, 0, 0, "11090588");
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var resumeButton = overlay.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = overlay.GetComponent<Image>();
            resumeButton.targetGraphic.raycastTarget = true;
            resumeButton.transition = Selectable.Transition.None;
            resumeButton.onClick.AddListener(Lock);
            resume = overlay.gameObject;

            var menuCard = Surface(overlay, 0, 0, 600, 460, "0C100EEE", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            menuCard.GetComponent<Image>().raycastTarget = true;
            Label(menuCard, "OYUN MENÜSÜ", 0, 196, 20, 560, HudText, 30, FontStyle.Bold);
            pauseModeLabel = Label(menuCard, "", 0, 170, 12, 560, HudAccent, 22);
            Box(menuCard, 0, 152, 540, 1f, "FFFFFF1E");
            var controlsText = Label(menuCard,
                "Sol tık  ·  Al / bırak / at / işle     |     2 sn basılı tut  ·  Ters çevir (Klasikte yalnız okey)\n" +
                "V  ·  Yere Ser (ıstakada dizdiğin perler)     |     Alt veya Shift + sol tık  ·  Okey değiştir\n" +
                "Ctrl + Sol Tık  ·  Çoklu taş seç        |        F  ·  Seçili taşları indir / işle\n" +
                "Space  ·  Kuş görünümü     |     R  ·  90° çevir     |     Ctrl + sol tık  ·  Per taşı\n" +
                "Shift  ·  Yakınlaş / atıkları göster     |     Yardımlı odada G / H  ·  Perleri / çiftleri diz\n" +
                "E  ·  Sehpa / Radyo (Çay, Sigara, Paket, Çakmak, Tespih, Çekirdek, 3D Radyo)\n" +
                "B  ·  Çay iç / Sigara çek / Tespih çek / Çekirdek çıtlat     |     O  ·  Duman halkası     |     Q  ·  Sigara söndür / fırlat\n" +
                "Y  ·  Radyo Paneli (RadioMusic)     |     M  ·  Kanal     |     N / →  ·  +1 dk     |     Enter  ·  Masa Sohbeti\n" +
                "T  ·  Kahvehane sözleri çarkı        |        C  ·  Kamerayı ortala        |        Tab  ·  Puan tablosu",
                0, 14, 15, 606, Cream, 274);
            pauseControls = controlsText;
            controlsText.alignment = TextAnchor.MiddleLeft;
            controlsText.lineSpacing = 1.28f;
            controlsText.resizeTextForBestFit = true;
            controlsText.resizeTextMinSize = 9;
            controlsText.resizeTextMaxSize = 12;
            controlsText.lineSpacing = 1.22f;
            Action(menuCard, "Devam Et", -184, Lock, -207, 130, Pine, 38, accentHex: null, fontSize: 14);
            Action(menuCard, "Ayarlar", -184, () =>
            {
                if (pauseCard) pauseCard.SetActive(false);
                if (inGameSettingsCard) inGameSettingsCard.SetActive(true);
            }, -69, 130, Teal, 38, accentHex: null, fontSize: 14);
            Action(menuCard, "Radyo (Y)", -184, OpenRadioFromPause, 69, 130, "4A3412EE", 38, accentHex: null, fontSize: 14);
            Action(menuCard, "Masadan Ayrıl", -184, () => app.Leave(), 207, 130, Crimson, 38, accentHex: null, fontSize: 14);
            pauseCard = menuCard.gameObject;

            BuildInGameSettingsCard(overlay);

            scores = Surface(page, 0, 0, 560, 400, "0C100EEE", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            scores.GetComponent<Image>().raycastTarget = true;
            scoreboard = Label(scores, "", 0, 24, 15, 520, HudText, 310);
            scoreboard.resizeTextForBestFit = true;
            scoreboard.resizeTextMinSize = 10;
            scoreboard.resizeTextMaxSize = 15;
            next = Action(scores, "Yeni El", -162,
                () => app.link.Send(app.View.matchOver ? Intent.NewMatch : Intent.NewHand), w: 220, bg: Pine, h: 38, accentHex: null, fontSize: 15);
            scores.gameObject.SetActive(false);

            BuildYazBozNotebook();

            // Speech bubbles (1 per seat, projected above character heads).
            for (int i = 0; i < 4; i++)
            {
                var b = Surface(page, 0, 0, 184, 34, "F7F3EAEE", radius: 14, rimHex: null, gradient: .02f);
                bubbleTexts[i] = Label(b, "", 0, 0, 13, 170, Ink, 30, FontStyle.Bold);
                bubbleTexts[i].resizeTextForBestFit = true;
                bubbleTexts[i].resizeTextMinSize = 10;
                bubbleTexts[i].resizeTextMaxSize = 13;
                b.gameObject.SetActive(false);
                bubbles[i] = b;
                bubbleUntil[i] = 0;
            }

            // Cemal Dayı coffeehouse remark bubble (projected above Cemal Dayı when visible, or docked unobtrusively).
            cemalBubble = Surface(page, 0, 252, 280, 34, HudGlass, radius: 14, rimHex: HudRim, gradient: .03f);
            cemalBubbleText = Label(cemalBubble, "", 0, 0, 13, 264, HudAccent, 30, FontStyle.Bold);
            cemalBubbleText.resizeTextForBestFit = true;
            cemalBubbleText.resizeTextMinSize = 10;
            cemalBubbleText.resizeTextMaxSize = 13;
            cemalBubble.gameObject.SetActive(false);
            cemalBubbleUntil = 0f;
            // Cemal Dayı konuşunca altta çıkan cevap seçenekleri (1/2/3).
            cemalReplies = Surface(page, 0, -150, 520, 30, HudGlass, radius: 15, rimHex: HudRim, gradient: .03f);
            Label(cemalReplies, "Cemal Dayı'ya cevap:   " + string.Join("     ",
                    Emotes.CemalReplies.Select((r, i) => $"[{i + 1}] {Emotes.Lines[r]}")), 0, 0, 12, 500, HudText, 26);
            cemalReplies.gameObject.SetActive(false);

            // Kahvehane söz paneli (T): 4 sütunlu ızgara. Pişti masasında Pişti'ye özel 6 söz de eklenir.
            bool isPisti = app.View != null && app.View.IsPisti;
            float wheelH = isPisti ? 396f : 290f;
            var wheel = Rect(page, 0, 0, 760, wheelH);
            Surface(wheel, 0, 0, 760, wheelH, "0C100EE6", radius: 14, rimHex: HudRim, gradient: .04f);
            Label(wheel, "SÖZLER   ·   T kapat   ·   1-9, 0 veya tıkla", 0, wheelH * 0.5f - 23f, 13, 700, HudMuted, 26, FontStyle.Bold);
            float topRowY = wheelH * 0.5f - 68f;
            for (int i = 0; i < Emotes.Lines.Length; i++)
            {
                int col = i % 4, row = i / 4;
                float bx = -276f + col * 184f;
                float by = topRowY - row * 48f;
                int idx = i;
                string key = i < 9 ? (i + 1).ToString() : i == 9 ? "0" : "•";
                Action(wheel, $"{key} · {Emotes.Lines[i]}", by, () => app.SendEmote(idx), bx, 174, "1B221FF0", h: 38, accentHex: null, fontSize: 13);
            }
            if (isPisti)
            {
                float sepY = topRowY - 4 * 48f + 12f;
                Label(wheel, "♠  PİŞTİ SÖZLERİ", 0, sepY, 12, 700, "F59A9A", 20, FontStyle.Bold);
                for (int j = 0; j < Emotes.PistiLines.Length; j++)
                {
                    int col = j % 3, row = j / 3;
                    float bx = -244f + col * 244f;
                    float by = sepY - 30f - row * 44f;
                    int idx = Emotes.Lines.Length + j;
                    Action(wheel, $"♠ · {Emotes.PistiLines[j]}", by, () => app.SendEmote(idx), bx, 232, "3A181CE8", h: 36, accentHex: null, fontSize: 13);
                }
            }
            wheel.gameObject.SetActive(false);
            emoteWheel = wheel;

            BuildRadioPanel();
            Lock();
        }

        void BuildInGameSettingsCard(Transform overlay)
        {
            var sc = Surface(overlay, 0, 0, 560, 480, "0C100EF4", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            sc.GetComponent<Image>().raycastTarget = true;
            Label(sc, "AYARLAR", 0, 210, 20, 520, HudText, 30, FontStyle.Bold);
            Box(sc, 0, 188, 500, 1f, "FFFFFF1E");

            CreateSlider(sc, "Ana Ses Seviyesi", 0, 142, 480, 46,
                min: 0f, max: 1f, initial: prefs.volume, wholeNumbers: false,
                formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                onChanged: v => { prefs.volume = v; prefs.ApplyAudio(); },
                fillHex: Pine, bgHex: Walnut);

            CreateSlider(sc, "Efekt Seviyesi (SFX)", 0, 88, 480, 46,
                min: 0f, max: 1f, initial: prefs.sfxVolume, wholeNumbers: false,
                formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                onChanged: v => { prefs.sfxVolume = v; prefs.ApplyAudio(); },
                fillHex: Amber, bgHex: Walnut);

            CreateSlider(sc, "Fare Hassasiyeti", 0, 34, 480, 46,
                min: 0.05f, max: 0.45f, initial: prefs.sensitivity, wholeNumbers: false,
                formatValue: v => $"{v:F2}",
                onChanged: v => prefs.sensitivity = v,
                fillHex: Teal, bgHex: Walnut);

            Button LiveToggle(float x, float y, float w, Func<string> text, Func<bool> on, Action flip)
            {
                bool init = on();
                var b = Action(sc, text(), y, () => { flip(); prefs.Apply(true); },
                    x, w, init ? Pine : "363D47", 38, accentHex: init ? "7CE6B8" : "9EA8B8", fontSize: 13);
                b.onClick.AddListener(() =>
                {
                    bool now = on();
                    b.GetComponentInChildren<Text>().text = text();
                    SetButtonStyle(b, now ? Pine : "363D47", now ? "7CE6B8" : "9EA8B8");
                });
                return b;
            }

            LiveToggle(-124, -24, 232,
                () => "Ortam Sesi: " + (prefs.ambientAudio ? "Açık" : "Kapalı"),
                () => prefs.ambientAudio,
                () => prefs.ambientAudio = !prefs.ambientAudio);

            LiveToggle(124, -24, 232,
                () => "Rastgele Efektler: " + (prefs.randomAmbientSfx ? "Açık" : "Kapalı"),
                () => prefs.randomAmbientSfx,
                () => prefs.randomAmbientSfx = !prefs.randomAmbientSfx);

            var qualBtn = Action(sc, "Grafik: " + new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality], -74, () =>
            {
                prefs.quality = (prefs.quality + 1) % 3;
                prefs.ApplyGraphics(Camera);
                prefs.Apply(true);
            }, -124, 232, Walnut, 38, accentHex: SoftGold, fontSize: 13);
            qualBtn.onClick.AddListener(() =>
                qualBtn.GetComponentInChildren<Text>().text = "Grafik: " + new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality]);

            LiveToggle(124, -74, 232,
                () => "Ekran: " + (prefs.fullscreen ? "Tam Ekran" : "Pencereli"),
                () => prefs.fullscreen,
                () => { prefs.fullscreen = !prefs.fullscreen; prefs.ApplyDisplay(true); });

            LiveToggle(-124, -124, 232,
                () => "VSync: " + (prefs.vsync ? "Açık" : "Kapalı"),
                () => prefs.vsync,
                () => { prefs.vsync = !prefs.vsync; prefs.ApplyDisplay(false); });

            var fpsBtn = Action(sc, "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString()), -124, () =>
            {
                int idx = Array.IndexOf(Settings.FpsCaps, prefs.fpsCap);
                prefs.fpsCap = Settings.FpsCaps[(idx + 1) % Settings.FpsCaps.Length];
                prefs.ApplyDisplay(false);
                prefs.Apply(true);
            }, 124, 232, Walnut, 38, accentHex: SoftGold, fontSize: 13);
            fpsBtn.onClick.AddListener(() =>
                fpsBtn.GetComponentInChildren<Text>().text = "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString()));

            Action(sc, "← Geri", -192, () =>
            {
                prefs.Apply(true);
                sc.gameObject.SetActive(false);
                if (pauseCard) pauseCard.SetActive(true);
            }, 0, 240, Pine, 40, accentHex: Gold, fontSize: 15);

            sc.gameObject.SetActive(false);
            inGameSettingsCard = sc.gameObject;
        }

        void BuildChatPanel()
        {
            chatMessages.Clear();
            chatPanel = Rect(page, 0, 0, 356, 178);
            chatPanel.anchorMin = chatPanel.anchorMax = chatPanel.pivot = new Vector2(0f, 0f);
            chatPanel.anchoredPosition = new Vector2(12f, 54f);

            var logSurface = Surface(chatPanel, 0, 22, 356, 130, "0A0E0CB8", radius: 10, rimHex: HudRim, gradient: 0.03f);
            chatLogGroup = logSurface.gameObject.AddComponent<CanvasGroup>();
            chatLogGroup.alpha = 0f;
            chatLogText = Label(logSurface, "", 0, 0, 12, 336, HudText, 118);
            chatLogText.alignment = TextAnchor.LowerLeft;
            chatLogText.lineSpacing = 1.18f;
            chatLogText.resizeTextForBestFit = false;

            var inputBox = Surface(chatPanel, 0, -68, 356, 36, "111815EE", radius: 9, rimHex: "E9C47E66", gradient: 0.04f);
            inputBox.GetComponent<Image>().raycastTarget = true;
            chatInput = inputBox.gameObject.AddComponent<InputField>();
            chatInput.targetGraphic = inputBox.GetComponent<Image>();
            var txt = Label(inputBox, "", 0, 0, 13, 336, Cream, 30);
            txt.alignment = TextAnchor.MiddleLeft;
            chatInput.textComponent = txt;
            var ph = Label(inputBox, "Mesaj yaz ve Enter'a bas (Esc kapat)…", 0, 0, 12, 336, HudMuted, 30, FontStyle.Italic);
            ph.alignment = TextAnchor.MiddleLeft;
            chatInput.placeholder = ph;
            chatInput.characterLimit = 140;
            chatInput.gameObject.SetActive(false);
        }

        public void AddChatMessage(int seat, string sender, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string line = $"{sender}: {text}";
            chatMessages.Add(line);
            while (chatMessages.Count > 6) chatMessages.RemoveAt(0);
            if (chatLogText) chatLogText.text = string.Join("\n", chatMessages);
            chatVisibleUntil = Time.unscaledTime + 9.5f;
        }

        public void ShowPistiBanner(int seat, int points)
        {
            if (!pistiBanner || !pistiBannerTitle || !pistiBannerSub) return;
            bool jack = points >= 20;
            string who = app.View != null && (uint)seat < app.View.chairs.Length
                ? (seat == app.View.me ? "Sen yaptın!" : app.View.chairs[seat].name) : "";
            pistiBannerTitle.text = jack ? $"★★  VALE PİŞTİSİ!  +{points}" : $"★  PİŞTİ!  +{points}";
            pistiBannerTitle.color = ColorOf(jack ? "FF9B85" : "FFD166");
            pistiBannerSub.text = who;
            pistiBannerStart = Time.unscaledTime;
            pistiBannerUntil = pistiBannerStart + 2.7f;
            pistiBanner.gameObject.SetActive(true);
        }

        void OpenChat()
        {
            if (!chatInput || ChatOpen) return;
            ChatOpen = true;
            chatInput.text = "";
            chatInput.gameObject.SetActive(true);
            chatVisibleUntil = Time.unscaledTime + 12f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (dot) dot.SetActive(false);
            chatInput.Select();
            chatInput.ActivateInputField();
        }

        void CloseChat(bool submit)
        {
            if (!ChatOpen) return;
            string msg = submit && chatInput ? chatInput.text : "";
            ChatOpen = false;
            if (chatInput)
            {
                chatInput.text = "";
                chatInput.gameObject.SetActive(false);
            }
            EventSystem.current?.SetSelectedGameObject(null);
            if (submit && !string.IsNullOrWhiteSpace(msg))
                app.SendChat(msg);
            if (!resume.activeSelf && !app.CursorFree && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (dot) dot.SetActive(true);
            }
            lockedAt = Time.frameCount;
        }

        void BuildRadioPanel()
        {
            if (radioPanel)
            {
                radioPanel.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(radioPanel.gameObject);
                radioPanel = null;
            }

            var radio = app.board?.Radio;
            radio?.RefreshChannels();
            var chs = radio != null ? radio.Channels : Array.Empty<Radio.Channel>();
            builtRadioChannelCount = chs.Count;
            int totalEntries = Mathf.Min(chs.Count + 1, 10); // Kapalı + up to 9 direct buttons (all reachable via ◀/▶)
            int cols = 2;
            int rows = Mathf.Max(1, (totalEntries + cols - 1) / cols);
            float cardH = Mathf.Clamp(352f + rows * 50f, 404f, 652f);

            var panel = Surface(page, 0, 0, 528, cardH, CardBg, radius: 16, rimHex: "F5C47840", shadow: true);
            panel.GetComponent<Image>().raycastTarget = true;
            Surface(panel, 0, cardH * .5f - 12f, 140, 5, Gold, radius: 2, rimHex: null, gradient: 0f);
            Label(panel, "KAHVEHANE RADYOSU", 0, cardH * .5f - 36f, 24, 480, Gold, 36, FontStyle.Bold);

            // Retro amber backlit dial display.
            var dial = Surface(panel, 0, cardH * .5f - 84f, 464, 48, "3B2412FF", radius: 8, rimHex: "F5C47855");
            radioTitle = Label(dial, "Kapalı", 0, 0, 18, 444, "FFD275", 42, FontStyle.Bold);
            radioTitle.resizeTextForBestFit = true;
            radioTitle.resizeTextMinSize = 12;
            radioTitle.resizeTextMaxSize = 18;

            // Previous / +1 min Fast-Forward / Next channel controls.
            float navY = cardH * .5f - 140f;
            Action(panel, "◀ Önceki", navY, () => { app.board?.Radio?.PrevChannel(); SyncRadioNet(); RefreshRadioPanel(); }, -156, 146, Walnut, h: 42, fontSize: 16);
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
            }, 0, 146, Amber, h: 42, fontSize: 16);
            Action(panel, "Sonraki ▶", navY, () => { app.board?.Radio?.NextChannel(); SyncRadioNet(); RefreshRadioPanel(); }, 156, 146, Walnut, h: 42, fontSize: 16);

            // Dynamic channel buttons from RadioMusic/ folder (0 = Kapalı, 1..N = channels).
            var btns = new System.Collections.Generic.List<Button>();
            float listTop = navY - 52f;
            for (int i = 0; i < totalEntries; i++)
            {
                int idx = i - 1; // -1 = Kapalı, 0..N-1 = channels
                int r = i / cols, c = i % cols;
                float bx = (c == 0 ? -118f : 118f);
                float by = listTop - r * 50f;
                string label = idx < 0 ? "Kapalı" : $"{chs[idx].Name}";
                var b = Action(panel, label, by, () => { app.board?.Radio?.SelectChannel(idx); SyncRadioNet(); RefreshRadioPanel(); }, bx, 224, "472E20", h: 42, fontSize: 15);
                b.GetComponentInChildren<Text>().resizeTextForBestFit = true;
                b.GetComponentInChildren<Text>().resizeTextMinSize = 11;
                b.GetComponentInChildren<Text>().resizeTextMaxSize = 16;
                btns.Add(b);
            }
            radioChannelBtns = btns.ToArray();

            float hintY = listTop - (rows - 1) * 50f - 38f;
            Label(panel, "Kendi şarkılarınız için RadioMusic klasörüne .mp3 / .wav / .ogg ekleyin",
                0, hintY, 12, 464, MutedCream, 22);

            // Draggable Radio Volume Slider matching Settings UI style.
            float volY = -cardH * .5f + 100f;
            float initVol = radio != null ? radio.Volume : 0.45f;
            radioVolSlider = CreateSlider(panel, "Radyo Ses Seviyesi", 0, volY, 464, 52,
                min: 0f, max: 1f, initial: initVol, wholeNumbers: false,
                formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                onChanged: v =>
                {
                    if (app.board?.Radio == null) return;
                    app.board.Radio.SetVolume(v, playClick: false);
                    if (Time.unscaledTime >= nextRadioSliderSync)
                    {
                        nextRadioSliderSync = Time.unscaledTime + 0.12f;
                        SyncRadioNet();
                    }
                },
                fillHex: Pine, bgHex: Walnut);

            Action(panel, "♪ Müzik Klasörünü Aç", -cardH * .5f + 38f, () =>
            {
                Radio.OpenMusicFolder();
                BuildRadioPanel();
                if (radioPanel) radioPanel.gameObject.SetActive(true);
            }, -118, 224, Teal, h: 42, accentHex: Gold, fontSize: 15);

            Action(panel, "Kapat (Y)", -cardH * .5f + 38f, CloseRadioPanel, 118, 224, Pine, h: 42, fontSize: 16);

            panel.gameObject.SetActive(false);
            radioPanel = panel;
            RefreshRadioPanel();
        }

        void OpenRadioFromPause()
        {
            if (Application.isBatchMode || app.View?.phase == Phase.HandEnd) return;
            EventSystem.current?.SetSelectedGameObject(null);
            if (resume) resume.SetActive(false);
            app.SetRadioOpen(true);
            if (dot) dot.SetActive(false);
            lockedAt = Time.frameCount - 1;
        }

        void CloseRadioPanel()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            SyncRadioNet();
            app.SetRadioOpen(false);
            lockedAt = Time.frameCount;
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
            if (radioVolSlider)
            {
                radioVolSlider.SetValueWithoutNotify(radio.Volume);
                var labels = radioVolSlider.transform.parent.GetComponentsInChildren<Text>(true);
                if (labels.Length >= 2) labels[1].text = $"%{Mathf.RoundToInt(radio.Volume * 100f)}";
            }
            for (int i = 0; i < radioChannelBtns.Length; i++)
            {
                bool active = (i - 1) == radio.ChannelIndex;
                SetButtonTint(radioChannelBtns[i], active ? Pine : "472E20");
            }
        }

        public void ShowCemalBubble(string line)
        {
            if (!cemalBubble || !cemalBubbleText || string.IsNullOrEmpty(line)) return;
            cemalBubbleText.text = $"☕ Cemal Dayı: \"{line}\"";
            cemalBubbleUntil = Time.time + 4.6f;
            cemalBubble.gameObject.SetActive(true);
        }

        public void ShowBubble(int seat, int phraseIndex)
        {
            string line = Emotes.Text(phraseIndex);
            if ((uint)seat >= 4 || string.IsNullOrEmpty(line) || bubbles[seat] == null) return;
            string who = app.View != null && (uint)seat < app.View.chairs.Length ? app.View.chairs[seat].name : "";
            bubbleTexts[seat].text = $"{who}: \"{line}\"";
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

        internal bool OverHelpers(Vector2 cursor) => helpers && helpers.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(helpers, cursor);

        public void Hud(Snapshot v)
        {
            if (v.IsPisti && v.pisti != null)
            {
                PistiHud(v);
                return;
            }
            int heldSlot = v.chairs[v.me].heldSlot;
            string key = v.indicator + "/" + heldSlot + "/" + string.Join(",", v.rack);
            if (key != rackKey)
            {
                rackKey = key;
                points = Scoring.RackMeldPoints(v.rack, v.Wild, out rackPairs, heldSlot);
            }
            string modeTag = v.mode == RuleMode.Free ? "Serbest" : "Klasik";
            string walletTag = v.stake > 0 ? $"   •   Kasa: {FormatMoney(v.chairs[v.me].wallet)}" : "";
            top.text = $"El {v.handNumber}/{v.rounds}   •   Sıra: {v.chairs[v.turn].name}   •   Deste: {v.count}   •   {modeTag}{walletTag}\n" +
                $"Gösterge: {FaceName(new Tile(v.indicator).Printed.Value)}    •    Okey: {FaceName(v.Wild)}";
            int selMask = v.chairs[v.me].selected;
            var selTiles = new System.Collections.Generic.List<Tile>();
            for (int j = 0; j < 30; j++)
                if ((selMask & (1 << j)) != 0 && v.rack[j] >= 0) selTiles.Add(new Tile(v.rack[j]));
            int selPts = selTiles.Count >= 3 ? (Meld.Validate(selTiles, v.Wild)?.Points ?? 0) : 0;
            if (handScoreLabel)
                handScoreLabel.text = $"Açmaya: {points}/{v.openThreshold}" +
                    (rackPairs > 0 ? $"    •    Çift: {rackPairs}/5" : "") +
                    (selTiles.Count > 0 ? $"    •    Seçili: {selPts}" : "");
            if (pauseModeLabel)
                pauseModeLabel.text = v.mode == RuleMode.Free
                    ? "Serbest Mod  •  İstediğin zaman aç, çek, at veya Shift ile atıktan seç"
                    : "Klasik Mod  •  " + (v.penalties ? "Cezalı" : "Cezasız");
            UpdateHint(v);
            bool end = v.phase == Phase.HandEnd;
            if (helpers)
            {
                helpers.gameObject.SetActive(!end);
                if (sortRunsBtn) sortRunsBtn.gameObject.SetActive(v.assisted);
                if (sortPairsBtn) sortPairsBtn.gameObject.SetActive(v.assisted);
                if (autoOpenBtn)
                {
                    var rt = autoOpenBtn.GetComponent<RectTransform>();
                    if (rt) rt.anchoredPosition = new Vector2(v.assisted ? 122f : 0f, 0f);
                }
                helpers.anchoredPosition = new Vector2(v.assisted ? 0f : -122f, -32f);
                helpers.sizeDelta = new Vector2(v.assisted ? 360f : 116f, 28f);
            }
            string title = end ? (v.winner < 0 ? "Deste bitti" : v.chairs[v.winner].name + " bitirdi") +
                (v.finalized ? "   /   Kesin" : "   /   Geçici") : "PUAN TABLOSU";
            string footer = end ? (v.finalized ? "Yeni el 10 saniye içinde" : "Onaylamak için K") : "";
            string Team(int i) => i == 0 ? "Takım A" : "Takım B";
            if (v.matchOver)
            {
                var entries = Enumerable.Range(0, v.teams ? 2 : 4);
                int Total(int i) => v.teams ? v.chairs[i].teamTotal : v.chairs[i].total;
                int best = entries.Min(Total);
                var winners = entries.Where(i => Total(i) == best).Select(i => v.teams ? Team(i) : v.chairs[i].name);
                title = "Maç bitti  •  Kazanan: " + string.Join(", ", winners);
                footer = app.Host ? "" : "Kurucunun yeni maç başlatması bekleniyor";
            }
            string teams = v.teams ? "\n\n" + string.Join("\n", Enumerable.Range(0, 2).Select(i =>
                $"{Team(i)}: {v.chairs[i].name} + {v.chairs[RoomRules.Partner(i)].name}    Toplam {v.chairs[i].teamTotal}")) : "";
            scoreboard.text = title + "\n\n" +
                string.Join("\n", v.chairs.Select(c => $"{c.name}     " +
                    (end ? $"El {c.score}" : $"Ceza {c.penalty}") + $"     Toplam {c.total}" +
                    (v.stake > 0 ? $"     {FormatMoney(c.wallet)}" : "") +
                    (c.confirmed ? "    Onayladı" : ""))) + teams + (footer.Length > 0 ? "\n\n" + footer : "");
            next.GetComponentInChildren<Text>(true).text = v.matchOver ? "Yeni Maç" : "Yeni El";
            next.gameObject.SetActive(app.Host && v.finalized);
            UpdateYazBoz(v);
            UpdateTurnTimerHud(v);
        }

        void UpdateTurnTimerHud(Snapshot v)
        {
            if (!turnTimerBox || !turnTimerFill || !turnTimerLabel) return;
            bool show = v != null && v.playing && v.turnSeconds > 0 && v.turnRemaining >= 0f &&
                (v.IsPisti ? (v.pisti != null && v.pisti.stage == 0) : v.phase != Phase.HandEnd);
            turnTimerBox.gameObject.SetActive(show);
            if (!show) { lastTickSecond = -1; return; }
            int secs = Mathf.CeilToInt(v.turnRemaining);
            float ratio = Mathf.Clamp01(v.turnRemaining / Mathf.Max(1f, v.turnSeconds));
            bool urgent = secs <= 10;
            turnTimerLabel.text = $"⏱ {secs} sn" + (v.turn == v.me ? " (Sende)" : "");
            turnTimerLabel.color = ColorOf(urgent ? "FF7E6B" : HudAccent);
            turnTimerFill.sizeDelta = new Vector2(Mathf.Max(2f, 128f * ratio), 6f);
            turnTimerFill.GetComponent<Image>().color = ColorOf(urgent ? "C93B2B" : Pine);
            if (urgent && v.turn == v.me && secs > 0 && secs != lastTickSecond)
            {
                lastTickSecond = secs;
                app.board?.PlayTimerTick();
            }
            else if (!urgent) lastTickSecond = -1;
        }

        // Pişti göstergeleri: sıra, deste, yerdeki kart, taraf puanları; el sonunda döküm tablosu.
        void PistiHud(Snapshot v)
        {
            var p = v.pisti;
            int mySide = p.Side(v.me);
            string SideName(int side)
            {
                if (!v.pistiFour)
                {
                    int seat = p.players[side];
                    return seat == v.me ? "Sen" : v.chairs[seat].name;
                }
                return side == mySide ? "Biz" : "Onlar";
            }
            string SideMembers(int side) => string.Join(" + ", p.players.Where(s => p.Side(s) == side).Select(s => v.chairs[s].name));
            string walletStr = v.stake > 0 ? $"   •   Kasa: {FormatMoney(v.chairs[v.me].wallet)}" : "";
            top.text = $"♠ Pişti   •   El {v.handNumber}   •   Sıra: {(v.turn == v.me ? "Sende" : v.chairs[v.turn].name)}   •   Deste: {p.deck}{walletStr}\n" +
                $"Yerde: {p.pile.Length} kart" + (p.pile.Length > 0 && p.pile[p.pile.Length - 1] >= 0
                    ? $" (üstte {new Okey.Core.Pisti.Card(p.pile[p.pile.Length - 1])})" : "") + $"   •   Hedef: {p.target} sayı";
            if (handScoreLabel)
                handScoreLabel.text = $"{SideName(mySide)}: {p.totals[mySide]}  ({p.sideCards[mySide]} kart, {p.sidePistis[mySide]} pişti)" +
                    $"    •    {SideName(1 - mySide)}: {p.totals[1 - mySide]}  ({p.sideCards[1 - mySide]} kart, {p.sidePistis[1 - mySide]} pişti)";
            if (helpers) helpers.gameObject.SetActive(false);
            if (pauseModeLabel) pauseModeLabel.text = $"Pişti  •  {(v.pistiFour ? "4 kişi, eşli" : "2 kişi")}  •  Hedef {p.target}";
            if (pauseControls && !pauseControls.text.StartsWith("Pişti"))
                pauseControls.text =
                    "Pişti  ·  Sıra sendeyken elindeki bir karta bak ve sol tıkla; kart ortaya atılır\n" +
                    "Yerdeki üst kartla aynı sayıyı atarsan yığını alırsın  •  Vale yerdeki bütün kartları alır\n" +
                    "Yerde tek kart varken aynısını atarsan PİŞTİ: 10 puan  •  Tek Vale üstüne Vale: 20 puan\n" +
                    "As ve Vale 1, Sinek 2'li 2, Karo 10'lu 3 puan  •  En çok kartı alan taraf +3\n" +
                    "Space  ·  Kuş görünümü (fareyle karta gel, tıkla)     |     Tab  ·  Puan tablosu\n" +
                    "E  ·  Sehpa / Radyo (Çay, Sigara, Paket, Çakmak, Tespih, Çekirdek, 3D Radyo)\n" +
                    "B  ·  Çay iç / Sigara çek / Tespih çek / Çekirdek çıtlat     |     O  ·  Duman halkası     |     Q  ·  Sigara söndür / fırlat\n" +
                    "Y  ·  Radyo Paneli     |     M  ·  Kanal     |     N / →  ·  +1 dk     |     Enter  ·  Masa Sohbeti\n" +
                    "T  ·  Kahvehane ve Pişti sözleri        |        C  ·  Kamerayı ortala";
            UpdateHint(v);

            string title = p.stage == 2 ? $"Maç bitti  •  Kazanan: {SideName(p.winner)}" : p.stage == 1 ? $"{v.handNumber}. el bitti" : "PİŞTİ PUAN TABLOSU";
            var lines = new List<string> { title, "" };
            for (int side = 0; side < 2; side++)
            {
                string head = v.pistiFour ? $"{SideName(side)} ({SideMembers(side)})" : SideName(side);
                lines.Add($"{head}     Toplam {p.totals[side]} / {p.target}");
                if (p.stage != 0 && p.lastCards != null)
                    lines.Add($"   Bu el: {p.lastCards[side]} kart" + (p.lastMajority[side] > 0 ? " (+3 çok kart)" : "") +
                        $"   •   Kart puanı {p.lastCardPoints[side]}   •   Pişti {p.lastPistiPoints[side]}" +
                        $"   •   El toplamı {p.lastCardPoints[side] + p.lastPistiPoints[side] + p.lastMajority[side]}");
                else lines.Add($"   Aldığı: {p.sideCards[side]} kart   •   Pişti: {p.sidePistis[side]}");
                lines.Add("");
            }
            if (p.stage == 2 && v.stake > 0)
            {
                var myC = v.chairs[v.me];
                string netTxt = myC.matchNet > 0 ? $"+{FormatMoney(myC.matchNet)}" : $"-{FormatMoney(-myC.matchNet)}";
                lines.Add($"Bahis Sonucu: {netTxt}   •   Kasa: {FormatMoney(myC.wallet)}");
                lines.Add("");
            }
            lines.Add(p.stage == 2 ? (app.Host ? "Yeni maç için düğmeye bas" : "Kurucunun yeni maç başlatması bekleniyor")
                : p.stage == 1 ? "Yeni el birkaç saniye içinde" : "Tab'ı bırakınca masaya dönersin");
            scoreboard.text = string.Join("\n", lines);
            next.GetComponentInChildren<Text>(true).text = v.matchOver ? "Yeni Maç" : "Yeni El";
            next.gameObject.SetActive(app.Host && v.finalized);
            UpdateTurnTimerHud(v);
        }

        void BuildYazBozNotebook()
        {
            // Dark walnut clipboard backing holding the traditional ruled Turkish "Yaz-Boz Defteri" sheet.
            var boardBack = Surface(page, 0, 0, 740, 566, "2B1910FA", radius: 18, rimHex: "C8985566", shadow: true, gradient: 0.14f);
            boardBack.GetComponent<Image>().raycastTarget = true;

            // Brass clipboard clip at the top center.
            Surface(boardBack, 0, 272, 136, 22, "B8893EFF", radius: 6, rimHex: "FFE2A888", gradient: 0.25f);

            // Ruled tally paper sheet.
            var paper = Rect(boardBack, 0, -4, 704, 526);
            var paperImg = paper.gameObject.AddComponent<Image>();
            paperImg.sprite = MenuVisuals.YazBozPaperSprite();
            paperImg.color = Color.white;
            paperImg.raycastTarget = false;

            const string PenDark = "1B2438", PenBlue = "1E3A68", PenRed = "962920";
            yazBozTitle = Label(paper, "KAHVEHANE YAZ-BOZ DEFTERİ", 24, 222, 24, 620, PenDark, 34, FontStyle.Bold);
            yazBozSub = Label(paper, "", 24, 194, 14, 620, PenRed, 24, FontStyle.Bold);

            // Left margin column for hand rows ("1. El", "2. El", ...) aligned directly with yazBozScoreCols
            yazBozRowLabels = Label(paper, "", -306, 26, 15, 74, PenRed, 212, FontStyle.Bold);
            yazBozRowLabels.alignment = TextAnchor.UpperRight;
            yazBozRowLabels.lineSpacing = 1.24f;
            yazBozRowLabels.resizeTextForBestFit = true;
            yazBozRowLabels.resizeTextMinSize = 7;
            yazBozRowLabels.resizeTextMaxSize = 15;

            // Left margin column for summary rows ("TOPLAM", "SIRA", "ÖDEME", "KASA") aligned directly with yazBozSummaryCols
            yazBozSummaryLabels = Label(paper, "", -306, -124, 14, 74, PenRed, 96, FontStyle.Bold);
            yazBozSummaryLabels.alignment = TextAnchor.UpperRight;
            yazBozSummaryLabels.lineSpacing = 1.22f;
            yazBozSummaryLabels.resizeTextForBestFit = true;
            yazBozSummaryLabels.resizeTextMinSize = 10;
            yazBozSummaryLabels.resizeTextMaxSize = 14;

            // 4 dedicated aligned player score columns right of the red margin line.
            float colW = 148f;
            float firstColX = -184f;
            for (int i = 0; i < 4; i++)
            {
                float cx = firstColX + i * colW;
                yazBozNameCols[i] = Label(paper, "", cx, 152, 16, colW - 8, PenDark, 30, FontStyle.Bold);
                yazBozNameCols[i].resizeTextForBestFit = true;
                yazBozNameCols[i].resizeTextMinSize = 11;
                yazBozNameCols[i].resizeTextMaxSize = 16;

                yazBozScoreCols[i] = Label(paper, "", cx, 26, 15, colW - 10, PenBlue, 212, FontStyle.Italic);
                yazBozScoreCols[i].alignment = TextAnchor.UpperCenter;
                yazBozScoreCols[i].lineSpacing = 1.24f;
                yazBozScoreCols[i].resizeTextForBestFit = true;
                yazBozScoreCols[i].resizeTextMinSize = 7;
                yazBozScoreCols[i].resizeTextMaxSize = 15;

                yazBozSummaryCols[i] = Label(paper, "", cx, -124, 14, colW - 6, PenDark, 96, FontStyle.Bold);
                yazBozSummaryCols[i].alignment = TextAnchor.UpperCenter;
                yazBozSummaryCols[i].lineSpacing = 1.22f;
                yazBozSummaryCols[i].resizeTextForBestFit = true;
                yazBozSummaryCols[i].resizeTextMinSize = 10;
                yazBozSummaryCols[i].resizeTextMaxSize = 14;
            }

            // Ink divider line above totals & payouts
            Box(paper, 44, -74, 594, 2f, "1B2438AA");

            yazBozFooter = Label(paper, "", 24, -186, 15, 636, PenDark, 36, FontStyle.Bold);
            yazBozFooter.resizeTextForBestFit = true;
            yazBozFooter.resizeTextMinSize = 12;
            yazBozFooter.resizeTextMaxSize = 15;

            yazBozNext = Action(paper, "Yeni Maç Başlat", -230,
                () => app.link.Send(app.View != null && app.View.matchOver ? Intent.NewMatch : Intent.NewHand),
                x: 24, w: 264, bg: Pine, h: 42, accentHex: Gold, fontSize: 17);

            boardBack.gameObject.SetActive(false);
            yazBoz = boardBack;
        }

        void UpdateYazBoz(Snapshot v)
        {
            if (!yazBoz || v == null) return;
            // Defter her el sonunda açılır. Maç bitmeden sıra/ödeme satırları gösterilmez;
            // henüz K ile onaylanmamış el "geçici" satır olarak eklenir.
            bool over = v.matchOver;

            string stakeNote = v.stake > 0
                ? $"Masa Bahsi: {FormatMoney(v.stake)}   •   Toplam Pot: {FormatMoney(v.stake * 4)}"
                : "Bahissiz Dostluk Maçı";
            int completedHands = v.handScoresFlat != null ? v.handScoresFlat.Length / 4 : 0;
            bool pending = !v.finalized && v.phase == Phase.HandEnd;
            int handNo = completedHands + (pending ? 1 : 0);
            int left = Math.Max(0, v.rounds - handNo);
            yazBozSub.text = over
                ? $"{v.rounds} EL TAMAMLANDI   •   {stakeNote}"
                : $"{handNo}. EL TAMAMLANDI   •   {(left > 0 ? left + " el kaldı" : "Son el")}   •   {stakeNote}";

            int shownHands = Math.Min(completedHands, 20);
            int startHand = completedHands - shownHands;

            var rowSb = new System.Text.StringBuilder();
            for (int h = startHand; h < completedHands; h++)
                rowSb.AppendLine($"{h + 1}. El");
            if (pending || completedHands == 0) rowSb.AppendLine($"{completedHands + 1}. El" + (pending ? "*" : ""));
            yazBozRowLabels.text = rowSb.ToString().TrimEnd();

            var sumLabelSb = new System.Text.StringBuilder();
            sumLabelSb.AppendLine("TOPLAM");
            if (over) sumLabelSb.AppendLine("SIRA");
            if (over && v.stake > 0)
            {
                sumLabelSb.AppendLine("ÖDEME");
                sumLabelSb.AppendLine("KASA");
            }
            if (yazBozSummaryLabels) yazBozSummaryLabels.text = sumLabelSb.ToString().TrimEnd();

            for (int s = 0; s < 4; s++)
            {
                var c = v.chairs[s];
                string crown = over && c.matchRank == 1 ? "★ " : "";
                yazBozNameCols[s].text = crown + c.name + (!over && v.finalized == false && c.confirmed ? " (onay)" : "");
                yazBozNameCols[s].color = ColorOf(over && c.matchRank == 1 ? "962920" : "1B2438");

                var colSb = new System.Text.StringBuilder();
                for (int h = startHand; h < completedHands; h++)
                    colSb.AppendLine(v.handScoresFlat[h * 4 + s].ToString());
                if (pending || completedHands == 0) colSb.AppendLine(c.score.ToString());
                yazBozScoreCols[s].text = colSb.ToString().TrimEnd();

                string rankLabel = c.matchRank switch
                {
                    1 => "1. (Kazanan)",
                    2 => v.stake > 0 && c.matchPayout == v.stake ? "2. (İade)" : "2.",
                    3 => "3.",
                    4 => "4.",
                    _ => "-"
                };

                var sumSb = new System.Text.StringBuilder();
                sumSb.AppendLine(v.teams ? $"{c.total} (T:{c.teamTotal})" : c.total.ToString());
                if (over) sumSb.AppendLine(rankLabel);
                if (over && v.stake > 0)
                {
                    string netStr = c.matchNet > 0
                        ? $"+{FormatMoney(c.matchNet)}"
                        : c.matchNet == 0
                            ? $"İade ({FormatMoney(c.matchPayout)})"
                            : $"-{FormatMoney(-c.matchNet)}";
                    sumSb.AppendLine(netStr);
                    sumSb.AppendLine(FormatMoney(c.wallet));
                }
                yazBozSummaryCols[s].text = sumSb.ToString().TrimEnd();
                yazBozSummaryCols[s].color = ColorOf(!over ? "1B2438" : c.matchRank == 1 ? "146636" : c.matchNet < 0 ? "962920" : "1B2438");
            }

            if (over)
            {
                var winners = v.chairs.Where(c => c.matchRank == 1).Select(c => c.name).ToArray();
                string winLine = winners.Length > 0 ? "Şampiyon: " + string.Join(" & ", winners) : "Maç Tamamlandı";
                if (!app.Host) winLine += "   •   Kurucunun yeni maç başlatması bekleniyor";
                yazBozFooter.text = winLine;
            }
            else
            {
                string who = v.winner >= 0 ? v.chairs[v.winner].name + " bitirdi" : "Deste bitti";
                yazBozFooter.text = !v.finalized
                    ? $"{who}   •   * Geçici puan   •   Onaylamak için K"
                    : $"{who}   •   " + (app.Host ? "Yeni el 10 saniye içinde başlar" : "Kurucunun yeni eli başlatması bekleniyor");
            }
            if (yazBozNext)
            {
                yazBozNext.gameObject.SetActive(app.Host && v.finalized);
                yazBozNext.GetComponentInChildren<Text>(true).text = over ? "Yeni Maç Başlat" : "Yeni El";
            }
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
            else if (app.FlipProgress > .02f)
                text = $"Taş ters çevriliyor… %{Mathf.RoundToInt(app.FlipProgress * 100)}";
            else if (app.MovingMeld)
                text = "Per Taşınıyor: [Sol Tık] Masaya Bırak   •   [R] 90° Çevir   •   [Space] İptal";
            else if (!string.IsNullOrEmpty(app.HoverPrompt))
                text = app.HoverPrompt;
            else if (app.TopDown)
                text = "[Sol Tık] Al / Bırak   •   [Ctrl + Sol Tık] Per Taşı   •   [V] Yere Ser   •   [Space] Masaya Dön";
            else if (myChair.prop == PropState.CigaretteUnlit)
                text = "Sigarayı yakmak için sehpadaki çakmağa bakıp [E] tuşuna bas";
            else if (myChair.prop == PropState.CigaretteLighting)
                text = "Sigara yakılıyor…";
            else if (myChair.prop == PropState.TeaClink)
                text = "Kaşık tıngırdatılıyor… Cemal Dayı taze çay getiriyor!";
            bool show = !string.IsNullOrEmpty(text) && !resume.activeSelf && !app.RadioOpen && !app.EmoteOpen;
            hintBox.SetActive(show);
            if (show) hint.text = text;
        }

        void UpdateBubbles(Snapshot v)
        {
            if (app.board == null || page == null) return;
            var canvasRect = (RectTransform)page;
            var size = canvasRect.rect.size;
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
                b.anchoredPosition = new Vector2((vp.x - .5f) * size.x, (vp.y - .5f) * size.y + 24f);
            }

            if (cemalReplies)
                cemalReplies.gameObject.SetActive(app.CemalReplyOpen && !app.EmoteOpen && !resume.activeSelf && app.View?.phase != Phase.HandEnd);
            if (cemalBubble)
            {
                if (Time.time >= cemalBubbleUntil)
                {
                    if (cemalBubble.gameObject.activeSelf) cemalBubble.gameObject.SetActive(false);
                }
                else
                {
                    cemalBubble.gameObject.SetActive(true);
                    var vp = Camera.WorldToViewportPoint(app.board.CemalHeadWorld);
                    bool inView = vp.z > .1f && vp.x >= .06f && vp.x <= .94f && vp.y >= .08f && vp.y <= .92f;
                    cemalBubble.anchoredPosition = inView
                        ? new Vector2((vp.x - .5f) * size.x, (vp.y - .5f) * size.y + 28f)
                        : new Vector2(0f, 258f);
                }
            }
        }

        void Lock()
        {
            if (Application.isBatchMode || app.View?.phase == Phase.HandEnd || Keyboard.current?.tabKey.isPressed == true) return;
            EventSystem.current?.SetSelectedGameObject(null);
            if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
            resume.SetActive(false);
            dot.SetActive(!app.CursorFree);
            Cursor.lockState = app.CursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = app.CursorFree;
            lockedAt = Time.frameCount;
        }

        public bool Tick(Snapshot v)
        {
            bool showScores = v.phase == Phase.HandEnd || (v.IsPisti && v.finalized) || Keyboard.current?.tabKey.isPressed == true;
            bool showYazBoz = v.phase == Phase.HandEnd && yazBoz;
            scores.gameObject.SetActive(showScores && !showYazBoz);
            if (yazBoz) yazBoz.gameObject.SetActive(showYazBoz);
            bool showSettings = inGameSettingsCard && inGameSettingsCard.activeSelf && !showScores;
            if (inGameSettingsCard && showScores) inGameSettingsCard.SetActive(false);
            if (pauseCard) pauseCard.SetActive(!showScores && !showSettings);
            if (emoteWheel) emoteWheel.gameObject.SetActive(!resume.activeSelf && !showScores && app.EmoteOpen);
            bool yPressed = Keyboard.current?.yKey.wasPressedThisFrame == true;
            if (resume.activeSelf && yPressed && !showScores)
            {
                OpenRadioFromPause();
                return true;
            }
            if (radioPanel)
            {
                bool showRadio = !resume.activeSelf && !showScores && app.RadioOpen;
                if (radioPanel.gameObject.activeSelf != showRadio)
                {
                    if (showRadio)
                    {
                        var radio = app.board?.Radio;
                        radio?.RefreshChannels();
                        if (radio != null && radio.Channels.Count != builtRadioChannelCount)
                            BuildRadioPanel();
                        radioPanel.gameObject.SetActive(true);
                        RefreshRadioPanel();
                    }
                    else
                    {
                        radioPanel.gameObject.SetActive(false);
                    }
                }
                else if (showRadio && app.board?.Radio != null)
                {
                    var r = app.board.Radio;
                    if (Application.isFocused && !wasFocused)
                    {
                        r.RefreshChannels();
                        if (r.Channels.Count != builtRadioChannelCount)
                        {
                            BuildRadioPanel();
                            if (radioPanel) radioPanel.gameObject.SetActive(true);
                            RefreshRadioPanel();
                        }
                    }
                    if (radioTitle && r.ChannelIndex >= 0)
                        radioTitle.text = $"{r.CurrentFreq}  ·  {r.CurrentName}  ({r.CurrentTimeText})";
                }
            }
            wasFocused = Application.isFocused;
            bool freeCursor = app.CursorFree;
            if (dot) dot.SetActive(!resume.activeSelf && !freeCursor);
            UpdateHint(v);
            UpdateBubbles(v);
            UpdatePistiBannerAndChat();
            bool enterPressed = Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
            bool escPressed = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            if (ChatOpen)
            {
                if (escPressed) CloseChat(false);
                else if (enterPressed) CloseChat(true);
                return false;
            }
            if (enterPressed && !resume.activeSelf && !showScores && !app.RadioOpen && !app.EmoteOpen)
            {
                OpenChat();
                return false;
            }
            if (escPressed && app.RadioOpen)
            {
                CloseRadioPanel();
                return false;
            }
            if (resume.activeSelf && escPressed && !showScores)
            {
                if (inGameSettingsCard && inGameSettingsCard.activeSelf)
                {
                    prefs.Apply(true);
                    inGameSettingsCard.SetActive(false);
                    if (pauseCard) pauseCard.SetActive(true);
                    return false;
                }
                Lock();
                return false;
            }
            bool lostLock = !freeCursor && Cursor.lockState != CursorLockMode.Locked;
            if (!resume.activeSelf && (showScores || escPressed || (!app.RadioOpen && !Application.isFocused) || lostLock))
            {
                if (app.RadioOpen) app.SetRadioOpen(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                dot.SetActive(false);
                if (emoteWheel) emoteWheel.gameObject.SetActive(false);
                if (radioPanel) radioPanel.gameObject.SetActive(false);
                resume.SetActive(true);
                app.board.ClearHover();
            }
            // Never pass the click that closed the overlay through to the table.
            return !resume.activeSelf && !ChatOpen && Time.frameCount > lockedAt;
        }

        void UpdatePistiBannerAndChat()
        {
            float now = Time.unscaledTime;
            if (pistiBanner && pistiBanner.gameObject.activeSelf)
            {
                if (now >= pistiBannerUntil)
                {
                    pistiBanner.gameObject.SetActive(false);
                }
                else
                {
                    float age = now - pistiBannerStart;
                    float left = pistiBannerUntil - now;
                    float alpha = age < 0.22f ? age / 0.22f : left < 0.45f ? left / 0.45f : 1f;
                    float scale = age < 0.22f ? Mathf.Lerp(0.84f, 1.04f, age / 0.22f) : Mathf.Lerp(1.04f, 1f, Mathf.Clamp01((age - 0.22f) / 0.25f));
                    if (pistiBannerGroup) pistiBannerGroup.alpha = Mathf.Clamp01(alpha);
                    pistiBanner.localScale = new Vector3(scale, scale, 1f);
                }
            }
            if (chatLogGroup)
            {
                float targetAlpha = ChatOpen ? 1f : (chatMessages.Count > 0 && now < chatVisibleUntil
                    ? Mathf.Clamp01((chatVisibleUntil - now) / 1.5f) : 0f);
                chatLogGroup.alpha = Mathf.Lerp(chatLogGroup.alpha, targetAlpha, Mathf.Min(1f, Time.unscaledDeltaTime * 10f));
            }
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
