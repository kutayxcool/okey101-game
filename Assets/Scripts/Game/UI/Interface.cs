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
    public sealed partial class Interface
    {
        readonly Bootstrap app;
        readonly Settings prefs;
        readonly Transform canvas;
        readonly Font font;
        readonly Text toast;
        readonly MenuCameraDrift cameraDrift;
        Transform page, card, scores, preview, emoteWheel, radioPanel;
        GameObject resume, pauseCard, inGameSettingsCard, inGameControlsCard, exitConfirmPopup, hintBox, dot;
        Button menuUpdateBtn;
        Text menuUpdateText;
        MenuNotebook notebook;
        int optionsTab, gameChoiceTab;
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
        Button next, yazBozNext, yazBozConfirm, yazBozInspect, returnToScoreBtn, sortRunsBtn, sortPairsBtn, autoOpenBtn, autoLayoffBtn;
        RectTransform helpers;
        float hide;
        string rackKey;
        int points, rackPairs, unmeldedNormal, unmeldedPairs;
        bool tabPeeking, inspectingTable, prevFreeCursor;
        readonly int[] yazBozTieOrder = { 0, 1, 2, 3 };
        int yazBozTieHand = -1;

        const string Cream = "FFF2DC", MutedCream = "D7C3A5", Gold = "F5C478", SoftGold = "C89F62";
        // Oyun içi HUD paleti: koyu cam, ince açık kenar, kırık beyaz yazı ve yumuşak altın vurgu.
        const string HudGlass = "0A0E0CC4", HudGlassSoft = "0A0E0CA6", HudRim = "FFFFFF1C", HudText = "EEE9E0",
            HudMuted = "B5AEA2", HudAccent = "E9C47E";
        const string Ink = "221710", CardBg = "1D130EF6", InsetBg = "140D09EB";
        const string NotebookInk = "1B335C", NotebookDeep = "0E1F42", NotebookMuted = "524940", NotebookRed = "A8231B", NotebookGreen = "175C36";
        const string NotePaper = "EFE6D2EB", NotePaperStrong = "E5DAC2F5", NotePaperInput = "FBF8EEFA", NoteRim = "1B335C66";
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
            var t = Rect(p, x, y, width, height).gameObject.AddText();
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

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var lbl = Label(r, title, 0, 0, fontSize, w < 80 ? w - 4 : w - 24, Cream, h - 4, FontStyle.Bold);
            var shadow = lbl.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.42f);
            shadow.effectDistance = new Vector2(0f, -1f);

            var motion = r.gameObject.AddComponent<ModernButtonMotion>();
            motion.Configure(b, fill, rimImg, null, null, ColorOf(bg),
                ColorOf("FFE2B02B"), ColorOf(string.IsNullOrEmpty(accentHex) ? Gold : accentHex),
                0f, 0f);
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
            field.textComponent = Label(r, "", 0, 0, 19, width - 20, Ink, height - 4, FontStyle.Bold).Plain();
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
            inGameControlsCard = null;
            inGameFriendsCard = null;
            pauseFriendsBtn = null;
            autoLayoffBtn = null;
            yazBozConfirm = null;
            yazBozInspect = null;
            returnToScoreBtn = null;
            tabPeeking = false;
            inspectingTable = false;
            if (notebook) { UnityEngine.Object.Destroy(notebook.gameObject); notebook = null; }
            if (page) { page.gameObject.SetActive(false); UnityEngine.Object.Destroy(page.gameObject); }
            page = Rect(canvas, 0, 0, 1280, 720);
            var screen = (RectTransform)page;
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.sizeDelta = Vector2.zero;
            if (friendNotice) friendNotice.SetAsLastSibling();
            toast.transform.parent.SetAsLastSibling();
            CareerOrder();
        }

        string PlayerBalanceText =>
            $"Kasa: {FormatMoney((int)Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? StakeLedger.DefaultStartingWallet))}";

        Text NoteLabel(Transform p, string text, float x, float y, int size, float width = 560,
            string color = NotebookInk, float height = 42, FontStyle style = FontStyle.Normal,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Rect(p, x, y, width, height).gameObject.AddText();
            t.font = MenuNotebook.HandFont;
            t.text = text;
            t.color = ColorOf(color);
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        void NoteRule(Transform p, float y, float width = 540, string hex = "1B335C38")
        {
            Box(p, 0, y, width, 1.8f, hex);
        }

        Button NoteButton(Transform parent, string title, float y, Action click, float x = 0,
            float w = 520, float h = 50, string inkHex = NotebookDeep, int fontSize = 24,
            bool stamped = false, string rimHex = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var r = Rect(parent, x, y, w, h);
            var bg = r.gameObject.AddComponent<Image>();
            bg.sprite = MenuVisuals.RoundedFill(8, 0f);
            bg.type = Image.Type.Sliced;
            bg.color = Color.clear;
            bg.raycastTarget = true;

            Image rimImg = null;
            Color? restRimColor = null;
            if (stamped)
            {
                var rimRect = Rect(r, 0, 0, 0, 0);
                rimRect.anchorMin = Vector2.zero;
                rimRect.anchorMax = Vector2.one;
                rimImg = rimRect.gameObject.AddComponent<Image>();
                rimImg.sprite = MenuVisuals.RoundedRim(10, 2.0f);
                rimImg.type = Image.Type.Sliced;
                restRimColor = ColorOf(rimHex ?? (inkHex + "AA"));
                rimImg.color = restRimColor.Value;
                rimImg.raycastTarget = false;
            }

            Image underline = null;
            if (!stamped)
            {
                var ulRect = Rect(r, 0, -h * 0.40f, w * 0.72f, 2.4f);
                underline = ulRect.gameObject.AddComponent<Image>();
                underline.sprite = MenuNotebook.WhiteSprite;
                underline.type = Image.Type.Filled;
                underline.fillMethod = Image.FillMethod.Horizontal;
                underline.fillAmount = 0f;
                underline.color = Color.clear;
                underline.raycastTarget = false;
            }

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var lbl = NoteLabel(r, title, 0, 0, fontSize, w - 16f, inkHex, h - 4f, FontStyle.Bold, align);
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = Mathf.Max(15, fontSize - 6);
            lbl.resizeTextMaxSize = fontSize;

            var hover = r.gameObject.AddComponent<NotebookInkHover>();
            Color hoverInk = inkHex == NotebookRed ? ColorOf("7D1610") : ColorOf(NotebookRed);
            hover.Configure(b, lbl, bg, underline, rimImg, ColorOf(inkHex), hoverInk, restRimColor, hoverInk);
            return b;
        }

        Button NoteCircleButton(Transform parent, string glyph, float x, float y, Action click,
            string inkHex = NotebookInk, float diameter = 40f, int fontSize = 24)
        {
            var r = Rect(parent, x, y, diameter, diameter);
            var bg = r.gameObject.AddComponent<Image>();
            bg.sprite = MenuVisuals.RoundedFill(20, 0f);
            bg.type = Image.Type.Sliced;
            bg.color = Color.clear;
            bg.raycastTarget = true;

            var ringRect = Rect(r, 0, 0, diameter, diameter);
            var ring = ringRect.gameObject.AddComponent<Image>();
            ring.sprite = MenuNotebook.RingSprite;
            ring.color = ColorOf(inkHex + "CC");
            ring.raycastTarget = false;

            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => click());

            var lbl = NoteLabel(r, glyph, 0, 1, fontSize, diameter, inkHex, diameter, FontStyle.Bold);
            var hover = r.gameObject.AddComponent<NotebookInkHover>();
            hover.Configure(b, lbl, bg, null, ring, ColorOf(inkHex), ColorOf(NotebookRed), ColorOf(inkHex + "CC"), ColorOf(NotebookRed));
            return b;
        }

        Button NoteToggle(Transform parent, Func<string> title, Func<bool> active, float y, Action change,
            float x = 0, float w = 266, float h = 46, int fontSize = 21)
        {
            bool initOn = active();
            Button btn = null;
            void RefreshStyle()
            {
                if (!btn) return;
                bool on = active();
                var txt = btn.GetComponentInChildren<Text>();
                if (txt) txt.text = (on ? "☑  " : "☐  ") + title();
                var hover = btn.GetComponent<NotebookInkHover>();
                if (hover) hover.SetRestInk(ColorOf(on ? NotebookGreen : NotebookInk));
            }
            btn = NoteButton(parent, (initOn ? "☑  " : "☐  ") + title(), y, () =>
            {
                change();
                RefreshStyle();
            }, x: x, w: w, h: h, inkHex: initOn ? NotebookGreen : NotebookInk, fontSize: fontSize,
                stamped: false, align: TextAnchor.MiddleLeft);
            return btn;
        }

        InputField NoteField(string value, float y, float width = 520, float x = 0, int charLimit = 18,
            float height = 48, bool password = false, string placeholderText = "")
        {
            var r = Rect(card, x, y, width, height);
            var hit = r.gameObject.AddComponent<Image>();
            hit.color = new Color(0.76f, 0.68f, 0.50f, 0.06f);
            hit.raycastTarget = true;

            // Simple clean ink underline beneath the typed value (no bulky box).
            var line = Rect(r, 0, -height * 0.44f, width, 2.4f).gameObject.AddComponent<Image>();
            line.sprite = MenuNotebook.WhiteSprite;
            line.color = ColorOf("1B335CAA");
            line.raycastTarget = false;

            var field = r.gameObject.AddComponent<InputField>();
            field.targetGraphic = hit;
            var txt = NoteLabel(r, "", 0, 2, 24, width - 16f, NotebookDeep, height - 6f, FontStyle.Bold);
            field.textComponent = txt.Plain();
            if (!string.IsNullOrEmpty(placeholderText))
            {
                var ph = NoteLabel(r, placeholderText, 0, 2, 18, width - 16f, NotebookMuted, height - 6f, FontStyle.Italic);
                field.placeholder = ph;
            }
            field.characterLimit = charLimit;
            if (password) field.contentType = InputField.ContentType.Password;
            field.text = value ?? string.Empty;
            return field;
        }

        Slider NoteSlider(Transform parent, string title, float x, float y, float w, float h,
            float min, float max, float initial, bool wholeNumbers, Func<float, string> formatValue,
            Action<float> onChanged, string fillHex = "1B4D7A")
        {
            // Transparent row sitting directly on the lined notebook paper (no surrounding card/box).
            var row = Rect(parent, x, y, w, h);

            NoteLabel(row, title, 0, h * 0.22f, 21, w - 8f, NotebookDeep, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            var valueLbl = NoteLabel(row, "", 0, h * 0.22f, 21, w - 8f, NotebookRed, 28, FontStyle.Bold, TextAnchor.MiddleRight);

            var sliderRoot = Rect(row, 0, -h * 0.24f, w - 12f, 20f);
            var hitImg = sliderRoot.gameObject.AddComponent<Image>();
            hitImg.color = Color.clear;
            hitImg.raycastTarget = true;

            var track = Rect(sliderRoot, 0, 0, 0, 4f);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, 4f);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.sprite = MenuNotebook.WhiteSprite;
            trackImg.color = ColorOf("1B335C44");
            trackImg.raycastTarget = false;

            var fillArea = Rect(sliderRoot, 0, 0, 0, 4f);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 4f);

            var fill = Rect(fillArea, 0, 0, 0, 0);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.sizeDelta = Vector2.zero;
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = MenuNotebook.WhiteSprite;
            fillImg.color = ColorOf(fillHex);
            fillImg.raycastTarget = false;

            var handleArea = Rect(sliderRoot, 0, 0, 0, 18f);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.sizeDelta = new Vector2(-18f, 18f);

            var handle = Surface(handleArea, 0, 0, 18f, 0f, NotebookRed, radius: 9, rimHex: "FBF8EEDD", shadow: false, gradient: 0.10f);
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

        void NotebookPanel(string title, string subtitle, Action onBack)
        {
            EnsureMenuPreview();
            if (cameraDrift) cameraDrift.Focused = true;
            app.MenuMusic?.SetMenuActive(true);
            Clear();
            notebook = MenuNotebook.CreatePage(preview, Camera, title, PlayerBalanceText, onBack);
            card = notebook.ContentRoot;
            RefreshNotebookFooter();
            if (!string.IsNullOrEmpty(subtitle))
                NoteLabel(card, subtitle, 0, 294, 20, 560, NotebookMuted, 30, FontStyle.Bold);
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

        /// <summary>Paneli yana alır; açılış kayması yeni yerinde biter.</summary>
        void PanelAt(float x)
        {
            ((RectTransform)card).anchoredPosition = new Vector2(x, 0);
            card.GetComponent<MenuPageEntrance>().Play(0.30f, 14f);
        }

        string CurrentVersionTag =>
            app.Updater != null ? app.Updater.CurrentVersion.ToTagString() : "v" + Application.version;

        void EnsureMenuPreview()
        {
            if (!preview)
            {
                preview = Shapes.Root(null, "Kahvehane");
                Room.Build(preview, prefs.rules.Map, prefs.rules.TableSpot);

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
            if (mobile) mobile.App.Say($"{friend.name}: {detail}");
            friendNoticeUntil = Time.unscaledTime + 6.5f;
            box.gameObject.SetActive(!finale);
            app.StartCoroutine(HideFriendNotice());
        }

        System.Collections.IEnumerator HideFriendNotice()
        {
            var target = friendNotice;
            yield return new WaitUntil(() => !finale && Time.unscaledTime >= friendNoticeUntil || !target);
            if (target && target == friendNotice)
            {
                target.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(target.gameObject);
                friendNotice = null;
            }
        }

        public void Menu()
        {
            invitingFriendsInLobby = false;
            app.Messaging?.SetActivePeer(null);
            CloseShowcase();
            if (!Application.isBatchMode && app.Stats != null && app.Stats.ClaimDaily(DateTime.Today))
                Toast($"Günlük bedava fiş: +{CasinoHost.Money(PlayerStats.DailyChips)}");
            app.Friends?.BeginIfIdle(prefs.name);
            EnsureMenuPreview();
            if (cameraDrift) cameraDrift.Focused = false;
            app.MenuMusic?.SetMenuActive(true);
            Clear();

            // Ana menü masanın ortasındaki yaz-boz defteridir (MenuNotebook).
            int requests = Math.Max(DebugFriendBadge, app.Friends != null ? app.Friends.Incoming().Count : 0);
            int unreadMsgs = app.Messaging?.TotalUnreadCount ?? 0;
            var entries = new List<MenuNotebook.Entry>
            {
                new() { Text = "Klasik Oyunlar", Act = ClassicGamesMenu },
                new() { Text = "Arkadaşlar", Badge = requests + unreadMsgs, Act = FriendsPage },
                new() { Text = "Şans Cebimde", Act = MobileGames },
                new() { Text = "Karakterim", Act = CharacterPage },
                new() { Text = "Ayarlar", Act = () => Options(0) },
                new() { Text = "Evim", Act = () => EnterHouse() },
                new() { Text = "Kariyer", Act = CareerPage },
                new() { Text = "Oyundan Ayrıl", Danger = true, Act = ToggleExitConfirm },
            };
            notebook = MenuNotebook.Create(preview, Camera, prefs.name, ProfilePage, entries, PlayerBalanceText);
            notebook.AddCornerMusicToggle(prefs.menuMusic, () =>
            {
                prefs.menuMusic = !prefs.menuMusic;
                prefs.Apply(true);
                app.MenuMusic?.SetEnabled(prefs.menuMusic);
                return prefs.menuMusic;
            });
            RefreshNotebookFooter();

            // Defterdeki "Oyundan Ayrıl" satırına tıklanınca çıkan onay penceresi.
            BuildExitConfirmPopover();
        }

        void BuildExitConfirmPopover()
        {
            var dim = Box(page, 0, 0, 0, 0, "0A070599");
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.GetComponent<Image>().raycastTarget = true;

            var pop = Surface(dim, 0, 0, 300, 146, "16100DF8", radius: 16, rimHex: "F5C478AA", shadow: true, gradient: 0.10f);
            pop.GetComponent<Image>().raycastTarget = true;
            Label(pop, "Oyundan Ayrıl", 0, 42, 18, 260, Gold, 28, FontStyle.Bold);
            Label(pop, "Emin misiniz?", 0, 12, 15, 260, Cream, 24);
            Action(pop, "Evet", -36, () => Application.Quit(), x: -64, w: 112, bg: Crimson, h: 38, accentHex: "FF9E94", fontSize: 15);
            Action(pop, "Hayır", -36, CloseExitConfirm, x: 64, w: 112, bg: Walnut, h: 38, accentHex: SoftGold, fontSize: 15);
            dim.gameObject.SetActive(false);
            exitConfirmPopup = dim.gameObject;
        }

        void CloseExitConfirm()
        {
            if (exitConfirmPopup) exitConfirmPopup.SetActive(false);
            notebook?.ResetSelection();
            EventSystem.current?.SetSelectedGameObject(null);
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void ToggleExitConfirm()
        {
            if (!exitConfirmPopup) return;
            bool nextState = !exitConfirmPopup.activeSelf;
            if (!nextState) { CloseExitConfirm(); return; }
            exitConfirmPopup.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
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

            NoteLabel(card, $"{prefs.name}   ·   {avatar}", 0, 240, 28, 560, NotebookDeep, 38, FontStyle.Bold);
            NoteLabel(card, $"Toplam {app.Stats?.TotalMatches ?? 0} maç   ·   {app.Stats?.TotalWins ?? 0} galibiyet   ·   Başarı %{app.Stats?.WinRatePercent ?? 0}",
                0, 198, 20, 560, NotebookGreen, 30, FontStyle.Bold);
            NoteRule(card, 174, 560, "A8231B55");

            void LedgerRow(float y, string label, string value, string valHex = NotebookDeep)
            {
                NoteLabel(card, label, -12, y, 22, 536, NotebookInk, 36, FontStyle.Normal, TextAnchor.MiddleLeft);
                NoteLabel(card, value, 12, y, 25, 536, valHex, 36, FontStyle.Bold, TextAnchor.MiddleRight);
                NoteRule(card, y - 24, 560, "1B335C24");
            }

            LedgerRow(134, "Okey 101  (Maç / Galibiyet)", $"{s.okeyMatches}  /  {s.okeyWins}", NotebookDeep);
            LedgerRow(84,  "Okey 101  (El / En İyi Açılış)", $"{s.okeyHands}  /  {s.bestOpenPoints}", NotebookGreen);
            LedgerRow(34,  "Pişti  (Maç / Galibiyet)", $"{s.pistiMatches}  /  {s.pistiWins}", NotebookDeep);
            LedgerRow(-16, "Pişti  (Normal / Vale Piştisi)", $"{s.pistiCount}  /  {s.jackPistiCount}", NotebookRed);
            LedgerRow(-66, "Türk Daması  (Maç / Gal. / Ber.)", $"{s.damaMatches}  /  {s.damaWins}  /  {s.damaDraws}", NotebookDeep);

            string netStr = s.netEarnings == 0 ? "$0"
                : s.netEarnings > 0 ? $"+${s.netEarnings:N0}" : $"-${-s.netEarnings:N0}";
            string netCol = s.netEarnings > 0 ? NotebookGreen : s.netEarnings < 0 ? NotebookRed : NotebookDeep;
            LedgerRow(-116, "Toplam Bahis Net Kâr / Zarar", netStr, netCol);
            LedgerRow(-166, "Güncel Kasa Bakiyesi", FormatMoney((int)Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? StakeLedger.DefaultStartingWallet)), NotebookGreen);

            bool armedReset = false;
            Button resetBtn = null;
            resetBtn = NoteButton(card, "İstatistikleri Sıfırla", -232, () =>
            {
                if (!armedReset)
                {
                    armedReset = true;
                    resetBtn.GetComponentInChildren<Text>().text = "Emin misin? Tekrar tıkla";
                    return;
                }
                app.Stats?.Reset();
                Toast("İstatistiklerin sıfırlandı.");
                ProfilePage();
            }, x: 0, w: 360, h: 48, inkHex: NotebookRed, fontSize: 21, stamped: true, rimHex: "A8231B88");
        }

        // Arkadaşlar: kendi kodun, kodla ekleme, gelen/giden istekler, çevrimiçi durumu ve son görülme.
        void FriendsPage()
        {
            NotebookPanel("Arkadaşlar", "KODLA ARKADAŞ EKLE", Menu);
            var hub = app.Friends;
            if (hub != null && hub.Status != FriendsHub.State.Starting && hub.Status != FriendsHub.State.Ready) hub.Begin(prefs.name);

            NoteLabel(card, "Senin kodun:", -198, 240, 22, 160, NotebookMuted, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            var myCode = NoteLabel(card, "", 10, 240, 26, 250, NotebookRed, 36, FontStyle.Bold, TextAnchor.MiddleCenter);
            NoteButton(card, "Kopyala", 240, () =>
            {
                if (string.IsNullOrEmpty(hub?.MyCode)) return;
                GUIUtility.systemCopyBuffer = hub.MyCode;
                Toast("Kodun kopyalandı. Arkadaşına gönder.");
            }, x: 212, w: 128, h: 42, inkHex: NotebookInk, fontSize: 19);

            var input = NoteField("", 180, 386, -86, charLimit: 60, height: 48, placeholderText: "Arkadaşının kodu (Ad#1234)");
            NoteButton(card, "İstek Gönder", 180, async () =>
            {
                if (hub == null) return;
                string error = await hub.Add(input.text);
                if (error != null) { Toast(error); return; }
                input.text = "";
                Toast("Arkadaşlık isteği gönderildi.");
            }, x: 196, w: 160, h: 48, inkHex: NotebookGreen, fontSize: 20, stamped: true, rimHex: "175C3688");

            var info = NoteLabel(card, "", 0, 128, 19, 550, NotebookInk, 30, FontStyle.Bold);
            NoteRule(card, 108, 560);
            Transform list = null;
            int pageIndex = 0;
            Button prev = null, next = null;
            const int perPage = 5;

            void Render()
            {
                if (!card) return;
                myCode.text = hub?.MyCode ?? (hub?.Status == FriendsHub.State.Failed ? "—" : "alınıyor...");
                if (list) { list.gameObject.SetActive(false); UnityEngine.Object.Destroy(list.gameObject); }
                list = Rect(card, 0, -68, 560, 320);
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
                info.text = rows.Count == 0 ? "Henüz arkadaşın yok. Kodunu paylaş veya arkadaşının kodunu yaz."
                    : $"Arkadaş: {friends.Count}   ·   Çevrimiçi: {friends.Count(f => f.online)}";
                int pages = Mathf.Max(1, (rows.Count + perPage - 1) / perPage);
                pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
                prev.gameObject.SetActive(pages > 1);
                next.gameObject.SetActive(pages > 1);
                var shown = rows.Skip(pageIndex * perPage).Take(perPage).ToList();
                for (int i = 0; i < shown.Count; i++)
                    FriendRow(list, 126 - i * 58, shown[i].v, shown[i].kind, hub);
            }

            prev = NoteButton(card, "◀", -262, () => { pageIndex--; Render(); }, x: -236, w: 56, h: 42, inkHex: NotebookInk, fontSize: 20);
            next = NoteButton(card, "▶", -262, () => { pageIndex++; Render(); }, x: -168, w: 56, h: 42, inkHex: NotebookInk, fontSize: 20);
            NoteButton(card, "↻  Listeyi Yenile", -262, async () =>
            {
                if (hub == null) return;
                if (hub.Status != FriendsHub.State.Ready) { hub.Begin(prefs.name); return; }
                string error = await hub.Refresh();
                if (error != null) Toast(error);
            }, x: 162, w: 224, h: 44, inkHex: NotebookInk, fontSize: 20);

            Render();
            var updater = card.gameObject.AddComponent<FriendsPageUpdater>();
            updater.Init(hub, Render, app.Messaging);
        }

        void FriendRow(Transform parent, float y, FriendView v, int kind, FriendsHub hub)
        {
            var row = Rect(parent, 0, y, 556, 52);
            NoteRule(row, -25, 556, "1B335C22");
            string dotColor = kind == 0 ? "C47D18" : kind == 2 ? NotebookMuted : v.online ? NotebookGreen : "8A7F73";
            NoteLabel(row, "●", -262, 0, 18, 26, dotColor, 34);
            string sub = kind == 0 ? "arkadaşlık isteği gönderdi" : kind == 2 ? "istek gönderildi"
                : v.online ? "çevrimiçi · " + v.status + (string.IsNullOrEmpty(v.code) ? "" : " · " + v.code) : v.lastSeen;
            string previewLine = kind == 1 ? app.Messaging?.LastPreview(v.id) : null;
            if (!string.IsNullOrEmpty(previewLine)) sub = previewLine;
            if (kind == 1)
            {
                // Arkadaşın adına/bilgi alanına tıklayarak canlı profilini (istatistik, para, arkadaş sayısı) aç.
                var profBtn = NoteButton(row, v.name, 11, () => FriendProfilePage(v),
                    x: -102, w: 274, h: 28, inkHex: NotebookDeep, fontSize: 21, stamped: false, align: TextAnchor.MiddleLeft);
                var subArea = Rect(row, -104, -12, 276, 22);
                var subHit = subArea.gameObject.AddComponent<Image>();
                subHit.color = Color.clear;
                subHit.raycastTarget = true;
                var subClick = subArea.gameObject.AddComponent<Button>();
                subClick.targetGraphic = subHit;
                subClick.transition = Selectable.Transition.None;
                subClick.onClick.AddListener(() => FriendProfilePage(v));
                NoteLabel(subArea, sub, 0, 0, 14, 276, v.online ? NotebookGreen : NotebookMuted, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            else
            {
                NoteLabel(row, v.name, -74, 11, 21, 330, NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(row, sub, -104, -12, 14, 276, v.online ? NotebookGreen : NotebookMuted, 22, FontStyle.Normal, TextAnchor.MiddleLeft);
            }

            async void Do(Func<System.Threading.Tasks.Task<string>> action, string done)
            {
                string error = await action();
                Toast(error ?? done);
            }
            if (kind == 0)
            {
                NoteButton(row, "Kabul", 0, () => Do(() => hub.Accept(v.id), "Artık arkadaşsınız."), x: 146, w: 92, h: 36, inkHex: NotebookGreen, fontSize: 18);
                NoteButton(row, "Reddet", 0, () => Do(() => hub.Decline(v.id), "İstek reddedildi."), x: 234, w: 78, h: 36, inkHex: NotebookRed, fontSize: 17);
            }
            else if (kind == 2)
                NoteButton(row, "İptal", 0, () => Do(() => hub.Cancel(v.id), "İstek geri çekildi."), x: 226, w: 86, h: 36, inkHex: NotebookMuted, fontSize: 18);
            else
            {
                int unread = app.Messaging?.UnreadCount(v.id) ?? 0;
                bool canJoin = v.online && !string.IsNullOrEmpty(v.code);
                if (canJoin)
                    NoteButton(row, "Katıl", 0, () => app.ConnectOnline(false, v.code), x: 64, w: 72, h: 36, inkHex: NotebookGreen, fontSize: 16);
                string msgLbl = unread > 0 ? $"✉ ({unread})" : "✉ Mesaj";
                NoteButton(row, msgLbl, 0, () => FriendChatPage(v),
                    x: canJoin ? 150 : 138, w: canJoin ? 94 : 108, h: 36,
                    inkHex: unread > 0 ? NotebookRed : NotebookDeep, fontSize: 16, stamped: unread > 0, rimHex: "A8231B88");
                Button remove = null;
                bool armed = false;
                remove = NoteButton(row, "Sil", 0, () =>
                {
                    if (!armed) { armed = true; remove.GetComponentInChildren<Text>().text = "Emin?"; return; }
                    Do(() => hub.Remove(v.id), "Arkadaşlıktan çıkarıldı.");
                }, x: 238, w: 68, h: 36, inkHex: NotebookRed, fontSize: 16);
            }
        }

        // Masa kurarken önce oyun seçilir: 4 ferah defter sekmesi (Kahvehane | Salon | Eğlence | Kumar).
        internal void OpenGameChoice() => GameChoice(false);

        void GameChoice(bool online)
        {
            Action back = () => { if (online) OnlineMenu(); else LanMenu(); };
            NotebookPanel("Hangi Oyun?", online ? "ONLINE MASA" : "YEREL AĞ MASASI", back);

            var sections = new (string tab, string note, (string title, string sub, int game)[] games, string ink)[]
            {
                ("Kahvehane", "Okey 101, Pişti ve klasik kahvehane kart oyunları", new[]
                {
                    ("◆  Okey 101", "Klasik 101 veya serbest masa", RoomRules.Okey),
                    ("♠  Pişti", "2 ya da 4 kişi, hızlı kart", RoomRules.Pisti),
                    ("♥  Batak", "4 çeşit, ihaleli koz oyunu", RoomRules.Batak),
                    ("♛  King", "20 el, ceza ve koz seçimi", RoomRules.King),
                    ("7  Pis Yedili", "101 puanda elenir", RoomRules.PisYedili),
                    ("♦  Konken", "51 ile açılan klasik kart", RoomRules.Konken),
                }, NotebookGreen),
                ("Salon", "Zar, tahta, dart ve bilardo oyunları", new[]
                {
                    ("⚀  Büyük Zar", "En büyük zarı atan alır", RoomRules.BuyukZar),
                    ("⚅  Barbut", "6-6 kazanır, 1-1 yanar", RoomRules.Barbut),
                    ("◐  Tavla", "2 kişi, mars iki kat", RoomRules.Tavla),
                    ("♚  Satranç", "2 kişi, 10 dakika", RoomRules.Satranc),
                    ("⛂  Türk Daması", "2 kişi, klasik dama", RoomRules.Dama),
                    ("◎  Dart", "501 / 301, çiftle biter", RoomRules.Dart),
                    ("⑧  Bilardo", "Sekiz top ya da üç bant", RoomRules.Bilardo),
                }, NotebookDeep),
                ("Eğlence", "Kalabalık masa ve parti oyunları", new[]
                {
                    ("●  Tombala", "6 kişi, 90 taş", RoomRules.Tombala),
                    ("◆  Kızma Birader", "4 kişi, tek zar", RoomRules.KizmaBirader),
                    ("♠  Blöf", "Kapalı at, inandır", RoomRules.Blof),
                    ("★  Bilek Güreşi", "2 kişi, 3 raunt", RoomRules.BilekGuresi),
                    ("⚓  Amiral Battı", "2 kişi, gizli gemiler", RoomRules.AmiralBatti),
                }, NotebookGreen),
                ("Kumar", "Yüksek bahisli salon masaları", new[]
                {
                    ("♣  Yirmibir", "Krupiyeye karşı 21 (Blackjack)", RoomRules.Blackjack),
                    ("♠  Poker", "Texas Hold'em, 2–6 kişi", RoomRules.Poker),
                    ("◉  Rulet", "Tek sıfırlı çark, çoklu bahis", RoomRules.Roulette),
                }, NotebookRed),
            };

            gameChoiceTab = Mathf.Clamp(gameChoiceTab, 0, sections.Length - 1);
            for (int i = 0; i < sections.Length; i++)
            {
                int idx = i;
                bool active = gameChoiceTab == idx;
                NoteButton(card, sections[i].tab, 248, () =>
                {
                    gameChoiceTab = idx;
                    GameChoice(online);
                }, x: -207f + i * 138f, w: 132, h: 44,
                    inkHex: active ? NotebookRed : NotebookInk, fontSize: 20,
                    stamped: active, rimHex: active ? "A8231B88" : null);
            }
            NoteRule(card, 214, 556);

            var sec = sections[gameChoiceTab];
            NoteLabel(card, sec.note, 0, 190, 17, 550, NotebookMuted, 26, FontStyle.Italic);

            if (sec.games.Length > 3)
            {
                float rowStep = sec.games.Length >= 7 ? 90f : 104f;
                for (int i = 0; i < sec.games.Length; i++)
                {
                    var g = sec.games[i];
                    int row = i / 2;
                    bool lastSingle = i == sec.games.Length - 1 && sec.games.Length % 2 == 1;
                    float x = lastSingle ? 0f : (i % 2 == 0 ? -142f : 142f);
                    float w = lastSingle ? 340f : 268f;
                    float y = 136f - row * rowStep;
                    NoteButton(card, g.title, y, () => { prefs.rules.Game = g.game; Connection(true, online); },
                        x: x, w: w, h: 46, inkHex: sec.ink, fontSize: 22, stamped: true, rimHex: sec.ink + "66");
                    NoteLabel(card, g.sub, x, y - 32f, 14, w, NotebookMuted, 22);
                    if (i % 2 == 1 && !lastSingle) NoteRule(card, y - 46f, 548, "1B335C1E");
                }
            }
            else
            {
                for (int i = 0; i < sec.games.Length; i++)
                {
                    var g = sec.games[i];
                    float y = 120f - i * 114f;
                    NoteButton(card, g.title, y, () => { prefs.rules.Game = g.game; Connection(true, online); },
                        x: 0, w: 460, h: 56, inkHex: sec.ink, fontSize: 27, stamped: true, rimHex: sec.ink + "77");
                    NoteLabel(card, g.sub, 0, y - 40f, 17, 480, NotebookMuted, 26);
                    if (i < sec.games.Length - 1) NoteRule(card, y - 62f, 520, "1B335C22");
                }
            }
        }

        // Klasik Oyunlar: tek çatı altında Yerel Ağ (LAN) ve Online (Masa Kodu) seçenekleri.
        void ClassicGamesMenu()
        {
            NotebookPanel("Klasik Oyunlar", "YEREL AĞ  ·  ONLİNE", Menu);
            NoteLabel(card, "Okey 101, Pişti, Dama, kart, zar ve kumar masalarına buradan gir.", 0, 232, 20, 560, NotebookInk, 34, FontStyle.Bold);
            NoteRule(card, 204, 540);

            NoteButton(card, "◆   Online (Masa Kodu)", 116, OnlineMenu,
                x: 0, w: 480, h: 66, inkHex: NotebookGreen, fontSize: 30, stamped: true, rimHex: "175C3699");
            NoteLabel(card, "Port açmadan internet üzerinden masa kur veya oda koduyla katıl", 0, 62, 17, 530, NotebookMuted, 28);

            NoteButton(card, "◈   Yerel Ağ (LAN)", -36, LanMenu,
                x: 0, w: 480, h: 66, inkHex: NotebookDeep, fontSize: 30, stamped: true, rimHex: "1B335C99");
            NoteLabel(card, "Aynı Wi-Fi veya yerel ağdaki arkadaşlarınla IP üzerinden oyna", 0, -90, 17, 530, NotebookMuted, 28);

            NoteLabel(card, "Tek kişilik oynamak için masa kurup doğrudan Başlat'a basabilirsin (botlar doldurur).", 0, -182, 16, 548, NotebookMuted, 32, FontStyle.Italic);
        }

        // Yerel ağ: masa kurma ve IP ile katılma tek menüde.
        void LanMenu()
        {
            NotebookPanel("Yerel Ağ", "AYNI AĞDA OYNA", ClassicGamesMenu);
            NoteLabel(card, "Aynı Wi-Fi veya kablolu ağdaki arkadaşlarınla oyna.", 0, 232, 21, 560, NotebookInk, 34, FontStyle.Bold);
            NoteRule(card, 204, 540);

            NoteButton(card, "◆   Masa Kur", 116, () => GameChoice(false),
                x: 0, w: 480, h: 66, inkHex: NotebookGreen, fontSize: 32, stamped: true, rimHex: "175C3699");
            NoteLabel(card, "Kuralları, haritayı, masayı ve bahsi belirleyip oyunu aç", 0, 62, 18, 520, NotebookMuted, 28);

            NoteButton(card, "◈   Masaya Katıl", -36, () => Connection(false),
                x: 0, w: 480, h: 66, inkHex: NotebookDeep, fontSize: 32, stamped: true, rimHex: "1B335C99");
            NoteLabel(card, "Kuran arkadaşının IP adresini yazarak masaya otur", 0, -90, 18, 520, NotebookMuted, 28);

            NoteLabel(card, "Not: IP adresi masayı kuran kişinin bekleme odasında görünür.", 0, -182, 17, 540, NotebookMuted, 28, FontStyle.Italic);
        }

        public void OnlineMenu()
        {
            NotebookPanel("Online Masa", "MASA KODU  ·  UNITY RELAY", ClassicGamesMenu);
            NoteLabel(card, "Port açmadan, VPN olmadan arkadaşlarınla internetten oyna.", 0, 224, 20, 560, NotebookInk, 32, FontStyle.Bold);
            NoteRule(card, 194, 540);

            NoteButton(card, "◆   Masa Kur (Oyunu Seç)", 122, () => GameChoice(true),
                x: 0, w: 500, h: 64, inkHex: NotebookGreen, fontSize: 28, stamped: true, rimHex: "175C3699");
            NoteLabel(card, "Oyununu ve kurallarını seçip arkadaşlarına vereceğin oda kodunu oluştur", 0, 68, 16, 540, NotebookMuted, 26);

            NoteRule(card, 22, 540, "A8231B44");
            NoteLabel(card, "veya mevcut bir masaya katıl", 0, -6, 20, 440, NotebookRed, 28, FontStyle.Bold);

            NoteLabel(card, "Masa Kodu", 0, -52, 22, 520, NotebookInk, 30, FontStyle.Bold);
            var code = NoteField("", -106, 420, 0, charLimit: 12, height: 58, placeholderText: "Örn. K7M2P9");
            code.textComponent.fontSize = 30;
            code.onValueChanged.AddListener(t =>
            {
                string n = RelayConnector.NormalizeCode(t);
                if (n != t) code.SetTextWithoutNotify(n);
            });
            NoteButton(card, "❂   Masaya Katıl", -186, () => app.ConnectOnline(false, code.text),
                x: 0, w: 500, h: 60, inkHex: NotebookDeep, fontSize: 27, stamped: true, rimHex: "1B335C99");
        }

        static bool HasRuleSets(int game) => game is RoomRules.Okey or RoomRules.PisYedili;

        static string RuleSetSummary(int game, bool house) => game == RoomRules.PisYedili
            ? house ? "Ev kuralları: yalnızca 8 atlatır, As sıradan bir karttır." : "Yaygın kurallar: 8 ve As sıradakini atlatır."
            : house ? "Ev kuralları: işlek cezası yalnızca sıradakinin perine bakar, bitiş katlamaz."
                : "Yaygın kurallar: masadaki her pere işleyen taş cezalı, okeyle ve elden bitiş iki kat.";

        internal void OpenRoomSetup() => Connection(true); // menü görüntüsü alan geliştirici testi

        void Connection(bool host, bool online = false)
        {
            bool pistiHost = host && prefs.rules.Game == RoomRules.Pisti;
            bool damaHost = host && prefs.rules.Game == RoomRules.Dama;
            bool casinoHost = host && prefs.rules.IsCasino;
            bool parlorHost = host && prefs.rules.IsParlor;
            Action back = () => { if (host) GameChoice(online); else if (online) OnlineMenu(); else LanMenu(); };
            string gameName = RoomRules.GameNames[prefs.rules.Game];
            NotebookPanel(online ? (host && prefs.rules.Game != RoomRules.Okey ? "Online " + gameName : "Online Kur")
                : host ? (prefs.rules.Game != RoomRules.Okey ? gameName + " Kur" : "Oyun Kur") : "Oyuna Bağlan", null, back);

            if (online)
                NoteLabel(card, "Masa kodu kurulumdan sonra bekleme odasında görünür.", 0, 270, 19, 550, NotebookMuted, 30, FontStyle.Bold);
            else if (host)
                NoteLabel(card, "Yerel ağda (LAN) arkadaşların IP adresinle masaya katılabilir.", 0, 270, 19, 550, NotebookMuted, 30, FontStyle.Bold);
            else
                NoteLabel(card, "Sunucu IPv4 Adresi", 0, 220, 22, 540, NotebookInk, 34, FontStyle.Bold);

            var ip = host ? null : NoteField(prefs.address, 156, 440, 0, height: 52);
            InputField port = null;

            if (host)
            {
                var rules = prefs.rules;
                rules.Rounds = Mathf.Clamp(rules.Rounds, 1, RoomRules.MaxRounds);
                Button partner = null;
                void RefreshPartner()
                {
                    if (partner) partner.gameObject.SetActive(rules.Teams && rules.Doubling);
                }

                if (casinoHost)
                {
                    Button limitBtn = null;
                    string LimitTxt() => rules.Game == RoomRules.Poker
                        ? $"Körler: {FormatMoney(Mathf.Max(20, rules.CasinoLimit / 5) / 2)} / {FormatMoney(Mathf.Max(20, rules.CasinoLimit / 5))}"
                        : $"Masa Limiti: {FormatMoney(rules.CasinoLimit)}";
                    limitBtn = NoteButton(card, LimitTxt(), 206, () =>
                    {
                        int idx = Array.IndexOf(RoomRules.CasinoLimits, rules.CasinoLimit);
                        rules.CasinoLimit = RoomRules.CasinoLimits[(idx + 1) % RoomRules.CasinoLimits.Length];
                        limitBtn.GetComponentInChildren<Text>().text = LimitTxt();
                    }, x: -140, w: 268, h: 48, inkHex: NotebookRed, fontSize: 19);
                    Button botBtn = null;
                    string BotTxt() => "Botlar: " + (prefs.difficulty == Difficulty.Easy ? "Kolay" : prefs.difficulty == Difficulty.Hard ? "Zor" : "Orta");
                    botBtn = NoteButton(card, BotTxt(), 206, () =>
                    {
                        prefs.difficulty = prefs.difficulty == Difficulty.Easy ? Difficulty.Normal : prefs.difficulty == Difficulty.Normal ? Difficulty.Hard : Difficulty.Easy;
                        botBtn.GetComponentInChildren<Text>().text = BotTxt();
                    }, x: 140, w: 268, h: 48, inkHex: NotebookDeep, fontSize: 19);
                    if (rules.Game == RoomRules.Poker)
                        NoteToggle(card, () => rules.PokerTournament ? "Turnuva (eşit fiş, artan körler)" : "Nakit Masa (fişini getir)",
                            () => rules.PokerTournament, 150, () => rules.PokerTournament = !rules.PokerTournament, x: 0, w: 548, h: 46, fontSize: 19);
                    string about = rules.Game switch
                    {
                        RoomRules.Blackjack => "Krupiye 17'de durur · Blackjack 3:2 · Sigorta 2:1\nİkiye katla, en çok 4 ele böl · Kasa sınırsız, kazanç cüzdana",
                        RoomRules.Roulette => "Tek sıfır · Tek sayı 35:1 · İkili 17:1 · Sıra 11:1 · Köşe 8:1\nAltılı 5:1 · Düzine/Sütun 2:1 · Renk, Tek/Çift, 1-18/19-36 1:1",
                        _ => "Limitsiz Texas Hold'em · 2-6 kişi · Yan potlar\nTurnuvada ilk 65%, ikinci 35% alır (4+ kişi)"
                    };
                    NoteLabel(card, about, 0, rules.Game == RoomRules.Poker ? 96 : 130, 17, 550, NotebookMuted, 56, FontStyle.Bold);
                    NoteLabel(card, $"Cüzdanın: {FormatMoney((int)Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? 0))}  ·  Ayarlar'dan fiş ekleyebilirsin", 0, 52, 17, 550, NotebookGreen, 28, FontStyle.Bold);
                }
                else if (parlorHost)
                {
                    ParlorOptions(rules, online);
                }
                else if (damaHost)
                {
                    DamaOptions(rules);
                }
                else if (pistiHost)
                {
                    NoteToggle(card, () => rules.PistiFour ? "4 Kişi (Eşli)" : "2 Kişi (Karşılıklı)",
                        () => rules.PistiFour, 206, () => rules.PistiFour = !rules.PistiFour, x: -140, w: 268, h: 48, fontSize: 19);

                    Button targetBtn = null;
                    targetBtn = NoteButton(card, $"Hedef: {rules.PistiTarget} Sayı", 206, () =>
                    {
                        rules.PistiTarget = rules.PistiTarget == 51 ? 101 : rules.PistiTarget == 101 ? 151 : 51;
                        targetBtn.GetComponentInChildren<Text>().text = $"Hedef: {rules.PistiTarget} Sayı";
                    }, x: 140, w: 268, h: 48, inkHex: NotebookRed, fontSize: 20);

                    Button pistiBotBtn = null;
                    string PistiBotTxt() => "Bot: " + (prefs.difficulty == Difficulty.Easy ? "Kolay" : prefs.difficulty == Difficulty.Hard ? "Zor" : "Orta");
                    pistiBotBtn = NoteButton(card, PistiBotTxt(), 150, () =>
                    {
                        prefs.difficulty = prefs.difficulty == Difficulty.Easy ? Difficulty.Normal : prefs.difficulty == Difficulty.Normal ? Difficulty.Hard : Difficulty.Easy;
                        pistiBotBtn.GetComponentInChildren<Text>().text = PistiBotTxt();
                    }, x: 0, w: 268, h: 42, inkHex: NotebookDeep, fontSize: 18);

                    NoteLabel(card, "Pişti 10, Vale piştisi 20 puan  ·  As ve Vale 1, Sinek 2'li 2, Karo 10'lu 3\n" +
                        "En çok kartı alan +3  ·  Vale yerdeki bütün kartları alır",
                        0, 96, 16, 550, NotebookMuted, 48, FontStyle.Bold);
                }
                else
                {
                    NoteToggle(card, () => prefs.mode == RuleMode.Free ? "Serbest Mod" : "Klasik 101",
                        () => prefs.mode == RuleMode.Strict, 206,
                        () => prefs.mode = prefs.mode == RuleMode.Free ? RuleMode.Strict : RuleMode.Free,
                        x: -140, w: 268, h: 46, fontSize: 20);

                    // Tur Sayısı (1..7) — sade el çizimi dairelerle (− / +), kutu yok.
                    var roundsBox = Rect(card, 140, 206, 268, 46);
                    var roundsLbl = NoteLabel(roundsBox, "", 0, 0, 21, 160, NotebookDeep, 38, FontStyle.Bold);
                    Button decRoundBtn = null, incRoundBtn = null;
                    void RefreshRoundsUi()
                    {
                        roundsLbl.text = $"Tur: {rules.Rounds} / {RoomRules.MaxRounds}";
                        if (decRoundBtn) decRoundBtn.interactable = rules.Rounds > 1;
                        if (incRoundBtn) incRoundBtn.interactable = rules.Rounds < RoomRules.MaxRounds;
                    }
                    decRoundBtn = NoteCircleButton(roundsBox, "−", -104, 0, () => { rules.Rounds = Mathf.Max(1, rules.Rounds - 1); RefreshRoundsUi(); }, NotebookRed, 38f, 24);
                    incRoundBtn = NoteCircleButton(roundsBox, "+", 104, 0, () => { rules.Rounds = Mathf.Min(RoomRules.MaxRounds, rules.Rounds + 1); RefreshRoundsUi(); }, NotebookGreen, 38f, 24);
                    RefreshRoundsUi();

                    NoteToggle(card, () => rules.Teams ? "Eşli (2v2)" : "Tekli", () => rules.Teams, 150,
                        () => { rules.Teams = !rules.Teams; RefreshPartner(); }, x: -140, w: 268, h: 46, fontSize: 20);
                    NoteToggle(card, () => rules.Assisted ? "Yardımlı" : "Yardımsız", () => rules.Assisted, 150,
                        () => rules.Assisted = !rules.Assisted, x: 140, w: 268, h: 46, fontSize: 20);

                    NoteToggle(card, () => rules.Doubling ? "Katlamalı" : "Katlamasız", () => rules.Doubling, 94,
                        () => { rules.Doubling = !rules.Doubling; RefreshPartner(); }, x: -140, w: 268, h: 46, fontSize: 20);
                    NoteToggle(card, () => rules.Penalties ? "Cezalı" : "Cezasız", () => rules.Penalties, 94,
                        () => rules.Penalties = !rules.Penalties, x: 140, w: 268, h: 46, fontSize: 20);
                }

                // Masa Bahsi (kumar masalarında bahis oyunun kendisi; burada sorulmaz)
                if (!casinoHost)
                {
                // Kart ve zar masalarında para hep konur, en azı masa sınırıdır.
                var steps = RoomRules.StakePresets;
                int minStep = parlorHost ? 1 : 0, initStep = steps.Length - 1;
                while (initStep > minStep && steps[initStep] > rules.Stake) initStep--;
                rules.Stake = steps[initStep];
                NoteSlider(card, "Masa Bahsi (Kişi Başı)", 0, 24, 548, 62,
                    min: minStep, max: steps.Length - 1, initial: initStep, wholeNumbers: true,
                    formatValue: v =>
                    {
                        int amt = steps[Mathf.RoundToInt(v)];
                        int mult = pistiHost && !rules.PistiFour ? 2 : parlorHost ? rules.SeatCount : 4;
                        return amt <= 0 ? "Bahissiz ($0)" : $"{FormatMoney(amt)} (Pot: {FormatMoney(amt * mult)})";
                    },
                    onChanged: v => rules.Stake = steps[Mathf.RoundToInt(v)],
                    fillHex: "175C36");
                }

                // Mekân (Harita) ve Masa Konumu (İstediğin Masaya Otur)
                Button mapBtn = null;
                mapBtn = NoteButton(card, "⌂  " + RoomRules.MapNames[rules.Map], -44, () =>
                {
                    rules.Map = (rules.Map + 1) % RoomRules.MapNames.Length;
                    RebuildMenuPreview();
                    Connection(host, online);
                }, x: -140, w: 268, h: 48, inkHex: NotebookDeep, fontSize: 18);

                Button spotBtn = null;
                spotBtn = NoteButton(card, "▤  " + RoomRules.TableSpotNames[rules.TableSpot], -44, () =>
                {
                    rules.TableSpot = (rules.TableSpot + 1) % RoomRules.TableSpotNames.Length;
                    spotBtn.GetComponentInChildren<Text>().text = "▤  " + RoomRules.TableSpotNames[rules.TableSpot];
                    RebuildMenuPreview();
                    Connection(host, online);
                }, x: 140, w: 268, h: 48, inkHex: NotebookInk, fontSize: 18);

                // Sıra Süresi
                Button timerBtn = null;
                string TimerTxt() => rules.TurnSeconds <= 0 ? "⏱ Sıra Süresi: Kapalı" : $"⏱ Sıra Süresi: {rules.TurnSeconds} sn";
                timerBtn = NoteButton(card, TimerTxt(), -102, () =>
                {
                    var presets = RoomRules.TurnTimerPresets;
                    int idx = Array.IndexOf(presets, rules.TurnSeconds);
                    rules.TurnSeconds = presets[(idx + 1) % presets.Length];
                    timerBtn.GetComponentInChildren<Text>().text = TimerTxt();
                }, x: HasRuleSets(rules.Game) ? -140 : 0, w: HasRuleSets(rules.Game) ? 268 : 548, h: 46, inkHex: NotebookInk,
                    fontSize: HasRuleSets(rules.Game) ? 18 : 20);

                // Kural seti: masadan masaya değişen kurallar (açıklaması düğmenin altında kısa bildirimle gösterilir).
                if (HasRuleSets(rules.Game))
                {
                    Button setBtn = null;
                    setBtn = NoteButton(card, "Kurallar: " + rules.RuleSetName, -102, () =>
                    {
                        rules.HouseRules = !rules.HouseRules;
                        setBtn.GetComponentInChildren<Text>().text = "Kurallar: " + rules.RuleSetName;
                        app.Toast(RuleSetSummary(rules.Game, rules.HouseRules));
                    }, x: 140, w: 268, h: 46, inkHex: NotebookRed, fontSize: 18);
                }

                if (!pistiHost && !casinoHost && !parlorHost)
                {
                    partner = NoteToggle(card, () => "Eşe Katlama: " + (rules.PartnerDoubling ? "Açık" : "Kapalı"),
                        () => rules.PartnerDoubling, -158, () => rules.PartnerDoubling = !rules.PartnerDoubling,
                        x: 0, w: 548, h: 46, fontSize: 19);
                }
                RefreshPartner();
            }

            NoteButton(card, online ? "◆  Masayı Kur ve Kodu Al" : host ? "◆  Masayı Kur" : "◈  Masaya Bağlan",
                host ? -230 : 54, () =>
                {
                    if (host) prefs.Apply(true);
                    if (online) app.ConnectOnline(true);
                    else app.Connect(host, ip ? ip.text : "127.0.0.1", port ? port.text : prefs.port.ToString());
                }, x: 0, w: 460, h: 58, inkHex: NotebookGreen, fontSize: 26, stamped: true, rimHex: "175C36AA");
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
                NoteButton(card, tabNames[i], 266, () =>
                {
                    if (TrySavePrefs()) Options(idx);
                }, x: (i - 1) * 186f, w: 174, h: 46,
                    inkHex: active ? NotebookRed : NotebookInk, fontSize: 24,
                    stamped: active, rimHex: active ? "A8231B88" : null);
            }
            NoteRule(card, 232, 556);

            if (optionsTab == 0)
            {
                NoteLabel(card, "Oyuncu adı:", -188, 176, 22, 180, NotebookInk, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                nameField = NoteField(prefs.name, 176, 360, 96, height: 48);

                NoteButton(card, "Dil / Language:  " + Settings.Languages[prefs.language], -156, () =>
                {
                    prefs.language = (prefs.language + 1) % Settings.Languages.Length;
                    if (TrySavePrefs()) Options(0);
                }, x: 0, w: 548, h: 48, inkHex: NotebookDeep, fontSize: 21);

                NoteSlider(card, "Fare Hassasiyeti", 0, 94, 548, 64,
                    min: 0.05f, max: 0.45f, initial: prefs.sensitivity, wholeNumbers: false,
                    formatValue: v => $"{v:F2}",
                    onChanged: v => prefs.sensitivity = v);

                Button finishBtn = null;
                finishBtn = NoteButton(card, "Bitiş: " + Settings.FinishMoves[prefs.finishMove], 4, () =>
                {
                    prefs.finishMove = (prefs.finishMove + 1) % 3;
                    prefs.Apply(true);
                    finishBtn.GetComponentInChildren<Text>().text = "Bitiş: " + Settings.FinishMoves[prefs.finishMove];
                }, x: -140, w: 268, h: 52, inkHex: NotebookInk, fontSize: 20);

                NoteButton(card, "★  Güncellemeler", 4, () => { if (TrySavePrefs()) UpdateScreen(); },
                    x: 140, w: 268, h: 52, inkHex: NotebookRed, fontSize: 20, stamped: true, rimHex: "A8231B88");
                // Cüzdan: kumar masaları ve masa bahisleri için fiş. Arkadaş arası; istediğin kadar ekleyebilirsin.
                string WalletTxt() => "Cüzdan: " + CasinoHost.Money(app.Stats?.CurrentBalance ?? 0);
                var walletLbl = NoteLabel(card, WalletTxt(), -150, -86, 19, 250, NotebookGreen, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                var chipField = NoteField("10000", -86, 150, 52, height: 44);
                chipField.contentType = InputField.ContentType.IntegerNumber;
                chipField.characterLimit = 10;
                NoteButton(card, "+ Fiş Ekle", -86, () =>
                {
                    if (!long.TryParse(chipField.text, out long add) || add <= 0) { Toast("Geçerli bir miktar yaz."); return; }
                    app.Stats?.Grant(add);
                    walletLbl.text = WalletTxt();
                    Toast($"Cüzdana {CasinoHost.Money(add)} eklendi.");
                }, x: 214, w: 160, h: 44, inkHex: NotebookGreen, fontSize: 19, stamped: true, rimHex: "175C3688");
            }
            else if (optionsTab == 1)
            {
                NoteSlider(card, "Ana Ses Seviyesi", 0, 184, 548, 62,
                    min: 0f, max: 1f, initial: prefs.volume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.volume = v; prefs.ApplyAudio(); }, fillHex: "175C36");

                NoteSlider(card, "Müzik Seviyesi", 0, 110, 548, 62,
                    min: 0f, max: 1f, initial: prefs.musicVolume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.musicVolume = v; prefs.ApplyAudio(); }, fillHex: "1B4D7A");

                NoteSlider(card, "Efekt Seviyesi (SFX)", 0, 36, 548, 62,
                    min: 0f, max: 1f, initial: prefs.sfxVolume, wholeNumbers: false,
                    formatValue: v => $"%{Mathf.RoundToInt(v * 100f)}",
                    onChanged: v => { prefs.sfxVolume = v; prefs.ApplyAudio(); }, fillHex: "8A4F1E");

                NoteToggle(card, () => "Menü Müziği", () => prefs.menuMusic, -36,
                    () => { prefs.menuMusic = !prefs.menuMusic; prefs.Apply(true); }, x: -140, w: 268, h: 50, fontSize: 19);

                NoteToggle(card, () => "Ortam Sesi", () => prefs.ambientAudio, -36,
                    () => { prefs.ambientAudio = !prefs.ambientAudio; prefs.Apply(true); }, x: 140, w: 268, h: 50, fontSize: 19);

                NoteToggle(card, () => "Masa Göstergeleri", () => prefs.tableOverlays, -160,
                    () => { prefs.tableOverlays = !prefs.tableOverlays; prefs.Apply(true); }, x: -140, w: 268, h: 50, fontSize: 19);

                NoteToggle(card, () => "Rastgele Efektler", () => prefs.randomAmbientSfx, -98,
                    () => { prefs.randomAmbientSfx = !prefs.randomAmbientSfx; prefs.Apply(true); }, x: -140, w: 268, h: 50, fontSize: 19);

                Button voiceBtn = null;
                voiceBtn = NoteButton(card, "Mikrofon: " + VoiceChat.Modes[prefs.voiceMode], -160, () =>
                {
                    prefs.voiceMode = (prefs.voiceMode + 1) % 3;
                    prefs.Apply(true);
                    voiceBtn.GetComponentInChildren<Text>().text = "Mikrofon: " + VoiceChat.Modes[prefs.voiceMode];
                }, x: 140, w: 268, h: 50, inkHex: NotebookInk, fontSize: 18);

                NoteButton(card, "♪  Radyo Klasörü", -98, () =>
                {
                    Radio.OpenMusicFolder();
                    app.board?.Radio?.RefreshChannels();
                    Toast("RadioMusic klasörü açıldı (.mp3 / .wav / .ogg ekleyebilirsiniz).");
                }, x: 140, w: 268, h: 50, inkHex: NotebookInk, fontSize: 19);
            }
            else
            {
                var resolutions = Settings.AvailableResolutions();
                int resIdx = Array.FindIndex(resolutions, r => r.x == (prefs.resWidth > 0 ? prefs.resWidth : Screen.width) &&
                    r.y == (prefs.resHeight > 0 ? prefs.resHeight : Screen.height));
                if (resIdx < 0) resIdx = resolutions.Length - 1;

                Button resBtn = null;
                resBtn = NoteButton(card, $"Çözünürlük: {resolutions[resIdx].x} × {resolutions[resIdx].y}", 182, () =>
                {
                    resIdx = (resIdx + 1) % resolutions.Length;
                    prefs.resWidth = resolutions[resIdx].x;
                    prefs.resHeight = resolutions[resIdx].y;
                    prefs.ApplyDisplay(true);
                    prefs.Apply(true);
                    resBtn.GetComponentInChildren<Text>().text = $"Çözünürlük: {resolutions[resIdx].x} × {resolutions[resIdx].y}";
                }, x: 0, w: 548, h: 52, inkHex: NotebookDeep, fontSize: 22);

                NoteToggle(card, () => prefs.fullscreen ? "Tam Ekran" : "Pencereli", () => prefs.fullscreen, 118, () =>
                {
                    prefs.fullscreen = !prefs.fullscreen;
                    prefs.ApplyDisplay(true);
                    prefs.Apply(true);
                }, x: 0, w: 548, h: 52, fontSize: 21);

                Button quality = null, aa = null;
                void GraphicsLabels()
                {
                    if (quality) quality.GetComponentInChildren<Text>().text = "Grafik: " + new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality];
                    if (aa)
                    {
                        aa.interactable = prefs.quality > 0;
                        aa.GetComponentInChildren<Text>().text = prefs.quality == 0 ? "AA Kapalı" : prefs.fxaa ? "FXAA" : "MSAA 4x";
                    }
                }
                quality = NoteButton(card, "", 54, () =>
                {
                    prefs.quality = (prefs.quality + 1) % 3;
                    prefs.ApplyGraphics(Camera);
                    prefs.Apply(true);
                    GraphicsLabels();
                }, x: -102, w: 344, h: 52, inkHex: NotebookInk, fontSize: 21);
                aa = NoteButton(card, "", 54, () =>
                {
                    prefs.fxaa = !prefs.fxaa;
                    prefs.ApplyGraphics(Camera);
                    prefs.Apply(true);
                    GraphicsLabels();
                }, x: 178, w: 192, h: 52, inkHex: NotebookInk, fontSize: 20);
                GraphicsLabels();

                NoteToggle(card, () => "VSync", () => prefs.vsync, -12, () =>
                {
                    prefs.vsync = !prefs.vsync;
                    prefs.ApplyDisplay(false);
                    prefs.Apply(true);
                }, x: -140, w: 268, h: 52, fontSize: 21);

                Button fpsBtn = null;
                fpsBtn = NoteButton(card, "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString()), -12, () =>
                {
                    int idx = Array.IndexOf(Settings.FpsCaps, prefs.fpsCap);
                    prefs.fpsCap = Settings.FpsCaps[(idx + 1) % Settings.FpsCaps.Length];
                    prefs.ApplyDisplay(false);
                    prefs.Apply(true);
                    fpsBtn.GetComponentInChildren<Text>().text = "FPS: " + (prefs.fpsCap <= 0 ? "Sınırsız" : prefs.fpsCap.ToString());
                }, x: 140, w: 268, h: 52, inkHex: NotebookInk, fontSize: 21);

                NoteLabel(card, "Görüntü değişiklikleri anında uygulanır ve kaydedilir.", 0, -82, 18, 540, NotebookMuted, 28, FontStyle.Italic);
            }

            NoteButton(card, "✓  Kaydet", -232, saveAndBack, x: 0, w: 300, h: 52,
                inkHex: NotebookGreen, fontSize: 24, stamped: true, rimHex: "175C3699");
        }

        Showcase showcase;

        public void OpenCharacterPage() => CharacterPage();
        public void OpenLanMenu() => LanMenu();
        public void OpenFriendsPage() => FriendsPage();

        void CloseShowcase()
        {
            if (showcase) showcase.Close();
            showcase = null;
            CloseSetShowcase();
        }

        // Karakterim: karakter ve 7 aksesuar yuvası seçilir; sağda tam boy vitrin önizlemesi.
        void CharacterPage() => CharacterPage(prefs.avatar, prefs.look);

        void CharacterPage(int avatar, int look)
        {
            if (cameraDrift) { cameraDrift.Active = false; cameraDrift.Focused = false; }
            Panel("Karakterim", "K A R A K T E R");
            PanelAt(-352);
            Action(card, "← Geri", 282, Menu, x: -176, w: 96, bg: Walnut, h: 32, accentHex: null, fontSize: 13);
            Action(card, "Masa Takımım →", 282, () => TableSetPage(avatar, look), x: 142, w: 164, bg: Teal, h: 32, accentHex: null, fontSize: 13);
            CloseSetShowcase();
            if (!showcase) showcase = Showcase.Open();
            Camera.transform.SetPositionAndRotation(Showcase.CameraPosition, Showcase.CameraRotation);
            Camera.fieldOfView = 50f;
            (avatar, look) = (Avatars.Clamp(avatar), Cosmetics.Sanitize(look));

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
                look = Cosmetics.WithRack(Cosmetics.Random(new System.Random(UnityEngine.Random.Range(0, int.MaxValue))), Cosmetics.Rack(look));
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
            NoteLabel(card, $"Mevcut Sürüm: {CurrentVersionTag}   ·   {repoLabel}", 0, 246, 22, 550, NotebookDeep, 32, FontStyle.Bold);

            var statusBox = Rect(card, 0, 192, 548, 56);
            var statusText = NoteLabel(statusBox, "GitHub Releases kontrol ediliyor…", 0, 0, 26, 536, NotebookDeep, 50, FontStyle.Bold);
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 18;
            statusText.resizeTextMaxSize = 26;
            NoteRule(card, 160, 548);

            var notesBox = Rect(card, 0, 42, 548, 214);
            var notesText = NoteLabel(notesBox, "Sunucudan en güncel sürüm ve paket bilgileri alınıyor…",
                0, 0, 22, 536, NotebookDeep, 206, FontStyle.Bold, TextAnchor.UpperLeft);
            notesText.lineSpacing = 1.24f;
            notesText.resizeTextForBestFit = true;
            notesText.resizeTextMinSize = 16;
            notesText.resizeTextMaxSize = 22;

            var tokenField = NoteField("", -74, 548, 0, charLimit: 140, height: 46, password: true,
                placeholderText: "GitHub Token (ghp_... — yalnızca bu bilgisayarda saklanır)");
            tokenField.gameObject.SetActive(false);

            var progressTrack = Rect(card, 0, -74, 548, 30);
            var trackLine = Rect(progressTrack, 0, -8, 548, 6).gameObject.AddComponent<Image>();
            trackLine.sprite = MenuNotebook.WhiteSprite;
            trackLine.color = ColorOf("1B335C38");
            var progressFill = Rect(progressTrack, 0, -8, 0, 6);
            progressFill.anchorMin = new Vector2(0, 0.5f);
            progressFill.anchorMax = new Vector2(0, 0.5f);
            progressFill.pivot = new Vector2(0, 0.5f);
            progressFill.anchoredPosition = new Vector2(0, -8);
            var pfImg = progressFill.gameObject.AddComponent<Image>();
            pfImg.sprite = MenuNotebook.WhiteSprite;
            pfImg.color = ColorOf("175C36FF");
            var progressLabel = NoteLabel(progressTrack, "", 0, 10, 17, 528, NotebookDeep, 24, FontStyle.Bold);
            progressTrack.gameObject.SetActive(false);

            ReleaseInfo activeRelease = null;
            UpdateCheckStatus lastStatus = UpdateCheckStatus.Error;
            Button primaryBtn = null;
            Button githubBtn = null;
            Button clearTokenBtn = null;

            void SetPrimaryLabel(string text, string inkHex, bool interactable = true)
            {
                if (!primaryBtn) return;
                primaryBtn.interactable = interactable;
                var txt = primaryBtn.GetComponentInChildren<Text>();
                if (txt) { txt.text = text; txt.color = ColorOf(inkHex); }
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
                progressFill.sizeDelta = new Vector2(4f, 30f);
                progressLabel.text = "İndirme başlatılıyor…";
                SetPrimaryLabel("İndiriliyor…", NotebookMuted, interactable: false);

                updater.DownloadAndApply(activeRelease,
                    (ratio, progressMsg) =>
                    {
                        if (!statusBox) return;
                        float barWidth = Mathf.Max(6f, 548f * Mathf.Clamp01(ratio));
                        progressFill.sizeDelta = new Vector2(barWidth, 6f);
                        progressLabel.text = progressMsg;
                    },
                    (ok, doneMsg) =>
                    {
                        if (!statusBox) return;
                        statusText.color = ColorOf(ok ? NotebookGreen : NotebookRed);
                        statusText.text = ok ? "Güncelleme Kuruluyor…" : "Bilgi";
                        notesText.text = doneMsg;
                        if (!ok)
                        {
                            progressTrack.gameObject.SetActive(false);
                            SetPrimaryLabel("Tekrar Dene", NotebookGreen, interactable: true);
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
                        statusText.color = ColorOf(NotebookGreen);
                        statusText.text = $"★ Yeni Güncelleme Mevcut: {activeRelease.Version.ToTagString()}";
                        string sizeInfo = activeRelease.PrimaryAsset != null
                            ? $"Paket: {activeRelease.PrimaryAsset.Name} ({activeRelease.PrimaryAsset.SizeMegabytes:F1} MB)"
                            : "Paket: GitHub sayfasından indirilebilir";
                        notesText.text = $"{activeRelease.Title}   ·   {sizeInfo}\n{activeRelease.Notes}";
                        string cta = updater.CanSelfInstall && activeRelease.PrimaryAsset != null && activeRelease.PrimaryAsset.IsZipArchive
                            ? $"İndir ve Güncelle ({activeRelease.Version.ToTagString()})"
                            : $"Sürüm Sayfasını Aç ({activeRelease.Version.ToTagString()})";
                        SetPrimaryLabel(cta, NotebookGreen, interactable: true);
                        break;

                    case UpdateCheckStatus.UpToDate:
                        statusText.color = ColorOf(NotebookGreen);
                        statusText.text = $"✓ Oyununuz Güncel ({result.CurrentVersion.ToTagString()})";
                        notesText.text = activeRelease != null
                            ? $"Son Sürüm: {activeRelease.Title} ({activeRelease.Version.ToTagString()})\n{activeRelease.Notes}"
                            : result.Message;
                        SetPrimaryLabel("Tekrar Kontrol Et", NotebookInk, interactable: true);
                        break;

                    case UpdateCheckStatus.NoReleaseFound:
                        statusText.color = ColorOf(NotebookDeep);
                        statusText.text = "Henüz Yayınlanmış Sürüm Yok";
                        notesText.text = result.Message;
                        SetPrimaryLabel("Tekrar Kontrol Et", NotebookInk, interactable: true);
                        break;

                    case UpdateCheckStatus.AuthRequired:
                        statusText.color = ColorOf(NotebookRed);
                        statusText.text = "Gizli Depo — Erişim Anahtarı Gerekli";
                        notesText.text = "Kişisel GitHub Token girebilir veya 'gh auth login' yapabilirsiniz.";
                        tokenField.gameObject.SetActive(true);
                        SetPrimaryLabel("Anahtarı Kaydet ve Kontrol Et", NotebookRed, interactable: true);
                        break;

                    default:
                        statusText.color = ColorOf(NotebookRed);
                        statusText.text = "Güncelleme Kontrolü Başarısız";
                        notesText.text = result.Message;
                        SetPrimaryLabel("Tekrar Dene", NotebookRed, interactable: true);
                        break;
                }
            }

            void RunCheck()
            {
                if (updater == null)
                {
                    statusText.text = "Güncelleme servisi başlatılamadı.";
                    return;
                }
                activeRelease = null;
                tokenField.gameObject.SetActive(false);
                progressTrack.gameObject.SetActive(false);
                statusText.color = ColorOf(NotebookDeep);
                statusText.text = "GitHub Releases kontrol ediliyor…";
                notesText.text = "kutayxcool/okey101-game deposundaki yayınlanmış sürümler sorgulanıyor…";
                SetPrimaryLabel("Kontrol Ediliyor…", NotebookMuted, interactable: false);
                RefreshClearTokenVisibility();

                updater.CheckForUpdates(result =>
                {
                    if (!statusBox) return;
                    ApplyResult(result);
                });
            }

            primaryBtn = NoteButton(card, "Kontrol Ediliyor…", -142, () =>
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
                    if (entered.Length == 0) { Toast("Lütfen geçerli bir GitHub erişim anahtarı girin."); return; }
                    updater.SaveManualToken(entered);
                    tokenField.text = string.Empty;
                }
                RunCheck();
            }, x: 0, w: 500, h: 54, inkHex: NotebookGreen, fontSize: 22, stamped: true, rimHex: "175C3688");

            githubBtn = NoteButton(card, "GitHub'da Aç", -208, () =>
            {
                string url = activeRelease != null && !string.IsNullOrWhiteSpace(activeRelease.HtmlUrl)
                    ? activeRelease.HtmlUrl
                    : updater != null ? updater.Repository.ReleasesWebUrl : "https://github.com/kutayxcool/okey101-game/releases";
                Application.OpenURL(url);
            }, x: 0, w: 320, h: 46, inkHex: NotebookInk, fontSize: 20);

            clearTokenBtn = NoteButton(card, "Kayıtlı Anahtarı Sil", -262, () =>
            {
                updater?.SaveManualToken(string.Empty);
                RefreshClearTokenVisibility();
                Toast("Yerel GitHub erişim anahtarı temizlendi.");
            }, x: 0, w: 280, h: 38, inkHex: NotebookRed, fontSize: 17, stamped: true, rimHex: "A8231B88");

            if (app.LastUpdateCheck != null) ApplyResult(app.LastUpdateCheck);
            else RunCheck();
        }

        public void Connecting(string message = "Masaya bağlantı kuruluyor, lütfen bekleyin…")
        {
            NotebookPanel("Bağlanıyor…", null, () => app.Leave());
            NoteLabel(card, message, 0, 60, 24, 540, NotebookInk, 60, FontStyle.Bold);
        }

        public void Lobby(Snapshot v)
        {
            cachedLobbySnapshot = v;
            if (invitingFriendsInLobby) return;
            NotebookPanel("Bekleme Odası", null, () => { invitingFriendsInLobby = false; app.Leave(); });
            string addresses = prefs.address;
            if (app.Host) addresses = LocalAddresses();
            if (app.Online && !string.IsNullOrEmpty(app.TableCode))
            {
                NoteLabel(card, "ODA KODU:", -210, 260, 18, 126, NotebookMuted, 34, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(card, app.TableCode, -70, 260, 32, 160, NotebookRed, 44, FontStyle.Bold);
                Button copyBtn = null;
                copyBtn = NoteButton(card, "Kopyala", 260, () =>
                {
                    GUIUtility.systemCopyBuffer = app.TableCode;
                    var lbl = copyBtn.GetComponentInChildren<Text>();
                    lbl.text = "Kopyalandı!";
                    app.StartCoroutine(ResetCopyLabel(lbl));
                }, x: 74, w: 108, h: 42, inkHex: NotebookInk, fontSize: 17);
                NoteButton(card, "✉ Arkadaşa Gönder", 260, () => RoomInviteFriendsPage(v),
                    x: 204, w: 146, h: 42, inkHex: NotebookGreen, fontSize: 16, stamped: true, rimHex: "175C3688");
            }
            else
            {
                NoteLabel(card, $"Yerel Ağ IP:  {addresses}", 0, 262, 22, 548, NotebookRed, 36, FontStyle.Bold);
            }

            string partner = v.teams && v.doubling ? " · Eşe katlama: " + (v.partnerDoubling ? "Açık" : "Kapalı") : "";
            int stakeMult = (v.IsPisti && !v.pistiFour) || v.IsDama ? 2 : 4;
            string stakeInfo = v.stake > 0 ? $" · Bahis: {FormatMoney(v.stake)} (Pot: {FormatMoney(v.stake * stakeMult)})" : " · Bahissiz";
            string timerInfo = v.turnSeconds > 0 ? $" · ⏱ {v.turnSeconds} sn" : "";
            string mapName = RoomRules.MapNames[Mathf.Clamp(v.map, 0, RoomRules.MapNames.Length - 1)];
            string spotName = RoomRules.TableSpotNames[Mathf.Clamp(v.tableSpot, 0, RoomRules.TableSpotNames.Length - 1)];

            if (v.IsParlor)
                NoteLabel(card, $"⌂ {mapName} ({spotName})  ·  {v.chairs.Length} koltuk  ·  boş koltuklara bot oturur\n" + ParlorLobbyLine(v),
                    0, 204, 18, 556, NotebookInk, 56, FontStyle.Bold);
            else if (v.IsDama)
                NoteLabel(card, $"⌂ {mapName} ({spotName})  ·  ⛂ Türk Daması  ·  2 kişi (Beyaz / Siyah){timerInfo}\n" +
                    $"{(v.damaMaxCapture ? "En çok taş alma zorunlu" : "Serbest yeme")} · {(v.damaOneVsOneDraw ? "1'e 1 beraberlik" : "1'e 1 devam")}{stakeInfo}",
                    0, 204, 18, 556, NotebookInk, 56, FontStyle.Bold);
            else if (v.IsCasino)
                NoteLabel(card, $"⌂ {mapName} ({spotName})  ·  {RoomRules.GameNames[v.game]}  ·  {v.chairs.Length} koltuk\n" +
                    (v.game == RoomRules.Poker ? $"{(v.pokerTournament ? "Turnuva" : "Nakit masa")} · Büyük kör {FormatMoney(Mathf.Max(20, v.casinoLimit / 5))}"
                        : $"Masa limiti {FormatMoney(v.casinoLimit)} · Kasa sınırsız") + $" · Cüzdanın {FormatMoney((int)Math.Min(int.MaxValue, app.Stats?.CurrentBalance ?? 0))}",
                    0, 204, 18, 556, NotebookInk, 56, FontStyle.Bold);
            else if (v.IsPisti)
                NoteLabel(card, $"⌂ {mapName} ({spotName})  ·  ♠ Pişti  ·  {(v.pistiFour ? "4 kişi" : "2 kişi")}{timerInfo}\n" +
                    $"Hedef: {v.pistiTarget} sayı{stakeInfo}", 0, 204, 18, 556, NotebookInk, 56, FontStyle.Bold);
            else
                NoteLabel(card, $"⌂ {mapName} ({spotName})  ·  {(v.mode == RuleMode.Free ? "Serbest" : "Klasik")}  ·  {v.rounds} tur{timerInfo}\n" +
                    $"{(v.teams ? "Eşli" : "Tekli")} · {(v.assisted ? "Yardımlı" : "Yardımsız")} · {(v.doubling ? "Katlamalı" : "Katlamasız")}{partner} · {(v.penalties ? "Cezalı" : "Cezasız")} · {RoomRules.RuleSetNames[v.houseRules ? 1 : 0]}{stakeInfo}",
                    0, 204, 17, 556, NotebookInk, 56, FontStyle.Bold);

            NoteRule(card, 166, 556);
            NoteLabel(card, "Boş bir koltuğa tıklayarak istediğin yere oturabilirsin:", 0, 140, 17, 556, NotebookMuted, 28, FontStyle.Italic);

            int seatRows = v.chairs.Length;
            float seatStep = seatRows > 4 ? 40f : 58f;
            for (int i = 0; i < seatRows; i++)
            {
                int seatIdx = i;
                bool occupied = !string.IsNullOrEmpty(v.chairs[i].name);
                bool unused = ((v.IsPisti && !v.pistiFour) || v.IsDama) && i % 2 == 1;
                string colorTag = v.IsDama ? (i == 0 ? " (Beyaz)" : i == 2 ? " (Siyah)" : "") : "";
                string seatText = unused ? $"{i + 1}. Koltuk   ·   {(v.IsDama ? "Damada boş" : "2 kişilik piştide boş")}"
                    : occupied ? $"{i + 1}. Koltuk{colorTag}   ·   {v.chairs[i].name}" + (i == v.me ? "   (Sen)" : "")
                    : $"{i + 1}. Koltuk{colorTag}   ·   Boş  (oturmak için tıkla / bot)";

                float y = 88 - seatStep * i;
                if (!occupied && !unused)
                {
                    NoteButton(card, seatText, y, () => app.link?.Send(Intent.ChangeSeat, seatIdx),
                        x: 0, w: 548, h: seatRows > 4 ? 36 : 48, inkHex: NotebookInk, fontSize: seatRows > 4 ? 18 : 21, align: TextAnchor.MiddleLeft);
                }
                else
                {
                    NoteLabel(card, seatText, 0, y, 22, 548, i == v.me ? NotebookGreen : unused ? NotebookMuted : NotebookDeep, 44,
                        i == v.me ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft);
                }
                NoteRule(card, y - seatStep * .45f, 548, "1B335C22");
            }

            if (app.Host)
                NoteButton(card, "◆   Oyunu Başlat", -186, () => app.link.Send(Intent.Start),
                    x: 0, w: 460, h: 58, inkHex: NotebookGreen, fontSize: 28, stamped: true, rimHex: "175C36AA");
            else
                NoteLabel(card, "Kurucunun oyunu başlatması bekleniyor…", 0, -186, 22, 540, NotebookRed, 36, FontStyle.Bold);
        }

        static System.Collections.IEnumerator ResetCopyLabel(Text lbl)
        {
            yield return new WaitForSecondsRealtime(1.6f);
            if (lbl) lbl.text = "Kodu Kopyala";
        }

        public void Play()
        {
            invitingFriendsInLobby = false;
            prevFreeCursor = app.CursorFree;
            if (cameraDrift) { cameraDrift.Active = false; cameraDrift.Focused = false; }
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
            // Şık ve kompakt sol üst oyun içi HUD: kahvehane ceviz/cam kartı + sarı pirinç kenar.
            var info = Surface(page, 0, 0, 376, 74, "120C08DE", radius: 11, rimHex: "E9C47E44", shadow: true, gradient: .06f);
            info.anchorMin = info.anchorMax = info.pivot = new Vector2(0, 1);
            info.anchoredPosition = new Vector2(12, -12);
            Surface(info, -184, 0, 3, 56, HudAccent, radius: 1, rimHex: null, gradient: 0f);
            top = Label(info, "", 6, 15, 13, 348, HudText, 38);
            top.alignment = TextAnchor.MiddleLeft;
            top.lineSpacing = 1.08f;
            top.resizeTextForBestFit = true;
            top.resizeTextMinSize = 10;
            top.resizeTextMaxSize = 13;

            Box(info, 4, -8, 346, 1f, "E9C47E26");

            // Kalan el puanı, per/çift durumu ve seçili taş özeti aynı kartın alt şeridinde.
            handScoreLabel = Label(info, "", 6, -22, 12, 348, HudAccent, 24, FontStyle.Bold);
            handScoreLabel.alignment = TextAnchor.MiddleLeft;
            handScoreLabel.resizeTextForBestFit = true;
            handScoreLabel.resizeTextMinSize = 9;
            handScoreLabel.resizeTextMaxSize = 12;

            helpers = Rect(info, 0, -54, 376, 28);
            sortRunsBtn = Action(helpers, "Perleri Diz (G)", 0, () => app.Arrange(0), -142, 90, "183A2EE0", 26, accentHex: null, fontSize: 11);
            sortPairsBtn = Action(helpers, "Çiftleri Diz (H)", 0, () => app.Arrange(1), -48, 90, "183540E0", 26, accentHex: null, fontSize: 11);
            autoOpenBtn = Action(helpers, "Yere Ser (V)", 0, () => app.AutoOpen(), 46, 90, "4E3614E0", 26, accentHex: null, fontSize: 11);
            autoLayoffBtn = Action(helpers, "İşle (X)", 0, () => app.AutoLayoff(), 141, 94, "1A1E1C99", 26, accentHex: null, fontSize: 11);
            foreach (var hb in new[] { sortRunsBtn, sortPairsBtn, autoOpenBtn, autoLayoffBtn })
            {
                var hl = hb?.GetComponentInChildren<Text>();
                if (hl != null) { hl.resizeTextForBestFit = true; hl.resizeTextMinSize = 8; hl.resizeTextMaxSize = 11; }
            }

            // Opsiyonel Sıra Süresi çubuğu (sol üst HUD'un hemen sağında)
            turnTimerBox = Surface(page, 0, 0, 148, 42, "120C08DE", radius: 10, rimHex: "E9C47E44", gradient: .04f);
            turnTimerBox.anchorMin = turnTimerBox.anchorMax = turnTimerBox.pivot = new Vector2(0, 1);
            turnTimerBox.anchoredPosition = new Vector2(396, -12);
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

            // Esc Pause Menu overlay with Controls guide + Devam Et + Arkadaşlar + Radyo + Masadan Ayrıl.
            var overlay = Box(page, 0, 0, 0, 0, "11090588");
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var resumeButton = overlay.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = overlay.GetComponent<Image>();
            resumeButton.targetGraphic.raycastTarget = true;
            resumeButton.transition = Selectable.Transition.None;
            resumeButton.onClick.AddListener(() =>
            {
                // Ayarlar, Kontroller veya Arkadaşlar alt paneli açıkken arka plana tıklamak paneli kapatmasın.
                if ((inGameSettingsCard && inGameSettingsCard.activeSelf) ||
                    (inGameControlsCard && inGameControlsCard.activeSelf) ||
                    (inGameFriendsCard && inGameFriendsCard.activeSelf))
                    return;
                Lock();
            });
            resume = overlay.gameObject;

            bool talk = !CareerMode.AtTable || CareerMode.Shared; // tek başına kariyer masasında konuşacak kimse yok
            float mh = CareerMode.AtTable ? (talk ? 276f : 251f) : 265f;
            var menuCard = Surface(overlay, 0, 0, 356, mh * 2, "120C09F5", radius: 16, rimHex: "E9C47E55", shadow: true, gradient: .08f);
            menuCard.GetComponent<Image>().raycastTarget = true;
            menuCard.gameObject.AddComponent<ClickShield>();
            Surface(menuCard, 0, mh - 12f, 96, 3, Gold, radius: 2, rimHex: null, gradient: 0f);
            Label(menuCard, "OYUN MENÜSÜ", 0, mh - 42f, 22, 320, Cream, 32, FontStyle.Bold);
            pauseModeLabel = Label(menuCard, "", 0, mh - 70f, 12, 320, HudAccent, 22);
            Box(menuCard, 0, mh - 88f, 296, 1f, "E9C47E33");

            Action(menuCard, "Devam Et", mh - 124f, Lock, 0, 276, Pine, 42, accentHex: Gold, fontSize: 16);
            pauseFriendsBtn = Action(menuCard, "Arkadaşlar / Mesajlar", mh - 174f, () => OpenInGameFriendsList(false),
                0, 276, "1B4D3EEB", 40, accentHex: Gold, fontSize: 15);
            RefreshPauseFriendsLabel();
            Action(menuCard, "Ayarlar", mh - 222f, () =>
            {
                if (pauseCard) pauseCard.SetActive(false);
                if (inGameControlsCard) inGameControlsCard.SetActive(false);
                if (inGameFriendsCard) inGameFriendsCard.SetActive(false);
                if (inGameSettingsCard) inGameSettingsCard.SetActive(true);
            }, 0, 276, Teal, 40, accentHex: SoftGold, fontSize: 15);
            Action(menuCard, "Kontroller / Bilgi", mh - 270f, () =>
            {
                if (pauseCard) pauseCard.SetActive(false);
                if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
                if (inGameFriendsCard) inGameFriendsCard.SetActive(false);
                if (inGameControlsCard) inGameControlsCard.SetActive(true);
            }, 0, 276, Walnut, 40, accentHex: SoftGold, fontSize: 15);
            Action(menuCard, "Nasıl Oynanır?", mh - 318f, () => OpenBooklet(app.View?.game ?? 0, true), 0, 276, "1E4B42EE", 40, accentHex: SoftGold, fontSize: 15);
            Action(menuCard, "Radyo (Y)", mh - 366f, OpenRadioFromPause, 0, 276, Amber, 40, accentHex: SoftGold, fontSize: 15);
            if (talk) Action(menuCard, "Sesli Konuşma", mh - 414f, () => OpenVoiceCard(overlay), 0, 276, "2C3F5AEE", 40, accentHex: SoftGold, fontSize: 15);
            Action(menuCard, CareerMode.AtTable ? "Masadan Kalk" : "Ana Menü / Ayrıl", mh - (talk ? 468f : 420f), () => app.Leave(), 0, 276, Crimson, 40, accentHex: "FF9E94", fontSize: 15);
            if (CareerMode.AtTable)
                Label(menuCard, CareerMode.InSalon ? "El bitmeden kalkarsan koyduğun bahis masada kalır." : "Maç bitmeden kalkarsan bahsin masada kalır.", 0, -mh + 22f, 11, 320, "FF9E94", 20);
            pauseCard = menuCard.gameObject;

            inGameSettingsCard = SettingsCard(overlay, () =>
            {
                inGameSettingsCard.SetActive(false);
                if (pauseCard) pauseCard.SetActive(true);
            });
            BuildInGameControlsCard(overlay);
            BuildInGameFriendsCard(overlay);

            scores = Surface(page, 0, 0, 560, 400, "0C100EEE", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            scores.GetComponent<Image>().raycastTarget = true;
            scoreboard = Label(scores, "", 0, 24, 15, 520, HudText, 310);
            scoreboard.resizeTextForBestFit = true;
            scoreboard.resizeTextMinSize = 10;
            scoreboard.resizeTextMaxSize = 15;
            next = Action(scores, "Yeni El", -162,
                () => { if (app.View.matchOver) app.NewMatch(); else app.link.Send(Intent.NewHand); }, w: 220, bg: Pine, h: 38, accentHex: null, fontSize: 15);
            scores.gameObject.SetActive(false);

            BuildYazBozNotebook();

            // El sonunda "Masaya Bak" seçildiğinde deftere geri dönmek için üst-ortada küçük düğme.
            returnToScoreBtn = Action(page, "📋 Deftere Dön  (Tab / Enter)", 0, () => { inspectingTable = false; },
                x: 0, w: 248, bg: "120C08EB", h: 36, accentHex: Gold, fontSize: 13);
            var rtsRect = returnToScoreBtn.GetComponent<RectTransform>();
            rtsRect.anchorMin = rtsRect.anchorMax = new Vector2(.5f, 1f);
            rtsRect.pivot = new Vector2(.5f, 1f);
            rtsRect.anchoredPosition = new Vector2(0, -14);
            returnToScoreBtn.gameObject.SetActive(false);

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
            // Cemal Dayı konuşunca sağ üst köşede beliren kompakt, engel olmayan cevap kartı (F1/F2/F3).
            cemalReplies = Surface(page, 0, 0, 214, 86, "120C08DC", radius: 11, rimHex: "E9C47E55", shadow: true, gradient: .05f);
            cemalReplies.anchorMin = cemalReplies.anchorMax = cemalReplies.pivot = new Vector2(1f, 1f);
            cemalReplies.anchoredPosition = new Vector2(-14f, -14f);
            var cTitle = Label(cemalReplies, "☕ Cemal Dayı'ya Cevap", 0, 28, 11, 194, HudAccent, 18, FontStyle.Bold);
            cTitle.alignment = TextAnchor.MiddleLeft;
            Box(cemalReplies, 0, 17, 192, 1f, "E9C47E28");
            var cLines = Label(cemalReplies, string.Join("\n",
                    Emotes.CemalReplies.Select((r, i) => $"[F{i + 1}]  {Emotes.Lines[r]}")), 0, -14, 11, 194, HudText, 54);
            cLines.alignment = TextAnchor.MiddleLeft;
            cLines.lineSpacing = 1.18f;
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
            BuildTreatStrip(wheel, wheelH);
            emoteWheel = wheel;

            BuildRadioPanel();
            Lock();
        }

        /// <summary>Ses, fare, ekran ve grafik ayarları; masadaki ve sokaktaki Esc menüsü aynı kartı açar.</summary>
        internal GameObject SettingsCard(Transform overlay, Action back)
        {
            var sc = Surface(overlay, 0, 0, 560, 530, "0C100EF4", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            sc.GetComponent<Image>().raycastTarget = true;
            sc.gameObject.AddComponent<ClickShield>();
            GameObject graphics = null;
            Label(sc, "AYARLAR", 0, 235, 20, 520, HudText, 30, FontStyle.Bold);
            Box(sc, 0, 213, 500, 1f, "FFFFFF1E");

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

            LiveToggle(0, -170, 480,
                () => "Masa Göstergeleri (rulet sonucu, yirmibir eli): " + (prefs.tableOverlays ? "Açık" : "Kapalı"),
                () => prefs.tableOverlays,
                () => prefs.tableOverlays = !prefs.tableOverlays);

            Action(sc, "Grafik ayarları…", -74, () => graphics.SetActive(true), -124, 232, Walnut, 38, accentHex: SoftGold, fontSize: 13);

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

            Action(sc, "← Geri", -222, () =>
            {
                prefs.Apply(true);
                back();
            }, 0, 240, Pine, 40, accentHex: Gold, fontSize: 15);

            graphics = GraphicsCard(sc);
            sc.gameObject.SetActive(false);
            return sc.gameObject;
        }

        // Esc → Ayarlar → Grafik: her satır tek başına açılıp kapanır, arkada oyun anında değişir.
        GameObject GraphicsCard(Transform overlay)
        {
            var c = Surface(overlay, 0, 0, 860, 474, "0C100EFF", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            c.GetComponent<Image>().raycastTarget = true;
            c.gameObject.AddComponent<ClickShield>();
            Label(c, "GRAFİK", 0, 204, 20, 520, HudText, 30, FontStyle.Bold);
            Box(c, 0, 183, 800, 1f, "FFFFFF1E");
            int rows = 0;
            var show = new List<Action>();
            void Changed() { prefs.ApplyGraphics(Camera); prefs.Apply(true); foreach (var s in show) s(); }
            // İki sütun, altışar satır.
            void Row(string name, Func<string> value, Func<bool> lit, Action next)
            {
                float x = rows < 6 ? -210 : 210, y = 98 - rows++ % 6 * 42;
                var t = Label(c, name, x - 74, y, 15, 236, HudText, 30);
                t.alignment = TextAnchor.MiddleLeft;
                var b = Action(c, "", y, () => { next(); Changed(); }, x + 122, 140, Walnut, 34, accentHex: SoftGold, fontSize: 14);
                show.Add(() => { b.GetComponentInChildren<Text>().text = value(); SetButtonStyle(b, lit() ? Pine : "363D47", lit() ? "7CE6B8" : "9EA8B8"); });
            }
            for (int i = 0; i < GraphicsLook.Sets.Length; i++)
            {
                int set = i;
                var b = Action(c, GraphicsLook.Sets[i], 152, () => { prefs.quality = 2; GraphicsLook.Use(set); Changed(); }, -170 + 170 * i, 160, Walnut, 38, accentHex: SoftGold, fontSize: 15);
                show.Add(() => { bool on = prefs.quality == 2 && GraphicsLook.Set == set; SetButtonStyle(b, on ? Pine : Walnut, on ? "7CE6B8" : SoftGold); });
            }
            Row("Genel kalite", () => new[] { "Düşük", "Orta", "Yüksek" }[prefs.quality], () => prefs.quality > 0, () => prefs.quality = (prefs.quality + 1) % 3);
            for (int i = 0; i < GraphicsLook.Names.Length; i++)
            {
                int item = i;
                Row(GraphicsLook.Names[i], () => GraphicsLook.Value(item), () => GraphicsLook.Is((GraphicsLook.Item)item), () => GraphicsLook.Next(item));
            }
            Row("Ekran yazıları", () => GraphicsLook.HudSizes[GraphicsLook.Hud], () => GraphicsLook.Hud > 0, GraphicsLook.NextHud);
            Label(c, "“Düşük” kalitede ışık ve gölge etkileri kapalıdır.", 0, -162, 13, 500, HudMuted, 24);
            Action(c, "← Geri", -204, () => c.gameObject.SetActive(false), 0, 240, Pine, 40, accentHex: Gold, fontSize: 15);
            foreach (var s in show) s();
            c.gameObject.SetActive(false);
            return c.gameObject;
        }

        void BuildInGameControlsCard(Transform overlay)
        {
            var cc = Surface(overlay, 0, 0, 588, 466, "120C09F5", radius: 16, rimHex: "E9C47E55", shadow: true, gradient: .06f);
            cc.GetComponent<Image>().raycastTarget = true;
            cc.gameObject.AddComponent<ClickShield>();
            Surface(cc, 0, 221, 110, 3, Gold, radius: 2, rimHex: null, gradient: 0f);
            Label(cc, "KONTROLLER VE BİLGİ", 0, 192, 20, 540, Cream, 30, FontStyle.Bold);
            Box(cc, 0, 168, 520, 1f, "E9C47E33");

            var panel = Surface(cc, 0, 8, 536, 302, "090604A8", radius: 11, rimHex: "E9C47E22", gradient: 0f);
            var txt = Label(panel,
                "TAŞ VE MASA\n" +
                "  Sol Tık  ·  Taş al / bırak / at / pere işle / okey al\n" +
                "  2 sn Basılı Tut  ·  Taşı ters çevir    |    Ctrl + Sol Tık  ·  Çoklu seç\n" +
                "  Numpad 4 / 5 / 6  ·  Soldan çek / Desteden çek / Eldeki taşı sağa at\n" +
                "  V  ·  Yere Ser (dizili perler)    |    X  ·  İşle (Otomatik)\n" +
                "  F  ·  Seçili taşları indir / işle    |    G / H  ·  Perleri / çiftleri diz\n\n" +
                "GÖRÜNÜM VE DÜZEN\n" +
                "  Space  ·  Kuş görünümü    |    R  ·  90° çevir    |    Ctrl + Tık  ·  Per taşı\n" +
                "  Shift  ·  Yakınlaş / atık yığınını aç    |    C  ·  Kamerayı ortala\n\n" +
                "KAHVEHANE VE SOHBET\n" +
                "  E  ·  Sehpa & Eşya    |    B  ·  Çay / Sigara / Tespih    |    O  ·  Halka\n" +
                "  Q  ·  Sigara söndür / fırlat    |    Y / M / N  ·  Radyo / Kanal / +1 dk\n" +
                "  Enter  ·  Sohbet / El Sonu Onayı    |    T  ·  Sözler, çay ısmarla    |    Tab  ·  Defter\n" +
                "  Z  ·  Basılı tut, konuş",
                0, 0, 12, 504, Cream, 282);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = 12;
            txt.lineSpacing = 1.24f;
            pauseControls = txt;

            Action(cc, "← Geri", -186, () =>
            {
                cc.gameObject.SetActive(false);
                if (pauseCard) pauseCard.SetActive(true);
            }, 0, 220, Pine, 40, accentHex: Gold, fontSize: 15);

            cc.gameObject.SetActive(false);
            inGameControlsCard = cc.gameObject;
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
            chatLogText.Plain();
            chatLogText.alignment = TextAnchor.LowerLeft;
            chatLogText.lineSpacing = 1.18f;
            chatLogText.resizeTextForBestFit = false;

            var inputBox = Surface(chatPanel, 0, -68, 356, 36, "111815EE", radius: 9, rimHex: "E9C47E66", gradient: 0.04f);
            inputBox.GetComponent<Image>().raycastTarget = true;
            chatInput = inputBox.gameObject.AddComponent<InputField>();
            chatInput.targetGraphic = inputBox.GetComponent<Image>();
            var txt = Label(inputBox, "", 0, 0, 13, 336, Cream, 30);
            txt.alignment = TextAnchor.MiddleLeft;
            chatInput.textComponent = txt.Plain();
            var ph = Label(inputBox, "Mesaj yaz ve Enter'a bas (Esc kapat)…", 0, 0, 12, 336, HudMuted, 30, FontStyle.Italic);
            ph.alignment = TextAnchor.MiddleLeft;
            chatInput.placeholder = ph;
            chatInput.characterLimit = 140;
            chatInput.gameObject.SetActive(false);
        }

        public void AddChatMessage(int seat, string sender, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string line = $"{sender}: {Lang.Phrase(text)}";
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

        internal bool OverHelpers(Vector2 cursor) => OverCasinoBar(cursor) || OverParlorBar(cursor) || helpers && helpers.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(helpers, cursor);

        static bool CanAutoLayoffClient(Snapshot v)
        {
            if (v == null || v.IsPisti || v.phase == Phase.HandEnd || v.table == null || v.table.Length == 0) return false;
            bool free = v.mode == RuleMode.Free;
            if (!free)
            {
                if (v.turn != v.me || v.phase != Phase.MustDiscard) return false;
                if (v.chairs[v.me].opening == Opening.None) return false;
            }
            var wild = v.Wild;
            int handCount = 0;
            for (int i = 0; i < v.rack.Length; i++) if (v.rack[i] >= 0) handCount++;
            if (handCount == 0) return false;

            var tableMelds = new List<Meld>(v.table.Length);
            foreach (var g in v.table)
            {
                if (g?.ids == null || g.ids.Length < 3) continue;
                var m = Meld.Validate(g.ids.Select(x => new Tile(x)), wild, g.owner);
                if (m != null && m.Kind != MeldKind.Pair) tableMelds.Add(m);
            }
            if (tableMelds.Count == 0) return false;

            for (int i = 0; i < v.rack.Length; i++)
            {
                int id = v.rack[i];
                if (id < 0) continue;
                var tile = new Tile(id);
                if (tile.IsJoker(wild)) continue;
                foreach (var m in tableMelds)
                {
                    if (m.SwapIndex(tile, wild) >= 0) return true;
                    if ((free || handCount > 1) && m.Extend(tile, wild) != null) return true;
                }
            }
            return false;
        }

        public void Hud(Snapshot v)
        {
            if (v.IsDama && v.dama != null)
            {
                DamaHud(v);
                return;
            }
            if (v.IsParlor && v.parlor != null)
            {
                ParlorHud(v);
                return;
            }
            if (v.IsCasino && v.casino != null)
            {
                CasinoHud(v);
                return;
            }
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
                Scoring.RackSummary(v.rack, v.Wild, out points, out rackPairs, out unmeldedNormal, out unmeldedPairs, heldSlot);
            }
            string modeTag = v.mode == RuleMode.Free ? "Serbest" : "Klasik";
            string walletTag = v.stake > 0 ? $"  •  {FormatMoney(v.chairs[v.me].wallet)}" : "";
            string turnName = v.turn == v.me ? "SENDE" : v.chairs[v.turn].name;
            top.text = $"El {v.handNumber}/{v.rounds}  •  Sıra: {turnName}  •  Deste: {v.count}  •  {modeTag}{walletTag}\n" +
                $"Gösterge: {FaceName(new Tile(v.indicator).Printed.Value)}   •   Okey: {FaceName(v.Wild)}";
            int selMask = v.chairs[v.me].selected;
            var selTiles = new System.Collections.Generic.List<Tile>();
            for (int j = 0; j < 30; j++)
                if ((selMask & (1 << j)) != 0 && v.rack[j] >= 0) selTiles.Add(new Tile(v.rack[j]));
            int selPts = selTiles.Count >= 3 ? (Meld.Validate(selTiles, v.Wild)?.Points ?? 0) : 0;
            if (handScoreLabel)
            {
                var opening = v.chairs[v.me].opening;
                string ptsText;
                if (opening == Opening.Pairs)
                {
                    ptsText = rackPairs > 0
                        ? $"Çift Açık ({rackPairs} çift)   •   Kalan: {unmeldedPairs}"
                        : $"Çift Açık   •   Kalan: {unmeldedPairs}";
                }
                else if (opening == Opening.Normal)
                {
                    ptsText = points > 0
                        ? $"El Açık   •   Per: {points}   •   Kalan: {unmeldedNormal}"
                        : $"El Açık   •   Kalan: {unmeldedNormal}";
                }
                else if (rackPairs >= 5 && points < v.openThreshold)
                {
                    ptsText = $"Çift Hazır: {rackPairs}/5   •   Kalan: {unmeldedPairs}";
                }
                else
                {
                    ptsText = $"Açmaya: {points}/{v.openThreshold}" +
                        (rackPairs > 0 ? $"   •   Çift: {rackPairs}/5" : "") +
                        $"   •   Kalan: {unmeldedNormal}";
                }
                if (selTiles.Count > 0) ptsText += $"   •   Seçili: {selPts}";
                handScoreLabel.text = ptsText;
            }
            if (pauseModeLabel)
                pauseModeLabel.text = v.mode == RuleMode.Free
                    ? "Serbest Mod  •  Kuralsız Kahvehane Masası"
                    : "Klasik 101  •  " + (v.penalties ? "Cezalı" : "Cezasız") + "  •  " + RoomRules.RuleSetNames[v.houseRules ? 1 : 0];
            UpdateHint(v);
            bool end = v.phase == Phase.HandEnd;
            if (helpers)
            {
                helpers.gameObject.SetActive(!end);
                if (sortRunsBtn) sortRunsBtn.gameObject.SetActive(v.assisted);
                if (sortPairsBtn) sortPairsBtn.gameObject.SetActive(v.assisted);
                bool canLayoff = CanAutoLayoffClient(v);
                if (autoLayoffBtn)
                {
                    autoLayoffBtn.interactable = canLayoff;
                    SetButtonStyle(autoLayoffBtn, canLayoff ? "186B4EF0" : "1A1E1C99", canLayoff ? "FFD166" : "6E7570");
                }
                if (v.assisted)
                {
                    if (autoOpenBtn) autoOpenBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 0f);
                    if (autoLayoffBtn) autoLayoffBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(141f, 0f);
                    helpers.anchoredPosition = new Vector2(0f, -54f);
                    helpers.sizeDelta = new Vector2(376f, 28f);
                }
                else
                {
                    if (autoOpenBtn) autoOpenBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-50f, 0f);
                    if (autoLayoffBtn) autoLayoffBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(50f, 0f);
                    helpers.anchoredPosition = new Vector2(-88f, -54f);
                    helpers.sizeDelta = new Vector2(200f, 28f);
                }
            }
            string title = end ? (v.winner < 0 ? "Deste bitti" : v.chairs[v.winner].name + " bitirdi") +
                (v.finalized ? "   /   Kesin" : "   /   Geçici") : "PUAN TABLOSU";
            string footer = end ? (v.finalized ? "Yeni el 10 saniye içinde" : "Onaylamak için Enter") : "";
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
            next.gameObject.SetActive(app.Host && v.finalized && !(v.matchOver && CareerMode.AtTable));
            UpdateYazBoz(v);
            UpdateTurnTimerHud(v);
        }

        void UpdateTurnTimerHud(Snapshot v)
        {
            if (!turnTimerBox || !turnTimerFill || !turnTimerLabel) return;
            bool show = v != null && v.playing && v.turnSeconds > 0 && v.turnRemaining >= 0f &&
                (v.IsDama ? (v.dama != null && v.dama.stage == 0)
                    : v.IsPisti ? (v.pisti != null && v.pisti.stage == 0) : v.phase != Phase.HandEnd);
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
            if (pauseControls && !pauseControls.Said().StartsWith("Pişti"))
                pauseControls.text =
                    "Pişti  ·  Sıra sendeyken elindeki karta bak ve sol tıkla ortaya at\n" +
                    "Üst kartla aynı sayı yığını alır   |   Vale yerdeki tüm kartları alır\n" +
                    "Tek kart üstüne aynısı PİŞTİ: 10 puan   |   Vale Piştisi: 20 puan\n" +
                    "As & Vale: 1  ·  Sinek 2'li: 2  ·  Karo 10'lu: 3  ·  Çok kart: +3\n" +
                    "Space  ·  Kuş görünümü (fareyle kart seç)   |   Tab  ·  Puan tablosu\n" +
                    "E  ·  Sehpa & Radyo (Çay, Sigara, Paket, Çakmak, Tespih)\n" +
                    "B  ·  Çay iç / Sigara çek / Tespih çek   |   O  ·  Duman halkası\n" +
                    "Q  ·  Sigara söndür / fırlat   |   Y / M / N  ·  Radyo / Kanal / +1 dk\n" +
                    "Enter  ·  Sohbet   |   T  ·  Sözler   |   C  ·  Kamera ortala";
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
            next.gameObject.SetActive(app.Host && v.finalized && !(v.matchOver && CareerMode.AtTable));
            UpdateYazBoz(v);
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
            yazBozTitle = NoteLabel(paper, "KAHVEHANE YAZ-BOZ DEFTERİ", 24, 222, 26, 620, PenDark, 36, FontStyle.Bold);
            yazBozSub = NoteLabel(paper, "", 24, 192, 15, 620, PenRed, 24, FontStyle.Bold);

            // Left margin column for hand rows ("1. El", "2. El", ...) aligned directly with yazBozScoreCols
            yazBozRowLabels = NoteLabel(paper, "", -306, 26, 15, 76, PenRed, 212, FontStyle.Bold, TextAnchor.UpperRight);
            yazBozRowLabels.lineSpacing = 1.24f;
            yazBozRowLabels.resizeTextForBestFit = true;
            yazBozRowLabels.resizeTextMinSize = 8;
            yazBozRowLabels.resizeTextMaxSize = 15;

            // Left margin column for summary rows ("TOPLAM", "SIRA", "ÖDEME", "KASA") aligned directly with yazBozSummaryCols
            yazBozSummaryLabels = NoteLabel(paper, "", -306, -124, 14, 76, PenRed, 96, FontStyle.Bold, TextAnchor.UpperRight);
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
                yazBozNameCols[i] = NoteLabel(paper, "", cx, 152, 17, colW - 8, PenDark, 32, FontStyle.Bold);
                yazBozNameCols[i].resizeTextForBestFit = true;
                yazBozNameCols[i].resizeTextMinSize = 11;
                yazBozNameCols[i].resizeTextMaxSize = 17;

                yazBozScoreCols[i] = NoteLabel(paper, "", cx, 26, 15, colW - 10, PenBlue, 212, FontStyle.Bold, TextAnchor.UpperCenter);
                yazBozScoreCols[i].lineSpacing = 1.24f;
                yazBozScoreCols[i].resizeTextForBestFit = true;
                yazBozScoreCols[i].resizeTextMinSize = 8;
                yazBozScoreCols[i].resizeTextMaxSize = 15;

                yazBozSummaryCols[i] = NoteLabel(paper, "", cx, -124, 14, colW - 6, PenDark, 96, FontStyle.Bold, TextAnchor.UpperCenter);
                yazBozSummaryCols[i].lineSpacing = 1.22f;
                yazBozSummaryCols[i].resizeTextForBestFit = true;
                yazBozSummaryCols[i].resizeTextMinSize = 10;
                yazBozSummaryCols[i].resizeTextMaxSize = 14;
            }

            // Ink divider line above totals & payouts
            Box(paper, 44, -74, 594, 2f, "1B2438AA");

            yazBozFooter = NoteLabel(paper, "", 24, -186, 16, 636, PenDark, 36, FontStyle.Bold);
            yazBozFooter.resizeTextForBestFit = true;
            yazBozFooter.resizeTextMinSize = 12;
            yazBozFooter.resizeTextMaxSize = 16;

            yazBozInspect = NoteButton(paper, "👁  Masaya Bak", -228,
                () => { inspectingTable = true; Lock(); },
                x: -188, w: 204, h: 42, inkHex: NotebookInk, fontSize: 19, stamped: true, rimHex: "1B335C88");
            yazBozInspect.gameObject.SetActive(false);

            yazBozConfirm = NoteButton(paper, "✓  Onayla (Enter)", -228,
                () => app.link?.Send(Intent.ConfirmEnd),
                x: 84, w: 248, h: 42, inkHex: NotebookGreen, fontSize: 20, stamped: true, rimHex: "175C36AA");
            yazBozConfirm.gameObject.SetActive(false);

            yazBozLeave = NoteButton(paper, "←  Ana Menü", -228,
                () => app.Leave(),
                x: -188, w: 204, h: 42, inkHex: NotebookRed, fontSize: 19, stamped: true, rimHex: "A8231B88");
            yazBozLeave.gameObject.SetActive(false);

            yazBozNext = NoteButton(paper, "◆  Yeni El", -228,
                () => { if (app.View != null && app.View.matchOver) app.NewMatch(); else app.link?.Send(Intent.NewHand); },
                x: 84, w: 248, h: 42, inkHex: NotebookGreen, fontSize: 20, stamped: true, rimHex: "175C36AA");

            boardBack.gameObject.SetActive(false);
            yazBoz = boardBack;
        }

        readonly string[] yazBozFull = { "", "", "", "" }, yazBozSums = { "", "", "", "" };
        float writingFrom = -1f;

        // Yeni elin puanları deftere kalemle yazılır gibi sırayla belirir; en son toplam gelir.
        void WriteYazBoz(bool open)
        {
            if (!open) { writingFrom = -1f; return; }
            if (writingFrom < 0f) writingFrom = Time.time;
            float t = Time.time - writingFrom - .25f;
            for (int s = 0; s < 4; s++)
            {
                string full = yazBozFull[s];
                int line = full.LastIndexOf('\n') + 1;
                int shown = Mathf.Clamp(Mathf.FloorToInt((t - s * .3f) / .08f), 0, full.Length - line);
                string text = full.Substring(0, line + shown), sum = t > 1.5f ? yazBozSums[s] : "";
                if (yazBozScoreCols[s].text != text) yazBozScoreCols[s].text = text;
                if (yazBozSummaryCols[s].text != sum) yazBozSummaryCols[s].text = sum;
            }
        }

        void UpdateYazBoz(Snapshot v)
        {
            if (!yazBoz || v == null) return;
            if (v.IsDama && v.dama != null)
            {
                UpdateYazBozDama(v);
                return;
            }
            if (v.IsPisti && v.pisti != null)
            {
                if (yazBozLeave) yazBozLeave.gameObject.SetActive(false);
                UpdateYazBozPisti(v);
                return;
            }
            if (yazBozLeave) yazBozLeave.gameObject.SetActive(false);
            // Defter hem Tab canlı puan tablosu olarak hem de her el sonunda açılır.
            bool liveTab = v.phase != Phase.HandEnd;
            bool over = v.matchOver;

            // Beraberliklerde kararlı rastgele sıra: her el başında bir kez karıştırılır.
            if (yazBozTieHand != v.handNumber)
            {
                yazBozTieHand = v.handNumber;
                for (int i = 0; i < 4; i++) yazBozTieOrder[i] = i;
                for (int i = 3; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (yazBozTieOrder[i], yazBozTieOrder[j]) = (yazBozTieOrder[j], yazBozTieOrder[i]);
                }
            }

            // Oyuncuları güncel sıralamalarına göre (düşük toplam = 1.) 1, 2, 3, 4 olarak sırala.
            int StandingScore(int s) => v.teams ? v.chairs[s].teamTotal : v.chairs[s].total;
            var rankedSeats = Enumerable.Range(0, 4)
                .OrderBy(s => over && v.chairs[s].matchRank > 0 ? v.chairs[s].matchRank : StandingScore(s))
                .ThenBy(s => StandingScore(s))
                .ThenBy(s => Array.IndexOf(yazBozTieOrder, s))
                .ToArray();

            string stakeNote = v.stake > 0
                ? $"Masa Bahsi: {FormatMoney(v.stake)}   •   Pot: {FormatMoney(v.stake * 4)}"
                : "Bahissiz Dostluk Maçı";
            int completedHands = v.handScoresFlat != null ? v.handScoresFlat.Length / 4 : 0;
            bool pending = !liveTab && !v.finalized && v.phase == Phase.HandEnd;
            int handNo = completedHands + (pending ? 1 : 0);
            int left = Math.Max(0, v.rounds - handNo);

            if (yazBozTitle)
                yazBozTitle.text = liveTab ? "YAZ-BOZ DEFTERİ  ·  CANLI" : "KAHVEHANE YAZ-BOZ DEFTERİ";
            yazBozSub.text = liveTab
                ? $"EL {v.handNumber}/{v.rounds} DEVAM EDİYOR   •   {stakeNote}"
                : over
                    ? $"{v.rounds} EL TAMAMLANDI   •   {stakeNote}"
                    : $"{handNo}. EL TAMAMLANDI   •   {(left > 0 ? left + " el kaldı" : "Son el")}   •   {stakeNote}";

            int shownHands = Math.Min(completedHands, 20);
            int startHand = completedHands - shownHands;

            var rowSb = new System.Text.StringBuilder();
            for (int h = startHand; h < completedHands; h++)
                rowSb.AppendLine($"{h + 1}. El");
            if (liveTab) rowSb.AppendLine($"{v.handNumber}. El (Ceza)");
            else if (pending || completedHands == 0) rowSb.AppendLine($"{completedHands + 1}. El" + (pending ? "*" : ""));
            yazBozRowLabels.text = rowSb.ToString().TrimEnd();

            var sumLabelSb = new System.Text.StringBuilder();
            sumLabelSb.AppendLine("TOPLAM");
            sumLabelSb.AppendLine("SIRA");
            if (over && v.stake > 0)
            {
                sumLabelSb.AppendLine("ÖDEME");
                sumLabelSb.AppendLine("KASA");
            }
            else if (liveTab && v.stake > 0)
            {
                sumLabelSb.AppendLine("KASA");
            }
            if (yazBozSummaryLabels) yazBozSummaryLabels.text = sumLabelSb.ToString().TrimEnd();

            for (int col = 0; col < 4; col++)
            {
                int s = rankedSeats[col];
                int rankNum = col + 1;
                var c = v.chairs[s];
                string crown = over && c.matchRank == 1 ? "★ " : "";
                string mark = liveTab
                    ? (s == v.turn ? " ▸" : "")
                    : (!over && !v.finalized && c.confirmed ? " ✓" : "");
                yazBozNameCols[col].text = $"{crown}{rankNum}. {c.name}{mark}";
                yazBozNameCols[col].color = ColorOf(over && c.matchRank == 1 ? "962920" : (liveTab && s == v.turn) ? NotebookGreen : "1B2438");

                var colSb = new System.Text.StringBuilder();
                for (int h = startHand; h < completedHands; h++)
                    colSb.AppendLine(v.handScoresFlat[h * 4 + s].ToString());
                if (liveTab) colSb.AppendLine(c.penalty > 0 ? $"+{c.penalty}" : "—");
                else if (pending || completedHands == 0) colSb.AppendLine(c.score.ToString());
                yazBozFull[col] = colSb.ToString().TrimEnd();
                if (liveTab) yazBozScoreCols[col].text = yazBozFull[col];

                string rankLabel = over
                    ? (c.matchRank switch
                    {
                        1 => "1. (Kazanan)",
                        2 => v.stake > 0 && c.matchPayout == v.stake ? "2. (İade)" : "2.",
                        3 => "3.",
                        4 => "4.",
                        _ => $"{rankNum}."
                    })
                    : $"{rankNum}.";

                var sumSb = new System.Text.StringBuilder();
                sumSb.AppendLine(v.teams ? $"{c.total} (T:{c.teamTotal})" : c.total.ToString());
                sumSb.AppendLine(rankLabel);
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
                else if (liveTab && v.stake > 0)
                {
                    sumSb.AppendLine(FormatMoney(c.wallet));
                }
                yazBozSums[col] = sumSb.ToString().TrimEnd();
                if (liveTab) yazBozSummaryCols[col].text = yazBozSums[col];
                yazBozSummaryCols[col].color = ColorOf(!over ? "1B2438" : c.matchRank == 1 ? "146636" : c.matchNet < 0 ? "962920" : "1B2438");
            }

            if (liveTab)
            {
                string teamLine = v.teams
                    ? $"Takım A: {v.chairs[0].teamTotal}   •   Takım B: {v.chairs[1].teamTotal}   •   Tab bırakınca masaya dön"
                    : "Tab tuşunu bırakınca masaya dönersin";
                yazBozFooter.text = teamLine;
            }
            else if (over)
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
                    ? $"{who}   •   * Geçici puan   •   Onaylamak için Enter"
                    : $"{who}   •   " + (app.Host ? "Yeni el 10 saniye içinde başlar" : "Kurucunun yeni eli başlatması bekleniyor");
            }
            if (yazBozInspect)
                yazBozInspect.gameObject.SetActive(!liveTab);
            if (yazBozConfirm)
                yazBozConfirm.gameObject.SetActive(!liveTab && !v.finalized && !v.chairs[v.me].confirmed);
            if (yazBozNext)
            {
                yazBozNext.gameObject.SetActive(!liveTab && app.Host && v.finalized && !(v.matchOver && CareerMode.AtTable));
                yazBozNext.GetComponentInChildren<Text>(true).text = over ? "◆  Yeni Maç Başlat" : "◆  Yeni El";
            }
        }

        // Pişti için aynı diegetik Yaz-Boz Defteri düzeni (canlı Tab ve el/maç sonu ekranı).
        void UpdateYazBozPisti(Snapshot v)
        {
            var p = v.pisti;
            bool liveTab = p.stage == 0;
            bool over = p.stage == 2;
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

            if (yazBozTieHand != v.handNumber)
            {
                yazBozTieHand = v.handNumber;
                yazBozTieOrder[0] = UnityEngine.Random.Range(0, 2);
                yazBozTieOrder[1] = 1 - yazBozTieOrder[0];
            }

            var rankedSides = new[] { 0, 1 }
                .OrderByDescending(s => over && p.winner == s ? int.MaxValue : p.totals[s])
                .ThenBy(s => Array.IndexOf(yazBozTieOrder, s))
                .ToArray();

            string stakeNote = v.stake > 0
                ? $"Bahis: {FormatMoney(v.stake)}   •   Pot: {FormatMoney(v.stake * (v.pistiFour ? 4 : 2))}"
                : "Bahissiz Dostluk Maçı";
            if (yazBozTitle)
                yazBozTitle.text = over ? "PİŞTİ  ·  MAÇ SONU" : liveTab ? "PİŞTİ DEFTERİ  ·  CANLI" : $"PİŞTİ  ·  {v.handNumber}. EL SONU";
            yazBozSub.text = $"Hedef: {p.target} Sayı   •   {stakeNote}";

            yazBozRowLabels.text = p.stage != 0 && p.lastCards != null
                ? "Kart\nKart P.\nPişti\nÇok Kart\nEl Top."
                : "Alınan\nPişti";
            var sumLbl = new System.Text.StringBuilder("TOPLAM\nSIRA");
            if (over && v.stake > 0) sumLbl.Append("\nÖDEME\nKASA");
            else if (v.stake > 0) sumLbl.Append("\nKASA");
            yazBozSummaryLabels.text = sumLbl.ToString();

            for (int col = 0; col < 4; col++)
            {
                if (col >= 2)
                {
                    yazBozNameCols[col].text = "";
                    yazBozFull[col] = "";
                    yazBozSums[col] = "";
                    yazBozScoreCols[col].text = "";
                    yazBozSummaryCols[col].text = "";
                    continue;
                }
                int side = rankedSides[col];
                string crown = over && p.winner == side ? "★ " : "";
                string head = v.pistiFour ? $"{crown}{col + 1}. {SideName(side)}" : $"{crown}{col + 1}. {SideName(side)}";
                yazBozNameCols[col].text = head;
                yazBozNameCols[col].color = ColorOf(over && p.winner == side ? "962920" : "1B2438");

                var colSb = new System.Text.StringBuilder();
                if (p.stage != 0 && p.lastCards != null)
                {
                    int handTot = p.lastCardPoints[side] + p.lastPistiPoints[side] + p.lastMajority[side];
                    colSb.AppendLine(p.lastCards[side].ToString());
                    colSb.AppendLine(p.lastCardPoints[side].ToString());
                    colSb.AppendLine(p.lastPistiPoints[side].ToString());
                    colSb.AppendLine(p.lastMajority[side] > 0 ? "+3" : "—");
                    colSb.AppendLine(handTot.ToString());
                }
                else
                {
                    colSb.AppendLine($"{p.sideCards[side]} kart");
                    colSb.AppendLine(p.sidePistis[side].ToString());
                }
                yazBozFull[col] = colSb.ToString().TrimEnd();
                if (liveTab) yazBozScoreCols[col].text = yazBozFull[col];

                var sumSb = new System.Text.StringBuilder();
                sumSb.AppendLine($"{p.totals[side]} / {p.target}");
                sumSb.AppendLine(over && p.winner == side ? "1. (Kazanan)" : $"{col + 1}.");
                int repSeat = p.players.First(s => p.Side(s) == side);
                var repChair = v.chairs[repSeat];
                if (over && v.stake > 0)
                {
                    string netStr = repChair.matchNet >= 0 ? $"+{FormatMoney(repChair.matchNet)}" : $"-{FormatMoney(-repChair.matchNet)}";
                    sumSb.AppendLine(netStr);
                    sumSb.AppendLine(FormatMoney(repChair.wallet));
                }
                else if (v.stake > 0)
                {
                    sumSb.AppendLine(FormatMoney(repChair.wallet));
                }
                yazBozSums[col] = sumSb.ToString().TrimEnd();
                if (liveTab) yazBozSummaryCols[col].text = yazBozSums[col];
                yazBozSummaryCols[col].color = ColorOf(!over ? "1B2438" : p.winner == side ? "146636" : "962920");
            }

            string teamNote = v.pistiFour ? $"({SideMembers(rankedSides[0])}  vs  {SideMembers(rankedSides[1])})   •   " : "";
            yazBozFooter.text = over
                ? $"{teamNote}Şampiyon: {SideName(p.winner)}" + (app.Host ? "" : "   •   Kurucu bekleniyor")
                : liveTab
                    ? $"{teamNote}Tab tuşunu bırakınca masaya dönersin"
                    : $"{teamNote}Yeni el birkaç saniye içinde başlar";
            if (yazBozInspect) yazBozInspect.gameObject.SetActive(false);
            if (yazBozConfirm) yazBozConfirm.gameObject.SetActive(false);
            if (yazBozNext)
            {
                yazBozNext.gameObject.SetActive(!liveTab && app.Host && v.finalized && !(v.matchOver && CareerMode.AtTable));
                yazBozNext.GetComponentInChildren<Text>(true).text = over ? "◆  Yeni Maç Başlat" : "◆  Yeni El";
            }
        }

        // Deste bittiğinde sıra ancak soldaki taş işine yarıyorsa sana gelir.
        internal static bool LastTileChance(Snapshot v) => !v.IsPisti && !v.IsCasino && !v.IsParlor && v.playing &&
            v.count == 0 && v.turn == v.me && v.phase == Phase.MustDraw;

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
            else if (app.TopDown && (v.IsCasino || v.IsParlor))
                text = "Fareyle düğmelere ve masaya tıkla   •   [Space] Masaya Dön";
            else if (app.TopDown)
                text = "[Sol Tık] Al / Bırak   •   [Ctrl + Sol Tık] Per Taşı   •   [V] Yere Ser   •   [Space] Masaya Dön";
            else if (LastTileChance(v))
                text = "Deste bitti: soldaki taşı alıp kullanabilirsin   •   Ortaya tıklarsan el biter";
            else if (myChair.prop == PropState.CigaretteUnlit)
                text = "Sigarayı yakmak için sehpadaki çakmağa bakıp [E] tuşuna bas";
            else if (myChair.prop == PropState.CigaretteLighting)
                text = "Sigara yakılıyor…";
            else if (myChair.prop == PropState.TeaClink)
                text = "Kaşık tıngırdatılıyor… Cemal Dayı taze çay getiriyor!";
            bool show = !string.IsNullOrEmpty(text) && !resume.activeSelf && !app.RadioOpen && !app.EmoteOpen;
            hintBox.SetActive(show);
            // Kumar çubuğu açıkken ipucu onun üstünde durur.
            if (show) ((RectTransform)hintBox.transform).anchoredPosition = new Vector2(0, casinoBar && casinoBar.gameObject.activeInHierarchy ? 162 : app.board?.Sport != null ? 84
                : parlorBar && parlorBar.gameObject.activeInHierarchy && (RoomRules.IsPartyGame(v.game) || RoomRules.IsDiceGame(v.game) || RoomRules.IsBoardGame(v.game)) ? 22 + parlorBar.sizeDelta.y : 20);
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
            if (Application.isBatchMode || (app.View?.phase == Phase.HandEnd && !inspectingTable) || Keyboard.current?.tabKey.isPressed == true) return;
            EventSystem.current?.SetSelectedGameObject(null);
            if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
            if (inGameControlsCard) inGameControlsCard.SetActive(false);
            if (inGameFriendsCard)
            {
                app.Messaging?.SetActivePeer(null);
                inGameFriendsCard.SetActive(false);
            }
            tabPeeking = false;
            resume.SetActive(false);
            dot.SetActive(!app.CursorFree);
            Cursor.lockState = app.CursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = app.CursorFree;
            lockedAt = Time.frameCount;
        }

        bool resumeForScores;
        internal static bool IgnoreFocus; // ekran görüntüsü çalıştırması: pencere önde değilken oyun menüsü açılmasın

        public void OnFocusChanged(bool hasFocus)
        {
            if (Application.isBatchMode || IgnoreFocus) return;
            if (!hasFocus)
            {
                if (app.View?.playing == true && resume && !resume.activeSelf && !app.CursorFree && !ChatOpen)
                {
                    if (app.RadioOpen) app.SetRadioOpen(false);
                    if (emoteWheel) emoteWheel.gameObject.SetActive(false);
                    if (radioPanel) radioPanel.gameObject.SetActive(false);
                    tabPeeking = false;
                    resume.SetActive(true);
                    if (pauseCard) pauseCard.SetActive(true);
                    if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
                    if (inGameControlsCard) inGameControlsCard.SetActive(false);
                    if (inGameFriendsCard) inGameFriendsCard.SetActive(false);
                    if (dot) dot.SetActive(false);
                    app.board?.ClearHover();
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
            if (!ChatOpen && !(inGameFriendsInput && inGameFriendsInput.isFocused))
                EventSystem.current?.SetSelectedGameObject(null);
            SyncCursorForCurrentState();
        }

        public void SyncCursorForCurrentState()
        {
            if (Application.isBatchMode) return;
            var v = app.View;
            if (v == null || !v.playing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
            bool overlayOpen = (resume && resume.activeSelf) || ChatOpen || app.CursorFree ||
                v.phase == Phase.HandEnd || (v.IsPisti && v.finalized);
            Cursor.lockState = overlayOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = overlayOpen;
            if (dot) dot.SetActive(!overlayOpen);
        }

        public bool Tick(Snapshot v)
        {
            AwayStrip(v);
            SportFrame(v);
            PartyFrame(v);
            TableOverlays(v); // her kare: zar durunca ve sonuç süresi bitince hemen tepki versin
            if (BookletTick(v)) return false; // ilk oturuşta oyun rehberi açık: masa girdisi işlenmez
            if (v.IsCasino) CasinoKeys(v);
            // El sonu sahnesi (son taş/kart, kazanan, süpürme/çevrilen ıstakalar) bitince defter açılır; tıklayan sahneyi geçer.
            bool endScene = (v.phase == Phase.HandEnd || ((v.IsPisti || v.IsDama) && v.finalized)) && app.board?.EndScene == true;
            if (endScene && Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                app.board.SkipEndScene();
                endScene = false;
            }
            bool tabHeld = Keyboard.current?.tabKey.isPressed == true;
            if (v.phase != Phase.HandEnd) inspectingTable = false;
            if (inspectingTable && (tabHeld || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
                inspectingTable = false;
            if (returnToScoreBtn) returnToScoreBtn.gameObject.SetActive(inspectingTable && v.phase == Phase.HandEnd);
            bool handEnded = (v.phase == Phase.HandEnd && !endScene && !inspectingTable) || ((v.IsPisti || v.IsDama) && v.finalized && !endScene);
            bool showScores = handEnded || tabHeld;
            if (tabPeeking && !tabHeld && !handEnded)
            {
                tabPeeking = false;
                bool keepOpen = (inGameSettingsCard && inGameSettingsCard.activeSelf) ||
                    (inGameFriendsCard && inGameFriendsCard.activeSelf);
                if (resume && resume.activeSelf && !keepOpen) Lock();
            }
            bool showYazBoz = !v.IsCasino && !v.IsParlor && showScores && !endScene && yazBoz;
            bool isLiveTab = v.IsDama ? (v.dama != null && v.dama.stage == 0)
                : v.IsPisti ? (v.pisti != null && v.pisti.stage == 0) : v.phase != Phase.HandEnd;
            if (showYazBoz && isLiveTab)
            {
                writingFrom = -1f;
                for (int s = 0; s < 4; s++)
                {
                    if (yazBozScoreCols[s]) yazBozScoreCols[s].text = yazBozFull[s];
                    if (yazBozSummaryCols[s]) yazBozSummaryCols[s].text = yazBozSums[s];
                }
            }
            else
            {
                WriteYazBoz(showYazBoz);
            }
            scores.gameObject.SetActive(showScores && !showYazBoz);
            if (yazBoz) yazBoz.gameObject.SetActive(showYazBoz);
            bool showSettings = inGameSettingsCard && inGameSettingsCard.activeSelf;
            bool showControls = inGameControlsCard && inGameControlsCard.activeSelf && !showScores;
            bool showFriends = inGameFriendsCard && inGameFriendsCard.activeSelf && !showScores;
            if (inGameControlsCard && showScores) inGameControlsCard.SetActive(false);
            if (inGameFriendsCard && showScores)
            {
                app.Messaging?.SetActivePeer(null);
                inGameFriendsCard.SetActive(false);
            }
            if (VoiceCardOpen && (showScores || !resume.activeSelf)) CloseVoiceCard();
            // Ayarlar açıkken el sonu/Tab gibi olaylarla bile kendiliğinden kapanmasın; yalnız Geri veya Esc kapatsın.
            if (showSettings && showScores)
            {
                scores.gameObject.SetActive(false);
                if (yazBoz) yazBoz.gameObject.SetActive(false);
            }
            if (pauseCard) pauseCard.SetActive(!showScores && !showSettings && !showControls && !showFriends && !VoiceCardOpen);
            if (resume && resume.activeSelf && pauseCard && pauseCard.activeSelf) RefreshPauseFriendsLabel();
            if (emoteWheel) emoteWheel.gameObject.SetActive(!resume.activeSelf && !showScores && app.EmoteOpen);
            bool yPressed = Keyboard.current?.yKey.wasPressedThisFrame == true;
            if (resume.activeSelf && yPressed && !showScores && !showSettings && !showFriends)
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
            // Bahis kutusuna yazılırken (ya da Enter ile yeni bitirilmişken) Enter/Esc sohbeti ve menüyü açmasın.
            if (betField && (betField.isFocused || betEditFrame >= Time.frameCount - 1)) return false;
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
            if (resume.activeSelf && escPressed && (!showScores || showSettings))
            {
                if (inGameSettingsCard && inGameSettingsCard.activeSelf)
                {
                    prefs.Apply(true);
                    inGameSettingsCard.SetActive(false);
                    if (pauseCard) pauseCard.SetActive(!showScores);
                    return false;
                }
                if (HandleInGameFriendsEscape())
                    return false;
                if (inGameControlsCard && inGameControlsCard.activeSelf)
                {
                    inGameControlsCard.SetActive(false);
                    if (pauseCard) pauseCard.SetActive(true);
                    return false;
                }
                Lock();
                return false;
            }
            if (resume.activeSelf && showSettings)
                return false;
            bool altHeld = Keyboard.current?.altKey.isPressed == true;
            bool tableCursorGame = v.IsCasino || v.IsParlor || v.IsDama;
            if (!Application.isBatchMode && !resume.activeSelf && !showScores && tableCursorGame)
            {
                // İmleci açık masalarda (Dama/Kumar/Kart/Zar) Alt basılıyken etrafa bakış için imleci anında kilitle;
                // ESC duraklatma menüsü yalnızca ESC veya odak kaybıyla açılsın.
                var wantLock = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
                if (Cursor.lockState != wantLock)
                {
                    Cursor.lockState = wantLock;
                    Cursor.visible = freeCursor;
                }
            }
            bool lostLock = !freeCursor && !prevFreeCursor && !altHeld && !tableCursorGame && Cursor.lockState != CursorLockMode.Locked;
            prevFreeCursor = freeCursor;
            bool away = !app.RadioOpen && !Application.isFocused || lostLock;
            if (!resume.activeSelf && (showScores || escPressed || away && !IgnoreFocus))
            {
                if (app.RadioOpen) app.SetRadioOpen(false);
                tabPeeking = tabHeld && !handEnded && !escPressed;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                dot.SetActive(false);
                if (emoteWheel) emoteWheel.gameObject.SetActive(false);
                if (radioPanel) radioPanel.gameObject.SetActive(false);
                resume.SetActive(true);
                resumeForScores = showScores;
                app.board.ClearHover();
            }
            else if (resume.activeSelf && resumeForScores && !showScores && !showSettings && !showFriends && v.phase != Phase.HandEnd && (Application.isFocused || IgnoreFocus))
            {
                // Puan tablosu için açılmıştı: yeni el gelince (ya da Tab bırakılınca) menü kalmasın, dağıtım görünsün.
                resumeForScores = false;
                Lock();
                return false;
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
