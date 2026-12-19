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
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 16f;

            float targetScale = !interactable ? 1f : pressed ? 0.984f : hovered ? 1.018f : 1f;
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
}
