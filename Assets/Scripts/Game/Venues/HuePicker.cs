using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Okey.Game
{
    // Serbest renk seçici: solda doygunluk ve parlaklık karesi, sağda ton şeridi.
    internal sealed class HuePicker : MonoBehaviour
    {
        const int N = 48;
        float h, s, v;
        Texture2D square;
        static Texture2D strip;
        RectTransform dot, mark;
        Image dotFace;
        Action<int> changed;

        internal static HuePicker On(Transform parent, float x, float y, float w, float height, int rgb, Action<int> changed)
        {
            var root = ScreenKit.Node(parent, x, y, w, height, "Renk seçici");
            var p = root.gameObject.AddComponent<HuePicker>();
            p.changed = changed;
            const float Strip = 34, Gap = 14;
            p.square = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (!strip)
            {
                strip = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 128; i++) strip.SetPixel(0, i, Color.HSVToRGB(i / 127f, 1, 1));
                strip.Apply(false, true);
            }
            float sw = w - Strip - Gap;
            Drag Area(Texture tex, float ax, float aw, Action<Vector2> move)
            {
                var pic = ScreenKit.Node(root, ax, 0, aw, height).gameObject.AddComponent<RawImage>();
                pic.texture = tex;
                ScreenKit.Rim(pic.transform, new Color(1, 1, 1, .35f), 4, 2);
                var d = pic.gameObject.AddComponent<Drag>();
                d.Moved = move;
                return d;
            }
            var field = Area(p.square, -(Strip + Gap) / 2, sw, at => { p.s = at.x; p.v = at.y; p.Tell(); });
            var bar = Area(strip, (w - Strip) / 2, Strip, at => { p.h = Mathf.Min(.999f, at.y); p.Shade(); p.Tell(); });
            p.dot = ScreenKit.Plate(field.transform, 0, 0, 24, 24, Color.white, 12).rectTransform;
            p.dotFace = ScreenKit.Plate(p.dot, 0, 0, 17, 17, Color.white, 8);
            p.mark = ScreenKit.Plate(bar.transform, 0, 0, Strip + 10, 9, Color.white, 4).rectTransform;
            ScreenKit.Rim(p.mark, new Color(0, 0, 0, .7f), 4, 1.5f);
            p.size = new Vector2(sw, height);
            p.Set(rgb);
            return p;
        }

        Vector2 size;

        internal void Set(int rgb)
        {
            float was = h;
            Color.RGBToHSV(Dye.Rgb(rgb), out h, out s, out v);
            if (s < .004f) h = was;
            Shade();
            Place();
        }

        void Shade()
        {
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) square.SetPixel(x, y, Color.HSVToRGB(h, x / (N - 1f), y / (N - 1f)));
            square.Apply(false);
        }

        void Place()
        {
            dot.anchoredPosition = new Vector2((s - .5f) * size.x, (v - .5f) * size.y);
            dotFace.color = Color.HSVToRGB(h, s, v);
            mark.anchoredPosition = new Vector2(0, (h - .5f) * size.y);
        }

        void Tell()
        {
            Place();
            Color32 c = Color.HSVToRGB(h, s, v);
            changed(c.r << 16 | c.g << 8 | c.b);
        }

        void OnDestroy() { if (square) Destroy(square); }

        sealed class Drag : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            internal Action<Vector2> Moved;
            public void OnPointerDown(PointerEventData e) => Go(e);
            public void OnDrag(PointerEventData e) => Go(e);
            void Go(PointerEventData e)
            {
                var r = (RectTransform)transform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) return;
                Moved(new Vector2(Mathf.Clamp01(p.x / r.rect.width + .5f), Mathf.Clamp01(p.y / r.rect.height + .5f)));
            }
        }
    }
}
