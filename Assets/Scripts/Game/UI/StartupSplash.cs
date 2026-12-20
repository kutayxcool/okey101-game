using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>
    /// Smooth startup splash / loading overlay with both a spinning loader ring and a
    /// percentage-filling progress bar while initial audio, tile faces, and the 3D table load.
    /// </summary>
    internal sealed class StartupSplash : MonoBehaviour
    {
        CanvasGroup group;
        RectTransform spinnerRect, fillRect;
        Text statusLabel, percentLabel;
        float displayedProgress, targetProgress;
        bool fadingOut;
        const float BarWidth = 380f;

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

            // Fullscreen warm dark kahvehane background.
            var bg = MakeRect(root, "ArkaPlan", 0, 0, 0, 0);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = new Color32(18, 12, 8, 255);

            // Centered subtle gold-rimmed card.
            var card = MakeRect(root, "Kart", 0, 0, 520, 320);
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.sprite = MenuVisuals.RoundedFill(18, 0.14f);
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color32(28, 19, 13, 245);

            var rim = MakeRect(card, "Cerceve", 0, 0, 0, 0);
            rim.anchorMin = Vector2.zero;
            rim.anchorMax = Vector2.one;
            var rimImg = rim.gameObject.AddComponent<Image>();
            rimImg.sprite = MenuVisuals.RoundedRim(18, 1.8f);
            rimImg.type = Image.Type.Sliced;
            rimImg.color = new Color32(245, 196, 120, 96);

            // Title & subtitle.
            MakeLabel(card, font, "K A H V E H A N E", 0, 114, 13, 460, new Color32(245, 196, 120, 255), FontStyle.Bold);
            MakeLabel(card, font, "Okey 101 & Pişti", 0, 76, 36, 460, new Color32(255, 242, 220, 255), FontStyle.Bold);

            // Smooth spinning ring loader.
            spinnerRect = MakeRect(card, "YukleyiciHalka", 0, 6, 56, 56);
            var spinImg = spinnerRect.gameObject.AddComponent<Image>();
            spinImg.sprite = CreateSpinnerSprite();
            spinImg.color = new Color32(245, 196, 120, 255);

            // Percentage-filling progress bar.
            var track = MakeRect(card, "IlerlemeZemin", 0, -64, BarWidth, 16);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.sprite = MenuVisuals.RoundedFill(8, 0f);
            trackImg.type = Image.Type.Sliced;
            trackImg.color = new Color32(14, 9, 6, 255);

            fillRect = MakeRect(track, "IlerlemeDolgu", 0, 0, 4, 12);
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(2f, 0f);
            var fillImg = fillRect.gameObject.AddComponent<Image>();
            fillImg.sprite = MenuVisuals.RoundedFill(6, 0.22f);
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color32(25, 132, 98, 255);

            percentLabel = MakeLabel(card, font, "%0", 0, -92, 16, 200, new Color32(245, 196, 120, 255), FontStyle.Bold);
            statusLabel = MakeLabel(card, font, "Kahvehane hazırlanıyor…", 0, -120, 14, 460, new Color32(215, 195, 165, 255), FontStyle.Normal);
        }

        public void SetProgress(float ratio, string status)
        {
            targetProgress = Mathf.Clamp01(ratio);
            if (statusLabel && !string.IsNullOrEmpty(status)) statusLabel.text = status;
        }

        public IEnumerator FadeOutAndClose()
        {
            targetProgress = 1f;
            if (statusLabel) statusLabel.text = "Hoş geldiniz!";
            float wait = 0f;
            while (displayedProgress < 0.99f && wait < 0.35f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            fadingOut = true;
            group.blocksRaycasts = false;
            float t = 0f;
            const float dur = 0.32f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / dur);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (spinnerRect) spinnerRect.Rotate(0f, 0f, -240f * dt);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, dt * (fadingOut ? 4f : 1.8f));
            if (fillRect) fillRect.sizeDelta = new Vector2(Mathf.Max(6f, (BarWidth - 4f) * displayedProgress), 12f);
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

        static Sprite CreateSpinnerSprite()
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
            float rOut = c - 2f, rIn = c - 8.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(rOut - d + 0.5f) * Mathf.Clamp01(d - rIn + 0.5f);
                    float ang = (Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI); // 0..1
                    float arc = ang < 0.78f ? Mathf.Pow(ang / 0.78f, 1.3f) : 0f;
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
