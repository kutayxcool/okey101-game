using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Polished, non-blocking kahvehane startup splash / loading overlay featuring a tilted Okey tile
    /// emblem, smooth dual-ring spinning loader, and eased percentage progress bar while assets load
    /// asynchronously off the main thread.
    /// </summary>
    internal sealed class StartupSplash : MonoBehaviour
    {
        CanvasGroup group;
        RectTransform spinnerRect, haloRect, fillRect;
        Text statusLabel, percentLabel;
        float displayedProgress, targetProgress, pulsePhase;
        bool fadingOut;
        const float BarWidth = 420f;

        static readonly string[] Tips =
        {
            "İpucu: Kuş görünümü için [Space] tuşuna basabilirsin.",
            "İpucu: Çayını bitirince kaşık tıngırdatıp [E/R] Cemal Dayı'yı çağırabilirsin.",
            "İpucu: Masada sohbet etmek için [Enter], kahvehane sözleri için [T] tuşunu kullan.",
            "İpucu: Kendi şarkılarını RadioMusic klasörüne atarak 3D radyoda çalabilirsin."
        };

        public static StartupSplash Show()
        {
            var go = new GameObject("BaslangicYukleme", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .65f;

            var splash = go.AddComponent<StartupSplash>();
            splash.Build(go.transform);
            return splash;
        }

        void Build(Transform root)
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Deep warm espresso-emerald kahvehane backdrop.
            var bg = MakeRect(root, "ArkaPlan", 0, 0, 0, 0);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = new Color32(14, 10, 7, 255);

            // Subtle warm spotlight glow behind the card.
            var glow = MakeRect(root, "IsikHalesi", 0, 14, 720, 520);
            var glowImg = glow.gameObject.AddComponent<Image>();
            glowImg.sprite = MenuVisuals.SoftShadow();
            glowImg.type = Image.Type.Sliced;
            glowImg.color = new Color32(28, 72, 54, 96);

            // Main framed card with warm walnut/emerald gradient & gold border.
            var card = MakeRect(root, "Kart", 0, 8, 560, 386);
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.sprite = MenuVisuals.RoundedFill(20, 0.16f);
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color32(22, 16, 12, 248);

            var rim = MakeRect(card, "Cerceve", 0, 0, 0, 0);
            rim.anchorMin = Vector2.zero;
            rim.anchorMax = Vector2.one;
            var rimImg = rim.gameObject.AddComponent<Image>();
            rimImg.sprite = MenuVisuals.RoundedRim(20, 2.0f);
            rimImg.type = Image.Type.Sliced;
            rimImg.color = new Color32(245, 196, 120, 128);

            // Mini tilted ivory Okey tile crest ("13" crimson + dot).
            var tile = MakeRect(card, "TasArma", 0, 136, 44, 58);
            tile.localRotation = Quaternion.Euler(0f, 0f, -8f);
            var tileImg = tile.gameObject.AddComponent<Image>();
            tileImg.sprite = MenuVisuals.RoundedFill(7, 0.12f);
            tileImg.type = Image.Type.Sliced;
            tileImg.color = new Color32(242, 234, 214, 255);
            MakeLabel(tile, font, "13", 0, 8, 22, 40, new Color32(182, 28, 24, 255), FontStyle.Bold);
            var dot = MakeRect(tile, "Nokta", 0, -14, 8, 8);
            var dotImg = dot.gameObject.AddComponent<Image>();
            dotImg.sprite = MenuVisuals.RoundedFill(4, 0f);
            dotImg.color = new Color32(182, 28, 24, 255);

            // Title & subtitle.
            MakeLabel(card, font, "K A H V E H A N E", 0, 84, 13, 480, new Color32(245, 196, 120, 255), FontStyle.Bold);
            var title = MakeLabel(card, font, "Okey 101 & Pişti", 0, 48, 36, 480, new Color32(255, 244, 224, 255), FontStyle.Bold);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -2f);

            // Dual-ring smooth loader (subtle static ring + spinning gold arc).
            haloRect = MakeRect(card, "YukleyiciDis", 0, -16, 58, 58);
            var haloImg = haloRect.gameObject.AddComponent<Image>();
            haloImg.sprite = CreateRingSprite(full: true);
            haloImg.color = new Color32(245, 196, 120, 46);

            spinnerRect = MakeRect(card, "YukleyiciHalka", 0, -16, 58, 58);
            var spinImg = spinnerRect.gameObject.AddComponent<Image>();
            spinImg.sprite = CreateRingSprite(full: false);
            spinImg.color = new Color32(245, 196, 120, 255);

            // Sleek percentage-filling progress bar.
            var track = MakeRect(card, "IlerlemeZemin", 0, -76, BarWidth, 14);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.sprite = MenuVisuals.RoundedFill(7, 0f);
            trackImg.type = Image.Type.Sliced;
            trackImg.color = new Color32(12, 8, 6, 255);

            fillRect = MakeRect(track, "IlerlemeDolgu", 0, 0, 6, 10);
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(2f, 0f);
            var fillImg = fillRect.gameObject.AddComponent<Image>();
            fillImg.sprite = MenuVisuals.RoundedFill(5, 0.24f);
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color32(30, 148, 108, 255);

            percentLabel = MakeLabel(card, font, "%0", 0, -104, 17, 200, new Color32(245, 196, 120, 255), FontStyle.Bold);
            statusLabel = MakeLabel(card, font, "Kahvehane hazırlanıyor…", 0, -130, 14, 480, new Color32(224, 208, 182, 255), FontStyle.Normal);

            // Helpful kahvehane tip at the bottom.
            string tip = Tips[Random.Range(0, Tips.Length)];
            MakeLabel(card, font, tip, 0, -166, 12, 500, new Color32(168, 150, 126, 220), FontStyle.Italic);
        }

        public void SetProgress(float ratio, string status)
        {
            targetProgress = Mathf.Max(targetProgress, Mathf.Clamp01(ratio));
            if (statusLabel && !string.IsNullOrEmpty(status)) statusLabel.text = status;
        }

        public IEnumerator FadeOutAndClose()
        {
            targetProgress = 1f;
            if (statusLabel) statusLabel.text = "Hoş geldiniz!";
            float wait = 0f;
            while (displayedProgress < 0.99f && wait < 0.4f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            fadingOut = true;
            group.blocksRaycasts = false;
            float t = 0f;
            const float dur = 0.36f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                yield return null;
            }
            Destroy(gameObject);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            pulsePhase += dt;
            if (spinnerRect) spinnerRect.Rotate(0f, 0f, -260f * dt);
            if (haloRect)
            {
                float s = 1f + 0.04f * Mathf.Sin(pulsePhase * 3.2f);
                haloRect.localScale = new Vector3(s, s, 1f);
            }
            displayedProgress = Mathf.Lerp(displayedProgress, targetProgress, 1f - Mathf.Exp(-(fadingOut ? 14f : 7f) * dt));
            if (Mathf.Abs(displayedProgress - targetProgress) < 0.004f) displayedProgress = targetProgress;
            if (fillRect) fillRect.sizeDelta = new Vector2(Mathf.Max(6f, (BarWidth - 4f) * displayedProgress), 10f);
            if (percentLabel) percentLabel.text = $"%{Mathf.RoundToInt(displayedProgress * 100f)}";
        }

        static RectTransform MakeRect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Text MakeLabel(Transform parent, Font font, string text, float x, float y, int size, float w, Color color, FontStyle style)
        {
            var t = MakeRect(parent, "Yazi", x, y, w, size * 1.6f).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        static Sprite CreateRingSprite(bool full)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float rOut = c - 2f, rIn = c - 7.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(rOut - d + 0.5f) * Mathf.Clamp01(d - rIn + 0.5f);
                    float arc = 1f;
                    if (!full)
                    {
                        float ang = (Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI);
                        arc = ang < 0.72f ? Mathf.Pow(ang / 0.72f, 1.4f) : 0f;
                    }
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(ring * arc * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
