using System;
using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Ana menü: okey masasının ortasında duran yaz-boz defteri. Defter dünya uzayında bir tuvaldir;
    /// satırlar elle yazılmış gibi görünür, üzerine gelince kırmızı ok çıkar ve kalem o satıra kayar,
    /// tıklayınca satırın altı çizilir ve ilgili sayfa açılır.
    /// </summary>
    internal sealed class MenuNotebook : MonoBehaviour
    {
        public struct Entry
        {
            public string Text;
            public int Badge;
            public bool Danger;
            public Action Act;
        }

        // Tuval ölçüleri (piksel) ve dünyaya ölçek: 720 x 1000 px -> yaklaşık 1 x 1,4 m.
        const float W = 720f, H = 1000f, S = .00138f, Yaw = -3f, Felt = .7625f;
        const float TextLeft = -236f, MarginX = -266f;
        static readonly Color InkBlue = new Color32(30, 58, 104, 255);
        static readonly Color InkDeep = new Color32(14, 32, 74, 255);
        static readonly Color InkRed = new Color32(178, 40, 32, 255);
        static readonly Color InkGreen = new Color32(24, 98, 58, 255);
        static readonly Color Pencil = new Color32(104, 104, 112, 255);
        static bool written;
        static Font hand;
        static Sprite paperSprite, whiteSprite, ringSprite, discSprite, shadowSprite;
        static AudioClip scratch, tap;

        public static Font HandFont { get { EnsureAssets(); return hand; } }
        public static Sprite WhiteSprite { get { EnsureAssets(); return whiteSprite; } }
        public static Sprite RingSprite { get { EnsureAssets(); return ringSprite; } }
        public static void PrewarmAssets() => EnsureAssets();

        sealed class Item
        {
            public RectTransform Root;
            public Text Label;
            public Text Arrow;
            public Image Underline;
            public string Full;
            public float Baseline;
            public float HalfW, LabelY, Extra;
            public bool Right;
            public float Hover;
            public Color Rest;
            public Action Act;
        }

        readonly List<Item> items = new();
        Item footer, nameItem, backItem;
        RectTransform musicRoot;
        Text balanceLabel, musicIconLabel;
        Image musicIconRing, musicSlash;
        RectTransform canvasRect, pencilShadow;
        public RectTransform ContentRoot { get; private set; }
        CanvasGroup group;
        Transform pencil;
        AudioSource audioSource;
        Vector3 pencilPos;
        float pencilYaw;
        float musicHover;
        int hover = -1, keyIndex = -1;
        const int MusicHoverId = -2;
        bool busy;
        float age, revealStart;
        int revealRow = -1;
        bool revealing;

        public static MenuNotebook Create(Transform parent, Camera cam, string player, Action openProfile,
            IReadOnlyList<Entry> entries, string balanceText = null)
        {
            EnsureAssets();
            var go = new GameObject("YazBozDefteri", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.6f;
            var book = go.AddComponent<MenuNotebook>();
            book.Build(player, openProfile, entries, balanceText);
            return book;
        }

        public static MenuNotebook CreatePage(Transform parent, Camera cam, string title, string balanceText, Action onBack)
        {
            EnsureAssets();
            var go = new GameObject("YazBozDefteriSayfa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.6f;
            var book = go.AddComponent<MenuNotebook>();
            book.BuildPage(title, balanceText, onBack);
            return book;
        }

        void BuildPaperBase()
        {
            canvasRect = (RectTransform)transform;
            canvasRect.sizeDelta = new Vector2(W, H);
            canvasRect.localScale = Vector3.one * S;
            Place(0f, 0f);
            group = GetComponent<CanvasGroup>();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            // Defterin altı: yumuşak gölge, karton arka kapak ve alttaki sayfaların kenarları.
            var shade = Img(canvasRect, "Gölge", shadowSprite, 26, -30, W + 120, H + 120, new Color(0, 0, 0, .55f));
            shade.type = Image.Type.Sliced;
            Img(canvasRect, "ArkaKapak", whiteSprite, 14, -16, W + 10, H + 6, new Color32(92, 70, 52, 255));
            Img(canvasRect, "Sayfa3", whiteSprite, 9, -11, W, H, new Color32(214, 206, 190, 255));
            Img(canvasRect, "Sayfa2", whiteSprite, 4, -5, W, H, new Color32(228, 221, 206, 255));
            Img(canvasRect, "Kağıt", paperSprite, 0, 0, W, H, Color.white);

            // Çay bardağının bıraktığı soluk halka lekesi.
            Img(canvasRect, "ÇayLekesi", ringSprite, 214, -318, 150, 150, new Color32(150, 96, 44, 34)).rectTransform.localEulerAngles = new Vector3(0, 0, 20);
            Img(canvasRect, "ÇayLekesi2", ringSprite, 226, -328, 142, 142, new Color32(150, 96, 44, 18));

            // Spiral tel: kâğıttaki delikler ve üstten taşan halkalar.
            for (float x = -322f; x <= 322f; x += 46f)
            {
                Img(canvasRect, "Delik", discSprite, x, 468, 17, 17, new Color32(58, 50, 42, 255));
                var ring = Img(canvasRect, "Halka", ringSprite, x, 486, 19, 56, new Color32(48, 50, 56, 255));
                ring.rectTransform.localEulerAngles = new Vector3(0, 0, -6);
                Img(canvasRect, "Parıltı", whiteSprite, x - 3, 498, 2, 16, new Color32(190, 192, 198, 160));
            }
        }

        void BuildBalance(string balanceText)
        {
            balanceLabel = Write(canvasRect, balanceText ?? "", 310f, -432f, 34, InkGreen, FontStyle.Bold, TextAnchor.LowerRight);
            balanceLabel.rectTransform.pivot = new Vector2(1f, 0f);
            balanceLabel.rectTransform.anchoredPosition = new Vector2(310f, -444f);
        }

        public void SetBalance(string text)
        {
            if (balanceLabel) balanceLabel.text = text ?? "";
        }

        // Defterin sağ üst köşesinde el çizimi nota simgesiyle müzik aç/kapa düğmesi (kapalıyken üstü çizili).
        public void AddCornerMusicToggle(bool enabled, Func<bool> onToggle)
        {
            if (!canvasRect) return;
            var root = Rect(canvasRect, "MuzikDugmesi", 304f, 412f, 68f, 68f);
            musicRoot = root;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = true;
            musicIconRing = Img(root, "Halka", ringSprite, 0, 0, 62f, 62f, enabled ? InkGreen : InkRed);
            musicIconLabel = Write(root, "♪", 0, 2, 38, enabled ? InkGreen : Pencil, FontStyle.Bold, TextAnchor.MiddleCenter);
            musicIconLabel.rectTransform.sizeDelta = new Vector2(64f, 64f);
            musicSlash = Img(root, "Cizik", whiteSprite, 0, 0, 56f, 5f, InkRed);
            musicSlash.rectTransform.localEulerAngles = new Vector3(0f, 0f, -42f);
            musicSlash.gameObject.SetActive(!enabled);
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                bool now = onToggle != null && onToggle();
                Play(tap, .35f);
                if (musicIconRing) musicIconRing.color = now ? InkGreen : InkRed;
                if (musicIconLabel) musicIconLabel.color = now ? InkGreen : Pencil;
                if (musicSlash) musicSlash.gameObject.SetActive(!now);
            });
            var relay = root.gameObject.AddComponent<NotebookHoverTarget>();
            relay.OnEnter = () =>
            {
                if (busy || revealing) return;
                if (hover != MusicHoverId) Play(tap, .18f);
                hover = MusicHoverId;
            };
            relay.OnExit = () =>
            {
                if (hover == MusicHoverId) hover = -1;
            };
        }

        void BuildPage(string titleText, string balanceText, Action onBack)
        {
            BuildPaperBase();

            // Başlık (sol üst) ve tutarlı Geri düğmesi (sağ üst) — spiral telin altında ferah üst boşluk.
            titleText = Lang.T(titleText ?? "");
            var title = Write(canvasRect, titleText, TextLeft, 344, Mathf.Min(56, 700 / Mathf.Max(1, titleText.Length)), InkRed, FontStyle.Bold); // uzun başlık “Geri”ye değmesin
            title.rectTransform.localEulerAngles = new Vector3(0, 0, 0.8f);

            if (onBack != null)
            {
                backItem = AddItem("← Geri", 312, 348, 40, InkRed, onBack, true, 220f);
                backItem.Label.fontStyle = FontStyle.Bold;
            }

            ContentRoot = Rect(canvasRect, "Sayfaİçerik", 0f, -24f, 620f, 680f);
            ContentRoot.localScale = Vector3.one;

            footer = AddItem("", TextLeft, -392, 30, Pencil, null, false);
            footer.Label.text = "";
            BuildBalance(balanceText);

            BuildPencil();
            age = 1f;
            Animate(0f);
        }

        void Build(string player, Action openProfile, IReadOnlyList<Entry> entries, string balanceText)
        {
            BuildPaperBase();

            // Başlık ve sağ üstte oyuncu adı.
            var title = Write(canvasRect, "Kıraathane", TextLeft, 352, 70, InkRed, FontStyle.Bold);
            title.rectTransform.localEulerAngles = new Vector3(0, 0, 1.2f);
            nameItem = AddItem(player, 300, 357, 36, Pencil, openProfile, true, 300f);
            float nw = Mathf.Min(290f, nameItem.Label.preferredWidth);
            Img(canvasRect, "AdÇizgisi", whiteSprite, 300 - nw * .5f, 348, nw + 8f, 2.4f, new Color(Pencil.r, Pencil.g, Pencil.b, .6f));

            // Menü satırları: her biri bir çizginin üstüne yazılı.
            float step = entries.Count >= 8 ? 76f : entries.Count > 6 ? 86f : 100f;
            int rowFont = entries.Count >= 8 ? 50 : 58;
            for (int i = 0; i < entries.Count; i++)
            {
                float baseline = 246f - i * step;
                var item = AddItem(entries[i].Text, TextLeft, baseline, rowFont, entries[i].Danger ? InkRed : InkBlue, entries[i].Act, false);
                if (entries[i].Badge > 0) Badge(item, entries[i].Badge);
                items.Add(item);
            }

            footer = AddItem("", TextLeft, -392, 32, Pencil, null, false);
            footer.Label.text = "";
            BuildBalance(balanceText);

            BuildPencil();

            if (!written)
            {
                // İlk açılışta defter masaya kayar ve satırlar sırayla yazılır.
                written = true;
                revealing = true;
                revealRow = 0;
                revealStart = .55f;
                foreach (var it in items) it.Label.text = "";
                age = 0f;
            }
            else age = .35f;
            Animate(0f);
        }

        void Place(float slide, float yawOffset)
        {
            transform.localPosition = new Vector3(0f, Felt, -.02f - slide);
            transform.localRotation = Quaternion.Euler(0f, Yaw + yawOffset, 0f) * Quaternion.Euler(90f, 0f, 0f);
        }

        Item AddItem(string text, float x, float baseline, int size, Color color, Action act, bool right, float width = 600f)
        {
            float half = width * .5f;
            var root = Rect(canvasRect, "Satır", right ? x - half : x + half, baseline + 30f, width, 92f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = act != null;
            var label = Write(root, text, 0f, 0f, size, color, FontStyle.Normal, right ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
            float ly = -30f - size * .42f;
            label.rectTransform.pivot = new Vector2(right ? 1f : 0f, 0f);
            label.rectTransform.anchoredPosition = new Vector2(right ? half : -half, ly);

            var item = new Item
            {
                Root = root, Label = label, Full = text, Baseline = baseline, Rest = color, Act = act,
                HalfW = half, LabelY = ly, Right = right
            };

            if (!right)
            {
                var arrow = Write(root, "←", 0f, 0f, size, InkRed, FontStyle.Bold, TextAnchor.LowerLeft);
                arrow.color = new Color(InkRed.r, InkRed.g, InkRed.b, 0f);
                item.Arrow = arrow;
            }

            var line = Img(root, "AltÇizgi", whiteSprite, 0, 0, 10, 5, new Color(InkRed.r, InkRed.g, InkRed.b, .9f));
            line.type = Image.Type.Filled;
            line.fillMethod = Image.FillMethod.Horizontal;
            line.fillAmount = 0f;
            line.rectTransform.pivot = new Vector2(0f, .5f);
            line.rectTransform.localEulerAngles = new Vector3(0, 0, -1.2f);
            item.Underline = line;

            if (act != null) Relay(item);
            return item;
        }

        void Relay(Item item)
        {
            var relay = item.Root.GetComponent<NotebookRow>() ?? item.Root.gameObject.AddComponent<NotebookRow>();
            relay.Book = this;
            relay.Target = item;
        }

        void Badge(Item item, int count)
        {
            float x = -item.HalfW + item.Label.preferredWidth + 52f;
            float y = -30f + item.Label.fontSize * .34f;
            item.Extra = 84f;
            var ring = Img(item.Root, "Halka", ringSprite, 0, 0, 76, 68, new Color(InkRed.r, InkRed.g, InkRed.b, .9f));
            ring.rectTransform.anchoredPosition = new Vector2(x, y);
            ring.rectTransform.localEulerAngles = new Vector3(0, 0, -8);
            var num = Write(item.Root, count > 9 ? "9+" : count.ToString(), 0, 0, 42, InkRed, FontStyle.Bold, TextAnchor.MiddleCenter);
            num.rectTransform.sizeDelta = new Vector2(80, 70);
            num.rectTransform.anchoredPosition = new Vector2(x, y + 2f);
        }

        void BuildPencil()
        {
            pencilShadow = Img(canvasRect, "KalemGölgesi", shadowSprite, 0, 0, 250, 30, new Color(0, 0, 0, .32f)).rectTransform;
            pencilShadow.GetComponent<Image>().type = Image.Type.Sliced;
            pencilShadow.pivot = new Vector2(0f, .5f);

            pencil = Shapes.Root(transform.parent, "Kurşunkalem");
            var body = Shapes.Root(pencil, "Gövde");
            // Kalemin ucu yerel -X yönünde; gövde +X yönüne uzanır.
            const float d = .021f;
            Shapes.Part(body, PrimitiveType.Cylinder, new Vector3(.142f, 0, 0), new Vector3(d, .118f, d), 0xE3A72F)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Part(body, PrimitiveType.Cylinder, new Vector3(.270f, 0, 0), new Vector3(d * 1.03f, .012f, d * 1.03f), 0xB8BCC2)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Part(body, PrimitiveType.Cylinder, new Vector3(.296f, 0, 0), new Vector3(d * .98f, .016f, d * .98f), 0xE07E8C)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Part(body, PrimitiveType.Cylinder, new Vector3(.013f, 0, 0), new Vector3(d * .72f, .012f, d * .72f), 0xE2C49A)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Part(body, PrimitiveType.Sphere, new Vector3(.0f, 0, 0), new Vector3(.007f, .007f, .007f), 0x2B2B2E);
            foreach (var r in pencil.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pencilPos = RestTip();
            pencilYaw = 32f;
            PosePencil(0f);
        }

        Vector3 CanvasToWorld(Vector2 p) => transform.TransformPoint(new Vector3(p.x, p.y, 0f));

        Vector3 RestTip() => CanvasToWorld(new Vector2(392f, -60f));

        Vector3 TipFor(Item item)
        {
            float w = Mathf.Min(item.HalfW * 2f - 40f, item.Label.preferredWidth);
            float visualCenterY = item.Baseline + item.Label.fontSize * .28f;
            if (item.Right)
            {
                float rightEdge = item.Root.anchoredPosition.x + item.HalfW;
                return CanvasToWorld(new Vector2(rightEdge + 12f - item.Hover * 4f, visualCenterY));
            }
            float leftEdge = item.Root.anchoredPosition.x - item.HalfW;
            float arrowSpan = item.Arrow ? Mathf.Max(item.Label.fontSize * .82f, item.Arrow.preferredWidth) + 28f : 14f;
            float tipX = leftEdge + w + item.Extra + arrowSpan + item.Hover * 8f;
            return CanvasToWorld(new Vector2(tipX, visualCenterY));
        }

        Vector3 TipForMusic()
        {
            var pos = musicRoot ? musicRoot.anchoredPosition : new Vector2(304f, 412f);
            return CanvasToWorld(new Vector2(pos.x + 28f, pos.y - 2f));
        }

        void PosePencil(float dt)
        {
            Vector3 target;
            float targetYaw = 32f;
            if (revealing && revealRow >= 0 && revealRow < items.Count)
            {
                var it = items[revealRow];
                float w = string.IsNullOrEmpty(it.Label.text) ? 0f : it.Label.preferredWidth;
                target = CanvasToWorld(new Vector2(TextLeft + w + 6f, it.Baseline + it.Label.fontSize * .20f + Mathf.Sin(age * 46f) * 5f));
                targetYaw = 38f;
            }
            else if (hover == MusicHoverId && musicRoot)
            {
                target = TipForMusic();
                targetYaw = 24f;
            }
            else if (hover >= 0 && hover < items.Count) target = TipFor(items[hover]);
            else if (hover == items.Count && footer != null && footer.Act != null) target = TipFor(footer);
            else if (hover == items.Count + 1 && nameItem != null && nameItem.Act != null) { target = TipFor(nameItem); targetYaw = 26f; }
            else if (hover == items.Count + 2 && backItem != null && backItem.Act != null) { target = TipFor(backItem); targetYaw = 26f; }
            else target = RestTip();

            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
            Vector3 before = pencilPos;
            pencilPos = Vector3.Lerp(pencilPos, target, k);
            pencilYaw = Mathf.Lerp(pencilYaw, targetYaw, k);
            float speed = dt > 0f ? (pencilPos - before).magnitude / dt : 0f;
            float lift = Mathf.Clamp(speed * .025f, 0f, .03f);

            pencil.position = new Vector3(pencilPos.x, transform.position.y + .009f + lift, pencilPos.z);
            pencil.rotation = Quaternion.Euler(0f, Yaw + pencilYaw, 0f) * Quaternion.Euler(0f, 0f, 6f);

            // Kalemin kâğıda düşen gölgesi.
            var local = transform.InverseTransformPoint(pencil.position);
            pencilShadow.anchoredPosition = new Vector2(local.x + 6f, local.y - 8f - lift * 900f);
            pencilShadow.localEulerAngles = new Vector3(0, 0, -pencilYaw);
            pencilShadow.GetComponent<Image>().color = new Color(0, 0, 0, Mathf.Max(.08f, .30f - lift * 5f));
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            age += dt;
            Animate(dt);
            if (revealing) Reveal();
            else if (!busy) Keys();
            foreach (var it in items) Tint(it, dt);
            if (footer != null && footer.Act != null) Tint(footer, dt);
            if (nameItem != null && nameItem.Act != null) Tint(nameItem, dt);
            if (backItem != null && backItem.Act != null) Tint(backItem, dt);
            if (musicRoot)
            {
                float mk = dt <= 0f ? 1f : 1f - Mathf.Exp(-16f * dt);
                musicHover = Mathf.Lerp(musicHover, hover == MusicHoverId && !revealing ? 1f : 0f, mk);
                float ms = 1f + .09f * musicHover;
                musicRoot.localScale = new Vector3(ms, ms, 1f);
            }
            PosePencil(dt);
        }

        void Animate(float dt)
        {
            float t = Mathf.Clamp01(age / .55f);
            float e = 1f - Mathf.Pow(1f - t, 3f);
            Place((1f - e) * 1.3f, (1f - e) * -12f);
            if (group) group.alpha = Mathf.Clamp01(age / .25f);
        }

        void Reveal()
        {
            if (age < revealStart) return;
            int total = (int)((age - revealStart) / .02f);
            int consumed = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                int n = Lang.T(it.Full).Length;
                int show = Mathf.Clamp(total - consumed, 0, n);
                if (it.Label.text.Length != show)
                {
                    ((LangText)it.Label).Show(it.Full, Lang.T(it.Full).Substring(0, show));
                    if (show > 0 && show % 3 == 1) Play(tap, .25f);
                }
                if (show < n) { revealRow = i; return; }
                consumed += n + 4;
            }
            revealing = false;
            revealRow = -1;
            foreach (var it in items) it.Label.text = it.Full;
        }

        void Keys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (items.Count == 0)
            {
                if (kb.escapeKey.wasPressedThisFrame && backItem?.Act != null &&
                    (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null ||
                     EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() == null))
                    Choose(backItem);
                return;
            }
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            {
                int from = hover >= 0 && hover < items.Count ? hover : keyIndex;
                keyIndex = from < 0 ? 0 : (from + 1) % items.Count;
                SetHover(keyIndex);
            }
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                int from = hover >= 0 && hover < items.Count ? hover : keyIndex;
                keyIndex = from < 0 ? items.Count - 1 : (from - 1 + items.Count) % items.Count;
                SetHover(keyIndex);
            }
            else if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                && hover >= 0 && hover < items.Count)
                Choose(items[hover]);
        }

        void Tint(Item it, float dt)
        {
            bool on = Index(it) == hover && !revealing;
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-16f * dt);
            it.Hover = Mathf.Lerp(it.Hover, on ? 1f : 0f, k);
            Color deep = it.Rest == InkRed ? new Color32(140, 24, 18, 255) : it.Rest == Pencil ? new Color32(56, 56, 62, 255) : InkDeep;
            it.Label.color = Color.Lerp(it.Rest, deep, it.Hover);
            float w = Mathf.Min(it.HalfW * 2f - 40f, it.Label.preferredWidth);
            float scale = 1f + .03f * it.Hover;
            it.Label.rectTransform.localScale = new Vector3(scale, scale, 1f);
            it.Label.rectTransform.anchoredPosition = new Vector2((it.Right ? it.HalfW - 6f * it.Hover : -it.HalfW + 8f * it.Hover), it.LabelY);
            if (it.Arrow)
            {
                float ax = -it.HalfW + w + it.Extra + 22f + (1f - it.Hover) * 26f + it.Hover * 8f;
                it.Arrow.fontSize = Mathf.RoundToInt(it.Label.fontSize * 1.3f);
                it.Arrow.rectTransform.anchoredPosition = new Vector2(ax, it.LabelY - it.Label.fontSize * .16f);
                var c = it.Arrow.color;
                c.a = it.Hover;
                it.Arrow.color = c;
            }
            if (it.Underline)
            {
                var r = it.Underline.rectTransform;
                r.sizeDelta = new Vector2(w + 18f, Mathf.Max(4f, it.Label.fontSize * .075f));
                float uy = -30f - it.Label.fontSize * .12f;
                r.anchoredPosition = it.Right ? new Vector2(it.HalfW - w - 12f, uy) : new Vector2(-it.HalfW - 6f, uy);
            }
        }

        int Index(Item it)
        {
            if (it == footer) return items.Count;
            if (it == nameItem) return items.Count + 1;
            if (it == backItem) return items.Count + 2;
            return items.IndexOf(it);
        }

        void PointerEnter(Item it)
        {
            if (busy || revealing) return;
            int i = Index(it);
            if (i != hover) Play(tap, .18f);
            hover = i;
            if (i < items.Count) keyIndex = i;
        }

        void PointerExit(Item it)
        {
            if (Index(it) == hover) hover = -1;
        }

        void Click(Item it)
        {
            if (revealing)
            {
                // Yazılırken tıklanırsa yazmayı bitir.
                age = 99f;
                Reveal();
                return;
            }
            Choose(it);
        }

        /// <summary>Geliştirici görüntü testi ve klavye için satırı seçili gösterir.</summary>
        public void SetHover(int index)
        {
            if (revealing) { age = 99f; Reveal(); }
            hover = index;
            Play(tap, .18f);
        }

        /// <summary>Sayfa değişmeden açılan onay pencereleri kapandığında defteri yeniden tıklanabilir yapar.</summary>
        public void ResetSelection()
        {
            StopAllCoroutines();
            busy = false;
            hover = -1;
            foreach (var it in items)
                if (it?.Underline) it.Underline.fillAmount = 0f;
            if (footer?.Underline) footer.Underline.fillAmount = 0f;
            if (nameItem?.Underline) nameItem.Underline.fillAmount = 0f;
            if (backItem?.Underline) backItem.Underline.fillAmount = 0f;
        }

        void Choose(Item it)
        {
            if (busy || it.Act == null) return;
            busy = true;
            hover = Index(it);
            StartCoroutine(Strike(it));
        }

        System.Collections.IEnumerator Strike(Item it)
        {
            Play(scratch, .55f);
            float t = 0f;
            while (t < .2f)
            {
                t += Time.unscaledDeltaTime;
                it.Underline.fillAmount = Mathf.Clamp01(t / .18f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.08f);
            it.Act?.Invoke();
        }

        /// <summary>Alt satır: sürüm ya da güncelleme uyarısı. Uyarıysa kırmızı yazılır ve tıklanabilir.</summary>
        public void SetFooter(string text, bool alert, Action act)
        {
            if (footer == null) return;
            footer.Full = text;
            footer.Label.text = text;
            footer.Rest = alert ? InkRed : Pencil;
            footer.Label.fontStyle = alert ? FontStyle.Bold : FontStyle.Normal;
            footer.Act = act;
            footer.Root.GetComponent<Image>().raycastTarget = act != null;
            if (act != null) Relay(footer);
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip && audioSource && !Application.isBatchMode) audioSource.PlayOneShot(clip, volume);
        }

        void OnDestroy()
        {
            if (pencil) Destroy(pencil.gameObject);
        }

        // ---- Yardımcılar ----

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Image Img(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Color color)
        {
            var img = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Write(Transform parent, string text, float x, float y, int size, Color color,
            FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.LowerLeft)
        {
            var t = Rect(parent, "Yazı", x, y, 600f, size * 1.9f).gameObject.AddText();
            t.font = hand;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            if (anchor == TextAnchor.LowerLeft) t.rectTransform.pivot = new Vector2(0f, 0f);
            return t;
        }

        static void EnsureAssets()
        {
            if (!hand)
            {
                try
                {
                    hand = Font.CreateDynamicFontFromOSFont(
                        new[] { "Segoe Print", "Ink Free", "Comic Sans MS", "Segoe UI Symbol", "Arial" }, 64);
                }
                catch { hand = null; }
                if (!hand) hand = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (!paperSprite) paperSprite = PaperSprite();
            if (!whiteSprite) whiteSprite = Solid();
            if (!ringSprite) ringSprite = Circle(64, .1f);
            if (!discSprite) discSprite = Circle(32, 1f);
            if (!shadowSprite) shadowSprite = MenuVisuals.SoftShadow();
            if (!scratch) scratch = Noise("KalemÇizgisi", .2f, 6f, .42f, 38f);
            if (!tap) tap = Noise("KalemDokunuş", .035f, 90f, .35f, 0f);
        }

        static Sprite Solid()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        // Halka (thickness < 1, yarıçapın oranı) ya da dolu daire.
        static Sprite Circle(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[size * size];
            float r = size * .5f - 1f, inner = r * (1f - thickness);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + .5f - size * .5f, dy = y + .5f - size * .5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + .5f);
                    if (thickness < 1f)
                    {
                        // Elle çizilmiş gibi kalınlığı açıya göre biraz değişen halka.
                        float ang = Mathf.Atan2(dy, dx);
                        float wob = 1f + .35f * Mathf.Sin(ang * 3f + 1.3f);
                        a = Mathf.Min(a, Mathf.Clamp01(d - (r - (r - inner) * wob) + .5f));
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        // Kâğıt: hafif lifli krem zemin, mavi çizgiler, kırmızı kenar boşluğu çizgisi ve başlık çift çizgisi.
        static Sprite PaperSprite()
        {
            const int tw = 360, th = 500;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, true)
            { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, anisoLevel = 4 };
            var px = new Color[tw * th];
            var rng = new System.Random(1011);
            var paper = new Color(.955f, .935f, .885f);
            var blue = new Color(.47f, .62f, .80f);
            var red = new Color(.86f, .40f, .38f);
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    float n = (float)(rng.NextDouble() - .5) * .025f;
                    float fiber = Mathf.PerlinNoise(x * .9f, y * .05f) * .018f;
                    float edge = Mathf.Min(Mathf.Min(x, tw - 1 - x), Mathf.Min(y, th - 1 - y));
                    float age = Mathf.Clamp01(1f - edge / 26f) * .06f;
                    var c = paper * (1f + n - fiber - age);
                    c.a = 1f;
                    px[y * tw + x] = c;
                }
            }

            void HLine(float canvasY, Color col, float strength)
            {
                float ty = (canvasY + H * .5f) * .5f;
                int y0 = Mathf.FloorToInt(ty);
                for (int yy = y0 - 1; yy <= y0 + 1; yy++)
                {
                    if (yy < 0 || yy >= th) continue;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(yy + .5f - ty)) * strength;
                    for (int x = 6; x < tw - 6; x++)
                    {
                        float wob = .85f + .15f * Mathf.PerlinNoise(x * .08f, yy * .3f);
                        int i = yy * tw + x;
                        px[i] = Color.Lerp(px[i], col, a * wob);
                    }
                }
            }

            void VLine(float canvasX, Color col, float strength, float fromY, float toY)
            {
                float tx = (canvasX + W * .5f) * .5f;
                int x0 = Mathf.FloorToInt(tx);
                int ya = Mathf.Clamp(Mathf.FloorToInt((fromY + H * .5f) * .5f), 0, th - 1);
                int yb = Mathf.Clamp(Mathf.FloorToInt((toY + H * .5f) * .5f), 0, th - 1);
                for (int xx = x0 - 1; xx <= x0 + 1; xx++)
                {
                    if (xx < 0 || xx >= tw) continue;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(xx + .5f - tx)) * strength;
                    for (int y = ya; y <= yb; y++)
                    {
                        int i = y * tw + xx;
                        px[i] = Color.Lerp(px[i], col, a);
                    }
                }
            }

            for (float y = 290f; y > -H * .5f + 20f; y -= 50f) HLine(y, blue, .55f);
            HLine(330f, blue, .8f);
            HLine(322f, blue, .8f);
            VLine(MarginX, red, .6f, -H * .5f + 6f, 440f);
            VLine(MarginX + 6f, red, .45f, -H * .5f + 6f, 440f);

            // Köşeleri hafif yuvarla.
            const float cr = 7f;
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, cr, tw - cr), cy = Mathf.Clamp(y + .5f, cr, th - cr);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    if (d > cr - 1f) px[y * tw + x].a = Mathf.Clamp01(cr - d);
                }

            tex.SetPixels(px);
            tex.Apply(true, true);
            var s = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(.5f, .5f), 100f);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        // Kâğıda sürtünen kurşunkalem: genliği titreyen, yumuşak kesilmiş gürültü.
        static AudioClip Noise(string name, float seconds, float decay, float gain, float wobbleHz)
        {
            const int rate = 22050;
            int n = Mathf.Max(1, (int)(seconds * rate));
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, white, .55f);
                float env = Mathf.Exp(-decay * t) * Mathf.Clamp01(t * 400f);
                float wob = wobbleHz > 0f ? .6f + .4f * Mathf.Sin(t * wobbleHz * Mathf.PI * 2f) : 1f;
                data[i] = (white - prev) * env * wob * gain;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        internal sealed class NotebookRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
        {
            public MenuNotebook Book;
            internal object Target;

            public void OnPointerEnter(PointerEventData e) { if (Book) Book.PointerEnter(Target as Item); }
            public void OnPointerExit(PointerEventData e) { if (Book) Book.PointerExit(Target as Item); }
            public void OnPointerClick(PointerEventData e)
            {
                if (Book && e.button == PointerEventData.InputButton.Left) Book.Click(Target as Item);
            }
        }

        internal sealed class NotebookHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEnter, OnExit;
            public void OnPointerEnter(PointerEventData e) => OnEnter?.Invoke();
            public void OnPointerExit(PointerEventData e) => OnExit?.Invoke();
        }
    }
}
