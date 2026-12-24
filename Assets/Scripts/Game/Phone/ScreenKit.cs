using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Telefon ekranının yapı taşları: resim, yazı, düğme, liste. Konumlar her zaman üst öğenin ortasına göredir.
    /// Düğmeler Selectable değildir; boşluk ve Enter tuşları son basılan düğmeye değil oyuna gider.
    /// </summary>
    internal static class ScreenKit
    {
        static readonly Dictionary<string, Texture2D> textures = new();
        static readonly Dictionary<string, Sprite> sprites = new();
        static Font font, bold;
        static Material glow, rich;

        internal static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

        internal static Texture2D Tex(string name)
        {
            if (!textures.TryGetValue(name, out var t) || !t) textures[name] = t = Resources.Load<Texture2D>("Mobil/" + name);
            return t;
        }

        internal static Sprite Art(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            var t = Tex(name);
            if (!t) return null;
            // Telefon çerçevesi dokuz dilimlidir; ötekiler bütün resimdir.
            var border = name is "kenar" or "siyah" or "ekran" ? Vector4.one * 100 : Vector4.zero;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            return sprites[name] = s;
        }

        internal static Font Face(bool heavy)
        {
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
            if (!bold) bold = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Semibold", "Segoe UI", "Arial" }, 32);
            var f = heavy ? bold : font;
            return f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        internal static Material Glow => glow ? glow : glow = new Material(Resources.Load<Shader>("Shaders/EkranIsik")) { name = "Ekran ışığı" };
        /// <summary>Bulanıklık, ışık süzmesi ve parlama bilen çizim (QuadSheet.Rich).</summary>
        internal static Material Rich => rich ? rich : rich = new Material(Resources.Load<Shader>("Shaders/EkranSimge")) { name = "Ekran simgesi" };

        internal static Color Hex(string hex, float alpha = 1)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a *= alpha;
            return c;
        }

        internal static string Cash(long amount) => Interface.Cash(amount);
        /// <summary>Sent olarak verilen para.</summary>
        internal static string Coins(long cents) => Interface.Coins(cents);
        /// <summary>Sayılarak artan para: varacağı tutar tam dolarsa ara değerler de tam dolar yazılır.</summary>
        internal static string Coins(long cents, long goal) => Coins(goal % 100 == 0 ? cents - cents % 100 : cents);
        /// <summary>Dar yerlere sığan para: 12.500 → 12,5B, 3.000.000 → 3M.</summary>
        internal static string Short(long n) => n >= 1000000 ? (n / 1000000.0).ToString(n % 1000000 == 0 ? "0" : "0.0", Turkish) + "M"
            : n >= 10000 ? (n / 1000.0).ToString(n % 1000 == 0 ? "0" : "0.0", Turkish) + "B" : n.ToString("N0", Turkish);
        /// <summary>Yüzde bir cinsinden çarpan: 250 → 2,50x.</summary>
        internal static string Times(int factor) => factor >= 100000 ? (factor / 100).ToString("N0", Turkish) + "x" : (factor / 100f).ToString("0.00", Turkish) + "x";

        internal static RectTransform Node(Transform parent, float x = 0, float y = 0, float w = 0, float h = 0, string name = "Öğe")
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        internal static void Fill(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.sizeDelta = r.anchoredPosition = Vector2.zero;
        }

        internal static Image Pic(Transform parent, string art, float x, float y, float w, float h, bool keep = true)
        {
            var i = Node(parent, x, y, w, h, art).gameObject.AddComponent<Image>();
            i.sprite = Art(art);
            i.preserveAspect = keep;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>Resmi verilen kutuya taşırarak doldurur (oranı bozmadan, fazlası üst maskede kalır).</summary>
        internal static Image Cover(Transform parent, string art, float w, float h)
        {
            var t = Tex(art);
            float k = Mathf.Max(w / t.width, h / t.height);
            return Pic(parent, art, 0, 0, t.width * k, t.height * k);
        }

        internal static Image Plate(Transform parent, float x, float y, float w, float h, Color color, int radius = 16, float shade = 0)
        {
            var i = Node(parent, x, y, w, h).gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            if (radius > 0)
            {
                i.sprite = MenuVisuals.RoundedFill(Mathf.Min(24, radius), shade);
                i.type = Image.Type.Sliced;
                // Dolgunun köşesi en çok 24 pikseldir; daha yuvarlağı büyütülerek çizilir.
                if (radius > 24) i.pixelsPerUnitMultiplier = 24f / radius;
            }
            return i;
        }

        internal static Image Rim(Transform parent, Color color, int radius = 16, float thickness = 2)
        {
            var r = Node(parent);
            Fill(r);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = MenuVisuals.RoundedRim(Mathf.Min(24, radius), thickness * (radius > 24 ? 24f / radius : 1));
            i.type = Image.Type.Sliced;
            if (radius > 24) i.pixelsPerUnitMultiplier = 24f / radius;
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        internal static Text Txt(Transform parent, string text, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool heavy = false, bool fit = true)
        {
            var t = Node(parent, x, y, w, h, "Yazı").gameObject.AddText();
            t.font = Face(heavy);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = true;
            if (fit)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Min(11, size);
                t.resizeTextMaxSize = size;
            }
            return t;
        }

        internal static T Shade<T>(T on, float y = -2, float alpha = .55f) where T : Graphic
        {
            var s = on.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(0, y);
            return on;
        }

        internal static Tap Btn(Transform parent, float x, float y, float w, float h, string label, Color color, Action click, int size = 22, int radius = 16)
        {
            var plate = Plate(parent, x, y, w, h, color, radius, .22f);
            plate.raycastTarget = true;
            Rim(plate.transform, new Color(1, 1, 1, .20f), radius);
            var t = Txt(plate.transform, label, 0, 0, w - 16, h - 6, size, Color.white, heavy: true);
            Shade(t, -1.5f, .4f);
            return Tap.On(plate, click, t);
        }

        internal static Tap PicBtn(Transform parent, string art, float x, float y, float w, float h, Action click)
        {
            var i = Pic(parent, art, x, y, w, h);
            i.raycastTarget = true;
            return Tap.On(i, click, null);
        }

        /// <summary>Kaydırılan dikey alan. İçerik üstten başlar; yüksekliği Height ile verilir.</summary>
        internal static ScrollRect List(Transform parent, float x, float y, float w, float h, float content)
        {
            var view = Node(parent, x, y, w, h, "Liste");
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 14);
            var body = Node(view, 0, 0, w, content, "İçerik");
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(.5f, 1);
            body.anchoredPosition = Vector2.zero;
            var s = view.gameObject.AddComponent<ScrollRect>();
            s.content = body;
            s.viewport = view;
            s.horizontal = false;
            s.scrollSensitivity = 40;
            s.movementType = ScrollRect.MovementType.Elastic;
            s.elasticity = .08f;
            s.decelerationRate = .12f;
            return s;
        }

        internal static void Wipe(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }

        // ---------- Yumuşatmalar ----------

        internal static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        internal static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        internal static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.7f * t * t * t + 1.7f * t * t; }
        internal static float Bounce(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < .62f) return t * t / (.62f * .62f);
            float q = (t - .62f) / .38f;
            return 1 - .055f * Mathf.Sin(q * Mathf.PI);
        }
    }

    /// <summary>Basılınca küçülen dokunmatik düğme.</summary>
    internal sealed class Tap : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        internal Text Label;
        internal Graphic Face;
        internal string Sound = "tik";
        internal float Hover = 1.03f;
        /// <summary>Basılı tutulunca art arda basılmış sayılır.</summary>
        internal bool Repeat;
        float holding;
        bool repeated;
        Action click;
        CanvasGroup group;
        bool down, over, on = true;
        float scale = 1;

        internal static Tap On(Graphic face, Action click, Text label)
        {
            var t = face.gameObject.AddComponent<Tap>();
            t.Face = face;
            t.click = click;
            t.Label = label;
            return t;
        }

        internal bool Enabled
        {
            get => on;
            set
            {
                if (on == value) return;
                on = value;
                if (!group) group = gameObject.AddComponent<CanvasGroup>();
                group.alpha = on ? 1 : .5f;
            }
        }

        internal void Press() { if (on && isActiveAndEnabled) { ScreenSound.Play(Sound); click?.Invoke(); } }

        public void OnPointerDown(PointerEventData e) { down = true; holding = 0; repeated = false; }
        public void OnPointerUp(PointerEventData e) => down = false;
        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = down = false;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && !e.dragging && !repeated) Press(); }
        void OnDisable() { down = over = false; scale = 1; transform.localScale = Vector3.one; }

        void Update()
        {
            if (Repeat && down && on && (holding += Time.unscaledDeltaTime) > .42f)
            {
                holding -= .09f;
                repeated = true;
                Press();
            }
            float to = !on ? 1 : down ? .94f : over ? Hover : 1;
            if (Mathf.Abs(scale - to) < .001f) return;
            scale = Mathf.Lerp(scale, to, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 24));
            transform.localScale = Vector3.one * scale;
        }
    }

    /// <summary>Tek dokudan çok sayıda dörtgeni bir seferde çizer: slot simgeleri, rakamlar, parçacıklar.</summary>
    internal sealed class QuadSheet : MaskableGraphic
    {
        struct Quad { public float X, Y, W, H, Turn; public Vector4 Uv, Cell, Fx; public Color32 Tint; }
        readonly List<Quad> quads = new();
        Texture sheet;
        bool rich;
        public override Texture mainTexture => sheet ? sheet : s_WhiteTexture;
        internal int Count => quads.Count;

        /// <summary>Simgelerin çizimi: her dörtgen bulanıklık, ışık süzmesi, parlama ve soluklaşma taşıyabilir.</summary>
        internal static QuadSheet Rich(Transform parent, Texture sheet, string name = "Simgeler")
        {
            var q = On(parent, sheet, false, name);
            q.rich = true;
            q.material = ScreenKit.Rich;
            return q;
        }

        internal static QuadSheet On(Transform parent, Texture sheet, bool glow = false, string name = "Çizim")
        {
            var r = ScreenKit.Node(parent, name: name);
            var q = r.gameObject.AddComponent<QuadSheet>();
            q.sheet = sheet;
            q.raycastTarget = false;
            if (glow) q.material = ScreenKit.Glow;
            return q;
        }

        internal void Sheet(Texture t) { sheet = t; SetMaterialDirty(); }
        internal void Begin() => quads.Clear();
        internal void End() => SetVerticesDirty();
        internal void Clear() { if (quads.Count == 0) return; quads.Clear(); SetVerticesDirty(); }

        /// <summary>uv: sol, alt, sağ, üst.</summary>
        internal void Add(float x, float y, float w, float h, Vector4 uv, Color32 tint, float turn = 0) =>
            quads.Add(new Quad { X = x, Y = y, W = w, H = h, Uv = uv, Cell = uv, Tint = tint, Turn = turn });

        /// <summary>fx: bulanıklık (simge boyu cinsinden), ışık süzmesi (0-1), beyaz parlama, soluklaşma.</summary>
        internal void Add(float x, float y, float w, float h, Vector4 uv, Color32 tint, float turn, Vector4 fx)
        {
            var cell = uv;
            if (fx.x > .002f)
            {
                // Bulanıklık simgenin üstüne ve altına taşar.
                float more = fx.x * .5f, tall = uv.w - uv.y;
                uv.y -= tall * more;
                uv.w += tall * more;
                h *= 1 + 2 * more;
            }
            quads.Add(new Quad { X = x, Y = y, W = w, H = h, Uv = uv, Cell = cell, Tint = tint, Turn = turn, Fx = fx });
        }

        /// <summary>İki nokta arasında yumuşak kenarlı ışık çizgisi; dokusu "parca" olmalı.</summary>
        internal void Beam(Vector2 a, Vector2 b, float thick, Color32 tint)
        {
            var d = b - a;
            // Işık çubuğunun yalnız orta dilimi kullanılır: uçlarda solmaz, parçalar birleşir.
            quads.Add(new Quad { X = (a.x + b.x) / 2, Y = (a.y + b.y) / 2, W = thick * 4, H = d.magnitude + thick * .3f, Uv = streak, Cell = streak, Tint = tint, Turn = Mathf.Atan2(d.y, d.x) - Mathf.PI / 2 });
        }
        static readonly Vector4 streak = new(.75f, .865f, 1, .885f);

        /// <summary>Izgara dokusunun k. karesi; kareler sol üstten sayılır.</summary>
        internal static Vector4 Cell(int k, int columns, int rows)
        {
            float u = 1f / columns, v = 1f / rows;
            int c = k % columns, r = k / columns;
            return new Vector4(c * u, 1 - (r + 1) * v, (c + 1) * u, 1 - r * v);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = 0;
            foreach (var q in quads)
            {
                float hw = q.W * .5f, hh = q.H * .5f, c = 1, s = 0;
                if (q.Turn != 0) { c = Mathf.Cos(q.Turn); s = Mathf.Sin(q.Turn); }
                void V(float x, float y, float u, float v)
                {
                    var at = new Vector3(q.X + x * c - y * s, q.Y + x * s + y * c);
                    if (rich) vh.AddVert(at, q.Tint, new Vector4(u, v), q.Cell, q.Fx, Vector4.zero, Vector3.back, Vector4.zero);
                    else vh.AddVert(at, q.Tint, new Vector4(u, v));
                }
                V(-hw, -hh, q.Uv.x, q.Uv.y);
                V(-hw, hh, q.Uv.x, q.Uv.w);
                V(hw, hh, q.Uv.z, q.Uv.w);
                V(hw, -hh, q.Uv.z, q.Uv.y);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
                n += 4;
            }
        }
    }

    /// <summary>Üstünden ara ara ışık geçen resim: logolar, büyük kazanç yazıları.</summary>
    internal sealed class Shiny : MonoBehaviour
    {
        QuadSheet sheet;
        float w, h, wait;
        internal float Phase, Flash, Every = 4, Alpha = 1;

        internal static Shiny On(Transform parent, string art, float x, float y, float w, float h, float every = 4)
        {
            var t = ScreenKit.Tex(art);
            var q = QuadSheet.Rich(parent, t, art);
            q.rectTransform.anchoredPosition = new Vector2(x, y);
            var s = q.gameObject.AddComponent<Shiny>();
            s.sheet = q;
            s.Every = every;
            s.wait = UnityEngine.Random.value * every * .5f + .4f;
            s.Size(w, h, t);
            s.Draw();
            return s;
        }

        void Size(float width, float height, Texture t)
        {
            float k = Mathf.Min(width / t.width, height / t.height);
            (w, h) = (t.width * k, t.height * k);
        }

        internal RectTransform Rect => sheet.rectTransform;
        internal void Show(string art, float width, float height) { var t = ScreenKit.Tex(art); sheet.Sheet(t); Size(width, height, t); Draw(); }
        internal void Glint() => wait = 0;

        void Update()
        {
            bool live = Flash > 0 || Phase > 0;
            Flash = Mathf.Max(0, Flash - Time.unscaledDeltaTime * 3.2f);
            if (Phase > 0) { Phase += Time.unscaledDeltaTime * 1.15f; if (Phase >= 1) { Phase = 0; wait = Every; } }
            else if ((wait -= Time.unscaledDeltaTime) <= 0) Phase = .001f;
            if (live || Phase > 0) Draw();
        }

        internal void Draw()
        {
            sheet.Begin();
            var full = new Vector4(0, 0, 1, 1);
            sheet.Add(0, -h * .03f, w, h, full, new Color(0, 0, 0, .45f * Alpha), 0, default);
            sheet.Add(0, 0, w, h, full, new Color(1, 1, 1, Alpha), 0, new Vector4(0, Phase, Flash, 0));
            sheet.End();
        }
    }

    /// <summary>Kabartma altın ve beyaz rakamlar (Mobil/rakam0, rakam1).</summary>
    internal static class Digits
    {
        const string Set = "0123456789.,x$+%-/";
        static readonly int[] wide = { 79, 79, 79, 79, 79, 79, 79, 79, 79, 79, 39, 39, 79, 79, 78, 118, 39, 33 };
        const float Cap = 85; // hücredeki rakam boyu

        internal static float Width(string text, float size)
        {
            float w = 0;
            foreach (char ch in text) { int k = Set.IndexOf(ch); w += k < 0 ? 34 : wide[k] + 3; }
            return w * size / Cap;
        }

        /// <summary>size: rakamın boyu. align: -1 sol, 0 orta, 1 sağ.</summary>
        internal static void Draw(QuadSheet to, string text, float x, float y, float size, Color32 tint, int align = 0)
        {
            float k = size / Cap, at = x - Width(text, size) * (align + 1) * .5f;
            foreach (char ch in text)
            {
                int i = Set.IndexOf(ch);
                float w = i < 0 ? 34 : wide[i] + 3;
                if (i >= 0) to.Add(at + w * k * .5f, y, 128 * k, 160 * k, QuadSheet.Cell(i, 6, 3), tint);
                at += w * k;
            }
        }
    }

    /// <summary>Tek başına duran büyük sayı.</summary>
    internal sealed class BigNumber : MonoBehaviour
    {
        QuadSheet sheet;
        string shown;
        internal float Size;
        internal int Align;
        internal Color32 Tint = Color.white;
        /// <summary>Verilen genişliğe sığmayan sayı küçülür (0: sınırsız).</summary>
        internal float Room;

        internal static BigNumber On(Transform parent, float x, float y, float size, bool gold = true, int align = 0, float room = 0)
        {
            var q = QuadSheet.On(parent, ScreenKit.Tex(gold ? "rakam0" : "rakam1"), false, "Sayı");
            q.rectTransform.anchoredPosition = new Vector2(x, y);
            var b = q.gameObject.AddComponent<BigNumber>();
            b.sheet = q;
            b.Size = size;
            b.Align = align;
            b.Room = room;
            return b;
        }

        /// <summary>Rengi değiştirir ve yeniden çizer.</summary>
        internal void Paint(Color c)
        {
            Color32 to = c;
            if (to.r == Tint.r && to.g == Tint.g && to.b == Tint.b && to.a == Tint.a) return;
            Tint = to;
            string was = shown;
            shown = null;
            Value = was;
        }

        /// <summary>Yazının tamamı kabartma rakamlarla yazılabiliyor mu?</summary>
        internal static bool Writes(string text) { foreach (char c in text) if ("0123456789.,x$+%-/ ".IndexOf(c) < 0) return false; return text.Length > 0; }

        internal string Value
        {
            get => shown;
            set
            {
                if (shown == value) return;
                shown = value;
                sheet.Begin();
                if (!string.IsNullOrEmpty(value))
                {
                    string said = Okey.Core.Lang.T(value); // İngilizcede binlik ayracı virgüldür
                    float size = Size, w = Digits.Width(said, size);
                    if (Room > 0 && w > Room) size *= Room / w;
                    Digits.Draw(sheet, said, 0, 0, size, Tint, Align);
                }
                sheet.End();
            }
        }
    }

    /// <summary>Köşeleri yuvarlak resim; maske gerektirmez.</summary>
    internal sealed class RoundPic : MaskableGraphic
    {
        Texture art;
        float radius;
        public override Texture mainTexture => art ? art : s_WhiteTexture;

        internal static RoundPic On(Transform parent, string name, float x, float y, float w, float h, float radius)
        {
            var p = ScreenKit.Node(parent, x, y, w, h, name).gameObject.AddComponent<RoundPic>();
            p.art = ScreenKit.Tex(name);
            p.radius = radius;
            return p;
        }

        internal Texture Art => art;
        internal void Show(Texture t) { art = t; SetAllDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            // Kutu resimden geniş ya da dar ise resim ortalanıp taşan yanı kesilir.
            float ta = art ? (float)art.width / art.height : r.width / r.height, ra = r.width / r.height;
            float su = ta > ra ? ra / ta : 1, sv = ta > ra ? 1 : ta / ra;
            Vector2 Uv(float x, float y) => new(.5f + ((x - r.xMin) / r.width - .5f) * su, .5f + ((y - r.yMin) / r.height - .5f) * sv);
            vh.AddVert(r.center, color, Uv(r.center.x, r.center.y));
            const int step = 7;
            int n = 0;
            for (int c = 0; c < 4; c++)
            {
                float cx = c is 0 or 3 ? r.xMax - radius : r.xMin + radius, cy = c < 2 ? r.yMax - radius : r.yMin + radius;
                for (int i = 0; i <= step; i++)
                {
                    float a = (c + (float)i / step) * Mathf.PI * .5f, x = cx + Mathf.Cos(a) * radius, y = cy + Mathf.Sin(a) * radius;
                    vh.AddVert(new Vector3(x, y), color, Uv(x, y));
                    n++;
                }
            }
            for (int i = 1; i <= n; i++) vh.AddTriangle(0, i % n + 1, i);
        }
    }

    /// <summary>Dilimli çark: her dilim kendi renginde, kenara doğru aydınlanır.</summary>
    internal sealed class Pie : MaskableGraphic
    {
        Color[] slices;
        float radius, hole;

        internal static Pie On(Transform parent, float radius, float hole, Color[] slices)
        {
            var p = ScreenKit.Node(parent, 0, 0, radius * 2, radius * 2, "Çark").gameObject.AddComponent<Pie>();
            p.slices = slices;
            p.radius = radius;
            p.hole = hole;
            p.raycastTarget = false;
            return p;
        }

        /// <summary>Dilimin ortası; ilk dilim tepede, saat yönünde.</summary>
        internal static float Angle(int slice, int count) => (90 - (slice + .5f) * 360f / count) * Mathf.Deg2Rad;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (slices == null) return;
            int n = 0, parts = Mathf.Max(2, 96 / slices.Length);
            float each = 2 * Mathf.PI / slices.Length;
            void Strip(float a, float b, float r0, float r1, Color inner, Color outer)
            {
                Vector3 P(float t, float r) => new(Mathf.Cos(t) * r, Mathf.Sin(t) * r);
                vh.AddVert(P(a, r0), inner, Vector4.zero);
                vh.AddVert(P(a, r1), outer, Vector4.zero);
                vh.AddVert(P(b, r1), outer, Vector4.zero);
                vh.AddVert(P(b, r0), inner, Vector4.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
                n += 4;
            }
            for (int s = 0; s < slices.Length; s++)
            {
                float from = Mathf.PI / 2 - s * each;
                Color c = slices[s], dark = Color.Lerp(c, Color.black, .45f), light = Color.Lerp(c, Color.white, .10f);
                for (int i = 0; i < parts; i++) Strip(from - each * i / parts, from - each * (i + 1) / parts, hole, radius, dark * color, light * color);
                float thin = Mathf.Min(.012f, each * .06f);
                Strip(from + thin, from - thin, hole, radius, new Color(1, 1, 1, .35f) * color, new Color(1, 1, 1, .75f) * color);
            }
        }
    }

    /// <summary>Kıvılcım, konfeti, altın yağmuru. Bütün parçacıklar üç çizimle biter.</summary>
    internal sealed class Sparks : MonoBehaviour
    {
        internal enum Kind { Dot, Star, Ring, Streak, Smoke, Paper, Ball, Shard, Coin }
        struct Bit { public Vector2 At, Speed, From, Goal; public float Age, Life, Size, Grow, Turn, Spin, Pull, Drag, Delay, Bend; public bool Homing, Aim; public Kind Kind; public Color Tint; }
        const int Most = 1100;
        /// <summary>Bir yere uçan para vardı.</summary>
        internal Action<Vector2> Arrived;
        readonly List<Bit> bits = new();
        QuadSheet light, plain, coins;

        internal static Sparks On(Transform parent)
        {
            var root = ScreenKit.Node(parent, name: "Parçacıklar");
            var s = root.gameObject.AddComponent<Sparks>();
            s.plain = QuadSheet.On(root, ScreenKit.Tex("parca"));
            s.coins = QuadSheet.On(root, ScreenKit.Tex("para"));
            s.light = QuadSheet.On(root, ScreenKit.Tex("parca"), true);
            return s;
        }

        internal bool Any => bits.Count > 0;

        void Put(Bit b) { if (bits.Count < Most) bits.Add(b); }

        /// <summary>Simgenin patlaması: renkli kırıklar, parıltılar ve genişleyen halka.</summary>
        internal void Burst(Vector2 at, Color tint, float size, int count = 9)
        {
            var bright = Color.Lerp(tint, Color.white, .45f);
            Put(new Bit { At = at, Kind = Kind.Dot, Life = .32f, Size = size * 1.7f, Grow = .5f, Tint = new Color(bright.r, bright.g, bright.b, .9f) });
            Put(new Bit { At = at, Kind = Kind.Ring, Life = .42f, Size = size * .6f, Grow = 2.2f, Tint = new Color(bright.r, bright.g, bright.b, .8f) });
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value * 6.283f, v = size * UnityEngine.Random.Range(1.6f, 4.6f);
                bool star = i % 3 == 0;
                Put(new Bit
                {
                    At = at, Speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Kind = star ? Kind.Star : i % 3 == 1 ? Kind.Ball : Kind.Shard, Life = UnityEngine.Random.Range(.4f, .85f),
                    Size = size * (star ? UnityEngine.Random.Range(.28f, .5f) : UnityEngine.Random.Range(.10f, .22f)), Pull = size * 5, Drag = 2.2f, Spin = UnityEngine.Random.Range(-9f, 9f), Tint = star ? bright : tint
                });
            }
        }

        internal void Twinkle(Vector2 at, float spread, Color tint, int count, float size)
        {
            for (int i = 0; i < count; i++)
                Put(new Bit { At = at + UnityEngine.Random.insideUnitCircle * spread, Kind = Kind.Star, Life = UnityEngine.Random.Range(.5f, 1.1f), Delay = UnityEngine.Random.value * .5f, Size = size * UnityEngine.Random.Range(.5f, 1.2f), Spin = UnityEngine.Random.Range(-1.5f, 1.5f), Tint = tint });
        }

        /// <summary>Altın fışkırması.</summary>
        internal void Coins(Vector2 at, int count, float power, float size = 54, float spread = .5f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI / 2 + UnityEngine.Random.Range(-spread, spread);
                Put(new Bit
                {
                    At = at + new Vector2(UnityEngine.Random.Range(-30f, 30f), 0), Speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * power * UnityEngine.Random.Range(.65f, 1.15f), Kind = Kind.Coin, Life = 3.2f, Delay = i * .012f,
                    Size = size * UnityEngine.Random.Range(.7f, 1.15f), Pull = power * 1.35f, Turn = UnityEngine.Random.value * 8, Spin = UnityEngine.Random.Range(8f, 20f), Tint = Color.white
                });
            }
        }

        static readonly Color[] papers = { ScreenKit.Hex("FF4A6A"), ScreenKit.Hex("FFC72B"), ScreenKit.Hex("3FD07A"), ScreenKit.Hex("4AA8FF"), ScreenKit.Hex("B46AFF"), ScreenKit.Hex("FFFFFF") };
        internal void Confetti(float width, float top, int count)
        {
            for (int i = 0; i < count; i++)
                Put(new Bit
                {
                    At = new Vector2(UnityEngine.Random.Range(-width, width) * .5f, top + UnityEngine.Random.value * 120), Speed = new Vector2(UnityEngine.Random.Range(-70f, 70f), -UnityEngine.Random.Range(140f, 380f)), Kind = Kind.Paper, Life = 4.5f,
                    Delay = UnityEngine.Random.value * .8f, Size = UnityEngine.Random.Range(16f, 28f), Pull = 90, Turn = UnityEngine.Random.value * 6, Spin = UnityEngine.Random.Range(-7f, 7f), Tint = papers[i % papers.Length]
                });
        }

        /// <summary>Paralar kavis çizerek hedefe uçar; her varışta Arrived çağrılır.</summary>
        internal void Fly(Vector2 from, Vector2 to, int count, float size = 44, float delay = 0)
        {
            for (int i = 0; i < count; i++)
                Put(new Bit
                {
                    At = from, From = from + UnityEngine.Random.insideUnitCircle * size * .5f, Goal = to, Homing = true, Bend = UnityEngine.Random.Range(-.45f, .45f), Kind = Kind.Coin, Life = UnityEngine.Random.Range(.55f, .78f),
                    Delay = delay + i * .035f, Size = size * UnityEngine.Random.Range(.8f, 1.1f), Turn = UnityEngine.Random.value * 8, Spin = UnityEngine.Random.Range(14f, 26f), Tint = Color.white
                });
        }

        /// <summary>Havai fişek: uçlarını çeken ışık demetleri.</summary>
        internal void Firework(Vector2 at, Color tint, float power, int count = 34)
        {
            var bright = Color.Lerp(tint, Color.white, .5f);
            Put(new Bit { At = at, Kind = Kind.Dot, Life = .45f, Size = power * 1.1f, Grow = .4f, Tint = bright });
            for (int i = 0; i < count; i++)
            {
                float a = (i + UnityEngine.Random.value * .7f) / count * 6.283f, v = power * (i % 2 == 0 ? UnityEngine.Random.Range(1.7f, 2.3f) : UnityEngine.Random.Range(.8f, 1.5f));
                Put(new Bit { At = at, Speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Kind = Kind.Streak, Aim = true, Life = UnityEngine.Random.Range(.7f, 1.15f), Size = power * .24f, Grow = -.5f, Pull = power * 1.1f, Drag = 2.4f, Tint = i % 3 == 0 ? bright : tint });
            }
            Twinkle(at, power * .8f, bright, 12, power * .14f);
        }

        /// <summary>Yönüne uzayan kıvılcımlar: çarpma, sürtme, kaynak.</summary>
        internal void Spray(Vector2 at, Vector2 way, float spread, int count, float power, Color tint, float size = 40)
        {
            float mid = Mathf.Atan2(way.y, way.x);
            for (int i = 0; i < count; i++)
            {
                float a = mid + UnityEngine.Random.Range(-spread, spread), v = power * UnityEngine.Random.Range(.4f, 1.2f);
                Put(new Bit { At = at, Speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Kind = Kind.Streak, Aim = true, Life = UnityEngine.Random.Range(.25f, .6f), Size = size * UnityEngine.Random.Range(.6f, 1.2f), Grow = -.4f, Pull = power * 1.4f, Drag = 1.6f, Tint = Color.Lerp(tint, Color.white, UnityEngine.Random.value * .6f) });
            }
        }

        /// <summary>Tüy, yaprak, çip gibi düz parçalar; ağır ağır iner.</summary>
        internal void Shed(Vector2 at, Color tint, int count, float power, float size)
        {
            for (int i = 0; i < count; i++)
                Put(new Bit { At = at, Speed = UnityEngine.Random.insideUnitCircle * power + Vector2.up * power * .4f, Kind = Kind.Paper, Life = UnityEngine.Random.Range(.9f, 1.6f), Size = size * UnityEngine.Random.Range(.6f, 1.2f), Pull = power * .7f, Drag = 2.2f, Turn = UnityEngine.Random.value * 6, Spin = UnityEngine.Random.Range(-7f, 7f), Tint = tint });
        }

        internal void Flash(Vector2 at, Color tint, float size, float life = .4f, float grow = 1) =>
            Put(new Bit { At = at, Kind = Kind.Dot, Life = life, Size = size, Grow = grow, Tint = tint });
        internal void Wave(Vector2 at, Color tint, float size, float life = .5f) =>
            Put(new Bit { At = at, Kind = Kind.Ring, Life = life, Size = size * .3f, Grow = 3, Tint = tint });
        internal void Trail(Vector2 at, Color tint, float size) =>
            Put(new Bit { At = at + UnityEngine.Random.insideUnitCircle * size * .15f, Kind = Kind.Dot, Life = .4f, Size = size, Grow = -.7f, Tint = tint });
        internal void Smoke(Vector2 at, Vector2 speed, float size, float life = .9f) =>
            Put(new Bit { At = at, Speed = speed, Kind = Kind.Smoke, Life = life, Size = size, Grow = 1.6f, Drag = 1.5f, Turn = UnityEngine.Random.value * 6, Spin = UnityEngine.Random.Range(-1f, 1f), Tint = new Color(.85f, .85f, .88f, .55f) });
        internal void Wipe() { bits.Clear(); plain.Clear(); light.Clear(); coins.Clear(); }

        void Update()
        {
            if (bits.Count == 0 && plain.Count + light.Count + coins.Count == 0) return;
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            plain.Begin();
            light.Begin();
            coins.Begin();
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (b.Delay > 0) { b.Delay -= dt; bits[i] = b; continue; }
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    bits[i] = bits[^1];
                    bits.RemoveAt(bits.Count - 1);
                    if (b.Homing) Arrived?.Invoke(b.Goal);
                    continue;
                }
                if (b.Homing)
                {
                    float q = b.Age / b.Life;
                    q = q * q * (2.2f - 1.2f * q);
                    var way = b.Goal - b.From;
                    b.At = b.From + way * q + new Vector2(-way.y, way.x) * (b.Bend * Mathf.Sin(q * Mathf.PI)) + Vector2.up * (60 * Mathf.Sin(q * Mathf.PI));
                }
                else
                {
                    b.Speed.y -= b.Pull * dt;
                    if (b.Drag > 0) b.Speed *= Mathf.Exp(-b.Drag * dt);
                    b.At += b.Speed * dt;
                }
                b.Turn += b.Spin * dt;
                bits[i] = b;
                float t = b.Age / b.Life, size = b.Size * (1 + b.Grow * ScreenKit.Out(t));
                var c = b.Tint;
                if (b.Kind == Kind.Coin)
                {
                    // Sekiz kare yarım turu verir; ikinci yarı aynı karelerle sürer.
                    if (b.Homing) size *= 1 - .35f * t; else c.a *= Mathf.Clamp01((1 - t) * 5);
                    coins.Add(b.At.x, b.At.y, size, size, QuadSheet.Cell((int)Mathf.Repeat(b.Turn, 8), 4, 2), c);
                    continue;
                }
                bool star = b.Kind == Kind.Star;
                c.a *= star ? Mathf.Sin(t * Mathf.PI) : b.Kind == Kind.Paper ? Mathf.Clamp01((1 - t) * 4) : 1 - t * t;
                if (b.Aim)
                {
                    // Işık çubuğu gittiği yöne uzar, yavaşladıkça kısalır.
                    float v = b.Speed.magnitude;
                    light.Add(b.At.x, b.At.y, size * .8f, size * .5f + Mathf.Min(size * 3, v * .10f), QuadSheet.Cell((int)Kind.Streak, 4, 4), c, Mathf.Atan2(b.Speed.y, b.Speed.x) - Mathf.PI / 2);
                    continue;
                }
                float w = size * (b.Kind == Kind.Paper ? Mathf.Abs(Mathf.Cos(b.Age * b.Spin)) * .8f + .2f : 1);
                var to = b.Kind is Kind.Dot or Kind.Star or Kind.Ring or Kind.Streak ? light : plain;
                to.Add(b.At.x, b.At.y, w, size, QuadSheet.Cell((int)b.Kind, 4, 4), c, b.Kind is Kind.Ring or Kind.Dot ? 0 : b.Turn);
            }
            plain.End();
            light.End();
            coins.End();
        }
    }
}
