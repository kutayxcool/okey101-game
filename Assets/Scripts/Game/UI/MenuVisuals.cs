using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Procedural 9-slice rounded UI sprites (fill, crisp rim border, soft drop shadow)
    /// and interactive smooth hover/press button transitions.
    /// </summary>
    internal static class MenuVisuals
    {
        static readonly Dictionary<int, Sprite> fillSprites = new();
        static readonly Dictionary<int, Sprite> rimSprites = new();
        static Sprite shadowSprite, yazBozSprite;

        public static Sprite RoundedFill(int radius, float verticalGradient = 0.16f)
        {
            radius = Mathf.Clamp(radius, 2, 24);
            int key = (radius << 8) | Mathf.RoundToInt(verticalGradient * 100f);
            if (fillSprites.TryGetValue(key, out var cached) && cached) return cached;

            int size = Mathf.Max(64, radius * 4);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                float t = size > 1 ? (float)y / (size - 1) : 1f;
                float shade = Mathf.Lerp(1f - verticalGradient, 1f, t);
                byte lum = (byte)Mathf.Clamp(Mathf.RoundToInt(shade * 255f), 0, 255);

                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedBoxSdf(x + 0.5f - half, y + 0.5f - half, half - 1f, half - 1f, r);
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            float b = radius + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return fillSprites[key] = sprite;
        }

        public static Sprite RoundedRim(int radius, float thickness = 1.6f)
        {
            radius = Mathf.Clamp(radius, 2, 24);
            int key = (radius << 8) | Mathf.RoundToInt(thickness * 10f);
            if (rimSprites.TryGetValue(key, out var cached) && cached) return cached;

            int size = Mathf.Max(64, radius * 4);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                float topBias = Mathf.Lerp(0.62f, 1f, size > 1 ? (float)y / (size - 1) : 1f);
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedBoxSdf(x + 0.5f - half, y + 0.5f - half, half - 1f, half - 1f, r);
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + thickness));
                    float ring = Mathf.Clamp01(outer - inner) * topBias;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(ring * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            float b = radius + 3;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return rimSprites[key] = sprite;
        }

        public static Sprite SoftShadow()
        {
            if (shadowSprite) return shadowSprite;

            const int size = 96;
            const float spread = 18f;
            const float radius = 22f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float boxHalf = half - spread;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedBoxSdf(x + 0.5f - half, y + 0.5f - half, boxHalf, boxHalf, radius);
                    float norm = Mathf.Clamp01(1f - Mathf.Max(0f, dist) / spread);
                    float soft = norm * norm * (3f - 2f * norm);
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(soft * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            const float border = 34f;
            shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            shadowSprite.hideFlags = HideFlags.HideAndDontSave;
            return shadowSprite;
        }

        /// <summary>
        /// Procedurally generates a traditional Turkish coffeehouse ruled "Yaz-Boz" tally notebook sheet
        /// (warm cream paper fiber grain, horizontal blue notebook lines, red margin line, and aged edges).
        /// </summary>
        public static Sprite YazBozPaperSprite()
        {
            if (yazBozSprite) return yazBozSprite;

            const int w = 512, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[w * h];
            var rng = new System.Random(10199);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                // Distance from top (top is y = h - 1 in Unity texture coordinates).
                int fromTop = (h - 1) - y;
                bool isHeaderDoubleLine = fromTop == 74 || fromTop == 78;
                bool isRuledLine = fromTop > 88 && ((fromTop - 88) % 28 == 0);

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float edgeX = Mathf.Min(nx, 1f - nx);
                    float edgeY = Mathf.Min(ny, 1f - ny);
                    float vignette = 1f - Mathf.Clamp01(1f - Mathf.Min(edgeX, edgeY) * 14f) * 0.085f;
                    float grain = (float)(rng.NextDouble() - 0.5) * 0.022f;

                    // Warm vintage cream paper base.
                    float r = (0.960f + grain) * vignette;
                    float g = (0.922f + grain) * vignette;
                    float b = (0.835f + grain) * vignette;

                    // Subtle spiral notebook punch holes along the very top edge.
                    if (fromTop >= 6 && fromTop <= 18)
                    {
                        int localX = (x + 16) % 32 - 16;
                        int localY = fromTop - 12;
                        if (localX * localX + localY * localY <= 25)
                        {
                            r *= 0.34f; g *= 0.28f; b *= 0.22f;
                        }
                    }

                    // Horizontal light-blue ruled notebook lines.
                    if (isRuledLine && x > 14 && x < w - 14)
                    {
                        r = Mathf.Lerp(r, 0.44f, 0.34f);
                        g = Mathf.Lerp(g, 0.62f, 0.34f);
                        b = Mathf.Lerp(b, 0.78f, 0.34f);
                    }

                    // Double red-brown header rule under notebook title.
                    if (isHeaderDoubleLine && x > 14 && x < w - 14)
                    {
                        r = Mathf.Lerp(r, 0.64f, 0.55f);
                        g = Mathf.Lerp(g, 0.22f, 0.55f);
                        b = Mathf.Lerp(b, 0.18f, 0.55f);
                    }

                    // Classic vertical red margin line on the left.
                    if ((x == 68 || x == 69) && fromTop > 26 && fromTop < h - 14)
                    {
                        r = Mathf.Lerp(r, 0.78f, 0.46f);
                        g = Mathf.Lerp(g, 0.26f, 0.46f);
                        b = Mathf.Lerp(b, 0.22f, 0.46f);
                    }

                    // Soft vertical column separators for the 4 players.
                    if (fromTop > 78 && fromTop < h - 18)
                    {
                        int colW = (w - 84) / 4;
                        for (int c = 1; c < 4; c++)
                        {
                            int cx = 70 + c * colW;
                            if (x == cx)
                            {
                                r = Mathf.Lerp(r, 0.42f, 0.28f);
                                g = Mathf.Lerp(g, 0.50f, 0.28f);
                                b = Mathf.Lerp(b, 0.60f, 0.28f);
                            }
                        }
                    }

                    // Soft rounded outer corners.
                    float sdf = RoundedBoxSdf(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f, w * 0.5f - 1f, h * 0.5f - 1f, 10f);
                    float alpha = Mathf.Clamp01(0.5f - sdf);

                    pixels[y * w + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            yazBozSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            yazBozSprite.hideFlags = HideFlags.HideAndDontSave;
            return yazBozSprite;
        }

        static float RoundedBoxSdf(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - (bx - r);
            float qy = Mathf.Abs(py) - (by - r);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - r;
        }
    }

    /// <summary>
    /// Smooth scale, tint, rim, accent bar, and chevron transitions for modern menu buttons.
    /// </summary>
    internal sealed class ModernButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Button button;
        Image fill;
        Image rim;
        Image accent;
        RectTransform accentRect;
        RectTransform chevronRect;
        Color baseColor, hoverColor, pressColor, disabledColor;
        Color rimIdle, rimHover;
        Color accentIdle, accentHover;
        float accentBaseH, accentHoverH;
        Vector2 chevronBasePos;
        bool hovered, pressed;

        public void Configure(
            Button targetButton,
            Image fillImage,
            Image rimImage,
            Image accentImage,
            RectTransform chevron,
            Color normal,
            Color rimColor,
            Color accentColor,
            float baseAccentHeight,
            float hoverAccentHeight)
        {
            button = targetButton;
            fill = fillImage;
            rim = rimImage;
            accent = accentImage;
            accentRect = accentImage ? accentImage.rectTransform : null;
            chevronRect = chevron;
            if (chevronRect) chevronBasePos = chevronRect.anchoredPosition;
            SetBaseColor(normal, rimColor, accentColor);
            accentBaseH = baseAccentHeight;
            accentHoverH = hoverAccentHeight;
            ApplyInstant();
        }

        public void SetBaseColor(Color normal, Color? rimOverride = null, Color? accentOverride = null)
        {
            baseColor = normal;
            hoverColor = Color.Lerp(normal, new Color(1f, 0.92f, 0.76f, normal.a), 0.20f);
            pressColor = Color.Lerp(normal, new Color(0.06f, 0.04f, 0.03f, normal.a), 0.26f);
            disabledColor = new Color(normal.r * 0.55f, normal.g * 0.55f, normal.b * 0.55f, normal.a * 0.6f);

            if (rimOverride.HasValue)
            {
                rimIdle = rimOverride.Value;
                rimHover = new Color(rimIdle.r, rimIdle.g, rimIdle.b, Mathf.Clamp01(rimIdle.a * 2.35f + 0.16f));
            }
            if (accentOverride.HasValue)
            {
                accentIdle = new Color(accentOverride.Value.r, accentOverride.Value.g, accentOverride.Value.b, 0.68f);
                accentHover = new Color(accentOverride.Value.r, accentOverride.Value.g, accentOverride.Value.b, 1f);
            }
        }

        void OnDisable()
        {
            hovered = false;
            pressed = false;
            ApplyInstant();
        }

        void ApplyInstant()
        {
            transform.localScale = Vector3.one;
            bool active = !button || button.interactable;
            if (fill) fill.color = active ? baseColor : disabledColor;
            if (rim) rim.color = rimIdle;
            if (accent) accent.color = accentIdle;
            if (accentRect) accentRect.sizeDelta = new Vector2(accentRect.sizeDelta.x, accentBaseH);
            if (chevronRect) chevronRect.anchoredPosition = chevronBasePos;
        }

        void Update()
        {
            bool interactable = !button || button.interactable;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 14f;

            float targetScale = !interactable ? 1f : pressed ? 0.982f : hovered ? 1.022f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, dt);

            if (fill)
            {
                Color targetFill = !interactable ? disabledColor : pressed ? pressColor : hovered ? hoverColor : baseColor;
                fill.color = Color.Lerp(fill.color, targetFill, dt);
            }

            if (rim)
            {
                Color targetRim = interactable && hovered ? rimHover : rimIdle;
                rim.color = Color.Lerp(rim.color, targetRim, dt);
            }

            if (accent && accentRect)
            {
                bool lit = interactable && hovered;
                accent.color = Color.Lerp(accent.color, lit ? accentHover : accentIdle, dt);
                float h = Mathf.Lerp(accentRect.sizeDelta.y, lit ? accentHoverH : accentBaseH, dt);
                accentRect.sizeDelta = new Vector2(accentRect.sizeDelta.x, h);
            }

            if (chevronRect)
            {
                Vector2 targetPos = chevronBasePos + (interactable && hovered ? new Vector2(4f, 0f) : Vector2.zero);
                chevronRect.anchoredPosition = Vector2.Lerp(chevronRect.anchoredPosition, targetPos, dt);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
    }

    /// <summary>
    /// Soft ease-out fade + gentle rise + micro-scale entrance for menu cards and subpages.
    /// </summary>
    internal sealed class MenuPageEntrance : MonoBehaviour
    {
        CanvasGroup group;
        RectTransform rect;
        Vector2 targetPos;
        float elapsed, duration, slideOffset;
        bool initialized;

        public void Play(float durationSeconds = 0.34f, float risePixels = 16f)
        {
            rect = transform as RectTransform;
            group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();
            targetPos = rect ? rect.anchoredPosition : Vector2.zero;
            duration = Mathf.Max(0.08f, durationSeconds);
            slideOffset = risePixels;
            elapsed = 0f;
            initialized = true;
            Apply(0f);
        }

        void Update()
        {
            if (!initialized) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Mathf.Clamp01(elapsed / duration);
            Apply(t);
            if (t >= 1f) initialized = false;
        }

        void Apply(float t)
        {
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            if (group) group.alpha = ease;
            if (rect)
            {
                rect.anchoredPosition = targetPos + new Vector2(0f, -slideOffset * (1f - ease));
                float s = Mathf.Lerp(0.975f, 1f, ease);
                rect.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    /// <summary>
    /// Staggered soft entrance for individual menu plaques/buttons so the menu glides in like tiles laid on felt.
    /// </summary>
    internal sealed class MenuStaggerItem : MonoBehaviour
    {
        CanvasGroup group;
        RectTransform rect;
        Vector2 basePos;
        float delay, elapsed, duration;
        bool running;

        public void Play(float delaySeconds, float durationSeconds = 0.28f, float offsetY = 12f)
        {
            rect = transform as RectTransform;
            group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();
            basePos = rect ? rect.anchoredPosition : Vector2.zero;
            delay = Mathf.Max(0f, delaySeconds);
            duration = Mathf.Max(0.08f, durationSeconds);
            elapsed = 0f;
            running = true;
            group.alpha = 0f;
            if (rect) rect.anchoredPosition = basePos + new Vector2(0f, -offsetY);
            this.offsetY = offsetY;
        }

        float offsetY;

        void Update()
        {
            if (!running) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (elapsed < delay) return;
            float t = Mathf.Clamp01((elapsed - delay) / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            if (group) group.alpha = ease;
            if (rect) rect.anchoredPosition = basePos + new Vector2(0f, -offsetY * (1f - ease));
            if (t >= 1f) running = false;
        }
    }

    /// <summary>
    /// Gentle breathing glow for subtle gold rims, update badges, and crests.
    /// </summary>
    internal sealed class MenuPulseGlow : MonoBehaviour
    {
        Graphic target;
        Color baseColor;
        float minAlpha, maxAlpha, speed;

        public void Configure(Graphic graphic, float minA, float maxA, float hz = 1.6f)
        {
            target = graphic;
            if (target) baseColor = target.color;
            minAlpha = minA;
            maxAlpha = maxA;
            speed = hz;
        }

        void Update()
        {
            if (!target) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed * Mathf.PI);
            var c = baseColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
            target.color = c;
        }
    }

    /// <summary>
    /// Soft, cinematic top-down drift & subtle mouse parallax over the live 3D green baize Okey table.
    /// Automatically pauses when not on a menu preview screen (e.g., Character Showcase or live gameplay).
    /// </summary>
    internal sealed class MenuCameraDrift : MonoBehaviour
    {
        public bool Active;
        public bool Focused;
        Camera cam;
        Vector2 smoothMouse;
        float phase;
        float zoomBlend;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (!Active || !cam) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            phase += dt;
            zoomBlend = Mathf.Lerp(zoomBlend, Focused ? 1f : 0f, 1f - Mathf.Exp(-7.5f * dt));

            // Subtle pointer parallax in normalized screen coordinates (-1..1).
            Vector2 targetMouse = Vector2.zero;
            if (UnityEngine.InputSystem.Mouse.current != null && Screen.width > 0 && Screen.height > 0)
            {
                var p = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                targetMouse = new Vector2(
                    Mathf.Clamp((p.x / Screen.width) * 2f - 1f, -1f, 1f),
                    Mathf.Clamp((p.y / Screen.height) * 2f - 1f, -1f, 1f));
            }
            smoothMouse = Vector2.Lerp(smoothMouse, targetMouse, 1f - Mathf.Exp(-3.2f * dt));

            float sway = Mathf.Lerp(1f, 0.06f, zoomBlend);
            float driftX = (Mathf.Sin(phase * 0.24f) * 0.085f + smoothMouse.x * 0.075f) * sway;
            float driftZ = Mathf.Lerp(Mathf.Cos(phase * 0.19f) * 0.065f + smoothMouse.y * 0.055f, -0.01f, zoomBlend);
            float baseY = Mathf.Lerp(2.74f, 2.30f, zoomBlend);
            float driftY = baseY + Mathf.Sin(phase * 0.32f) * 0.032f * sway;
            float roll = (Mathf.Sin(phase * 0.17f) * 1.15f - smoothMouse.x * 0.85f) * sway;
            float tiltX = 90f - smoothMouse.y * 1.1f * sway;
            float tiltZ = smoothMouse.x * 0.9f * sway;

            cam.transform.SetPositionAndRotation(
                new Vector3(driftX, driftY, driftZ),
                Quaternion.Euler(tiltX, roll, tiltZ));
            cam.fieldOfView = Mathf.Lerp(55.6f + Mathf.Sin(phase * 0.28f) * 0.65f, 52.0f, zoomBlend);
        }
    }

    /// <summary>
    /// Subtle ink-on-paper hover feedback for transparent notebook controls:
    /// gentle ink color shift, micro scale lift, soft pencil highlight wash, and sliding ink underline.
    /// </summary>
    internal sealed class NotebookInkHover : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Button button;
        Text label;
        Image highlight;
        Image underline;
        Image rim;
        Color restInk, hoverInk, restRim, hoverRim;
        float hoverBlend, pressBlend;
        bool hovered, pressed;

        public void Configure(Button targetButton, Text textLabel, Image bgHighlight, Image inkUnderline, Image borderRim,
            Color normalInk, Color activeInk, Color? normalRim = null, Color? activeRim = null)
        {
            button = targetButton;
            label = textLabel;
            highlight = bgHighlight;
            underline = inkUnderline;
            rim = borderRim;
            restInk = normalInk;
            hoverInk = activeInk;
            restRim = normalRim ?? Color.clear;
            hoverRim = activeRim ?? activeInk;
            Apply(0f, 0f);
        }

        public void SetRestInk(Color c)
        {
            restInk = c;
            Apply(hoverBlend, pressBlend);
        }

        public void OnPointerEnter(PointerEventData e) => hovered = true;
        public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e) => pressed = false;

        void OnDisable()
        {
            hovered = pressed = false;
            hoverBlend = pressBlend = 0f;
            Apply(0f, 0f);
        }

        void Update()
        {
            bool interactable = !button || button.interactable;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float targetH = (interactable && hovered) ? 1f : 0f;
            float targetP = (interactable && pressed) ? 1f : 0f;
            hoverBlend = Mathf.Lerp(hoverBlend, targetH, 1f - Mathf.Exp(-18f * dt));
            pressBlend = Mathf.Lerp(pressBlend, targetP, 1f - Mathf.Exp(-24f * dt));
            Apply(hoverBlend, pressBlend);
        }

        void Apply(float h, float p)
        {
            bool interactable = !button || button.interactable;
            float scale = interactable ? (1f + 0.032f * h - 0.025f * p) : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
            if (label)
            {
                var c = Color.Lerp(restInk, hoverInk, h);
                if (!interactable) c.a *= 0.45f;
                label.color = c;
            }
            if (highlight)
            {
                highlight.color = new Color(0.72f, 0.58f, 0.32f, interactable ? (0.14f * h + 0.08f * p) : 0f);
            }
            if (underline)
            {
                underline.fillAmount = interactable ? h : 0f;
                underline.color = new Color(hoverInk.r, hoverInk.g, hoverInk.b, 0.78f * h);
            }
            if (rim && restRim.a > 0f)
            {
                var rc = Color.Lerp(restRim, hoverRim, h);
                if (!interactable) rc.a *= 0.4f;
                rim.color = rc;
            }
        }
    }

    /// <summary>
    /// Gentle warm overhead lamp shimmer and ambient floating dust/steam motes over the main menu felt.
    /// </summary>
    internal sealed class MenuTableAtmosphere : MonoBehaviour
    {
        Light spot;
        float baseIntensity;
        Transform[] tiles;
        Vector3[] tileBase;
        float[] tilePhases;

        public void Init(Light overheadSpot, Transform[] decorativeTiles)
        {
            spot = overheadSpot;
            baseIntensity = spot ? spot.intensity : 9.2f;
            tiles = decorativeTiles ?? System.Array.Empty<Transform>();
            tileBase = new Vector3[tiles.Length];
            tilePhases = new float[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i]) tileBase[i] = tiles[i].localPosition;
                tilePhases[i] = i * 0.73f;
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (spot)
            {
                float breath = 1f + 0.035f * Mathf.Sin(t * 0.9f) + 0.015f * Mathf.Sin(t * 2.1f);
                spot.intensity = baseIntensity * breath;
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                if (!tiles[i]) continue;
                // Very subtle breathing micro-elevation on outer decorative tiles for tactile life.
                float lift = Mathf.Sin(t * 0.65f + tilePhases[i]) * 0.0012f;
                tiles[i].localPosition = tileBase[i] + new Vector3(0f, lift, 0f);
            }
        }
    }
}
