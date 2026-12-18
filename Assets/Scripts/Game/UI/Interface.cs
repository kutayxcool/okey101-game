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
        Transform page, card, scores, preview;
        GameObject resume, dot, leave;
        int lockedAt;
        Text top, bottom, scoreboard, hint;
        Button next;
        float hide;
        string rackKey;
        int points;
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
            Label(card, host ? "Bağlantı noktası" : "Sunucu IPv4 adresi      /      Port", 0, 100, 20);
            var ip = host ? null : Field(prefs.address, 40, 236, -64);
            var port = Field(prefs.port.ToString(), 40, host ? 364 : 114, host ? 0 : 125);
            port.contentType = InputField.ContentType.IntegerNumber;
            Action(card, host ? "Masayı Kur" : "Bağlan", -60,
                () => app.Connect(host, ip ? ip.text : "127.0.0.1", port.text));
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
            Cycle(-217, () => "Kural denetimi   /   " + (prefs.mode == RuleMode.Strict ? "Sıkı" : "Serbest"),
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
            Label(card, $"{addresses}    /    {prefs.port}", 0, 124, 17, 430, Gold, 78);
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
            var info = Box(page, 0, 0, 414, 51, "241912B8");
            info.anchorMin = info.anchorMax = info.pivot = new Vector2(0, 1);
            info.anchoredPosition = new Vector2(10, -10);
            top = Label(info, "", 0, 0, 16, 394, height: 48);
            top.alignment = TextAnchor.MiddleLeft;
            top.resizeTextForBestFit = true;
            top.resizeTextMinSize = 12;
            top.resizeTextMaxSize = 16;
            var keys = Box(page, 0, 0, 984, 40, "241912EE");
            keys.anchorMin = keys.anchorMax = new Vector2(.5f, 0);
            keys.anchoredPosition = new Vector2(0, 34);
            bottom = Label(keys, "", 0, 0, 15, 972, height: 38);
            hint = Label(Box(keys, 0, 43, 404, 36, "143E36ED"), "", 0, 0, 18, 400, Gold);
            var overlay = Box(page, 0, 0, 0, 0, "11090555");
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var resumeButton = overlay.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = overlay.GetComponent<Image>();
            resumeButton.targetGraphic.raycastTarget = true;
            resumeButton.transition = Selectable.Transition.None;
            resumeButton.onClick.AddListener(Lock);
            resume = overlay.gameObject;
            Label(Box(overlay, 0, 0, 390, 58, "241912ED"), "Devam etmek için tıkla", 0, 0, 22);
            scores = Box(page, 0, 0, 620, 454, "211710F9");
            scores.GetComponent<Image>().raycastTarget = true;
            scoreboard = Label(scores, "", 0, 26, 21, 600, Cream, 356);
            next = Action(scores, "Yeni El", -170, () => app.link.Send(Intent.NewHand));
            scores.gameObject.SetActive(false);
            leave = Action(page, "Masadan Ayrıl", 0, () => app.Leave(), w: 186, bg: "703522").gameObject;
            var corner = (RectTransform)leave.transform;
            corner.anchorMin = corner.anchorMax = Vector2.one;
            corner.anchoredPosition = new Vector2(-106, -36);
            Lock();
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
            string key = v.indicator + "/" + string.Join(",", v.rack);
            if (key != rackKey)
            {
                rackKey = key;
                points = HandPlanner.PlanHand(v.rack.Where(i => i >= 0).Select(i => new Tile(i)), v.Wild).Points;
            }
            top.text = $"Sıra: {v.chairs[v.turn].name}    •    Deste: {v.count}\n" +
                $"Gösterge: {FaceName(new Tile(v.indicator).Printed.Value)}    Okey: {FaceName(v.Wild)}    Açmaya: {points}/101";
            bottom.text = "Fareyle bak    Sol: Al    Sağ: Bırak    Ctrl + Sol: Seç    Shift + Sağ: Okey değiştir    Boşluk: Ortala    E: Al/Bırak    B: İç    Tab: Puan    Esc: Menü";
            hint.text = v.turn != v.me ? "Sıra bekleniyor" : v.phase == Phase.MustDraw ? "Ortadan çek veya soldan al" :
                v.taken >= 0 ? "Soldan aldığın taşı kullan" : "Sağındaki alana taş at";
            bool end = v.phase == Phase.HandEnd;
            scoreboard.text = (end ? (v.winner < 0 ? "Deste bitti" : v.chairs[v.winner].name + " bitirdi") +
                (v.finalized ? "   /   Kesin" : "   /   Geçici") : "PUAN TABLOSU") + "\n\n" +
                string.Join("\n\n", v.chairs.Select(c => $"{c.name}{(c.bot ? " (bot)" : "")}     " +
                (end ? $"El {c.score}" : $"Ceza {c.penalty}") + $"     Toplam {c.total}" + (c.confirmed ? "    Onayladı" : ""))) +
                (end ? v.finalized ? "\n\nYeni el 10 saniye içinde" : "\n\nOnaylamak için K" : "");
            next.gameObject.SetActive(app.Host && v.finalized);
        }

        void Lock()
        {
            if (Application.isBatchMode || app.View?.phase == Phase.HandEnd || Keyboard.current?.tabKey.isPressed == true) return;
            EventSystem.current?.SetSelectedGameObject(null);
            resume.SetActive(false);
            leave.SetActive(false);
            dot.SetActive(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            lockedAt = Time.frameCount;
        }

        public bool Tick(Snapshot v)
        {
            bool showScores = v.phase == Phase.HandEnd || Keyboard.current?.tabKey.isPressed == true;
            scores.gameObject.SetActive(showScores);
            if (!resume.activeSelf && (showScores || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                !Application.isFocused || Cursor.lockState != CursorLockMode.Locked))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                dot.SetActive(false);
                resume.SetActive(true);
                leave.SetActive(true);
                app.board.ClearHover();
            }
            // Never pass the click that closed the overlay through to the table.
            return !resume.activeSelf && Time.frameCount > lockedAt;
        }

        public void Toast(string message)
        {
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
